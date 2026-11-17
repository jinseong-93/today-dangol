using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>
    /// v6 1분 확인판 봇 시뮬 (docs/game-design-v6.md 10-2 마지막 줄, 2026-11-09): 실제 데이터(config.shift)로 한 판을 돌려 코인·콤보·놓친 손님 범위를 봄.
    /// 봇 2종: '부지런' = 0.3초마다 판단, 잔 오차 ±0.03 · '느긋' = 0.9초마다, 오차 ±0.07, 먼 손님부터 갈 때도 있음.
    /// 봇이 해냈다고 사람에게 쉬운 건 아님 — "할 수 있다"와 수치 범위 확인용.
    /// </summary>
    public class ShiftBotSim
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };

        private static T Read<T>(string name)
        {
            string dir = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Resources/Data"));
            return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dir, name)), Opt);
        }

        private static GameDatabase LoadDb() => new GameDatabase(
            Read<GameConfig>("config.json"), Read<MenuList>("menus.json").menus, Read<StationList>("stations.json").stations,
            Read<FurnitureList>("furniture.json").furniture, Read<GuestList>("guests.json").guests, new TextTable(Read<TextList>("texts_ko.json").entries));

        public static bool Log;

        private class Bot
        {
            public float Think = 0.3f, PourSd = 0.03f, Sloppy;
        }

        /// <summary>판 하나의 압박 지표: 동시에 기다린 손님 최대 · 노랑/빨강에 받은 손님 · 몰림 구간에 놓친 손님.</summary>
        private class Pressure { public int MaxWaiting, Yellow, Red, RushMissed; public float Idle, Open; }

        private static ShiftStats Play(int seed, Bot bot, out int seats) => Play(seed, bot, out seats, new Pressure());

        private static ShiftStats Play(int seed, Bot bot, out int seats, Pressure pr)
        {
            var s = new GameSession(LoadDb(), seed);
            return RunShift(s, bot, new Random(seed * 31 + 1), out seats, pr);
        }

        private static ShiftStats RunShift(GameSession s, Bot bot, Random rng, out int seats, Pressure pr)
        {
            var sh = s.Shift;
            Action<ServeResult> onServed = r => { if (r.Band == PatienceBand.Yellow) pr.Yellow++; else if (r.Band == PatienceBand.Red) pr.Red++; };
            Action<ShiftGuest> onLeft = g => { if (sh.IsRush || sh.Elapsed >= 58f) pr.RushMissed++; };
            sh.OnServed += onServed; sh.OnGuestLeftUnserved += onLeft;
            Assert.IsTrue(sh.Start());
            seats = sh.Seats.Count;
            float think = 0f, pourTarget = 0f;
            const float dt = 0.02f;
            float logT = 0f;
            for (int i = 0; i < 20000 && sh.IsOpen; i++)
            {
                s.Tick(dt);
                pr.MaxWaiting = Math.Max(pr.MaxWaiting, sh.Guests.Count(g => g.State == ShiftGuestState.Waiting || g.State == ShiftGuestState.AtDoor));
                // 할 일 없는 시간: 영업 중인데 기다리는 손님도 그릇도 없음 (사장님이 서 있기만 함)
                if (sh.Phase == ShiftPhase.Open) { pr.Open += dt; if (!sh.Guests.Any(g => g.State == ShiftGuestState.Waiting) && !sh.Seats.Values.Any(x => x.Dirty)) pr.Idle += dt; }
                if (Log && (logT += dt) >= 1f) { logT = 0f; TestContext.Progress.WriteLine($"{sh.Elapsed:0} 사장 {sh.OwnerCell} {sh.Goal} 손[{string.Join(",", sh.Hands.Select(h => h.Menu))}] 픽업[{string.Join(",", sh.Pickup)}] 주방{sh.Kitchen.Count} 잔{sh.PourFill:0.0} · " + string.Join(" ", sh.Guests.Select(g => g.State + ":" + g.Menu + ":" + g.PatienceLeft.ToString("0.0")))); }
                if (sh.Pouring) { if (sh.PourFill >= pourTarget) sh.EndPour(); continue; }
                think -= dt;
                bool busy = sh.OwnerPath.Count > 0 || sh.Working > 0f;
                if (busy || think > 0f) continue;
                think = bot.Think;
                var waiting = sh.Guests.Where(g => g.State == ShiftGuestState.Waiting).OrderBy(g => g.PatienceLeft).ToList();
                if (bot.Sloppy > 0f && rng.NextDouble() < bot.Sloppy) waiting.Reverse();
                // 1) 손에 든 걸 줄 손님
                var give = waiting.FirstOrDefault(g => sh.Hands.Any(h => h.Menu == g.Menu));
                if (give != null) { sh.TapCell(give.Seat); continue; }
                // 2) 머신 앞이면 내리기
                if (sh.AtMachine && sh.CanPour)
                {
                    pourTarget = s.Config.shift.pourLine + (float)(Gauss(rng) * bot.PourSd);
                    sh.BeginPour();
                    continue;
                }
                if (sh.PourDemand > 0 && sh.Hands.Count < sh.HandsMax && !sh.AtMachine) { sh.TapCell(sh.MachineCell); continue; }
                // 3) 픽업대에 시킨 음식
                if (sh.Hands.Count < sh.HandsMax && sh.Pickup.Any(p => waiting.Any(g => g.Menu == p))) { sh.TapCell(sh.PickupCell); continue; }
                // 4) 그릇 치우기 (가까운 것부터 — 그릇이 있으면 다음 손님이 못 앉음)
                var dirty = sh.Seats.Values.Where(x => x.Dirty).OrderBy(x => Math.Abs(x.Cell.X - sh.OwnerCell.X) + Math.Abs(x.Cell.Y - sh.OwnerCell.Y)).FirstOrDefault();
                if (dirty != null) { sh.TapCell(dirty.Cell); continue; }
                // 5) 아무도 안 시킨 걸 들고 있으면 내려놓기
                for (int h = sh.Hands.Count - 1; h >= 0; h--) if (!waiting.Any(g => g.Menu == sh.Hands[h].Menu)) sh.Drop(h);
            }
            Assert.AreEqual(ShiftPhase.Result, sh.Phase, "판이 끝나야 함");
            sh.OnServed -= onServed; sh.OnGuestLeftUnserved -= onLeft;
            sh.Dismiss();
            return sh.Stats;
        }

        private static double Gauss(Random r)
        {
            double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        }

        /// <summary>
        /// 정원 경제 (2026-11-09): 같은 봇이 8판을 정원 없이 / 정원 있이(영업 사이에 다 익은 밭은 거두고, 빈 밭엔 심고, 특별 메뉴를 고름).
        /// 정원 봇 작물 고르기: 판당 이익(재료 × 특별 메뉴 값 − 씨앗) / 자라는 판 수가 가장 큰 것.
        /// </summary>
        [Test]
        public void 정원_있고_없고_8판()
        {
            var bot = new Bot { Think = 0.9f, PourSd = 0.07f, Sloppy = 0.3f };
            foreach (bool garden in new[] { false, true })
            {
                var perShift = new List<int>(); var specials = new List<int>(); var seeds = new List<long>();
                for (int seed = 1; seed <= 10; seed++)
                {
                    var s = new GameSession(LoadDb(), seed);
                    var rng = new Random(seed * 31 + 1);
                    long seedSpent = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        if (garden)
                        {
                            for (int i = 0; i < s.ShiftPlots.Count; i++) if (s.IsPlotRipe(i)) s.HarvestPlot(i);
                            var best = BestCrop(s);
                            for (int i = 0; i < s.ShiftPlots.Count; i++)
                                if (s.ShiftPlots[i].Crop == null && best != null && s.Coins >= best.seedCost + 20) { s.Plant(i, best.id); seedSpent += best.seedCost; }
                            if (s.Shift.SpecialNow == null) { var av = s.AvailableSpecials(); if (av.Count > 0) s.SetTodaySpecial(av[0]); }
                        }
                        var st = RunShift(s, bot, rng, out _, new Pressure());
                        perShift.Add(st.Coins); specials.Add(st.Specials);
                    }
                    seeds.Add(seedSpent);
                }
                TestContext.Progress.WriteLine($"[정원 {(garden ? "있음" : "없음")}] 판당 코인 평균 {perShift.Average():0} (최소 {perShift.Min()} 최대 {perShift.Max()}) · 판당 특별 메뉴 {specials.Average():0.0} · 8판 씨앗 값 평균 {seeds.Average():0} → 판당 순이익 {perShift.Average() - seeds.Average() / 8:0}");
            }
        }

        /// <summary>
        /// 판을 거듭하면 뭐가 달라지나 (2026-11-10 전체 점검): '사람 어림' 봇이 40판을 하며 영업 사이에 코인을 씀.
        /// 사는 순서: 씨앗 → 테이블 세트(자리 8, 넓히면 +4) → 서빙 · 치우기 → 넓히기 1 → 바리스타 보조 → 넓히기 2 (큰 목표가 남아 있으면 코인의 절반은 모음) → 기구 레벨(싼 것부터) · 가장 싼 안 가진 장식(벽 옆 줄에 놓음).
        /// 보는 것: 1판과 20판이 다른가 · 판마다 살 게 있는가 · 코인이 쌓이기만 하지 않는가.
        /// 처음 돌렸을 때(가게 값 ×70 · 기구 레벨 안 닿음): 3판부터 40판까지 같은 판(손님 14 · 별 3), 12판 동안 산 게 씨앗뿐, 40판 뒤 코인 12,800이 남음.
        /// </summary>
        [Test]
        public void 판을_거듭하면_40판()
        {
            var bot = new Bot { Think = 1.6f, PourSd = 0.09f, Sloppy = 0.4f };
            var s = new GameSession(LoadDb(), 7);
            var rng = new Random(99);
            var lines = new List<string>();
            int emptyShops = 0, firstTen = 0, lastTen = 0;
            for (int k = 1; k <= 40; k++)
            {
                var bought = new List<string>();
                for (int i = 0; i < s.ShiftPlots.Count; i++) if (s.IsPlotRipe(i)) s.HarvestPlot(i);
                var crop = BestCrop(s);
                int seedsBought = 0;
                for (int i = 0; i < s.ShiftPlots.Count; i++)
                    if (s.ShiftPlots[i].Crop == null && crop != null && s.Plant(i, crop.id)) seedsBought++;
                if (s.Shift.SpecialNow == null) { var av = s.AvailableSpecials(); if (av.Count > 0) s.SetTodaySpecial(av[0]); }
                SpendBetween(s, bought);
                if (bought.Count == 0) emptyShops++;
                var pr = new Pressure();
                var stt = RunShift(s, bot, rng, out int seats, pr);
                if (k <= 10) firstTen += stt.Coins; if (k > 30) lastTen += stt.Coins;
                lines.Add($"{k,2}판 | 자리 {seats,2} | 손님 {stt.Served,2} 놓침 {stt.LeftUnserved} | 코인 +{stt.Coins,4} (팁 {stt.Tips,3}) | 별 {stt.Stars} | 콤보 {stt.BestCombo,2} | 완벽 {stt.Perfects,2} | 직원 서빙 {stt.StaffServed} | 분위기 {s.Atmosphere,3} | 남은 코인 {s.Coins,5} | 산 것: {(seedsBought > 0 ? "씨앗 " : "")}{string.Join(", ", bought)}");
            }
            foreach (var l in lines) TestContext.Progress.WriteLine(l);
            TestContext.Progress.WriteLine($"[40판] 씨앗 말고 산 게 없는 판 {emptyShops} · 처음 10판 평균 {firstTen / 10} → 마지막 10판 평균 {lastTen / 10} · 남은 코인 {s.Coins}");
            // 합격선 (2026-11-10 잰 값: 빈 판 16 · 벌이 420 → 576 · 남은 코인 1,910). 빈 판은 다음 걸 모으는 판이라 절반까지는 괜찮음.
            Assert.LessOrEqual(emptyShops, 20, "씨앗 말고 살 게 없는 판이 절반을 넘으면 코인이 목표가 못 됨");
            Assert.Greater(lastTen, firstTen * 1.2, "판을 거듭하면 한 판 벌이가 눈에 띄게 늘어야 함 (기구 레벨·분위기)");
            Assert.Less(s.Coins, 5000, "코인이 쓸 데 없이 쌓이면 안 됨 (처음엔 40판 뒤 12,800)");
        }

        /// <summary>
        /// 안내만 따르는 사람 (2026-11-17): 영업 사이 연두색 안내 한 줄(ShiftHint)만 보고 그대로 하고, 그 밖엔 아무것도 안 삼.
        /// 보는 것: 안내대로 했는데 안 되는 일(막힘)이 없는지 · 같은 안내가 끝없이 되풀이되지 않는지 · 안내만으로 직원·넓히기까지 가는지.
        /// </summary>
        [Test]
        public void 안내만_따르면_40판()
        {
            var bot = new Bot { Think = 1.6f, PourSd = 0.09f, Sloppy = 0.4f };
            var s = new GameSession(LoadDb(), 7);
            var rng = new Random(99);
            var stuck = new List<string>();
            var seen = new Dictionary<string, int>();
            int firstTen = 0, lastTen = 0;
            for (int k = 1; k <= 40; k++)
            {
                var did = new List<string>();
                for (int step = 0; step < 12; step++)
                {
                    var h = s.ShiftHint();
                    if (h == null) break;
                    seen[h.Key] = seen.TryGetValue(h.Key, out var n) ? n + 1 : 1;
                    if (h.Key == "hint.save_expand") { did.Add($"모으는 중({h.Num})"); break; }   // 할 일 없음 — 모으라는 말
                    if (!FollowHint(s, h)) { stuck.Add($"{k}판 {h.Key} {h.ArgKey}"); break; }
                    did.Add(h.Key.Replace("hint.", ""));
                    if (step == 11) stuck.Add($"{k}판 안내가 12번 넘게 이어짐 ({h.Key})");
                }
                var st = RunShift(s, bot, rng, out int seats, new Pressure());
                if (k <= 10) firstTen += st.Coins; if (k > 30) lastTen += st.Coins;
                TestContext.Progress.WriteLine($"{k,2}판 | 자리 {seats,2} · 바닥 {s.FloorLevel} · 직원 {s.StaffLevel("busser")}/{s.StaffLevel("server")}/{s.StaffLevel("cook")} · 머신 Lv{s.StationLevel(s.Config.shift.machineStation)} 오븐 Lv{s.StationLevel(s.Config.shift.kitchenStation)} | 코인 +{st.Coins,4} 남은 {s.Coins,5} · 놓침 {st.LeftUnserved} | 한 것: {string.Join(", ", did)}");
            }
            TestContext.Progress.WriteLine($"[안내만] 나온 안내 {string.Join(" · ", seen.Select(kv => kv.Key.Replace("hint.", "") + " " + kv.Value))} · 처음 10판 평균 {firstTen / 10} → 마지막 10판 평균 {lastTen / 10} · 남은 코인 {s.Coins}");
            foreach (var x in stuck) TestContext.Progress.WriteLine("  막힘: " + x);
            Assert.IsEmpty(stuck, "안내대로 했는데 안 되거나 끝없이 이어지는 곳");
            Assert.AreEqual(3, new[] { "busser", "server", "cook" }.Count(id => s.StaffLevel(id) > 0), "안내만으로 직원 셋까지");
            Assert.GreaterOrEqual(s.FloorLevel, 1, "안내만으로 넓히기까지");
            Assert.Greater(lastTen, firstTen * 1.2, "안내만 따라도 벌이가 늘어야 함");
        }

        /// <summary>안내 한 줄을 사람처럼 따라 함. 안 되면 false (= 막힘).</summary>
        private static bool FollowHint(GameSession s, GameSession.ShiftHintInfo h)
        {
            var sc = s.Config.shift;
            switch (h.Key)
            {
                case "hint.harvest":
                {
                    bool any = false;
                    for (int i = 0; i < s.ShiftPlots.Count; i++) if (s.CanHarvest(i) && s.HarvestPlot(i) > 0) any = true;
                    return any;
                }
                case "hint.buy_set": return s.Buy(sc.hintSet);
                case "hint.place_set":
                {
                    int idx = s.Inventory.FindIndex(id => s.Db.GetFurniture(id)?.IsTableSet == true);
                    if (idx < 0) return false;
                    string id0 = s.Inventory[idx];
                    // 사람은 빛나는 칸 아무 데나 — 통로를 남기는 시작 배치 모양 먼저, 없으면 빛나는 첫 칸
                    for (int y = 6; y < s.Layout.Height - 1; y += 3)
                        foreach (int x in new[] { 1, 4 })
                            if (s.CanPlaceFromInventory(id0, new Cell(x, y))) return s.PlaceFromInventory(idx, new Cell(x, y));
                    for (int y = 0; y < s.Layout.Height; y++)
                        for (int x = 0; x < s.Layout.Width; x++)
                            if (s.CanPlaceFromInventory(id0, new Cell(x, y))) return s.PlaceFromInventory(idx, new Cell(x, y));
                    return false;   // 놓을 데가 없는데 '놓으세요'
                }
                case "hint.hire":
                    foreach (var d in sc.staff)
                    {
                        var def = s.StaffDefOf(d.id);
                        string name = !string.IsNullOrEmpty(d.nameKey) ? d.nameKey : def?.nameKey;
                        if (name == h.ArgKey && s.StaffLevel(d.id) <= 0) return s.Hire(d.id);
                    }
                    return false;
                case "hint.expand": return s.Expand();
                case "hint.plant":
                {
                    var crop = BestCrop(s);
                    bool any = false;
                    for (int i = 0; i < s.ShiftPlots.Count; i++)
                        if (s.ShiftPlots[i].Crop == null && crop != null && s.Plant(i, crop.id)) any = true;
                    return any;
                }
                case "hint.staff_up":
                    foreach (var d in sc.staff)
                    {
                        var def = s.StaffDefOf(d.id);
                        string name = !string.IsNullOrEmpty(d.nameKey) ? d.nameKey : def?.nameKey;
                        if (name == h.ArgKey && s.StaffLevel(d.id) > 0) return s.UpgradeStaff(d.id);
                    }
                    return false;
                case "hint.station":
                    foreach (var id in new[] { sc.machineStation, sc.kitchenStation })
                        if (s.Db.GetStation(id)?.nameKey == h.ArgKey) return s.UpgradeStation(id);
                    return false;
            }
            return false;
        }

        /// <summary>영업 사이에 코인 쓰기 (봇): 자리 → 직원·넓히기(큰 목표) → 기구 레벨 · 직원 레벨 · 장식 중 가장 싼 것.</summary>
        private static void SpendBetween(GameSession s, List<string> bought)
        {
            int wantSeats = 8 + 4 * s.FloorLevel;
            if (s.SeatCount < wantSeats && s.Coins >= 180) { int n = AddSets(s, 1); if (n > 0) bought.Add("2인 세트"); }
            // 직원: 자리 8이 되면 서빙 → 치우기. 둘 다 있으면 넓히기를 모음 (넓히면 손님이 더 와서 직원이 필요)
            // 큰 것 사는 순서: 서빙 → 치우기 → 넓히기 1 → 바리스타 보조(넓혀서 바빠지면) → 넓히기 2
            foreach (var id in new[] { "server", "busser" })
                if (s.SeatCount >= 8 && s.StaffLevel(id) <= 0 && s.Hire(id)) bought.Add("직원 " + id);
            bool two = s.StaffLevel("server") > 0 && s.StaffLevel("busser") > 0;
            if (two && s.FloorLevel == 0 && s.Coins >= s.NextExpandCost && s.Expand()) bought.Add($"넓히기 7×{s.Layout.Height}");
            if (s.FloorLevel >= 1 && s.StaffLevel("cook") <= 0 && s.Hire("cook")) bought.Add("직원 cook");
            if (s.FloorLevel == 1 && s.StaffLevel("cook") > 0 && s.NextExpandCost >= 0 && s.Coins >= s.NextExpandCost && s.Expand()) bought.Add($"넓히기 7×{s.Layout.Height}");
            // 큰 목표(다음 직원 · 넓히기)가 남아 있으면 가진 코인의 절반만 작은 것(기구 레벨·장식)에 씀 — 사람도 모으면서 삼
            bool bigGoal = s.StaffLevel("cook") <= 0 || s.StaffLevel("busser") <= 0 || s.NextExpandCost >= 0;
            long keep = bigGoal ? s.Coins / 2 : 0;
            for (int guard = 0; guard < 8; guard++)
            {
                // 기구 레벨(머신·오븐 중 싼 것)과 가장 싼 안 가진 장식 중 더 싼 쪽. 장식 놓을 벽 옆 칸이 다 차면 넓히기.
                string up = new[] { "busser", "server", "cook" }.Where(id => s.StaffLevel(id) > 0 && s.StaffUpgradeCost(id) >= 0).OrderBy(id => s.StaffUpgradeCost(id)).FirstOrDefault();
                int upCost = up != null ? s.StaffUpgradeCost(up) : int.MaxValue;
                string st = new[] { s.Config.shift.machineStation, s.Config.shift.kitchenStation }
                    .Where(id => s.StationUpgradeCost(id) >= 0).OrderBy(id => s.StationUpgradeCost(id)).FirstOrDefault();
                bool room = SideSpot(s).HasValue;
                var decor = !room ? null : s.ShopFurniture.Where(f => !f.IsSeat && !f.IsTable && !f.IsTabletop && s.IsFurnitureUnlocked(f) && !Owns(s, f.id)).OrderBy(f => s.PriceOf(f)).FirstOrDefault();
                int stCost = st != null ? s.StationUpgradeCost(st) : int.MaxValue, dCost = decor != null ? s.PriceOf(decor) : int.MaxValue;
                if (upCost <= stCost && upCost <= dCost && upCost <= s.Coins - keep && s.UpgradeStaff(up)) { bought.Add($"직원 {up} Lv{s.StaffLevel(up)}"); continue; }
                if (stCost <= dCost && stCost <= s.Coins - keep && s.UpgradeStation(st)) { bought.Add($"{st} Lv{s.StationLevel(st)}"); continue; }
                if (dCost <= s.Coins - keep && s.Buy(decor.id) && s.PlaceFromInventory(s.Inventory.Count - 1, SideSpot(s).Value)) { bought.Add(decor.id); continue; }
                break;
            }
        }

        /// <summary>
        /// 2주 전체 (2026-11-11, 목표 템포 '하루 30분씩 2주' = 하루 12판 × 14일 어림): 40판 뒤에도 살 게 있는지 · 손님 무리·친구·단짝(이야기)이 언제 열리는지.
        /// 하루 한 줄. 봇은 '사람 어림'.
        /// </summary>
        [Test, Explicit]
        public void 두_주_168판()
        {
            var bot = new Bot { Think = 1.6f, PourSd = 0.09f, Sloppy = 0.4f };
            var s = new GameSession(LoadDb(), 7);
            var rng = new Random(99);
            int unowned(GameSession x) => x.ShopFurniture.Count(f => !f.IsSeat && !f.IsTable && !f.IsTabletop && x.IsFurnitureUnlocked(f) && !Owns(x, f.id));
            for (int day = 1; day <= 14; day++)
            {
                int coins = 0, missed = 0, stars = 0, served = 0, empty = 0; var big = new List<string>();
                for (int k = 0; k < 12; k++)
                {
                    var bought = new List<string>();
                    for (int i = 0; i < s.ShiftPlots.Count; i++) if (s.IsPlotRipe(i)) s.HarvestPlot(i);
                    var crop = BestCrop(s);
                    for (int i = 0; i < s.ShiftPlots.Count; i++) if (s.ShiftPlots[i].Crop == null && crop != null) s.Plant(i, crop.id);
                    if (s.Shift.SpecialNow == null) { var av = s.AvailableSpecials(); if (av.Count > 0) s.SetTodaySpecial(av[0]); }
                    SpendBetween(s, bought);
                    if (bought.Count == 0) empty++;
                    big.AddRange(bought.Where(b => b.StartsWith("넓히기") || (b.StartsWith("직원") && !b.Contains("Lv"))));
                    var st = RunShift(s, bot, rng, out _, new Pressure());
                    coins += st.Coins; missed += st.LeftUnserved; stars += st.Stars; served += st.Served;
                }
                int friends = s.Db.Guests.Count(g => s.AffectionLevel(g.id) >= 2), besties = s.Db.Guests.Count(g => s.AffectionLevel(g.id) >= 3), met = s.Db.Guests.Count(g => s.VisitCount(g.id) > 0);
                TestContext.Progress.WriteLine($"{day,2}일 | 판당 코인 {coins / 12,4} · 손님 {served / 12.0:0.0} · 놓침 {missed / 12.0:0.0} · 별 {stars / 12.0:0.0} | 남은 코인 {s.Coins,6} · 살 게 없던 판 {empty,2}/12 | 바닥 {s.FloorLevel} · 자리 {s.SeatCount,2} · 머신 Lv{s.StationLevel("coffee_machine")} 오븐 Lv{s.StationLevel("oven")} · 직원 Lv {s.StaffLevel("busser")}/{s.StaffLevel("server")}/{s.StaffLevel("cook")} · 안 산 장식 {unowned(s),2} | 소문 {s.Reputation,5} 무리 {s.GuestStage} · 만난 손님 {met,2} · 친구 {friends,2} · 단짝 {besties,2} | {string.Join(", ", big)}");
            }
        }

        private static bool Owns(GameSession s, string id) =>
            s.Inventory.Contains(id) || s.Layout.AllItems().Any(kv => kv.Value == id);

        /// <summary>
        /// 장식 놓을 빈 칸: 먼저 벽 옆 줄(x = 0, 6) — 의자 줄(테이블 윗줄)은 빼서 사장님이 손님 옆에 설 자리를 남김. 다 차면 테이블 아랫줄(x = 1, 2, 4, 5).
        /// 가운데 줄(x = 3)은 늘 통로. 없으면 null.
        /// </summary>
        private static Cell? SideSpot(GameSession s)
        {
            bool ChairRow(int y) => y >= 5 && y % 3 == 2;
            for (int y = 3; y < s.Layout.Height; y++)
                foreach (int x in new[] { 0, s.Layout.Width - 1 })
                    if (!ChairRow(y) && s.Layout.IsEmpty(new Cell(x, y))) return new Cell(x, y);
            for (int y = 7; y < s.Layout.Height; y += 3)
                foreach (int x in new[] { 1, 2, 4, 5 })
                    if (s.Layout.IsEmpty(new Cell(x, y))) return new Cell(x, y);
            return null;
        }

        /// <summary>테이블 세트(2인)를 통로를 남기며 놓음: 3줄 간격, 한 줄에 둘 (시작 배치와 같은 모양). 놓은 수를 돌려줌.</summary>
        private static int AddSets(GameSession s, int want)
        {
            int n = 0;
            for (int y = 6; y < s.Layout.Height - 1 && n < want; y += 3)
                foreach (int x in new[] { 1, 4 })
                {
                    if (n >= want) break;
                    if (!s.Layout.IsEmpty(new Cell(x, y)) || !s.Buy("table_set2")) continue;
                    if (s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(x, y))) n++; else s.SellFromInventory("table_set2");
                }
            return n;
        }

        /// <summary>
        /// 넓히기 × 직원 (2026-11-10): 바닥 단계마다 자리 8 · 12 · 16, 직원 없음 / 치우기 / 치우기 + 서빙.
        /// 보는 것: 넓히면 손님이 늘어 직원 없이는 놓침이 늘고, 직원을 들이면 넓히기 전보다 더 버는가 (기획 v6 5장).
        /// 처음(손님 빈도 고정 · 직원 없음): 8 → 12 → 16석이어도 손님 13~14명 그대로, 걷는 길만 길어졌음.
        /// </summary>
        [Test]
        public void 넓히기와_직원()
        {
            var bot = new Bot { Think = 1.6f, PourSd = 0.09f, Sloppy = 0.4f };
            var coins = new Dictionary<string, double>();
            foreach (int level in new[] { 0, 1, 2 })
                foreach (int staff in new[] { 0, 1, 2, 3, 4 })   // 4 = 셋 다 Lv 3
                {
                    var runs = new List<ShiftStats>(); var prs = new List<Pressure>(); int seats = 0;
                    for (int seed = 1; seed <= 20; seed++)
                    {
                        var s = new GameSession(LoadDb(), seed);
                        s.Config.shift.menus.RemoveAll(m => m.unlockHearts > 0);   // 소문으로 열리는 새 메뉴는 뺌 — 바닥 단계마다 소문이 달라 메뉴 값 차이가 섞임
                        s.DebugAddCoins(50000);
                        for (int l = 0; l < level; l++) s.Expand();
                        // 넓힐 즈음이면 소문이 쌓여 손님 무리가 더 열려 있음 (600 · 2,400) — 처음 8명뿐이면 동시에 8명까지만 와서 넓힌 효과가 가려짐
                        if (level > 0) foreach (var gd in s.Db.Guests.Where(x => x.unlockStage == 0)) s.DebugAddHearts(gd.id, level == 1 ? 80 : 310);
                        AddSets(s, level == 0 ? 2 : level == 1 ? 4 : 6);
                        if (staff >= 1) s.Hire("busser");
                        if (staff >= 2) s.Hire("server");
                        if (staff >= 3) s.Hire("cook");
                        if (staff >= 4) foreach (var id in new[] { "busser", "server", "cook" }) { s.UpgradeStaff(id); s.UpgradeStaff(id); }
                        var pr = new Pressure(); runs.Add(RunShift(s, bot, new Random(seed * 31 + 1), out seats, pr)); prs.Add(pr);
                    }
                    coins[level + "-" + staff] = runs.Average(x => x.Coins);
                    TestContext.Progress.WriteLine($"[바닥 {level} · 자리 {seats,2} · 직원 {staff}] 손님 {runs.Average(x => x.Served):0.0} (직원이 {runs.Average(x => x.StaffServed):0.0}) · 놓침 {runs.Average(x => x.LeftUnserved):0.0} · 코인 {runs.Average(x => x.Coins):0} · 콤보 {runs.Average(x => x.BestCombo):0.0} · 치움 {runs.Average(x => x.StaffCleaned):0.0} · 별 {runs.Average(x => x.Stars):0.0} · 동시 최대 {prs.Average(x => x.MaxWaiting):0.0} · 할 일 없음 {prs.Average(x => x.Idle / Math.Max(1f, x.Open)) * 100:0}%");
                }
            Assert.Greater(coins["0-2"], coins["0-0"], "직원을 들이면 더 벌어야 함");
            Assert.Greater(coins["1-3"], coins["0-3"] * 1.08, "직원이 다 있으면 넓힌 카페가 눈에 띄게 더 벌어야 함");
            Assert.Greater(coins["2-3"], coins["1-3"] * 1.05, "두 번째 넓히기도");
            Assert.Less(coins["1-0"], coins["0-0"], "직원 없이 넓히면 손이 모자람 (가게가 미리 알려 줌)");
        }

        private static ShiftCrop BestCrop(GameSession s)
        {
            ShiftCrop best = null; double bv = double.MinValue;
            foreach (var c in s.Config.shift.crops)
            {
                var m = s.Config.shift.menus.Find(x => x.ingredient == c.ingredient);
                var md = m != null ? s.Db.Menus.Find(x => x.id == m.id) : null;
                if (md == null) continue;
                double v = (c.yield * md.price - c.seedCost) / (double)Math.Max(1, c.shifts);
                if (v > bv) { bv = v; best = c; }
            }
            return best;
        }

        [Test, Explicit]
        public void 한_판_기록() { Log = true; Play(1, new Bot(), out _); Log = false; }

        [Test]
        public void 확인판_한_판_봇_두_종류()
        {
            var bots = new (string name, Bot bot)[]
            {
                ("부지런", new Bot { Think = 0.3f, PourSd = 0.03f }),
                ("느긋", new Bot { Think = 0.9f, PourSd = 0.07f, Sloppy = 0.3f }),
                ("사람 어림", new Bot { Think = 1.6f, PourSd = 0.09f, Sloppy = 0.4f }),
            };
            foreach (var (name, bot) in bots)
            {
                var runs = new List<ShiftStats>();
                var prs = new List<Pressure>();
                int seats = 0;
                for (int seed = 1; seed <= 20; seed++) { var pr = new Pressure(); runs.Add(Play(seed, bot, out seats, pr)); prs.Add(pr); }
                string P(Func<Pressure, int> f) => $"{prs.Min(f)}~{prs.Max(f)} (평균 {prs.Average(f):0.#})";
                string R(Func<ShiftStats, int> f) => $"{runs.Min(f)}~{runs.Max(f)} (평균 {runs.Average(f):0.#})";
                TestContext.Progress.WriteLine($"[{name}] 자리 {seats} · 손님 {R(x => x.Served)} · 놓침 {R(x => x.LeftUnserved)} · 코인 {R(x => x.Coins)} · 팁 {R(x => x.Tips)} · 최고 콤보 {R(x => x.BestCombo)} · 완벽 {R(x => x.Perfects)} · 넘침 {R(x => x.Spills)} · 별 {R(x => x.Stars)}");
                TestContext.Progress.WriteLine($"    압박: 동시에 기다림 최대 {P(x => x.MaxWaiting)} · 노랑에 받음 {P(x => x.Yellow)} · 빨강에 받음 {P(x => x.Red)} · 몰림 때 놓침 {P(x => x.RushMissed)}");
                Assert.Greater(runs.Average(x => x.Served), 5, name + ": 한 판에 손님을 받을 수 있어야 함");
            }
        }
    }
}

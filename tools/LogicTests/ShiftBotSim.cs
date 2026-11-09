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
        private class Pressure { public int MaxWaiting, Yellow, Red, RushMissed; }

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

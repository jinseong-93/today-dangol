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
    /// '사람처럼' 30분 플레이하는 봇 (재미 점검용, Unity 밖 전용). 결과는 콘솔 표 + 마지막 카페 배치 JSON.
    /// 손: 0.7초에 한 번 누름. 우선순위: 완성품 서빙 > 주문표 넣기 > 꾸미기(테이블+의자 → 숲 테마 장식).
    /// 꾸미기는 손님 동선(입구 → 모든 좌석)을 막지 않는 칸에만.
    /// </summary>
    public class PlaySessionSim
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };
        private static string DataDir => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Resources/Data"));
        private static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(DataDir, name)), Opt);

        private GameSession _s;
        private GameDatabase _db;

        private double _maxStationsAt = -1, _maxStaffAt = -1, _villageFirstAt = -1, _villageDoneAt = -1, _beanFirstAt = -1, _beanMaxAt = -1;
        private int W => _s.Layout.Width;    // 탑다운(2026-11-04): 가로 7 고정
        private int H => _s.Layout.Height;   // 깊이 10 → 14 → 18
        private Cell Entrance => new Cell(W / 2, H);
        /// <summary>앞 데크 줄(화면과 같은 규칙: CafeRoomView.IsLanding).</summary>
        private bool IsLanding(Cell c) => c.Y == H && c.X >= 0 && c.X < W;
        private bool Walk(Cell c)
        {
            if (IsLanding(c)) return true;
            if (!_s.Layout.InBounds(c) || _s.Layout.IsTable(c)) return false;
            var f = _s.Layout.FurnitureAt(c);
            return f == null || f.EndsWith("rug");
        }
        /// <summary>입구에서 모든 좌석에 걸어갈 수 있는지.</summary>
        private bool PathsOk() => _s.SeatCells().All(seat => GridPath.Find(Entrance, seat, Walk) != null);

        private bool TryPlace(string id, Func<Cell, bool> good)
        {
            var cells = new List<Cell>();
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { var c = new Cell(x, y); if (_s.Layout.IsEmpty(c) && good(c)) cells.Add(c); }
            foreach (var c in cells)
            {
                int idx = _s.Inventory.IndexOf(id);
                if (idx < 0 || !_s.PlaceFromInventory(idx, c)) return false;
                if (PathsOk()) return true;
                _s.Recall(c);   // 동선을 막으면 되돌림
            }
            return false;
        }

        [TestCase(30)]
        [TestCase(90)]
        [TestCase(240, Explicit = true, Reason = "4시간 플레이(약 40초): 경제 모델을 만들 때만 — tools/economy/build_econ_v3.py")]
        public void 사람처럼_30분_플레이(int minutes)
        {
            _db = new GameDatabase(Read<GameConfig>("config.json").AsV3(), Read<MenuList>("menus.json").menus, Read<StationList>("stations.json").stations,
                Read<FurnitureList>("furniture.json").furniture, Read<GuestList>("guests.json").guests, new TextTable(null));
            if (int.TryParse(Environment.GetEnvironmentVariable("SIM_TOKEN_EVERY"), out var te)) _db.Config.affection.tokenEveryVisits = te;   // 비교용 (2026-11-06)
            _s = new GameSession(_db, 42);
            _maxStationsAt = _maxStaffAt = _villageFirstAt = _villageDoneAt = _beanFirstAt = _beanMaxAt = -1;
            const float dt = 0.1f, handGap = 0.7f;
            float hand = 0f;
            int taps = 0, tapsThisMin = 0, idleTicksThisMin = 0, waitingSum = 0, waitingTicks = 0, maxWaiting = 0;
            var log = new List<string>();
            var buys = new List<string>();
            string[] decor = { "check_rug", "wildflower", "fruit_basket", "mushroom_stool", "bookshelf", "monstera", "shell_lamp", "gramophone" };
            int decorIdx = 0;

            double nextShop = 20;
            var csv = new List<string> { "minute,coins,earned,guests,seats,floor,atmosphere,stationAvgLevel,staffLevels,unlockedGuests,friends,besties,idlePct,tapsPerMin,gardenPlots,gardenItems,gardenPremium,plotLevels,gardenGifts,tokens,cropsHarvested,ingredientsUsed,villageLevel,beanGrade" };
            for (int step = 1; step <= minutes * 600; step++)
            {
                _s.Tick(dt);
                hand -= dt;
                int waiting = _s.Tickets.Count(t => t.State == TicketState.Waiting);
                waitingSum += waiting; waitingTicks++; maxWaiting = Math.Max(maxWaiting, waiting);
                if (hand <= 0f)
                {
                    bool acted = false;
                    // 사람은 바빠도 가끔(20초마다) 가게를 들여다봄 — 이게 없으면 후반에 손이 서빙에만 묶여 아무것도 안 삼
                    if (_s.PlaySeconds >= nextShop) { nextShop = _s.PlaySeconds + 20; acted = Decorate(buys, decor, ref decorIdx); }
                    var ready = _s.Tickets.FirstOrDefault(t => t.State == TicketState.Ready);
                    if (!acted && ready != null) acted = _s.Serve(ready);
                    if (!acted)
                    {
                        var startable = _s.Tickets.FirstOrDefault(t => t.State == TicketState.Waiting && _s.StationHasRoom(t.Station));
                        if (startable != null) acted = _s.StartTicket(startable);
                    }
                    if (!acted && _s.Dishes.Count > 0) acted = _s.ClearDish(_s.Dishes[0].Seat);
                    if (!acted) acted = Decorate(buys, decor, ref decorIdx);
                    if (acted) { taps++; tapsThisMin++; hand = handGap; }
                    else idleTicksThisMin++;
                }
                if (_maxStationsAt < 0 && _db.Stations.All(st => _s.StationLevel(st.id) >= _s.MaxStationLevel)) _maxStationsAt = _s.PlaySeconds;
                if (_maxStaffAt < 0 && _db.Config.staff.All(d => _s.StaffLevel(d.id) > 0 && _s.StaffUpgradeCost(d.id) < 0)) _maxStaffAt = _s.PlaySeconds;
                if (step % 600 == 0)
                {
                    int m = step / 600;
                    log.Add($"{m,2}분 | 코인 {_s.Coins,5} | 손님 누적 {_s.Metrics.guestsServed,4} | 좌석 {_s.SeatCount,2} | 분위기 {_s.Atmosphere,3} (간격 {_s.ArrivalInterval:0.0}초, 팁 {_s.AtmosphereTip:P0}) | 숲 {_s.ThemeCount("forest")} | 터치/분 {tapsThisMin,3} | 할 일 없는 시간 {idleTicksThisMin * dt / 60:P0} | 평균 대기 주문 {waitingSum / (double)waitingTicks:0.0} | 바닥 {W}×{H} | 직원 {_db.Config.staff.Count(d => _s.StaffLevel(d.id) > 0)} | 손님 {_db.Guests.Count(g => _s.IsGuestUnlocked(g))} | 친구 {_db.Guests.Count(g => _s.AffectionLevel(g.id) >= 2)} | 단짝 {_db.Guests.Count(g => _s.AffectionLevel(g.id) >= 3)} | 재화 {_s.Tokens("forest") + _s.Tokens("ocean") + _s.Tokens("retro")} | 정원 {_s.GardenItems.Count()}/{_s.OpenPlots} | 마을 {_s.VillageLevel}/{_s.VillageCount}");
                    csv.Add(string.Join(",", m, _s.Coins, _s.Metrics.coinsEarned, _s.Metrics.guestsServed, _s.SeatCount, H, _s.Atmosphere,
                        _db.Stations.Average(st => _s.StationLevel(st.id)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                        _db.Config.staff.Sum(d => _s.StaffLevel(d.id)), _db.Guests.Count(g => _s.IsGuestUnlocked(g)),
                        _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 2), _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 3),
                        (int)Math.Round(idleTicksThisMin * dt / 60 * 100), tapsThisMin, _s.OpenPlots, _s.GardenItems.Count(), _s.GardenItems.Count(id => _db.GetFurniture(id).IsPremium), Enumerable.Range(0, GameSession.MaxPlots).Sum(i => _s.PlotLevel(i)), _s.Metrics.gardenGifts, _s.Tokens("forest") + _s.Tokens("ocean") + _s.Tokens("retro"), _s.Metrics.cropsHarvested, _s.Metrics.ingredientsUsed, _s.VillageLevel, _s.BeanGrade));
                    tapsThisMin = 0; idleTicksThisMin = 0; waitingSum = 0; waitingTicks = 0;
                }
            }
            foreach (var l in log) TestContext.WriteLine(l);
            TestContext.WriteLine("구매 기록: " + string.Join(", ", buys));
            TestContext.WriteLine($"총 터치 {taps}, 최대 대기 주문 {maxWaiting}, 빠른 서빙 {_s.Metrics.fastServes}/{_s.Metrics.guestsServed}, 못 받고 돌아감 {_s.Metrics.guestsLeftUnserved}");
            var mm = _s.Metrics;
            string Mm(double sec) => sec < 0 ? "-" : $"{sec / 60:0.0}분";
            TestContext.WriteLine($"[성장] 손님 2무리 {Mm(mm.guestStage1At)} · 3무리 {Mm(mm.guestStage2At)} · 기구 전부 Lv{_s.MaxStationLevel} {Mm(_maxStationsAt)} · 직원 전부 최고 {Mm(_maxStaffAt)} · 최고 단계 손님 {_db.Guests.Count(g => _s.IsGuestUnlocked(g))}/24");
            TestContext.WriteLine($"[M4] 첫 확장 {mm.firstExpandAt / 60:0.0}분 · 바닥 {W}×{H} · 첫 직원 {(mm.firstStaffAt < 0 ? "-" : (mm.firstStaffAt / 60).ToString("0.0") + "분")} · 기구 Lv {string.Join("/", _db.Stations.Select(st => _s.StationLevel(st.id)))} · 직원 일 {mm.staffActions} · 남은 코인 {_s.Coins} · 오프라인 1시간 {_s.CalculateOffline(3600)}");
            TestContext.WriteLine($"[마을] 첫 건물 {Mm(_villageFirstAt)} · 다 지음 {Mm(_villageDoneAt)} · {_s.VillageLevel}/{_s.VillageCount} · 원두 1등급 {Mm(_beanFirstAt)} · 최고 {Mm(_beanMaxAt)} ({_s.BeanGrade}/{_s.MaxBeanGrade})");
            string Mn(double sec) => sec < 0 ? "-" : $"{sec / 60:0.0}분";
            int friends = _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 2), besties = _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 3);
            TestContext.WriteLine($"[M3] 첫 친구 {Mn(mm.firstFriendAt)} · 첫 레시피 서빙 {Mn(mm.firstRecipeAt)} · 첫 상위 가구 {Mn(mm.firstPremiumAt)} · 친구 {friends}/24 · 단짝 {besties}/24 · 하트 {mm.heartsEarned} · 재화 번 것 {mm.tokensEarned} (남은 도토리 {_s.Tokens("forest")} 조개 {_s.Tokens("ocean")} 티켓 {_s.Tokens("retro")})");
            var save = _s.ToSaveData(0);
            // 경제 모델(tools/economy/build_econ_v3.py)용 분 단위 기록
            string tlDir = Environment.GetEnvironmentVariable("SIM_TIMELINE_DIR");
            if (!string.IsNullOrEmpty(tlDir)) File.WriteAllLines(Path.Combine(tlDir, $"timeline_{minutes}.csv"), csv);
            string outPath = Environment.GetEnvironmentVariable("SIM_LAYOUT_OUT");
            if (!string.IsNullOrEmpty(outPath)) File.WriteAllText(outPath, JsonSerializer.Serialize(save, Opt));
        }

        /// <summary>꾸미기: 테이블 2개 더(각 의자 4) → 장식. 누를 때마다 한 동작(산 뒤 놓기까지 한 번에 친다).</summary>
        private bool Decorate(List<string> buys, string[] decor, ref int decorIdx)
        {
            string M() => $"{_s.PlaySeconds / 60:0.0}분";
            // 0) 텃밭 (2026-11-05): 다 자란 밭 수확, 빈 밭에 심기 (SIM_NO_CROPS=1이면 텃밭 안 함 — 비교용)
            bool noCrops = Environment.GetEnvironmentVariable("SIM_NO_CROPS") == "1";
            for (int i = 0; i < _s.OpenPlots && !noCrops; i++)
            {
                if (_s.IsRipe(i)) { _s.Harvest(i); return true; }
                if (_s.CropAt(i) != null && !_s.IsPlanted(i) && _s.Plant(i)) return true;
            }
            // 1) 테이블 옆 빈 칸에 의자
            if (_s.Coins >= 40 && _s.Layout.Tables.Any(t => Neigh(t).Any(_s.Layout.IsEmpty)))
            {
                if (_s.Buy("basic_chair") && TryPlace("basic_chair", c => _s.Layout.HasAdjacentTable(c))) { buys.Add($"의자({M()})"); return true; }
                if (_s.Inventory.Contains("basic_chair")) { _s.Inventory.Remove("basic_chair"); _s.DebugAddCoins(40); }
            }
            // 2) 테이블: 사방이 빈 칸 (바닥 크기마다 넣을 수 있는 만큼)
            bool tableFits = false;
            for (int x = 1; x < W - 1 && !tableFits; x++) for (int y = 1; y < H - 1 && !tableFits; y++)
            { var c = new Cell(x, y); tableFits = _s.Layout.IsEmpty(c) && Neigh(c).All(_s.Layout.IsEmpty); }
            if (tableFits && _s.Coins >= 120)
            {
                if (_s.Buy("table") && TryPlace("table", c => Neigh(c).All(_s.Layout.IsEmpty) && c.X > 0 && c.Y > 0 && c.X < W - 1 && c.Y < H - 1)) { buys.Add($"테이블({M()})"); return true; }
                if (_s.Inventory.Contains("table")) { _s.Inventory.Remove("table"); _s.DebugAddCoins(120); }
            }
            // 3) 바닥 확장 (v3-M4): 테이블 놓을 데가 없으면 넓히기 — 모으는 동안은 장식을 안 삼
            bool saving = !tableFits && _s.NextExpandCost > 0;
            if (saving && _s.Expand()) { buys.Add($"확장{W}×{H}({M()})"); return true; }
            // 4) 토핑대 (v3-M3)
            if (_s.Layout.Tables.Count >= 3 && !_s.OwnsStation("topping") && _s.BuyStation("topping")) { buys.Add($"토핑대({M()})"); return true; }
            // 5) 직원 (v3-M4): 바닥을 다 넓힌 뒤, 또는 확장 비용의 절반을 넘게 모았을 때
            foreach (var d in _db.Config.staff)
                if ((!saving || _s.Coins >= _s.NextExpandCost / 2 + d.hireCost) && _s.CanHire(d) && _s.Hire(d.id)) { buys.Add($"직원 {d.id}({M()})"); return true; }
            // 6) 기구 업그레이드: 가장 낮은 레벨부터 (모으는 동안은 2레벨까지만)
            var up = _db.Stations.Where(st => _s.StationUpgradeCost(st.id) > 0).OrderBy(st => _s.StationLevel(st.id)).FirstOrDefault();
            if (up != null && (!saving || _s.StationLevel(up.id) < 2) && _s.UpgradeStation(up.id)) { buys.Add($"{up.id} Lv{_s.StationLevel(up.id)}({M()})"); return true; }
            // 7) 직원 레벨업 (v3-M4)
            if (!saving)
                foreach (var d in _db.Config.staff)
                    if (_s.StaffUpgradeCost(d.id) > 0 && _s.UpgradeStaff(d.id)) { buys.Add($"직원 {d.id} Lv{_s.StaffLevel(d.id)}({M()})"); return true; }
            if (saving) return false;
            // 8) 정원 (C안, 2026-11-05): 가꾸기 단계를 올리고, 빈 빈터에 정원 가구 (재화 가구가 되면 그것부터, 아니면 분위기/가격이 좋은 순)
            if (_s.NextGardenCost > 0 && _s.Coins >= _s.NextGardenCost && _s.UpgradeGarden()) { buys.Add($"정원{_s.OpenPlots}({M()})"); return true; }
            int freePlot = Enumerable.Range(0, _s.OpenPlots).Where(i => _s.GardenAt(i) == null).DefaultIfEmpty(-1).First();
            if (freePlot >= 0)
            {
                bool wantCrop = Environment.GetEnvironmentVariable("SIM_NO_CROPS") != "1" && _s.GardenItems.Count(id => _db.GetFurniture(id).IsCrop) < 2;
                var g = _db.Furniture.Where(f => f.IsGarden && _s.CanAfford(f) && !_s.GardenItems.Contains(f.id) && (wantCrop ? f.IsCrop : !f.IsCrop))
                    .OrderByDescending(f => f.IsPremium).ThenByDescending(f => f.id == "coffee_tree").ThenByDescending(f => f.atmosphere / (float)Math.Max(1, f.price)).FirstOrDefault();
                if (g != null && _s.Buy(g.id) && _s.PlaceGarden(_s.Inventory.IndexOf(g.id), freePlot)) { buys.Add($"🌿{g.id}({M()})"); return true; }
            }
            else if (_s.OpenPlots > 0)   // 빈터가 다 찼으면: 재화 정원 가구가 되면 가장 약한 것과 바꿈
            {
                var prem = _db.Furniture.FirstOrDefault(f => f.IsGarden && f.IsPremium && _s.CanAfford(f) && !_s.GardenItems.Contains(f.id));
                if (prem != null)
                {
                    int weak = Enumerable.Range(0, _s.OpenPlots).OrderBy(i => _db.GetFurniture(_s.GardenAt(i)).atmosphere).First();
                    if (_db.GetFurniture(_s.GardenAt(weak)).atmosphere < prem.atmosphere && _s.Buy(prem.id))
                    {
                        _s.RecallGarden(weak);
                        _s.PlaceGarden(_s.Inventory.IndexOf(prem.id), weak);
                        buys.Add($"🌿★{prem.id}({M()})");
                        return true;
                    }
                }
            }
            // 9) 빈터 다듬기 (2026-11-05): 가구가 놓인 빈터 중 레벨이 가장 낮은 곳부터
            bool noPlots = Environment.GetEnvironmentVariable("SIM_NO_PLOTS") == "1";   // 비교용: 빈터 다듬기 끄기
            var plotUp = noPlots ? -1 : Enumerable.Range(0, _s.OpenPlots).Where(i => _s.GardenAt(i) != null && _s.CanUpgradePlot(i)).OrderBy(i => _s.PlotLevel(i)).DefaultIfEmpty(-1).First();
            if (plotUp >= 0 && _s.UpgradePlot(plotUp)) { buys.Add($"빈터{plotUp}Lv{_s.PlotLevel(plotUp)}({M()})"); return true; }
            // 11) 원두 가게 (2026-11-06): 열리면, 코인이 다음 등급 값의 1.5배 넘게 있을 때 (SIM_NO_BEANS=1이면 안 함 — 비교용)
            if (Environment.GetEnvironmentVariable("SIM_NO_BEANS") != "1" && _s.NextBeanCost >= 0 && _s.Coins >= _s.NextBeanCost * 1.5 && _s.UpgradeBeans())
            { buys.Add($"☕원두{_s.BeanGrade}({M()})"); if (_s.BeanGrade == 1) _beanFirstAt = _s.PlaySeconds; if (_s.NextBeanCost < 0) _beanMaxAt = _s.PlaySeconds; return true; }
            // 10) 마을 가꾸기 (2026-11-05, 후반 코인 쓸 곳): 직원을 다 올린 뒤, 또는 코인이 다음 건물 값의 2배 넘게 쌓이면
            var nv = _s.NextVillage;
            if (nv != null && _s.VillageUnlocked && (_maxStaffAt >= 0 || _s.Coins >= nv.cost * 2) && _s.BuildVillage())
            { buys.Add($"🏘{nv.id}({M()})"); if (_villageFirstAt < 0) _villageFirstAt = _s.PlaySeconds; if (_s.NextVillage == null) _villageDoneAt = _s.PlaySeconds; return true; }
            // 4) 상위 가구 (v3-M3): 재화가 모이면 바로. 벽 쪽 빈 칸이 없으면 기본 장식 하나를 빼고 그 자리에
            // (2026-11-05) 같은 상위 가구를 수백 번 사던 봇 버릇을 막음 — 사람은 종류마다 한두 개 (재화가 거기 다 빠져 다른 목표를 못 봄)
            int Owned(string id) => _s.Layout.AllItems().Count(kv => kv.Value == id) + _s.Inventory.Count(x => x == id);
            foreach (var p in _db.Furniture.Where(f => f.IsPremium && !f.IsGarden && Owned(f.id) < 2 && _s.CanAfford(f)))
            {
                bool Wall(Cell c) => !_s.Layout.HasAdjacentTable(c) && (c.X == 0 || c.Y == 0 || c.X == W - 1 || c.Y == H - 1);
                if (!_s.Buy(p.id)) continue;
                if (!TryPlace(p.id, Wall))
                {
                    var swap = _s.Layout.Furniture.Where(kv => Wall(kv.Key) && !(_db.GetFurniture(kv.Value)?.IsPremium ?? true) && !(_db.GetFurniture(kv.Value)?.IsSeat ?? true))
                        .Select(kv => kv.Key).Cast<Cell?>().FirstOrDefault();
                    if (swap.HasValue) { _s.Recall(swap.Value); _s.PlaceFromInventory(_s.Inventory.IndexOf(p.id), swap.Value); }
                }
                buys.Add($"★{p.id}({M()})");
                return true;
            }
            // 5) 장식: 벽 쪽(x==0 또는 y==0)부터
            if (_s.OwnsStation("topping"))
            {
                var id = decor[decorIdx % decor.Length];
                var def = _db.GetFurniture(id);
                if (_s.Coins >= def.price)
                {
                    if (_s.Buy(id) && TryPlace(id, c => !_s.Layout.HasAdjacentTable(c) && (c.X == 0 || c.Y == 0 || c.X == W - 1 || c.Y == H - 1)))
                    { buys.Add($"{id}({M()})"); decorIdx++; return true; }
                    if (_s.Inventory.Contains(id)) { _s.Inventory.Remove(id); _s.DebugAddCoins(def.price); decorIdx++; }
                }
            }
            return false;
        }

        private static IEnumerable<Cell> Neigh(Cell c) => new[] { new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y + 1), new Cell(c.X, c.Y - 1) };
    }
}

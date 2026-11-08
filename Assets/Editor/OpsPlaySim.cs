using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TodayDangol.Game;
using TodayDangol.Logic;

/// <summary>
/// v5 운영 모드 봇 시뮬 (2026-11-08, 사용자 "템포 맞춰줘"): 손님이 카페로 와서 주문하는 운영 모드를 '하루 N분 × D일' 플레이.
/// tools/LogicTests/PlaySessionSim(v3 봇, dotnet)의 손을 옮김: 0.7초에 한 번 누름 — 서빙 > 주문표 넣기 > 빈 그릇 > (20초마다·할 일 없으면) 가게.
/// 가게 순서: 마을 밭 수확·심기 → 의자 → 테이블 → (자리 없으면) 카페 넓히기 → 토핑대 → 직원 → 기구 올리기 → 직원 올리기 → 상위 가구 → 장식.
/// v5에서 정리할 v3 기능(정원 빈터·마을 가꾸기·원두 가게)은 안 씀. 하루가 끝나면 남은 시간 = 꺼 둔 시간(오프라인 받기, 밭은 자람).
/// 결과: tools/economy/sim/ops_days.csv · ops_summary.txt. 봇이 해냈다고 사람에게 쉬운 건 아님 — 사람 시간은 봇 × 2.5로 어림 (CLAUDE.md).
/// 사용 (Unity MCP RunCommand): OpsPlaySim.Run(14, 30, 42)
/// </summary>
public static class OpsPlaySim
{
    private const float Dt = 0.1f, HandGap = 0.7f;

    public static string Run(int days = 14, int minutesPerDay = 30, int seed = 42, string outDir = "tools/economy/sim")
    {
        var db = GameDataLoader.Load();
        db.Config.town.guestsInTown = false;                       // 운영 모드
        db.Config.shift.enabled = false;                           // v3 주문표 운영 봇 (v5 영업은 따로 잼)
        var s = new GameSession(db, seed);
        var bot = new Bot(s);
        var rows = new List<string> { Bot.CsvHeader };
        var watch = System.Diagnostics.Stopwatch.StartNew();       // Unity가 멈추지 않게: 3분 넘으면 거기까지만
        for (int day = 1; day <= days; day++)
        {
            if (watch.Elapsed.TotalSeconds > 180) { rows.Add($"# {day}일째에서 시간 초과로 멈춤"); break; }
            bot.BeginDay();
            for (int step = 0; step < minutesPerDay * 600; step++) { s.Tick(Dt); bot.Step(Dt); }
            rows.Add(bot.DayRow(day));
            if (day < days)
            {
                s.CalculateOffline(24 * 3600 - minutesPerDay * 60);
                bot.Offline(s.ClaimOffline(1f));
            }
        }
        Directory.CreateDirectory(outDir);
        File.WriteAllLines(Path.Combine(outDir, "ops_days.csv"), rows, new UTF8Encoding(false));
        var summary = bot.Summary(days, minutesPerDay);
        File.WriteAllText(Path.Combine(outDir, "ops_summary.txt"), summary, new UTF8Encoding(false));
        return summary;
    }

    private class Bot
    {
        private readonly GameSession S;
        private float _hand;
        private double _nextShop = 20, _nextIdleShop;
        private double Min => S.PlaySeconds / 60.0;
        private readonly Dictionary<string, double> _ms = new Dictionary<string, double>();
        private readonly List<string> _buys = new List<string>();
        private long _offline, _spentFurniture, _spentStations, _spentStaff, _spentExpand, _spentSeeds;
        private int _servedDay0, _leftDay0, _taps, _idle, _free;
        private long _earnedDay0;
        private const int MaxTables = 10;     // 꾸밀 자리를 남김 (사람은 테이블로 바닥을 다 채우지 않음)
        private long _spentDecor;
        private double _lastDecor;
        private bool _decorBlocked;
        private readonly Dictionary<string, int> _whyFail = new Dictionary<string, int>();   // 바닥 장식 놓을 데가 없으면 넓히기를 모음

        public Bot(GameSession s) { S = s; }
        public void Offline(long n) => _offline += n;
        private void Mark(string k) { if (!_ms.ContainsKey(k)) _ms[k] = Min; }
        private CafeLayout L => S.EditLayout;             // 놓는 곳: 카페 또는 집 (꾸미기 화면의 카페/집 전환)
        private int W => L.Width;
        private int H => L.Height;
        private Cell Entrance => new Cell(S.Layout.Width / 2, S.Layout.Height);
        private readonly HashSet<string> _sold = new HashSet<string>();     // 바꿔 놓으려고 판 가구 (다시 안 삼)
        private int _soldN, _swapN, _homeN;
        private long _soldCoins;

        public void BeginDay() { _servedDay0 = S.Metrics.guestsServed; _leftDay0 = S.Metrics.guestsLeftUnserved; _earnedDay0 = S.Metrics.coinsEarned; }

        private readonly SortedDictionary<int, string> _repAt = new SortedDictionary<int, string>();
        private static readonly int[] RepMarks = { 3, 5, 8, 10, 15, 20, 30, 45, 60, 75, 90, 105, 120, 150, 180, 210, 240, 300, 360, 420 };

        public void Step(float dt)
        {
            int m = (int)Min;
            if (Array.IndexOf(RepMarks, m) >= 0 && !_repAt.ContainsKey(m)) _repAt[m] = $"{m}분 {S.Reputation}";
            if (S.Metrics.itemsBought > 0) Mark("첫 가구 사기");
            if (S.FriendCount >= 1) Mark("첫 친구");
            if (S.OwnsStation("topping")) Mark("토핑대(레시피)");
            if (S.TownStage >= 1) Mark("마을 1단계(과수원)");
            if (S.TownStage >= 2) Mark("마을 2단계(장터)");
            if (S.GuestStage >= 1) Mark("손님 무리 2");
            if (S.GuestStage >= 2) Mark("손님 무리 3");
            if (S.FloorLevel >= 1) Mark("첫 카페 넓히기");
            if (S.Config.staff.Any(d => S.StaffLevel(d.id) > 0)) Mark("첫 직원");
            if (S.IsAutomated) Mark("자동화(오프라인 코인)");
            if (S.Db.Guests.Any(g => S.AffectionLevel(g.id) >= 3)) Mark("첫 단짝");
            foreach (var t in S.Config.town.furnitureTiers)
                if (t.items.Count > 0 && !S.LockedByTier(t.items[0])) Mark("새 가구 " + t.nameKey.Replace("tier.", ""));
            if (S.OwnedHats.Count > 0) Mark("첫 사장님 모자");

            _hand -= dt;
            if (_hand > 0f) return;
            _free++;
            bool acted = false;
            if (S.PlaySeconds >= _nextShop) { _nextShop = S.PlaySeconds + 20; acted = Shop(); }
            var ready = S.Tickets.FirstOrDefault(t => t.State == TicketState.Ready);
            if (!acted && ready != null) acted = S.Serve(ready);
            if (!acted)
            {
                var st = S.Tickets.FirstOrDefault(t => t.State == TicketState.Waiting && S.StationHasRoom(t.Station));
                if (st != null) acted = S.StartTicket(st);
            }
            if (!acted && S.Dishes.Count > 0) acted = S.ClearDish(S.Dishes[0].Seat);
            if (!acted && S.PlaySeconds >= _nextIdleShop) { _nextIdleShop = S.PlaySeconds + 3; acted = Shop(); }
            if (acted) { _taps++; _hand = HandGap; } else _idle++;
        }

        private bool Walk(Cell c)
        {
            if (c.Y == S.Layout.Height && c.X >= 0 && c.X < S.Layout.Width) return true;
            if (!S.Layout.InBounds(c) || S.Layout.IsTable(c)) return false;
            var f = S.Layout.FurnitureAt(c);
            return f == null || f.EndsWith("rug");
        }
        private bool PathsOk() => S.EditSpace == CafeSpace.Home || S.SeatCells().All(seat => GridPath.Find(Entrance, seat, Walk) != null);
        private static IEnumerable<Cell> Neigh(Cell c) => new[] { new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y + 1), new Cell(c.X, c.Y - 1) };

        // 놓기 실패한 가구는 배치가 바뀔 때까지 다시 안 해 봄 (길 찾기를 0.7초마다 칸 전체에 돌리면 Unity가 멈춤)
        private readonly Dictionary<string, string> _failAt = new Dictionary<string, string>();
        private string LayoutKey => $"{S.Layout.Width}x{S.Layout.Height}:{S.Layout.AllItems().Count()}:{S.Layout.Tables.Count}:{S.Home.AllItems().Count()}:{S.IsHomeUnlocked}:{S.Inventory.Count}";
        private int Owned(string id) => S.Layout.AllItems().Count(kv => kv.Value == id) + S.Home.AllItems().Count(kv => kv.Value == id) + S.Inventory.Count(x => x == id);

        private bool TryPlace(string id, Func<Cell, bool> good)
        {
            var def = S.Db.GetFurniture(id);
            var cells = new List<Cell>();
            if (def.IsWall) { for (int x = -1; x <= W; x++) for (int y = -1; y < H; y++) { var c = new Cell(x, y); if (L.CanHang(c) && L.WallAt(c) == null) cells.Add(c); } }
            else if (def.IsTabletop) cells.AddRange(L.Tables.Where(t => L.TabletopAt(t) == null));
            else for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { var c = new Cell(x, y); if (L.IsEmpty(c) && good(c)) cells.Add(c); }
            if (cells.Count == 0) _whyFail["칸 없음 " + def.kind] = _whyFail.TryGetValue("칸 없음 " + def.kind, out var n0) ? n0 + 1 : 1;
            // 바닥은 칸 순서대로면 왼쪽 줄(통로)만 6번 해 보고 막혀서, 벽에 붙은 칸 먼저 + 바닥 전체에 고르게 섞어 15칸
            if (def.IsFloor && !def.IsTabletop) cells = cells.OrderBy(c => (c.X == 0 || c.X == W - 1 || c.Y == 0) ? 0 : 1).ThenBy(c => (c.X * 7919 + c.Y * 104729) % 97).ToList();
            foreach (var c in cells.Take(15))
            {
                int idx = S.Inventory.IndexOf(id);
                if (idx < 0 || !S.PlaceFromInventory(idx, c)) { _whyFail["놓기 거절"] = _whyFail.TryGetValue("놓기 거절", out var n1) ? n1 + 1 : 1; continue; }
                if (!def.IsFloor || PathsOk()) return true;
                _whyFail["길 막힘"] = _whyFail.TryGetValue("길 막힘", out var n2) ? n2 + 1 : 1;
                S.Recall(c);
            }
            return false;
        }

        private bool BuyPlace(string id, Func<Cell, bool> good, string label)
        {
            var d = S.Db.GetFurniture(id);
            if (d == null || !S.CanAfford(d)) return false;
            if (_failAt.TryGetValue(id, out var k) && k == LayoutKey) return false;
            long b = S.Coins;
            if (!S.Buy(id)) return false;
            if (TryPlace(id, good)) { _spentFurniture += b - S.Coins; _buys.Add($"{label}({Min:0})"); return true; }
            S.Inventory.Remove(id); S.DebugAddCoins((int)(b - S.Coins));          // 놓을 데가 없으면 안 산 것으로
            _failAt[id] = LayoutKey;
            return false;
        }

        /// <summary>가게·마을 한 동작 (산 뒤 놓기까지 한 번).</summary>
        private bool Shop()
        {
            // 0) 마을 밭: 수확 → 심기 (마을로 걸어가 누르는 사람 — 20초마다 한 번 들여다봄)
            for (int i = 0; i < S.TownBedCount; i++)
                if (S.TownBedOpen(i) && S.TownBedRipe(i)) { S.HarvestTownBed(i); return true; }
            for (int i = 0; i < S.TownBedCount; i++)
                if (S.CanPlantTownBed(i)) { long b = S.Coins; if (S.PlantTownBed(i)) { _spentSeeds += b - S.Coins; return true; } }
            // 1) 테이블 옆 빈 칸에 의자
            if (S.Layout.Tables.Any(t => Neigh(t).Any(S.Layout.IsEmpty)) && BuyPlace("basic_chair", c => S.Layout.HasAdjacentTable(c), "의자")) return true;
            // 2) 테이블 (사방이 빈 칸)
            bool tableFits = false;
            for (int x = 1; x < W - 1 && !tableFits; x++) for (int y = 1; y < H - 1 && !tableFits; y++)
            { var c = new Cell(x, y); tableFits = S.Layout.IsEmpty(c) && Neigh(c).All(S.Layout.IsEmpty); }
            if (tableFits && S.Layout.Tables.Count < MaxTables && BuyPlace("table", c => Neigh(c).All(S.Layout.IsEmpty) && c.X > 0 && c.Y > 0 && c.X < W - 1 && c.Y < H - 1, "테이블")) return true;
            // 3) 자리가 없으면 넓히기 (모으는 동안은 장식 안 삼)
            bool saving = (!tableFits && S.Layout.Tables.Count < MaxTables || _decorBlocked) && S.NextExpandCost > 0;
            if (saving) { long b = S.Coins; if (S.Expand()) { _decorBlocked = false; _spentExpand += b - S.Coins; _buys.Add($"넓히기({Min:0})"); return true; } }
            // 4) 토핑대
            if (S.Layout.Tables.Count >= 3 && !S.OwnsStation("topping")) { long b = S.Coins; if (S.BuyStation("topping")) { _spentStations += b - S.Coins; _buys.Add($"토핑대({Min:0})"); return true; } }
            // 5) 직원 (넓히기 모으는 중이면 확장 비용 절반을 넘게 모았을 때만)
            foreach (var d in S.Config.staff)
                if ((!saving || S.Coins >= S.NextExpandCost / 2 + d.hireCost) && S.CanHire(d)) { long b = S.Coins; if (S.Hire(d.id)) { _spentStaff += b - S.Coins; _buys.Add($"직원 {d.id}({Min:0})"); return true; } }
            // 6) 기구 올리기 (낮은 레벨부터, 모으는 중엔 2레벨까지)
            var up = S.Db.Stations.Where(st => S.StationUpgradeCost(st.id) > 0).OrderBy(st => S.StationLevel(st.id)).FirstOrDefault();
            if (up != null && (!saving || S.StationLevel(up.id) < 2)) { long b = S.Coins; if (S.UpgradeStation(up.id)) { _spentStations += b - S.Coins; return true; } }
            // 7) 직원 올리기
            if (!saving)
                foreach (var d in S.Config.staff)
                    if (S.StaffUpgradeCost(d.id) > 0) { long b = S.Coins; if (S.UpgradeStaff(d.id)) { _spentStaff += b - S.Coins; return true; } }
            if (saving) return false;
            // 8) 꾸미기: 아직 없는 가구를 싼 것부터 하나씩 — 카페에 자리가 없으면 집에 (하우징 플레이어)
            bool IsDecor(FurnitureDef f) => !f.IsGarden && !f.IsTable && !(f.IsSeat && !f.IsPremium);
            var next = S.Db.Furniture.Where(f => IsDecor(f) && S.IsFurnitureUnlocked(f) && Owned(f.id) == 0 && !_sold.Contains(f.id)
                                                 && !(_failAt.TryGetValue(f.id, out var fk) && fk == LayoutKey))
                                     .OrderBy(f => S.PriceOf(f)).FirstOrDefault();
            if (next != null && S.CanAfford(next))
            {
                string label = (next.IsPremium ? "★" : "") + next.id;
                if (BuyPlace(next.id, c => true, label)) { _spentDecor += S.PriceOf(next); _lastDecor = Min; return true; }
                if (S.IsHomeUnlocked)
                {
                    _failAt.Remove(next.id);
                    S.SetEditSpace(CafeSpace.Home);
                    bool ok = BuyPlace(next.id, c => true, "집:" + label);
                    S.SetEditSpace(CafeSpace.Cafe);
                    if (ok) { _homeN++; _spentDecor += S.PriceOf(next); _lastDecor = Min; return true; }
                    _failAt[next.id] = LayoutKey;
                }
                if (next.IsFloor && !next.IsTabletop) _decorBlocked = true;
            }
            // 9) 바꿔 놓기: 카페 바닥이 꽉 차고 더 넓힐 수 없으면, 분위기가 가장 낮은 장식을 회수해 팔고 그 칸에 더 좋은 가구 (되팔기)
            if (_decorBlocked && S.NextExpandCost <= 0)
            {
                var best = S.Db.Furniture.Where(f => IsDecor(f) && f.IsFloor && !f.IsTabletop && S.IsFurnitureUnlocked(f) && Owned(f.id) == 0 && !_sold.Contains(f.id) && S.CanAfford(f))
                                         .OrderByDescending(f => f.atmosphere).FirstOrDefault();
                if (best != null)
                {
                    var worst = S.Layout.AllItems().Where(kv => S.Layout.FurnitureAt(kv.Key) == kv.Value)
                                 .Select(kv => (cell: kv.Key, def: S.Db.GetFurniture(kv.Value)))
                                 .Where(x => x.def != null && IsDecor(x.def) && !x.def.IsSeat && !S.IsLocked(x.cell) && x.def.atmosphere < best.atmosphere)
                                 .OrderBy(x => x.def.atmosphere).FirstOrDefault();
                    if (worst.def != null && S.Recall(worst.cell))
                    {
                        long b0 = S.Coins;
                        if (S.SellFromInventory(worst.def.id)) { _soldN++; _soldCoins += S.Coins - b0; _sold.Add(worst.def.id); }
                        var spot = worst.cell;
                        if (BuyPlace(best.id, c => c.Equals(spot), "↻" + best.id)) { _swapN++; _spentDecor += S.PriceOf(best); _lastDecor = Min; return true; }
                        return true;   // 판 것만으로도 한 동작
                    }
                }
            }
            return false;
        }

        public const string CsvHeader = "day,playMin,coins,earnedDay,servedDay,leftDay,reputation,townStage,guestStage,seats,tables,floor,atmosphere,staff,stationLvAvg,friends,besties,hats,idlePct";

        public string DayRow(int day)
        {
            var owned = S.Db.Stations.Where(x => S.OwnsStation(x.id)).ToList();
            double lv = owned.Count > 0 ? owned.Average(x => S.StationLevel(x.id)) : 0;
            double idle = _free > 0 ? 100.0 * _idle / _free : 0; _idle = _free = 0;
            return string.Join(",", day, Min.ToString("0"), S.Coins, S.Metrics.coinsEarned - _earnedDay0, S.Metrics.guestsServed - _servedDay0, S.Metrics.guestsLeftUnserved - _leftDay0,
                S.Reputation, S.TownStage, S.GuestStage, S.SeatCount, S.Layout.Tables.Count, S.FloorLevel, S.Atmosphere,
                S.Config.staff.Sum(d => S.StaffLevel(d.id)), lv.ToString("0.0"),
                S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 2), S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 3), S.OwnedHats.Count, idle.ToString("0"));
        }

        public string Summary(int days, int perDay)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"운영 모드 봇 시뮬: 하루 {perDay}분 × {days}일 (플레이 {Min:0}분)");
            sb.AppendLine($"끝: 코인 {S.Coins:N0} · 소문 {S.Reputation} · 마을 {S.TownStage}단계 · 손님 무리 {S.GuestStage} · 좌석 {S.SeatCount} · 테이블 {S.Layout.Tables.Count} · 넓이 {S.FloorLevel} · 분위기 {S.Atmosphere} · 모자 {S.OwnedHats.Count}");
            sb.AppendLine($"서빙 {S.Metrics.guestsServed} · 못 받고 간 손님 {S.Metrics.guestsLeftUnserved} · 친구 {S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 2)} · 단짝 {S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 3)} · 누름 {_taps}");
            sb.AppendLine($"번 코인 {S.Metrics.coinsEarned:N0} (오프라인 {_offline:N0}) · 쓴 코인: 가구 {_spentFurniture:N0}(꾸미기 {_spentDecor:N0}) · 기구 {_spentStations:N0} · 직원 {_spentStaff:N0} · 넓히기 {_spentExpand:N0} · 씨앗 {_spentSeeds:N0}");
            sb.AppendLine("이정표(플레이 분): " + string.Join(" · ", _ms.OrderBy(k => k.Value).Select(k => $"{k.Key} {k.Value:0}")));
            int OwnedN(string id) => Owned(id);
            var deco = S.Db.Furniture.Where(f => !f.IsGarden && !f.IsTable && !(f.IsSeat && !f.IsPremium)).ToList();
            sb.AppendLine($"꾸미기 가구 {deco.Count(f => OwnedN(f.id) > 0)}/{deco.Count}종 · 남은 것 중 싼 것: " + string.Join(", ", deco.Where(f => OwnedN(f.id) == 0).OrderBy(f => S.PriceOf(f)).Take(6).Select(f => $"{f.id} {S.PriceOf(f)}{(S.IsFurnitureUnlocked(f) ? "" : "(잠김)")}")));
            var left = deco.Where(f => OwnedN(f.id) == 0).ToList();
            sb.AppendLine($"못 산 것 {left.Count}: 벽 {left.Count(f => f.IsWall)} · 잠김 {left.Count(f => !S.IsFurnitureUnlocked(f))} · 재화 모자람 {left.Count(f => f.IsPremium && S.Tokens(f.theme) < f.tokenCost)} · 상위 {left.Count(f => f.IsPremium)} · 나머지: " + string.Join(", ", left.Where(f => !f.IsWall).Select(f => $"{f.id}({f.kind},{S.PriceOf(f)},{f.tokenCost})")));
            sb.AppendLine($"재화: " + string.Join(", ", new[] { "forest", "ocean", "retro" }.Select(t => $"{t} {S.Tokens(t)}")) + $" · 마지막 꾸미기 {_lastDecor:0}분");
            sb.AppendLine($"집에 놓음 {_homeN} · 바꿔 놓기 {_swapN} · 판 것 {_soldN}개 +{_soldCoins:N0} · 집 아늑함 {S.Coziness} · 오프라인 보너스 {S.OfflineBonusHours:0.0}시간");
            sb.AppendLine("놓기 실패: " + string.Join(", ", _whyFail.Select(k => $"{k.Key} {k.Value}")) + $" · 길 막힌 자리 지금 {S.SeatCells().Count(seat => GridPath.Find(Entrance, seat, Walk) == null)}/{S.SeatCells().Count()}");
            sb.AppendLine("소문(플레이 분): " + string.Join(" · ", _repAt.Values));
            sb.AppendLine("산 것: " + string.Join(", ", _buys.Skip(Math.Max(0, _buys.Count - 40))));
            return sb.ToString();
        }
    }
}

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
        private readonly string[] _decor = { "check_rug", "wildflower", "fruit_basket", "mushroom_stool", "bookshelf", "monstera", "shell_lamp", "gramophone" };
        private int _decorIdx;

        public Bot(GameSession s) { S = s; }
        public void Offline(long n) => _offline += n;
        private void Mark(string k) { if (!_ms.ContainsKey(k)) _ms[k] = Min; }
        private int W => S.Layout.Width;
        private int H => S.Layout.Height;
        private Cell Entrance => new Cell(W / 2, H);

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
            if (c.Y == H && c.X >= 0 && c.X < W) return true;
            if (!S.Layout.InBounds(c) || S.Layout.IsTable(c)) return false;
            var f = S.Layout.FurnitureAt(c);
            return f == null || f.EndsWith("rug");
        }
        private bool PathsOk() => S.SeatCells().All(seat => GridPath.Find(Entrance, seat, Walk) != null);
        private static IEnumerable<Cell> Neigh(Cell c) => new[] { new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y + 1), new Cell(c.X, c.Y - 1) };

        // 놓기 실패한 가구는 배치가 바뀔 때까지 다시 안 해 봄 (길 찾기를 0.7초마다 칸 전체에 돌리면 Unity가 멈춤)
        private readonly Dictionary<string, string> _failAt = new Dictionary<string, string>();
        private string LayoutKey => $"{W}x{H}:{S.Layout.AllItems().Count()}:{S.Layout.Tables.Count}:{S.Inventory.Count}";

        private bool TryPlace(string id, Func<Cell, bool> good)
        {
            var cells = new List<Cell>();
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { var c = new Cell(x, y); if (S.Layout.IsEmpty(c) && good(c)) cells.Add(c); }
            foreach (var c in cells.Take(6))
            {
                int idx = S.Inventory.IndexOf(id);
                if (idx < 0 || !S.PlaceFromInventory(idx, c)) return false;
                if (PathsOk()) return true;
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
            if (tableFits && BuyPlace("table", c => Neigh(c).All(S.Layout.IsEmpty) && c.X > 0 && c.Y > 0 && c.X < W - 1 && c.Y < H - 1, "테이블")) return true;
            // 3) 자리가 없으면 넓히기 (모으는 동안은 장식 안 삼)
            bool saving = !tableFits && S.NextExpandCost > 0;
            if (saving) { long b = S.Coins; if (S.Expand()) { _spentExpand += b - S.Coins; _buys.Add($"넓히기({Min:0})"); return true; } }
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
            bool Wall(Cell c) => !S.Layout.HasAdjacentTable(c) && (c.X == 0 || c.Y == 0 || c.X == W - 1 || c.Y == H - 1);
            // 8) 상위 가구 (종류마다 하나)
            int Owned(string id) => S.Layout.AllItems().Count(kv => kv.Value == id) + S.Inventory.Count(x => x == id);
            foreach (var p in S.Db.Furniture.Where(f => f.IsPremium && !f.IsGarden && !f.IsWall && f.kind != FurnitureKind.Tabletop && Owned(f.id) == 0 && S.CanAfford(f)))
                if (BuyPlace(p.id, Wall, "★" + p.id)) return true;
            // 9) 장식 (토핑대 뒤): 벽 쪽부터
            if (S.OwnsStation("topping"))
            {
                for (int k = 0; k < _decor.Length; k++)
                {
                    var id = _decor[(_decorIdx + k) % _decor.Length];
                    if (BuyPlace(id, Wall, id)) { _decorIdx += k + 1; return true; }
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
            sb.AppendLine($"번 코인 {S.Metrics.coinsEarned:N0} (오프라인 {_offline:N0}) · 쓴 코인: 가구 {_spentFurniture:N0} · 기구 {_spentStations:N0} · 직원 {_spentStaff:N0} · 넓히기 {_spentExpand:N0} · 씨앗 {_spentSeeds:N0}");
            sb.AppendLine("이정표(플레이 분): " + string.Join(" · ", _ms.OrderBy(k => k.Value).Select(k => $"{k.Key} {k.Value:0}")));
            sb.AppendLine("소문(플레이 분): " + string.Join(" · ", _repAt.Values));
            sb.AppendLine("산 것: " + string.Join(", ", _buys.Take(60)));
            return sb.ToString();
        }
    }
}

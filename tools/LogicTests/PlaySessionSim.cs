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

        private bool IsLanding(Cell c) => (c.X == 8 && c.Y >= 6 && c.Y <= 8) || (c.Y == 8 && c.X >= 6 && c.X <= 8);
        private bool Walk(Cell c)
        {
            if (IsLanding(c)) return true;
            if (!_s.Layout.InBounds(c) || _s.Layout.IsTable(c)) return false;
            var f = _s.Layout.FurnitureAt(c);
            return f == null || f.EndsWith("rug");
        }
        /// <summary>입구에서 모든 좌석에 걸어갈 수 있는지.</summary>
        private bool PathsOk() => _s.SeatCells().All(seat => GridPath.Find(new Cell(8, 8), seat, Walk) != null);

        private bool TryPlace(string id, Func<Cell, bool> good)
        {
            var cells = new List<Cell>();
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) { var c = new Cell(x, y); if (_s.Layout.IsEmpty(c) && good(c)) cells.Add(c); }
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
        public void 사람처럼_30분_플레이(int minutes)
        {
            _db = new GameDatabase(Read<GameConfig>("config.json"), Read<MenuList>("menus.json").menus, Read<StationList>("stations.json").stations,
                Read<FurnitureList>("furniture.json").furniture, Read<GuestList>("guests.json").guests, new TextTable(null));
            _s = new GameSession(_db, 42);
            const float dt = 0.1f, handGap = 0.7f;
            float hand = 0f;
            int taps = 0, tapsThisMin = 0, idleTicksThisMin = 0, waitingSum = 0, waitingTicks = 0, maxWaiting = 0;
            var log = new List<string>();
            var buys = new List<string>();
            string[] decor = { "check_rug", "wildflower", "fruit_basket", "mushroom_stool", "bookshelf", "monstera", "shell_lamp", "gramophone" };
            int decorIdx = 0;

            for (int step = 1; step <= minutes * 600; step++)
            {
                _s.Tick(dt);
                hand -= dt;
                int waiting = _s.Tickets.Count(t => t.State == TicketState.Waiting);
                waitingSum += waiting; waitingTicks++; maxWaiting = Math.Max(maxWaiting, waiting);
                if (hand <= 0f)
                {
                    bool acted = false;
                    var ready = _s.Tickets.FirstOrDefault(t => t.State == TicketState.Ready);
                    if (ready != null) acted = _s.Serve(ready);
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
                if (step % 600 == 0)
                {
                    int m = step / 600;
                    log.Add($"{m,2}분 | 코인 {_s.Coins,5} | 손님 누적 {_s.Metrics.guestsServed,4} | 좌석 {_s.SeatCount,2} | 분위기 {_s.Atmosphere,3} (간격 {_s.ArrivalInterval:0.0}초, 팁 {_s.AtmosphereTip:P0}) | 숲 {_s.ThemeCount("forest")} | 터치/분 {tapsThisMin,3} | 할 일 없는 시간 {idleTicksThisMin * dt / 60:P0} | 평균 대기 주문 {waitingSum / (double)waitingTicks:0.0} | 친구 {_db.Guests.Count(g => _s.AffectionLevel(g.id) >= 2)} | 재화 {_s.Tokens("forest") + _s.Tokens("ocean") + _s.Tokens("retro")}");
                    tapsThisMin = 0; idleTicksThisMin = 0; waitingSum = 0; waitingTicks = 0;
                }
            }
            foreach (var l in log) TestContext.WriteLine(l);
            TestContext.WriteLine("구매 기록: " + string.Join(", ", buys));
            TestContext.WriteLine($"총 터치 {taps}, 최대 대기 주문 {maxWaiting}, 빠른 서빙 {_s.Metrics.fastServes}/{_s.Metrics.guestsServed}");
            var mm = _s.Metrics;
            string Mn(double sec) => sec < 0 ? "-" : $"{sec / 60:0.0}분";
            int friends = _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 2), besties = _db.Guests.Count(g => _s.AffectionLevel(g.id) >= 3);
            TestContext.WriteLine($"[M3] 첫 친구 {Mn(mm.firstFriendAt)} · 첫 레시피 서빙 {Mn(mm.firstRecipeAt)} · 첫 상위 가구 {Mn(mm.firstPremiumAt)} · 친구 {friends}/24 · 단짝 {besties}/24 · 하트 {mm.heartsEarned} · 재화 번 것 {mm.tokensEarned} (남은 도토리 {_s.Tokens("forest")} 조개 {_s.Tokens("ocean")} 티켓 {_s.Tokens("retro")})");
            var save = _s.ToSaveData(0);
            string outPath = Environment.GetEnvironmentVariable("SIM_LAYOUT_OUT");
            if (!string.IsNullOrEmpty(outPath)) File.WriteAllText(outPath, JsonSerializer.Serialize(save, Opt));
        }

        /// <summary>꾸미기: 테이블 2개 더(각 의자 4) → 장식. 누를 때마다 한 동작(산 뒤 놓기까지 한 번에 친다).</summary>
        private bool Decorate(List<string> buys, string[] decor, ref int decorIdx)
        {
            string M() => $"{_s.PlaySeconds / 60:0.0}분";
            // 1) 테이블 옆 빈 칸에 의자
            if (_s.Coins >= 40 && _s.Layout.Tables.Any(t => Neigh(t).Any(_s.Layout.IsEmpty)))
            {
                if (_s.Buy("basic_chair") && TryPlace("basic_chair", c => _s.Layout.HasAdjacentTable(c))) { buys.Add($"의자({M()})"); return true; }
                if (_s.Inventory.Contains("basic_chair")) { _s.Inventory.Remove("basic_chair"); _s.DebugAddCoins(40); }
            }
            // 2) 테이블 (4개까지): 사방이 빈 칸
            if (_s.Layout.Tables.Count < 4 && _s.Coins >= 120)
            {
                if (_s.Buy("table") && TryPlace("table", c => Neigh(c).All(_s.Layout.IsEmpty) && c.X > 0 && c.Y > 0 && c.X < 7 && c.Y < 7)) { buys.Add($"테이블({M()})"); return true; }
                if (_s.Inventory.Contains("table")) { _s.Inventory.Remove("table"); _s.DebugAddCoins(120); }
            }
            // 3) 토핑대 (v3-M3): 테이블 4개를 채운 뒤 300코인 → 레시피 메뉴
            if (_s.Layout.Tables.Count >= 4 && !_s.OwnsStation("topping") && _s.BuyStation("topping")) { buys.Add($"토핑대({M()})"); return true; }
            // 4) 상위 가구 (v3-M3): 재화가 모이면 바로. 벽 쪽 빈 칸이 없으면 기본 장식 하나를 빼고 그 자리에
            foreach (var p in _db.Furniture.Where(f => f.IsPremium && _s.CanAfford(f)))
            {
                bool Wall(Cell c) => !_s.Layout.HasAdjacentTable(c) && (c.X == 0 || c.Y == 0 || c.X == 7 || c.Y == 7);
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
            if (_s.Layout.Tables.Count >= 4 && (_s.OwnsStation("topping") || _s.Coins >= 300 + 140))
            {
                var id = decor[decorIdx % decor.Length];
                var def = _db.GetFurniture(id);
                if (_s.Coins >= def.price)
                {
                    if (_s.Buy(id) && TryPlace(id, c => !_s.Layout.HasAdjacentTable(c) && (c.X == 0 || c.Y == 0 || c.X == 7 || c.Y == 7)))
                    { buys.Add($"{id}({M()})"); decorIdx++; return true; }
                    if (_s.Inventory.Contains(id)) { _s.Inventory.Remove(id); _s.DebugAddCoins(def.price); decorIdx++; }
                }
            }
            return false;
        }

        private static IEnumerable<Cell> Neigh(Cell c) => new[] { new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y + 1), new Cell(c.X, c.Y - 1) };
    }
}

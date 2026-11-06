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
    /// 후반 손 부담 (전체 시뮬 제안 3): 후반 카페(10×10·좌석 36·기구·직원 고레벨·손님 24명)에서 사람이 분당 몇 번 누르냐에 따라
    /// 수입·빠른 서빙·밀린 주문이 어떻게 되는지. 목표: 느긋하게(분당 30번) 해도 최대 수입의 3/4쯤, 아예 안 눌러도(직원만) 절반쯤.
    /// </summary>
    public class LateGameLoadSim
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };
        private static string DataDir => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Resources/Data"));
        private static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(DataDir, name)), Opt);

        public static GameDatabase LoadDb() => new GameDatabase(Read<GameConfig>("config.json").AsV3(), Read<MenuList>("menus.json").menus,
            Read<StationList>("stations.json").stations, Read<FurnitureList>("furniture.json").furniture, Read<GuestList>("guests.json").guests, new TextTable(null));

        /// <summary>후반 카페: 10×10, 테이블 9·의자 36, 장식, 기구 Lv stationLv, 직원 Lv staffLv, 손님 24명.</summary>
        public static GameSession LateCafe(GameDatabase db, int stationLv, int staffLv, int seed = 9)
        {
            var s = new GameSession(db, seed);
            s.DebugAddCoins(100_000_000);
            while (s.Layout.Width * s.Layout.Height < 98 && s.Expand()) { }   // 넓이 100 안팎 (탑다운 7×14, 예전 10×10)
            foreach (var t in s.Layout.Tables.ToList()) s.Recall(t);
            foreach (var kv in s.Layout.Furniture.ToList()) s.Recall(kv.Key);
            void Put(string id, int x, int y) { s.Buy(id); s.PlaceFromInventory(s.Inventory.LastIndexOf(id), new Cell(x, y)); }
            var tables = new List<(int, int)> { (3, 12) };
            foreach (int x in new[] { 1, 5 }) foreach (int y in new[] { 1, 4, 7, 10 }) tables.Add((x, y));
            foreach (var (x, y) in tables)
            {
                Put("table", x, y);
                foreach (var c in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) }) Put("basic_chair", c.Item1, c.Item2);
            }
            foreach (var c in new[] { (0, 13), (6, 13), (1, 13), (5, 13), (0, 12), (6, 12) }) Put("bookshelf", c.Item1, c.Item2);
            s.BuyStation("topping");
            foreach (var st in db.Stations) while (s.StationLevel(st.id) < stationLv && s.UpgradeStation(st.id)) { }
            foreach (var d in db.Config.staff)
                if (staffLv > 0) { s.Hire(d.id); while (s.StaffLevel(d.id) < staffLv && s.UpgradeStaff(d.id)) { } }
            foreach (var g in db.Guests) s.DebugAddHearts(g.id, db.Config.affection.levelHearts[1]);   // 소문 → 24명 다 옴
            s.DebugAddCoins(-s.Coins);
            return s;
        }

        public class Result { public double TapsMin, CoinsMin, Fast, Wait, StaffShare, GuestsMin; }

        /// <summary>사람: tapsPerMin번(0이면 안 누름), 기구 먼저 → 서빙 → 그릇 순서.</summary>
        public static Result Play(GameSession s, double tapsPerMin, int minutes = 10)
        {
            const float dt = 0.05f;
            double gap = tapsPerMin > 0 ? 60.0 / tapsPerMin : double.PositiveInfinity, cd = 0;
            int taps = 0; double qSum = 0; int ticks = 0;
            long c0 = s.Coins; int g0 = s.Metrics.guestsServed, f0 = s.Metrics.fastServes, a0 = s.Metrics.staffActions;
            for (double t = 0; t < minutes * 60; t += dt)
            {
                s.Tick(dt); ticks++;
                qSum += s.Tickets.Count(x => x.State == TicketState.Waiting);
                cd -= dt;
                if (cd > 0) continue;
                var start = s.Tickets.FirstOrDefault(x => x.State == TicketState.Waiting && s.StationHasRoom(x.Station));
                var ready = s.Tickets.FirstOrDefault(x => x.State == TicketState.Ready);
                bool acted = start != null ? s.StartTicket(start) : ready != null ? s.Serve(ready) : s.Dishes.Count > 0 && s.ClearDish(s.Dishes[0].Seat);
                if (acted) { taps++; cd = gap; }
            }
            int served = s.Metrics.guestsServed - g0, staff = s.Metrics.staffActions - a0;
            return new Result
            {
                TapsMin = taps / (double)minutes, CoinsMin = (s.Coins - c0) / (double)minutes, GuestsMin = served / (double)minutes,
                Fast = served == 0 ? 0 : (s.Metrics.fastServes - f0) / (double)served, Wait = qSum / ticks,
                StaffShare = staff + taps == 0 ? 0 : staff / (double)(staff + taps)
            };
        }

        [Test]
        public void 후반_손_부담()
        {
            var db = LoadDb();
            TestContext.WriteLine("카페 | 사람 누름 한도/분 | 실제 누름/분 | 손님/분 | 코인/분 | 최대 대비 | 빠른 서빙 | 밀린 주문 | 직원 몫");
            var ratio30 = new Dictionary<string, double>();
            var ratio0 = new Dictionary<string, double>();
            foreach (var (name, st, sf) in new[] { ("초반 (기구 Lv2·직원 Lv1)", 2, 1), ("중반 (기구 Lv3·직원 Lv2)", 3, 2), ("중후반 (기구 Lv5·직원 Lv4)", 5, 4),
                                                   ("후반 (기구 Lv8·직원 Lv6)", 8, 6), ("끝 (기구 Lv10·직원 Lv8)", 10, 8) })
            {
                double best = 0;
                foreach (var rate in new[] { 85.0, 60, 30, 15, 0 })
                {
                    var r = Play(LateCafe(db, st, sf), rate);
                    if (rate == 85) best = r.CoinsMin;
                    if (rate == 30) ratio30[name] = r.CoinsMin / best;
                    if (rate == 0) ratio0[name] = r.CoinsMin / best;
                    TestContext.WriteLine($"{name} | {rate:0} | {r.TapsMin:0} | {r.GuestsMin:0.0} | {r.CoinsMin:0} | {r.CoinsMin / best:P0} | {r.Fast:P0} | {r.Wait:0.0} | {r.StaffShare:P0}");
                }
            }
            // 목표: 직원을 들인 뒤엔 느긋하게(분당 30번) 해도 최대의 3/4 넘게, 아예 안 눌러도 40% 넘게 (힐링 — 손을 놓아도 가게는 돈다)
            foreach (var kv in ratio30) if (!kv.Key.StartsWith("초반")) Assert.GreaterOrEqual(kv.Value, 0.75, kv.Key + " 분당 30번");
            foreach (var kv in ratio0) Assert.GreaterOrEqual(kv.Value, 0.40, kv.Key + " 안 누름");
        }
    }
}

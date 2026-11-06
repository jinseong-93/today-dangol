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
    /// '손맛' 지표 시뮬레이션 (Unity 밖 전용). 화면·소리는 못 재지만, 손맛을 좌우하는 숫자를 잰다:
    /// 누름 → 보상(코인)까지 지연, 할 일 없는 공백의 길이, 선택의 순간(동시에 할 수 있는 일이 2개 이상), 주문 밀림, 빠른 서빙 실패.
    /// 플레이어 2종(부지런/느긋) × 수치 안 여러 개를 비교한다. 카페는 테이블 4·의자 14·분위기 60으로 고정(중반 상태).
    /// </summary>
    public class FeelSimTests
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };
        private static string DataDir => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Resources/Data"));
        private static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(DataDir, name)), Opt);

        private class Variant
        {
            public string Name;
            public float CookScale = 1f, Eat = 10f, BaseInterval = 4f;
            public int Slots = 1;
            /// <summary>완성품 선반 칸 (null = config 값, 0 = 선반 없음).</summary>
            public int? Shelf;
            /// <summary>빈 그릇 치우기 끄기 / 러시 타임 끄기 (3·4번 적용 전과 비교용).</summary>
            public bool NoDish, NoRush;
            /// <summary>토핑대를 들여 레시피 메뉴(2단계)가 주문에 섞임 (v3-M3).</summary>
            public bool Topping;
        }

        private static GameSession Build(Variant v, int seed)
        {
            var cfg = Read<GameConfig>("config.json").AsV3();
            cfg.guest.eatSeconds = v.Eat;
            cfg.guest.arrivalIntervalSeconds = v.BaseInterval;
            var menus = Read<MenuList>("menus.json").menus;
            foreach (var m in menus) m.cookSeconds *= v.CookScale;
            var st = Read<StationList>("stations.json").stations;
            foreach (var x in st) x.slots = v.Slots;
            if (v.Shelf.HasValue) cfg.service.shelfSlots = v.Shelf.Value;
            if (v.NoDish) cfg.service.dishAutoClearSeconds = 0;
            if (v.NoRush) cfg.rush.everySeconds = 0;
            var db = new GameDatabase(cfg, menus, st, Read<FurnitureList>("furniture.json").furniture, Read<GuestList>("guests.json").guests, new TextTable(null));
            var s = new GameSession(db, seed);
            // 중반 카페: 테이블 4개 + 의자 14개 + 장식으로 분위기 약 60
            s.DebugAddCoins(100000);
            // 탑다운 7×10에서 시작 (2026-11-04) — 예전 8×8 비교와 같은 배치를 가로 7칸에 맞춤
            void Put(string id, int x, int y) { s.Buy(id); s.PlaceFromInventory(s.Inventory.IndexOf(id), new Cell(x, y)); }
            Put("table", 2, 1); Put("table", 5, 6);
            foreach (var c in new[] { (1, 1), (3, 1), (2, 2), (4, 6), (6, 6), (5, 5), (2, 3), (5, 4), (6, 2), (2, 5) }) Put("basic_chair", c.Item1, c.Item2);
            // 벽난로는 M3에서 상위 가구(재화 필요)가 돼서 같은 분위기(4)의 기본 장식으로
            foreach (var c in new[] { (0, 7), (0, 6), (6, 0), (0, 5), (6, 1), (1, 7), (0, 4), (4, 7), (6, 4) }) Put("check_rug", c.Item1, c.Item2);
            if (v.Topping) s.BuyStation("topping");
            s.DebugAddCoins(-s.Coins);
            return s;
        }

        private class Result { public double Idle, RushIdle, Dishes, BusiestTaps, LongGaps, Choice, Wait, MaxQ, Fast, RewardDelay, TapsMin, CoinsMin, GuestsMin; }

        private static Result Play(Variant v, double hand, bool lazy, bool startFirst = false, int minutes = 10)
        {
            var s = Build(v, 11);
            const float dt = 0.05f;
            double cd = 0, distractedUntil = -1, nextDistract = 25;
            int taps = 0, idleTicks = 0, choiceMoments = 0, ticks = 0;
            double gap = 0; var gaps = new List<double>();
            double qSum = 0; int maxQ = 0;
            var servedAt = new Dictionary<Visit, double>(); var delays = new List<double>();
            long startCoins = s.Coins;
            var rng = new Random(3);
            bool prevChoice = false;
            int rushTicks = 0, rushIdle = 0, dishTaps = 0;
            var tapsPerMin = new int[minutes + 1];
            for (double t = 0; t < minutes * 60; t += dt)
            {
                s.Tick(dt); ticks++;
                bool rush = s.IsRush;
                if (rush) rushTicks++;
                // 결제(보상) 순간: 서빙 → 그 손님의 결제(코인)가 뜨기까지 걸린 시간
                foreach (var kv in servedAt.Where(kv => s.Payments.Any(p => p.GuestId == kv.Key.Guest.id && p.Seat.Equals(kv.Key.Seat))).ToList())
                { delays.Add(s.PlaySeconds - kv.Value); servedAt.Remove(kv.Key); }
                int waiting = s.Tickets.Count(x => x.State == TicketState.Waiting);
                qSum += waiting; maxQ = Math.Max(maxQ, waiting);
                var ready = s.Tickets.Where(x => x.State == TicketState.Ready).ToList();
                var startable = s.Tickets.Where(x => x.State == TicketState.Waiting && s.StationHasRoom(x.Station)).ToList();
                int options = ready.Count + startable.Select(x => x.Station).Distinct().Count() + s.Dishes.Count;
                bool choice = options >= 2;
                if (choice && !prevChoice) choiceMoments++;
                prevChoice = choice;
                bool canAct = options > 0;
                if (!canAct) { idleTicks++; gap += dt; if (rush) rushIdle++; }
                else if (gap > 0) { gaps.Add(gap); gap = 0; }

                if (lazy && s.PlaySeconds >= nextDistract) { distractedUntil = s.PlaySeconds + 5; nextDistract = s.PlaySeconds + 20 + rng.NextDouble() * 20; }
                cd -= dt;
                if (cd > 0 || s.PlaySeconds < distractedUntil || !canAct) continue;
                // startFirst: 기구를 먼저 돌려 놓고 서빙 (선반이 있어야 가능한 순서)
                // 빈 그릇은 서빙·제조가 없을 때 치움 (손이 놀 때 할 일)
                if (ready.Count > 0 && !(startFirst && startable.Count > 0)) { servedAt[ready[0].Visit] = s.PlaySeconds; s.Serve(ready[0]); }
                else if (startable.Count > 0) s.StartTicket(startable[0]);
                else { s.ClearDish(s.Dishes[0].Seat); dishTaps++; }
                tapsPerMin[(int)(s.PlaySeconds / 60)]++;
                // 같은 틱에 결제가 생기면(서빙 즉시 결제) 지연 0으로 바로 잡음
                foreach (var kv in servedAt.Where(kv => s.Payments.Any(p => p.GuestId == kv.Key.Guest.id && p.Seat.Equals(kv.Key.Seat))).ToList())
                { delays.Add(s.PlaySeconds - kv.Value); servedAt.Remove(kv.Key); }
                taps++; cd = hand;
            }
            double min = minutes;
            return new Result
            {
                Idle = idleTicks / (double)ticks, RushIdle = rushTicks == 0 ? double.NaN : rushIdle / (double)rushTicks,
                Dishes = dishTaps / min, BusiestTaps = tapsPerMin.Max(), LongGaps = gaps.Count(g => g >= 3) / min, Choice = choiceMoments / min,
                Wait = qSum / ticks, MaxQ = maxQ, Fast = s.Metrics.guestsServed == 0 ? 0 : s.Metrics.fastServes / (double)s.Metrics.guestsServed,
                RewardDelay = delays.Count == 0 ? 0 : delays.Average(), TapsMin = taps / min, CoinsMin = (s.Coins - startCoins) / min, GuestsMin = s.Metrics.guestsServed / min
            };
        }

        [Test]
        public void 손맛_지표_비교()
        {
            var variants = new[]
            {
                new Variant { Name = "3·4 적용 전 (선반·즉시 결제만)", NoDish = true, NoRush = true },
                new Variant { Name = "+ 빈 그릇", NoRush = true },
                new Variant { Name = "+ 러시 타임", NoDish = true },
                new Variant { Name = "지금 (빈 그릇 + 러시)" },
                new Variant { Name = "지금 + 토핑대(레시피 메뉴)", Topping = true },
                new Variant { Name = "지금 + 선반 없음", Shelf = 0 },
                new Variant { Name = "지금 + 제조 1.5배", CookScale = 1.5f },
                new Variant { Name = "지금 + 기구 2칸", Slots = 2 },
            };
            TestContext.WriteLine("플레이어 | 수치 안 | 할 일 없음 | 러시 중 할 일 없음 | 3초+ 공백/분 | 선택 순간/분 | 평균 밀린 주문 | 최대 | 빠른 서빙 | 서빙→코인 | 터치/분 | 가장 바쁜 1분 터치 | 그릇/분 | 손님/분 | 코인/분");
            foreach (var (who, hand, lazy, sf) in new[] { ("부지런", 0.6, false, false), ("느긋", 1.2, true, false), ("느긋·기구 먼저", 1.2, true, true) })
            foreach (var v in variants)
            {
                var r = Play(v, hand, lazy, sf);
                TestContext.WriteLine($"{who} | {v.Name} | {r.Idle:P0} | {(double.IsNaN(r.RushIdle) ? "-" : r.RushIdle.ToString("P0"))} | {r.LongGaps:0.0} | {r.Choice:0.0} | {r.Wait:0.0} | {r.MaxQ} | {r.Fast:P0} | {r.RewardDelay:0.0}초 | {r.TapsMin:0} | {r.BusiestTaps} | {r.Dishes:0.0} | {r.GuestsMin:0.0} | {r.CoinsMin:0}");
            }
        }
    }
}

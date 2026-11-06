using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>기획 v3-M1: 손님 자유 입장 → 착석 → 주문 → 조리 기구 → 서빙 → 식사 → 결제, 가구 배치.</summary>
    public class EconomyAndSessionTests
    {
        private static GameSession NewSession() => new GameSession(TestData.Db(), 1234);

        private static void Run(GameSession s, float seconds)
        {
            for (float t = 0; t < seconds; t += 0.1f) s.Tick(0.1f);
        }

        // ------------------------------------------------------------------ 경제

        [Test]
        public void 결제_코인은_가격_곱하기_배율_곱하기_빠른_서빙_팁()
        {
            Assert.AreEqual(10, Economy.CoinsForServing(10, 1f, false, 0.2f));
            Assert.AreEqual(12, Economy.CoinsForServing(10, 1f, true, 0.2f));
            Assert.AreEqual(18, Economy.CoinsForServing(15, 1f, true, 0.2f));
        }

        [Test]
        public void 자동화_전에는_오프라인_수익이_0이고_상한은_4시간()
        {
            var cfg = new OfflineConfig();
            Assert.AreEqual(0, OfflineIncome.Calculate(3600, false, 100, cfg));
            int fourHours = OfflineIncome.Calculate(4 * 3600, true, 100, cfg);
            Assert.AreEqual(fourHours, OfflineIncome.Calculate(10 * 3600, true, 100, cfg));
            Assert.AreEqual(2400, fourHours);   // 100/분 × 10% × 240분
        }

        // ------------------------------------------------------------------ 좌석

        [Test]
        public void 좌석은_테이블_상하좌우에_붙은_좌석_가구만()
        {
            var s = NewSession();
            Assert.AreEqual(2, s.SeatCount);
            s.DebugAddCoins(100);
            Assert.IsTrue(s.Buy("chair"));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(3, 3)));   // 대각선 → 좌석 아님
            Assert.AreEqual(2, s.SeatCount);
            Assert.IsTrue(s.MoveItem(new Cell(3, 3), new Cell(2, 3)));  // 테이블 아래 → 좌석
            Assert.AreEqual(3, s.SeatCount);
        }

        // ------------------------------------------------------------------ 손님 흐름

        [Test]
        public void 빈_좌석이_있으면_손님이_스스로_들어와_앉고_주문표가_생긴다()
        {
            var s = NewSession();
            Run(s, 6.1f);
            Assert.AreEqual(1, s.Visits.Count);
            var v = s.Visits[0];
            Assert.AreEqual(VisitPhase.Walking, v.Phase);
            Assert.Contains(v.Seat, s.SeatCells());
            Assert.AreEqual(0, s.Tickets.Count, "걸어가는 동안은 주문 전");
            Run(s, 2.6f);
            Assert.AreEqual(VisitPhase.Ordered, v.Phase);
            Assert.AreEqual(1, s.Tickets.Count);
            Assert.AreEqual(TicketState.Waiting, s.Tickets[0].State);
        }

        [Test]
        public void 좌석이_꽉_차면_더_들어오지_않는다()
        {
            var s = NewSession();
            Run(s, 60f);   // 서빙을 안 하니 손님이 계속 앉아 있음
            Assert.AreEqual(2, s.Visits.Count);
            Assert.AreEqual(0, s.FreeSeats().Count);
        }

        [Test]
        public void 주문표를_넣고_완성되면_서빙하는_순간_결제하고_먹은_뒤_떠난다()
        {
            var s = NewSession();
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            var t = s.Tickets[0];
            Assert.IsTrue(s.StartTicket(t));
            Assert.AreEqual(TicketState.Cooking, t.State);
            Assert.IsFalse(s.Serve(t), "아직 만드는 중");
            Run(s, 4.1f);
            Assert.AreEqual(TicketState.Ready, t.State);
            Assert.IsTrue(t.OnShelf, "완성품은 선반으로");
            long before = s.Coins;
            Assert.IsTrue(s.Serve(t));
            Assert.AreEqual(before + 12, s.Coins, "서빙 즉시: 커피 10 + 빠른 서빙 20%");
            Assert.AreEqual(1, s.Payments.Count);
            Assert.AreEqual(1, s.Metrics.guestsServed);
            Assert.AreEqual(VisitPhase.Eating, v.Phase);
            Assert.IsTrue(v.FastServe, "주문 후 15초 안");
            Run(s, 10.1f);
            Assert.AreEqual(before + 12, s.Coins, "먹고 떠날 때는 더 받지 않음");
            CollectionAssert.DoesNotContain(s.Visits, v, "먹은 뒤 떠남");
        }

        [Test]
        public void 늦게_서빙하면_팁은_없지만_실패도_없다()
        {
            var s = NewSession();
            s.DebugSpawnGuest();
            Run(s, 2.6f);
            var t = s.Tickets[0];
            Run(s, 20f);   // 주문표를 오래 방치
            Assert.IsTrue(s.StartTicket(t));
            Run(s, 4.1f);
            long before = s.Coins;
            Assert.IsTrue(s.Serve(t));
            Assert.AreEqual(before + 10, s.Coins);
        }

        [Test]
        public void 조리_기구는_정해진_개수만_만들고_완성품은_선반으로_옮겨져_기구를_비운다()
        {
            var s = NewSession();
            s.DebugSpawnGuest();
            s.DebugSpawnGuest();
            Run(s, 2.6f);
            Assert.AreEqual(2, s.Tickets.Count);
            Assert.IsTrue(s.StartTicket(s.Tickets[0]));
            Assert.IsFalse(s.StartTicket(s.Tickets[1]), "커피머신 1칸이 사용 중");
            Run(s, 4.1f);
            Assert.AreEqual(1, s.ShelfCount);
            Assert.IsTrue(s.StartTicket(s.Tickets[1]), "완성품이 선반으로 가서 머신이 빔");
        }

        [Test]
        public void 선반이_꽉_차면_완성품이_기구에_남고_서빙하면_선반으로_내려온다()
        {
            var db = TestData.Db();
            db.Config.service.shelfSlots = 1;
            var s = new GameSession(db, 1234);
            s.DebugSpawnGuest();
            s.DebugSpawnGuest();
            Run(s, 2.6f);
            var a = s.Tickets[0];
            var b = s.Tickets[1];
            Assert.IsTrue(s.StartTicket(a));
            Run(s, 4.1f);
            Assert.IsTrue(s.StartTicket(b));
            Run(s, 4.1f);
            Assert.IsTrue(a.OnShelf);
            Assert.IsFalse(b.OnShelf, "선반 1칸이 꽉 참");
            Assert.AreEqual(TicketState.Ready, b.State);
            Assert.IsFalse(s.StationHasRoom("coffee_machine"), "완성품이 머신에 남음");
            Assert.IsTrue(s.Serve(a));
            Assert.IsTrue(b.OnShelf, "빈 선반으로 바로 옮겨짐");
            Assert.IsTrue(s.StationHasRoom("coffee_machine"));
        }

        [Test]
        public void 오래_서빙을_못_받으면_손님이_그냥_돌아간다_벌점_없음()
        {
            // 2026-11-06 사용자 "손님이 계속 기다리고만 있어": 참을성(주문 뒤 초)이 지나면 주문표·만들던 것까지 치우고 떠남
            var s = NewSession();
            s.Config.guest.patienceSeconds = 30f;
            s.Config.guest.arrivalIntervalSeconds = 9999f;            // 다른 손님은 안 오게
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            Assert.AreEqual(VisitPhase.Ordered, v.Phase);
            s.StartTicket(s.Tickets[0]);                               // 만드는 중이어도 시간이 지나면 떠남
            long coins = s.Coins;
            Run(s, 20f);
            Assert.IsFalse(s.IsImpatient(v), "참을성 70% 전");
            Run(s, 2f);
            Assert.IsTrue(s.IsImpatient(v), "70%가 넘으면 알려 줌");
            Run(s, 8f);
            CollectionAssert.DoesNotContain(s.Visits, v);
            Assert.IsFalse(s.Tickets.Any(t => t.Visit == v), "주문표·만들던 것도 치움");
            Assert.IsFalse(s.HasDish(v.Seat), "먹지 않았으니 빈 그릇 없음");
            Assert.AreEqual(coins, s.Coins, "코인 변화 없음 (벌점도 없음)");
            Assert.AreEqual(1, s.Metrics.guestsLeftUnserved);
            Assert.AreEqual(0, s.Metrics.guestsServed);
        }

        [Test]
        public void 손님이_떠나면_빈_그릇이_남고_치우면_팁과_함께_좌석이_빈다()
        {
            var s = NewSession();
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            s.StartTicket(s.Tickets[0]);
            Run(s, 4.1f);
            s.Serve(s.Tickets[0]);
            Run(s, 10.1f);
            CollectionAssert.DoesNotContain(s.Visits, v);
            Assert.IsTrue(s.HasDish(v.Seat));
            CollectionAssert.DoesNotContain(s.FreeSeats(), v.Seat, "그릇이 있으면 손님이 안 앉음");
            Assert.IsTrue(s.IsLocked(v.Seat));
            long before = s.Coins;
            Assert.IsTrue(s.ClearDish(v.Seat));
            Assert.AreEqual(before + 2, s.Coins, "치우기 팁");
            Assert.IsFalse(s.HasDish(v.Seat));
            Assert.IsFalse(s.ClearDish(v.Seat), "이미 치움");
            Assert.AreEqual(1, s.Metrics.dishesCleared);
        }

        [Test]
        public void 빈_그릇은_안_치워도_잠시_뒤_저절로_사라진다_팁은_없음()
        {
            var s = NewSession();
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            s.StartTicket(s.Tickets[0]);
            Run(s, 4.1f);
            s.Serve(s.Tickets[0]);
            Run(s, 10.1f);
            long before = s.Coins;
            Run(s, 12.1f);
            Assert.IsFalse(s.HasDish(v.Seat));
            Assert.AreEqual(0, s.Metrics.dishesCleared);
            Assert.GreaterOrEqual(s.Coins, before, "실패·감점 없음");
        }

        [Test]
        public void 러시_타임에는_손님이_더_자주_오고_팁이_붙는다()
        {
            var s = NewSession();
            var r = s.Config.rush;
            Assert.IsFalse(s.IsRush);
            Run(s, r.firstAtSeconds - r.warnSeconds + 0.5f);
            Assert.IsTrue(s.IsRushSoon, "시작 전 예고");
            Run(s, r.warnSeconds);
            Assert.IsTrue(s.IsRush);
            Assert.AreEqual(1, s.Metrics.rushes);
            Assert.Less(s.CurrentArrivalInterval, s.ArrivalInterval);
            Assert.GreaterOrEqual(s.CurrentArrivalInterval, r.minIntervalSeconds);
            Run(s, r.durationSeconds);
            Assert.IsFalse(s.IsRush, "정해진 시간 뒤 끝");
            Assert.AreEqual(s.ArrivalInterval, s.CurrentArrivalInterval);
            Assert.That(s.SecondsToNextRush, Is.EqualTo(r.everySeconds - r.durationSeconds - 0.5f).Within(0.6f));
        }

        // ------------------------------------------------------------------ 호감도·재화·상위 가구·레시피 (v3-M3)

        /// <summary>손님 한 명을 들여 주문(커피)을 만들고 서빙까지. 서빙한 손님을 돌려준다.</summary>
        private static Visit ServeOne(GameSession s)
        {
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            var t = s.Tickets.First(x => x.Visit == v);
            Assert.IsTrue(s.StartTicket(t));
            Run(s, t.StepSeconds + 0.1f);
            Assert.IsTrue(s.Serve(t));
            return v;
        }

        [Test]
        public void 서빙하면_하트를_받는다_기본_1_빠른_서빙_1()
        {
            var s = NewSession();
            var v = ServeOne(s);
            Assert.AreEqual(2, s.Hearts(v.Guest.id));
            Assert.AreEqual(1, s.VisitCount(v.Guest.id));
            Assert.AreEqual(2, s.Payments[0].Hearts);
            Assert.AreEqual(0, s.Payments[0].Tokens, "처음 보는 손님은 재화 없음");
            Assert.AreEqual(1, s.AffectionLevel(v.Guest.id));
        }

        [Test]
        public void 좋아하는_소품이_좌석_주변_3x3에_있으면_알아챈다()
        {
            var s = NewSession();
            var cat = s.Db.GetGuest("cat_a");   // 식물을 좋아함
            var dog = s.Db.GetGuest("dog_a");   // 쿠션을 좋아함
            var seat = new Cell(1, 2);
            Assert.IsFalse(s.IsFavoriteNear(cat, seat));
            s.DebugAddCoins(100);
            s.Buy("plant");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 1)));   // 대각선 이웃
            Assert.IsTrue(s.IsFavoriteNear(cat, seat));
            Assert.IsFalse(s.IsFavoriteNear(dog, seat));
            Assert.IsFalse(s.IsFavoriteNear(cat, new Cell(3, 2)), "두 칸 넘게 떨어진 좌석");
        }

        [Test]
        public void 하트가_쌓이면_친구_단짝이_되고_방문마다_테마_재화를_준다()
        {
            var s = NewSession();
            var ups = new List<int>();
            s.OnAffectionLevelUp += (g, lv) => ups.Add(lv);
            var v = s.DebugSpawnGuest();
            string id = v.Guest.id, theme = v.Guest.theme;
            var th = s.Config.affection.levelHearts;
            s.DebugAddHearts(id, th[1]);
            Assert.AreEqual(2, s.AffectionLevel(id));
            CollectionAssert.AreEqual(new[] { 2 }, ups);
            Run(s, 2.6f);
            var t = s.Tickets[0];
            s.StartTicket(t);
            Run(s, t.StepSeconds + 0.1f);
            s.Serve(t);
            Assert.AreEqual(1, s.Tokens(theme), "친구: 방문마다 1개");
            Assert.AreEqual(theme, s.Payments[0].TokenTheme);

            s.DebugAddHearts(id, th[2]);
            Assert.AreEqual(3, s.AffectionLevel(id));
            Assert.AreEqual(-1, s.HeartsForNextLevel(id), "단짝이 마지막 단계");
            CollectionAssert.AreEqual(new[] { 2, 3 }, ups);
        }

        [Test]
        public void 단짝은_재화를_2개씩_준다()
        {
            var s = NewSession();
            foreach (var g in s.Db.Guests) s.DebugAddHearts(g.id, s.Config.affection.levelHearts[2]);
            var v = ServeOne(s);
            Assert.AreEqual(2, s.Tokens(v.Guest.theme));
            Assert.AreEqual(2, s.Metrics.tokensEarned);
        }

        [Test]
        public void 상위_가구는_코인과_테마_재화가_모두_있어야_사고_효과가_붙는다()
        {
            var s = NewSession();
            s.DebugAddCoins(100);
            var hearth = s.Db.GetFurniture("hearth");
            Assert.IsTrue(hearth.IsPremium);
            Assert.IsFalse(s.Buy("hearth"), "도토리가 없음");
            s.DebugAddTokens("forest", 3);
            Assert.IsTrue(s.CanAfford(hearth));
            long coins = s.Coins;
            Assert.IsTrue(s.Buy("hearth"));
            Assert.AreEqual(0, s.Tokens("forest"));
            Assert.AreEqual(coins - 50, s.Coins);
            Assert.AreEqual(10f, s.EatSeconds);
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("hearth"), new Cell(5, 5)));
            Assert.AreEqual(8f, s.EatSeconds, "식사 2초 빨리");
            Assert.Greater(s.Metrics.firstPremiumAt, -1);
        }

        [Test]
        public void 토핑대를_들이면_레시피_메뉴가_나오고_두_기구를_차례로_거친다()
        {
            var db = TestData.Db();
            var s = new GameSession(db, 1234);
            CollectionAssert.DoesNotContain(s.AvailableMenus().Select(m => m.id).ToList(), "latte", "토핑대가 없으면 라떼 주문 없음");
            Assert.IsFalse(s.BuyStation("topping"), "코인 30 < 100");
            s.DebugAddCoins(100);
            Assert.IsTrue(s.BuyStation("topping"));
            Assert.IsTrue(s.OwnsStation("topping"));
            Assert.IsFalse(s.BuyStation("topping"), "이미 있음");
            CollectionAssert.Contains(s.AvailableMenus().Select(m => m.id).ToList(), "latte");

            db.Menus.Find(m => m.id == "coffee").unlockStage = 1;   // 라떼만 주문하게
            s.DebugSpawnGuest();
            Run(s, 2.6f);
            var t = s.Tickets[0];
            Assert.AreEqual("latte", t.Menu.id);
            Assert.AreEqual("coffee_machine", t.Station);
            Assert.IsTrue(s.StartTicket(t));
            Run(s, 4.1f);
            Assert.AreEqual(TicketState.Waiting, t.State, "1단계가 끝나면 레일로 돌아옴");
            Assert.AreEqual("topping", t.Station);
            Assert.IsTrue(s.StationHasRoom("coffee_machine"), "커피머신은 비었음");
            Assert.IsTrue(s.StartTicket(t));
            Run(s, 3.1f);
            Assert.AreEqual(TicketState.Ready, t.State);
            long before = s.Coins;
            Assert.IsTrue(s.Serve(t));
            Assert.Greater(s.Coins, before + 27);
            Assert.Greater(s.Metrics.firstRecipeAt, -1);
        }

        [Test]
        public void 호감도_재화_기구는_저장하고_불러와도_남는다()
        {
            var s = NewSession();
            var v = ServeOne(s);
            s.DebugAddTokens("ocean", 4);
            s.DebugAddCoins(100);
            s.BuyStation("topping");
            var data = s.ToSaveData(0);
            var t = NewSession();
            t.Load(data);
            Assert.AreEqual(2, t.Hearts(v.Guest.id));
            Assert.AreEqual(1, t.VisitCount(v.Guest.id));
            Assert.AreEqual(4, t.Tokens("ocean"));
            Assert.IsTrue(t.OwnsStation("topping"));
        }

        // ------------------------------------------------------------------ 바닥 확장·기구 업그레이드·직원·오프라인 (v3-M4)

        [Test]
        public void 바닥은_6x6에서_시작해_넓히면_놓인_것은_그대로_앞쪽이_열린다()
        {
            var s = NewSession();
            Assert.AreEqual(6, s.Layout.Width);
            Assert.IsFalse(s.Layout.InBounds(new Cell(6, 6)));
            Assert.AreEqual(1500, s.NextExpandCost);
            Assert.IsFalse(s.Expand(), "코인 부족");
            s.DebugAddCoins(1500);
            Assert.IsTrue(s.Expand());
            Assert.AreEqual(8, s.Layout.Width);
            Assert.AreEqual(30, s.Coins);
            Assert.IsTrue(s.Layout.IsTable(new Cell(2, 2)), "테이블 그대로");
            Assert.AreEqual(2, s.SeatCount);
            Assert.IsTrue(s.Layout.IsEmpty(new Cell(7, 7)));
            s.DebugAddCoins(6000);
            Assert.IsTrue(s.Expand());
            Assert.AreEqual(10, s.Layout.Width);
            Assert.AreEqual(-1, s.NextExpandCost);
            Assert.IsFalse(s.Expand(), "가장 넓음");
        }

        [Test]
        public void 기구를_올리면_빨라지고_비싸지고_3레벨부터_동시에_2개()
        {
            var s = NewSession();
            Assert.AreEqual(1, s.StationLevel("coffee_machine"));
            Assert.AreEqual(0, s.StationLevel("topping"), "아직 없음");
            s.DebugAddCoins(10000);
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(2, s.StationLevel("coffee_machine"));
            Assert.AreEqual(0.9f, s.StationCookMultiplier("coffee_machine"), 0.001f);
            Assert.AreEqual(1.2f, s.PriceMultiplierFor(s.Db.Menus[0]), 0.001f);
            Assert.AreEqual(1, s.StationSlots("coffee_machine"));
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(2, s.StationSlots("coffee_machine"));
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(5, s.StationLevel("coffee_machine"));
            Assert.AreEqual(-1, s.StationUpgradeCost("coffee_machine"));
            Assert.IsFalse(s.UpgradeStation("coffee_machine"));

            // 레벨 5: 제조 4초 × 0.6 = 2.4초, 가격 10 × 1.8 = 18 (+ 빠른 서빙 20%)
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            var t = s.Tickets[0];
            s.StartTicket(t);
            Assert.AreEqual(2.4f, t.Duration, 0.01f);
            Run(s, 2.5f);
            long before = s.Coins;
            Assert.IsTrue(s.Serve(t));
            Assert.AreEqual(before + 22, s.Coins, "10 × 1.8 × 1.2 = 21.6 → 반올림 22");
        }

        [Test]
        public void 서빙_알바는_선반_완성품을_서빙하고_할_일이_없으면_그릇을_치운다()
        {
            var s = NewSession();
            Assert.IsFalse(s.Hire("cook"), "서빙 알바 먼저");
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Hire("server"));
            Assert.IsFalse(s.Hire("server"), "이미 고용");
            Assert.IsFalse(s.IsAutomated, "주방 알바 전에는 오프라인 수익 없음");
            var v = s.DebugSpawnGuest();
            Run(s, 2.6f);
            s.StartTicket(s.Tickets[0]);
            Run(s, 4.2f);
            Assert.AreEqual(VisitPhase.Eating, v.Phase, "직원이 서빙함");
            Assert.Greater(s.Metrics.staffActions, 0);
            Run(s, 10.1f);
            Assert.IsTrue(s.HasDish(v.Seat) || s.Metrics.dishesCleared > 0);
            Run(s, 3.1f);
            Assert.AreEqual(1, s.Metrics.dishesCleared, "그릇도 치움");
        }

        [Test]
        public void 주방_알바가_있으면_주문표를_대신_넣고_오프라인_수익이_생긴다()
        {
            var s = NewSession();
            s.DebugAddCoins(1000);
            s.Hire("server");
            Assert.IsTrue(s.Hire("cook"));
            Assert.IsTrue(s.IsAutomated);
            Run(s, 120f);   // 아무것도 안 눌러도 손님을 받음
            Assert.Greater(s.Metrics.guestsServed, 5);
            Assert.Greater(s.CalculateOffline(3600), 0);
        }

        [Test]
        public void 직원을_올리면_더_빨리_일한다()
        {
            var s = NewSession();
            s.DebugAddCoins(1000);
            s.Hire("server");
            Assert.AreEqual(3f, s.StaffInterval("server"));
            Assert.AreEqual(50, s.StaffUpgradeCost("server"));
            Assert.IsTrue(s.UpgradeStaff("server"));
            Assert.AreEqual(2f, s.StaffInterval("server"));
            Assert.AreEqual(-1, s.StaffUpgradeCost("server"), "레벨 2가 마지막");
        }

        [Test]
        public void 바닥_기구_직원도_저장되고_예전_8x8_저장은_8x8로_불러온다()
        {
            var s = NewSession();
            s.DebugAddCoins(10000);
            s.Expand();
            s.UpgradeStation("coffee_machine");
            s.Hire("server");
            var t = NewSession();
            t.Load(s.ToSaveData(0));
            Assert.AreEqual(8, t.Layout.Width);
            Assert.AreEqual(2, t.StationLevel("coffee_machine"));
            Assert.AreEqual(1, t.StaffLevel("server"));

            var old = s.ToSaveData(0);
            old.floorLevel = 0;   // 예전 저장 (필드 없음)
            old.placed.Add(new PlacedData { id = "plant", x = 7, y = 1 });
            var u = NewSession();
            u.Load(old);
            Assert.AreEqual(8, u.Layout.Width, "놓인 가구가 다 들어가는 크기");
            Assert.AreEqual("plant", u.Layout.FurnitureAt(new Cell(7, 1)));
        }

        // ------------------------------------------------------------------ 하우징 (v3-M5)

        private static GameSession RichSession()
        {
            var s = NewSession();
            s.DebugAddCoins(100000);
            return s;
        }

        [Test]
        public void 가구를_뒤집고_옮겨도_뒤집힌_채이고_저장된다()
        {
            var s = RichSession();
            s.Buy("plant");
            s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 0));
            Assert.IsTrue(s.Flip(new Cell(0, 0)));
            Assert.IsTrue(s.Layout.IsFlipped(new Cell(0, 0)));
            Assert.IsTrue(s.MoveItem(new Cell(0, 0), new Cell(0, 5)));
            Assert.IsTrue(s.Layout.IsFlipped(new Cell(0, 5)));
            Assert.IsFalse(s.Layout.IsFlipped(new Cell(0, 0)));
            Assert.IsFalse(s.Flip(new Cell(4, 4)), "빈 칸");
            var t = NewSession();
            t.Load(s.ToSaveData(0));
            Assert.IsTrue(t.Layout.IsFlipped(new Cell(0, 5)));
        }

        [Test]
        public void 의자를_돌리면_네_방향을_돌고_옮겨도_저장해도_그대로이고_되돌릴_수_있다()
        {
            var s = RichSession();
            s.Buy("chair");
            var c = new Cell(0, 0);
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("chair"), c));
            for (int i = 1; i <= 3; i++) { Assert.IsTrue(s.Turn(c)); Assert.AreEqual(i, s.Layout.TurnOf(c)); }
            Assert.IsTrue(s.Turn(c));
            Assert.AreEqual(0, s.Layout.TurnOf(c), "네 번 돌리면 처음 방향");
            s.Turn(c); s.Turn(c);
            Assert.IsTrue(s.Undo());
            Assert.AreEqual(1, s.Layout.TurnOf(c), "되돌리기는 한 번 돌린 만큼");
            Assert.IsTrue(s.MoveItem(c, new Cell(0, 5)));
            Assert.AreEqual(1, s.Layout.TurnOf(new Cell(0, 5)));
            Assert.AreEqual(0, s.Layout.TurnOf(c));
            Assert.IsFalse(s.Turn(new Cell(4, 4)), "빈 칸");
            var t = NewSession();
            t.Load(s.ToSaveData(0));
            Assert.AreEqual(1, t.Layout.TurnOf(new Cell(0, 5)));
            Assert.IsTrue(t.Recall(new Cell(0, 5)));
            Assert.AreEqual(0, t.Layout.TurnOf(new Cell(0, 5)), "보관하면 방향도 사라짐");
        }

        [Test]
        public void 되돌리기는_놓기_옮기기_보관_뒤집기를_차례로_되돌리고_구매는_그대로()
        {
            var s = RichSession();
            s.Buy("plant");
            long coins = s.Coins;
            s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 0));
            s.MoveItem(new Cell(0, 0), new Cell(5, 5));
            s.Flip(new Cell(5, 5));
            s.Recall(new Cell(5, 5));
            Assert.AreEqual(4, s.UndoCount);
            Assert.IsTrue(s.Undo());   // 보관 되돌림
            Assert.AreEqual("plant", s.Layout.FurnitureAt(new Cell(5, 5)));
            Assert.IsFalse(s.Inventory.Contains("plant"));
            Assert.IsTrue(s.Undo());   // 뒤집기
            Assert.IsFalse(s.Layout.IsFlipped(new Cell(5, 5)));
            Assert.IsTrue(s.Undo());   // 옮기기
            Assert.AreEqual("plant", s.Layout.FurnitureAt(new Cell(0, 0)));
            Assert.IsTrue(s.Undo());   // 놓기
            Assert.IsTrue(s.Inventory.Contains("plant"));
            Assert.IsFalse(s.Undo(), "더 없음");
            Assert.AreEqual(coins, s.Coins, "산 것은 되돌리지 않음");
        }

        [Test]
        public void 손님이_앉은_좌석이_사라지는_되돌리기는_막는다()
        {
            var s = RichSession();
            s.Buy("chair");
            s.PlaceFromInventory(s.Inventory.IndexOf("chair"), new Cell(2, 1));   // 테이블 (2,2) 위쪽 → 세 번째 좌석
            // 원래 두 좌석을 막아 새 좌석에만 앉게
            s.DebugSpawnGuest(); s.DebugSpawnGuest(); s.DebugSpawnGuest();
            Assert.AreEqual(3, s.Visits.Count);
            Assert.IsFalse(s.Undo(), "손님이 그 의자에 앉아 있음");
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(2, 1)));
            Assert.AreEqual(1, s.UndoCount, "되돌리기 기록은 남음");
        }

        [Test]
        public void 사장님_집은_첫_확장_뒤_열리고_집_가구는_카페_분위기와_따로다()
        {
            var s = RichSession();
            Assert.IsFalse(s.SetEditSpace(CafeSpace.Home), "6×6에서는 잠김");
            s.Expand();
            Assert.IsTrue(s.SetEditSpace(CafeSpace.Home));
            Assert.AreSame(s.Home, s.EditLayout);
            int atmos = s.Atmosphere;
            s.Buy("plant");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(1, 1)));
            Assert.AreEqual("plant", s.Home.FurnitureAt(new Cell(1, 1)));
            Assert.IsNull(s.Layout.FurnitureAt(new Cell(1, 1)));
            Assert.AreEqual(atmos, s.Atmosphere, "카페 분위기는 그대로");
            Assert.AreEqual(6, s.Coziness);
            Assert.AreEqual(0.1f, s.OfflineBonusHours, 0.001f, "아늑함 60마다 +1시간");
            Assert.IsTrue(s.SetEditSpace(CafeSpace.Cafe));
            Assert.AreSame(s.Layout, s.EditLayout);
        }

        [Test]
        public void 집이_아늑하면_오프라인_상한이_늘어난다()
        {
            var s = RichSession();
            s.Hire("server"); s.Hire("cook");
            Run(s, 120f);
            s.Expand();
            int before = s.CalculateOffline(10 * 3600);
            s.SetEditSpace(CafeSpace.Home);
            for (int i = 0; i < 10; i++) { s.Buy("plant"); s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(i % 6, i / 6)); }
            Assert.AreEqual(1f, s.OfflineBonusHours, 0.001f, "60점 → +1시간(최대)");
            int after = s.CalculateOffline(10 * 3600);
            Assert.Greater(after, before);
            Assert.AreEqual(before * 5 / 4, after, before / 50 + 1, "4시간 → 5시간");
        }

        [Test]
        public void 집을_보고_있으면_단짝이_놀러_오고_누르면_사진이_남는다()
        {
            var s = RichSession();
            s.Expand();
            s.SetEditSpace(CafeSpace.Home);
            Run(s, 45f);
            Assert.IsNull(s.Visitor, "단짝이 없으면 아무도 안 옴");
            // 카페에 앉아 있는 손님은 집에 못 옴 → 셋 다 단짝으로 (테스트 손님 3명, 좌석 2개라 한 명은 늘 비어 있음)
            foreach (var g in s.Db.Guests) s.DebugAddHearts(g.id, s.Config.affection.levelHearts[2]);
            Run(s, s.Config.home.visitIntervalSeconds + 1f);
            Assert.IsNotNull(s.Visitor);
            string id = s.Visitor.Guest.id;
            CollectionAssert.DoesNotContain(s.Visits.Select(v => v.Guest.id).ToList(), id, "카페에 있는 손님은 아님");
            Assert.IsTrue(s.TakePhoto());
            Assert.IsFalse(s.TakePhoto(), "한 번 방문에 한 장");
            Assert.IsTrue(s.HasPhoto(id));
            var t = NewSession();
            t.Load(s.ToSaveData(0));
            Assert.IsTrue(t.HasPhoto(id));
            s.SetEditSpace(CafeSpace.Cafe);
            Assert.IsNull(s.Visitor, "카페로 돌아가면 돌아감");
        }

        [Test]
        public void 인테리어는_재화로_사고_카페에_바르면_분위기와_테마가_오른다()
        {
            var s = RichSession();
            Assert.AreEqual("basic", s.CafeInterior);
            Assert.IsFalse(s.BuyInterior("woods"), "도토리 부족");
            s.DebugAddTokens("forest", 2);
            int atmos = s.Atmosphere, forest = s.ThemeCount("forest");
            Assert.IsTrue(s.BuyInterior("woods"));
            Assert.AreEqual(0, s.Tokens("forest"));
            Assert.IsTrue(s.ApplyInterior("woods"));
            Assert.AreEqual("woods", s.CafeInterior);
            Assert.AreEqual(atmos + 5, s.Atmosphere);
            Assert.AreEqual(forest + 2, s.ThemeCount("forest"));
            var t = NewSession();
            t.Load(s.ToSaveData(0));
            Assert.AreEqual("woods", t.CafeInterior);
        }

        [Test]
        public void 세트를_카페에_모두_놓으면_완성되고_그_테마_손님이_더_자주_온다()
        {
            var s = RichSession();
            var done = new List<string>();
            s.OnSetCompleted += (set, where) => done.Add(set.id + ":" + where);
            var cat = s.Db.GetGuest("cat_a");   // 숲
            s.Buy("plant");
            s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 0));
            double w1 = s.GuestWeight(cat);
            s.DebugAddTokens("forest", 3);
            s.Buy("hearth");
            s.PlaceFromInventory(s.Inventory.IndexOf("hearth"), new Cell(0, 5));
            CollectionAssert.AreEqual(new[] { "forest_mini:Cafe" }, done);
            Assert.IsTrue(s.IsSetDone("forest_mini"));
            Assert.AreEqual(w1 + s.Config.themeWeightPerItem + 1.5, s.GuestWeight(cat), 0.001);
            s.Recall(new Cell(0, 0));
            Assert.IsTrue(s.IsSetDone("forest_mini"), "도감 기록은 남음");
            Assert.AreEqual(w1, s.GuestWeight(cat), 0.001, "효과는 다 놓여 있을 때만");
        }

        // ------------------------------------------------------------------ 벽 장식·테이블 소품 (v3-M5)

        [Test]
        public void 벽_장식은_벽_칸에만_걸고_바닥을_차지하지_않으며_분위기에_더해진다()
        {
            var s = RichSession();
            s.Buy("frame");
            int idx = s.Inventory.IndexOf("frame");
            Assert.IsFalse(s.PlaceFromInventory(idx, new Cell(0, 0)), "바닥에는 못 놓음");
            Assert.IsFalse(s.PlaceFromInventory(idx, new Cell(-1, -1)), "모서리는 벽 칸이 아님");
            Assert.IsFalse(s.PlaceFromInventory(idx, new Cell(-1, 6)), "6×6 왼쪽 벽은 0~5");
            int atmos = s.Atmosphere, forest = s.ThemeCount("forest");
            Assert.IsTrue(s.PlaceFromInventory(idx, new Cell(-1, 2)));
            Assert.AreEqual("frame", s.Layout.WallAt(new Cell(-1, 2)));
            Assert.IsTrue(s.Layout.IsEmpty(new Cell(0, 2)), "바닥은 그대로 빔");
            Assert.AreEqual(atmos + 2, s.Atmosphere);
            Assert.AreEqual(forest + 1, s.ThemeCount("forest"));
            Assert.AreEqual("frame", s.ItemAt(new Cell(-1, 2)).id);
            Assert.IsTrue(s.MoveItem(new Cell(-1, 2), new Cell(3, -1)), "오른쪽 벽으로 옮김");
            Assert.IsFalse(s.MoveItem(new Cell(3, -1), new Cell(3, 3)), "바닥으로는 못 옮김");
            Assert.IsTrue(s.Recall(new Cell(3, -1)));
            Assert.IsTrue(s.Inventory.Contains("frame"));
            s.Expand();
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("frame"), new Cell(7, -1)), "넓히면 벽도 길어짐");
        }

        [Test]
        public void 테이블_소품은_테이블_하나에_하나_테이블과_함께_움직이고_먼저_보관된다()
        {
            var s = RichSession();
            s.Buy("cactus"); s.Buy("cactus");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.IndexOf("cactus"), new Cell(4, 4)), "테이블이 아닌 칸");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("cactus"), new Cell(2, 2)));
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.IndexOf("cactus"), new Cell(2, 2)), "이미 하나 있음");
            Assert.AreEqual("cactus", s.ItemAt(new Cell(2, 2)).id, "소품이 먼저 보임");
            Assert.IsTrue(s.MoveItem(new Cell(2, 2), new Cell(4, 4)), "테이블을 옮기면");
            Assert.AreEqual("cactus", s.Layout.TabletopAt(new Cell(4, 4)), "소품도 같이");
            Assert.IsTrue(s.Recall(new Cell(4, 4)));
            Assert.IsTrue(s.Layout.IsTable(new Cell(4, 4)), "첫 회수는 소품만");
            Assert.AreEqual(2, s.Inventory.FindAll(x => x == "cactus").Count);
        }

        [Test]
        public void 테이블_위_소품도_좋아하는_것으로_친다()
        {
            var s = RichSession();
            var cat = s.Db.GetGuest("cat_a");   // 식물
            Assert.IsFalse(s.IsFavoriteNear(cat, new Cell(1, 2)));
            s.Buy("cactus");
            s.PlaceFromInventory(s.Inventory.IndexOf("cactus"), new Cell(2, 2));
            Assert.IsTrue(s.IsFavoriteNear(cat, new Cell(1, 2)), "옆 테이블 위 선인장");
        }

        [Test]
        public void 벽_장식_소품도_되돌리고_저장되며_예전_저장에는_시작_벽_장식을_걸어_준다()
        {
            var db = TestData.Db();
            db.Config.start.walls.Add(new PlacedData { id = "frame", x = 1, y = -1 });
            var s = new GameSession(db, 1);
            Assert.AreEqual("frame", s.Layout.WallAt(new Cell(1, -1)), "새 게임은 시작 벽 장식");
            s.DebugAddCoins(1000);
            s.Buy("cactus");
            s.PlaceFromInventory(s.Inventory.IndexOf("cactus"), new Cell(2, 2));
            s.MoveItem(new Cell(1, -1), new Cell(-1, 0));
            Assert.IsTrue(s.Undo());
            Assert.AreEqual("frame", s.Layout.WallAt(new Cell(1, -1)));
            var data = s.ToSaveData(0);
            var t = new GameSession(db, 2);
            t.Load(data);
            Assert.AreEqual("frame", t.Layout.WallAt(new Cell(1, -1)));
            Assert.AreEqual("cactus", t.Layout.TabletopAt(new Cell(2, 2)));
            Assert.AreEqual(1, t.Layout.Walls.Count, "두 번 걸지 않음");

            data.walls.Clear(); data.wallsInit = false;   // 벽 장식이 그림이던 때의 저장
            var u = new GameSession(db, 3);
            u.Load(data);
            Assert.AreEqual("frame", u.Layout.WallAt(new Cell(1, -1)));
        }

        [Test]
        public void 그릇_알바는_빈_그릇만_치우고_주문은_건드리지_않는다()
        {
            var s = RichSession();
            Assert.IsTrue(s.Hire("busser"));
            Assert.IsFalse(s.IsAutomated);
            var v = s.DebugSpawnGuest();
            Run(s, 3f);
            Assert.AreEqual(TicketState.Waiting, s.Tickets[0].State, "주문표는 안 넣음");
            s.StartTicket(s.Tickets[0]);
            Run(s, 4.2f);
            Assert.AreEqual(TicketState.Ready, s.Tickets[0].State, "서빙도 안 함");
            s.Serve(s.Tickets[0]);
            Run(s, 10.1f + 2.1f);
            Assert.AreEqual(1, s.Metrics.dishesCleared, "그릇은 치움");
            Assert.IsFalse(s.HasDish(v.Seat));
        }

        [Test]
        public void 화면이_걷기를_그리면_손님이_앉은_순간에_주문한다()
        {
            var s = NewSession();
            s.ViewDrivesArrival = true;
            var v = s.DebugSpawnGuest();
            Run(s, 3f);
            Assert.AreEqual(VisitPhase.Walking, v.Phase, "아직 걷는 중이면 주문 없음");
            Assert.AreEqual(0, s.Tickets.Count);
            s.MarkArrived(v);
            Assert.AreEqual(VisitPhase.Ordered, v.Phase);
            Assert.AreEqual(1, s.Tickets.Count);
            s.MarkArrived(v);
            Assert.AreEqual(1, s.Tickets.Count, "두 번 불러도 한 번만");

            var w = s.DebugSpawnGuest();
            Run(s, s.Config.guest.maxWalkSeconds + 0.2f);
            Assert.AreEqual(VisitPhase.Ordered, w.Phase, "화면이 안 알려 줘도 최대 시간 뒤엔 주문");
        }

        // ------------------------------------------------------------------ 테이블 세트 (2026-11-04)

        [Test]
        public void 테이블_세트는_의자까지_한번에_놓고_좌석이_생긴다()
        {
            var s = RichSession();
            s.Buy("set2");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.IndexOf("set2"), new Cell(0, 4)), "의자 칸(-1,4)이 바닥 밖");
            int seats = s.SeatCount;
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("set2"), new Cell(4, 4)));
            Assert.IsTrue(s.Layout.IsTable(new Cell(4, 4)));
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(3, 4)));
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(4, 3)));
            Assert.AreEqual(seats + 2, s.SeatCount);
            Assert.AreEqual("set2", s.ItemAt(new Cell(3, 4)).id, "의자를 눌러도 세트");
            Assert.AreEqual(new Cell(4, 4), s.Norm(new Cell(4, 3)));
            Assert.IsFalse(s.Flip(new Cell(3, 4)), "세트 의자는 방향 고정");
        }

        [Test]
        public void 테이블_세트는_세트째_옮기고_보관한다()
        {
            var s = RichSession();
            s.Buy("set2");
            s.PlaceFromInventory(s.Inventory.IndexOf("set2"), new Cell(4, 4));
            Assert.IsTrue(s.MoveItem(new Cell(3, 4), new Cell(5, 2)), "의자를 잡고 옮겨도 세트째");
            Assert.IsTrue(s.Layout.IsTable(new Cell(5, 2)));
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(4, 2)));
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(5, 1)));
            Assert.IsNull(s.Layout.FurnitureAt(new Cell(3, 4)), "예전 자리는 비움");
            Assert.IsFalse(s.MoveItem(new Cell(5, 2), new Cell(0, 0)), "의자 칸이 바닥 밖이면 못 옮김");
            int inv = s.Inventory.Count;
            Assert.IsTrue(s.Recall(new Cell(5, 1)));
            Assert.AreEqual(inv + 1, s.Inventory.Count, "보관함엔 세트 하나");
            Assert.AreEqual("set2", s.Inventory[s.Inventory.Count - 1]);
            Assert.IsNull(s.Layout.FurnitureAt(new Cell(4, 2)), "의자도 같이 사라짐");
            Assert.IsTrue(s.Undo());
            Assert.AreEqual("chair", s.Layout.FurnitureAt(new Cell(4, 2)), "되돌리면 의자까지");
        }

        [Test]
        public void 손님이_앉은_세트는_못_옮기고_저장하면_의자까지_돌아온다()
        {
            var db = TestData.Db();
            db.Config.start.tables.Clear();
            db.Config.start.furniture.Clear();
            db.Config.start.tableSets.Add(new PlacedData { id = "set2", x = 2, y = 2 });
            var s = new GameSession(db, 1);
            Assert.AreEqual(2, s.SeatCount);
            s.DebugSpawnGuest();
            Assert.IsTrue(s.IsLocked(new Cell(1, 2)) && s.IsLocked(new Cell(2, 2)), "앉은 세트는 잠김");
            var data = s.ToSaveData(0);
            Assert.AreEqual(0, data.placed.Count, "세트 의자는 따로 저장 안 함");
            var t = new GameSession(db, 2);
            t.Load(data);
            Assert.AreEqual("chair", t.Layout.FurnitureAt(new Cell(1, 2)));
            Assert.IsTrue(t.Layout.IsSetChair(new Cell(2, 1)));
            Assert.AreEqual(2, t.SeatCount);
        }

        // ------------------------------------------------------------------ 손님 단계적 등장 (2026-11-04)

        [Test]
        public void 소문이_쌓이면_다음_무리_손님이_오기_시작한다()
        {
            var db = TestData.Db();
            db.Guests.Find(g => g.id == "owl_a").unlockStage = 1;
            db.Config.guestStages.heartsNeeded = new List<int> { 0, 10 };
            var s = new GameSession(db, 5);
            var owl = db.GetGuest("owl_a");
            Assert.IsFalse(s.IsGuestUnlocked(owl));
            Assert.AreEqual(10, s.ReputationForNextStage);
            for (int i = 0; i < 40; i++)
            {
                var v = s.DebugSpawnGuest();
                Assert.AreNotEqual("owl_a", v?.Guest.id, "아직 안 오는 손님");
                s.Load(null);
            }
            var stages = new List<(int, int)>();
            s.OnGuestStageUp += (st, n) => stages.Add((st, n));
            s.DebugAddHearts("cat_a", 10);
            Assert.AreEqual(10, s.Reputation);
            Assert.AreEqual(1, s.GuestStage);
            CollectionAssert.AreEqual(new[] { (1, 1) }, stages, "새 손님 1명");
            Assert.IsTrue(s.IsGuestUnlocked(owl));
            Assert.AreEqual(-1, s.ReputationForNextStage);
        }

        [Test]
        public void 서빙으로_받은_하트도_소문이_된다()
        {
            var s = NewSession();
            ServeOne(s);
            Assert.AreEqual(2, s.Reputation);
        }

        // ------------------------------------------------------------------ 가구

        [Test]
        public void 손님이_앉은_좌석과_그_테이블은_옮기거나_보관할_수_없다()
        {
            var s = NewSession();
            var v = s.DebugSpawnGuest();
            Assert.IsTrue(s.IsLocked(v.Seat));
            Assert.IsTrue(s.IsLocked(new Cell(2, 2)), "앉은 좌석 옆 테이블");
            Assert.IsFalse(s.MoveItem(v.Seat, new Cell(5, 5)));
            Assert.IsFalse(s.Recall(new Cell(2, 2)));
            var other = v.Seat == new Cell(1, 2) ? new Cell(3, 2) : new Cell(1, 2);
            Assert.IsTrue(s.Recall(other), "빈 좌석은 보관 가능");
            Assert.Contains("chair", s.Inventory);
        }

        [Test]
        public void 테이블도_사서_놓고_옮기고_보관한다()
        {
            var s = NewSession();
            s.DebugAddCoins(200);
            Assert.IsTrue(s.Buy("table"));
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("table"), new Cell(5, 5)));
            Assert.IsTrue(s.Layout.IsTable(new Cell(5, 5)));
            Assert.IsTrue(s.MoveItem(new Cell(5, 5), new Cell(5, 4)));
            Assert.IsTrue(s.Recall(new Cell(5, 4)));
            Assert.Contains("table", s.Inventory);
            Assert.AreEqual("table", s.ItemAt(new Cell(2, 2)).id);
        }

        [Test]
        public void 코인이_모자라면_못_산다()
        {
            var s = NewSession();
            Assert.IsFalse(s.Buy("table"), "시작 30코인으로 테이블(120)은 못 삼");
            Assert.AreEqual(30, s.Coins);
        }

        // ------------------------------------------------------------------ 분위기·테마 (M2)

        [Test]
        public void 분위기_점수는_놓인_가구와_테이블의_합이고_도착_간격과_팁을_바꾼다()
        {
            var s = NewSession();
            int start = s.Atmosphere;   // 테이블 1 + 의자 2
            Assert.AreEqual(1 + 1 + 1, start);
            float before = s.ArrivalInterval;
            s.DebugAddCoins(500);
            Assert.IsTrue(s.Buy("plant"));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(0, 0)));
            Assert.AreEqual(start + 6, s.Atmosphere);
            Assert.Less(s.ArrivalInterval, before);
            Assert.Greater(s.AtmosphereTip, 0f);
            Assert.IsTrue(s.Recall(new Cell(0, 0)));
            Assert.AreEqual(start, s.Atmosphere, "보관하면 빠짐");
        }

        [Test]
        public void 분위기_효과는_점점_덜_오르는_곡선이고_하한_상한을_넘지_않는다()
        {
            var cfg = new AtmosphereConfig { minIntervalSeconds = 2f, intervalHalfPoints = 60, maxTip = 0.4f, tipHalfPoints = 100 };
            Assert.AreEqual(4f, Economy.ArrivalInterval(4f, 0, cfg), 1e-5);
            Assert.AreEqual(3f, Economy.ArrivalInterval(4f, 60, cfg), 1e-5, "half 점수에서 중간");
            Assert.Greater(Economy.ArrivalInterval(4f, 100000, cfg), 2f);
            Assert.AreEqual(0.2f, Economy.AtmosphereTip(100, cfg), 1e-5, "half 점수에서 최대의 절반");
            Assert.Less(Economy.AtmosphereTip(100000, cfg), 0.4f);
            float gainEarly = Economy.AtmosphereTip(20, cfg) - Economy.AtmosphereTip(0, cfg);
            float gainLate = Economy.AtmosphereTip(220, cfg) - Economy.AtmosphereTip(200, cfg);
            Assert.Greater(gainEarly, gainLate, "같은 20점이라도 처음이 더 큼");
            Assert.AreEqual(13, Economy.CoinsForServing(10, 1f, true, 0.2f, 0.1f), "10 × (1 + 0.2 + 0.1)");
        }

        [Test]
        public void 테마_가구가_많으면_그_테마_손님이_더_자주_온다()
        {
            int Count(bool forest)
            {
                int n = 0;
                for (int seed = 0; seed < 300; seed++)
                {
                    var s = new GameSession(TestData.Db(), seed);
                    if (forest)
                    {
                        s.DebugAddCoins(1000);
                        for (int i = 0; i < 5; i++) { s.Buy("plant"); s.PlaceFromInventory(0, new Cell(i, 5)); }
                    }
                    var v = s.DebugSpawnGuest();
                    if (v.Guest.theme == "forest") n++;
                }
                return n;
            }
            int plain = Count(false), forestCafe = Count(true);
            Assert.Greater(forestCafe, plain + 40, $"숲 가구 5개: {forestCafe}/300, 없음: {plain}/300");
        }

        // ------------------------------------------------------------------ 저장

        [Test]
        public void 저장하고_불러오면_코인_가구_테이블이_유지되고_예전_저장은_새로_시작한다()
        {
            var s = NewSession();
            s.DebugAddCoins(500);
            s.Buy("plant");
            s.PlaceFromInventory(0, new Cell(0, 0));
            s.MoveItem(new Cell(2, 2), new Cell(2, 3));
            var save = s.ToSaveData(1000);

            var t = NewSession();
            t.Load(save);
            Assert.AreEqual(s.Coins, t.Coins);
            Assert.AreEqual("plant", t.Layout.FurnitureAt(new Cell(0, 0)));
            Assert.IsTrue(t.Layout.IsTable(new Cell(2, 3)));
            Assert.IsFalse(t.Layout.IsTable(new Cell(2, 2)));

            save.version = 2;
            var u = NewSession();
            u.Load(save);
            Assert.AreEqual(30, u.Coins, "v1·v2 저장은 규칙이 달라 새로 시작");
            Assert.IsTrue(u.Layout.IsTable(new Cell(2, 2)));
        }
    }
}

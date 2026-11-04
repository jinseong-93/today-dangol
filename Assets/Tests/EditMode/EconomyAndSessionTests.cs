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

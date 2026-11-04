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
        public void 주문표를_넣고_완성되면_서빙_식사_뒤_결제한다()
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
            long before = s.Coins;
            Assert.IsTrue(s.Serve(t));
            Assert.AreEqual(VisitPhase.Eating, v.Phase);
            Assert.IsTrue(v.FastServe, "주문 후 15초 안");
            Run(s, 10.1f);
            Assert.AreEqual(before + 12, s.Coins, "커피 10 + 빠른 서빙 20%");
            Assert.AreEqual(1, s.Metrics.guestsServed);
            Assert.AreEqual(1, s.Payments.Count);
            CollectionAssert.DoesNotContain(s.Visits, v, "결제 후 떠남");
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
            Run(s, 10.1f);
            Assert.AreEqual(before + 10, s.Coins);
        }

        [Test]
        public void 조리_기구는_한_번에_정해진_개수만_만들고_완성품을_빼야_다음을_넣는다()
        {
            var s = NewSession();
            s.DebugSpawnGuest();
            s.DebugSpawnGuest();
            Run(s, 2.6f);
            Assert.AreEqual(2, s.Tickets.Count);
            Assert.IsTrue(s.StartTicket(s.Tickets[0]));
            Assert.IsFalse(s.StartTicket(s.Tickets[1]), "커피머신 1칸이 사용 중");
            Run(s, 4.1f);
            Assert.IsFalse(s.StartTicket(s.Tickets[1]), "완성품이 머신에 남아 있음");
            Assert.IsTrue(s.Serve(s.Tickets[0]));
            Assert.IsTrue(s.StartTicket(s.Tickets[0]));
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
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("table"), new Cell(6, 6)));
            Assert.IsTrue(s.Layout.IsTable(new Cell(6, 6)));
            Assert.IsTrue(s.MoveItem(new Cell(6, 6), new Cell(6, 5)));
            Assert.IsTrue(s.Recall(new Cell(6, 5)));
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

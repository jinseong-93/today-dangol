using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    public class EconomyTests
    {
        [Test]
        public void 코인_공식_메뉴가격_배율_보너스()
        {
            Assert.AreEqual(10, Economy.CoinsForServing(10, 1f, 0, 0.15f));
            Assert.AreEqual(15, Economy.CoinsForServing(10, 1f, 3, 0.15f));   // 10 × 1.45 = 14.5 → 15
            Assert.AreEqual(17, Economy.CoinsForServing(12, 1.2f, 1, 0.15f)); // 12 × 1.2 × 1.15 = 16.56 → 17
        }

        [Test]
        public void 자동화_전에는_오프라인_수익이_0()
        {
            var cfg = TestData.Config();
            Assert.AreEqual(0, OfflineIncome.Calculate(3600, 2, cfg, 0f, 12.0));
        }

        [Test]
        public void 오프라인_수익은_상한_4시간에서_멈춘다()
        {
            var cfg = TestData.Config();
            int four = OfflineIncome.Calculate(4 * 3600, 2, cfg, 8f, 12.0);
            int ten = OfflineIncome.Calculate(10 * 3600, 2, cfg, 8f, 12.0);
            Assert.AreEqual(four, ten);
            // 자리 2개: 2 × 60 / 48 = 2.5명/분, 자동 7.5개/분 → 2.5 × 12 × 0.1 = 3코인/분 × 240분 = 720
            Assert.AreEqual(720, four);
        }

        [Test]
        public void 업그레이드_표()
        {
            var t = new UpgradeTable(TestData.Upgrades());
            Assert.IsFalse(t.IsAutomated(0));
            Assert.IsTrue(t.IsAutomated(1));
            Assert.AreEqual(400, t.NextCost(0));
            Assert.AreEqual(-1, t.NextCost(3));
            Assert.AreEqual(1.2f, t.PriceMultiplier(3), 1e-5);
        }
    }

    public class GameSessionTests
    {
        private GameSession NewSession() => new GameSession(TestData.Db(), seed: 1);

        private static void Run(GameSession s, float seconds, float step = 0.1f)
        {
            for (float t = 0; t < seconds; t += step) s.Tick(step);
        }

        [Test]
        public void 첫_손님은_튜토리얼_강아지()
        {
            var s = NewSession();
            Run(s, 9f);
            Assert.IsNotNull(s.Waiting);
            Assert.AreEqual("dog_a", s.Waiting.Guest.id);
        }

        [Test]
        public void 지정하지_않으면_5초_뒤_자동_착석하고_힌트가_나온다()
        {
            var s = NewSession();
            Run(s, 8.5f);
            Assert.IsNotNull(s.Waiting);
            Run(s, 5.5f);
            Assert.AreEqual(1, s.Orders.Count);
            var v = s.Orders[0];
            StringAssert.StartsWith("hint.dog_a.", v.HintKey);
            StringAssert.EndsWith(".direct", v.HintKey); // 튜토리얼은 항상 직접 힌트
            Assert.GreaterOrEqual(s.Metrics.firstHintAt, 0);
        }

        [Test]
        public void 탭_6번이면_메뉴_완성_후_식사_뒤_코인과_도감이_갱신된다()
        {
            var s = NewSession();
            // 강아지 자리에 정답 가구 배치
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Buy("beanbag"));
            Assert.IsTrue(s.Buy("gramophone"));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(1, 5)));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(3, 6)));

            Run(s, 8.5f);
            Assert.IsTrue(s.SeatWaiting(0)); // (2,5) 테이블
            for (int i = 0; i < 6; i++) s.TapCraft();
            Assert.AreEqual(0, s.Orders.Count);
            Assert.AreEqual(VisitPhase.Eating, s.Seats[0].Phase);

            long before = s.Coins;
            Run(s, 41f);
            Assert.Greater(s.Coins, before);
            var rec = s.Collection.Get("dog_a");
            Assert.IsTrue(rec.regular);
            Assert.AreEqual(1, s.Collection.RegularCount);
            Assert.GreaterOrEqual(s.Metrics.firstRegularAt, 0);
        }

        [Test]
        public void 자동화하면_탭_없이도_제작된다()
        {
            var s = NewSession();
            s.DebugAddCoins(400);
            Assert.IsTrue(s.BuyUpgrade());
            Assert.IsTrue(s.IsAutomated);
            Run(s, 8.5f);
            s.SeatWaiting(0);
            Run(s, 8.5f); // 자동 8초
            Assert.AreEqual(0, s.Orders.Count);
        }

        [Test]
        public void 확장은_코인과_단골_수가_모두_필요하다()
        {
            var s = NewSession();
            s.DebugAddCoins(20000);
            Assert.IsFalse(s.CanExpand, "단골 0명");
            s.Collection.Get("dog_a").regular = true;
            s.Collection.Get("rabbit_a").regular = true;
            Assert.IsTrue(s.CanExpand);
            Assert.AreEqual(0, s.SpareTables);
            Assert.IsTrue(s.Expand());
            Assert.AreEqual(1, s.Stage);
            // v2: 확장하면 테이블 2개를 원하는 곳에 놓을 수 있다
            Assert.AreEqual(2, s.SpareTables);
            Assert.IsTrue(s.PlaceTable(new Cell(0, 0)));
            Assert.IsTrue(s.PlaceTable(new Cell(7, 7)));
            Assert.IsFalse(s.PlaceTable(new Cell(4, 4)), "상한 초과");
            Assert.AreEqual(4, s.Layout.Tables.Count);
            Assert.AreEqual(4, s.Seats.Length);
        }

        [Test]
        public void 저장하고_불러오면_상태가_유지된다()
        {
            var s = NewSession();
            s.DebugAddCoins(5000);
            s.Buy("monstera");
            s.PlaceFromInventory(0, new Cell(0, 0));
            s.BuyUpgrade();
            s.Collection.Get("cat_a").propRevealed = true;
            var save = s.ToSaveData(1000);

            var t = NewSession();
            t.Load(save);
            Assert.AreEqual(s.Coins, t.Coins);
            Assert.AreEqual(1, t.UpgradeLevel);
            Assert.AreEqual("monstera", t.Layout.FurnitureAt(new Cell(0, 0)));
            Assert.IsTrue(t.Collection.Get("cat_a").propRevealed);
        }

        // ------------------------------------------------------------------ v2: 자유 배치 테이블 + 손님이 자리 고르기

        [Test]
        public void 손님은_취향에_가장_맞는_빈자리를_스스로_고른다()
        {
            var s = NewSession();
            // 강아지(쿠션·활기·레트로) 취향 가구를 (5,2) 테이블 주변에만
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Buy("beanbag"));
            Assert.IsTrue(s.Buy("gramophone"));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(4, 2)));
            Assert.IsTrue(s.PlaceFromInventory(0, new Cell(6, 2)));
            Run(s, 8.5f);
            Assert.AreEqual("dog_a", s.Waiting.Guest.id);
            Run(s, 5.5f);   // 둘러보고 스스로 착석
            Assert.IsNull(s.Seats[0]);
            Assert.IsNotNull(s.Seats[1]);
            Assert.AreEqual("dog_a", s.Seats[1].Guest.id);
        }

        [Test]
        public void 대기_손님을_누르면_바로_자기가_고른_자리에_앉는다()
        {
            var s = NewSession();
            Run(s, 8.5f);
            Assert.IsTrue(s.SeatWaitingNow());
            Assert.IsNull(s.Waiting);
            Assert.AreEqual(1, s.Orders.Count);
        }

        [Test]
        public void 테이블은_옮기고_보관할_수_있지만_손님이_앉아_있으면_안_된다()
        {
            var s = NewSession();
            var t0 = s.Layout.Tables[0];
            Assert.IsTrue(s.MoveTable(t0, new Cell(0, 0)));
            Assert.AreEqual(new Cell(0, 0), s.Layout.Tables[0]);
            Assert.IsFalse(s.MoveTable(new Cell(0, 0), s.Layout.Tables[1]), "다른 테이블 칸으로는 못 옮김");

            Run(s, 8.5f);
            int seat = s.PickSeat(s.Waiting.Guest);
            Assert.IsTrue(s.SeatWaiting(seat));
            var busy = s.Layout.Tables[seat];
            Assert.IsTrue(s.IsTableOccupied(busy));
            Assert.IsFalse(s.MoveTable(busy, new Cell(3, 3)), "손님이 앉은 테이블");
            Assert.IsFalse(s.RecallTable(busy), "손님이 앉은 테이블");

            var free = s.Layout.Tables[1 - seat];
            Assert.IsTrue(s.RecallTable(free));
            Assert.AreEqual(1, s.Layout.Tables.Count);
            Assert.AreEqual(1, s.Seats.Length);
            Assert.AreEqual(1, s.SpareTables);
            Assert.IsFalse(s.RecallTable(s.Layout.Tables[0]), "마지막 테이블은 남김");
        }

        [Test]
        public void 테이블_위치도_저장되고_v1_저장은_기본_자리로_불러온다()
        {
            var s = NewSession();
            Assert.IsTrue(s.MoveTable(s.Layout.Tables[0], new Cell(1, 1)));
            var save = s.ToSaveData(1000);
            var t = NewSession();
            t.Load(save);
            Assert.AreEqual(new Cell(1, 1), t.Layout.Tables[0]);

            save.version = 1; save.tables = null; save.expanded = true;
            var u = NewSession();
            u.Load(save);
            Assert.AreEqual(4, u.Layout.Tables.Count, "v1 확장 저장 = 기본 2 + 예전 확장 자리 2");
            Assert.AreEqual(new Cell(2, 5), u.Layout.Tables[0]);
        }

        [Test]
        public void 오프라인_수익_수령과_2배_받기()
        {
            var s = NewSession();
            s.DebugAddCoins(400);
            s.BuyUpgrade();
            long before = s.Coins;
            int pending = s.CalculateOffline(3600);
            Assert.Greater(pending, 0);
            int got = s.ClaimOffline(2f);
            Assert.AreEqual(pending * 2, got);
            Assert.AreEqual(before + got, s.Coins);
            Assert.AreEqual(0, s.PendingOfflineCoins);
        }
    }
}

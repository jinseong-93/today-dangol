using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>v5 영업 한 판 (docs/game-design-v5.md): 사장님 할 일 줄 · 앉히기 · 주문받기 · 기구 · 두 손 나르기 · 치우기.</summary>
    public class ShiftTests
    {
        // 테스트 카페: 테이블 (2,2), 의자 (1,2)·(3,2). 카운터: 커피 머신 (2,0), 토핑대 (3,0). 사장님 대기 (2,1).
        private static GameSession Session(float arrival = 2f)
        {
            var db = TestData.Db();
            var c = db.Config.shift;
            c.enabled = true;
            c.shiftSeconds = 120f; c.arrivalSeconds = arrival; c.minArrivalSeconds = 0.5f; c.firstGuestSeconds = arrival;
            c.doorSlots = 2; c.autoSeatSeconds = 10f; c.guestCellsPerSecond = 4f; c.browseSeconds = 1f;
            c.patienceSeconds = 30f; c.eatSeconds = 5f; c.ownerCellsPerSecond = 4f; c.actionSeconds = 0.2f; c.hands = 2; c.maxTasks = 3;
            c.starHearts = new List<int> { 1, 2, 3 };
            c.stations.Add(new ShiftStationSpot { station = "coffee_machine", x = 2, y = 0 });
            c.stations.Add(new ShiftStationSpot { station = "topping", x = 3, y = 0 });
            return new GameSession(db, 7);
        }

        private static void Run(GameSession s, float seconds)
        {
            for (float t = 0; t < seconds; t += 0.1f) s.Tick(0.1f);
        }

        private static void RunUntil(GameSession s, System.Func<bool> done, float max = 60f)
        {
            for (float t = 0; t < max && !done(); t += 0.1f) s.Tick(0.1f);
            var sh = s.Shift;
            Assert.IsTrue(done(), $"시간 안에 안 됨 — {sh.Phase} 남은 {sh.TimeLeft:0} · 사장님 {sh.OwnerCell} 손 [{string.Join(",", sh.Hands)}] 일 {sh.Current?.Kind}{sh.Current?.Target} 기다림 {sh.Working:0.0} 줄 {sh.Tasks.Count} · 기구 "
                + string.Join(" ", sh.Stations.Select(x => x.Id + ":" + string.Join("/", x.Slots.Select(q => (q.Product ?? "-") + q.Remaining.ToString("0.0")))))
                + " · 손님 " + string.Join(" ", sh.Guests.Select(g => g.Guest.id + ":" + g.State)));
        }

        [Test]
        public void 영업_한_바퀴_앉히고_주문받고_만들고_나르고_치우면_코인을_받는다()
        {
            var s = Session();
            var sh = s.Shift;
            Assert.IsTrue(sh.Start());
            Assert.AreEqual(ShiftPhase.Open, sh.Phase);
            RunUntil(s, () => sh.Guests.Any(g => g.State == ShiftGuestState.AtDoor));
            var guest = sh.Guests.First();
            var seat = new Cell(1, 2);
            Assert.IsTrue(sh.SeatGuest(guest, seat));
            Assert.AreEqual(ShiftGuestState.Walking, guest.State);
            RunUntil(s, () => guest.State == ShiftGuestState.WantsOrder);

            Assert.IsTrue(sh.TapCell(seat), "손님 자리를 누르면 할 일");
            RunUntil(s, () => guest.State == ShiftGuestState.Ordered);
            Assert.AreEqual("coffee", guest.Menu, "토핑대가 없으면 커피만");
            Assert.LessOrEqual(System.Math.Abs(sh.OwnerCell.X - seat.X) + System.Math.Abs(sh.OwnerCell.Y - seat.Y), 1, "사장님이 손님 옆까지 걸어감");

            Assert.IsTrue(sh.TapCell(new Cell(2, 0)), "기구 켜기");
            RunUntil(s, () => sh.Stations[0].Slots[0].Busy);
            Assert.IsTrue(sh.TapCell(new Cell(2, 0)), "다 되면 꺼내기 (미리 눌러 둠)");
            RunUntil(s, () => sh.Hands.Contains("coffee"));
            long coinsBefore = s.Coins;
            Assert.IsTrue(sh.TapCell(seat));
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            Assert.AreEqual(0, sh.Hands.Count);
            Assert.AreEqual(1, sh.Stats.Served);
            Assert.Greater(sh.Stats.Hearts, 0);
            Assert.AreEqual(coinsBefore, s.Coins, "코인은 먹고 나갈 때 테이블에 남김");

            RunUntil(s, () => guest.State == ShiftGuestState.Gone);
            Assert.IsTrue(sh.Seats[seat].Dirty);
            Assert.Greater(sh.Seats[seat].Coins, 0);
            Assert.IsFalse(sh.IsSeatFree(seat), "치우기 전엔 못 앉힘");
            Assert.IsTrue(sh.TapCell(seat), "그릇 치우기");
            RunUntil(s, () => !sh.Seats[seat].Dirty);
            Assert.Greater(s.Coins, coinsBefore, "치우며 코인 받음");
            Assert.IsTrue(sh.IsSeatFree(seat));
        }

        [Test]
        public void 할_일_줄은_maxTasks까지_쌓이고_번호로_취소한다()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            Assert.IsTrue(sh.TapCell(new Cell(2, 0)));
            Assert.IsTrue(sh.TapCell(new Cell(2, 0)));
            Assert.IsTrue(sh.TapCell(new Cell(2, 0)));
            Assert.IsFalse(sh.TapCell(new Cell(2, 0)), "maxTasks 3");
            Assert.IsTrue(sh.CancelTask(1));
            Assert.AreEqual(2, sh.Tasks.Count);
            Assert.IsFalse(sh.TapCell(new Cell(0, 5)), "빈 바닥은 할 일 아님");
        }

        [Test]
        public void 안_앉히면_10초_뒤_알아서_앉고_너무_기다리면_그냥_간다()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            RunUntil(s, () => sh.Guests.Count > 0);
            s.Config.shift.arrivalSeconds = 100000f; s.Config.shift.minArrivalSeconds = 100000f;   // 손님 하나만
            var g = sh.Guests[0];
            Run(s, 9.5f);
            Assert.AreEqual(ShiftGuestState.AtDoor, g.State);
            Run(s, 1f);
            Assert.AreEqual(ShiftGuestState.Walking, g.State, "알아서 빈자리로");
            long coins = s.Coins;
            RunUntil(s, () => g.State == ShiftGuestState.Gone, 60f);
            Assert.IsTrue(g.Unserved);
            Assert.AreEqual(1, sh.Stats.LeftUnserved);
            Assert.AreEqual(coins, s.Coins, "그 손님 코인만 없음 — 다른 벌점 없음");
            Assert.IsTrue(sh.IsSeatFree(g.Seat), "못 받고 간 자리는 그릇 없음");
        }

        [Test]
        public void 시간이_다_되면_새_손님이_안_오고_다_나가면_결과와_별()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            RunUntil(s, () => sh.Guests.Any(g => g.State == ShiftGuestState.AtDoor));
            var g0 = sh.Guests[0];
            sh.SeatGuest(g0, new Cell(1, 2));
            RunUntil(s, () => g0.State == ShiftGuestState.WantsOrder);
            sh.TapCell(new Cell(1, 2));
            RunUntil(s, () => g0.State == ShiftGuestState.Ordered);
            sh.TapCell(new Cell(2, 0)); sh.TapCell(new Cell(2, 0)); sh.TapCell(new Cell(1, 2));
            RunUntil(s, () => g0.State == ShiftGuestState.Eating);
            RunUntil(s, () => sh.Phase == ShiftPhase.Result, 200f);
            Assert.AreEqual(0, sh.Seats.Values.Sum(x => x.Coins), "마감 때 테이블 코인은 다 받음");
            Assert.GreaterOrEqual(sh.Stats.Stars, 1);
            Assert.Greater(sh.Stats.Coins, 0);
            sh.Dismiss();
            Assert.AreEqual(ShiftPhase.Ready, sh.Phase);
            Assert.IsTrue(sh.Start(), "다음 영업");
        }

        [Test]
        public void 토핑대는_손에_든_커피를_라떼로_바꾼다()
        {
            var s = Session();
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.BuyStation("topping"));
            var sh = s.Shift;
            sh.Start();
            Assert.AreEqual(2, sh.Stations.Count);
            sh.TapCell(new Cell(2, 0));
            RunUntil(s, () => sh.Stations[0].Slots[0].Busy);
            sh.TapCell(new Cell(2, 0));
            RunUntil(s, () => sh.Hands.Contains("coffee"));
            sh.TapCell(new Cell(3, 0));
            RunUntil(s, () => sh.Stations[1].Slots[0].Product == "latte");
            Assert.IsFalse(sh.Hands.Contains("coffee"));
            sh.TapCell(new Cell(3, 0));
            RunUntil(s, () => sh.Hands.Contains("latte"));
        }

        [Test]
        public void 카운터_기구_칸에는_가구를_못_놓는다()
        {
            var s = Session();
            Assert.IsFalse(s.Layout.IsEmpty(new Cell(2, 0)));
            Assert.IsTrue(s.Layout.Reserved.Contains(new Cell(3, 0)));
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Buy("plant"));
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(2, 0)));
        }
    }
}

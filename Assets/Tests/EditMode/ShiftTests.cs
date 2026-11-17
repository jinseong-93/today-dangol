using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>v6 영업 한 판 (docs/game-design-v6.md 4장 · 10장): 자동 착석 · 음료 내리기 · 주방 · 인내심 · 콤보·팁 · 지나가며 치우기 · 몰림.</summary>
    public class ShiftTests
    {
        // 테스트 카페: 테이블 (2,2), 의자 (1,2)·(3,2). 카운터: 머신 (2,0), 픽업대 (4,0). 사장님 대기 (2,1).
        private static GameSession Session(string menu = "coffee", float every = 100f, int group = 1)
        {
            var db = TestData.Db();
            if (!db.Menus.Exists(m => m.id == "cookie")) db.Menus.Add(new MenuDef { id = "cookie", nameKey = "menu.cookie", price = 15, station = "oven" });
            var c = db.Config.shift;
            c.enabled = true;
            c.shiftSeconds = 120f;
            c.waves = new List<ShiftWave> { new ShiftWave { from = 0f, to = 100f, every = every, firstAfter = 0.5f, groupMin = group, groupMax = group } };
            c.doorSlots = 3; c.guestCellsPerSecond = 4f; c.patienceSeconds = 20f; c.patienceGreen = 0.5f; c.patienceRed = 0.25f; c.favoritePatience = 1f;
            c.eatSeconds = 3f; c.ownerCellsPerSecond = 4f; c.actionSeconds = 0.2f; c.hands = 2;
            c.pourPerSecond = 0.5f; c.pourLine = 0.75f; c.pourPerfectBand = 0.05f; c.pourGoodBand = 0.2f; c.pourOverflow = 1f; c.pourSpillSeconds = 0.5f;
            c.kitchenSlots = 1; c.pickupSlots = 4;
            c.tipRate = 0.5f; c.perfectAccuracy = 1.5f; c.goodAccuracy = 1f; c.yellowTip = 0.5f; c.comboTipStep = 0.1f; c.comboTipMax = 1f;
            c.starCoins = new List<int> { 1, 2, 3 };
            c.menus = new List<ShiftMenu> { new ShiftMenu { id = menu, pour = menu == "coffee", kitchenSeconds = 2f } };
            c.stations.Add(new ShiftStationSpot { station = "coffee_machine", role = "machine", x = 2, y = 0 });
            c.stations.Add(new ShiftStationSpot { station = "pickup", role = "pickup", x = 4, y = 0 });
            return new GameSession(db, 7);
        }

        private static void Run(GameSession s, float seconds)
        {
            for (float t = 0; t < seconds; t += 0.05f) s.Tick(0.05f);
        }

        private static void RunUntil(GameSession s, System.Func<bool> done, float max = 60f)
        {
            for (float t = 0; t < max && !done(); t += 0.05f) s.Tick(0.05f);
            var sh = s.Shift;
            Assert.IsTrue(done(), $"시간 안에 안 됨 — {sh.Phase} 남은 {sh.TimeLeft:0} · 사장님 {sh.OwnerCell} 목표 {sh.Goal}{sh.GoalCell} 손 [{string.Join(",", sh.Hands.Select(h => h.Menu + h.Grade))}] 잔 {sh.PourFill:0.00}"
                + " · 손님 " + string.Join(" ", sh.Guests.Select(g => g.Guest.id + ":" + g.State + ":" + g.Menu)));
        }

        /// <summary>선 근처까지 꾹 누르고 뗌.</summary>
        private static PourGrade PourTo(GameSession s, float target)
        {
            var sh = s.Shift;
            Assert.IsTrue(sh.BeginPour(), "내리기 시작");
            while (sh.Pouring && sh.PourFill < target) s.Tick(0.01f);
            return sh.EndPour();
        }

        private static ShiftGuest WaitGuest(GameSession s)
        {
            var sh = s.Shift;
            RunUntil(s, () => sh.Guests.Any(g => g.State == ShiftGuestState.Waiting));
            return sh.Guests.First(g => g.State == ShiftGuestState.Waiting);
        }

        [Test]
        public void 손님은_알아서_앉아_바로_주문하고_커피를_완벽하게_내려_건네면_코인과_팁을_바로_받는다()
        {
            var s = Session();
            var sh = s.Shift;
            Assert.IsTrue(sh.Start());
            var guest = WaitGuest(s);
            Assert.AreEqual("coffee", guest.Menu, "자리에 앉자마자 주문");
            Assert.IsTrue(sh.Seats.ContainsKey(guest.Seat));

            Assert.IsTrue(sh.TapCell(sh.MachineCell), "머신을 누르면 그리로");
            RunUntil(s, () => sh.AtMachine);
            Assert.AreEqual(PourGrade.Perfect, PourTo(s, 0.75f));
            Assert.AreEqual(1, sh.Hands.Count);
            Assert.AreEqual(PourGrade.Perfect, sh.Hands[0].Grade);
            Assert.IsFalse(sh.CanPour, "주문이 하나뿐이면 더 못 내림 (미리 내려 두기 없음)");

            long before = s.Coins;
            Assert.IsTrue(sh.TapCell(guest.Seat));
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            Assert.AreEqual(0, sh.Hands.Count);
            Assert.AreEqual(1, sh.Stats.Served);
            Assert.AreEqual(1, sh.Combo, "초록일 때 주면 콤보 +1");
            Assert.Greater(sh.Stats.Tips, 0);
            Assert.AreEqual(before + sh.Stats.Coins, s.Coins, "서빙하는 순간 코인을 받음");
            Assert.AreEqual(10 + sh.Tip(10, PourGrade.Perfect, PatienceBand.Green, 1), sh.Stats.Coins);
        }

        [Test]
        public void 주문이_없으면_내릴_수_없다()
        {
            var s = Session(every: 100f);
            var sh = s.Shift;
            sh.Start();
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine, 5f);
            Assert.IsFalse(sh.CanPour);
            Assert.IsFalse(sh.BeginPour());
        }

        [Test]
        public void 너무_적게_떼면_잔이_남아_이어서_내리고_넘치면_다시_내린다()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);

            Assert.AreEqual(PourGrade.None, PourTo(s, 0.3f), "선보다 한참 모자라면 판정 없음");
            Assert.Greater(sh.PourFill, 0.25f, "잔이 머신에 남음");
            Assert.AreEqual(0, sh.Hands.Count);

            Assert.IsTrue(sh.BeginPour());
            while (sh.Pouring) s.Tick(0.01f);       // 계속 누르고 있으면 넘침
            Assert.AreEqual(1, sh.Stats.Spills);
            Assert.AreEqual(0f, sh.PourFill);
            Assert.IsFalse(sh.CanPour, "넘친 뒤 잠깐은 못 내림");
            Run(s, 0.6f);
            Assert.IsTrue(sh.CanPour);
            Assert.AreEqual(PourGrade.Good, PourTo(s, 0.62f), "조금 모자라면 좋음");
            Assert.AreEqual(PourGrade.Good, sh.Hands[0].Grade);
        }

        [Test]
        public void 쿠키는_주방이_만들어_픽업대에_올리고_사장님이_들어서_건넨다()
        {
            var s = Session("cookie");
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            Assert.AreEqual("cookie", guest.Menu);
            Assert.AreEqual(1, sh.Kitchen.Count, "주문이 들어오면 주방이 바로 만듦");
            RunUntil(s, () => sh.Pickup.Count == 1);
            Assert.AreEqual(0, sh.Kitchen.Count);

            Assert.IsTrue(sh.TapCell(sh.PickupCell));
            RunUntil(s, () => sh.Hands.Count == 1);
            Assert.AreEqual(0, sh.Pickup.Count);
            sh.TapCell(guest.Seat);
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            Assert.AreEqual(15 + sh.Tip(15, PourGrade.Good, PatienceBand.Green, 1), sh.Stats.Coins, "음식 팁은 '좋음'과 같은 정확도");
        }

        [Test]
        public void 인내심이_다_닳으면_그냥_가고_콤보만_끊긴다()
        {
            var s = Session(every: 100f);
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            long coins = s.Coins;
            Run(s, 21f);
            Assert.AreEqual(ShiftGuestState.Gone, guest.State);
            Assert.IsTrue(guest.Unserved);
            Assert.AreEqual(1, sh.Stats.LeftUnserved);
            Assert.AreEqual(coins, s.Coins, "벌점 없음");
            Assert.IsFalse(sh.Seats[guest.Seat].Dirty, "안 먹고 간 자리는 그릇 없음");
        }

        [Test]
        public void 빨강일_때_주면_콤보가_끊기고_팁이_없다()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            RunUntil(s, () => sh.BandOf(guest) == PatienceBand.Red);
            sh.TapCell(guest.Seat);
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            Assert.AreEqual(0, sh.Combo);
            Assert.AreEqual(0, sh.Stats.Tips, "늦으면 팁만 없음");
            Assert.AreEqual(10, sh.Stats.Coins, "가격은 받음");
        }

        [Test]
        public void 팁은_정확도와_콤보와_인내심_색을_곱한다()
        {
            var s = Session();
            var sh = s.Shift;
            Assert.AreEqual(5, sh.Tip(10, PourGrade.Good, PatienceBand.Green, 0));
            Assert.AreEqual(8, sh.Tip(10, PourGrade.Perfect, PatienceBand.Green, 0));
            Assert.AreEqual(10, sh.Tip(10, PourGrade.Good, PatienceBand.Green, 10), "콤보 10 = ×2 (상한)");
            Assert.AreEqual(10, sh.Tip(10, PourGrade.Good, PatienceBand.Green, 30), "상한");
            Assert.AreEqual(3, sh.Tip(10, PourGrade.Good, PatienceBand.Yellow, 0));
            Assert.AreEqual(0, sh.Tip(10, PourGrade.Perfect, PatienceBand.Red, 9));
        }

        [Test]
        public void 다_먹은_자리는_사장님이_옆을_지나가면_저절로_치운다()
        {
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            sh.TapCell(guest.Seat);
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            sh.TapCell(sh.MachineCell);                 // 먹는 동안 머신으로 돌아감
            RunUntil(s, () => guest.State == ShiftGuestState.Gone);
            Assert.IsTrue(sh.Seats[guest.Seat].Dirty);
            Assert.IsFalse(sh.IsSeatFree(guest.Seat), "그릇이 있으면 다음 손님이 못 앉음");
            // 자리 옆 바닥 칸으로 걸어가기만 함
            var by = new Cell(guest.Seat.X, guest.Seat.Y + 1);
            Assert.IsTrue(sh.TapCell(by));
            RunUntil(s, () => !sh.Seats[guest.Seat].Dirty);
            Assert.IsTrue(sh.IsSeatFree(guest.Seat));
        }

        [Test]
        public void 자리가_없으면_문_앞에서_기다리다_자리가_나면_앉는다()
        {
            var s = Session(every: 1f, group: 3);
            var sh = s.Shift;
            sh.Start();
            Run(s, 1.2f);
            Assert.AreEqual(3, sh.Guests.Count, "한 무리 3명");
            Run(s, 2f);
            Assert.AreEqual(2, sh.GuestsSeated, "자리 2개");
            Assert.IsTrue(sh.Guests.Any(g => g.State == ShiftGuestState.AtDoor), "한 명은 문 앞");
        }

        [Test]
        public void 구간_밖에는_새_손님이_없고_시간이_끝나면_남은_손님을_보내고_결과로()
        {
            var s = Session(every: 2f);
            var c = s.Config.shift;
            c.waves = new List<ShiftWave> { new ShiftWave { from = 0f, to = 3f, every = 2f, firstAfter = 0.5f } };
            c.shiftSeconds = 10f;
            var sh = s.Shift;
            sh.Start();
            Run(s, 3.1f);
            Assert.Greater(sh.Guests.Count, 0);
            int last = sh.Guests.Max(g => g.Id);
            Run(s, 5f);
            Assert.IsFalse(sh.Guests.Any(g => g.Id > last), "마무리 구간엔 새 손님 없음");
            RunUntil(s, () => sh.Phase == ShiftPhase.Result, 40f);
            Assert.AreEqual(0, sh.Hands.Count);
        }

        [Test]
        public void 화면이_그리는_중이면_손님이_자리에_닿았을_때_주문하고_그때부터_인내심이_닳는다()
        {
            var s = Session();
            s.ViewDrivesArrival = true;
            s.Config.shift.walkInGrace = 5f;
            var sh = s.Shift;
            sh.Start();
            RunUntil(s, () => sh.Guests.Any(g => g.State == ShiftGuestState.Walking));
            var g = sh.Guests.First();
            Run(s, 2f);
            Assert.AreEqual(ShiftGuestState.Walking, g.State, "정원 길을 걷는 동안은 주문 안 함");
            Assert.AreEqual(1f, g.PatienceLeft, 1e-3, "걷는 동안 인내심 그대로");
            sh.Arrive(g);
            Assert.AreEqual(ShiftGuestState.Waiting, g.State);
            Assert.IsNotNull(g.Menu);

            var s2 = Session(); s2.ViewDrivesArrival = true; s2.Config.shift.walkInGrace = 5f;
            s2.Shift.Start();
            RunUntil(s2, () => s2.Shift.Guests.Any(x => x.State == ShiftGuestState.Waiting), 20f);   // 화면이 끝내 안 알려 줘도 걷는 시간 + 5초 뒤엔 앉음
        }

        [Test]
        public void 손님에게_갈_때는_뒤가_아니라_옆_칸에_선다()
        {
            // 의자 (1,2): 옆 (0,2) · 뒤 (1,1) · 앞 (1,3). 뒤 칸이 1걸음 더 가깝지만 3/4 시점에서 손님 머리에 가려지니 옆으로.
            var s = Session();
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            sh.TapCell(guest.Seat);
            RunUntil(s, () => guest.State == ShiftGuestState.Eating);
            Assert.AreEqual(guest.Seat.Y, sh.OwnerCell.Y, $"자리 {guest.Seat} 옆 줄에 서야 함 (사장님 {sh.OwnerCell})");
            Assert.AreEqual(1, System.Math.Abs(sh.OwnerCell.X - guest.Seat.X));
        }

        // ---------------------------------------------------------------- 정원 · 특별 메뉴

        private static GameSession GardenSession()
        {
            var s = Session("cookie");
            var db = s.Db;
            db.Menus.Add(new MenuDef { id = "strawberry_cake", nameKey = "menu.strawberry_cake", price = 40, station = "oven" });
            var c = db.Config.shift;
            c.menus.Add(new ShiftMenu { id = "strawberry_cake", pour = false, kitchenSeconds = 2f, ingredient = "strawberry" });
            c.crops = new List<ShiftCrop> { new ShiftCrop { id = "strawberry_patch", ingredient = "strawberry", shifts = 2, yield = 3, seedCost = 40 } };
            c.plots = 2; c.ingredientCap = 5; c.specialChance = 1f;
            c.shiftSeconds = 10f;
            var s2 = new GameSession(db, 7);
            s2.DebugAddCoins(1000);
            return s2;
        }

        private static void PlayOneShift(GameSession s)
        {
            var sh = s.Shift;
            Assert.IsTrue(sh.Start());
            RunUntil(s, () => sh.Phase == ShiftPhase.Result, 120f);
            sh.Dismiss();
        }

        [Test]
        public void 정원은_심고_영업_판_수만큼_자라면_거둬서_재료가_된다()
        {
            var s = GardenSession();
            Assert.AreEqual(2, s.ShiftPlots.Count);
            long coins = s.Coins;
            Assert.IsTrue(s.Plant(0, "strawberry_patch"));
            Assert.AreEqual(coins - 40, s.Coins, "씨앗 값");
            Assert.IsFalse(s.Plant(0, "strawberry_patch"), "이미 심은 밭");
            Assert.IsFalse(s.IsPlotRipe(0));
            PlayOneShift(s);
            Assert.IsFalse(s.IsPlotRipe(0), "1판");
            Assert.AreEqual(0, s.HarvestPlot(0), "덜 익으면 못 거둠");
            PlayOneShift(s);
            Assert.IsTrue(s.IsPlotRipe(0), "2판이면 익음");
            Assert.AreEqual(3, s.HarvestPlot(0));
            Assert.AreEqual(3, s.Ingredient("strawberry"));
            Assert.IsNull(s.ShiftPlots[0].Crop, "거두면 빈 밭");
            Assert.AreEqual("strawberry_cake", s.TodaySpecial, "처음 거두면 알아서 오늘의 특별 메뉴");
        }

        [Test]
        public void 재료는_상한까지만_쌓이고_영업_중에는_심거나_거두지_못한다()
        {
            var s = GardenSession();
            s.DebugAddIngredient("strawberry", 4);
            s.Plant(0, "strawberry_patch"); s.Plant(1, "strawberry_patch");
            PlayOneShift(s); PlayOneShift(s);
            // 2026-11-17: 넘친 건 버리던 것 → 들어가는 만큼만 거두고 나머지는 밭에 남김 (씨앗 코인이 '+0'으로 날아가지 않게)
            Assert.AreEqual(1, s.HarvestPlot(0), "4 + 3 → 상한 5까지 1개");
            Assert.AreEqual(5, s.Ingredient("strawberry"));
            Assert.AreEqual(2, s.PlotLeft(0), "나머지 2개는 밭에");
            Assert.IsTrue(s.IsPlotRipe(0), "익은 채로 남음");
            Assert.IsFalse(s.CanHarvest(0), "창고가 꽉 참");
            Assert.IsFalse(s.AnyHarvestable, "'거둬요' 안내도 안 뜸");
            var s2 = new GameSession(s.Db, 3);
            s2.Load(s.ToSaveData(0));
            Assert.AreEqual(2, s2.PlotLeft(0), "남은 수확도 저장됨");
            s.DebugAddIngredient("strawberry", -3);
            Assert.AreEqual(2, s.HarvestPlot(0), "자리가 나면 남은 것 거둠");
            Assert.IsNull(s.ShiftPlots[0].Crop, "다 거두면 빈 밭");
            Assert.AreEqual(4, s.Ingredient("strawberry"));
            s.Shift.Start();
            Assert.AreEqual(0, s.HarvestPlot(1), "영업 중엔 못 거둠");
            Assert.IsFalse(s.Plant(0, "strawberry_patch"), "영업 중엔 못 심음");
        }

        [Test]
        public void 오늘의_특별_메뉴는_주문_하나에_재료_하나를_쓰고_못_받고_가면_돌려준다()
        {
            var s = GardenSession();
            s.DebugAddIngredient("strawberry", 2);
            Assert.IsTrue(s.SetTodaySpecial("strawberry_cake"));
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            Assert.AreEqual("strawberry_cake", g.Menu, "확률 1이면 특별 메뉴");
            Assert.IsTrue(g.Special);
            Assert.AreEqual(1, s.Ingredient("strawberry"), "주문할 때 하나 씀");
            Run(s, 25f);                                     // 아무도 안 가져다줌 → 그냥 감
            Assert.AreEqual(ShiftGuestState.Gone, g.State);
            Assert.GreaterOrEqual(s.Ingredient("strawberry"), 1, "못 받고 가면 돌려받음");
        }

        [Test]
        public void 특별_메뉴를_건네면_비싸게_받고_결과에_센다()
        {
            var s = GardenSession();
            s.Config.shift.shiftSeconds = 120f;
            s.Config.shift.waves[0].every = 4f;               // 두 번째 손님도 오게
            s.DebugAddIngredient("strawberry", 1);
            s.SetTodaySpecial("strawberry_cake");
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            RunUntil(s, () => sh.Pickup.Contains("strawberry_cake"));
            sh.TapCell(sh.PickupCell);
            RunUntil(s, () => sh.Hands.Count == 1);
            sh.TapCell(g.Seat);
            RunUntil(s, () => g.State == ShiftGuestState.Eating);
            Assert.AreEqual(1, sh.Stats.Specials);
            Assert.GreaterOrEqual(sh.Stats.Coins, 40);
            Assert.AreEqual(0, s.Ingredient("strawberry"));
            var g2 = WaitGuest(s);
            Assert.AreEqual("cookie", g2.Menu, "재료가 떨어지면 기본 메뉴만");
        }

        [Test]
        public void 정원과_특별_메뉴는_저장된다()
        {
            var s = GardenSession();
            s.Plant(1, "strawberry_patch");
            PlayOneShift(s);
            s.DebugAddIngredient("strawberry", 2);
            s.SetTodaySpecial("strawberry_cake");
            var save = s.ToSaveData(0);
            var s2 = new GameSession(s.Db, 3);
            s2.Load(save);
            Assert.AreEqual("strawberry_patch", s2.ShiftPlots[1].Crop);
            Assert.AreEqual(1, s2.ShiftPlots[1].Grown);
            Assert.AreEqual("strawberry_cake", s2.TodaySpecial);
            Assert.AreEqual(1, s2.ShiftsPlayed);
        }

        [Test]
        public void 특별_메뉴를_없음으로_고르면_거둬도_다시_고르지_않고_저장된다()
        {
            var s = GardenSession();
            Assert.IsTrue(s.SetTodaySpecial(null));
            s.Plant(0, "strawberry_patch");
            PlayOneShift(s); PlayOneShift(s);
            Assert.AreEqual(3, s.HarvestPlot(0));
            Assert.IsNull(s.TodaySpecial, "'없음'을 고른 채");
            var s2 = new GameSession(s.Db, 3);
            s2.Load(s.ToSaveData(0));
            s2.Plant(0, "strawberry_patch");
            PlayOneShift(s2); PlayOneShift(s2);
            s2.DebugAddIngredient("strawberry", -3);
            Assert.AreEqual(3, s2.HarvestPlot(0));
            Assert.IsNull(s2.TodaySpecial, "불러온 뒤에도 '없음'");
            Assert.IsTrue(s2.SetTodaySpecial("strawberry_cake"));
        }

        [Test]
        public void 영업_중_저장에는_못_받은_특별_메뉴_재료가_돌아가_있다()
        {
            // 영업 중에 앱을 끄면 그 판은 저장 안 됨 → 주문에 쓴 재료만 사라졌음 (2026-11-17 검토)
            var s = GardenSession();
            s.DebugAddIngredient("strawberry", 3);
            s.SetTodaySpecial("strawberry_cake");
            var sh = s.Shift;
            Assert.IsTrue(sh.Start());
            RunUntil(s, () => sh.Guests.Exists(g => g.Special), 30f);
            int used = sh.Guests.FindAll(g => g.Special && g.State != ShiftGuestState.Eating && g.State != ShiftGuestState.Gone).Count;
            Assert.Greater(used, 0);
            Assert.AreEqual(3 - used, s.Ingredient("strawberry"), "주문에 재료를 씀");
            var save = s.ToSaveData(0);
            Assert.AreEqual(3, save.ingredients.Find(c => c.id == "strawberry").n, "저장엔 돌려준 셈");
            Assert.AreEqual(3 - used, s.Ingredient("strawberry"), "지금 판은 그대로");
        }

        [Test]
        public void 저장된_테이블이_카운터_칸에_있으면_보관함으로_간다()
        {
            // 옛 저장을 v6 마을 속 카페로 열면 카운터 앞판 칸에 테이블이 놓일 수 있었음 (2026-11-09 코드 검토)
            var s = Session();
            var save = s.ToSaveData(0);
            save.tableIds.Add(new PlacedData { id = "table", x = 2, y = 0 });   // 커피 머신 칸 (Reserved)
            var s2 = new GameSession(s.Db, 3);
            s2.Load(save);
            Assert.IsFalse(s2.Layout.IsTable(new Cell(2, 0)), "카운터 칸엔 안 놓임");
            Assert.Contains("table", s2.Inventory, "보관함으로");
        }

        [Test]
        public void 아무도_안_시킨_것은_내려놓을_수_있다()
        {
            var s = Session("cookie");
            var sh = s.Shift;
            sh.Start();
            var guest = WaitGuest(s);
            RunUntil(s, () => sh.Pickup.Count == 1);
            sh.TapCell(sh.PickupCell);
            RunUntil(s, () => sh.Hands.Count == 1);
            Assert.IsTrue(sh.Drop(0));
            Assert.AreEqual(0, sh.Hands.Count);
        }
        // ---------------------------------------------------------------- 2026-11-10 전체 점검: 길 막힘 · 기구 레벨 · 코인 하나 · 가게 값

        [Test]
        public void 사장님이_서는_머신과_픽업대_앞_칸에는_가구를_못_놓는다()
        {
            // 40판 봇 시뮬: 테이블 세트 의자가 머신 앞 칸을 막자 그 뒤로 손님을 한 명도 못 받았음
            var s = Session();
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Buy("plant"));
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(2, 1)), "머신 앞 칸");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(4, 1)), "픽업대 앞 칸");
            Assert.IsTrue(s.Buy("set2"));   // 의자 (-1, 0) · (0, -1)
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(5, 1)), "세트 의자가 픽업대 앞 칸(4,1)에 걸림");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 1)), "다른 칸엔 놓임");
            var sh = s.Shift;
            sh.Start();
            Assert.IsTrue(sh.TapCell(sh.MachineCell), "머신으로 갈 수 있음");
        }

        [Test]
        public void 저장된_가구가_사장님이_서는_칸에_있으면_보관함으로_간다()
        {
            var s = Session();
            var save = s.ToSaveData(0);
            save.placed.Add(new PlacedData { id = "plant", x = 2, y = 1 });
            var s2 = new GameSession(s.Db, 3);
            s2.Load(save);
            Assert.IsNull(s2.Layout.FurnitureAt(new Cell(2, 1)));
            Assert.Contains("plant", s2.Inventory);
        }

        [Test]
        public void 가구로_길이_막힌_자리에는_손님을_안_앉힌다()
        {
            var s = Session(every: 1f, group: 2);
            s.DebugAddCoins(1000);
            foreach (var c in new[] { new Cell(0, 2), new Cell(1, 1), new Cell(1, 3) })   // 의자 (1,2) 둘레를 막음 (오른쪽은 테이블)
            {
                Assert.IsTrue(s.Buy("plant"));
                Assert.IsTrue(s.PlaceFromInventory(s.Inventory.Count - 1, c));
            }
            var sh = s.Shift;
            Assert.AreEqual(1, sh.UnreachableSeatCount());
            sh.Start();
            Assert.IsFalse(sh.Seats.ContainsKey(new Cell(1, 2)), "막힌 자리는 영업에서 빠짐");
            Assert.IsTrue(sh.Seats.ContainsKey(new Cell(3, 2)));
            Run(s, 10f);
            Assert.IsNull(sh.GuestAtSeat(new Cell(1, 2)));
            Assert.AreEqual(0, sh.Stats.LeftUnserved, "못 받을 자리에 앉혀 놓고 돌려보내지 않음");
        }

        [Test]
        public void 머신_레벨이_오르면_완벽_폭이_넓어지고_오븐_레벨이_오르면_주방이_빨라진다()
        {
            var s = Session("cookie");
            var c = s.Config.shift;
            c.pourBandPerLevel = 0.02f; c.pourPerfectBandMax = 0.08f; c.machineStation = "coffee_machine"; c.kitchenStation = "coffee_machine";
            s.Config.stationUpgrade.costs = new List<int> { 10, 10, 10 }; s.Config.stationUpgrade.cookSpeedPerLevel = 0.25f;
            s.DebugAddCoins(100);
            var sh = s.Shift;
            Assert.AreEqual(0.05f, sh.PerfectBand, 1e-4);
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(0.07f, sh.PerfectBand, 1e-4);
            Assert.IsTrue(s.UpgradeStation("coffee_machine")); Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(0.08f, sh.PerfectBand, 1e-4, "상한");
            sh.Start();
            WaitGuest(s);
            Assert.AreEqual(1, sh.Kitchen.Count + sh.Pickup.Count);
            if (sh.Kitchen.Count > 0) Assert.AreEqual(2f * 0.3f, sh.Kitchen[0].Total, 1e-3, "주방 2초 × (1 − 0.25 × 3레벨, 하한 0.3)");
        }

        [Test]
        public void 넓어진_완벽_폭_안이면_완벽이다()
        {
            var s = Session();
            s.Config.shift.pourBandPerLevel = 0.04f; s.Config.shift.pourPerfectBandMax = 0.12f;
            s.Config.stationUpgrade.costs = new List<int> { 10 };
            s.DebugAddCoins(100);
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));   // 폭 0.09
            var sh = s.Shift;
            sh.Start();
            WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            Assert.AreEqual(PourGrade.Perfect, PourTo(s, 0.82f), "선 0.75에서 0.07 넘음 — 레벨 1이면 좋음");
        }

        [Test]
        public void 코인만_쓰는_영업에서는_상위_가구도_코인으로_사고_손님이_재화를_안_준다()
        {
            var s = Session(every: 5f);
            s.Config.shift.coinsOnly = true;
            s.Config.shop.decorMultiplier = 70f; s.Config.shop.premiumMultiplier = 50f;
            s.Config.shop.shiftDecorMultiplier = 6f; s.Config.shop.shiftPremiumMultiplier = 12f;
            Assert.IsFalse(s.UsesTokens);
            Assert.AreEqual(600, s.PriceOf(s.Db.GetFurniture("plant")), "장식 100 × 6");
            Assert.AreEqual(600, s.PriceOf(s.Db.GetFurniture("hearth")), "상위 50 × 12");
            Assert.AreEqual(40, s.PriceOf(s.Db.GetFurniture("chair")), "의자·테이블은 그대로");
            s.DebugAddCoins(600);
            Assert.AreEqual(0, s.Tokens("forest"));
            Assert.IsTrue(s.Buy("hearth"), "재화 없이 코인만");
            Assert.AreEqual(0, s.Tokens("forest"));
            foreach (var gd in s.Db.Guests) s.DebugAddHearts(gd.id, 500);   // 모두 단짝 — 예전 규칙이면 방문마다 재화
            s.Config.affection.tokenEveryVisits = 1;
            var sh = s.Shift;
            sh.Start();
            for (int i = 0; i < 2; i++)
            {
                var g = WaitGuest(s);
                sh.TapCell(sh.MachineCell);
                RunUntil(s, () => sh.AtMachine);
                PourTo(s, 0.75f);
                sh.TapCell(g.Seat);
                RunUntil(s, () => g.State == ShiftGuestState.Eating);
            }
            Assert.AreEqual(2, sh.Stats.Served);
            Assert.AreEqual(0, s.Tokens("forest") + s.Tokens("ocean") + s.Tokens("retro"));
        }

        [Test]
        public void 마을_속_카페_가게에는_그림에_안_보이는_벽_장식과_정원_가구가_없다()
        {
            var s = Session();
            Assert.IsTrue(s.ShopFurniture.Exists(f => f.IsWall), "예전 방은 벽 장식을 팖");
            s.Config.cafeV6 = new CafeV6Config { enabled = true, depths = new List<int> { 8, 10, 12 } };
            Assert.IsTrue(s.CafeV6);
            Assert.IsFalse(s.ShopFurniture.Exists(f => f.IsWall || f.IsGarden));
            Assert.IsTrue(s.ShopFurniture.Exists(f => f.id == "plant"));
        }
        // ---------------------------------------------------------------- 2026-11-10 직원 · 별 목표 · 최고 기록

        private static GameSession StaffSession(string menu, params string[] hire)
        {
            var s = Session(menu);
            s.Config.shift.staff = new List<ShiftStaffDef> { new ShiftStaffDef { id = "busser", job = "clean", look = "dog_a" }, new ShiftStaffDef { id = "server", job = "serve", look = "cat_a" },
                                                           new ShiftStaffDef { id = "cook", job = "pour", look = "owl_a" } };
            s.Config.shift.baristaSeconds = 2f;
            s.Config.shift.staffSpeedRatio = 0.6f; s.Config.shift.staffSpeedPerLevel = 0.1f; s.Config.shift.staffSpeedMax = 0.9f; s.Config.shift.staffActionSeconds = 0.2f; s.Config.shift.staffTipRate = 0.5f;
            s.DebugAddCoins(1000);
            foreach (var id in hire) Assert.IsTrue(s.Hire(id), id);
            return s;
        }

        [Test]
        public void 직원은_빠르기_상한에_닿으면_레벨을_더_팔지_않는다()
        {
            var s = StaffSession("coffee", "server");
            Assert.AreEqual(4, s.ShiftStaffMaxLevel, "0.6 + 0.1 × 3 = 0.9");
            Assert.AreEqual(50, s.StaffUpgradeCost("server"));
            s.Config.shift.staffSpeedRatio = 0.9f;   // 처음부터 상한
            Assert.AreEqual(1, s.ShiftStaffMaxLevel);
            Assert.AreEqual(-1, s.StaffUpgradeCost("server"));
            Assert.IsFalse(s.UpgradeStaff("server"));
        }

        [Test]
        public void 산_세트가_보관함에_있으면_또_사라고_하지_않고_놓으라고_한다()
        {
            var s = Session();
            s.Config.shift.hintSet = "set2"; s.Config.shift.hintSeats = 99;
            s.DebugAddCoins(1000);
            Assert.AreEqual("hint.buy_set", s.ShiftHint()?.Key);
            Assert.IsTrue(s.Buy("set2"));
            Assert.AreEqual("hint.place_set", s.ShiftHint()?.Key);
            s.Config.shift.hintSeats = 0;   // 자리가 넉넉하면 일부러 넣어 둔 세트를 놓으라고 하지 않음 (다른 안내를 가렸음)
            Assert.AreNotEqual("hint.place_set", s.ShiftHint()?.Key);
        }

        [Test]
        public void 고용한_직원만_영업에_나오고_사장님보다_느리다()
        {
            var s = StaffSession("coffee", "busser");
            var sh = s.Shift;
            sh.Start();
            Assert.AreEqual(1, sh.Staff.Count);
            Assert.AreEqual("clean", sh.Staff[0].Job);
            Assert.AreEqual(sh.OwnerSpeed * 0.6f, sh.StaffSpeed("busser"), 1e-4);
            Assert.Less(sh.StaffSpeed("server"), sh.OwnerSpeed);
        }

        [Test]
        public void 치우기_직원은_다_먹은_그릇을_알아서_치운다()
        {
            var s = StaffSession("coffee", "busser");
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            sh.TapCell(g.Seat);
            RunUntil(s, () => g.State == ShiftGuestState.Eating);
            sh.TapCell(sh.MachineCell);                      // 사장님은 자리에서 떨어져 있음
            RunUntil(s, () => g.State == ShiftGuestState.Gone);
            Assert.IsTrue(sh.Seats[g.Seat].Dirty || sh.Stats.StaffCleaned > 0);
            RunUntil(s, () => !sh.Seats[g.Seat].Dirty, 20f);
            Assert.AreEqual(1, sh.Stats.StaffCleaned);
        }

        [Test]
        public void 서빙_직원은_픽업대_음식을_날라_주고_콤보는_그대로_팁은_절반이다()
        {
            var s = StaffSession("cookie", "server");
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            RunUntil(s, () => g.State == ShiftGuestState.Eating, 30f);   // 사장님은 아무것도 안 함
            Assert.AreEqual(1, sh.Stats.StaffServed);
            Assert.AreEqual(1, sh.Stats.Served);
            Assert.AreEqual(0, sh.Combo, "직원 서빙은 콤보를 안 올림");
            Assert.AreEqual(sh.Tip(15, PourGrade.Good, PatienceBand.Green, 0) / 2, sh.Stats.Tips, 1);
            Assert.AreEqual(0, sh.Pickup.Count);
            Assert.IsNull(sh.Staff[0].Carry);
        }

        [Test]
        public void 서빙_직원은_음료를_안_나른다()
        {
            var s = StaffSession("coffee", "server");
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            Run(s, 8f);
            Assert.AreEqual(ShiftGuestState.Waiting, g.State);
            Assert.AreEqual(0, sh.Stats.StaffServed);
        }

        [Test]
        public void 사장님이_먼저_건네면_직원은_든_걸_다음_손님에게_준다()
        {
            var s = StaffSession("cookie", "server");
            s.Config.shift.waves[0].every = 100f;
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            RunUntil(s, () => sh.Pickup.Count == 1);
            sh.TapCell(sh.PickupCell);                       // 사장님이 먼저 듦
            RunUntil(s, () => sh.Hands.Count == 1 || sh.Staff[0].Carry != null);
            if (sh.Hands.Count == 1)
            {
                sh.TapCell(g.Seat);
                RunUntil(s, () => g.State == ShiftGuestState.Eating);
                Assert.AreEqual(0, sh.Stats.StaffServed);
            }
            Run(s, 5f);
            Assert.AreEqual(1, sh.Stats.Served, "한 손님을 두 번 받지 않음");
        }

        [Test]
        public void 별은_놓친_손님과_콤보와_완벽_잔_목표_세_개다()
        {
            var s = Session();
            s.Config.shift.starGoals = new ShiftStarGoals { enabled = true, maxMissed = 0, combo = 1, perfects = 2 };
            s.Config.shift.shiftSeconds = 12f;
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            Assert.AreEqual(PourGrade.Perfect, PourTo(s, 0.75f));
            sh.TapCell(g.Seat);
            RunUntil(s, () => g.State == ShiftGuestState.Eating);
            RunUntil(s, () => sh.Phase == ShiftPhase.Result);
            Assert.IsTrue(sh.Stats.StarMissed, "놓친 손님 0");
            Assert.IsTrue(sh.Stats.StarCombo, "콤보 1");
            Assert.IsFalse(sh.Stats.StarPerfect, "완벽 1잔 < 2");
            Assert.AreEqual(2, sh.Stats.Stars);
        }

        [Test]
        public void 최고_기록은_넘을_때만_새_기록이고_저장된다()
        {
            var s = Session();
            s.Config.shift.shiftSeconds = 12f;
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            sh.TapCell(g.Seat);
            RunUntil(s, () => sh.Phase == ShiftPhase.Result);
            Assert.Greater(s.ShiftBestCoins, 0);
            Assert.IsFalse(sh.Stats.NewBest, "첫 판은 기록만");
            int best = s.ShiftBestCoins;
            sh.Dismiss(); sh.Start();
            RunUntil(s, () => sh.Phase == ShiftPhase.Result);   // 아무것도 안 함 → 0코인
            Assert.IsFalse(sh.Stats.NewBest);
            Assert.AreEqual(best, s.ShiftBestCoins);
            var s2 = new GameSession(s.Db, 3);
            s2.Load(s.ToSaveData(0));
            Assert.AreEqual(best, s2.ShiftBestCoins);
        }

        [Test]
        public void 넓힌_카페는_손님이_더_자주_온다()
        {
            var s = Session();
            s.Config.shift.floorArrival = new List<float> { 1f, 0.5f };
            Assert.AreEqual(1f, s.Shift.FloorArrival, 1e-4);
            s.DebugAddCoins(100000);
            Assert.IsTrue(s.Expand());
            Assert.AreEqual(0.5f, s.Shift.FloorArrival, 1e-4);
        }
        [Test]
        public void 바리스타_보조는_음료를_천천히_내려_건네고_늘_좋음이며_콤보를_안_올린다()
        {
            var s = StaffSession("coffee", "server", "cook");   // 바리스타 보조는 서빙 알바 다음 (requires)
            var sh = s.Shift;
            sh.Start();
            Assert.IsTrue(sh.Staff.Exists(x => x.Job == "pour"));
            Assert.AreNotEqual(sh.OwnerCell, sh.Staff.Find(x => x.Job == "pour").Cell, "사장님이 서는 머신 앞 칸은 비워 둠");
            var g = WaitGuest(s);
            Run(s, 1f);
            Assert.AreEqual(ShiftGuestState.Waiting, g.State, "내리는 데 시간이 걸림");
            RunUntil(s, () => g.State == ShiftGuestState.Eating, 30f);   // 사장님은 아무것도 안 함
            Assert.AreEqual(1, sh.Stats.StaffServed);
            Assert.AreEqual(0, sh.Combo);
            Assert.AreEqual(0, sh.Stats.Perfects);
            Assert.AreEqual(sh.Tip(10, PourGrade.Good, PatienceBand.Green, 0) / 2, sh.Stats.Tips, 1);
        }

        [Test]
        public void 사장님이_먼저_음료를_건네면_바리스타_보조는_한_손님을_두_번_받지_않는다()
        {
            var s = StaffSession("coffee", "server", "cook");
            s.Config.shift.baristaSeconds = 6f;
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            sh.TapCell(g.Seat);
            RunUntil(s, () => g.State == ShiftGuestState.Eating);
            Assert.AreEqual(1, sh.Combo, "사장님이 건넴");
            Run(s, 12f);
            Assert.AreEqual(1, sh.Stats.Served);
            Assert.AreEqual(0, sh.Stats.StaffServed);
        }
        [Test]
        public void 영업_모드는_가구_묶음과_축하가_영업_모드_소문_값으로_열린다()
        {
            // 2주 봇: 예전 값(3,300 · 5,600 · 8,000 / 모자 10,000~)이면 영업 모드 2주(소문 약 4,800)에 가구 18종·모자가 안 열렸음
            var s = Session();
            var town = s.Config.town;
            town.enabled = true;
            town.furnitureTiers = new List<FurnitureTierDef> { new FurnitureTierDef { heartsNeeded = 3300, nameKey = "tier.a", items = new List<string> { "plant" } } };
            town.celebrations = new List<CelebrationDef> { new CelebrationDef { heartsNeeded = 10000, hat = "beret", nameKey = "hat.beret" } };
            town.celebrationEvery = 1500; town.celebrationTokens = 15;
            s.Config.shift.coinsOnly = true;
            s.Config.shift.tierHearts = new List<int> { 30 };
            s.Config.shift.celebrationHearts = new List<int> { 10 };
            s.Config.shift.celebrationEvery = 40; s.Config.shift.celebrationCoins = 500;
            Assert.IsTrue(s.TownEnabled && s.ShiftMode);
            Assert.IsTrue(s.LockedByTier("plant"));
            Assert.AreEqual(10, s.NextCelebrationHearts);
            int gifts = 0; s.OnCelebration += (c, n) => { if (c == null) gifts += n; };
            long before = s.Coins;
            s.DebugAddHearts("cat_a", 12);
            Assert.AreEqual("beret", s.OwnerHat, "소문 10에 첫 모자");
            Assert.IsTrue(s.LockedByTier("plant"));
            s.DebugAddHearts("cat_a", 20);                       // 소문 32
            Assert.IsFalse(s.LockedByTier("plant"), "소문 30에 묶음이 열림");
            s.DebugAddHearts("cat_a", 20);                       // 소문 52 ≥ 10 + 40
            Assert.AreEqual(500, gifts, "모자 다음 축하는 코인 선물");
            Assert.AreEqual(before + 500, s.Coins);
            Assert.AreEqual(0, s.Tokens("forest"));
        }
        [Test]
        public void 새_메뉴는_소문이_쌓이면_메뉴판에_오르고_알린다()
        {
            var s = Session();
            s.Db.Menus.Add(new MenuDef { id = "muffin", nameKey = "menu.muffin", price = 16, station = "oven", unlockStage = 99 });
            s.Config.shift.menus.Add(new ShiftMenu { id = "muffin", pour = false, kitchenSeconds = 2f, unlockHearts = 30 });
            var sh = s.Shift;
            CollectionAssert.AreEqual(new[] { "coffee" }, sh.MenuBoard());
            Assert.IsFalse(s.IsMenuAvailable(s.Db.Menus.Find(m => m.id == "muffin")), "예전 모드 주문표에는 안 나옴");
            var opened = new List<string>(); s.OnShiftMenuUnlocked += m => opened.Add(m.id);
            s.DebugAddHearts("cat_a", 29);
            CollectionAssert.AreEqual(new[] { "coffee" }, sh.MenuBoard());
            s.DebugAddHearts("cat_a", 1);
            CollectionAssert.AreEqual(new[] { "coffee", "muffin" }, sh.MenuBoard());
            CollectionAssert.AreEqual(new[] { "muffin" }, opened);
            s.DebugAddHearts("cat_a", 5);
            Assert.AreEqual(1, opened.Count, "한 번만 알림");
            Assert.AreEqual(30, s.ReputationGoal.from, "소문 막대의 목표에도 들어감");
            // 불러온 직후엔 알림 없이 열려 있음
            var s2 = new GameSession(s.Db, 3); int n = 0; s2.OnShiftMenuUnlocked += m => n++;
            s2.Load(s.ToSaveData(0));
            CollectionAssert.Contains(s2.Shift.MenuBoard(), "muffin");
            Assert.AreEqual(0, n);
        }

        [Test]
        public void 영업_메뉴_값은_음료는_머신_음식은_오븐_레벨을_따른다()
        {
            var s = Session();
            s.Db.Menus.Add(new MenuDef { id = "tea", nameKey = "menu.tea", price = 12, station = "teapot" });   // 영업에 없는 기구
            s.Config.shift.menus.Add(new ShiftMenu { id = "tea", pour = true });
            s.Config.shift.machineStation = "coffee_machine";
            s.Config.stationUpgrade.costs = new List<int> { 10 }; s.Config.stationUpgrade.priceBonusPerLevel = 0.5f;
            s.DebugAddCoins(100);
            var tea = s.Db.Menus.Find(m => m.id == "tea");
            Assert.AreEqual(1f, s.ShiftPriceMultiplier(tea), 1e-4);
            Assert.IsTrue(s.UpgradeStation("coffee_machine"));
            Assert.AreEqual(1.5f, s.ShiftPriceMultiplier(tea), 1e-4, "홍차(주전자)도 머신 레벨로 값이 오름");
        }
        [Test]
        public void 급한_손님_음료를_이미_들고_있으면_다음_잔은_다른_음료_손님_것이다()
        {
            // 음료가 여러 종일 때: 커피를 든 채 다시 내리면 또 커피가 나와 홍차 손님 것을 못 내렸음 (2026-11-11)
            var s = Session(every: 0.6f, group: 2);
            s.Db.Menus.Add(new MenuDef { id = "tea", nameKey = "menu.tea", price = 12, station = "teapot" });
            s.Config.shift.menus.Add(new ShiftMenu { id = "tea", pour = true });
            var sh = s.Shift;
            sh.Start();
            RunUntil(s, () => sh.Guests.Count(g => g.State == ShiftGuestState.Waiting) >= 2, 30f);
            var w = sh.Guests.Where(g => g.State == ShiftGuestState.Waiting).OrderBy(g => g.PatienceLeft).ToList();
            ShiftGuest a = w[0], b = w[1];
            a.Menu = "coffee"; b.Menu = "tea"; a.Waited += 1f;   // 주문을 정해 둠 (무작위라), a가 더 급함
            Assert.AreSame(a, sh.PourTarget, "가장 급한 손님부터");
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            Assert.AreEqual(a.Menu, sh.PourMenu);
            PourTo(s, 0.75f);
            Assert.AreEqual(a.Menu, sh.Hands[0].Menu);
            Assert.AreSame(b, sh.PourTarget, "첫 손님 것은 손에 있으니 다음 잔은 둘째 손님 것");
            Assert.AreEqual(b.Menu, sh.PourMenu);
            PourTo(s, 0.75f);
            Assert.AreEqual(b.Menu, sh.Hands[1].Menu);
            Assert.IsNull(sh.PourTarget);
        }
        [Test]
        public void 임자_없는_커피를_들고_있어도_홍차_손님_것은_내릴_수_있다()
        {
            // 코드 검토(2026-11-11): 내려야 할 음료 수를 종류를 안 가리고 세어, 임자 없는 커피 한 잔을 들고 있으면 홍차 주문이 있어도 버튼이 안 눌렸음
            var s = Session(every: 100f);
            s.Db.Menus.Add(new MenuDef { id = "tea", nameKey = "menu.tea", price = 12, station = "teapot" });
            s.Config.shift.menus.Add(new ShiftMenu { id = "tea", pour = true });
            var sh = s.Shift;
            sh.Start();
            var g = WaitGuest(s);
            g.Menu = "coffee";
            sh.TapCell(sh.MachineCell);
            RunUntil(s, () => sh.AtMachine);
            PourTo(s, 0.75f);
            g.Menu = "tea";                         // 손에는 커피, 기다리는 손님은 홍차 (커피 손님이 가 버린 상황)
            Assert.AreEqual(1, sh.PourDemand);
            Assert.IsTrue(sh.CanPour);
            Assert.AreSame(g, sh.PourTarget);
            Assert.AreEqual("tea", sh.PourMenu);
        }

        [Test]
        public void 저장된_테이블_세트가_통째로_안_들어가면_보관함으로_간다()
        {
            // 코드 검토(2026-11-11): 세트 의자 칸이 '사장님이 서는 칸'이면 테이블 한 칸만 놓이고 의자가 말없이 사라졌음
            var s = Session();
            var save = s.ToSaveData(0);
            save.tableIds.Add(new PlacedData { id = "set2", x = 2, y = 3 });   // 의자 (-1,0) = (1,3) · (0,-1) = (2,2) → (2,2)는 이미 테이블
            save.tableIds.Add(new PlacedData { id = "set2", x = 5, y = 1 });   // 의자 (4,1) = 픽업대 앞 서는 칸
            var s2 = new GameSession(s.Db, 3);
            s2.Load(save);
            Assert.IsFalse(s2.Layout.IsTable(new Cell(5, 1)), "반쪽만 놓이지 않음");
            Assert.GreaterOrEqual(s2.Inventory.Count(id => id == "set2"), 1, "보관함으로");
        }
        [Test]
        public void 영업_사이_안내는_살_수_있는_것만_권하는_순서로_말한다()
        {
            var s = Session();
            var c = s.Config.shift;
            c.hintSet = "set2"; c.hintSeats = 4;
            c.staff = new List<ShiftStaffDef> { new ShiftStaffDef { id = "busser", job = "clean" }, new ShiftStaffDef { id = "server", job = "serve" }, new ShiftStaffDef { id = "cook", job = "pour", nameKey = "staff.barista" } };
            c.plots = 0;
            s.Load(null);                                   // 밭 0칸으로 다시
            s.StaffDefOf("busser").nameKey = "staff.busser"; s.StaffDefOf("server").nameKey = "staff.server";   // 테스트 데이터엔 이름이 비어 있음
            Assert.IsNull(s.ShiftHint(), "코인 30: 살 게 없으면 재촉하지 않음");
            s.DebugAddCoins(60);                            // 90 ≥ 그릇 알바 50
            Assert.AreEqual("hint.hire", s.ShiftHint().Key);
            Assert.AreEqual("staff.busser", s.ShiftHint().ArgKey, "싼 직원부터");
            s.DebugAddCoins(100);                           // 190 ≥ 세트 150 → 자리가 먼저
            Assert.AreEqual("hint.buy_set", s.ShiftHint().Key);
            c.hintSeats = 2;                                // 자리는 이미 충분
            Assert.IsTrue(s.Hire("busser")); Assert.IsTrue(s.Hire("server"));
            var save = s.ShiftHint();   // 바리스타 보조는 넓히기 전엔 안 권함 · 넓힐 코인도 없음 → 모으는 중 (2026-11-17)
            Assert.AreEqual("hint.save_expand", save?.Key);
            Assert.AreEqual(s.NextExpandCost - s.Coins, save.Num, "넓히기까지 남은 코인");
            s.DebugAddCoins(100000);
            Assert.AreEqual("hint.expand", s.ShiftHint().Key, "직원 둘 뒤에 넓히기");
            Assert.IsTrue(s.Expand());
            Assert.AreEqual("hint.buy_set", s.ShiftHint().Key, "넓히면 권하는 자리도 늘어남 (2026-11-17)");
            s.Config.shift.hintSeatsPerFloor = 0;
            Assert.AreEqual("hint.hire", s.ShiftHint().Key);
            Assert.AreEqual("staff.barista", s.ShiftHint().ArgKey, "넓힌 뒤 바리스타 보조 (영업 모드 이름)");
            s.Shift.Start();
            Assert.IsNull(s.ShiftHint(), "영업 중엔 안 나옴");
        }

        [Test]
        public void 소문_막대는_다음에_열리는_것의_이름을_안다()
        {
            var s = Session();
            s.Db.Menus.Add(new MenuDef { id = "muffin", nameKey = "menu.muffin", price = 16, station = "oven", unlockStage = 99 });
            s.Config.shift.menus.Add(new ShiftMenu { id = "muffin", pour = false, unlockHearts = 30 });
            s.Config.guestStages.heartsNeeded = new List<int> { 0, 50, 90 };
            var r = s.NextReputationReward();
            Assert.AreEqual(30, r.hearts); Assert.AreEqual("menu.muffin", r.nameKey);
            Assert.AreEqual(r.hearts, s.ReputationGoal.next, "막대의 다음 목표와 같은 값");
            s.DebugAddHearts("cat_a", 35);
            r = s.NextReputationReward();
            Assert.AreEqual(50, r.hearts); Assert.AreEqual("rep.guests", r.nameKey);
        }
        [Test]
        public void 처음_겪는_일은_한_번만_설명하고_저장된다()
        {
            var s = Session(every: 100f);
            var sh = s.Shift;
            Assert.IsNull(sh.PendingTip(), "영업 전엔 없음");
            sh.Start();
            var g = WaitGuest(s);
            Assert.IsNull(sh.PendingTip(), "아직 아무 일도 없음");
            g.Waited = g.Patience * 0.8f;                      // 빨강
            Assert.AreEqual("red", sh.PendingTip());
            Assert.IsTrue(s.MarkTip("red"));
            Assert.IsNull(sh.PendingTip(), "본 건 다시 안 나옴");
            Assert.IsFalse(s.MarkTip("red"));
            Run(s, 10f);                                        // 손님이 그냥 감
            Assert.AreEqual("left", sh.PendingTip());
            s.MarkTip("left");
            var s2 = new GameSession(s.Db, 3);
            s2.Load(s.ToSaveData(0));
            Assert.IsTrue(s2.TipSeen("red") && s2.TipSeen("left"), "다시 켜도 또 안 뜸");
            Assert.IsFalse(s2.TipSeen("combo"));
        }
    }
}

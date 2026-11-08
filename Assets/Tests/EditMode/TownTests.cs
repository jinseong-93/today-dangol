using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>v4 마을 (game-design-v4.md 3·5장): 손님 바람 · 주방이 만들어 둠 · 건네기.</summary>
    public class TownTests
    {
        private static GameSession Town(float ingredientChance = 0f, int spots = 3, float stay = 150f, bool beds = false)
        {
            var furniture = TestData.Furniture();
            furniture.Add(new FurnitureDef { id = "frame2", nameKey = "furn.frame2", kind = FurnitureKind.Wall, price = 20, atmosphere = 1 });
            furniture.Add(new FurnitureDef { id = "strawberry_patch", kind = FurnitureKind.Garden, crop = "strawberry", growSeconds = 10f });
            var db = new GameDatabase(TestData.Config(), TestData.Menus(), TestData.Stations(), furniture, TestData.Guests(), new TextTable(null));
            var t = db.Config.town;
            if (beds) t.beds.Add(new TownBedDef { crop = "strawberry_patch", area = "field", seedCoins = 15 });
            t.workshop = new WorkshopConfig { secondsPerCoin = 0.25f, minSeconds = 20f, maxSeconds = 600f, ingredientPerCoins = 200, maxIngredients = 5, defaultIngredient = "flour" };
            t.workshop.themeIngredients.Add(new ThemeIngredient { theme = "forest", ingredient = "strawberry" });
            db.Config.garden.ingredients.Add(new IngredientDef { id = "flour", nameKey = "ing.flour" });
            t.enabled = true; t.spots = spots; t.arriveSeconds = 2f; t.staySeconds = stay;
            t.ingredientWishChance = ingredientChance; t.kitchenCap = 3; t.kitchenSecondsFactor = 2.5f; t.ingredientWishCoins = 18;
            db.Config.garden.ingredients.Add(new IngredientDef { id = "strawberry", nameKey = "ing.strawberry" });
            return new GameSession(db, 1234);
        }

        private static void Run(GameSession s, float seconds)
        {
            for (float x = 0; x < seconds; x += 0.1f) s.Tick(0.1f);
        }

        [Test]
        public void 주방은_메뉴를_시간마다_하나씩_만들고_꽉_차면_멈춘다()
        {
            var s = Town();
            var coffee = s.Db.Menus.First(m => m.id == "coffee");
            Assert.AreEqual(10f, s.KitchenSeconds(coffee), 0.01f, "커피 4초 × 2.5");
            Run(s, 9.5f);
            Assert.AreEqual(0, s.KitchenStock("coffee"));
            Run(s, 1f);
            Assert.AreEqual(1, s.KitchenStock("coffee"));
            Run(s, 60f);
            Assert.AreEqual(3, s.KitchenStock("coffee"), "kitchenCap에서 멈춤");
            Assert.AreEqual(0, s.KitchenStock("latte"), "토핑대가 없으면 레시피 메뉴는 안 만듦");
        }

        [Test]
        public void 레시피_재료가_있는_메뉴는_만들기_시작할_때_재료를_쓰고_없으면_기다린다()
        {
            var s = Town();
            var coffee = s.Db.Menus.First(m => m.id == "coffee");
            coffee.ingredient = "strawberry";
            Run(s, 11f);
            Assert.AreEqual(0, s.KitchenStock("coffee"), "재료가 없으면 시작 못 함");
            Assert.IsTrue(s.KitchenWaitingIngredient(coffee));
            s.DebugAddIngredient("strawberry", 2);
            Run(s, 10.5f);
            Assert.AreEqual(1, s.KitchenStock("coffee"));
            Assert.AreEqual(0, s.Ingredient("strawberry"), "두 번째 하나를 시작하며 재료를 이미 씀");
            Run(s, 10.5f);
            Assert.AreEqual(2, s.KitchenStock("coffee"));
            Run(s, 30f);
            Assert.AreEqual(2, s.KitchenStock("coffee"), "재료가 떨어지면 거기서 멈춤");
            Assert.IsTrue(s.KitchenWaitingIngredient(coffee));
        }

        [Test]
        public void 운영_모드는_손님이_카페로_오고_마을은_밭만_돈다()
        {
            var s = Town(beds: true);
            s.Config.town.guestsInTown = false;
            Assert.IsTrue(s.TownEnabled);
            Assert.IsFalse(s.TownGuests);
            Assert.IsTrue(s.PlantTownBed(0));
            Run(s, 12f);
            Assert.AreEqual(0, s.TownVisitors.Count, "마을 손님은 오지 않음");
            Assert.Greater(s.Visits.Count, 0, "손님은 카페로 옴 (v3 운영)");
            Assert.IsTrue(s.TownBedRipe(0), "마을 밭은 그대로 자람");
            Assert.AreEqual(0, s.KitchenStock("coffee"), "마을 주방은 쉼");
        }

        [Test]
        public void 운영_모드_가게는_장식만_배수로_비싸고_의자_테이블은_그대로다()
        {
            var s = Town();
            s.Config.shop.decorMultiplier = 70f;
            var frame = s.Db.GetFurniture("frame2");
            var chair = s.Db.Furniture.First(f => f.IsSeat && !f.IsPremium);
            var table = s.Db.Furniture.First(f => f.IsTable);
            Assert.AreEqual(frame.price, s.PriceOf(frame), "마을 모드는 공방 값이라 가게 값은 그대로");
            s.Config.town.guestsInTown = false;
            Assert.AreEqual(frame.price * 70, s.PriceOf(frame));
            Assert.AreEqual(chair.price, s.PriceOf(chair), "좌석은 손님·소문 템포라 그대로");
            Assert.AreEqual(table.price, s.PriceOf(table));
            s.DebugAddCoins(frame.price * 70 - 1 - s.Coins);
            Assert.IsFalse(s.Buy("frame2"), "배수 값보다 1 모자람");
            s.DebugAddCoins(1);
            Assert.IsTrue(s.Buy("frame2"));
            Assert.AreEqual(0, s.Coins);
        }

        [Test]
        public void 보관함의_가구는_가게_값의_절반에_팔고_되돌리기는_비운다()
        {
            var s = Town();
            s.Config.town.guestsInTown = false;
            s.Config.shop.decorMultiplier = 10f;
            s.DebugAddCoins(1000 - s.Coins);
            Assert.IsTrue(s.Buy("frame2"));                     // 20 × 10 = 200
            Assert.AreEqual(800, s.Coins);
            Assert.AreEqual(100, s.SellPrice(s.Db.GetFurniture("frame2")));
            Assert.IsFalse(s.SellFromInventory("table"), "보관함에 없는 건 못 팖");
            Assert.IsTrue(s.SellFromInventory("frame2"));
            Assert.AreEqual(900, s.Coins);
            Assert.IsFalse(s.Inventory.Contains("frame2"));
            Assert.AreEqual(0, s.UndoCount, "판 걸 되돌려 다시 놓을 수 없게");
            Assert.AreEqual(1, s.Metrics.itemsSold);
        }

        [Test]
        public void 장터는_열린_단계에서_재료를_고정_값으로_사고판다()
        {
            var s = Town();
            var mk = s.Config.town.market;
            mk.items.Add(new MarketItem { ingredient = "flour", buy = 22, sell = 6 });
            mk.stage = 1;
            Assert.IsFalse(s.MarketOpen, "마을 단계가 모자라면 닫힘");
            mk.stage = 0;
            Assert.IsTrue(s.MarketOpen);
            long c0 = s.Coins;
            Assert.IsTrue(s.MarketBuy("flour"));
            Assert.AreEqual(c0 - 22, s.Coins);
            Assert.AreEqual(1, s.Ingredient("flour"));
            Assert.IsTrue(s.MarketSell("flour"));
            Assert.AreEqual(c0 - 16, s.Coins);
            Assert.AreEqual(0, s.Ingredient("flour"));
            Assert.IsFalse(s.MarketSell("flour"), "없는 재료는 못 팖");
            Assert.IsFalse(s.MarketBuy("strawberry"), "장터에 없는 재료는 못 삼");
        }

        [Test]
        public void 단골_축하는_소문마다_모자를_주고_목록_뒤로는_재화_선물이_끝없이_이어진다()
        {
            var s = Town();
            var t = s.Config.town;
            t.celebrations.Add(new CelebrationDef { heartsNeeded = 100, hat = "beret", nameKey = "hat.beret" });
            t.celebrations.Add(new CelebrationDef { heartsNeeded = 200, hat = "cap", nameKey = "hat.cap" });
            t.celebrationEvery = 50; t.celebrationTokens = 5;
            var g = s.Db.Guests[0].id;
            var got = new List<string>();
            s.OnCelebration += (c, n) => got.Add(c != null ? c.hat : "gift" + n);
            Assert.AreEqual(100, s.ReputationGoal.next);
            s.DebugAddHearts(g, 100);
            Assert.AreEqual("beret", s.OwnerHat, "새 모자는 바로 씀");
            Assert.AreEqual(200, s.ReputationGoal.next);
            s.DebugAddHearts(g, 160);                          // 260: 모자 2 + 선물 1 (250)
            CollectionAssert.AreEqual(new[] { "beret", "cap", "gift5" }, got);
            Assert.AreEqual(5, s.Tokens("forest"));
            Assert.AreEqual(300, s.ReputationGoal.next, "목록이 끝나도 다음 목표가 있음");
            Assert.AreEqual("cap", s.OwnerHat);
            Assert.AreEqual("", s.CycleOwnerHat(), "마지막 모자 다음은 없음");
            Assert.AreEqual("beret", s.CycleOwnerHat(), "없음 다음은 처음 모자");

            var save = s.ToSaveData(0);
            var s2 = Town(); s2.Config.town.celebrations.AddRange(t.celebrations); s2.Config.town.celebrationEvery = 50; s2.Config.town.celebrationTokens = 5;
            var got2 = new List<string>(); s2.OnCelebration += (c, n) => got2.Add("x");
            s2.Load(save);
            Assert.AreEqual(0, got2.Count, "불러올 때는 다시 주지 않음");
            Assert.AreEqual(s.OwnerHat, s2.OwnerHat);
        }

        [Test]
        public void 손님은_얻을_길이_없는_재료_메뉴는_바라지_않는다()
        {
            var s = Town();
            foreach (var m in s.Db.Menus) m.ingredient = "flour";      // 밭이 없어 밀가루를 기를 수 없음
            Run(s, 6f);
            Assert.AreEqual(0, s.TownVisitors.Count, "바랄 수 있는 메뉴가 없으면 손님이 오지 않음");
            s.DebugAddIngredient("flour", 1);
            Run(s, 2.5f);
            Assert.AreEqual(1, s.TownVisitors.Count, "재료가 생기면 바랄 수 있음");
        }

        [Test]
        public void 손님이_빈_자리에_와서_메뉴를_바라고_건네면_코인과_하트를_받고_떠난다()
        {
            var s = Town();
            Run(s, 2.1f);
            Assert.AreEqual(1, s.TownVisitors.Count);
            var v = s.TownVisitors[0];
            Assert.IsNotNull(v.WishMenu);
            Assert.IsFalse(s.CanDeliver(v), "주방이 비었으면 못 건넴");
            Assert.IsFalse(s.Deliver(v));
            s.DebugFillKitchen();
            long before = s.Coins; int stock = s.KitchenStock(v.WishMenu.id);
            Assert.IsTrue(s.Deliver(v));
            Assert.Greater(s.Coins, before);
            Assert.Greater(s.Hearts(v.Guest.id), 0);
            Assert.AreEqual(stock - 1, s.KitchenStock(v.WishMenu.id));
            Assert.IsFalse(s.TownVisitors.Contains(v));
            Assert.AreEqual(1, s.TownPayments.Count, "화면에 코인·하트를 띄울 결제 기록");
        }

        [Test]
        public void 재료_바람은_창고_재료로_들어준다()
        {
            var s = Town(ingredientChance: 1f);
            s.DebugAddIngredient("strawberry", 2);
            Run(s, 2.1f);
            var v = s.TownVisitors[0];
            Assert.AreEqual("strawberry", v.WishIngredient);
            Assert.IsNull(v.WishMenu);
            Assert.IsTrue(s.CanDeliver(v));
            long before = s.Coins;
            Assert.IsTrue(s.Deliver(v));
            Assert.AreEqual(before + 18, s.Coins);
            Assert.AreEqual(1, s.Ingredient("strawberry"));
        }

        [Test]
        public void 창고에_없는_재료는_바라지_않고_메뉴를_바란다()
        {
            var s = Town(ingredientChance: 1f);
            Run(s, 2.1f);
            var v = s.TownVisitors[0];
            Assert.IsNull(v.WishIngredient, "얻을 곳이 없는 재료를 바라면 못 받고 돌아감");
            Assert.IsNotNull(v.WishMenu);
        }

        [Test]
        public void 마을_밭은_심으면_자라고_수확하면_재료가_들어온다()
        {
            var s = Town(beds: true);
            Assert.AreEqual(1, s.TownBedCount);
            Assert.AreEqual(-1f, s.TownBedProgress01(0), "처음엔 빈 흙");
            s.DebugAddCoins(100 - s.Coins);
            Assert.IsTrue(s.PlantTownBed(0));
            Assert.AreEqual(85, s.Coins, "씨앗 15코인");
            Assert.IsFalse(s.PlantTownBed(0), "자라는 동안은 또 못 심음");
            Run(s, 5f);
            Assert.AreEqual(0.5f, s.TownBedProgress01(0), 0.05f);
            Assert.AreEqual(0, s.HarvestTownBed(0), "덜 자라면 못 거둠");
            Run(s, 5.1f);
            Assert.IsTrue(s.TownBedRipe(0));
            int before = s.Ingredient("strawberry");
            Assert.AreEqual(s.Config.garden.harvestBase, s.HarvestTownBed(0));
            Assert.AreEqual(before + s.Config.garden.harvestBase, s.Ingredient("strawberry"));
            Assert.AreEqual(-1f, s.TownBedProgress01(0), "거두면 다시 빈 흙");
        }

        [Test]
        public void 마을_밭은_꺼_둔_동안에도_자라고_저장된다()
        {
            var s = Town(beds: true);
            s.DebugAddCoins(100); Assert.IsTrue(s.PlantTownBed(0));
            var data = s.ToSaveData(0);
            var t = Town(beds: true);
            t.Load(data);
            Assert.IsFalse(t.TownBedRipe(0));
            t.CalculateOffline(60);
            Assert.IsTrue(t.TownBedRipe(0), "오프라인 60초 > 자람 10초");
        }

        [Test]
        public void 마을_밭에서_기를_수_있는_재료는_창고가_비어도_바란다()
        {
            var s = Town(ingredientChance: 1f, beds: true);
            Run(s, 2.1f);
            Assert.AreEqual("strawberry", s.TownVisitors[0].WishIngredient, "무엇을 길러야 할지 알려 주는 바람");
        }

        [Test]
        public void 공방은_코인과_재료로_가구를_만들고_다_되면_창고로_받는다()
        {
            var s = Town();
            var plant = s.Db.GetFurniture("plant");          // 숲 테마, 100코인
            var c = s.CostOf(plant);
            Assert.AreEqual(100, c.Coins);
            Assert.AreEqual("strawberry", c.Ingredient, "숲 테마 = 딸기");
            Assert.AreEqual(1, c.IngredientCount);
            Assert.AreEqual(25f, c.Seconds, 0.01f, "100 × 0.25초");
            s.DebugAddCoins(500 - s.Coins);
            Assert.IsFalse(s.CanCraft(plant), "재료가 없으면 못 만듦");
            s.DebugAddIngredient("strawberry", 1);
            Assert.IsTrue(s.StartCraft("plant"));
            Assert.AreEqual(400, s.Coins);
            Assert.AreEqual(0, s.Ingredient("strawberry"));
            Assert.IsFalse(s.StartCraft("chair"), "한 번에 하나");
            Assert.IsNull(s.CollectCraft(), "다 되기 전엔 못 받음");
            int inv = s.Inventory.Count;
            Run(s, 25.1f);
            Assert.IsTrue(s.CraftReady);
            Assert.AreEqual("plant", s.CollectCraft());
            Assert.AreEqual(inv + 1, s.Inventory.Count, "창고로");
            Assert.IsNull(s.CraftingId);
        }

        [Test]
        public void 공방_시간과_재료는_가격에_따라_늘고_상한이_있다()
        {
            var s = Town();
            var cheap = s.CostOf(s.Db.GetFurniture("chair"));   // 40코인, 테마 없음
            Assert.AreEqual(20f, cheap.Seconds, "최소 20초");
            Assert.AreEqual("flour", cheap.Ingredient);
            var big = s.CostOf(new FurnitureDef { id = "x", price = 5000, theme = "forest" });
            Assert.AreEqual(600f, big.Seconds, "최대 10분");
            Assert.AreEqual(5, big.IngredientCount, "최대 5개");
            var hearth = s.CostOf(s.Db.GetFurniture("hearth"));
            Assert.AreEqual(3, hearth.Tokens, "상위 가구는 재화도 그대로");
        }

        [Test]
        public void 공방은_저장되고_꺼_둔_동안에도_진행된다()
        {
            var s = Town();
            s.DebugAddCoins(500); s.DebugAddIngredient("strawberry", 1);
            Assert.IsTrue(s.StartCraft("plant"));
            var data = s.ToSaveData(0);
            var t = Town();
            t.Load(data);
            Assert.AreEqual("plant", t.CraftingId);
            Assert.IsFalse(t.CraftReady);
            t.CalculateOffline(60);
            Assert.IsTrue(t.CraftReady);
        }

        /// <summary>마을 손님에게 계속 건네서 그 손님이 한 번은 건네받게 (visits>0).</summary>
        private static void ServeUntil(GameSession s, string guestId)
        {
            for (int i = 0; i < 3000 && s.Hearts(guestId) == 0; i++)
            {
                s.DebugFillKitchen();
                s.Tick(0.1f);
                foreach (var v in new List<TownVisitor>(s.TownVisitors)) s.Deliver(v);
            }
            Assert.Greater(s.Hearts(guestId), 0, guestId + "가 한 번은 와야 함");
        }

        /// <summary>숲·식물 소품(plant)을 카페 빈 칸에 놓음 → 고양이(숲, 좋아하는 것 plant)만 맞음.</summary>
        private static Cell PlacePlant(GameSession s)
        {
            s.DebugAddCoins(1000);
            Assert.IsTrue(s.Buy("plant"));
            var empty = FindEmpty(s);
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.Count - 1, empty));
            return empty;
        }

        [Test]
        public void 좋아하는_가구가_카페에_있으면_건네받은_손님이_와서_쉬고_하트를_받는다()
        {
            var s = Town();
            var cell = PlacePlant(s);
            Assert.IsFalse(s.DebugSpawnStayer(), "아직 건네받은 손님이 없음");
            ServeUntil(s, "cat_a");
            Assert.IsTrue(s.DebugSpawnStayer());
            var st = s.Stayers[0];
            Assert.AreEqual("cat_a", st.Guest.id);
            Assert.AreEqual(cell, st.Furniture);
            Assert.IsTrue(st.Favorite, "좋아하는 소품(plant)이라서 옴");
            int hearts = s.Hearts("cat_a");
            for (float t = 0; t < s.Config.town.stay.heartSeconds + 0.2f; t += 0.1f) s.Tick(0.1f);
            Assert.GreaterOrEqual(s.Hearts("cat_a"), hearts + 1, "쉬는 동안 하트 +1");
            Assert.AreEqual(1, st.HeartsGiven);
            Assert.IsFalse(s.TownVisitors.Any(v => v.Guest.id == "cat_a"), "쉬는 동안은 마을에 같이 안 나옴");
        }

        [Test]
        public void 쉬는_손님을_누르면_머무는_동안_한_번_하트를_받는다()
        {
            var s = Town();
            PlacePlant(s);
            ServeUntil(s, "cat_a");
            Assert.IsTrue(s.DebugSpawnStayer());
            var st = s.Stayers[0];
            int h = s.Hearts("cat_a");
            Assert.IsTrue(s.PetStayer(st));
            Assert.AreEqual(h + 1, s.Hearts("cat_a"));
            Assert.AreEqual(1, st.HeartsGiven, "화면이 하트를 띄울 수 있게");
            Assert.IsFalse(s.PetStayer(st), "두 번째는 하트 없음");
            Assert.AreEqual(h + 1, s.Hearts("cat_a"));
        }

        [Test]
        public void 좋아하는_가구가_없으면_아무도_쉬러_오지_않는다()
        {
            var s = Town();
            ServeUntil(s, "cat_a");
            Assert.IsFalse(s.DebugSpawnStayer());
        }

        [Test]
        public void 가구를_치우면_쉬던_손님은_간다()
        {
            var s = Town();
            var cell = PlacePlant(s);
            ServeUntil(s, "cat_a");
            Assert.IsTrue(s.DebugSpawnStayer());
            Assert.IsTrue(s.Recall(cell));
            s.Tick(0.1f);
            Assert.AreEqual(0, s.Stayers.Count);
        }

        private static Cell FindEmpty(GameSession s)
        {
            for (int y = 0; y < s.Layout.Height; y++)
                for (int x = 0; x < s.Layout.Width; x++)
                {
                    var c = new Cell(x, y);
                    if (s.Layout.IsEmpty(c)) return c;
                }
            throw new System.Exception("빈 칸 없음");
        }

        [Test]
        public void 오래_못_받은_손님은_벌점_없이_그냥_돌아간다()
        {
            var s = Town(stay: 5f);
            Run(s, 2.1f);
            Assert.AreEqual(1, s.TownVisitors.Count);
            long before = s.Coins;
            var first = s.TownVisitors[0];
            Run(s, 5.1f);
            Assert.IsFalse(s.TownVisitors.Contains(first), "5초 지나 돌아감");
            Assert.GreaterOrEqual(s.Metrics.guestsLeftUnserved, 1);
            Assert.AreEqual(before, s.Coins, "코인을 잃지 않음");
        }

        [Test]
        public void 자리_수를_넘지_않고_같은_손님이_둘이_되지_않는다()
        {
            var s = Town(spots: 2);
            Run(s, 30f);
            Assert.LessOrEqual(s.TownVisitors.Count, 2);
            Assert.AreEqual(s.TownVisitors.Count, s.TownVisitors.Select(v => v.Guest.id).Distinct().Count());
            Assert.AreEqual(s.TownVisitors.Count, s.TownVisitors.Select(v => v.Spot).Distinct().Count(), "자리도 겹치지 않음");
        }

        [Test]
        public void 꺼져_있으면_마을은_아무것도_안_한다()
        {
            var db = TestData.Db();
            var s = new GameSession(db, 1234);
            Run(s, 30f);
            Assert.AreEqual(0, s.TownVisitors.Count);
            Assert.AreEqual(0, s.KitchenStock("coffee"));
        }

        [Test]
        public void 주방_재고는_저장되고_마을_손님은_새로_온다()
        {
            var s = Town();
            Run(s, 2.1f);
            s.DebugFillKitchen();
            var data = s.ToSaveData(0);
            var t = Town();
            t.Load(data);
            Assert.AreEqual(3, t.KitchenStock("coffee"));
            Assert.AreEqual(0, t.TownVisitors.Count, "손님은 저장하지 않음 (다시 찾아옴)");
        }
        // ---- 마을 넓히기 (2026-11-07)

        private static GameSession StagedTown()
        {
            var s = Town(spots: 6, beds: true);
            var t = s.Config.town;
            t.beds[0].stage = 1;                                           // 딸기 칸 = 과수원처럼 1단계에 열림
            t.stages.Add(new TownStageDef { heartsNeeded = 0, spots = 2, nameKey = "town.stage0" });
            t.stages.Add(new TownStageDef { heartsNeeded = 30, spots = 4, nameKey = "town.stage1" });
            s.Config.guestStages.heartsNeeded = new List<int> { 0, 50 };
            return s;
        }

        [Test]
        public void 마을은_소문이_차면_넓어져_손님_자리와_칸이_열리고_한_번만_알린다()
        {
            var s = StagedTown();
            var ups = new List<(int stage, int beds)>();
            s.OnTownStageUp += (st, b) => ups.Add((st, b));
            Assert.AreEqual(0, s.TownStage);
            Assert.AreEqual(2, s.TownSpots);
            Run(s, 30f);
            Assert.AreEqual(2, s.TownVisitors.Count, "0단계는 자리 2개만");
            s.DebugAddCoins(100);
            Assert.IsFalse(s.TownBedOpen(0));
            Assert.IsFalse(s.PlantTownBed(0), "안 열린 칸은 못 심음");
            Assert.IsFalse(s.CanGrowInTown("strawberry"), "안 열린 칸 재료는 바람에 안 나옴");
            Assert.AreEqual((0, 30), s.ReputationGoal, "소문 막대 다음 목표 = 가까운 마을 단계");

            Assert.IsTrue(s.DebugNextTownStage());
            Assert.AreEqual(1, s.TownStage);
            Assert.AreEqual(4, s.TownSpots);
            Assert.AreEqual(1, ups.Count); Assert.AreEqual((1, 1), ups[0], "1단계 + 새 칸 1개");
            Assert.IsTrue(s.PlantTownBed(0));
            Assert.IsTrue(s.CanGrowInTown("strawberry"));
            Assert.AreEqual((30, 50), s.ReputationGoal, "다음은 손님 무리");
            Run(s, 30f);
            Assert.AreEqual(3, s.TownVisitors.Count, "자리가 4개로 늘어 2명보다 많이 옴 (시험 손님이 3명뿐이라 3)");
            s.DebugAddHearts(s.Db.Guests[0].id, 5);
            Assert.AreEqual(1, ups.Count, "같은 단계는 다시 알리지 않음");
            Assert.IsFalse(s.DebugNextTownStage(), "마지막 단계");
        }

        [Test]
        public void 불러온_마을_단계는_알리지_않고_그대로다()
        {
            var s = StagedTown();
            s.DebugNextTownStage();
            var data = s.ToSaveData(0);
            var t = StagedTown();
            int ups = 0; t.OnTownStageUp += (a, b) => ups++;
            t.Load(data);
            Assert.AreEqual(1, t.TownStage);
            t.DebugAddHearts(t.Db.Guests[0].id, 1);
            Assert.AreEqual(0, ups);
        }
        [Test]
        public void 공방_배수는_코인과_상위_재화에만_곱하고_재료_시간은_원래_가격_기준이다()
        {
            var s = Town();
            var w = s.Config.town.workshop;
            w.coinMultiplier = 7f; w.tokenMultiplier = 5f; w.ingredientPerCoins = 35; w.maxIngredients = 8; w.secondsPerCoin = 4f; w.maxSeconds = 3600f;
            var c = s.CostOf(new FurnitureDef { id = "x", price = 140, tokenCost = 20, theme = "forest" });
            Assert.AreEqual(980, c.Coins, "140 × 7");
            Assert.AreEqual(100, c.Tokens, "20 × 5");
            w.premiumCoinMultiplier = 3f;
            Assert.AreEqual(420, s.CostOf(new FurnitureDef { id = "x", price = 140, tokenCost = 20, theme = "forest" }).Coins, "상위 가구는 140 × 3");
            Assert.AreEqual(980, s.CostOf(new FurnitureDef { id = "y", price = 140, theme = "forest" }).Coins, "보통 가구는 그대로 × 7");
            Assert.AreEqual(4, c.IngredientCount, "원래 가격 140 / 35");
            Assert.AreEqual(560f, c.Seconds, 0.01f, "원래 가격 140 × 4초");
        }
        [Test]
        public void 창_앞_벽_칸에는_새_벽_장식을_걸지도_옮기지도_못한다()
        {
            var s = Town();
            s.Layout.BlockedWallX.Add(2);
            s.Inventory.Add("frame");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(2, -1)), "창 앞 칸");
            Assert.IsTrue(s.Layout.IsWallSlot(new Cell(2, -1)), "벽 칸이긴 함 (이미 걸린 것 불러오기용)");
            int free = -1;
            for (int x = 0; x < s.Layout.Width && free < 0; x++) if (x != 2 && s.Layout.WallAt(new Cell(x, -1)) == null) free = x;
            Assert.GreaterOrEqual(free, 0);
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.Count - 1, new Cell(free, -1)), "다른 빈 벽 칸은 됨");
            Assert.IsFalse(s.MoveItem(new Cell(free, -1), new Cell(2, -1)), "창 앞 칸으로 옮기기도 막음");
        }
        [Test]
        public void 걸린_벽_장식_자리에_새_장식을_걸면_바꿔_걸고_예전_것은_창고로_간다()
        {
            var s = Town();
            int x = -1;
            for (int i = 0; i < s.Layout.Width && x < 0; i++) if (s.Layout.WallAt(new Cell(i, -1)) == null) x = i;
            var slot = new Cell(x, -1);
            s.Inventory.Add("frame");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.Count - 1, slot));
            s.Inventory.Add("frame2");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.Count - 1, slot), "걸린 자리엔 그냥 못 걺");
            Assert.IsTrue(s.SwapWall(s.Inventory.IndexOf("frame2"), slot));
            Assert.AreEqual("frame2", s.Layout.WallAt(slot));
            Assert.Contains("frame", s.Inventory, "예전 장식은 창고로");
            Assert.IsFalse(s.Inventory.Contains("frame2"));
        }
        [Test]
        public void 소문_가구_묶음은_소문이_차면_공방에_들어오고_한_번만_알린다()
        {
            var s = Town();
            s.Config.town.furnitureTiers.Add(new FurnitureTierDef { heartsNeeded = 20, nameKey = "tier.x", items = new List<string> { "frame2" } });
            var frame2 = s.Db.GetFurniture("frame2");
            var opened = new List<FurnitureTierDef>();
            s.OnFurnitureTier += t => opened.Add(t);
            s.Load(s.ToSaveData(0));                                        // 불러온 직후 기준을 맞춤
            Assert.IsFalse(s.IsCraftable(frame2), "소문 0이면 잠김");
            Assert.AreEqual(20, s.ReputationGoal.next, "소문 막대 목표에 들어감");
            s.DebugAddHearts(s.Db.Guests[0].id, 25);
            Assert.IsTrue(s.IsCraftable(frame2));
            Assert.AreEqual(1, opened.Count);
            s.DebugAddHearts(s.Db.Guests[0].id, 5);
            Assert.AreEqual(1, opened.Count, "한 번만");
        }
    }
}

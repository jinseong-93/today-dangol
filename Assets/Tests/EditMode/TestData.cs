using System.Collections.Generic;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>테스트용 작은 데이터 (기획 v3). 실제 JSON과 독립적으로 규칙만 검증한다.</summary>
    public static class TestData
    {
        public static List<FurnitureDef> Furniture() => new List<FurnitureDef>
        {
            new FurnitureDef { id = "table", nameKey = "furn.table", kind = FurnitureKind.Table, price = 120, atmosphere = 1 },
            new FurnitureDef { id = "chair", nameKey = "furn.chair", kind = FurnitureKind.Seat, price = 40, atmosphere = 1 },
            // 2인 테이블 세트: 테이블 + 뒤쪽 의자 2개 (2026-11-04)
            new FurnitureDef { id = "set2", nameKey = "furn.set2", kind = FurnitureKind.Table, price = 150, atmosphere = 1,
                chairs = new List<SetSeat> { new SetSeat { id = "chair", dx = -1, dy = 0 }, new SetSeat { id = "chair", dx = 0, dy = -1 } } },
            new FurnitureDef { id = "plant", nameKey = "furn.plant", kind = FurnitureKind.Decor, tag = "plant", theme = "forest", price = 100, atmosphere = 6 },
            // 벽 장식·테이블 소품 (v3-M5)
            new FurnitureDef { id = "frame", nameKey = "furn.frame", kind = FurnitureKind.Wall, theme = "forest", price = 20, atmosphere = 2 },
            new FurnitureDef { id = "cactus", nameKey = "furn.cactus", kind = FurnitureKind.Tabletop, tag = "plant", price = 20, atmosphere = 1 },
            // 상위 가구 (v3-M3): 코인 50 + 도토리 3, 식사 2초 빨리
            new FurnitureDef { id = "hearth", nameKey = "furn.hearth", kind = FurnitureKind.Decor, theme = "forest", price = 50, tokenCost = 3,
                atmosphere = 10, effect = FurnitureEffect.EatSeconds, effectValue = 2 },
        };

        public static List<GuestDef> Guests() => new List<GuestDef>
        {
            new GuestDef { id = "dog_a", species = "dog", nameKey = "guest.dog_a", theme = "retro", favorite = "cushion" },
            new GuestDef { id = "cat_a", species = "cat", nameKey = "guest.cat_a", theme = "forest", favorite = "plant" },
            new GuestDef { id = "owl_a", species = "owl", nameKey = "guest.owl_a", theme = "ocean", favorite = "book" },
        };

        public static List<MenuDef> Menus() => new List<MenuDef>
        {
            new MenuDef { id = "coffee", nameKey = "menu.coffee", price = 10, station = "coffee_machine", cookSeconds = 4 },
            // 레시피 (v3-M3): 커피머신 4초 → 토핑대 3초. 토핑대를 들이기 전엔 주문에 안 나옴
            new MenuDef { id = "latte", nameKey = "menu.latte", price = 28, station = "coffee_machine", cookSeconds = 4,
                steps = new List<RecipeStep> { new RecipeStep { station = "topping", seconds = 3 } } },
        };

        public static List<StationDef> Stations() => new List<StationDef>
        {
            new StationDef { id = "coffee_machine", nameKey = "station.coffee_machine", slots = 1 },
            new StationDef { id = "topping", nameKey = "station.topping", slots = 1, price = 100 },
        };

        /// <summary>테이블 (2,2) 하나 + 의자 (1,2)·(3,2) → 좌석 2개.</summary>
        public static GameConfig Config()
        {
            var c = new GameConfig();
            c.start.coins = 30;
            // 직원 (v3-M4): 서빙 3초마다 → 주방(서빙 먼저 고용)
            c.staff.Add(new StaffDef { id = "server", job = StaffJob.Serve, hireCost = 100, intervals = new List<float> { 3f, 2f }, levelCosts = new List<int> { 50 } });
            // 하우징 (v3-M5): 인테리어 2종 + 세트 1개(식물 + 벽난로) + 집(첫 확장 뒤)
            c.interiors.Add(new InteriorDef { id = "basic" });
            c.interiors.Add(new InteriorDef { id = "woods", theme = "forest", price = 100, tokenCost = 2, atmosphere = 5, bonusThemeItems = 2 });
            c.sets.Add(new SetDef { id = "forest_mini", theme = "forest", items = new List<string> { "plant", "hearth" }, guestWeightBonus = 1.5f, cozyBonus = 30 });
            c.staff.Add(new StaffDef { id = "busser", job = StaffJob.Dish, hireCost = 50, intervals = new List<float> { 2f } });
            c.staff.Add(new StaffDef { id = "cook", job = StaffJob.Start, hireCost = 200, requires = "server", intervals = new List<float> { 3f } });
            c.start.tables.Add(new CellData { x = 2, y = 2 });
            c.start.furniture.Add(new PlacedData { id = "chair", x = 1, y = 2 });
            c.start.furniture.Add(new PlacedData { id = "chair", x = 3, y = 2 });
            return c;
        }

        public static GameDatabase Db() =>
            new GameDatabase(Config(), Menus(), Stations(), Furniture(), Guests(), new TextTable(null));
    }
}

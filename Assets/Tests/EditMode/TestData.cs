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
            new FurnitureDef { id = "plant", nameKey = "furn.plant", kind = FurnitureKind.Decor, tag = "plant", theme = "forest", price = 100, atmosphere = 6 },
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
        };

        public static List<StationDef> Stations() => new List<StationDef>
        {
            new StationDef { id = "coffee_machine", nameKey = "station.coffee_machine", slots = 1 },
        };

        /// <summary>테이블 (2,2) 하나 + 의자 (1,2)·(3,2) → 좌석 2개.</summary>
        public static GameConfig Config()
        {
            var c = new GameConfig();
            c.start.coins = 30;
            c.start.tables.Add(new CellData { x = 2, y = 2 });
            c.start.furniture.Add(new PlacedData { id = "chair", x = 1, y = 2 });
            c.start.furniture.Add(new PlacedData { id = "chair", x = 3, y = 2 });
            return c;
        }

        public static GameDatabase Db() =>
            new GameDatabase(Config(), Menus(), Stations(), Furniture(), Guests(), new TextTable(null));
    }
}

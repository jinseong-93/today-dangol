using System.Collections.Generic;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>테스트용 데이터. Assets/Resources/Data의 JSON과 같은 값을 코드로 만든다.</summary>
    public static class TestData
    {
        public static FurnitureDef F(string id, string tag, string theme, int noise, int light, int price = 80, int stage = 0) =>
            new FurnitureDef { id = id, nameKey = "furn." + id, tag = tag, theme = theme, noise = noise, light = light, price = price, unlockStage = stage };

        public static List<FurnitureDef> Furniture() => new List<FurnitureDef>
        {
            F("beanbag", "cushion", "", 0, 0),
            F("shell_cushion", "cushion", "ocean", 0, 0),
            F("gramophone", "music", "retro", 2, 0),
            F("cookie_stand", "snack", "retro", 0, 0),
            F("bookshelf", "book", "forest", -1, 0),
            F("monstera", "plant", "forest", 0, 0),
            F("wildflower", "flower", "forest", 0, 0),
            F("curtain", "", "", -2, -1),
            F("shell_lamp", "", "ocean", 0, 2),
            F("dartboard", "", "", 2, 0, 2000, 1),
            F("fireplace", "", "forest", 0, -2, 2000, 1),
            F("rose_vase", "flower", "retro", 0, 0, 2000, 1),
        };

        public static GuestDef G(string id, string prop, string mood, string theme, bool tutorial = false, int stage = 0) =>
            new GuestDef
            {
                id = id, species = id.Split('_')[0], nameKey = "guest." + id, tutorial = tutorial, unlockStage = stage,
                tastes = new GuestTastes { prop = prop, mood = mood, theme = theme }
            };

        public static List<GuestDef> Guests() => new List<GuestDef>
        {
            G("dog_a", "cushion", "lively", "retro", tutorial: true),
            G("rabbit_a", "book", "quiet", "forest"),
            G("cat_a", "plant", "cozy", "forest"),
            G("penguin_a", "cushion", "bright", "ocean"),
            G("cat_b", "flower", "cozy", "retro"),
            G("dog_b", "snack", "lively", "ocean", stage: 1),
        };

        public static GameConfig Config()
        {
            var c = new GameConfig();
            c.initialSeats.Add(new CellData { x = 2, y = 5 });
            c.initialSeats.Add(new CellData { x = 5, y = 2 });
            c.expansionSeats.Add(new CellData { x = 4, y = 5 });
            c.expansionSeats.Add(new CellData { x = 3, y = 2 });
            return c;
        }

        public static List<UpgradeLevel> Upgrades() => new List<UpgradeLevel>
        {
            new UpgradeLevel { level = 0, cost = 0, autoCraftSeconds = 0, priceMultiplier = 1f },
            new UpgradeLevel { level = 1, cost = 400, autoCraftSeconds = 8f, priceMultiplier = 1f },
            new UpgradeLevel { level = 2, cost = 680, autoCraftSeconds = 7.04f, priceMultiplier = 1.1f },
            new UpgradeLevel { level = 3, cost = 1160, autoCraftSeconds = 6.2f, priceMultiplier = 1.2f },
        };

        public static List<MenuDef> Menus() => new List<MenuDef>
        {
            new MenuDef { id = "coffee", nameKey = "menu.coffee", price = 10, unlockStage = 0 },
            new MenuDef { id = "tea", nameKey = "menu.tea", price = 12, unlockStage = 0 },
            new MenuDef { id = "cookie", nameKey = "menu.cookie", price = 15, unlockStage = 0 },
        };

        public static GameDatabase Db() =>
            new GameDatabase(Config(), Menus(), Upgrades(), Furniture(), Guests(), new TextTable(null));
    }
}

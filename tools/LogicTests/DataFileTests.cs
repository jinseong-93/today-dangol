using System.IO;
using System.Text.Json;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>
    /// Assets/Resources/Data의 실제 JSON 파일을 읽어 C# 클래스와 맞는지, 텍스트 키가 빠지지 않았는지 검사한다.
    /// (Unity 밖 전용: System.Text.Json 사용)
    /// </summary>
    public class DataFileTests
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };

        private static T Read<T>(string name)
        {
            string dir = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "../../../../../Assets/Resources/Data"));
            return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dir, name)), Opt);
        }

        private static GameDatabase LoadDb()
        {
            var texts = Read<TextList>("texts_ko.json");
            return new GameDatabase(
                Read<GameConfig>("config.json"),
                Read<MenuList>("menus.json").menus,
                Read<UpgradeList>("upgrades.json").levels,
                Read<FurnitureList>("furniture.json").furniture,
                Read<GuestList>("guests.json").guests,
                new TextTable(texts.entries));
        }

        [Test]
        public void 데이터_파일을_모두_읽을_수_있다()
        {
            var db = LoadDb();
            Assert.AreEqual(8, db.Config.grid.width);
            Assert.AreEqual(2, db.Config.initialSeats.Count);
            Assert.AreEqual(2, db.Config.expansionSeats.Count);
            Assert.AreEqual(12000, db.Config.expansion.costCoins);
            Assert.AreEqual(3, db.Menus.Count);
            Assert.AreEqual(4, db.Upgrades.Count);
            Assert.AreEqual(12, db.Furniture.Count);
            Assert.AreEqual(6, db.Guests.Count);
            Assert.AreEqual("cushion", db.GetGuest("dog_a").tastes.prop);
            Assert.AreEqual(-2, db.GetFurniture("curtain").noise);
        }

        [Test]
        public void 모든_이름과_힌트_텍스트_키가_존재한다()
        {
            var db = LoadDb();
            foreach (var m in db.Menus) Assert.IsTrue(db.Texts.Has(m.nameKey), m.nameKey);
            foreach (var f in db.Furniture)
            {
                Assert.IsTrue(db.Texts.Has(f.nameKey), f.nameKey);
                if (f.tag != "") Assert.IsTrue(db.Texts.Has("tag." + f.tag), f.tag);
                if (f.theme != "") Assert.IsTrue(db.Texts.Has("theme." + f.theme), f.theme);
            }
            foreach (var g in db.Guests)
            {
                Assert.IsTrue(db.Texts.Has(g.nameKey), g.nameKey);
                Assert.IsTrue(db.Texts.Has("tag." + g.tastes.prop), g.tastes.prop);
                Assert.IsTrue(db.Texts.Has("mood." + g.tastes.mood), g.tastes.mood);
                Assert.IsTrue(db.Texts.Has("theme." + g.tastes.theme), g.tastes.theme);
                foreach (TasteFamily fam in new[] { TasteFamily.Prop, TasteFamily.Mood, TasteFamily.Theme })
                {
                    Assert.IsTrue(db.Texts.Has(HintPicker.KeyFor(g.id, fam, false)), g.id + fam);
                    Assert.IsTrue(db.Texts.Has(HintPicker.KeyFor(g.id, fam, true)), g.id + fam);
                }
            }
            foreach (var k in new[] { "reaction.none", "reaction.some", "reaction.all", HintPicker.AllRevealedKey })
                Assert.IsTrue(db.Texts.Has(k), k);
        }

        [Test]
        public void 실제_데이터로_한_판_시뮬레이션_오류_없이_돈다()
        {
            var s = new GameSession(LoadDb(), seed: 7);
            s.DebugAddCoins(100000);
            s.BuyUpgrade();
            foreach (var f in s.Db.Furniture) s.Buy(f.id);
            int idx = 0;
            for (int x = 0; x < 8 && s.Inventory.Count > 0; x++)
                for (int y = 0; y < 8 && s.Inventory.Count > 0; y++)
                    if (s.PlaceFromInventory(0, new Cell(x, y))) idx++;
            for (int i = 0; i < 20000; i++) s.Tick(0.1f); // 약 33분
            Assert.Greater(s.Metrics.guestsServed, 10);
        }
    }
}

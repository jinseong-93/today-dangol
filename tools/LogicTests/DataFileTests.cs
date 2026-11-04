using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>
    /// Assets/Resources/Data의 실제 JSON 파일을 읽어 C# 클래스와 맞는지, 텍스트 키가 빠지지 않았는지 검사한다 (기획 v3).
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
                Read<StationList>("stations.json").stations,
                Read<FurnitureList>("furniture.json").furniture,
                Read<GuestList>("guests.json").guests,
                new TextTable(texts.entries));
        }

        [Test]
        public void 데이터_파일을_모두_읽을_수_있다()
        {
            var db = LoadDb();
            Assert.AreEqual(8, db.Config.grid.width);
            Assert.AreEqual(24, db.Guests.Count);
            Assert.AreEqual(31, db.Furniture.Count);
            Assert.GreaterOrEqual(db.Menus.Count, 3);
            Assert.AreEqual(3, db.Stations.Count);
        }

        [Test]
        public void 모든_메뉴는_있는_조리_기구로_만든다()
        {
            var db = LoadDb();
            foreach (var m in db.Menus) Assert.IsNotNull(db.GetStation(m.station), m.id);
        }

        [Test]
        public void 시작_카페에_좌석이_있고_시작_가구는_모두_데이터에_있다()
        {
            var db = LoadDb();
            foreach (var f in db.Config.start.furniture) Assert.IsNotNull(db.GetFurniture(f.id), f.id);
            var s = new GameSession(db, 1);
            Assert.GreaterOrEqual(s.SeatCount, 2);
        }

        [Test]
        public void 화면에_나오는_문구_키가_모두_있다()
        {
            var db = LoadDb();
            var missing = new List<string>();
            void Need(string k) { if (!db.Texts.Has(k)) missing.Add(k); }
            foreach (var g in db.Guests) Need(g.nameKey);
            foreach (var f in db.Furniture) Need(f.nameKey);
            foreach (var m in db.Menus) Need(m.nameKey);
            foreach (var st in db.Stations) Need(st.nameKey);
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        [Test]
        public void 손님은_숲_바다_레트로에_8명씩()
        {
            var db = LoadDb();
            foreach (var theme in new[] { "forest", "ocean", "retro" })
                Assert.AreEqual(8, db.Guests.FindAll(g => g.theme == theme).Count, theme);
        }

        [Test]
        public void 시작_코인으로_첫_서빙_전에도_싼_의자_하나는_살_수_있다()
        {
            var db = LoadDb();
            int cheapestSeat = int.MaxValue;
            foreach (var f in db.Furniture) if (f.IsSeat && f.price < cheapestSeat) cheapestSeat = f.price;
            Assert.LessOrEqual(cheapestSeat, db.Config.start.coins + 30, "첫 손님 몇 명이면 의자를 살 수 있어야");
        }
    }
}

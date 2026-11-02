using System.Collections.Generic;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    public class TasteEvaluatorTests
    {
        private GameDatabase _db;

        [SetUp]
        public void SetUp() => _db = TestData.Db();

        private List<FurnitureDef> Items(params string[] ids)
        {
            var list = new List<FurnitureDef>();
            foreach (var id in ids) list.Add(_db.GetFurniture(id));
            return list;
        }

        private TasteResult Eval(string guestId, params string[] furniture) =>
            TasteEvaluator.Evaluate(_db.GetGuest(guestId).tastes, Items(furniture));

        [Test]
        public void 가구가_없으면_아무것도_충족하지_않는다()
        {
            var r = Eval("dog_a");
            Assert.AreEqual(0, r.MatchCount);
        }

        [Test]
        public void 소품은_해당_태그_가구가_하나라도_있으면_충족()
        {
            var r = Eval("dog_a", "beanbag");
            Assert.IsTrue(r.Prop);
            Assert.IsFalse(r.Mood);
            Assert.IsFalse(r.Theme);
        }

        [Test]
        public void 분위기는_점수_합의_부호로_판정하고_0이면_불충족()
        {
            // 축음기 +2, 커튼 -2 → 소음 합 0
            Assert.IsFalse(Eval("dog_a", "gramophone", "curtain").Mood);
            Assert.IsTrue(Eval("dog_a", "gramophone").Mood);
            Assert.IsTrue(Eval("rabbit_a", "curtain").Mood);
        }

        [Test]
        public void 테마는_최다여야_하고_동점이면_불충족()
        {
            // 강아지 해랑(바다): 쿠키 진열대(레트로) + 조개 램프(바다) → 1:1 동점
            Assert.IsFalse(Eval("dog_b", "cookie_stand", "shell_lamp").Theme);
            Assert.IsTrue(Eval("dog_b", "cookie_stand", "shell_lamp", "shell_cushion").Theme);
        }

        // ---- 명세서 '풀이 가능성' 표 검증 ----

        [Test]
        public void 강아지_보리_빈백과_축음기로_단골() => Assert.IsTrue(Eval("dog_a", "beanbag", "gramophone").AllMatched);

        [Test]
        public void 토끼_책장_하나로_단골() => Assert.IsTrue(Eval("rabbit_a", "bookshelf").AllMatched);

        [Test]
        public void 고양이_모카_몬스테라와_커튼으로_단골() => Assert.IsTrue(Eval("cat_a", "monstera", "curtain").AllMatched);

        [Test]
        public void 펭귄_조개램프와_조개쿠션으로_단골() => Assert.IsTrue(Eval("penguin_a", "shell_lamp", "shell_cushion").AllMatched);

        [Test]
        public void 고양이_로즈_가구_네개_조합으로_단골() =>
            Assert.IsTrue(Eval("cat_b", "wildflower", "curtain", "cookie_stand", "gramophone").AllMatched);

        [Test]
        public void 고양이_로즈_레트로가_하나뿐이면_숲속과_동점이라_테마_불충족() =>
            Assert.IsFalse(Eval("cat_b", "wildflower", "curtain", "cookie_stand").Theme);

        [Test]
        public void 강아지_해랑_다트판_포함_네개로_단골() =>
            Assert.IsTrue(Eval("dog_b", "cookie_stand", "dartboard", "shell_lamp", "shell_cushion").AllMatched);

        [Test]
        public void 강아지_해랑은_확장_전_가구만으로는_단골이_될_수_없다()
        {
            var stage0 = new List<string>();
            foreach (var f in _db.Furniture) if (f.unlockStage == 0) stage0.Add(f.id);
            // 시작 가구의 모든 부분집합(2^9)을 확인
            int n = stage0.Count;
            for (int mask = 0; mask < (1 << n); mask++)
            {
                var ids = new List<string>();
                for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) ids.Add(stage0[i]);
                Assert.IsFalse(Eval("dog_b", ids.ToArray()).AllMatched, string.Join(",", ids));
            }
        }

        // ---- 자리 범위 ----

        [Test]
        public void 자리_범위_밖의_가구는_판정에_포함되지_않는다()
        {
            var layout = new CafeLayout(8, 8, 1);
            var table = new Cell(2, 5);
            layout.AddTable(table);
            layout.Place("beanbag", new Cell(3, 6));   // 범위 안 (대각선)
            layout.Place("gramophone", new Cell(4, 5)); // 범위 밖 (2칸)
            var r = TasteEvaluator.EvaluateAtTable(_db.GetGuest("dog_a").tastes, layout, table, _db);
            Assert.IsTrue(r.Prop);
            Assert.IsFalse(r.Mood);
        }

        [Test]
        public void 겹치는_자리에서_강아지의_축음기가_토끼의_조용함을_깬다()
        {
            var layout = new CafeLayout(8, 8, 1);
            var rabbitTable = new Cell(2, 5);
            var dogTable = new Cell(4, 5); // 확장 자리: x=3 줄이 겹침
            layout.AddTable(rabbitTable);
            layout.AddTable(dogTable);
            layout.Place("bookshelf", new Cell(1, 5));  // 토끼 범위만
            layout.Place("gramophone", new Cell(3, 4)); // 겹치는 칸
            var rabbit = TasteEvaluator.EvaluateAtTable(_db.GetGuest("rabbit_a").tastes, layout, rabbitTable, _db);
            Assert.IsFalse(rabbit.Mood, "책장 -1 + 축음기 +2 = +1 → 조용함 불충족");
            var dog = TasteEvaluator.EvaluateAtTable(_db.GetGuest("dog_a").tastes, layout, dogTable, _db);
            Assert.IsTrue(dog.Mood);
        }
    }
}

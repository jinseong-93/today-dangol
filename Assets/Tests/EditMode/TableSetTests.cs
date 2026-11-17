using System.Collections.Generic;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>테이블 세트 옮기기 (2026-11-16 사용자: 옮길 때 노란 칸이 한 칸뿐 — 끄는 표시가 테이블 칸만 봤음).</summary>
    public class TableSetTests
    {
        private static CafeLayout Set4(out Cell t)
        {
            var L = new CafeLayout(7, 10, 0);
            t = new Cell(2, 5);
            var chairs = new List<(string, int, int)> { ("basic_chair", 0, -1), ("basic_chair", 1, -1), ("basic_chair", -1, 0), ("basic_chair", 2, 0) };
            Assert.IsTrue(L.PlaceSet("table_set4", t, chairs, new List<(int, int)> { (1, 0) }));
            return L;
        }

        [Test]
        public void 세트가_차지한_칸은_테이블_두칸과_의자_네칸()
        {
            var L = Set4(out var t);
            var cells = L.TableGroupCells(t);
            Assert.AreEqual(6, cells.Count);
            CollectionAssert.Contains(cells, new Cell(3, 5));
            CollectionAssert.Contains(cells, new Cell(1, 5));
            CollectionAssert.Contains(cells, new Cell(4, 5));
            CollectionAssert.Contains(cells, new Cell(3, 4));
        }

        [Test]
        public void 의자_칸이_막히면_옮길_수_없다고_미리_알림()
        {
            var L = Set4(out var t);
            Assert.IsTrue(L.CanMoveTable(t, new Cell(2, 7)));
            Assert.IsTrue(L.CanMoveTable(t, new Cell(2, 6)), "자기 칸과 겹쳐도 됨");
            L.Reserved.Add(new Cell(4, 7));   // 옮긴 뒤 오른쪽 의자 자리
            Assert.IsFalse(L.CanMoveTable(t, new Cell(2, 7)));
            Assert.IsFalse(L.MoveTable(t, new Cell(2, 7)));
            Assert.IsFalse(L.CanMoveTable(t, new Cell(0, 7)), "왼쪽 의자가 밖으로 나감");
            Assert.IsTrue(L.MoveTable(t, new Cell(2, 8)));
            Assert.AreEqual(6, L.TableGroupCells(new Cell(2, 8)).Count);
        }

        // ---- 2026-11-17 코드 검토: 되돌리기 · 세트 놓을 자리

        private static GameSession Rich() { var s = new GameSession(TestData.Db(), 1234); s.DebugAddCoins(100000); return s; }

        [Test]
        public void 산_뒤_되돌리기는_산_가구를_지우지_않는다()
        {
            var s = Rich();
            s.Buy("plant");
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 0)));
            Assert.IsTrue(s.Buy("set2"));
            Assert.IsFalse(s.Undo(), "산 뒤엔 되돌릴 것이 없음");
            CollectionAssert.Contains(s.Inventory, "set2");
            Assert.AreEqual("plant", s.Layout.FurnitureAt(new Cell(0, 0)));
        }

        [Test]
        public void 넓힌_뒤_되돌리기는_바닥을_줄이지_않는다()
        {
            var s = Rich();
            s.Buy("plant");
            s.PlaceFromInventory(s.Inventory.IndexOf("plant"), new Cell(0, 0));
            int w = s.Layout.Width;
            Assert.IsTrue(s.Expand());
            Assert.IsFalse(s.Undo());
            Assert.Greater(s.Layout.Width, w);
        }

        [Test]
        public void 세트는_의자_칸까지_비어야_놓을_수_있다()
        {
            var s = Rich();
            s.Buy("set2");
            Assert.IsFalse(s.CanPlaceFromInventory("set2", new Cell(0, 0)), "왼쪽 의자가 바닥 밖");
            Assert.IsFalse(s.PlaceFromInventory(s.Inventory.IndexOf("set2"), new Cell(0, 0)));
            CollectionAssert.Contains(s.Inventory, "set2");
            Assert.IsTrue(s.CanPlaceFromInventory("set2", new Cell(5, 5)));
            Assert.IsTrue(s.PlaceFromInventory(s.Inventory.IndexOf("set2"), new Cell(5, 5)));
        }
    }
}

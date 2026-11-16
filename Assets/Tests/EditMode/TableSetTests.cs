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
    }
}

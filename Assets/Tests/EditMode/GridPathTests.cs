using System.Collections.Generic;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    public class GridPathTests
    {
        // 5×5 격자, blocked에 든 칸은 못 지나감
        private static System.Func<Cell, bool> Grid(params Cell[] blocked)
        {
            var set = new HashSet<Cell>(blocked);
            return c => c.X >= 0 && c.Y >= 0 && c.X < 5 && c.Y < 5 && !set.Contains(c);
        }

        [Test]
        public void 막힌_것이_없으면_가장_짧은_길()
        {
            var path = GridPath.Find(new Cell(0, 0), new Cell(3, 0), Grid());
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new Cell(3, 0), path[path.Count - 1]);
        }

        [Test]
        public void 가구를_돌아서_간다()
        {
            // (1,0),(1,1),(1,2)가 막힘 → 아래로 돌아감
            var path = GridPath.Find(new Cell(0, 0), new Cell(2, 0), Grid(new Cell(1, 0), new Cell(1, 1), new Cell(1, 2)));
            Assert.IsNotNull(path);
            Assert.AreEqual(8, path.Count);   // (0,1)(0,2)(0,3)(1,3)(2,3)(2,2)(2,1)(2,0)
            foreach (var c in path) Assert.IsFalse(c.X == 1 && c.Y <= 2, $"막힌 칸 {c}을 지나감");
        }

        [Test]
        public void 목적지가_막힌_칸이어도_도착할_수_있다()
        {
            // 테이블 칸처럼 목적지 자체는 못 지나가는 칸
            var table = new Cell(2, 2);
            var path = GridPath.Find(new Cell(0, 2), table, Grid(table));
            Assert.IsNotNull(path);
            Assert.AreEqual(table, path[path.Count - 1]);
        }

        [Test]
        public void 길이_없으면_null()
        {
            var path = GridPath.Find(new Cell(0, 0), new Cell(4, 4), Grid(new Cell(1, 0), new Cell(0, 1), new Cell(1, 1)));
            Assert.IsNull(path);
        }

        [Test]
        public void 같은_칸이면_빈_목록()
        {
            var path = GridPath.Find(new Cell(2, 2), new Cell(2, 2), Grid());
            Assert.AreEqual(0, path.Count);
        }
    }
}

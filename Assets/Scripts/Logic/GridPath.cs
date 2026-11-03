using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>
    /// 격자 길 찾기 (상하좌우 4방향, 너비 우선 탐색 → 가장 짧은 길).
    /// 손님이 입구에서 테이블까지 가구를 피해 걸어가는 연출에 쓴다. 규칙(판정·경제)과는 무관.
    /// </summary>
    public static class GridPath
    {
        private static readonly Cell[] Dirs = { new Cell(-1, 0), new Cell(0, -1), new Cell(1, 0), new Cell(0, 1) };

        /// <summary>
        /// start에서 goal까지 지나갈 칸 목록 (start 제외, goal 포함). 같은 칸이면 빈 목록, 길이 없으면 null.
        /// goal은 walkable이 false여도 도착할 수 있다 (예: 테이블 칸).
        /// </summary>
        public static List<Cell> Find(Cell start, Cell goal, Func<Cell, bool> walkable, int maxVisited = 4096)
        {
            if (start == goal) return new List<Cell>();
            var prev = new Dictionary<Cell, Cell> { [start] = start };
            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            while (queue.Count > 0 && prev.Count < maxVisited)
            {
                var c = queue.Dequeue();
                foreach (var d in Dirs)
                {
                    var n = new Cell(c.X + d.X, c.Y + d.Y);
                    if (prev.ContainsKey(n)) continue;
                    if (n != goal && !walkable(n)) continue;
                    prev[n] = c;
                    if (n == goal) return Build(prev, start, goal);
                    queue.Enqueue(n);
                }
            }
            return null;
        }

        private static List<Cell> Build(Dictionary<Cell, Cell> prev, Cell start, Cell goal)
        {
            var path = new List<Cell>();
            for (var c = goal; c != start; c = prev[c]) path.Add(c);
            path.Reverse();
            return path;
        }
    }
}

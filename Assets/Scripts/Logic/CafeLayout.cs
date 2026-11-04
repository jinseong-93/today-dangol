using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    public struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
    }

    /// <summary>
    /// 카페 격자: 테이블(자리) 위치와 배치된 가구. 화면과 무관한 순수 데이터.
    /// 자리 범위 = 테이블 중심 ±radius칸 (radius 1 → 3×3).
    /// </summary>
    public class CafeLayout
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int ZoneRadius { get; }

        private readonly List<Cell> _tables = new List<Cell>();
        private readonly Dictionary<Cell, string> _furniture = new Dictionary<Cell, string>();
        private readonly HashSet<Cell> _flipped = new HashSet<Cell>();

        public IReadOnlyList<Cell> Tables => _tables;
        public IReadOnlyDictionary<Cell, string> Furniture => _furniture;

        public CafeLayout(int width, int height, int zoneRadius)
        {
            Width = width;
            Height = height;
            ZoneRadius = zoneRadius;
        }

        /// <summary>바닥 확장: 앞쪽(x·y가 큰 쪽, 입구 쪽)으로 넓힌다. 뒷벽 기준 좌표라 놓인 것은 그대로 (v3-M4).</summary>
        public bool Grow(int width, int height)
        {
            if (width < Width || height < Height) return false;
            Width = width;
            Height = height;
            return true;
        }

        // ---- 꾸미기 (v3-M5): 좌우 뒤집기·되돌리기용 복사

        /// <summary>가구 좌우 뒤집기 (그림만, 규칙과 무관).</summary>
        public bool Flip(Cell c)
        {
            if (!_furniture.ContainsKey(c)) return false;
            if (!_flipped.Remove(c)) _flipped.Add(c);
            return true;
        }

        public bool IsFlipped(Cell c) => _flipped.Contains(c);

        public CafeLayout Clone()
        {
            var l = new CafeLayout(Width, Height, ZoneRadius);
            l.CopyFrom(this);
            return l;
        }

        /// <summary>다른 배치의 테이블·가구·뒤집기를 그대로 가져온다 (크기도).</summary>
        public void CopyFrom(CafeLayout o)
        {
            Width = o.Width; Height = o.Height;
            _tables.Clear(); _tables.AddRange(o._tables);
            _furniture.Clear(); foreach (var kv in o._furniture) _furniture[kv.Key] = kv.Value;
            _flipped.Clear(); foreach (var c in o._flipped) _flipped.Add(c);
        }

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public bool IsTable(Cell c) => _tables.Contains(c);

        public string FurnitureAt(Cell c)
        {
            string id;
            return _furniture.TryGetValue(c, out id) ? id : null;
        }

        public bool IsEmpty(Cell c) => InBounds(c) && !IsTable(c) && !_furniture.ContainsKey(c);

        /// <summary>테이블을 추가한다. 그 칸에 가구가 있으면 그 가구 id를 돌려준다(보관함으로 돌려보내야 함).</summary>
        public string AddTable(Cell c)
        {
            if (!InBounds(c) || IsTable(c)) return null;
            string displaced = FurnitureAt(c);
            if (displaced != null) { _furniture.Remove(c); _flipped.Remove(c); }
            _tables.Add(c);
            return displaced;
        }

        /// <summary>테이블을 빈 칸으로 옮긴다. 순서(자리 번호)는 그대로.</summary>
        public bool MoveTable(Cell from, Cell to)
        {
            int i = _tables.IndexOf(from);
            if (i < 0 || !IsEmpty(to)) return false;
            _tables[i] = to;
            return true;
        }

        /// <summary>테이블을 치운다. 치운 테이블의 자리 번호(없으면 -1).</summary>
        public int RemoveTable(Cell c)
        {
            int i = _tables.IndexOf(c);
            if (i >= 0) _tables.RemoveAt(i);
            return i;
        }

        public int TableIndex(Cell c) => _tables.IndexOf(c);

        public bool Place(string furnitureId, Cell c)
        {
            if (string.IsNullOrEmpty(furnitureId) || !IsEmpty(c)) return false;
            _furniture[c] = furnitureId;
            return true;
        }

        /// <summary>가구를 치운다. 치운 가구 id(없으면 null).</summary>
        public string Remove(Cell c)
        {
            string id = FurnitureAt(c);
            if (id != null) { _furniture.Remove(c); _flipped.Remove(c); }
            return id;
        }

        public bool Move(Cell from, Cell to)
        {
            string id = FurnitureAt(from);
            if (id == null || !IsEmpty(to)) return false;
            _furniture.Remove(from);
            _furniture[to] = id;
            if (_flipped.Remove(from)) _flipped.Add(to);   // 뒤집은 채로 옮김
            return true;
        }

        /// <summary>상하좌우로 붙어 있는 칸인지.</summary>
        public static bool IsAdjacent(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

        /// <summary>상하좌우 중 테이블이 하나라도 있는지 (좌석이 살아 있는지).</summary>
        public bool HasAdjacentTable(Cell c)
        {
            foreach (var t in _tables) if (IsAdjacent(t, c)) return true;
            return false;
        }

        public bool IsInZone(Cell table, Cell c) =>
            Math.Abs(c.X - table.X) <= ZoneRadius && Math.Abs(c.Y - table.Y) <= ZoneRadius;

        /// <summary>테이블 주변 범위 안에 있는 가구 id 목록.</summary>
        public List<string> FurnitureInZone(Cell table)
        {
            var result = new List<string>();
            foreach (var kv in _furniture)
            {
                if (IsInZone(table, kv.Key)) result.Add(kv.Value);
            }
            return result;
        }
    }
}

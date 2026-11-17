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
        // 돌리기 (2026-11-06): 4방향 그림이 있는 가구(기본 의자)만 쓰는 방향 0~3 (앞·오른쪽·뒤·왼쪽). 그림만, 규칙과 무관
        private readonly Dictionary<Cell, int> _turns = new Dictionary<Cell, int>();
        // 벽 장식: 왼쪽 벽 칸 = (-1, y), 오른쪽 벽 칸 = (x, -1). 테이블 소품: 테이블 칸 → 소품 id (v3-M5)
        private readonly Dictionary<Cell, string> _walls = new Dictionary<Cell, string>();
        private readonly Dictionary<Cell, string> _tabletops = new Dictionary<Cell, string>();
        public IReadOnlyDictionary<Cell, string> Walls => _walls;
        // 테이블 세트 (2026-11-04): 테이블 칸 → 테이블 가구 id, 세트 의자 칸 → 그 테이블 칸
        private readonly Dictionary<Cell, string> _tableIds = new Dictionary<Cell, string>();
        private readonly Dictionary<Cell, Cell> _setChairs = new Dictionary<Cell, Cell>();
        // 세트가 더 차지하는 테이블 칸 → 그 세트의 (주) 테이블 칸 (긴 테이블)
        private readonly Dictionary<Cell, Cell> _setTables = new Dictionary<Cell, Cell>();

        /// <summary>왼쪽 벽 칸 (-1, y)도 쓰는지. 탑다운은 뒷벽 (x, -1)만.</summary>
        public bool SideWalls { get; set; } = true;
        public IReadOnlyDictionary<Cell, string> Tabletops => _tabletops;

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

        /// <summary>방향을 한 칸 돌림 (0 앞 → 1 오른쪽 → 2 뒤 → 3 왼쪽 → 0).</summary>
        public bool Turn(Cell c)
        {
            if (!_furniture.ContainsKey(c)) return false;
            int t = (TurnOf(c) + 1) % 4;
            if (t == 0) _turns.Remove(c); else _turns[c] = t;
            return true;
        }

        public int TurnOf(Cell c) => _turns.TryGetValue(c, out var t) ? t : 0;

        /// <summary>불러오기용: 방향을 바로 정함.</summary>
        public void SetTurn(Cell c, int t)
        {
            t = ((t % 4) + 4) % 4;
            if (!_furniture.ContainsKey(c) || t == 0) _turns.Remove(c); else _turns[c] = t;
        }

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
            _turns.Clear(); foreach (var kv in o._turns) _turns[kv.Key] = kv.Value;
            _walls.Clear(); foreach (var kv in o._walls) _walls[kv.Key] = kv.Value;
            _tabletops.Clear(); foreach (var kv in o._tabletops) _tabletops[kv.Key] = kv.Value;
            _tableIds.Clear(); foreach (var kv in o._tableIds) _tableIds[kv.Key] = kv.Value;
            _setChairs.Clear(); foreach (var kv in o._setChairs) _setChairs[kv.Key] = kv.Value;
            _setTables.Clear(); foreach (var kv in o._setTables) _setTables[kv.Key] = kv.Value;
            SideWalls = o.SideWalls;
            BlockedWallX.Clear(); foreach (var x in o.BlockedWallX) BlockedWallX.Add(x);
            Reserved.Clear(); foreach (var c in o.Reserved) Reserved.Add(c);
            KeepClear.Clear(); foreach (var c in o.KeepClear) KeepClear.Add(c);
        }

        // ---- 테이블 세트: 테이블 + 의자를 한 덩어리로 놓고·옮기고·치움

        /// <summary>그 테이블의 가구 id (세트면 세트 id). 예전 테이블은 null.</summary>
        public string TableIdAt(Cell table) => _tableIds.TryGetValue(table, out var id) ? id : null;

        public bool IsSetChair(Cell c) => _setChairs.ContainsKey(c);

        /// <summary>세트 의자 칸이나 세트가 더 차지한 테이블 칸이면 그 세트의 테이블 칸.</summary>
        public Cell? SetTableOf(Cell c) =>
            _setChairs.TryGetValue(c, out var t) ? t : _setTables.TryGetValue(c, out var t2) ? t2 : (Cell?)null;

        /// <summary>세트가 더 차지한 테이블 칸 (긴 테이블의 둘째 칸 등). 그림은 주 테이블 칸에서 한 번만.</summary>
        public bool IsSetExtraTable(Cell c) => _setTables.ContainsKey(c);

        public List<Cell> SetExtraTablesOf(Cell table)
        {
            var list = new List<Cell>();
            foreach (var kv in _setTables) if (kv.Value == table) list.Add(kv.Key);
            return list;
        }

        /// <summary>그 테이블에 딸린 세트 의자 칸들.</summary>
        public List<Cell> SetChairsOf(Cell table)
        {
            var list = new List<Cell>();
            foreach (var kv in _setChairs) if (kv.Value == table) list.Add(kv.Key);
            return list;
        }

        /// <summary>테이블 세트가 c(긴 테이블 왼쪽 칸)에 통째로 들어가나: 테이블·옆 테이블·의자 칸이 모두 비어 있어야 함.</summary>
        public bool CanPlaceSet(Cell c, IList<(string id, int dx, int dy)> chairs, IList<(int dx, int dy)> extraTables = null)
        {
            if (!IsEmpty(c)) return false;
            foreach (var ch in chairs) if (!IsEmpty(new Cell(c.X + ch.dx, c.Y + ch.dy))) return false;
            if (extraTables != null) foreach (var e in extraTables) if (!IsEmpty(new Cell(c.X + e.dx, c.Y + e.dy))) return false;
            return true;
        }

        /// <summary>테이블 세트 놓기: 테이블 칸과 의자 칸이 모두 비어 있어야 함. chairs = (의자 가구 id, 테이블 기준 dx, dy).</summary>
        public bool PlaceSet(string tableId, Cell c, IList<(string id, int dx, int dy)> chairs, IList<(int dx, int dy)> extraTables = null)
        {
            if (!CanPlaceSet(c, chairs, extraTables)) return false;
            AddTable(c, tableId);
            if (extraTables != null)
                foreach (var e in extraTables)
                {
                    var ec = new Cell(c.X + e.dx, c.Y + e.dy);
                    _tables.Add(ec);
                    _setTables[ec] = c;
                }
            foreach (var ch in chairs)
            {
                var cc = new Cell(c.X + ch.dx, c.Y + ch.dy);
                _furniture[cc] = ch.id;
                _setChairs[cc] = c;
            }
            return true;
        }

        // ---- 벽 장식·테이블 소품 (v3-M5): 바닥 칸을 차지하지 않음

        /// <summary>벽 칸: 왼쪽 벽 (-1, 0..H-1), 오른쪽 벽 (0..W-1, -1). 모서리 (-1,-1)은 없음.</summary>
        public bool IsWallSlot(Cell c) => (SideWalls && c.X == -1 && c.Y >= 0 && c.Y < Height) || (c.Y == -1 && c.X >= 0 && c.X < Width);

        /// <summary>
        /// 새 벽 장식을 걸 수 없는 뒷벽 칸 x (2026-11-07 가구 2차 검토: v4 배경의 큰 창 앞 칸에 액자를 걸면 창틀을 덮음).
        /// IsWallSlot은 그대로(이미 걸린 것 불러오기·고르기), 새로 걸기·옮기기만 CanHang으로 막음.
        /// </summary>
        public HashSet<int> BlockedWallX { get; } = new HashSet<int>();

        /// <summary>벽 장식을 새로 걸 수 있는 칸인지 (벽 칸이면서 막힌 칸이 아님).</summary>
        public bool CanHang(Cell c) => IsWallSlot(c) && !(c.Y == -1 && BlockedWallX.Contains(c.X));

        public string WallAt(Cell c) => _walls.TryGetValue(c, out var id) ? id : null;

        public bool PlaceWall(string id, Cell c)
        {
            if (string.IsNullOrEmpty(id) || !IsWallSlot(c) || _walls.ContainsKey(c)) return false;
            _walls[c] = id;
            return true;
        }

        public string RemoveWall(Cell c)
        {
            var id = WallAt(c);
            if (id != null) _walls.Remove(c);
            return id;
        }

        public bool MoveWall(Cell from, Cell to)
        {
            var id = WallAt(from);
            if (id == null || !IsWallSlot(to) || _walls.ContainsKey(to)) return false;
            _walls.Remove(from);
            _walls[to] = id;
            return true;
        }

        public string TabletopAt(Cell table) => _tabletops.TryGetValue(table, out var id) ? id : null;

        public bool PlaceTabletop(string id, Cell table)
        {
            if (string.IsNullOrEmpty(id) || !IsTable(table) || _tabletops.ContainsKey(table)) return false;
            _tabletops[table] = id;
            return true;
        }

        public string RemoveTabletop(Cell table)
        {
            var id = TabletopAt(table);
            if (id != null) _tabletops.Remove(table);
            return id;
        }

        /// <summary>바닥 가구 + 벽 장식 + 테이블 소품 전부 (분위기·테마·세트·좋아하는 것 계산용). 칸 = 놓인 칸/벽 칸/테이블 칸.</summary>
        public IEnumerable<KeyValuePair<Cell, string>> AllItems()
        {
            foreach (var kv in _furniture) yield return kv;
            foreach (var kv in _walls) yield return kv;
            foreach (var kv in _tabletops) yield return kv;
        }

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public bool IsTable(Cell c) => _tables.Contains(c);

        public string FurnitureAt(Cell c)
        {
            string id;
            return _furniture.TryGetValue(c, out id) ? id : null;
        }

        public bool IsEmpty(Cell c) => InBounds(c) && !IsTable(c) && !_furniture.ContainsKey(c) && !Reserved.Contains(c) && !KeepClear.Contains(c);

        /// <summary>
        /// v6 영업(2026-11-10): 사장님이 머신·픽업대 앞에 서는 칸. 걸을 수는 있지만 가구·테이블·의자는 못 놓음.
        /// 왜: 테이블 세트를 카운터 가까이 놓으면 의자가 이 칸을 막아 머신에 못 가고 그 뒤로 손님을 한 명도 못 받았음 (40판 봇 시뮬).
        /// </summary>
        public HashSet<Cell> KeepClear { get; } = new HashSet<Cell>();

        /// <summary>기구 칸 아래로 내려가며 처음 만나는 카운터가 아닌 칸 (사장님이 서서 일하는 칸). 없으면 null.</summary>
        public Cell? StandCellBelow(Cell station)
        {
            for (int dy = 1; dy <= 3; dy++)
            {
                var c = new Cell(station.X, station.Y + dy);
                if (InBounds(c) && !Reserved.Contains(c)) return c;
            }
            return null;
        }

        /// <summary>v5 영업(2026-11-08): 기구가 놓인 카운터 칸. 가구를 못 놓고 사장님·손님이 못 지나감.</summary>
        public HashSet<Cell> Reserved { get; } = new HashSet<Cell>();

        /// <summary>테이블을 추가한다. 그 칸에 가구가 있으면 그 가구 id를 돌려준다(보관함으로 돌려보내야 함).</summary>
        public string AddTable(Cell c, string tableId = null)
        {
            if (!InBounds(c) || IsTable(c)) return null;
            string displaced = FurnitureAt(c);
            if (displaced != null) { _furniture.Remove(c); _flipped.Remove(c); _turns.Remove(c); }
            _tables.Add(c);
            if (tableId != null) _tableIds[c] = tableId;
            return displaced;
        }

        /// <summary>테이블을 빈 칸으로 옮긴다. 순서(자리 번호)는 그대로.</summary>
        /// <summary>테이블(세트면 의자·옆 테이블까지)을 from → to로 옮길 수 있나. 새 칸들이 비었거나 이 세트가 차지한 칸이어야 함.
        /// 끄는 동안 초록·빨강 표시도 이걸로 (2026-11-16: 테이블 칸만 보고 초록을 띄웠다가 놓으면 의자 칸이 막혀 '못 놓음'이 떴음).</summary>
        public bool CanMoveTable(Cell from, Cell to)
        {
            if (!_tables.Contains(from) || from == to) return false;
            var chairs = SetChairsOf(from);
            var extras = SetExtraTablesOf(from);
            int dx = to.X - from.X, dy = to.Y - from.Y;
            bool Free(Cell c) => InBounds(c) && (IsEmpty(c) || c == from || chairs.Contains(c) || extras.Contains(c));
            if (!Free(to)) return false;
            foreach (var ch in chairs) if (!Free(new Cell(ch.X + dx, ch.Y + dy))) return false;
            foreach (var ex in extras) if (!Free(new Cell(ex.X + dx, ex.Y + dy))) return false;
            return true;
        }

        /// <summary>테이블 하나가 차지한 칸 전부 (테이블 + 세트의 옆 테이블 + 세트 의자). 고르기·끌기 표시용.</summary>
        public List<Cell> TableGroupCells(Cell table)
        {
            var list = new List<Cell> { table };
            list.AddRange(SetExtraTablesOf(table));
            list.AddRange(SetChairsOf(table));
            return list;
        }

        public bool MoveTable(Cell from, Cell to)
        {
            if (!CanMoveTable(from, to)) return false;
            var chairs = SetChairsOf(from);
            var extras = SetExtraTablesOf(from);
            int dx = to.X - from.X, dy = to.Y - from.Y;
            // 더 차지한 테이블 칸 (소품 포함) 먼저 옮김
            var extraTops = new List<string>();
            foreach (var ex in extras) { extraTops.Add(TabletopAt(ex)); _tabletops.Remove(ex); _tables.Remove(ex); _setTables.Remove(ex); }
            var ids = new List<string>();
            foreach (var ch in chairs) { ids.Add(_furniture[ch]); _furniture.Remove(ch); _setChairs.Remove(ch); _flipped.Remove(ch); _turns.Remove(ch); }
            _tables[_tables.IndexOf(from)] = to;   // 더 차지한 칸을 빼서 순서가 바뀌었을 수 있음
            if (_tableIds.TryGetValue(from, out var tid)) { _tableIds.Remove(from); _tableIds[to] = tid; }
            if (_tabletops.TryGetValue(from, out var top)) { _tabletops.Remove(from); _tabletops[to] = top; }   // 소품도 같이
            for (int k = 0; k < chairs.Count; k++)
            {
                var nc = new Cell(chairs[k].X + dx, chairs[k].Y + dy);
                _furniture[nc] = ids[k];
                _setChairs[nc] = to;
            }
            for (int k = 0; k < extras.Count; k++)
            {
                var nc = new Cell(extras[k].X + dx, extras[k].Y + dy);
                _tables.Add(nc);
                _setTables[nc] = to;
                if (extraTops[k] != null) _tabletops[nc] = extraTops[k];
            }
            return true;
        }

        /// <summary>테이블을 치운다. 치운 테이블의 자리 번호(없으면 -1).</summary>
        public int RemoveTable(Cell c)
        {
            int i = _tables.IndexOf(c);
            if (i >= 0) _tables.RemoveAt(i);
            _tabletops.Remove(c);   // 소품은 부르는 쪽(GameSession)이 먼저 보관함으로
            _tableIds.Remove(c);
            foreach (var ch in SetChairsOf(c)) { _furniture.Remove(ch); _setChairs.Remove(ch); _flipped.Remove(ch); _turns.Remove(ch); }   // 세트 의자는 같이 사라짐
            foreach (var ex in SetExtraTablesOf(c)) { _tables.Remove(ex); _setTables.Remove(ex); _tabletops.Remove(ex); }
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
            if (_setChairs.ContainsKey(c)) return null;   // 세트 의자는 따로 못 치움 (테이블째)
            string id = FurnitureAt(c);
            if (id != null) { _furniture.Remove(c); _flipped.Remove(c); _turns.Remove(c); }
            return id;
        }

        public bool Move(Cell from, Cell to)
        {
            string id = FurnitureAt(from);
            if (id == null || !IsEmpty(to) || _setChairs.ContainsKey(from)) return false;
            _furniture.Remove(from);
            _furniture[to] = id;
            if (_flipped.Remove(from)) _flipped.Add(to);   // 뒤집은 채로 옮김
            if (_turns.TryGetValue(from, out var turn)) { _turns.Remove(from); _turns[to] = turn; }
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

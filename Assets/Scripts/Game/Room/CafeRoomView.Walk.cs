using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 바깥 자유 걷기 (2026-11-06, 사용자 "길 아니고 막혀있지 않으면 다 이동 가능하게 해줘"):
    /// 예전엔 사장님이 정원 흙길 점만 따라가다 누른 곳으로 곧장 갔고, 시설을 누르면 걷지 않고 창만 열렸음.
    /// 이제 지도 전체 걷기 격자(export_topdown.walk_grid가 장면 그림 색으로 만든 6px 칸 — 나무·물·울타리·가로등은 막힘)
    /// + 실행 중 막힘(마을 건물·지도 시설·정원 빈터에 놓인 것)으로 A* 길 찾기 → 보이는 직선으로 줄인 길을 걸음.
    /// 막힌 곳을 누르면 가장 가까운 걸을 수 있는 칸으로. 연출만 — 규칙과 무관. 손님은 그대로 정원 길로 다님.
    /// </summary>
    public partial class CafeRoomView
    {
        private bool[] _walkBase;            // true = 걸을 수 있음 (그림에서)
        private bool[] _walkNow;             // 실행 중 막힘까지 더한 것
        private string _walkKey;
        private int _wc, _wr; private float _wCell;

        /// <summary>시설을 눌러 걸어가는 중이면 그 시설 id. 도착하면 ArrivedFacility로 넘김 (GameGui가 창을 엶).</summary>
        private string _walkFacility, _arrivedFacility;

        private bool LoadWalkGrid()
        {
            var cr = CafeRoom;
            if (cr == null || string.IsNullOrEmpty(cr.walkRle) || cr.walkCols <= 0) return false;
            if (_walkKey == cr.key && _walkBase != null) return true;
            _wc = cr.walkCols; _wr = cr.walkRows; _wCell = cr.walkCell;
            _walkBase = new bool[_wc * _wr];
            int i = 0, k = 0; string s = cr.walkRle;
            while (k < s.Length && i < _walkBase.Length)
            {
                bool open = s[k++] == 'o'; int n = 0;
                while (k < s.Length && char.IsDigit(s[k])) n = n * 10 + (s[k++] - '0');
                for (int j = 0; j < n && i < _walkBase.Length; j++) _walkBase[i++] = open;
            }
            _walkNow = new bool[_walkBase.Length];
            _walkKey = cr.key;
            return true;
        }

        private Vector2Int WorldToGrid(Vector2 w)
        {
            var cr = CafeRoom;
            return new Vector2Int(Mathf.FloorToInt((w.x + cr.pivotX) / _wCell), Mathf.FloorToInt((cr.imgH - (w.y + cr.pivotY)) / _wCell));
        }

        private Vector2 GridToWorld(Vector2Int g)
        {
            var cr = CafeRoom;
            return new Vector2(g.x * _wCell + _wCell / 2f - cr.pivotX, cr.imgH - (g.y * _wCell + _wCell / 2f) - cr.pivotY);
        }

        private bool Open(int x, int y) => x >= 0 && y >= 0 && x < _wc && y < _wr && _walkNow[y * _wc + x];

        /// <summary>그림 격자 + 지금 막힌 것(마을 건물·시설·놓인 정원 가구 — 밑동 쪽만)을 합침.</summary>
        private void RefreshWalkNow()
        {
            System.Array.Copy(_walkBase, _walkNow, _walkBase.Length);
            var cr = CafeRoom;
            void BlockFoot(Sprite sp, Vector2 feet, float wFrac = 0.8f, float hFrac = 0.75f)   // 지붕 뒤로 가로지르지 않게 건물 대부분을 막음
            {
                if (sp == null) return;
                var size = sp.bounds.size;
                BlockRect(feet.x - size.x * wFrac / 2f, feet.y - 2f, feet.x + size.x * wFrac / 2f, feet.y + size.y * hFrac);
            }
            if (cr.facilities != null) foreach (var f in cr.facilities) BlockFoot(FurnitureSprite("f_" + f.id, out _), new Vector2(f.x, f.y));
            var projects = S.Config.village?.projects;
            if (cr.village != null && projects != null)
                for (int i = 0; i < cr.village.Count && i < projects.Count; i++) BlockFoot(FurnitureSprite("v_" + projects[i].id, out _), cr.village[i]);
            if (cr.plots != null)
                for (int i = 0; i < cr.plots.Count; i++)
                    if (S.GardenAt(i) != null) BlockRect(cr.plots[i].x - _layout.plotW / 2f, cr.plots[i].y, cr.plots[i].x + _layout.plotW / 2f, cr.plots[i].y + _layout.plotH * 0.7f);
        }

        private void BlockRect(float x0, float y0, float x1, float y1)
        {
            var a = WorldToGrid(new Vector2(x0, y1)); var b = WorldToGrid(new Vector2(x1, y0));   // 격자 y는 아래로 늘어남
            for (int y = Mathf.Max(0, a.y); y <= Mathf.Min(_wr - 1, b.y); y++)
                for (int x = Mathf.Max(0, a.x); x <= Mathf.Min(_wc - 1, b.x); x++) _walkNow[y * _wc + x] = false;
        }

        /// <summary>막힌 칸이면 가장 가까운 걸을 수 있는 칸 (없으면 그대로).</summary>
        private Vector2Int NearestOpen(Vector2Int g)
        {
            if (Open(g.x, g.y)) return g;
            for (int r = 1; r < 40; r++)
            {
                Vector2Int best = g; float bd = float.MaxValue;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r || !Open(g.x + dx, g.y + dy)) continue;
                        float d = dx * dx + dy * dy;
                        if (d < bd) { bd = d; best = new Vector2Int(g.x + dx, g.y + dy); }
                    }
                if (bd < float.MaxValue) return best;
            }
            return g;
        }

        private static readonly Vector2Int[] Dirs8 =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        /// <summary>A* (8방향, 모서리 끼어들기 없음). 찾으면 격자 점 목록(시작 제외).</summary>
        private List<Vector2Int> FindGridPath(Vector2Int s, Vector2Int t)
        {
            int n = _wc * _wr;
            var g = new float[n]; var from = new int[n]; var closed = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; from[i] = -1; }
            int si = s.y * _wc + s.x, ti = t.y * _wc + t.x;
            g[si] = 0f;
            var open = new SortedSet<(float f, int i)>(Comparer<(float f, int i)>.Create((a, b) => a.f != b.f ? a.f.CompareTo(b.f) : a.i.CompareTo(b.i)));
            float H(int i) { int x = i % _wc, y = i / _wc; float dx = Mathf.Abs(x - t.x), dy = Mathf.Abs(y - t.y); return Mathf.Max(dx, dy) + 0.414f * Mathf.Min(dx, dy); }
            open.Add((H(si), si));
            int guard = 0;
            while (open.Count > 0 && guard++ < n * 2)
            {
                var cur = open.Min; open.Remove(cur);
                int ci = cur.i;
                if (closed[ci]) continue;
                closed[ci] = true;
                if (ci == ti) break;
                int cx = ci % _wc, cy = ci / _wc;
                foreach (var d in Dirs8)
                {
                    int nx = cx + d.x, ny = cy + d.y;
                    if (!Open(nx, ny)) continue;
                    if (d.x != 0 && d.y != 0 && (!Open(cx + d.x, cy) || !Open(cx, cy + d.y))) continue;
                    int ni = ny * _wc + nx;
                    float ng = g[ci] + (d.x != 0 && d.y != 0 ? 1.414f : 1f);
                    if (ng >= g[ni]) continue;
                    g[ni] = ng; from[ni] = ci;
                    open.Add((ng + H(ni), ni));
                }
            }
            if (from[ti] < 0 && ti != si) return null;
            var path = new List<Vector2Int>();
            for (int i = ti; i != si && i >= 0; i = from[i]) path.Add(new Vector2Int(i % _wc, i / _wc));
            path.Reverse();
            return path;
        }

        /// <summary>격자 두 점 사이가 다 걸을 수 있는지 (직선, 반 칸씩 확인).</summary>
        private bool LineOpen(Vector2Int a, Vector2Int b)
        {
            int steps = Mathf.CeilToInt(Vector2Int.Distance(a, b) * 2f);
            for (int k = 0; k <= steps; k++)
            {
                float u = steps == 0 ? 0f : k / (float)steps;
                if (!Open(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, u)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, u)))) return false;
            }
            return true;
        }

        /// <summary>바깥에서 from → to 길을 사장님(또는 누구든) 경로에 붙임. 실패하면 false (예전 정원 길 방식으로).</summary>
        private bool AddOutsidePath(Walker a, Vector2 from, Vector2 to)
        {
            if (!LoadWalkGrid()) return false;
            RefreshWalkNow();
            var s = NearestOpen(WorldToGrid(from));
            var t = NearestOpen(WorldToGrid(to));
            if (!Open(s.x, s.y) || !Open(t.x, t.y)) return false;
            var cells = FindGridPath(s, t);
            if (cells == null) return false;
            var anchor = s;                                      // 보이는 동안은 직선으로 (꺾이는 곳만 남김)
            for (int i = 0; i < cells.Count; i++)
            {
                bool last = i == cells.Count - 1;
                if (last || !LineOpen(anchor, cells[i + 1])) { a.Path.Add(GridToWorld(cells[i])); anchor = cells[i]; }
            }
            bool targetOpen = Open(WorldToGrid(to).x, WorldToGrid(to).y);
            if (targetOpen && a.Path.Count > 0) a.Path[a.Path.Count - 1] = to;
            return true;
        }

        /// <summary>바깥에 있는 사장님을 발매트까지 (격자 길, 안 되면 정원 길).</summary>
        private void OwnerBackToMat()
        {
            if (!AddOutsidePath(_owner, _owner.Pos, MatPos + new Vector2(0f, -6f)))
                AddWalkUp(_owner, WalkIndexNear(_owner.Pos.y));
            _owner.Path.Add(MatPos);
        }

        /// <summary>시설을 누름: 사장님이 시설 문 앞까지 걸어가고, 도착하면 GameGui가 창을 엶. 걸어갈 수 없으면 false (바로 열기).</summary>
        public bool WalkOwnerToFacility(string id)
        {
            var cr = CafeRoom;
            if (cr?.facilities == null || _cam == null || !Active || S.EditSpace != CafeSpace.Cafe || _deliveries.Count > 0 || _ownerWait > 0f) return false;
            if (_ownerGarden == 1 || _ownerGarden == 2) return false;
            var spot = cr.facilities.Find(f => f.id == id);
            if (spot == null) return false;
            var door = new Vector2(spot.x, spot.y - 6f);
            _owner.Path.Clear(); _ownerIdle = 0f;
            if (!IsOutside(_owner.Pos)) AddPath(_owner, CellOf(_owner.Pos), EntranceCell, MatPos);
            if (!AddOutsidePath(_owner, IsOutside(_owner.Pos) ? _owner.Pos : MatPos, door)) { _owner.Path.Clear(); return false; }
            _ownerGarden = 4;
            _walkFacility = id;
            _tapMark = door; _tapMarkTime = Time.unscaledTime;
            return true;
        }

        /// <summary>시설에 막 도착했으면 그 id를 한 번 돌려줌 (GameGui가 창을 엶).</summary>
        public bool TakeArrivedFacility(out string id)
        {
            id = _arrivedFacility; _arrivedFacility = null;
            return id != null;
        }
    }
}

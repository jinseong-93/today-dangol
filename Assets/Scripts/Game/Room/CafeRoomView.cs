using System;
using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>Resources/Data/sprite_layout.json (tools/design/export_room.py가 생성).</summary>
    [Serializable]
    public class SpriteLayoutData
    {
        public int cellHalfW = 24;
        public int cellHalfH = 12;
        public float roomPivotX, roomPivotY;
        public float floorOffsetX, floorOffsetY;
        public float guestPivotX = 24, guestPivotY = 1, guestBackOffset = 10;
        public List<FurniturePivot> furniture = new List<FurniturePivot>();
        /// <summary>바닥 크기별 방 그림 기준점 (v3-M4 바닥 확장). 그림 = Sprites/Room/room_bg_{size}.</summary>
        public List<RoomPivot> rooms = new List<RoomPivot>();
    }

    [Serializable]
    public class RoomPivot
    {
        /// <summary>그림 이름 (room_bg_8, room_bg_8_forest, home_bg_basic …).</summary>
        public string key;
        public int size;
        public float pivotX, pivotY;
    }

    [Serializable]
    public class FurniturePivot
    {
        public string id;
        public float x, y;
        public bool flat;
        /// <summary>좌석 가구에 손님이 앉는 높이(그림 픽셀).</summary>
        public float seatLift;
    }

    /// <summary>
    /// 쿼터뷰 카페 방을 월드 스프라이트로 그린다 (기획 v3: 손님이 자유롭게 들어와 의자에 앉고, 결제 후 나감).
    /// 규칙·상태는 GameSession 그대로, 여기는 표현만. 월드 1 = 그림 1픽셀. 칸 (x,y) 중심 = ((x-y)*halfW, -(x+y)*halfH).
    /// 입력은 GameGui가 받아서 TryGuiToCell로 칸을 구한다.
    /// </summary>
    public class CafeRoomView : MonoBehaviour
    {
        private static readonly Color Bg = new Color(0.98f, 0.95f, 0.90f);
        private static readonly Color SelectTint = new Color(1f, 0.85f, 0.2f, 0.65f);
        private static readonly Color HintTint = new Color(0.45f, 0.85f, 0.45f, 0.45f);
        /// <summary>손님을 가리는 앞쪽 가구의 투명도 (쿼터뷰에서 손님이 안 보이지 않게).</summary>
        private static readonly Color SeeThrough = new Color(1f, 1f, 1f, 0.4f);

        private GameController _c;
        private SpriteLayoutData _layout;
        private readonly Dictionary<string, FurniturePivot> _pivots = new Dictionary<string, FurniturePivot>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>();
        private int _used;

        private GameObject _root;
        private SpriteRenderer _bg;
        private Sprite _diamond;
        private Material _material;
        private Camera _cam;
        private Rect _guiRegion;
        private bool _hasRegion;
        private float _ppx = 1f;

        public bool Active { get; set; } = true;
        /// <summary>노란색으로 표시할 칸 (고른 가구·테이블).</summary>
        public Cell? SelectedCell { get; set; }
        /// <summary>초록색으로 표시할 칸 (예: 의자를 놓으면 좌석이 되는 칸).</summary>
        public List<Cell> HighlightCells { get; } = new List<Cell>();
        /// <summary>그림 1픽셀이 화면 몇 픽셀인지 (방을 화면에 맞추므로 정수가 아닐 수 있음).</summary>
        public float PixelScale => _ppx;
        /// <summary>방 그림 크기(픽셀).</summary>
        public Vector2 RoomSize => _bg != null && _bg.sprite != null ? (Vector2)_bg.sprite.bounds.size : new Vector2(392f, 347f);

        private GameSession S => _c.Session;

        private void Start()
        {
            _c = GetComponent<GameController>();
            var asset = Resources.Load<TextAsset>("Data/sprite_layout");
            _layout = asset != null ? JsonUtility.FromJson<SpriteLayoutData>(asset.text) : new SpriteLayoutData();
            if (asset == null) Debug.LogWarning("[오늘의 단골] sprite_layout.json이 없어요. tools/design/export_room.py를 실행하세요.");
            foreach (var p in _layout.furniture) _pivots[p.id] = p;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) _material = new Material(shader);

            _root = new GameObject("CafeRoom");
            _root.transform.SetParent(transform, false);
            _bg = NewRenderer("Room");
            _bg.sortingOrder = -10000;
            LoadRoomBackground();
            _diamond = MakeDiamond(_layout.cellHalfW, _layout.cellHalfH);
        }

        private string _bgKey;

        /// <summary>지금 보는 공간의 방 그림: 카페 = 바닥 크기 + 인테리어, 집 = 집 인테리어 (v3-M4·M5). 바뀌면 카메라가 알아서 맞춤.</summary>
        private string RoomKey()
        {
            if (S.EditSpace == CafeSpace.Home) return "home_bg_" + (S.HomeInterior ?? "basic");
            string it = S.CafeInterior;
            return "room_bg_" + S.Layout.Width + (string.IsNullOrEmpty(it) || it == "basic" ? "" : "_" + it);
        }

        private void LoadRoomBackground()
        {
            string key = RoomKey();
            if (key == _bgKey) return;
            _bgKey = key;
            var tex = Resources.Load<Texture2D>("Sprites/Room/" + key);
            var pv = _layout.rooms != null ? _layout.rooms.Find(r => r.key == key) : null;
            if (tex == null || pv == null)
            {
                Debug.LogWarning($"[오늘의 단골] 방 그림 {key}이(가) 없어요. tools/design/export_room.py를 다시 돌려 주세요.");
                return;
            }
            _bg.sprite = MakeSprite(key, tex, pv.pivotX, pv.pivotY);
            _panX = 0f;   // 방이 바뀌면 가운데부터
        }

        // ---- 확대 + 좌우 끌기 (2026-11-04, 사용자 "카페가 좁아 보임")
        /// <summary>폭에 맞춘 배율보다 최대 이만큼 더 확대 (방이 화면 높이를 채우도록). 넘친 좌우는 끌어서 봄.</summary>
        private const float MaxZoomOverFit = 1.6f;
        private float _panX;   // 월드 단위, 0 = 가운데

        /// <summary>화면에서 손가락으로 끈 만큼(IMGUI 픽셀) 방을 좌우로 옮긴다. 넘친 만큼만.</summary>
        public void Pan(float guiDx)
        {
            if (_ppx <= 0f) return;
            _panX -= guiDx / _ppx;
            _panX = Mathf.Clamp(_panX, -PanLimit, PanLimit);
        }

        private float PanLimit
        {
            get
            {
                if (_bg == null || _bg.sprite == null || _ppx <= 0f) return 0f;
                return Mathf.Max(0f, (_bg.sprite.bounds.size.x * _ppx - _guiRegion.width) / 2f / _ppx);
            }
        }

        /// <summary>끌어서 볼 곳이 있는지 (방이 화면보다 넓음).</summary>
        public bool CanPan => PanLimit > 0.5f;

        /// <summary>방을 그릴 화면 영역 (IMGUI 좌표: 왼쪽 위 기준). GameGui가 매 프레임 알려준다.</summary>
        public void SetRegion(Rect guiRegion)
        {
            _guiRegion = guiRegion;
            _hasRegion = true;
        }

        private void LateUpdate()
        {
            if (_root == null) return;
            _root.SetActive(Active);
            S.ViewDrivesArrival = Active && _hasRegion;   // 방을 그리는 동안은 손님이 실제로 앉을 때 주문 (격자 디버그 화면에선 예전처럼)
            if (!Active || !_hasRegion) return;
            LoadRoomBackground();
            EnsureCamera();
            PlaceCamera();
            _used = 0;
            UpdateActors(Time.unscaledDeltaTime * Mathf.Clamp(_c.Time.Speed, 1f, 8f));
            DrawMarks();
            DrawObjects();
            for (int i = _used; i < _pool.Count; i++) _pool[i].gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- 카메라

        private void EnsureCamera()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Bg;
        }

        private void PlaceCamera()
        {
            if (_bg.sprite == null) return;
            var b = _bg.sprite.bounds;   // 방 그림의 월드 범위 (배경은 원점에 있음)
            // 카페가 메인이라 영역에 꽉 차게 (정수가 아니면 도트 크기가 2·3픽셀로 섞이지만 점 필터라 흐려지지 않음)
            // 높이를 채우게 확대하되(폭 맞춤의 최대 1.6배), 넘친 좌우는 끌어서 봄
            float fit = Mathf.Min(_guiRegion.width / b.size.x, _guiRegion.height / b.size.y);
            _ppx = Mathf.Max(1f, Mathf.Min(_guiRegion.height / b.size.y, fit * MaxZoomOverFit));
            _panX = Mathf.Clamp(_panX, -PanLimit, PanLimit);
            _cam.orthographicSize = Screen.height / (2f * _ppx);
            // 방 중심이 영역 중심에 오도록. 화면 좌표 s = (w - p) * ppx + 화면중심 → p = w - (s - 화면중심) / ppx
            var target = new Vector2(_guiRegion.center.x, Screen.height - _guiRegion.center.y);
            var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Vector2 p = (Vector2)b.center - (target - screenCenter) / _ppx + new Vector2(_panX, 0f);
            p.x = Mathf.Round(p.x * _ppx) / _ppx;
            p.y = Mathf.Round(p.y * _ppx) / _ppx;
            _cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        // ---------------------------------------------------------------- 좌표

        private Vector2 CellCenter(Cell c) =>
            new Vector2((c.X - c.Y) * _layout.cellHalfW, -(c.X + c.Y) * _layout.cellHalfH);

        private Vector2 FloorCenter(Cell c) => CellCenter(c) + new Vector2(_layout.floorOffsetX, _layout.floorOffsetY);

        /// <summary>IMGUI 좌표 → 칸. 바닥 밖이면 false.</summary>
        public bool TryGuiToCell(Vector2 gui, out Cell cell)
        {
            cell = default;
            if (_cam == null || !Active) return false;
            var w = _cam.ScreenToWorldPoint(new Vector3(gui.x, Screen.height - gui.y, 0f));
            float u = (w.x - _layout.floorOffsetX) / _layout.cellHalfW;    // = x - y
            float v = -(w.y - _layout.floorOffsetY) / _layout.cellHalfH;   // = x + y
            cell = new Cell(Mathf.RoundToInt((u + v) / 2f), Mathf.RoundToInt((v - u) / 2f));
            return S.EditLayout.InBounds(cell);
        }

        /// <summary>칸 → IMGUI 사각형 (칸 바닥 마름모를 감싸는 크기).</summary>
        public Rect CellToGuiRect(Cell c)
        {
            if (_cam == null) return new Rect();
            var s = _cam.WorldToScreenPoint(FloorCenter(c));
            float w = _layout.cellHalfW * 2f * _ppx, h = _layout.cellHalfH * 2f * _ppx;
            return new Rect(s.x - w / 2f, Screen.height - s.y - h / 2f, w, h);
        }

        private Vector2 WorldToGui(Vector2 world)
        {
            if (_cam == null) return Vector2.zero;
            var sp = _cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, Screen.height - sp.y);
        }

        // ---------------------------------------------------------------- 그리기

        /// <summary>바닥 표시: 고른 칸(노랑), 놓으면 좋은 칸(초록).</summary>
        private void DrawMarks()
        {
            foreach (var c in HighlightCells)
                if (IsWallCell(c)) PutWallMark(c, -5000, HintTint);
                else Put(_diamond, FloorCenter(c), -9000, HintTint);
            if (SelectedCell.HasValue)
            {
                var c = SelectedCell.Value;
                if (IsWallCell(c)) PutWallMark(c, -4990, SelectTint);
                else Put(_diamond, FloorCenter(c), -8000, SelectTint);
            }
        }

        // ---------------------------------------------------------------- 벽 장식 칸 (v3-M5)
        // 왼쪽 벽 칸 (-1, i) = 바닥 칸 (0, i)의 뒤-왼쪽 모서리 위 벽면, 오른쪽 벽 칸 (i, -1) = 칸 (i, 0)의 뒤-오른쪽 모서리 위.
        private const float WallMarkLow = 46f, WallMarkHigh = 100f;   // 벽 장식이 걸리는 높이(그림 픽셀, 대략 복셀 z 16~33)
        private Sprite _wallMarkL, _wallMarkR;

        private static bool IsWallCell(Cell c) => c.X == -1 || c.Y == -1;

        /// <summary>벽 칸 → 그 벽 장식을 그리는 기준 바닥 칸.</summary>
        private static Cell WallAnchor(Cell slot) => slot.X == -1 ? new Cell(0, slot.Y) : new Cell(slot.X, 0);

        private void PutWallMark(Cell slot, int order, Color tint)
        {
            bool left = slot.X == -1;
            if (left && _wallMarkL == null) _wallMarkL = MakeWallMark(true);
            if (!left && _wallMarkR == null) _wallMarkR = MakeWallMark(false);
            var pos = CellCenter(WallAnchor(slot)) + (left ? new Vector2(-_layout.cellHalfW, 0f) : Vector2.zero);
            Put(left ? _wallMarkL : _wallMarkR, pos, order, tint);
        }

        /// <summary>벽면 평행사변형 (왼쪽 벽: 아래 가장자리가 오른쪽 위로, 오른쪽 벽: 오른쪽 아래로). 기준점 = 왼쪽 아래.</summary>
        private Sprite MakeWallMark(bool left)
        {
            int w = _layout.cellHalfW, h = _layout.cellHalfH + (int)WallMarkHigh;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float edge = left ? 0.5f * (x + 0.5f) : _layout.cellHalfH - 0.5f * (x + 0.5f);
                    float d = y - edge;
                    bool inside = d >= WallMarkLow && d <= WallMarkHigh;
                    bool border = inside && (d < WallMarkLow + 1.5f || d > WallMarkHigh - 1.5f || x == 0 || x == w - 1);
                    px[y * w + x] = inside ? new Color32(255, 255, 255, (byte)(border ? 230 : 90)) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>화면 점 → 벽 칸 (벽면 위쪽이면). 바닥 칸 판정이 실패했을 때 GameGui가 씀.</summary>
        public bool TryGuiToWall(Vector2 gui, out Cell slot)
        {
            slot = default;
            if (_cam == null || !Active) return false;
            var w = (Vector2)_cam.ScreenToWorldPoint(new Vector3(gui.x, Screen.height - gui.y, 0f));
            var L = S.EditLayout;
            float hw = _layout.cellHalfW, hh = _layout.cellHalfH;
            if (w.x <= 0f)
            {
                int i = Mathf.FloorToInt(-w.x / hw);
                var rel = w - CellCenter(new Cell(0, i));
                float d = rel.y - (rel.x + hw) * hh / hw;   // 벽 아래 가장자리 (-hw,0)→(0,hh) 위로 얼마나
                slot = new Cell(-1, i);
                if (d >= 0f && d <= WallMarkHigh + 20f && L.IsWallSlot(slot)) return true;
            }
            if (w.x >= 0f)
            {
                int i = Mathf.FloorToInt(w.x / hw);
                var rel = w - CellCenter(new Cell(i, 0));
                float d = rel.y - (hh - rel.x * hh / hw);   // 벽 아래 가장자리 (0,hh)→(hw,0) 위로 얼마나
                slot = new Cell(i, -1);
                if (d >= 0f && d <= WallMarkHigh + 20f && L.IsWallSlot(slot)) return true;
            }
            return false;
        }

        private readonly List<(Rect body, int depth)> _guestBodies = new List<(Rect, int)>();

        private void DrawObjects()
        {
            // 손님 얼굴 영역과 깊이를 먼저 모은다 → 얼굴을 가리는 앞쪽 '키 큰' 가구만 반투명 (2026-11-04)
            _guestBodies.Clear();
            foreach (var a in _actors) _guestBodies.Add((GuestFace(a.Pos), ActorDepth(a)));

            bool home = S.EditSpace == CafeSpace.Home;
            if (home) _guestBodies.Clear();   // 집에는 카페 손님이 안 보임
            var L = S.EditLayout;
            foreach (var kv in L.Furniture)
            {
                var sp = FurnitureSprite(ChairFacingId(L, kv.Key, kv.Value), out bool flat);
                if (sp == null) continue;
                int depth = kv.Key.X + kv.Key.Y;
                var pos = CellCenter(kv.Key);
                // 의자·스툴 같은 낮은 좌석은 흐리게 하지 않음 (손님 다리가 가려지는 건 자연스러움)
                bool low = S.Db.GetFurniture(kv.Value)?.IsSeat ?? false;
                var tint = !flat && !low && CoversGuest(sp, pos, depth) ? SeeThrough : Color.white;
                Put(sp, pos, flat ? -7000 + depth : depth * 10, tint, null, L.IsFlipped(kv.Key));
            }

            var tableSprite = FurnitureSprite(S.TableId, out _);
            foreach (var t in L.Tables)
            {
                if (tableSprite == null) break;
                int depth = t.X + t.Y;
                var pos = CellCenter(t);
                // 테이블은 낮아서 흐리게 하지 않음: 뒤에 앉은 손님은 '테이블 뒤에 앉은' 모습 그대로
                Put(tableSprite, pos, depth * 10 + 2, Color.white);
                // 테이블 위 소품 (v3-M5): 상판 위, 테이블 바로 앞 순서
                var top = L.TabletopAt(t);
                var topSprite = top != null ? FurnitureSprite(top, out _) : null;
                if (topSprite != null) Put(topSprite, pos, depth * 10 + 3, Color.white);
            }

            // 벽 장식 (v3-M5): 벽면이라 늘 바닥 가구보다 뒤 (러그보다는 앞)
            foreach (var kv in L.Walls)
            {
                bool left = kv.Key.X == -1;
                var sp = FurnitureSprite(kv.Value + (left ? "_L" : "_R"), out _);
                if (sp == null) continue;
                Put(sp, CellCenter(WallAnchor(kv.Key)), -6000 + (left ? kv.Key.Y : kv.Key.X), Color.white);
            }

            if (home) { DrawHomeVisitor(); return; }
            foreach (var a in _actors) DrawActor(a);
        }

        /// <summary>집에 놀러 온 단짝: 그 칸(의자면 앉은 높이)에 서서 까딱 (v3-M5).</summary>
        private void DrawHomeVisitor()
        {
            var v = S.Visitor;
            if (v == null) return;
            var g = GuestSprite(v.Guest.id);
            if (g == null) return;
            float fade = Mathf.Clamp01(v.Remaining / 0.6f);
            Put(g, SitPosHome(v.Cell) + new Vector2(0f, Bob(v.Cell.X * 7 + v.Cell.Y, 1.2f)), (v.Cell.X + v.Cell.Y) * 10 + 5, new Color(1f, 1f, 1f, fade));
        }

        private Vector2 SitPosHome(Cell c)
        {
            var id = S.Home.FurnitureAt(c);
            float lift = id != null && _pivots.TryGetValue(id, out var pv) ? pv.seatLift : 0f;
            return CellCenter(c) + new Vector2(0f, lift);
        }

        /// <summary>집에 놀러 온 단짝의 머리 위 (IMGUI). 없으면 false.</summary>
        public bool TryGetVisitorHeadGui(out Vector2 gui)
        {
            gui = default;
            if (S.Visitor == null || S.EditSpace != CafeSpace.Home) return false;
            gui = WorldToGui(SitPosHome(S.Visitor.Cell) + new Vector2(0f, 46f));
            return true;
        }

        /// <summary>
        /// 기본 의자는 붙은 테이블 쪽을 바라보는 그림으로 (2026-11-04): 세트 의자는 자기 테이블, 따로 놓은 의자는 상하좌우 첫 테이블.
        /// 그림: basic_chair_px(+x를 봄)·py·mx·my (export_room.py). 테이블이 없으면 원래 그림.
        /// </summary>
        private static string ChairFacingId(CafeLayout L, Cell c, string id)
        {
            if (id != "basic_chair") return id;
            Cell? t = L.SetTableOf(c);
            if (!t.HasValue)
                foreach (var n in new[] { new Cell(c.X + 1, c.Y), new Cell(c.X, c.Y + 1), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y - 1) })
                    if (L.IsTable(n)) { t = n; break; }
            if (!t.HasValue) return id;
            int dx = t.Value.X - c.X, dy = t.Value.Y - c.Y;
            return id + (dx > 0 ? "_px" : dx < 0 ? "_mx" : dy > 0 ? "_py" : "_my");
        }

        /// <summary>
        /// 48px 손님 그림에서 얼굴 부분. 예전엔 몸통 전체(발 위 6~44px)로 판정해서, 테이블 뒤에 앉은 손님이 있으면
        /// 그 테이블이 늘 흐려졌음 → 얼굴(발 위 22~44px)만 보고, 키 큰 장식만 흐리게.
        /// </summary>
        private static Rect GuestFace(Vector2 feet) => new Rect(feet.x - 13f, feet.y + 22f, 26f, 22f);

        /// <summary>이 가구가 자기보다 뒤(깊이가 작은)에 있는 손님의 얼굴과 겹치면 true.</summary>
        private bool CoversGuest(Sprite sp, Vector2 pos, int depth)
        {
            var b = sp.bounds;
            var r = new Rect(pos.x + b.min.x, pos.y + b.min.y, b.size.x, b.size.y);
            foreach (var g in _guestBodies)
                if (depth > g.depth && r.Overlaps(g.body)) return true;
            return false;
        }

        // ---------------------------------------------------------------- 손님 이동 (화면 연출만, 규칙과 무관)
        // 손님은 바깥 → 입구 발매트 → (가구·테이블을 피해) 의자, 결제 후 의자 → 발매트 → 바깥(페이드).

        private class Actor
        {
            public Visit Visit;
            public string GuestId;
            public Vector2 Pos;                                   // 발 위치 (월드)
            public readonly List<Vector2> Path = new List<Vector2>();
            public Cell Seat;
            public bool HasGoal;                                  // 의자로 가는 길을 정했는지
            public bool Leaving;
            public float Alpha = 1f;
            public float Traveled;                                // 폴짝 박자 계산용 누적 거리
            public bool Arrived;                                  // 의자에 도착해 규칙에 알렸는지 (그때 주문)
        }

        private const float WalkSpeed = 72f;                       // 그림 픽셀/초 (칸 하나 ≈ 27px)
        private const float HopLength = 26.8f;                     // 폴짝 한 번 = 칸 하나
        private const float HopHeight = 5f;
        private readonly List<Actor> _actors = new List<Actor>();

        /// <summary>입구 발매트 칸: 방 앞쪽 모서리 바로 바깥 (입구 데크).</summary>
        private Cell EntranceCell => new Cell(S.Layout.Width, S.Layout.Height);
        private Vector2 MatPos => CellCenter(EntranceCell);
        private Vector2 OutsidePos => CellCenter(new Cell(EntranceCell.X + 1, EntranceCell.Y + 1));

        private Actor FindActor(Visit v)
        {
            foreach (var a in _actors) if (a.Visit == v) return a;
            return null;
        }

        private float SeatLift(Cell seat)
        {
            var id = S.Layout.FurnitureAt(seat);
            return id != null && _pivots.TryGetValue(id, out var pv) ? pv.seatLift : 0f;
        }

        private Vector2 SitPos(Cell seat) => CellCenter(seat) + new Vector2(0f, SeatLift(seat));

        private bool IsPresent(Visit v)
        {
            foreach (var x in S.Visits) if (x == v) return true;
            return false;
        }

        private void UpdateActors(float dt)
        {
            // 1) 새 손님은 바깥에서 나타나 발매트를 지나 자기 의자로
            foreach (var v in S.Visits)
            {
                if (FindActor(v) != null) continue;
                var a = new Actor { Visit = v, GuestId = v.Guest.id, Pos = OutsidePos, Alpha = 0f, Seat = v.Seat, HasGoal = true };
                a.Path.Add(MatPos);
                AddPath(a, EntranceCell, a.Seat, SitPos(a.Seat));
                _actors.Add(a);
            }

            // 2) 결제를 마친 손님은 발매트를 지나 밖으로
            foreach (var a in _actors)
            {
                if (a.Leaving || IsPresent(a.Visit)) continue;
                a.Leaving = true;
                var from = IsAt(a, SitPos(a.Seat)) ? a.Seat : CellOf(a);
                a.Path.Clear();
                AddPath(a, from, EntranceCell, MatPos);
                a.Path.Add(OutsidePos);
            }

            // 3) 길을 따라 이동, 나타나기·사라지기
            for (int k = _actors.Count - 1; k >= 0; k--)
            {
                var a = _actors[k];
                float dist = WalkSpeed * dt;
                while (dist > 0f && a.Path.Count > 0)
                {
                    var d = a.Path[0] - a.Pos;
                    float m = d.magnitude;
                    if (m <= dist) { a.Pos = a.Path[0]; a.Path.RemoveAt(0); dist -= m; a.Traveled += m; }
                    else { a.Pos += d / m * dist; a.Traveled += dist; dist = 0f; }
                }
                if (a.Leaving)
                {
                    if (a.Path.Count <= 1) a.Alpha = Mathf.MoveTowards(a.Alpha, 0f, dt * 2.5f);   // 데크에서 밖으로 나가며 사라짐
                    if (a.Path.Count == 0 && a.Alpha <= 0f) _actors.RemoveAt(k);
                }
                else
                {
                    a.Alpha = Mathf.MoveTowards(a.Alpha, 1f, dt * 4f);
                    // 의자에 앉은 순간 규칙에 알림 → 그때 주문표가 생김
                    if (!a.Arrived && a.HasGoal && a.Path.Count == 0) { a.Arrived = true; S.MarkArrived(a.Visit); }
                }
            }
        }

        private static bool IsAt(Actor a, Vector2 p) => (a.Pos - p).sqrMagnitude < 0.5f;

        /// <summary>월드 위치 → 가장 가까운 칸 (칸 중심 기준).</summary>
        private Cell CellOf(Actor a)
        {
            float u = a.Pos.x / _layout.cellHalfW, v = -a.Pos.y / _layout.cellHalfH;
            return new Cell(Mathf.RoundToInt((u + v) / 2f), Mathf.RoundToInt((v - u) / 2f));
        }

        /// <summary>from → to 길을 찾아 이어 붙인다. 마지막은 칸 중심 대신 실제 도착점(의자 위·발매트).</summary>
        private void AddPath(Actor a, Cell from, Cell to, Vector2 finalPos)
        {
            var cells = GridPath.Find(from, to, Walkable);
            if (cells != null && cells.Count > 0)
            {
                foreach (var c in cells) a.Path.Add(CellCenter(c));
                a.Path[a.Path.Count - 1] = finalPos;
            }
            else a.Path.Add(finalPos);   // 같은 칸이거나 길이 막혔으면 바로 도착점으로
        }

        /// <summary>입구 데크 칸 (export_room.py의 LANDING과 같은 모양).</summary>
        private bool IsLanding(Cell c)
        {
            int w = S.Layout.Width, h = S.Layout.Height;
            return (c.X == w && c.Y >= h - 2 && c.Y <= h) || (c.Y == h && c.X >= w - 2 && c.X <= w);
        }

        /// <summary>걸어갈 수 있는 칸: 빈 바닥 또는 러그, 그리고 입구 데크. 가구·테이블 칸은 돌아간다.</summary>
        private bool Walkable(Cell c)
        {
            if (IsLanding(c)) return true;
            if (!S.Layout.InBounds(c) || S.Layout.IsTable(c)) return false;
            var f = S.Layout.FurnitureAt(c);
            return f == null || (_pivots.TryGetValue(f, out var pv) && pv.flat);
        }

        private bool IsSettled(Actor a) => !a.Leaving && a.HasGoal && a.Path.Count == 0;

        private int ActorDepth(Actor a)
        {
            if (!a.Leaving && a.Path.Count <= 1) return a.Seat.X + a.Seat.Y;   // (집을 볼 땐 안 그림)   // 의자에 앉는 중·앉음
            return Mathf.FloorToInt(-a.Pos.y / _layout.cellHalfH + 0.5f);
        }

        private void DrawActor(Actor a)
        {
            var g = GuestSprite(a.GuestId);
            if (g == null || a.Alpha <= 0f) return;
            bool moving = a.Path.Count > 0;
            float phase = (a.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            var scale = moving && phase < 0.12f ? new Vector2(1.08f, 0.9f) : Vector2.one;   // 착지 순간 살짝 납작
            if (!moving && IsSettled(a) && a.Visit.Phase == VisitPhase.Eating) lift = Bob(a.Visit.Id, 1.6f);
            int order = ActorDepth(a) * 10 + 5;   // 같은 칸의 의자(×10) 위, 앞 칸 가구·테이블보다 뒤
            var tint = Color.white;
            tint.a = a.Alpha;
            Put(g, a.Pos + new Vector2(0f, lift), order, tint, scale);
        }

        /// <summary>까딱임: 초당 speed번 0↔1픽셀. 손님마다 박자를 어긋나게.</summary>
        private static float Bob(int seed, float speed) =>
            Mathf.FloorToInt(Time.time * speed + seed * 0.37f) % 2 == 0 ? 0f : 1f;

        // ---------------------------------------------------------------- GameGui가 쓰는 것

        /// <summary>손님이 의자에 도착해 앉았는지 (말풍선은 앉은 뒤에).</summary>
        public bool IsVisitSettled(Visit v)
        {
            var a = v != null ? FindActor(v) : null;
            return a != null && IsSettled(a);
        }

        /// <summary>손님 머리 바로 위 (말풍선 꼬리 끝).</summary>
        public Vector2 GuiAboveVisit(Visit v)
        {
            var a = FindActor(v);
            var feet = a != null ? a.Pos : SitPos(v.Seat);
            return WorldToGui(feet + new Vector2(0f, 46f));
        }

        /// <summary>그 의자에서 막 떠난 손님의 머리 위 (결제 말풍선이 따라가게). 없으면 false.</summary>
        public bool TryGetLeavingHeadGui(Cell seat, out Vector2 gui)
        {
            foreach (var a in _actors)
            {
                if (!a.Leaving || a.Seat != seat) continue;
                gui = WorldToGui(a.Pos + new Vector2(0f, 46f));
                return true;
            }
            gui = default;
            return false;
        }

        // ---------------------------------------------------------------- 스프라이트

        private void Put(Sprite sprite, Vector2 pos, int order, Color tint, Vector2? scale = null, bool flipX = false)
        {
            SpriteRenderer r;
            if (_used < _pool.Count) r = _pool[_used];
            else { r = NewRenderer("Obj"); _pool.Add(r); }
            _used++;
            r.gameObject.SetActive(true);
            r.sprite = sprite;
            r.flipX = flipX;   // 기준점(칸 중심)을 축으로 좌우 뒤집기 (v3-M5)
            r.color = tint;
            r.sortingOrder = order;
            r.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            var sc = scale ?? Vector2.one;
            r.transform.localScale = new Vector3(sc.x, sc.y, 1f);
        }

        private SpriteRenderer NewRenderer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            if (_material != null) r.sharedMaterial = _material;
            return r;
        }

        private Sprite FurnitureSprite(string id, out bool flat)
        {
            flat = _pivots.TryGetValue(id, out var pv) && pv.flat;
            if (_sprites.TryGetValue("f:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Furniture/" + id);
            s = tex == null ? null
                : pv != null ? MakeSprite("f:" + id, tex, pv.x, pv.y)
                : MakeSprite("f:" + id, tex, tex.width / 2f, 0f);
            _sprites["f:" + id] = s;
            return s;
        }

        private Sprite GuestSprite(string id)
        {
            if (_sprites.TryGetValue("g:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Guests/" + id);
            s = tex == null ? null : MakeSprite("g:" + id, tex, _layout.guestPivotX, _layout.guestPivotY);
            _sprites["g:" + id] = s;
            return s;
        }

        private Sprite MakeSprite(string key, Texture2D tex, float pivotPxX, float pivotPxY)
        {
            tex.filterMode = FilterMode.Point;
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(pivotPxX / tex.width, pivotPxY / tex.height), 1f, 0, SpriteMeshType.FullRect);
            s.name = key;
            _sprites[key] = s;
            return s;
        }

        /// <summary>칸 바닥 마름모 (선택·추천 칸 표시용). 흰색으로 만들고 색은 SpriteRenderer.color로 입힌다.</summary>
        private static Sprite MakeDiamond(int halfW, int halfH)
        {
            int w = halfW * 2, h = halfH * 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - halfW) / halfW, dy = Mathf.Abs(y + 0.5f - halfH) / halfH;
                px[y * w + x] = dx + dy <= 1f ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }
    }
}

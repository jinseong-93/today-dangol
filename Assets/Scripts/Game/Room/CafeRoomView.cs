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
    }

    [Serializable]
    public class FurniturePivot
    {
        public string id;
        public float x, y;
        public bool flat;
    }

    /// <summary>
    /// 쿼터뷰 카페 방을 월드 스프라이트로 그린다 (규칙·상태는 GameSession 그대로, 여기는 표현만).
    /// 단위: 월드 1 = 그림 1픽셀. 칸 (x,y) 중심 = ((x-y)*halfW, -(x+y)*halfH). 카메라는 정수 배율로 맞춰 도트가 고르게 보이게 한다.
    /// 입력은 GameGui가 받아서 TryGuiToCell로 칸을 구한다.
    /// </summary>
    public class CafeRoomView : MonoBehaviour
    {
        private static readonly Color Bg = new Color(0.98f, 0.95f, 0.90f);
        private static readonly Color[] SeatTints =
        {
            new Color(0.95f, 0.55f, 0.35f, 0.30f), new Color(0.35f, 0.60f, 0.95f, 0.30f),
            new Color(0.40f, 0.80f, 0.45f, 0.30f), new Color(0.80f, 0.45f, 0.85f, 0.30f)
        };
        private static readonly Color SelectTint = new Color(1f, 0.85f, 0.2f, 0.65f);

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

        /// <summary>true면 방을 그린다. false면 숨김(격자 디버그 화면).</summary>
        public bool Active { get; set; } = true;
        /// <summary>노란색으로 표시할 칸 (선택한 가구).</summary>
        public Cell? SelectedCell { get; set; }
        /// <summary>true면 빈 테이블을 노란색으로 표시 (대기 손님을 고른 상태).</summary>
        public bool HighlightFreeSeats { get; set; }
        /// <summary>대기 손님을 고른 상태 (입구 손님을 살짝 강조).</summary>
        public bool WaitingSelected { get; set; }
        /// <summary>v2: 자리 범위(3×3)는 가구·테이블을 놓거나 옮길 때만 보인다.</summary>
        public bool ShowZones { get; set; }
        /// <summary>고른 테이블 → 그 테이블의 범위를 진하게.</summary>
        public Cell? FocusTable { get; set; }
        /// <summary>그림 1픽셀이 화면 몇 픽셀인지 (방을 화면 폭에 맞추므로 정수가 아닐 수 있음).</summary>
        public float PixelScale => _ppx;
        /// <summary>방 그림 크기(픽셀). 화면 배치에서 영역 높이를 정할 때 쓴다.</summary>
        public Vector2 RoomSize => _bg != null && _bg.sprite != null ? (Vector2)_bg.sprite.bounds.size : new Vector2(392f, 260f);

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
            var bgTex = Resources.Load<Texture2D>("Sprites/Room/room_bg");
            if (bgTex != null) _bg.sprite = MakeSprite("room", bgTex, _layout.roomPivotX, _layout.roomPivotY);
            _bg.sortingOrder = -10000;
            _diamond = MakeDiamond(_layout.cellHalfW, _layout.cellHalfH);

            if (S.Layout.Width != 8 || S.Layout.Height != 8)
                Debug.LogWarning("[오늘의 단골] 방 배경은 8×8 격자 기준이에요. config.json 격자 크기가 바뀌면 export_room.py도 바꿔야 해요.");
        }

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
            if (!Active || !_hasRegion) return;
            EnsureCamera();
            PlaceCamera();
            _used = 0;
            UpdateActors(Time.unscaledDeltaTime * Mathf.Clamp(_c.Time.Speed, 1f, 8f));
            DrawZones();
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
            // 카페가 메인이라 영역에 꽉 차게 (정수 배율로 묶으면 1080 폭에서 2배에 그쳐 너무 작았음).
            // 정수가 아니면 도트 크기가 2·3픽셀로 살짝 섞이지만, 점 필터라 흐려지지는 않는다.
            _ppx = Mathf.Max(1f, Mathf.Min(_guiRegion.width / b.size.x, _guiRegion.height / b.size.y));
            _cam.orthographicSize = Screen.height / (2f * _ppx);

            // 방 중심이 영역 중심에 오도록. 화면 좌표 s = (w - p) * ppx + 화면중심 → p = w - (s - 화면중심) / ppx
            var target = new Vector2(_guiRegion.center.x, Screen.height - _guiRegion.center.y);
            var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Vector2 p = (Vector2)b.center - (target - screenCenter) / _ppx;
            // 화면 픽셀에 딱 맞도록 1/ppx 단위로 맞춤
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
            return S.Layout.InBounds(cell);
        }

        /// <summary>칸 → IMGUI 사각형 (말풍선 등 화면 위 표시용). 칸 바닥 마름모를 감싸는 크기.</summary>
        public Rect CellToGuiRect(Cell c)
        {
            if (_cam == null) return new Rect();
            var s = _cam.WorldToScreenPoint(FloorCenter(c));
            float w = _layout.cellHalfW * 2f * _ppx, h = _layout.cellHalfH * 2f * _ppx;
            return new Rect(s.x - w / 2f, Screen.height - s.y - h / 2f, w, h);
        }

        // ---------------------------------------------------------------- 그리기

        private void DrawZones()
        {
            var tables = S.Layout.Tables;
            int r = S.Layout.ZoneRadius;
            if (ShowZones)
            {
                for (int i = 0; i < tables.Count; i++)
                {
                    bool focus = FocusTable.HasValue && FocusTable.Value == tables[i];
                    var tint = SeatTints[i % SeatTints.Length];
                    if (!focus && FocusTable.HasValue) tint.a *= 0.35f;   // 고른 테이블만 또렷하게
                    for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        var c = new Cell(tables[i].X + dx, tables[i].Y + dy);
                        if (S.Layout.InBounds(c)) Put(_diamond, FloorCenter(c), -9000 + i, tint);
                    }
                }
            }
            if (SelectedCell.HasValue) Put(_diamond, FloorCenter(SelectedCell.Value), -8000, SelectTint);
            if (HighlightFreeSeats)
            {
                for (int i = 0; i < tables.Count; i++)
                    if (S.Seats[i] == null) Put(_diamond, FloorCenter(tables[i]), -8000, SelectTint);
            }
        }

        /// <summary>손님을 가리는 앞쪽 가구의 투명도 (쿼터뷰에서 손님이 안 보이면 퍼즐을 못 하므로).</summary>
        private static readonly Color SeeThrough = new Color(1f, 1f, 1f, 0.4f);
        private readonly List<(Rect body, int depth)> _guestBodies = new List<(Rect, int)>();

        private void DrawObjects()
        {
            // 손님 몸통 영역(머리~몸, 월드 좌표)과 깊이를 먼저 모은다 → 앞쪽 가구 반투명 판정
            _guestBodies.Clear();
            foreach (var a in _actors) _guestBodies.Add((GuestBody(a.Pos), ActorDepth(a)));

            foreach (var kv in S.Layout.Furniture)
            {
                var sp = FurnitureSprite(kv.Value, out bool flat);
                if (sp == null) continue;
                int depth = kv.Key.X + kv.Key.Y;
                var pos = CellCenter(kv.Key);
                var tint = !flat && CoversGuest(sp, pos, depth) ? SeeThrough : Color.white;
                Put(sp, pos, flat ? -7000 + depth : depth * 10, tint);
            }

            var tables = S.Layout.Tables;
            var tableSprite = FurnitureSprite("table", out _);
            for (int i = 0; i < tables.Count; i++)
            {
                int depth = tables[i].X + tables[i].Y;
                if (tableSprite != null) Put(tableSprite, CellCenter(tables[i]), depth * 10 + 2, Color.white);
            }

            foreach (var a in _actors) DrawActor(a);
        }

        // ---------------------------------------------------------------- 손님 이동 (화면 연출만, 규칙과 무관)
        // 규칙상 손님은 즉시 앉고 즉시 떠나지만, 화면에서는 입구 ↔ 테이블을 가구를 피해 폴짝폴짝 걸어간다.

        private class Actor
        {
            public Visit Visit;
            public string GuestId;
            public Vector2 Pos;                                   // 발 위치 (월드)
            public readonly List<Vector2> Path = new List<Vector2>();
            public int Goal = GoalNone;                           // 지금 길이 향하는 곳: 자리 번호 / 입구 / 나감
            public Cell Table;                                    // 앉았던(앉을) 테이블
            public bool Leaving;
            public float Alpha = 1f;
            public float Traveled;                                // 폴짝 박자 계산용 누적 거리
        }

        private const int GoalNone = -10, GoalMat = -1, GoalOut = -2;
        private const float WalkSpeed = 72f;                       // 그림 픽셀/초 (칸 하나 ≈ 27px → 초당 약 2.7칸)
        private const float HopLength = 26.8f;                     // 폴짝 한 번 = 칸 하나
        private const float HopHeight = 5f;
        private readonly List<Actor> _actors = new List<Actor>();

        private Actor FindActor(Visit v)
        {
            foreach (var a in _actors) if (a.Visit == v) return a;
            return null;
        }

        private Vector2 SitPos(Cell table) => CellCenter(table) + new Vector2(0f, _layout.guestBackOffset);
        private Vector2 MatPos => CellCenter(EntranceCell);
        private Vector2 OutsidePos => CellCenter(new Cell(EntranceCell.X + 1, EntranceCell.Y + 1));

        private void UpdateActors(float dt)
        {
            // 1) 지금 손님들에게 Actor가 없으면 만든다
            if (S.Waiting != null && FindActor(S.Waiting) == null)
                _actors.Add(new Actor { Visit = S.Waiting, GuestId = S.Waiting.Guest.id, Pos = OutsidePos, Alpha = 0f });   // 밖에서 들어옴
            for (int i = 0; i < S.Seats.Length; i++)
            {
                var v = S.Seats[i];
                if (v == null || FindActor(v) != null) continue;
                // 저장에서 불러온 경우처럼 걸어온 적 없는 손님은 바로 자리에
                _actors.Add(new Actor { Visit = v, GuestId = v.Guest.id, Pos = SitPos(S.Layout.Tables[i]), Goal = i, Table = S.Layout.Tables[i] });
            }

            // 2) 손님 상태에 맞춰 목적지를 정하고, 바뀌었으면 길을 다시 찾는다
            foreach (var a in _actors)
            {
                int goal = a.Leaving ? GoalOut : GoalOfVisit(a.Visit);
                if (goal == GoalOut && !a.Leaving) a.Leaving = true;   // 식사를 마치고 떠남
                if (goal == a.Goal) continue;
                if (goal >= 0 && a.Goal >= 0 && S.Layout.Tables[goal] == a.Table) { a.Goal = goal; continue; }   // 다른 테이블을 보관해 자리 번호만 바뀜
                a.Goal = goal;
                if (goal >= 0) { a.Table = S.Layout.Tables[goal]; SetPath(a, CellOf(a), a.Table, SitPos(a.Table)); }
                else if (goal == GoalMat) SetPath(a, EntranceCell, EntranceCell, MatPos);
                else
                {
                    var from = a.Path.Count == 0 && a.Table != default(Cell) && SeatOfTable(a.Table) >= 0 ? a.Table : CellOf(a);
                    SetPath(a, from, EntranceCell, MatPos);
                    a.Path.Add(OutsidePos);
                }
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
                else a.Alpha = Mathf.MoveTowards(a.Alpha, 1f, dt * 4f);
            }
        }

        /// <summary>손님(방문)이 지금 있어야 할 곳: 대기 중이면 입구, 앉았으면 자리 번호, 둘 다 아니면 떠남.</summary>
        private int GoalOfVisit(Visit v)
        {
            if (v == S.Waiting) return GoalMat;
            for (int i = 0; i < S.Seats.Length; i++) if (S.Seats[i] == v) return i;
            return GoalOut;
        }

        private int SeatOfTable(Cell t)
        {
            var tables = S.Layout.Tables;
            for (int i = 0; i < tables.Count; i++) if (tables[i] == t) return i;
            return -1;
        }

        /// <summary>월드 위치 → 가장 가까운 칸 (칸 중심 기준).</summary>
        private Cell CellOf(Actor a)
        {
            float u = a.Pos.x / _layout.cellHalfW, v = -a.Pos.y / _layout.cellHalfH;
            return new Cell(Mathf.RoundToInt((u + v) / 2f), Mathf.RoundToInt((v - u) / 2f));
        }

        private void SetPath(Actor a, Cell from, Cell to, Vector2 finalPos)
        {
            a.Path.Clear();
            // 아직 밖에서 걸어 들어오는 중(바닥·데크 밖)이면 먼저 발매트로 온 다음 출발
            if (!S.Layout.InBounds(from) && !IsLanding(from))
            {
                a.Path.Add(MatPos);
                from = EntranceCell;
            }
            var cells = GridPath.Find(from, to, Walkable);
            if (cells != null) foreach (var c in cells) a.Path.Add(CellCenter(c));
            // 마지막은 칸 중심 대신 실제 도착점 (테이블 뒤 앉는 자리 / 발매트)
            if (cells != null && cells.Count > 0) a.Path[a.Path.Count - 1] = finalPos;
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
            if (!S.Layout.InBounds(c) || SeatOfTable(c) >= 0) return false;
            var f = S.Layout.FurnitureAt(c);
            return f == null || (_pivots.TryGetValue(f, out var pv) && pv.flat);
        }

        private bool IsSettled(Actor a) => !a.Leaving && a.Goal >= 0 && a.Path.Count == 0;

        private int ActorDepth(Actor a)
        {
            if (a.Goal >= 0 && a.Path.Count <= 1 && !a.Leaving) return a.Table.X + a.Table.Y;   // 테이블 뒤로 들어가 앉는 중
            return Mathf.FloorToInt(-a.Pos.y / _layout.cellHalfH + 0.5f);
        }

        private void DrawActor(Actor a)
        {
            var g = GuestSprite(a.GuestId);
            if (g == null) return;
            bool moving = a.Path.Count > 0;
            float phase = (a.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            // 착지 순간 살짝 납작
            var scale = moving && phase < 0.12f ? new Vector2(1.08f, 0.9f) : Vector2.one;
            if (!moving)
            {
                if (IsSettled(a)) lift = Bob(SeatOfTable(a.Table), a.Visit.Phase == VisitPhase.Eating ? 1.6f : 0f);
                else if (a.Goal == GoalMat) lift = Bob(99, 2.2f);
            }
            int depth = ActorDepth(a);
            bool behindTable = a.Goal >= 0 && !a.Leaving && a.Path.Count <= 1;
            int order = behindTable ? depth * 10 + 1 : depth * 10 + 5;
            var tint = a.Goal == GoalMat && WaitingSelected ? new Color(1f, 0.95f, 0.75f) : Color.white;
            tint.a = a.Alpha;
            Put(g, a.Pos + new Vector2(0f, lift), order, tint, scale);
        }

        /// <summary>그 자리 손님이 테이블에 도착해 앉았는지 (말풍선·힌트는 앉은 뒤에).</summary>
        public bool IsSeatSettled(int seat)
        {
            var v = seat >= 0 && seat < S.Seats.Length ? S.Seats[seat] : null;
            var a = v != null ? FindActor(v) : null;
            return a != null && IsSettled(a);
        }

        /// <summary>그 테이블에서 막 떠난 손님의 머리 위 (반응 말풍선이 따라가게). 없으면 false.</summary>
        public bool TryGetLeavingHeadGui(Cell table, out Vector2 gui)
        {
            foreach (var a in _actors)
            {
                if (!a.Leaving || a.Table != table) continue;
                gui = WorldToGui(a.Pos + new Vector2(0f, 46f));
                return true;
            }
            gui = default;
            return false;
        }

        /// <summary>48px 손님 그림에서 머리·몸통 부분 (가장자리 빈 곳 제외).</summary>
        private static Rect GuestBody(Vector2 feet) => new Rect(feet.x - 16f, feet.y + 6f, 32f, 38f);

        /// <summary>이 가구가 자기보다 뒤(깊이가 작은)에 있는 손님의 몸통과 겹치면 true.</summary>
        private bool CoversGuest(Sprite sp, Vector2 pos, int depth)
        {
            var b = sp.bounds;
            var r = new Rect(pos.x + b.min.x, pos.y + b.min.y, b.size.x, b.size.y);
            foreach (var g in _guestBodies)
                if (depth > g.depth && r.Overlaps(g.body)) return true;
            return false;
        }

        /// <summary>대기 손님이 서는 곳: 방 앞쪽 모서리 바로 바깥 (방을 바라보며 입장 대기). 바닥 칸이 아니라 자리로 오해하지 않음.</summary>
        public Cell EntranceCell => new Cell(S.Layout.Width, S.Layout.Height);

        private Vector2 WaitingFeet()
        {
            var a = S.Waiting != null ? FindActor(S.Waiting) : null;
            return a != null ? a.Pos : CellCenter(EntranceCell);
        }

        /// <summary>까딱임: 초당 speed번 0↔1픽셀. 자리마다 박자를 어긋나게.</summary>
        private static float Bob(int seed, float speed)
        {
            if (speed <= 0f) return 0f;
            return Mathf.FloorToInt(Time.time * speed + seed * 0.37f) % 2 == 0 ? 0f : 1f;
        }

        // ---------------------------------------------------------------- 화면 위 표시용 좌표 (IMGUI)

        private Vector2 WorldToGui(Vector2 world)
        {
            if (_cam == null) return Vector2.zero;
            var sp = _cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, Screen.height - sp.y);
        }

        /// <summary>앉은 손님 머리 바로 위 (말풍선 꼬리 끝).</summary>
        public Vector2 GuiAboveSeatGuest(int seat)
        {
            var v = S.Seats[seat];
            var a = v != null ? FindActor(v) : null;
            var feet = a != null ? a.Pos : SitPos(S.Layout.Tables[seat]);
            return WorldToGui(feet + new Vector2(0f, 46f));
        }

        /// <summary>대기 손님이 차지하는 화면 사각형 (누르기 판정용).</summary>
        public Rect WaitingGuestGuiRect()
        {
            if (S.Waiting == null || _cam == null) return new Rect();
            var feet = WorldToGui(WaitingFeet());
            float w = 40f * _ppx, h = 46f * _ppx;
            return new Rect(feet.x - w / 2f, feet.y - h, w, h);
        }

        private void Put(Sprite sprite, Vector2 pos, int order, Color tint, Vector2? scale = null)
        {
            SpriteRenderer r;
            if (_used < _pool.Count) r = _pool[_used];
            else { r = NewRenderer("Obj"); _pool.Add(r); }
            _used++;
            r.gameObject.SetActive(true);
            r.sprite = sprite;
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

        // ---------------------------------------------------------------- 스프라이트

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

        /// <summary>칸 바닥 마름모 (자리 범위·선택 표시용). 흰색으로 만들고 색은 SpriteRenderer.color로 입힌다.</summary>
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

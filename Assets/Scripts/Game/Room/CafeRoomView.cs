using System;
using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>Resources/Data/sprite_layout.json (tools/design/export_topdown.py가 생성).</summary>
    [Serializable]
    public class SpriteLayoutData
    {
        /// <summary>칸 하나의 화면 크기: 가로 cellW × 깊이 cellD (탑다운, 윗면이 반만 보임).</summary>
        public int cellW = 48;
        public int cellD = 24;
        /// <summary>뒷벽 높이(그림 픽셀). 벽 장식은 이 띠 안에 걸림.</summary>
        public int wallH = 112;
        /// <summary>바닥 앞 데크 깊이 (입구 발매트·사장님 자리).</summary>
        public int porch = 24;
        /// <summary>앞 데크 아래 → 그림 아래 끝 길이 (테라스 + 정원 길). 손님은 이 길 끝에서 걸어 들어옴. 0이면 데크 바로 밖.</summary>
        public int garden = 0;
        /// <summary>정원 빈터 크기 (C안).</summary>
        public int plotW = 56, plotH = 30;
        public float guestPivotX = 24, guestPivotY = 1;
        public List<FurniturePivot> furniture = new List<FurniturePivot>();
        public List<RoomPivot> rooms = new List<RoomPivot>();
        /// <summary>창문 햇살 그림(Sprites/Fx/light_sun)의 기준점 = 창문 벽 칸 아래 가운데.</summary>
        public float sunPivotX = 30, sunPivotY = 70;
        /// <summary>빛을 내는 가구 (2026-11-05 빛 효과).</summary>
        public List<LightDef> lights = new List<LightDef>();
        /// <summary>뒷벽 전구 자리(월드 x)와 높이 — 반짝임 (2026-11-05 움직임).</summary>
        public List<float> bulbs = new List<float>();
        public float bulbY = 99.5f;
    }

    /// <summary>바람에 흔들리는 나무 잎 한 장: 아틀라스 칸(x,y,w,h, 아래 기준) + 월드 위치(왼쪽 아래) + 나무 밑동 y(그리기 순서).</summary>
    [Serializable]
    public class TreePiece
    {
        public int x, y, w, h;
        public float wx, wy, baseY;
    }

    [Serializable]
    public class LightDef
    {
        /// <summary>가구 id (벽 장식은 id_W).</summary>
        public string id;
        /// <summary>sun = 창문 햇살(벽 → 바닥 빛줄기), pool = 둘레 빛 웅덩이.</summary>
        public string kind;
        public string color = "#FFFFFF";
        public float alpha = 0.4f, scale = 1f;
        /// <summary>깜빡임 세기 0~1 (촛불·벽난로).</summary>
        public float flicker;
        /// <summary>위치 보정(월드 y). 벽 장식은 음수 = 바닥 쪽.</summary>
        public float dy;
    }

    [Serializable]
    public class RoomPivot
    {
        /// <summary>그림 이름 (room_td_7x10, room_td_7x10_forest, home_td …).</summary>
        public string key;
        public int width, depth;
        /// <summary>바닥 뒤-왼쪽 모서리 = 월드 (0,0)이 되는 그림 위치 (왼쪽 아래 기준 픽셀).</summary>
        public float pivotX, pivotY;
        /// <summary>움직임(2026-11-05): 흔들리는 나무 잎 아틀라스(Sprites/Room/…)와 조각들, 연못 [x, y, rx, ry](월드, 없으면 빈 칸).</summary>
        public string treeAtlas;
        public List<TreePiece> trees = new List<TreePiece>();
        public List<float> pond = new List<float>();
        /// <summary>정원 길(2026-11-05 굽은 흙길): 장면 아래 끝 → 계단, 월드 좌표. 손님이 이 점들을 따라 걸음.</summary>
        public List<Vector2> walk = new List<Vector2>();
        /// <summary>정원 생기(2026-11-05 B안): 벤치에 앉는 발 위치, 사장님이 물 주는 자리, 개울 선(왼→오), 다리 x. hasLife=false면 없음(집).</summary>
        public bool hasLife;
        public Vector2 bench, bed;
        public List<Vector2> stream = new List<Vector2>();
        public float bridgeX;
        /// <summary>정원 빈터 (C안, 2026-11-05): 빈터 가운데 아래 (월드). GameSession 빈터 순서와 같음.</summary>
        public List<Vector2> plots = new List<Vector2>();
        /// <summary>마을 가꾸기 (2026-11-05): 공사터 가운데 아래 (월드, 짓는 순서), 마을 띠 위쪽 y (이보다 아래 = 마을 길).</summary>
        public List<Vector2> village = new List<Vector2>();
        public float villageTop;
        /// <summary>지도 넓히기 (2026-11-06): 처음 화면 폭에 맞추는 가운데 띠 폭(0 = 그림 전체), 시설 자리(건물 가운데 아래, 월드).</summary>
        public float viewW;
        public List<FacilitySpot> facilities = new List<FacilitySpot>();
        /// <summary>바깥 걷기 격자 (2026-11-06): 그림 높이, 칸 크기, 칸 수, 위쪽 줄부터 런 길이('o' 걸을 수 있음·'x' 막힘). 기본 인테리어 방에만.</summary>
        public float imgH, walkCell;
        public int walkCols, walkRows;
        public string walkRle;
    }

    [Serializable]
    public class FacilitySpot
    {
        public string id;
        public float x, y;
    }

    [Serializable]
    public class FurniturePivot
    {
        public string id;
        /// <summary>칸 바닥 가운데가 되는 그림 위치 (왼쪽 아래 기준 픽셀). 벽 장식(_W)은 벽 칸 아래 가운데.</summary>
        public float x, y;
        public bool flat;
        /// <summary>좌석 가구에 손님이 앉는 높이(그림 픽셀).</summary>
        public float seatLift;
    }

    /// <summary>
    /// 카페 방을 3/4 탑다운(위에서 비스듬히, 2026-11-04 쿼터뷰에서 바꿈)으로 그린다. 규칙·상태는 GameSession 그대로, 여기는 표현만.
    /// 월드 1 = 그림 1픽셀. 바닥 뒤-왼쪽 모서리 = (0,0), 칸 (x,y) 중심 = (x·48+24, −(y·24+12)), 뒷벽은 y > 0 쪽 띠.
    /// 화면 폭에 맞추고, 카페가 화면보다 길면 위아래로 끌어 봄. 사장님(카피바라)은 서빙할 때 손님 자리까지 걸어감(연출).
    /// </summary>
    public partial class CafeRoomView : MonoBehaviour
    {
        // 장면 밖(지도를 줄이면 양옆에 보이는 곳) = 짙은 숲색 — 크림색이면 빈 화면처럼 보였음 (2026-11-06)
        private static readonly Color Bg = new Color(0.30f, 0.38f, 0.27f);
        private static readonly Color SelectTint = new Color(1f, 0.85f, 0.2f, 0.55f);
        private static readonly Color HintTint = new Color(0.45f, 0.85f, 0.45f, 0.40f);
        /// <summary>손님 얼굴을 가리는 앞쪽 키 큰 가구의 투명도.</summary>
        private static readonly Color SeeThrough = new Color(1f, 1f, 1f, 0.4f);

        private GameController _c;
        private SpriteLayoutData _layout;
        private readonly Dictionary<string, FurniturePivot> _pivots = new Dictionary<string, FurniturePivot>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>();
        private int _used;

        private GameObject _root;
        private SpriteRenderer _bg;
        private Sprite _cellMark, _wallMark, _groundShadow;
        private Material _material;
        private Camera _cam;
        private Rect _guiRegion;
        private bool _hasRegion;
        private float _ppx = 1f;

        public bool Active { get; set; } = true;
        /// <summary>노란색으로 표시할 칸 (고른 가구·테이블·벽 칸).</summary>
        public Cell? SelectedCell { get; set; }
        /// <summary>초록색으로 표시할 칸 (놓으면 좋은 칸·빈 벽 칸).</summary>
        public List<Cell> HighlightCells { get; } = new List<Cell>();

        /// <summary>꾸미기 끌어서 옮기기 (2026-11-06): 끄는 가구 칸 → 놓일 칸. 놓일 자리에 반투명 미리보기, 원래 자리는 흐리게. 놓을 수 없으면 빨간 칸.</summary>
        public Cell? DragFrom { get; set; }
        public Cell? DragTo { get; set; }
        public bool DragOk { get; set; }
        private static readonly Color GhostTint = new Color(1f, 1f, 1f, 0.8f), GhostLeft = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color DragBadTint = new Color(0.95f, 0.35f, 0.3f, 0.45f);
        private bool Dragging(Cell c) => DragFrom.HasValue && DragTo.HasValue && DragFrom.Value == c && DragTo.Value != c;
        /// <summary>정원 빈터 표시 (C안): 열린 빈 터 = 초록, 잠긴 터 = 회색, 고른 터 = 노랑.</summary>
        public bool ShowPlots { get; set; }
        public int SelectedPlot { get; set; } = -1;
        /// <summary>그림 1픽셀이 화면 몇 픽셀인지.</summary>
        public float PixelScale => _ppx;
        public Vector2 RoomSize => _bg != null && _bg.sprite != null ? (Vector2)_bg.sprite.bounds.size : new Vector2(348f, 400f);

        private GameSession S => _c.Session;
        private float CW => _layout.cellW;
        private float CD => _layout.cellD;

        private void Start()
        {
            _c = GetComponent<GameController>();
            var asset = Resources.Load<TextAsset>("Data/sprite_layout");
            _layout = asset != null ? JsonUtility.FromJson<SpriteLayoutData>(asset.text) : new SpriteLayoutData();
            if (asset == null) Debug.LogWarning("[오늘의 단골] sprite_layout.json이 없어요. tools/design/export_topdown.py를 실행하세요.");
            foreach (var p in _layout.furniture) _pivots[p.id] = p;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) _material = new Material(shader);

            _root = new GameObject("CafeRoom");
            _root.transform.SetParent(transform, false);
            _bg = NewRenderer("Room");
            _bg.sortingOrder = -10000;
            LoadRoomBackground();
            _cellMark = MakeRect((int)CW, (int)CD, new Vector2(0.5f, 0.5f));
            _groundShadow = MakeEllipse(22, 7);
            _wallMark = MakeRect((int)CW - 4, _layout.wallH - 26, new Vector2(0.5f, 0f));
        }

        // ---------------------------------------------------------------- 방 그림

        private string _bgKey;

        /// <summary>지금 보는 공간의 방 그림: 카페 = 가로×깊이 + 인테리어, 집 = 집 인테리어.</summary>
        private string RoomKey()
        {
            string Suffix(string it) => string.IsNullOrEmpty(it) || it == "basic" ? "" : "_" + it;
            if (S.EditSpace == CafeSpace.Home) return "home_td" + Suffix(S.HomeInterior);
            if (V6Room && V6Depth != null) return V6Depth.day;                                                   // v6 마을 속 카페 (2026-11-09)
            if (V4Room) return $"room_v4_{S.Layout.Width}x{S.Layout.Height}" + Suffix(S.CafeInterior);   // v4: 방만 (바깥 숲·정원 없음)
            return $"room_td_{S.Layout.Width}x{S.Layout.Height}" + Suffix(S.CafeInterior);
        }

        private void LoadRoomBackground()
        {
            string key = RoomKey();
            if (key == _bgKey) return;
            _bgKey = key;
            if (LoadV6Background(key)) return;
            var tex = Resources.Load<Texture2D>("Sprites/Room/" + key);
            var pv = _layout.rooms != null ? _layout.rooms.Find(r => r.key == key) : null;
            if (tex == null || pv == null)
            {
                Debug.LogWarning($"[오늘의 단골] 방 그림 {key}이(가) 없어요. tools/design/export_topdown.py를 다시 돌려 주세요.");
                return;
            }
            _bg.sprite = MakeSprite(key, tex, pv.pivotX, pv.pivotY);
            _panToTop = true;   // 방이 바뀌면 뒷벽(위)부터 보여 줌
        }

        // ---------------------------------------------------------------- 카메라: 폭에 맞추고 위아래로 끌기

        private Vector2 _pan;          // 월드 단위, (0,0) = 방 가운데
        private float _zoom = 1f;      // 1 = 폭에 맞춤, 작으면 지도 전체, 크면 가까이 (2026-11-06)
        private const float MaxZoom = 2.4f;
        /// <summary>좁은 그림(집)의 가장 작은 배율: 폭의 60% (미리보기 시뮬: 장면 전체가 들어가게 줄이면 9:16 화면 양옆이 2/3나 비어 지도가 가는 띠로 보였음 → 2026-11-06 지도를 좌우로 넓힘).</summary>
        private const float MinZoom = 0.6f;
        /// <summary>두 손가락으로 확대·축소하는 중 — GameGui가 이때는 누르기·끌기를 무시.</summary>
        public bool Pinching { get; private set; }
        /// <summary>지금 배율 (1 = 가운데 띠 폭 맞춤, 작을수록 지도를 넓게 봄).</summary>
        public float Zoom => _zoom;

        /// <summary>처음(배율 1) 화면 폭에 맞추는 폭: 카페 = 가운데 띠(카페·정원·마을), 넓힌 양옆은 끌거나 줄여서 봄.</summary>
        private float ViewWidth(Bounds b)
        {
            // v6 '마을 속 카페': 카페 바닥(7칸) + 양옆 12px만 화면 폭에 (2026-11-20 사용자 "카페도 작고" — 배경 전체 폭을 맞춰 카페가 화면의 75%뿐이었음).
            // 양옆 숲·마을은 끌거나 줄여서 봄
            if (V6Room && S.EditSpace == CafeSpace.Cafe) return S.Layout.Width * CW + 24f;
            var cr = S.EditSpace == CafeSpace.Cafe ? CafeRoom : null;
            return cr != null && cr.viewW > 1f ? cr.viewW : b.size.x;
        }

        /// <summary>가장 작게: 지도 폭 전체가 들어오는 데까지(넓힌 카페 ≈ 0.49), 집처럼 좁은 그림은 0.6. 0.45 아래로는 안 감.</summary>
        private float MinZoomFor(float fit, Bounds b) =>
            Mathf.Min(1f, Mathf.Max(0.45f, Mathf.Min(_guiRegion.width / (b.size.x * fit), MinZoom)));

        /// <summary>월드 점이 화면 가운데 오도록 이동 (재료 창고의 '정원 보러 가기' 등).</summary>
        public void ScrollToWorld(Vector2 w)
        {
            if (_bg == null || _bg.sprite == null || _ppx <= 0f) return;
            var b = _bg.sprite.bounds;
            var sc = new Vector2(Screen.width / 2f, Screen.height / 2f);
            var target = new Vector2(_guiRegion.center.x, Screen.height - _guiRegion.center.y);
            _pan = w - ((Vector2)b.center - (target - sc) / _ppx);
            _panToTop = false;
            ClampPan();
        }

        /// <summary>정원 빈터들 가운데로.</summary>
        public void ScrollToGarden()
        {
            var cr = CafeRoom;
            if (cr == null || cr.plots == null || cr.plots.Count == 0) return;
            Vector2 sum = Vector2.zero; foreach (var p in cr.plots) sum += p;
            ScrollToWorld(sum / cr.plots.Count);
        }

        /// <summary>gui 점을 중심으로 확대(factor &gt; 1)·축소. 그 점 아래의 땅이 손가락 밑에 그대로 남음.</summary>
        public void ZoomAt(Vector2 gui, float factor)
        {
            if (_cam == null || _bg == null || _bg.sprite == null || _ppx <= 0f) return;
            var b = _bg.sprite.bounds;
            float fit = _ppx / _zoom;
            float z = Mathf.Clamp(_zoom * factor, MinZoomFor(fit, b), MaxZoom);
            if (Mathf.Approximately(z, _zoom)) return;
            var sc = new Vector2(Screen.width / 2f, Screen.height / 2f);
            var gs = new Vector2(gui.x, Screen.height - gui.y);
            var cam = (Vector2)_cam.transform.position;
            var w = cam + (gs - sc) / _ppx;                       // 손가락 아래 땅
            _zoom = z; _ppx = fit * z;
            var target = new Vector2(_guiRegion.center.x, Screen.height - _guiRegion.center.y);
            var camNew = w - (gs - sc) / _ppx;
            _pan = camNew - ((Vector2)b.center - (target - sc) / _ppx);
            _panToTop = false;
            ClampPan();
        }
        private bool _panToTop = true;

        /// <summary>화면에서 손가락으로 끈 만큼(IMGUI 픽셀) 방을 옮긴다. 넘친 만큼만.</summary>
        public void Pan(float guiDx, float guiDy = 0f)
        {
            if (_ppx <= 0f) return;
            _pan.x -= guiDx / _ppx;
            _pan.y += guiDy / _ppx;   // 손가락을 내리면 위쪽이 보임
            ClampPan();
        }

        private Vector2 PanLimit
        {
            get
            {
                if (_bg == null || _bg.sprite == null || _ppx <= 0f) return Vector2.zero;
                var size = _bg.sprite.bounds.size;
                return new Vector2(Mathf.Max(0f, (size.x * _ppx - _guiRegion.width) / 2f / _ppx),
                                   Mathf.Max(0f, (size.y * _ppx - _guiRegion.height) / 2f / _ppx));
            }
        }

        private void ClampPan()
        {
            var l = PanLimit;
            _pan = new Vector2(Mathf.Clamp(_pan.x, -l.x, l.x), Mathf.Clamp(_pan.y, -l.y - BottomOverscroll, l.y));
        }

        /// <summary>v6: 아래쪽 버튼 띠(정원 · 영업 시작) 높이만큼 그림 끝보다 더 내려 볼 수 있게 (2026-11-20 목업: 맨 아래 텃밭 상자가 버튼에 가려 안 보였음).</summary>
        private float BottomOverscroll => V6Room && _ppx > 0f ? Screen.height * 0.1f / _ppx : 0f;

        private bool _viewingGarden;
        /// <summary>화면 가운데가 앞 데크보다 아래(정원)인지 — 카운터를 접는 데 씀. 경계에서 깜빡이지 않게 60px 여유 (2026-11-05).</summary>
        public bool ViewingGarden
        {
            get
            {
                if (_cam == null || S == null || S.EditSpace != CafeSpace.Cafe) return false;
                float edge = -(S.Layout.Height * CD + _layout.porch);
                float cy = _cam.transform.position.y;
                if (_viewingGarden && cy > edge + 30f) _viewingGarden = false;
                else if (!_viewingGarden && cy < edge - 30f) _viewingGarden = true;
                return _viewingGarden;
            }
        }

        /// <summary>카페(뒷벽) 쪽으로 돌아가기 — 접힌 카운터의 [▲ 카운터].</summary>
        public void ScrollToCafe() { _panToTop = true; }

        /// <summary>끌어서 볼 곳이 있는지 (방이 화면보다 큼).</summary>
        public bool CanPan { get { var l = PanLimit; return l.x > 0.5f || l.y > 0.5f; } }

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
            if (_cam != null) _cam.backgroundColor = S.TownEnabled ? FrameColor : Bg;   // v4: 마을·카페 안 둘레를 같은 색으로
            S.ViewDrivesArrival = Active && _hasRegion;   // 방을 그리는 동안은 손님이 실제로 앉을 때 주문
            if (!Active || !_hasRegion) return;
            LoadRoomBackground();
            EnsureCamera();
            UpdatePinch();
            PlaceCamera();
            _used = 0;
            float dt = Time.unscaledDeltaTime * Mathf.Clamp(_c.Time.Speed, 1f, 8f);
            UpdateDusk(Time.unscaledDeltaTime);   // v6: 몰릴 무렵 해 질 녘으로
            UpdateActors(dt);
            UpdateShift(dt);     // v5 영업 손님 (2026-11-08)
            UpdateResters(dt);   // v4 머무는 손님 (2026-11-07)
            UpdateOwner(dt);
            DrawMarks();
            DrawObjects();
            UpdateFx(dt);
            for (int i = _used; i < _pool.Count; i++) _pool[i].gameObject.SetActive(false);
        }

        private float _pinchDist;
        private Vector2 _pinchMid;

        /// <summary>두 손가락: 벌리면 확대·오므리면 축소, 두 손가락을 같이 끌면 이동. (새 Input System — 에디터 컴파일 검사에는 없어서 #if)</summary>
        private void UpdatePinch()
        {
#if ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            Vector2 a = default, b = default; int n = 0;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    var p = t.position.ReadValue(); p.y = Screen.height - p.y;   // IMGUI 좌표
                    if (n == 0) a = p; else if (n == 1) b = p;
                    n++;
                }
            if (n >= 2)
            {
                var mid = (a + b) / 2f; float dist = Vector2.Distance(a, b);
                if (!Pinching) { if (!_guiRegion.Contains(mid)) return; Pinching = true; }
                else
                {
                    if (_pinchDist > 1f) ZoomAt(mid, dist / _pinchDist);
                    Pan(mid.x - _pinchMid.x, mid.y - _pinchMid.y);
                }
                _pinchDist = dist; _pinchMid = mid;
                return;
            }
#endif
            Pinching = false;
        }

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
            _cam.backgroundColor = S.TownEnabled ? FrameColor : Bg;
        }

        private void PlaceCamera()
        {
            if (_bg.sprite == null) return;
            var b = _bg.sprite.bounds;
            // 폭에 맞춘 배율 × 확대(2026-11-06 지도 확대·축소: 두 손가락·마우스 휠). 가장 작게 = 장면 전체가 세로로 들어옴
            float fit = Mathf.Max(0.5f, _guiRegion.width / ViewWidth(b));
            // 그림이 화면보다 짧으면(집) 높이에 맞춰 꽉 채움 — 아래가 빈 숲색으로 남았음 (2026-11-06 미리보기).
            // v4 카페 안은 방만 그려서 높이에 맞추면 4배로 커져 양옆이 잘림 → 둘레(짙은 나무색 틀)를 남김 (2026-11-07)
            if (!V4Room && !V6Room) fit = Mathf.Max(fit, _guiRegion.height / b.size.y);   // v6도 폭 맞춤 (그림이 세로로 길어 위아래로 끌어 봄)
            _zoom = Mathf.Clamp(_zoom, MinZoomFor(fit, b), MaxZoom);
            _ppx = fit * _zoom;
            if (_panToTop) { _pan = new Vector2(0f, PanLimit.y); _panToTop = false; }
            ClampPan();
            _cam.orthographicSize = Screen.height / (2f * _ppx);
            var target = new Vector2(_guiRegion.center.x, Screen.height - _guiRegion.center.y);
            var screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Vector2 p = (Vector2)b.center - (target - screenCenter) / _ppx + _pan;
            p += ShakeOffset();                                          // 큰 콤보 때 살짝 흔들림 (v6, CafeRoomView.Shift)
            p.x = Mathf.Round(p.x * _ppx) / _ppx;
            p.y = Mathf.Round(p.y * _ppx) / _ppx;
            _cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        // ---------------------------------------------------------------- 좌표

        private Vector2 CellCenter(Cell c) => new Vector2((c.X + 0.5f) * CW, -(c.Y + 0.5f) * CD);
        private Vector2 WallAnchor(Cell slot)
        {
            // v4 카페(2026-11-07): 벽판 위·아래 자리 (config.town.wallAnchors) — 배경에 그려진 장식을 떼고 벽판 두 개에 네 자리
            if (V4Room && slot.Y == -1)
                foreach (var a in S.Config.town.wallAnchors) if (a.slot == slot.X) return new Vector2(a.x, a.y);
            return new Vector2((slot.X + 0.5f) * CW, 0f);
        }

        /// <summary>벽 장식 그림: v4 카페에선 배경에서 잘라 낸 그림(_W4)이 있으면 그것 (메뉴판·컵 선반).</summary>
        private Sprite WallSprite(string id) => (V4Room ? FurnitureSprite(id + "_W4", out _) : null) ?? FurnitureSprite(id + "_W", out _);
        private static bool IsWallCell(Cell c) => c.Y == -1 || c.X == -1;

        private Vector2 GuiToWorld(Vector2 gui) => _cam.ScreenToWorldPoint(new Vector3(gui.x, Screen.height - gui.y, 0f));

        /// <summary>IMGUI 좌표 → 바닥 칸. 바닥 밖이면 false.</summary>
        public bool TryGuiToCell(Vector2 gui, out Cell cell)
        {
            cell = default;
            if (_cam == null || !Active) return false;
            var w = GuiToWorld(gui);
            cell = new Cell(Mathf.FloorToInt(w.x / CW), Mathf.FloorToInt(-w.y / CD));
            return w.y <= 0f && S.EditLayout.InBounds(cell);
        }

        /// <summary>IMGUI 좌표 → 뒷벽 칸 (x, −1). 벽 띠 안이면 true.</summary>
        public bool TryGuiToWall(Vector2 gui, out Cell slot)
        {
            slot = default;
            if (_cam == null || !Active) return false;
            var w = GuiToWorld(gui);
            if (w.y < 0f || w.y > (V4Room ? 200f : _layout.wallH)) return false;   // v4 벽판 위 자리는 바닥선 위 90~160 (기본 벽 띠 112보다 높음)
            slot = new Cell(Mathf.FloorToInt(w.x / CW), -1);
            if (V4Room && S.Config.town.wallAnchors.Count > 0)
            {
                // 벽판 위·아래 자리 중 누른 곳에서 가장 가까운 자리 (그림 가운데 = 자리 + 위로 30쯤)
                float best = 60f * 60f; int found = -1;
                foreach (var a in S.Config.town.wallAnchors)
                {
                    float d = (new Vector2(a.x, a.y + 62f) - (Vector2)w).sqrMagnitude;
                    if (d < best) { best = d; found = a.slot; }
                }
                if (found < 0) return false;
                slot = new Cell(found, -1);
            }
            return S.EditLayout.IsWallSlot(slot);
        }

        /// <summary>칸 → IMGUI 사각형 (칸 바닥).</summary>
        public Rect CellToGuiRect(Cell c)
        {
            if (_cam == null) return new Rect();
            var a = WorldToGui(new Vector2(c.X * CW, -c.Y * CD));
            var b = WorldToGui(new Vector2((c.X + 1) * CW, -(c.Y + 1) * CD));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private Vector2 WorldToGui(Vector2 world)
        {
            if (_cam == null) return Vector2.zero;
            var sp = _cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, Screen.height - sp.y);
        }

        // ---------------------------------------------------------------- 그리기

        private static readonly Color LockedTint = new Color(0.25f, 0.22f, 0.20f, 0.45f);

        private void DrawMarks()
        {
            DrawPlotMarks();
            var L = S.EditLayout;
            foreach (var c in HighlightCells)
                if (IsWallCell(c)) Put(_wallMark, WallAnchor(c) + new Vector2(0f, 20f), -5500, HintTint);
                else Put(_cellMark, CellCenter(c), -6500, HintTint);
            if (DragFrom.HasValue && DragTo.HasValue && DragTo.Value != DragFrom.Value)
            {
                var f = DragFrom.Value; var d = DragTo.Value;
                var tint = DragOk ? SelectTint : DragBadTint;
                if (IsWallCell(f)) Put(_wallMark, WallAnchor(d) + new Vector2(0f, 20f), -5480, tint);   // 벽 장식을 끌 때만 벽 표시 (세트를 의자로 잡고 맨 위로 끌면 d가 벽 줄이 됐음)
                else foreach (var c in GroupCells(L, f))   // 세트는 의자·옆 테이블 칸까지 (2026-11-16 사용자: 노란 칸이 한 칸뿐)
                    Put(_cellMark, CellCenter(new Cell(c.X + d.X - f.X, c.Y + d.Y - f.Y)), -6480, tint);
            }
            if (!SelectedCell.HasValue) return;
            var s = SelectedCell.Value;
            if (IsWallCell(s)) Put(_wallMark, WallAnchor(s) + new Vector2(0f, 20f), -5490, SelectTint);
            else foreach (var c in GroupCells(L, s)) Put(_cellMark, CellCenter(c), -6490, SelectTint);
        }

        /// <summary>고른·끄는 칸이 테이블이면 세트가 차지한 칸 전부, 아니면 그 칸 하나.</summary>
        private static List<Cell> GroupCells(CafeLayout L, Cell c)
        {
            var t = L.SetTableOf(c) ?? c;
            return L.IsTable(t) ? L.TableGroupCells(t) : new List<Cell> { c };
        }

        /// <summary>끄는 중인 테이블 세트에 딸린 칸(의자·옆 테이블)이면 옮겨 갈 칸.</summary>
        private Cell? DragDest(CafeLayout L, Cell c)
        {
            if (!DragFrom.HasValue || !DragTo.HasValue || DragTo.Value == DragFrom.Value) return null;
            var f = DragFrom.Value; var d = DragTo.Value;
            if (c != f && L.SetTableOf(c) != f) return null;
            return new Cell(c.X + d.X - f.X, c.Y + d.Y - f.Y);
        }

        private readonly List<(Rect face, int depth)> _guestFaces = new List<(Rect, int)>();

        private void DrawObjects()
        {
            bool home = S.EditSpace == CafeSpace.Home;
            _guestFaces.Clear();
            if (!home) foreach (var a in _actors) _guestFaces.Add((GuestFace(a.Pos), ActorDepth(a)));
            var L = S.EditLayout;

            foreach (var kv in L.Furniture)
            {
                var sp = FurnitureSprite(ChairFacingId(L, kv.Key, kv.Value), out bool flat);
                if (sp == null) continue;
                int depth = kv.Key.Y;
                var pos = CellCenter(kv.Key);
                bool low = S.Db.GetFurniture(kv.Value)?.IsSeat ?? false;   // 의자·스툴은 흐리게 하지 않음
                var tint = !flat && !low && CoversGuest(sp, pos, depth) ? SeeThrough : Color.white;
                var dest = DragDest(L, kv.Key);   // 세트 의자도 테이블과 같이 반투명으로 따라옴
                if (dest.HasValue)
                {
                    var to = dest.Value;
                    var gsp = L.IsSetChair(kv.Key) ? sp : FurnitureSprite(ChairFacingId(L, to, kv.Value), out _) ?? sp;   // 세트 의자는 방향 그대로
                    Put(gsp, CellCenter(to), flat ? -7000 + to.Y : to.Y * 10 + 1, GhostTint, null, L.IsFlipped(kv.Key));
                    tint = GhostLeft;
                }
                Put(sp, pos, flat ? -7000 + depth : depth * 10, tint, null, L.IsFlipped(kv.Key));
            }

            foreach (var t in L.Tables)
            {
                var pos = CellCenter(t);
                // 긴 테이블(세트가 두 칸)은 주 칸에서 한 번만 그림
                if (!L.IsSetExtraTable(t))
                {
                    var def = S.Db.GetFurniture(L.TableIdAt(t) ?? S.TableId);
                    var sp = FurnitureSprite(def != null && def.extraTables != null && def.extraTables.Count > 0 ? "table_wide" : "table", out _);
                    if (sp != null)
                    {
                        if (Dragging(t)) Put(sp, CellCenter(DragTo.Value), DragTo.Value.Y * 10 + 2, GhostTint);
                        Put(sp, pos, t.Y * 10 + 2, Dragging(t) ? GhostLeft : Color.white);
                    }
                }
                var top = L.TabletopAt(t);
                var topSprite = top != null ? FurnitureSprite(top, out _) : null;
                if (topSprite != null)
                {
                    var dest = DragDest(L, t);   // 끄는 세트의 소품도 같이 따라옴
                    if (dest.HasValue) Put(topSprite, CellCenter(dest.Value), dest.Value.Y * 10 + 3, GhostTint);
                    Put(topSprite, pos, t.Y * 10 + 3, dest.HasValue ? GhostLeft : Color.white);
                }
            }

            foreach (var kv in L.Walls)
            {
                if (V6Room) break;                                                         // v6 배경 벽에 창·전구가 그려져 있음 (벽 장식 자리 없음)
                if (V4Room && S.Config.town.builtInWall.Contains(kv.Value)) continue;   // v4 배경에 이미 그려짐 (메뉴판·창·컵 선반)
                var sp = WallSprite(kv.Value);
                if (sp != null) Put(sp, WallAnchor(kv.Key), -6000 + kv.Key.X, Color.white);
            }

            DrawLights(L);
            if (!V6Room) DrawAmbient(home);   // v6 배경은 나무·전구가 그림에 있음
            DrawV6Garden();

            if (!home && !V4Room && !V6Room) { DrawGardenItems(); DrawVillage(); DrawFacilities(); }
            if (home) { DrawHomeVisitor(); return; }
            foreach (var a in _actors) DrawActor(a);
            DrawShift();
            foreach (var r in _resters) DrawRester(r);
            DrawOwner();
            DrawShiftHands();
        }

        // ---------------------------------------------------------------- 빛 (2026-11-05): 창문 햇살·조명 둘레 빛

        private Dictionary<string, LightDef> _lights;
        private readonly Dictionary<string, Color> _lightColors = new Dictionary<string, Color>();
        private const int LightOrder = -6700;   // 러그 위, 가구·칸 표시 아래
        private const int WallGlowOrder = -6100; // 벽지 위, 벽 장식 아래

        private LightDef LightOf(string id)
        {
            if (_lights == null)
            {
                _lights = new Dictionary<string, LightDef>();
                if (_layout.lights != null) foreach (var l in _layout.lights) _lights[l.id] = l;
            }
            return id != null && _lights.TryGetValue(id, out var d) ? d : null;
        }

        private Color LightColor(LightDef d, int seed)
        {
            if (!_lightColors.TryGetValue(d.color, out var c))
            {
                if (!ColorUtility.TryParseHtmlString(d.color, out c)) c = Color.white;
                _lightColors[d.color] = c;
            }
            float t = Time.time;
            // 깜빡임: 두 사인파를 곱해 불규칙하게 (촛불·벽난로)
            float n = 0.5f + 0.5f * Mathf.Sin(t * 7.3f + seed) * Mathf.Sin(t * 3.1f + seed * 1.7f);
            c.a = d.alpha * (1f - d.flicker * n);
            return c;
        }

        private void DrawLights(CafeLayout L)
        {
            var pool = FxSprite("light_pool", 0.5f, 0.5f, true);
            var sun = FxSprite("light_sun", _layout.sunPivotX, _layout.sunPivotY, false);
            if (pool == null) return;
            foreach (var kv in L.Furniture)
            {
                var d = LightOf(kv.Value);
                if (d == null) continue;
                var sc = new Vector2(d.scale, d.scale);
                Put(pool, CellCenter(kv.Key) + new Vector2(0f, d.dy), LightOrder, LightColor(d, kv.Key.X * 13 + kv.Key.Y), sc);
            }
            foreach (var t in L.Tables)
            {
                var d = LightOf(L.TabletopAt(t));
                if (d == null) continue;
                Put(pool, CellCenter(t) + new Vector2(0f, d.dy), LightOrder, LightColor(d, t.X * 7 + t.Y), new Vector2(d.scale, d.scale));
            }
            if (S.EditSpace == CafeSpace.Cafe)   // 정원 가구 (모닥불·등대·푸드트럭)
            {
                var plots = Plots;
                for (int i = 0; i < plots.Count; i++)
                {
                    var d = LightOf(S.GardenAt(i));
                    if (d == null) continue;
                    Put(pool, plots[i] + new Vector2(0f, d.dy), LightOrder, LightColor(d, i * 11), new Vector2(d.scale, d.scale));
                }
            }
            foreach (var kv in L.Walls)
            {
                if (V6Room) break;
                if (V4Room && S.Config.town.builtInWall.Contains(kv.Value)) continue;   // v4: 배경에 그려진 창 — 빛도 그림에 있음
                var d = LightOf(kv.Value + "_W");
                if (d == null) continue;
                var c = LightColor(d, kv.Key.X * 5);
                if (d.kind == "sun")
                {
                    if (sun != null) Put(sun, WallAnchor(kv.Key), LightOrder + kv.Key.X, c, new Vector2(d.scale, 1f));
                }
                else
                {
                    Put(pool, WallAnchor(kv.Key) + new Vector2(0f, d.dy), LightOrder, c, new Vector2(d.scale, d.scale));
                    Put(pool, WallAnchor(kv.Key) + new Vector2(0f, 46f), WallGlowOrder, c, new Vector2(d.scale * 0.8f, d.scale * 1.4f));   // 벽에 번지는 빛
                }
            }
        }

        // ---------------------------------------------------------------- 움직임 (2026-11-05): 나무 흔들림·나비·물 반짝임·전구 반짝임 — 연출만

        private RoomPivot _ambientRoom;
        private string _ambientKey;
        private readonly Dictionary<string, Sprite[]> _treeSprites = new Dictionary<string, Sprite[]>();
        private static readonly Color[] ButterflyColors =
            { new Color(1f, 0.70f, 0.80f), new Color(1f, 0.86f, 0.40f), new Color(0.75f, 0.85f, 1f) };
        private static readonly Color BulbColor = new Color(1f, 0.92f, 0.62f);

        private RoomPivot AmbientRoom()
        {
            if (_ambientKey != _bgKey)
            {
                _ambientKey = _bgKey;
                _ambientRoom = _layout.rooms != null ? _layout.rooms.Find(r => r.key == _bgKey) : null;
            }
            return _ambientRoom;
        }

        private Sprite[] TreeSprites(RoomPivot room)
        {
            if (room == null || string.IsNullOrEmpty(room.treeAtlas) || room.trees == null) return null;
            if (_treeSprites.TryGetValue(room.treeAtlas, out var arr)) return arr;
            var tex = Resources.Load<Texture2D>("Sprites/Room/" + room.treeAtlas);
            arr = null;
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                arr = new Sprite[room.trees.Count];
                for (int i = 0; i < arr.Length; i++)
                {
                    var t = room.trees[i];
                    arr[i] = Sprite.Create(tex, new Rect(t.x, t.y, t.w, t.h), Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
                }
            }
            _treeSprites[room.treeAtlas] = arr;
            return arr;
        }

        private void DrawAmbient(bool home)
        {
            float t = Time.time;
            var room = AmbientRoom();
            // 나무: 잎만 1px씩 흔들림. 바람이 화면을 가로질러 지나가듯 위치마다 늦게 (물결)
            var trees = TreeSprites(room);
            if (trees != null)
                for (int i = 0; i < trees.Length; i++)
                {
                    var p = room.trees[i];
                    float wave = Mathf.Sin(t * 1.15f - p.wx * 0.025f + p.wy * 0.01f) + 0.35f * Mathf.Sin(t * 2.7f + i);
                    int dx = wave > 0.55f ? 1 : 0;
                    int order = Mathf.Clamp(-9000 + Mathf.RoundToInt(-p.baseY / 4f), -9500, -7200);   // 바닥 그림 위, 방 안 모든 것 아래
                    Put(trees[i], new Vector2(p.wx + dx, p.wy), order, Color.white);
                }

            // 뒷벽 전구: 하나씩 다른 박자로 밝아졌다 어두워짐
            var bulb = FxSprite("bulb_glow", 0.5f, 0.5f, true);
            if (bulb != null && _layout.bulbs != null)
                foreach (float bx in _layout.bulbs)
                {
                    var c = BulbColor;
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 1.7f + bx * 0.37f);
                    c.a = k > 0.5f ? 0.85f : 0.35f;   // 도트답게 두 단계
                    Put(bulb, new Vector2(bx, _layout.bulbY), -6050, c);
                }

            if (home || room == null) return;

            // 연못 반짝임: 짧게 나타났다 사라지는 별 3개
            var glint = FxSprite("glint", 0.5f, 0.5f, true);
            if (glint != null && room.pond != null && room.pond.Count >= 4)
                for (int i = 0; i < 3; i++)
                {
                    float cyc = (t + i * 0.63f) / 1.7f;
                    int n = Mathf.FloorToInt(cyc);
                    float ph = cyc - n;
                    if (ph < 0.15f || ph > 0.55f) continue;
                    float a = Hash(n * 3 + i) * Mathf.PI * 2f, r = Mathf.Sqrt(Hash(n * 7 + i * 13)) * 0.7f;
                    var pos = new Vector2(Mathf.Round(room.pond[0] + Mathf.Cos(a) * r * room.pond[2]), Mathf.Round(room.pond[1] + Mathf.Sin(a) * r * room.pond[3]));
                    Put(glint, pos, -7300, new Color(1f, 1f, 1f, ph < 0.25f || ph > 0.45f ? 0.5f : 0.95f));
                }

            DrawDucks(t, room);

            // 나비 3마리: 정원 위를 8자로 팔랑팔랑 (날개 두 장 번갈아)
            var b0 = FxSprite("butterfly_0", 0.5f, 0f, true);
            var b1 = FxSprite("butterfly_1", 0.5f, 0f, true);
            if (b0 == null || b1 == null || _layout.garden <= 0) return;
            float top = -(S.Layout.Height * CD + _layout.porch + 120f), bottom = -(S.Layout.Height * CD + _layout.porch + _layout.garden - 30f);
            float left = -20f, right = S.Layout.Width * CW + 20f;
            for (int i = 0; i < 3; i++)
            {
                Vector2 Fly(float tt) => new Vector2(
                    Mathf.Lerp(left, right, (i + 0.5f) / 3f) + Mathf.Sin(tt * 0.37f * (1f + i * 0.21f) + i) * 46f + Mathf.Sin(tt * 1.3f + i) * 8f,
                    Mathf.Lerp(top, bottom, 0.25f + 0.25f * i) + Mathf.Sin(tt * 0.29f + i * 2f) * 22f + Mathf.Sin(tt * 2.1f + i) * 4f);
                var pos = Fly(t);
                bool right_ = Fly(t + 0.05f).x > pos.x;
                bool open = Mathf.FloorToInt(t * 9f + i * 3) % 2 == 0;
                Put(open ? b0 : b1, new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y)), 20000 + i, ButterflyColors[i], null, !right_);
            }
        }

        /// <summary>개울 오리: 다리 왼쪽 = 엄마 + 새끼 둘(줄지어), 오른쪽 = 한 마리. 다리 밑으로는 안 감 (연출만).</summary>
        private void DrawDucks(float t, RoomPivot room)
        {
            if (room == null || !room.hasLife || room.stream == null || room.stream.Count < 2) return;
            var st = room.stream;
            float x0 = st[0].x + 12f, x1 = st[st.Count - 1].x - 12f, b = room.bridgeX;
            SwimGroup(t, 0.11f, x0, b - 30f, 3, 0f);
            SwimGroup(t, 0.08f, b + 30f, x1, 1, 1.7f);
        }

        private void SwimGroup(float t, float speed, float a, float b, int count, float phase)
        {
            if (b - a < 20f) return;
            float u = 0.5f - 0.5f * Mathf.Cos(t * speed * Mathf.PI * 2f + phase);
            bool right = Mathf.Sin(t * speed * Mathf.PI * 2f + phase) > 0f;   // u가 커지는 중 = 오른쪽으로
            float head = Mathf.Lerp(a, b, u);
            int frame = Mathf.FloorToInt(t * 2.5f + phase) % 2;
            for (int i = 0; i < count; i++)
            {
                float x = head + (right ? -1f : 1f) * (i == 0 ? 0f : 6f + i * 8f);   // 새끼는 뒤에 줄지어
                var sp = FxSprite(i == 0 ? (frame == 0 ? "duck_0" : "duck_1") : (frame == 0 ? "duckling_0" : "duckling_1"), 0.5f, 0f, true);
                if (sp == null) continue;
                float y = StreamY(x) - 3f + ((i + frame) % 2 == 0 ? 0f : 1f);
                Put(sp, new Vector2(Mathf.Round(x), Mathf.Round(y)), -7400 + i, Color.white, null, right);   // 그림은 왼쪽을 봄
            }
        }

        private float StreamY(float x)
        {
            var st = CafeRoom != null ? CafeRoom.stream : null;
            if (st == null || st.Count == 0) return 0f;
            for (int i = 1; i < st.Count; i++)
                if (x <= st[i].x) return Mathf.Lerp(st[i - 1].y, st[i].y, Mathf.InverseLerp(st[i - 1].x, st[i].x, x));
            return st[st.Count - 1].y;
        }

        private static float Hash(int n)
        {
            n = (n << 13) ^ n;
            return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483648f;
        }

        private Sprite FxSprite(string id, float px, float py, bool normalized)
        {
            if (_sprites.TryGetValue("fx:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Fx/" + id);
            s = tex == null ? null : normalized ? MakeSprite("fx:" + id, tex, tex.width * px, tex.height * py) : MakeSprite("fx:" + id, tex, px, py);
            _sprites["fx:" + id] = s;
            return s;
        }

        // ---------------------------------------------------------------- 정원 빈터·정원 가구 (C안, 2026-11-05)

        private List<Vector2> Plots => CafeRoom != null && CafeRoom.plots != null ? CafeRoom.plots : new List<Vector2>();

        private void DrawGardenItems()
        {
            var plots = Plots;
            for (int i = 0; i < plots.Count; i++)
            {
                var id = S.GardenAt(i);
                if (id == null) continue;
                int order = Mathf.FloorToInt(-plots[i].y / CD) * 10;
                var crop = S.CropAt(i);
                // 텃밭: 빈 흙 → 단계 0~2 → 다 자람(가구 그림) + 재료 아이콘이 통통 (눌러서 수확)
                int stage = crop != null ? S.CropStage(i) : 3;
                string spriteId = stage < 0 ? "crop_soil" : stage < 3 ? id + "_s" + stage : id;
                var sp = FurnitureSprite(spriteId, out _);
                if (sp != null) Put(sp, plots[i], order, Color.white);
                if (crop != null && stage == 3)
                {
                    var ing = IconSprite("ing_" + crop.crop);
                    float bob = Mathf.Abs(Mathf.Sin(Time.time * 3f + i)) * 4f;
                    if (ing != null) Put(ing, plots[i] + new Vector2(0f, _layout.plotH + 14f + Mathf.Round(bob)), order + 8, Color.white);
                }
            }
        }

        // ---------------------------------------------------------------- 지도 시설 (2026-11-06)
        private const float FacilityHalfW = 44f, FacilityH = 78f;

        /// <summary>시설 건물: 열렸으면 색, 아니면 회색(f_{id}_ghost). 카페 장면에서만.</summary>
        private void DrawFacilities()
        {
            if (S.EditSpace != CafeSpace.Cafe) return;
            var cr = CafeRoom;
            if (cr == null || cr.facilities == null) return;
            foreach (var f in cr.facilities)
            {
                bool open = S.IsFacilityOpen(S.FacilityDefOf(f.id));
                var sp = FurnitureSprite("f_" + f.id + (open ? "" : "_ghost"), out _);
                var p = new Vector2(f.x, f.y);
                if (sp != null) Put(sp, p, Mathf.FloorToInt(-p.y / CD) * 10, open ? Color.white : new Color(1f, 1f, 1f, 0.85f));
            }
        }

        /// <summary>누른 곳이 시설 건물인지 (건물 그림 대략의 사각형).</summary>
        public bool TryGuiToFacility(Vector2 gui, out string id)
        {
            id = null;
            if (_cam == null || !Active || S.EditSpace != CafeSpace.Cafe) return false;
            var cr = CafeRoom;
            if (cr == null || cr.facilities == null) return false;
            var w = GuiToWorld(gui);
            foreach (var f in cr.facilities)
                if (Mathf.Abs(w.x - f.x) <= FacilityHalfW && w.y >= f.y - 6f && w.y <= f.y + FacilityH) { id = f.id; return true; }
            return false;
        }

        /// <summary>시설 이름표 자리 (건물 아래, IMGUI 좌표) — 화면 밖이면 건너뜀.</summary>
        public List<(string id, Vector2 gui)> FacilityLabels()
        {
            var list = new List<(string, Vector2)>();
            if (_cam == null || !Active || S.EditSpace != CafeSpace.Cafe) return list;
            var cr = CafeRoom;
            if (cr == null || cr.facilities == null) return list;
            foreach (var f in cr.facilities)
            {
                var g = WorldToGui(new Vector2(f.x, f.y - 8f));
                if (_guiRegion.Contains(g)) list.Add((f.id, g));
            }
            return list;
        }

        /// <summary>마을 가꾸기: 지은 건물 + 아직 안 지은 건물은 회색 미리보기({id}_ghost). 카페 장면에서만.
        /// 2026-11-06: 공사터를 방 그림에 굽지 않음 → 회색 미리보기로 '무엇이 생길지'를 보여 줌(지도 확대·축소와 함께).</summary>
        private void DrawVillage()
        {
            if (S.EditSpace != CafeSpace.Cafe) return;
            var cr = CafeRoom;
            if (cr == null || cr.village == null) return;
            var projects = S.Config.village.projects;
            for (int i = 0; i < S.VillageLevel && i < cr.village.Count && i < projects.Count; i++)
            {
                var sp = FurnitureSprite("v_" + projects[i].id, out _);
                if (sp != null) Put(sp, cr.village[i], Mathf.FloorToInt(-cr.village[i].y / CD) * 10, Color.white);
            }
            // 아직 안 지은 건물 = 회색 미리보기 (2026-11-06, 참고: 잠긴 땅은 회색으로 보여 목표가 눈에 들어옴). 다음 것만 조금 진하게
            for (int i = S.VillageLevel; i < cr.village.Count && i < projects.Count; i++)
            {
                var ghost = FurnitureSprite("v_" + projects[i].id + "_ghost", out _);
                if (ghost == null) continue;
                float a = !S.VillageUnlocked ? 0.55f : i == S.VillageLevel ? 0.95f : 0.7f;
                Put(ghost, cr.village[i], Mathf.FloorToInt(-cr.village[i].y / CD) * 10, new Color(1f, 1f, 1f, a));
            }
            // 누른 자리 표시: 0.5초 동안 퍼지며 사라지는 반짝임
            float since = Time.unscaledTime - _tapMarkTime;
            if (since < 0.5f)
            {
                var g = FxSprite("glint", 0.5f, 0.5f, true);
                if (g != null) Put(g, _tapMark, 20500, new Color(1f, 1f, 1f, 1f - since * 2f), new Vector2(1f + since * 3f, 1f + since * 3f));
            }
        }

        private Sprite IconSprite(string name)
        {
            if (_sprites.TryGetValue("i:" + name, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Icons/" + name);
            s = tex == null ? null : MakeSprite("i:" + name, tex, tex.width / 2f, 0f);
            _sprites["i:" + name] = s;
            return s;
        }

        private void DrawPlotMarks()
        {
            if (!ShowPlots || S.EditSpace != CafeSpace.Cafe) return;
            var plots = Plots;
            var sc = new Vector2(_layout.plotW / CW, _layout.plotH / CD);
            for (int i = 0; i < plots.Count; i++)
            {
                var c = plots[i] + new Vector2(0f, _layout.plotH / 2f);
                var tint = i == SelectedPlot ? SelectTint : !S.IsPlotOpen(i) ? LockedTint : S.GardenAt(i) == null ? HintTint : Color.clear;
                if (tint.a > 0f) Put(_cellMark, c, -7350, tint, sc);
            }
        }

        /// <summary>IMGUI 좌표 → 정원 빈터 번호 (빈터와 그 위 정원 가구 높이까지).</summary>
        public bool TryGuiToPlot(Vector2 gui, out int plot)
        {
            plot = -1;
            if (_cam == null || !Active || S.EditSpace != CafeSpace.Cafe) return false;
            var w = GuiToWorld(gui);
            var plots = Plots;
            for (int i = 0; i < plots.Count; i++)
            {
                var p = plots[i];
                if (Mathf.Abs(w.x - p.x) <= _layout.plotW / 2f && w.y >= p.y - 2f && w.y <= p.y + _layout.plotH + 18f) { plot = i; return true; }
            }
            return false;
        }

        /// <summary>빈터 위쪽 가운데 (IMGUI) — 자물쇠·글자 표시용.</summary>
        public Vector2 PlotTopGui(int plot)
        {
            var plots = Plots;
            return plot >= 0 && plot < plots.Count ? WorldToGui(plots[plot] + new Vector2(0f, _layout.plotH)) : Vector2.zero;
        }

        public int PlotCount => Plots.Count;

        /// <summary>집에 놀러 온 단짝: 그 칸(의자면 앉은 높이)에 서서 까딱.</summary>
        private void DrawHomeVisitor()
        {
            var v = S.Visitor;
            if (v == null) return;
            var g = GuestSprite(v.Guest.id);
            if (g == null) return;
            float fade = Mathf.Clamp01(v.Remaining / 0.6f);
            Put(g, SitPosHome(v.Cell) + new Vector2(0f, Bob(v.Cell.X * 7 + v.Cell.Y, 1.2f)), v.Cell.Y * 10 + 5, new Color(1f, 1f, 1f, fade));
        }

        private Vector2 SitPosHome(Cell c)
        {
            var id = S.Home.FurnitureAt(c);
            float lift = id != null && _pivots.TryGetValue(id, out var pv) ? pv.seatLift : 0f;
            return CellCenter(c) + new Vector2(0f, lift - Tuck(S.Home, c));
        }

        public bool TryGetVisitorHeadGui(out Vector2 gui)
        {
            gui = default;
            if (S.Visitor == null || S.EditSpace != CafeSpace.Home) return false;
            gui = WorldToGui(SitPosHome(S.Visitor.Cell) + new Vector2(0f, 46f));
            return true;
        }

        /// <summary>기본 의자는 붙은 테이블 쪽을 바라보는 그림으로: basic_chair_px(오른쪽을 봄)·py(앞)·mx·my.
        /// 테이블에 안 붙었으면 돌리기 방향대로 (2026-11-06: 앞 → 오른쪽 → 뒤 → 왼쪽).</summary>
        private static string ChairFacingId(CafeLayout L, Cell c, string id)
        {
            if (id != "basic_chair") return id;
            Cell? t = null;
            foreach (var n in new[] { new Cell(c.X, c.Y + 1), new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y - 1) })
                if (L.IsTable(n)) { t = n; break; }
            if (!t.HasValue) return id + TurnSuffix[L.TurnOf(c)];
            int dx = t.Value.X - c.X, dy = t.Value.Y - c.Y;
            return id + (dy > 0 ? "_py" : dx > 0 ? "_px" : dx < 0 ? "_mx" : "_my");
        }

        private static readonly string[] TurnSuffix = { "_py", "_px", "_my", "_mx" };

        /// <summary>
        /// 돌리기 방식 (2026-11-06): 2 = 4방향 그림으로 돌림(테이블에 안 붙은 기본 의자), 1 = 좌우로 돌림(뒤집기), 0 = 못 돌림
        /// (테이블·세트 의자·테이블에 붙은 의자는 테이블 쪽을 봐야 하고, 벽·소품은 그림이 한 방향).
        /// </summary>
        public int TurnMode(Cell c)
        {
            var L = S.EditLayout;
            var def = S.ItemAt(c);
            if (def == null || def.IsTable || !def.IsFloor || L.IsSetChair(c)) return 0;
            if (def.id == "basic_chair")
            {
                foreach (var n in new[] { new Cell(c.X, c.Y + 1), new Cell(c.X + 1, c.Y), new Cell(c.X - 1, c.Y), new Cell(c.X, c.Y - 1) })
                    if (L.IsTable(n)) return 0;
                return 2;
            }
            return 1;
        }

        /// <summary>48px 손님 그림의 얼굴 부분 (발 위 22~44px).</summary>
        private static Rect GuestFace(Vector2 feet) => new Rect(feet.x - 13f, feet.y + 22f, 26f, 22f);

        /// <summary>이 가구가 자기보다 뒤(깊이가 작은)에 있는 손님의 얼굴과 겹치면 true.</summary>
        private bool CoversGuest(Sprite sp, Vector2 pos, int depth)
        {
            var b = sp.bounds;
            var r = new Rect(pos.x + b.min.x, pos.y + b.min.y, b.size.x, b.size.y);
            foreach (var g in _guestFaces)
                if (depth > g.depth && r.Overlaps(g.face)) return true;
            return false;
        }

        // ---------------------------------------------------------------- 손님 이동 (화면 연출만, 규칙과 무관)
        // 손님은 바깥 → 앞 데크 발매트 → (가구·테이블을 피해) 의자, 다 먹으면 의자 → 발매트 → 바깥(페이드).

        private class Walker
        {
            public Vector2 Pos;
            public readonly List<Vector2> Path = new List<Vector2>();
            public float Traveled;
            public bool FacingRight;
            /// <summary>화면 안쪽(위)으로 걷는 중 → 뒷모습 (2026-11-05).</summary>
            public bool FacingAway;
            /// <summary>지금 길 조각이 옆(가로)으로 더 긴지 → 옆모습.</summary>
            public bool Sideways;
        }

        private class Actor : Walker
        {
            public Visit Visit;
            public string GuestId;
            public Cell Seat;
            public bool HasGoal;
            public bool Leaving;
            public float Alpha = 1f;
            public bool Arrived;
            /// <summary>정원 벤치 쉬기 (나가는 길에 가끔): 0 없음, 1 가는 중, 2 앉아 있음, 3 다시 출발.</summary>
            public int Rest;
            /// <summary>서빙을 못 받고 돌아가는 중 (2026-11-06) — 벤치에 안 들르고, 머리 위 시무룩 말풍선.</summary>
            public bool Unserved;
            public float RestTimer;
            public int RestIndex;
        }

        private Actor _benchUser;
        private const float BenchChance = 0.3f, BenchSeconds = 4.5f;

        private const float WalkSpeed = 72f;
        private const float HopLength = 24f;
        private const float HopHeight = 5f;
        private readonly List<Actor> _actors = new List<Actor>();

        /// <summary>입구 발매트: 앞 데크 가운데 칸 (y = 깊이).</summary>
        private Cell EntranceCell => new Cell(S.Layout.Width / 2, S.Layout.Height);
        private Vector2 MatPos => CellCenter(EntranceCell);
        private List<Vector2> _walk;
        private int _walkW = -1, _walkH = -1;
        private bool _walkV4;
        /// <summary>v4 (마을이 켜져 있음): 카페 안은 방만 그림 — 바깥은 마을 화면이 맡음 (2026-11-07 '카페 안이 다른 게임 같다').</summary>
        private bool V4Room => S.TownEnabled && !S.CafeV6 && S.EditSpace == CafeSpace.Cafe;
        /// <summary>v4 카페 안 둘레 색 = 마을 화면 위·아래 띠와 같은 짙은 나무색.</summary>
        public static readonly Color FrameColor = new Color(0.25f, 0.20f, 0.17f);

        /// <summary>카페 정원 길 (아래 끝 → 계단). 인테리어와 무관하게 바닥 크기마다 같음. 없으면 빈 목록.</summary>
        private RoomPivot _cafeRoom;

        private List<Vector2> GardenWalk()
        {
            if (V6Room)
            {
                _cafeRoom = V6RoomPivot();
                _walkW = -1;                                   // v6에서 나오면 다시 계산
                return _walk = _cafeRoom != null ? _cafeRoom.walk : new List<Vector2>();
            }
            if (_walkW != S.Layout.Width || _walkH != S.Layout.Height || _walkV4 != V4Room)
            {
                _walkW = S.Layout.Width; _walkH = S.Layout.Height; _walkV4 = V4Room;
                // v4는 방만 있는 그림 → 정원 길·나무·시설·마을 자리 데이터가 비어 있어 바깥 연출이 모두 꺼짐
                string key = V4Room ? $"room_v4_{_walkW}x{_walkH}" : $"room_td_{_walkW}x{_walkH}";
                _cafeRoom = _layout.rooms != null ? _layout.rooms.Find(x => x.key == key) : null;
                _walk = _cafeRoom != null && _cafeRoom.walk != null && _cafeRoom.walk.Count > 0 ? StraightenAtBridge(_cafeRoom) : new List<Vector2>();
            }
            return _walk;
        }

        /// <summary>
        /// 다리 위는 다리 가운데로 곧게 (2026-11-06 Unity 확인: 돌길이 다리로 비스듬히 들어가서, 다리 끝에서 손님 몸이 물 위로 삐져나왔음).
        /// 개울 줄에서 ±BridgeHold는 다리 x 그대로, 그 바깥 BridgeBlend 동안 원래 길로 이어 붙임. 데이터(sprite_layout)는 그대로 둠.
        /// </summary>
        private const float BridgeHold = 18f, BridgeBlend = 24f;

        private static List<Vector2> StraightenAtBridge(RoomPivot room)
        {
            var w = new List<Vector2>(room.walk);
            var st = room.stream;
            if (!room.hasLife || st == null || st.Count < 2) return w;
            float bx = room.bridgeX, sy = st[0].y;
            for (int i = 1; i < st.Count; i++)
                if (st[i].x >= bx) { float u = Mathf.InverseLerp(st[i - 1].x, st[i].x, bx); sy = Mathf.Lerp(st[i - 1].y, st[i].y, u); break; }
            for (int i = 0; i < w.Count; i++)
            {
                float dy = Mathf.Abs(w[i].y - sy);
                if (dy >= BridgeHold + BridgeBlend) continue;
                float k = dy <= BridgeHold ? 1f : 1f - (dy - BridgeHold) / BridgeBlend;
                w[i] = new Vector2(Mathf.Lerp(w[i].x, bx, k), w[i].y);
            }
            return w;
        }

        /// <summary>지금 바닥 크기의 카페 방 데이터 (정원 길·벤치·화단·개울). 집을 보고 있어도 카페 것.</summary>
        private RoomPivot CafeRoom { get { GardenWalk(); return _cafeRoom; } }

        /// <summary>정원 길에서 y가 가장 가까운 점 번호 (0 = 아래 끝).</summary>
        private int WalkIndexNear(float y)
        {
            var w = GardenWalk();
            int best = 0;
            for (int i = 1; i < w.Count; i++) if (Mathf.Abs(w[i].y - y) < Mathf.Abs(w[best].y - y)) best = i;
            return best;
        }

        /// <summary>정원 길 위쪽(계단)에서 아래로 j번 점까지 (나갈 때 방향).</summary>
        private void AddWalkDown(Walker a, int j)
        {
            var w = GardenWalk();
            for (int i = w.Count - 1; i >= j; i--) a.Path.Add(w[i]);
        }

        /// <summary>정원 길 j번 점에서 위로 계단까지.</summary>
        private void AddWalkUp(Walker a, int j)
        {
            var w = GardenWalk();
            for (int i = j; i < w.Count; i++) a.Path.Add(w[i]);
        }

        /// <summary>정원 길 아래 끝 → 발매트 (들어올 때). 나갈 때는 거꾸로.</summary>
        private void AddGardenWalk(Walker a, bool leaving)
        {
            var w = GardenWalk();
            if (!leaving) { for (int i = 1; i < w.Count; i++) a.Path.Add(w[i]); a.Path.Add(MatPos); }
            else { for (int i = w.Count - 1; i >= 0; i--) a.Path.Add(w[i]); a.Path.Add(OutsidePos); }
        }

        /// <summary>손님이 나타나고 사라지는 곳: 정원 길 아래 끝 (그림 밖으로 살짝).</summary>
        private Vector2 OutsidePos => GardenWalk().Count > 0 ? GardenWalk()[0] + new Vector2(0f, -10f)
            : _layout.garden > 0
            ? new Vector2(MatPos.x, -(S.Layout.Height * CD + _layout.porch + _layout.garden + 8))
            : CellCenter(new Cell(EntranceCell.X, EntranceCell.Y + 1));
        private const float FadeDistance = 36f;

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

        // 테이블 바로 뒤(앞에 테이블) 자리는 손님을 테이블 쪽으로 당겨 그림 (2026-11-06, 사용자 "손님·가구 크기 안 맞음"):
        // 테이블 윗면(높이 16px)이 손님 아랫몸을 가려 '테이블에 앉은' 모습. 그리기 순서는 그대로(테이블이 손님보다 앞).
        private const float TuckIn = 17f, V4TuckIn = 2f;
        private static float Tuck(CafeLayout L, Cell seat) => L.IsTable(new Cell(seat.X, seat.Y + 1)) ? TuckIn : 0f;

        // 앉은 손님이 테이블 쪽을 보게 (2026-11-06 Unity 확인: 테이블 앞·옆 자리 손님이 정면을 봐서 테이블을 등지고 앉은 모습이었음).
        // 순서는 ChairFacingId와 같음: 뒤 자리(앞에 테이블) → 앞모습, 옆 자리 → 옆모습, 앞 자리(뒤에 테이블) → 뒷모습.
        private enum SeatFace { Front, Right, Left, Back }

        private static SeatFace FaceOf(CafeLayout L, Cell seat)
        {
            if (L.IsTable(new Cell(seat.X, seat.Y + 1))) return SeatFace.Front;
            if (L.IsTable(new Cell(seat.X + 1, seat.Y))) return SeatFace.Right;
            if (L.IsTable(new Cell(seat.X - 1, seat.Y))) return SeatFace.Left;
            if (L.IsTable(new Cell(seat.X, seat.Y - 1))) return SeatFace.Back;
            return SeatFace.Front;
        }

        /// <summary>옆·앞 자리 손님도 테이블 쪽으로 조금 당김 (뒤 자리 TuckIn처럼 '테이블에 앉은' 모습).</summary>
        private const float SideTuck = 6f, BackTuck = 6f;

        private Vector2 SitPos(Cell seat)
        {
            // v4 방(Gemini 테이블)은 윗면이 두껍고 의자 판이 높아 17px 당기면 손님이 테이블에 묻혀 머리 윗부분만 보였음 (2026-11-07 다시 확인)
            float tuck = Tuck(S.Layout, seat);
            if (V4Room && tuck > 0f) tuck = V4TuckIn;
            var off = new Vector2(0f, SeatLift(seat) - tuck);
            switch (FaceOf(S.Layout, seat))
            {
                case SeatFace.Right: off.x += SideTuck; break;
                case SeatFace.Left: off.x -= SideTuck; break;
                case SeatFace.Back: off.y += BackTuck; break;
            }
            return CellCenter(seat) + off;
        }

        private bool IsPresent(Visit v)
        {
            foreach (var x in S.Visits) if (x == v) return true;
            return false;
        }

        private void UpdateActors(float dt)
        {
            foreach (var v in S.Visits)
            {
                if (FindActor(v) != null) continue;
                var a = new Actor { Visit = v, GuestId = v.Guest.id, Pos = OutsidePos, Alpha = 0f, Seat = v.Seat, HasGoal = true };
                AddGardenWalk(a, false);
                AddPath(a, EntranceCell, a.Seat, SitPos(a.Seat));
                _actors.Add(a);
            }

            foreach (var a in _actors)
            {
                if (a.Leaving || IsPresent(a.Visit)) continue;
                a.Leaving = true;
                a.Unserved = _unservedVisits.Remove(a.Visit);
                var from = IsAt(a, SitPos(a.Seat)) ? a.Seat : CellOf(a.Pos);
                a.Path.Clear();
                AddPath(a, from, EntranceCell, MatPos);
                var cr = CafeRoom;
                if (cr != null && cr.hasLife && _benchUser == null && !a.Unserved && (a.Visit.GardenGift || UnityEngine.Random.value < BenchChance))   // 정원 선물 받은 손님은 꼭 쉬었다 감
                {
                    // 정원 생기: 다 먹은 손님이 가끔 벤치에 잠깐 앉았다 감 (연출만)
                    _benchUser = a; a.Rest = 1; a.RestIndex = WalkIndexNear(cr.bench.y);
                    AddWalkDown(a, a.RestIndex);
                    a.Path.Add(cr.bench);
                }
                else AddGardenWalk(a, true);
            }

            for (int k = _actors.Count - 1; k >= 0; k--)
            {
                var a = _actors[k];
                // 바깥(테라스·정원 길)에서는 두 배로 빨리 — 주문까지 걸리는 시간이 너무 늘지 않게
                bool outside = a.Pos.y < -(S.Layout.Height * CD + _layout.porch);
                // 마을 길(정원 아래, 2026-11-05)은 더 빨리 — 길이 길어져도 주문까지 시간이 거의 그대로
                var crv = CafeRoom;
                bool inVillage = crv != null && crv.villageTop < 0f && a.Pos.y < crv.villageTop;
                Step(a, WalkSpeed * (inVillage ? 4f : outside ? 2f : 1f) * dt);
                if (a.Leaving && a.Rest == 1 && a.Path.Count == 0) { a.Rest = 2; a.RestTimer = BenchSeconds; }
                else if (a.Leaving && a.Rest == 2 && (a.RestTimer -= dt) <= 0f)
                {
                    a.Rest = 3;
                    if (_benchUser == a) _benchUser = null;
                    var w = GardenWalk();
                    for (int i = Mathf.Min(a.RestIndex, w.Count - 1); i >= 0; i--) a.Path.Add(w[i]);
                    a.Path.Add(OutsidePos);
                }
                if (a.Leaving)
                {
                    if (a.Path.Count <= 1 && (a.Pos - OutsidePos).magnitude < FadeDistance) a.Alpha = Mathf.MoveTowards(a.Alpha, 0f, dt * 2.5f);
                    if (a.Path.Count == 0 && a.Alpha <= 0f) { if (_benchUser == a) _benchUser = null; _actors.RemoveAt(k); }
                }
                else
                {
                    a.Alpha = Mathf.MoveTowards(a.Alpha, 1f, dt * 4f);
                    if (!a.Arrived && a.HasGoal && a.Path.Count == 0) { a.Arrived = true; S.MarkArrived(a.Visit); }
                }
            }
        }

        /// <summary>길을 따라 dist만큼 이동 (좌우 방향도 기억).</summary>
        private static void Step(Walker w, float dist)
        {
            while (dist > 0f && w.Path.Count > 0)
            {
                var d = w.Path[0] - w.Pos;
                float m = d.magnitude;
                if (Mathf.Abs(d.x) > 0.5f) w.FacingRight = d.x > 0f;
                if (Mathf.Abs(d.y) > 0.5f) w.FacingAway = d.y > 0f;   // 옆으로만 걸을 땐 앞뒤를 그대로
                if (m > 0.5f) w.Sideways = Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.2f;
                if (m <= dist) { w.Pos = w.Path[0]; w.Path.RemoveAt(0); dist -= m; w.Traveled += m; }
                else { w.Pos += d / m * dist; w.Traveled += dist; dist = 0f; }
            }
        }

        private static bool IsAt(Walker a, Vector2 p) => (a.Pos - p).sqrMagnitude < 0.5f;

        private Cell CellOf(Vector2 pos) => new Cell(Mathf.FloorToInt(pos.x / CW), Mathf.FloorToInt(-pos.y / CD));

        /// <summary>from → to 길을 찾아 이어 붙인다. 마지막은 칸 가운데 대신 실제 도착점.</summary>
        private void AddPath(Walker a, Cell from, Cell to, Vector2 finalPos)
        {
            var cells = GridPath.Find(from, to, Walkable);
            if (cells != null && cells.Count > 0)
            {
                foreach (var c in cells) a.Path.Add(CellCenter(c));
                a.Path[a.Path.Count - 1] = finalPos;
            }
            else a.Path.Add(finalPos);
        }

        /// <summary>앞 데크(바닥 바로 아래 줄)와 그 바깥 한 칸.</summary>
        private bool IsLanding(Cell c) =>
            (c.Y == S.Layout.Height && c.X >= 0 && c.X < S.Layout.Width) || (c.Y == S.Layout.Height + 1 && c.X == EntranceCell.X);

        /// <summary>걸어갈 수 있는 칸: 빈 바닥·러그·앞 데크. 가구·테이블 칸은 돌아간다.</summary>
        private bool Walkable(Cell c)
        {
            if (IsLanding(c)) return true;
            if (!S.Layout.InBounds(c) || S.Layout.IsTable(c) || S.Layout.Reserved.Contains(c)) return false;
            var f = S.Layout.FurnitureAt(c);
            return f == null || (_pivots.TryGetValue(f, out var pv) && pv.flat);
        }

        private bool IsSettled(Actor a) => !a.Leaving && a.HasGoal && a.Path.Count == 0;

        private int ActorDepth(Actor a)
        {
            if (!a.Leaving && a.Path.Count <= 1) return a.Seat.Y;
            return Mathf.FloorToInt(-a.Pos.y / CD);
        }

        private void DrawActor(Actor a)
        {
            bool moving = a.Path.Count > 0;
            // 옆으로 걸으면 옆모습(왼쪽을 봄 → 오른쪽이면 뒤집기), 위로 걸으면 뒷모습, 그 밖엔 앞모습. 그림이 없으면 앞모습 (2026-11-05)
            Sprite side = moving && a.Sideways ? GuestSprite(a.GuestId + "_side") : null;
            var g = side ?? (moving && a.FacingAway ? GuestSprite(a.GuestId + "_back") : null) ?? GuestSprite(a.GuestId);
            bool flip = moving && a.FacingRight;
            if (!moving && IsSettled(a))
            {
                // 자리에 앉으면 테이블 쪽을 봄 (옆모습은 왼쪽을 보는 그림 → 오른쪽 테이블이면 뒤집기)
                var face = FaceOf(S.Layout, a.Seat);
                var seated = face == SeatFace.Back ? GuestSprite(a.GuestId + "_back")
                    : face == SeatFace.Front ? null : GuestSprite(a.GuestId + "_side");
                if (seated != null) { g = seated; flip = face == SeatFace.Right; }
            }
            if (g == null || a.Alpha <= 0f) return;
            float phase = (a.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            var scale = moving && phase < 0.12f ? new Vector2(1.08f, 0.9f) : Vector2.one;
            if (!moving && IsSettled(a) && a.Visit.Phase == VisitPhase.Eating) lift = Bob(a.Visit.Id, 1.6f);
            var tint = Color.white;
            tint.a = a.Alpha;
            if (!IsSettled(a) && a.Rest != 2) DrawGroundShadow(a.Pos, lift, ActorDepth(a) * 10 + 4, a.Alpha);   // 걷는 동안만 (앉으면 의자 그림자)
            Put(g, a.Pos + new Vector2(0f, lift), ActorDepth(a) * 10 + 5, tint, scale, flip);   // 오른쪽으로 걸을 땐 뒤집기
        }

        private static float Bob(int seed, float speed) =>
            Mathf.FloorToInt(Time.time * speed + seed * 0.37f) % 2 == 0 ? 0f : 1f;

        // ---------------------------------------------------------------- 사장님 (카피바라): 서빙할 때 손님 자리까지 걸어감 (연출)

        private readonly Walker _owner = new Walker();
        private bool _ownerPlaced;
        private readonly Queue<Cell> _deliveries = new Queue<Cell>();
        private readonly HashSet<Payment> _seenPayments = new HashSet<Payment>();
        private float _ownerWait;
        private const float OwnerSpeed = 130f;
        /// <summary>사장님 정원 나들이: 0 없음, 1 화단으로 가는 중, 2 물 주는 중, 3 돌아오는 중.</summary>
        private int _ownerGarden;
        private float _ownerIdle, _ownerWater;
        private const float OwnerIdleSeconds = 8f;

        /// <summary>사장님 쉬는 자리: 앞 데크 왼쪽, 카운터 옆.</summary>
        private Cell OwnerHome => new Cell(Mathf.Min(1, S.Layout.Width - 1), S.Layout.Height);

        private void UpdateOwner(float dt)
        {
            if (ShiftOn) { SyncShiftOwner(); return; }   // v5: 사장님 위치는 영업 규칙이 정함
            if (!_ownerPlaced) { _owner.Pos = CellCenter(OwnerHome); _ownerPlaced = true; }
            // 새 결제(= 방금 서빙) → 그 손님 자리로 배달 (그릇 팁은 제외)
            foreach (var p in S.Payments)
            {
                if (!_seenPayments.Add(p)) continue;
                FxForPayment(p);                                   // 코인·하트·반짝임 (2026-11-06)
                if (p.Dish) continue;
                if (_deliveries.Count < 4) _deliveries.Enqueue(p.Seat);
            }
            _seenPayments.RemoveWhere(p => !S.Payments.Contains(p));

            // 정원 생기: 한가하면 화단에 물 주러 감. 배달이 생기면 바로 돌아옴 (연출만)
            if (_deliveries.Count > 0 && (_ownerGarden == 1 || _ownerGarden == 2 || _ownerGarden == 4 || _ownerGarden == 5))
            {
                _owner.Path.Clear();
                if (IsOutside(_owner.Pos)) OwnerBackToMat();
                _ownerGarden = 3; _walkFacility = null;
            }
            if (_owner.Path.Count > 0) { Step(_owner, OwnerSpeed * (IsOutside(_owner.Pos) ? 1.6f : 1f) * dt); return; }
            // 누른 곳으로 걸어간 사장님(2026-11-06): 잠깐 머물다(5초) 원래 자리로
            if (_ownerGarden == 4)
            {
                _ownerGarden = 5;
                if (_walkFacility != null) { _arrivedFacility = _walkFacility; _walkFacility = null; }   // 시설 앞 도착 → GameGui가 창을 엶
            }
            // 누른 곳에 그대로 머묾 (2026-11-06 사용자 "자유롭게 다닐 수 있어야" — 5초 뒤 카운터로 돌아오니 매번 입구에서 출발해 보였음).
            // 돌아오는 건 배달이 생겼을 때만(위에서 처리), 다음에 누르면 지금 자리에서 출발
            if (_ownerGarden == 5) return;
            if (_ownerGarden == 1) { _ownerGarden = 2; _ownerWater = 3.5f; _owner.FacingRight = false; }
            if (_ownerGarden == 2)
            {
                if ((_ownerWater -= dt) > 0f) return;
                _ownerGarden = 3;
                OwnerBackToMat();
                return;
            }
            if (_ownerGarden == 3) _ownerGarden = 0;
            if (_ownerWait > 0f) { _ownerWait -= dt; return; }
            var here = CellOf(_owner.Pos);
            var cr = CafeRoom;
            if (_deliveries.Count == 0 && here == OwnerHome && cr != null && cr.hasLife && S.EditSpace == CafeSpace.Cafe)
            {
                if ((_ownerIdle += dt) > OwnerIdleSeconds)
                {
                    _ownerIdle = 0f; _ownerGarden = 1;
                    AddPath(_owner, here, EntranceCell, MatPos);
                    AddWalkDown(_owner, WalkIndexNear(cr.bed.y));
                    _owner.Path.Add(cr.bed);
                }
                return;
            }
            _ownerIdle = 0f;
            if (_deliveries.Count > 0)
            {
                var seat = _deliveries.Dequeue();
                var goal = DeliveryCell(seat);
                AddPath(_owner, here, goal, CellCenter(goal));
                _ownerWait = 0.35f;   // 도착해서 잠깐 내려놓기
            }
            else if (here != OwnerHome)
            {
                AddPath(_owner, here, OwnerHome, CellCenter(OwnerHome));
            }
        }

        /// <summary>배달할 때 설 칸: 손님 테이블 앞(아래) 칸 → 손님 옆 칸 → 그 밖에 걸을 수 있는 가까운 칸.</summary>
        private Cell DeliveryCell(Cell seat)
        {
            Cell? table = S.Layout.SetTableOf(seat);
            if (!table.HasValue)
                foreach (var n in new[] { new Cell(seat.X, seat.Y + 1), new Cell(seat.X + 1, seat.Y), new Cell(seat.X - 1, seat.Y), new Cell(seat.X, seat.Y - 1) })
                    if (S.Layout.IsTable(n)) { table = n; break; }
            var tries = new List<Cell>();
            if (table.HasValue) tries.Add(new Cell(seat.X, table.Value.Y + 1));
            tries.Add(new Cell(seat.X, seat.Y + 2));
            tries.Add(new Cell(seat.X - 1, seat.Y)); tries.Add(new Cell(seat.X + 1, seat.Y));
            foreach (var c in tries) if (S.Layout.InBounds(c) && Walkable(c)) return c;
            return EntranceCell;
        }

        private void DrawOwner()
        {
            bool moving = ShiftOn ? _shiftOwnerMoving : _owner.Path.Count > 0;
            // 걸을 때: 옆 → 걷는 옆모습(왼쪽을 봄), 위로 → 뒷모습, 아래로 → 앞모습 (Gemini, 2026-11-05). 서 있을 땐 앉은 옆모습 그대로
            string view = !moving ? null : _owner.Sideways ? "owner_side" : _owner.FacingAway ? "owner_back" : "owner_front";
            float phase = (_owner.Traveled % HopLength) / HopLength;
            Sprite sp = null;
            if (ShiftOn) sp = ShiftOwnerSprite(ref view, moving, phase);   // v6 영업: 쟁반·걷기 두 번째 발·내리기·기뻐하기 (그림이 있으면)
            sp = sp ?? (view != null ? OwnerHatSprite(view) : null) ?? OwnerHatSprite("owner_base");   // 단골 축하 모자 (2026-11-08)
            if (sp == null) return;
            bool flip = (moving || ShiftOn) && _owner.FacingRight && (view == null || view.EndsWith("side"));
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : Bob(3, 0.8f);
            int depth = Mathf.FloorToInt(-_owner.Pos.y / CD);
            // 그림은 왼쪽을 봄 → 오른쪽으로 갈 때 뒤집기
            DrawGroundShadow(_owner.Pos, lift, depth * 10 + 5, 1f);
            if (_ownerGarden == 2)
            {
                var drop = FxSprite(Mathf.FloorToInt(Time.time * 4f) % 2 == 0 ? "drops_0" : "drops_1", 0.5f, 0f, true);
                if (drop != null) Put(drop, _owner.Pos + new Vector2(-20f, 2f), depth * 10 + 7, Color.white);
            }
            Put(sp, _owner.Pos + new Vector2(0f, lift), depth * 10 + 6, Color.white, null, flip);
            // 영업 중 손님 뒤에 가려지면 위에 옅게 한 번 더 (실루엣) — 어디 있는지 잃지 않게 (2026-11-09)
            if (ShiftOn && OwnerHiddenByGuest(depth)) Put(sp, _owner.Pos + new Vector2(0f, lift), FxOrder - 10, new Color(1f, 1f, 1f, 0.38f), null, flip);
        }

        private Vector2 _tapMark; private float _tapMarkTime = -10f;

        private bool IsOutside(Vector2 p) => p.y < -(S.Layout.Height * CD + _layout.porch) + 2f;

        /// <summary>누른 땅으로 사장님이 걸어감 (연출만). 카페 안 = 칸 길 찾기, 바깥 = 정원·마을 길을 따라. 배달 중이면 무시.</summary>
        public void WalkOwnerTo(Vector2 gui)
        {
            if (_cam == null || !Active || S.EditSpace != CafeSpace.Cafe || _deliveries.Count > 0 || _ownerWait > 0f) return;
            if (_ownerGarden == 1 || _ownerGarden == 2) return;     // 물 주는 중엔 그대로
            var w = GuiToWorld(gui);
            var cell = new Cell(Mathf.FloorToInt(w.x / CW), Mathf.FloorToInt(-w.y / CD));
            bool inCafe = w.y <= 0f && S.Layout.InBounds(cell);
            bool outside = !inCafe && w.y < -(S.Layout.Height * CD + _layout.porch);
            if (!inCafe && !outside) return;                        // 벽·앞 데크 = 그냥 둠
            if (inCafe && !Walkable(cell)) return;
            var walk = GardenWalk();
            if (outside && walk.Count == 0) return;
            if (_bg != null && _bg.sprite != null)                    // 장면 밖으로는 안 감
            {
                var bb = _bg.sprite.bounds;
                w.x = Mathf.Clamp(w.x, bb.min.x + 12f, bb.max.x - 12f);
                w.y = Mathf.Max(w.y, bb.min.y + 10f);
            }
            _owner.Path.Clear(); _ownerIdle = 0f;
            bool ownerOut = IsOutside(_owner.Pos);
            if (inCafe)
            {
                if (ownerOut) { OwnerBackToMat(); AddPath(_owner, EntranceCell, cell, CellCenter(cell)); }
                else AddPath(_owner, CellOf(_owner.Pos), cell, CellCenter(cell));
            }
            else
            {
                if (!ownerOut) AddPath(_owner, CellOf(_owner.Pos), EntranceCell, MatPos);
                // 바깥: 걷기 격자로 길 찾기 (막힌 곳을 누르면 가장 가까운 땅까지). 격자가 없으면 예전처럼 정원 길을 따라
                int keep = _owner.Path.Count;
                if (AddOutsidePath(_owner, ownerOut ? _owner.Pos : MatPos, w)) { if (_owner.Path.Count > keep) w = _owner.Path[_owner.Path.Count - 1]; }
                else
                {
                    _owner.Path.RemoveRange(keep, _owner.Path.Count - keep);
                    int to = WalkIndexNear(w.y);
                    if (!ownerOut) AddWalkDown(_owner, to);
                    else
                    {
                        int from = WalkIndexNear(_owner.Pos.y);
                        if (from >= to) for (int i = from; i >= to; i--) _owner.Path.Add(walk[i]);
                        else for (int i = from; i <= to; i++) _owner.Path.Add(walk[i]);
                    }
                    _owner.Path.Add(w);
                }
            }
            _ownerGarden = 4; _walkFacility = null;
            _tapMark = inCafe ? CellCenter(cell) : w; _tapMarkTime = Time.unscaledTime;
        }

        /// <summary>사장님 머리 위 (IMGUI) — GameGui가 배달 중인 메뉴를 띄울 때 씀.</summary>
        public Vector2 OwnerHeadGui => WorldToGui(_owner.Pos + new Vector2(0f, 58f));
        public bool OwnerDelivering => _owner.Path.Count > 0 && _ownerWait > 0f;

        // ---------------------------------------------------------------- GameGui가 쓰는 것

        public bool IsVisitSettled(Visit v)
        {
            var a = v != null ? FindActor(v) : null;
            return a != null && IsSettled(a);
        }

        public Vector2 GuiAboveVisit(Visit v)
        {
            var a = FindActor(v);
            var feet = a != null ? a.Pos : SitPos(v.Seat);
            // 테이블 앞 자리(뒷모습) 손님은 말풍선을 머리 옆으로 — 위로 띄우면 테이블 건너 뒤 자리 손님 얼굴을 덮었음 (2026-11-06 Unity 확인)
            if ((a == null || IsSettled(a)) && FaceOf(S.Layout, v.Seat) == SeatFace.Back)
                return WorldToGui(feet + new Vector2(24f, 34f));
            return WorldToGui(feet + new Vector2(0f, 46f));
        }

        /// <summary>빈 그릇 자리: 좌석에 붙은 테이블 윗면, 좌석 쪽 가장자리. 테이블이 없으면 좌석 위.</summary>
        public Vector2 GuiDishNear(Cell seat)
        {
            var L = S.Layout;
            Cell? t = null;
            foreach (var n in new[] { new Cell(seat.X, seat.Y + 1), new Cell(seat.X + 1, seat.Y), new Cell(seat.X - 1, seat.Y), new Cell(seat.X, seat.Y - 1) })
                if (L.IsTable(n)) { t = n; break; }
            if (!t.HasValue) return WorldToGui(CellCenter(seat) + new Vector2(0f, 14f));
            var tc = CellCenter(t.Value);
            var toward = (CellCenter(seat) - tc) * 0.3f;
            return WorldToGui(tc + toward + new Vector2(0f, DishOnTableY));
        }

        /// <summary>테이블 윗면 높이 (칸 바닥에서 위로, 월드 px). 미리보기 그림으로 맞춤.</summary>
        private const float DishOnTableY = 14f;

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
            r.flipX = flipX;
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

        /// <summary>사장님이 모자를 쓰고 있으면 Hats/{모자}/ 그림(tools/design/owner_hats.py), 없으면 원래 그림.</summary>
        private Sprite OwnerHatSprite(string id)
        {
            string hat = S.OwnerHat;
            return (!string.IsNullOrEmpty(hat) ? OwnerSprite("Hats/" + hat + "/" + id) : null) ?? OwnerSprite(id);
        }

        private Sprite OwnerSprite(string id)
        {
            if (_sprites.TryGetValue("o:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Owner/" + id);
            s = tex == null ? null : MakeSprite("o:" + id, tex, tex.width / 2f, 1f);
            _sprites["o:" + id] = s;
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

        private static readonly Color ShadowIndoor = new Color(90f / 255f, 60f / 255f, 40f / 255f, 52f / 255f);
        private static readonly Color ShadowOutdoor = new Color(38f / 255f, 58f / 255f, 62f / 255f, 0.28f);

        /// <summary>발밑 그림자 (2026-11-05 도트 규칙: 바닥 색을 어둡게 — 실내는 따뜻하게, 바깥은 차갑게). 폴짝 뛰면 작아짐.</summary>
        private void DrawGroundShadow(Vector2 feet, float lift, int order, float alpha)
        {
            bool outside = feet.y < -(S.Layout.Height * CD + _layout.porch);
            var c = outside ? ShadowOutdoor : ShadowIndoor;
            c.a *= alpha;
            float k = 1f - Mathf.Clamp01(lift / 12f) * 0.3f;
            Put(_groundShadow, feet + new Vector2(2f, 0f), order, c, new Vector2(k, k));
        }

        /// <summary>흰 타원 (발밑 그림자). 색은 SpriteRenderer.color로.</summary>
        private static Sprite MakeEllipse(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(u * u + v * v <= 1f ? 255 : 0));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>테두리가 진한 흰 사각형 (칸·벽 칸 표시). 색은 SpriteRenderer.color로.</summary>
        private static Sprite MakeRect(int w, int h, Vector2 pivot)
        {
            w = Mathf.Max(2, w); h = Mathf.Max(2, h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 2 || y < 2 || x >= w - 2 || y >= h - 2;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(border ? 255 : 150));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 1f, 0, SpriteMeshType.FullRect);
        }
    }
}

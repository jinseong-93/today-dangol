using System.Collections.Generic;
using System.Text;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 프로토타입 화면 전체를 IMGUI(OnGUI)로 그린다. 아트·씬·프리팹 없이 도형만 사용.
    /// 세로 화면 기준: 상단 HUD → 카페 격자 → 자리 상태(힌트) → 대기 손님·제작 → 보관함.
    /// </summary>
    public class GameGui : MonoBehaviour
    {
        private enum Panel { None, Shop, Book, Upgrade, Expand, Debug }

        private GameController _c;
        private Panel _panel = Panel.None;
        private Vector2 _scroll;

        // 선택 상태
        private int _selectedInventory = -1;
        private Cell? _selectedPlaced;
        private bool _guestSelected;

        // 그리기 자원
        private Texture2D _circle;
        private readonly SpriteLibrary _sprites = new SpriteLibrary();
        // 화면 종류: 쿼터뷰 방(기본) / 격자+도형(명세의 네모 프로토타입) / 격자+도트. 디버그 패널에서 바꿈
        private enum View { Room, GridShapes, GridSprites }
        private View _view = View.Room;
        private bool _useSprites => _view != View.GridShapes;
        private CafeRoomView _room;
        private Font _font;
        private bool _fontTried;
        private int _stylesForHeight = -1;
        private GUIStyle _label, _labelCenter, _small, _smallCenter, _title, _button, _box, _bubble, _bold, _buttonText;
        private Font _fontBold;

        private static readonly Color Bg = new Color(0.98f, 0.95f, 0.90f);
        private static readonly Color FloorA = new Color(0.93f, 0.88f, 0.80f);
        private static readonly Color FloorB = new Color(0.90f, 0.84f, 0.75f);
        private static readonly Color TableColor = new Color(0.55f, 0.38f, 0.25f);
        private static readonly Color Ink = new Color(0.22f, 0.17f, 0.13f);
        private static readonly Color[] SeatTints =
        {
            new Color(0.95f, 0.55f, 0.35f, 0.18f), new Color(0.35f, 0.60f, 0.95f, 0.18f),
            new Color(0.40f, 0.80f, 0.45f, 0.18f), new Color(0.80f, 0.45f, 0.85f, 0.18f)
        };

        private GameSession S => _c.Session;

        // 방 화면 아래 영역 (화면 높이 비율). 아래부터 가구 바 → 정보 줄 → 카운터 순으로 쌓고, 남는 세로는 전부 카페에
        private const float BottomPadH = 0.015f, BarH = 0.088f, InfoH = 0.038f, GapH = 0.005f, CounterH = 0.13f;
        private static float BarStackTop(float H) => H - (BottomPadH + BarH + GapH + InfoH) * H;
        private static float CounterTop(float H) => BarStackTop(H) - (GapH * 2 + CounterH) * H;
        private string T(string key) => S.Db.Texts.Get(key);

        private void Awake()
        {
            _c = GetComponent<GameController>();
            _circle = MakeCircle(64);
            _room = GetComponent<CafeRoomView>();
            if (_room == null) _room = gameObject.AddComponent<CafeRoomView>();
        }

        // ================================================================== 공통

        private void EnsureStyles()
        {
            if (!_fontTried)
            {
                _fontTried = true;
                // 한글 도트 폰트 Galmuri (SIL OFL 1.1, Resources/Fonts). 없으면 OS 한글 폰트
                _font = Resources.Load<Font>("Fonts/Galmuri11");
                _fontBold = Resources.Load<Font>("Fonts/Galmuri11-Bold");
                if (_font == null) _font = FindKoreanFont();
                if (_fontBold == null) _fontBold = _font;
                Font.textureRebuilt += OnFontTextureRebuilt;
            }
            if (_stylesForHeight == Screen.height) return;
            _stylesForHeight = Screen.height;
            _fitStyles.Clear();
            _balloonStyle = null;
            // 도트 폰트는 12px의 정수배에서 가장 또렷함 (1920 높이 → 36)
            int unit = 12 * Mathf.Max(1, Mathf.RoundToInt(Screen.height / 720f));
            int fs = unit;
            int small = Mathf.Max(12, unit - 12);

            GUIStyle Make(GUIStyle baseStyle, int size, TextAnchor anchor, bool wrap = true, Font font = null)
            {
                var s = new GUIStyle(baseStyle) { fontSize = size, alignment = anchor, wordWrap = wrap, richText = true };
                s.font = font != null ? font : _font;
                SetTextColor(s, Ink);
                return s;
            }

            _label = Make(GUI.skin.label, fs, TextAnchor.MiddleLeft);
            _labelCenter = Make(GUI.skin.label, fs, TextAnchor.MiddleCenter);
            _small = Make(GUI.skin.label, small, TextAnchor.MiddleLeft);
            _smallCenter = Make(GUI.skin.label, small, TextAnchor.MiddleCenter);
            _title = Make(GUI.skin.label, fs + 12, TextAnchor.MiddleLeft, true, _fontBold);
            _bold = Make(GUI.skin.label, fs, TextAnchor.MiddleLeft, false, _fontBold);
            _button = Make(GUI.skin.button, fs, TextAnchor.MiddleCenter);
            SetTextColor(_button, Color.white);
            _buttonText = Make(GUI.skin.label, fs, TextAnchor.MiddleCenter, false, _fontBold);
            _buttonText.clipping = TextClipping.Overflow;
            _box = new GUIStyle(GUI.skin.box);
            _bubble = Make(GUI.skin.box, small, TextAnchor.MiddleLeft);
            SetTextColor(_bubble, Ink);
            _bubble.padding = new RectOffset(fs / 2, fs / 2, fs / 4, fs / 4);
            SetFontPoint();
        }

        /// <summary>
        /// 모든 상태(평소·마우스 올림·누름·포커스)의 글자색을 같게. Unity 기본 스타일은 마우스를 올리면 글자색이 밝아져서
        /// 흰 말풍선 위 글자가 안 보이는 문제가 있었음.
        /// </summary>
        private static void SetTextColor(GUIStyle s, Color c)
        {
            s.normal.textColor = c; s.hover.textColor = c; s.active.textColor = c; s.focused.textColor = c;
            s.onNormal.textColor = c; s.onHover.textColor = c; s.onActive.textColor = c; s.onFocused.textColor = c;
        }

        private void OnDestroy() => Font.textureRebuilt -= OnFontTextureRebuilt;
        private void OnFontTextureRebuilt(Font f) { if (f == _font || f == _fontBold) SetFontPoint(); }

        /// <summary>도트 폰트 글자 텍스처를 번지지 않게.</summary>
        private void SetFontPoint()
        {
            foreach (var f in new[] { _font, _fontBold })
                if (f != null && f.material != null && f.material.mainTexture != null) f.material.mainTexture.filterMode = FilterMode.Point;
        }

        /// <summary>에디터·PC에서 한글이 깨지지 않도록 OS의 한글 폰트를 찾는다. (모바일 빌드 전에 TMP 폰트로 교체)</summary>
        private static Font FindKoreanFont()
        {
            string[] preferred =
            {
                "Apple SD Gothic Neo", "AppleSDGothicNeo-Regular", "AppleGothic",
                "Malgun Gothic", "맑은 고딕", "NanumGothic", "Noto Sans KR", "Noto Sans CJK KR"
            };
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var name in preferred)
            {
                if (installed.Contains(name)) return Font.CreateDynamicFontFromOSFont(name, 32);
            }
            Debug.LogWarning("[오늘의 단골] 한글 OS 폰트를 찾지 못했어요. 글자가 깨지면 알려주세요.");
            return null;
        }

        private static Texture2D MakeCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return tex;
        }

        private void Fill(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>도트 모드에서 그림이 있으면 그리고 true. 없거나 도형 모드면 false → 호출한 쪽이 도형을 그린다.</summary>
        private bool DrawSprite(Texture2D tex, Rect box, float maxScale = 1f, Color? tint = null, float gridScale = 0f)
        {
            if (!_useSprites || tex == null) return false;
            var old = GUI.color;
            if (tint.HasValue) GUI.color = tint.Value;
            var rect = gridScale > 0f ? SpriteLibrary.AtScale(tex, box, gridScale) : SpriteLibrary.FitBottom(tex, box, maxScale);
            GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, true);
            GUI.color = old;
            return true;
        }

        private void Circle(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _circle);
            GUI.color = old;
        }

        /// <summary>
        /// 도트 버튼: 밝은 조각에 색을 곱해 칠하고, 누르는 동안은 눌린 조각 + 글자 2도트 아래로.
        /// GUI.Button 대신 직접 컨트롤 ID로 처리해 눌림 상태를 알 수 있게 함 (터치도 같은 이벤트).
        /// </summary>
        private bool Button(Rect r, string text, Color color, bool enabled = true)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            bool clicked = false;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (enabled && GUI.enabled && r.Contains(e.mousePosition)) { GUIUtility.hotControl = id; e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        e.Use();
                        clicked = enabled && r.Contains(e.mousePosition);
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) e.Use();
                    break;
                case EventType.Repaint:
                    bool pressed = GUIUtility.hotControl == id && r.Contains(e.mousePosition);
                    int k = PixelSkin.Scale;
                    var tint = enabled ? color : new Color(0.78f, 0.75f, 0.72f);
                    var tex = _sprites.Ui(pressed ? "ui_button_down" : "ui_button");
                    if (tex != null) PixelSkin.Nine(r, tex, PixelSkin.ButtonSlice, k, tint);
                    else Fill(r, tint);
                    // 글자: 버튼 몸통(아래 두께 제외) 가운데, 눌리면 2도트 아래. 진한 그림자로 밝은 색 위에서도 읽힘
                    var body = new Rect(r.x, r.y + (pressed ? 2 * k : 0), r.width, r.height - 3 * k);
                    SetTextColor(_buttonText, new Color(0.23f, 0.16f, 0.12f, enabled ? 0.85f : 0.3f));
                    GUI.Label(new Rect(body.x, body.y + k, body.width, body.height), text, _buttonText);
                    SetTextColor(_buttonText, enabled ? Color.white : new Color(1f, 1f, 1f, 0.75f));
                    GUI.Label(body, text, _buttonText);
                    break;
            }
            return clicked;
        }

        /// <summary>나무 테두리 패널 (속은 종이색). 안쪽 내용 영역을 돌려준다.</summary>
        private Rect WoodPanel(Rect r, int scale = 0)
        {
            int k = scale > 0 ? scale : PixelSkin.Scale;
            var tex = _sprites.Ui("ui_wood");
            if (tex != null) PixelSkin.Nine(r, tex, PixelSkin.WoodSlice, k, Color.white);
            else { Fill(r, Wood); Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Paper); }
            float inset = 5 * k;
            return new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2);
        }

        /// <summary>얇은 종이 칸. tint로 강조색(선택 = 노랑).</summary>
        private void PaperPanel(Rect r, Color? tint = null, int scale = 0)
        {
            int k = scale > 0 ? scale : PixelSkin.Scale;
            var tex = _sprites.Ui("ui_paper");
            if (tex != null) PixelSkin.Nine(r, tex, PixelSkin.PaperSlice, k, tint ?? Color.white);
            else Fill(r, tint ?? Paper);
        }

        private static Color SpeciesColor(string species)
        {
            switch (species)
            {
                case "dog": return new Color(0.95f, 0.62f, 0.30f);
                case "rabbit": return new Color(0.95f, 0.60f, 0.72f);
                case "cat": return new Color(0.62f, 0.50f, 0.85f);
                case "penguin": return new Color(0.35f, 0.55f, 0.85f);
                default: return Color.gray;
            }
        }

        private static Color FurnitureColor(FurnitureDef f)
        {
            switch (f.theme)
            {
                case "forest": return new Color(0.55f, 0.75f, 0.50f);
                case "ocean": return new Color(0.55f, 0.75f, 0.90f);
                case "retro": return new Color(0.90f, 0.70f, 0.45f);
                default: return new Color(0.85f, 0.85f, 0.80f);
            }
        }

        /// <summary>가구 효과를 사람이 읽을 수 있게: "쿠션 · 바다 · 활기+2"</summary>
        private string Effects(FurnitureDef f)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(f.tag)) parts.Add(T("tag." + f.tag));
            if (!string.IsNullOrEmpty(f.theme)) parts.Add(T("theme." + f.theme));
            if (f.noise > 0) parts.Add(T("mood.lively") + "+" + f.noise);
            if (f.noise < 0) parts.Add(T("mood.quiet") + "+" + (-f.noise));
            if (f.light > 0) parts.Add(T("mood.bright") + "+" + f.light);
            if (f.light < 0) parts.Add(T("mood.cozy") + "+" + (-f.light));
            return string.Join(" · ", parts);
        }

        // ================================================================== 메인

        private void OnGUI()
        {
            if (_c == null || S == null) return;
            EnsureStyles();
            float W = Screen.width, H = Screen.height;
            _room.Active = _view == View.Room;
            if (_view != View.Room) Fill(new Rect(0, 0, W, H), Bg);   // 방 화면에서는 카메라가 같은 배경색으로 칠함

            bool modal = _panel != Panel.None || _c.ShowOfflinePopup;
            DrawHud(W, H, modal);
            Rect grid = DrawGrid(W, H, modal);
            // 방 화면은 자리별 글자 줄 없이 말풍선만 (손님이 앉을 때 힌트가 자동으로 뜨고, 누르면 다시 봄)
            float y = _view == View.Room ? CounterTop(H) : DrawSeatStatus(W, H, grid.yMax + H * 0.008f);
            y = _view == View.Room ? DrawOrderPanel(W, H, y, modal) : DrawQueueAndCraft(W, H, y + H * 0.006f, modal);
            if (_view == View.Room) DrawFurnitureBar(W, H, y + H * 0.008f, modal);
            else DrawInventory(W, H, y + H * 0.006f, modal);
            DrawToast(W, H);

            if (_c.ShowOfflinePopup) DrawOfflinePopup(W, H);
            else if (_panel != Panel.None) DrawPanel(W, H);
        }

        private void DrawHud(float W, float H, bool modal)
        {
            float pad = W * 0.03f;
            // 상태 칩 3개: 코인 / 단골 / 도구 레벨 (아이콘 + 숫자)
            float chipH = H * 0.05f, gap = pad * 0.5f;
            float chipY = H * 0.012f;
            float x = pad;
            x = DrawStatChip(new Rect(x, chipY, W * 0.40f, chipH), "hud_coin", $"{S.Coins:N0}") + gap;
            x = DrawStatChip(new Rect(x, chipY, W * 0.24f, chipH), "react_heart", $"{T("ui.regulars")} {S.Collection.RegularCount}") + gap;
            DrawStatChip(new Rect(x, chipY, W - pad - x, chipH), "hud_tool", $"{T("ui.level")} {S.UpgradeLevel}" + (S.IsAutomated ? $" · {T("ui.auto")}" : ""));

            string[] names = { T("ui.shop"), T("ui.book"), T("ui.upgrade"), T("ui.expand"), T("ui.debug") };
            Panel[] panels = { Panel.Shop, Panel.Book, Panel.Upgrade, Panel.Expand, Panel.Debug };
            float bw = (W - pad * 2 - pad * 0.5f * 4) / 5f;
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(pad + i * (bw + pad * 0.5f), H * 0.068f, bw, H * 0.04f);
                Color col = i == 3 && S.CanExpand ? new Color(0.85f, 0.45f, 0.30f) : new Color(0.45f, 0.33f, 0.25f);
                if (Button(r, names[i], col, !modal))
                {
                    _panel = panels[i];
                    _scroll = Vector2.zero;
                }
            }
        }

        /// <summary>나무 테두리 칩: 아이콘(정수 배율) + 굵은 글자. 오른쪽 끝 x를 돌려준다.</summary>
        private float DrawStatChip(Rect r, string icon, string text)
        {
            var inner = WoodPanel(r, Mathf.Max(1, PixelSkin.Scale - 1));
            float iconSize = 0f;
            var tex = _sprites.Icon(icon);
            if (tex != null)
            {
                float k = Mathf.Max(1f, Mathf.Floor(r.height * 0.7f / tex.height));
                iconSize = tex.width * k;
                GUI.DrawTexture(new Rect(Mathf.Round(inner.x + 2), Mathf.Round(r.center.y - tex.height * k / 2f), iconSize, tex.height * k), tex);
            }
            GUI.Label(new Rect(inner.x + iconSize + 16, r.y, inner.xMax - inner.x - iconSize - 16, r.height), text, _bold);
            return r.xMax;
        }

        private Rect DrawGrid(float W, float H, bool modal)
        {
            int gw = S.Layout.Width, gh = S.Layout.Height;
            float size = Mathf.Min(W * 0.96f, H * 0.5f);
            float cell = size / Mathf.Max(gw, gh);
            var origin = new Vector2((W - cell * gw) / 2f, H * 0.12f);
            var gridRect = new Rect(origin.x, origin.y, cell * gw, cell * gh);

            if (_view == View.Room)
            {
                // 카페가 메인: 상단 바 아래부터 카운터 위까지 전부. 방은 이 영역 안에서 가로·세로 중 맞는 쪽에 꽉 차게 가운데 정렬
                float top = H * 0.11f;
                return DrawRoomOverlay(new Rect(W * 0.01f, top, W * 0.98f, CounterTop(H) - top - GapH * H), modal);
            }

            Rect CellRect(Cell c) => new Rect(origin.x + c.X * cell, origin.y + c.Y * cell, cell, cell);
            float px = SpriteLibrary.GridScale(cell);

            // 바닥
            for (int x = 0; x < gw; x++)
            for (int y = 0; y < gh; y++)
                Fill(CellRect(new Cell(x, y)), (x + y) % 2 == 0 ? FloorA : FloorB);

            // 자리 범위 표시 (겹치는 곳은 색이 진해짐)
            var tables = S.Layout.Tables;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                for (int dx = -S.Layout.ZoneRadius; dx <= S.Layout.ZoneRadius; dx++)
                for (int dy = -S.Layout.ZoneRadius; dy <= S.Layout.ZoneRadius; dy++)
                {
                    var c = new Cell(t.X + dx, t.Y + dy);
                    if (S.Layout.InBounds(c)) Fill(CellRect(c), SeatTints[i % SeatTints.Length]);
                }
            }

            if (_useSprites) DrawGridSprites(tables, CellRect, cell, px);
            else DrawGridShapes(tables, CellRect, cell);

            // 반응 (+코인, 단골!)
            foreach (var re in S.Reactions)
            {
                var r = CellRect(re.Table);
                string text = $"+{re.Coins}" + (re.BecameRegular ? $" {T("ui.regular")}" : "");
                var bubble = new Rect(r.x - cell * 0.5f, r.y - cell * 0.55f, cell * 2f, cell * 0.5f);
                Fill(bubble, re.BecameRegular ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f, 0.9f));
                GUI.Label(bubble, $"<b>{text}</b>", _smallCenter);
            }

            // 클릭 처리 (그림 위에 투명 버튼)
            if (!modal)
            {
                for (int x = 0; x < gw; x++)
                for (int y = 0; y < gh; y++)
                {
                    var c = new Cell(x, y);
                    if (GUI.Button(CellRect(c), GUIContent.none, GUIStyle.none)) OnCellClicked(c);
                }
            }
            return gridRect;
        }

        // ---------------------------------------------------------------- 격자: 도형 모드 (명세 기본)

        private void DrawGridShapes(IReadOnlyList<Cell> tables, System.Func<Cell, Rect> cellRect, float cell)
        {
            foreach (var kv in S.Layout.Furniture)
            {
                var def = S.Db.GetFurniture(kv.Value);
                if (def == null) continue;
                var r = cellRect(kv.Key);
                var inner = new Rect(r.x + cell * 0.06f, r.y + cell * 0.06f, cell * 0.88f, cell * 0.88f);
                if (IsSelectedPlaced(kv.Key)) Fill(r, new Color(1f, 0.85f, 0.2f));
                Fill(inner, FurnitureColor(def));
                GUI.Label(new Rect(inner.x, inner.y, inner.width, inner.height * 0.5f), T(def.nameKey), _smallCenter);
                GUI.Label(new Rect(inner.x, inner.y + inner.height * 0.45f, inner.width, inner.height * 0.55f), Effects(def), _smallCenter);
            }
            for (int i = 0; i < tables.Count; i++)
            {
                var r = cellRect(tables[i]);
                Fill(new Rect(r.x + cell * 0.08f, r.y + cell * 0.08f, cell * 0.84f, cell * 0.84f), TableColor);
                var visit = S.Seats[i];
                if (visit != null)
                {
                    Circle(new Rect(r.x + cell * 0.12f, r.y + cell * 0.12f, cell * 0.76f, cell * 0.76f), SpeciesColor(visit.Guest.species));
                    GUI.Label(r, T(visit.Guest.nameKey), _smallCenter);
                }
                else DrawEmptySeatLabel(r, i);
            }
        }

        // ---------------------------------------------------------------- 격자: 도트 그림 모드

        /// <summary>
        /// 1) 그림을 위 줄부터 아래 줄 순서로 그려 키 큰 가구·손님 머리가 위 칸을 자연스럽게 덮게 하고
        /// 2) 라벨은 그림을 다 그린 뒤 맨 위에 그려 그림에 가려지지 않게 한다.
        /// </summary>
        private void DrawGridSprites(IReadOnlyList<Cell> tables, System.Func<Cell, Rect> cellRect, float cell, float px)
        {
            var items = new List<(Cell c, FurnitureDef def, int seat)>();
            foreach (var kv in S.Layout.Furniture)
            {
                var def = S.Db.GetFurniture(kv.Value);
                if (def != null) items.Add((kv.Key, def, -1));
            }
            for (int i = 0; i < tables.Count; i++) items.Add((tables[i], null, i));
            items.Sort((a, b) => a.c.Y != b.c.Y ? a.c.Y.CompareTo(b.c.Y) : a.c.X.CompareTo(b.c.X));

            foreach (var it in items)
            {
                var r = cellRect(it.c);
                var spriteBox = new Rect(r.x, r.y, cell, cell * 0.8f);
                if (it.def != null)
                {
                    if (IsSelectedPlaced(it.c)) Fill(r, new Color(1f, 0.85f, 0.2f, 0.8f));
                    if (!DrawSprite(_sprites.Furniture(it.def.id), spriteBox, gridScale: px))
                        Fill(new Rect(r.x + cell * 0.06f, r.y + cell * 0.06f, cell * 0.88f, cell * 0.7f), FurnitureColor(it.def));
                }
                else
                {
                    if (!DrawSprite(_sprites.Table(), new Rect(r.x, r.y, cell, cell * 0.92f), gridScale: px))
                        Fill(new Rect(r.x + cell * 0.08f, r.y + cell * 0.08f, cell * 0.84f, cell * 0.84f), TableColor);
                    var visit = S.Seats[it.seat];
                    if (visit != null && !DrawSprite(_sprites.Guest(visit.Guest.id), spriteBox, gridScale: px))
                        Circle(new Rect(r.x + cell * 0.12f, r.y + cell * 0.06f, cell * 0.7f, cell * 0.7f), SpeciesColor(visit.Guest.species));
                }
            }

            var labelBg = new Color(1f, 1f, 1f, 0.82f);
            foreach (var it in items)
            {
                var r = cellRect(it.c);
                if (it.def != null)
                {
                    // 두 줄: 태그·테마 / 분위기 축. 칸 너비에 맞게 글자 크기를 줄인다
                    string top = TagLine(it.def), bottom = MoodLine(it.def);
                    int lines = (top.Length > 0 ? 1 : 0) + (bottom.Length > 0 ? 1 : 0);
                    if (lines == 0) continue;
                    float lh = cell * 0.17f;
                    var strip = new Rect(r.x + 1, r.yMax - lh * lines, cell - 2, lh * lines);
                    Fill(strip, labelBg);
                    float ly = strip.y;
                    if (top.Length > 0) { FitLabel(new Rect(strip.x, ly, strip.width, lh), top); ly += lh; }
                    if (bottom.Length > 0) FitLabel(new Rect(strip.x, ly, strip.width, lh), bottom);
                }
                else
                {
                    var visit = S.Seats[it.seat];
                    if (visit == null) { DrawEmptySeatLabel(r, it.seat); continue; }
                    float lh = cell * 0.19f;
                    var tag = new Rect(r.x - cell * 0.15f, r.yMax - lh, cell * 1.3f, lh);
                    Fill(tag, labelBg);
                    FitLabel(tag, $"<b>{T(visit.Guest.nameKey)}</b>");
                }
            }
        }

        // ---------------------------------------------------------------- 쿼터뷰 방 화면 (그림은 CafeRoomView, 여기는 입력과 화면 위 표시)

        private int _balloonSeat = -1;      // 힌트 풍선을 띄운 자리
        private float _balloonUntil;

        private Rect DrawRoomOverlay(Rect region, bool modal)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint) _room.SetRegion(region);
            _room.SelectedCell = _selectedPlaced ?? _selectedTable;
            // v2: 자리 범위(3×3)는 가구·테이블을 놓거나 옮길 때만 보임 → 평소엔 자유로운 카페
            _room.ShowZones = _selectedInventory >= 0 || _selectedPlaced.HasValue || _selectedTable.HasValue || _barFocusId != null;
            _room.FocusTable = _selectedTable;
            _room.HighlightFreeSeats = false;
            _room.WaitingSelected = false;
            if (S.Waiting == null) _guestSelected = false;
            if (e.type == EventType.Layout) AutoBalloonOnSeat();
            if (_balloonSeat >= 0 && (Time.unscaledTime > _balloonUntil || _balloonSeat >= S.Seats.Length || S.Seats[_balloonSeat] == null))
                _balloonSeat = -1;

            // 선택한 가구 정보 (방 안에는 라벨이 없으므로)
            if (_selectedPlaced.HasValue && S.Layout.Furniture.TryGetValue(_selectedPlaced.Value, out var fid))
            {
                var def = S.Db.GetFurniture(fid);
                if (def != null)
                {
                    var info = new Rect(region.x, region.y, region.width, H_Info(region));
                    Fill(info, new Color(1f, 1f, 1f, 0.85f));
                    GUI.Label(info, $"<b>{T(def.nameKey)}</b>   {Effects(def)}", _smallCenter);
                }
            }

            int k = BubbleScale();
            var bubbleHits = new List<(Rect r, int seat)>();

            // 앉은 손님 말풍선: 주문 중 = 메뉴 아이콘, 식사 중 = "…" (누르면 힌트 풍선)
            for (int i = 0; i < S.Seats.Length; i++)
            {
                var v = S.Seats[i];
                if (v == null || i == _balloonSeat || !_room.IsSeatSettled(i)) continue;   // 걸어오는 중에는 말풍선 없음
                string icon = v.Phase == VisitPhase.Ordered && v.Menu != null ? "menu_" + v.Menu.id : "think";
                var br = DrawIconBubble(_room.GuiAboveSeatGuest(i), icon, k, v.Phase == VisitPhase.Ordered && v.Menu != null ? T(v.Menu.nameKey) : "…");
                bubbleHits.Add((br, i));
            }

            // 힌트 풍선 (손님을 누르면 4초)
            if (_balloonSeat >= 0) DrawHintBalloon(_balloonSeat, region);

            // 떠날 때 반응: 하트(전부) / 웃음(일부) / 무표정(없음) + 코인
            foreach (var re in S.Reactions)
            {
                var r = _room.CellToGuiRect(re.Table);
                string icon = re.Matches == 0 ? "react_meh" : re.BecameRegular || re.Matches >= 3 ? "react_heart" : "react_smile";
                // 반응은 떠나가는 손님 머리 위를 따라감 (이미 사라졌으면 테이블 위)
                var tip = _room.TryGetLeavingHeadGui(re.Table, out var head) ? head : new Vector2(r.center.x, r.y - r.height * 1.6f);
                var br = DrawIconBubble(tip, icon, k, "");
                string text = $"+{re.Coins}" + (re.BecameRegular ? $"  {T("ui.regular")}" : "");
                var label = new Rect(br.xMax + 2, br.y + br.height * 0.15f, region.width * 0.3f, br.height * 0.5f);
                var size = _label.CalcSize(new GUIContent($"<b>{text}</b>"));
                label.width = size.x + 12;
                Fill(label, re.BecameRegular ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f, 0.9f));
                GUI.Label(label, $"<b>{text}</b>", _labelCenter);
            }

            // 입구 대기 손님: 이름·자동 착석까지 남은 초
            var wr = _room.WaitingGuestGuiRect();
            if (S.Waiting != null && wr.width > 0)
            {
                string tag = string.Format(T("ui.waiting_tag"), T(S.Waiting.Guest.nameKey), Mathf.CeilToInt(S.Waiting.AutoSeatRemaining));
                var size = _small.CalcSize(new GUIContent(tag));
                // 손님 오른쪽 빈 곳(방 앞 모서리 바깥)에 이름표
                var tr = new Rect(wr.xMax + 4, wr.yMax - wr.height * 0.45f, size.x + 12, size.y + 4);
                if (tr.xMax > region.xMax) tr.x = region.xMax - tr.width;
                Fill(tr, new Color(1f, 1f, 1f, 0.9f));
                GUI.Label(tr, tag, _smallCenter);
            }

            // ---- 누르기 (우선순위: 입구 손님 → 말풍선 → 칸)
            if (!modal && e.type == EventType.MouseDown)
            {
                var m = e.mousePosition;
                if (S.Waiting != null && wr.Contains(m))
                {
                    // v2: 손님이 스스로 자리를 고름. 누르면 기다리지 않고 바로 들어옴
                    S.SeatWaitingNow();
                    e.Use();
                }
                else
                {
                    foreach (var hit in bubbleHits)
                    {
                        if (!hit.r.Contains(m)) continue;
                        ToggleBalloon(hit.seat);
                        e.Use();
                        break;
                    }
                    if (e.type == EventType.MouseDown && region.Contains(m) && _room.TryGuiToCell(m, out var cell))
                    {
                        OnRoomCellClicked(cell);
                        e.Use();
                    }
                }
            }
            return region;
        }

        private Visit[] _seenVisits = new Visit[0];
        private const float AutoBalloonSeconds = 5f;

        /// <summary>손님이 새로 앉으면 힌트 대사를 자동으로 띄운다 (손님이 말을 거는 느낌). 여럿이면 나중에 앉은 손님이 우선.</summary>
        private void AutoBalloonOnSeat()
        {
            if (_seenVisits.Length != S.Seats.Length) _seenVisits = new Visit[S.Seats.Length];
            for (int i = 0; i < S.Seats.Length; i++)
            {
                var v = S.Seats[i];
                if (v != null && !_room.IsSeatSettled(i)) continue;   // 테이블에 도착해 앉은 뒤에 말을 건다
                if (v != null && v != _seenVisits[i])
                {
                    _balloonSeat = i;
                    _balloonUntil = Time.unscaledTime + AutoBalloonSeconds;
                }
                _seenVisits[i] = v;
            }
        }

        /// <summary>
        /// 방 화면의 칸 누르기 (v2). 테이블은 가구처럼 놓고·옮기고·보관한다.
        /// 손님이 앉은 테이블을 누르면 힌트 풍선, 빈 테이블을 누르면 그 테이블을 고름.
        /// </summary>
        private void OnRoomCellClicked(Cell cell)
        {
            int seat = SeatAt(cell);
            if (_selectedTable.HasValue)
            {
                var from = _selectedTable.Value;
                if (cell == from) _selectedTable = null;
                else if (S.MoveTable(from, cell)) _selectedTable = null;
                else if (seat >= 0 && S.Seats[seat] == null) _selectedTable = cell;   // 다른 빈 테이블로 바꿔 고름
                else _selectedTable = null;
                return;
            }
            if (_barFocusId == TableId)
            {
                if (S.PlaceTable(cell) && S.SpareTables == 0) ClearSelection();
                return;
            }
            bool idle = _selectedInventory < 0 && !_selectedPlaced.HasValue;
            if (idle && seat >= 0)
            {
                if (S.Seats[seat] != null) { if (_room.IsSeatSettled(seat)) ToggleBalloon(seat); }
                else { ClearSelection(); _selectedTable = cell; }
                return;
            }
            OnCellClicked(cell);
        }

        private int SeatAt(Cell c)
        {
            for (int i = 0; i < S.Layout.Tables.Count; i++) if (S.Layout.Tables[i] == c) return i;
            return -1;
        }

        private void ToggleBalloon(int seat)
        {
            if (_balloonSeat == seat) { _balloonSeat = -1; return; }
            _balloonSeat = seat;
            _balloonUntil = Time.unscaledTime + 4f;
        }

        /// <summary>말풍선은 방보다 한 단계 크게 (휴대폰에서 아이콘이 너무 작지 않게).</summary>
        private int BubbleScale() => Mathf.Max(2, Mathf.RoundToInt(_room.PixelScale));

        /// <summary>꼬리 끝이 tip에 오도록 말풍선 + 아이콘. 아이콘 그림이 없으면 글자로. 그린 영역을 돌려준다.</summary>
        private Rect DrawIconBubble(Vector2 tip, string icon, int k, string fallback)
        {
            var bubble = _sprites.Icon("bubble");
            float bw = (bubble != null ? bubble.width : 22) * k, bh = (bubble != null ? bubble.height : 20) * k;
            var r = new Rect(Mathf.Round(tip.x - bw / 2f), Mathf.Round(tip.y - bh), bw, bh);
            if (bubble != null) GUI.DrawTexture(r, bubble);
            else Fill(r, Color.white);
            var tex = _sprites.Icon(icon);
            if (tex != null)
            {
                // 말풍선 몸통(꼬리 제외 위 16px)의 가운데
                var ir = new Rect(r.x + (bw - tex.width * k) / 2f, r.y + 1 * k, tex.width * k, tex.height * k);
                GUI.DrawTexture(ir, tex);
            }
            else if (!string.IsNullOrEmpty(fallback)) GUI.Label(new Rect(r.x, r.y, r.width, r.height * 0.8f), fallback, _smallCenter);
            return r;
        }

        /// <summary>손님 머리 위 힌트 대사 풍선 (영역 안으로 들어오게 좌우를 맞춤).</summary>
        private void DrawHintBalloon(int seat, Rect region)
        {
            var v = S.Seats[seat];
            if (v == null) return;
            string text = $"<b>{T(v.Guest.nameKey)}</b>\n“{T(v.HintKey)}”";
            float maxW = region.width * 0.6f;
            var content = new GUIContent(text);
            if (_balloonStyle == null || _balloonStyle.fontSize != _small.fontSize)
                _balloonStyle = new GUIStyle(_small) { wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 6, 6) };
            float w = Mathf.Min(maxW, _balloonStyle.CalcSize(content).x + 4);
            float h = _balloonStyle.CalcHeight(content, w) + 2;
            var tip = _room.GuiAboveSeatGuest(seat);
            var r = new Rect(tip.x - w / 2f, tip.y - h - 10, w, h);
            r.x = Mathf.Clamp(r.x, region.x, region.xMax - r.width);
            r.y = Mathf.Max(region.y, r.y);
            Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ink);
            Fill(r, Color.white);
            Fill(new Rect(Mathf.Clamp(tip.x, r.x + 6, r.xMax - 14) - 4, r.yMax, 8, 8), Ink);   // 꼬리
            GUI.Label(r, text, _balloonStyle);
        }

        private GUIStyle _balloonStyle;

        private static float H_Info(Rect region) => Mathf.Max(24f, region.height * 0.06f);

        private bool IsSelectedPlaced(Cell c) => _selectedPlaced.HasValue && _selectedPlaced.Value == c;

        private void DrawEmptySeatLabel(Rect r, int seat)
        {
            var white = new GUIStyle(_smallCenter);
            SetTextColor(white, _useSprites ? Ink : Color.white);
            GUI.Label(r, $"{T("ui.seat")} {seat + 1}", white);
        }

        private string TagLine(FurnitureDef f)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(f.tag)) parts.Add(T("tag." + f.tag));
            if (!string.IsNullOrEmpty(f.theme)) parts.Add(T("theme." + f.theme));
            return string.Join(" · ", parts);
        }

        private string MoodLine(FurnitureDef f)
        {
            var parts = new List<string>();
            if (f.noise > 0) parts.Add(T("mood.lively") + "+" + f.noise);
            if (f.noise < 0) parts.Add(T("mood.quiet") + "+" + (-f.noise));
            if (f.light > 0) parts.Add(T("mood.bright") + "+" + f.light);
            if (f.light < 0) parts.Add(T("mood.cozy") + "+" + (-f.light));
            return string.Join(" ", parts);
        }

        private readonly Dictionary<int, GUIStyle> _fitStyles = new Dictionary<int, GUIStyle>();

        /// <summary>한 줄 라벨: 칸에 들어갈 때까지 글자 크기를 줄여서 가운데에 그린다 (최소 8px).</summary>
        private void FitLabel(Rect r, string text)
        {
            int size = Mathf.Min(_smallCenter.fontSize, Mathf.FloorToInt(r.height * 0.8f));
            GUIStyle st = null;
            for (; size >= 8; size--)
            {
                st = FitStyle(size);
                if (st.CalcSize(new GUIContent(text)).x <= r.width) break;
            }
            GUI.Label(r, text, st ?? FitStyle(8));
        }

        private GUIStyle FitStyle(int size)
        {
            size = Mathf.Max(8, size);
            if (_fitStyles.TryGetValue(size, out var st)) return st;
            st = new GUIStyle(_smallCenter) { fontSize = size, wordWrap = false, clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            _fitStyles[size] = st;
            return st;
        }

        private void OnCellClicked(Cell c)
        {
            int tableIndex = -1;
            for (int i = 0; i < S.Layout.Tables.Count; i++) if (S.Layout.Tables[i] == c) tableIndex = i;

            if (_guestSelected)
            {
                if (tableIndex >= 0 && S.SeatWaiting(tableIndex)) _guestSelected = false;
                return;
            }
            if (_selectedInventory >= 0)
            {
                if (S.PlaceFromInventory(_selectedInventory, c)) _selectedInventory = -1;
                else if (S.Layout.FurnitureAt(c) != null) { _selectedInventory = -1; _selectedPlaced = c; }
                return;
            }
            if (_selectedPlaced.HasValue)
            {
                var from = _selectedPlaced.Value;
                if (from == c) { _selectedPlaced = null; return; }
                if (S.Layout.IsEmpty(c)) { S.MoveFurniture(from, c); _selectedPlaced = null; return; }
                if (S.Layout.FurnitureAt(c) != null) { _selectedPlaced = c; return; }
                _selectedPlaced = null;
                return;
            }
            if (S.Layout.FurnitureAt(c) != null) _selectedPlaced = c;
        }

        private float DrawSeatStatus(float W, float H, float y)
        {
            float pad = W * 0.03f;
            bool room = _view == View.Room;
            float lineH = room ? H * 0.029f : H * 0.034f;
            if (room)
            {
                // 방 화면: 종이 칸 한 장에 자리별 힌트 줄. 떠날 때 반응은 방 안 말풍선으로 보이므로 줄로는 안 씀
                float k = PixelSkin.Scale;
                PaperPanel(new Rect(pad, y, W - pad * 2, lineH * S.Seats.Length + 4 * k));
                y += 2 * k;
            }
            for (int i = 0; i < S.Seats.Length; i++)
            {
                var v = S.Seats[i];
                float inset = room ? 3 * PixelSkin.Scale : 0f;
                var r = new Rect(pad + inset, y, W - pad * 2 - inset * 2, lineH);
                Fill(new Rect(r.x, r.y + 2, lineH * 0.35f, r.height - 4), new Color(SeatTints[i % SeatTints.Length].r, SeatTints[i % SeatTints.Length].g, SeatTints[i % SeatTints.Length].b, 1f));
                string text;
                if (v == null)
                {
                    text = $"{T("ui.seat")} {i + 1}  -";
                }
                else
                {
                    string state = v.Phase == VisitPhase.Eating
                        ? $"{T("ui.eating")} {Mathf.CeilToInt(v.EatRemaining)}{T("ui.seconds")}"
                        : T("ui.waiting_order");
                    text = $"{T("ui.seat")} {i + 1}  <b>{T(v.Guest.nameKey)}</b> · {state}   “{T(v.HintKey)}”";
                }
                GUI.Label(new Rect(r.x + lineH * 0.5f, r.y, r.width - lineH * 0.5f, r.height), text, _small);
                y += lineH;
            }

            if (room) return y + 2 * PixelSkin.Scale;

            // 반응 대사
            foreach (var re in S.Reactions)
            {
                var r = new Rect(pad, y, W - pad * 2, lineH);
                GUI.Label(r, $"<b>{T(re.GuestNameKey)}</b>: “{T(re.TextKey)}”  (+{re.Coins})", _small);
                y += lineH;
            }
            return y;
        }

        private float DrawQueueAndCraft(float W, float H, float y, bool modal)
        {
            float pad = W * 0.03f;
            float h = H * 0.1f;
            var area = new Rect(pad, y, W - pad * 2, h);
            Fill(area, new Color(1f, 1f, 1f, 0.6f));

            // 대기 손님
            var queueRect = new Rect(area.x, area.y, area.width * 0.38f, h);
            GUI.Label(new Rect(queueRect.x + pad * 0.5f, queueRect.y, queueRect.width, h * 0.3f), T("ui.queue"), _small);
            var w = S.Waiting;
            if (w != null)
            {
                float d = h * 0.55f;
                var cr = new Rect(queueRect.x + pad * 0.5f, queueRect.y + h * 0.32f, d, d);
                if (_guestSelected) Circle(new Rect(cr.x - 4, cr.y - 4, d + 8, d + 8), new Color(1f, 0.85f, 0.2f));
                if (!DrawSprite(_sprites.Guest(w.Guest.id), cr)) Circle(cr, SpeciesColor(w.Guest.species));
                string sub = _guestSelected ? T("ui.seat_hint") : $"{T(w.Guest.nameKey)} ({Mathf.CeilToInt(w.AutoSeatRemaining)})";
                GUI.Label(new Rect(cr.xMax + pad * 0.3f, cr.y, queueRect.width - d - pad, d), sub, _small);
                if (!modal && GUI.Button(new Rect(queueRect.x, queueRect.y, queueRect.width, h), GUIContent.none, GUIStyle.none))
                {
                    _guestSelected = !_guestSelected;
                    _selectedInventory = -1;
                    _selectedPlaced = null;
                }
            }

            // 제작
            var craft = new Rect(area.x + area.width * 0.4f, area.y + h * 0.08f, area.width * 0.58f, h * 0.84f);
            string orderText;
            if (S.Orders.Count == 0) orderText = T("ui.no_order");
            else
            {
                var o = S.Orders[0];
                orderText = $"{T(o.Menu != null ? o.Menu.nameKey : "ui.no_order")} → {T(o.Guest.nameKey)}" +
                            (S.Orders.Count > 1 ? $"  (+{S.Orders.Count - 1})" : "") +
                            (S.IsAutomated ? $"  · {T("ui.auto")}" : "");
            }
            GUI.Label(new Rect(craft.x, craft.y, craft.width, craft.height * 0.3f), orderText, _small);
            var bar = new Rect(craft.x, craft.y + craft.height * 0.32f, craft.width, craft.height * 0.12f);
            Fill(bar, new Color(0.85f, 0.8f, 0.75f));
            Fill(new Rect(bar.x, bar.y, bar.width * S.CraftProgress, bar.height), new Color(0.85f, 0.5f, 0.3f));
            var btn = new Rect(craft.x, craft.y + craft.height * 0.5f, craft.width, craft.height * 0.5f);
            if (Button(btn, T("ui.craft"), new Color(0.80f, 0.45f, 0.30f), !modal && S.Orders.Count > 0)) S.TapCraft();
            return area.yMax;
        }

        private float _ownerHopUntil;   // 만들기를 누르면 사장님이 잠깐 폴짝

        /// <summary>
        /// 방 화면용 카운터: 왼쪽에 카피바라 사장님(카운터 뒤), 오른쪽에 주문 메뉴 아이콘 줄 + 만들기 버튼.
        /// 대기 손님은 방 입구에 보이므로 여기에는 없다.
        /// </summary>
        private float DrawOrderPanel(float W, float H, float y, bool modal)
        {
            float pad = W * 0.03f;
            float h = H * CounterH;   // 카페(방)가 메인이라 카운터는 작게. 그래도 만들기 버튼은 엄지로 누르기 충분한 높이
            var area = new Rect(pad, y, W - pad * 2, h);
            var inner = WoodPanel(area);
            int px = PixelSkin.Scale;

            // ---- 왼쪽: 사장님 + 카운터 상판
            float ownerBoxW = inner.height * 0.95f;
            var ownerBox = new Rect(inner.x, inner.y, ownerBoxW, inner.height);
            var owner = _sprites.Owner("owner_base");
            float counterH = inner.height * 0.32f;
            if (owner != null)
            {
                float k = Mathf.Max(1f, Mathf.Floor((inner.height - counterH * 0.4f) / owner.height));
                bool hop = Time.unscaledTime < _ownerHopUntil
                           || (S.IsAutomated && S.Orders.Count > 0 && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0);
                float ow = owner.width * k, oh = owner.height * k;
                var ownerRect = new Rect(Mathf.Round(ownerBox.center.x - ow / 2f), Mathf.Round(inner.yMax - counterH * 0.6f - oh - (hop ? k * 2 : 0)), ow, oh);
                GUI.BeginGroup(new Rect(inner.x, inner.y, ownerBoxW, inner.height));   // 패널 밖으로 삐져나오지 않게
                GUI.DrawTexture(new Rect(ownerRect.x - inner.x, ownerRect.y - inner.y, ownerRect.width, ownerRect.height), owner);
                GUI.EndGroup();
            }
            var counter = new Rect(inner.x - 2 * px, inner.yMax - counterH, ownerBoxW + 4 * px, counterH + 2 * px);
            Fill(counter, new Color(0.66f, 0.45f, 0.25f));
            Fill(new Rect(counter.x, counter.y, counter.width, 2 * px), new Color(0.90f, 0.75f, 0.56f));   // 상판 밝은 줄
            Fill(new Rect(counter.x, counter.y + 2 * px, counter.width, px), Ink);

            // ---- 오른쪽: 주문 줄 + 만들기
            var right = new Rect(ownerBox.xMax + 4 * px, inner.y, inner.xMax - ownerBox.xMax - 4 * px, inner.height);
            float rowH = right.height * 0.36f;
            GUI.Label(new Rect(right.x, right.y, right.width * 0.3f, rowH), T("ui.orders"), _bold);
            var icons = new Rect(right.x + right.width * 0.3f, right.y, right.width * 0.7f, rowH);
            if (S.Orders.Count == 0)
                GUI.Label(icons, T("ui.no_order"), _small);
            else
            {
                var sample = _sprites.Icon("menu_coffee");
                float ik = sample != null ? Mathf.Max(1f, Mathf.Floor(rowH * 0.85f / sample.height)) : 2f;
                float iconPx = 16f * ik;
                for (int i = 0; i < S.Orders.Count && i < 5; i++)
                {
                    var o = S.Orders[i];
                    var tex = o.Menu != null ? _sprites.Icon("menu_" + o.Menu.id) : null;
                    var ir = new Rect(Mathf.Round(icons.x + i * (iconPx + 2 * px)), Mathf.Round(icons.center.y - iconPx / 2f), iconPx, iconPx);
                    if (i == 0) PaperPanel(new Rect(ir.x - px, ir.y - px, ir.width + 2 * px, ir.height + 2 * px), new Color(1f, 0.85f, 0.35f), 1);
                    if (tex != null) GUI.DrawTexture(ir, tex);
                    else GUI.Label(ir, o.Menu != null ? T(o.Menu.nameKey) : "?", _smallCenter);
                }
            }
            string auto = S.IsAutomated ? $" · {T("ui.auto")}" : "";
            var btn = new Rect(right.x, right.y + rowH + px, right.width, right.height - rowH - 5 * px);
            string label = T("ui.craft");
            if (S.Orders.Count > 0 && S.Orders[0].Menu != null) label = $"{T(S.Orders[0].Menu.nameKey)} · {label}{auto}";
            if (Button(btn, label, new Color(0.88f, 0.52f, 0.33f), !modal && S.Orders.Count > 0))
            {
                S.TapCraft();
                _ownerHopUntil = Time.unscaledTime + 0.12f;
            }
            // 진행 막대 (버튼 아래 얇게, 도트 테두리)
            var bar = new Rect(right.x, right.yMax - 3 * px, right.width, 3 * px);
            Fill(bar, Ink);
            var barIn = new Rect(bar.x + px, bar.y + px, bar.width - 2 * px, bar.height - 2 * px);
            Fill(barIn, new Color(0.86f, 0.80f, 0.72f));
            Fill(new Rect(barIn.x, barIn.y, Mathf.Round(barIn.width * S.CraftProgress), barIn.height), new Color(0.92f, 0.55f, 0.30f));
            return area.yMax;
        }

        private void DrawInventory(float W, float H, float y, bool modal)
        {
            float pad = W * 0.03f;
            string header = T("ui.inventory");
            if (_selectedInventory >= 0) header += "  · " + T("ui.place_hint");
            else if (_selectedPlaced.HasValue) header += "  · " + T("ui.move_hint");
            else if (S.Metrics.guestsServed == 0) header += "  · " + T("ui.tutorial_tip");
            GUI.Label(new Rect(pad, y, W - pad * 2, H * 0.03f), header, _small);
            y += H * 0.032f;

            if (_selectedPlaced.HasValue)
            {
                if (Button(new Rect(pad, y, W * 0.3f, H * 0.04f), T("ui.recall"), new Color(0.5f, 0.4f, 0.35f), !modal))
                {
                    S.Recall(_selectedPlaced.Value);
                    _selectedPlaced = null;
                }
                if (Button(new Rect(pad + W * 0.32f, y, W * 0.3f, H * 0.04f), T("ui.cancel"), new Color(0.6f, 0.6f, 0.6f), !modal))
                    _selectedPlaced = null;
                return;
            }

            if (S.Inventory.Count == 0)
            {
                GUI.Label(new Rect(pad, y, W - pad * 2, H * 0.04f), T("ui.no_furniture"), _small);
                return;
            }

            float bw = (W - pad * 2) / 4f - 4;
            float bh = H * 0.045f;
            for (int i = 0; i < S.Inventory.Count; i++)
            {
                var def = S.Db.GetFurniture(S.Inventory[i]);
                int col = i % 4, row = i / 4;
                var r = new Rect(pad + col * (bw + 4), y + row * (bh + 4), bw, bh);
                if (r.yMax > H) break;
                Color c = i == _selectedInventory ? new Color(0.95f, 0.7f, 0.2f) : new Color(0.45f, 0.55f, 0.40f);
                if (Button(r, def != null ? T(def.nameKey) : S.Inventory[i], c, !modal))
                {
                    _selectedInventory = _selectedInventory == i ? -1 : i;
                    _selectedPlaced = null;
                    _guestSelected = false;
                }
            }
        }

        // ---------------------------------------------------------------- 아래 가구 바 (쿼터뷰 방 화면)

        private static readonly Color Wood = new Color(0.54f, 0.35f, 0.23f);
        private static readonly Color WoodLight = new Color(0.78f, 0.57f, 0.36f);
        private static readonly Color Paper = new Color(0.96f, 0.89f, 0.78f);
        private string _barFocusId;   // 바에서 고른 가구 종류 (정보 줄에 표시). 테이블은 TableId
        private const string TableId = "__table";
        private Cell? _selectedTable;  // 옮기거나 보관하려고 고른 빈 테이블
        private int _barPage;

        /// <summary>
        /// 가구 종류별 칸이 한 줄로 나온다. 보유(아직 안 놓은 것)가 있으면 눌러서 바로 놓기, 없으면 정보 줄의 [구매]로 사서 놓기.
        /// 놓인 가구를 누르면 정보 줄이 [회수]/[취소]로 바뀐다. 방 안에는 라벨이 없으므로 효과는 이 정보 줄에서 본다.
        /// </summary>
        private void DrawFurnitureBar(float W, float H, float y, bool modal)
        {
            float pad = W * 0.03f;
            // 시안처럼 화면 맨 아래에 붙임 (엄지로 누르기 쉬움). 위 내용이 길면 그 아래로 밀림
            y = Mathf.Max(y, BarStackTop(H));
            if (_selectedPlaced.HasValue) _barFocusId = null;

            // 같은 종류를 하나 놓은 뒤에도 더 있으면 계속 놓기 모드
            if (_barFocusId != null && _barFocusId != TableId && _selectedInventory < 0 && !_selectedPlaced.HasValue)
                _selectedInventory = S.Inventory.IndexOf(_barFocusId);

            // ---- 정보 줄
            float infoH = H * InfoH;
            var info = new Rect(pad, y, W - pad * 2, infoH);
            PaperPanel(info);
            float bw = W * 0.2f;
            var b2 = new Rect(info.xMax - bw - 4, info.y + 4, bw, info.height - 8);
            var b1 = new Rect(b2.x - bw - 6, b2.y, bw, b2.height);
            var text = new Rect(info.x + 10, info.y, b1.x - info.x - 14, info.height);

            if (_selectedTable.HasValue)
            {
                GUI.Label(text, $"<b>{T("ui.table")}</b>  {T("ui.table_info")}", _small);
                if (Button(b1, T("ui.recall"), Wood, !modal && S.Layout.Tables.Count > 1))
                {
                    S.RecallTable(_selectedTable.Value);
                    _selectedTable = null;
                }
                if (Button(b2, T("ui.cancel"), new Color(0.6f, 0.6f, 0.6f), !modal)) _selectedTable = null;
            }
            else if (_barFocusId == TableId)
            {
                string line = $"<b>{T("ui.table")}</b>  {T("ui.table_info")}\n" +
                              (S.SpareTables > 0 ? string.Format(T("ui.bar_place"), S.SpareTables) : T("ui.table_full"));
                GUI.Label(text, line, _small);
                if (Button(b2, T("ui.cancel"), new Color(0.6f, 0.6f, 0.6f), !modal)) ClearSelection();
            }
            else if (_selectedPlaced.HasValue && S.Layout.Furniture.TryGetValue(_selectedPlaced.Value, out var placedId))
            {
                var def = S.Db.GetFurniture(placedId);
                GUI.Label(text, def != null ? $"<b>{T(def.nameKey)}</b>  {Effects(def)}" : placedId, _small);
                if (Button(b1, T("ui.recall"), Wood, !modal)) { S.Recall(_selectedPlaced.Value); _selectedPlaced = null; }
                if (Button(b2, T("ui.cancel"), new Color(0.6f, 0.6f, 0.6f), !modal)) _selectedPlaced = null;
            }
            else if (_barFocusId != null && S.Db.GetFurniture(_barFocusId) is FurnitureDef fd)
            {
                int spare = CountInInventory(fd.id);
                string line = $"<b>{T(fd.nameKey)}</b>  {Effects(fd)}";
                if (spare > 0) line += "\n" + string.Format(T("ui.bar_place"), spare);
                else if (S.IsFurnitureUnlocked(fd)) line += $"\n{fd.price:N0} {T("ui.coins")}";
                GUI.Label(text, line, _small);
                if (spare == 0)
                {
                    if (!S.IsFurnitureUnlocked(fd)) GUI.Label(b1, T("ui.locked_until_expand"), _smallCenter);
                    else if (Button(b1, T("ui.buy"), new Color(0.80f, 0.45f, 0.30f), !modal && S.Coins >= fd.price))
                    {
                        if (S.Buy(fd.id)) _selectedInventory = S.Inventory.IndexOf(fd.id);
                    }
                }
                if (Button(b2, T("ui.cancel"), new Color(0.6f, 0.6f, 0.6f), !modal)) ClearSelection();
            }
            else
            {
                string tip = _guestSelected ? T("ui.seat_hint") : T("ui.bar_tip");
                GUI.Label(new Rect(info.x + 10, info.y, info.width - 20, info.height), tip, _small);
            }
            y += infoH + H * GapH;

            // ---- 칸 줄 (화살표로 넘김)
            var items = S.Db.Furniture;
            int slotCount = items.Count + 1;   // 맨 앞 칸은 테이블
            float barH = H * BarH;
            var bar = new Rect(pad, y, W - pad * 2, barH);
            WoodPanel(bar);
            float arrowW = W * 0.075f;
            float wk = 5 * PixelSkin.Scale;   // 나무 테두리 두께만큼 안쪽
            int perPage = 5;
            int pages = Mathf.Max(1, (slotCount + perPage - 1) / perPage);
            _barPage = Mathf.Clamp(_barPage, 0, pages - 1);
            if (Button(new Rect(bar.x + wk, bar.y + wk, arrowW - wk, barH - wk * 2), "◀", WoodLight, !modal && _barPage > 0)) _barPage--;
            if (Button(new Rect(bar.xMax - arrowW, bar.y + wk, arrowW - wk, barH - wk * 2), "▶", WoodLight, !modal && _barPage < pages - 1)) _barPage++;

            float slotsW = bar.width - arrowW * 2;
            float slotW = slotsW / perPage;
            for (int k = 0; k < perPage; k++)
            {
                int i = _barPage * perPage + k - 1;   // -1 = 테이블 칸
                if (i >= items.Count) break;
                var slot = new Rect(bar.x + arrowW + k * slotW + 4, bar.y + wk, slotW - 8, barH - wk * 2);
                if (i < 0)
                {
                    DrawTableSlot(slot, modal);
                    continue;
                }
                var f = items[i];
                bool focused = _barFocusId == f.id;
                bool unlocked = S.IsFurnitureUnlocked(f);
                int spare = CountInInventory(f.id);
                PaperPanel(slot, focused ? new Color(1f, 0.86f, 0.40f) : (Color?)null);

                var icon = new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height * 0.78f);
                // 모든 칸을 같은 정수 배율로 (가장 키 큰 가구 기준) → 가구끼리 크기 비교가 됨
                float iconScale = Mathf.Max(1f, icon.height / TallestFurniturePx());
                if (!DrawSprite(_sprites.Furniture(f.id), icon, 1f, unlocked ? (Color?)null : new Color(0.3f, 0.3f, 0.3f, 0.5f), iconScale))
                    Fill(new Rect(icon.x + icon.width * 0.2f, icon.y + icon.height * 0.2f, icon.width * 0.6f, icon.height * 0.6f), FurnitureColor(f));
                string badge = !unlocked ? T("ui.locked_short") : spare > 0 ? $"×{spare}" : $"{f.price:N0}";
                GUI.Label(new Rect(slot.x, slot.yMax - slot.height * 0.3f, slot.width, slot.height * 0.3f), badge, _smallCenter);

                if (!modal && GUI.Button(slot, GUIContent.none, GUIStyle.none))
                {
                    if (focused) { ClearSelection(); continue; }
                    ClearSelection();
                    _barFocusId = f.id;
                    _selectedInventory = S.Inventory.IndexOf(f.id);   // 보유가 없으면 -1 → 정보 줄에서 구매
                }
            }
        }

        /// <summary>가구 바 맨 앞 칸: 테이블 (남은 개수 / 놓은 개수·상한).</summary>
        private void DrawTableSlot(Rect slot, bool modal)
        {
            bool focused = _barFocusId == TableId;
            PaperPanel(slot, focused ? new Color(1f, 0.86f, 0.40f) : (Color?)null);
            var icon = new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height * 0.78f);
            float iconScale = Mathf.Max(1f, icon.height / TallestFurniturePx());
            DrawSprite(_sprites.Table(), icon, 1f, null, iconScale);
            string badge = S.SpareTables > 0 ? $"×{S.SpareTables}" : $"{S.Layout.Tables.Count}/{S.TableLimit}";
            GUI.Label(new Rect(slot.x, slot.yMax - slot.height * 0.3f, slot.width, slot.height * 0.3f), badge, _smallCenter);
            if (!modal && GUI.Button(slot, GUIContent.none, GUIStyle.none))
            {
                bool was = focused;
                ClearSelection();
                if (!was) _barFocusId = TableId;
            }
        }

        private float _tallestFurniture = -1f;

        /// <summary>가구 그림 중 가장 큰 높이(픽셀). 가구 바 아이콘 배율 계산용.</summary>
        private float TallestFurniturePx()
        {
            if (_tallestFurniture > 0f) return _tallestFurniture;
            float max = 1f;
            foreach (var f in S.Db.Furniture)
            {
                var t = _sprites.Furniture(f.id);
                if (t != null) max = Mathf.Max(max, t.height);
            }
            _tallestFurniture = max;
            return max;
        }

        private int CountInInventory(string id)
        {
            int n = 0;
            foreach (var x in S.Inventory) if (x == id) n++;
            return n;
        }

        private void DrawToast(float W, float H)
        {
            if (_c.ToastRemaining <= 0f || string.IsNullOrEmpty(_c.ToastKey)) return;
            var r = new Rect(W * 0.08f, H * 0.12f, W * 0.84f, H * 0.055f);
            PaperPanel(r, new Color(1f, 0.93f, 0.75f));
            var s = new GUIStyle(_labelCenter);
            GUI.Label(r, T(_c.ToastKey), s);
        }

        // ================================================================== 패널

        private Rect PanelFrame(float W, float H, string title)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            var r = new Rect(W * 0.05f, H * 0.1f, W * 0.9f, H * 0.8f);
            WoodPanel(r);
            GUI.Label(new Rect(r.x + W * 0.04f, r.y + H * 0.01f, r.width * 0.7f, H * 0.05f), title, _title);
            if (Button(new Rect(r.xMax - W * 0.22f, r.y + H * 0.012f, W * 0.18f, H * 0.045f), T("ui.close"), new Color(0.5f, 0.4f, 0.35f)))
                _panel = Panel.None;
            return new Rect(r.x + W * 0.04f, r.y + H * 0.07f, r.width - W * 0.08f, r.height - H * 0.09f);
        }

        private void DrawPanel(float W, float H)
        {
            switch (_panel)
            {
                case Panel.Shop: DrawShop(W, H); break;
                case Panel.Book: DrawBook(W, H); break;
                case Panel.Upgrade: DrawUpgrade(W, H); break;
                case Panel.Expand: DrawExpand(W, H); break;
                case Panel.Debug: DrawDebug(W, H); break;
            }
        }

        private void DrawShop(float W, float H)
        {
            var body = PanelFrame(W, H, $"{T("ui.shop")}   ({T("ui.coins")} {S.Coins:N0})");
            float rowH = H * 0.075f;
            var items = S.Db.Furniture;
            var view = new Rect(0, 0, body.width - 20, rowH * items.Count);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            for (int i = 0; i < items.Count; i++)
            {
                var f = items[i];
                var r = new Rect(0, i * rowH, view.width, rowH - 4);
                PaperPanel(r);
                var ficon = new Rect(r.x + 6, r.y + 6, rowH * 0.26f - 6, r.height - 12);
                if (!DrawSprite(_sprites.Furniture(f.id), ficon)) Fill(new Rect(r.x + 6, r.y + 6, rowH * 0.12f, r.height - 12), FurnitureColor(f));
                bool unlocked = S.IsFurnitureUnlocked(f);
                int owned = CountOwned(f.id);
                GUI.Label(new Rect(r.x + rowH * 0.3f, r.y, r.width * 0.6f, r.height * 0.5f),
                    $"<b>{T(f.nameKey)}</b>  {f.price:N0}" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                GUI.Label(new Rect(r.x + rowH * 0.3f, r.y + r.height * 0.5f, r.width * 0.6f, r.height * 0.5f), Effects(f), _small);
                var br = new Rect(r.xMax - W * 0.25f, r.y + r.height * 0.15f, W * 0.23f, r.height * 0.7f);
                if (!unlocked) GUI.Label(br, T("ui.locked_until_expand"), _smallCenter);
                else if (Button(br, T("ui.buy"), new Color(0.80f, 0.45f, 0.30f), S.Coins >= f.price)) S.Buy(f.id);
            }
            GUI.EndScrollView();
        }

        private int CountOwned(string id)
        {
            int n = 0;
            foreach (var x in S.Inventory) if (x == id) n++;
            foreach (var kv in S.Layout.Furniture) if (kv.Value == id) n++;
            return n;
        }

        private void DrawBook(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.book"));
            float rowH = H * 0.1f;
            var guests = S.Db.Guests;
            var view = new Rect(0, 0, body.width - 20, rowH * guests.Count);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i];
                var rec = S.Collection.Get(g.id);
                var r = new Rect(0, i * rowH, view.width, rowH - 6);
                PaperPanel(r, rec.regular ? new Color(1f, 0.90f, 0.62f) : (Color?)null);
                float d = r.height * 0.7f;
                var face = new Rect(r.x + 8, r.y + (r.height - d) / 2, d, d);
                // 아직 안 온 손님은 실루엣(검게)으로
                if (!DrawSprite(_sprites.Guest(g.id), face, 1f, rec.visits > 0 ? (Color?)null : new Color(0.2f, 0.2f, 0.2f, 0.6f)))
                    Circle(face, rec.visits > 0 ? SpeciesColor(g.species) : Color.gray);
                string name = rec.visits > 0 ? T(g.nameKey) : "???";
                string star = rec.regular ? $"  ★ {T("ui.regular")}" : "";
                GUI.Label(new Rect(r.x + d + 20, r.y, r.width - d - 30, r.height * 0.45f),
                    $"<b>{name}</b>{star}   {T("ui.visits")} {rec.visits}", _label);

                string Slot(TasteFamily fam, string label, string valueKey) =>
                    $"{label}: " + (rec.IsRevealed(fam) ? $"<b>{T(valueKey)}</b>" : T("ui.unknown"));
                string tastes = Slot(TasteFamily.Prop, T("ui.prop"), "tag." + g.tastes.prop) + "   " +
                                Slot(TasteFamily.Mood, T("ui.mood"), "mood." + g.tastes.mood) + "   " +
                                Slot(TasteFamily.Theme, T("ui.theme"), "theme." + g.tastes.theme);
                GUI.Label(new Rect(r.x + d + 20, r.y + r.height * 0.45f, r.width - d - 30, r.height * 0.5f), tastes, _small);
            }
            GUI.EndScrollView();
        }

        private void DrawUpgrade(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.upgrade"));
            float lh = H * 0.045f;
            float y = body.y;
            float auto = S.AutoCraftSeconds;
            GUI.Label(new Rect(body.x, y, body.width, lh), $"{T("ui.level")} <b>{S.UpgradeLevel}</b>", _label); y += lh;
            GUI.Label(new Rect(body.x, y, body.width, lh), $"{T("ui.auto_seconds")}: {(auto > 0 ? auto.ToString("0.0") : "-")}", _label); y += lh;
            GUI.Label(new Rect(body.x, y, body.width, lh), $"{T("ui.price_mult")}: ×{S.PriceMultiplier:0.0}", _label); y += lh * 1.5f;

            int cost = S.Upgrades.NextCost(S.UpgradeLevel);
            if (cost < 0)
            {
                GUI.Label(new Rect(body.x, y, body.width, lh), T("ui.max_level"), _label);
                return;
            }
            var next = S.Upgrades.Get(S.UpgradeLevel + 1);
            GUI.Label(new Rect(body.x, y, body.width, lh),
                $"{T("ui.next_level")} {next.level}: {T("ui.auto_seconds")} {next.autoCraftSeconds:0.0} · ×{next.priceMultiplier:0.0}", _label);
            y += lh * 1.2f;
            if (Button(new Rect(body.x, y, body.width * 0.6f, lh * 1.4f), $"{T("ui.buy")}  ({cost:N0})",
                    new Color(0.80f, 0.45f, 0.30f), S.Coins >= cost))
                S.BuyUpgrade();
        }

        private void DrawExpand(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.expand"));
            float lh = H * 0.045f;
            float y = body.y;
            if (S.Expanded)
            {
                GUI.Label(new Rect(body.x, y, body.width, lh), T("ui.expanded"), _label);
                return;
            }
            GUI.Label(new Rect(body.x, y, body.width, lh * 2), T("ui.expand_desc"), _label); y += lh * 2;
            GUI.Label(new Rect(body.x, y, body.width, lh), $"{T("ui.cost")}: {S.Config.expansion.costCoins:N0}  ({T("ui.coins")} {S.Coins:N0})", _label); y += lh;
            GUI.Label(new Rect(body.x, y, body.width, lh), $"{T("ui.need_regulars")}: {S.Collection.RegularCount} / {S.RequiredRegularsForExpansion}", _label); y += lh * 1.5f;
            if (Button(new Rect(body.x, y, body.width * 0.6f, lh * 1.4f), T("ui.expand"), new Color(0.80f, 0.45f, 0.30f), S.CanExpand))
            {
                if (S.Expand()) _panel = Panel.None;
            }
        }

        private void DrawDebug(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.debug"));
            float lh = H * 0.05f;
            float y = body.y;
            float bw = body.width / 3f - 6;

            GUI.Label(new Rect(body.x, y, body.width, lh * 0.8f), $"{T("ui.speed")}: ×{_c.Time.Speed:0}", _label); y += lh * 0.8f;
            float[] speeds = { 1f, 10f, 60f };
            for (int i = 0; i < 3; i++)
            {
                if (Button(new Rect(body.x + i * (bw + 6), y, bw, lh), "×" + speeds[i], new Color(0.45f, 0.33f, 0.25f)))
                    _c.Time.Speed = speeds[i];
            }
            y += lh * 1.3f;

            if (Button(new Rect(body.x, y, bw, lh), T("ui.add_coins"), new Color(0.45f, 0.33f, 0.25f))) S.DebugAddCoins(1000);
            string mode = S.MetaphorHints ? T("ui.hint_metaphor") : T("ui.hint_direct");
            if (Button(new Rect(body.x + bw + 6, y, bw * 2 + 6, lh), $"{T("ui.hint_mode")}: {mode}", new Color(0.45f, 0.33f, 0.25f)))
                S.MetaphorHints = !S.MetaphorHints;
            y += lh * 1.3f;

            if (Button(new Rect(body.x, y, bw, lh), T("ui.sim_offline") + " 1h", new Color(0.45f, 0.33f, 0.25f)))
            { _panel = Panel.None; _c.SimulateOffline(3600); }
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.sim_offline") + " 4h", new Color(0.45f, 0.33f, 0.25f)))
            { _panel = Panel.None; _c.SimulateOffline(4 * 3600); }
            if (Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.reset"), new Color(0.75f, 0.30f, 0.25f)))
            { _c.ResetSave(); ClearSelection(); _panel = Panel.None; }
            y += lh * 1.3f;

            string look = _view == View.Room ? T("ui.look_room") : _view == View.GridSprites ? T("ui.look_sprite") : T("ui.look_shape");
            if (Button(new Rect(body.x, y, body.width, lh), $"{T("ui.look")}: {look}", new Color(0.45f, 0.33f, 0.25f)))
                _view = (View)(((int)_view + 1) % 3);
            y += lh * 1.5f;

            if (Button(new Rect(body.x, y, body.width, lh), T("ui.copy_metrics"), new Color(0.30f, 0.50f, 0.40f)))
                CopyMetrics();
            y += lh * 1.5f;

            var m = S.Metrics;
            string F(double sec) => GameController.FormatTime(sec);
            var sb = new StringBuilder(string.Format(T("ui.metrics_view"), F(S.PlaySeconds), F(m.firstHintAt), F(m.firstMatchAt),
                F(m.firstAutomationAt), F(m.firstRegularAt), F(m.expansionAt), m.guestsServed, m.furniturePlaced, m.furnitureMoves));
            GUI.Label(new Rect(body.x, y, body.width, body.yMax - y), sb.ToString(), _small);
        }

        /// <summary>플레이테스트용: 지표 한 줄을 클립보드에 복사하고 persistentDataPath/playtest_log.txt에도 남긴다 (노션 '플레이테스트 기록'의 열 순서).</summary>
        private void CopyMetrics()
        {
            var m = S.Metrics;
            string Min(double sec) => sec < 0 ? "-" : (sec / 60.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string line = string.Format(T("ui.metrics_copy_format"), Min(S.PlaySeconds), Min(m.firstMatchAt), Min(m.firstAutomationAt),
                Min(m.firstRegularAt), Min(m.expansionAt), Min(m.firstHintAt), m.guestsServed, m.furniturePlaced, m.furnitureMoves);
            GUIUtility.systemCopyBuffer = line;
            try
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, "playtest_log.txt");
                System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + line + "\n");
                Debug.Log("[지표] " + line + "  → " + path);
            }
            catch (System.Exception e) { Debug.LogWarning("[지표] 파일 저장 실패: " + e.Message); }
            _c.ShowToast("ui.metrics_copied");
        }

        private void DrawOfflinePopup(float W, float H)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            var r = new Rect(W * 0.1f, H * 0.32f, W * 0.8f, H * 0.3f);
            WoodPanel(r);
            float lh = H * 0.05f;
            GUI.Label(new Rect(r.x, r.y + lh * 0.3f, r.width, lh), T("ui.offline_title"), new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(r.x, r.y + lh * 1.3f, r.width, lh), T("ui.offline_body"), _labelCenter);
            GUI.Label(new Rect(r.x, r.y + lh * 2.1f, r.width, lh), $"<b>+{S.PendingOfflineCoins:N0}</b>", new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter });
            float bw = r.width * 0.4f;
            if (Button(new Rect(r.x + r.width * 0.07f, r.yMax - lh * 1.4f, bw, lh), T("ui.offline_claim"), new Color(0.5f, 0.4f, 0.35f)))
                _c.ClaimOffline(false);
            if (Button(new Rect(r.xMax - r.width * 0.07f - bw, r.yMax - lh * 1.4f, bw, lh), T("ui.offline_double"), new Color(0.80f, 0.45f, 0.30f), _c.Ads.IsReady))
                _c.ClaimOffline(true);
        }

        private void ClearSelection()
        {
            _selectedInventory = -1;
            _selectedPlaced = null;
            _guestSelected = false;
            _barFocusId = null;
            _selectedTable = null;
        }
    }
}

using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// GameGui 공통 부품: 도트 폰트·글자 스타일, 도트 버튼·패널(9칸 늘이기), 아이콘 말풍선, 알림, 창 테두리.
    /// (쿼터뷰 4단계에서 만든 것을 기획 v3 화면에서 그대로 사용)
    /// </summary>
    public partial class GameGui
    {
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
            _buttonTextSmall = Make(GUI.skin.label, small, TextAnchor.MiddleCenter, false, _fontBold);   // 좁은 버튼 (v6 정원 창, 2026-11-09 글자가 버튼 밖으로 넘쳤음)
            _buttonTextSmall.clipping = TextClipping.Clip;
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
            if (tex == null) return false;
            var old = GUI.color;
            if (tint.HasValue) GUI.color = tint.Value;
            var rect = gridScale > 0f ? SpriteLibrary.AtScale(tex, box, gridScale) : SpriteLibrary.FitBottom(tex, box, maxScale);
            GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, true);
            GUI.color = old;
            return true;
        }

        /// <summary>
        /// 도트 버튼: 밝은 조각에 색을 곱해 칠하고, 누르는 동안은 눌린 조각 + 글자 2도트 아래로.
        /// GUI.Button 대신 직접 컨트롤 ID로 처리해 눌림 상태를 알 수 있게 함 (터치도 같은 이벤트).
        /// </summary>
        private GUIStyle _buttonTextSmall;

        /// <summary>글자가 작은 버튼 (좁은 칸에 여러 개 놓을 때).</summary>
        private bool SmallButton(Rect r, string text, Color color, bool enabled = true)
        {
            var keep = _buttonText; _buttonText = _buttonTextSmall ?? _buttonText;
            try { return Button(r, text, color, enabled); } finally { _buttonText = keep; }
        }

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

        // ---- UI v4 (2026-11-06): 떠 있는 알약 칸 + 오른쪽 둥근 버튼

        private void PillPanel(Rect r, Color? tint = null)
        {
            var tex = _sprites.Ui("ui_pill");
            if (tex != null) PixelSkin.Nine(r, tex, PixelSkin.PillSlice, Mathf.Max(1, PixelSkin.Scale - 1), tint ?? Color.white);
            else Fill(r, tint ?? Paper);
        }

        /// <summary>알약: 아이콘(정수 배율) + 굵은 글자. 오른쪽 끝 x를 돌려준다.</summary>
        private float DrawPill(Rect r, string icon, string text)
        {
            PillPanel(r);
            float iconW = 0f;
            var tex = icon != null ? _sprites.Icon(icon) : null;
            if (tex != null)
            {
                float k = Mathf.Max(1f, Mathf.Floor(r.height * 0.72f / tex.height));
                iconW = tex.width * k;
                GUI.DrawTexture(new Rect(Mathf.Round(r.x + r.height * 0.2f), Mathf.Round(r.center.y - tex.height * k / 2f), iconW, tex.height * k), tex);
            }
            // 칸에 안 들어가면 글자를 한 단계 줄임 (2026-11-06 Unity 확인: 재화 298·305가 "29…"로 잘렸음).
            // 여백을 줄여 재화 칸에 세 자리는 큰 글자, 네 자리는 한 단계 작은 글자(24px)로 들어가게 함 (12px까지 줄면 안 읽힘)
            float tx = r.x + r.height * 0.2f + iconW + 4;
            FitLabel(new Rect(tx, r.y, r.xMax - r.height * 0.12f - tx, r.height), text, _bold);
            return r.xMax;
        }

        private GUIStyle _roundLabel;

        private GUIStyle RoundLabelStyle()
        {
            int fs = Mathf.Max(12, _buttonText.fontSize - 12);
            if (_roundLabel == null || _roundLabel.fontSize != fs)
                _roundLabel = new GUIStyle(_buttonText) { fontSize = fs, clipping = TextClipping.Overflow };
            return _roundLabel;
        }

        /// <summary>둥근 버튼: 원(색을 곱함) + 가운데 아이콘 + 아래 작은 이름. active면 금색 테두리 느낌(밝게).</summary>
        private bool RoundButton(Rect r, string icon, string label, Color color, bool enabled = true)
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
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); clicked = enabled && r.Contains(e.mousePosition); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) e.Use();
                    break;
                case EventType.Repaint:
                    bool pressed = GUIUtility.hotControl == id && r.Contains(e.mousePosition);
                    float dy = pressed ? r.height * 0.08f : 0f;
                    var bg = _sprites.Ui("ui_round");
                    var old = GUI.color;
                    var bc = enabled ? color : new Color(0.78f, 0.75f, 0.72f);
                    GUI.color = new Color(bc.r, bc.g, bc.b, old.a);   // 바깥 GUI.color의 투명도는 그대로 (지도에선 반투명)
                    if (bg != null)
                    {
                        // 정수 배율·원래 비율(20×22)로 — 정사각형에 늘리면 테두리 도트가 들쭉날쭉했음 (2026-11-06 Unity 확인)
                        float bk = Mathf.Max(1f, Mathf.Floor(Mathf.Min(r.width / bg.width, r.height * 1.1f / bg.height)));
                        float bwid = bg.width * bk, bhei = bg.height * bk;
                        GUI.DrawTexture(new Rect(Mathf.Round(r.center.x - bwid / 2f), Mathf.Round(r.y + dy + (r.height - bhei) / 2f), bwid, bhei), bg);
                    }
                    else Fill(r, GUI.color);
                    GUI.color = old;
                    var tex = _sprites.Icon(icon);
                    if (tex != null)
                    {
                        float k = Mathf.Max(1f, Mathf.Floor(r.width * 0.55f / tex.width));
                        GUI.DrawTexture(new Rect(Mathf.Round(r.center.x - tex.width * k / 2f), Mathf.Round(r.y + dy + r.height * 0.42f - tex.height * k / 2f), tex.width * k, tex.height * k), tex);
                    }
                    if (!string.IsNullOrEmpty(label))
                    {
                        // 이름은 한 단계 작은 굵은 글자 + 진한 테두리 (2026-11-06 Unity 확인: 큰 글자가 지붕·나무 위에서 무거웠음)
                        var ls = RoundLabelStyle();
                        var lr = new Rect(r.x - r.width * 0.3f, r.yMax + 1, r.width * 1.6f, ls.fontSize * 1.3f);
                        SetTextColor(ls, new Color(0.23f, 0.16f, 0.12f, 0.9f));
                        for (int ox = -2; ox <= 2; ox += 2)
                            for (int oy = -2; oy <= 2; oy += 2)
                                if (ox != 0 || oy != 0) GUI.Label(new Rect(lr.x + ox, lr.y + oy, lr.width, lr.height), label, ls);
                        SetTextColor(ls, Color.white);
                        GUI.Label(lr, label, ls);
                    }
                    break;
            }
            return clicked;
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

        private float _tallestFurniture = -1f;

        /// <summary>가구 그림 중 가장 큰 높이(픽셀). 가구 바 아이콘 배율 계산용.</summary>
        private float TallestFurniturePx()
        {
            if (_tallestFurniture > 0f) return _tallestFurniture;
            float max = 1f;
            foreach (var f in S.Db.Furniture)
            {
                if (f.IsWall) continue;   // 벽 장식은 높이 걸린 그림이라 비교에서 뺌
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
            var r = new Rect(W * 0.08f, SafeTop + H * 0.12f, W * 0.84f, H * 0.055f);
            PaperPanel(r, new Color(1f, 0.93f, 0.75f));
            var s = new GUIStyle(_labelCenter);
            GUI.Label(r, T(_c.ToastKey), s);
        }

        private Rect PanelFrame(float W, float H, string title)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            var r = new Rect(W * 0.05f, H * 0.1f + SafeTop * 0.5f, W * 0.9f, H * 0.8f - SafeTop * 0.5f - SafeBottom * 0.5f);
            WoodPanel(r);
            GUI.Label(new Rect(r.x + W * 0.04f, r.y + H * 0.01f, r.width * 0.7f, H * 0.05f), title, _title);
            if (Button(new Rect(r.xMax - W * 0.22f, r.y + H * 0.012f, W * 0.18f, H * 0.045f), T("ui.close"), new Color(0.5f, 0.4f, 0.35f)))
                _panel = Panel.None;
            return new Rect(r.x + W * 0.04f, r.y + H * 0.07f, r.width - W * 0.08f, r.height - H * 0.09f);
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
    
        private readonly Dictionary<int, GUIStyle> _fitStyles = new Dictionary<int, GUIStyle>();

        /// <summary>한 줄 글자: 칸 너비에 들어갈 때까지 글자 크기를 12px 단위로 줄여 그린다 (도트 폰트는 12의 배수가 또렷).</summary>
        private void FitLabel(Rect r, string text, GUIStyle baseStyle)
        {
            var content = new GUIContent(text);
            for (int size = baseStyle.fontSize; size >= 12; size -= 12)
            {
                var st = FitStyle(baseStyle, size);
                if (st.CalcSize(content).x <= r.width || size <= 12) { GUI.Label(r, content, st); return; }
            }
        }

        private GUIStyle FitStyle(GUIStyle baseStyle, int size)
        {
            int key = baseStyle.GetHashCode() * 31 + size;
            if (_fitStyles.TryGetValue(key, out var st) && st.fontSize == size) return st;
            st = new GUIStyle(baseStyle) { fontSize = size, wordWrap = false, clipping = TextClipping.Clip };
            _fitStyles[key] = st;
            return st;
        }
    }
}

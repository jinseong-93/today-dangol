using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 기획 v3 화면 (IMGUI, 도트 UI 스킨). 위에서부터: 상단 칩·버튼 → 쿼터뷰 카페(CafeRoomView) → 카운터(주문표·조리 기구) → 정보 줄 → 가구 바.
    /// 이 파일: 전체 배치, 상단, 방 위 표시(말풍선·결제)와 칸 누르기. 나머지는 GameGui.Counter / .Bar / .Panels / .Widgets.
    /// </summary>
    public partial class GameGui : MonoBehaviour
    {
        private enum Panel { None, Shop, Debug }

        private GameController _c;
        private Panel _panel = Panel.None;
        private Vector2 _scroll;

        // 그리기 자원
        private readonly SpriteLibrary _sprites = new SpriteLibrary();
        private CafeRoomView _room;
        private Font _font;
        private Font _fontBold;
        private bool _fontTried;
        private int _stylesForHeight = -1;
        private GUIStyle _label, _labelCenter, _small, _smallCenter, _title, _button, _box, _bubble, _bold, _buttonText;

        private static readonly Color Bg = new Color(0.98f, 0.95f, 0.90f);
        private static readonly Color Ink = new Color(0.22f, 0.17f, 0.13f);
        private static readonly Color Wood = new Color(0.54f, 0.35f, 0.23f);
        private static readonly Color WoodLight = new Color(0.78f, 0.57f, 0.36f);
        private static readonly Color Paper = new Color(0.96f, 0.89f, 0.78f);
        private static readonly Color Brown = new Color(0.45f, 0.33f, 0.25f);
        private static readonly Color Orange = new Color(0.88f, 0.52f, 0.33f);
        private static readonly Color Gray = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color Gold = new Color(1f, 0.86f, 0.40f);

        private GameSession S => _c.Session;
        private string T(string key) => S.Db.Texts.Get(key);

        // 화면 높이 비율. 아래부터 가구 바 → 정보 줄 → 카운터를 쌓고, 상단 바 아래 남는 세로는 전부 카페에
        private const float TopH = 0.112f, BottomPadH = 0.015f, BarH = 0.088f, InfoH = 0.038f, GapH = 0.005f, CounterH = 0.17f;
        private static float BarStackTop(float H) => H - (BottomPadH + BarH + GapH + InfoH) * H;
        private static float CounterTop(float H) => BarStackTop(H) - (GapH * 2 + CounterH) * H;

        private void Awake()
        {
            _c = GetComponent<GameController>();
            _room = GetComponent<CafeRoomView>();
            if (_room == null) _room = gameObject.AddComponent<CafeRoomView>();
        }

        // ================================================================== 메인

        private void OnGUI()
        {
            if (_c == null || S == null) return;
            EnsureStyles();
            float W = Screen.width, H = Screen.height;
            bool modal = _panel != Panel.None || _c.ShowOfflinePopup;

            DrawHud(W, H, modal);
            DrawRoomOverlay(new Rect(W * 0.01f, H * TopH, W * 0.98f, CounterTop(H) - H * TopH - H * GapH), modal);
            DrawCounter(W, H, CounterTop(H), modal);
            DrawFurnitureBar(W, H, BarStackTop(H), modal);
            DrawToast(W, H);

            if (_c.ShowOfflinePopup) DrawOfflinePopup(W, H);
            else if (_panel == Panel.Shop) DrawShop(W, H);
            else if (_panel == Panel.Debug) DrawDebug(W, H);
        }

        // ================================================================== 상단

        private void DrawHud(float W, float H, bool modal)
        {
            float pad = W * 0.03f, gap = pad * 0.5f;
            float chipH = H * 0.05f, chipY = H * 0.012f;
            float x = pad;
            x = DrawStatChip(new Rect(x, chipY, W * 0.42f, chipH), "hud_coin", $"{S.Coins:N0}") + gap;
            DrawStatChip(new Rect(x, chipY, W - pad - x, chipH), "react_smile",
                string.Format(T("ui.guests_now"), S.Visits.Count, S.SeatCount));

            float bw = (W - pad * 2 - gap) / 2f;
            float by = H * 0.068f, bh = H * 0.04f;
            if (Button(new Rect(pad, by, bw, bh), T("ui.shop"), Brown, !modal)) { _panel = Panel.Shop; _scroll = Vector2.zero; }
            if (Button(new Rect(pad + bw + gap, by, bw, bh), T("ui.debug"), Brown, !modal)) { _panel = Panel.Debug; _scroll = Vector2.zero; }
        }

        // ================================================================== 방 위 표시 (그림은 CafeRoomView)

        private Visit _balloonVisit;      // 이름표 풍선을 띄운 손님
        private float _balloonUntil;

        private void DrawRoomOverlay(Rect region, bool modal)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint) _room.SetRegion(region);
            _room.SelectedCell = _selectedCell;
            UpdateHighlights();
            if (_balloonVisit != null && (Time.unscaledTime > _balloonUntil || !IsVisiting(_balloonVisit))) _balloonVisit = null;

            int k = BubbleScale();
            var hits = new List<(Rect r, Visit v)>();

            // 손님 머리 위: 주문 메뉴(완성됐으면 반짝) / 식사 중 웃음
            foreach (var v in S.Visits)
            {
                if (!_room.IsVisitSettled(v) || v == _balloonVisit) continue;
                string icon = v.Phase == VisitPhase.Eating ? "react_smile" : v.Menu != null ? "menu_" + v.Menu.id : "think";
                var br = DrawIconBubble(_room.GuiAboveVisit(v), icon, k, v.Menu != null ? T(v.Menu.nameKey) : "…");
                if (v.Phase == VisitPhase.Ordered && IsReady(v)) DrawReadyMark(br, k);
                hits.Add((br, v));
            }

            if (_balloonVisit != null) DrawGuestBalloon(_balloonVisit, region);

            // 결제: 떠나는 손님 머리 위에 동전 + 코인 (빠른 서빙이면 팁 표시)
            foreach (var p in S.Payments)
            {
                if (!_room.TryGetLeavingHeadGui(p.Seat, out var tip))
                {
                    var r = _room.CellToGuiRect(p.Seat);
                    tip = new Vector2(r.center.x, r.y - r.height * 1.6f);
                }
                var br = DrawIconBubble(tip, "hud_coin", k, "");
                string text = $"+{p.Coins}" + (p.Fast ? $" {T("ui.tip_short")}" : "");
                var size = _bold.CalcSize(new GUIContent(text));
                var label = new Rect(br.xMax + 2, br.y + br.height * 0.15f, size.x + 16, br.height * 0.5f);
                if (label.xMax > region.xMax) label.x = br.x - label.width - 2;   // 화면 오른쪽 끝이면 말풍선 왼쪽에
                PaperPanel(label, p.Fast ? Gold : (Color?)null, 1);
                GUI.Label(label, text, new GUIStyle(_bold) { alignment = TextAnchor.MiddleCenter });
            }

            // ---- 누르기 (말풍선 → 칸)
            if (modal || e.type != EventType.MouseDown) return;
            var m = e.mousePosition;
            foreach (var h in hits)
            {
                if (!h.r.Contains(m)) continue;
                ToggleBalloon(h.v);
                e.Use();
                return;
            }
            if (region.Contains(m) && _room.TryGuiToCell(m, out var cell))
            {
                OnRoomCellClicked(cell);
                e.Use();
            }
        }

        private bool IsVisiting(Visit v)
        {
            foreach (var x in S.Visits) if (x == v) return true;
            return false;
        }

        private bool IsReady(Visit v)
        {
            foreach (var t in S.Tickets) if (t.Visit == v) return t.State == TicketState.Ready;
            return false;
        }

        /// <summary>완성된 메뉴를 기다리는 손님 말풍선 모서리에 반짝이(노란 점).</summary>
        private void DrawReadyMark(Rect bubble, int k)
        {
            float s = 4 * k;
            var r = new Rect(bubble.xMax - s - k, bubble.y - k, s, s);
            Fill(r, Ink);
            Fill(new Rect(r.x + k, r.y + k, r.width - 2 * k, r.height - 2 * k), Gold);
        }

        private int BubbleScale() => Mathf.Max(2, Mathf.RoundToInt(_room.PixelScale));

        private void ToggleBalloon(Visit v)
        {
            if (_balloonVisit == v) { _balloonVisit = null; return; }
            _balloonVisit = v;
            _balloonUntil = Time.unscaledTime + 3f;
        }

        /// <summary>손님을 누르면: 이름 + 지금 상태 (주문 메뉴 / 먹는 중 / 자리로 가는 중).</summary>
        private void DrawGuestBalloon(Visit v, Rect region)
        {
            string name = T(v.Guest.nameKey);
            string line = v.Phase == VisitPhase.Eating ? string.Format(T("ui.guest_eating"), name)
                : v.Phase == VisitPhase.Walking ? string.Format(T("ui.guest_walking"), name)
                : string.Format(T("ui.guest_tag"), name, v.Menu != null ? T(v.Menu.nameKey) : "");
            var content = new GUIContent(line);
            var size = _small.CalcSize(content);
            float w = Mathf.Min(region.width * 0.8f, size.x + 24), h = size.y + 16;
            var tip = _room.GuiAboveVisit(v);
            var r = new Rect(tip.x - w / 2f, tip.y - h - 10, w, h);
            r.x = Mathf.Clamp(r.x, region.x, region.xMax - r.width);
            r.y = Mathf.Max(region.y, r.y);
            Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ink);
            Fill(r, Color.white);
            Fill(new Rect(Mathf.Clamp(tip.x, r.x + 6, r.xMax - 14) - 4, r.yMax, 8, 8), Ink);   // 꼬리
            GUI.Label(r, line, _smallCenter);
        }

        // ================================================================== 칸 누르기 (가구 놓기·고르기·옮기기)

        private Cell? _selectedCell;      // 옮기거나 보관하려고 고른 가구·테이블

        /// <summary>
        /// 가구 바에서 고른 가구가 있으면 놓기. 놓인 것을 고른 상태면 빈 칸으로 옮기기.
        /// 아무것도 안 고른 상태: 손님이 앉은 의자 → 이름표, 가구·테이블 → 고르기.
        /// </summary>
        private void OnRoomCellClicked(Cell cell)
        {
            if (_selectedInventory >= 0)
            {
                if (!S.PlaceFromInventory(_selectedInventory, cell)) { _selectedInventory = -1; SelectOrInspect(cell); }
                else _selectedInventory = -1;   // 같은 종류가 더 있으면 가구 바가 다시 고름
                return;
            }
            if (_selectedCell.HasValue)
            {
                var from = _selectedCell.Value;
                if (cell == from) { _selectedCell = null; return; }
                if (S.Layout.IsEmpty(cell))
                {
                    if (!S.MoveItem(from, cell)) _c.ShowToast("ui.in_use");
                    _selectedCell = null;
                    return;
                }
            }
            SelectOrInspect(cell);
        }

        private void SelectOrInspect(Cell cell)
        {
            foreach (var v in S.Visits)
            {
                if (v.Seat != cell) continue;
                ToggleBalloon(v);
                return;
            }
            bool hasItem = S.ItemAt(cell) != null;
            ClearSelection();
            if (hasItem) _selectedCell = cell;
        }

        /// <summary>좌석 가구를 놓으려고 할 때: 테이블 옆 빈 칸(놓으면 바로 좌석이 되는 칸)을 초록으로.</summary>
        private void UpdateHighlights()
        {
            _room.HighlightCells.Clear();
            var def = _selectedInventory >= 0 && _selectedInventory < S.Inventory.Count ? S.Db.GetFurniture(S.Inventory[_selectedInventory]) : null;
            if (def == null && _barFocusId != null) def = S.Db.GetFurniture(_barFocusId);
            if (def == null || !def.IsSeat) return;
            foreach (var t in S.Layout.Tables)
            {
                foreach (var c in new[] { new Cell(t.X + 1, t.Y), new Cell(t.X - 1, t.Y), new Cell(t.X, t.Y + 1), new Cell(t.X, t.Y - 1) })
                    if (S.Layout.IsEmpty(c) && !_room.HighlightCells.Contains(c)) _room.HighlightCells.Add(c);
            }
        }

        private void ClearSelection()
        {
            _selectedInventory = -1;
            _selectedCell = null;
            _barFocusId = null;
        }
    }
}

using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v6 영업 화면 (docs/game-design-v6.md, 2026-11-09 1분 확인판).
    /// 영업 중: 손님 말풍선(주문 + 인내심 게이지 초록·노랑·빨강) · 주방 진행 · 그릇 · 머신 앞 잔 게이지 + '꾹 눌러 내리기' · 콤보·완벽 글자 · 남은 시간·콤보 띠.
    /// 누르기: 머신·픽업대·손님·그릇·바닥 → 사장님이 그리로 (마지막에 누른 곳). 손 위 아이콘 → 내려놓기. 영업 전·뒤(준비·결과)는 꾸미기·가게가 그대로 돎.
    /// </summary>
    public partial class GameGui
    {
        private bool ShiftOpen => S.ShiftMode && S.Shift.IsOpen;

        private int _pourId;
        /// <summary>'꾹' 버튼을 실제로 누르고 있는 중인지. 이때만 ReleasePour가 hotControl을 풂.</summary>
        private bool _pourHeld;

        /// <summary>
        /// 누르는 중에 영업이 끝나거나(결과 창) 앱이 멈추면 손을 뗀 이벤트가 '꾹' 버튼에 안 옴 → hotControl이 남아 다른 버튼이 다 안 눌림 (2026-11-09 코드 검토).
        /// 영업이 닫힌 화면에서 부르면 풀어 줌.
        /// </summary>
        private void OnApplicationPause(bool paused) { if (paused) ReleasePour(); }

        /// <remarks>
        /// 2026-11-11 사용자 "정원 팝업에서 닫기를 눌러도 안 닫힌다": 컨트롤 ID는 그리는 순서대로 매겨져서, 영업이 끝난 화면의 첫 버튼
        /// (정원 창 [닫기] · 결과 창 · '?')이 지난 영업의 '꾹' 버튼과 같은 번호가 됨. 그런데 여기서 매 프레임 "hotControl == _pourId면 풀기"를 해서
        /// 그 버튼을 누른 것까지 계속 풀어 버림 → 뗄 때 눌린 걸로 안 쳐짐. '꾹'을 실제로 누르고 있던 경우에만 한 번 풀도록.
        /// </remarks>
        public void ReleasePour()
        {
            if (_pourHeld)
            {
                if (_pourId != 0 && GUIUtility.hotControl == _pourId) GUIUtility.hotControl = 0;
                _pourHeld = false;
            }
            if (S.ShiftMode && S.Shift.Pouring) S.Shift.EndPour();
        }

        private GUIStyle _titleCenter;
        private GUIStyle TitleCenter => _titleCenter != null && _titleCenter.fontSize == _title.fontSize ? _titleCenter : (_titleCenter = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter });
        private GUIStyle _popStyle;

        private static readonly Color ShiftGold = new Color(1f, 0.85f, 0.35f);
        private static readonly Color PatGreen = new Color(0.55f, 0.8f, 0.45f);
        private static readonly Color PatYellow = new Color(0.98f, 0.78f, 0.35f);
        private static readonly Color PatRed = new Color(0.93f, 0.45f, 0.38f);
        private static readonly Color CoffeeBrown = new Color(0.45f, 0.27f, 0.16f);

        private void DrawShiftOverlay(Rect region, bool modal, int k)
        {
            var sh = S.Shift;
            if (_decorate) { _decorate = false; ClearSelection(); }

            // ---- 주방: 만드는 중이면 진행 막대 (픽업대 위엔 그림이 이미 올라가 있음)
            int slots = Mathf.Max(1, S.Config.shift.kitchenSlots);
            for (int i = 0; i < sh.Kitchen.Count && i < slots; i++)
            {
                var j = sh.Kitchen[i];
                var ks = S.ShiftStations.Find(x => x.role == "kitchen");
                if (ks == null) break;
                var tip = _room.GuiAboveStation(new Cell(ks.x, ks.y), 44f + i * 18f, 6f + i * 18f);   // 오븐 그림 바로 위
                float w = 18f * k, h = 3f * k;
                // 아이콘 + 막대 묶음이 오븐 가운데에 오게 (막대만 가운데면 아이콘만큼 왼쪽으로 치우쳐 보였음)
                var kic = _sprites.Icon("menu_" + j.Menu);
                float iconW = kic != null ? kic.width * k + 2 : 0f;
                var bar = new Rect(Mathf.Round(tip.x - (w + iconW) / 2f + iconW), Mathf.Round(tip.y - h - 2 * k), w, h);
                Fill(new Rect(bar.x - k, bar.y - k, bar.width + 2 * k, bar.height + 2 * k), new Color(0.3f, 0.2f, 0.14f));
                Fill(new Rect(bar.x, bar.y, bar.width * (1f - j.Remaining / Mathf.Max(0.01f, j.Total)), bar.height), PatYellow);
                var ic = _sprites.Icon("menu_" + j.Menu);
                if (ic != null) GUI.DrawTexture(new Rect(bar.x - ic.width * k - 2, bar.center.y - ic.height * k / 2f, ic.width * k, ic.height * k), ic);
            }

            // ---- 손님: 주문 말풍선 + 인내심
            var seatHits = new List<(Rect r, Cell seat)>();
            foreach (var g in sh.Guests)
            {
                if (g.State == ShiftGuestState.Gone || g.State == ShiftGuestState.Walking) continue;
                var head = _room.GuiAboveShiftGuest(g);
                if (g.State == ShiftGuestState.AtDoor)
                {
                    if (!_room.ShiftGuestArrived(g)) continue;
                    // 자리가 없어 문 앞에서 기다림: 작은 게이지만
                    var gr = new Rect(Mathf.Round(head.x - 9 * k), Mathf.Round(head.y - 4 * k), 18 * k, 2 * k);
                    DrawPatienceBar(gr, sh, g);
                    continue;
                }
                bool red = g.State == ShiftGuestState.Waiting && sh.BandOf(g) == PatienceBand.Red;
                var oldC = GUI.color;
                if (red && Mathf.FloorToInt(Time.unscaledTime * 4f) % 2 == 0) GUI.color = new Color(1f, 0.75f, 0.7f, 1f);
                string icon = g.State == ShiftGuestState.Waiting ? "menu_" + g.Menu : "react_smile";
                var bub = DrawIconBubble(head, icon, k, "?");
                GUI.color = oldC;
                if (g.State == ShiftGuestState.Waiting)
                {
                    if (g.Special) DrawSpecialTag(bub, k);                                  // 오늘의 특별 메뉴 주문 (비싸게 받음)
                    if (sh.Hands.Exists(x => x.Menu == g.Menu)) DrawReadyMark(bub, k);   // 손에 든 걸 줄 수 있음
                    if (g.Favorite) DrawHeartMark(bub, k);
                    DrawPatienceBar(new Rect(bub.x + 2 * k, bub.yMax + k, bub.width - 4 * k, 2 * k), sh, g);
                }
                seatHits.Add((bub, g.Seat));
                seatHits.Add((_room.GuiShiftGuestBody(g), g.Seat));
            }

            // ---- 먹고 간 자리: 그릇 (누르거나 옆을 지나가면 치움)
            int dk = Mathf.Max(1, k);
            foreach (var seat in sh.Seats.Values)
            {
                if (!seat.Dirty) continue;
                var dp = _room.GuiDishNear(seat.Cell);
                var dish = _sprites.Icon("dish_dirty");
                Rect ir = dish != null ? new Rect(Mathf.Round(dp.x - dish.width * dk / 2f), Mathf.Round(dp.y - dish.height * dk), dish.width * dk, dish.height * dk) : new Rect(dp.x - 8 * dk, dp.y - 16 * dk, 16 * dk, 16 * dk);
                if (dish != null) GUI.DrawTexture(ir, dish);
                seatHits.Add((new Rect(ir.x - ir.width * 0.4f, ir.y - ir.height * 0.6f, ir.width * 1.8f, ir.height * 2f), seat.Cell));
            }

            // ---- 머신 앞: 잔 게이지 + 꾹 버튼 (방 누르기보다 먼저 이벤트를 받음)
            DrawPourUi(region, sh, modal, k);

            // ---- 손에 든 것: 누르면 내려놓기 (아무도 안 시킨 것 치우기)
            var handHits = new List<(Rect r, int i)>();
            if (!sh.Pouring) for (int i = 0; i < sh.Hands.Count; i++) handHits.Add((_room.GuiHandIcon(i, sh.Hands.Count), i));

            // 사장님이 가는 곳: 그 칸 네 귀퉁이에 금색 꺾쇠 (걷는 동안 깜빡) — 탭이 먹혔는지 바로 보이게
            if (sh.OwnerPath.Count > 0 && sh.Goal != OwnerGoal.None) DrawGoalMark(_room.CellToGuiRect(sh.GoalCell), k);

            DrawPayments(region, k);
            DrawShiftPops(k);
            DrawShiftStrip(region);
            if (ShowGuide) DrawGuideArrow(sh, k);
            if (_howToOpen) { DrawHowTo(region, modal); if (Event.current.type == EventType.MouseDown) Event.current.Use(); return; }

            // ---- 누르기
            if (!RoomPointer(region, modal, out var m)) return;
            foreach (var h in handHits)
                if (h.r.Contains(m) && !sh.Guests.Exists(g => g.State == ShiftGuestState.Waiting && g.Menu == sh.Hands[h.i].Menu)) { sh.Drop(h.i); Sfx.I.Play("tap"); return; }
            // v6: 배경 카운터 위 머신·오븐·픽업대 그림을 눌러도 (그림이 바닥 칸 위 벽까지 솟아 있음)
            if (_room.IsV6Room)
                foreach (var st in new[] { sh.MachineCell, sh.PickupCell, sh.KitchenCell })
                    if (_room.GuiStationRect(st).Contains(m) && sh.TapCell(st)) { Sfx.I.Play("tap", 0.6f); return; }
            foreach (var h in seatHits) if (h.r.Contains(m) && sh.TapCell(h.seat)) { Sfx.I.Play("tap", 0.6f); return; }
            if (TryRoomCell(m, out var cell) && sh.TapCell(cell))
            {
                Sfx.I.Play("tap", 0.6f);
                if (sh.Goal == OwnerGoal.Pickup && sh.Hands.Count >= sh.HandsMax) _c.ShowToast("ui.shift_hands_full");
            }
        }

        private void DrawGoalMark(Rect r, int k)
        {
            if (r.width <= 0f) return;
            float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f);
            var c = new Color(ShiftGold.r, ShiftGold.g, ShiftGold.b, a);
            float t = Mathf.Max(1, k), l = Mathf.Max(4f, r.width * 0.22f);
            Fill(new Rect(r.x, r.y, l, t), c); Fill(new Rect(r.x, r.y, t, l * 0.6f), c);
            Fill(new Rect(r.xMax - l, r.y, l, t), c); Fill(new Rect(r.xMax - t, r.y, t, l * 0.6f), c);
            Fill(new Rect(r.x, r.yMax - t, l, t), c); Fill(new Rect(r.x, r.yMax - l * 0.6f, t, l * 0.6f), c);
            Fill(new Rect(r.xMax - l, r.yMax - t, l, t), c); Fill(new Rect(r.xMax - t, r.yMax - l * 0.6f, t, l * 0.6f), c);
        }

        /// <summary>인내심 막대: 남은 만큼, 색 = 초록·노랑·빨강 (콤보 기준과 같은 경계).</summary>
        private void DrawPatienceBar(Rect r, Shift sh, ShiftGuest g)
        {
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.3f, 0.2f, 0.14f, 0.7f));
            var band = sh.BandOf(g);
            var col = band == PatienceBand.Green ? PatGreen : band == PatienceBand.Yellow ? PatYellow : PatRed;
            Fill(new Rect(r.x, r.y, r.width * g.PatienceLeft, r.height), col);
        }

        /// <summary>
        /// 음료 내리기 (4-2): 머신 위 잔 — 차오르는 갈색, 선(금색) + 완벽 칸. 아래 큰 버튼을 누르고 있으면 차고, 떼면 판정.
        /// 버튼은 컨트롤 ID로 직접: 누른 손가락이 버튼 밖으로 나가도 뗄 때까지 내림.
        /// </summary>
        private void DrawPourUi(Rect region, Shift sh, bool modal, int k)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            _pourId = id;
            if (!sh.HasMachine) return;
            var e = Event.current;
            if (!sh.AtMachine)
            {
                if (GUIUtility.hotControl == id && _pourHeld) GUIUtility.hotControl = 0;   // '꾹'을 누른 채 머신을 떠남 (같은 번호의 다른 버튼은 건드리지 않음)
                _pourHeld = false;
                if (sh.PourFill > 0f) DrawCup(sh, k, 0.6f);     // 반쯤 찬 잔이 머신에 남아 있음
                return;
            }
            DrawCup(sh, k, 1f);

            float W = Screen.width, H = Screen.height;
            var b = new Rect(region.center.x - W * 0.3f, region.yMax - H * 0.11f, W * 0.6f, H * 0.08f);
            _pourButtonTop = b.y - 4;
            bool can = sh.CanPour;
            bool held = GUIUtility.hotControl == id;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!modal && b.Contains(e.mousePosition))
                    {
                        GUIUtility.hotControl = id;
                        _pourHeld = true;
                        e.Use();
                        if (can) sh.BeginPour();
                    }
                    break;
                case EventType.MouseUp:
                    if (held) { GUIUtility.hotControl = 0; _pourHeld = false; sh.EndPour(); e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (held) e.Use();
                    break;
            }
            // 무슨 음료를 내리는지 버튼에 이름으로 (2026-11-11: 음료가 여러 종인데 잔도 버튼도 늘 같아 뭘 내리는지 알 수 없었음)
            string label = can || sh.Pouring ? string.Format(T("ui.shift_pour_menu"), MenuName(sh.PourMenu)) : sh.Hands.Count >= sh.HandsMax ? T("ui.shift_hands_full") : T("ui.shift_pour_none");
            var col = sh.Pouring ? new Color(0.85f, 0.55f, 0.3f) : can ? Orange : new Color(0.75f, 0.7f, 0.62f);
            var pr = held ? new Rect(b.x, b.y + 2 * k, b.width, b.height) : b;
            PaperPanel(new Rect(pr.x - 2, pr.y - 2, pr.width + 4, pr.height + 4), col, 2);
            FitLabel(new Rect(pr.x + 12, pr.y, pr.width - 24, pr.height), label, TitleCenter);
            // 이 잔을 받을 손님 말풍선에 금색 꺾쇠 (가장 급한, 아직 손에 없는 음료 손님)
            var target = can && !sh.Pouring && sh.PourFill <= 0f ? sh.PourTarget : null;
            if (target != null)
            {
                var head = _room.GuiAboveShiftGuest(target);
                var bt = _sprites.Icon("bubble");
                float bw = (bt != null ? bt.width : 22) * k, bh = (bt != null ? bt.height : 20) * k;
                DrawGoalMark(new Rect(head.x - bw / 2f, head.y - bh, bw, bh), k);
            }
        }

        private void DrawCup(Shift sh, int k, float alpha)
        {
            var cfg = S.Config.shift;
            var top = _room.GuiAboveStation(sh.MachineCell, 84f, 28f);
            float cw = 14f * k, ch = 24f * k;
            var cup = new Rect(Mathf.Round(top.x + 10 * k), Mathf.Round(top.y), cw, ch);
            Color A(Color c) => new Color(c.r, c.g, c.b, c.a * alpha);   // Fill이 GUI.color를 덮어써서 알파는 색에 곱함
            Fill(new Rect(cup.x - k, cup.y - k, cup.width + 2 * k, cup.height + 2 * k), A(Ink));
            Fill(cup, A(new Color(1f, 0.97f, 0.9f)));
            float of = Mathf.Max(0.01f, cfg.pourOverflow);
            // 완벽 칸 (선 ± 폭) 옅게, 선은 금색
            float lineY = cup.yMax - ch * (cfg.pourLine / of);
            float band = ch * (sh.PerfectBand / of);   // 머신 레벨이 오르면 넓어짐
            Fill(new Rect(cup.x, lineY - band, cw, band * 2f), A(new Color(1f, 0.9f, 0.55f, 0.6f)));
            float fill = Mathf.Clamp01(sh.PourFill / of);
            // 음료마다 다른 색 (config.shift.menus[].cupColor) + 잔 왼쪽에 그 음료 아이콘
            string pm = sh.PourMenu;
            var rule = cfg.menus.Find(m => m.id == pm);
            Color liquid = rule != null && !string.IsNullOrEmpty(rule.cupColor) && ColorUtility.TryParseHtmlString(rule.cupColor, out var parsed) ? parsed : CoffeeBrown;
            Fill(new Rect(cup.x + k, cup.yMax - ch * fill, cw - 2 * k, ch * fill), A(liquid));
            var pic = _sprites.Icon("menu_" + pm);
            if (pic != null && (sh.CanPour || sh.Pouring || sh.PourFill > 0f))
            {
                var oldCol = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(cup.x - (pic.width + 3) * k, cup.y + ch / 2f - pic.height * k / 2f, pic.width * k, pic.height * k), pic);
                GUI.color = oldCol;
            }
            Fill(new Rect(cup.x - 3 * k, Mathf.Round(lineY - k / 2f), cw + 6 * k, Mathf.Max(1, k)), A(ShiftGold));
            // 넘침 중 잠깐 막힘
            if (sh.PourBlocked > 0f) Fill(cup, A(new Color(0.93f, 0.55f, 0.42f, 0.4f)));
        }

        /// <summary>콤보 숫자·완벽·넘침 글자: 튀어 올랐다가 위로 사라짐 (0.9초).</summary>
        private void DrawShiftPops(int k)
        {
            var pops = _room.ShiftPops;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                float t = (Time.unscaledTime - p.t0) / 0.9f;
                if (t >= 1f) { pops.RemoveAt(i); continue; }
                float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
                var at = _room.GuiOfWorld(p.world);
                at.y -= 30f * t * k;
                int size = Mathf.RoundToInt(_bold.fontSize * p.size * pop);
                if (_popStyle == null) _popStyle = new GUIStyle(_bold) { alignment = TextAnchor.MiddleCenter };
                _popStyle.fontSize = Mathf.Max(8, size);
                var gc = new GUIContent(p.text);
                var sz = _popStyle.CalcSize(gc);
                var r = new Rect(at.x - sz.x / 2f, at.y - sz.y / 2f, sz.x, sz.y);
                float a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                var old = GUI.color;
                _popStyle.normal.textColor = Ink;
                GUI.color = new Color(1f, 1f, 1f, a);
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx * k * 0.6f, r.y + dy * k * 0.6f, r.width, r.height), gc, _popStyle);
                _popStyle.normal.textColor = p.color;
                GUI.Label(r, gc, _popStyle);
                GUI.color = old;
            }
        }

        /// <summary>방 위 띠: 남은 시간 · 콤보(오를 때 통통) · 몰림 · (첫 영업이면) 조작 안내.</summary>
        private void DrawShiftStrip(Rect region)
        {
            var sh = S.Shift;
            float h = Screen.height * 0.034f;
            var r = new Rect(region.x + 8, region.y + 8, region.width * 0.62f, h);
            PaperPanel(r, sh.IsRush ? new Color(1f, 0.82f, 0.7f) : (Color?)null);
            int t = Mathf.CeilToInt(sh.TimeLeft);
            string line = sh.Phase == ShiftPhase.Closing ? T("ui.shift_closing") : string.Format(T("ui.shift_time"), $"{t / 60}:{t % 60:00}");
            if (sh.IsRush) line += "  ·  " + T("ui.shift_rush");
            GUI.Label(new Rect(r.x + 10, r.y, r.width - 20, r.height), line, _bold);
            // 콤보: 띠 오른쪽에 크게 (2부터)
            if (sh.Combo >= 2)
            {
                float since = Time.unscaledTime - _room.ComboBumpAt;
                float bump = since < 0.25f ? 1f + 0.35f * Mathf.Sin(since / 0.25f * Mathf.PI) : 1f;
                if (_popStyle == null) _popStyle = new GUIStyle(_bold) { alignment = TextAnchor.MiddleCenter };
                _popStyle.fontSize = Mathf.RoundToInt(_bold.fontSize * 1.4f * bump);
                _popStyle.normal.textColor = ShiftGold;
                var cr = new Rect(r.xMax + 6, r.y - h * 0.2f, region.width - r.width - 22, h * 1.4f);
                PaperPanel(cr, new Color(0.35f, 0.24f, 0.16f));
                GUI.Label(cr, string.Format(T("ui.shift_combo"), sh.Combo), _popStyle);
            }
            // 별 목표가 지금 어디까지 왔는지 (2026-11-13): 별이 뭔지 결과 창에서야 알 수 있었음 → 시간 띠 바로 아래에 늘 작게
            float yNext = r.yMax + 4;
            var goals = S.Config.shift.starGoals;
            if (goals != null && goals.enabled)
            {
                var gr = new Rect(r.x, yNext, r.width, h * 0.85f);
                PaperPanel(gr, new Color(1f, 0.97f, 0.9f, 0.92f), 1);
                var st = sh.Stats;
                string Star(bool ok) => ok ? "<color=#C7801A>★</color>" : "☆";
                string track = string.Format(T("ui.goal_track"),
                    Star(st.LeftUnserved <= goals.maxMissed), st.LeftUnserved, goals.maxMissed,
                    Star(st.BestCombo >= goals.combo), st.BestCombo, goals.combo,
                    Star(st.Perfects >= goals.perfects), st.Perfects, goals.perfects);
                FitLabel(new Rect(gr.x + 10, gr.y, gr.width - 20, gr.height), track, _small);
                yNext = gr.yMax + 4;
            }
            // 처음 겪는 일 한 줄 (빨간 손님 · 콤보 · 두 손 · 특별 메뉴 · 직원 · 그냥 간 손님): 6초, 한 번에 하나, 사이는 4초 띄움
            if (Time.unscaledTime > _tipUntil + 4f)
            {
                string key = sh.PendingTip();
                if (key != null && S.MarkTip(key)) { _tipKey = key; _tipUntil = Time.unscaledTime + 6f; }
            }
            bool tipNow = _tipKey != null && Time.unscaledTime < _tipUntil;
            // 지금 할 일 안내 (처음 3판, 또는 '?'로 켬). 처음 겪는 일이 뜬 6초 동안은 그 자리를 비켜 줌
            // (2026-11-20 다듬기: 위쪽 띠가 최대 4줄이라 창·카운터 위를 가렸음 → 최대 3줄)
            if (ShowGuide) PickGuide(sh);   // 안내 화살표가 늘 지금 할 일을 가리키게 — 줄을 숨긴 6초 동안 예전 대상에 멈춰 있었음 (2026-11-20 검토)
            if (ShowGuide && !tipNow) { DrawGuideLine(new Rect(r.x, yNext, region.width - 16, h * 1.25f)); yNext += h * 1.25f + 4; }
            if (tipNow)
            {
                var tr = new Rect(r.x, yNext, region.width - 16, h * 1.25f);
                PaperPanel(tr, new Color(0.86f, 0.95f, 0.8f), 1);
                if (_wrapStyle == null || _wrapStyle.fontSize != _small.fontSize) _wrapStyle = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
                GUI.Label(new Rect(tr.x + 10, tr.y + 2, tr.width - 20, tr.height - 4), T("tip." + _tipKey), _wrapStyle);
                yNext = tr.yMax + 4;
            }
            // '?' 영업 방법 카드
            float qs = h * 1.1f;
            var qb = new Rect(region.xMax - qs - 10, yNext + 2, qs, qs);
            if (SmallButton(qb, "?", new Color(0.62f, 0.78f, 0.5f))) _howToOpen = !_howToOpen;
        }

        private static readonly Color ModalDim = new Color(0.12f, 0.08f, 0.05f, 0.35f);   // 결과 창·영업 방법 카드 뒤 (따뜻한 어둠)

        private string _tipKey;
        private float _tipUntil = -99f;

        /// <summary>영업 전(시작 버튼)·뒤(결과). 꾸미기·가게·집은 이때 평소대로.</summary>
        private void DrawShiftIdle(Rect region, bool modal)
        {
            ReleasePour();
            var sh = S.Shift;
            float W = Screen.width, H = Screen.height;
            if (sh.Phase == ShiftPhase.Result)
            {
                var st = sh.Stats;
                LogShiftResult(sh);
                var goals = S.Config.shift.starGoals;
                bool byGoals = goals != null && goals.enabled;
                var p = new Rect(region.x + region.width * 0.1f, region.y + region.height * 0.18f, region.width * 0.8f, region.height * (byGoals ? 0.5f : 0.42f));
                Fill(region, ModalDim);   // 뒤를 살짝 어둡게 (2026-11-20: 결과 창 위쪽이 같은 크림색 카페 벽과 섞여 창문이 창 안에 든 것처럼 보였음)
                PaperPanel(p);
                float y = p.y + 14, lh = H * 0.04f;
                GUI.Label(new Rect(p.x, y, p.width, lh), string.Format(T("ui.shift_result_title"), S.ShiftsPlayed), TitleCenter); y += lh * 1.2f;
                string stars = "";
                for (int i = 0; i < 3; i++) stars += i < st.Stars ? "★" : "☆";
                GUI.Label(new Rect(p.x, y, p.width, lh * 1.3f), stars, TitleCenter); y += lh * 1.4f;
                GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh), string.Format(T("ui.shift_result_line"), st.Served, st.Coins.ToString("N0"), st.Tips.ToString("N0")), _labelCenter); y += lh;
                // 내 최고 기록 (2026-11-10): 넘었으면 금색으로 — 글자색 태그로 (contentColor는 잉크색에 곱해져 거의 검정이 됐음, 2026-11-11 코드 검토)
                {
                    string best = st.NewBest ? "<color=#C7801A><b>" + string.Format(T("ui.shift_best_new"), st.PrevBest.ToString("N0")) + "</b></color>"
                                             : string.Format(T("ui.shift_best"), S.ShiftBestCoins.ToString("N0"));
                    GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh * 0.85f), best, _smallCenter); y += lh * 0.95f;
                }
                if (byGoals)   // 별 목표 3개: 이룬 건 ★, 못 이룬 건 ☆ + 이번 판 값
                {
                    void Goal(bool ok, string key, int need, int got)
                    {
                        FitLabel(new Rect(p.x + 16, y, p.width - 32, lh * 0.85f), (ok ? "★  " : "☆  ") + string.Format(T(key), need, got), _smallCenter);
                        y += lh * 0.85f;
                    }
                    Goal(st.StarMissed, "ui.star_missed", goals.maxMissed, st.LeftUnserved);
                    Goal(st.StarCombo, "ui.star_combo", goals.combo, st.BestCombo);
                    Goal(st.StarPerfect, "ui.star_perfect", goals.perfects, st.Perfects);
                }
                else { GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh), string.Format(T("ui.shift_result_more"), st.BestCombo, st.Perfects, st.LeftUnserved), _smallCenter); y += lh; }
                string extra = (st.Specials > 0 ? string.Format(T("ui.shift_result_special"), st.Specials) : "")
                             + (S.AnyHarvestable ? (st.Specials > 0 ? "  ·  " : "") + T("ui.sg_ripe_hint") : "");
                if (extra.Length > 0) GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh), extra, _smallCenter);
                y += lh * 0.6f;
                // 한 판 더 (합격 기준 '한 판 더 하고 싶다' — 바로 다시 시작) · 다음 영업 준비 (꾸미기·가게로)
                float bw = (p.width - 48) / 2f, by = p.yMax - lh * 1.5f;
                if (Button(new Rect(p.x + 16, by, bw, lh * 1.1f), T("ui.shift_again"), Orange, !modal)) { sh.Dismiss(); ClearSelection(); sh.Start(); }
                if (Button(new Rect(p.xMax - 16 - bw, by, bw, lh * 1.1f), T("ui.shift_next"), new Color(0.75f, 0.7f, 0.62f), !modal)) { sh.Dismiss(); ClearSelection(); }
                if (!modal && Event.current.type == EventType.MouseDown && p.Contains(Event.current.mousePosition)) Event.current.Use();   // 결과 창 뒤 방은 안 눌림
                return;
            }
            if (_decorate || IsHome) { _gardenOpen = false; return; }
            if (_gardenOpen) { DrawGardenPanel(region, modal); return; }
            if (_howToOpen || (S.ShiftsPlayed == 0 && !_howToSeen)) { DrawHowTo(region, modal); return; }
            {
                float qs = Screen.height * 0.04f;
                // 왼쪽 위 (2026-11-20: 오른쪽 위는 '가게' 둥근 버튼 자리 — 겹쳐서 '?'가 먼저 눌려 가게 대신 영업 방법이 열렸음)
                if (SmallButton(new Rect(region.x + 10, region.y + 10, qs, qs), "?", new Color(0.62f, 0.78f, 0.5f), !modal)) _howToOpen = true;
            }
            var b = new Rect(region.center.x - W * 0.17f, region.yMax - H * 0.085f, W * 0.44f, H * 0.06f);
            if (Button(b, string.Format(T("ui.shift_start"), S.ShiftsPlayed + 1), Orange, !modal))
            {
                ClearSelection();
                sh.Start();
            }
            // 한 판도 안 했으면 시작 버튼 위에 화살표 (카드를 닫고 나서 어디를 눌러야 하는지)
            if (S.ShiftsPlayed == 0 && Event.current.type == EventType.Repaint)
            {
                var atex = _sprites.Icon("guide_arrow");
                if (atex != null)
                {
                    float asz = atex.width * BubbleScale() * 1.5f, bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 10f;
                    GUI.DrawTexture(new Rect(Mathf.Round(b.center.x - asz / 2f), Mathf.Round(b.y - asz - bob - 4), asz, asz), atex);
                }
            }
            // 정원 버튼 (왼쪽) — 다 익은 게 있으면 '!' 깜빡
            var gb = new Rect(b.x - W * 0.25f, b.y, W * 0.22f, b.height);
            if (Button(gb, T("ui.sg"), new Color(0.62f, 0.78f, 0.5f), !modal)) { _gardenOpen = true; ClearSelection(); _room.ScrollToV6Garden(); }
            if (S.AnyHarvestable && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0)
            {
                var dot = new Rect(gb.xMax - 14 * BubbleScale() / 2f, gb.y - 6, 18, 18);
                Fill(dot, Ink); Fill(new Rect(dot.x + 2, dot.y + 2, dot.width - 4, dot.height - 4), ShiftGold);
            }
            // v6 텃밭 바로 누르기 — 버튼을 먼저 그려 버튼 위 누르기는 버튼이 가져감
            DrawV6PlotTaps(region, modal);
            DrawOwnerHatTap(region, modal);
            // 가구에 길이 막힌 자리 (2026-11-10): 그런 자리엔 영업 때 손님이 안 앉음 → 왜 손님이 적은지 알려 줌. 0.5초마다 다시 셈.
            if (Time.unscaledTime >= _blockedSeatsAt) { _blockedSeats = sh.UnreachableSeatCount(); _blockedSeatsAt = Time.unscaledTime + 0.5f; }
            if (_blockedSeats > 0)
            {
                var warn = new Rect(gb.x, b.y - H * (S.TodaySpecial != null ? 0.082f : 0.037f), b.xMax - gb.x, H * 0.032f);   // 버튼 위 (특별 메뉴 띠가 있으면 그 위)
                PaperPanel(warn, new Color(1f, 0.8f, 0.72f), 1);
                FitLabel(warn, string.Format(T("ui.shift_blocked_seats"), _blockedSeats), _smallCenter);
            }
            // 지금 하면 좋은 일 한 줄 (2026-11-13): 살 수 있는 게 생겼을 때·밭이 익었을 때만. 0.5초마다 다시 봄
            if (Time.unscaledTime >= _hintAt) { _hint = S.ShiftHint(); _hintAt = Time.unscaledTime + 0.5f; }
            if (_hint != null)
            {
                float up = 0.045f + (S.TodaySpecial != null ? 0.045f : 0f) + (_blockedSeats > 0 ? 0.037f : 0f);
                var hr = new Rect(gb.x, b.y - H * up, b.xMax - gb.x, H * 0.038f);
                PaperPanel(hr, new Color(0.86f, 0.95f, 0.8f), 1);
                string text = _hint.Num >= 0 ? string.Format(T(_hint.Key), _hint.Num.ToString("N0"))
                            : _hint.ArgKey != null ? string.Format(T(_hint.Key), T(_hint.ArgKey)) : T(_hint.Key);
                FitLabel(new Rect(hr.x + 10, hr.y, hr.width - 20, hr.height), text, _smallCenter);
            }
            // 오늘의 특별 메뉴 (버튼 위 작은 띠)
            var sp = S.TodaySpecial;
            if (sp != null)
            {
                var r = S.Config.shift.menus.Find(m => m.id == sp);
                int n = r != null ? S.Ingredient(r.ingredient) : 0;
                var chip = new Rect(gb.x, b.y - H * 0.045f, b.xMax - gb.x, H * 0.038f);
                PaperPanel(chip, new Color(1f, 0.9f, 0.62f), 1);
                var ic = _sprites.Icon("menu_" + sp);
                float ih = chip.height - 8;
                if (ic != null) GUI.DrawTexture(new Rect(chip.x + 8, chip.y + 4, ih, ih), ic);
                GUI.Label(new Rect(chip.x + 14 + ih, chip.y, chip.width - ih - 20, chip.height),
                    $"{T("ui.special_title")}: {T(S.Db.Menus.Find(x => x.id == sp)?.nameKey ?? sp)} ×{n}", _small);
            }
        }

        // ---- 플레이 기록 (2026-11-12): 판이 끝날 때마다 한 줄을 playtest_log.txt에 덧붙이고, 디버그 '지표 복사'에도 최근 판을 넣음.
        // 왜: 수치를 전부 봇으로 어림해 왔음 — 사람이 실제로 한 판의 손님·놓침·콤보·별이 있어야 봇 어림을 고칠 수 있음.
        private readonly List<string> _shiftLines = new List<string>();
        private int _loggedShift = -1;

        private void LogShiftResult(Shift sh)
        {
            if (_loggedShift == S.ShiftsPlayed) return;   // 판 번호는 저장되는 ShiftsPlayed로 (Shift.ShiftCount는 켤 때마다 1부터)
            _loggedShift = S.ShiftsPlayed;
            var st = sh.Stats;
            int staff = 0;
            foreach (var d in S.Config.shift.staff) if (S.StaffLevel(d.id) > 0) staff++;
            string line = string.Format(T("ui.metrics_shift_line"), S.ShiftsPlayed, st.Served, st.LeftUnserved, st.Coins, st.Tips, st.BestCombo, st.Perfects, st.Spills, st.Stars,
                S.SeatCount, S.FloorLevel, staff, st.StaffServed, S.Reputation, sh.MenuBoard().Count);
            _shiftLines.Add(line);
            if (_shiftLines.Count > 40) _shiftLines.RemoveAt(0);
            try
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, "playtest_log.txt");
                System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + line + "\n");
            }
            catch (System.Exception e) { Debug.LogWarning("[지표] 영업 기록 저장 실패: " + e.Message); }
        }

        /// <summary>최근 영업 판 기록 (지표 복사용, 오래된 것부터).</summary>
        private string RecentShiftLines() => _shiftLines.Count == 0 ? "" : "\n" + string.Join("\n", _shiftLines);

        private GameSession.ShiftHintInfo _hint;
        private float _hintAt;
        private int _blockedSeats;
        private float _blockedSeatsAt;
        private bool _gardenOpen;

        // ---------------------------------------------------------------- 영업 방법 (2026-11-09, 사용자 "게임을 어떻게 하는지 모르겠다 — 쿠키는 어떻게 전달하는지, 커피는 어떻게 뽑고 주는지")

        private bool _howToOpen, _howToSeen;
        private GUIStyle _wrapLabel;
        private string _guideText;
        private Vector2? _guideTarget;

        /// <summary>처음 3판은 늘 안내.</summary>
        private bool ShowGuide => S.ShiftsPlayed < 3;

        private string MenuName(string id) => T(S.Db.Menus.Find(x => x.id == id)?.nameKey ?? id);

        /// <summary>
        /// 지금 할 일 하나를 골라 문구 + 가리킬 곳 (우선순위): 든 걸 줄 손님 → 머신 앞이면 꾹 → 커피 주문이면 머신 → 나온 음식이면 픽업대
        /// → 굽는 중이면 오븐 → 그릇 → 기다림.
        /// </summary>
        private void PickGuide(Shift sh)
        {
            _guideTarget = null;
            var waiting = sh.Guests.FindAll(g => g.State == ShiftGuestState.Waiting);
            waiting.Sort((a, b) => a.PatienceLeft.CompareTo(b.PatienceLeft));
            var give = waiting.Find(g => sh.Hands.Exists(h => h.Menu == g.Menu));
            if (give != null)
            {
                _guideText = string.Format(T("ui.guide_give"), MenuName(give.Menu));
                _guideTarget = _room.GuiAboveShiftGuest(give) - new Vector2(0f, 24f * BubbleScale());
                return;
            }
            if (sh.AtMachine && (sh.CanPour || sh.Pouring))
            {
                _guideText = T("ui.guide_pour");
                _guideTarget = new Vector2(Screen.width / 2f, _pourButtonTop);
                return;
            }
            if (sh.HasMachine && sh.PourDemand > 0 && sh.Hands.Count < sh.HandsMax)
            {
                var drink = waiting.Find(g => sh.IsPour(g.Menu));
                _guideText = string.Format(T("ui.guide_machine"), drink != null ? MenuName(drink.Menu) : "");
                _guideTarget = _room.GuiAboveStation(sh.MachineCell, 52f, 8f);
                return;
            }
            var ready = sh.Pickup.Find(m => waiting.Exists(g => g.Menu == m));
            if (ready != null && sh.Hands.Count < sh.HandsMax)
            {
                _guideText = string.Format(T("ui.guide_pickup"), MenuName(ready));
                _guideTarget = _room.GuiAboveStation(sh.PickupCell, 36f, 30f);
                return;
            }
            if (sh.Kitchen.Count > 0)
            {
                _guideText = string.Format(T("ui.guide_kitchen"), MenuName(sh.Kitchen[0].Menu));
                _guideTarget = _room.GuiAboveStation(sh.KitchenCell, 52f, 24f);
                return;
            }
            foreach (var seat in sh.Seats.Values)
                if (seat.Dirty) { _guideText = T("ui.guide_dish"); _guideTarget = _room.GuiDishNear(seat.Cell) - new Vector2(0f, 20f); return; }
            _guideText = T("ui.guide_wait");
        }

        private float _pourButtonTop;

        private void DrawGuideLine(Rect r)
        {
            PaperPanel(r, new Color(1f, 0.95f, 0.75f), 1);
            if (_wrapStyle == null || _wrapStyle.fontSize != _small.fontSize) _wrapStyle = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
            GUI.Label(new Rect(r.x + 10, r.y + 2, r.width - 20, r.height - 4), "▶ " + _guideText, _wrapStyle);
        }

        /// <summary>가리킬 곳 위에 아래를 향한 화살표가 통통.</summary>
        private void DrawGuideArrow(Shift sh, int k)
        {
            if (!_guideTarget.HasValue || Event.current.type != EventType.Repaint) return;
            var tex = _sprites.Icon("guide_arrow");
            if (tex == null) return;
            float sz = tex.width * k * 1.5f, bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 10f;
            var t = _guideTarget.Value;
            GUI.DrawTexture(new Rect(Mathf.Round(t.x - sz / 2f), Mathf.Round(t.y - sz - bob), sz, sz), tex);
        }

        /// <summary>영업 방법 카드: 처음 영업 전에 한 번, 그 뒤엔 '?'로.</summary>
        private void DrawHowTo(Rect region, bool modal)
        {
            float H = Screen.height;
            // 처음 켰을 때는 꼭 필요한 세 줄만 크게 (2026-11-13 "처음 켰을 때 불친절": 글 6줄을 한꺼번에 보여 줬음). 나머지는 그 일이 처음 벌어질 때 한 줄씩(PendingTip).
            // 한 판이라도 한 뒤 '?'로 열면 전부.
            bool brief = S.ShiftsPlayed == 0;
            var p = brief ? new Rect(region.x + region.width * 0.06f, region.y + region.height * 0.2f, region.width * 0.88f, region.height * 0.44f)
                          : new Rect(region.x + region.width * 0.06f, region.y + region.height * 0.12f, region.width * 0.88f, region.height * 0.66f);
            Fill(region, ModalDim);
            PaperPanel(p);
            float lh = H * 0.034f, y = p.y + 14, pad = 16;
            GUI.Label(new Rect(p.x + pad, y, p.width - pad * 2, lh * 1.2f), T("ui.howto_title"), TitleCenter); y += lh * 1.6f;
            if (_wrapStyle == null || _wrapStyle.fontSize != _small.fontSize) _wrapStyle = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
            var rows = brief
                ? new (string icon, string key)[] { ("menu_coffee", "ui.howto1_order"), ("station_coffee", "ui.howto1_make"), ("react_heart", "ui.howto1_give") }
                : new (string icon, string key)[]
                {
                    ("menu_coffee", "ui.howto_order"), ("station_coffee", "ui.howto_coffee"), ("menu_cookie", "ui.howto_cookie"),
                    ("react_heart", "ui.howto_give"), ("dish_dirty", "ui.howto_dish"), ("ing_strawberry", "ui.howto_garden"),
                };
            var rowStyle = brief ? _label : _wrapStyle;
            if (brief)
            {
                if (_wrapLabel == null || _wrapLabel.fontSize != _label.fontSize) _wrapLabel = new GUIStyle(_label) { wordWrap = true, clipping = TextClipping.Clip };
                rowStyle = _wrapLabel;
            }
            float rowH = (p.yMax - y - lh * (brief ? 3.4f : 2.2f)) / rows.Length;
            foreach (var (icon, key) in rows)
            {
                var ic = _sprites.Icon(icon);
                float isz = Mathf.Min(rowH - 6, lh * (brief ? 2f : 1.4f));
                if (ic != null) GUI.DrawTexture(new Rect(p.x + pad, y + (rowH - isz) / 2f, isz, isz), ic);
                GUI.Label(new Rect(p.x + pad + isz + 14, y, p.width - pad * 2 - isz - 14, rowH), T(key), rowStyle);
                y += rowH;
            }
            if (brief) GUI.Label(new Rect(p.x + pad, p.yMax - lh * 3.1f, p.width - pad * 2, lh), T("ui.howto1_more"), _smallCenter);
            if (Button(new Rect(p.center.x - p.width * 0.2f, p.yMax - lh * 1.8f, p.width * 0.4f, lh * 1.4f), T("ui.howto_ok"), Orange, !modal))
            { _howToOpen = false; _howToSeen = true; }
            if (!modal && Event.current.type == EventType.MouseDown && p.Contains(Event.current.mousePosition)) Event.current.Use();
        }

        /// <summary>
        /// 영업 사이에 사장님을 누르면 받은 모자를 차례로 바꿔 씀 (2026-11-20: 영업 모드엔 모자를 바꿀 곳이 없었음 — 마을 모드에만 있었음).
        /// 모자가 없으면 아무 일도 안 함(누르기는 방 이동 그대로).
        /// </summary>
        private bool _ownerDown;
        private Vector2 _ownerDownPos;

        private void DrawOwnerHatTap(Rect region, bool modal)
        {
            if (S.OwnedHats.Count == 0 || _decorate || IsHome || _gardenOpen) return;   // 꾸미기·집·정원 창에선 칸 누르기가 먼저
            var e = Event.current;
            var r = _room.GuiOwnerRect();
            if (e.type == EventType.MouseDown)
            {
                _ownerDown = !modal && !_room.Pinching && region.Contains(e.mousePosition) && r.Contains(e.mousePosition);
                _ownerDownPos = e.mousePosition;
                return;
            }
            if (e.type != EventType.MouseUp || !_ownerDown) return;
            _ownerDown = false;
            if (modal || !r.Contains(e.mousePosition) || (e.mousePosition - _ownerDownPos).magnitude > DragThreshold) return;
            e.Use();
            string h = S.CycleOwnerHat();
            Sfx.I.Play("tap");
            _c.ShowToastText(string.Format(T("toast.owner_hat"), T(h == "" ? "hat.none" : "hat." + h)));
        }

        /// <summary>
        /// v6 '마을 속 카페': 영업 사이에 배경 텃밭 상자를 바로 누름 — 다 익었으면 수확, 비었으면 정원 창, 자라는 중이면 몇 판 남았는지.
        /// 다 익은 밭 위엔 재료 말풍선. 누른 걸 썼으면 true (이번 이벤트는 끝).
        /// </summary>
        private int _plotDown = -1;
        private Vector2 _plotDownPos;

        /// <summary>누르기 = 밭 안에서 눌렀다가 거의 안 움직이고 뗌 (끌기는 화면 이동 그대로). 버튼이 먼저 쓴 이벤트는 무시.</summary>
        private bool DrawV6PlotTaps(Rect region, bool modal)
        {
            if (!_room.HasV6Garden) return false;
            int k = BubbleScale();
            var e = Event.current;
            if (e.type == EventType.MouseDown)
            {
                _plotDown = -1;
                if (!modal && !_room.Pinching && region.Contains(e.mousePosition))
                    for (int i = 0; i < S.ShiftPlots.Count; i++)
                        if (_room.GuiPlotRect(i).Contains(e.mousePosition)) { _plotDown = i; _plotDownPos = e.mousePosition; break; }
                // 쓰지 않음 — 끌어서 화면을 옮길 수도 있으니 방 누르기 처리로 그대로 넘김
            }
            for (int i = 0; i < S.ShiftPlots.Count; i++)
            {
                var r = _room.GuiPlotRect(i);
                if (r.width <= 0f) continue;
                var plot = S.ShiftPlots[i];
                var c = plot.Crop != null ? S.ShiftCropDef(plot.Crop) : null;
                if (c != null && S.CanHarvest(i) && e.type == EventType.Repaint) DrawIconBubble(new Vector2(r.center.x, r.y), "ing_" + c.ingredient, k, "!");
                if (modal || e.type != EventType.MouseUp || _plotDown != i || !r.Contains(e.mousePosition) || _room.Pinching
                    || (e.mousePosition - _plotDownPos).magnitude > DragThreshold) continue;
                _plotDown = -1;
                e.Use();
                if (c != null && S.IsPlotRipe(i)) TryHarvest(i, c);
                else if (c != null) _c.ShowToastText(string.Format(T("ui.sg_growing"), T(c.nameKey), plot.Grown, c.shifts) + " · " + T("ui.sg_grow_hint"));
                else { _gardenOpen = true; ClearSelection(); }
                return true;
            }
            return false;
        }

        /// <summary>거두기: 창고에 들어가는 만큼. 자리가 하나도 없으면 거두지 않고 알림 (익은 채로 기다림).</summary>
        private void TryHarvest(int i, ShiftCrop c)
        {
            if (!S.CanHarvest(i))
            {
                _c.ShowToastText(string.Format(T("ui.sg_store_full"), T("ing." + c.ingredient), S.Ingredient(c.ingredient), S.IngredientCap));
                return;
            }
            int got = S.HarvestPlot(i);
            Sfx.I.Play("coin"); Sfx.I.Play("perfect", 0.5f);
            int left = S.PlotLeft(i);   // 창고가 차서 일부만 거두면 나머지는 밭에
            _c.ShowToastText(left > 0 ? string.Format(T("ui.sg_harvest_part"), T("ing." + c.ingredient), got, left) : $"{T("ing." + c.ingredient)} +{got}");
        }

        /// <summary>
        /// 정원 창 (영업 사이): 밭마다 [작물 그림 · 이름 · 자란 판 수] + 빈 밭이면 심을 작물 버튼, 다 익으면 [수확].
        /// 아래: 재료 창고(최대 n) · 오늘의 특별 메뉴 고르기.
        /// </summary>
        private void DrawGardenPanel(Rect region, bool modal)
        {
            float H = Screen.height;
            var p = new Rect(region.x + region.width * 0.05f, region.y + region.height * 0.1f, region.width * 0.9f, region.height * 0.72f);
            PaperPanel(p);
            float lh = H * 0.034f, y = p.y + 12, pad = 14;
            GUI.Label(new Rect(p.x + pad, y, p.width * 0.7f, lh), T("ui.sg_title"), _bold);
            if (SmallButton(new Rect(p.xMax - pad - p.width * 0.2f, y - 2, p.width * 0.2f, lh * 1.1f), T("ui.close"), new Color(0.6f, 0.5f, 0.42f), !modal)) { _gardenOpen = false; return; }
            y += lh * 1.4f;
            var crops = S.Config.shift.crops;
            float rowH = lh * 2.3f, inner = p.width - pad * 2;
            for (int i = 0; i < S.ShiftPlots.Count; i++)
            {
                var plot = S.ShiftPlots[i];
                var c = plot.Crop != null ? S.ShiftCropDef(plot.Crop) : null;
                bool ripe = c != null && S.IsPlotRipe(i);
                var row = new Rect(p.x + pad, y, inner, rowH - 6);
                PaperPanel(row, ripe ? new Color(1f, 0.93f, 0.7f) : (Color?)null, 1);
                // 왼쪽 그림 칸 (상자 안에만 — 2026-11-09 크게 넘쳐 회색 덩어리로 보였음)
                var pic = new Rect(row.x + 6, row.y + 6, row.height - 12, row.height - 12);
                Fill(pic, new Color(0.45f, 0.32f, 0.22f, 0.35f));
                if (c != null)
                {
                    int stage = Mathf.Clamp(plot.Grown * 3 / Mathf.Max(1, c.shifts), 0, 2);
                    DrawSprite(_sprites.Furniture(ripe ? c.id : c.id + "_s" + stage), pic, 1f);
                }
                float tx = pic.xMax + 10, tw = row.xMax - tx - 6;
                if (c == null)
                {
                    // 빈 밭: 이름 한 줄 + 작물 버튼 세 개 (아래 줄)
                    GUI.Label(new Rect(tx, row.y + 4, tw, row.height * 0.4f), $"{i + 1}. {T("ui.sg_empty")}", _small);
                    float bw = (tw - 6 * (crops.Count - 1)) / Mathf.Max(1, crops.Count), bx = tx;
                    var br = new Rect(0, row.y + row.height * 0.45f, bw, row.height * 0.5f);
                    foreach (var cr in crops)
                    {
                        br.x = bx;
                        if (SmallButton(br, string.Format(T("ui.sg_plant"), T(cr.nameKey), cr.seedCost), new Color(0.62f, 0.78f, 0.5f), !modal && S.CanPlant(i, cr.id)))
                        { S.Plant(i, cr.id); Sfx.I.Play("tap"); }
                        bx += bw + 6;
                    }
                }
                else if (ripe)
                {
                    GUI.Label(new Rect(tx, row.y, tw * 0.62f, row.height), string.Format(T("ui.sg_ripe"), T(c.nameKey)), _bold);
                    if (SmallButton(new Rect(row.xMax - tw * 0.34f - 6, row.y + row.height * 0.2f, tw * 0.34f, row.height * 0.6f), T("ui.sg_harvest"), Orange, !modal))
                        TryHarvest(i, c);
                }
                else
                {
                    GUI.Label(new Rect(tx, row.y + 4, tw, row.height * 0.5f), string.Format(T("ui.sg_growing"), T(c.nameKey), plot.Grown, c.shifts), _bold);
                    GUI.Label(new Rect(tx, row.y + row.height * 0.5f, tw, row.height * 0.45f), T("ui.sg_grow_hint"), _small);
                }
                y += rowH;
            }
            // 재료 창고
            y += 4;
            GUI.Label(new Rect(p.x + pad, y, inner, lh), string.Format(T("ui.sg_storage"), S.IngredientCap), _small); y += lh;
            float ix = p.x + pad, cw = inner / Mathf.Max(1, crops.Count);
            foreach (var cr in crops)
            {
                var ic = _sprites.Icon("ing_" + cr.ingredient);
                if (ic != null) GUI.DrawTexture(new Rect(ix, y, lh, lh), ic);
                GUI.Label(new Rect(ix + lh + 4, y, cw - lh - 4, lh), $"{S.Ingredient(cr.ingredient)}/{S.IngredientCap}", _bold);
                ix += cw;
            }
            y += lh * 1.5f;
            // 오늘의 특별 메뉴: 2개씩 두 줄
            GUI.Label(new Rect(p.x + pad, y, inner, lh), T("ui.special_title"), _bold); y += lh * 1.2f;
            var specials = S.Config.shift.menus.FindAll(m => m.IsSpecial);
            var opts = new List<string>(); foreach (var m in specials) opts.Add(m.id); opts.Add(null);
            float sw = (inner - 6) / 2f;
            for (int j = 0; j < opts.Count; j++)
            {
                var id = opts[j];
                var r = new Rect(p.x + pad + (j % 2) * (sw + 6), y + (j / 2) * (lh * 1.4f), sw, lh * 1.25f);
                bool sel = S.TodaySpecial == id;
                string label; bool can;
                if (id == null) { label = T("ui.special_none"); can = true; }
                else
                {
                    var m = specials.Find(x => x.id == id);
                    int n = S.Ingredient(m.ingredient);
                    label = $"{T(S.Db.Menus.Find(x => x.id == id)?.nameKey ?? id)} ×{n}"; can = n > 0;
                }
                if (SmallButton(r, label, sel ? Orange : new Color(0.85f, 0.8f, 0.72f), !modal && can)) S.SetTodaySpecial(id);
            }
            if (!modal && Event.current.type == EventType.MouseDown && p.Contains(Event.current.mousePosition)) Event.current.Use();   // 창 뒤 방은 안 눌림
        }

        /// <summary>특별 메뉴 주문: 말풍선 위에 금색 '특별' 띠.</summary>
        private void DrawSpecialTag(Rect bubble, int k)
        {
            string t = T("ui.special_tag");
            var sz = _small.CalcSize(new GUIContent(t));
            var r = new Rect(Mathf.Round(bubble.center.x - sz.x / 2f - 4), Mathf.Round(bubble.y - sz.y - 2), sz.x + 8, sz.y);
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Ink);
            Fill(r, ShiftGold);
            GUI.Label(r, t, _smallCenter);
        }
    }
}

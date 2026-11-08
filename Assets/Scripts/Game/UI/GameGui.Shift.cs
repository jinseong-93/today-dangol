using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v5 영업 화면 (docs/game-design-v5.md, 2026-11-08 재미 확인판).
    /// 영업 중: 카페 안 말풍선(문 앞 손님의 좋아하는 것 · '!' · 주문 · 식사) · 기구 진행 · 그릇 · 할 일 번호(누르면 취소) · 남은 시간·연속.
    /// 누르기: 문 앞 손님 → 자리(앉히기, 바로) / 손님·기구·테이블·그릇 → 할 일 줄. 영업 전·뒤(준비·결과)는 꾸미기·가게가 그대로 돎.
    /// </summary>
    public partial class GameGui
    {
        private ShiftGuest _seatPick;     // 앉힐 손님 (문 앞에서 고름)

        private bool ShiftOpen => S.ShiftMode && (S.Shift.Phase == ShiftPhase.Open || S.Shift.Phase == ShiftPhase.Closing);

        private GUIStyle _titleCenter;
        private GUIStyle TitleCenter => _titleCenter != null && _titleCenter.fontSize == _title.fontSize ? _titleCenter : (_titleCenter = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter });

        private static readonly Color ShiftGold = new Color(1f, 0.85f, 0.35f);

        private void DrawShiftOverlay(Rect region, bool modal, int k)
        {
            var sh = S.Shift;
            if (_decorate) { _decorate = false; ClearSelection(); }
            if (_seatPick != null && _seatPick.State != ShiftGuestState.AtDoor) _seatPick = null;

            // ---- 기구: 도는 중이면 진행 막대, 다 됐으면 말풍선 + 반짝
            foreach (var st in sh.Stations)
            {
                for (int i = 0; i < st.Slots.Count; i++)
                {
                    var sl = st.Slots[i];
                    if (sl.Product == null) continue;
                    var tip = _room.GuiAboveCell(st.Cell, 44f + i * 22f);
                    if (sl.Done)
                    {
                        var br = DrawIconBubble(tip, "menu_" + sl.Product, k, "");
                        DrawReadyMark(br, k);
                    }
                    else
                    {
                        float w = 18f * k, h = 3f * k;
                        var bar = new Rect(Mathf.Round(tip.x - w / 2f), Mathf.Round(tip.y - h - 2 * k), w, h);
                        Fill(new Rect(bar.x - k, bar.y - k, bar.width + 2 * k, bar.height + 2 * k), new Color(0.3f, 0.2f, 0.14f));
                        Fill(new Rect(bar.x, bar.y, bar.width * (1f - sl.Remaining / Mathf.Max(0.01f, sl.Total)), bar.height), new Color(0.98f, 0.78f, 0.35f));
                        var ic = _sprites.Icon("menu_" + sl.Product);
                        if (ic != null) GUI.DrawTexture(new Rect(bar.x - ic.width * k - 2, bar.center.y - ic.height * k / 2f, ic.width * k, ic.height * k), ic);
                    }
                }
            }

            // ---- 손님
            var doorHits = new List<(Rect r, ShiftGuest g)>();
            var seatHits = new List<(Rect r, Cell seat)>();
            foreach (var g in sh.Guests)
            {
                if (g.State == ShiftGuestState.Gone) continue;
                var head = _room.GuiAboveShiftGuest(g);
                if (g.State == ShiftGuestState.AtDoor)
                {
                    if (!_room.ShiftGuestArrived(g)) continue;
                    bool picked = _seatPick == g;
                    // 좋아하는 것 이름표 + 문 앞에서 기다린 시간(알아서 앉기까지)
                    string fav = string.IsNullOrEmpty(g.Guest.favorite) ? "" : T("tag." + g.Guest.favorite);
                    var sz = _small.CalcSize(new GUIContent(fav));
                    var tag = new Rect(Mathf.Round(head.x - sz.x / 2f - 6), Mathf.Round(head.y - sz.y - 6), sz.x + 12, sz.y + 4);
                    PaperPanel(tag, picked ? ShiftGold : (Color?)null, 1);
                    GUI.Label(tag, fav, _smallCenter);
                    float u = Mathf.Clamp01(g.Timer / Mathf.Max(0.1f, S.Config.shift.autoSeatSeconds));
                    Fill(new Rect(tag.x + 3, tag.yMax - 3, (tag.width - 6) * (1f - u), 2), new Color(0.93f, 0.55f, 0.42f));
                    var body = _room.GuiShiftGuestBody(g);
                    if (picked) DrawShiftPickRing(body);
                    doorHits.Add((Rect.MinMaxRect(Mathf.Min(body.xMin, tag.xMin), tag.yMin, Mathf.Max(body.xMax, tag.xMax), body.yMax), g));
                    continue;
                }
                if (g.State == ShiftGuestState.Walking) continue;
                string icon = g.State == ShiftGuestState.Browsing ? "think"
                    : g.State == ShiftGuestState.WantsOrder ? null
                    : g.State == ShiftGuestState.Ordered ? "menu_" + g.Menu
                    : "react_smile";
                var oldC = GUI.color;
                if (sh.Impatience(g) >= 0.7f && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0) GUI.color = new Color(1f, 0.78f, 0.72f, 1f);
                var bub = DrawIconBubble(head, icon, k, "!");
                GUI.color = oldC;
                if (g.State == ShiftGuestState.Ordered && sh.Hands.Contains(g.Menu)) DrawReadyMark(bub, k);   // 손에 든 걸 줄 수 있음
                if (g.Favorite) DrawHeartMark(bub, k);
                if (g.State == ShiftGuestState.WantsOrder || g.State == ShiftGuestState.Ordered) DrawPatience(bub, sh.Impatience(g), k);
                seatHits.Add((bub, g.Seat));
                seatHits.Add((_room.GuiShiftGuestBody(g), g.Seat));
            }

            // ---- 먹고 간 자리: 그릇 + 코인 (누르면 치우며 받음)
            int dk = Mathf.Max(1, k);
            foreach (var seat in sh.Seats.Values)
            {
                if (!seat.Dirty) continue;
                var dp = _room.GuiDishNear(seat.Cell);
                var dish = _sprites.Icon("dish_dirty");
                Rect ir = dish != null ? new Rect(Mathf.Round(dp.x - dish.width * dk / 2f), Mathf.Round(dp.y - dish.height * dk), dish.width * dk, dish.height * dk) : new Rect(dp.x - 8 * dk, dp.y - 16 * dk, 16 * dk, 16 * dk);
                if (dish != null) GUI.DrawTexture(ir, dish);
                if (seat.Coins > 0)
                {
                    var coin = _sprites.Icon("hud_coin");
                    if (coin != null) GUI.DrawTexture(new Rect(ir.xMax - coin.width * dk * 0.4f, ir.y - coin.height * dk * 0.5f, coin.width * dk, coin.height * dk), coin);
                }
                seatHits.Add((new Rect(ir.x - ir.width * 0.4f, ir.y - ir.height * 0.6f, ir.width * 1.8f, ir.height * 2f), seat.Cell));
            }

            // ---- 할 일 번호 (누르면 취소)
            var taskHits = new List<(Rect r, int i)>();
            if (sh.Current != null) DrawTaskBadge(sh.Current, "▶", true, k);
            for (int i = 0; i < sh.Tasks.Count; i++) taskHits.Add((DrawTaskBadge(sh.Tasks[i], (i + 1).ToString(), false, k), i));

            DrawPayments(region, k);
            DrawFloaters();
            DrawShiftStrip(region);

            // ---- 누르기
            if (!RoomPointer(region, modal, out var m)) return;
            foreach (var h in taskHits) if (h.r.Contains(m)) { sh.CancelTask(h.i); return; }
            foreach (var h in doorHits) if (h.r.Contains(m)) { _seatPick = _seatPick == h.g ? null : h.g; return; }
            if (_seatPick != null && TryRoomCell(m, out var pickCell))
            {
                if (sh.SeatGuest(_seatPick, pickCell)) { _seatPick = null; return; }
                foreach (var h in seatHits) if (h.r.Contains(m) && sh.SeatGuest(_seatPick, h.seat)) { _seatPick = null; return; }
            }
            foreach (var h in seatHits) if (h.r.Contains(m)) { if (!sh.TapCell(h.seat)) _c.ShowToast("ui.shift_queue_full"); return; }
            if (TryRoomCell(m, out var cell))
            {
                if (sh.TapCell(cell)) return;
                if (sh.Tasks.Count >= S.Config.shift.maxTasks) _c.ShowToast("ui.shift_queue_full");
            }
        }

        /// <summary>할 일 표시: 목표 칸 위 작은 동그라미 번호. 지금 하는 일은 ▶.</summary>
        private Rect DrawTaskBadge(OwnerTask t, string label, bool current, int k)
        {
            var c = _room.GuiAboveCell(t.Target, t.Kind == OwnerTaskKind.Station ? 30f : 8f);
            float s = 9f * k;
            var r = new Rect(Mathf.Round(c.x + s * 0.6f), Mathf.Round(c.y - s), s, s);
            Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(0.3f, 0.2f, 0.14f));
            Fill(r, current ? new Color(0.98f, 0.78f, 0.35f) : new Color(1f, 0.97f, 0.9f));
            GUI.Label(r, label, _smallCenter);
            return new Rect(r.x - s * 0.3f, r.y - s * 0.3f, r.width + s * 0.6f, r.height + s * 0.6f);   // 누르기 쉽게 조금 넓게
        }

        /// <summary>기다림: 말풍선 아래 얇은 막대가 줄어듦.</summary>
        private void DrawPatience(Rect bubble, float used, int k)
        {
            var r = new Rect(bubble.x + 2 * k, bubble.yMax + k, bubble.width - 4 * k, 2 * k);
            Fill(r, new Color(0.3f, 0.2f, 0.14f, 0.6f));
            var col = used < 0.5f ? new Color(0.55f, 0.8f, 0.45f) : used < 0.8f ? new Color(0.98f, 0.78f, 0.35f) : new Color(0.93f, 0.45f, 0.38f);
            Fill(new Rect(r.x, r.y, r.width * (1f - used), r.height), col);
        }

        private void DrawShiftPickRing(Rect body)
        {
            var c = ShiftGold; c.a = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            Fill(new Rect(body.x, body.yMax - 4, body.width, 4), c);
        }

        /// <summary>방 위 띠: 남은 시간 · 연속 · (첫 영업이면) 조작 안내.</summary>
        private void DrawShiftStrip(Rect region)
        {
            var sh = S.Shift;
            float h = Screen.height * 0.034f;
            var r = new Rect(region.x + 8, region.y + 8, region.width * 0.62f, h);
            PaperPanel(r);
            int t = Mathf.CeilToInt(sh.TimeLeft);
            string line = sh.Phase == ShiftPhase.Closing ? T("ui.shift_closing") : string.Format(T("ui.shift_time"), $"{t / 60}:{t % 60:00}");
            if (sh.Combo >= 2) line += "  ·  " + string.Format(T("ui.shift_combo"), sh.Combo);
            GUI.Label(new Rect(r.x + 10, r.y, r.width - 20, r.height), line, _bold);
            if (sh.ShiftCount <= 2 && sh.Stats.Served < 3)
            {
                var hint = _seatPick != null ? string.Format(T("ui.shift_pick_seat"), T(_seatPick.Guest.nameKey)) : T("ui.shift_hint");
                var hr = new Rect(r.x, r.yMax + 4, region.width - 16, h * 1.6f);
                PaperPanel(hr, null, 1);
                if (_wrapStyle == null || _wrapStyle.fontSize != _small.fontSize) _wrapStyle = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
                GUI.Label(new Rect(hr.x + 8, hr.y + 2, hr.width - 16, hr.height - 4), hint, _wrapStyle);
            }
            else if (_seatPick != null)
            {
                var hr = new Rect(r.x, r.yMax + 4, region.width * 0.62f, h);
                PaperPanel(hr, ShiftGold, 1);
                GUI.Label(new Rect(hr.x + 8, hr.y, hr.width - 16, hr.height), string.Format(T("ui.shift_pick_seat"), T(_seatPick.Guest.nameKey)), _small);
            }
        }

        /// <summary>영업 전(시작 버튼)·뒤(결과). 꾸미기·가게·집은 이때 평소대로.</summary>
        private void DrawShiftIdle(Rect region, bool modal)
        {
            var sh = S.Shift;
            float W = Screen.width, H = Screen.height;
            if (sh.Phase == ShiftPhase.Result)
            {
                var st = sh.Stats;
                var p = new Rect(region.x + region.width * 0.1f, region.y + region.height * 0.22f, region.width * 0.8f, region.height * 0.42f);
                PaperPanel(p);
                float y = p.y + 14, lh = H * 0.04f;
                GUI.Label(new Rect(p.x, y, p.width, lh), string.Format(T("ui.shift_result_title"), sh.ShiftCount), TitleCenter); y += lh * 1.2f;
                string stars = "";
                for (int i = 0; i < Mathf.Max(3, S.Config.shift.starHearts.Count); i++) stars += i < st.Stars ? "★" : "☆";
                GUI.Label(new Rect(p.x, y, p.width, lh * 1.3f), stars, TitleCenter); y += lh * 1.4f;
                GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh), string.Format(T("ui.shift_result_line"), st.Served, st.Coins.ToString("N0"), st.Hearts), _labelCenter); y += lh;
                GUI.Label(new Rect(p.x + 16, y, p.width - 32, lh), string.Format(T("ui.shift_result_more"), st.BestCombo, st.Favorites, st.LeftUnserved), _smallCenter); y += lh * 1.3f;
                if (Button(new Rect(p.x + p.width * 0.2f, p.yMax - lh * 1.5f, p.width * 0.6f, lh * 1.1f), T("ui.shift_next"), Orange, !modal)) { sh.Dismiss(); ClearSelection(); }
                if (!modal && Event.current.type == EventType.MouseDown && p.Contains(Event.current.mousePosition)) Event.current.Use();   // 결과 창 뒤 방은 안 눌림
                return;
            }
            if (_decorate || IsHome) return;
            var b = new Rect(region.center.x - W * 0.22f, region.yMax - H * 0.085f, W * 0.44f, H * 0.06f);
            if (Button(b, string.Format(T("ui.shift_start"), sh.ShiftCount + 1), Orange, !modal))
            {
                ClearSelection(); _seatPick = null;
                sh.Start();
            }
        }
    }
}

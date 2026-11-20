using System;
using System.IO;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 하우징 (기획 v3-M5, docs/game-design-v3.md 11장): 꾸미기 모드(격자·뒤집기·되돌리기·사진), 카페 ↔ 사장님 집,
    /// 집에 놀러 온 단짝 사진, 벽지·바닥(인테리어)과 테마 세트 창. 장사는 꾸미는 동안·집을 보는 동안에도 계속 돌아간다.
    /// </summary>
    public partial class GameGui
    {
        private bool _decorate;          // 꾸미기 모드
        private bool _photoMode;         // UI를 숨기고 방만 (사진)
        private int _photoFrames;        // 숨긴 뒤 몇 프레임 지나 찍음
        private string _photoPath;

        private bool IsHome => S.EditSpace == CafeSpace.Home;

        /// <summary>방 오른쪽 둥근 버튼 줄(UI v4, 2026-11-06): 가게 · 손님 · 꾸미기(켜면 '완료'·금색) · 집/카페 · 설정. 꾸미기 중이면 위쪽에 도구 줄.
        /// 방 칸 누르기보다 먼저 그려야 버튼이 눌림.</summary>
        private void DrawRoomButtons(Rect region, bool modal)
        {
            float bh = Screen.height * 0.036f, pad = 6f;
            float top = region.y + pad + (S.IsRush || S.IsRushSoon ? bh + 12 : 0);   // 러시 띠 아래로
            // 지도를 줄여 볼수록 작고 반투명하게 (2026-11-06, 사용자 "버튼 작게 반투명하게" — 줄이면 오른쪽 시설을 가렸음). 이름은 많이 줄이면 숨김
            float u = _room != null ? Mathf.Clamp01((1f - _room.Zoom) / 0.4f) : 0f;
            float size = Screen.width * 0.105f * Mathf.Lerp(1f, 0.7f, u), step = size * Mathf.Lerp(1.5f, 1.15f, u);
            bool names = u < 0.5f;
            var oldColor = GUI.color;
            GUI.color = new Color(oldColor.r, oldColor.g, oldColor.b, oldColor.a * Mathf.Lerp(1f, 0.55f, u));
            float cx = region.xMax - size - pad;
            float cy = top + (_decorate ? bh + 10 : 0);
            // v4 카페 안(2026-11-07 전체 확인): 세로 줄이 오른쪽 벽판(시계·컵 선반)을 가림 → 위쪽 들보(전구 줄) 따라 가로로, 오른쪽에서 왼쪽으로
            bool row = S.TownEnabled && !TownMode && !IsHome;
            if (row) step = size * 1.22f;
            Rect Slot() { var r = new Rect(cx, cy, size, size); if (row) cx -= step; else cy += step; return r; }
            string L(string key) => names ? T(key) : null;
            var shopR = Slot(); Mark("shop", shopR);
            if (RoundButton(shopR, "btn_shop", L("ui.shop"), WoodLight, !modal)) { _panel = Panel.Shop; _scroll = Vector2.zero; }
            var bookR = Slot();
            if (RoundButton(bookR, "btn_book", L("ui.notebook"), WoodLight, !modal)) { _panel = Panel.Notebook; _scroll = Vector2.zero; }
            if (S.UnreadStories > 0) Fill(new Rect(bookR.xMax - bookR.width * 0.26f, bookR.y + bookR.height * 0.04f, bookR.width * 0.2f, bookR.width * 0.2f), new Color(0.89f, 0.30f, 0.27f));   // 안 읽은 이야기·편지
            var brushR = Slot(); Mark("decorate", brushR);
            if (RoundButton(brushR, "btn_brush", _decorate ? L("ui.decorate_done") : L("ui.decorate"), _decorate ? Orange : WoodLight, !modal))
            { _decorate = !_decorate; ClearSelection(); }
            // 집은 v6 영업 모드에서 숨긴 기능 (2026-11-20: 버튼만 남아 있었음). 이미 집에 있으면 카페로 돌아가는 버튼은 둠
            if ((!S.ShiftMode || IsHome) && RoundButton(Slot(), IsHome ? "menu_coffee" : "btn_home", IsHome ? L("ui.go_cafe") : L("ui.go_home"), IsHome ? Orange : WoodLight, !modal))
            {
                if (!S.SetEditSpace(IsHome ? CafeSpace.Cafe : CafeSpace.Home)) _c.ShowToast("ui.home_locked");
                ClearSelection();
                _balloonVisit = null;
            }
            var small = Slot(); small = new Rect(small.x + size * 0.2f, small.y, size * 0.6f, size * 0.6f);
            if (RoundButton(small, "btn_gear", null, new Color(0.85f, 0.83f, 0.8f), !modal)) { _panel = Panel.Debug; _scroll = Vector2.zero; }
            GUI.color = oldColor;
            // 도구 줄 오른쪽 끝 기준 — 가로 줄(v4 카페)이면 둥근 버튼은 도구 줄 아래 줄이라 화면 폭을 다 씀
            // (2026-11-07 둘러보기: 가장 왼쪽 둥근 버튼까지만 써서 도구 줄 네 칸이 왼쪽 위에 겹쳐 찌그러졌음)
            var sp = new Rect(row ? region.xMax - pad + 4 : cx, top, size, bh);

            if (!_decorate) return;
            // 꾸미기 도구 줄: 되돌리기 · 사진 · 벽지·바닥 · 완료 (뒤집기는 2026-11-06에 고른 가구 옆 [돌리기]로 옮김 — 맨 위까지 손을 옮겨야 했음)
            float x = region.x + pad, w = (sp.x - pad - x - 3 * 4) / 4f;
            Rect Next() { var r = new Rect(x, top, w, bh); x += w + 4; return r; }
            if (Button(Next(), T("ui.undo"), Brown, !modal && S.UndoCount > 0))
            {
                ClearSelection();
                if (!S.Undo()) _c.ShowToast("ui.undo_blocked");
            }
            if (Button(Next(), T("ui.photo"), Brown, !modal)) { _photoMode = true; _photoFrames = 0; _photoPath = null; ClearSelection(); }
            // v6 마을 속 카페는 벽·바닥이 배경 그림이라 벽지를 바꿔도 안 보임 → 카페에서는 버튼을 끔 (집에서는 그대로)
            if (Button(Next(), T("ui.interior"), Brown, !modal && !(S.CafeV6 && !IsHome))) { _panel = Panel.Interior; _scroll = Vector2.zero; }
            if (Button(Next(), T("ui.decorate_done"), Orange, !modal)) { _decorate = false; ClearSelection(); }
        }

        /// <summary>고른 바닥 가구에 [돌리기]·[회수]를 띄울지 (벽 장식·테이블 소품은 아래 카드 버튼으로).</summary>
        private bool HasItemActions => Editing && _selectedCell.HasValue && !_dragMoving
            && S.ItemAt(_selectedCell.Value) is FurnitureDef d && d.IsFloor && !S.EditLayout.IsWallSlot(_selectedCell.Value);

        /// <summary>
        /// 고른 가구 바로 옆 작은 버튼 두 개 (2026-11-06, 사용자 "하우징 불편하다 회전 같은 것도 없고"):
        /// [돌리기] 4방향 그림이 있으면 앞→오른쪽→뒤→왼쪽, 아니면 좌우 / [회수] 보관함으로. 방 누르기보다 먼저 그려야 눌림.
        /// </summary>
        private void DrawItemActions(Rect region, bool modal)
        {
            if (!HasItemActions) return;
            var cell = _selectedCell.Value;
            var r = _room.CellToGuiRect(cell);
            if (r.width <= 0f) return;
            float W = Screen.width, H = Screen.height;
            float bw = Mathf.Round(W * 0.19f), bh = Mathf.Round(H * 0.034f), gap = 6f;
            float right = region.xMax - W * 0.14f;   // 오른쪽 둥근 버튼 줄은 피함
            float x = r.xMax + gap;
            if (x + bw > right) x = r.x - bw - gap;
            x = Mathf.Clamp(x, region.x + gap, right - bw);
            float y = Mathf.Clamp(r.y - bh * 1.2f, region.y + gap, region.yMax - bh * 2 - gap * 2);
            int mode = _room.TurnMode(cell);
            bool locked = S.IsLocked(cell);
            if (Button(new Rect(x, y, bw, bh), T("ui.turn"), mode > 0 ? Brown : Gray, !modal))
            {
                if (mode == 2) S.Turn(cell);
                else if (mode == 1) S.Flip(cell);
                // 테이블 세트는 세로 그림이 없어 못 돌림 (2026-11-16 사용자 "회전이 안되는데?" — 예전엔 '테이블 쪽을 보는 의자예요'가 떠 엉뚱했음)
                else if (S.ItemAt(cell)?.IsTableSet == true || S.EditLayout.IsSetChair(cell)) _c.ShowToast("ui.turn_table");
                else _c.ShowToast(S.ItemAt(cell)?.IsSeat == true ? "ui.turn_fixed" : "ui.turn_none");
            }
            if (Button(new Rect(x, y + bh + gap, bw, bh), T("ui.recall"), Wood, !modal && !locked))
            {
                S.Recall(cell);
                _selectedCell = null;
            }
        }

        /// <summary>꾸미기 모드: 빈 칸 모두를 옅게 (배치 격자).</summary>
        private void AddDecorateGrid()
        {
            if (!_decorate) return;
            // 테이블 세트를 들면 격자 대신 '통째로 들어가는 칸'만 (UpdateHighlights) — 모든 빈 칸이 똑같이 빛나 의자가 안 들어가는 칸도 되는 줄 알았음
            if (_selectedInventory >= 0 && _selectedInventory < S.Inventory.Count && S.Db.GetFurniture(S.Inventory[_selectedInventory])?.IsTableSet == true) return;
            var L = S.EditLayout;
            for (int x = 0; x < L.Width; x++)
                for (int y = 0; y < L.Height; y++)
                {
                    var c = new Cell(x, y);
                    if (L.IsEmpty(c) && !_room.HighlightCells.Contains(c)) _room.HighlightCells.Add(c);
                }
        }

        /// <summary>집 화면 위 표시: 놀러 온 단짝 말풍선(카메라·하트) → 누르면 사진 + 한마디.</summary>
        private void DrawHomeOverlay(Rect region, bool modal, int k)
        {
            Rect visitorHit = default;
            bool hasVisitor = _room.TryGetVisitorHeadGui(out var head);
            if (hasVisitor)
            {
                var v = S.Visitor;
                visitorHit = DrawIconBubble(head, v.Photographed ? "react_heart" : "react_smile", k, "♥");
                if (!v.Photographed) DrawHeartMark(visitorHit, k);
                string line = v.Photographed ? GuestTalk(v.Guest.id) : string.Format(T("ui.visitor"), T(v.Guest.nameKey));
                if (!string.IsNullOrEmpty(line)) DrawTextBalloon(new Vector2(head.x, visitorHit.y - 6), line, region);
            }
            DrawFloaters();
            DrawRushBanner(region);
            DrawRoomButtons(region, modal);
            DrawItemActions(region, modal);

            if (!RoomPointer(region, modal, out var m)) return;
            if (hasVisitor && visitorHit.Contains(m))
            {
                var g = S.Visitor.Guest;
                bool fresh = S.TakePhoto();
                if (S.Visitor.Photographed) _c.ShowToastText(string.Format(T(fresh ? "toast.photo_new" : "toast.photo_again"), T(g.nameKey)));
                return;
            }
            if (TryRoomCell(m, out var cell)) OnRoomCellClicked(cell);
        }

        /// <summary>글자 풍선 (꼬리가 tip 아래). 손님 풍선과 같은 모양.</summary>
        private void DrawTextBalloon(Vector2 tip, string line, Rect region)
        {
            var content = new GUIContent(line);
            float w = Mathf.Min(region.width * 0.8f, _smallCenter.CalcSize(content).x + 24);
            float h = _smallCenter.CalcHeight(content, w - 24) + 16;
            var r = new Rect(tip.x - w / 2f, tip.y - h - 8, w, h);
            r.x = Mathf.Clamp(r.x, region.x, region.xMax - r.width);
            r.y = Mathf.Max(region.y, r.y);
            Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ink);
            Fill(r, Color.white);
            Fill(new Rect(Mathf.Clamp(tip.x, r.x + 6, r.xMax - 14) - 4, r.yMax, 8, 8), Ink);
            GUI.Label(r, line, _smallCenter);
        }

        // ================================================================== 사진 모드

        /// <summary>UI를 모두 숨기고 방을 화면 가득 → 두 프레임 뒤 저장 (persistentDataPath/photos). 누르면 돌아감.</summary>
        private void DrawPhotoMode(float W, float H)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                _room.SetRegion(new Rect(0, H * 0.04f, W, H * 0.92f));
                _photoFrames++;
                if (_photoFrames == 3 && _photoPath == null)
                {
                    try
                    {
                        string dir = Path.Combine(Application.persistentDataPath, "photos");
                        Directory.CreateDirectory(dir);
                        _photoPath = Path.Combine(dir, $"cafe_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                        ScreenCapture.CaptureScreenshot(_photoPath);
                        Debug.Log($"[오늘의 단골] 사진: {_photoPath}");
                    }
                    catch (Exception ex) { Debug.LogWarning("[오늘의 단골] 사진 저장 실패: " + ex.Message); _photoPath = ""; }
                }
            }
            // 찍은 뒤에만 작은 안내 (찍히는 순간엔 아무것도 없음)
            if (_photoFrames > 6)
                GUI.Label(new Rect(0, H - H * 0.05f, W, H * 0.04f), T("ui.photo_tip"), _smallCenter);
            if (e.type == EventType.MouseDown && _photoFrames > 6)
            {
                _photoMode = false;
                if (!string.IsNullOrEmpty(_photoPath)) _c.ShowToastText(string.Format(T("ui.photo_saved"), Path.GetFileName(_photoPath)));
                e.Use();
            }
        }

        // ================================================================== 벽지·바닥 + 세트 창

        private void DrawInterior(float W, float H)
        {
            string where = IsHome ? T("ui.go_home") : T("ui.go_cafe");
            var body = PanelFrame(W, H, $"{T("ui.interior_title")} · {where}   ({T("ui.coins")} {S.Coins:N0})");
            float rowH = H * 0.075f, headH = H * 0.04f;
            var list = S.Config.interiors;
            var view = new Rect(0, 0, body.width - 20, rowH * (list.Count + S.Config.sets.Count) + headH * 2);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            float y = 0, bw = W * 0.23f;
            Rect Btn(Rect r) => new Rect(r.xMax - bw - W * 0.02f, r.y + r.height * 0.15f, bw, r.height * 0.7f);

            GUI.Label(new Rect(4, y, view.width, headH), $"<b>{T("ui.sec_interior")}</b>", _label); y += headH;
            foreach (var it in list)
            {
                var r = new Rect(0, y, view.width, rowH - 4); y += rowH;
                bool using_ = S.CurrentInterior == it.id, owned = S.OwnsInterior(it.id);
                PaperPanel(r, using_ ? Gold : (Color?)null);
                if (!string.IsNullOrEmpty(it.theme)) DrawIconIn("theme_" + it.theme, new Rect(r.x + 8, r.y + 6, rowH * 0.8f, r.height - 12));
                float tx = rowH * 0.9f;
                GUI.Label(new Rect(tx, r.y, r.width - tx - bw - 20, r.height * 0.5f), $"<b>{T(it.nameKey)}</b>", _label);
                string sub = (it.atmosphere > 0 ? string.Format(T("ui.atmosphere_kind"), it.atmosphere) : "")
                    + (owned ? "" : "  ·  " + (it.tokenCost > 0 ? string.Format(T("ui.premium_cost"), S.PriceOf(it).ToString("N0"), it.tokenCost, T("token." + it.theme)) : S.PriceOf(it).ToString("N0")));
                GUI.Label(new Rect(tx, r.y + r.height * 0.5f, r.width - tx - bw - 20, r.height * 0.5f), sub, _small);
                if (using_) GUI.Label(Btn(r), T("ui.applied"), _smallCenter);
                else if (owned) { if (Button(Btn(r), T("ui.apply"), Orange)) S.ApplyInterior(it.id); }
                else if (Button(Btn(r), T("ui.buy"), new Color(0.92f, 0.74f, 0.32f), S.CanBuyInterior(it)) && S.BuyInterior(it.id)) S.ApplyInterior(it.id);
            }

            // 세트 (도감): 지금 보는 공간 기준 진행도 + 완성 기록
            GUI.Label(new Rect(4, y, view.width, headH), $"<b>{T("ui.sets_title")}</b>", _label); y += headH;
            foreach (var set in S.Config.sets)
            {
                var r = new Rect(0, y, view.width, rowH - 4); y += rowH;
                bool done = S.IsSetDone(set.id);
                PaperPanel(r, done ? Gold : (Color?)null);
                DrawIconIn("theme_" + set.theme, new Rect(r.x + 8, r.y + 6, rowH * 0.8f, r.height - 12));
                float tx = rowH * 0.9f;
                GUI.Label(new Rect(tx, r.y, r.width - tx - 8, r.height * 0.5f), $"<b>{T(set.nameKey)}</b>" + (done ? "  ★" : ""), _label);
                var names = new System.Collections.Generic.List<string>();
                foreach (var id in set.items) names.Add(T(S.Db.GetFurniture(id)?.nameKey ?? id));
                GUI.Label(new Rect(tx, r.y + r.height * 0.5f, r.width - tx - 8, r.height * 0.5f),
                    string.Format(T("ui.set_row"), S.SetProgress(set, S.EditLayout), set.items.Count, string.Join(", ", names)), _small);
            }
            GUI.EndScrollView();
        }
    }
}

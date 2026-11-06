using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 카운터 (기획 v3 제조): 왼쪽 카피바라 사장님, 오른쪽 위 주문표 레일, 오른쪽 아래 조리 기구.
    /// 주문표를 누르면 맞는 기구가 돌아가고, 완성품은 선반으로 올라가 기구를 비운다. 선반을 누르면 서빙(바로 결제). 여러 기구를 동시에 돌리는 판단이 재미의 중심.
    /// </summary>
    public partial class GameGui
    {

        /// <summary>정원을 볼 때 접힌 카운터 (2026-11-05): 기다리는 주문·완성 수만 + [▲ 카운터] = 카페 쪽으로 돌아감.</summary>
        private void DrawCounterFolded(Rect area, bool modal)
        {
            var inner = WoodPanel(area);
            int waiting = 0, ready = 0;
            foreach (var t in S.Tickets) { if (t.State == TicketState.Waiting) waiting++; else if (t.State == TicketState.Ready) ready++; }
            float bw = inner.width * 0.3f;
            var btn = new Rect(inner.xMax - bw, inner.y + 2, bw, inner.height - 4);
            GUI.Label(new Rect(inner.x + 8, inner.y, btn.x - inner.x - 12, inner.height),
                string.Format(T("ui.counter_folded"), waiting, ready), _bold);
            if (Button(btn, T("ui.counter_open"), WoodLight, !modal))
            {
                // 꾸미기 중이면 꾸미기를 끝내고, 집이면 카페로, 정원을 보고 있으면 카페(뒷벽) 쪽으로
                if (_decorate) { _decorate = false; ClearSelection(); }
                else if (IsHome) { S.SetEditSpace(CafeSpace.Cafe); ClearSelection(); }
                else _room.ScrollToCafe();
            }
        }

        private void DrawCounter(float W, float H, float y, bool modal, bool folded = false)
        {
            float pad = W * 0.03f;
            if (folded) { DrawCounterFolded(new Rect(pad, y, W - pad * 2, H * CounterFoldedH), modal); return; }
            var area = new Rect(pad, y, W - pad * 2, H * CounterH);
            var inner = WoodPanel(area);
            int px = PixelSkin.Scale;

            // ---- 왼쪽: 고용한 직원 얼굴 세로 줄 (사장님은 2026-11-04 탑다운부터 카페 안을 걸어다님)
            int hired = 0;
            foreach (var d in S.Config.staff) if (S.StaffLevel(d.id) > 0) hired++;
            float ownerW = hired > 0 ? inner.height * 0.34f : 0f;
            var ownerBox = new Rect(inner.x, inner.y, ownerW, inner.height);
            float sy = ownerBox.y;
            foreach (var d in S.Config.staff)
            {
                if (S.StaffLevel(d.id) <= 0) continue;
                var tex = _sprites.Icon(d.icon);
                if (tex == null) continue;
                float sk = Mathf.Max(1f, Mathf.Floor(Mathf.Min(ownerW, inner.height / 3f - px) / Mathf.Max(tex.width, tex.height)));
                bool working = S.StaffLastActionAt.TryGetValue(d.id, out var at) && S.PlaySeconds - at < 0.25;
                GUI.DrawTexture(new Rect(ownerBox.center.x - tex.width * sk / 2f, sy - (working ? sk * 2 : 0), tex.width * sk, tex.height * sk), tex);
                sy += tex.height * sk + px;
            }

            float gap = ownerW > 0 ? 3 * px : 0;
            var right = new Rect(ownerBox.xMax + gap, inner.y, inner.xMax - ownerBox.xMax - gap, inner.height);
            float railH = right.height * 0.42f;
            // 위 줄: 주문표 레일(왼쪽) + 완성품 선반(오른쪽)
            float shelfW = S.ShelfSlots > 0 ? right.width * 0.42f : 0f;
            DrawTicketRail(new Rect(right.x, right.y, right.width - shelfW - (shelfW > 0 ? 2 * px : 0), railH), modal);
            if (shelfW > 0) DrawShelf(new Rect(right.xMax - shelfW, right.y, shelfW, railH), modal);
            DrawStations(new Rect(right.x, right.y + railH + 2 * px, right.width, right.height - railH - 2 * px), modal);
        }

        /// <summary>주문표 레일: 기다리는 주문(메뉴 아이콘). 누르면 그 메뉴의 조리 기구에 넣음.</summary>
        private void DrawTicketRail(Rect r, bool modal)
        {
            int px = PixelSkin.Scale;
            float labelW = r.width * 0.16f;
            GUI.Label(new Rect(r.x, r.y, labelW, r.height), T("ui.orders"), _bold);
            var rail = new Rect(r.x + labelW, r.y, r.width - labelW, r.height);
            Mark("rail", rail);   // 처음 안내 화살표 자리
            float size = rail.height - 2 * px;
            int shown = 0, waiting = 0;
            foreach (var t in S.Tickets) if (t.State == TicketState.Waiting) waiting++;
            if (waiting == 0)
            {
                GUI.Label(rail, S.Visits.Count > 0 ? T("ui.no_order") : "", _small);
                return;
            }
            int max = Mathf.Max(1, Mathf.FloorToInt((rail.width + 2 * px) / (size + 2 * px)));
            foreach (var t in S.Tickets)
            {
                if (t.State != TicketState.Waiting) continue;
                if (shown == max - 1 && waiting > max)
                {
                    GUI.Label(new Rect(rail.x + shown * (size + 2 * px), rail.y, size, size), $"+{waiting - shown}", _labelCenter);
                    break;
                }
                var chip = new Rect(rail.x + shown * (size + 2 * px), rail.y + px, size, size);
                bool canStart = S.StationHasRoom(t.Station);
                PaperPanel(chip, canStart ? (Color?)null : new Color(0.85f, 0.82f, 0.78f), Mathf.Max(1, px - 1));
                var icon = _sprites.Icon("menu_" + t.Menu.id);
                if (icon != null)
                {
                    float k = Mathf.Max(1f, Mathf.Floor(size * 0.75f / icon.height));
                    GUI.DrawTexture(new Rect(Mathf.Round(chip.center.x - icon.width * k / 2f), Mathf.Round(chip.center.y - icon.height * k / 2f),
                        icon.width * k, icon.height * k), icon);
                }
                else GUI.Label(chip, T(t.Menu.nameKey), _smallCenter);
                // 레시피 메뉴: 오른쪽 아래에 지금 넣을 기구 (2단계부터는 테두리 금색 = 반쯤 만든 것)
                if (t.Menu.StepCount > 1)
                {
                    var sIcon = _sprites.Icon(S.Db.GetStation(t.Station)?.icon);
                    if (sIcon != null)
                    {
                        float sk = Mathf.Max(1f, Mathf.Floor(size * 0.42f / sIcon.height));
                        var sr = new Rect(chip.xMax - sIcon.width * sk, chip.yMax - sIcon.height * sk, sIcon.width * sk, sIcon.height * sk);
                        Fill(sr, t.Step > 0 ? Gold : Paper);
                        GUI.DrawTexture(sr, sIcon);
                    }
                }
                if (!modal && GUI.Button(chip, GUIContent.none, GUIStyle.none))
                {
                    if (!S.StartTicket(t))
                    {
                        var st = S.Db.GetStation(t.Station);
                        _c.ShowToastText(string.Format(T("ui.station_busy"), st != null ? T(st.nameKey) : t.Station));
                    }
                }
                shown++;
            }
        }

        /// <summary>아직 없는 조리 기구: 흐린 기구 + 자물쇠 + 가격. 누르면 코인으로 들임 → 레시피 메뉴 주문이 나옴.</summary>
        private void DrawLockedStation(StationDef st, Rect box, bool modal)
        {
            int px = PixelSkin.Scale;
            bool can = S.Coins >= st.price;
            PaperPanel(box, new Color(0.85f, 0.82f, 0.78f), Mathf.Max(1, px - 1));
            var icon = _sprites.Icon(st.icon);
            float iconSize = 0f;
            if (icon != null)
            {
                float k = Mathf.Max(1f, Mathf.Floor(box.height * 0.6f / icon.height));
                iconSize = icon.width * k;
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.45f);
                GUI.DrawTexture(new Rect(Mathf.Round(box.x + 2 * px), Mathf.Round(box.center.y - icon.height * k / 2f - px), iconSize, icon.height * k), icon);
                GUI.color = old;
                var lockTex = _sprites.Icon("lock");
                if (lockTex != null)
                {
                    float lk = Mathf.Max(1f, Mathf.Floor(box.height * 0.32f / lockTex.height));
                    // 기구 그림 오른쪽 위 안쪽에 — 글자 칸으로 30% 삐져나가 '토핑대' 글자를 덮었음 (2026-11-06 Unity 확인)
                    GUI.DrawTexture(new Rect(Mathf.Round(box.x + 2 * px + iconSize - lockTex.width * lk), box.y + px, lockTex.width * lk, lockTex.height * lk), lockTex);
                }
            }
            var text = new Rect(box.x + iconSize + 3 * px, box.y + px, box.width - iconSize - 4 * px, box.height * 0.42f);
            FitLabel(text, string.Format(T("ui.station_locked"), T(st.nameKey)), _small);
            FitLabel(new Rect(text.x, text.yMax, text.width, box.height * 0.4f), $"{st.price:N0}", can ? _bold : _small);
            if (!modal && GUI.Button(box, GUIContent.none, GUIStyle.none))
            {
                if (S.BuyStation(st.id)) { _c.ShowToastText(string.Format(T("ui.station_buy"), T(st.nameKey))); }
                else _c.ShowToastText($"{T("ui.coins")} {st.price:N0}");
            }
        }

        /// <summary>완성품 선반: 완성된 메뉴가 올라와 조리 기구를 비움. 누르면 그 손님에게 서빙.</summary>
        private void DrawShelf(Rect r, bool modal)
        {
            int px = PixelSkin.Scale;
            float labelW = r.width * 0.26f;
            GUI.Label(new Rect(r.x, r.y, labelW, r.height), T("ui.shelf"), _bold);
            var shelf = new Rect(r.x + labelW, r.y, r.width - labelW, r.height);
            Mark("shelf", shelf);
            int n = S.ShelfSlots;
            float gap = 2 * px;
            float size = Mathf.Min(shelf.height - 2 * px, (shelf.width - gap * (n - 1)) / n);
            // 선반 판자
            Fill(new Rect(shelf.x, shelf.y + px + size - px, shelf.width, 2 * px), new Color(0.66f, 0.45f, 0.25f));
            var items = S.ShelfTickets();
            for (int i = 0; i < n; i++)
            {
                var slot = new Rect(shelf.x + i * (size + gap), shelf.y + px, size, size - 2 * px);
                if (i >= items.Count)
                {
                    Fill(new Rect(slot.x + px, slot.y + px, slot.width - 2 * px, slot.height - 2 * px), new Color(0f, 0f, 0f, 0.12f));
                    continue;
                }
                var t = items[i];
                PaperPanel(slot, Gold, Mathf.Max(1, px - 1));
                var icon = _sprites.Icon("menu_" + t.Menu.id);
                if (icon != null)
                {
                    float k = Mathf.Max(1f, Mathf.Floor(slot.height * 0.75f / icon.height));
                    GUI.DrawTexture(new Rect(Mathf.Round(slot.center.x - icon.width * k / 2f), Mathf.Round(slot.center.y - icon.height * k / 2f),
                        icon.width * k, icon.height * k), icon);
                }
                else GUI.Label(slot, T(t.Menu.nameKey), _smallCenter);
                if (!modal && GUI.Button(slot, GUIContent.none, GUIStyle.none)) S.Serve(t);
            }
        }

        /// <summary>조리 기구 칸: 쉬는 중 / 만드는 중(진행 막대) / 선반이 꽉 차 완성품이 남음(노랑, 누르면 서빙).</summary>
        private void DrawStations(Rect r, bool modal)
        {
            int px = PixelSkin.Scale;
            var stations = S.Db.Stations;
            if (stations.Count == 0) return;
            float gap = 2 * px;
            float bw = (r.width - gap * (stations.Count - 1)) / stations.Count;
            for (int i = 0; i < stations.Count; i++)
            {
                var st = stations[i];
                var box = new Rect(r.x + i * (bw + gap), r.y, bw, r.height);
                if (!S.OwnsStation(st.id)) { DrawLockedStation(st, box, modal); continue; }
                Ticket cooking = null, ready = null;
                foreach (var t in S.Tickets)
                {
                    if (t.Station != st.id || t.OnShelf) continue;
                    if (t.State == TicketState.Ready && ready == null) ready = t;
                    else if (t.State == TicketState.Cooking && cooking == null) cooking = t;
                }
                PaperPanel(box, ready != null ? Gold : (Color?)null, Mathf.Max(1, px - 1));

                // 기구 아이콘 (왼쪽) + 이름/상태 (오른쪽)
                var icon = _sprites.Icon(st.icon);
                float iconSize = 0f;
                if (icon != null)
                {
                    float k = Mathf.Max(1f, Mathf.Floor(box.height * 0.6f / icon.height));
                    iconSize = icon.width * k;
                    GUI.DrawTexture(new Rect(Mathf.Round(box.x + 2 * px), Mathf.Round(box.center.y - icon.height * k / 2f - px), iconSize, icon.height * k), icon);
                }
                // 오른쪽 위: 상태 글자, 그 아래: 지금 만드는(완성된) 메뉴 아이콘
                var text = new Rect(box.x + iconSize + 3 * px, box.y + px, box.width - iconSize - 4 * px, box.height * 0.42f);
                var showing = ready ?? cooking;
                string status = ready != null ? T("ui.shelf_full") : cooking != null ? T("ui.cooking") : T(st.nameKey);
                FitLabel(text, status, ready != null ? _bold : _small);
                if (showing != null)
                {
                    var menuIcon = _sprites.Icon("menu_" + showing.Menu.id);
                    if (menuIcon != null)
                    {
                        float k = Mathf.Max(1f, Mathf.Floor(box.height * 0.36f / menuIcon.height));
                        GUI.DrawTexture(new Rect(Mathf.Round(text.x), Mathf.Round(text.yMax), menuIcon.width * k, menuIcon.height * k), menuIcon);
                    }
                }

                // 진행 막대
                var bar = new Rect(box.x + 2 * px, box.yMax - 4 * px, box.width - 4 * px, 2 * px);
                Fill(bar, new Color(0.86f, 0.80f, 0.72f));
                float p = ready != null ? 1f : cooking != null ? cooking.Progress01(cooking.Duration) : 0f;
                Fill(new Rect(bar.x, bar.y, Mathf.Round(bar.width * p), bar.height), ready != null ? new Color(0.45f, 0.75f, 0.40f) : Orange);

                if (!modal && ready != null && GUI.Button(box, GUIContent.none, GUIStyle.none))
                {
                    S.Serve(ready);
                }
            }
        }
    }
}

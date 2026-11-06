using System.Collections.Generic;
using System.Text;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>창: 가게(바닥·기구·직원·가구), 손님 수첩, 디버그(배속·코인·초기화·지표), 지표 복사.</summary>
    public partial class GameGui
    {
        /// <summary>
        /// 가게 창 (v3-M4): 바닥 넓히기 → 조리 기구(들이기·레벨) → 직원(고용·레벨) → 가구 목록. 코인을 쓰는 곳을 한 창에 모음.
        /// </summary>
        private void DrawShop(float W, float H)
        {
            var body = PanelFrame(W, H, $"{T("ui.shop")}   ({T("ui.coins")} {S.Coins:N0})");
            float rowH = H * 0.075f, headH = H * 0.04f;
            var items = S.Db.Furniture;
            int rows = 3 + S.Db.Stations.Count + S.Config.staff.Count + items.Count;
            var view = new Rect(0, 0, body.width - 20, rowH * rows + headH * 6);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            float y = 0;
            float bw = W * 0.23f;
            Rect Btn(Rect r) => new Rect(r.xMax - bw - W * 0.02f, r.y + r.height * 0.15f, bw, r.height * 0.7f);
            void Head(string key) { GUI.Label(new Rect(4, y, view.width, headH), $"<b>{T(key)}</b>", _label); y += headH; }
            Rect Row() { var r = new Rect(0, y, view.width, rowH - 4); y += rowH; return r; }
            Rect TextL(Rect r, float x0) => new Rect(r.x + x0, r.y, r.width - x0 - bw - W * 0.04f, r.height * 0.5f);
            Rect TextS(Rect r, float x0) => new Rect(r.x + x0, r.y + r.height * 0.5f, r.width - x0 - bw - W * 0.04f, r.height * 0.5f);
            float ix = rowH * 0.9f;

            // ---- 바닥
            Head("ui.sec_floor");
            {
                var r = Row();
                PaperPanel(r, Gold);
                int cost = S.NextExpandCost, w0 = S.Layout.Width, d0 = S.Layout.Height;
                DrawIconIn("hud_atmos", new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                if (cost < 0) GUI.Label(TextL(r, ix), string.Format(T("ui.expand_max"), w0, d0), _label);
                else
                {
                    GUI.Label(TextL(r, ix), string.Format(T("ui.expand_row"), w0, d0, S.FloorWidth(S.FloorLevel + 1), S.FloorDepth(S.FloorLevel + 1)), _label);
                    GUI.Label(TextS(r, ix), $"{cost:N0} {T("ui.coins")}", _small);
                    if (Button(Btn(r), T("ui.expand"), Orange, S.Coins >= cost) && S.Expand())
                        _c.ShowToastText(string.Format(T("toast.expanded"), S.Layout.Width, S.Layout.Height));
                }
            }

            // ---- 정원 가꾸기 (C안, 2026-11-05): 빈터 2 → 4 → 6
            Head("ui.sec_garden");
            {
                var r = Row();
                PaperPanel(r, Gold);
                int cost = S.NextGardenCost;
                var gtex = _sprites.Furniture("flower_patch");
                if (gtex != null) { var ib = new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12); float gk = Mathf.Min(ib.width / gtex.width, ib.height / gtex.height);
                    GUI.DrawTexture(new Rect(ib.center.x - gtex.width * gk / 2f, ib.center.y - gtex.height * gk / 2f, gtex.width * gk, gtex.height * gk), gtex); }
                if (cost < 0) GUI.Label(TextL(r, ix), string.Format(T("ui.garden_max"), S.OpenPlots), _label);
                else
                {
                    GUI.Label(TextL(r, ix), S.OpenPlots == 0 ? string.Format(T("ui.garden_none"), S.NextGardenPlots)
                        : string.Format(T("ui.garden_row"), S.OpenPlots, S.NextGardenPlots), _label);
                    GUI.Label(TextS(r, ix), $"{cost:N0} {T("ui.coins")}", _small);
                    if (Button(Btn(r), T("ui.garden_open"), Orange, S.Coins >= cost) && S.UpgradeGarden())
                        _c.ShowToastText(string.Format(T("toast.garden"), S.OpenPlots));
                }
            }

            // ---- 마을 가꾸기 (2026-11-05, 후반 코인 쓸 곳): 정원 아래 공사터에 건물을 차례로
            Head("ui.sec_village");
            {
                var r = Row();
                PaperPanel(r, Gold);
                var next = S.NextVillage;
                var vtex = S.VillageCount == 0 ? null : _sprites.Furniture("v_" + (next ?? S.Config.village.projects[S.VillageCount - 1]).id);
                if (vtex != null) { var ib = new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12); float vk = Mathf.Min(ib.width / vtex.width, ib.height / vtex.height);
                    GUI.DrawTexture(new Rect(ib.center.x - vtex.width * vk / 2f, ib.center.y - vtex.height * vk / 2f, vtex.width * vk, vtex.height * vk), vtex); }
                if (next == null) GUI.Label(TextL(r, ix), string.Format(T("ui.village_max"), S.VillageCount), _label);
                else if (!S.VillageUnlocked) GUI.Label(new Rect(r.x + ix, r.y, r.width - ix - 8, r.height), T("ui.village_locked"), _small);
                else
                {
                    GUI.Label(TextL(r, ix), string.Format(T("ui.village_row"), T(next.nameKey), next.atmosphere, S.VillageLevel, S.VillageCount), _label);
                    GUI.Label(TextS(r, ix), $"{next.cost:N0} {T("ui.coins")}", _small);
                    if (Button(Btn(r), T("ui.village_build"), Orange, S.Coins >= next.cost) && S.BuildVillage())
                        _c.ShowToastText(string.Format(T("toast.village"), T(next.nameKey)));
                }
            }

            // ---- 조리 기구
            Head("ui.sec_stations");
            foreach (var st in S.Db.Stations)
            {
                var r = Row();
                PaperPanel(r);
                DrawIconIn(st.icon, new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                int lv = S.StationLevel(st.id);
                GUI.Label(TextL(r, ix), $"<b>{T(st.nameKey)}</b>", _label);
                if (lv <= 0)
                {
                    GUI.Label(TextS(r, ix), $"{st.price:N0} {T("ui.coins")}", _small);
                    if (Button(Btn(r), T("ui.buy_station"), Orange, S.Coins >= st.price) && S.BuyStation(st.id))
                        _c.ShowToastText(string.Format(T("ui.station_buy"), T(st.nameKey)));
                    continue;
                }
                int faster = Mathf.RoundToInt((1f - S.StationCookMultiplier(st.id)) * 100);
                int bonus = Mathf.RoundToInt(S.Config.stationUpgrade.priceBonusPerLevel * (lv - 1) * 100);
                int cost = S.StationUpgradeCost(st.id);
                GUI.Label(TextS(r, ix), string.Format(T("ui.station_row"), lv, faster, bonus, S.StationSlots(st.id))
                    + (cost > 0 ? $"  ·  {cost:N0}" : ""), _small);
                if (cost < 0) GUI.Label(Btn(r), T("ui.max_level"), _smallCenter);
                else if (Button(Btn(r), T("ui.upgrade"), Orange, S.Coins >= cost)) S.UpgradeStation(st.id);
            }

            // ---- 직원
            Head("ui.sec_staff");
            foreach (var d in S.Config.staff)
            {
                var r = Row();
                PaperPanel(r);
                DrawIconIn(d.icon, new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                int lv = S.StaffLevel(d.id);
                GUI.Label(TextL(r, ix), $"<b>{T(d.nameKey)}</b>  " + (lv > 0 ? string.Format(T("ui.staff_row"), lv, S.StaffInterval(d.id).ToString("0.0")) : ""), _label);
                if (lv <= 0)
                {
                    bool locked = !string.IsNullOrEmpty(d.requires) && S.StaffLevel(d.requires) <= 0;
                    string sub = locked ? string.Format(T("ui.staff_requires"), T(S.StaffDefOf(d.requires)?.nameKey))
                        : $"{T("staff_desc." + d.job)}  ·  {d.hireCost:N0}";
                    GUI.Label(TextS(r, ix), sub, _small);
                    if (Button(Btn(r), T("ui.hire"), Orange, S.CanHire(d)) && S.Hire(d.id))
                        _c.ShowToastText(string.Format(T("toast.hired"), T(d.nameKey)));
                    continue;
                }
                int cost = S.StaffUpgradeCost(d.id);
                GUI.Label(TextS(r, ix), T("staff_desc." + d.job) + (cost > 0 ? $"  ·  {cost:N0}" : ""), _small);
                if (cost < 0) GUI.Label(Btn(r), T("ui.max_level"), _smallCenter);
                else if (Button(Btn(r), T("ui.upgrade"), Orange, S.Coins >= cost)) S.UpgradeStaff(d.id);
            }

            // ---- 가구
            Head("ui.sec_furniture");
            foreach (var f in items)
            {
                var r = Row();
                PaperPanel(r);
                DrawSprite(_sprites.Furniture(IconId(f)), new Rect(r.x + 6, r.y + 6, ix - 12, r.height - 12));
                int owned = CountOwned(f.id);
                GUI.Label(TextL(r, ix), $"<b>{T(f.nameKey)}</b>  {PriceText(f)}" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                GUI.Label(TextS(r, ix), Describe(f), _small);
                if (Button(Btn(r), T("ui.buy"), f.IsPremium ? new Color(0.92f, 0.74f, 0.32f) : Orange, S.CanAfford(f))) S.Buy(f.id);
            }
            GUI.EndScrollView();
        }

        /// <summary>아이콘 하나를 칸 안에 정수 배율로 가운데 그리기.</summary>
        private void DrawIconIn(string icon, Rect box)
        {
            var tex = _sprites.Icon(icon);
            if (tex == null) return;
            float k = Mathf.Max(1f, Mathf.Floor(Mathf.Min(box.width / tex.width, box.height / tex.height)));
            GUI.DrawTexture(new Rect(Mathf.Round(box.center.x - tex.width * k / 2f), Mathf.Round(box.center.y - tex.height * k / 2f), tex.width * k, tex.height * k), tex);
        }

        /// <summary>가격 글자: 기본 가구는 코인, 상위 가구는 '코인 + 재화 N 도토리'.</summary>
        private string PriceText(FurnitureDef f) =>
            f.IsPremium ? string.Format(T("ui.premium_cost"), f.price.ToString("N0"), f.tokenCost, T("token." + f.theme)) : f.price.ToString("N0");

        // ================================================================== 손님 수첩 (호감도)

        /// <summary>손님 24명: 그림·이름·호감도 단계·하트 막대·좋아하는 것(친구부터)·방문 수. 아직 안 온 손님은 '???'.</summary>
        private void DrawNotebook(float W, float H)
        {
            int friends = 0;
            foreach (var g in S.Db.Guests) if (S.AffectionLevel(g.id) >= 2) friends++;
            int nextRep = S.ReputationForNextStage;
            var body = PanelFrame(W, H, $"{T("ui.notebook_title")}   ♥ {friends}/{S.Db.Guests.Count}   "
                + string.Format(T(nextRep < 0 ? "ui.reputation_max" : "ui.reputation"), S.Reputation, nextRep));
            float rowH = H * 0.07f;
            var guests = new List<GuestDef>(S.Db.Guests);
            // 친한 순 → 방문한 순 → 원래 순서
            guests.Sort((a, b) =>
            {
                int c = S.Hearts(b.id).CompareTo(S.Hearts(a.id));
                return c != 0 ? c : S.VisitCount(b.id).CompareTo(S.VisitCount(a.id));
            });
            var view = new Rect(0, 0, body.width - 20, rowH * guests.Count);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i];
                var r = new Rect(0, i * rowH, view.width, rowH - 4);
                bool met = S.VisitCount(g.id) > 0;
                int lv = S.AffectionLevel(g.id);
                PaperPanel(r, lv >= 3 ? Gold : (Color?)null);
                var pic = new Rect(r.x + 6, r.y + 4, r.height - 8, r.height - 8);
                var old = GUI.color;
                if (!met) GUI.color = new Color(0.2f, 0.15f, 0.12f, 0.6f);   // 안 온 손님은 실루엣
                DrawSprite(_sprites.Guest(g.id), pic);
                GUI.color = old;
                float tx = pic.xMax + 8, tw = r.xMax - tx - 8;
                if (!met)
                {
                    // 아직 안 온 무리의 손님은 '친구 N명이 되면' (손님 단계적 등장)
                    string why = S.IsGuestUnlocked(g) ? T("ui.notebook_unknown")
                        : string.Format(T("ui.notebook_locked"), S.Config.guestStages.heartsNeeded[Mathf.Clamp(g.unlockStage, 0, S.Config.guestStages.heartsNeeded.Count - 1)]);
                    GUI.Label(new Rect(tx, r.y, tw, r.height), $"???  <color=#8a7a6a>{why}</color>", _small);
                    continue;
                }
                GUI.Label(new Rect(tx, r.y, tw * 0.62f, r.height * 0.5f), $"<b>{T(g.nameKey)}</b>  {T("aff." + lv)}", _small);
                // 하트 막대
                var bar = new Rect(tx + tw * 0.62f, r.y + r.height * 0.18f, tw * 0.38f, r.height * 0.18f);
                Fill(bar, new Color(0.86f, 0.80f, 0.72f));
                int need = S.HeartsForNextLevel(g.id);
                int prevNeed = S.Config.affection.levelHearts[Mathf.Clamp(lv - 1, 0, S.Config.affection.levelHearts.Count - 1)];
                float p = need < 0 ? 1f : Mathf.Clamp01((S.Hearts(g.id) - prevNeed) / (float)Mathf.Max(1, need - prevNeed));
                Fill(new Rect(bar.x, bar.y, bar.width * p, bar.height), new Color(0.89f, 0.34f, 0.30f));
                GUI.Label(new Rect(bar.x, bar.yMax, bar.width, r.height * 0.3f), AffectionLine(g.id), _smallCenter);
                string likes = lv >= 2 ? string.Format(T("ui.notebook_likes"), T("tag." + g.favorite)) : T("ui.notebook_likes_unknown");
                GUI.Label(new Rect(tx, r.y + r.height * 0.5f, tw * 0.62f, r.height * 0.5f),
                    $"{likes} · {string.Format(T("ui.notebook_visits"), S.VisitCount(g.id))}" + (S.HasPhoto(g.id) ? $" · {T("ui.notebook_photo")}" : ""), _small);
                var tok = _sprites.Icon("token_" + g.theme);
                if (tok != null) GUI.DrawTexture(new Rect(r.xMax - r.height * 0.45f - 6, r.y + r.height * 0.55f - 2, r.height * 0.4f, r.height * 0.4f), tok);
            }
            GUI.EndScrollView();
        }

        /// <summary>'친구 · ♥ 7/20' 같은 호감도 한 줄.</summary>
        private string AffectionLine(string guestId)
        {
            int lv = S.AffectionLevel(guestId), h = S.Hearts(guestId), need = S.HeartsForNextLevel(guestId);
            string hearts = need < 0 ? string.Format(T("ui.hearts_max"), h) : string.Format(T("ui.hearts_progress"), h, need);
            return string.Format(T("ui.guest_line"), T("aff." + lv), hearts);
        }

        /// <summary>친구부터 하는 한마디: 2단계 = 좋아하는 소품 힌트(직접), 3단계 = 테마 힌트(비유). 없으면 null.</summary>
        private string GuestTalk(string guestId)
        {
            int lv = S.AffectionLevel(guestId);
            if (lv < 2) return null;
            string key = lv >= 3 ? $"hint.{guestId}.theme.metaphor" : $"hint.{guestId}.prop.direct";
            return S.Db.Texts.Has(key) ? T(key) : null;
        }

        private int CountOwned(string id)
        {
            int n = CountInInventory(id);
            foreach (var kv in S.Layout.Furniture) if (kv.Value == id && !S.Layout.IsSetChair(kv.Key)) n++;
            foreach (var kv in S.Home.Furniture) if (kv.Value == id && !S.Home.IsSetChair(kv.Key)) n++;
            foreach (var t in S.Layout.Tables) if ((S.Layout.TableIdAt(t) ?? S.TableId) == id) n++;
            foreach (var t in S.Home.Tables) if ((S.Home.TableIdAt(t) ?? S.TableId) == id) n++;
            return n;
        }

        private void DrawDebug(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.debug"));
            float lh = H * 0.05f;
            float y = body.y;
            float bw = body.width / 3f - 6;

            GUI.Label(new Rect(body.x, y, body.width, lh * 0.8f), $"{T("ui.speed")}: ×{_c.Time.Speed:0}", _label); y += lh * 0.8f;
            float[] speeds = { 1f, 3f, 8f };
            for (int i = 0; i < 3; i++)
            {
                if (Button(new Rect(body.x + i * (bw + 6), y, bw, lh), "×" + speeds[i], Brown))
                    _c.Time.Speed = speeds[i];
            }
            y += lh * 1.3f;

            if (Button(new Rect(body.x, y, bw, lh), T("ui.add_coins"), Brown)) S.DebugAddCoins(1000);
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_guest"), Brown)) S.DebugSpawnGuest();
            if (Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.reset"), new Color(0.75f, 0.30f, 0.25f)))
            { _c.ResetSave(); ClearSelection(); _panel = Panel.None; }
            y += lh * 1.5f;

            // 호감도·재화 시험용 (v3-M3)
            if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_hearts"), Brown))
                foreach (var v in S.Visits) S.DebugAddHearts(v.Guest.id, 5);
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_tokens"), Brown))
                foreach (var th in new[] { "forest", "ocean", "retro" }) S.DebugAddTokens(th, 10);
            // 오프라인 수익 시험 (주방 알바가 있어야 0보다 큼) — 창을 닫고 오프라인 팝업을 띄움
            if (Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.debug_offline"), Brown))
            { _c.SimulateOffline(3600); _panel = Panel.None; }
            y += lh * 1.2f;

            // 하우징 시험 (v3-M5): 집에서 단짝 방문 바로 (단짝이 없으면 아무 일 없음 → 하트 버튼으로 먼저)
            if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_visit"), Brown))
            { S.SetEditSpace(CafeSpace.Home); S.DebugHomeVisit(); _panel = Panel.None; }
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_grow"), Brown)) S.DebugGrowCrops();   // 텃밭 시험
            y += lh * 1.5f;

            if (Button(new Rect(body.x, y, body.width, lh), T("ui.copy_metrics"), new Color(0.30f, 0.50f, 0.40f)))
                CopyMetrics();
            y += lh * 1.5f;

            var m = S.Metrics;
            string F(double sec) => GameController.FormatTime(sec);
            var sb = new StringBuilder(string.Format(T("ui.metrics_view"), F(S.PlaySeconds), F(m.firstServeAt), F(m.firstPurchaseAt),
                m.guestsServed, m.fastServes, m.coinsEarned, m.itemsBought, m.furniturePlaced, m.furnitureMoves));
            GUI.Label(new Rect(body.x, y, body.width, body.yMax - y), sb.ToString(), _small);
        }

        /// <summary>플레이테스트용: 지표 한 줄을 클립보드에 복사하고 persistentDataPath/playtest_log.txt에도 남긴다.</summary>
        private void CopyMetrics()
        {
            var m = S.Metrics;
            string Min(double sec) => sec < 0 ? "-" : (sec / 60.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string line = string.Format(T("ui.metrics_copy_format"), Min(S.PlaySeconds), Min(m.firstServeAt), Min(m.firstPurchaseAt),
                m.guestsServed, m.fastServes, m.coinsEarned, m.itemsBought, m.furniturePlaced, m.furnitureMoves,
                m.heartsEarned, m.tokensEarned, Min(m.firstFriendAt), Min(m.firstRecipeAt), Min(m.firstPremiumAt), m.dishesCleared, m.rushes);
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

        // ================================================================== 원두 가게 · 재료 창고 (2026-11-06, 지도 시설)

        private void DrawRoastery(float W, float H)
        {
            var body = PanelFrame(W, H, $"{T("ui.roastery_title")}   ({T("ui.coins")} {S.Coins:N0})");
            var cfg = S.Config.beans;
            float rowH = H * 0.07f, y = body.y + 8;
            string Grade(int g) => g < cfg.gradeNameKeys.Count ? T(cfg.gradeNameKeys[g]) : g.ToString();
            int pct = Mathf.RoundToInt(cfg.priceBonusPerGrade * 100 * S.BeanGrade);
            var r = new Rect(body.x, y, body.width, rowH); PaperPanel(r, Gold);
            DrawIconIn("menu_coffee", new Rect(r.x + 8, r.y + 6, rowH - 12, rowH - 12));
            GUI.Label(new Rect(r.x + rowH + 4, r.y, r.width - rowH - 8, r.height), string.Format(T("ui.bean_now"), Grade(S.BeanGrade), pct), _label);
            y += rowH + 8;
            // 등급 칸 (지금까지 = 금색)
            float cw = (body.width - 8 * S.MaxBeanGrade) / (S.MaxBeanGrade + 1);
            for (int g = 0; g <= S.MaxBeanGrade; g++)
            {
                var c = new Rect(body.x + g * (cw + 8), y, cw, rowH * 0.9f);
                PaperPanel(c, g <= S.BeanGrade ? Gold : new Color(0.8f, 0.78f, 0.74f));
                GUI.Label(new Rect(c.x + 4, c.y + 2, c.width - 8, c.height - 4), Grade(g), _small);
            }
            y += rowH + 8;
            var nr = new Rect(body.x, y, body.width, rowH); PaperPanel(nr);
            if (S.NextBeanCost < 0) GUI.Label(new Rect(nr.x + 12, nr.y, nr.width - 24, nr.height), T("ui.bean_max"), _label);
            else
            {
                int tk = S.NextBeanTokens;
                string cost = tk > 0 ? string.Format(T("ui.premium_cost"), S.NextBeanCost.ToString("N0"), tk, T("token." + cfg.tokenTheme)) : $"{S.NextBeanCost:N0} {T("ui.coins")}";
                GUI.Label(new Rect(nr.x + 12, nr.y, nr.width * 0.65f, nr.height * 0.5f), string.Format(T("ui.bean_next"), Grade(S.BeanGrade + 1), Mathf.RoundToInt(cfg.priceBonusPerGrade * 100 * (S.BeanGrade + 1))), _label);
                GUI.Label(new Rect(nr.x + 12, nr.y + nr.height * 0.5f, nr.width * 0.65f, nr.height * 0.5f), cost, _small);
                var bb = new Rect(nr.xMax - W * 0.25f, nr.y + nr.height * 0.15f, W * 0.22f, nr.height * 0.7f);
                if (Button(bb, T("ui.bean_up"), Orange, S.CanUpgradeBeans) && S.UpgradeBeans())
                    _c.ShowToastText(string.Format(T("toast.bean_up"), Grade(S.BeanGrade)));
            }
        }

        private void DrawFarm(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.farm_title"));
            float rowH = H * 0.065f, y = body.y + 8;
            bool any = false;
            foreach (var ing in S.Config.garden.ingredients)
            {
                int n = S.Ingredient(ing.id);
                var r = new Rect(body.x, y, body.width, rowH); PaperPanel(r, n > 0 ? Gold : new Color(0.85f, 0.83f, 0.78f));
                DrawIconIn(ing.icon, new Rect(r.x + 8, r.y + 6, rowH - 12, rowH - 12));
                var menus = new List<string>();
                foreach (var mid in ing.menus) { var md = S.Db.Menus.Find(x => x.id == mid); if (md != null) menus.Add(T(md.nameKey)); }
                GUI.Label(new Rect(r.x + rowH + 4, r.y, r.width - rowH - 8, r.height * 0.5f), string.Format(T("ui.farm_stock"), T(ing.nameKey), n), _label);
                GUI.Label(new Rect(r.x + rowH + 4, r.y + r.height * 0.5f, r.width - rowH - 8, r.height * 0.5f), string.Format(T("ui.farm_menus"), T(ing.nameKey), string.Join(", ", menus)), _small);
                y += rowH + 6; any |= n > 0;
            }
            if (!any) { GUI.Label(new Rect(body.x + 8, y, body.width - 16, rowH), T("ui.farm_empty"), _small); y += rowH; }
            var go = new Rect(body.center.x - W * 0.2f, y + 12, W * 0.4f, H * 0.05f);
            if (Button(go, T("ui.farm_go"), Orange)) { _panel = Panel.None; _room.ScrollToGarden(); }
        }
    }
}

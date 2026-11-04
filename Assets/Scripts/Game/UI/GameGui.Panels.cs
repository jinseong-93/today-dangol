using System.Collections.Generic;
using System.Text;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>창: 상점(가구 목록), 디버그(배속·코인·초기화·지표), 지표 복사.</summary>
    public partial class GameGui
    {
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
                DrawSprite(_sprites.Furniture(f.id), new Rect(r.x + 6, r.y + 6, rowH * 0.26f - 6, r.height - 12));
                int owned = CountOwned(f.id);
                GUI.Label(new Rect(r.x + rowH * 0.3f, r.y, r.width * 0.6f, r.height * 0.5f),
                    $"<b>{T(f.nameKey)}</b>  {PriceText(f)}" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                GUI.Label(new Rect(r.x + rowH * 0.3f, r.y + r.height * 0.5f, r.width * 0.6f, r.height * 0.5f), Describe(f), _small);
                var br = new Rect(r.xMax - W * 0.25f, r.y + r.height * 0.15f, W * 0.23f, r.height * 0.7f);
                if (Button(br, T("ui.buy"), f.IsPremium ? new Color(0.92f, 0.74f, 0.32f) : Orange, S.CanAfford(f))) S.Buy(f.id);
            }
            GUI.EndScrollView();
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
            var body = PanelFrame(W, H, $"{T("ui.notebook_title")}   ♥ {friends}/{S.Db.Guests.Count}");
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
                    GUI.Label(new Rect(tx, r.y, tw, r.height), $"???  <color=#8a7a6a>{T("ui.notebook_unknown")}</color>", _small);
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
                    $"{likes} · {string.Format(T("ui.notebook_visits"), S.VisitCount(g.id))}", _small);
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
            foreach (var kv in S.Layout.Furniture) if (kv.Value == id) n++;
            if (id == S.TableId) n += S.Layout.Tables.Count;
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
    }
}

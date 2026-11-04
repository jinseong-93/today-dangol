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
                    $"<b>{T(f.nameKey)}</b>  {f.price:N0}" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                GUI.Label(new Rect(r.x + rowH * 0.3f, r.y + r.height * 0.5f, r.width * 0.6f, r.height * 0.5f), Describe(f), _small);
                var br = new Rect(r.xMax - W * 0.25f, r.y + r.height * 0.15f, W * 0.23f, r.height * 0.7f);
                if (Button(br, T("ui.buy"), Orange, S.Coins >= f.price)) S.Buy(f.id);
            }
            GUI.EndScrollView();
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
                m.guestsServed, m.fastServes, m.coinsEarned, m.itemsBought, m.furniturePlaced, m.furnitureMoves);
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

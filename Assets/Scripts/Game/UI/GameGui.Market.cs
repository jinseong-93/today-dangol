using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v4 장터 (2026-11-08, 사용자 "재료 사고팔기"): 마을 2단계 장터 노점 앞 팻말을 누르면 창.
    /// 재료마다 한 줄 — 아이콘 · 가진 수 · 사기(코인) · 팔기(코인). 규칙은 GameSession.Market.
    /// </summary>
    public partial class GameGui
    {
        private void DrawMarket(float W, float H)
        {
            var body = PanelFrame(W, H, $"{T("ui.market_title")}   ({T("ui.coins")} {S.Coins:N0})");
            var hint = new Rect(body.x, body.y, body.width, H * 0.045f);
            FitLabel(hint, T("ui.market_hint"), _small);
            float rowH = H * 0.085f, y = hint.yMax + 8, btnW = W * 0.2f;
            foreach (var it in S.Config.town.market.items)
            {
                var ing = S.Config.garden.ingredients.Find(x => x.id == it.ingredient);
                if (ing == null) continue;
                var r = new Rect(body.x, y, body.width, rowH - 6); y += rowH;
                PaperPanel(r);
                float ic = r.height - 12;
                DrawIconIn(ing.icon, new Rect(r.x + 8, r.y + 6, ic, ic));
                var textW = r.width - ic - btnW * 2 - 40;
                FitLabel(new Rect(r.x + ic + 16, r.y, textW, r.height * 0.55f), $"<b>{T(ing.nameKey)}</b>", _label);
                FitLabel(new Rect(r.x + ic + 16, r.y + r.height * 0.5f, textW, r.height * 0.5f), string.Format(T("ui.market_have"), S.Ingredient(ing.id)), _small);
                var bSell = new Rect(r.xMax - btnW - 10, r.y + r.height * 0.18f, btnW, r.height * 0.64f);
                var bBuy = new Rect(bSell.x - btnW - 8, bSell.y, btnW, bSell.height);
                if (Button(bBuy, string.Format(T("ui.market_buy"), it.buy), Orange, S.CanMarketBuy(ing.id)) && S.MarketBuy(ing.id))
                    _c.ShowToastText(string.Format(T("toast.market_bought"), T(ing.nameKey)));
                if (Button(bSell, string.Format(T("ui.market_sell"), it.sell), new Color(0.62f, 0.78f, 0.52f), S.CanMarketSell(ing.id)) && S.MarketSell(ing.id))
                    _c.ShowToastText(string.Format(T("toast.market_sold"), T(ing.nameKey), it.sell));
            }
        }

        /// <summary>마을 장터 노점 앞 팻말 (장터가 열렸을 때만): 바구니 아이콘 + '장터'. 반환 = 누를 자리.</summary>
        private Rect DrawTownMarket(System.Func<Vector2, Vector2> toScreen, float s, int k, Rect region)
        {
            if (!S.MarketOpen || _town.market == null || (_town.market.x == 0f && _town.market.y == 0f)) return Rect.zero;
            var tip = toScreen(new Vector2(_town.market.x, _town.market.y));
            if (!region.Contains(tip)) return Rect.zero;
            float box = 22f * k;
            var br = new Rect(Mathf.Round(tip.x - box / 2f), Mathf.Round(tip.y - box), box, box);
            PaperPanel(br, new Color(0.92f, 0.86f, 0.76f), 1);
            var first = S.Config.garden.ingredients.Count > 0 ? S.Config.garden.ingredients[1 % S.Config.garden.ingredients.Count].icon : "think";
            DrawIconIn(first, new Rect(br.x + 3 * k, br.y + 3 * k, box - 6 * k, box - 6 * k));
            var content = new GUIContent(T("ui.market"));
            var size = _smallCenter.CalcSize(content);
            var under = new Rect(Mathf.Round(br.center.x - size.x / 2f - 8), br.yMax + 2, size.x + 16, size.y + 4);
            PaperPanel(under, null, 1);
            GUI.Label(under, content, _smallCenter);
            return Rect.MinMaxRect(Mathf.Min(br.x, under.x), br.y, Mathf.Max(br.xMax, under.xMax), under.yMax);
        }

        /// <summary>디버그: 장터 창 열기 (MCP 확인용).</summary>
        public void DebugOpenMarket() { _panel = Panel.Market; _scroll = Vector2.zero; }
    }
}

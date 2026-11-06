using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v4 공방 (2026-11-07, game-design-v4 3장 '만들기'): 위 = 지금 만드는 것(진행 막대 / 다 되면 받기) · 가진 재료,
    /// 아래 = 만들 수 있는 가구 목록(코인·재료·시간 + 만들기). 규칙은 GameSession.Workshop.
    /// 마을 공방 건물 앞 팻말이나 가게 '가구' 탭 버튼으로 엶.
    /// </summary>
    public partial class GameGui
    {
        private void DrawWorkshop(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.workshop_title"));
            float rowH = H * 0.075f, cardH = H * 0.09f, ingH = H * 0.04f;

            // ---- 지금 만드는 것
            var card = new Rect(body.x, body.y, body.width, cardH);
            var cur = S.Db.GetFurniture(S.CraftingId);
            PaperPanel(card, S.CraftReady ? Gold : (Color?)null);
            float pic = cardH - 12;
            if (cur != null)
            {
                DrawSprite(_sprites.Furniture(IconId(cur)), new Rect(card.x + 6, card.y + 6, pic, pic));
                float x0 = card.x + pic + 16, bw = W * 0.2f;
                if (S.CraftReady)
                {
                    GUI.Label(new Rect(x0, card.y, card.width - (x0 - card.x) - bw - 16, card.height), string.Format(T("ui.craft_done"), T(cur.nameKey)), _label);
                    if (Button(new Rect(card.xMax - bw - 10, card.y + cardH * 0.2f, bw, cardH * 0.6f), T("ui.craft_collect"), Orange)) CollectCraft();
                }
                else
                {
                    GUI.Label(new Rect(x0, card.y, card.width - (x0 - card.x) - 10, card.height * 0.6f),
                        string.Format(T("ui.craft_now"), T(cur.nameKey), GameController.FormatTime(S.CraftLeft)), _label);
                    var bar = new Rect(x0, card.y + card.height * 0.66f, card.width - (x0 - card.x) - 16, card.height * 0.14f);
                    Fill(bar, new Color(0.84f, 0.77f, 0.66f));
                    Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(S.CraftProgress01()), bar.height), new Color(0.93f, 0.55f, 0.42f));
                }
            }
            else
            {
                DrawSprite(_sprites.Furniture(IdleWorkshopIcon), new Rect(card.x + 6, card.y + 6, pic, pic));   // hud_tool은 주전자처럼 보여서 가구 그림 (2026-11-07 Unity 확인)
                GUI.Label(new Rect(card.x + pic + 16, card.y, card.width - pic - 24, card.height), T("ui.craft_idle"), _label);
            }

            // ---- 가진 재료 (무엇을 길러야 하는지 바로 보이게)
            var ingRow = new Rect(body.x, card.yMax + 8, body.width, ingH);
            float cw = ingRow.width / Mathf.Max(1, S.Config.garden.ingredients.Count);
            for (int i = 0; i < S.Config.garden.ingredients.Count; i++)
            {
                var ing = S.Config.garden.ingredients[i];
                var cell = new Rect(ingRow.x + i * cw, ingRow.y, cw, ingRow.height);
                DrawIconIn(ing.icon, new Rect(cell.x + 4, cell.y + 2, ingH - 4, ingH - 4));
                GUI.Label(new Rect(cell.x + ingH + 4, cell.y, cw - ingH - 6, cell.height), $"×{S.Ingredient(ing.id)}", _bold);
            }

            // ---- 만들 수 있는 가구
            var list = new Rect(body.x, ingRow.yMax + 8, body.width, body.yMax - ingRow.yMax - 8);
            var items = S.Db.Furniture.FindAll(S.IsCraftable);
            var view = new Rect(0, 0, list.width - 20, rowH * items.Count);
            _scroll = GUI.BeginScrollView(list, _scroll, view);
            float y = 0, ix = rowH * 0.9f, btnW = W * 0.2f;
            foreach (var f in items)
            {
                var r = new Rect(0, y, view.width, rowH - 4); y += rowH;
                PaperPanel(r);
                DrawSprite(_sprites.Furniture(IconId(f)), new Rect(r.x + 6, r.y + 6, ix - 12, r.height - 12));
                int owned = CountOwned(f.id);
                var c = S.CostOf(f);
                var ingDef = S.Config.garden.ingredients.Find(x => x.id == c.Ingredient);
                bool haveIng = S.Ingredient(c.Ingredient) >= c.IngredientCount;
                // 모자란 재료는 빨간 글자로 (밭에서 길러야 함) — GUI.color로 칠하면 갈색이 돼 안 보였음 (2026-11-07 Unity 확인)
                string ingName = ingDef != null ? T(ingDef.nameKey) : c.Ingredient;
                if (!haveIng) ingName = $"<color=#C8463A>{ingName}";
                string cost = string.Format(T("ui.craft_cost"), c.Coins.ToString("N0"), ingName, c.IngredientCount, GameController.FormatTime(c.Seconds));
                if (!haveIng) cost = cost.Replace(" · " + GameController.FormatTime(c.Seconds), "</color> · " + GameController.FormatTime(c.Seconds));
                if (c.Tokens > 0) cost += string.Format(T("ui.craft_tokens"), T("token." + c.TokenTheme), c.Tokens);
                var textW = r.width - ix - btnW - 24;
                FitLabel(new Rect(r.x + ix, r.y, textW, r.height * 0.5f), $"<b>{T(f.nameKey)}</b>" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                FitLabel(new Rect(r.x + ix, r.y + r.height * 0.5f, textW, r.height * 0.5f), cost, _small);
                var b = new Rect(r.xMax - btnW - 10, r.y + r.height * 0.15f, btnW, r.height * 0.7f);
                if (Button(b, S.CraftingId != null ? T("ui.craft_busy") : T("ui.craft"), f.IsPremium ? new Color(0.92f, 0.74f, 0.32f) : Orange, S.CanCraft(f)) && S.StartCraft(f.id))
                    _c.ShowToastText(string.Format(T("toast.craft_start"), T(f.nameKey)));
            }
            GUI.EndScrollView();
        }

        private const string IdleWorkshopIcon = "wood_stool";

        private void CollectCraft()
        {
            var id = S.CollectCraft();
            var d = S.Db.GetFurniture(id);
            if (d != null) _c.ShowToastText(string.Format(T("toast.craft_got"), T(d.nameKey)));
        }

        /// <summary>
        /// 마을 공방 건물 앞 팻말: 쉬는 중 = 망치 + '공방', 만드는 중 = 가구 그림 + 진행 막대, 다 됨 = 금색 + 통통 튐.
        /// 반환 = 누를 자리 (누르면 다 됐을 땐 받기, 아니면 공방 창).
        /// </summary>
        private Rect DrawTownWorkshop(System.Func<Vector2, Vector2> toScreen, float s, int k, Rect region)
        {
            if (_town.workshop == null || (_town.workshop.x == 0f && _town.workshop.y == 0f)) return Rect.zero;
            var world = new Vector2(_town.workshop.x, _town.workshop.y);
            bool ready = S.CraftReady, busy = S.IsCrafting;
            var tip = toScreen(world) - new Vector2(0f, ready ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 4f * s : 0f);
            if (!region.Contains(tip)) return Rect.zero;
            float box = 22f * k;
            var br = new Rect(Mathf.Round(tip.x - box / 2f), Mathf.Round(tip.y - box), box, box);
            PaperPanel(br, ready ? Gold : busy ? new Color(0.80f, 0.90f, 0.70f) : new Color(0.92f, 0.86f, 0.76f), 1);
            var inner = new Rect(br.x + 3 * k, br.y + 3 * k, box - 6 * k, box - 6 * k);
            var cur = S.Db.GetFurniture(S.CraftingId);
            if (cur != null) DrawSprite(_sprites.Furniture(IconId(cur)), inner);
            else DrawSprite(_sprites.Furniture(IdleWorkshopIcon), inner);
            if (ready) DrawReadyMark(br, k);
            var under = br;
            if (busy)
            {
                var bar = new Rect(br.x + 2, br.yMax + 3, br.width - 4, Mathf.Max(5f, 3f * s));
                Fill(bar, new Color(0.84f, 0.77f, 0.66f));
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(S.CraftProgress01()), bar.height), new Color(0.93f, 0.55f, 0.42f));
            }
            else if (!ready)
            {
                var content = new GUIContent(T("ui.workshop"));
                var size = _smallCenter.CalcSize(content);
                under = new Rect(Mathf.Round(br.center.x - size.x / 2f - 8), br.yMax + 2, size.x + 16, size.y + 4);
                PaperPanel(under, null, 1);
                GUI.Label(under, content, _smallCenter);
            }
            return Rect.MinMaxRect(Mathf.Min(br.x, under.x), br.y, Mathf.Max(br.xMax, under.xMax), under.yMax);
        }

        private void TapTownWorkshop()
        {
            if (S.CraftReady) { CollectCraft(); return; }
            _panel = Panel.Workshop; _scroll = Vector2.zero;
        }

        /// <summary>디버그: 마을 공방 팻말을 누른 것과 같음 / 공방 창 열기 (MCP 확인용).</summary>
        public void DebugTapTownWorkshop() => TapTownWorkshop();
    }
}

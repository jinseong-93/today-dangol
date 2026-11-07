using System;

namespace TodayDangol.Logic
{
    /// <summary>공방에서 가구 하나 만드는 값 (화면에 그대로 보여 줌).</summary>
    public struct CraftCost
    {
        public int Coins;
        public string Ingredient;
        public int IngredientCount;
        public string TokenTheme;
        public int Tokens;
        public float Seconds;
    }

    /// <summary>
    /// v4 공방 (2026-11-07, game-design-v4 3장 '만들기'): 가구를 사는 대신 코인 + 재료 + 시간으로 만듦.
    /// 한 번에 하나. 다 되면 '받기'를 눌러 창고(Inventory)로 — 밭 수확과 같은 손맛. 꺼 둔 동안에도 진행(수익이 아니라 시간).
    /// 마을(config.town.enabled)이 켜져 있을 때만 씀. v3 가게 '사기'(Buy)는 그대로 둠.
    /// </summary>
    public partial class GameSession
    {
        private string _craftId;
        private float _craftLeft = -1f;

        public string CraftingId => _craftId;
        public bool IsCrafting => _craftId != null && _craftLeft > 0f;
        public bool CraftReady => _craftId != null && _craftLeft == 0f;
        public float CraftLeft => _craftId != null ? _craftLeft : -1f;

        /// <summary>공방에서 만들 수 있는 가구인지 (텃밭 작물·잠긴 가구는 빼고).</summary>
        public bool IsCraftable(FurnitureDef d) => d != null && !d.IsCrop && IsFurnitureUnlocked(d);

        public CraftCost CostOf(FurnitureDef d)
        {
            var w = Config.town.workshop;
            string ing = w.defaultIngredient;
            if (!string.IsNullOrEmpty(d.theme))
            {
                var m = w.themeIngredients.Find(x => x.theme == d.theme);
                if (m != null) ing = m.ingredient;
            }
            int per = Math.Max(1, w.ingredientPerCoins);
            return new CraftCost
            {
                Coins = (int)Math.Round(d.price * Math.Max(0f, d.IsPremium && w.premiumCoinMultiplier > 0f ? w.premiumCoinMultiplier : w.coinMultiplier)),
                Ingredient = ing,
                IngredientCount = Math.Min(Math.Max(1, w.maxIngredients), Math.Max(1, (d.price + per - 1) / per)),
                TokenTheme = d.IsPremium ? d.theme : null,
                Tokens = d.IsPremium ? (int)Math.Round(d.tokenCost * Math.Max(0f, w.tokenMultiplier)) : 0,
                Seconds = Math.Min(w.maxSeconds, Math.Max(w.minSeconds, d.price * w.secondsPerCoin)),
            };
        }

        public bool CanCraft(FurnitureDef d)
        {
            if (!TownEnabled || !IsCraftable(d) || _craftId != null) return false;
            var c = CostOf(d);
            return Coins >= c.Coins && Ingredient(c.Ingredient) >= c.IngredientCount && (c.Tokens <= 0 || Tokens(c.TokenTheme) >= c.Tokens);
        }

        /// <summary>만들기 시작: 값을 바로 치르고 시간이 흐르면 다 됨.</summary>
        public bool StartCraft(string furnitureId)
        {
            var d = Db.GetFurniture(furnitureId);
            if (!CanCraft(d)) return false;
            var c = CostOf(d);
            Coins -= c.Coins;
            _ingredients[c.Ingredient] = Ingredient(c.Ingredient) - c.IngredientCount;
            if (c.Tokens > 0)
            {
                _tokens[c.TokenTheme] = Tokens(c.TokenTheme) - c.Tokens;
                if (Metrics.firstPremiumAt < 0) Metrics.firstPremiumAt = PlaySeconds;
            }
            _craftId = d.id;
            _craftLeft = Math.Max(1f, c.Seconds);
            return true;
        }

        public float CraftProgress01()
        {
            var d = Db.GetFurniture(_craftId);
            if (d == null || _craftLeft < 0f) return -1f;
            return _craftLeft == 0f ? 1f : 1f - _craftLeft / Math.Max(1f, CostOf(d).Seconds);
        }

        /// <summary>다 된 가구를 받음 → 창고로. 반환 = 받은 가구 id (null = 받을 것 없음).</summary>
        public string CollectCraft()
        {
            if (!CraftReady) return null;
            string id = _craftId;
            Inventory.Add(id);
            Metrics.itemsBought++;
            if (Metrics.firstPurchaseAt < 0) Metrics.firstPurchaseAt = PlaySeconds;
            _craftId = null; _craftLeft = -1f;
            return id;
        }

        private void TickWorkshop(float dt)
        {
            if (_craftId != null && _craftLeft > 0f) _craftLeft = Math.Max(0f, _craftLeft - dt);
        }

        private void WorkshopOffline(double seconds)
        {
            if (TownEnabled && seconds > 0) TickWorkshop((float)Math.Min(seconds, 7 * 24 * 3600.0));
        }

        private void LoadWorkshop(string id, float left)
        {
            _craftId = string.IsNullOrEmpty(id) || Db.GetFurniture(id) == null ? null : id;
            _craftLeft = _craftId != null ? Math.Max(0f, left) : -1f;
        }

        /// <summary>디버그·테스트: 만드는 중인 가구를 바로 다 되게.</summary>
        public void DebugFinishCraft() { if (_craftId != null) _craftLeft = 0f; }
    }
}

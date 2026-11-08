namespace TodayDangol.Logic
{
    /// <summary>
    /// v4 장터 (2026-11-08, 사용자 "재료 사고팔기"): 마을 넓히기 2단계(다리·장터)에 열림. 재료를 고정 값으로 사고팖 — 새 재화 없이 코인만.
    /// 남는 재료는 싸게 팔고(바람 들어주기보다 손해), 모자란 재료는 비싸게 삼(밭에서 기르기보다 손해) → 기르기가 기본, 장터는 메우기.
    /// </summary>
    public partial class GameSession
    {
        public bool MarketOpen => TownEnabled && Config.town.market != null && Config.town.market.items.Count > 0 && TownStage >= Config.town.market.stage;

        public MarketItem MarketItem(string ingredient) => Config.town.market?.items.Find(x => x.ingredient == ingredient);

        public bool CanMarketBuy(string ingredient) { var m = MarketItem(ingredient); return MarketOpen && m != null && m.buy > 0 && Coins >= m.buy; }
        public bool CanMarketSell(string ingredient) { var m = MarketItem(ingredient); return MarketOpen && m != null && m.sell > 0 && Ingredient(ingredient) > 0; }

        /// <summary>재료 하나를 삼 (코인 −buy, 재료 +1).</summary>
        public bool MarketBuy(string ingredient)
        {
            if (!CanMarketBuy(ingredient)) return false;
            Coins -= MarketItem(ingredient).buy;
            _ingredients[ingredient] = Ingredient(ingredient) + 1;
            Metrics.marketBought++;
            return true;
        }

        /// <summary>재료 하나를 팖 (재료 −1, 코인 +sell).</summary>
        public bool MarketSell(string ingredient)
        {
            if (!CanMarketSell(ingredient)) return false;
            int got = MarketItem(ingredient).sell;
            _ingredients[ingredient] = Ingredient(ingredient) - 1;
            Coins += got;
            Metrics.coinsEarned += got;
            Metrics.marketSold++;
            return true;
        }
    }
}

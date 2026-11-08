using System;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v5 영업(Shift)과 세션 사이 (2026-11-08): 손님 고르기·결제(하트·호감도·재화·소문)·코인 받기는 세션 규칙을 그대로 씀.
    /// config.shift.enabled면 v3 손님 입장·주문표는 안 돌고(Tick) 영업이 카페를 맡음.
    /// </summary>
    public partial class GameSession
    {
        private Shift _shift;
        public bool ShiftMode => Config.shift != null && Config.shift.enabled;
        public Shift Shift => _shift ?? (_shift = new Shift(this, _rng));

        /// <summary>올 손님 하나 (잠기지 않고, 지금 카페에 없는 손님 중 테마 가중치로).</summary>
        public GuestDef PickShiftGuest(Func<string, bool> present)
        {
            var candidates = Db.Guests.FindAll(g => IsGuestUnlocked(g) && !present(g.id));
            return candidates.Count == 0 ? null : PickWeighted(candidates);
        }

        /// <summary>서빙 = 결제: 코인(기구 레벨 배율 + 분위기 팁 + 연속 팁)과 하트(기본 + 좋아하는 자리). 코인은 테이블에 남겨 치울 때 받음.</summary>
        public (int coins, int hearts) SettleShiftServe(GuestDef guest, MenuDef menu, bool favorite, float comboTip, Cell seat)
        {
            int price = menu != null ? menu.price : 0;
            int coins = Economy.CoinsForServing(price, PriceMultiplierFor(menu), false, 0f, AtmosphereTip + comboTip);
            Metrics.guestsServed++;
            if (menu != null && menu.StepCount > 1 && Metrics.firstRecipeAt < 0) Metrics.firstRecipeAt = PlaySeconds;
            var v = new Visit { Id = _nextId++, Guest = guest, Menu = menu, Seat = seat, FavoriteNearby = favorite };
            var pay = new Payment { Seat = seat, GuestId = guest.id, Coins = 0, Remaining = PaymentSeconds };
            GiveAffection(v, pay);
            Payments.Add(pay);
            return (coins, pay.Hearts);
        }

        /// <summary>치우며 코인 받기 (화면은 그 좌석 위에 코인 풍선).</summary>
        public void CollectShiftCoins(int coins, Cell seat)
        {
            if (coins <= 0) return;
            Coins += coins;
            Metrics.coinsEarned += coins;
            Payments.Add(new Payment { Seat = seat, Coins = coins, Remaining = PaymentSeconds, Dish = true });
        }
    }
}

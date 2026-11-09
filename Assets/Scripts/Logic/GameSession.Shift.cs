using System;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v6 영업(Shift)과 세션 사이 (2026-11-09, v5 2026-11-08): 손님 고르기·결제(하트·호감도·재화·소문)·코인 받기는 세션 규칙을 그대로 씀.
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

        /// <summary>
        /// 서빙 = 결제 (v6: 바로 받음 — 그릇 치울 때 받던 v5와 다름). 코인 = 가격(기구 레벨 배율 + 분위기) + 팁(Shift가 계산).
        /// 하트 = 기본 + 좋아하는 자리 (호감도 규칙 그대로).
        /// </summary>
        public (int coins, int hearts) SettleShiftServe(GuestDef guest, MenuDef menu, bool favorite, int tip, Cell seat)
        {
            int price = menu != null ? menu.price : 0;
            int coins = Economy.CoinsForServing(price, PriceMultiplierFor(menu), false, 0f, AtmosphereTip) + Math.Max(0, tip);
            Metrics.guestsServed++;
            Metrics.coinsEarned += coins;
            Coins += coins;
            var v = new Visit { Id = _nextId++, Guest = guest, Menu = menu, Seat = seat, FavoriteNearby = favorite };
            var pay = new Payment { Seat = seat, GuestId = guest.id, Coins = coins, Fast = tip > 0, Remaining = PaymentSeconds };
            GiveAffection(v, pay);
            pay.Tokens = 0;    // v6: 테마 재화 없음 (풍선에 안 띄움)
            Payments.Add(pay);
            return (coins, pay.Hearts);
        }
    }
}

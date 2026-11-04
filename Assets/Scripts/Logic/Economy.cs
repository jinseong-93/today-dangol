using System;

namespace TodayDangol.Logic
{
    public static class Economy
    {
        /// <summary>결제 코인 = 메뉴 가격 × 가격 배율 × (1 + 빠른 서빙 팁 비율). 반올림.</summary>
        public static int CoinsForServing(int menuPrice, float priceMultiplier, bool fastServe, float fastTipRate)
        {
            double v = menuPrice * (double)priceMultiplier * (1.0 + (fastServe ? fastTipRate : 0.0));
            return (int)Math.Round(v, MidpointRounding.AwayFromZero);
        }
    }

    public static class OfflineIncome
    {
        /// <summary>
        /// 오프라인 수익 = 경과 시간(상한) × 온라인 분당 코인 × 효율. 자동화 전에는 0 (기획 규칙).
        /// 자동화(직원)는 v3-M4에서 생긴다.
        /// </summary>
        public static int Calculate(double elapsedSeconds, bool automated, double onlineCoinsPerMinute, OfflineConfig cfg)
        {
            if (elapsedSeconds <= 0 || onlineCoinsPerMinute <= 0) return 0;
            if (cfg.requiresAutomation && !automated) return 0;
            double capped = Math.Min(elapsedSeconds, cfg.capHours * 3600.0);
            return (int)Math.Floor(onlineCoinsPerMinute * cfg.efficiency * capped / 60.0);
        }
    }
}

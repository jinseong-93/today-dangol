using System;

namespace TodayDangol.Logic
{
    public static class Economy
    {
        /// <summary>결제 코인 = 메뉴 가격 × 가격 배율 × (1 + 빠른 서빙 팁 + 분위기 팁). 반올림.</summary>
        public static int CoinsForServing(int menuPrice, float priceMultiplier, bool fastServe, float fastTipRate, float atmosphereTip = 0f)
        {
            double v = menuPrice * (double)priceMultiplier * (1.0 + (fastServe ? fastTipRate : 0.0) + atmosphereTip);
            return (int)Math.Round(v, MidpointRounding.AwayFromZero);
        }

        /// <summary>도착 간격 = 하한 + (기본 − 하한) × half / (half + 분위기). 분위기 0이면 기본, 무한히 높으면 하한.</summary>
        public static float ArrivalInterval(float baseSeconds, int atmosphere, AtmosphereConfig cfg)
        {
            float a = Math.Max(0, atmosphere);
            float span = Math.Max(0f, baseSeconds - cfg.minIntervalSeconds);
            return cfg.minIntervalSeconds + span * cfg.intervalHalfPoints / (cfg.intervalHalfPoints + a);
        }

        /// <summary>
        /// 좌석이 많을수록 손님이 더 자주 옴 (v3-M4): 배율 = (기준 좌석 / 좌석 수)^지수, 기준보다 적으면 1.
        /// 좌석을 늘려도 손님 수가 그대로였던 문제(30분 시뮬: 17석 중 6석만 참)를 고침.
        /// </summary>
        public static float SeatFactor(int seats, SeatScalingConfig cfg)
        {
            if (cfg == null || cfg.refSeats <= 0 || seats <= cfg.refSeats) return 1f;
            return (float)Math.Pow(cfg.refSeats / (double)seats, cfg.exponent);
        }

        /// <summary>분위기 팁 비율 = 최대 × 분위기 / (half + 분위기).</summary>
        public static float AtmosphereTip(int atmosphere, AtmosphereConfig cfg)
        {
            float a = Math.Max(0, atmosphere);
            return cfg.maxTip * a / (cfg.tipHalfPoints + a);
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

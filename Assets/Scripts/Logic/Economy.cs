using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    public static class Economy
    {
        /// <summary>코인 = 메뉴 가격 × 가격 배율 × (1 + 보너스 × 충족 수). 반올림.</summary>
        public static int CoinsForServing(int menuPrice, float priceMultiplier, int matchCount, float tipBonusPerMatch)
        {
            double v = menuPrice * (double)priceMultiplier * (1.0 + tipBonusPerMatch * matchCount);
            return (int)Math.Round(v, MidpointRounding.AwayFromZero);
        }

        /// <summary>자리 처리량(명/분) = 자리 수 × 60 / (식사 + 도착 간격).</summary>
        public static double SeatThroughputPerMinute(int seatCount, float eatSeconds, float arrivalDelaySeconds)
        {
            double cycle = eatSeconds + arrivalDelaySeconds;
            return cycle <= 0 ? 0 : seatCount * 60.0 / cycle;
        }

        /// <summary>자동 처리량(개/분). 자동화가 없으면 0.</summary>
        public static double AutoThroughputPerMinute(float autoCraftSeconds) =>
            autoCraftSeconds > 0 ? 60.0 / autoCraftSeconds : 0;
    }

    /// <summary>도구 업그레이드 표 (Lv0 = 자동화 없음).</summary>
    public class UpgradeTable
    {
        private readonly List<UpgradeLevel> _levels;

        public UpgradeTable(List<UpgradeLevel> levels)
        {
            _levels = new List<UpgradeLevel>(levels);
            _levels.Sort((a, b) => a.level.CompareTo(b.level));
        }

        public int MaxLevel => _levels.Count == 0 ? 0 : _levels[_levels.Count - 1].level;

        public UpgradeLevel Get(int level)
        {
            foreach (var l in _levels)
            {
                if (l.level == level) return l;
            }
            return null;
        }

        public float PriceMultiplier(int level) => Get(level)?.priceMultiplier ?? 1f;
        public float AutoCraftSeconds(int level) => Get(level)?.autoCraftSeconds ?? 0f;
        public bool IsAutomated(int level) => AutoCraftSeconds(level) > 0;

        /// <summary>다음 레벨 비용. 최고 레벨이면 -1.</summary>
        public int NextCost(int level)
        {
            var next = Get(level + 1);
            return next == null ? -1 : next.cost;
        }
    }

    public static class OfflineIncome
    {
        /// <summary>
        /// 오프라인 수익 = 경과 시간(상한) × min(자리 처리량, 자동 처리량) × 손님당 평균 코인 × 효율.
        /// 자동화 전에는 0. (경제 모델 엑셀의 오프라인 식과 같음)
        /// </summary>
        public static int Calculate(double elapsedSeconds, int seatCount, GameConfig config,
            float autoCraftSeconds, double avgCoinsPerGuest)
        {
            if (elapsedSeconds <= 0 || avgCoinsPerGuest <= 0) return 0;
            if (config.offline.requiresAutomation && autoCraftSeconds <= 0) return 0;

            double capped = Math.Min(elapsedSeconds, config.offline.capHours * 3600.0);
            double seat = Economy.SeatThroughputPerMinute(seatCount, config.guest.eatSeconds, config.guest.arrivalDelaySeconds);
            double auto = Economy.AutoThroughputPerMinute(autoCraftSeconds);
            double perMinute = Math.Min(seat, auto) * avgCoinsPerGuest * config.offline.efficiency;
            return (int)Math.Floor(perMinute * capped / 60.0);
        }
    }

    public static class ExpansionRule
    {
        public static bool CanExpand(bool alreadyExpanded, int coins, int regulars, int cost, int requiredRegulars) =>
            !alreadyExpanded && coins >= cost && regulars >= requiredRegulars;
    }
}

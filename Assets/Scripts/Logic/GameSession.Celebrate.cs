using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v4 단골 축하 (2026-11-08, 사용자 "축하 가구·사장님 모자"): 마지막 가구 묶음(소문 5700, 13일째쯤) 뒤에도 소문 막대가 비지 않게.
    /// config.town.celebrations 순서대로 소문이 차면 사장님 모자 하나씩(바로 씀), 목록이 끝나면 celebrationEvery마다 테마 재화 선물.
    /// 모자는 소문에서 계산(저장 안 함), 재화 선물은 준 횟수(celebrationsDone)를 저장해 한 번씩만. 새 재화 없음.
    /// </summary>
    public partial class GameSession
    {
        private int _celebrationsDone;

        /// <summary>사장님이 쓰고 있는 모자 id ("" = 없음). 화면은 이 이름의 모자 그림을 씀.</summary>
        public string OwnerHat { get; private set; } = "";

        private List<CelebrationDef> Celebrations => TownEnabled ? Config.town.celebrations : null;

        /// <summary>i번째 축하에 필요한 소문 (목록 뒤로는 celebrationEvery마다 끝없이).</summary>
        public int CelebrationHearts(int i)
        {
            var list = Celebrations;
            if (list == null || list.Count == 0 || i < 0) return -1;
            var over = ShiftMode ? Config.shift.celebrationHearts : null;      // 영업 모드 소문 속도에 맞춘 값 (없으면 예전 값)
            bool useOver = over != null && over.Count >= list.Count;
            if (i < list.Count) return useOver ? over[i] : list[i].heartsNeeded;
            int every = Math.Max(1, useOver ? Config.shift.celebrationEvery : Config.town.celebrationEvery);
            return (useOver ? over[list.Count - 1] : list[list.Count - 1].heartsNeeded) + (i - list.Count + 1) * every;
        }

        /// <summary>지금 소문으로 받았어야 할 축하 수.</summary>
        public int CelebrationsReached
        {
            get
            {
                var list = Celebrations;
                if (list == null || list.Count == 0) return 0;
                int n = 0;
                while (CelebrationHearts(n) <= Reputation) n++;
                return n;
            }
        }

        /// <summary>다음 축하에 필요한 소문 (소문 막대 목표).</summary>
        public int NextCelebrationHearts => Celebrations == null || Celebrations.Count == 0 ? -1 : CelebrationHearts(CelebrationsReached);

        /// <summary>지금까지 받은 모자 (소문 순서).</summary>
        public List<string> OwnedHats
        {
            get
            {
                var r = new List<string>();
                var list = Celebrations;
                if (list != null) for (int i = 0; i < list.Count; i++) if (!string.IsNullOrEmpty(list[i].hat) && Reputation >= CelebrationHearts(i)) r.Add(list[i].hat);
                return r;
            }
        }

        /// <summary>축하를 받음 (모자 = 축하 정의, 선물 = null + 재화 수).</summary>
        public event Action<CelebrationDef, int> OnCelebration;

        private void CheckCelebrations()
        {
            int reached = CelebrationsReached;
            while (_celebrationsDone < reached)
            {
                int i = _celebrationsDone++;
                var list = Celebrations;
                if (i < list.Count)
                {
                    var c = list[i];
                    if (!string.IsNullOrEmpty(c.hat)) OwnerHat = c.hat;          // 새 모자는 바로 씀
                    OnCelebration?.Invoke(c, 0);
                }
                else
                {
                    if (!UsesTokens)      // 영업 모드는 코인 하나 → 선물도 코인
                    {
                        int coins = Math.Max(0, Config.shift.celebrationCoins);
                        Coins += coins;
                        OnCelebration?.Invoke(null, coins);
                        continue;
                    }
                    int n = Math.Max(0, Config.town.celebrationTokens);
                    foreach (var theme in new[] { "forest", "ocean", "retro" }) { _tokens[theme] = Tokens(theme) + n; Metrics.tokensEarned += n; }
                    OnCelebration?.Invoke(null, n);
                }
            }
        }

        /// <summary>불러올 때: 받은 축하 수·모자를 맞춤. 저장에 없으면(예전 저장) 지금 소문까지 받은 것으로 — 알림·선물 없이.</summary>
        private void LoadCelebrations(SaveData save)
        {
            int reached = CelebrationsReached;
            _celebrationsDone = save != null && save.celebrationsDone > 0 ? Math.Min(save.celebrationsDone, reached) : reached;
            string hat = save?.ownerHat ?? "";
            OwnerHat = hat == "" || OwnedHats.Contains(hat) ? hat : "";
        }

        /// <summary>사장님 모자를 다음 것으로 (없음 → 받은 모자 차례로 → 없음). 반환 = 바뀐 모자 id ("" = 없음).</summary>
        public string CycleOwnerHat()
        {
            var hats = OwnedHats;
            if (hats.Count == 0) { OwnerHat = ""; return ""; }
            int i = hats.IndexOf(OwnerHat);
            OwnerHat = i < 0 ? hats[0] : i + 1 < hats.Count ? hats[i + 1] : "";
            return OwnerHat;
        }
    }
}

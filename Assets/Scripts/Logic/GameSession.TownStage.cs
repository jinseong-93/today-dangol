using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v4 마을 넓히기 (game-design-v4 10장 5번, 2026-11-07, 사용자 "마을 넓히기부터"):
    /// 소문(누적 하트, Reputation)이 config.town.stages[i].heartsNeeded가 되면 마을이 한 단계 넓어짐.
    /// 단계 = 저장하지 않고 소문에서 계산(소문이 줄지 않으니 한 번 열린 땅은 그대로).
    /// 열리면: 손님 자리 수(spots)가 늘고, 그 단계 밭 칸(TownBedDef.stage)을 심을 수 있음. 그림은 화면이 단계별 배경으로 바꿈.
    /// </summary>
    public partial class GameSession
    {
        /// <summary>지금 마을 단계 (stages가 없으면 0).</summary>
        public int TownStage
        {
            get
            {
                var st = Config.town?.stages;
                if (st == null || st.Count == 0) return 0;
                int rep = Reputation, stage = 0;
                for (int i = 1; i < st.Count; i++) if (rep >= st[i].heartsNeeded) stage = i;
                return stage;
            }
        }

        public int TownStageCount => Config.town?.stages != null && Config.town.stages.Count > 0 ? Config.town.stages.Count : 1;

        public TownStageDef TownStageDef(int i)
        {
            var st = Config.town?.stages;
            return st != null && i >= 0 && i < st.Count ? st[i] : null;
        }

        /// <summary>지금 열린 손님 자리 수 (단계가 없으면 town.spots 전부).</summary>
        public int TownSpots
        {
            get
            {
                var d = TownStageDef(TownStage);
                return d != null && d.spots > 0 ? Math.Min(Config.town.spots, d.spots) : Config.town.spots;
            }
        }

        /// <summary>밭 칸 i가 지금 열렸는지 (그 칸 단계 ≤ 마을 단계).</summary>
        public bool TownBedOpen(int i) => TownBed(i) != null && TownBed(i).stage <= TownStage;

        /// <summary>다음 마을 단계에 필요한 소문 (마지막이면 -1).</summary>
        public int ReputationForNextTownStage
        {
            get { int s = TownStage; var d = TownStageDef(s + 1); return d != null ? d.heartsNeeded : -1; }
        }

        /// <summary>
        /// 소문 막대의 다음 목표: 마을이 켜져 있으면 손님 무리·마을 넓히기 중 가까운 것 (둘 다 소문으로 열리니 한 막대로).
        /// 반환 = (지난 목표, 다음 목표 — 없으면 -1).
        /// </summary>
        public (int from, int next) ReputationGoal
        {
            get
            {
                var goals = new List<int>();
                foreach (var h in Config.guestStages.heartsNeeded) goals.Add(h);
                if (TownEnabled && !ShiftMode && Config.town.stages != null) foreach (var d in Config.town.stages) goals.Add(d.heartsNeeded);   // 영업 모드는 마을 넓히기가 숨겨져 있음
                if (TownEnabled && Config.town.furnitureTiers != null) foreach (var t in Config.town.furnitureTiers) goals.Add(TierHearts(t));   // 새 가구 묶음도 목표
                if (ShiftMode) foreach (var m in Config.shift.menus) if (!m.IsSpecial && m.unlockHearts > 0) goals.Add(m.unlockHearts);   // 새 메뉴도 목표
                // 단골 축하(2026-11-08): 지난 축하 하나 + 다음 축하 — 목록 뒤로도 끝없이 이어져 막대가 비지 않음
                int nc = NextCelebrationHearts;
                if (nc > 0) { goals.Add(nc); int reached = CelebrationsReached; if (reached > 0) goals.Add(CelebrationHearts(reached - 1)); }
                goals.Sort();
                int rep = Reputation, from = 0, next = -1;
                foreach (var g in goals)
                {
                    if (g <= rep) from = Math.Max(from, g);
                    else { next = g; break; }
                }
                return (from, next);
            }
        }

        /// <summary>마을이 넓어졌을 때 (새 단계, 새로 열린 밭 칸 수).</summary>
        public event Action<int, int> OnTownStageUp;

        private int _townStageSeen = -1;

        /// <summary>하트가 늘 때마다(CheckGuestStage에서) — 단계가 오르면 한 번 알림. 불러온 직후엔 알림 없이 맞춤.</summary>
        private void CheckTownStage()
        {
            if (!TownEnabled) return;
            int now = TownStage;
            if (ShiftMode) { _townStageSeen = now; return; }       // 영업 모드는 마을이 숨겨져 있어 '마을이 넓어졌어요' 알림을 안 냄
            if (_townStageSeen < 0) { _townStageSeen = now; return; }
            if (now <= _townStageSeen) return;
            int beds = 0;
            for (int i = 0; i < TownBedCount; i++) { int bs = TownBed(i).stage; if (bs > _townStageSeen && bs <= now) beds++; }
            _townStageSeen = now;
            OnTownStageUp?.Invoke(now, beds);
        }

        // ------------------------------------------------------------------ 소문으로 들어오는 가구 묶음 (2026-11-07)

        /// <summary>마을이 켜져 있고 이 가구가 아직 안 열린 묶음에 들어 있는지.</summary>
        public bool LockedByTier(string furnitureId)
        {
            if (!TownEnabled || Config.town.furnitureTiers == null) return false;
            foreach (var t in Config.town.furnitureTiers)
                if (t.items != null && t.items.Contains(furnitureId) && Reputation < TierHearts(t)) return true;
            return false;
        }

        /// <summary>이 가구 묶음이 열리는 소문. 영업 모드는 config.shift.tierHearts(영업 모드 소문 속도에 맞춘 값)가 있으면 그것.</summary>
        public int TierHearts(FurnitureTierDef t)
        {
            int i = Config.town.furnitureTiers.IndexOf(t);
            var over = ShiftMode ? Config.shift.tierHearts : null;
            return over != null && i >= 0 && i < over.Count ? over[i] : t.heartsNeeded;
        }

        /// <summary>새 가구 묶음이 열렸을 때 (묶음).</summary>
        public event Action<FurnitureTierDef> OnFurnitureTier;
        private HashSet<FurnitureTierDef> _tiersOpen;      // null = 아직 안 맞춤 (불러온 직후엔 알림 없이 맞춤)

        private void CheckFurnitureTiers()
        {
            if (!TownEnabled || Config.town.furnitureTiers == null) return;
            bool first = _tiersOpen == null;
            if (first) _tiersOpen = new HashSet<FurnitureTierDef>();
            foreach (var t in Config.town.furnitureTiers)
                if (Reputation >= TierHearts(t) && _tiersOpen.Add(t) && !first) OnFurnitureTier?.Invoke(t);
        }

        /// <summary>디버그: 소문을 다음 마을 단계까지 채움 (첫 무리 손님에게 하트로 — 소문은 하트 합이라).</summary>
        public bool DebugNextTownStage()
        {
            int need = ReputationForNextTownStage;
            if (need < 0) return false;
            int gap = need - Reputation;
            var g = Db.Guests.Find(x => IsGuestUnlocked(x));
            if (g == null || gap <= 0) return false;
            AddHearts(g.id, gap);
            return true;
        }
    }
}

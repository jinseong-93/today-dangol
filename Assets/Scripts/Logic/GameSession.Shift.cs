using System;
using System.Collections.Generic;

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
        /// 영업 메뉴 값 배율: 음료는 머신 레벨, 음식은 오븐 레벨 (레벨당 stationUpgrade.priceBonusPerLevel).
        /// 메뉴 데이터의 기구(홍차·과일차 = 주전자)가 아니라 영업의 두 기구로 — 주전자는 영업에 없어 그 메뉴만 값이 안 올랐음 (2026-11-11).
        /// </summary>
        public float ShiftPriceMultiplier(MenuDef menu)
        {
            if (menu == null) return 1f;
            var rule = Config.shift.menus.Find(m => m.id == menu.id);
            if (rule == null) return PriceMultiplierFor(menu);
            string st = rule.pour ? Config.shift.machineStation : Config.shift.kitchenStation;
            return 1f + Config.stationUpgrade.priceBonusPerLevel * Math.Max(0, StationLevel(st) - 1);
        }

        // ---- 영업 사이 안내 (2026-11-13 사용자 "게임이 불친절하다는 평이 있어")
        // 영업 중에는 '지금 할 일'이 있는데, 영업 사이에는 코인으로 뭘 하면 좋은지 · 소문이 차면 뭐가 열리는지를 한 번도 안 알려 줬음.

        // 처음 겪을 때 한 번만 뜨는 설명 (빨간 손님 · 콤보 · 두 손 · 특별 메뉴 · 직원 · 그냥 간 손님). 저장됨 — 다시 켜도 또 안 뜸.
        private readonly HashSet<string> _tipsSeen = new HashSet<string>();
        public bool TipSeen(string key) => _tipsSeen.Contains(key);
        /// <summary>봤다고 적음. 처음이면 true.</summary>
        public bool MarkTip(string key) => !string.IsNullOrEmpty(key) && _tipsSeen.Add(key);

        /// <summary>안내 한 줄: 문구 키 + 끼워 넣을 이름의 문구 키 (없으면 null).</summary>
        public class ShiftHintInfo { public string Key; public string ArgKey; public long Num = -1; }

        /// <summary>
        /// 영업 사이에 지금 하면 좋은 일 하나 (없으면 null). 순서 = 봇으로 잰 '권하는 순서':
        /// 다 익은 밭 거두기 → 테이블 세트(자리 hintSeats까지) → 직원(싼 것부터, 바리스타 보조는 넓힌 뒤) → 넓히기(직원 둘 뒤) → 빈 밭에 심기 → 기구 레벨.
        /// 살 수 있을 때만 말함 — 코인이 모자란 걸 재촉하지 않음.
        /// </summary>
        /// <summary>이 테이블 세트를 놓을 칸이 하나라도 있나 (없으면 '사세요'를 권하지 않음 — 사도 못 놓음).</summary>
        private bool CanPlaceAnywhere(FurnitureDef set) => SetPlaceCells(set, Layout, 1).Count > 0;

        /// <summary>이 테이블 세트를 통째로 놓을 수 있는 칸들 (긴 테이블 왼쪽 칸). limit개를 찾으면 멈춤.
        /// 의자·옆 테이블 목록은 한 번만 만듦 (2026-11-17 검토: 세트를 든 동안 칸마다 새 목록을 만들었음).</summary>
        public List<Cell> SetPlaceCells(FurnitureDef set, CafeLayout L = null, int limit = int.MaxValue)
        {
            L = L ?? EditLayout;
            var list = new List<Cell>();
            if (set == null || !set.IsTableSet) return list;
            var seats = SeatsOf(set); var extras = ExtrasOf(set);
            for (int y = 0; y < L.Height && list.Count < limit; y++)
                for (int x = 0; x < L.Width && list.Count < limit; x++)
                    if (L.CanPlaceSet(new Cell(x, y), seats, extras)) list.Add(new Cell(x, y));
            return list;
        }

        public ShiftHintInfo ShiftHint()
        {
            if (!ShiftMode || Shift.IsOpen) return null;
            var sc = Config.shift;
            if (AnyHarvestable) return new ShiftHintInfo { Key = "hint.harvest" };
            // 산 세트가 보관함에 있으면 또 사라고 하지 않고 놓으라고 (2026-11-17 코드 검토: 산 뒤에도 '사면 자리가 늘어요'가 계속 떴음)
            // 자리가 모자랄 때만 · 놓을 칸이 있을 때만 (2026-11-17 검토: 일부러 넣어 둔 세트나 놓을 데 없는 세트면 이 안내가 끝없이 떠 다른 안내를 가렸음)
            int wantSeats = sc.hintSeats + sc.hintSeatsPerFloor * FloorLevel;
            if (SeatCount < wantSeats)
            {
                var held = Inventory.Find(id => { var f = Db.GetFurniture(id); return f != null && f.IsTableSet && CanPlaceAnywhere(f); });
                if (held != null) return new ShiftHintInfo { Key = "hint.place_set", ArgKey = Db.GetFurniture(held).nameKey };
            }
            var set = Db.GetFurniture(sc.hintSet);
            if (set != null && SeatCount < wantSeats && Coins >= PriceOf(set) && CanPlaceAnywhere(set)) return new ShiftHintInfo { Key = "hint.buy_set", ArgKey = set.nameKey };
            int hired = 0;
            foreach (var d in sc.staff) if (StaffLevel(d.id) > 0) hired++;
            StaffDef pick = null; ShiftStaffDef pickShift = null;
            foreach (var d in sc.staff)
            {
                var def = StaffDefOf(d.id);
                if (def == null || StaffLevel(d.id) > 0 || !CanHire(def)) continue;
                if (d.job == "pour" && FloorLevel < 1) continue;                       // 바리스타 보조는 넓혀서 바빠진 뒤에
                if (pick == null || def.hireCost < pick.hireCost) { pick = def; pickShift = d; }
            }
            if (pick != null) return new ShiftHintInfo { Key = "hint.hire", ArgKey = !string.IsNullOrEmpty(pickShift.nameKey) ? pickShift.nameKey : pick.nameKey };
            if (hired >= 2 && NextExpandCost >= 0 && Coins >= NextExpandCost) return new ShiftHintInfo { Key = "hint.expand" };
            for (int i = 0; i < ShiftPlots.Count; i++)
                if (ShiftPlots[i].Crop == null && sc.crops.Exists(c => Coins >= c.seedCost)) return new ShiftHintInfo { Key = "hint.plant" };
            // 기구 · 직원 레벨 중 가장 싼 것 (2026-11-17 '안내만 따르는 봇': 직원 레벨은 안내에 없어 코인이 5,000 넘게 쌓였음)
            // 넓히기가 남았으면 가진 코인의 절반까지만 권함 — 작은 것에 다 쓰면 넓히기(5,000)에 못 감 (봇 SpendBetween과 같은 규칙)
            long spend = NextExpandCost >= 0 ? Coins / 2 : Coins;
            ShiftHintInfo best = null; int bestCost = int.MaxValue;
            foreach (var id in new[] { sc.machineStation, sc.kitchenStation })
            {
                int cost = StationUpgradeCost(id);
                var st = Db.GetStation(id);
                if (st != null && cost >= 0 && spend >= cost && cost < bestCost) { bestCost = cost; best = new ShiftHintInfo { Key = "hint.station", ArgKey = st.nameKey }; }
            }
            foreach (var d in sc.staff)
            {
                var def = StaffDefOf(d.id);
                int cost = StaffUpgradeCost(d.id);
                if (def != null && cost >= 0 && spend >= cost && cost < bestCost)
                { bestCost = cost; best = new ShiftHintInfo { Key = "hint.staff_up", ArgKey = !string.IsNullOrEmpty(d.nameKey) ? d.nameKey : def.nameKey }; }
            }
            if (best != null) return best;
            // 살 게 없고 넓히기를 모으는 중이면 얼마 남았는지 (2026-11-17 '안내만 따르는 봇': 모으는 판엔 안내가 없어 왜 아무것도 안 권하는지 몰랐음)
            if (hired >= 2 && NextExpandCost > Coins) return new ShiftHintInfo { Key = "hint.save_expand", Num = NextExpandCost - Coins };
            return null;
        }

        /// <summary>소문이 다음에 여는 것: (필요한 소문, 이름 문구 키). 영업 모드에서 열리는 것만 — 새 메뉴 · 손님 무리 · 가구 묶음 · 모자·선물. 없으면 hearts = -1.</summary>
        public (int hearts, string nameKey) NextReputationReward()
        {
            int best = -1; string key = null;
            void Try(int h, string k) { if (h > Reputation && (best < 0 || h < best)) { best = h; key = k; } }
            foreach (var h in Config.guestStages.heartsNeeded) Try(h, "rep.guests");
            if (ShiftMode) foreach (var m in Config.shift.menus) if (!m.IsSpecial && m.unlockHearts > 0) Try(m.unlockHearts, Db.Menus.Find(x => x.id == m.id)?.nameKey);
            if (TownEnabled && Config.town.furnitureTiers != null) foreach (var t in Config.town.furnitureTiers) Try(TierHearts(t), t.nameKey);
            int nc = NextCelebrationHearts;
            if (nc > 0)
            {
                int i = CelebrationsReached; var list = Config.town.celebrations;
                Try(nc, list != null && i < list.Count && !string.IsNullOrEmpty(list[i].hat) ? list[i].nameKey : "rep.gift");
            }
            return (best, key);
        }

        // ---- 새 메뉴 해금 (소문으로, 2026-11-11): 2주 봇에서 5일째 뒤로 영업이 같은 판이었음 → 주문 종류가 늘어 영업이 달라지게

        /// <summary>새 메뉴가 메뉴판에 오름.</summary>
        public event Action<MenuDef> OnShiftMenuUnlocked;
        private HashSet<string> _shiftMenusOpen;      // null = 아직 안 맞춤 (불러온 직후엔 알림 없이 맞춤)

        private void CheckShiftMenus()
        {
            if (!ShiftMode) return;
            bool first = _shiftMenusOpen == null;
            if (first) _shiftMenusOpen = new HashSet<string>();
            foreach (var m in Config.shift.menus)
            {
                if (m.IsSpecial || Reputation < m.unlockHearts || !_shiftMenusOpen.Add(m.id) || first || m.unlockHearts <= 0) continue;
                var def = Db.Menus.Find(x => x.id == m.id);
                if (def != null) OnShiftMenuUnlocked?.Invoke(def);
            }
        }

        /// <summary>
        /// 서빙 = 결제 (v6: 바로 받음 — 그릇 치울 때 받던 v5와 다름). 코인 = 가격(기구 레벨 배율 + 분위기) + 팁(Shift가 계산).
        /// 하트 = 기본 + 좋아하는 자리 (호감도 규칙 그대로).
        /// </summary>
        public (int coins, int hearts) SettleShiftServe(GuestDef guest, MenuDef menu, bool favorite, int tip, Cell seat)
        {
            int price = menu != null ? menu.price : 0;
            int coins = Economy.CoinsForServing(price, ShiftPriceMultiplier(menu), false, 0f, AtmosphereTip) + Math.Max(0, tip);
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

using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>v6 정원 밭 하나. Crop == null이면 빈 밭.</summary>
    public class ShiftPlot
    {
        public string Crop;
        public int Grown;
        /// <summary>이미 거둔 수 (창고가 차서 일부만 거두면 나머지는 밭에 남음, 2026-11-17).</summary>
        public int Taken;
    }

    /// <summary>
    /// v6 정원 · 재료 · 오늘의 특별 메뉴 (2026-11-09, 사용자 "1, 2 같이 진행하는 건? 그래야 게임성이 있을 것 같은데").
    /// 순환: 영업과 영업 사이에 밭에 심음(코인) → 영업 판 수로 자람 → 수확해 재료(최대 ingredientCap) → 메뉴판의 '오늘의 특별 메뉴'로 냄(주문 하나에 재료 하나).
    /// 실제 시간으로 안 자람 — 기다리게 하는 장치 없이, 영업을 하면 자람. 재료 창고는 v3 텃밭과 같은 _ingredients(저장됨).
    /// 영업 중에는 심고 거두지 않음 (사장님 일은 나르기 + 음료 두 가지로).
    /// </summary>
    public partial class GameSession
    {
        public readonly List<ShiftPlot> ShiftPlots = new List<ShiftPlot>();
        /// <summary>오늘의 특별 메뉴 (메뉴 id, null = 없음). 영업 전에 고름.</summary>
        public string TodaySpecial { get; private set; }
        /// <summary>사장님이 특별 메뉴를 '없음'으로 골랐는지 (null이 '안 고름'과 '없음'을 같이 뜻해 거두면 다시 알아서 골랐음, 2026-11-17 검토).</summary>
        private bool _specialOff;
        public int ShiftsPlayed { get; private set; }
        /// <summary>한 판 최고 코인 (2026-11-10 '내 최고 기록 넘기').</summary>
        public int ShiftBestCoins { get; private set; }

        /// <summary>이 판 코인을 기록. 지난 최고를 넘었으면 true (첫 판은 기록만 하고 false).</summary>
        internal bool RecordShiftCoins(int coins)
        {
            bool beat = ShiftBestCoins > 0 && coins > ShiftBestCoins;
            if (coins > ShiftBestCoins) ShiftBestCoins = coins;
            return beat;
        }

        private ShiftConfig SC => Config.shift;

        private void ResetShiftGarden()
        {
            ShiftPlots.Clear();
            for (int i = 0; i < Math.Max(0, SC?.plots ?? 0); i++) ShiftPlots.Add(new ShiftPlot());
            TodaySpecial = null; _specialOff = false;
            ShiftsPlayed = 0;
            ShiftBestCoins = 0;
        }

        private void LoadShiftGarden(SaveData save)
        {
            ResetShiftGarden();
            if (save.shiftPlots != null)
                for (int i = 0; i < save.shiftPlots.Count && i < ShiftPlots.Count; i++)
                {
                    var c = save.shiftPlots[i];
                    if (string.IsNullOrEmpty(c.id) || ShiftCropDef(c.id) == null) continue;
                    ShiftPlots[i].Crop = c.id; ShiftPlots[i].Grown = Math.Max(0, c.n);
                    if (save.shiftPlotTaken != null && i < save.shiftPlotTaken.Count) ShiftPlots[i].Taken = Math.Max(0, save.shiftPlotTaken[i]);
                }
            _specialOff = save.todaySpecial == "-";
            TodaySpecial = string.IsNullOrEmpty(save.todaySpecial) || _specialOff ? null : save.todaySpecial;
            ShiftsPlayed = Math.Max(0, save.shiftsPlayed);
            ShiftBestCoins = Math.Max(0, save.shiftBest);
            // v4 공방·텃밭에서 쌓인 재료(예: 커피콩 148개)는 v6 창고 상한으로 줄임 — 특별 메뉴가 끝없이 나오지 않게
            if (ShiftMode && SC.menus != null)
                foreach (var m in SC.menus)
                    if (m.IsSpecial && Ingredient(m.ingredient) > IngredientCap) _ingredients[m.ingredient] = IngredientCap;
        }

        private void SaveShiftGarden(SaveData s)
        {
            foreach (var p in ShiftPlots) { s.shiftPlots.Add(new CountData { id = p.Crop ?? "", n = p.Grown }); s.shiftPlotTaken.Add(p.Taken); }
            s.todaySpecial = TodaySpecial ?? (_specialOff ? "-" : "");
            s.shiftsPlayed = ShiftsPlayed;
            s.shiftBest = ShiftBestCoins;
            // 영업 중 자동 저장: 아직 못 받은 특별 메뉴 주문의 재료는 돌려준 셈으로 저장 — 앱을 끄면 그 판은 저장 안 되어
            // 재료만 사라졌음 (2026-11-17 검토). 판이 끝나 못 받고 가도 돌려주니 같은 결과.
            if (Shift != null && Shift.IsOpen)
                foreach (var g in Shift.Guests)
                {
                    if (!g.Special || g.State == ShiftGuestState.Eating || g.State == ShiftGuestState.Gone) continue;
                    var ing = SpecialIngredient(g.Menu);
                    if (string.IsNullOrEmpty(ing)) continue;
                    var row = s.ingredients.Find(c => c.id == ing);
                    if (row == null) s.ingredients.Add(row = new CountData { id = ing, n = 0 });
                    row.n++;
                }
        }

        public ShiftCrop ShiftCropDef(string id) => SC?.crops?.Find(c => c.id == id);

        public int IngredientCap => Math.Max(1, SC?.ingredientCap ?? 5);

        private bool ShiftBusy => ShiftMode && Shift.IsOpen;

        public bool IsPlotRipe(int plot)
        {
            if (plot < 0 || plot >= ShiftPlots.Count || ShiftPlots[plot].Crop == null) return false;
            var c = ShiftCropDef(ShiftPlots[plot].Crop);
            return c != null && ShiftPlots[plot].Grown >= Math.Max(1, c.shifts);
        }

        public bool CanPlant(int plot, string crop)
        {
            var c = ShiftCropDef(crop);
            return c != null && !ShiftBusy && plot >= 0 && plot < ShiftPlots.Count && ShiftPlots[plot].Crop == null && Coins >= c.seedCost;
        }

        public bool Plant(int plot, string crop)
        {
            if (!CanPlant(plot, crop)) return false;
            var c = ShiftCropDef(crop);
            Coins -= c.seedCost;
            ShiftPlots[plot].Crop = crop; ShiftPlots[plot].Grown = 0; ShiftPlots[plot].Taken = 0;
            Metrics.cropsPlanted++;
            return true;
        }

        /// <summary>
        /// 다 익은 밭을 지금 거둘 수 있나: 창고에 한 칸이라도 자리가 있어야 함.
        /// A(넘친 건 버림 — 창고가 차 있으면 '+0'에 씨앗 코인만 날림) → B(전부 들어갈 때만 거둠 — 6/9에도 '꽉 찼어요'가 떠 엉뚱했음)
        /// → C(들어가는 만큼만 거두고 나머지는 밭에 남김, 저장됨) (2026-11-17 코드 검토 두 번).
        /// </summary>
        public bool CanHarvest(int plot)
        {
            if (ShiftBusy || !IsPlotRipe(plot)) return false;
            var c = ShiftCropDef(ShiftPlots[plot].Crop);
            return Ingredient(c.ingredient) < IngredientCap;
        }

        /// <summary>밭에 남은 수확 (거두기 전이면 수확량 전부).</summary>
        public int PlotLeft(int plot)
        {
            var p = ShiftPlots[plot];
            var c = p.Crop != null ? ShiftCropDef(p.Crop) : null;
            return c == null ? 0 : Math.Max(0, c.yield - p.Taken);
        }

        /// <summary>다 익은 밭을 거둠 → 재료 (창고에 들어가는 만큼). 다 거두면 밭이 비워짐. 돌려줌 = 거둔 수.</summary>
        public int HarvestPlot(int plot)
        {
            if (!CanHarvest(plot)) return 0;
            var c = ShiftCropDef(ShiftPlots[plot].Crop);
            int have = Ingredient(c.ingredient);
            int add = Math.Min(PlotLeft(plot), IngredientCap - have);
            _ingredients[c.ingredient] = have + add;
            ShiftPlots[plot].Taken += add;
            if (PlotLeft(plot) <= 0) { ShiftPlots[plot].Crop = null; ShiftPlots[plot].Grown = 0; ShiftPlots[plot].Taken = 0; }
            Metrics.cropsHarvested++;
            if (TodaySpecial == null && !_specialOff) TodaySpecial = AvailableSpecials().Find(m => SpecialIngredient(m) == c.ingredient);   // 처음 거두면 알아서 오늘의 특별 메뉴로
            return add;
        }

        /// <summary>지금 거둘 수 있는 밭이 있나 (창고가 찬 재료는 빼고 — '거둬요' 안내가 계속 뜨지 않게).</summary>
        public bool AnyHarvestable { get { for (int i = 0; i < ShiftPlots.Count; i++) if (CanHarvest(i)) return true; return false; } }

        public bool AnyRipe { get { for (int i = 0; i < ShiftPlots.Count; i++) if (IsPlotRipe(i)) return true; return false; } }

        /// <summary>영업 한 판이 끝남 → 심은 밭이 한 판만큼 자람.</summary>
        internal void OnShiftFinished()
        {
            ShiftsPlayed++;
            foreach (var p in ShiftPlots) if (p.Crop != null) p.Grown++;
        }

        public string SpecialIngredient(string menu) => SC?.menus?.Find(m => m.id == menu)?.ingredient;

        /// <summary>재료가 하나 이상 있는 특별 메뉴들.</summary>
        public List<string> AvailableSpecials()
        {
            var list = new List<string>();
            if (SC?.menus == null) return list;
            foreach (var m in SC.menus) if (m.IsSpecial && Db.Menus.Exists(x => x.id == m.id) && Ingredient(m.ingredient) > 0) list.Add(m.id);
            return list;
        }

        /// <summary>특별 메뉴 고르기 (영업 전). null = 없음. 재료가 없는 메뉴는 못 고름.</summary>
        public bool SetTodaySpecial(string menu)
        {
            if (ShiftBusy) return false;
            if (menu == null) { TodaySpecial = null; _specialOff = true; return true; }
            var r = SC?.menus?.Find(m => m.id == menu);
            if (r == null || !r.IsSpecial) return false;
            TodaySpecial = menu; _specialOff = false;
            return true;
        }

        /// <summary>특별 메뉴 주문 하나 = 재료 하나. 없으면 false.</summary>
        internal bool UseSpecialIngredient(string menu)
        {
            var ing = SpecialIngredient(menu);
            if (string.IsNullOrEmpty(ing) || Ingredient(ing) <= 0) return false;
            _ingredients[ing] = Ingredient(ing) - 1;
            Metrics.ingredientsUsed++;
            return true;
        }

        /// <summary>특별 메뉴를 시킨 손님이 못 받고 가면 재료를 돌려줌 (벌점 없음).</summary>
        internal void RefundSpecialIngredient(string menu)
        {
            var ing = SpecialIngredient(menu);
            if (!string.IsNullOrEmpty(ing)) _ingredients[ing] = Ingredient(ing) + 1;
        }
    }
}

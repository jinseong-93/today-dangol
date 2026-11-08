using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>v4 마을 손님 한 명: 마을의 '바람 자리' 하나에 서서 바라는 것(메뉴 또는 재료) 하나를 보여 줌.</summary>
    public class TownVisitor
    {
        public int Id;
        public GuestDef Guest;
        /// <summary>마을 그림의 바람 자리 번호 (0 ~ spots-1). 화면이 자리 좌표를 정함.</summary>
        public int Spot;
        /// <summary>바라는 메뉴 (재료 바람이면 null).</summary>
        public MenuDef WishMenu;
        /// <summary>바라는 재료 id (메뉴 바람이면 null).</summary>
        public string WishIngredient;
        /// <summary>남은 시간 — 0이 되면 그냥 돌아감 (벌점 없음).</summary>
        public float Remaining;
    }

    /// <summary>
    /// v4 마을 (2026-11-06, docs/game-design-v4.md): 손님이 마을에 와서 바람 하나를 보여 주고, 건네면 코인·하트(친구부터 테마 재화).
    /// 메뉴는 주방이 알아서 만들어 둠(메뉴마다 kitchenCap개, 꺼 둔 동안은 멈춤). 재료는 밭·과수원 재료 창고에서.
    /// config.town.enabled=false면 아무것도 안 함 → v3 규칙·테스트·시뮬은 그대로.
    /// </summary>
    public partial class GameSession
    {
        private readonly List<TownVisitor> _town = new List<TownVisitor>();
        private readonly Dictionary<string, int> _kitchen = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _kitchenProgress = new Dictionary<string, float>();
        /// <summary>레시피 재료 하나로 더 만들 수 있는 수 (재료 1개 = recipeServings개). 저장하지 않음.</summary>
        private readonly Dictionary<string, int> _kitchenCredit = new Dictionary<string, int>();
        private float _townTimer;
        /// <summary>마을 밭 칸마다 남은 자람 시간: -1 = 빈 흙, 0 = 다 자람.</summary>
        private float[] _bedLeft = new float[0];

        public bool TownEnabled => Config.town != null && Config.town.enabled;
        /// <summary>v4 마을 손님 흐름(바람·주방·건네기·쉬는 손님). 꺼지면 운영 모드: 손님은 v3처럼 카페로 옴, 마을은 밭·장터만 (2026-11-08).</summary>
        public bool TownGuests => TownEnabled && Config.town.guestsInTown;
        public IReadOnlyList<TownVisitor> TownVisitors => _town;

        /// <summary>건네기 결과 (화면에서 코인·하트를 띄우기 위함). Payments처럼 잠깐 남았다 사라짐.</summary>
        public readonly List<Payment> TownPayments = new List<Payment>();

        public int KitchenStock(string menuId) => menuId != null && _kitchen.TryGetValue(menuId, out var n) ? n : 0;

        /// <summary>주방에서 메뉴 하나 만드는 시간 = 레시피 전체 시간 × kitchenSecondsFactor.</summary>
        public float KitchenSeconds(MenuDef m)
        {
            float t = 0f;
            for (int i = 0; i < m.StepCount; i++) t += m.SecondsAt(i) * StationCookMultiplier(m.StationAt(i));   // 기구 레벨이 오르면 주방이 빨라짐 (v4: 기구 = 메뉴 해금·속도)
            return Math.Max(0.5f, t * Config.town.kitchenSecondsFactor);
        }

        /// <summary>마을 건네기 메뉴 값 배율: 기구 레벨 보너스 × stationPriceBonusScale (v4 = 0), 원두 등급은 그대로.</summary>
        private float TownPriceMultiplier(MenuDef m)
        {
            if (m == null) return 1f;
            float lv = 1f + Config.stationUpgrade.priceBonusPerLevel * Config.town.stationPriceBonusScale * Math.Max(0, StationLevel(m.station) - 1);
            return lv * (m.station == Config.beans.station ? 1f + Config.beans.priceBonusPerGrade * BeanGrade : 1f);
        }

        /// <summary>지금 만들고 있는 메뉴의 진행 0..1 (화면용, 꽉 찼으면 1).</summary>
        public float KitchenProgress01(MenuDef m)
        {
            if (KitchenStock(m.id) >= Config.town.kitchenCap) return 1f;
            return _kitchenProgress.TryGetValue(m.id, out var p) ? Math.Min(1f, p / KitchenSeconds(m)) : 0f;
        }

        /// <summary>재료가 없어 이 메뉴를 만들기 시작하지 못하고 기다리는지 (화면: 주방 줄에 재료 아이콘을 흐리게).</summary>
        public bool KitchenWaitingIngredient(MenuDef m) =>
            m != null && !string.IsNullOrEmpty(m.ingredient) && KitchenStock(m.id) < Config.town.kitchenCap
            && !_kitchenProgress.ContainsKey(m.id) && Ingredient(m.ingredient) <= 0 && !(_kitchenCredit.TryGetValue(m.id, out var c) && c > 0);

        /// <summary>
        /// 손님이 바랄 수 있는 메뉴: 만들어 둔 게 있거나, 재료가 필요 없거나, 재료가 창고에 있거나 마을 밭에서 기를 수 있음
        /// (2026-11-08 레시피 재료: 과수원이 열리기 전 라떼처럼 얻을 길이 없는 메뉴를 바라고 그냥 돌아가는 일 막기 — 재료 바람과 같은 규칙).
        /// </summary>
        public bool MenuObtainable(MenuDef m) =>
            m != null && (KitchenStock(m.id) > 0 || _kitchenProgress.ContainsKey(m.id) || string.IsNullOrEmpty(m.ingredient)
                          || (_kitchenCredit.TryGetValue(m.id, out var c) && c > 0)
                          || Ingredient(m.ingredient) > 0 || CanGrowInTown(m.ingredient));

        public bool CanDeliver(TownVisitor v) =>
            v != null && (v.WishMenu != null ? KitchenStock(v.WishMenu.id) > 0 : Ingredient(v.WishIngredient) > 0);

        private void TickTown(float dt)
        {
            if (!TownEnabled) return;
            var cfg = Config.town;

            GrowTownBeds(dt);
            TickWorkshop(dt);
            if (!TownGuests) return;                         // 운영 모드: 밭·공방만 돌고 마을 손님·주방·쉬는 손님은 없음

            // 주방: 해금된 메뉴마다 꽉 찰 때까지 하나씩 (메뉴끼리 동시에).
            // 레시피 재료(2026-11-08): 재료가 있는 메뉴는 하나 만들기 시작할 때 창고에서 1개 씀 — 없으면 그 메뉴만 기다림(거두기가 건네기로 이어짐).
            foreach (var m in AvailableMenus())
            {
                if (KitchenStock(m.id) >= cfg.kitchenCap) { _kitchenProgress.Remove(m.id); continue; }
                if (!_kitchenProgress.TryGetValue(m.id, out var cur))
                {
                    if (!string.IsNullOrEmpty(m.ingredient))
                    {
                        if (_kitchenCredit.TryGetValue(m.id, out var cr) && cr > 0) _kitchenCredit[m.id] = cr - 1;   // 지난 재료로 하나 더
                        else
                        {
                            if (Ingredient(m.ingredient) <= 0) continue;          // 재료를 기다림
                            _ingredients[m.ingredient] = Ingredient(m.ingredient) - 1;
                            _kitchenCredit[m.id] = Math.Max(1, cfg.recipeServings) - 1;
                            Metrics.ingredientsUsed++;
                        }
                    }
                    cur = 0f;
                }
                float p = cur + dt;
                if (p >= KitchenSeconds(m)) { _kitchen[m.id] = KitchenStock(m.id) + 1; _kitchenProgress.Remove(m.id); }   // 다음 하나는 다시 재료부터
                else _kitchenProgress[m.id] = p;
            }

            TickStay(dt);

            // 손님: 오래 못 받으면 그냥 돌아감
            for (int i = _town.Count - 1; i >= 0; i--)
            {
                _town[i].Remaining -= dt;
                if (_town[i].Remaining <= 0f) { _town.RemoveAt(i); Metrics.guestsLeftUnserved++; }
            }

            // 새 손님: 빈 바람 자리가 있으면 일정 간격으로
            if (_town.Count < TownSpots)                     // 마을 넓히기: 단계마다 자리가 늘어남
            {
                _townTimer += dt;
                if (_townTimer >= cfg.arriveSeconds) { _townTimer = 0f; SpawnTownVisitor(); }
            }
            else _townTimer = 0f;

            for (int i = TownPayments.Count - 1; i >= 0; i--)
            {
                TownPayments[i].Remaining -= dt;
                if (TownPayments[i].Remaining <= 0) TownPayments.RemoveAt(i);
            }
        }

        private void SpawnTownVisitor()
        {
            var cfg = Config.town;
            var candidates = Db.Guests.FindAll(g => IsGuestUnlocked(g) && !IsPresent(g.id) && !_town.Exists(t => t.Guest.id == g.id) && !IsStaying(g.id));
            if (candidates.Count == 0) return;
            var freeSpots = new List<int>();
            for (int i = 0; i < TownSpots; i++) if (!_town.Exists(t => t.Spot == i)) freeSpots.Add(i);
            if (freeSpots.Count == 0) return;

            var v = new TownVisitor
            {
                Id = _nextId++,
                Guest = PickWeighted(candidates),
                Spot = freeSpots[_rng.Next(freeSpots.Count)],
                Remaining = cfg.staySeconds,
            };
            // 재료 바람은 얻을 수 있는 재료만 (2026-11-07 Unity 확인: 얻을 곳이 없는 재료를 바라서 손님 6명 중 4명이 못 받고 돌아감)
            // → 거두기(2026-11-07)를 붙여서 '창고에 있거나 마을 밭에서 기를 수 있는 재료'로 넓힘 (무엇을 길러야 할지 알려 주는 이유).
            var ingredients = Config.garden?.ingredients?.FindAll(x => Ingredient(x.id) > 0 || CanGrowInTown(x.id));
            if (ingredients != null && ingredients.Count > 0 && _rng.NextDouble() < cfg.ingredientWishChance)
                v.WishIngredient = ingredients[_rng.Next(ingredients.Count)].id;
            else
            {
                var menus = AvailableMenus().FindAll(MenuObtainable);
                if (menus.Count == 0) return;
                v.WishMenu = menus[_rng.Next(menus.Count)];
            }
            _town.Add(v);
        }

        /// <summary>바람을 들어줌: 메뉴는 주방에서, 재료는 창고에서 하나 씀 → 코인 + 하트(친구부터 테마 재화). 손님은 고마워하며 떠남.</summary>
        public bool Deliver(TownVisitor v)
        {
            if (!TownGuests || v == null || !_town.Contains(v) || !CanDeliver(v)) return false;
            int coins;
            if (v.WishMenu != null)
            {
                _kitchen[v.WishMenu.id] = KitchenStock(v.WishMenu.id) - 1;
                coins = Economy.CoinsForServing(v.WishMenu.price, TownPriceMultiplier(v.WishMenu), false, 0f, AtmosphereTip);
            }
            else
            {
                _ingredients[v.WishIngredient] = Ingredient(v.WishIngredient) - 1;
                coins = Config.town.ingredientWishCoins;
            }
            Coins += coins;
            Metrics.guestsServed++;
            Metrics.coinsEarned += coins;
            // 하트·테마 재화는 카페 손님과 같은 규칙 (재료 바람은 재료 보너스 하트)
            var visit = new Visit { Guest = v.Guest, Menu = v.WishMenu, Ingredient = v.WishIngredient };
            var pay = new Payment { GuestId = v.Guest.id, Coins = coins, Remaining = PaymentSeconds, Ingredient = v.WishIngredient };
            GiveAffection(visit, pay);
            TownPayments.Add(pay);
            _town.Remove(v);
            return true;
        }

        private void LoadKitchen(List<CountData> saved, List<float> beds = null)
        {
            _kitchen.Clear(); _kitchenProgress.Clear(); _kitchenCredit.Clear(); _town.Clear(); _townTimer = 0f; _craftId = null; _craftLeft = -1f; _stayers.Clear(); _stayTimer = 0f;
            int nb = Config.town?.beds?.Count ?? 0;
            _bedLeft = new float[nb];
            for (int i = 0; i < nb; i++) _bedLeft[i] = beds != null && i < beds.Count ? beds[i] : -1f;
            if (saved == null) return;
            foreach (var c in saved) if (!string.IsNullOrEmpty(c.id) && c.n > 0) _kitchen[c.id] = Math.Min(c.n, Config.town.kitchenCap);
        }

        private void SaveKitchen(List<CountData> into, List<float> beds)
        {
            beds.Clear(); beds.AddRange(_bedLeft);
            foreach (var kv in _kitchen) if (kv.Value > 0) into.Add(new CountData { id = kv.Key, n = kv.Value });
        }

        // ------------------------------------------------------------------ 거두기 (v4 2단계, 2026-11-07)
        // 마을 밭·과수원의 고정 칸: 심기(씨앗 코인) → 작물 growSeconds 뒤 다 자람 → 누르면 수확(재료 +harvestBase) → 빈 흙.
        // 작물 정의는 v3 텃밭 가구(crop·growSeconds)를 그대로 씀. 꺼 둔 동안에도 자람(기획 11장) — 수익이 아니라 시간이 흐르는 것.

        public int TownBedCount => _bedLeft.Length;
        public TownBedDef TownBed(int i) => i >= 0 && i < TownBedCount ? Config.town.beds[i] : null;
        public FurnitureDef TownBedCrop(int i) => Db.GetFurniture(TownBed(i)?.crop);
        public float TownBedLeft(int i) => i >= 0 && i < TownBedCount ? _bedLeft[i] : -1f;
        public bool TownBedRipe(int i) => TownBedCrop(i) != null && TownBedLeft(i) == 0f;

        /// <summary>자람 0..1 (빈 흙 = -1, 다 자람 = 1).</summary>
        public float TownBedProgress01(int i)
        {
            var c = TownBedCrop(i); float left = TownBedLeft(i);
            if (c == null || left < 0f) return -1f;
            return left == 0f ? 1f : 1f - left / Math.Max(1f, c.growSeconds);
        }

        public bool CanGrowInTown(string ingredient)
        {
            for (int i = 0; i < TownBedCount; i++) if (TownBedOpen(i) && TownBedCrop(i)?.crop == ingredient) return true;   // 안 열린 과수원 재료는 바라지 않음
            return false;
        }

        public bool CanPlantTownBed(int i) => TownBedOpen(i) && TownBedCrop(i) != null && TownBedLeft(i) < 0f && Coins >= TownBed(i).seedCoins;

        public bool PlantTownBed(int i)
        {
            if (!TownEnabled || !CanPlantTownBed(i)) return false;
            Coins -= TownBed(i).seedCoins;
            _bedLeft[i] = Math.Max(1f, TownBedCrop(i).growSeconds);
            Metrics.cropsPlanted++;
            return true;
        }

        /// <summary>다 자란 칸을 수확: 재료 +harvestBase, 칸은 빈 흙. 반환 = 얻은 수 (0 = 못 함).</summary>
        public int HarvestTownBed(int i)
        {
            if (!TownEnabled || !TownBedRipe(i)) return 0;
            string id = TownBedCrop(i).crop;
            int n = Math.Max(1, Config.town.harvest > 0 ? Config.town.harvest : Config.garden.harvestBase);
            _ingredients[id] = Ingredient(id) + n;
            _bedLeft[i] = -1f;
            Metrics.cropsHarvested++;
            return n;
        }

        private void GrowTownBeds(float dt)
        {
            for (int i = 0; i < _bedLeft.Length; i++)
                if (_bedLeft[i] > 0f) _bedLeft[i] = Math.Max(0f, _bedLeft[i] - dt);
        }

        /// <summary>꺼 둔 시간만큼 마을 밭이 자람 (주방은 멈춤, 코인 없음 — 기획 11장).</summary>
        public void GrowTownBedsOffline(double seconds)
        {
            if (TownEnabled && seconds > 0) GrowTownBeds((float)Math.Min(seconds, 7 * 24 * 3600.0));
        }

        /// <summary>디버그·테스트: 심어 둔 마을 밭을 다 자라게.</summary>
        public void DebugGrowTownBeds() { for (int i = 0; i < _bedLeft.Length; i++) if (_bedLeft[i] > 0f) _bedLeft[i] = 0f; }

        /// <summary>디버그·테스트: 주방을 꽉 채움.</summary>
        public void DebugFillKitchen() { foreach (var m in AvailableMenus()) _kitchen[m.id] = Config.town.kitchenCap; }

        /// <summary>디버그·테스트: 재료를 더함.</summary>
        public void DebugAddIngredient(string id, int n) { if (!string.IsNullOrEmpty(id)) _ingredients[id] = Math.Max(0, Ingredient(id) + n); }
    }
}

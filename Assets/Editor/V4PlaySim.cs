using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TodayDangol.Game;
using TodayDangol.Logic;

/// <summary>
/// v4 봇 시뮬 (2026-11-07, game-design-v4 10장 6번, 사용자 "전체적으로 시뮬레이션해보고 재화 들어오는 것·쓰는 것이 적절한지"):
/// 실제 규칙(GameSession)으로 '하루 N분 × D일'을 플레이. 하루가 끝나면 남은 시간은 꺼 둔 시간(CalculateOffline → 받기).
/// 손: 행동마다 걸리는 시간(건네기는 사장님이 걸어가니 2.5초 등). 우선순위:
///   공방 받기·놓기 → 수확 → 건네기(비싼 것부터) → 심기 → 머무는 손님 쓰다듬기 → 공방 시작(좋아하는 소품 → 테마 → 상위) → 기구·토핑대·카페 넓히기.
/// 결과: tools/economy/sim/v4_days.csv (하루마다), v4_summary.txt (이정표·들어온 곳·쓴 곳).
/// 봇이 해냈다고 사람에게 쉬운 건 아님 — '할 수 있다' + 돈 흐름 확인용 (CLAUDE.md).
/// 사용 (Unity MCP RunCommand): V4PlaySim.Run(14, 30, 42)
/// </summary>
public static class V4PlaySim
{
    private const float Dt = 0.1f;

    public static string Run(int days = 14, int minutesPerDay = 30, int seed = 42, string outDir = "tools/economy/sim", int[] snapshotDays = null)
    {
        var db = GameDataLoader.Load();
        db.Config.town.guestsInTown = true;                 // v4 마을 손님 흐름을 재는 봇 (2026-11-08 기본이 운영 모드가 됨)
        db.Config.shift.enabled = false;
        var s = new GameSession(db, seed);
        var bot = new Bot(s);
        var rows = new List<string> { Bot.CsvHeader };
        for (int day = 1; day <= days; day++)
        {
            bot.BeginDay();
            for (int step = 0; step < minutesPerDay * 600; step++) { s.Tick(Dt); bot.Step(Dt); }
            rows.Add(bot.DayRow(day));
            // 날짜별 저장 (Unity에서 불러와 화면을 찍으려고, 2026-11-07) — snap_dayN.json = SaveData
            if (snapshotDays != null && Array.IndexOf(snapshotDays, day) >= 0)
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, $"snap_day{day}.json"), UnityEngine.JsonUtility.ToJson(s.ToSaveData(0)));
            }
            if (day < days)
            {
                double off = 24 * 3600 - minutesPerDay * 60;
                int pending = s.CalculateOffline(off);
                bot.Income("offline", s.ClaimOffline(1f));
            }
        }
        Directory.CreateDirectory(outDir);
        File.WriteAllLines(Path.Combine(outDir, "v4_days.csv"), rows, new UTF8Encoding(false));
        var summary = bot.Summary(days, minutesPerDay);
        File.WriteAllText(Path.Combine(outDir, "v4_summary.txt"), summary, new UTF8Encoding(false));
        return summary;
    }

    private class Bot
    {
        private readonly GameSession S;
        private float _busy;                                  // 손이 바쁜 남은 시간
        private double _playMin => S.PlaySeconds / 60.0;
        // 돈 흐름 (전체·오늘)
        private readonly Dictionary<string, long> _in = new Dictionary<string, long>(), _out = new Dictionary<string, long>();
        private readonly Dictionary<string, long> _inDay = new Dictionary<string, long>(), _outDay = new Dictionary<string, long>();
        private readonly Dictionary<string, double> _milestones = new Dictionary<string, double>();
        private int _idleTicks, _freeTicks, _deliveredDay, _menuWishes, _ingWishes, _crafted, _placed, _stayerVisits, _pets, _harvested, _planted;
        private int _leftAtDayStart;
        private readonly HashSet<int> _seenStayers = new HashSet<int>(), _seenVisitors = new HashSet<int>();
        private int _deliverableOnArrive, _arrivals;
        private readonly Dictionary<string, int> _ingUsedCraft = new Dictionary<string, int>(), _ingUsedWish = new Dictionary<string, int>(), _ingGot = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _tokensSpent = new Dictionary<string, int>();
        private readonly List<string> _log = new List<string>();
        private readonly List<(string id, double min)> _craftLog = new List<(string, double)>();

        public Bot(GameSession s) { S = s; }

        public void Income(string k, long n) { if (n <= 0) return; Add(_in, k, n); Add(_inDay, k, n); }
        private void Spend(string k, long n) { if (n <= 0) return; Add(_out, k, n); Add(_outDay, k, n); }
        private static void Add(Dictionary<string, long> d, string k, long n) => d[k] = (d.TryGetValue(k, out var v) ? v : 0) + n;
        private static void Add(Dictionary<string, int> d, string k, int n) => d[k] = (d.TryGetValue(k, out var v) ? v : 0) + n;
        private void Mark(string k) { if (!_milestones.ContainsKey(k)) _milestones[k] = _playMin; }

        public void BeginDay()
        {
            _inDay.Clear(); _outDay.Clear(); _deliveredDay = 0;
            _leftAtDayStart = S.Metrics.guestsLeftUnserved;
        }

        public void Step(float dt)
        {
            // 관찰: 새 손님(올 때 바로 건넬 수 있었나), 새로 쉬러 온 손님, 이정표
            foreach (var v in S.TownVisitors)
                if (_seenVisitors.Add(v.Id))
                {
                    _arrivals++;
                    if (S.CanDeliver(v)) _deliverableOnArrive++;
                    if (v.WishMenu != null) _menuWishes++; else _ingWishes++;
                }
            foreach (var st in S.Stayers) if (_seenStayers.Add(st.Id)) _stayerVisits++;
            if (S.TownStage >= 1) Mark("마을 1단계(과수원)");
            if (S.TownStage >= 2) Mark("마을 2단계(다리·장터)");
            if (S.GuestStage >= 1) Mark("손님 무리 2");
            if (S.GuestStage >= 2) Mark("손님 무리 3");
            if (S.FriendCount >= 1) Mark("첫 친구");
            if (S.Db.Guests.Any(g => S.AffectionLevel(g.id) >= 3)) Mark("첫 단짝");
            foreach (var t in S.Config.town.furnitureTiers)
                if (t.items.Count > 0 && !S.LockedByTier(t.items[0])) Mark("새 가구 " + t.nameKey.Replace("tier.", ""));

            _busy -= dt;
            if (_busy > 0f) return;
            _freeTicks++;
            if (!Act()) _idleTicks++;
        }

        private bool Do(float seconds) { _busy = seconds; return true; }

        private bool Act()
        {
            // 1) 공방 받기 → 바로 놓기
            if (S.CraftReady) { var id = S.CollectCraft(); _crafted++; _craftLog.Add((id, _playMin)); return Do(1.5f); }
            if (S.Inventory.Count > 0 && TryPlace()) return Do(3f);

            // 2) 수확
            for (int i = 0; i < S.TownBedCount; i++)
                if (S.TownBedOpen(i) && S.TownBedRipe(i))
                {
                    string ing = S.TownBedCrop(i).crop; int got = S.HarvestTownBed(i);
                    Add(_ingGot, ing, got); _harvested++;
                    return Do(1.2f);
                }

            // 3) 건네기 (비싼 메뉴부터, 재료는 그다음)
            var can = S.TownVisitors.Where(S.CanDeliver).OrderByDescending(v => v.WishMenu != null ? v.WishMenu.price : 0).FirstOrDefault();
            if (can != null)
            {
                long before = S.Coins; string ing = can.WishIngredient;
                if (S.Deliver(can))
                {
                    Income(ing != null ? "재료 바람" : "메뉴 바람", S.Coins - before);
                    if (ing != null) Add(_ingUsedWish, ing, 1);
                    _deliveredDay++;
                    return Do(2.5f);                               // 사장님이 걸어가 건네는 시간
                }
            }

            // 4) 심기 (빈 칸, 씨앗 값이 있으면)
            for (int i = 0; i < S.TownBedCount; i++)
                if (S.CanPlantTownBed(i))
                {
                    long before = S.Coins;
                    if (S.PlantTownBed(i)) { Spend("씨앗", before - S.Coins); _planted++; return Do(1.2f); }
                }

            // 5) 머무는 손님 쓰다듬기 (머무는 동안 한 번)
            var st = S.Stayers.FirstOrDefault(x => !x.Petted);
            if (st != null && S.PetStayer(st)) { _pets++; return Do(1.5f); }

            // 6) 공방 시작
            if (S.CraftingId == null)
            {
                var pick = PickCraft();
                if (pick != null)
                {
                    var c = S.CostOf(pick); long before = S.Coins;
                    if (S.StartCraft(pick.id))
                    {
                        Spend("공방 가구", before - S.Coins);
                        Add(_ingUsedCraft, c.Ingredient, c.IngredientCount);
                        if (c.Tokens > 0) { Add(_tokensSpent, c.TokenTheme, c.Tokens); Mark("첫 상위 가구"); }
                        return Do(3f);
                    }
                }
            }

            // 7) 가게: 토핑대 → 기구 올리기(싼 것부터) → 카페 넓히기 (공방에 쓸 돈 200은 남김)
            const int reserve = 200;
            if (!S.OwnsStation("topping"))
            {
                var t = S.Db.Stations.Find(x => x.id == "topping");
                if (t != null && S.Coins >= t.price + reserve) { long b = S.Coins; if (S.BuyStation("topping")) { Spend("기구 사기", b - S.Coins); Mark("토핑대"); return Do(3f); } }
            }
            if (S.Inventory.Count > 0 && S.NextExpandCost > 0 && S.Coins >= S.NextExpandCost + reserve)
            { long b = S.Coins; if (S.Expand()) { Spend("카페 넓히기", b - S.Coins); Mark("카페 첫 넓히기"); return Do(3f); } }
            var up = S.Db.Stations.Where(x => S.OwnsStation(x.id) && S.StationLevel(x.id) < S.MaxStationLevel)
                                  .OrderBy(x => S.StationUpgradeCost(x.id)).FirstOrDefault();
            if (up != null && S.Coins >= S.StationUpgradeCost(up.id) + reserve)
            { long b = S.Coins; if (S.UpgradeStation(up.id)) { Spend("기구 올리기", b - S.Coins); return Do(3f); } }
            return false;
        }

        /// <summary>
        /// 무엇을 만들까: ① 열린 손님 중 좋아하는 소품(tag)이 카페에 없는 손님의 그 소품 ② 친구 손님 테마의 상위 가구(재화) ③ 테마 가구 아무거나(아직 없는 것).
        /// 정원 가구는 v4 카페에 못 놓으니 뺌. 이미 놓은 가구는 다시 안 만듦(같은 것 여러 개는 사람이 잘 안 함).
        /// </summary>
        private FurnitureDef PickCraft()
        {
            var placed = new HashSet<string>(S.Layout.AllItems().Select(kv => kv.Value));
            foreach (var id in S.Inventory) placed.Add(id);
            foreach (var c in _craftLog) placed.Add(c.id);                 // 테이블은 AllItems에 안 잡혀 계속 다시 만들었음 (1회차) → 한 번 만든 건 다시 안 만듦
            if (S.CraftingId != null) placed.Add(S.CraftingId);
            bool Usable(FurnitureDef d) => d != null && !d.IsGarden && !d.IsCrop && S.IsCraftable(d) && !placed.Contains(d.id);
            var all = S.Db.Furniture.Where(Usable).ToList();
            var guests = S.Db.Guests.Where(g => S.IsGuestUnlocked(g) && S.VisitCount(g.id) > 0).ToList();
            var favTags = new HashSet<string>(guests.Select(g => g.favorite).Where(t => !string.IsNullOrEmpty(t)));
            var placedTags = new HashSet<string>(placed.Select(id => S.Db.GetFurniture(id)?.tag).Where(t => t != null));
            // ① 좋아하는 소품 (가장 싼 것)
            var fav = all.Where(d => d.tag != null && favTags.Contains(d.tag) && !placedTags.Contains(d.tag) && !d.IsPremium).OrderBy(d => d.price).ToList();
            foreach (var d in fav) if (S.CanCraft(d)) return d;
            // ② 상위 가구 (재화가 있으면)
            foreach (var d in all.Where(d => d.IsPremium).OrderBy(d => d.price)) if (S.CanCraft(d)) return d;
            // ③ 친구 테마 가구 → 아무 가구
            var themes = new HashSet<string>(guests.Where(g => S.AffectionLevel(g.id) >= 2).Select(g => g.theme));
            foreach (var d in all.Where(d => !d.IsPremium && themes.Contains(d.theme)).OrderBy(d => d.price)) if (S.CanCraft(d)) return d;
            foreach (var d in all.Where(d => !d.IsPremium && d.theme != null).OrderBy(d => d.price)) if (S.CanCraft(d)) return d;
            return null;
        }

        private bool TryPlace()
        {
            var L = S.Layout;
            for (int i = 0; i < S.Inventory.Count; i++)
            {
                var d = S.Db.GetFurniture(S.Inventory[i]);
                if (d == null || d.IsGarden) continue;
                var cells = new List<Cell>();
                if (d.IsWall) for (int x = 0; x < L.Width; x++) cells.Add(new Cell(x, -1));
                else cells = FloorOrder(L);
                foreach (var c in cells) if (S.PlaceFromInventory(i, c)) { _placed++; return true; }
            }
            return false;
        }

        /// <summary>
        /// 사람처럼 놓는 순서 (2026-11-07, 사용자 '여러 상황 스크린샷' — 왼쪽 위부터 채우면 가구 더미처럼 보였음):
        /// 뒷벽 줄 → 옆벽 두 줄 → 앞쪽은 한 칸씩 띄워서(체크무늬), 가운데 통로(x = 가운데)는 비움.
        /// </summary>
        private static List<Cell> FloorOrder(CafeLayout L)
        {
            int mid = L.Width / 2; var list = new List<Cell>();
            for (int x = 0; x < L.Width; x++) list.Add(new Cell(x, 0));
            for (int y = 1; y < L.Height; y++) { list.Add(new Cell(0, y)); list.Add(new Cell(L.Width - 1, y)); }
            for (int y = 5; y < L.Height; y++) for (int x = 1; x < L.Width - 1; x++) if (x != mid && (x + y) % 2 == 0) list.Add(new Cell(x, y));
            for (int y = 5; y < L.Height; y++) for (int x = 1; x < L.Width - 1; x++) if (x != mid && (x + y) % 2 == 1) list.Add(new Cell(x, y));
            return list;
        }

        public const string CsvHeader = "day,playMin,coins,earnedDay,menuDay,ingDay,offlineDay,spentDay,seedsDay,craftDay,stationDay,expandDay,delivered,leftUnserved,reputation,townStage,guestStage,unlockedGuests,friends,besties,tokForest,tokOcean,tokRetro,crafted,placed,atmosphere,menus,stationLvAvg,floor,stayerVisits,idlePct,ingFlour,ingStraw,ingCoffee,ingTea";

        public string DayRow(int day)
        {
            long G(Dictionary<string, long> d, string k) => d.TryGetValue(k, out var v) ? v : 0;
            long earned = _inDay.Values.Sum(), spent = _outDay.Values.Sum();
            var owned = S.Db.Stations.Where(x => S.OwnsStation(x.id)).ToList();
            double lvAvg = owned.Count > 0 ? owned.Average(x => S.StationLevel(x.id)) : 0;
            int unlocked = S.Db.Guests.Count(S.IsGuestUnlocked);
            int friends = S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 2), besties = S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 3);
            double idle = _freeTicks > 0 ? 100.0 * _idleTicks / _freeTicks : 0; _idleTicks = _freeTicks = 0;
            return string.Join(",", day, _playMin.ToString("0"), S.Coins, earned, G(_inDay, "메뉴 바람"), G(_inDay, "재료 바람"), G(_inDay, "offline"), spent,
                G(_outDay, "씨앗"), G(_outDay, "공방 가구"), G(_outDay, "기구 사기") + G(_outDay, "기구 올리기"), G(_outDay, "카페 넓히기"),
                _deliveredDay, S.Metrics.guestsLeftUnserved - _leftAtDayStart, S.Reputation, S.TownStage, S.GuestStage, unlocked, friends, besties,
                S.Tokens("forest"), S.Tokens("ocean"), S.Tokens("retro"), _crafted, _placed, S.Atmosphere, S.AvailableMenus().Count, lvAvg.ToString("0.0"),
                S.FloorLevel, _stayerVisits, idle.ToString("0"), S.Ingredient("flour"), S.Ingredient("strawberry"), S.Ingredient("coffee_bean"), S.Ingredient("tea_leaf"));
        }

        public string Summary(int days, int perDay)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"v4 봇 시뮬: 하루 {perDay}분 × {days}일 (플레이 {_playMin:0}분), 2026-11-07");
            sb.AppendLine($"끝: 코인 {S.Coins:N0} · 소문 {S.Reputation} · 마을 {S.TownStage}단계 · 손님 무리 {S.GuestStage} · 친구 {S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 2)} · 단짝 {S.Db.Guests.Count(g => S.AffectionLevel(g.id) >= 3)} / 열린 손님 {S.Db.Guests.Count(S.IsGuestUnlocked)}");
            sb.AppendLine($"재화: 숲 {S.Tokens("forest")} · 바다 {S.Tokens("ocean")} · 레트로 {S.Tokens("retro")} (쓴 것 {string.Join(" ", _tokensSpent.Select(k => k.Key + " " + k.Value))})");
            sb.AppendLine($"만든 가구 {_crafted} · 놓은 가구 {_placed} · 창고에 남음 {S.Inventory.Count} · 분위기 {S.Atmosphere} · 카페 넓이 단계 {S.FloorLevel}");
            sb.AppendLine($"손님 도착 {_arrivals}(메뉴 {_menuWishes} · 재료 {_ingWishes}) · 올 때 바로 건넬 수 있었던 비율 {(100.0 * _deliverableOnArrive / Math.Max(1, _arrivals)):0}% · 못 받고 간 손님 {S.Metrics.guestsLeftUnserved}");
            sb.AppendLine($"머무는 손님 방문 {_stayerVisits} · 쓰다듬기 {_pets} · 수확 {_harvested} · 심기 {_planted}");
            sb.AppendLine("들어온 코인: " + string.Join(" · ", _in.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value:N0}")));
            sb.AppendLine("쓴 코인: " + string.Join(" · ", _out.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value:N0}")));
            sb.AppendLine("재료 얻음: " + string.Join(" · ", _ingGot.Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine("재료 씀(공방): " + string.Join(" · ", _ingUsedCraft.Select(k => $"{k.Key} {k.Value}")) + " / (재료 바람): " + string.Join(" · ", _ingUsedWish.Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine("이정표(플레이 분): " + string.Join(" · ", _milestones.OrderBy(k => k.Value).Select(k => $"{k.Key} {k.Value:0}")));
            sb.AppendLine("만든 가구 순서: " + string.Join(", ", _craftLog.Select(c => $"{c.id}@{c.min:0}")));
            return sb.ToString();
        }
    }
}

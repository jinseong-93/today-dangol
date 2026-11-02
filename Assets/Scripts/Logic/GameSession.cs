using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    [Serializable]
    public class PlacedItem
    {
        public string id;
        public int x;
        public int y;
    }

    [Serializable]
    public class PlayMetrics
    {
        // 모두 '플레이 시간(초)' 기준. -1 = 아직 없음
        public double firstHintAt = -1;
        public double firstMatchAt = -1;
        public double firstAutomationAt = -1;
        public double firstRegularAt = -1;
        public double expansionAt = -1;
        public int furniturePlaced;
        public int furnitureMoves;
        public int guestsServed;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long coins;
        public int upgradeLevel;
        public bool expanded;
        public List<string> inventory = new List<string>();
        public List<PlacedItem> placed = new List<PlacedItem>();
        public List<GuestRecord> collection = new List<GuestRecord>();
        public long lastSavedUnix;
        public double playSeconds;
        public double avgCoinsPerGuest;
        public PlayMetrics metrics = new PlayMetrics();
    }

    public enum VisitPhase
    {
        Waiting,   // 입구 대기열
        Ordered,   // 앉아서 메뉴를 기다림
        Eating
    }

    public class Visit
    {
        public GuestDef Guest;
        public VisitPhase Phase;
        public MenuDef Menu;
        public string HintKey;
        public int SeatIndex = -1;
        public float AutoSeatRemaining;
        public float EatRemaining;
    }

    public class Reaction
    {
        public Cell Table;
        public string GuestNameKey;
        public string TextKey;
        public int Coins;
        public int Matches;
        public bool BecameRegular;
        public float Remaining;
    }

    /// <summary>
    /// 게임 한 판의 상태와 규칙. Unity와 무관한 순수 C#이라 테스트로 검증한다.
    /// Unity 쪽은 Tick()을 호출하고, 입력을 메서드로 전달하고, 상태를 그리기만 한다.
    /// </summary>
    public class GameSession
    {
        public const float ReactionSeconds = 4f;

        public GameDatabase Db { get; }
        public GameConfig Config => Db.Config;
        public CafeLayout Layout { get; private set; }
        public UpgradeTable Upgrades { get; }
        public CollectionBook Collection { get; private set; }

        public long Coins { get; private set; }
        public int UpgradeLevel { get; private set; }
        public bool Expanded { get; private set; }
        public int Stage => Expanded ? 1 : 0;
        public double PlaySeconds { get; private set; }
        public double AvgCoinsPerGuest { get; private set; }
        public PlayMetrics Metrics { get; private set; }
        public bool MetaphorHints { get; set; }

        public List<string> Inventory { get; private set; }
        public Visit Waiting { get; private set; }
        public Visit[] Seats { get; private set; }
        public List<Visit> Orders { get; } = new List<Visit>();
        public float CraftProgress { get; private set; }
        public List<Reaction> Reactions { get; } = new List<Reaction>();
        public int PendingOfflineCoins { get; private set; }

        /// <summary>방금 일어난 일을 UI/로그로 알리기 위한 이벤트 (예: "첫 단골").</summary>
        public event Action<string> OnMilestone;

        private readonly Random _rng;
        private float _spawnTimer;

        public GameSession(GameDatabase db, int seed)
        {
            Db = db;
            Upgrades = new UpgradeTable(db.Upgrades);
            _rng = new Random(seed);
            Load(null);
        }

        // ------------------------------------------------------------------ 저장/불러오기

        public void Load(SaveData save)
        {
            Layout = new CafeLayout(Config.grid.width, Config.grid.height, Config.seatZoneRadius);
            foreach (var c in Config.initialSeats) Layout.AddTable(new Cell(c.x, c.y));

            if (save == null)
            {
                Coins = Config.startCoins;
                UpgradeLevel = 0;
                Expanded = false;
                Inventory = new List<string>();
                Collection = new CollectionBook(new List<GuestRecord>());
                PlaySeconds = 0;
                AvgCoinsPerGuest = 0;
                Metrics = new PlayMetrics();
            }
            else
            {
                Coins = save.coins;
                UpgradeLevel = save.upgradeLevel;
                Expanded = save.expanded;
                Inventory = save.inventory ?? new List<string>();
                Collection = new CollectionBook(save.collection);
                PlaySeconds = save.playSeconds;
                AvgCoinsPerGuest = save.avgCoinsPerGuest;
                Metrics = save.metrics ?? new PlayMetrics();
                if (Expanded) AddExpansionTables();
                if (save.placed != null)
                {
                    foreach (var p in save.placed)
                    {
                        if (!Layout.Place(p.id, new Cell(p.x, p.y))) Inventory.Add(p.id);
                    }
                }
            }

            Seats = new Visit[Layout.Tables.Count];
            Waiting = null;
            Orders.Clear();
            Reactions.Clear();
            CraftProgress = 0;
            _spawnTimer = 0;
            PendingOfflineCoins = 0;
        }

        public SaveData ToSaveData(long nowUnix)
        {
            var s = new SaveData
            {
                coins = Coins,
                upgradeLevel = UpgradeLevel,
                expanded = Expanded,
                inventory = new List<string>(Inventory),
                collection = Collection.Records,
                lastSavedUnix = nowUnix,
                playSeconds = PlaySeconds,
                avgCoinsPerGuest = AvgCoinsPerGuest,
                metrics = Metrics
            };
            foreach (var kv in Layout.Furniture)
            {
                s.placed.Add(new PlacedItem { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            }
            return s;
        }

        // ------------------------------------------------------------------ 오프라인 수익

        public float AutoCraftSeconds => Upgrades.AutoCraftSeconds(UpgradeLevel);
        public bool IsAutomated => Upgrades.IsAutomated(UpgradeLevel);
        public float PriceMultiplier => Upgrades.PriceMultiplier(UpgradeLevel);

        /// <summary>아직 손님을 받은 적이 없으면 메뉴 평균 가격으로 추정.</summary>
        public double EstimatedCoinsPerGuest
        {
            get
            {
                if (AvgCoinsPerGuest > 0) return AvgCoinsPerGuest;
                double sum = 0;
                int n = 0;
                foreach (var m in Db.Menus)
                {
                    if (m.unlockStage <= Stage) { sum += m.price; n++; }
                }
                return n == 0 ? 0 : sum / n * PriceMultiplier;
            }
        }

        public int CalculateOffline(double elapsedSeconds)
        {
            PendingOfflineCoins = OfflineIncome.Calculate(elapsedSeconds, Layout.Tables.Count, Config,
                AutoCraftSeconds, EstimatedCoinsPerGuest);
            return PendingOfflineCoins;
        }

        public int ClaimOffline(float multiplier)
        {
            int amount = (int)Math.Floor(PendingOfflineCoins * (double)multiplier);
            Coins += amount;
            PendingOfflineCoins = 0;
            return amount;
        }

        // ------------------------------------------------------------------ 시뮬레이션

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            PlaySeconds += dt;

            // 손님 등장: 대기 손님이 없고 빈자리가 있으면 도착 간격 뒤 등장
            if (Waiting == null && FreeSeatCount() > 0)
            {
                _spawnTimer += dt;
                if (_spawnTimer >= Config.guest.arrivalDelaySeconds)
                {
                    _spawnTimer = 0;
                    SpawnGuest();
                }
            }

            // 대기 손님 자동 착석
            if (Waiting != null)
            {
                Waiting.AutoSeatRemaining -= dt;
                if (Waiting.AutoSeatRemaining <= 0)
                {
                    int seat = RandomFreeSeat();
                    if (seat >= 0) SeatWaiting(seat);
                }
            }

            // 자동 제작
            if (Orders.Count > 0 && IsAutomated)
            {
                AddCraftProgress(dt / AutoCraftSeconds);
            }

            // 식사
            for (int i = 0; i < Seats.Length; i++)
            {
                var v = Seats[i];
                if (v == null || v.Phase != VisitPhase.Eating) continue;
                v.EatRemaining -= dt;
                if (v.EatRemaining <= 0) FinishVisit(i);
            }

            for (int i = Reactions.Count - 1; i >= 0; i--)
            {
                Reactions[i].Remaining -= dt;
                if (Reactions[i].Remaining <= 0) Reactions.RemoveAt(i);
            }
        }

        public int FreeSeatCount()
        {
            int n = 0;
            foreach (var s in Seats) if (s == null) n++;
            return n;
        }

        private int RandomFreeSeat()
        {
            var free = new List<int>();
            for (int i = 0; i < Seats.Length; i++) if (Seats[i] == null) free.Add(i);
            return free.Count == 0 ? -1 : free[_rng.Next(free.Count)];
        }

        private bool IsPresent(string guestId)
        {
            if (Waiting != null && Waiting.Guest.id == guestId) return true;
            foreach (var s in Seats) if (s != null && s.Guest.id == guestId) return true;
            return false;
        }

        private void SpawnGuest()
        {
            GuestDef pick = null;
            var tutorial = Db.Guests.Find(g => g.tutorial);
            if (tutorial != null && Collection.Get(tutorial.id).visits == 0 && !IsPresent(tutorial.id))
            {
                pick = tutorial;
            }
            else
            {
                var candidates = Db.Guests.FindAll(g => g.unlockStage <= Stage && !IsPresent(g.id));
                if (candidates.Count > 0) pick = candidates[_rng.Next(candidates.Count)];
            }
            if (pick == null) return;

            Waiting = new Visit
            {
                Guest = pick,
                Phase = VisitPhase.Waiting,
                AutoSeatRemaining = Config.guest.autoSeatSeconds
            };
        }

        /// <summary>플레이어가 대기 손님을 자리에 앉힌다.</summary>
        public bool SeatWaiting(int seatIndex)
        {
            if (Waiting == null || seatIndex < 0 || seatIndex >= Seats.Length || Seats[seatIndex] != null) return false;
            var v = Waiting;
            Waiting = null;
            v.SeatIndex = seatIndex;
            v.Phase = VisitPhase.Ordered;
            var menus = Db.Menus.FindAll(m => m.unlockStage <= Stage);
            v.Menu = menus.Count > 0 ? menus[_rng.Next(menus.Count)] : null;
            v.HintKey = HintPicker.PickKey(v.Guest, Collection.Get(v.Guest.id), MetaphorHints, _rng);
            Seats[seatIndex] = v;
            Orders.Add(v);
            if (Metrics.firstHintAt < 0) Metrics.firstHintAt = PlaySeconds;
            return true;
        }

        /// <summary>제작 버튼 탭 1회.</summary>
        public void TapCraft()
        {
            if (Orders.Count == 0) return;
            int taps = Math.Max(1, Config.manualCraft.tapsPerMenu);
            AddCraftProgress(1f / taps);
        }

        private void AddCraftProgress(float amount)
        {
            CraftProgress += amount;
            while (CraftProgress >= 1f - 1e-4f && Orders.Count > 0)
            {
                CraftProgress -= 1f;
                if (CraftProgress < 0) CraftProgress = 0;
                var v = Orders[0];
                Orders.RemoveAt(0);
                v.Phase = VisitPhase.Eating;
                v.EatRemaining = Config.guest.eatSeconds;
            }
            if (Orders.Count == 0) CraftProgress = 0;
        }

        private void FinishVisit(int seatIndex)
        {
            var v = Seats[seatIndex];
            Seats[seatIndex] = null;
            var table = Layout.Tables[seatIndex];
            var result = TasteEvaluator.EvaluateAtTable(v.Guest.tastes, Layout, table, Db);
            int price = v.Menu != null ? v.Menu.price : 0;
            int coins = Economy.CoinsForServing(price, PriceMultiplier, result.MatchCount, Config.taste.tipBonusPerMatch);
            Coins += coins;

            var outcome = Collection.Apply(v.Guest.id, result);
            Metrics.guestsServed++;
            AvgCoinsPerGuest = AvgCoinsPerGuest <= 0
                ? coins
                : (AvgCoinsPerGuest * (Metrics.guestsServed - 1) + coins) / Metrics.guestsServed;

            if (result.MatchCount > 0 && Metrics.firstMatchAt < 0)
            {
                Metrics.firstMatchAt = PlaySeconds;
                OnMilestone?.Invoke("first_match");
            }
            if (outcome.BecameRegular && Metrics.firstRegularAt < 0)
            {
                Metrics.firstRegularAt = PlaySeconds;
                OnMilestone?.Invoke("first_regular");
            }

            string key = result.MatchCount == 0 ? "reaction.none" : result.AllMatched ? "reaction.all" : "reaction.some";
            Reactions.Add(new Reaction
            {
                Table = table,
                GuestNameKey = v.Guest.nameKey,
                TextKey = key,
                Coins = coins,
                Matches = result.MatchCount,
                BecameRegular = outcome.BecameRegular,
                Remaining = ReactionSeconds
            });
        }

        // ------------------------------------------------------------------ 가구

        public bool IsFurnitureUnlocked(FurnitureDef def) => def.unlockStage <= Stage;

        public bool Buy(string furnitureId)
        {
            var def = Db.GetFurniture(furnitureId);
            if (def == null || !IsFurnitureUnlocked(def) || Coins < def.price) return false;
            Coins -= def.price;
            Inventory.Add(def.id);
            return true;
        }

        public bool PlaceFromInventory(int inventoryIndex, Cell cell)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Inventory.Count) return false;
            if (!Layout.Place(Inventory[inventoryIndex], cell)) return false;
            Inventory.RemoveAt(inventoryIndex);
            Metrics.furniturePlaced++;
            return true;
        }

        public bool MoveFurniture(Cell from, Cell to)
        {
            if (!Layout.Move(from, to)) return false;
            Metrics.furnitureMoves++;
            return true;
        }

        public bool Recall(Cell cell)
        {
            var id = Layout.Remove(cell);
            if (id == null) return false;
            Inventory.Add(id);
            return true;
        }

        // ------------------------------------------------------------------ 업그레이드 / 확장

        public bool BuyUpgrade()
        {
            int cost = Upgrades.NextCost(UpgradeLevel);
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            UpgradeLevel++;
            if (UpgradeLevel == 1 && Metrics.firstAutomationAt < 0)
            {
                Metrics.firstAutomationAt = PlaySeconds;
                OnMilestone?.Invoke("first_automation");
            }
            return true;
        }

        public int RequiredRegularsForExpansion => Config.expansion.prototypeRequiredRegulars;

        public bool CanExpand => ExpansionRule.CanExpand(Expanded, (int)Math.Min(Coins, int.MaxValue),
            Collection.RegularCount, Config.expansion.costCoins, RequiredRegularsForExpansion);

        public bool Expand()
        {
            if (!CanExpand) return false;
            Coins -= Config.expansion.costCoins;
            Expanded = true;
            AddExpansionTables();
            var newSeats = new Visit[Layout.Tables.Count];
            Array.Copy(Seats, newSeats, Seats.Length);
            Seats = newSeats;
            Metrics.expansionAt = PlaySeconds;
            OnMilestone?.Invoke("expansion");
            return true;
        }

        private void AddExpansionTables()
        {
            foreach (var c in Config.expansionSeats)
            {
                var displaced = Layout.AddTable(new Cell(c.x, c.y));
                if (displaced != null) Inventory.Add(displaced);
            }
        }

        // ------------------------------------------------------------------ 디버그

        public void DebugAddCoins(long amount) => Coins += amount;
    }
}

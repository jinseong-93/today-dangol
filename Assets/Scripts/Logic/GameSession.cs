using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    // ===================================================================== 저장

    [Serializable]
    public class PlayMetrics
    {
        // 시간은 '플레이 시간(초)' 기준. -1 = 아직 없음
        public double firstServeAt = -1;
        public double firstPurchaseAt = -1;
        public int guestsServed;
        public int fastServes;
        public long coinsEarned;
        public int itemsBought;
        public int furniturePlaced;
        public int furnitureMoves;
        public int dishesCleared;
        public int rushes;
        public int heartsEarned;
        public int tokensEarned;
        public double firstFriendAt = -1;
        public double firstPremiumAt = -1;
        public double firstRecipeAt = -1;
        public double firstStaffAt = -1;
        public double firstExpandAt = -1;
        public int expansions;
        public int stationUpgrades;
        public int staffActions;
    }

    /// <summary>손님 한 명의 호감도 기록 (v3-M3).</summary>
    [Serializable]
    public class AffectionData
    {
        public string id;
        public int hearts;
        public int visits;
    }

    [Serializable]
    public class CountData
    {
        public string id;
        public int n;
    }

    [Serializable]
    public class SaveData
    {
        /// <summary>3 = 기획 v3. 그보다 낮으면 규칙이 달라 새로 시작한다.</summary>
        public int version = GameSession.SaveVersion;
        public long coins;
        public List<string> inventory = new List<string>();
        public List<PlacedData> placed = new List<PlacedData>();
        public List<CellData> tables = new List<CellData>();
        public long lastSavedUnix;
        public double playSeconds;
        public PlayMetrics metrics = new PlayMetrics();
        // v3-M3 (없으면 빈 값으로 시작 — 같은 version 3 저장과 호환)
        public List<AffectionData> affection = new List<AffectionData>();
        public List<CountData> tokens = new List<CountData>();
        public List<string> stations = new List<string>();
        // v3-M4 (없으면: 바닥은 놓인 가구가 다 들어가는 가장 작은 크기, 기구 레벨 1, 직원 없음)
        /// <summary>바닥 단계 + 1 (0 = 예전 저장이라 모름).</summary>
        public int floorLevel;
        public List<CountData> stationLevels = new List<CountData>();
        public List<CountData> staffLevels = new List<CountData>();
    }

    // ===================================================================== 손님·주문 상태

    public enum VisitPhase
    {
        Walking,   // 입구에서 자리로 가는 중
        Ordered,   // 앉아서 주문함, 메뉴를 기다림
        Eating
    }

    public class Visit
    {
        public int Id;
        public GuestDef Guest;
        public VisitPhase Phase;
        /// <summary>앉은(앉을) 좌석 칸.</summary>
        public Cell Seat;
        public MenuDef Menu;
        /// <summary>Walking/Eating 단계에서 남은 시간.</summary>
        public float PhaseRemaining;
        public double OrderedAt = -1;
        public bool FastServe;
        /// <summary>앉은 좌석 주변(3×3)에 좋아하는 소품 태그 가구가 있음 → 하트 +1, 머리 위 ♥.</summary>
        public bool FavoriteNearby;
    }

    public enum TicketState
    {
        Waiting,   // 주문표 레일에서 대기
        Cooking,   // 조리 기구에서 만드는 중
        Ready      // 완성 — 누르면 서빙
    }

    /// <summary>주문 하나 = 주문표 하나. 레일 → 조리 기구 → 완성 → 서빙.</summary>
    public class Ticket
    {
        public int Id;
        public Visit Visit;
        public MenuDef Menu;
        public TicketState State;
        public float Remaining;
        /// <summary>지금 단계 제조에 걸리는 시간 (기구 레벨이 반영된 값, 진행 막대용).</summary>
        public float Duration;
        /// <summary>완성품이 선반에 올라가 있음 (조리 기구 자리를 비움).</summary>
        public bool OnShelf;
        /// <summary>레시피 몇 번째 단계인지 (0 = 첫 기구). 마지막 단계가 끝나야 완성.</summary>
        public int Step;
        public string Station => Menu.StationAt(Step);
        public float StepSeconds => Menu.SecondsAt(Step);
        public bool IsLastStep => Step >= Menu.StepCount - 1;
        public float Progress01(float total) => total <= 0 ? 1f : 1f - Math.Max(0f, Remaining) / total;
    }

    /// <summary>결제 알림 (화면에 '+코인'을 띄우기 위함).</summary>
    public class Payment
    {
        public Cell Seat;
        public string GuestId;
        public int Coins;
        public bool Fast;
        public float Remaining;
        /// <summary>이번 방문으로 얻은 하트·테마 재화 (재화 종류 = TokenTheme).</summary>
        public int Hearts;
        public int Tokens;
        public string TokenTheme;
        /// <summary>빈 그릇 치우기 팁 (손님 머리가 아니라 그 좌석 위에 띄움).</summary>
        public bool Dish;
    }

    /// <summary>손님이 떠난 좌석에 남은 빈 그릇. 누르면 팁, 안 치우면 Remaining 뒤 저절로 사라짐.</summary>
    public class Dish
    {
        public Cell Seat;
        public float Remaining;
    }

    /// <summary>
    /// 기획 v3 게임 한 판의 상태와 규칙 (docs/game-design-v3.md). Unity와 무관한 순수 C#이라 테스트로 검증한다.
    /// 손님 자유 입장 → 좌석 착석 → 주문 → 조리 기구 → 서빙 → 식사 → 결제. 코인으로 가구를 사서 배치.
    /// Unity 쪽은 Tick()을 호출하고, 입력을 메서드로 전달하고, 상태를 그리기만 한다.
    /// </summary>
    public class GameSession
    {
        public const int SaveVersion = 3;
        public const float PaymentSeconds = 2.5f;

        public GameDatabase Db { get; }
        public GameConfig Config => Db.Config;
        public CafeLayout Layout { get; private set; }

        public long Coins { get; private set; }
        public double PlaySeconds { get; private set; }
        public PlayMetrics Metrics { get; private set; }
        public List<string> Inventory { get; private set; }

        private readonly List<Visit> _visits = new List<Visit>();
        private readonly List<Ticket> _tickets = new List<Ticket>();
        public IReadOnlyList<Visit> Visits => _visits;
        /// <summary>모든 주문표 (대기·조리 중·완성). 화면은 State로 나눠 그린다.</summary>
        public IReadOnlyList<Ticket> Tickets => _tickets;
        public List<Payment> Payments { get; } = new List<Payment>();
        private readonly List<Dish> _dishes = new List<Dish>();
        private readonly Dictionary<string, AffectionData> _affection = new Dictionary<string, AffectionData>();
        private readonly Dictionary<string, int> _tokens = new Dictionary<string, int>();
        private readonly HashSet<string> _ownedStations = new HashSet<string>();
        private readonly Dictionary<string, int> _stationLevels = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _staffLevels = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _staffTimers = new Dictionary<string, float>();
        /// <summary>직원이 마지막으로 일한 시각 (PlaySeconds) — 화면에서 폴짝.</summary>
        public readonly Dictionary<string, double> StaffLastActionAt = new Dictionary<string, double>();

        /// <summary>바닥 단계 (0 = 시작 크기). 크기 = Config.expansion.sizes[FloorLevel].</summary>
        public int FloorLevel { get; private set; }

        /// <summary>손님 호감도 단계가 올랐을 때 (손님, 새 단계 1~3).</summary>
        public event Action<GuestDef, int> OnAffectionLevelUp;
        public IReadOnlyList<Dish> Dishes => _dishes;
        public int PendingOfflineCoins { get; private set; }

        /// <summary>v3-M4(직원·기구 업그레이드)에서 생김. 지금은 항상 1배·수동.</summary>
        public float PriceMultiplier => 1f;
        /// <summary>주문표를 대신 넣는 직원이 있으면 자동화 → 오프라인 수익 (기획: ②부터).</summary>
        public bool IsAutomated
        {
            get
            {
                foreach (var st in Config.staff) if (st.job == StaffJob.Start && StaffLevel(st.id) > 0) return true;
                return false;
            }
        }

        /// <summary>방금 일어난 일을 UI/로그로 알리기 위한 이벤트 (예: "first_serve").</summary>
        public event Action<string> OnMilestone;

        private readonly Random _rng;
        private float _spawnTimer;
        private int _nextId = 1;

        public GameSession(GameDatabase db, int seed)
        {
            Db = db;
            _rng = new Random(seed);
            Load(null);
        }

        // ------------------------------------------------------------------ 저장/불러오기

        public void Load(SaveData save)
        {
            if (save != null && save.version < SaveVersion) save = null;   // v1·v2 저장은 규칙이 달라 새로 시작
            FloorLevel = save == null ? 0 : save.floorLevel > 0 ? save.floorLevel - 1 : LevelFitting(save);
            FloorLevel = Math.Max(0, Math.Min(FloorLevel, MaxFloorLevel));
            Layout = new CafeLayout(FloorSize(FloorLevel), FloorSize(FloorLevel), Config.favoriteRadius);
            _stationLevels.Clear();
            _staffLevels.Clear();
            _staffTimers.Clear();
            StaffLastActionAt.Clear();
            _visits.Clear();
            _tickets.Clear();
            Payments.Clear();
            _dishes.Clear();
            _spawnTimer = 0;
            _wasRush = false;
            PendingOfflineCoins = 0;
            _affection.Clear();
            _tokens.Clear();
            _ownedStations.Clear();
            foreach (var st in Db.Stations) if (st.price <= 0) _ownedStations.Add(st.id);

            if (save == null)
            {
                Coins = Config.start.coins;
                PlaySeconds = 0;
                Metrics = new PlayMetrics();
                Inventory = new List<string>();
                foreach (var t in Config.start.tables) Layout.AddTable(new Cell(t.x, t.y));
                foreach (var f in Config.start.furniture) PlaceLoaded(f.id, new Cell(f.x, f.y));
            }
            else
            {
                Coins = save.coins;
                PlaySeconds = save.playSeconds;
                Metrics = save.metrics ?? new PlayMetrics();
                Inventory = save.inventory ?? new List<string>();
                if (save.tables != null) foreach (var t in save.tables) Layout.AddTable(new Cell(t.x, t.y));
                if (save.placed != null) foreach (var p in save.placed) PlaceLoaded(p.id, new Cell(p.x, p.y));
                if (save.affection != null)
                    foreach (var a in save.affection)
                        if (!string.IsNullOrEmpty(a.id)) _affection[a.id] = new AffectionData { id = a.id, hearts = a.hearts, visits = a.visits };
                if (save.tokens != null) foreach (var t in save.tokens) if (!string.IsNullOrEmpty(t.id)) _tokens[t.id] = t.n;
                if (save.stations != null) foreach (var id in save.stations) if (Db.GetStation(id) != null) _ownedStations.Add(id);
                if (save.stationLevels != null) foreach (var c in save.stationLevels) if (Db.GetStation(c.id) != null) _stationLevels[c.id] = Math.Max(1, c.n);
                if (save.staffLevels != null) foreach (var c in save.staffLevels) if (StaffDefOf(c.id) != null && c.n > 0) _staffLevels[c.id] = c.n;
            }
        }

        private void PlaceLoaded(string id, Cell c)
        {
            if (Db.GetFurniture(id) == null) return;
            if (!Layout.Place(id, c)) Inventory.Add(id);
        }

        public SaveData ToSaveData(long nowUnix)
        {
            var s = new SaveData
            {
                coins = Coins,
                inventory = new List<string>(Inventory),
                lastSavedUnix = nowUnix,
                playSeconds = PlaySeconds,
                metrics = Metrics
            };
            foreach (var kv in Layout.Furniture) s.placed.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            foreach (var t in Layout.Tables) s.tables.Add(new CellData { x = t.X, y = t.Y });
            foreach (var a in _affection.Values) s.affection.Add(new AffectionData { id = a.id, hearts = a.hearts, visits = a.visits });
            foreach (var kv in _tokens) s.tokens.Add(new CountData { id = kv.Key, n = kv.Value });
            s.stations.AddRange(_ownedStations);
            s.floorLevel = FloorLevel + 1;
            foreach (var kv in _stationLevels) s.stationLevels.Add(new CountData { id = kv.Key, n = kv.Value });
            foreach (var kv in _staffLevels) s.staffLevels.Add(new CountData { id = kv.Key, n = kv.Value });
            return s;
        }

        // ------------------------------------------------------------------ 좌석

        /// <summary>좌석 = 좌석 가구가 놓인 칸 중 상하좌우에 테이블이 있는 칸.</summary>
        public List<Cell> SeatCells()
        {
            var list = new List<Cell>();
            foreach (var kv in Layout.Furniture)
            {
                var def = Db.GetFurniture(kv.Value);
                if (def != null && def.IsSeat && Layout.HasAdjacentTable(kv.Key)) list.Add(kv.Key);
            }
            list.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            return list;
        }

        public bool IsSeatTaken(Cell c)
        {
            foreach (var v in _visits) if (v.Seat == c) return true;
            return false;
        }

        /// <summary>기구에 안 넣은 주문표가 config.guest.maxWaitingOrders 이상 → 새 손님이 문 앞에서 돌아감(기다리지 않고 그냥 안 옴).</summary>
        public bool IsCrowded
        {
            get
            {
                int max = Config.guest.maxWaitingOrders;
                if (max <= 0) return false;
                int n = 0;
                foreach (var t in _tickets) if (t.State == TicketState.Waiting) n++;
                return n >= max;
            }
        }

        public bool HasDish(Cell c) => _dishes.Exists(d => d.Seat == c);

        /// <summary>앉을 수 있는 좌석: 손님도 없고 빈 그릇도 없는 곳.</summary>
        public List<Cell> FreeSeats()
        {
            var list = SeatCells();
            list.RemoveAll(c => IsSeatTaken(c) || HasDish(c));
            return list;
        }

        /// <summary>빈 그릇 치우기: 작은 팁을 받고 좌석이 바로 빈다.</summary>
        public bool ClearDish(Cell seat)
        {
            int i = _dishes.FindIndex(d => d.Seat == seat);
            if (i < 0) return false;
            _dishes.RemoveAt(i);
            int tip = DishTip;
            Coins += tip;
            Metrics.coinsEarned += tip;
            Metrics.dishesCleared++;
            if (tip > 0) Payments.Add(new Payment { Seat = seat, Coins = tip, Remaining = PaymentSeconds, Dish = true });
            return true;
        }

        // ------------------------------------------------------------------ 러시 타임

        private bool _wasRush;

        /// <summary>러시 주기 안에서 지난 시간 (첫 러시 전이면 음수).</summary>
        private double RushPhase
        {
            get
            {
                var r = Config.rush;
                if (r == null || r.everySeconds <= 0 || r.durationSeconds <= 0) return double.NaN;
                double t = PlaySeconds - r.firstAtSeconds;
                return t < 0 ? t : t % r.everySeconds;
            }
        }

        public bool IsRush
        {
            get { double p = RushPhase; return !double.IsNaN(p) && p >= 0 && p < Config.rush.durationSeconds; }
        }

        /// <summary>러시 중이면 남은 초, 아니면 0.</summary>
        public float RushRemaining => IsRush ? (float)(Config.rush.durationSeconds - RushPhase) : 0f;

        /// <summary>다음 러시까지 남은 초 (러시 중이면 0).</summary>
        public float SecondsToNextRush
        {
            get
            {
                double p = RushPhase;
                if (double.IsNaN(p)) return float.PositiveInfinity;
                if (p < 0) return (float)-p;
                if (p < Config.rush.durationSeconds) return 0f;
                return (float)(Config.rush.everySeconds - p);
            }
        }

        /// <summary>러시 예고 중 (warnSeconds 안에 시작).</summary>
        public bool IsRushSoon { get { float s = SecondsToNextRush; return s > 0 && s <= Config.rush.warnSeconds; } }

        public event Action OnRushStart;

        public int SeatCount => SeatCells().Count;

        // ------------------------------------------------------------------ 시뮬레이션

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            PlaySeconds += dt;
            bool rush = IsRush;
            if (rush && !_wasRush) { Metrics.rushes++; OnRushStart?.Invoke(); }
            _wasRush = rush;

            // 손님 입장: 빈 좌석이 있으면 일정 간격으로
            var free = FreeSeats();
            if (free.Count > 0 && !IsCrowded)
            {
                _spawnTimer += dt;
                if (_spawnTimer >= CurrentArrivalInterval)
                {
                    _spawnTimer = 0;
                    SpawnGuest(free);
                }
            }
            else _spawnTimer = 0;

            // 손님 단계 진행
            for (int i = _visits.Count - 1; i >= 0; i--)
            {
                var v = _visits[i];
                if (v.Phase == VisitPhase.Walking)
                {
                    v.PhaseRemaining -= dt;
                    if (v.PhaseRemaining <= 0) PlaceOrder(v);
                }
                else if (v.Phase == VisitPhase.Eating)
                {
                    v.PhaseRemaining -= dt;
                    if (v.PhaseRemaining <= 0) FinishVisit(v);
                }
            }

            // 조리
            foreach (var t in _tickets)
            {
                if (t.State != TicketState.Cooking) continue;
                t.Remaining -= dt;
                if (t.Remaining > 0) continue;
                t.Remaining = 0;
                if (t.IsLastStep) t.State = TicketState.Ready;
                else { t.Step++; t.State = TicketState.Waiting; }   // 레시피 다음 단계: 주문표 레일로 돌아와 다음 기구를 기다림
            }
            MoveReadyToShelf();
            TickStaff(dt);

            for (int i = _dishes.Count - 1; i >= 0; i--)
            {
                _dishes[i].Remaining -= dt;
                if (_dishes[i].Remaining <= 0) _dishes.RemoveAt(i);
            }

            for (int i = Payments.Count - 1; i >= 0; i--)
            {
                Payments[i].Remaining -= dt;
                if (Payments[i].Remaining <= 0) Payments.RemoveAt(i);
            }
        }

        private bool IsPresent(string guestId) => _visits.Exists(v => v.Guest.id == guestId);

        private void SpawnGuest(List<Cell> freeSeats)
        {
            var candidates = Db.Guests.FindAll(g => g.unlockStage <= 0 && !IsPresent(g.id));
            if (candidates.Count == 0 || freeSeats.Count == 0) return;
            var guest = PickWeighted(candidates);
            var seat = freeSeats[_rng.Next(freeSeats.Count)];
            _visits.Add(new Visit
            {
                Id = _nextId++,
                Guest = guest,
                Phase = VisitPhase.Walking,
                Seat = seat,
                PhaseRemaining = Config.guest.walkInSeconds
            });
        }

        /// <summary>테마 가구가 많을수록 그 테마 손님이 더 자주 온다: 가중치 = 1 + 테마 가구 수 × themeWeightPerItem.</summary>
        private GuestDef PickWeighted(List<GuestDef> candidates)
        {
            double total = 0;
            foreach (var g in candidates) total += GuestWeight(g);
            double r = _rng.NextDouble() * total;
            foreach (var g in candidates)
            {
                r -= GuestWeight(g);
                if (r <= 0) return g;
            }
            return candidates[candidates.Count - 1];
        }

        public double GuestWeight(GuestDef g) => 1.0 + ThemeCount(g.theme) * Config.themeWeightPerItem;

        /// <summary>디버그·테스트용: 지금 바로 손님 한 명 입장 (빈 좌석이 있을 때).</summary>
        public Visit DebugSpawnGuest()
        {
            int before = _visits.Count;
            SpawnGuest(FreeSeats());
            return _visits.Count > before ? _visits[_visits.Count - 1] : null;
        }

        private void PlaceOrder(Visit v)
        {
            // 필요한 조리 기구를 모두 가진 메뉴 중에서 고름
            var menus = AvailableMenus();
            v.Menu = menus.Count > 0 ? menus[_rng.Next(menus.Count)] : null;
            v.Phase = VisitPhase.Ordered;
            v.OrderedAt = PlaySeconds;
            v.FavoriteNearby = IsFavoriteNear(v.Guest, v.Seat);
            if (v.Menu == null) { ServeDirect(v); Pay(v); return; }
            _tickets.Add(new Ticket { Id = _nextId++, Visit = v, Menu = v.Menu, State = TicketState.Waiting });
        }

        private void ServeDirect(Visit v)
        {
            v.Phase = VisitPhase.Eating;
            v.PhaseRemaining = EatSeconds;
        }

        /// <summary>서빙하는 순간 결제 (코인이 바로 튀어나옴). 손님은 그 뒤에 먹고 떠난다.</summary>
        private void Pay(Visit v)
        {
            int price = v.Menu != null ? v.Menu.price : 0;
            float extra = AtmosphereTip + (IsRush ? Config.rush.tipBonus : 0f);
            int coins = Economy.CoinsForServing(price, PriceMultiplierFor(v.Menu), v.FastServe, Config.service.fastServeTipRate, extra);
            Coins += coins;
            Metrics.guestsServed++;
            Metrics.coinsEarned += coins;
            if (v.FastServe) Metrics.fastServes++;
            if (v.Menu != null && v.Menu.StepCount > 1 && Metrics.firstRecipeAt < 0) Metrics.firstRecipeAt = PlaySeconds;
            var pay = new Payment { Seat = v.Seat, GuestId = v.Guest.id, Coins = coins, Fast = v.FastServe, Remaining = PaymentSeconds };
            GiveAffection(v, pay);
            Payments.Add(pay);
        }

        // ------------------------------------------------------------------ 호감도·테마 재화 (v3-M3)

        private AffectionData AffectionOf(string guestId)
        {
            if (!_affection.TryGetValue(guestId, out var a)) _affection[guestId] = a = new AffectionData { id = guestId };
            return a;
        }

        public int Hearts(string guestId) => guestId != null && _affection.TryGetValue(guestId, out var a) ? a.hearts : 0;
        public int VisitCount(string guestId) => guestId != null && _affection.TryGetValue(guestId, out var a) ? a.visits : 0;

        /// <summary>호감도 단계 1(처음 보는 손님)·2(친구)·3(단짝).</summary>
        public int AffectionLevel(string guestId) => LevelForHearts(Hearts(guestId));

        public int LevelForHearts(int hearts)
        {
            var th = Config.affection.levelHearts;
            int level = 1;
            for (int i = 1; i < th.Count; i++) if (hearts >= th[i]) level = i + 1;
            return level;
        }

        /// <summary>다음 단계에 필요한 누적 하트 (마지막 단계면 -1).</summary>
        public int HeartsForNextLevel(string guestId)
        {
            int lv = AffectionLevel(guestId);
            var th = Config.affection.levelHearts;
            return lv < th.Count ? th[lv] : -1;
        }

        public int MaxAffectionLevel => Math.Max(1, Config.affection.levelHearts.Count);

        public int Tokens(string theme) => theme != null && _tokens.TryGetValue(theme, out var n) ? n : 0;

        /// <summary>좌석 주변(favoriteRadius, 3×3)에 그 손님이 좋아하는 소품 태그 가구가 있는지 (앉은 좌석 가구 자체 포함).</summary>
        public bool IsFavoriteNear(GuestDef g, Cell seat)
        {
            if (g == null || string.IsNullOrEmpty(g.favorite)) return false;
            int r = Math.Max(0, Config.favoriteRadius);
            foreach (var kv in Layout.Furniture)
            {
                if (Math.Abs(kv.Key.X - seat.X) > r || Math.Abs(kv.Key.Y - seat.Y) > r) continue;
                if (Db.GetFurniture(kv.Value)?.tag == g.favorite) return true;
            }
            return false;
        }

        /// <summary>서빙(결제) 때: 하트 = 기본 + 빠른 서빙 + 좋아하는 것 근처. 방문 전 단계에 따라 테마 재화.</summary>
        private void GiveAffection(Visit v, Payment pay)
        {
            var cfg = Config.affection;
            var a = AffectionOf(v.Guest.id);
            int before = LevelForHearts(a.hearts);
            int hearts = cfg.heartBase + (v.FastServe ? cfg.heartFast : 0) + (v.FavoriteNearby ? cfg.heartFavorite : 0);
            a.hearts += hearts;
            a.visits++;
            Metrics.heartsEarned += hearts;
            pay.Hearts = hearts;

            int tokens = before - 1 < cfg.tokensPerVisit.Count ? cfg.tokensPerVisit[before - 1] : 0;
            if (tokens > 0 && !string.IsNullOrEmpty(v.Guest.theme))
            {
                _tokens[v.Guest.theme] = Tokens(v.Guest.theme) + tokens;
                Metrics.tokensEarned += tokens;
                pay.Tokens = tokens;
                pay.TokenTheme = v.Guest.theme;
            }

            int after = LevelForHearts(a.hearts);
            if (after > before)
            {
                if (after >= 2 && Metrics.firstFriendAt < 0) Metrics.firstFriendAt = PlaySeconds;
                OnAffectionLevelUp?.Invoke(v.Guest, after);
            }
        }

        /// <summary>디버그·테스트용: 테마 재화 추가.</summary>
        public void DebugAddTokens(string theme, int n) { if (!string.IsNullOrEmpty(theme)) _tokens[theme] = Math.Max(0, Tokens(theme) + n); }

        /// <summary>디버그용: 지금 카페에 있는 손님 모두에게 하트.</summary>
        public void DebugAddHearts(string guestId, int n)
        {
            var a = AffectionOf(guestId);
            int before = LevelForHearts(a.hearts);
            a.hearts = Math.Max(0, a.hearts + n);
            int after = LevelForHearts(a.hearts);
            var g = Db.GetGuest(guestId);
            if (after > before && g != null) OnAffectionLevelUp?.Invoke(g, after);
        }

        // ------------------------------------------------------------------ 상위 가구 효과 (v3-M3)

        private float EffectSum(string effect)
        {
            float sum = 0;
            foreach (var kv in Layout.Furniture)
            {
                var d = Db.GetFurniture(kv.Value);
                if (d != null && d.effect == effect) sum += d.effectValue;
            }
            return sum;
        }

        /// <summary>식사 시간 = 기본 − 상위 가구 효과 (하한 minEatSeconds).</summary>
        public float EatSeconds => Math.Max(Math.Min(Config.minEatSeconds, Config.guest.eatSeconds), Config.guest.eatSeconds - EffectSum(FurnitureEffect.EatSeconds));
        public float FastServeSeconds => Math.Min(Math.Max(Config.maxFastServeSeconds, Config.service.fastServeSeconds), Config.service.fastServeSeconds + EffectSum(FurnitureEffect.FastServeSeconds));
        public int DishTip => Math.Max(0, Config.service.dishTipCoins + (int)Math.Round(EffectSum(FurnitureEffect.DishTip)));

        /// <summary>먹고 떠남: 좌석에 빈 그릇을 남긴다 (치우면 팁, 안 치워도 잠시 뒤 사라짐).</summary>
        private void FinishVisit(Visit v)
        {
            _visits.Remove(v);
            if (Config.service.dishAutoClearSeconds > 0 && SeatCells().Contains(v.Seat))
                _dishes.Add(new Dish { Seat = v.Seat, Remaining = Config.service.dishAutoClearSeconds });
        }

        // ------------------------------------------------------------------ 조리 기구

        /// <summary>그 조리 기구 자리를 차지한 주문 수: 만드는 중 + 선반이 꽉 차서 기구에 남은 완성품.</summary>
        public int StationLoad(string stationId)
        {
            int n = 0;
            foreach (var t in _tickets)
                if (t.Station == stationId && t.State != TicketState.Waiting && !t.OnShelf) n++;
            return n;
        }

        public int ShelfSlots => Math.Max(0, Config.service.shelfSlots);

        public int ShelfCount
        {
            get { int n = 0; foreach (var t in _tickets) if (t.OnShelf) n++; return n; }
        }

        /// <summary>선반 위 완성품 (올라간 순서).</summary>
        public List<Ticket> ShelfTickets() => _tickets.FindAll(t => t.OnShelf);

        /// <summary>완성품을 빈 선반으로 옮겨 조리 기구를 비운다 (먼저 완성된 것부터).</summary>
        private void MoveReadyToShelf()
        {
            int room = ShelfSlots - ShelfCount;
            foreach (var t in _tickets)
            {
                if (room <= 0) break;
                if (t.State == TicketState.Ready && !t.OnShelf) { t.OnShelf = true; room--; }
            }
        }

        public bool StationHasRoom(string stationId)
        {
            var st = Db.GetStation(stationId);
            return st != null && OwnsStation(stationId) && StationLoad(stationId) < StationSlots(stationId);
        }

        // ------------------------------------------------------------------ 바닥 확장·기구 업그레이드·직원 (v3-M4)

        public int MaxFloorLevel => Math.Max(0, Config.expansion.sizes.Count - 1);

        public int FloorSize(int level)
        {
            var sizes = Config.expansion.sizes;
            if (sizes == null || sizes.Count == 0) return Config.grid.width;
            return sizes[Math.Max(0, Math.Min(level, sizes.Count - 1))];
        }

        /// <summary>다음 바닥 크기로 넓히는 비용 (더 못 넓히면 -1).</summary>
        public int NextExpandCost => FloorLevel >= MaxFloorLevel ? -1 : Config.expansion.costs[Math.Min(FloorLevel + 1, Config.expansion.costs.Count - 1)];

        /// <summary>바닥을 한 단계 넓힌다 (앞쪽·입구 쪽으로). 놓인 것은 그대로.</summary>
        public bool Expand()
        {
            int cost = NextExpandCost;
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            FloorLevel++;
            Layout.Grow(FloorSize(FloorLevel), FloorSize(FloorLevel));
            Metrics.expansions++;
            if (Metrics.firstExpandAt < 0) Metrics.firstExpandAt = PlaySeconds;
            return true;
        }

        /// <summary>예전 저장(바닥 단계 없음): 놓인 테이블·가구가 모두 들어가는 가장 작은 단계.</summary>
        private int LevelFitting(SaveData save)
        {
            int need = 0;
            if (save.tables != null) foreach (var t in save.tables) need = Math.Max(need, Math.Max(t.x, t.y) + 1);
            if (save.placed != null) foreach (var p in save.placed) need = Math.Max(need, Math.Max(p.x, p.y) + 1);
            for (int i = 0; i <= MaxFloorLevel; i++) if (FloorSize(i) >= need) return i;
            return MaxFloorLevel;
        }

        public int StationLevel(string stationId) =>
            !OwnsStation(stationId) ? 0 : _stationLevels.TryGetValue(stationId, out var lv) ? lv : 1;

        public int MaxStationLevel => Config.stationUpgrade.costs.Count + 1;

        /// <summary>다음 레벨 비용 (최고 레벨이거나 없는 기구면 -1).</summary>
        public int StationUpgradeCost(string stationId)
        {
            int lv = StationLevel(stationId);
            return lv <= 0 || lv >= MaxStationLevel ? -1 : Config.stationUpgrade.costs[lv - 1];
        }

        public bool UpgradeStation(string stationId)
        {
            int cost = StationUpgradeCost(stationId);
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            _stationLevels[stationId] = StationLevel(stationId) + 1;
            Metrics.stationUpgrades++;
            return true;
        }

        public int StationSlots(string stationId)
        {
            var st = Db.GetStation(stationId);
            if (st == null) return 0;
            int extra = Config.stationUpgrade.extraSlotLevel > 0 && StationLevel(stationId) >= Config.stationUpgrade.extraSlotLevel ? 1 : 0;
            return Math.Max(1, st.slots) + extra;
        }

        /// <summary>제조 시간 배율 = 1 − 레벨당 감소 × (레벨 − 1), 최소 0.3.</summary>
        public float StationCookMultiplier(string stationId) =>
            Math.Max(0.3f, 1f - Config.stationUpgrade.cookSpeedPerLevel * Math.Max(0, StationLevel(stationId) - 1));

        /// <summary>메뉴 가격 배율 = 1 + 레벨당 증가 × (첫 기구 레벨 − 1).</summary>
        public float PriceMultiplierFor(MenuDef m) =>
            m == null ? 1f : 1f + Config.stationUpgrade.priceBonusPerLevel * Math.Max(0, StationLevel(m.station) - 1);

        public StaffDef StaffDefOf(string id) => Config.staff.Find(x => x.id == id);

        /// <summary>0 = 고용 안 함.</summary>
        public int StaffLevel(string id) => id != null && _staffLevels.TryGetValue(id, out var lv) ? lv : 0;

        public bool CanHire(StaffDef d) =>
            d != null && StaffLevel(d.id) == 0 && (string.IsNullOrEmpty(d.requires) || StaffLevel(d.requires) > 0) && Coins >= d.hireCost;

        public bool Hire(string id)
        {
            var d = StaffDefOf(id);
            if (!CanHire(d)) return false;
            Coins -= d.hireCost;
            _staffLevels[id] = 1;
            _staffTimers[id] = 0;
            if (Metrics.firstStaffAt < 0) Metrics.firstStaffAt = PlaySeconds;
            return true;
        }

        /// <summary>다음 레벨 비용 (고용 전·최고 레벨이면 -1).</summary>
        public int StaffUpgradeCost(string id)
        {
            var d = StaffDefOf(id);
            int lv = StaffLevel(id);
            return d == null || lv <= 0 || lv - 1 >= d.levelCosts.Count || lv >= d.intervals.Count ? -1 : d.levelCosts[lv - 1];
        }

        public bool UpgradeStaff(string id)
        {
            int cost = StaffUpgradeCost(id);
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            _staffLevels[id] = StaffLevel(id) + 1;
            return true;
        }

        public float StaffInterval(string id)
        {
            var d = StaffDefOf(id);
            int lv = StaffLevel(id);
            if (d == null || lv <= 0 || d.intervals.Count == 0) return float.PositiveInfinity;
            return d.intervals[Math.Min(lv, d.intervals.Count) - 1];
        }

        /// <summary>직원: 간격마다 한 가지 일. 할 일이 없으면 준비된 채로 기다렸다가 일이 생기면 바로 함.</summary>
        private void TickStaff(float dt)
        {
            foreach (var d in Config.staff)
            {
                if (StaffLevel(d.id) <= 0) continue;
                float interval = StaffInterval(d.id);
                float timer = (_staffTimers.TryGetValue(d.id, out var tm) ? tm : 0f) + dt;
                if (timer >= interval)
                {
                    if (StaffWork(d)) { timer = 0f; Metrics.staffActions++; StaffLastActionAt[d.id] = PlaySeconds; }
                    else timer = interval;
                }
                _staffTimers[d.id] = timer;
            }
        }

        private bool StaffWork(StaffDef d)
        {
            if (d.job == StaffJob.Serve)
            {
                var ready = _tickets.Find(t => t.OnShelf) ?? _tickets.Find(t => t.State == TicketState.Ready);
                if (ready != null) return Serve(ready);
                return _dishes.Count > 0 && ClearDish(_dishes[0].Seat);
            }
            if (d.job == StaffJob.Start)
            {
                var t = _tickets.Find(x => x.State == TicketState.Waiting && StationHasRoom(x.Station));
                return t != null && StartTicket(t);
            }
            return false;
        }

        public bool OwnsStation(string stationId) => stationId != null && _ownedStations.Contains(stationId);

        /// <summary>조리 기구를 코인으로 들인다 → 그 기구를 쓰는 메뉴(레시피)가 주문에 나오기 시작.</summary>
        public bool BuyStation(string stationId)
        {
            var st = Db.GetStation(stationId);
            if (st == null || OwnsStation(stationId) || Coins < st.price) return false;
            Coins -= st.price;
            _ownedStations.Add(stationId);
            return true;
        }

        public bool IsMenuAvailable(MenuDef m)
        {
            if (m == null || m.unlockStage > 0) return false;
            for (int i = 0; i < m.StepCount; i++) if (!OwnsStation(m.StationAt(i))) return false;
            return true;
        }

        public List<MenuDef> AvailableMenus() => Db.Menus.FindAll(IsMenuAvailable);

        /// <summary>대기 중인 주문표를 조리 기구에 넣는다. 기구가 꽉 차 있으면 false.</summary>
        public bool StartTicket(Ticket t)
        {
            if (t == null || t.State != TicketState.Waiting || !_tickets.Contains(t)) return false;
            if (!StationHasRoom(t.Station)) return false;
            t.State = TicketState.Cooking;
            t.Duration = t.StepSeconds * StationCookMultiplier(t.Station);
            t.Remaining = t.Duration;
            return true;
        }

        /// <summary>완성된 메뉴를 손님에게 가져다준다. 주문 후 빨리 서빙하면 팁.</summary>
        public bool Serve(Ticket t)
        {
            if (t == null || t.State != TicketState.Ready || !_tickets.Remove(t)) return false;
            var v = t.Visit;
            v.FastServe = PlaySeconds - v.OrderedAt <= FastServeSeconds;
            ServeDirect(v);
            Pay(v);
            MoveReadyToShelf();
            if (Metrics.firstServeAt < 0)
            {
                Metrics.firstServeAt = PlaySeconds;
                OnMilestone?.Invoke("first_serve");
            }
            return true;
        }

        // ------------------------------------------------------------------ 가구 (테이블·좌석·장식)

        public bool IsFurnitureUnlocked(FurnitureDef def) => def.unlockStage <= 0;

        /// <summary>코인(상위 가구는 그 테마 재화도)이 충분한지.</summary>
        public bool CanAfford(FurnitureDef def) =>
            def != null && IsFurnitureUnlocked(def) && Coins >= def.price && (!def.IsPremium || Tokens(def.theme) >= def.tokenCost);

        public bool Buy(string furnitureId)
        {
            var def = Db.GetFurniture(furnitureId);
            if (!CanAfford(def)) return false;
            Coins -= def.price;
            if (def.IsPremium)
            {
                _tokens[def.theme] = Tokens(def.theme) - def.tokenCost;
                if (Metrics.firstPremiumAt < 0) Metrics.firstPremiumAt = PlaySeconds;
            }
            Inventory.Add(def.id);
            Metrics.itemsBought++;
            if (Metrics.firstPurchaseAt < 0) Metrics.firstPurchaseAt = PlaySeconds;
            return true;
        }

        /// <summary>보관함의 가구를 빈 칸에 놓는다. 테이블은 테이블 자리로.</summary>
        public bool PlaceFromInventory(int inventoryIndex, Cell cell)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Inventory.Count) return false;
            var def = Db.GetFurniture(Inventory[inventoryIndex]);
            if (def == null || !Layout.IsEmpty(cell)) return false;
            if (def.IsTable) Layout.AddTable(cell);
            else if (!Layout.Place(def.id, cell)) return false;
            Inventory.RemoveAt(inventoryIndex);
            Metrics.furniturePlaced++;
            return true;
        }

        /// <summary>손님이 앉아 있는 좌석, 또는 손님이 앉은 좌석을 살리고 있는 테이블은 옮기거나 치울 수 없다.</summary>
        public bool IsLocked(Cell c)
        {
            if (IsSeatTaken(c) || HasDish(c)) return true;
            if (!Layout.IsTable(c)) return false;
            foreach (var v in _visits)
                if (CafeLayout.IsAdjacent(v.Seat, c)) return true;
            return false;
        }

        public bool MoveItem(Cell from, Cell to)
        {
            if (IsLocked(from) || !Layout.IsEmpty(to)) return false;
            bool ok = Layout.IsTable(from) ? Layout.MoveTable(from, to) : Layout.Move(from, to);
            if (ok) Metrics.furnitureMoves++;
            return ok;
        }

        /// <summary>놓인 가구·테이블을 보관함으로.</summary>
        public bool Recall(Cell cell)
        {
            if (IsLocked(cell)) return false;
            if (Layout.IsTable(cell))
            {
                Layout.RemoveTable(cell);
                Inventory.Add(TableId);
                return true;
            }
            var id = Layout.Remove(cell);
            if (id == null) return false;
            Inventory.Add(id);
            return true;
        }

        /// <summary>테이블 가구 id (furniture.json의 kind = table).</summary>
        public string TableId
        {
            get
            {
                var t = Db.Furniture.Find(f => f.IsTable);
                return t != null ? t.id : "table";
            }
        }

        /// <summary>칸에 있는 것의 가구 정의 (테이블 포함). 없으면 null.</summary>
        public FurnitureDef ItemAt(Cell c) =>
            Layout.IsTable(c) ? Db.GetFurniture(TableId) : Db.GetFurniture(Layout.FurnitureAt(c));

        // ------------------------------------------------------------------ 분위기·테마 (v3-M2)

        /// <summary>카페 분위기 점수 = 놓인 가구와 테이블의 atmosphere 합.</summary>
        public int Atmosphere
        {
            get
            {
                int sum = 0;
                foreach (var kv in Layout.Furniture) sum += Db.GetFurniture(kv.Value)?.atmosphere ?? 0;
                sum += Layout.Tables.Count * (Db.GetFurniture(TableId)?.atmosphere ?? 0);
                return sum;
            }
        }

        /// <summary>도착 간격 = 분위기 곡선 × 좌석 배율 (좌석이 많을수록 자주), 하한 seatScaling.minIntervalSeconds.</summary>
        public float ArrivalInterval
        {
            get
            {
                float a = Economy.ArrivalInterval(Config.guest.arrivalIntervalSeconds, Atmosphere, Config.atmosphere);
                float f = Economy.SeatFactor(SeatCount, Config.seatScaling);
                return f >= 1f ? a : Math.Max(Config.seatScaling.minIntervalSeconds, a * f);
            }
        }
        /// <summary>지금 실제 도착 간격 (러시 중이면 더 짧음).</summary>
        public float CurrentArrivalInterval => IsRush
            ? Math.Max(Config.rush.minIntervalSeconds, ArrivalInterval * Config.rush.arrivalMultiplier)
            : ArrivalInterval;
        public float AtmosphereTip => Economy.AtmosphereTip(Atmosphere, Config.atmosphere);

        /// <summary>그 테마의 가구가 카페에 몇 개 놓였는지.</summary>
        public int ThemeCount(string theme)
        {
            if (string.IsNullOrEmpty(theme)) return 0;
            int n = 0;
            foreach (var kv in Layout.Furniture) if (Db.GetFurniture(kv.Value)?.theme == theme) n++;
            return n;
        }

        // ------------------------------------------------------------------ 오프라인 (자동화 = v3-M4)

        /// <summary>최근 온라인 분당 코인 추정 (오프라인 수익 계산용).</summary>
        public double OnlineCoinsPerMinute => PlaySeconds < 60 ? 0 : Metrics.coinsEarned / (PlaySeconds / 60.0);

        public int CalculateOffline(double elapsedSeconds)
        {
            PendingOfflineCoins = OfflineIncome.Calculate(elapsedSeconds, IsAutomated, OnlineCoinsPerMinute, Config.offline);
            return PendingOfflineCoins;
        }

        public int ClaimOffline(float multiplier)
        {
            int amount = (int)Math.Floor(PendingOfflineCoins * (double)multiplier);
            Coins += amount;
            PendingOfflineCoins = 0;
            return amount;
        }

        // ------------------------------------------------------------------ 디버그

        public void DebugAddCoins(long amount) => Coins += amount;
    }
}

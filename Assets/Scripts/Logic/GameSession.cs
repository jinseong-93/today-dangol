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
        /// <summary>서빙을 못 받고 돌아간 손님 수 (2026-11-06).</summary>
        public int guestsLeftUnserved;
        public int gardenGifts;
        public int cropsPlanted, cropsHarvested, ingredientsUsed;
        public int marketBought, marketSold;   // 장터 (2026-11-08)
        public int fastServes;
        public long coinsEarned;
        public int itemsBought;
        public int itemsSold;
        /// <summary>처음 하는 사람 안내용 (2026-11-06): 주문표를 기구에 넣은 수, 지도를 줄여 본 적.</summary>
        public int ticketsStarted;
        public bool mapViewed;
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
        public double guestStage1At = -1;
        public double guestStage2At = -1;
        public int undos;
        public int flips;
        public int photosTaken;
        public int homeVisits;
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
        // v3-M5 하우징
        public List<PlacedData> homePlaced = new List<PlacedData>();
        public List<CellData> homeTables = new List<CellData>();
        /// <summary>테이블 가구 id (세트 포함, 2026-11-04). 있으면 tables/homeTables 대신 이걸로 놓음 — 세트 의자는 여기서 다시 만듦.</summary>
        public List<PlacedData> tableIds = new List<PlacedData>();
        public List<PlacedData> homeTableIds = new List<PlacedData>();
        public List<string> interiors = new List<string>();
        public string cafeInterior;
        public string homeInterior;
        /// <summary>단짝 사진을 찍은 손님 id.</summary>
        public List<string> photos = new List<string>();
        /// <summary>읽은 손님 이야기 "{손님 id}.{단계}" (2026-11-06).</summary>
        public List<string> storiesRead = new List<string>();
        /// <summary>한 번 본 영업 설명 (2026-11-13, 처음 겪을 때 한 줄씩).</summary>
        public List<string> tipsSeen = new List<string>();
        /// <summary>한 번이라도 완성한 세트 id (도감).</summary>
        public List<string> setsDone = new List<string>();
        // 벽 장식·테이블 소품 (v3-M5-2). wallsInit = 시작 벽 장식을 이미 걸었는지 (예전 저장은 false → 처음 불러올 때 걸어 줌)
        public List<PlacedData> walls = new List<PlacedData>();
        public List<PlacedData> tabletops = new List<PlacedData>();
        public List<PlacedData> homeWalls = new List<PlacedData>();
        public List<PlacedData> homeTabletops = new List<PlacedData>();
        public bool wallsInit;
        // 정원 (C안, 2026-11-05). 없으면 정원 0단계(빈터 없음)
        public int gardenLevel;
        /// <summary>빈터 순서대로 놓인 정원 가구 id ("" = 빈터).</summary>
        public List<string> garden = new List<string>();
        /// <summary>빈터 레벨 (0 또는 없음 = Lv1).</summary>
        public List<int> gardenPlotLevels = new List<int>();
        /// <summary>텃밭: 빈터마다 남은 자라는 시간 (-1 = 안 심음, 0 = 다 자람), 모은 재료.</summary>
        public List<float> cropLeft = new List<float>();
        public List<CountData> ingredients = new List<CountData>();
        /// <summary>v4 주방에 만들어 둔 메뉴 (메뉴 id → 개수). 없으면 빈 주방.</summary>
        public List<CountData> kitchen = new List<CountData>();
        /// <summary>v4 마을 밭 칸마다 남은 자람 시간 (-1 빈 흙, 0 다 자람).</summary>
        public List<float> townBeds = new List<float>();
        /// <summary>v4 공방: 만드는 중인 가구 id(없으면 빈 문자열)·남은 시간(0 = 다 됨).</summary>
        public string workshopId = "";
        public float workshopLeft = -1f;
        /// <summary>마을 가꾸기: 지은 건물 수 (순서대로). 없으면 0.</summary>
        public int villageLevel;
        /// <summary>원두 등급 (2026-11-06). 없으면 0.</summary>
        public int beanGrade;
        /// <summary>단골 축하(2026-11-08): 지금까지 받은 축하 수 · 사장님이 쓴 모자("" = 없음).</summary>
        public int celebrationsDone;
        public string ownerHat = "";
        /// <summary>v6 정원 (2026-11-09): 밭마다 작물 id("" = 빈 밭) · 자란 판 수, 오늘의 특별 메뉴, 지금까지 한 영업 판 수.</summary>
        public List<CountData> shiftPlots = new List<CountData>();
        /// <summary>밭마다 이미 거둔 수 (일부만 거둔 밭, 2026-11-17). 없으면 0.</summary>
        public List<int> shiftPlotTaken = new List<int>();
        public string todaySpecial = "";
        public int shiftsPlayed;
        public int shiftBest;
    }

    /// <summary>꾸미는 공간: 카페(장사) / 사장님 집(규칙 없음).</summary>
    public enum CafeSpace { Cafe, Home }

    /// <summary>사장님 집에 놀러 온 단짝 (v3-M5). 누르면 사진.</summary>
    public class HomeVisitor
    {
        public GuestDef Guest;
        public Cell Cell;
        public float Remaining;
        public bool Photographed;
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
        /// <summary>떠날 때 정원 선물(하트 +1)을 받았음 → 화면에서 정원 벤치에 쉬었다 감 (2026-11-05).</summary>
        public bool GardenGift;
        /// <summary>서빙할 때 쓴 텃밭 재료 id (없으면 null) → 가격·하트 보너스.</summary>
        public string Ingredient;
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
        /// <summary>쓴 텃밭 재료 (결제 풍선에 아이콘).</summary>
        public string Ingredient;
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
    public partial class GameSession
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

        // ---- v3-M5 하우징
        /// <summary>사장님 집 바닥 (규칙 없음).</summary>
        public CafeLayout Home { get; private set; }
        /// <summary>지금 꾸미는(보는) 공간. 카페 장사는 집을 볼 때도 계속 돌아감.</summary>
        public CafeSpace EditSpace { get; private set; } = CafeSpace.Cafe;
        public CafeLayout EditLayout => EditSpace == CafeSpace.Home ? Home : Layout;
        private readonly Dictionary<CafeSpace, List<(CafeLayout layout, List<string> inv)>> _undo = new Dictionary<CafeSpace, List<(CafeLayout, List<string>)>>();
        private const int UndoMax = 30;
        private readonly HashSet<string> _interiors = new HashSet<string>();
        public string CafeInterior { get; private set; }
        public string HomeInterior { get; private set; }
        private readonly HashSet<string> _photos = new HashSet<string>();
        private readonly HashSet<string> _storiesRead = new HashSet<string>();
        private readonly HashSet<string> _setsDone = new HashSet<string>();
        public HomeVisitor Visitor { get; private set; }
        private float _visitTimer;
        /// <summary>세트를 처음 완성했을 때 (세트, 공간).</summary>
        public event Action<SetDef, CafeSpace> OnSetCompleted;

        /// <summary>바닥 단계 (0 = 시작 크기). 크기 = Config.expansion.sizes[FloorLevel].</summary>
        public int FloorLevel { get; private set; }

        /// <summary>손님 호감도 단계가 올랐을 때 (손님, 새 단계 1~3).</summary>
        public event Action<GuestDef, int> OnAffectionLevelUp;
        public IReadOnlyList<Dish> Dishes => _dishes;
        public int PendingOfflineCoins { get; private set; }

        /// <summary>v3-M4(직원·기구 업그레이드)에서 생김. 지금은 항상 1배·수동.</summary>
        public float PriceMultiplier => 1f;

        /// <summary>
        /// 화면이 손님 걷기를 그리고 있으면 true (CafeRoomView가 매 프레임 알려 줌). 그때는 손님이 의자에 실제로 앉은 순간(MarkArrived)
        /// 주문한다 — 바닥이 넓어져 걷는 시간이 2.5초보다 길어지면 앉기 전에 주문표가 먼저 뜨던 문제 (2026-11-04).
        /// 화면이 없으면(시뮬레이션·테스트) 예전처럼 walkInSeconds 뒤 주문.
        /// </summary>
        public bool ViewDrivesArrival { get; set; }

        /// <summary>화면에서 손님이 의자에 도착했을 때 부름 → 바로 주문.</summary>
        public void MarkArrived(Visit v)
        {
            if (v != null && v.Phase == VisitPhase.Walking && _visits.Contains(v)) PlaceOrder(v);
        }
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
            Layout = new CafeLayout(FloorWidth(FloorLevel), FloorDepth(FloorLevel), Config.favoriteRadius) { SideWalls = Config.sideWalls };
            if (TownEnabled && Config.town.windowWallSlots != null) foreach (var x in Config.town.windowWallSlots) Layout.BlockedWallX.Add(x);   // v4 카페 배경의 큰 창 앞 벽 칸
            if (ShiftMode) foreach (var sp in ShiftStations) Layout.Reserved.Add(new Cell(sp.x, sp.y));   // 카운터 기구 칸
            if (ShiftMode && CafeV6) foreach (var c in Config.cafeV6.blocked) Layout.Reserved.Add(new Cell(c.x, c.y));   // v6 배경 카운터 앞판
            if (ShiftMode)   // 사장님이 서는 칸은 비워 둠 (가구로 막으면 영업이 안 됨)
                foreach (var sp in ShiftStations)
                    if (sp.role != "counter") { var stand = Layout.StandCellBelow(new Cell(sp.x, sp.y)); if (stand.HasValue) Layout.KeepClear.Add(stand.Value); }
            _stationLevels.Clear();
            _staffLevels.Clear();
            _staffTimers.Clear();
            StaffLastActionAt.Clear();
            Home = new CafeLayout(Math.Max(1, Config.home.size), Math.Max(1, Config.home.size), Config.favoriteRadius) { SideWalls = Config.sideWalls };
            EditSpace = CafeSpace.Cafe;
            _undo.Clear();
            _interiors.Clear();
            _photos.Clear();
            _storiesRead.Clear();
            _tipsSeen.Clear();
            _setsDone.Clear();
            Visitor = null;
            _visitTimer = 0;
            foreach (var it in Config.interiors) if (it.price <= 0 && it.tokenCost <= 0) _interiors.Add(it.id);
            CafeInterior = HomeInterior = Config.interiors.Count > 0 ? Config.interiors[0].id : null;
            GardenLevel = 0;
            for (int i = 0; i < _garden.Length; i++) { _garden[i] = null; _plotLevels[i] = 1; _cropLeft[i] = -1f; }
            _ingredients.Clear();
            ResetShiftGarden();
            LoadKitchen(null);   // v4 주방·마을 손님 초기화 (저장이 있으면 아래에서 다시 채움)
            VillageLevel = 0;
            BeanGrade = 0;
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
                foreach (var t in Config.start.tableSets) PlaceTableLoaded(Layout, t);
                foreach (var f in Config.start.furniture) PlaceLoaded(Layout, f);
                PlaceStartWalls();
            }
            else
            {
                Coins = save.coins;
                PlaySeconds = save.playSeconds;
                Metrics = save.metrics ?? new PlayMetrics();
                Inventory = save.inventory ?? new List<string>();
                if (save.tableIds != null && save.tableIds.Count > 0) foreach (var t in save.tableIds) PlaceTableLoaded(Layout, t);
                else if (save.tables != null) foreach (var t in save.tables) PlaceTableLoaded(Layout, new PlacedData { id = TableId, x = t.x, y = t.y });
                if (save.placed != null) foreach (var p in save.placed) PlaceLoaded(Layout, p);
                if (save.homeTableIds != null && save.homeTableIds.Count > 0) foreach (var t in save.homeTableIds) PlaceTableLoaded(Home, t);
                else if (save.homeTables != null) foreach (var t in save.homeTables) Home.AddTable(new Cell(t.x, t.y), TableId);
                if (save.homePlaced != null) foreach (var p in save.homePlaced) PlaceLoaded(Home, p);
                if (save.interiors != null) foreach (var id in save.interiors) if (InteriorDefOf(id) != null) _interiors.Add(id);
                if (OwnsInterior(save.cafeInterior)) CafeInterior = save.cafeInterior;
                if (OwnsInterior(save.homeInterior)) HomeInterior = save.homeInterior;
                if (save.photos != null) foreach (var id in save.photos) _photos.Add(id);
                if (save.storiesRead != null) foreach (var k in save.storiesRead) _storiesRead.Add(k);
                if (save.tipsSeen != null) foreach (var k in save.tipsSeen) _tipsSeen.Add(k);
                GardenLevel = Math.Max(0, Math.Min(save.gardenLevel, MaxGardenLevel));
                if (save.garden != null)
                    for (int i = 0; i < save.garden.Count && i < _garden.Length; i++)
                    {
                        var g = Db.GetFurniture(save.garden[i]);
                        if (g != null && g.IsGarden) { if (i < OpenPlots) _garden[i] = g.id; else Inventory.Add(g.id); }
                    }
                if (save.gardenPlotLevels != null)
                    for (int i = 0; i < save.gardenPlotLevels.Count && i < _plotLevels.Length; i++)
                        _plotLevels[i] = Math.Max(1, Math.Min(MaxPlotLevel, save.gardenPlotLevels[i]));
                if (save.cropLeft != null)
                    for (int i = 0; i < save.cropLeft.Count && i < _cropLeft.Length; i++)
                        if (Db.GetFurniture(_garden[i])?.IsCrop == true) _cropLeft[i] = save.cropLeft[i];
                if (save.ingredients != null) foreach (var c in save.ingredients) if (!string.IsNullOrEmpty(c.id) && c.n > 0) _ingredients[c.id] = c.n;
                LoadShiftGarden(save);
                LoadKitchen(save.kitchen, save.townBeds);
                LoadWorkshop(save.workshopId, save.workshopLeft);
                VillageLevel = Math.Max(0, Math.Min(save.villageLevel, Config.village.projects.Count));
                BeanGrade = Math.Max(0, Math.Min(save.beanGrade, MaxBeanGrade));
                LoadDecor(Layout, save.walls, save.tabletops);
                LoadDecor(Home, save.homeWalls, save.homeTabletops);
                if (!save.wallsInit) PlaceStartWalls();   // 벽 장식이 그림에서 가구로 바뀌기 전 저장
                if (save.setsDone != null) foreach (var id in save.setsDone) _setsDone.Add(id);
                if (save.affection != null)
                    foreach (var a in save.affection)
                        if (!string.IsNullOrEmpty(a.id)) _affection[a.id] = new AffectionData { id = a.id, hearts = a.hearts, visits = a.visits };
                if (save.tokens != null) foreach (var t in save.tokens) if (!string.IsNullOrEmpty(t.id)) _tokens[t.id] = t.n;
                if (save.stations != null) foreach (var id in save.stations) if (Db.GetStation(id) != null) _ownedStations.Add(id);
                if (save.stationLevels != null) foreach (var c in save.stationLevels) if (Db.GetStation(c.id) != null) _stationLevels[c.id] = Math.Max(1, c.n);
                if (save.staffLevels != null) foreach (var c in save.staffLevels) if (StaffDefOf(c.id) != null && c.n > 0) _staffLevels[c.id] = c.n;
            }
            _townStageSeen = TownStage;      // 불러온 마을 단계는 알림 없이 (마을 넓히기, 2026-11-07)
            _tiersOpen = null; CheckFurnitureTiers();   // 가구 묶음도 불러온 상태 그대로(알림 없이) 맞춤
            _shiftMenusOpen = null; CheckShiftMenus();
            LoadCelebrations(save);                     // 단골 축하·사장님 모자 (2026-11-08)
        }

        private void LoadDecor(CafeLayout layout, List<PlacedData> walls, List<PlacedData> tops)
        {
            if (walls != null)
                foreach (var w in walls)
                    if (Db.GetFurniture(w.id)?.IsWall == true && !layout.PlaceWall(w.id, new Cell(w.x, w.y))) Inventory.Add(w.id);
            if (tops != null)
                foreach (var t in tops)
                    if (Db.GetFurniture(t.id)?.IsTabletop == true && !layout.PlaceTabletop(t.id, new Cell(t.x, t.y))) Inventory.Add(t.id);
        }

        /// <summary>시작 벽 장식 (예전 방 그림에 그려져 있던 메뉴판·시계·창문 등): 빈 벽 칸에만.</summary>
        private void PlaceStartWalls()
        {
            foreach (var w in Config.start.walls)
                if (Db.GetFurniture(w.id)?.IsWall == true) Layout.PlaceWall(w.id, new Cell(w.x, w.y));
            foreach (var w in Config.home.startWalls)
                if (Db.GetFurniture(w.id)?.IsWall == true) Home.PlaceWall(w.id, new Cell(w.x, w.y));
        }

        /// <summary>테이블(세트면 의자까지) 놓기. 세트 의자 칸이 막혀 있으면 테이블만 (의자는 보관함으로).</summary>
        private void PlaceTableLoaded(CafeLayout layout, PlacedData t)
        {
            var def = Db.GetFurniture(t.id) ?? Db.GetFurniture(TableId);
            if (def == null) return;
            var c = new Cell(t.x, t.y);
            if (def.IsTableSet)
            {
                if (layout.PlaceSet(def.id, c, SeatsOf(def), ExtrasOf(def))) return;
                // 세트가 통째로 안 들어가면 보관함으로 (2026-11-11 코드 검토: 의자 칸이 '사장님이 서는 칸'이 된 옛 저장에서
                // 테이블 한 칸만 놓이고 의자·옆 테이블이 말없이 사라졌음)
                Inventory.Add(def.id); return;
            }
            // 카운터·기구 칸(v6 배경 카운터 앞판 포함) 위에는 안 놓고 보관함으로 (2026-11-09 코드 검토: 옛 저장을 v6로 열면 테이블이 카운터 안에 놓였음)
            if (layout.Reserved.Contains(c) || layout.KeepClear.Contains(c) || !layout.InBounds(c)) { Inventory.Add(def.id); return; }
            layout.AddTable(c, def.id);
        }

        private static List<(int, int)> ExtrasOf(FurnitureDef def)
        {
            var list = new List<(int, int)>();
            if (def.extraTables != null) foreach (var e in def.extraTables) list.Add((e.dx, e.dy));
            return list;
        }

        private static List<(string, int, int)> SeatsOf(FurnitureDef def)
        {
            var list = new List<(string, int, int)>();
            foreach (var ch in def.chairs) list.Add((ch.id, ch.dx, ch.dy));
            return list;
        }

        private void PlaceLoaded(CafeLayout layout, PlacedData p)
        {
            if (Db.GetFurniture(p.id) == null) return;
            var c = new Cell(p.x, p.y);
            if (!layout.Place(p.id, c)) { Inventory.Add(p.id); return; }
            if (p.flip) layout.Flip(c);
            if (p.turn != 0) layout.SetTurn(c, p.turn);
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
            // 세트 의자는 테이블(tableIds)에서 다시 만들어지므로 따로 저장하지 않음
            foreach (var kv in Layout.Furniture) if (!Layout.IsSetChair(kv.Key)) s.placed.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y, flip = Layout.IsFlipped(kv.Key), turn = Layout.TurnOf(kv.Key) });
            foreach (var kv in Home.Furniture) if (!Home.IsSetChair(kv.Key)) s.homePlaced.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y, flip = Home.IsFlipped(kv.Key), turn = Home.TurnOf(kv.Key) });
            // 세트가 더 차지한 테이블 칸은 세트에서 다시 만들어지므로 빼고 저장
            foreach (var t in Layout.Tables) if (!Layout.IsSetExtraTable(t)) s.tableIds.Add(new PlacedData { id = Layout.TableIdAt(t) ?? TableId, x = t.X, y = t.Y });
            foreach (var t in Home.Tables) if (!Home.IsSetExtraTable(t)) s.homeTableIds.Add(new PlacedData { id = Home.TableIdAt(t) ?? TableId, x = t.X, y = t.Y });
            foreach (var kv in Layout.Walls) s.walls.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            foreach (var kv in Layout.Tabletops) s.tabletops.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            foreach (var kv in Home.Walls) s.homeWalls.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            foreach (var kv in Home.Tabletops) s.homeTabletops.Add(new PlacedData { id = kv.Value, x = kv.Key.X, y = kv.Key.Y });
            s.wallsInit = true;
            foreach (var t in Home.Tables) s.homeTables.Add(new CellData { x = t.X, y = t.Y });
            s.interiors.AddRange(_interiors);
            s.cafeInterior = CafeInterior;
            s.homeInterior = HomeInterior;
            s.photos.AddRange(_photos);
            s.storiesRead.AddRange(_storiesRead);
            s.tipsSeen.AddRange(_tipsSeen);
            s.celebrationsDone = _celebrationsDone; s.ownerHat = OwnerHat ?? "";
            s.setsDone.AddRange(_setsDone);
            foreach (var t in Layout.Tables) s.tables.Add(new CellData { x = t.X, y = t.Y });
            foreach (var a in _affection.Values) s.affection.Add(new AffectionData { id = a.id, hearts = a.hearts, visits = a.visits });
            foreach (var kv in _tokens) s.tokens.Add(new CountData { id = kv.Key, n = kv.Value });
            s.stations.AddRange(_ownedStations);
            s.floorLevel = FloorLevel + 1;
            foreach (var kv in _stationLevels) s.stationLevels.Add(new CountData { id = kv.Key, n = kv.Value });
            foreach (var kv in _staffLevels) s.staffLevels.Add(new CountData { id = kv.Key, n = kv.Value });
            s.gardenLevel = GardenLevel;
            foreach (var g in _garden) s.garden.Add(g ?? "");
            foreach (var l in _plotLevels) s.gardenPlotLevels.Add(l);
            foreach (var c in _cropLeft) s.cropLeft.Add(c);
            foreach (var kv in _ingredients) s.ingredients.Add(new CountData { id = kv.Key, n = kv.Value });
            SaveShiftGarden(s);
            SaveKitchen(s.kitchen, s.townBeds);
            s.workshopId = _craftId ?? ""; s.workshopLeft = _craftLeft;
            s.villageLevel = VillageLevel;
            s.beanGrade = BeanGrade;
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
            if (ShiftMode)   // v5: 손님·주문·기구는 영업(Shift)이 맡음 — v3 손님 입장·주문표는 안 돎
            {
                Shift.Tick(dt);
                TickHome(dt);
                for (int i = Payments.Count - 1; i >= 0; i--) { Payments[i].Remaining -= dt; if (Payments[i].Remaining <= 0) Payments.RemoveAt(i); }
                return;
            }
            for (int i = 0; i < MaxPlots; i++) if (_cropLeft[i] > 0f) _cropLeft[i] = Math.Max(0f, _cropLeft[i] - dt);   // 텃밭 자라기
            bool rush = IsRush;
            if (rush && !_wasRush) { Metrics.rushes++; OnRushStart?.Invoke(); }
            _wasRush = rush;

            // 손님 입장: 빈 좌석이 있으면 일정 간격으로
            var free = FreeSeats();
            if (free.Count > 0 && !IsCrowded && !TownGuests)   // v4: 손님은 마을로 옴 (카페 안은 꾸미기·머무는 곳), 운영 모드(v5)는 카페로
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
                else if (v.Phase == VisitPhase.Ordered && Config.guest.patienceSeconds > 0f && v.OrderedAt >= 0
                         && PlaySeconds - v.OrderedAt >= Config.guest.patienceSeconds)
                    LeaveUnserved(v);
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
            TickHome(dt);

            for (int i = _dishes.Count - 1; i >= 0; i--)
            {
                _dishes[i].Remaining -= dt;
                if (_dishes[i].Remaining <= 0) _dishes.RemoveAt(i);
            }

            TickTown(dt);   // v4 마을 (config.town.enabled일 때만)

            for (int i = Payments.Count - 1; i >= 0; i--)
            {
                Payments[i].Remaining -= dt;
                if (Payments[i].Remaining <= 0) Payments.RemoveAt(i);
            }
        }

        private bool IsPresent(string guestId) => _visits.Exists(v => v.Guest.id == guestId);

        private void SpawnGuest(List<Cell> freeSeats)
        {
            var candidates = Db.Guests.FindAll(g => IsGuestUnlocked(g) && !IsPresent(g.id));
            if (candidates.Count == 0 || freeSeats.Count == 0) return;
            var guest = PickWeighted(candidates);
            var seat = freeSeats[_rng.Next(freeSeats.Count)];
            _visits.Add(new Visit
            {
                Id = _nextId++,
                Guest = guest,
                Phase = VisitPhase.Walking,
                Seat = seat,
                PhaseRemaining = ViewDrivesArrival ? Math.Max(Config.guest.walkInSeconds, Config.guest.maxWalkSeconds) : Config.guest.walkInSeconds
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

        public double GuestWeight(GuestDef g)
        {
            double w = 1.0 + ThemeCount(g.theme) * Config.themeWeightPerItem;
            foreach (var set in Config.sets) if (set.theme == g.theme && IsSetComplete(set, Layout)) w += set.guestWeightBonus;   // 카페에서 완성한 세트 (v3-M5)
            return w;
        }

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
            // 텃밭 재료 (2026-11-05): 그 메뉴에 들어가는 재료가 있으면 1개 써서 가격·하트 보너스 (없으면 그냥 서빙)
            v.Ingredient = UseIngredientFor(v.Menu);
            if (v.Ingredient != null) coins = (int)Math.Round(coins * (1f + Config.garden.ingredientPriceBonus));
            Coins += coins;
            Metrics.guestsServed++;
            Metrics.coinsEarned += coins;
            if (v.FastServe) Metrics.fastServes++;
            if (v.Menu != null && v.Menu.StepCount > 1 && Metrics.firstRecipeAt < 0) Metrics.firstRecipeAt = PlaySeconds;
            var pay = new Payment { Seat = v.Seat, GuestId = v.Guest.id, Coins = coins, Fast = v.FastServe, Remaining = PaymentSeconds, Ingredient = v.Ingredient };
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
            foreach (var kv in Layout.AllItems())
            {
                if (Math.Abs(kv.Key.X - seat.X) > r || Math.Abs(kv.Key.Y - seat.Y) > r) continue;
                if (Db.GetFurniture(kv.Value)?.tag == g.favorite) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ 손님 단계적 등장 (2026-11-04)

        /// <summary>카페 소문 = 지금까지 받은 하트 합 (손님 단계적 등장 기준).</summary>
        public int Reputation => Metrics.heartsEarned;

        /// <summary>친구(호감도 2단계 이상)인 손님 수.</summary>
        public int FriendCount
        {
            get { int n = 0; foreach (var g in Db.Guests) if (AffectionLevel(g.id) >= 2) n++; return n; }
        }

        /// <summary>지금 손님 단계: 친구 수가 friendsNeeded[i] 이상인 가장 큰 i.</summary>
        public int GuestStage
        {
            get
            {
                var need = Config.guestStages.heartsNeeded;
                int rep = Reputation, stage = 0;
                for (int i = 1; i < need.Count; i++) if (rep >= need[i]) stage = i;
                return stage;
            }
        }

        public bool IsGuestUnlocked(GuestDef g) => g != null && g.unlockStage <= GuestStage;

        /// <summary>다음 단계에 필요한 소문 (마지막 단계면 -1).</summary>
        public int ReputationForNextStage
        {
            get { var need = Config.guestStages.heartsNeeded; int s = GuestStage; return s + 1 < need.Count ? need[s + 1] : -1; }
        }

        /// <summary>새 손님 무리가 왔을 때 (새 단계, 새로 온 손님 수).</summary>
        public event Action<int, int> OnGuestStageUp;

        private void CheckGuestStage(int before)
        {
            CheckTownStage();                                // 마을 넓히기도 소문으로 열림 (2026-11-07)
            CheckFurnitureTiers();                           // 새 가구 묶음도 소문으로 (2026-11-07)
            CheckShiftMenus();                               // 영업 새 메뉴도 소문으로 (2026-11-11)
            CheckCelebrations();                             // 단골 축하 (2026-11-08)
            int after = GuestStage;
            if (after <= before) return;
            int n = Db.Guests.FindAll(g => g.unlockStage > before && g.unlockStage <= after).Count;
            if (after >= 1 && Metrics.guestStage1At < 0) Metrics.guestStage1At = PlaySeconds;
            if (after >= 2 && Metrics.guestStage2At < 0) Metrics.guestStage2At = PlaySeconds;
            OnGuestStageUp?.Invoke(after, n);
        }

        /// <summary>서빙(결제) 때: 하트 = 기본 + 빠른 서빙 + 좋아하는 것 근처. 방문 전 단계에 따라 테마 재화.</summary>
        private void GiveAffection(Visit v, Payment pay)
        {
            var cfg = Config.affection;
            int stageBefore = GuestStage;
            var a = AffectionOf(v.Guest.id);
            int before = LevelForHearts(a.hearts);
            int hearts = cfg.heartBase + (v.FastServe ? cfg.heartFast : 0) + (v.FavoriteNearby ? cfg.heartFavorite : 0)
                         + (v.Ingredient != null ? Config.garden.ingredientHearts : 0);
            a.hearts += hearts;
            a.visits++;
            Metrics.heartsEarned += hearts;
            pay.Hearts = hearts;

            int tokens = before - 1 < cfg.tokensPerVisit.Count ? cfg.tokensPerVisit[before - 1] : 0;
            if (cfg.tokenEveryVisits > 1 && a.visits % cfg.tokenEveryVisits != 0) tokens = 0;
            if (tokens > 0 && UsesTokens && !string.IsNullOrEmpty(v.Guest.theme))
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
            CheckGuestStage(stageBefore);
        }

        /// <summary>디버그·테스트용: 테마 재화 추가.</summary>
        public void DebugAddTokens(string theme, int n) { if (!string.IsNullOrEmpty(theme)) _tokens[theme] = Math.Max(0, Tokens(theme) + n); }

        /// <summary>디버그용: 지금 카페에 있는 손님 모두에게 하트.</summary>
        public void DebugAddHearts(string guestId, int n) => AddHearts(guestId, n);

        /// <summary>하트 더하기 (호감도 단계·소문 갱신 포함).</summary>
        private void AddHearts(string guestId, int n)
        {
            int stageBefore = GuestStage;
            var a = AffectionOf(guestId);
            int before = LevelForHearts(a.hearts);
            a.hearts = Math.Max(0, a.hearts + n);
            if (n > 0) Metrics.heartsEarned += n;   // 디버그 하트도 소문에
            int after = LevelForHearts(a.hearts);
            var g = Db.GetGuest(guestId);
            if (after > before && g != null) OnAffectionLevelUp?.Invoke(g, after);
            CheckGuestStage(stageBefore);
        }

        // ------------------------------------------------------------------ 상위 가구 효과 (v3-M3)

        private float EffectSum(string effect)
        {
            float sum = 0;
            foreach (var kv in Layout.AllItems())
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

        /// <summary>기다림 정도 0..1 (주문 뒤 지난 시간 / 참을성). 참을성 0이면 늘 0. 화면이 말풍선 깜빡임에 씀.</summary>
        public float Impatience(Visit v)
        {
            float p = Config.guest.patienceSeconds;
            if (p <= 0f || v == null || v.Phase != VisitPhase.Ordered || v.OrderedAt < 0) return 0f;
            return (float)Math.Min(1.0, (PlaySeconds - v.OrderedAt) / p);
        }

        public bool IsImpatient(Visit v) => Impatience(v) >= Config.guest.patienceWarnRatio;

        /// <summary>서빙을 못 받고 돌아감 (2026-11-06): 주문표·만들던 것·선반 위 완성품을 치우고 떠남. 코인·하트 없음, 빈 그릇 없음, 다른 벌점 없음.</summary>
        private void LeaveUnserved(Visit v)
        {
            _tickets.RemoveAll(t => t.Visit == v);
            _visits.Remove(v);
            Metrics.guestsLeftUnserved++;
            OnGuestLeftUnserved?.Invoke(v);
        }

        public event Action<Visit> OnGuestLeftUnserved;

        /// <summary>먹고 떠남: 좌석에 빈 그릇을 남긴다 (치우면 팁, 안 치워도 잠시 뒤 사라짐).</summary>
        private void FinishVisit(Visit v)
        {
            _visits.Remove(v);
            // 정원 선물 (2026-11-05): 정원에 그 손님 테마 가구가 있으면 가끔 쉬었다 가며 하트 +1. 확률 0이면 난수도 안 씀(예전 결과 그대로)
            float gift = v.Guest != null ? GardenGiftChance(v.Guest.theme) : 0f;
            if (gift > 0f && _rng.NextDouble() < gift)
            {
                v.GardenGift = true;
                Metrics.gardenGifts++;
                AddHearts(v.Guest.id, Config.garden.giftHearts);
            }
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

        public int MaxFloorLevel
        {
            get
            {
                var e = Config.expansion;
                int n = e.depths != null && e.depths.Count > 0 ? e.depths.Count : e.sizes.Count;
                return Math.Max(0, n - 1);
            }
        }

        private static int Pick(List<int> list, int level, int fallback) =>
            list == null || list.Count == 0 ? fallback : list[Math.Max(0, Math.Min(level, list.Count - 1))];

        /// <summary>정사각형 바닥 크기 (예전 설정). 탑다운에선 FloorWidth·FloorDepth를 씀.</summary>
        public int FloorSize(int level) => Pick(Config.expansion.sizes, level, Config.grid.width);
        /// <summary>바닥 가로 칸 수 (탑다운: 고정 7).</summary>
        public int FloorWidth(int level) => CafeV6 ? 7 : Pick(Config.expansion.widths, level, FloorSize(level));
        /// <summary>바닥 깊이 칸 수 (탑다운: 넓히면 깊어짐 → 입구 쪽으로). v6 카페는 배경 그림 단계(11 · 14 · 18).</summary>
        public int FloorDepth(int level) => CafeV6 ? Pick(Config.cafeV6.depths, level, 11) : Pick(Config.expansion.depths, level, FloorSize(level));

        /// <summary>v6 '마을 속 카페' 배경을 쓰는지 (영업 모드일 때만).</summary>
        public bool CafeV6 => Config.cafeV6 != null && Config.cafeV6.enabled && Config.cafeV6.depths.Count > 0 && ShiftMode;
        /// <summary>영업 카운터 기구 칸: v6면 배경 그림의 카운터 기준.</summary>
        public List<ShiftStationSpot> ShiftStations => CafeV6 && Config.cafeV6.stations.Count > 0 ? Config.cafeV6.stations : Config.shift.stations;

        /// <summary>다음 바닥 크기로 넓히는 비용 (더 못 넓히면 -1).</summary>
        public int NextExpandCost => FloorLevel >= MaxFloorLevel ? -1 : Config.expansion.costs[Math.Min(FloorLevel + 1, Config.expansion.costs.Count - 1)];

        /// <summary>바닥을 한 단계 넓힌다 (앞쪽·입구 쪽으로). 놓인 것은 그대로.</summary>
        public bool Expand()
        {
            int cost = NextExpandCost;
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            FloorLevel++;
            _undo.Clear();   // 되돌리기가 바닥 크기까지 옛것으로 돌려 넓힌 줄이 사라졌음 (2026-11-17 코드 검토)
            Layout.Grow(FloorWidth(FloorLevel), FloorDepth(FloorLevel));
            Metrics.expansions++;
            if (Metrics.firstExpandAt < 0) Metrics.firstExpandAt = PlaySeconds;
            return true;
        }

        /// <summary>예전 저장(바닥 단계 없음): 놓인 테이블·가구가 모두 들어가는 가장 작은 단계.</summary>
        private int LevelFitting(SaveData save)
        {
            int nx = 0, ny = 0;
            void Need(int x, int y) { nx = Math.Max(nx, x + 1); ny = Math.Max(ny, y + 1); }
            if (save.tables != null) foreach (var t in save.tables) Need(t.x, t.y);
            if (save.tableIds != null)
                foreach (var t in save.tableIds)
                {
                    Need(t.x, t.y);
                    var d = Db.GetFurniture(t.id);
                    if (d != null && d.chairs != null) foreach (var ch in d.chairs) Need(t.x + ch.dx, t.y + ch.dy);
                    if (d != null && d.extraTables != null) foreach (var e in d.extraTables) Need(t.x + e.dx, t.y + e.dy);
                }
            if (save.placed != null) foreach (var p in save.placed) Need(p.x, p.y);
            for (int i = 0; i <= MaxFloorLevel; i++) if (FloorWidth(i) >= nx && FloorDepth(i) >= ny) return i;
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
            var up = Config.stationUpgrade;
            int lv = StationLevel(stationId);
            int extra = (up.extraSlotLevel > 0 && lv >= up.extraSlotLevel ? 1 : 0) + (up.secondExtraSlotLevel > 0 && lv >= up.secondExtraSlotLevel ? 1 : 0);
            return Math.Max(1, st.slots) + extra;
        }

        /// <summary>제조 시간 배율 = 1 − 레벨당 감소 × (레벨 − 1), 최소 0.3.</summary>
        public float StationCookMultiplier(string stationId) =>
            Math.Max(0.3f, 1f - Config.stationUpgrade.cookSpeedPerLevel * Math.Max(0, StationLevel(stationId) - 1));

        /// <summary>메뉴 가격 배율 = 1 + 레벨당 증가 × (첫 기구 레벨 − 1).</summary>
        public float PriceMultiplierFor(MenuDef m) =>
            m == null ? 1f : (1f + Config.stationUpgrade.priceBonusPerLevel * Math.Max(0, StationLevel(m.station) - 1))
                             * (m.station == Config.beans.station ? 1f + Config.beans.priceBonusPerGrade * BeanGrade : 1f);   // 원두 등급 (2026-11-06)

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
            if (ShiftMode && lv >= ShiftStaffMaxLevel) return -1;   // 영업 모드: 빠르기 상한에 닿으면 더 올려도 그대로라 안 팖 (2026-11-17 코드 검토: Lv8이 코인만 들고 '빠르기 90%' 그대로)
            return d == null || lv <= 0 || lv - 1 >= d.levelCosts.Count || lv >= d.intervals.Count ? -1 : d.levelCosts[lv - 1];
        }

        /// <summary>영업 모드 직원이 빠르기 상한(staffSpeedMax)에 닿는 레벨.</summary>
        public int ShiftStaffMaxLevel
        {
            get
            {
                var c = Config.shift;
                if (c == null || c.staffSpeedPerLevel <= 0f) return 1;
                return 1 + Math.Max(0, (int)Math.Ceiling((c.staffSpeedMax - c.staffSpeedRatio) / c.staffSpeedPerLevel - 1e-4));
            }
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
            if (d.job == StaffJob.Dish) return _dishes.Count > 0 && ClearDish(_dishes[0].Seat);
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
            Metrics.ticketsStarted++;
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

        public bool IsFurnitureUnlocked(FurnitureDef def) => def.unlockStage <= 0 && !LockedByTier(def.id);

        /// <summary>코인(상위 가구는 그 테마 재화도)이 충분한지.</summary>
        public bool CanAfford(FurnitureDef def) =>
            def != null && IsFurnitureUnlocked(def) && Coins >= PriceOf(def) && (!def.IsPremium || !UsesTokens || Tokens(def.theme) >= def.tokenCost);

        /// <summary>테마 재화를 쓰는지. v6 영업은 코인 하나 (기획 v6 8장) — 상위 가구도 코인만, 손님이 재화를 안 줌.</summary>
        public bool UsesTokens => !(ShiftMode && Config.shift.coinsOnly);

        /// <summary>
        /// 지금 가게·꾸미기 줄에 보일 가구. v6 '마을 속 카페'는 벽이 배경 그림이라 벽 장식이 안 보이고, 예전 정원 빈터도 없음 →
        /// 사도 안 보이는 것(벽 장식·정원 가구)은 안 팖 (2026-11-10).
        /// </summary>
        /// <summary>가게에 보이는 가구. v6 카페: 그림에 안 보이는 벽 장식·정원 가구를 빼고, 소문으로 아직 안 열린 묶음도 뺌
        /// (2026-11-17 코드 검토: 잠긴 숲·바다·레트로 가구가 값을 보여 주면서 [사기]만 회색이었고, 열리면 '들어왔어요' 알림이 엇갈렸음).</summary>
        public List<FurnitureDef> ShopFurniture
        {
            get
            {
                if (!(CafeV6 && EditSpace == CafeSpace.Cafe)) return Db.Furniture;
                if (_shopV6 == null || _shopV6Rep != Reputation)
                {
                    _shopV6Rep = Reputation;
                    _shopV6 = Db.Furniture.FindAll(f => !f.IsWall && !f.IsGarden && !LockedByTier(f.id));
                }
                return _shopV6;
            }
        }
        private List<FurnitureDef> _shopV6;
        private int _shopV6Rep = -1;

        /// <summary>가게 코인 값. 운영 모드는 장식만 shop 배수(ShopConfig), 좌석·테이블은 그대로.</summary>
        public int PriceOf(FurnitureDef def)
        {
            if (def == null) return 0;
            var sh = Config.shop;
            float decor = ShiftMode && sh.shiftDecorMultiplier > 0f ? sh.shiftDecorMultiplier : sh.decorMultiplier;
            float premium = ShiftMode && sh.shiftPremiumMultiplier > 0f ? sh.shiftPremiumMultiplier : sh.premiumMultiplier;
            float m = TownGuests || (!def.IsPremium && (def.IsSeat || def.IsTable)) ? 1f : def.IsPremium ? premium : decor;
            return (int)Math.Round(def.price * Math.Max(0f, m));
        }

        /// <summary>되팔 때 받는 코인 = 가게 값 × shop.sellRatio (내림).</summary>
        public int SellPrice(FurnitureDef def) => def == null ? 0 : (int)Math.Floor(PriceOf(def) * Math.Max(0f, Config.shop.sellRatio));

        /// <summary>
        /// 보관함의 가구 하나를 팖 (2026-11-08, 사용자 "자리 문제 고쳐줘": 카페·집이 차면 싼 장식을 빼고 상위 가구를 들일 길).
        /// 놓인 걸 바로 팔지 않고 [회수] → 보관함에서 [팔기] 두 단계 (잘못 눌러 파는 일 막기). 되돌리기는 비움 (판 걸 되돌려 공짜로 다시 놓는 것 막기).
        /// </summary>
        public bool SellFromInventory(string furnitureId)
        {
            int idx = Inventory.IndexOf(furnitureId);
            var def = Db.GetFurniture(furnitureId);
            if (idx < 0 || def == null) return false;
            Inventory.RemoveAt(idx);
            Coins += SellPrice(def);
            Metrics.itemsSold++;
            _undo.Clear();
            return true;
        }

        public int PriceOf(InteriorDef d) => d == null ? 0 : TownGuests ? d.price : (int)Math.Round(d.price * Math.Max(0f, Config.shop.interiorMultiplier));

        public bool Buy(string furnitureId)
        {
            var def = Db.GetFurniture(furnitureId);
            if (!CanAfford(def)) return false;
            Coins -= PriceOf(def);
            if (def.IsPremium)
            {
                if (UsesTokens) _tokens[def.theme] = Tokens(def.theme) - def.tokenCost;
                if (Metrics.firstPremiumAt < 0) Metrics.firstPremiumAt = PlaySeconds;
            }
            Inventory.Add(def.id);
            _undo.Clear();   // 되돌리기가 보관함을 통째로 옛것으로 돌려 산 가구가 코인째 사라졌음 (2026-11-17 코드 검토)
            Metrics.itemsBought++;
            if (Metrics.firstPurchaseAt < 0) Metrics.firstPurchaseAt = PlaySeconds;
            return true;
        }

        /// <summary>보관함의 가구를 그 칸에 놓을 수 있나. 벽 장식은 빈 벽 칸, 테이블 소품은 소품이 없는 테이블,
        /// 테이블 세트는 의자·옆 테이블 칸까지 빈 바닥, 나머지는 빈 바닥 (v3-M5 · 세트 2026-11-17).</summary>
        public bool CanPlaceFromInventory(string furnitureId, Cell cell)
        {
            var def = Db.GetFurniture(furnitureId);
            var L = EditLayout;
            if (def == null || def.IsGarden) return false;   // 정원 가구는 PlaceGarden으로 빈터에만
            return def.IsWall ? L.CanHang(cell) && L.WallAt(cell) == null
                : def.IsTabletop ? L.IsTable(cell) && L.TabletopAt(cell) == null
                : def.IsTableSet ? L.CanPlaceSet(cell, SeatsOf(def), ExtrasOf(def))
                : L.IsEmpty(cell);
        }

        /// <summary>보관함의 가구를 빈 칸에 놓는다. 테이블은 테이블 자리로.</summary>
        public bool PlaceFromInventory(int inventoryIndex, Cell cell)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Inventory.Count) return false;
            var def = Db.GetFurniture(Inventory[inventoryIndex]);
            var L = EditLayout;
            if (!CanPlaceFromInventory(Inventory[inventoryIndex], cell)) return false;
            PushUndo();
            if (def.IsWall) L.PlaceWall(def.id, cell);
            else if (def.IsTabletop) L.PlaceTabletop(def.id, cell);
            else if (def.IsTableSet) { if (!L.PlaceSet(def.id, cell, SeatsOf(def), ExtrasOf(def))) { DropUndo(); return false; } }
            else if (def.IsTable) L.AddTable(cell, def.id);
            else if (!L.Place(def.id, cell)) { DropUndo(); return false; }
            Inventory.RemoveAt(inventoryIndex);
            Metrics.furniturePlaced++;
            CheckSets();
            return true;
        }

        /// <summary>
        /// 벽 장식 바꿔 걸기 (2026-11-07 전체 확인: v4 카페 벽 자리가 4곳뿐인데 벽 장식은 16종 — 만든 장식이 창고에 쌓임).
        /// 들고 있는 벽 장식을 이미 걸린 자리에 걸면, 걸려 있던 것은 창고로 가고 새것이 걸림. 반환 = 바꿨는지.
        /// </summary>
        public bool SwapWall(int inventoryIndex, Cell cell)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Inventory.Count) return false;
            var def = Db.GetFurniture(Inventory[inventoryIndex]);
            var L = EditLayout;
            if (def == null || !def.IsWall || !L.CanHang(cell) || L.WallAt(cell) == null) return false;
            string id = Inventory[inventoryIndex];
            Inventory.RemoveAt(inventoryIndex);
            if (!Recall(cell)) { Inventory.Insert(inventoryIndex, id); return false; }
            Inventory.Add(id);
            return PlaceFromInventory(Inventory.Count - 1, cell);
        }

        /// <summary>손님이 앉아 있는 좌석, 또는 손님이 앉은 좌석을 살리고 있는 테이블은 옮기거나 치울 수 없다.</summary>
        public bool IsLocked(Cell c)
        {
            c = Norm(c);
            if (EditSpace == CafeSpace.Home) return Visitor != null && Visitor.Cell == c;   // 집: 단짝이 앉은 자리만
            if (Layout.IsWallSlot(c)) return false;   // 벽 장식은 언제든
            if (IsSeatTaken(c) || HasDish(c)) return true;
            if (!Layout.IsTable(c)) return false;
            foreach (var v in _visits)
                if (CafeLayout.IsAdjacent(v.Seat, c)) return true;
            return false;
        }

        /// <summary>세트 의자 칸은 그 세트의 테이블 칸으로 (의자를 눌러도 세트 전체를 고름).</summary>
        public Cell Norm(Cell c) => EditLayout.SetTableOf(c) ?? c;

        public bool MoveItem(Cell from, Cell to)
        {
            var L = EditLayout;
            from = Norm(from);
            if (L.IsWallSlot(from))   // 벽 장식은 다른 빈 벽 칸으로
            {
                if (!L.CanHang(to) || L.WallAt(to) != null || L.WallAt(from) == null) return false;
                PushUndo();
                L.MoveWall(from, to);
                Metrics.furnitureMoves++;
                return true;
            }
            bool ownCell = L.IsTable(from) && (L.SetTableOf(to) == from);   // 세트를 자기 의자 칸 쪽으로 한 칸 옮김
            if (IsLocked(from) || (!L.IsEmpty(to) && !ownCell)) return false;
            PushUndo();
            bool ok = L.IsTable(from) ? L.MoveTable(from, to) : L.Move(from, to);
            if (ok) Metrics.furnitureMoves++;
            else DropUndo();
            return ok;
        }

        /// <summary>놓인 가구·테이블을 보관함으로.</summary>
        public bool Recall(Cell cell)
        {
            var L = EditLayout;
            // 벽 장식, 테이블 소품(테이블보다 먼저, 손님이 앉아 있어도)은 언제든 보관 — 긴 테이블 둘째 칸의 소품도 그 칸에서
            if (L.WallAt(cell) != null) { PushUndo(); Inventory.Add(L.RemoveWall(cell)); return true; }
            if (L.TabletopAt(cell) != null) { PushUndo(); Inventory.Add(L.RemoveTabletop(cell)); return true; }
            cell = Norm(cell);
            if (L.TabletopAt(cell) != null) { PushUndo(); Inventory.Add(L.RemoveTabletop(cell)); return true; }
            if (IsLocked(cell)) return false;
            if (L.IsTable(cell))
            {
                PushUndo();
                string tid = L.TableIdAt(cell) ?? TableId;   // 세트면 세트째 보관함으로 (의자 포함)
                foreach (var ex in L.SetExtraTablesOf(cell)) { var top = L.TabletopAt(ex); if (top != null) Inventory.Add(top); }
                L.RemoveTable(cell);
                Inventory.Add(tid);
                return true;
            }
            if (L.FurnitureAt(cell) == null) return false;
            PushUndo();
            Inventory.Add(L.Remove(cell));
            return true;
        }

        /// <summary>테이블 가구 id (furniture.json의 kind = table).</summary>
        public string TableId
        {
            get
            {
                var t = Db.Furniture.Find(f => f.IsTable && !f.IsTableSet);   // 테이블만 (세트 아님)
                return t != null ? t.id : "table";
            }
        }

        /// <summary>칸에 있는 것의 가구 정의 (테이블 포함). 없으면 null.</summary>
        /// <summary>칸의 것: 벽 칸 = 벽 장식, 소품이 있는 테이블 = 소품(먼저 보관됨), 그 밖 = 테이블·바닥 가구.</summary>
        public FurnitureDef ItemAt(Cell c)
        {
            var L = EditLayout;
            if (L.IsWallSlot(c)) return Db.GetFurniture(L.WallAt(c));
            if (L.IsTable(c) && L.TabletopAt(c) != null) return Db.GetFurniture(L.TabletopAt(c));
            c = Norm(c);
            if (L.IsTable(c)) return Db.GetFurniture(L.TabletopAt(c) ?? L.TableIdAt(c) ?? TableId);
            return Db.GetFurniture(L.FurnitureAt(c));
        }

        // ------------------------------------------------------------------ 꾸미기 모드 (v3-M5): 뒤집기·되돌리기

        public bool Flip(Cell c)
        {
            if (EditLayout.FurnitureAt(c) == null || EditLayout.IsSetChair(c)) return false;   // 세트 의자는 테이블을 바라보는 방향이 정해져 있음
            PushUndo();
            EditLayout.Flip(c);
            Metrics.flips++;
            return true;
        }

        /// <summary>4방향 가구 돌리기 (2026-11-06). 그림만 바뀌고 규칙과 무관. 세트 의자는 테이블을 보는 방향이 정해져 있음.</summary>
        public bool Turn(Cell c)
        {
            if (EditLayout.FurnitureAt(c) == null || EditLayout.IsSetChair(c)) return false;
            PushUndo();
            EditLayout.Turn(c);
            Metrics.flips++;
            return true;
        }

        private void PushUndo()
        {
            if (!_undo.TryGetValue(EditSpace, out var stack)) _undo[EditSpace] = stack = new List<(CafeLayout, List<string>)>();
            stack.Add((EditLayout.Clone(), new List<string>(Inventory)));
            if (stack.Count > UndoMax) stack.RemoveAt(0);
        }

        private void DropUndo()
        {
            if (_undo.TryGetValue(EditSpace, out var stack) && stack.Count > 0) stack.RemoveAt(stack.Count - 1);
        }

        public int UndoCount => _undo.TryGetValue(EditSpace, out var stack) ? stack.Count : 0;

        /// <summary>
        /// 놓기·옮기기·보관·뒤집기를 하나 되돌린다 (구매는 되돌리지 않음). 카페에서 손님이 앉은 좌석이 사라지면 안 되돌림.
        /// </summary>
        public bool Undo()
        {
            if (!_undo.TryGetValue(EditSpace, out var stack) || stack.Count == 0) return false;
            var (layout, inv) = stack[stack.Count - 1];
            var now = EditLayout.Clone();
            var nowInv = new List<string>(Inventory);
            EditLayout.CopyFrom(layout);
            Inventory.Clear(); Inventory.AddRange(inv);
            if (EditSpace == CafeSpace.Cafe)
            {
                var seats = SeatCells();
                bool ok = _visits.TrueForAll(v => seats.Contains(v.Seat)) && _dishes.TrueForAll(d => seats.Contains(d.Seat));
                if (!ok)
                {
                    EditLayout.CopyFrom(now);
                    Inventory.Clear(); Inventory.AddRange(nowInv);
                    return false;
                }
            }
            stack.RemoveAt(stack.Count - 1);
            Metrics.undos++;
            return true;
        }

        // ------------------------------------------------------------------ 사장님 집 (v3-M5)

        public bool IsHomeUnlocked => FloorLevel >= Config.home.unlockFloorLevel;

        /// <summary>카페 ↔ 집. 집은 첫 확장 뒤 열림.</summary>
        public bool SetEditSpace(CafeSpace space)
        {
            if (space == CafeSpace.Home && !IsHomeUnlocked) return false;
            EditSpace = space;
            if (space == CafeSpace.Cafe) { Visitor = null; _visitTimer = 0; }
            return true;
        }

        /// <summary>아늑함 = 집 가구·테이블 분위기 합 + 집 인테리어 + 집에서 완성한 세트 보너스.</summary>
        public int Coziness
        {
            get
            {
                int sum = 0;
                foreach (var kv in Home.AllItems()) sum += Db.GetFurniture(kv.Value)?.atmosphere ?? 0;
                foreach (var t in Home.Tables) if (!Home.IsSetExtraTable(t)) sum += Db.GetFurniture(Home.TableIdAt(t) ?? TableId)?.atmosphere ?? 0;
                sum += InteriorDefOf(HomeInterior)?.atmosphere ?? 0;
                foreach (var set in Config.sets) if (IsSetComplete(set, Home)) sum += set.cozyBonus;
                return sum;
            }
        }

        /// <summary>아늑함으로 늘어나는 오프라인 상한 (시간). "사장님이 푹 쉬어서 가게를 오래 맡길 수 있다".</summary>
        public float OfflineBonusHours =>
            Config.home.cozyPerBonusHour <= 0 ? 0f : Math.Min(Config.home.maxBonusHours, Coziness / (float)Config.home.cozyPerBonusHour);

        public bool HasPhoto(string guestId) => guestId != null && _photos.Contains(guestId);
        public int PhotoCount => _photos.Count;

        /// <summary>집을 보고 있을 때만: 간격마다 단짝 한 명이 놀러 와 잠시 머묾.</summary>
        private void TickHome(float dt)
        {
            if (EditSpace != CafeSpace.Home) return;
            if (Visitor != null)
            {
                Visitor.Remaining -= dt;
                if (Visitor.Remaining <= 0) Visitor = null;
                return;
            }
            _visitTimer += dt;
            if (_visitTimer < Config.home.visitIntervalSeconds) return;
            _visitTimer = 0;
            var besties = Db.Guests.FindAll(g => AffectionLevel(g.id) >= MaxAffectionLevel && !IsPresent(g.id));
            if (besties.Count == 0) return;
            // 사진 아직 없는 단짝 먼저
            var fresh = besties.FindAll(g => !HasPhoto(g.id));
            var pool = fresh.Count > 0 ? fresh : besties;
            var guest = pool[_rng.Next(pool.Count)];
            var spots = new List<Cell>();
            foreach (var kv in Home.Furniture) if (Db.GetFurniture(kv.Value)?.IsSeat == true) spots.Add(kv.Key);
            if (spots.Count == 0)
                for (int x = 0; x < Home.Width; x++) for (int y = 0; y < Home.Height; y++) { var c = new Cell(x, y); if (Home.IsEmpty(c)) spots.Add(c); }
            if (spots.Count == 0) return;
            Visitor = new HomeVisitor { Guest = guest, Cell = spots[_rng.Next(spots.Count)], Remaining = Config.home.visitSeconds };
            Metrics.homeVisits++;
        }

        /// <summary>놀러 온 단짝을 누르면 사진 (처음이면 수첩에 기록). 새로 찍었으면 true.</summary>
        public bool TakePhoto()
        {
            if (Visitor == null || Visitor.Photographed) return false;
            Visitor.Photographed = true;
            Metrics.photosTaken++;
            return _photos.Add(Visitor.Guest.id);
        }

        /// <summary>디버그·테스트용: 단짝 방문 바로.</summary>
        public void DebugHomeVisit() { if (EditSpace == CafeSpace.Home) { Visitor = null; _visitTimer = Config.home.visitIntervalSeconds; TickHome(0.01f); } }

        // ------------------------------------------------------------------ 인테리어 (v3-M5)

        public InteriorDef InteriorDefOf(string id) => id == null ? null : Config.interiors.Find(x => x.id == id);
        public bool OwnsInterior(string id) => id != null && _interiors.Contains(id);

        public bool CanBuyInterior(InteriorDef d) =>
            d != null && !OwnsInterior(d.id) && Coins >= PriceOf(d) && (d.tokenCost <= 0 || Tokens(d.theme) >= d.tokenCost);

        public bool BuyInterior(string id)
        {
            var d = InteriorDefOf(id);
            if (!CanBuyInterior(d)) return false;
            Coins -= PriceOf(d);
            if (d.tokenCost > 0) _tokens[d.theme] = Tokens(d.theme) - d.tokenCost;
            _interiors.Add(id);
            return true;
        }

        /// <summary>지금 보는 공간(카페 또는 집)의 벽지·바닥을 바꾼다.</summary>
        public bool ApplyInterior(string id)
        {
            if (!OwnsInterior(id)) return false;
            if (EditSpace == CafeSpace.Home) HomeInterior = id; else CafeInterior = id;
            return true;
        }

        public string CurrentInterior => EditSpace == CafeSpace.Home ? HomeInterior : CafeInterior;

        // ------------------------------------------------------------------ 테마 세트 (v3-M5)

        public bool IsSetComplete(SetDef set, CafeLayout layout)
        {
            if (set == null || set.items.Count == 0) return false;
            foreach (var id in set.items)
            {
                bool found = false;
                foreach (var kv in layout.AllItems()) if (kv.Value == id) { found = true; break; }
                if (!found) return false;
            }
            return true;
        }

        /// <summary>세트에서 그 공간에 이미 놓인 가구 수.</summary>
        public int SetProgress(SetDef set, CafeLayout layout)
        {
            int n = 0;
            foreach (var id in set.items)
                foreach (var kv in layout.AllItems()) if (kv.Value == id) { n++; break; }
            return n;
        }

        public bool IsSetDone(string id) => _setsDone.Contains(id);

        private void CheckSets()
        {
            foreach (var set in Config.sets)
            {
                if (_setsDone.Contains(set.id)) continue;
                if (IsSetComplete(set, Layout)) { _setsDone.Add(set.id); OnSetCompleted?.Invoke(set, CafeSpace.Cafe); }
                else if (IsSetComplete(set, Home)) { _setsDone.Add(set.id); OnSetCompleted?.Invoke(set, CafeSpace.Home); }
            }
        }

        // ------------------------------------------------------------------ 정원 (C안, 2026-11-05)
        // 정원 가꾸기 단계마다 빈터가 열림(config.garden). 빈터에 정원 가구(kind=garden)를 놓으면 카페 분위기·테마 수에 더해짐.
        // 좌석·좋아하는 것과는 무관(손님은 실내에 앉음). 되돌리기 없음(빈터 하나씩이라 회수로 충분).

        public const int MaxPlots = 6;
        private readonly string[] _garden = new string[MaxPlots];
        public int GardenLevel { get; private set; }
        public int MaxGardenLevel => Math.Min(Config.garden.plotsPerLevel.Count, Config.garden.costs.Count);
        /// <summary>지금 열린 빈터 수.</summary>
        public int OpenPlots => GardenLevel <= 0 || Config.garden.plotsPerLevel.Count == 0 ? 0
            : Math.Min(MaxPlots, Config.garden.plotsPerLevel[Math.Min(GardenLevel, Config.garden.plotsPerLevel.Count) - 1]);
        /// <summary>다음 단계 비용 (-1 = 다 가꿈).</summary>
        public int NextGardenCost => GardenLevel >= MaxGardenLevel ? -1 : Config.garden.costs[GardenLevel];
        /// <summary>다음 단계에서 열리는 빈터 수 (-1 = 다 가꿈).</summary>
        public int NextGardenPlots => GardenLevel >= MaxGardenLevel ? -1 : Math.Min(MaxPlots, Config.garden.plotsPerLevel[GardenLevel]);

        public bool UpgradeGarden()
        {
            int cost = NextGardenCost;
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            GardenLevel++;
            return true;
        }

        // ------------------------------------------------------------------ 손님 이야기 (2026-11-06, 사용자 "이야기 거리 추가")
        // 친구(2단계) = '이야기', 단짝(3단계) = '편지'. 열리는 건 호감도 단계 그대로(새 규칙 없음), 읽었는지만 저장.
        public const int StoryFriend = 2, StoryBestie = 3;

        public bool HasStory(string guestId, int level) => guestId != null && AffectionLevel(guestId) >= level;
        public bool IsStoryRead(string guestId, int level) => _storiesRead.Contains(guestId + "." + level);
        public bool HasUnreadStory(string guestId) =>
            (HasStory(guestId, StoryFriend) && !IsStoryRead(guestId, StoryFriend)) || (HasStory(guestId, StoryBestie) && !IsStoryRead(guestId, StoryBestie));
        public int UnreadStories { get { int n = 0; foreach (var g in Db.Guests) { if (HasStory(g.id, StoryFriend) && !IsStoryRead(g.id, StoryFriend)) n++; if (HasStory(g.id, StoryBestie) && !IsStoryRead(g.id, StoryBestie)) n++; } return n; } }
        public void MarkStoryRead(string guestId, int level) { if (HasStory(guestId, level)) _storiesRead.Add(guestId + "." + level); }

        // ------------------------------------------------------------------ 처음 하는 사람 안내 (2026-11-06)
        // 지금 할 일 하나를 진행 기록(저장되는 Metrics)으로 정함 → 화면이 그 자리를 빨간 화살표로 가리킴. 다 하면 null. 규칙과 무관.
        //  tap_ticket(주문표 누르기) → serve(완성 선반 누르기) → decorate(꾸미기에서 가구 사기) → upgrade(가게에서 기구 올리기, 손님 8명 뒤)
        //  → map(첫 확장 뒤 지도 줄여 보기)

        public string GuideStep
        {
            get
            {
                bool waiting = false, ready = false;
                foreach (var t in _tickets) { if (t.State == TicketState.Waiting) waiting = true; else if (t.State == TicketState.Ready) ready = true; }
                if (Metrics.ticketsStarted == 0) return waiting ? "tap_ticket" : null;          // 손님이 주문할 때까지 조용히
                if (Metrics.guestsServed == 0) return ready ? "serve" : null;                    // 만드는 동안은 조용히
                if (Metrics.itemsBought == 0) return "decorate";
                if (Metrics.stationUpgrades == 0 && Metrics.guestsServed >= 8) return "upgrade";
                if (Metrics.stationUpgrades == 0) return null;
                if (!Metrics.mapViewed && FloorLevel >= 1) return "map";
                return null;
            }
        }

        /// <summary>지도를 줄여 봤다 (화면이 알려 줌) → 안내 마지막 단계 끝.</summary>
        public void MarkMapViewed() => Metrics.mapViewed = true;

        // ------------------------------------------------------------------ 지도 시설 (2026-11-06)
        // 카페 양옆 지도의 건물. 조건이 되면 열리고, 누르면 그 기능으로 (화면이 action을 보고 엶). 규칙 자체는 각 기능이 가짐.

        public FacilityDef FacilityDefOf(string id) => Config.map.facilities.Find(x => x.id == id);

        public bool IsFacilityOpen(FacilityDef f)
        {
            if (f == null) return false;
            switch (f.unlock)
            {
                case "floor": return FloorLevel >= f.unlockValue;
                case "garden": return GardenLevel >= f.unlockValue;
                case "guestStage": return GuestStage >= f.unlockValue;
                case "served": return Metrics.guestsServed >= f.unlockValue;
                default: return true;
            }
        }

        // ------------------------------------------------------------------ 원두 가게 (2026-11-06)
        public int BeanGrade { get; private set; }
        public int MaxBeanGrade => Config.beans.costs.Count;
        /// <summary>다음 등급 코인 (-1 = 최고 등급).</summary>
        public int NextBeanCost => BeanGrade >= MaxBeanGrade ? -1 : Config.beans.costs[BeanGrade];
        public int NextBeanTokens => BeanGrade >= MaxBeanGrade || BeanGrade >= Config.beans.tokenCosts.Count ? 0 : Config.beans.tokenCosts[BeanGrade];
        public bool RoasteryOpen { get { foreach (var f in Config.map.facilities) if (f.action == "roastery") return IsFacilityOpen(f); return true; } }

        public bool CanUpgradeBeans => NextBeanCost >= 0 && RoasteryOpen && Coins >= NextBeanCost && Tokens(Config.beans.tokenTheme) >= NextBeanTokens;

        public bool UpgradeBeans()
        {
            if (!CanUpgradeBeans) return false;
            Coins -= NextBeanCost;
            int tk = NextBeanTokens;
            if (tk > 0) _tokens[Config.beans.tokenTheme] = Tokens(Config.beans.tokenTheme) - tk;
            BeanGrade++;
            return true;
        }

        // ------------------------------------------------------------------ 마을 가꾸기 (2026-11-05, 후반 코인 쓸 곳)
        // 정원 아래 마을의 공사터에 건물을 정해진 순서로 하나씩 지음. 코인만 들고, 효과는 분위기 조금 + 보이는 마을.

        /// <summary>지은 건물 수 (0 ~ projects 수).</summary>
        public int VillageLevel { get; private set; }
        public int VillageCount => Config.village.projects.Count;
        /// <summary>다음에 지을 건물 (null = 다 지음).</summary>
        public VillageProjectDef NextVillage => VillageLevel < Config.village.projects.Count ? Config.village.projects[VillageLevel] : null;
        /// <summary>가게 창에 마을 줄을 보여 줄지 (바닥 확장 단계 기준).</summary>
        public bool VillageUnlocked => FloorLevel >= Config.village.unlockFloorLevel;
        public bool IsVillageBuilt(int index) => index >= 0 && index < VillageLevel;

        public bool BuildVillage()
        {
            var next = NextVillage;
            if (next == null || !VillageUnlocked || Coins < next.cost) return false;
            Coins -= next.cost;
            VillageLevel++;
            return true;
        }

        public string GardenAt(int plot) => plot >= 0 && plot < MaxPlots ? _garden[plot] : null;
        public bool IsPlotOpen(int plot) => plot >= 0 && plot < OpenPlots;
        public IEnumerable<string> GardenItems { get { foreach (var g in _garden) if (g != null) yield return g; } }

        /// <summary>보관함의 정원 가구를 열린 빈터에 놓는다.</summary>
        public bool PlaceGarden(int inventoryIndex, int plot)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Inventory.Count || !IsPlotOpen(plot) || _garden[plot] != null) return false;
            var def = Db.GetFurniture(Inventory[inventoryIndex]);
            if (def == null || !def.IsGarden) return false;
            _garden[plot] = def.id;
            Inventory.RemoveAt(inventoryIndex);
            Metrics.furniturePlaced++;
            return true;
        }

        public bool RecallGarden(int plot)
        {
            var id = GardenAt(plot);
            if (id == null) return false;
            _garden[plot] = null;
            _cropLeft[plot] = -1f;   // 심은 씨앗은 사라짐
            Inventory.Add(id);
            return true;
        }

        // ---- 빈터 다듬기 (2026-11-05): 코인 + 놓인 가구 테마의 재화 → 그 빈터의 정원 가구 분위기·테마·선물 확률이 커짐 (가구가 있어야 다듬음)
        private readonly int[] _plotLevels = { 1, 1, 1, 1, 1, 1 };
        public int MaxPlotLevel => 1 + Math.Min(Config.garden.plotLevelCoins.Count, Config.garden.plotLevelTokens.Count);
        public int PlotLevel(int plot) => plot >= 0 && plot < MaxPlots ? _plotLevels[plot] : 1;
        /// <summary>그 빈터를 다음 레벨로: 코인 (-1 = 최고 레벨).</summary>
        public int PlotUpgradeCoins(int plot) => !IsPlotOpen(plot) || PlotLevel(plot) >= MaxPlotLevel ? -1 : Config.garden.plotLevelCoins[PlotLevel(plot) - 1];
        /// <summary>그 빈터를 다음 레벨로: 재화 (PlotTokenTheme의 테마).</summary>
        public int PlotUpgradeTokens(int plot) => !IsPlotOpen(plot) || PlotLevel(plot) >= MaxPlotLevel ? -1 : Config.garden.plotLevelTokens[PlotLevel(plot) - 1];
        private static readonly string[] Themes = { "forest", "ocean", "retro" };

        /// <summary>그 빈터를 다듬을 때 쓰는 재화: 놓인 정원 가구의 테마 (테마가 없으면 지금 가장 많은 재화). 빈 빈터면 null.</summary>
        public string PlotTokenTheme(int plot)
        {
            var id = GardenAt(plot);
            if (id == null) return null;
            var t = Db.GetFurniture(id)?.theme;
            if (!string.IsNullOrEmpty(t)) return t;
            string best = Themes[0];
            foreach (var th in Themes) if (Tokens(th) > Tokens(best)) best = th;
            return best;
        }

        public bool CanUpgradePlot(int plot)
        {
            int c = PlotUpgradeCoins(plot), t = PlotUpgradeTokens(plot);
            var th = PlotTokenTheme(plot);
            return c >= 0 && th != null && Coins >= c && Tokens(th) >= t;
        }

        public bool UpgradePlot(int plot)
        {
            if (!CanUpgradePlot(plot)) return false;
            var th = PlotTokenTheme(plot);
            _tokens[th] = Tokens(th) - PlotUpgradeTokens(plot);
            Coins -= PlotUpgradeCoins(plot);
            _plotLevels[plot]++;
            return true;
        }

        private float PlotMultiplier(int plot) => 1f + Config.garden.atmosPerLevel * (PlotLevel(plot) - 1);

        /// <summary>그 테마 손님이 떠날 때 정원 선물(하트)을 받을 확률 = 같은 테마(또는 테마 없는) 정원 가구가 놓인 빈터 레벨 합 × giftChancePerLevel.</summary>
        public float GardenGiftChance(string theme)
        {
            int lv = 0;
            for (int i = 0; i < MaxPlots; i++)
            {
                if (_garden[i] == null) continue;
                var t = Db.GetFurniture(_garden[i])?.theme;
                if (string.IsNullOrEmpty(t) || t == theme) lv += _plotLevels[i];
            }
            return Math.Min(Config.garden.giftChanceMax, lv * Config.garden.giftChancePerLevel);
        }

        // ---- 텃밭 (2026-11-05, 사용자 "재배·수확으로 재화 쓸 곳") — 정원 빈터의 재배 밭: 심기(씨앗 = 재화/코인) → 자람 → 수확 → 재료
        private readonly float[] _cropLeft = { -1f, -1f, -1f, -1f, -1f, -1f };
        private readonly Dictionary<string, int> _ingredients = new Dictionary<string, int>();

        public FurnitureDef CropAt(int plot) { var d = Db.GetFurniture(GardenAt(plot)); return d != null && d.IsCrop ? d : null; }
        public bool IsPlanted(int plot) => CropAt(plot) != null && _cropLeft[plot] >= 0f;
        public bool IsRipe(int plot) => CropAt(plot) != null && _cropLeft[plot] == 0f;
        public float CropRemaining(int plot) => IsPlanted(plot) ? _cropLeft[plot] : -1f;
        /// <summary>자라는 단계: -1 안 심음, 0 막 심음 ~ 2 거의 다, 3 다 자람.</summary>
        public int CropStage(int plot)
        {
            var c = CropAt(plot);
            if (c == null || _cropLeft[plot] < 0f) return -1;
            if (_cropLeft[plot] == 0f) return 3;
            float done = 1f - _cropLeft[plot] / Math.Max(1f, c.growSeconds);
            return done < 0.34f ? 0 : done < 0.67f ? 1 : 2;
        }
        public int Ingredient(string id) => id != null && _ingredients.TryGetValue(id, out var n) ? n : 0;
        public IEnumerable<KeyValuePair<string, int>> Ingredients => _ingredients;
        public int HarvestAmount(int plot) => Config.garden.harvestBase + PlotLevel(plot) - 1;

        public bool CanPlant(int plot)
        {
            var c = CropAt(plot);
            if (c == null || _cropLeft[plot] >= 0f) return false;
            return c.seedTokens ? Tokens(c.theme) >= c.seedCost : Coins >= c.seedCost;
        }

        public bool Plant(int plot)
        {
            if (!CanPlant(plot)) return false;
            var c = CropAt(plot);
            if (c.seedTokens) _tokens[c.theme] = Tokens(c.theme) - c.seedCost; else Coins -= c.seedCost;
            _cropLeft[plot] = Math.Max(1f, c.growSeconds);
            Metrics.cropsPlanted++;
            return true;
        }

        /// <summary>다 자란 밭을 수확: 재료 +HarvestAmount, 밭은 다시 빈 흙(다시 심어야 함). 반환 = 얻은 수 (0 = 못 함).</summary>
        public int Harvest(int plot)
        {
            if (!IsRipe(plot)) return 0;
            var c = CropAt(plot);
            int n = HarvestAmount(plot);
            _ingredients[c.crop] = Ingredient(c.crop) + n;
            _cropLeft[plot] = -1f;
            Metrics.cropsHarvested++;
            return n;
        }

        /// <summary>그 메뉴에 들어가는 재료 중 가진 것 하나를 씀 (가장 많이 가진 것부터). 없으면 null.</summary>
        private string UseIngredientFor(MenuDef menu)
        {
            if (menu == null || Config.garden.ingredients == null) return null;
            string best = null;
            foreach (var ing in Config.garden.ingredients)
                if (ing.menus != null && ing.menus.Contains(menu.id) && Ingredient(ing.id) > 0 && (best == null || Ingredient(ing.id) > Ingredient(best))) best = ing.id;
            if (best == null) return null;
            _ingredients[best]--;
            Metrics.ingredientsUsed++;
            return best;
        }

        public void DebugGrowCrops() { for (int i = 0; i < MaxPlots; i++) if (_cropLeft[i] > 0f) _cropLeft[i] = 0f; }

        public bool MoveGarden(int from, int to)
        {
            if (GardenAt(from) == null || !IsPlotOpen(to) || _garden[to] != null) return false;
            _garden[to] = _garden[from]; _garden[from] = null;
            _cropLeft[to] = _cropLeft[from]; _cropLeft[from] = -1f;
            Metrics.furnitureMoves++;
            return true;
        }

        // ------------------------------------------------------------------ 분위기·테마 (v3-M2)

        /// <summary>카페 분위기 점수 = 놓인 가구와 테이블의 atmosphere 합.</summary>
        public int Atmosphere
        {
            get
            {
                int sum = 0;
                foreach (var kv in Layout.AllItems()) sum += Db.GetFurniture(kv.Value)?.atmosphere ?? 0;
                foreach (var t in Layout.Tables) if (!Layout.IsSetExtraTable(t)) sum += Db.GetFurniture(Layout.TableIdAt(t) ?? TableId)?.atmosphere ?? 0;
                sum += InteriorDefOf(CafeInterior)?.atmosphere ?? 0;   // 벽지·바닥 (v3-M5)
                for (int i = 0; i < MaxPlots; i++)   // 정원 (C안) — 빈터 레벨만큼 커짐
                    if (_garden[i] != null) sum += (int)Math.Round((Db.GetFurniture(_garden[i])?.atmosphere ?? 0) * PlotMultiplier(i));
                for (int i = 0; i < VillageLevel && i < Config.village.projects.Count; i++) sum += Config.village.projects[i].atmosphere;   // 마을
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
            foreach (var kv in Layout.AllItems()) if (Db.GetFurniture(kv.Value)?.theme == theme) n++;
            for (int i = 0; i < MaxPlots; i++)   // 정원 (C안): 빈터 레벨만큼 센다 (Lv3 = 가구 3개 몫)
                if (_garden[i] != null && Db.GetFurniture(_garden[i])?.theme == theme) n += _plotLevels[i];
            var it = InteriorDefOf(CafeInterior);
            if (it != null && it.theme == theme) n += it.bonusThemeItems;   // 테마 인테리어 (v3-M5)
            return n;
        }

        // ------------------------------------------------------------------ 오프라인 (자동화 = v3-M4)

        /// <summary>최근 온라인 분당 코인 추정 (오프라인 수익 계산용).</summary>
        public double OnlineCoinsPerMinute => PlaySeconds < 60 ? 0 : Metrics.coinsEarned / (PlaySeconds / 60.0);

        public int CalculateOffline(double elapsedSeconds)
        {
            // 집의 아늑함만큼 오프라인 상한이 늘어남 (v3-M5)
            var cfg = new OfflineConfig { efficiency = Config.offline.efficiency, capHours = Config.offline.capHours + OfflineBonusHours, requiresAutomation = Config.offline.requiresAutomation };
            PendingOfflineCoins = OfflineIncome.Calculate(elapsedSeconds, IsAutomated, OnlineCoinsPerMinute, cfg);
            GrowTownBedsOffline(elapsedSeconds);   // v4: 마을 밭은 꺼 둔 동안에도 자람 (코인과 별개)
            WorkshopOffline(elapsedSeconds);       // v4: 공방도 꺼 둔 동안 진행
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
        /// <summary>
        /// 빠른 상태 (2026-11-06, Unity 확인용): 1 = 중반(카페 한 번 넓힘·토핑대·기구 Lv3·알바 둘·정원 1단계·첫 손님 무리 친구),
        /// 2 = 후반(가장 넓게·기구 Lv6·직원 셋 Lv4·정원 6곳(텃밭 둘 심음)·소문 2단계·단짝 몇·원두 2등급·마을 4채).
        /// 규칙을 건너뛰지 않고 실제 구매 함수로 사서 만듦(코인·재화만 디버그로 채움) → 화면이 실제와 같은 상태를 봄.
        /// </summary>
        public void DebugPreset(int level)
        {
            void Coin(long n) => Coins += n;
            Coin(level >= 2 ? 3_000_000 : 60_000);
            foreach (var th in new[] { "forest", "ocean", "retro" }) DebugAddTokens(th, level >= 2 ? 3000 : 100);
            for (int i = 0; i < (level >= 2 ? 9 : 1); i++) Expand();
            foreach (var st in Db.Stations) if (!OwnsStation(st.id)) BuyStation(st.id);
            int stLv = level >= 2 ? 6 : 3;
            foreach (var st in Db.Stations) while (StationLevel(st.id) < stLv && UpgradeStation(st.id)) { }
            int staffN = level >= 2 ? Config.staff.Count : 2, staffLv = level >= 2 ? 4 : 1;
            for (int k = 0; k < staffN && k < Config.staff.Count; k++)
            {
                var d = Config.staff[k];
                if (StaffLevel(d.id) <= 0) Hire(d.id);
                while (StaffLevel(d.id) < staffLv && UpgradeStaff(d.id)) { }
            }
            for (int i = 0; i < (level >= 2 ? 3 : 1); i++) UpgradeGarden();
            string[] items = level >= 2 ? new[] { "strawberry_patch", "camp_tent", "shell_fountain", "wheat_field", "swing_tree", "fruit_stall" } : new[] { "flower_patch" };
            for (int p = 0; p < items.Length && p < OpenPlots; p++)
            {
                if (GardenAt(p) != null || !Buy(items[p])) continue;
                PlaceGarden(Inventory.IndexOf(items[p]), p);
                if (Db.GetFurniture(items[p])?.IsCrop == true) Plant(p);
            }
            if (level >= 2) { UpgradePlot(0); UpgradePlot(1); }
            // 손님: 중반 = 첫 무리 친구, 후반 = 소문 2단계까지 + 첫 무리 단짝
            int friendH = Config.affection.levelHearts.Count > 1 ? Config.affection.levelHearts[1] : 20;
            int bestieH = Config.affection.levelHearts.Count > 2 ? Config.affection.levelHearts[2] : 180;
            foreach (var g in Db.Guests)
            {
                if (g.unlockStage > (level >= 2 ? 2 : 0)) continue;
                int want = level >= 2 && g.unlockStage == 0 ? bestieH : friendH;
                if (Hearts(g.id) < want) AddHearts(g.id, want - Hearts(g.id));
            }
            if (level >= 2)
            {
                var need = Config.guestStages.heartsNeeded;
                var first = Db.Guests.Find(x => x.unlockStage == 0);
                if (first != null && need.Count > 2 && Reputation < need[2]) AddHearts(first.id, need[2] - Reputation);
                while (BeanGrade < 2 && UpgradeBeans()) { }
                for (int i = 0; i < 4 && BuildVillage(); i++) { }
            }
            // 진행 기록도 그 단계답게 (일꾼 사무소 '손님 30명' 조건·처음 안내가 다시 뜨지 않게)
            Metrics.guestsServed = Math.Max(Metrics.guestsServed, level >= 2 ? 2000 : 60);
            Metrics.ticketsStarted = Math.Max(Metrics.ticketsStarted, Metrics.guestsServed);
            if (level >= 2) Metrics.mapViewed = true;
            Coins = level >= 2 ? 50_000 : 3_000;   // 사고 남은 돈은 맞춰 둠 (다음 목표를 사 볼 수 있게)
        }

    }
}

using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v6 영업 한 판 (docs/game-design-v6.md 4장 · 10장 '1분 확인판', 2026-11-09).
    /// 사장님이 하는 일은 두 가지: 나르기(픽업대 → 손님) + 음료 내리기(머신 앞에서 꾹 → 선에 맞춰 떼기).
    /// 손님은 알아서 들어와 앉고 바로 주문 말풍선을 띄움. 쿠키 같은 음식은 주방이 알아서 만들어 픽업대에 올림.
    /// 인내심(초록 → 노랑 → 빨강)을 보고 누구부터 줄지 고르는 게 판단. 초록에 주면 콤보 +1, 빨강이면 끊김 · 팁 없음.
    /// v5(앉히기·주문받기·기구 켜기·할 일 줄)는 걷어냄 — 커밋 d29ab99에 있음.
    /// 걷는 시간이 곧 게임이라 사장님 위치·이동은 규칙(여기)에 있음. 화면은 이 값을 그대로 그림.
    /// </summary>
    public enum ShiftPhase { Ready, Open, Closing, Result }

    public enum ShiftGuestState { AtDoor, Walking, Waiting, Eating, Gone }

    /// <summary>음료 판정. 음식(주방)은 Good과 같게 침.</summary>
    public enum PourGrade { None, Good, Perfect, Spill }

    /// <summary>인내심 색 (남은 비율): 초록 ≥ patienceGreen, 빨강 &lt; patienceRed.</summary>
    public enum PatienceBand { Green, Yellow, Red }

    public enum OwnerGoal { None, Move, Machine, Pickup, Seat }

    public class ShiftGuest
    {
        public int Id;
        public GuestDef Guest;
        public ShiftGuestState State;
        public int DoorSlot = -1;
        public Cell Seat;
        /// <summary>걷기·먹기 남은 시간.</summary>
        public float Timer;
        /// <summary>문 앞에 온 뒤 기다린 시간 (Patience가 차면 그냥 감).</summary>
        public float Waited;
        /// <summary>이 손님의 인내심 (초). 좋아하는 소품 곁이면 더 김.</summary>
        public float Patience = 30f;
        public string Menu;
        /// <summary>오늘의 특별 메뉴를 시킴 (재료 1개를 이미 씀 — 못 받고 가면 돌려줌).</summary>
        public bool Special;
        public bool Favorite;
        public bool Unserved;

        public float PatienceLeft => Patience <= 0f ? 1f : Math.Max(0f, 1f - Waited / Patience);
    }

    public class HeldItem
    {
        public string Menu;
        public PourGrade Grade;
    }

    public class ShiftSeat
    {
        public Cell Cell;
        public ShiftGuest Guest;
        public bool Dirty;
    }

    public class KitchenJob
    {
        public string Menu;
        public float Remaining;
        public float Total;
    }

    /// <summary>한 번 서빙한 결과 (화면 이펙트·소리용).</summary>
    public class ServeResult
    {
        public ShiftGuest Guest;
        public int Coins, Tip, Hearts, Combo;
        public bool Special;
        /// <summary>직원이 건넴 (콤보는 그대로, 팁은 적게).</summary>
        public bool ByStaff;
        public PourGrade Grade;
        public PatienceBand Band;
    }

    public class ShiftStats
    {
        public int Served, LeftUnserved, Coins, Tips, Hearts, BestCombo, Favorites, Perfects, Spills, Stars, Specials;
        /// <summary>직원이 한 일 (건넨 수 · 치운 그릇).</summary>
        public int StaffServed, StaffCleaned;
        /// <summary>별 목표 3개 (2026-11-10): 놓친 손님 · 최고 콤보 · 완벽 잔. 목표 설정이 없으면 예전처럼 코인 기준.</summary>
        public bool StarMissed, StarCombo, StarPerfect;
        /// <summary>이 판 코인이 내 최고 기록을 넘음 (PrevBest = 넘기 전 기록).</summary>
        public bool NewBest;
        public int PrevBest;
    }

    public partial class Shift
    {
        private readonly GameSession S;
        private readonly Random _rng;
        private ShiftConfig C => S.Config.shift;
        private CafeLayout L => S.Layout;

        public ShiftPhase Phase { get; private set; } = ShiftPhase.Ready;
        public float TimeLeft { get; private set; }
        public float Elapsed { get; private set; }
        public int ShiftCount { get; private set; }
        public ShiftStats Stats { get; private set; } = new ShiftStats();

        public readonly List<ShiftGuest> Guests = new List<ShiftGuest>();
        public readonly Dictionary<Cell, ShiftSeat> Seats = new Dictionary<Cell, ShiftSeat>();
        public readonly List<KitchenJob> Kitchen = new List<KitchenJob>();
        /// <summary>픽업대 위에 다 된 음식.</summary>
        public readonly List<string> Pickup = new List<string>();

        public Cell MachineCell { get; private set; }
        public Cell PickupCell { get; private set; }
        public Cell KitchenCell { get; private set; }
        public bool HasMachine { get; private set; }
        public bool HasPickup { get; private set; }

        // ---- 사장님
        /// <summary>사장님 위치 (칸 단위, 칸 가운데 = x + 0.5, y + 0.5).</summary>
        public double OwnerX { get; private set; }
        public double OwnerY { get; private set; }
        public Cell OwnerCell => new Cell((int)Math.Floor(OwnerX), (int)Math.Floor(OwnerY));
        public readonly List<Cell> OwnerPath = new List<Cell>();
        public readonly List<HeldItem> Hands = new List<HeldItem>();
        public OwnerGoal Goal { get; private set; }
        public Cell GoalCell { get; private set; }
        /// <summary>도착해서 일하는 중 남은 시간.</summary>
        public float Working { get; private set; }
        public bool OwnerFacingRight { get; private set; }
        public bool OwnerFacingAway { get; private set; }
        public double OwnerTraveled { get; private set; }

        // ---- 음료 내리기
        /// <summary>잔에 찬 양 (0..1, 선 = pourLine). 손을 떼도 모자라면 잔이 머신에 남아 이어서 내림.</summary>
        public float PourFill { get; private set; }
        public bool Pouring { get; private set; }
        /// <summary>넘친 뒤 잔을 새로 놓는 시간.</summary>
        public float PourBlocked { get; private set; }

        public int Combo { get; private set; }
        private float _spawnTimer;
        private int _nextId = 1;
        private int _waveIndex = -1;

        public event Action<ServeResult> OnServed;
        public event Action<PourGrade> OnPoured;
        /// <summary>콤보가 끊김 (끊기기 전 콤보 수). 1 이하는 안 알림.</summary>
        public event Action<int> OnComboBroken;
        public event Action<ShiftGuest> OnGuestLeftUnserved;
        public event Action<Cell> OnCleaned;
        public event Action<ShiftStats> OnFinished;

        public Shift(GameSession s, Random rng)
        {
            S = s; _rng = rng;
            ReadStations();
            PlaceOwnerHome();
        }

        public int HandsMax => Math.Max(1, C.hands);
        public float OwnerSpeed => Math.Max(0.5f, C.ownerCellsPerSecond);
        public bool IsOpen => Phase == ShiftPhase.Open || Phase == ShiftPhase.Closing;

        // ================================================================ 영업 시작·끝

        public bool Start()
        {
            if (IsOpen) return false;
            Guests.Clear(); Seats.Clear(); Hands.Clear(); OwnerPath.Clear(); Kitchen.Clear(); Pickup.Clear();
            Goal = OwnerGoal.None; Working = 0f; Combo = 0;
            PourFill = 0f; Pouring = false; PourBlocked = 0f;
            Stats = new ShiftStats();
            ReadStations();
            PlaceOwnerHome();
            var reach = Reachable();
            foreach (var c in S.SeatCells()) if (SeatReachable(c, reach)) Seats[c] = new ShiftSeat { Cell = c };   // 길이 막힌 자리엔 손님을 안 앉힘 (못 받고 돌려보내지 않게)
            PlaceStaff();
            TimeLeft = Math.Max(10f, C.shiftSeconds);
            Elapsed = 0f;
            _waveIndex = -1;
            Phase = ShiftPhase.Open;
            ShiftCount++;
            return true;
        }

        /// <summary>결과를 보고 닫음 → 다음 영업 준비 (꾸미기·사기는 이때).</summary>
        public void Dismiss() { if (Phase == ShiftPhase.Result) { Phase = ShiftPhase.Ready; Staff.Clear(); } }   // 직원은 결과 창이 떠 있는 동안 그 자리에 서 있다가 닫으면 퇴근

        private void ReadStations()
        {
            HasMachine = HasPickup = false;
            foreach (var sp in S.ShiftStations)
            {
                var c = new Cell(sp.x, sp.y);
                switch (sp.role)
                {
                    case "machine": MachineCell = c; HasMachine = true; break;
                    case "pickup": PickupCell = c; HasPickup = true; break;
                    case "kitchen": KitchenCell = c; break;
                }
            }
            if (!HasPickup) { PickupCell = KitchenCell; HasPickup = S.ShiftStations.Exists(x => x.role == "kitchen"); }
        }

        /// <summary>사장님 대기 자리: 머신 앞에서 가장 가까운 걸을 수 있는 칸.</summary>
        private Cell OwnerHome =>
            NearestWalk(HasMachine ? new Cell(MachineCell.X, MachineCell.Y + (S.CafeV6 ? 2 : 1)) : new Cell(L.Width / 2, L.Height - 1));

        /// <summary>want에서 가장 가까운 걸을 수 있는 칸.</summary>
        private Cell NearestWalk(Cell want)
        {
            Cell best = new Cell(L.Width / 2, L.Height); int bd = int.MaxValue;
            for (int y = 0; y <= L.Height; y++)
                for (int x = 0; x < L.Width; x++)
                {
                    var c = new Cell(x, y);
                    if (!Walk(c)) continue;
                    int d = Math.Abs(c.X - want.X) + Math.Abs(c.Y - want.Y);
                    if (d < bd) { bd = d; best = c; }
                }
            return best;
        }

        /// <summary>사장님 대기 자리에서 걸어서 닿는 칸들.</summary>
        private HashSet<Cell> Reachable()
        {
            var seen = new HashSet<Cell>(); var q = new Queue<Cell>();
            var h = OwnerHome;
            seen.Add(h); q.Enqueue(h);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                {
                    var n = new Cell(c.X + dx, c.Y + dy);
                    if (n.X < 0 || n.X >= L.Width || n.Y < 0 || n.Y > L.Height || seen.Contains(n) || !Walk(n)) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
            return seen;
        }

        private static bool SeatReachable(Cell seat, HashSet<Cell> reach) =>
            reach.Contains(new Cell(seat.X - 1, seat.Y)) || reach.Contains(new Cell(seat.X + 1, seat.Y))
            || reach.Contains(new Cell(seat.X, seat.Y + 1)) || reach.Contains(new Cell(seat.X, seat.Y - 1));

        /// <summary>
        /// 가구에 길이 막혀 사장님이 못 가는 자리 수 (2026-11-10). 영업 전 화면이 알려 줌 — 이런 자리는 영업 때 손님이 안 앉음.
        /// 머신·픽업대 앞 칸은 CafeLayout.KeepClear라 가구로 못 막음.
        /// </summary>
        public int UnreachableSeatCount()
        {
            var reach = Reachable(); int n = 0;
            foreach (var c in S.SeatCells()) if (!SeatReachable(c, reach)) n++;
            return n;
        }

        private void PlaceOwnerHome() { var h = OwnerHome; OwnerX = h.X + 0.5; OwnerY = h.Y + 0.5; }

        private void Finish()
        {
            Hands.Clear(); OwnerPath.Clear(); Goal = OwnerGoal.None; Pouring = false;
            Stats.Stars = 0;
            var goals = C.starGoals;
            if (goals != null && goals.enabled)
            {
                Stats.StarMissed = Stats.LeftUnserved <= goals.maxMissed && Stats.Served > 0;
                Stats.StarCombo = Stats.BestCombo >= goals.combo;
                Stats.StarPerfect = Stats.Perfects >= goals.perfects;
                Stats.Stars = (Stats.StarMissed ? 1 : 0) + (Stats.StarCombo ? 1 : 0) + (Stats.StarPerfect ? 1 : 0);
            }
            else for (int i = 0; i < C.starCoins.Count; i++) if (Stats.Coins >= C.starCoins[i]) Stats.Stars = i + 1;
            Stats.PrevBest = S.ShiftBestCoins;
            Stats.NewBest = S.RecordShiftCoins(Stats.Coins);
            S.OnShiftFinished();          // 정원이 한 판만큼 자람
            Phase = ShiftPhase.Result;
            OnFinished?.Invoke(Stats);
        }

        // ================================================================ 시간

        public void Tick(float dt)
        {
            if (!IsOpen) return;
            Elapsed += dt;
            if (Phase == ShiftPhase.Open)
            {
                TimeLeft -= dt;
                if (TimeLeft <= 0f) { TimeLeft = 0f; Phase = ShiftPhase.Closing; }
                else TickSpawn(dt);
            }
            TickGuests(dt);
            TickKitchen(dt);
            TickPour(dt);
            TickOwner(dt);
            TickStaff(dt);
            if (Phase == ShiftPhase.Closing && !Guests.Exists(g => g.State != ShiftGuestState.Gone)) Finish();
        }

        // ================================================================ 손님 오기 (4-5 템포 표 = config.shift.waves)

        /// <summary>지금 구간 (없으면 새 손님 없음 = 마무리).</summary>
        public ShiftWave CurrentWave
        {
            get
            {
                foreach (var w in C.waves) if (Elapsed >= w.from && Elapsed < w.to) return w;
                return null;
            }
        }

        public bool IsRush { get { var w = CurrentWave; return w != null && w.rush; } }

        private void TickSpawn(float dt)
        {
            int wi = C.waves.FindIndex(w => Elapsed >= w.from && Elapsed < w.to);
            if (wi < 0) return;
            var wave = C.waves[wi];
            float every = Math.Max(0.5f, wave.every * FloorArrival);
            if (wi != _waveIndex)
            {
                _waveIndex = wi;
                _spawnTimer = Math.Max(0f, every - Math.Max(0f, wave.firstAfter));   // 구간이 바뀌면 firstAfter초 뒤 첫 무리
            }
            _spawnTimer += dt;
            if (_spawnTimer < every) return;
            _spawnTimer = 0f;
            int n = wave.groupMin + _rng.Next(Math.Max(1, wave.groupMax - wave.groupMin + 1));
            for (int i = 0; i < n; i++) SpawnGuest();
        }

        /// <summary>넓힌 카페일수록 손님이 자주 옴 (오는 간격 배수, config.shift.floorArrival[바닥 단계]). 직원과 짝 — 기획 v6 5장.</summary>
        public float FloorArrival =>
            C.floorArrival == null || C.floorArrival.Count == 0 ? 1f : Math.Max(0.2f, C.floorArrival[Math.Max(0, Math.Min(S.FloorLevel, C.floorArrival.Count - 1))]);

        private void SpawnGuest()
        {
            int slot = FreeDoorSlot();
            if (slot < 0) return;                       // 문 앞이 꽉 차면 이번엔 안 옴 (붐비면 손님이 안 옴 — 벌점 없음)
            var g = S.PickShiftGuest(id => Guests.Exists(x => x.Guest.id == id && x.State != ShiftGuestState.Gone));
            if (g == null) return;
            Guests.Add(new ShiftGuest { Id = _nextId++, Guest = g, State = ShiftGuestState.AtDoor, DoorSlot = slot, Patience = Math.Max(1f, C.patienceSeconds) });
        }

        private int FreeDoorSlot()
        {
            for (int i = 0; i < Math.Max(1, C.doorSlots); i++)
                if (!Guests.Exists(g => g.State == ShiftGuestState.AtDoor && g.DoorSlot == i)) return i;
            return -1;
        }

        /// <summary>문 앞 자리 칸: 입구(가운데) → 왼쪽 → 오른쪽 (앞 데크 줄).</summary>
        public Cell DoorCell(int slot)
        {
            int mid = L.Width / 2;
            int dx = slot == 0 ? 0 : slot % 2 == 1 ? -((slot + 1) / 2) : slot / 2;
            return new Cell(Math.Max(0, Math.Min(L.Width - 1, mid + dx)), L.Height);
        }

        private void TickGuests(float dt)
        {
            // 문 앞 → 빈 자리 (먼저 온 손님부터, 좋아하는 소품 곁 먼저)
            foreach (var g in Guests)
            {
                if (g.State != ShiftGuestState.AtDoor) continue;
                if (Phase == ShiftPhase.Closing) { Leave(g, false); continue; }
                var seat = BestFreeSeat(g.Guest);
                if (seat.HasValue) SeatAt(g, seat.Value);
            }
            foreach (var g in Guests)
            {
                switch (g.State)
                {
                    case ShiftGuestState.AtDoor:
                    case ShiftGuestState.Waiting:
                        g.Waited += dt;
                        if (g.Waited >= g.Patience) Leave(g, true);
                        break;
                    case ShiftGuestState.Walking:
                        // 화면이 그리는 중이면 손님이 실제로 자리에 닿았을 때(Arrive) 주문 — 정원 길을 걸어오는 동안 인내심이 닳지 않게.
                        // 화면이 끝내 안 알려 주면(길이 막힘 등) 걷는 시간 + walkInGrace 뒤에 알아서 앉음. 테스트·봇은 화면이 없어 시간대로.
                        g.Timer -= dt;
                        if (g.Timer <= (S.ViewDrivesArrival ? -Math.Max(0f, C.walkInGrace) : 0f)) Arrive(g);
                        break;
                    case ShiftGuestState.Eating:
                        if ((g.Timer -= dt) <= 0f) Leave(g, false);
                        break;
                }
            }
            Guests.RemoveAll(g => g.State == ShiftGuestState.Gone && g.DoorSlot == -2);
        }

        /// <summary>손님이 자리에 앉음 → 바로 주문 (화면이 걸음이 끝난 걸 보고 부름).</summary>
        public void Arrive(ShiftGuest g)
        {
            if (g == null || g.State != ShiftGuestState.Walking) return;
            g.State = ShiftGuestState.Waiting;
            PlaceOrder(g);
        }

        /// <summary>기다림 0..1 (화면 게이지). 먹는 중·간 손님은 0.</summary>
        public float Impatience(ShiftGuest g) =>
            g.State == ShiftGuestState.Eating || g.State == ShiftGuestState.Gone ? 0f : 1f - g.PatienceLeft;

        public PatienceBand BandOf(ShiftGuest g)
        {
            float left = g.PatienceLeft;
            return left >= C.patienceGreen ? PatienceBand.Green : left < C.patienceRed ? PatienceBand.Red : PatienceBand.Yellow;
        }

        private void Leave(ShiftGuest g, bool unserved)
        {
            if (g.State == ShiftGuestState.Gone) return;
            bool seated = g.State != ShiftGuestState.AtDoor;
            bool ate = g.State == ShiftGuestState.Eating;
            g.Unserved = unserved;
            g.State = ShiftGuestState.Gone;
            g.DoorSlot = -2;
            if (seated && Seats.TryGetValue(g.Seat, out var seat) && seat.Guest == g)
            {
                seat.Guest = null;
                if (ate) seat.Dirty = true;      // 먹고 간 자리 = 그릇
            }
            if (unserved)
            {
                if (g.Special) { S.RefundSpecialIngredient(g.Menu); g.Special = false; }
                Stats.LeftUnserved++; S.Metrics.guestsLeftUnserved++;
                BreakCombo();
                OnGuestLeftUnserved?.Invoke(g);
            }
        }

        private void BreakCombo()
        {
            int was = Combo;
            Combo = 0;
            if (was > 1) OnComboBroken?.Invoke(was);
        }

        /// <summary>
        /// 지금 처음 겪는 일의 설명 키 (없으면 null) — 화면이 한 줄 띄우고 S.MarkTip으로 적음 (2026-11-13 "게임이 불친절하다 — 영업 중").
        /// 영업 방법 카드에 다 써 두면 안 읽으니, 그 일이 처음 벌어진 순간에 한 줄씩.
        /// </summary>
        public string PendingTip()
        {
            if (!IsOpen) return null;
            bool Waiting(Predicate<ShiftGuest> f) => Guests.Exists(g => g.State == ShiftGuestState.Waiting && f(g));
            if (!S.TipSeen("red") && Waiting(g => BandOf(g) == PatienceBand.Red)) return "red";
            if (!S.TipSeen("hands") && Hands.Count >= HandsMax && HandsMax > 1) return "hands";
            if (!S.TipSeen("combo") && Combo >= 2) return "combo";
            if (!S.TipSeen("special") && Waiting(g => g.Special)) return "special";
            if (!S.TipSeen("staff") && Staff.Count > 0) return "staff";
            if (!S.TipSeen("left") && Stats.LeftUnserved > 0) return "left";
            return null;
        }

        // ================================================================ 자리 (자동)

        public int GuestsSeated { get { int n = 0; foreach (var s in Seats.Values) if (s.Guest != null) n++; return n; } }

        public bool IsSeatFree(Cell c) => Seats.TryGetValue(c, out var s) && s.Guest == null && !s.Dirty;

        private static bool IsNextTo(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

        private Cell? BestFreeSeat(GuestDef g)
        {
            Cell? any = null;
            foreach (var s in Seats.Values)
            {
                if (s.Guest != null || s.Dirty) continue;
                if (S.IsFavoriteNear(g, s.Cell)) return s.Cell;
                if (!any.HasValue) any = s.Cell;
            }
            return any;
        }

        private void SeatAt(ShiftGuest g, Cell seat)
        {
            var door = DoorCell(Math.Max(0, g.DoorSlot));
            g.Seat = seat;
            g.DoorSlot = -1;
            g.State = ShiftGuestState.Walking;
            g.Favorite = S.IsFavoriteNear(g.Guest, seat);
            if (g.Favorite) g.Patience *= Math.Max(1f, C.favoritePatience);    // 좋아하는 소품 곁이면 덜 지침 (6장)
            int dist = Math.Abs(door.X - seat.X) + Math.Abs(door.Y - seat.Y);
            g.Timer = Math.Max(0.5f, dist / Math.Max(0.5f, C.guestCellsPerSecond));
            Seats[seat].Guest = g;
        }

        public ShiftGuest GuestAtSeat(Cell c) => Seats.TryGetValue(c, out var s) ? s.Guest : null;

        // ================================================================ 주문·주방

        public ShiftMenu MenuRule(string id) => C.menus.Find(m => m.id == id);

        public bool IsPour(string menu) { var r = MenuRule(menu); return r != null && r.pour; }

        /// <summary>오늘 메뉴판 (config.shift.menus 중 메뉴 데이터가 있는 것).</summary>
        /// <summary>오늘 늘 파는 메뉴 (특별 메뉴 빼고).</summary>
        public List<string> MenuBoard()
        {
            var list = new List<string>();
            foreach (var m in C.menus) if (!m.IsSpecial && S.Reputation >= m.unlockHearts && S.Db.Menus.Exists(x => x.id == m.id) && (!m.pour || HasMachine)) list.Add(m.id);
            return list;
        }

        /// <summary>지금 시킬 수 있는 오늘의 특별 메뉴 (골랐고 재료가 남음). 없으면 null.</summary>
        public string SpecialNow
        {
            get
            {
                var sp = S.TodaySpecial;
                var r = sp != null ? MenuRule(sp) : null;
                if (r == null || !r.IsSpecial || (r.pour && !HasMachine) || !S.Db.Menus.Exists(x => x.id == sp)) return null;
                return S.Ingredient(r.ingredient) > 0 ? sp : null;
            }
        }

        private void PlaceOrder(ShiftGuest g)
        {
            var board = MenuBoard();
            var sp = SpecialNow;
            if (sp != null && _rng.NextDouble() < C.specialChance && S.UseSpecialIngredient(sp)) { g.Menu = sp; g.Special = true; }
            else if (board.Count > 0) g.Menu = board[_rng.Next(board.Count)];
            else return;
            if (!IsPour(g.Menu) && KitchenSupply(g.Menu) < WaitingOrders(g.Menu))
            {
                float sec = Math.Max(0.5f, (MenuRule(g.Menu)?.kitchenSeconds ?? 5f) * S.StationCookMultiplier(C.kitchenStation));   // 오븐 레벨이 오르면 빨리 나옴
                Kitchen.Add(new KitchenJob { Menu = g.Menu, Remaining = sec, Total = sec });
            }
        }

        /// <summary>기다리는 손님 중 이 메뉴를 시킨 수.</summary>
        public int WaitingOrders(string menu)
        {
            int n = 0;
            foreach (var g in Guests) if (g.State == ShiftGuestState.Waiting && g.Menu == menu) n++;
            return n;
        }

        private int HeldCount(string menu) { int n = 0; foreach (var h in Hands) if (h.Menu == menu) n++; return n; }

        /// <summary>주방에서 도는 것 + 픽업대 + 손에 든 것.</summary>
        private int KitchenSupply(string menu)
        {
            int n = HeldCount(menu) + StaffCarry(menu);
            foreach (var j in Kitchen) if (j.Menu == menu) n++;
            foreach (var p in Pickup) if (p == menu) n++;
            return n;
        }

        private void TickKitchen(float dt)
        {
            int slots = Math.Max(1, C.kitchenSlots);
            for (int i = 0; i < Kitchen.Count && i < slots; i++)
            {
                var j = Kitchen[i];
                if (j.Remaining > 0f) j.Remaining = Math.Max(0f, j.Remaining - dt);
            }
            for (int i = 0; i < Kitchen.Count && i < slots; i++)
            {
                if (Kitchen[i].Remaining > 0f || Pickup.Count >= Math.Max(1, C.pickupSlots)) continue;
                Pickup.Add(Kitchen[i].Menu);
                Kitchen.RemoveAt(i); i--;
            }
        }

        // ================================================================ 음료 내리기 (4-2)

        /// <summary>
        /// 이 음료 손님의 잔이 이미 사장님 손에 있는지 (2026-11-11 코드 검토). 같은 음료를 기다리는 손님끼리 급한 순으로 세워,
        /// 급한 쪽부터 사장님 손에 든 그 음료 잔 수만큼은 맡은 것으로 봄. 음료 종류별로 셈 — 전에는 종류를 안 가려, 임자 없는 커피를 들고 있으면 홍차를 못 내렸음.
        /// 바리스타 보조가 내리는 잔은 안 셈: 사장님은 보이는 음료 주문을 늘 내릴 수 있어야 함(보조는 느림). 겹치지 않게 보조 쪽이 사장님이 맡을 손님을 피함.
        /// 목록을 만들지 않고 셈 — 화면이 한 프레임에 여러 번 부름.
        /// </summary>
        private bool PourCovered(ShiftGuest g)
        {
            int rank = 0;
            foreach (var o in Guests)
                if (o != g && o.State == ShiftGuestState.Waiting && o.Menu == g.Menu
                    && (o.PatienceLeft < g.PatienceLeft || (o.PatienceLeft == g.PatienceLeft && o.Id < g.Id))) rank++;
            return rank < HeldCount(g.Menu);
        }

        /// <summary>내려야 할 음료 수: 기다리는 음료 손님 중 사장님이 아직 잔을 안 든 손님 수 (음료 종류별로 셈).</summary>
        public int PourDemand
        {
            get
            {
                int need = 0;
                foreach (var g in Guests) if (g.State == ShiftGuestState.Waiting && g.Menu != null && IsPour(g.Menu) && !PourCovered(g)) need++;
                return need;
            }
        }

        /// <summary>사장님이 머신 앞에 서 있음 (내리기 버튼이 뜸).</summary>
        public bool AtMachine => HasMachine && Goal == OwnerGoal.Machine && OwnerPath.Count == 0;

        /// <summary>지금 누르면 내려지나. 주문이 있을 때만 (2026-11-09 결정: 미리 내려 두기 없음).</summary>
        public bool CanPour => IsOpen && AtMachine && PourBlocked <= 0f && Hands.Count < HandsMax && (PourDemand > 0 || PourFill > 0f);

        /// <summary>
        /// 지금 내리면 누구 것인가: 사장님이 아직 잔을 안 든 음료 손님 중 가장 급한 손님 (2026-11-11).
        /// 왜: 음료가 여러 종이 되자, 급한 손님의 커피를 든 채 머신에 서면 또 커피가 내려져 홍차 손님 것을 못 내렸음.
        /// 없으면 null (내릴 주문이 없음). PourDemand > 0 과 늘 같이 감.
        /// </summary>
        public ShiftGuest PourTarget
        {
            get
            {
                ShiftGuest best = null;
                foreach (var g in Guests)
                {
                    if (g.State != ShiftGuestState.Waiting || g.Menu == null || !IsPour(g.Menu) || PourCovered(g)) continue;
                    if (best == null || g.PatienceLeft < best.PatienceLeft) best = g;
                }
                return best;
            }
        }

        /// <summary>지금 머신의 잔에 내리는(내릴) 음료. 반쯤 찬 잔이 있으면 그 음료, 아니면 PourTarget의 주문.</summary>
        public string PourMenu => PourFill > 0f && _pourMenu != null ? _pourMenu : PourTarget?.Menu ?? (_pourMenu ?? "coffee");

        private string _pourMenu;

        /// <summary>완벽 폭 (선 위아래). 머신 레벨이 오르면 넓어짐 — 화면의 금색 띠도 이 값.</summary>
        public float PerfectBand =>
            Math.Min(Math.Max(C.pourPerfectBand, C.pourPerfectBandMax), C.pourPerfectBand + C.pourBandPerLevel * Math.Max(0, S.StationLevel(C.machineStation) - 1));

        public bool BeginPour()
        {
            if (!CanPour) return false;
            if (PourFill <= 0f) _pourMenu = PourMenu;
            Pouring = true;
            return true;
        }

        /// <summary>손을 뗌: 선 근처면 완벽, 조금 모자라거나 살짝 넘치면 좋음, 너무 모자라면 잔이 그대로 남음(이어서 내림).</summary>
        public PourGrade EndPour()
        {
            if (!Pouring) return PourGrade.None;
            Pouring = false;
            float f = PourFill;
            PourGrade g = Math.Abs(f - C.pourLine) <= PerfectBand ? PourGrade.Perfect
                : f >= C.pourLine - C.pourGoodBand ? PourGrade.Good
                : PourGrade.None;
            if (g == PourGrade.None) return g;
            Hands.Add(new HeldItem { Menu = _pourMenu ?? PourMenu, Grade = g });
            PourFill = 0f; _pourMenu = null;
            if (g == PourGrade.Perfect) Stats.Perfects++;
            OnPoured?.Invoke(g);
            return g;
        }

        private void TickPour(float dt)
        {
            if (PourBlocked > 0f) PourBlocked = Math.Max(0f, PourBlocked - dt);
            if (!Pouring) return;
            if (!AtMachine) { Pouring = false; return; }
            PourFill += Math.Max(0.05f, C.pourPerSecond) * dt;
            if (PourFill >= C.pourOverflow)
            {
                Pouring = false; PourFill = 0f; _pourMenu = null;
                PourBlocked = Math.Max(0f, C.pourSpillSeconds);
                Stats.Spills++;
                OnPoured?.Invoke(PourGrade.Spill);
            }
        }

        // ================================================================ 사장님: 누른 곳으로 (할 일 줄 없음 — 마지막에 누른 곳이 목표)

        /// <summary>
        /// 카페 칸을 누름: 머신 → 내리러 감 · 픽업대(주방) → 음식 들기 · 손님/그릇 자리(또는 그 테이블) → 주기·치우기 · 빈 바닥 → 그냥 걸어감.
        /// 할 수 없는 곳이면 false.
        /// </summary>
        public bool TapCell(Cell c)
        {
            if (!IsOpen) return false;
            if (HasMachine && c == MachineCell) return SetGoal(OwnerGoal.Machine, c);
            if (HasPickup && (c == PickupCell || c == KitchenCell)) return SetGoal(OwnerGoal.Pickup, PickupCell);
            if (Seats.ContainsKey(c)) return SetGoal(OwnerGoal.Seat, c);
            if (L.IsTable(c))
            {
                ShiftSeat best = null;
                foreach (var s in Seats.Values)
                {
                    if (!IsNextTo(s.Cell, c)) continue;
                    var g = s.Guest;
                    bool canServe = g != null && g.State == ShiftGuestState.Waiting && HeldCount(g.Menu) > 0;
                    if (canServe) { best = s; break; }
                    if (best == null && (s.Dirty || g != null)) best = s;
                }
                return best != null && SetGoal(OwnerGoal.Seat, best.Cell);
            }
            if (Walk(c)) return SetGoal(OwnerGoal.Move, c);
            return false;
        }

        private bool SetGoal(OwnerGoal goal, Cell target)
        {
            bool front = false;
            var path = goal == OwnerGoal.Seat ? PathBesideSeat(target) : GridPath.Find(OwnerCell, target, Walk);
            if (path == null && (goal == OwnerGoal.Machine || goal == OwnerGoal.Pickup)) { path = PathInFrontOf(target); front = path != null; }
            if (path == null) return false;
            if (goal != OwnerGoal.Move && goal != OwnerGoal.Seat && !front && path.Count > 0) path.RemoveAt(path.Count - 1);   // 기구 바로 옆에서 멈춤
            if (Pouring) Pouring = false;
            OwnerPath.Clear();
            OwnerPath.AddRange(path);
            Goal = goal; GoalCell = target;
            Working = 0f;
            _goalDone = false;
            return true;
        }

        private bool _goalDone;

        /// <summary>
        /// 카운터 앞판이 바로 앞 칸까지 덮을 때 (v6 마을 속 카페: 기구 0줄 + 앞판 1줄): 기구 아래로 내려가며 처음 걸을 수 있는 칸에 섬.
        /// 거기서 손을 뻗어 일함 (2026-11-09 봇 시뮬: 바로 옆 칸이 없어 머신에 못 가 손님을 거의 못 받았음).
        /// </summary>
        private List<Cell> PathInFrontOf(Cell station) => PathInFrontOf(OwnerCell, station);

        private List<Cell> PathInFrontOf(Cell from, Cell station)
        {
            for (int dy = 1; dy <= 3; dy++)
            {
                var c = new Cell(station.X, station.Y + dy);
                if (!Walk(c)) continue;
                return c == from ? new List<Cell>() : GridPath.Find(from, c, Walk);
            }
            return null;
        }

        /// <summary>
        /// 손님 자리로 갈 때 설 칸: 자리 옆(좌우) 칸을 먼저, 뒤(위) 칸은 걸음 3칸만큼 손해로 침 (2026-11-09).
        /// 왜: 손님 바로 뒤 칸에 서면 3/4 시점에서 사장님 하반신이 손님 머리에 가려졌음 (사용자 "사장 엉덩이랑 손님 얼굴이 겹치네").
        /// 갈 수 있는 이웃 칸이 없으면 예전처럼 자리까지 길을 찾고 마지막 칸을 뺌.
        /// </summary>
        private List<Cell> PathBesideSeat(Cell seat) => PathBesideSeat(OwnerCell, seat);

        private List<Cell> PathBesideSeat(Cell from, Cell seat)
        {
            List<Cell> best = null; int bestCost = int.MaxValue;
            foreach (var (dx, dy, extra) in new[] { (-1, 0, 0), (1, 0, 0), (0, 1, 1), (0, -1, 3) })
            {
                var c = new Cell(seat.X + dx, seat.Y + dy);
                if (!Walk(c)) continue;
                var p = c == from ? new List<Cell>() : GridPath.Find(from, c, Walk);
                if (p == null) continue;
                int cost = p.Count + extra;
                if (cost < bestCost) { bestCost = cost; best = p; }
            }
            if (best != null) return best;
            var path = GridPath.Find(from, seat, Walk);
            if (path != null && path.Count > 0) path.RemoveAt(path.Count - 1);
            return path;
        }

        /// <summary>손에 든 것 하나 내려놓기 (아무도 안 시킨 것 — 화면 손 아이콘을 누름).</summary>
        public bool Drop(int index)
        {
            if (index < 0 || index >= Hands.Count) return false;
            Hands.RemoveAt(index);
            return true;
        }

        private bool Walk(Cell c)
        {
            if (c.Y == L.Height && c.X >= 0 && c.X < L.Width) return true;     // 앞 데크
            if (!L.InBounds(c) || L.IsTable(c) || L.Reserved.Contains(c)) return false;
            var f = L.FurnitureAt(c);
            return f == null || f.EndsWith("rug");
        }

        private void TickOwner(float dt)
        {
            if (Working > 0f)
            {
                Working -= dt;
                if (Working > 0f) return;
                Working = 0f;
                float wait = DoGoal();
                if (wait > 0f) { Working = wait; return; }       // 손님이 아직 걸어오는 중: 옆에서 기다림
                _goalDone = true;
                return;
            }
            double move = OwnerSpeed * dt;
            while (move > 0 && OwnerPath.Count > 0)
            {
                var n = OwnerPath[0];
                double tx = n.X + 0.5, ty = n.Y + 0.5, dx = tx - OwnerX, dy = ty - OwnerY;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (Math.Abs(dx) > 0.01) OwnerFacingRight = dx > 0;
                if (Math.Abs(dy) > 0.01) OwnerFacingAway = dy < 0;
                if (d <= move) { OwnerX = tx; OwnerY = ty; OwnerPath.RemoveAt(0); move -= d; OwnerTraveled += d; CleanNearby(); }
                else { OwnerX += dx / d * move; OwnerY += dy / d * move; OwnerTraveled += move; move = 0; }
            }
            if (OwnerPath.Count == 0 && !_goalDone && (Goal == OwnerGoal.Pickup || Goal == OwnerGoal.Seat))
                Working = Math.Max(0.05f, C.actionSeconds);
            else if (OwnerPath.Count == 0 && Goal == OwnerGoal.Move) _goalDone = true;
        }

        /// <summary>지나가며 치우기: 사장님이 그릇 있는 자리 옆 칸을 지나면 저절로 치움 (2026-11-09, 일은 적고 굵게).</summary>
        private void CleanNearby()
        {
            var me = OwnerCell;
            foreach (var s in Seats.Values)
                if (s.Dirty && Math.Abs(s.Cell.X - me.X) + Math.Abs(s.Cell.Y - me.Y) <= 1) Clean(s);
        }

        private void Clean(ShiftSeat s)
        {
            s.Dirty = false;
            OnCleaned?.Invoke(s.Cell);
        }

        /// <summary>도착해서 할 일. 0보다 크면 그만큼 더 기다렸다 다시 함.</summary>
        private float DoGoal()
        {
            if (Goal == OwnerGoal.Pickup) { TakeFromPickup(); return 0f; }
            if (Goal != OwnerGoal.Seat || !Seats.TryGetValue(GoalCell, out var seat)) return 0f;
            var g = seat.Guest;
            if (g != null && g.State == ShiftGuestState.Walking) return g.Timer + 0.05f;
            if (g != null && g.State == ShiftGuestState.Waiting) TryServe(g);
            if (seat.Dirty) Clean(seat);
            return 0f;
        }

        /// <summary>픽업대에서 들기: 기다리는 주문이 있는 것부터, 손이 찰 때까지.</summary>
        private void TakeFromPickup()
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Pickup.Count && Hands.Count < HandsMax; i++)
                {
                    var m = Pickup[i];
                    if (pass == 0 && WaitingOrders(m) <= HeldCount(m) + StaffCarry(m)) continue;
                    Hands.Add(new HeldItem { Menu = m, Grade = PourGrade.Good });
                    Pickup.RemoveAt(i); i--;
                }
        }

        private void TryServe(ShiftGuest g)
        {
            int best = -1;
            for (int i = 0; i < Hands.Count; i++)
                if (Hands[i].Menu == g.Menu && (best < 0 || Hands[i].Grade == PourGrade.Perfect)) best = i;
            if (best < 0) return;
            var item = Hands[best];
            Hands.RemoveAt(best);
            Serve(g, item, false);
        }

        /// <summary>
        /// 건넴 = 결제. 사장님: 초록이면 콤보 +1, 빨강이면 끊김, 팁 = 정확도 × 콤보 × 색.
        /// 직원: 콤보는 안 건드리고(올리지도 끊지도 않음) 팁은 staffTipRate만큼 — 급한 손님·단골은 사장님이 직접 가는 게 이득 (기획 v6 5장).
        /// </summary>
        private void Serve(ShiftGuest g, HeldItem item, bool byStaff)
        {
            var band = BandOf(g);
            if (!byStaff)
            {
                if (band == PatienceBand.Green) Combo++;
                else if (band == PatienceBand.Red) BreakCombo();
                Stats.BestCombo = Math.Max(Stats.BestCombo, Combo);
            }
            var m = S.Db.Menus.Find(x => x.id == g.Menu);
            int price = m != null ? m.price : 0;
            int tip = byStaff ? (int)Math.Round(Tip(price, PourGrade.Good, band, 0) * Math.Max(0f, C.staffTipRate), MidpointRounding.AwayFromZero)
                              : Tip(price, item.Grade, band, Combo);
            var r = S.SettleShiftServe(g.Guest, m, g.Favorite, tip, g.Seat);
            g.State = ShiftGuestState.Eating;
            g.Timer = C.eatSeconds;
            Stats.Served++; Stats.Hearts += r.hearts; Stats.Coins += r.coins; Stats.Tips += tip;
            if (byStaff) Stats.StaffServed++;
            if (g.Special) Stats.Specials++;
            if (g.Favorite) Stats.Favorites++;
            OnServed?.Invoke(new ServeResult { Guest = g, Coins = r.coins, Tip = tip, Hearts = r.hearts, Combo = byStaff ? 0 : Combo, Grade = item.Grade, Band = band, Special = g.Special, ByStaff = byStaff });
            g.Special = false;            // 받았으니 더는 돌려줄 재료 없음
        }

        /// <summary>팁 = 가격 × 팁 비율 × 정확도(완벽·좋음, 음식은 좋음) × 콤보 배율 × 인내심 색(초록 1 · 노랑 · 빨강 0 — 늦으면 팁만 없음).</summary>
        public int Tip(int price, PourGrade grade, PatienceBand band, int combo)
        {
            float acc = grade == PourGrade.Perfect ? C.perfectAccuracy : C.goodAccuracy;
            float comboMul = 1f + Math.Min(C.comboTipMax, C.comboTipStep * Math.Max(0, combo));
            float bandMul = band == PatienceBand.Green ? 1f : band == PatienceBand.Yellow ? C.yellowTip : 0f;
            return (int)Math.Round(price * C.tipRate * acc * comboMul * bandMul, MidpointRounding.AwayFromZero);
        }
    }
}

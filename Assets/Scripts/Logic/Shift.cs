using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>
    /// v5 영업 한 판 (docs/game-design-v5.md 2~6장, 2026-11-08 '재미 확인판').
    /// 사장님이 직접 걷는다: 누른 곳이 '할 일 줄'에 쌓이고 순서대로 걸어가 일함 — 주문받기 · 기구 켜기/꺼내기 · 두 손으로 나르기 · 치우기(코인 줍기).
    /// 손님: 문 앞 → (플레이어가 앉힘, 10초 지나면 알아서) → 메뉴 보기 → '!' → 주문 → 먹기 → 나가며 테이블에 코인·그릇.
    /// 걷는 시간이 곧 게임이라 사장님 위치·이동은 규칙(여기)에 있음. 화면은 이 값을 그대로 그림.
    /// </summary>
    public enum ShiftPhase { Ready, Open, Closing, Result }

    public enum ShiftGuestState { AtDoor, Walking, Browsing, WantsOrder, Ordered, Eating, Gone }

    public enum OwnerTaskKind { Guest, Station }

    public class ShiftGuest
    {
        public int Id;
        public GuestDef Guest;
        public ShiftGuestState State;
        public int DoorSlot = -1;
        public Cell Seat;
        /// <summary>지금 단계에서 남은 시간 (걷기·메뉴 보기·먹기) 또는 문 앞에서 기다린 시간.</summary>
        public float Timer;
        /// <summary>'!'부터 받을 때까지 기다린 시간 (patienceSeconds가 차면 나감).</summary>
        public float Waited;
        public string Menu;
        public bool Favorite;
        public bool Unserved;
        /// <summary>받은 값 — 나갈 때 테이블에 남김.</summary>
        public int Coins;
    }

    public class ShiftStationSlot
    {
        public string Product;
        public float Remaining;
        public float Total;
        public bool Busy => Product != null && Remaining > 0f;
        public bool Done => Product != null && Remaining <= 0f;
    }

    public class ShiftStation
    {
        public string Id;
        public Cell Cell;
        public readonly List<ShiftStationSlot> Slots = new List<ShiftStationSlot>();
    }

    public class ShiftSeat
    {
        public Cell Cell;
        public ShiftGuest Guest;
        public bool Dirty;
        public int Coins;
    }

    public class OwnerTask
    {
        public OwnerTaskKind Kind;
        public Cell Target;          // 손님 = 좌석 칸, 기구 = 기구 칸
        public string StationId;
    }

    public class ShiftStats
    {
        public int Served, LeftUnserved, Coins, Hearts, BestCombo, Favorites, Stars;
    }

    public class Shift
    {
        private readonly GameSession S;
        private readonly Random _rng;
        private ShiftConfig C => S.Config.shift;
        private CafeLayout L => S.Layout;

        public ShiftPhase Phase { get; private set; } = ShiftPhase.Ready;
        public float TimeLeft { get; private set; }
        public int ShiftCount { get; private set; }
        public ShiftStats Stats { get; private set; } = new ShiftStats();

        public readonly List<ShiftGuest> Guests = new List<ShiftGuest>();
        public readonly List<ShiftStation> Stations = new List<ShiftStation>();
        public readonly Dictionary<Cell, ShiftSeat> Seats = new Dictionary<Cell, ShiftSeat>();

        // ---- 사장님
        /// <summary>사장님 위치 (칸 단위, 칸 가운데 = x + 0.5, y + 0.5).</summary>
        public double OwnerX { get; private set; }
        public double OwnerY { get; private set; }
        public Cell OwnerCell => new Cell((int)Math.Floor(OwnerX), (int)Math.Floor(OwnerY));
        public readonly List<Cell> OwnerPath = new List<Cell>();
        public readonly List<string> Hands = new List<string>();
        public readonly List<OwnerTask> Tasks = new List<OwnerTask>();
        public OwnerTask Current { get; private set; }
        /// <summary>도착해서 일하는 중 남은 시간.</summary>
        public float Working { get; private set; }
        public bool OwnerFacingRight { get; private set; }
        public bool OwnerFacingAway { get; private set; }
        public double OwnerTraveled { get; private set; }

        public int Combo { get; private set; }
        private float _sinceServe = 999f;
        private float _spawnTimer;
        private int _nextId = 1;

        /// <summary>손님 하나 받음 (위치, 코인 0 — 코인은 치울 때, 하트, 연속). 화면 이펙트용.</summary>
        public event Action<ShiftGuest, int, int> OnServed;
        public event Action<ShiftStats> OnFinished;

        public Shift(GameSession s, Random rng)
        {
            S = s; _rng = rng;
            PlaceOwnerHome();
        }

        public int HandsMax => Math.Max(1, C.hands);
        public float OwnerSpeed => Math.Max(0.5f, C.ownerCellsPerSecond);

        // ================================================================ 영업 시작·끝

        public bool Start()
        {
            if (Phase == ShiftPhase.Open || Phase == ShiftPhase.Closing) return false;
            Guests.Clear(); Seats.Clear(); Tasks.Clear(); Hands.Clear(); OwnerPath.Clear();
            Current = null; Working = 0f; Combo = 0; _sinceServe = 999f;
            Stats = new ShiftStats();
            BuildStations();
            foreach (var c in S.SeatCells()) Seats[c] = new ShiftSeat { Cell = c };
            PlaceOwnerHome();
            TimeLeft = Math.Max(10f, C.shiftSeconds);
            _spawnTimer = Math.Max(0f, ArrivalSeconds - C.firstGuestSeconds);
            Phase = ShiftPhase.Open;
            ShiftCount++;
            return true;
        }

        /// <summary>결과를 보고 닫음 → 다음 영업 준비 (꾸미기·사기는 이때).</summary>
        public void Dismiss() { if (Phase == ShiftPhase.Result) Phase = ShiftPhase.Ready; }

        private void BuildStations()
        {
            Stations.Clear();
            foreach (var sp in C.stations)
            {
                if (!S.OwnsStation(sp.station)) continue;
                var st = new ShiftStation { Id = sp.station, Cell = new Cell(sp.x, sp.y) };
                int n = Math.Max(1, S.StationSlots(sp.station));
                for (int i = 0; i < n; i++) st.Slots.Add(new ShiftStationSlot());
                Stations.Add(st);
            }
        }

        /// <summary>사장님 대기 자리: 첫 기구 앞에서 가장 가까운 걸을 수 있는 칸 (2026-11-08 Unity: 그 칸에 테이블이 있으면 테이블 위에 서 있었음).</summary>
        private Cell OwnerHome
        {
            get
            {
                var want = C.stations.Count > 0 ? new Cell(C.stations[0].x, C.stations[0].y + 1) : new Cell(L.Width / 2, L.Height - 1);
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
        }

        private void PlaceOwnerHome() { var h = OwnerHome; OwnerX = h.X + 0.5; OwnerY = h.Y + 0.5; }

        private void Finish()
        {
            // 남은 코인은 다 받음 (힐링: 마감했다고 잃지 않음)
            foreach (var seat in Seats.Values) Collect(seat);
            Hands.Clear(); Tasks.Clear(); Current = null; OwnerPath.Clear();
            Stats.Stars = 0;
            for (int i = 0; i < C.starHearts.Count; i++) if (Stats.Hearts >= C.starHearts[i]) Stats.Stars = i + 1;
            Phase = ShiftPhase.Result;
            OnFinished?.Invoke(Stats);
        }

        // ================================================================ 시간

        public void Tick(float dt)
        {
            if (Phase == ShiftPhase.Ready || Phase == ShiftPhase.Result) return;
            if (Phase == ShiftPhase.Open)
            {
                TimeLeft -= dt;
                if (TimeLeft <= 0f) { TimeLeft = 0f; Phase = ShiftPhase.Closing; }
                else TickSpawn(dt);
            }
            _sinceServe += dt;
            if (_sinceServe > C.comboSeconds) Combo = 0;
            TickGuests(dt);
            TickStations(dt);
            TickOwner(dt);
            if (Phase == ShiftPhase.Closing && !Guests.Exists(g => g.State != ShiftGuestState.Gone)) Finish();
        }

        public float ArrivalSeconds
        {
            get
            {
                int seats = Math.Max(1, Seats.Count);
                float k = (float)Math.Pow(Math.Max(1, C.refSeats) / (double)seats, 0.5);
                float atm = 1f / (1f + S.Atmosphere / Math.Max(1f, C.atmosphereHalf));   // 분위기가 높을수록 자주
                return Math.Max(C.minArrivalSeconds, C.arrivalSeconds * k * (0.6f + 0.4f * atm));
            }
        }

        private void TickSpawn(float dt)
        {
            _spawnTimer += dt;
            if (_spawnTimer < ArrivalSeconds) return;
            int slot = FreeDoorSlot();
            if (slot < 0) return;                       // 문 앞이 차면 기다렸다가
            _spawnTimer = 0f;
            var g = S.PickShiftGuest(id => Guests.Exists(x => x.Guest.id == id && x.State != ShiftGuestState.Gone));
            if (g == null) return;
            Guests.Add(new ShiftGuest { Id = _nextId++, Guest = g, State = ShiftGuestState.AtDoor, DoorSlot = slot });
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
            foreach (var g in Guests)
            {
                switch (g.State)
                {
                    case ShiftGuestState.AtDoor:
                        g.Timer += dt;
                        if (Phase == ShiftPhase.Closing) { Leave(g, false); break; }
                        if (g.Timer >= C.autoSeatSeconds)
                        {
                            var seat = BestFreeSeat(g.Guest);
                            if (seat.HasValue) SeatAt(g, seat.Value);
                            else if (g.Timer >= C.autoSeatSeconds + C.patienceSeconds) Leave(g, true);
                        }
                        break;
                    case ShiftGuestState.Walking:
                        if ((g.Timer -= dt) <= 0f) { g.State = ShiftGuestState.Browsing; g.Timer = C.browseSeconds; }
                        break;
                    case ShiftGuestState.Browsing:
                        if ((g.Timer -= dt) <= 0f) { g.State = ShiftGuestState.WantsOrder; g.Waited = 0f; }
                        break;
                    case ShiftGuestState.WantsOrder:
                    case ShiftGuestState.Ordered:
                        g.Waited += dt;
                        if (C.patienceSeconds > 0f && g.Waited >= C.patienceSeconds) Leave(g, true);
                        break;
                    case ShiftGuestState.Eating:
                        if ((g.Timer -= dt) <= 0f) Leave(g, false);
                        break;
                }
            }
            Guests.RemoveAll(g => g.State == ShiftGuestState.Gone && g.DoorSlot == -2);
        }

        /// <summary>기다림 0..1 ('!'·주문 뒤). 화면 고리·깜빡임.</summary>
        public float Impatience(ShiftGuest g) =>
            C.patienceSeconds <= 0f || (g.State != ShiftGuestState.WantsOrder && g.State != ShiftGuestState.Ordered) ? 0f : Math.Min(1f, g.Waited / C.patienceSeconds);

        private void Leave(ShiftGuest g, bool unserved)
        {
            if (g.State == ShiftGuestState.Gone) return;
            bool seated = g.State != ShiftGuestState.AtDoor;
            g.Unserved = unserved;
            g.State = ShiftGuestState.Gone;
            g.DoorSlot = -2;
            if (seated && Seats.TryGetValue(g.Seat, out var seat) && seat.Guest == g)
            {
                seat.Guest = null;
                if (!unserved) { seat.Dirty = true; seat.Coins += g.Coins; g.Coins = 0; }      // 먹고 간 자리 = 그릇·코인
            }
            if (unserved) { Stats.LeftUnserved++; S.Metrics.guestsLeftUnserved++; }
        }

        // ================================================================ 앉히기 (바로 하기 — 할 일 줄에 안 들어감)

        public int GuestsSeated { get { int n = 0; foreach (var s in Seats.Values) if (s.Guest != null) n++; return n; } }

        public bool IsSeatFree(Cell c) => Seats.TryGetValue(c, out var s) && s.Guest == null && !s.Dirty;

        /// <summary>문 앞 손님을 좌석(또는 테이블 → 그 테이블의 빈 좌석)에 앉힘.</summary>
        public bool SeatGuest(ShiftGuest g, Cell target)
        {
            if (g == null || g.State != ShiftGuestState.AtDoor) return false;
            Cell? seat = IsSeatFree(target) ? target : (Cell?)null;
            if (!seat.HasValue && L.IsTable(target))
            {
                foreach (var s in Seats.Values)
                    if (s.Guest == null && !s.Dirty && IsNextTo(s.Cell, target)) { seat = s.Cell; if (S.IsFavoriteNear(g.Guest, s.Cell)) break; }
            }
            if (!seat.HasValue) return false;
            SeatAt(g, seat.Value);
            return true;
        }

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
            int dist = Math.Abs(door.X - seat.X) + Math.Abs(door.Y - seat.Y);
            g.Timer = Math.Max(0.5f, dist / Math.Max(0.5f, C.guestCellsPerSecond));
            Seats[seat].Guest = g;
        }

        public ShiftGuest GuestAtSeat(Cell c) => Seats.TryGetValue(c, out var s) ? s.Guest : null;

        // ================================================================ 기구

        private void TickStations(float dt)
        {
            foreach (var st in Stations)
                foreach (var sl in st.Slots)
                    if (sl.Busy) sl.Remaining = Math.Max(0f, sl.Remaining - dt);
        }

        public ShiftStation StationAt(Cell c) => Stations.Find(s => s.Cell == c);

        /// <summary>이 기구가 처음부터 만드는 것 (기구 = 그 메뉴의 첫 기구, 단계 없음). 토핑대처럼 없으면 null.</summary>
        public MenuDef BaseProduct(string stationId) =>
            S.Db.Menus.Find(m => m.station == stationId && m.StepCount == 1 && S.IsMenuAvailable(m));

        /// <summary>손에 든 것 → 이 기구에서 바뀌는 메뉴 (라떼 = 커피 + 토핑대). 없으면 null.</summary>
        public MenuDef UpgradeOf(string held, string stationId)
        {
            var from = S.Db.Menus.Find(m => m.id == held);
            if (from == null || from.StepCount != 1) return null;     // 다 된 라떼를 다시 토핑대에 넣지 않게 (2026-11-08 테스트에서 찾음)
            return S.Db.Menus.Find(m => m.StepCount == 2 && m.station == from.station && m.StationAt(1) == stationId && S.IsMenuAvailable(m));
        }

        private float SecondsFor(MenuDef m, int step, string stationId)
        {
            float baseSec = step <= 0 ? m.cookSeconds : m.steps[step - 1].seconds;
            return Math.Max(0.5f, baseSec * C.cookSecondsFactor * S.StationCookMultiplier(stationId));
        }

        // ================================================================ 할 일 줄

        public bool Enqueue(OwnerTask t)
        {
            if (Phase != ShiftPhase.Open && Phase != ShiftPhase.Closing) return false;
            if (t == null || Tasks.Count >= Math.Max(1, C.maxTasks)) return false;
            Tasks.Add(t);
            return true;
        }

        public bool CancelTask(int index)
        {
            if (index < 0 || index >= Tasks.Count) return false;
            Tasks.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// 카페 칸을 누름 → 할 일로: 기구 칸이면 기구, 좌석(손님·그릇)이면 손님/치우기, 테이블이면 옆 좌석 중 일이 있는 곳.
        /// 할 일이 없는 곳이면 false (화면은 '여긴 할 일이 없어요' 없이 그냥 무시).
        /// </summary>
        public bool TapCell(Cell c)
        {
            var st = StationAt(c);
            if (st != null) return Enqueue(new OwnerTask { Kind = OwnerTaskKind.Station, Target = c, StationId = st.Id });
            if (Seats.ContainsKey(c)) return HasWork(Seats[c]) && Enqueue(new OwnerTask { Kind = OwnerTaskKind.Guest, Target = c });
            if (L.IsTable(c))
            {
                ShiftSeat best = null;
                foreach (var s in Seats.Values)
                    if (IsNextTo(s.Cell, c) && HasWork(s) && !Tasks.Exists(t => t.Kind == OwnerTaskKind.Guest && t.Target == s.Cell)) { best = s; break; }
                if (best == null) foreach (var s in Seats.Values) if (IsNextTo(s.Cell, c) && HasWork(s)) { best = s; break; }
                return best != null && Enqueue(new OwnerTask { Kind = OwnerTaskKind.Guest, Target = best.Cell });
            }
            return false;
        }

        private static bool HasWork(ShiftSeat s) =>
            s.Dirty || (s.Guest != null && (s.Guest.State == ShiftGuestState.WantsOrder || s.Guest.State == ShiftGuestState.Ordered
                                                             || s.Guest.State == ShiftGuestState.Browsing || s.Guest.State == ShiftGuestState.Walking));

        // ================================================================ 사장님 이동·일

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
                if (Current != null)
                {
                    float wait = DoTask(Current);
                    if (wait > 0f) { Working = wait; return; }      // 손님이 아직 메뉴를 보는 중: 옆에서 기다림
                    Current = null;
                }
            }
            if (Current == null)
            {
                if (Tasks.Count == 0) return;
                Current = Tasks[0];
                Tasks.RemoveAt(0);
                OwnerPath.Clear();
                var path = GridPath.Find(OwnerCell, Current.Target, Walk);
                if (path == null) { Current = null; return; }           // 갈 수 없는 곳: 건너뜀
                if (path.Count > 0) path.RemoveAt(path.Count - 1);       // 목표 칸(의자·기구) 바로 옆에서 멈춤
                OwnerPath.AddRange(path);
            }
            // 걷기
            double move = OwnerSpeed * dt;
            while (move > 0 && OwnerPath.Count > 0)
            {
                var n = OwnerPath[0];
                double tx = n.X + 0.5, ty = n.Y + 0.5, dx = tx - OwnerX, dy = ty - OwnerY;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (Math.Abs(dx) > 0.01) OwnerFacingRight = dx > 0;
                if (Math.Abs(dy) > 0.01) OwnerFacingAway = dy < 0;
                if (d <= move) { OwnerX = tx; OwnerY = ty; OwnerPath.RemoveAt(0); move -= d; OwnerTraveled += d; }
                else { OwnerX += dx / d * move; OwnerY += dy / d * move; OwnerTraveled += move; move = 0; }
            }
            if (OwnerPath.Count == 0 && Current != null && Working <= 0f) Working = Math.Max(0.05f, C.actionSeconds);
        }

        /// <summary>도착해서 할 일. 0보다 크면 그만큼 더 기다렸다 다시 함.</summary>
        private float DoTask(OwnerTask t)
        {
            if (t.Kind == OwnerTaskKind.Station) return DoStation(StationAt(t.Target));
            if (!Seats.TryGetValue(t.Target, out var seat)) return 0f;
            var g = seat.Guest;
            if (g != null && (g.State == ShiftGuestState.Walking || g.State == ShiftGuestState.Browsing)) return g.Timer + 0.05f;
            if (g != null && g.State == ShiftGuestState.WantsOrder) { TakeOrder(g); return 0f; }
            if (g != null && g.State == ShiftGuestState.Ordered) { TryServe(g); return 0f; }
            if (seat.Dirty) Collect(seat);
            return 0f;
        }

        private void TakeOrder(ShiftGuest g)
        {
            var menus = S.AvailableMenus();
            if (menus.Count == 0) return;
            g.Menu = menus[_rng.Next(menus.Count)].id;
            g.State = ShiftGuestState.Ordered;
        }

        private void TryServe(ShiftGuest g)
        {
            int i = Hands.IndexOf(g.Menu);
            if (i < 0) return;
            Hands.RemoveAt(i);
            g.State = ShiftGuestState.Eating;
            g.Timer = C.eatSeconds;
            Combo = _sinceServe <= C.comboSeconds ? Combo + 1 : 1;
            _sinceServe = 0f;
            Stats.BestCombo = Math.Max(Stats.BestCombo, Combo);
            float tip = Math.Min(C.comboTipMax, C.comboTipStep * (Combo - 1));
            var m = S.Db.Menus.Find(x => x.id == g.Menu);
            var r = S.SettleShiftServe(g.Guest, m, g.Favorite, tip, g.Seat);
            g.Coins += r.coins;                           // 코인은 나갈 때 테이블에 남김 → 치우며 받음
            Stats.Served++; Stats.Hearts += r.hearts;
            if (g.Favorite) Stats.Favorites++;
            OnServed?.Invoke(g, r.hearts, Combo);
        }

        private void Collect(ShiftSeat seat)
        {
            if (seat.Coins > 0) { S.CollectShiftCoins(seat.Coins, seat.Cell); Stats.Coins += seat.Coins; seat.Coins = 0; }
            seat.Dirty = false;
        }

        /// <summary>
        /// 기구 앞에서: 다 된 것 꺼내기 → 손에 든 걸 다음 단계로(토핑대) → 기다리는 주문만큼 새로 켜기.
        /// 아무것도 못 했는데 도는 중이면 다 될 때까지 옆에서 기다림 (미리 눌러 둔 '꺼내기'가 헛걸음이 안 되게). 반환 = 기다릴 시간.
        /// </summary>
        private float DoStation(ShiftStation st)
        {
            if (st == null) return 0f;
            bool acted = false;
            foreach (var sl in st.Slots)
                if (sl.Done && Hands.Count < HandsMax) { Hands.Add(sl.Product); sl.Product = null; acted = true; }
            for (int i = 0; i < Hands.Count; i++)
            {
                var up = UpgradeOf(Hands[i], st.Id);
                var free = st.Slots.Find(x => x.Product == null);
                if (up == null || free == null) continue;
                Hands.RemoveAt(i); i--;
                free.Product = up.id; free.Total = free.Remaining = SecondsFor(up, 1, st.Id);
                acted = true;
            }
            var baseM = BaseProduct(st.Id);
            if (baseM != null)
            {
                int want = Demand(baseM);
                foreach (var sl in st.Slots)
                {
                    if (sl.Product != null) continue;
                    if (want <= 0 && acted) break;          // 주문이 없으면 일부러 누른 한 번만
                    sl.Product = baseM.id; sl.Total = sl.Remaining = SecondsFor(baseM, 0, st.Id);
                    want--; acted = true;
                }
            }
            if (acted || Hands.Count >= HandsMax) return 0f;
            float soonest = float.MaxValue;
            foreach (var sl in st.Slots) if (sl.Busy) soonest = Math.Min(soonest, sl.Remaining);
            return soonest < float.MaxValue ? soonest + 0.05f : 0f;
        }

        /// <summary>주문 중 이 기본 메뉴가 필요한 수 − 이미 있는 것(손·기구).</summary>
        public int Demand(MenuDef baseM)
        {
            int need = 0;
            foreach (var g in Guests)
            {
                if (g.State != ShiftGuestState.Ordered || g.Menu == null) continue;
                var m = S.Db.Menus.Find(x => x.id == g.Menu);
                if (m != null && m.station == baseM.station) need++;
            }
            int have = 0;
            foreach (var h in Hands) { var m = S.Db.Menus.Find(x => x.id == h); if (m != null && m.station == baseM.station) have++; }
            foreach (var st in Stations) foreach (var sl in st.Slots)
                { if (sl.Product == null) continue; var m = S.Db.Menus.Find(x => x.id == sl.Product); if (m != null && m.station == baseM.station) have++; }
            return need - have;
        }
    }
}

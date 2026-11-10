using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>영업 중 직원 한 명 (위치는 사장님처럼 칸 단위).</summary>
    public class ShiftStaff
    {
        public string Id;
        /// <summary>"clean" = 그릇 치우기 · "serve" = 픽업대 음식 나르기.</summary>
        public string Job;
        /// <summary>임시 그림으로 쓰는 손님 그림 id (직원 그림이 생기면 Sprites/Staff/{Id}).</summary>
        public string Look;
        public double X, Y;
        public readonly List<Cell> Path = new List<Cell>();
        /// <summary>0 = 쉼 · 1 = 픽업대로(serve) / 그릇 자리로(clean) · 2 = 손님에게.</summary>
        public int Step;
        public Cell Target;
        public string Carry;
        public float Working;
        public bool FacingRight, FacingAway;
        /// <summary>옆으로 걷는 중 (옆모습 그림).</summary>
        public bool Sideways;
        public Cell Cell => new Cell((int)Math.Floor(X), (int)Math.Floor(Y));
        public bool Moving => Path.Count > 0;
    }

    /// <summary>
    /// v6 영업 직원 (docs/game-design-v6.md 5장, 2026-11-10 사용자 "추천하는 방식으로 해줘"): 고용(GameSession.Hire)한 직원이 영업 때 나와 맡은 일 한 가지만 함.
    /// 치우기 직원 = 다 먹은 그릇 · 서빙 직원 = 픽업대 음식(쿠키·케이크)만 — 음료는 사장님만 내림.
    /// 사장님보다 느리고(staffSpeedRatio, 레벨마다 조금 빨라지지만 staffSpeedMax까지) 콤보를 안 올림 → 급한 손님은 사장님이 직접.
    /// </summary>
    public partial class Shift
    {
        public readonly List<ShiftStaff> Staff = new List<ShiftStaff>();

        public float StaffSpeed(string id)
        {
            int lv = Math.Max(1, S.StaffLevel(id));
            return OwnerSpeed * Math.Min(Math.Max(0.1f, C.staffSpeedMax), Math.Max(0.1f, C.staffSpeedRatio) + C.staffSpeedPerLevel * (lv - 1));
        }

        private void PlaceStaff()
        {
            Staff.Clear();
            if (C.staff == null) return;
            int n = 0;
            foreach (var d in C.staff)
            {
                if (S.StaffLevel(d.id) <= 0) continue;
                // 대기 자리: 픽업대 오른쪽 아래부터 한 칸씩 (사장님 자리·통로를 안 막게 — 서로 겹쳐 지나갈 수 있음)
                var home = NearestWalk(new Cell(Math.Min(L.Width - 1, PickupCell.X + 2 + n), PickupCell.Y + (S.CafeV6 ? 2 : 1)));
                Staff.Add(new ShiftStaff { Id = d.id, Job = d.job, Look = d.look, X = home.X + 0.5, Y = home.Y + 0.5 });
                n++;
            }
        }

        private int StaffCarry(string menu) { int n = 0; foreach (var st in Staff) if (st.Carry == menu) n++; return n; }

        private void TickStaff(float dt)
        {
            foreach (var st in Staff)
            {
                if (st.Working > 0f)
                {
                    st.Working -= dt;
                    if (st.Working > 0f) continue;
                    st.Working = 0f;
                    StaffArrived(st);
                    continue;
                }
                if (st.Path.Count == 0 && st.Step == 0) { StaffAssign(st); if (st.Path.Count == 0 && st.Step != 0) st.Working = Math.Max(0.05f, C.staffActionSeconds); continue; }
                double move = StaffSpeed(st.Id) * dt;
                while (move > 0 && st.Path.Count > 0)
                {
                    var n = st.Path[0];
                    double tx = n.X + 0.5, ty = n.Y + 0.5, dx = tx - st.X, dy = ty - st.Y;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (Math.Abs(dx) > 0.01) st.FacingRight = dx > 0;
                    if (Math.Abs(dy) > 0.01) st.FacingAway = dy < 0;
                    st.Sideways = Math.Abs(dx) > Math.Abs(dy);
                    if (d <= move) { st.X = tx; st.Y = ty; st.Path.RemoveAt(0); move -= d; }
                    else { st.X += dx / d * move; st.Y += dy / d * move; move = 0; }
                }
                if (st.Path.Count == 0 && st.Step != 0) st.Working = Math.Max(0.05f, C.staffActionSeconds);
            }
        }

        private bool StaffGo(ShiftStaff st, List<Cell> path, int step, Cell target)
        {
            if (path == null) return false;
            st.Path.Clear(); st.Path.AddRange(path);
            st.Step = step; st.Target = target;
            return true;
        }

        /// <summary>쉬는 직원에게 다음 일을 줌.</summary>
        private void StaffAssign(ShiftStaff st)
        {
            if (st.Job == "clean")
            {
                ShiftSeat best = null; int bd = int.MaxValue;
                foreach (var s in Seats.Values)
                {
                    if (!s.Dirty || Staff.Exists(o => o != st && o.Job == "clean" && o.Step != 0 && o.Target == s.Cell)) continue;
                    int d = Math.Abs(s.Cell.X - st.Cell.X) + Math.Abs(s.Cell.Y - st.Cell.Y);
                    if (d < bd) { bd = d; best = s; }
                }
                if (best != null) StaffGo(st, PathBesideSeat(st.Cell, best.Cell), 1, best.Cell);
                return;
            }
            if (st.Job != "serve") return;
            if (st.Carry != null)
            {
                var g = StaffGuestFor(st, st.Carry);
                if (g != null) StaffGo(st, PathBesideSeat(st.Cell, g.Seat), 2, g.Seat);
                return;
            }
            // 픽업대에 나와 있고, 아직 아무도 안 들고 간 음식 주문 중 가장 급한 손님
            ShiftGuest want = null;
            foreach (var g in Guests)
            {
                if (g.State != ShiftGuestState.Waiting || g.Menu == null || IsPour(g.Menu) || !Pickup.Contains(g.Menu)) continue;
                if (WaitingOrders(g.Menu) <= HeldCount(g.Menu) + StaffCarry(g.Menu)) continue;   // 사장님·다른 직원이 이미 들고 감
                if (want == null || g.PatienceLeft < want.PatienceLeft) want = g;
            }
            if (want != null && HasPickup) StaffGo(st, PathInFrontOf(st.Cell, PickupCell), 1, want.Seat);
        }

        /// <summary>이 메뉴를 기다리는 손님 (가장 급한 손님).</summary>
        private ShiftGuest StaffGuestFor(ShiftStaff st, string menu)
        {
            ShiftGuest want = null;
            foreach (var g in Guests)
                if (g.State == ShiftGuestState.Waiting && g.Menu == menu && (want == null || g.PatienceLeft < want.PatienceLeft)) want = g;
            return want;
        }

        /// <summary>도착해서 잠깐 일한 뒤.</summary>
        private void StaffArrived(ShiftStaff st)
        {
            int step = st.Step;
            st.Step = 0;
            if (st.Job == "clean")
            {
                if (Seats.TryGetValue(st.Target, out var seat) && seat.Dirty) { Clean(seat); Stats.StaffCleaned++; }
                return;
            }
            if (step == 1)   // 픽업대: 그 손님이 시킨 걸 듦 (그새 사장님이 가져갔으면 빈손으로 다음 일)
            {
                var g = GuestAtSeat(st.Target);
                string menu = g != null && g.State == ShiftGuestState.Waiting ? g.Menu : null;
                int i = menu != null ? Pickup.IndexOf(menu) : -1;
                if (i < 0) return;
                Pickup.RemoveAt(i);
                st.Carry = menu;
                StaffGo(st, PathBesideSeat(st.Cell, st.Target), 2, st.Target);
                return;
            }
            if (step == 2)   // 손님 옆: 아직 기다리면 건넴, 사장님이 먼저 줬으면 들고 있다가 같은 걸 시킨 다음 손님에게
            {
                var g = GuestAtSeat(st.Target);
                if (g == null || g.State != ShiftGuestState.Waiting || g.Menu != st.Carry) return;
                var item = new HeldItem { Menu = st.Carry, Grade = PourGrade.Good };
                st.Carry = null;
                Serve(g, item, true);
            }
        }
    }
}

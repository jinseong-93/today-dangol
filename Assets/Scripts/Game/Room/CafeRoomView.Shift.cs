using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v5 영업 그리기 (docs/game-design-v5.md, 2026-11-08 재미 확인판): 카운터 기구 · 영업 손님(문 앞 → 자리 → 나감) · 사장님(규칙 위치 그대로) · 손에 든 것.
    /// 사장님 위치는 Shift가 정함(걷는 시간이 게임). 손님 걸음은 연출이지만 속도는 Shift.guestCellsPerSecond에 맞춤.
    /// </summary>
    public partial class CafeRoomView
    {
        private bool ShiftOn => S.ShiftMode && S.EditSpace == CafeSpace.Cafe;

        private class ShiftWalker : Walker
        {
            public int Id;
            public string GuestId;
            public float Alpha;
            public int LastState = -1;
            public int LastSlot = -9;
            public bool Leaving;
            public Cell Seat;
            public bool Seated;
        }

        private readonly Dictionary<int, ShiftWalker> _shiftWalkers = new Dictionary<int, ShiftWalker>();
        private readonly List<int> _shiftGone = new List<int>();

        private float ShiftGuestSpeed => Mathf.Max(1f, S.Config.shift.guestCellsPerSecond) * CW * 1.15f;

        /// <summary>문 앞 줄 자리 (앞 데크). 겹치지 않게 칸 가운데에서 살짝 아래.</summary>
        private Vector2 ShiftDoorPos(int slot) => CellCenter(S.Shift.DoorCell(Mathf.Max(0, slot))) + new Vector2(0f, -4f);

        private void UpdateShift(float dt)
        {
            if (!ShiftOn) return;
            var sh = S.Shift;
            var seen = new HashSet<int>();
            foreach (var g in sh.Guests)
            {
                seen.Add(g.Id);
                if (!_shiftWalkers.TryGetValue(g.Id, out var w))
                {
                    w = new ShiftWalker { Id = g.Id, GuestId = g.Guest.id, Pos = OutsidePos, Alpha = 0f };
                    AddGardenWalk(w, false);
                    _shiftWalkers[g.Id] = w;
                }
                int st = (int)g.State;
                if (st == w.LastState && (g.State != ShiftGuestState.AtDoor || g.DoorSlot == w.LastSlot)) continue;
                switch (g.State)
                {
                    case ShiftGuestState.AtDoor:
                        w.Path.Add(ShiftDoorPos(g.DoorSlot));
                        break;
                    case ShiftGuestState.Walking:
                    case ShiftGuestState.Browsing:
                    case ShiftGuestState.WantsOrder:
                    case ShiftGuestState.Ordered:
                    case ShiftGuestState.Eating:
                        if (!w.Seated)
                        {
                            w.Path.Clear();
                            AddPath(w, CellOf(w.Pos), g.Seat, SitPos(g.Seat));
                            w.Seat = g.Seat; w.Seated = true;
                        }
                        break;
                    case ShiftGuestState.Gone:
                        StartLeaving(w);
                        break;
                }
                w.LastState = st; w.LastSlot = g.DoorSlot;
            }
            foreach (var kv in _shiftWalkers) if (!seen.Contains(kv.Key) && !kv.Value.Leaving) StartLeaving(kv.Value);

            _shiftGone.Clear();
            foreach (var kv in _shiftWalkers)
            {
                var w = kv.Value;
                bool outside = w.Pos.y < -(S.Layout.Height * CD + _layout.porch);
                Step(w, ShiftGuestSpeed * (outside ? 2f : 1f) * dt);
                if (w.Leaving)
                {
                    if (w.Path.Count <= 1 && (w.Pos - OutsidePos).magnitude < FadeDistance) w.Alpha = Mathf.MoveTowards(w.Alpha, 0f, dt * 2.5f);
                    if (w.Path.Count == 0 && w.Alpha <= 0f) _shiftGone.Add(kv.Key);
                }
                else w.Alpha = Mathf.MoveTowards(w.Alpha, 1f, dt * 4f);
            }
            foreach (var id in _shiftGone) _shiftWalkers.Remove(id);
        }

        private void StartLeaving(ShiftWalker w)
        {
            if (w.Leaving) return;
            w.Leaving = true;
            var from = w.Seated && IsAt(w, SitPos(w.Seat)) ? w.Seat : CellOf(w.Pos);
            w.Path.Clear();
            AddPath(w, from, EntranceCell, MatPos);
            AddGardenWalk(w, true);
        }

        private void DrawShift()
        {
            if (!ShiftOn) return;
            var sh = S.Shift;
            // 카운터: 기구 칸에 나무 판 + 기구 그림 (그림은 아직 UI 아이콘 16px을 3배로 — 재미 확인판, 나중에 새로 그림)
            foreach (var sp in S.Config.shift.stations)
            {
                var c = new Cell(sp.x, sp.y);
                var pos = CellCenter(c);
                Put(_cellMark, pos, c.Y * 10 - 1, new Color(0.55f, 0.38f, 0.24f, 0.95f));
                var def = S.Db.GetStation(sp.station);
                bool owned = S.OwnsStation(sp.station);
                var icon = def != null ? IconSprite(def.icon) : null;
                if (icon != null) Put(icon, pos + new Vector2(0f, -6f), c.Y * 10 + 1, owned ? Color.white : new Color(1f, 1f, 1f, 0.35f), new Vector2(2.5f, 2.5f));
            }
            foreach (var w in _shiftWalkers.Values) DrawShiftGuest(w);
        }

        private void DrawShiftGuest(ShiftWalker w)
        {
            bool moving = w.Path.Count > 0;
            bool seated = !moving && w.Seated && !w.Leaving;
            Sprite side = moving && w.Sideways ? GuestSprite(w.GuestId + "_side") : null;
            var g = side ?? (moving && w.FacingAway ? GuestSprite(w.GuestId + "_back") : null) ?? GuestSprite(w.GuestId);
            bool flip = moving && w.FacingRight;
            if (seated)
            {
                var face = FaceOf(S.Layout, w.Seat);
                var sp = face == SeatFace.Back ? GuestSprite(w.GuestId + "_back") : face == SeatFace.Front ? null : GuestSprite(w.GuestId + "_side");
                if (sp != null) { g = sp; flip = face == SeatFace.Right; }
            }
            if (g == null || w.Alpha <= 0f) return;
            float phase = (w.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            var scale = moving && phase < 0.12f ? new Vector2(1.08f, 0.9f) : Vector2.one;
            int depth = seated ? w.Seat.Y : Mathf.FloorToInt(-w.Pos.y / CD);
            var tint = Color.white; tint.a = w.Alpha;
            if (!seated) DrawGroundShadow(w.Pos, lift, depth * 10 + 4, w.Alpha);
            Put(g, w.Pos + new Vector2(0f, lift), depth * 10 + 5, tint, scale, flip);
        }

        /// <summary>영업 중 사장님: 규칙 위치를 그대로 (칸 단위 → 월드).</summary>
        private void SyncShiftOwner()
        {
            var sh = S.Shift;
            var p = new Vector2((float)sh.OwnerX * CW, -(float)sh.OwnerY * CD);
            var d = p - _owner.Pos;
            if (d.magnitude > 0.05f)
            {
                if (Mathf.Abs(d.x) > 0.05f) _owner.FacingRight = d.x > 0f;
                if (Mathf.Abs(d.y) > 0.05f) _owner.FacingAway = d.y > 0f;
                _owner.Sideways = Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.2f;
                _owner.Traveled += d.magnitude;
            }
            _owner.Pos = p;
            _ownerPlaced = true;
            _shiftOwnerMoving = sh.OwnerPath.Count > 0;
        }

        private bool _shiftOwnerMoving;

        /// <summary>사장님 손에 든 것: 머리 위에 메뉴 아이콘 (두 손 = 두 개).</summary>
        private void DrawShiftHands()
        {
            if (!ShiftOn) return;
            var hands = S.Shift.Hands;
            int depth = Mathf.FloorToInt(-_owner.Pos.y / CD);
            for (int i = 0; i < hands.Count; i++)
            {
                var ic = IconSprite("menu_" + hands[i]);
                if (ic == null) continue;
                float x = (i - (hands.Count - 1) / 2f) * 22f;
                Put(ic, _owner.Pos + new Vector2(x, 60f), depth * 10 + 8, Color.white, new Vector2(1.25f, 1.25f));
            }
        }

        // ---------------------------------------------------------------- GameGui가 쓰는 것

        /// <summary>영업 손님 머리 위 (IMGUI). 걷는 중이면 지금 위치.</summary>
        public Vector2 GuiAboveShiftGuest(ShiftGuest g)
        {
            if (_shiftWalkers.TryGetValue(g.Id, out var w))
            {
                bool seated = w.Path.Count == 0 && w.Seated && !w.Leaving;
                if (seated && FaceOf(S.Layout, w.Seat) == SeatFace.Back) return WorldToGui(w.Pos + new Vector2(24f, 34f));
                return WorldToGui(w.Pos + new Vector2(0f, 46f));
            }
            return WorldToGui(CellCenter(g.Seat) + new Vector2(0f, 46f));
        }

        /// <summary>영업 손님 몸통 (누르기 칸, IMGUI).</summary>
        public Rect GuiShiftGuestBody(ShiftGuest g)
        {
            Vector2 feet = _shiftWalkers.TryGetValue(g.Id, out var w) ? w.Pos : CellCenter(g.Seat);
            var a = WorldToGui(feet + new Vector2(-20f, 44f));
            var b = WorldToGui(feet + new Vector2(20f, -4f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public bool ShiftGuestArrived(ShiftGuest g) => _shiftWalkers.TryGetValue(g.Id, out var w) && w.Path.Count == 0 && w.Alpha > 0.5f;

        /// <summary>기구 위 (IMGUI) — 진행 막대·다 됨 표시.</summary>
        public Vector2 GuiAboveCell(Cell c, float up) => WorldToGui(CellCenter(c) + new Vector2(0f, up));
    }
}

using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v6 영업 그리기 (docs/game-design-v6.md, 2026-11-09 1분 확인판): 카운터(커피 머신 · 픽업대 · 주방) · 손님(문 앞 → 자리 → 나감) · 사장님(규칙 위치 그대로) · 손에 든 것.
    /// 손맛: 서빙 코인·하트 · 완벽 반짝임 · 넘침 먼지 · 5·10·20콤보 색종이 · 효과음(Sfx). 규칙 코드는 이벤트만 내고, 이펙트·소리는 여기서 고름.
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
        private Shift _shiftHooked;

        /// <summary>GameGui가 띄우는 글자 (콤보 숫자·완벽·넘침): 월드 위치, 문구, 색, 크기 배수.</summary>
        public readonly List<(Vector2 world, string text, Color color, float size, float t0)> ShiftPops = new List<(Vector2, string, Color, float, float)>();
        /// <summary>콤보가 오른 순간 (띠의 콤보 숫자를 통통 튀게).</summary>
        public float ComboBumpAt { get; private set; } = -9f;

        private float ShiftGuestSpeed => Mathf.Max(1f, S.Config.shift.guestCellsPerSecond) * CW * 1.15f;

        /// <summary>
        /// 문 앞 줄 자리. 예전 방은 앞 데크 줄에 옆으로 (칸 가운데에서 살짝 아래).
        /// v6 '마을 속 카페'는 문 양옆이 벽 밑단·꽃밭이라 (2026-11-09부터 적어 둔 한계) 문 → 발매트 → 디딤돌로 아래로 한 줄, 좌우로 조금 어긋나게.
        /// 규칙의 문 칸(DoorCell)은 걷는 시간 어림에만 쓰여 그대로.
        /// </summary>
        private Vector2 ShiftDoorPos(int slot)
        {
            slot = Mathf.Max(0, slot);
            if (V6Room) return MatPos + new Vector2(slot == 0 ? 0f : slot % 2 == 1 ? -10f : 10f, -4f - slot * 42f);
            return CellCenter(S.Shift.DoorCell(slot)) + new Vector2(0f, -4f);
        }

        private void HookShift(Shift sh)
        {
            if (_shiftHooked == sh) return;
            _shiftHooked = sh;
            sh.OnServed += r =>
            {
                Sfx.I.Play("serve", r.ByStaff ? 0.5f : 1f);   // 직원이 건넨 건 작게 (콤보 소리 없음)
                Sfx.I.Play("coin", r.ByStaff ? 0.4f : 0.7f);
                var head = SitPos(r.Guest.Seat) + new Vector2(0f, 64f);
                if (r.Band == PatienceBand.Green && r.Combo >= 1)
                {
                    Sfx.I.Combo(r.Combo);
                    ComboBumpAt = Time.unscaledTime;
                    if (r.Combo >= 2) Pop(head + new Vector2(0f, 18f), string.Format(S.Db.Texts.Get("ui.shift_combo"), r.Combo), new Color(1f, 0.85f, 0.35f), 1.2f + Mathf.Min(0.8f, r.Combo * 0.06f));
                    if (S.Config.shift.comboFx.Contains(r.Combo))
                    {
                        _shakeAt = Time.unscaledTime; _shakeAmp = r.Combo >= 20 ? 3f : r.Combo >= 10 ? 2f : 1.5f;
                        Sfx.I.ComboBig(r.Combo);
                        PlayFx("confetti", head);
                        if (_cam != null) PlayFx("confetti", (Vector2)_cam.transform.position + new Vector2(0f, 60f), 0.1f);
                    }
                }
                if (r.Grade == PourGrade.Perfect) PlayFx("sparkle", head - new Vector2(0f, 24f), 0.05f);
                if (r.Special) { Sfx.I.Play("coin", 0.9f); PlayFx("coin", head - new Vector2(0f, 10f), 0.15f); Pop(head + new Vector2(0f, 40f), S.Db.Texts.Get("ui.special_served"), new Color(1f, 0.7f, 0.45f), 1.3f); }
            };
            sh.OnPoured += g =>
            {
                var at = CellCenter(sh.MachineCell) + new Vector2(0f, 40f);
                if (g == PourGrade.Perfect) { _cheerAt = Time.unscaledTime; Sfx.I.Play("perfect"); PlayFx("sparkle", at); Pop(at + new Vector2(0f, 20f), S.Db.Texts.Get("ui.pour_perfect"), new Color(1f, 0.85f, 0.35f), 1.4f); }
                else if (g == PourGrade.Good) { Sfx.I.Play("good"); Pop(at + new Vector2(0f, 20f), S.Db.Texts.Get("ui.pour_good"), Color.white, 1f); }
                else if (g == PourGrade.Spill) { Sfx.I.Play("spill"); PlayFx("poof", at - new Vector2(0f, 20f)); Pop(at + new Vector2(0f, 20f), S.Db.Texts.Get("ui.pour_spill"), new Color(0.93f, 0.55f, 0.42f), 1f); }
            };
            sh.OnComboBroken += was =>
            {
                Sfx.I.Play("break");
                var p = new Vector2((float)sh.OwnerX * CW, -(float)sh.OwnerY * CD) + new Vector2(0f, 80f);
                Pop(p, S.Db.Texts.Get("ui.combo_break"), new Color(0.93f, 0.55f, 0.42f), 1f);
            };
            sh.OnGuestLeftUnserved += g => Sfx.I.Play("sad", 0.8f);
            sh.OnCleaned += c => PlayFx("poof", CellCenter(c) + new Vector2(0f, -4f));
        }

        // ---------------------------------------------------------------- 사장님 영업 모습 (Gemini 요청서 docs/design/gemini-request-v6-shift.md)
        // 그림 파일이 생기면 바로 쓰임, 없으면 지금 그림 그대로: owner_tray_{front,back,side} · owner_walk2_{front,back,side} · owner_tray_walk2_* · owner_pour · owner_cheer

        private float _cheerAt = -9f;
        private const float CheerSeconds = 0.6f;

        /// <summary>영업 중 사장님 그림. view는 뒤집기 판단용으로 고쳐 돌려줌. null이면 예전 규칙.</summary>
        private Sprite ShiftOwnerSprite(ref string view, bool moving, float phase)
        {
            var sh = S.Shift;
            if (Time.unscaledTime - _cheerAt < CheerSeconds) { var c = OwnerHatSprite("owner_cheer"); if (c != null) { view = "owner_cheer"; return c; } }
            if (sh.Pouring || (sh.AtMachine && !moving)) { view = "owner_back"; return OwnerHatSprite("owner_pour") ?? OwnerHatSprite("owner_back"); }
            // 서 있을 땐 앉은 옆모습(owner_base) 대신 서 있는 앞모습 — 영업 중엔 늘 서서 일함
            if (view == null) view = "owner_front";
            string dir = view.Substring("owner_".Length);
            bool tray = sh.Hands.Count > 0;
            bool step2 = moving && phase >= 0.5f;
            Sprite sp = null;
            if (tray && step2) sp = OwnerHatSprite("owner_tray_walk2_" + dir);
            if (sp == null && tray) sp = OwnerHatSprite("owner_tray_" + dir);
            if (sp == null && step2) sp = OwnerHatSprite("owner_walk2_" + dir);
            return sp ?? OwnerHatSprite(view);
        }

        /// <summary>사장님 바로 앞 1~2줄에 손님이 있고 가로로 겹치면 가려진 것으로 봄 (손님 48px · 칸 깊이 24px).</summary>
        private bool OwnerHiddenByGuest(int ownerRow)
        {
            foreach (var w in _shiftWalkers.Values)
            {
                if (w.Alpha < 0.5f) continue;
                int row = w.Seated && w.Path.Count == 0 ? w.Seat.Y : Mathf.FloorToInt(-w.Pos.y / CD);
                if (row <= ownerRow || row > ownerRow + 2) continue;
                if (Mathf.Abs(w.Pos.x - _owner.Pos.x) < 30f) return true;
            }
            return false;
        }

        // 화면 흔들림 (5·10·20콤보)
        private float _shakeAt = -9f, _shakeAmp;
        private const float ShakeSeconds = 0.3f;

        private Vector2 ShakeOffset()
        {
            float t = Time.unscaledTime - _shakeAt;
            if (t >= ShakeSeconds || !ShiftOn) return Vector2.zero;
            float a = _shakeAmp * (1f - t / ShakeSeconds);
            return new Vector2(Mathf.Sin(t * 90f) * a, Mathf.Cos(t * 70f) * a * 0.6f);
        }

        private void Pop(Vector2 world, string text, Color color, float size)
        {
            if (ShiftPops.Count > 12) ShiftPops.RemoveAt(0);
            ShiftPops.Add((world, text, color, size, Time.unscaledTime));
        }

        private bool _wasRush;

        private void UpdateShift(float dt)
        {
            if (!ShiftOn) { Sfx.I.Pour(false, 0f); return; }
            var sh = S.Shift;
            HookShift(sh);
            Sfx.I.Pour(sh.Pouring, sh.PourFill);
            bool rush = sh.IsRush;
            if (rush && !_wasRush) Sfx.I.Play("rush");
            _wasRush = rush;
            // 서빙 결제 → 코인·하트 이펙트 (영업 중엔 UpdateOwner가 결제를 안 봐서 여기서)
            foreach (var p in S.Payments) if (_seenPayments.Add(p)) FxForPayment(p);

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
                    case ShiftGuestState.Waiting:
                    case ShiftGuestState.Eating:
                        if (!w.Seated)
                        {
                            // 아직 정원 길·문 앞으로 걸어오는 중이면 그 길을 두고 입구에서 자리로 이어 감 (2026-11-09 코드 검토:
                            // 자동 착석이라 처음 보는 상태가 Walking → 길을 지우면 정원에서 벽을 뚫고 대각선으로 미끄러졌음)
                            if (w.Path.Count > 0) AddPath(w, EntranceCell, g.Seat, SitPos(g.Seat));
                            else { w.Path.Clear(); AddPath(w, CellOf(w.Pos), g.Seat, SitPos(g.Seat)); }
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
            // 자리에 실제로 닿은 손님 → 주문 (인내심은 이때부터 말풍선과 함께)
            foreach (var g in sh.Guests)
                if (g.State == ShiftGuestState.Walking && _shiftWalkers.TryGetValue(g.Id, out var aw) && aw.Seated && aw.Path.Count == 0) sh.Arrive(g);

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
            // 카운터: tools/design/counter_px.py 손그림 (칸끼리 이어 붙고, 맨 끝 칸만 옆판). 그림이 없으면 예전처럼 아이콘을 키워 그림
            var xs = new HashSet<int>();
            foreach (var sp in S.ShiftStations) if (sp.y == 0) xs.Add(sp.x);
            foreach (var sp in S.ShiftStations)
            {
                if (V6Room) break;                     // v6 배경에 카운터·머신·오븐이 그려져 있음
                var c = new Cell(sp.x, sp.y);
                var pos = CellCenter(c);
                bool left = !xs.Contains(sp.x - 1), right = !xs.Contains(sp.x + 1);
                string name = sp.role == "machine" ? "counter_machine" : sp.role == "pickup" ? "counter_pickup" : sp.role == "kitchen" ? "counter_kitchen" : "counter_plain";
                var csp = CounterSprite(name + (left && right ? "_lr" : left ? "_l" : right ? "_r" : ""));
                var wob = sp.role == "machine" && sh.Pouring ? new Vector2(Mathf.Sin(Time.unscaledTime * 60f) * 0.6f, 0f) : Vector2.zero;   // 내리는 중 살짝 떨림
                if (csp != null) { Put(csp, pos + wob, c.Y * 10, Color.white); continue; }
                Put(_cellMark, pos, c.Y * 10 - 1, new Color(0.55f, 0.38f, 0.24f, 0.95f));
                string icon = sp.role == "machine" ? "station_coffee" : sp.role == "kitchen" ? "station_oven" : null;
                var ic = icon != null ? IconSprite(icon) : null;
                if (ic != null) Put(ic, pos + new Vector2(0f, -6f) + wob, c.Y * 10 + 1, Color.white, new Vector2(2.5f, 2.5f));
            }
            // 픽업대 위 다 된 음식 (한 줄로)
            if (sh.HasPickup)
            {
                var pp = StationCenter(sh.PickupCell);
                // v6: 빈 카운터 위에 체크 깔개 + 종 (tools/design/pickup_mat_px.py) — 그림만으로는 어디가 픽업대인지 안 보였음 (2026-11-11 사용자 스크린샷)
                var mat = V6Room ? CounterSprite("pickup_mat") : null;
                if (mat != null) Put(mat, pp + new Vector2(0f, CounterTopV6 - 2f), sh.PickupCell.Y * 10 + 1, Color.white);
                for (int i = 0; i < sh.Pickup.Count; i++)
                {
                    var ic = IconSprite("menu_" + sh.Pickup[i]);
                    if (ic == null) continue;
                    float x = (i - (sh.Pickup.Count - 1) / 2f) * 12f;
                    // v6: 음식 밑변을 쟁반 윗면 가운데로 (2026-11-19: 아이콘 아래 빈 2줄 때문에 쟁반 뒤 가장자리에 떠 보였음)
                    Put(ic, pp + new Vector2(x - (V6Room ? 3f : 4f), (V6Room ? CounterTopV6 - 3f : CounterTop) + (i % 2) * (V6Room ? 2f : 3f)), sh.PickupCell.Y * 10 + 2 + i, Color.white, new Vector2(V6Room ? 1.1f : 0.85f, V6Room ? 1.1f : 0.85f));
                }
            }
            foreach (var w in _shiftWalkers.Values) DrawShiftGuest(w);
            foreach (var st in sh.Staff) DrawShiftStaff(st);
        }

        /// <summary>
        /// 영업 직원 (2026-11-10): 규칙 위치 그대로. 그림 = Sprites/Staff/{id}(_back · _side)가 있으면 그것, 없으면 임시로 손님 그림(look) —
        /// 손님과 헷갈리지 않게 머리 위에 직원 아이콘을 띄움. 서빙 직원이 든 음식은 아이콘 자리에.
        /// </summary>
        private void DrawShiftStaff(ShiftStaff st)
        {
            var pos = new Vector2((float)st.X * CW, -(float)st.Y * CD);
            bool moving = st.Moving;
            // 옆모습 그림은 왼쪽을 봄 → 오른쪽으로 갈 때 뒤집음. 앞·뒷모습은 안 뒤집음 (행주·접시 손이 바뀌어 보임)
            Sprite side = moving && st.Sideways ? StaffSprite(st, "_side") : null;
            var g = side ?? (moving && st.FacingAway ? StaffSprite(st, "_back") : null) ?? StaffSprite(st, "");
            if (g == null) return;
            bool flip = side != null && st.FacingRight;
            float phase = (Time.unscaledTime * 2.2f) % 1f;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            int depth = Mathf.FloorToInt(-pos.y / CD);
            DrawGroundShadow(pos, lift, depth * 10 + 4, 1f);
            Put(g, pos + new Vector2(0f, lift), depth * 10 + 5, Color.white, Vector2.one, flip);
            // 직원 그림(앞치마)이 있으면 직원 아이콘은 안 띄움 — 임시 손님 그림일 때만. 든 음식은 늘 보임
            bool ownArt = StaffHasOwnArt(st.Id);
            var badge = st.Carry != null ? IconSprite("menu_" + st.Carry) : ownArt ? null : IconSprite(st.Job == "clean" ? "staff_busser" : st.Job == "pour" ? "staff_cook" : "staff_server");
            if (badge != null) Put(badge, pos + new Vector2(0f, 56f + lift), depth * 10 + 8, Color.white, st.Carry != null ? new Vector2(1.1f, 1.1f) : new Vector2(0.8f, 0.8f));
        }

        private readonly Dictionary<string, bool> _staffOwnArt = new Dictionary<string, bool>();

        /// <summary>직원 그림 파일이 있는지 (한 번만 찾아 봄 — 매 프레임 Resources.Load를 부르지 않게).</summary>
        private bool StaffHasOwnArt(string id)
        {
            if (!_staffOwnArt.TryGetValue(id, out bool has)) _staffOwnArt[id] = has = Resources.Load<Texture2D>("Sprites/Staff/" + id) != null;
            return has;
        }

        private Sprite StaffSprite(ShiftStaff st, string suffix)
        {
            string key = "staff:" + st.Id + suffix;
            if (_sprites.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Staff/" + st.Id + suffix);
            s = tex != null ? MakeSprite(key, tex, tex.width / 2f, 1f) : GuestSprite(st.Look + suffix);
            _sprites[key] = s;
            return s;
        }

        /// <summary>카운터 윗면 높이 (counter_px.TOP_H) — 픽업대 음식·잔 게이지를 그 위에 얹음.</summary>
        private const float CounterTop = 22f;
        /// <summary>v6 배경 카운터 윗면 (그림에서 잰 값: 기구 칸 가운데 위 약 10px).</summary>
        private const float CounterTopV6 = 10f;

        /// <summary>카운터 그림: 기준점 = 아래 가운데에서 5px 위 (그림자 줄), counter_px.anchored.</summary>
        private Sprite CounterSprite(string id)
        {
            if (_sprites.TryGetValue("c:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Counter/" + id);
            s = tex == null ? null : MakeSprite("c:" + id, tex, tex.width / 2f, 5f);
            _sprites["c:" + id] = s;
            return s;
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
                // 먹는 모습 (Gemini 요청서 4번): 앞을 보고 앉은 자리에서 먹는 동안, 그림이 있으면
                var eg = S.Shift.GuestAtSeat(w.Seat);
                if (face == SeatFace.Front && eg != null && eg.State == ShiftGuestState.Eating) g = GuestSprite(w.GuestId + "_eat") ?? g;
            }
            if (g == null || w.Alpha <= 0f) return;
            float phase = (w.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : 0f;
            var scale = moving && phase < 0.12f ? new Vector2(1.08f, 0.9f) : Vector2.one;
            // 빨강(곧 감): 발을 동동 — 앉은 채로 위아래 1px 빠르게 (4-3)
            var sg = seated ? S.Shift.GuestAtSeat(w.Seat) : null;
            if (sg != null && sg.State == ShiftGuestState.Waiting && S.Shift.BandOf(sg) == PatienceBand.Red)
                lift += Mathf.Floor(Time.unscaledTime * 10f) % 2 == 0 ? 1f : 0f;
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

        /// <summary>사장님 손에 든 것: 머리 위에 메뉴 아이콘 (두 손 = 두 개). 완벽한 음료는 금색 점.</summary>
        private void DrawShiftHands()
        {
            if (!ShiftOn) return;
            var hands = S.Shift.Hands;
            int depth = Mathf.FloorToInt(-_owner.Pos.y / CD);
            for (int i = 0; i < hands.Count; i++)
            {
                var ic = IconSprite("menu_" + hands[i].Menu);
                if (ic == null) continue;
                float x = (i - (hands.Count - 1) / 2f) * 22f;
                Put(ic, _owner.Pos + new Vector2(x, 60f), depth * 10 + 8, Color.white, new Vector2(1.25f, 1.25f));
                if (hands[i].Grade == PourGrade.Perfect)
                    Put(_cellMark, _owner.Pos + new Vector2(x + 9f, 72f), depth * 10 + 9, new Color(1f, 0.85f, 0.35f), new Vector2(4f / CW, 4f / CD));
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

        /// <summary>기구 위 (IMGUI) — 진행 막대·잔 게이지.</summary>
        public Vector2 GuiAboveCell(Cell c, float up) => WorldToGui(CellCenter(c) + new Vector2(0f, up));

        private ShiftStationSpot StationSpot(Cell c) => S.ShiftStations.Find(s => s.x == c.X && s.y == c.Y);

        /// <summary>기구 그림의 가운데 (월드). v6 배경은 그림에서 잰 x(ax), 아니면 칸 가운데.</summary>
        /// <summary>v6 영업 사이 사장님을 누르는 칸 (모자 바꾸기, 2026-11-20). 그림보다 조금 넓게.</summary>
        public Rect GuiOwnerRect()
        {
            if (_cam == null) return new Rect();
            var a = WorldToGui(_owner.Pos + new Vector2(-18f, 60f));
            var b = WorldToGui(_owner.Pos + new Vector2(18f, -4f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private Vector2 StationCenter(Cell c)
        {
            var p = CellCenter(c);
            var sp = V6Room ? StationSpot(c) : null;
            if (sp != null && sp.ax > 0f) p.x = sp.ax;
            return p;
        }

        /// <summary>
        /// 기구 그림 위 (IMGUI) — 진행 막대·잔 게이지·안내 화살표. v6 배경은 그림 윗끝(top)에서 aboveTop만큼 위, 아니면 칸 가운데에서 upDefault만큼 위.
        /// </summary>
        public Vector2 GuiAboveStation(Cell c, float upDefault, float aboveTop)
        {
            var sp = V6Room ? StationSpot(c) : null;
            float up = sp != null && sp.top > 0f ? sp.top + aboveTop : upDefault;
            return WorldToGui(StationCenter(c) + new Vector2(0f, up));
        }

        public Vector2 GuiOfWorld(Vector2 world) => WorldToGui(world);

        /// <summary>사장님 머리 위 손 아이콘 i번 자리 (IMGUI, 누르면 내려놓기).</summary>
        public Rect GuiHandIcon(int i, int count)
        {
            float x = (i - (count - 1) / 2f) * 22f;
            var a = WorldToGui(_owner.Pos + new Vector2(x - 12f, 72f));
            var b = WorldToGui(_owner.Pos + new Vector2(x + 12f, 48f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }
}

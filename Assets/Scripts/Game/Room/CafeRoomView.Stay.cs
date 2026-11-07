using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v4 머무는 손님 (2026-11-07, game-design-v4 6장): 규칙(GameSession.Stay)이 정한 손님이 발매트 → 좋아하는 가구 근처로 걸어와
    /// 빈 의자(스툴·빈백 포함, 가구에서 2칸 안)가 있으면 앉고, 없으면 옆 빈 바닥에서 가구 쪽을 보고 쉼. 하트를 받을 때마다 머리 위 하트, 다 쉬면 걸어 나감.
    /// 왜 왔는지(좋아하는 가구 + 하트) 말풍선은 GameGui가 StayersOnScreen으로 그림. 연출만 — 규칙과 무관.
    /// 마을에 있는 동안 온 손님은 카페에 들어오면 이미 쉬는 자리에 있음(걸어오는 걸 놓치지 않게 하려고 처음 10초 안이면 걸어옴).
    /// </summary>
    public partial class CafeRoomView
    {
        private class Rester : Walker
        {
            public StayVisitor Stay;
            public Cell Spot;
            public Vector2 Furniture;
            public bool Leaving;
            public float Alpha = 1f;
            public int HeartsSeen;
            /// <summary>의자에 앉아 쉬는지 (Spot = 의자 칸).</summary>
            public bool Seated;
            /// <summary>자리에 도착한 때·마지막 하트 때 (말풍선을 잠깐 보이게).</summary>
            public float SettledAt = -1f, HeartAt = -10f;
        }

        private readonly List<Rester> _resters = new List<Rester>();

        private void UpdateResters(float dt)
        {
            var stayers = S.Stayers;
            // 새로 온 손님
            foreach (var st in stayers)
            {
                if (_resters.Exists(r => r.Stay == st)) continue;
                // 사용자 "카페 안 손님은 그냥 구경하러 오나" (2026-11-07) → 근처 빈 의자가 있으면 앉아서 쉼
                bool seated = SeatNear(st.Furniture, out var spot);
                if (!seated) spot = RestSpotNear(st.Furniture);
                var r = new Rester { Stay = st, Spot = spot, Seated = seated, Furniture = CellCenter(st.Furniture), HeartsSeen = st.HeartsGiven };
                var target = seated ? SitPos(spot) : CellCenter(spot);
                bool justCame = st.Remaining > S.Config.town.stay.staySeconds - 10f;
                if (justCame)
                {
                    r.Pos = OutsidePos; r.Alpha = 0f;
                    AddGardenWalk(r, false);
                    AddPath(r, EntranceCell, spot, target);
                }
                else r.Pos = target;
                _resters.Add(r);
            }
            // 다 쉬었거나 가구를 치움 → 걸어 나감
            foreach (var r in _resters)
            {
                if (r.Leaving || Contains(stayers, r.Stay)) continue;
                r.Leaving = true;
                r.Path.Clear();
                AddPath(r, CellOf(r.Pos), EntranceCell, MatPos);
                AddGardenWalk(r, true);
            }
            for (int i = _resters.Count - 1; i >= 0; i--)
            {
                var r = _resters[i];
                bool outside = r.Pos.y < -(S.Layout.Height * CD + _layout.porch);
                Step(r, WalkSpeed * (outside ? 2f : 1f) * dt);
                if (r.Leaving)
                {
                    if (r.Path.Count <= 1 && (r.Pos - OutsidePos).magnitude < FadeDistance) r.Alpha = Mathf.MoveTowards(r.Alpha, 0f, dt * 2.5f);
                    if (r.Path.Count == 0 && r.Alpha <= 0f) _resters.RemoveAt(i);
                    continue;
                }
                r.Alpha = Mathf.MoveTowards(r.Alpha, 1f, dt * 4f);
                if (r.SettledAt < 0f && r.Path.Count == 0) r.SettledAt = Time.unscaledTime;
                // 쉬는 동안 하트를 받으면 머리 위 하트 (카페를 보고 있을 때만)
                if (r.Stay.HeartsGiven > r.HeartsSeen)
                {
                    r.HeartsSeen = r.Stay.HeartsGiven;
                    r.HeartAt = Time.unscaledTime;
                    if (r.Path.Count == 0 && S.EditSpace == CafeSpace.Cafe) PlayFx("heart", r.Pos + new Vector2(0f, 46f));
                }
            }
        }

        private static bool Contains(IReadOnlyList<StayVisitor> list, StayVisitor st)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == st) return true;
            return false;
        }

        /// <summary>
        /// 가구 옆 빈 바닥: 오른쪽·왼쪽(옆모습으로 가구를 봄 — 얼굴이 보임) → 앞 대각 → 앞(아래, 뒷모습) 순서. 다른 쉬는 손님과 안 겹치게. 없으면 가장 가까운 빈 바닥.
        /// (2026-11-07 Unity 확인: 처음엔 앞 칸부터 골라 뒷모습만 보여 누가 왔는지 몰랐음)
        /// </summary>
        private Cell RestSpotNear(Cell f)
        {
            Cell[] around = { new Cell(f.X + 1, f.Y), new Cell(f.X - 1, f.Y), new Cell(f.X + 1, f.Y + 1), new Cell(f.X - 1, f.Y + 1),
                              new Cell(f.X, f.Y + 1), new Cell(f.X, f.Y - 1) };
            foreach (var c in around) if (FreeRestCell(c)) return c;
            Cell best = EntranceCell; int bestD = int.MaxValue;
            for (int y = 0; y < S.Layout.Height; y++)
                for (int x = 0; x < S.Layout.Width; x++)
                {
                    var c = new Cell(x, y);
                    int d = Mathf.Abs(c.X - f.X) + Mathf.Abs(c.Y - f.Y);
                    if (d < bestD && FreeRestCell(c)) { best = c; bestD = d; }
                }
            return best;
        }

        /// <summary>좋아하는 가구에서 2칸 안의 빈 좌석(의자·스툴·빈백) — 가까운 것부터. 다른 쉬는 손님·v3 손님이 쓰는 자리는 뺌.</summary>
        private bool SeatNear(Cell f, out Cell seat)
        {
            seat = default; int best = int.MaxValue; bool found = false;
            for (int y = f.Y - 2; y <= f.Y + 2; y++)
                for (int x = f.X - 2; x <= f.X + 2; x++)
                {
                    var c = new Cell(x, y);
                    var d = S.Db.GetFurniture(S.Layout.FurnitureAt(c));
                    if (d == null || d.kind != FurnitureKind.Seat) continue;
                    if (_resters.Exists(r => !r.Leaving && r.Spot.Equals(c)) || _actors.Exists(a => !a.Leaving && a.Seat.Equals(c))) continue;
                    int dist = Mathf.Abs(x - f.X) + Mathf.Abs(y - f.Y);
                    if (dist < best) { best = dist; seat = c; found = true; }
                }
            return found;
        }

        /// <summary>
        /// 화면에 보이는 쉬는 손님 (GameGui 말풍선·누르기용): 머리 위 점, 몸 영역, 자리에 앉은 뒤·마지막 하트 뒤 지난 초. 걸어오는 중·나가는 중은 뺌.
        /// </summary>
        public IEnumerable<(StayVisitor st, Vector2 head, Rect body, float sinceSettled, float sinceHeart)> StayersOnScreen()
        {
            if (!Active || _cam == null || S.EditSpace != CafeSpace.Cafe) yield break;
            foreach (var r in _resters)
            {
                if (r.Leaving || r.SettledAt < 0f) continue;
                var head = WorldToGui(r.Pos + new Vector2(0f, 52f));
                var a = WorldToGui(r.Pos + new Vector2(-20f, 46f)); var b = WorldToGui(r.Pos + new Vector2(20f, 0f));
                yield return (r.Stay, head, Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)),
                              Time.unscaledTime - r.SettledAt, Time.unscaledTime - r.HeartAt);
            }
        }

        private bool FreeRestCell(Cell c) =>
            S.Layout.InBounds(c) && S.Layout.IsEmpty(c) && !_resters.Exists(r => !r.Leaving && r.Spot.Equals(c));

        private void DrawRester(Rester r)
        {
            if (r.Alpha <= 0f) return;
            bool moving = r.Path.Count > 0;
            Sprite g = null;
            bool flip = false;
            if (moving)
            {
                g = r.Sideways ? GuestSprite(r.Stay.Guest.id + "_side") : r.FacingAway ? GuestSprite(r.Stay.Guest.id + "_back") : null;
                flip = r.FacingRight;
            }
            else if (r.Seated)
            {
                // 의자에 앉음: 테이블이 붙은 의자는 테이블 쪽, 혼자 놓인 의자·빈백은 앞을 봄 (v3 손님 앉는 그림과 같은 규칙)
                var face = FaceOf(S.Layout, r.Spot);
                if (face == SeatFace.Back) g = GuestSprite(r.Stay.Guest.id + "_back");
                else if (face != SeatFace.Front) { g = GuestSprite(r.Stay.Guest.id + "_side"); flip = face == SeatFace.Right; }
            }
            else
            {
                // 쉬는 동안 가구 쪽을 봄: 옆에 있으면 옆모습(왼쪽을 보는 그림 → 가구가 오른쪽이면 뒤집기), 앞에 있으면 뒷모습
                var d = r.Furniture - r.Pos;
                if (Mathf.Abs(d.x) > 1f) { g = GuestSprite(r.Stay.Guest.id + "_side"); flip = d.x > 0f; }   // 옆·대각이면 옆모습
                else if (d.y > 0f) g = GuestSprite(r.Stay.Guest.id + "_back");
            }
            g = g ?? GuestSprite(r.Stay.Guest.id);
            if (g == null) return;
            float phase = (r.Traveled % HopLength) / HopLength;
            float lift = moving ? Mathf.Sin(phase * Mathf.PI) * HopHeight : Bob(r.Stay.Id, 0.8f);
            bool sitting = r.Seated && !moving && !r.Leaving;
            int depth = sitting ? r.Spot.Y : Mathf.FloorToInt(-r.Pos.y / CD);
            if (sitting) lift = 0f;
            var tint = Color.white; tint.a = r.Alpha;
            if (!sitting) DrawGroundShadow(r.Pos, lift, depth * 10 + 4, r.Alpha);   // 앉으면 의자 그림자
            Put(g, r.Pos + new Vector2(0f, lift), depth * 10 + 5, tint, null, flip);
        }
    }
}

using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>카페에 들어와 좋아하는 가구 곁에서 쉬는 손님 한 명 (v4 머무는 손님).</summary>
    public class StayVisitor
    {
        public int Id;
        public GuestDef Guest;
        /// <summary>곁에서 쉴 가구가 놓인 칸 (카페 Layout). 화면이 그 옆 빈 바닥을 찾아 걸어감.</summary>
        public Cell Furniture;
        public string FurnitureId;
        /// <summary>좋아하는 소품(favorite 태그)이라서 왔는지 (아니면 테마가 같아서).</summary>
        public bool Favorite;
        public float Remaining;
        public float HeartTimer;
        /// <summary>쉬는 동안 받은 하트 수 (화면이 늘어난 걸 보고 하트를 띄움).</summary>
        public int HeartsGiven;
        /// <summary>쉬는 동안 플레이어가 눌러 하트를 줬는지 (머무는 동안 한 번만).</summary>
        public bool Petted;
    }

    /// <summary>
    /// v4 머무는 손님 (2026-11-07, game-design-v4 6장): 꾸미기의 보상을 숫자(분위기 점수)보다 '손님이 내 가구를 쓰는 모습'으로.
    /// 한 번이라도 건네받은 손님 중 카페에 좋아하는 소품·테마 가구가 놓인 손님이 가끔 들어와 그 곁에서 쉬고, 쉬는 동안 하트가 조금씩.
    /// 마을이 켜져 있을 때만(TickTown 안에서). 저장하지 않음.
    /// </summary>
    public partial class GameSession
    {
        private readonly List<StayVisitor> _stayers = new List<StayVisitor>();
        private float _stayTimer;

        public IReadOnlyList<StayVisitor> Stayers => _stayers;

        private bool IsStaying(string guestId) => _stayers.Exists(x => x.Guest.id == guestId);

        private void TickStay(float dt)
        {
            var cfg = Config.town.stay;
            if (cfg == null) return;
            for (int i = _stayers.Count - 1; i >= 0; i--)
            {
                var st = _stayers[i];
                // 가구를 치웠으면 그만 쉬고 감 (벌점 없음)
                if (Layout.FurnitureAt(st.Furniture) != st.FurnitureId && Layout.TabletopAt(st.Furniture) != st.FurnitureId && Layout.WallAt(st.Furniture) != st.FurnitureId)
                { _stayers.RemoveAt(i); continue; }
                st.Remaining -= dt;
                st.HeartTimer += dt;
                if (cfg.heartSeconds > 0f && st.HeartTimer >= cfg.heartSeconds)
                {
                    st.HeartTimer -= cfg.heartSeconds;
                    AddHearts(st.Guest.id, 1);
                    st.HeartsGiven++;
                }
                if (st.Remaining <= 0f) _stayers.RemoveAt(i);
            }

            if (_stayers.Count >= cfg.maxStayers) { _stayTimer = 0f; return; }
            _stayTimer += dt;
            if (_stayTimer < cfg.checkSeconds) return;
            _stayTimer = 0f;
            TrySpawnStayer();
        }

        /// <summary>손님 한 명이 좋아하는 가구 곁으로 쉬러 옴. 반환 = 왔는지.</summary>
        private bool TrySpawnStayer()
        {
            var cfg = Config.town.stay;
            var options = new List<(GuestDef g, Cell cell, string id, bool fav, double w)>();
            var items = new List<KeyValuePair<Cell, string>>(Layout.AllItems());
            foreach (var g in Db.Guests)
            {
                if (!IsGuestUnlocked(g) || AffectionOf(g.id).visits <= 0) continue;          // 마을에서 한 번이라도 건네받은 손님만
                if (IsStaying(g.id) || _town.Exists(t => t.Guest.id == g.id)) continue;
                // 좋아하는 소품이 있으면 그것, 없으면 같은 테마 가구 (아무 데나 하나)
                KeyValuePair<Cell, string>? pick = null; bool fav = false;
                foreach (var kv in items)
                {
                    var d = Db.GetFurniture(kv.Value);
                    if (d == null || d.kind == FurnitureKind.Table || _stayers.Exists(x => x.Furniture.Equals(kv.Key))) continue;
                    if (!string.IsNullOrEmpty(g.favorite) && d.tag == g.favorite) { pick = kv; fav = true; break; }
                    if (pick == null && !string.IsNullOrEmpty(g.theme) && d.theme == g.theme) pick = kv;
                }
                if (pick == null) continue;
                options.Add((g, pick.Value.Key, pick.Value.Value, fav, GuestWeight(g) * (fav ? Math.Max(1f, cfg.favoriteWeight) : 1f)));
            }
            if (options.Count == 0) return false;
            double total = 0; foreach (var o in options) total += o.w;
            double r = _rng.NextDouble() * total;
            var chosen = options[options.Count - 1];
            foreach (var o in options) { r -= o.w; if (r <= 0) { chosen = o; break; } }
            _stayers.Add(new StayVisitor
            {
                Id = _nextId++, Guest = chosen.g, Furniture = chosen.cell, FurnitureId = chosen.id, Favorite = chosen.fav,
                Remaining = Math.Max(1f, cfg.staySeconds),
            });
            return true;
        }

        /// <summary>
        /// 쉬는 손님을 누름 (2026-11-07, 사용자 "카페 안 손님은 그냥 구경하러 오는 건가" → 누르면 반응): 하트 +1, 머무는 동안 한 번만.
        /// 반환 = 이번에 하트를 줬는지 (이미 줬으면 false — 화면은 말풍선만).
        /// </summary>
        public bool PetStayer(StayVisitor st)
        {
            if (st == null || st.Petted || !_stayers.Contains(st)) return false;
            st.Petted = true;
            AddHearts(st.Guest.id, 1);
            st.HeartsGiven++;
            return true;
        }

        /// <summary>디버그·테스트: 바로 한 명 쉬러 오게.</summary>
        public bool DebugSpawnStayer() => TownEnabled && TrySpawnStayer();
    }
}

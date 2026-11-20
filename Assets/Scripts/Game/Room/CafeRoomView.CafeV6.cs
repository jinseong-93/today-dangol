using System;
using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>Resources/Data/cafe_v6.json (tools/design/gem_cafe_v6.py가 만듦).</summary>
    [Serializable]
    public class CafeV6Depth
    {
        public int rows;
        public string day, dusk;
        public float imgW, imgH, pivotX, pivotY, viewW, walkBottom;
        public List<Vector2> plots = new List<Vector2>();
    }

    [Serializable]
    public class CafeV6Data
    {
        public float ppu = 1f;
        public int cols = 7;
        public List<CafeV6Depth> depths = new List<CafeV6Depth>();
    }

    /// <summary>
    /// v6 '마을 속 카페' 배경 (2026-11-09, docs/design/gemini-request-cafe-concept.md).
    /// Gemini 배경 한 장(원본 해상도, 그림 px ÷ ppu = 월드 px)에 카운터·창·텃밭 상자가 그려져 있음 → 우리는 가구·손님·작물만 얹음.
    /// 낮 그림 위에 같은 구도의 해 질 녘 그림을 겹쳐, 영업 중 몰릴 무렵(duskFrom → duskFull초) 천천히 바뀜.
    /// 넓히기 단계(7×11 · 14 · 18)마다 바닥 줄을 이어 붙인 그림이 따로 있음.
    /// </summary>
    public partial class CafeRoomView
    {
        private CafeV6Data _v6;
        private SpriteRenderer _bgDusk;
        private float _dusk;
        private RoomPivot _v6Room;
        private int _v6RoomRows = -1;

        private bool V6Room => S.CafeV6 && S.EditSpace == CafeSpace.Cafe;

        private CafeV6Data V6
        {
            get
            {
                if (_v6 != null) return _v6;
                var asset = Resources.Load<TextAsset>("Data/cafe_v6");
                _v6 = asset != null ? JsonUtility.FromJson<CafeV6Data>(asset.text) : new CafeV6Data();
                return _v6;
            }
        }

        /// <summary>지금 바닥 깊이에 맞는 그림 (없으면 가장 가까운 것).</summary>
        private CafeV6Depth V6Depth
        {
            get
            {
                CafeV6Depth best = null;
                foreach (var d in V6.depths)
                    if (best == null || Mathf.Abs(d.rows - S.Layout.Height) < Mathf.Abs(best.rows - S.Layout.Height)) best = d;
                return best;
            }
        }

        /// <summary>정원 길·화면 폭: 입구 발매트에서 그림 아래 끝까지 곧은 돌길.</summary>
        private RoomPivot V6RoomPivot()
        {
            var d = V6Depth;
            if (d == null) return null;
            if (_v6Room != null && _v6RoomRows == d.rows) return _v6Room;
            _v6RoomRows = d.rows;
            float mx = MatPos.x;
            _v6Room = new RoomPivot
            {
                key = d.day, width = 7, depth = d.rows, viewW = d.viewW, hasLife = false,
                walk = new List<Vector2> { new Vector2(mx, d.walkBottom), new Vector2(mx, (d.walkBottom + MatPos.y) / 2f), new Vector2(mx, MatPos.y - 30f) },
            };
            return _v6Room;
        }

        private Sprite V6Sprite(string key, CafeV6Depth d)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_sprites.TryGetValue("v6:" + key, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Room/" + key);
            if (tex == null) { Debug.LogWarning($"[오늘의 단골] v6 카페 그림 {key}이(가) 없어요. tools/design/gem_cafe_v6.py를 돌려 주세요."); return null; }
            // 화면 배율(폭 맞춤 ≈ 2.5)이 그림 밀도(2.625)와 달라 점 필터면 3%쯤 줄·칸이 빠져 들쭉날쭉 (2026-11-09 코드 검토) → 부드럽게
            tex.filterMode = FilterMode.Bilinear;
            // 그림이 줄어 들어왔으면(가져오기 상한) 기준점·배율도 같은 비율로
            float k = tex.width / Mathf.Max(1f, d.imgW);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(d.pivotX / d.imgW, d.pivotY / d.imgH), V6.ppu * k, 0, SpriteMeshType.FullRect);
            s.name = key;
            _sprites["v6:" + key] = s;
            return s;
        }

        /// <summary>LoadRoomBackground에서: v6면 배경·해 질 녘 두 장을 걸고 true.</summary>
        private bool LoadV6Background(string key)
        {
            if (!V6Room) { if (_bgDusk != null) _bgDusk.enabled = false; return false; }
            var d = V6Depth;
            if (d == null) return false;
            var day = V6Sprite(d.day, d);
            if (day == null) { _bgKey = null; return false; }   // 다음 프레임에 다시 (예전 방으로 떨어지지 않게)
            _bg.sprite = day;
            if (_bgDusk == null) { _bgDusk = NewRenderer("RoomDusk"); _bgDusk.sortingOrder = -9999; }
            _bgDusk.sprite = V6Sprite(d.dusk, d);
            _bgDusk.enabled = _bgDusk.sprite != null;
            _bgDusk.color = new Color(1f, 1f, 1f, _dusk);
            _panToTop = true;
            return true;
        }

        /// <summary>해 질 녘 정도: 영업 중 duskFrom → duskFull초에 0 → 1, 결과 창까지 유지, 다음 준비 때 천천히 낮으로.</summary>
        private void UpdateDusk(float dt)
        {
            if (_bgDusk == null || !V6Room) return;
            var sh = S.ShiftMode ? S.Shift : null;
            var cfg = S.Config.cafeV6;
            float target = 0f;
            if (sh != null && sh.IsOpen) target = Mathf.InverseLerp(cfg.duskFrom, Mathf.Max(cfg.duskFrom + 1f, cfg.duskFull), sh.Elapsed);
            else if (sh != null && sh.Phase == ShiftPhase.Result) target = Mathf.Max(_dusk, 0f);
            _dusk = Mathf.MoveTowards(_dusk, target, dt * (target > _dusk ? 0.25f : 0.5f));
            _bgDusk.color = new Color(1f, 1f, 1f, _dusk);
        }

        // ---------------------------------------------------------------- 텃밭 (배경의 흙 상자 위에 작물)

        /// <summary>
        /// 정원 밭: 배경 텃밭 상자의 흙 위에 작물 그림(자라는 단계별), 다 익으면 살짝 통통.
        /// 2026-11-20: 예전엔 정원 빈터용 그림(회색 틀 + 흙 + 식물)을 1.6배로 얹어 상자 위에 상자가 떠 있었고 점 크기도 달랐음 →
        /// 식물만 그린 Sprites/Garden/v6crop_*(tools/design/v6_crops_px.py)을 1배로, 기준점 = 그림 가운데 = 흙 가운데(plots).
        /// </summary>
        private void DrawV6Garden()
        {
            if (!V6Room || !S.ShiftMode) return;
            var d = V6Depth;
            if (d == null) return;
            for (int i = 0; i < S.ShiftPlots.Count && i < d.plots.Count; i++)
            {
                var plot = S.ShiftPlots[i];
                if (plot.Crop == null) continue;
                var c = S.ShiftCropDef(plot.Crop);
                if (c == null) continue;
                bool ripe = S.IsPlotRipe(i);
                int stage = Mathf.Clamp(plot.Grown * 3 / Mathf.Max(1, c.shifts), 0, 2);
                var sp = GardenSprite("v6crop_" + (ripe ? c.id : c.id + "_s" + stage));
                if (sp == null) continue;
                var pos = d.plots[i];
                float bob = ripe ? Mathf.Abs(Mathf.Sin(Time.time * 3f + i)) * 1f : 0f;
                int depth = Mathf.FloorToInt(-pos.y / CD);
                Put(sp, pos + new Vector2(0f, bob), depth * 10 + 3, Color.white);
            }
        }

        /// <summary>텃밭 작물 그림: 기준점 = 그림 가운데.</summary>
        private Sprite GardenSprite(string id)
        {
            if (_sprites.TryGetValue("g:" + id, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Sprites/Garden/" + id);
            s = tex == null ? null : MakeSprite("g:" + id, tex, tex.width / 2f, tex.height / 2f);
            _sprites["g:" + id] = s;
            return s;
        }

        /// <summary>밭 i를 누르는 칸 (IMGUI). 없으면 빈 Rect.</summary>
        public Rect GuiPlotRect(int i)
        {
            var d = V6Room ? V6Depth : null;
            if (d == null || i < 0 || i >= d.plots.Count || _cam == null) return new Rect();
            var p = d.plots[i];
            var a = WorldToGui(p + new Vector2(-46f, 26f));
            var b = WorldToGui(p + new Vector2(46f, -22f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public bool HasV6Garden => V6Room && V6Depth != null && V6Depth.plots.Count > 0;

        /// <summary>밭 쪽으로 화면을 내려 줌 (정원 창을 열 때 — 넓힌 카페는 정원이 화면 아래로 밀려 있음).</summary>
        public void ScrollToV6Garden()
        {
            var d = V6Room ? V6Depth : null;
            if (d == null || d.plots.Count == 0) return;
            Vector2 c = Vector2.zero;
            foreach (var p in d.plots) c += p;
            ScrollToWorld(c / d.plots.Count);
        }

        /// <summary>
        /// 영업 기구를 누르는 칸 (IMGUI): v6 배경의 기구는 카운터 위로 벽까지 솟아 있어 바닥 칸만으로는 잘 안 눌림
        /// → 기구 칸에서 위로 56px, 아래로 카운터 앞판(1줄)까지.
        /// </summary>
        public Rect GuiStationRect(Cell c)
        {
            if (_cam == null) return new Rect();
            // 그림에서 잰 자리(ax ± hw)가 있으면 그 폭 — 오븐이 3·4칸에 걸쳐 있어 칸 폭으로는 반만 눌렸음 (2026-11-11)
            var sp = StationSpot(c);
            float x0 = c.X * CW, x1 = (c.X + 1) * CW;
            if (sp != null && sp.ax > 0f && sp.hw > 0f) { x0 = sp.ax - sp.hw; x1 = sp.ax + sp.hw; }
            var a = WorldToGui(new Vector2(x0, -c.Y * CD + 56f));
            var b = WorldToGui(new Vector2(x1, -(c.Y + 2) * CD));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public bool IsV6Room => V6Room;
    }
}

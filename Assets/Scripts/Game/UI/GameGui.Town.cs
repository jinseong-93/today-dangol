using System;
using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    [Serializable] public class TownPoint { public float x, y; }
    [Serializable] public class TownSpot { public float x, y; public int via; public string label; }
    [Serializable] public class TownRect { public float x, y, w, h; }

    /// <summary>v4 마을 화면 배치 (Resources/Data/town_layout.json, tools/design/town_layout.py가 만듦). 좌표 = 배경 그림 월드 px, 왼쪽 위 (0,0).</summary>
    [Serializable]
    public class TownLayoutData
    {
        public string background = "Sprites/Town/town_bg";
        public float worldW = 540, worldH = 960, guestHeight = 34, walkSpeed = 70, ownerSpeed = 140;
        public List<TownPoint> main = new List<TownPoint>();
        public List<TownSpot> spots = new List<TownSpot>();
        /// <summary>거두기 칸 위치 (config.town.beds 순서).</summary>
        public List<TownPoint> beds = new List<TownPoint>();
        public TownRect cafeDoor = new TownRect();
        public TownPoint ownerHome = new TownPoint();
        /// <summary>공방 팻말 위치 (누르면 공방 창).</summary>
        public TownPoint workshop = new TownPoint();
        /// <summary>장터 팻말 위치 (2026-11-08, 2단계 빵 노점 앞) — 장터가 열리면 누르면 장터 창.</summary>
        public TownPoint market = new TownPoint();
        /// <summary>마을 넓히기 (2026-11-07): 단계 i가 여는 땅의 가운데 — 열리기 전엔 잠긴 팻말, 열릴 때 화면이 이곳으로 감.</summary>
        public List<TownPoint> stageSigns = new List<TownPoint>();
    }

    /// <summary>
    /// v4 마을 화면 (2026-11-06, docs/game-design-v4.md): 배경 그림 한 장 + 그 위를 걷는 손님 + 바람 말풍선 + 건네기 + 카페 문.
    /// 규칙은 GameSession.Town(손님 바람·주방·Deliver), 여기는 그리기·걷기 연출·누르기만.
    /// 지금 배경은 Gemini 첫 마을 그림 임시본(동물이 그려져 있음) — 동물 뺀 그림이 오면 town_bg만 바꿈.
    /// </summary>
    public partial class GameGui
    {
        private class TownWalker
        {
            public Vector2 Pos;
            public readonly List<Vector2> Path = new List<Vector2>();
            public bool Leaving, FacingRight, Moving;
            public float Alpha = 1f;
            public string GuestId;
        }

        private TownLayoutData _town;
        private Texture2D _townBg;
        private readonly Dictionary<string, Texture2D> _townBgs = new Dictionary<string, Texture2D>();
        // 마을 넓히기 연출 (2026-11-07): 단계가 오르면 그 땅으로 화면을 옮긴 뒤 옛 그림이 서서히 사라지며 새 땅이 드러남
        private int _townShownStage = -1;
        private Texture2D _revealFrom;
        private float _revealAt = -10f, _townScrollGoal = -1f;
        private const float RevealMove = 0.7f, RevealFade = 2.2f;
        private bool _inTown = true;
        private float _townScroll;                       // 화면 px, 아래로 끈 만큼
        private readonly Dictionary<int, TownWalker> _townWalkers = new Dictionary<int, TownWalker>();
        private readonly List<TownWalker> _townLeaving = new List<TownWalker>();
        private Vector2 _ownerPos;
        private readonly List<Vector2> _ownerPath = new List<Vector2>();
        private int _ownerTarget = -1;                   // 건네러 가는 손님(마을 손님 Id), -1 = 없음
        private Rect _ownerRect;                          // 사장님을 그린 자리 (누르면 모자 바꾸기, 2026-11-08)
        private bool _ownerFacingRight;
        private bool _townPressed, _townDragging;
        private Vector2 _townPressPos, _townLastPos;
        private readonly List<(Vector2 world, string text, float t0)> _townFloaters = new List<(Vector2, string, float)>();

        /// <summary>마을이 켜져 있고 마을을 보는 중 (카페 안·꾸미기·집이 아닐 때).</summary>
        private bool TownMode => S.TownEnabled && _inTown && !_decorate && !IsHome;

        private bool EnsureTown()
        {
            if (_town != null) return _townBg != null;
            var ta = Resources.Load<TextAsset>("Data/town_layout");
            _town = ta != null ? JsonUtility.FromJson<TownLayoutData>(ta.text) : new TownLayoutData();
            _townBg = Resources.Load<Texture2D>(_town.background);
            if (_townBg != null) _townBg.filterMode = FilterMode.Point;
            _ownerPos = new Vector2(_town.ownerHome.x, _town.ownerHome.y);
            return _townBg != null;
        }

        /// <summary>단계별 배경 (config.town.stages[i].background, 없으면 완성본).</summary>
        private Texture2D TownBg(int stage)
        {
            var path = S.TownStageDef(stage)?.background;
            if (string.IsNullOrEmpty(path)) return _townBg;
            if (!_townBgs.TryGetValue(path, out var tex))
            {
                tex = Resources.Load<Texture2D>(path);
                if (tex != null) tex.filterMode = FilterMode.Point;
                _townBgs[path] = tex;
            }
            return tex != null ? tex : _townBg;
        }

        private Vector2? StageSign(int stage) =>
            _town.stageSigns != null && stage >= 0 && stage < _town.stageSigns.Count ? new Vector2(_town.stageSigns[stage].x, _town.stageSigns[stage].y) : (Vector2?)null;

        private Vector2 SpotPos(int spot)
        {
            if (spot < 0 || spot >= _town.spots.Count) return new Vector2(_town.ownerHome.x, _town.ownerHome.y);
            var s = _town.spots[spot];
            return new Vector2(s.x, s.y);
        }

        /// <summary>들어오는 길: 길 첫 점 → (via번째 점까지) → 자리.</summary>
        private List<Vector2> PathTo(int spot)
        {
            var list = new List<Vector2>();
            int via = spot >= 0 && spot < _town.spots.Count ? Mathf.Clamp(_town.spots[spot].via, 0, _town.main.Count - 1) : 0;
            for (int i = 0; i <= via && i < _town.main.Count; i++) list.Add(new Vector2(_town.main[i].x, _town.main[i].y));
            list.Add(SpotPos(spot));
            return list;
        }

        private static bool StepAlong(ref Vector2 pos, List<Vector2> path, float dist, ref bool facingRight)
        {
            bool moved = false;
            while (dist > 0f && path.Count > 0)
            {
                var d = path[0] - pos; float m = d.magnitude;
                if (Mathf.Abs(d.x) > 0.3f) facingRight = d.x > 0f;
                if (m <= dist) { pos = path[0]; path.RemoveAt(0); dist -= m; }
                else { pos += d / m * dist; dist = 0f; }
                moved = true;
            }
            return moved;
        }

        /// <summary>규칙의 마을 손님 목록과 화면의 걷는 손님을 맞춤: 새로 온 손님은 길 첫 점에서 걸어오고, 떠난 손님은 길을 거꾸로 걸어 사라짐.</summary>
        private void UpdateTownWalkers(float dt)
        {
            var alive = new HashSet<int>();
            foreach (var v in S.TownVisitors)
            {
                alive.Add(v.Id);
                if (!_townWalkers.TryGetValue(v.Id, out var w))
                {
                    w = new TownWalker { GuestId = v.Guest.id };
                    var path = PathTo(v.Spot);
                    w.Pos = path[0]; path.RemoveAt(0); w.Path.AddRange(path);
                    w.Alpha = 0f;
                    _townWalkers[v.Id] = w;
                }
            }
            var gone = new List<int>();
            foreach (var kv in _townWalkers) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                var w = _townWalkers[id]; _townWalkers.Remove(id);
                w.Leaving = true; w.Path.Clear();
                var back = new List<Vector2>();
                // 지금 자리에서 가장 가까운 길 점부터 거꾸로
                int near = 0; float best = float.MaxValue;
                for (int i = 0; i < _town.main.Count; i++)
                {
                    float d = (new Vector2(_town.main[i].x, _town.main[i].y) - w.Pos).sqrMagnitude;
                    if (d < best) { best = d; near = i; }
                }
                for (int i = near; i >= 0; i--) back.Add(new Vector2(_town.main[i].x, _town.main[i].y));
                w.Path.AddRange(back);
                _townLeaving.Add(w);
            }
            float step = _town.walkSpeed * dt;
            foreach (var w in _townWalkers.Values)
            {
                w.Moving = StepAlong(ref w.Pos, w.Path, step, ref w.FacingRight);
                w.Alpha = Mathf.MoveTowards(w.Alpha, 1f, dt * 3f);
            }
            for (int i = _townLeaving.Count - 1; i >= 0; i--)
            {
                var w = _townLeaving[i];
                w.Moving = StepAlong(ref w.Pos, w.Path, step * 1.3f, ref w.FacingRight);
                if (w.Path.Count == 0) { w.Alpha -= dt * 2.5f; if (w.Alpha <= 0f) _townLeaving.RemoveAt(i); }
            }

            // 사장님: 건네러 감 → 도착하면 건넴 → 카페 문 앞으로 돌아옴
            bool walking = StepAlong(ref _ownerPos, _ownerPath, _town.ownerSpeed * dt, ref _ownerFacingRight);
            if (!walking && _ownerTarget >= 0)
            {
                TownVisitor target = null;
                foreach (var v in S.TownVisitors) if (v.Id == _ownerTarget) target = v;
                if (target != null)
                {
                    var spot = SpotPos(target.Spot);
                    string name = T(target.Guest.nameKey);
                    if (S.Deliver(target))
                    {
                        var pay = S.TownPayments[S.TownPayments.Count - 1];
                        _townFloaters.Add((spot, $"+{pay.Coins}  ♥{pay.Hearts}", Time.unscaledTime));
                        _c.ShowToastText(string.Format(T("toast.town_thanks"), name));
                    }
                }
                _ownerTarget = -1;
                _ownerPath.Clear(); _ownerPath.Add(new Vector2(_town.ownerHome.x, _town.ownerHome.y));
            }
        }

        // ---------------------------------------------------------------- 그리기

        private void DrawTown(float W, float H, bool modal)
        {
            if (!EnsureTown()) { GUI.Label(new Rect(20, H / 2, W - 40, 60), "town_bg 그림이 없어요", _bold); return; }
            if (Event.current.type == EventType.Repaint) UpdateTownWalkers(Time.deltaTime);

            float top = RoomTop(H), kitchenH = H * 0.07f, bottom = H - Mathf.Max(BottomPadH * H, SafeBottom) - kitchenH;
            var region = new Rect(0, top, W, bottom - top);
            float s = W / _town.worldW;                                    // 폭에 맞춤 (540 → 1080이면 2배)
            float maxScroll = Mathf.Max(0f, _town.worldH * s - region.height);
            _townScroll = Mathf.Clamp(_townScroll, 0f, maxScroll);
            Vector2 ToScreen(Vector2 wpt) => new Vector2(region.x + wpt.x * s, region.y + wpt.y * s - _townScroll);

            // 마을 넓히기: 단계가 오르면 (카페 안에 있었어도 돌아왔을 때) 그 땅으로 옮겨 가 옛 그림을 서서히 걷어냄
            int stage = S.TownStage;
            if (_townShownStage < 0) _townShownStage = stage;
            else if (stage > _townShownStage)
            {
                _revealFrom = TownBg(_townShownStage); _revealAt = Time.unscaledTime; _townShownStage = stage;
                var sign = StageSign(stage);
                if (sign.HasValue)
                {
                    _townScrollGoal = Mathf.Clamp(sign.Value.y * s - region.height * 0.5f, 0f, maxScroll);
                    var d = S.TownStageDef(stage);
                    _townFloaters.Add((sign.Value, d != null ? T(d.nameKey) + "!" : "", Time.unscaledTime + RevealMove + RevealFade * 0.5f));   // 긴 문장은 알림에, 여기선 땅 이름만
                }
            }
            if (_townScrollGoal >= 0f)
            {
                _townScroll = Mathf.Lerp(_townScroll, _townScrollGoal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
                if (Mathf.Abs(_townScroll - _townScrollGoal) < 1f) { _townScroll = _townScrollGoal; _townScrollGoal = -1f; }
            }

            GUI.BeginGroup(region);
            var bgRect = new Rect(0, -_townScroll, _town.worldW * s, _town.worldH * s);
            GUI.DrawTexture(bgRect, TownBg(stage));
            float fade = (Time.unscaledTime - _revealAt - RevealMove) / RevealFade;
            if (_revealFrom != null && fade < 1f)
            {
                var oldC = GUI.color; GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fade)));
                GUI.DrawTexture(bgRect, _revealFrom);
                GUI.color = oldC;
            }
            else _revealFrom = null;
            GUI.EndGroup();

            // 손님 (아래쪽에 있을수록 앞) + 사장님
            var draw = new List<(float y, Action a)>();
            foreach (var w in _townWalkers.Values) { var ww = w; draw.Add((w.Pos.y, () => DrawTownGuest(ww, ToScreen, s, region))); }
            foreach (var w in _townLeaving) { var ww = w; draw.Add((w.Pos.y, () => DrawTownGuest(ww, ToScreen, s, region))); }
            draw.Add((_ownerPos.y, () => DrawTownOwner(ToScreen, s, region)));
            draw.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var d in draw) d.a();

            int k = Mathf.Max(2, Mathf.RoundToInt(s * 1.5f));
            var bedHits = DrawTownBeds(ToScreen, s, k, region);
            var workshopHit = S.TownGuests ? DrawTownWorkshop(ToScreen, s, k, region) : Rect.zero;   // 운영 모드(v5): 가구는 가게에서 삼
            var marketHit = DrawTownMarket(ToScreen, s, k, region);
            var lockHit = DrawTownLockSign(ToScreen, s, k, region, stage);

            // 바람 말풍선 (도착한 손님만) — 건넬 수 있으면 금테
            var hits = new List<(Rect r, TownVisitor v)>();
            foreach (var v in S.TownVisitors)
            {
                if (!_townWalkers.TryGetValue(v.Id, out var w) || w.Path.Count > 0) continue;
                var head = ToScreen(w.Pos) - new Vector2(0f, _town.guestHeight * s + 4f);
                if (!region.Contains(head)) continue;
                string icon = v.WishMenu != null ? "menu_" + v.WishMenu.id : IngredientIcon(v.WishIngredient);
                bool ready = S.CanDeliver(v);
                var old = GUI.color;
                if (!ready) GUI.color = new Color(1f, 1f, 1f, 0.75f);
                var br = DrawIconBubble(head, icon, k, "?");
                GUI.color = old;
                if (ready) DrawReadyMark(br, k);
                if (_ownerTarget == v.Id) DrawHeartMark(br, k);
                hits.Add((br, v));
            }

            // 건넨 뒤 떠오르는 코인·하트
            for (int i = _townFloaters.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - _townFloaters[i].t0;
                if (age > 1.6f) { _townFloaters.RemoveAt(i); continue; }
                if (age < 0f) continue;                                    // 마을 넓히기 글자는 그림이 반쯤 걷힌 뒤에

                var p = ToScreen(_townFloaters[i].world) - new Vector2(0f, _town.guestHeight * s + 40f + age * 40f);
                var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, 1f - age / 1.6f);
                var size = _bold.CalcSize(new GUIContent(_townFloaters[i].text));
                var r = new Rect(p.x - size.x / 2f - 8, p.y, size.x + 16, size.y + 6);
                PaperPanel(r, Gold, 1); GUI.Label(new Rect(r.x + 8, r.y, size.x + 4, r.height), _townFloaters[i].text, _bold);
                GUI.color = old;
            }

            var stripR = new Rect(W * 0.03f, bottom + H * 0.005f, W * 0.94f, kitchenH - H * 0.01f);
            if (S.TownGuests) DrawKitchenStrip(stripR); else DrawStockStrip(stripR);   // 운영 모드: 주방 대신 재료 창고
            DrawRoomButtons(region, modal);                                 // 가게·손님·꾸미기·집·설정 (꾸미기·집을 누르면 카페 안으로)
            if (_decorate || IsHome) GoTown(false);

            // 누르기: 끌면 위아래로 보기, 떼면 말풍선 → 카페 문 순서
            if (TownPointer(region, modal, out var tap))
            {
                foreach (var h in hits)
                {
                    if (!h.r.Contains(tap)) continue;
                    TapWish(h.v);
                    return;
                }
                if (workshopHit.Contains(tap)) { TapTownWorkshop(); return; }
                if (marketHit.Contains(tap)) { _panel = Panel.Market; _scroll = Vector2.zero; return; }
                if (lockHit.Contains(tap)) { TapTownLock(stage + 1); return; }
                foreach (var b in bedHits)
                {
                    if (!b.r.Contains(tap)) continue;
                    TapBed(b.i, b.world);
                    return;
                }
                // 단골 축하로 받은 모자가 있으면 사장님을 눌러 바꿈 (카페 문 앞에 서 있어 문보다 먼저 봄)
                if (S.OwnedHats.Count > 0 && _ownerRect.Contains(tap))
                {
                    string h = S.CycleOwnerHat();
                    _c.ShowToastText(string.Format(T("toast.owner_hat"), T(h == "" ? "hat.none" : "hat." + h)));
                    _c.Save();
                    return;
                }
                var door = _town.cafeDoor;
                var dr = new Rect(ToScreen(new Vector2(door.x, door.y)), new Vector2(door.w * s, door.h * s));
                if (dr.Contains(tap)) { GoTown(false); ClearSelection(); }
            }
        }

        /// <summary>
        /// 거두기 칸 표시 (2026-11-07): 빈 흙 = 작물 아이콘(흐림) + '심기 10', 자라는 중 = 아이콘 + 진행 막대, 다 자람 = 아이콘 + 금테·통통 튐.
        /// 반환 = 누를 수 있는 자리.
        /// </summary>
        private List<(Rect r, int i, Vector2 world)> DrawTownBeds(Func<Vector2, Vector2> toScreen, float s, int k, Rect region)
        {
            var hits = new List<(Rect r, int i, Vector2 world)>();
            int n = Mathf.Min(S.TownBedCount, _town.beds.Count);
            for (int i = 0; i < n; i++)
            {
                var crop = S.TownBedCrop(i);
                if (crop == null || !S.TownBedOpen(i)) continue;              // 안 열린 땅(과수원 등)의 칸은 그리지 않음
                if (_revealFrom != null && S.Config.town.beds[i].stage == _townShownStage) continue;   // 넓히는 연출 중엔 새 칸을 그림이 바뀐 뒤에 (Unity 확인: 풀밭 위에 먼저 뜸)
                var world = new Vector2(_town.beds[i].x, _town.beds[i].y);
                float prog = S.TownBedProgress01(i);
                bool ripe = prog >= 1f, empty = prog < 0f;
                var tip = toScreen(world) - new Vector2(0f, ripe ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 4f * s : 0f);
                if (!region.Contains(tip)) continue;
                // 손님 바람 말풍선과 헷갈리지 않게 꼬리 없는 네모 팻말 (2026-11-07 Unity 확인: 같은 말풍선이라 구분이 안 됐음)
                float box = 22f * k;                                       // 화면 약 66px — 폰에서 누르기 쉬운 크기 (18k=54px는 작았음)
                var br = new Rect(Mathf.Round(tip.x - box / 2f), Mathf.Round(tip.y - box), box, box);
                PaperPanel(br, ripe ? Gold : empty ? new Color(0.86f, 0.80f, 0.70f) : new Color(0.80f, 0.90f, 0.70f), 1);
                var old = GUI.color;
                if (empty) GUI.color = new Color(1f, 1f, 1f, 0.55f);
                DrawIconIn(IngredientIcon(crop.crop), new Rect(br.x + 3 * k, br.y + 3 * k, box - 6 * k, box - 6 * k));
                GUI.color = old;
                if (ripe) DrawReadyMark(br, k);
                var under = br;
                if (empty)
                {
                    var content = new GUIContent(string.Format(T("ui.town_plant"), S.TownBed(i).seedCoins));
                    var size = _smallCenter.CalcSize(content);
                    under = new Rect(Mathf.Round(br.center.x - size.x / 2f - 8), br.yMax + 2, size.x + 16, size.y + 4);
                    PaperPanel(under, S.CanPlantTownBed(i) ? Gold : new Color(0.85f, 0.83f, 0.78f), 1);
                    GUI.Label(under, content, _smallCenter);
                }
                else if (!ripe)
                {
                    var bar = new Rect(br.x + 2, br.yMax + 3, br.width - 4, Mathf.Max(5f, 3f * s));
                    Fill(bar, new Color(0.84f, 0.77f, 0.66f));
                    Fill(new Rect(bar.x, bar.y, bar.width * prog, bar.height), new Color(0.55f, 0.75f, 0.42f));
                }
                hits.Add((empty ? Rect.MinMaxRect(Mathf.Min(br.x, under.x), br.y, Mathf.Max(br.xMax, under.xMax), under.yMax) : br, i, world));
            }
            return hits;
        }

        /// <summary>
        /// 다음에 열릴 땅 가운데의 잠긴 팻말 (2026-11-07 마을 넓히기): '과수원 · 소문 300'. 누르면 언제 열리는지 알림.
        /// 연출 중(옛 그림이 걷히는 동안)엔 숨김.
        /// </summary>
        private Rect DrawTownLockSign(Func<Vector2, Vector2> toScreen, float s, int k, Rect region, int stage)
        {
            var d = S.TownStageDef(stage + 1);
            var sign = StageSign(stage + 1);
            if (d == null || !sign.HasValue || _revealFrom != null) return Rect.zero;
            var tip = toScreen(sign.Value);
            if (!region.Contains(tip)) return Rect.zero;
            var content = new GUIContent($"{T(d.nameKey)}\n{string.Format(T("ui.town_locked"), d.heartsNeeded)}");
            var size = _smallCenter.CalcSize(content);
            float icon = 16f * Mathf.Max(2, k - 1);                        // 자물쇠 16px 그림의 정수배 (Unity 확인: 글자만이면 이름표 같았고, 10k 칸은 1배로 작게 그려짐)
            var r = new Rect(Mathf.Round(tip.x - (size.x + icon) / 2f - 6 * k), Mathf.Round(tip.y - size.y - 6 * k), size.x + icon + 14 * k, size.y + 6 * k);
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.9f);
            PaperPanel(r, new Color(0.86f, 0.80f, 0.70f), 1);
            GUI.color = old;
            DrawIconIn("lock", new Rect(r.x + 4 * k, r.center.y - icon / 2f, icon, icon));
            GUI.Label(new Rect(r.x + icon + 6 * k, r.y, size.x + 4 * k, r.height), content, _smallCenter);
            return r;
        }

        private void TapTownLock(int stage)
        {
            var d = S.TownStageDef(stage);
            if (d != null) _c.ShowToastText(string.Format(T("toast.town_locked"), d.heartsNeeded, T(d.nameKey)));
        }

        /// <summary>칸을 누름: 다 자랐으면 수확, 빈 흙이면 심기(코인), 자라는 중이면 남은 시간.</summary>
        private void TapBed(int i, Vector2 world)
        {
            var crop = S.TownBedCrop(i);
            if (crop == null) return;
            var ing = S.Config.garden.ingredients.Find(x => x.id == crop.crop);
            string name = ing != null ? T(ing.nameKey) : crop.crop;
            if (S.TownBedRipe(i))
            {
                int got = S.HarvestTownBed(i);
                if (got > 0)
                {
                    _townFloaters.Add((world + new Vector2(0f, _town.guestHeight), $"{name} +{got}", Time.unscaledTime));
                    _c.ShowToastText(string.Format(T("toast.town_harvest"), name, got));
                }
            }
            else if (S.TownBedLeft(i) < 0f)
            {
                if (S.PlantTownBed(i)) _c.ShowToastText(string.Format(T("toast.town_planted"), name));
                else _c.ShowToastText(T("toast.town_need_coins"));
            }
            else _c.ShowToastText(GameController.FormatTime(S.TownBedLeft(i)));
        }

        /// <summary>말풍선을 누름: 건넬 수 있으면 사장님이 그 손님 옆으로 걸어감(도착하면 건넴), 없으면 무엇이 없는지 알림.</summary>
        private void TapWish(TownVisitor v)
        {
            if (_ownerTarget >= 0) return;                                 // 사장님이 이미 건네러 가는 중
            if (!S.CanDeliver(v)) { _c.ShowToastText(string.Format(T("toast.town_wait"), WishName(v))); return; }
            _ownerTarget = v.Id;
            var spot = SpotPos(v.Spot);
            _ownerPath.Clear(); _ownerPath.Add(spot + new Vector2(_ownerPos.x < spot.x ? -14f : 14f, 2f));
        }

        private string IngredientIcon(string id)
        {
            var ing = S.Config.garden.ingredients.Find(x => x.id == id);
            return ing != null && !string.IsNullOrEmpty(ing.icon) ? ing.icon : "think";
        }

        private string WishName(TownVisitor v)
        {
            if (v.WishMenu != null) return T(v.WishMenu.nameKey);
            var ing = S.Config.garden.ingredients.Find(x => x.id == v.WishIngredient);
            return ing != null ? T(ing.nameKey) : v.WishIngredient;
        }

        private void DrawTownGuest(TownWalker w, Func<Vector2, Vector2> toScreen, float s, Rect region)
        {
            Texture2D tex = null;
            bool side = w.Moving && w.Path.Count > 0 && Mathf.Abs(w.Path[0].x - w.Pos.x) > Mathf.Abs(w.Path[0].y - w.Pos.y) * 1.2f;
            bool away = w.Moving && w.Path.Count > 0 && w.Path[0].y < w.Pos.y && !side;
            string view = side ? "_side" : away ? "_back" : "";
            float lift = w.Moving ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 3f * s : 0f;
            // 마을 크기 손님 그림이 있으면 그것만 씀(2026-11-08, Gemini 시트) — 자기 키 그대로(1텍셀 = 마을 1px), 모습이 없으면 앞모습
            var town = _sprites.TownGuest(w.GuestId);
            if (town != null)
            {
                if (view != "") tex = _sprites.TownGuest(w.GuestId + view);
                if (tex == null) tex = town;
                DrawTownSprite(tex, toScreen(w.Pos), tex.height * s, side && w.FacingRight, w.Alpha, region, lift);
                return;
            }
            if (view != "") tex = _sprites.Guest(w.GuestId + view);
            if (tex == null) tex = _sprites.Guest(w.GuestId);
            if (tex == null) return;
            DrawTownSprite(tex, toScreen(w.Pos), _town.guestHeight * s, side && w.FacingRight, w.Alpha, region, lift);
        }

        private void DrawTownOwner(Func<Vector2, Vector2> toScreen, float s, Rect region)
        {
            bool moving = _ownerPath.Count > 0;
            float lift = moving ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 3f * s : 0f;
            // 마을 크기 사장님 그림(Sprites/TownGuests/owner[_side|_back], 2026-11-08)이 있으면 그것만 — 자기 키 그대로, 옆모습만 뒤집음
            var town = _sprites.TownGuest("owner");
            if (town != null)
            {
                bool side = moving && Mathf.Abs(_ownerPath[0].x - _ownerPos.x) > Mathf.Abs(_ownerPath[0].y - _ownerPos.y);
                bool away = moving && !side && _ownerPath[0].y < _ownerPos.y;
                string view = side ? "owner_side" : away ? "owner_back" : "owner";
                string hat = S.OwnerHat;                                   // 단골 축하 모자 (2026-11-08, tools/design/owner_hats.py)
                Texture2D t = !string.IsNullOrEmpty(hat) ? _sprites.TownGuest("Hats/" + hat + "/" + view) : null;
                if (t == null) t = view != "owner" ? _sprites.TownGuest(view) : null;
                if (t == null) t = town;
                DrawTownSprite(t, toScreen(_ownerPos), t.height * s, side && _ownerFacingRight, 1f, region, lift);
                _ownerRect = new Rect(toScreen(_ownerPos).x - t.width * s / 2f, toScreen(_ownerPos).y - t.height * s, t.width * s, t.height * s);
                return;
            }
            var tex = moving ? _sprites.Owner(Mathf.Abs(_ownerPath[0].x - _ownerPos.x) > Mathf.Abs(_ownerPath[0].y - _ownerPos.y) ? "owner_side" : _ownerPath[0].y < _ownerPos.y ? "owner_back" : "owner_front") : _sprites.Owner("owner_base");
            if (tex == null) tex = _sprites.Owner("owner_base");
            if (tex == null) return;
            DrawTownSprite(tex, toScreen(_ownerPos), _town.guestHeight * 1.15f * s, moving && _ownerFacingRight, 1f, region,
                moving ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 3f * s : 0f);
        }

        private const int ShadowW = 20, ShadowH = 6;   // 1회 16×5·알파 0.3은 실제 화면에서 거의 안 보임 → 키우고 진하게
        private static Texture2D _townShadow;

        /// <summary>20×6 도트 타원 그림자 (한 번 만들어 둠). 색은 마을 풀·길 위에서 어둡게 보이는 차가운 청록, 알파 0.45.</summary>
        private static Texture2D TownShadowTex()
        {
            if (_townShadow != null) return _townShadow;
            var t = new Texture2D(ShadowW, ShadowH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var c = new Color32(38, 62, 58, 115);
            var none = new Color32(0, 0, 0, 0);
            for (int y = 0; y < ShadowH; y++)
                for (int x = 0; x < ShadowW; x++)
                {
                    float dx = (x + 0.5f - ShadowW / 2f) / (ShadowW / 2f), dy = (y + 0.5f - ShadowH / 2f) / (ShadowH / 2f);
                    t.SetPixel(x, y, dx * dx + dy * dy <= 1f ? c : none);
                }
            t.Apply();
            return _townShadow = t;
        }

        /// <summary>발 = 아래 가운데. 키에 맞춰 그림 (카페 48px 그림은 마을 키로 줄이고, 마을 크기 손님 그림은 자기 키 그대로). 발밑에 그림자.</summary>
        private static void DrawTownSprite(Texture2D tex, Vector2 feet, float height, bool flip, float alpha, Rect clip, float lift)
        {
            float w = tex.width * height / tex.height;
            var r = new Rect(Mathf.Round(feet.x - w / 2f), Mathf.Round(feet.y - height - lift), w, height);
            if (!clip.Overlaps(r)) return;
            var old = GUI.color; GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            // 발밑 그림자 (2026-11-08 검토: 실제 크기에서 손님이 길·풀 색에 묻힘). 바깥 그림자 규칙대로 차가운 청록 반투명,
            // 빛이 왼쪽 위라 오른쪽으로 1도트 밀고, 걸을 때 튀어 올라도 땅에 남음(lift 무시). 도트 크기 = 그림 1텍셀 크기.
            float px = height / tex.height;
            var shadow = TownShadowTex();
            var sr = new Rect(Mathf.Round(feet.x - ShadowW * px / 2f + px), Mathf.Round(feet.y - 3f * px), ShadowW * px, ShadowH * px);
            GUI.DrawTexture(sr, shadow);
            if (flip) GUI.DrawTextureWithTexCoords(r, tex, new Rect(1f, 0f, -1f, 1f));
            else GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// <summary>운영 모드(v5) 마을 아래 줄: 재료 창고 — 재료마다 아이콘 + 개수. 카페에서 그 재료가 들어가는 메뉴를 내면 값·하트가 더 붙음.</summary>
        private void DrawStockStrip(Rect r)
        {
            PaperPanel(r);
            float lw = _bold.CalcSize(new GUIContent(T("ui.stock"))).x + 16;
            GUI.Label(new Rect(r.x + 12, r.y, lw, r.height), T("ui.stock"), _bold);
            var ings = S.Config.garden.ingredients;
            if (ings.Count == 0) return;
            float cw = (r.width - lw - 20) / ings.Count, x = r.x + lw + 10;
            foreach (var ing in ings)
            {
                var cell = new Rect(x, r.y + 4, cw - 6, r.height - 8);
                float ih = cell.height * 0.72f;
                DrawIconIn(ing.icon, new Rect(cell.x, cell.y + (cell.height - ih) / 2f, ih, ih));
                GUI.Label(new Rect(cell.x + ih + 4, cell.y, cell.width - ih, cell.height), $"×{S.Ingredient(ing.id)}", _bold);
                x += cw;
            }
        }

        /// <summary>아래 주방 줄: 해금된 메뉴마다 아이콘 + 만들어 둔 개수 + 다음 하나 진행 막대.</summary>
        private void DrawKitchenStrip(Rect r)
        {
            PaperPanel(r);
            var menus = S.AvailableMenus();
            float lw = _bold.CalcSize(new GUIContent(T("ui.kitchen"))).x + 16;
            GUI.Label(new Rect(r.x + 12, r.y, lw, r.height), T("ui.kitchen"), _bold);
            if (menus.Count == 0) return;
            float cw = Mathf.Min(r.height * 2.1f, (r.width - lw - 20) / menus.Count), x = r.x + lw + 10;
            foreach (var m in menus)
            {
                var cell = new Rect(x, r.y + 4, cw - 6, r.height - 8);
                var tex = _sprites.Icon("menu_" + m.id);
                float ih = cell.height * 0.72f;
                if (tex != null) GUI.DrawTexture(new Rect(cell.x, cell.y + (cell.height - ih) / 2f - 3, ih, ih), tex);
                GUI.Label(new Rect(cell.x + ih + 2, cell.y, cell.width - ih, cell.height - 6), $"×{S.KitchenStock(m.id)}", _bold);
                var bar = new Rect(cell.x, cell.yMax - 5, cell.width - 4, 4);
                Fill(bar, new Color(0.84f, 0.77f, 0.66f));
                Fill(new Rect(bar.x, bar.y, bar.width * S.KitchenProgress01(m), bar.height), new Color(0.93f, 0.55f, 0.42f));
                // 레시피 재료(2026-11-08): 메뉴 아이콘 오른쪽 아래에 작은 재료 아이콘 — 재료가 없어 기다리면 흐리게 + 막대 회색
                if (!string.IsNullOrEmpty(m.ingredient))
                {
                    var itex = _sprites.Icon(IngredientIcon(m.ingredient));
                    float isz = ih * 0.5f;
                    bool waiting = S.KitchenWaitingIngredient(m);
                    var old = GUI.color;
                    if (waiting) { GUI.color = new Color(1f, 1f, 1f, 0.4f); Fill(bar, new Color(0.7f, 0.68f, 0.64f)); }
                    if (itex != null) GUI.DrawTexture(new Rect(cell.x + ih - isz * 0.6f, cell.y + (cell.height - ih) / 2f - 3 + ih - isz * 0.8f, isz, isz), itex);
                    GUI.color = old;
                }
                x += cw;
            }
        }

        /// <summary>마을 누르기·끌기 (위아래로 보기). 끌지 않고 떼면 true + 누른 자리.</summary>
        private bool TownPointer(Rect region, bool modal, out Vector2 tap)
        {
            tap = default;
            var e = Event.current;
            if (modal) { _townPressed = false; return false; }
            switch (e.type)
            {
                case EventType.ScrollWheel:
                    if (!region.Contains(e.mousePosition)) break;
                    _townScrollGoal = -1f; _townScroll += e.delta.y * 20f; e.Use(); break;
                case EventType.MouseDown:
                    if (!region.Contains(e.mousePosition)) break;
                    _townScrollGoal = -1f;                                 // 누르면 넓히기 연출의 화면 이동을 멈춤
                    _townPressed = true; _townDragging = false; _townPressPos = _townLastPos = e.mousePosition; e.Use(); break;
                case EventType.MouseDrag:
                    if (!_townPressed) break;
                    if (!_townDragging && (e.mousePosition - _townPressPos).magnitude > DragThreshold) _townDragging = true;
                    if (_townDragging) _townScroll -= e.mousePosition.y - _townLastPos.y;
                    _townLastPos = e.mousePosition; e.Use(); break;
                case EventType.MouseUp:
                    if (!_townPressed) break;
                    _townPressed = false; e.Use();
                    if (!_townDragging) { tap = _townPressPos; return true; }
                    break;
            }
            return false;
        }

        /// <summary>카페 안에서 마을로 돌아가는 버튼 (마을이 켜져 있을 때만, 꾸미기·집이 아닐 때).</summary>
        private void DrawToTownButton(float W, float H, bool modal)
        {
            if (!S.TownEnabled || _inTown || _decorate || IsHome || S.ShiftMode) return;   // v5: 마을은 숨김 (핵심 재미 확인 뒤 다시)
            var r = new Rect(W * 0.03f, RoomTop(H) + 10, W * 0.26f, H * 0.04f);
            if (Button(r, "◀ " + T("ui.to_town"), Orange, !modal)) { GoTown(true); ClearSelection(); }
        }

        /// <summary>디버그: 마을 ↔ 카페 안 (MCP 확인용).</summary>
        public void DebugSetTown(bool on) { GoTown(on); ClearSelection(); _decorate = false; }

        // ---------------------------------------------------------------- 마을 ↔ 카페 안 전환 (2026-11-07, 같은 건물에 들어가는 느낌)
        private float _doorFadeAt = -10f;
        private const float DoorFade = 0.35f;

        private void GoTown(bool on)
        {
            if (_inTown == on) return;
            _inTown = on;
            _doorFadeAt = Time.unscaledTime;
            if (!on && _room != null) _room.ScrollToCafe();   // 카페에 들어가면 늘 뒷벽·손님 자리(위쪽)부터 — 아래 빈 바닥이 먼저 보이지 않게
        }

        /// <summary>문을 지나면 짙은 나무색에서 서서히 밝아짐 (OnGUI 맨 끝에서 그림).</summary>
        private void DrawDoorFade(float W, float H)
        {
            float t = (Time.unscaledTime - _doorFadeAt) / DoorFade;
            if (t >= 1f || Event.current.type != EventType.Repaint) return;
            var c = CafeRoomView.FrameColor; c.a = 1f - t * t;
            Fill(new Rect(0, 0, W, H), c);
        }

        /// <summary>디버그: 마을 손님 i번째 말풍선을 누른 것과 같음 (MCP 확인용).</summary>
        public void DebugTapTownWish(int i) { if (i >= 0 && i < S.TownVisitors.Count) TapWish(S.TownVisitors[i]); }

        /// <summary>디버그: 마을 밭 i번째 칸을 누른 것과 같음 (MCP 확인용).</summary>
        public void DebugTapTownBed(int i) { if (EnsureTown() && i >= 0 && i < _town.beds.Count) TapBed(i, new Vector2(_town.beds[i].x, _town.beds[i].y)); }

        /// <summary>디버그: 지금 마을 화면인지.</summary>
        public bool DebugInTown => TownMode;
    }
}

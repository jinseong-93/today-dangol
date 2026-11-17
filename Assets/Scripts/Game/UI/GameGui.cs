using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 기획 v3 화면 (IMGUI, 도트 UI 스킨). 위에서부터: 상단 칩·버튼 → 쿼터뷰 카페(CafeRoomView) → 카운터(주문표·조리 기구) → 정보 줄 → 가구 바.
    /// 이 파일: 전체 배치, 상단, 방 위 표시(말풍선·결제)와 칸 누르기. 나머지는 GameGui.Counter / .Bar / .Panels / .Widgets.
    /// </summary>
    public partial class GameGui : MonoBehaviour
    {
        private enum Panel { None, Shop, Debug, Notebook, Interior, Roastery, Farm, Story, Workshop, Market }

        private GameController _c;
        private Panel _panel = Panel.None;
        private Vector2 _scroll;

        // 그리기 자원
        private readonly SpriteLibrary _sprites = new SpriteLibrary();
        private CafeRoomView _room;
        private Font _font;
        private Font _fontBold;
        private bool _fontTried;
        private int _stylesForHeight = -1;
        private GUIStyle _label, _labelCenter, _small, _smallCenter, _title, _button, _box, _bubble, _bold, _buttonText;

        private static readonly Color Bg = new Color(0.98f, 0.95f, 0.90f);
        private static readonly Color Ink = new Color(0.22f, 0.17f, 0.13f);
        private static readonly Color Wood = new Color(0.54f, 0.35f, 0.23f);
        private static readonly Color WoodLight = new Color(0.78f, 0.57f, 0.36f);
        private static readonly Color Paper = new Color(0.96f, 0.89f, 0.78f);
        private static readonly Color Brown = new Color(0.45f, 0.33f, 0.25f);
        private static readonly Color Orange = new Color(0.88f, 0.52f, 0.33f);
        private static readonly Color Gray = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color Gold = new Color(1f, 0.86f, 0.40f);

        private GameSession S => _c.Session;
        private string T(string key) => S.Db.Texts.Get(key);

        // 화면 높이 비율. 아래부터 가구 바 → 정보 줄 → 카운터를 쌓고, 상단 바 아래 남는 세로는 전부 카페에
        // 2026-11-04 "카페가 좁아 보임": 가구 바 0.088→0.075, 정보 줄 0.038→0.034, 카운터 0.17→0.14 (방 영역 약 +5%)
        private const float TopH = 0.092f, BottomPadH = 0.015f, BarH = 0.075f, InfoH = 0.034f, GapH = 0.005f, CounterH = 0.14f;
        // UI 시안 v4 결정(2026-11-05, 사용자 "셋 다 추천대로"): ① 가구 바는 꾸미기·집에서만 ② 정보 줄 → 고른 게 있을 때만 뜨는 카드(방 위에 겹침)
        // ③ 정원을 볼 때 카운터 접힘(한 줄)
        private const float CardH = 0.064f, CounterFoldedH = 0.045f;
        private bool ShowBar => _decorate || IsHome;
        // 꾸미기·집에서도 접음 (2026-11-06 미리보기: 꾸미기 중 카운터가 화면을 많이 먹어 카페가 좁았음 — 시안 v4와 같게). 주문·완성 수는 한 줄로 계속 보임
        private bool CounterFolded => ShowBar || (_room != null && _room.ViewingGarden);
        // 폰 노치·홈 막대(2026-11-06, 폰 빌드 준비): 방 그림은 화면 전체에 그리고, 누르는 UI만 안전 영역 안으로.
        // IMGUI 좌표(위가 0) 기준 위·아래 여백(픽셀). 에디터·노치 없는 폰에선 0.
        private static float SafeTop => Mathf.Max(0f, Screen.height - Screen.safeArea.yMax);
        private static float SafeBottom => Mathf.Max(0f, Screen.safeArea.y);
        private float BarTop(float H) => H - Mathf.Max(BottomPadH * H, SafeBottom) - (ShowBar ? (BarH + GapH) * H : 0f);
        private float RoomTop(float H) => SafeTop + H * TopH;
        /// <summary>정원 빈터 이펙트를 띄우고 true (조건식 안에서 쓰려고).</summary>
        private bool FxPlot(int plot, string id) { _room?.PlayFxAtPlot(plot, id); return true; }
        // v4 (마을이 켜져 있으면): 주방이 알아서 만들고 손님은 마을에만 오므로 카페 안 v3 주문표·기구 판은 없앰 (2026-11-07 Unity 확인 — 빈 주문표가 남아 헷갈렸음)
        private bool ShowCounter => !S.TownGuests && !S.ShiftMode;   // 운영 모드도 카운터(주문표·기구), v5 영업은 카페 안에서 다 함
        private float CounterTop(float H) => BarTop(H) - (ShowCounter ? (GapH + (CounterFolded ? CounterFoldedH : CounterH)) * H : 0f);

        private void Awake()
        {
            _c = GetComponent<GameController>();
            _inTown = _c == null || _c.Session == null || _c.Session.TownGuests;   // 운영 모드(v5)는 카페에서 시작, 마을은 '마을로'로 감
            _room = GetComponent<CafeRoomView>();
            if (_room == null) _room = gameObject.AddComponent<CafeRoomView>();
        }

        // ================================================================== 메인

        private void OnGUI()
        {
            if (_c == null || S == null) return;
            EnsureStyles();
            float W = Screen.width, H = Screen.height;
            if (_photoMode) { DrawPhotoMode(W, H); return; }
            if (_room != null && _room.TakeArrivedFacility(out var arrived) && _panel == Panel.None) OpenFacility(arrived);   // 사장님이 시설 앞에 도착
            bool modal = _panel != Panel.None || _c.ShowOfflinePopup;

            // v4: 마을 위·아래 띠 = 카페 안 둘레와 같은 짙은 나무색 (예전엔 카메라가 없어 기본 파랑이 비쳤음, 2026-11-07)
            if (TownMode && Event.current.type == EventType.Repaint) Fill(new Rect(0, 0, W, H), CafeRoomView.FrameColor);
            DrawHud(W, H, modal);
            // v4 마을 화면 (2026-11-06): 마을이 기본 화면. 카페 방 스프라이트는 숨기고 마을 그림·손님·말풍선·주방 줄만.
            bool town = TownMode;
            if (_room != null) _room.Active = !town;
            if (town)
            {
                DrawTown(W, H, modal);
                DrawToast(W, H);
                DrawPanels(W, H);
                DrawDoorFade(W, H);
                return;
            }
            float counterTop = CounterTop(H);
            // 정보 카드는 방 위에 겹쳐 뜨는데 방 누르기가 먼저 돌아 [구매]·[취소] 클릭을 먹었음 (2026-11-06 사용자 "구매 버튼 눌러도 구매가 안 돼") → 방이 카드 자리를 비켜 줌
            _cardRect = HasInfoCard ? new Rect(W * 0.03f, counterTop - (GapH + CardH) * H, W * 0.94f, CardH * H) : Rect.zero;
            DrawToTownButton(W, H, modal);   // 방 누르기보다 먼저 (방이 MouseDown을 먹지 않게)
            DrawRoomOverlay(new Rect(W * 0.01f, RoomTop(H), W * 0.98f, counterTop - RoomTop(H) - H * GapH), modal);
            if (ShowCounter) DrawCounter(W, H, counterTop, modal, CounterFolded);
            var card = new Rect(W * 0.03f, counterTop - (GapH + CardH) * H, W * 0.94f, CardH * H);
            DrawFurnitureBar(W, H, card, BarTop(H), ShowBar, modal);
            DrawToast(W, H);
            DrawPanels(W, H);
            DrawDoorFade(W, H);
        }

        private void DrawPanels(float W, float H)
        {
            if (_c.ShowOfflinePopup) DrawOfflinePopup(W, H);
            else if (_panel == Panel.Shop) DrawShop(W, H);
            else if (_panel == Panel.Debug) DrawDebug(W, H);
            else if (_panel == Panel.Notebook) DrawNotebook(W, H);
            else if (_panel == Panel.Interior) DrawInterior(W, H);
            else if (_panel == Panel.Roastery) DrawRoastery(W, H);
            else if (_panel == Panel.Farm) DrawFarm(W, H);
            else if (_panel == Panel.Story) DrawStory(W, H);
            else if (_panel == Panel.Workshop) DrawWorkshop(W, H);
            else if (_panel == Panel.Market) DrawMarket(W, H);
            if (_panel == Panel.None && !_c.ShowOfflinePopup && !_photoMode && !S.TownGuests && !S.ShiftMode) DrawGuide(W, H);   // v3 안내는 주문표·기구 기준이라 마을이 켜져 있으면 끔 (v4 안내는 따로)
        }

        // ================================================================== 상단

        private void DrawHud(float W, float H, bool modal)
        {
            // UI v4 (2026-11-06): 떠 있는 알약 — 1줄 코인·분위기(집 = 아늑함)·재화 3종, 2줄 소문 막대 + 손님 수.
            // 버튼(가게·손님·꾸미기·집·설정)은 방 오른쪽 둥근 버튼으로 옮김(DrawRoomButtons).
            float pad = W * 0.025f, gap = W * 0.012f;
            float h1 = H * 0.04f, y1 = SafeTop + H * 0.012f;
            float x = pad;
            // 재화 3칸이 세 자리(298)까지 큰 글자로 들어가게 코인·분위기 칸을 조금 줄임 (2026-11-06)
            x = DrawPill(new Rect(x, y1, W * 0.22f, h1), "hud_coin", $"{S.Coins:N0}") + gap;
            x = DrawPill(new Rect(x, y1, W * 0.25f, h1), "hud_atmos",
                IsHome ? string.Format(T("ui.cozy_chip"), S.Coziness) : string.Format(T("ui.atmosphere_chip"), S.Atmosphere)) + gap;
            if (S.UsesTokens)   // v6 영업은 코인 하나 (기획 v6 8장) — 안 쓰는 재화 3칸은 안 보임
            {
                string[] themes = { "forest", "ocean", "retro" };
                float tw = (W - pad - x - gap * (themes.Length - 1)) / themes.Length;
                foreach (var th in themes) x = DrawPill(new Rect(x, y1, tw, h1), "token_" + th, $"{S.Tokens(th)}") + gap;
            }

            // 소문 막대: 다음 손님 무리까지 (마지막이면 가득) + 오른쪽에 지금 손님 수
            float h2 = H * 0.03f, y2 = y1 + h1 + H * 0.006f;
            var bar = new Rect(pad, y2, W - pad * 2, h2);
            PillPanel(bar);
            int rep = S.Reputation, next = S.ReputationForNextStage;
            var need = S.Config.guestStages.heartsNeeded; int st = S.GuestStage;
            int from = st < need.Count ? need[st] : 0;
            if (S.TownEnabled) (from, next) = S.ReputationGoal;            // 마을 넓히기도 소문으로 열림 → 가까운 목표까지 (2026-11-07)
            float u = next < 0 ? 1f : Mathf.Clamp01((rep - from) / (float)Mathf.Max(1, next - from));
            // 마을에서는 마을 손님 수 / 바람 자리 수 (카페 좌석 수를 보이면 '손님 0/4'로 틀려 보였음, 2026-11-07 Unity 확인)
            // 마을이 켜진 카페 안에서는 쉬러 온 손님 수 / 자리 (v3 좌석 수는 이제 안 씀, 2026-11-07)
            // 운영 모드(v5)는 마을에서도 카페 손님 수 / 좌석 (마을 손님이 없어 0/3으로 틀려 보였음, 2026-11-08)
            string guests = S.ShiftMode && !IsHome ? string.Format(T("ui.guests_now"), S.Shift.GuestsSeated, S.SeatCount)   // v5 영업 손님
                          : TownMode && S.TownGuests ? string.Format(T("ui.guests_now"), S.TownVisitors.Count, S.TownSpots)
                          : S.TownGuests && !IsHome ? string.Format(T("ui.guests_now"), S.Stayers.Count, S.Config.town.stay.maxStayers)
                                     : string.Format(T("ui.guests_now"), S.Visits.Count, S.SeatCount);
            var gsz = _small.CalcSize(new GUIContent(guests));
            var label = string.Format(T(next < 0 ? "ui.reputation_max" : "ui.reputation"), rep, next);
            // 영업 모드: 소문이 차면 뭐가 열리는지 이름으로 (2026-11-13 "게임이 불친절하다" — 숫자만 있고 왜 모으는지 안 보였음)
            if (S.ShiftMode && next > 0)
            {
                var reward = S.NextReputationReward();
                if (reward.hearts == next && !string.IsNullOrEmpty(reward.nameKey)) label = string.Format(T("ui.reputation_next"), rep, next, T(reward.nameKey));
            }
            var lsz = _small.CalcSize(new GUIContent(label));
            float bx0 = bar.x + h2 * 0.5f + lsz.x + 10, bx1 = bar.xMax - h2 * 0.5f - gsz.x - 12;
            GUI.Label(new Rect(bar.x + h2 * 0.5f, bar.y, lsz.x + 4, bar.height), label, _small);
            if (bx1 > bx0)
            {
                var track = new Rect(bx0, bar.center.y - h2 * 0.17f, bx1 - bx0, h2 * 0.34f);
                Fill(track, new Color(0.84f, 0.77f, 0.66f));
                Fill(new Rect(track.x, track.y, track.width * u, track.height), new Color(0.93f, 0.55f, 0.42f));
            }
            GUI.Label(new Rect(bx1 + 8, bar.y, gsz.x + 4, bar.height), guests, _small);
        }

        // ================================================================== 방 위 표시 (그림은 CafeRoomView)

        private Visit _balloonVisit;      // 이름표 풍선을 띄운 손님
        private float _balloonUntil;

        private void DrawRoomOverlay(Rect region, bool modal)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint) _room.SetRegion(region);
            _room.SelectedCell = _selectedCell;
            var holdingDef = _selectedInventory >= 0 && _selectedInventory < S.Inventory.Count ? S.Db.GetFurniture(S.Inventory[_selectedInventory]) : null;
            var focusDef = _barFocusId != null ? S.Db.GetFurniture(_barFocusId) : null;
            _room.ShowPlots = !IsHome && (_decorate || _selectedPlot >= 0 || (holdingDef != null && holdingDef.IsGarden) || (focusDef != null && focusDef.IsGarden));
            _room.SelectedPlot = _selectedPlot;
            UpdateHighlights();
            AddDecorateGrid();
            if (IsHome) { DrawHomeOverlay(region, modal, BubbleScale()); return; }
            if (_balloonVisit != null && (Time.unscaledTime > _balloonUntil || !IsVisiting(_balloonVisit))) _balloonVisit = null;
            // 호감도가 막 오른 손님은 한마디 풍선을 5초 자동으로
            if (_c.LastLevelUpGuest != null && Time.unscaledTime - _c.LastLevelUpAt < 0.5f)
                foreach (var v in S.Visits)
                    if (v.Guest.id == _c.LastLevelUpGuest && _balloonVisit != v) { _balloonVisit = v; _balloonUntil = Time.unscaledTime + 5f; }

            int k = BubbleScale();
            if (S.ShiftMode) { if (ShiftOpen) { DrawShiftOverlay(region, modal, k); return; } DrawShiftIdle(region, modal); }   // v5 영업 (2026-11-08)
            var hits = new List<(Rect r, Visit v)>();

            // 손님 머리 위: 주문 메뉴(완성됐으면 반짝) / 식사 중 웃음
            foreach (var v in S.Visits)
            {
                if (!_room.IsVisitSettled(v) || v == _balloonVisit) continue;
                string icon = v.Phase == VisitPhase.Eating ? "react_smile" : v.Menu != null ? "menu_" + v.Menu.id : "think";
                // 오래 기다리면(참을성 70%↑) 말풍선이 깜빡여 알려 줌 — 끝나면 그냥 돌아감 (2026-11-06)
                var oldC = GUI.color;
                if (S.IsImpatient(v) && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0) GUI.color = new Color(1f, 0.78f, 0.72f, 1f);
                var br = DrawIconBubble(_room.GuiAboveVisit(v), icon, k, v.Menu != null ? T(v.Menu.nameKey) : "…");
                GUI.color = oldC;
                if (v.Phase == VisitPhase.Ordered && IsReady(v)) DrawReadyMark(br, k);
                if (v.FavoriteNearby) DrawHeartMark(br, k);
                hits.Add((br, v));
            }

            // 빈 그릇: 손님이 떠난 좌석 위 (누르면 치우고 팁). 저절로 치워지기 3초 전부터 흐려짐
            var dishHits = new List<(Rect r, Cell seat)>();
            foreach (var d in S.Dishes)
            {
                // 말풍선이 아니라 테이블 위 그릇으로 (2026-11-06 Unity 확인: 빈 의자 위 말풍선이 '보이지 않는 손님'처럼 보였음).
                // 누르기 쉬게 누르는 칸은 그림보다 넓게, 살짝 통통 튀어 '치울 수 있음'을 알림
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(d.Remaining / 3f) * 0.7f + 0.3f);
                var dp = _room.GuiDishNear(d.Seat);
                var dishTex = _sprites.Icon("dish_dirty");
                Rect br;
                if (dishTex != null)
                {
                    int dk = Mathf.Max(1, k);
                    float hop = Mathf.FloorToInt(Time.unscaledTime * 2f + d.Seat.X) % 2 == 0 ? 0f : dk;
                    var ir = new Rect(Mathf.Round(dp.x - dishTex.width * dk / 2f), Mathf.Round(dp.y - dishTex.height * dk - hop), dishTex.width * dk, dishTex.height * dk);
                    GUI.DrawTexture(ir, dishTex);
                    br = new Rect(ir.x - ir.width * 0.4f, ir.y - ir.height * 0.4f, ir.width * 1.8f, ir.height * 1.8f);
                }
                else br = DrawIconBubble(dp, "dish_dirty", k, "…");
                GUI.color = old;
                dishHits.Add((br, d.Seat));
            }

            // 서빙을 못 받고 돌아가는 손님: 머리 위에 시무룩 말풍선 (벌점 없음, 알려만 줌)
            foreach (var g in _room.UnservedLeavingGui()) DrawIconBubble(g, "react_meh", k, "…");

            if (_balloonVisit != null) DrawGuestBalloon(_balloonVisit, region);

            DrawPayments(region, k);

            DrawFloaters();
            DrawRushBanner(region);
            DrawRoomButtons(region, modal);
            DrawItemActions(region, modal);

            // ---- 누르기 (말풍선 → 칸). 누르고 끌면 방을 좌우로, 끌지 않고 떼면 누르기
            DrawFacilityLabels();
            CheckFacilitiesOpened();
            var stayHits = DrawStayers(modal);
            if (!RoomPointer(region, modal, out var m)) return;
            foreach (var h in stayHits)
            {
                if (!h.r.Contains(m)) continue;
                TapStayer(h.st);
                return;
            }
            foreach (var h in dishHits)
            {
                if (!h.r.Contains(m)) continue;
                S.ClearDish(h.seat);
                return;
            }
            foreach (var h in hits)
            {
                if (!h.r.Contains(m)) continue;
                ToggleBalloon(h.v);
                return;
            }
            if (!_decorate && !IsHome && _room.TryGuiToFacility(m, out var fid))   // 지도 시설 (2026-11-06)
            {
                // 열린 시설은 사장님이 문 앞까지 걸어간 뒤 창이 열림 (사용자 "시설을 누르면 거기로 이동을 안 하네"). 걸어갈 수 없거나 잠겼으면 바로
                var fdef = S.FacilityDefOf(fid);
                if (fdef == null || !S.IsFacilityOpen(fdef) || !_room.WalkOwnerToFacility(fid)) OpenFacility(fid);
                return;
            }
            if (_room.TryGuiToPlot(m, out int plot)) { OnPlotClicked(plot); return; }
            bool idle = !_decorate && !IsHome && _selectedInventory < 0 && !_selectedCell.HasValue && _selectedPlot < 0;
            if (TryRoomCell(m, out var cell))
            {
                // 빈 바닥을 누르면 사장님이 그리로 걸어감 (2026-11-06, 연출만 — 배달이 생기면 배달이 먼저)
                if (idle && cell.Y >= 0 && S.ItemAt(cell) == null) _room.WalkOwnerTo(m);
                OnRoomCellClicked(cell);
            }
            else if (!_decorate && !IsHome)
            {
                ClearSelection();
                _room.WalkOwnerTo(m);          // 정원·마을 등 바깥 땅
            }
        }

        /// <summary>결제·코인 풍선 (v3 서빙·v5 영업 공통, 2026-11-08 메서드로 뺌).</summary>
        private void DrawPayments(Rect region, int k)
        {
            // 결제(서빙하는 순간): 손님 머리 위 말풍선 위로 동전이 '딸랑' 튀어 오름 (빠른 서빙이면 팁 표시)
            foreach (var p in S.Payments)
            {
                Vector2 tip;
                var payer = p.Dish ? null : FindVisitAt(p.Seat, p.GuestId);
                if (p.Dish) tip = _room.GuiDishNear(p.Seat);   // 테이블 위 그릇 자리에서 튀어 오름
                else if (payer != null && _room.IsVisitSettled(payer)) tip = _room.GuiAboveVisit(payer);
                else if (!_room.TryGetLeavingHeadGui(p.Seat, out tip))
                {
                    var r = _room.CellToGuiRect(p.Seat);
                    tip = new Vector2(r.center.x, r.y - r.height * 1.6f);
                }
                // 처음 0.25초 동안 폴짝 솟았다가 천천히 떠오름
                float age = GameSession.PaymentSeconds - p.Remaining;
                float pop = age < 0.25f ? Mathf.Sin(age / 0.25f * Mathf.PI * 0.5f) : 1f;
                tip.y -= 14f * k * pop + 4f * k * Mathf.Max(0f, age - 0.25f);
                bool heartOnly = p.Coins <= 0 && p.Hearts > 0;   // v5 영업: 서빙 땐 하트만, 코인은 치울 때 (2026-11-08)
                var br = DrawIconBubble(tip, heartOnly ? "react_heart" : "hud_coin", k, "");
                string text = heartOnly ? $"+{p.Hearts}" : $"+{p.Coins}" + (p.Fast ? $" {T("ui.tip_short")}" : "");
                var size = _bold.CalcSize(new GUIContent(text));
                // 코인 글자 뒤에 하트·테마 재화 (아이콘 + 숫자)
                var extras = new List<(string icon, string n)>();
                if (p.Hearts > 0 && !heartOnly) extras.Add(("react_heart", p.Hearts.ToString()));
                if (p.Tokens > 0) extras.Add(("token_" + p.TokenTheme, p.Tokens.ToString()));
                // 띠 높이는 글자 높이 이상 (2026-11-06 Unity 확인: 말풍선 높이의 반으로만 잡아 "+13 팁"의 위아래 획이 잘렸음)
                float lh = Mathf.Max(br.height * 0.5f, size.y + 6), ih = Mathf.Min(lh - 4, size.y);
                float extraW = 0f;
                foreach (var x in extras) extraW += ih + _bold.CalcSize(new GUIContent(x.n)).x + 6;
                var label = new Rect(br.xMax + 2, Mathf.Round(br.center.y - lh / 2f), size.x + 16 + extraW, lh);
                if (label.xMax > region.xMax) label.x = br.x - label.width - 2;   // 화면 오른쪽 끝이면 말풍선 왼쪽에
                PaperPanel(label, p.Fast ? Gold : (Color?)null, 1);
                GUI.Label(new Rect(label.x + 8, label.y, size.x, label.height), text, _bold);
                float ex = label.x + 8 + size.x + 4;
                foreach (var x in extras)
                {
                    var tex = _sprites.Icon(x.icon);
                    if (tex != null) GUI.DrawTexture(new Rect(ex, Mathf.Round(label.center.y - ih / 2f), ih, ih), tex);
                    ex += ih + 1;
                    float nw = _bold.CalcSize(new GUIContent(x.n)).x;
                    GUI.Label(new Rect(ex, label.y, nw + 2, label.height), x.n, _bold);
                    ex += nw + 5;
                }
            }
        }

        // ---- 처음 하는 사람 안내 (2026-11-06): GameSession.GuideStep이 고른 할 일을 빨간 화살표 + 말풍선으로 가리킴
        private readonly Dictionary<string, (Rect r, int frame)> _marks = new Dictionary<string, (Rect, int)>();

        /// <summary>안내 화살표가 가리킬 수 있는 자리를 이번 프레임에 기록 (그려진 것만 가리키게).</summary>
        private void Mark(string id, Rect r) { if (Event.current.type == EventType.Repaint) _marks[id] = (r, Time.frameCount); }

        private bool TryMark(string id, out Rect r)
        {
            r = default;
            if (!_marks.TryGetValue(id, out var m) || Time.frameCount - m.frame > 1) return false;
            r = m.r; return true;
        }

        private GUIStyle _guideWrap;

        private void DrawGuide(float W, float H)
        {
            if (_room != null && _room.Zoom < 0.8f) S.MarkMapViewed();
            string step = S.GuideStep;
            if (step == null || Event.current.type != EventType.Repaint) return;
            // 꾸미기·집에선 꾸미기 안내(의자 사기)만 — 다른 안내가 방 윗줄을 가려 고른 가구가 숨었음 (2026-11-06 Unity 확인)
            if (Editing && step != "decorate") return;
            string key = "guide." + step, target = null;
            switch (step)
            {
                case "tap_ticket": target = "rail"; break;
                case "serve": target = "shelf"; break;
                case "decorate": if (_decorate) { key = "guide.buy_seat"; target = "bar"; } else target = "decorate"; break;
                case "upgrade": target = "shop"; break;
            }
            Rect tr = default;
            bool hasTarget = target != null && TryMark(target, out tr);
            if (target != null && !hasTarget) return;                  // 가리킬 게 화면에 없으면(카운터 접힘 등) 쉼
            // 말풍선: 화살표 위(목표가 없으면 방 가운데 위쪽)
            string text = T(key);
            var style = _bold;                                          // 처음 하는 사람 눈에 바로 띄게 크고 굵게
            var content = new GUIContent(text);
            var size = style.CalcSize(content);
            // 오른쪽 둥근 버튼 줄을 가리지 않는 폭까지만. 넘치면 줄을 바꿈 (2026-11-06 Unity 확인: 한 줄이 종이 밖으로 넘쳐 잘렸음)
            float maxW = W * 0.84f;
            float bw = Mathf.Min(maxW, size.x + 32), bh = size.y + 22;
            if (size.x + 32 > maxW)
            {
                if (_guideWrap == null || _guideWrap.fontSize != style.fontSize)
                    _guideWrap = new GUIStyle(style) { wordWrap = true, alignment = TextAnchor.MiddleCenter };
                style = _guideWrap;
                bh = style.CalcHeight(content, bw - 22) + 22;
            }
            float bob = Mathf.Round(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * H * 0.01f);
            float aw = Mathf.Max(32f, Mathf.Floor(H * 0.05f / 16f) * 16f);
            // 오른쪽 버튼 줄을 가리킬 땐 버튼 왼쪽에서 오른쪽을 향함(위에서 내리꽂으면 윗 버튼을 가렸음), 나머지는 위에서 아래로
            // 옆 배치는 오른쪽 둥근 버튼 줄(가게 등)에만 — 카운터 오른쪽 완성 선반까지 옆으로 그려 말풍선이 주문 줄·선반을 덮었음 (2026-11-08 운영 모드 확인)
            bool side = hasTarget && tr.center.x > W * 0.75f && target != "shelf" && target != "rail";
            var arrow = _sprites.Icon(side ? "guide_arrow_r" : "guide_arrow");
            Rect bub;
            if (!hasTarget) bub = new Rect(Mathf.Max(8f, (W - Screen.width * 0.13f) / 2f - bw / 2f), H * 0.3f, bw, bh);   // 버튼 줄 왼쪽 가운데
            else if (side)
            {
                var ar = new Rect(Mathf.Round(tr.x - aw - 4 - bob), Mathf.Round(tr.center.y - aw / 2f), aw, aw);
                if (arrow != null) GUI.DrawTexture(ar, arrow);
                bub = new Rect(Mathf.Max(8f, ar.x - bw - 4), tr.center.y - bh / 2f, bw, bh);
            }
            else
            {
                var ar = new Rect(Mathf.Round(tr.center.x - aw / 2f), Mathf.Round(tr.y - aw - bob), aw, aw);
                if (arrow != null) GUI.DrawTexture(ar, arrow);
                float by = ar.y - bh - 4;
                if (by < H * 0.1f) by = tr.yMax + tr.height * 0.45f + 8;   // 위가 막히면 아래로 — 둥근 버튼 이름표(지름의 약 0.4) 아래 (이름표를 덮었음)
                bub = new Rect(Mathf.Clamp(tr.center.x - bw / 2f, 8f, W - bw - 8f), by, bw, bh);
            }
            PaperPanel(bub, new Color(1f, 0.93f, 0.8f));
            GUI.Label(new Rect(bub.x + 16, bub.y, bub.width - 22, bub.height), text, style);
        }

        // ---- 지도 시설 (2026-11-06): 건물 아래 이름표, 열리면 알림, 누르면 그 기능으로
        private HashSet<string> _openFacilities;

        private string FacilityCondition(FacilityDef f)
        {
            int v = f.unlock == "guestStage" && f.unlockValue < S.Config.guestStages.heartsNeeded.Count ? S.Config.guestStages.heartsNeeded[f.unlockValue] : f.unlockValue;
            return string.Format(T("unlock." + f.unlock), v);
        }

        private string FacilityConditionShort(FacilityDef f)
        {
            int v = f.unlock == "guestStage" && f.unlockValue < S.Config.guestStages.heartsNeeded.Count ? S.Config.guestStages.heartsNeeded[f.unlockValue] : f.unlockValue;
            return string.Format(T("unlock_short." + f.unlock), v);
        }

        private void DrawFacilityLabels()
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (var (id, g) in _room.FacilityLabels())
            {
                var f = S.FacilityDefOf(id);
                if (f == null) continue;
                bool open = S.IsFacilityOpen(f);
                // 잠긴 건 짧은 조건(소문 600 등) — 긴 문장은 누를 때 알림으로 (2026-11-06 미리보기: 이름표가 화면 밖으로 넘침)
                string text = open ? $"<b>{T(f.nameKey)}</b>" : string.Format(T("ui.facility_locked"), T(f.nameKey), FacilityConditionShort(f));
                var style = _small;
                var size = style.CalcSize(new GUIContent(text));
                float lx = Mathf.Clamp(g.x - size.x / 2f - 8, 4f, Screen.width - size.x - 20f);   // 화면 안에
                var r = new Rect(lx, g.y + 2, size.x + 16, size.y + 6);
                PaperPanel(r, open ? Gold : new Color(0.75f, 0.75f, 0.72f));
                GUI.Label(new Rect(r.x + 8, r.y + 3, size.x, size.y), text, style);
            }
        }

        private void CheckFacilitiesOpened()
        {
            // v4(마을 켜짐)에선 지도 시설(원두 가게 등)이 보류라 '문을 열었어요' 알림을 띄우지 않음 (2026-11-07 둘러보기에서 v4 카페에 v3 알림이 뜸)
            if (S.TownEnabled || Event.current.type != EventType.Repaint) return;
            bool first = _openFacilities == null;
            if (first) _openFacilities = new HashSet<string>();
            foreach (var f in S.Config.map.facilities)
            {
                if (!S.IsFacilityOpen(f) || !_openFacilities.Add(f.id)) continue;
                if (!first) _c.ShowToastText(string.Format(T("toast.facility_open"), T(f.nameKey)));
            }
        }

        private void OpenFacility(string id)
        {
            var f = S.FacilityDefOf(id);
            if (f == null) return;
            if (!S.IsFacilityOpen(f)) { _c.ShowToastText(FacilityCondition(f)); return; }
            ClearSelection();
            switch (f.action)
            {
                case "home": if (!S.SetEditSpace(CafeSpace.Home)) _c.ShowToast("ui.home_locked"); _balloonVisit = null; break;
                case "workshop": _decorate = true; break;
                case "staff": _panel = Panel.Shop; _shopTab = 3; _scroll = Vector2.zero; break;
                case "roastery": _panel = Panel.Roastery; _scroll = Vector2.zero; break;
                case "farm": _panel = Panel.Farm; _scroll = Vector2.zero; break;
            }
        }

        // ---- 방 누르기·끌기 (2026-11-04): 방이 화면보다 넓으면 좌우로 끌어서 봄
        private bool _roomPressed, _roomDragging;
        private Vector2 _roomPressPos, _roomLastPos;
        private const float DragThreshold = 14f;
        // 꾸미기 끌어서 옮기기 (2026-11-06, 사용자 "하우징 불편하다"): 가구 위에서 누르고 끌면 방 대신 가구가 따라옴
        private Cell? _dragItem;
        private Vector2Int _dragGrab;   // 세트 의자를 잡고 끌면 잡은 칸과 테이블 칸의 차이 (손가락 밑에 잡은 칸이 따라오게)
        private bool _dragMoving;

        private bool Editing => _decorate || IsHome;
        private Rect _cardRect;

        /// <summary>방 영역의 누르기/끌기를 처리. 끌지 않고 손을 떼면 true + 누른 자리(tap).</summary>
        private bool RoomPointer(Rect region, bool modal, out Vector2 tap)
        {
            tap = default;
            var e = Event.current;
            if (modal) { _roomPressed = false; EndItemDrag(); return false; }
            if (_room.Pinching) { if (_roomPressed) _roomDragging = true; EndItemDrag(); return false; }   // 두 손가락 확대·축소 중엔 누르기 없음
            switch (e.type)
            {
                case EventType.ScrollWheel:   // 마우스 휠 = 확대·축소 (에디터에서 손가락 대신)
                    if (!region.Contains(e.mousePosition)) break;
                    _room.ZoomAt(e.mousePosition, e.delta.y < 0 ? 1.12f : 1f / 1.12f);
                    e.Use();
                    break;
                case EventType.MouseDown:
                    if (!region.Contains(e.mousePosition) || _cardRect.Contains(e.mousePosition)) break;
                    _roomPressed = true; _roomDragging = false;
                    _roomPressPos = _roomLastPos = e.mousePosition;
                    EndItemDrag();
                    // 꾸미기·집: 가구(테이블·벽 장식 포함)를 누르면 끌 준비 — 들고 있는 게 없을 때만
                    if (Editing && _selectedInventory < 0 && TryRoomCell(e.mousePosition, out var pc) && S.ItemAt(pc) != null && !S.IsLocked(S.Norm(pc)))
                    {
                        _dragItem = S.Norm(pc);
                        _dragGrab = new Vector2Int(pc.X - _dragItem.Value.X, pc.Y - _dragItem.Value.Y);
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_roomPressed) break;
                    if (_dragItem.HasValue)
                    {
                        if (!_dragMoving && (e.mousePosition - _roomPressPos).magnitude > DragThreshold)
                        {
                            _dragMoving = true;
                            ClearSelection();
                            _selectedCell = _dragItem;
                        }
                        if (_dragMoving) UpdateItemDrag(e.mousePosition);
                    }
                    else
                    {
                        if (!_roomDragging && _room.CanPan && (e.mousePosition - _roomPressPos).magnitude > DragThreshold) _roomDragging = true;
                        if (_roomDragging) _room.Pan(e.mousePosition.x - _roomLastPos.x, e.mousePosition.y - _roomLastPos.y);
                    }
                    _roomLastPos = e.mousePosition;
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_roomPressed) break;
                    _roomPressed = false;
                    e.Use();
                    if (_dragMoving) { DropItemDrag(); return false; }
                    EndItemDrag();
                    if (!_roomDragging) { tap = _roomPressPos; return true; }
                    break;
            }
            return false;
        }

        /// <summary>끄는 중: 손가락 밑 칸을 놓일 자리로 (벽 장식이면 벽 칸만). 놓을 수 있으면 초록, 아니면 빨강.</summary>
        private void UpdateItemDrag(Vector2 m)
        {
            var from = _dragItem.Value;
            var EL = S.EditLayout;
            bool wall = EL.IsWallSlot(from);
            Cell to;
            bool hit = wall ? _room.TryGuiToWall(m, out to) : _room.TryGuiToCell(m, out to);
            if (hit && !wall) to = new Cell(to.X - _dragGrab.x, to.Y - _dragGrab.y);
            _room.DragFrom = from;
            _room.DragTo = hit ? to : (Cell?)null;
            // 테이블(세트)은 의자·옆 테이블 칸까지 다 들어가야 초록 (2026-11-16: 테이블 칸만 봤음). 자기 의자 칸 쪽으로 한 칸도 됨
            _room.DragOk = hit && to != from && (wall ? EL.CanHang(to) && EL.WallAt(to) == null
                : EL.IsTable(from) ? EL.CanMoveTable(from, to) : EL.IsEmpty(to));
        }

        private void DropItemDrag()
        {
            var from = _dragItem.Value;
            var to = _room.DragTo;
            bool ok = _room.DragOk;
            EndItemDrag();
            if (!to.HasValue || to.Value == from) return;
            if (!ok) { _c.ShowToast("ui.drag_blocked"); return; }
            if (!S.MoveItem(from, to.Value)) { _c.ShowToast(S.IsLocked(from) ? "ui.in_use" : "ui.drag_blocked"); return; }
            ClearSelection();
            _selectedCell = S.Norm(to.Value);   // 옮긴 가구를 그대로 골라 둠 (바로 돌리기·회수)
        }

        private void EndItemDrag()
        {
            _dragItem = null; _dragMoving = false;
            if (_room != null) { _room.DragFrom = null; _room.DragTo = null; _room.DragOk = false; }
        }

        /// <summary>러시 타임 띠: 방 위쪽 가운데. 예고(곧 러시) → 러시 중(남은 초·팁) — 러시 중엔 방을 살짝 노을빛으로.</summary>
        private void DrawRushBanner(Rect region)
        {
            bool rush = S.IsRush, soon = S.IsRushSoon;
            if (!rush && !soon) return;
            if (S.TownGuests) return;   // v4: 러시 타임은 보류(game-design-v4 8장), 카페 안에 v3 손님이 안 오니 띠도 숨김 (2026-11-07 Unity 확인)
            if (rush) Fill(region, new Color(1f, 0.62f, 0.25f, 0.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f)));
            string text = rush
                ? $"<b>{T("ui.rush")}</b>  " + string.Format(T("ui.rush_left"), Mathf.CeilToInt(S.RushRemaining), Mathf.RoundToInt(S.Config.rush.tipBonus * 100))
                : string.Format(T("ui.rush_soon"), Mathf.CeilToInt(S.SecondsToNextRush));
            var size = _bold.CalcSize(new GUIContent(text));
            var icon = _sprites.Icon("hud_rush");
            float ih = size.y * 1.2f, iw = icon != null ? ih : 0f;
            float w = Mathf.Min(region.width * 0.92f, size.x + iw + 36), h = ih + 12;
            // 시작할 때 위에서 살짝 내려옴
            float pop = rush ? Mathf.Clamp01((S.Config.rush.durationSeconds - S.RushRemaining) / 0.3f) : 1f;
            var box = new Rect(region.center.x - w / 2f, region.y + 8 - (1f - pop) * h, w, h);
            PaperPanel(box, rush ? Gold : (Color?)null, 1);
            if (icon != null) GUI.DrawTexture(new Rect(box.x + 10, box.y + 6, iw, ih), icon);
            GUI.Label(new Rect(box.x + 14 + iw, box.y, box.width - iw - 20, box.height), text, _bold);
        }

        // 가구를 놓으면 그 칸 위로 떠오르는 '분위기 +N' (1.2초)
        private readonly List<(Cell cell, string text, float t0)> _floaters = new List<(Cell, string, float)>();
        private const float FloaterSeconds = 1.2f;

        private void DrawFloaters()
        {
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                float t = (Time.unscaledTime - f.t0) / FloaterSeconds;
                if (t >= 1f) { _floaters.RemoveAt(i); continue; }
                var r = _room.CellToGuiRect(f.cell);
                var size = _bold.CalcSize(new GUIContent(f.text));
                var box = new Rect(r.center.x - size.x / 2f - 8, r.y - r.height * (0.5f + t * 1.2f), size.x + 16, size.y + 6);
                float alpha = 1f - t * t;
                PaperPanel(box, new Color(Gold.r, Gold.g, Gold.b, alpha), 1);   // 패널 조각은 자기 색을 쓰므로 알파를 색에 넣음
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(box, f.text, new GUIStyle(_bold) { alignment = TextAnchor.MiddleCenter });
                GUI.color = old;
            }
        }

        private Visit FindVisitAt(Cell seat, string guestId)
        {
            foreach (var x in S.Visits) if (x.Seat.Equals(seat) && x.Guest.id == guestId) return x;
            return null;
        }

        private bool IsVisiting(Visit v)
        {
            foreach (var x in S.Visits) if (x == v) return true;
            return false;
        }

        private bool IsReady(Visit v)
        {
            foreach (var t in S.Tickets) if (t.Visit == v) return t.State == TicketState.Ready;
            return false;
        }

        /// <summary>좋아하는 것이 근처에 있는 손님: 말풍선 왼쪽 위에 작은 하트 (하트 +1을 받는다는 표시).</summary>
        private void DrawHeartMark(Rect bubble, int k)
        {
            var tex = _sprites.Icon("react_heart");
            if (tex == null) return;
            float s = Mathf.Max(8f, tex.width * k * 0.5f);
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 3f) * k * 0.5f);
            GUI.DrawTexture(new Rect(bubble.x - s * 0.35f, bubble.y - s * 0.45f + bob, s, s), tex);
        }

        /// <summary>완성된 메뉴를 기다리는 손님 말풍선 모서리에 반짝이(노란 점).</summary>
        private void DrawReadyMark(Rect bubble, int k)
        {
            float s = 4 * k;
            var r = new Rect(bubble.xMax - s - k, bubble.y - k, s, s);
            Fill(r, Ink);
            Fill(new Rect(r.x + k, r.y + k, r.width - 2 * k, r.height - 2 * k), Gold);
        }

        private int BubbleScale() => Mathf.Max(2, Mathf.RoundToInt(_room.PixelScale));

        private void ToggleBalloon(Visit v)
        {
            if (_balloonVisit == v) { _balloonVisit = null; return; }
            _balloonVisit = v;
            _balloonUntil = Time.unscaledTime + 3f;
        }

        /// <summary>손님을 누르면: 이름 + 지금 상태 (주문 메뉴 / 먹는 중 / 자리로 가는 중).</summary>
        private void DrawGuestBalloon(Visit v, Rect region)
        {
            string name = T(v.Guest.nameKey);
            string line = v.Phase == VisitPhase.Eating ? string.Format(T("ui.guest_eating"), name)
                : v.Phase == VisitPhase.Walking ? string.Format(T("ui.guest_walking"), name)
                : string.Format(T("ui.guest_tag"), name, v.Menu != null ? T(v.Menu.nameKey) : "");
            // 둘째 줄: 호감도 단계 · 하트 / 셋째 줄: 친구부터 한마디 (좋아하는 것을 알려줌)
            line += "\n" + AffectionLine(v.Guest.id);
            string talk = GuestTalk(v.Guest.id);
            if (talk != null) line += "\n\"" + talk + "\"";
            var content = new GUIContent(line);
            var size = _small.CalcSize(content);
            size.x = Mathf.Min(size.x, region.width * 0.8f - 24);
            size.y = _smallCenter.CalcHeight(content, size.x);
            float w = Mathf.Min(region.width * 0.8f, size.x + 24), h = size.y + 16;
            var tip = _room.GuiAboveVisit(v);
            var r = new Rect(tip.x - w / 2f, tip.y - h - 10, w, h);
            r.x = Mathf.Clamp(r.x, region.x, region.xMax - r.width);
            r.y = Mathf.Max(region.y, r.y);
            Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ink);
            Fill(r, Color.white);
            Fill(new Rect(Mathf.Clamp(tip.x, r.x + 6, r.xMax - 14) - 4, r.yMax, 8, 8), Ink);   // 꼬리
            GUI.Label(r, line, _smallCenter);
        }

        // ================================================================== 칸 누르기 (가구 놓기·고르기·옮기기)

        private Cell? _selectedCell;      // 옮기거나 보관하려고 고른 가구·테이블

        /// <summary>
        /// 가구 바에서 고른 가구가 있으면 놓기. 놓인 것을 고른 상태면 빈 칸으로 옮기기.
        /// 아무것도 안 고른 상태: 손님이 앉은 의자 → 이름표, 가구·테이블 → 고르기.
        /// </summary>
        private void OnRoomCellClicked(Cell cell)
        {
            if (_selectedInventory >= 0)
            {
                var placing = S.Db.GetFurniture(S.Inventory[_selectedInventory]);
                if (placing != null && placing.IsGarden) { _c.ShowToast("ui.garden_need"); return; }   // 정원 가구는 정원 빈터에만
                // 걸린 벽 장식 자리를 누르면 바꿔 걸기 (걸려 있던 것은 창고로, 2026-11-07)
                if (placing != null && placing.IsWall && S.EditLayout.WallAt(cell) != null && S.SwapWall(_selectedInventory, cell))
                { _selectedInventory = -1; _c.ShowToast("ui.wall_swapped"); return; }
                if (!S.PlaceFromInventory(_selectedInventory, cell))
                {
                    // 빈 바닥인데 못 놓으면(세트 의자 칸이 막힘 등) 들고 있는 채로 알림 (2026-11-17 코드 검토: 말없이 손에서 놓쳤음)
                    if (placing != null && !placing.IsWall && !placing.IsTabletop && S.EditLayout.IsEmpty(cell)) { _c.ShowToast("ui.set_no_room"); return; }
                    _selectedInventory = -1; SelectOrInspect(cell);
                }
                else
                {
                    _selectedInventory = -1;   // 같은 종류가 더 있으면 가구 바가 다시 고름
                    if (placing != null && placing.atmosphere > 0)
                        _floaters.Add((cell, string.Format(T("ui.atmosphere_kind"), placing.atmosphere), Time.unscaledTime));
                }
                return;
            }
            if (_selectedCell.HasValue)
            {
                var from = _selectedCell.Value;
                if (cell == from) { _selectedCell = null; return; }
                var EL = S.EditLayout;
                if (EL.IsEmpty(cell) || (EL.CanHang(cell) && EL.WallAt(cell) == null && EL.IsWallSlot(from)))
                {
                    if (!S.MoveItem(from, cell)) _c.ShowToast(S.IsLocked(from) ? "ui.in_use" : "ui.drag_blocked");   // 세트 의자 칸이 막혀도 '쓰는 중'이라 했음
                    _selectedCell = null;
                    return;
                }
            }
            SelectOrInspect(cell);
        }

        // ---- 정원 빈터 (C안, 2026-11-05): 정원 가구를 들고 누르면 놓기, 놓인 것을 누르면 고르기(회수·옮기기)
        private int _selectedPlot = -1;

        private void OnPlotClicked(int plot)
        {
            var holding = _selectedInventory >= 0 && _selectedInventory < S.Inventory.Count ? S.Db.GetFurniture(S.Inventory[_selectedInventory]) : null;
            // 텃밭 (2026-11-05): 다 자랐으면 수확, 빈 밭이면 심기 — 한 번 누르기로
            var crop = S.CropAt(plot);
            if (crop != null && (holding == null || !holding.IsGarden) && _selectedPlot != plot)
            {
                if (S.IsRipe(plot))
                {
                    int n = S.Harvest(plot);
                    _room?.PlayFxAtPlot(plot, "sparkle");
                    _c.ShowToastText(string.Format(T("toast.harvest"), T("ing." + crop.crop), n));
                    return;
                }
                if (!S.IsPlanted(plot) && S.Plant(plot)) { _room?.PlayFxAtPlot(plot, "poof"); return; }
            }
            if (holding != null && holding.IsGarden)
            {
                if (!S.IsPlotOpen(plot)) { _c.ShowToast("ui.garden_locked"); return; }
                if (S.PlaceGarden(_selectedInventory, plot)) { _selectedInventory = -1; _room?.PlayFxAtPlot(plot, "poof"); return; }
            }
            if (_selectedPlot >= 0 && _selectedPlot != plot && S.GardenAt(_selectedPlot) != null && S.IsPlotOpen(plot) && S.GardenAt(plot) == null)
            {
                S.MoveGarden(_selectedPlot, plot);
                _selectedPlot = -1;
                return;
            }
            if (S.GardenAt(plot) != null) { bool same = _selectedPlot == plot; ClearSelection(); if (!same) _selectedPlot = plot; return; }
            _c.ShowToast(S.IsPlotOpen(plot) ? "ui.garden_empty" : "ui.garden_locked");
        }

        private void SelectOrInspect(Cell cell)
        {
            if (!IsHome && !_decorate) foreach (var v in S.Visits)   // 꾸미기 중·집에서는 가구 고르기만
            {
                if (v.Seat != cell) continue;
                ToggleBalloon(v);
                return;
            }
            bool hasItem = S.ItemAt(cell) != null;
            ClearSelection();
            if (hasItem) _selectedCell = S.Norm(cell);   // 세트 의자를 눌러도 세트(테이블 칸)를 고름
        }

        /// <summary>좌석 가구를 놓으려고 할 때: 테이블 옆 빈 칸(놓으면 바로 좌석이 되는 칸)을 초록으로.</summary>
        private void UpdateHighlights()
        {
            _room.HighlightCells.Clear();
            var def = _selectedInventory >= 0 && _selectedInventory < S.Inventory.Count ? S.Db.GetFurniture(S.Inventory[_selectedInventory]) : null;
            if (def == null && _barFocusId != null) def = S.Db.GetFurniture(_barFocusId);
            // 벽에 거는 것: 빈 벽 칸 / 테이블 소품: 소품 없는 테이블 / 고른 벽 장식 옮기기: 빈 벽 칸 (v3-M5)
            var EL = S.EditLayout;
            bool movingWall = def == null && _selectedCell.HasValue && EL.IsWallSlot(_selectedCell.Value);
            if (def != null && def.IsWall || movingWall)
            {
                for (int i = 0; i < EL.Height; i++) { var c = new Cell(-1, i); if (EL.CanHang(c) && EL.WallAt(c) == null) _room.HighlightCells.Add(c); }
                for (int i = 0; i < EL.Width; i++) { var c = new Cell(i, -1); if (EL.CanHang(c) && (EL.WallAt(c) == null || _selectedInventory >= 0)) _room.HighlightCells.Add(c); }   // 창 앞 칸은 빛내지 않음, 창고의 새 장식을 들면 걸린 자리도(바꿔 걸기)
                return;
            }
            if (def != null && def.IsTabletop)
            {
                foreach (var t in EL.Tables) if (EL.TabletopAt(t) == null) _room.HighlightCells.Add(t);
                return;
            }
            // 테이블 세트: 통째로 들어가는 칸만 (누른 칸 = 긴 테이블 왼쪽 칸). 들고 있을 때만 — 가구 바에서 보기만 할 땐 격자 그대로
            if (def != null && def.IsTableSet && _selectedInventory >= 0)
            {
                for (int x = 0; x < EL.Width; x++)
                    for (int y = 0; y < EL.Height; y++)
                    {
                        var c = new Cell(x, y);
                        if (S.CanPlaceFromInventory(def.id, c)) _room.HighlightCells.Add(c);
                    }
                return;
            }
            if (def == null || !def.IsSeat) return;
            if (IsHome) return;   // 집엔 좌석 규칙이 없음
            foreach (var t in S.Layout.Tables)
            {
                foreach (var c in new[] { new Cell(t.X + 1, t.Y), new Cell(t.X - 1, t.Y), new Cell(t.X, t.Y + 1), new Cell(t.X, t.Y - 1) })
                    if (S.Layout.IsEmpty(c) && !_room.HighlightCells.Contains(c)) _room.HighlightCells.Add(c);
            }
        }

        /// <summary>방 화면 점 → 칸: 벽 장식을 들고 있으면 벽만, 아니면 바닥 먼저 → 벽 (v3-M5).</summary>
        private bool TryRoomCell(Vector2 m, out Cell cell)
        {
            var holding = _selectedInventory >= 0 && _selectedInventory < S.Inventory.Count ? S.Db.GetFurniture(S.Inventory[_selectedInventory]) : null;
            if (holding != null && holding.IsWall) return _room.TryGuiToWall(m, out cell);
            if (_room.TryGuiToCell(m, out cell)) return true;
            return _room.TryGuiToWall(m, out cell);
        }

        /// <summary>가구 그림 이름: 벽 장식은 뒷벽 그림({id}_W)을 아이콘으로 (탑다운).</summary>
        private string IconId(FurnitureDef f) => f != null && f.IsWall ? f.id + "_W" : f?.id;

        private void ClearSelection()
        {
            _selectedPlot = -1;
            _selectedInventory = -1;
            _selectedCell = null;
            _barFocusId = null;
        }
    }
}

using System.Collections.Generic;
using System.Text;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>창: 가게(바닥·기구·직원·가구), 손님 수첩, 디버그(배속·코인·초기화·지표), 지표 복사.</summary>
    public partial class GameGui
    {
        /// <summary>
        /// 가게 창 (v3-M4): 바닥 넓히기 → 조리 기구(들이기·레벨) → 직원(고용·레벨) → 가구 목록. 코인을 쓰는 곳을 한 창에 모음.
        /// </summary>
        private int _shopTab;
        private GUIStyle _shopHelp;
        private static readonly int[] AllShopTabs = { 0, 1, 2, 3, 4, 5 }, ShiftShopTabs = { 0, 2, 3, 5 };

        private void DrawShop(float W, float H)
        {
            var frame = PanelFrame(W, H, $"{T("ui.shop")}   ({T("ui.coins")} {S.Coins:N0})");
            float rowH = H * 0.075f, headH = H * 0.04f;
            var items = S.ShopFurniture;
            // 탭 (UI v4, 2026-11-06): 바닥 · 정원 · 조리 기구 · 직원 · 마을 · 가구 — 한 번에 한 묶음만 보여 덜 복잡하게
            string[] tabs = { "ui.tab_floor", "ui.tab_garden", "ui.tab_stations", "ui.tab_staff", "ui.tab_village", "ui.tab_furniture" };   // 짧은 이름 (6개가 한 줄에)
            // v6 영업 (2026-11-10): 영업에 닿는 것만 — 바닥 · 기구(머신·오븐) · 직원(영업에 나오는 치우기·서빙) · 가구. 예전 정원·마을은 사도 영업이 안 달라져 숨김
            int[] shown = S.ShiftMode ? ShiftShopTabs : AllShopTabs;
            if (System.Array.IndexOf(shown, _shopTab) < 0) _shopTab = shown[0];
            float tabH = H * 0.042f, tabW = (frame.width - (shown.Length - 1) * 4f) / shown.Length;
            for (int i = 0; i < shown.Length; i++)
            {
                int t = shown[i];
                if (Button(new Rect(frame.x + i * (tabW + 4f), frame.y, tabW, tabH), T(tabs[t]), t == _shopTab ? Orange : WoodLight))
                { _shopTab = t; _scroll = Vector2.zero; }
            }
            var body = new Rect(frame.x, frame.y + tabH + 8f, frame.width, frame.height - tabH - 8f);
            // 영업 모드는 기구 2줄(머신·오븐) · 직원은 영업에 나오는 수만 — 안 그리는 줄만큼 빈 칸으로 스크롤되지 않게
            int stationRows = S.ShiftMode ? 2 : S.Db.Stations.Count, staffRows = S.ShiftMode ? S.Config.shift.staff.Count : S.Config.staff.Count;
            int[] tabRows = { 1, 1, stationRows, staffRows, 1, items.Count };
            int rows = tabRows[Mathf.Clamp(_shopTab, 0, tabRows.Length - 1)];
            float helpH = S.ShiftMode ? H * 0.058f : 0f;
            var view = new Rect(0, 0, body.width - 20, rowH * rows + headH * 2 + helpH);
            _scroll = GUI.BeginScrollView(body, _scroll, view);
            float y = 0;
            float bw = W * 0.23f;
            Rect Btn(Rect r) => new Rect(r.xMax - bw - W * 0.02f, r.y + r.height * 0.15f, bw, r.height * 0.7f);
            // 영업 모드: 제목 아래에 이 탭이 뭘 해 주는지 두 줄 (2026-11-13 "가게 안이 불친절": 사면 뭐가 달라지는지 탭 어디에도 없었음)
            void Head(string key)
            {
                GUI.Label(new Rect(4, y, view.width, headH), $"<b>{T(key)}</b>", _label); y += headH;
                if (!S.ShiftMode) return;
                if (_shopHelp == null || _shopHelp.fontSize != _small.fontSize) _shopHelp = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
                GUI.Label(new Rect(4, y - 2, view.width - 8, helpH), T(key.Replace("ui.sec_", "ui.shop_help_")), _shopHelp); y += helpH + 2;
            }
            Rect Row() { var r = new Rect(0, y, view.width, rowH - 4); y += rowH; return r; }
            Rect TextL(Rect r, float x0) => new Rect(r.x + x0, r.y, r.width - x0 - bw - W * 0.04f, r.height * 0.5f);
            Rect TextS(Rect r, float x0) => new Rect(r.x + x0, r.y + r.height * 0.5f, r.width - x0 - bw - W * 0.04f, r.height * 0.5f);
            float ix = rowH * 0.9f;

            // ---- 바닥
            if (_shopTab == 0)
            {
                Head("ui.sec_floor");
                {
                    var r = Row();
                    PaperPanel(r, Gold);
                    int cost = S.NextExpandCost, w0 = S.Layout.Width, d0 = S.Layout.Height;
                    DrawIconIn("hud_atmos", new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                    if (cost < 0) GUI.Label(TextL(r, ix), string.Format(T("ui.expand_max"), w0, d0), _label);
                    else
                    {
                        // v6 영업: 넓히면 손님이 더 자주 옴 → 직원 없이는 손이 모자람 (값을 치르기 전에 알려 줌)
                        FitLabel(TextL(r, ix), string.Format(T(S.ShiftMode ? "ui.expand_row_shift" : "ui.expand_row"), w0, d0, S.FloorWidth(S.FloorLevel + 1), S.FloorDepth(S.FloorLevel + 1)), _label);
                        // 영업 모드는 값 옆에 짧은 알림 (첫 줄에 넣었더니 칸에 안 들어가 글자가 12px까지 줄었음 — 2026-11-11 미리보기)
                        FitLabel(TextS(r, ix), $"{cost:N0} {T("ui.coins")}" + (S.ShiftMode ? " · " + T("ui.expand_hint_shift") : ""), _small);
                        if (Button(Btn(r), T("ui.expand"), Orange, S.Coins >= cost) && S.Expand())
                            _c.ShowToastText(string.Format(T("toast.expanded"), S.Layout.Width, S.Layout.Height));
                    }
                }
            }

            // ---- 정원 가꾸기 (C안, 2026-11-05): 빈터 2 → 4 → 6
            if (_shopTab == 1)
            {
                Head("ui.sec_garden");
                {
                    var r = Row();
                    PaperPanel(r, Gold);
                    int cost = S.NextGardenCost;
                    var gtex = _sprites.Furniture("flower_patch");
                    if (gtex != null) { var ib = new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12); float gk = Mathf.Min(ib.width / gtex.width, ib.height / gtex.height);
                        GUI.DrawTexture(new Rect(ib.center.x - gtex.width * gk / 2f, ib.center.y - gtex.height * gk / 2f, gtex.width * gk, gtex.height * gk), gtex); }
                    if (cost < 0) GUI.Label(TextL(r, ix), string.Format(T("ui.garden_max"), S.OpenPlots), _label);
                    else
                    {
                        GUI.Label(TextL(r, ix), S.OpenPlots == 0 ? string.Format(T("ui.garden_none"), S.NextGardenPlots)
                            : string.Format(T("ui.garden_row"), S.OpenPlots, S.NextGardenPlots), _label);
                        GUI.Label(TextS(r, ix), $"{cost:N0} {T("ui.coins")}", _small);
                        if (Button(Btn(r), T("ui.garden_open"), Orange, S.Coins >= cost) && S.UpgradeGarden())
                            _c.ShowToastText(string.Format(T("toast.garden"), S.OpenPlots));
                    }
                }
            }

            // ---- 마을 가꾸기 (2026-11-05, 후반 코인 쓸 곳): 정원 아래 공사터에 건물을 차례로
            if (_shopTab == 4)
            {
                Head("ui.sec_village");
                {
                    var r = Row();
                    PaperPanel(r, Gold);
                    var next = S.NextVillage;
                    var vtex = S.VillageCount == 0 ? null : _sprites.Furniture("v_" + (next ?? S.Config.village.projects[S.VillageCount - 1]).id);
                    if (vtex != null) { var ib = new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12); float vk = Mathf.Min(ib.width / vtex.width, ib.height / vtex.height);
                        GUI.DrawTexture(new Rect(ib.center.x - vtex.width * vk / 2f, ib.center.y - vtex.height * vk / 2f, vtex.width * vk, vtex.height * vk), vtex); }
                    if (next == null) GUI.Label(TextL(r, ix), string.Format(T("ui.village_max"), S.VillageCount), _label);
                    else if (!S.VillageUnlocked) GUI.Label(new Rect(r.x + ix, r.y, r.width - ix - 8, r.height), T("ui.village_locked"), _small);
                    else
                    {
                        GUI.Label(TextL(r, ix), string.Format(T("ui.village_row"), T(next.nameKey), next.atmosphere, S.VillageLevel, S.VillageCount), _label);
                        GUI.Label(TextS(r, ix), $"{next.cost:N0} {T("ui.coins")}", _small);
                        if (Button(Btn(r), T("ui.village_build"), Orange, S.Coins >= next.cost) && S.BuildVillage())
                            _c.ShowToastText(string.Format(T("toast.village"), T(next.nameKey)));
                    }
                }
            }

            // ---- 조리 기구
            if (_shopTab == 2)
            {
                Head("ui.sec_stations");
                foreach (var st in S.Db.Stations)
                {
                    bool machine = S.ShiftMode && st.id == S.Config.shift.machineStation, oven = S.ShiftMode && st.id == S.Config.shift.kitchenStation;
                    if (S.ShiftMode && !machine && !oven) continue;   // v6 영업에 없는 기구(주전자·토핑대)는 안 보임
                    var r = Row();
                    PaperPanel(r);
                    DrawIconIn(st.icon, new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                    int lv = S.StationLevel(st.id);
                    GUI.Label(TextL(r, ix), $"<b>{T(st.nameKey)}</b>" + (lv > 0 ? $"  Lv {lv}" : ""), _label);
                    if (lv <= 0)
                    {
                        GUI.Label(TextS(r, ix), $"{st.price:N0} {T("ui.coins")}", _small);
                        if (Button(Btn(r), T("ui.buy_station"), Orange, S.Coins >= st.price) && S.BuyStation(st.id))
                            _c.ShowToastText(string.Format(T("ui.station_buy"), T(st.nameKey)));
                        continue;
                    }
                    int faster = Mathf.RoundToInt((1f - S.StationCookMultiplier(st.id)) * 100);
                    int bonus = Mathf.RoundToInt(S.Config.stationUpgrade.priceBonusPerLevel * (lv - 1) * 100);
                    int cost = S.StationUpgradeCost(st.id);
                    // v6 영업: 머신 = 값 + 완벽 폭, 오븐 = 값 + 굽는 속도 (칸 수는 영업에 없음)
                    // Lv 1은 '+0% · 0%'로 보여 살 이유가 안 보였음 → 올리면 얻는 것을 보여 줌
                    int upBonus = Mathf.RoundToInt(S.Config.stationUpgrade.priceBonusPerLevel * 100), upFast = Mathf.RoundToInt(S.Config.stationUpgrade.cookSpeedPerLevel * 100);
                    string row = machine && lv == 1 ? string.Format(T("ui.station_row_machine_next"), upBonus)
                               : oven && lv == 1 ? string.Format(T("ui.station_row_oven_next"), upBonus, upFast)
                               : machine ? string.Format(T("ui.station_row_machine"), bonus, Mathf.RoundToInt(S.Shift.PerfectBand * 100))
                               : oven ? string.Format(T("ui.station_row_oven"), bonus, faster)
                               : string.Format(T("ui.station_row"), lv, faster, bonus, S.StationSlots(st.id));
                    FitLabel(TextS(r, ix), row, _small);
                    // 비용은 버튼 위에 (UI v4 미리보기에서 설명 줄이 버튼 밑으로 잘려서, 2026-11-06)
                    if (cost < 0) GUI.Label(Btn(r), T("ui.max_level"), _smallCenter);
                    else if (Button(Btn(r), $"{cost:N0}", Orange, S.Coins >= cost) && S.UpgradeStation(st.id))
                        _c.ShowToastText(string.Format(T("toast.leveled"), T(st.nameKey), S.StationLevel(st.id)));   // 올렸다는 말이 없었음 (2026-11-17 검토)
                }
            }

            // ---- 직원
            if (_shopTab == 3)
            {
                Head("ui.sec_staff");
                foreach (var d in S.Config.staff)
                {
                    var sd = S.ShiftMode ? S.Config.shift.staff.Find(x => x.id == d.id) : null;
                    if (S.ShiftMode && sd == null) continue;   // 영업에 안 나오는 직원(주방 알바)은 안 보임
                    var r = Row();
                    PaperPanel(r);
                    // 영업 직원은 영업에 나오는 그 그림(너구리·수달·여우)으로 — 예전 아이콘(토끼·고양이·요리사)과 달라 누군지 안 이어졌음
                    var staffTex = sd != null ? _sprites.Staff(d.id) : null;
                    var iconBox = new Rect(r.x + 8, r.y + 4, ix - 16, r.height - 8);
                    if (staffTex != null) GUI.DrawTexture(SpriteLibrary.FitBottom(staffTex, iconBox), staffTex);
                    else DrawIconIn(d.icon, new Rect(r.x + 8, r.y + 6, ix - 16, r.height - 12));
                    int lv = S.StaffLevel(d.id);
                    // 1줄 = 이름 + "Lv 1 · 2.5초"(짧게, 줄바꿈 없이 넘치면 글자를 줄임), 2줄 = 하는 일, 값은 버튼에
                    // (2026-11-06 Unity 확인: "Lv 1 · 2.5초마다"가 길어 두 줄로 넘치며 위가 잘렸음)
                    // v6 영업: 빠르기를 사장님 대비 %로 (레벨을 올려도 사장님보다 빨라지지 않음)
                    string lvText = lv <= 0 ? "" : sd != null ? string.Format(T("ui.staff_row_shift"), lv, Mathf.RoundToInt(S.Shift.StaffSpeed(d.id) / S.Shift.OwnerSpeed * 100f))
                                                              : string.Format(T("ui.staff_row"), lv, S.StaffInterval(d.id).ToString("0.0"));
                    string descKey = sd != null ? "staff_desc.shift_" + sd.job : "staff_desc." + d.job;
                    string staffName = T(sd != null && !string.IsNullOrEmpty(sd.nameKey) ? sd.nameKey : d.nameKey);
                    FitLabel(TextL(r, ix), $"<b>{staffName}</b>  " + lvText, _label);
                    if (lv <= 0)
                    {
                        bool locked = !string.IsNullOrEmpty(d.requires) && S.StaffLevel(d.requires) <= 0;
                        string sub = locked ? string.Format(T("ui.staff_requires"), T(S.StaffDefOf(d.requires)?.nameKey)) : T(descKey);   // 잠긴 줄은 조건만 (설명까지 붙이면 칸을 넘침)
                        FitLabel(TextS(r, ix), sub, _small);
                        if (Button(Btn(r), $"{d.hireCost:N0}", Orange, S.CanHire(d)) && S.Hire(d.id))
                            _c.ShowToastText(string.Format(T("toast.hired"), staffName));
                        continue;
                    }
                    int cost = S.StaffUpgradeCost(d.id);
                    FitLabel(TextS(r, ix), T(descKey), _small);
                    if (cost < 0) GUI.Label(Btn(r), T("ui.max_level"), _smallCenter);
                    else if (Button(Btn(r), $"{cost:N0}", Orange, S.Coins >= cost) && S.UpgradeStaff(d.id))
                        _c.ShowToastText(string.Format(T("toast.leveled"), staffName, S.StaffLevel(d.id)));
                }
            }

            // ---- 가구
            if (_shopTab == 5)
            {
                Head("ui.sec_furniture");
                foreach (var f in items)
                {
                    var r = Row();
                    PaperPanel(r);
                    DrawSprite(_sprites.Furniture(IconId(f)), new Rect(r.x + 6, r.y + 6, ix - 12, r.height - 12));
                    int owned = CountOwned(f.id);
                    FitLabel(TextL(r, ix), $"<b>{T(f.nameKey)}</b>  {PriceText(f)}" + (owned > 0 ? $"  ({T("ui.owned")} {owned})" : ""), _label);
                    FitLabel(TextS(r, ix), S.ShiftMode ? DescribeShift(f) : Describe(f), _small);
                    // v4 (마을이 켜져 있으면) 가구는 공방에서 만듦 — 가게 줄은 보여 주되 버튼은 공방으로 (2026-11-07)
                    if (S.TownGuests) { if (Button(Btn(r), T("ui.workshop"), Orange)) { _panel = Panel.Workshop; _scroll = Vector2.zero; } }
                    else if (Button(Btn(r), T("ui.buy"), f.IsPremium ? new Color(0.92f, 0.74f, 0.32f) : Orange, S.CanAfford(f)) && S.Buy(f.id))
                        _c.ShowToastText(string.Format(T("toast.bought"), T(f.nameKey)));   // 산 게 어디로 갔는지 (보관함 → 꾸미기에서 놓음)
                }
            }

            GUI.EndScrollView();
        }

        /// <summary>
        /// 영업 모드 가구 한 줄 설명 (2026-11-13): 예전 설명은 '분위기 +3 · 책 · 숲속'처럼 낱말만 늘어놓아 사면 뭐가 좋은지 알 수 없었음.
        /// 자리가 느는지 / 분위기(= 팁) / 누가 좋아하는지 중 가장 중요한 것 둘까지만.
        /// </summary>
        private string DescribeShift(FurnitureDef f)
        {
            if (f.IsTableSet) return string.Format(T("ui.sdesc_set"), f.chairs.Count);
            if (f.IsTable) return T("ui.sdesc_table");
            string atmos = f.atmosphere > 0 ? string.Format(T("ui.sdesc_atmos"), f.atmosphere) : "";
            if (f.IsSeat) return T(string.IsNullOrEmpty(f.tag) ? "ui.sdesc_seat" : "ui.sdesc_seat_tag");
            string who = !string.IsNullOrEmpty(f.tag) ? string.Format(T("ui.sdesc_tag"), T("tag." + f.tag))
                       : !string.IsNullOrEmpty(f.theme) ? string.Format(T("ui.sdesc_theme"), T("theme." + f.theme)) : "";
            string head = f.IsTabletop ? T("ui.sdesc_top") : "";
            var parts = new List<string>();
            if (head.Length > 0) parts.Add(head);
            if (atmos.Length > 0) parts.Add(atmos);
            if (who.Length > 0 && parts.Count < 2) parts.Add(who);
            return parts.Count > 0 ? string.Join(" · ", parts) : T("ui.decor_kind");
        }

        /// <summary>아이콘 하나를 칸 안에 정수 배율로 가운데 그리기.</summary>
        private void DrawIconIn(string icon, Rect box)
        {
            var tex = _sprites.Icon(icon);
            if (tex == null) return;
            float k = Mathf.Max(1f, Mathf.Floor(Mathf.Min(box.width / tex.width, box.height / tex.height)));
            GUI.DrawTexture(new Rect(Mathf.Round(box.center.x - tex.width * k / 2f), Mathf.Round(box.center.y - tex.height * k / 2f), tex.width * k, tex.height * k), tex);
        }

        /// <summary>가격 글자: 기본 가구는 코인, 상위 가구는 '코인 + 재화 N 도토리'.</summary>
        private string PriceText(FurnitureDef f) =>
            f.IsPremium && S.UsesTokens ? string.Format(T("ui.premium_cost"), CoinCost(f).ToString("N0"), TokenCost(f), T("token." + f.theme)) : CoinCost(f).ToString("N0");

        // 보이는 가구 값 (2026-11-07 전체 확인: 마을이 켜지면 가구는 공방에서 만드는데 꾸미기 줄은 v3 가격(테이블 120)을 보여
        // 공방 값(840)과 달랐음) → 마을이 켜져 있으면 공방 값(코인 × 배수, 상위 재화 × 배수)
        private int CoinCost(FurnitureDef f) => S.TownGuests ? S.CostOf(f).Coins : S.PriceOf(f);     // 운영 모드(v5)는 가게에서 바로 삼 (v3 값)
        private int TokenCost(FurnitureDef f) => S.TownGuests ? S.CostOf(f).Tokens : f.tokenCost;

        // ================================================================== 손님 수첩 (호감도)

        /// <summary>손님 24명: 그림·이름·호감도 단계·하트 막대·좋아하는 것(친구부터)·방문 수. 아직 안 온 손님은 '???'.</summary>
        private int _nbTab;          // 0 = 전체, 1~3 = 숲·바다·레트로
        private string _nbSelected;  // 아래 상세 카드에 보일 손님

        /// <summary>손님 수첩 (UI v4, 2026-11-06): 소문 막대 + 테마 탭 + 4열 카드(호감 배지·하트 막대, 안 온 손님은 실루엣) + 아래 상세 카드.</summary>
        private void DrawNotebook(float W, float H)
        {
            int met = 0;
            foreach (var g in S.Db.Guests) if (S.VisitCount(g.id) > 0) met++;
            var frame = PanelFrame(W, H, $"{T("ui.notebook_title")}   " + string.Format(T("ui.notebook_met"), S.Db.Guests.Count, met));
            // 소문 막대
            int rep = S.Reputation, nextRep = S.ReputationForNextStage;
            var need0 = S.Config.guestStages.heartsNeeded; int st = S.GuestStage;
            int from = st < need0.Count ? need0[st] : 0;
            float ru = nextRep < 0 ? 1f : Mathf.Clamp01((rep - from) / (float)Mathf.Max(1, nextRep - from));
            float y = frame.y;
            var repLabel = string.Format(T(nextRep < 0 ? "ui.reputation_max" : "ui.reputation"), rep, nextRep);
            GUI.Label(new Rect(frame.x, y, frame.width * 0.4f, H * 0.03f), repLabel, _small);
            var track = new Rect(frame.x + frame.width * 0.4f, y + H * 0.01f, frame.width * 0.6f, H * 0.012f);
            Fill(track, new Color(0.84f, 0.77f, 0.66f)); Fill(new Rect(track.x, track.y, track.width * ru, track.height), new Color(0.93f, 0.55f, 0.42f));
            y += H * 0.035f;
            // 테마 탭
            string[] tabs = { "ui.notebook_all", "theme.forest", "theme.ocean", "theme.retro" };
            string[] themes = { null, "forest", "ocean", "retro" };
            float tabW = (frame.width - 3 * 4f) / 4f, tabH = H * 0.038f;
            for (int t = 0; t < 4; t++)
                if (Button(new Rect(frame.x + t * (tabW + 4f), y, tabW, tabH), T(tabs[t]), t == _nbTab ? Orange : WoodLight)) { _nbTab = t; _scroll = Vector2.zero; }
            y += tabH + 6f;

            var guests = new List<GuestDef>();
            foreach (var g in S.Db.Guests) if (themes[_nbTab] == null || g.theme == themes[_nbTab]) guests.Add(g);
            // 친한 순 → 방문한 순 → 원래 순서 (안 온 손님은 뒤)
            guests.Sort((a, b) =>
            {
                int c = S.Hearts(b.id).CompareTo(S.Hearts(a.id));
                return c != 0 ? c : S.VisitCount(b.id).CompareTo(S.VisitCount(a.id));
            });
            if (_nbSelected == null || S.VisitCount(_nbSelected) == 0) { _nbSelected = null; foreach (var g in guests) if (S.VisitCount(g.id) > 0) { _nbSelected = g.id; break; } }

            float detailH = H * 0.16f;
            var grid = new Rect(frame.x, y, frame.width, frame.yMax - y - detailH - 8f);
            const int cols = 4;
            float cw = (grid.width - 20 - (cols - 1) * 6f) / cols, ch = cw * 1.12f;
            int rowsN = (guests.Count + cols - 1) / cols;
            var view = new Rect(0, 0, grid.width - 20, rowsN * (ch + 6f));
            _scroll = GUI.BeginScrollView(grid, _scroll, view);
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i];
                var r = new Rect((i % cols) * (cw + 6f), (i / cols) * (ch + 6f), cw, ch);
                bool seen = S.VisitCount(g.id) > 0;
                int lv = S.AffectionLevel(g.id);
                PaperPanel(r, g.id == _nbSelected ? Gold : lv >= 3 ? new Color(1f, 0.93f, 0.8f) : (Color?)null);
                // 호감 단계 배지 (왼쪽 위)
                if (seen)
                {
                    var badge = new Rect(r.x + 4, r.y + 4, cw * 0.42f, ch * 0.14f);
                    Fill(badge, lv >= 3 ? new Color(0.93f, 0.55f, 0.42f) : lv >= 2 ? new Color(0.45f, 0.65f, 0.45f) : new Color(0.62f, 0.58f, 0.54f));
                    GUI.Label(badge, $"<color=#ffffff>{T("aff.short." + lv)}</color>", _smallCenter);
                }
                var pic = new Rect(r.x + cw * 0.18f, r.y + ch * 0.12f, cw * 0.64f, cw * 0.64f);
                var old = GUI.color;
                if (!seen) GUI.color = new Color(0.2f, 0.15f, 0.12f, 0.55f);   // 안 온 손님은 실루엣
                DrawSprite(_sprites.Guest(g.id), pic);
                GUI.color = old;
                var nameR = new Rect(r.x + 2, pic.yMax, r.width - 4, ch * 0.16f);
                if (!seen)
                {
                    string why = S.IsGuestUnlocked(g) ? "???" : string.Format(T("ui.notebook_locked_short"), S.Config.guestStages.heartsNeeded[Mathf.Clamp(g.unlockStage, 0, S.Config.guestStages.heartsNeeded.Count - 1)]);
                    GUI.Label(nameR, $"<color=#8a7a6a>{why}</color>", _smallCenter);
                    continue;
                }
                GUI.Label(nameR, T(g.nameKey), _smallCenter);
                var bar = new Rect(r.x + 6, nameR.yMax + 2, r.width - 12, ch * 0.05f);
                int need = S.HeartsForNextLevel(g.id);
                int prevNeed = S.Config.affection.levelHearts[Mathf.Clamp(lv - 1, 0, S.Config.affection.levelHearts.Count - 1)];
                float p = need < 0 ? 1f : Mathf.Clamp01((S.Hearts(g.id) - prevNeed) / (float)Mathf.Max(1, need - prevNeed));
                Fill(bar, new Color(0.86f, 0.80f, 0.72f)); Fill(new Rect(bar.x, bar.y, bar.width * p, bar.height), new Color(0.89f, 0.34f, 0.30f));
                if (S.HasUnreadStory(g.id)) Fill(new Rect(r.xMax - cw * 0.16f, r.y + 4, cw * 0.12f, cw * 0.12f), new Color(0.89f, 0.30f, 0.27f));   // 안 읽은 글
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { _nbSelected = g.id; Event.current.Use(); }
            }
            GUI.EndScrollView();

            // 아래 상세 카드: 고른 손님
            var d = new Rect(frame.x, frame.yMax - detailH, frame.width, detailH);
            PaperPanel(d, new Color(1f, 0.97f, 0.9f));
            var sel = _nbSelected != null ? S.Db.Guests.Find(x => x.id == _nbSelected) : null;
            if (sel == null) { GUI.Label(new Rect(d.x + 12, d.y, d.width - 24, d.height), T("ui.notebook_unknown"), _small); return; }
            int slv = S.AffectionLevel(sel.id);
            var big = new Rect(d.x + 8, d.y + 8, d.height - 16, d.height - 16);
            DrawSprite(_sprites.Guest(sel.id), big);
            // 오른쪽: [이야기]·[편지] (친구·단짝이 되면 열림, 안 읽었으면 주황) — 2026-11-06
            float sbw = W * 0.2f, sbh = d.height * 0.36f;
            var sb1 = new Rect(d.xMax - sbw - 8, d.y + d.height * 0.1f, sbw, sbh);
            var sb2 = new Rect(sb1.x, sb1.yMax + d.height * 0.08f, sbw, sbh);
            foreach (var (rect, lvS, key) in new[] { (sb1, GameSession.StoryFriend, "ui.story"), (sb2, GameSession.StoryBestie, "ui.letter") })
            {
                bool open = S.HasStory(sel.id, lvS);
                string label = open ? T(key) : T(lvS == GameSession.StoryFriend ? "ui.story_locked" : "ui.letter_locked");
                if (Button(rect, label, open && !S.IsStoryRead(sel.id, lvS) ? Orange : WoodLight, open))
                { _storyGuest = sel.id; _storyLevel = lvS; S.MarkStoryRead(sel.id, lvS); _panel = Panel.Story; }
            }
            float tx = big.xMax + 10, tw = sb1.x - tx - 10, lh = (d.height - 12) / 3f;   // 3줄 (한마디는 이야기·말풍선으로, 2026-11-06)
            // 줄마다 칸 폭에 맞춰 글자를 줄임 (2026-11-06 미리보기: 하트 줄이 오른쪽 [이야기] 버튼과 겹쳤음)
            int hh = S.Hearts(sel.id), hn = S.HeartsForNextLevel(sel.id);
            string hearts = hn < 0 ? string.Format(T("ui.hearts_max"), hh) : string.Format(T("ui.hearts_progress"), hh, hn);
            FitLabel(new Rect(tx, d.y + 6, tw, lh), $"<b>{T(sel.nameKey)}</b>  {T("aff.short." + slv)} · {hearts}", _label);
            string likes = slv >= 2 ? string.Format(T("ui.notebook_likes"), T("tag." + sel.favorite)) : T("ui.notebook_likes_unknown");
            FitLabel(new Rect(tx, d.y + 6 + lh, tw, lh), $"{likes} · {T("theme." + sel.theme)}", _small);
            FitLabel(new Rect(tx, d.y + 6 + lh * 2, tw, lh), string.Format(T("ui.notebook_visits"), S.VisitCount(sel.id))
                + (S.HasPhoto(sel.id) ? $" · {T("ui.notebook_photo")}" : ""), _small);
        }

        /// <summary>'친구 · ♥ 7/20' 같은 호감도 한 줄.</summary>
        private string AffectionLine(string guestId)
        {
            int lv = S.AffectionLevel(guestId), h = S.Hearts(guestId), need = S.HeartsForNextLevel(guestId);
            string hearts = need < 0 ? string.Format(T("ui.hearts_max"), h) : string.Format(T("ui.hearts_progress"), h, need);
            return string.Format(T("ui.guest_line"), T("aff." + lv), hearts);
        }

        /// <summary>친구부터 하는 한마디: 2단계 = 좋아하는 소품 힌트(직접), 3단계 = 테마 힌트(비유). 없으면 null.</summary>
        private string GuestTalk(string guestId)
        {
            int lv = S.AffectionLevel(guestId);
            if (lv < 2) return null;
            string key = lv >= 3 ? $"hint.{guestId}.theme.metaphor" : $"hint.{guestId}.prop.direct";
            return S.Db.Texts.Has(key) ? T(key) : null;
        }

        private int CountOwned(string id)
        {
            int n = CountInInventory(id);
            foreach (var kv in S.Layout.Furniture) if (kv.Value == id && !S.Layout.IsSetChair(kv.Key)) n++;
            foreach (var kv in S.Home.Furniture) if (kv.Value == id && !S.Home.IsSetChair(kv.Key)) n++;
            // 긴 테이블의 둘째 칸은 세지 않음 (2026-11-17 코드 검토: 처음부터 '테이블 (보유 2)'로 보였음)
            foreach (var t in S.Layout.Tables) if (!S.Layout.IsSetExtraTable(t) && (S.Layout.TableIdAt(t) ?? S.TableId) == id) n++;
            foreach (var t in S.Home.Tables) if (!S.Home.IsSetExtraTable(t) && (S.Home.TableIdAt(t) ?? S.TableId) == id) n++;
            return n;
        }

        private void DrawDebug(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.debug"));
            float lh = H * 0.05f;
            float y = body.y;
            float bw = body.width / 3f - 6;

            GUI.Label(new Rect(body.x, y, body.width, lh * 0.8f), $"{T("ui.speed")}: ×{_c.Time.Speed:0}", _label); y += lh * 0.8f;
            float[] speeds = { 1f, 3f, 8f };
            for (int i = 0; i < 3; i++)
            {
                if (Button(new Rect(body.x + i * (bw + 6), y, bw, lh), "×" + speeds[i], Brown))
                    _c.Time.Speed = speeds[i];
            }
            y += lh * 1.3f;

            if (Button(new Rect(body.x, y, bw, lh), T("ui.add_coins"), Brown)) S.DebugAddCoins(1000);
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_guest"), Brown)) S.DebugSpawnGuest();
            if (Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.reset"), new Color(0.75f, 0.30f, 0.25f)))
            { _c.ResetSave(); ClearSelection(); _panel = Panel.None; }
            y += lh * 1.5f;

            // 호감도·재화 시험용 (v3-M3)
            // 영업 모드: 예전 버튼은 '카페에 있는 손님'(v3 방문)에게 줘서 아무 일도 없었음 → 열린 손님 모두에게 나눠 소문 +200쯤 (새 메뉴·모자·가구 묶음 확인용)
            if (S.ShiftMode)
            {
                if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_rep"), Brown))
                {
                    var open = S.Db.Guests.FindAll(S.IsGuestUnlocked);
                    foreach (var g in open) S.DebugAddHearts(g.id, Mathf.Max(1, 200 / Mathf.Max(1, open.Count)));
                }
            }
            else if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_hearts"), Brown))
                foreach (var v in S.Visits) S.DebugAddHearts(v.Guest.id, 5);
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_tokens"), Brown))
                foreach (var th in new[] { "forest", "ocean", "retro" }) S.DebugAddTokens(th, 10);
            // 오프라인 수익 시험 (주방 알바가 있어야 0보다 큼) — 창을 닫고 오프라인 팝업을 띄움
            if (Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.debug_offline"), Brown))
            { _c.SimulateOffline(3600); _panel = Panel.None; }
            y += lh * 1.2f;

            // 하우징 시험 (v3-M5): 집에서 단짝 방문 바로 (단짝이 없으면 아무 일 없음 → 하트 버튼으로 먼저)
            if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_visit"), Brown))
            { S.SetEditSpace(CafeSpace.Home); S.DebugHomeVisit(); _panel = Panel.None; }
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_grow"), Brown)) { S.DebugGrowCrops(); S.DebugGrowTownBeds(); }   // 텃밭·마을 밭 시험
            if (S.TownEnabled && Button(new Rect(body.x + (bw + 6) * 2, y, bw, lh), T("ui.debug_town_stage"), Brown))   // 마을 넓히기 시험 (2026-11-07)
            { if (S.DebugNextTownStage()) { GoTown(true); _panel = Panel.None; } }
            y += lh * 1.2f;
            // 운영 모드(v3) ↔ 마을 모드(v4) 비교 (2026-11-08)
            if (Button(new Rect(body.x, y, body.width, lh), T(S.TownGuests ? "ui.debug_mode_ops" : "ui.debug_mode_town"), new Color(0.55f, 0.40f, 0.65f)))
            { bool ops = _c.ToggleOpsMode(); GoTown(false); ClearSelection(); _panel = Panel.None; }
            y += lh * 1.2f;
            // v6 마을 속 카페 켜기/끄기 (2026-11-09) — 바닥 크기가 바뀌어서 다시 시작해야 적용
            if (S.ShiftMode && Button(new Rect(body.x, y, body.width, lh), T(S.CafeV6 ? "ui.debug_cafe_v6_off" : "ui.debug_cafe_v6_on"), new Color(0.45f, 0.6f, 0.45f)))
            { _c.ToggleCafeV6(); _c.ShowToast("ui.debug_cafe_v6_restart"); }
            y += lh * 1.2f;
            // 빠른 상태 (2026-11-06): 처음부터 몇 시간 하지 않고 중반·후반 화면을 바로 확인
            if (Button(new Rect(body.x, y, bw, lh), T("ui.debug_mid"), new Color(0.35f, 0.5f, 0.65f)))
            { S.DebugPreset(1); ClearSelection(); _panel = Panel.None; }
            if (Button(new Rect(body.x + bw + 6, y, bw, lh), T("ui.debug_late"), new Color(0.35f, 0.5f, 0.65f)))
            { S.DebugPreset(2); ClearSelection(); _panel = Panel.None; }
            y += lh * 1.5f;

            if (Button(new Rect(body.x, y, body.width, lh), T("ui.copy_metrics"), new Color(0.30f, 0.50f, 0.40f)))
                CopyMetrics();
            y += lh * 1.5f;

            var m = S.Metrics;
            string F(double sec) => GameController.FormatTime(sec);
            var sb = new StringBuilder(string.Format(T("ui.metrics_view"), F(S.PlaySeconds), F(m.firstServeAt), F(m.firstPurchaseAt),
                m.guestsServed, m.fastServes, m.coinsEarned, m.itemsBought, m.furniturePlaced, m.furnitureMoves));
            GUI.Label(new Rect(body.x, y, body.width, body.yMax - y), sb.ToString(), _small);
        }

        /// <summary>플레이테스트용: 지표 한 줄을 클립보드에 복사하고 persistentDataPath/playtest_log.txt에도 남긴다.</summary>
        private void CopyMetrics()
        {
            var m = S.Metrics;
            string Min(double sec) => sec < 0 ? "-" : (sec / 60.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string line = string.Format(T("ui.metrics_copy_format"), Min(S.PlaySeconds), Min(m.firstServeAt), Min(m.firstPurchaseAt),
                m.guestsServed, m.fastServes, m.coinsEarned, m.itemsBought, m.furniturePlaced, m.furnitureMoves,
                m.heartsEarned, m.tokensEarned, Min(m.firstFriendAt), Min(m.firstRecipeAt), Min(m.firstPremiumAt), m.dishesCleared, m.rushes);
            // v6: 이번에 켠 뒤로 한 영업 판들 (판마다 한 줄)을 클립보드에만 덧붙임 — 파일에는 판이 끝날 때 이미 한 줄씩 들어감
            GUIUtility.systemCopyBuffer = line + RecentShiftLines();
            try
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, "playtest_log.txt");
                System.IO.File.AppendAllText(path, System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + line + "\n");
                Debug.Log("[지표] " + line + "  → " + path);
            }
            catch (System.Exception e) { Debug.LogWarning("[지표] 파일 저장 실패: " + e.Message); }
            _c.ShowToast("ui.metrics_copied");
        }

        // ================================================================== 원두 가게 · 재료 창고 (2026-11-06, 지도 시설)

        private void DrawRoastery(float W, float H)
        {
            var body = PanelFrame(W, H, $"{T("ui.roastery_title")}   ({T("ui.coins")} {S.Coins:N0})");
            var cfg = S.Config.beans;
            float rowH = H * 0.07f, y = body.y + 8;
            string Grade(int g) => g < cfg.gradeNameKeys.Count ? T(cfg.gradeNameKeys[g]) : g.ToString();
            int pct = Mathf.RoundToInt(cfg.priceBonusPerGrade * 100 * S.BeanGrade);
            var r = new Rect(body.x, y, body.width, rowH); PaperPanel(r, Gold);
            DrawIconIn("menu_coffee", new Rect(r.x + 8, r.y + 6, rowH - 12, rowH - 12));
            GUI.Label(new Rect(r.x + rowH + 4, r.y, r.width - rowH - 8, r.height), string.Format(T("ui.bean_now"), Grade(S.BeanGrade), pct), _label);
            y += rowH + 8;
            // 등급 칸 (지금까지 = 금색)
            float cw = (body.width - 8 * S.MaxBeanGrade) / (S.MaxBeanGrade + 1);
            for (int g = 0; g <= S.MaxBeanGrade; g++)
            {
                var c = new Rect(body.x + g * (cw + 8), y, cw, rowH * 0.9f);
                PaperPanel(c, g <= S.BeanGrade ? Gold : new Color(0.8f, 0.78f, 0.74f));
                GUI.Label(c, $"<b>{g}</b>", _labelCenter);   // 칸엔 숫자만 (이름 6개는 칸이 좁아 글자가 너무 작아졌음 — 이름은 위·아래 줄에)
            }
            y += rowH + 8;
            var nr = new Rect(body.x, y, body.width, rowH); PaperPanel(nr);
            if (S.NextBeanCost < 0) GUI.Label(new Rect(nr.x + 12, nr.y, nr.width - 24, nr.height), T("ui.bean_max"), _label);
            else
            {
                int tk = S.NextBeanTokens;
                string cost = tk > 0 ? string.Format(T("ui.premium_cost"), S.NextBeanCost.ToString("N0"), tk, T("token." + cfg.tokenTheme)) : $"{S.NextBeanCost:N0} {T("ui.coins")}";
                GUI.Label(new Rect(nr.x + 12, nr.y, nr.width * 0.65f, nr.height * 0.5f), string.Format(T("ui.bean_next"), Grade(S.BeanGrade + 1), Mathf.RoundToInt(cfg.priceBonusPerGrade * 100 * (S.BeanGrade + 1))), _label);
                GUI.Label(new Rect(nr.x + 12, nr.y + nr.height * 0.5f, nr.width * 0.65f, nr.height * 0.5f), cost, _small);
                var bb = new Rect(nr.xMax - W * 0.25f, nr.y + nr.height * 0.15f, W * 0.22f, nr.height * 0.7f);
                if (Button(bb, T("ui.bean_up"), Orange, S.CanUpgradeBeans) && S.UpgradeBeans())
                    _c.ShowToastText(string.Format(T("toast.bean_up"), Grade(S.BeanGrade)));
            }
        }

        private void DrawFarm(float W, float H)
        {
            var body = PanelFrame(W, H, T("ui.farm_title"));
            float rowH = H * 0.065f, y = body.y + 8;
            bool any = false;
            foreach (var ing in S.Config.garden.ingredients)
            {
                int n = S.Ingredient(ing.id);
                var r = new Rect(body.x, y, body.width, rowH); PaperPanel(r, n > 0 ? Gold : new Color(0.85f, 0.83f, 0.78f));
                DrawIconIn(ing.icon, new Rect(r.x + 8, r.y + 6, rowH - 12, rowH - 12));
                var menus = new List<string>();
                foreach (var mid in ing.menus) { var md = S.Db.Menus.Find(x => x.id == mid); if (md != null) menus.Add(T(md.nameKey)); }
                GUI.Label(new Rect(r.x + rowH + 4, r.y, r.width - rowH - 8, r.height * 0.5f), string.Format(T("ui.farm_stock"), T(ing.nameKey), n), _label);
                GUI.Label(new Rect(r.x + rowH + 4, r.y + r.height * 0.5f, r.width - rowH - 8, r.height * 0.5f), string.Format(T("ui.farm_menus"), T(ing.nameKey), string.Join(", ", menus)), _small);
                y += rowH + 6; any |= n > 0;
            }
            if (!any) { GUI.Label(new Rect(body.x + 8, y, body.width - 16, rowH), T("ui.farm_empty"), _small); y += rowH; }
            var go = new Rect(body.center.x - W * 0.2f, y + 12, W * 0.4f, H * 0.05f);
            if (Button(go, T("ui.farm_go"), Orange)) { _panel = Panel.None; _room.ScrollToGarden(); }
        }

        // ================================================================== 손님 이야기 (2026-11-06)
        private string _storyGuest;
        private GUIStyle _storyStyle;
        private int _storyLevel;

        private void DrawStory(float W, float H)
        {
            var g = S.Db.Guests.Find(x => x.id == _storyGuest);
            if (g == null) { _panel = Panel.Notebook; return; }
            bool letter = _storyLevel >= GameSession.StoryBestie;
            var body = PanelFrame(W, H, string.Format(T(letter ? "ui.letter_title" : "ui.story_title"), T(g.nameKey)));
            // 위: 손님 큰 그림 (편지는 종이 위에 손님이 앉은 모습)
            float pic = Mathf.Min(body.width * 0.42f, body.height * 0.3f);
            DrawSprite(_sprites.Guest(g.id), new Rect(body.center.x - pic / 2f, body.y + 6, pic, pic));
            // 가운데: 글 (편지는 크림색 편지지, 이야기는 종이)
            if (_storyStyle == null || _storyStyle.fontSize != _label.fontSize) _storyStyle = new GUIStyle(_label) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            var content = new GUIContent(T($"story.{g.id}.{_storyLevel}"));
            float maxH = body.height - pic - 20 - H * 0.08f, textW = body.width - 12 - 40;
            float paperH = Mathf.Min(maxH, _storyStyle.CalcHeight(content, textW) + 40);   // 글 길이에 맞춤 (짧은 글에 빈 종이가 길었음)
            var paper = new Rect(body.x + 6, body.y + pic + 20, body.width - 12, paperH);
            PaperPanel(paper, letter ? new Color(1f, 0.95f, 0.86f) : (Color?)null);
            GUI.Label(new Rect(paper.x + 20, paper.y + 18, textW, paper.height - 36), content, _storyStyle);
            if (Button(new Rect(body.center.x - W * 0.18f, paper.yMax + H * 0.02f, W * 0.36f, H * 0.05f), T("ui.story_back"), WoodLight))   // 종이 바로 아래
            { _panel = Panel.Notebook; _nbSelected = g.id; }
        }
    }
}

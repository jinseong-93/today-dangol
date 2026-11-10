using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 화면 맨 아래 가구 바 + 정보 줄. 가구 종류별 칸(보유 ×N / 가격). 칸을 누르면 정보 줄에 설명,
    /// 보유가 있으면 바닥을 눌러 놓고, 없으면 [구매] 후 놓는다. 놓인 것을 고르면 [회수]/[취소].
    /// </summary>
    public partial class GameGui
    {
        private int _selectedInventory = -1;   // 놓으려고 고른 보관함 칸
        private string _barFocusId;            // 바에서 고른 가구 종류
        private int _barPage;
        private float _tallestFurnitureForBar = -1f;

        /// <summary>고른 게 있거나(가구·빈터·바 칸) 꾸미기·집·처음 시작이면 정보 카드를 띄움 (2026-11-05: 늘 있던 정보 줄 → 필요할 때만 카드).</summary>
        /// 처음 시작(아무것도 안 산 때)은 빼고 처음 안내 화살표에 맡김 (2026-11-06 Unity 확인: 빈 카드 한 줄이 화살표와 겹치고 안내가 둘로 갈렸음).
        private bool HasInfoCard => _selectedCell.HasValue || _selectedPlot >= 0 || _barFocusId != null || _decorate || IsHome;

        private void DrawFurnitureBar(float W, float H, Rect card, float barY, bool showBar, bool modal)
        {
            float pad = W * 0.03f;
            if (!showBar && _barFocusId != null) { _barFocusId = null; _selectedInventory = -1; }   // 꾸미기를 나가면 바 고른 것 풀기

            // 같은 종류를 하나 놓은 뒤에도 더 있으면 계속 놓기
            if (_barFocusId != null && _selectedInventory < 0 && !_selectedCell.HasValue && _selectedPlot < 0)
                _selectedInventory = S.Inventory.IndexOf(_barFocusId);

            // ---- 정보 카드 (방 위에 겹쳐 뜸)
            if (HasInfoCard) DrawInfoCard(W, H, card, modal);
            if (!showBar) return;
            float y = barY;
            DrawBarRow(W, H, y, pad, modal);
        }

        private void DrawInfoCard(float W, float H, Rect info, bool modal)
        {
            PaperPanel(info);
            float bw = W * 0.2f, bh = Mathf.Min(info.height - 10, H * 0.036f);
            var b2 = new Rect(info.xMax - bw - 6, info.center.y - bh / 2f, bw, bh);
            var b1 = new Rect(b2.x - bw - 6, b2.y, bw, bh);
            var text = new Rect(info.x + 10, info.y, b1.x - info.x - 14, info.height);

            FurnitureDef selDef = _selectedCell.HasValue ? S.ItemAt(_selectedCell.Value) : null;
            var plotDef = _selectedPlot >= 0 ? S.Db.GetFurniture(S.GardenAt(_selectedPlot)) : null;
            if (plotDef != null)   // 정원 빈터에 놓인 정원 가구 (C안): 회수 / 다른 빈터를 누르면 옮김
            {
                int pl = _selectedPlot, lv = S.PlotLevel(pl), upC = S.PlotUpgradeCoins(pl);
                string themeKey = string.IsNullOrEmpty(plotDef.theme) ? "" : T("theme." + plotDef.theme);
                string lvLine = upC < 0 ? string.Format(T("ui.plot_max"), lv)
                    : string.Format(T("ui.plot_level"), lv) + " · " + string.Format(T("ui.plot_cost"), upC.ToString("N0"), S.PlotUpgradeTokens(pl), T("token." + S.PlotTokenTheme(pl)));
                if (!string.IsNullOrEmpty(plotDef.theme))
                    lvLine += " · " + string.Format(T("ui.plot_gift"), themeKey, Mathf.RoundToInt(S.GardenGiftChance(plotDef.theme) * 100));
                string first = $"<b>{T(plotDef.nameKey)}</b>  {Describe(plotDef)}";
                if (plotDef.IsCrop)   // 텃밭: 상태 + 보관 재료
                {
                    string seed = plotDef.seedTokens ? $"{T("token." + plotDef.theme)} {plotDef.seedCost}" : $"{plotDef.seedCost} {T("ui.coins")}";
                    first = $"<b>{T(plotDef.nameKey)}</b>  " + (S.IsRipe(pl) ? T("ui.crop_ripe")
                        : S.IsPlanted(pl) ? string.Format(T("ui.crop_growing"), FormatSeconds(S.CropRemaining(pl)))
                        : string.Format(T("ui.crop_empty"), seed));
                    var ing = S.Config.garden.ingredients.Find(x => x.id == plotDef.crop);
                    if (ing != null)
                        first += "  ·  " + string.Format(T("ui.crop_stock"), T(ing.nameKey), S.Ingredient(ing.id),
                            string.Join(", ", ing.menus.ConvertAll(m => T(S.Db.Menus.Find(md => md.id == m)?.nameKey ?? m))));
                }
                ScrollLabel(text, $"{first}\n{lvLine}");
                if (plotDef.IsCrop && S.IsRipe(pl))
                {
                    if (Button(b1, T("ui.harvest"), Orange, !modal)) { int n = S.Harvest(pl); _room?.PlayFxAtPlot(pl, "sparkle"); _c.ShowToastText(string.Format(T("toast.harvest"), T("ing." + plotDef.crop), n)); }
                }
                else if (plotDef.IsCrop && !S.IsPlanted(pl))
                {
                    if (Button(b1, T("ui.plant"), Orange, !modal && S.CanPlant(pl)) && S.Plant(pl)) _room?.PlayFxAtPlot(pl, "poof");
                }
                else if (upC >= 0 && Button(b1, T("ui.plot_up"), Orange, !modal && S.CanUpgradePlot(pl)) && S.UpgradePlot(pl) && FxPlot(pl, "sparkle"))
                    _c.ShowToastText(string.Format(T("toast.plot_up"), S.PlotLevel(pl)));
                if (Button(b2, T("ui.recall"), Wood, !modal)) { S.RecallGarden(pl); _selectedPlot = -1; }
            }
            else if (selDef != null)
            {
                ScrollLabel(text, $"<b>{T(selDef.nameKey)}</b>  {Describe(selDef)}\n{T("ui.drag_hint")}");
                bool locked = S.IsLocked(_selectedCell.Value);
                // 바닥 가구는 [회수]가 가구 옆에 뜸 (DrawItemActions) — 벽 장식·테이블 소품만 여기서
                if (!HasItemActions && Button(b1, T("ui.recall"), Wood, !modal && !locked)) { S.Recall(_selectedCell.Value); _selectedCell = null; }
                if (Button(b2, T("ui.cancel"), Gray, !modal)) _selectedCell = null;
            }
            else if (_barFocusId != null && S.Db.GetFurniture(_barFocusId) is FurnitureDef fd)
            {
                int spare = CountInInventory(fd.id);
                string line = $"<b>{T(fd.nameKey)}</b>  {Describe(fd)}\n" +
                              (spare > 0 ? string.Format(T("ui.bar_place"), spare) : $"{PriceText(fd)} {(fd.IsPremium && S.UsesTokens ? "" : T("ui.coins"))}");
                ScrollLabel(text, line);
                // v4(마을 켜짐): 가구는 공방에서 만듦 — 꾸미기 줄에서 바로 사면 공방을 건너뜀 (2026-11-07 Unity 확인)
                if (spare == 0 && S.TownGuests)
                {
                    if (Button(b1, T("ui.workshop"), Orange, !modal)) { _panel = Panel.Workshop; _scroll = Vector2.zero; }
                }
                else if (spare == 0 && Button(b1, T("ui.buy"), Orange, !modal && S.CanAfford(fd)))
                {
                    if (S.Buy(fd.id)) _selectedInventory = S.Inventory.IndexOf(fd.id);
                }
                // 되팔기 (2026-11-08): 보관함에 있는 것만 — 놓인 걸 팔려면 [회수] 먼저
                else if (spare > 0 && Button(b1, string.Format(T("ui.sell_furniture"), S.SellPrice(fd).ToString("N0")), Wood, !modal))
                {
                    int got = S.SellPrice(fd);
                    if (S.SellFromInventory(fd.id))
                    {
                        _c.ShowToastText(string.Format(T("toast.furniture_sold"), T(fd.nameKey), got.ToString("N0")));
                        _selectedInventory = S.Inventory.IndexOf(fd.id);
                    }
                }
                if (Button(b2, T("ui.cancel"), Gray, !modal)) ClearSelection();
            }
            else
            {
                // 처음엔 사용법, 무언가 산 뒤로는 지금 분위기 효과(손님 간격·팁)
                string idle = IsHome ? $"<b>{string.Format(T("ui.cozy_chip"), S.Coziness)}</b>  " +
                                       string.Format(T("ui.cozy_effect"), S.OfflineBonusHours.ToString("0.0")) + "  ·  " + T("ui.home_tip")
                    : _decorate ? (S.Metrics.itemsBought == 0 ? T("ui.bar_tip") : T("ui.decorate_tip"))
                    : S.Metrics.itemsBought == 0 ? T("ui.decorate_hint")
                    : $"<b>{string.Format(T("ui.atmosphere_chip"), S.Atmosphere)}</b>  " +
                      string.Format(T("ui.atmos_effect"), S.ArrivalInterval.ToString("0.0"), Mathf.RoundToInt(S.AtmosphereTip * 100));
                ScrollLabel(new Rect(info.x + 10, info.y, info.width - 20, info.height), idle);
            }
        }

        private void DrawBarRow(float W, float H, float y, float pad, bool modal)
        {
            // ---- 칸 줄 (화살표로 넘김) — 꾸미기·집에서만 (2026-11-05)
            var items = S.ShopFurniture;   // v6 카페는 그림에 안 보이는 벽 장식·정원 가구를 뺌
            float barH = H * BarH;
            var bar = new Rect(pad, y, W - pad * 2, barH);
            Mark("bar", bar);
            WoodPanel(bar);
            float arrowW = W * 0.075f;
            float wk = 5 * PixelSkin.Scale;   // 나무 테두리 두께만큼 안쪽
            int perPage = 5;
            int pages = Mathf.Max(1, (items.Count + perPage - 1) / perPage);
            _barPage = Mathf.Clamp(_barPage, 0, pages - 1);
            if (Button(new Rect(bar.x + wk, bar.y + wk, arrowW - wk, barH - wk * 2), "◀", WoodLight, !modal && _barPage > 0)) _barPage--;
            if (Button(new Rect(bar.xMax - arrowW, bar.y + wk, arrowW - wk, barH - wk * 2), "▶", WoodLight, !modal && _barPage < pages - 1)) _barPage++;

            float slotW = (bar.width - arrowW * 2) / perPage;
            for (int k = 0; k < perPage; k++)
            {
                int i = _barPage * perPage + k;
                if (i >= items.Count) break;
                var f = items[i];
                var slot = new Rect(bar.x + arrowW + k * slotW + 4, bar.y + wk, slotW - 8, barH - wk * 2);
                bool focused = _barFocusId == f.id;
                int spare = CountInInventory(f.id);
                PaperPanel(slot, focused ? Gold : (Color?)null);

                var icon = new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height * 0.78f);
                // 모든 칸을 같은 배율로 (가장 키 큰 가구 기준) → 가구끼리 크기 비교가 됨
                float iconScale = Mathf.Max(1f, icon.height / TallestForBar());
                DrawSprite(_sprites.Furniture(IconId(f)), icon, 1f, null, iconScale);
                string badge = spare > 0 ? $"×{spare}" : $"{CoinCost(f):N0}";
                GUI.Label(new Rect(slot.x, slot.yMax - slot.height * 0.3f, slot.width, slot.height * 0.3f), badge, _smallCenter);
                // 상위 가구: 왼쪽 위에 재화 아이콘 + 개수
                if (f.IsPremium && spare == 0 && S.UsesTokens)
                {
                    var tok = _sprites.Icon("token_" + f.theme);
                    float ts = slot.height * 0.26f;
                    if (tok != null) GUI.DrawTexture(new Rect(slot.x + 3, slot.y + 3, ts, ts), tok);
                    GUI.Label(new Rect(slot.x + ts + 3, slot.y + 1, slot.width - ts - 4, ts + 2), TokenCost(f).ToString(), _small);
                }

                if (!modal && GUI.Button(slot, GUIContent.none, GUIStyle.none))
                {
                    bool was = focused;
                    ClearSelection();
                    if (!was)
                    {
                        _barFocusId = f.id;
                        _selectedInventory = S.Inventory.IndexOf(f.id);   // 보유가 없으면 -1 → 정보 줄에서 구매
                    }
                }
            }
        }

        // ---- 정보 줄 글자 넘기기 (2026-11-04, "가구 설명이 잘려 안 보임")
        private string _scrollText;
        private float _scrollX, _scrollLastTouch, _scrollDir = 1f, _scrollPauseUntil;
        private GUIStyle _scrollStyle, _wrapStyle;

        /// <summary>
        /// 칸보다 긴 글은 잘라서 보여 주고 옆으로 넘김: 휠·끌기로 직접, 가만히 두면 천천히 흘렀다가 끝에서 잠깐 쉬고 돌아옴.
        /// 줄바꿈(\n)이 있으면 줄마다 같은 만큼 넘어감.
        /// </summary>
        private void ScrollLabel(Rect r, string text)
        {
            if (_scrollStyle == null || _scrollStyle.fontSize != _small.fontSize)
                _scrollStyle = new GUIStyle(_small) { wordWrap = false, clipping = TextClipping.Overflow };
            if (text != _scrollText) { _scrollText = text; _scrollX = 0f; _scrollDir = 1f; _scrollPauseUntil = Time.unscaledTime + 1.5f; }
            float w = _scrollStyle.CalcSize(new GUIContent(text)).x;
            float max = Mathf.Max(0f, w - r.width + 8f);
            if (max <= 0f) { GUI.Label(r, text, _scrollStyle); return; }
            // 줄을 바꿔서 칸 안에 들어가면 흐르게 하지 않고 줄바꿈 (2026-11-06 Unity 확인: 가구 설명이 흐르며 잘려 읽기 어려웠음)
            if (_wrapStyle == null || _wrapStyle.fontSize != _small.fontSize)
                _wrapStyle = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };
            if (_wrapStyle.CalcHeight(new GUIContent(text), r.width) <= r.height) { GUI.Label(r, text, _wrapStyle); return; }

            var e = Event.current;
            if (r.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel)
                {
                    _scrollX += (Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y) * 12f;
                    _scrollLastTouch = Time.unscaledTime; e.Use();
                }
                else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == 0)
                {
                    _scrollX -= e.delta.x;
                    _scrollLastTouch = Time.unscaledTime; e.Use();
                }
            }
            // 손대지 않은 지 2초가 지나면 천천히 흐름 (끝에서 1초 쉬고 되돌아감)
            if (e.type == EventType.Repaint && Time.unscaledTime - _scrollLastTouch > 2f && Time.unscaledTime > _scrollPauseUntil)
            {
                _scrollX += _scrollDir * 40f * Time.unscaledDeltaTime;
                if (_scrollX >= max || _scrollX <= 0f) { _scrollDir = -_scrollDir; _scrollPauseUntil = Time.unscaledTime + 1f; }
            }
            _scrollX = Mathf.Clamp(_scrollX, 0f, max);

            GUI.BeginGroup(r);
            GUI.Label(new Rect(-_scrollX, 0f, w + 8f, r.height), text, _scrollStyle);
            GUI.EndGroup();
            // 더 있다는 표시: 잘린 쪽 끝에 작은 삼각형
            var arrow = new GUIStyle(_smallCenter) { wordWrap = false };
            if (_scrollX < max - 1f) GUI.Label(new Rect(r.xMax - 14f, r.y, 14f, r.height), "▶", arrow);
            if (_scrollX > 1f) GUI.Label(new Rect(r.x - 12f, r.y, 12f, r.height), "◀", arrow);
        }

        /// <summary>가구 설명 한 줄: 테이블·좌석은 역할, 장식은 소품 태그·테마.</summary>
        private static string FormatSeconds(float sec)
        {
            int t = Mathf.CeilToInt(Mathf.Max(0f, sec));
            return $"{t / 60}:{t % 60:00}";
        }

        private string Describe(FurnitureDef f)
        {
            string atmos = f.atmosphere > 0 ? string.Format(T("ui.atmosphere_kind"), f.atmosphere) : "";
            if (f.IsTableSet) return string.Format(T("ui.tableset_kind"), f.chairs.Count);
            if (f.IsTable) return T("ui.table_kind");
            if (f.IsWall || f.IsTabletop || f.IsGarden)   // 벽 장식·테이블 소품 (v3-M5), 정원 가구 (C안), 재배 밭
            {
                var p = new List<string> { T(f.IsWall ? "ui.wall_kind" : f.IsCrop ? "ui.crop_kind" : f.IsGarden ? "ui.garden_kind" : "ui.tabletop_kind") };
                if (atmos.Length > 0) p.Add(atmos);
                if (!string.IsNullOrEmpty(f.tag)) p.Add(T("tag." + f.tag));
                if (!string.IsNullOrEmpty(f.theme)) p.Add(T("theme." + f.theme));
                return string.Join(" · ", p);
            }
            if (f.IsSeat) return T("ui.seat_kind") + (atmos.Length > 0 ? " · " + atmos : "");
            var parts = new List<string>();
            if (atmos.Length > 0) parts.Add(atmos);
            if (!string.IsNullOrEmpty(f.effect)) parts.Add(string.Format(T("effect." + f.effect), f.effectValue));
            if (!string.IsNullOrEmpty(f.tag)) parts.Add(T("tag." + f.tag));
            if (!string.IsNullOrEmpty(f.theme)) parts.Add(T("theme." + f.theme));
            return parts.Count > 0 ? string.Join(" · ", parts) : T("ui.decor_kind");
        }

        private float TallestForBar()
        {
            if (_tallestFurnitureForBar > 0f) return _tallestFurnitureForBar;
            _tallestFurnitureForBar = TallestFurniturePx();
            return _tallestFurnitureForBar;
        }
    }
}

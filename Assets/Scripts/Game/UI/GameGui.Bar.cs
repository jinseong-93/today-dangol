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

        private void DrawFurnitureBar(float W, float H, float y, bool modal)
        {
            float pad = W * 0.03f;

            // 같은 종류를 하나 놓은 뒤에도 더 있으면 계속 놓기
            if (_barFocusId != null && _selectedInventory < 0 && !_selectedCell.HasValue)
                _selectedInventory = S.Inventory.IndexOf(_barFocusId);

            // ---- 정보 줄
            var info = new Rect(pad, y, W - pad * 2, H * InfoH);
            PaperPanel(info);
            float bw = W * 0.2f;
            var b2 = new Rect(info.xMax - bw - 4, info.y + 4, bw, info.height - 8);
            var b1 = new Rect(b2.x - bw - 6, b2.y, bw, b2.height);
            var text = new Rect(info.x + 10, info.y, b1.x - info.x - 14, info.height);

            FurnitureDef selDef = _selectedCell.HasValue ? S.ItemAt(_selectedCell.Value) : null;
            if (selDef != null)
            {
                GUI.Label(text, $"<b>{T(selDef.nameKey)}</b>  {Describe(selDef)}", _small);
                bool locked = S.IsLocked(_selectedCell.Value);
                if (Button(b1, T("ui.recall"), Wood, !modal && !locked)) { S.Recall(_selectedCell.Value); _selectedCell = null; }
                if (Button(b2, T("ui.cancel"), Gray, !modal)) _selectedCell = null;
            }
            else if (_barFocusId != null && S.Db.GetFurniture(_barFocusId) is FurnitureDef fd)
            {
                int spare = CountInInventory(fd.id);
                string line = $"<b>{T(fd.nameKey)}</b>  {Describe(fd)}\n" +
                              (spare > 0 ? string.Format(T("ui.bar_place"), spare) : $"{PriceText(fd)} {(fd.IsPremium ? "" : T("ui.coins"))}");
                GUI.Label(text, line, _small);
                if (spare == 0 && Button(b1, T("ui.buy"), Orange, !modal && S.CanAfford(fd)))
                {
                    if (S.Buy(fd.id)) _selectedInventory = S.Inventory.IndexOf(fd.id);
                }
                if (Button(b2, T("ui.cancel"), Gray, !modal)) ClearSelection();
            }
            else
            {
                // 처음엔 사용법, 무언가 산 뒤로는 지금 분위기 효과(손님 간격·팁)
                string idle = IsHome ? $"<b>{string.Format(T("ui.cozy_chip"), S.Coziness)}</b>  " +
                                       string.Format(T("ui.cozy_effect"), S.OfflineBonusHours.ToString("0.0")) + "  ·  " + T("ui.home_tip")
                    : _decorate ? T("ui.decorate_tip")
                    : S.Metrics.itemsBought == 0 ? T("ui.bar_tip")
                    : $"<b>{string.Format(T("ui.atmosphere_chip"), S.Atmosphere)}</b>  " +
                      string.Format(T("ui.atmos_effect"), S.ArrivalInterval.ToString("0.0"), Mathf.RoundToInt(S.AtmosphereTip * 100));
                GUI.Label(new Rect(info.x + 10, info.y, info.width - 20, info.height), idle, _small);
            }
            y += info.height + H * GapH;

            // ---- 칸 줄 (화살표로 넘김)
            var items = S.Db.Furniture;
            float barH = H * BarH;
            var bar = new Rect(pad, y, W - pad * 2, barH);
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
                string badge = spare > 0 ? $"×{spare}" : $"{f.price:N0}";
                GUI.Label(new Rect(slot.x, slot.yMax - slot.height * 0.3f, slot.width, slot.height * 0.3f), badge, _smallCenter);
                // 상위 가구: 왼쪽 위에 재화 아이콘 + 개수
                if (f.IsPremium && spare == 0)
                {
                    var tok = _sprites.Icon("token_" + f.theme);
                    float ts = slot.height * 0.26f;
                    if (tok != null) GUI.DrawTexture(new Rect(slot.x + 3, slot.y + 3, ts, ts), tok);
                    GUI.Label(new Rect(slot.x + ts + 3, slot.y + 1, slot.width - ts - 4, ts + 2), f.tokenCost.ToString(), _small);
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

        /// <summary>가구 설명 한 줄: 테이블·좌석은 역할, 장식은 소품 태그·테마.</summary>
        private string Describe(FurnitureDef f)
        {
            string atmos = f.atmosphere > 0 ? string.Format(T("ui.atmosphere_kind"), f.atmosphere) : "";
            if (f.IsTableSet) return string.Format(T("ui.tableset_kind"), f.chairs.Count);
            if (f.IsTable) return T("ui.table_kind");
            if (f.IsWall || f.IsTabletop)   // 벽 장식·테이블 소품 (v3-M5)
            {
                var p = new List<string> { T(f.IsWall ? "ui.wall_kind" : "ui.tabletop_kind") };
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

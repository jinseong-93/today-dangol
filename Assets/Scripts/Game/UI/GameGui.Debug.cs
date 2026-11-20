using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 자동 확인용 디버그 입구 (2026-11-06): Unity MCP는 IMGUI 클릭을 보낼 수 없어서, 창·꾸미기·고르기를 코드로 열어 화면을 찍는다.
    /// 게임 규칙은 바꾸지 않고 화면 상태(_panel·_decorate·고른 것)만 바꾼다.
    /// </summary>
    public partial class GameGui
    {
        /// <summary>창 열기: shop, debug, notebook, interior, roastery, farm, story, none. 가게 창이면 tab으로 탭 번호.</summary>
        public void DebugOpenPanel(string name, int tab = 0)
        {
            switch (name)
            {
                case "shop": _panel = Panel.Shop; _shopTab = tab; break;
                case "debug": _panel = Panel.Debug; break;
                case "notebook": _panel = Panel.Notebook; break;
                case "interior": _panel = Panel.Interior; break;
                case "roastery": _panel = Panel.Roastery; break;
                case "farm": _panel = Panel.Farm; break;
                case "story": _panel = Panel.Story; break;
                default: _panel = Panel.None; break;
            }
            _scroll = Vector2.zero;
        }

        public void DebugSetDecorate(bool on) { _decorate = on; ClearSelection(); }

        /// <summary>방 칸을 누른 것처럼 (꾸미기면 고르기·옮기기·놓기).</summary>
        public void DebugTapCell(int x, int y) => OnRoomCellClicked(new Cell(x, y));

        /// <summary>가구 바에서 그 가구 칸을 누른 것처럼.</summary>
        public void DebugFocusBar(string furnitureId)
        {
            ClearSelection();
            _barFocusId = furnitureId;
            _selectedInventory = S.Inventory.IndexOf(furnitureId);
        }

        /// <summary>v6 자동 확인 (2026-11-20, Editor/V6Check): 처음 켰을 때 영업 방법 카드를 닫은 것처럼.</summary>
        public void DebugCloseHowTo() { _howToOpen = false; _howToSeen = true; }

        /// <summary>v6 자동 확인: 화면을 텃밭 쪽으로 내리고, open이면 정원 창도 엶. false면 창을 닫고 맨 위로.</summary>
        public void DebugShowGarden(bool scroll, bool open)
        {
            _gardenOpen = open;
            if (scroll) _room?.ScrollToV6Garden(); else _room?.ScrollToWorld(UnityEngine.Vector2.zero);
        }

        public string DebugSelection => _selectedCell.HasValue ? $"cell {_selectedCell.Value.X},{_selectedCell.Value.Y}"
            : _selectedInventory >= 0 ? $"inventory {_selectedInventory}" : _barFocusId ?? "none";
    }
}

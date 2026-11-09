using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>v3 경제·손맛 시뮬은 카페 주문 흐름을 잼 → v4 마을(config.town.enabled)과 v5·v6 영업(config.shift.enabled)을 끄고 돌린다 (2026-11-06, 영업은 2026-11-09).</summary>
    public static class V3Config
    {
        public static GameConfig AsV3(this GameConfig c) { if (c.town != null) c.town.enabled = false; if (c.shift != null) c.shift.enabled = false; if (c.cafeV6 != null) c.cafeV6.enabled = false; return c; }
    }
}

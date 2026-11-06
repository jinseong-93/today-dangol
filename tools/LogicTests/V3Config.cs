using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>v3 경제·손맛 시뮬은 카페 주문 흐름을 잼 → v4 마을(config.town.enabled=true)을 끄고 돌린다 (2026-11-06).</summary>
    public static class V3Config
    {
        public static GameConfig AsV3(this GameConfig c) { if (c.town != null) c.town.enabled = false; return c; }
    }
}

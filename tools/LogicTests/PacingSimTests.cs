using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>
    /// 실제 데이터로 '부지런한 플레이어'를 흉내 내서 템포를 본다 (v3-M1 수치 조정용, Unity 밖 전용).
    /// 봇: 반응 0.5초 간격으로 완성품 서빙 → 대기 주문표 넣기, 코인이 되면 테이블 옆 빈 칸에 기본 의자를 사서 놓음.
    /// </summary>
    public class PacingSimTests
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };

        private static T Read<T>(string name)
        {
            string dir = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../Assets/Resources/Data"));
            return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dir, name)), Opt);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 부지런한_플레이어_10분_템포(bool decorate)
        {
            TestContext.WriteLine(decorate ? "== 장식도 사는 플레이어" : "== 의자만 사는 플레이어");
            var db = new GameDatabase(Read<GameConfig>("config.json").AsV3(), Read<MenuList>("menus.json").menus,
                Read<StationList>("stations.json").stations, Read<FurnitureList>("furniture.json").furniture,
                Read<GuestList>("guests.json").guests, new TextTable(null));
            var s = new GameSession(db, 7);
            double firstChair = -1;
            float react = 0f;
            for (int step = 0; step < 6000; step++)   // 0.1초 × 6000 = 10분
            {
                s.Tick(0.1f);
                react += 0.1f;
                if (react < 0.5f) continue;
                react = 0f;
                for (int i = s.Tickets.Count - 1; i >= 0; i--) if (s.Tickets[i].State == TicketState.Ready) s.Serve(s.Tickets[i]);
                foreach (var t in s.Tickets.ToArray()) if (t.State == TicketState.Waiting) s.StartTicket(t);
                foreach (var d in s.Dishes.ToArray()) s.ClearDish(d.Seat);
                // 의자 늘리기
                if (s.Coins >= db.GetFurniture("basic_chair").price)
                {
                    foreach (var tb in s.Layout.Tables)
                    {
                        Cell? spot = null;
                        foreach (var c in new[] { new Cell(tb.X + 1, tb.Y), new Cell(tb.X - 1, tb.Y), new Cell(tb.X, tb.Y + 1), new Cell(tb.X, tb.Y - 1) })
                            if (s.Layout.IsEmpty(c)) { spot = c; break; }
                        if (spot == null) continue;
                        if (s.Buy("basic_chair") && s.PlaceFromInventory(s.Inventory.IndexOf("basic_chair"), spot.Value) && firstChair < 0)
                            firstChair = s.PlaySeconds;
                        break;
                    }
                }
                // 의자를 다 놓았으면 장식(분위기)을 산다: 테이블에서 떨어진 빈 칸에 가장 싼 장식
                if (decorate && s.Coins >= 90 && s.SeatCount >= 8)
                {
                    for (int x = 0; x < 8; x++)
                    {
                        bool placed = false;
                        for (int y = 0; y < 8; y++)
                        {
                            var c = new Cell(x, y);
                            if (!s.Layout.IsEmpty(c) || s.Layout.HasAdjacentTable(c)) continue;
                            string id = x % 2 == 0 ? "fireplace" : "log_deco";   // 숲 테마 90코인짜리
                            if (s.Buy(id)) placed = s.PlaceFromInventory(s.Inventory.IndexOf(id), c);
                            break;
                        }
                        if (placed) break;
                    }
                }
                if (step % 600 == 599)
                    TestContext.WriteLine($"{(step + 1) / 600}분: 코인 {s.Coins}, 손님 {s.Metrics.guestsServed}, 좌석 {s.SeatCount}, 분위기 {s.Atmosphere} (간격 {s.ArrivalInterval:0.00}초·팁 {s.AtmosphereTip:P0}), 번 코인 {s.Metrics.coinsEarned}");
            }
            TestContext.WriteLine($"첫 의자 구매: {firstChair:0}초, 분당 손님 {s.Metrics.guestsServed / 10.0:0.0}");
            Assert.Greater(s.Metrics.guestsServed, 20, "10분에 손님 20명은 넘어야 '바쁜' 느낌");
        }
    }
}

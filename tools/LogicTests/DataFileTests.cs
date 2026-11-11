using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using TodayDangol.Logic;

namespace TodayDangol.Tests
{
    /// <summary>
    /// Assets/Resources/Data의 실제 JSON 파일을 읽어 C# 클래스와 맞는지, 텍스트 키가 빠지지 않았는지 검사한다 (기획 v3).
    /// (Unity 밖 전용: System.Text.Json 사용)
    /// </summary>
    public class DataFileTests
    {
        private static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true };

        private static string DataDir => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "../../../../../Assets/Resources/Data"));

        private static T Read<T>(string name)
        {
            string dir = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "../../../../../Assets/Resources/Data"));
            return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dir, name)), Opt);
        }

        private static GameDatabase LoadDb()
        {
            var texts = Read<TextList>("texts_ko.json");
            return new GameDatabase(
                Read<GameConfig>("config.json"),
                Read<MenuList>("menus.json").menus,
                Read<StationList>("stations.json").stations,
                Read<FurnitureList>("furniture.json").furniture,
                Read<GuestList>("guests.json").guests,
                new TextTable(texts.entries));
        }

        [Test]
        public void 데이터_파일을_모두_읽을_수_있다()
        {
            var db = LoadDb();
            var first = new GameSession(db, 1).Layout;
            Assert.AreEqual(7, first.Width, "탑다운: 가로 7칸 고정 (2026-11-04, 세로로 긴 카페)");
            Assert.AreEqual(db.Config.cafeV6.enabled ? db.Config.cafeV6.depths[0] : 10, first.Height, "깊이: v6 마을 속 카페 11 → 14 → 18, 예전 10 → 14 → 18");
            Assert.IsFalse(first.SideWalls, "탑다운은 뒷벽만");
            Assert.AreEqual(24, db.Guests.Count);
            Assert.AreEqual(31 + 16 + 3 + 13 + 4 + 27, db.Furniture.Count, "가구 30 + 테이블 + 벽 장식 10 + 테이블 소품 6 + 세트 2·스툴 + 정원 가구 13 (C안) + 재배 밭 4 + v4 새 가구 27 (new_furniture_v4.py, 2026-11-07)");
            Assert.GreaterOrEqual(db.Menus.Count, 3);
            Assert.AreEqual(4, db.Stations.Count);
            Assert.AreEqual(3, db.Stations.FindAll(st => st.price <= 0).Count, "처음 있는 기구 3개 + 사서 들이는 토핑대");
        }

        [Test]
        public void 모든_메뉴는_있는_조리_기구로_만든다()
        {
            var db = LoadDb();
            foreach (var m in db.Menus)
                for (int i = 0; i < m.StepCount; i++) Assert.IsNotNull(db.GetStation(m.StationAt(i)), $"{m.id} {i}단계");
        }

        [Test]
        public void 레시피_메뉴는_처음엔_안_나오고_토핑대를_들이면_나온다()
        {
            var db = LoadDb();
            var s = new GameSession(db, 1);
            Assert.IsTrue(s.AvailableMenus().TrueForAll(m => m.StepCount == 1));
            s.DebugAddCoins(10000);
            Assert.IsTrue(s.BuyStation("topping"));
            // unlockStage 99 = v6 영업 전용 메뉴(머핀·핫초코·애플파이, 2026-11-11) — 예전 주문표에는 안 나옴
            Assert.AreEqual(db.Menus.FindAll(m => m.unlockStage <= 0).Count, s.AvailableMenus().Count);
        }

        [Test]
        public void 상위_가구는_테마가_있고_세_테마_모두_있다()
        {
            var db = LoadDb();
            var premium = db.Furniture.FindAll(f => f.IsPremium && !f.IsGarden);   // 정원 재화 가구(C안)는 효과 없이 분위기만
            Assert.GreaterOrEqual(premium.Count, 3);
            foreach (var f in premium) Assert.IsFalse(string.IsNullOrEmpty(f.theme), f.id);
            foreach (var th in new[] { "forest", "ocean", "retro" }) Assert.IsTrue(premium.Exists(f => f.theme == th), th);
            // v4(2026-11-07): 재화 가구 18 중 효과 가구는 6 — 나머지는 분위기만 (치장용 상위 가구). 효과가 있으면 세 종류 중 하나
            foreach (var f in premium.Where(f => !string.IsNullOrEmpty(f.effect)))
                Assert.IsTrue(f.effect == FurnitureEffect.EatSeconds || f.effect == FurnitureEffect.FastServeSeconds || f.effect == FurnitureEffect.DishTip, f.id);
        }

        [Test]
        public void 시작_카페에_좌석이_있고_시작_가구는_모두_데이터에_있다()
        {
            var db = LoadDb();
            foreach (var f in db.Config.start.furniture) Assert.IsNotNull(db.GetFurniture(f.id), f.id);
            var s = new GameSession(db, 1);
            Assert.GreaterOrEqual(s.SeatCount, 2);
        }

        [Test]
        public void 화면에_나오는_문구_키가_모두_있다()
        {
            var db = LoadDb();
            var missing = new List<string>();
            void Need(string k) { if (!db.Texts.Has(k)) missing.Add(k); }
            foreach (var g in db.Guests) Need(g.nameKey);
            foreach (var f in db.Furniture) Need(f.nameKey);
            foreach (var m in db.Menus) Need(m.nameKey);
            foreach (var st in db.Stations) Need(st.nameKey);
            for (int lv = 1; lv <= db.Config.affection.levelHearts.Count; lv++) Need("aff." + lv);
            foreach (var th in new[] { "forest", "ocean", "retro" }) Need("token." + th);
            foreach (var f in db.Furniture) if (!string.IsNullOrEmpty(f.effect)) Need("effect." + f.effect);
            foreach (var g in db.Guests) { Need($"hint.{g.id}.prop.direct"); Need($"hint.{g.id}.theme.metaphor"); Need("tag." + g.favorite); }
            foreach (var k in new[] { "toast.level_2", "toast.level_3", "ui.notebook", "ui.station_locked", "ui.premium_cost" }) Need(k);
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        [Test]
        public void 인테리어마다_카페_크기별_그림과_집_그림이_있고_세트_가구는_모두_있다()
        {
            var db = LoadDb();
            string room = Path.Combine(DataDir, "../Sprites/Room");
            string layout = File.ReadAllText(Path.Combine(DataDir, "sprite_layout.json"));
            Assert.GreaterOrEqual(db.Config.interiors.Count, 2);
            Assert.AreEqual(0, db.Config.interiors[0].price, "첫 인테리어는 공짜(기본)");
            foreach (var it in db.Config.interiors)
            {
                Assert.IsTrue(db.Texts.Has(it.nameKey), it.nameKey);
                string suffix = it.id == "basic" ? "" : "_" + it.id;
                var keys = new List<string> { "home_td" + suffix };
                for (int i = 0; i < db.Config.expansion.depths.Count; i++)
                    keys.Add($"room_td_{db.Config.expansion.widths[i]}x{db.Config.expansion.depths[i]}" + suffix);
                foreach (var k in keys)
                {
                    Assert.IsTrue(File.Exists(Path.Combine(room, k + ".png")), k);
                    StringAssert.Contains("\"" + k + "\"", layout, "sprite_layout.rooms에 " + k);
                }
            }
            foreach (var set in db.Config.sets)
            {
                Assert.IsTrue(db.Texts.Has(set.nameKey), set.nameKey);
                Assert.GreaterOrEqual(set.items.Count, 3);
                foreach (var id in set.items)
                {
                    var f = db.GetFurniture(id);
                    Assert.IsNotNull(f, $"{set.id}: {id}");
                    Assert.AreEqual(set.theme, f.theme, $"{set.id}: {id}는 같은 테마");
                }
            }
        }

        [Test]
        public void 벽_장식은_뒷벽_그림이_있고_시작_벽_장식은_벽_칸에_걸린다()
        {
            var db = LoadDb();
            string furn = Path.Combine(DataDir, "../Sprites/Furniture");
            string layout = File.ReadAllText(Path.Combine(DataDir, "sprite_layout.json"));
            var walls = db.Furniture.FindAll(f => f.IsWall);
            var tops = db.Furniture.FindAll(f => f.IsTabletop);
            Assert.GreaterOrEqual(walls.Count, 6);
            Assert.GreaterOrEqual(tops.Count, 4);
            foreach (var f in walls)
            {
                Assert.IsTrue(File.Exists(Path.Combine(furn, f.id + "_W.png")), f.id + "_W");
                StringAssert.Contains("\"" + f.id + "_W\"", layout);
            }
            foreach (var f in tops) Assert.IsTrue(File.Exists(Path.Combine(furn, f.id + ".png")), f.id);
            foreach (var f in walls.Concat(tops).Where(f => !f.IsPremium)) Assert.LessOrEqual(f.atmosphere, 3, $"{f.id}: 바닥 장식보다 작게 (재화로 사는 상위 벽 장식은 예외, v4)");
            var s = new GameSession(db, 1);
            Assert.AreEqual(db.Config.start.walls.Count, s.Layout.Walls.Count, "시작 벽 장식이 모두 걸림");
        }

        [Test]
        public void 손님은_세_무리로_나뉘고_무리마다_8종이_한_마리씩_테마는_둘_이상()
        {
            var db = LoadDb();
            Assert.AreEqual(3, db.Config.guestStages.heartsNeeded.Count);
            Assert.AreEqual(0, db.Config.guestStages.heartsNeeded[0]);
            for (int st = 0; st < 3; st++)
            {
                var g = db.Guests.FindAll(x => x.unlockStage == st);
                Assert.AreEqual(8, g.Count, $"{st}무리");
                Assert.AreEqual(8, g.Select(x => x.species).Distinct().Count(), $"{st}무리 동물 8종");
                foreach (var th in new[] { "forest", "ocean", "retro" })
                    Assert.GreaterOrEqual(g.Count(x => x.theme == th), 2, $"{st}무리 {th}");
            }
            var s = new GameSession(db, 1);
            Assert.AreEqual(8, db.Guests.Count(s.IsGuestUnlocked), "처음엔 8명");
        }

        [Test]
        public void 성장_곡선은_기구_Lv10_직원_Lv8까지_비용이_계속_오른다()
        {
            var db = LoadDb();
            var c = db.Config.stationUpgrade.costs;
            Assert.AreEqual(9, c.Count, "기구 Lv1~10");
            for (int i = 1; i < c.Count; i++) Assert.Greater(c[i], c[i - 1] * 1.5, "레벨마다 크게 오름");
            foreach (var st in db.Config.staff)
            {
                Assert.AreEqual(8, st.intervals.Count);
                Assert.AreEqual(7, st.levelCosts.Count);
                for (int i = 1; i < st.intervals.Count; i++) Assert.Less(st.intervals[i], st.intervals[i - 1]);
            }
        }

        [Test]
        public void 손님은_숲_바다_레트로에_8명씩()
        {
            var db = LoadDb();
            foreach (var theme in new[] { "forest", "ocean", "retro" })
                Assert.AreEqual(8, db.Guests.FindAll(g => g.theme == theme).Count, theme);
        }

        [Test]
        public void 시작_코인으로_첫_서빙_전에도_싼_의자_하나는_살_수_있다()
        {
            var db = LoadDb();
            int cheapestSeat = int.MaxValue;
            foreach (var f in db.Furniture) if (f.IsSeat && f.price < cheapestSeat) cheapestSeat = f.price;
            Assert.LessOrEqual(cheapestSeat, db.Config.start.coins + 30, "첫 손님 몇 명이면 의자를 살 수 있어야");
        }
    
        [Test]
        public void 정원_가꾸기로_빈터가_열리고_정원_가구가_분위기와_테마에_더해지며_저장된다()
        {
            var db = LoadDb();
            var s = new GameSession(db, 1);
            s.DebugAddCoins(100000);
            Assert.AreEqual(0, s.OpenPlots, "처음엔 빈터 없음");
            Assert.IsTrue(s.Buy("flower_patch"));
            int idx = s.Inventory.IndexOf("flower_patch");
            Assert.IsFalse(s.PlaceGarden(idx, 0), "잠긴 빈터엔 못 놓음");
            Assert.IsFalse(s.PlaceFromInventory(idx, new Cell(3, 6)), "정원 가구는 바닥에 못 놓음");
            Assert.IsTrue(s.UpgradeGarden());
            Assert.AreEqual(db.Config.garden.plotsPerLevel[0], s.OpenPlots);
            int atmos = s.Atmosphere, forest = s.ThemeCount("forest");
            Assert.IsFalse(s.PlaceGarden(idx, s.OpenPlots), "아직 안 열린 빈터");
            Assert.IsTrue(s.PlaceGarden(idx, 1));
            Assert.AreEqual(atmos + db.GetFurniture("flower_patch").atmosphere, s.Atmosphere);
            Assert.AreEqual(forest + 1, s.ThemeCount("forest"));
            Assert.IsTrue(s.MoveGarden(1, 0));
            var t = new GameSession(db, 2);
            t.Load(s.ToSaveData(0));
            Assert.AreEqual(1, t.GardenLevel);
            Assert.AreEqual("flower_patch", t.GardenAt(0));
            Assert.AreEqual(s.Atmosphere, t.Atmosphere);
            Assert.IsTrue(t.RecallGarden(0));
            Assert.Contains("flower_patch", t.Inventory);
            while (t.UpgradeGarden()) { }
            Assert.AreEqual(GameSession.MaxPlots, t.OpenPlots, "다 가꾸면 빈터 6곳");
        }

        [Test]
        public void 마을은_가장_넓힌_뒤에_순서대로_지어지고_분위기에_더해지며_저장된다()
        {
            var db = LoadDb();
            var s = new GameSession(db, 1);
            s.DebugAddCoins(5_000_000);
            var first = db.Config.village.projects[0];
            Assert.AreEqual(first, s.NextVillage);
            Assert.IsFalse(s.BuildVillage(), "가장 넓히기 전엔 못 지음");
            while (s.Expand()) { }
            Assert.IsTrue(s.VillageUnlocked);
            int atmos = s.Atmosphere; long coins = s.Coins;
            Assert.IsTrue(s.BuildVillage());
            Assert.AreEqual(1, s.VillageLevel);
            Assert.AreEqual(coins - first.cost, s.Coins);
            Assert.AreEqual(atmos + first.atmosphere, s.Atmosphere);
            Assert.AreEqual(db.Config.village.projects[1], s.NextVillage, "정해진 순서");
            var t = new GameSession(db, 2);
            t.Load(s.ToSaveData(0));
            Assert.AreEqual(1, t.VillageLevel);
            Assert.AreEqual(s.Atmosphere, t.Atmosphere);
            while (t.BuildVillage()) { }
            Assert.AreEqual(t.VillageCount, t.VillageLevel);
            Assert.IsNull(t.NextVillage);
            Assert.IsFalse(t.BuildVillage(), "다 지으면 끝");
            var poor = new GameSession(db, 3);
            poor.DebugAddCoins(100000); while (poor.Expand()) { }
            poor.DebugAddCoins(-(int)poor.Coins + first.cost - 1);
            Assert.IsFalse(poor.BuildVillage(), "코인이 모자라면 못 지음");
        }

        [Test]
        public void 디버그_빠른_상태는_중반과_후반을_실제_구매로_만든다()
        {
            var db = LoadDb();
            var mid = new GameSession(db, 1); mid.DebugPreset(1);
            Assert.AreEqual(1, mid.FloorLevel);
            Assert.IsTrue(mid.OwnsStation("topping"));
            Assert.GreaterOrEqual(mid.GardenLevel, 1);
            Assert.IsTrue(mid.IsFacilityOpen(mid.FacilityDefOf("owner_house")));
            Assert.IsTrue(mid.IsFacilityOpen(mid.FacilityDefOf("farm_shed")));
            var late = new GameSession(db, 2); late.DebugPreset(2);
            Assert.AreEqual(late.MaxFloorLevel, late.FloorLevel);
            Assert.AreEqual(GameSession.MaxPlots, late.OpenPlots);
            Assert.AreEqual(6, late.GardenItems.Count());
            Assert.AreEqual(2, late.GuestStage);
            Assert.AreEqual(2, late.BeanGrade);
            Assert.AreEqual(4, late.VillageLevel);
            Assert.IsTrue(late.IsAutomated);
            foreach (var f in db.Config.map.facilities) Assert.IsTrue(late.IsFacilityOpen(f), f.id);
            var t = new GameSession(db, 3); t.Load(late.ToSaveData(0));
            Assert.AreEqual(4, t.VillageLevel, "저장도 됨");
        }

        [Test]
        public void 손님_이야기는_친구_단짝이_되면_열리고_읽음이_저장되며_24명_모두_글이_있다()
        {
            var db = LoadDb();
            foreach (var g in db.Guests)
                foreach (var lv in new[] { GameSession.StoryFriend, GameSession.StoryBestie })
                    Assert.IsTrue(db.Texts.Has($"story.{g.id}.{lv}"), $"story.{g.id}.{lv}");
            var s = new GameSession(db, 1);
            var guest = db.Guests[0].id;
            Assert.IsFalse(s.HasStory(guest, GameSession.StoryFriend));
            Assert.AreEqual(0, s.UnreadStories);
            s.DebugAddHearts(guest, db.Config.affection.levelHearts[1]);
            Assert.IsTrue(s.HasStory(guest, GameSession.StoryFriend));
            Assert.IsFalse(s.HasStory(guest, GameSession.StoryBestie));
            Assert.AreEqual(1, s.UnreadStories);
            s.MarkStoryRead(guest, GameSession.StoryBestie);
            Assert.IsFalse(s.IsStoryRead(guest, GameSession.StoryBestie), "안 열린 편지는 읽음 표시 안 됨");
            s.MarkStoryRead(guest, GameSession.StoryFriend);
            Assert.AreEqual(0, s.UnreadStories);
            s.DebugAddHearts(guest, db.Config.affection.levelHearts[2]);
            Assert.IsTrue(s.HasUnreadStory(guest), "단짝이 되면 편지");
            var t = new GameSession(db, 2); t.Load(s.ToSaveData(0));
            Assert.IsTrue(t.IsStoryRead(guest, GameSession.StoryFriend), "읽음 저장");
            Assert.AreEqual(1, t.UnreadStories);
        }

        [Test]
        public void 처음_안내는_주문표_서빙_꾸미기_기구_지도_순서로_진행되고_끝나면_사라진다()
        {
            var db = LoadDb(); db.Config.AsV3();   // v3 주문표 흐름 — 영업(shift)·마을을 끔
            var s = new GameSession(db, 7);
            Assert.IsNull(s.GuideStep, "손님이 오기 전엔 조용히");
            for (int i = 0; i < 400 && s.Tickets.Count == 0; i++) s.Tick(0.1f);
            Assert.AreEqual("tap_ticket", s.GuideStep);
            Assert.IsTrue(s.StartTicket(s.Tickets[0]));
            Assert.IsNull(s.GuideStep, "만드는 동안은 조용히");
            for (int i = 0; i < 400 && s.GuideStep == null; i++) s.Tick(0.1f);
            Assert.AreEqual("serve", s.GuideStep);
            Ticket ready = null; foreach (var t in s.Tickets) if (t.State == TicketState.Ready) ready = t;
            Assert.IsTrue(s.Serve(ready));
            Assert.AreEqual("decorate", s.GuideStep);
            s.DebugAddCoins(100000);
            Assert.IsTrue(s.Buy("basic_chair"));
            Assert.IsNull(s.GuideStep, "손님 8명 전엔 기구 안내 없음");
            s.Metrics.guestsServed = 8;
            Assert.AreEqual("upgrade", s.GuideStep);
            Assert.IsTrue(s.UpgradeStation(db.Stations[0].id));
            Assert.IsNull(s.GuideStep, "확장 전엔 지도 안내 없음");
            Assert.IsTrue(s.Expand());
            Assert.AreEqual("map", s.GuideStep);
            s.MarkMapViewed();
            Assert.IsNull(s.GuideStep, "다 하면 끝");
            var t2 = new GameSession(db, 8); t2.Load(s.ToSaveData(0));
            Assert.IsNull(t2.GuideStep, "저장해도 다시 안 나옴");
        }

        [Test]
        public void 지도_시설은_조건이_되면_열리고_원두_등급은_커피머신_메뉴_가격을_올린다()
        {
            var db = LoadDb();
            var s = new GameSession(db, 1);
            Assert.GreaterOrEqual(db.Config.map.facilities.Count, 5);
            foreach (var f in db.Config.map.facilities) Assert.IsTrue(db.Texts.Has(f.nameKey), f.nameKey);
            Assert.IsTrue(s.IsFacilityOpen(s.FacilityDefOf("workshop")), "가구 공방은 처음부터");
            Assert.IsFalse(s.IsFacilityOpen(s.FacilityDefOf("owner_house")), "사장님 집은 넓힌 뒤");
            Assert.IsFalse(s.IsFacilityOpen(s.FacilityDefOf("roastery")), "원두 가게는 소문 1단계부터");
            Assert.IsFalse(s.UpgradeBeans(), "원두 가게가 닫혀 있으면 못 바꿈");
            s.DebugAddCoins(1_000_000);
            s.Expand();
            Assert.IsTrue(s.IsFacilityOpen(s.FacilityDefOf("owner_house")));
            Assert.AreEqual(s.IsHomeUnlocked, s.IsFacilityOpen(s.FacilityDefOf("owner_house")), "사장님 집 = 집이 열리는 조건과 같음");
            s.UpgradeGarden();
            Assert.IsTrue(s.IsFacilityOpen(s.FacilityDefOf("farm_shed")));
            // 소문 1단계까지 하트 모으기 → 원두 가게
            var g = db.Guests.Find(x => x.unlockStage == 0);
            while (!s.RoasteryOpen) s.DebugAddHearts(g.id, 5);
            var coffee = db.Menus.Find(m => m.station == db.Config.beans.station);
            var tea = db.Menus.Find(m => m.station != db.Config.beans.station);
            float c0 = s.PriceMultiplierFor(coffee), t0 = s.PriceMultiplierFor(tea);
            Assert.IsTrue(s.UpgradeBeans());
            Assert.AreEqual(1, s.BeanGrade);
            Assert.AreEqual(c0 * (1f + db.Config.beans.priceBonusPerGrade), s.PriceMultiplierFor(coffee), 1e-4);
            Assert.AreEqual(t0, s.PriceMultiplierFor(tea), 1e-6, "다른 기구 메뉴는 그대로");
            s.DebugAddTokens(db.Config.beans.tokenTheme, 10000);
            while (s.UpgradeBeans()) { }
            Assert.AreEqual(s.MaxBeanGrade, s.BeanGrade);
            Assert.AreEqual(db.Config.beans.gradeNameKeys.Count, s.MaxBeanGrade + 1, "등급 이름 = 0 ~ 최고");
            var t = new GameSession(db, 2); t.Load(s.ToSaveData(0));
            Assert.AreEqual(s.BeanGrade, t.BeanGrade, "저장");
        }

        [Test]
        public void 마을_건물은_그림_이름_자리가_있고_비용이_점점_오른다()
        {
            var db = LoadDb();
            string furn = Path.Combine(DataDir, "../Sprites/Furniture");
            string layout = File.ReadAllText(Path.Combine(DataDir, "sprite_layout.json"));
            var ps = db.Config.village.projects;
            Assert.AreEqual(10, ps.Count);
            for (int i = 0; i < ps.Count; i++)
            {
                Assert.IsTrue(File.Exists(Path.Combine(furn, "v_" + ps[i].id + ".png")), ps[i].id);
                StringAssert.Contains("\"v_" + ps[i].id + "\"", layout);
                Assert.IsTrue(db.Texts.Has(ps[i].nameKey), ps[i].nameKey);
                if (i > 0) Assert.Greater(ps[i].cost, ps[i - 1].cost, "뒤로 갈수록 비쌈");
            }
            Assert.GreaterOrEqual(ps[0].cost, 10000, "후반 목표: 일반 가구(최대 1,200)보다 훨씬 비쌈");
            // 카페 방마다 공사터 10곳
            int n = 0, from = 0;
            while ((from = layout.IndexOf("\"village\": [", from)) >= 0)
            {
                int end = layout.IndexOf("]", from);
                int count = 0, k = from;
                while ((k = layout.IndexOf("\"x\"", k + 1)) >= 0 && k < end) count++;
                if (count > 0) { Assert.AreEqual(ps.Count, count); n++; }
                from = end;
            }
            Assert.GreaterOrEqual(n, 12, "카페 방 그림 12장");
        }

        [Test]
        public void 정원_가구는_그림이_있고_카페_방마다_빈터_자리가_6곳이다()
        {
            var db = LoadDb();
            string furn = Path.Combine(DataDir, "../Sprites/Furniture");
            string layout = File.ReadAllText(Path.Combine(DataDir, "sprite_layout.json"));
            var garden = db.Furniture.FindAll(f => f.IsGarden);
            Assert.GreaterOrEqual(garden.Count, 9);
            foreach (var f in garden)
            {
                Assert.IsTrue(File.Exists(Path.Combine(furn, f.id + ".png")), f.id);
                StringAssert.Contains("\"" + f.id + "\"", layout);
                Assert.IsTrue(db.Texts.Has(f.nameKey), f.nameKey);
            }
            foreach (var th in new[] { "forest", "ocean", "retro" })
                Assert.GreaterOrEqual(garden.FindAll(f => f.theme == th).Count, 3, th + " 정원 가구");
            Assert.LessOrEqual(db.Config.garden.plotsPerLevel[db.Config.garden.plotsPerLevel.Count - 1], GameSession.MaxPlots);
            // 카페 방마다 빈터 6곳 (sprite_layout.rooms[].plots)
            int n = 0, from = 0;
            while ((from = layout.IndexOf("\"plots\": [", from)) >= 0)
            {
                int end = layout.IndexOf("]", from);
                int count = 0, k = from;
                while ((k = layout.IndexOf("\"x\"", k + 1)) >= 0 && k < end) count++;
                if (count > 0) { Assert.AreEqual(GameSession.MaxPlots, count); n++; }
                from = end;
            }
            Assert.GreaterOrEqual(n, 12, "카페 방 그림 12장(크기 3 × 인테리어 4)");
        }

        [Test]
        public void 빈터를_다듬으면_코인과_가구_테마_재화가_들고_분위기_테마_정원_선물이_커진다()
        {
            var db = LoadDb();
            var s = new GameSession(db, 1);
            s.DebugAddCoins(1_000_000);
            foreach (var th in new[] { "forest", "ocean", "retro" }) s.DebugAddTokens(th, 10000);   // Lv5까지 다듬기에 충분히
            s.UpgradeGarden();
            s.Buy("camp_tent");
            Assert.IsTrue(s.PlaceGarden(s.Inventory.IndexOf("camp_tent"), 0));
            int atm1 = s.Atmosphere, forest1 = s.ThemeCount("forest");
            float gift1 = s.GardenGiftChance("forest");
            Assert.AreEqual(0f, s.GardenGiftChance("ocean"), "다른 테마 손님은 선물 없음");
            long coins = s.Coins; int tok = s.Tokens("forest"), ocean = s.Tokens("ocean");
            Assert.AreEqual("forest", s.PlotTokenTheme(0), "숲 가구 → 도토리");
            Assert.IsTrue(s.UpgradePlot(0));
            Assert.AreEqual(2, s.PlotLevel(0));
            Assert.AreEqual(coins - db.Config.garden.plotLevelCoins[0], s.Coins);
            Assert.AreEqual(tok - db.Config.garden.plotLevelTokens[0], s.Tokens("forest"));
            Assert.AreEqual(ocean, s.Tokens("ocean"), "다른 재화는 그대로");
            Assert.Greater(s.Atmosphere, atm1);
            Assert.AreEqual(forest1 + 1, s.ThemeCount("forest"));
            Assert.Greater(s.GardenGiftChance("forest"), gift1);
            // 가구를 바꿔도 빈터 레벨은 그대로, 저장도 됨
            s.RecallGarden(0);
            s.Buy("shell_fountain"); s.PlaceGarden(s.Inventory.IndexOf("shell_fountain"), 0);
            Assert.AreEqual(2, s.PlotLevel(0));
            var t = new GameSession(db, 2); t.Load(s.ToSaveData(0));
            Assert.AreEqual(2, t.PlotLevel(0));
            while (t.UpgradePlot(0)) { }
            Assert.AreEqual(t.MaxPlotLevel, t.PlotLevel(0));
            Assert.LessOrEqual(t.GardenGiftChance("ocean"), db.Config.garden.giftChanceMax);
            Assert.IsFalse(t.UpgradePlot(3), "안 열린 빈터");
        }

        [Test]
        public void 텃밭은_씨앗을_심고_자라면_수확하며_재료가_든_메뉴를_서빙하면_비싸게_팔린다()
        {
            var db = LoadDb(); db.Config.AsV3();   // v3 주문표 흐름 — 영업(shift)·마을을 끔
            var s = new GameSession(db, 1);
            s.DebugAddCoins(100000);
            s.DebugAddTokens("forest", 100);
            s.UpgradeGarden();
            s.Buy("strawberry_patch");
            Assert.IsTrue(s.PlaceGarden(s.Inventory.IndexOf("strawberry_patch"), 0));
            Assert.AreEqual(-1, s.CropStage(0), "빈 밭");
            Assert.AreEqual(0, s.Harvest(0), "안 심었으면 수확 못 함");
            var crop = db.GetFurniture("strawberry_patch");
            Assert.IsTrue(s.Plant(0));
            Assert.AreEqual(100 - crop.seedCost, s.Tokens("forest"), "씨앗 = 도토리");
            Assert.IsFalse(s.Plant(0), "이미 심음");
            Assert.AreEqual(0, s.CropStage(0));
            s.Tick(crop.growSeconds * 0.5f);
            Assert.AreEqual(1, s.CropStage(0));
            Assert.AreEqual(0, s.Harvest(0), "덜 자람");
            s.Tick(crop.growSeconds);
            Assert.IsTrue(s.IsRipe(0));
            Assert.AreEqual(db.Config.garden.harvestBase, s.Harvest(0));
            Assert.AreEqual(db.Config.garden.harvestBase, s.Ingredient("strawberry"));
            Assert.AreEqual(-1, s.CropStage(0), "수확하면 다시 빈 밭");
            // 저장
            var t = new GameSession(db, 2); t.Load(s.ToSaveData(0));
            Assert.AreEqual(db.Config.garden.harvestBase, t.Ingredient("strawberry"));
            // 다듬은 빈터는 수확이 많음
            s.DebugAddTokens("forest", 1000);
            s.UpgradePlot(0);
            Assert.AreEqual(db.Config.garden.harvestBase + 1, s.HarvestAmount(0));
            // 밀은 씨앗이 코인
            s.Buy("wheat_field"); s.PlaceGarden(s.Inventory.IndexOf("wheat_field"), 1);
            long coins = s.Coins; Assert.IsTrue(s.Plant(1));
            Assert.AreEqual(coins - db.GetFurniture("wheat_field").seedCost, s.Coins);
            // 회수하면 심은 것은 사라짐
            s.RecallGarden(1);
            Assert.AreEqual(-1, s.CropStage(1));
        }

        [Test]
        public void 재료가_있으면_그_메뉴_서빙에_하나_써서_가격과_하트가_오른다()
        {
            var db = LoadDb(); db.Config.AsV3();   // v3 주문표 흐름 — 영업(shift)·마을을 끔
            // 같은 손님·같은 주문을 재료 있음/없음으로 비교 (같은 시드 = 같은 흐름)
            int Serve(int seed, bool withIngredient, out int hearts, out int left)
            {
                var s = new GameSession(db, seed);
                s.DebugAddCoins(100000); s.DebugAddTokens("ocean", 100);
                s.UpgradeGarden();
                if (withIngredient)
                {
                    s.Buy("tea_field"); s.PlaceGarden(s.Inventory.IndexOf("tea_field"), 0); s.Plant(0); s.DebugGrowCrops(); s.Harvest(0);
                }
                for (int i = 0; i < 4000 && s.Payments.Count == 0; i++)
                {
                    s.Tick(0.1f);
                    foreach (var tk in s.Tickets.ToList()) if (tk.State == TicketState.Waiting) s.StartTicket(tk);
                    foreach (var tk in s.Tickets.ToList()) if (tk.State == TicketState.Ready) s.Serve(tk);
                }
                var pay = s.Payments[0];
                hearts = pay.Hearts; left = s.Ingredient("tea_leaf");
                return pay.Ingredient != null ? pay.Coins : -pay.Coins;
            }
            bool checkedBoost = false;
            for (int seed = 1; seed <= 30 && !checkedBoost; seed++)
            {
                int plain = Serve(seed, false, out int h0, out _);
                int boosted = Serve(seed, true, out int h1, out int left);
                Assert.Less(plain, 0, "재료 없으면 재료를 안 씀");
                if (boosted <= 0) { Assert.AreEqual(db.Config.garden.harvestBase, left, "재료가 안 들어가는 메뉴면 그대로"); continue; }
                // 첫 손님 주문이 찻잎 메뉴(차·과일차)일 때: 가격 +50%, 하트 +1, 재료 하나 씀
                Assert.AreEqual((int)System.Math.Round(-plain * (1 + db.Config.garden.ingredientPriceBonus)), boosted);
                Assert.AreEqual(h0 + db.Config.garden.ingredientHearts, h1);
                Assert.AreEqual(db.Config.garden.harvestBase - 1, left);
                checkedBoost = true;
            }
            Assert.IsTrue(checkedBoost, "30개 시드 중 찻잎 메뉴 주문이 한 번은 있어야");
        }
}
}

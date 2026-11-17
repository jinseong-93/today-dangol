using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    // JSON(Assets/Resources/Data)과 1:1로 대응하는 데이터 클래스 (기획 v3, docs/game-design-v3.md).
    // Unity JsonUtility가 읽을 수 있도록 public 필드 + [Serializable]만 사용한다.

    [Serializable]
    public class CellData
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class PlacedData
    {
        public string id;
        public int x;
        public int y;
        /// <summary>좌우 뒤집기 (v3-M5 꾸미기).</summary>
        public bool flip;
        /// <summary>돌리기 방향 0~3 (2026-11-06, 4방향 그림이 있는 가구만). 없으면 0.</summary>
        public int turn;
    }

    [Serializable]
    public class GridConfig
    {
        public int width = 8;
        public int height = 8;
    }

    [Serializable]
    public class GuestConfig
    {
        /// <summary>빈 좌석이 있을 때 다음 손님이 들어오는 간격(초).</summary>
        public float arrivalIntervalSeconds = 6f;
        /// <summary>입장해서 자리에 앉아 주문하기까지(초). 화면의 걸어가는 연출과 맞춘다.</summary>
        public float walkInSeconds = 2.5f;
        /// <summary>화면이 '도착'을 알려 줄 때(ViewDrivesArrival) 그래도 안 오면 이 시간 뒤 주문 (길이 막히는 등 예외용).</summary>
        public float maxWalkSeconds = 12f;
        public float eatSeconds = 10f;
        /// <summary>아직 기구에 안 넣은 주문표가 이만큼 쌓이면 새 손님이 안 들어옴 (붐비는 가게, 0 = 제한 없음, v3-M4).</summary>
        public int maxWaitingOrders = 6;
        /// <summary>주문하고 이만큼(초) 서빙을 못 받으면 그냥 돌아감 (2026-11-06 사용자 "손님이 계속 기다리고만 있어", 0 = 끝없이 기다림).
        /// 벌점 없음 — 그 손님 코인·하트만 못 받음. patienceWarnRatio를 넘으면 말풍선이 깜빡여 알려 줌.</summary>
        public float patienceSeconds = 0f;
        public float patienceWarnRatio = 0.7f;
    }

    [Serializable]
    public class ServiceConfig
    {
        /// <summary>주문 후 이 시간 안에 서빙하면 '빠른 서빙'.</summary>
        public float fastServeSeconds = 15f;
        /// <summary>빠른 서빙 팁 비율 (0.2 = +20%).</summary>
        public float fastServeTipRate = 0.2f;
        /// <summary>완성품 선반 칸 수. 완성된 메뉴가 선반으로 옮겨져 조리 기구를 비운다 (꽉 차면 기구에 남음).</summary>
        public int shelfSlots = 3;
        /// <summary>손님이 떠난 자리에 남는 빈 그릇: 누르면 이만큼 코인 팁 + 바로 좌석이 빔.</summary>
        public int dishTipCoins = 2;
        /// <summary>안 치우면 이 시간 뒤 저절로 치워짐(팁 없음). 그동안 그 좌석엔 손님이 안 앉음.</summary>
        public float dishAutoClearSeconds = 12f;
    }

    /// <summary>
    /// 분위기 점수(놓인 가구의 atmosphere 합)의 효과 (v3-M2). 점점 덜 오르는 곡선이라 꾸밀수록 계속 좋아지지만 끝이 있다.
    /// 도착 간격 = 하한 + (기본 − 하한) × half / (half + 점수),  팁 = 최대 × 점수 / (half + 점수)
    /// </summary>
    [Serializable]
    public class AtmosphereConfig
    {
        /// <summary>도착 간격 하한(초). 기본 간격 = guest.arrivalIntervalSeconds.</summary>
        public float minIntervalSeconds = 2.2f;
        /// <summary>이 점수에서 도착 간격이 기본과 하한의 중간.</summary>
        public float intervalHalfPoints = 60f;
        public float maxTip = 0.4f;
        /// <summary>이 점수에서 팁이 최대의 절반.</summary>
        public float tipHalfPoints = 100f;
    }

    /// <summary>
    /// 러시 타임: 정해진 주기마다 잠깐 손님이 몰려온다 (도착 간격 × arrivalMultiplier, 결제 팁 + tipBonus).
    /// 시작 = firstAtSeconds, 그 뒤 everySeconds마다, durationSeconds 동안. warnSeconds 전에 예고.
    /// </summary>
    [Serializable]
    public class RushConfig
    {
        public float firstAtSeconds = 150f;
        public float everySeconds = 240f;
        public float durationSeconds = 45f;
        public float warnSeconds = 5f;
        public float arrivalMultiplier = 0.4f;
        public float minIntervalSeconds = 0.8f;
        public float tipBonus = 0.2f;
    }

    /// <summary>
    /// 호감도 (v3-M3, docs/game-design-v3.md 5장). 방문 1번 하트 = 기본 + 빠른 서빙 + 좋아하는 소품 근처.
    /// 단계 = levelHearts에서 누적 하트가 넘은 마지막 칸 (0 → 1단계 처음 보는 손님, 20 → 2단계 친구, 180 → 3단계 단짝).
    /// </summary>
    [Serializable]
    public class AffectionConfig
    {
        public List<int> levelHearts = new List<int> { 0, 20, 180 };
        /// <summary>그 단계에서 방문(서빙)마다 주는 테마 재화 수. 1단계 0, 2단계 1, 3단계 2.</summary>
        public List<int> tokensPerVisit = new List<int> { 0, 1, 2 };
        /// <summary>재화는 N번 방문마다 한 번 (2026-11-06, 재화가 남아돎 → 구조는 그대로 두고 양만 줄임). 1 = 매번.</summary>
        public int tokenEveryVisits = 1;
        public int heartBase = 1;
        public int heartFast = 1;
        public int heartFavorite = 1;
    }

    /// <summary>바닥 확장 (v3-M4): sizes[i] × sizes[i] 바닥, costs[i] = 그 크기로 넓히는 코인 (0번은 시작 크기라 0).</summary>
    [Serializable]
    public class ExpansionConfig
    {
        public List<int> sizes = new List<int> { 6, 8, 10 };
        public List<int> costs = new List<int> { 0, 1500, 6000 };
        /// <summary>탑다운(2026-11-04): 가로·깊이를 따로. 비어 있으면 sizes(정사각형)를 씀.</summary>
        public List<int> widths = new List<int>();
        public List<int> depths = new List<int>();
    }

    /// <summary>조리 기구 업그레이드 (v3-M4): 레벨 1에서 시작, costs[L-1] = L → L+1 비용.</summary>
    [Serializable]
    public class StationUpgradeConfig
    {
        public List<int> costs = new List<int> { 150, 400, 1000, 2500 };
        /// <summary>레벨당 제조 시간 감소 비율 (0.1 = 레벨마다 10%씩 빨라짐).</summary>
        public float cookSpeedPerLevel = 0.1f;
        /// <summary>레벨당 메뉴 가격 증가 (그 메뉴의 첫 기구 레벨 기준). 0.2 = 레벨마다 +20%.</summary>
        public float priceBonusPerLevel = 0.2f;
        /// <summary>이 레벨부터 동시에 하나 더 만듦.</summary>
        public int extraSlotLevel = 3;
        /// <summary>이 레벨부터 하나 더 (3칸). 0이면 없음 (긴 성장 곡선, 2026-11-04).</summary>
        public int secondExtraSlotLevel = 0;
    }

    /// <summary>직원 (v3-M4): 고용하면 interval초마다 한 가지 일을 대신 함. 레벨이 오르면 빨라짐.</summary>
    [Serializable]
    public class StaffDef
    {
        public string id;
        public string nameKey;
        public string icon;
        /// <summary>serve(선반 완성품 서빙 + 할 일 없으면 빈 그릇) / start(주문표를 기구에 넣기) / dish(빈 그릇만).</summary>
        public string job;
        public int hireCost;
        /// <summary>이 직원을 쓰려면 먼저 고용해야 하는 직원 id (없으면 빈 문자열).</summary>
        public string requires;
        /// <summary>레벨별 일하는 간격(초). intervals[L-1].</summary>
        public List<float> intervals = new List<float> { 2.5f };
        /// <summary>costs[L-1] = L → L+1 비용.</summary>
        public List<int> levelCosts = new List<int>();
    }

    public static class StaffJob
    {
        public const string Serve = "serve";
        public const string Start = "start";
        /// <summary>빈 그릇 치우기 전담 (후반 손 부담 줄이기, 2026-11-04).</summary>
        public const string Dish = "dish";
    }

    /// <summary>좌석 수에 따른 도착 간격 배율 (v3-M4). 간격 = 분위기 간격 × (refSeats/좌석)^exponent, 하한 minIntervalSeconds.</summary>
    [Serializable]
    public class SeatScalingConfig
    {
        public int refSeats = 4;
        public float exponent = 0.35f;
        public float minIntervalSeconds = 0.6f;
    }

    /// <summary>
    /// 인테리어(벽지 + 바닥) 세트 (v3-M5). 그림은 export_room.py가 크기별로 만듦: 카페 room_bg_{크기}[_{id}], 집 home_bg_{id}.
    /// 테마가 있으면 그 테마 가구 bonusThemeItems개만큼 손님 가중치에 더함, atmosphere는 분위기 점수에 더함.
    /// </summary>
    [Serializable]
    public class InteriorDef
    {
        public string id;
        public string nameKey;
        public string theme;
        public int price;
        public int tokenCost;
        public int atmosphere;
        public int bonusThemeItems;
    }

    /// <summary>테마 세트 (v3-M5): 같은 공간(카페 또는 집)에 items를 모두 놓으면 완성. 카페 = 그 테마 손님 가중치 +, 집 = 아늑함 +.</summary>
    [Serializable]
    public class SetDef
    {
        public string id;
        public string nameKey;
        public string theme;
        public List<string> items = new List<string>();
        public float guestWeightBonus = 1.5f;
        public int cozyBonus = 30;
    }

    /// <summary>사장님 집 (v3-M5): 규칙 없는 꾸미기 공간. 아늑함 = 집 가구 분위기 합 → 오프라인 상한 +, 단짝이 놀러 옴.</summary>
    [Serializable]
    public class HomeConfig
    {
        public int size = 6;
        /// <summary>이 바닥 단계(0 = 6×6)부터 집이 열림. 1 = 첫 확장 뒤.</summary>
        public int unlockFloorLevel = 1;
        /// <summary>아늑함 이만큼마다 오프라인 상한 +1시간 (최대 maxBonusHours).</summary>
        public int cozyPerBonusHour = 60;
        public float maxBonusHours = 1f;
        /// <summary>단짝 방문: 집을 보고 있을 때 이 간격마다 단짝 한 명이 놀러 와 visitSeconds 동안 머묾.</summary>
        public float visitIntervalSeconds = 40f;
        public float visitSeconds = 25f;
        public List<PlacedData> startWalls = new List<PlacedData>();
    }

    /// <summary>
    /// 손님 단계적 등장 (2026-11-04): 손님 unlockStage가 지금 단계 이하면 옴. 단계 i는 카페 소문(지금까지 받은 하트 합)이 heartsNeeded[i] 이상일 때.
    /// 처음부터 24명이 다 나와 모두 같은 속도로 친해지던 문제(시뮬)를 풀고, '새 손님이 왔다'는 목표를 만든다.
    /// 친구 수로 하면 손님이 8명뿐일 때 금방 친해져 3분 만에 다음 무리가 와서, 손님 수와 무관한 누적 하트로.
    /// </summary>
    [Serializable]
    public class GuestStageConfig
    {
        public List<int> heartsNeeded = new List<int> { 0 };
    }

    [Serializable]
    public class StartConfig
    {
        public int coins = 30;
        public List<CellData> tables = new List<CellData>();
        public List<PlacedData> furniture = new List<PlacedData>();
        /// <summary>시작 테이블 세트 (2026-11-04): 테이블 + 의자를 한 번에.</summary>
        public List<PlacedData> tableSets = new List<PlacedData>();
        /// <summary>시작 벽 장식 (x = -1이면 왼쪽 벽 y번째, y = -1이면 오른쪽 벽 x번째).</summary>
        public List<PlacedData> walls = new List<PlacedData>();
    }

    [Serializable]
    public class OfflineConfig
    {
        public float efficiency = 0.1f;
        public float capHours = 4f;
        public bool requiresAutomation = true;
    }

    [Serializable]
    public class RewardedAdConfig
    {
        public float offlineMultiplier = 2f;
    }

    /// <summary>지도 시설 (2026-11-06, 사용자 "참고 게임처럼 단계가 되면 사장님 집·원두집·재료집이 열리고 누르면 들어감").
    /// 카페 양옆 지도에 서 있고, 조건이 되면 열림 → 누르면 그 기능(action)으로. 잠겨 있으면 회색 + 조건 표시.</summary>
    [Serializable]
    public class MapConfig
    {
        public List<FacilityDef> facilities = new List<FacilityDef>();
    }

    [Serializable]
    public class FacilityDef
    {
        public string id;
        public string nameKey;
        /// <summary>누르면: home(사장님 집) / roastery(원두 가게) / farm(재료 창고) / workshop(가구 공방 = 꾸미기) / staff(일꾼 사무소)</summary>
        public string action;
        /// <summary>열리는 조건: always / floor(바닥 확장 단계) / garden(정원 가꾸기 단계) / guestStage(소문 단계) / served(누적 서빙 손님 수)</summary>
        public string unlock = "always";
        public int unlockValue;
    }

    /// <summary>원두 가게 (2026-11-06): 원두 등급을 올리면 그 기구(커피머신) 메뉴 가격이 오름. 등급 0 = 기본 원두.</summary>
    [Serializable]
    public class BeanConfig
    {
        public string station = "coffee_machine";
        /// <summary>등급 1, 2, 3 …으로 올리는 코인.</summary>
        public List<int> costs = new List<int>();
        /// <summary>등급 1, 2, 3 …으로 올릴 때 드는 재화(tokenTheme) — 0이면 코인만.</summary>
        public List<int> tokenCosts = new List<int>();
        public string tokenTheme = "retro";
        /// <summary>등급마다 그 기구 메뉴 가격 +이만큼 (0.12 = +12%).</summary>
        public float priceBonusPerGrade = 0.12f;
        public List<string> gradeNameKeys = new List<string>();
    }

    /// <summary>v4 마을 밭 칸 하나: 무엇을 기르는지(텃밭 가구 id) · 어디(field/orchard) · 씨앗 코인.</summary>
    [Serializable]
    public class TownBedDef
    {
        public string crop;
        public string area;
        public int seedCoins;
        /// <summary>이 칸이 열리는 마을 단계 (마을 넓히기, 2026-11-07 — 과수원 칸은 1).</summary>
        public int stage;
    }

    /// <summary>
    /// v4 마을 넓히기 (game-design-v4 10장 5번, 2026-11-07): 소문(누적 하트)이 heartsNeeded가 되면 마을 그림의 가려진 땅이 열림.
    /// 단계마다 배경 그림이 바뀌고 손님 자리 수가 늘고, 그 단계 칸(TownBedDef.stage)이 열림.
    /// </summary>
    [Serializable]
    public class TownStageDef
    {
        public int heartsNeeded;
        /// <summary>이 단계의 마을 손님 자리 수 (town_layout 자리 순서대로 앞에서부터).</summary>
        public int spots;
        public string background;
        public string nameKey;
    }

    /// <summary>
    /// v4 공방 (game-design-v4 3장 '만들기'): 가구 하나 = 코인(가격 그대로) + 재료(테마별 하나, 가격 ingredientPerCoins마다 1개, 최대 maxIngredients)
    /// + 상위 가구는 재화 그대로 + 시간(가격 × secondsPerCoin, min~max). 한 번에 하나만 만듦. 꺼 둔 동안에도 진행(밭과 같음, 수익 아님).
    /// </summary>
    [Serializable]
    public class WorkshopConfig
    {
        public float secondsPerCoin = 0.15f;
        public float minSeconds = 20f;
        public float maxSeconds = 600f;
        public int ingredientPerCoins = 200;
        public int maxIngredients = 5;
        /// <summary>테마 → 재료 id. 테마가 없거나 목록에 없으면 defaultIngredient.</summary>
        public List<ThemeIngredient> themeIngredients = new List<ThemeIngredient>();
        public string defaultIngredient = "flour";
        /// <summary>
        /// 공방 코인 = 가구 가격 × coinMultiplier, 상위 가구 재화 = tokenCost × tokenMultiplier (2026-11-07 v4 봇 시뮬:
        /// 가격 그대로면 공방이 쓴 코인이 전체의 4%·가구 42종을 4일째에 다 만듦, 재화는 1,250 벌고 150 씀).
        /// 가구 가격은 v3와 같이 쓰는 데이터라 그대로 두고 v4 공방에서만 곱함. 재료 개수·시간은 원래 가격 기준.
        /// </summary>
        public float coinMultiplier = 1f;
        public float tokenMultiplier = 1f;
        /// <summary>상위 가구(재화가 드는 것)의 코인 배수. 0 이하면 coinMultiplier. 2026-11-07 시뮬: ×7이면 코인이 막혀 첫 상위 가구가 8일째·재화 800이 쌓임 → 상위 가구는 재화가 주 값이 되게 낮춤.</summary>
        public float premiumCoinMultiplier = 0f;
    }

    /// <summary>
    /// v4 머무는 손님 (game-design-v4 6장, 꾸미기의 보상): checkSeconds마다 자리(maxStayers)가 남으면 한 명이 옴.
    /// 후보 = 한 번이라도 건네받은(visits>0) 손님 중 카페에 좋아하는 소품(favorite 태그) 또는 테마 가구가 놓인 손님 (소품이 맞으면 favoriteWeight배).
    /// staySeconds 동안 그 가구 옆에서 쉬며 heartSeconds마다 하트 +1. 저장하지 않음(다시 찾아옴).
    /// </summary>
    [Serializable]
    public class StayConfig
    {
        public int maxStayers = 3;
        public float checkSeconds = 20f;
        public float staySeconds = 90f;
        public float heartSeconds = 30f;
        public float favoriteWeight = 3f;
    }

    [Serializable]
    public class ThemeIngredient { public string theme; public string ingredient; }

    /// <summary>v4 마을 손님·주방 (game-design-v4.md 3·5장). 'village'(v3 마을 짓기)와 다른 것.</summary>
    /// <summary>단골 축하 한 번 (2026-11-08): 소문 heartsNeeded가 되면 사장님 모자 hat을 받음.</summary>
    [Serializable]
    public class CelebrationDef
    {
        public int heartsNeeded;
        public string hat;
        public string nameKey;
    }

    /// <summary>장터(2026-11-08): 마을 stage 단계에 열려 재료를 고정 값으로 사고팖.</summary>
    [Serializable]
    public class MarketConfig
    {
        public int stage = 2;
        public List<MarketItem> items = new List<MarketItem>();
    }

    [Serializable]
    public class MarketItem
    {
        public string ingredient;
        public int buy;
        public int sell;
    }

    [Serializable]
    public class FurnitureTierDef
    {
        public int heartsNeeded;
        public string nameKey;
        public List<string> items = new List<string>();
    }

    [Serializable]
    public class WallAnchorDef
    {
        public int slot;
        public float x, y;
    }

    [Serializable]
    public class TownConfig
    {
        public bool enabled = false;
        /// <summary>v4: 손님이 마을로 와서 바람을 보여 줌(주방이 알아서 만듦). false = 운영 모드(2026-11-08 v5): 손님이 카페로 와서 주문표·기구·직원,
        /// 마을은 밭·장터·소문 목표만.</summary>
        public bool guestsInTown = true;
        /// <summary>마을에 동시에 있을 수 있는 손님 자리 수 (그림의 '바람 자리').</summary>
        public int spots = 6;
        /// <summary>빈 자리가 있을 때 새 손님이 오는 간격(초).</summary>
        public float arriveSeconds = 8f;
        /// <summary>바람을 못 들어줘도 이 시간이 지나면 그냥 돌아감 (벌점 없음).</summary>
        public float staySeconds = 150f;
        /// <summary>바람이 재료일 확률 (재료가 정의돼 있을 때). 나머지는 메뉴.</summary>
        public float ingredientWishChance = 0.3f;
        /// <summary>재료 바람을 들어줬을 때 코인 (메뉴는 메뉴 가격).</summary>
        public int ingredientWishCoins = 18;
        /// <summary>주방: 메뉴마다 쌓아 둘 수 있는 개수, 하나 만드는 시간 = 메뉴 cookSeconds × 이 배수.</summary>
        public int kitchenCap = 3;
        /// <summary>v4 거두기 (2026-11-07): 마을 밭·과수원의 고정 밭 칸. 작물은 기존 텃밭 가구(crop·growSeconds)를 그대로 씀, 씨앗은 코인.</summary>
        public List<TownBedDef> beds = new List<TownBedDef>();
        /// <summary>v4 마을 넓히기 (2026-11-07). 비어 있으면 처음부터 다 열린 마을(spots 그대로).</summary>
        public List<TownStageDef> stages = new List<TownStageDef>();
        /// <summary>v4 공방 (2026-11-07): 가구 사기 → 만들기(코인 + 재료 + 시간).</summary>
        public WorkshopConfig workshop = new WorkshopConfig();
        /// <summary>v4 머무는 손님 (2026-11-07): 카페에 좋아하는 가구가 있으면 그 손님이 들어와 곁에서 쉼.</summary>
        public StayConfig stay = new StayConfig();
        /// <summary>v4 카페 안 배경 그림에 이미 그려진 벽 장식 id — 화면에서 겹쳐 그리지 않음 (2026-11-07).</summary>
        public List<string> builtInWall = new List<string>();
        /// <summary>v4 카페 배경의 큰 창 앞 뒷벽 칸 x — 새 벽 장식을 걸 수 없음 (2026-11-07, 액자가 창틀을 덮었음).</summary>
        public List<int> windowWallSlots = new List<int>();
        /// <summary>
        /// v4 카페 벽 장식 자리 (2026-11-07, 사용자 "벽 장식 걸 자리 늘려 줘"): 뒷벽 칸 x마다 실제로 거는 곳(월드 x, 바닥선에서 위로 y).
        /// v4 배경은 창 양옆 벽판 두 개뿐이라 벽판마다 위·아래 두 자리. 없는 칸은 기본(칸 가운데, 0).
        /// </summary>
        public List<WallAnchorDef> wallAnchors = new List<WallAnchorDef>();
        /// <summary>
        /// 소문으로 공방에 들어오는 가구 묶음 (2026-11-07 둘러보기: 소문 목표가 8일째(손님 무리 3)에 끝나 그 뒤 '다음 목표'가 없었음).
        /// 묶음 안 가구는 소문이 heartsNeeded가 될 때까지 만들 수 없음(공방·꾸미기 줄에 안 보임).
        /// </summary>
        public List<FurnitureTierDef> furnitureTiers = new List<FurnitureTierDef>();
        public MarketConfig market = new MarketConfig();
        /// <summary>단골 축하(2026-11-08): 마지막 가구 묶음 뒤 소문 목표 — 사장님 모자, 그 뒤 celebrationEvery마다 테마 재화 선물.</summary>
        public List<CelebrationDef> celebrations = new List<CelebrationDef>();
        public int celebrationEvery = 1500;
        public int celebrationTokens = 15;
        public float kitchenSecondsFactor = 2.5f;
        /// <summary>레시피 재료 1개로 만드는 수 (2026-11-08, 봇 시뮬로 1 → 2).</summary>
        public int recipeServings = 1;
        /// <summary>마을 밭 한 번 수확 수 (0 = garden.harvestBase). 2026-11-08 레시피 재료로 재료가 모자라 3.</summary>
        public int harvest;
        /// <summary>
        /// 기구 레벨의 메뉴 값 보너스를 마을 건네기에 얼마나 쓸지 (1 = v3 그대로, 0 = 안 씀). 2026-11-07 v4 봇 시뮬: 남는 코인 60%가
        /// 기구 올리기 → 메뉴 값↑ → 수입↑ 순환으로 감. 기획 v4 '기구는 메뉴 해금과 만드는 속도로만'에 맞춰 v4는 0, 대신 주방이 빨라짐.
        /// </summary>
        public float stationPriceBonusScale = 1f;
    }

    /// <summary>마을 가꾸기 (2026-11-05, 사용자 "후반 코인 쓸 곳"): 정원 아래 마을의 공사터에 건물을 차례로 지음. 코인만, 분위기 조금.</summary>
    [Serializable]
    public class VillageConfig
    {
        /// <summary>짓는 순서대로. 그림 = Sprites/Furniture/v_{id}, 자리 = sprite_layout.rooms[].village[순서].</summary>
        public List<VillageProjectDef> projects = new List<VillageProjectDef>();
        /// <summary>가게 창에 '마을' 줄이 보이기 시작하는 바닥 확장 단계(0 = 처음부터). 너무 일찍 보이면 코인이 엉뚱하게 빠짐.</summary>
        public int unlockFloorLevel = 2;
    }

    [Serializable]
    public class VillageProjectDef
    {
        public string id;
        public string nameKey;
        public int cost;
        public int atmosphere;
    }

    /// <summary>정원 가꾸기 (C안, 2026-11-05): 단계마다 빈터가 열리고 정원 가구를 놓음 → 분위기·테마에 더해짐.</summary>
    [Serializable]
    public class GardenConfig
    {
        /// <summary>단계별 열린 빈터 수 (1단계부터). 예: [2, 4, 6].</summary>
        public List<int> plotsPerLevel = new List<int>();
        /// <summary>단계별 비용 (1단계로 가는 비용부터). 예: [600, 2500, 8000].</summary>
        public List<int> costs = new List<int>();
        // 빈터 다듬기 (2026-11-05, 시뮬: 후반 코인·재화가 남아돎 → 쓸 곳). 레벨은 빈터에 붙음(가구를 바꿔도 그대로).
        /// <summary>Lv2,3,4,5로 올리는 코인 비용.</summary>
        public List<int> plotLevelCoins = new List<int>();
        /// <summary>Lv2,3,4,5로 올릴 때 드는 재화 수 (놓인 정원 가구의 테마, 테마 없으면 가장 많은 재화).</summary>
        public List<int> plotLevelTokens = new List<int>();
        /// <summary>레벨마다 놓인 정원 가구 분위기 배율 + (예: 0.5 → Lv5 = 3배).</summary>
        public float atmosPerLevel = 0.5f;
        /// <summary>정원 선물: 손님 테마와 같은 정원 가구 레벨 합 × 이 값 = 다 먹고 떠날 때 정원에서 쉬며 하트 +1 확률 (테마 없는 가구는 모든 손님에게).</summary>
        public float giftChancePerLevel = 0.05f;
        public float giftChanceMax = 0.5f;
        public int giftHearts = 1;
        // 텃밭 (2026-11-05)
        /// <summary>한 번 수확 = harvestBase + (빈터 레벨 − 1).</summary>
        public int harvestBase = 2;
        /// <summary>재료가 들어간 메뉴를 서빙하면 재료 1개를 써서 가격 +이만큼(0.5 = 50%)·하트 +ingredientHearts. 재료가 없어도 주문은 그대로.</summary>
        public float ingredientPriceBonus = 0.5f;
        public int ingredientHearts = 1;
        public List<IngredientDef> ingredients = new List<IngredientDef>();
    }

    /// <summary>텃밭 재료 (2026-11-05): 들어가는 메뉴 목록.</summary>
    [Serializable]
    public class IngredientDef
    {
        public string id;
        public string nameKey;
        public string icon;
        public List<string> menus = new List<string>();
    }

    [Serializable]
    public class GameConfig
    {
        /// <summary>바닥 크기 기본값 (expansion이 비어 있을 때만 씀).</summary>
        public GridConfig grid = new GridConfig();
        public ExpansionConfig expansion = new ExpansionConfig();
        public StationUpgradeConfig stationUpgrade = new StationUpgradeConfig();
        public List<StaffDef> staff = new List<StaffDef>();
        /// <summary>왼쪽 벽에도 벽 장식을 걸 수 있는지 (쿼터뷰 = true, 탑다운 = 뒷벽만이라 false).</summary>
        public bool sideWalls = true;
        /// <summary>'좋아하는 소품 근처' 판정 반경 (1 = 좌석 주변 3×3). v3-M3에서 사용.</summary>
        public int favoriteRadius = 1;
        public GuestConfig guest = new GuestConfig();
        public ServiceConfig service = new ServiceConfig();
        public AtmosphereConfig atmosphere = new AtmosphereConfig();
        public SeatScalingConfig seatScaling = new SeatScalingConfig();
        public List<InteriorDef> interiors = new List<InteriorDef>();
        public List<SetDef> sets = new List<SetDef>();
        public HomeConfig home = new HomeConfig();
        public GardenConfig garden = new GardenConfig();
        public VillageConfig village = new VillageConfig();
        /// <summary>v4 마을 (2026-11-06, game-design-v4.md): 손님 바람·주방·건네기. enabled=false면 v3 그대로.</summary>
        public TownConfig town = new TownConfig();
        public MapConfig map = new MapConfig();
        public BeanConfig beans = new BeanConfig();
        public RushConfig rush = new RushConfig();
        public AffectionConfig affection = new AffectionConfig();
        public GuestStageConfig guestStages = new GuestStageConfig();
        /// <summary>가구 효과의 한계 (상위 가구를 많이 놓아도 이 아래/위로는 안 감).</summary>
        public float minEatSeconds = 4f;
        public float maxFastServeSeconds = 30f;
        /// <summary>손님 등장 가중치 = 1 + (그 손님 테마의 가구 수 × 이 값) (v3-M2).</summary>
        public float themeWeightPerItem = 0.6f;
        public StartConfig start = new StartConfig();
        /// <summary>운영 모드(v5) 가게 값 배수 — 꾸미기를 코인 목표로 (2026-11-08 OpsPlaySim: 14일에 번 175만 중 가구 6,400).</summary>
        public ShopConfig shop = new ShopConfig();
        /// <summary>v5 영업 한 판 (docs/game-design-v5.md). enabled면 v3 손님·주문표 대신.</summary>
        public ShiftConfig shift = new ShiftConfig();
        /// <summary>v6 '마을 속 카페' 배경 (2026-11-09). 켜면 바닥 크기·카운터 기구 칸이 이 그림 기준.</summary>
        public CafeV6Config cafeV6 = new CafeV6Config();
        public OfflineConfig offline = new OfflineConfig();
        public RewardedAdConfig rewardedAd = new RewardedAdConfig();
    }

    /// <summary>
    /// 운영 모드 가게 값 = 데이터 가격 × 배수. 의자·테이블·테이블 세트(좌석 = 손님·소문)는 그대로 두어 템포를 안 건드리고,
    /// 보기 좋은 것(장식·벽·테이블 소품·정원·벽지)만 올림. 마을 모드(v4)는 공방 값(workshop)을 그대로 씀.
    /// </summary>
    [Serializable]
    public class ShopConfig
    {
        public float decorMultiplier = 1f;
        public float premiumMultiplier = 1f;
        public float interiorMultiplier = 1f;
        /// <summary>되팔기: 보관함의 가구를 지금 가게 코인 값 × 이 비율로 팖 (재화는 안 돌려줌). 카페가 꽉 차면 싼 걸 팔고 더 좋은 걸 들임.</summary>
        public float sellRatio = 0.5f;
        /// <summary>
        /// v6 영업 모드 가게 값 배수 (2026-11-10). 영업 한 판이 300~500코인이라 운영 모드 배수(70)면 가장 싼 장식이 2,100 = 6판 —
        /// 3판부터 넓히기(4,000)까지 살 게 없었음 (40판 봇 시뮬). 0 이하면 위 배수를 그대로 씀.
        /// </summary>
        public float shiftDecorMultiplier = 0f;
        public float shiftPremiumMultiplier = 0f;
    }

    /// <summary>v6 영업 (2026-11-09 1분 확인판, docs/game-design-v6.md). 시간은 초, 거리는 칸.</summary>
    [Serializable]
    public class ShiftConfig
    {
        public bool enabled;
        public float shiftSeconds = 90f;
        /// <summary>손님 오는 템포 (기획 v6 4-5 표): 구간마다 every초에 groupMin~groupMax명. 구간 밖 = 새 손님 없음(마무리).</summary>
        public List<ShiftWave> waves = new List<ShiftWave>();
        public int doorSlots = 3;
        public float guestCellsPerSecond = 3f;
        /// <summary>화면이 도착을 알려 줄 때, 걷는 시간이 지나고도 이만큼은 기다려 줌 (정원 길이 김).</summary>
        public float walkInGrace = 12f;
        /// <summary>인내심 (문 앞에 온 순간부터). 다 닳으면 그냥 감 — 벌점 없음, 콤보만 끊김.</summary>
        public float patienceSeconds = 30f;
        /// <summary>남은 비율이 이 이상이면 초록, patienceRed 미만이면 빨강.</summary>
        public float patienceGreen = 0.55f;
        public float patienceRed = 0.25f;
        /// <summary>좋아하는 소품 곁에 앉은 손님의 인내심 배수.</summary>
        public float favoritePatience = 1.3f;
        public float eatSeconds = 8f;
        public float ownerCellsPerSecond = 3.2f;
        public float actionSeconds = 0.25f;
        public int hands = 2;
        // ---- 음료 내리기 (꾹 누르면 차오름, 1 = 잔 가득)
        public float pourPerSecond = 0.5f;
        public float pourLine = 0.75f;
        public float pourPerfectBand = 0.05f;
        public float pourGoodBand = 0.2f;
        public float pourOverflow = 1f;
        public float pourSpillSeconds = 0.6f;
        /// <summary>기구 레벨 (2026-11-10, 기획 v6 6장): 머신 레벨마다 완벽 폭이 이만큼 넓어짐(상한 pourPerfectBandMax), 오븐 레벨은 주방 시간을 줄임(stationUpgrade.cookSpeedPerLevel).</summary>
        public float pourBandPerLevel = 0f;
        public float pourPerfectBandMax = 0.12f;
        public string machineStation = "coffee_machine";
        public string kitchenStation = "oven";
        /// <summary>영업 사이 안내(GameSession.ShiftHint): 자리가 hintSeats보다 적으면 이 테이블 세트를 권함.</summary>
        public string hintSet = "table_set2";
        public int hintSeats = 8;
        /// <summary>넓힐 때마다 권하는 자리 수를 이만큼 늘림 (2026-11-17 '안내만 따르는 봇': 넓혀도 자리 8에서 멈춰 넓힌 카페가 비었음).</summary>
        public int hintSeatsPerFloor = 4;
        /// <summary>테마 재화를 안 씀 (기획 v6 8장 '재화는 코인 하나'): 상위 가구도 코인만, 손님이 재화를 안 줌.</summary>
        public bool coinsOnly = false;
        // ---- 주방 (자동)
        public int kitchenSlots = 2;
        public int pickupSlots = 4;
        // ---- 팁 = 가격 × tipRate × 정확도 × (1 + min(comboTipMax, comboTipStep × 콤보)) × 인내심 색
        public float tipRate = 0.5f;
        public float perfectAccuracy = 1.5f;
        public float goodAccuracy = 1f;
        public float yellowTip = 0.5f;
        public float comboTipStep = 0.1f;
        public float comboTipMax = 1f;
        /// <summary>큰 이펙트(색종이)가 터지는 콤보.</summary>
        public List<int> comboFx = new List<int>();
        /// <summary>별 1·2·3에 필요한 그 영업의 코인 (starGoals가 꺼져 있을 때만).</summary>
        public List<int> starCoins = new List<int>();
        /// <summary>별 = 목표 3개 (2026-11-10): 코인 기준은 3판부터 늘 별 3이라 목표가 못 됐음. 솜씨만 재서 기구·장식으로 벌이가 늘어도 그대로.</summary>
        public ShiftStarGoals starGoals = new ShiftStarGoals();
        /// <summary>영업에 나오는 직원 (id는 config.staff의 id — 고용·레벨·값은 거기 것을 씀).</summary>
        public List<ShiftStaffDef> staff = new List<ShiftStaffDef>();
        /// <summary>직원 빠르기 = 사장님 × min(staffSpeedMax, staffSpeedRatio + staffSpeedPerLevel × (레벨 − 1)). 사장님보다 빨라지지 않음.</summary>
        public float staffSpeedRatio = 0.6f, staffSpeedPerLevel = 0.05f, staffSpeedMax = 0.9f;
        public float staffActionSeconds = 0.5f;
        /// <summary>바리스타 보조가 음료 한 잔을 내리는 시간 (레벨 1 기준).</summary>
        public float baristaSeconds = 6f;
        /// <summary>직원이 건넨 주문의 팁 배수 (콤보 배율 없이).</summary>
        public float staffTipRate = 0.5f;
        /// <summary>
        /// 영업 모드의 소문 목표 (2026-11-11 2주 봇): 예전 값(가구 묶음 3,300 · 5,600 · 8,000, 모자 10,000~)은 마을 모드 소문 속도 기준이라
        /// 영업 모드(2주에 약 4,800)에선 가구 18종과 모자가 2주 안에 안 열렸음. 비어 있으면 예전 값.
        /// tierHearts[i] = config.town.furnitureTiers[i]가 열리는 소문 · celebrationHearts[i] = i번째 축하(모자), 그 뒤로는 celebrationEvery마다 코인 선물.
        /// </summary>
        public List<int> tierHearts = new List<int>();
        public List<int> celebrationHearts = new List<int>();
        public int celebrationEvery = 1200;
        public int celebrationCoins = 500;
        /// <summary>바닥 단계별 손님 오는 간격 배수 (넓힌 카페일수록 자주 옴). 비면 1.</summary>
        public List<float> floorArrival = new List<float>();
        /// <summary>오늘 메뉴판: pour = 사장님이 내림, 아니면 주방이 kitchenSeconds초에 만들어 픽업대에. ingredient가 있으면 '특별 메뉴'(재료 1개씩 씀).</summary>
        public List<ShiftMenu> menus = new List<ShiftMenu>();
        /// <summary>오늘의 특별 메뉴가 있고 재료가 남았을 때 손님이 그걸 시킬 확률.</summary>
        public float specialChance = 0.35f;
        // ---- 정원 (2026-11-09, 기획 v6 '재료·수확'): 영업과 영업 사이에 심고 거둠. 실제 시간이 아니라 영업 판 수로 자람
        public int plots = 3;
        /// <summary>재료 하나당 최대 보관 수 (쌓이기만 하지 않게).</summary>
        public int ingredientCap = 5;
        public List<ShiftCrop> crops = new List<ShiftCrop>();
        /// <summary>카운터 (뒷벽 줄): role = machine(커피 머신) · pickup(픽업대) · kitchen(주방 담당 자리). 그 칸엔 가구를 못 놓음.</summary>
        public List<ShiftStationSpot> stations = new List<ShiftStationSpot>();
    }

    [Serializable]
    public class ShiftStarGoals
    {
        public bool enabled;
        /// <summary>그냥 간 손님이 이 수 이하.</summary>
        public int maxMissed = 1;
        /// <summary>최고 콤보가 이 수 이상.</summary>
        public int combo = 6;
        /// <summary>완벽하게 내린 잔이 이 수 이상.</summary>
        public int perfects = 4;
    }

    [Serializable]
    public class ShiftStaffDef
    {
        public string id;
        public string job;
        public string look;
        /// <summary>영업 모드 가게에 보일 이름 (없으면 config.staff의 이름).</summary>
        public string nameKey;
    }

    /// <summary>v6 '마을 속 카페' (tools/design/gem_cafe_v6.py → Data/cafe_v6.json을 build_v3_data.py가 옮김).</summary>
    [Serializable]
    public class CafeV6Config
    {
        public bool enabled;
        /// <summary>넓히기 단계별 바닥 줄 수 (가로는 7 고정).</summary>
        public List<int> depths = new List<int>();
        /// <summary>배경에 그려진 카운터 위 기구 → 영업 기구 칸.</summary>
        public List<ShiftStationSpot> stations = new List<ShiftStationSpot>();
        /// <summary>배경 카운터 앞판이 덮는 칸 (못 걷고 가구도 못 놓음).</summary>
        public List<CellData> blocked = new List<CellData>();
        /// <summary>영업 시작 뒤 이 초부터 해 질 녘으로 바뀌기 시작해 duskFull초에 다 바뀜.</summary>
        public float duskFrom = 50f, duskFull = 72f;
    }

    [Serializable]
    public class ShiftWave
    {
        public string id;
        public float from;
        public float to;
        public float every = 8f;
        /// <summary>구간이 시작되고 첫 무리까지.</summary>
        public float firstAfter = 1f;
        public int groupMin = 1;
        public int groupMax = 1;
        public bool rush;
    }

    [Serializable]
    public class ShiftMenu
    {
        public string id;
        public bool pour;
        public float kitchenSeconds = 5f;
        /// <summary>특별 메뉴 재료 (비어 있으면 기본 메뉴 — 늘 팖).</summary>
        public string ingredient;
        public bool IsSpecial => !string.IsNullOrEmpty(ingredient);
        /// <summary>내리는 잔에 차오르는 색 (#RRGGBB, 음료만). 비면 커피색 — 무슨 음료를 내리는지 색으로도 보이게 (2026-11-11).</summary>
        public string cupColor;
        /// <summary>이 소문(누적 하트)부터 메뉴판에 오름 (2026-11-11 새 메뉴 해금). 0 = 처음부터.</summary>
        public int unlockHearts;
    }

    [Serializable]
    public class ShiftCrop
    {
        /// <summary>그림 id (Sprites/Furniture/{id}_s0..s2, 다 자라면 {id}).</summary>
        public string id;
        public string nameKey;
        public string ingredient;
        /// <summary>익기까지 영업 판 수.</summary>
        public int shifts = 2;
        public int yield = 3;
        public int seedCost = 40;
    }

    [Serializable]
    public class ShiftStationSpot
    {
        public string station;
        public string role;
        public int x;
        public int y;
        /// <summary>
        /// 배경 그림에서 잰 기구 자리 (v6 '마을 속 카페', 월드 px, 0 = 칸 기준): ax = 그림 가운데 x · top = 칸 가운데에서 그림 윗끝까지 · hw = 누르는 반폭.
        /// 그림의 오븐·빈 카운터가 칸 눈금과 반 칸씩 어긋나, 게이지·음식·누르는 자리는 칸이 아니라 이 값으로 그림 (2026-11-11).
        /// </summary>
        public float ax, top, hw;
    }

    [Serializable]
    public class MenuDef
    {
        public string id;
        public string nameKey;
        public int price;
        /// <summary>만드는 조리 기구 id.</summary>
        public string station;
        public float cookSeconds = 4f;
        /// <summary>레시피(상위 메뉴): 첫 기구 다음에 차례로 거치는 단계. 비어 있으면 1단계 메뉴.</summary>
        public List<RecipeStep> steps = new List<RecipeStep>();
        public int unlockStage;
        /// <summary>v4 레시피 재료(2026-11-08): 마을 주방이 하나 만들기 시작할 때 창고에서 1개 씀. 비어 있으면 재료 없이.</summary>
        public string ingredient;

        public int StepCount => 1 + (steps?.Count ?? 0);
        public string StationAt(int step) => step <= 0 || steps == null || step > steps.Count ? station : steps[step - 1].station;
        public float SecondsAt(int step) => step <= 0 || steps == null || step > steps.Count ? cookSeconds : steps[step - 1].seconds;
    }

    [Serializable]
    public class RecipeStep
    {
        public string station;
        public float seconds = 3f;
    }

    [Serializable]
    public class MenuList
    {
        public List<MenuDef> menus = new List<MenuDef>();
    }

    [Serializable]
    public class StationDef
    {
        public string id;
        public string nameKey;
        /// <summary>UI 아이콘 이름 (Sprites/Icons).</summary>
        public string icon;
        /// <summary>동시에 만들 수 있는 개수.</summary>
        public int slots = 1;
        /// <summary>0 = 처음부터 있음. 그 밖에는 코인으로 사서 들임 (그 기구를 쓰는 메뉴가 해금됨).</summary>
        public int price;
    }

    [Serializable]
    public class StationList
    {
        public List<StationDef> stations = new List<StationDef>();
    }

    public static class FurnitureKind
    {
        public const string Table = "table";
        public const string Seat = "seat";
        public const string Decor = "decor";
        /// <summary>벽에 거는 장식 (바닥을 차지하지 않음, v3-M5).</summary>
        public const string Wall = "wall";
        /// <summary>테이블 위 작은 소품 (테이블 하나에 하나, v3-M5).</summary>
        public const string Tabletop = "tabletop";
        /// <summary>정원 빈터에 놓는 바깥 가구 (C안, 2026-11-05). 바닥·벽에는 못 놓음.</summary>
        public const string Garden = "garden";
    }

    [Serializable]
    public class FurnitureDef
    {
        public string id;
        public string nameKey;
        /// <summary>table / seat / decor (FurnitureKind).</summary>
        public string kind = FurnitureKind.Decor;
        /// <summary>소품 태그 (손님이 좋아하는 것). 없으면 빈 문자열.</summary>
        public string tag;
        /// <summary>테마 forest / ocean / retro. 없으면 빈 문자열.</summary>
        public string theme;
        public int price;
        /// <summary>분위기 점수 — 놓여 있으면 카페 전체 분위기에 더해짐 (v3-M2).</summary>
        public int atmosphere;
        /// <summary>상위 가구: 코인과 함께 드는 테마 재화(이 가구 theme의 재화) 수. 0이면 기본 가구.</summary>
        public int tokenCost;
        /// <summary>상위 가구 특수 효과: eat_seconds(식사 시간 −) / fast_serve_seconds(빠른 서빙 시간 +) / dish_tip(그릇 팁 +). 놓인 수만큼 더함.</summary>
        public string effect;
        public float effectValue;
        public int unlockStage;

        public bool IsPremium => tokenCost > 0;

        /// <summary>테이블 세트 (kind=table): 테이블과 함께 놓이는 의자 (의자 가구 id, 테이블 기준 칸 차이). 비어 있으면 테이블만.</summary>
        public List<SetSeat> chairs = new List<SetSeat>();
        /// <summary>세트가 더 차지하는 테이블 칸 (긴 테이블, 탑다운 2026-11-04). 테이블 기준 dx, dy.</summary>
        public List<SetSeat> extraTables = new List<SetSeat>();
        public bool IsTableSet => IsTable && ((chairs != null && chairs.Count > 0) || (extraTables != null && extraTables.Count > 0));

        public bool IsTable => kind == FurnitureKind.Table;
        public bool IsSeat => kind == FurnitureKind.Seat;
        public bool IsWall => kind == FurnitureKind.Wall;
        public bool IsGarden => kind == FurnitureKind.Garden;
        // 텃밭 (2026-11-05): 정원 빈터에 놓는 재배 밭. 심기(씨앗) → growSeconds 뒤 수확 → 재료(crop)
        /// <summary>수확하면 얻는 재료 id (비어 있으면 재배 밭이 아님).</summary>
        public string crop;
        public float growSeconds;
        /// <summary>씨앗 값: seedTokens면 이 가구 테마의 재화, 아니면 코인.</summary>
        public int seedCost;
        public bool seedTokens;
        public bool IsCrop => IsGarden && !string.IsNullOrEmpty(crop);
        public bool IsTabletop => kind == FurnitureKind.Tabletop;
        /// <summary>바닥 칸에 놓는 것 (테이블·좌석·장식).</summary>
        public bool IsFloor => !IsWall && !IsTabletop;
    }

    [Serializable]
    public class FurnitureList
    {
        public List<FurnitureDef> furniture = new List<FurnitureDef>();
    }

    [Serializable]
    public class GuestDef
    {
        public string id;
        public string species;
        public string nameKey;
        /// <summary>forest / ocean / retro — 2단계부터 주는 테마 재화 (v3-M3).</summary>
        public string theme;
        /// <summary>좋아하는 소품 태그 — 근처에 있으면 하트 +1 (v3-M3).</summary>
        public string favorite;
        public int unlockStage;
    }

    [Serializable]
    public class GuestList
    {
        public List<GuestDef> guests = new List<GuestDef>();
    }

    [Serializable]
    public class TextEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class TextList
    {
        public List<TextEntry> entries = new List<TextEntry>();
    }

    [Serializable]
    public class SetSeat
    {
        public string id;
        public int dx;
        public int dy;
    }

    public static class FurnitureEffect
    {
        public const string EatSeconds = "eat_seconds";
        public const string FastServeSeconds = "fast_serve_seconds";
        public const string DishTip = "dish_tip";
    }

    /// <summary>게임 전체 데이터 묶음. 로딩은 Unity 쪽(GameDataLoader)이 담당한다.</summary>
    public class GameDatabase
    {
        public GameConfig Config;
        public List<MenuDef> Menus;
        public List<StationDef> Stations;
        public List<FurnitureDef> Furniture;
        public List<GuestDef> Guests;
        public TextTable Texts;

        private readonly Dictionary<string, FurnitureDef> _furnitureById = new Dictionary<string, FurnitureDef>();
        private readonly Dictionary<string, GuestDef> _guestById = new Dictionary<string, GuestDef>();

        public GameDatabase(GameConfig config, List<MenuDef> menus, List<StationDef> stations,
            List<FurnitureDef> furniture, List<GuestDef> guests, TextTable texts)
        {
            Config = config ?? new GameConfig();
            Menus = menus ?? new List<MenuDef>();
            Stations = stations ?? new List<StationDef>();
            Furniture = furniture ?? new List<FurnitureDef>();
            Guests = guests ?? new List<GuestDef>();
            Texts = texts ?? new TextTable(null);
            foreach (var f in Furniture) _furnitureById[f.id] = f;
            foreach (var g in Guests) _guestById[g.id] = g;
        }

        public FurnitureDef GetFurniture(string id) =>
            id != null && _furnitureById.TryGetValue(id, out var def) ? def : null;

        public GuestDef GetGuest(string id) =>
            id != null && _guestById.TryGetValue(id, out var def) ? def : null;

        public StationDef GetStation(string id) => Stations.Find(s => s.id == id);
    }

    /// <summary>키 → 문구. 코드에 문구를 직접 쓰지 않기 위한 텍스트 테이블.</summary>
    public class TextTable
    {
        private readonly Dictionary<string, string> _map = new Dictionary<string, string>();

        public TextTable(IEnumerable<TextEntry> entries)
        {
            if (entries == null) return;
            foreach (var e in entries)
            {
                if (!string.IsNullOrEmpty(e.key)) _map[e.key] = e.value;
            }
        }

        /// <summary>없는 키는 키 자체를 돌려줘서 화면에서 바로 눈에 띄게 한다.</summary>
        public string Get(string key) => key != null && _map.TryGetValue(key, out var v) ? v : key;

        public bool Has(string key) => key != null && _map.ContainsKey(key);
    }
}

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
        public float eatSeconds = 10f;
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
    /// 단계 = levelHearts에서 누적 하트가 넘은 마지막 칸 (0 → 1단계 처음 보는 손님, 15 → 2단계 친구, 80 → 3단계 단짝).
    /// </summary>
    [Serializable]
    public class AffectionConfig
    {
        public List<int> levelHearts = new List<int> { 0, 15, 80 };
        /// <summary>그 단계에서 방문(서빙)마다 주는 테마 재화 수. 1단계 0, 2단계 1, 3단계 2.</summary>
        public List<int> tokensPerVisit = new List<int> { 0, 1, 2 };
        public int heartBase = 1;
        public int heartFast = 1;
        public int heartFavorite = 1;
    }

    [Serializable]
    public class StartConfig
    {
        public int coins = 30;
        public List<CellData> tables = new List<CellData>();
        public List<PlacedData> furniture = new List<PlacedData>();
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

    [Serializable]
    public class GameConfig
    {
        public GridConfig grid = new GridConfig();
        /// <summary>'좋아하는 소품 근처' 판정 반경 (1 = 좌석 주변 3×3). v3-M3에서 사용.</summary>
        public int favoriteRadius = 1;
        public GuestConfig guest = new GuestConfig();
        public ServiceConfig service = new ServiceConfig();
        public AtmosphereConfig atmosphere = new AtmosphereConfig();
        public RushConfig rush = new RushConfig();
        public AffectionConfig affection = new AffectionConfig();
        /// <summary>가구 효과의 한계 (상위 가구를 많이 놓아도 이 아래/위로는 안 감).</summary>
        public float minEatSeconds = 4f;
        public float maxFastServeSeconds = 30f;
        /// <summary>손님 등장 가중치 = 1 + (그 손님 테마의 가구 수 × 이 값) (v3-M2).</summary>
        public float themeWeightPerItem = 0.6f;
        public StartConfig start = new StartConfig();
        public OfflineConfig offline = new OfflineConfig();
        public RewardedAdConfig rewardedAd = new RewardedAdConfig();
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

        public bool IsTable => kind == FurnitureKind.Table;
        public bool IsSeat => kind == FurnitureKind.Seat;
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

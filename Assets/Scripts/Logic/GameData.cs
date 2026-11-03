using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    // JSON(Assets/Resources/Data)과 1:1로 대응하는 데이터 클래스.
    // Unity JsonUtility가 읽을 수 있도록 public 필드 + [Serializable]만 사용한다.

    [Serializable]
    public class CellData
    {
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
        public float eatSeconds = 40f;
        public float arrivalDelaySeconds = 8f;
        public float autoSeatSeconds = 5f;
    }

    [Serializable]
    public class TasteConfig
    {
        public float tipBonusPerMatch = 0.15f;
    }

    [Serializable]
    public class ManualCraftConfig
    {
        public int tapsPerMenu = 6;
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
    public class ExpansionConfig
    {
        public int costCoins = 12000;
        public int requiredRegulars = 3;
        public int prototypeRequiredRegulars = 2;
    }

    /// <summary>v2: 테이블도 가구처럼 자유롭게 놓는다. 놓을 수 있는 개수 = 시작 개수 + 확장 보너스.</summary>
    [Serializable]
    public class TableConfig
    {
        public int startLimit = 2;
        public int expansionBonus = 2;
    }

    [Serializable]
    public class GameConfig
    {
        public GridConfig grid = new GridConfig();
        public int seatZoneRadius = 1;
        public List<CellData> initialSeats = new List<CellData>();
        public List<CellData> expansionSeats = new List<CellData>();
        public GuestConfig guest = new GuestConfig();
        public TasteConfig taste = new TasteConfig();
        public ManualCraftConfig manualCraft = new ManualCraftConfig();
        public OfflineConfig offline = new OfflineConfig();
        public RewardedAdConfig rewardedAd = new RewardedAdConfig();
        public ExpansionConfig expansion = new ExpansionConfig();
        public TableConfig tables = new TableConfig();
        public int startCoins;
    }

    [Serializable]
    public class MenuDef
    {
        public string id;
        public string nameKey;
        public int price;
        public int unlockStage;
    }

    [Serializable]
    public class MenuList
    {
        public List<MenuDef> menus = new List<MenuDef>();
    }

    [Serializable]
    public class UpgradeLevel
    {
        public int level;
        public int cost;
        /// <summary>0이면 자동화 없음.</summary>
        public float autoCraftSeconds;
        public float priceMultiplier = 1f;
    }

    [Serializable]
    public class UpgradeList
    {
        public List<UpgradeLevel> levels = new List<UpgradeLevel>();
    }

    [Serializable]
    public class FurnitureDef
    {
        public string id;
        public string nameKey;
        /// <summary>소품 태그. 없으면 빈 문자열.</summary>
        public string tag;
        /// <summary>테마. 없으면 빈 문자열.</summary>
        public string theme;
        /// <summary>+활기 / −조용</summary>
        public int noise;
        /// <summary>+밝음 / −아늑</summary>
        public int light;
        public int price;
        public int unlockStage;
    }

    [Serializable]
    public class FurnitureList
    {
        public List<FurnitureDef> furniture = new List<FurnitureDef>();
    }

    [Serializable]
    public class GuestTastes
    {
        /// <summary>소품 태그 (cushion, book ...)</summary>
        public string prop;
        /// <summary>lively | quiet | bright | cozy</summary>
        public string mood;
        /// <summary>forest | ocean | retro</summary>
        public string theme;
    }

    [Serializable]
    public class GuestDef
    {
        public string id;
        public string species;
        public string nameKey;
        public bool tutorial;
        public GuestTastes tastes = new GuestTastes();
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

    /// <summary>게임 전체 데이터 묶음. 로딩은 Unity 쪽(GameDataLoader)이 담당한다.</summary>
    public class GameDatabase
    {
        public GameConfig Config;
        public List<MenuDef> Menus;
        public List<UpgradeLevel> Upgrades;
        public List<FurnitureDef> Furniture;
        public List<GuestDef> Guests;
        public TextTable Texts;

        private Dictionary<string, FurnitureDef> _furnitureById;
        private Dictionary<string, GuestDef> _guestById;

        public GameDatabase(GameConfig config, List<MenuDef> menus, List<UpgradeLevel> upgrades,
            List<FurnitureDef> furniture, List<GuestDef> guests, TextTable texts)
        {
            Config = config;
            Menus = menus;
            Upgrades = upgrades;
            Furniture = furniture;
            Guests = guests;
            Texts = texts ?? new TextTable(null);
            _furnitureById = new Dictionary<string, FurnitureDef>();
            foreach (var f in furniture) _furnitureById[f.id] = f;
            _guestById = new Dictionary<string, GuestDef>();
            foreach (var g in guests) _guestById[g.id] = g;
        }

        public FurnitureDef GetFurniture(string id)
        {
            FurnitureDef def;
            return id != null && _furnitureById.TryGetValue(id, out def) ? def : null;
        }

        public GuestDef GetGuest(string id)
        {
            GuestDef def;
            return id != null && _guestById.TryGetValue(id, out def) ? def : null;
        }

        public IReadOnlyDictionary<string, FurnitureDef> FurnitureById => _furnitureById;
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
        public string Get(string key)
        {
            string v;
            return key != null && _map.TryGetValue(key, out v) ? v : key;
        }

        public bool Has(string key) => key != null && _map.ContainsKey(key);
    }
}

using System;
using System.IO;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>게임 시간. 디버그 배속과 오프라인 테스트를 위해 Unity 시간을 감싼다.</summary>
    public interface ITimeProvider
    {
        float Speed { get; set; }
        float DeltaTime { get; }
        long UnixNow { get; }
    }

    public class UnityTimeProvider : ITimeProvider
    {
        public float Speed { get; set; } = 1f;
        public float DeltaTime => Time.unscaledDeltaTime * Speed;
        public long UnixNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>Resources/Data의 JSON을 읽어 GameDatabase를 만든다.</summary>
    public static class GameDataLoader
    {
        private static T Read<T>(string name) where T : new()
        {
            var asset = Resources.Load<TextAsset>("Data/" + name);
            if (asset == null)
            {
                Debug.LogError($"[오늘의 단골] 데이터 파일을 찾을 수 없어요: Resources/Data/{name}.json");
                return new T();
            }
            return JsonUtility.FromJson<T>(asset.text);
        }

        public static GameDatabase Load()
        {
            var config = Read<GameConfig>("config");
            var menus = Read<MenuList>("menus").menus;
            var stations = Read<StationList>("stations").stations;
            var furniture = Read<FurnitureList>("furniture").furniture;
            var guests = Read<GuestList>("guests").guests;
            var texts = new TextTable(Read<TextList>("texts_ko").entries);
            return new GameDatabase(config, menus, stations, furniture, guests, texts);
        }
    }

    /// <summary>로컬 저장 (persistentDataPath/save.json).</summary>
    public static class SaveSystem
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static void Save(SaveData data)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[오늘의 단골] 저장 실패: " + e.Message);
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[오늘의 단골] 불러오기 실패, 새로 시작해요: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}

using System.Collections.Generic;

namespace TodayDangol.Logic
{
    public enum TasteFamily
    {
        Prop,
        Mood,
        Theme
    }

    public class TasteResult
    {
        public bool Prop;
        public bool Mood;
        public bool Theme;

        public int MatchCount => (Prop ? 1 : 0) + (Mood ? 1 : 0) + (Theme ? 1 : 0);
        public bool AllMatched => Prop && Mood && Theme;

        public bool Get(TasteFamily f)
        {
            switch (f)
            {
                case TasteFamily.Prop: return Prop;
                case TasteFamily.Mood: return Mood;
                default: return Theme;
            }
        }
    }

    /// <summary>
    /// 취향 판정 (자리 범위 안의 가구 기준).
    /// - 소품: 해당 태그 가구가 1개 이상
    /// - 분위기: noise 합 &gt; 0 활기 / &lt; 0 조용함, light 합 &gt; 0 밝음 / &lt; 0 아늑함. 0이면 불충족
    /// - 테마: 해당 테마 가구 수가 다른 어떤 테마보다 많음 (동점이면 불충족)
    /// </summary>
    public static class TasteEvaluator
    {
        public const string MoodLively = "lively";
        public const string MoodQuiet = "quiet";
        public const string MoodBright = "bright";
        public const string MoodCozy = "cozy";

        public static TasteResult Evaluate(GuestTastes tastes, IEnumerable<FurnitureDef> zoneFurniture)
        {
            var result = new TasteResult();
            if (tastes == null || zoneFurniture == null) return result;

            int noise = 0;
            int light = 0;
            var themeCounts = new Dictionary<string, int>();

            foreach (var f in zoneFurniture)
            {
                if (f == null) continue;
                if (!string.IsNullOrEmpty(tastes.prop) && f.tag == tastes.prop) result.Prop = true;
                noise += f.noise;
                light += f.light;
                if (!string.IsNullOrEmpty(f.theme))
                {
                    int n;
                    themeCounts.TryGetValue(f.theme, out n);
                    themeCounts[f.theme] = n + 1;
                }
            }

            result.Mood = MoodSatisfied(tastes.mood, noise, light);
            result.Theme = ThemeDominant(tastes.theme, themeCounts);
            return result;
        }

        public static bool MoodSatisfied(string mood, int noiseSum, int lightSum)
        {
            switch (mood)
            {
                case MoodLively: return noiseSum > 0;
                case MoodQuiet: return noiseSum < 0;
                case MoodBright: return lightSum > 0;
                case MoodCozy: return lightSum < 0;
                default: return false;
            }
        }

        public static bool ThemeDominant(string theme, Dictionary<string, int> counts)
        {
            if (string.IsNullOrEmpty(theme)) return false;
            int mine;
            if (!counts.TryGetValue(theme, out mine) || mine <= 0) return false;
            foreach (var kv in counts)
            {
                if (kv.Key != theme && kv.Value >= mine) return false;
            }
            return true;
        }

        /// <summary>레이아웃에서 테이블 범위 가구를 찾아 판정까지 한 번에.</summary>
        public static TasteResult EvaluateAtTable(GuestTastes tastes, CafeLayout layout, Cell table, GameDatabase db)
        {
            var defs = new List<FurnitureDef>();
            foreach (var id in layout.FurnitureInZone(table))
            {
                var def = db.GetFurniture(id);
                if (def != null) defs.Add(def);
            }
            return Evaluate(tastes, defs);
        }
    }
}

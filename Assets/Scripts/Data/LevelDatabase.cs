using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Authored levels from Resources/Levels/LevelData.json .
    /// Beyond the last authored level a scaled version of the final levels is generated so the game never dead-ends.
    /// </summary>
    public static class LevelDatabase
    {
        static List<LevelDefinition> levels;

        public static int Count { get { Ensure(); return levels.Count; } }

        static void Ensure()
        {
            if (levels != null) return;
            levels = new List<LevelDefinition>();
            try
            {
                var ta = Resources.Load<TextAsset>("Levels/LevelData");
                if (ta != null)
                {
                    var file = JsonUtility.FromJson<LevelFile>(ta.text);
                    if (file != null && file.levels != null) levels = file.levels;
                }
            }
            catch (Exception e) { Debug.LogWarning("Level file failed to load: " + e.Message); }
            if (levels.Count == 0) for (int i = 1; i <= 30; i++) levels.Add(Fallback(i));
        }

        public static LevelDefinition Get(int n)
        {
            Ensure();
            if (n < 1) n = 1;
            if (n <= levels.Count) return levels[n - 1];
            // endless tail: repeat the last block with slightly fewer moves
            var src = levels[levels.Count - 1 - ((n - levels.Count) % 10)];
            var d = JsonUtility.FromJson<LevelDefinition>(JsonUtility.ToJson(src));
            d.number = n;
            d.moves = Mathf.Max(8, d.moves - (n - levels.Count) / 10);
            return d;
        }

        // Only used when the JSON file is missing.
        static LevelDefinition Fallback(int n)
        {
            var d = new LevelDefinition { number = n, columns = n < 3 ? 5 : 6, types = Mathf.Clamp(3 + (n + 1) / 3, 3, 6) };
            d.baseSpeed = Mathf.Min(0.2f + 0.02f * n, 0.7f);
            d.columnSpeed = new float[d.columns];
            for (int i = 0; i < d.columns; i++) d.columnSpeed[i] = 1f;
            d.goals.Add(new GoalDef { kind = (int)GoalKind.CollectType, type = n % d.types, count = 10 + n * 2 });
            d.moves = d.goals[0].count / 3 + 8;
            return d;
        }
    }
}

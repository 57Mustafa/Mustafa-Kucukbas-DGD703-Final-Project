using System;
using System.Collections.Generic;

namespace ScrollMatching
{
    public enum GoalKind { CollectType = 0, Score = 1, BigChains = 2, Crates = 3, Ice = 4 }

    [Serializable]
    public class GoalDef
    {
        public int kind;    // GoalKind
        public int type;    // item type for CollectType
        public int count;
    }

    /// <summary>One authored level (loaded from Resources/Levels/LevelData.json).</summary>
    [Serializable]
    public class LevelDefinition
    {
        public int number;
        public int columns = 5;
        public int types = 3;
        public float baseSpeed = 0.25f;     // cells per second
        public float[] columnSpeed;         // speed multiplier per column
        public int moves = 20;
        public List<GoalDef> goals = new List<GoalDef>();
        public string tag = "";             // "easy", "normal", "hard", "boss", "breather"
        public float iceChance;             // chance a new item arrives frozen
        public float crateChance;           // chance a new cell is a wooden crate
        public int crateHp = 1;             // hits a crate needs (1 or 2)
        public float inkChance;             // chance a new item arrives hidden under ink
        public int timeLimit;               // seconds; > 0 = timed level (no move limit)

        public string DescribeGoal(GoalDef g)
        {
            switch ((GoalKind)g.kind)
            {
                case GoalKind.CollectType: return Loc.F("Collect {0} {1}", g.count, Loc.T(Board.TypeNames[g.type]));
                case GoalKind.Score: return Loc.F("Reach {0} points", g.count);
                case GoalKind.Crates: return Loc.F("Break {0} crates", g.count);
                case GoalKind.Ice: return Loc.F("Break {0} ice", g.count);
                default: return Loc.F("Make {0} chains of 5+", g.count);
            }
        }

        /// <summary>All goals on one line, e.g. "Collect 12 Stars + Reach 800 points".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            foreach (var g in goals) parts.Add(DescribeGoal(g));
            return string.Join("\n", parts);
        }

        public bool IsBoss { get { return tag == "boss"; } }
        public bool IsBonus { get { return tag == "bonus"; } }
        public bool IsTimed { get { return timeLimit > 0; } }
    }

    [Serializable]
    public class LevelFile
    {
        public List<LevelDefinition> levels = new List<LevelDefinition>();
    }
}

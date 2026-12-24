using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Pre-level boosters: the player picks them in the level start popup, they are consumed when the level begins.</summary>
    public static class Boosters
    {
        public const int Count_ = 4;
        public const int ExtraMovesAmount = 5;

        static int[] prices { get { return EconomyConfig.BoosterPrice; } }
        static readonly string[] nameKeys = { "+5 Moves", "Rocket", "Bomb", "Light Ball" };

        static readonly string[] helpKeys = { "5 more moves in the level", "The level starts with a rocket", "The level starts with a bomb", "The level starts with a light ball" };

        public static int Owned(BoosterType t) { return SaveSystem.Data.boosters[(int)t]; }

        public static void Add(BoosterType t, int n)
        {
            SaveSystem.Data.boosters[(int)t] = Mathf.Max(0, SaveSystem.Data.boosters[(int)t] + n);
            SaveSystem.MarkDirty();
        }

        public static bool Consume(BoosterType t)
        {
            if (Owned(t) <= 0) return false;
            Add(t, -1);
            return true;
        }

        public static int Price(BoosterType t) { return prices[(int)t]; }
        public static int PackPrice(BoosterType t) { return EconomyConfig.PackPrice(prices[(int)t]); }
        public static string HelpKey(BoosterType t) { return helpKeys[(int)t]; }
        public static string NameKey(BoosterType t) { return nameKeys[(int)t]; }

        /// <summary>Power-up kind (1 rocket, 2 bomb, 4 light ball) a booster spawns at the start, or 0.</summary>
        public static int PowerKind(BoosterType t)
        {
            switch (t)
            {
                case BoosterType.Rocket: return 1;
                case BoosterType.Bomb: return 2;
                case BoosterType.LightBall: return 4;
                default: return 0;
            }
        }
    }
}

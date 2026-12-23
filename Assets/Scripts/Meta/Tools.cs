using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// In-game boosters used from the bar under the board (they never cost a move):
    /// 0 Hammer, 1 Cannon, 2 Freeze, 3 Slot Spin, 4 Rewind (goes back 10 seconds). Each unlocks at a level and can be bought with coins.
    /// </summary>
    public static class Tools
    {
        public const int Count = 5;
        public const int Hammer = 0, Cannon = 1, Freeze = 2, Spin = 3, Rewind = 4;

        static readonly string[] nameKeys = { "Hammer", "Cannon", "Freeze", "Slot Spin", "Rewind" };
        static readonly string[] sprites = { "UI_Booster_Hammer", "UI_Booster_Cannon", "UI_Booster_Freeze", "UI_Booster_Spin", "UI_Booster_Rewind" };
        static readonly string[] helpKeys =
        {
            "Tap an item to smash it!", "Tap a column to blast it!", "Columns stop for 7 seconds!", "All columns spin for new items!",
            "Everything rewinds to 10 seconds ago!"
        };
        static readonly string[] longKeys =
        {
            "Smashes one item. Crates break at once, ice shatters and power-ups go off.",
            "Fires a cannon ball up one column and clears all of it.",
            "Freezes every column for 7 seconds. Take your time and plan a long chain.",
            "Spins every column like a slot machine and deals you new items.",
            "Turns back time by 10 seconds: items, moves and goals all come back. Fix your mistake!"
        };
        /// <summary>Level where each tool unlocks (the first one is given for free at that level).</summary>
        public static readonly int[] UnlockLevel = { 4, 7, 10, 13, 16 };

        public static string NameKey(int t) { return nameKeys[t]; }
        public static string HelpKey(int t) { return helpKeys[t]; }
        public static string LongKey(int t) { return longKeys[t]; }
        public static Sprite Icon(int t) { return Art.Get(sprites[t]) ?? Art.Star; }
        public static int Price(int t) { return EconomyConfig.ToolPrice[t]; }
        public static bool Unlocked(int t) { return SaveSystem.Data.level >= UnlockLevel[t]; }
        /// <summary>Tools that need a target tap (hammer, cannon); the others act at once.</summary>
        public static bool NeedsTarget(int t) { return t == Hammer || t == Cannon; }

        static int[] Arr
        {
            get
            {
                var d = SaveSystem.Data;
                if (d.tools == null || d.tools.Length < Count)
                {
                    var n = new int[Count];                       // keep what older saves already own
                    if (d.tools != null) System.Array.Copy(d.tools, n, d.tools.Length);
                    d.tools = n;
                }
                return d.tools;
            }
        }

        public static int Owned(int t) { return Arr[t]; }

        public static void Add(int t, int n)
        {
            Arr[t] = Mathf.Max(0, Arr[t] + n);
            SaveSystem.MarkDirty();
        }

        public static bool Consume(int t)
        {
            if (Owned(t) <= 0) return false;
            Add(t, -1);
            Achievements.ToolUsed();
            return true;
        }

        public static bool Buy(int t, int amount = 1)
        {
            int price = amount == 1 ? Price(t) : EconomyConfig.PackPrice(Price(t));
            if (!Economy.SpendCoins(price, "tool_" + nameKeys[t])) return false;
            Add(t, amount);
            return true;
        }

        /// <summary>Gives the free starter tools once when their unlock level is reached.</summary>
        public static int GrantUnlocks()
        {
            var d = SaveSystem.Data;
            int granted = 0;
            for (int t = 0; t < Count; t++)
            {
                int bit = 1 << t;
                if ((d.toolsGranted & bit) == 0 && Unlocked(t))
                {
                    d.toolsGranted |= bit;
                    Add(t, 2);
                    granted |= bit;
                }
            }
            if (granted != 0) SaveSystem.MarkDirty();
            return granted;
        }

        /// <summary>True the first time a tool is used: a short explanation is shown (and remembered).</summary>
        public static bool NeedsIntro(int t) { return (SaveSystem.Data.toolTips & (1 << t)) == 0; }
        public static void IntroSeen(int t) { SaveSystem.Data.toolTips |= 1 << t; SaveSystem.MarkDirty(); }
    }
}

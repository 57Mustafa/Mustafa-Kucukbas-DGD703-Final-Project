using System;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>One free slot-machine spin per day. The prize is rolled first, the reels are then made to show it.</summary>
    public static class LuckySlot
    {
        public enum Prize { Small, Medium, Booster, Big, Jackpot }

        static SaveData D { get { return SaveSystem.Data; } }
        static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }

        public static bool Available { get { return D.luckyLast != Today; } }
        public static TimeSpan TimeToNext { get { return DateTime.Today.AddDays(1) - DateTime.Now; } }

        public const int SmallCoins = 30, MediumCoins = 120, BigCoins = 300, JackpotCoins = 800;

        public static Prize Roll()
        {
            float r = UnityEngine.Random.value;
            if (r < 0.01f) return Prize.Jackpot;
            if (r < 0.06f) return Prize.Big;
            if (r < 0.18f) return Prize.Booster;
            if (r < 0.40f) return Prize.Medium;
            return Prize.Small;
        }

        /// <summary>Reel symbols: 0 seven, 1 star, 2 coin, 3 gem, 4 strawberry, 5 clover.</summary>
        public static int[] Symbols(Prize p)
        {
            switch (p)
            {
                case Prize.Jackpot: return new[] { 0, 0, 0 };
                case Prize.Big: return new[] { 1, 1, 1 };
                case Prize.Medium: return new[] { 2, 2, 2 };
                case Prize.Booster: return new[] { 3, 3, 3 };
            }
            // three symbols that are not all the same
            var a = new[] { UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 6) };
            if (a[0] == a[1] && a[1] == a[2]) a[2] = (a[2] + 1 + UnityEngine.Random.Range(0, 4)) % 6;
            return a;
        }

        /// <summary>Marks today's spin as used and pays the prize. Returns a short text for the result line.</summary>
        public static void Collect(Prize p, out int coins, out int tool, out int toolCount, out int booster)
        {
            D.luckyLast = Today;
            coins = 0; tool = -1; toolCount = 0; booster = -1;
            switch (p)
            {
                case Prize.Small: coins = SmallCoins; break;
                case Prize.Medium: coins = MediumCoins; break;
                case Prize.Big: coins = BigCoins; break;
                case Prize.Booster: booster = UnityEngine.Random.Range(0, Boosters.Count_); break;
                case Prize.Jackpot: coins = JackpotCoins; tool = UnityEngine.Random.Range(0, Tools.Count); toolCount = 2; break;
            }
            if (coins > 0) Economy.AddCoins(coins, "lucky_slot");
            if (booster >= 0) Boosters.Add((BoosterType)booster, 1);
            if (tool >= 0) Tools.Add(tool, toolCount);
            SaveSystem.MarkDirty();
        }
    }
}

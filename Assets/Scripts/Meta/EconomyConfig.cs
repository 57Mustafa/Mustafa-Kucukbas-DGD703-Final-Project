using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Every number of the game economy in one place. The reasoning behind them is in Docs/ECONOMY.md.
    /// Target: an active player earns ~450-550 coins a day and can afford roughly one continue OR one or two
    /// boosters per day, so coins always feel valuable and buying them (later, real money) is tempting but optional.
    /// </summary>
    public static class EconomyConfig
    {
        // ---- start ----
        public const int StartCoins = 300;
        public const int StartBoosterEach = 1;

        // ---- income ----
        public const int WinBase = 10;
        public const int WinPerStar = 5;               // 1-3 stars -> 15..25 coins
        public const int BossBonus = 40;
        public const int ChestEvery = 5;               // bonus chest on every 5th level
        public const int ChestMin = 40, ChestMax = 90;
        public const int DailyBase = 25, DailyPerDay = 15, DailyMaxStreak = 7;   // 25 .. 115

        // ---- sinks ----
        public static readonly int[] ToolPrice = { 400, 550, 450, 350, 500 };        // hammer, cannon, freeze, slot spin
        public static readonly int[] BoosterPrice = { 250, 300, 350, 600 };     // +5 moves, rocket, bomb, light ball
        public const float PackDiscount = 0.15f;       // 3-pack = 3 x price - 15%
        public static readonly int[] ContinuePrice = { 300, 500, 800 };          // then +300 each time
        public const int ContinueMoves = 5;
        public const int LivesRefillPrice = 500;

        // ---- lives ----
        public const int MaxLives = 5;
        public const int LifeRegenMinutes = 30;
        public const int FreeLevels = 5;               // failing these never costs a life

        public static int WinCoins(int stars, bool boss) { return WinBase + WinPerStar * stars + (boss ? BossBonus : 0); }
        public static bool HasChest(int level) { return level % ChestEvery == 0; }
        public static int ChestCoins() { return Random.Range(ChestMin, ChestMax + 1); }
        public static int DailyCoins(int streak) { return DailyBase + DailyPerDay * (Mathf.Clamp(streak, 1, DailyMaxStreak) - 1); }
        public static int PackPrice(int single) { return Mathf.RoundToInt(single * 3 * (1f - PackDiscount) / 10f) * 10; }

        public static int ContinueCost(int alreadyUsed)
        {
            if (alreadyUsed < ContinuePrice.Length) return ContinuePrice[alreadyUsed];
            return ContinuePrice[ContinuePrice.Length - 1] + 300 * (alreadyUsed - ContinuePrice.Length + 1);
        }
    }
}

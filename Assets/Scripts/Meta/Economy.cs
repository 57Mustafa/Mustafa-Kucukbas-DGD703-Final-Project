using System;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Coins and lives. All numbers live in SaveData; this class only applies the rules.</summary>
    public static class Economy
    {
        public const int MaxLives = EconomyConfig.MaxLives;
        public const int RegenSeconds = EconomyConfig.LifeRegenMinutes * 60;
        public const int LivesRefillPrice = EconomyConfig.LivesRefillPrice;

        public static event Action Changed;

        static SaveData D { get { return SaveSystem.Data; } }
        static long RegenTicks { get { return TimeSpan.FromSeconds(RegenSeconds).Ticks; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners() { Changed = null; }

        static void Touch()
        {
            SaveSystem.MarkDirty();
            Changed?.Invoke();
        }

        // ---------- coins ----------
        public static int Coins { get { return D.coins; } }

        public static void AddCoins(int n, string reason)
        {
            D.coins = Mathf.Max(0, D.coins + n);
            Touch();
        }

        public static bool SpendCoins(int n, string reason)
        {
            if (D.coins < n) return false;
            D.coins -= n;
            Touch();
            return true;
        }

        // ---------- lives ----------
        public static int Lives
        {
            get { Regen(); return D.lives; }
        }

        public static bool LivesFull { get { return Lives >= MaxLives; } }

        public static double SecondsToNextLife
        {
            get
            {
                Regen();
                if (D.lives >= MaxLives || D.livesNextUtc <= 0) return 0;
                return Math.Max(0, new TimeSpan(D.livesNextUtc - DateTime.UtcNow.Ticks).TotalSeconds);
            }
        }

        /// <summary>When all lives will be back (UTC), or null if already full.</summary>
        public static DateTime? FullAtUtc
        {
            get
            {
                Regen();
                if (D.lives >= MaxLives) return null;
                int missing = MaxLives - D.lives;
                return new DateTime(D.livesNextUtc, DateTimeKind.Utc).AddSeconds((missing - 1) * RegenSeconds);
            }
        }

        static void Regen()
        {
            if (D.lives >= MaxLives) { D.lives = MaxLives; D.livesNextUtc = 0; return; }
            long now = DateTime.UtcNow.Ticks;
            if (D.livesNextUtc <= 0) D.livesNextUtc = now + RegenTicks;
            bool changed = false;
            while (D.lives < MaxLives && now >= D.livesNextUtc)
            {
                D.lives++;
                D.livesNextUtc += RegenTicks;
                changed = true;
            }
            if (D.lives >= MaxLives) D.livesNextUtc = 0;
            if (changed) Touch();
        }

        public static bool UseLife()
        {
            Regen();
            if (D.lives <= 0) return false;
            if (D.lives >= MaxLives) D.livesNextUtc = DateTime.UtcNow.Ticks + RegenTicks;
            D.lives--;
            Touch();
            return true;
        }

        public static void AddLives(int n)
        {
            Regen();
            D.lives = Mathf.Min(MaxLives, D.lives + n);
            if (D.lives >= MaxLives) D.livesNextUtc = 0;
            Touch();
        }

        public static bool BuyLivesRefill()
        {
            if (LivesFull) return false;
            if (!SpendCoins(LivesRefillPrice, "lives_refill")) return false;
            D.lives = MaxLives; D.livesNextUtc = 0;
            Touch();
            return true;
        }

        public static string FormatTime(double seconds)
        {
            int s = Mathf.CeilToInt((float)seconds);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }
}

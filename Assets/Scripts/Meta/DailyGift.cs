using System;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>One chest per calendar day; consecutive days build a streak and a bigger reward.</summary>
    public static class DailyGift
    {
        static SaveData D { get { return SaveSystem.Data; } }
        static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }

        public static bool Available { get { return D.dailyLast != Today; } }

        public static int StreakIfClaimedNow
        {
            get
            {
                string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
                return D.dailyLast == yesterday ? D.dailyStreak + 1 : 1;
            }
        }

        /// <summary>Position (1-7) of the day that is claimed next, or was claimed today.</summary>
        public static int WeekDay { get { int s = Available ? StreakIfClaimedNow : Mathf.Max(1, D.dailyStreak); return (s - 1) % 7 + 1; } }
        public static int StreakAtWeekDay(int day) { int s = Available ? StreakIfClaimedNow : Mathf.Max(1, D.dailyStreak); return Mathf.Max(1, s + (day - WeekDay)); }

        public static int CurrentStreak { get { return Mathf.Max(1, D.dailyStreak); } }
        public static int RewardFor(int streak) { return EconomyConfig.DailyCoins(streak); }

        /// <summary>Claims the gift and returns the amount (0 if already claimed).</summary>
        public static int Claim()
        {
            if (!Available) return 0;
            int streak = StreakIfClaimedNow;
            int amount = RewardFor(streak);
            D.dailyLast = Today; D.dailyStreak = streak;
            Economy.AddCoins(amount, "daily_gift");
            if (streak % 7 == 0) Boosters.Add(BoosterType.LightBall, 1);          // day 7 of every week: a free Light Ball
            SaveSystem.MarkDirty();
            return amount;
        }

        public static TimeSpan TimeToNext { get { return DateTime.Today.AddDays(1) - DateTime.Now; } }
    }
}

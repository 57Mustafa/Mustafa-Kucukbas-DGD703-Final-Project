using System;
using UnityEngine;

namespace ScrollMatching
{
    public enum SeasonRewardKind { Coins, Life, Booster }

    public struct SeasonReward
    {
        public SeasonRewardKind kind;
        public int amount;
        public BoosterType booster;
    }

    /// <summary>
    /// A rolling 14-day season. Stars earned in levels fill a 20-tier reward track.
    /// Season boundaries come from the calendar, so it works offline and a server can later override it.
    /// </summary>
    public static class Season
    {
        public const int Tiers = 20;
        public const int LengthDays = 14;
        static readonly DateTime Epoch = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Local);

        public static event Action Changed;

        static SaveData D { get { return SaveSystem.Data; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners() { Changed = null; }

        public static void Init()
        {
            GameEvents.StarsEarned += AddStars;
            RollIfNewSeason();
        }

        public static int CurrentId { get { return Mathf.Max(0, (int)Math.Floor((DateTime.Now - Epoch).TotalDays / LengthDays)); } }

        public static TimeSpan TimeLeft
        {
            get { return Epoch.AddDays((CurrentId + 1) * LengthDays) - DateTime.Now; }
        }

        public static void RollIfNewSeason()
        {
            if (D.seasonId == CurrentId) return;
            D.seasonId = CurrentId; D.seasonStars = 0; D.seasonClaimed = 0;
            SaveSystem.MarkDirty();
            Changed?.Invoke();
        }

        public static int Stars { get { RollIfNewSeason(); return D.seasonStars; } }

        static void AddStars(int n)
        {
            RollIfNewSeason();
            D.seasonStars += n;
            SaveSystem.MarkDirty();
            Changed?.Invoke();
        }

        /// <summary>Cumulative stars needed to unlock tier k (1-based).</summary>
        public static int Threshold(int tier)
        {
            int sum = 0;
            for (int i = 1; i <= tier; i++) sum += 3 + i;     // 4, 5, 6, ...
            return sum;
        }

        public static bool Reached(int tier) { return Stars >= Threshold(tier); }
        public static bool Claimed(int tier) { return (D.seasonClaimed & (1 << (tier - 1))) != 0; }

        public static SeasonReward RewardFor(int tier)
        {
            if (tier % 5 == 0) return new SeasonReward { kind = SeasonRewardKind.Coins, amount = 150 };
            switch (tier % 4)
            {
                case 0: return new SeasonReward { kind = SeasonRewardKind.Life, amount = 1 };
                case 1: return new SeasonReward { kind = SeasonRewardKind.Coins, amount = 30 + tier * 3 };
                case 2: return new SeasonReward { kind = SeasonRewardKind.Booster, amount = 1, booster = (BoosterType)(1 + tier % 3) };
                default: return new SeasonReward { kind = SeasonRewardKind.Booster, amount = 1, booster = BoosterType.ExtraMoves };
            }
        }

        public static int ClaimableCount
        {
            get
            {
                int c = 0;
                for (int t = 1; t <= Tiers; t++) if (Reached(t) && !Claimed(t)) c++;
                return c;
            }
        }

        public static bool Claim(int tier)
        {
            if (!Reached(tier) || Claimed(tier)) return false;
            var r = RewardFor(tier);
            switch (r.kind)
            {
                case SeasonRewardKind.Coins: Economy.AddCoins(r.amount, "season"); break;
                case SeasonRewardKind.Life: Economy.AddLives(r.amount); break;
                case SeasonRewardKind.Booster: Boosters.Add(r.booster, r.amount); break;
            }
            D.seasonClaimed |= 1 << (tier - 1);
            SaveSystem.MarkDirty();
            Changed?.Invoke();
            return true;
        }
    }
}

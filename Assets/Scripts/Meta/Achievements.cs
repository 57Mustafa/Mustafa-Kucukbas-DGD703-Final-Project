using System;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Real, local player stats (counted from game events) and tiered achievements that pay coins.
    /// Everything here comes from the player's own play - nothing is simulated.
    /// </summary>
    public static class Achievements
    {
        public class Def
        {
            public string nameKey, descKey, icon;
            public int[] tiers, rewards;
            public Func<long> value;
        }

        static SaveData D { get { return SaveSystem.Data; } }

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners() { Changed = null; }

        // ---------- stats ----------
        public static int ThreeStarLevels
        {
            get { int n = 0; foreach (var s in D.stars) if (s >= 3) n++; return n; }
        }
        public static int LevelsCompleted { get { return Mathf.Max(0, D.level - 1); } }
        public static int BestStreak { get { return Mathf.Max(D.statBestStreak, D.winStreak); } }

        public static void Init()
        {
            GameEvents.ItemsCleared += n => { D.statItems += n; Dirty(); };
            GameEvents.ChainMade += len => { D.statChains++; if (len > D.statBestChain) D.statBestChain = len; Dirty(); };
            GameEvents.PowerCreated += k => { D.statPowersMade++; Dirty(); };
            GameEvents.PowerUsed += k => { D.statPowersUsed++; Dirty(); };
            GameEvents.LevelWon += (l, s, m) => { if (D.winStreak > D.statBestStreak) D.statBestStreak = D.winStreak; Dirty(); };
        }

        public static void ToolUsed() { D.statToolsUsed++; Dirty(); }

        static void Dirty() { SaveSystem.MarkDirty(); Changed?.Invoke(); }

        // ---------- achievements ----------
        public static readonly Def[] All =
        {
            new Def { nameKey = "Item Collector", descKey = "Clear {0} items", icon = "ItemRed", tiers = new[] { 500, 2500, 10000, 40000 }, rewards = new[] { 50, 100, 200, 400 }, value = () => D.statItems },
            new Def { nameKey = "Chain Master", descKey = "Make a chain of {0}", icon = "UI_Icon_Chain", tiers = new[] { 6, 8, 10, 12 }, rewards = new[] { 40, 80, 150, 300 }, value = () => D.statBestChain },
            new Def { nameKey = "Power Maker", descKey = "Create {0} power-ups", icon = "PowerRocket", tiers = new[] { 10, 50, 200, 800 }, rewards = new[] { 50, 100, 200, 400 }, value = () => D.statPowersMade },
            new Def { nameKey = "Demolition", descKey = "Use {0} power-ups", icon = "PowerBomb", tiers = new[] { 10, 50, 200, 800 }, rewards = new[] { 50, 100, 200, 400 }, value = () => D.statPowersUsed },
            new Def { nameKey = "Star Hunter", descKey = "Earn {0} stars", icon = "UI_Icon_Star", tiers = new[] { 30, 100, 300, 600 }, rewards = new[] { 50, 100, 200, 400 }, value = () => D.totalStars },
            new Def { nameKey = "Perfectionist", descKey = "Get 3 stars on {0} levels", icon = "UI_Icon_ChestOpen", tiers = new[] { 5, 25, 75, 150 }, rewards = new[] { 60, 120, 250, 500 }, value = () => ThreeStarLevels },
            new Def { nameKey = "Explorer", descKey = "Reach level {0}", icon = "UI_Nav_Home", tiers = new[] { 20, 60, 120, 200 }, rewards = new[] { 80, 150, 300, 600 }, value = () => D.level },
            new Def { nameKey = "On Fire", descKey = "Win {0} levels in a row", icon = "PowerLightBall", tiers = new[] { 3, 5, 10, 20 }, rewards = new[] { 40, 80, 160, 320 }, value = () => BestStreak },
            new Def { nameKey = "Handy", descKey = "Use {0} in-game boosters", icon = "UI_Booster_Hammer", tiers = new[] { 3, 15, 50, 150 }, rewards = new[] { 40, 80, 160, 320 }, value = () => D.statToolsUsed },
        };

        static int[] Claimed
        {
            get
            {
                if (D.achClaimed == null || D.achClaimed.Length < All.Length)
                {
                    var n = new int[All.Length];
                    if (D.achClaimed != null) Array.Copy(D.achClaimed, n, D.achClaimed.Length);
                    D.achClaimed = n;
                }
                return D.achClaimed;
            }
        }

        public static int ClaimedTiers(int i) { return Claimed[i]; }
        public static bool Finished(int i) { return Claimed[i] >= All[i].tiers.Length; }
        public static int NextTarget(int i) { var a = All[i]; return a.tiers[Mathf.Min(Claimed[i], a.tiers.Length - 1)]; }
        public static int NextReward(int i) { var a = All[i]; return a.rewards[Mathf.Min(Claimed[i], a.rewards.Length - 1)]; }
        public static bool CanClaim(int i) { return !Finished(i) && All[i].value() >= NextTarget(i); }

        public static int ClaimableCount
        {
            get { int n = 0; for (int i = 0; i < All.Length; i++) if (CanClaim(i)) n++; return n; }
        }

        /// <summary>Pays the current tier. Returns the coins given (0 if nothing to claim).</summary>
        public static int Claim(int i)
        {
            if (!CanClaim(i)) return 0;
            int reward = NextReward(i);
            Claimed[i]++;
            Economy.AddCoins(reward, "achievement");
            Dirty();
            return reward;
        }
    }
}

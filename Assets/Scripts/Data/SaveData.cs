using System;
using System.Collections.Generic;

namespace ScrollMatching
{
    /// <summary>Everything that is saved (and later synced to the cloud). Device settings live in PlayerPrefs.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long updatedUtc;

        // identity
        public string playerId = "";
        public string playerName = "";
        public string cloudKey = "";                // secret that protects this player's cloud save on the server
        public int avatar;                          // profile picture (index into Art.Avatar)

        // progression
        public int level = 1;                       // highest unlocked level
        public List<int> stars = new List<int>();   // best stars per level (index = level - 1)
        public List<int> best = new List<int>();    // best score per level (index = level - 1)
        public int totalStars;
        public int totalWins, totalFails;
        public int winStreak;                       // consecutive wins: 2+ gives a free Rocket, 3+ also a Bomb

        // economy
        public int coins = EconomyConfig.StartCoins;
        public int lives = 5;
        public long livesNextUtc;                   // UTC ticks when the next life arrives (0 = full)
        public int[] boosters = { EconomyConfig.StartBoosterEach, EconomyConfig.StartBoosterEach, EconomyConfig.StartBoosterEach, EconomyConfig.StartBoosterEach };     // ExtraMoves, Rocket, Bomb, LightBall

        // tutorial / hints
        public int[] tools = { 0, 0, 0, 0, 0 };        // in-game boosters: hammer, cannon, freeze, slot spin
        public int toolsGranted;
        public int toolTips;                        // bitmask: tool intros already shown
        public int failLevel, failsInRow;           // adaptive help: consecutive fails on the same level
        public string lastPlayDay = "";             // yyyyMMdd of the last session (welcome-back gift)
        public string luckyLast = "";               // yyyyMMdd of the last free slot spin
        public int milestone;                       // highest milestone level already celebrated
        // lifetime stats (Profile) and claimed achievement tiers
        public int statItems, statChains, statBestChain, statPowersMade, statPowersUsed, statToolsUsed, statBestStreak;
        public int[] achClaimed;                    // bitmask: free starter tools already given
        public int tipsSeen;                        // bitmask of power-up tips already shown
        public int tutorialDone;

        // daily gift
        public string dailyLast = "";
        public int dailyStreak;

        // daily quests
        public string questDay = "";
        public List<QuestState> quests = new List<QuestState>();
        public bool questBonusClaimed;

        // season
        public int seasonId = -1;
        public int seasonStars;
        public int seasonClaimed;                   // bitmask of claimed tiers

        public int BestFor(int levelNumber)
        {
            int i = levelNumber - 1;
            return best != null && i >= 0 && i < best.Count ? best[i] : 0;
        }

        public int StarsFor(int levelNumber)
        {
            int i = levelNumber - 1;
            return i >= 0 && i < stars.Count ? stars[i] : 0;
        }
    }

    [Serializable]
    public class QuestState
    {
        public string id;
        public int target;
        public int progress;
        public int reward;
        public bool claimed;
    }
}

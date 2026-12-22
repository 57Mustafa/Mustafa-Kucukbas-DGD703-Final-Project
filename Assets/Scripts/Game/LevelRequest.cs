using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// What the MainMenu scene and the Game scene tell each other when one loads the other:
    /// which level to play with which boosters, and what the menu should show after the level.
    /// </summary>
    public static class LevelRequest
    {
        /// <summary>Level to play. 0 = the player's next level (also when the Game scene is opened directly).</summary>
        public static int Level;
        public static List<BoosterType> Boosters = new List<BoosterType>();

        /// <summary>Set after a first-time win: the pin on the map walks from this level to the next one.</summary>
        public static int AdvanceFrom;
        /// <summary>Milestone level (10, 25, 50...) that was just finished and still has to pay its gift.</summary>
        public static int Milestone;
        /// <summary>The menu opens the card of the next level (NEXT button on the win screen).</summary>
        public static bool OpenNext;
        /// <summary>The menu opens the "no lives left" card.</summary>
        public static bool OutOfLives;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Level = 0; Boosters.Clear(); AdvanceFrom = 0; Milestone = 0; OpenNext = false; OutOfLives = false;
        }

        public static void Play(int level, List<BoosterType> boosters)
        {
            Level = level;
            Boosters = boosters ?? new List<BoosterType>();
        }

        /// <summary>The early levels never cost a life.</summary>
        public static bool IsFree(int level) { return level <= EconomyConfig.FreeLevels; }
        public static bool CanPlay(int level) { return IsFree(level) || Economy.Lives > 0; }
    }
}

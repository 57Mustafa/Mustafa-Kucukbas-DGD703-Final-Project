using System;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Tiny static event bus so meta systems (quests, season, analytics) stay decoupled from gameplay.</summary>
    public static class GameEvents
    {
        public static event Action<int, int, int> LevelWon;     // level, stars, movesLeft
        public static event Action<int> LevelFailed;            // level
        public static event Action<int> ItemsCleared;           // count
        public static event Action<int> ChainMade;              // length
        public static event Action<int> PowerCreated;           // kind
        public static event Action<int> PowerUsed;              // kind
        public static event Action<int> StarsEarned;            // count

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            LevelWon = null; LevelFailed = null; ItemsCleared = null; ChainMade = null;
            PowerCreated = null; PowerUsed = null; StarsEarned = null;
        }

        public static void RaiseLevelWon(int level, int stars, int movesLeft) { LevelWon?.Invoke(level, stars, movesLeft); StarsEarned?.Invoke(stars); }
        public static void RaiseLevelFailed(int level) { LevelFailed?.Invoke(level); }
        public static void RaiseItemsCleared(int n) { ItemsCleared?.Invoke(n); }
        public static void RaiseChain(int len) { ChainMade?.Invoke(len); }
        public static void RaisePowerCreated(int kind) { PowerCreated?.Invoke(kind); }
        public static void RaisePowerUsed(int kind) { PowerUsed?.Invoke(kind); }
    }
}

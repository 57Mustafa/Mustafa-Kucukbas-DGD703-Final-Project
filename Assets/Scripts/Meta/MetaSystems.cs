using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Starts the systems that live longer than one scene (save data, sounds, quests, achievements, season).
    /// Every scene calls Boot(); only the first call does the work.
    /// </summary>
    public static class MetaSystems
    {
        static bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { started = false; }

        public static void Boot()
        {
            if (started) return;
            started = true;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (SaveSystem.Data == null) SaveSystem.Load();
            Quests.Init();
            Achievements.Init();
            Season.Init();
            Sfx.Create();
        }

        /// <summary>A menu that is closing drops its listeners, so nothing calls into destroyed screens.</summary>
        public static void ClearViewListeners()
        {
            Economy.ClearListeners();
            Quests.ClearListeners();
            Achievements.ClearListeners();
            Season.ClearListeners();
        }
    }
}

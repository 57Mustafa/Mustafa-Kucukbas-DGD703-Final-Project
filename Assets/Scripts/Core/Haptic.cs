using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ScrollMatching
{
    /// <summary>
    /// Haptics. On iPhone it uses the Taptic Engine (Assets/Plugins/iOS/SMHaptics.mm): a soft tick per linked item,
    /// light / medium / heavy taps for matches and blasts, and a "success" pattern on a win.
    /// On Android it uses short vibrations. Does nothing in the editor / on desktop.
    /// </summary>
    public static class Haptic
    {
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt("vibration", 1) == 1; }
            set { PlayerPrefs.SetInt("vibration", value ? 1 : 0); }
        }

        /// <summary>Very soft tick (each item added to a chain).</summary>
        public static void Tick() { Fire(3, 0); }
        public static void Light() { Fire(0, 12); }
        public static void Medium() { Fire(1, 25); }
        public static void Heavy() { Fire(2, 45); }
        /// <summary>Level won.</summary>
        public static void Success() { Fire(4, 60); }
        /// <summary>Level lost / not enough coins.</summary>
        public static void Fail() { Fire(5, 50); }

        static float lastTime = -1f;
        static int lastStyle = -1;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SM_Haptic(int style);
#endif

        /// <param name="style">0 light, 1 medium, 2 heavy, 3 selection tick, 4 success, 5 error</param>
        /// <param name="androidMs">vibration length on Android (0 = no vibration there: ticks would feel like buzzing)</param>
        static void Fire(int style, long androidMs)
        {
            if (!Enabled) return;
            // many effects can land in the same frame (a big blast): one tap is enough, a burst feels like a broken motor
            float now = Time.unscaledTime;
            if (now - lastTime < 0.035f && style <= lastStyle) return;
            lastTime = now; lastStyle = style;
#if UNITY_IOS && !UNITY_EDITOR
            try { SM_Haptic(style); } catch { }
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (androidMs <= 0) return;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                    vib.Call("vibrate", androidMs);
            }
            catch { }
#endif
        }
    }
}

using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Accessibility / comfort options stored on the device.</summary>
    public static class GameSettings
    {
        /// <summary>Columns scroll slower (relaxed play).</summary>
        public static bool CalmMode
        {
            get { return PlayerPrefs.GetInt("calm", 0) == 1; }
            set { PlayerPrefs.SetInt("calm", value ? 1 : 0); }
        }

        /// <summary>No screen shake, screen flashes or hit-stop (photosensitivity, motion sickness, weak phones).</summary>
        public static bool ReduceEffects
        {
            get { return PlayerPrefs.GetInt("reduce_fx", 0) == 1; }
            set { PlayerPrefs.SetInt("reduce_fx", value ? 1 : 0); }
        }

        /// <summary>Fewer particles and lighter effects for weak phones. Chosen automatically on first launch, can be changed in settings.</summary>
        public static bool LowPower
        {
            get
            {
                int v = PlayerPrefs.GetInt("low_power", -1);
                if (v < 0)
                {
                    // first run: weak hardware (little RAM or few cores) starts in low power mode
                    v = (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500) || SystemInfo.processorCount <= 4 ? 1 : 0;
                    PlayerPrefs.SetInt("low_power", v);
                }
                return v == 1;
            }
            set { PlayerPrefs.SetInt("low_power", value ? 1 : 0); }
        }

        /// <summary>Bigger buttons and texts everywhere (older players, tablets held at arm's length).</summary>
        public static bool BigUi
        {
            get { return PlayerPrefs.GetInt("big_ui", 0) == 1; }
            set { PlayerPrefs.SetInt("big_ui", value ? 1 : 0); }
        }


        /// <summary>Reference resolution for the CanvasScaler: a smaller reference = everything drawn larger.</summary>
        public static UnityEngine.Vector2 UiReference { get { return BigUi ? new UnityEngine.Vector2(940, 1670) : new UnityEngine.Vector2(1080, 1920); } }

        public const float CalmFactor = 0.6f;
    }
}

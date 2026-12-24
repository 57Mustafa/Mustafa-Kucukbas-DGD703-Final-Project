using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// The BIG TEXT option: small and medium texts grow up to 25 %, but only as far as their own box allows,
    /// so nothing leaves its card or the screen. Sits on every label (see Fx.MakeText and AddTo).
    /// </summary>
    public class BigText : MonoBehaviour
    {
        const float LargestSize = 60f;                                   // titles are big enough already
        static readonly float[] Steps = { 1.25f, 1.18f, 1.1f };

        static event Action Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetListeners() { Changed = null; }

        public static void RefreshAll() { Changed?.Invoke(); }

        /// <summary>Texts that were made in the scene.</summary>
        public static void AddTo(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                if (!t.enableAutoSizing && t.GetComponent<BigText>() == null) t.gameObject.AddComponent<BigText>();
        }

        Text text;
        TMP_Text tmp;
        float baseSize, applied;
        bool busy;

        void Awake()
        {
            text = GetComponent<Text>();
            tmp = GetComponent<TMP_Text>();
            baseSize = applied = Size;
            if (text != null) text.RegisterDirtyLayoutCallback(Fit); else tmp.RegisterDirtyLayoutCallback(Fit);
            Changed += Fit;
        }

        /// <summary>Pages and cards are built while they are hidden, so the size is checked when they open.</summary>
        void OnEnable() { Fit(); }

        void OnDestroy()
        {
            Changed -= Fit;
            if (text != null) text.UnregisterDirtyLayoutCallback(Fit); else if (tmp != null) tmp.UnregisterDirtyLayoutCallback(Fit);
        }

        void OnRectTransformDimensionsChange() { if (baseSize > 0f) Fit(); }

        float Size
        {
            get { return text != null ? text.fontSize : tmp.fontSize; }
            set { if (text != null) text.fontSize = Mathf.RoundToInt(value); else tmp.fontSize = value; }
        }

        void Fit()
        {
            if (busy) return;
            if (!Mathf.Approximately(Size, applied)) baseSize = applied = Size;       // the size was changed from outside
            if (baseSize > LargestSize || (text != null && text.resizeTextForBestFit)) return;
            if (!GameSettings.BigUi && Mathf.Approximately(Size, baseSize)) return;
            busy = true;
            float chosen = baseSize;
            if (GameSettings.BigUi)
                foreach (float step in Steps)
                {
                    Size = baseSize * step;
                    if (Fits()) { chosen = baseSize * step; break; }
                }
            Size = chosen;
            applied = Size;
            busy = false;
        }

        bool Fits()
        {
            var box = ((RectTransform)transform).rect;
            float width = box.width * 0.85f;                             // a little air left and right
            if (text != null)
                return text.preferredHeight <= box.height && (text.horizontalOverflow == HorizontalWrapMode.Wrap || text.preferredWidth <= width);
            bool wraps = tmp.textWrappingMode != TextWrappingModes.NoWrap;
            var need = tmp.GetPreferredValues(tmp.text, wraps ? box.width : Mathf.Infinity, Mathf.Infinity);
            return need.y <= box.height && need.x <= width;
        }
    }
}

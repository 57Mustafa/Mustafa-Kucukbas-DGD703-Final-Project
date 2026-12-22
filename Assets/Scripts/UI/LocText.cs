using TMPro;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Translates a text that was typed in the scene. The English text is the key (see Loc);
    /// the label changes when the player switches the language in the options.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocText : MonoBehaviour
    {
        TMP_Text label;
        string key;

        void OnEnable()
        {
            if (label == null)
            {
                label = GetComponent<TMP_Text>();
                key = label.text;
            }
            Loc.OnChanged += Apply;
            Apply();
        }

        void OnDisable() { Loc.OnChanged -= Apply; }

        void Apply() { label.text = Loc.T(key); }
    }
}

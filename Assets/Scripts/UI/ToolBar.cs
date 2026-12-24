using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// The booster bar under the board: hammer, cannon, freeze, slot spin and rewind, each with a count bubble.
    /// Locked boosters show a padlock and their unlock level. With none left a green "+" shows:
    /// the first tap shows the price, a second tap buys one.
    /// </summary>
    public class ToolBar : MonoBehaviour
    {
        [Serializable]
        public class Slot
        {
            public Button button;
            public Image face, icon, glow;
            public GameObject countGo, plusGo, lockGo, priceGo;
            public Text count, lockText, price;
            [NonSerialized] public float buyUntil;
        }

        [SerializeField] Slot[] slots;       // in the order of Tools

        public Action<int> OnPressed;
        int armed = -1;
        int pointed; float pointUntil;       // boosters that were just explained: they glow for a few seconds

        void Awake()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                int tool = i;
                slots[i].priceGo.SetActive(false);
                slots[i].button.onClick.AddListener(() => { Sfx.I.Play(Sfx.I.click); Haptic.Light(); OnPressed?.Invoke(tool); });
            }
        }

        public void Refresh()
        {
            for (int t = 0; t < Tools.Count; t++)
            {
                var s = slots[t];
                bool open = Tools.Unlocked(t);
                int n = Tools.Owned(t);
                s.lockGo.SetActive(!open);
                s.icon.color = open ? Color.white : new Color(0.45f, 0.4f, 0.55f, 0.6f);
                s.face.color = open ? new Color(0.45f, 0.3f, 0.85f) : new Color(0.25f, 0.2f, 0.35f);
                s.countGo.SetActive(open && n > 0);
                s.plusGo.SetActive(open && n <= 0);
                s.count.text = n.ToString();
                s.lockText.text = Loc.F("Lv {0}", Tools.UnlockLevel[t]);
                s.price.text = Tools.Price(t).ToString();
            }
        }

        public void SetArmed(int t) { armed = t; }

        /// <summary>Lets the given boosters (bitmask) glow and rock, so the player finds what was just explained.</summary>
        public void PointAt(int tools, float seconds = 6f) { pointed = tools; pointUntil = Time.unscaledTime + seconds; }

        /// <summary>First tap with none left shows the price; a second tap within a few seconds confirms.</summary>
        public bool ConfirmBuy(int t)
        {
            var s = slots[t];
            if (Time.unscaledTime < s.buyUntil) { s.buyUntil = 0f; s.priceGo.SetActive(false); return true; }
            foreach (var other in slots) { other.buyUntil = 0f; other.priceGo.SetActive(false); }
            s.buyUntil = Time.unscaledTime + 3f;
            s.priceGo.SetActive(true);
            var tr = s.priceGo.transform;
            tr.DOKill();
            tr.localScale = Vector3.one * 0.6f;
            tr.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(s.priceGo);
            return false;
        }

        public void Tick()
        {
            for (int t = 0; t < slots.Length; t++)
            {
                var s = slots[t];
                bool on = armed == t || ((pointed & (1 << t)) != 0 && Time.unscaledTime < pointUntil);
                var c = s.glow.color;
                c.a = Mathf.MoveTowards(c.a, on ? 0.75f + Mathf.Sin(Time.unscaledTime * 8f) * 0.2f : 0f, Time.unscaledDeltaTime * 4f);
                s.glow.color = c;
                s.icon.rectTransform.localRotation = on ? Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 10f) * 10f) : Quaternion.identity;
                if (s.priceGo.activeSelf && Time.unscaledTime > s.buyUntil) s.priceGo.SetActive(false);
            }
        }
    }
}

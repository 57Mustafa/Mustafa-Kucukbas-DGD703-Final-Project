using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Header of the home screen: stars, coins (tap = shop), lives with the regeneration timer (tap = lives card).</summary>
    public class TopBar : MonoBehaviour
    {
        [SerializeField] TMP_Text starsText;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] TMP_Text livesText;
        [SerializeField] Button coinsButton;
        [SerializeField] Button livesButton;

        /// <summary>Flying coins land here.</summary>
        public RectTransform CoinsRect { get { return (RectTransform)coinsButton.transform; } }

        bool animating;
        float nextTick;

        public void Init(Action onShop, Action onLives)
        {
            coinsButton.onClick.AddListener(() => onShop());
            livesButton.onClick.AddListener(() => onLives());
            livesText.textWrappingMode = TextWrappingModes.NoWrap;      // "2  29:58" stays on one line
            Economy.Changed += Refresh;
            Refresh();
        }

        public void Refresh()
        {
            starsText.text = SaveSystem.Data.totalStars.ToString();
            if (!animating) coinsText.text = Economy.Coins.ToString();
            RefreshLives();
        }

        /// <summary>Lets a coin-fly animation drive the displayed number instead of the real balance.</summary>
        public void SetDisplayedCoins(int value) { animating = true; coinsText.text = value.ToString(); }
        public void EndCoinAnimation() { animating = false; coinsText.text = Economy.Coins.ToString(); }

        void RefreshLives()
        {
            int lives = Economy.Lives;
            livesText.text = lives >= Economy.MaxLives ? lives + " " + Loc.T("MAX") : lives + "  " + Economy.FormatTime(Economy.SecondsToNextLife);
        }

        void Update()
        {
            if (SaveSystem.Data == null || Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 1f;
            RefreshLives();
        }
    }
}

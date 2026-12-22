using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>The treasure chest opening sequence shared by the daily gift and the win bonus.</summary>
    public static class ChestAnim
    {
        /// <summary>Chest shakes, bursts open, coins pour out and fly to the wallet.</summary>
        public static IEnumerator Open(Image chest, int amount, RectTransform wallet, Action<int> onCoin, string banner)
        {
            var t = chest.transform;
            var fx = Ui.Fx;
            Sfx.I.Play(Sfx.I.whoosh, 0.7f);
            for (float x = 0; x < 0.6f; x += Time.unscaledDeltaTime)
            {
                float k = x / 0.6f;
                t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(x * 60f) * (6f + 16f * k));
                t.localScale = Vector3.one * (1f + 0.15f * k);
                if (Mathf.Repeat(x, 0.12f) < Time.unscaledDeltaTime) { Sfx.I.Play(Sfx.I.click, 0.8f + k, 0.8f); Haptic.Light(); }
                yield return null;
            }
            t.localRotation = Quaternion.identity;
            chest.sprite = Art.ChestOpen;
            Sfx.I.Play(Sfx.I.win, 1.2f);
            Haptic.Heavy();
            fx.Flash(new Color(1f, 0.95f, 0.6f, 0.55f), 0.4f);
            fx.Confetti(60);
            Vector3 wp = Ui.BoardPoint(t.position);
            fx.Burst(wp, new Color(1f, 0.85f, 0.25f), 36, 11f, 0.34f);
            fx.Ring(wp, Color.white, 5f);
            Ui.Run(Fx.Scale(t, Vector3.one, 0.5f, Fx.OutElastic));
            t.localScale = Vector3.one * 1.5f;
            fx.FloatText(wp + Vector3.up * 1.5f, banner, new Color(1f, 0.9f, 0.4f), 90);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Ui.Run(Ui.FlyCoins(t.position, wallet, Mathf.Clamp(amount / 6, 8, 18), amount, onCoin));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>More settings (comfort and language), opened from the Settings panel: one row per option (icon-free label on the left, a sliding on/off switch on the right).</summary>
    public class OptionsPopup
    {
        public readonly Popup P;
        readonly CreditsPopup credits = new CreditsPopup();
        readonly Text versionText, langValue;

        class Toggle
        {
            public Func<bool> get;
            public Image track;
            public RectTransform knob;
            public Text onOff;
            public float pos;
        }
        readonly List<Toggle> toggles = new List<Toggle>();

        static readonly Color OnC = new Color(0.35f, 0.85f, 0.35f), OffC = new Color(0.32f, 0.27f, 0.45f);

        public OptionsPopup()
        {
            P = new Popup("Options", new Vector2(920, 1260));
            var c = P.Card;
            Ui.Label(c, "OPTIONS", 96, Color.white, Ui.C, new Vector2(0, 500), new Vector2(820, 130));
            float y = 370, step = 116;
            Row(c, y, "VIBRATION", () => Haptic.Enabled, () => { Haptic.Enabled = !Haptic.Enabled; Haptic.Medium(); });     // a tap confirms it is on
            Row(c, y -= step, "CALM SCROLL", () => GameSettings.CalmMode, () => GameSettings.CalmMode = !GameSettings.CalmMode);
            Row(c, y -= step, "LESS SHAKE & FLASH", () => GameSettings.ReduceEffects, () => GameSettings.ReduceEffects = !GameSettings.ReduceEffects);
            Row(c, y -= step, "LOW POWER MODE", () => GameSettings.LowPower, () => GameSettings.LowPower = !GameSettings.LowPower);
            Row(c, y -= step, "BIG TEXT", () => GameSettings.BigUi, () => GameSettings.BigUi = !GameSettings.BigUi);

            // language: a blue chip that flips between the two languages
            var lr = RowCard(c, y -= step, "LANGUAGE");
            var chip = Ui.BlueBtn(lr, "", new Vector2(1f, 0.5f), new Vector2(-18, 4), new Vector2(250, 96), 40, () =>
            {
                Sfx.I.Play(Sfx.I.toggle);
                Loc.Toggle();
            });
            langValue = Ui.Label(chip.transform, "", 40, Color.white, Ui.C, new Vector2(0, 8), new Vector2(240, 70));

            Ui.GreenBtn(c, "CLOSE", Ui.C, new Vector2(0, -400), new Vector2(480, 150), 64, P.Hide);
            versionText = Ui.Label(c, "", 28, new Color(1f, 1f, 1f, 0.5f), Ui.C, new Vector2(-330, -530), new Vector2(180, 44));
            // tiny, out-of-the-way credits link
            var creditsLink = Ui.Label(c, "Credits", 28, new Color(1f, 1f, 1f, 0.6f), Ui.C, new Vector2(330, -530), new Vector2(180, 44));
            creditsLink.raycastTarget = true;
            var cb = creditsLink.gameObject.AddComponent<Button>();
            cb.targetGraphic = creditsLink; cb.transition = Selectable.Transition.None;
            cb.onClick.AddListener(() => { Sfx.I.Play(Sfx.I.click); credits.P.Show(); });
            Ui.Bind(Refresh);
            P.Shown += () => { Refresh(); foreach (var t in toggles) t.pos = t.get() ? 1f : 0f; Place(); };
        }

        RectTransform RowCard(Transform parent, float y, string key)
        {
            var card = Ui.Img(parent, "Row", Art.Hud ?? Util.Rounded(), Color.white, Ui.C, new Vector2(0, y), new Vector2(780, 104), true);
            card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Ui.Label(card.transform, key, 40, Color.white, new Vector2(0f, 0.5f), new Vector2(36, 4), new Vector2(460, 70), TextAnchor.MiddleLeft)
                .rectTransform.pivot = new Vector2(0f, 0.5f);
            return card.rectTransform;
        }

        void Row(Transform parent, float y, string key, Func<bool> get, Action flip)
        {
            var card = RowCard(parent, y, key);
            // switch: rounded track with a white knob that slides
            var track = Ui.Img(card, "Track", Util.Rounded(), OffC, new Vector2(1f, 0.5f), new Vector2(-24, 2), new Vector2(170, 76), true);
            track.rectTransform.pivot = new Vector2(1f, 0.5f);
            track.raycastTarget = true;
            var rim = Ui.Img(track.transform, "Rim", Util.RoundedOutline(), new Color(0.12f, 0.05f, 0.28f), Ui.C, Vector2.zero, new Vector2(176, 82), true);
            rim.rectTransform.anchorMin = Vector2.zero; rim.rectTransform.anchorMax = Vector2.one;
            rim.rectTransform.sizeDelta = new Vector2(6, 6);
            var onOff = Ui.Label(track.transform, "", 26, Color.white, Ui.C, Vector2.zero, new Vector2(90, 40));
            var knob = Ui.Img(track.transform, "Knob", Util.Disc(), Color.white, Ui.C, Vector2.zero, new Vector2(64, 64));
            Ui.Img(knob.transform, "Shade", Util.Disc(), new Color(0.85f, 0.85f, 0.95f), Ui.C, new Vector2(0, -4), new Vector2(52, 52));
            var t = new Toggle { get = get, track = track, knob = knob.rectTransform, onOff = onOff, pos = get() ? 1f : 0f };
            toggles.Add(t);
            var b = track.gameObject.AddComponent<Button>();
            b.targetGraphic = track; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.I.Play(Sfx.I.toggle); Haptic.Light(); flip(); Refresh(); });
            track.gameObject.AddComponent<PressScale>();
        }

        void Place()
        {
            foreach (var t in toggles)
            {
                t.knob.anchoredPosition = new Vector2(Mathf.Lerp(-48f, 48f, t.pos), 0);
                t.track.color = Color.Lerp(OffC, OnC, t.pos);
                bool on = t.pos > 0.5f;
                t.onOff.rectTransform.anchoredPosition = new Vector2(on ? -36f : 36f, 2);
                t.onOff.text = Loc.T(on ? "ON" : "OFF");
            }
        }

        /// <summary>ESC / back: closes the credits first, then the options.</summary>
        public void Back() { if (credits.P.IsOpen) credits.P.Hide(); else P.Hide(); }

        /// <summary>Called every frame by the game: knobs glide to their new side.</summary>
        public void Tick()
        {
            if (!P.IsOpen) return;
            foreach (var t in toggles) t.pos = Mathf.MoveTowards(t.pos, t.get() ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            Place();
        }

        public void Refresh()
        {
            if (langValue == null) return;
            langValue.text = Loc.T(Loc.Tr ? "TURKISH" : "ENGLISH");
            versionText.text = "v" + Application.version;
            Place();
        }
    }
}

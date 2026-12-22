using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Third-party credits and licences (reached from a small link at the bottom of Settings).</summary>
    public class CreditsPopup
    {
        public readonly Popup P;

        const string Body =
            "SOUND & MUSIC\n" +
            "Original, made for this game\n\n" +
            "FONTS\n" +
            "Scroll Display: Lilita One + Turkish letters\n" +
            "Lilita One - Copyright (c) 2011 Juan Montoreano\n" +
            "License: SIL Open Font License 1.1\n\n" +
            "ART\n" +
            "Created with ComfyUI and Stable Diffusion XL\n" +
            "(CreativeML Open RAIL++-M License)\n\n" +
            "ENGINE\n" +
            "Made with Unity\n" +
            "Tweens: DOTween by Demigiant";

        public CreditsPopup()
        {
            P = new Popup("Credits", new Vector2(940, 1560));
            var c = P.Card;
            Ui.Label(c, "CREDITS", 96, Color.white, Ui.C, new Vector2(0, 650), new Vector2(820, 120));
            var t = Ui.Fx.MakeText(c, Body, 36, Ui.Ice, TextAnchor.UpperCenter);
            Ui.Place(t.rectTransform, Ui.C, new Vector2(0, 40), new Vector2(840, 1060));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.05f;
            Ui.GreenBtn(c, "CLOSE", Ui.C, new Vector2(0, -620), new Vector2(480, 160), 64, P.Hide);
        }
    }
}

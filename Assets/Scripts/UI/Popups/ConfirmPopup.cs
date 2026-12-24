using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// "Are you sure?" card for everything that cannot be taken back: losing a life, spending coins, quitting.
    /// The green button is the safe or main choice, the coral one leaves or cancels. ESC and a tap outside only close the card.
    /// </summary>
    public class ConfirmPopup
    {
        public readonly Popup P;
        readonly Text title, body, greenLabel, coralLabel;
        Action onGreen, onCoral;

        public ConfirmPopup()
        {
            P = new Popup("Confirm", new Vector2(900, 900)) { TapOutsideCloses = true };
            var c = P.Card;
            title = Ui.Label(c, "", 80, Ui.Gold, Ui.C, new Vector2(0, 310), new Vector2(820, 120));
            body = Ui.Label(c, "", 46, Color.white, Ui.C, new Vector2(0, 130), new Vector2(760, 200));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            var green = Ui.Primary(c, " ", new Vector2(0, -90), () => Choose(onGreen));
            var coral = Ui.Close(c, " ", new Vector2(0, -290), () => Choose(onCoral));
            green.name = "GreenButton"; coral.name = "CoralButton";
            greenLabel = green.GetComponentInChildren<Text>();
            coralLabel = coral.GetComponentInChildren<Text>();
            greenLabel.fontSize = 64; coralLabel.fontSize = 56;
        }

        public void Show(string titleKey, string bodyText, string greenKey, Action green, string coralKey, Action coral)
        {
            title.text = Loc.T(titleKey);
            body.text = bodyText;
            greenLabel.text = Loc.T(greenKey);
            coralLabel.text = Loc.T(coralKey);
            onGreen = green; onCoral = coral;
            P.Show();
        }

        void Choose(Action action)
        {
            if (!P.IsOpen) return;
            P.Hide();
            action?.Invoke();
        }
    }
}

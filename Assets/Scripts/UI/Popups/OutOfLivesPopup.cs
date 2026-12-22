using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>"No lives left": wait for the timer or refill with coins.</summary>
    public class OutOfLivesPopup
    {
        public readonly Popup P;
        readonly Text title, timer, cost, msg, closeLabel;
        readonly RectTransform refillRT;
        readonly Action onRefilled;

        public OutOfLivesPopup(Action onRefilled)
        {
            this.onRefilled = onRefilled;
            P = new Popup("OutOfLives", new Vector2(940, 1250));
            var c = P.Card;
            title = Ui.Label(c, "NO LIVES LEFT!", 88, Color.white, Ui.C, new Vector2(0, 480), new Vector2(860, 130));
            var heart = Ui.Img(c, "Heart", Art.Heart, Color.white, Ui.C, new Vector2(0, 220), new Vector2(330, 330));
            heart.gameObject.AddComponent<PressScale>().pulse = true;
            timer = Ui.Label(c, "", 58, Ui.Gold, Ui.C, new Vector2(0, -20), new Vector2(860, 80));
            var btn = Ui.GreenBtn(c, "", Ui.C, new Vector2(0, -190), new Vector2(760, 200), 60, Refill, true);
            refillRT = (RectTransform)btn.transform;
            Ui.Label(btn.transform, "REFILL", 62, Color.white, Ui.C, new Vector2(-130, 8), new Vector2(380, 90));
            Ui.Img(btn.transform, "Coin", Art.Coin, Color.white, Ui.C, new Vector2(130, 8), new Vector2(84, 84));
            cost = Ui.Label(btn.transform, Economy.LivesRefillPrice.ToString(), 62, new Color(1f, 0.95f, 0.5f), Ui.C, new Vector2(235, 6), new Vector2(150, 90));
            msg = Ui.Label(c, "", 40, new Color(1f, 0.5f, 0.45f), Ui.C, new Vector2(0, -330), new Vector2(860, 50));
            closeLabel = Ui.BlueBtn(c, "WAIT", Ui.C, new Vector2(0, -450), new Vector2(460, 150), 58, P.Hide).GetComponentInChildren<Text>();
        }

        public void Show()
        {
            msg.text = "";
            // the "+" of the lives pill opens this card too, also when nothing is missing
            bool full = Economy.LivesFull;
            title.text = Loc.T(full ? "LIVES" : "NO LIVES LEFT!");
            closeLabel.text = Loc.T(full ? "CLOSE" : "WAIT");
            refillRT.gameObject.SetActive(!full);
            Tick();
            P.Show();
        }

        void Refill()
        {
            if (Economy.LivesFull) { P.Hide(); return; }
            if (Economy.BuyLivesRefill())
            {
                Sfx.I.Play(Sfx.I.win, 1.3f, 0.7f);
                Haptic.Medium();
                P.Hide();
                onRefilled();
            }
            else
            {
                msg.text = Loc.T("Not enough coins!");
                Ui.Run(Ui.Shake(refillRT));
                Sfx.I.Play(Sfx.I.leak, 1.3f, 0.5f);
                Haptic.Heavy();
            }
        }

        public void Tick()
        {
            double s = Economy.SecondsToNextLife;
            timer.text = Economy.LivesFull ? Loc.T("Lives are full!") : Loc.F("Next life in {0}", Economy.FormatTime(s));
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    public class LosePopup
    {
        public readonly Popup P;
        readonly Text cost, msg, wallet, score;
        readonly RectTransform continueRT, walletRT;
        readonly Func<bool> onContinue;
        int costValue;
        bool timed;
        Text titleLbl, contLbl, closeLbl;
        RectTransform missingRow;

        public LosePopup(Func<bool> onContinue, Action onRetry, Action onHome)
        {
            this.onContinue = onContinue;
            P = new Popup("Lose", new Vector2(980, 1480));
            var c = P.Card;
            if (Ui.Mascot(c, new Vector2(0, 568), 322, 2) == null)
            {
                var scene = Ui.Img(c, "Scene", Art.Get("UI_Icon_SadCloud") ?? Art.Heart, Color.white, Ui.C, new Vector2(0, 545), new Vector2(300, 300));
                scene.gameObject.AddComponent<PressScale>().pulse = true;
            }
            titleLbl = Ui.Label(c, "OUT OF MOVES!", 86, Ui.Gold, Ui.C, new Vector2(0, 358), new Vector2(900, 120));
            closeLbl = Ui.Label(c, "Keep going? You are so close!", 40, Color.white, Ui.C, new Vector2(0, 286), new Vector2(900, 56));
            score = Ui.Label(c, "", 46, Ui.Ice, Ui.C, new Vector2(0, 232), new Vector2(900, 56));
            // what is still missing, in a recessed tray
            var tray = Ui.Img(c, "MissingTray", Art.Hud ?? Util.Rounded(), Color.white, Ui.C, new Vector2(0, 114), new Vector2(760, 170), true);
            Ui.Label(tray.transform, "STILL NEEDED", 32, new Color(1f, 0.85f, 0.5f), Ui.TopC, new Vector2(0, -14), new Vector2(600, 40));
            missingRow = new GameObject("Missing", typeof(RectTransform)).GetComponent<RectTransform>();
            missingRow.SetParent(tray.transform, false);
            Ui.Place(missingRow, Ui.C, new Vector2(0, -16), new Vector2(740, 100));
            var cont = Ui.GreenBtn(c, "", Ui.C, new Vector2(0, -95), new Vector2(760, 210), 70, Try, true);
            continueRT = (RectTransform)cont.transform;
            var lbl = Ui.Label(cont.transform, "", 66, Color.white, Ui.C, new Vector2(-150, 8), new Vector2(420, 90));
            contLbl = lbl;
            Ui.Bind(() => lbl.text = timed ? Loc.F("+{0} SEC", 10) : Loc.F("+{0} MOVES", ContinueMoves));
            Ui.Img(cont.transform, "Coin", Art.Coin, Color.white, Ui.C, new Vector2(150, 10), new Vector2(90, 90));
            cost = Ui.Label(cont.transform, "100", 66, new Color(1f, 0.95f, 0.5f), Ui.C, new Vector2(255, 8), new Vector2(160, 90));
            msg = Ui.Label(c, "", 40, new Color(1f, 0.45f, 0.4f), Ui.C, new Vector2(0, -240), new Vector2(900, 56));
            Ui.BlueBtn(c, "TRY AGAIN", Ui.C, new Vector2(0, -370), new Vector2(600, 180), 70, () => onRetry());
            Ui.RedBtn(c, "HOME", Ui.C, new Vector2(0, -565), new Vector2(360, 130), 50, () => onHome());
            var w = Ui.Pill(P.Root.transform, Ui.TopC, new Vector2(0, -40), new Vector2(420, 100), Art.Coin, out wallet);
            walletRT = w.rectTransform;
        }

        public const int ContinueMoves = EconomyConfig.ContinueMoves;

        /// <summary>Shows each unfinished goal as "icon  x3" so the player sees how close they are.</summary>
        public void ShowMissing(LevelSession s)
        {
            timed = s.Timed;
            score.text = Loc.F("Score  {0}", s.Score);
            titleLbl.text = Loc.T(timed ? "TIME'S UP!" : "OUT OF MOVES!");
            contLbl.text = timed ? Loc.F("+{0} SEC", 10) : Loc.F("+{0} MOVES", ContinueMoves);
            // honest encouragement: only say "so close" when the player really was
            float f = s.Fraction;
            closeLbl.text = Loc.T(f >= 0.8f ? "Keep going? You are so close!" : f >= 0.45f ? "Keep going? You are halfway there!" : "Keep going? You can still do it!");
            for (int i = missingRow.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(missingRow.GetChild(i).gameObject);
            var parts = new System.Collections.Generic.List<int>();
            for (int i = 0; i < s.Def.goals.Count; i++) if (s.Progress[i] < s.Def.goals[i].count) parts.Add(i);
            float w = 220f, x0 = -(parts.Count - 1) * w / 2f;
            for (int k = 0; k < parts.Count; k++)
            {
                var g = s.Def.goals[parts[k]];
                int left = g.count - s.Progress[parts[k]];
                Sprite icon = Art.Goal(g);
                Ui.Img(missingRow, "Icon", icon, Color.white, Ui.C, new Vector2(x0 + k * w - 52, 0), new Vector2(84, 84));
                Ui.Label(missingRow, (g.kind == (int)GoalKind.Score ? "" : "x") + left, 52, Color.white, Ui.C, new Vector2(x0 + k * w + 82, 2), new Vector2(150, 80), TextAnchor.MiddleLeft);
            }
        }

        public void Show(int costCoins)
        {
            costValue = costCoins;
            cost.text = costCoins.ToString();
            wallet.text = Economy.Coins.ToString();
            msg.text = "";
            P.Show();
        }

        void Try()
        {
            if (Economy.Coins < costValue)
            {
                msg.text = Loc.T("Not enough coins!");
                Ui.Run(Ui.Shake(continueRT));
                Ui.Run(Ui.Punch(walletRT));
                Sfx.I.Play(Sfx.I.leak, 1.3f, 0.5f);
                Haptic.Fail();
                return;
            }
            if (onContinue()) P.Hide();
        }
    }
}

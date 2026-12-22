using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>First time a booster is used: Sevo the mascot explains it in two lines. Shown once per tool.</summary>
    public class ToolTipPopup
    {
        public readonly Popup P;
        readonly Image icon;
        readonly Text nameText, desc, help;
        Action onClose;

        public ToolTipPopup()
        {
            P = new Popup("ToolTip", new Vector2(940, 1160));
            var c = P.Card;
            Ui.Label(c, "NEW BOOSTER", 44, new Color(1f, 0.9f, 0.55f), Ui.C, new Vector2(0, 500), new Vector2(800, 60));
            Ui.Mascot(c, new Vector2(-290, 280), 330, 1);
            var glow = Ui.Img(c, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.8f), Ui.C, new Vector2(290, 300), new Vector2(520, 520));
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            icon = Ui.Img(c, "Icon", Art.Star, Color.white, Ui.C, new Vector2(290, 300), new Vector2(290, 290));
            icon.gameObject.AddComponent<PressScale>().pulse = true;
            nameText = Ui.Label(c, "", 88, Ui.Gold, Ui.C, new Vector2(0, 60), new Vector2(860, 120));
            var card = Ui.Card(c, Ui.C, new Vector2(0, -150), new Vector2(820, 270), Color.white);
            desc = Ui.Label(card.transform, "", 40, Color.white, Ui.C, new Vector2(0, 12), new Vector2(740, 230));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            help = Ui.Label(c, "", 44, new Color(0.6f, 1f, 0.7f), Ui.C, new Vector2(0, -345), new Vector2(860, 70));
            Ui.GreenBtn(c, "GOT IT!", Ui.C, new Vector2(0, -470), new Vector2(560, 180), 76, P.Hide, true);
            P.Hidden += () => { var cb = onClose; onClose = null; if (cb != null) cb(); };
        }

        public void Show(int tool, Action closed)
        {
            onClose = closed;
            icon.sprite = Tools.Icon(tool);
            nameText.text = Loc.T(Tools.NameKey(tool));
            desc.text = Loc.T(Tools.LongKey(tool));
            help.text = Loc.T(Tools.NeedsTarget(tool) ? Tools.HelpKey(tool) : "TAP TO USE");
            P.Show();
        }
    }
}

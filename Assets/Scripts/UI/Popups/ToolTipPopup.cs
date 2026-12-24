using System;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// The explanation card: Sevo shows one new thing (booster, obstacle, goal, level type) while the board waits.
    /// A picture row shows what to do, or a green line says it in words.
    /// </summary>
    public class ToolTipPopup
    {
        public readonly Popup P;
        readonly Image icon;
        readonly Text header, nameText, desc, help, page;
        readonly RectTransform demo;
        Action onClose;

        const float ItemSize = 104f, ItemStep = 96f, DemoY = -335f;

        public ToolTipPopup()
        {
            P = new Popup("ToolTip", new Vector2(980, 1400));
            var c = P.Card;
            header = Ui.Label(c, "", 60, new Color(1f, 0.9f, 0.55f), Ui.C, new Vector2(0, 585), new Vector2(760, 80));
            page = Ui.Label(c, "", 40, new Color(0.85f, 0.8f, 1f), Ui.C, new Vector2(385, 588), new Vector2(130, 60));
            Ui.Mascot(c, new Vector2(-270, 335), 430, 0);
            var glow = Ui.Img(c, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.8f), Ui.C, new Vector2(230, 335), new Vector2(560, 560));
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            icon = Ui.Img(c, "Icon", Art.Star, Color.white, Ui.C, new Vector2(230, 335), new Vector2(330, 330));
            icon.preserveAspect = true;
            icon.gameObject.AddComponent<PressScale>().pulse = true;
            nameText = Ui.Label(c, "", 92, Ui.Gold, Ui.C, new Vector2(0, 65), new Vector2(880, 120));
            var card = Ui.Card(c, Ui.C, new Vector2(0, -130), new Vector2(860, 250), Color.white);
            desc = Ui.Label(card.transform, "", 48, Color.white, Ui.C, new Vector2(0, 6), new Vector2(780, 210));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            help = Ui.Label(c, "", 46, new Color(0.6f, 1f, 0.7f), Ui.C, new Vector2(0, DemoY), new Vector2(860, 120));
            help.horizontalOverflow = HorizontalWrapMode.Wrap;
            demo = new GameObject("Demo", typeof(RectTransform)).GetComponent<RectTransform>();
            demo.SetParent(c, false);
            Ui.Place(demo, Ui.C, new Vector2(0, DemoY), new Vector2(860, 130));
            Ui.Primary(c, "GOT IT!", new Vector2(0, -530), P.Hide);
            P.Hidden += () => { var cb = onClose; onClose = null; if (cb != null) cb(); };
        }

        /// <summary>A booster that is tapped before its card was shown.</summary>
        public void Show(int tool, Action closed)
        {
            Show(Intros.ForTool(tool, Tools.NeedsTarget(tool) ? Tools.HelpKey(tool) : "TAP TO USE"), closed);
        }

        /// <summary>number / count: "1/2" in the corner when several cards follow each other.</summary>
        public void Show(IntroCard card, Action closed, int number = 1, int count = 1)
        {
            onClose = closed;
            header.text = Loc.T(card.header);
            page.text = count > 1 ? number + "/" + count : "";
            icon.sprite = card.icon != null ? card.icon : Art.Star;
            nameText.text = Loc.T(card.title).ToUpper(CultureInfo.GetCultureInfo(Loc.Tr ? "tr-TR" : "en-US"));
            desc.text = Loc.T(card.text);
            help.text = string.IsNullOrEmpty(card.help) ? "" : Loc.T(card.help);
            BuildDemo(card);
            P.Show();
        }

        /// <summary>Linked items, the obstacle beside them, "=" and what comes out. The pieces pop in from left to right.</summary>
        void BuildDemo(IntroCard card)
        {
            for (int i = demo.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(demo.GetChild(i).gameObject);
            demo.gameObject.SetActive(card.match != null);
            if (card.match == null) return;

            int n = card.match.Length;
            bool block = card.obstacle != null;
            float width = (n + (block ? 1 : 0) + 2) * ItemStep;
            float x = -width / 2f + ItemStep / 2f;
            var line = Ui.Img(demo, "Link", Util.Rounded(), new Color(1f, 0.85f, 0.35f), Ui.C, new Vector2(x + (n - 1) * ItemStep / 2f, 0), new Vector2((n - 1) * ItemStep, 26), true);
            line.transform.SetAsFirstSibling();
            int step = 0;
            for (int i = 0; i < n; i++, x += ItemStep) Piece(card.match[i], x, ref step);
            if (block)
            {
                if (card.inside != null) Piece(card.inside, x, ref step, 0.8f);
                Piece(card.obstacle, x, ref step);
                x += ItemStep;
            }
            Ui.Label(demo, "=", 90, Ui.Gold, Ui.C, new Vector2(x, 4), new Vector2(ItemStep, 110));
            x += ItemStep;
            Piece(card.result, x, ref step, 1.1f);
        }

        void Piece(Sprite sprite, float x, ref int step, float scale = 1f)
        {
            var img = Ui.Img(demo, "Piece", sprite != null ? sprite : Art.Star, Color.white, Ui.C, new Vector2(x, 0), Vector2.one * ItemSize * scale);
            img.preserveAspect = true;
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = new Vector2(x, 0);
            img.rectTransform.localScale = Vector3.zero;
            img.rectTransform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetDelay(0.3f + step * 0.08f).SetUpdate(true).SetLink(img.gameObject);
            step++;
        }
    }
}

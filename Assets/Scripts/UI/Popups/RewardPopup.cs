using System;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// One generic "you got a gift" card with the cheering mascot: welcome back, milestones, lucky slot prizes.
    /// Coins, one in-game booster and / or one pre-level booster can be handed out; the claim button pays them.
    /// </summary>
    public class RewardPopup
    {
        public readonly Popup P;
        readonly Text title, body;
        readonly GameObject coinRow, toolRow, boosterRow;
        readonly Text coinText, toolText, boosterText;
        readonly Image toolIcon, boosterIcon;
        int coins, tool = -1, toolCount, booster = -1, boosterCount;
        bool claimed;
        Action after;

        public RewardPopup()
        {
            P = new Popup("Reward", new Vector2(940, 1240));
            var c = P.Card;
            title = Ui.Label(c, "", 90, Ui.Gold, Ui.C, new Vector2(0, 520), new Vector2(880, 130));
            var glow = Ui.Img(c, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.8f), Ui.C, new Vector2(0, 260), new Vector2(700, 700));
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            Ui.Mascot(c, new Vector2(0, 260), 420, 1);
            body = Ui.Label(c, "", 42, Color.white, Ui.C, new Vector2(0, -20), new Vector2(820, 150));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;

            // reward chips in one row (only the ones that are used are visible)
            var tray = Ui.Img(c, "Tray", Art.Hud ?? Util.Rounded(), Color.white, Ui.C, new Vector2(0, -210), new Vector2(820, 170), true);
            coinRow = Chip(tray.transform, -270, Art.Coin, out coinText, out _);
            toolRow = Chip(tray.transform, 0, Art.Star, out toolText, out toolIcon);
            boosterRow = Chip(tray.transform, 270, Art.Star, out boosterText, out boosterIcon);
            Ui.GreenBtn(c, "CLAIM", Ui.C, new Vector2(0, -450), new Vector2(600, 190), 80, Claim, true);
        }

        static GameObject Chip(Transform parent, float x, Sprite spr, out Text label, out Image icon)
        {
            var root = new GameObject("Chip", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            Ui.Place(root, Ui.C, new Vector2(x, 0), new Vector2(240, 150));
            icon = Ui.Img(root, "Icon", spr, Color.white, Ui.C, new Vector2(-50, 4), new Vector2(110, 110));
            label = Ui.Label(root, "", 56, Ui.Gold, Ui.C, new Vector2(52, 4), new Vector2(130, 80), TextAnchor.MiddleLeft);
            return root.gameObject;
        }

        /// <summary>Opens the card. tool / booster = -1 when not part of the gift.</summary>
        public void Show(string titleKey, string bodyText, int coins, int tool = -1, int toolCount = 0, int booster = -1, int boosterCount = 0, Action after = null)
        {
            this.coins = coins; this.tool = tool; this.toolCount = toolCount; this.booster = booster; this.boosterCount = boosterCount;
            this.after = after; claimed = false;
            title.text = Loc.T(titleKey);
            body.text = bodyText;
            coinRow.SetActive(coins > 0); coinText.text = "+" + coins;
            toolRow.SetActive(tool >= 0);
            if (tool >= 0) { toolIcon.sprite = Tools.Icon(tool); toolText.text = "x" + toolCount; }
            boosterRow.SetActive(booster >= 0);
            if (booster >= 0)
            {
                var bt = (BoosterType)booster;
                boosterIcon.sprite = bt == BoosterType.ExtraMoves ? (Art.Get("ic_moves") ?? Art.Star) : Art.Powers[Boosters.PowerKind(bt)];
                boosterText.text = "x" + boosterCount;
            }
            // centre the visible chips
            var rows = new[] { coinRow, toolRow, boosterRow };
            int n = 0; foreach (var r in rows) if (r.activeSelf) n++;
            int k = 0;
            foreach (var r in rows)
            {
                if (!r.activeSelf) continue;
                ((RectTransform)r.transform).anchoredPosition = new Vector2((k - (n - 1) / 2f) * 270f, 0);
                k++;
            }
            Sfx.I.Play(Sfx.I.chime, 1f, 0.9f);
            Ui.Fx.Confetti(40);
            P.Show();
        }

        void Claim()
        {
            if (claimed) return;
            claimed = true;
            if (coins > 0) Economy.AddCoins(coins, "reward_popup");
            if (tool >= 0) Tools.Add(tool, toolCount);
            if (booster >= 0) Boosters.Add((BoosterType)booster, boosterCount);
            Sfx.I.Play(Sfx.I.confirm, 1f, 0.9f);
            Haptic.Medium();
            Ui.Fx.Confetti(30);
            P.Hide();
            var cb = after; after = null;
            if (cb != null) cb();
        }
    }
}

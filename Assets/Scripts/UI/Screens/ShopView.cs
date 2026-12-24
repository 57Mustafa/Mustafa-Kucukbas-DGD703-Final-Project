using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Coin shop: boosters (single and 3-packs) and a lives refill.</summary>
    public class ShopView
    {
        readonly RectTransform content;
        readonly List<Text> ownedLabels = new List<Text>();
        readonly List<System.Func<int>> ownedGetters = new List<System.Func<int>>();

        class PriceTag { public Image face; public Text label; public int price; }
        readonly List<PriceTag> prices = new List<PriceTag>();

        public ShopView(RectTransform page)
        {
            ScrollRect sr;
            Ui.PageHeader(page, Art.Get("UI_Nav_Shop"), "SHOP");
            content = Ui.Scroll(page, "ShopScroll", new Vector2(20, 0), new Vector2(-20, -Ui.HeaderH), 2000, out sr);
            Build();
            Economy.Changed += RefreshOwned;
            Ui.Bind(RefreshOwned);
        }

        void Build()
        {
            float y = -20;
            y = Header("BOOSTERS", y);
            var items = ShopCatalog.Items();
            var singles = items.FindAll(i => i.kind == ShopItemKind.Booster);
            var packs = items.FindAll(i => i.kind == ShopItemKind.BoosterPack);
            y = Grid(singles, y);
            y = Header("IN-GAME BOOSTERS", y);
            y = Grid(items.FindAll(i => i.kind == ShopItemKind.Tool), y);
            y = Header("VALUE PACKS", y);
            y = Grid(packs, y);
            y = Header("LIVES", y);
            y = Grid(items.FindAll(i => i.kind == ShopItemKind.LivesRefill), y);
            content.sizeDelta = new Vector2(0, -y + 200);
        }

        float Header(string key, float y)
        {
            Ui.Ribbon(content, key, y - 60);
            return y - 140;
        }

        float Grid(List<ShopItem> items, float y)
        {
            const float cw = 480f, ch = 500f, gap = 20f;
            for (int i = 0; i < items.Count; i++)
            {
                int col = i % 2, row = i / 2;
                float x = (col == 0 ? -1 : 1) * (cw / 2f + gap / 2f);
                if (items.Count == 1 || (i == items.Count - 1 && items.Count % 2 == 1)) x = 0;      // a lone last card sits in the middle
                Card(items[i], x, y - ch / 2f - row * (ch + gap), cw, ch);
            }
            int rows = (items.Count + 1) / 2;
            return y - rows * (ch + gap) - 10;
        }

        void Card(ShopItem item, float x, float y, float w, float h)
        {
            var bg = Ui.Card(content, Ui.TopC, new Vector2(x, y), new Vector2(w, h), Color.white);
            // icon
            Color glowC = item.kind == ShopItemKind.Tool ? new Color(0.55f, 0.8f, 1f)
                        : item.kind == ShopItemKind.LivesRefill ? new Color(1f, 0.4f, 0.5f)
                        : item.booster == BoosterType.ExtraMoves ? new Color(0.4f, 0.75f, 1f) : Item.PowerColors[Boosters.PowerKind(item.booster)];
            Ui.IconGlow(bg.transform, new Vector2(0, 130), 300, glowC);
            if (item.kind == ShopItemKind.LivesRefill)
                Ui.Img(bg.transform, "Icon", Art.Heart, Color.white, Ui.C, new Vector2(0, 130), new Vector2(170, 170));
            else if (item.kind == ShopItemKind.Tool)
                Ui.Img(bg.transform, "Icon", Tools.Icon(item.tool), Color.white, Ui.C, new Vector2(0, 130), new Vector2(180, 180));
            else
                Ui.BoosterIcon(bg.transform, item.booster, Ui.C, new Vector2(0, 130), 170);
            if (item.kind == ShopItemKind.BoosterPack) Ui.CornerBadge(bg.transform, "-15%", Ui.Red);
            // title
            string key = item.titleKey;
            string pack = item.kind == ShopItemKind.BoosterPack ? "  x3" : "";
            var title = Ui.Label(bg.transform, "", 42, Color.white, Ui.C, new Vector2(0, 8), new Vector2(w - 40, 60));
            Ui.Bind(() => title.text = Loc.T(key) + pack);
            // what it does
            string help = item.kind == ShopItemKind.LivesRefill ? "Fills all your lives" : item.kind == ShopItemKind.Tool ? Tools.HelpKey(item.tool) : Boosters.HelpKey(item.booster);
            var desc = Ui.Label(bg.transform, help, 32, Ui.Ice, Ui.C, new Vector2(0, -62), new Vector2(w - 60, 80));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            // owned badge
            if (item.kind != ShopItemKind.LivesRefill)
            {
                // how many you already have: a count bubble on the icon's corner
                var bub = Ui.Img(bg.transform, "Owned", Util.Disc(), new Color(0.13f, 0.05f, 0.29f), Ui.C, new Vector2(78, 72), new Vector2(74, 74));
                var bin = Ui.Img(bub.transform, "In", Util.Disc(), new Color(0.35f, 0.75f, 1f), Ui.C, Vector2.zero, new Vector2(62, 62));
                var owned = Ui.Label(bin.transform, "", 38, Color.white, Ui.C, new Vector2(0, 2), new Vector2(70, 56));
                ownedLabels.Add(owned);
                var it2 = item;
                ownedGetters.Add(it2.kind == ShopItemKind.Tool ? (System.Func<int>)(() => Tools.Owned(it2.tool)) : () => Boosters.Owned(it2.booster));
            }
            // price button
            var btn = Ui.GreenBtn(bg.transform, "", Ui.C, new Vector2(0, -170), new Vector2(380, 120), 50, () => OnBuy(item, bg.rectTransform));
            Ui.Img(btn.transform, "Coin", Art.Coin, Color.white, Ui.C, new Vector2(-95, 6), new Vector2(76, 76));
            var price = Ui.Label(btn.transform, item.price.ToString(), 56, Color.white, Ui.C, new Vector2(40, 8), new Vector2(220, 90));
            prices.Add(new PriceTag { face = btn.GetComponent<Image>(), label = price, price = item.price });
            RefreshOwned();
        }

        void OnBuy(ShopItem item, RectTransform card)
        {
            if (item.kind == ShopItemKind.LivesRefill && Economy.LivesFull)
            {
                Ui.Toast(Loc.T("Lives are already full!"));
                return;
            }
            if (ShopCatalog.Buy(item))
            {
                Sfx.I.Play(Sfx.I.confirm, 1f, 0.8f);
                Haptic.Medium();
                Ui.Run(Ui.Punch(card, 0.12f));
                Ui.Fx.Burst(Ui.BoardPoint(card.position), Ui.Gold, 20, 8f, 0.3f);
                Ui.Toast(Loc.T("Purchased!"), new Color(0.5f, 1f, 0.6f));
                RefreshOwned();
            }
            else
            {
                Sfx.I.Play(Sfx.I.leak, 1.3f, 0.5f);
                Haptic.Heavy();
                Ui.Run(Ui.Shake(card));
                Ui.Toast(Loc.T("Not enough coins!"), new Color(1f, 0.5f, 0.45f));
            }
        }

        public void RefreshOwned()
        {
            for (int i = 0; i < ownedLabels.Count; i++)
                if (ownedLabels[i] != null) ownedLabels[i].text = ownedGetters[i]().ToString();
            // too expensive right now: the button goes grey and the price red
            foreach (var p in prices)
            {
                bool can = Economy.Coins >= p.price;
                p.face.color = can ? Color.white : new Color(0.62f, 0.6f, 0.72f);
                p.label.color = can ? Color.white : new Color(1f, 0.62f, 0.55f);
            }
        }
    }
}

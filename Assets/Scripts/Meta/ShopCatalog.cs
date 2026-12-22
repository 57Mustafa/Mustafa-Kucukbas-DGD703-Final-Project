using System.Collections.Generic;

namespace ScrollMatching
{
    public enum ShopItemKind { Booster, BoosterPack, LivesRefill, Tool }

    public class ShopItem
    {
        public ShopItemKind kind;
        public BoosterType booster;
        public int tool;
        public int price;
        public string titleKey;
    }

    /// <summary>Everything that can be bought with coins.</summary>
    public static class ShopCatalog
    {
        public static List<ShopItem> Items()
        {
            var list = new List<ShopItem>();
            for (int i = 0; i < Boosters.Count_; i++)
            {
                var b = (BoosterType)i;
                list.Add(new ShopItem { kind = ShopItemKind.Booster, booster = b, price = Boosters.Price(b), titleKey = Boosters.NameKey(b) });
            }
            for (int i = 0; i < Boosters.Count_; i++)
            {
                var b = (BoosterType)i;
                list.Add(new ShopItem { kind = ShopItemKind.BoosterPack, booster = b, price = Boosters.PackPrice(b), titleKey = Boosters.NameKey(b) });
            }
            for (int t = 0; t < Tools.Count; t++)
                list.Add(new ShopItem { kind = ShopItemKind.Tool, tool = t, price = Tools.Price(t), titleKey = Tools.NameKey(t) });
            list.Add(new ShopItem { kind = ShopItemKind.LivesRefill, price = Economy.LivesRefillPrice, titleKey = "Refill lives" });
            return list;
        }

        public static bool Buy(ShopItem item)
        {
            if (item.kind == ShopItemKind.LivesRefill)
            {
                if (Economy.LivesFull) return false;
                return Economy.BuyLivesRefill();
            }
            if (item.kind == ShopItemKind.Tool) return Tools.Buy(item.tool);
            if (!Economy.SpendCoins(item.price, "shop_" + item.kind)) return false;
            Boosters.Add(item.booster, item.kind == ShopItemKind.BoosterPack ? 3 : 1);
            return true;
        }
    }
}

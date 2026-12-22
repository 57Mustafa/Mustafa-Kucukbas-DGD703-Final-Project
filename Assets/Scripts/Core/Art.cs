using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Central sprite lookup (Resources/Sprites) with procedural fallbacks so a missing file never crashes a screen.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Sprite[] items, powers;

        public static Sprite Get(string name)
        {
            Sprite s;
            if (cache.TryGetValue(name, out s) && s != null) return s;
            s = Resources.Load<Sprite>("Sprites/" + Util.Pascal(name));
            cache[name] = s;
            return s;
        }

        public static Sprite Or(string name, Sprite fallback) { return Get(name) ?? fallback; }
        public static Sprite OrDisc(string name, Color c) { return Get(name) ?? Util.Disc(); }

        public static Sprite[] Items
        {
            get
            {
                if (items != null && items[0] != null) return items;
                string[] n = { "red", "blue", "green", "yellow", "purple", "orange" };
                items = new Sprite[6];
                for (int i = 0; i < 6; i++) items[i] = Get(n[i]) ?? Util.Circle(Board.TypeColors[i]);
                return items;
            }
        }

        /// <summary>Index 1..4 = rocket, bomb, propeller, light ball.</summary>
        public static Sprite[] Powers
        {
            get
            {
                if (powers != null && powers[1] != null) return powers;
                string[] n = { "", "pu_rocket", "pu_bomb", "pu_prop", "pu_light" };
                powers = new Sprite[5];
                for (int i = 1; i < 5; i++) powers[i] = Get(n[i]) ?? Util.Circle(Item.PowerColors[i]);
                return powers;
            }
        }

        public static Sprite BtnGreen { get { return Get("btn_green"); } }
        public static Sprite BtnBlue { get { return Get("btn_blue"); } }
        public static Sprite BtnRed { get { return Get("btn_red"); } }
        public static Sprite Panel { get { return Get("panel"); } }
        public static Sprite Hud { get { return Get("hud"); } }
        public static Sprite Coin { get { return Get("coin") ?? Util.Circle(new Color(1f, 0.85f, 0.2f)); } }
        public static Sprite Star { get { return Get("star") ?? Util.Circle(new Color(1f, 0.85f, 0.2f)); } }
        public static Sprite Heart { get { return Get("heart") ?? Util.Circle(new Color(1f, 0.3f, 0.4f)); } }
        public static Sprite Gear { get { return Get("gear") ?? Util.Circle(Color.white); } }
        public static Sprite ChestClosed { get { return Get("chest_closed") ?? Get("nav_event") ?? Util.Circle(new Color(1f, 0.8f, 0.2f)); } }
        public static Sprite ChestOpen { get { return Get("chest_open") ?? ChestClosed; } }
        public static Sprite Sparkle { get { return Get("sparkle") ?? Util.Circle(Color.white); } }
        static readonly string[] avatarNames = { "av_cat", "av_dog", "av_panda", "av_fox", "av_bunny", "av_bear", "av_owl", "av_frog" };
        public const int AvatarCount = 8;

        /// <summary>Player avatar (animal face); falls back to a board item if the art is missing.</summary>
        public static Sprite Avatar(int i)
        {
            i = ((i % AvatarCount) + AvatarCount) % AvatarCount;
            return Get(avatarNames[i]) ?? Items[i % 6];
        }

        /// <summary>Icon of a level goal (HUD, banner, level card, "still needed" row).</summary>
        public static Sprite Goal(GoalDef g)
        {
            switch ((GoalKind)g.kind)
            {
                case GoalKind.CollectType: return Items[g.type];
                case GoalKind.Crates: return Get("crate") ?? Star;
                case GoalKind.Ice: return Get("ice_block") ?? Star;
                case GoalKind.BigChains: return Get("ui_chain") ?? Star;
                default: return Star;
            }
        }

        public static Sprite Dot { get { return Get("dot") ?? Util.Circle(Color.white); } }
    }
}

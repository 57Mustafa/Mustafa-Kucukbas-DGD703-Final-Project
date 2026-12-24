using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Central sprite lookup (Art/UI and Art/Game, folder Resources/Sprites) with procedural fallbacks so a missing file never crashes a screen.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Sprite[] items, powers;

        public static Sprite Get(string name)
        {
            Sprite s;
            if (cache.TryGetValue(name, out s) && s != null) return s;
            s = Resources.Load<Sprite>("Sprites/" + name);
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
                string[] n = { "ItemRed", "ItemBlue", "ItemGreen", "ItemYellow", "ItemPurple", "ItemOrange" };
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
                string[] n = { "", "PowerRocket", "PowerBomb", "PowerPropeller", "PowerLightBall" };
                powers = new Sprite[5];
                for (int i = 1; i < 5; i++) powers[i] = Get(n[i]) ?? Util.Circle(Item.PowerColors[i]);
                return powers;
            }
        }

        public static Sprite BtnGreen { get { return Get("UI_Button_Green"); } }
        public static Sprite BtnBlue { get { return Get("UI_Button_Blue"); } }
        public static Sprite BtnRed { get { return Get("UI_Button_Red"); } }
        public static Sprite Panel { get { return Get("UI_Panel_Popup"); } }
        public static Sprite Hud { get { return Get("UI_Hud"); } }
        public static Sprite Coin { get { return Get("UI_Icon_Coin") ?? Util.Circle(new Color(1f, 0.85f, 0.2f)); } }
        public static Sprite Star { get { return Get("UI_Icon_Star") ?? Util.Circle(new Color(1f, 0.85f, 0.2f)); } }
        public static Sprite Heart { get { return Get("UI_Icon_Heart") ?? Util.Circle(new Color(1f, 0.3f, 0.4f)); } }
        public static Sprite Gear { get { return Get("UI_Icon_Gear") ?? Util.Circle(Color.white); } }
        public static Sprite ChestClosed { get { return Get("UI_Icon_Chest") ?? Get("UI_Nav_Events") ?? Util.Circle(new Color(1f, 0.8f, 0.2f)); } }
        public static Sprite ChestOpen { get { return Get("UI_Icon_ChestOpen") ?? ChestClosed; } }
        public static Sprite Sparkle { get { return Get("Sparkle") ?? Util.Circle(Color.white); } }
        static readonly string[] avatarNames = { "UI_Avatar_Cat", "UI_Avatar_Dog", "UI_Avatar_Panda", "UI_Avatar_Fox", "UI_Avatar_Bunny", "UI_Avatar_Bear", "UI_Avatar_Owl", "UI_Avatar_Frog" };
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
                case GoalKind.Crates: return Get("Crate") ?? Star;
                case GoalKind.Ice: return Get("IceBlock") ?? Star;
                case GoalKind.BigChains: return Get("UI_Icon_Chain") ?? Star;
                default: return Get("UI_Icon_Trophy") ?? Star;        // points; a star would look like "collect stars"
            }
        }

        public static Sprite Dot { get { return Get("UI_Shape_Dot") ?? Util.Circle(Color.white); } }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Your profile: avatar (tap to change), editable name and real lifetime stats from your own games.</summary>
    public class ProfileView
    {
        public Action AvatarChanged;

        readonly RectTransform page, card;
        readonly InputField nameField;
        readonly Text subLine;
        GameObject avatarGo;
        readonly List<Text> values = new List<Text>();
        readonly List<Func<string>> getters = new List<Func<string>>();

        public ProfileView(RectTransform page)
        {
            this.page = page;
            Ui.PageHeader(page, Art.Avatar(0), "PROFILE");

            // ---- top card: avatar, name, level ----
            card = Ui.Card(page, Ui.TopC, new Vector2(0, -Ui.HeaderH - 170), new Vector2(980, 320), Color.white).rectTransform;
            BuildAvatar();
            Ui.Label(card, "YOUR NAME", 34, new Color(1f, 0.9f, 0.55f), Ui.C, new Vector2(140, 104), new Vector2(560, 44), TextAnchor.MiddleLeft);
            nameField = NameField(card, new Vector2(140, 36), new Vector2(560, 96));
            subLine = Ui.Label(card, "", 36, Color.white, Ui.C, new Vector2(140, -52), new Vector2(560, 56), TextAnchor.MiddleLeft);
            Ui.Label(card, "Tap your picture or name to change them", 30, new Color(1f, 1f, 1f, 0.7f), Ui.C, new Vector2(140, -112), new Vector2(560, 40), TextAnchor.MiddleLeft);

            // ---- stats grid ----
            ScrollRect sr;
            var content = Ui.Scroll(page, "StatsScroll", new Vector2(20, 0), new Vector2(-20, -Ui.HeaderH - 345), 1200, out sr);
            Ui.Ribbon(content, "MY STATS", -50);
            var d = (Func<SaveData>)(() => SaveSystem.Data);
            Stat(content, 0, "Levels completed", "UI_Nav_Home", () => Achievements.LevelsCompleted.ToString());
            Stat(content, 1, "Total stars", "UI_Icon_Star", () => d().totalStars.ToString());
            Stat(content, 2, "3-star levels", "UI_Icon_ChestOpen", () => Achievements.ThreeStarLevels.ToString());
            Stat(content, 3, "Best win streak", "PowerLightBall", () => Achievements.BestStreak.ToString());
            Stat(content, 4, "Items cleared", "ItemRed", () => Short(d().statItems));
            Stat(content, 5, "Longest chain", "UI_Icon_Chain", () => d().statBestChain.ToString());
            Stat(content, 6, "Power-ups made", "PowerRocket", () => Short(d().statPowersMade));
            Stat(content, 7, "Boosters used", "UI_Booster_Hammer", () => d().statToolsUsed.ToString());
            Stat(content, 8, "Wins", "UI_Nav_Awards", () => d().totalWins.ToString());
            Stat(content, 9, "Win rate", "UI_Icon_Heart", () =>
            {
                int played = d().totalWins + d().totalFails;
                return played == 0 ? "-" : Mathf.RoundToInt(100f * d().totalWins / played) + "%";
            });
            content.sizeDelta = new Vector2(0, 140 + 5 * 175 + 60);

            Achievements.Changed += Refresh;
            Ui.Bind(Refresh);
        }

        static string Short(int v) { return v >= 10000 ? (v / 1000) + "K" : v.ToString(); }

        void Stat(RectTransform content, int i, string key, string icon, Func<string> get)
        {
            int col = i % 2, row = i / 2;
            float x = col == 0 ? -245f : 245f, y = -140f - row * 175f;
            var c = Ui.Card(content, Ui.TopC, new Vector2(x, y - 80f), new Vector2(470, 160), Color.white);
            Ui.IconDisc(c.transform, Art.Get(icon) ?? Art.Star, new Vector2(0f, 0.5f), new Vector2(20, 0), 116, new Color(1f, 0.8f, 0.3f), new Color(0.62f, 0.5f, 1f));
            var v = Ui.Label(c.transform, "", 58, Ui.Gold, Ui.C, new Vector2(70, 22), new Vector2(300, 70), TextAnchor.MiddleLeft);
            Ui.Label(c.transform, key, 32, Color.white, Ui.C, new Vector2(70, -36), new Vector2(300, 44), TextAnchor.MiddleLeft);
            values.Add(v); getters.Add(get);
        }

        void BuildAvatar()
        {
            if (avatarGo != null) UnityEngine.Object.Destroy(avatarGo);
            var av = Ui.Avatar(card, SaveSystem.Data.avatar, Ui.C, new Vector2(-330, 0), 230, new Color(0.55f, 1f, 0.6f));
            avatarGo = av.gameObject;
            av.raycastTarget = true;
            var b = av.gameObject.AddComponent<Button>();
            b.targetGraphic = av; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                SaveSystem.Data.avatar = (SaveSystem.Data.avatar + 1) % Art.AvatarCount;
                SaveSystem.MarkDirty();
                Sfx.I.Play(Sfx.I.toggle);
                Haptic.Light();
                BuildAvatar();
                AvatarChanged?.Invoke();
            });
            av.gameObject.AddComponent<ButtonPunch>();
        }

        /// <summary>A text field in the game's style; the name is saved when editing ends (2-14 characters).</summary>
        InputField NameField(RectTransform parent, Vector2 pos, Vector2 size)
        {
            var bg = Ui.Img(parent, "NameField", Art.Hud ?? Util.Rounded(), new Color(0.75f, 0.7f, 1f), Ui.C, pos, size, true);
            bg.raycastTarget = true;
            var txt = Ui.Label(bg.transform, "", 50, Color.white, Ui.C, new Vector2(0, 2), new Vector2(size.x - 60, size.y - 16), TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            var field = bg.gameObject.AddComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = Ui.Label(bg.transform, "Type your name", 44, new Color(1f, 1f, 1f, 0.55f), Ui.C, new Vector2(0, 2), new Vector2(size.x - 60, size.y - 16), TextAnchor.MiddleLeft);
            field.targetGraphic = bg;
            field.characterLimit = 14;
            field.lineType = InputField.LineType.SingleLine;
            field.transition = Selectable.Transition.None;
            field.onEndEdit.AddListener(v =>
            {
                v = (v ?? "").Trim();
                if (v.Length >= 2) { SaveSystem.Data.playerName = v; SaveSystem.MarkDirty(); Sfx.I.Play(Sfx.I.confirm, 1f, 0.6f); }
                field.text = SaveSystem.Data.playerName;
            });
            return field;
        }

        public void Refresh()
        {
            var d = SaveSystem.Data;
            if (!nameField.isFocused) nameField.text = d.playerName;
            subLine.text = Loc.F("Level {0}", d.level) + "   -   " + Loc.F("{0} stars", d.totalStars);
            for (int i = 0; i < values.Count; i++) values[i].text = getters[i]();
        }
    }
}

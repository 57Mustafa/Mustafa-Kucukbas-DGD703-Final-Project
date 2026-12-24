using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Two sub-pages: daily quests and the 14-day season reward track.</summary>
    public class EventsView
    {
        public Action<Vector3, int> OnCoinsGranted;      // screen position, amount (for the fly-coins effect)

        readonly RectTransform page;
        RectTransform questsRoot, seasonRoot;
        RectTransform questsContent, seasonContent;
        Text questTimer, seasonTitle, seasonTimer, seasonStars;
        Image seasonFill;
        RectTransform seasonBar;
        readonly List<GameObject> questRows = new List<GameObject>();
        readonly List<GameObject> seasonRows = new List<GameObject>();
        Image tabQuestImg, tabSeasonImg;
        int sub;

        public EventsView(RectTransform page)
        {
            this.page = page;
            Ui.PageHeader(page, Art.Get("UI_Nav_Events"), "EVENTS");
            BuildTabs();
            questsRoot = Ui.Stretch("Quests", page); questsRoot.offsetMax = new Vector2(0, -130 - Ui.HeaderH);
            seasonRoot = Ui.Stretch("Season", page); seasonRoot.offsetMax = new Vector2(0, -130 - Ui.HeaderH);
            BuildQuests();
            BuildSeason();
            Select(0);
            Ui.Relocalized += OnLanguage;
            Quests.Changed += RefreshQuests;
            Season.Changed += RefreshSeason;
        }

        void BuildTabs()
        {
            var q = Ui.Btn(page, "QUESTS", Art.BtnBlue, Ui.Blue, Ui.TopC, new Vector2(-250, -10 - Ui.HeaderH), new Vector2(460, 110), 52, () => Select(0));
            var s = Ui.Btn(page, "SEASON", Art.BtnBlue, Ui.Blue, Ui.TopC, new Vector2(250, -10 - Ui.HeaderH), new Vector2(460, 110), 52, () => Select(1));
            tabQuestImg = q.GetComponent<Image>(); tabSeasonImg = s.GetComponent<Image>();
            TabIcon(q, "UI_Icon_Quest"); TabIcon(s, "UI_Icon_Season");
        }

        /// <summary>Big icon popping out of the left end of a tab button; the label moves right to make room.</summary>
        static void TabIcon(Button b, string sprite)
        {
            var spr = Art.Get(sprite);
            if (spr == null) return;
            var ic = Ui.Img(b.transform, "TabIcon", spr, Color.white, new Vector2(0f, 0.5f), new Vector2(60, 8), new Vector2(130, 130));
            ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.rectTransform.offsetMin = new Vector2(110, t.rectTransform.offsetMin.y);
        }

        public void Select(int i)
        {
            sub = i;
            questsRoot.gameObject.SetActive(i == 0);
            seasonRoot.gameObject.SetActive(i == 1);
            // the chosen tab is a bright green button, the other one a dimmed blue
            tabQuestImg.sprite = i == 0 ? (Art.BtnGreen ?? tabQuestImg.sprite) : (Art.BtnBlue ?? tabQuestImg.sprite);
            tabSeasonImg.sprite = i == 1 ? (Art.BtnGreen ?? tabSeasonImg.sprite) : (Art.BtnBlue ?? tabSeasonImg.sprite);
            tabQuestImg.color = i == 0 ? Color.white : new Color(0.75f, 0.75f, 0.85f);
            tabSeasonImg.color = i == 1 ? Color.white : new Color(0.75f, 0.75f, 0.85f);
            if (i == 0) RefreshQuests(); else RefreshSeason();
        }

        public void Tick() { UpdateTexts(); }

        void UpdateTexts()
        {
            if (questTimer == null || seasonTitle == null) return;
            var q = Quests.TimeToReset;
            questTimer.text = Loc.F("New quests in {0}h {1}m", (int)q.TotalHours, q.Minutes);
            seasonTitle.text = Loc.F("SEASON {0}", Season.CurrentId + 1);
            var left = Season.TimeLeft;
            seasonTimer.text = Loc.F("Ends in {0}d {1}h", left.Days, left.Hours);
            seasonStars.text = Loc.F("{0} stars", Season.Stars);
        }

        void OnLanguage() { RefreshQuests(); RefreshSeason(); }

        // ====================== quests ======================
        void BuildQuests()
        {
            questTimer = Ui.Label(questsRoot, "", 38, new Color(1f, 1f, 1f, 0.8f), Ui.TopC, new Vector2(0, -10), new Vector2(980, 60));
            ScrollRect sr;
            questsContent = Ui.Scroll(questsRoot, "QuestScroll", new Vector2(20, 0), new Vector2(-20, -80), 1200, out sr);
        }

        void RefreshQuests()
        {
            if (questsContent == null) return;
            Ui.Prune();
            foreach (var g in questRows) UnityEngine.Object.Destroy(g);
            questRows.Clear();
            var list = Quests.Current;
            float y = -10, rowH = 230;
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                var row = Ui.Card(questsContent, Ui.TopC, new Vector2(0, y - rowH / 2f), new Vector2(980, rowH - 16), Color.white);
                questRows.Add(row.gameObject);
                // quest icon on a coloured disc
                bool qdone = Quests.IsComplete(q);
                Ui.IconDisc(row.transform, QuestIcon(q.id), new Vector2(0f, 0.5f), new Vector2(30, 0), 150,
                    qdone ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.8f, 0.3f), qdone ? new Color(0.75f, 1f, 0.75f) : new Color(0.62f, 0.5f, 1f));
                var title = Ui.Label(row.transform, Quests.TextFor(q), 42, Color.white, Ui.TopL, new Vector2(200, -24), new Vector2(480, 64), TextAnchor.MiddleLeft);
                RectTransform frame;
                var fill = Ui.Bar(row.transform, Ui.TopL, new Vector2(200, -100), new Vector2(420, 74), new Color(0.4f, 0.85f, 1f), out frame);
                Ui.SetFill(fill, (float)q.progress / q.target);
                Ui.Label(frame, q.progress + " / " + q.target, 36, Color.white, Ui.C, Vector2.zero, new Vector2(400, 50));
                // reward
                Ui.Img(row.transform, "Coin", Art.Coin, Color.white, new Vector2(1f, 1f), new Vector2(-250, -30), new Vector2(64, 64));
                Ui.Label(row.transform, "+" + q.reward, 46, Ui.Gold, new Vector2(1f, 1f), new Vector2(-70, -26), new Vector2(150, 64), TextAnchor.MiddleLeft);
                var qq = q;
                if (q.claimed)
                    Ui.DoneStamp(row.transform, new Vector2(1f, 0f), new Vector2(-34, 30));
                else if (Quests.IsComplete(q))
                    Ui.GreenBtn(row.transform, "CLAIM", new Vector2(1f, 0f), new Vector2(-30, 24), new Vector2(260, 100), 50, () => ClaimQuest(qq, row.rectTransform), true);
                else
                    Ui.Label(row.transform, "IN PROGRESS", 34, new Color(1f, 1f, 1f, 0.6f), new Vector2(1f, 0f), new Vector2(-58, 40), new Vector2(300, 60), TextAnchor.MiddleRight);
                y -= rowH;
            }
            // bonus row
            var bonus = Ui.Card(questsContent, Ui.TopC, new Vector2(0, y - 120), new Vector2(980, 200), Quests.CanClaimBonus ? new Color(1f, 0.9f, 0.5f) : Color.white);
            questRows.Add(bonus.gameObject);
            Ui.BoosterIcon(bonus.transform, BoosterType.Rocket, Ui.C, new Vector2(-380, 0), 130);
            Ui.Label(bonus.transform, "Finish all 3 quests for a free Rocket!", 40, Color.white, Ui.C, new Vector2(60, Quests.BonusClaimed || Quests.CanClaimBonus ? 40 : 0), new Vector2(660, 60), TextAnchor.MiddleLeft);
            if (Quests.BonusClaimed) Ui.DoneStamp(bonus.transform, new Vector2(1f, 0.5f), new Vector2(-34, -50));
            else if (Quests.CanClaimBonus) Ui.GreenBtn(bonus.transform, "CLAIM", new Vector2(1f, 0.5f), new Vector2(-30, -10), new Vector2(260, 100), 50, ClaimBonus, true);
            questsContent.sizeDelta = new Vector2(0, -y + 320);
            UpdateTexts();
        }

        static Sprite QuestIcon(string id)
        {
            switch (id)
            {
                case "win": return Art.Get("UI_Nav_Awards") ?? Art.Star;
                case "clear": return Art.Items[0];
                case "big": return Art.Get("UI_Icon_Chain") ?? Art.Star;
                case "use": return Art.Powers[1];
                case "make": return Art.Powers[3];
                default: return Art.Star;
            }
        }

        void ClaimQuest(QuestState q, RectTransform row)
        {
            if (!Quests.Claim(q)) return;
            Sfx.I.Play(Sfx.I.confirm, 1f, 0.8f);
            Haptic.Medium();
            Ui.Fx.Burst(Ui.BoardPoint(row.position), Ui.Gold, 24, 8f, 0.3f);
            OnCoinsGranted?.Invoke(row.position, q.reward);
            RefreshQuests();
        }

        void ClaimBonus()
        {
            if (!Quests.ClaimBonus()) return;
            Sfx.I.Play(Sfx.I.win, 1.5f, 0.7f);
            Ui.Toast(Loc.T("Rocket added to your boosters!"), new Color(0.5f, 1f, 0.6f));
            RefreshQuests();
        }

        // ====================== season ======================
        void BuildSeason()
        {
            seasonTitle = Ui.Label(seasonRoot, "", 64, Ui.Gold, Ui.TopC, new Vector2(0, -5), new Vector2(980, 90));
            seasonTimer = Ui.Label(seasonRoot, "", 38, new Color(1f, 1f, 1f, 0.8f), Ui.TopC, new Vector2(0, -90), new Vector2(980, 56));
            seasonFill = Ui.Bar(seasonRoot, Ui.TopC, new Vector2(0, -160), new Vector2(900, 100), new Color(1f, 0.82f, 0.2f), out seasonBar);
            seasonStars = Ui.Label(seasonBar, "", 40, Color.white, Ui.C, Vector2.zero, new Vector2(700, 60));
            ScrollRect sr;
            seasonContent = Ui.Scroll(seasonRoot, "SeasonScroll", new Vector2(20, 0), new Vector2(-20, -290), Season.Tiers * 170 + 40, out sr);
        }

        void RefreshSeason()
        {
            if (seasonContent == null) return;
            Ui.Prune();
            Season.RollIfNewSeason();
            foreach (var g in seasonRows) UnityEngine.Object.Destroy(g);
            seasonRows.Clear();
            int stars = Season.Stars;
            int next = 1;
            for (int t = 1; t <= Season.Tiers; t++) if (Season.Reached(t)) next = Mathf.Min(Season.Tiers, t + 1);
            int prev = next > 1 ? Season.Threshold(next - 1) : 0;
            float frac = next > Season.Tiers || Season.Threshold(next) == prev ? 1f : (float)(stars - prev) / (Season.Threshold(next) - prev);
            Ui.SetFill(seasonFill, Mathf.Clamp01(frac));
            UpdateTexts();

            float rowH = 170;
            for (int t = 1; t <= Season.Tiers; t++)
            {
                int tier = t;
                var reached = Season.Reached(t); var claimed = Season.Claimed(t);
                var row = Ui.Card(seasonContent, Ui.TopC, new Vector2(0, -(t - 1) * rowH - rowH / 2f), new Vector2(980, rowH - 14),
                    claimed ? new Color(0.6f, 0.9f, 0.7f) : reached ? new Color(1f, 0.92f, 0.6f) : Color.white);
                seasonRows.Add(row.gameObject);
                var badge = Ui.Img(row.transform, "Badge", Art.Get(reached ? "UI_Node_Done" : "UI_Node_Locked") ?? Util.Disc(), Color.white, Ui.C, new Vector2(-400, 0), new Vector2(110, 110));
                Ui.Label(badge.transform, t.ToString(), 50, Color.white, Ui.C, new Vector2(0, 4), new Vector2(96, 70));
                var r = Season.RewardFor(t);
                Sprite icon = r.kind == SeasonRewardKind.Coins ? Art.Coin : r.kind == SeasonRewardKind.Life ? Art.Heart : null;
                if (icon != null) Ui.Img(row.transform, "Icon", icon, Color.white, Ui.C, new Vector2(-250, 0), new Vector2(100, 100));
                else Ui.BoosterIcon(row.transform, r.booster, Ui.C, new Vector2(-250, 0), 100);
                string txt = r.kind == SeasonRewardKind.Coins ? "+" + r.amount : r.kind == SeasonRewardKind.Life ? "+" + r.amount : "x" + r.amount;
                Ui.Label(row.transform, txt, 54, Color.white, Ui.C, new Vector2(-80, 0), new Vector2(240, 80), TextAnchor.MiddleLeft);
                if (claimed) Ui.DoneStamp(row.transform, new Vector2(1f, 0.5f), new Vector2(-34, 0));
                else if (reached) Ui.GreenBtn(row.transform, "CLAIM", new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(260, 100), 50, () => ClaimTier(tier, row.rectTransform), true);
                else Ui.Label(row.transform, Loc.F("{0} stars", Season.Threshold(t)), 38, new Color(1f, 1f, 1f, 0.6f), new Vector2(1f, 0.5f), new Vector2(-62, 0), new Vector2(300, 60), TextAnchor.MiddleRight);
            }
            seasonContent.sizeDelta = new Vector2(0, Season.Tiers * rowH + 40);
        }

        void ClaimTier(int tier, RectTransform row)
        {
            var r = Season.RewardFor(tier);
            if (!Season.Claim(tier)) return;
            Sfx.I.Play(Sfx.I.confirm, 1f, 0.8f);
            Haptic.Medium();
            Ui.Fx.Burst(Ui.BoardPoint(row.position), Ui.Gold, 24, 8f, 0.3f);
            if (r.kind == SeasonRewardKind.Coins) OnCoinsGranted?.Invoke(row.position, r.amount);
            RefreshSeason();
        }

        public int Badge { get { return Quests.ClaimableCount + Season.ClaimableCount; } }
    }
}

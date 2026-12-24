using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// Runs the home screen. The frame (top bar, PLAY, bottom menu, settings panel) is made in the scene;
    /// the five pages are filled here with the views of my game: shop, events, level map, profile and awards.
    /// It also owns the cards of the menu (level start, daily gift, lucky slot, no lives, rewards)
    /// and shows what happened after a level (the pin walks to the next level, milestone gift, next card).
    /// </summary>
    public class MenuHub : MonoBehaviour
    {
        const int ShopTab = 0, EventsTab = 1, HomeTab = 2, ProfileTab = 3, AwardsTab = 4;

        [Header("Scene")]
        [SerializeField] Camera cam;
        [SerializeField] Canvas canvas;
        [SerializeField] Font font;
        [SerializeField] string gameScene = "Game";

        [Header("Frame")]
        [SerializeField] TopBar topBar;
        [SerializeField] BottomNav nav;
        [SerializeField] RectTransform[] pages;
        [SerializeField] Image background;
        [SerializeField] PanelPop settingsPanel;

        [Header("Home page")]
        [SerializeField] GameObject playButton;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] RectTransform dailyButton;
        [SerializeField] GameObject dailyDot;
        [SerializeField] RectTransform luckyButton;
        [SerializeField] GameObject luckyDot;

        [Header("Badges on the bottom menu")]
        [SerializeField] GameObject eventsBadge;
        [SerializeField] TMP_Text eventsBadgeText;
        [SerializeField] GameObject awardsBadge;
        [SerializeField] TMP_Text awardsBadgeText;
        [SerializeField] Image profileIcon;

        MapView map;
        ShopView shop;
        EventsView events;
        ProfileView profile;
        AchievementsView awards;

        LevelStartPopup levelStart;
        OutOfLivesPopup outOfLives;
        DailyPopup daily;
        LuckySlotPopup lucky;
        RewardPopup reward;
        OptionsPopup options;
        ConfirmPopup confirm;

        Sprite homeBackground;
        float nextSlowTick;
        bool ready;

        void Start()
        {
            Time.timeScale = 1f;
            MetaSystems.Boot();
            var fx = Fx.Create(transform, cam, canvas, Art.Sparkle, Art.Dot, font);
            Ui.Init(canvas, fx, gameObject.AddComponent<CoroutineRunner>());
            fx.Flash(new Color(0.14f, 0.06f, 0.32f, 1f), 0.35f);     // soft fade between scenes
            BigText.AddTo(canvas.transform);
            homeBackground = background.sprite;

            BuildPages();
            BuildCards();

            topBar.Init(() => nav.Select(ShopTab, true), () => outOfLives.Show());
            Ui.Bind(() => playLabel.text = Loc.F("PLAY  {0}", SaveSystem.Data.level));
            Ui.Relocalized += topBar.Refresh;
            Quests.Changed += RefreshBadges;
            Season.Changed += RefreshBadges;
            Achievements.Changed += RefreshBadges;
            nav.Changed += OnTab;
            nav.Reselected += OnTabAgain;
            SettingsController.MoreRequested += options.P.Show;

            settingsPanel.gameObject.SetActive(false);
            RefreshProfileIcon();
            OnTab(nav.Current);
            ready = true;
            StartCoroutine(OpeningCo());
        }

        void OnDestroy()
        {
            nav.Changed -= OnTab;
            nav.Reselected -= OnTabAgain;
            if (options != null) SettingsController.MoreRequested -= options.P.Show;
            MetaSystems.ClearViewListeners();
            if (SaveSystem.Data != null) SaveSystem.Flush(true);
        }

        void BuildPages()
        {
            map = new MapView(pages[HomeTab]);
            map.OnLevelTap = OpenLevel;
            shop = new ShopView(pages[ShopTab]);
            events = new EventsView(pages[EventsTab]);
            events.OnCoinsGranted = FlyCoins;
            profile = new ProfileView(pages[ProfileTab]);
            profile.AvatarChanged = () => { RefreshProfileIcon(); map.Refresh(); };
            awards = new AchievementsView(pages[AwardsTab]);
            awards.OnCoinsGranted = FlyCoins;
            Ui.RedBtn(pages[HomeTab], "QUIT", Ui.TopR, new Vector2(-18, -18), new Vector2(190, 96), 42, QuitGame).name = "QuitButton";
        }

        void BuildCards()
        {
            options = new OptionsPopup();
            confirm = new ConfirmPopup();
            outOfLives = new OutOfLivesPopup(topBar.Refresh);
            daily = new DailyPopup(topBar);
            lucky = new LuckySlotPopup();
            reward = new RewardPopup();
            levelStart = new LevelStartPopup(PlayLevel, () => outOfLives.Show(), confirm);
        }

        // ---------- what the menu shows first ----------
        IEnumerator OpeningCo()
        {
            int from = LevelRequest.AdvanceFrom, milestone = LevelRequest.Milestone;
            bool openNext = LevelRequest.OpenNext, noLives = LevelRequest.OutOfLives;
            LevelRequest.AdvanceFrom = 0; LevelRequest.Milestone = 0;
            LevelRequest.OpenNext = false; LevelRequest.OutOfLives = false;
            int level = SaveSystem.Data.level;

            if (from > 0) yield return Ui.Run(map.AnimateAdvance(from, level));
            else map.CenterOn(level);

            if (milestone > 0)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                ShowMilestone(milestone);
                while (reward.P.IsOpen) yield return null;
            }
            else CheckWelcomeBack();

            if (levelStart.P.IsOpen) yield break;             // the player was faster and already opened a level
            if (openNext) { if (LevelRequest.CanPlay(level)) levelStart.Show(level); else outOfLives.Show(); }
            else if (noLives) outOfLives.Show();
        }

        void ShowMilestone(int level)
        {
            int coins = 100 + level * 4;
            int tool = (level / 25) % Tools.Count;
            reward.Show(Loc.F("LEVEL {0} DONE!", level), Loc.F("Amazing! You reached level {0}. Here is a gift from Sevo!", level + 1), coins, tool, 1);
            Ui.Fx.Confetti(80);
        }

        /// <summary>Players who were away for 3 or more days get a gift when they come back.</summary>
        void CheckWelcomeBack()
        {
            var d = SaveSystem.Data;
            string today = DateTime.Now.ToString("yyyyMMdd");
            DateTime last;
            if (d.lastPlayDay != today && DateTime.TryParseExact(d.lastPlayDay, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out last))
            {
                int days = (int)(DateTime.Now.Date - last.Date).TotalDays;
                if (days >= 3)
                    reward.Show("WELCOME BACK!", Loc.F("We missed you! You were away for {0} days.", days), 100 + 30 * Mathf.Min(days, 7), -1, 0, (int)BoosterType.Rocket, 1);
            }
            d.lastPlayDay = today;
            SaveSystem.MarkDirty();
        }

        // ---------- buttons (OnClick in the scene) ----------
        public void PlayNext() { if (ready) OpenLevel(SaveSystem.Data.level); }
        public void OpenDaily() { if (ready) daily.Show(); }
        public void OpenLucky() { if (ready) lucky.Show(); }
        public void OpenSettings() { settingsPanel.gameObject.SetActive(true); settingsPanel.transform.SetAsLastSibling(); }

        /// <summary>QUIT on the home page and in its settings panel (and back on the home page): asks first.</summary>
        public void QuitGame()
        {
            if (ready) confirm.Show("QUIT GAME?", Loc.T("Your progress is saved."), "STAY", null, "QUIT", CloseGame);
        }

        static void CloseGame()
        {
            SaveSystem.Flush(true);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OpenLevel(int level)
        {
            if (level <= SaveSystem.Data.level) levelStart.Show(level);
        }

        void PlayLevel(int level, List<BoosterType> boosters)
        {
            LevelRequest.Play(level, boosters);
            SceneFader.Go(gameScene);
        }

        // ---------- pages ----------
        void OnTab(int tab)
        {
            bool home = tab == HomeTab;
            playButton.SetActive(home);
            dailyButton.gameObject.SetActive(home);
            luckyButton.gameObject.SetActive(home);
            // the map paints its own world; the other pages sit on a calmer backdrop
            background.sprite = home ? homeBackground : (Art.Get("UI_Background_Page") ?? homeBackground);
            if (home) map.Refresh();
            else if (tab == EventsTab) events.Select(0);
            else if (tab == ProfileTab) profile.Refresh();
            else if (tab == AwardsTab) awards.Refresh();
            RefreshBadges();
        }

        /// <summary>HOME tapped while it is open: the map scrolls back to the current level.</summary>
        void OnTabAgain(int tab) { if (tab == HomeTab) map.CenterOn(SaveSystem.Data.level); }

        void RefreshBadges()
        {
            int e = events.Badge, a = Achievements.ClaimableCount;
            eventsBadge.SetActive(e > 0);
            eventsBadgeText.text = e.ToString();
            awardsBadge.SetActive(a > 0);
            awardsBadgeText.text = a.ToString();
        }

        void RefreshProfileIcon() { profileIcon.sprite = Art.Avatar(SaveSystem.Data.avatar); }

        void FlyCoins(Vector3 from, int amount)
        {
            Ui.Run(Ui.FlyCoins(from, topBar.CoinsRect, Mathf.Clamp(amount / 6, 5, 12), amount, null));
        }

        // ---------- per frame ----------
        void Update()
        {
            if (!ready) return;
            Ui.Tick();
            SaveSystem.Tick();
            map.Tick();
            daily.Tick();
            options.Tick();
            if (outOfLives.P.IsOpen) outOfLives.Tick();

            Wiggle(dailyButton, dailyDot, DailyGift.Available, 7f, 0f);
            Wiggle(luckyButton, luckyDot, LuckySlot.Available, 6f, 1f);
            if (Time.unscaledTime > nextSlowTick)
            {
                nextSlowTick = Time.unscaledTime + 1f;
                events.Tick();
            }

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) OnBack();
        }

        /// <summary>The chest and the slot machine rock from side to side while their free gift is waiting.</summary>
        static void Wiggle(RectTransform button, GameObject dot, bool available, float speed, float phase)
        {
            if (dot.activeSelf != available) dot.SetActive(available);
            button.localRotation = available ? Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * speed + phase) * 7f) : Quaternion.identity;
        }

        void OnBack()
        {
            if (confirm.P.IsOpen) { confirm.P.Hide(); return; }
            if (options.P.IsOpen) { options.Back(); return; }
            foreach (var p in new[] { reward.P, daily.P, lucky.P, outOfLives.P, levelStart.P })
                if (p.IsOpen) { if (p != reward.P) p.Hide(); return; }     // a gift has to be claimed
            if (settingsPanel.gameObject.activeSelf) settingsPanel.Close();
            else if (nav.Current != HomeTab) nav.Select(HomeTab, true);
            else QuitGame();
        }

        void OnApplicationPause(bool paused) { if (paused && SaveSystem.Data != null) SaveSystem.Flush(true); }
        void OnApplicationQuit() { if (SaveSystem.Data != null) SaveSystem.Flush(true); }
    }
}

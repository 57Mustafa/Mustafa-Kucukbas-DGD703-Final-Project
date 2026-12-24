using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Shown when a map node is tapped: goals, best stars and the pre-level booster picker.</summary>
    public class LevelStartPopup
    {
        public readonly Popup P;
        readonly Text title, tag, goal, moves, warning, lives;
        readonly Image[] stars = new Image[3];
        readonly Image[] cardBg = new Image[Boosters.Count_];
        readonly Text[] cardInfo = new Text[Boosters.Count_];
        readonly GameObject[] cardCoin = new GameObject[Boosters.Count_];
        readonly ConfirmPopup confirm;
        readonly bool[] selected = new bool[Boosters.Count_];
        readonly Action<int, List<BoosterType>> onPlay;
        readonly Action onNoLives;
        int level;
        RectTransform goalRow;

        public LevelStartPopup(Action<int, List<BoosterType>> onPlay, Action onNoLives, ConfirmPopup confirm)
        {
            this.onPlay = onPlay; this.onNoLives = onNoLives; this.confirm = confirm;
            P = new Popup("LevelStart", new Vector2(980, 1500)) { TapOutsideCloses = true };
            var c = P.Card;
            tag = Ui.Label(c, "", 42, new Color(1f, 0.5f, 0.4f), Ui.C, new Vector2(0, 690), new Vector2(880, 60));
            title = Ui.Label(c, "", 100, Ui.Gold, Ui.C, new Vector2(0, 600), new Vector2(880, 140));
            for (int i = 0; i < 3; i++)
                stars[i] = Ui.Img(c, "Star" + i, Art.Star, Color.white, Ui.C, new Vector2((i - 1) * 150f, 440 + (i == 1 ? 18 : 0)), new Vector2(130, 130));
            goal = Ui.Label(c, "", 46, Ui.Gold, Ui.C, new Vector2(0, 290), new Vector2(880, 130));
            goal.gameObject.SetActive(false);               // goals are shown as icons now (easier to understand)
            var tray = Ui.Img(c, "GoalTray", Art.Hud ?? Util.Rounded(), Art.Hud != null ? Color.white : Ui.Purple, Ui.C, new Vector2(0, 290), new Vector2(760, 170), true);
            goalRow = tray.rectTransform;
            moves = Ui.Label(c, "", 40, new Color(0.8f, 0.9f, 1f), Ui.C, new Vector2(0, 176), new Vector2(880, 50));
            warning = Ui.Label(c, "", 38, new Color(1f, 0.8f, 0.55f), Ui.C, new Vector2(0, 128), new Vector2(880, 48));
            Ui.Label(c, "BOOSTERS", 44, Color.white, Ui.C, new Vector2(0, 52), new Vector2(880, 56));
            for (int i = 0; i < Boosters.Count_; i++) BuildCard(c, i, new Vector2(-342f + i * 228f, -135));
            Ui.Primary(c, "PLAY", new Vector2(0, -422), Play);
            lives = Ui.Label(c, "", 36, new Color(1f, 0.8f, 0.7f), Ui.C, new Vector2(0, -582), new Vector2(880, 100));
            Ui.Btn(c, "X", Art.BtnRed, Ui.Red, Ui.TopR, new Vector2(-40, -60), new Vector2(110, 100), 56, P.Hide);
            Ui.Bind(() => { if (P.IsOpen) Fill(); });
        }

        void BuildCard(Transform parent, int i, Vector2 pos)
        {
            var type = (BoosterType)i;
            var bg = Ui.Card(parent, Ui.C, pos, new Vector2(212, 300), Color.white);
            cardBg[i] = bg;
            bg.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Toggle(i));
            bg.gameObject.AddComponent<ButtonPunch>();
            Ui.BoosterIcon(bg.transform, type, Ui.C, new Vector2(0, 40), 120);
            Ui.Label(bg.transform, Boosters.NameKey(type), 32, Color.white, Ui.C, new Vector2(0, -50), new Vector2(200, 40));
            cardCoin[i] = Ui.Img(bg.transform, "Coin", Art.Coin, Color.white, Ui.C, new Vector2(-48, -98), new Vector2(50, 50)).gameObject;
            cardInfo[i] = Ui.Label(bg.transform, "", 38, Ui.Gold, Ui.C, new Vector2(0, -100), new Vector2(200, 50));
        }

        void Toggle(int i)
        {
            var t = (BoosterType)i;
            if (!selected[i])
            {
                if (Boosters.Owned(t) <= 0)
                {
                    // none left: coins are only spent after a yes
                    if (Economy.Coins < Boosters.Price(t)) NoCoins();
                    else confirm.Show("BUY BOOSTER?", Loc.F("{0} for {1} coins", Loc.T(Boosters.NameKey(t)), Boosters.Price(t)) + "\n" + Loc.T(Boosters.HelpKey(t)), "BUY", () => BuyAndSelect(i), "CANCEL", null);
                    return;
                }
                selected[i] = true;
                Sfx.I.Play(Sfx.I.pickUp, 1.3f);
            }
            else { selected[i] = false; Sfx.I.Play(Sfx.I.click, 0.8f); }
            Haptic.Light();
            RefreshCards();
        }

        void BuyAndSelect(int i)
        {
            var t = (BoosterType)i;
            if (!Economy.SpendCoins(Boosters.Price(t), "booster_prelevel")) { NoCoins(); return; }
            Boosters.Add(t, 1);
            selected[i] = true;
            Sfx.I.Play(Sfx.I.coin, 1f, 0.8f);
            Haptic.Light();
            RefreshCards();
        }

        static void NoCoins()
        {
            Sfx.I.Play(Sfx.I.leak, 1.3f, 0.5f);
            Ui.Toast(Loc.T("Not enough coins!"), new Color(1f, 0.5f, 0.45f));
        }

        void RefreshCards()
        {
            for (int i = 0; i < Boosters.Count_; i++)
            {
                var t = (BoosterType)i;
                int owned = Boosters.Owned(t);
                cardBg[i].color = selected[i] ? new Color(0.6f, 1f, 0.7f) : Color.white;
                cardInfo[i].text = selected[i] ? Loc.T("READY") : owned > 0 ? "x" + owned : Boosters.Price(t).ToString();
                bool price = !selected[i] && owned <= 0;
                cardCoin[i].SetActive(price);
                cardInfo[i].color = price && Economy.Coins < Boosters.Price(t) ? new Color(1f, 0.62f, 0.55f) : Ui.Gold;
                cardInfo[i].rectTransform.anchoredPosition = new Vector2(price ? 24 : 0, -100);
            }
        }

        void Fill()
        {
            var def = LevelDatabase.Get(level);
            title.text = Loc.F("LEVEL {0}", level);
            tag.text = def.IsBoss ? Loc.T("BOSS LEVEL") : def.IsBonus ? Loc.T("BONUS LEVEL") : def.IsTimed ? Loc.T("RACE THE CLOCK") : "";
            goal.text = def.Describe();
            for (int i = goalRow.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(goalRow.GetChild(i).gameObject);
            int gn = def.goals.Count;
            for (int i = 0; i < gn; i++)
            {
                var g = def.goals[i];
                float x = (i - (gn - 1) / 2f) * 260f;
                Sprite icon = Art.Goal(g);
                Ui.Img(goalRow, "Icon", icon, Color.white, Ui.C, new Vector2(x - 50, 0), new Vector2(120, 120));
                Ui.Label(goalRow, (g.kind == (int)GoalKind.Score ? "" : "x") + g.count, 56, Color.white, Ui.C, new Vector2(x + 95, 0), new Vector2(160, 80), TextAnchor.MiddleLeft);
            }
            moves.text = def.IsTimed ? Loc.F("{0} sec", def.timeLimit) : Loc.F("{0} moves", def.moves);
            int bestScore = SaveSystem.Data.BestFor(level);
            if (bestScore > 0) moves.text += "   " + Loc.F("Best: {0}", bestScore);
            var dangers = new List<string>();
            if (def.iceChance > 0f) dangers.Add(Loc.T("ice"));
            if (def.crateChance > 0f) dangers.Add(Loc.T("crates"));
            if (def.inkChance > 0f) dangers.Add(Loc.T("ink"));
            warning.text = dangers.Count > 0 ? Loc.F("Watch out: {0}", string.Join(", ", dangers)) : "";
            int st = SaveSystem.Data.StarsFor(level);
            for (int i = 0; i < 3; i++) stars[i].color = i < st ? Color.white : new Color(0.25f, 0.2f, 0.35f, 0.8f);
            lives.text = level <= EconomyConfig.FreeLevels ? Loc.T("Early levels are free: no life is lost!") : Loc.F("Lives: {0}/{1}  -  failing costs 1 life", Economy.Lives, Economy.MaxLives);
            int streak = SaveSystem.Data.winStreak;
            if (streak >= 3) lives.text += "\n" + Loc.F("Win streak {0}: free Rocket + Bomb!", streak);
            else if (streak == 2) lives.text += "\n" + Loc.F("Win streak {0}: free Rocket!", streak);
            RefreshCards();
        }

        public void Show(int levelNumber)
        {
            level = levelNumber;
            for (int i = 0; i < selected.Length; i++) selected[i] = false;
            Fill();
            P.Show();
        }

        void Play()
        {
            if (Economy.Lives <= 0 && level > EconomyConfig.FreeLevels) { P.Hide(); onNoLives(); return; }
            var list = new List<BoosterType>();
            for (int i = 0; i < selected.Length; i++) if (selected[i]) list.Add((BoosterType)i);
            P.Hide();
            onPlay(level, list);
        }
    }
}

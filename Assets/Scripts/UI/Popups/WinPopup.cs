using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    public class WinPopup
    {
        public readonly Popup P;
        readonly Text title, score, reward, wallet;
        readonly Image[] stars = new Image[3];
        readonly Image chest;
        readonly Button chestBtn;
        readonly GameObject hint;
        readonly Text nextChest;
        readonly RectTransform walletRT;
        readonly Button nextBtn;
        int walletShown, level;
        bool opened;

        public WinPopup(Action onNext, Action onRestart, Action onHome)
        {
            P = new Popup("Win", new Vector2(980, 1640));
            var c = P.Card;
            var glow = Ui.Img(c, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.9f), Ui.C, new Vector2(0, 610), new Vector2(720, 720));
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            var scene = Ui.Img(c, "Scene", Art.Get("UI_Icon_Trophy") ?? Art.Star, Color.white, Ui.C, new Vector2(200, 580), new Vector2(320, 320));
            scene.gameObject.AddComponent<PressScale>().pulse = true;
            Ui.Mascot(c, new Vector2(-190, 590), 420, 1);
            title = Ui.Label(c, "", 70, Ui.Gold, Ui.C, new Vector2(0, 335), new Vector2(880, 190));
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 230f, y = i == 1 ? 10f : -30f;
                stars[i] = Ui.Img(c, "Star" + i, Art.Star, Color.white, Ui.C, new Vector2(x, y + 110), new Vector2(210, 210));
            }
            // star progress: fills up while the stars pop in; marks at 2 and 3 stars show how close the next star was
            starFill = Ui.Bar(c, Ui.C, new Vector2(0, -42), new Vector2(640, 56), new Color(1f, 0.82f, 0.25f), out starBar);
            starBar.pivot = new Vector2(0.5f, 0.5f);
            for (int m = 0; m < 2; m++)
            {
                var mk = Ui.Img(starBar, "Mark" + m, Art.Star, Color.white, new Vector2(m == 0 ? 0.5f : 1f, 0.5f), new Vector2(m == 0 ? 0 : -6, 2), new Vector2(78, 78));
                mk.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                marks[m] = mk;
            }
            nextStarText = Ui.Label(c, "", 34, new Color(1f, 1f, 1f, 0.85f), Ui.C, new Vector2(0, -100), new Vector2(860, 50));
            score = Ui.Label(c, "", 52, Ui.Ice, Ui.C, new Vector2(0, -158), new Vector2(800, 74));
            var stamp = Ui.Img(c, "BestStamp", Art.BtnRed ?? Util.Rounded(), Art.BtnRed != null ? Color.white : Ui.Red, Ui.C, new Vector2(336, -196), new Vector2(250, 90), true);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
            Ui.Label(stamp.transform, "NEW BEST!", 38, Color.white, Ui.C, new Vector2(0, 6), new Vector2(240, 60));
            bestStamp = stamp.gameObject;
            bestStamp.SetActive(false);
            Ui.Img(c, "CoinIcon", Art.Coin, Color.white, Ui.C, new Vector2(-112, -238), new Vector2(96, 96));
            reward = Ui.Label(c, "", 76, Ui.Gold, Ui.C, new Vector2(106, -238), new Vector2(300, 96), TextAnchor.MiddleLeft);
            chestBtn = Ui.IconBtn(c, Art.ChestClosed, Ui.C, new Vector2(0, -365), 210, OpenChest);
            chest = chestBtn.GetComponent<Image>();
            hint = Ui.Label(c, "TAP TO OPEN!", 46, Ui.Gold, Ui.C, new Vector2(0, -488), new Vector2(700, 64)).gameObject;
            nextChest = Ui.Label(c, "", 36, new Color(1f, 1f, 1f, 0.8f), Ui.C, new Vector2(0, -488), new Vector2(800, 64));
            nextBtn = Ui.GreenBtn(c, "NEXT", Ui.C, new Vector2(-195, -630), new Vector2(460, 200), 80, () => onNext(), true);
            Ui.BlueBtn(c, "RESTART", Ui.C, new Vector2(235, -575), new Vector2(360, 110), 40, () => onRestart());
            Ui.RedBtn(c, "HOME", Ui.C, new Vector2(235, -692), new Vector2(360, 110), 40, () => onHome());
            var w = Ui.Pill(P.Root.transform, Ui.TopC, new Vector2(0, -40), new Vector2(420, 100), Art.Coin, out wallet);
            walletRT = w.rectTransform;
        }

        readonly Image starFill;
        readonly RectTransform starBar;
        readonly Image[] marks = new Image[2];
        readonly Text nextStarText;

        /// <summary>Bar position for a share of moves left: 2 stars sit at the middle, 3 stars at the end.</summary>
        static float BarValue(float leftFraction, int stars) { return stars >= 3 ? 1f : Mathf.Clamp01(leftFraction / 0.4f); }

        IEnumerator FillStars(float target, int stars, int movesToNext, bool timed)
        {
            Ui.SetFill(starFill, 0f);
            for (int m = 0; m < 2; m++) { marks[m].color = new Color(0.3f, 0.25f, 0.45f); marks[m].transform.localScale = Vector3.one; }
            nextStarText.text = "";
            yield return new WaitForSecondsRealtime(0.3f);
            float dur = 0.35f + 0.35f * stars;
            bool[] lit = new bool[2];
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / dur, 2f);
                float v = target * k;
                Ui.SetFill(starFill, v);
                for (int m = 0; m < 2; m++)
                    if (!lit[m] && v >= (m == 0 ? 0.5f : 0.999f))
                    {
                        lit[m] = true;
                        marks[m].color = Color.white;
                        marks[m].transform.localScale = Vector3.one * 1.8f;
                        Ui.Run(Fx.Scale(marks[m].transform, Vector3.one, 0.35f, Fx.OutBack));
                        Sfx.I.Play(Sfx.I.pick, 1.5f + m * 0.2f, 0.5f);
                    }
                yield return null;
            }
            Ui.SetFill(starFill, target);
            nextStarText.text = stars >= 3 ? Loc.T("PERFECT!") : Loc.F(timed ? (stars == 2 ? "Finish {0} sec faster for 3 stars" : "Finish {0} sec faster for 2 stars") : (stars == 2 ? "Use {0} fewer moves for 3 stars" : "Use {0} fewer moves for 2 stars"), movesToNext);
            Ui.Run(Ui.Punch(nextStarText.transform, 0.12f));
        }

        public IEnumerator Play(int level, int starCount, int scoreValue, int rewardCoins, int coinsBefore, bool chestLevel, bool newBest, float leftFraction, int movesToNext, bool timed = false)
        {
            Ui.Run(FillStars(BarValue(leftFraction, starCount), starCount, movesToNext, timed));
            bestStamp.SetActive(false);
            showBest = newBest;
            this.level = level;
            opened = false;
            title.text = Loc.F("LEVEL {0}\nCOMPLETE!", level);
            score.text = Loc.F("Score  {0}", 0);
            Ui.Run(CountUp(scoreValue));
            reward.text = "";
            chest.sprite = Art.ChestClosed;
            chest.transform.localRotation = Quaternion.identity;
            chestBtn.interactable = false;
            // between chest levels the chest is shown locked, so the player sees what is coming
            chestBtn.gameObject.SetActive(true);
            chest.color = chestLevel ? Color.white : new Color(0.55f, 0.5f, 0.7f, 0.85f);
            int nextAt = (level / EconomyConfig.ChestEvery + 1) * EconomyConfig.ChestEvery;
            nextChest.text = chestLevel ? "" : Loc.F("Bonus chest at level {0}", nextAt);
            hint.SetActive(false);
            walletShown = coinsBefore;
            wallet.text = walletShown.ToString();
            foreach (var s in stars) { s.color = new Color(0.25f, 0.2f, 0.35f, 0.8f); s.transform.localScale = Vector3.one; }
            P.Show();
            Ui.Fx.Confetti(80);
            for (int i = 0; i < starCount; i++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                if (!P.IsOpen) yield break;            // the player already pressed RESTART
                var st = stars[i];
                st.color = Color.white;
                Sfx.I.Play(Sfx.I.chime, 1f + i * 0.15f, 0.9f);
                Haptic.Medium();
                Ui.Run(Fx.Scale(st.transform, Vector3.one, 0.4f, Fx.OutElastic));
                st.transform.localScale = Vector3.one * 2.2f;
                Ui.Fx.Burst(Ui.BoardPoint(st.transform.position), new Color(1f, 0.9f, 0.3f), 14, 7f, 0.3f);
            }
            yield return new WaitForSecondsRealtime(0.4f);
            if (!P.IsOpen) yield break;
            reward.text = "+" + rewardCoins;
            Ui.Run(Ui.Punch(reward.transform));
            Sfx.I.Play(Sfx.I.pick, 1.6f);
            yield return new WaitForSecondsRealtime(0.35f);
            if (!P.IsOpen) yield break;
            yield return Ui.Run(Ui.FlyCoins(reward.transform.position, walletRT, Mathf.Clamp(rewardCoins / 6, 6, 14), rewardCoins,
                v => { walletShown += v; wallet.text = walletShown.ToString(); }));
            if (!chestLevel) yield break;
            chestBtn.interactable = true;
            hint.SetActive(true);
            Ui.Run(Fx.Scale(chestBtn.transform, Vector3.one, 0.5f, Fx.OutElastic));
            chestBtn.transform.localScale = Vector3.one * 1.4f;
        }

        GameObject bestStamp;
        bool showBest;

        IEnumerator CountUp(int target)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            const float dur = 0.9f;
            int lastTick = -1;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / dur, 3f);
                int v = Mathf.RoundToInt(target * k);
                score.text = Loc.F("Score  {0}", v);
                int tick = (int)(t * 14f);
                if (tick != lastTick) { lastTick = tick; Sfx.I.Play(Sfx.I.click, 1.4f + k * 0.6f, 0.25f); }
                yield return null;
            }
            score.text = Loc.F("Score  {0}", target);
            Ui.Run(Ui.Punch(score.transform, 0.18f));
            if (showBest)
            {
                bestStamp.SetActive(true);
                bestStamp.transform.localScale = Vector3.one * 2.2f;
                Ui.Run(Fx.Scale(bestStamp.transform, Vector3.one, 0.35f, Fx.OutBack));
                Sfx.I.Play(Sfx.I.chime, 1.3f, 0.8f);
                Haptic.Medium();
            }
        }

        void OpenChest()
        {
            if (opened) return;
            opened = true;
            chestBtn.interactable = false;
            hint.SetActive(false);
            int bonus = EconomyConfig.ChestCoins();
            Economy.AddCoins(bonus, "win_chest");
            Ui.Run(ChestAnim.Open(chest, bonus, walletRT, v => { walletShown += v; wallet.text = walletShown.ToString(); }, Loc.F("+{0} BONUS!", bonus)));
        }

        public void Tick()
        {
            if (P.IsOpen && chestBtn.interactable) chestBtn.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 9f) * 6f);
        }
    }
}

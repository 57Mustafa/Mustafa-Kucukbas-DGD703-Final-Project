using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Daily free slot machine: three reels that spin fast and stop one by one ("dink, dink, dink").</summary>
    public class LuckySlotPopup
    {
        public readonly Popup P;
        const float Cell = 230f;
        const int Strip = 26;

        class Reel { public RectTransform strip; public int final; public float dur; public int lastCell; }
        readonly Reel[] reels = new Reel[3];
        readonly Text title, result, info;
        readonly GameObject spinBtnGo;
        readonly RectTransform machine;
        readonly Button spinBtn;
        bool spinning;
        Coroutine co;

        public LuckySlotPopup()
        {
            P = new Popup("LuckySlot", new Vector2(980, 1380));
            var c = P.Card;
            title = Ui.Label(c, "LUCKY SLOT", 96, Ui.Gold, Ui.C, new Vector2(0, 570), new Vector2(900, 130));
            Ui.Mascot(c, new Vector2(-385, 400), 210, 1);
            Ui.Mascot(c, new Vector2(385, 400), 210, 1);

            // the machine: gold-framed card with three recessed windows
            var card = Ui.Card(c, Ui.C, new Vector2(0, 120), new Vector2(900, 400), new Color(1f, 0.9f, 0.6f));
            machine = card.rectTransform;
            for (int r = 0; r < 3; r++)
            {
                float x = (r - 1) * 270f;
                var well = Ui.Img(machine, "Well" + r, Art.Hud ?? Util.Rounded(), new Color(0.35f, 0.2f, 0.7f), Ui.C, new Vector2(x, 0), new Vector2(250, 290), true);
                var view = new GameObject("View" + r, typeof(RectTransform)).GetComponent<RectTransform>();
                view.SetParent(well.transform, false);
                Ui.Place(view, Ui.C, Vector2.zero, new Vector2(Cell - 10, Cell));
                view.gameObject.AddComponent<RectMask2D>();
                var strip = new GameObject("Strip", typeof(RectTransform)).GetComponent<RectTransform>();
                strip.SetParent(view, false);
                strip.anchorMin = new Vector2(0.5f, 1f); strip.anchorMax = new Vector2(0.5f, 1f); strip.pivot = new Vector2(0.5f, 1f);
                strip.sizeDelta = new Vector2(Cell, Cell * Strip); strip.anchoredPosition = Vector2.zero;
                reels[r] = new Reel { strip = strip };
            }
            result = Ui.Label(c, "", 60, Color.white, Ui.C, new Vector2(0, -150), new Vector2(900, 90));
            info = Ui.Label(c, "", 38, new Color(1f, 1f, 1f, 0.8f), Ui.C, new Vector2(0, -235), new Vector2(900, 60));
            spinBtn = Ui.GreenBtn(c, "SPIN", Ui.C, new Vector2(0, -400), new Vector2(620, 200), 90, Spin, true);
            spinBtnGo = spinBtn.gameObject;
            Ui.GreenBtn(c, "CLOSE", Ui.C, new Vector2(0, -600), new Vector2(380, 130), 54, P.Hide);
        }

        Transform Symbol(Transform parent, int sym, float y)
        {
            var go = new GameObject("S" + sym, typeof(RectTransform)).GetComponent<RectTransform>();
            go.SetParent(parent, false);
            go.anchorMin = go.anchorMax = new Vector2(0.5f, 1f); go.pivot = new Vector2(0.5f, 1f);
            go.sizeDelta = new Vector2(Cell, Cell); go.anchoredPosition = new Vector2(0, y);
            if (sym == 0)
            {
                var t = Fx.I.MakeText(go, "7", 210, new Color(1f, 0.25f, 0.25f));
                t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                Sprite spr = sym == 1 ? Art.Star : sym == 2 ? Art.Coin : sym == 3 ? Art.Items[1] : sym == 4 ? Art.Items[0] : Art.Items[2];
                var img = Ui.Img(go, "Img", spr, Color.white, Ui.C, Vector2.zero, new Vector2(Cell * 0.78f, Cell * 0.78f));
            }
            return go;
        }

        void Fill(int[] target)
        {
            for (int r = 0; r < 3; r++)
            {
                var strip = reels[r].strip;
                for (int i = strip.childCount - 1; i >= 0; i--) Object.Destroy(strip.GetChild(i).gameObject);
                int final = 16 + r * 4;
                reels[r].final = final;
                reels[r].dur = 1.5f + r * 0.5f;
                reels[r].lastCell = 0;
                for (int i = 0; i <= final + 1; i++)
                {
                    int sym = i == final ? target[r] : Random.Range(0, 6);
                    Symbol(strip, sym, -i * Cell);
                }
                strip.anchoredPosition = Vector2.zero;
            }
        }

        public void Show()
        {
            Stop();
            spinning = false;
            Fill(new[] { 0, 1, 2 });
            for (int r = 0; r < 3; r++) reels[r].strip.anchoredPosition = new Vector2(0, reels[r].final * Cell);   // rest on the first symbol set
            bool avail = LuckySlot.Available;
            spinBtnGo.SetActive(avail);
            result.text = "";
            if (avail) info.text = Loc.T("One free spin every day!");
            else
            {
                var left = LuckySlot.TimeToNext;
                info.text = Loc.F("Next free spin in {0}h {1}m", (int)left.TotalHours, left.Minutes);
            }
            P.Show();
        }

        void Stop() { if (co != null && Ui.Runner != null) Ui.Runner.StopCoroutine(co); co = null; }

        void Spin()
        {
            if (spinning || !LuckySlot.Available) return;
            spinning = true;
            spinBtnGo.SetActive(false);
            var prize = LuckySlot.Roll();
            Fill(LuckySlot.Symbols(prize));
            co = Ui.Run(SpinCo(prize));
            Sfx.I.Play(Sfx.I.whoosh, 0.9f, 0.7f);
        }

        IEnumerator SpinCo(LuckySlot.Prize prize)
        {
            float total = reels[2].dur;
            var stopped = new bool[3];
            for (float t = 0; t < total + 0.05f; t += Time.unscaledDeltaTime)
            {
                for (int r = 0; r < 3; r++)
                {
                    var rl = reels[r];
                    float k = Mathf.Clamp01(t / rl.dur);
                    float e = 1f - Mathf.Pow(1f - k, 3f);                       // smooth slow-down, no overshoot
                    float cells = rl.final * e;                                // strip scrolls from the first cell to the final one
                    rl.strip.anchoredPosition = new Vector2(0, cells * Cell);
                    int cell = Mathf.FloorToInt(rl.final * k);
                    if (cell != rl.lastCell && k < 1f) { rl.lastCell = cell; Sfx.I.Play(Sfx.I.slotTick, 1f + r * 0.06f, 0.35f); }
                    if (k >= 1f && !stopped[r])
                    {
                        stopped[r] = true;
                        Sfx.I.Play(Sfx.I.slotStop, 1f + r * 0.12f, 0.9f);
                        Sfx.I.PlayNote(r * 2 + 3, 0.8f);
                        Haptic.Medium();
                        Ui.Run(Ui.Punch(rl.strip.parent, 0.12f));
                    }
                }
                yield return null;
            }
            // pay out and show what we won
            int coins, tool, toolCount, booster;
            LuckySlot.Collect(prize, out coins, out tool, out toolCount, out booster);
            string text = prize == LuckySlot.Prize.Jackpot ? Loc.T("JACKPOT!") : prize == LuckySlot.Prize.Big ? Loc.T("BIG WIN!") : prize == LuckySlot.Prize.Booster ? Loc.T("FREE BOOSTER!") : Loc.T("YOU WON!");
            if (coins > 0) text += "  +" + coins;
            result.text = text;
            result.color = prize >= LuckySlot.Prize.Big ? Ui.Gold : Color.white;
            Ui.Run(Ui.Punch(result.transform, 0.3f));
            if (prize >= LuckySlot.Prize.Booster) { Ui.Fx.Confetti(prize == LuckySlot.Prize.Jackpot ? 120 : 50); Sfx.I.Play(Sfx.I.jingleWin ?? Sfx.I.win, 1f, 0.9f); }
            else Sfx.I.Play(Sfx.I.confirm, 1f, 0.8f);
            if (booster >= 0) info.text = Loc.F("You got: {0}", Loc.T(Boosters.NameKey((BoosterType)booster)));
            else if (tool >= 0) info.text = Loc.F("You got: {0}", Loc.T(Tools.NameKey(tool)) + " x" + toolCount);
            else info.text = Loc.T("Come back tomorrow for another spin!");
            spinning = false;
        }
    }
}

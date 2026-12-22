using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Daily chest with a 7-day calendar: claimed days are ticked, today glows, day 7 holds a Light Ball.</summary>
    public class DailyPopup
    {
        public readonly Popup P;
        readonly Image chest;
        readonly Button chestBtn;
        readonly Text title, info;
        readonly GameObject hint;
        readonly TopBar top;
        readonly RectTransform calendar;
        bool opened;

        public DailyPopup(TopBar top)
        {
            this.top = top;
            P = new Popup("Daily", new Vector2(980, 1500));
            var c = P.Card;
            title = Ui.Label(c, "DAILY GIFT", 92, Ui.Gold, Ui.C, new Vector2(0, 640), new Vector2(900, 130));
            calendar = new GameObject("Calendar", typeof(RectTransform)).GetComponent<RectTransform>();
            calendar.SetParent(c, false);
            Ui.Place(calendar, Ui.C, new Vector2(0, 440), new Vector2(920, 250));
            var glow = Ui.Img(c, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.8f), Ui.C, new Vector2(0, 40), new Vector2(700, 700));
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            chestBtn = Ui.IconBtn(c, Art.ChestClosed, Ui.C, new Vector2(0, 40), 400, Claim);
            chest = chestBtn.GetComponent<Image>();
            Ui.Mascot(c, new Vector2(-370, -60), 230, 1);
            hint = Ui.Label(c, "TAP TO OPEN!", 58, Color.white, Ui.C, new Vector2(0, -230), new Vector2(800, 80)).gameObject;
            info = Ui.Label(c, "", 48, Ui.Ice, Ui.C, new Vector2(0, -320), new Vector2(900, 80));
            Ui.Label(c, "Come back every day for bigger gifts!", 36, new Color(1f, 1f, 1f, 0.8f), Ui.C, new Vector2(0, -400), new Vector2(900, 60));
            Ui.GreenBtn(c, "CLOSE", Ui.C, new Vector2(0, -580), new Vector2(520, 170), 70, P.Hide);
            Ui.Relocalized += () => { if (P.IsOpen && !opened) Fill(); };
        }

        void BuildCalendar()
        {
            for (int i = calendar.childCount - 1; i >= 0; i--) Object.Destroy(calendar.GetChild(i).gameObject);
            bool avail = DailyGift.Available;
            int today = DailyGift.WeekDay;
            for (int d = 1; d <= 7; d++)
            {
                float x = (d - 4) * 130f;
                bool claimed = d < today || (d == today && !avail);
                bool isToday = d == today && avail;
                var cell = Ui.Card(calendar, Ui.C, new Vector2(x, 0), new Vector2(120, 200), isToday ? new Color(1f, 0.92f, 0.55f) : claimed ? new Color(0.65f, 0.95f, 0.7f) : Color.white);
                Ui.Label(cell.transform, Loc.F("Day {0}", d), 27, isToday ? Ui.Gold : claimed ? new Color(0.65f, 1f, 0.7f) : new Color(1f, 1f, 1f, 0.8f), Ui.TopC, new Vector2(0, -12), new Vector2(116, 34));
                Sprite icon = d == 7 ? Art.Powers[4] : Art.Coin;
                Ui.Img(cell.transform, "Icon", icon, Color.white, Ui.C, new Vector2(0, 10), new Vector2(78, 78));
                int coins = DailyGift.RewardFor(DailyGift.StreakAtWeekDay(d));
                Ui.Label(cell.transform, "+" + coins, 34, claimed ? new Color(0.65f, 1f, 0.7f) : Ui.Gold, Ui.BottomC, new Vector2(0, 14), new Vector2(116, 40));
                if (claimed)
                {
                    var chk = Ui.Img(cell.transform, "Check", Art.Get("ui_check") ?? Util.Disc(), Color.white, Ui.C, new Vector2(30, 36), new Vector2(60, 60));
                }
                if (isToday)
                {
                    cell.gameObject.AddComponent<PressScale>().pulse = true;
                }
            }
        }

        void Fill()
        {
            bool avail = DailyGift.Available;
            chest.sprite = Art.ChestClosed;
            chestBtn.interactable = avail;
            hint.SetActive(avail);
            title.text = Loc.T(avail ? "DAILY GIFT" : "ALREADY CLAIMED");
            BuildCalendar();
            if (avail) info.text = Loc.F("Day {0} streak  -  {1} coins", DailyGift.StreakIfClaimedNow, DailyGift.RewardFor(DailyGift.StreakIfClaimedNow));
            else
            {
                var left = DailyGift.TimeToNext;
                info.text = Loc.F("Next gift in {0}h {1}m", (int)left.TotalHours, left.Minutes);
            }
        }

        public void Show()
        {
            opened = false;
            chest.transform.localScale = Vector3.one;
            chest.transform.localRotation = Quaternion.identity;
            Fill();
            P.Show();
        }

        void Claim()
        {
            if (opened || !DailyGift.Available) return;
            opened = true;
            chestBtn.interactable = false;
            hint.SetActive(false);
            int before = Economy.Coins;
            int amount = DailyGift.Claim();
            int shown = before;
            top.SetDisplayedCoins(before);
            Ui.Run(Co(amount, v => { shown += v; top.SetDisplayedCoins(shown); }));
        }

        IEnumerator Co(int amount, System.Action<int> onCoin)
        {
            yield return ChestAnim.Open(chest, amount, top.CoinsRect, onCoin, Loc.F("+{0} COINS!", amount));
            top.EndCoinAnimation();
            BuildCalendar();
            if (DailyGift.CurrentStreak % 7 == 0) info.text = Loc.T("Week complete! Free Light Ball added!");
        }

        public void Tick()
        {
            if (P.IsOpen && chestBtn.interactable)
                chestBtn.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 8f) * 5f);
        }
    }
}

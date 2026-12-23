using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Tiered achievements from your own play: progress bar, four tier stars and a coin reward per tier.</summary>
    public class AchievementsView
    {
        public Action<Vector3, int> OnCoinsGranted;

        readonly RectTransform content;
        readonly List<GameObject> rows = new List<GameObject>();

        public AchievementsView(RectTransform page)
        {
            Ui.PageHeader(page, Art.Get("UI_Nav_Awards"), "AWARDS");
            ScrollRect sr;
            content = Ui.Scroll(page, "AwardsScroll", new Vector2(20, 0), new Vector2(-20, -Ui.HeaderH), 2000, out sr);
            Ui.Relocalized += Refresh;
        }

        public void Refresh()
        {
            Ui.Prune();
            foreach (var r in rows) if (r != null) UnityEngine.Object.Destroy(r);
            rows.Clear();
            // ready-to-claim first, then in progress, finished ones last
            var order = new List<int>();
            for (int i = 0; i < Achievements.All.Length; i++) order.Add(i);
            order.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            float y = -10f, h = 214f;
            foreach (int i in order)
            {
                Row(i, y - h / 2f, h - 16f);
                y -= h;
            }
            content.sizeDelta = new Vector2(0, -y + 40f);
        }

        static int Rank(int i) { return Achievements.CanClaim(i) ? 0 : Achievements.Finished(i) ? 2 : 1; }

        void Row(int i, float y, float h)
        {
            var a = Achievements.All[i];
            bool done = Achievements.Finished(i), ready = Achievements.CanClaim(i);
            var row = Ui.Card(content, Ui.TopC, new Vector2(0, y), new Vector2(980, h), ready ? new Color(1f, 0.92f, 0.6f) : Color.white);
            rows.Add(row.gameObject);
            Ui.IconDisc(row.transform, Art.Get(a.icon) ?? Art.Star, new Vector2(0f, 0.5f), new Vector2(24, 6), 150,
                done ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.8f, 0.3f), done ? new Color(0.75f, 1f, 0.75f) : new Color(0.62f, 0.5f, 1f));

            // four tier stars under the icon
            int claimed = Achievements.ClaimedTiers(i);
            for (int t = 0; t < a.tiers.Length; t++)
            {
                var st = Ui.Img(row.transform, "Tier" + t, Art.Star, t < claimed ? Color.white : new Color(0.55f, 0.5f, 0.85f, 0.9f),
                    new Vector2(0f, 0f), new Vector2(34 + t * 34, 16), new Vector2(36, 36));
                st.rectTransform.pivot = new Vector2(0f, 0f);
            }

            Ui.Label(row.transform, a.nameKey, 42, Ui.Gold, Ui.TopL, new Vector2(200, -16), new Vector2(480, 54), TextAnchor.MiddleLeft);
            int target = Achievements.NextTarget(i);
            long have = a.value();
            var desc = Ui.Label(row.transform, "", 30, Color.white, Ui.TopL, new Vector2(200, -70), new Vector2(500, 44), TextAnchor.MiddleLeft);
            Ui.Bind(() => { if (desc != null) desc.text = Loc.F(a.descKey, target); });
            RectTransform frame;
            var fill = Ui.Bar(row.transform, Ui.TopL, new Vector2(200, -122), new Vector2(440, 62), done ? new Color(0.45f, 0.95f, 0.5f) : new Color(0.4f, 0.85f, 1f), out frame);
            Ui.SetFill(fill, done ? 1f : Mathf.Clamp01((float)have / target));
            Ui.Label(frame, done ? Loc.T("COMPLETE!") : Mathf.Min(have, target) + " / " + target, 30, Color.white, Ui.C, new Vector2(0, 1), new Vector2(420, 44));

            if (done)
                Ui.DoneStamp(row.transform, new Vector2(1f, 0.5f), new Vector2(-30, 0));
            else if (ready)
            {
                var btn = Ui.GreenBtn(row.transform, "", new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(250, 120), 50, () => ClaimRow(i, row.rectTransform), true);
                Ui.Img(btn.transform, "Coin", Art.Coin, Color.white, Ui.C, new Vector2(-62, 6), new Vector2(66, 66));
                Ui.Label(btn.transform, "+" + Achievements.NextReward(i), 46, Color.white, Ui.C, new Vector2(34, 8), new Vector2(150, 70));
            }
            else
            {
                Ui.Img(row.transform, "Coin", Art.Coin, Color.white, new Vector2(1f, 0.5f), new Vector2(-150, 0), new Vector2(60, 60));
                Ui.Label(row.transform, "+" + Achievements.NextReward(i), 42, new Color(1f, 1f, 1f, 0.75f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(120, 60), TextAnchor.MiddleRight);
            }
        }

        void ClaimRow(int i, RectTransform row)
        {
            int coins = Achievements.Claim(i);
            if (coins <= 0) return;
            Sfx.I.Play(Sfx.I.confirm, 1f, 0.9f);
            Haptic.Medium();
            Ui.Fx.Confetti(30);
            OnCoinsGranted?.Invoke(row.position, coins);
            Refresh();
        }
    }
}

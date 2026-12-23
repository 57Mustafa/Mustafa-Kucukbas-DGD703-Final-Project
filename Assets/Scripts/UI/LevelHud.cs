using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// The heads-up display of a level: level tab, moves (or seconds) in a big circle, one chip per goal with the
    /// number that is still LEFT, score, combo and the booster bar. The frame is made in the Game scene; the goal chips
    /// are filled here. Collected items fly into their goal chip and the number ticks down when they land.
    /// </summary>
    public class LevelHud : MonoBehaviour
    {
        [Header("Top panel")]
        [SerializeField] RectTransform topPanel;
        [SerializeField] Text levelText;
        [SerializeField] RectTransform movesCircle;
        [SerializeField] Image movesFace;
        [SerializeField] Text movesText;
        [SerializeField] Text movesCaption;
        [SerializeField] Text goalsCaption;
        [SerializeField] RectTransform goalRow;

        [Header("Bottom strip")]
        [SerializeField] Text scoreText;
        [SerializeField] ToolBar toolBar;

        [Header("Effects")]
        [SerializeField] Text comboText;
        [SerializeField] Image rewindTint;
        [SerializeField] RectTransform rewindClock;
        [SerializeField] Text rewindLabel;

        public RectTransform TopPanel { get { return topPanel; } }
        public ToolBar ToolBar { get { return toolBar; } }

        static readonly Color CalmBlue = new Color(0.24f, 0.55f, 0.98f), WarnRed = new Color(0.95f, 0.3f, 0.35f);

        LevelSession s;
        int scoreShown;
        Sequence comboAnim, rewindAnim;

        class Chip
        {
            public RectTransform root, icon;
            public Text count;
            public GameObject check;
            public int shown, pending;
            public bool done;
            public float lagSince = -1f;
        }
        readonly List<Chip> chips = new List<Chip>();

        void Awake()
        {
            comboText.gameObject.SetActive(false);
            rewindTint.gameObject.SetActive(false);
        }

        public void Bind(LevelSession session)
        {
            s = session;
            scoreShown = 0;
            comboText.gameObject.SetActive(false);
            Relocalize();
            BuildChips();
            toolBar.Refresh();
        }

        public void Relocalize()
        {
            goalsCaption.text = Loc.T("GOALS");
            rewindLabel.text = Loc.T("REWINDING...");
            if (s == null) return;
            levelText.text = Loc.F("LEVEL {0}", s.Def.number);
            movesCaption.text = Loc.T(s.Timed ? "SEC" : "MOVES");
        }

        // ---------- goal chips ----------
        void BuildChips()
        {
            foreach (var c in chips) if (c.root != null) Destroy(c.root.gameObject);
            chips.Clear();
            int n = s.Def.goals.Count;
            const float w = 230f, gap = 20f;
            for (int i = 0; i < n; i++)
            {
                var g = s.Def.goals[i];
                float x = (i - (n - 1) / 2f) * (w + gap);
                var holder = new GameObject("Goal" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(goalRow, false);
                Ui.Place(holder, Ui.C, new Vector2(x, 0), new Vector2(w, 160));
                var chip = new Chip { root = holder };
                Ui.Img(holder, "IconGlow", Util.Glow(), new Color(1f, 1f, 1f, 0.35f), Ui.C, new Vector2(0, 16), new Vector2(170, 170));
                chip.icon = Ui.Img(holder, "Icon", Art.Goal(g), Color.white, Ui.C, new Vector2(0, 16), new Vector2(108, 108)).rectTransform;
                if (g.kind == (int)GoalKind.BigChains)
                    Ui.Label(chip.icon, "5+", 34, Color.white, new Vector2(1f, 0.5f), new Vector2(62, 12), new Vector2(70, 44));
                chip.count = Ui.Label(holder, "", g.kind == (int)GoalKind.Score ? 40 : 56, Color.white, Ui.C, new Vector2(0, -52), new Vector2(w, 70));
                chip.check = Ui.Img(holder, "Check", Art.Get("UI_Icon_Check") ?? Util.Disc(), Color.white, Ui.C, new Vector2(42, -38), new Vector2(76, 76)).gameObject;
                chip.check.SetActive(false);
                chips.Add(chip);
                UpdateChip(i);
                holder.localScale = Vector3.zero;
                holder.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(0.2f + i * 0.1f).SetUpdate(true).SetLink(holder.gameObject);
            }
        }

        void UpdateChip(int i)
        {
            var c = chips[i];
            int left = Mathf.Max(0, s.Def.goals[i].count - c.shown);
            c.count.text = left.ToString();
            c.count.gameObject.SetActive(left > 0);
            if (left > 0 || c.done) return;
            c.done = true;
            c.check.SetActive(true);
            c.check.transform.localScale = Vector3.zero;
            c.check.transform.DOScale(1f, 0.45f).SetEase(Ease.OutElastic).SetUpdate(true).SetLink(c.check);
            Ui.Run(Fx.PlayUi(c.root, "collect", new Color(0.5f, 1f, 0.6f), 220));
            Sfx.I.Play(Sfx.I.win, 1.8f, 0.6f);
            Haptic.Medium();
        }

        /// <summary>True when goal chip i can still take a flying item.</summary>
        public bool WantsFlyer(int i)
        {
            if (s == null || i < 0 || i >= chips.Count) return false;
            var c = chips[i];
            return c.shown + c.pending < s.Def.goals[i].count && c.pending < 14;
        }

        public bool FlyersPending
        {
            get { foreach (var c in chips) if (c.pending > 0) return true; return false; }
        }

        /// <summary>The level is won: every chip shows its tick, whatever is still in flight.</summary>
        public void CompleteGoals()
        {
            for (int i = 0; i < chips.Count; i++) { chips[i].shown = s.Def.goals[i].count; UpdateChip(i); }
        }

        /// <summary>After a rewind: goal chips jump back to the restored progress.</summary>
        public void Resync()
        {
            if (s == null) return;
            for (int i = 0; i < chips.Count; i++)
            {
                var c = chips[i];
                c.pending = 0;
                c.shown = Mathf.Min(s.Progress[i], s.Def.goals[i].count);
                if (c.shown < s.Def.goals[i].count) { c.done = false; c.check.SetActive(false); }
                UpdateChip(i);
            }
        }

        public void FlyToGoal(int i, Sprite sprite, Vector3 boardPoint)
        {
            chips[i].pending++;
            Ui.Run(FlyCo(chips[i], i, sprite, boardPoint));
        }

        IEnumerator FlyCo(Chip c, int i, Sprite sprite, Vector3 boardPoint)
        {
            var session = s;
            var img = Ui.Img(Ui.Canvas.transform, "GoalFlyer", sprite, Color.white, Ui.C, Vector2.zero, new Vector2(120, 120));
            var rt = img.rectTransform;
            Vector3 start = new Vector3(boardPoint.x, boardPoint.y, Ui.Canvas.transform.position.z);
            rt.position = start;
            float dur = Random.Range(0.5f, 0.68f);
            Vector3 side = new Vector3(Random.Range(-260f, 260f), Random.Range(60f, 220f), 0) * Ui.Unit;
            // a curved path: the item swings out to one side and lands on the goal icon
            float k = 0f;
            var fly = DOTween.To(() => k, v =>
            {
                k = v;
                if (c.icon == null) return;
                Vector3 end = c.icon.position, mid = Vector3.Lerp(start, end, 0.5f) + side;
                rt.position = Vector3.Lerp(Vector3.Lerp(start, mid, k), Vector3.Lerp(mid, end, k), k);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * 25f);
            }, 1f, dur).SetEase(Ease.InOutQuad).SetUpdate(true).SetLink(img.gameObject);
            DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject)
                .Append(rt.DOScale(1.35f, dur * 0.18f)).Append(rt.DOScale(0.75f, dur * 0.82f));
            yield return fly.WaitForCompletion();
            Destroy(img.gameObject);
            if (c.icon == null || session != s) yield break;
            c.pending = Mathf.Max(0, c.pending - 1);
            c.shown = Mathf.Min(c.shown + 1, Mathf.Min(s.Progress[i], s.Def.goals[i].count));
            Ui.Run(Ui.Punch(c.icon, 0.3f));
            Sfx.I.Play(Sfx.I.pick, 1.3f + Mathf.Min(0.8f, c.shown * 0.02f), 0.5f);
            Haptic.Light();
            UpdateChip(i);
        }

        // ---------- effects ----------
        /// <summary>Blue time-warp: the screen tints, a clock spins backwards and a caption appears.</summary>
        public void PlayRewindFx()
        {
            rewindTint.transform.SetAsLastSibling();
            rewindTint.gameObject.SetActive(true);
            rewindTint.color = new Color(0.25f, 0.5f, 1f, 0f);
            rewindClock.localRotation = Quaternion.identity;
            rewindClock.localScale = Vector3.one * 0.5f;
            rewindLabel.color = new Color(0.8f, 0.93f, 1f, 0f);
            Sfx.I.Play(Sfx.I.rewind, 1f, 0.9f);
            rewindAnim?.Kill();
            rewindAnim = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Join(rewindTint.DOFade(0.3f, 0.8f).SetEase(Ease.OutSine))
                .Join(rewindClock.DOScale(1.2f, 0.45f).SetEase(Ease.OutBack))
                .Join(rewindLabel.DOFade(1f, 0.3f))
                .Insert(0f, rewindClock.DOLocalRotate(new Vector3(0, 0, 900f), 1.6f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine))   // counter-clockwise
                .Insert(1.15f, rewindTint.DOFade(0f, 0.45f))
                .Insert(1.15f, rewindClock.DOScale(0f, 0.45f).SetEase(Ease.InBack))
                .Insert(1.15f, rewindLabel.DOFade(0f, 0.45f))
                .OnComplete(() => rewindTint.gameObject.SetActive(false));
        }

        public void PunchScore() { Ui.Run(Ui.Punch(scoreText.transform)); }
        public void PunchMoves() { Ui.Run(Ui.Punch(movesText.transform, 0.3f)); }

        public void ShowCombo(int combo)
        {
            if (combo < 2) return;
            comboText.text = Loc.F("COMBO x{0}", combo);
            comboText.fontSize = 84 + Mathf.Min(combo, 8) * 7;
            comboText.color = combo >= 5 ? new Color(1f, 0.35f, 0.6f) : combo >= 3 ? new Color(1f, 0.45f, 0.25f) : new Color(1f, 0.7f, 0.25f);
            Sfx.I.PlayNote(Mathf.Min(combo + 2, 11), 0.6f);
            var t = comboText.transform;
            comboText.gameObject.SetActive(true);
            t.localScale = Vector3.zero;
            t.localRotation = Quaternion.Euler(0, 0, -12f);
            comboAnim?.Kill();
            comboAnim = DOTween.Sequence().SetUpdate(true).SetLink(comboText.gameObject)
                .Append(t.DOScale(1.1f, 0.3f).SetEase(Ease.OutBack))
                .Join(t.DOLocalRotate(Vector3.zero, 0.3f))
                .AppendInterval(1.2f)
                .OnComplete(() => comboText.gameObject.SetActive(false));
        }

        // ---------- per frame ----------
        public void Tick()
        {
            toolBar.Tick();
            if (s == null) return;
            // counters that do not fly (score, chains, overflow) catch up directly
            for (int i = 0; i < chips.Count; i++)
            {
                var c = chips[i];
                int target = Mathf.Min(s.Progress[i], s.Def.goals[i].count);
                if (c.shown + c.pending >= target) { c.lagSince = -1f; continue; }
                // collected items get a moment to start flying; anything left over is counted directly
                int kind = s.Def.goals[i].kind;
                bool flies = kind == (int)GoalKind.CollectType || kind >= (int)GoalKind.Crates;
                if (c.lagSince < 0f) c.lagSince = Time.unscaledTime;
                if (flies && Time.unscaledTime - c.lagSince <= 0.9f) continue;
                c.shown = target - c.pending;
                c.lagSince = -1f;
                UpdateChip(i);
            }

            scoreShown = (int)Mathf.Lerp(scoreShown, s.Score, Time.unscaledDeltaTime * 10f);
            if (Mathf.Abs(scoreShown - s.Score) < 12) scoreShown = s.Score;
            scoreText.text = scoreShown.ToString();

            movesText.text = s.Timed ? Mathf.CeilToInt(s.TimeLeft).ToString() : s.MovesLeft.ToString();
            bool low = s.Timed ? s.TimeLeft <= 10f : s.MovesLeft <= 5;
            movesFace.color = Color.Lerp(movesFace.color, low ? WarnRed : CalmBlue, Time.unscaledDeltaTime * 6f);
            // the last moves: the circle pulses
            bool last = s.Timed ? s.TimeLeft <= 5f && s.TimeLeft > 0f : s.MovesLeft <= 3 && s.MovesLeft > 0;
            movesCircle.localScale = last
                ? Vector3.one * (1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 0.08f)
                : Vector3.Lerp(movesCircle.localScale, Vector3.one, Time.unscaledDeltaTime * 10f);
        }
    }
}

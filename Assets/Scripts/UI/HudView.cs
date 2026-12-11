using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The top bar of the Game screen: level number, moves (or time) left, score, goals and a progress bar.
/// The numbers punch when they change. Everything is a normal object in the Game scene.
/// </summary>
public class HudView : MonoBehaviour
{
    [SerializeField] RectTransform topBar;
    [SerializeField] TMP_Text levelText;
    [SerializeField] TMP_Text movesText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text goalText;
    [SerializeField] Image progressFill;

    LevelSession session;
    int shownScore;
    int lastMoves = -1;
    Tween scoreTween;

    public RectTransform TopBar => topBar;

    public void Bind(LevelSession s, int level)
    {
        session = s;
        levelText.text = "LEVEL " + level;
        shownScore = 0;
        lastMoves = -1;
        progressFill.fillAmount = 0f;
        Refresh(false);
    }

    public void Refresh(bool animate)
    {
        if (session == null) return;

        // moves or time
        if (session.Timed) RefreshTime();
        else
        {
            int moves = session.MovesLeft;
            movesText.text = moves.ToString();
            movesText.color = moves <= 3 ? new Color32(0xF6, 0x80, 0x4E, 255) : Color.white;
            if (animate && moves != lastMoves) Punch(movesText.transform);
            lastMoves = moves;
        }

        // score
        scoreTween?.Kill();
        if (animate)
        {
            scoreTween = DOTween.To(() => shownScore, v => { shownScore = v; scoreText.text = v.ToString(); }, session.Score, 0.4f).SetEase(Ease.OutQuad);
            Punch(scoreText.transform);
        }
        else { shownScore = session.Score; scoreText.text = shownScore.ToString(); }

        // goals + progress bar
        var lines = new System.Text.StringBuilder();
        var def = session.Def;
        for (int i = 0; i < def.goals.Count; i++)
        {
            if (i > 0) lines.Append('\n');
            lines.Append(def.DescribeGoal(def.goals[i])).Append("  ")
                 .Append(Mathf.Min(session.Progress[i], def.goals[i].count)).Append('/').Append(def.goals[i].count);
        }
        goalText.text = lines.ToString();
        progressFill.DOKill();
        if (animate) { progressFill.DOFillAmount(session.Fraction, 0.35f).SetEase(Ease.OutQuad); Punch(goalText.transform); }
        else progressFill.fillAmount = session.Fraction;
    }

    public void RefreshTime()
    {
        int t = Mathf.CeilToInt(Mathf.Max(0f, session.TimeLeft));
        movesText.text = (t / 60) + ":" + (t % 60).ToString("00");
        movesText.color = t <= 10 ? new Color32(0xF6, 0x80, 0x4E, 255) : Color.white;
    }

    static void Punch(Transform t)
    {
        t.DOKill(true);
        t.DOPunchScale(Vector3.one * 0.25f, 0.3f, 8, 0.6f).SetUpdate(true);
    }
}

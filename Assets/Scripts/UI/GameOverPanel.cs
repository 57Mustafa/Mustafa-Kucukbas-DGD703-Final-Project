using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Win / lose screen. The panel pops in (PanelPop), then the result icon bounces in, the stars pop in
/// one by one (DOScale OutBack) and the score counts up.
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text levelText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] Image resultIcon;
    [SerializeField] Sprite winIcon;
    [SerializeField] Sprite loseIcon;
    [SerializeField] Image[] stars;
    [SerializeField] GameObject nextButton;
    [SerializeField] TMP_Text bestText;      // "NEW BEST!" when the old record was beaten
    [SerializeField] TMP_Text rewardText;    // coins earned

    Sequence sequence;

    public void Show(bool win, int level, int score, int earnedStars, bool newBest, int coins)
    {
        gameObject.SetActive(true);
        titleText.text = win ? "LEVEL COMPLETE!" : "OUT OF MOVES";
        levelText.text = "LEVEL " + level;
        scoreText.text = "0";
        resultIcon.sprite = win ? winIcon : loseIcon;
        nextButton.SetActive(win);
        if (bestText != null) bestText.gameObject.SetActive(newBest);
        if (rewardText != null) { rewardText.gameObject.SetActive(coins > 0); rewardText.text = "+" + coins + " COINS"; }

        resultIcon.transform.localScale = Vector3.zero;
        foreach (var s in stars) { s.transform.localScale = Vector3.zero; s.color = Color.white; }

        if (Sfx.I != null) Sfx.I.Play(win ? Sfx.I.jingleWin : Sfx.I.jingleLose);

        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.AppendInterval(0.3f);
        sequence.Append(resultIcon.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack));
        for (int i = 0; i < stars.Length; i++)
        {
            var star = stars[i];
            bool earned = i < earnedStars;
            if (!earned) star.color = new Color(0.25f, 0.2f, 0.35f, 0.8f);
            sequence.Append(star.transform.DOScale(earned ? 1f : 0.8f, 0.35f).SetEase(Ease.OutBack));
            if (earned) sequence.Join(star.transform.DOPunchRotation(new Vector3(0, 0, 25f), 0.35f, 8, 0.5f));
        }
        int shown = 0;
        sequence.Append(DOTween.To(() => shown, v => { shown = v; scoreText.text = v.ToString(); }, score, 0.6f).SetEase(Ease.OutQuad));
    }

    void OnDisable() => sequence?.Kill();
}

using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Splash screen sequence (all DOTween):
/// 1. the logo scales up and fades in (DOScale OutBack + DOFade)
/// 2. the loading bar fills (DOFillAmount)
/// 3. when full, the bar and the logo punch (DOPunchScale)
/// 4. the whole screen fades out (DOFade on the CanvasGroup) and the Main Menu opens.
/// </summary>
public class SplashLoader : MonoBehaviour
{
    [SerializeField] CanvasGroup screen;
    [SerializeField] RectTransform logo;
    [SerializeField] Image logoImage;
    [SerializeField] Image barFill;
    [SerializeField] RectTransform barRoot;
    [SerializeField] CanvasGroup barGroup;
    [SerializeField] TMP_Text loadingText;
    [SerializeField] string nextScene = "MainMenu";
    [SerializeField] float fillDuration = 1.8f;

    void Start()
    {
        barFill.fillAmount = 0f;
        barGroup.alpha = 0f;
        logo.localScale = Vector3.one * 0.3f;
        logoImage.color = new Color(1f, 1f, 1f, 0f);

        Sequence s = DOTween.Sequence().SetUpdate(true);
        s.Append(logo.DOScale(1f, 0.7f).SetEase(Ease.OutBack));
        s.Join(logoImage.DOFade(1f, 0.5f));
        s.Append(barGroup.DOFade(1f, 0.25f));
        s.Append(barFill.DOFillAmount(1f, fillDuration).SetEase(Ease.InOutQuad)
            .OnUpdate(() => loadingText.text = "Loading... " + Mathf.RoundToInt(barFill.fillAmount * 100f) + "%"));
        s.Append(barRoot.DOPunchScale(Vector3.one * 0.1f, 0.35f, 8, 0.5f));
        s.Join(logo.DOPunchScale(Vector3.one * 0.12f, 0.35f, 8, 0.5f));
        s.AppendInterval(0.15f);
        s.Append(screen.DOFade(0f, 0.4f));
        s.OnComplete(() => SceneManager.LoadScene(nextScene));
    }
}

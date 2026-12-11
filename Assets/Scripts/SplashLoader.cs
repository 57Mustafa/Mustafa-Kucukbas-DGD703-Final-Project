using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Splash screen: the loading bar fills (DOFillAmount), punches when full (DOPunchScale),
/// then the Main Menu scene is loaded.
/// </summary>
public class SplashLoader : MonoBehaviour
{
    [SerializeField] Image barFill;
    [SerializeField] RectTransform barRoot;
    [SerializeField] TMP_Text loadingText;
    [SerializeField] string nextScene = "MainMenu";
    [SerializeField] float fillDuration = 1.5f;

    void Start()
    {
        barFill.fillAmount = 0f;
        Sequence s = DOTween.Sequence().SetUpdate(true);
        s.Append(barFill.DOFillAmount(1f, fillDuration).SetEase(Ease.InOutQuad)
            .OnUpdate(() => loadingText.text = "Loading... " + Mathf.RoundToInt(barFill.fillAmount * 100f) + "%"));
        s.Append(barRoot.DOPunchScale(Vector3.one * 0.1f, 0.35f, 8, 0.5f));
        s.AppendInterval(0.2f);
        s.OnComplete(() => SceneManager.LoadScene(nextScene));
    }
}

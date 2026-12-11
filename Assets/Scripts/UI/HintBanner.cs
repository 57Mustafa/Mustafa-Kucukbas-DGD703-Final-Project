using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;

/// <summary>A short hint under the HUD on levels that teach something. It slides in and disappears after the first chain.</summary>
public class HintBanner : MonoBehaviour
{
    [SerializeField] TMP_Text hintText;
    [SerializeField] RectTransform banner;

    public void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) { gameObject.SetActive(false); return; }
        hintText.text = Loc.T(text);
        gameObject.SetActive(true);
        banner.DOKill();
        banner.localScale = Vector3.zero;
        banner.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        banner.DOKill();
        banner.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() => gameObject.SetActive(false));
    }
}

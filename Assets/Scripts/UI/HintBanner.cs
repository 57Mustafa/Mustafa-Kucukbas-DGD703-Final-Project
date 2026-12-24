using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;

/// <summary>A short hint under the HUD on levels that teach something. It slides in and disappears after the first chain.</summary>
public class HintBanner : MonoBehaviour
{
    [SerializeField] TMP_Text hintText;
    [SerializeField] RectTransform banner;

    float hideAt;

    /// <summary>seconds > 0: the banner goes away by itself, so it does not keep covering the bottom of the board.</summary>
    public void Show(string text, float seconds = 0f)
    {
        if (string.IsNullOrEmpty(text)) { gameObject.SetActive(false); return; }
        hintText.text = Loc.T(text);
        gameObject.SetActive(true);
        hideAt = seconds > 0f ? Time.time + seconds : 0f;
        banner.DOKill();
        banner.localScale = Vector3.zero;
        banner.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    void Update() { if (hideAt > 0f && Time.time > hideAt) Hide(); }

    public void Hide()
    {
        hideAt = 0f;
        if (!gameObject.activeSelf) return;
        banner.DOKill();
        banner.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() => gameObject.SetActive(false));
    }
}

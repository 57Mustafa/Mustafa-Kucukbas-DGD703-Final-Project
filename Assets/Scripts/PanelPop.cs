using DG.Tweening;
using UnityEngine;

/// <summary>
/// Pops a panel in when it is shown: the dark overlay fades in (DOFade) and the window grows
/// from small to full size with a little overshoot (DOScale + OutBack). Plays an open sound.
/// Put it on the panel root (the dark overlay); "window" is the box inside it.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PanelPop : MonoBehaviour
{
    [SerializeField] RectTransform window;
    [SerializeField] float duration = 0.35f;
    [SerializeField] float startScale = 0.6f;

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip openSound;

    CanvasGroup group;
    Sequence sequence;

    void Awake() => group = GetComponent<CanvasGroup>();

    void OnEnable()
    {
        group.alpha = 0f;
        if (window != null) window.localScale = Vector3.one * startScale;

        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Join(group.DOFade(1f, duration * 0.5f));
        if (window != null) sequence.Join(window.DOScale(1f, duration).SetEase(Ease.OutBack));

        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);
    }

    void OnDisable()
    {
        sequence?.Kill();
        if (window != null) window.localScale = Vector3.one;
    }
}

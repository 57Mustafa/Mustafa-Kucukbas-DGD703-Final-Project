using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Opens and closes a panel with an animation.
/// Open (automatic on enable): the dark overlay fades in (DOFade) and the window grows from small to full
/// size with a little overshoot (DOScale + OutBack). Plays an open sound.
/// Close (call Close()): faster than opening, the window shrinks (InBack) and the overlay fades out,
/// then the panel switches itself off.
/// Put it on the panel root (the dark overlay); "window" is the box inside it.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PanelPop : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] RectTransform window;
    [SerializeField] float openDuration = 0.35f;
    [SerializeField] float closeDuration = 0.15f;
    [SerializeField] float startScale = 0.6f;

    [Tooltip("A tap on the dark area around the window closes the panel.")]
    [SerializeField] bool closeOnOutsideTap = false;

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip openSound;

    CanvasGroup group;
    Sequence sequence;
    bool closing;

    void Awake() => group = GetComponent<CanvasGroup>();

    void OnEnable()
    {
        closing = false;
        group.alpha = 0f;
        group.interactable = true;
        if (window != null) window.localScale = Vector3.one * startScale;

        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Join(group.DOFade(1f, openDuration * 0.5f));
        if (window != null) sequence.Join(window.DOScale(1f, openDuration).SetEase(Ease.OutBack));

        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (closeOnOutsideTap && e.pointerCurrentRaycast.gameObject == gameObject) Close();
    }

    public void Close()
    {
        if (closing || !gameObject.activeSelf) return;
        closing = true;
        group.interactable = false;

        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Join(group.DOFade(0f, closeDuration));
        if (window != null) sequence.Join(window.DOScale(startScale, closeDuration).SetEase(Ease.InBack));
        sequence.OnComplete(() => gameObject.SetActive(false));
    }

    void OnDisable()
    {
        sequence?.Kill();
        if (window != null) window.localScale = Vector3.one;
    }
}

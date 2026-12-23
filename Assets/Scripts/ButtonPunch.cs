using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Juice for every button: it sinks a little while pressed and punches (DOPunchScale) when
/// released, plus a click sound. Optionally it pulses gently while idle (used on PLAY).
/// </summary>
[RequireComponent(typeof(Button))]
public class ButtonPunch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Press")]
    [SerializeField] float hoverScale = 1.05f;
    [SerializeField] float pressedScale = 0.92f;
    [SerializeField] float pressDuration = 0.08f;

    [Header("Punch on click (DOPunchScale)")]
    [SerializeField] float punchStrength = 0.2f;
    [SerializeField] float punchDuration = 0.35f;
    [SerializeField] int punchVibrato = 8;
    [SerializeField] float punchElasticity = 0.6f;

    [Header("Idle pulse")]
    [SerializeField] bool idlePulse = false;
    [SerializeField] float pulseAmount = 0.04f;
    [SerializeField] float pulseDuration = 1f;

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip clickSound;

    /// <summary>For buttons that are made by code (the menu pages and cards).</summary>
    public void SetIdlePulse(bool on) { idlePulse = on; StartIdle(); }

    Button button;
    Tween tween;
    bool pressed;

    void Awake() => button = GetComponent<Button>();

    void OnEnable() => StartIdle();

    void OnDisable()
    {
        tween?.Kill();
        pressed = false;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (pressed || !button.interactable) return;
        Play(transform.DOScale(hoverScale, 0.12f).SetEase(Ease.OutQuad));
    }

    public void OnPointerExit(PointerEventData e)
    {
        pressed = false;
        Play(transform.DOScale(1f, 0.12f).SetEase(Ease.OutQuad), StartIdle);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!button.interactable) return;
        pressed = true;
        Play(transform.DOScale(pressedScale, pressDuration).SetEase(Ease.OutQuad));
        if (audioSource != null && clickSound != null) audioSource.PlayOneShot(clickSound);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!pressed) return;
        pressed = false;

        tween?.Kill();
        Sequence punch = DOTween.Sequence()
            .Append(transform.DOScale(1f, 0.06f))
            .Append(transform.DOPunchScale(Vector3.one * punchStrength, punchDuration, punchVibrato, punchElasticity))
            .OnComplete(StartIdle);
        tween = punch.SetUpdate(true).SetTarget(this);   // unscaled time: also works while the game is paused
    }

    void StartIdle()
    {
        if (!idlePulse || pressed || !isActiveAndEnabled) return;
        tween?.Kill();
        tween = transform.DOScale(1f + pulseAmount, pulseDuration)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetTarget(this);
    }

    void Play(Tween t, TweenCallback onComplete = null)
    {
        tween?.Kill();
        tween = t.SetUpdate(true).SetTarget(this);     // own target: other effects may DOKill the transform
        if (onComplete != null) tween.OnComplete(onComplete);
    }
}

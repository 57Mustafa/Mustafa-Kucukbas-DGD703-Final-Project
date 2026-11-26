using UnityEngine;

/// <summary>
/// Pops a panel in when it is shown: the dark overlay fades in and the window
/// grows from small to full size with a little overshoot. Plays an open sound.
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
    float t;

    void Awake() => group = GetComponent<CanvasGroup>();

    void OnEnable()
    {
        t = 0f;
        Apply(0f);
        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duration);
        Apply(t);
    }

    void Apply(float k)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        group.alpha = Mathf.Clamp01(k * 2f);                 // overlay fades in during the first half
        if (window != null)
            window.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(k));
    }

    // goes a bit past 1 and comes back: the "pop"
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

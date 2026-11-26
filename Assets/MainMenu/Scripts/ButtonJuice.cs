using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Makes a button feel "juicy": it grows a little on hover, squashes when pressed,
/// springs back with a small bounce when released, and plays a click sound.
/// Optionally it pulses gently while idle (used on the PLAY button).
/// </summary>
[RequireComponent(typeof(Button))]
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale")]
    [SerializeField] float hoverScale = 1.05f;
    [SerializeField] float pressedScale = 0.9f;

    [Header("Spring (bounce)")]
    [Tooltip("Higher = snappier.")]
    [SerializeField] float stiffness = 600f;
    [Tooltip("Lower = more wobble.")]
    [SerializeField] float damping = 22f;

    [Header("Idle pulse")]
    [SerializeField] bool idlePulse = false;
    [SerializeField] float pulseAmount = 0.04f;
    [SerializeField] float pulseSpeed = 2.2f;

    [Header("Sound")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip clickSound;

    Button button;
    bool hovered, pressed;
    float scale = 1f, velocity;

    void Awake() => button = GetComponent<Button>();

    void OnDisable()
    {
        hovered = pressed = false;
        scale = 1f; velocity = 0f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }

    public void OnPointerDown(PointerEventData e)
    {
        if (!button.interactable) return;
        pressed = true;
        if (audioSource != null && clickSound != null) audioSource.PlayOneShot(clickSound);
    }

    public void OnPointerUp(PointerEventData e)
    {
        pressed = false;
        velocity += 4f; // little kick upwards so the release pops
    }

    void Update()
    {
        float target = pressed ? pressedScale : hovered ? hoverScale : 1f;

        // damped spring: overshoots a bit, then settles -> the "bounce"
        float dt = Time.unscaledDeltaTime;
        velocity += (target - scale) * stiffness * dt;
        velocity *= Mathf.Exp(-damping * dt);
        scale += velocity * dt;

        float pulse = (idlePulse && !pressed && !hovered) ? 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount : 1f;
        transform.localScale = Vector3.one * (scale * pulse);
    }
}

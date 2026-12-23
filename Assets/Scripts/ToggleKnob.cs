using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Slides the round knob of a switch to the right (on) or left (off) with DOTween.</summary>
[RequireComponent(typeof(Toggle))]
public class ToggleKnob : MonoBehaviour
{
    [SerializeField] RectTransform knob;
    [SerializeField] float travel = 50f;

    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Slide);
    }

    void Start() => knob.anchoredPosition = new Vector2(X(toggle.isOn), knob.anchoredPosition.y);

    float X(bool on) => on ? travel : -travel;

    void Slide(bool on)
    {
        knob.DOKill();
        knob.DOAnchorPosX(X(on), 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }
}

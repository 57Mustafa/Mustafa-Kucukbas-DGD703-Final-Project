using DG.Tweening;
using UnityEngine;

/// <summary>
/// Makes the title "breathe": it slowly grows and shrinks forever (DOScale + Yoyo).
/// </summary>
public class TitleBreathe : MonoBehaviour
{
    [SerializeField] float breatheScale = 1.05f;
    [SerializeField] float duration = 2.5f;

    Vector3 baseScale;
    Tween tween;

    void OnEnable()
    {
        baseScale = transform.localScale;
        tween = transform.DOScale(baseScale * breatheScale, duration)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
    }

    void OnDisable()
    {
        tween?.Kill();
        transform.localScale = baseScale;
    }
}

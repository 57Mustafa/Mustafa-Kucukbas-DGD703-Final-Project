using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The bottom menu of the home screen (like ScrollMatching): five tabs. The chosen tab's icon grows and rises,
/// gets a golden glow and a gold label; the pages slide sideways like a carousel.
/// </summary>
public class BottomNav : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public RectTransform icon;
        public Image glow;
        public TMP_Text label;
    }

    [SerializeField] Tab[] tabs;
    [SerializeField] RectTransform[] pages;
    [SerializeField] int startTab = 2;
    [SerializeField] AudioSource clickSound;

    static readonly Color Gold = new Color(1f, 0.9f, 0.4f);
    int current = -1;

    public event Action<int> Changed;
    /// <summary>The tab that is already open was tapped again.</summary>
    public event Action<int> Reselected;
    public int Current => current;

    void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int idx = i;
            tabs[i].button.onClick.AddListener(() => Select(idx, true));
        }
    }

    void OnEnable() { Select(startTab, false); }

    public void Select(int index, bool animate)
    {
        if (index == current && animate) { Reselected?.Invoke(index); return; }
        int prev = current;
        current = index;
        float width = ((RectTransform)pages[0].parent).rect.width;

        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == index;
            var t = tabs[i];
            if (Application.isPlaying) { t.icon.DOKill(); t.glow.DOKill(); }
            Vector3 scale = Vector3.one * (on ? 1.3f : 1f);
            Vector2 pos = new Vector2(0, on ? 58f : 20f);
            float glowA = on ? 0.55f : 0f;
            if (animate)
            {
                t.icon.DOScale(scale, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                t.icon.DOAnchorPos(pos, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                t.glow.DOFade(glowA, 0.25f).SetUpdate(true).SetLink(gameObject);
            }
            else
            {
                t.icon.localScale = scale; t.icon.anchoredPosition = pos;
                var c = t.glow.color; c.a = glowA; t.glow.color = c;
            }
            t.label.color = on ? Gold : Color.white;
        }

        for (int i = 0; i < pages.Length; i++)
        {
            if (Application.isPlaying) pages[i].DOKill();
            pages[i].anchoredPosition = new Vector2(0, pages[i].anchoredPosition.y);
            bool show = i == index || (animate && i == prev);
            pages[i].gameObject.SetActive(show);
        }
        if (animate && prev >= 0 && prev != index)
        {
            float dir = index > prev ? 1f : -1f;
            var to = pages[index]; var from = pages[prev];
            to.anchoredPosition = new Vector2(dir * width, to.anchoredPosition.y);
            to.DOAnchorPosX(0, 0.28f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            from.DOAnchorPosX(-dir * width * 0.35f, 0.28f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => { from.gameObject.SetActive(false); from.anchoredPosition = new Vector2(0, from.anchoredPosition.y); });
            if (clickSound != null) clickSound.Play();
        }
        Changed?.Invoke(index);
    }
}

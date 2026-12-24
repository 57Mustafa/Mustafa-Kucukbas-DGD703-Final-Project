using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// A dimmed full-screen overlay with a centered ornate card. Content goes into Card.
    /// Opening (DOTween): the dim fades in while the card springs up from below (OutBack);
    /// closing is faster: the card shrinks and fades out.
    /// </summary>
    public class Popup
    {
        public readonly GameObject Root;
        public readonly RectTransform Card;
        readonly CanvasGroup group;
        bool closing;

        /// <summary>A tap on the dark area around the card closes it. Off for cards that need an answer (win, lose, gifts).</summary>
        public bool TapOutsideCloses;
        Sequence anim;

        public bool IsOpen { get { return Root != null && Root.activeSelf && !closing; } }
        public event Action Shown, Hidden;

        const float DimAlpha = 0.8f, OpenTime = 0.42f, CloseTime = 0.16f;

        public Popup(string name, Vector2 size)
        {
            var root = Ui.Stretch(name, Ui.Canvas.transform);
            Root = root.gameObject;
            var dim = Root.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.02f, 0.16f, DimAlpha);
            group = Root.AddComponent<CanvasGroup>();
            Root.AddComponent<TapCatcher>().OnTap = () => { if (TapOutsideCloses) Hide(); };
            var card = Ui.Img(root, "Card", Art.Panel ?? Util.Rounded(), Art.Panel != null ? Color.white : Ui.Purple,
                Ui.C, Vector2.zero, size, true);
            card.raycastTarget = true;        // swallow taps so the screen behind is not clickable
            Card = card.rectTransform;
            // soft light behind the card so it lifts off the dimmed screen
            var halo = Ui.Img(root, "Halo", Util.Glow(), new Color(0.75f, 0.55f, 1f, 0.35f), Ui.C, Vector2.zero, size * 1.5f);
            halo.transform.SetAsFirstSibling();
            Root.SetActive(false);
        }

        public void Show()
        {
            closing = false;
            anim?.Kill();
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
            group.blocksRaycasts = true;
            if (Sfx.I != null) Sfx.I.Play(Sfx.I.open, 1f, 0.7f);

            group.alpha = 0f;
            Card.localScale = Vector3.one * 0.72f;
            Card.anchoredPosition = new Vector2(0f, -160f);
            anim = DOTween.Sequence().SetUpdate(true).SetLink(Root)
                .Join(group.DOFade(1f, OpenTime * 0.3f))
                .Join(Card.DOScale(1f, OpenTime).SetEase(Ease.OutBack))
                .Join(Card.DOAnchorPosY(0f, OpenTime).SetEase(Ease.OutBack));
            Shown?.Invoke();
        }

        public void Hide()
        {
            if (Root == null || !Root.activeSelf || closing) return;
            closing = true;
            group.blocksRaycasts = false;
            if (Sfx.I != null) Sfx.I.Play(Sfx.I.close, 1f, 0.6f);
            anim?.Kill();
            anim = DOTween.Sequence().SetUpdate(true).SetLink(Root)
                .Join(group.DOFade(0f, CloseTime))
                .Join(Card.DOScale(0.86f, CloseTime).SetEase(Ease.InQuad))
                .OnComplete(Finish);
            Hidden?.Invoke();
        }

        void Finish()
        {
            closing = false;
            Root.SetActive(false);
            group.alpha = 1f;
            Card.localScale = Vector3.one;
        }
    }
}

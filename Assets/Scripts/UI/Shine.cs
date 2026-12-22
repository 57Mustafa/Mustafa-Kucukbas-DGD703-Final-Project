using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>A diagonal light streak that sweeps across a call-to-action button every few seconds.</summary>
    public class Shine : MonoBehaviour
    {
        RectTransform streak, self;
        Image img;
        float next;

        void Start()
        {
            self = (RectTransform)transform;
            gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(24, 24);
            var go = new GameObject("Shine", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            go.transform.SetSiblingIndex(0);
            img = go.AddComponent<Image>();
            img.sprite = Util.Glow(); img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            streak = (RectTransform)go.transform;
            streak.anchorMin = streak.anchorMax = new Vector2(0.5f, 0.5f);
            streak.localRotation = Quaternion.Euler(0, 0, -22f);
            next = Time.unscaledTime + UnityEngine.Random.Range(0.8f, 2f);
        }

        void Update()
        {
            if (streak == null) return;
            float h = self.rect.height, w = self.rect.width;
            streak.sizeDelta = new Vector2(h * 0.55f, h * 2.2f);
            float t = Time.unscaledTime - next;
            const float dur = 0.65f;
            if (t < 0f) { img.color = new Color(1f, 1f, 1f, 0f); return; }
            if (t > dur) { next = Time.unscaledTime + 2.8f; return; }
            float k = t / dur;
            streak.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.65f, w * 0.65f, k), 0);
            img.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(k * Mathf.PI));
            streak.SetAsLastSibling();
        }
    }
}

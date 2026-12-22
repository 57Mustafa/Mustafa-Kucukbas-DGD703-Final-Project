using UnityEngine;
using UnityEngine.EventSystems;

namespace ScrollMatching
{
    /// <summary>Squash-on-press + optional idle pulse for any UI element.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool pulse;
        float cur = 1f, target = 1f, seed;
        void Awake() { seed = UnityEngine.Random.value * 6f; }
        public void OnPointerDown(PointerEventData e) { target = 0.9f; }
        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void Update()
        {
            cur = Mathf.Lerp(cur, target, Time.unscaledDeltaTime * 18f);
            float p = pulse ? 1f + Mathf.Sin(Time.unscaledTime * 3f + seed) * 0.035f : 1f;
            transform.localScale = Vector3.one * cur * p;
        }
    }
}

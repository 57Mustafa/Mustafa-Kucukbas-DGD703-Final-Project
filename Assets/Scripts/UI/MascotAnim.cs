using UnityEngine;

namespace ScrollMatching
{
    /// <summary>Idle life for the mascot: mood 0 happy bob, 1 cheering jumps, 2 sad droop.</summary>
    public class MascotAnim : MonoBehaviour
    {
        public int mood;
        RectTransform rt;
        Vector2 basePos;
        float seed;

        void Start() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; seed = UnityEngine.Random.value * 6f; }

        void Update()
        {
            if (rt == null) return;
            float t = Time.unscaledTime + seed, y, rot, sc;
            if (mood == 1) { y = Mathf.Abs(Mathf.Sin(t * 4.5f)) * 24f; rot = Mathf.Sin(t * 4.5f) * 5f; sc = 1f + Mathf.Abs(Mathf.Sin(t * 4.5f)) * 0.03f; }
            else if (mood == 2) { y = Mathf.Sin(t * 1.2f) * 3f - 6f; rot = -7f + Mathf.Sin(t) * 2f; sc = 0.96f; }
            else { y = Mathf.Sin(t * 3f) * 8f; rot = Mathf.Sin(t * 1.6f) * 4f; sc = 1f + Mathf.Sin(t * 3f) * 0.02f; }
            rt.anchoredPosition = basePos + new Vector2(0, y);
            rt.localRotation = Quaternion.Euler(0, 0, rot);
            rt.localScale = Vector3.one * sc;
        }
    }
}

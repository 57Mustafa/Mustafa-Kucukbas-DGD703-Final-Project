using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// Opens another scene behind a short dark purple fade, so the screen never jumps from one scene to the next.
    /// The music fades out with it. Taps are blocked until the new scene is visible.
    /// </summary>
    public static class SceneFader
    {
        const float OutTime = 0.2f, InTime = 0.3f;
        static CanvasGroup group;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { group = null; busy = false; }

        public static void Go(string scene)
        {
            if (busy) return;
            busy = true;
            if (group == null) Build();
            group.DOKill();
            group.blocksRaycasts = true;
            MusicPlayer.FadeOut(OutTime);
            group.DOFade(1f, OutTime).SetUpdate(true).OnComplete(() =>
            {
                SceneManager.sceneLoaded += OnLoaded;
                SceneManager.LoadScene(scene);
            });
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnLoaded;
            busy = false;
            group.DOFade(0f, InTime).SetDelay(0.05f).SetUpdate(true).OnComplete(() => group.blocksRaycasts = false);
        }

        static void Build()
        {
            var go = new GameObject("SceneFader", typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            Object.DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var img = new GameObject("Dark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.color = new Color(0.13f, 0.06f, 0.29f);
            var rt = img.rectTransform;
            rt.SetParent(go.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The game is designed for a portrait phone screen (9:16). On a wider window (a 16:9 monitor, the editor)
/// it keeps a centered 9:16 play area and fills the sides with a dark backdrop, instead of stretching.
/// It starts by itself in every scene: it sets the camera rectangle and puts the UI canvases into that rectangle.
/// </summary>
public class PortraitViewport : MonoBehaviour
{
    const float TargetAspect = 9f / 16f;
    static readonly Color BackdropColor = new Color(0.07f, 0.04f, 0.14f);

    Camera backdrop;
    int lastWidth, lastHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("PortraitViewport");
        DontDestroyOnLoad(go);
        var pv = go.AddComponent<PortraitViewport>();
        pv.MakeBackdrop();
        SceneManager.sceneLoaded += (scene, mode) => pv.Apply();
        pv.Apply();
    }

    void MakeBackdrop()
    {
        // a camera that only clears the whole screen, drawn first, so the bars at the sides are never garbage
        var go = new GameObject("BackdropCamera");
        go.transform.SetParent(transform);
        backdrop = go.AddComponent<Camera>();
        backdrop.clearFlags = CameraClearFlags.SolidColor;
        backdrop.backgroundColor = BackdropColor;
        backdrop.cullingMask = 0;
        backdrop.depth = -100;
    }

    void Apply()
    {
        var cam = Camera.main;
        if (cam == null) return;
        lastWidth = Screen.width; lastHeight = Screen.height;

        float aspect = (float)Screen.width / Screen.height;
        float width = aspect > TargetAspect ? TargetAspect / aspect : 1f;
        cam.rect = new Rect((1f - width) * 0.5f, 0f, width, 1f);

        // Overlay canvases ignore the camera rectangle, so render them through the camera instead
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 500;   // above the board sprites and effects
        }
    }

    void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight) Apply();
    }
}

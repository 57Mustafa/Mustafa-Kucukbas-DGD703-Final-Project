using UnityEngine;

/// <summary>
/// Sizes the background picture for any screen shape:
/// - Phones / tablets: the picture fills the whole screen (like "Envelope Parent"), zooming in at most maxZoom.
/// - Wider screens: zooming more would crop and blur the picture, so it is shown whole instead
///   (height fills the screen, no zoom) and the themed side fill shows on the left and right.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class BackgroundFitter : MonoBehaviour
{
    [Tooltip("Width / height of the picture (832 / 1472).")]
    [SerializeField] float aspectRatio = 832f / 1472f;
    [Tooltip("Largest zoom used to fill the screen. 1.4 still fills an iPad (3:4); wider screens show the whole picture instead.")]
    [SerializeField] float maxZoom = 1.4f;

    void OnEnable() => Fit();
    void Update() => Fit();
    void OnRectTransformDimensionsChange() => Fit();

    public void Fit()
    {
        var rt = (RectTransform)transform;
        var parent = rt.parent as RectTransform;
        if (parent == null) return;

        Vector2 area = parent.rect.size;
        float baseWidth = area.y * aspectRatio;      // size where the height exactly fills the screen
        float fillZoom = area.x / baseWidth;         // zoom needed to also fill the width
        float zoom = fillZoom <= 1f ? 1f             // narrow phone: height fills, sides are cropped a little
                   : fillZoom <= maxZoom ? fillZoom  // tablet: zoom a little to fill the screen
                   : 1f;                             // wide screen: show the whole picture, side fill does the rest
        Vector2 size = new Vector2(baseWidth * zoom, area.y * zoom);
        if (rt.sizeDelta != size) rt.sizeDelta = size;
    }
}

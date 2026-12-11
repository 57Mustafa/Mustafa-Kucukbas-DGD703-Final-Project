using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>The 2D scene behind the UI: background, board panel + mask, column separators, drifting bubbles.</summary>
    public class WorldView
    {
        readonly Camera cam;
        readonly SpriteRenderer bg, panel, dangerLine, frame, frameShade;
        readonly SpriteMask mask;
        readonly List<SpriteRenderer> separators = new List<SpriteRenderer>();
        readonly List<Transform> bubbles = new List<Transform>();

        /// <summary>Accent colour of the board frame per 20-level region (candy, berry, crystal, sugar, grape, citrus, star, frost, falls, castle).</summary>
        static readonly Color[] RegionTheme =
        {
            new Color(1f, 0.82f, 0.35f), new Color(1f, 0.55f, 0.6f), new Color(0.55f, 0.82f, 1f), new Color(1f, 0.85f, 0.4f),
            new Color(0.8f, 0.6f, 1f), new Color(0.5f, 0.95f, 0.88f), new Color(1f, 0.9f, 0.5f), new Color(0.8f, 0.95f, 1f),
            new Color(0.6f, 1f, 0.7f), new Color(1f, 0.85f, 0.4f)
        };
        Color laneTint = new Color(0.36f, 0.25f, 0.68f, 0.55f);

        public WorldView(Camera cam)
        {
            this.cam = cam;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.1f, 0.35f);
            cam.transform.position = new Vector3(0, 0, -10);

            var bgSprite = Art.Get("bg");
            bg = new GameObject("BG").AddComponent<SpriteRenderer>();
            bg.sprite = bgSprite; bg.sortingOrder = -100; bg.enabled = bgSprite != null;

            panel = new GameObject("BoardPanel").AddComponent<SpriteRenderer>();
            panel.sprite = Util.Rounded(); panel.drawMode = SpriteDrawMode.Sliced;
            panel.color = new Color(0.09f, 0.04f, 0.24f, 0.86f); panel.sortingOrder = -50;
            frame = new GameObject("BoardFrame").AddComponent<SpriteRenderer>();
            frame.sprite = Util.RoundedOutline(); frame.drawMode = SpriteDrawMode.Sliced;
            frame.color = new Color(1f, 0.82f, 0.35f, 1f); frame.sortingOrder = -48;
            frameShade = new GameObject("BoardFrameShade").AddComponent<SpriteRenderer>();
            frameShade.sprite = Util.RoundedOutline(); frameShade.drawMode = SpriteDrawMode.Sliced;
            frameShade.color = new Color(0.15f, 0.05f, 0.3f, 0.9f); frameShade.sortingOrder = -49;

            mask = new GameObject("BoardMask").AddComponent<SpriteMask>();
            mask.sprite = Util.Square();

            dangerLine = new GameObject("DangerLine").AddComponent<SpriteRenderer>();
            dangerLine.sprite = Util.Square(); dangerLine.sortingOrder = 11;
            dangerLine.color = new Color(1f, 1f, 1f, 0.25f);

            for (int i = 0; i < 18; i++)
            {
                var b = new GameObject("Bubble").AddComponent<SpriteRenderer>();
                b.sprite = Art.Dot; b.sortingOrder = -90;
                float sc = Random.Range(0.3f, 1.2f);
                b.transform.localScale = Vector3.one * sc;
                b.color = new Color(1f, 1f, 1f, Random.Range(0.06f, 0.2f));
                b.transform.position = new Vector3(Random.Range(-4f, 4f), Random.Range(-8f, 8f), 0);
                bubbles.Add(b.transform);
            }
        }

        /// <summary>Sizes the camera and builds the board between the safe-area bottom and the HUD.</summary>
        public void Layout(Board board, LevelDefinition def, RectTransform hudBottom, float uiScale)
        {
            int cols = def.columns;
            float aspect = cam.aspect;
            float size = Mathf.Max((cols + 0.8f) / (2f * aspect), 6.3f);
            cam.orthographicSize = size;

            Rect sa = Screen.safeArea;
            float vb = sa.yMin / Screen.height + 0.04f;      // small margin at the bottom
            float vt = sa.yMax / Screen.height - 0.2f;
            if (hudBottom != null)
            {
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                hudBottom.GetWorldCorners(corners);
                // the canvas is rendered through a camera, so turn the world corner into a screen pixel first
                var canvas = hudBottom.GetComponentInParent<Canvas>().rootCanvas;
                var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                float cornerY = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]).y;
                vt = Mathf.Min(vt, (cornerY - 30f * uiScale) / Screen.height);
            }
            vt = Mathf.Max(vt, vb + 0.3f);
            float bottom = (2f * vb - 1f) * size;
            float top = (2f * vt - 1f) * size;
            // each region gets its own backdrop and frame colour
            int region = Mathf.Clamp((def.number - 1) / 20, 0, RegionTheme.Length - 1);
            var theme = RegionTheme[region];
            var regionBg = Art.Get("bg_r" + region);
            if (regionBg != null) { bg.sprite = regionBg; bg.enabled = true; }
            frame.color = theme;
            panel.color = Color.Lerp(new Color(0.09f, 0.04f, 0.24f, 0.86f), new Color(theme.r * 0.3f, theme.g * 0.3f, theme.b * 0.3f, 0.86f), 0.3f);
            laneTint = new Color(theme.r * 0.55f, theme.g * 0.45f, theme.b * 0.75f, 0.55f);
            board.Build(def, bottom, top);

            float h = top - bottom, w = cols + 0.25f;
            panel.size = new Vector2(w + 0.2f, h + 0.3f);
            frame.size = new Vector2(w + 0.38f, h + 0.48f);
            frame.transform.position = new Vector3(0, (top + bottom) / 2f, 0);
            frameShade.size = new Vector2(w + 0.52f, h + 0.62f);
            frameShade.transform.position = new Vector3(0, (top + bottom) / 2f - 0.06f, 0);
            panel.transform.position = new Vector3(0, (top + bottom) / 2f, 0);
            mask.transform.position = new Vector3(0, (top + bottom) / 2f, 0);
            mask.transform.localScale = new Vector3(w, h, 1);
            dangerLine.transform.position = new Vector3(0, bottom + 0.05f, 0);
            dangerLine.transform.localScale = new Vector3(w, 0.06f, 1);

            foreach (var s in separators) Object.Destroy(s.gameObject);
            separators.Clear();
            // one rounded lane per column, alternating shades, so every scrolling column reads as its own track
            for (int i = 0; i < cols; i++)
            {
                var lane = new GameObject("Lane").AddComponent<SpriteRenderer>();
                lane.sprite = Util.Rounded(); lane.drawMode = SpriteDrawMode.Sliced; lane.sortingOrder = -45;
                lane.color = i % 2 == 0 ? Color.Lerp(new Color(0.36f, 0.25f, 0.68f, 0.55f), laneTint, 0.3f) : Color.Lerp(new Color(0.27f, 0.18f, 0.55f, 0.55f), laneTint, 0.15f);
                lane.size = new Vector2(0.94f, h - 0.08f);
                lane.transform.position = new Vector3(board.Left + i, (top + bottom) / 2f, 0);
                separators.Add(lane);
                // soft light along the top of each lane
                var shine = new GameObject("LaneShine").AddComponent<SpriteRenderer>();
                shine.sprite = Util.Glow(); shine.sortingOrder = -44;
                shine.color = new Color(1f, 1f, 1f, 0.07f);
                shine.transform.position = new Vector3(board.Left + i, top - 0.6f, 0);
                shine.transform.localScale = new Vector3(0.9f, 1.6f, 1);
                separators.Add(shine);
            }
            if (bg.sprite != null)
            {
                float bh = 2f * size, bw = bh * aspect;
                float k = Mathf.Max(bh / (bg.sprite.rect.height / 100f), bw / (bg.sprite.rect.width / 100f));
                bg.transform.localScale = Vector3.one * k;
            }
        }

        /// <summary>The board frame, panel and lanes fade in and grow with a little bounce when a level starts (DOTween).</summary>
        public void PlayIntro()
        {
            var rs = new List<SpriteRenderer> { panel, frame, frameShade };
            rs.AddRange(separators);
            foreach (var r in rs)
            {
                if (r == null) continue;
                Color c = r.color; Vector3 sc = r.transform.localScale;
                r.DOKill(); r.transform.DOKill();
                r.color = new Color(c.r, c.g, c.b, 0f);
                r.transform.localScale = sc * 0.93f;
                r.DOColor(c, 0.4f).SetUpdate(true);
                r.transform.DOScale(sc, 0.5f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        public void Tick()
        {
            foreach (var b in bubbles)
            {
                b.position += Vector3.up * (0.15f + b.localScale.x * 0.3f) * Time.deltaTime;
                b.position += Vector3.right * Mathf.Sin(Time.time * 0.5f + b.localScale.x * 9f) * 0.2f * Time.deltaTime;
                if (b.position.y > cam.orthographicSize + 2) b.position = new Vector3(Random.Range(-4f, 4f), -cam.orthographicSize - 2, 0);
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Scrollable candy road with one node per level (bottom = level 1). Tapping an unlocked node opens the level popup.</summary>
    public class MapView
    {
        public Action<int> OnLevelTap;

        const int Total = 200;
        const float Spacing = 200f, Pad = 280f, TileH = 1500f;

        readonly RectTransform page;
        readonly ScrollRect scroll;
        readonly RectTransform content;
        readonly float height;
        readonly Image[] inner = new Image[Total + 1];
        readonly Text[] num = new Text[Total + 1];
        readonly GameObject[] lockIcon = new GameObject[Total + 1];
        readonly Image[][] starIcons = new Image[Total + 1][];
        readonly RectTransform[] nodeRt = new RectTransform[Total + 1];
        readonly Vector2[] nodePos = new Vector2[Total + 1];
        RectTransform marker;
        RectTransform markerInner;
        int lastLevel = -1;

        static float NodeX(int i) { return Mathf.Sin(i * 0.72f) * 300f; }

        public MapView(RectTransform page)
        {
            this.page = page;
            height = Total * Spacing + Pad * 2f;
            content = Ui.Scroll(page, "MapScroll", Vector2.zero, Vector2.zero, height, out scroll);
            // The map is large and static: give it its own canvas so animations elsewhere do not re-batch it.
            content.gameObject.AddComponent<Canvas>();
            content.gameObject.AddComponent<GraphicRaycaster>();

            BuildBackground();
            BuildRegions();
            BuildPath();
            BuildNodes();
            BuildMarker();
            Refresh();
        }

        float Y(int level) { return Pad + (level - 1) * Spacing; }                 // from content bottom
        float TopY(int level) { return -(height - Y(level)); }                    // anchored to content top

        /// <summary>One painted picture per region (20 levels). Each picture's bottom edge fades out over the region below.</summary>
        bool BuildRegionBackgrounds()
        {
            if (Art.Get("UI_Region_0") == null) return false;
            const float overlap = 420f;
            for (int r = 0; r * 20 < Total; r++)
            {
                int first = r * 20 + 1, last = Mathf.Min(Total, first + 19);
                float yTop = TopY(last) + Spacing * 0.5f, yBottom = TopY(first) - Spacing * 0.5f;
                if (r == 0) yBottom -= Pad;
                else yBottom -= overlap;
                if (last == Total) yTop += Pad;
                var spr = Art.Get("UI_Region_" + (r % 10)) ?? Art.Get("UI_Region_0");
                var img = Ui.Img(content, "RegionBg" + r, spr, Color.white, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, yTop); rt.sizeDelta = new Vector2(0, yTop - yBottom);
            }
            return true;
        }

        void BuildBackground()
        {
            if (BuildRegionBackgrounds()) return;
            var bg = Art.Get("map_bg");
            int tiles = Mathf.CeilToInt(height / TileH) + 1;
            for (int i = 0; i < tiles; i++)
            {
                var img = Ui.Img(content, "Tile" + i, bg, bg != null ? Color.white : new Color(0.55f, 0.35f, 0.85f),
                    new Vector2(0.5f, 1f), new Vector2(0, -i * TileH), new Vector2(0, TileH));
                var r = img.rectTransform;
                r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(0, TileH);
                r.anchoredPosition = new Vector2(0, -i * TileH - TileH / 2f);
                if (bg != null && i % 2 == 1) r.localScale = new Vector3(1, -1, 1);   // mirrored tiles join seamlessly
            }
        }

        static readonly string[] RegionNames =
        {
            "Candy Meadow", "Berry Woods", "Crystal Caves", "Sugar Dunes", "Grape Valley",
            "Citrus Coast", "Star Peaks", "Frosty Fields", "Rainbow Falls", "Royal Castle"
        };
        static readonly Color[] RegionTints =
        {
            new Color(1f, 0.6f, 0.85f, 0.18f), new Color(1f, 0.35f, 0.4f, 0.18f), new Color(0.35f, 0.65f, 1f, 0.2f),
            new Color(1f, 0.8f, 0.35f, 0.2f), new Color(0.65f, 0.35f, 1f, 0.2f), new Color(1f, 0.6f, 0.2f, 0.18f),
            new Color(1f, 0.95f, 0.4f, 0.18f), new Color(0.6f, 0.95f, 1f, 0.22f), new Color(0.5f, 1f, 0.6f, 0.18f),
            new Color(1f, 0.85f, 0.3f, 0.22f)
        };

        /// <summary>Every 20 levels is a named region with its own colour wash and a banner at its start.</summary>
        void BuildRegions()
        {
            for (int r = 0; r * 20 < Total; r++)
            {
                int first = r * 20 + 1, last = Mathf.Min(Total, first + 19);
                float yTop = TopY(last) + Spacing * 0.5f, yBottom = TopY(first) - Spacing * 0.5f;
                if (r == 0) yBottom -= Pad;
                if (last == Total) yTop += Pad;
                var wash = Ui.Img(content, "Region" + r, Util.Square(), Art.Get("UI_Region_0") != null ? new Color(0, 0, 0, 0) : RegionTints[r % RegionTints.Length], new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
                var rt = wash.rectTransform;
                rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, yTop); rt.sizeDelta = new Vector2(0, yTop - yBottom);
                // sign in the gap where the region starts, on the side away from the road so it never covers it
                float roadX = r == 0 ? NodeX(1) : (NodeX(first - 1) + NodeX(first)) / 2f;
                float signY = r == 0 ? TopY(1) - 170f : (TopY(first - 1) + TopY(first)) / 2f;
                float signX = Mathf.Clamp(roadX > 0 ? roadX - 370f : roadX + 370f, -290f, 290f);
                var banner = Ui.Img(content, "RegionBanner" + r, Art.BtnBlue ?? Util.Rounded(), Art.BtnBlue != null ? Color.white : Ui.Blue,
                    new Vector2(0.5f, 1f), new Vector2(signX, signY), new Vector2(470, 100), true);
                banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                int ri = r;
                var lbl = Ui.Label(banner.transform, "", 40, Color.white, Ui.C, new Vector2(0, 8), new Vector2(440, 76));
                Ui.Bind(() => lbl.text = Loc.T(RegionNames[ri % RegionNames.Length]));
            }
        }

        void BuildPath()
        {
            // a candy road: dark border segments first, then the light road on top, so joints stay seamless
            for (int pass = 0; pass < 2; pass++)
                for (int i = 1; i < Total; i++)
                {
                    Vector2 a = new Vector2(NodeX(i), TopY(i)), b = new Vector2(NodeX(i + 1), TopY(i + 1));
                    Vector2 d = b - a;
                    float len = d.magnitude + (pass == 0 ? 64f : 44f);
                    var seg = Ui.Img(content, "Road", Util.Rounded(), pass == 0 ? new Color(0.2f, 0.09f, 0.38f, 0.95f) : new Color(1f, 0.93f, 0.78f),
                        new Vector2(0.5f, 1f), (a + b) / 2f, new Vector2(len, pass == 0 ? 74f : 50f), true);
                    seg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    seg.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    if (pass == 1)
                    {
                        // little dashes down the middle of the road
                        var dash = Ui.Img(seg.transform, "Dash", Util.Rounded(), new Color(1f, 0.7f, 0.45f, 0.9f), Ui.C, Vector2.zero, new Vector2(len * 0.35f, 12f), true);
                        dash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    }
                }
        }

        void BuildNodes()
        {
            for (int i = 1; i <= Total; i++)
            {
                bool boss = LevelDatabase.Get(i).IsBoss;
                float size = boss ? 190f : 150f;
                nodePos[i] = new Vector2(NodeX(i), TopY(i));
                var outline = Ui.Img(content, "Node" + i, Util.Disc(), new Color(0, 0, 0, 0), new Vector2(0.5f, 1f), nodePos[i], new Vector2(size, size));
                outline.raycastTarget = true;
                outline.rectTransform.pivot = new Vector2(0.5f, 0.5f);     // position = node centre (matches the marker)
                nodeRt[i] = outline.rectTransform;
                int level = i;
                var b = outline.gameObject.AddComponent<Button>();
                b.targetGraphic = outline; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Tap(level));
                outline.gameObject.AddComponent<ButtonPunch>();
                inner[i] = Ui.Img(outline.transform, "In", Art.Get("UI_Node_Done") ?? Util.Disc(), Color.white, Ui.C, Vector2.zero, new Vector2(size, size));
                num[i] = Ui.Label(outline.transform, i.ToString(), boss ? 76 : 64, Color.white, Ui.C, new Vector2(0, 6), new Vector2(size, size * 0.6f));
                lockIcon[i] = Ui.Img(outline.transform, "Lock", Art.Get("UI_Icon_Lock") ?? Util.Disc(), Art.Get("UI_Icon_Lock") != null ? Color.white : new Color(0.2f, 0.12f, 0.35f), Ui.C, Vector2.zero, new Vector2(size * 0.55f, size * 0.55f)).gameObject;
                starIcons[i] = new Image[3];
                for (int s = 0; s < 3; s++)
                    starIcons[i][s] = Ui.Img(outline.transform, "S" + s, Art.Star, Color.white, Ui.C,
                        new Vector2((s - 1) * 46f, -size * 0.5f - 10f + (s == 1 ? 8f : 0f)), new Vector2(46, 46));
            }
        }

        void BuildMarker()
        {
            // a small animated layer on top of the static map (own canvas = cheap updates)
            var go = new GameObject("MarkerLayer", typeof(RectTransform));
            go.transform.SetParent(content, false);
            marker = (RectTransform)go.transform;
            marker.anchorMin = new Vector2(0.5f, 1f); marker.anchorMax = new Vector2(0.5f, 1f); marker.pivot = new Vector2(0.5f, 0.5f);
            marker.sizeDelta = new Vector2(10, 10);
            go.AddComponent<Canvas>();
            var ring = Ui.Img(marker, "Ring", Util.Ring(), new Color(1f, 0.95f, 0.5f, 0.9f), Ui.C, Vector2.zero, new Vector2(260, 260));
            BuildPin();
        }

        int pinAvatar = -1;

        /// <summary>Your avatar in a map pin floats above the level you are on (like the other players' pins in big map games).</summary>
        void BuildPin()
        {
            if (markerInner != null && pinAvatar == SaveSystem.Data.avatar) return;
            if (markerInner != null) UnityEngine.Object.Destroy(markerInner.gameObject);
            pinAvatar = SaveSystem.Data.avatar;
            var holder = new GameObject("Pin", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(marker, false);
            Ui.Place(holder, Ui.C, new Vector2(0, 150), new Vector2(150, 170));
            var tip = Ui.Img(holder, "Tip", Util.Square(), new Color(0.13f, 0.05f, 0.29f), Ui.C, new Vector2(0, -62), new Vector2(46, 46));
            tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            var tipIn = Ui.Img(tip.transform, "In", Util.Square(), new Color(1f, 0.8f, 0.3f), Ui.C, new Vector2(-3, 3), new Vector2(30, 30));
            Ui.Avatar(holder, pinAvatar, Ui.C, new Vector2(0, 8), 140);
            markerInner = holder;
        }

        void Tap(int level)
        {
            if (level <= SaveSystem.Data.level)
            {
                Sfx.I.Play(Sfx.I.click);
                OnLevelTap?.Invoke(level);
            }
            else
            {
                Sfx.I.Play(Sfx.I.leak, 1.3f, 0.4f);
                Haptic.Light();
                Ui.Run(Ui.Punch(nodeRt[level], 0.12f));
                Ui.Toast(Loc.T("Locked! Finish the previous levels first."), new Color(1f, 0.6f, 0.5f));
            }
        }

        /// <summary>Re-colors every node from the save data.</summary>
        public void Refresh()
        {
            int cur = SaveSystem.Data.level;
            for (int i = 1; i <= Total; i++)
            {
                bool done = i < cur, current = i == cur, locked = i > cur;
                bool boss = LevelDatabase.Get(i).IsBoss;
                string spr = locked ? "UI_Node_Locked" : current ? "UI_Node_Current" : boss ? "UI_Node_Boss" : "UI_Node_Done";
                var sp = Art.Get(spr);
                if (sp != null) { inner[i].sprite = sp; inner[i].color = Color.white; }
                else inner[i].color = locked ? new Color(0.5f, 0.45f, 0.6f) : current ? new Color(0.3f, 0.85f, 0.4f) : boss ? new Color(1f, 0.55f, 0.3f) : new Color(1f, 0.78f, 0.25f);
                num[i].gameObject.SetActive(!locked);
                lockIcon[i].SetActive(locked);
                int st = SaveSystem.Data.StarsFor(i);
                for (int s = 0; s < 3; s++)
                {
                    starIcons[i][s].gameObject.SetActive(done);
                    starIcons[i][s].color = s < st ? Color.white : new Color(0.2f, 0.12f, 0.35f, 0.7f);
                }
            }
            marker.anchoredPosition = nodePos[Mathf.Clamp(cur, 1, Total)];
            BuildPin();
        }

        public void Tick()
        {
            if (marker == null) return;
            float t = Time.unscaledTime;
            markerInner.anchoredPosition = new Vector2(0, 150 + Mathf.Sin(t * 3f) * 14f);
            markerInner.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 6f);
            marker.GetChild(0).localScale = Vector3.one * (1f + Mathf.Sin(t * 4f) * 0.06f);
        }

        /// <summary>After a first-time win: the crown hops from the finished node to the newly unlocked one.</summary>
        public IEnumerator AnimateAdvance(int from, int to)
        {
            from = Mathf.Clamp(from, 1, Total); to = Mathf.Clamp(to, 1, Total);
            yield return CenterCo(to);
            Vector2 a = nodePos[from], b = nodePos[to];
            marker.anchoredPosition = a;
            // the unlocked node starts locked-looking, then pops open
            inner[to].sprite = Art.Get("UI_Node_Locked") ?? inner[to].sprite;
            num[to].gameObject.SetActive(false);
            lockIcon[to].SetActive(true);
            yield return new WaitForSecondsRealtime(0.25f);
            Sfx.I.Play(Sfx.I.whoosh, 1.3f, 0.6f);
            const float dur = 0.7f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float e = k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;
                marker.anchoredPosition = Vector2.Lerp(a, b, e) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 120f;
                yield return null;
            }
            marker.anchoredPosition = b;
            lockIcon[to].SetActive(false);
            num[to].gameObject.SetActive(true);
            inner[to].sprite = Art.Get("UI_Node_Current") ?? inner[to].sprite;
            Ui.Run(Ui.Punch(nodeRt[to], 0.35f));
            Ui.Run(Fx.PlayUi(nodeRt[to], "collect", new Color(1f, 0.9f, 0.4f), 320));
            Sfx.I.Play(Sfx.I.win, 1.5f, 0.6f);
            Haptic.Medium();
            yield return new WaitForSecondsRealtime(0.35f);
        }

        /// <summary>Scrolls so the current level sits in the middle of the view.</summary>
        public void CenterOn(int level)
        {
            Ui.Run(CenterCo(level));
        }

        IEnumerator CenterCo(int level)
        {
            yield return null;          // wait for layout so the viewport has its real size
            Canvas.ForceUpdateCanvases();
            float view = scroll.viewport.rect.height;
            // show the slice [s, s + view] (measured from the bottom of the map) with the current level slightly below the middle
            float sFromBottom = Mathf.Clamp(Y(Mathf.Clamp(level, 1, Total)) - view * 0.42f, 0f, Mathf.Max(0f, height - view));
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(0f, height - view - sFromBottom);
            lastLevel = level;
        }
    }
}

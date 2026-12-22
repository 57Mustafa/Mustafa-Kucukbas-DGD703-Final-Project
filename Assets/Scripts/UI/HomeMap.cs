using System.Collections;
using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The home screen map (from my game ScrollMatching): a scrollable road with one round node per level,
/// level 1 at the bottom. Finished levels show their stars, the next level glows and carries the player's
/// avatar, later levels are locked. Tapping an unlocked node starts that level. Built from code at runtime.
/// </summary>
public class HomeMap : MonoBehaviour
{
    [SerializeField] ScrollRect scroll;
    [SerializeField] RectTransform content;
    [SerializeField] MainMenuController menu;
    [SerializeField] TMP_FontAsset font;
    [SerializeField] Material fontMaterial;
    [SerializeField] Sprite nodeDone, nodeCurrent, nodeLocked, nodeBoss, lockIcon, starIcon, avatar;
    [SerializeField] Sprite[] regions;

    const float Spacing = 200f, Pad = 300f;
    const int RegionLevels = 20;

    int total;
    float height;
    Image[] nodeImg, lockImg;
    TMP_Text[] nodeNum;
    Image[][] stars;
    RectTransform[] nodeRt;
    RectTransform marker, pin;
    Image glow;
    bool built;

    static float NodeX(int i) => Mathf.Sin(i * 0.72f) * 300f;
    float TopY(int level) => -(height - (Pad + (level - 1) * Spacing));

    void OnEnable()
    {
        Rebuild();
        StartCoroutine(CenterNextFrame());
    }

    public void Rebuild()
    {
        if (SaveSystem.Data == null) SaveSystem.Load();
        if (!built) Build();
        Refresh();
    }

    void Build()
    {
        built = true;
        total = LevelDatabase.Count;
        height = total * Spacing + Pad * 2f;
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0, height);

        // painted region pictures, every 20 levels one (each fades out at its lower edge)
        for (int r = 0; r * RegionLevels < total; r++)
        {
            int first = r * RegionLevels + 1, last = Mathf.Min(total, first + RegionLevels - 1);
            float yTop = TopY(last) + Spacing * 0.5f, yBottom = TopY(first) - Spacing * 0.5f - (r == 0 ? Pad : 420f);
            if (last == total) yTop += Pad;
            var img = NewImage("Region" + r, content, regions[r % regions.Length], Color.white);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, yTop); rt.sizeDelta = new Vector2(0, yTop - yBottom);
            img.raycastTarget = false;
        }

        // candy road: dark border first, light road on top
        for (int pass = 0; pass < 2; pass++)
            for (int i = 1; i < total; i++)
            {
                Vector2 a = new Vector2(NodeX(i), TopY(i)), b = new Vector2(NodeX(i + 1), TopY(i + 1)), d = b - a;
                var seg = NewImage("Road", content, null, pass == 0 ? new Color(0.2f, 0.09f, 0.38f, 0.95f) : new Color(1f, 0.93f, 0.78f));
                var rt = seg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = (a + b) / 2f;
                rt.sizeDelta = new Vector2(d.magnitude + (pass == 0 ? 64f : 44f), pass == 0 ? 74f : 50f);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                seg.raycastTarget = false;
            }

        nodeImg = new Image[total + 1]; lockImg = new Image[total + 1]; nodeNum = new TMP_Text[total + 1];
        stars = new Image[total + 1][]; nodeRt = new RectTransform[total + 1];
        for (int i = 1; i <= total; i++)
        {
            bool boss = LevelDatabase.Get(i).IsBoss;
            float size = boss ? 190f : 150f;
            var img = NewImage("Level" + i, content, nodeDone, Color.white);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(NodeX(i), TopY(i)); rt.sizeDelta = new Vector2(size, size);
            int level = i;
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Tap(level));
            nodeImg[i] = img; nodeRt[i] = rt;
            nodeNum[i] = NewText("Number", rt, i.ToString(), boss ? 76 : 64, Color.white);
            nodeNum[i].rectTransform.anchoredPosition = new Vector2(0, 6);
            var lk = NewImage("Lock", rt, lockIcon, Color.white);
            lk.rectTransform.sizeDelta = new Vector2(size * 0.55f, size * 0.55f); lk.raycastTarget = false;
            lockImg[i] = lk;
            stars[i] = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                var st = NewImage("Star" + s, rt, starIcon, Color.white);
                st.rectTransform.sizeDelta = new Vector2(46, 46);
                st.rectTransform.anchoredPosition = new Vector2((s - 1) * 46f, -size * 0.5f - 6f + (s == 1 ? 8f : 0f));
                st.raycastTarget = false;
                stars[i][s] = st;
            }
        }

        // marker layer: soft glow under the next level and the player's avatar floating above it
        var mgo = new GameObject("Marker", typeof(RectTransform));
        marker = (RectTransform)mgo.transform; marker.SetParent(content, false);
        marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 1f); marker.sizeDelta = new Vector2(10, 10);
        glow = NewImage("Glow", marker, nodeCurrent, new Color(1f, 0.95f, 0.5f, 0.55f));
        glow.rectTransform.sizeDelta = new Vector2(190, 190); glow.raycastTarget = false;
        var pinImg = NewImage("Pin", marker, avatar, Color.white);
        pin = pinImg.rectTransform; pin.sizeDelta = new Vector2(125, 125); pin.anchoredPosition = new Vector2(0, 135);
        pinImg.raycastTarget = false;
        if (!Application.isPlaying) return;
        glow.rectTransform.DOScale(1.35f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        glow.DOFade(0.15f, 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        pin.DOAnchorPosY(155, 0.7f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
    }

    public void Refresh()
    {
        if (!built) return;
        int cur = Mathf.Clamp(SaveSystem.Data.level, 1, total);
        for (int i = 1; i <= total; i++)
        {
            bool locked = i > cur, current = i == cur, done = i < cur;
            bool boss = LevelDatabase.Get(i).IsBoss;
            nodeImg[i].sprite = locked ? nodeLocked : current ? nodeCurrent : boss ? nodeBoss : nodeDone;
            nodeNum[i].gameObject.SetActive(!locked);
            lockImg[i].gameObject.SetActive(locked);
            int st = SaveSystem.Data.StarsFor(i);
            for (int s = 0; s < 3; s++)
            {
                stars[i][s].gameObject.SetActive(done);
                stars[i][s].color = s < st ? Color.white : new Color(0.2f, 0.12f, 0.35f, 0.7f);
            }
        }
        marker.anchoredPosition = new Vector2(NodeX(cur), TopY(cur));
    }

    void Tap(int level)
    {
        if (level <= SaveSystem.Data.level) { menu.PlayLevel(level); return; }
        nodeRt[level].DOComplete();
        nodeRt[level].DOShakeAnchorPos(0.25f, new Vector2(14, 0), 20, 90, false, true).SetLink(gameObject);
    }

    IEnumerator CenterNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        CenterNow();
    }

    /// <summary>Scrolls so the current level sits a little below the middle of the view.</summary>
    public void CenterNow()
    {
        if (!built) return;
        int cur = Mathf.Clamp(SaveSystem.Data.level, 1, total);
        float view = scroll.viewport.rect.height;
        float fromBottom = Mathf.Clamp(Pad + (cur - 1) * Spacing - view * 0.42f, 0f, Mathf.Max(0f, height - view));
        scroll.StopMovement();
        content.anchoredPosition = new Vector2(0f, height - view - fromBottom);
    }

    Image NewImage(string n, Transform parent, Sprite s, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.sprite = s; img.color = c;
        return img;
    }

    TMP_Text NewText(string n, Transform parent, string text, float size, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font; if (fontMaterial != null) t.fontSharedMaterial = fontMaterial;
        t.text = text; t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return t;
    }
}

using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Splash screen (all DOTween, built with the classic animation rules: anticipation, squash and stretch,
/// follow through, overshoot, secondary action).
/// 1. A black card shows my name for a moment and fades away.
/// 2. The logo flies in from the right outside the screen, stretched, and hits an invisible wall in the middle:
///    squash, rebound, wobble, settle. A shock ring, dust, sparkles, a screen shake and a flash sell the hit.
/// 3. The logo grows a little, dips (anticipation) and slides up while the title pops in below it.
/// 4. The loading bar fills with "Loading..." under it, then bar and logo punch, the screen fades out
///    and the Main Menu opens.
/// </summary>
public class SplashLoader : MonoBehaviour
{
    [Header("Screen")]
    [SerializeField] CanvasGroup screen;
    [SerializeField] RectTransform background;

    [Header("Name card")]
    [SerializeField] CanvasGroup introCard;
    [SerializeField] CanvasGroup introTextGroup;
    [SerializeField] RectTransform introText;
    [SerializeField] RectTransform introLine;

    [Header("Logo and title")]
    [SerializeField] RectTransform logo;
    [SerializeField] Image logoImage;
    [SerializeField] RectTransform title;
    [SerializeField] CanvasGroup titleGroup;

    [Header("Loading")]
    [SerializeField] Image barFill;
    [SerializeField] RectTransform barRoot;
    [SerializeField] CanvasGroup barGroup;
    [SerializeField] TMP_Text loadingText;
    [SerializeField] float fillDuration = 1.5f;

    [Header("Hit flash and next scene")]
    [SerializeField] Image flash;
    [SerializeField] string nextScene = "MainMenu";

    // timeline (seconds)
    const float NameIn = 0.12f, NameHold = 0.52f, CardFade = 0.28f;
    const float FlyStart = 0.85f, FlyTime = 0.42f;
    const float Impact = FlyStart + FlyTime;

    const float GoldR = 1f, GoldG = 0.86f, GoldB = 0.45f;

    RectTransform logoFx, fxFront;
    Image glow, rays, shadow, trail;
    Sprite sprSoft, sprRing, sprStar, sprRays, sprStreak;
    AudioSource audioSrc;
    Vector2 logoFinal, barFinal, titleFinal;
    float shadowDrop = 18f;
    bool followLogo;

    IEnumerator Start()
    {
        BuildSprites();
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        BuildFx();

        logoFinal = logo.anchoredPosition;
        barFinal = barRoot.anchoredPosition;
        titleFinal = title.anchoredPosition;

        // start state
        introCard.alpha = 1f;
        introTextGroup.alpha = 0f;
        introText.localScale = Vector3.one * 0.92f;
        introLine.sizeDelta = new Vector2(0f, introLine.sizeDelta.y);
        flash.color = new Color(1f, 1f, 1f, 0f);
        background.localScale = Vector3.one * 1.14f;
        logo.anchoredPosition = new Vector2(900f, 0f);
        logo.localScale = new Vector3(1.4f, 0.74f, 1f);
        logoImage.color = Color.white;
        titleGroup.alpha = 0f;
        title.localScale = Vector3.zero;
        barGroup.alpha = 0f;
        barRoot.anchoredPosition = barFinal + Vector2.down * 50f;
        barFill.fillAmount = 0f;
        loadingText.text = "Loading";
        glow.color = Clear(glow.color); rays.color = Clear(rays.color);
        trail.color = Clear(trail.color);
        followLogo = true;
        UpdateLogoFx();

        // the first frames after a scene load are slow; wait them out so no animation time is skipped
        yield return null;
        yield return null;

        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        // 1. name on black, quick
        s.Insert(0f, introTextGroup.DOFade(1f, NameIn));
        s.Insert(0f, introText.DOScale(1f, NameIn + NameHold + 0.3f).SetEase(Ease.OutQuad));
        s.Insert(0.05f, introLine.DOSizeDelta(new Vector2(300f, introLine.sizeDelta.y), 0.4f).SetEase(Ease.OutExpo));
        s.Insert(NameIn + NameHold, introTextGroup.DOFade(0f, 0.16f));
        s.Insert(NameIn + NameHold + 0.06f, introCard.DOFade(0f, CardFade).SetEase(Ease.InQuad));
        s.Insert(NameIn + NameHold + 0.06f, background.DOScale(1f, 2.6f).SetEase(Ease.OutCubic));

        // 2. the flight: stretched, accelerating, with a speed trail
        s.InsertCallback(FlyStart - 0.04f, () => Play("SfxPlane", 0.7f, 1.25f));
        s.Insert(FlyStart, trail.DOFade(0.85f, 0.12f));
        s.Insert(FlyStart, logo.DOAnchorPosX(0f, FlyTime).SetEase(Ease.InQuad));

        // 3. the hit
        s.InsertCallback(Impact, OnImpact);
        float t = Impact;
        // squash against the wall (compress sideways, bulge up), then the rebound with overshoot and settle
        s.Insert(t, logo.DOScale(new Vector3(0.52f, 1.38f, 1f), 0.07f).SetEase(Ease.OutQuad));
        s.Insert(t, logo.DOAnchorPosX(34f, 0.07f).SetEase(Ease.OutQuad));
        t += 0.07f;
        s.Insert(t, logo.DOScale(new Vector3(1.24f, 0.82f, 1f), 0.12f).SetEase(Ease.OutQuad));
        s.Insert(t, logo.DOAnchorPosX(-16f, 0.12f).SetEase(Ease.OutQuad));
        s.Insert(t, logo.DOLocalRotate(new Vector3(0f, 0f, 6f), 0.12f).SetEase(Ease.OutQuad));
        t += 0.12f;
        s.Insert(t, logo.DOScale(new Vector3(0.93f, 1.09f, 1f), 0.12f).SetEase(Ease.InOutSine));
        s.Insert(t, logo.DOAnchorPosX(6f, 0.12f).SetEase(Ease.InOutSine));
        s.Insert(t, logo.DOLocalRotate(new Vector3(0f, 0f, -4f), 0.12f).SetEase(Ease.InOutSine));
        t += 0.12f;
        s.Insert(t, logo.DOScale(new Vector3(1.03f, 0.98f, 1f), 0.1f).SetEase(Ease.InOutSine));
        s.Insert(t, logo.DOAnchorPosX(0f, 0.1f).SetEase(Ease.InOutSine));
        s.Insert(t, logo.DOLocalRotate(new Vector3(0f, 0f, 1.5f), 0.1f).SetEase(Ease.InOutSine));
        t += 0.1f;
        s.Insert(t, logo.DOScale(Vector3.one, 0.14f).SetEase(Ease.OutSine));
        s.Insert(t, logo.DOLocalRotate(Vector3.zero, 0.14f).SetEase(Ease.OutSine));
        t += 0.14f;

        // 4. grows a little (slowly), dips (anticipation), then slides up
        float grow = t + 0.08f;
        s.Insert(grow, logo.DOScale(1.2f, 0.5f).SetEase(Ease.InOutSine));
        float dip = grow + 0.5f;
        s.Insert(dip, logo.DOAnchorPosY(-26f, 0.2f).SetEase(Ease.OutQuad));
        s.Insert(dip, logo.DOScale(new Vector3(1.26f, 1.12f, 1f), 0.2f).SetEase(Ease.OutQuad));
        float rise = dip + 0.2f;
        s.Insert(rise, logo.DOAnchorPosY(logoFinal.y, 0.85f).SetEase(Ease.InOutCubic));
        s.Insert(rise, logo.DOScale(new Vector3(1.06f, 1.14f, 1f), 0.3f).SetEase(Ease.OutQuad));   // stretches while it speeds up
        s.Insert(rise + 0.3f, logo.DOScale(1.1f, 0.6f).SetEase(Ease.OutBack));
        float landed = rise + 0.85f;
        s.InsertCallback(landed, StartLogoFloat);

        // 5. the title pops in below (squash and stretch)
        float pop = rise + 0.5f;
        s.InsertCallback(pop, () => Play("SfxPowerNew", 0.55f, 1.15f));
        s.Insert(pop, titleGroup.DOFade(1f, 0.12f));
        s.Insert(pop, title.DOScale(new Vector3(1.22f, 0.8f, 1f), 0.16f).SetEase(Ease.OutQuad));
        s.Insert(pop + 0.16f, title.DOScale(new Vector3(0.93f, 1.08f, 1f), 0.12f).SetEase(Ease.InOutSine));
        s.Insert(pop + 0.28f, title.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack));
        s.InsertCallback(pop + 0.44f, StartTitleBreathe);

        // 6. loading bar slides in and fills
        float bar = pop + 0.3f;
        s.Insert(bar, barGroup.DOFade(1f, 0.25f));
        s.Insert(bar, barRoot.DOAnchorPos(barFinal, 0.35f).SetEase(Ease.OutBack));
        float fill = bar + 0.3f;
        s.Insert(fill, barFill.DOFillAmount(1f, fillDuration).SetEase(Ease.InOutQuad)
            .OnUpdate(() => loadingText.text = "Loading" + Dots(barFill.fillAmount)));
        float full = fill + fillDuration;
        s.InsertCallback(full, () => { loadingText.text = "Loading..."; Play("SfxChime", 0.6f, 1f); });

        // 7. done: bar and logo punch, then fade out and open the Main Menu
        s.Insert(full, barRoot.DOPunchScale(Vector3.one * 0.1f, 0.35f, 8, 0.5f));
        s.Insert(full, logo.DOPunchScale(Vector3.one * 0.12f, 0.35f, 8, 0.5f));
        s.InsertCallback(full + 0.05f, () => Sparkle(logo.anchoredPosition, 8, 330f));
        s.Insert(full + 0.5f, screen.DOFade(0f, 0.4f));
        s.OnComplete(() => SceneManager.LoadScene(nextScene));
    }

    void LateUpdate()
    {
        if (followLogo) UpdateLogoFx();
    }

    static string Dots(float f) => new string('.', 1 + Mathf.FloorToInt(f * 9f) % 3);

    // ---------- the hit ----------

    void OnImpact()
    {
        Play("SfxThud", 1f, 0.9f);
        Play("SfxPop", 0.6f, 0.7f);

        // flash
        flash.color = new Color(1f, 1f, 1f, 0.55f);
        flash.DOFade(0f, 0.3f).SetUpdate(true).SetLink(gameObject);

        // the trail stays behind and fades
        trail.DOFade(0f, 0.18f).SetUpdate(true).SetLink(gameObject);

        // screen shake (background and logo), strong and short
        background.DOShakeAnchorPos(0.4f, new Vector2(26f, 18f), 34, 90f, false, true).SetUpdate(true).SetLink(gameObject);

        // shock rings
        Ring(0.55f, 1050f, 0.9f, Color.white);
        Ring(0.75f, 760f, 0.7f, new Color(GoldR, GoldG, GoldB, 1f));

        // glow and rays bloom behind the logo
        glow.transform.localScale = Vector3.one * 0.3f;
        glow.DOFade(0.85f, 0.25f).SetUpdate(true).SetLink(gameObject);
        glow.transform.DOScale(1.1f, 0.55f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        rays.DOFade(0.6f, 0.6f).SetUpdate(true).SetLink(gameObject);
        rays.transform.DOLocalRotate(new Vector3(0f, 0f, -360f), 38f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
        glow.transform.DOScale(1.2f, 1.6f).SetEase(Ease.InOutSine).SetDelay(0.6f)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);

        Dust(12);
        Sparkle(Vector2.zero, 16, 290f);
    }

    void Sparkle(Vector2 center, int count, float radius)
    {
        for (int i = 0; i < count; i++)
        {
            var img = NewImage("Sparkle", fxFront, sprStar, Vector2.one * Random.Range(46f, 96f),
                Color.Lerp(Color.white, new Color(GoldR, GoldG, GoldB, 1f), Random.value));
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = radius * Random.Range(0.55f, 1.15f);
            Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            img.rectTransform.anchoredPosition = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.5f;
            img.rectTransform.localScale = Vector3.zero;
            float delay = Random.Range(0f, 0.25f), life = Random.Range(0.55f, 0.95f);
            var sq = DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject).SetDelay(delay);
            sq.Join(img.rectTransform.DOAnchorPos(p, life).SetEase(Ease.OutCubic));
            sq.Join(img.rectTransform.DOScale(Random.Range(0.7f, 1.3f), life * 0.4f).SetEase(Ease.OutBack));
            sq.Join(img.rectTransform.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-120f, 120f)), life).SetEase(Ease.OutQuad));
            sq.Insert(life * 0.45f, img.rectTransform.DOScale(0f, life * 0.55f).SetEase(Ease.InQuad));
            sq.OnComplete(() => Destroy(img.gameObject));
        }
    }

    void Dust(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var img = NewImage("Dust", fxFront, sprSoft, Vector2.one * Random.Range(90f, 190f), new Color(1f, 0.92f, 0.95f, 0.55f));
            float a = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            img.rectTransform.anchoredPosition = dir * 110f;
            img.rectTransform.localScale = Vector3.one * 0.4f;
            float life = Random.Range(0.45f, 0.75f);
            var sq = DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject);
            sq.Join(img.rectTransform.DOAnchorPos(dir * Random.Range(330f, 520f), life).SetEase(Ease.OutCubic));
            sq.Join(img.rectTransform.DOScale(Random.Range(1.2f, 1.9f), life).SetEase(Ease.OutQuad));
            sq.Join(img.DOFade(0f, life).SetEase(Ease.InQuad));
            sq.OnComplete(() => Destroy(img.gameObject));
        }
    }

    void Ring(float life, float endSize, float alpha, Color c)
    {
        var img = NewImage("Ring", fxFront, sprRing, Vector2.one * 200f, new Color(c.r, c.g, c.b, alpha));
        img.rectTransform.anchoredPosition = Vector2.zero;
        var sq = DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject);
        sq.Join(img.rectTransform.DOSizeDelta(Vector2.one * endSize, life).SetEase(Ease.OutCubic));
        sq.Join(img.DOFade(0f, life).SetEase(Ease.InQuad));
        sq.OnComplete(() => Destroy(img.gameObject));
    }

    // ---------- idle loops once everything has landed ----------

    void StartLogoFloat()
    {
        // gentle float with a tiny sway, plus an occasional sparkle
        logo.DOAnchorPosY(logoFinal.y + 14f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        logo.DOLocalRotate(new Vector3(0f, 0f, 2.2f), 2.1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetLoops(-1)
            .AppendInterval(0.9f).AppendCallback(() => Sparkle(logo.anchoredPosition, 2, 250f));
    }

    void StartTitleBreathe()
    {
        title.DOScale(1.04f, 1.3f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
    }

    // ---------- fx objects ----------

    void BuildFx()
    {
        var canvasRt = (RectTransform)logo.parent;

        logoFx = NewRect("LogoFx", canvasRt);
        logoFx.SetSiblingIndex(logo.GetSiblingIndex());          // behind the logo
        rays = NewImage("Rays", logoFx, sprRays, Vector2.one * 1700f, new Color(GoldR, 0.95f, 0.7f, 0f));
        glow = NewImage("Glow", logoFx, sprSoft, Vector2.one * 980f, new Color(GoldR, 0.8f, 0.45f, 0f));
        shadow = NewImage("Shadow", canvasRt, logoImage.sprite, logo.sizeDelta, new Color(0.11f, 0.04f, 0.21f, 0.4f));
        shadow.preserveAspect = true;
        shadow.rectTransform.SetSiblingIndex(logo.GetSiblingIndex());
        trail = NewImage("Trail", canvasRt, sprStreak, new Vector2(900f, 170f), new Color(1f, 1f, 1f, 0f));
        trail.rectTransform.SetSiblingIndex(logo.GetSiblingIndex());

        fxFront = NewRect("FxFront", canvasRt);
        fxFront.SetSiblingIndex(introCard.transform.GetSiblingIndex());   // above the logo, under the name card and the flash
    }

    void UpdateLogoFx()
    {
        logoFx.anchoredPosition = logo.anchoredPosition;
        fxFront.anchoredPosition = Vector2.zero;
        shadow.rectTransform.anchoredPosition = logo.anchoredPosition + Vector2.down * shadowDrop * logo.localScale.y;
        shadow.rectTransform.localScale = logo.localScale;
        shadow.rectTransform.localRotation = logo.localRotation;
        trail.rectTransform.anchoredPosition = logo.anchoredPosition + new Vector2(logo.sizeDelta.x * 0.5f * logo.localScale.x + 430f, 0f);
        // the shadow only shows once the logo is on screen
        var sc = shadow.color; sc.a = 0.4f * logoImage.color.a; shadow.color = sc;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Vector2 size, Color color)
    {
        var rt = NewRect(name, parent);
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Color Clear(Color c) { c.a = 0f; return c; }

    void Play(string clip, float volume, float pitch)
    {
        var c = Resources.Load<AudioClip>("Audio/" + clip);
        if (c == null) return;
        audioSrc.pitch = pitch;
        audioSrc.PlayOneShot(c, volume);
    }

    // ---------- procedural sprites (no extra art files needed) ----------

    void BuildSprites()
    {
        sprSoft = MakeSprite(128, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 2f));
        sprRing = MakeSprite(256, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
            return k * k * (3f - 2f * k);
        });
        sprStar = MakeSprite(128, (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            float star = Mathf.Clamp01(1f - (Mathf.Pow(ax, 0.42f) + Mathf.Pow(ay, 0.42f)));
            float core = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) * 2.4f), 2f);
            return Mathf.Clamp01(star * 1.6f + core);
        });
        sprRays = MakeSprite(512, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x);
            float wedge = Mathf.SmoothStep(0.45f, 0.85f, 0.5f + 0.5f * Mathf.Cos(a * 12f));
            return wedge * Mathf.Pow(Mathf.Clamp01(1f - d), 1.3f) * Mathf.SmoothStep(0f, 0.12f, d);
        });
        sprStreak = MakeSprite(256, (x, y) =>
        {
            // x: -1 (far end, transparent) .. +1 (next to the logo, solid); y: soft edge top and bottom
            float along = Mathf.Pow(Mathf.Clamp01(1f - (x * 0.5f + 0.5f)), 1.6f);
            float across = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(y)), 1.5f);
            return along * across;
        });
    }

    /// <summary>Square white texture whose alpha comes from f(x, y), x and y in -1..1.</summary>
    static Sprite MakeSprite(int size, System.Func<float, float, float> f)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[size * size];
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(f(x, y)) * 255f);
                px[j * size + i] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>
    /// UI toolkit: builds the common widgets (labels, buttons, pills, scroll lists), owns the canvas,
    /// safe-area handling and localization of static texts. Screens and popups are plain classes that call into this.
    /// </summary>
    public static class Ui
    {
        public static Canvas Canvas;
        public static Fx Fx;
        public static CoroutineRunner Runner;
        public static RectTransform Root;                  // full-screen, under the canvas
        public static event Action Relocalized;

        public static readonly Color Gold = new Color(1f, 0.9f, 0.4f);
        public static readonly Color Ice = new Color(0.9f, 0.95f, 1f);
        public static readonly Color Purple = new Color(0.3f, 0.15f, 0.6f);
        public static readonly Color Green = new Color(0.3f, 0.85f, 0.4f);
        public static readonly Color Blue = new Color(0.3f, 0.6f, 1f);
        public static readonly Color Red = new Color(1f, 0.45f, 0.35f);

        static readonly List<RectTransform> safeRects = new List<RectTransform>();
        static Rect lastSafe;

        class LocEntry { public Text t; public string key; }
        static readonly List<LocEntry> locEntries = new List<LocEntry>();
        static readonly List<Action> refreshers = new List<Action>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            lastToast = null; toastFreeAt = 0f;
            Relocalized = null; safeRects.Clear(); locEntries.Clear(); refreshers.Clear();
        }

        // ================= setup =================
        public static void Init(Canvas canvas, Fx fx, CoroutineRunner runner)
        {
            // every scene has its own canvas: forget the texts and callbacks of the previous one
            Loc.OnChanged -= OnLanguageChanged;
            ResetStatics();
            Canvas = canvas; Fx = fx; Runner = runner;
            Root = (RectTransform)canvas.transform;
            Loc.OnChanged += OnLanguageChanged;
            ApplySafe();
        }

        public static Coroutine Run(IEnumerator e) { return Runner != null ? Runner.StartCoroutine(e) : null; }

        /// <summary>World size of one UI unit. The canvas is drawn by the camera (see PortraitViewport), so UI positions are world positions.</summary>
        public static float Unit { get { return Canvas.transform.lossyScale.x; } }

        public static void Tick()
        {
            if (Screen.safeArea != lastSafe) ApplySafe();
        }

        static void ApplySafe()
        {
            Rect sa = Screen.safeArea;
            lastSafe = sa;
            var min = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            var max = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            foreach (var r in safeRects) if (r != null) { r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; }
        }

        // ================= localization =================
        public static void Reg(Text t, string key)
        {
            if (!string.IsNullOrEmpty(key) && Loc.Has(key)) locEntries.Add(new LocEntry { t = t, key = key });
        }

        public static void Prune() { locEntries.RemoveAll(e => e.t == null); }

        /// <summary>Registers a function that rebuilds a dynamic text whenever the language changes (and runs it once).</summary>
        public static void Bind(Action refresh)
        {
            refresh();
            refreshers.Add(refresh);
        }

        static void OnLanguageChanged()
        {
            locEntries.RemoveAll(e => e.t == null);
            foreach (var e in locEntries) e.t.text = Loc.T(e.key);
            foreach (var r in refreshers) { try { r(); } catch (Exception ex) { Debug.LogWarning(ex.Message); } }
            Relocalized?.Invoke();
        }

        // ================= layout primitives =================
        public static RectTransform Stretch(string n, Transform parent)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static RectTransform SafeStretch(string n, Transform parent)
        {
            var r = Stretch(n, parent);
            safeRects.Add(r);
            r.anchorMin = new Vector2(Screen.safeArea.xMin / Screen.width, Screen.safeArea.yMin / Screen.height);
            r.anchorMax = new Vector2(Screen.safeArea.xMax / Screen.width, Screen.safeArea.yMax / Screen.height);
            return r;
        }

        public static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            bool edge = anchor.x == 0 || anchor.x == 1 || anchor.y == 0 || anchor.y == 1;
            r.pivot = edge ? anchor : new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        public static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 TopC = new Vector2(0.5f, 1f);
        public static readonly Vector2 BottomC = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopL = new Vector2(0f, 1f);
        public static readonly Vector2 TopR = new Vector2(1f, 1f);

        public static Image Img(Transform parent, string n, Sprite spr, Color tint, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = spr; img.color = tint; img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            Place((RectTransform)go.transform, anchor, pos, size);
            return img;
        }

        public static Text Label(Transform parent, string s, int size, Color c, Vector2 anchor, Vector2 pos, Vector2 sz, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Fx.MakeText(parent, Loc.T(s), size, c, align);
            Reg(t, s);
            Place(t.rectTransform, anchor, pos, sz);
            return t;
        }

        public static Button Btn(Transform parent, string label, Sprite spr, Color fallback, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, UnityAction act, bool pulse = false)
        {
            Image img = Img(parent, ButtonName(label), spr != null ? spr : Util.Rounded(), spr != null ? Color.white : fallback, anchor, pos, size, true);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img; b.colors = ButtonColors;
            b.onClick.AddListener(() => { Sfx.I.Play(Sfx.I.click); Haptic.Light(); });
            if (act != null) b.onClick.AddListener(act);
            img.gameObject.AddComponent<ButtonPunch>().SetIdlePulse(pulse);
            if (pulse) img.gameObject.AddComponent<Shine>();          // big call-to-action buttons get a light sweep
            if (!string.IsNullOrEmpty(label))
            {
                var t = Fx.MakeText(img.transform, Loc.T(label), fontSize, Color.white);
                Reg(t, label);
                var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(0, 12); tr.offsetMax = Vector2.zero;
            }
            return b;
        }

        /// <summary>"GOT IT!" -> "GotItButton", so every button is easy to find in the Hierarchy.</summary>
        static string ButtonName(string label)
        {
            var sb = new System.Text.StringBuilder();
            bool up = true;
            foreach (char ch in label ?? "")
            {
                if (!char.IsLetterOrDigit(ch)) { up = true; continue; }
                sb.Append(up ? char.ToUpperInvariant(ch) : char.ToLowerInvariant(ch));
                up = false;
            }
            return sb.Append("Button").ToString();
        }

        /// <summary>Default / pressed / disabled look, the same as the MenuButton prefabs.</summary>
        static ColorBlock ButtonColors
        {
            get
            {
                var c = ColorBlock.defaultColorBlock;
                c.pressedColor = new Color(0.75f, 0.75f, 0.75f);
                c.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f);
                return c;
            }
        }

        // Button roles of the style guide: green = go (one per screen), blue = secondary, coral = leave or close.
        /// <summary>The one big green button of a card.</summary>
        public static Button Primary(Transform parent, string label, Vector2 pos, UnityAction act)
        { return GreenBtn(parent, label, C, pos, new Vector2(640, 180), 80, act, true); }
        public static Button Secondary(Transform parent, string label, Vector2 pos, UnityAction act)
        { return BlueBtn(parent, label, C, pos, new Vector2(580, 150), 68, act); }
        /// <summary>The coral button that closes a card.</summary>
        public static Button Close(Transform parent, string label, Vector2 pos, UnityAction act)
        { return RedBtn(parent, label, C, pos, new Vector2(440, 150), 64, act); }

        public static Button GreenBtn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int font, UnityAction act, bool pulse = false)
        { return Btn(parent, label, Art.BtnGreen, Green, anchor, pos, size, font, act, pulse); }
        public static Button BlueBtn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int font, UnityAction act)
        { return Btn(parent, label, Art.BtnBlue, Blue, anchor, pos, size, font, act); }
        public static Button RedBtn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int font, UnityAction act)
        { return Btn(parent, label, Art.BtnRed, Red, anchor, pos, size, font, act); }

        public static Button IconBtn(Transform parent, Sprite icon, Vector2 anchor, Vector2 pos, float size, UnityAction act)
        {
            Image img = Img(parent, "Icon", icon != null ? icon : Util.Circle(Color.white), Color.white, anchor, pos, new Vector2(size, size));
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.I.Play(Sfx.I.click); Haptic.Light(); });
            if (act != null) b.onClick.AddListener(act);
            img.gameObject.AddComponent<ButtonPunch>();
            return b;
        }

        /// <summary>Dark rounded pill with an icon on the left and a number/text on the right.</summary>
        public static Image Pill(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon, out Text label)
        {
            var bg = Img(parent, "Pill", Art.Hud ?? Util.Rounded(), Art.Hud != null ? Color.white : new Color(0.15f, 0.07f, 0.35f), anchor, pos, size, true);
            Img(bg.transform, "Icon", icon, Color.white, new Vector2(0f, 0.5f), new Vector2(-18, 4), new Vector2(size.y * 1.05f, size.y * 1.05f));
            label = Label(bg.transform, "0", 48, Color.white, C, new Vector2(30, 2), new Vector2(size.x - 120, size.y - 10));
            return bg;
        }

        /// <summary>Sevo, the candy magician. mood: 0 happy, 1 cheering, 2 sad (each has its own pose). Returns null when the art is missing.</summary>
        public static RectTransform Mascot(Transform parent, Vector2 pos, float size, int mood = 0)
        {
            var spr = Art.Get(mood == 1 ? "UI_Mascot_Cheer" : mood == 2 ? "UI_Mascot_Sad" : "UI_Mascot_Happy");
            if (spr == null) return null;
            var img = Img(parent, "Mascot", spr, Color.white, C, pos, new Vector2(size, size));
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.gameObject.AddComponent<MascotAnim>().mood = mood;
            return img.rectTransform;
        }

        /// <summary>Round avatar: navy outline, coloured rim (gold by default), the animal face inside.</summary>
        public static Image Avatar(Transform parent, int avatar, Vector2 anchor, Vector2 pos, float size, Color? rim = null)
        {
            var ring = Img(parent, "Avatar", Util.Disc(), new Color(0.13f, 0.05f, 0.29f), anchor, pos, new Vector2(size, size));
            ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var gold = Img(ring.transform, "Rim", Util.Disc(), rim ?? new Color(1f, 0.8f, 0.3f), C, Vector2.zero, new Vector2(size * 0.92f, size * 0.92f));
            var inner = Img(gold.transform, "In", Util.Disc(), new Color(0.55f, 0.82f, 1f), C, Vector2.zero, new Vector2(size * 0.78f, size * 0.78f));
            Img(inner.transform, "Face", Art.Avatar(avatar), Color.white, C, new Vector2(0, -size * 0.02f), new Vector2(size * 0.8f, size * 0.8f));
            return ring;
        }

        /// <summary>Round icon holder in the same family as avatars: navy outline, coloured rim, lighter inner disc.</summary>
        public static Image IconDisc(Transform parent, Sprite icon, Vector2 anchor, Vector2 pos, float size, Color rim, Color inner)
        {
            var ring = Img(parent, "IconDisc", Util.Disc(), new Color(0.13f, 0.05f, 0.29f), anchor, pos, new Vector2(size, size));
            var r = Img(ring.transform, "Rim", Util.Disc(), rim, C, Vector2.zero, new Vector2(size * 0.92f, size * 0.92f));
            Img(r.transform, "In", Util.Disc(), inner, C, Vector2.zero, new Vector2(size * 0.78f, size * 0.78f));
            Img(ring.transform, "Icon", icon, Color.white, C, Vector2.zero, new Vector2(size * 0.74f, size * 0.74f));
            return ring;
        }

        /// <summary>Green "done" stamp: check mark on a disc plus the word, used for finished quests / rewards.</summary>
        public static RectTransform DoneStamp(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var root = Img(parent, "Done", Util.Rounded(), new Color(0.12f, 0.45f, 0.22f, 0.9f), anchor, pos, new Vector2(230, 76), true);
            var d = Img(root.transform, "Check", Util.Disc(), new Color(0.35f, 0.9f, 0.45f), new Vector2(0f, 0.5f), new Vector2(-10, 0), new Vector2(86, 86));
            d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Img(d.transform, "Mark", Art.Get("UI_Icon_Check") ?? Util.Disc(), Color.white, C, Vector2.zero, new Vector2(62, 62));
            Label(root.transform, "DONE", 40, Color.white, C, new Vector2(26, 3), new Vector2(170, 60));
            return root.rectTransform;
        }

        /// <summary>Dark rounded card behind rows / sections.</summary>
        public static Image Card(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
        {
            var img = Img(parent, "Card", Art.Hud ?? Util.Rounded(), Art.Hud != null ? tint : tint * new Color(0.4f, 0.3f, 0.7f, 1f), anchor, pos, size, true);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);      // callers pass the centre of the card
            return img;
        }

        /// <summary>Gold-trimmed progress bar. Returns the fill; drive it with SetFill.</summary>
        public static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, out RectTransform frame)
        {
            var bg = Img(parent, "Bar", Art.Hud ?? Util.Rounded(), Art.Hud != null ? Color.white : new Color(0, 0, 0, 0.5f), anchor, pos, size, true);
            frame = bg.rectTransform;
            var f = Img(bg.transform, "Fill", Util.Rounded(), fill, C, Vector2.zero, Vector2.zero, true);
            var r = f.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            float inset = Mathf.Max(8f, size.y * 0.27f);
            r.offsetMin = new Vector2(inset + 4, inset); r.offsetMax = new Vector2(-inset - 4, -inset);
            return f;
        }

        public static void SetFill(Image fill, float f)
        {
            fill.enabled = f > 0.03f;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
        }

        /// <summary>Icon for a booster: power-up art, or a blue "+5" badge for extra moves.</summary>
        public static RectTransform BoosterIcon(Transform parent, BoosterType t, Vector2 anchor, Vector2 pos, float size)
        {
            if (t == BoosterType.ExtraMoves && Art.Get("UI_Icon_Moves") != null)
                return Img(parent, "MovesIcon", Art.Get("UI_Icon_Moves"), Color.white, anchor, pos, new Vector2(size, size)).rectTransform;
            if (t == BoosterType.ExtraMoves)
            {
                var d = Img(parent, "MovesIcon", Util.Disc(), new Color(0.15f, 0.07f, 0.35f), anchor, pos, new Vector2(size, size));
                var d2 = Img(d.transform, "In", Util.Disc(), new Color(0.35f, 0.7f, 1f), C, Vector2.zero, new Vector2(size * 0.86f, size * 0.86f));
                Label(d2.transform, "+" + Boosters.ExtraMovesAmount, Mathf.RoundToInt(size * 0.5f), Color.white, C, Vector2.zero, new Vector2(size, size * 0.7f));
                return d.rectTransform;
            }
            return Img(parent, "BoosterIcon", Art.Powers[Boosters.PowerKind(t) == 4 ? 4 : Boosters.PowerKind(t)], Color.white, anchor, pos, new Vector2(size, size)).rectTransform;
        }

        // ================= page decoration =================
        public const float HeaderH = 175f;

        /// <summary>Big title banner at the top of a menu page: gold-trimmed pill, large icon popping out on the left.</summary>
        public static RectTransform PageHeader(Transform page, Sprite icon, string titleKey)
        {
            var bar = Img(page, "Header", Art.Hud ?? Util.Rounded(), Art.Hud != null ? Color.white : Purple, TopC, new Vector2(0, -22), new Vector2(980, 135), true);
            var glow = Img(bar.transform, "Glow", Util.Glow(), new Color(1f, 0.9f, 0.5f, 0.55f), new Vector2(0f, 0.5f), new Vector2(95, 6), new Vector2(260, 260));
            glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            glow.gameObject.AddComponent<PressScale>().pulse = true;
            var ic = Img(bar.transform, "Icon", icon ?? Util.Disc(), Color.white, new Vector2(0f, 0.5f), new Vector2(95, 10), new Vector2(150, 150));
            ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ic.gameObject.AddComponent<PressScale>().pulse = true;
            Label(bar.transform, titleKey, 72, Gold, C, new Vector2(70, 4), new Vector2(720, 110));
            return bar.rectTransform;
        }

        /// <summary>Section title inside a scroll list: a slim ribbon with the text.</summary>
        public static void Ribbon(Transform parent, string key, float y)
        {
            var r = Img(parent, "Ribbon", Art.BtnBlue ?? Util.Rounded(), Art.BtnBlue != null ? Color.white : Blue, TopC, new Vector2(0, y), new Vector2(720, 100), true);
            r.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Label(r.transform, key, 48, Color.white, C, new Vector2(0, 8), new Vector2(680, 80));
        }

        /// <summary>Soft coloured glow behind an icon.</summary>
        public static void IconGlow(Transform parent, Vector2 pos, float size, Color c)
        {
            var g = Img(parent, "IconGlow", Util.Glow(), new Color(c.r, c.g, c.b, 0.6f), C, pos, new Vector2(size, size));
            g.transform.SetAsFirstSibling();
        }

        /// <summary>Red rounded badge in the top-right corner of a card ("-15%", "BEST").</summary>
        public static void CornerBadge(Transform parent, string text, Color c)
        {
            var b = Img(parent, "Badge", Art.BtnRed ?? Util.Rounded(), Art.BtnRed != null ? Color.white : c, TopR, new Vector2(10, 18), new Vector2(170, 86), true);
            b.rectTransform.localRotation = Quaternion.Euler(0, 0, -10);
            Label(b.transform, text, 38, Color.white, C, new Vector2(0, 6), new Vector2(160, 60));
        }

        // ================= scrolling =================
        /// <summary>Vertical scroll view. Returns the content rect (anchored top, set its height yourself).</summary>
        public static RectTransform Scroll(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax, float contentHeight, out ScrollRect sr)
        {
            var view = Stretch(name, parent);
            view.offsetMin = offsetMin; view.offsetMax = offsetMax;
            var vpImg = view.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.001f);
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, contentHeight);
            sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f; sr.inertia = true; sr.decelerationRate = 0.08f;
            return content;
        }

        // ================= toast =================
        public static void Toast(string msg) { Toast(msg, Gold); }

        static string lastToast;
        static float toastFreeAt;

        /// <summary>Short message at the bottom. Several messages wait for each other instead of lying on top of each other.</summary>
        public static void Toast(string msg, Color c)
        {
            float wait = Mathf.Max(0f, toastFreeAt - Time.unscaledTime);
            if (msg == lastToast && wait > 0f) return;              // the same message is still on the screen
            lastToast = msg;
            toastFreeAt = Time.unscaledTime + wait + 1.45f;
            // a dark pill behind the text keeps it readable over any page
            var pill = Img(Canvas.transform, "Toast", Art.Hud ?? Util.Rounded(), Color.white, BottomC, new Vector2(0, 360), new Vector2(400, 120), true);
            var t = Fx.MakeText(pill.transform, msg, 50, c);
            Place(t.rectTransform, C, new Vector2(0, 2), new Vector2(910, 90));
            if (t.preferredWidth > 910f) t.fontSize = Mathf.FloorToInt(t.fontSize * 910f / t.preferredWidth);
            pill.rectTransform.sizeDelta = new Vector2(Mathf.Min(1040f, t.preferredWidth + 130f), 120f);
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            pill.transform.SetAsLastSibling();
            pill.transform.localScale = Vector3.zero;
            DOTween.Sequence().SetUpdate(true).SetLink(pill.gameObject).SetDelay(wait)
                .Append(pill.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
                .Insert(0f, pill.rectTransform.DOAnchorPosY(450f, 1.6f).SetEase(Ease.OutSine))
                .Insert(1.1f, group.DOFade(0f, 0.5f))
                .OnComplete(() => UnityEngine.Object.Destroy(pill.gameObject));
        }

        // ================= tweens / effects =================
        /// <summary>The element jumps a little bigger and settles again (DOTween).</summary>
        public static IEnumerator Punch(Transform t, float amount = 0.25f)
        {
            if (t == null) yield break;
            t.DOKill();
            t.localScale = Vector3.one;
            yield return t.DOPunchScale(Vector3.one * amount, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(t.gameObject).WaitForCompletion();
        }

        /// <summary>"No": the element shakes left and right (DOTween).</summary>
        public static IEnumerator Shake(RectTransform rt)
        {
            if (rt == null) yield break;
            rt.DOKill(true);
            yield return rt.DOShakeAnchorPos(0.4f, new Vector2(24f, 0f), 18, 0f).SetUpdate(true).SetLink(rt.gameObject).WaitForCompletion();
        }

        /// <summary>UI coins arc from a screen position to a target and credit a counter as each one lands.</summary>
        public static IEnumerator FlyCoins(Vector3 from, RectTransform target, int n, int total, Action<int> onCoin)
        {
            int given = 0, arrived = 0;
            for (int i = 0; i < n; i++)
            {
                int share = i == n - 1 ? total - given : total / n;
                given += share;
                Run(FlyOne(from, target, share, onCoin, () => arrived++));
                yield return new WaitForSecondsRealtime(0.05f);
            }
            while (arrived < n) yield return null;
        }

        static IEnumerator FlyOne(Vector3 from, RectTransform target, int share, Action<int> onCoin, Action done)
        {
            var go = new GameObject("FlyCoin", typeof(RectTransform));
            go.transform.SetParent(Canvas.transform, false);
            var img = go.AddComponent<Image>(); img.sprite = Art.Coin; img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(90, 90);
            Vector3 start = from + (Vector3)(UnityEngine.Random.insideUnitCircle * 60f * Unit);
            Vector3 mid = (start + target.position) / 2f + new Vector3(UnityEngine.Random.Range(-250f, 250f), UnityEngine.Random.Range(150f, 400f), 0) * Unit;
            float dur = UnityEngine.Random.Range(0.55f, 0.8f);
            rt.position = start;
            for (float x = 0; x < dur; x += Time.unscaledDeltaTime)
            {
                if (target == null) break;
                float k = x / dur; float e = k * k * (3f - 2f * k);
                rt.position = Vector3.Lerp(Vector3.Lerp(start, mid, e), Vector3.Lerp(mid, target.position, e), e);
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.3f, 1.2f, k / 0.15f) : Mathf.Lerp(1.2f, 0.7f, k));
                rt.localRotation = Quaternion.Euler(0, 0, k * 360f);
                yield return null;
            }
            UnityEngine.Object.Destroy(go);
            Sfx.I.Play(Sfx.I.coin, UnityEngine.Random.Range(0.95f, 1.15f), 0.45f);
            Haptic.Light();
            if (onCoin != null) onCoin(share);
            if (target != null) Run(Punch(target));
            done();
        }

        /// <summary>Where a UI point is on the board plane, for spawning particles there.</summary>
        public static Vector3 BoardPoint(Vector3 uiPosition) { return new Vector3(uiPosition.x, uiPosition.y, 0f); }
    }
}

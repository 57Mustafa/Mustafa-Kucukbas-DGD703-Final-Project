using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>Juice toolbox: particles, camera shake, hit-stop, floating text, flashes, tween helpers.</summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        public Camera cam;
        public Canvas canvas;
        public Sprite sparkle, dot;
        public Font font, fontEn, fontTr;
        readonly List<Text> allTexts = new List<Text>();

        class P
        {
            public Transform t; public SpriteRenderer sr; public Vector2 vel;
            public float life, max, grav, spin, startScale, drag;
            public Color col; public bool fadeScale;
        }
        readonly List<P> active = new List<P>();
        readonly Stack<P> pool = new Stack<P>();
        Vector3 camBase;
        float shakeAmt, shakeTime;
        Image flash;

        public static Fx Create(Transform parent, Camera cam, Canvas canvas, Sprite sparkle, Sprite dot, Font font = null)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(parent);
            var f = go.AddComponent<Fx>();
            f.cam = cam; f.canvas = canvas; f.sparkle = sparkle; f.dot = dot;
            // one font for both languages: Lilita One with ş Ş ğ Ğ İ added (Tools/patch_font_turkish.py)
            f.fontEn = font != null ? font : Resources.Load<Font>("Fonts/ScrollDisplay");
            f.fontTr = f.fontEn;
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f.fontEn == null) f.fontEn = builtin;
            if (f.fontTr == null) f.fontTr = f.fontEn;
            f.font = Loc.Tr ? f.fontTr : f.fontEn;
            Loc.OnChanged += f.RefreshFonts;
            f.camBase = cam.transform.position;
            var fgo = new GameObject("Flash", typeof(RectTransform));
            fgo.transform.SetParent(canvas.transform, false);
            f.flash = fgo.AddComponent<Image>();
            f.flash.raycastTarget = false;
            var rt = f.flash.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            f.flash.color = new Color(1, 1, 1, 0);
            I = f;
            return f;
        }

        // ---------- particles ----------
        P Get()
        {
            P p;
            if (pool.Count > 0) { p = pool.Pop(); p.t.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("p");
                go.transform.SetParent(transform);
                p = new P { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                p.sr.sortingOrder = 50;
            }
            return p;
        }

        static int MaxParticles { get { return GameSettings.LowPower ? 110 : 320; } }     // keeps cheap phones smooth during big combos

        public void Burst(Vector3 pos, Color c, int count, float speed, float size = 0.25f, bool star = true)
        {
            if (GameSettings.LowPower) count = Mathf.Max(1, count / 2);
            if (active.Count > MaxParticles) count = Mathf.Min(count, 2);
            if (GameSettings.ReduceEffects) count = Mathf.Max(1, count / 2);
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                p.sr.sprite = (star && Random.value > 0.3f) ? sparkle : dot; Item.OwnMaterial(p.sr);
                float a = Random.value * Mathf.PI * 2f;
                float s = speed * Random.Range(0.4f, 1f);
                p.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s;
                p.t.position = pos;
                p.max = p.life = Random.Range(0.4f, 0.9f);
                p.grav = 6f; p.drag = 1.5f;
                p.spin = Random.Range(-360f, 360f);
                p.startScale = size * Random.Range(0.6f, 1.3f);
                p.col = Color.Lerp(c, Color.white, Random.Range(0f, 0.5f));
                p.sr.color = p.col; p.fadeScale = true;
                p.t.localScale = Vector3.one * p.startScale;
                p.sr.sortingOrder = 50;
                active.Add(p);
            }
        }

        public void Confetti(int count)
        {
            if (GameSettings.ReduceEffects) count /= 3;
            Vector3 top = cam.ViewportToWorldPoint(new Vector3(0.5f, 1.05f, 10));
            float w = cam.orthographicSize * cam.aspect;
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                p.sr.sprite = Random.value > 0.5f ? dot : sparkle; Item.OwnMaterial(p.sr);
                p.t.position = top + new Vector3(Random.Range(-w, w), Random.Range(0f, 1f), 0);
                p.vel = new Vector2(Random.Range(-2f, 2f), Random.Range(-3f, -7f));
                p.max = p.life = Random.Range(1.5f, 3f);
                p.grav = 0f; p.drag = 0.3f;
                p.spin = Random.Range(-500f, 500f);
                p.startScale = Random.Range(0.18f, 0.4f);
                p.col = Color.HSVToRGB(Random.value, 0.7f, 1f);
                p.sr.color = p.col; p.fadeScale = false;
                p.t.localScale = Vector3.one * p.startScale;
                p.sr.sortingOrder = 120;
                active.Add(p);
            }
        }

        public void Ring(Vector3 pos, Color c, float size)
        {
            var p = Get();
            p.sr.sprite = Util.Ring(); Item.OwnMaterial(p.sr);
            p.t.position = pos; p.vel = Vector2.zero;
            p.max = p.life = 0.45f; p.grav = 0; p.drag = 0; p.spin = 0;
            p.startScale = size; p.col = c; p.sr.color = c; p.fadeScale = false;
            p.t.localScale = Vector3.one * 0.1f;
            p.sr.sortingOrder = 40;
            p.t.rotation = Quaternion.identity;
            ringSet.Add(p);
            active.Add(p);
        }
        readonly HashSet<P> ringSet = new HashSet<P>();

        /// <summary>Single glowing spark / ember (used for trails, fuses, flames).</summary>
        public void Spark(Vector3 pos, Vector2 vel, Color c, float size, float life, bool star = false)
        {
            var p = Get();
            p.sr.sprite = star ? sparkle : Util.Glow(); Item.OwnMaterial(p.sr);
            p.vel = vel; p.t.position = pos;
            p.max = p.life = life; p.grav = 0f; p.drag = 1.2f; p.spin = star ? Random.Range(-300f, 300f) : 0f;
            p.startScale = size; p.col = c; p.sr.color = c; p.fadeScale = true;
            p.t.localScale = Vector3.one * size;
            p.sr.sortingOrder = 52;
            active.Add(p);
        }

        /// <summary>Big soft flash disc that grows and fades (explosions, impacts).</summary>
        public void Flare(Vector3 pos, Color c, float size, float life = 0.35f)
        {
            var p = Get();
            p.sr.sprite = Util.Glow(); Item.OwnMaterial(p.sr);
            p.t.position = pos; p.vel = Vector2.zero;
            p.max = p.life = life; p.grav = 0; p.drag = 0; p.spin = 0;
            p.startScale = size; p.col = c; p.sr.color = c; p.fadeScale = false;
            p.t.localScale = Vector3.one * size * 0.3f;
            p.sr.sortingOrder = 45;
            p.t.rotation = Quaternion.identity;
            ringSet.Add(p);          // same grow-and-fade behaviour as rings
            active.Add(p);
        }

        // ---------- frame-by-frame flipbooks (Resources/Fx/<name>/, 30 fps) ----------
        class Flip { public SpriteRenderer sr; public Sprite[] frames; public float start, fps; public Color col; public bool fade; }
        readonly List<Flip> flips = new List<Flip>();
        readonly Stack<SpriteRenderer> flipPool = new Stack<SpriteRenderer>();
        static readonly Dictionary<string, Sprite[]> books = new Dictionary<string, Sprite[]>();

        public static Sprite[] Frames(string name)
        {
            Sprite[] f;
            if (books.TryGetValue(name, out f) && f != null && f.Length > 0 && f[0] != null) return f;
            f = Resources.LoadAll<Sprite>("Fx/" + Util.Pascal(name));
            System.Array.Sort(f, (a, b) => string.CompareOrdinal(a.name, b.name));
            books[name] = f;
            return f;
        }

        /// <summary>Plays a white flipbook tinted with <paramref name="c"/> at a world position.</summary>
        public void Play(string name, Vector3 pos, Color c, float size, float fps = 30f, int order = 58, bool randomSpin = true)
        {
            var frames = Frames(name);
            if (frames == null || frames.Length == 0) return;
            SpriteRenderer sr;
            if (flipPool.Count > 0) { sr = flipPool.Pop(); sr.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("flip");
                go.transform.SetParent(transform);
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.sortingOrder = order;
            sr.sprite = frames[0];
            Item.OwnMaterial(sr);
            sr.color = c;
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * size;
            sr.transform.rotation = Quaternion.Euler(0, 0, randomSpin ? Random.Range(0f, 360f) : 0f);
            flips.Add(new Flip { sr = sr, frames = frames, start = Time.unscaledTime, fps = fps, col = c });
        }

        void UpdateFlips()
        {
            float now = Time.unscaledTime;
            for (int i = flips.Count - 1; i >= 0; i--)
            {
                var f = flips[i];
                int frame = (int)((now - f.start) * f.fps);
                if (frame >= f.frames.Length || f.sr == null)
                {
                    if (f.sr != null) { f.sr.gameObject.SetActive(false); flipPool.Push(f.sr); }
                    flips.RemoveAt(i);
                    continue;
                }
                if (f.sr.sprite != f.frames[frame]) { f.sr.sprite = f.frames[frame]; Item.OwnMaterial(f.sr); }
            }
        }

        /// <summary>Flipbook on a UI element (goal counters, buttons).</summary>
        public static System.Collections.IEnumerator PlayUi(Transform parent, string name, Color c, float size, float fps = 30f)
        {
            var frames = Frames(name);
            if (frames == null || frames.Length == 0) yield break;
            var go = new GameObject("flipUi", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false; img.color = c;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(size, size);
            float start = Time.unscaledTime;
            while (true)
            {
                int frame = (int)((Time.unscaledTime - start) * fps);
                if (frame >= frames.Length || go == null) break;
                img.sprite = frames[frame];
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---------- beams / lightning ----------
        class Ln { public Transform t; public SpriteRenderer sr; public float life, max, w; public Color c; }
        readonly List<Ln> lines = new List<Ln>();
        readonly Stack<Ln> linePool = new Stack<Ln>();

        public void Line(Vector3 a, Vector3 b, Color c, float width, float dur, int order = 55)
        {
            Ln l;
            if (linePool.Count > 0) { l = linePool.Pop(); l.t.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("line");
                go.transform.SetParent(transform);
                l = new Ln { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                l.sr.sprite = Util.Square();
            }
            l.sr.sortingOrder = order;
            Vector3 d = b - a;
            l.t.position = (a + b) / 2f;
            l.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            l.t.localScale = new Vector3(d.magnitude, width, 1);
            l.w = width; l.c = c; l.life = l.max = dur; l.sr.color = c;
            lines.Add(l);
        }

        /// <summary>Jagged lightning bolt between two points.</summary>
        public void Bolt(Vector3 a, Vector3 b, Color c, float width, float dur, int segments = 5)
        {
            Vector3 prev = a;
            Vector3 d = b - a;
            Vector3 n = new Vector3(-d.y, d.x, 0).normalized;
            for (int i = 1; i <= segments; i++)
            {
                Vector3 next = i == segments ? b : a + d * (i / (float)segments) + n * Random.Range(-0.35f, 0.35f);
                Line(prev, next, c, width, dur);
                Line(prev, next, Color.white, width * 0.4f, dur, 56);
                prev = next;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateFlips();
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i];
                l.life -= dt;
                if (l.life <= 0) { l.t.gameObject.SetActive(false); linePool.Push(l); lines.RemoveAt(i); continue; }
                float k = l.life / l.max;
                var sc = l.t.localScale; sc.y = l.w * (0.25f + 0.75f * k); l.t.localScale = sc;
                var cc = l.c; cc.a = l.c.a * Mathf.Clamp01(k * 1.6f); l.sr.color = cc;
            }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.life -= dt;
                if (p.life <= 0)
                {
                    p.t.gameObject.SetActive(false);
                    ringSet.Remove(p);
                    pool.Push(p); active.RemoveAt(i); continue;
                }
                float k = p.life / p.max;
                if (ringSet.Contains(p))
                {
                    float e = 1f - k;
                    p.t.localScale = Vector3.one * Mathf.Lerp(0.1f, p.startScale, 1f - (1f - e) * (1f - e));
                    var cc = p.col; cc.a = k * 0.8f; p.sr.color = cc;
                    continue;
                }
                p.vel.y -= p.grav * dt;
                p.vel *= 1f - Mathf.Clamp01(p.drag * dt);
                p.t.position += (Vector3)(p.vel * dt);
                p.t.Rotate(0, 0, p.spin * dt);
                var c = p.col; c.a = Mathf.Clamp01(k * 2f); p.sr.color = c;
                if (p.fadeScale) p.t.localScale = Vector3.one * p.startScale * k;
            }

            // camera shake
            if (shakeTime > 0)
            {
                shakeTime -= dt;
                float m = shakeAmt * Mathf.Clamp01(shakeTime * 4f);
                cam.transform.position = camBase + (Vector3)(Random.insideUnitCircle * m);
            }
            else cam.transform.position = camBase;
        }

        public void Shake(float amt, float time = 0.25f) { if (GameSettings.ReduceEffects) return; shakeAmt = Mathf.Max(shakeAmt * (shakeTime > 0 ? 1 : 0), amt); shakeTime = time; }

        public void HitStop(float seconds) { if (GameSettings.ReduceEffects) return; StartCoroutine(HitStopCo(seconds)); }
        IEnumerator HitStopCo(float s)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(s);
            Time.timeScale = 1f;
        }

        public void Flash(Color c, float time = 0.25f) { if (GameSettings.ReduceEffects) return; StartCoroutine(FlashCo(c, time)); }
        IEnumerator FlashCo(Color c, float time)
        {
            for (float t = 0; t < time; t += Time.unscaledDeltaTime)
            {
                var cc = c; cc.a = c.a * (1f - t / time); flash.color = cc;
                yield return null;
            }
            flash.color = new Color(1, 1, 1, 0);
        }

        // ---------- UI text ----------
        void ApplyFont(Text t)
        {
            bool tr = Loc.Tr;
            t.font = tr ? fontTr : fontEn;
            t.fontStyle = FontStyle.Normal;
        }

        void OnDestroy()
        {
            Loc.OnChanged -= RefreshFonts;
            if (I == this) I = null;
        }

        void RefreshFonts()
        {
            font = Loc.Tr ? fontTr : fontEn;
            allTexts.RemoveAll(x => x == null);
            foreach (var t in allTexts) ApplyFont(t);
        }

        public Text MakeText(Transform parent, string s, int size, Color col, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = s; t.fontSize = size; t.color = col; t.alignment = anchor; t.raycastTarget = false;
            ApplyFont(t);
            allTexts.Add(t);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            // outline and drop shadow scale with the text: thin and crisp on small labels, chunky on titles
            float k = Mathf.Clamp(size * 0.055f, 1.6f, 5f);
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0.12f, 0.05f, 0.28f, 0.95f); o.effectDistance = new Vector2(k, -k);
            var o3 = go.AddComponent<Outline>();
            o3.effectColor = new Color(0.12f, 0.05f, 0.28f, 0.95f); o3.effectDistance = new Vector2(-k * 0.7f, k * 0.7f);
            var o2 = go.AddComponent<Shadow>(); o2.effectColor = new Color(0.05f, 0f, 0.15f, 0.45f); o2.effectDistance = new Vector2(0, -k * 1.6f);
            go.AddComponent<BigText>();
            return t;
        }

        /// <summary>A word pops up over the board, rises and fades (DOTween).</summary>
        public void FloatText(Vector3 worldPos, string s, Color c, int size = 64)
        {
            var t = MakeText(canvas.transform, s, size, c);
            var rt = t.rectTransform;
            // the canvas is drawn by the camera, so a board point only has to be turned into UI units
            var area = (RectTransform)canvas.transform;
            Vector2 p = area.InverseTransformPoint(new Vector3(worldPos.x, worldPos.y, area.position.z));
            // keep the whole word on screen (long words near the edge used to be cut off)
            float width = area.rect.width;
            float half = Mathf.Min(width * 0.45f, s.Length * size * 0.32f);
            p.x = Mathf.Clamp(p.x, half - width * 0.5f, width * 0.5f - half);
            rt.anchoredPosition = p;
            rt.localScale = Vector3.one * 0.3f;
            DOTween.Sequence().SetUpdate(true).SetLink(t.gameObject)
                .Append(rt.DOScale(1.35f, 0.14f).SetEase(Ease.OutQuad))
                .Append(rt.DOScale(1f, 0.2f).SetEase(Ease.InOutQuad))
                .Insert(0f, rt.DOAnchorPosY(p.y + 70f, 0.9f).SetEase(Ease.Linear))
                .Insert(0.54f, t.DOFade(0f, 0.36f))
                .OnComplete(() => Destroy(t.gameObject));
        }

        // ---------- tween helpers ----------
        public static IEnumerator Scale(Transform t, Vector3 to, float dur, System.Func<float, float> ease = null)
        {
            Vector3 from = t.localScale;
            for (float x = 0; x < dur; x += Time.unscaledDeltaTime)
            {
                float k = x / dur; if (ease != null) k = ease(k);
                if (t == null) yield break;
                t.localScale = Vector3.LerpUnclamped(from, to, k);
                yield return null;
            }
            if (t != null) t.localScale = to;
        }
        public static float OutBack(float k) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2); }
        public static float OutElastic(float k)
        {
            if (k <= 0) return 0; if (k >= 1) return 1;
            return Mathf.Pow(2, -10 * k) * Mathf.Sin((k * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
        }
    }
}

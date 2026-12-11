using System.Collections;
using UnityEngine;

namespace ScrollMatching
{
    public class Item : MonoBehaviour
    {
        // Sprites that share one material are sometimes batched with the wrong texture on this setup
        // (that was the old "everything is a clover" bug, and why the ice sometimes showed up as a white blob).
        // Giving every distinct texture its own material instance makes that impossible.
        static readonly System.Collections.Generic.Dictionary<Texture, Material> mats = new System.Collections.Generic.Dictionary<Texture, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMats() { mats.Clear(); }

        public static void OwnMaterial(SpriteRenderer r)
        {
            if (r == null || r.sprite == null) return;
            var tex = r.sprite.texture;
            Material m;
            if (!mats.TryGetValue(tex, out m) || m == null)
            {
                m = new Material(r.sharedMaterial);
                m.name = "SM_" + tex.name;
                mats[tex] = m;
            }
            r.sharedMaterial = m;
        }

        public int type;
        public int col;
        public bool selected, dying;
        public float vy;            // fall velocity while closing a gap
        public bool settling;
        public bool hinted;
        public bool locked;
        public int crate;           // > 0: wooden crate with this many hits left (no type, cannot be chained)
        public int ice;             // > 0: the item is frozen and cannot be chained until the ice breaks
        SpriteRenderer iceSr;
        public int ink;             // > 0: the fruit is hidden under ink; a match next to it washes the ink off
        public bool Blocked { get { return crate > 0 || ice > 0 || ink > 0; } }

        public void MakeInk(Sprite blob)
        {
            ink = 1;
            sr.sprite = blob; OwnMaterial(sr);
            if (shadow != null) { shadow.sprite = blob; OwnMaterial(shadow); }
        }

        public void RevealInk(Sprite real)
        {
            ink = 0;
            sr.sprite = real; OwnMaterial(sr);
            if (shadow != null) { shadow.sprite = real; OwnMaterial(shadow); }
            for (int i = 0; i < 10; i++)
                Fx.I.Spark(transform.position + (Vector3)(Random.insideUnitCircle * 0.25f), Random.insideUnitCircle.normalized * Random.Range(2.5f, 5.5f),
                    new Color(0.35f, 0.15f, 0.6f), Random.Range(0.18f, 0.3f), 0.5f);
            Fx.I.Ring(transform.position, new Color(0.6f, 0.35f, 0.95f), 1.8f);
            Sfx.I.Play(Sfx.I.pop, 0.8f, 0.7f);
            Squash(0.9f); Wobble();
        }

        /// <summary>Skips the pop-in animation (used when the rewind booster rebuilds the board).</summary>
        public void ShowInstantly() { popIn = 1f; transform.localScale = Vector3.one * baseScale; }

        public void MakeCrate(int hp, Sprite s)
        {
            type = -1; crate = hp;
            sr.sprite = s;
            OwnMaterial(sr);
            if (shadow != null) { shadow.sprite = s; OwnMaterial(shadow); }
            sr.color = Color.white;          // strong crates have their own iron-banded art now
        }

        public void Freeze(Sprite iceSprite)
        {
            ice = 1;
            var g = new GameObject("Ice");
            g.transform.SetParent(transform, false);
            iceSr = g.AddComponent<SpriteRenderer>();
            iceSr.sprite = iceSprite;
            OwnMaterial(iceSr);
            iceSr.sortingOrder = 13;
            iceSr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            g.transform.localScale = Vector3.one * 1.05f;
        }

        public void BreakIce()
        {
            ice = 0;
            if (iceSr != null) Destroy(iceSr.gameObject);
            Fx.I.Play("pop", transform.position, new Color(0.75f, 0.92f, 1f), 2.2f);
            Fx.I.Burst(transform.position, new Color(0.8f, 0.95f, 1f), 10, 6f, 0.22f);
            // ice shards
            for (int i = 0; i < 10; i++)
                Fx.I.Spark(transform.position + (Vector3)(Random.insideUnitCircle * 0.35f), Random.insideUnitCircle.normalized * Random.Range(3f, 7f),
                    new Color(0.85f, 0.97f, 1f), Random.Range(0.15f, 0.28f), 0.45f, true);
            Fx.I.Ring(transform.position, new Color(0.7f, 0.92f, 1f), 1.9f);
            Sfx.I.Play(Sfx.I.crack, 1.5f, 0.8f);
            Wobble();
        }

        /// <summary>A crate takes a hit but survives.</summary>
        public void CrackCrate(Sprite cracked)
        {
            if (cracked != null) { sr.sprite = cracked; OwnMaterial(sr); if (shadow != null) { shadow.sprite = cracked; OwnMaterial(shadow); } }
            sr.color = Color.white;
            // wood chips fly off so the hit is obvious
            Vector3 p = transform.position;
            for (int i = 0; i < 12; i++)
                Fx.I.Spark(p + (Vector3)(Random.insideUnitCircle * 0.3f), Random.insideUnitCircle.normalized * Random.Range(3f, 6f) + Vector2.up * 2f,
                    Color.Lerp(new Color(0.85f, 0.6f, 0.3f), new Color(0.55f, 0.32f, 0.12f), Random.value), Random.Range(0.18f, 0.3f), 0.55f);
            Fx.I.Play("smoke", p, new Color(0.9f, 0.78f, 0.6f), 1.8f);
            Fx.I.Ring(p, new Color(1f, 0.85f, 0.6f), 1.8f);
            Fx.I.Shake(0.06f, 0.1f);
            Sfx.I.Play(Sfx.I.wood, 1f, 0.9f);
            Squash(0.9f);
        }         // targeted by a propeller: keeps falling with its column but cannot be chained         // idle hint: this item is part of a suggested chain

        /// <summary>Raised when a normal item actually bursts (type, world position).</summary>
        public static event System.Action<int, Vector3> Popped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEvents() { Popped = null; }       // bottom item of a freshly refilled column: drops to the floor
        float squashT = -1, squashAmt;
        public SpriteRenderer sr;
        public float baseScale = 0.92f;
        float wobbleT = -1, popIn;
        float seed;

        SpriteRenderer shadow;

        void AddShadow(Sprite s)
        {
            var g = new GameObject("Shadow");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0.04f, -0.07f, 0);
            shadow = g.AddComponent<SpriteRenderer>();
            shadow.sprite = s;
            OwnMaterial(shadow);
            shadow.color = new Color(0.08f, 0.02f, 0.2f, 0.32f);
            shadow.sortingOrder = 8;
            shadow.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        public void Init(int t, Sprite s, int c)
        {
            type = t; col = c;
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = 10; baseOrder = 10;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            AddShadow(s);
            seed = Random.value * 10f;
            popIn = 0f;
            transform.localScale = Vector3.zero;
        }

        /// <summary>Turns a normal item into another type in place (slot spin). Material comes from the board.</summary>
        public void Retype(int t, Sprite s, Material m)
        {
            type = t;
            sr.sprite = s;
            sr.sharedMaterial = m;
            if (shadow != null) { shadow.sprite = s; OwnMaterial(shadow); }
        }

        public int power;   // 0 = normal, 1 rocket, 2 bomb, 3 propeller, 4 light ball
        Transform rays, halo;
        Transform[] orbit;
        SpriteRenderer haloSr, raysSr;
        float emitT;
        public static readonly Color[] PowerColors =
        {
            Color.white, new Color(1f, 0.6f, 0.25f), new Color(1f, 0.4f, 0.35f), new Color(1f, 0.88f, 0.3f), new Color(0.6f, 0.9f, 1f)
        };

        SpriteRenderer Child(string n, Sprite spr, int order, Color c, float scale)
        {
            var g = new GameObject(n);
            g.transform.SetParent(transform, false);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = spr; r.sortingOrder = order; r.color = c;
            OwnMaterial(r);
            r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            g.transform.localScale = Vector3.one * scale;
            return r;
        }

        public void InitPower(int p, Sprite s, int c)
        {
            power = p; type = -1; col = c;
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = 14; baseOrder = 14;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            AddShadow(s);
            baseScale = 1.05f;
            seed = Random.value * 10f;
            popIn = 0f;
            transform.localScale = Vector3.zero;
            var pc = PowerColors[p];
            haloSr = Child("Halo", Util.Glow(), 11, new Color(pc.r, pc.g, pc.b, 0.7f), 3.0f); halo = haloSr.transform;
            raysSr = Child("Rays", Fx.I.sparkle, 12, new Color(1f, 1f, 0.85f, 0.55f), 2.6f); rays = raysSr.transform;
            orbit = new Transform[3];
            for (int i = 0; i < 3; i++) orbit[i] = Child("Orbit" + i, Fx.I.sparkle, 15, new Color(1f, 1f, 0.9f, 0.95f), 0.32f).transform;
        }

        void PowerUpdate(ref float s, ref float rot)
        {
            float t = Time.time + seed;
            var pc = PowerColors[power];
            // shared: breathing halo, spinning rays, twinkling orbiters
            haloSr.color = new Color(pc.r, pc.g, pc.b, 0.45f + 0.25f * Mathf.Sin(t * 5f));
            halo.localScale = Vector3.one * (2.9f + 0.35f * Mathf.Sin(t * 5f));
            rays.Rotate(0, 0, (power == 4 ? 140f : 60f) * Time.deltaTime);
            for (int i = 0; i < 3; i++)
            {
                float a = t * 2.4f + i * 2.094f;
                orbit[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.62f;
                orbit[i].localScale = Vector3.one * (0.2f + 0.18f * (0.5f + 0.5f * Mathf.Sin(t * 9f + i * 2f)));
                orbit[i].Rotate(0, 0, 200f * Time.deltaTime);
            }
            s *= 1f + Mathf.Sin(t * 6f) * 0.07f;
            emitT -= Time.deltaTime;
            switch (power)
            {
                case 1: // rocket: eager shaking, flame trail
                    rot += Mathf.Sin(t * 25f) * 3f;
                    transform.position += Vector3.zero;
                    if (emitT <= 0)
                    {
                        emitT = 0.045f;
                        Fx.I.Spark(transform.position + new Vector3(-0.12f, -0.35f, 0), new Vector2(Random.Range(-0.4f, 0.4f), -2.2f), Color.Lerp(pc, Color.yellow, Random.value), 0.2f, 0.45f);
                    }
                    break;
                case 2: // bomb: nervous wobble, sparking fuse, red pulse
                    rot += Mathf.Sin(t * 14f) * 7f;
                    sr.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), 0.5f + 0.5f * Mathf.Sin(t * 10f));
                    if (emitT <= 0)
                    {
                        emitT = 0.05f;
                        Fx.I.Spark(transform.position + new Vector3(0.18f, 0.58f, 0), Random.insideUnitCircle * 1.8f + Vector2.up, new Color(1f, 0.9f, 0.3f), 0.17f, 0.4f, true);
                    }
                    break;
                case 3: // propeller plane: banks gently, ready to take off
                    rot += Mathf.Sin(t * 3f) * 10f;
                    transform.position += Vector3.zero;
                    break;
                case 4: // light ball: rainbow shimmer
                    sr.color = Color.Lerp(Color.white, Color.HSVToRGB((t * 0.35f) % 1f, 0.5f, 1f), 0.55f);
                    haloSr.color = Color.HSVToRGB((t * 0.35f + 0.3f) % 1f, 0.55f, 1f) * new Color(1, 1, 1, 0) + new Color(0, 0, 0, 0.6f);
                    if (emitT <= 0)
                    {
                        emitT = 0.07f;
                        Fx.I.Spark(transform.position + (Vector3)(Random.insideUnitCircle * 0.5f), Random.insideUnitCircle * 1.2f, Color.HSVToRGB(Random.value, 0.5f, 1f), 0.18f, 0.5f, true);
                    }
                    break;
            }
        }

        void Update()
        {
            UpdateMarker();
            if (dying) return;
            float s = baseScale;
            if (popIn < 1f)
            {
                popIn = Mathf.Min(1f, popIn + Time.deltaTime * 3.5f);
                s *= Fx.OutBack(popIn);
            }
            // gentle idle bob so the board feels alive
            s *= 1f + Mathf.Sin(Time.time * 3f + seed) * 0.015f;
            float rot = 0;
            if (selected)
            {
                s *= 1.18f + Mathf.Sin(Time.time * 18f) * 0.05f;
                rot = Mathf.Sin(Time.time * 22f + seed) * 6f;
            }
            if (wobbleT >= 0)
            {
                wobbleT += Time.deltaTime;
                float k = wobbleT / 0.35f;
                if (k >= 1) wobbleT = -1;
                else { rot += Mathf.Sin(k * 25f) * 10f * (1 - k); }
            }
            if (hinted && !selected)
            {
                float h = Mathf.Abs(Mathf.Sin(Time.time * 5f));
                s *= 1f + 0.13f * h;
                rot += Mathf.Sin(Time.time * 10f) * 6f * h;
            }
            if (power > 0) PowerUpdate(ref s, ref rot);
            float sx = 1f, sy = 1f;
            if (squashT >= 0)
            {
                squashT += Time.deltaTime;
                float k = squashT / 0.28f;
                if (k >= 1f) squashT = -1f;
                else
                {
                    // land: flatten, then spring back with a small overshoot
                    float q = Mathf.Sin(k * Mathf.PI * 2.2f) * (1f - k) * 0.3f * squashAmt;
                    sx = 1f + q; sy = 1f - q;
                }
            }
            transform.localScale = new Vector3(s * sx, s * sy, 1f);
            transform.rotation = Quaternion.Euler(0, 0, rot);
        }

        SpriteRenderer selRing;

        int baseOrder = 10;

        public void SetSelected(bool v)
        {
            if (v && selRing == null)
            {
                var g = new GameObject("SelRing");
                g.transform.SetParent(transform, false);
                selRing = g.AddComponent<SpriteRenderer>();
                selRing.sprite = Util.Glow();
                OwnMaterial(selRing);
                // above the neighbouring items (10) and power halos (11-14), below the selected item itself (20):
                // before, neighbours were drawn over the glow and it looked cut / broken
                selRing.sortingOrder = 16;
                selRing.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                g.transform.localScale = Vector3.one * 1.55f;
            }
            if (selRing != null)
            {
                selRing.enabled = v && !dying;
                if (v)
                {
                    Color c = type >= 0 ? Board.TypeColors[type] : new Color(1f, 0.9f, 0.5f);
                    selRing.color = new Color(c.r, c.g, c.b, 0.6f);
                }
            }
            selected = v;
            sr.sortingOrder = v ? 20 : baseOrder;     // power-ups used to drop to 10 here and vanish under their own halo
        }

        // ---------- propeller lock-on marker (follows the item while it keeps falling) ----------
        SpriteRenderer marker;
        float markerT = -1f;

        public void SetTargeted(bool on)
        {
            if (on && marker == null)
            {
                var g = new GameObject("Target");
                g.transform.SetParent(transform, false);
                marker = g.AddComponent<SpriteRenderer>();
                marker.sortingOrder = 22;
                marker.color = new Color(1f, 0.88f, 0.3f);
                marker.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
            if (marker != null) marker.enabled = on;
            markerT = on ? 0f : -1f;
        }

        void UpdateMarker()
        {
            if (marker == null || markerT < 0f) return;
            markerT += Time.unscaledDeltaTime;
            var frames = Fx.Frames("target");
            if (frames == null || frames.Length == 0) return;
            // play the snap-in once, then hold a frame and keep breathing / turning
            int hold = Mathf.Min(10, frames.Length - 1);
            int f = Mathf.Min((int)(markerT * 30f), hold);
            if (marker.sprite != frames[f]) { marker.sprite = frames[f]; OwnMaterial(marker); }
            // the parent is scaled / rotated by the hint wobble: undo that so the crosshair stays steady
            float parentScale = Mathf.Max(0.01f, transform.localScale.x);
            float breathe = 1f + Mathf.Sin(markerT * 9f) * 0.05f;
            marker.transform.localScale = Vector3.one * (1.45f / parentScale) * breathe;
            marker.transform.rotation = Quaternion.Euler(0, 0, markerT * 60f);
        }

        public void Wobble() { wobbleT = 0; }

        public void Squash(float amount) { squashT = 0f; squashAmt = amount; }

        public void Pop(float delay, Color burstColor, int index)
        {
            dying = true;
            StartCoroutine(PopCo(delay, burstColor, index));
        }

        IEnumerator PopCo(float delay, Color burstColor, int index)
        {
            sr.sortingOrder = 30;
            if (selRing != null) selRing.enabled = false;
            for (float t = 0; t < delay; t += Time.unscaledDeltaTime) yield return null;
            Sfx.I.Play(Sfx.I.pop, Mathf.Min(0.8f + index * 0.09f, 2.4f), 0.8f);
            if (type >= 0) Popped?.Invoke(type, transform.position);
            Fx.I.Play("pop", transform.position, Color.Lerp(burstColor, Color.white, 0.15f), 1.9f);
            Fx.I.Burst(transform.position, burstColor, 6, 5f, 0.2f);
            float d = 0.14f;
            Vector3 from = transform.localScale;
            for (float t = 0; t < d; t += Time.unscaledDeltaTime)
            {
                float k = t / d;
                transform.localScale = from * (1f + 0.5f * Mathf.Sin(k * Mathf.PI * 0.5f)) * (1f - k * 0.3f);
                var c = sr.color; c.a = 1f - k * k; sr.color = c;
                if (shadow != null) shadow.enabled = false;
                yield return null;
            }
            Destroy(gameObject);
        }

        public void Leak()
        {
            dying = true;
            StartCoroutine(LeakCo());
        }

        IEnumerator LeakCo()
        {
            sr.sortingOrder = 5;
            Vector3 p = transform.position;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f;
                transform.position = p + Vector3.down * k * k * 1.5f;
                transform.localScale = Vector3.one * baseScale * (1f - k);
                sr.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f, 0f), k);
                transform.Rotate(0, 0, 400f * Time.deltaTime);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}

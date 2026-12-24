using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// In-game boosters ("tools") picked from the bar under the board. None of them use a move.
    ///   Hammer : tap an item, it is smashed (crates break completely, ice shatters, power-ups go off)
    ///   Cannon : tap a column, a cannon ball clears the whole column
    ///   Freeze : every column stops scrolling for a few seconds
    ///   Spin   : slot machine; every column spins like a reel and stops one by one with new items
    /// </summary>
    public partial class Board
    {
        public event Action<int[], int> OnToolCleared;     // counts per type (6), total. Never uses a move.
        public event Action<int> OnToolFinished;           // tool index, after its animation

        public const float FreezeSeconds = 7f;
        int armed = -1;
        GameObject toolArt;             // the hammer or cannon while it is on screen
        Action armedUsed;
        float freezeT, thawT = 1f;
        SpriteRenderer frost;
        bool spinning;

        public bool Spinning => spinning;
        public int ArmedTool => armed;
        public float FreezeLeft => freezeT;
        float FreezeFactor => freezeT > 0f ? 0f : thawT;

        public void ArmTool(int tool, Action onUsed)
        {
            CancelChain();
            ClearHint();
            armed = tool; armedUsed = onUsed;
        }

        public void DisarmTool() { armed = -1; armedUsed = null; }

        void ResetTools()
        {
            armed = -1; armedUsed = null;
            freezeT = 0f; thawT = 1f;
            if (frost != null) frost.enabled = false;
            spinning = false;
        }

        void ToolDone(int tool)
        {
            var cb = armedUsed;
            armed = -1; armedUsed = null;
            cb?.Invoke();
            OnToolFinished?.Invoke(tool);
        }

        /// <summary>Tap while a tool is armed. Returns true when the tap was used by the tool.</summary>
        bool TryUseArmedTool(Vector3 wp)
        {
            if (armed < 0 || !running || inputLocked) return false;
            if (wp.y < bottomY - 0.3f || wp.y > topY + 0.3f) return true;    // outside the board: keep waiting
            Item best = null; float bd = 0.65f;
            foreach (var l in cols)
                foreach (var it in l)
                {
                    if (it == null || it.dying || it.locked || !InBoard(it)) continue;
                    float d = Vector2.Distance(it.transform.position, wp);
                    if (d < bd) { bd = d; best = it; }
                }
            if (best == null) return true;
            int tool = armed;
            if (tool == 0) StartCoroutine(HammerCo(best));
            else if (tool == 1) StartCoroutine(CannonCo(best.col));
            ToolDone(tool);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Editor-only test hook: uses a tool on an item near the middle of the board.</summary>
        public void DevUseTool(int tool)
        {
            if (tool == 2) { UseFreeze(); return; }
            if (tool == 3) { UseSpin(); return; }
            int c = cols.Count / 2;
            Item target = null;
            foreach (var it in cols[c]) if (it != null && !it.dying && InBoard(it) && it.transform.position.y > (topY + bottomY) / 2f) { target = it; break; }
            if (target == null) return;
            if (tool == 0) StartCoroutine(HammerCo(target)); else StartCoroutine(CannonCo(c));
        }
#endif

        // ---------------------------------------------------------------- hammer
        IEnumerator HammerCo(Item target)
        {
            Busy++;
            var go = toolArt = new GameObject("Hammer");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("UI_Booster_Hammer") ?? Art.Star;
            Item.OwnMaterial(sr);
            sr.sortingOrder = 80;
            float scale = 1.7f / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
            go.transform.localScale = Vector3.one * scale;
            Sfx.I.Play(Sfx.I.whoosh, 1.3f, 0.6f);
            // wind up above the item, then swing down onto it
            for (float t = 0; t < 0.32f; t += Time.unscaledDeltaTime)
            {
                if (target == null) break;
                float k = t / 0.32f;
                Vector3 at = target.transform.position;
                float ang = k < 0.55f ? Mathf.Lerp(0f, 50f, k / 0.55f) : Mathf.Lerp(50f, -35f, Fx.OutBack((k - 0.55f) / 0.45f) * 0.9f);
                go.transform.position = at + new Vector3(0.75f, 0.7f, 0);
                go.transform.rotation = Quaternion.Euler(0, 0, ang);
                yield return null;
            }
            if (target != null && !target.dying)
            {
                Vector3 p = target.transform.position;
                Fx.I.Ring(p, Color.white, 3.2f);
                Fx.I.Flare(p, new Color(1f, 0.85f, 0.5f), 3f, 0.3f);
                Fx.I.Burst(p, new Color(1f, 0.8f, 0.4f), 22, 9f, 0.3f);
                Fx.I.Shake(0.3f, 0.3f);
                Fx.I.HitStop(0.06f);
                Sfx.I.Play(Sfx.I.thud, 1f, 1f);
                Sfx.I.Play(Sfx.I.wood, 1f, 0.8f);
                Haptic.Heavy();
                var cnt = new int[7];
                Smash(target, cnt);
                Report(cnt);
            }
            yield return new WaitForSecondsRealtime(0.18f);
            Destroy(go);
            Busy--;
        }

        /// <summary>Removes one item for a tool: crates break outright, ice shatters together with its item, power-ups go off.</summary>
        void Smash(Item it, int[] cnt)
        {
            if (it == null || it.dying) return;
            if (it.power > 0) { ActivatePower(it, true, cnt); return; }
            if (it.crate > 0) { it.crate = 1; Damage(it); return; }
            it.ink = 0;
            if (it.ice > 0) Damage(it);
            if (it.col < cols.Count) cols[it.col].Remove(it);
            RemoveFromChain(it);
            it.locked = false;
            it.Pop(0f, TypeColors[it.type], 0);
            cnt[it.type]++; cnt[6]++;
        }

        void Report(int[] cnt)
        {
            if (cnt[6] <= 0) return;
            var c6 = new int[6];
            Array.Copy(cnt, c6, 6);
            GameEvents.RaiseItemsCleared(cnt[6]);
            OnToolCleared?.Invoke(c6, cnt[6]);
        }

        // ---------------------------------------------------------------- cannon
        IEnumerator CannonCo(int col)
        {
            Busy++;
            float x = ColX(col);
            var go = toolArt = new GameObject("Cannon");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("UI_Booster_Cannon") ?? Art.Star;
            Item.OwnMaterial(sr);
            sr.sortingOrder = 80;
            float scale = 1.5f / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
            go.transform.rotation = Quaternion.Euler(0, 0, 90f);      // the art points right: aim it up the column
            go.transform.localScale = Vector3.one * scale;
            Vector3 basePos = new Vector3(x, bottomY - 0.2f, 0);
            // the cannon pops up under the column, recoils, and the ball flies up the column
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                float k = Fx.OutBack(Mathf.Clamp01(t / 0.22f));
                go.transform.position = basePos + Vector3.up * (k * 0.6f - 0.6f);
                yield return null;
            }
            Sfx.I.Play(Sfx.I.boom, 1.2f, 0.9f);
            Fx.I.Shake(0.35f, 0.4f);
            Haptic.Heavy();
            var pc = new Color(1f, 0.55f, 0.25f);
            Fx.I.Line(new Vector3(x, bottomY - 0.4f, 0), new Vector3(x, topY + 0.4f, 0), pc, 1.2f, 0.5f);
            Fx.I.Line(new Vector3(x, bottomY - 0.4f, 0), new Vector3(x, topY + 0.4f, 0), Color.white, 0.5f, 0.4f, 56);
            Fx.I.Play("smoke", basePos + Vector3.up * 0.8f, new Color(0.9f, 0.85f, 0.8f), 2.4f);
            var cnt = new int[7];
            var victims = new List<Item>();
            if (col < cols.Count)
                foreach (var it in cols[col]) if (it != null && !it.dying && !it.locked && InBoard(it)) victims.Add(it);
            victims.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            foreach (var v in victims)
            {
                if (v == null || v.dying) continue;
                Fx.I.Burst(v.transform.position, pc, 6, 5f, 0.25f);
                Smash(v, cnt);
                yield return new WaitForSecondsRealtime(0.025f);
            }
            Report(cnt);
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                go.transform.position = basePos + Vector3.down * (t / 0.3f) * 1.2f;
                yield return null;
            }
            Destroy(go);
            Busy--;
        }

        // ---------------------------------------------------------------- freeze
        public void UseFreeze()
        {
            freezeT = FreezeSeconds; thawT = 0f;
            if (frost == null)
            {
                var go = new GameObject("Frost");
                go.transform.SetParent(transform, false);
                frost = go.AddComponent<SpriteRenderer>();
                frost.sprite = Util.Rounded();
                frost.drawMode = SpriteDrawMode.Sliced;
                frost.sortingOrder = 12;
            }
            float w = lvl.columns + 0.25f, h = topY - bottomY;
            frost.size = new Vector2(w, h);
            frost.transform.position = new Vector3(0, (topY + bottomY) / 2f, 0);
            frost.enabled = true;
            Vector3 mid = new Vector3(0, (topY + bottomY) / 2f, 0);
            Fx.I.Flare(mid, new Color(0.6f, 0.9f, 1f), 9f, 0.5f);
            Fx.I.Ring(mid, Color.white, 7f);
            for (int i = 0; i < 30; i++)
                Fx.I.Spark(new Vector3(UnityEngine.Random.Range(-w / 2f, w / 2f), UnityEngine.Random.Range(bottomY, topY), 0),
                    UnityEngine.Random.insideUnitCircle * 1.5f, new Color(0.8f, 0.95f, 1f), 0.35f, 0.9f, true);
            Fx.I.FloatText(mid + Vector3.up, Loc.T("FROZEN!"), new Color(0.6f, 0.92f, 1f), 100);
            Sfx.I.Play(Sfx.I.chime, 0.7f, 0.9f);
            Sfx.I.Play(Sfx.I.crack, 1.4f, 0.6f);
            Haptic.Medium();
            OnToolFinished?.Invoke(2);
        }

        void UpdateTools()
        {
            RecordSnapshots();
            if (freezeT > 0f && running && !inputLocked)
            {
                freezeT -= Time.deltaTime;
                if (UnityEngine.Random.value < Time.deltaTime * 6f && lvl != null)
                    Fx.I.Spark(new Vector3(UnityEngine.Random.Range(-lvl.columns / 2f, lvl.columns / 2f), topY, 0), new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), -1.2f),
                        new Color(0.85f, 0.95f, 1f), 0.25f, 2.5f, true);
                if (freezeT <= 0f) { Sfx.I.Play(Sfx.I.crack, 0.8f, 0.6f); }
            }
            else if (freezeT <= 0f && thawT < 1f) thawT = Mathf.Min(1f, thawT + Time.deltaTime * 1.5f);
            if (frost != null)
            {
                float a = freezeT > 0f ? 0.22f + Mathf.Sin(Time.time * 3f) * 0.03f : 0.22f * (1f - thawT);
                frost.color = new Color(0.6f, 0.88f, 1f, a);
                frost.enabled = a > 0.01f;
            }
        }

        // ---------------------------------------------------------------- slot spin
        public void UseSpin()
        {
            if (!spinning) StartCoroutine(SpinCo());
        }

        IEnumerator SpinCo()
        {
            spinning = true;
            CancelChain();
            ClearHint();
            bool wasRunning = running;
            running = false;
            Sfx.I.Play(Sfx.I.whoosh, 0.8f, 0.7f);
            Fx.I.FloatText(new Vector3(0, (topY + bottomY) / 2f + 1f, 0), Loc.T("SPIN!"), new Color(1f, 0.85f, 0.3f), 110);

            // the whole column moves like a reel (so nothing slides over anything else),
            // but only normal items change type; power-ups and obstacles keep theirs
            int n = cols.Count;
            var reels = new List<Item>[n];
            var movers = new List<Item>[n];
            var baseY = new List<float>[n];
            for (int c = 0; c < n; c++)
            {
                reels[c] = new List<Item>(); movers[c] = new List<Item>(); baseY[c] = new List<float>();
                foreach (var it in cols[c])
                {
                    if (it == null || it.dying || it.locked || it.transform.position.y > topY + 1.5f) continue;
                    movers[c].Add(it); baseY[c].Add(it.transform.position.y);
                    if (it.power == 0 && !it.Blocked) reels[c].Add(it);
                }
            }
            const float spinUp = 0.35f, perColumn = 0.22f, speed = 16f;
            float total = spinUp + perColumn * n + 0.1f;
            var phase = new float[n];
            var stopped = new bool[n];
            float tickT = 0f;
            for (float t = 0; t < total; t += Time.unscaledDeltaTime)
            {
                for (int c = 0; c < n; c++)
                {
                    if (stopped[c]) continue;
                    float stopAt = spinUp + perColumn * (c + 1);
                    if (t >= stopAt)
                    {
                        // reel stops: snap back to the grid with a bounce and a "ding"
                        stopped[c] = true;
                        for (int i = 0; i < movers[c].Count; i++)
                        {
                            var it = movers[c][i];
                            if (it == null || it.dying) continue;
                            it.transform.position = new Vector3(ColX(c), baseY[c][i], 0);
                            it.Squash(0.7f);
                        }
                        Sfx.I.Play(Sfx.I.click, 0.9f + c * 0.08f, 1f);
                        Sfx.I.Play(Sfx.I.thud, 1.3f, 0.5f);
                        Fx.I.Line(new Vector3(ColX(c), bottomY, 0), new Vector3(ColX(c), topY, 0), new Color(1f, 0.85f, 0.4f), 0.9f, 0.18f);
                        Fx.I.Shake(0.08f, 0.1f);
                        Haptic.Light();
                        continue;
                    }
                    // spinning: everything slides down one cell per step; each wrap shifts the types down the reel
                    float sp = speed * Mathf.Clamp01(t / spinUp + 0.2f);
                    float before = phase[c];
                    phase[c] += sp * Time.unscaledDeltaTime;
                    int wraps = Mathf.FloorToInt(phase[c]) - Mathf.FloorToInt(before);
                    for (int w = 0; w < wraps; w++) ShiftReel(reels[c]);
                    float f = phase[c] - Mathf.Floor(phase[c]);
                    for (int i = 0; i < movers[c].Count; i++)
                    {
                        var it = movers[c][i];
                        if (it == null || it.dying) continue;
                        it.transform.position = new Vector3(ColX(c), baseY[c][i] - f, 0);
                    }
                }
                tickT += Time.unscaledDeltaTime;
                if (tickT > 0.06f) { tickT = 0f; Sfx.I.Play(Sfx.I.click, 1.6f + UnityEngine.Random.value * 0.2f, 0.25f); }
                yield return null;
            }
            Fx.I.Confetti(25);
            Sfx.I.Play(Sfx.I.win, 1.2f, 0.6f);
            yield return new WaitForSecondsRealtime(0.15f);
            running = wasRunning;
            spinning = false;
            idle = 0f;
            OnToolFinished?.Invoke(3);
        }

        /// <summary>One reel step: every item takes the type of the one above it, the top gets a fresh random type.</summary>
        void ShiftReel(List<Item> reel)
        {
            for (int i = 0; i < reel.Count; i++)
            {
                var it = reel[i];
                if (it == null || it.dying) continue;
                int t = (i + 1 < reel.Count && reel[i + 1] != null) ? reel[i + 1].type : UnityEngine.Random.Range(0, lvl.types);
                if (t < 0) t = UnityEngine.Random.Range(0, lvl.types);
                it.Retype(t, sprites[t], MatFor(t, it));
            }
        }
    }
}

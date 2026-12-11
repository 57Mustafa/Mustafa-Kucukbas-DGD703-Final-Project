using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// "Rewind" booster. The board records a snapshot once a second (items, their heights and obstacles, plus the
    /// level's score / moves / goal progress through the SessionCapture hook). Rewinding plays the snapshots backwards
    /// so everything visibly runs back to the state of about ten seconds ago.
    /// </summary>
    public partial class Board
    {
        struct ItemState { public int type, power, crate, ice, ink; public float y; }
        class Snap { public List<ItemState>[] cols; public int[] session; }

        readonly List<Snap> snaps = new List<Snap>();
        float snapT;
        bool rewinding;
        public const float SnapEvery = 1f;
        const int MaxSnaps = 11;                          // 10 seconds back (11 points in time)

        public Func<int[]> SessionCapture;
        public Action<int[]> SessionRestore;

        public bool Rewinding => rewinding;
        public bool CanRewind => snaps.Count >= 2 && !rewinding && Busy == 0 && chain.Count == 0 && !spinning && armed < 0;

        void ResetSnaps() { snaps.Clear(); snapT = 0f; rewinding = false; }

        void RecordSnapshots()
        {
            if (lvl == null || !running || inputLocked || rewinding || spinning) return;
            snapT += Time.deltaTime;
            if (snapT < SnapEvery) return;
            if (Busy > 0 || chain.Count > 0) return;        // wait for a calm moment
            snapT = 0f;
            var s = new Snap { cols = new List<ItemState>[cols.Count], session = SessionCapture != null ? SessionCapture() : null };
            for (int c = 0; c < cols.Count; c++)
            {
                var l = new List<ItemState>();
                foreach (var it in cols[c])
                {
                    if (it == null || it.dying) continue;
                    l.Add(new ItemState { type = it.type, power = it.power, crate = it.crate, ice = it.ice, ink = it.ink, y = it.transform.position.y });
                }
                s.cols[c] = l;
            }
            snaps.Add(s);
            if (snaps.Count > MaxSnaps) snaps.RemoveAt(0);
        }

        public void UseRewind(Action done)
        {
            if (!CanRewind) { done?.Invoke(); return; }
            StartCoroutine(RewindCo(done));
        }

        IEnumerator RewindCo(Action done)
        {
            rewinding = true; Busy++;
            CancelChain(); ClearHint();
            bool was = running;
            running = false;
            var plan = new List<Snap>(snaps);
            plan.Reverse();                                   // newest first, oldest last
            float delay = Mathf.Clamp(1.15f / plan.Count, 0.06f, 0.12f);
            Fx.I.Shake(0.15f, 0.3f);
            for (int i = 0; i < plan.Count; i++)
            {
                Restore(plan[i]);
                if (SessionRestore != null && plan[i].session != null) SessionRestore(plan[i].session);
                Sfx.I.Play(Sfx.I.click, 1.1f + i * 0.05f, 0.35f);
                yield return new WaitForSecondsRealtime(delay);
            }
            var oldest = plan[plan.Count - 1];
            snaps.Clear();
            snaps.Add(oldest);
            snapT = 0f;
            combo = 0; idle = 0f;
            Vector3 mid = new Vector3(0, (topY + bottomY) / 2f, 0);
            Fx.I.Ring(mid, new Color(0.6f, 0.85f, 1f), 8f);
            Fx.I.Flare(mid, new Color(0.7f, 0.9f, 1f), 9f, 0.5f);
            Fx.I.FloatText(mid + Vector3.up, Loc.T("BACK IN TIME!"), new Color(0.65f, 0.9f, 1f), 100);
            Sfx.I.Play(Sfx.I.chime, 0.9f, 0.8f);
            Haptic.Medium();
            running = was;
            Busy--; rewinding = false;
            done?.Invoke();
        }

        /// <summary>Rebuilds every column exactly as recorded (items appear at once, no pop-in).</summary>
        void Restore(Snap s)
        {
            foreach (var l in cols) { foreach (var it in l) if (it) Destroy(it.gameObject); l.Clear(); }
            for (int c = 0; c < cols.Count && c < s.cols.Length; c++)
                foreach (var st in s.cols[c]) cols[c].Add(SpawnState(c, st));
        }

        Item SpawnState(int c, ItemState st)
        {
            Item it;
            if (st.power > 0) it = SpawnPower(c, st.y, st.power);
            else
            {
                var go = new GameObject("Item");
                go.transform.SetParent(transform);
                go.transform.position = new Vector3(ColX(c), st.y, 0);
                it = go.AddComponent<Item>();
                int t = Mathf.Clamp(st.type, 0, sprites.Length - 1);
                it.Init(t, sprites[t], c);
                it.sr.sharedMaterial = MatFor(t, it);
                if (st.crate > 0 && crateSprite != null)
                {
                    Sprite sp = st.crate >= 2 && crateStrong != null ? crateStrong
                              : (lvl.crateHp >= 2 && crateStrong != null && crateCracked != null) ? crateCracked : crateSprite;
                    it.MakeCrate(st.crate, sp);
                }
                else if (st.ice > 0 && iceSprite != null) it.Freeze(iceSprite);
                else if (st.ink > 0 && inkSprite != null) it.MakeInk(inkSprite);
            }
            it.ShowInstantly();
            return it;
        }
    }
}

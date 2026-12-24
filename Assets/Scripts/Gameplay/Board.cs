using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrollMatching
{
    /// <summary>Scrolling columns + hold-and-drag chain matching + power-ups.</summary>
    public partial class Board : MonoBehaviour
    {
        public static readonly Color[] TypeColors =
        {
            new Color(1f, 0.3f, 0.35f), new Color(0.3f, 0.6f, 1f), new Color(0.3f, 0.95f, 0.5f),
            new Color(1f, 0.9f, 0.3f), new Color(0.75f, 0.4f, 1f), new Color(1f, 0.6f, 0.2f)
        };
        public static readonly string[] TypeNames = { "Strawberries", "Gems", "Clovers", "Stars", "Grapes", "Oranges" };
        public static readonly string[] PowerNames = { "", "ROCKET!", "BOMB!", "PROPELLER!", "LIGHT BALL!" };

        public Sprite[] sprites;          // 6 item types
        public Sprite[] powerSprites;     // index 1..4 used
        public Sprite glowSprite;
        public Camera cam;
        public bool running;
        public bool inputLocked;          // true during the end-of-level bonus so taps do nothing
        public int preferType = -1;
        public bool preferCrates;       // light ball prefers this type (level goal)
        readonly Material[] mats = new Material[12];

        public event Action<int, int, int> OnChain;        // type, length, combo
        public event Action<int[], int, int> OnPower;      // counts per type, total, power kind
        public event Action<int> OnPowerCreated;           // power kind, fired when a new one appears
        public event Action<int, Vector3> OnObstacleCleared;  // 1 = crate, 2 = ice; world position

        LevelDefinition lvl;
        readonly List<List<Item>> cols = new List<List<Item>>();
        readonly List<Item> chain = new List<Item>();
        LineRenderer line, glowLine;
        Vector3 fingerPos;
        float idle;
        readonly List<Item> hint = new List<Item>();
        public float hintDelay = 5f;
        SpriteRenderer hand;
        float handT, shineT;
        float left, bottomY, topY;
        public float Left => left;
        float comboTimer;
        public int combo;
        /// <summary>Delayed effects still running (propeller flights, new power-ups, tools). The level is only judged once this is 0.</summary>
        public int Busy;
        bool pointerDown;
        SpriteRenderer preview;
        int previewPower;
        float previewPop;

        public void Setup(Camera c, Sprite[] s, Sprite[] powers, Sprite glow)
        {
            cam = c; sprites = s; powerSprites = powers; glowSprite = glow;
            var go = new GameObject("ChainLine");
            go.transform.SetParent(transform);
            line = go.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.numCapVertices = 8; line.numCornerVertices = 8;
            line.sortingOrder = 15;
            line.widthMultiplier = 0.28f;
            line.positionCount = 0;
            var ggo = new GameObject("ChainGlow");
            ggo.transform.SetParent(transform);
            glowLine = ggo.AddComponent<LineRenderer>();
            glowLine.material = line.material;
            glowLine.numCapVertices = 10; glowLine.numCornerVertices = 10;
            glowLine.sortingOrder = 14;
            glowLine.widthMultiplier = 0.75f;
            glowLine.positionCount = 0;
            var pgo = new GameObject("PowerPreview");
            pgo.transform.SetParent(transform);
            preview = pgo.AddComponent<SpriteRenderer>();
            preview.sortingOrder = 70;
            preview.enabled = false;
        }

        public void Build(LevelDefinition d, float bottom, float top)
        {
            Clear();
            LoadObstacleArt();
            lvl = d; bottomY = bottom; topY = top;
            Busy = 0;
            ResetSnaps();
            ResetTools();
            int rowsVisible = Mathf.FloorToInt(top - bottom);
            left = -(d.columns - 1) / 2f;
            for (int c = 0; c < d.columns; c++)
            {
                var list = new List<Item>();
                cols.Add(list);
                for (int r = 0; r < rowsVisible + 1; r++)
                    // items start above the board and rain in (column by column) when play begins
                    list.Add(Spawn(c, bottomY + 0.5f + r + rowsVisible + 1.5f + c * 0.7f));
            }
            combo = 0;
        }

        public float ColX(int c) { return left + c; }

        public void Clear()
        {
            // effects of the old level must not reach the new one (a flying propeller, a power-up being made, a booster)
            StopAllCoroutines();
            Busy = 0;
            if (toolArt != null) Destroy(toolArt);
            foreach (var i in GetComponentsInChildren<Item>(true)) Destroy(i.gameObject);
            cols.Clear(); chain.Clear();
            if (line) line.positionCount = 0;
            pointerDown = false;
        }

        Material MatFor(int slot, Item it)
        {
            // one material per sprite kind avoids wrong-texture batching of different sprites
            if (mats[slot] == null) mats[slot] = new Material(it.sr.sharedMaterial);
            return mats[slot];
        }

        Item Spawn(int c, float y)
        {
            var go = new GameObject("Item");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(ColX(c), y, 0);
            var it = go.AddComponent<Item>();
            int t = UnityEngine.Random.Range(0, lvl.types);
            it.Init(t, sprites[t], c);
            it.sr.sharedMaterial = MatFor(t, it);
            float r = UnityEngine.Random.value;
            if (r < lvl.crateChance && crateSprite != null)
            {
                it.MakeCrate(lvl.crateHp, lvl.crateHp >= 2 && crateStrong != null ? crateStrong : crateSprite);
                // MakeCrate already gave the crate a material for its own texture (normal and strong crates differ)
            }
            else if (r < lvl.crateChance + lvl.iceChance && iceSprite != null) it.Freeze(iceSprite);
            else if (r < lvl.crateChance + lvl.iceChance + lvl.inkChance && inkSprite != null) it.MakeInk(inkSprite);
            return it;
        }

        Sprite crateSprite, crateStrong, crateCracked, iceSprite, inkSprite;

        void LoadObstacleArt()
        {
            if (crateSprite != null) return;
            crateSprite = Art.Get("Crate");
            crateStrong = Art.Get("CrateStrong");
            crateCracked = Art.Get("CrateCracked") ?? crateSprite;
            iceSprite = Art.Get("IceBlock");
            inkSprite = Art.Get("InkBlob");
        }

        /// <summary>Hits an obstacle (from a neighbouring match or a power-up). Returns true when a crate is destroyed.</summary>
        bool Damage(Item it)
        {
            if (it == null || it.dying) return false;
            if (it.ink > 0) { it.RevealInk(sprites[it.type]); return false; }
            Vector3 pos = it.transform.position;
            if (it.crate > 0)
            {
                it.crate--;
                if (it.crate > 0) { it.CrackCrate(crateCracked); return false; }
                if (it.col < cols.Count) cols[it.col].Remove(it);
                RemoveFromChain(it);
                it.locked = false;
                it.Pop(0f, new Color(0.8f, 0.55f, 0.3f), 0);
                Fx.I.Play("smoke", pos, new Color(0.9f, 0.75f, 0.55f), 2.6f);
                Fx.I.Shake(0.08f, 0.12f);
                OnObstacleCleared?.Invoke(1, pos);
                return true;
            }
            if (it.ice > 0)
            {
                it.BreakIce();
                OnObstacleCleared?.Invoke(2, pos);
            }
            return false;
        }

        /// <summary>Obstacles next to popped items take one hit each (once per move).</summary>
        void DamageNeighbours(List<Vector3> popped)
        {
            var hit = new HashSet<Item>();
            foreach (var l in cols)
                foreach (var it in l)
                {
                    if (it == null || it.dying || !it.Blocked || !InBoard(it)) continue;
                    foreach (var p in popped)
                        if (Vector2.Distance(it.transform.position, p) < 1.2f) { hit.Add(it); break; }
                }
            foreach (var it in hit) Damage(it);
        }

        Item SpawnPower(int c, float y, int power)
        {
            var go = new GameObject("Power" + power);
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(ColX(c), y, 0);
            var it = go.AddComponent<Item>();
            it.InitPower(power, powerSprites[power], c);
            it.sr.sharedMaterial = MatFor(6 + power, it);
            return it;
        }

        /// <summary>True while a power-up that can go off is lying on the board.</summary>
        public bool HasWaitingPower => cols.Exists(l => l.Exists(it => it != null && it.power > 0 && !it.dying && !it.locked && InBoard(it)));

        /// <summary>
        /// End-of-level bonus: detonates one power-up that is still waiting on the board (the lowest one first).
        /// Returns false when none is left.
        /// </summary>
        public bool BlastWaitingPower(out Vector3 position)
        {
            Item lowest = null;
            foreach (var l in cols)
                foreach (var it in l)
                    if (it != null && it.power > 0 && !it.dying && !it.locked && InBoard(it) &&
                        (lowest == null || it.transform.position.y < lowest.transform.position.y)) lowest = it;
            position = lowest != null ? lowest.transform.position : Vector3.zero;
            if (lowest == null) return false;
            ActivatePower(lowest, true);
            return true;
        }

        /// <summary>End-of-level bonus: a power-up appears on a random spot and detonates at once.</summary>
        public void BonusBlast(int kind)
        {
            if (cols.Count == 0) return;
            // a normal item gives its place; a few tries, because a column can be empty right after a blast
            Item old = null; int c = 0, idx = 0;
            for (int i = 0; i < 12 && old == null; i++)
            {
                c = UnityEngine.Random.Range(0, cols.Count);
                if (cols[c].Count < 3) continue;
                idx = Mathf.Clamp(cols[c].Count / 2 + UnityEngine.Random.Range(-2, 3), 1, cols[c].Count - 2);
                var candidate = cols[c][idx];
                if (candidate != null && !candidate.dying && !candidate.locked && candidate.power == 0) old = candidate;
            }
            if (old == null) return;
            var list = cols[c];
            var it = SpawnPower(c, old.transform.position.y, kind);
            list[idx] = it;
            Destroy(old.gameObject);
            it.transform.localScale = Vector3.one;
            ActivatePower(it, true);
        }

        /// <summary>Drops a power-up into a random column around the middle of the board (pre-level boosters).</summary>
        public void SpawnStartPower(int power)
        {
            if (cols.Count == 0) return;
            int c = 0, idx = 0;
            // never on top of another power-up: with several boosters one would wipe out the other
            for (int i = 0; i < 30; i++)
            {
                c = UnityEngine.Random.Range(0, cols.Count);
                idx = Mathf.Clamp(cols[c].Count / 2 + UnityEngine.Random.Range(-1, 2), 1, cols[c].Count - 1);
                if (cols[c][idx].power == 0) break;
            }
            var list = cols[c];
            var old = list[idx];
            var it = SpawnPower(c, old.transform.position.y, power);
            list[idx] = it;
            Destroy(old.gameObject);
            Fx.I.Ring(it.transform.position, Item.PowerColors[power], 2.6f);
            Fx.I.Burst(it.transform.position, Item.PowerColors[power], 18, 7f, 0.3f);
        }

        void Update()
        {
            if (lvl == null) return;
            UpdateTools();
            if (running) Scroll(Time.deltaTime);
            HandleInput();
            UpdateLine();
            UpdateHand();
            UpdateShine();
            if (running && !inputLocked && chain.Count == 0)
            {
                idle += Time.deltaTime;
                if (idle > hintDelay && hint.Count == 0) ShowHint();
            }
            UpdatePreview();
            if (combo > 0)
            {
                comboTimer -= Time.deltaTime;
                if (comboTimer <= 0) combo = 0;
            }
        }

        void Scroll(float dt)
        {
            for (int c = 0; c < cols.Count; c++)
            {
                var list = cols[c];
                float speed = lvl.baseSpeed * lvl.columnSpeed[c] * (GameSettings.CalmMode ? GameSettings.CalmFactor : 1f) * FreezeFactor;
                for (int i = 0; i < list.Count; i++)
                {
                    var it = list[i];
                    float y = it.transform.position.y;
                    if (i > 0)
                    {
                        float below = list[i - 1].transform.position.y;
                        float floorY = below + 1f;
                        if (y - floorY > 0.02f)
                        {
                            // gap below: fall with gravity so big holes close with a snap
                            it.vy += 70f * dt;
                            y -= (speed + it.vy) * dt;
                            if (y <= floorY)
                            {
                                y = floorY;
                                if (it.vy > 5f) it.Squash(Mathf.Min(1f, it.vy / 18f));
                                it.vy = 0f;
                            }
                        }
                        else
                        {
                            it.vy = 0f;
                            y = Mathf.Max(y - speed * dt, floorY);
                        }
                    }
                    else if (it.settling || y > bottomY + 1.2f)     // floating bottom item (column emptied): drop it to the floor
                    {
                        // column was emptied (rocket, light ball ...): the first new item drops to the floor
                        it.vy += 70f * dt;
                        y -= it.vy * dt;
                        float floor0 = bottomY + 0.5f;
                        if (y <= floor0)
                        {
                            y = floor0;
                            if (it.vy > 5f) it.Squash(Mathf.Min(1f, it.vy / 18f));
                            it.vy = 0f; it.settling = false;
                        }
                    }
                    else { it.vy = 0f; y -= speed * dt; }
                    it.transform.position = new Vector3(ColX(c), y, 0);
                }
                // items slipping past the bottom are harmless; they just fall away
                if (list.Count > 0 && list[0].transform.position.y < bottomY - 0.35f)
                {
                    var it = list[0];
                    list.RemoveAt(0);
                    RemoveFromChain(it);
                    it.Leak();
                }
                // keep the top fed
                if (list.Count == 0)
                {
                    var first = Spawn(c, topY + 0.5f);
                    first.settling = true;
                    list.Add(first);
                }
                // new items always enter from above the board and fall into the gap, so holes fill instantly
                while (list.Count < 60 && list[list.Count - 1].transform.position.y < topY + 0.2f)
                    list.Add(Spawn(c, Mathf.Max(list[list.Count - 1].transform.position.y + 1f, topY + 0.5f)));
            }
        }

        // ---------- input ----------
        void HandleInput()
        {
            bool down = false;
            Vector2 sp = Vector2.zero;
            bool hasInput = false;

            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                down = touch.phase != UnityEngine.TouchPhase.Ended && touch.phase != UnityEngine.TouchPhase.Canceled;
                sp = touch.position;
                hasInput = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                down = true;
                sp = Touchscreen.current.primaryTouch.position.ReadValue();
                hasInput = true;
            }
            else if (Pointer.current != null)
            {
                down = Pointer.current.press.isPressed;
                sp = Pointer.current.position.ReadValue();
                hasInput = true;
            }
            else if (Input.mousePresent)
            {
                down = Input.GetMouseButton(0);
                sp = Input.mousePosition;
                hasInput = true;
            }

            if (!hasInput) return;
            Vector3 wp = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 10));
            wp.z = 0;
            fingerPos = wp;
            if (down) { idle = 0f; ClearHint(); }

            if (!running || inputLocked) { if (!down) { CancelChain(); pointerDown = false; } return; }

            if (down && !pointerDown && TryUseArmedTool(wp)) { pointerDown = true; return; }
            if (armed >= 0) { if (!down) pointerDown = false; return; }

            if (down && !pointerDown)
            {
                pointerDown = true;
                if (wp.y < bottomY - 0.3f || wp.y > topY + 0.3f) return;
                var it = ItemAt(wp, 0.55f);
                if (it != null)
                {
                    // a power-up is used by tapping it, or by dragging it into a chain / onto another power-up
                    AddToChain(it);
                    Sfx.I.Play(Sfx.I.pickUp);
                    Haptic.Light();
                }
            }
            else if (down && pointerDown && chain.Count > 0)
            {
                var it = ItemAt(wp, 0.45f);
                if (it != null && it != chain[chain.Count - 1])
                {
                    if (chain.Count >= 2 && it == chain[chain.Count - 2])
                    {
                        chain[chain.Count - 1].SetSelected(false);
                        chain.RemoveAt(chain.Count - 1);
                        Sfx.I.Play(Sfx.I.click, 0.8f, 0.6f);
                    }
                    else if (!chain.Contains(it) && CanJoin(it) &&
                             Vector2.Distance(it.transform.position, chain[chain.Count - 1].transform.position) < 1.6f)
                    {
                        AddToChain(it);
                        Sfx.I.PlayNote(chain.Count - 1);
                        // power-ups have type -1: use their own colour
                        Fx.I.Burst(it.transform.position, it.power > 0 ? Item.PowerColors[it.power] : TypeColors[it.type], 3, 2.5f, 0.15f);
                        // the tick gets firmer as the chain reaches power-up length, so the finger "feels" the 5th item
                        if (chain.Count == 5 || chain.Count == 6 || chain.Count == 7 || chain.Count == 9) Haptic.Light(); else Haptic.Tick();
                    }
                }
            }
            else if (!down && pointerDown)
            {
                pointerDown = false;
                ReleaseChain();
            }
        }

        /// <summary>Type of the normal items in the current chain (-1 while it only holds power-ups).</summary>
        int ChainType()
        {
            foreach (var i in chain) if (i.power == 0) return i.type;
            return -1;
        }

        bool CanJoin(Item it)
        {
            if (it.power > 0) return true;
            int t = ChainType();
            return t < 0 || it.type == t;
        }

        int NormalCount() { int n = 0; foreach (var i in chain) if (i.power == 0) n++; return n; }
        bool HasPower() { foreach (var i in chain) if (i.power > 0) return true; return false; }

        Item ItemAt(Vector3 wp, float radius)
        {
            Item best = null; float bd = radius;
            foreach (var l in cols)
                foreach (var it in l)
                {
                    if (it == null || it.dying || it.locked || it.Blocked) continue;
                    float d = Vector2.Distance(it.transform.position, wp);
                    if (d < bd) { bd = d; best = it; }
                }
            return best;
        }

        void AddToChain(Item it) { chain.Add(it); it.SetSelected(true); }

        void RemoveFromChain(Item it) { if (chain.Remove(it)) it.SetSelected(false); }

        void CancelChain()
        {
            foreach (var it in chain) if (it) it.SetSelected(false);
            chain.Clear();
        }

        void ReleaseChain()
        {
            if (chain.Count == 0) return;
            var powers = chain.FindAll(i => i.power > 0);
            if (powers.Count == 0) { ReleaseNormal(); return; }
            if (chain.Count == 1)                      // plain tap on a power-up
            {
                var p = powers[0];
                p.SetSelected(false);
                chain.Clear();
                ActivatePower(p);
                return;
            }
            ReleasePowerChain(powers, chain.FindAll(i => i.power == 0));
        }

        /// <summary>Power-up(s) dragged together with normal items and / or each other.</summary>
        void ReleasePowerChain(List<Item> powers, List<Item> normals)
        {
            var cnt = new int[7];                      // 0-5 per type, 6 = total
            bool super = powers.Count >= 2;
            // a long chain (5+) through a power-up powers it up AND still leaves a new power-up behind
            bool boosted = super || normals.Count >= 5;
            int newPower = normals.Count >= 5 ? PowerForChain(normals.Count) : 0;
            int lastCol = 0; float lastY = 0; Vector3 center = Vector3.zero;
            if (normals.Count > 0)
            {
                var last = normals[normals.Count - 1];
                lastCol = last.col; lastY = last.transform.position.y;
                foreach (var it in normals) center += it.transform.position;
                center /= normals.Count;
            }
            for (int i = 0; i < normals.Count; i++)
            {
                var it = normals[i];
                cols[it.col].Remove(it);
                it.SetSelected(false);
                it.Pop(i * 0.045f, TypeColors[it.type], i);
                cnt[it.type]++; cnt[6]++;
            }
            var popped2 = new List<Vector3>();
            foreach (var it in normals) popped2.Add(it.transform.position);
            DamageNeighbours(popped2);
            foreach (var p in powers) p.SetSelected(false);
            chain.Clear();
            int strongest = 0;
            foreach (var p in powers) { strongest = Mathf.Max(strongest, p.power); ActivatePower(p, true, cnt, boosted); }
            if (newPower > 0) StartCoroutine(CreatePower(lastCol, lastY, newPower, normals.Count * 0.045f + 0.25f, center));
            if (boosted && !super)
            {
                Vector3 mid = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.6f, 10));
                Fx.I.FloatText(mid, Loc.T("POWERED UP!"), new Color(1f, 0.85f, 0.35f), 100);
            }
            combo++; comboTimer = 2.5f;
            foreach (var p in powers) GameEvents.RaisePowerUsed(p.power);
            GameEvents.RaiseItemsCleared(cnt[6]);
            if (super)
            {
                Vector3 mid = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.6f, 10));
                Fx.I.FloatText(mid, Loc.T("SUPER BLAST!"), new Color(1f, 0.9f, 0.4f), 110);
                Fx.I.Confetti(50);
            }
            var cnt6 = new int[6];
            System.Array.Copy(cnt, cnt6, 6);
            OnPower?.Invoke(cnt6, cnt[6], strongest);
        }

        void ReleaseNormal()
        {
            if (chain.Count < 3)
            {
                foreach (var it in chain) { it.SetSelected(false); it.Wobble(); }
                if (chain.Count > 1) Sfx.I.Play(Sfx.I.click, 0.6f);
                chain.Clear();
                return;
            }
            int n = chain.Count;
            int type = chain[0].type;
            var last = chain[n - 1];
            int lastCol = last.col;
            float lastY = last.transform.position.y;
            combo++; comboTimer = 2.5f;
            Vector3 center = Vector3.zero;
            var poppedPos = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                var it = chain[i];
                center += it.transform.position;
                poppedPos.Add(it.transform.position);
                cols[it.col].Remove(it);
                it.SetSelected(false);
                it.Pop(i * 0.045f, TypeColors[type], i);
            }
            center /= n;
            DamageNeighbours(poppedPos);
            chain.Clear();
            Fx.I.Shake(0.05f + n * 0.02f, 0.2f + n * 0.02f);
            if (n >= 5) Fx.I.HitStop(0.05f + Mathf.Min(0.06f, n * 0.006f));
            Sfx.I.Play(Sfx.I.whoosh, 1f + n * 0.03f, 0.5f);
            Haptic.Medium();

            // long chains leave a power-up behind
            int pw = n >= 9 ? 4 : n >= 7 ? 3 : n >= 6 ? 2 : n >= 5 ? 1 : 0;
            if (pw > 0) StartCoroutine(CreatePower(lastCol, lastY, pw, n * 0.045f, center));

            GameEvents.RaiseChain(n);
            GameEvents.RaiseItemsCleared(n);
            OnChain?.Invoke(type, n, combo);
            Fx.I.FloatText(center, "+" + (n * 10 * (n - 2) * Mathf.Max(1, combo)), TypeColors[type], 70);
        }

        IEnumerator CreatePower(int c, float y, int pw, float delay, Vector3 from)
        {
            Busy++;
            yield return new WaitForSecondsRealtime(delay + 0.1f);
            Busy--;
            if (c >= cols.Count) yield break;
            var list = cols[c];
            var it = SpawnPower(c, y, pw);
            int idx = 0;
            while (idx < list.Count && list[idx].transform.position.y < y) idx++;
            list.Insert(idx, it);
            var pc = Item.PowerColors[pw];
            Vector3 pos = it.transform.position;
            // energy gathers from the popped chain into the new power-up
            for (int i = 0; i < 4; i++) Fx.I.Bolt(from + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.6f), pos, pc, 0.16f, 0.3f, 4);
            Fx.I.Flare(pos, pc, 3.6f, 0.5f);
            Fx.I.Play("sparkle", pos, Color.Lerp(pc, Color.white, 0.5f), 3.2f, 30f, 61);
            Fx.I.Flare(pos, Color.white, 1.8f, 0.25f);
            Fx.I.Ring(pos, Color.white, 3.8f);
            Fx.I.Ring(pos, pc, 2.4f);
            Fx.I.Burst(pos, pc, 26, 9f, 0.34f);
            Fx.I.Shake(0.14f, 0.25f);
            Sfx.I.Play(Sfx.I.win, 1.7f, 0.55f);
            Sfx.I.Play(Sfx.I.pop, 0.6f, 0.8f);
            Haptic.Medium();
            Fx.I.FloatText(pos + Vector3.up * 1.1f, Loc.T(PowerNames[pw]), Color.Lerp(pc, Color.white, 0.4f), 80);
            GameEvents.RaisePowerCreated(pw);
            yield return new WaitForSecondsRealtime(0.55f);
            OnPowerCreated?.Invoke(pw);
        }

        // ---------- power-ups ----------
        bool InBoard(Item it)
        {
            float y = it.transform.position.y;
            return y > bottomY - 0.2f && y < topY + 0.2f;
        }

        void ActivatePower(Item p, bool silent = false, int[] acc = null, bool big = false)
        {
            var victims = new List<Item>();
            Vector3 pp = p.transform.position;
            switch (p.power)
            {
                case 1: // rocket: whole column + whole row
                    foreach (var l in cols)
                        foreach (var it in l)
                            if (it != p && !it.dying && !it.locked && it.power == 0 && InBoard(it) &&
                                ((big ? Mathf.Abs(it.col - p.col) <= 1 : it.col == p.col) || Mathf.Abs(it.transform.position.y - pp.y) < (big ? 1.6f : 0.55f))) victims.Add(it);
                    break;
                case 2: // bomb: radius
                    foreach (var l in cols)
                        foreach (var it in l)
                            if (it != p && !it.dying && !it.locked && it.power == 0 && InBoard(it) &&
                                Vector2.Distance(it.transform.position, pp) < (big ? 3.4f : 1.85f)) victims.Add(it);
                    break;
                case 3: // propeller: flies to the items your goal still needs (then random ones)
                    var goalItems = new List<Item>();
                    var all = new List<Item>();
                    foreach (var l in cols)
                        foreach (var it in l)
                        {
                            if (it == p || it.dying || it.locked || it.power != 0 || !InBoard(it)) continue;
                            if (preferCrates ? it.crate > 0 : (it.type == preferType && it.crate == 0)) goalItems.Add(it); else all.Add(it);
                        }
                    int want = big ? 14 : 7;
                    while (victims.Count < want && goalItems.Count > 0)
                    {
                        int k = UnityEngine.Random.Range(0, goalItems.Count);
                        victims.Add(goalItems[k]); goalItems.RemoveAt(k);
                    }
                    while (victims.Count < want && all.Count > 0)
                    {
                        int k = UnityEngine.Random.Range(0, all.Count);
                        victims.Add(all[k]); all.RemoveAt(k);
                    }
                    break;
                case 4: // light ball: every item of one type
                    var counts = new int[6];
                    foreach (var l in cols) foreach (var it in l) if (!it.dying && it.power == 0 && it.crate == 0 && InBoard(it)) counts[it.type]++;
                    int target = (preferType >= 0 && preferType < 6 && counts[preferType] > 0) ? preferType : 0;
                    if (target != preferType) for (int t = 1; t < 6; t++) if (counts[t] > counts[target]) target = t;
                    foreach (var l in cols) foreach (var it in l) if (!it.dying && it.power == 0 && InBoard(it) && (it.crate > 0 ? big : (big || it.type == target))) victims.Add(it);
                    break;
            }

            cols[p.col].Remove(p);
            RemoveFromChain(p);
            var cnt = new int[6];
            if (p.power != 3)
            {
                // crates in the blast take one hit instead of being counted as items
                for (int i = victims.Count - 1; i >= 0; i--)
                    if (victims[i].crate > 0) { Damage(victims[i]); victims.RemoveAt(i); }
            }
            for (int i = 0; i < victims.Count; i++)
            {
                var v = victims[i];
                if (v.ice > 0 && p.power != 3) Damage(v);
                if (v.crate == 0) cnt[v.type]++;
                // propeller targets stay in their column (so nothing falls through them) until the propeller arrives
                if (p.power == 3) { v.locked = true; RemoveFromChain(v); }
                else cols[v.col].Remove(v);
            }

            PowerFx(p, pp, victims);
            Fx.I.Play("blast", pp, Color.Lerp(Item.PowerColors[p.power], Color.white, 0.25f), big ? 11f : p.power == 2 ? 7.5f : 5f, 30f, 59);
            if (big)
            {
                Fx.I.Flare(pp, Color.white, 9f, 0.6f);
                Fx.I.Ring(pp, new Color(1f, 0.9f, 0.4f), 8f);
                Fx.I.Shake(0.7f, 0.6f);
            }
            if (acc != null)
            {
                for (int t = 0; t < 6; t++) acc[t] += cnt[t];
                acc[6] += victims.Count;
            }
            AudioClip[] powerSounds = { null, Sfx.I.rocket, Sfx.I.boom, Sfx.I.whirr, Sfx.I.zap };
            Sfx.I.Play(powerSounds[p.power], 1f, 0.9f);
            Sfx.I.Play(Sfx.I.thud, 0.8f, 0.6f);
            Haptic.Heavy();
            if (silent) return;      // bonus blasts do not count as moves, combos or quest progress
            combo++; comboTimer = 2.5f;
            GameEvents.RaisePowerUsed(p.power);
            GameEvents.RaiseItemsCleared(victims.Count);
            OnPower?.Invoke(cnt, victims.Count, p.power);
        }

        void PowerFx(Item p, Vector3 pp, List<Item> victims)
        {
            var pc = Item.PowerColors[p.power];
            float halfW = lvl.columns * 0.5f + 0.4f;
            switch (p.power)
            {
                case 1: // ROCKET: a column beam and a row beam
                    Fx.I.Line(new Vector3(pp.x, bottomY - 0.4f, 0), new Vector3(pp.x, topY + 0.4f, 0), pc, 1.15f, 0.55f);
                    Fx.I.Line(new Vector3(pp.x, bottomY - 0.4f, 0), new Vector3(pp.x, topY + 0.4f, 0), Color.white, 0.5f, 0.45f, 56);
                    Fx.I.Line(new Vector3(-halfW, pp.y, 0), new Vector3(halfW, pp.y, 0), pc, 0.95f, 0.55f);
                    Fx.I.Line(new Vector3(-halfW, pp.y, 0), new Vector3(halfW, pp.y, 0), Color.white, 0.4f, 0.45f, 56);
                    Fx.I.Flare(pp, pc, 4f, 0.45f);
                    Fx.I.Ring(pp, Color.white, 4f);
                    StartCoroutine(RocketSparks(pp));
                    for (int i = 0; i < victims.Count; i++)
                        victims[i].Pop(0.04f + Vector2.Distance(victims[i].transform.position, pp) * 0.045f, TypeColors[victims[i].type], i);
                    p.Pop(0f, pc, 0);
                    Fx.I.Shake(0.4f, 0.45f);
                    Fx.I.HitStop(0.1f);
                    break;
                case 2: // BOMB: fireball and a big shockwave
                    Fx.I.Flare(pp, new Color(1f, 0.5f, 0.2f), 7f, 0.5f);
                    Fx.I.Flare(pp, new Color(1f, 0.95f, 0.6f), 3.5f, 0.3f);
                    Fx.I.Ring(pp, pc, 6.5f);
                    Fx.I.Ring(pp, Color.white, 4.8f);
                    Fx.I.Burst(pp, new Color(1f, 0.6f, 0.25f), 44, 13f, 0.4f);
                    for (int i = 0; i < victims.Count; i++)
                        victims[i].Pop(0.05f + Vector2.Distance(victims[i].transform.position, pp) * 0.06f, TypeColors[victims[i].type], i);
                    p.Pop(0f, pc, 0);
                    Fx.I.Shake(0.55f, 0.55f);
                    Fx.I.HitStop(0.12f);
                    break;
                case 3: // PROPELLER: flies off to its targets
                    Fx.I.Flare(pp, pc, 2.5f, 0.3f);
                    Fx.I.Ring(pp, Color.white, 2.6f);
                    StartCoroutine(PropellerCo(p, victims));
                    Fx.I.Shake(0.15f, 0.2f);
                    break;
                case 4: // LIGHT BALL: lightning to every target
                    Fx.I.Flare(pp, Color.white, 4.2f, 0.5f);
                    Fx.I.Ring(pp, pc, 5f);
                    for (int i = 0; i < victims.Count; i++)
                    {
                        var v = victims[i];
                        if (i < 24) Fx.I.Bolt(pp, v.transform.position, Color.Lerp(TypeColors[v.type], Color.white, 0.2f), 0.24f, 0.45f, 5);
                        Fx.I.Flare(v.transform.position, TypeColors[v.type], 2.2f, 0.4f);
                        v.Pop(0.3f + i * 0.03f, TypeColors[v.type], i);
                    }
                    p.Pop(0.25f, pc, 0);
                    Fx.I.Shake(0.4f, 0.6f);
                    Fx.I.HitStop(0.1f);
                    break;
            }
        }

        IEnumerator RocketSparks(Vector3 pos)
        {
            var c = new Color(1f, 0.7f, 0.35f);
            for (int i = 1; i <= 10; i++)
            {
                Fx.I.Burst(pos + Vector3.up * i * 0.9f, c, 3, 3f, 0.28f);
                Fx.I.Burst(pos + Vector3.down * i * 0.9f, c, 3, 3f, 0.28f);
                if (i <= 4)
                {
                    Fx.I.Burst(pos + Vector3.right * i * 1.0f, c, 3, 3f, 0.28f);
                    Fx.I.Burst(pos + Vector3.left * i * 1.0f, c, 3, 3f, 0.28f);
                }
                yield return new WaitForSecondsRealtime(0.02f);
            }
        }

        IEnumerator PropellerCo(Item p, List<Item> victims)
        {
            Busy++;
            p.dying = true;               // Item.Update stops; we animate manually
            p.sr.sortingOrder = 60;
            var pc = Item.PowerColors[3];
            // 1) lock-on: every target gets a contracting ring so the player sees what will be hit
            foreach (var v in victims)
                if (v != null) { v.hinted = true; v.SetTargeted(true); }
            // 2) wind-up: the propeller lifts and spins faster
            Vector3 start = p.transform.position;
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.35f;
                p.transform.position = start + Vector3.up * Mathf.Sin(k * Mathf.PI * 0.5f) * 0.5f;
                p.transform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.4f, k);
                p.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(k * 20f) * 8f * (1f - k));   // engine shakes, then lift off
                yield return null;
            }
            Sfx.I.Play(Sfx.I.whoosh, 1.4f, 0.7f);
            for (int i = 0; i < victims.Count; i++)
            {
                var v = victims[i];
                if (v == null || v.dying) continue;          // slipped off the board meanwhile
                Vector3 from = p.transform.position, to = v.transform.position;
                float dur = 0.2f;
                for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
                {
                    float k = t / dur;
                    if (v != null && !v.dying) to = v.transform.position;       // the target keeps moving with its column
                    Vector3 prev = p.transform.position;
                    p.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                    Vector3 dir = p.transform.position - prev;
                    if (dir.sqrMagnitude > 1e-6f)
                    {
                        // the plane flies nose first (the art's nose points ~-25 degrees (right, slightly down))
                        float want = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - PlaneNoseAngle;
                        p.transform.rotation = Quaternion.Slerp(p.transform.rotation, Quaternion.Euler(0, 0, want), 0.5f);
                    }
                    Fx.I.Spark(p.transform.position, UnityEngine.Random.insideUnitCircle * 1.5f, pc, 0.28f, 0.4f, true);
                    yield return null;
                }
                if (v != null && !v.dying && v.crate > 0)
                {
                    v.locked = false;
                    v.hinted = false;
                    v.SetTargeted(false);
                    Damage(v);
                    Fx.I.Ring(to, Color.white, 2f);
                    continue;
                }
                if (v != null && !v.dying && v.ice > 0) Damage(v);
                if (v != null && !v.dying)
                {
                    if (v.col < cols.Count) cols[v.col].Remove(v);
                    v.locked = false;
                    Fx.I.Flare(to, TypeColors[v.type], 2.2f, 0.3f);
                    Fx.I.Ring(to, Color.white, 2f);
                    v.Pop(0f, TypeColors[v.type], i);
                    Fx.I.Shake(0.1f, 0.12f);
                }
            }
            Fx.I.Flare(p.transform.position, pc, 3f, 0.35f);
            p.Pop(0f, pc, 0);
            Busy--;
        }

        const float PlaneNoseAngle = -25f;

        static int PowerForChain(int n) { return n >= 9 ? 4 : n >= 7 ? 3 : n >= 6 ? 2 : n >= 5 ? 1 : 0; }

        // shows which power-up the current chain would create, floating next to the finger
        void UpdatePreview()
        {
            int normalsInChain = NormalCount();
            int pw = normalsInChain >= 5 && running ? PowerForChain(normalsInChain) : 0;
            if (pw != previewPower)
            {
                previewPower = pw;
                if (pw > 0)
                {
                    preview.sprite = powerSprites[pw];
                    previewPop = 0f;
                    var pos = chain[chain.Count - 1].transform.position;
                    Fx.I.Ring(pos, Item.PowerColors[pw], 2.2f);
                    Fx.I.Burst(pos, Item.PowerColors[pw], 10, 6f, 0.28f);
                    Sfx.I.Play(Sfx.I.win, 1.9f, 0.4f);
                    Haptic.Medium();
                }
            }
            preview.enabled = pw > 0 && chain.Count > 0;
            if (!preview.enabled) return;
            previewPop = Mathf.Min(1f, previewPop + Time.unscaledDeltaTime * 4f);
            var last = chain[chain.Count - 1].transform.position;
            float bob = Mathf.Sin(Time.time * 8f) * 0.08f;
            preview.transform.position = last + new Vector3(0.75f, 1.0f + bob, 0);
            preview.transform.localScale = Vector3.one * 0.85f * Fx.OutElastic(previewPop);
            preview.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 6f) * 8f);
        }

        void UpdateLine()
        {
            int n = chain.Count;
            bool band = pointerDown && n > 0;            // a stretchy segment follows the finger
            int count = n == 0 ? 0 : n + (band ? 1 : 0);
            line.positionCount = count;
            glowLine.positionCount = count;
            if (count == 0) return;
            for (int i = 0; i < n; i++)
            {
                var p = chain[i].transform.position;
                line.SetPosition(i, p);
                glowLine.SetPosition(i, p);
            }
            if (band)
            {
                Vector3 last = chain[n - 1].transform.position;
                Vector3 to = Vector3.Lerp(last, fingerPos, 0.85f);
                line.SetPosition(n, to);
                glowLine.SetPosition(n, to);
            }
            int t = ChainType();
            var c = t >= 0 ? TypeColors[t] : new Color(1f, 0.9f, 0.4f);
            // bright core in the item colour, dark navy outline around it: reads clearly on every background
            var light = Color.Lerp(c, Color.white, 0.25f);
            line.startColor = light; line.endColor = light;
            var edge = new Color(0.12f, 0.05f, 0.28f, 1f);
            glowLine.startColor = edge; glowLine.endColor = edge;
            float grow = Mathf.Min(0.05f, n * 0.006f);       // slightly thicker as the chain gets longer
            line.widthMultiplier = 0.2f + grow;
            glowLine.widthMultiplier = 0.32f + grow;
        }

        // ---------- tutorial hand: drags along the hinted chain ----------
        void UpdateHand()
        {
            // a hinted item can pop, fall off or be hit by a power-up at any time: drop the hint then
            foreach (var h in hint)
                if (h == null || h.dying || h.locked || h.Blocked) { ClearHint(); idle = 0f; break; }
            if (hint.Count < 2 || !running || chain.Count > 0)
            {
                if (hand != null) hand.enabled = false;
                handT = 0f;
                return;
            }
            if (hand == null)
            {
                var g = new GameObject("TutorialHand");
                g.transform.SetParent(transform);
                hand = g.AddComponent<SpriteRenderer>();
                hand.sprite = Art.Get("UI_Icon_Hand");
                hand.sortingOrder = 80;
            }
            if (hand.sprite == null) return;
            hand.enabled = true;
            handT += Time.deltaTime;
            // one loop: press (0.3 s), drag along the path (0.35 s per link), hold, fade
            float press = 0.3f, perLink = 0.35f, drag = perLink * (hint.Count - 1), loop = press + drag + 0.7f;
            float t = handT % loop;
            Vector3 pos;
            float alpha = 1f, sc = 1f;
            if (t < press) { pos = hint[0].transform.position; sc = Mathf.Lerp(1.15f, 0.95f, t / press); }
            else if (t < press + drag)
            {
                float u = (t - press) / perLink;
                int i = Mathf.Min(hint.Count - 2, (int)u);
                float f = u - i; f = f * f * (3f - 2f * f);
                pos = Vector3.Lerp(hint[i].transform.position, hint[i + 1].transform.position, f);
                sc = 0.95f;
            }
            else { pos = hint[hint.Count - 1].transform.position; alpha = 1f - (t - press - drag) / 0.7f; }
            // the fingertip sits on the item; the sprite's pointing finger is at its top-left
            hand.transform.position = pos + new Vector3(0.16f, -0.36f, 0);
            hand.transform.localScale = Vector3.one * 0.85f * sc;
            hand.transform.rotation = Quaternion.Euler(0, 0, 12f);
            hand.color = new Color(1, 1, 1, alpha);
        }

        // ---------- idle shine: a random item twinkles now and then ----------
        void UpdateShine()
        {
            if (!running || GameSettings.ReduceEffects) return;
            shineT -= Time.deltaTime;
            if (shineT > 0f || cols.Count == 0) return;
            shineT = UnityEngine.Random.Range(0.5f, 1.1f);
            var l = cols[UnityEngine.Random.Range(0, cols.Count)];
            if (l.Count == 0) return;
            var it = l[UnityEngine.Random.Range(0, l.Count)];
            if (it == null || it.dying || it.Blocked || !InBoard(it)) return;
            // small twinkle on the top-right corner only (a bigger one sat on the item and looked like a white blob)
            Fx.I.Play("sparkle", it.transform.position + new Vector3(0.3f, 0.3f, 0), new Color(1f, 1f, 1f, 0.9f), 0.32f, 30f, 25, false);
        }

        // ---------- idle hint ----------
        void ClearHint()
        {
            foreach (var it in hint) if (it != null) it.hinted = false;
            hint.Clear();
        }

        /// <summary>Highlights a valid chain (goal colour first) after a few idle seconds.</summary>
        void ShowHint()
        {
            var path = new List<Item>();
            for (int pass = 0; pass < 2 && path.Count < 3; pass++)
                foreach (var l in cols)
                {
                    foreach (var start in l)
                    {
                        if (start == null || start.dying || start.locked || start.Blocked || start.power > 0 || !InBoard(start)) continue;
                        if (pass == 0 && start.type != preferType) continue;
                        path.Clear();
                        path.Add(start);
                        if (Extend(path, 4)) break;
                    }
                    if (path.Count >= 3) break;
                }
            if (path.Count < 3) { idle = 0f; return; }
            foreach (var it in path) { it.hinted = true; hint.Add(it); }
        }

        bool Extend(List<Item> path, int want)
        {
            if (path.Count >= want) return true;
            var last = path[path.Count - 1];
            foreach (var l in cols)
                foreach (var it in l)
                {
                    if (it == null || it.dying || it.locked || it.Blocked || it.power > 0 || it.type != last.type || path.Contains(it) || !InBoard(it)) continue;
                    if (Vector2.Distance(it.transform.position, last.transform.position) >= 1.5f) continue;
                    path.Add(it);
                    if (Extend(path, want)) return true;
                    if (path.Count >= 3) return true;           // a 3-chain is good enough
                    path.RemoveAt(path.Count - 1);
                }
            return path.Count >= 3;
        }

        public int ChainLength => chain.Count;
        public Color ChainColor { get { int t = ChainType(); return t >= 0 ? TypeColors[t] : new Color(1f, 0.85f, 0.35f); } }
    }
}

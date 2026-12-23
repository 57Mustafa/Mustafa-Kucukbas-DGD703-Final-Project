using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Procedurally synthesized sound effects (no audio files needed).
    /// Uses a small pool of AudioSources: with a single source, changing the pitch for one sound
    /// (rising chain notes) also bent every other sound that was still playing.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        AudioSource[] pool;
        int next;
        public AudioClip pick, pop, leak, win, lose, whoosh, click, pickUp;
        public AudioClip boom, rocket, whirr, zap, coin, chime, crack, thud;
        public AudioClip open, close, toggle, error, confirm, select, jingleWin, jingleLose;

        const int Rate = 44100;

        /// <summary>Makes the sounds once; they stay alive when the scene changes.</summary>
        public static Sfx Create()
        {
            if (I != null) return I;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<Sfx>();
            s.pool = new AudioSource[10];
            for (int i = 0; i < s.pool.Length; i++) { s.pool[i] = go.AddComponent<AudioSource>(); s.pool[i].playOnAwake = false; }
            s.Build();
            I = s;
            return s;
        }

        void Build()
        {
            pick = Pluck(880, 0.12f, 0.45f, 3f);                 // soft marimba tick for each chain link
            pickUp = Pluck(660, 0.1f, 0.4f, 3f);
            pop = Bubble(0.17f, 0.6f);                             // juicy item pop
            leak = Tone(180, 0.35f, 0.5f, Wave.Saw, 0.4f);
            win = Arp(new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.11f);
            lose = Arp(new[] { 392f, 330f, 262f, 196f }, 0.18f);
            whoosh = Noise(0.25f, 0.35f, 0.05f, 0.5f);
            click = Pluck(1200, 0.05f, 0.35f, 6f);
            boom = Boom(0.6f, 0.9f);                               // bomb
            rocket = Noise(0.45f, 0.5f, 0.02f, 0.9f, true);        // rising whoosh
            whirr = Whirr(0.6f, 0.45f);                            // propeller
            zap = Zap(0.5f, 0.45f);                                // light ball
            coin = Bell(new[] { 1568f, 2093f }, 0.09f, 0.35f);
            chime = Bell(new[] { 1046f, 1318f, 1568f }, 0.07f, 0.35f);
            crack = Crack(0.18f, 0.6f);                            // crate / ice
            thud = Boom(0.2f, 0.5f);
            LoadRecorded();
        }

        static AudioClip Rec(string name) { return Resources.Load<AudioClip>("Audio/SFX_" + Util.Pascal(name.Substring(4))); }

        /// <summary>
        /// Recorded sounds (Kenney, CC0 - see Credits) replace the synthesized UI sounds when present.
        /// Change a mapping here to swap a sound; anything missing falls back to the synthesized version.
        /// </summary>
        /// <summary>Chain notes, one per link, climbing C major pentatonic (sfx_note00..11).</summary>
        public AudioClip[] notes;
        public AudioClip rewind, slotTick, slotStop;
        public AudioClip wood;

        /// <summary>
        /// The game's own sound set (Tools/generate_sfx.py): one soft, cohesive palette in C major pentatonic.
        /// Anything missing falls back to the older synthesized sound.
        /// </summary>
        void LoadRecorded()
        {
            var list = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < 12; i++) { var n = Rec("sfx_note" + i.ToString("00")); if (n != null) list.Add(n); }
            notes = list.Count > 0 ? list.ToArray() : null;
            click = Rec("sfx_click") ?? click;
            select = Rec("sfx_select") ?? pickUp;
            open = Rec("sfx_open") ?? whoosh;
            close = Rec("sfx_close") ?? click;
            toggle = Rec("sfx_toggle") ?? click;
            error = Rec("sfx_error") ?? leak;
            confirm = Rec("sfx_confirm") ?? chime;
            coin = Rec("sfx_coin") ?? coin;
            pick = notes != null ? notes[0] : pick;
            pickUp = Rec("sfx_pickup") ?? pickUp;
            pop = Rec("sfx_pop") ?? pop;
            whoosh = Rec("sfx_release") ?? whoosh;
            crack = Rec("sfx_ice") ?? crack;
            wood = Rec("sfx_crate") ?? crack;
            thud = Rec("sfx_thud") ?? thud;
            boom = Rec("sfx_bomb") ?? boom;
            rocket = Rec("sfx_rocket") ?? rocket;
            whirr = Rec("sfx_plane") ?? whirr;
            zap = Rec("sfx_lightball") ?? zap;
            win = Rec("sfx_power_new") ?? win;
            chime = Rec("sfx_chime") ?? chime;
            jingleWin = Rec("sfx_jingle_win");
            jingleLose = Rec("sfx_jingle_lose");
            leak = Rec("sfx_leak") ?? error;
            rewind = Rec("sfx_rewind") ?? whoosh;
            slotTick = Rec("sfx_slot_tick") ?? click;
            slotStop = Rec("sfx_slot_stop") ?? thud;
        }

        /// <summary>Chain step n (0-based): the next note up the scale.</summary>
        public void PlayNote(int n, float vol = 0.7f)
        {
            if (notes == null) { Play(pick, 0.85f + n * 0.08f, vol); return; }
            Play(notes[Mathf.Clamp(n, 0, notes.Length - 1)], 1f, vol);
        }

        public void Play(AudioClip c, float pitch = 1f, float vol = 1f)
        {
            if (c == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.pitch = 1f + Mathf.Clamp(pitch - 1f, -0.6f, 1.4f) * 0.3f;
            s.PlayOneShot(c, vol);
        }

        enum Wave { Sine, Saw }

        static AudioClip Make(string n, float[] d)
        {
            var c = AudioClip.Create(n, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float t, float attack, float decayPow) { return Mathf.Min(1f, t * attack) * Mathf.Pow(1f - t, decayPow); }

        static AudioClip Tone(float f, float len, float vol, Wave w, float sweep, float bubble = 0f)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                ph += f * Mathf.Lerp(1f, sweep, t) / Rate;
                float s = w == Wave.Sine ? Mathf.Sin(ph * 6.2831853f) : (ph % 1f) * 2f - 1f;
                if (bubble > 0) s += bubble * Mathf.Sin(ph * 6.2831853f * 2f);
                d[i] = s * Env(t, 30f, 2f) * vol;
            }
            return Make("tone", d);
        }

        /// <summary>Mallet-like pluck: sine + octave partial with a fast exponential decay.</summary>
        static AudioClip Pluck(float f, float len, float vol, float decay)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = i / (float)n;
                float e = Mathf.Exp(-t * decay * 12f) * Mathf.Min(1f, k * 200f);
                d[i] = (Mathf.Sin(6.2831853f * f * t) + 0.35f * Mathf.Sin(6.2831853f * f * 2.01f * t) + 0.12f * Mathf.Sin(6.2831853f * f * 3.98f * t)) * e * vol;
            }
            return Make("pluck", d);
        }

        /// <summary>Bubble pop: quick upward pitch blip plus a tiny click.</summary>
        static AudioClip Bubble(float len, float vol)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            float ph = 0;
            var r = new System.Random(9);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float f = Mathf.Lerp(380f, 1150f, Mathf.Sqrt(k));
                ph += f / Rate;
                float s = Mathf.Sin(ph * 6.2831853f) * Env(k, 60f, 2.5f);
                if (i < 220) s += (float)(r.NextDouble() * 2 - 1) * (1f - i / 220f) * 0.5f;
                d[i] = s * vol;
            }
            return Make("bubble", d);
        }

        static AudioClip Boom(float len, float vol)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var r = new System.Random(3);
            float ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                ph += Mathf.Lerp(120f, 38f, Mathf.Sqrt(k)) / Rate;
                lp += ((float)(r.NextDouble() * 2 - 1) - lp) * Mathf.Lerp(0.35f, 0.02f, k);
                float s = Mathf.Sin(ph * 6.2831853f) * 0.9f + lp * 0.8f;
                d[i] = s * Env(k, 80f, 2.2f) * vol;
            }
            return Make("boom", d);
        }

        static AudioClip Noise(float len, float vol, float lpFrom, float lpTo, bool rising = false)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var r = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float s = (float)(r.NextDouble() * 2 - 1);
                lp += (s - lp) * Mathf.Lerp(lpFrom, lpTo, t);
                float env = rising ? Mathf.Pow(t, 0.6f) * Mathf.Min(1f, (1f - t) * 8f) : Mathf.Sin(t * Mathf.PI);
                d[i] = lp * env * vol * (rising ? 1.6f : 1f);
            }
            return Make("noise", d);
        }

        static AudioClip Whirr(float len, float vol)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var r = new System.Random(5);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = i / (float)n;
                lp += ((float)(r.NextDouble() * 2 - 1) - lp) * 0.2f;
                float chop = 0.5f + 0.5f * Mathf.Sin(6.2831853f * Mathf.Lerp(18f, 34f, k) * t);   // blade chop
                d[i] = (lp * 1.4f * chop + 0.25f * Mathf.Sin(6.2831853f * 220f * t) * chop) * Mathf.Sin(k * Mathf.PI) * vol;
            }
            return Make("whirr", d);
        }

        static AudioClip Zap(float len, float vol)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = i / (float)n;
                float f = 600f + 900f * Mathf.Repeat(k * 6f, 1f);          // sparkling up-sweeps
                ph += f / Rate;
                float mod = Mathf.Sin(6.2831853f * 90f * t) * 2.5f;
                d[i] = Mathf.Sin(ph * 6.2831853f + mod) * Env(k, 40f, 1.5f) * vol;
            }
            return Make("zap", d);
        }

        static AudioClip Bell(float[] notes, float step, float vol)
        {
            int n = (int)(Rate * (step * notes.Length + 0.45f));
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int s0 = (int)(k * step * Rate);
                for (int i = 0; s0 + i < n; i++)
                {
                    float t = i / (float)Rate;
                    float e = Mathf.Exp(-t * 7f) * Mathf.Min(1f, i / 80f);
                    d[s0 + i] += (Mathf.Sin(6.2831853f * notes[k] * t) + 0.4f * Mathf.Sin(6.2831853f * notes[k] * 2.76f * t)) * e * vol * 0.6f;
                }
            }
            return Make("bell", d);
        }

        static AudioClip Crack(float len, float vol)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var r = new System.Random(11);
            float hp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float s = (float)(r.NextDouble() * 2 - 1);
                hp = 0.7f * (hp + s - prev); prev = s;               // bright, crackly noise
                float burst = (i % 900) < 250 ? 1f : 0.25f;
                d[i] = hp * burst * Env(k, 200f, 2.5f) * vol;
            }
            return Make("crack", d);
        }

        static AudioClip Arp(float[] notes, float step)
        {
            int n = (int)(Rate * step * (notes.Length + 2));
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * step * Rate);
                int len = (int)(step * 2.2f * Rate);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = i / (float)len;
                    float s = Mathf.Sin(6.2831853f * notes[k] * i / Rate) + 0.3f * Mathf.Sin(12.566f * notes[k] * i / Rate);
                    d[start + i] += s * Mathf.Pow(1f - t, 2f) * 0.3f;
                }
            }
            return Make("arp", d);
        }
    }
}

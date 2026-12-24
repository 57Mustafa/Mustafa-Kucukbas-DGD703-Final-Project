using System.Collections.Generic;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// All sound effects of the game. The files are in Assets/Audio/Resources/Audio as SFX_*
    /// (free CC0 recordings, see the credits in the README).
    /// Uses a small pool of AudioSources: with a single source, changing the pitch for one sound
    /// (rising chain notes) also bent every other sound that was still playing.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;

        // menus
        public AudioClip click, select, open, close, toggle, error, confirm, coin, chime;
        // board
        public AudioClip pick, pickUp, pop, whoosh, crack, wood, thud, leak, win;
        // powers and boosters
        public AudioClip boom, rocket, whirr, zap, rewind, slotTick, slotStop;
        public AudioClip jingleWin, jingleLose;

        /// <summary>Chain notes, one per link: a marimba climbing the G major pentatonic scale (the key of the game music).</summary>
        AudioClip[] notes;

        AudioSource[] pool;
        int next;

        /// <summary>Loads the sounds once; they stay alive when the scene changes.</summary>
        public static Sfx Create()
        {
            if (I != null) return I;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Sfx>();
            I.pool = new AudioSource[10];
            for (int i = 0; i < I.pool.Length; i++) { I.pool[i] = go.AddComponent<AudioSource>(); I.pool[i].playOnAwake = false; }
            I.LoadAll();
            return I;
        }

        static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX_" + name);
            if (clip == null) Debug.LogWarning("Sound not found: SFX_" + name);
            return clip;
        }

        void LoadAll()
        {
            click = Load("Click");
            select = Load("Select");
            open = Load("Open");
            close = Load("Close");
            toggle = Load("Toggle");
            error = Load("Error");
            confirm = Load("Confirm");
            coin = Load("Coin");
            chime = Load("Chime");

            pickUp = Load("Pickup");
            pop = Load("Pop");
            whoosh = Load("Release");
            crack = Load("Ice");
            wood = Load("Crate");
            thud = Load("Thud");
            leak = Load("Leak");
            win = Load("PowerNew");

            boom = Load("Bomb");
            rocket = Load("Rocket");
            whirr = Load("Plane");
            zap = Load("Lightball");
            rewind = Load("Rewind");
            slotTick = Load("SlotTick");
            slotStop = Load("SlotStop");

            jingleWin = Load("JingleWin");
            jingleLose = Load("JingleLose");

            var list = new List<AudioClip>();
            for (int i = 0; i < 12; i++) list.Add(Load("Note" + i.ToString("00")));
            notes = list.ToArray();
            pick = notes[0];
        }

        /// <summary>Chain step n (0-based): the next note up the scale.</summary>
        public void PlayNote(int n, float vol = 0.7f) => Play(notes[Mathf.Clamp(n, 0, notes.Length - 1)], 1f, vol);

        public void Play(AudioClip c, float pitch = 1f, float vol = 1f)
        {
            if (c == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.pitch = 1f + Mathf.Clamp(pitch - 1f, -0.6f, 1.4f) * 0.3f;
            s.PlayOneShot(c, vol);
            // the music steps back while a win or lose melody plays
            if (c == jingleWin || c == jingleLose) MusicPlayer.Duck(c.length);
        }
    }
}

using UnityEngine;

namespace Nabz
{
    /// Procedural sound until the ElevenLabs set arrives: wind that roars with speed, pearl chimes that climb in pitch
    /// as you chain them, gate bells, whooshes, landings, drone pops.
    public class Sfx : MonoBehaviour
    {
        public static AudioClip Chime, Bell, Whoosh, Land, Pop;
        public static float Speed;
        public static bool Hush;                  // the heartbeat of silence at the top of a drop
        static int lastClick = -1;
        static AudioClip click;
        public static void Click(float s)
        {
            int k = Mathf.FloorToInt(s / 1.6f);
            if (k == lastClick || inst == null) return;
            lastClick = k;
            if (click == null) click = Tone("click", 0.04f, 1800f, 900f, 0.5f, 0.8f);
            inst.oneShot.PlayOneShot(click, 0.35f);
        }
        static Sfx inst;
        AudioSource wind, oneShot;
        float chain; float chainTimer;

        public static void Create(Transform listener)
        {
            var g = new GameObject("Sfx");
            g.transform.SetParent(listener, false);
            inst = g.AddComponent<Sfx>();
            Chime = Tone("chime", 0.25f, 1320f, 2640f, 0.4f);
            Bell = Tone("bell", 0.9f, 660f, 990f, 0.55f);
            Land = Tone("land", 0.25f, 90f, 60f, 0.9f, 0.5f);
            Pop = Tone("pop", 0.18f, 300f, 900f, 0.8f, 0.6f);
            Whoosh = Noise("whoosh", 0.7f, true);
            inst.wind = g.AddComponent<AudioSource>();
            inst.wind.clip = Noise("wind", 2f, false);
            inst.wind.loop = true; inst.wind.volume = 0f; inst.wind.Play();
            inst.oneShot = g.AddComponent<AudioSource>();
        }

        static AudioClip Tone(string name, float len, float f0, float f1, float vol, float noise = 0f)
        {
            int rate = 44100, n = (int)(rate * len);
            var d = new float[n];
            float ph = 0f, ph2 = 0f;
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, Mathf.Sqrt(t));
                ph += 2f * Mathf.PI * f / rate; ph2 += 2f * Mathf.PI * f * 2.01f / rate;
                float env = Mathf.Exp(-5f * t) * Mathf.Min(1f, i / 200f);
                d[i] = (Mathf.Sin(ph) * 0.7f + Mathf.Sin(ph2) * 0.3f + (float)(rnd.NextDouble() * 2 - 1) * noise) * env * vol;
            }
            var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
        }

        static AudioClip Noise(string name, float len, bool swell)
        {
            int rate = 44100, n = (int)(rate * len);
            var d = new float[n];
            var rnd = new System.Random(3);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp += (w - lp) * 0.08f; lp2 += (lp - lp2) * 0.15f;
                float t = (float)i / n;
                float env = swell ? Mathf.Sin(Mathf.PI * t) : 1f;
                d[i] = lp2 * 2.2f * env;
            }
            if (!swell) // loop seam
                for (int i = 0; i < 2000; i++) { float k = i / 2000f; d[i] = d[i] * k + d[n - 2000 + i] * (1 - k); }
            var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
        }

        // ---- ElevenLabs sound library (Resources/Audio). Missing clips fall back to the procedural set.
        static readonly System.Collections.Generic.Dictionary<string, AudioClip> lib = new System.Collections.Generic.Dictionary<string, AudioClip>();
        public static AudioClip Clip(string name)
        {
            if (lib.TryGetValue(name, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) c = name.Contains("roar") || name.Contains("stomp") || name.Contains("burst") || name.Contains("crumble") || name.Contains("blast") ? Land
                           : name.Contains("lock") || name.Contains("acquire") ? Chime : name.Contains("pod") || name.Contains("rare") ? Bell
                           : name.Contains("zap") || name.Contains("shield") ? Pop : Whoosh;
            lib[name] = c;
            return c;
        }

        AudioSource[] pool; int poolIx; AudioSource loopSrc; string loopName;
        /// Positional one-shot: you hear where a creature or attack is coming from.
        public static void PlayAt(AudioClip c, Vector3 pos, float vol, float pitch = 1f)
        {
            if (inst == null || c == null) return;
            if (inst.pool == null)
            {
                inst.pool = new AudioSource[10];
                for (int i = 0; i < inst.pool.Length; i++)
                {
                    var g = new GameObject("Sfx3D"); g.transform.SetParent(inst.transform.parent == null ? null : inst.transform.root, true);
                    var a = g.AddComponent<AudioSource>();
                    a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 8f; a.maxDistance = 220f; a.dopplerLevel = 0.3f; a.playOnAwake = false;
                    inst.pool[i] = a;
                }
            }
            var src = inst.pool[inst.poolIx++ % inst.pool.Length];
            src.transform.position = pos; src.pitch = pitch; src.clip = c; src.volume = vol; src.Play();
        }

        /// A looping sound (the laser hum) switched on and off by gameplay.
        public static void Loop(string name, bool on)
        {
            if (inst == null) return;
            if (inst.loopSrc == null) { inst.loopSrc = inst.gameObject.AddComponent<AudioSource>(); inst.loopSrc.loop = true; inst.loopSrc.volume = 0.6f; }
            if (on && (inst.loopName != name || !inst.loopSrc.isPlaying)) { inst.loopSrc.clip = Clip(name); inst.loopName = name; inst.loopSrc.Play(); }
            else if (!on && inst.loopSrc.isPlaying && inst.loopName == name) inst.loopSrc.Stop();
        }

        public static void Play(AudioClip c, float vol, float pitch)
        {
            if (inst == null || c == null) return;
            inst.oneShot.pitch = pitch;
            inst.oneShot.PlayOneShot(c, vol);
        }

        /// Pearl pickup: each pearl in a quick chain rings a little higher.
        public static void PearlChime()
        {
            if (inst == null) return;
            inst.chain = inst.chainTimer > 0f ? Mathf.Min(inst.chain + 1f, 12f) : 0f;
            inst.chainTimer = 0.6f;
            Play(Chime, 0.5f, 1f + inst.chain * 0.06f);
        }

        void Update()
        {
            chainTimer -= Time.unscaledDeltaTime;
            float s = Mathf.Clamp01(Speed);
            wind.volume = Mathf.Lerp(wind.volume, Hush ? 0.01f : 0.05f + s * s * 0.95f, Time.unscaledDeltaTime * (Hush ? 8f : 4f));
            wind.pitch = 0.6f + s * 1.1f;
        }
    }
}

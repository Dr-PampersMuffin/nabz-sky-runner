using System.Collections.Generic;
using UnityEngine;

namespace Nabz.FrontEnd
{
    /// Procedural sound so the front end has music and effects with zero imported audio.
    /// Swap in ElevenLabs tracks by assigning NabzAudio.MusicOverride before the intro starts.
    public class NabzAudio : MonoBehaviour
    {
        public static NabzAudio I;
        public static AudioClip MusicOverride;
        AudioSource sfx, music;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        const int Rate = 22050;
        float musicTarget;

        public static NabzAudio Create(Transform parent)
        {
            var go = new GameObject("NabzAudio");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<NabzAudio>();
            I.sfx = go.AddComponent<AudioSource>(); I.sfx.playOnAwake = false;
            I.music = go.AddComponent<AudioSource>(); I.music.loop = true; I.music.volume = 0f; I.music.playOnAwake = false;
            return I;
        }

        public void Play(string id, float vol = 0.7f) { if (sfx) sfx.PlayOneShot(Get(id), vol); }

        public void StartMusic(float fadeTo = 0.45f)
        {
            if (!NabzSettings.MusicOn) return;
            if (!music.isPlaying) { music.clip = MusicOverride ? MusicOverride : Theme(); music.Play(); }
            musicTarget = fadeTo;
        }
        public void FadeMusic(float to) { musicTarget = NabzSettings.MusicOn ? to : 0f; }

        void Update()
        {
            if (music) music.volume = Mathf.MoveTowards(music.volume, musicTarget, Time.unscaledDeltaTime * 0.35f);
        }

        AudioClip Get(string id)
        {
            if (cache.TryGetValue(id, out var c) && c) return c;
            float dur; System.Func<float, float, float> f;
            var rng = new System.Random(id.GetHashCode());
            float Noise() => (float)rng.NextDouble() * 2f - 1f;
            switch (id)
            {
                case "heart": dur = 0.5f; f = (t, p) => Mathf.Sin(2f * Mathf.PI * 55f * t) * Env(t, 0.005f, 0.12f) + 0.8f * Mathf.Sin(2f * Mathf.PI * 48f * t) * Env(t - 0.2f, 0.005f, 0.15f); break;
                case "whoosh": dur = 1.4f; { float lp = 0f; f = (t, p) => { float k = Mathf.Lerp(0.02f, 0.4f, Mathf.Sin(p * Mathf.PI)); lp += (Noise() - lp) * k; return lp * Mathf.Sin(p * Mathf.PI) * 1.6f; }; } break;
                case "boom": dur = 1.6f; { float lp = 0f; f = (t, p) => { lp += (Noise() - lp) * 0.05f; return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 30f, p) * t) * 0.8f + lp * 2f) * Env(t, 0.003f, 0.7f); }; } break;
                case "chime": dur = 1.6f; f = (t, p) => (Mathf.Sin(2f * Mathf.PI * 1046.5f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1568f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 2093f * t)) * 0.35f * Env(t, 0.004f, 0.9f); break;
                case "sparkle": dur = 0.35f; f = (t, p) => Mathf.Sin(2f * Mathf.PI * (2600f + 900f * p) * t) * 0.4f * Env(t, 0.002f, 0.12f); break;
                case "tick": dur = 0.06f; f = (t, p) => Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.5f * Env(t, 0.001f, 0.02f); break;
                case "select": dur = 0.5f; f = (t, p) => (Mathf.Sin(2f * Mathf.PI * 784f * t) * Env(t, 0.002f, 0.15f) + Mathf.Sin(2f * Mathf.PI * 1175f * t) * Env(t - 0.08f, 0.002f, 0.25f)) * 0.5f; break;
                case "back": dur = 0.3f; f = (t, p) => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(700f, 350f, p) * t) * 0.45f * Env(t, 0.002f, 0.1f); break;
                case "zuzu": dur = 0.45f; f = (t, p) => Mathf.Sin(2f * Mathf.PI * (1400f + 800f * Mathf.Sin(p * 18f)) * t) * 0.3f * Env(t, 0.005f, 0.2f); break;
                default: dur = 0.1f; f = (t, p) => 0f; break;
            }
            int n = Mathf.Max(1, (int)(Rate * dur));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1f, 1f);
            c = AudioClip.Create(id, n, 1, Rate, false);
            c.SetData(data, 0);
            cache[id] = c;
            return c;
        }

        static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            return t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        }

        /// 16 s heroic loop: warm pad chords (Am F C G) plus a sparkling arpeggio and soft pulse.
        AudioClip Theme()
        {
            const float bpm = 120f, len = 16f;
            int n = (int)(Rate * len);
            var d = new float[n];
            float[][] chords = {
                new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f },
                new[] { 261.63f, 329.63f, 392f }, new[] { 196f, 246.94f, 293.66f } };
            float beat = 60f / bpm;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int bar = (int)(t / (beat * 4f)) % 4;
                float inBar = t % (beat * 4f);
                var ch = chords[bar];
                float pad = 0f;
                foreach (var hz in ch) pad += Mathf.Sin(2f * Mathf.PI * hz * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * hz * 1.003f * t) * 0.3f;
                pad *= 0.09f * Mathf.Clamp01(inBar * 4f) * Mathf.Clamp01((beat * 4f - inBar) * 6f + 0.3f);
                float step = beat / 2f;
                int si = (int)(t / step);
                float st = t - si * step;
                float arpHz = ch[si % 3] * (si % 6 < 3 ? 2f : 4f);
                float arp = Mathf.Sin(2f * Mathf.PI * arpHz * t) * Env(st, 0.003f, 0.12f) * 0.12f;
                float kt = t % beat;
                float kick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 45f, Mathf.Clamp01(kt * 8f)) * kt) * Env(kt, 0.002f, 0.09f) * 0.25f;
                d[i] = Mathf.Clamp(pad + arp + kick, -1f, 1f);
            }
            var c = AudioClip.Create("NabzTheme", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}

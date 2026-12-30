using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// All sound: the ambience bed (Fog, Hospital, Below), the music layer, spatial one-shots and loops.
    /// Clips live in Resources/Audio (rendered by tools/greymere/sound.py).
    public class Snd : MonoBehaviour
    {
        public static Snd I;
        static readonly Dictionary<string, AudioClip> lib = new Dictionary<string, AudioClip>();
        AudioSource ambA, ambB, music, ui;
        bool aOn = true;
        string ambName = "", musicName = "";
        float musicTarget, ambVol = 0.8f;

        public static AudioClip Clip(string name)
        {
            if (lib.TryGetValue(name, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            lib[name] = c;
            if (c == null) Debug.LogWarning("[Snd] missing clip " + name);
            return c;
        }

        public static void Create(Transform listener)
        {
            var g = new GameObject("Snd"); g.transform.SetParent(listener, false);
            I = g.AddComponent<Snd>();
            I.ambA = I.Src(g, true); I.ambB = I.Src(g, true); I.music = I.Src(g, true); I.ui = I.Src(g, false);
        }

        AudioSource Src(GameObject g, bool loop)
        {
            var s = g.AddComponent<AudioSource>(); s.loop = loop; s.spatialBlend = 0f; s.playOnAwake = false; s.volume = 0f;
            return s;
        }

        /// Crossfade the ambience bed to another loop.
        public static void Ambience(string name, float vol = 0.8f)
        {
            if (I == null || I.ambName == name) return;
            I.ambName = name; I.ambVol = vol;
            var to = I.aOn ? I.ambB : I.ambA; I.aOn = !I.aOn;
            to.clip = name == "silence" ? null : Clip(name); to.volume = 0f; if (to.clip != null) to.Play(); else to.Stop();
        }

        public static void Music(string name, float vol = 0.7f)
        {
            if (I == null) return;
            if (name == null) { I.musicTarget = 0f; I.musicName = ""; return; }
            if (I.musicName != name) { I.musicName = name; I.music.clip = Clip(name); I.music.volume = 0f; I.music.Play(); }
            I.musicTarget = vol;
        }

        /// A 2D sound in the player's head (stingers, heartbeat, the cassette).
        public static void Head(string name, float vol = 1f, float pitch = 1f)
        {
            if (I == null) return;
            I.ui.pitch = pitch; I.ui.PlayOneShot(Clip(name), vol);
        }

        /// A sound at a place in the world: you hear exactly where it is.
        public static AudioSource At(string name, Vector3 pos, float vol = 1f, float pitch = 1f, float range = 30f)
        {
            var c = Clip(name); if (c == null) return null;
            var g = new GameObject("snd_" + name); g.transform.position = pos;
            var s = g.AddComponent<AudioSource>();
            s.clip = c; s.volume = vol; s.pitch = pitch; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f; s.maxDistance = range; s.dopplerLevel = 0f; s.Play();
            Destroy(g, c.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return s;
        }

        /// A looping spatial sound attached to something (a creature's breath, a crackling candle head).
        public static AudioSource Loop(string name, Transform on, float vol = 1f, float range = 20f)
        {
            var s = on.gameObject.AddComponent<AudioSource>();
            s.clip = Clip(name); s.loop = true; s.volume = vol; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f; s.maxDistance = range; s.dopplerLevel = 0f;
            s.time = Random.value * (s.clip != null ? s.clip.length * 0.9f : 0f);
            s.Play();
            return s;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var on = aOn ? ambA : ambB; var off = aOn ? ambB : ambA;
            on.volume = Mathf.MoveTowards(on.volume, ambVol, dt * 0.4f);
            off.volume = Mathf.MoveTowards(off.volume, 0f, dt * 0.4f);
            if (off.volume <= 0f && off.isPlaying) off.Stop();
            music.volume = Mathf.MoveTowards(music.volume, musicTarget, dt * 0.35f);
            if (music.volume <= 0f && musicTarget <= 0f && music.isPlaying) music.Stop();
        }
    }
}

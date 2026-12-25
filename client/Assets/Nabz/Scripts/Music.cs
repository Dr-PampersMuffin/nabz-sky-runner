using UnityEngine;

namespace Nabz
{
    /// Adaptive music director. Two sources crossfade between the world's ride theme, the boss theme and the victory
    /// fanfare. While riding, the mix reacts to the action: a low-pass filter opens up with speed (slow = muffled and
    /// calm, fast = full and bright), loops and airtime give a lift, and the music ducks briefly at the silent crest
    /// of a big drop and when a giant reptile roars. Clips live in Resources/Music (original ElevenLabs compositions);
    /// if one is missing, the director stays silent rather than failing.
    public class Music : MonoBehaviour
    {
        public static Music I;
        AudioSource a, b; AudioLowPassFilter lpA, lpB;
        AudioSource cur;
        string playing;
        Rider rider;
        float duck = 1f, stinger;
        public static float Volume = 0.55f;

        public static Music Create(Rider r)
        {
            var m = new GameObject("Music").AddComponent<Music>();
            I = m; m.rider = r;
            m.a = Src(m.gameObject, out m.lpA); m.b = Src(m.gameObject, out m.lpB);
            m.cur = m.a;
            return m;
        }

        static AudioSource Src(GameObject g, out AudioLowPassFilter lp)
        {
            var c = new GameObject("MusicSrc").AddComponent<AudioSource>();
            c.transform.SetParent(g.transform, false);
            c.loop = true; c.playOnAwake = false; c.spatialBlend = 0f; c.volume = 0f; c.priority = 0;
            lp = c.gameObject.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
            return c;
        }

        public void Play(string name, bool loop = true)
        {
            if (playing == name) return;
            var clip = Resources.Load<AudioClip>("Music/" + name);
            if (clip == null) { Debug.LogWarning("[NABZ] music missing: " + name); return; }
            playing = name;
            var next = cur == a ? b : a;
            next.clip = clip; next.loop = loop; next.volume = 0f; next.time = 0f; next.Play();
            cur = next;
        }

        public void Duck(float to, float seconds) { duck = Mathf.Min(duck, to); stinger = Mathf.Max(stinger, seconds); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = PauseMenu.I != null && PauseMenu.I.Open;
            if (stinger > 0f) stinger -= dt; else duck = Mathf.MoveTowards(duck, 1f, dt * 0.8f);
            float target = (Nabz.FrontEnd.NabzSettings.MusicOn ? Volume : 0f) * duck * (paused ? 0.35f : 1f) * (Sfx.Hush ? 0.25f : 1f);
            var other = cur == a ? b : a;
            cur.volume = Mathf.MoveTowards(cur.volume, target, dt * 0.6f);
            other.volume = Mathf.MoveTowards(other.volume, 0f, dt * 0.6f);
            if (other.volume <= 0f && other.isPlaying) other.Stop();

            // intensity from the ride: speed opens the filter, flight and boss are always full
            float speed01 = rider != null ? Mathf.Clamp01(rider.Speed / 45f) : 1f;
            bool full = rider == null || rider.State == Rider.Mode.Fly || rider.State == Rider.Mode.Gap || (playing != null && playing.StartsWith("music_boss"));
            float cutoff = full ? 22000f : Mathf.Lerp(1800f, 22000f, speed01 * speed01);
            var lp = cur == a ? lpA : lpB;
            lp.cutoffFrequency = Mathf.Lerp(lp.cutoffFrequency, cutoff, dt * 3f);
        }
    }
}

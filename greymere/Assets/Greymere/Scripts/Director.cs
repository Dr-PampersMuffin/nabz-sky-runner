using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// The dread director. Fear runs like a heartbeat: it builds for minutes (sounds without sources, a light that
    /// dies, footsteps that stop when you stop), hits once, then lets you breathe. It never repeats a scare in the
    /// same place, and it learns which kind of scare makes this player look behind them.
    public class Director : MonoBehaviour
    {
        public static Director I;
        public float Dread;                 // 0..100, what the heartbeat and breathing follow
        public bool Enabled = true;
        public float Tension = 0.5f;        // set by the story: how hard the director may push here
        float nextT = 20f, calm, follow, followStep;
        Vector3 lastScare = Vector3.one * 9999f;
        readonly Dictionary<string, int> used = new Dictionary<string, int>();
        float lookBack;                     // how much this player checks behind them
        Vector3 prevFwd;

        public static Director Create() { var g = new GameObject("Director"); I = g.AddComponent<Director>(); return I; }

        void Update()
        {
            var p = Player.I; if (p == null || p.Paused) return;
            float dt = Time.deltaTime;
            // read the player's body: fast head turns and looking back raise dread
            Vector3 f = p.Head.forward; f.y = 0f;
            float turn = Vector3.Angle(prevFwd, f) / Mathf.Max(dt, 0.001f); prevFwd = f;
            if (turn > 220f) { Dread += dt * 18f; lookBack += dt; }
            float near = Monster.NearestDistance(p.Head.position);
            float target = Mathf.Clamp01(1f - near / 20f) * 80f + (Below.Active ? 25f : 0f) + (p.FlashOn ? 0f : 10f);
            Dread = Mathf.MoveTowards(Dread, Mathf.Max(target, Dread * 0.995f), dt * 12f);
            Dread = Mathf.Clamp(Dread - dt * (calm > 0f ? 6f : 1.2f), 0f, 100f);
            calm -= dt;
            if (follow > 0f) Follow(p, dt);
            if (!Enabled) return;
            nextT -= dt * (0.5f + Tension);
            if (nextT <= 0f && calm <= 0f && !Below.Running) { Scare(p); nextT = Random.Range(22f, 48f); }
        }

        bool Fresh(string kind, Vector3 at)
        {
            if (Vector3.Distance(at, lastScare) < 12f) return false;
            used.TryGetValue(kind, out int n);
            return n < 3;
        }

        void Used(string kind, Vector3 at) { used.TryGetValue(kind, out int n); used[kind] = n + 1; lastScare = at; Dread = Mathf.Min(100f, Dread + 25f); }

        void Scare(Player p)
        {
            Vector3 back = -p.Head.forward; back.y = 0f; back.Normalize();
            Vector3 at = p.Feet;
            var options = new List<string> { "breath", "steps", "music", "slam", "flicker", "watcher", "whisper" };
            if (LevelScare != null) { options.Add("level"); options.Add("level"); options.Add("level"); }
            if (lookBack > 3f) { options.Add("breath"); options.Add("steps"); }       // they fear what's behind them: lean on it
            for (int tries = 0; tries < 6; tries++)
            {
                string k = options[Random.Range(0, options.Count)];
                if (!Fresh(k, at)) continue;
                switch (k)
                {
                    case "breath":   // breathing a metre behind your head
                        Snd.At("breath_loop", p.Head.position + back * 0.9f, 0.6f, 0.75f, 4f); break;
                    case "whisper":
                        Snd.At("whisper_" + Random.Range(0, 2), p.Head.position + back * 0.6f + Vector3.up * 0.1f, 0.8f, 0.8f, 3f); break;
                    case "steps":    // someone walking behind you, matching your pace
                        follow = 9f; followStep = 0f; break;
                    case "music":    // a music box from somewhere you can't reach
                        Snd.At("music_box", p.Feet + Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * back * 14f + Vector3.up * 3f, 0.7f, Random.Range(0.85f, 1f), 30f); break;
                    case "slam":
                        Snd.At("slam", p.Feet + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 18f, 1f, Random.Range(0.8f, 1.1f), 40f); GInput.Rumble(0.4f, 0.2f); break;
                    case "flicker":
                        p.Flicker(Random.Range(1.5f, 3.5f)); Snd.At("whisper_1", p.Head.position + back * 2f, 0.4f, 0.6f, 5f); break;
                    case "watcher":
                        Watcher(p); break;
                    case "level":
                        if (!LevelScare(p)) continue;
                        break;
                }
                Used(k, at);
                if (Random.value < 0.35f) calm = 25f;
                return;
            }
        }

        void Follow(Player p, float dt)
        {
            follow -= dt;
            if (p.Speed < 0.3f) { followStep = 0.3f; return; }        // they stop when you stop
            followStep -= dt * p.Speed;
            if (followStep <= 0f)
            {
                followStep = 0.9f;
                Vector3 back = -p.Head.forward; back.y = 0f;
                Snd.At("step_" + Random.Range(0, 3), p.Feet + back.normalized * 5f, 0.5f, 0.8f, 10f);
            }
        }

        /// A figure standing in the fog ahead, at the edge of sight. Look away, look back: gone.
        void Watcher(Player p)
        {
            Vector3 fwd = p.Head.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 at = p.Feet + fwd * 19f + Vector3.Cross(Vector3.up, fwd) * Random.Range(-4f, 4f);
            if (Physics.Raycast(p.Head.position, (at + Vector3.up - p.Head.position).normalized, 19f)) return;
            var g = new GameObject("FogFigure"); g.transform.position = at;
            var dark = G.Solid(new Color(0.03f, 0.03f, 0.03f), 0.1f);
            G.Prim(PrimitiveType.Capsule, dark, g.transform, Vector3.up * 1.1f, new Vector3(0.5f, 1.1f, 0.4f));
            G.Prim(PrimitiveType.Sphere, dark, g.transform, Vector3.up * 2.25f + Vector3.forward * 0.1f, new Vector3(0.3f, 0.34f, 0.3f)).transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            g.transform.rotation = Quaternion.LookRotation(-fwd);
            g.AddComponent<Vanish>();
        }

        public void Calm(float sec) { calm = Mathf.Max(calm, sec); }
        public void Spike(float amount) { Dread = Mathf.Min(100f, Dread + amount); }
        /// The level can add its own scares (babies running in the hospital, a spider dropping in the sewers).
        public System.Func<Player, bool> LevelScare;
    }

    /// Disappears the moment you look away from it.
    public class Vanish : MonoBehaviour
    {
        bool seen; float life = 25f;
        void Update()
        {
            var p = Player.I; if (p == null) return;
            life -= Time.deltaTime;
            float ang = Vector3.Angle(p.Head.forward, transform.position + Vector3.up * 1.5f - p.Head.position);
            if (ang < 30f) seen = true;
            if ((seen && ang > 55f) || life < 0f || Vector3.Distance(p.Feet, transform.position) < 8f) Destroy(gameObject);
        }
    }

    /// Something you can take with the left hand: the pipe, a key, a note.
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();
        public System.Action OnTake; Renderer glow; float t;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public static Pickup Make(Vector3 at, string kind, System.Action onTake)
        {
            var g = new GameObject("Pickup_" + kind); g.transform.position = at;
            var p = g.AddComponent<Pickup>(); p.OnTake = onTake;
            var rust = G.Tex("rust", new Color(0.7f, 0.65f, 0.6f), 1f, 0.5f);
            if (kind == "pipe") { var c = G.Prim(PrimitiveType.Cylinder, rust, g.transform, Vector3.zero, new Vector3(0.035f, 0.42f, 0.035f)); c.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); }
            else if (kind == "key")
            {
                G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.7f, 0.6f, 0.3f), 0.8f, 0.9f), g.transform, Vector3.zero, new Vector3(0.09f, 0.01f, 0.025f));
                G.Text(g.transform, new Vector3(0f, 0.02f, -0.05f), 0.0016f, new Color(0.2f, 0.15f, 0.1f), "WARD 4").transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.8f, 0.75f, 0.6f), 0.2f), g.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.06f, 0.005f, 0.04f));
            }
            else G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.85f, 0.82f, 0.72f), 0.1f), g.transform, Vector3.zero, new Vector3(0.21f, 0.004f, 0.28f));
            p.glow = G.Prim(PrimitiveType.Sphere, G.Additive(new Color(1f, 0.85f, 0.6f, 0.12f)), g.transform, Vector3.zero, Vector3.one * 0.35f).GetComponent<Renderer>();
            return p;
        }
        void Update() { t += Time.deltaTime; if (glow) glow.transform.localScale = Vector3.one * (0.3f + Mathf.Sin(t * 3f) * 0.05f); }
        public static void TryTake(Vector3 hand, float range)
        {
            Pickup best = null; float bd = range;
            foreach (var p in All) { float d = Vector3.Distance(hand, p.transform.position); if (d < bd) { bd = d; best = p; } }
            if (best != null) { Snd.At("hit_metal", best.transform.position, 0.3f, 1.6f, 6f); GInput.Rumble(0.4f, 0.08f, true, false); var a = best.OnTake; Destroy(best.gameObject); All.Remove(best); a?.Invoke(); return; }
            var door = Door.Touch(hand, range + 0.5f);
            if (door != null) Story.I?.TouchDoor(door);
        }
    }
}

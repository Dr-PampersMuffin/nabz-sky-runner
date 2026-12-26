using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// GEAR: upgrade pieces hidden through the Cloud Kingdom (on the risky high stream, beside the canyon walls,
    /// dropped by sky dragons and inside sky medusae). Every 3 pieces of a kind raise that gear one level (max 5):
    ///   WING FEATHER (cyan) . faster flight, stronger climb, longer glide, brighter wing trails
    ///   BOOST BOLT (gold) ... higher top speed on the track
    ///   GLOVE GEM (violet) .. stronger shots (weapon level)
    ///   HEART CRYSTAL (pink)  an extra heart in boss fights (max +2)
    /// Gear is kept forever and works in every world.
    public class Gear : MonoBehaviour
    {
        public enum Kind { Wings, Boots, Gloves, Heart }
        public static Gear I;
        static readonly Color[] Col = { new Color(0.35f, 0.95f, 1f), new Color(1f, 0.8f, 0.25f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.45f, 0.75f) };
        static readonly string[] Names = { "WING FEATHER", "BOOST BOLT", "GLOVE GEM", "HEART CRYSTAL" };
        static readonly string[] Keys = { "wings", "boots", "gloves", "heart" };
        class G { public Transform T; public Kind K; public bool Taken; public float Ph; }
        readonly List<G> list = new List<G>();
        Rider rider;
        TrailRenderer trailL, trailR;
        public static int Collected;

        public static Gear Create(Rider r)
        {
            var g = new GameObject("Gear").AddComponent<Gear>();
            g.rider = r; I = g; Collected = 0;
            g.trailL = Trail(r.LeftHand); g.trailR = Trail(r.RightHand);
            return g;
        }

        static TrailRenderer Trail(Transform hand)
        {
            if (hand == null) return null;
            var tr = new GameObject("WingTrail").AddComponent<TrailRenderer>();
            tr.transform.SetParent(hand, false);
            tr.time = 0.4f; tr.widthMultiplier = 0.08f; tr.minVertexDistance = 0.1f;
            tr.sharedMaterial = Gfx.Additive(Color.white);
            tr.emitting = false;
            return tr;
        }

        public void Spawn(Vector3 pos, Kind k)
        {
            var t = new GameObject("Gear_" + k).transform; t.SetParent(transform, false); t.position = pos;
            var c = Col[(int)k];
            var core = new GameObject("Core"); core.transform.SetParent(t, false);
            core.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            core.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(c, 0.95f, 0.3f, c * 2.2f);
            core.transform.localScale = k == Kind.Wings ? new Vector3(0.6f, 1.8f, 0.25f) : Vector3.one * 1.1f;
            Gfx.MeshObj("Halo", Gfx.Torus(1.3f, 0.06f, 32, 6), Gfx.Glow(c), t);
            var ps = t.gameObject.AddComponent<ParticleSystem>();
            var m = ps.main; m.startLifetime = 1.2f; m.startSpeed = 0.6f; m.startSize = 0.12f; m.startColor = c; m.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 18f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
            list.Add(new G { T = t, K = k, Ph = Random.value * 6f });
        }

        /// Place a gear piece floating over a track (lat: across the deck, h: height above it).
        public void OnTrack(TrackPath path, float s, float lat, float h, Kind k)
        {
            path.Eval(s, out var p, out var f, out var u);
            Spawn(p + Vector3.Cross(u, f).normalized * lat + u * h, k);
        }

        void Update()
        {
            float t = Time.time;
            Vector3 me = rider.BodyCentre;
            foreach (var g in list)
            {
                if (g.Taken || g.T == null) continue;
                g.T.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
                g.T.GetChild(0).localPosition = Vector3.up * Mathf.Sin(t * 2f + g.Ph) * 0.25f;
                if ((g.T.position - me).sqrMagnitude < 3.2f * 3.2f) Take(g);
            }
            bool fly = rider.State == Rider.Mode.Fly;
            int wl = Progression.WingLevel;
            foreach (var tr in new[] { trailL, trailR })
            {
                if (tr == null) continue;
                tr.emitting = fly || rider.Speed > 34f;
                tr.time = 0.25f + wl * 0.12f; tr.widthMultiplier = 0.05f + wl * 0.03f;
                Color c = Color.Lerp(new Color(1f, 1f, 1f, 0.5f), Col[0], wl / 5f);
                tr.startColor = c; tr.endColor = new Color(c.r, c.g, c.b, 0f);
            }
        }

        void Take(G g)
        {
            g.Taken = true; g.T.gameObject.SetActive(false);
            Collected++;
            Sfx.Play(Sfx.Clip("sfx_gear"), 1f, 1f);
            NabzInput.Rumble(0.7f, 0.15f);
            string key = Keys[(int)g.K];
            int n = Progression.Pieces(key) + 1;
            string msg;
            if (n >= 3)
            {
                n = 0;
                msg = LevelUp(g.K);
            }
            else msg = $"{Names[(int)g.K]}  {n}/3";
            Progression.SetPieces(key, n);
            Hud.Toast(msg, 2f);
            if (SpeedFX.I) SpeedFX.I.Add(0.1f);
        }

        static string LevelUp(Kind k)
        {
            Sfx.Play(Sfx.Clip("sfx_rare"), 1f, 1.1f);
            switch (k)
            {
                case Kind.Wings: Progression.WingLevel++; return $"WINGS LEVEL {Progression.WingLevel}!\nFaster flight, longer glide";
                case Kind.Boots: Progression.BootLevel++; return $"BOOST LEVEL {Progression.BootLevel}!\nHigher top speed";
                case Kind.Gloves: Progression.WeaponLevel++; return $"GLOVES LEVEL {Progression.WeaponLevel}!\nStronger shots";
                default: Progression.BonusHearts++; return $"HEART CRYSTAL!\n+1 heart in boss fights";
            }
        }

        public void ResetAll() { foreach (var g in list) { g.Taken = false; if (g.T) g.T.gameObject.SetActive(true); } Collected = 0; }
    }
}

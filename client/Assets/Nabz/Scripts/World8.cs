using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 8, Null Citadel: stage "ETERNITY". The last realm, where the Eternal Matrix broke.
    /// Moon gravity: jumps float, and the leaps between worlds are long, slow arcs across space.
    /// Ride A: the MOON RUNE RINGS, a helix of glowing rune rings wound round the Moon Citadel, then a MOON LEAP.
    /// Ride B: the CELESTIAL GARDENS on the second moon: glowing trees, star butterflies, flower launchers that fling
    /// you up, then a second MOON LEAP. Ride C: the HEART OF ETERNITY, a spiral up round the burning crystal heart
    /// of the Matrix, then the last leap to the circuit where the ETERNAL ONE waits. Purify it and the Matrix is restored.
    public static class World8
    {
        public const float ArenaRadius = 160f;
        public static Vector3 ArenaCentre, CitadelAt, GardenAt, HeartAt;
        public static readonly float[] Gaps = { 220f, 220f, 70f };
        public static float RunesFrom, RunesTo, GardenFrom, GardenTo;
        static readonly Color Moonlight = new Color(0.7f, 0.82f, 1f), Gold = new Color(1f, 0.85f, 0.45f), Violet = new Color(0.65f, 0.5f, 1f);
        public static readonly List<Vector3> Flowers = new List<Vector3>();

        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd, Gear gear, SpeedFX fx, Transform root)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1]; var C = r.Tracks[2];
            pd.OnTrack(A, 50f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, 110f, 1);                     // lunar sentinels
            hz.Add(0, RunesFrom + 40f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Raptor, 0, RunesFrom + 120f, -1);         // an aether dragon circles the rings
            hz.Add(0, RunesFrom + 200f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Fang, 0, RunesTo - 40f, 1);               // eclipse ravens
            pd.OnTrack(A, A.Length - 50f, 2.2f, 3f, Pods.Kind.Laser);
            gear.OnTrack(A, RunesFrom + 160f, 0f, 3.6f, Gear.Kind.Wings);
            hz.Add(1, 50f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Titan, 1, GardenFrom + 60f, -1);          // a moon guardian in the garden
            cr.Spawn(Creatures.Kind.Razor, 1, GardenFrom + 160f, 1);          // star blades
            hz.Add(1, GardenFrom + 220f, Hazards.Kind.Pillar, 1);
            gear.OnTrack(B, GardenFrom + 100f, 0f, 4f, Gear.Kind.Boots);
            gear.OnTrack(B, GardenTo - 30f, 0f, 3.2f, Gear.Kind.Gloves);
            for (int i = 0; i < B.LoopInfo.Count; i++) pd.OnTrack(B, B.LoopInfo[i].S0 + Mathf.PI * B.LoopInfo[i].R, 0f, 2f, Pods.Kind.Energy);
            cr.Spawn(Creatures.Kind.Basilisk, 2, 120f, 1);                    // an orbit serpent round the Heart
            cr.Spawn(Creatures.Kind.Raptor, 2, 260f, -1);
            hz.Add(2, 200f, Hazards.Kind.FallingBlock, -1);
            pd.OnTrack(C, 80f, 0f, 2.4f, Pods.Kind.Speed);
            pd.OnTrack(C, C.Length - 40f, -2.2f, 3.4f, Pods.Kind.Ancient);
            gear.OnTrack(C, C.Length * 0.6f, 0f, 2.4f, Gear.Kind.Heart);
            Creatures.OnKilled = (pos, kind) => { if (kind == Creatures.Kind.Raptor && Gear.I != null) Gear.I.Spawn(pos + Vector3.up, Gear.Kind.Gloves); };
            fx.Wall(root, 2, C.Length - 60f);
            var moon = new GameObject("MoonRealm").AddComponent<MoonRealm>(); moon.rider = r;
            CinderMonk.Place(root, r, 0, 30f, "The last door.\\nHere you weigh almost nothing.\\nJump, and the moon lets you fly.");
            CinderMonk.Place(root, r, 1, GardenFrom - 20f, "Touch the flowers of light.\\nThey throw you to the stars.");
            CinderMonk.Place(root, r, 2, 40f, "Every guardian you healed waits inside it.\\nHeal the last one,\\nand all of it is whole again.");
        }

        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            Flowers.Clear();
            // ================= RIDE A: THE MOON RUNE RINGS =================
            var a = new TrackBuilder(new Vector3(0f, 120f, 0f), Vector3.forward);
            a.Run(30f)
             .Boost(25f, 14f)
             .Drop(60f, 30f, 6f, 6f);
            RunesFrom = a.Dist;
            a.Turn(360f, 70f, 35f, 40f)                  // 1 the rune helix: twice round the citadel, climbing
             .Turn(360f, 70f, 35f, 40f);
            RunesTo = a.Dist;
            a.Loop(24f, 10f)                             // 2 the Moon Loop
             .Run(60f, 0f)
             .Run(30f, 10f);                             // 3 MOON LEAP
            var A = a.Build(false);
            A.GapJump = true;
            CitadelAt = A.PosAt((RunesFrom + RunesTo) * 0.5f);
            {
                A.Eval(RunesFrom + 1f, out var p0, out var f0, out _);
                CitadelAt = p0 + Vector3.Cross(Vector3.up, new Vector3(f0.x, 0f, f0.z).normalized) * 70f;
                CitadelAt.y = p0.y - 40f;
            }

            A.Eval(A.Length, out var aEnd, out var af, out _);
            Vector3 afl = new Vector3(af.x, 0f, af.z).normalized;
            // ================= RIDE B: THE CELESTIAL GARDENS =================
            var b = new TrackBuilder(aEnd + afl * Gaps[0] + Vector3.up * 10f, afl);
            b.Run(40f)
             .Drop(50f, 20f, 4f, 999f);
            GardenFrom = b.Dist;
            b.Turn(-120f, 60f, 35f, 0f)                  // 4 through the gardens
             .Hill(50f, 16f)
             .Turn(140f, 55f, 40f, 0f)
             .Loop(22f, 8f)
             .Run(60f, 0f);
            GardenTo = b.Dist;
            b.Run(30f, 10f);                             // 5 second MOON LEAP
            var B = b.Build(false);
            B.GapJump = true;
            GardenAt = B.PosAt((GardenFrom + GardenTo) * 0.5f) + Vector3.down * 30f;

            B.Eval(B.Length, out var bEnd, out var bf, out _);
            Vector3 bfl = new Vector3(bf.x, 0f, bf.z).normalized;
            // ================= RIDE C: THE HEART OF ETERNITY =================
            var c = new TrackBuilder(bEnd + bfl * Gaps[1] + Vector3.up * 10f, bfl);
            c.Run(40f)
             .Turn(360f, 60f, 40f, 50f)                  // 6 the spiral round the Heart
             .Turn(360f, 50f, 40f, 50f)
             .Roll(50f, 1f)
             .Boost(30f, 22f)                            // 7 the starlight wall
             .Run(50f, 0f)
             .Run(30f, 14f);                             // 8 the last leap
            var C = c.Build(false);
            C.GapJump = true;
            {
                C.Eval(41f, out var p0, out var f0, out _);
                HeartAt = p0 + Vector3.Cross(Vector3.up, new Vector3(f0.x, 0f, f0.z).normalized) * 60f + Vector3.up * 50f;
            }

            C.Eval(C.Length, out var cEnd, out var cf, out _);
            Vector3 cfl = new Vector3(cf.x, 0f, cf.z).normalized;
            Vector3 arenaStart = cEnd + cfl * Gaps[2] + Vector3.up * 6f;
            var arb = new TrackBuilder(arenaStart, cfl);
            arb.Turn(360f, ArenaRadius, 22f, 0f);
            var D = arb.Build(false);
            D.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, cfl) * ArenaRadius;

            TrackMesh.Build(A, root, "RuneRings_A");
            TrackMesh.Build(B, root, "CelestialGardens_B");
            TrackMesh.Build(C, root, "HeartOfEternity_C");
            TrackMesh.Build(D, root, "EternalCircuit");

            pk.PearlRun(A, 6f, RunesFrom, 0, 3f);
            pk.PearlRun(A, RunesFrom, RunesTo, 2, 2.6f);
            pk.StarCore(A.PosAt(RunesTo - 20f) + Vector3.up * 3f);
            pk.PearlRun(B, 10f, GardenTo, 1, 3f);
            pk.StarCore(B.PosAt(GardenFrom + 80f) + Vector3.up * 3f);
            pk.PearlRun(C, 10f, C.Length - 20f, 2, 3f);
            pk.StarCore(C.PosAt(C.Length * 0.5f) + Vector3.up * 3f);
            foreach (var T in new[] { A, B, C })
                for (float s = 120f; s < T.Length - 80f; s += 110f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);

            Moons(root, A, B, C);
            RuneRings(root, A);
            Citadel(root, CitadelAt);
            Gardens(root, B);
            Heart(root, HeartAt);
            Throne(root, ArenaCentre);
            World1.SkyCrown(root, cEnd, cf);
            crownPos = cEnd;
            return new[] { A, B, C, D };
        }

        // ------------------------------------------------------------------ sky
        public static void Sky(Transform root)
        {
            Material sky;
            var pano = Resources.Load<Texture2D>("NabzMoon");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh); sky.SetTexture("_MainTex", pano); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.1f); sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.52f));
            }
            else { sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint", new Color(0.15f, 0.15f, 0.35f)); sky.SetFloat("_Exposure", 0.8f); }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.75f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.62f, 0.82f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.45f, 0.62f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.25f, 0.25f, 0.45f);
            RenderSettings.fogStartDistance = 500f; RenderSettings.fogEndDistance = 3000f;
            var sun = new GameObject("Moonlight").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(32f, 20f, 0f);
            sun.color = new Color(0.85f, 0.9f, 1f); sun.intensity = 1.2f;
            RenderSettings.sun = sun;
        }

        static GameObject Moon(Transform root, Vector3 at, float r, Color tint)
        {
            var m = Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/moonrock", tint, 4f), root, at, Vector3.one * r * 2f);
            m.name = "Moon";
            var halo = Gfx.Prim(PrimitiveType.Sphere, Gfx.Additive(new Color(tint.r * 0.4f, tint.g * 0.45f, tint.b * 0.6f, 0.18f)), root, at, Vector3.one * r * 2.25f);
            halo.name = "MoonHalo";
            return m;
        }

        static void Moons(Transform root, TrackPath A, TrackPath B, TrackPath C)
        {
            // each ride rests on its own moon, far below; others hang in the sky
            Moon(root, A.PosAt(A.Length * 0.4f) + Vector3.down * 260f, 200f, new Color(0.85f, 0.88f, 1f));
            Moon(root, B.PosAt(B.Length * 0.5f) + Vector3.down * 230f, 180f, new Color(0.75f, 0.95f, 0.85f));
            Moon(root, C.PosAt(C.Length * 0.4f) + Vector3.down * 280f, 220f, new Color(0.95f, 0.8f, 0.95f));
            var rnd = new System.Random(88);
            for (int i = 0; i < 9; i++)
            {
                float ang = i * 40f * Mathf.Deg2Rad;
                var p = A.PosAt(0f) + new Vector3(Mathf.Cos(ang) * 1500f, 200f + (float)rnd.NextDouble() * 600f, Mathf.Sin(ang) * 1500f);
                Moon(root, p, 40f + (float)rnd.NextDouble() * 120f, Color.Lerp(Moonlight, Violet, (float)rnd.NextDouble()));
            }
            // stardust everywhere
            var dust = new GameObject("Stardust"); dust.transform.SetParent(root, false); dust.transform.position = A.PosAt(A.Length);
            var ps = dust.AddComponent<ParticleSystem>();
            var pm = ps.main; pm.startLifetime = 20f; pm.startSpeed = 0.5f; pm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.7f); pm.maxParticles = 700; pm.prewarm = true;
            pm.startColor = new ParticleSystem.MinMaxGradient(Moonlight, Gold);
            var pe = ps.emission; pe.rateOverTime = 35f;
            var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Sphere; psh.radius = 600f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
        }

        static void RuneRings(Transform root, TrackPath A)
        {
            var glow = Gfx.Glow(Moonlight); var gold = Gfx.Glow(Gold);
            int n = 0;
            for (float s = RunesFrom; s < RunesTo; s += 18f, n++)
            {
                A.Eval(s, out var p, out var f, out var u);
                var ring = Gfx.MeshObj("RuneRing", Gfx.Torus(6.5f, 0.3f, 48, 6), n % 3 == 0 ? gold : glow, root);
                ring.transform.SetPositionAndRotation(p + u * 2f, Quaternion.LookRotation(u, f) * Quaternion.Euler(90f, 0f, 0f));
                ring.AddComponent<Twirl>().speed = n % 2 == 0 ? 30f : -30f;
                for (int k = 0; k < 6; k++)
                {   // runes standing on each ring
                    float an = k * 60f * Mathf.Deg2Rad;
                    var rune = Gfx.Prim(PrimitiveType.Cube, gold, ring.transform, new Vector3(Mathf.Cos(an) * 6.5f, Mathf.Sin(an) * 6.5f, 0f), new Vector3(0.6f, 0.9f, 0.1f));
                    rune.transform.localRotation = Quaternion.Euler(0f, 0f, k * 60f + 45f);
                }
            }
        }

        static void Citadel(Transform root, Vector3 at)
        {
            var mdl = Models.Place(root, "moon_citadel", 180f, at, 0f, true, 0.6f, new Color(0.2f, 0.25f, 0.4f));
            if (mdl == null)
            {
                var stone = Gfx.Textured("Tex/moonrock", Color.white, 2f);
                Gfx.Prim(PrimitiveType.Cylinder, stone, root, at + Vector3.up * 60f, new Vector3(40f, 60f, 40f));
                for (int k = 0; k < 4; k++) Gfx.Prim(PrimitiveType.Cylinder, stone, root, at + Quaternion.Euler(0f, k * 90f, 0f) * new Vector3(30f, 80f, 0f), new Vector3(10f, 80f, 10f));
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Moonlight), root, at + Vector3.up * 190f, Vector3.one * 10f);
        }

        static void Gardens(Transform root, TrackPath B)
        {
            var rnd = new System.Random(21);
            var petal = Gfx.Glow(new Color(1f, 0.6f, 0.9f)); var petal2 = Gfx.Glow(new Color(0.5f, 0.95f, 1f));
            var stem = Gfx.Solid(new Color(0.35f, 0.75f, 0.6f), 0.5f, 0f, new Color(0.1f, 0.3f, 0.25f));
            for (float s = GardenFrom; s < GardenTo; s += 14f)
            {
                B.Eval(s, out var p, out var f, out var u);
                var side = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 at = p + side * k * (10f + (float)rnd.NextDouble() * 30f) - Vector3.up * (4f + (float)rnd.NextDouble() * 8f);
                    if (!Scenery.TreeCard(root, at, 12f + (float)rnd.NextDouble() * 12f, "Trees/glowtree", rnd))
                        Gfx.Prim(PrimitiveType.Sphere, petal2, root, at + Vector3.up * 8f, Vector3.one * 6f);
                }
            }
            // the flower launchers: giant glowing flowers on the track that fling you upward
            for (int i = 0; i < 4; i++)
            {
                float s = Mathf.Lerp(GardenFrom + 30f, GardenTo - 30f, i / 3f);
                B.Eval(s, out var p, out var f, out var u);
                var g = new GameObject("FlowerLauncher").transform; g.SetParent(root, false); g.position = p - u * 0.1f; g.rotation = Quaternion.LookRotation(f, u);
                for (int k = 0; k < 6; k++)
                {
                    var pt = Gfx.Prim(PrimitiveType.Sphere, k % 2 == 0 ? petal : petal2, g, Quaternion.Euler(0f, k * 60f, 0f) * new Vector3(0f, 0.15f, 2.2f), new Vector3(1.6f, 0.2f, 3f));
                    pt.transform.localRotation = Quaternion.Euler(-15f, k * 60f, 0f);
                }
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gold), g, Vector3.up * 0.3f, Vector3.one * 1.2f).AddComponent<Bob>().amp = 0.2f;
                Flowers.Add(p);
                var st = Gfx.Prim(PrimitiveType.Cylinder, stem, root, p - Vector3.up * 30f, new Vector3(1.6f, 29f, 1.6f)); st.name = "Stem";
            }
            // star butterflies
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = B.PosAt(Mathf.Lerp(GardenFrom, GardenTo, (float)rnd.NextDouble())) + new Vector3((float)rnd.NextDouble() * 40f - 20f, 3f + (float)rnd.NextDouble() * 12f, (float)rnd.NextDouble() * 40f - 20f);
                var bf = new GameObject("StarButterfly").transform; bf.SetParent(root, false); bf.position = p;
                for (int k = -1; k <= 1; k += 2) Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(0.6f, 0.85f, 1f, 0.7f)), bf, new Vector3(k * 0.35f, 0f, 0f), new Vector3(0.7f, 0.5f, 1f)).transform.localRotation = Quaternion.Euler(90f, k * 25f, 0f);
                bf.gameObject.AddComponent<Bob>().amp = 1.5f; bf.gameObject.AddComponent<Spin>().speed = 40f + (float)rnd.NextDouble() * 60f;
            }
        }

        static void Heart(Transform root, Vector3 at)
        {
            var g = new GameObject("HeartOfEternity").transform; g.SetParent(root, false); g.position = at;
            var core = new GameObject("Core"); core.transform.SetParent(g, false); core.transform.localScale = new Vector3(16f, 30f, 16f);
            core.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            core.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Glow(new Color(1f, 0.75f, 0.95f));
            core.transform.localPosition = Vector3.down * 15f;
            core.AddComponent<Spin>().speed = 15f;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Additive(new Color(0.8f, 0.6f, 1f, 0.2f)), g, Vector3.zero, Vector3.one * 50f);
            for (int k = 0; k < 5; k++)
            {
                var ring = Gfx.MeshObj("MatrixRing", Gfx.Torus(30f + k * 9f, 0.5f, 96, 6), Gfx.Glow(k % 2 == 0 ? Gold : Moonlight), g);
                ring.transform.localRotation = Quaternion.Euler(k * 36f, k * 20f, 0f);
                ring.AddComponent<Twirl>().speed = 10f + k * 5f;
            }
        }

        static void Throne(Transform root, Vector3 c)
        {
            var g = new GameObject("EternalThrone").transform; g.SetParent(root, false); g.position = c + Vector3.down * 60f;
            Moon(g, Vector3.zero, 90f, new Color(0.9f, 0.85f, 1f));
            for (int k = 0; k < 8; k++)
            {
                float an = k * 45f * Mathf.Deg2Rad;
                var shard = new GameObject("MatrixShard"); shard.transform.SetParent(g, false);
                shard.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                shard.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Glow(k % 2 == 0 ? Gold : Violet);
                shard.transform.localPosition = new Vector3(Mathf.Cos(an) * 120f, 110f, Mathf.Sin(an) * 120f);
                shard.transform.localScale = new Vector3(5f, 18f, 5f);
                shard.AddComponent<Bob>().amp = 3f;
            }
        }

        /// When the final guardian is purified the shattered Matrix reassembles: the shards fly into a ring of light.
        public static void Restore()
        {
            var t = GameObject.Find("EternalThrone");
            if (t != null) t.AddComponent<MatrixRestore>();
            RenderSettings.ambientSkyColor = new Color(0.95f, 0.9f, 1f);
            RenderSettings.fogColor = new Color(0.6f, 0.55f, 0.8f);
        }
    }

    public class MatrixRestore : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            int i = 0;
            foreach (Transform s in transform)
            {
                if (s.name != "MatrixShard") continue;
                float an = (i++ * 45f + t * 30f) * Mathf.Deg2Rad;
                var to = new Vector3(Mathf.Cos(an) * 60f, 150f + Mathf.Min(t, 6f) * 10f, Mathf.Sin(an) * 60f);
                s.localPosition = Vector3.Lerp(s.localPosition, to, Time.deltaTime * 0.8f);
            }
        }
    }

    /// The moon realm: low gravity, flower launchers that throw you up, and the moon-leap toasts.
    public class MoonRealm : MonoBehaviour
    {
        public Rider rider; readonly HashSet<int> used = new HashSet<int>(); int lastTrack;
        void Update()
        {
            if (rider == null) return;
            if (rider.TrackIndex != lastTrack && rider.State == Rider.Mode.Track)
            {
                lastTrack = rider.TrackIndex;
                if (lastTrack == 1) Hud.Toast("THE CELESTIAL GARDENS", 2f);
                else if (lastTrack == 2) Hud.Toast("THE HEART OF ETERNITY", 2f);
            }
            if (rider.TrackIndex != 1 || rider.State != Rider.Mode.Track) return;
            for (int i = 0; i < World8.Flowers.Count; i++)
                if (!used.Contains(i) && (World8.Flowers[i] - rider.transform.position).sqrMagnitude < 4f * 4f)
                {
                    used.Add(i);
                    rider.Launch(14f);
                    Hud.Toast("FLOWER LAUNCH!", 1f); Sfx.Play(Sfx.Chime, 1f, 1.5f); NabzInput.Rumble(0.6f, 0.2f);
                }
        }
        void OnDisable() { used.Clear(); }
    }
}

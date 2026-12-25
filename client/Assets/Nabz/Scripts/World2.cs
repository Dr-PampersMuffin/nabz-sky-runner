using UnityEngine;

namespace Nabz
{
    /// World 2, the Sunken Desert: stage "MIRAGE RUN". An ancient sandstone city half swallowed by golden dunes and
    /// a turquoise inland sea. Launch off a ruined tower, surf a giant dune, slalom the dune ridges, blast through a
    /// glyph tunnel, plunge down beside a river of falling sand, loop over the oasis, camelback over sunken domes,
    /// then fly across the flooded city. Second ride: pillar-canyon wall-run, sandstorm climb, mega-drop to skim
    /// the sea at sunset, through the Desert Crown and into the arena of SANDCOIL, the great sand serpent.
    public static class World2
    {
        public const float ArenaRadius = 75f;
        public static Vector3 ArenaCentre;
        public static float StormFrom, StormTo, SunsetFrom;   // along ride B
        public static readonly float[] Gaps = { 380f, 70f };

        /// Obstacles, reptiles and supply pods along Mirage Run: much more dangerous than World 1.
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1];
            float L = A.Length;
            // dune surf and slalom: the Dune Stalkers hunt under the sand
            pd.OnTrack(A, 60f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, L * 0.12f, 1);
            hz.Add(0, L * 0.15f, Hazards.Kind.Geyser, -1);
            cr.Spawn(Creatures.Kind.Stalker, 0, L * 0.18f, -1);
            hz.Add(0, L * 0.2f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Fang, 0, L * 0.215f, 1);
            pd.OnTrack(A, L * 0.225f, -2.2f, 2.4f, Pods.Kind.Laser);
            // glyph tunnel: overheads and swinging blades
            float sT = 25f + 25f + 80f + 40f * Mathf.Deg2Rad * 220f;
            hz.Add(0, sT + 10f, Hazards.Kind.Overhead);
            hz.Add(0, sT + 28f, Hazards.Kind.Blade);
            hz.Add(0, sT + 46f, Hazards.Kind.Overhead);
            // sandfall plunge then the Triple Sun Loop with a pod at the top of each loop
            for (int i = 0; i < A.LoopInfo.Count; i++)
                pd.OnTrack(A, A.LoopInfo[i].S0 + Mathf.PI * A.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Energy : i == 1 ? Pods.Kind.Speed : Pods.Kind.Skin);
            if (A.LoopInfo.Count >= 3)
            {
                hz.Add(0, A.LoopInfo[0].S0 + 2f * Mathf.PI * A.LoopInfo[0].R + 13f, Hazards.Kind.Blade);
                float exit = A.LoopInfo[2].S0 + 2f * Mathf.PI * A.LoopInfo[2].R;
                hz.Add(0, exit + 12f, Hazards.Kind.FallingBlock, -1);      // the temple collapses as you leave
                hz.Add(0, exit + 26f, Hazards.Kind.FallingBlock, 1);
                hz.Add(0, exit + 36f, Hazards.Kind.Barrier);
                TempleExit(GameObject.Find("World")?.transform, A, exit);
            }
            // camelbacks over the sunken domes: the Titanback crosses, flyers attack, risky lane pods
            cr.Spawn(Creatures.Kind.Titan, 0, L * 0.78f, 1);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.8f, -1);
            pd.OnTrack(A, L * 0.84f, 2.2f, 3.4f, Pods.Kind.Ancient);       // right lane AND a jump
            hz.Add(0, L * 0.84f, Hazards.Kind.Pillar, -1);
            hz.Add(0, L * 0.9f, Hazards.Kind.Geyser, 1);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.93f, 1);              // escorts and shoots during the flight over the city
            // ride B: pillar canyon wall-run, sandstorm basilisk, sea skim
            var Bp = B; float LB = B.Length;
            hz.Add(1, 40f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Razor, 1, 110f, 1);
            hz.Add(1, 150f, Hazards.Kind.Pillar, 1);
            cr.Spawn(Creatures.Kind.Fang, 1, LB * 0.36f, -1);
            cr.Spawn(Creatures.Kind.Basilisk, 1, LB * 0.48f, 1);
            pd.OnTrack(Bp, LB * 0.5f, 0f, 3.2f, Pods.Kind.Shield);
            hz.Add(1, LB * 0.56f, Hazards.Kind.Blade);
            cr.Spawn(Creatures.Kind.Stalker, 1, LB * 0.75f, 1);
            hz.Add(1, LB * 0.8f, Hazards.Kind.Gap);
            pd.OnTrack(Bp, LB * 0.86f, -2.2f, 2.4f, Pods.Kind.Laser);
            hz.Add(1, LB * 0.9f, Hazards.Kind.Overhead);
        }

        static void TempleExit(Transform root, TrackPath A, float s)
        {
            if (root == null) return;
            var st = Gfx.Textured("Tex/temple", Color.white, 1f);
            for (int k = 0; k < 6; k++)
            {
                A.Eval(s + k * 7f, out var p, out var f, out var u);
                var r = Vector3.Cross(u, f).normalized;
                var rot = Quaternion.LookRotation(f, u);
                foreach (int sd in new[] { -1, 1 })
                {
                    var c = Gfx.Prim(PrimitiveType.Cube, st, root, Vector3.zero, new Vector3(2.4f, 10f, 2.4f));
                    c.transform.SetPositionAndRotation(p + r * sd * 6.2f + u * 4f, rot * Quaternion.Euler(0f, 0f, sd * (k % 2) * 6f));
                }
                if (k % 2 == 0)
                {
                    var lintel = Gfx.Prim(PrimitiveType.Cube, st, root, Vector3.zero, new Vector3(15f, 1.8f, 2.6f));
                    lintel.transform.SetPositionAndRotation(p + u * 9.6f, rot * Quaternion.Euler(0f, 0f, k * 3f));
                }
            }
        }

        static readonly Color Sand = new Color(0.95f, 0.66f, 0.36f), Sand2 = new Color(0.86f, 0.55f, 0.3f);
        static readonly Color Stone = new Color(0.9f, 0.74f, 0.52f), Teal = new Color(0.15f, 0.72f, 0.72f);
        static readonly Color Sea = new Color(0.1f, 0.68f, 0.7f), Palm = new Color(0.2f, 0.6f, 0.25f);

        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            // ================= RIDE A =================
            var a = new TrackBuilder(new Vector3(0f, 110f, 0f), Vector3.forward);
            a.Run(25f)                                   // 1 the top of the ruined tower
             .Boost(25f, 14f)                            // 2 launch off the tower
             .Drop(80f, 70f, 6f, 6f)                     // 3 surf down the giant dune
             .Turn(70f, 40f, 45f, -3f)                   // 4 dune-ridge slalom
             .Turn(-80f, 40f, 45f, -3f)
             .Turn(70f, 40f, 45f, -2f)
             .Run(60f, 0f)                               // 5 glyph tunnel through the sunken arch
             .Run(30f, 45f)                              // 6 climb beside the sandfall
             .Drop(55f, 62f, 8f, 4f)                     // 7 the sandfall plunge
             .Boost(22f, 16f)                            // 8 THE TRIPLE SUN LOOP: acceleration corridor through the canyon
             .Loop(26f, 12f)                             //   loop 1: the sun-disc ring
             .Run(26f, 0f)                               //   transition: a blade to time
             .Loop(20f, 10f)                             //   loop 2: the crystal ring, higher and tighter
             .Roll(36f, 1f)                              //   corkscrew transition
             .Loop(15f, 8f)                              //   loop 3: the statue ring
             .Run(40f, 0f)                               //   exit through the collapsing temple
             .Hill(55f, 18f)                             // 9 camelbacks over the sunken domes
             .Hill(60f, 24f)
             .Turn(140f, 36f, 50f, 10f)
             .Run(60f, 44f);                             // 10 launch over the flooded city
            var A = a.Build(true);

            // ================= RIDE B =================
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 landStart = launch + flat * 380f - Vector3.up * 20f - side * 40f;
            var b = new TrackBuilder(landStart, flat);
            b.Run(36f)                                   // 11 landing
             .Drop(50f, 30f, 2f, 999f)
             .Turn(-110f, 34f, 80f, 0f)                  // 12 wall-run through the pillar canyon
             .Roll(40f, 1f)
             .Run(90f, 58f)                              // 13 climb into the sandstorm
             .Hill(36f, 8f)
             .Drop(70f, 70f, 10f, 4f)                    // 14 out of the storm: mega-drop to the sea
             .Run(80f, 0f)                               // 15 skim the sea at sunset
             .Turn(90f, 40f, 50f, 6f)
             .Boost(20f, 14f)
             .Run(34f, 16f);                             // 16 through the Desert Crown
            var B = b.Build(false);
            B.GapJump = true;

            // ================= ARENA =================
            B.Eval(B.Length, out var bEnd, out var bf, out _);
            Vector3 bfl = new Vector3(bf.x, 0f, bf.z).normalized;
            Vector3 arenaStart = bEnd + bfl * 70f + Vector3.up * 6f;
            var c = new TrackBuilder(arenaStart, bfl);
            c.Turn(360f, ArenaRadius, 16f, 0f);
            var C = c.Build(false);
            C.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, bfl) * ArenaRadius;

            for (int li = 0; li < A.LoopInfo.Count; li++) Scenery.LoopFrame(root, A.LoopInfo[li], li, true);   // landmark ring per loop
            TrackMesh.Build(A, root, "Mirage_A");
            TrackMesh.Build(B, root, "Mirage_B");
            TrackMesh.Build(C, root, "Arena2");

            // ---------- shards, cores, drones, gates ----------
            pk.PearlRun(A, 6f, 50f, 0, 3f);
            pk.PearlRun(A, 60f, 150f, 1, 3f);
            pk.PearlRun(A, 150f, 330f, 2, 3f);
            pk.PearlRun(A, A.Length * 0.55f, A.Length * 0.8f, 1, 3f);
            pk.StarCore(A.PosAt(A.Length * 0.45f) + Vector3.up * 2.5f);
            pk.PearlRun(B, 10f, 140f, 2, 2.6f);
            pk.PearlRun(B, B.Length * 0.6f, B.Length - 30f, 0, 3f);
            pk.StarCore(B.PosAt(B.Length * 0.7f) + Vector3.up * 2.5f);
            foreach (var T in new[] { A, B })
                for (float s = 120f; s < T.Length - 90f; s += 80f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 8; g++)
            {
                float t = g / 9f, t2 = t + 0.04f;
                Vector3 gp = Vector3.Lerp(launch, landStart, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 30f + 4f) - side * Mathf.Sin(t * Mathf.PI * 2f) * 34f;
                Vector3 nx = Vector3.Lerp(launch, landStart, t2) + Vector3.up * (Mathf.Sin(Mathf.PI * t2) * 30f + 4f) - side * Mathf.Sin(t2 * Mathf.PI * 2f) * 34f;
                pk.Gate(gp, nx - gp, 7.5f);
            }

            // ---------- the desert ----------
            StartTower(root, new Vector3(0f, 0f, 2f));
            Dunes(root, A, 0f, A.Length * 0.4f);
            float sTunnel = 25f + 25f + 80f + 40f * Mathf.Deg2Rad * 220f;
            GlyphTunnel(root, A, sTunnel, sTunnel + 60f);
            A.Eval(sTunnel + 75f, out var sfp, out var sff, out _);
            Vector3 sfr = Vector3.Cross(Vector3.up, new Vector3(sff.x, 0f, sff.z).normalized);
            Sandfall(root, sfp + sfr * 26f + Vector3.up * 40f, 26f, 110f, new Vector3(sff.x, 0f, sff.z).normalized);
            Oasis(root, A.PosAt(sTunnel + 60f + 30f + 55f + 40f));
            SunkenCity(root, (launch + landStart) * 0.5f, 220f, 34);
            SunkenCity(root, A.PosAt(A.Length * 0.75f) + side * 60f, 90f, 10);
            float sCanyon = 36f + 50f;
            Scenery.CliffWall(root, B, sCanyon, sCanyon + 34f * Mathf.Deg2Rad * 110f, -1f);
            StormFrom = B.Length * 0.42f; StormTo = B.Length * 0.62f; SunsetFrom = B.Length * 0.62f;
            Scenery.Birds(root, launch + flat * 150f + Vector3.up * 10f, 18);

            B.Eval(B.Length, out var cEnd, out var cf, out _);
            crownPos = cEnd;
            World1.SkyCrown(root, cEnd, cf);
            DuneIsland(root, ArenaCentre + Vector3.down * 12f, 42f);
            DuneIsland(root, landStart + new Vector3(0f, -4f, 14f), 36f);
            return new[] { A, B, C };
        }

        // ------------------------------------------------------------ sky, light, sea
        public static void Sky(Transform root)
        {
            Material sky;
            var pano = Resources.Load<Texture2D>("NabzDesert");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh);
                sky.SetTexture("_MainTex", pano);
                sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.1f); sky.SetFloat("_Rotation", 180f);
                sky.SetColor("_Tint", new Color(0.52f, 0.5f, 0.48f));
            }
            else
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                sky.SetFloat("_SunSize", 0.07f);
                sky.SetColor("_SkyTint", new Color(0.95f, 0.7f, 0.45f));
                sky.SetColor("_GroundColor", new Color(0.75f, 0.5f, 0.3f));
                sky.SetFloat("_Exposure", 1.3f);
            }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.75f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.68f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.35f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.98f, 0.82f, 0.62f);
            RenderSettings.fogStartDistance = 300f; RenderSettings.fogEndDistance = 2000f;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.88f, 0.7f);
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(28f, 165f, 0f);
            RenderSettings.sun = sun;
            var sea = Gfx.Prim(PrimitiveType.Plane, Gfx.Solid(Sea, 0.95f), root, Vector3.zero, new Vector3(600f, 1f, 600f));
            sea.name = "InlandSea";
            // far dune belts all around
            var rnd = new System.Random(4);
            for (int i = 0; i < 46; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 600f + (float)rnd.NextDouble() * 900f;
                var p = new Vector3(Mathf.Cos(ang) * d, -12f, Mathf.Sin(ang) * d + 400f);
                float w = 120f + (float)rnd.NextDouble() * 160f;
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/sand", i % 2 == 0 ? Sand : Sand2, 6f), root, p, new Vector3(w, 40f + (float)rnd.NextDouble() * 50f, w * 0.6f));
            }
        }

        // ------------------------------------------------------------ landmarks
        static void StartTower(Transform root, Vector3 basePos)
        {
            var g = new GameObject("RuinedTower").transform;
            g.SetParent(root, false);
            g.position = basePos;
            var st = Gfx.Textured("Tex/sandstone", Stone, 2f);
            Gfx.Prim(PrimitiveType.Cylinder, st, g, new Vector3(0f, 52f, 0f), new Vector3(16f, 54f, 16f));
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(Gfx.Gold, 0.8f, 1f), g, new Vector3(0f, 106f, 0f), new Vector3(17f, 0.6f, 17f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Teal), g, new Vector3(Mathf.Cos(a) * 8.1f, 96f, Mathf.Sin(a) * 8.1f), new Vector3(1.2f, 3f, 1.2f));
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/sand", Sand, 4f), g, new Vector3(0f, 0f, 0f), new Vector3(90f, 30f, 90f));
        }

        static void Dunes(Transform root, TrackPath path, float s0, float s1)
        {
            var rnd = new System.Random(8);
            for (float s = s0; s < s1; s += 22f)
            {
                path.Eval(s, out var p, out var f, out _);
                Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                foreach (int sd in new[] { -1, 1 })
                {
                    float w = 50f + (float)rnd.NextDouble() * 40f;
                    float top = Mathf.Max(6f, p.y - 8f - (float)rnd.NextDouble() * 10f);
                    var d = Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/sand", rnd.NextDouble() > 0.5 ? Sand : Sand2, 4f), root, Vector3.zero, new Vector3(w, top * 2f, w * 0.7f));
                    d.transform.position = new Vector3(p.x, 0f, p.z) + r * sd * (w * 0.5f + 8f);
                    d.transform.rotation = Quaternion.LookRotation(f.x * f.x + f.z * f.z > 1e-4f ? new Vector3(f.x, 0f, f.z) : Vector3.forward);
                }
            }
        }

        static void GlyphTunnel(Transform root, TrackPath path, float s0, float s1)
        {
            var g = new GameObject("GlyphTunnel").transform;
            g.SetParent(root, false);
            var st = Gfx.Textured("Tex/temple", Color.white, 1f); var st2 = Gfx.Textured("Tex/sandstone", Stone, 1f);
            var glyph = Gfx.Glow(new Color(1f, 0.8f, 0.3f)); var glyph2 = Gfx.Glow(Teal);
            int k = 0;
            for (float s = s0; s < s1; s += 5f, k++)
            {
                path.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(u, f).normalized;
                var rot = Quaternion.LookRotation(f, u);
                foreach (int sd in new[] { -1, 1 })
                {
                    var w = Gfx.Prim(PrimitiveType.Cube, k % 2 == 0 ? st : st2, g, Vector3.zero, new Vector3(2.5f, 9f, 5.2f));
                    w.transform.SetPositionAndRotation(p + r * sd * 5.2f + u * 3.5f, rot);
                    if (k % 2 == 0)
                    {
                        var gl = Gfx.Prim(PrimitiveType.Cube, sd > 0 ? glyph : glyph2, g, Vector3.zero, new Vector3(0.1f, 1.4f, 0.9f));
                        gl.transform.SetPositionAndRotation(p + r * sd * 3.9f + u * 2.5f, rot);
                    }
                }
                var roof = Gfx.Prim(PrimitiveType.Cube, st, g, Vector3.zero, new Vector3(13f, 2f, 5.2f));
                roof.transform.SetPositionAndRotation(p + u * 8.5f, rot);
            }
        }

        static void Sandfall(Transform root, Vector3 top, float width, float height, Vector3 facing)
        {
            var g = new GameObject("Sandfall").transform;
            g.SetParent(root, false);
            g.SetPositionAndRotation(top, Quaternion.LookRotation(Vector3.Cross(Vector3.up, facing)));
            var sheet = Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(1f, 0.78f, 0.45f, 0.85f)), g, new Vector3(0f, -height * 0.5f, 0f), new Vector3(width, height, 1f));
            sheet.AddComponent<Scroll>();
            Gfx.Prim(PrimitiveType.Cube, Gfx.Textured("Tex/sandstone", Stone, 2f), g, new Vector3(0f, 4f, 6f), new Vector3(width + 14f, 14f, 16f));
            var go = new GameObject("SandCloud");
            go.transform.SetParent(g, false);
            go.transform.localPosition = new Vector3(0f, -height, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f); main.startSize = new ParticleSystem.MinMaxCurve(8f, 18f);
            main.startColor = new Color(1f, 0.8f, 0.55f, 0.5f); main.maxParticles = 140; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 2f, 8f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
        }

        static void Oasis(Transform root, Vector3 near)
        {
            var g = new GameObject("Oasis").transform;
            g.SetParent(root, false);
            g.position = new Vector3(near.x, 0.3f, near.z);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Textured("Tex/sand", Sand, 4f), g, new Vector3(0f, 0f, 0f), new Vector3(70f, 0.6f, 70f));
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.15f, 0.85f, 0.8f), 0.98f), g, new Vector3(0f, 0.35f, 0f), new Vector3(40f, 0.3f, 40f));
            var rnd = new System.Random(17);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad, d = 24f + (float)rnd.NextDouble() * 8f;
                PalmTree(g, new Vector3(Mathf.Cos(a) * d, 0.5f, Mathf.Sin(a) * d), 8f + (float)rnd.NextDouble() * 6f, (float)rnd.NextDouble() * 20f - 10f);
            }
        }

        static void PalmTree(Transform parent, Vector3 local, float h, float lean)
        {
            if (Scenery.TreeCard(parent, local, h * 1.5f, "Trees/palm", new System.Random((int)(local.x * 31 + local.z * 17)))) return;
            var t = new GameObject("Palm").transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            t.localRotation = Quaternion.Euler(lean, local.x * 10f, lean * 0.5f);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.55f, 0.4f, 0.25f), 0.1f), t, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.7f, h * 0.5f, 0.7f));
            var leaf = Gfx.Solid(Palm, 0.3f);
            for (int k = 0; k < 6; k++)
            {
                var l = Gfx.Prim(PrimitiveType.Cube, leaf, t, new Vector3(0f, h, 0f), new Vector3(0.8f, 0.12f, 5f));
                l.transform.localRotation = Quaternion.Euler(25f, k * 60f, 0f);
                l.transform.localPosition = new Vector3(0f, h, 0f) + l.transform.localRotation * new Vector3(0f, 0f, 2.2f);
            }
        }

        /// Domes, arches and leaning towers sinking into the sea and sand.
        static void SunkenCity(Transform root, Vector3 centre, float radius, int count)
        {
            var g = new GameObject("SunkenCity").transform;
            g.SetParent(root, false);
            var st = Gfx.Textured("Tex/sandstone", Stone, 2f); var dome = Gfx.Solid(Teal, 0.75f, 0.2f); var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f);
            var rnd = new System.Random(count * 7 + 3);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * radius;
                var p = new Vector3(centre.x + Mathf.Cos(a) * d, 0f, centre.z + Mathf.Sin(a) * d);
                int kind = rnd.Next(4);
                float s = 8f + (float)rnd.NextDouble() * 14f;
                if (kind == 0)          // half-sunk dome on a drum
                {
                    Gfx.Prim(PrimitiveType.Cylinder, st, g, p + Vector3.up * s * 0.3f, new Vector3(s, s * 0.35f, s));
                    Gfx.Prim(PrimitiveType.Sphere, dome, g, p + Vector3.up * s * 0.6f, Vector3.one * s * 0.95f);
                    Gfx.Prim(PrimitiveType.Sphere, gold, g, p + Vector3.up * s * 1.1f, Vector3.one * s * 0.08f);
                }
                else if (kind == 1)     // leaning tower
                {
                    var t = Gfx.Prim(PrimitiveType.Cylinder, st, g, p, new Vector3(s * 0.4f, s * 1.6f, s * 0.4f));
                    t.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 24f - 12f, 0f, (float)rnd.NextDouble() * 24f - 12f);
                    Gfx.Prim(PrimitiveType.Sphere, dome, g, p + t.transform.up * s * 1.6f, Vector3.one * s * 0.45f);
                }
                else if (kind == 2)     // broken arch
                {
                    var r = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
                    var arch = new GameObject("Arch").transform; arch.SetParent(g, false); arch.SetPositionAndRotation(p, r);
                    Gfx.Prim(PrimitiveType.Cube, st, arch, new Vector3(-s * 0.5f, s * 0.6f, 0f), new Vector3(s * 0.25f, s * 1.2f, s * 0.3f));
                    Gfx.Prim(PrimitiveType.Cube, st, arch, new Vector3(s * 0.5f, s * 0.45f, 0f), new Vector3(s * 0.25f, s * 0.9f, s * 0.3f));
                    Gfx.Prim(PrimitiveType.Cube, st, arch, new Vector3(-s * 0.1f, s * 1.25f, 0f), new Vector3(s * 0.95f, s * 0.2f, s * 0.3f));
                }
                else                    // columns
                    for (int k = 0; k < 4; k++)
                        Gfx.Prim(PrimitiveType.Cylinder, st, g, p + new Vector3(k * s * 0.35f, s * 0.4f, 0f), new Vector3(s * 0.12f, s * (0.3f + (k % 2) * 0.25f), s * 0.12f));
                if (rnd.NextDouble() > 0.6) Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/sand", Sand2, 4f), g, p + new Vector3(s * 0.7f, 0f, 0f), new Vector3(s * 2f, s * 0.6f, s * 1.4f));
            }
        }

        static void DuneIsland(Transform root, Vector3 top, float r)
        {
            var g = new GameObject("DuneIsland").transform;
            g.SetParent(root, false);
            g.position = top;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Textured("Tex/sand", Sand, 4f), g, Vector3.down * r * 0.35f, new Vector3(r * 2f, r * 0.8f, r * 2f));
            var rnd = new System.Random((int)top.x);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * r * 0.6f;
                PalmTree(g, new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), 7f + (float)rnd.NextDouble() * 5f, (float)rnd.NextDouble() * 16f - 8f);
            }
        }
    }
}

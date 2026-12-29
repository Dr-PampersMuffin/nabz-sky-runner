using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 4, the Cloud Kingdom: stage "SKYBREAKER". A new kind of ride, built around speed instead of loops.
    /// Ride A: dive off a palace balcony onto a living JETSTREAM. At the split lean LEFT for the low pearl stream or
    /// RIGHT for the high stream (faster, gear pieces, more danger). Sky dragons hunt you, then you punch through
    /// the first CLOUD WALL at Mach 1 and launch into the WINGSUIT CANYON: a long glide through a canyon of storm
    /// clouds, faster the closer you hug the walls. Ride B: the storm bridge, drafting a SKY WHALE, the dragon
    /// gauntlet, the second cloud wall and the HYPERSPEED LAKE, then the chase of the TEMPEST LEVIATHAN.
    public static class World4
    {
        public const float ArenaRadius = 170f;
        public static Vector3 ArenaCentre;
        public const float CanyonLength = 1500f, CanyonDrop = 120f;
        public static readonly float[] Gaps = { CanyonLength, 70f };
        public static float StreamFrom, StreamTo, WallA, WhaleFrom, WhaleTo, WallB, LakeFrom, LakeTo;
        public static Vector3 CanyonFrom, CanyonTo, CanyonSide;

        static readonly Color Marble = new Color(0.9f, 0.88f, 0.85f), Cloud = new Color(0.9f, 0.88f, 0.92f), Sun = new Color(1f, 0.82f, 0.5f);
        static readonly Color Cyan = new Color(0.35f, 0.95f, 1f), Rose = new Color(1f, 0.55f, 0.7f), Violet = new Color(0.7f, 0.5f, 1f);

        /// The wingsuit canyon's centre line (t: 0 at the launch, 1 at the landing).
        public static Vector3 CanyonAt(float t) =>
            Vector3.Lerp(CanyonFrom, CanyonTo, t) + CanyonSide * Mathf.Sin(t * Mathf.PI * 2.5f) * 80f + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 26f);
        public static float CanyonHalfWidth(float t) => 34f + 10f * Mathf.Sin(t * Mathf.PI * 7f);

        // ------------------------------------------------------------------ encounters
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd, Gear gear, SpeedFX fx, Transform root)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1];
            float L = A.Length, LB = B.Length;
            // the jetstream: dragons and storm hounds; obstacles on the middle stream push you to pick a stream
            pd.OnTrack(A, 70f, 0f, 2.4f, Pods.Kind.Shield);
            hz.Add(0, StreamFrom + 60f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Raptor, 0, StreamFrom + 40f, 1);           // SKY DRAGON escort
            hz.Add(0, StreamFrom + 150f, Hazards.Kind.Pillar, 1);
            cr.Spawn(Creatures.Kind.Fang, 0, StreamFrom + 200f, -1);
            hz.Add(0, StreamFrom + 260f, Hazards.Kind.Blade);
            pd.OnTrack(A, StreamTo + 20f, 0f, 2.4f, Pods.Kind.Laser);
            cr.Spawn(Creatures.Kind.Stalker, 0, StreamTo + 50f, 1);
            hz.Add(0, StreamTo + 85f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Raptor, 0, StreamTo + 100f, -1);
            hz.Add(0, StreamTo + 140f, Hazards.Kind.Geyser, 1);
            cr.Spawn(Creatures.Kind.Razor, 0, StreamTo + 170f, 1);
            pd.OnTrack(A, WallA - 40f, 2.2f, 3f, Pods.Kind.Speed);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.95f, 1);                  // two dragons follow you into the canyon
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.96f, -1);
            // ride B: storm bridge, the whale, the dragon gauntlet, the lake
            hz.Add(1, 50f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Fang, 1, 110f, 1);
            hz.Add(1, WhaleFrom + 60f, Hazards.Kind.Pillar, -1);
            hz.Add(1, WhaleFrom + 150f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Raptor, 1, WhaleTo + 10f, 1);
            cr.Spawn(Creatures.Kind.Basilisk, 1, WhaleTo + 70f, -1);
            hz.Add(1, WhaleTo + 110f, Hazards.Kind.Blade);
            cr.Spawn(Creatures.Kind.Raptor, 1, WhaleTo + 130f, -1);
            pd.OnTrack(B, WallB - 30f, 0f, 2.6f, Pods.Kind.Energy);
            cr.Spawn(Creatures.Kind.Titan, 1, LakeFrom + 160f, 1);
            hz.Add(1, LakeFrom + 90f, Hazards.Kind.Barrier);
            hz.Add(1, LakeFrom + 230f, Hazards.Kind.Pillar, 1);
            hz.Add(1, LakeFrom + 330f, Hazards.Kind.Gap);
            hz.Add(1, LakeFrom + 420f, Hazards.Kind.Pillar, -1);
            pd.OnTrack(B, LakeTo - 30f, -2.2f, 3.2f, Pods.Kind.Ancient);
            // gear pieces: the high stream, the canyon walls, the lake's boost lanes
            if (A.Forks.Count > 1)
            {
                var hi = A.Forks[1].P;
                for (int k = 0; k < 3; k++) gear.OnTrack(hi, hi.Length * (0.3f + k * 0.2f), 0f, 2.6f, Gear.Kind.Wings);
                gear.OnTrack(hi, hi.Length * 0.85f, 1.8f, 3.4f, Gear.Kind.Boots);
                var lo = A.Forks[0].P;
                gear.OnTrack(lo, lo.Length * 0.6f, -1.8f, 2.4f, Gear.Kind.Heart);
            }
            for (int k = 0; k < 4; k++)
            {
                float t = 0.2f + k * 0.18f;
                Vector3 c = CanyonAt(t), d = (CanyonAt(t + 0.01f) - c).normalized;
                Vector3 perp = Vector3.Cross(Vector3.up, new Vector3(d.x, 0f, d.z).normalized);
                gear.Spawn(c + perp * (k % 2 == 0 ? 1f : -1f) * (CanyonHalfWidth(t) - 9f), k == 3 ? Gear.Kind.Heart : Gear.Kind.Wings);
            }
            gear.OnTrack(B, LakeFrom + 120f, 2.2f, 2.4f, Gear.Kind.Boots);
            gear.OnTrack(B, LakeFrom + 300f, -2.2f, 2.4f, Gear.Kind.Boots);
            gear.OnTrack(B, LakeFrom + 380f, 0f, 3.4f, Gear.Kind.Gloves);
            // dragons and medusae drop gloves gems and random gear
            Creatures.OnKilled = (pos, kind) => { if (kind == Creatures.Kind.Raptor && Gear.I != null) Gear.I.Spawn(pos + Vector3.up, Gear.Kind.Gloves); };
            // speed: two cloud walls and the hyperspeed lake
            fx.Wall(root, 0, WallA);
            fx.Wall(root, 1, WallB);
            fx.Hyper(1, LakeFrom, LakeTo);
            SkyWhale.Pace(r, 1, WhaleFrom, WhaleTo, root);
            for (int k = 0; k < 7; k++)
            {
                float t = 0.12f + k * 0.12f;
                Vector3 c = CanyonAt(t), d = (CanyonAt(t + 0.01f) - c).normalized;
                Vector3 perp = Vector3.Cross(Vector3.up, new Vector3(d.x, 0f, d.z).normalized);
                Medusa.Create(root, c + perp * (k % 2 == 0 ? -14f : 16f) + Vector3.up * ((k % 3) * 7f - 6f), r);
            }
            for (int k = 0; k < 4; k++) { B.Eval(WhaleTo + 40f + k * 45f, out var p, out var f, out var u); Medusa.Create(root, p + u * 9f + Vector3.Cross(u, f).normalized * (k % 2 == 0 ? 5f : -5f), r); }
            var canyon = new GameObject("WingsuitCanyonFX").AddComponent<WingsuitCanyon>();
            canyon.rider = r; canyon.fx = fx;
            Rider.FlightAccel = canyon.Accel;
        }

        // ------------------------------------------------------------------ the rides
        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            // ================= RIDE A: THE JETSTREAM =================
            var a = new TrackBuilder(new Vector3(0f, 240f, 0f), Vector3.forward);
            a.Run(25f)                                   // 1 the palace balcony
             .Boost(30f, 16f)                            // 2 launch
             .Drop(80f, 50f, 6f, 6f)                     // 3 dive onto the jetstream
             .Turn(-50f, 140f, 25f, -8f)                 // 4 THE TRIPLE JETSTREAM: lean left or right at the split
             .Turn(60f, 140f, 25f, -8f)
             .Turn(-55f, 140f, 25f, -6f)
             .Run(60f, 0f)
             .Hill(50f, 14f)                             // 5 the dragon run
             .Turn(70f, 90f, 35f, 0f)
             .Run(90f, 0f)
             .Boost(30f, 22f)                            // 6 build to Mach 1...
             .Run(40f, 0f)                               //   ...and punch through the CLOUD WALL
             .Run(50f, 36f);                             // 7 launch into the WINGSUIT CANYON
            var A = a.Build(true);
            StreamFrom = 25f + 30f + 80f + 10f;
            StreamTo = 25f + 30f + 80f + 140f * Mathf.Deg2Rad * (50f + 60f + 55f) - 20f;
            WallA = A.Length - 50f - 20f;

            // ---- the three streams
            var low = A.Parallel(StreamFrom, StreamTo, -16f, -5f);
            var high = A.Parallel(StreamFrom, StreamTo, 16f, 12f);
            high.Boosts.Add(new Vector3(30f, high.Length - 40f, 9f));
            A.Forks.Add((low, StreamFrom, StreamTo, -1, "LOW STREAM!  Shards everywhere"));
            A.Forks.Add((high, StreamFrom, StreamTo, 1, "HIGH STREAM!  Faster, gear, danger"));

            // ================= RIDE B: THUNDER ROAD AND THE HYPERSPEED LAKE =================
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 landB = launch + flat * CanyonLength - Vector3.up * CanyonDrop;
            CanyonFrom = launch; CanyonTo = landB; CanyonSide = side;
            var b = new TrackBuilder(landB, flat);
            b.Run(36f)                                   // 8 land on the storm bridge
             .Drop(50f, 25f, 2f, 999f)
             .Turn(90f, 60f, 45f, 0f)
             .Run(240f, 2f)                              // 9 draft behind the SKY WHALE
             .Turn(-80f, 60f, 45f, -10f)
             .Hill(45f, 12f)                             // 10 the dragon gauntlet
             .Hill(45f, 12f)
             .Boost(30f, 24f)
             .Run(40f, 0f)                               // 11 the second CLOUD WALL
             .Drop(60f, 40f, 4f, 999f)                   // 12 down to the mirror lake...
             .Run(520f, 0f)                              // 13 THE HYPERSPEED LAKE
             .Turn(60f, 80f, 35f, 10f)
             .Run(40f, 20f);                             // 14 leap into the storm: the chase begins
            var B = b.Build(false);
            B.GapJump = true;
            WhaleFrom = 36f + 50f + 60f * Mathf.Deg2Rad * 90f; WhaleTo = WhaleFrom + 240f;
            WallB = WhaleTo + 60f * Mathf.Deg2Rad * 80f + 45f + 45f + 30f + 18f;
            LakeFrom = WallB + 22f + 60f; LakeTo = LakeFrom + 520f;
            for (float s = LakeFrom + 40f; s < LakeTo - 30f; s += 110f) B.Boosts.Add(new Vector3(s, s + 30f, 20f));

            // ================= THE CHASE CIRCUIT =================
            B.Eval(B.Length, out var bEnd, out var bf, out _);
            Vector3 bfl = new Vector3(bf.x, 0f, bf.z).normalized;
            Vector3 arenaStart = bEnd + bfl * Gaps[1] + Vector3.up * 6f;
            var ar = new TrackBuilder(arenaStart, bfl);
            ar.Turn(360f, ArenaRadius, 22f, 0f);
            var C = ar.Build(false);
            C.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, bfl) * ArenaRadius;

            TrackMesh.Build(low, root, "LowStream");
            TrackMesh.Build(high, root, "HighStream");
            TrackMesh.Build(A, root, "Skybreaker_A");
            TrackMesh.Build(B, root, "Skybreaker_B");
            TrackMesh.Build(C, root, "ChaseCircuit");

            // ---------- shards, cores, drones, gates ----------
            pk.PearlRun(A, 6f, StreamFrom, 0, 3f);
            pk.PearlRun(low, 10f, low.Length - 10f, 1, 2.2f);
            pk.PearlRun(high, 10f, high.Length - 10f, 0, 4f);
            pk.PearlRun(A, StreamTo + 10f, WallA - 10f, 2, 3f);
            pk.StarCore(high.PosAt(high.Length * 0.5f) + Vector3.up * 2.6f);
            pk.PearlRun(B, 10f, WhaleFrom, 1, 3f);
            pk.PearlRun(B, WhaleFrom, WhaleTo, 0, 2.6f);
            pk.PearlRun(B, LakeFrom, LakeTo, 2, 2.6f);
            pk.StarCore(B.PosAt(WhaleFrom + 120f) + Vector3.up * 2.6f);
            pk.StarCore(B.PosAt(LakeFrom + 260f) + Vector3.up * 2.6f);
            foreach (var T in new[] { A, B })
                for (float s = 140f; s < T.Length - 90f; s += 95f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 16; g++)
            {
                float t = g / 17f;
                Vector3 gp = CanyonAt(t), nx = CanyonAt(t + 0.01f);
                pk.Gate(gp, nx - gp, 8f);
                if (g % 3 == 0) pk.PearlArc(gp, nx - gp);
            }

            // ---------- the Cloud Kingdom ----------
            Palace(root, new Vector3(0f, 0f, -30f), 1.6f, true);
            WingsuitCanyonWalls(root);
            MirrorLake(root, B, LakeFrom, LakeTo);
            RingTunnel(root, B, LakeFrom + 20f, LakeTo - 20f);
            StormBridge(root, B, 36f, 36f + 50f + 60f * Mathf.Deg2Rad * 90f);
            var rnd = new System.Random(12);
            for (int k = 0; k < 9; k++)
            {
                float ang = k * 40f * Mathf.Deg2Rad, d = 380f + (k % 3) * 160f;
                Vector3 at = new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d + 500f);
                Palace(root, at, 0.8f + (float)rnd.NextDouble() * 0.7f, false);
            }
            for (int k = 0; k < 5; k++) Windmill(root, A.PosAt(A.Length * (0.15f + k * 0.17f)) + side * (k % 2 == 0 ? 70f : -70f) - Vector3.up * 40f);
            Rainbow(root, A.PosAt(StreamFrom + 180f) + flat * 60f, flat);
            Rainbow(root, landB + flat * 300f + side * 120f, side);
            for (int k = 0; k < 4; k++) SkyWhale.Ambient(root, new Vector3(Mathf.Cos(k * 1.6f) * 300f, 120f + k * 25f, 400f + Mathf.Sin(k * 1.6f) * 300f), 140f + k * 40f, k);
            Scenery.Birds(root, A.PosAt(A.Length * 0.4f) + Vector3.up * 20f, 22);
            B.Eval(B.Length, out var cEnd, out var cf, out _);
            World1.SkyCrown(root, cEnd, cf);
            Palace(root, ArenaCentre + Vector3.Cross(Vector3.up, bfl) * (ArenaRadius + 160f) + Vector3.down * 40f, 1.8f, true);     // the storm-wrecked palace beyond the circuit
            crownPos = cEnd;
            return new[] { A, B, C };
        }

        // ------------------------------------------------------------------ sky and the cloud sea
        public static void Sky(Transform root)
        {
            Material sky;
            var pano = Resources.Load<Texture2D>("NabzClouds");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh);
                sky.SetTexture("_MainTex", pano);
                sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.15f); sky.SetFloat("_Rotation", 0f);
                sky.SetColor("_Tint", new Color(0.52f, 0.5f, 0.48f));
            }
            else
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                sky.SetFloat("_SunSize", 0.06f);
                sky.SetColor("_SkyTint", new Color(0.55f, 0.65f, 0.95f));
                sky.SetColor("_GroundColor", new Color(0.95f, 0.9f, 0.85f));
                sky.SetFloat("_Exposure", 1.3f);
            }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.78f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.75f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.56f, 0.6f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.98f, 0.9f, 0.82f);
            RenderSettings.fogStartDistance = 350f; RenderSettings.fogEndDistance = 2400f;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.2f; sun.color = Sun;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(32f, 20f, 0f);       // light travels the way you ride: what you look at is sunlit
            RenderSettings.sun = sun;
            var sea = Gfx.Prim(PrimitiveType.Plane, Gfx.Solid(new Color(0.9f, 0.86f, 0.88f), 0.2f), root, Vector3.zero, new Vector3(700f, 1f, 700f));
            sea.name = "CloudSea";
            var rnd = new System.Random(5);
            var sea2 = new List<(Vector3, float, Color)>();
            for (int i = 0; i < 45; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 120f + (float)rnd.NextDouble() * 1500f;
                var p = new Vector3(Mathf.Cos(ang) * d, -6f + (float)rnd.NextDouble() * 10f, Mathf.Sin(ang) * d + 600f);
                float k = 0.9f + (float)rnd.NextDouble() * 0.1f;
                sea2.Add((p, 90f + (float)rnd.NextDouble() * 90f, new Color(1f * k, 0.9f * k, 0.86f * k, 1f)));     // sunlit gold-rose puffs
            }
            Clouds.Bank(root, "puffs", sea2, "CloudSeaPuffs");
        }

        // ------------------------------------------------------------------ landmarks
        /// A white-marble and gold sky palace on a cloud island: tiers, domes, spires and a glowing crown.
        static void Palace(Transform root, Vector3 at, float scale, bool big)
        {
            var g = new GameObject("CloudPalace").transform; g.SetParent(root, false); g.position = at; g.localScale = Vector3.one * scale;
            if (!big && Models.Place(g, "cloud_palace", 130f, new Vector3(0f, -8f, 0f), (at.x * 7f) % 360f, false, 0.5f, new Color(0.45f, 0.42f, 0.4f)) != null)
            {   // the sculpted palace on a soft cloud base
                var bc = new List<(Vector3, float, Color)>();
                for (int k = 0; k < 5; k++) { float a = k * 72f * Mathf.Deg2Rad; bc.Add((at + new Vector3(Mathf.Cos(a) * 50f, -10f + (k % 3) * 5f, Mathf.Sin(a) * 42f) * scale, 75f * scale, new Color(1f, 0.93f, 0.9f, 1f))); }
                Clouds.Bank(root, "puffs", bc, "PalaceCloud");
                return;
            }
            var marble = Gfx.Textured("Tex/marble", Marble, 2f);
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f);
            var dome = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.95f, 0.35f), new Vector2(0.7f, 0.75f), new Vector2(0.3f, 0.95f), new Vector2(0f, 1f) }, 12);
            var spire = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.3f, 0.6f), new Vector2(0f, 1f) }, 8);
            var baseC = new List<(Vector3, float, Color)>();
            for (int k = 0; k < 5; k++) { float a = k * 72f * Mathf.Deg2Rad; baseC.Add((at + new Vector3(Mathf.Cos(a) * 45f, -6f + (k % 3) * 5f, Mathf.Sin(a) * 38f) * scale, 70f * scale, new Color(1f, 0.93f, 0.9f, 1f))); }
            baseC.Add((at + Vector3.down * 10f * scale, 110f * scale, Color.white));
            Clouds.Bank(root, "puffs", baseC, "PalaceCloud");
            float[] tiers = big ? new[] { 60f, 44f, 30f } : new[] { 44f, 30f };
            float y = 14f;
            foreach (float w in tiers)
            {
                Gfx.Prim(PrimitiveType.Cylinder, marble, g, new Vector3(0f, y + 10f, 0f), new Vector3(w, 10f, w));
                Gfx.Prim(PrimitiveType.Cylinder, gold, g, new Vector3(0f, y + 20.5f, 0f), new Vector3(w + 1f, 0.6f, w + 1f));
                y += 21f;
            }
            var d = Gfx.MeshObj("Dome", dome, gold, g); d.transform.localPosition = new Vector3(0f, y, 0f); d.transform.localScale = new Vector3(14f, 18f, 14f);
            var sp = Gfx.MeshObj("Spire", spire, gold, g); sp.transform.localPosition = new Vector3(0f, y + 17f, 0f); sp.transform.localScale = new Vector3(2f, 16f, 2f);
            for (int k = 0; k < 6; k++)
            {
                float ang = k * 60f * Mathf.Deg2Rad, r = tiers[0] * 0.5f + 4f;
                Vector3 tp = new Vector3(Mathf.Cos(ang) * r, 14f, Mathf.Sin(ang) * r);
                Gfx.Prim(PrimitiveType.Cylinder, marble, g, tp + Vector3.up * 20f, new Vector3(6f, 20f, 6f));
                var td = Gfx.MeshObj("TowerDome", dome, gold, g); td.transform.localPosition = tp + Vector3.up * 40f; td.transform.localScale = new Vector3(4f, 6f, 4f);
                var ts = Gfx.MeshObj("TowerSpire", spire, gold, g); ts.transform.localPosition = tp + Vector3.up * 45.5f; ts.transform.localScale = new Vector3(0.8f, 7f, 0.8f);
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(1f, 0.9f, 0.6f)), g, new Vector3(0f, y + 34f, 0f), Vector3.one * 3f);
        }

        /// The wingsuit canyon: towering storm-cloud walls lit from inside by lightning, stone arches and spires.
        static void WingsuitCanyonWalls(Transform root)
        {
            var g = new GameObject("WingsuitCanyon").transform; g.SetParent(root, false);
            var storm = Gfx.Solid(new Color(0.3f, 0.32f, 0.46f), 0.05f, 0f, new Color(0.03f, 0.03f, 0.06f));
            var storm2 = Gfx.Solid(new Color(0.42f, 0.42f, 0.58f), 0.05f, 0f, new Color(0.05f, 0.04f, 0.08f));
            var stone = Gfx.Textured("Tex/marble", new Color(0.7f, 0.68f, 0.75f), 1f);
            var rnd = new System.Random(88);
            var wall = new List<(Vector3, float, Color)>();
            int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 c = CanyonAt(t), d = (CanyonAt(Mathf.Min(1f, t + 0.01f)) - CanyonAt(Mathf.Max(0f, t - 0.01f))).normalized;
                Vector3 perp = Vector3.Cross(Vector3.up, new Vector3(d.x, 0f, d.z).normalized);
                float hw = CanyonHalfWidth(t);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    // a dark solid core far back, so you never see through the wall...
                    // a deep third layer of storm cloud far back, so you never see through the wall
                    // ...and soft painted storm clouds in front of it, two layers deep
                    for (int h = -1; h <= 1; h++)
                        for (int layer = 0; layer < 2; layer++)
                        {
                            float sz = (48f + (float)rnd.NextDouble() * 30f) * (layer == 1 ? 1.4f : 1f);
                            float sh = 0.75f + (float)rnd.NextDouble() * 0.35f;
                            wall.Add((c + perp * sd * (hw + 10f + layer * 26f + (float)rnd.NextDouble() * 6f) + Vector3.up * (h * 34f + (float)rnd.NextDouble() * 10f) + d * ((float)rnd.NextDouble() * 20f - 10f), sz, new Color(sh, sh, sh * 1.05f, 1f)));
                        }
                }
                if (i % 8 == 4)       // a stone arch spanning the canyon
                {
                    var arch = new GameObject("SkyArch").transform; arch.SetParent(g, false);
                    arch.SetPositionAndRotation(c + Vector3.up * 2f, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized, Vector3.up));
                    Gfx.MeshObj("Arch", Gfx.Torus(hw + 4f, 2.5f, 48, 8), stone, arch);
                    Gfx.MeshObj("ArchGlow", Gfx.Torus(hw + 1.2f, 0.4f, 48, 6), Gfx.Glow(Cyan), arch);
                }
                if (i % 9 == 6)       // a falling stream of light pouring off a floating rock
                {
                    var rock = Gfx.Prim(PrimitiveType.Sphere, stone, g, c + perp * (hw * 0.6f) + Vector3.up * 34f, new Vector3(16f, 10f, 14f));
                    Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(0.6f, 0.9f, 1f, 0.3f)), rock.transform, new Vector3(0f, -4f, 0f), new Vector3(0.3f, 6f, 1f));
                }
            }
            Clouds.Bank(g, "storm", wall, "StormCloudBank");
        }

        static void StormBridge(Transform root, TrackPath B, float s0, float s1)
        {
            var g = new GameObject("StormBridge").transform; g.SetParent(root, false);
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f);
            for (float s = s0; s < s1; s += 12f)
            {
                B.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(u, f).normalized;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Gfx.Prim(PrimitiveType.Cylinder, gold, g, p + r * sd * 5.5f + u * 2.5f, new Vector3(0.4f, 2.5f, 0.4f));
                    Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Cyan), g, p + r * sd * 5.5f + u * 5.2f, Vector3.one * 0.7f);
                }
            }
        }

        /// The hyperspeed lake: a mirror of gold and rose cloud under the track.
        static void MirrorLake(Transform root, TrackPath B, float s0, float s1)
        {
            B.Eval((s0 + s1) * 0.5f, out var mid, out var mf, out _);
            var lake = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(1f, 0.82f, 0.72f), 0.98f, 0.4f, new Color(0.35f, 0.22f, 0.2f)), root, new Vector3(mid.x, mid.y - 5f, mid.z), new Vector3(700f, 0.2f, 700f));
            lake.name = "MirrorLake";
        }

        /// Rings of light every 24 m down the lake that flare and grow as you rush through them.
        static void RingTunnel(Transform root, TrackPath B, float s0, float s1)
        {
            var g = new GameObject("RingTunnel").transform; g.SetParent(root, false);
            Color[] cols = { Sun, Rose, Cyan, Violet };
            int i = 0;
            for (float s = s0; s < s1; s += 24f, i++)
            {
                B.Eval(s, out var p, out var f, out var u);
                var ring = Gfx.MeshObj("SpeedRing", Gfx.Torus(9f, 0.25f, 48, 6), Gfx.Glow(cols[i % cols.Length]), g);
                ring.transform.SetPositionAndRotation(p + u * 3f, Quaternion.LookRotation(f, u));
                ring.AddComponent<RingPulse>();
            }
        }

        static void Windmill(Transform root, Vector3 at)
        {
            var g = new GameObject("SkyWindmill").transform; g.SetParent(root, false); g.position = at;
            var marble = Gfx.Textured("Tex/marble", Marble, 1f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(Cloud, 0.1f, 0f, new Color(0.1f, 0.09f, 0.11f)), g, Vector3.zero, new Vector3(50f, 16f, 40f));
            Gfx.Prim(PrimitiveType.Cylinder, marble, g, new Vector3(0f, 25f, 0f), new Vector3(7f, 25f, 7f));
            var hub = new GameObject("Rotor").transform; hub.SetParent(g, false); hub.localPosition = new Vector3(0f, 50f, 5f);
            for (int k = 0; k < 4; k++)
            {
                var blade = Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(1f, 0.96f, 0.88f), 0.5f), hub, Vector3.zero, new Vector3(4f, 30f, 0.3f));
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, k * 90f);
                blade.transform.localPosition = blade.transform.localRotation * new Vector3(0f, 15f, 0f);
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(Gfx.Gold, 0.9f, 1f), hub, Vector3.zero, Vector3.one * 4f);
            hub.gameObject.AddComponent<Twirl>().speed = 40f;
        }

        /// A rainbow bridge of light: concentric glowing arcs rising out of the cloud sea.
        static void Rainbow(Transform root, Vector3 at, Vector3 facing)
        {
            var g = new GameObject("Rainbow").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(new Vector3(at.x, -20f, at.z), Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.z).normalized, Vector3.up));
            Color[] cols = { new Color(1f, 0.3f, 0.3f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.95f, 0.3f), new Color(0.3f, 1f, 0.45f), new Color(0.3f, 0.7f, 1f), new Color(0.6f, 0.4f, 1f) };
            for (int k = 0; k < cols.Length; k++)
                Gfx.MeshObj("Band", Gfx.Torus(260f - k * 5f, 2.4f, 96, 6), Gfx.Additive(new Color(cols[k].r, cols[k].g, cols[k].b, 0.55f)), g);
        }
    }

    /// Wingsuit canyon: closer to the walls = faster (proximity flying), lightning flashes inside the storm, and
    /// the stone spires and arches you must thread.
    public class WingsuitCanyon : MonoBehaviour
    {
        public Rider rider; public SpeedFX fx;
        float flash, nextBolt = 2f, toastT; Light bolt; LineRenderer arc;

        /// A jagged bolt of lightning between two points, drawn for a moment.
        public static void Jag(LineRenderer lr, Vector3 a, Vector3 b, float spread)
        {
            int n = 14; lr.positionCount = n;
            Vector3 d = b - a, side = Vector3.Cross(d, Vector3.up).normalized; if (side.sqrMagnitude < 0.1f) side = Vector3.right;
            Vector3 up2 = Vector3.Cross(side, d).normalized;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), k = Mathf.Sin(Mathf.PI * t);
                lr.SetPosition(i, a + d * t + (side * Random.Range(-1f, 1f) + up2 * Random.Range(-1f, 1f)) * spread * k);
            }
        }

        public static LineRenderer NewArc(string name, float width)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>();
            lr.widthMultiplier = width; lr.sharedMaterial = Gfx.Additive(Color.white);
            lr.startColor = new Color(0.85f, 0.9f, 1f, 1f); lr.endColor = new Color(0.6f, 0.7f, 1f, 0.8f);
            lr.enabled = false;
            return lr;
        }

        void Start()
        {
            arc = NewArc("CanyonBolt", 1.6f);
            bolt = new GameObject("CanyonLightning").AddComponent<Light>();
            bolt.type = LightType.Point; bolt.range = 260f; bolt.intensity = 0f; bolt.color = new Color(0.8f, 0.85f, 1f);
            bolt.enabled = false;            // the visible bolt is enough; no extra real-time light on the headset
        }

        /// Called by the rider every flight frame: extra forward acceleration from hugging a wall.
        public float Accel(Vector3 pos)
        {
            if (rider.TrackIndex != 0) return 0f;
            float t = NearestT(pos, out float lateral);
            float hw = World4.CanyonHalfWidth(t);
            float near = Mathf.InverseLerp(hw * 0.45f, hw * 0.9f, Mathf.Abs(lateral));
            if (near > 0.05f)
            {
                fx?.Add(Time.deltaTime * 0.25f * near);
                toastT -= Time.deltaTime;
                if (toastT <= 0f && near > 0.6f) { toastT = 3f; Hud.Toast("PROXIMITY BOOST!", 0.9f); NabzInput.Rumble(0.4f, 0.1f); }
            }
            if (Mathf.Abs(lateral) > hw + 6f) { Hud.Toast("Too close!  The storm throws you back", 1f); return -6f; }
            return near * 11f;
        }

        static float NearestT(Vector3 pos, out float lateral)
        {
            float best = 0f, bd = float.MaxValue;
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f; float d = (World4.CanyonAt(t) - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            Vector3 c = World4.CanyonAt(best), d2 = (World4.CanyonAt(Mathf.Min(1f, best + 0.01f)) - c).normalized;
            Vector3 perp = Vector3.Cross(Vector3.up, new Vector3(d2.x, 0f, d2.z).normalized);
            lateral = Vector3.Dot(pos - c, perp);
            return best;
        }

        void Update()
        {
            bool inCanyon = rider.TrackIndex == 0 && rider.State == Rider.Mode.Fly;
            Rider.Glide = inCanyon;
            if (!inCanyon) { bolt.intensity = 0f; if (arc) arc.enabled = false; return; }
            nextBolt -= Time.deltaTime;
            if (nextBolt <= 0f)
            {
                nextBolt = Random.Range(1.2f, 3f); flash = 1f;
                bolt.transform.position = rider.transform.position + rider.Velocity.normalized * Random.Range(40f, 120f) + new Vector3(Random.Range(-60f, 60f), Random.Range(10f, 40f), 0f);
                Sfx.Play(Sfx.Land, 0.8f, 0.3f);
                Jag(arc, bolt.transform.position + Vector3.up * 90f, bolt.transform.position - Vector3.up * 30f, 14f);
                arc.enabled = true;
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 3f);
            bolt.intensity = 0f;
            arc.enabled = flash > 0.55f;
        }
    }

    /// Rings of the hyperspeed lake flare and swell as you approach, then fade behind you.
    public class RingPulse : MonoBehaviour
    {
        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            float d = Vector3.Dot(transform.position - cam.transform.position, transform.forward);
            float k = Mathf.Clamp01(1f - Mathf.Abs(d) / 90f);
            transform.localScale = Vector3.one * (0.8f + k * k * 0.7f + (d < 0f ? (1f - k) * 0.6f : 0f));
        }
    }

    /// Sky whales: gentle giants of the Cloud Kingdom. Ambient ones swim slow circles far off; the pacing whale
    /// swims just ahead of you on the whale straight, and riding in its slipstream fills the Mach gauge.
    public class SkyWhale : MonoBehaviour
    {
        public static bool Starry;      // World 5: star whales of the Astral Ocean
        Rider rider; int track; float s0, s1; bool pace;
        Vector3 centre; float radius, ph; Transform tail, finL, finR;
        float songT;

        public static SkyWhale Ambient(Transform root, Vector3 centre, float radius, int seed)
        {
            var w = Make(root, 1f + seed * 0.15f); w.centre = centre; w.radius = radius; w.ph = seed * 1.7f;
            return w;
        }

        public static SkyWhale Pace(Rider r, int track, float s0, float s1, Transform root)
        {
            var w = Make(root, 0.9f); w.rider = r; w.track = track; w.s0 = s0; w.s1 = s1; w.pace = true;
            return w;
        }

        static SkyWhale Make(Transform root, float scale)
        {
            var g = new GameObject("SkyWhale"); g.transform.SetParent(root, false); g.transform.localScale = Vector3.one * scale;
            var w = g.AddComponent<SkyWhale>();
            var mdl = Models.Place(g.transform, "sky_whale", 34f, new Vector3(0f, -5f, 0f), 0f, false, 0.5f, Starry ? new Color(0.1f, 0.2f, 0.45f) : (Color?)null);
            if (mdl && Starry) mdl.GetComponentInChildren<Renderer>().sharedMaterial.color = new Color(0.35f, 0.45f, 0.85f);
            if (mdl)
            {   // the sculpted whale; it keeps the gentle swim from the empty tail and fin pivots
                mdl.AddComponent<Sway>();
                w.tail = new GameObject("Tail").transform; w.tail.SetParent(g.transform, false);
                w.finL = new GameObject("FinL").transform; w.finL.SetParent(g.transform, false);
                w.finR = new GameObject("FinR").transform; w.finR.SetParent(g.transform, false);
                return w;
            }
            var skin = Gfx.Solid(new Color(0.42f, 0.55f, 0.85f), 0.6f, 0f, new Color(0.08f, 0.1f, 0.2f));
            var belly = Gfx.Solid(new Color(0.92f, 0.9f, 0.95f), 0.5f);
            Gfx.Prim(PrimitiveType.Sphere, skin, g.transform, Vector3.zero, new Vector3(9f, 8f, 30f));
            Gfx.Prim(PrimitiveType.Sphere, belly, g.transform, new Vector3(0f, -2.2f, 2f), new Vector3(7.5f, 5f, 25f));
            for (int k = 0; k < 8; k++)          // glowing spots along its back
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(k % 2 == 0 ? new Color(0.4f, 0.95f, 1f) : new Color(1f, 0.85f, 0.5f)), g.transform, new Vector3((k % 2 == 0 ? 1f : -1f) * 2.6f, 3.2f, 10f - k * 3f), Vector3.one * 0.7f);
            w.tail = new GameObject("Tail").transform; w.tail.SetParent(g.transform, false); w.tail.localPosition = new Vector3(0f, 0f, -14f);
            Gfx.Prim(PrimitiveType.Sphere, skin, w.tail, new Vector3(0f, 0f, -5f), new Vector3(4f, 3.5f, 12f));
            Gfx.Prim(PrimitiveType.Cube, skin, w.tail, new Vector3(0f, 0f, -11f), new Vector3(14f, 0.6f, 4f));
            w.finL = new GameObject("FinL").transform; w.finL.SetParent(g.transform, false); w.finL.localPosition = new Vector3(-4.5f, -1.5f, 4f);
            Gfx.Prim(PrimitiveType.Cube, skin, w.finL, new Vector3(-4f, 0f, 0f), new Vector3(8f, 0.4f, 3.5f));
            w.finR = new GameObject("FinR").transform; w.finR.SetParent(g.transform, false); w.finR.localPosition = new Vector3(4.5f, -1.5f, 4f);
            Gfx.Prim(PrimitiveType.Cube, skin, w.finR, new Vector3(4f, 0f, 0f), new Vector3(8f, 0.4f, 3.5f));
            return w;
        }

        void Update()
        {
            float t = Time.time;
            tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f + ph) * 14f, 0f, 0f);
            finL.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f + ph) * 18f);
            finR.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(t * 1.1f + ph) * 18f);
            if (!pace)
            {
                float a = t * 0.05f + ph;
                Vector3 p = centre + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(t * 0.3f + ph) * 6f, Mathf.Sin(a) * radius);
                Vector3 f = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, Vector3.up));
                return;
            }
            bool on = rider.TrackIndex == track && rider.State == Rider.Mode.Track && !rider.OnBranch && rider.S > s0 - 40f && rider.S < s1;
            gameObject.SetActive(true);
            var T = rider.Tracks[track];
            float s = on ? Mathf.Min(rider.S + 26f, T.Length - 1f) : s0 - 10f;
            T.Eval(s, out var wp, out var wf, out var wu);
            Vector3 want = wp + wu * 11f;
            transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * (on ? 3f : 1f));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wf, Vector3.up), Time.deltaTime * 2f);
            if (on && rider.S > s0)
            {
                SpeedFX.I?.Add(Time.deltaTime * 0.12f);
                rider.Speed += 4f * Time.deltaTime;
                songT -= Time.deltaTime;
                if (songT <= 0f) { songT = 7f; Sfx.PlayAt(Sfx.Clip("sfx_whale"), transform.position, 1f); Hud.Toast(Starry ? "RIDING WITH THE STAR WHALE!  +MACH" : "DRAFTING THE SKY WHALE!  +MACH", 1.4f); }
            }
        }
    }

    /// Sky medusae: glowing jellyfish of light drifting in the sky. Touch one and it stings; shoot it and it bursts
    /// into a gear piece.
    public class Medusa : MonoBehaviour
    {
        Rider rider; Target tg; bool dead; Vector3 home; float ph; Transform bell; readonly List<Transform> arms = new List<Transform>();
        public static string Label = "SKY MEDUSA", Sting = "A sky medusa stung you!  Shoot them for gear";
        static readonly Gear.Kind[] Drops = { Gear.Kind.Wings, Gear.Kind.Boots, Gear.Kind.Gloves };
        static int dropIx;

        public static Medusa Create(Transform root, Vector3 at, Rider r)
        {
            var g = new GameObject("SkyMedusa"); g.transform.SetParent(root, false); g.transform.position = at;
            var m = g.AddComponent<Medusa>(); m.rider = r; m.home = at; m.ph = Random.value * 6f;
            Color c = Random.value > 0.5f ? new Color(1f, 0.5f, 0.85f) : new Color(0.45f, 0.9f, 1f);
            m.bell = new GameObject("Bell").transform; m.bell.SetParent(g.transform, false);
            var dome = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.9f, 0.45f), new Vector2(0.55f, 0.85f), new Vector2(0f, 1f) }, 14);
            Gfx.MeshObj("Dome", dome, Gfx.Additive(new Color(c.r, c.g, c.b, 0.5f)), m.bell).transform.localScale = new Vector3(2.6f, 2.2f, 2.6f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(c), m.bell, new Vector3(0f, 0.8f, 0f), Vector3.one * 1.1f);
            for (int k = 0; k < 6; k++)
            {
                var arm = new GameObject("Arm").transform; arm.SetParent(g.transform, false);
                float a = k * 60f * Mathf.Deg2Rad; arm.localPosition = new Vector3(Mathf.Cos(a) * 1.4f, 0f, Mathf.Sin(a) * 1.4f);
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(c * 0.8f), arm, new Vector3(0f, -2.5f, 0f), new Vector3(0.12f, 5f, 0.12f));
                m.arms.Add(arm);
            }
            if (Application.isPlaying) m.tg = Targeting.Register(m.bell, 2.6f, 1, Label, d => m.Pop());
            return m;
        }

        void Pop()
        {
            if (dead) return;
            dead = true; Targeting.Killed(tg); Targeting.Impact(transform.position);
            Sfx.PlayAt(Sfx.Clip("sfx_pod"), transform.position, 1f);
            Hud.Pearls += 10;
            if (Gear.I != null) Gear.I.Spawn(transform.position, Drops[dropIx++ % Drops.Length]);
            gameObject.SetActive(false);
        }

        void Update()
        {
            float t = Time.time + ph;
            transform.position = home + Vector3.up * Mathf.Sin(t * 0.8f) * 1.5f;
            bell.localScale = new Vector3(1f + Mathf.Sin(t * 2.2f) * 0.08f, 1f - Mathf.Sin(t * 2.2f) * 0.08f, 1f + Mathf.Sin(t * 2.2f) * 0.08f);
            for (int i = 0; i < arms.Count; i++) arms[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f + i) * 15f, 0f, Mathf.Cos(t * 1.3f + i) * 15f);
            if (!dead && rider != null && (rider.BodyCentre - transform.position).sqrMagnitude < 4f * 4f) { rider.Hurt(Sting); Pop(); }
        }
    }
}

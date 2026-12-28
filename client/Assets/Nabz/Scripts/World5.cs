using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 5, the Abyssal Kingdom: stage "DEEP BLUE". The first realm of the Eternal Matrix.
    /// Ride A: ride a living CURRENT down from a coral temple into a drowned city of domes and spires, round the
    /// double Tide Loops and the corkscrew (lean LEFT for the low kelp current), then SWIM through the city with
    /// a whale overhead: follow the spiral current for speed, A fires a CURRENT SURGE. Ride B: the Crystal Reef,
    /// a kraken guarding the wall, crystal rays and the PRESSURE GATE, then the dive into the ABYSSAL GATE, a
    /// trench of falling light whose floor turns into stars. Ride C: the ASTRAL OCEAN, an ocean suspended in space:
    /// the Eternal Spiral (two loops, corkscrew, crystal ring), the star whale run, and the chase of the ETERNAL
    /// LEVIATHAN round the sunken temple adrift among the planets. Purify it to win the Abyssal Core.
    public static class World5
    {
        public const float ArenaRadius = 150f;
        public static Vector3 ArenaCentre;
        public static readonly float[] Gaps = { 360f, 520f, 70f };
        public static float StreamFrom, StreamTo, WallB, WhaleFrom, WhaleTo;
        public static Vector3 Swim1From, Swim1To, Swim1Side, Swim2From, Swim2To, Swim2Side;
        public static int Realm;          // 0 Kingdom of Tides, 1 Astral Ocean
        static Material tidesSky, astralSky;
        static GameObject tidesRoot, astralRoot;

        static readonly Color Teal = new Color(0.25f, 0.95f, 0.9f), Coral = new Color(1f, 0.45f, 0.55f), Gold = new Color(1f, 0.8f, 0.35f), Violet = new Color(0.7f, 0.45f, 1f);

        public static Vector3 Swim1At(float t) => Vector3.Lerp(Swim1From, Swim1To, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 12f) + Swim1Side * Mathf.Sin(t * Mathf.PI * 2f) * 24f;
        /// The Abyssal Gate: a dive down a trench of falling light; at the bottom the water becomes stars.
        public static Vector3 Swim2At(float t) => Vector3.Lerp(Swim2From, Swim2To, t) - Vector3.up * (Mathf.Sin(Mathf.PI * t) * 46f) + Swim2Side * Mathf.Sin(t * Mathf.PI * 2f) * 20f;

        // ------------------------------------------------------------------ encounters
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd, Gear gear, SpeedFX fx, Transform root)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1]; var C = r.Tracks[2];
            float L = A.Length, LB = B.Length, LC = C.Length;
            // ride A: the drowned city
            pd.OnTrack(A, 60f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, StreamFrom + 30f, 1);
            hz.Add(0, StreamFrom + 60f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Raptor, 0, StreamFrom + 80f, -1);        // a crystal ray glides beside you
            hz.Add(0, StreamTo + 25f, Hazards.Kind.Overhead);
            for (int i = 0; i < A.LoopInfo.Count; i++) pd.OnTrack(A, A.LoopInfo[i].S0 + Mathf.PI * A.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Energy : Pods.Kind.Laser);
            if (A.LoopInfo.Count >= 2) hz.Add(0, A.LoopInfo[1].S0 + 2f * Mathf.PI * A.LoopInfo[1].R + 14f, Hazards.Kind.Blade);
            cr.Spawn(Creatures.Kind.Fang, 0, L * 0.7f, 1);
            hz.Add(0, L * 0.76f, Hazards.Kind.Geyser, -1);                    // a bubble geyser
            cr.Spawn(Creatures.Kind.Razor, 0, L * 0.82f, 1);                  // a kraken arm reaches out of a dome
            pd.OnTrack(A, L * 0.88f, -2.2f, 3.2f, Pods.Kind.Ancient);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.95f, 1);                 // rays escort you into the swim
            // ride B: the Crystal Reef
            hz.Add(1, 45f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Titan, 1, 140f, 1);                       // a coral guardian strides the reef
            cr.Spawn(Creatures.Kind.Razor, 1, 190f, -1);
            hz.Add(1, 220f, Hazards.Kind.Pillar, 1);
            cr.Spawn(Creatures.Kind.Basilisk, 1, 260f, -1);                  // a deep serpent in the reef wall
            hz.Add(1, 300f, Hazards.Kind.FallingBlock, -1);
            pd.OnTrack(B, WallB - 30f, 0f, 2.6f, Pods.Kind.Speed);
            cr.Spawn(Creatures.Kind.Raptor, 1, LB * 0.93f, -1);
            // ride C: the Astral Ocean
            hz.Add(2, 50f, Hazards.Kind.Barrier);
            for (int i = 0; i < C.LoopInfo.Count; i++) pd.OnTrack(C, C.LoopInfo[i].S0 + Mathf.PI * C.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Skin : Pods.Kind.Energy);
            cr.Spawn(Creatures.Kind.Raptor, 2, WhaleFrom - 30f, 1);
            hz.Add(2, WhaleFrom + 60f, Hazards.Kind.Pillar, -1);
            cr.Spawn(Creatures.Kind.Basilisk, 2, WhaleFrom + 120f, 1);
            hz.Add(2, WhaleTo - 30f, Hazards.Kind.Gap);
            cr.Spawn(Creatures.Kind.Fang, 2, LC - 70f, -1);
            pd.OnTrack(C, LC - 40f, 2.2f, 3.2f, Pods.Kind.Ancient);
            // gear: the kelp current, beside the swim currents, the reef, the star whale run
            if (A.Forks.Count > 0)
            {
                var lo = A.Forks[0].P;
                gear.OnTrack(lo, lo.Length * 0.4f, 0f, 2.4f, Gear.Kind.Wings);
                gear.OnTrack(lo, lo.Length * 0.7f, 0f, 2.4f, Gear.Kind.Heart);
            }
            for (int k = 0; k < 3; k++) gear.Spawn(Swim1At(0.25f + k * 0.25f) + Swim1Side * 9f, Gear.Kind.Wings);
            gear.OnTrack(B, 170f, 2.2f, 2.4f, Gear.Kind.Gloves);
            for (int k = 0; k < 2; k++) gear.Spawn(Swim2At(0.35f + k * 0.3f) - Swim2Side * 8f, Gear.Kind.Boots);
            gear.OnTrack(C, WhaleFrom + 90f, -2.2f, 2.4f, Gear.Kind.Boots);
            gear.OnTrack(C, WhaleFrom + 170f, 0f, 3.4f, Gear.Kind.Gloves);
            Creatures.OnKilled = (pos, kind) => { if (kind == Creatures.Kind.Raptor && Gear.I != null) Gear.I.Spawn(pos + Vector3.up, Gear.Kind.Gloves); };
            // lantern jellies to shoot for gear, the pressure gate, the star whale, the astral speed run
            for (int k = 0; k < 6; k++) Medusa.Create(root, Swim1At(0.12f + k * 0.15f) + Swim1Side * (k % 2 == 0 ? 12f : -12f) + Vector3.up * ((k % 3) * 5f - 4f), r);
            for (int k = 0; k < 5; k++) Medusa.Create(root, Swim2At(0.15f + k * 0.17f) + Swim2Side * (k % 2 == 0 ? -11f : 11f), r);
            fx.Wall(root, 1, WallB);
            fx.Hyper(2, WhaleFrom, WhaleTo);
            SkyWhale.Pace(r, 2, WhaleFrom, WhaleTo, root);
            var sw = new GameObject("AbyssSwim").AddComponent<AbyssSwim>();
            sw.rider = r; sw.fx = fx;
            Rider.FlightAccel = sw.Accel;
        }

        // ------------------------------------------------------------------ the rides
        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            tidesRoot = new GameObject("KingdomOfTides"); tidesRoot.transform.SetParent(root, false);
            astralRoot = new GameObject("AstralOcean"); astralRoot.transform.SetParent(root, false);
            var tr = tidesRoot.transform; var ar2 = astralRoot.transform;

            // ================= RIDE A: DEEP BLUE =================
            var a = new TrackBuilder(new Vector3(0f, 90f, 0f), Vector3.forward);
            a.Run(25f)                                   // 1 the coral temple balcony
             .Boost(25f, 14f)
             .Drop(70f, 45f, 6f, 6f)                     // 2 dive into the drowned city
             .Turn(-80f, 50f, 40f, 0f)                   // 3 weave between the domes (LEFT: the kelp current)
             .Turn(90f, 50f, 40f, 0f)
             .Run(40f, 0f)
             .Loop(24f, 12f)                             // 4 THE TIDE LOOPS
             .Run(20f, 0f)
             .Loop(20f, 10f)
             .Roll(36f, 1f)                              //   and the corkscrew
             .Hill(50f, 15f)
             .Turn(-70f, 60f, 40f, 10f)                  // 5 rising past the palace
             .Run(80f, 20f)
             .Run(50f, 36f);                             // 6 launch into the SWIM
            var A = a.Build(true);
            StreamFrom = 25f + 25f + 70f + 8f;
            StreamTo = 25f + 25f + 70f + 50f * Mathf.Deg2Rad * (80f + 90f) - 10f;
            var low = A.Parallel(StreamFrom, StreamTo, -13f, -7f);
            A.Forks.Add((low, StreamFrom, StreamTo, -1, "KELP CURRENT!  The hidden way"));

            // ================= RIDE B: THE CRYSTAL REEF =================
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized, side = Vector3.Cross(Vector3.up, flat);
            Vector3 landB = launch + flat * Gaps[0] - Vector3.up * 30f + side * 30f;
            Swim1From = launch; Swim1To = landB; Swim1Side = side;
            var b = new TrackBuilder(landB, flat);
            b.Run(36f)                                   // 7 land on the reef current
             .Drop(60f, 40f, 2f, 999f)
             .Turn(100f, 40f, 70f, 0f)                   // 8 wall-run along the crystal reef
             .Run(120f, 2f)                              // 9 past the kraken
             .Turn(-90f, 50f, 45f, -10f)
             .Boost(30f, 22f)                            // 10 burst the PRESSURE GATE
             .Run(40f, 0f)
             .Run(50f, 30f);                             // 11 dive into the ABYSSAL GATE
            var B = b.Build(true);
            WallB = B.Length - 50f - 20f;

            // ================= RIDE C: THE ASTRAL OCEAN =================
            B.Eval(B.Length, out var launch2, out var lf2, out _);
            Vector3 flat2 = new Vector3(lf2.x, 0f, lf2.z).normalized, side2 = Vector3.Cross(Vector3.up, flat2);
            Vector3 landC = launch2 + flat2 * Gaps[1] - Vector3.up * 20f - side2 * 30f;
            Swim2From = launch2; Swim2To = landC; Swim2Side = side2;
            var c = new TrackBuilder(landC, flat2);
            c.Run(36f)                                   // 12 surface into the stars
             .Drop(50f, 30f, 2f, 999f)
             .Loop(30f, 12f)                             // 13 THE ETERNAL SPIRAL: two giant loops...
             .Run(20f, 0f)
             .Loop(24f, 10f)
             .Roll(40f, 1f)                              //     ...a corkscrew...
             .Run(60f, 0f)                               //     ...and the crystal ring
             .Turn(120f, 60f, 50f, 0f)
             .Run(220f, 4f)                              // 14 ride with the STAR WHALE
             .Turn(-80f, 60f, 45f, 10f)
             .Run(34f, 16f);                             // 15 leap to the sunken temple: the chase
            var C = c.Build(false);
            C.GapJump = true;
            WhaleFrom = 36f + 50f + 2f * Mathf.PI * 30f + 20f + 2f * Mathf.PI * 24f + 40f + 60f + 60f * Mathf.Deg2Rad * 120f; WhaleTo = WhaleFrom + 220f;

            // ================= THE CHASE CIRCUIT =================
            C.Eval(C.Length, out var cEnd, out var cf, out _);
            Vector3 cfl = new Vector3(cf.x, 0f, cf.z).normalized;
            Vector3 arenaStart = cEnd + cfl * Gaps[2] + Vector3.up * 6f;
            var arb = new TrackBuilder(arenaStart, cfl);
            arb.Turn(360f, ArenaRadius, 22f, 0f);
            var D = arb.Build(false);
            D.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, cfl) * ArenaRadius;

            TrackMesh.Build(low, tr, "KelpCurrent");
            TrackMesh.Build(A, tr, "DeepBlue_A");
            TrackMesh.Build(B, tr, "CrystalReef_B");
            TrackMesh.Build(C, ar2, "AstralOcean_C");
            TrackMesh.Build(D, ar2, "LeviathanRun");

            // ---------- shards, cores, drones, rings ----------
            pk.PearlRun(A, 6f, StreamFrom, 0, 3f);
            pk.PearlRun(low, 10f, low.Length - 10f, 1, 2.2f);
            pk.PearlRun(A, StreamTo + 10f, A.Length * 0.9f, 2, 3f);
            pk.StarCore(low.PosAt(low.Length * 0.5f) + Vector3.up * 2.4f);
            pk.PearlRun(B, 10f, WallB - 10f, 1, 2.6f);
            pk.StarCore(B.PosAt(180f) + Vector3.up * 2.5f);
            pk.PearlRun(C, 10f, C.Length - 20f, 0, 3f);
            pk.StarCore(C.PosAt(WhaleFrom + 110f) + Vector3.up * 2.6f);
            foreach (var T in new[] { A, B, C })
                for (float s = 140f; s < T.Length - 90f; s += 95f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 12; g++) { float t = g / 13f; Vector3 gp = Swim1At(t), nx = Swim1At(t + 0.01f); pk.Gate(gp, nx - gp, 7.5f); if (g % 3 == 0) pk.PearlArc(gp, nx - gp); }
            pk.Gate(B.PosAt(B.Length - 8f), Vector3.Slerp(lf2, flat2, 0.5f), 6.5f);
            for (int g = 1; g <= 12; g++) { float t = g / 13f; Vector3 gp = Swim2At(t), nx = Swim2At(t + 0.01f); pk.Gate(gp, nx - gp, 7.5f); if (g % 3 == 1) pk.PearlArc(gp, nx - gp); }

            // ---------- the Kingdom of Tides ----------
            SeaFloor(tr);
            Surface(tr);
            DrownedCity(tr, A, launch, landB);
            CurrentRibbon(tr, Swim1At, 120, Teal);
            CoralTemple(tr, new Vector3(0f, 0f, -14f));
            Reef(tr, B);
            Kraken(tr, B.PosAt(250f) + Vector3.Cross(Vector3.up, new Vector3(B.Fwd[250].x, 0f, B.Fwd[250].z).normalized) * 70f - Vector3.up * 40f);
            AbyssalGate(tr, ar2);
            CurrentRibbon(tr, q => Swim2At(q * 0.5f), 60, new Color(0.5f, 0.75f, 1f));
            CurrentRibbon(ar2, q => Swim2At(0.5f + q * 0.5f), 60, Violet);
            for (int k = 0; k < 3; k++) SkyWhale.Ambient(tr, landB + new Vector3(Mathf.Cos(k * 2.1f) * 220f, 70f + k * 20f, Mathf.Sin(k * 2.1f) * 220f), 160f + k * 40f, k);
            FishSchools(tr, new[] { A.PosAt(A.Length * 0.3f), A.PosAt(A.Length * 0.6f), Swim1At(0.5f), B.PosAt(120f), B.PosAt(260f) });
            LightShafts(tr, A, B);

            // ---------- the Astral Ocean ----------
            AstralScenery(ar2, C, landC);
            CrystalRing(ar2, C.PosAt(36f + 50f + 2f * Mathf.PI * 30f + 20f + 2f * Mathf.PI * 24f + 40f + 30f) + Vector3.up * 3f, C.Fwd[Mathf.Min(C.Fwd.Count - 1, (int)(36f + 50f + 2f * Mathf.PI * 30f + 20f + 2f * Mathf.PI * 24f + 40f + 30f))]);
            SunkenTemple(ar2, ArenaCentre);
            World1.SkyCrown(ar2, cEnd, cf);
            crownPos = cEnd;
            ApplyRealm(0);
            return new[] { A, B, C, D };
        }

        // ------------------------------------------------------------------ realms: sky, fog, light
        static Light sun;

        public static void Sky(Transform root)
        {
            tidesSky = Pano("NabzDeep", new Color(0.35f, 0.45f, 0.55f), 0.8f) ?? Procedural(new Color(0.1f, 0.35f, 0.55f), 0.6f);
            astralSky = Pano("NabzAstral", new Color(0.5f, 0.5f, 0.52f), 1.1f) ?? Procedural(new Color(0.2f, 0.15f, 0.45f), 0.4f);
            sun = new GameObject("SeaLight").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.None;
            RenderSettings.sun = sun;
            ApplyRealm(0);
        }

        static Material Pano(string res, Color tint, float exposure)
        {
            var pano = Resources.Load<Texture2D>(res);
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano == null || sh == null) return null;
            var m = new Material(sh);
            m.SetTexture("_MainTex", pano); m.SetFloat("_Mapping", 1f); m.SetFloat("_ImageType", 0f);
            m.SetFloat("_Exposure", exposure); m.SetColor("_Tint", tint);
            return m;
        }

        static Material Procedural(Color tint, float exposure)
        {
            var m = new Material(Shader.Find("Skybox/Procedural"));
            m.SetColor("_SkyTint", tint); m.SetColor("_GroundColor", tint * 0.5f); m.SetFloat("_Exposure", exposure); m.SetFloat("_SunSize", 0.01f);
            return m;
        }

        /// Switch the whole look of the world: 0 the deep sea (dense blue haze, light from the surface),
        /// 1 the Astral Ocean (clear starry space, violet ambient). Both realms stay built; the one you leave is hidden.
        public static void ApplyRealm(int realm)
        {
            Realm = realm;
            RenderSettings.skybox = realm == 0 ? tidesSky : astralSky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            if (realm == 0)
            {
                RenderSettings.ambientSkyColor = new Color(0.35f, 0.6f, 0.75f);
                RenderSettings.ambientEquatorColor = new Color(0.15f, 0.4f, 0.55f);
                RenderSettings.ambientGroundColor = new Color(0.08f, 0.2f, 0.3f);
                RenderSettings.fogColor = new Color(0.05f, 0.26f, 0.38f);
                RenderSettings.fogStartDistance = 40f; RenderSettings.fogEndDistance = 520f;
                if (sun) { sun.color = new Color(0.65f, 0.9f, 1f); sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(70f, 30f, 0f); }
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.5f, 0.45f, 0.8f);
                RenderSettings.ambientEquatorColor = new Color(0.35f, 0.3f, 0.6f);
                RenderSettings.ambientGroundColor = new Color(0.15f, 0.15f, 0.35f);
                RenderSettings.fogColor = new Color(0.12f, 0.1f, 0.25f);
                RenderSettings.fogStartDistance = 400f; RenderSettings.fogEndDistance = 2600f;
                if (sun) { sun.color = new Color(0.9f, 0.88f, 1f); sun.intensity = 1.25f; sun.transform.rotation = Quaternion.Euler(30f, 200f, 0f); }
            }
            if (tidesRoot) tidesRoot.SetActive(realm == 0);
            if (astralRoot) astralRoot.SetActive(realm == 1 || !Application.isPlaying);
        }

        // ------------------------------------------------------------------ the Kingdom of Tides
        static void SeaFloor(Transform root)
        {
            var floor = Gfx.Prim(PrimitiveType.Plane, Gfx.Textured("Tex/seasand", new Color(0.55f, 0.7f, 0.75f), 50f), root, new Vector3(0f, -2f, 300f), new Vector3(400f, 1f, 400f));
            floor.name = "SeaFloor";
            var rnd = new System.Random(15);
            var rock = Gfx.Textured("Tex/coralstone", new Color(0.6f, 0.65f, 0.75f), 2f);
            for (int i = 0; i < 60; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 60f + (float)rnd.NextDouble() * 900f;
                var p = new Vector3(Mathf.Cos(ang) * d, -2f, Mathf.Sin(ang) * d + 300f);
                float w = 10f + (float)rnd.NextDouble() * 40f;
                Gfx.Prim(PrimitiveType.Sphere, rock, root, p, new Vector3(w, w * 0.6f, w * 0.8f));
                if (i % 2 == 0) Scenery.TreeCard(root, p + Vector3.up * w * 0.25f, 10f + (float)rnd.NextDouble() * 14f, i % 4 == 0 ? "Trees/coral" : "Trees/kelp", rnd);
            }
        }

        /// The ocean surface far overhead: a sheet of moving light.
        static void Surface(Transform root)
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.6f + Mathf.PerlinNoise(x * 0.23f + 5f, y * 0.23f) * 0.4f;
                float k = Mathf.Pow(1f - Mathf.Abs(n - 0.5f) * 2f, 6f);
                tex.SetPixel(x, y, new Color(0.7f, 0.95f, 1f, k));
            }
            tex.Apply(true);
            var m = Gfx.Additive(new Color(0.7f, 0.95f, 1f, 0.6f)); m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(30f, 30f)); m.SetFloat("_Cull", 0f);
            var q = Gfx.Prim(PrimitiveType.Plane, m, root, new Vector3(0f, 280f, 300f), new Vector3(400f, 1f, 400f));
            q.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            q.name = "OceanSurface";
            q.AddComponent<Ripple>();
        }

        static void CoralTemple(Transform root, Vector3 at)
        {
            var g = new GameObject("CoralTemple").transform; g.SetParent(root, false); g.position = at;
            if (Models.Place(g, "coral_palace", 110f, Vector3.zero, 180f, false, 0.5f, new Color(0.15f, 0.2f, 0.25f)) == null)
            {
                var stone = Gfx.Textured("Tex/coralstone", Color.white, 2f);
                Gfx.Prim(PrimitiveType.Cylinder, stone, g, new Vector3(0f, 44f, 0f), new Vector3(30f, 44f, 30f));
            }
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Textured("Tex/coralstone", Color.white, 2f), g, new Vector3(0f, 44f, 14f), new Vector3(24f, 44f, 24f));
        }

        /// The drowned city: palaces, domes with glowing windows, spires, arches and glowing rivers of light.
        static void DrownedCity(Transform root, TrackPath A, Vector3 swimFrom, Vector3 swimTo)
        {
            var g = new GameObject("DrownedCity").transform; g.SetParent(root, false);
            var stone = Gfx.Textured("Tex/coralstone", new Color(0.85f, 0.85f, 0.9f), 2f);
            var gold = Gfx.Solid(Gold, 0.9f, 1f, Gold * 0.25f);
            var dome = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.95f, 0.4f), new Vector2(0.6f, 0.8f), new Vector2(0f, 1f) }, 12);
            var spire = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.3f, 0.6f), new Vector2(0f, 1f) }, 8);
            var rnd = new System.Random(5);
            var spots = new List<Vector3>();
            for (float s = 60f; s < A.Length; s += 70f) { A.Eval(s, out var p, out var f, out _); Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized); spots.Add(new Vector3(p.x, 0f, p.z) + r * 45f); spots.Add(new Vector3(p.x, 0f, p.z) - r * 50f); }
            for (int k = 0; k < 8; k++) { Vector3 q = Vector3.Lerp(swimFrom, swimTo, (k + 0.5f) / 8f); q.y = 0f; spots.Add(q + Swim1Side * (k % 2 == 0 ? 60f : -60f)); }
            int n = 0;
            foreach (var at in spots)
            {
                n++;
                if (n % 4 == 0 && Models.Place(g, "coral_palace", 80f + (float)rnd.NextDouble() * 40f, at, (float)rnd.NextDouble() * 360f, false, 0.5f, new Color(0.12f, 0.18f, 0.22f)) != null) continue;
                float h = 20f + (float)rnd.NextDouble() * 40f, w = 10f + (float)rnd.NextDouble() * 10f;
                Gfx.Prim(PrimitiveType.Cylinder, stone, g, at + Vector3.up * h * 0.5f, new Vector3(w, h * 0.5f, w));
                var d = Gfx.MeshObj("Dome", dome, n % 3 == 0 ? gold : Gfx.Solid(new Color(0.3f, 0.65f, 0.7f), 0.8f, 0.4f, new Color(0.05f, 0.2f, 0.22f)), g);
                d.transform.position = at + Vector3.up * h; d.transform.localScale = new Vector3(w * 0.55f, w * 0.6f, w * 0.55f);
                var sp = Gfx.MeshObj("Spire", spire, gold, g); sp.transform.position = at + Vector3.up * (h + w * 0.55f); sp.transform.localScale = new Vector3(1.2f, 9f, 1.2f);
                for (int wi = 0; wi < 4; wi++)        // glowing windows
                {
                    float a = wi * 90f * Mathf.Deg2Rad + n;
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(n % 2 == 0 ? Gold * 0.8f : Teal * 0.7f), g, at + new Vector3(Mathf.Cos(a) * w * 0.51f, h * 0.6f, Mathf.Sin(a) * w * 0.51f), new Vector3(1.6f, 3f, 1.6f));
                }
                if (n % 3 == 1) Scenery.TreeCard(g, at + new Vector3(w * 0.6f, 0f, 0f), 12f, "Trees/coral", rnd);
            }
            // glowing rivers of light winding along the floor of the city
            for (int k = 0; k < 3; k++)
            {
                var river = new List<Vector3>();
                for (int i = 0; i <= 40; i++) { float t = i / 40f; Vector3 q = Vector3.Lerp(A.PosAt(A.Length * 0.15f), swimTo, t); river.Add(new Vector3(q.x + Mathf.Sin(t * 9f + k * 2f) * 50f + (k - 1) * 70f, 0.4f, q.z)); }
                var lr = new GameObject("RiverOfLight").AddComponent<LineRenderer>(); lr.transform.SetParent(g, false);
                lr.positionCount = river.Count; lr.SetPositions(river.ToArray()); lr.widthMultiplier = 5f;
                lr.sharedMaterial = Gfx.Additive(Color.white); lr.startColor = new Color(Teal.r, Teal.g, Teal.b, 0.8f); lr.endColor = new Color(Violet.r, Violet.g, Violet.b, 0.8f);
                lr.alignment = LineAlignment.TransformZ; lr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        /// A spiral ribbon of current twisting round a swim line: swim inside it to go faster.
        static void CurrentRibbon(Transform root, System.Func<float, Vector3> at, int samples, Color col)
        {
            var mesh = new Mesh { name = "CurrentRibbon" };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 p = at(t), f = (at(Mathf.Min(1f, t + 0.005f)) - at(Mathf.Max(0f, t - 0.005f))).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r);
                float ang = t * 40f;
                Vector3 radial = r * Mathf.Cos(ang) + u * Mathf.Sin(ang), width = (r * -Mathf.Sin(ang) + u * Mathf.Cos(ang)) * 1.6f;
                v.Add(p + radial * 6f - width); v.Add(p + radial * 6f + width);
                uv.Add(new Vector2(0f, t * 20f)); uv.Add(new Vector2(1f, t * 20f));
                if (i < samples) { int b = i * 2; tri.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
            }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            var m = Gfx.Additive(new Color(col.r, col.g, col.b, 0.45f)); m.SetFloat("_Cull", 0f);
            Gfx.MeshObj("CurrentRibbon", mesh, m, root);
        }

        static void Reef(Transform root, TrackPath B)
        {
            var g = new GameObject("CrystalReef").transform; g.SetParent(root, false);
            var rock = Gfx.Textured("Tex/coralstone", new Color(0.75f, 0.7f, 0.8f), 3f);
            var rnd = new System.Random(27);
            Color[] crys = { Teal, Violet, Coral, new Color(0.5f, 0.8f, 1f) };
            for (float s = 30f; s < B.Length - 40f; s += 14f)
            {
                B.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 at = p + r * sd * (16f + (float)rnd.NextDouble() * 8f) - Vector3.up * 6f;
                    Gfx.Prim(PrimitiveType.Sphere, rock, g, at, new Vector3(12f, 9f + (float)rnd.NextDouble() * 10f, 14f));
                    var cr = new GameObject("ReefCrystal"); cr.transform.SetParent(g, false);
                    cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    var c = crys[rnd.Next(crys.Length)];
                    cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(c, 0.95f, 0f, c * 1.7f);
                    cr.transform.position = at + Vector3.up * 6f; cr.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 40f - 20f, (float)rnd.NextDouble() * 360f, sd * 20f);
                    cr.transform.localScale = new Vector3(1.4f, 4f + (float)rnd.NextDouble() * 4f, 1.4f);
                    if (rnd.NextDouble() > 0.5) Scenery.TreeCard(g, at + Vector3.up * 3f, 7f + (float)rnd.NextDouble() * 6f, rnd.NextDouble() > 0.5 ? "Trees/coral" : "Trees/kelp", rnd);
                }
            }
        }

        static void Kraken(Transform root, Vector3 at)
        {
            var g = new GameObject("DeepKraken").transform; g.SetParent(root, false); g.position = at;
            var mdl = Models.Place(g, "deep_kraken", 90f, Vector3.zero, 200f, false, 0.5f, new Color(0.1f, 0.15f, 0.3f));
            if (mdl) mdl.AddComponent<Sway>();
            else Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(new Color(0.15f, 0.12f, 0.35f), 0.6f), g, Vector3.up * 30f, new Vector3(40f, 50f, 40f));
        }

        /// The Abyssal Gate: a ring of ancient stone round a trench, with columns of falling light pouring down into
        /// it; in the Astral Ocean the same columns pour up out of a ring of stars, so the dive joins the two realms.
        static void AbyssalGate(Transform tides, Transform astral)
        {
            Vector3 mid = Swim2At(0.5f);
            var stone = Gfx.Textured("Tex/coralstone", new Color(0.7f, 0.75f, 0.85f), 2f);
            foreach (var parent in new[] { tides, astral })
            {
                bool deep = parent == tides;
                var g = new GameObject(deep ? "AbyssalGate" : "StarGate").transform; g.SetParent(parent, false); g.position = mid;
                Gfx.MeshObj("GateRing", Gfx.Torus(40f, 3f, 64, 10), deep ? stone : Gfx.Solid(new Color(0.85f, 0.88f, 1f), 0.95f, 1f, new Color(0.3f, 0.3f, 0.6f)), g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Gfx.MeshObj("GateGlow", Gfx.Torus(37f, 0.6f, 64, 6), Gfx.Glow(deep ? Teal : Violet), g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int k = 0; k < 10; k++)
                {
                    float a = k * 36f * Mathf.Deg2Rad;
                    var col = Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(deep ? new Color(0.55f, 0.9f, 1f, 0.35f) : new Color(0.75f, 0.6f, 1f, 0.35f)), g, new Vector3(Mathf.Cos(a) * 30f, deep ? 60f : -60f, Mathf.Sin(a) * 30f), new Vector3(7f, 120f, 1f));
                    col.transform.localRotation = Quaternion.Euler(0f, -k * 36f + 90f, 0f);
                    col.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cull", 0f);
                }
                g.gameObject.AddComponent<Spin>().speed = deep ? 6f : -6f;
            }
            var trench = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.02f, 0.05f, 0.12f), 0.3f), tides, new Vector3(mid.x, -60f, mid.z), new Vector3(90f, 55f, 90f));
            trench.name = "Trench";
        }

        static void FishSchools(Transform root, Vector3[] centres)
        {
            foreach (var c in centres)
            {
                var go = new GameObject("FishSchool"); go.transform.SetParent(root, false); go.transform.position = c + Vector3.up * 10f;
                var ps = go.AddComponent<ParticleSystem>();
                var m = ps.main; m.startLifetime = 8f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); m.maxParticles = 160; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.2f), new Color(0.4f, 0.95f, 1f));
                var em = ps.emission; em.rateOverTime = 20f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 14f; sh.radiusThickness = 0.2f;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0.6f); vel.y = new ParticleSystem.MinMaxCurve(0f);
                vel.x = new ParticleSystem.MinMaxCurve(0f); vel.z = new ParticleSystem.MinMaxCurve(0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
                var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = 0.4f; pr.lengthScale = 2f;
                pr.sharedMaterial = Gfx.Additive(Color.white);
            }
        }

        /// Turquoise light shafts slanting down from the surface, gently swaying.
        static void LightShafts(Transform root, TrackPath A, TrackPath B)
        {
            var g = new GameObject("LightShafts").transform; g.SetParent(root, false);
            var m = Gfx.Additive(new Color(0.5f, 0.9f, 1f, 0.06f)); m.SetFloat("_Cull", 0f);
            var rnd = new System.Random(8);
            foreach (var T in new[] { A, B })
                for (float s = 30f; s < T.Length; s += 110f)
                {
                    T.Eval(s, out var p, out _, out _);
                    var q = Gfx.Prim(PrimitiveType.Quad, m, g, new Vector3(p.x + (float)rnd.NextDouble() * 60f - 30f, 160f, p.z + (float)rnd.NextDouble() * 60f - 30f), new Vector3(14f + (float)rnd.NextDouble() * 10f, 300f, 1f));
                    q.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 12f);
                    q.AddComponent<ShaftSway>();
                }
        }

        // ------------------------------------------------------------------ the Astral Ocean
        static void AstralScenery(Transform root, TrackPath C, Vector3 landC)
        {
            Vector3 mid = C.PosAt(C.Length * 0.5f);
            // a transparent ocean of stars below, with planets glowing beneath it
            var sea = Gfx.Prim(PrimitiveType.Plane, Gfx.Additive(new Color(0.25f, 0.45f, 0.9f, 0.18f)), root, new Vector3(mid.x, mid.y - 70f, mid.z), new Vector3(400f, 1f, 400f));
            sea.name = "StarSea"; sea.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cull", 0f);
            (Vector3 o, float r, Color c, bool ring)[] planets = {
                (new Vector3(-300f, -420f, 400f), 260f, new Color(0.35f, 0.55f, 1f), true),
                (new Vector3(500f, -250f, 900f), 150f, new Color(1f, 0.55f, 0.4f), false),
                (new Vector3(-700f, 300f, 1400f), 220f, new Color(0.7f, 0.45f, 1f), true),
                (new Vector3(900f, 500f, 300f), 90f, new Color(0.5f, 1f, 0.85f), false) };
            foreach (var pl in planets)
            {
                var g = Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(pl.c, 0.6f, 0f, pl.c * 0.5f), root, mid + pl.o, Vector3.one * pl.r);
                g.name = "Planet"; g.AddComponent<Spin>().speed = 3f;
                if (pl.ring) Gfx.MeshObj("PlanetRing", Gfx.Torus(pl.r * 0.85f, pl.r * 0.04f, 96, 6), Gfx.Additive(new Color(pl.c.r, pl.c.g, pl.c.b, 0.45f)), root).transform.SetPositionAndRotation(mid + pl.o, Quaternion.Euler(70f, 20f, 10f));
            }
            // floating islands with waterfalls of stars, and a white-gold celestial palace
            var rnd = new System.Random(44);
            var rock = Gfx.Solid(new Color(0.45f, 0.42f, 0.7f), 0.4f, 0f, new Color(0.18f, 0.14f, 0.35f));
            var under = Gfx.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.5f, -0.7f), new Vector2(0.9f, -0.2f), new Vector2(1f, 0f) }, 9);
            for (int k = 0; k < 10; k++)
            {
                float ang = k * 36f * Mathf.Deg2Rad, d = 160f + (k % 3) * 90f;
                Vector3 at = mid + new Vector3(Mathf.Cos(ang) * d, -20f + (k % 4) * 25f, Mathf.Sin(ang) * d);
                var isle = new GameObject("StarIsle").transform; isle.SetParent(root, false); isle.position = at;
                float r = 16f + (k % 3) * 8f;
                Gfx.MeshObj("Rock", under, rock, isle).transform.localScale = new Vector3(r, r, r);
                Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.35f, 0.7f, 0.5f), 0.4f), isle, new Vector3(0f, 0.3f, 0f), new Vector3(r * 2f, 0.6f, r * 2f));
                for (int t = 0; t < 3; t++) Scenery.TreeCard(isle, new Vector3((float)rnd.NextDouble() * r - r * 0.5f, 0.5f, (float)rnd.NextDouble() * r - r * 0.5f), 7f, "Trees/coral", rnd);
                var fall = Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(0.7f, 0.75f, 1f, 0.35f)), isle, new Vector3(r * 0.9f, -r * 1.5f, 0f), new Vector3(5f, r * 3f, 1f));
                fall.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); fall.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cull", 0f);
                isle.gameObject.AddComponent<Bob>().amp = 1.5f;
                if (k == 4) Models.Place(isle, "cloud_palace", 90f, new Vector3(0f, 0f, 0f), 30f, false, 0.6f, new Color(0.35f, 0.33f, 0.4f));
            }
            // star motes drifting everywhere
            var motes = new GameObject("StarMotes"); motes.transform.SetParent(root, false); motes.transform.position = mid;
            var ps = motes.AddComponent<ParticleSystem>();
            var pm = ps.main; pm.startLifetime = 12f; pm.startSpeed = 0.5f; pm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.8f); pm.maxParticles = 600; pm.prewarm = true;
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.9f, 1f), new Color(1f, 0.7f, 0.95f));
            var pe = ps.emission; pe.rateOverTime = 50f;
            var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(700f, 200f, 700f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
            for (int k = 0; k < 3; k++) SkyWhale.Ambient(root, mid + new Vector3(Mathf.Cos(k * 2f) * 260f, 30f + k * 25f, Mathf.Sin(k * 2f) * 260f), 200f + k * 50f, k + 3);
        }

        /// The crystal ring of the Eternal Spiral: a colossal ring of light and crystal you ride straight through.
        static void CrystalRing(Transform root, Vector3 at, Vector3 dir)
        {
            var g = new GameObject("CrystalRing").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(at, Quaternion.LookRotation(dir.normalized, Vector3.up));
            Gfx.MeshObj("Ring", Gfx.Torus(22f, 1.6f, 96, 10), Gfx.Solid(new Color(0.85f, 0.9f, 1f), 0.95f, 1f, new Color(0.3f, 0.35f, 0.6f)), g);
            Gfx.MeshObj("Glow", Gfx.Torus(20f, 0.4f, 96, 6), Gfx.Glow(Teal), g);
            for (int i = 0; i < 14; i++)
            {
                float a = i * (360f / 14f) * Mathf.Deg2Rad;
                var cr = new GameObject("RingCrystal"); cr.transform.SetParent(g, false);
                cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                var c = i % 2 == 0 ? Violet : Teal;
                cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(c, 0.95f, 0f, c * 1.8f);
                cr.transform.localPosition = new Vector3(Mathf.Cos(a) * 22f, Mathf.Sin(a) * 22f, 0f);
                cr.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f); cr.transform.localScale = Vector3.one * 3.5f;
            }
            g.gameObject.AddComponent<Twirl>().speed = 10f;
        }

        /// The sunken temple dragged into space: the heart of the chase, ringed by broken columns.
        static void SunkenTemple(Transform root, Vector3 centre)
        {
            var g = new GameObject("SunkenTemple").transform; g.SetParent(root, false); g.position = centre + Vector3.down * 30f;
            if (Models.Place(g, "coral_palace", 140f, Vector3.zero, 0f, false, 0.5f, new Color(0.2f, 0.18f, 0.3f)) == null)
                Gfx.Prim(PrimitiveType.Cylinder, Gfx.Textured("Tex/coralstone", Color.white, 2f), g, new Vector3(0f, 30f, 0f), new Vector3(50f, 30f, 50f));
            var stone = Gfx.Textured("Tex/coralstone", new Color(0.8f, 0.8f, 0.9f), 1f);
            for (int k = 0; k < 16; k++)
            {
                float a = k * 22.5f * Mathf.Deg2Rad;
                var col = Gfx.Prim(PrimitiveType.Cylinder, stone, g, new Vector3(Mathf.Cos(a) * 95f, 20f + (k % 3) * 6f, Mathf.Sin(a) * 95f), new Vector3(5f, 22f - (k % 4) * 4f, 5f));
                col.transform.localRotation = Quaternion.Euler((k % 5) * 6f - 12f, 0f, (k % 3) * 8f - 8f);
            }
            Gfx.MeshObj("RuneRing", Gfx.Torus(105f, 0.8f, 128, 6), Gfx.Glow(Teal * 0.8f), g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            g.gameObject.AddComponent<Bob>().amp = 2f;
        }
    }

    /// Swimming in the Abyssal Kingdom: inside a spiral current you go faster (Current Control), and the dive into
    /// the Abyssal Gate carries you from the deep sea into the Astral Ocean.
    public class AbyssSwim : MonoBehaviour
    {
        public Rider rider; public SpeedFX fx; float toastT; bool switched;

        public float Accel(Vector3 pos)
        {
            System.Func<float, Vector3> line = rider.TrackIndex == 0 ? (System.Func<float, Vector3>)World5.Swim1At : rider.TrackIndex == 1 ? World5.Swim2At : null;
            if (line == null) return 0f;
            float bd = float.MaxValue;
            for (int i = 0; i <= 50; i++) { float d = (line(i / 50f) - pos).sqrMagnitude; if (d < bd) bd = d; }
            if (bd > 9f * 9f) return 0f;
            fx?.Add(Time.deltaTime * 0.15f);
            toastT -= Time.deltaTime;
            if (toastT <= 0f) { toastT = 4f; Hud.Toast("IN THE CURRENT!  Faster", 0.8f); }
            return 9f;
        }

        void Update()
        {
            Rider.Swim = rider.State == Rider.Mode.Fly;
            // the realm changes at the bottom of the Abyssal Gate
            if (!switched && rider.TrackIndex == 1 && rider.State == Rider.Mode.Fly)
            {
                Vector3 mid = World5.Swim2At(0.5f);
                if (Vector3.Dot(rider.transform.position - mid, (World5.Swim2To - World5.Swim2From).normalized) > 0f)
                {
                    switched = true;
                    World5.ApplyRealm(1);
                    Hud.Toast("THE ASTRAL OCEAN\nThe sea has become the stars", 2.4f);
                    Sfx.Play(Sfx.Clip("sfx_rare"), 1f, 0.6f); NabzInput.Rumble(0.8f, 0.4f);
                    if (Music.I) Music.I.Play("music_w5_astral");
                }
            }
            if (rider.TrackIndex >= 2 && World5.Realm == 0) { World5.ApplyRealm(1); switched = true; }
        }
    }

    /// The ocean surface ripples: its light texture drifts slowly.
    public class Ripple : MonoBehaviour
    {
        Material m; void Start() => m = GetComponent<Renderer>().sharedMaterial;
        void Update() { if (m) m.SetTextureOffset("_BaseMap", new Vector2(Time.time * 0.01f, Time.time * 0.013f)); }
    }

    /// Light shafts sway like light through moving water.
    public class ShaftSway : MonoBehaviour
    {
        Quaternion r0; float ph;
        void Start() { r0 = transform.rotation; ph = Random.value * 6f; }
        void Update() => transform.rotation = r0 * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.3f + ph) * 4f);
    }
}

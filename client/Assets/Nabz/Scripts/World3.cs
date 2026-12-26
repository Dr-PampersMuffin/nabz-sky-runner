using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 3, the Aurora Spires: stage "STARFALL". A frozen sky kingdom under a night of living aurora light.
    /// Launch off the Frost Spire, plunge down the glacier luge (or steer LEFT into the secret Crystal Cavern),
    /// corkscrew through the ice cave, ride round the Aurora Loop, then the first AURORA SKY DIVE through curtains of
    /// light between floating ice isles. Ride B: frozen falls wall-run, the Triple Star Loop, then the second sky dive,
    /// a spiral through THE HALO. Ride C: the frozen lake skim and the Ice Citadel, then the arena of the
    /// AURORA WARDEN, the falcon-headed colossus of living ice.
    public static class World3
    {
        public const float ArenaRadius = 75f;
        public static Vector3 ArenaCentre;
        public static readonly float[] Gaps = { 340f, 400f, 70f };
        public static float LakeFrom, LakeTo;     // along ride C

        static readonly Color Ice = new Color(0.66f, 0.85f, 1f), Snow = new Color(0.92f, 0.96f, 1f);
        static readonly Color AurG = new Color(0.3f, 1f, 0.65f), AurB = new Color(0.35f, 0.75f, 1f), AurV = new Color(0.72f, 0.42f, 1f), AurP = new Color(1f, 0.45f, 0.85f);

        // ------------------------------------------------------------------ encounters
        /// The hardest world: frost reptiles hunt in packs, the ice fights back, the richest pods.
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1]; var C = r.Tracks[2];
            float L = A.Length, LB = B.Length, LC = C.Length;
            // the glacier luge: stalkers under the snow, a frost geyser, a barrier on the bend
            pd.OnTrack(A, 60f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, L * 0.1f, 1);
            hz.Add(0, L * 0.13f, Hazards.Kind.Geyser, 1);
            cr.Spawn(Creatures.Kind.Fang, 0, L * 0.2f, -1);
            hz.Add(0, L * 0.24f, Hazards.Kind.Barrier);
            pd.OnTrack(A, L * 0.27f, 2.2f, 2.4f, Pods.Kind.Laser);
            // the ice cave: icicles overhead and a swinging blade of ice
            hz.Add(0, CaveFrom + 12f, Hazards.Kind.Overhead);
            hz.Add(0, CaveFrom + 32f, Hazards.Kind.Blade);
            hz.Add(0, CaveFrom + 52f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Razor, 0, CaveFrom + 80f, -1);
            // the Aurora Loop: an energy pod at the top
            if (A.LoopInfo.Count > 0) pd.OnTrack(A, A.LoopInfo[0].S0 + Mathf.PI * A.LoopInfo[0].R, 0f, 2f, Pods.Kind.Energy);
            cr.Spawn(Creatures.Kind.Titan, 0, L * 0.8f, -1);
            hz.Add(0, L * 0.84f, Hazards.Kind.Pillar, 1);
            pd.OnTrack(A, L * 0.86f, -2.2f, 3.4f, Pods.Kind.Ancient);        // left lane AND a jump
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.92f, 1);              // the aurora drakes escort you into the first sky dive
            // ride B: frozen falls wall-run, the Triple Star Loop
            hz.Add(1, 40f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Fang, 1, 100f, 1);
            cr.Spawn(Creatures.Kind.Stalker, 1, 150f, -1);
            hz.Add(1, 175f, Hazards.Kind.Pillar, -1);
            for (int i = 0; i < B.LoopInfo.Count; i++)
                pd.OnTrack(B, B.LoopInfo[i].S0 + Mathf.PI * B.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Speed : i == 1 ? Pods.Kind.Laser : Pods.Kind.Skin);
            if (B.LoopInfo.Count >= 3)
            {
                hz.Add(1, B.LoopInfo[0].S0 + 2f * Mathf.PI * B.LoopInfo[0].R + 13f, Hazards.Kind.Blade);
                float exit = B.LoopInfo[2].S0 + 2f * Mathf.PI * B.LoopInfo[2].R;
                hz.Add(1, exit + 12f, Hazards.Kind.FallingBlock, 1);      // the frozen falls crack and collapse behind you
                hz.Add(1, exit + 26f, Hazards.Kind.FallingBlock, -1);
                hz.Add(1, exit + 38f, Hazards.Kind.Barrier);
            }
            cr.Spawn(Creatures.Kind.Basilisk, 1, LB * 0.82f, 1);
            cr.Spawn(Creatures.Kind.Raptor, 1, LB * 0.9f, -1);              // and into the second sky dive
            // ride C: the frozen lake skim and the citadel
            hz.Add(2, 45f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Titan, 2, LakeFrom + 40f, 1);
            pd.OnTrack(C, LakeFrom + 20f, 0f, 2.6f, Pods.Kind.Shield);
            hz.Add(2, LakeFrom + 70f, Hazards.Kind.Geyser, -1);
            cr.Spawn(Creatures.Kind.Stalker, 2, LakeFrom + 95f, 1);
            hz.Add(2, LakeTo - 10f, Hazards.Kind.Gap);
            cr.Spawn(Creatures.Kind.Fang, 2, LakeTo + 30f, -1);
            hz.Add(2, LC - 60f, Hazards.Kind.Overhead);
            pd.OnTrack(C, LC - 40f, 2.2f, 3.2f, Pods.Kind.Ancient);
        }

        static float CaveFrom;

        // ------------------------------------------------------------------ the rides
        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            // ================= RIDE A =================
            var a = new TrackBuilder(new Vector3(0f, 150f, 0f), Vector3.forward);
            a.Run(25f)                                   // 1 the top of the Frost Spire
             .Boost(25f, 14f)                            // 2 launch
             .Drop(90f, 78f, 6f, 6f)                     // 3 the glacier luge plunge
             .Turn(-110f, 40f, 65f, -6f)                 // 4 luge bend, banked hard (LEFT fork: Crystal Cavern shortcut)
             .Roll(40f, 1f, -2f)                         // 5 corkscrew
             .Turn(100f, 40f, 60f, -4f)
             .Run(90f, 0f)                               // 6 through the ice cave
             .Run(30f, 32f)                              // 7 climb into the aurora
             .Loop(30f, 12f)                             // 8 THE AURORA LOOP
             .Run(40f, 0f)
             .Hill(55f, 18f)                             // 9 snow-hill camelbacks
             .Turn(90f, 45f, 45f, 8f)
             .Run(60f, 44f);                             // 10 launch into the first AURORA SKY DIVE
            var A = a.Build(true);
            CaveFrom = 25f + 25f + 90f + 40f * Mathf.Deg2Rad * 110f + 40f + 40f * Mathf.Deg2Rad * 100f;

            // ================= RIDE B =================
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 landB = launch + flat * Gaps[0] - Vector3.up * 20f + side * 40f;
            var b = new TrackBuilder(landB, flat);
            b.Run(36f)                                   // 11 land on the ice bridge
             .Drop(60f, 40f, 2f, 999f)                   // 12 plunge beside the frozen falls
             .Turn(100f, 36f, 80f, 0f)                   // 13 wall-run along the falls
             .Roll(40f, 1f)
             .Boost(22f, 16f)                            // 14 THE TRIPLE STAR LOOP
             .Loop(26f, 12f)
             .Run(26f, 0f)
             .Loop(20f, 10f)
             .Roll(36f, 1f)
             .Loop(15f, 8f)
             .Run(44f, 0f)                               //    out past the collapsing falls
             .Hill(50f, 16f)
             .Turn(-120f, 42f, 50f, 12f)
             .Run(60f, 44f);                             // 15 launch into the second sky dive: THE HALO
            var B = b.Build(true);

            // ================= RIDE C =================
            B.Eval(B.Length, out var launch2, out var lf2, out _);
            Vector3 flat2 = new Vector3(lf2.x, 0f, lf2.z).normalized;
            Vector3 side2 = Vector3.Cross(Vector3.up, flat2);
            Vector3 landC = launch2 + flat2 * Gaps[1] - Vector3.up * 26f - side2 * 30f;
            var c = new TrackBuilder(landC, flat2);
            c.Run(36f)                                   // 16 land on the citadel road
             .Drop(70f, 60f, 2f, 999f)                   // 17 dive down to the frozen lake
             .Run(150f, 0f)                              // 18 skim the frozen lake under the aurora
             .Turn(90f, 40f, 55f, 0f)
             .Hill(40f, 10f)
             .Run(60f, 20f)                              // 19 climb the citadel causeway
             .Turn(-90f, 40f, 50f, 10f)
             .Boost(20f, 14f)
             .Run(34f, 16f);                             // 20 through the Starfall Gate
            var C = c.Build(false);
            C.GapJump = true;
            LakeFrom = 36f + 70f; LakeTo = LakeFrom + 150f;

            // ================= ARENA =================
            C.Eval(C.Length, out var cEnd, out var cf, out _);
            Vector3 cfl = new Vector3(cf.x, 0f, cf.z).normalized;
            Vector3 arenaStart = cEnd + cfl * Gaps[2] + Vector3.up * 6f;
            var ar = new TrackBuilder(arenaStart, cfl);
            ar.Turn(360f, ArenaRadius, 16f, 0f);
            var D = ar.Build(false);
            D.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, cfl) * ArenaRadius;

            // ---------- CRYSTAL CAVERN: steer LEFT at the fork for the secret shortcut inside the glacier ----------
            float sFork = 25f + 25f + 90f + 4f;
            float sRejoin = 25f + 25f + 90f + 40f * Mathf.Deg2Rad * 110f - 4f;
            A.Eval(sFork, out var fp0, out var ff0, out _);
            A.Eval(sRejoin, out var fp1, out var ff1, out _);
            Vector3 fl0 = new Vector3(ff0.x, 0f, ff0.z).normalized;
            var cavern = TrackPath.Curve(fp0 + Vector3.Cross(Vector3.up, fl0) * -1.5f, ff0, fp1, ff1, 10f);
            A.Branch = cavern; A.BranchS0 = sFork; A.BranchRejoin = sRejoin;
            TrackMesh.Build(cavern, root, "CrystalCavern");
            IceCave(root, cavern, 4f, cavern.Length - 4f, true);
            pk.PearlRun(cavern, 6f, cavern.Length - 6f, 1, 2.4f);
            pk.StarCore(cavern.PosAt(cavern.Length * 0.5f) + Vector3.up * 2.4f);
            var sign = Stage.Text(root, fp0 + Vector3.up * 6f - fl0 * 28f, 0.12f, new Color(0.75f, 0.6f, 1f));
            sign.text = "<<  CRYSTAL CAVERN          GLACIER LUGE  >>";
            sign.transform.rotation = Quaternion.LookRotation(fl0);

            TrackMesh.SkipPylons = new Vector2(sFork - 15f, sRejoin + 15f);
            TrackMesh.Build(A, root, "Starfall_A");
            TrackMesh.SkipPylons = new Vector2(-1f, -1f);
            TrackMesh.Build(B, root, "Starfall_B");
            TrackMesh.Build(C, root, "Starfall_C");
            TrackMesh.Build(D, root, "Arena3");

            // ---------- shards, cores, drones ----------
            pk.PearlRun(A, 6f, 50f, 0, 3f);
            pk.PearlRun(A, 55f, 140f, 2, 3f);
            pk.PearlRun(A, 150f, CaveFrom, 1, 3f);
            pk.PearlRun(A, A.Length * 0.6f, A.Length * 0.85f, 2, 3f);
            pk.StarCore(A.PosAt(CaveFrom + 45f) + Vector3.up * 2.5f);
            pk.PearlRun(B, 10f, 150f, 1, 2.6f);
            pk.PearlRun(B, B.Length * 0.75f, B.Length - 20f, 0, 3f);
            pk.StarCore(B.PosAt(B.Length * 0.8f) + Vector3.up * 2.5f);
            pk.PearlRun(C, LakeFrom, LakeTo, 2, 2.6f);
            pk.PearlRun(C, LakeTo + 40f, C.Length - 20f, 1, 3f);
            pk.StarCore(C.PosAt(LakeFrom + 75f) + Vector3.up * 2.5f);
            foreach (var T in new[] { A, B, C })
                for (float s = 120f; s < T.Length - 90f; s += 85f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);

            // ---------- SKY DIVE 1: weave through the aurora curtains between floating ice isles ----------
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            var dive1 = new List<Vector3>();
            for (int g = 1; g <= 8; g++)
            {
                float t = g / 9f, t2 = t + 0.04f;
                Vector3 gp = Dive1(launch, landB, side, t), nx = Dive1(launch, landB, side, t2);
                pk.Gate(gp, nx - gp, 7.5f);
                if (g % 2 == 1) pk.PearlArc(gp, nx - gp);
                dive1.Add(gp);
            }
            for (int k = 0; k < 6; k++)              // floating ice isles below the dive
            {
                float t = (k + 0.5f) / 6f;
                FloatingIsle(root, Vector3.Lerp(launch, landB, t) - Vector3.up * (34f + (k % 3) * 9f) + side * ((k % 2 == 0) ? 60f : -55f), 18f + (k % 3) * 6f, k);
            }
            AuroraCurtain(root, (launch + landB) * 0.5f + Vector3.up * 40f + side * 90f, flat, 420f, 90f, 0);
            AuroraCurtain(root, (launch + landB) * 0.5f + Vector3.up * 30f - side * 100f, flat, 380f, 80f, 1);
            AuroraCurtain(root, landB + Vector3.up * 60f + flat * 160f, side, 300f, 70f, 2);

            // ---------- SKY DIVE 2: the spiral through THE HALO ----------
            pk.Gate(B.PosAt(B.Length - 8f), Vector3.Slerp(lf2, flat2, 0.5f), 6.5f);
            for (int g = 1; g <= 9; g++)
            {
                float t = g / 10f, t2 = t + 0.04f;
                Vector3 gp = Dive2(launch2, landC, side2, t), nx = Dive2(launch2, landC, side2, t2);
                pk.Gate(gp, nx - gp, 7.5f);
                if (g % 3 == 0) pk.PearlArc(gp, nx - gp);
            }
            Vector3 haloAt = Dive2(launch2, landC, side2, 0.5f), haloDir = Dive2(launch2, landC, side2, 0.54f) - haloAt;
            Halo(root, haloAt, haloDir);
            AuroraCurtain(root, (launch2 + landC) * 0.5f + Vector3.up * 50f - side2 * 110f, flat2, 460f, 100f, 3);
            AuroraCurtain(root, (launch2 + landC) * 0.5f + Vector3.up * 45f + side2 * 120f, flat2, 420f, 90f, 0);

            // ---------- the frozen kingdom ----------
            FrostSpire(root, new Vector3(0f, 0f, 2f), 150f);
            SnowBanks(root, A, 50f, CaveFrom);
            IceCave(root, A, CaveFrom, CaveFrom + 90f, false);
            if (A.LoopInfo.Count > 0) Scenery.LoopFrame(root, A.LoopInfo[0], 1, false);
            for (int li = 0; li < B.LoopInfo.Count; li++) StarRing(root, B.LoopInfo[li], li);
            B.Eval(96f + 20f, out var ffp, out var fff, out _);
            Vector3 ffr = Vector3.Cross(Vector3.up, new Vector3(fff.x, 0f, fff.z).normalized);
            FrozenFalls(root, ffp + ffr * 34f + Vector3.up * 30f, 34f, 120f, new Vector3(fff.x, 0f, fff.z).normalized);
            SnowBanks(root, B, B.Length * 0.72f, B.Length * 0.88f);
            FrozenLake(root, C, LakeFrom, LakeTo);
            IceCitadel(root, ArenaCentre + Vector3.Cross(Vector3.up, cfl) * (ArenaRadius + 100f), cfl);
            World1.SkyCrown(root, cEnd, cf);
            FloatingIsle(root, ArenaCentre + Vector3.down * 12f, 44f, 7);
            FloatingIsle(root, landB + new Vector3(0f, -4f, 14f), 34f, 8);
            FloatingIsle(root, landC + new Vector3(0f, -4f, 14f), 34f, 9);
            crownPos = cEnd;
            return new[] { A, B, C, D };
        }

        static Vector3 Dive1(Vector3 from, Vector3 to, Vector3 side, float t) =>
            Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 30f + 4f) + side * Mathf.Sin(t * Mathf.PI * 2f) * 34f;

        /// A rising spiral: one and a half turns around the line of flight, cresting at THE HALO.
        static Vector3 Dive2(Vector3 from, Vector3 to, Vector3 side, float t) =>
            Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 34f + 4f + Mathf.Sin(t * Mathf.PI * 3f) * 9f) + side * Mathf.Sin(t * Mathf.PI * 3f) * 26f;

        // ------------------------------------------------------------------ sky, light, frozen sea
        public static void Sky(Transform root)
        {
            Material sky;
            var pano = Resources.Load<Texture2D>("NabzAurora");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh);
                sky.SetTexture("_MainTex", pano);
                sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.15f); sky.SetFloat("_Rotation", 0f);
                sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.52f));
            }
            else
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                sky.SetFloat("_SunSize", 0.02f);
                sky.SetColor("_SkyTint", new Color(0.25f, 0.2f, 0.55f));
                sky.SetColor("_GroundColor", new Color(0.3f, 0.35f, 0.5f));
                sky.SetFloat("_AtmosphereThickness", 0.4f);
                sky.SetFloat("_Exposure", 0.8f);
            }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.62f, 0.8f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.32f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.42f, 0.45f, 0.72f);
            RenderSettings.fogStartDistance = 320f; RenderSettings.fogEndDistance = 2100f;
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional; moon.intensity = 1.25f; moon.color = new Color(0.78f, 0.85f, 1f);
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
            RenderSettings.sun = moon;
            var sea = Gfx.Prim(PrimitiveType.Plane, Gfx.Textured("Tex/ice", new Color(0.55f, 0.72f, 0.95f), 40f), root, Vector3.zero, new Vector3(600f, 1f, 600f));
            sea.name = "FrozenSea";
            sea.GetComponent<Renderer>().sharedMaterial.SetFloat("_Smoothness", 0.9f);
            // two moons and a far ring of ice mountains
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(0.92f, 0.95f, 1f)), root, new Vector3(-700f, 520f, 1800f), Vector3.one * 160f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(0.85f, 0.75f, 1f)), root, new Vector3(900f, 380f, 1500f), Vector3.one * 70f);
            var rnd = new System.Random(9);
            var rock = Gfx.Textured("Tex/frostrock", new Color(0.75f, 0.82f, 0.95f), 4f);
            var cap = Gfx.Solid(Snow, 0.6f);
            for (int i = 0; i < 40; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 700f + (float)rnd.NextDouble() * 900f;
                var p = new Vector3(Mathf.Cos(ang) * d, -10f, Mathf.Sin(ang) * d + 500f);
                float w = 90f + (float)rnd.NextDouble() * 140f, h = 160f + (float)rnd.NextDouble() * 260f;
                var m = Gfx.MeshObj("IceMountain", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.55f, 0.55f), new Vector2(0.2f, 0.85f), new Vector2(0f, 1f) }, 7), rock, root);
                m.transform.position = p; m.transform.localScale = new Vector3(w, h, w);
                var c = Gfx.MeshObj("SnowCap", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.45f, 0.5f), new Vector2(0f, 1f) }, 7), cap, root);
                c.transform.position = p + Vector3.up * h * 0.6f; c.transform.localScale = new Vector3(w * 0.45f, h * 0.41f, w * 0.45f);
            }
            var stars = new GameObject("ShootingStars").AddComponent<ShootingStars>();
            stars.transform.SetParent(root, false);
        }

        // ------------------------------------------------------------------ landmarks
        /// The tall ice spire the stage starts on.
        static void FrostSpire(Transform root, Vector3 basePos, float h)
        {
            var g = new GameObject("FrostSpire").transform; g.SetParent(root, false); g.position = basePos;
            var ice = Gfx.Solid(Ice, 0.95f, 0f, new Color(0.15f, 0.35f, 0.7f) * 0.5f);
            var spire = Gfx.MeshObj("Spire", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.55f, 0.35f), new Vector2(0.35f, 0.8f), new Vector2(0.4f, 0.97f), new Vector2(0f, 1f) }, 8), ice, g);
            spire.transform.localScale = new Vector3(30f, h - 2f, 30f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                var cr = new GameObject("SpireCrystal"); cr.transform.SetParent(g, false);
                cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                var col = k % 2 == 0 ? AurV : AurB;
                cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.95f, 0f, col * 1.6f);
                cr.transform.localPosition = new Vector3(Mathf.Cos(a) * 15f, 20f + (k % 3) * 18f, Mathf.Sin(a) * 15f);
                cr.transform.localRotation = Quaternion.Euler(0f, -k * 45f, 30f);
                cr.transform.localScale = new Vector3(3f, 10f, 3f);
            }
        }

        /// Snow banks and frost pines along the luge.
        static void SnowBanks(Transform root, TrackPath path, float s0, float s1)
        {
            var g = new GameObject("SnowBanks").transform; g.SetParent(root, false);
            var snow = Gfx.Textured("Tex/snow", Snow, 2f);
            var rnd = new System.Random(31);
            for (float s = s0; s < s1; s += 14f)
            {
                path.Eval(s, out var p, out var f, out var u);
                if (u.y < 0.6f) continue;
                Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 at = p + r * sd * (11f + (float)rnd.NextDouble() * 6f) - Vector3.up * 3f;
                    Gfx.Prim(PrimitiveType.Sphere, snow, g, at, new Vector3(9f, 5f, 12f));
                    if (rnd.NextDouble() > 0.45 && !Scenery.TreeCard(g, at + Vector3.up * 1.5f - g.position, 10f + (float)rnd.NextDouble() * 6f, "Trees/frostpine", rnd))
                    {
                        var pn = Gfx.MeshObj("Pine", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0f, 1f) }, 7), Gfx.Solid(new Color(0.55f, 0.75f, 0.85f), 0.5f), g);
                        pn.transform.position = at + Vector3.up * 1.5f; pn.transform.localScale = new Vector3(3.5f, 12f, 3.5f);
                    }
                }
            }
        }

        /// A tunnel of blue glacier ice with glowing crystals growing from the walls.
        static void IceCave(Transform root, TrackPath path, float s0, float s1, bool secret)
        {
            var g = new GameObject(secret ? "CrystalCavernWalls" : "IceCave").transform; g.SetParent(root, false);
            var iceA = Gfx.Textured("Tex/ice", new Color(0.55f, 0.75f, 1f), 1f);
            var iceB = Gfx.Solid(new Color(0.45f, 0.6f, 0.95f), 0.95f, 0f, new Color(0.1f, 0.2f, 0.5f) * 0.6f);
            Color[] glow = secret ? new[] { AurV, AurP, AurB } : new[] { AurB, AurG, AurV };
            var rnd = new System.Random(secret ? 77 : 41);
            for (float s = s0; s < s1; s += 6f)
            {
                path.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(u, f).normalized;
                var rot = Quaternion.LookRotation(f, u);
                for (int k = 0; k < 7; k++)
                {
                    float a = Mathf.Lerp(-100f, 100f, k / 6f) * Mathf.Deg2Rad;
                    Vector3 dir = r * Mathf.Sin(a) + u * Mathf.Cos(a);
                    var bk = Gfx.Prim(PrimitiveType.Cube, rnd.NextDouble() > 0.5 ? iceA : iceB, g, Vector3.zero, new Vector3(5f, 3f + (float)rnd.NextDouble() * 2f, 7f));
                    bk.transform.SetPositionAndRotation(p + u * 1.5f + dir * (7.5f + (float)rnd.NextDouble()), rot * Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg));
                }
                if (rnd.NextDouble() > (secret ? 0.15 : 0.4))
                {
                    float sd = rnd.NextDouble() > 0.5 ? 1f : -1f;
                    var c = new GameObject("IceCrystal"); c.transform.SetParent(g, false);
                    c.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    var col = glow[rnd.Next(glow.Length)];
                    c.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.95f, 0f, col * 1.8f);
                    c.transform.position = p + r * sd * 5.6f + u * (0.5f + (float)rnd.NextDouble() * 3f);
                    c.transform.rotation = rot * Quaternion.Euler(0f, 0f, sd * -35f);
                    c.transform.localScale = new Vector3(0.9f, 2.6f + (float)rnd.NextDouble() * 2f, 0.9f);
                }
                if (secret && Mathf.Repeat(s, 24f) < 6f)          // a ribbon of aurora light runs through the secret cavern
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Color.Lerp(AurV, AurB, Mathf.PingPong(s * 0.02f, 1f))), g, Vector3.zero, new Vector3(0.25f, 0.25f, 6f)).transform.SetPositionAndRotation(p + u * 6.5f, rot);
            }
        }

        /// A floating island of ice with snow, pines and a waterfall of light falling off its edge.
        static void FloatingIsle(Transform root, Vector3 top, float r, int seed)
        {
            var g = new GameObject("FloatingIsle").transform; g.SetParent(root, false); g.position = top;
            var rock = Gfx.Textured("Tex/frostrock", new Color(0.7f, 0.78f, 0.92f), 2f);
            var under = Gfx.MeshObj("Underside", Gfx.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.5f, -0.7f), new Vector2(0.9f, -0.2f), new Vector2(1f, 0f) }, 9), rock, g);
            under.transform.localScale = new Vector3(r, r * 0.9f, r);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Textured("Tex/snow", Snow, 3f), g, new Vector3(0f, 0.3f, 0f), new Vector3(r * 2f, 0.6f, r * 2f));
            var rnd = new System.Random(100 + seed);
            for (int k = 0; k < 5; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * r * 0.7f;
                Scenery.TreeCard(g, new Vector3(Mathf.Cos(a) * d, 0.5f, Mathf.Sin(a) * d), 8f + (float)rnd.NextDouble() * 6f, "Trees/frostpine", rnd);
            }
            var col = seed % 2 == 0 ? AurB : AurV;
            var cr = new GameObject("IsleCrystal"); cr.transform.SetParent(g, false);
            cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.95f, 0f, col * 1.8f);
            cr.transform.localPosition = new Vector3(r * 0.3f, 4f, -r * 0.2f); cr.transform.localScale = new Vector3(2.5f, 8f, 2.5f);
            cr.AddComponent<Spin>().speed = 25f;
            var fall = Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(col.r, col.g, col.b, 0.35f)), g, new Vector3(r * 0.95f, -r * 1.2f, 0f), new Vector3(6f, r * 2.4f, 1f));
            fall.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            g.gameObject.AddComponent<Bob>().amp = 1.2f;
        }

        /// A huge curtain of aurora light hanging in the sky, waving slowly. Additive, so it glows.
        static void AuroraCurtain(Transform root, Vector3 centre, Vector3 along, float length, float height, int palette)
        {
            var g = new GameObject("AuroraCurtain").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(centre, Quaternion.LookRotation(new Vector3(along.x, 0f, along.z).normalized, Vector3.up));
            Color[][] pals = { new[] { AurG, AurB }, new[] { AurB, AurV }, new[] { AurV, AurP }, new[] { AurG, AurV } };
            var a = g.gameObject.AddComponent<Aurora>();
            a.Init(length, height, pals[palette % pals.Length][0], pals[palette % pals.Length][1], palette * 1.7f);
        }

        /// THE HALO: a colossal ring of starlight standing in the sky at the crest of the second sky dive.
        static void Halo(Transform root, Vector3 at, Vector3 dir)
        {
            var g = new GameObject("TheHalo").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(at, Quaternion.LookRotation(dir.normalized, Vector3.up));
            Gfx.MeshObj("Ring", Gfx.Torus(42f, 2.2f, 96, 12), Gfx.Solid(new Color(0.9f, 0.94f, 1f), 0.95f, 1f, new Color(0.5f, 0.6f, 1f) * 0.5f), g);
            Gfx.MeshObj("Glow", Gfx.Torus(39f, 0.5f, 96, 6), Gfx.Glow(AurV), g);
            Gfx.MeshObj("Glow2", Gfx.Torus(45f, 0.4f, 96, 6), Gfx.Glow(AurG), g);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                var cr = new GameObject("HaloStar"); cr.transform.SetParent(g, false);
                cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                var col = i % 2 == 0 ? AurB : AurP;
                cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.95f, 0f, col * 2f);
                cr.transform.localPosition = new Vector3(Mathf.Cos(a) * 42f, Mathf.Sin(a) * 42f, 0f);
                cr.transform.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f - 90f);
                cr.transform.localScale = Vector3.one * 4.5f;
            }
            g.gameObject.AddComponent<Twirl>();
        }

        /// The frame round each loop of the Triple Star Loop: crystal rings with a star at the top.
        static void StarRing(Transform root, (Vector3 C, Vector3 Side, float R, float S0) li, int theme)
        {
            var g = new GameObject("StarRing" + theme).transform; g.SetParent(root, false);
            g.SetPositionAndRotation(li.C, Quaternion.LookRotation(li.Side, Vector3.up));
            Color c = theme == 0 ? AurG : theme == 1 ? AurB : AurV;
            float R = li.R + 7f;
            Gfx.MeshObj("Ring", Gfx.Torus(R, 1.1f, 64, 10), Gfx.Solid(new Color(0.85f, 0.92f, 1f), 0.95f, 1f, new Color(0.4f, 0.5f, 0.9f) * 0.3f), g).transform.localPosition = new Vector3(0f, 0f, 3f);
            Gfx.MeshObj("Glow", Gfx.Torus(R - 1.6f, 0.3f, 64, 6), Gfx.Glow(c), g).transform.localPosition = new Vector3(0f, 0f, 3f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                var cr = new GameObject("RingCrystal"); cr.transform.SetParent(g, false);
                cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(c, 0.95f, 0f, c * 1.6f);
                cr.transform.localPosition = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 3f);
                cr.transform.localScale = Vector3.one * 3f;
                cr.transform.localRotation = Quaternion.Euler(0f, 0f, i * 36f - 90f);
            }
            var star = new GameObject("TopStar"); star.transform.SetParent(g, false);
            star.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            star.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(Color.white, 1f, 0f, Color.white * 2.5f);
            star.transform.localPosition = new Vector3(0f, R + 6f, 3f); star.transform.localScale = Vector3.one * 5f;
            star.AddComponent<Spin>().speed = 60f;
        }

        /// A frozen waterfall: tall columns of blue ice pouring off a cliff, with mist.
        static void FrozenFalls(Transform root, Vector3 top, float width, float height, Vector3 facing)
        {
            var g = new GameObject("FrozenFalls").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(top, Quaternion.LookRotation(facing, Vector3.up));
            var rock = Gfx.Textured("Tex/frostrock", new Color(0.7f, 0.76f, 0.9f), 3f);
            Gfx.Prim(PrimitiveType.Cube, rock, g, new Vector3(0f, -height * 0.5f, 8f), new Vector3(width + 30f, height + 20f, 12f));
            var rnd = new System.Random(52);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, i / 13f), h = height * (0.7f + (float)rnd.NextDouble() * 0.3f);
                var col = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.6f, 0.85f, 1f), 0.98f, 0f, new Color(0.2f, 0.5f, 0.9f) * 0.5f), g, new Vector3(x, -h * 0.5f, 1f), new Vector3(2.4f + (float)rnd.NextDouble() * 2f, h * 0.5f, 2.4f));
                col.name = "IceColumn";
            }
            Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(0.5f, 0.85f, 1f, 0.25f)), g, new Vector3(0f, -height * 0.5f, 0f), new Vector3(width, height, 1f)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Scenery.MistLayer(root, top + Vector3.down * height, width * 1.4f, 6f);
        }

        /// The frozen lake: a mirror of ice with glowing cracks and crystal shards breaking through.
        static void FrozenLake(Transform root, TrackPath path, float s0, float s1)
        {
            var g = new GameObject("FrozenLake").transform; g.SetParent(root, false);
            path.Eval((s0 + s1) * 0.5f, out var mid, out var mf, out _);
            var lake = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(new Color(0.55f, 0.72f, 0.95f), 0.98f, 0.2f), g, new Vector3(mid.x, mid.y - 3.5f, mid.z), new Vector3(260f, 0.2f, 260f));
            lake.name = "LakeIce";
            var rnd = new System.Random(63);
            for (int k = 0; k < 22; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 25f + (float)rnd.NextDouble() * 100f;
                var col = k % 3 == 0 ? AurV : k % 3 == 1 ? AurB : AurG;
                var cr = new GameObject("LakeCrystal"); cr.transform.SetParent(g, false);
                cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.95f, 0f, col * 1.5f);
                cr.transform.position = new Vector3(mid.x + Mathf.Cos(a) * d, mid.y - 3f, mid.z + Mathf.Sin(a) * d);
                cr.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 30f - 15f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 30f - 15f);
                cr.transform.localScale = new Vector3(3f, 7f + (float)rnd.NextDouble() * 14f, 3f);
            }
            for (int k = 0; k < 12; k++)           // glowing cracks under the ice
            {
                var cr = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.35f, 0.75f, 1f) * 0.8f), g, new Vector3(mid.x + (float)rnd.NextDouble() * 200f - 100f, mid.y - 3.35f, mid.z + (float)rnd.NextDouble() * 200f - 100f), new Vector3(0.4f, 0.05f, 20f + (float)rnd.NextDouble() * 40f));
                cr.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
            }
        }

        /// The Ice Citadel behind the arena: towers of glacier ice with silver spires and aurora light.
        static void IceCitadel(Transform root, Vector3 at, Vector3 fwd)
        {
            var g = new GameObject("IceCitadel").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(at, Quaternion.LookRotation(fwd, Vector3.up));
            var ice = Gfx.Solid(Ice, 0.95f, 0f, new Color(0.15f, 0.3f, 0.7f) * 0.5f);
            var silver = Gfx.Solid(new Color(0.88f, 0.92f, 1f), 0.95f, 1f);
            var spire = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.4f, 0.5f), new Vector2(0f, 1f) }, 8);
            Gfx.Prim(PrimitiveType.Cube, ice, g, new Vector3(0f, 10f, 0f), new Vector3(110f, 20f, 60f));
            float[] xs = { -48f, -26f, 0f, 26f, 48f }; float[] hs = { 70f, 95f, 140f, 95f, 70f };
            for (int i = 0; i < xs.Length; i++)
            {
                Gfx.Prim(PrimitiveType.Cylinder, ice, g, new Vector3(xs[i], hs[i] * 0.5f, 0f), new Vector3(14f, hs[i] * 0.5f, 14f));
                var sp = Gfx.MeshObj("Spire", spire, silver, g);
                sp.transform.localPosition = new Vector3(xs[i], hs[i], 0f); sp.transform.localScale = new Vector3(9f, 30f, 9f);
                var col = i % 2 == 0 ? AurV : AurB;
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(col), g, new Vector3(xs[i], hs[i] + 34f, 0f), Vector3.one * 4f);
                for (int w = 0; w < 4; w++)
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(col * 0.8f), g, new Vector3(xs[i], 18f + w * hs[i] * 0.18f, -7.2f), new Vector3(3f, 5f, 0.3f));
            }
            AuroraCurtain(root, at + Vector3.up * 160f - fwd * 40f, Vector3.Cross(Vector3.up, fwd), 360f, 90f, 2);
        }
    }

    /// A waving curtain of aurora light: a ribbon mesh whose vertices ripple slowly. Bright in the middle,
    /// fading to nothing at the top and bottom, and added on top of the sky so it glows.
    public class Aurora : MonoBehaviour
    {
        Mesh mesh; Vector3[] basev, v; float len, ht, phase; const int N = 48;

        public void Init(float length, float height, Color c0, Color c1, float ph)
        {
            len = length; ht = height; phase = ph;
            mesh = new Mesh();
            basev = new Vector3[N * 3]; v = new Vector3[N * 3];
            var cols = new Color[N * 3]; var tris = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float x = (i / (N - 1f) - 0.5f) * len;
                Color c = Color.Lerp(c0, c1, Mathf.PingPong(i / (N - 1f) * 2f, 1f));
                float edge = Mathf.Sin(Mathf.PI * i / (N - 1f));
                basev[i * 3] = new Vector3(0f, -ht * 0.5f, x); basev[i * 3 + 1] = new Vector3(0f, -ht * 0.15f, x); basev[i * 3 + 2] = new Vector3(0f, ht * 0.5f, x);
                cols[i * 3] = new Color(c.r, c.g, c.b, 0f);
                cols[i * 3 + 1] = new Color(c.r, c.g, c.b, 0.55f * edge);
                cols[i * 3 + 2] = new Color(c1.r, c1.g, c1.b, 0f);
                if (i < N - 1)
                    for (int k = 0; k < 2; k++)
                    {
                        int a = i * 3 + k, b = a + 3;
                        tris.Add(a); tris.Add(a + 1); tris.Add(b); tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
                    }
            }
            mesh.vertices = basev; mesh.colors = cols; mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(120f, ht * 1.5f, len * 1.2f));
            var mr = gameObject.AddComponent<MeshRenderer>();
            var mat = Gfx.Additive(Color.white); mat.SetFloat("_Cull", 0f);
            mr.sharedMaterial = mat;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        }

        int frame;
        void Update()
        {
            if (mesh == null || (++frame & 1) == 1) return;          // ripple every other frame: plenty for slow light
            float t = Time.time * 0.35f + phase;
            for (int i = 0; i < basev.Length; i++)
            {
                var b = basev[i];
                float z = b.z / len;
                v[i] = new Vector3(b.x + Mathf.Sin(z * 9f + t) * 22f + Mathf.Sin(z * 23f - t * 1.7f) * 6f, b.y + Mathf.Sin(z * 13f + t * 0.8f) * 6f, b.z);
            }
            mesh.vertices = v;
        }
    }

    /// Shooting stars streaking across the aurora sky.
    public class ShootingStars : MonoBehaviour
    {
        LineRenderer[] lines; Vector3[] from, vel; float[] life; float next;
        void Start()
        {
            lines = new LineRenderer[4]; from = new Vector3[4]; vel = new Vector3[4]; life = new float[4];
            for (int i = 0; i < 4; i++)
            {
                lines[i] = new GameObject("Star").AddComponent<LineRenderer>();
                lines[i].transform.SetParent(transform, false);
                lines[i].positionCount = 2; lines[i].widthMultiplier = 2.5f;
                lines[i].startColor = Color.white; lines[i].endColor = new Color(0.6f, 0.7f, 1f, 0f);
                lines[i].sharedMaterial = Gfx.Additive(Color.white);
                lines[i].enabled = false;
            }
        }
        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            next -= Time.deltaTime;
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].enabled && next <= 0f)
                {
                    next = Random.Range(0.8f, 2.5f);
                    from[i] = cam.transform.position + new Vector3(Random.Range(-600f, 600f), Random.Range(250f, 450f), Random.Range(300f, 800f));
                    vel[i] = new Vector3(Random.Range(-1f, 1f), -0.35f, Random.Range(-0.4f, 0.4f)).normalized * 420f;
                    life[i] = 0f; lines[i].enabled = true;
                }
                if (!lines[i].enabled) continue;
                life[i] += Time.deltaTime;
                Vector3 head = from[i] + vel[i] * life[i];
                lines[i].SetPosition(0, head); lines[i].SetPosition(1, head - vel[i] * 0.18f);
                if (life[i] > 1.4f) lines[i].enabled = false;
            }
        }
    }

    /// Gentle floating bob for sky islands.
    public class Bob : MonoBehaviour
    {
        public float amp = 1f; Vector3 p0; float ph;
        void Start() { p0 = transform.position; ph = Random.value * 6f; }
        void Update() => transform.position = p0 + Vector3.up * Mathf.Sin(Time.time * 0.6f + ph) * amp;
    }
}

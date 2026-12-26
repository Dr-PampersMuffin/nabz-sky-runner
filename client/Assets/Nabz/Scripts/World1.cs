using UnityEngine;

namespace Nabz
{
    /// World 1, Sky Isles: "First Light" ride. Start ledge 130 m up, a short climb to a crest that holds you,
    /// a 95 m plunge to the sea, giant loop, airtime hills, a banked turn, a heartline roll, a sudden dip,
    /// a double roll and a launch ramp into the sky dive through the Crown Gates, then a landing track down to
    /// the Sky Crown island.
    public static class World1
    {
        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            // ================= RIDE A: catapult, tree spiral, cloud-break plunge, canyon, archway roll,
            //                   two camelbacks, Crown booster, crystal helix, broken-track jump =================
            var a = new TrackBuilder(new Vector3(0f, 60f, 0f), Vector3.forward);
            a.Run(25f)                                // hangar start (tutorial)
             .Boost(30f, 14f)                         // 1 catapult out of the sandstone hangar
             .Run(15f)
             .Turn(360f, 28f, 22f, 78f)               // 2 spiral climb around the giant tree into the clouds
             .Drop(55f, 112f, 12f, 4f)                // 3 crest hang, then the plunge through the mist (~75 deg)
             .Turn(-70f, 46f, 55f, -6f)               // 4 canyon skim, banking hard over the river
             .Turn(85f, 40f, 60f, 0f)
             .Roll(64f, 1f)                           // 5 upside down under the stone arch, then upright again
             .Run(12f, 4f)
             .Hill(55f, 20f)                          // 7 camelback 1
             .Hill(68f, 30f)                          // 8 camelback 2, bigger
             .Boost(22f, 18f)                         // 9 Crown Gate booster
             .Turn(540f, 20f, 38f, 46f)               // 10 helix climb around the glowing crystal
             .Run(60f, 44f);                          // 11 launch ramp: THE FIRST SKY DIVE (World 2 style)
            var A = a.Build(true);
            int iClimb = Mathf.RoundToInt(70f), iArch = 0;

            // ================= RIDE B: catch track, cliff dive, waterfall loop, airtime, launch to the sky dive =====
            A.Eval(A.Length, out var aEnd, out var af, out _);
            Vector3 aFlat = new Vector3(af.x, 0f, af.z).normalized;
            Vector3 aSide = Vector3.Cross(Vector3.up, aFlat);
            Vector3 bStart = aEnd + aFlat * 300f - Vector3.up * 30f + aSide * 40f;
            var b = new TrackBuilder(bStart, aFlat);
            b.Run(14f)
             .Drop(48f, 50f, 1f, 999f)                // 12 slam onto the catch track and dive down the cliff
             .Turn(110f, 42f, 55f, -4f)
             .Boost(18f, 16f)                         // THE TRIPLE SKY LOOP: acceleration corridor
             .Loop(26f, 12f)                          //   loop 1, the big one beside the waterfall (gold sun ring)
             .Run(28f, 0f)                            //   transition with an obstacle
             .Loop(20f, 10f)                          //   loop 2 (crystal ring)
             .Roll(34f, 1f)                           //   corkscrew transition
             .Loop(15f, 8f)                           //   loop 3, tight and fast (storm ring)
             .Hill(52f, 20f)                          // airtime
             .Turn(-95f, 36f, 52f)
             .Boost(20f, 14f)
             .Run(62f, 46f);                          // launch ramp into the sky dive
            var B = b.Build(true);

            // ================= RIDE C: landing track and the run through the Sky Crown ========================
            B.Eval(B.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 landStart = launch + flat * 380f - Vector3.up * 20f + side * 50f;
            var c = new TrackBuilder(landStart, flat);
            c.Run(36f)                                 // 13 landing run
             .Turn(160f, 32f, 58f, 10f)
             .Run(70f, -6f)                            // 14 through the waterfall curtain into the crystal cave
             .Boost(20f, 12f)
             .Hill(50f, 26f)                           // 15 the water-spout launch: a geyser throws you over the crest
             .Turn(-120f, 34f, 80f, 0f)                // 16 wall-run along the cliff face, almost sideways
             .Loop(16f, 8f)                            // 17 cobra: up, over, and twist back out
             .Roll(40f, 1f)
             .Run(85f, 60f)                            // 18 the long chain climb up into the storm clouds
             .Hill(36f, 8f)                            // 19 lightning crest
             .Drop(70f, 95f, 10f, 4f)                  // 20 out of the storm: the sunset mega-drop
             .Turn(80f, 40f, 50f, -4f)
             .Boost(20f, 14f)                          // 21 golden-hour sprint
             .Run(34f, 16f);                           // 22 straight through the Sky Crown
            var C = c.Build(false);
            C.GapJump = true;                          // the Crown hurls you into Thornback's arena

            // ================= ARENA: a closed ring track around Thornback =================
            C.Eval(C.Length, out var cEnd0, out var cf0, out _);
            Vector3 cfl = new Vector3(cf0.x, 0f, cf0.z).normalized;
            Vector3 arenaStart = cEnd0 + cfl * 70f + Vector3.up * 6f;
            var d = new TrackBuilder(arenaStart, cfl);
            d.Turn(360f, ArenaRadius, 16f, 0f);
            var D = d.Build(false);
            D.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, cfl) * ArenaRadius;

            for (int li = 0; li < B.LoopInfo.Count; li++) Scenery.LoopFrame(root, B.LoopInfo[li], li, false);   // landmark ring per loop
            TrackMesh.Build(A, root, "Ride_A");
            TrackMesh.Build(B, root, "Ride_B");
            TrackMesh.Build(C, root, "Ride_C");
            TrackMesh.Build(D, root, "Arena");

            // ---------- Aether Shards, Pulse Cores, drones ----------
            pk.PearlRun(A, 6f, 70f, 0, 3f);
            pk.PearlRun(A, 90f, 230f, 1, 3.5f);                       // up the tree spiral
            pk.PearlRun(A, 330f, 420f, 1, 3f);                        // canyon slalom
            pk.PearlRun(A, A.Length * 0.62f, A.Length * 0.78f, 2, 2.5f); // spirals over the camelbacks
            pk.StarCore(A.PosAt(A.Length * 0.7f) + Vector3.up * 2.5f);
            pk.PearlRun(B, 20f, 150f, 2, 2.5f);                       // spiral through the loop
            pk.PearlRun(B, 200f, B.Length - 80f, 1, 3f);
            pk.StarCore(B.PosAt(B.Length * 0.45f) + Vector3.up * 2.5f);
            pk.PearlRun(C, 10f, 140f, 2, 2.6f);
            pk.PearlRun(C, 200f, 360f, 1, 3f);
            pk.PearlRun(C, C.Length * 0.62f, C.Length - 30f, 0, 3f);
            pk.StarCore(C.PosAt(C.Length * 0.55f) + Vector3.up * 2.5f);
            for (float s2 = 230f; s2 < C.Length * 0.5f; s2 += 75f)
            {
                C.Eval(s2, out var p2, out var f2, out var u2);
                if (u2.y > 0.8f) dr.Spawn(p2 + f2 * 28f + u2 * 3.2f);
            }
            for (float s = A.Length * 0.45f; s < A.Length * 0.85f; s += 60f)
            {
                A.Eval(s, out var p, out var f, out var u);
                if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
            }
            for (float s = 180f; s < B.Length - 90f; s += 70f)
            {
                B.Eval(s, out var p, out var f, out var u);
                if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
            }

            // ---------- Crown Gates: hangar mouth, booster, and the long sky dive ----------
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            float sBoost = A.Length * 0.80f;
            pk.Gate(A.PosAt(sBoost) + Vector3.up * 0.5f, A.Fwd[Mathf.Clamp(Mathf.RoundToInt(sBoost), 0, A.Fwd.Count - 1)], 6f);
            // first sky dive: launch off ride A, weave through 7 Crown Gates over the waterfall isles, land on ride B
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(af, aFlat, 0.5f), 6.5f);
            for (int g = 1; g <= 7; g++)
            {
                float t = g / 8f, t2 = t + 0.04f;
                Vector3 gp = Vector3.Lerp(aEnd, bStart, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 30f + 4f) + aSide * Mathf.Sin(t * Mathf.PI * 2f) * 34f;
                Vector3 nx = Vector3.Lerp(aEnd, bStart, t2) + Vector3.up * (Mathf.Sin(Mathf.PI * t2) * 30f + 4f) + aSide * Mathf.Sin(t2 * Mathf.PI * 2f) * 34f;
                pk.Gate(gp, nx - gp, 7.5f);
                if (g % 2 == 0) { pk.PearlArc(gp, nx - gp); }
            }
            for (int k = 0; k < 6; k++)        // waterfall isles below the first dive
            {
                Vector3 ic = Vector3.Lerp(aEnd, bStart, (k + 0.5f) / 6f) + aSide * ((k % 2 == 0 ? 1 : -1) * (45f + k * 6f)) + Vector3.down * (35f + k * 4f);
                Island(root, ic, 16f + (k % 3) * 6f, true, k % 2 == 0);
                if (k % 2 == 1) Scenery.Waterfall(root, ic + Vector3.up * 2f, 10f, 40f);
            }
            pk.Gate(B.PosAt(B.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 8; g++)
            {
                float t = g / 9f;
                Vector3 gp = Vector3.Lerp(launch, landStart, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 26f + 4f) + side * Mathf.Sin(t * Mathf.PI * 2f) * 30f;
                Vector3 nx = Vector3.Lerp(launch, landStart, t + 0.04f) + Vector3.up * (Mathf.Sin(Mathf.PI * (t + 0.04f)) * 26f + 4f) + side * Mathf.Sin((t + 0.04f) * Mathf.PI * 2f) * 30f;
                pk.Gate(gp, nx - gp, 7.5f);
            }

            // ---------- the world around the ride ----------
            Scenery.Hangar(root, A.PosAt(12f), A.Fwd[12]);
            Scenery.GiantTree(root, A, 60f, 28f);
            Scenery.MistLayer(root, A.PosAt(A.Length * 0.28f), 220f, 95f);
            Scenery.Canyon(root, A, A.Length * 0.33f, A.Length * 0.52f);
            Scenery.Arch(root, A, A.Length * 0.535f);
            Scenery.Crystal(root, A, A.Length * 0.86f);
            Scenery.Waterfall(root, B.PosAt(B.Length * 0.33f) + side * -42f + Vector3.up * 40f, 34f, 110f);
            Scenery.Birds(root, A.PosAt(A.Length * 0.4f) + Vector3.up * 30f, 26);
            Scenery.Birds(root, launch + flat * 180f, 20);
            // second half: cave, geyser, cliff wall, storm, sunset
            float sCave = 36f + 32f * Mathf.Deg2Rad * 160f;
            Scenery.Cave(root, C, sCave, sCave + 70f);
            Scenery.Geyser(root, C.PosAt(sCave + 70f + 20f + 25f));
            float sWall = sCave + 70f + 20f + 50f;
            Scenery.CliffWall(root, C, sWall, sWall + 34f * Mathf.Deg2Rad * 120f, 1f);
            float sStorm = C.Length * 0.6f;
            StormFrom = sStorm; StormTo = C.Length * 0.74f; SunsetFrom = C.Length * 0.74f;
            Scenery.StormClouds(root, C, sStorm, StormTo);

            Island(root, new Vector3(0f, 58f, 18f), 46f, true, true);                         // hangar island
            Island(root, A.PosAt(A.Length * 0.7f) + new Vector3(55f, -14f, 0f), 30f, true, false);
            Island(root, B.PosAt(B.Length * 0.35f) + side * -45f + Vector3.up * 30f, 34f, false, true);  // waterfall island
            Island(root, landStart + new Vector3(0f, -3f, 15f), 42f, true, true);              // landing island
            C.Eval(C.Length, out var cEnd, out var cf, out _);
            crownPos = cEnd;
            Island(root, cEnd + Vector3.down * 20f + cf * 20f, 34f, false, true);
            SkyCrown(root, cEnd, cf);
            for (int k = 0; k < 18; k++)
            {
                float ang = k * 47f, rad = 260f + (k % 4) * 120f;
                Vector3 cc = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * rad, 20f + (k * 37 % 110), Mathf.Sin(ang * Mathf.Deg2Rad) * rad + 350f);
                Island(root, cc, 12f + (k % 3) * 10f, k % 2 == 0, k % 3 == 0);
            }
            _ = iClimb; _ = iArch;
            Island(root, ArenaCentre + Vector3.down * 14f, 40f, false, false);
            return new[] { A, B, C, D };
        }

        /// Obstacles, reptiles and supply pods along First Light. Difficulty climbs ride by ride.
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1]; var C = r.Tracks[2];
            float L = A.Length;
            // ride A: gentle start, first lessons (jump, slide, dodge), then the canyon and camelbacks get busier
            hz.Add(0, 120f, Hazards.Kind.Barrier);
            pd.OnTrack(A, 132f, 0f, 2.4f, Pods.Kind.Shield);
            hz.Add(0, L * 0.36f, Hazards.Kind.Pillar, -1);
            hz.Add(0, L * 0.40f, Hazards.Kind.Pillar, 1);
            hz.Add(0, L * 0.44f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Stalker, 0, L * 0.49f, 1);
            hz.Add(0, L * 0.58f, Hazards.Kind.FallingBlock, -1);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.6f, 1);
            pd.OnTrack(A, L * 0.64f, 0f, 3.2f, Pods.Kind.Laser);         // high over the first camelback: needs airtime/jump
            hz.Add(0, L * 0.70f, Hazards.Kind.Blade);
            pd.OnTrack(A, L * 0.74f, 2f, 2.4f, Pods.Kind.Skin);            // the risky right lane
            hz.Add(0, L * 0.74f, Hazards.Kind.Pillar, -1);
            cr.Spawn(Creatures.Kind.Titan, 0, L * 0.8f, -1);
            hz.Add(0, L * 0.9f, Hazards.Kind.Barrier);
            {   // pods along the first sky dive, between the gates
                A.Eval(A.Length, out var ae, out var aF, out _);
                Vector3 fl = new Vector3(aF.x, 0f, aF.z).normalized, sd = Vector3.Cross(Vector3.up, fl);
                Vector3 bs = B.PosAt(0f);
                foreach (var (t, k) in new[] { (0.31f, Pods.Kind.Speed), (0.56f, Pods.Kind.Laser), (0.81f, Pods.Kind.Skin) })
                    pd.Spawn(Vector3.Lerp(ae, bs, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 30f + 4f) + sd * Mathf.Sin(t * Mathf.PI * 2f) * 34f, k);
            }
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.93f, -1);             // escorts and shoots during the first dive
            // ride B: the Triple Sky Loop, a pod inside every loop, an obstacle between loops 1 and 2
            for (int i = 0; i < B.LoopInfo.Count; i++)          // upside down at the top of each loop
                pd.OnTrack(B, B.LoopInfo[i].S0 + Mathf.PI * B.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Energy : i == 1 ? Pods.Kind.Laser : Pods.Kind.Speed);
            pd.OnTrack(B, B.LoopInfo.Count > 0 ? B.LoopInfo[B.LoopInfo.Count - 1].S0 + 2f * Mathf.PI * 15f + 30f : 300f, 2.2f, 3.3f, Pods.Kind.Ancient);   // hidden: right lane + jump
            if (B.LoopInfo.Count >= 2) hz.Add(1, B.LoopInfo[0].S0 + 2f * Mathf.PI * B.LoopInfo[0].R + 14f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Basilisk, 1, B.Length * 0.62f, -1);
            hz.Add(1, B.Length * 0.72f, Hazards.Kind.Geyser, 1);
            cr.Spawn(Creatures.Kind.Raptor, 1, B.Length * 0.8f, -1);       // escorts you into the sky dive and shoots
            // ride C: cave, geyser, wall-run, storm, sunset drop: the toughest stretch
            hz.Add(2, C.Length * 0.17f, Hazards.Kind.Overhead);
            hz.Add(2, C.Length * 0.21f, Hazards.Kind.Pillar, 1);
            cr.Spawn(Creatures.Kind.Fang, 2, C.Length * 0.28f, -1);
            pd.OnTrack(C, C.Length * 0.33f, 0f, 3.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Razor, 2, C.Length * 0.42f, 1);
            hz.Add(2, C.Length * 0.5f, Hazards.Kind.Blade);
            cr.Spawn(Creatures.Kind.Stalker, 2, C.Length * 0.56f, -1);
            hz.Add(2, C.Length * 0.64f, Hazards.Kind.FallingBlock, 1);
            hz.Add(2, C.Length * 0.68f, Hazards.Kind.FallingBlock, -1);
            cr.Spawn(Creatures.Kind.Raptor, 2, C.Length * 0.66f, 1);
            pd.OnTrack(C, C.Length * 0.8f, -2f, 2.4f, Pods.Kind.Energy);
            hz.Add(2, C.Length * 0.86f, Hazards.Kind.Gap);
            hz.Add(2, C.Length * 0.92f, Hazards.Kind.Barrier);
            // the loop landmarks
        }

        public const float ArenaRadius = 70f;
        public static Vector3 ArenaCentre;
        public static float StormFrom, StormTo, SunsetFrom;   // along ride C

        static Material rock, grass, stone, trunk, leaf, leaf2, water;

        static void Mats()
        {
            if (rock != null) return;
            rock = Gfx.Textured("Tex/mossrock", new Color(0.85f, 0.8f, 0.72f), 3f);
            grass = Gfx.Textured("Tex/grass", Color.white, 5f);
            stone = Gfx.Solid(new Color(0.82f, 0.71f, 0.52f), 0.25f);
            trunk = Gfx.Solid(new Color(0.42f, 0.3f, 0.2f), 0.2f);
            leaf = Gfx.Solid(new Color(0.2f, 0.55f, 0.27f), 0.25f);
            leaf2 = Gfx.Solid(new Color(0.3f, 0.66f, 0.3f), 0.25f);
            water = Gfx.Fade(new Color(0.85f, 0.95f, 1f, 0.75f));
        }

        /// Floating island: rock cone underneath, grassy top, palms and trees, a sandstone tower, optional waterfall.
        public static void Island(Transform root, Vector3 top, float r, bool waterfall, bool tower)
        {
            Mats();
            var g = new GameObject("Island").transform;
            g.SetParent(root, false);
            g.position = top;
            var cone = Gfx.Lathe(new[] { new Vector2(0f, -1.4f), new Vector2(0.35f, -1f), new Vector2(0.75f, -0.45f), new Vector2(1f, -0.08f), new Vector2(1.02f, 0f) }, 14);
            var rk = Gfx.MeshObj("Rock", cone, rock, g); rk.transform.localScale = new Vector3(r, r * 0.9f, r);
            Gfx.Prim(PrimitiveType.Cylinder, grass, g, new Vector3(0f, 0.3f, 0f), new Vector3(r * 2.05f, 0.6f, r * 2.05f));
            var rnd = new System.Random((int)(top.x * 13 + top.z * 7));
            int trees = Mathf.Clamp((int)(r / 3f), 3, 14);
            for (int i = 0; i < trees; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * r * 0.8f;
                Vector3 p = new Vector3(Mathf.Cos(a) * d, 0.6f, Mathf.Sin(a) * d);
                float h = 4f + (float)rnd.NextDouble() * 6f;
                if (!Scenery.TreeCard(g, p, h * 1.6f, i % 4 == 0 ? "Trees/blossom" : i % 4 == 1 ? "Trees/pine" : "Trees/lush", rnd))
                {
                    Gfx.Prim(PrimitiveType.Cylinder, trunk, g, p + Vector3.up * h * 0.5f, new Vector3(0.6f, h * 0.5f, 0.6f));
                    Gfx.Prim(PrimitiveType.Sphere, i % 2 == 0 ? leaf : leaf2, g, p + Vector3.up * h, Vector3.one * (3.5f + (float)rnd.NextDouble() * 3f));
                }
            }
            if (tower)
            {
                Vector3 p = new Vector3(r * 0.35f, 0.6f, -r * 0.3f);
                Gfx.Prim(PrimitiveType.Cube, stone, g, p + Vector3.up * 5f, new Vector3(7f, 10f, 7f));
                Gfx.Prim(PrimitiveType.Cube, stone, g, p + Vector3.up * 12f, new Vector3(5f, 4f, 5f));
                Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Gfx.Gold, 0.7f, 0.9f), g, p + Vector3.up * 14.4f, new Vector3(5.4f, 0.6f, 5.4f));
            }
            if (waterfall)
            {
                var w = Gfx.Prim(PrimitiveType.Quad, water, g, new Vector3(0f, -r * 0.9f, -r * 0.98f), new Vector3(r * 0.35f, r * 1.9f, 1f));
                w.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var mist = Gfx.Prim(PrimitiveType.Sphere, Gfx.Fade(new Color(1f, 1f, 1f, 0.35f)), g, new Vector3(0f, -r * 1.85f, -r), new Vector3(r * 0.6f, r * 0.25f, r * 0.6f));
                _ = mist;
            }
        }

        /// The Sky Crown: a huge gold ring standing across the end of the track. Running through it lights it up
        /// and finishes the stage.
        public static void SkyCrown(Transform root, Vector3 pos, Vector3 fwd)
        {
            var g = new GameObject("SkyCrown").transform;
            g.SetParent(root, false);
            g.SetPositionAndRotation(pos + Vector3.up * 2f, Quaternion.LookRotation(new Vector3(fwd.x, 0f, fwd.z).normalized, Vector3.up));
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.35f);
            Gfx.MeshObj("Ring", Gfx.Torus(7f, 0.9f, 56, 12), gold, g);
            Gfx.MeshObj("Glow", Gfx.Torus(6.4f, 0.18f, 56, 6), Gfx.Glow(new Color(1f, 0.95f, 0.7f)), g);
            var spike = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 1f) }, 6);
            for (int i = -3; i <= 3; i++)
            {
                var s = Gfx.MeshObj("Spike", spike, gold, g);
                s.transform.localPosition = new Vector3(i * 1.7f, 7.4f - Mathf.Abs(i) * 0.35f, 0f);
                s.transform.localScale = new Vector3(0.9f, i == 0 ? 4.5f : Mathf.Abs(i) % 2 == 1 ? 2.6f : 3.4f, 0.9f);
            }
            for (int i = -1; i <= 1; i++)
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Teal), g, new Vector3(i * 3.4f, i == 0 ? 12.4f : 10.6f, 0f), Vector3.one * 1.1f);
        }

        public static void Sky(Transform root)
        {
            // The painted 360 Sky Isles panorama (our own art) wrapped all around; procedural sky as a fallback.
            Material sky;
            var pano = Resources.Load<Texture2D>("NabzSky");
            var panoShader = Shader.Find("Skybox/Panoramic");
            if (pano != null && panoShader != null)
            {
                sky = new Material(panoShader);
                sky.SetTexture("_MainTex", pano);
                sky.SetFloat("_Mapping", 1f);
                sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.12f);
                sky.SetFloat("_Rotation", 200f);
                sky.SetColor("_Tint", new Color(0.52f, 0.52f, 0.55f));
            }
            else
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                sky.SetFloat("_SunSize", 0.05f);
                sky.SetFloat("_AtmosphereThickness", 0.75f);
                sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.95f));
                sky.SetColor("_GroundColor", new Color(0.18f, 0.45f, 0.62f));
                sky.SetFloat("_Exposure", 1.25f);
            }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.75f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.72f, 0.75f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.4f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.86f, 0.97f);
            RenderSettings.fogStartDistance = 350f; RenderSettings.fogEndDistance = 2200f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.35f; sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.None;
            RenderSettings.sun = sun;
            sun.transform.rotation = Quaternion.Euler(32f, 160f, 0f);   // sun behind the rider: the ride ahead is front-lit
            RenderSettings.sun = sun;

            var sea = Gfx.Prim(PrimitiveType.Plane, Gfx.Solid(new Color(0.12f, 0.55f, 0.72f), 0.92f), root, Vector3.zero, new Vector3(600f, 1f, 600f));
            sea.name = "Sea";
            var cloud = Gfx.Solid(Color.white, 0.1f, 0f, new Color(0.55f, 0.58f, 0.62f));
            var rnd = new System.Random(11);
            for (int i = 0; i < 40; i++)
            {
                Vector3 c = new Vector3((float)rnd.NextDouble() * 2400f - 1200f, 40f + (float)rnd.NextDouble() * 160f, (float)rnd.NextDouble() * 2400f - 900f);
                if (Mathf.Abs(c.x) < 80f && c.z < 600f) c.x += 160f;    // keep the ride line clear
                for (int k = 0; k < 4; k++)
                    Gfx.Prim(PrimitiveType.Sphere, cloud, root, c + new Vector3(k * 14f - 20f, (k % 2) * 5f, (k % 3) * 8f), new Vector3(34f, 14f, 26f) * (0.7f + (float)rnd.NextDouble() * 0.6f));
            }
        }
    }
}

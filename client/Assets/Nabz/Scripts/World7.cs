using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 7, Fractured Dimension: stage "DREAMFALL". Reality has cracked into mirrors and dreams.
    /// Ride A: a crystal corridor, the Prism Triple Loop, then the MIRROR LAKE: the track dives through the water's
    /// surface into the reflected world (everything upside down, the sky below you), and climbs back out. It launches
    /// you through DOORS IN THE SKY: each door you fly through shifts the colour of the whole dream.
    /// Ride B: floating stairs, GRAVITY FLIPS (the track rolls you upside down beneath upside-down castles), dream
    /// bridges that blink in and out (jump the gaps), giant clocks whose hands sweep the track, then the leap to the
    /// clock-tower circuit where the PRISM LEVIATHAN hunts you.
    public static class World7
    {
        public const float ArenaRadius = 150f;
        public static Vector3 ArenaCentre;
        public static readonly float[] Gaps = { 380f, 70f };
        public static float MirrorFrom, MirrorTo, FlipFrom, FlipTo, ClockFrom;
        public static Vector3 GlideFrom, GlideTo, GlideSide;
        public const float LakeY = 40f;
        static readonly Color Prism = new Color(0.75f, 0.55f, 1f), Teal = new Color(0.4f, 1f, 0.95f), Rose = new Color(1f, 0.5f, 0.8f);
        public static readonly List<Vector3> Doors = new List<Vector3>();

        public static Vector3 GlideAt(float t) => Vector3.Lerp(GlideFrom, GlideTo, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 30f) + GlideSide * Mathf.Sin(t * Mathf.PI * 3f) * 18f;

        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd, Gear gear, SpeedFX fx, Transform root)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1];
            float L = A.Length, LB = B.Length;
            pd.OnTrack(A, 50f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, 120f, -1);                    // mirror stalkers
            hz.Add(0, 160f, Hazards.Kind.Pillar, 1);
            for (int i = 0; i < A.LoopInfo.Count; i++) pd.OnTrack(A, A.LoopInfo[i].S0 + Mathf.PI * A.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Energy : i == 1 ? Pods.Kind.Speed : Pods.Kind.Skin);
            cr.Spawn(Creatures.Kind.Raptor, 0, MirrorFrom + 10f, 1);           // a prism ray swims the mirror
            hz.Add(0, MirrorFrom + 60f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Fang, 0, MirrorTo + 30f, -1);             // dream foxes
            pd.OnTrack(A, L * 0.88f, 2.2f, 3f, Pods.Kind.Laser);
            hz.Add(1, 40f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Titan, 1, 90f, 1);                         // a rune golem on the stairs
            for (float s = FlipFrom + 20f; s < FlipTo - 10f; s += 45f) hz.Add(1, s, Hazards.Kind.Gap);   // the blinking dream bridges
            cr.Spawn(Creatures.Kind.Razor, 1, FlipTo + 20f, -1);
            cr.Spawn(Creatures.Kind.Basilisk, 1, ClockFrom + 60f, 1);         // a prism serpent
            pd.OnTrack(B, LB - 40f, -2.2f, 3.2f, Pods.Kind.Ancient);
            for (int k = 0; k < 3; k++) gear.Spawn(GlideAt(0.2f + k * 0.3f) + GlideSide * 9f + Vector3.up * 4f, Gear.Kind.Wings);
            gear.OnTrack(A, MirrorFrom + 40f, 0f, 2.4f, Gear.Kind.Boots);
            gear.OnTrack(B, FlipFrom + 60f, 0f, 3.2f, Gear.Kind.Gloves);
            gear.OnTrack(B, LB * 0.8f, 0f, 2.4f, Gear.Kind.Heart);
            Creatures.OnKilled = (pos, kind) => { if (kind == Creatures.Kind.Raptor && Gear.I != null) Gear.I.Spawn(pos + Vector3.up, Gear.Kind.Gloves); };
            fx.Wall(root, 1, LB - 70f);
            var dream = new GameObject("DreamShift").AddComponent<DreamShift>(); dream.rider = r; dream.fx = fx;
            Rider.FlightAccel = dream.Accel;
            var clocks = new GameObject("ClockHands").AddComponent<ClockHands>(); clocks.rider = r;
            for (float s = ClockFrom; s < LB - 90f; s += 80f) clocks.Add(root, 1, s);
            CinderMonk.Place(root, r, 0, 30f, "Ahh, you came through the fire.\\nHere, the water is a door.\\nRide into your reflection.");
            CinderMonk.Place(root, r, 1, FlipFrom - 30f, "Up is a habit, not a law.\\nWhen the bridge forgets itself, jump.");
            CinderMonk.Place(root, r, 1, ClockFrom - 30f, "The clocks cut the hours.\\nJump the hands as they sweep.");
        }

        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            Doors.Clear();
            // ================= RIDE A: THE MIRROR LAKE =================
            var a = new TrackBuilder(new Vector3(0f, 140f, 0f), Vector3.forward);
            a.Run(30f)                                   // 1 the crystal corridor
             .Boost(25f, 14f)
             .Drop(70f, 50f, 6f, 6f)
             .Loop(24f, 10f)                             // 2 the Prism Triple Loop
             .Loop(20f, 8f)
             .Loop(16f, 6f)
             .Turn(-90f, 55f, 40f, -10f);
            a.Drop(70f, a.Cursor.y - (LakeY + 4f), 4f, 999f);   // 3 down to the mirror lake
            MirrorFrom = a.Dist;
            a.Drop(50f, 34f, 2f, 999f)                   // 4 THROUGH THE SURFACE into the reflection
             .Turn(120f, 60f, 30f, 0f)
             .Hill(50f, 14f);
            a.Run(50f, LakeY + 4f - a.Cursor.y);         // 5 climb back out
            MirrorTo = a.Dist;
            a.Turn(70f, 50f, 40f, 10f)
             .Run(60f, 36f);                             // 6 launch into the doors in the sky
            var A = a.Build(true);

            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized, side = Vector3.Cross(Vector3.up, flat);
            Vector3 landB = launch + flat * Gaps[0] - Vector3.up * 20f + side * 30f;
            GlideFrom = launch; GlideTo = landB; GlideSide = side;

            // ================= RIDE B: THE UPSIDE-DOWN =================
            var b = new TrackBuilder(landB, flat);
            b.Run(36f)
             .Hill(40f, 10f)                             // 7 floating stairs
             .Run(40f, 18f)
             .Turn(90f, 45f, 50f, 0f);
            FlipFrom = b.Dist;
            b.Roll(70f, 0.5f)                            // 8 GRAVITY FLIPS: upside down...
             .Run(60f)
             .Roll(70f, 0.5f)                            //   ...and back
             .Run(30f);
            FlipTo = b.Dist;
            b.Turn(-100f, 50f, 45f, -6f);
            ClockFrom = b.Dist;
            b.Run(200f, -20f)                            // 9 the giant clocks
             .Loop(20f, 8f)
             .Boost(30f, 22f)                            // 10 the prism wall
             .Run(50f, 0f)
             .Run(34f, 16f);                             // 11 leap to the clock-tower circuit
            var B = b.Build(false);
            B.GapJump = true;

            B.Eval(B.Length, out var bEnd, out var bf, out _);
            Vector3 bfl = new Vector3(bf.x, 0f, bf.z).normalized;
            Vector3 arenaStart = bEnd + bfl * Gaps[1] + Vector3.up * 6f;
            var arb = new TrackBuilder(arenaStart, bfl);
            arb.Turn(360f, ArenaRadius, 22f, 0f);
            var C = arb.Build(false);
            C.Loops = true;
            ArenaCentre = arenaStart + Vector3.Cross(Vector3.up, bfl) * ArenaRadius;

            TrackMesh.Build(A, root, "MirrorLake_A");
            TrackMesh.Build(B, root, "UpsideDown_B");
            TrackMesh.Build(C, root, "ClockCircuit");

            pk.PearlRun(A, 6f, MirrorFrom, 1, 3f);
            pk.PearlRun(A, MirrorFrom, MirrorTo, 2, 2.6f);
            pk.StarCore(A.PosAt((MirrorFrom + MirrorTo) * 0.5f) + Vector3.up * 2.5f);
            pk.PearlRun(B, 10f, FlipFrom, 0, 3f);
            pk.PearlRun(B, FlipFrom, FlipTo, 1, 2.4f);
            pk.PearlRun(B, ClockFrom, B.Length - 20f, 2, 3f);
            pk.StarCore(B.PosAt(FlipTo - 20f) + Vector3.up * 2.5f);
            foreach (var T in new[] { A, B })
                for (float s = 140f; s < T.Length - 90f; s += 100f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 9; g++)
            {
                float t = g / 10f; Vector3 gp = GlideAt(t), nx = GlideAt(t + 0.01f);
                pk.Gate(gp, nx - gp, 8f);
                if (g % 2 == 1) { SkyDoor(root, gp, nx - gp); Doors.Add(gp); } else pk.PearlArc(gp, nx - gp);
            }

            MirrorLake(root, A);
            Dreamscape(root, A, B);
            ClockTower(root, ArenaCentre);
            World1.SkyCrown(root, bEnd, bf);
            crownPos = bEnd;
            return new[] { A, B, C };
        }

        // ------------------------------------------------------------------ sky
        static Material sky; static Light sun;
        public static void Sky(Transform root)
        {
            var pano = Resources.Load<Texture2D>("NabzDream");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh); sky.SetTexture("_MainTex", pano); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.1f); sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            }
            else { sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint", Prism); sky.SetFloat("_Exposure", 1f); }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 300f; RenderSettings.fogEndDistance = 2000f;
            sun = new GameObject("DreamLight").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(32f, 20f, 0f);
            RenderSettings.sun = sun;
            Palette(0);
        }

        /// The doors in the sky each repaint the dream.
        public static void Palette(int i)
        {
            Color[] tint = { new Color(0.62f, 0.55f, 0.78f), new Color(0.45f, 0.7f, 0.78f), new Color(0.78f, 0.52f, 0.65f), new Color(0.7f, 0.68f, 0.5f), new Color(0.5f, 0.55f, 0.85f) };
            Color c = tint[i % tint.Length];
            RenderSettings.ambientSkyColor = c * 1.25f; RenderSettings.ambientEquatorColor = c * 1.05f; RenderSettings.ambientGroundColor = c * 0.8f;
            RenderSettings.fogColor = c * 1.1f;
            if (sun) { sun.color = Color.Lerp(Color.white, c, 0.4f); sun.intensity = 1.15f; }
            if (sky && sky.HasProperty("_Tint")) sky.SetColor("_Tint", c * 0.82f);
        }

        /// The mirror lake: a polished, half-see-through surface; under it the reflected world (sky below, castles
        /// hanging down). The track pierces it.
        static void MirrorLake(Transform root, TrackPath A)
        {
            Vector3 c = A.PosAt((MirrorFrom + MirrorTo) * 0.5f); c.y = LakeY;
            var water = Gfx.Prim(PrimitiveType.Plane, Gfx.Fade(new Color(0.75f, 0.85f, 1f, 0.35f)), root, c, new Vector3(120f, 1f, 120f));
            water.name = "MirrorLake";
            var m = water.GetComponent<Renderer>().sharedMaterial; m.SetFloat("_Smoothness", 1f); m.SetFloat("_Cull", 0f);
            var under = Gfx.Prim(PrimitiveType.Plane, Gfx.Glow(new Color(0.25f, 0.2f, 0.45f)), root, c - Vector3.up * 120f, new Vector3(120f, 1f, 120f));
            under.name = "ReflectedSky";
            Gfx.MeshObj("LakeRim", Gfx.Torus(560f, 3f, 128, 8), Gfx.Glow(Teal), root).transform.position = c;
            var rnd = new System.Random(77);
            var crystal = Gfx.Solid(new Color(0.85f, 0.9f, 1f), 0.98f, 0.2f, new Color(0.25f, 0.2f, 0.5f)); crystal.SetFloat("_Cull", 0f);
            for (int i = 0; i < 40; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 60f + (float)rnd.NextDouble() * 480f;
                Vector3 p = c + new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d);
                float h = 15f + (float)rnd.NextDouble() * 60f;
                for (int k = -1; k <= 1; k += 2)
                {   // each crystal spire and its mirror twin below the surface
                    var sp = new GameObject("Spire"); sp.transform.SetParent(root, false);
                    sp.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    sp.AddComponent<MeshRenderer>().sharedMaterial = crystal;
                    sp.transform.position = p; sp.transform.localScale = new Vector3(h * 0.25f, h * k, h * 0.25f);
                }
            }
            if (Models.Place(root, "dream_castle", 140f, c + new Vector3(260f, -8f, 180f), 30f, true, 0.6f, new Color(0.25f, 0.2f, 0.4f)) is GameObject up)
            {
                var down = Object.Instantiate(up, root); down.transform.position = c + new Vector3(260f, 8f, 180f); down.transform.localScale = Vector3.Scale(up.transform.localScale, new Vector3(1f, -1f, 1f));
            }
        }

        static void SkyDoor(Transform root, Vector3 at, Vector3 dir)
        {
            var g = new GameObject("SkyDoor").transform; g.SetParent(root, false);
            g.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z).normalized, Vector3.up));
            var frame = Gfx.Solid(new Color(0.95f, 0.9f, 1f), 0.9f, 0.6f, Prism * 0.4f);
            Gfx.Prim(PrimitiveType.Cube, frame, g, new Vector3(-8f, 0f, 0f), new Vector3(1.2f, 20f, 1.2f));
            Gfx.Prim(PrimitiveType.Cube, frame, g, new Vector3(8f, 0f, 0f), new Vector3(1.2f, 20f, 1.2f));
            Gfx.Prim(PrimitiveType.Cube, frame, g, new Vector3(0f, 10f, 0f), new Vector3(17.2f, 1.2f, 1.2f));
            Gfx.Prim(PrimitiveType.Cube, frame, g, new Vector3(0f, -10f, 0f), new Vector3(17.2f, 1.2f, 1.2f));
            var leaf = Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.55f, 0.35f, 0.75f), 0.6f, 0f, Rose * 0.3f), g, new Vector3(-8f, 0f, 3f), new Vector3(0.4f, 19f, 7f));
            leaf.transform.localRotation = Quaternion.Euler(0f, -60f, 0f);
            Gfx.Prim(PrimitiveType.Quad, Gfx.Additive(new Color(0.6f, 0.9f, 1f, 0.25f)), g, Vector3.zero, new Vector3(15f, 19f, 1f));
        }

        static void Dreamscape(Transform root, TrackPath A, TrackPath B)
        {
            var rnd = new System.Random(55);
            var stone = Gfx.Textured("Tex/ice", new Color(0.85f, 0.8f, 1f), 2f);
            var glow = Gfx.Glow(Teal); var glow2 = Gfx.Glow(Rose);
            // floating islands and stairs that go nowhere
            for (int i = 0; i < 60; i++)
            {
                var T = i % 2 == 0 ? A : B;
                float s = (float)rnd.NextDouble() * T.Length;
                Vector3 p = T.PosAt(s) + new Vector3((float)rnd.NextDouble() * 240f - 120f, (float)rnd.NextDouble() * 80f - 30f, (float)rnd.NextDouble() * 240f - 120f);
                if ((p - T.PosAt(s)).magnitude < 25f) continue;
                if (i % 3 == 0)
                {
                    for (int k = 0; k < 8; k++) Gfx.Prim(PrimitiveType.Cube, stone, root, p + new Vector3(k * 3f, k * 1.6f, k * 1.2f), new Vector3(5f, 0.8f, 3f)).AddComponent<Bob>().amp = 0.6f;
                }
                else
                {
                    var isl = Gfx.MeshObj("Island", Gfx.Lathe(new[] { new Vector2(0f, -1f), new Vector2(0.6f, -0.6f), new Vector2(1f, 0f), new Vector2(0f, 0.05f) }, 9), stone, root);
                    float w = 8f + (float)rnd.NextDouble() * 18f;
                    isl.transform.position = p; isl.transform.localScale = new Vector3(w, w * 0.9f, w);
                    isl.AddComponent<Bob>().amp = 1.2f;
                    Scenery.TreeCard(root, p + Vector3.up * w * 0.05f, w * 0.9f, "Trees/glowtree", rnd);
                }
            }
            // upside-down castles hanging over the gravity flips
            for (int k = 0; k < 3; k++)
            {
                float s = Mathf.Lerp(FlipFrom, FlipTo, (k + 0.5f) / 3f);
                B.Eval(s, out var p, out var f, out _);
                var side = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                var cst = Models.Place(root, "dream_castle", 60f, p + Vector3.up * 70f + side * (k - 1) * 50f, k * 70f, true, 0.6f, new Color(0.2f, 0.15f, 0.35f));
                if (cst) { cst.transform.localScale = Vector3.Scale(cst.transform.localScale, new Vector3(1f, -1f, 1f)); cst.transform.position += Vector3.up * 40f; }
            }
            // giant clocks standing over ride B
            for (float s = ClockFrom; s < B.Length - 90f; s += 80f)
            {
                B.Eval(s, out var p, out var f, out _);
                var side = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                var face = new GameObject("GiantClock").transform; face.SetParent(root, false);
                face.SetPositionAndRotation(p + side * 40f + Vector3.up * 20f, Quaternion.LookRotation(-side, Vector3.up));
                Gfx.MeshObj("Rim", Gfx.Torus(22f, 1.2f, 64, 8), Gfx.Solid(new Color(0.95f, 0.8f, 0.4f), 0.9f, 1f, new Color(0.3f, 0.2f, 0.05f)), face).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Gfx.Prim(PrimitiveType.Cylinder, Gfx.Fade(new Color(0.9f, 0.95f, 1f, 0.5f)), face, Vector3.zero, new Vector3(43f, 0.2f, 43f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int h = 0; h < 12; h++)
                {
                    float an = h * 30f * Mathf.Deg2Rad;
                    Gfx.Prim(PrimitiveType.Cube, h % 3 == 0 ? glow2 : glow, face, new Vector3(Mathf.Sin(an) * 18f, Mathf.Cos(an) * 18f, -0.5f), new Vector3(1.2f, 3f, 0.4f)).transform.localRotation = Quaternion.Euler(0f, 0f, -h * 30f);
                }
                var hand = new GameObject("Hand").transform; hand.SetParent(face, false);
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.5f)), hand, new Vector3(0f, 8f, -1f), new Vector3(1f, 16f, 0.4f));
                hand.gameObject.AddComponent<Twirl>().speed = -40f;
            }
            // shards of broken sky drifting everywhere
            var shard = Gfx.Additive(new Color(0.7f, 0.85f, 1f, 0.5f));
            for (int i = 0; i < 90; i++)
            {
                var T = i % 2 == 0 ? A : B;
                Vector3 p = T.PosAt((float)rnd.NextDouble() * T.Length) + new Vector3((float)rnd.NextDouble() * 300f - 150f, (float)rnd.NextDouble() * 120f - 20f, (float)rnd.NextDouble() * 300f - 150f);
                var q = Gfx.Prim(PrimitiveType.Quad, shard, root, p, new Vector3(4f + (float)rnd.NextDouble() * 8f, 6f + (float)rnd.NextDouble() * 10f, 1f));
                q.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f, 0f);
                q.AddComponent<Spin>().speed = 6f + (float)rnd.NextDouble() * 10f;
            }
        }

        static void ClockTower(Transform root, Vector3 c)
        {
            var g = new GameObject("ClockTower").transform; g.SetParent(root, false); g.position = c + Vector3.down * 40f;
            var stone = Gfx.Textured("Tex/ice", new Color(0.8f, 0.75f, 1f), 2f);
            Gfx.Prim(PrimitiveType.Cylinder, stone, g, new Vector3(0f, 45f, 0f), new Vector3(30f, 45f, 30f));
            Gfx.MeshObj("TowerClock", Gfx.Torus(40f, 2f, 96, 8), Gfx.Glow(new Color(1f, 0.85f, 0.5f)), g).transform.localPosition = Vector3.up * 110f;
            var hand = new GameObject("TowerHand").transform; hand.SetParent(g, false); hand.localPosition = Vector3.up * 110f;
            hand.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Teal), hand, new Vector3(0f, 18f, 0f), new Vector3(2f, 36f, 1f));
            hand.gameObject.AddComponent<Twirl>().speed = 20f;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Prism), g, Vector3.up * 110f, Vector3.one * 8f);
            for (int k = 0; k < 6; k++)
            {
                var ring = Gfx.MeshObj("DreamRing", Gfx.Torus(70f + k * 12f, 0.5f, 128, 6), Gfx.Glow(k % 2 == 0 ? Teal : Rose), g);
                ring.transform.localPosition = Vector3.up * (30f + k * 14f); ring.transform.localRotation = Quaternion.Euler(80f + k * 4f, k * 30f, 0f);
                ring.AddComponent<Twirl>().speed = 6f + k * 2f;
            }
        }
    }

    /// Flying through a sky door repaints the dream; inside the mirror lake the world turns over (fog and light
    /// invert to the reflected sky), and there is an updraft along the glide's line.
    public class DreamShift : MonoBehaviour
    {
        public Rider rider; public SpeedFX fx; int palette; bool under; float toastT;
        readonly HashSet<int> passed = new HashSet<int>();
        void Update()
        {
            Rider.Glide = rider.TrackIndex == 0 && rider.State == Rider.Mode.Fly;
            for (int i = 0; i < World7.Doors.Count; i++)
                if (!passed.Contains(i) && (World7.Doors[i] - rider.transform.position).sqrMagnitude < 12f * 12f)
                {
                    passed.Add(i); palette++; World7.Palette(palette);
                    Hud.Toast("THROUGH THE DOOR!  The dream changes", 1.2f); Sfx.Play(Sfx.Chime, 1f, 1.3f); NabzInput.Rumble(0.5f, 0.15f);
                }
            bool u = rider.transform.position.y < World7.LakeY - 1f && rider.TrackIndex == 0;
            if (u != under)
            {
                under = u;
                Hud.Toast(u ? "INTO THE REFLECTION!  The sky is beneath you" : "BACK THROUGH THE MIRROR!", 1.6f);
                Sfx.Play(Sfx.Whoosh, 1f, u ? 0.5f : 1.4f); NabzInput.Rumble(0.8f, 0.25f);
                RenderSettings.fogColor = u ? new Color(0.2f, 0.18f, 0.4f) : new Color(0.68f, 0.6f, 0.85f);
                RenderSettings.ambientSkyColor = u ? new Color(0.35f, 0.4f, 0.7f) : new Color(0.78f, 0.7f, 0.95f);
                if (!u) World7.Palette(palette);
            }
        }
        public float Accel(Vector3 pos)
        {
            if (rider.TrackIndex != 0) return 0f;
            float bd = float.MaxValue;
            for (int i = 0; i <= 40; i++) { float d = (World7.GlideAt(i / 40f) - pos).sqrMagnitude; if (d < bd) bd = d; }
            if (bd > 10f * 10f) return 0f;
            fx?.Add(Time.deltaTime * 0.12f);
            toastT -= Time.deltaTime;
            if (toastT <= 0f) { toastT = 6f; Hud.Toast("DREAM CURRENT!", 0.8f); }
            return 7f;
        }
    }

    /// The giant clocks' hands sweep across the track: jump them as they pass.
    public class ClockHands : MonoBehaviour
    {
        public Rider rider;
        class Hand { public int track; public float s; public Transform pivot; public float ang; bool hit; public bool Hit { get => hit; set => hit = value; } }
        readonly List<Hand> hands = new List<Hand>();
        public void Add(Transform root, int track, float s)
        {
            var T = rider.Tracks[track];
            T.Eval(s, out var p, out var f, out var u);
            var pv = new GameObject("SweepHand").transform; pv.SetParent(root, false); pv.position = p + u * 0.6f;
            pv.rotation = Quaternion.LookRotation(f, u);
            var arm = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.5f)), pv, new Vector3(0f, 0f, 0f), new Vector3(14f, 0.5f, 0.6f));
            arm.name = "Arm";
            hands.Add(new Hand { track = track, s = s, pivot = pv, ang = Random.value * 360f });
        }
        void Update()
        {
            foreach (var h in hands)
            {
                h.ang += 90f * Time.deltaTime;
                // the hand rocks across the track like a pendulum, lying flat for a moment in each swing
                float sw = Mathf.Sin(h.ang * Mathf.Deg2Rad);
                h.pivot.GetChild(0).localPosition = new Vector3(sw * 12f, 0f, 0f);
                if (rider == null || rider.TrackIndex != h.track || rider.State != Rider.Mode.Track) continue;
                if (Mathf.Abs(rider.S - h.s) < 1.2f)
                {
                    if (!h.Hit && rider.JumpH < 0.8f && Mathf.Abs(rider.Lat - sw * 12f) < 7f) { h.Hit = true; rider.Hurt("The clock hand swept you!  Jump it with A"); }
                }
                else if (Mathf.Abs(rider.S - h.s) > 20f) h.Hit = false;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 6, Inferno Core: stage "FORGE OF AGES". Time is broken: the Forge melted three ancient ages together.
    /// THE HEARTBEAT: every 10 seconds the whole realm flips between BURN and FREEZE, with a flash of the third age
    /// between them. BURN is ancient Egypt (gold, pyramids, sun discs) and lava; FREEZE is ancient Japan (red gates,
    /// pagodas, fire blossoms) and ice; the flash between is ancient Greece (marble columns, lightning). The track
    /// glows lava-orange or ice-blue with the beat, and the beat's hazards switch lanes: fire geysers on the LEFT in
    /// Burn, ice spikes on the RIGHT in Freeze. Ride A: the spine of a sleeping titan, racing your EMBER ECHO to the
    /// shrine, then a thermal glide over the lava sea. Ride B: the titan WAKES, the ASH STORM (ride by feel), the
    /// double loop, then the chase of the FORGE LEVIATHAN in its armour of three ages. The CINDER MONK speaks in riddles.
    public static class World6
    {
        public const float ArenaRadius = 150f;
        public static Vector3 ArenaCentre;
        public static readonly float[] Gaps = { 420f, 70f };
        public static float RaceFrom, RaceTo, StormFrom, StormTo;
        public static Vector3 GlideFrom, GlideTo, GlideSide;
        static readonly Color Lava = new Color(1f, 0.42f, 0.08f), Frost = new Color(0.45f, 0.85f, 1f), Gold = new Color(1f, 0.8f, 0.3f), Crimson = new Color(0.85f, 0.12f, 0.1f);
        public static readonly List<GameObject>[] Eras = { new List<GameObject>(), new List<GameObject>(), new List<GameObject>() };  // 0 Japan, 1 Egypt, 2 Greece
        public static Transform Titan;

        public static Vector3 GlideAt(float t) => Vector3.Lerp(GlideFrom, GlideTo, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 26f) + GlideSide * Mathf.Sin(t * Mathf.PI * 2f) * 26f;

        // ------------------------------------------------------------------ encounters
        public static void Encounters(Rider r, Hazards hz, Creatures cr, Pods pd, Gear gear, SpeedFX fx, Transform root)
        {
            var A = r.Tracks[0]; var B = r.Tracks[1];
            float L = A.Length, LB = B.Length;
            pd.OnTrack(A, 60f, 0f, 2.4f, Pods.Kind.Shield);
            cr.Spawn(Creatures.Kind.Stalker, 0, 140f, 1);                      // ember panthers
            hz.Add(0, 175f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Fang, 0, 230f, -1);                        // ash jackals in samurai armour
            if (A.LoopInfo.Count > 0) pd.OnTrack(A, A.LoopInfo[0].S0 + Mathf.PI * A.LoopInfo[0].R, 0f, 2f, Pods.Kind.Energy);
            cr.Spawn(Creatures.Kind.Raptor, 0, RaceFrom - 20f, 1);             // a magma drake over the race
            hz.Add(0, RaceFrom + 50f, Hazards.Kind.Overhead);
            cr.Spawn(Creatures.Kind.Razor, 0, RaceTo - 30f, -1);
            pd.OnTrack(A, L * 0.9f, 2.2f, 3f, Pods.Kind.Laser);
            cr.Spawn(Creatures.Kind.Raptor, 0, L * 0.95f, -1);
            hz.Add(1, 50f, Hazards.Kind.Barrier);
            cr.Spawn(Creatures.Kind.Titan, 1, 120f, 1);                        // an infernal giant
            hz.Add(1, StormFrom + 20f, Hazards.Kind.FallingBlock, 1);          // the waking titan shakes rocks loose
            hz.Add(1, StormFrom + 60f, Hazards.Kind.Pillar, -1);
            cr.Spawn(Creatures.Kind.Basilisk, 1, StormFrom + 100f, 1);         // a frost wyrm in the ash
            hz.Add(1, StormFrom + 130f, Hazards.Kind.FallingBlock, -1);
            for (int i = 0; i < B.LoopInfo.Count; i++) pd.OnTrack(B, B.LoopInfo[i].S0 + Mathf.PI * B.LoopInfo[i].R, 0f, 2f, i == 0 ? Pods.Kind.Speed : Pods.Kind.Skin);
            pd.OnTrack(B, LB - 40f, -2.2f, 3.2f, Pods.Kind.Ancient);
            // gear: the race shrine, the glide's updrafts, the storm
            for (int k = 0; k < 3; k++) gear.Spawn(GlideAt(0.25f + k * 0.25f) + GlideSide * 10f + Vector3.up * 4f, Gear.Kind.Wings);
            gear.OnTrack(A, RaceFrom + 90f, 2.2f, 2.4f, Gear.Kind.Boots);
            gear.OnTrack(B, StormFrom + 80f, 0f, 3.2f, Gear.Kind.Gloves);
            gear.OnTrack(B, LB * 0.75f, 0f, 2.4f, Gear.Kind.Heart);
            Creatures.OnKilled = (pos, kind) => { if (kind == Creatures.Kind.Raptor && Gear.I != null) Gear.I.Spawn(pos + Vector3.up, Gear.Kind.Gloves); };
            // the heartbeat hazards: fire geysers (left lane) live in BURN, ice spikes (right lane) live in FREEZE
            var beat = new GameObject("Heartbeat").AddComponent<Heartbeat>();
            beat.rider = r;
            for (float s = 90f; s < L - 80f; s += 70f) beat.AddPair(root, 0, s);
            for (float s = 60f; s < LB - 60f; s += 75f) if (s < StormFrom - 10f || s > StormTo + 10f) beat.AddPair(root, 1, s);
            fx.Wall(root, 1, LB - 60f);
            var echo = new GameObject("EmberEcho").AddComponent<EmberEcho>();
            echo.rider = r; echo.from = RaceFrom; echo.to = RaceTo; echo.Build();
            var storm = new GameObject("AshStorm").AddComponent<AshStorm>(); storm.rider = r; storm.hz = hz;
            var glide = new GameObject("ThermalGlide").AddComponent<ThermalGlide>(); glide.rider = r; glide.fx = fx;
            Rider.FlightAccel = glide.Accel;
            CinderMonk.Place(root, r, 0, 30f, "I am the Cinder Monk.\\nWhen the heart BURNS, the left lane burns.\\nWhen it FREEZES, the right lane freezes.");
            CinderMonk.Place(root, r, 0, RaceFrom - 30f, "Your own fire runs beside you.\\nBeat your Ember Echo to the shrine.");
            CinderMonk.Place(root, r, 1, StormFrom - 30f, "In the ash you will not see.\\nFeel the heat in your hands.\\nThe crystal hum is the safe side.");
            CinderMonk.Place(root, r, 1, LB - 120f, "The serpent wears three ages.\\nBreak them one by one,\\nand time will heal.");
        }

        // ------------------------------------------------------------------ the rides
        public static TrackPath[] Build(Transform root, Pickups pk, Drones dr, out Vector3 crownPos)
        {
            for (int e = 0; e < 3; e++) Eras[e].Clear();
            // ================= RIDE A: THE TITAN'S SPINE =================
            var a = new TrackBuilder(new Vector3(0f, 160f, 0f), Vector3.forward);
            a.Run(25f)                                   // 1 the red gate on the titan's shoulder
             .Boost(25f, 14f)
             .Drop(80f, 60f, 6f, 6f)                     // 2 down the spine
             .Turn(-90f, 60f, 40f, 0f)
             .Run(80f, 0f)                               // 3 the beat lanes
             .Loop(26f, 12f)                             // 4 the Forge Loop
             .Turn(80f, 50f, 40f, -6f);
            RaceFrom = a.Dist;
            a.Run(160f, 0f);                             // 5 RACE THE EMBER ECHO to the shrine
            RaceTo = a.Dist;
            a.Hill(50f, 14f)
             .Run(60f, 36f);                             // 6 launch over the lava sea
            var A = a.Build(true);

            // ================= RIDE B: THE WAKING =================
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized, side = Vector3.Cross(Vector3.up, flat);
            Vector3 landB = launch + flat * Gaps[0] - Vector3.up * 70f - side * 30f;
            GlideFrom = launch; GlideTo = landB; GlideSide = side;
            var b = new TrackBuilder(landB, flat);
            b.Run(36f)                                   // 7 land on the obsidian bridge
             .Drop(60f, 40f, 2f, 999f)
             .Turn(100f, 45f, 60f, 0f);                  // 8 THE TITAN WAKES
            StormFrom = b.Dist;
            b.Run(160f, 0f);                             // 9 THE ASH STORM
            StormTo = b.Dist;
            b.Turn(-90f, 50f, 45f, -8f)
             .Loop(22f, 10f)                             // 10 the double loop
             .Roll(36f, 1f)
             .Loop(18f, 8f)
             .Boost(30f, 22f)                            // 11 the ash wall
             .Run(60f, 0f)
             .Run(34f, 16f);                             // 12 leap into the Forge: the chase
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

            TrackMesh.Build(A, root, "TitanSpine_A");
            TrackMesh.Build(B, root, "TheWaking_B");
            TrackMesh.Build(C, root, "ForgeCircuit");

            pk.PearlRun(A, 6f, RaceFrom, 1, 3f);
            pk.PearlRun(A, RaceFrom, RaceTo, 0, 2.6f);
            pk.StarCore(A.PosAt(RaceTo - 10f) + Vector3.up * 2.5f);
            pk.PearlRun(B, 10f, StormFrom, 2, 3f);
            pk.PearlRun(B, StormFrom, StormTo, 1, 2.4f);
            pk.PearlRun(B, StormTo + 20f, B.Length - 20f, 0, 3f);
            pk.StarCore(B.PosAt(StormFrom + 80f) + Vector3.up * 2.5f);
            foreach (var T in new[] { A, B })
                for (float s = 140f; s < T.Length - 90f; s += 95f)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    if (u.y > 0.8f) dr.Spawn(p + f * 28f + u * 3.2f);
                }
            pk.Gate(A.PosAt(40f) + Vector3.up * 0.5f, A.Fwd[40], 5.5f);
            pk.Gate(A.PosAt(A.Length - 8f), Vector3.Slerp(lf, flat, 0.5f), 6.5f);
            for (int g = 1; g <= 10; g++) { float t = g / 11f; Vector3 gp = GlideAt(t), nx = GlideAt(t + 0.01f); pk.Gate(gp, nx - gp, 8f); if (g % 3 == 0) pk.PearlArc(gp, nx - gp); }

            LavaSea(root);
            Titan = SleepingTitan(root, B.PosAt(StormFrom) + SideAt(B, StormFrom) * 150f);
            Ages(root, A, B);
            Shrine(root, A.PosAt(RaceTo) + SideAt(A, RaceTo) * 16f);
            Forge(root, ArenaCentre);
            World1.SkyCrown(root, bEnd, bf);
            crownPos = bEnd;
            return new[] { A, B, C };
        }

        public static Vector3 SideAt(TrackPath T, float s)
        {
            T.Eval(s, out _, out var f, out _);
            return Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
        }

        // ------------------------------------------------------------------ sky and the lava sea
        static Material sky; static Light sun;
        public static void Sky(Transform root)
        {
            var pano = Resources.Load<Texture2D>("NabzForge");
            var sh = Shader.Find("Skybox/Panoramic");
            if (pano != null && sh != null)
            {
                sky = new Material(sh); sky.SetTexture("_MainTex", pano); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
                sky.SetFloat("_Exposure", 1.1f); sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            }
            else { sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint", new Color(0.6f, 0.25f, 0.15f)); sky.SetFloat("_Exposure", 0.9f); }
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 300f; RenderSettings.fogEndDistance = 2200f;
            sun = new GameObject("ForgeLight").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            RenderSettings.sun = sun;
            Mood(0f, 1f);
        }

        /// burn 0..1 (0 = Freeze/Japan, 1 = Burn/Egypt); storm 0..1 darkens everything into the ash storm.
        public static void Mood(float burn, float clear)
        {
            Color amb = Color.Lerp(new Color(0.55f, 0.65f, 0.85f), new Color(0.85f, 0.6f, 0.45f), burn);
            RenderSettings.ambientSkyColor = amb * Mathf.Lerp(0.45f, 1f, clear);
            RenderSettings.ambientEquatorColor = amb * 0.85f * Mathf.Lerp(0.45f, 1f, clear);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.35f, 0.4f, 0.55f), new Color(0.6f, 0.3f, 0.15f), burn) * Mathf.Lerp(0.5f, 1f, clear);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(new Color(0.45f, 0.55f, 0.75f), new Color(0.6f, 0.3f, 0.18f), burn), new Color(0.18f, 0.16f, 0.15f), 1f - clear);
            RenderSettings.fogStartDistance = Mathf.Lerp(8f, 300f, clear); RenderSettings.fogEndDistance = Mathf.Lerp(75f, 2200f, clear);
            if (sun) { sun.color = Color.Lerp(new Color(0.75f, 0.88f, 1f), new Color(1f, 0.7f, 0.45f), burn); sun.intensity = Mathf.Lerp(0.5f, 1.25f, clear); }
            if (sky && sky.HasProperty("_Tint")) sky.SetColor("_Tint", Color.Lerp(new Color(0.42f, 0.48f, 0.58f), new Color(0.58f, 0.46f, 0.4f), burn) * Mathf.Lerp(0.4f, 1f, clear));
        }

        static void LavaSea(Transform root)
        {
            var lava = Gfx.Prim(PrimitiveType.Plane, Gfx.Textured("Tex/obsidian", new Color(1f, 0.7f, 0.6f), 30f), root, new Vector3(0f, 0f, 500f), new Vector3(500f, 1f, 500f));
            lava.name = "LavaSea";
            var m = lava.GetComponent<Renderer>().sharedMaterial; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Lava * 0.9f);
            m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            Heartbeat.LavaMat = m;
            var rnd = new System.Random(66);
            var rock = Gfx.Textured("Tex/obsidian", new Color(0.55f, 0.5f, 0.5f), 3f);
            var cap = Gfx.Solid(new Color(0.85f, 0.92f, 1f), 0.8f, 0f, new Color(0.15f, 0.25f, 0.35f));
            for (int i = 0; i < 34; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 500f + (float)rnd.NextDouble() * 1000f;
                var p = new Vector3(Mathf.Cos(ang) * d, -5f, Mathf.Sin(ang) * d + 500f);
                float w = 90f + (float)rnd.NextDouble() * 140f, h = 150f + (float)rnd.NextDouble() * 220f;
                var mt = Gfx.MeshObj("Volcano", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.55f, 0.6f), new Vector2(0.25f, 0.95f), new Vector2(0.15f, 1f) }, 8), rock, root);
                mt.transform.position = p; mt.transform.localScale = new Vector3(w, h, w);
                if (i % 2 == 0) { var c = Gfx.MeshObj("IceCrown", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f) }, 8), cap, root); c.transform.position = p + Vector3.up * h * 0.62f; c.transform.localScale = new Vector3(w * 0.42f, h * 0.38f, w * 0.42f); }
                else Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Lava), root, p + Vector3.up * h * 0.98f, new Vector3(w * 0.25f, 8f, w * 0.25f));
            }
            var embers = new GameObject("Embers"); embers.transform.SetParent(root, false); embers.transform.position = new Vector3(0f, 40f, 500f);
            var ps = embers.AddComponent<ParticleSystem>();
            var pm = ps.main; pm.startLifetime = 10f; pm.startSpeed = 2f; pm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.6f); pm.maxParticles = 500; pm.prewarm = true;
            pm.startColor = new ParticleSystem.MinMaxGradient(Lava, Gold);
            var pe = ps.emission; pe.rateOverTime = 50f;
            var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(900f, 10f, 900f);
            embers.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
        }

        static Transform SleepingTitan(Transform root, Vector3 at)
        {
            var g = new GameObject("SleepingTitan").transform; g.SetParent(root, false); g.position = at - Vector3.up * 60f;
            var mdl = Models.Place(g, "era_colossus", 230f, Vector3.zero, 200f, true, 0.5f, new Color(0.25f, 0.1f, 0.04f))
                   ?? Models.Place(g, "sand_colossus", 230f, Vector3.zero, 200f, true, 0.5f, new Color(0.45f, 0.14f, 0.03f));   // the colossus, lava-veined
            if (mdl == null) Gfx.Prim(PrimitiveType.Capsule, Gfx.Textured("Tex/obsidian", Color.white, 2f), g, Vector3.up * 100f, new Vector3(60f, 110f, 50f));
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Lava * 0.05f), g, new Vector3(s * 9f, 205f, 18f), Vector3.one * 7f);
                eye.name = "TitanEye";
            }
            return g;
        }

        /// The three ages, melted together. Each set of props lives in one phase of the heartbeat.
        static void Ages(Transform root, TrackPath A, TrackPath B)
        {
            var rnd = new System.Random(33);
            var red = Gfx.Solid(Crimson, 0.6f, 0f, Crimson * 0.25f);
            var black = Gfx.Solid(new Color(0.08f, 0.07f, 0.08f), 0.6f);
            var marble = Gfx.Textured("Tex/marble", Color.white, 1f);
            var sand = Gfx.Textured("Tex/sandstone", new Color(1f, 0.85f, 0.6f), 2f);
            var gold = Gfx.Solid(Gold, 0.9f, 1f, Gold * 0.3f);
            var roof = Gfx.Lathe(new[] { new Vector2(1.2f, 0f), new Vector2(0.9f, 0.25f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 4);
            var pyramid = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0f, 1f) }, 4);
            int n = 0;
            foreach (var T in new[] { A, B })
                for (float s = 50f; s < T.Length - 40f; s += 55f, n++)
                {
                    T.Eval(s, out var p, out var f, out var u);
                    Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized), fl = new Vector3(f.x, 0f, f.z).normalized;
                    int sd = n % 2 == 0 ? 1 : -1;
                    Vector3 at = p + r * sd * (22f + (float)rnd.NextDouble() * 18f);
                    var rot = Quaternion.LookRotation(fl, Vector3.up);
                    // JAPAN (Freeze): red gates over the track, pagodas, fire blossom trees
                    var jp = new GameObject("Age_Japan").transform; jp.SetParent(root, false);
                    if (n % 3 == 0)
                    {
                        var gate = new GameObject("RedGate").transform; gate.SetParent(jp, false); gate.SetPositionAndRotation(p, rot);
                        for (int k = -1; k <= 1; k += 2) Gfx.Prim(PrimitiveType.Cylinder, red, gate, new Vector3(k * 7f, 5f, 0f), new Vector3(0.9f, 5f, 0.9f));
                        Gfx.Prim(PrimitiveType.Cube, black, gate, new Vector3(0f, 10.5f, 0f), new Vector3(18f, 1f, 1.4f));
                        Gfx.Prim(PrimitiveType.Cube, red, gate, new Vector3(0f, 8.6f, 0f), new Vector3(15f, 0.6f, 0.8f));
                    }
                    else
                    {
                        for (int tier = 0; tier < 4; tier++)
                        {
                            float w = 9f - tier * 1.6f;
                            Gfx.Prim(PrimitiveType.Cube, red, jp, at + Vector3.up * (tier * 6f + 2f), new Vector3(w * 0.7f, 4f, w * 0.7f));
                            var rf = Gfx.MeshObj("PagodaRoof", roof, black, jp); rf.transform.position = at + Vector3.up * (tier * 6f + 4f); rf.transform.localScale = new Vector3(w, 2.2f, w); rf.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                        }
                        Scenery.TreeCard(jp, at - r * sd * 8f, 12f, "Trees/sakura", rnd);
                    }
                    Eras[0].Add(jp.gameObject);
                    // EGYPT (Burn): pyramids, obelisks, sun discs, a sphinx
                    var eg = new GameObject("Age_Egypt").transform; eg.SetParent(root, false);
                    if (n % 4 == 1)
                    {
                        var sph = new GameObject("Sphinx").transform; sph.SetParent(eg, false); sph.SetPositionAndRotation(at, Quaternion.LookRotation(-r * sd, Vector3.up));
                        Gfx.Prim(PrimitiveType.Cube, sand, sph, new Vector3(0f, 3f, -3f), new Vector3(6f, 6f, 14f));
                        Gfx.Prim(PrimitiveType.Cube, sand, sph, new Vector3(0f, 8f, 4f), new Vector3(4.5f, 5f, 4.5f));
                        Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Frost, 0.9f, 0f, Frost * 0.6f), sph, new Vector3(-4f, 6f, -3f), new Vector3(0.4f, 5f, 10f));   // ice wings
                        Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Frost, 0.9f, 0f, Frost * 0.6f), sph, new Vector3(4f, 6f, -3f), new Vector3(0.4f, 5f, 10f));
                        Gfx.Prim(PrimitiveType.Cube, gold, sph, new Vector3(0f, 10.8f, 4f), new Vector3(5f, 1f, 5f));
                    }
                    else if (n % 2 == 0)
                    {
                        var py = Gfx.MeshObj("Pyramid", pyramid, sand, eg); py.transform.position = at + r * sd * 20f; py.transform.localScale = new Vector3(24f, 26f, 24f); py.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                        Gfx.Prim(PrimitiveType.Cube, gold, eg, at + r * sd * 20f + Vector3.up * 25f, Vector3.one * 2.4f);
                    }
                    else
                    {
                        Gfx.Prim(PrimitiveType.Cube, sand, eg, at + Vector3.up * 9f, new Vector3(2.2f, 18f, 2.2f));
                        var disc = Gfx.MeshObj("SunDisc", Gfx.Torus(3f, 0.6f, 32, 6), Gfx.Glow(Gold), eg); disc.transform.SetPositionAndRotation(at + Vector3.up * 21f, rot);
                    }
                    Eras[1].Add(eg.gameObject);
                    // GREECE (the flash between): marble columns, a temple front, lightning statues
                    var gr = new GameObject("Age_Greece").transform; gr.SetParent(root, false);
                    for (int k = 0; k < 4; k++) Gfx.Prim(PrimitiveType.Cylinder, marble, gr, at + fl * (k * 4f - 6f) + Vector3.up * 6f, new Vector3(1.5f, 6f, 1.5f));
                    Gfx.Prim(PrimitiveType.Cube, marble, gr, at + Vector3.up * 12.5f, new Vector3(4f, 1.2f, 18f)).transform.rotation = rot;
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.8f, 0.9f, 1f)), gr, at + Vector3.up * 14f, new Vector3(0.3f, 0.3f, 16f)).transform.rotation = rot;
                    Eras[2].Add(gr.gameObject);
                }
        }

        static void Shrine(Transform root, Vector3 at)
        {
            var g = new GameObject("EchoShrine").transform; g.SetParent(root, false); g.position = at;
            var gold = Gfx.Solid(Gold, 0.9f, 1f, Gold * 0.35f);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Textured("Tex/obsidian", Color.white, 1f), g, Vector3.zero, new Vector3(10f, 1f, 10f));
            Gfx.MeshObj("Ring", Gfx.Torus(5f, 0.5f, 40, 8), gold, g).transform.localPosition = Vector3.up * 7f;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Lava), g, Vector3.up * 7f, Vector3.one * 2.5f).AddComponent<Spin>().speed = 60f;
        }

        /// The Forge itself, at the heart of the chase circuit: an anvil-temple where the ages were melted.
        static void Forge(Transform root, Vector3 c)
        {
            var g = new GameObject("TheForge").transform; g.SetParent(root, false); g.position = c + Vector3.down * 30f;
            var obs = Gfx.Textured("Tex/obsidian", new Color(0.8f, 0.7f, 0.7f), 2f);
            Gfx.Prim(PrimitiveType.Cylinder, obs, g, new Vector3(0f, 20f, 0f), new Vector3(70f, 20f, 70f));
            Gfx.Prim(PrimitiveType.Cube, obs, g, new Vector3(0f, 52f, 0f), new Vector3(40f, 14f, 22f));
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Lava), g, new Vector3(0f, 70f, 0f), Vector3.one * 16f).AddComponent<Spin>().speed = 20f;
            Gfx.MeshObj("TimeRing", Gfx.Torus(90f, 1f, 128, 6), Gfx.Glow(Gold), g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.MeshObj("TimeRing2", Gfx.Torus(80f, 0.6f, 128, 6), Gfx.Glow(Frost), g).transform.localRotation = Quaternion.Euler(80f, 30f, 0f);
            g.Find("TimeRing2").gameObject.AddComponent<Twirl>().speed = 8f;
        }
    }

    /// THE HEARTBEAT of the Forge of Ages: Burn and Freeze in turn, a flash of Greece in between. It swaps the ages,
    /// the light, the track's glow and which lane is deadly.
    public class Heartbeat : MonoBehaviour
    {
        public static Heartbeat I; public static Material LavaMat;
        public Rider rider;
        public bool Burn; float t = 4f, flash, burnK;
        class Pair { public int track; public float s; public GameObject fire, ice; }
        readonly List<Pair> pairs = new List<Pair>();

        void Awake() { I = this; }

        public void AddPair(Transform root, int track, float s)
        {
            var T = rider.Tracks[track];
            T.Eval(s, out var p, out var f, out var u);
            Vector3 r = Vector3.Cross(u, f).normalized;
            var fire = new GameObject("BeatGeyser"); fire.transform.SetParent(root, false); fire.transform.position = p - r * 2.2f;
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Glow(new Color(1f, 0.45f, 0.05f)), fire.transform, Vector3.up * 2.5f, new Vector3(1.4f, 2.5f, 1.4f));
            var ps = fire.AddComponent<ParticleSystem>(); var m = ps.main; m.startLifetime = 0.8f; m.startSpeed = 9f; m.startSize = 1f; m.startColor = new Color(1f, 0.55f, 0.1f); m.maxParticles = 80;
            var sh = ps.shape; sh.angle = 8f; fire.transform.rotation = Quaternion.LookRotation(u) ; ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
            var ice = new GameObject("BeatSpikes"); ice.transform.SetParent(root, false); ice.transform.position = p + r * 2.2f;
            for (int k = 0; k < 4; k++)
            {
                var sp = new GameObject("Spike"); sp.transform.SetParent(ice.transform, false);
                sp.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                sp.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(new Color(0.6f, 0.9f, 1f), 0.95f, 0f, new Color(0.3f, 0.6f, 0.9f));
                sp.transform.localPosition = new Vector3((k - 1.5f) * 0.6f, 1.2f, 0f); sp.transform.up = u; sp.transform.localScale = new Vector3(0.6f, 2.6f, 0.6f);
            }
            pairs.Add(new Pair { track = track, s = s, fire = fire, ice = ice });
        }

        void Update()
        {
            t -= Time.deltaTime;
            if (t <= 0f)
            {
                Burn = !Burn; t = 10f; flash = 1.2f;
                Hud.Toast(Burn ? "BURN!  The age of the sun.  LEFT lane burns" : "FREEZE!  The age of the blossom.  RIGHT lane freezes", 1.6f);
                Sfx.Play(Sfx.Clip("sfx_heartbeat"), 1f, 1f); NabzInput.Rumble(0.9f, 0.3f);
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime);
            bool greece = flash > 0f;
            int era = greece ? 2 : Burn ? 1 : 0;
            for (int e = 0; e < 3; e++)
                foreach (var go in World6.Eras[e]) if (go && go.activeSelf != (e == era)) go.SetActive(e == era);
            burnK = Mathf.MoveTowards(burnK, Burn ? 1f : 0f, Time.deltaTime * 1.5f);
            float clear = AshStorm.I != null ? AshStorm.I.Clear : 1f;
            World6.Mood(burnK, clear);
            var deck = Gfx.TrackSurface();
            if (deck) deck.SetColor("_EmissionColor", Color.Lerp(new Color(0.45f, 0.85f, 1.1f), new Color(1.2f, 0.55f, 0.15f), burnK));
            if (LavaMat) LavaMat.SetColor("_EmissionColor", Color.Lerp(new Color(0.25f, 0.35f, 0.5f), new Color(1f, 0.42f, 0.08f), burnK) * 0.9f);
            foreach (var p in pairs)
            {
                if (p.fire.activeSelf != Burn) p.fire.SetActive(Burn);
                if (p.ice.activeSelf == Burn) p.ice.SetActive(!Burn);
                if (rider == null || rider.TrackIndex != p.track || rider.State != Rider.Mode.Track || rider.OnBranch) continue;
                if (Mathf.Abs(rider.S - p.s) < 1.6f && rider.JumpH < 1f && (Burn ? rider.Lat < -1f : rider.Lat > 1f))
                    rider.Hurt(Burn ? "Burned!  In BURN the left lane is fire" : "Frozen!  In FREEZE the right lane is ice");
            }
        }
    }

    /// Your Ember Echo: a copy of you made of fire, racing you to the shrine. Beat it for its treasure.
    public class EmberEcho : MonoBehaviour
    {
        public Rider rider; public float from, to;
        float s; bool racing, done; Transform body;

        public void Build()
        {
            body = new GameObject("EchoBody").transform; body.SetParent(transform, false);
            var fire = Gfx.Additive(new Color(1f, 0.5f, 0.15f, 0.8f));
            Gfx.Prim(PrimitiveType.Capsule, fire, body, Vector3.up * 1.1f, new Vector3(0.6f, 0.9f, 0.6f));
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(1f, 0.8f, 0.4f)), body, Vector3.up * 2.1f, Vector3.one * 0.5f);
            var ps = body.gameObject.AddComponent<ParticleSystem>(); var m = ps.main; m.startLifetime = 0.8f; m.startSpeed = 1f; m.startSize = 0.35f; m.startColor = new Color(1f, 0.55f, 0.1f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 150;
            var em = ps.emission; em.rateOverTime = 60f; ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
            body.gameObject.SetActive(false);
        }

        void Update()
        {
            if (done || rider == null) return;
            var T = rider.Tracks[0];
            if (!racing && rider.TrackIndex == 0 && rider.S > from - 2f) { racing = true; s = rider.S + 3f; body.gameObject.SetActive(true); Hud.Toast("YOUR EMBER ECHO!  Race it to the shrine", 1.8f); }
            if (!racing) return;
            float pace = Mathf.Max(24f, rider.MaxSpeed * 0.92f + Progression.BootLevel);
            s += pace * Time.deltaTime;
            T.Eval(Mathf.Min(s, T.Length - 1f), out var p, out var f, out var u);
            body.SetPositionAndRotation(p + Vector3.Cross(u, f).normalized * 2.2f, Quaternion.LookRotation(f, u));
            if (rider.TrackIndex > 0 || rider.S >= to || s >= to)
            {
                done = true;
                bool won = rider.TrackIndex > 0 || rider.S >= to && s < to + 0.01f && rider.S >= s;
                if (won) { Hud.Toast("YOU BEAT YOUR ECHO!  The shrine opens", 2f); Pods.I.OnTrack(T, to + 12f, 0f, 2.4f, Pods.Kind.Ancient); Sfx.Play(Sfx.Clip("sfx_rare"), 1f, 1f); }
                else Hud.Toast("Your Echo reached the shrine first...  next time", 1.8f);
                body.gameObject.SetActive(false);
            }
        }
    }

    /// The ash storm on ride B: the light dies, ash fills the air, and you ride by feel: the controllers pulse with
    /// heat when danger is close ahead.
    public class AshStorm : MonoBehaviour
    {
        public static AshStorm I; public Rider rider; public Hazards hz; public float Clear = 1f; float pulseT; ParticleSystem ash;
        void Awake() { I = this; }
        void Start()
        {
            var go = new GameObject("Ash"); go.transform.SetParent(rider.transform, false); go.transform.localPosition = new Vector3(0f, 2f, 10f);
            ash = go.AddComponent<ParticleSystem>(); var m = ash.main; m.startLifetime = 3f; m.startSpeed = 2f; m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.4f); m.startColor = new Color(0.35f, 0.32f, 0.3f, 0.8f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600;
            var em = ash.emission; em.rateOverTime = 0f;
            var sh = ash.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 12f, 30f);
            ash.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Fade(Color.white);
        }
        void Update()
        {
            bool inStorm = rider.TrackIndex == 1 && rider.State == Rider.Mode.Track && rider.S > World6.StormFrom && rider.S < World6.StormTo;
            if (inStorm && Clear > 0.99f) Hud.Toast("THE ASH STORM!  Feel the heat in your hands", 2f);
            Clear = Mathf.MoveTowards(Clear, inStorm ? 0f : 1f, Time.deltaTime * 0.7f);
            var em = ash.emission; em.rateOverTime = (1f - Clear) * 260f;
            if (inStorm)
            {
                pulseT -= Time.deltaTime;
                if (pulseT <= 0f) { pulseT = 0.35f; NabzInput.Rumble(0.25f, 0.06f); }     // the crystal hum: you're on track
            }
            if (rider.TrackIndex == 1 && World6.Titan != null && rider.S > 20f)
            {   // the titan wakes as ride B begins: its eyes open and it rises
                foreach (Transform t in World6.Titan) if (t.name == "TitanEye") { var r = t.GetComponent<Renderer>(); r.sharedMaterial.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.08f) * Mathf.Clamp01((rider.S - 20f) / 80f) * 4f); }
                if (rider.S < 140f && Random.value < 0.02f) NabzInput.Rumble(0.7f, 0.2f);
                if (rider.S > 30f && rider.S < 35f) Hud.Toast("THE MOUNTAIN IS WAKING!", 1.6f);
            }
        }
    }

    /// A thermal glide over the lava sea: hot updrafts lift you and push you on.
    public class ThermalGlide : MonoBehaviour
    {
        public Rider rider; public SpeedFX fx; float toastT;
        void Update() { Rider.Glide = rider.TrackIndex == 0 && rider.State == Rider.Mode.Fly; }
        public float Accel(Vector3 pos)
        {
            if (rider.TrackIndex != 0) return 0f;
            float bd = float.MaxValue;
            for (int i = 0; i <= 40; i++) { float d = (World6.GlideAt(i / 40f) - pos).sqrMagnitude; if (d < bd) bd = d; }
            if (bd > 10f * 10f) return 0f;
            fx?.Add(Time.deltaTime * 0.12f);
            toastT -= Time.deltaTime;
            if (toastT <= 0f) { toastT = 5f; Hud.Toast("THERMAL!  The heat carries you", 0.8f); }
            return 7f;
        }
    }

    /// The Cinder Monk: a figure of embers and frost who appears beside the track and speaks in riddles.
    public class CinderMonk : MonoBehaviour
    {
        Rider rider; int track; float s; string words; bool said;
        public static void Place(Transform root, Rider r, int track, float s, string words)
        {
            var T = r.Tracks[track];
            T.Eval(s, out var p, out var f, out var u);
            var g = new GameObject("CinderMonk"); g.transform.SetParent(root, false);
            g.transform.SetPositionAndRotation(p + Vector3.Cross(u, f).normalized * 6f, Quaternion.LookRotation(-new Vector3(f.x, 0f, f.z).normalized, Vector3.up));
            var robe = Gfx.Solid(new Color(0.2f, 0.12f, 0.1f), 0.3f, 0f, new Color(0.25f, 0.08f, 0.02f));
            Gfx.MeshObj("Robe", Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.6f, 0.6f), new Vector2(0.35f, 1f) }, 10), robe, g.transform).transform.localScale = new Vector3(1.1f, 2.2f, 1.1f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(1f, 0.55f, 0.15f)), g.transform, Vector3.up * 2.5f, Vector3.one * 0.6f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(0.5f, 0.85f, 1f)), g.transform, new Vector3(0.4f, 1.6f, 0.5f), Vector3.one * 0.35f);
            var m = g.AddComponent<CinderMonk>(); m.rider = r; m.track = track; m.s = s; m.words = words.Replace("\\n", "\n");
            g.AddComponent<Bob>().amp = 0.3f;
        }
        void Update()
        {
            if (said || rider == null || rider.TrackIndex != track) return;
            if (rider.S > s - 35f) { said = true; Hud.Toast(words, 4.5f); Sfx.Play(Sfx.Clip("sfx_rare"), 0.6f, 0.7f); }
        }
    }
}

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
            // ---------- ride A: launch ledge to the sky ----------
            var a = new TrackBuilder(new Vector3(0f, 120f, 0f), Vector3.forward);
            a.Run(40f)                       // start ledge (tutorial: hold the trigger)
             .Run(30f, 12f)                  // climb... heart starts pounding
             .Drop(75f, 95f, 10f, 4f)        // crest holds you, then the plunge
             .Run(20f)                       // pull out just over the sea
             .Loop(18f, 9f)                  // giant loop
             .Hill(60f, 22f)                 // airtime
             .Turn(120f, 38f, 55f, 10f)      // banked sweeping turn
             .Roll(50f, 1f)                  // heartline roll
             .Hill(48f, 16f)                 // airtime again
             .Drop(30f, 14f, 2f, 999f)       // sudden dip
             .Turn(-90f, 32f, 50f)
             .Roll(70f, 2f)                  // double roll
             .Boost(20f, 14f)
             .Run(60f, 48f);                 // launch ramp
            var A = a.Build(true);

            // ---------- ride B: landing track to the Sky Crown ----------
            A.Eval(A.Length, out var launch, out var lf, out _);
            Vector3 flat = new Vector3(lf.x, 0f, lf.z).normalized;
            Vector3 landStart = launch + flat * 260f - Vector3.up * 35f + Vector3.Cross(Vector3.up, flat) * 40f;
            var b = new TrackBuilder(landStart, flat);
            b.Run(40f)
             .Drop(55f, 30f, 2f, 999f)
             .Turn(180f, 30f, 60f, -4f)
             .Hill(42f, 12f)
             .Roll(40f, 1f)
             .Boost(15f, 10f)
             .Run(40f, -4f)
             .Run(30f);
            var B = b.Build(false);

            TrackMesh.Build(A, root, "Ride_A");
            TrackMesh.Build(B, root, "Ride_B");

            // ---------- pearls, cores, drones ----------
            pk.PearlRun(A, 8f, 70f, 0, 3f);
            pk.PearlRun(A, 130f, 190f, 1, 3f);
            pk.PearlRun(A, 210f, 330f, 2, 2.5f);           // spiral through the loop and over the airtime hill
            pk.PearlRun(A, 450f, 520f, 2, 2.5f);
            pk.PearlRun(A, 600f, A.Length - 70f, 1, 3f);
            pk.StarCore(A.PosAt(330f) + Vector3.up * 2f);
            pk.PearlRun(B, 10f, 120f, 1, 3f);
            pk.PearlRun(B, 200f, B.Length - 10f, 2, 2.5f);
            pk.StarCore(B.PosAt(150f) + Vector3.up * 2f);
            for (float s = 520f; s < A.Length - 80f; s += 55f)
            {
                A.Eval(s, out var p, out var f, out var u);
                if (u.y > 0.8f) dr.Spawn(p + f * 30f + u * 3.2f);
            }
            dr.Spawn(B.PosAt(120f) + Vector3.up * 3.5f);

            // ---------- Crown Gates over the track and along the sky dive ----------
            pk.Gate(A.PosAt(45f) + Vector3.up * 0.5f, A.Fwd[45], 5f);
            pk.Gate(A.PosAt(A.Length - 10f), Vector3.Slerp(lf, flat, 0.5f), 6f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 7f;
                Vector3 g = Vector3.Lerp(launch, landStart, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * 22f + 3f)
                          + Vector3.Cross(Vector3.up, flat) * Mathf.Sin(t * Mathf.PI * 2f) * 18f;
                Vector3 next = Vector3.Lerp(launch, landStart, t + 0.05f) + Vector3.up * (Mathf.Sin(Mathf.PI * (t + 0.05f)) * 22f + 3f);
                pk.Gate(g, next - g, 7f);
            }

            // ---------- islands ----------
            Island(root, new Vector3(0f, 118f, 20f), 45f, true, true);                       // start ledge island
            Island(root, A.PosAt(230f) + new Vector3(-45f, -5f, 10f), 30f, true, false);    // loop island with waterfall
            Island(root, A.PosAt(420f) + new Vector3(50f, 8f, 0f), 26f, false, true);
            Island(root, landStart + new Vector3(0f, -3f, 15f), 40f, true, true);            // landing island
            crownPos = B.PosAt(B.Length) + flat * 18f;
            Island(root, crownPos + Vector3.down * 3f, 32f, false, true);
            SkyCrown(root, crownPos);
            for (int i = 0; i < 14; i++)
            {
                float ang = i * 51f, rad = 240f + (i % 4) * 110f;
                Vector3 c = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * rad, 30f + (i * 37 % 90), Mathf.Sin(ang * Mathf.Deg2Rad) * rad + 300f);
                Island(root, c, 12f + (i % 3) * 9f, i % 2 == 0, i % 3 == 0);
            }
            return new[] { A, B };
        }

        static Material rock, grass, stone, trunk, leaf, leaf2, water;

        static void Mats()
        {
            if (rock != null) return;
            rock = Gfx.Solid(new Color(0.52f, 0.43f, 0.34f), 0.15f);
            grass = Gfx.Solid(new Color(0.25f, 0.62f, 0.3f), 0.2f);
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
                Gfx.Prim(PrimitiveType.Cylinder, trunk, g, p + Vector3.up * h * 0.5f, new Vector3(0.6f, h * 0.5f, 0.6f));
                Gfx.Prim(PrimitiveType.Sphere, i % 2 == 0 ? leaf : leaf2, g, p + Vector3.up * h, Vector3.one * (3.5f + (float)rnd.NextDouble() * 3f));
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

        /// The Sky Crown on the finish island: lights up when you arrive.
        static void SkyCrown(Transform root, Vector3 pos)
        {
            var g = new GameObject("SkyCrown").transform;
            g.SetParent(root, false);
            g.position = pos + Vector3.up * 14f;
            var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.3f);
            Gfx.MeshObj("Band", Gfx.Torus(6f, 1.2f, 40, 10), gold, g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spike = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 1f) }, 6);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var s = Gfx.MeshObj("Spike", spike, gold, g);
                s.transform.localPosition = new Vector3(Mathf.Cos(a) * 6f, 0.8f, Mathf.Sin(a) * 6f);
                s.transform.localScale = new Vector3(1.3f, i % 2 == 0 ? 6f : 4f, 1.3f);
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Teal), g, new Vector3(0f, 2f, 0f), Vector3.one * 4f);
        }

        public static void Sky(Transform root)
        {
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 0.75f);
            sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.95f));
            sky.SetColor("_GroundColor", new Color(0.18f, 0.45f, 0.62f));
            sky.SetFloat("_Exposure", 1.25f);
            RenderSettings.skybox = sky;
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
            sun.transform.rotation = Quaternion.Euler(38f, 155f, 0f);   // sun behind the rider: the ride ahead is front-lit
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

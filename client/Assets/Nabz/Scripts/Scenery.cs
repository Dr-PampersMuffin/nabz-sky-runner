using UnityEngine;

namespace Nabz
{
    /// Landmarks of First Light, placed along the ride: the hangar, the giant tree the track spirals around, the
    /// mist layer you plunge through, the canyon and its river, the stone arch, the glowing crystal of the helix,
    /// the big waterfall with spray and a rainbow, and flocks of birds. Rich colours, moving effects, Quest-light.
    public static class Scenery
    {
        static Material Mat(Color c, float smooth = 0.25f) => Gfx.Solid(c, smooth);
        static readonly Color Sandstone = new Color(0.86f, 0.62f, 0.42f);
        static readonly Color RedRock = new Color(0.66f, 0.36f, 0.24f);
        static readonly Color Jungle = new Color(0.16f, 0.62f, 0.28f);
        static readonly Color[] Blossom = { new Color(1f, 0.42f, 0.66f), new Color(1f, 0.6f, 0.2f), new Color(0.66f, 0.42f, 1f), new Color(1f, 0.84f, 0.25f) };

        /// Carved sandstone hangar arch over the start, with glowing teal runes.
        public static void Hangar(Transform root, Vector3 pos, Vector3 fwd)
        {
            var g = Root(root, "Hangar", pos, fwd);
            var stone = Mat(Sandstone);
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(-5.5f, 4f, 0f), new Vector3(2.2f, 9f, 6f));
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(5.5f, 4f, 0f), new Vector3(2.2f, 9f, 6f));
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(0f, 9.2f, 0f), new Vector3(13.5f, 2.2f, 6.5f));
            Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Gfx.Gold, 0.8f, 1f), g, new Vector3(0f, 10.5f, 0f), new Vector3(14f, 0.4f, 7f));
            for (int i = -2; i <= 2; i++)
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Gfx.Teal), g, new Vector3(i * 2.4f, 9.2f, -3.3f), new Vector3(1.2f, 0.5f, 0.05f));
        }

        /// The giant ancient tree: the ride's first climb spirals around its trunk up into the canopy.
        public static void GiantTree(Transform root, TrackPath path, float sStart, float radius)
        {
            path.Eval(sStart, out var p0, out var f0, out _);
            Vector3 right = Vector3.Cross(Vector3.up, new Vector3(f0.x, 0f, f0.z).normalized);
            Vector3 c = p0 + right * radius;
            var g = new GameObject("GiantTree").transform;
            g.SetParent(root, false);
            g.position = new Vector3(c.x, 0f, c.z);
            var bark = Mat(new Color(0.45f, 0.3f, 0.2f), 0.15f);
            Gfx.Prim(PrimitiveType.Cylinder, bark, g, new Vector3(0f, 75f, 0f), new Vector3(radius * 0.55f, 80f, radius * 0.55f));
            for (int i = 0; i < 6; i++)          // roots
            {
                float a = i * 60f * Mathf.Deg2Rad;
                var r = Gfx.Prim(PrimitiveType.Cylinder, bark, g, new Vector3(Mathf.Cos(a) * radius * 0.4f, 6f, Mathf.Sin(a) * radius * 0.4f), new Vector3(4f, 9f, 4f));
                r.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 35f, 0f, -Mathf.Cos(a) * 35f);
            }
            var rnd = new System.Random(5);
            for (int i = 0; i < 30; i++)         // a full, layered green canopy, a few blossom clusters on top
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * radius * 1.9f;
                bool bloom = i % 6 == 0;
                var col = bloom ? Blossom[i % Blossom.Length] : Color.Lerp(Jungle, new Color(0.38f, 0.8f, 0.3f), (float)rnd.NextDouble());
                float sz = bloom ? 12f + (float)rnd.NextDouble() * 6f : 30f + (float)rnd.NextDouble() * 18f;
                Gfx.Prim(PrimitiveType.Sphere, Mat(col), g, new Vector3(Mathf.Cos(a) * d, 165f + (float)rnd.NextDouble() * 14f + (bloom ? 14f : 0f), Mathf.Sin(a) * d), new Vector3(sz, sz * 0.62f, sz));
            }
            Gfx.Prim(PrimitiveType.Cylinder, Mat(new Color(0.3f, 0.55f, 0.25f)), g, new Vector3(0f, 1f, 0f), new Vector3(radius * 3.4f, 1f, radius * 3.4f));
        }

        /// A layer of drifting cloud mist you plunge through on the first big drop.
        public static void MistLayer(Transform root, Vector3 centre, float size, float height)
        {
            var go = new GameObject("MistLayer");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(centre.x, height, centre.z);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.startLifetime = 30f; main.startSpeed = 0.4f; main.startSize = new ParticleSystem.MinMaxCurve(28f, 55f);
            main.startColor = new Color(1f, 1f, 1f, 0.42f); main.maxParticles = 140; main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size, 8f, size);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = SoftPuff();
        }

        /// Canyon walls of red sandstone either side of the track, and a glowing turquoise river below.
        public static void Canyon(Transform root, TrackPath path, float s0, float s1)
        {
            var g = new GameObject("Canyon").transform;
            g.SetParent(root, false);
            var rock = Mat(RedRock, 0.1f); var rock2 = Mat(new Color(0.78f, 0.46f, 0.3f), 0.1f);
            var river = Gfx.Solid(new Color(0.12f, 0.75f, 0.78f), 0.95f, 0f, new Color(0.05f, 0.3f, 0.32f));
            var rnd = new System.Random(9);
            for (float s = s0; s < s1; s += 14f)
            {
                path.Eval(s, out var p, out var f, out _);
                Vector3 fl = new Vector3(f.x, 0f, f.z).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, fl);
                float floor = Mathf.Min(p.y - 12f, 4f);
                foreach (int sd in new[] { -1, 1 })
                {
                    float off = 24f + (float)rnd.NextDouble() * 8f;
                    float h = 40f + (float)rnd.NextDouble() * 30f;
                    var w = Gfx.Prim(PrimitiveType.Cube, rnd.NextDouble() > 0.5 ? rock : rock2, g, Vector3.zero, new Vector3(14f, h, 16f));
                    w.transform.SetPositionAndRotation(p + r * sd * off + Vector3.up * (floor + h * 0.5f - p.y), Quaternion.LookRotation(fl) * Quaternion.Euler(0f, (float)rnd.NextDouble() * 20f - 10f, sd * 6f));
                    if (rnd.NextDouble() > 0.6)     // hanging jungle on the cliff tops
                        Gfx.Prim(PrimitiveType.Sphere, Mat(Jungle), g, Vector3.zero, new Vector3(16f, 6f, 16f)).transform.position = w.transform.position + Vector3.up * h * 0.5f;
                }
                var rv = Gfx.Prim(PrimitiveType.Cube, river, g, Vector3.zero, new Vector3(34f, 0.4f, 16f));
                rv.transform.SetPositionAndRotation(new Vector3(p.x, floor, p.z), Quaternion.LookRotation(fl));
            }
        }

        /// Vine-covered stone arch you pass under upside down in the roll.
        public static void Arch(Transform root, TrackPath path, float s)
        {
            path.Eval(s, out var p, out var f, out _);
            Vector3 fl = new Vector3(f.x, 0f, f.z).normalized;
            var g = Root(root, "StoneArch", p, fl);
            var stone = Mat(Sandstone, 0.15f);
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(-11f, -14f, 0f), new Vector3(5f, 40f, 6f));
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(11f, -14f, 0f), new Vector3(5f, 40f, 6f));
            Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(0f, 7.5f, 0f), new Vector3(27f, 4f, 7f));
            for (int i = -4; i <= 4; i++)
                Gfx.Prim(PrimitiveType.Cylinder, Mat(Jungle), g, new Vector3(i * 2.6f, 4.6f - Mathf.Abs(i) * 0.3f, -3.4f), new Vector3(0.4f, 2.2f + (i & 1), 0.4f));
        }

        /// The tall glowing crystal at the centre of the helix climb.
        public static void Crystal(Transform root, TrackPath path, float sMid)
        {
            path.Eval(sMid, out var p, out var f, out _);
            Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
            var g = new GameObject("HelixCrystal");
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            g.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(new Color(0.55f, 0.95f, 1f), 0.95f, 0.1f, new Color(0.2f, 0.75f, 1f) * 1.6f);
            g.transform.position = p + r * 20f + Vector3.down * 10f;
            g.transform.localScale = new Vector3(18f, 60f, 18f);
            g.AddComponent<Spin>().speed = 12f;
        }

        /// A big waterfall: falling sheet, spray particles at the base and a rainbow in the mist.
        public static void Waterfall(Transform root, Vector3 top, float width, float height)
        {
            var g = new GameObject("BigWaterfall").transform;
            g.SetParent(root, false);
            g.position = top;
            var sheet = Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0.85f, 0.97f, 1f, 0.8f)), g, new Vector3(0f, -height * 0.5f, 0f), new Vector3(width, height, 1f));
            sheet.AddComponent<Scroll>();
            var go = new GameObject("Spray");
            go.transform.SetParent(g, false);
            go.transform.localPosition = new Vector3(0f, -height, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 3.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f); main.startSize = new ParticleSystem.MinMaxCurve(6f, 16f);
            main.startColor = new Color(1f, 1f, 1f, 0.5f); main.maxParticles = 160; main.gravityModifier = -0.05f; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 2f, 6f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = SoftPuff();
            // rainbow: seven thin coloured arcs
            Color[] rb = { new Color(1f, 0.2f, 0.2f, 0.35f), new Color(1f, 0.55f, 0.1f, 0.35f), new Color(1f, 0.95f, 0.2f, 0.35f), new Color(0.3f, 1f, 0.3f, 0.35f), new Color(0.2f, 0.6f, 1f, 0.35f), new Color(0.35f, 0.3f, 1f, 0.35f), new Color(0.7f, 0.3f, 1f, 0.35f) };
            for (int i = 0; i < rb.Length; i++)
            {
                var arc = Gfx.MeshObj("Rainbow" + i, Gfx.Torus(width * 1.3f - i * 0.9f, 0.45f, 40, 4), Gfx.Fade(rb[i]), g);
                arc.transform.localPosition = new Vector3(0f, -height * 0.95f, -12f);
            }
        }

        /// A flock of birds circling, wings flapping.
        public static void Birds(Transform root, Vector3 centre, int count)
        {
            var g = new GameObject("Birds").transform;
            g.SetParent(root, false);
            g.position = centre;
            var mat = Mat(new Color(0.95f, 0.95f, 0.98f), 0.3f);
            var rnd = new System.Random(count);
            for (int i = 0; i < count; i++)
            {
                var b = new GameObject("Bird").transform;
                b.SetParent(g, false);
                var w1 = Gfx.Prim(PrimitiveType.Cube, mat, b, new Vector3(-0.6f, 0f, 0f), new Vector3(1.2f, 0.06f, 0.4f));
                var w2 = Gfx.Prim(PrimitiveType.Cube, mat, b, new Vector3(0.6f, 0f, 0f), new Vector3(1.2f, 0.06f, 0.4f));
                var bird = b.gameObject.AddComponent<Bird>();
                bird.wings = new[] { w1.transform, w2.transform };
                bird.radius = 25f + (float)rnd.NextDouble() * 50f;
                bird.height = (float)rnd.NextDouble() * 30f;
                bird.phase = (float)rnd.NextDouble() * 10f;
                bird.speed = 0.2f + (float)rnd.NextDouble() * 0.15f;
            }
        }


        /// The crystal cave behind the waterfall: rock walls and roof wrapped around the track, glowing crystals,
        /// and a curtain of falling water across the entrance that you burst through.
        public static void Cave(Transform root, TrackPath path, float s0, float s1)
        {
            var g = new GameObject("CrystalCave").transform;
            g.SetParent(root, false);
            var rockA = Mat(new Color(0.32f, 0.27f, 0.3f), 0.2f); var rockB = Mat(new Color(0.42f, 0.33f, 0.32f), 0.2f);
            Color[] glow = { new Color(0.3f, 0.95f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.5f, 0.85f) };
            var rnd = new System.Random(21);
            for (float s = s0; s < s1; s += 6f)
            {
                path.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(u, f).normalized;
                var rot = Quaternion.LookRotation(f, u);
                for (int k = 0; k < 7; k++)                       // ring of rocks: walls and roof
                {
                    float a = Mathf.Lerp(-100f, 100f, k / 6f) * Mathf.Deg2Rad;
                    Vector3 dir = r * Mathf.Sin(a) + u * Mathf.Cos(a);
                    var b = Gfx.Prim(PrimitiveType.Cube, rnd.NextDouble() > 0.5 ? rockA : rockB, g, Vector3.zero, new Vector3(5f, 3f + (float)rnd.NextDouble() * 2f, 7f));
                    b.transform.SetPositionAndRotation(p + u * 1.5f + dir * (7.5f + (float)rnd.NextDouble()), rot * Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg));
                }
                if (rnd.NextDouble() > 0.35)                     // crystals growing out of the walls
                {
                    float side = rnd.NextDouble() > 0.5 ? 1f : -1f;
                    var c = new GameObject("CaveCrystal");
                    c.transform.SetParent(g, false);
                    c.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    var col = glow[rnd.Next(glow.Length)];
                    c.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(col, 0.9f, 0f, col * 1.4f);
                    c.transform.position = p + r * side * 5.6f + u * (0.5f + (float)rnd.NextDouble() * 3f);
                    c.transform.rotation = rot * Quaternion.Euler(0f, 0f, side * -35f);
                    c.transform.localScale = new Vector3(0.9f, 2.6f + (float)rnd.NextDouble() * 2f, 0.9f);
                }
            }
            // waterfall curtain across the entrance
            path.Eval(s0 + 2f, out var ep, out var ef, out var eu);
            var cur = new GameObject("WaterCurtain").transform;
            cur.SetParent(g, false);
            cur.SetPositionAndRotation(ep + eu * 4f, Quaternion.LookRotation(ef, eu));
            var sheet = Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0.85f, 0.97f, 1f, 0.6f)), cur, new Vector3(0f, 2f, 0f), new Vector3(16f, 16f, 1f));
            sheet.AddComponent<Scroll>();
            Spray(cur, new Vector3(0f, -4f, 0f), 14f, 30f);
        }

        /// A water geyser blasting up under the crest of the spout hill.
        public static void Geyser(Transform root, Vector3 crest)
        {
            var go = new GameObject("Geyser");
            go.transform.SetParent(root, false);
            go.transform.position = crest + Vector3.down * 30f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.2f; main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 26f); main.startSize = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startColor = new Color(0.85f, 0.97f, 1f, 0.6f); main.gravityModifier = 0.6f; main.maxParticles = 220; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 90f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 2.5f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = SoftPuff();
        }

        /// A tall cliff face along the outside of the wall-run.
        public static void CliffWall(Transform root, TrackPath path, float s0, float s1, float side)
        {
            var g = new GameObject("CliffWall").transform;
            g.SetParent(root, false);
            var rock = Mat(RedRock, 0.1f); var rock2 = Mat(Sandstone, 0.1f);
            var rnd = new System.Random(33);
            for (float s = s0; s < s1; s += 9f)
            {
                path.Eval(s, out var p, out var f, out _);
                Vector3 fl = new Vector3(f.x, 0f, f.z).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, fl);
                float h = 60f + (float)rnd.NextDouble() * 25f;
                var w = Gfx.Prim(PrimitiveType.Cube, rnd.NextDouble() > 0.4 ? rock : rock2, g, Vector3.zero, new Vector3(10f, h, 11f));
                w.transform.SetPositionAndRotation(p + r * side * 9.5f + Vector3.up * (h * 0.5f - 30f), Quaternion.LookRotation(fl) * Quaternion.Euler(0f, (float)rnd.NextDouble() * 14f - 7f, 0f));
                if (rnd.NextDouble() > 0.55)
                    Gfx.Prim(PrimitiveType.Sphere, Mat(Blossom[rnd.Next(Blossom.Length)]), g, Vector3.zero, Vector3.one * 5f).transform.position = w.transform.position + Vector3.up * h * 0.5f;
            }
        }

        /// Dark churning clouds over the storm climb.
        public static void StormClouds(Transform root, TrackPath path, float s0, float s1)
        {
            path.Eval((s0 + s1) * 0.5f, out var p, out _, out _);
            var go = new GameObject("StormClouds");
            go.transform.SetParent(root, false);
            go.transform.position = p + Vector3.up * 10f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.startLifetime = 20f; main.startSpeed = 1.2f; main.startSize = new ParticleSystem.MinMaxCurve(30f, 60f);
            main.startColor = new Color(0.25f, 0.27f, 0.36f, 0.75f); main.maxParticles = 120; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(180f, 50f, 180f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Fade(new Color(1f, 1f, 1f, 1f));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial.SetTexture("_BaseMap", SoftPuff().GetTexture("_BaseMap"));
        }

        static void Spray(Transform parent, Vector3 local, float width, float rate)
        {
            var go = new GameObject("Spray");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f); main.startSize = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startColor = new Color(1f, 1f, 1f, 0.45f); main.maxParticles = 100; main.prewarm = true;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 1f, 3f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = SoftPuff();
        }

        /// A realistic tree: two crossed cut-out cards with a painted tree (Resources/Trees). Returns false if the
        /// texture is missing so the caller can fall back to primitive trees.
        public static bool TreeCard(Transform parent, Vector3 local, float height, string res, System.Random rnd)
        {
            var tex = Resources.Load<Texture2D>(res);
            if (tex == null) return false;
            var mat = Gfx.Cutout(res);
            float w = height * tex.width / (float)tex.height;
            var t = new GameObject("Tree").transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            t.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
            for (int k = 0; k < 2; k++)
            {
                var q = Gfx.Prim(PrimitiveType.Quad, mat, t, new Vector3(0f, height * 0.5f, 0f), new Vector3(w, height, 1f));
                q.transform.localRotation = Quaternion.Euler(0f, k * 90f, 0f);
            }
            return true;
        }

        /// A giant landmark ring framing a vertical loop, so each loop of a triple is recognisable:
        /// 0 sun disc (gold), 1 crystal ring (teal crystals), 2 statue ring (guardian statues / storm ring).
        public static void LoopFrame(Transform root, (Vector3 C, Vector3 Side, float R, float S0) li, int theme, bool desert)
        {
            var g = new GameObject("LoopFrame" + theme).transform;
            g.SetParent(root, false);
            g.SetPositionAndRotation(li.C, Quaternion.LookRotation(li.Side, Vector3.up));
            Color[] cols = desert ? new[] { new Color(1f, 0.75f, 0.2f), new Color(0.3f, 0.95f, 1f), new Color(1f, 0.45f, 0.25f) }
                                  : new[] { new Color(1f, 0.82f, 0.3f), new Color(0.35f, 1f, 0.9f), new Color(0.7f, 0.45f, 1f) };
            var c = cols[Mathf.Clamp(theme, 0, 2)];
            float R = li.R + 7f;
            Gfx.MeshObj("Ring", Gfx.Torus(R, 1.1f, 64, 10), Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f), g).transform.localPosition = new Vector3(0f, 0f, 3f);
            Gfx.MeshObj("Glow", Gfx.Torus(R - 1.6f, 0.25f, 64, 6), Gfx.Glow(c), g).transform.localPosition = new Vector3(0f, 0f, 3f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 3f);
                if (theme == 1)
                {
                    var cr = new GameObject("RingCrystal");
                    cr.transform.SetParent(g, false);
                    cr.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    cr.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(c, 0.95f, 0f, c * 1.5f);
                    cr.transform.localPosition = p; cr.transform.localScale = Vector3.one * 3.2f;
                    cr.transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f - 90f);
                }
                else Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(c), g, p, Vector3.one * (theme == 0 ? 2.2f : 1.4f));
            }
            if (theme == 0)       // a sun disc behind the loop
                Gfx.Prim(PrimitiveType.Cylinder, Gfx.Fade(new Color(c.r, c.g, c.b, 0.28f)), g, new Vector3(0f, 0f, 9f), new Vector3(R * 1.6f, 0.1f, R * 1.6f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (theme == 2)       // two guardian statues at the foot of the loop
            {
                var st = Gfx.Textured(desert ? "Tex/temple" : "Tex/mossrock", Color.white, 1f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var s = new GameObject("Statue").transform; s.SetParent(g, false); s.localPosition = new Vector3(sd * (R + 6f), -R + 8f, 0f);
                    Gfx.Prim(PrimitiveType.Cube, st, s, new Vector3(0f, 0f, 0f), new Vector3(6f, 16f, 5f));
                    Gfx.Prim(PrimitiveType.Cube, st, s, new Vector3(0f, 10.5f, 0f), new Vector3(4.5f, 5f, 4.5f));
                    Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(c), s, new Vector3(0f, 11f, 2.3f), Vector3.one * 1.1f);
                    Gfx.Prim(PrimitiveType.Cube, st, s, new Vector3(0f, -9f, 0f), new Vector3(8f, 2f, 7f));
                }
            }
        }

        static Transform Root(Transform root, string name, Vector3 pos, Vector3 fwd)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(fwd.x, 0f, fwd.z).normalized, Vector3.up));
            return g;
        }

        static Material puff;
        /// Soft round puff texture (generated) for mist, spray and clouds.
        public static Material SoftPuff()
        {
            if (puff != null) return puff;
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * N + x] = new Color(1f, 1f, 1f, a * a);
            }
            t.SetPixels32(px); t.Apply();
            puff = Gfx.Fade(Color.white);
            puff.SetTexture("_BaseMap", t);
            return puff;
        }
    }

    /// Weather along the ride: rain and lightning in the storm, then the golden sunset light after the mega-drop.
    public class WorldMood : MonoBehaviour
    {
        Rider rider; int track; ParticleSystem rain; Light sun; Material sky;
        float stormFrom, stormTo, sunsetFrom; bool sand;
        Color sunDay, tintDay; float nextBolt = 2f, flash; LineRenderer bolt;
        static readonly Color SunsetSun = new Color(1f, 0.62f, 0.35f), SunsetTint = new Color(0.66f, 0.45f, 0.38f);

        public static bool Snow, Bubbles;
        public static WorldMood Create(Rider r, int stormTrack, float stormFrom, float stormTo, float sunsetFrom, bool sand = false)
        {
            var m = new GameObject("WorldMood").AddComponent<WorldMood>();
            m.rider = r; m.track = stormTrack; m.stormFrom = stormFrom; m.stormTo = stormTo; m.sunsetFrom = sunsetFrom; m.sand = sand;
            m.sun = RenderSettings.sun; if (m.sun) m.sunDay = m.sun.color;
            m.sky = RenderSettings.skybox; if (m.sky && m.sky.HasProperty("_Tint")) m.tintDay = m.sky.GetColor("_Tint");
            var go = new GameObject("Rain");
            go.transform.SetParent(r.transform, false);
            go.transform.localPosition = new Vector3(0f, 12f, 8f);
            m.rain = go.AddComponent<ParticleSystem>();
            var main = m.rain.main;
            main.startLifetime = 1f; main.startSpeed = 28f; main.startSize = 0.08f; main.maxParticles = 600;
            main.startColor = sand ? new Color(1f, 0.75f, 0.45f, 0.5f) : new Color(0.8f, 0.9f, 1f, 0.55f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = m.rain.emission; em.rateOverTime = 0f;
            var sh = m.rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 1f, 30f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var pr = m.rain.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 6f;
            pr.sharedMaterial = Gfx.Fade(Color.white);
            if (sand)
            {   // ribbons of blowing sand streaming past you all the time in the desert
                var rb = new GameObject("SandRibbons"); rb.transform.SetParent(r.transform, false); rb.transform.localPosition = new Vector3(-14f, 0.4f, 10f);
                var ps = rb.AddComponent<ParticleSystem>();
                var pm = ps.main; pm.startLifetime = 2.2f; pm.startSpeed = 16f; pm.startSize = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
                pm.startColor = new Color(1f, 0.82f, 0.55f, 0.35f); pm.simulationSpace = ParticleSystemSimulationSpace.World; pm.maxParticles = 220;
                var pe = ps.emission; pe.rateOverTime = 45f;
                var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(1f, 2f, 40f);
                rb.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                var pr2 = ps.GetComponent<ParticleSystemRenderer>(); pr2.renderMode = ParticleSystemRenderMode.Stretch; pr2.lengthScale = 4f; pr2.sharedMaterial = Scenery.SoftPuff();
            }
            if (Bubbles)
            {   // World 5: bubbles and drifting sea motes rising all around you
                var bb = new GameObject("Bubbles"); bb.transform.SetParent(r.transform, false); bb.transform.localPosition = new Vector3(0f, -8f, 16f);
                var bps = bb.AddComponent<ParticleSystem>();
                var bm = bps.main; bm.startLifetime = 5f; bm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f); bm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
                bm.startColor = new Color(0.75f, 0.95f, 1f, 0.7f); bm.simulationSpace = ParticleSystemSimulationSpace.World; bm.maxParticles = 400;
                var be = bps.emission; be.rateOverTime = 70f;
                var bsh = bps.shape; bsh.shapeType = ParticleSystemShapeType.Box; bsh.scale = new Vector3(40f, 40f, 1f);
                bb.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                bps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Additive(Color.white);
            }
            if (Snow)
            {   // soft glittering snow drifting past you all through the Aurora Spires
                var sn = new GameObject("Snowfall"); sn.transform.SetParent(r.transform, false); sn.transform.localPosition = new Vector3(0f, 14f, 18f);
                var ps = sn.AddComponent<ParticleSystem>();
                var pm = ps.main; pm.startLifetime = 4f; pm.startSpeed = 3f; pm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                pm.startColor = new Color(0.9f, 0.95f, 1f, 0.8f); pm.simulationSpace = ParticleSystemSimulationSpace.World; pm.maxParticles = 500;
                var pe = ps.emission; pe.rateOverTime = 110f;
                var psh = ps.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(50f, 1f, 50f);
                sn.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            }
            m.bolt = new GameObject("Lightning").AddComponent<LineRenderer>();
            m.bolt.positionCount = 8; m.bolt.widthMultiplier = 0.9f;
            m.bolt.sharedMaterial = Gfx.Glow(new Color(0.85f, 0.9f, 1f));
            m.bolt.enabled = false;
            return m;
        }

        void Update()
        {
            bool onC = rider.TrackIndex == track && rider.State == Rider.Mode.Track;
            float s = rider.S;
            bool storm = onC && s > stormFrom && s < stormTo;
            float sunset = rider.TrackIndex > track ? 1f : onC ? Mathf.InverseLerp(sunsetFrom, sunsetFrom + 60f, s) : 0f;
            var em = rain.emission; em.rateOverTime = storm ? 420f : 0f;
            if (storm)
            {
                nextBolt -= Time.deltaTime;
                if (nextBolt <= 0f && !sand)
                {
                    nextBolt = Random.Range(1.5f, 3.5f); flash = 1f;
                    Vector3 o = rider.transform.position + rider.transform.forward * Random.Range(40f, 90f) + rider.transform.right * Random.Range(-60f, 60f);
                    for (int i = 0; i < 8; i++)
                        bolt.SetPosition(i, o + new Vector3(Random.Range(-4f, 4f), 70f - i * 11f, Random.Range(-4f, 4f)));
                    bolt.enabled = true;
                    Sfx.Play(Sfx.Land, 1f, 0.3f);
                    NabzInput.Rumble(0.5f, 0.3f);
                }
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            if (flash <= 0.5f) bolt.enabled = false;
            float dark = storm ? (sand ? 0.7f : 0.55f) : 1f;
            if (sun)
            {
                var c = Color.Lerp(sunDay, SunsetSun, sunset) * dark + Color.white * flash * 0.8f;
                sun.color = Color.Lerp(sun.color, c, Time.deltaTime * 3f);
            }
            if (sky && sky.HasProperty("_Tint"))
                sky.SetColor("_Tint", Color.Lerp(sky.GetColor("_Tint"), Color.Lerp(tintDay, SunsetTint, sunset) * Mathf.Lerp(0.6f, 1f, dark) + Color.white * flash * 0.15f, Time.deltaTime * 2f));
        }

        public void ResetMood() { if (sun) sun.color = sunDay; if (sky && sky.HasProperty("_Tint")) sky.SetColor("_Tint", tintDay); }
    }

    public class Spin : MonoBehaviour { public float speed = 20f; void Update() => transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World); }

    /// Makes a waterfall sheet shimmer by sliding its colour slightly over time.
    public class Scroll : MonoBehaviour
    {
        Renderer r; MaterialPropertyBlock mpb;
        void Start() { r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); }
        void Update()
        {
            float k = 0.75f + Mathf.Sin(Time.time * 7f) * 0.08f;
            mpb.SetColor("_BaseColor", new Color(0.85f, 0.97f, 1f, k));
            r.SetPropertyBlock(mpb);
        }
    }

    public class Bird : MonoBehaviour
    {
        public Transform[] wings; public float radius, height, phase, speed;
        Vector3 centre;
        void Start() => centre = transform.parent.position;
        void Update()
        {
            float t = Time.time * speed + phase;
            Vector3 p = centre + new Vector3(Mathf.Cos(t) * radius, height + Mathf.Sin(t * 2f) * 3f, Mathf.Sin(t) * radius);
            Vector3 d = p - transform.position;
            transform.position = p;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
            float flap = Mathf.Sin(Time.time * 9f + phase) * 35f;
            wings[0].localRotation = Quaternion.Euler(0f, 0f, flap);
            wings[1].localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}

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

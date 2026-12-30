using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Greymere
{
    /// Materials, meshes and building blocks. Everything in the slice is built from code at start-up.
    public static class G
    {
        static Shader lit, unlit, particles;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Shader Lit { get { if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit"); return lit; } }
        static Shader Unlit { get { if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit"); return unlit; } }
        static Shader Particles { get { if (particles == null) particles = Shader.Find("Universal Render Pipeline/Particles/Unlit"); return particles; } }

        public static void ClearCache() => cache.Clear();

        public static Material Solid(Color c, float smooth = 0.3f, float metal = 0f, Color? emission = null)
        {
            string key = $"s{c}{smooth}{metal}{emission}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { enableInstancing = true };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            cache[key] = m; return m;
        }

        /// Lit material with a tiling texture from Resources/Tex. Smoothness makes things look wet.
        public static Material Tex(string name, Color tint, float tiling = 1f, float smooth = 0.25f)
        {
            string key = $"t{name}{tint}{tiling}{smooth}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>("Tex/" + name);
            m = new Material(Lit) { enableInstancing = true };
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth);
            if (tex != null) { tex.wrapMode = TextureWrapMode.Repeat; m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            cache[key] = m; return m;
        }

        public static Material Glow(Color c)
        {
            string key = $"g{c}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Unlit) { enableInstancing = true };
            m.SetColor("_BaseColor", c);
            cache[key] = m; return m;
        }

        /// Transparent material (fades, water, overlays). Never cached: callers animate it.
        public static Material Fade(Color tint)
        {
            var m = new Material(Particles);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetColor("_BaseColor", tint);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public static Material Additive(Color tint)
        {
            var m = Fade(tint);
            m.SetFloat("_Blend", 2f); m.SetInt("_DstBlend", (int)BlendMode.One);
            return m;
        }

        public static GameObject Prim(PrimitiveType t, Material mat, Transform parent, Vector3 pos, Vector3 scale, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(t);
            if (!collider) { var c = g.GetComponent<Collider>(); if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c); }
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            return g;
        }

        /// A solid box between two corners (world-aligned), with a collider. Texture tiling follows its size.
        public static GameObject Box(Transform parent, Vector3 a, Vector3 b, Material mat, bool collider = true)
        {
            Vector3 c = (a + b) * 0.5f, s = new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z));
            var g = Prim(PrimitiveType.Cube, mat, parent, c, s, collider);
            g.isStatic = true;
            // one texture tile per 2 m, whatever the box size
            var mpb = new MaterialPropertyBlock();
            mpb.SetVector("_BaseMap_ST", new Vector4(Mathf.Max(0.5f, Mathf.Max(s.x, s.z) / 2f), Mathf.Max(0.5f, Mathf.Max(s.y, Mathf.Min(s.x, s.z)) / 2f), 0f, 0f));
            g.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            return g;
        }

        public static GameObject MeshObj(string name, Mesh mesh, Material mat, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        /// A lumpy, swollen sphere: the base of every body in Greymere. lump = how bloated and uneven.
        public static Mesh Blob(int seed, float lump, int res = 14)
        {
            var src = MakeSphere(res);
            var v = src.vertices;
            var rnd = new System.Random(seed);
            var bumps = new Vector3[7]; var amp = new float[7];
            for (int i = 0; i < 7; i++) { bumps[i] = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f).normalized; amp[i] = (float)rnd.NextDouble() * lump; }
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 n = v[i].normalized; float d = 1f;
                for (int k = 0; k < 7; k++) d += amp[k] * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, bumps[k])), 3f);
                d += Mathf.Sin(n.x * 9f + seed) * Mathf.Sin(n.y * 7f) * 0.04f * lump;
                v[i] = n * 0.5f * d;
            }
            src.vertices = v; src.RecalculateNormals(); src.RecalculateBounds();
            return src;
        }

        static Mesh MakeSphere(int res)
        {
            var verts = new List<Vector3>(); var tris = new List<int>(); var uv = new List<Vector2>();
            for (int y = 0; y <= res; y++)
                for (int x = 0; x <= res * 2; x++)
                {
                    float th = Mathf.PI * y / res, ph = Mathf.PI * x / res;
                    verts.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * 0.5f);
                    uv.Add(new Vector2((float)x / (res * 2), (float)y / res));
                }
            int w = res * 2 + 1;
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res * 2; x++)
                {
                    int i = y * w + x;
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + w);
                    tris.Add(i + 1); tris.Add(i + w + 1); tris.Add(i + w);
                }
            var m = new Mesh(); m.SetVertices(verts); m.SetTriangles(tris, 0); m.SetUVs(0, uv);
            m.RecalculateNormals(); return m;
        }

        /// Surface of revolution from a profile of (radius, height) pairs: gowns, coats, robes, bells.
        public static Mesh Lathe(Vector2[] prof, int seg = 14, float wobble = 0f, int seed = 0)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            var rnd = new System.Random(seed);
            for (int i = 0; i < prof.Length; i++)
                for (int s = 0; s <= seg; s++)
                {
                    float a = 2f * Mathf.PI * s / seg;
                    float r = prof[i].x * (1f + (s % seg == 0 ? 0f : wobble * ((float)rnd.NextDouble() - 0.5f)));
                    v.Add(new Vector3(Mathf.Cos(a) * r, prof[i].y, Mathf.Sin(a) * r));
                    uv.Add(new Vector2((float)s / seg, (float)i / (prof.Length - 1)));
                }
            for (int i = 0; i < prof.Length - 1; i++)
                for (int s = 0; s < seg; s++)
                {
                    int a = i * (seg + 1) + s, b = a + seg + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv);
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static TextMesh Text(Transform parent, Vector3 pos, float size, Color c, string s = "")
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            var tm = g.AddComponent<TextMesh>();
            tm.font = Font; tm.text = s; tm.fontSize = 64; tm.characterSize = size; tm.color = c;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = tm.font.material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return tm;
        }
    }

    /// Something the pipe can hit.
    public interface IHittable
    {
        bool Alive { get; }
        Vector3 HitPoint { get; }
        float HitRadius { get; }
        void Hit(float damage, Vector3 dir);
    }

    public static class Hittables
    {
        public static readonly List<IHittable> All = new List<IHittable>();
        public static IHittable Nearest(Vector3 p, float range)
        {
            IHittable best = null; float bd = range;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var h = All[i];
                if (h == null || (h is Object o && o == null)) { All.RemoveAt(i); continue; }
                if (!h.Alive) continue;
                float d = Vector3.Distance(p, h.HitPoint) - h.HitRadius;
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }
    }
}

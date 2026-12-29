using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nabz
{
    /// Materials, procedural textures and meshes. Everything is built at runtime until the Tripo models replace the
    /// stand-ins. Shaders ship through the keeper materials made by BuildScript.
    public static class Gfx
    {
        public static readonly Color Pearl = new Color(0.97f, 0.96f, 0.93f);
        public static readonly Color Gold = new Color(0.95f, 0.70f, 0.24f);
        public static readonly Color Coral = new Color(1f, 0.42f, 0.29f);
        public static readonly Color Teal = new Color(0.36f, 0.89f, 0.94f);
        public static readonly Color Navy = new Color(0.055f, 0.165f, 0.28f);

        static Shader lit, unlit, particles;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        // Unity "fake null": a scene change can unload cached assets, so always test with != null, never ??=
        // (the World 2 portal and MAIN MENU -> PLAY both reload the scene; stale materials render magenta)
        static Shader Lit { get { if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit"); return lit; } }
        static Shader Unlit { get { if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit"); return unlit; } }
        static Shader Particles { get { if (particles == null) particles = Shader.Find("Universal Render Pipeline/Particles/Unlit"); return particles; } }

        public static Material Solid(Color c, float smooth = 0.4f, float metal = 0f, Color? emission = null)
        {
            string key = $"s{c}{smooth}{metal}{emission}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            cache[key] = m;
            return m;
        }

        /// Lit material with a tiling texture from Resources (falls back to a plain colour if the texture is missing).
        public static Material Textured(string res, Color tint, float tiling = 1f)
        {
            string key = $"t{res}{tint}{tiling}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>(res);
            m = new Material(Lit) { enableInstancing = true };
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.15f);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            cache[key] = m;
            return m;
        }

        /// Alpha-cutout tree card material. Unlit: the painted tree already carries its own light and shade, and an
        /// unlit card never blows out to white when the sun hits its back face.
        public static Material Cutout(string res)
        {
            string key = "c" + res;
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>(res);
            m = new Material(Unlit);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.9f));
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            cache[key] = m;
            return m;
        }

        public static Material Glow(Color c)
        {
            string key = $"g{c}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Unlit) { enableInstancing = true };
            m.SetColor("_BaseColor", c);
            cache[key] = m;
            return m;
        }

        /// Transparent vertex-colour material (vignette, waterfall, speed lines).
        public static Material Fade(Color tint)
        {
            var m = new Material(Particles);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetColor("_BaseColor", tint);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        /// Additive vertex-colour material: aurora curtains, star trails, magic light.
        public static Material Additive(Color tint)
        {
            var m = Fade(tint);
            m.SetFloat("_Blend", 2f);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            return m;
        }

        /// Pearl track surface with gold chevrons pointing forward (v runs along the track).
        public static Material TrackSurface()
        {
            string key = "track" + TrackMesh.Style;
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            bool desert = TrackMesh.Style == 1, ice = TrackMesh.Style == 2;
            if (TrackMesh.Style >= 3) { m = Jetstream(TrackMesh.Style); cache[key] = m; return m; }
            const int W = 128, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var emi = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[W * H];
            var pe = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W - 0.5f;        // -0.5..0.5 across
                float v = (y + 0.5f) / H;               // 0..1 along
                float chevron = v - (0.55f - Mathf.Abs(u) * 0.55f);
                bool gold = Mathf.Abs(u) < 0.28f && chevron > 0f && chevron < 0.14f;
                bool edge = Mathf.Abs(u) > 0.46f;
                Color chev = ice ? new Color(0.8f, 0.5f, 1f) : desert ? new Color(0.25f, 1f, 0.88f) : Gold;
                Color baseC = ice
                    ? Color.Lerp(new Color(0.62f, 0.8f, 0.95f), new Color(0.86f, 0.95f, 1f), Mathf.PerlinNoise(x * 0.05f, y * 0.05f)) * ((Mathf.Abs(Mathf.PerlinNoise(x * 0.11f + 7f, y * 0.11f) - 0.5f) < 0.02f) ? 0.8f : 1f)   // clear glacier ice with cracks
                    : desert
                    ? Color.Lerp(new Color(0.78f, 0.62f, 0.45f), new Color(0.9f, 0.76f, 0.56f), Mathf.PerlinNoise(x * 0.06f, y * 0.06f)) * ((x % 64 == 0 || y % 64 == 0) ? 0.82f : 1f)   // sandstone slabs
                    : Color.Lerp(Pearl, new Color(0.92f, 0.9f, 0.85f), Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.5f);
                Color edgeC = ice ? new Color(0.4f, 0.95f, 1f) : desert ? Gold : Teal;
                Color c = edge ? edgeC : gold ? chev : baseC;
                px[y * W + x] = c;
                pe[y * W + x] = edge ? edgeC * (desert ? 0.35f : 1.2f) : gold ? chev * (desert || ice ? 0.9f : 0.45f) : ice ? baseC * 0.12f : Color.black;
            }
            tex.SetPixels32(px); tex.Apply(true);
            emi.SetPixels32(pe); emi.Apply(true);
            m = new Material(Lit);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", desert ? 0.45f : ice ? 0.92f : 0.75f);
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", emi);
            m.SetColor("_EmissionColor", Color.white * 1.4f);
            cache[key] = m;
            return m;
        }

        /// World 4 jetstream deck: a ribbon of living wind, cream-white with flowing gold and cyan streaks.
        /// The Flow component scrolls it so the wind always rushes toward you.
        // Ribbon palettes by track style: centre, edge, faint glow, streak A, streak B, rim
        static readonly Color[][] Ribbons = {
            new[] { new Color(0.86f, 0.82f, 0.76f), new Color(0.95f, 0.78f, 0.5f), new Color(0.12f, 0.1f, 0.08f), new Color(0.4f, 0.95f, 1f), new Color(1f, 0.8f, 0.3f), new Color(1f, 0.82f, 0.35f) },     // 3 jetstream
            new[] { new Color(0.1f, 0.45f, 0.6f), new Color(0.15f, 0.75f, 0.8f), new Color(0.02f, 0.12f, 0.16f), new Color(1f, 0.55f, 0.25f), new Color(0.7f, 1f, 1f), new Color(0.5f, 1f, 0.95f) },        // 4 water current
            new[] { new Color(0.07f, 0.05f, 0.06f), new Color(0.22f, 0.1f, 0.06f), new Color(0.05f, 0.02f, 0.01f), new Color(0.45f, 0.9f, 1f), new Color(1f, 0.5f, 0.1f), new Color(1f, 0.45f, 0.1f) },     // 5 obsidian forge rail
            new[] { new Color(0.82f, 0.82f, 0.95f), new Color(0.7f, 0.85f, 1f), new Color(0.1f, 0.08f, 0.14f), new Color(1f, 0.45f, 0.85f), new Color(0.4f, 1f, 0.9f), new Color(0.85f, 0.6f, 1f) },       // 6 crystal prism
            new[] { new Color(0.5f, 0.55f, 0.7f), new Color(0.68f, 0.74f, 0.9f), new Color(0.06f, 0.08f, 0.14f), new Color(0.5f, 0.8f, 1f), new Color(0.95f, 0.95f, 1f), new Color(1f, 0.88f, 0.55f) } };     // 7 moonlight rune rail

        static Material Jetstream(int style)
        {
            var pal = Ribbons[Mathf.Clamp(style - 3, 0, Ribbons.Length - 1)];
            const int W = 128, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var emi = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[W * H]; var pe = new Color32[W * H];
            var rnd = new System.Random(3);
            float[] lane = new float[24]; float[] ph = new float[24]; float[] len = new float[24];
            for (int i = 0; i < 24; i++) { lane[i] = (float)rnd.NextDouble(); ph[i] = (float)rnd.NextDouble(); len[i] = 0.08f + (float)rnd.NextDouble() * 0.25f; }
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                float across = Mathf.Abs(u - 0.5f) * 2f;
                Color c = Color.Lerp(pal[0], pal[1], across * across);
                Color e = pal[2] * (1f - across * 0.5f);
                for (int i = 0; i < 24; i++)
                {
                    float du = Mathf.Abs(u - lane[i]) * W;
                    float dv = Mathf.Repeat(v - ph[i], 1f);
                    if (du < 1.2f && dv < len[i])
                    {
                        float k = (1f - dv / len[i]) * (1f - du / 1.2f);
                        Color sc = i % 3 == 0 ? pal[3] : pal[4];
                        c = Color.Lerp(c, sc, k); e += sc * k * 1.1f;
                    }
                }
                if (across > 0.92f) { c = pal[5]; e = c * 0.8f; }
                px[y * W + x] = c; pe[y * W + x] = e;
            }
            tex.SetPixels32(px); tex.Apply(true); emi.SetPixels32(pe); emi.Apply(true);
            var m = new Material(Lit);
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.7f);
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", emi); m.SetColor("_EmissionColor", Color.white * 0.8f);
            return m;
        }

        // ---------- meshes ----------

        public static Mesh Torus(float R, float r, int seg = 48, int side = 12)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg;
                Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R;
                for (int j = 0; j <= side; j++)
                {
                    float b = 2f * Mathf.PI * j / side;
                    Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(c + dir * r); n.Add(dir);
                }
            }
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < side; j++)
            {
                int a0 = i * (side + 1) + j, a1 = a0 + side + 1;
                t.Add(a0); t.Add(a1); t.Add(a0 + 1);
                t.Add(a1); t.Add(a1 + 1); t.Add(a0 + 1);
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// Lathe around Y: profile points (radius, height).
        public static Mesh Lathe(Vector2[] prof, int seg = 16)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg;
                foreach (var pr in prof) v.Add(new Vector3(Mathf.Cos(a) * pr.x, pr.y, Mathf.Sin(a) * pr.x));
            }
            int k = prof.Length;
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < k - 1; j++)
            {
                int a0 = i * k + j, a1 = a0 + k;
                t.Add(a0); t.Add(a0 + 1); t.Add(a1);
                t.Add(a1); t.Add(a0 + 1); t.Add(a1 + 1);
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh shard;
        /// Aether Shard: a faceted energy crystal (hexagonal, pointed at both ends, flat-shaded facets).
        public static Mesh ShardMesh()
        {
            if (shard != null) return shard;
            var prof = new[] { new Vector2(0f, -0.75f), new Vector2(0.32f, -0.25f), new Vector2(0.32f, 0.3f), new Vector2(0f, 0.85f) };
            var m = Lathe(prof, 6);
            // flat shading: unshare vertices so each facet catches the light separately
            var v = m.vertices; var t = m.triangles;
            var nv = new Vector3[t.Length]; var nt = new int[t.Length];
            for (int i = 0; i < t.Length; i++) { nv[i] = v[t[i]]; nt[i] = i; }
            m = new Mesh { vertices = nv, triangles = nt };
            m.RecalculateNormals(); m.RecalculateBounds();
            return shard = m;
        }

        public static GameObject Prim(PrimitiveType t, Material mat, Transform parent, Vector3 pos, Vector3 scale, bool keepCollider = false)
        {
            var g = GameObject.CreatePrimitive(t);
            if (!keepCollider) { var c = g.GetComponent<Collider>(); if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c); }
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            return g;
        }

        public static GameObject MeshObj(string name, Mesh mesh, Material mat, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }
    }
}

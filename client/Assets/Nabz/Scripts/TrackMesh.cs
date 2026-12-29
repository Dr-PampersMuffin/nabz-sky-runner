using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Builds the visible Pearl Track: a deck with teal glowing edges, gold chevrons, a thin underside and support
    /// pylons down to the islands or sea wherever the track is upright.
    public static class TrackMesh
    {
        public const float HalfWidth = 3f;
        /// 0 = World 1 Pearl Track (pearl, gold chevrons, teal edges); 1 = World 2 temple track (sandstone deck,
        /// turquoise glyph chevrons, raised gold rails with a teal light strip).
        public static Vector2 SkipPylons = new Vector2(-1f, -1f);
        public static int Style;
        const float Thick = 0.35f;

        public static GameObject Build(TrackPath path, Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var vb = new List<Vector3>(); var nb = new List<Vector3>(); var tb = new List<int>();
            var rv = new List<Vector3>(); var rn = new List<Vector3>(); var rt = new List<int>();
            var sv = new List<Vector3>(); var st = new List<int>();
            for (int i = 0; i < path.Pos.Count; i++)
            {
                Vector3 p = path.Pos[i], f = path.Fwd[i], u = path.Up[i];
                Vector3 r = Vector3.Cross(u, f).normalized;
                float vcoord = path.S[i] / 7f;
                // raised side rails (both worlds; gold in World 2)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 c0 = p + r * sd * (HalfWidth + 0.15f);
                    rv.Add(c0 - r * 0.22f); rv.Add(c0 - r * 0.22f + u * 0.42f); rv.Add(c0 + r * 0.22f + u * 0.42f); rv.Add(c0 + r * 0.22f);
                    rn.Add(-r); rn.Add(u); rn.Add(u); rn.Add(r);
                    sv.Add(c0 + u * 0.43f - r * 0.07f); sv.Add(c0 + u * 0.43f + r * 0.07f);
                }
                if (i > 0)
                    for (int sd = 0; sd < 2; sd++)
                    {
                        int c = ((i - 1) * 2 + sd) * 4, e = (i * 2 + sd) * 4;
                        for (int k = 0; k < 3; k++) { rt.Add(c + k); rt.Add(c + k + 1); rt.Add(e + k); rt.Add(e + k); rt.Add(c + k + 1); rt.Add(e + k + 1); }
                        int a2 = ((i - 1) * 2 + sd) * 2, b2 = (i * 2 + sd) * 2;
                        st.Add(a2); st.Add(b2); st.Add(a2 + 1); st.Add(a2 + 1); st.Add(b2); st.Add(b2 + 1);
                    }
                v.Add(p - r * HalfWidth); n.Add(u); uv.Add(new Vector2(0f, vcoord));
                v.Add(p + r * HalfWidth); n.Add(u); uv.Add(new Vector2(1f, vcoord));
                // underside and sides
                Vector3 d = -u * Thick;
                vb.Add(p - r * HalfWidth); vb.Add(p - r * HalfWidth + d); vb.Add(p + r * HalfWidth + d); vb.Add(p + r * HalfWidth);
                nb.Add(-r); nb.Add(-u); nb.Add(-u); nb.Add(r);
                if (i > 0)
                {
                    int a = (i - 1) * 2, b = i * 2;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                    int c = (i - 1) * 4, e = i * 4;
                    for (int k = 0; k < 3; k++)
                    {
                        tb.Add(c + k); tb.Add(c + k + 1); tb.Add(e + k);
                        tb.Add(e + k); tb.Add(c + k + 1); tb.Add(e + k + 1);
                    }
                }
            }
            // split into chunks of ~2000 samples to keep meshes small and cullable
            var deck = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            deck.SetVertices(v); deck.SetNormals(n); deck.SetUVs(0, uv); deck.SetTriangles(t, 0); deck.RecalculateBounds();
            var deckGo = Gfx.MeshObj("Deck", deck, Gfx.TrackSurface(), root.transform);
            if (Style >= 3) deckGo.AddComponent<Flow>();

            var under = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            under.SetVertices(vb); under.SetNormals(nb); under.SetTriangles(tb, 0); under.RecalculateNormals(); under.RecalculateBounds();
            Gfx.MeshObj("Under", under, Style == 5 ? Gfx.Textured("Tex/obsidian", new Color(0.6f, 0.5f, 0.5f), 1f) : Style == 6 ? Gfx.Additive(new Color(0.8f, 0.6f, 1f, 0.3f)) : Style == 7 ? Gfx.Textured("Tex/moonrock", new Color(0.75f, 0.8f, 0.95f), 1f) : Style == 4 ? Gfx.Additive(new Color(0.2f, 0.8f, 0.9f, 0.35f)) : Style == 3 ? Gfx.Solid(new Color(0.85f, 0.72f, 0.5f), 0.5f, 0f, new Color(0.2f, 0.14f, 0.06f)) : Style == 2 ? Gfx.Textured("Tex/ice", new Color(0.7f, 0.88f, 1f), 1f) : Style == 1 ? Gfx.Textured("Tex/sandstone", new Color(0.95f, 0.82f, 0.62f), 1f) : Gfx.Solid(new Color(0.85f, 0.82f, 0.76f), 0.5f), root.transform);

            var rails = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            rails.SetVertices(rv); rails.SetNormals(rn); rails.SetTriangles(rt, 0); rails.RecalculateNormals(); rails.RecalculateBounds();
            Gfx.MeshObj("Rails", rails, Style == 5 ? Gfx.Solid(new Color(0.3f, 0.25f, 0.22f), 0.8f, 0.8f, new Color(0.6f, 0.2f, 0.05f)) : Style == 6 ? Gfx.Solid(new Color(0.9f, 0.9f, 1f), 0.98f, 0.5f, new Color(0.3f, 0.25f, 0.5f)) : Style == 7 ? Gfx.Solid(new Color(0.85f, 0.88f, 1f), 0.95f, 1f, new Color(0.25f, 0.3f, 0.5f)) : Style == 4 ? Gfx.Glow(new Color(0.5f, 1f, 0.95f) * 0.7f) : Style == 3 ? Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.2f) : Style == 2 ? Gfx.Solid(new Color(0.85f, 0.92f, 1f), 0.95f, 0.9f, new Color(0.3f, 0.5f, 0.8f) * 0.3f) : Style == 1 ? Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.25f) : Gfx.Solid(new Color(0.93f, 0.92f, 0.9f), 0.8f, 0.2f), root.transform);
            var strip = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var sn = new List<Vector3>(); foreach (var _ in sv) sn.Add(Vector3.up);
            strip.SetVertices(sv); strip.SetNormals(sn); strip.SetTriangles(st, 0); strip.RecalculateBounds();
            Gfx.MeshObj("RailGlow", strip, Gfx.Glow(Style == 5 ? new Color(1f, 0.45f, 0.1f) : Style == 6 ? new Color(0.5f, 1f, 0.95f) : Style == 7 ? new Color(0.55f, 0.8f, 1f) : Style == 4 ? new Color(1f, 0.6f, 0.85f) : Style == 3 ? new Color(0.45f, 0.95f, 1f) : Style == 2 ? new Color(0.75f, 0.45f, 1f) : Style == 1 ? new Color(0.25f, 1f, 0.9f) : new Color(1f, 0.8f, 0.3f)), root.transform);

            // pylons every ~24 m where the deck faces up and is above the sea
            var pylon = Style == 2 ? Gfx.Solid(new Color(0.6f, 0.85f, 1f), 0.95f, 0f, new Color(0.2f, 0.5f, 0.9f) * 0.5f) : Style == 1 ? Gfx.Textured("Tex/temple", Color.white, 1f) : Gfx.Solid(new Color(0.78f, 0.72f, 0.6f), 0.3f);
            for (float s = 12f; s < path.Length; s += 24f)
            {
                if (s > SkipPylons.x && s < SkipPylons.y) continue;       // a shortcut runs underneath here
                if (Style >= 3) break;                                       // the jetstream and the currents need no pillars
                path.Eval(s, out var p, out _, out var u);
                if (u.y < 0.85f || p.y < 4f) continue;
                float h = p.y - Thick;
                if (Style == 2) Gfx.Prim(PrimitiveType.Cylinder, pylon, root.transform, new Vector3(p.x, h * 0.5f, p.z), new Vector3(1.6f, h * 0.5f, 1.6f));   // ice pillars
                else if (Style == 1) Gfx.Prim(PrimitiveType.Cube, pylon, root.transform, new Vector3(p.x, h * 0.5f, p.z), new Vector3(2.2f, h, 2.2f));   // temple piers
                else Gfx.Prim(PrimitiveType.Cylinder, pylon, root.transform, new Vector3(p.x, h * 0.5f, p.z), new Vector3(0.9f, h * 0.5f, 0.9f));
                Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Gfx.Gold, 0.6f, 0.8f), root.transform, new Vector3(p.x, p.y - Thick - 0.25f, p.z), new Vector3(2.4f, 0.3f, 2.4f));
            }
            return root;
        }
    }

    /// Scrolls the jetstream deck so the wind streaks rush toward you, faster at speed.
    public class Flow : MonoBehaviour
    {
        Material m; static float off; static int frame = -1;
        void Start() { m = GetComponent<Renderer>().sharedMaterial; }
        void Update()
        {
            if (m == null || frame == Time.frameCount) return;      // every deck shares one material: scroll it once a frame
            frame = Time.frameCount;
            float v = Rider.SpeedBonus * 0.02f + 0.6f;
            off -= Time.deltaTime * v;
            m.SetTextureOffset("_BaseMap", new Vector2(0f, off)); m.SetTextureOffset("_EmissionMap", new Vector2(0f, off));
        }
    }
}

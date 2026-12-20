using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Builds the visible Pearl Track: a deck with teal glowing edges, gold chevrons, a thin underside and support
    /// pylons down to the islands or sea wherever the track is upright.
    public static class TrackMesh
    {
        public const float HalfWidth = 3f;
        const float Thick = 0.35f;

        public static GameObject Build(TrackPath path, Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var vb = new List<Vector3>(); var nb = new List<Vector3>(); var tb = new List<int>();
            for (int i = 0; i < path.Pos.Count; i++)
            {
                Vector3 p = path.Pos[i], f = path.Fwd[i], u = path.Up[i];
                Vector3 r = Vector3.Cross(u, f).normalized;
                float vcoord = path.S[i] / 7f;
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
            Gfx.MeshObj("Deck", deck, Gfx.TrackSurface(), root.transform);

            var under = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            under.SetVertices(vb); under.SetNormals(nb); under.SetTriangles(tb, 0); under.RecalculateNormals(); under.RecalculateBounds();
            Gfx.MeshObj("Under", under, Gfx.Solid(new Color(0.85f, 0.82f, 0.76f), 0.5f), root.transform);

            // pylons every ~24 m where the deck faces up and is above the sea
            var pylon = Gfx.Solid(new Color(0.78f, 0.72f, 0.6f), 0.3f);
            for (float s = 12f; s < path.Length; s += 24f)
            {
                path.Eval(s, out var p, out _, out var u);
                if (u.y < 0.85f || p.y < 4f) continue;
                float h = p.y - Thick;
                Gfx.Prim(PrimitiveType.Cylinder, pylon, root.transform, new Vector3(p.x, h * 0.5f, p.z), new Vector3(0.9f, h * 0.5f, 0.9f));
                Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(Gfx.Gold, 0.6f, 0.8f), root.transform, new Vector3(p.x, p.y - Thick - 0.25f, p.z), new Vector3(2.4f, 0.3f, 2.4f));
            }
            return root;
        }
    }
}

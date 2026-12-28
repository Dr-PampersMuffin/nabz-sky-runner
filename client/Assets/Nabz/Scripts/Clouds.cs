using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Volumetric-looking clouds from painted cloud sprites (Resources/Clouds/puffs and storm, 2x2 sheets).
    /// Each bank is ONE mesh of camera-facing quads (one draw call), re-faced and sorted back-to-front every
    /// few frames, so the soft edges always blend correctly. Replaces the lumpy sphere clouds.
    public static class Clouds
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static readonly List<CloudMesh> All = new List<CloudMesh>();

        public static Material Mat(string sheet)
        {
            if (mats.TryGetValue(sheet, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>("Clouds/" + sheet);
            m = Gfx.Fade(Color.white);
            m.SetFloat("_Cull", 0f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            mats[sheet] = m;
            return m;
        }

        /// A bank of cloud billboards: each (position, size in metres, tint).
        public static CloudMesh Bank(Transform parent, string sheet, IList<(Vector3 p, float size, Color tint)> clouds, string name = "CloudBank")
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            if (go.transform.lossyScale != Vector3.one && parent != null) { go.transform.SetParent(null, true); go.transform.localScale = Vector3.one; go.transform.SetParent(parent, true); }
            var cm = go.AddComponent<CloudMesh>();
            cm.Init(sheet, clouds);
            All.Add(cm);
            return cm;
        }

        /// Face every bank toward a point now (the screenshot camera, which has no Update to drive it).
        public static void FaceAll(Vector3 eye)
        {
            for (int i = All.Count - 1; i >= 0; i--) { if (All[i] == null) { All.RemoveAt(i); continue; } All[i].Face(eye); }
        }
    }

    public class CloudMesh : MonoBehaviour
    {
        Vector3[] home, pos, vel; float[] size, rot; int[] tile; Color[] tint;
        Mesh mesh; Vector3[] v; Vector2[] uv; Color[] col; int[] order, tris; float[] dist;
        float blastT = -1f; int frame;

        public void Init(string sheet, IList<(Vector3 p, float size, Color tint)> clouds)
        {
            int n = clouds.Count;
            home = new Vector3[n]; pos = new Vector3[n]; vel = new Vector3[n]; size = new float[n]; rot = new float[n]; tile = new int[n]; tint = new Color[n];
            var rnd = new System.Random(n * 31 + sheet.Length);
            for (int i = 0; i < n; i++)
            {
                home[i] = pos[i] = clouds[i].p; size[i] = clouds[i].size; tint[i] = clouds[i].tint;
                tile[i] = rnd.Next(4); rot[i] = ((float)rnd.NextDouble() * 16f - 8f) * Mathf.Deg2Rad;
            }
            v = new Vector3[n * 4]; uv = new Vector2[n * 4]; col = new Color[n * 4]; order = new int[n]; dist = new float[n]; tris = new int[n * 6];
            mesh = new Mesh { name = "CloudBank" };
            mesh.MarkDynamic();
            mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tris;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Clouds.Mat(sheet);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var cam = Camera.main;
            Face(cam != null ? cam.transform.position : Vector3.zero);
        }

        public void Face(Vector3 eye)
        {
            if (mesh == null) return;
            int n = pos.Length;
            int skip = FpsMeter.Level == 0 ? 0 : (int)(n * (FpsMeter.Level == 1 ? 0.4f : 0.65f));    // lite fx: drop the farthest clouds
            for (int i = 0; i < n; i++) { order[i] = i; dist[i] = -(pos[i] - eye).sqrMagnitude; }
            System.Array.Sort(dist, order);                      // farthest first, so nearer clouds blend over them
            float fade = blastT >= 0f ? Mathf.Clamp01(1f - blastT / 2.4f) : 1f;
            for (int k = 0; k < n; k++)
            {
                int i = order[k];
                Vector3 to = eye - pos[i]; to.y = 0f;
                Vector3 right = to.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, to.normalized) : Vector3.right;
                float h = size[i] * 0.5f, c = Mathf.Cos(rot[i]), s = Mathf.Sin(rot[i]);
                Vector3 rx = (right * c + Vector3.up * s) * h, uy = (Vector3.up * c - right * s) * h;
                int b = k * 4;
                v[b] = pos[i] - rx - uy; v[b + 1] = pos[i] + rx - uy; v[b + 2] = pos[i] + rx + uy; v[b + 3] = pos[i] - rx + uy;
                float u0 = (tile[i] % 2) * 0.5f, v0 = (tile[i] / 2) * 0.5f;
                uv[b] = new Vector2(u0, v0); uv[b + 1] = new Vector2(u0 + 0.5f, v0); uv[b + 2] = new Vector2(u0 + 0.5f, v0 + 0.5f); uv[b + 3] = new Vector2(u0, v0 + 0.5f);
                Color t = tint[i]; t.a *= fade; if (k < skip) t.a = 0f;
                col[b] = col[b + 1] = col[b + 2] = col[b + 3] = t;
                int q = k * 6;
                tris[q] = b; tris[q + 1] = b + 2; tris[q + 2] = b + 1; tris[q + 3] = b; tris[q + 4] = b + 3; tris[q + 5] = b + 2;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        void Update()
        {
            if (blastT >= 0f)
            {
                blastT += Time.deltaTime;
                for (int i = 0; i < pos.Length; i++) pos[i] += vel[i] * Time.deltaTime;
                if (blastT > 2.5f) { GetComponent<MeshRenderer>().enabled = false; return; }
            }
            else if ((++frame % 3) != 0) return;                  // re-face every third frame: clouds are big and slow
            var cam = Camera.main;
            if (cam != null) Face(cam.transform.position);
        }

        /// Blow the bank apart (a cloud wall at Mach 1): every cloud flies outward and fades away.
        public void Blast(Vector3 centre, Vector3 push)
        {
            for (int i = 0; i < pos.Length; i++)
            {
                Vector3 d = pos[i] - centre; d.y *= 0.6f;
                vel[i] = d.normalized * Random.Range(40f, 90f) + push;
            }
            blastT = 0f;
        }

        public void Restore()
        {
            blastT = -1f;
            for (int i = 0; i < pos.Length; i++) { pos[i] = home[i]; vel[i] = Vector3.zero; }
            GetComponent<MeshRenderer>().enabled = true;
            var cam = Camera.main; Face(cam != null ? cam.transform.position : Vector3.zero);
        }
    }
}

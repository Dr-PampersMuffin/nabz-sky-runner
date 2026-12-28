using UnityEngine;

namespace Nabz
{
    /// Sculpted 3D models made in our Tripo pipeline (Resources/Models/<name>.obj + <name>_tex.png).
    /// Every builder keeps its shape-built fallback, so a missing model never breaks a world.
    public static class Models
    {
        public static bool Has(string name) => Resources.Load<GameObject>("Models/" + name) != null;

        /// Place model <name> under parent, scaled so its largest size (or height, if byHeight) is `size` metres,
        /// its base at localPos and turned by yaw. Returns null if the model is not in the build.
        public static GameObject Place(Transform parent, string name, float size, Vector3 localPos, float yaw = 0f, bool byHeight = false, float smooth = 0.35f, Color? emission = null)
        {
            var go = Resources.Load<GameObject>("Models/" + name);
            if (go == null) return null;
            var mf = go.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return null;
            var mesh = mf.sharedMesh;
            var b = mesh.bounds;
            float extent = byHeight ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float k = size / Mathf.Max(0.001f, extent);
            var pivot = new GameObject(name + "_Model").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var m = new GameObject("Mesh");
            m.transform.SetParent(pivot, false);
            m.AddComponent<MeshFilter>().sharedMesh = mesh;
            var tex = Resources.Load<Texture2D>("Models/" + name + "_tex");
            var mat = new Material(Gfx.Solid(Color.white, smooth, 0f, emission ?? Color.black));
            if (tex) { mat.SetTexture("_BaseMap", tex); if (emission.HasValue) { mat.SetTexture("_EmissionMap", tex); } }
            m.AddComponent<MeshRenderer>().sharedMaterial = mat;
            m.transform.localScale = Vector3.one * k;
            m.transform.localPosition = new Vector3(-b.center.x * k, -b.min.y * k, -b.center.z * k);   // centred, standing on its base
            return pivot.gameObject;
        }

        /// Hide every renderer under t (the shape-built body) except those under the given keep transforms.
        public static void HideShapes(Transform t, params Transform[] keep)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                bool k = false;
                foreach (var kk in keep) if (kk != null && r.transform.IsChildOf(kk)) { k = true; break; }
                if (!k && !(r is ParticleSystemRenderer)) r.enabled = false;
            }
        }
    }
}

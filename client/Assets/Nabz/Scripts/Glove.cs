using UnityEngine;

namespace Nabz
{
    /// Nabz's glove, seen in first person: navy fingerless glove with teal light lines, bare fingertips, a cuff,
    /// and on the left hand the Sky Band gauntlet screen. Fingers curl with the grip and trigger you squeeze.
    /// Teal light trails stream from the fingertips at speed and while flying.
    public class Glove : MonoBehaviour
    {
        bool left;
        readonly Transform[] fingers = new Transform[4];
        Transform thumb;
        TrailRenderer trail;
        static readonly Color Skin = new Color(0.78f, 0.58f, 0.44f);

        /// Re-skin every glove after a Skin pod (navy base parts take the chosen colour).
        public static void Recolour()
        {
            var m = Gfx.Solid(Progression.SkinColor, 0.45f, 0.15f);
            foreach (var g in Object.FindObjectsByType<Glove>(FindObjectsSortMode.None))
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor") && IsGloveBase(r.sharedMaterial)) r.sharedMaterial = m;
        }
        static bool IsGloveBase(Material mat)
        {
            foreach (var c in Progression.SkinColors) if (mat.GetColor("_BaseColor") == c) return true;
            return false;
        }

        public void Build(bool isLeft)
        {
            left = isLeft;
            float side = left ? -1f : 1f;
            var navy = Gfx.Solid(Progression.SkinColor, 0.45f, 0.15f);
            var teal = Gfx.Glow(Gfx.Teal);
            var skin = Gfx.Solid(Skin, 0.35f);
            var root = new GameObject("GloveModel").transform;
            root.SetParent(transform, false);
            root.localRotation = Quaternion.Euler(20f, 0f, 0f);          // controller pose -> natural hand pose
            root.localPosition = new Vector3(0f, -0.015f, -0.04f);
            // palm and back of hand
            Gfx.Prim(PrimitiveType.Cube, navy, root, new Vector3(0f, 0f, 0.02f), new Vector3(0.085f, 0.03f, 0.09f));
            Gfx.Prim(PrimitiveType.Cube, teal, root, new Vector3(0f, 0.016f, 0.02f), new Vector3(0.012f, 0.004f, 0.08f));
            Gfx.Prim(PrimitiveType.Cube, teal, root, new Vector3(0.025f * side, 0.016f, 0.03f), new Vector3(0.006f, 0.004f, 0.05f));
            // fingers: navy base, bare fingertip
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.03f + i * 0.02f) * side;
                var f = new GameObject("Finger" + i).transform;
                f.SetParent(root, false);
                f.localPosition = new Vector3(x, 0f, 0.065f);
                float len = i == 0 || i == 3 ? 0.06f : 0.07f;
                Gfx.Prim(PrimitiveType.Capsule, navy, f, new Vector3(0f, 0f, len * 0.25f), new Vector3(0.017f, len * 0.25f, 0.017f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Gfx.Prim(PrimitiveType.Capsule, skin, f, new Vector3(0f, 0f, len * 0.7f), new Vector3(0.016f, len * 0.22f, 0.016f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                fingers[i] = f;
            }
            thumb = new GameObject("Thumb").transform;
            thumb.SetParent(root, false);
            thumb.localPosition = new Vector3(-0.045f * side, -0.005f, 0.02f);
            thumb.localRotation = Quaternion.Euler(0f, -40f * side, 0f);
            Gfx.Prim(PrimitiveType.Capsule, navy, thumb, new Vector3(0f, 0f, 0.015f), new Vector3(0.019f, 0.018f, 0.019f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.Prim(PrimitiveType.Capsule, skin, thumb, new Vector3(0f, 0f, 0.042f), new Vector3(0.017f, 0.015f, 0.017f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // cuff and gauntlet
            var cuff = Gfx.Prim(PrimitiveType.Cylinder, navy, root, new Vector3(0f, 0f, -0.05f), new Vector3(0.075f, 0.05f, 0.065f));
            cuff.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Solid(Gfx.Gold, 0.7f, 0.9f), root, new Vector3(0f, 0f, -0.012f), new Vector3(0.078f, 0.006f, 0.068f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (left) Gfx.Prim(PrimitiveType.Cube, teal, root, new Vector3(0f, 0.035f, -0.06f), new Vector3(0.05f, 0.004f, 0.035f));   // Sky Band screen
            // fingertip light trail
            var tip = new GameObject("Trail").transform;
            tip.SetParent(fingers[1], false);
            tip.localPosition = new Vector3(0f, 0f, 0.09f);
            trail = tip.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.35f; trail.startWidth = 0.025f; trail.endWidth = 0f;
            trail.sharedMaterial = Gfx.Fade(new Color(0.36f, 0.89f, 0.94f, 0.8f));
            trail.startColor = new Color(0.6f, 1f, 1f, 0.9f); trail.endColor = new Color(0.36f, 0.89f, 0.94f, 0f);
            trail.emitting = false;
        }

        void Update()
        {
            float grip = left ? NabzInput.GripL : NabzInput.GripR;
            float trig = left ? NabzInput.LeftTrigger : NabzInput.Run;
            for (int i = 0; i < 4; i++)
            {
                float c = i == 0 ? trig : grip;                      // index finger follows the trigger, the rest the grip
                fingers[i].localRotation = Quaternion.Euler(Mathf.Lerp(5f, 85f, c), 0f, 0f);
            }
            thumb.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 35f, grip), (left ? 40f : -40f), 0f);
            var r = GetComponentInParent<Rider>();
            float spd = r == null ? 0f : (r.State == Rider.Mode.Fly ? r.Velocity.magnitude : r.Speed);
            trail.emitting = r != null && (r.State == Rider.Mode.Fly || spd > 24f);
        }
    }
}

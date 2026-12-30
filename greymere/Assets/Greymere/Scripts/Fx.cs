using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// What the player sees on top of the world: words, blood, fades, flashes, splatter and wet prints.
    /// The fade quad's renderer is switched OFF whenever it is clear, so it can never leave a black screen.
    public class Fx : MonoBehaviour
    {
        static Fx I;
        TextMesh say, card; Renderer fadeR, bloodR; Material fadeM, bloodM;
        float sayT, blood, hurt, fadeTarget, fadeNow; Color fadeCol = Color.black;
        readonly Queue<GameObject> prints = new Queue<GameObject>();

        public static void Create(Transform head)
        {
            var g = new GameObject("Fx"); g.transform.SetParent(head, false);
            I = g.AddComponent<Fx>();
            I.say = G.Text(g.transform, new Vector3(0f, -0.28f, 1.4f), 0.0075f, new Color(0.9f, 0.88f, 0.82f));
            I.card = G.Text(g.transform, new Vector3(0f, 0.05f, 1.2f), 0.012f, new Color(0.85f, 0.82f, 0.78f));
            I.say.GetComponent<Renderer>().sortingOrder = 10; I.card.GetComponent<Renderer>().sortingOrder = 11;
            I.bloodM = G.Fade(new Color(0.45f, 0f, 0f, 0f));
            var b = G.Prim(PrimitiveType.Quad, I.bloodM, g.transform, new Vector3(0f, 0f, 0.09f), new Vector3(0.4f, 0.3f, 1f));
            b.GetComponent<Renderer>().sharedMaterial.SetTexture("_BaseMap", Vignette());
            I.bloodR = b.GetComponent<Renderer>(); I.bloodR.enabled = false;
            I.fadeM = G.Fade(new Color(0f, 0f, 0f, 0f)); I.fadeM.renderQueue = 4000;
            var f = G.Prim(PrimitiveType.Quad, I.fadeM, g.transform, new Vector3(0f, 0f, 0.08f), new Vector3(0.5f, 0.4f, 1f));
            I.fadeR = f.GetComponent<Renderer>(); I.fadeR.enabled = false;
            I.cam = head.GetComponent<Camera>();
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = UiLayer;
        }

        public const int UiLayer = 31;
        Camera cam;

        static Texture2D Vignette()
        {
            int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((d - 0.45f) * 1.8f)));
                }
            t.Apply(); return t;
        }

        /// A line of text under your view (thoughts, the radio, what you read).
        public static void Say(string s, float sec) { if (I == null) return; I.say.text = s; I.sayT = sec; }
        /// Big centred card: titles, chapter end.
        public static void Card(string s) { if (I != null) I.card.text = s; }
        public static void Blood(float k) { if (I != null) I.blood = Mathf.Max(I.blood, k); }
        public static void Hurt(float k) { if (I != null) I.hurt = k; }
        /// Fade to a colour (1 = covered).
        public static void Fade(float to, Color c) { if (I == null) return; I.fadeTarget = to; I.fadeCol = c; }
        public static void FadeNow(float a, Color c) { if (I == null) return; I.fadeNow = I.fadeTarget = a; I.fadeCol = c; }
        public static void PauseCard(bool on) { Card(on ? "PAUSED\n\nyou are safe here\n\ncover your eyes again to go back" : ""); FadeNow(on ? 1f : 0f, new Color(0.03f, 0.035f, 0.04f)); }

        public static void FlashAt(Vector3 p, Color c)
        {
            var g = new GameObject("Flash"); g.transform.position = p;
            var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 7f; l.intensity = 8f; l.color = c;
            g.AddComponent<Fader>();
        }

        /// Spray of blood (1) or sparks (0) where the pipe lands.
        public static void Splat(Vector3 p, int kind)
        {
            var g = new GameObject("Splat"); g.transform.position = p;
            var ps = g.AddComponent<ParticleSystem>();
            var m = ps.main; m.startLifetime = 0.8f; m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f); m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            m.gravityModifier = 1.2f; m.maxParticles = 40; m.loop = false; m.duration = 0.2f;
            m.startColor = kind == 1 ? new Color(0.35f, 0.01f, 0.01f) : new Color(1f, 0.8f, 0.4f);
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = kind == 1 ? G.Solid(new Color(0.3f, 0f, 0f), 0.9f) : G.Glow(new Color(1f, 0.8f, 0.4f));
            ps.Play(); Destroy(g, 2f);
        }

        /// A small wet footprint (the burned shoes leave them).
        public static void Print(Vector3 p, Quaternion r)
        {
            if (I == null) return;
            var g = G.Prim(PrimitiveType.Quad, G.Solid(new Color(0.03f, 0.03f, 0.035f), 0.95f), null, p + Vector3.up * 0.012f, new Vector3(0.07f, 0.15f, 1f));
            g.transform.rotation = r * Quaternion.Euler(90f, 0f, 0f);
            I.prints.Enqueue(g); if (I.prints.Count > 40) Destroy(I.prints.Dequeue());
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            sayT -= dt;
            var c = say.color; c.a = Mathf.MoveTowards(c.a, sayT > 0f ? 1f : 0f, dt * 2f); say.color = c;
            blood = Mathf.MoveTowards(blood, 0f, dt * 0.5f);
            float b = Mathf.Max(blood, hurt * 0.6f);
            bloodR.enabled = b > 0.01f; bloodM.SetColor("_BaseColor", new Color(0.45f, 0f, 0f, b));
            fadeNow = Mathf.MoveTowards(fadeNow, fadeTarget, dt * 0.8f);
            // fully faded: show only the words on a plain background (the world is not drawn at all)
            bool blackout = fadeNow >= 0.995f;
            fadeR.enabled = fadeNow > 0.004f && !blackout;
            fadeM.SetColor("_BaseColor", new Color(fadeCol.r, fadeCol.g, fadeCol.b, fadeNow));
            if (cam != null)
            {
                cam.cullingMask = blackout ? (1 << UiLayer) : ~0;
                cam.backgroundColor = blackout ? fadeCol : RenderSettings.fogColor;
            }
        }
    }

    public class Fader : MonoBehaviour
    {
        Light l; float k = 1f;
        void Start() { l = GetComponent<Light>(); }
        void Update() { k -= Time.deltaTime * 4f; if (l) l.intensity = 8f * Mathf.Max(0f, k); if (k <= 0f) Destroy(gameObject); }
    }
}

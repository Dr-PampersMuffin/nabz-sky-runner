using UnityEngine;

namespace Nabz
{
    /// Diegetic HUD: the Sky Band on the left wrist (pearls, speed, Overdrive) and big readable toasts floating
    /// ahead of you. A comfort vignette darkens the edges at high speed and in hard turns, plus speed streaks.
    public class Hud : MonoBehaviour
    {
        static Hud inst;
        TextMesh band, toast;
        Transform toastRoot, vignette;
        Material vigMat;
        ParticleSystem streaks;
        float toastT;
        Rider rider;
        /// Shards picked up this run. Every shard you gain also goes into your BANK (kept forever), which pays
        /// for upgrades in the UPGRADE SHOP. Resets and loading a save change the run count, never the bank.
        public static int Pearls
        {
            get => pearls;
            set { if (value > pearls && !SettingQuietly) Progression.Bank += value - pearls; pearls = value; }
        }
        static int pearls;
        public static bool SettingQuietly;
        public static void SetRunShards(int n) { SettingQuietly = true; Pearls = n; SettingQuietly = false; }
        public static float LaserHeat = -1f;      // -1 = no laser
        static float flash;
        /// Red edge flash when you get hit.
        public static void HitFlash() { flash = 1f; }
        Quaternion lastRot;

        public static void Create(Rider r)
        {
            var g = new GameObject("Hud");
            inst = g.AddComponent<Hud>();
            inst.rider = r;
            inst.band = Text(r.LeftHand, new Vector3(0f, 0.035f, -0.1f), Quaternion.Euler(70f, 0f, 0f), 0.0035f, Gfx.Gold);
            inst.toastRoot = new GameObject("Toast").transform;
            inst.toastRoot.SetParent(r.transform, false);
            inst.toastRoot.localPosition = new Vector3(0f, 1.5f, 3.2f);
            inst.toast = Text(inst.toastRoot, Vector3.zero, Quaternion.identity, 0.022f, Color.white);
            inst.BuildVignette(r.Head);
            inst.BuildStreaks(r.transform);
        }

        static TextMesh Text(Transform parent, Vector3 pos, Quaternion rot, float size, Color c)
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot;
            var tm = g.AddComponent<TextMesh>();
            tm.font = Resources.Load<Font>("NabzFX/NabzFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            g.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            tm.fontSize = 64; tm.characterSize = size; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = c;
            return tm;
        }

        public static void Toast(string msg, float seconds = 3f)
        {
            if (inst == null) return;
            inst.toast.text = msg;
            inst.toastT = seconds;
        }

        void BuildVignette(Transform head)
        {
            // annulus: clear inside, dark outside; inner radius shrinks with speed/turning
            const int seg = 48;
            var v = new Vector3[seg * 2]; var c = new Color[seg * 2]; var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i] = d * 0.5f; v[i + seg] = d * 2.5f;
                c[i] = new Color(1, 1, 1, 0); c[i + seg] = new Color(1, 1, 1, 1);   // white vertices, the material tint sets the colour (black, red when hit)
                int j = (i + 1) % seg;
                t[i * 6] = i; t[i * 6 + 1] = j; t[i * 6 + 2] = i + seg;
                t[i * 6 + 3] = j; t[i * 6 + 4] = j + seg; t[i * 6 + 5] = i + seg;
            }
            var m = new Mesh { vertices = v, colors = c, triangles = t };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 10f);
            vigMat = Gfx.Fade(Color.black);
            vigMat.renderQueue = 4000;
            var g = Gfx.MeshObj("Vignette", m, vigMat, head);
            vignette = g.transform;
            vignette.localPosition = new Vector3(0f, 0f, 0.12f);
        }

        void BuildStreaks(Transform rig)
        {
            var g = new GameObject("SpeedStreaks");
            g.transform.SetParent(rig, false);
            g.transform.localPosition = new Vector3(0f, 1.3f, 14f);
            streaks = g.AddComponent<ParticleSystem>();
            var main = streaks.main;
            main.startLifetime = 0.5f; main.startSpeed = 0f; main.startSize = 0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(1f, 1f, 1f, 0.35f);
            main.maxParticles = 300;
            var sh = streaks.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 4.5f; sh.radiusThickness = 0.4f;
            var vel = streaks.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.z = new ParticleSystem.MinMaxCurve(-40f);
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 2f;
            r.sharedMaterial = Gfx.Fade(new Color(1f, 1f, 1f, 0.5f));
            var em = streaks.emission; em.rateOverTime = 0f;
        }

        void LateUpdate()
        {
            float spd = rider.State == Rider.Mode.Fly ? rider.Velocity.magnitude : rider.Speed;
            string pw = "";
            if (PowerUps.Laser > 0f) pw += $"\n<color=#FF4A3D>LASER {Mathf.CeilToInt(PowerUps.Laser)}s</color>" + (LaserHeat > 0.85f ? " <color=#FFB020>HOT</color>" : "");
            if (PowerUps.Shield > 0f) pw += "\n<color=#4AA0FF>SHIELD ON</color>";
            if (PowerUps.Speed > 0f) pw += $"\n<color=#FFE040>SPEED {Mathf.CeilToInt(PowerUps.Speed)}s</color>";
            band.text = $"{Pearls}  SHARDS\n{Mathf.RoundToInt(spd * 3.6f)} km/h\nOVERDRIVE {Mathf.RoundToInt(rider.Overdrive * 100)}%{pw}";

            toastT -= Time.unscaledDeltaTime;
            toast.gameObject.SetActive(toastT > 0f);

            // vignette strength: speed and how fast the body is turning, scaled by comfort level
            float turnRate = Quaternion.Angle(lastRot, rider.transform.rotation) / Mathf.Max(Time.deltaTime, 1e-3f);
            lastRot = rider.transform.rotation;
            float want = Mathf.Clamp01((spd - 18f) / 30f) * 0.6f + Mathf.Clamp01(turnRate / 120f) * 0.6f;
            want *= rider.ComfortLevel == Comfort.Breeze ? 1f : rider.ComfortLevel == Comfort.Rush ? 0.5f : 0.15f;
            float scale = Mathf.Lerp(0.55f, 0.16f, Mathf.Clamp01(want));
            flash = Mathf.Max(0f, flash - Time.deltaTime * 2.5f);
            if (flash > 0f) scale = Mathf.Min(scale, Mathf.Lerp(0.55f, 0.22f, flash));
            vignette.localScale = Vector3.Lerp(vignette.localScale, Vector3.one * scale, Time.deltaTime * (flash > 0f ? 20f : 6f));
            vigMat.SetColor("_BaseColor", Color.Lerp(Color.black, new Color(0.8f, 0.05f, 0.05f), flash));

            var em = streaks.emission;
            em.rateOverTime = Mathf.Clamp01((spd - 15f) / 35f) * 220f;
        }
    }
}

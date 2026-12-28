using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World 4 speed system. The MACH GAUGE fills from raw speed, near misses, rings, drafting behind sky whales
    /// and hugging the canyon walls. Full gauge (or riding into a CLOUD WALL) breaks the sound barrier: one beat of
    /// silence, a vapour cone bursts around you, a sonic BOOM and a shockwave blast a tunnel through the cloud, and
    /// you surge forward. Speed lines thicken with speed; a soft comfort vignette closes in at the very top end.
    public class SpeedFX : MonoBehaviour
    {
        public static SpeedFX I;
        public float Gauge;                 // 0..1
        public int Booms;
        Rider rider;
        ParticleSystem lines, cone;
        Transform bar, barFill; TextMesh barLabel;
        Renderer vignette; Material vigMat;
        int lastDodges, lastGates;
        float silence, surge, rippleT, hyperFrom, hyperTo = -1f; int hyperTrack = -1;
        readonly List<(int track, float s, Transform wall, bool done)> walls = new List<(int, float, Transform, bool)>();
        readonly Dictionary<Transform, List<(Vector3, float, Color)>> wallClouds = new Dictionary<Transform, List<(Vector3, float, Color)>>();
        readonly List<(Transform T, float t, float life, float r0, float r1, Material m)> waves = new List<(Transform, float, float, float, float, Material)>();

        public static SpeedFX Create(Rider r)
        {
            var g = new GameObject("SpeedFX").AddComponent<SpeedFX>();
            g.rider = r; I = g;
            g.Build();
            return g;
        }

        /// A towering wall of cloud across the track at s: ride into it and the sound barrier breaks.
        /// World 5 renames the barrier: underwater it is a PRESSURE GATE and a PRESSURE WAVE.
        public static string BarrierName = "SOUND BARRIER!", BoomName = "MACH 1!  SONIC BOOM!";
        public static Color WallTint = Color.white;

        public void Wall(Transform root, int track, float s)
        {
            var T = rider.Tracks[track];
            T.Eval(s, out var p, out var f, out var u);
            var w = new GameObject("CloudWall").transform; w.SetParent(root, false);
            w.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(f.x, 0f, f.z).normalized, Vector3.up));
            var rnd = new System.Random((int)s);
            var cl = new List<(Vector3, float, Color)>();
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 4f + (float)rnd.NextDouble() * 80f;
                float sz = 40f + (float)rnd.NextDouble() * 40f;
                float sh = 0.85f + (float)rnd.NextDouble() * 0.15f;
                cl.Add((w.TransformPoint(new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.7f, (float)rnd.NextDouble() * 30f)), sz, new Color(sh * WallTint.r, sh * 0.96f * WallTint.g, sh * 0.95f * WallTint.b, 1f)));
            }
            Clouds.Bank(w, "puffs", cl, "WallClouds");
            wallClouds[w] = cl;
            Gfx.MeshObj("SunCore", Gfx.Torus(10f, 3f, 32, 8), Gfx.Glow(new Color(1f, 0.85f, 0.5f)), w).transform.localPosition = new Vector3(0f, 2f, -2f);
            walls.Add((track, s, w, false));
        }

        /// A stretch where the world goes to hyperspeed: rings collapse toward you, shockwaves ripple the cloud sea.
        public void Hyper(int track, float s0, float s1) { hyperTrack = track; hyperFrom = s0; hyperTo = s1; }

        void Build()
        {
            // speed lines: long thin streaks rushing past in a tube around you
            var lg = new GameObject("SpeedLines"); lg.transform.SetParent(rider.Head, false); lg.transform.localPosition = new Vector3(0f, 0f, 30f);
            lines = lg.AddComponent<ParticleSystem>();
            var m = lines.main; m.startLifetime = 0.6f; m.startSpeed = -90f; m.startSize = 0.06f; m.maxParticles = 400;
            m.startColor = new Color(1f, 0.95f, 0.85f, 0.7f); m.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = lines.emission; em.rateOverTime = 0f;
            var sh = lines.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 7f; sh.radiusThickness = 0.25f;
            lg.transform.localRotation = Quaternion.identity;
            var pr = lines.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 0f; pr.velocityScale = 0.12f;
            pr.sharedMaterial = Gfx.Additive(Color.white);
            // the vapour cone: a burst of white mist flaring out around you as you break the barrier
            var cg = new GameObject("VapourCone"); cg.transform.SetParent(rider.Head, false); cg.transform.localPosition = new Vector3(0f, 0f, 2.5f);
            cone = cg.AddComponent<ParticleSystem>();
            var cm = cone.main; cm.startLifetime = 0.7f; cm.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f); cm.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            cm.startColor = new Color(1f, 1f, 1f, 0.55f); cm.maxParticles = 300; cm.simulationSpace = ParticleSystemSimulationSpace.World; cm.playOnAwake = false;
            var ce = cone.emission; ce.rateOverTime = 0f;
            var cs = cone.shape; cs.shapeType = ParticleSystemShapeType.Cone; cs.angle = 70f; cs.radius = 1.6f;
            cg.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);      // flaring back past you
            cone.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            // the gauge: a slim bar low on your left, like a dashboard
            bar = new GameObject("MachGauge").transform; bar.SetParent(rider.transform, false); bar.localPosition = new Vector3(-0.45f, 0.75f, 0.75f);
            bar.localRotation = Quaternion.Euler(25f, -20f, 0f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.08f, 0.1f, 0.18f), 0.6f), bar, Vector3.zero, new Vector3(0.36f, 0.035f, 0.01f));
            barFill = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.4f, 0.9f, 1f)), bar, new Vector3(-0.17f, 0f, -0.006f), new Vector3(0.001f, 0.025f, 0.004f)).transform;
            barLabel = Stage.Text(bar, new Vector3(0f, 0.04f, 0f), 0.0035f, new Color(1f, 0.9f, 0.6f));
            barLabel.text = "MACH";
            // comfort vignette (Breeze and Rush comfort only)
            var vq = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(vq.GetComponent<Collider>());
            vq.name = "SpeedVignette"; vq.transform.SetParent(rider.Head, false); vq.transform.localPosition = new Vector3(0f, 0f, 0.3f); vq.transform.localScale = Vector3.one * 0.9f;
            vigMat = Gfx.Fade(new Color(0f, 0f, 0f, 0f)); vigMat.SetTexture("_BaseMap", VigTex());
            vignette = vq.GetComponent<Renderer>(); vignette.sharedMaterial = vigMat;
        }

        static Texture2D VigTex()
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float d = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                t.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, (d - 0.55f) / 0.45f)));
            }
            t.Apply();
            return t;
        }

        public void Add(float amount) { Gauge = Mathf.Clamp01(Gauge + amount); }

        void Update()
        {
            float dt = Time.deltaTime;
            bool track = rider.State == Rider.Mode.Track, fly = rider.State == Rider.Mode.Fly;
            float v = track ? rider.Speed : fly ? rider.Velocity.magnitude : 0f;
            // ---- the gauge fills
            if (v > 32f) Add(dt * 0.035f * (v / 40f));
            if (Stage.Dodges > lastDodges) { Add(0.12f * (Stage.Dodges - lastDodges)); Hud.Toast("NEAR MISS!  +MACH", 0.8f); }
            if (Stage.GatesPassed > lastGates) Add(0.08f * (Stage.GatesPassed - lastGates));
            lastDodges = Stage.Dodges; lastGates = Stage.GatesPassed;
            // ---- cloud walls: riding into one always breaks the barrier
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                if (w.done || rider.TrackIndex != w.track || !track) continue;
                if (rider.S >= w.s - 4f)
                {
                    walls[i] = (w.track, w.s, w.wall, true); Boom();
                    if (w.wall) { var cm = w.wall.GetComponentInChildren<CloudMesh>(); if (cm) cm.Blast(w.wall.position, w.wall.forward * 30f); var core = w.wall.Find("SunCore"); if (core) core.gameObject.SetActive(false); }
                }
            }
            if (Gauge >= 1f && (track || fly)) Boom();
            // ---- hyperspeed stretch
            bool hyper = hyperTrack >= 0 && rider.TrackIndex == hyperTrack && track && !rider.OnBranch && rider.S > hyperFrom && rider.S < hyperTo;
            Rider.SpeedBonus = Mathf.MoveTowards(Rider.SpeedBonus, (hyper ? 26f : 8f) * (rider.ComfortLevel == Comfort.Breeze ? 0.5f : 1f) + (surge > 0f ? 12f : 0f), dt * 12f);
            if (hyper)
            {
                rippleT -= dt;
                if (rippleT <= 0f) { rippleT = 0.45f; Wave(new Vector3(rider.transform.position.x, 1f, rider.transform.position.z), 6f, 70f, 1.6f, new Color(1f, 0.8f, 0.55f, 0.5f), true); }
            }
            surge = Mathf.Max(0f, surge - dt);
            // ---- silence beat before the boom
            if (silence > 0f) { silence -= dt; if (silence <= 0f) Bang(); }
            // ---- speed lines, vignette, gauge display
            var em = lines.emission; em.rateOverTime = Mathf.Clamp((v - 28f) * 9f, 0f, 380f) * (1f - 0.35f * FpsMeter.Level);
            var lm = lines.main; lm.startSpeed = -Mathf.Max(60f, v * 2.2f);
            float vig = rider.ComfortLevel == Comfort.Storm ? 0f : Mathf.InverseLerp(48f, 75f, v) * 0.85f;
            vigMat.SetColor("_BaseColor", new Color(0f, 0f, 0f, Mathf.MoveTowards(vigMat.GetColor("_BaseColor").a, vig, dt * 1.5f)));
            barFill.localScale = new Vector3(Mathf.Max(0.001f, 0.34f * Gauge), 0.025f, 0.004f);
            barFill.localPosition = new Vector3(-0.17f + 0.17f * Gauge, 0f, -0.006f);
            barLabel.text = $"MACH {Mathf.Lerp(0.3f, 1f, Gauge):0.00}   {Mathf.RoundToInt(v * 3.6f)} km/h";
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i]; float k = (Time.time - w.t) / w.life;
                if (k >= 1f || w.T == null) { if (w.T) Destroy(w.T.gameObject); waves.RemoveAt(i); continue; }
                w.T.localScale = Vector3.one * Mathf.Lerp(w.r0, w.r1, Mathf.Sqrt(k));
                var c = w.m.GetColor("_BaseColor"); c.a = (1f - k) * 0.6f; w.m.SetColor("_BaseColor", c);
            }
        }

        /// Break the sound barrier: a heartbeat of silence, then the BOOM.
        public void Boom()
        {
            if (silence > 0f) return;
            Gauge = 0f; Booms++;
            silence = 0.35f;
            if (Music.I) Music.I.Duck(0f, 0.9f);
            cone.Emit(220);
            Hud.Toast(BarrierName, 1f);
        }

        void Bang()
        {
            Sfx.Play(Sfx.Clip("sfx_boom"), 1f, 1f);
            NabzInput.Rumble(1f, 0.6f);
            Hud.Toast(BoomName, 1.8f);
            surge = 4f; PowerUps.Speed = Mathf.Max(PowerUps.Speed, 4f);
            if (rider.State == Rider.Mode.Fly) rider.Velocity += rider.Velocity.normalized * 14f;
            else rider.Speed += 14f;
            Vector3 fwd = rider.State == Rider.Mode.Fly ? rider.Velocity.normalized : rider.transform.forward;
            Wave(rider.Head.position + fwd * 6f, 2f, 90f, 1.2f, new Color(1f, 1f, 1f, 0.6f), false, fwd);
            Wave(rider.Head.position + fwd * 14f, 1f, 50f, 0.8f, new Color(1f, 0.85f, 0.5f, 0.6f), false, fwd);
        }

        void Wave(Vector3 at, float r0, float r1, float life, Color c, bool flat, Vector3 dir = default)
        {
            var m = Gfx.Additive(c);
            var g = Gfx.MeshObj("Shockwave", Gfx.Torus(1f, 0.05f, 48, 6), m, null);
            g.transform.position = at;
            g.transform.rotation = flat ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward);
            waves.Add((g.transform, Time.time, life, r0, r1, m));
        }

        public void ResetFX()
        {
            Gauge = 0f;
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i]; walls[i] = (w.track, w.s, w.wall, false);
                if (!w.wall) continue;
                var cm = w.wall.GetComponentInChildren<CloudMesh>(); if (cm) cm.Restore();
                var core = w.wall.Find("SunCore"); if (core) core.gameObject.SetActive(true);
            }
        }
    }

    /// A cloud wall blowing apart as you punch through it at Mach 1.
    public class Burst : MonoBehaviour
    {
        float t; Vector3[] start, dir;
        void Start()
        {
            int n = transform.childCount; start = new Vector3[n]; dir = new Vector3[n];
            for (int i = 0; i < n; i++) { start[i] = transform.GetChild(i).localPosition; dir[i] = (start[i] + Random.insideUnitSphere * 10f).normalized; }
        }
        void Update()
        {
            t += Time.deltaTime;
            for (int i = 0; i < transform.childCount && i < dir.Length; i++)
                transform.GetChild(i).localPosition = start[i] + dir[i] * (t * 70f + t * t * 40f);
            if (t > 3f) gameObject.SetActive(false);
        }
        public void Restore()
        {
            if (start != null) for (int i = 0; i < transform.childCount && i < start.Length; i++) transform.GetChild(i).localPosition = start[i];
            gameObject.SetActive(true); Destroy(this);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// THE BURIED EXPRESS: a huge brass sand train with teal-glowing wheels that races you on its stone viaduct
    /// beside the track. It paces you (slightly ahead, so you are always chasing it), pours steam, whistles, and its
    /// chugging shakes the controllers. Security drones fly over it.
    public class Express : MonoBehaviour
    {
        Rider rider; TrackPath path; int track; float s0, s1, head;
        readonly List<Transform> cars = new List<Transform>();
        readonly List<Transform> wheels = new List<Transform>();
        float chug, whistleT;
        bool started; Transform trainRoot;
        const float Gap = 13f;

        public static Express Create(Rider r, int track, float s0, float s1)
        {
            var e = new GameObject("BuriedExpress").AddComponent<Express>();
            e.rider = r; e.track = track; e.path = r.Tracks[track]; e.s0 = s0; e.s1 = s1; e.head = s0 + 40f;
            e.Build();
            return e;
        }

        void Build()
        {
            var brass = Gfx.Solid(new Color(0.78f, 0.58f, 0.28f), 0.75f, 0.9f);
            var dark = Gfx.Solid(new Color(0.3f, 0.22f, 0.15f), 0.5f, 0.7f);
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f);
            var teal = Gfx.Glow(new Color(0.25f, 1f, 0.9f));
            // locomotive
            trainRoot = new GameObject("Train").transform; trainRoot.SetParent(transform, false);
            var loco = new GameObject("Locomotive").transform; loco.SetParent(trainRoot, false);
            var boiler = Gfx.Prim(PrimitiveType.Cylinder, brass, loco, new Vector3(0f, 3.4f, 1f), new Vector3(3.6f, 5f, 3.6f)); boiler.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.Prim(PrimitiveType.Cylinder, teal, loco, new Vector3(0f, 3.4f, 6.1f), new Vector3(2.6f, 0.08f, 2.6f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.MeshObj("FaceRing", Gfx.Torus(1.8f, 0.3f, 32, 6), gold, loco).transform.localPosition = new Vector3(0f, 3.4f, 6.2f);
            Gfx.Prim(PrimitiveType.Cylinder, brass, loco, new Vector3(0f, 6.4f, 3.5f), new Vector3(1.2f, 1.4f, 1.2f));
            Gfx.Prim(PrimitiveType.Cylinder, gold, loco, new Vector3(0f, 7.9f, 3.5f), new Vector3(1.7f, 0.2f, 1.7f));
            Gfx.Prim(PrimitiveType.Cube, dark, loco, new Vector3(0f, 4.2f, -3.5f), new Vector3(3.8f, 4.6f, 4f));     // cab
            Gfx.Prim(PrimitiveType.Cube, teal, loco, new Vector3(1.95f, 4.6f, -3.5f), new Vector3(0.05f, 1.2f, 2f));
            Gfx.Prim(PrimitiveType.Cube, teal, loco, new Vector3(-1.95f, 4.6f, -3.5f), new Vector3(0.05f, 1.2f, 2f));
            Gfx.Prim(PrimitiveType.Cube, gold, loco, new Vector3(0f, 0.9f, 7f), new Vector3(3.8f, 1.2f, 1.5f)).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f); // cowcatcher
            Wheels(loco, new[] { 3.5f, 0.5f, -2.5f }, 1.7f, brass, teal);
            Steam(loco, new Vector3(0f, 8f, 3.5f));
            cars.Add(loco);
            for (int i = 0; i < 6; i++)
            {
                var car = new GameObject("Carriage" + i).transform; car.SetParent(trainRoot, false);
                Gfx.Prim(PrimitiveType.Cube, i % 2 == 0 ? brass : dark, car, new Vector3(0f, 3.4f, 0f), new Vector3(3.8f, 4.2f, 11f));
                Gfx.Prim(PrimitiveType.Cube, gold, car, new Vector3(0f, 5.6f, 0f), new Vector3(4f, 0.3f, 11.2f));
                for (int w = -2; w <= 2; w++)
                {
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.5f)), car, new Vector3(1.92f, 3.8f, w * 2f), new Vector3(0.05f, 1f, 1.2f));
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.5f)), car, new Vector3(-1.92f, 3.8f, w * 2f), new Vector3(0.05f, 1f, 1.2f));
                }
                Wheels(car, new[] { 3.5f, -3.5f }, 1.1f, brass, teal);
                cars.Add(car);
            }
            trainRoot.gameObject.SetActive(false);
        }

        void Wheels(Transform parent, float[] zs, float r, Material m, Material glow)
        {
            foreach (float z in zs)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var w = new GameObject("Wheel").transform; w.SetParent(parent, false);
                    w.localPosition = new Vector3(sd * 2.05f, r, z);
                    Gfx.Prim(PrimitiveType.Cylinder, m, w, Vector3.zero, new Vector3(r * 2f, 0.15f, r * 2f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Gfx.MeshObj("Rim", Gfx.Torus(r, 0.12f, 24, 4), glow, w).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    Gfx.Prim(PrimitiveType.Cube, m, w, Vector3.zero, new Vector3(0.2f, r * 1.8f, 0.25f));
                    wheels.Add(w);
                }
        }

        static void Steam(Transform parent, Vector3 at)
        {
            var go = new GameObject("Steam"); go.transform.SetParent(parent, false); go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f); main.startSize = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startColor = new Color(1f, 0.98f, 0.95f, 0.65f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 150;
            var em = ps.emission; em.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.5f;
            go.transform.localRotation = Quaternion.Euler(-80f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
        }

        void Update()
        {
            bool near = rider.TrackIndex == track && rider.State == Rider.Mode.Track && !rider.OnBranch && rider.S > s0 - 120f && rider.S < s1 + 40f;
            if (trainRoot.gameObject.activeSelf != near) { trainRoot.gameObject.SetActive(near); if (!near) started = false; }
        }

        void LateUpdate()
        {
            if (rider == null || !trainRoot.gameObject.activeSelf) return;
            float dt = Time.deltaTime;
            // pace the rider: stay ~20 m ahead while you are on the straight, pull away a little when you're slow
            float target = Mathf.Clamp(rider.S + 22f + Mathf.Sin(Time.time * 0.4f) * 6f, s0, s1 + 60f);
            if (!started) { head = Mathf.Max(s0 + 10f, rider.S - 40f); started = true; Hud.Toast("THE BURIED EXPRESS!  Race it and pop its drones", 2.4f); Sfx.Play(Sfx.Clip("sfx_charge"), 0.9f, 0.5f); }
            float spd = Mathf.Max(rider.Speed + (target - head) * 0.8f, 8f);
            head = Mathf.Min(head + spd * dt, s1 + 60f);
            for (int i = 0; i < cars.Count; i++)
            {
                float s = Mathf.Max(0f, head - i * Gap - (i > 0 ? 3f : 0f));
                path.Eval(Mathf.Min(s, path.Length), out var p, out var f, out var u);
                Vector3 fl = new Vector3(f.x, 0f, f.z).normalized, r = Vector3.Cross(Vector3.up, fl);
                cars[i].SetPositionAndRotation(p + r * World2.TrainOffset, Quaternion.LookRotation(fl));
            }
            foreach (var w in wheels) w.Rotate(spd * dt * 40f, 0f, 0f, Space.Self);
            chug -= dt;
            if (chug <= 0f)
            {
                chug = Mathf.Clamp(6f / Mathf.Max(spd, 1f), 0.12f, 0.6f);
                float d = Vector3.Distance(cars[0].position, rider.transform.position);
                if (d < 60f) NabzInput.Rumble(0.15f * (1f - d / 60f) + 0.03f, 0.05f);
                if (Random.value < 0.25f) Sfx.PlayAt(Sfx.Clip("sfx_stomp"), cars[0].position, 0.5f, 1.6f);
            }
            whistleT -= dt;
            if (whistleT <= 0f) { whistleT = 9f; Sfx.PlayAt(Sfx.Clip("sfx_screech"), cars[0].position + Vector3.up * 7f, 0.7f, 0.6f); }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Scout Drones hover over the track. Point your LEFT hand at one and press X to home in and pop it (speed burst).
    /// Hit one by running into it and you drop pearls and lose speed.
    public class Drones : MonoBehaviour
    {
        class D { public Transform T; public Vector3 Home; public bool Dead; public float Ph; }
        readonly List<D> list = new List<D>();
        Rider rider;
        Transform marker;
        D locked;

        public static Drones Create(Rider r)
        {
            var d = new GameObject("Drones").AddComponent<Drones>();
            d.rider = r;
            var m = Gfx.MeshObj("LockOn", Gfx.Torus(0.9f, 0.05f, 4, 4), Gfx.Glow(Gfx.Coral), d.transform);
            d.marker = m.transform;
            m.SetActive(false);
            return d;
        }

        public void Spawn(Vector3 pos)
        {
            var g = new GameObject("ScoutDrone");
            g.transform.SetParent(transform, false);
            g.transform.position = pos;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(new Color(0.55f, 0.58f, 0.62f), 0.6f, 0.4f), g.transform, Vector3.zero, Vector3.one * 1.1f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Coral), g.transform, new Vector3(0f, 0f, -0.45f), Vector3.one * 0.38f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.4f, 0.42f, 0.46f), 0.5f), g.transform, new Vector3(0.7f, 0f, 0f), new Vector3(0.5f, 0.08f, 0.35f));
            Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.4f, 0.42f, 0.46f), 0.5f), g.transform, new Vector3(-0.7f, 0f, 0f), new Vector3(0.5f, 0.08f, 0.35f));
            list.Add(new D { T = g.transform, Home = pos, Ph = Random.value * 6f });
        }

        void Update()
        {
            float t = Time.time;
            Vector3 body = rider.BodyCentre;
            // pick a target: nearest live drone ahead within 35 m inside the left hand's pointing cone (or the gaze)
            locked = null; float best = 35f;
            Vector3 aimFrom = rider.LeftHand.position, aimDir = rider.LeftHand.forward;
            foreach (var d in list)
            {
                if (d.Dead) continue;
                d.T.position = d.Home + new Vector3(Mathf.Sin(t * 1.3f + d.Ph) * 1.5f, Mathf.Sin(t * 2f + d.Ph) * 0.6f, 0f);
                d.T.LookAt(body);
                d.T.Rotate(0f, 180f, 0f);
                Vector3 to = d.T.position - aimFrom;
                float dist = to.magnitude;
                bool inCone = Vector3.Angle(aimDir, to) < 25f || Vector3.Angle(rider.Head.forward, to) < 18f;
                if (dist < best && inCone) { best = dist; locked = d; }
                if ((d.T.position - body).sqrMagnitude < 1.6f * 1.6f) Hit(d);
            }
            marker.gameObject.SetActive(locked != null);
            if (locked != null)
            {
                marker.position = locked.T.position;
                marker.rotation = Quaternion.LookRotation(locked.T.position - rider.Head.position) * Quaternion.Euler(0f, 0f, t * 180f);
                if (NabzInput.Strike) Pop(locked);
            }
        }

        void Pop(D d)
        {
            d.Dead = true; d.T.gameObject.SetActive(false);
            rider.SpeedKick(5f, 0.1f);
            Sfx.Play(Sfx.Pop, 1f, 1.2f);
            Sfx.Play(Sfx.Whoosh, 0.7f, 1.5f);
            NabzInput.Rumble(0.8f, 0.12f, false, true);
            Hud.Pearls += 10;
            Stage.DronesPopped++;
        }

        void Hit(D d)
        {
            d.Dead = true; d.T.gameObject.SetActive(false);
            int lost = Mathf.Min(Hud.Pearls, 10);
            Hud.Pearls -= lost;
            rider.Speed *= 0.6f;
            Sfx.Play(Sfx.Land, 1f, 0.7f);
            NabzInput.Rumble(1f, 0.25f);
            Hud.Toast(lost > 0 ? $"Ouch! Dropped {lost} shards" : "Ouch!");
        }

        public int Count => list.Count;
        public int[] DeadIndices() { var l = new List<int>(); for (int i = 0; i < list.Count; i++) if (list[i].Dead) l.Add(i); return l.ToArray(); }
        public void Restore(int[] dead)
        {
            ResetAll();
            foreach (int i in dead) if (i >= 0 && i < list.Count) { list[i].Dead = true; list[i].T.gameObject.SetActive(false); }
        }

        public void ResetAll()
        {
            foreach (var d in list) { d.Dead = false; d.T.gameObject.SetActive(true); }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Aether Shards, Pulse Cores and Crown Gates, all checked against the rider's body each frame (no physics needed).
    public class Pickups : MonoBehaviour
    {
        class Item { public Transform T; public int Kind; public bool Taken; public float Spin; }
        readonly List<Item> items = new List<Item>();
        readonly List<CrownGate> gates = new List<CrownGate>();
        Rider rider;
        Material pearlMat, coreMat;
        Mesh pearlMesh, coreMesh;

        public static Pickups Create(Rider r)
        {
            var p = new GameObject("Pickups").AddComponent<Pickups>();
            p.rider = r;
            p.pearlMat = Gfx.Solid(new Color(0.75f, 0.97f, 1f), 0.95f, 0.2f, new Color(0.35f, 0.85f, 1f) * 1.3f);
            p.coreMat = Gfx.Solid(Gfx.Coral, 0.8f, 0f, Gfx.Coral * 1.2f);
            p.pearlMesh = Gfx.ShardMesh();
            p.coreMesh = Gfx.Lathe(new[] { new Vector2(0f, -0.5f), new Vector2(0.45f, 0f), new Vector2(0f, 0.5f) }, 5);
            return p;
        }

        public void Pearl(Vector3 pos) => Add(pos, 0, pearlMesh, pearlMat, 0.55f);
        public void StarCore(Vector3 pos) => Add(pos, 1, coreMesh, coreMat, 0.9f);

        void Add(Vector3 pos, int kind, Mesh mesh, Material mat, float scale)
        {
            var g = Gfx.MeshObj(kind == 0 ? "AetherShard" : "PulseCore", mesh, mat, transform);
            g.transform.position = pos;
            g.transform.localScale = Vector3.one * scale;
            items.Add(new Item { T = g.transform, Kind = kind, Spin = Random.Range(0f, 360f) });
        }

        /// Aether Shards along a stretch of track in a pattern: 0 line, 1 slalom, 2 spiral arch over your head.
        public void PearlRun(TrackPath path, float s0, float s1, int pattern, float every = 3f)
        {
            int k = 0;
            for (float s = s0; s < s1 && s < path.Length; s += every, k++)
            {
                path.Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(u, f).normalized;
                Vector3 off;
                switch (pattern)
                {
                    case 1: off = r * Mathf.Sin(k * 0.5f) * 2f + u * 1.2f; break;
                    case 2:
                        float a = k * 0.6f;
                        off = r * Mathf.Cos(a) * 1.6f + u * (1.6f + Mathf.Sin(a) * 1.2f); break;
                    default: off = u * 1.2f; break;
                }
                Pearl(p + off);
            }
        }

        /// A short spiral of shards leading through a gate in the air (for sky dives).
        public void PearlArc(Vector3 gatePos, Vector3 dir)
        {
            dir = dir.normalized;
            Vector3 r = Vector3.Cross(Vector3.up, dir).normalized, u = Vector3.Cross(dir, r);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 0.63f;
                Pearl(gatePos - dir * (12f - k * 2.4f) + r * Mathf.Cos(a) * 2.2f + u * Mathf.Sin(a) * 2.2f);
            }
        }

        public CrownGate Gate(Vector3 pos, Vector3 facing, float radius)
        {
            var g = CrownGate.Create(pos, facing, radius, transform);
            gates.Add(g);
            return g;
        }

        public IReadOnlyList<CrownGate> Gates => gates;
        public int ShardCount { get { int n = 0; foreach (var it in items) if (it.Kind == 0) n++; return n; } }

        void Update()
        {
            Vector3 body = rider.BodyCentre;
            float t = Time.time;
            foreach (var it in items)
            {
                if (it.Taken) continue;
                it.T.rotation = Quaternion.Euler(0f, it.Spin + t * 120f, 0f);
                Vector3 d = body - it.T.position;
                float r = it.Kind == 0 ? 1.5f : 1.8f;
                // magnet: pearls close in when you pass near
                if (d.sqrMagnitude < 9f) it.T.position += d * Mathf.Min(1f, Time.deltaTime * 10f);
                if (d.sqrMagnitude < r * r)
                {
                    it.Taken = true;
                    it.T.gameObject.SetActive(false);
                    if (it.Kind == 0) { Hud.Pearls++; Stage.ShardsGot++; Sfx.PearlChime(); NabzInput.Rumble(0.15f, 0.03f); }
                    else { rider.SpeedKick(4f, 0.35f); Sfx.Play(Sfx.Bell, 0.7f, 1.6f); NabzInput.Rumble(0.5f, 0.1f); Hud.Toast("PULSE CORE!  Overdrive charged"); }
                }
            }
            foreach (var g in gates) g.Check(rider);
        }

        public int[] TakenIndices() { var l = new List<int>(); for (int i = 0; i < items.Count; i++) if (items[i].Taken) l.Add(i); return l.ToArray(); }
        public int[] GateIndices() { var l = new List<int>(); for (int i = 0; i < gates.Count; i++) if (gates[i].Passed) l.Add(i); return l.ToArray(); }
        public void Restore(int[] taken, int[] passed)
        {
            ResetAll();
            foreach (int i in taken) if (i >= 0 && i < items.Count) { items[i].Taken = true; items[i].T.gameObject.SetActive(false); }
            foreach (int i in passed) if (i >= 0 && i < gates.Count) gates[i].Passed = true;
        }

        public void ResetAll()
        {
            foreach (var it in items) { it.Taken = false; it.T.gameObject.SetActive(true); }
            foreach (var g in gates) g.Passed = false;
        }
    }

    /// Giant gold ring with a crown on top. Pass through it for a speed burst and a bell.
    public class CrownGate : MonoBehaviour
    {
        public bool Passed;
        float radius;
        float lastSide;
        Transform ring;

        public static CrownGate Create(Vector3 pos, Vector3 facing, float radius, Transform parent)
        {
            var g = new GameObject("CrownGate");
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing.normalized, Vector3.up));
            var c = g.AddComponent<CrownGate>();
            c.radius = radius;
            var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.25f);
            c.ring = Gfx.MeshObj("Ring", Gfx.Torus(radius, radius * 0.09f), gold, g.transform).transform;
            Gfx.MeshObj("Glow", Gfx.Torus(radius * 0.93f, radius * 0.025f, 48, 6), Gfx.Glow(new Color(1f, 0.95f, 0.75f)), g.transform);
            // crown: five gold spikes on top
            var spike = Gfx.Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(0.35f, 0.4f), new Vector2(0f, 1f) }, 6);
            for (int i = -2; i <= 2; i++)
            {
                var s = Gfx.MeshObj("Spike", spike, gold, g.transform);
                s.transform.localPosition = new Vector3(i * radius * 0.16f, radius * 1.05f, 0f);
                float h = (i == 0 ? 1.0f : Mathf.Abs(i) == 1 ? 0.65f : 0.8f) * radius * 0.42f;
                s.transform.localScale = new Vector3(radius * 0.14f, h, radius * 0.14f);
            }
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Teal), g.transform, new Vector3(0f, radius * 1.05f + radius * 0.45f, 0f), Vector3.one * radius * 0.12f);
            c.lastSide = 1f;
            return c;
        }

        public void Check(Rider r)
        {
            Vector3 local = transform.InverseTransformPoint(r.BodyCentre);
            float side = Mathf.Sign(local.z);
            if (!Passed && lastSide < 0f && side > 0f && new Vector2(local.x, local.y).magnitude < radius * 1.1f)
            {
                Passed = true;
                Stage.GatesPassed++;
                r.SpeedKick(6f, 0.15f);
                Sfx.Play(Sfx.Bell, 1f, 1f);
                NabzInput.Rumble(0.7f, 0.15f);
                Hud.Pearls += 5;
            }
            lastSide = side;
            if (Passed) ring.localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
        }
    }
}

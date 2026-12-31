using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// GIANT RATS: the size of dogs, hairless in patches, eyes milky. They come in packs, fast and low.
    public class Rat : Monster
    {
        Transform tail, head; float squeakT;
        protected override string Scream => "rat_0";
        protected override float ScreamPitch => 0.7f;
        public override Vector3 HitPoint => transform.position + Vector3.up * 0.35f;
        public override float HitRadius => 0.35f;
        public static Rat Spawn(Vector3 pos, float yaw, int seed)
        {
            var g = new GameObject("GiantRat"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var r = g.AddComponent<Rat>(); r.Build(seed); return r;
        }
        void Build(int seed)
        {
            Init();
            HP = 18f; Speed = 3.4f + (seed % 3) * 0.3f; Damage = 9f; Reach = 0.9f; HearRange = 12f; SeeRange = 12f;
            cc.height = 0.6f; cc.radius = 0.25f; cc.center = new Vector3(0f, 0.3f, 0f);
            var fur = G.Tex("chitin", new Color(1.4f, 1.2f, 1.1f), 2f, 0.35f);
            var pink = G.Tex("skin_drowned", new Color(0.85f, 0.55f, 0.55f), 1f, 0.6f);
            Part(body, G.Blob(seed, 0.4f), fur, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.36f, 0.85f), Vector3.zero);
            Part(body, G.Blob(seed + 7, 0.5f), pink, new Vector3(0.12f, 0.36f, -0.1f), new Vector3(0.22f, 0.2f, 0.3f), Vector3.zero);     // a raw bald patch
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 0.34f, 0.48f);
            Part(head, G.Blob(seed + 1, 0.3f), fur, Vector3.zero, new Vector3(0.22f, 0.2f, 0.34f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(head, G.Blob(seed + 2, 0.1f), G.Glow(new Color(0.6f, 0.65f, 0.55f)), new Vector3(s * 0.07f, 0.06f, 0.1f), Vector3.one * 0.04f, Vector3.zero);   // milky eyes
                Part(head, G.Blob(seed + 3, 0.2f), pink, new Vector3(s * 0.09f, 0.12f, -0.02f), new Vector3(0.08f, 0.1f, 0.03f), Vector3.zero);
            }
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.9f, 0.85f, 0.6f), 0.7f), head, new Vector3(0f, -0.06f, 0.17f), new Vector3(0.05f, 0.05f, 0.02f));    // yellow teeth
            tail = new GameObject("Tail").transform; tail.SetParent(body, false); tail.localPosition = new Vector3(0f, 0.3f, -0.42f);
            G.Prim(PrimitiveType.Capsule, pink, tail, new Vector3(0f, 0f, -0.35f), new Vector3(0.04f, 0.35f, 0.04f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 4; k++) Part(body, G.Blob(seed + 10 + k, 0.2f), pink, new Vector3((k % 2 - 0.5f) * 0.3f, 0.06f, (k / 2 - 0.5f) * 0.5f), new Vector3(0.07f, 0.12f, 0.07f), Vector3.zero);
            Snd.Loop("skitter_loop", transform, 0.4f, 9f);
        }
        protected override void Update()
        {
            base.Update();
            squeakT -= Time.deltaTime;
            if (Hunting && squeakT <= 0f) { squeakT = Random.Range(1.2f, 3.5f); Snd.At("rat_" + Random.Range(0, 3), HitPoint, 0.7f, Random.Range(0.6f, 0.9f), 14f); }
        }
        protected override void Animate(float dt, float speed)
        {
            body.localRotation = Quaternion.Euler(Mathf.Sin(t * 22f) * 4f * Mathf.Min(1f, speed), 0f, 0f);
            head.localRotation = Quaternion.Euler(Mathf.Sin(t * 9f) * 6f, Mathf.Sin(t * 5f) * 14f, 0f);
            tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 8f) * 30f, 0f);
        }
    }

    /// SEWER WORKERS: what is left of the maintenance crew. Skulls split open with their own fire axes (still in them),
    /// splintered bone pushing out through the forearms, guts hanging. Slow. Very hard to put down.
    public class Zombie : Monster
    {
        Transform head, armL, armR, jaw;
        protected override string Scream => "zombie_0";
        protected override float ScreamPitch => 0.8f;
        float groanT;
        public static Zombie Spawn(Vector3 pos, float yaw, int seed)
        {
            var g = new GameObject("SewerWorker"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var z = g.AddComponent<Zombie>(); z.Build(seed); return z;
        }
        void Build(int seed)
        {
            Init();
            HP = 95f; Speed = 1.0f + (seed % 2) * 0.25f; Damage = 26f; HearRange = 14f;
            var overall = G.Tex("chitin", new Color(1.1f, 1.25f, 0.9f), 2f, 0.45f);
            var skin = Skin(new Color(0.5f, 0.46f, 0.45f));
            var blood = G.Tex("blood", Color.white, 1f, 0.92f); var meat = G.Tex("flesh", Color.white, 1f, 0.9f);
            Part(body, G.Blob(seed, 0.3f), overall, new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.75f, 0.4f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Part(body, G.Blob(seed + 2 + s, 0.25f), overall, new Vector3(s * 0.15f, 0.42f, 0f), new Vector3(0.22f, 0.85f, 0.22f), Vector3.zero);
            // the belly torn open, guts hanging out
            Part(body, G.Blob(seed + 4, 0.3f), meat, new Vector3(0f, 1.0f, 0.17f), new Vector3(0.34f, 0.3f, 0.12f), Vector3.zero);
            for (int k = 0; k < 3; k++) Part(body, G.Blob(seed + 5 + k, 0.5f), meat, new Vector3(-0.06f + k * 0.06f, 0.75f - k * 0.08f, 0.22f), new Vector3(0.09f, 0.32f, 0.09f), new Vector3(10f, 0f, k * 15f - 15f));
            Drip(body, 12f);
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 1.72f, 0.04f);
            // the skull split down the middle, an axe still buried in it
            for (int s = -1; s <= 1; s += 2) Part(head, G.Blob(seed + 9, 0.3f), skin, new Vector3(s * 0.075f, 0f, 0f), new Vector3(0.14f, 0.3f, 0.26f), new Vector3(0f, 0f, s * 12f));
            Part(head, G.Blob(seed + 10, 0.4f), meat, new Vector3(0f, 0.05f, 0f), new Vector3(0.05f, 0.24f, 0.22f), Vector3.zero);      // brain in the gap
            Part(head, G.Blob(seed + 11, 0.2f), blood, new Vector3(0f, -0.06f, 0.13f), new Vector3(0.18f, 0.2f, 0.03f), Vector3.zero);
            var axe = new GameObject("Axe").transform; axe.SetParent(head, false); axe.localPosition = new Vector3(0f, 0.18f, -0.02f); axe.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.55f, 0.55f, 0.58f), 0.7f, 0.9f), axe, new Vector3(0f, 0f, 0f), new Vector3(0.02f, 0.16f, 0.22f));
            G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.55f, 0.08f, 0.05f), 0.5f), axe, new Vector3(0f, 0.38f, -0.06f), new Vector3(0.035f, 0.32f, 0.035f));
            jaw = new GameObject("Jaw").transform; jaw.SetParent(head, false); jaw.localPosition = new Vector3(0f, -0.14f, 0.1f);
            Part(jaw, G.Blob(seed + 12, 0.2f), G.Solid(new Color(0.05f, 0f, 0f), 0.9f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.05f), Vector3.zero);
            armL = Arm(-1, seed, skin, overall); armR = Arm(1, seed + 1, skin, overall);
            Snd.Loop("nurse_breath", head, 0.5f, 10f).pitch = 0.6f;
        }
        Transform Arm(int s, int seed, Material skin, Material sleeve)
        {
            var sh = new GameObject("Arm").transform; sh.SetParent(body, false); sh.localPosition = new Vector3(s * 0.36f, 1.42f, 0f);
            Part(sh, G.Blob(seed + 20, 0.2f), sleeve, new Vector3(0f, -0.25f, 0f), new Vector3(0.15f, 0.5f, 0.15f), Vector3.zero);
            Part(sh, G.Blob(seed + 21, 0.25f), skin, new Vector3(0f, -0.65f, 0.02f), new Vector3(0.11f, 0.4f, 0.11f), Vector3.zero);
            Bone(sh, new Vector3(s * 0.04f, -0.6f, 0.07f), new Vector3(30f, 0f, s * 40f), 0.25f);            // bone splintered out of the forearm
            Bone(sh, new Vector3(0f, -0.88f, 0.02f), new Vector3(15f, 0f, s * 10f), 0.12f);                   // a finger with no flesh left
            return sh;
        }
        protected override void Update()
        {
            base.Update();
            groanT -= Time.deltaTime;
            if (groanT <= 0f && Alive) { groanT = Random.Range(3f, 7f); Snd.At("zombie_" + Random.Range(0, 3), HitPoint + Vector3.up * 0.4f, Hunting ? 1f : 0.6f, Random.Range(0.8f, 1f), 18f); }
        }
        protected override void Animate(float dt, float speed)
        {
            float k = t * (1.2f + speed * 1.5f);
            body.localRotation = Quaternion.Euler(10f + Mathf.Sin(k * 0.5f) * 5f, 0f, Mathf.Sin(k) * 9f);
            head.localRotation = Quaternion.Euler(25f + Mathf.Sin(t * 0.9f) * 10f, Mathf.Sin(t * 0.5f) * 15f, -30f + Mathf.Sin(t * 1.3f) * 8f);
            jaw.localRotation = Quaternion.Euler(Hunting ? 35f + Mathf.Sin(t * 7f) * 10f : 15f, 0f, 0f);
            float reach = Hunting && DistToPlayer < 3f ? -85f : -25f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(reach + Mathf.Sin(k) * 15f, 0f, 8f), dt * 3f);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(reach - Mathf.Sin(k) * 15f, 0f, -8f), dt * 3f);
        }
    }

    /// HEADLESS ROACHES: cockroaches as long as a man's leg, with no heads. A wet stump where the head was,
    /// still pumping. They don't need to see you. They are very fast, and they never stop.
    public class Roach : Monster
    {
        readonly List<Transform> legs = new List<Transform>(); Transform shell;
        protected override string Scream => "hiss";
        protected override float ScreamPitch => 0.8f;
        public override Vector3 HitPoint => transform.position + Vector3.up * 0.3f;
        public override float HitRadius => 0.45f;
        public static Roach Spawn(Vector3 pos, float yaw, int seed)
        {
            var g = new GameObject("HeadlessRoach"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var r = g.AddComponent<Roach>(); r.Build(seed); return r;
        }
        void Build(int seed)
        {
            Init();
            HP = 40f; Speed = 4.2f; Damage = 14f; Reach = 1.1f; HearRange = 16f; SeeRange = 0f;
            cc.height = 0.5f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.25f, 0f);
            var chitin = G.Tex("chitin", Color.white, 1f, 0.85f);
            shell = Part(body, G.Blob(seed, 0.25f), chitin, new Vector3(0f, 0.25f, 0f), new Vector3(0.55f, 0.22f, 1.1f), Vector3.zero);
            for (int k = 0; k < 4; k++) G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.05f, 0.03f, 0.02f), 0.8f), body, new Vector3(0f, 0.36f, -0.35f + k * 0.18f), new Vector3(0.5f, 0.01f, 0.02f));   // shell plates
            // the neck stump: torn, pulsing, oozing
            Part(body, G.Blob(seed + 1, 0.5f), G.Tex("flesh", Color.white, 1f, 0.95f), new Vector3(0f, 0.25f, 0.55f), new Vector3(0.26f, 0.18f, 0.12f), Vector3.zero).gameObject.AddComponent<Breathe>();
            Part(body, G.Blob(seed + 2, 0.3f), G.Glow(new Color(0.55f, 0.6f, 0.15f)), new Vector3(0f, 0.26f, 0.61f), new Vector3(0.12f, 0.08f, 0.04f), Vector3.zero);   // the ooze
            var leg = G.Solid(new Color(0.12f, 0.07f, 0.04f), 0.7f);
            for (int i = 0; i < 6; i++)
            {
                int s = i % 2 == 0 ? -1 : 1; float z = -0.3f + (i / 2) * 0.3f;
                var j = new GameObject("Leg").transform; j.SetParent(body, false); j.localPosition = new Vector3(s * 0.22f, 0.25f, z);
                var l = G.Prim(PrimitiveType.Cylinder, leg, j, new Vector3(s * 0.22f, -0.1f, 0f), new Vector3(0.025f, 0.24f, 0.025f)); l.transform.localRotation = Quaternion.Euler(0f, 0f, s * 60f);
                legs.Add(j);
            }
            for (int s = -1; s <= 1; s += 2) { var a = G.Prim(PrimitiveType.Cylinder, leg, body, new Vector3(s * 0.12f, 0.33f, 0.55f), new Vector3(0.01f, 0.35f, 0.01f)); a.transform.localRotation = Quaternion.Euler(60f, s * 30f, 0f); }    // antennae, still twitching on the stump
            Drip(body, 5f);
            Snd.Loop("skitter_loop", transform, 0.7f, 12f).pitch = 0.75f;
        }
        protected override bool Senses() => P != null && (DistToPlayer < 3f || DistToPlayer < HearRange * (0.3f + P.NoiseLevel));
        protected override void Animate(float dt, float speed)
        {
            float k = t * (6f + speed * 6f);
            for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(k + i * 1.7f) * 30f, Mathf.Cos(k + i * 1.7f) * 10f);
            shell.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 0.5f) * 3f);
        }
    }

    /// MUTATED SPIDERS: a body like a swollen sac of veined skin, too many legs, some of them human fingers.
    /// They wait on the ceiling and drop onto you.
    public class Spider : Monster
    {
        readonly List<Transform> legs = new List<Transform>(); bool onCeiling = true; float ceilingY; Transform sac;
        protected override string Scream => "hiss";
        protected override float ScreamPitch => 1.2f;
        public override Vector3 HitPoint => transform.position + Vector3.up * (onCeiling ? -0.2f : 0.45f);
        public static Spider Spawn(Vector3 pos, int seed)
        {
            var g = new GameObject("MutatedSpider"); g.transform.position = pos;
            var s = g.AddComponent<Spider>(); s.Build(seed); return s;
        }
        void Build(int seed)
        {
            Init();
            HP = 45f; Speed = 3f; Damage = 18f; Reach = 1.2f; HearRange = 7f;
            cc.enabled = false; ceilingY = transform.position.y;
            body.localRotation = Quaternion.Euler(180f, 0f, 0f);
            var skin = Skin(new Color(0.75f, 0.6f, 0.55f)); var leg = G.Tex("chitin", Color.white, 1f, 0.8f);
            sac = Part(body, G.Blob(seed, 0.7f), skin, new Vector3(0f, 0.45f, -0.15f), new Vector3(0.6f, 0.5f, 0.75f), Vector3.zero);
            sac.gameObject.AddComponent<Breathe>();
            Part(body, G.Blob(seed + 1, 0.4f), G.Tex("flesh", Color.white, 1f, 0.9f), new Vector3(0f, 0.42f, 0.3f), new Vector3(0.3f, 0.25f, 0.3f), Vector3.zero);
            for (int e = 0; e < 6; e++) Part(body, G.Blob(seed + 20 + e, 0.1f), G.Glow(new Color(0.9f, 0.15f, 0.1f)), new Vector3((e % 3 - 1) * 0.07f, 0.5f + (e / 3) * 0.05f, 0.44f), Vector3.one * 0.035f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                int s = i % 2 == 0 ? -1 : 1; float z = -0.25f + (i / 2) * 0.17f;
                var j = new GameObject("Leg").transform; j.SetParent(body, false); j.localPosition = new Vector3(s * 0.22f, 0.45f, z);
                var upper = G.Prim(PrimitiveType.Cylinder, leg, j, new Vector3(s * 0.3f, 0.15f, 0f), new Vector3(0.035f, 0.35f, 0.035f)); upper.transform.localRotation = Quaternion.Euler(0f, 0f, s * -55f);
                var lower = G.Prim(PrimitiveType.Cylinder, i == 2 || i == 5 ? skin : leg, j, new Vector3(s * 0.62f, -0.2f, 0f), new Vector3(0.03f, 0.35f, 0.03f)); lower.transform.localRotation = Quaternion.Euler(0f, 0f, s * 20f);
                if (i == 2 || i == 5) G.Prim(PrimitiveType.Sphere, skin, j, new Vector3(s * 0.7f, -0.52f, 0f), new Vector3(0.05f, 0.04f, 0.07f));   // a human fingernail at the tip
                legs.Add(j);
            }
            Drip(body, 4f);
        }
        public void DropNow() { if (!onCeiling) return; StartCoroutine(Drop()); }
        System.Collections.IEnumerator Drop()
        {
            onCeiling = false; Hunting = true;
            if (CanJump) JumpScare(); else Snd.At("hiss", HitPoint, 1f, 1.2f, 15f);
            float v = 0f;
            while (transform.position.y > 0.05f) { v += 9.8f * Time.deltaTime; transform.position += Vector3.down * v * Time.deltaTime; body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, Time.deltaTime * 8f); yield return null; }
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            body.localRotation = Quaternion.identity;
            cc.enabled = true;
            Snd.At("splat", transform.position, 0.8f, 1.2f, 12f);
        }
        protected override void Update()
        {
            if (!Alive || P == null) return;
            if (onCeiling)
            {   // waits upside down until you walk under it
                t += Time.deltaTime;
                Animate(Time.deltaTime, 0.2f);
                if (DistToPlayer < 2.4f) DropNow();
                return;
            }
            if (cc.enabled) base.Update();
        }
        protected override void Animate(float dt, float speed)
        {
            float k = t * (3f + speed * 5f);
            for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(k + i) * 12f, Mathf.Sin(k + i * 1.3f) * 25f, 0f);
        }
    }

    /// LARGE WORMS: pale, segmented, as thick as a thigh, with a round mouth of teeth. They burst out of the water
    /// and the walls, lunge, and pull back.
    public class Worm : Monster
    {
        readonly List<Transform> segs = new List<Transform>(); Vector3 root; float lunge, cd = 2f;
        protected override string Scream => "worm_roar";
        protected override float ScreamPitch => 1.8f;
        public override Vector3 HitPoint => segs.Count > 0 ? segs[segs.Count - 1].position : transform.position;
        public static Worm Spawn(Vector3 pos, int seed)
        {
            var g = new GameObject("Worm"); g.transform.position = pos;
            var w = g.AddComponent<Worm>(); w.Build(seed); return w;
        }
        void Build(int seed)
        {
            Init();
            HP = 55f; Damage = 20f; HearRange = 9f; cc.enabled = false; root = transform.position;
            var skin = Skin(new Color(0.95f, 0.8f, 0.75f));
            for (int i = 0; i < 10; i++)
            {
                var s = Part(body, G.Blob(seed + i, 0.25f), skin, Vector3.zero, Vector3.one * (0.42f - i * 0.012f), Vector3.zero);
                segs.Add(s);
            }
            var mouth = segs[segs.Count - 1];
            Part(mouth, G.Blob(seed + 30, 0.3f), G.Solid(new Color(0.15f, 0f, 0.02f), 0.9f), new Vector3(0f, 0f, 0.42f), new Vector3(0.7f, 0.7f, 0.2f), Vector3.zero);
            for (int k = 0; k < 10; k++) { float a = k * 36f * Mathf.Deg2Rad; var tooth = G.Prim(PrimitiveType.Cube, G.Tex("bone", Color.white, 1f, 0.6f), mouth, new Vector3(Mathf.Cos(a) * 0.28f, Mathf.Sin(a) * 0.28f, 0.48f), new Vector3(0.05f, 0.05f, 0.18f)); tooth.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            Drip(mouth, 8f);
        }
        protected override void Update()
        {
            if (!Alive || P == null || P.Paused) return;
            t += Time.deltaTime; cd -= Time.deltaTime;
            float d = Vector3.Distance(Flat(root), Flat(P.Feet));
            if (!Hunting && d < HearRange) { Hunting = true; if (CanJump && d < 6f) JumpScare(); else Snd.At("worm_roar", root, 0.8f, 1.8f, 20f); }
            if (Hunting && d < 4.5f && cd <= 0f && lunge <= 0f) { lunge = 1.4f; cd = 3f; Snd.At("worm_roar", root, 1f, 2f, 20f); }
            float out01 = Hunting ? (lunge > 0f ? Mathf.Sin((1.4f - lunge) / 1.4f * Mathf.PI) : 0.25f) : 0f;
            lunge -= Time.deltaTime;
            Vector3 target = Vector3.Lerp(root + Vector3.up * 0.5f, P.Chest, out01 * 0.95f);
            for (int i = 0; i < segs.Count; i++)
            {
                float k = (float)i / (segs.Count - 1);
                Vector3 up = root + Vector3.up * (k * 2.2f * (0.2f + out01));
                Vector3 p = Vector3.Lerp(root, Vector3.Lerp(up, target, k * k), k) + new Vector3(Mathf.Sin(t * 3f + i) * 0.12f, 0f, Mathf.Cos(t * 2.5f + i) * 0.12f) * (1f - out01);
                segs[i].position = p;
                if (i > 0) segs[i].rotation = Quaternion.LookRotation(segs[i].position - segs[i - 1].position + Vector3.forward * 0.001f);
            }
            if (lunge > 0.5f && lunge < 0.8f && Vector3.Distance(HitPoint, P.Chest) < 0.9f && attackCd <= 0f) { attackCd = 1.2f; P.Hurt(Damage, root); }
            attackCd -= Time.deltaTime;
        }
        protected override void Animate(float dt, float speed) { }
        protected override void Die() { foreach (var s in segs) s.gameObject.AddComponent<Fall>(); enabled = false; Destroy(gameObject, 15f); }
    }

    /// THE GUT WORM: the thing that lives in the drained channel. Its mouth is wider than the tunnel.
    /// It cannot be fought. It rises behind you and follows you down the Gut at running speed.
    public class GutWorm : MonoBehaviour
    {
        readonly List<Transform> segs = new List<Transform>(); float t, roarT; bool stopped; Vector3 head;
        public static GutWorm Spawn(Vector3 at)
        {
            var g = new GameObject("GutWorm"); g.transform.position = at;
            var w = g.AddComponent<GutWorm>(); w.Build(); return w;
        }
        void Build()
        {
            var skin = G.Tex("skin_drowned", new Color(0.9f, 0.72f, 0.68f), 1f, 0.7f);
            var meat = G.Tex("flesh", Color.white, 1f, 0.9f);
            for (int i = 0; i < 18; i++)
            {
                var s = G.MeshObj("Seg", G.Blob(500 + i, 0.3f), i % 3 == 0 ? meat : skin, transform);
                s.transform.localScale = Vector3.one * (3.6f - i * 0.06f);
                segs.Add(s.transform);
            }
            var mouth = segs[0];
            G.MeshObj("Throat", G.Blob(530, 0.2f), G.Solid(new Color(0.08f, 0f, 0.01f), 0.95f), mouth).transform.localPosition = new Vector3(0f, 0f, 0.42f);
            mouth.Find("Throat").localScale = new Vector3(0.75f, 0.75f, 0.1f);
            for (int k = 0; k < 18; k++) { float a = k * 20f * Mathf.Deg2Rad; var tooth = G.Prim(PrimitiveType.Cube, G.Tex("bone", Color.white, 1f, 0.6f), mouth, new Vector3(Mathf.Cos(a) * 0.33f, Mathf.Sin(a) * 0.33f, 0.47f), new Vector3(0.03f, 0.03f, 0.14f)); tooth.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); }
            head = transform.position;
            Snd.At("worm_roar", head, 1f, 0.6f, 80f); Snd.Head("stinger", 1f, 0.7f); GInput.Rumble(1f, 1.5f);
            Fx.Blood(0.3f);
        }
        public void Stop() { stopped = true; }
        void Update()
        {
            var p = Player.I; if (p == null || p.Paused) return;
            t += Time.deltaTime; roarT -= Time.deltaTime;
            if (roarT <= 0f) { roarT = Random.Range(2.5f, 4.5f); Snd.At("worm_roar", head, 1f, Random.Range(0.55f, 0.75f), 80f); GInput.Rumble(0.6f, 0.6f); }
            if (!stopped)
            {   // rise out of the channel, then chase down the Gut, always a few metres behind
                Vector3 goal = new Vector3(Mathf.Clamp(p.Feet.x, -2f, 2f), 1.6f + Mathf.Sin(t * 2f) * 0.4f, p.Feet.z - 5.5f);
                if (t < 2.5f) goal = new Vector3(0f, -3f + t * 1.9f, 128f);
                float sp = (head - goal).magnitude > 9f ? 7.5f : 4.6f;
                head = Vector3.MoveTowards(head, goal, sp * Time.deltaTime);
                if (Vector3.Distance(head, p.Chest) < 2.4f && !p.Invulnerable) { p.Hurt(60f, head); head -= (p.Chest - head).normalized * 3f; }
            }
            Vector3 prev = head;
            for (int i = 0; i < segs.Count; i++)
            {
                Vector3 want = i == 0 ? head : segs[i - 1].position - (segs[i - 1].forward) * 2.2f;
                if (i > 0 && want.y < -3f) want.y = -3f;
                segs[i].position = i == 0 ? head : Vector3.Lerp(segs[i].position, want, 0.25f);
                Vector3 look = i == 0 ? (p.Chest - head) : (segs[i - 1].position - segs[i].position);
                if (look.sqrMagnitude > 0.001f) segs[i].rotation = Quaternion.LookRotation(look);
            }
        }
    }
}

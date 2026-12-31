using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// WARD SISTERS: nurses who never went home. Their heads hang sideways on broken necks, the face hidden behind a
    /// surgical mask stitched into the skin. They wander the dark wards with a syringe in the hand, twitching.
    /// They hear you before they see you. The needle goes in deep.
    public class Sister : Monster
    {
        Transform head, armR, armL, syringe;
        float twitchT;
        protected override string Scream => "scream";
        protected override float ScreamPitch => 1.25f;
        public static Sister Spawn(Vector3 pos, float yaw, int seed)
        {
            var g = new GameObject("WardSister"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var s = g.AddComponent<Sister>(); s.Build(seed); return s;
        }
        void Build(int seed)
        {
            Init();
            HP = 60f; Speed = 1.0f; Damage = 24f; HearRange = 16f; SeeRange = 10f;
            var dress = G.Tex("gown", new Color(0.78f, 0.74f, 0.7f), 1f, 0.3f);
            var skin = Skin(new Color(0.7f, 0.62f, 0.6f));
            var mask = G.Tex("gown", new Color(0.55f, 0.6f, 0.55f), 2f, 0.4f);
            var blood = G.Tex("blood", Color.white, 1f, 0.9f);
            Part(body, G.Lathe(new[] { new Vector2(0.4f, 0f), new Vector2(0.34f, 0.5f), new Vector2(0.22f, 1.0f), new Vector2(0.27f, 1.38f), new Vector2(0.11f, 1.55f) }, 12, 0.2f, seed), dress, Vector3.zero, Vector3.one, Vector3.zero);
            for (int k = -1; k <= 1; k += 2) Part(body, G.Blob(seed + k, 0.15f), skin, new Vector3(k * 0.1f, 0.1f, 0f), new Vector3(0.08f, 0.35f, 0.08f), Vector3.zero);    // bare legs
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0.05f, 1.68f, 0.04f);
            Part(head, G.Blob(seed + 3, 0.35f), skin, Vector3.zero, new Vector3(0.24f, 0.3f, 0.26f), Vector3.zero);
            Part(head, G.Blob(seed + 4, 0.2f), mask, new Vector3(0f, -0.02f, 0.09f), new Vector3(0.22f, 0.24f, 0.1f), Vector3.zero);    // the stitched mask over the whole face
            for (int i = 0; i < 5; i++) G.Prim(PrimitiveType.Cube, blood, head, new Vector3(-0.08f + i * 0.04f, 0.1f, 0.13f), new Vector3(0.006f, 0.04f, 0.006f));   // the stitches
            var cap = G.Prim(PrimitiveType.Cube, dress, head, new Vector3(0f, 0.16f, -0.02f), new Vector3(0.22f, 0.07f, 0.16f));
            G.Prim(PrimitiveType.Sphere, blood, body, new Vector3(0.05f, 1.15f, 0.2f), new Vector3(0.18f, 0.25f, 0.05f));    // blood soaked down the front
            armL = new GameObject("ArmL").transform; armL.SetParent(body, false); armL.localPosition = new Vector3(-0.27f, 1.38f, 0f);
            Part(armL, G.Blob(seed + 5, 0.12f), skin, new Vector3(0f, -0.38f, 0f), new Vector3(0.07f, 0.78f, 0.07f), Vector3.zero);
            armR = new GameObject("ArmR").transform; armR.SetParent(body, false); armR.localPosition = new Vector3(0.27f, 1.38f, 0f);
            Part(armR, G.Blob(seed + 6, 0.12f), skin, new Vector3(0f, -0.38f, 0f), new Vector3(0.07f, 0.78f, 0.07f), Vector3.zero);
            syringe = new GameObject("Syringe").transform; syringe.SetParent(armR, false); syringe.localPosition = new Vector3(0f, -0.8f, 0.05f); syringe.localRotation = Quaternion.Euler(90f, 0f, 0f);
            G.Prim(PrimitiveType.Cylinder, G.Fade(new Color(0.75f, 0.9f, 0.8f, 0.55f)), syringe, new Vector3(0f, 0.1f, 0f), new Vector3(0.035f, 0.1f, 0.035f));
            G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.4f, 0.05f, 0.03f), 0.9f), syringe, new Vector3(0f, 0.07f, 0f), new Vector3(0.03f, 0.06f, 0.03f));
            G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f), syringe, new Vector3(0f, 0.27f, 0f), new Vector3(0.004f, 0.07f, 0.004f));    // the needle
            Snd.Loop("nurse_breath", head, 0.55f, 10f).pitch = 0.9f + (seed % 3) * 0.08f;
            Drip(syringe, 3f);
        }
        protected override void OnNotice() { Snd.At("whisper_" + Random.Range(0, 2), HitPoint, 0.9f, 1.2f, 15f); }
        protected override void Attack()
        {
            P.Hurt(Damage, transform.position);
            Snd.At("syringe", P.Chest, 1f, Random.Range(0.9f, 1.1f), 10f);
            Fx.Blood(0.9f);
        }
        protected override void Animate(float dt, float speed)
        {
            twitchT -= dt;
            float tw = 0f;
            if (twitchT <= 0f) { twitchT = Random.Range(0.4f, 2.5f); }
            if (twitchT < 0.12f) tw = Random.Range(-30f, 30f);      // a sudden jerk of the head
            body.localRotation = Quaternion.Euler(6f + Mathf.Sin(t * 1.7f) * 3f, 0f, Mathf.Sin(t * 1.1f) * 5f);
            head.localRotation = Quaternion.Euler(20f + tw * 0.3f, tw, 62f + Mathf.Sin(t * 0.8f) * 6f);      // neck broken: head on the shoulder
            armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * 8f, 0f, 6f);
            float raise = Hunting && DistToPlayer < 3.5f ? -120f + Mathf.Sin(t * 8f) * 20f : -20f + Mathf.Sin(t * 1.5f) * 10f;
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(raise, 0f, -6f), dt * 5f);
        }
    }

    /// Small black silhouettes of toddlers sprinting across the end of a corridor, screaming in terror,
    /// running from something you cannot see. They are gone before you can follow.
    public class ShadowChild : MonoBehaviour
    {
        Vector3 from, to; float t, len; Transform body, legL, legR, armL, armR;
        public static void Run(Vector3 from, Vector3 to)
        {
            var g = new GameObject("ShadowChild"); g.transform.position = from;
            var c = g.AddComponent<ShadowChild>(); c.from = from; c.to = to; c.len = Vector3.Distance(from, to);
            var black = G.Solid(new Color(0.004f, 0.004f, 0.004f), 0.05f);
            c.body = new GameObject("Body").transform; c.body.SetParent(g.transform, false);
            G.Prim(PrimitiveType.Capsule, black, c.body, new Vector3(0f, 0.55f, 0f), new Vector3(0.24f, 0.22f, 0.18f));
            G.Prim(PrimitiveType.Sphere, black, c.body, new Vector3(0f, 0.88f, 0.02f), new Vector3(0.26f, 0.27f, 0.25f));
            c.legL = Limb(c.body, black, new Vector3(-0.06f, 0.35f, 0f), 0.34f); c.legR = Limb(c.body, black, new Vector3(0.06f, 0.35f, 0f), 0.34f);
            c.armL = Limb(c.body, black, new Vector3(-0.13f, 0.7f, 0f), 0.3f); c.armR = Limb(c.body, black, new Vector3(0.13f, 0.7f, 0f), 0.3f);
            g.transform.rotation = Quaternion.LookRotation(to - from);
            Snd.At("child_scream", from + Vector3.up, 1f, Random.Range(0.95f, 1.15f), 35f);
        }
        static Transform Limb(Transform p, Material m, Vector3 at, float len)
        {
            var j = new GameObject("Limb").transform; j.SetParent(p, false); j.localPosition = at;
            G.Prim(PrimitiveType.Capsule, m, j, new Vector3(0f, -len * 0.5f, 0f), new Vector3(0.07f, len * 0.5f, 0.07f));
            return j;
        }
        void Update()
        {
            t += Time.deltaTime * 4.6f;
            float k = t / len;
            transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 5f)) * 0.06f;
            float sw = Mathf.Sin(t * 5f) * 55f;
            legL.localRotation = Quaternion.Euler(sw, 0f, 0f); legR.localRotation = Quaternion.Euler(-sw, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-sw - 120f, 0f, -20f); armR.localRotation = Quaternion.Euler(sw - 120f, 0f, 20f);   // arms up, flailing
            body.localRotation = Quaternion.Euler(18f, 0f, Mathf.Sin(t * 5f) * 6f);
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// Thunder over Greymere: lightning whitens the fog, then the sky splits a moment later.
    public class Weather : MonoBehaviour
    {
        Light bolt; float next = 12f, flash; public bool Indoors;
        public static Weather Create()
        {
            var g = new GameObject("Weather"); var w = g.AddComponent<Weather>();
            w.bolt = g.AddComponent<Light>(); w.bolt.type = LightType.Directional; w.bolt.intensity = 0f; w.bolt.color = new Color(0.8f, 0.85f, 1f);
            g.transform.rotation = Quaternion.Euler(60f, 30f, 0f); w.bolt.shadows = LightShadows.None;
            return w;
        }
        public void Strike(float delay = -1f)
        {
            flash = 0.55f;
            StartCoroutine(Boom(delay < 0f ? Random.Range(0.4f, 2.2f) : delay));
        }
        System.Collections.IEnumerator Boom(float d)
        {
            yield return new WaitForSeconds(d);
            Snd.Head("thunder_" + Random.Range(0, 3), Indoors ? 0.45f : 1f, Indoors ? 0.8f : 1f);
            GInput.Rumble(Indoors ? 0.3f : 0.7f, 0.8f);
        }
        void Update()
        {
            if (Player.I == null || Player.I.Paused) return;
            next -= Time.deltaTime;
            if (next <= 0f) { next = Random.Range(18f, 42f); if (!Below.Active) Strike(); }
            flash -= Time.deltaTime;
            // a double flicker, like real lightning
            float k = flash > 0.4f ? 1f : flash > 0.3f ? 0.1f : flash > 0.15f ? 0.8f : flash > 0f ? flash * 3f : 0f;
            bolt.intensity = k * (Indoors ? 0.25f : 2.2f);
        }
    }

    /// The pilot's props: pacifiers on the floors, an empty pram on Mill Row, and the locked sewer gate.
    public static class PilotDressing
    {
        public static void Pacifier(Transform root, Vector3 at, float yaw)
        {
            var g = new GameObject("Pacifier").transform; g.SetParent(root, false); g.position = at; g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var plastic = G.Solid(new Color(0.75f, 0.7f, 0.62f), 0.6f);
            G.Prim(PrimitiveType.Cylinder, plastic, g, new Vector3(0f, 0.008f, 0f), new Vector3(0.05f, 0.004f, 0.035f));
            var nip = G.Prim(PrimitiveType.Capsule, G.Solid(new Color(0.8f, 0.7f, 0.55f), 0.7f), g, new Vector3(0f, 0.012f, 0.03f), new Vector3(0.016f, 0.02f, 0.016f));
            nip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var ring = G.Prim(PrimitiveType.Cylinder, plastic, g, new Vector3(0f, 0.012f, -0.025f), new Vector3(0.03f, 0.003f, 0.03f));
            ring.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
        }

        public static void Pram(Transform root, Vector3 at, float yaw)
        {
            var g = new GameObject("Pram").transform; g.SetParent(root, false); g.position = at; g.rotation = Quaternion.Euler(0f, yaw, 0f);
            var cloth = G.Solid(new Color(0.12f, 0.12f, 0.14f), 0.3f); var metal = G.Solid(new Color(0.4f, 0.4f, 0.42f), 0.6f, 0.8f);
            G.Prim(PrimitiveType.Cube, cloth, g, new Vector3(0f, 0.6f, 0f), new Vector3(0.45f, 0.3f, 0.8f), true);
            var hood = G.Prim(PrimitiveType.Sphere, cloth, g, new Vector3(0f, 0.75f, -0.25f), new Vector3(0.46f, 0.45f, 0.4f)); hood.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            for (int i = 0; i < 4; i++) G.Prim(PrimitiveType.Cylinder, metal, g, new Vector3((i % 2 - 0.5f) * 0.5f, 0.15f, (i / 2 - 0.5f) * 0.6f), new Vector3(0.28f, 0.02f, 0.28f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            G.Prim(PrimitiveType.Cylinder, metal, g, new Vector3(0f, 0.95f, 0.5f), new Vector3(0.02f, 0.25f, 0.02f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Pacifier(root, at + Vector3.up * 0.02f + g.forward * 0.7f, yaw + 40f);
            var mb = Snd.Loop("music_box", g, 0.45f, 14f); mb.pitch = 0.85f;
        }

        /// The storm-drain gate by the bridge: the way down to the sewers. Locked until you find the key.
        public static Transform SewerGate(Transform root, Vector3 at)
        {
            var g = new GameObject("SewerGate").transform; g.SetParent(root, false); g.position = at;
            var concrete = G.Tex("concrete", new Color(0.6f, 0.6f, 0.58f), 1f, 0.3f);
            G.Prim(PrimitiveType.Cube, concrete, g, new Vector3(0f, 1.4f, 0.6f), new Vector3(3.6f, 2.8f, 0.4f), true);
            G.Prim(PrimitiveType.Cube, G.Solid(Color.black, 0f), g, new Vector3(0f, 1.0f, 0.38f), new Vector3(2.4f, 1.9f, 0.05f));      // the black mouth of the drain
            var iron = G.Tex("rust", Color.white, 1f, 0.55f);
            var bars = new GameObject("Bars").transform; bars.SetParent(g, false); bars.localPosition = new Vector3(0f, 1.0f, 0.3f);
            for (int i = 0; i < 9; i++) G.Prim(PrimitiveType.Cube, iron, bars, new Vector3(-1.1f + i * 0.275f, 0f, 0f), new Vector3(0.06f, 1.9f, 0.06f));
            for (int i = 0; i < 3; i++) G.Prim(PrimitiveType.Cube, iron, bars, new Vector3(0f, -0.7f + i * 0.7f, 0f), new Vector3(2.4f, 0.06f, 0.06f));
            var col = bars.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(2.4f, 1.9f, 0.2f);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.45f, 0.4f, 0.3f), 0.7f, 0.9f), bars, new Vector3(0.9f, 0f, -0.06f), new Vector3(0.14f, 0.18f, 0.08f));   // the padlock
            var sign = G.Text(g, new Vector3(0f, 2.55f, 0.38f), 0.012f, new Color(0.15f, 0.15f, 0.14f), "GREYMERE STORM DRAIN  -  NO ENTRY");
            sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // a trickle of dark water coming out of it
            var flow = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.05f, 0.04f, 0.03f), 0.97f), g, new Vector3(0f, 0.01f, -0.6f), new Vector3(1.6f, 0.01f, 2.2f));
            return bars;
        }
    }
}

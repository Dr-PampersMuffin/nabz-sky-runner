using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// The creatures of Chapter 1. Each one is built from swollen, lumpy flesh and moves with procedural animation.
    public abstract class Monster : MonoBehaviour, IHittable
    {
        public static readonly List<Monster> All = new List<Monster>();
        public float HP = 60f, Speed = 1.2f, Reach = 1.25f, Damage = 22f, HearRange = 14f, SeeRange = 18f;
        public bool Hunting, Dormant;
        protected Transform body; protected float attackCd, t, stagger;
        protected CharacterController cc;
        protected Vector3 home;
        float vy;
        public bool Alive => HP > 0f && !Dormant;
        public virtual Vector3 HitPoint => transform.position + Vector3.up * 1.2f;
        public virtual float HitRadius => 0.45f;
        public virtual bool Silent => false;      // the radio does not hear this one

        protected virtual void Awake() { Init(); }
        /// Also called by each Build, because Awake does not run when the editor's capture builds a creature.
        protected void Init()
        {
            if (body != null) return;
            gameObject.layer = Player.MonsterLayer;
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0f, 0.9f, 0f);
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            home = transform.position;
        }
        protected virtual void OnEnable() { All.Add(this); Hittables.All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); Hittables.All.Remove(this); }

        public static float NearestDistance(Vector3 p)
        {
            float d = 999f;
            foreach (var m in All) if (m.Alive && !m.Silent) d = Mathf.Min(d, Vector3.Distance(p, m.transform.position));
            return d;
        }

        public void Hit(float dmg, Vector3 dir)
        {
            if (!Alive) return;
            HP -= dmg; stagger = 0.5f; Hunting = true;
            cc.Move(new Vector3(dir.x, 0f, dir.z).normalized * 0.35f);
            OnHurt();
            if (HP <= 0f) Die();
        }
        protected virtual void OnHurt() { }
        protected virtual void Die()
        {
            cc.enabled = false;
            StartCoroutine(Collapse());
        }
        System.Collections.IEnumerator Collapse()
        {
            float k = 0f; Quaternion r0 = body.localRotation;
            while (k < 1f) { k += Time.deltaTime * 1.8f; body.localRotation = Quaternion.Slerp(r0, Quaternion.Euler(-85f, 0f, 0f), k * k); body.localPosition = Vector3.down * 0.2f * k; yield return null; }
            yield return new WaitForSeconds(20f);
            while (k > 0f) { k -= Time.deltaTime * 0.3f; body.localScale = Vector3.one * Mathf.Max(0.01f, k); yield return null; }
            Destroy(gameObject);
        }

        protected Player P => Player.I;
        protected float DistToPlayer => P != null ? Vector3.Distance(Flat(transform.position), Flat(P.Feet)) : 999f;
        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        protected virtual bool Senses()
        {
            if (P == null) return false;
            float d = DistToPlayer;
            if (d < 2.5f) return true;
            if (d < HearRange * (0.25f + P.NoiseLevel)) return true;        // you make noise when you run
            if (P.FlashOn && d < SeeRange && Vector3.Dot(P.Head.forward, (transform.position - P.Head.position).normalized) > 0.8f) return true;   // the beam on its face
            return false;
        }

        // ---------- jump scares: when a creature finds you close up, it screams and lunges at your face
        static float lastJump = -99f;
        public static float JumpGap = 16f;
        protected float dash;
        protected virtual string Scream => "scream";
        protected virtual float ScreamPitch => 1f;
        public void JumpScare()
        {
            lastJump = Time.time; dash = 0.45f; Hunting = true;
            Snd.At(Scream, HitPoint, 1f, ScreamPitch * Random.Range(0.92f, 1.08f), 25f);
            Snd.Head("stinger", 0.95f, Random.Range(0.85f, 1.15f));
            GInput.Rumble(1f, 0.45f); Fx.Blood(0.3f);
            if (Director.I != null) Director.I.Spike(45f);
        }
        protected bool CanJump => Time.time - lastJump > JumpGap;

        protected virtual void Update()
        {
            if (!Alive || P == null || P.Paused) return;
            float dt = Time.deltaTime; t += dt; attackCd -= dt; stagger -= dt; dash -= dt;
            if (!Hunting && Senses()) { Hunting = true; OnNotice(); if (DistToPlayer < 8f && CanJump) JumpScare(); }
            if (Hunting && DistToPlayer > HearRange * 2.2f) Hunting = false;
            Vector3 goal = Hunting ? P.Feet : home + new Vector3(Mathf.Sin(t * 0.13f + home.x) * 4f, 0f, Mathf.Cos(t * 0.11f + home.z) * 4f);
            Vector3 to = Flat(goal - transform.position);
            float sp = stagger > 0f ? 0f : dash > 0f ? 7f : Hunting ? Speed : Speed * 0.35f;
            if (to.magnitude < Reach * 0.8f && Hunting) sp = 0f;
            Vector3 v = to.sqrMagnitude > 0.01f ? to.normalized * sp : Vector3.zero;
            v = Avoid(v);
            if (cc.isGrounded) vy = -1f; else vy -= 9.8f * dt;
            if (cc.enabled) cc.Move((v + Vector3.up * vy) * dt);
            if (to.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 3f);
            Animate(dt, v.magnitude);
            if (Hunting && DistToPlayer < Reach && attackCd <= 0f && stagger <= 0f) { attackCd = 1.6f; Attack(); }
        }

        Vector3 Avoid(Vector3 v)
        {
            if (v.sqrMagnitude < 0.01f) return v;
            Vector3 o = transform.position + Vector3.up * 0.9f;
            if (Physics.SphereCast(o, 0.25f, v.normalized, out var hit, 1.2f) && hit.collider.GetComponent<Player>() == null)
            {
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized;
                if (Vector3.Dot(side, v) < 0f) side = -side;
                return (side * 0.8f + v.normalized * 0.2f).normalized * v.magnitude;
            }
            return v;
        }

        protected virtual void OnNotice() { }
        protected virtual void Attack() { P.Hurt(Damage, transform.position); }
        protected abstract void Animate(float dt, float speed);

        // ---------- gore: bones through the skin, blood that never stops dripping
        protected void Bone(Transform parent, Vector3 pos, Vector3 euler, float len)
        {
            var b = G.Prim(PrimitiveType.Cylinder, G.Tex("bone", Color.white, 1f, 0.55f), parent, pos, new Vector3(0.035f, len * 0.5f, 0.035f));
            b.transform.localEulerAngles = euler;
            G.Prim(PrimitiveType.Sphere, G.Tex("blood", Color.white, 1f, 0.9f), parent, pos - b.transform.localRotation * Vector3.up * len * 0.45f, Vector3.one * 0.07f);
        }
        protected void Drip(Transform at, float rate = 10f)
        {
            var g = new GameObject("Drip"); g.transform.SetParent(at, false);
            var ps = g.AddComponent<ParticleSystem>();
            var m = ps.main; m.startLifetime = 1.2f; m.startSpeed = 0.05f; m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f); m.gravityModifier = 1f; m.maxParticles = 80;
            m.startColor = new Color(0.4f, 0f, 0f, 1f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = G.Solid(new Color(0.35f, 0f, 0f), 0.95f);
        }

        // ---------- shared flesh parts
        protected static Material Skin(Color tint) => G.Tex("skin_drowned", tint, 1f, 0.62f);
        protected Transform Part(Transform parent, Mesh m, Material mat, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var g = G.MeshObj("part", m, mat, parent);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            return g.transform;
        }
    }

    /// THE DROWNED: bloated grey bodies, skin sloughing like wet paper, mouths that leak lake water when they scream.
    /// They shuffle, they rise out of puddles behind you, and their arms hang too long.
    public class Drowned : Monster
    {
        Transform head, jaw, armL, armR; ParticleSystem leak; float rise = -1f;
        public static Drowned Spawn(Vector3 pos, float yaw, bool rising, int seed)
        {
            var g = new GameObject("Drowned"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var d = g.AddComponent<Drowned>(); d.Build(seed);
            if (rising) { d.rise = 0f; d.body.localPosition = Vector3.down * 1.9f; Snd.At("gurgle", pos, 1f, 0.8f, 20f); }
            return d;
        }
        void Build(int seed)
        {
            Init();
            HP = 55f; Speed = 1.15f + (seed % 3) * 0.15f; Damage = 20f;
            var skin = Skin(new Color(0.62f, 0.64f, 0.66f));
            var dark = G.Solid(new Color(0.02f, 0.01f, 0.01f), 0.9f);
            Part(body, G.Blob(seed, 0.55f), skin, new Vector3(0f, 1.05f, 0f), new Vector3(0.75f, 1.0f, 0.6f), Vector3.zero);          // swollen torso
            Part(body, G.Blob(seed + 1, 0.5f), skin, new Vector3(0f, 1.38f, 0.12f), new Vector3(0.55f, 0.45f, 0.5f), new Vector3(10f, 0f, 0f));  // drooping belly fold
            for (int s = -1; s <= 1; s += 2)
                Part(body, G.Blob(seed + 5 + s, 0.4f), skin, new Vector3(s * 0.17f, 0.4f, 0f), new Vector3(0.24f, 0.85f, 0.24f), Vector3.zero);   // legs
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 1.62f, 0.12f);
            Part(head, G.Blob(seed + 2, 0.7f), skin, Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Part(head, G.Blob(seed + 9, 0.2f), dark, new Vector3(s * 0.08f, 0.05f, 0.15f), new Vector3(0.07f, 0.05f, 0.04f), Vector3.zero);   // sunken eye pits
            jaw = new GameObject("Jaw").transform; jaw.SetParent(head, false); jaw.localPosition = new Vector3(0f, -0.1f, 0.12f);
            Part(jaw, G.Blob(seed + 3, 0.3f), dark, new Vector3(0f, -0.05f, 0.04f), new Vector3(0.14f, 0.2f, 0.06f), Vector3.zero);       // the hanging black mouth
            armL = Arm(-1, seed, skin); armR = Arm(1, seed + 1, skin);
            // lake water leaking from the mouth
            var lg = new GameObject("Leak"); lg.transform.SetParent(jaw, false); lg.transform.localPosition = new Vector3(0f, -0.12f, 0.05f);
            leak = lg.AddComponent<ParticleSystem>();
            var m = leak.main; m.startLifetime = 0.9f; m.startSpeed = 0.3f; m.startSize = 0.03f; m.gravityModifier = 1f; m.maxParticles = 60;
            m.startColor = new Color(0.25f, 0.3f, 0.25f, 0.8f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = leak.emission; em.rateOverTime = 14f;
            var sh = leak.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.03f;
            leak.GetComponent<ParticleSystemRenderer>().sharedMaterial = G.Fade(Color.white);
            var src = Snd.Loop("gurgle", head, 0.5f, 12f); src.pitch = 0.75f + (seed % 4) * 0.08f;
        }
        Transform Arm(int s, int seed, Material skin)
        {
            var sh = new GameObject("Arm").transform; sh.SetParent(body, false); sh.localPosition = new Vector3(s * 0.36f, 1.42f, 0f);
            Part(sh, G.Blob(seed + 20, 0.35f), skin, new Vector3(0f, -0.45f, 0f), new Vector3(0.15f, 0.95f, 0.15f), Vector3.zero);
            Part(sh, G.Blob(seed + 21, 0.5f), skin, new Vector3(0f, -0.98f, 0.02f), new Vector3(0.12f, 0.2f, 0.09f), Vector3.zero);    // swollen hand
            for (int f = 0; f < 3; f++) Part(sh, G.Blob(seed + 30 + f, 0.2f), skin, new Vector3((f - 1) * 0.03f, -1.12f, 0.03f), new Vector3(0.025f, 0.12f, 0.025f), Vector3.zero);
            return sh;
        }
        protected override void Update()
        {
            if (rise >= 0f && rise < 1f)
            {   // clawing up out of the puddle
                rise += Time.deltaTime * 0.45f;
                body.localPosition = Vector3.down * 1.9f * (1f - Mathf.SmoothStep(0f, 1f, rise));
                armL.localEulerAngles = new Vector3(-150f + Mathf.Sin(rise * 30f) * 20f, 0f, 0f); armR.localEulerAngles = new Vector3(-150f + Mathf.Cos(rise * 30f) * 20f, 0f, 0f);
                if (rise >= 1f) { Hunting = true; body.localPosition = Vector3.zero; }
                return;
            }
            base.Update();
        }
        protected override void OnNotice() { Snd.At("gurgle", HitPoint, 1f, 0.6f, 25f); }
        protected override void Attack() { base.Attack(); Snd.At("gurgle", HitPoint, 1f, 1.3f, 15f); }
        protected override void Animate(float dt, float speed)
        {
            float k = t * (1.5f + speed * 1.6f);
            body.localRotation = Quaternion.Euler(8f + Mathf.Sin(k * 0.5f) * 4f, 0f, Mathf.Sin(k) * 7f);      // lurching side to side
            head.localRotation = Quaternion.Euler(35f + Mathf.Sin(t * 0.7f) * 10f, Mathf.Sin(t * 0.4f) * 20f, 25f + Mathf.Sin(t * 0.9f) * 6f);   // the neck can't hold it
            jaw.localRotation = Quaternion.Euler(Hunting ? 30f + Mathf.Sin(t * 9f) * 10f : 12f, 0f, 0f);
            float reach = Hunting && DistToPlayer < 4f ? -80f : -10f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(reach + Mathf.Sin(k) * 14f, 0f, 6f), dt * 4f);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(reach - Mathf.Sin(k) * 14f, 0f, -6f), dt * 4f);
        }
    }

    /// WICKMEN: tall figures in stained hospital gowns whose heads are a melted cluster of votive candles, still burning.
    /// They are blind. They hunt the light you carry: switch the flashlight off and stand still, and they lose you.
    public class Wickman : Monster
    {
        Transform wicks, armL, armR; readonly List<Transform> flames = new List<Transform>();
        public static Wickman Spawn(Vector3 pos, float yaw, int seed)
        {
            var g = new GameObject("Wickman"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var w = g.AddComponent<Wickman>(); w.Build(seed); return w;
        }
        public override Vector3 HitPoint => transform.position + Vector3.up * 1.5f;
        void Build(int seed)
        {
            Init();
            HP = 70f; Speed = 1.9f; Damage = 26f; SeeRange = 26f; HearRange = 5f;
            var gown = G.Tex("gown", Color.white, 1f, 0.3f);
            var skin = Skin(new Color(0.9f, 0.85f, 0.82f));
            Part(body, G.Lathe(new[] { new Vector2(0.42f, 0f), new Vector2(0.36f, 0.6f), new Vector2(0.27f, 1.3f), new Vector2(0.3f, 1.75f), new Vector2(0.12f, 1.95f) }, 12, 0.25f, seed), gown, Vector3.zero, Vector3.one, Vector3.zero);
            for (int s = -1; s <= 1; s += 2) Part(body, G.Blob(seed + s, 0.2f), skin, new Vector3(s * 0.12f, -0.05f, 0.05f), new Vector3(0.09f, 0.2f, 0.09f), Vector3.zero);   // bare feet
            wicks = new GameObject("CandleHead").transform; wicks.SetParent(body, false); wicks.localPosition = new Vector3(0f, 2.0f, 0f);
            var wax = G.Solid(new Color(0.92f, 0.88f, 0.75f), 0.55f);
            var rnd = new System.Random(seed);
            Part(wicks, G.Blob(seed + 4, 0.9f), wax, Vector3.zero, new Vector3(0.36f, 0.3f, 0.36f), Vector3.zero);    // melted wax lump where the head was
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f, r = 0.05f + (float)rnd.NextDouble() * 0.12f, h = 0.12f + (float)rnd.NextDouble() * 0.22f;
                var c = G.Prim(PrimitiveType.Cylinder, wax, wicks, new Vector3(Mathf.Cos(a) * r, 0.05f + h * 0.5f, Mathf.Sin(a) * r), new Vector3(0.05f, h * 0.5f, 0.05f));
                c.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 30f - 15f, 0f, (float)rnd.NextDouble() * 30f - 15f);
                var fl = G.Prim(PrimitiveType.Sphere, G.Glow(new Color(1f, 0.7f, 0.3f)), c.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.7f, 0.9f, 0.7f));
                flames.Add(fl.transform);
            }
            armL = Arm(-1, seed, skin); armR = Arm(1, seed, skin);
            Snd.Loop("wick_loop", wicks, 0.7f, 10f);
        }
        Transform Arm(int s, int seed, Material skin)
        {
            var sh = new GameObject("Arm").transform; sh.SetParent(body, false); sh.localPosition = new Vector3(s * 0.32f, 1.68f, 0f);
            Part(sh, G.Blob(seed + 40 + s, 0.15f), skin, new Vector3(0f, -0.55f, 0f), new Vector3(0.07f, 1.15f, 0.07f), Vector3.zero);        // arms far too long and thin
            for (int f = 0; f < 4; f++) Part(sh, G.Blob(seed + 50 + f, 0.1f), skin, new Vector3((f - 1.5f) * 0.025f, -1.22f, 0.02f), new Vector3(0.018f, 0.2f, 0.018f), Vector3.zero);
            return sh;
        }
        protected override bool Senses()
        {
            if (P == null) return false;
            float d = DistToPlayer;
            if (d < 1.8f) return true;
            if (!P.FlashOn) return d < 4f && P.NoiseLevel > 0.5f;
            Vector3 toMe = (HitPoint - P.Head.position);
            return d < SeeRange && Vector3.Angle(P.RHand.forward, toMe) < 35f;         // the beam touched it
        }
        protected override void Update()
        {
            base.Update();
            if (Hunting && P != null && !P.FlashOn && DistToPlayer > 3f && P.NoiseLevel < 0.3f) { Hunting = false; home = transform.position; }
        }
        protected override void OnNotice() { Snd.At("whisper_" + Random.Range(0, 2), HitPoint, 1f, 0.7f, 20f); }
        protected override void Animate(float dt, float speed)
        {
            body.localRotation = Quaternion.Euler(Hunting ? 14f : 4f, 0f, Mathf.Sin(t * 2.2f) * 3f);
            wicks.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 15f, t * 25f % 360f, Mathf.Sin(t * 0.9f) * 12f);   // the candle head turns, searching
            float swing = Hunting ? -60f : -5f;
            armL.localRotation = Quaternion.Euler(swing + Mathf.Sin(t * 3f) * 12f, 0f, 4f); armR.localRotation = Quaternion.Euler(swing - Mathf.Sin(t * 3f) * 12f, 0f, -4f);
            foreach (var f in flames) f.localScale = new Vector3(0.7f, 0.9f + Mathf.PerlinNoise(t * 9f, f.GetInstanceID() * 0.1f) * 0.7f, 0.7f);
        }
    }

    /// THE FERRYMAN: a tall figure in a soaked oilskin coat, face hidden under a sou'wester, dragging a boat hook.
    /// He never runs. He only moves when you are not looking at him. He cannot be killed.
    public class Ferryman : MonoBehaviour
    {
        public static Ferryman I;
        Transform body, hook; AudioSource scrape; float stuckT, lastSeen; bool active;
        public static Ferryman Spawn(Vector3 pos)
        {
            var g = new GameObject("Ferryman"); g.transform.position = pos;
            var f = g.AddComponent<Ferryman>(); I = f; f.Build(); return f;
        }
        void Build()
        {
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            var coat = G.Tex("oilskin", new Color(0.9f, 0.85f, 0.6f), 1f, 0.85f);
            var black = G.Solid(new Color(0.005f, 0.005f, 0.005f), 0.2f);
            G.MeshObj("Coat", G.Lathe(new[] { new Vector2(0.55f, 0f), new Vector2(0.45f, 0.5f), new Vector2(0.36f, 1.4f), new Vector2(0.4f, 2.05f), new Vector2(0.18f, 2.25f) }, 14, 0.18f, 3), coat, body);
            var face = G.Prim(PrimitiveType.Sphere, black, body, new Vector3(0f, 2.42f, 0.04f), new Vector3(0.3f, 0.36f, 0.3f));
            G.MeshObj("Hat", G.Lathe(new[] { new Vector2(0.48f, -0.06f), new Vector2(0.42f, 0f), new Vector2(0.2f, 0.06f), new Vector2(0.17f, 0.26f), new Vector2(0.01f, 0.3f) }, 16, 0.1f, 5), coat, body).transform.localPosition = new Vector3(0f, 2.48f, 0f);
            hook = new GameObject("Hook").transform; hook.SetParent(body, false); hook.localPosition = new Vector3(0.45f, 1.45f, 0.2f); hook.localRotation = Quaternion.Euler(-12f, 0f, -8f);
            var pole = G.Solid(new Color(0.25f, 0.18f, 0.1f), 0.4f);
            G.Prim(PrimitiveType.Cylinder, pole, hook, new Vector3(0f, -0.2f, 0f), new Vector3(0.05f, 1.3f, 0.05f));
            var iron = G.Tex("rust", Color.white, 1f, 0.5f);
            var h1 = G.Prim(PrimitiveType.Cylinder, iron, hook, new Vector3(0f, -1.55f, 0.08f), new Vector3(0.04f, 0.12f, 0.04f)); h1.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            scrape = Snd.Loop("scrape_loop", transform, 0f, 30f);
            gameObject.SetActive(false);
        }
        public void Activate(Vector3 at) { transform.position = at; gameObject.SetActive(true); active = true; stuckT = 0f; }
        public void Deactivate() { active = false; gameObject.SetActive(false); }
        bool Seen()
        {
            var p = Player.I; if (p == null) return false;
            Vector3 to = transform.position + Vector3.up * 1.6f - p.Head.position;
            if (Vector3.Angle(p.Head.forward, to) > 48f) return false;
            return !Physics.Raycast(p.Head.position, to.normalized, to.magnitude - 0.5f);
        }
        void Update()
        {
            var p = Player.I; if (!active || p == null || p.Paused) return;
            Vector3 to = p.Feet - transform.position; to.y = 0f;
            float d = to.magnitude;
            bool seen = Seen();
            if (seen) { lastSeen = Time.time; scrape.volume = Mathf.MoveTowards(scrape.volume, 0f, Time.deltaTime * 3f); }
            else
            {   // he walks only while unwatched, slow and certain
                float sp = d > 25f ? 3.5f : 1.1f;
                transform.position += to.normalized * Mathf.Min(sp * Time.deltaTime, Mathf.Max(0f, d - 0.9f));
                scrape.volume = Mathf.MoveTowards(scrape.volume, 0.9f, Time.deltaTime * 2f);
                body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.4f) * 2.5f);
                if (d > 40f) { stuckT += Time.deltaTime; if (stuckT > 6f) { stuckT = 0f; Behind(p, 14f); } }     // far away? he is behind you now
            }
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            if (d < 1.3f && !p.Invulnerable) { Story.I?.HookedByFerryman(); }
        }
        /// Appear behind the player, out of sight.
        public void Behind(Player p, float dist)
        {
            Vector3 back = -p.Head.forward; back.y = 0f; back.Normalize();
            Vector3 at = p.Feet + back * dist;
            if (Physics.Raycast(p.Feet + Vector3.up, back, out var hit, dist)) at = p.Feet + back * Mathf.Max(2f, hit.distance - 0.6f);
            at.y = p.Feet.y;
            transform.position = at;
        }
    }

    /// Small burned shoes walking on their own, leaving wet prints. Harmless. They lead you somewhere.
    public class Shoes : MonoBehaviour
    {
        Vector3[] path; int i; float t; Transform l, r; float stepT;
        public static Shoes Spawn(Transform parent, Vector3[] path)
        {
            var g = new GameObject("BurnedShoes"); g.transform.SetParent(parent, false); g.transform.position = path[0];
            var s = g.AddComponent<Shoes>(); s.path = path;
            var m = G.Solid(new Color(0.06f, 0.04f, 0.035f), 0.2f);
            s.l = G.Prim(PrimitiveType.Cube, m, g.transform, new Vector3(-0.06f, 0.04f, 0f), new Vector3(0.07f, 0.06f, 0.16f)).transform;
            s.r = G.Prim(PrimitiveType.Cube, m, g.transform, new Vector3(0.06f, 0.04f, 0.08f), new Vector3(0.07f, 0.06f, 0.16f)).transform;
            return s;
        }
        void Update()
        {
            var p = Player.I; if (p == null || i >= path.Length - 1) return;
            float d = Vector3.Distance(p.Feet, transform.position);
            if (d > 14f) return;                       // they wait for you
            if (d < 4f && Random.value < 0.002f) return;
            t += Time.deltaTime * 0.9f;
            Vector3 a = path[i], b = path[i + 1];
            float seg = Vector3.Distance(a, b);
            transform.position = Vector3.Lerp(a, b, Mathf.Min(1f, t / seg));
            transform.rotation = Quaternion.LookRotation(b - a);
            float ph = Mathf.Sin(t * 9f);
            l.localPosition = new Vector3(-0.06f, 0.04f + Mathf.Max(0f, ph) * 0.05f, ph * 0.08f);
            r.localPosition = new Vector3(0.06f, 0.04f + Mathf.Max(0f, -ph) * 0.05f, -ph * 0.08f);
            stepT -= Time.deltaTime;
            if (stepT <= 0f) { stepT = 0.35f; Fx.Print(transform.position + transform.right * (ph > 0 ? -0.06f : 0.06f), transform.rotation); }
            if (t >= seg) { t = 0f; i++; if (i >= path.Length - 1) Destroy(gameObject, 1f); }
        }
    }
}

using UnityEngine;

namespace Greymere
{
    /// THE NIGHT NURSE (Chapter 1 boss): a towering nurse with no skin on her hands, wheeling a crash cart.
    /// She restarts the dead with her defibrillator paddles. She cannot be stopped while the cart works:
    /// smash the cart while she is busy bringing the dead back.
    public class Nurse : Monster
    {
        public CrashCart Cart; Transform head, armL, armR, paddleL, paddleR;
        float reviveT = 9f, reviving; int revived; bool down;
        public bool Defeated => down;
        public override Vector3 HitPoint => transform.position + Vector3.up * 2.1f;
        public override float HitRadius => 0.5f;

        public static Nurse Spawn(Vector3 pos, float yaw)
        {
            var g = new GameObject("NightNurse"); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var n = g.AddComponent<Nurse>(); n.Build(); return n;
        }

        void Build()
        {
            Init();
            HP = 9999f; Speed = 0.95f; Damage = 32f; Reach = 1.9f; HearRange = 40f; SeeRange = 40f;
            cc.height = 2.8f; cc.radius = 0.45f; cc.center = new Vector3(0f, 1.4f, 0f);
            var dress = G.Tex("gown", new Color(0.85f, 0.88f, 0.92f), 1f, 0.35f);
            var meat = G.Tex("flesh", Color.white, 1f, 0.85f);
            var band = G.Tex("gown", new Color(0.95f, 0.9f, 0.85f), 2f, 0.2f);
            var dark = G.Solid(Color.black, 0.9f);
            Part(body, G.Lathe(new[] { new Vector2(0.62f, 0f), new Vector2(0.5f, 0.9f), new Vector2(0.3f, 1.7f), new Vector2(0.42f, 2.25f), new Vector2(0.2f, 2.55f) }, 14, 0.15f, 11), dress, Vector3.zero, Vector3.one, Vector3.zero);
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 2.75f, 0.05f);
            Part(head, G.Blob(77, 0.6f), band, Vector3.zero, new Vector3(0.34f, 0.46f, 0.38f), Vector3.zero);             // bandaged, swollen
            Part(head, G.Blob(78, 0.3f), dark, new Vector3(0f, -0.08f, 0.17f), new Vector3(0.12f, 0.16f, 0.05f), Vector3.zero);   // a mouth torn through the bandage
            Part(head, G.Blob(79, 0.2f), meat, new Vector3(0.05f, 0.08f, 0.17f), new Vector3(0.07f, 0.05f, 0.03f), Vector3.zero);  // one raw eye showing
            var cap = G.Prim(PrimitiveType.Cube, dress, head, new Vector3(0f, 0.25f, -0.02f), new Vector3(0.3f, 0.1f, 0.2f));
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.55f, 0.04f, 0.04f), 0.6f), cap.transform, new Vector3(0f, 0f, 0.51f), new Vector3(0.3f, 0.5f, 0.05f));
            armL = Arm(-1, meat, out paddleL); armR = Arm(1, meat, out paddleR);
            var cg = new GameObject("CrashCart"); cg.transform.SetParent(transform, false); cg.transform.localPosition = new Vector3(0f, 0f, 1.1f);
            Cart = cg.AddComponent<CrashCart>(); Cart.Build(this);
            Snd.Loop("gurgle", head, 0.6f, 20f).pitch = 0.45f;
        }

        Transform Arm(int s, Material meat, out Transform paddle)
        {
            var sh = new GameObject("Arm").transform; sh.SetParent(body, false); sh.localPosition = new Vector3(s * 0.44f, 2.3f, 0f);
            Part(sh, G.Blob(90 + s, 0.25f), meat, new Vector3(0f, -0.6f, 0f), new Vector3(0.13f, 1.2f, 0.13f), Vector3.zero);    // skinless, glistening
            Part(sh, G.Blob(95 + s, 0.4f), meat, new Vector3(0f, -1.25f, 0.05f), new Vector3(0.16f, 0.22f, 0.12f), Vector3.zero);
            paddle = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.15f, 0.15f, 0.15f), 0.7f, 0.5f), sh, new Vector3(0f, -1.4f, 0.12f), new Vector3(0.16f, 0.05f, 0.24f)).transform;
            return sh;
        }

        protected override bool Senses() => true;

        protected override void Update()
        {
            if (down || P == null || P.Paused || Dormant) return;
            reviveT -= Time.deltaTime;
            if (reviving > 0f)
            {   // the paddles are on a corpse: this is your chance to hit the cart
                reviving -= Time.deltaTime;
                armL.localRotation = Quaternion.Euler(-80f, 0f, 20f); armR.localRotation = Quaternion.Euler(-80f, 0f, -20f);
                if (reviving <= 0f)
                {
                    Snd.At("defib", HitPoint, 1f, 1f, 30f); Fx.FlashAt(HitPoint, new Color(0.7f, 0.85f, 1f));
                    for (int i = 0; i < 2 && revived < 8; i++, revived++)
                    {
                        Vector3 at = transform.position + transform.rotation * new Vector3((i * 2 - 1) * 2.2f, 0f, -1.5f);
                        Drowned.Spawn(at, transform.eulerAngles.y, true, 400 + revived);
                    }
                }
                return;
            }
            if (reviveT <= 0f) { reviveT = Cart.HP > 60f ? 11f : 8f; reviving = 3.2f; Snd.At("defib", HitPoint, 0.7f, 0.6f, 30f); Story.I?.Say("She is charging the paddles.  Hit the cart!", 2.5f); return; }
            base.Update();
        }

        protected override void Attack() { base.Attack(); Snd.At("defib", HitPoint, 0.8f, 1.4f, 15f); Fx.FlashAt(P.Chest, new Color(0.7f, 0.85f, 1f)); }

        protected override void Animate(float dt, float speed)
        {
            body.localRotation = Quaternion.Euler(10f + Mathf.Sin(t * 1.4f) * 3f, 0f, Mathf.Sin(t * 0.8f) * 4f);
            head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.6f) * 8f, Mathf.Sin(t * 0.35f) * 35f, Mathf.Sin(t * 5.3f) * 2f + (Mathf.PerlinNoise(t * 2f, 0f) > 0.75f ? 25f : 0f));   // a twitch
            float lunge = DistToPlayer < 3f ? -100f : -45f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(lunge, 0f, 8f), dt * 3f);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(lunge, 0f, -8f), dt * 3f);
        }

        public void CartBroken()
        {
            if (down) return;
            down = true; HP = 0f;
            Snd.At("scream", HitPoint, 1f, 0.7f, 50f); Snd.Head("stinger", 0.8f, 0.7f); GInput.Rumble(1f, 1f);
            foreach (var m in Monster.All.ToArray()) if (m != this && m is Drowned) m.Hit(999f, Vector3.forward);
            Die();
            Story.I?.BossDown();
        }
    }

    public class CrashCart : MonoBehaviour, IHittable
    {
        public float HP = 120f; Nurse nurse; Transform tray; Renderer screen;
        public bool Alive => HP > 0f;
        public Vector3 HitPoint => transform.position + Vector3.up * 0.9f;
        public float HitRadius => 0.55f;
        void OnEnable() { Hittables.All.Add(this); }
        void OnDisable() { Hittables.All.Remove(this); }
        public void Build(Nurse n)
        {
            nurse = n;
            var steel = G.Solid(new Color(0.55f, 0.57f, 0.6f), 0.6f, 0.7f);
            var red = G.Solid(new Color(0.5f, 0.05f, 0.04f), 0.5f);
            G.Prim(PrimitiveType.Cube, red, transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.75f, 0.9f, 0.55f));
            tray = G.Prim(PrimitiveType.Cube, steel, transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.8f, 0.05f, 0.6f)).transform;
            var mon = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.1f, 0.1f, 0.1f), 0.5f), transform, new Vector3(0f, 1.3f, 0.05f), new Vector3(0.4f, 0.32f, 0.25f));
            screen = G.Prim(PrimitiveType.Quad, G.Glow(new Color(0.2f, 1f, 0.4f)), mon.transform, new Vector3(0f, 0f, -0.51f), new Vector3(0.85f, 0.75f, 1f)).GetComponent<Renderer>();
            screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            for (int i = 0; i < 4; i++) G.Prim(PrimitiveType.Sphere, steel, transform, new Vector3((i % 2 - 0.5f) * 0.6f, 0.07f, (i / 2 - 0.5f) * 0.45f), Vector3.one * 0.12f);
            for (int i = 0; i < 3; i++) G.Prim(PrimitiveType.Cylinder, G.Fade(new Color(0.5f, 0.05f, 0.05f, 0.7f)), tray, new Vector3(-0.25f + i * 0.2f, 3f, 0f), new Vector3(0.08f, 3f, 0.08f));   // blood bags
        }
        public void Hit(float dmg, Vector3 dir)
        {
            if (!Alive) return;
            HP -= dmg;
            tray.localRotation = Quaternion.Euler(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f));
            Fx.FlashAt(HitPoint, new Color(1f, 0.9f, 0.6f));
            if (HP < 70f) screen.sharedMaterial = G.Glow(new Color(1f, 0.15f, 0.1f));
            if (HP <= 0f) { screen.enabled = false; transform.SetParent(null, true); transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 75f); nurse.CartBroken(); }
            else Story.I?.Say(HP > 70f ? "The cart buckles." : "It's breaking.  Again!", 1.5f);
        }
    }
}

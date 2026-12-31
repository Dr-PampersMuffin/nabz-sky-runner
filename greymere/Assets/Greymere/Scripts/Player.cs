using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Greymere
{
    /// Daniel Hale. Gorilla Tag movement, no buttons: put your hands on the ground and push to move, pull on walls
    /// to climb, swing and let go to fling yourself. Right hand: the flashlight (right trigger switches it).
    /// Left hand: whatever you pick up (left trigger).
    /// Hold both hands over your eyes for 3 seconds to pause.
    public class Player : MonoBehaviour
    {
        public static Player I;
        public const int PlayerLayer = 8, MonsterLayer = 9;
        static int SurfaceMask => ~((1 << PlayerLayer) | (1 << MonsterLayer) | (1 << Fx.UiLayer));
        public Transform Offset, Head, LHand, RHand;
        public float Health = 100f, Stamina = 1f;
        public bool HasPipe, Paused;
        public float Speed { get; private set; }
        public bool FlashOn => flashOn && !dead;
        public Vector3 Feet => transform.position;
        public Vector3 Chest => Head.position - Vector3.up * 0.35f;
        public bool Climbing { get; private set; }
        public float NoiseLevel => Mathf.Clamp01(Speed / 5f);       // how far creatures hear you
        public static float SnapTurn = 30f;
        public static bool RadioDead;
        public bool Invulnerable;

        CharacterController cc;
        Light flash; bool flashOn = true; float flicker, flickerT; Renderer lensR;
        Transform pipe, radio; AudioSource radioSrc, breath; bool radioOn = true;
        Vector3 lPrev, rPrev; Vector3 lVel, rVel; Vector3 velH; float vy;
        float exhausted, lastHurt = -99f, stepDist, heartT, strikeCd, panicT, stickLatch;
        Climbable climbL, climbR; Vector3 climbPrevL, climbPrevR;
        bool dead;
        Material skin;
        readonly List<Renderer> handR = new List<Renderer>();

        public static Player Create(Vector3 pos, float yaw)
        {
            var rig = new GameObject("Player") { layer = PlayerLayer };
            rig.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var p = rig.AddComponent<Player>(); I = p;
            p.cc = rig.AddComponent<CharacterController>();
            p.cc.height = 1.7f; p.cc.radius = 0.25f; p.cc.center = new Vector3(0f, 0.86f, 0f); p.cc.stepOffset = 0.35f; p.cc.slopeLimit = 50f;
            p.cc.skinWidth = 0.03f;
            p.Offset = new GameObject("TrackingSpace").transform; p.Offset.SetParent(rig.transform, false);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(p.Offset, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.5f, 0.52f, 0.53f);
            camGo.AddComponent<AudioListener>();
            p.Head = camGo.transform;
            p.LHand = new GameObject("LeftHand").transform; p.LHand.SetParent(p.Offset, false);
            p.RHand = new GameObject("RightHand").transform; p.RHand.SetParent(p.Offset, false);
            var ht = camGo.AddComponent<HeadTracker>(); ht.leftHand = p.LHand; ht.rightHand = p.RHand;
            p.skin = G.Solid(new Color(0.78f, 0.7f, 0.64f), 0.5f);
            p.BuildHand(p.LHand, true); p.BuildHand(p.RHand, false);
            p.BuildFlashlight();
            p.BuildRadio();
            p.breath = camGo.AddComponent<AudioSource>(); p.breath.clip = Snd.Clip("breath_loop"); p.breath.loop = true; p.breath.volume = 0f; p.breath.Play();
            return p;
        }

        void BuildHand(Transform h, bool left)
        {
            var root = new GameObject("HandModel").transform; root.SetParent(h, false);
            root.localPosition = new Vector3(0f, -0.02f, -0.04f); root.localRotation = Quaternion.Euler(20f, 0f, 0f);
            float s = left ? -1f : 1f;
            handR.Add(G.Prim(PrimitiveType.Cube, skin, root, new Vector3(0f, 0f, 0.02f), new Vector3(0.08f, 0.025f, 0.09f)).GetComponent<Renderer>());
            for (int i = 0; i < 4; i++)
            {
                var f = G.Prim(PrimitiveType.Capsule, skin, root, new Vector3((i - 1.5f) * 0.019f, -0.012f, 0.085f), new Vector3(0.016f, 0.03f, 0.016f));
                f.transform.localRotation = Quaternion.Euler(70f, 0f, 0f); handR.Add(f.GetComponent<Renderer>());
            }
            var th = G.Prim(PrimitiveType.Capsule, skin, root, new Vector3(-s * 0.045f, -0.005f, 0.03f), new Vector3(0.018f, 0.028f, 0.018f));
            th.transform.localRotation = Quaternion.Euler(60f, 0f, s * 50f); handR.Add(th.GetComponent<Renderer>());
            // a wet cuff of the paramedic jacket
            G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.12f, 0.16f, 0.22f), 0.6f), root, new Vector3(0f, 0f, -0.06f), new Vector3(0.075f, 0.04f, 0.075f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        void BuildFlashlight()
        {
            var body = new GameObject("Flashlight").transform; body.SetParent(RHand, false);
            body.localPosition = new Vector3(0f, -0.01f, 0.04f);
            var tube = G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.08f, 0.08f, 0.08f), 0.7f, 0.6f), body, new Vector3(0f, 0f, 0.04f), new Vector3(0.035f, 0.09f, 0.035f));
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lens = G.Prim(PrimitiveType.Cylinder, G.Glow(new Color(1f, 0.92f, 0.75f)), body, new Vector3(0f, 0f, 0.13f), new Vector3(0.045f, 0.006f, 0.045f));
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); lensR = lens.GetComponent<Renderer>();
            var lg = new GameObject("Beam"); lg.transform.SetParent(body, false); lg.transform.localPosition = new Vector3(0f, 0f, 0.14f);
            flash = lg.AddComponent<Light>();
            flash.type = LightType.Spot; flash.range = 24f; flash.spotAngle = 52f; flash.innerSpotAngle = 18f;
            flash.intensity = 7f; flash.color = new Color(1f, 0.9f, 0.74f); flash.shadows = LightShadows.None;
            flash.renderMode = LightRenderMode.ForcePixel;
        }

        void BuildRadio()
        {
            radio = new GameObject("PocketRadio").transform; radio.SetParent(transform, false);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.2f, 0.18f, 0.15f), 0.4f), radio, Vector3.zero, new Vector3(0.09f, 0.13f, 0.035f));
            G.Prim(PrimitiveType.Cube, G.Glow(new Color(0.9f, 0.3f, 0.1f)), radio, new Vector3(0.025f, 0.05f, 0.019f), new Vector3(0.012f, 0.012f, 0.004f));
            radioSrc = Snd.Loop("radio_static", radio, 0f, 4f);
            radioSrc.spatialBlend = 0.6f;
        }

        public void Flicker(float sec) { flicker = Mathf.Max(flicker, sec); }

        public void GivePipe()
        {
            HasPipe = true;
            pipe = new GameObject("Pipe").transform; pipe.SetParent(LHand, false);
            pipe.localPosition = new Vector3(0f, -0.01f, 0.02f); pipe.localRotation = Quaternion.Euler(60f, 0f, 0f);
            var m = G.Tex("rust", new Color(0.7f, 0.65f, 0.6f), 1f, 0.5f);
            G.Prim(PrimitiveType.Cylinder, m, pipe, new Vector3(0f, 0.38f, 0f), new Vector3(0.035f, 0.42f, 0.035f));
            G.Prim(PrimitiveType.Cylinder, m, pipe, new Vector3(0f, 0.8f, 0f), new Vector3(0.06f, 0.04f, 0.06f));
        }
        Vector3 PipeTip => pipe != null ? pipe.TransformPoint(new Vector3(0f, 0.75f, 0f)) : LHand.position;

        public void Hurt(float dmg, Vector3 from)
        {
            if (dead || Invulnerable || Paused) return;
            Health -= dmg; lastHurt = Time.time;
            Fx.Blood(0.75f);
            Snd.Head("grab", 0.9f, Random.Range(0.9f, 1.1f));
            GInput.Rumble(1f, 0.35f);
            if (Health <= 0f) { Health = 0f; dead = true; Story.I?.Died(); }
        }

        public void Revive(Vector3 pos, float yaw)
        {
            dead = false; Health = 100f; Stamina = 1f; velH = Vector3.zero; vy = 0f;
            Teleport(pos, yaw);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            cc.enabled = true;
            climbL = climbR = null; Climbing = false;
        }

        void Update()
        {
            GInput.Tick();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            // capsule follows the head, so room-scale walking is felt by walls too
            // Gorilla Tag stance: the world floor sits about knee-high, so your hands reach the ground (you are small)
            bool gorilla = HeadTracker.Tracked && !GInput.Bot.Active;
            Offset.localPosition = new Vector3(0f, gorilla ? -GorillaDrop : 0f, 0f);
            Vector3 hl = transform.InverseTransformPoint(Head.position);
            cc.height = Mathf.Clamp(hl.y + 0.12f, 0.6f, 1.9f); cc.center = new Vector3(hl.x, cc.height * 0.5f + 0.02f, hl.z);

            Vector3 lp = Offset.InverseTransformPoint(LHand.position), rp = Offset.InverseTransformPoint(RHand.position);
            lVel = Vector3.Lerp(lVel, (lp - lPrev) / dt, 0.5f); rVel = Vector3.Lerp(rVel, (rp - rPrev) / dt, 0.5f);

            Panic(dt);
            if (Paused || dead) { lPrev = lp; rPrev = rp; return; }

            SnapTurnUpdate();
            if (GInput.Bot.Active || !HeadTracker.Tracked) { if (!ClimbUpdate(lp, rp, dt)) Walk(dt); }
            else Gorilla(dt);
            lPrev = lp; rPrev = rp;

            Tools(dt);
            Body(dt);
        }

        void SnapTurnUpdate()
        {
            float x = GInput.StickR.x;
            if (Mathf.Abs(x) < 0.4f) { stickLatch = 0f; return; }
            if (stickLatch != 0f) return;
            stickLatch = Mathf.Sign(x);
            transform.RotateAround(Head.position, Vector3.up, SnapTurn * stickLatch);
        }

        void Walk(float dt)
        {
            Vector3 target = Vector3.zero;
            bool gl = GInput.GripL > 0.5f, gr = GInput.GripR > 0.5f;
            if (GInput.Bot.Active) target = GInput.Bot.Move;
            else if (gl || gr)
            {
                // arm swing: the harder you pump, the faster you go; you go where your hands point
                float pump = (gl ? Mathf.Abs(lVel.y) * 0.6f + new Vector2(lVel.x, lVel.z).magnitude * 0.4f : 0f)
                           + (gr ? Mathf.Abs(rVel.y) * 0.6f + new Vector2(rVel.x, rVel.z).magnitude * 0.4f : 0f);
                if (gl != gr) pump *= 1.6f;
                float max = exhausted > 0f ? 1.3f : 5.5f;
                float sp = Mathf.Clamp(pump * 1.35f - 0.25f, 0f, max);
                Vector3 dir = Vector3.zero;
                if (gl) dir += LHand.forward; if (gr) dir += RHand.forward;
                dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Head.forward; dir.y = 0f;
                target = dir.normalized * sp;
            }
            else
            {
                Vector2 k = GInput.EditorMove();
                if (k.sqrMagnitude > 0f) { Vector3 f = Head.forward; f.y = 0f; f.Normalize(); Vector3 r = Vector3.Cross(Vector3.up, f); target = (f * k.y + r * k.x) * 2.2f; }
            }
            if (Story.I != null && Story.I.Held) target = Vector3.zero;
            velH = Vector3.MoveTowards(velH, target, (target.sqrMagnitude > velH.sqrMagnitude ? 9f : 14f) * dt);
            Speed = velH.magnitude;
            if (Speed > 3.2f) { Stamina -= dt / 12f; if (Stamina <= 0f) { Stamina = 0f; exhausted = 3f; Snd.Head("breath_loop", 0.5f, 1.4f); } }
            else Stamina = Mathf.Min(1f, Stamina + dt / (Speed > 0.5f ? 9f : 5f));
            exhausted = Mathf.Max(0f, exhausted - dt);
            if (cc.isGrounded) vy = -1f; else vy -= 9.81f * dt;
            cc.Move((velH + Vector3.up * vy) * dt);
            if (cc.isGrounded)
            {
                stepDist += Speed * dt;
                if (stepDist > (Speed > 3f ? 1.1f : 0.75f)) { stepDist = 0f; Snd.At("step_" + Random.Range(0, 3), Feet, 0.35f + Speed * 0.08f, Random.Range(0.85f, 1.1f), 18f); }
            }
            if (transform.position.y < -30f) Story.I?.Died();
        }

        // ------------------------------------------------------------------ Gorilla Tag locomotion
        // A hand that touches any surface sticks there; moving it moves your body the opposite way. Push down to
        // rise, sweep back to go forward, pull down on a wall to climb. Let go mid-swing and you keep the speed.
        readonly bool[] touch = new bool[2]; readonly Vector3[] anchor = new Vector3[2];
        readonly Vector3[] hist = new Vector3[8]; readonly float[] histT = new float[8]; int hi;
        Vector3 fling; bool wasTouching; float tapCd;
        public static float GorillaDrop = 0.5f, FlingBoost = 1.15f, MaxFling = 6.5f, HandRadius = 0.07f;
        Transform HandOf(int h) => h == 0 ? LHand : RHand;
        Vector3 Palm(int h) { var t = HandOf(h); return t.position + t.forward * 0.05f - t.up * 0.025f; }

        void Gorilla(float dt)
        {
            if (Story.I != null && Story.I.Held) { for (int h = 0; h < 2; h++) touch[h] = false; return; }
            Vector3 start = transform.position;
            // 1. hands on a surface drag the body
            Vector3 move = Vector3.zero; int n = 0;
            for (int h = 0; h < 2; h++) if (touch[h]) { move += anchor[h] - Palm(h); n++; }
            if (n > 0)
            {
                move /= n;
                if (move.magnitude > 0.35f) move = move.normalized * 0.35f;
                cc.Move(move);
                fling = Vector3.zero;
            }
            // 2. which hands touch now
            bool any = false;
            for (int h = 0; h < 2; h++)
            {
                Vector3 pp = Palm(h);
                bool t = Physics.CheckSphere(pp, HandRadius, SurfaceMask, QueryTriggerInteraction.Ignore);
                if (t && !touch[h])
                {
                    anchor[h] = pp;
                    if (tapCd <= 0f) { tapCd = 0.12f; GInput.Rumble(0.25f, 0.03f, h == 0, h == 1); Snd.At("step_" + Random.Range(0, 3), pp, 0.25f, 1.3f, 8f); }
                }
                else if (t && (anchor[h] - pp).sqrMagnitude > 0.3f * 0.3f) anchor[h] = pp;      // slipped
                touch[h] = t; any |= t;
            }
            tapCd -= dt;
            // 3. airborne: fling with the speed the arms gave you, then gravity
            hist[hi] = transform.position; histT[hi] = Time.time; hi = (hi + 1) % hist.Length;
            if (!any)
            {
                if (wasTouching)
                {
                    int oldest = hi; float span = Time.time - histT[oldest];
                    if (span > 0.01f) fling = (transform.position - hist[oldest]) / span * FlingBoost;
                    if (fling.magnitude > MaxFling) fling = fling.normalized * MaxFling;
                    if (exhausted > 0f) fling *= 0.4f;
                }
                fling.y -= 9.81f * dt;
                var flags = cc.Move(fling * dt);
                if ((flags & CollisionFlags.Below) != 0) { fling.x *= Mathf.Exp(-8f * dt); fling.z *= Mathf.Exp(-8f * dt); if (fling.y < -1f) fling.y = -1f; }
                if ((flags & CollisionFlags.Above) != 0 && fling.y > 0f) fling.y = 0f;
            }
            wasTouching = any;
            Vector3 d = transform.position - start; d.y = 0f;
            Speed = Mathf.Lerp(Speed, d.magnitude / dt, 0.2f);
            if (Speed > 3.2f) { Stamina -= dt / 14f; if (Stamina <= 0f) { Stamina = 0f; exhausted = 3f; } }
            else Stamina = Mathf.Min(1f, Stamina + dt / 6f);
            exhausted = Mathf.Max(0f, exhausted - dt);
            // hands rest on the surface they touch instead of sinking in
            for (int h = 0; h < 2; h++)
            {
                var model = HandOf(h).Find("HandModel");
                if (model) model.position = touch[h] ? Vector3.Lerp(model.position, anchor[h] + (HandOf(h).position - Palm(h)), 0.7f) : HandOf(h).TransformPoint(new Vector3(0f, -0.02f, -0.04f));
            }
            stepDist += Speed * dt;
            if (any && stepDist > 1f) stepDist = 0f;
            if (transform.position.y < -30f) Story.I?.Died();
        }

        /// Gorilla-style climbing: grip a rung and pull yourself; the world moves opposite your hand.
        /// Pull your head above the top and you haul yourself over (a short mantle).
        float mantleT = -1f; Vector3 mantleFrom, mantleTo;
        bool ClimbUpdate(Vector3 lp, Vector3 rp, float dt)
        {
            if (mantleT >= 0f)
            {
                mantleT += dt / 0.8f;
                Vector3 mid = new Vector3(mantleFrom.x, mantleTo.y, mantleFrom.z);
                transform.position = mantleT < 0.5f ? Vector3.Lerp(mantleFrom, mid, mantleT * 2f) : Vector3.Lerp(mid, mantleTo, (mantleT - 0.5f) * 2f);
                if (mantleT >= 1f) { mantleT = -1f; cc.enabled = true; Climbing = false; vy = 0f; }
                return true;
            }
            if (GInput.Bot.Active)
            {
                var c = Climbable.Near(Feet + Vector3.up, 1.2f);
                if (GInput.Bot.Climb && c != null && Vector3.Dot(Feet - c.Area.center, c.Over) < 0f)
                {
                    Climbing = true; vy = 0f;
                    cc.Move(Vector3.up * 1.8f * dt);
                    if (Head.position.y > c.Top + 0.25f) Mantle(c);
                    return true;
                }
                Climbing = false; return false;
            }
            UpdateGrip(ref climbL, GInput.GripL, LHand, ref climbPrevL, true);
            UpdateGrip(ref climbR, GInput.GripR, RHand, ref climbPrevR, false);
            if (climbL == null && climbR == null)
            {
                if (Climbing) { Climbing = false; vy = 0f; velH = Vector3.zero; }
                return false;
            }
            Climbing = true;
            Vector3 move = Vector3.zero; int n = 0;
            if (climbL != null) { move += climbPrevL - LHand.position; n++; }
            if (climbR != null) { move += climbPrevR - RHand.position; n++; }
            move /= n;
            cc.Move(move);
            if (climbL != null) climbPrevL = LHand.position;
            if (climbR != null) climbPrevR = RHand.position;
            vy = 0f; velH = Vector3.zero; Speed = move.magnitude / dt * 0.3f;
            var held = climbL ?? climbR;
            if (held != null && Head.position.y > held.Top + 0.25f && Vector3.Dot(Feet - held.Area.center, held.Over) < 0.3f) Mantle(held);
            return true;
        }

        void Mantle(Climbable c)
        {
            mantleFrom = transform.position;
            mantleTo = transform.position + c.Over * 1.6f; mantleTo.y = c.Top + 0.05f;
            cc.enabled = false; mantleT = 0f; climbL = climbR = null;
            Snd.At("step_1", Feet, 0.6f, 0.8f, 10f); GInput.Rumble(0.5f, 0.15f);
        }

        void UpdateGrip(ref Climbable c, float grip, Transform hand, ref Vector3 prev, bool left)
        {
            if (grip < 0.45f) { c = null; return; }
            if (c != null) return;
            var near = Climbable.Near(hand.position, 0.12f);
            if (near != null) { c = near; prev = hand.position; Snd.At("hit_metal", hand.position, 0.15f, 1.8f, 6f); GInput.Rumble(0.3f, 0.05f, left, !left); Story.I?.OnClimb(); }
        }

        void Tools(float dt)
        {
            // flashlight
            if (GInput.TrigRDown) { flashOn = !flashOn; Snd.At("hit_metal", RHand.position, 0.1f, 3f, 4f); }
            if (flicker > 0f)
            {
                flicker -= dt; flickerT -= dt;
                if (rVel.magnitude > 3.5f) flicker = 0f;        // shake it
                if (flickerT <= 0f) { flickerT = Random.Range(0.03f, 0.18f); flash.enabled = FlashOn && Random.value > 0.55f; }
            }
            else flash.enabled = FlashOn;
            lensR.enabled = flash.enabled;
            // radio: tap it with your right hand to switch it off (you hide better, but you are deaf to danger)
            radio.position = Head.position + Quaternion.Euler(0f, Head.eulerAngles.y, 0f) * new Vector3(-0.17f, -0.32f, 0.08f);
            radio.rotation = Quaternion.Euler(0f, Head.eulerAngles.y, 0f);
            if (GInput.TrigRDown && Vector3.Distance(RHand.position, radio.position) < 0.14f) { radioOn = !radioOn; flashOn = !flashOn; Fx.Say(radioOn ? "Radio on" : "Radio off", 1.2f); }
            float d = Monster.NearestDistance(Head.position);
            float target = d < 3.5f ? 0f : d < 40f ? Mathf.Lerp(1f, 0.08f, (d - 3.5f) / 36.5f) : 0.04f;
            radioSrc.volume = RadioDead ? 0f : Mathf.MoveTowards(radioSrc.volume, radioOn ? target : 0f, dt * 2.5f);
            // pick up with the left trigger
            if (GInput.TrigLDown || (GInput.Bot.Active && GInput.Bot.Use)) Pickup.TryTake(LHand.position, GInput.Bot.Active ? 2.2f : 0.35f);
            // swing the pipe
            strikeCd -= dt;
            if (HasPipe && strikeCd <= 0f)
            {
                if (GInput.Bot.Active)
                {
                    IHittable t = null;
                    if (Story.I != null && Story.I.Boss != null && Story.I.Boss.Cart != null && Story.I.Boss.Cart.Alive && Vector3.Distance(Chest, Story.I.Boss.Cart.HitPoint) < 2.2f) t = Story.I.Boss.Cart;
                    if (t == null) t = Hittables.Nearest(Chest, 1.9f);
                    if (t is Nurse) t = null;
                    if (t != null) { Strike(t, 26f, (t.HitPoint - Chest).normalized); strikeCd = 0.6f; }
                }
                else if (lVel.magnitude > 2.4f)
                {
                    var t = Hittables.Nearest(PipeTip, 0.32f);
                    if (t != null) { Strike(t, Mathf.Clamp(lVel.magnitude * 7f, 12f, 40f), lVel.normalized); strikeCd = 0.35f; }
                }
            }
        }

        void Strike(IHittable t, float dmg, Vector3 dir)
        {
            t.Hit(dmg, dir);
            Snd.At(t is CrashCart ? "hit_metal" : "hit_flesh", t.HitPoint, 1f, Random.Range(0.85f, 1.1f), 15f);
            GInput.Rumble(0.9f, 0.12f, true, false);
            Fx.Splat(t.HitPoint, t is CrashCart ? 0 : 1);
        }

        void Body(float dt)
        {
            if (Time.time - lastHurt > 6f) Health = Mathf.Min(100f, Health + dt * 3f);
            float exert = 1f - Stamina;
            float dread = Director.I != null ? Director.I.Dread / 100f : 0f;
            breath.volume = Mathf.MoveTowards(breath.volume, 0.05f + exert * 0.5f + dread * 0.25f, dt);
            breath.pitch = 1f + exert * 0.35f;
            heartT -= dt;
            float hr = Mathf.Lerp(1.05f, 0.42f, Mathf.Max(dread, 1f - Health / 100f));
            if (heartT <= 0f) { heartT = hr; float v = Mathf.Clamp01(dread * 1.2f + (1f - Health / 100f)); if (v > 0.15f) { Snd.Head("heartbeat", v * 0.9f); GInput.Rumble(v * 0.25f, 0.08f); } }
            Color c = Color.Lerp(new Color(0.78f, 0.7f, 0.64f), new Color(0.45f, 0.08f, 0.07f), 1f - Health / 100f);
            skin.SetColor("_BaseColor", c);
            Fx.Hurt(1f - Health / 100f);
        }

        /// Hands over your eyes for 3 seconds: the game pauses into the calm of a safe room.
        void Panic(float dt)
        {
            Vector3 eye = Head.position + Head.forward * 0.08f;
            bool cover = Vector3.Distance(LHand.position, eye) < 0.16f && Vector3.Distance(RHand.position, eye) < 0.16f;
            panicT = cover ? panicT + Time.unscaledDeltaTime : 0f;
            if (panicT > 3f) { panicT = -999f; Paused = !Paused; Time.timeScale = Paused ? 0f : 1f; AudioListener.pause = Paused; Fx.PauseCard(Paused); }
            if (!cover && panicT < 0f) panicT = 0f;
        }
    }

    /// A ladder or ledge you can grip.
    public class Climbable : MonoBehaviour
    {
        public static readonly List<Climbable> All = new List<Climbable>();
        public Bounds Area; public float Top; public Vector3 Over;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public static Climbable Near(Vector3 p, float pad)
        {
            foreach (var c in All) { var b = c.Area; b.Expand(pad * 2f); if (b.Contains(p)) return c; }
            return null;
        }
        public static Climbable Make(Transform parent, Bounds area, Vector3 over)
        {
            var g = new GameObject("Climbable"); g.transform.SetParent(parent, false);
            var c = g.AddComponent<Climbable>(); c.Area = area; c.Top = area.max.y; c.Over = over.normalized;
            return c;
        }
    }

    /// Head and hands from OpenXR every frame and right before rendering (mouse look in the editor).
    public class HeadTracker : MonoBehaviour
    {
        public Transform leftHand, rightHand;
        public static bool Tracked { get; private set; }
        static readonly List<XRInputSubsystem> subs = new List<XRInputSubsystem>();
        float yaw, pitch; bool origin;
        void OnEnable() { Application.onBeforeRender += Apply; }
        void OnDisable() { Application.onBeforeRender -= Apply; }
        void Update()
        {
            if (!origin) { SubsystemManager.GetSubsystems(subs); foreach (var s in subs) if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) origin = true; }
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (!Tracked && m != null && m.rightButton.isPressed) { var d = m.delta.ReadValue(); yaw += d.x * 0.15f; pitch = Mathf.Clamp(pitch - d.y * 0.15f, -80f, 80f); }
#endif
            if (GInput.Bot.Active && GInput.Bot.Move.sqrMagnitude > 0.01f)
            {   // the autopilot looks where it walks
                Vector3 local = transform.parent.InverseTransformDirection(GInput.Bot.Move); yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg; pitch = 0f;
            }
            Apply();
        }
        void Apply()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (head.isValid && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out Vector3 p) && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out Quaternion r))
            { Tracked = true; transform.localPosition = p; transform.localRotation = r; }
            else { Tracked = false; transform.localPosition = new Vector3(0f, 1.62f, 0f); transform.localRotation = Quaternion.Euler(pitch, yaw, 0f); }
            Hand(true, rightHand, new Vector3(0.2f, -0.32f, 0.38f));
            Hand(false, leftHand, new Vector3(-0.2f, -0.32f, 0.38f));
        }
        void Hand(bool right, Transform t, Vector3 fb)
        {
            if (!t) return;
            if (GInput.HandPose(right, out var p, out var r)) { t.localPosition = p; t.localRotation = r; }
            else { t.localPosition = transform.localPosition + transform.localRotation * fb; t.localRotation = transform.localRotation; }
        }
    }
}

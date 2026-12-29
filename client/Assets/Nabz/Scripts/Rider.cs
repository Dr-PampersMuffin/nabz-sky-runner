using UnityEngine;

namespace Nabz
{
    public enum Comfort { Breeze, Rush, Storm }

    /// The player: XR rig that rides the Pearl Track and flies between tracks.
    /// Physics is coaster-style: gravity pulls you down drops and slows you up hills, crests hold you for a beat,
    /// airtime hills lift you off the deck. Your real head is never rotated by the game: the rig yaws (and, in
    /// Rush/Storm, pitches or fully rolls) while head tracking stays yours.
    public class Rider : MonoBehaviour
    {
        public enum Mode { Intro, Track, Fly, Gap, Done }

        public Mode State = Mode.Intro;
        public Comfort ComfortLevel = Comfort.Breeze;
        public TrackPath Path;
        public TrackPath[] Tracks;
        /// True while riding a fork's side route (the canyon shortcut); TrackIndex still names the main track.
        public bool OnBranch; float branchRejoin;
        public float BranchFrom, BranchTo;          // main-track span of the branch being ridden (for progress)
        /// World 4 speed: extra top speed on the track, extra flight speed, and the long wingsuit glide.
        public static float SpeedBonus, FlightBonus; public static bool Glide;
        /// World 5: swimming. Neutral buoyancy (no sinking), stick or hands steer in 3D, and A fires a CURRENT SURGE:
        /// Current Control pushes the water behind you for a burst of speed (every 1.5 s).
        public static bool Swim; float surgeT;
        /// World 8: moon gravity. Jumps float far higher, and the leaps between moons become long, slow arcs.
        public static float LowGravity = 1f, GapStretch = 1f;
        public static System.Func<Vector3, float> FlightAccel;    // proximity boost in the wingsuit canyon
        public int TrackIndex;
        public float S, Speed, Lat, JumpH;
        public Vector3 Velocity;          // flight
        public Transform Head, LeftHand, RightHand;
        public Vector3 BodyCentre => transform.position + transform.up * 1.1f;
        public System.Func<Vector3> FlightTarget;
        public System.Action FellOff;               // missed every ring and fell: back to the start of the stage
        int gatesAtLaunch;   // steering assist (next Crown Gate / landing)
        public System.Action OnFinish;
        public float Overdrive;           // 0..1 meter, filled by Star Cores and gates

        float jumpV, yaw, pitch, airLift, slowMo;
        bool wingsWas, crestHush, liftWas, odWas;
        float hurtCool;

        /// Something hit you. A shield absorbs it; in a boss fight you lose a heart; elsewhere you drop shards and slow down.
        public void Hurt(string why)
        {
            if (hurtCool > 0f) return;
            hurtCool = 1f;
            Hud.HitFlash();
            if (PowerUps.Absorb()) return;
            Sfx.Play(Sfx.Clip("sfx_hurt"), 1f, 1f);
            NabzInput.Rumble(1f, 0.25f);
            Stage.Hits++;
            if (Boss.I != null && Boss.I.InFight) { Boss.I.LoseHeart(why); Speed *= 0.8f; return; }
            int lost = Mathf.Min(Hud.Pearls, 10);
            Hud.Pearls -= lost;
            Speed *= 0.55f;
            Hud.Toast(lost > 0 ? $"OUCH!  -{lost} shards\n{why}" : $"OUCH!\n{why}", 1.8f);
        }

        /// SAND BURST (won from the Sand Colossus): starting Overdrive blasts every enemy within 30 m.
        void SandBurst()
        {
            Hud.Toast("SAND BURST!", 1f);
            Sfx.Play(Sfx.Clip("sfx_burst"), 1f, 1.2f);
            NabzInput.Rumble(1f, 0.3f);
            Targeting.Impact(transform.position + transform.forward * 4f);
            Targeting.Burst(transform.position, 30f, 3f);
        }
        bool sliding;
        public bool Sliding => sliding;
        Vector3 lastFwd = Vector3.forward;
        int crestIx;

        const float G = 9.81f;
        public float MaxSpeed => ComfortLevel == Comfort.Breeze ? 30f : ComfortLevel == Comfort.Rush ? 42f : 55f;

        public static Rider Create()
        {
            var rig = new GameObject("Rider");
            var r = rig.AddComponent<Rider>();
            var offset = new GameObject("CameraOffset").transform;
            offset.SetParent(rig.transform, false);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(offset, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 4000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            r.Head = camGo.transform;
            r.LeftHand = Hand(offset, "LeftHand", true);
            r.RightHand = Hand(offset, "RightHand", false);
            // Head and hands straight from OpenXR every frame and right before render (no head-locked picture).
            var ht = camGo.AddComponent<Nabz.FrontEnd.NabzHeadTracker>();
            ht.leftHand = r.LeftHand; ht.rightHand = r.RightHand;
            // choices made in the menu
            r.ComfortLevel = (Comfort)(int)Nabz.FrontEnd.NabzSettings.Comfort;
            if (Nabz.FrontEnd.NabzSettings.Seated) offset.localPosition = new Vector3(0f, 0.45f, 0f);
            return r;
        }

        static Transform Hand(Transform parent, string name, bool left)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(left ? -0.25f : 0.25f, 1.1f, 0.35f);
            g.AddComponent<Glove>().Build(left);
            return g.transform;
        }

        /// Hands relative to the head, in the rig's frame (for wing steering).
        public bool HandsRel(out Vector3 l, out Vector3 r)
        {
            var off = Head.parent;
            l = off.InverseTransformPoint(LeftHand.position) - Head.localPosition;
            r = off.InverseTransformPoint(RightHand.position) - Head.localPosition;
            return NabzInput.Wings;
        }

        public void PlaceOnTrack(int index, float s, float speed)
        {
            OnBranch = false;
            TrackIndex = index; Path = Tracks[index]; S = s; Speed = speed; JumpH = 0f; jumpV = 0f; Lat = 0f;
            State = Mode.Track; crestIx = 0;
            while (crestIx < Path.Crests.Count && Path.Crests[crestIx] < S) crestIx++;
            Path.Eval(S, out var p, out var f, out _);
            yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        }

        void Update()
        {
            if (PauseMenu.I != null && PauseMenu.I.Open) return;      // paused: the world waits for RESUME
            float dt = Time.unscaledDeltaTime;
            if (slowMo > 0f) { slowMo -= dt; Time.timeScale = Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(slowMo / 0.6f)); }
            else Time.timeScale = 1f;
            dt *= Time.timeScale;

            if (NabzInput.Comfort)
            {
                ComfortLevel = (Comfort)(((int)ComfortLevel + 1) % 3);
                Hud.Toast("Comfort: " + ComfortLevel + (ComfortLevel == Comfort.Breeze ? "  (gentle)" : ComfortLevel == Comfort.Rush ? "  (full speed)" : "  (everything, VR veterans)"));
            }

            if (hurtCool > 0f) hurtCool -= dt;
            switch (State)
            {
                case Mode.Track: TrackUpdate(dt); break;
                case Mode.Fly: FlyUpdate(dt); break;
                case Mode.Gap: GapUpdate(dt); break;
            }
        }

        void TrackUpdate(float dt)
        {
            Path.Eval(S, out var p, out var f, out var u);

            // coaster physics: gravity along the slope, rolling friction and air drag
            Speed += -G * f.y * dt;
            Speed -= (0.02f * Speed * Speed * 0.05f + 0.3f) * dt;
            float run = NabzInput.Run;
            float od = NabzInput.Overdrive && Overdrive > 0.05f ? 1f : 0f;
            if (od > 0f) Overdrive = Mathf.Max(0f, Overdrive - dt * 0.25f);
            Speed += (run * 9f + od * 18f) * dt;

            if (PowerUps.Speed > 0f) Speed += 8f * dt;
            if (od > 0f && !odWas && Progression.SandBurst) SandBurst();
            odWas = od > 0f;
            float cap = MaxSpeed + od * 10f + (PowerUps.Speed > 0f ? 9f : 0f) + SpeedBonus + Progression.BootLevel * 2f;
            float minS = 8f;
            foreach (var z in Path.Zones)
                if (S >= z.x && S <= z.y) { minS = z.z; cap = Mathf.Min(cap, z.w); }
            foreach (var b in Path.Boosts)
                if (S >= b.x && S <= b.y) { Speed += b.z * dt; cap = Mathf.Max(cap, MaxSpeed + 12f + SpeedBonus); NabzInput.Rumble(0.35f, 0.05f); }
            Speed = Mathf.Clamp(Speed, minS, cap);

            // steer across the deck; slide crouches
            float handSteer = 0f;
            if (HandsRel(out var hl, out var hr)) handSteer = Mathf.Clamp(((hl.x + hr.x) * 0.5f) / 0.25f, -1f, 1f);
            Lat = Mathf.Clamp(Lat + Mathf.Clamp(NabzInput.Steer.x + handSteer, -1f, 1f) * 7f * dt, -TrackMesh.HalfWidth + 0.7f, TrackMesh.HalfWidth - 0.7f);
            sliding = NabzInput.Slide;

            // jump / airtime float
            if (NabzInput.Jump && JumpH <= 0.01f) { jumpV = 7.5f; Sfx.Play(Sfx.Whoosh, 0.6f, 1.3f); NabzInput.Rumble(0.3f, 0.08f); }
            if (crestIx < Path.Crests.Count && S >= Path.Crests[crestIx] - 4f)
            {
                // airtime: at a fast crest your body floats up off the deck for a moment
                if (Speed > 16f) { jumpV = Mathf.Max(jumpV, 2.2f + Speed * 0.06f); airLift = 0.8f; NabzInput.Rumble(0.6f, 0.25f); Sfx.Play(Sfx.Whoosh, 0.9f, 0.8f); }
                crestIx++;
            }
            jumpV -= G * 1.6f * LowGravity * dt;
            JumpH = Mathf.Max(0f, JumpH + jumpV * dt);
            if (JumpH <= 0f) jumpV = 0f;
            airLift = Mathf.Max(0f, airLift - dt);

            S += Speed * dt;
            Velocity = f * Speed;
            Sfx.Speed = Speed / 55f;
            bool inCrest = false;
            foreach (var z in Path.Zones) if (S >= z.x && S <= z.y && z.w < 10f) inCrest = true;
            if (inCrest && !crestHush) { NabzInput.Rumble(0.25f, 0.6f); }
            if (!inCrest && crestHush) { Sfx.Play(Sfx.Whoosh, 1f, 0.55f); NabzInput.Rumble(1f, 0.6f); }   // the floor drops away
            crestHush = inCrest;
            Sfx.Hush = inCrest;
            if (f.y > 0.25f && Speed < 16f) Sfx.Click(S);       // chain-lift clicks on the climbs

            // drop rumble: steep descent shakes the controllers
            if (f.y < -0.55f) NabzInput.Rumble(Mathf.InverseLerp(-0.55f, -0.95f, f.y) * 0.5f, dt * 1.5f);

            // forks: steer LEFT at the split to take the side route
            if (!OnBranch && Path.Branch != null && S - Speed * dt < Path.BranchS0 && S >= Path.BranchS0 && Lat < -0.6f)
            {
                BranchFrom = Path.BranchS0; BranchTo = Path.BranchRejoin;
                branchRejoin = Path.BranchRejoin; Path = Path.Branch; S = 0f; OnBranch = true; crestIx = 0;
                Hud.Toast("CANYON SHORTCUT!", 1.2f); NabzInput.Rumble(0.4f, 0.1f);
            }
            if (!OnBranch)
                foreach (var fk in Path.Forks)          // World 4 jetstreams: lean left or right at the split to change stream
                    if (S - Speed * dt < fk.S0 && S >= fk.S0 && (fk.Side < 0 ? Lat < -0.6f : Lat > 0.6f))
                    {
                        BranchFrom = fk.S0; BranchTo = fk.Rejoin;
                        branchRejoin = fk.Rejoin; Path = fk.P; S = 0f; OnBranch = true; crestIx = 0;
                        Hud.Toast(fk.Name, 1.4f); NabzInput.Rumble(0.5f, 0.15f); Sfx.Play(Sfx.Whoosh, 0.8f, 1.3f);
                        break;
                    }
            if (OnBranch && S >= Path.Length)
            {
                float sp = Speed, lt = Lat;
                PlaceOnTrack(TrackIndex, branchRejoin, sp);
                Lat = lt; OnBranch = false;
                return;
            }
            if (S >= Path.Length && Path.Loops) S -= Path.Length;
            if (S >= Path.Length)
            {
                if (Path.GapJump && TrackIndex + 1 < Tracks.Length)
                {
                    gapFrom = transform.position; gapT = 0f; gapSpeed = Speed;
                    gapTo = Tracks[TrackIndex + 1].PosAt(2f);
                    State = Mode.Gap; slowMo = 1.6f;
                    Sfx.Play(Sfx.Whoosh, 1f, 0.5f); NabzInput.Rumble(0.9f, 0.25f);
                    Hud.Toast("THE TRACK ENDS... HOLD ON!", 2f);
                    return;
                }
                if (Path.EndsInLaunch)
                {
                    Velocity = f * Mathf.Max(Speed, 30f) + Vector3.up * 9f;
                    gatesAtLaunch = Stage.GatesPassed; State = Mode.Fly; flyT = 0f;
                    slowMo = 1.1f;                          // the launch apex hangs for a moment
                    Sfx.Play(Sfx.Whoosh, 1f, 0.6f);
                    NabzInput.Rumble(1f, 0.3f);
                    Hud.Toast("FLY!  Lean the left stick to steer, pull back to dive");
                    return;
                }
                State = Mode.Done;
                Speed = 0f;
                OnFinish?.Invoke();
                return;
            }

            Vector3 r = Vector3.Cross(u, f).normalized;
            Vector3 body = p + r * Lat + u * (JumpH + (sliding ? -0.5f : 0f));
            Pose(body, f, u, dt);
        }

        /// Throw the rider up off the track (World 8's flower launchers).
        public void Launch(float v) { jumpV = Mathf.Max(jumpV, v); JumpH = Mathf.Max(JumpH, 0.02f); }

        Vector3 gapFrom, gapTo; float gapT, gapSpeed;

        void GapUpdate(float dt)
        {
            gapT += dt / (2.2f * GapStretch);
            float t = Mathf.Clamp01(gapT);
            Vector3 apex = (gapFrom + gapTo) * 0.5f + Vector3.up * (14f * GapStretch * GapStretch);
            Vector3 p = Vector3.Lerp(Vector3.Lerp(gapFrom, apex, t), Vector3.Lerp(apex, gapTo, t), t);
            Vector3 d = (Vector3.Lerp(apex, gapTo, t) - Vector3.Lerp(gapFrom, apex, t)).normalized;
            Pose(p, d, Vector3.up, dt);
            Sfx.Speed = gapSpeed / 55f;
            if (t >= 1f)
            {
                PlaceOnTrack(TrackIndex + 1, 2f, Mathf.Max(gapSpeed, 22f));
                NabzInput.Rumble(1f, 0.35f);                 // slam onto the catch track
                Sfx.Play(Sfx.Land, 1f, 0.8f);
                Hud.Toast("CAUGHT IT!", 1.2f);
            }
        }

        float flyT;
        /// Where the flight is (for the autopilot report).
        public string FlightInfo => $"pos {transform.position:F0} vel {Velocity:F0} flyT {flyT:0}";

        void FlyUpdate(float dt)
        {
            flyT += dt;
            if (flyT > 45f && TrackIndex + 1 < Tracks.Length)
            {   // a flight that never comes down (circling above the landing): Zuzu carries you in
                PlaceOnTrack(TrackIndex + 1, 0f, 22f);
                Hud.Toast("Zuzu caught you!");
                return;
            }
            Vector2 stick = NabzInput.Steer;
            Vector2 st = stick;
            if (stick.sqrMagnitude < 0.04f && HandsRel(out var wl, out var wr))
            {
                // arms out like wings: lower the right hand to bank right, hands down below the chest to dive,
                // hands up above the shoulders to climb
                float bank = Mathf.Clamp((wl.y - wr.y) / 0.35f, -1f, 1f);
                float height = (wl.y + wr.y) * 0.5f;
                float pitch = Mathf.Clamp((height + 0.3f) / 0.3f, -1f, 1f);
                st = new Vector2(bank, pitch);
            }
            Vector3 flat = new Vector3(Velocity.x, 0f, Velocity.z);
            float hs = flat.magnitude;
            // turn
            float turn = st.x * 105f;                       // sharp, snappy banking
            bool wings = NabzInput.Wings;
            if (wings && !wingsWas) { Hud.Toast("WINGS ON  -  your arms steer", 1.6f); NabzInput.Rumble(0.6f, 0.15f); }
            wingsWas = wings;
            if (wings) turn = st.x * 140f;                     // arms get full authority
            if (!wings && FlightTarget != null && ComfortLevel != Comfort.Storm)
            {
                // gentle assist toward the next gate so nobody gets lost in the sky
                Vector3 to = FlightTarget() - transform.position; to.y = 0f;
                float ang = Vector3.SignedAngle(flat, to, Vector3.up);
                if (Mathf.Abs(st.x) < 0.2f) turn += Mathf.Clamp(ang, -30f, 30f) * (ComfortLevel == Comfort.Breeze ? 0.8f : 0.35f);   // assist only when you're not steering
                else if (Swim) turn += Mathf.Clamp(ang, -30f, 30f) * 0.5f;      // underwater the current always nudges you toward the next ring
            }
            flat = Quaternion.AngleAxis(turn * dt, Vector3.up) * flat;
            // glide: lift holds you up, stick back (down) dives and gains speed, stick forward climbs a little
            // stick up = climb, stick down = dive; LEFT TRIGGER lifts you up (flying only)
            float lift = NabzInput.LeftTrigger;
            float dive = Mathf.Clamp01(-st.y), climb = Mathf.Max(Mathf.Clamp01(st.y), lift);
            float vy = Velocity.y;
            if (Swim)
            {
                float follow = 0f;
                if (FlightTarget != null && climb < 0.1f && dive < 0.1f) follow = Mathf.Clamp((FlightTarget().y - transform.position.y) * 0.6f, -8f, 8f);   // the current carries you up or down to the ring
                vy = Mathf.MoveTowards(vy, -1.2f + follow + climb * (10f + Progression.WingLevel) - dive * 12f, 12f * dt);   // underwater: you drift down gently
                surgeT -= dt;
                if ((NabzInput.Jump || NabzInput.Bot.Jump) && surgeT <= 0f)
                {
                    surgeT = 1.5f;
                    hs += 12f;
                    Hud.Toast("CURRENT SURGE!", 0.6f); Sfx.Play(Sfx.Whoosh, 1f, 0.7f); NabzInput.Rumble(0.6f, 0.15f);
                    SpeedFX.I?.Add(0.05f);
                }
            }
            else if (Glide)
                vy = Mathf.MoveTowards(vy, -4.5f + climb * (9f + Progression.WingLevel) - dive * 20f, 14f * dt);   // wingsuit: a long, flat glide
            else vy += (-G * (0.42f + dive * 1.3f) + climb * 13f) * dt;
            vy = Mathf.Clamp(vy, -30f, 12f);
            if (lift > 0.5f && !liftWas) { NabzInput.Rumble(0.3f, 0.08f, true, false); }
            liftWas = lift > 0.5f;
            hs += (dive * 6f - climb * 3f - 0.4f + NabzInput.Run * 3f) * dt;
            if (FlightAccel != null) hs += FlightAccel(transform.position) * dt;
            hs = Mathf.Clamp(hs, Glide ? 30f : Swim ? 20f : 14f, MaxSpeed + 10f + Progression.WingLevel * 3f + FlightBonus);
            if (flat.sqrMagnitude < 1e-4f) flat = transform.forward;
            Velocity = flat.normalized * hs + Vector3.up * vy;
            Sfx.Speed = Velocity.magnitude / 55f;

            Vector3 pos = transform.position + Velocity * dt;

            // land on the next track when close to its start
            int next = TrackIndex + 1;
            if (next < Tracks.Length)
            {
                var land = Tracks[next];
                float s = land.Nearest(pos);
                land.Eval(s, out var lp, out _, out var lu);
                float lr = Swim ? 14f : Glide ? 12f : 9f;           // underwater the current guides you in: a wider landing
                if (s < 60f && (pos - lp).sqrMagnitude < lr * lr && Vector3.Dot(pos - lp, lu) < (Swim ? 6f : 2.5f))
                {
                    PlaceOnTrack(next, s, Mathf.Clamp(Velocity.magnitude, 18f, MaxSpeed));
                    NabzInput.Rumble(0.8f, 0.2f);
                    Sfx.Play(Sfx.Land, 1f, 1f);
                    Hud.Toast("Nice landing!");
                    return;
                }
                // missed: never fall forever, the wind carries you back to the landing track
                // judged against the landing start, not the nearest point: a high stretch of the next ride passing
                // near the dive must not count as "below the track" (that sent World 3 back to the start)
                // swimmers float, so they never fall below the track: swimming past the landing counts as the miss
                Vector3 l0 = land.PosAt(0f), ldir = (land.PosAt(6f) - l0).normalized;
                bool swamPast = Swim && Vector3.Dot(pos - l0, ldir) > 10f;
                if (swamPast || pos.y < Mathf.Min(lp.y, l0.y) - 25f || pos.y < 3f)
                {
                    if (Stage.GatesPassed == gatesAtLaunch && FellOff != null && !Swim)      // a long swim is never sent back to the start
                    {
                        // no ring touched on the whole dive: back to the start of the stage
                        NabzInput.Rumble(1f, 0.4f);
                        Hud.Toast("MISSED EVERY RING!  Back to the start", 2.5f);
                        FellOff();
                        return;
                    }
                    PlaceOnTrack(next, 0f, 20f);
                    Hud.Toast("Zuzu caught you!");
                    return;
                }
            }
            Pose(pos, Velocity.normalized, Vector3.up, dt);
        }

        /// Applies the comfort rule: which parts of the track's rotation reach your body.
        void Pose(Vector3 body, Vector3 fwd, Vector3 up, float dt)
        {
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            // keep heading locked while the track is vertical or upside down (no sudden 180 flips in loops)
            if (flat.sqrMagnitude > 0.04f && up.y > 0.35f) lastFwd = flat.normalized;
            yaw = Mathf.Atan2(lastFwd.x, lastFwd.z) * Mathf.Rad2Deg;
            Quaternion target;
            switch (ComfortLevel)
            {
                case Comfort.Storm:
                    target = Quaternion.LookRotation(fwd, up);
                    break;
                case Comfort.Rush:
                    pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg, -30f, 30f);
                    if (up.y < 0.35f) pitch = 0f;
                    target = Quaternion.Euler(pitch, yaw, 0f);
                    break;
                default:
                    target = Quaternion.Euler(0f, yaw, 0f);
                    break;
            }
            float k = 1f - Mathf.Exp(-(ComfortLevel == Comfort.Storm ? 14f : 8f) * dt);
            transform.SetPositionAndRotation(body, Quaternion.Slerp(transform.rotation, target, k));
        }

        public void SpeedKick(float add, float overdrive)
        {
            if (State == Mode.Fly) Velocity += Velocity.normalized * add;
            else Speed += add;
            Overdrive = Mathf.Clamp01(Overdrive + overdrive);
        }
    }
}

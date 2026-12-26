using System.Text;
using UnityEngine;

namespace Nabz
{
    /// Automated playtester. Rides a whole stage like a player: holds the trigger, jumps barriers, gaps, ruptures and
    /// tail sweeps, slides under overheads and boss sweeps, changes sides for pillars, falling blocks, geysers,
    /// Sandfangs and basilisk beams, aims at whatever is hittable and fires. It records everything for the report.
    /// Only used by the playtest build step; never active in normal play.
    public class AutoPilot : MonoBehaviour
    {
        Rider rider;
        float strikeT, jumpHold, lane;
        public int Shots, Jumps, Slides, LaneChanges, MaxTrack, MaxBossPhase, Errors, Warnings, Frames;
        public float MinFps = 999f, SumDt;
        public readonly StringBuilder Log = new StringBuilder();
        float lastLaneTarget;

        public static AutoPilot Attach(Rider r)
        {
            var a = new GameObject("AutoPilot").AddComponent<AutoPilot>();
            a.rider = r;
            NabzInput.Bot.Active = true;
            Targeting.AimOverride = a.Aim;
            Application.logMessageReceived += a.OnLog;
            return a;
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            NabzInput.Bot.Active = false;
            Targeting.AimOverride = null;
        }

        void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Exception || t == LogType.Error) { Errors++; if (Errors < 30) Log.AppendLine($"ERROR {msg}\n{stack}"); }
            else if (t == LogType.Warning) Warnings++;
        }

        Ray? Aim()
        {
            var t = Targeting.BestOpen(rider.Head.position, 130f);
            if (t == null) return null;
            Vector3 from = rider.Head.position;
            return new Ray(from, (t.T.position - from).normalized);
        }

        void Update()
        {
            Frames++;
            float dt = Time.unscaledDeltaTime;
            SumDt += Time.deltaTime;
            if (Frames > 30 && dt > 0f) MinFps = Mathf.Min(MinFps, 1f / dt);
            MaxTrack = Mathf.Max(MaxTrack, rider.TrackIndex);
            if (Boss.I != null) MaxBossPhase = Mathf.Max(MaxBossPhase, Boss.I.Phase);

            NabzInput.Bot.Run = 1f;
            NabzInput.Bot.Lift = 0f;
            NabzInput.Bot.Jump = false;
            NabzInput.Bot.Slide = false;

            // ---- read what's coming
            float want = 0f;
            bool jump = false, slide = false;
            if (Hazards.I != null && Hazards.I.Next(out var k, out int side, out float d))
            {
                float lead = Mathf.Max(2.5f, rider.Speed * 0.18f);
                switch (k)
                {
                    case Hazards.Kind.Barrier: case Hazards.Kind.Gap: if (d < lead) jump = true; break;
                    case Hazards.Kind.Overhead: if (d < 6f) slide = true; break;
                    case Hazards.Kind.Pillar: case Hazards.Kind.FallingBlock: case Hazards.Kind.Geyser: if (d < 45f) want = -side * 2.2f; break;
                    case Hazards.Kind.Blade: if (d < lead + 1f) jump = true; if (d < 40f) want = lane >= 0f ? 2.2f : -2.2f; break;
                }
            }
            if (Creatures.I != null && Creatures.I.NextThreat(out var ck, out int cs, out float cd))
            {
                float lead = Mathf.Max(2.5f, rider.Speed * 0.18f);
                if ((ck == Creatures.Kind.Stalker || ck == Creatures.Kind.Razor) && cd < lead + 1f) jump = true;
                if (ck == Creatures.Kind.Fang && cd < 50f) want = -cs * 2.2f;
                if (ck == Creatures.Kind.Basilisk && cd < 30f) want = -cs * 2.2f;
            }
            if (Boss.I != null && Boss.I.InFight)
            {
                if (Boss.I.SweepAhead < 7f) slide = true;
                if (Boss.I.RuptureAhead < Mathf.Max(2.5f, rider.Speed * 0.18f)) jump = true;
            }

            // ---- act
            if (jump && rider.JumpH <= 0.01f && jumpHold <= 0f) { NabzInput.Bot.Jump = true; jumpHold = 0.4f; Jumps++; }
            jumpHold -= Time.deltaTime;
            if (slide) { NabzInput.Bot.Slide = true; Slides++; }
            if (Mathf.Abs(want - lastLaneTarget) > 0.1f) { LaneChanges++; lastLaneTarget = want; }
            lane = rider.Lat;
            NabzInput.Bot.Steer = new Vector2(Mathf.Clamp((want - rider.Lat) * 1.5f, -1f, 1f), 0f);
            NabzInput.Bot.Lift = 0f;
            if (rider.State == Rider.Mode.Fly)
            {   // fly like a player: bank toward the next ring, lift when it is above, dive when it is well below
                NabzInput.Bot.Steer = Vector2.zero;
                if (rider.FlightTarget != null)
                {
                    Vector3 to = rider.FlightTarget() - rider.transform.position;
                    Vector3 vel = rider.Velocity; vel.y = 0f; Vector3 fl = to; fl.y = 0f;
                    float ang = vel.sqrMagnitude > 0.1f ? Vector3.SignedAngle(vel, fl, Vector3.up) : 0f;
                    float dh = to.y - rider.Velocity.y * 0.6f;
                    NabzInput.Bot.Steer = new Vector2(Mathf.Clamp(ang / 25f, -1f, 1f), dh < -6f ? -0.6f : 0f);
                    NabzInput.Bot.Lift = dh > 1.5f ? 1f : 0f;
                }
            }

            // ---- shoot whatever is hittable, a few times a second (holds X while a laser is active)
            strikeT -= Time.deltaTime;
            bool target = Targeting.I != null && Targeting.I.Selected != null && (Targeting.I.Current == Targeting.State.Acquired || Targeting.I.Current == Targeting.State.Locked);
            if (PowerUps.Laser > 0f) NabzInput.Bot.Strike = target;
            else if (target && strikeT <= 0f) { NabzInput.Bot.Strike = true; strikeT = 0.3f; Shots++; }
            else NabzInput.Bot.Strike = false;
        }

        public string Report(string title, float seconds)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== {title} ===");
            sb.AppendLine($"game time {seconds:0}s  frames {Frames}  min fps (editor, no GPU) {MinFps:0}");
            sb.AppendLine($"furthest track {MaxTrack}  boss phase reached {MaxBossPhase}  boss defeated {(Boss.I != null && Boss.I.Defeated)}  finished {rider.State == Rider.Mode.Done}");
            sb.AppendLine($"jumps {Jumps}  slide frames {Slides}  lane changes {LaneChanges}  shots {Shots}");
            sb.AppendLine($"hits taken {Stage.Hits}  dodges {Stage.Dodges}  pods opened {Stage.PodsOpened}  reptiles beaten {Stage.ReptilesBeaten}  drones {Stage.DronesPopped}  gates {Stage.GatesPassed}  shards {Hud.Pearls}");
            sb.AppendLine($"errors/exceptions {Errors}  warnings {Warnings}");
            sb.Append(Log);
            return sb.ToString();
        }
    }
}

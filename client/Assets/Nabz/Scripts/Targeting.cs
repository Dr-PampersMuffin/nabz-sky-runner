using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// NABZ TARGET CONFIRMATION SYSTEM. Every enemy, boss part and weak point registers a Target here.
    /// Each frame the LEFT hand's aim ray picks the single most relevant target (aim angle, distance, priority),
    /// checks range, line of sight (occluders) and whether it can be hurt right now, and shows exactly that:
    ///   no target ......... thin white aim line, nothing highlighted
    ///   ACQUIRED .......... the target itself turns RED, red reticle, click + small buzz
    ///   LOCKED (held aim) . brighter red, spinning lock ring, "LOCKED" tag, lock beep
    ///   PROTECTED ......... AMBER tint + "SHIELDED" (shots bounce off)
    ///   BLOCKED ........... grey reticle + "BLOCKED" (something is in the way)
    /// Press X to fire. With a Laser pod active, hold X for a continuous beam.
    public class Target
    {
        public Transform T;
        public float Radius = 1f;
        public int Priority;                         // higher wins when aims overlap (weak points > armour > minions)
        public string Label = "";
        public Func<bool> Vulnerable = () => true;
        public Action<float> Damage;                 // amount (1 = one shot)
        public bool Alive = true;
        public Renderer[] Rends;
        public float Range = 70f;
        public bool Active => Alive && T != null && T.gameObject.activeInHierarchy;
    }

    public class Targeting : MonoBehaviour
    {
        public static Targeting I;
        static readonly List<Target> all = new List<Target>();
        static readonly List<(Transform t, float r)> occluders = new List<(Transform, float)>();

        public static Target Register(Transform t, float radius, int priority, string label, Action<float> damage, Func<bool> vulnerable = null)
        {
            var tg = new Target { T = t, Radius = radius, Priority = priority, Label = label, Damage = damage, Rends = t.GetComponentsInChildren<Renderer>(true) };
            if (vulnerable != null) tg.Vulnerable = vulnerable;
            all.Add(tg);
            return tg;
        }
        public static void Unregister(Target t) { if (t != null) { Clear(t); all.Remove(t); } }
        public static void AddOccluder(Transform t, float radius) => occluders.Add((t, radius));
        public static void ResetAll() { all.Clear(); occluders.Clear(); }

        /// Playtest hook: the AutoPilot aims through this instead of the left hand.
        public static System.Func<Ray?> AimOverride;
        /// For the AutoPilot: the nearest target that can be hurt right now and is in clear view.
        public static Target BestOpen(Vector3 from, float range = 70f)
        {
            Target best = null; float bd = range;
            foreach (var t in all)
            {
                if (!t.Active || !t.Vulnerable()) continue;
                float d = Vector3.Distance(from, t.T.position);
                if (d < bd && (I == null || !I.Occluded(from, t))) { bd = d; best = t; }
            }
            return best;
        }

        // tuning (configurable acquisition thresholds)
        public static float ConeDeg = 5f, LockSeconds = 0.35f;

        public enum State { None, Acquired, Locked, Protected, Blocked }
        public State Current { get; private set; }
        public Target Selected { get; private set; }

        Rider rider;
        LineRenderer aim, beam;
        Transform reticle, lockRing; Renderer retR, lockR; TextMesh tag;
        Material retRed, retAmber, retGrey, aimMat, aimRed;
        float heldOn, beamT, heat;
        static MaterialPropertyBlock mpb;
        static readonly Color Red = new Color(1f, 0.12f, 0.1f), Amber = new Color(1f, 0.65f, 0.1f);

        public static Targeting Create(Rider r)
        {
            ResetAll();
            var g = new GameObject("Targeting").AddComponent<Targeting>();
            I = g; g.rider = r;
            mpb = new MaterialPropertyBlock();
            g.aimMat = Gfx.Glow(new Color(0.85f, 0.95f, 1f));
            g.aimRed = Gfx.Glow(Red);
            g.aim = Line("AimRay", 0.012f, g.aimMat);
            g.beam = Line("ShotBeam", 0.06f, Gfx.Glow(new Color(1f, 0.35f, 0.3f)));
            g.retRed = Gfx.Glow(Red); g.retAmber = Gfx.Glow(Amber); g.retGrey = Gfx.Glow(new Color(0.6f, 0.62f, 0.68f));
            g.reticle = Gfx.MeshObj("Reticle", Gfx.Torus(1f, 0.06f, 32, 4), g.retRed, g.transform).transform;
            g.retR = g.reticle.GetComponent<Renderer>();
            g.lockRing = Gfx.MeshObj("LockRing", Gfx.Torus(1.35f, 0.1f, 6, 3), g.retRed, g.reticle).transform;   // hexagon lock ring
            g.lockR = g.lockRing.GetComponent<Renderer>();
            g.tag = Stage.Text(g.reticle, new Vector3(0f, 1.9f, 0f), 0.06f, Color.white);
            g.reticle.gameObject.SetActive(false);
            return g;
        }

        static LineRenderer Line(string n, float w, Material m)
        {
            var l = new GameObject(n).AddComponent<LineRenderer>();
            l.positionCount = 2; l.widthMultiplier = w; l.sharedMaterial = m; l.numCapVertices = 2;
            return l;
        }

        void Update()
        {
            bool paused = PauseMenu.I != null && PauseMenu.I.Open;
            bool canAim = !paused && (rider.State == Rider.Mode.Track || rider.State == Rider.Mode.Fly || rider.State == Rider.Mode.Gap);
            Vector3 o = rider.LeftHand.position, d = rider.LeftHand.forward;
            if (AimOverride != null) { var ray = AimOverride(); if (ray.HasValue) { o = ray.Value.origin; d = ray.Value.direction; } }
            aim.enabled = canAim;
            if (!canAim) { Select(null, State.None); return; }

            // ---- pick the most relevant target along the aim ray
            Target best = null; float bestScore = float.MaxValue;
            foreach (var t in all)
            {
                if (!t.Active) continue;
                Vector3 to = t.T.position - o;
                float dist = to.magnitude;
                if (dist > t.Range || dist < 0.5f) continue;
                float ang = Vector3.Angle(d, to);
                float allow = ConeDeg + Mathf.Atan2(t.Radius, dist) * Mathf.Rad2Deg;   // big targets are easier to hit
                if (ang > allow) continue;
                float score = ang / allow - t.Priority * 0.25f + dist * 0.002f;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            State st = State.None;
            if (best != null)
            {
                if (Occluded(o, best)) st = State.Blocked;
                else if (!best.Vulnerable()) st = State.Protected;
                else
                {
                    heldOn = best == Selected ? heldOn + Time.deltaTime : 0f;
                    st = heldOn >= LockSeconds ? State.Locked : State.Acquired;
                }
            }
            else heldOn = 0f;
            Select(best, st);

            // ---- aim line: white, red when on a hittable target
            float len = best != null ? Vector3.Distance(o, best.T.position) : 30f;
            aim.SetPosition(0, o); aim.SetPosition(1, o + d * len);
            aim.sharedMaterial = st == State.Acquired || st == State.Locked ? aimRed : aimMat;

            // ---- fire
            bool laser = PowerUps.Laser > 0f;
            if (laser && NabzInput.StrikeHeld && heat < 1f)
            {
                heat = Mathf.Min(1f, heat + Time.deltaTime * 0.22f);
                Vector3 end = best != null && st != State.Blocked ? best.T.position : o + d * 40f;
                Beam(o, end, 0.1f);
                if (st == State.Acquired || st == State.Locked) best.Damage?.Invoke(Time.deltaTime * 3f);
                Sfx.Loop("sfx_laser", true);
            }
            else
            {
                heat = Mathf.Max(0f, heat - Time.deltaTime * 0.35f);
                Sfx.Loop("sfx_laser", false);
                if (NabzInput.Strike) Fire(o, d, best, st);
            }
            beamT -= Time.deltaTime;
            if (beamT <= 0f) beam.enabled = false;
            Hud.LaserHeat = laser ? heat : -1f;
        }

        void Fire(Vector3 o, Vector3 d, Target t, State st)
        {
            if (t == null) { Beam(o, o + d * 30f, 0.12f); Sfx.Play(Sfx.Clip("sfx_zap"), 0.5f, 1.2f); return; }
            Beam(o, t.T.position, 0.15f);
            if (st == State.Blocked) { Sfx.Play(Sfx.Clip("sfx_shield_hit"), 0.6f, 0.8f); Hud.Toast("Blocked!  Aim around it", 1f); return; }
            if (st == State.Protected) { Sfx.Play(Sfx.Clip("sfx_shield_hit"), 0.8f, 1f); NabzInput.Rumble(0.3f, 0.06f, true, false); Hud.Toast("SHIELDED  -  find the glowing weak point", 1.4f); return; }
            Sfx.Play(Sfx.Clip("sfx_zap"), 0.8f, 1f);
            NabzInput.Rumble(0.7f, 0.08f, true, false);
            Impact(t.T.position);
            t.Damage?.Invoke(PowerUps.WeaponPower);
        }

        void Beam(Vector3 a, Vector3 b, float secs)
        {
            beam.enabled = true; beam.SetPosition(0, a); beam.SetPosition(1, b); beamT = secs;
        }

        public static void Impact(Vector3 p)
        {
            var go = new GameObject("HitSpark");
            go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.startLifetime = 0.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.6f); main.startColor = new Color(1f, 0.6f, 0.3f);
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Gfx.Glow(new Color(1f, 0.7f, 0.35f));
        }

        bool Occluded(Vector3 o, Target t)
        {
            Vector3 to = t.T.position - o;
            float dist = to.magnitude;
            Vector3 dir = to / dist;
            foreach (var (ot, r) in occluders)
            {
                if (ot == null || !ot.gameObject.activeInHierarchy || ot == t.T || t.T.IsChildOf(ot)) continue;
                Vector3 c = ot.position - o;
                float along = Vector3.Dot(c, dir);
                if (along <= 0f || along >= dist - t.Radius) continue;
                if ((c - dir * along).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        void Select(Target t, State st)
        {
            if (t != Selected || st != Current)
            {
                if (Selected != null && Selected != t) Clear(Selected);
                if (t != null && st != Current && (st == State.Acquired && Current != State.Locked))
                { Sfx.Play(Sfx.Clip("sfx_acquire"), 0.5f, 1f); NabzInput.Rumble(0.25f, 0.04f, true, false); }
                if (t != null && st == State.Locked && Current != State.Locked)
                { Sfx.Play(Sfx.Clip("sfx_lock"), 0.6f, 1f); NabzInput.Rumble(0.45f, 0.07f, true, false); }
                Selected = t; Current = st;
            }
            if (t == null || !t.Active) { reticle.gameObject.SetActive(false); return; }

            // tint the object itself
            Color tint = st == State.Protected ? Amber : st == State.Blocked ? new Color(0.55f, 0.55f, 0.6f) : Red;
            bool strong = st == State.Locked;
            Tint(t, st == State.Blocked ? (Color?)null : tint, strong);

            reticle.gameObject.SetActive(true);
            reticle.position = t.T.position;
            Vector3 look = t.T.position - rider.Head.position;
            reticle.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward);
            float s = Mathf.Max(0.6f, t.Radius * 1.25f);
            reticle.localScale = Vector3.one * s * (strong ? 1f + Mathf.Sin(Time.time * 18f) * 0.04f : 1f);
            retR.sharedMaterial = st == State.Protected ? retAmber : st == State.Blocked ? retGrey : retRed;
            lockRing.gameObject.SetActive(strong);
            lockRing.localRotation = Quaternion.Euler(0f, 0f, Time.time * 160f);
            lockR.sharedMaterial = retRed;
            tag.characterSize = 0.06f;
            tag.text = st == State.Locked ? $"<color=#FF4A3D>LOCKED</color>  {t.Label}" : st == State.Acquired ? $"<color=#FF4A3D>{t.Label}</color>"
                     : st == State.Protected ? $"<color=#FFB020>{t.Label}  SHIELDED</color>" : "<color=#BBBBBB>BLOCKED</color>";
            tag.transform.localScale = Vector3.one / Mathf.Max(0.6f, s) * Mathf.Clamp(look.magnitude / 12f, 0.6f, 3f);
        }

        static void Tint(Target t, Color? c, bool strong)
        {
            if (t.Rends == null) return;
            foreach (var r in t.Rends)
            {
                if (r == null || r is LineRenderer || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (c == null) { r.SetPropertyBlock(null); continue; }
                mpb.Clear();
                mpb.SetColor("_BaseColor", c.Value);
                mpb.SetColor("_EmissionColor", c.Value * (strong ? 2.2f : 1.2f));
                r.SetPropertyBlock(mpb);
            }
        }

        static void Clear(Target t)
        {
            if (t?.Rends == null) return;
            foreach (var r in t.Rends) if (r != null) r.SetPropertyBlock(null);
        }

        /// Area attack: damages every hittable target within radius.
        public static void Burst(Vector3 at, float radius, float dmg)
        {
            foreach (var t in all.ToArray())
                if (t.Active && t.Vulnerable() && (t.T.position - at).sqrMagnitude < radius * radius) t.Damage?.Invoke(dmg);
        }

        /// Called by a target when it dies so no stale red highlight remains.
        public static void Killed(Target t)
        {
            if (t == null) return;
            t.Alive = false;
            Clear(t);
            if (I != null && I.Selected == t) { I.Selected = null; I.Current = State.None; I.reticle.gameObject.SetActive(false); }
        }
    }
}

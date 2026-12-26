using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// A ride track: dense samples (about every metre) of position, forward and up, plus distance along the track.
    /// Built by TrackBuilder from coaster pieces (drops, airtime hills, loops, rolls, banked turns, launch ramps).
    public class TrackPath
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Up = new List<Vector3>();
        public readonly List<Vector3> Fwd = new List<Vector3>();
        public readonly List<float> S = new List<float>();
        public float Length => S.Count > 0 ? S[S.Count - 1] : 0f;
        public bool EndsInLaunch;
        /// The track ends in a gap: a scripted slow-motion jump lands you on the next track (no flying needed).
        public bool GapJump;
        /// A closed ring (the boss arena): running off the end puts you back at the start.
        public bool Loops;
        /// A fork: at BranchS0, steering to the LEFT takes the Branch path; it rejoins this track at BranchRejoin.
        public TrackPath Branch; public float BranchS0, BranchRejoin;
        /// Extra splits (World 4 jetstreams): Side -1 = lean left, +1 = lean right at S0; rejoins the main track at Rejoin.
        public readonly List<(TrackPath P, float S0, float Rejoin, int Side, string Name)> Forks = new List<(TrackPath, float, float, int, string)>();

        /// A parallel stream beside/above this track from s0 to s1, easing out to its offset and back in so it merges.
        public TrackPath Parallel(float s0, float s1, float side, float up)
        {
            var t = new TrackPath();
            for (float s = s0; s <= s1; s += 1f)
            {
                Eval(s, out var p, out var f, out var u);
                Vector3 r = Vector3.Cross(Vector3.up, new Vector3(f.x, 0f, f.z).normalized);
                float k = (s - s0) / (s1 - s0);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.15f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - k) / 0.15f));
                t.Pos.Add(p + r * side * e + Vector3.up * up * e);
                t.Up.Add(u);
            }
            t.Finish();
            return t;
        }

        /// A smooth Bezier track from one point/heading to another, dipping (or rising) by 'dip' in the middle.
        public static TrackPath Curve(Vector3 p0, Vector3 f0, Vector3 p1, Vector3 f1, float dip)
        {
            var t = new TrackPath();
            float L = Vector3.Distance(p0, p1);
            Vector3 c0 = p0 + f0.normalized * L * 0.35f - Vector3.up * dip, c1 = p1 - f1.normalized * L * 0.35f - Vector3.up * dip;
            int n = Mathf.Max(20, Mathf.CeilToInt(L * 1.3f));
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, m = 1f - k;
                t.Pos.Add(m * m * m * p0 + 3f * m * m * k * c0 + 3f * m * k * k * c1 + k * k * k * p1);
                t.Up.Add(Vector3.up);
            }
            t.Finish();
            return t;
        }
        /// Every vertical loop: centre, the loop plane's side axis, radius, start distance (for landmarks and placements).
        public readonly List<(Vector3 C, Vector3 Side, float R, float S0)> LoopInfo = new List<(Vector3, Vector3, float, float)>();

        /// Speed zones along the track (start, end, min speed, max speed). Crest zones hold you at the top of a
        /// drop for a heartbeat; loop zones guarantee enough speed to get round.
        public readonly List<Vector4> Zones = new List<Vector4>();
        /// Boost pads: (start, end, boost m/s per second).
        public readonly List<Vector3> Boosts = new List<Vector3>();
        /// Airtime crests (distance), used for the float feeling, haptics and wind whoosh.
        public readonly List<float> Crests = new List<float>();

        public void Finish()
        {
            Fwd.Clear(); S.Clear();
            float acc = 0f;
            for (int i = 0; i < Pos.Count; i++)
            {
                if (i > 0) acc += Vector3.Distance(Pos[i - 1], Pos[i]);
                S.Add(acc);
                Vector3 a = Pos[Mathf.Max(0, i - 1)], b = Pos[Mathf.Min(Pos.Count - 1, i + 1)];
                Fwd.Add((b - a).normalized);
            }
            for (int i = 0; i < Up.Count; i++)
            {
                Vector3 u = Up[i] - Vector3.Dot(Up[i], Fwd[i]) * Fwd[i];
                Up[i] = u.sqrMagnitude > 1e-6f ? u.normalized : (i > 0 ? Up[i - 1] : Vector3.up);
            }
        }

        int Index(float s)
        {
            int lo = 0, hi = S.Count - 1;
            if (s <= 0f) return 0;
            if (s >= Length) return Mathf.Max(0, S.Count - 2);
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (S[m] <= s) lo = m; else hi = m; }
            return lo;
        }

        public void Eval(float s, out Vector3 pos, out Vector3 fwd, out Vector3 up)
        {
            int i = Index(s);
            int j = Mathf.Min(i + 1, S.Count - 1);
            float seg = Mathf.Max(1e-4f, S[j] - S[i]);
            float t = Mathf.Clamp01((s - S[i]) / seg);
            pos = Vector3.Lerp(Pos[i], Pos[j], t);
            fwd = Vector3.Slerp(Fwd[i], Fwd[j], t).normalized;
            up = Vector3.Slerp(Up[i], Up[j], t).normalized;
        }

        public Vector3 PosAt(float s) { Eval(s, out var p, out _, out _); return p; }

        /// Nearest distance along the track to a world point (coarse search, then refine).
        public float Nearest(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Pos.Count; i += 4)
            {
                float d = (Pos[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            int a = Mathf.Max(0, best - 4), b = Mathf.Min(Pos.Count - 1, best + 4);
            for (int i = a; i <= b; i++)
            {
                float d = (Pos[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return S[best];
        }
    }

    /// Lays a track like a coaster designer: a cursor with a position and a flat heading, and pieces that each add
    /// samples. Up vectors are explicit for loops and rolls, otherwise world-up tilted by the bank angle.
    public class TrackBuilder
    {
        public readonly TrackPath Path = new TrackPath();
        Vector3 p;
        Vector3 h;   // flat heading
        const float Step = 1f;

        public TrackBuilder(Vector3 start, Vector3 heading)
        {
            p = start; h = new Vector3(heading.x, 0f, heading.z).normalized;
            Add(p, Vector3.up);
        }

        public Vector3 Cursor => p;
        public Vector3 Heading => h;
        public float Dist => Path.Pos.Count > 1 ? EstimateLength() : 0f;

        float EstimateLength()
        {
            float acc = 0f;
            for (int i = 1; i < Path.Pos.Count; i++) acc += Vector3.Distance(Path.Pos[i - 1], Path.Pos[i]);
            return acc;
        }

        void Add(Vector3 pos, Vector3 up) { Path.Pos.Add(pos); Path.Up.Add(up); }

        static Vector3 Banked(Vector3 fwd, float bankDeg)
        {
            Vector3 u = Vector3.up - Vector3.Dot(Vector3.up, fwd) * fwd;
            if (u.sqrMagnitude < 1e-6f) u = Vector3.up;
            return Quaternion.AngleAxis(-bankDeg, fwd) * u.normalized;
        }

        /// Straight or sloped run; profile 0 = linear, 1 = eased both ends (no kinks).
        public TrackBuilder Run(float len, float dy = 0f)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(len / Step));
            Vector3 o = p;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                float e = (1f - Mathf.Cos(Mathf.PI * x)) * 0.5f;
                Vector3 q = o + h * (len * x) + Vector3.up * (dy * e);
                Add(q, Vector3.up);
            }
            p = o + h * len + Vector3.up * dy;
            return this;
        }

        /// A big drop: a short level crest (the heartbeat before the fall), then a steep eased plunge.
        public TrackBuilder Drop(float len, float depth, float crestLen = 8f, float crestSpeed = 5f)
        {
            float s0 = Dist;
            Run(crestLen);
            Path.Zones.Add(new Vector4(s0, s0 + crestLen, 3f, crestSpeed));
            int n = Mathf.Max(2, Mathf.CeilToInt(len / Step));
            Vector3 o = p;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                // steeper than a cosine in the middle: smootherstep
                float e = x * x * x * (x * (6f * x - 15f) + 10f);
                Add(o + h * (len * x) - Vector3.up * (depth * e), Vector3.up);
            }
            p = o + h * len - Vector3.up * depth;
            return this;
        }

        /// Airtime hill: up, a floating crest, then a sudden fall back down.
        public TrackBuilder Hill(float len, float height)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(len / Step));
            Vector3 o = p;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                float y = Mathf.Pow(Mathf.Sin(Mathf.PI * x), 2f);
                Add(o + h * (len * x) + Vector3.up * (height * y), Vector3.up);
            }
            Path.Crests.Add(Dist - len * 0.5f);
            p = o + h * len;
            return this;
        }

        /// Banked turn. deg > 0 turns right. Bank peaks mid-turn.
        public TrackBuilder Turn(float deg, float radius, float bankDeg, float dy = 0f)
        {
            float arc = Mathf.Abs(deg) * Mathf.Deg2Rad * radius;
            int n = Mathf.Max(4, Mathf.CeilToInt(arc / Step));
            Vector3 right = Vector3.Cross(Vector3.up, h);
            float side = Mathf.Sign(deg);
            Vector3 centre = p + right * side * radius;
            Vector3 o = p, h0 = h;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                float a = deg * x;
                Vector3 hd = Quaternion.AngleAxis(a, Vector3.up) * h0;
                Vector3 r = Quaternion.AngleAxis(a, Vector3.up) * (-right * side * radius);
                float e = (1f - Mathf.Cos(Mathf.PI * x)) * 0.5f;
                Vector3 q = centre + r + Vector3.up * (dy * e);
                float bank = bankDeg * Mathf.Sin(Mathf.PI * x) * side;
                Add(q, Banked(hd, bank));
            }
            h = (Quaternion.AngleAxis(deg, Vector3.up) * h0).normalized;
            if (dy > 20f) { float s1 = Dist; Path.Zones.Add(new Vector4(s1 - arc, s1, 11f, 999f)); }
            p = centre + Quaternion.AngleAxis(deg, Vector3.up) * (-right * side * radius) + Vector3.up * dy;
            _ = o;
            return this;
        }

        /// Vertical loop, shifted sideways so the exit clears the entry.
        public TrackBuilder Loop(float radius, float sideShift)
        {
            float s0 = Dist;
            float arc = 2f * Mathf.PI * radius;
            int n = Mathf.Max(24, Mathf.CeilToInt(arc / Step));
            Vector3 right = Vector3.Cross(Vector3.up, h);
            Vector3 o = p;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                float a = 2f * Mathf.PI * x;
                // ease the side shift so the track is never twisted at entry/exit
                float sh = sideShift * (1f - Mathf.Cos(Mathf.PI * x)) * 0.5f;
                Vector3 q = o + h * (radius * Mathf.Sin(a)) + Vector3.up * (radius * (1f - Mathf.Cos(a))) + right * sh;
                Vector3 centre = o + Vector3.up * radius + right * sh;
                Add(q, (centre - q).normalized);
            }
            p = o + right * sideShift;
            Path.Zones.Add(new Vector4(s0 - 10f, s0 + arc + 5f, 20f + radius * 0.6f, 999f));
            Path.LoopInfo.Add((o + Vector3.up * radius + right * sideShift * 0.5f, right, radius, s0));
            return this;
        }

        /// Heartline roll (corkscrew feel): the track twists 360 x turns around your body while running forward.
        public TrackBuilder Roll(float len, float turns, float dy = 0f)
        {
            int n = Mathf.Max(8, Mathf.CeilToInt(len / Step));
            Vector3 o = p;
            for (int i = 1; i <= n; i++)
            {
                float x = (float)i / n;
                float e = (1f - Mathf.Cos(Mathf.PI * x)) * 0.5f;
                float ang = 360f * turns * e;
                Vector3 q = o + h * (len * x) + Vector3.up * (dy * e);
                Add(q, Quaternion.AngleAxis(-ang, h) * Vector3.up);
            }
            p = o + h * len + Vector3.up * dy;
            return this;
        }

        public TrackBuilder Boost(float len, float accel)
        {
            float s0 = Dist;
            Path.Boosts.Add(new Vector3(s0, s0 + len, accel));
            return Run(len);
        }

        public TrackPath Build(bool endsInLaunch)
        {
            Path.EndsInLaunch = endsInLaunch;
            Path.Finish();
            return Path;
        }
    }
}

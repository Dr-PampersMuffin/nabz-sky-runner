using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Track obstacles. Each shows a warning sign ("JUMP!", "SLIDE!", "DODGE!") well before you reach it.
    ///   Barrier ....... low wall across the deck: JUMP
    ///   Overhead ...... beam at head height: SLIDE (hold B)
    ///   Pillar ........ blocks one side: steer to the OTHER side
    ///   Blade ......... a spinning stone blade sweeping one side then the other: time it and dodge
    ///   FallingBlock .. drops onto one side as you approach (its shadow shows where): dodge
    ///   Geyser ........ erupts on one side every few seconds (rumbles first): dodge
    ///   Gap ........... a missing section of track: JUMP over it
    public class Hazards : MonoBehaviour
    {
        public enum Kind { Barrier, Overhead, Pillar, Blade, FallingBlock, Geyser, Gap }
        class H
        {
            public Kind K; public int Track; public float S; public int Side;    // side -1 left / +1 right / 0 whole deck
            public Transform T, Moving, Sign; public bool Passed; public float Timer; public Vector3 P, F, U, R;
        }
        readonly List<H> list = new List<H>();
        Rider rider;
        public static bool DesertLook;
        public static Hazards I;
        /// For the AutoPilot: the next hazard ahead on the rider's track.
        public bool Next(out Kind k, out int side, out float dist)
        {
            k = Kind.Barrier; side = 0; dist = 999f;
            foreach (var h in list)
            {
                if (h.Track != rider.TrackIndex || rider.OnBranch) continue;
                float a = h.S - rider.S;
                if (a > -0.5f && a < dist) { dist = a; k = h.K; side = h.Side; }
            }
            return dist < 999f;
        }
        Material stone, stone2, warnY, warnB, glowHot;

        public static Hazards Create(Rider r, bool desert)
        {
            var h = new GameObject("Hazards").AddComponent<Hazards>();
            h.rider = r; DesertLook = desert; I = h;
            h.stone = Creatures.Inferno ? Gfx.Textured("Tex/obsidian", new Color(0.7f, 0.6f, 0.6f), 2f) : Creatures.Moon ? Gfx.Textured("Tex/moonrock", Color.white, 2f) : Creatures.Dream ? Gfx.Solid(new Color(0.85f, 0.85f, 1f), 0.98f, 0.3f, new Color(0.2f, 0.15f, 0.35f)) : Creatures.Ocean ? Gfx.Textured("Tex/coralstone", new Color(0.85f, 0.8f, 0.85f), 2f) : Creatures.Sky ? Gfx.Textured("Tex/marble", new Color(0.98f, 0.95f, 0.9f), 2f) : Creatures.Ice ? Gfx.Textured("Tex/ice", new Color(0.75f, 0.9f, 1f), 2f) : Gfx.Textured(desert ? "Tex/sandstone" : "Tex/mossrock", desert ? new Color(0.95f, 0.75f, 0.55f) : new Color(0.7f, 0.72f, 0.7f), 2f);
            h.stone2 = Gfx.Solid(Creatures.Inferno ? new Color(0.25f, 0.1f, 0.05f) : Creatures.Moon ? new Color(0.5f, 0.55f, 0.75f) : Creatures.Dream ? new Color(0.6f, 0.45f, 0.85f) : Creatures.Ocean ? new Color(0.2f, 0.45f, 0.55f) : Creatures.Sky ? Gfx.Gold : Creatures.Ice ? new Color(0.45f, 0.55f, 0.75f) : desert ? new Color(0.75f, 0.5f, 0.3f) : new Color(0.4f, 0.45f, 0.42f), 0.2f);
            h.warnY = Gfx.Glow(new Color(1f, 0.82f, 0.15f));
            h.warnB = Gfx.Glow(new Color(0.3f, 0.75f, 1f));
            h.glowHot = Gfx.Glow(Creatures.Inferno ? new Color(1f, 0.45f, 0.05f) : Creatures.Moon ? new Color(0.55f, 0.8f, 1f) : Creatures.Dream ? new Color(1f, 0.45f, 0.85f) : Creatures.Ocean ? new Color(1f, 0.45f, 0.75f) : Creatures.Sky ? new Color(0.4f, 0.9f, 1f) : Creatures.Ice ? new Color(0.75f, 0.4f, 1f) : desert ? new Color(1f, 0.45f, 0.15f) : new Color(0.4f, 1f, 0.9f));
            return h;
        }

        public void Add(int trackIndex, float s, Kind k, int side = 0)
        {
            var path = rider.Tracks[trackIndex];
            if (s < 5f || s > path.Length - 5f) return;
            path.Eval(s, out var p, out var f, out var u);
            var r = Vector3.Cross(u, f).normalized;
            var h = new H { K = k, Track = trackIndex, S = s, Side = side, P = p, F = f, U = u, R = r };
            var g = new GameObject("Hazard_" + k).transform;
            g.SetParent(transform, false);
            g.SetPositionAndRotation(p, Quaternion.LookRotation(f, u));
            h.T = g;
            float W = TrackMesh.HalfWidth;
            switch (k)
            {
                case Kind.Barrier:
                    Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(0f, 0.45f, 0f), new Vector3(W * 2.2f, 0.9f, 0.8f));
                    Gfx.Prim(PrimitiveType.Cube, warnY, g, new Vector3(0f, 0.92f, -0.41f), new Vector3(W * 2.2f, 0.08f, 0.02f));
                    break;
                case Kind.Overhead:
                    Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(0f, 1.95f, 0f), new Vector3(W * 2.4f, 0.7f, 0.9f));
                    Gfx.Prim(PrimitiveType.Cube, stone2, g, new Vector3(-W - 0.5f, 1f, 0f), new Vector3(0.6f, 2.8f, 0.9f));
                    Gfx.Prim(PrimitiveType.Cube, stone2, g, new Vector3(W + 0.5f, 1f, 0f), new Vector3(0.6f, 2.8f, 0.9f));
                    Gfx.Prim(PrimitiveType.Cube, warnB, g, new Vector3(0f, 1.58f, -0.46f), new Vector3(W * 2.4f, 0.08f, 0.02f));
                    break;
                case Kind.Pillar:
                    Gfx.Prim(PrimitiveType.Cylinder, stone, g, new Vector3(side * W * 0.5f, 2f, 0f), new Vector3(W * 0.95f, 2f, W * 0.95f));
                    Gfx.Prim(PrimitiveType.Cylinder, warnY, g, new Vector3(side * W * 0.5f, 4.05f, 0f), new Vector3(W * 0.97f, 0.05f, W * 0.97f));
                    break;
                case Kind.Blade:
                {
                    var hub = new GameObject("BladeHub").transform; hub.SetParent(g, false); hub.localPosition = new Vector3(0f, 6f, 0f);
                    Gfx.Prim(PrimitiveType.Cube, stone, hub, new Vector3(0f, -3f, 0f), new Vector3(1.2f, 5.6f, 0.5f));
                    Gfx.Prim(PrimitiveType.Cube, glowHot, hub, new Vector3(0f, -5.6f, -0.26f), new Vector3(1.3f, 0.3f, 0.02f));
                    Gfx.Prim(PrimitiveType.Cylinder, stone2, g, new Vector3(0f, 6.2f, 0f), new Vector3(1f, 0.4f, 1f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Gfx.Prim(PrimitiveType.Cube, stone2, g, new Vector3(-W - 0.6f, 3.2f, 0f), new Vector3(0.6f, 6.4f, 0.6f));
                    Gfx.Prim(PrimitiveType.Cube, stone2, g, new Vector3(W + 0.6f, 3.2f, 0f), new Vector3(0.6f, 6.4f, 0.6f));
                    Gfx.Prim(PrimitiveType.Cube, stone2, g, new Vector3(0f, 6.6f, 0f), new Vector3(W * 2.6f, 0.5f, 0.6f));
                    h.Moving = hub;
                    break;
                }
                case Kind.FallingBlock:
                {
                    var b = Gfx.Prim(PrimitiveType.Cube, stone, g, new Vector3(side * W * 0.5f, 22f, 0f), new Vector3(W * 0.95f, 2.2f, 2.4f)).transform;
                    Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0f, 0f, 0f, 0.45f)), g, new Vector3(side * W * 0.5f, 0.05f, 0f), new Vector3(W, 2.6f, 1f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    h.Moving = b;
                    break;
                }
                case Kind.Geyser:
                {
                    var col = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Fade(DesertLook ? new Color(1f, 0.75f, 0.45f, 0.8f) : new Color(0.75f, 0.95f, 1f, 0.8f)), g, new Vector3(side * W * 0.5f, 3f, 0f), new Vector3(W * 0.9f, 3f, W * 0.9f)).transform;
                    Gfx.Prim(PrimitiveType.Cylinder, glowHot, g, new Vector3(side * W * 0.5f, 0.04f, 0f), new Vector3(W * 0.7f, 0.02f, W * 0.7f));
                    h.Moving = col;
                    break;
                }
                case Kind.Gap:
                    // a dark broken section with jagged edges; the track mesh stays (no fall-through) but touching it hurts
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.05f, 0.05f, 0.08f), 0f), g, new Vector3(0f, 0.03f, 0f), new Vector3(W * 2.05f, 0.06f, 4.5f));
                    Gfx.Prim(PrimitiveType.Cube, warnY, g, new Vector3(0f, 0.08f, -2.3f), new Vector3(W * 2.05f, 0.04f, 0.2f));
                    break;
            }
            // warning sign, shown as you approach
            string word = k == Kind.Barrier || k == Kind.Gap ? "JUMP!" : k == Kind.Overhead ? "SLIDE!" : side < 0 ? "GO RIGHT  >>" : side > 0 ? "<<  GO LEFT" : "DODGE!";
            if (k == Kind.Blade) word = "TIME IT!";
            var sign = Stage.Text(g, new Vector3(0f, 4.5f, 0f), 0.09f, k == Kind.Overhead ? new Color(0.4f, 0.8f, 1f) : new Color(1f, 0.85f, 0.2f));
            sign.text = word;
            h.Sign = sign.transform;
            list.Add(h);
        }

        void Update()
        {
            float t = Time.time;
            foreach (var h in list)
            {
                bool sameTrack = rider.TrackIndex == h.Track && rider.State == Rider.Mode.Track && !rider.OnBranch;
                float ahead = sameTrack ? h.S - rider.S : 999f;
                // sign: visible 15..70 m ahead, facing you
                h.Sign.gameObject.SetActive(ahead > 4f && ahead < 70f);
                if (h.Sign.gameObject.activeSelf) h.Sign.rotation = Quaternion.LookRotation(h.Sign.position - rider.Head.position);

                int danger = h.Side;     // which side is dangerous right now
                switch (h.K)
                {
                    case Kind.Blade:
                    {
                        float ang = Mathf.Sin(t * 1.6f + h.S) * 70f;
                        h.Moving.localRotation = Quaternion.Euler(0f, 0f, ang);
                        danger = ang > 25f ? 1 : ang < -25f ? -1 : 0;   // the blade tip sweeps across the deck
                        if (ahead > 0f && ahead < 30f && h.Timer <= 0f) { Sfx.PlayAt(Sfx.Clip("sfx_blade"), h.P, 0.8f); h.Timer = 1.2f; }
                        break;
                    }
                    case Kind.FallingBlock:
                    {
                        float k = Mathf.Clamp01(1f - (ahead - 12f) / 28f);       // falls while you close from 40 m to 12 m
                        if (!sameTrack || h.Passed) k = h.Passed ? 1f : 0f;
                        h.Moving.localPosition = new Vector3(h.Side * TrackMesh.HalfWidth * 0.5f, Mathf.Lerp(22f, 1.1f, k * k), 0f);
                        if (k >= 1f && h.Timer == 0f && sameTrack) { h.Timer = -1f; Sfx.PlayAt(Sfx.Clip("sfx_crumble"), h.P, 1f); NabzInput.Rumble(0.5f, 0.2f); }
                        break;
                    }
                    case Kind.Geyser:
                    {
                        float cyc = Mathf.Repeat(t + h.S * 0.1f, 3.2f);
                        bool on = cyc < 1.3f;
                        h.Moving.localScale = new Vector3(TrackMesh.HalfWidth * 0.9f, on ? 3f : 0.01f, TrackMesh.HalfWidth * 0.9f);
                        h.Moving.localPosition = new Vector3(h.Side * TrackMesh.HalfWidth * 0.5f, on ? 3f : 0f, 0f);
                        danger = on ? h.Side : 99;
                        if (on && cyc < 0.05f && ahead > 0f && ahead < 50f) Sfx.PlayAt(Sfx.Clip("sfx_geyser"), h.P, 0.8f);
                        break;
                    }
                }
                if (h.Timer > 0f) h.Timer -= Time.deltaTime;

                // passing check: the moment you cross the hazard's position
                if (!sameTrack) continue;
                if (rider.S < h.S - 1f) { h.Passed = false; continue; }
                if (h.Passed || rider.S > h.S + 2f) continue;
                h.Passed = true;
                bool hit = false;
                float lat = rider.Lat, W = TrackMesh.HalfWidth;
                switch (h.K)
                {
                    case Kind.Barrier: case Kind.Gap: hit = rider.JumpH < 0.85f; break;
                    case Kind.Overhead: hit = !rider.Sliding || rider.JumpH > 0.3f; break;
                    case Kind.Pillar: case Kind.FallingBlock: hit = h.Side < 0 ? lat < 0.3f : lat > -0.3f; break;
                    case Kind.Geyser: hit = danger != 99 && (h.Side < 0 ? lat < 0.3f : lat > -0.3f); break;
                    case Kind.Blade: hit = danger != 0 && (danger < 0 ? lat < 0.6f : lat > -0.6f) && rider.JumpH < 1.2f; break;
                }
                if (hit) rider.Hurt(h.K == Kind.Overhead ? "Duck under it!  Hold B to slide" : h.K == Kind.Barrier || h.K == Kind.Gap ? "Jump it!  Press A" : "Steer to the open side!");
                else { Stage.Dodges++; if (Random.value < 0.35f) Hud.Toast("Nice!", 0.6f); }
            }
        }
    }
}

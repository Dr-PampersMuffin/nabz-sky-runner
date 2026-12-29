using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// A procedurally built and animated reptile body: head with opening jaw and glowing eyes, a chain of spine
    /// segments with scale texture, legs that walk, an optional crest of spikes, crystals and wings.
    public class ReptileBody
    {
        public Transform Root, Head, Jaw;
        public readonly List<Transform> Segs = new List<Transform>();
        public readonly List<Transform> Legs = new List<Transform>();
        public readonly List<Transform> Wings = new List<Transform>();
        public readonly List<Transform> Crystals = new List<Transform>();
        public float Length, Size;
        public Material Eye;
        float seg;

        public static ReptileBody Build(Transform parent, string name, float size, int segments, Color skin, Color belly, Color accent,
                                        int legPairs = 2, bool wings = false, bool spikes = true, bool crystals = false, float neck = 1f)
        {
            var b = new ReptileBody { Size = size };
            b.Root = new GameObject(name).transform;
            b.Root.SetParent(parent, false);
            var skinM = Gfx.Textured("Tex/scales", skin, 2f);
            var bellyM = Gfx.Solid(belly, 0.3f);
            var acc = Gfx.Solid(accent, 0.8f, 0.4f, accent * 0.6f);
            b.Eye = new Material(Gfx.Solid(new Color(1f, 0.85f, 0.2f), 0.9f, 0f, new Color(1f, 0.7f, 0.1f) * 2f));   // own copy: eyes flare per creature
            b.seg = size * 0.55f;
            var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 6);
            for (int i = 0; i < segments; i++)
            {
                var s = new GameObject("Seg" + i).transform;
                s.SetParent(b.Root, false);
                float k = i / (float)Mathf.Max(1, segments - 1);
                float w = size * Mathf.Lerp(1f, 0.25f, Mathf.Pow(k, 1.3f)) * (i < 2 ? 0.9f : 1f);
                Gfx.Prim(PrimitiveType.Sphere, skinM, s, Vector3.zero, new Vector3(w, w * 0.8f, b.seg * 1.5f));
                Gfx.Prim(PrimitiveType.Sphere, bellyM, s, new Vector3(0f, -w * 0.18f, 0f), new Vector3(w * 0.85f, w * 0.5f, b.seg * 1.4f));
                if (spikes && i % 1 == 0 && k < 0.85f)
                {
                    var sp = Gfx.MeshObj("Spike", horn, acc, s);
                    sp.transform.localPosition = new Vector3(0f, w * 0.38f, 0f);
                    sp.transform.localScale = new Vector3(w * 0.15f, w * (0.35f + (i % 2) * 0.15f), w * 0.15f);
                    sp.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                }
                if (crystals && i % 2 == 1 && k < 0.7f)
                {
                    var c = new GameObject("Crystal");
                    c.transform.SetParent(s, false);
                    c.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    c.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(new Color(0.4f, 0.95f, 1f), 0.95f, 0f, new Color(0.2f, 0.8f, 1f) * 1.8f);
                    c.transform.localPosition = new Vector3(0f, w * 0.5f, 0f);
                    c.transform.localScale = Vector3.one * w * 0.45f;
                    b.Crystals.Add(c.transform);
                }
                b.Segs.Add(s);
            }
            // head
            b.Head = new GameObject("Head").transform;
            b.Head.SetParent(b.Root, false);
            float hs = size * 0.85f;
            Gfx.Prim(PrimitiveType.Sphere, skinM, b.Head, new Vector3(0f, 0.05f * hs, 0.35f * hs), new Vector3(hs * 0.8f, hs * 0.55f, hs * 1.3f));
            b.Jaw = new GameObject("Jaw").transform;
            b.Jaw.SetParent(b.Head, false);
            b.Jaw.localPosition = new Vector3(0f, -0.12f * hs, 0.1f * hs);
            Gfx.Prim(PrimitiveType.Sphere, bellyM, b.Jaw, new Vector3(0f, -0.05f * hs, 0.45f * hs), new Vector3(hs * 0.65f, hs * 0.25f, hs * 1.05f));
            for (int t = -2; t <= 2; t++)     // teeth
            {
                var tooth = Gfx.MeshObj("Tooth", horn, Gfx.Solid(new Color(0.95f, 0.92f, 0.85f), 0.5f), b.Jaw);
                tooth.transform.localPosition = new Vector3(t * 0.1f * hs, 0.02f * hs, 0.75f * hs);
                tooth.transform.localScale = new Vector3(0.05f * hs, 0.14f * hs, 0.05f * hs);
            }
            Gfx.Prim(PrimitiveType.Sphere, b.Eye, b.Head, new Vector3(-0.28f * hs, 0.2f * hs, 0.55f * hs), Vector3.one * 0.13f * hs);
            Gfx.Prim(PrimitiveType.Sphere, b.Eye, b.Head, new Vector3(0.28f * hs, 0.2f * hs, 0.55f * hs), Vector3.one * 0.13f * hs);
            for (int t = -1; t <= 1; t += 2)
            {
                var h = Gfx.MeshObj("Horn", horn, acc, b.Head);
                h.transform.localPosition = new Vector3(t * 0.22f * hs, 0.28f * hs, 0.1f * hs);
                h.transform.localRotation = Quaternion.Euler(-60f, 0f, -t * 15f);
                h.transform.localScale = new Vector3(0.08f * hs, 0.5f * hs, 0.08f * hs);
            }
            // legs
            for (int p = 0; p < legPairs; p++)
            {
                int at = Mathf.Clamp(p == 0 ? 1 : Mathf.RoundToInt(segments * 0.4f), 0, segments - 1);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var leg = new GameObject("Leg").transform;
                    leg.SetParent(b.Segs[at], false);
                    leg.localPosition = new Vector3(sd * size * 0.45f, -size * 0.1f, 0f);
                    Gfx.Prim(PrimitiveType.Capsule, skinM, leg, new Vector3(sd * size * 0.15f, -size * 0.35f, 0f), new Vector3(size * 0.25f, size * 0.4f, size * 0.25f));
                    Gfx.Prim(PrimitiveType.Sphere, bellyM, leg, new Vector3(sd * size * 0.2f, -size * 0.75f, size * 0.12f), new Vector3(size * 0.3f, size * 0.12f, size * 0.42f));
                    b.Legs.Add(leg);
                }
            }
            if (wings)
            {
                var memb = Gfx.Fade(new Color(accent.r, accent.g, accent.b, 0.85f));
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var wg = new GameObject("Wing").transform;
                    wg.SetParent(b.Segs[Mathf.Min(1, segments - 1)], false);
                    wg.localPosition = new Vector3(sd * size * 0.3f, size * 0.25f, 0f);
                    var q = Gfx.Prim(PrimitiveType.Quad, memb, wg, new Vector3(sd * size * 1.6f, 0f, -size * 0.3f), new Vector3(size * 3.2f, size * 1.6f, 1f));
                    q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var q2 = Gfx.Prim(PrimitiveType.Quad, memb, wg, new Vector3(sd * size * 1.6f, 0f, -size * 0.3f), new Vector3(size * 3.2f, size * 1.6f, 1f));
                    q2.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    Gfx.Prim(PrimitiveType.Capsule, skinM, wg, new Vector3(sd * size * 1.6f, 0f, size * 0.4f), new Vector3(size * 0.12f, size * 1.6f, size * 0.12f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    b.Wings.Add(wg);
                }
            }
            b.Length = segments * b.seg;
            return b;
        }

        /// Animate: the spine follows the head in a travelling S-wave; legs step; jaw opens; wings flap.
        public void Animate(float t, float gait, float jawOpen, float sway = 1f)
        {
            Head.localPosition = Vector3.zero;
            Head.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * gait * 0.7f) * 8f * sway, 0f);
            for (int i = 0; i < Segs.Count; i++)
            {
                float z = -(i + 0.6f) * seg;
                float x = Mathf.Sin(t * gait - i * 0.55f) * Size * 0.18f * sway * (i / (float)Segs.Count + 0.2f);
                float y = Mathf.Sin(t * gait * 2f - i * 0.4f) * Size * 0.03f;
                Segs[i].localPosition = new Vector3(x, y, z);
                float xn = Mathf.Sin(t * gait - (i + 1) * 0.55f) * Size * 0.18f * sway * ((i + 1) / (float)Segs.Count + 0.2f);
                Segs[i].localRotation = Quaternion.LookRotation(new Vector3(x - xn, 0f, seg));
            }
            for (int l = 0; l < Legs.Count; l++)
                Legs[l].localRotation = Quaternion.Euler(Mathf.Sin(t * gait * 2f + l * Mathf.PI * 0.5f + (l % 2) * Mathf.PI) * 35f, 0f, 0f);
            Jaw.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 35f, jawOpen), 0f, 0f);
            for (int w = 0; w < Wings.Count; w++)
                Wings[w].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 40f * (w == 0 ? 1f : -1f));
        }
    }

    /// The reptile ecosystem: active threats placed along the rides and in flight. Every one is a real target
    /// (red when aimed at), has a weak point, telegraphs its attack, and can hurt you.
    ///   STALKER ... burrows under the sand towards the track, bursts out and leaps across: jump it or shoot it
    ///   FANG ...... armoured charger: blocks one side of the track. Head armour is SHIELDED (amber); shoot the glowing back crystal
    ///   RAPTOR .... flying reptile: escorts you, charges up and spits energy orbs. Dodge them, shoot them down, or shoot it
    ///   TITAN ..... a gigantic reptile carrying ruins on its back, striding across the landscape; the ground shakes.
    ///               Shoot the crystal on its back for a rare pod
    ///   RAZOR ..... clings to the canyon side and sweeps its spiked tail across the deck: jump the sweep
    ///   BASILISK .. crystal reptile on a rock: aims a beam at one side of the track (red line), then fires. Change sides.
    ///               Its crystals are only open while it recharges
    public class Creatures : MonoBehaviour
    {
        public enum Kind { Stalker, Fang, Raptor, Titan, Razor, Basilisk }
        public static Creatures I;
        Rider rider; bool desert;
        readonly List<C> list = new List<C>();
        readonly List<Shot> shots = new List<Shot>();

        class C
        {
            public Kind K; public ReptileBody B; public Transform T; public int Track; public float S; public int Side;
            public float Hp, Timer, Phase; public bool Dead, Triggered, Done; public Target Tg, Tg2; public Vector3 A, Bp; public Transform Aux; public LineRenderer Line;
        }
        class Shot { public Transform T; public Vector3 V; public float Life; public Target Tg; }

        public static Creatures Create(Rider r, bool desert)
        {
            var c = new GameObject("Creatures").AddComponent<Creatures>();
            c.rider = r; c.desert = desert; I = c;
            return c;
        }

        /// World 3: frost reptiles of the Aurora Spires.
        public static bool Ice, Sky, Ocean, Inferno, Dream, Moon;
        /// World 4: called when a creature is beaten (sky dragons drop gear).
        public static System.Action<Vector3, Kind> OnKilled;
        Color Skin(Kind k) => Inferno
            ? (k == Kind.Raptor ? new Color(0.9f, 0.3f, 0.1f) : k == Kind.Titan ? new Color(0.25f, 0.2f, 0.2f) : k == Kind.Basilisk ? new Color(0.5f, 0.75f, 0.95f) : k == Kind.Fang ? new Color(0.3f, 0.15f, 0.1f) : new Color(0.6f, 0.45f, 0.2f))
            : Dream ? (k == Kind.Raptor ? new Color(0.95f, 0.6f, 0.9f) : k == Kind.Titan ? new Color(0.7f, 0.75f, 0.9f) : k == Kind.Basilisk ? new Color(0.6f, 0.95f, 0.95f) : new Color(0.55f, 0.5f, 0.85f))
            : Moon ? (k == Kind.Raptor ? new Color(0.8f, 0.85f, 0.95f) : k == Kind.Titan ? new Color(0.6f, 0.65f, 0.8f) : k == Kind.Basilisk ? new Color(0.35f, 0.4f, 0.7f) : new Color(0.7f, 0.72f, 0.82f))
            : Ocean
            ? (k == Kind.Raptor ? new Color(0.35f, 0.6f, 0.95f) : k == Kind.Titan ? new Color(0.85f, 0.5f, 0.55f) : k == Kind.Basilisk ? new Color(0.15f, 0.25f, 0.5f) : k == Kind.Fang ? new Color(0.2f, 0.3f, 0.45f) : new Color(0.3f, 0.55f, 0.6f))
            : Sky
            ? (k == Kind.Raptor ? new Color(0.85f, 0.3f, 0.25f) : k == Kind.Fang ? new Color(0.55f, 0.6f, 0.8f) : k == Kind.Titan ? new Color(0.9f, 0.88f, 0.92f) : k == Kind.Basilisk ? new Color(0.35f, 0.45f, 0.85f) : new Color(0.6f, 0.62f, 0.75f))
            : Ice
            ? (k == Kind.Fang ? new Color(0.62f, 0.72f, 0.86f) : k == Kind.Raptor ? new Color(0.55f, 0.5f, 0.9f) : k == Kind.Titan ? new Color(0.72f, 0.8f, 0.9f) : k == Kind.Basilisk ? new Color(0.5f, 0.42f, 0.75f) : new Color(0.8f, 0.88f, 0.96f))
            : desert
            ? (k == Kind.Fang ? new Color(0.7f, 0.5f, 0.32f) : k == Kind.Raptor ? new Color(0.85f, 0.45f, 0.25f) : k == Kind.Titan ? new Color(0.6f, 0.48f, 0.36f) : k == Kind.Basilisk ? new Color(0.45f, 0.4f, 0.5f) : new Color(0.9f, 0.68f, 0.42f))
            : (k == Kind.Fang ? new Color(0.3f, 0.45f, 0.3f) : k == Kind.Raptor ? new Color(0.35f, 0.55f, 0.75f) : k == Kind.Titan ? new Color(0.42f, 0.5f, 0.4f) : k == Kind.Basilisk ? new Color(0.5f, 0.45f, 0.65f) : new Color(0.4f, 0.6f, 0.35f));
        Color Accent(Kind k) => Inferno ? new Color(1f, 0.55f, 0.1f) : Dream ? new Color(0.5f, 1f, 0.95f) : Moon ? new Color(0.55f, 0.8f, 1f) : Ocean ? new Color(0.4f, 1f, 0.95f) : Sky ? new Color(1f, 0.8f, 0.3f) : Ice ? new Color(0.55f, 0.95f, 1f) : desert ? new Color(1f, 0.62f, 0.2f) : new Color(0.3f, 0.95f, 0.85f);
        /// For the AutoPilot: the nearest ground threat ahead (kind, side, distance) and whether a beam is aimed.
        public bool NextThreat(out Kind k, out int side, out float dist)
        {
            k = Kind.Stalker; side = 0; dist = 999f;
            foreach (var c in list)
            {
                if (c.Dead || c.Track != rider.TrackIndex || c.K == Kind.Raptor || c.K == Kind.Titan) continue;
                float a = (c.K == Kind.Basilisk ? (c.Phase == 1f ? c.A.x : 999f) : c.S) - rider.S;
                if (a > -0.5f && a < dist) { dist = a; k = c.K; side = c.Side; }
            }
            return dist < 999f;
        }

        public static string Title(Kind k, bool desert) => Inferno
            ? new[] { "EMBER PANTHER", "ASH JACKAL", "MAGMA DRAKE", "INFERNAL GIANT", "OBSIDIAN BLADE", "FROST WYRM" }[(int)k]
            : Dream ? new[] { "MIRROR STALKER", "DREAM FOX", "PRISM RAY", "RUNE GOLEM", "VOID BUTTERFLY", "PRISM SERPENT" }[(int)k]
            : Moon ? new[] { "LUNAR SENTINEL", "ECLIPSE RAVEN", "AETHER DRAGON", "MOON GUARDIAN", "STAR BLADE", "ORBIT SERPENT" }[(int)k]
            : Ocean
            ? new[] { "REEF STALKER", "ABYSS FANG", "CRYSTAL RAY", "CORAL GUARDIAN", "KRAKEN ARM", "DEEP SERPENT" }[(int)k]
            : Sky
            ? new[] { "STORM HOUND", "GALE FANG", "SKY DRAGON", "CLOUD TITAN", "THUNDERBACK", "PRISM WYRM" }[(int)k]
            : Ice
            ? new[] { "FROST STALKER", "ICEFANG", "AURORA DRAKE", "GLACIER TITAN", "SHARDBACK", "STARFROST BASILISK" }[(int)k]
            : desert
            ? new[] { "DUNE STALKER", "SANDFANG", "SKY RAPTOR", "TITANBACK", "RAZORBACK", "CRYSTAL BASILISK" }[(int)k]
            : new[] { "MOSS STALKER", "THORNJAW", "GALE DRAKE", "GROVE TITAN", "BRAMBLESCALE", "PRISM BASILISK" }[(int)k];

        /// Place a creature encounter at track s (Raptor: escort that starts at s; Titan: s is where it crosses near).
        public void Spawn(Kind k, int track, float s, int side = 1)
        {
            var path = rider.Tracks[track];
            if (s > path.Length - 5f) return;
            var c = new C { K = k, Track = track, S = s, Side = side };
            c.T = new GameObject(Title(k, desert)).transform;
            c.T.SetParent(transform, false);
            path.Eval(s, out var p, out var f, out var u);
            Vector3 r = Vector3.Cross(u, f).normalized;
            Color sk = Skin(k), be = Color.Lerp(sk, Color.white, 0.35f), ac = Accent(k);
            switch (k)
            {
                case Kind.Stalker:
                    c.B = ReptileBody.Build(c.T, "Body", 1.6f, 9, sk, be, ac);
                    c.A = p + r * side * 22f + Vector3.down * 3f;          // burrowed start
                    c.Bp = p - r * side * 8f;                               // landing on the far side
                    c.T.position = c.A; c.Hp = 2f;
                    c.Aux = Trail(c.T);
                    c.Tg = Targeting.Register(c.B.Head, 1.6f, 1, Title(k, desert), dmg => Damage(c, dmg));
                    break;
                case Kind.Fang:
                    c.B = ReptileBody.Build(c.T, "Body", 2.4f, 7, sk, be, ac, 2, false, true, true);
                    c.A = p + r * side * 40f + f * 20f;
                    c.Bp = p + r * side * TrackMesh.HalfWidth * 0.5f + u * 1.2f;
                    c.T.position = c.A; c.Hp = 3f;
                    var plate = Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(new Color(0.55f, 0.5f, 0.45f), 0.6f, 0.5f), c.B.Head, new Vector3(0f, 0.6f, 0.4f), new Vector3(2.2f, 1.2f, 2.2f));
                    _ = plate;
                    c.Tg = Targeting.Register(c.B.Head, 1.8f, 0, "ARMOURED HEAD", null, () => false);           // always shielded
                    c.Tg2 = Targeting.Register(c.B.Crystals.Count > 0 ? c.B.Crystals[0] : c.B.Segs[2], 1.2f, 3, "WEAK POINT", dmg => Damage(c, dmg));
                    break;
                case Kind.Raptor:
                    c.B = ReptileBody.Build(c.T, "Body", Sky || Ocean || Inferno || Dream || Moon ? 2.6f : 1.3f, 7, sk, be, ac, 1, true, false);      // the Cloud Kingdom's dragons are twice the size
                    c.T.position = p + u * 30f + r * side * 30f; c.Hp = 3f; c.Timer = 3f;
                    c.Tg = Targeting.Register(c.B.Segs[0], Sky || Ocean || Inferno || Dream || Moon ? 3.2f : 2f, 2, Title(k, desert), dmg => Damage(c, dmg));
                    if (Sky || Ocean || Inferno || Dream || Moon)
                    {   // the sculpted flyers: sky dragon (also the magma drake and the aether dragon), crystal ray (also the prism ray)
                        var mdl = Models.Place(c.T, Ocean || Dream ? "crystal_ray" : "sky_dragon", 18f, new Vector3(0f, -3f, -2f), 0f, false, 0.6f,
                            Ocean ? new Color(0.25f, 0.3f, 0.35f) : Inferno ? new Color(0.6f, 0.2f, 0.05f) : Dream ? new Color(0.45f, 0.25f, 0.45f) : Moon ? new Color(0.3f, 0.35f, 0.5f) : (Color?)null);
                        if (mdl) { Models.HideShapes(c.T, mdl.transform); mdl.AddComponent<Sway>(); }
                    }
                    break;
                case Kind.Titan:
                    c.B = ReptileBody.Build(c.T, "Body", 9f, 10, sk, be, ac, 2, false, true, false);
                    // ruins on its back
                    var st = Gfx.Textured(Inferno ? "Tex/obsidian" : Moon ? "Tex/moonrock" : Dream ? "Tex/ice" : Ocean ? "Tex/coralstone" : Sky ? "Tex/marble" : Ice ? "Tex/frostrock" : desert ? "Tex/temple" : "Tex/mossrock", Color.white, 1f);
                    for (int i = 2; i < 6; i++)
                    {
                        Gfx.Prim(PrimitiveType.Cube, st, c.B.Segs[i], new Vector3(0f, 5f, 0f), new Vector3(4f, 3f + i % 2 * 2f, 4f));
                        if (i % 2 == 0) Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(desert ? new Color(0.15f, 0.7f, 0.7f) : new Color(0.3f, 0.6f, 0.3f), 0.7f), c.B.Segs[i], new Vector3(0f, 7.5f, 0f), Vector3.one * 3.2f);
                    }
                    var gem = new GameObject("BackCrystal");
                    gem.transform.SetParent(c.B.Segs[4], false);
                    gem.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                    gem.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(new Color(1f, 0.85f, 0.3f), 0.95f, 0f, new Color(1f, 0.7f, 0.2f) * 2f);
                    gem.transform.localPosition = new Vector3(0f, 11f, 0f); gem.transform.localScale = Vector3.one * 2.2f;
                    c.Aux = gem.transform;
                    c.A = p + r * side * 70f - f * 60f; c.Bp = p - r * side * 90f + f * 80f;   // strides diagonally across, behind the track
                    c.T.position = c.A; c.Hp = 3f;
                    c.Tg = Targeting.Register(gem.transform, 2.5f, 2, "TITAN CRYSTAL", dmg => Damage(c, dmg));
                    break;
                case Kind.Razor:
                    c.B = ReptileBody.Build(c.T, "Body", 2f, 12, sk, be, ac, 2, false, true);
                    c.T.position = p + r * side * (TrackMesh.HalfWidth + 6f) + u * 2f;
                    c.T.rotation = Quaternion.LookRotation(-r * side, u);
                    c.Hp = 3f;
                    c.Tg = Targeting.Register(c.B.Head, 1.8f, 1, Title(k, desert), dmg => Damage(c, dmg));
                    break;
                case Kind.Basilisk:
                    c.B = ReptileBody.Build(c.T, "Body", 2.2f, 8, sk, be, ac, 2, false, false, true);
                    var rockM = Gfx.Textured(Inferno ? "Tex/obsidian" : Moon ? "Tex/moonrock" : Dream ? "Tex/ice" : Ocean ? "Tex/coralstone" : Sky ? "Tex/marble" : Ice ? "Tex/frostrock" : desert ? "Tex/sandstone" : "Tex/mossrock", Color.white, 1f);
                    var rock = Gfx.Prim(PrimitiveType.Cube, rockM, transform, Vector3.zero, new Vector3(9f, 16f, 9f));
                    rock.transform.position = p + r * side * 16f + f * 40f - u * 5f;
                    c.T.position = rock.transform.position + Vector3.up * 9.2f;
                    c.Hp = 3f; c.Timer = 2f;
                    c.Line = new GameObject("BasiliskAim").AddComponent<LineRenderer>();
                    c.Line.positionCount = 2; c.Line.widthMultiplier = 0.15f; c.Line.sharedMaterial = Gfx.Glow(new Color(1f, 0.15f, 0.1f)); c.Line.enabled = false;
                    var cr = c.B.Crystals.Count > 0 ? c.B.Crystals[0] : c.B.Head;
                    c.Tg = Targeting.Register(cr, 1.6f, 3, "CRYSTAL CORE", dmg => Damage(c, dmg), () => c.Phase == 0f);   // open only while recharging
                    Targeting.AddOccluder(rock.transform, 4f);
                    break;
            }
            list.Add(c);
        }

        Transform Trail(Transform parent)
        {
            var go = new GameObject("SandRipple");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.2f; main.startSpeed = 2f; main.startSize = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            main.startColor = desert ? new Color(1f, 0.8f, 0.5f, 0.7f) : new Color(0.5f, 0.4f, 0.3f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 120;
            var em = ps.emission; em.rateOverTime = 40f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            return go.transform;
        }

        void Damage(C c, float dmg)
        {
            if (c.Dead) return;
            c.Hp -= dmg;
            Sfx.PlayAt(Sfx.Clip("sfx_hiss"), c.T.position, 1f);
            if (c.Hp > 0f) return;
            c.Dead = true;
            Targeting.Killed(c.Tg); Targeting.Killed(c.Tg2);
            Sfx.PlayAt(Sfx.Clip("sfx_roar"), c.T.position, 1f);
            Targeting.Impact(c.T.position);
            Hud.Pearls += c.K == Kind.Titan ? 40 : 15;
            Stage.ReptilesBeaten++;
            OnKilled?.Invoke(c.T.position, c.K);
            Hud.Toast($"{Title(c.K, desert)} DOWN!  +{(c.K == Kind.Titan ? 40 : 15)}", 1.4f);
            if (c.K == Kind.Titan && Pods.I != null)
            {
                var path = rider.Tracks[c.Track];
                float s = Mathf.Min(rider.S + 70f, path.Length - 10f);
                if (rider.TrackIndex == c.Track) Pods.I.OnTrack(path, s, 0f, 2.6f, Pods.Kind.Ancient);
                c.Aux.gameObject.SetActive(false);
                c.Dead = false; c.Hp = 999f; c.Done = true;    // the titan keeps walking, its crystal is gone
            }
            else c.T.gameObject.SetActive(false);
        }

        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            foreach (var c in list)
            {
                if (c.Dead) continue;
                bool same = rider.TrackIndex == c.Track && rider.State == Rider.Mode.Track && !rider.OnBranch;
                float ahead = same ? c.S - rider.S : (rider.TrackIndex > c.Track ? -999f : 999f);
                var path = rider.Tracks[c.Track];
                switch (c.K)
                {
                    case Kind.Stalker:
                    {
                        // tunnels in from the side, then leaps across the deck when you're ~12 m away
                        float k = Mathf.Clamp01(1f - (ahead - 14f) / 46f);
                        if (ahead > 60f || ahead < -30f) { c.B.Root.gameObject.SetActive(false); c.Aux.gameObject.SetActive(false); break; }
                        c.Aux.gameObject.SetActive(k < 1f);
                        path.Eval(c.S, out var p, out var f, out var u);
                        if (k < 1f)
                        {
                            c.B.Root.gameObject.SetActive(false);
                            Vector3 under = Vector3.Lerp(c.A, p + Vector3.Cross(u, f).normalized * c.Side * 5f - u * 1.5f, k);
                            c.T.position = under;
                            if (!c.Triggered && k > 0.2f) { c.Triggered = true; Sfx.PlayAt(Sfx.Clip("sfx_hiss"), under, 1f); }
                        }
                        else
                        {
                            c.B.Root.gameObject.SetActive(true);
                            if (c.Timer == 0f) { Sfx.PlayAt(Sfx.Clip("sfx_burst"), c.T.position, 1f); Sfx.PlayAt(Sfx.Clip("sfx_roar"), c.T.position, 0.7f); Targeting.Impact(c.T.position); }
                            c.Timer += dt;
                            float j = Mathf.Clamp01(c.Timer / 1.1f);
                            Vector3 from = p + Vector3.Cross(u, f).normalized * c.Side * 5f, to = c.Bp;
                            c.T.position = Vector3.Lerp(from, to, j) + u * Mathf.Sin(j * Mathf.PI) * 2.8f;
                            c.T.rotation = Quaternion.LookRotation(to - from, u);
                            // collision while it is over the deck
                            if (j > 0.3f && j < 0.75f && same && Mathf.Abs(ahead) < 2.2f && rider.JumpH < 1f && !c.Done) { c.Done = true; rider.Hurt("The Stalker got you!  Jump or shoot it"); }
                            if (j >= 1f) { c.Dead = true; c.T.gameObject.SetActive(false); Targeting.Killed(c.Tg); }
                        }
                        c.B.Animate(t, 6f, Mathf.PingPong(t * 3f, 1f));
                        break;
                    }
                    case Kind.Fang:
                    {
                        // charges in from the side and plants itself on one half of the deck, roaring
                        if (ahead > 90f || ahead < -10f) { c.T.gameObject.SetActive(ahead > -10f); if (ahead <= -10f) { Targeting.Killed(c.Tg); Targeting.Killed(c.Tg2); c.Dead = true; } break; }
                        c.T.gameObject.SetActive(true);
                        float k = Mathf.Clamp01(1f - (ahead - 25f) / 55f);
                        path.Eval(c.S, out var p, out var f, out var u);
                        c.T.position = Vector3.Lerp(c.A, c.Bp, Mathf.SmoothStep(0f, 1f, k));
                        c.T.rotation = Quaternion.LookRotation(k < 1f ? c.Bp - c.A : -f, u);
                        if (k >= 1f && !c.Triggered) { c.Triggered = true; Sfx.PlayAt(Sfx.Clip("sfx_roar"), c.T.position, 1f); NabzInput.Rumble(0.4f, 0.3f); }
                        c.B.Animate(t, k < 1f ? 7f : 1.5f, k >= 1f ? Mathf.PingPong(t * 2f, 1f) : 0.2f);
                        if (same && ahead < 1f && ahead > -2f && !c.Done)
                        {
                            c.Done = true;
                            bool hit = c.Side < 0 ? rider.Lat < 0.3f : rider.Lat > -0.3f;
                            if (hit) rider.Hurt("Sandfang blocked that side!  Steer around or shoot its crystal");
                        }
                        break;
                    }
                    case Kind.Raptor:
                    {
                        // escorts you from s onwards (and through the following flight), then breaks off
                        bool active = (same && ahead < 20f && ahead > -260f) || (rider.TrackIndex == c.Track && rider.State == Rider.Mode.Fly && c.Triggered);
                        if (!active) { c.T.gameObject.SetActive(false); if (c.Triggered && rider.TrackIndex > c.Track) { c.Dead = true; Targeting.Killed(c.Tg); } break; }
                        c.T.gameObject.SetActive(true);
                        if (!c.Triggered) { c.Triggered = true; Sfx.PlayAt(Sfx.Clip("sfx_screech"), c.T.position, 1f); Hud.Toast($"{Title(c.K, desert)} incoming!  Aim with your LEFT hand, press X", 2.2f); }
                        Vector3 fwd = rider.State == Rider.Mode.Fly ? rider.Velocity.normalized : rider.transform.forward;
                        Vector3 goal = rider.transform.position + fwd * 26f + Vector3.up * (8f + Mathf.Sin(t * 0.8f) * 3f) + Vector3.Cross(Vector3.up, fwd) * c.Side * (10f + Mathf.Sin(t * 0.6f) * 6f);
                        c.T.position = Vector3.Lerp(c.T.position, goal, dt * 1.6f);
                        c.T.rotation = Quaternion.Slerp(c.T.rotation, Quaternion.LookRotation(rider.Head.position - c.T.position), dt * 3f);
                        c.Timer -= dt;
                        if (c.Timer < 0.9f && c.Timer > 0f) c.B.Eye.SetColor("_EmissionColor", new Color(1f, 0.3f, 0.1f) * 5f);   // charging: eyes flare
                        if (c.Timer <= 0f) { c.Timer = Random.Range(2.6f, 3.8f); Fire(c.B.Head.position, rider.BodyCentre + rider.Velocity * 0.7f); c.B.Eye.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.1f) * 2f); }
                        if (c.Timer > 2.4f && c.Timer < 2.5f) Sfx.PlayAt(Sfx.Clip("sfx_charge"), c.T.position, 0.6f);
                        c.B.Animate(t, 5f, c.Timer < 0.9f ? 1f : 0.1f, 0.4f);
                        break;
                    }
                    case Kind.Titan:
                    {
                        if (ahead > 260f || ahead < -200f) { c.T.gameObject.SetActive(false); break; }
                        c.T.gameObject.SetActive(true);
                        float k = Mathf.Clamp01((160f - ahead) / 360f);
                        Vector3 pos = Vector3.Lerp(c.A, c.Bp, k);
                        c.T.position = new Vector3(pos.x, 0f, pos.z) + Vector3.up * 7f;
                        c.T.rotation = Quaternion.LookRotation(new Vector3(c.Bp.x - c.A.x, 0f, c.Bp.z - c.A.z));
                        c.B.Animate(t, 1.1f, Mathf.PingPong(t * 0.4f, 1f) * 0.5f, 0.3f);
                        c.Timer -= dt;
                        if (c.Timer <= 0f) { c.Timer = 1.4f; Sfx.PlayAt(Sfx.Clip("sfx_stomp"), c.T.position, 1f); float near = Vector3.Distance(c.T.position, rider.transform.position); if (near < 140f) NabzInput.Rumble(0.4f * (1f - near / 140f) + 0.1f, 0.18f); }
                        if (!c.Triggered && ahead < 160f) { c.Triggered = true; Sfx.PlayAt(Sfx.Clip("sfx_roar"), c.T.position, 1f); Hud.Toast($"{Title(c.K, desert)}!  Shoot the gold crystal on its back for a rare pod", 2.5f); }
                        break;
                    }
                    case Kind.Razor:
                    {
                        // sweeps its tail across the deck every 2.6 s; the sweep is low: JUMP
                        if (ahead > 80f || ahead < -20f) { c.T.gameObject.SetActive(ahead > -20f); break; }
                        c.T.gameObject.SetActive(true);
                        c.Phase = Mathf.Repeat(t, 2.6f);
                        float sweep = c.Phase < 0.9f ? Mathf.Sin(c.Phase / 0.9f * Mathf.PI) : 0f;
                        c.B.Animate(t, 2f, sweep, 1f + sweep * 4f);
                        if (c.Phase < 0.05f && ahead < 60f) Sfx.PlayAt(Sfx.Clip("sfx_hiss"), c.T.position, 0.8f);
                        if (same && Mathf.Abs(ahead) < 1.5f && !c.Done) { c.Done = true; if (sweep > 0.35f && rider.JumpH < 0.85f) rider.Hurt("Tail sweep!  Jump when it swings"); }
                        if (ahead > 3f) c.Done = false;
                        break;
                    }
                    case Kind.Basilisk:
                    {
                        if (ahead > 120f || ahead < -40f) { c.T.gameObject.SetActive(ahead > -40f); c.Line.enabled = false; break; }
                        c.T.gameObject.SetActive(true);
                        c.T.rotation = Quaternion.Slerp(c.T.rotation, Quaternion.LookRotation(rider.transform.position - c.T.position), dt * 2f);
                        c.Timer -= dt;
                        Vector3 eye = c.B.Head.position;
                        if (c.Phase == 0f && c.Timer <= 0f && ahead < 100f && same)
                        {   // start aiming at one side of the deck ~35 m ahead of you
                            c.Phase = 1f; c.Timer = 1.4f; c.Side = rider.Lat > 0f ? 1 : -1;
                            float s = Mathf.Min(rider.S + rider.Speed * 1.4f, path.Length - 2f);
                            path.Eval(s, out var p, out var f, out var u);
                            c.Bp = p + Vector3.Cross(u, f).normalized * c.Side * TrackMesh.HalfWidth * 0.5f;
                            c.A = new Vector3(s, 0f, 0f);
                            Sfx.PlayAt(Sfx.Clip("sfx_charge"), c.T.position, 1f);
                        }
                        if (c.Phase == 1f)
                        {
                            c.Line.enabled = true; c.Line.widthMultiplier = 0.05f + (1.4f - c.Timer) * 0.1f;
                            c.Line.SetPosition(0, eye); c.Line.SetPosition(1, c.Bp);
                            if (c.Timer <= 0f)
                            {
                                c.Phase = 2f; c.Timer = 0.35f; c.Line.widthMultiplier = 0.9f;
                                Sfx.PlayAt(Sfx.Clip("sfx_blast"), c.Bp, 1f); Targeting.Impact(c.Bp);
                                bool sameSide = c.Side > 0 ? rider.Lat > -0.3f : rider.Lat < 0.3f;
                                if (same && Mathf.Abs(rider.S - c.A.x) < 6f && sameSide) rider.Hurt("Beam!  Switch sides when you see the red line");
                            }
                        }
                        else if (c.Phase == 2f && c.Timer <= 0f) { c.Phase = 0f; c.Timer = 2.4f; c.Line.enabled = false; }
                        c.B.Animate(t, 0.8f, c.Phase == 1f ? 1f : 0.1f, 0.3f);
                        break;
                    }
                }
            }
            // energy orbs in flight
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.Life += dt;
                s.T.position += s.V * dt;
                bool gone = s.Life > 4f || !s.Tg.Alive;
                if (!gone && (s.T.position - rider.BodyCentre).sqrMagnitude < 1.4f * 1.4f) { gone = true; rider.Hurt("Energy orb!  Dodge or shoot them down"); }
                if (gone) { Targeting.Unregister(s.Tg); Destroy(s.T.gameObject); shots.RemoveAt(i); }
            }
        }

        public void Fire(Vector3 from, Vector3 at, float speed = 26f, Color? col = null)
        {
            var g = new GameObject("EnergyOrb").transform;
            g.SetParent(transform, false);
            g.position = from;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(col ?? new Color(1f, 0.35f, 0.15f)), g, Vector3.zero, Vector3.one * 0.8f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Fade(new Color(1f, 0.6f, 0.2f, 0.4f)), g, Vector3.zero, Vector3.one * 1.5f);
            var tr = g.gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.3f; tr.widthMultiplier = 0.5f; tr.sharedMaterial = Gfx.Glow(col ?? new Color(1f, 0.45f, 0.15f));
            var sh = new Shot { T = g, V = (at - from).normalized * speed };
            sh.Tg = Targeting.Register(g, 0.9f, 4, "ORB", d => { Targeting.Impact(g.position); Targeting.Killed(sh.Tg); Hud.Pearls += 2; });
            shots.Add(sh);
            Sfx.PlayAt(Sfx.Clip("sfx_blast"), from, 0.6f);
        }

        public void ResetAll()
        {
            foreach (var s in shots) { Targeting.Unregister(s.Tg); if (s.T) Destroy(s.T.gameObject); }
            shots.Clear();
        }
    }
}

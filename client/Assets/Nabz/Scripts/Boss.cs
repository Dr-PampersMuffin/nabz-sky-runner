using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// THORNBACK, the guardian at the end of World 1. A huge armoured sky beast hovering in the middle of the ring
    /// arena while you race around it. Three phases:
    ///   1  Thorn Cores float over the track: JUMP through them.
    ///   2  Cores circle Thornback: point your LEFT hand (or look) at one and press X to strike it.
    ///   3  Both, while Thornback slams thorn rows onto the track: jump them.
    /// Break all the cores in a phase and Thornback loses a shell plate. After phase 3 it falls into the clouds,
    /// the World 2 portal opens on the track, and running through it clears the world.
    public class Boss : MonoBehaviour
    {
        public static Boss I;
        public enum Kind { Thornback, Sandcoil }
        public Kind kind;
        public string Title => kind == Kind.Thornback ? "THORNBACK" : "SANDCOIL";
        readonly List<Transform> segs = new List<Transform>();
        public int Phase { get; private set; }          // 0 = waiting, 1..3, 4 = defeated
        public bool Defeated => Phase >= 4;
        public System.Action OnDefeated;
        /// Remembered across restarts and sessions once you beat him.
        public static bool BeatenKind(Kind k) => PlayerPrefs.GetInt(Key(k), 0) == 1;
        static string Key(Kind k) => k == Kind.Thornback ? "nabz_thornback_beaten" : "nabz_sandcoil_beaten";
        public bool Beaten { get => BeatenKind(kind); set { PlayerPrefs.SetInt(Key(kind), value ? 1 : 0); PlayerPrefs.Save(); } }

        Rider rider; TrackPath arena; int arenaIndex;
        Transform beast, portal, marker;
        readonly List<Transform> plates = new List<Transform>();
        class Core { public Transform T; public bool Orbit, Dead; public float S, Ang; }
        readonly List<Core> cores = new List<Core>();
        class Spike { public Transform T; public float S, Life; public bool Hit; }
        readonly List<Spike> spikes = new List<Spike>();
        float slamCool = 4f, hurt, fall, bob;
        bool toldPortal = true;
        Core locked;
        LineRenderer beam; float beamT;
        Material eyeMat;

        // ---- life bars: Thornback's health (top) and Nabz's 3 hearts (below), floating in view during the fight
        Transform ui, hpFill, hpTrail; TextMesh hpLabel; readonly List<Renderer> hearts = new List<Renderer>();
        public int Hearts { get; private set; } = 3;
        int coresThisPhase; float hpShown = 1f;
        Material heartOn, heartOff;

        void BuildBars()
        {
            ui = new GameObject("BossBars").transform;
            ui.SetParent(rider.transform, false);
            ui.localPosition = new Vector3(0f, 2.35f, 3.4f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.03f, 0.06f, 0.15f)), ui, new Vector3(0f, 0f, 0.02f), new Vector3(1.86f, 0.15f, 0.01f));
            hpTrail = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.4f)), ui, Vector3.zero, new Vector3(1.8f, 0.1f, 0.01f)).transform;
            hpFill = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.28f, 0.22f)), ui, new Vector3(0f, 0f, -0.005f), new Vector3(1.8f, 0.1f, 0.01f)).transform;
            for (int i = 1; i < 3; i++)                      // phase dividers
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.03f, 0.06f, 0.15f)), ui, new Vector3(-0.9f + 1.8f * i / 3f, 0f, -0.01f), new Vector3(0.015f, 0.12f, 0.01f));
            hpLabel = Stage.Text(ui, new Vector3(0f, 0.15f, 0f), 0.011f, Color.white);
            heartOn = Gfx.Glow(new Color(1f, 0.35f, 0.5f)); heartOff = Gfx.Glow(new Color(0.2f, 0.22f, 0.3f));
            var nm = Stage.Text(ui, new Vector3(-0.42f, -0.2f, 0f), 0.009f, new Color(0.8f, 0.95f, 1f));
            nm.text = "NABZ";
            for (int i = 0; i < 3; i++)
            {
                var h = Gfx.Prim(PrimitiveType.Sphere, heartOn, ui, new Vector3(-0.22f + i * 0.16f, -0.2f, 0f), new Vector3(0.11f, 0.11f, 0.03f));
                hearts.Add(h.GetComponent<Renderer>());
            }
            ui.gameObject.SetActive(false);
        }

        void UpdateBars(bool show)
        {
            if (ui.gameObject.activeSelf != show) ui.gameObject.SetActive(show);
            if (!show) return;
            int total = cores.Count; int dead = 0; foreach (var c in cores) if (c.Dead) dead++;
            float inPhase = total > 0 ? 1f - dead / (float)total : 1f;
            float hp = Defeated ? 0f : Mathf.Clamp01(((3 - Phase) + inPhase) / 3f);
            hpFill.localScale = new Vector3(1.8f * hp, 0.1f, 0.01f);
            hpFill.localPosition = new Vector3(-0.9f + 0.9f * hp, 0f, -0.005f);
            hpShown = Mathf.MoveTowards(hpShown, hp, Time.deltaTime * 0.25f);   // gold trail shows the damage you just did
            hpTrail.localScale = new Vector3(1.8f * hpShown, 0.1f, 0.01f);
            hpTrail.localPosition = new Vector3(-0.9f + 0.9f * hpShown, 0f, 0f);
            hpLabel.text = Defeated ? $"{Title}  DEFEATED" : $"{Title}   {Mathf.CeilToInt(hp * 100f)}%";
            for (int i = 0; i < hearts.Count; i++) hearts[i].sharedMaterial = i < Hearts ? heartOn : heartOff;
        }

        void LoseHeart()
        {
            Hearts--;
            if (Hearts > 0) { Hud.Toast($"Ouch!  {Hearts} heart{(Hearts == 1 ? "" : "s")} left.  JUMP the thorns!", 2f); return; }
            Hud.Toast($"{Title} wins this round...\nTry again!", 3f);
            NabzInput.Rumble(1f, 0.6f);
            ResetBoss();                                       // fight restarts from phase 1, you stay in the arena
        }

        public static Boss Create(Rider r, int arenaIndex, Vector3 centre, Kind kind = Kind.Thornback)
        {
            var b = new GameObject(kind.ToString()).AddComponent<Boss>();
            I = b; b.kind = kind; b.rider = r; b.arenaIndex = arenaIndex; b.arena = r.Tracks[arenaIndex];
            b.transform.position = centre + Vector3.up * (kind == Kind.Thornback ? 16f : 4f);
            if (kind == Kind.Thornback) b.BuildBeast(); else b.BuildSandcoil();
            b.marker = Gfx.MeshObj("CoreLock", Gfx.Torus(1.6f, 0.08f, 6, 4), Gfx.Glow(Gfx.Coral), b.transform.parent).transform;
            b.marker.gameObject.SetActive(false);
            b.beam = new GameObject("StrikeBeam").AddComponent<LineRenderer>();
            b.beam.positionCount = 2; b.beam.widthMultiplier = 0.12f;
            b.beam.sharedMaterial = Gfx.Glow(Gfx.Teal); b.beam.enabled = false;
            b.BuildPortal();
            b.BuildBars();
            b.ResetBoss();
            return b;
        }

        /// Builds the beast alone (for the cloud test camera).
        public static void Preview(Vector3 pos, Kind kind = Kind.Thornback)
        {
            var b = new GameObject("BossPreview").AddComponent<Boss>();
            b.enabled = false; b.kind = kind;
            b.transform.position = pos;
            if (kind == Kind.Thornback) b.BuildBeast(); else { b.BuildSandcoil(); b.CoilUpdate(3f); }
        }

        // ---------------------------------------------------------------- look
        void BuildBeast()
        {
            beast = new GameObject("Beast").transform;
            beast.SetParent(transform, false);
            var shell = Gfx.Solid(new Color(0.14f, 0.32f, 0.34f), 0.55f, 0.3f);
            var belly = Gfx.Solid(new Color(0.85f, 0.62f, 0.4f), 0.3f);
            var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.25f);
            eyeMat = Gfx.Solid(Gfx.Coral, 0.9f, 0f, Gfx.Coral * 2f);
            Gfx.Prim(PrimitiveType.Sphere, belly, beast, new Vector3(0f, -1.5f, 0f), new Vector3(16f, 8f, 20f));
            Gfx.Prim(PrimitiveType.Sphere, shell, beast, new Vector3(0f, 1.2f, 0f), new Vector3(18f, 10f, 22f));
            var head = Gfx.Prim(PrimitiveType.Sphere, shell, beast, new Vector3(0f, 0.5f, 11.5f), new Vector3(8f, 6f, 8f)).transform;
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(-0.28f, 0.15f, 0.42f), Vector3.one * 0.18f);
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(0.28f, 0.15f, 0.42f), Vector3.one * 0.18f);
            var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.55f, 0.55f), new Vector2(0f, 1f) }, 8);
            for (int i = -1; i <= 1; i += 2)
            {
                var h = Gfx.MeshObj("Horn", horn, gold, head);
                h.transform.localPosition = new Vector3(i * 0.3f, 0.45f, 0.1f);
                h.transform.localRotation = Quaternion.Euler(-30f, 0f, -i * 25f);
                h.transform.localScale = new Vector3(0.18f, 0.7f, 0.18f);
            }
            // three rows of shell plates with gold thorns: each phase you win breaks a row off
            for (int row = 0; row < 3; row++)
            {
                var plate = new GameObject("PlateRow" + row).transform;
                plate.SetParent(beast, false);
                for (int k = 0; k < 6; k++)
                {
                    float z = -7f + k * 2.8f;
                    float y = 5.5f - row * 1.3f;
                    float x = (row - 1) * 4.2f;
                    var t = Gfx.MeshObj("Thorn", horn, gold, plate);
                    t.transform.localPosition = new Vector3(x, y, z);
                    t.transform.localRotation = Quaternion.Euler(0f, 0f, -(row - 1) * 30f);
                    t.transform.localScale = new Vector3(1.1f, 3.2f + (k % 2) * 1.2f, 1.1f);
                }
                plates.Add(plate);
            }
            // floating rock fins
            for (int i = 0; i < 4; i++)
            {
                var fin = Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.5f, 0.32f, 0.26f), 0.15f), beast, new Vector3(i < 2 ? -12f : 12f, -2f, i % 2 == 0 ? -5f : 5f), new Vector3(2f, 5f, 6f));
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, i < 2 ? 25f : -25f);
            }
        }

        /// SANDCOIL: a great sand serpent of sandstone segments with gold bands, coiling through the arena,
        /// diving under the dunes and rising again. Three rows of gold armour bands break off, one per phase.
        void BuildSandcoil()
        {
            beast = new GameObject("Serpent").transform;
            beast.SetParent(transform, false);
            var body = Gfx.Solid(new Color(0.82f, 0.56f, 0.3f), 0.35f, 0.1f);
            var body2 = Gfx.Solid(new Color(0.7f, 0.42f, 0.24f), 0.35f, 0.1f);
            var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.25f);
            eyeMat = Gfx.Solid(new Color(0.3f, 1f, 0.9f), 0.9f, 0f, new Color(0.3f, 1f, 0.9f) * 2f);
            for (int row = 0; row < 3; row++) { var pl = new GameObject("Bands" + row).transform; pl.SetParent(beast, false); plates.Add(pl); }
            const int N = 22;
            for (int i = 0; i < N; i++)
            {
                var sg = new GameObject("Seg" + i).transform;
                sg.SetParent(beast, false);
                float sz = i == 0 ? 7f : Mathf.Lerp(6.2f, 2.2f, i / (float)N);
                Gfx.Prim(PrimitiveType.Sphere, i % 2 == 0 ? body : body2, sg, Vector3.zero, new Vector3(sz, sz * 0.9f, sz * 1.15f));
                if (i > 0 && i % 2 == 0)
                {
                    // gold band on the segment, kept under a plate row so it breaks off with that phase
                    var band = Gfx.MeshObj("Band", Gfx.Torus(sz * 0.5f, sz * 0.08f, 20, 4), gold, plates[(i / 2) % 3]);
                    band.AddComponent<Follow>().target = sg;
                }
                if (i == 0)
                {
                    Gfx.Prim(PrimitiveType.Sphere, eyeMat, sg, new Vector3(-0.3f, 0.18f, 0.4f), Vector3.one * 0.14f);
                    Gfx.Prim(PrimitiveType.Sphere, eyeMat, sg, new Vector3(0.3f, 0.18f, 0.4f), Vector3.one * 0.14f);
                    var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 8);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var h = Gfx.MeshObj("Horn", horn, gold, sg);
                        h.transform.localPosition = new Vector3(k * 0.25f, 0.4f, -0.1f);
                        h.transform.localRotation = Quaternion.Euler(-50f, 0f, -k * 20f);
                        h.transform.localScale = new Vector3(0.14f, 0.6f, 0.14f);
                    }
                    var jaw = Gfx.Prim(PrimitiveType.Cube, gold, sg, new Vector3(0f, -0.3f, 0.35f), new Vector3(0.7f, 0.08f, 0.4f));
                    _ = jaw;
                }
                segs.Add(sg);
            }
            // sand bursts where it dives in and out
            var go = new GameObject("SandBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2f; main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f); main.startSize = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startColor = new Color(1f, 0.78f, 0.5f, 0.6f); main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 35f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 30f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
        }

        void CoilUpdate(float t)
        {
            // the body follows the head along a looping, diving path around the arena centre
            for (int i = 0; i < segs.Count; i++)
            {
                float u = t * 0.45f - i * 0.11f;
                float r = 30f + Mathf.Sin(u * 1.7f) * 6f;
                var lp = new Vector3(Mathf.Cos(u) * r, 8f + Mathf.Sin(u * 2.3f) * 10f, Mathf.Sin(u) * r);
                float u2 = u + 0.05f;
                float r2 = 30f + Mathf.Sin(u2 * 1.7f) * 6f;
                var ahead = new Vector3(Mathf.Cos(u2) * r2, 8f + Mathf.Sin(u2 * 2.3f) * 10f, Mathf.Sin(u2) * r2);
                segs[i].localPosition = lp;
                segs[i].localRotation = Quaternion.LookRotation(ahead - lp);
            }
        }

        void BuildPortal()
        {
            // World 2 portal over the arena start line, hidden until Thornback falls
            arena.Eval(arena.Length - 1f, out var p, out var f, out var u);
            portal = new GameObject("World2Portal").transform;
            portal.SetParent(transform.parent, false);
            portal.SetPositionAndRotation(p + u * 3.5f, Quaternion.LookRotation(f, u));
            Gfx.MeshObj("Rim", Gfx.Torus(5.5f, 0.6f, 48, 10), Gfx.Solid(new Color(0.75f, 0.45f, 1f), 0.9f, 0.5f, new Color(0.5f, 0.25f, 1f)), portal);
            var disc = Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0.55f, 0.35f, 1f, 0.55f)), portal, Vector3.zero, new Vector3(10f, 10f, 1f));
            disc.AddComponent<Twirl>().speed = 40f;
            Gfx.MeshObj("Swirl", Gfx.Torus(3.4f, 0.25f, 40, 6), Gfx.Glow(Gfx.Teal), portal).AddComponent<Twirl>().speed = -120f;
            portal.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- flow
        public void ResetBoss()
        {
            Phase = 0; hurt = 0f; fall = 0f; slamCool = 4f; Hearts = 3; hpShown = 1f;
            foreach (var c in cores) if (c.T) Destroy(c.T.gameObject);
            cores.Clear();
            foreach (var s in spikes) if (s.T) Destroy(s.T.gameObject);
            spikes.Clear();
            marker.gameObject.SetActive(false);
            beast.localPosition = Vector3.zero; beast.localScale = Vector3.one; beast.localRotation = Quaternion.identity;
            if (Beaten)
            {
                // already beaten: Thornback stays gone and the World 2 portal stays open, so you can always proceed
                Phase = 4; fall = 6f;
                beast.gameObject.SetActive(false);
                portal.gameObject.SetActive(true);
                arena.Loops = false;
                return;
            }
            foreach (var p in plates) p.gameObject.SetActive(true);
            beast.gameObject.SetActive(true);
            portal.gameObject.SetActive(false);
            arena.Loops = true;
        }

        void StartPhase(int n)
        {
            Phase = n;
            int count = n == 1 ? 3 : n == 2 ? 4 : 5;
            for (int i = 0; i < count; i++)
            {
                bool orbit = n == 2 || (n == 3 && i % 2 == 1);
                var c = new Core { Orbit = orbit, Ang = i * 360f / count, S = (rider.S + 90f + i * arena.Length / count) % arena.Length };
                c.T = new GameObject("ThornCore").transform;
                c.T.SetParent(transform.parent, false);
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(Gfx.Coral, 0.9f, 0f, Gfx.Coral * 1.6f), c.T, Vector3.zero, Vector3.one * 1.8f);
                Gfx.MeshObj("Ring", Gfx.Torus(1.6f, 0.12f, 24, 4), Gfx.Glow(Gfx.Gold), c.T).AddComponent<Spin>().speed = 160f;
                cores.Add(c);
            }
            string how = n == 1 ? "JUMP through the glowing Thorn Cores!" : n == 2 ? "Point your LEFT hand at a core and press X!" : "Jump the thorns, strike the cores, finish it!";
            Hud.Toast($"{Title}  -  PHASE {n}\n{how}", 3.5f);
            Sfx.Play(Sfx.Land, 1f, 0.4f);
            NabzInput.Rumble(0.8f, 0.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            bool inArena = rider.TrackIndex == arenaIndex && rider.State == Rider.Mode.Track;
            if (Phase == 0 && inArena) StartPhase(1);
            if (Defeated && inArena && !toldPortal) { toldPortal = true; Hud.Toast(kind == Kind.Thornback ? "Thornback is beaten.\nRide round to the World 2 portal!" : "Sandcoil is beaten.\nRide round to the portal!", 3f); }
            if (!inArena) toldPortal = false;

            // hover, breathe, face the rider
            bob += dt;
            if (!Defeated)
            {
                if (kind == Kind.Sandcoil) CoilUpdate(bob);
                Vector3 to = rider.transform.position - transform.position; to.y = 0f;
                if (kind == Kind.Thornback && to.sqrMagnitude > 1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 1.5f);
                beast.localPosition = kind == Kind.Thornback ? new Vector3(0f, Mathf.Sin(bob * 0.8f) * 1.2f, 0f) : Vector3.zero;
                hurt = Mathf.Max(0f, hurt - dt * 2f);
                beast.localScale = Vector3.one * (1f + Mathf.Sin(bob * 1.6f) * 0.02f - hurt * 0.08f);
                eyeMat.SetColor("_EmissionColor", Gfx.Coral * (2f + hurt * 6f));
            }
            else if (fall < 6f)
            {
                fall += dt;
                beast.localPosition += Vector3.down * fall * 9f * dt;
                beast.Rotate(20f * dt, 0f, 35f * dt);
                if (fall >= 6f) beast.gameObject.SetActive(false);
            }

            UpdateBars(inArena && (Phase > 0 || Defeated) && !(PauseMenu.I != null && PauseMenu.I.Open));
            if (!inArena || Phase == 0 || Defeated) { marker.gameObject.SetActive(false); return; }

            // cores
            locked = null; float best = 45f;
            Vector3 body = rider.BodyCentre;
            int alive = 0;
            foreach (var c in cores)
            {
                if (c.Dead) continue;
                alive++;
                if (c.Orbit)
                {
                    c.Ang += dt * (Phase == 3 ? 40f : 28f);
                    float a = c.Ang * Mathf.Deg2Rad;
                    c.T.position = transform.position + new Vector3(Mathf.Cos(a) * 26f, 4f + Mathf.Sin(t * 1.5f + c.Ang) * 2f, Mathf.Sin(a) * 26f);
                    Vector3 v = c.T.position - rider.LeftHand.position;
                    bool cone = Vector3.Angle(rider.LeftHand.forward, v) < 28f || Vector3.Angle(rider.Head.forward, v) < 20f;
                    if (cone && v.magnitude < best) { best = v.magnitude; locked = c; }
                }
                else
                {
                    arena.Eval(c.S, out var p, out _, out var u);
                    c.T.position = p + u * (2.6f + Mathf.Sin(t * 3f + c.S) * 0.3f);
                    if ((c.T.position - body).sqrMagnitude < 2.2f * 2.2f) Break(c);
                }
            }
            marker.gameObject.SetActive(locked != null);
            if (locked != null)
            {
                marker.position = locked.T.position;
                marker.rotation = Quaternion.LookRotation(locked.T.position - rider.Head.position) * Quaternion.Euler(0f, 0f, t * 200f);
                if (NabzInput.Strike)
                {
                    beam.enabled = true; beamT = 0.25f;
                    beam.SetPosition(0, rider.LeftHand.position); beam.SetPosition(1, locked.T.position);
                    Break(locked);
                }
            }
            beamT -= dt; if (beamT <= 0f) beam.enabled = false;

            if (alive == 0) PhaseWon();

            // phase 3: thorn slams on the track ahead
            if (Phase == 3)
            {
                slamCool -= dt;
                if (slamCool <= 0f) { slamCool = Random.Range(2.6f, 4f); Slam(); }
            }
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var sp = spikes[i];
                sp.Life += dt;
                float rise = Mathf.Clamp01((sp.Life - 0.8f) / 0.25f);           // glow warning first, then the thorns shoot up
                sp.T.localScale = new Vector3(1f, Mathf.Max(0.05f, rise), 1f);
                float ds = Mathf.Abs(Mathf.Repeat(rider.S - sp.S + arena.Length * 0.5f, arena.Length) - arena.Length * 0.5f);
                if (!sp.Hit && rise > 0.5f && ds < 1.6f && rider.JumpH < 0.9f)
                {
                    sp.Hit = true;
                    int lost = Mathf.Min(Hud.Pearls, 5); Hud.Pearls -= lost;
                    rider.Speed *= 0.6f;
                    NabzInput.Rumble(1f, 0.3f); Sfx.Play(Sfx.Land, 1f, 0.7f);
                    LoseHeart();
                    if (Phase == 0) return;
                }
                if (sp.Life > 7f) { Destroy(sp.T.gameObject); spikes.RemoveAt(i); }
            }
        }

        void Break(Core c)
        {
            c.Dead = true;
            c.T.gameObject.SetActive(false);
            hurt = 1f;
            Hud.Pearls += 10;
            Sfx.Play(Sfx.Pop, 1f, 0.9f); Sfx.Play(Sfx.Bell, 0.6f, 1.6f);
            NabzInput.Rumble(0.9f, 0.15f);
            rider.SpeedKick(4f, 0.1f);
        }

        void PhaseWon()
        {
            foreach (var c in cores) if (c.T) Destroy(c.T.gameObject);
            cores.Clear();
            plates[Mathf.Clamp(Phase - 1, 0, plates.Count - 1)].gameObject.SetActive(false);
            hurt = 1f;
            NabzInput.Rumble(1f, 0.6f);
            Sfx.Play(Sfx.Land, 1f, 0.35f); Sfx.Play(Sfx.Bell, 1f, 0.7f);
            if (Phase < 3) { Hud.Toast(kind == Kind.Thornback ? "A shell plate breaks off!" : "A gold band shatters!", 2f); StartPhase(Phase + 1); return; }
            Phase = 4;
            Beaten = true;
            foreach (var s in spikes) if (s.T) Destroy(s.T.gameObject);
            spikes.Clear();
            marker.gameObject.SetActive(false);
            portal.gameObject.SetActive(true);
            arena.Loops = false;                         // next time round, the track ends in the portal
            Hud.Toast(kind == Kind.Thornback ? "THORNBACK FALLS!\nThe World 2 portal is open: ride through it!" : "SANDCOIL SINKS INTO THE DUNES!\nRide through the portal!", 4f);
            OnDefeated?.Invoke();
        }

        void Slam()
        {
            float s = (rider.S + Mathf.Max(30f, rider.Speed * 1.6f)) % arena.Length;
            arena.Eval(s, out var p, out var f, out var u);
            var row = new GameObject("ThornRow").transform;
            row.SetParent(transform.parent, false);
            row.SetPositionAndRotation(p, Quaternion.LookRotation(f, u));
            var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 6);
            var mat = Gfx.Solid(new Color(0.9f, 0.3f, 0.25f), 0.6f, 0f, new Color(0.8f, 0.15f, 0.1f));
            for (int i = -2; i <= 2; i++)
            {
                var t = Gfx.MeshObj("Thorn", horn, mat, row);
                t.transform.localPosition = new Vector3(i * 1.2f, 0f, 0f);
                t.transform.localScale = new Vector3(0.45f, 1.1f, 0.45f);
            }
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.35f, 0.2f)), row, new Vector3(0f, 0.05f, 0f), new Vector3(6f, 0.05f, 0.8f));
            spikes.Add(new Spike { T = row, S = s });
            hurt = 0.4f;
            Sfx.Play(Sfx.Land, 0.9f, 0.5f);
            NabzInput.Rumble(0.5f, 0.2f);
        }
    }

    public class Follow : MonoBehaviour { public Transform target; void LateUpdate() { if (target) transform.SetPositionAndRotation(target.position, target.rotation); } }

    public class Twirl : MonoBehaviour { public float speed = 60f; void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self); }
}

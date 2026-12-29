using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// World guardians, fought while you race the ring arena around them. They are hunters, not targets:
    /// they reposition towards you, fire back, rupture the track, sweep huge limbs across it, vanish underground and
    /// ambush you up close, guard whatever part you keep shooting, and summon flyers. Every part is a real target
    /// on the Target Confirmation System: RED = hittable now, AMBER = armoured right now.
    ///
    ///   THORNBACK (World 1): the moss-shelled sky-island beast.   SAND COLOSSUS (World 2): living sandstone war guardian.
    ///   PHASE 1 AWAKENING ... rises up; shoot the two SHOULDER CRYSTALS; dodge cannon orbs, jump the ground ruptures
    ///   PHASE 2 THE HUNT .... faster; underground ambushes; summons flyers; the CHEST CORE is armoured and only opens
    ///                         (red) for a few seconds after it fires a barrage
    ///   PHASE 3 OVERLOAD .... enraged, everything combined, limb sweeps (SLIDE under); the HEAD CORE opens only after
    ///                         a sweep. Destroy it and the guardian falls
    public class Boss : MonoBehaviour
    {
        public static Boss I;
        public enum Kind { Thornback, Colossus, Falcon, Leviathan, Abyssal, Forge, Prism, Eternal }
        /// The serpent guardians: they chase you round a circuit instead of standing in an arena.
        bool IsSerpent => kind >= Kind.Leviathan;
        public Kind kind;
        public string Title => kind == Kind.Thornback ? "THORNBACK" : kind == Kind.Falcon ? "AURORA WARDEN" : kind == Kind.Leviathan ? "TEMPEST LEVIATHAN" : kind == Kind.Abyssal ? "ETERNAL LEVIATHAN" : kind == Kind.Forge ? "FORGE LEVIATHAN" : kind == Kind.Prism ? "PRISM LEVIATHAN" : kind == Kind.Eternal ? "THE ETERNAL ONE" : "SAND COLOSSUS";
        public int Phase { get; private set; }          // 0 waiting, 1..3, 4 defeated
        public bool Defeated => Phase >= 4;
        public System.Action OnDefeated;

        public static bool BeatenKind(Kind k) => PlayerPrefs.GetInt(Key(k), 0) == 1;
        static string Key(Kind k) => k == Kind.Thornback ? "nabz_thornback_beaten" : k == Kind.Falcon ? "nabz_warden_beaten" : k == Kind.Leviathan ? "nabz_leviathan_beaten" : k == Kind.Abyssal ? "nabz_eternal_beaten" : k == Kind.Forge ? "nabz_forge_beaten" : k == Kind.Prism ? "nabz_prism_beaten" : k == Kind.Eternal ? "nabz_final_beaten" : "nabz_colossus_beaten";
        public bool Beaten { get => BeatenKind(kind); set { PlayerPrefs.SetInt(Key(kind), value ? 1 : 0); PlayerPrefs.Save(); } }

        Rider rider; TrackPath arena; int arenaIndex;
        Vector3 centre; float sinkY, arenaR = 70f;
        Transform body, portal, armL, armR, head, chestArmour;
        Vector3 armourSize;
        Material eyeMat;

        class Part { public string Name; public Transform T; public float Hp, MaxHp; public Target Tg; public int Phase; public float GuardT; public int RecentHits; public float RecentT; }
        readonly List<Part> parts = new List<Part>();
        LineRenderer stormArc; float stormT, stormOn;
        Part chest, headCore;

        enum Act { Idle, Charging, Barrage, Rupture, Sweep, Sinking, Under, Emerging, Recover }
        Act act; float actT, nextAct = 3f, coreOpenT, fall, bob, shake;
        int barrageLeft, spikesThisAct; float sweepS; Transform sweepBar; bool sweepHit, sweepLimb;
        readonly List<Spike> spikes = new List<Spike>();
        class Spike { public Transform T; public float S, Life; public bool Hit; }

        // ---- life bars
        Transform ui, hpFill, hpTrail; TextMesh hpLabel, hint; readonly List<Renderer> hearts = new List<Renderer>();
        public int Hearts { get; private set; } = 3;
        int MaxHearts => 3 + Progression.BonusHearts;
        float hpShown = 1f;
        Material heartOn, heartOff;

        public static Boss Create(Rider r, int arenaIndex, Vector3 centre, Kind kind)
        {
            var b = new GameObject(kind.ToString()).AddComponent<Boss>();
            I = b; b.kind = kind; b.rider = r; b.arenaIndex = arenaIndex; b.arena = r.Tracks[arenaIndex];
            b.centre = centre;
            Vector3 a0 = b.arena.PosAt(0f); a0.y = centre.y;
            b.arenaR = Vector3.Distance(a0, centre);
            b.transform.position = centre;
            if (kind == Kind.Thornback) b.BuildThornback(); else if (kind == Kind.Falcon) b.BuildFalcon(); else if (kind >= Kind.Leviathan) b.BuildLeviathan(); else b.BuildColossus();
            b.BuildPortal();
            b.BuildBars();
            b.ResetBoss();
            return b;
        }

        public static void Preview(Vector3 pos, Kind kind)
        {
            var b = new GameObject("BossPreview").AddComponent<Boss>();
            b.enabled = false; b.kind = kind;
            b.transform.position = pos;
            if (kind == Kind.Thornback) b.BuildThornback(); else if (kind == Kind.Falcon) b.BuildFalcon(); else if (kind >= Kind.Leviathan) b.BuildLeviathan(); else b.BuildColossus();
        }

        // ================================================================ bodies
        void BuildThornback()
        {
            body = new GameObject("ThornbackBody").transform;
            body.SetParent(transform, false);
            eyeMat = new Material(Gfx.Solid(new Color(0.3f, 1f, 0.85f), 0.9f, 0f, new Color(0.2f, 1f, 0.8f) * 2f));
            // the sculpted 3D model (original Nabz design made in our pipeline), scaled up to a 34 m beast
            var mesh = LoadMesh("Models/thornback");
            if (mesh != null)
            {
                var m = new GameObject("Model");
                m.transform.SetParent(body, false);
                m.AddComponent<MeshFilter>().sharedMesh = mesh;
                var tex = Resources.Load<Texture2D>("Models/thornback_tex");
                var mat = new Material(Gfx.Solid(Color.white, 0.35f));
                if (tex) mat.SetTexture("_BaseMap", tex);
                m.AddComponent<MeshRenderer>().sharedMaterial = mat;
                m.transform.localScale = Vector3.one * 34f;
                m.transform.localPosition = new Vector3(0f, 6f, 0f);
                m.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);
            }
            else Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(new Color(0.25f, 0.35f, 0.22f), 0.4f), body, new Vector3(0f, 6f, 0f), new Vector3(28f, 16f, 30f));
            head = new GameObject("HeadPivot").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 8f, 15f);
            AddPart("LEFT CRYSTAL", body, new Vector3(-9f, 15f, 6f), 3f, 1, 2.2f, new Color(0.3f, 1f, 0.9f));
            AddPart("RIGHT CRYSTAL", body, new Vector3(9f, 15f, 6f), 3f, 1, 2.2f, new Color(0.3f, 1f, 0.9f));
            chest = AddPart("CHEST CORE", body, new Vector3(0f, 6f, 16f), 4f, 2, 2.6f, new Color(1f, 0.55f, 0.2f));
            headCore = AddPart("HEAD CORE", head, new Vector3(0f, 3.5f, 2f), 3f, 3, 2f, new Color(1f, 0.3f, 0.3f));
            armourSize = new Vector3(7f, 6f, 2.5f);
            chestArmour = Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(new Color(0.4f, 0.45f, 0.35f), 0.4f, 0.3f), body, new Vector3(0f, 6f, 16.8f), armourSize).transform;
            armL = Limb(body, new Vector3(-13f, 8f, 8f), new Color(0.35f, 0.4f, 0.3f));
            armR = Limb(body, new Vector3(13f, 8f, 8f), new Color(0.35f, 0.4f, 0.3f));
            Targeting.AddOccluder(body, 10f);
        }

        void BuildColossus()
        {
            body = new GameObject("ColossusBody").transform;
            body.SetParent(transform, false);
            var stone = Gfx.Textured("Tex/temple", new Color(1f, 0.92f, 0.82f), 1.5f);
            var stone2 = Gfx.Textured("Tex/sandstone", new Color(0.9f, 0.75f, 0.6f), 1.5f);
            var gold = Gfx.Solid(Gfx.Gold, 0.85f, 1f, Gfx.Gold * 0.3f);
            eyeMat = new Material(Gfx.Solid(new Color(1f, 0.7f, 0.2f), 0.9f, 0f, new Color(1f, 0.6f, 0.1f) * 2.5f));
            // the sand vortex it rides on: it moves through the dunes like water
            var vortex = new GameObject("SandVortex"); vortex.transform.SetParent(body, false);
            var ps = vortex.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2f; main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f); main.startSize = new ParticleSystem.MinMaxCurve(5f, 12f);
            main.startColor = new Color(1f, 0.8f, 0.5f, 0.55f); main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 10f;
            vortex.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            Gfx.Prim(PrimitiveType.Cylinder, stone2, body, new Vector3(0f, 6f, 0f), new Vector3(16f, 7f, 12f));
            Gfx.Prim(PrimitiveType.Cylinder, gold, body, new Vector3(0f, 12.5f, 0f), new Vector3(17f, 0.8f, 13f));
            Gfx.Prim(PrimitiveType.Cube, stone, body, new Vector3(0f, 20f, 0f), new Vector3(20f, 14f, 11f));
            Gfx.Prim(PrimitiveType.Cube, stone2, body, new Vector3(0f, 28f, 0f), new Vector3(26f, 4f, 12f));
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 33f, 1f);
            Gfx.Prim(PrimitiveType.Cube, stone, head, new Vector3(0f, 2f, 0f), new Vector3(7f, 7f, 7f));
            Gfx.Prim(PrimitiveType.Cube, Gfx.Solid(new Color(0.15f, 0.1f, 0.08f), 0.2f), head, new Vector3(0f, 2.6f, 3.4f), new Vector3(6f, 1.4f, 0.4f));
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(-1.6f, 2.6f, 3.6f), Vector3.one * 1.1f);
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(1.6f, 2.6f, 3.6f), Vector3.one * 1.1f);
            var spike = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.55f, 0.6f), new Vector2(0f, 1f) }, 6);
            for (int i = -2; i <= 2; i++)
            {
                var c = Gfx.MeshObj("Crown", spike, gold, head);
                c.transform.localPosition = new Vector3(i * 1.4f, 5.6f, 0f);
                c.transform.localScale = new Vector3(0.7f, i == 0 ? 4f : 2.6f - Mathf.Abs(i) * 0.4f, 0.7f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Gfx.Prim(PrimitiveType.Sphere, stone2, body, new Vector3(s * 14f, 28f, 0f), new Vector3(9f, 7f, 9f));
                for (int k = 0; k < 4; k++)          // glowing energy conduits down the torso
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.6f, 0.2f)), body, new Vector3(s * (3f + k * 1.6f), 20f - k * 2f, 5.6f), new Vector3(0.4f, 8f, 0.2f));
            }
            AddPart("LEFT CRYSTAL", body, new Vector3(-14f, 33f, 0f), 3f, 1, 2.6f, new Color(0.3f, 0.95f, 1f));
            AddPart("RIGHT CRYSTAL", body, new Vector3(14f, 33f, 0f), 3f, 1, 2.6f, new Color(0.3f, 0.95f, 1f));
            chest = AddPart("SUN CORE", body, new Vector3(0f, 21f, 5.8f), 4f, 2, 3f, new Color(1f, 0.75f, 0.2f));
            headCore = AddPart("HEAD CORE", head, new Vector3(0f, 4.5f, 3.8f), 3f, 3, 1.8f, new Color(1f, 0.35f, 0.25f));
            armourSize = new Vector3(8f, 8f, 0.8f);
            chestArmour = Gfx.Prim(PrimitiveType.Cube, gold, body, new Vector3(0f, 21f, 6.4f), armourSize).transform;
            armL = Limb(body, new Vector3(-15f, 26f, 0f), new Color(0.85f, 0.7f, 0.5f), stone2);
            armR = Limb(body, new Vector3(15f, 26f, 0f), new Color(0.85f, 0.7f, 0.5f), stone2);
            Targeting.AddOccluder(body, 7f);
            UseModel("sand_colossus", 42f, Vector3.zero, 0f, true);
        }

        /// World 3 final boss: the AURORA WARDEN, a falcon-headed colossus of living glacier ice with wings of aurora
        /// light, standing in the frozen arena. Same weak points as the Sand Colossus, but it attacks faster.
        void BuildFalcon()
        {
            body = new GameObject("WardenBody").transform;
            body.SetParent(transform, false);
            var ice = Gfx.Solid(new Color(0.62f, 0.82f, 1f), 0.95f, 0.1f, new Color(0.15f, 0.35f, 0.7f) * 0.6f);
            var ice2 = Gfx.Textured("Tex/ice", new Color(0.75f, 0.88f, 1f), 1.5f);
            var silver = Gfx.Solid(new Color(0.88f, 0.92f, 1f), 0.95f, 1f, new Color(0.4f, 0.5f, 0.8f) * 0.3f);
            eyeMat = new Material(Gfx.Solid(new Color(0.6f, 0.95f, 1f), 0.9f, 0f, new Color(0.5f, 0.9f, 1f) * 3f));
            // frost mist swirling at its feet
            var mist = new GameObject("FrostMist"); mist.transform.SetParent(body, false);
            var ps = mist.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.5f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f); main.startSize = new ParticleSystem.MinMaxCurve(6f, 14f);
            main.startColor = new Color(0.8f, 0.9f, 1f, 0.45f); main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 36f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 11f;
            mist.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            // legs, robed lower body, chest
            for (int s = -1; s <= 1; s += 2) Gfx.Prim(PrimitiveType.Cube, ice2, body, new Vector3(s * 4f, 6f, 0f), new Vector3(5f, 12f, 6f));
            Gfx.Prim(PrimitiveType.Cylinder, ice, body, new Vector3(0f, 10f, 0f), new Vector3(15f, 4f, 10f));
            Gfx.Prim(PrimitiveType.Cube, silver, body, new Vector3(0f, 14.5f, 0f), new Vector3(16f, 1.2f, 10f));
            Gfx.Prim(PrimitiveType.Cube, ice2, body, new Vector3(0f, 21f, 0f), new Vector3(18f, 13f, 10f));
            Gfx.Prim(PrimitiveType.Cube, silver, body, new Vector3(0f, 28.5f, 0f), new Vector3(24f, 3f, 11f));
            // the falcon head: crest, eyes, hooked beak
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 33f, 1f);
            Gfx.Prim(PrimitiveType.Sphere, ice, head, new Vector3(0f, 2f, 0f), new Vector3(7f, 8f, 8f));
            var beak = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 1f) }, 8);
            var bk = Gfx.MeshObj("Beak", beak, silver, head);
            bk.transform.localPosition = new Vector3(0f, 1.2f, 3.6f); bk.transform.localRotation = Quaternion.Euler(110f, 0f, 0f); bk.transform.localScale = new Vector3(2.2f, 4.5f, 2.2f);
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(-2f, 3f, 3f), Vector3.one * 1.2f);
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(2f, 3f, 3f), Vector3.one * 1.2f);
            var spike = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 6);
            for (int i = 0; i < 5; i++)                       // swept-back crest feathers of ice
            {
                var c = Gfx.MeshObj("Crest", spike, ice, head);
                c.transform.localPosition = new Vector3((i - 2) * 1.3f, 5.5f, -1f);
                c.transform.localRotation = Quaternion.Euler(-35f, 0f, (i - 2) * 12f);
                c.transform.localScale = new Vector3(0.8f, 5f - Mathf.Abs(i - 2) * 0.9f, 0.8f);
            }
            // aurora wings: tall fans of light behind the shoulders, made of glowing feather blades
            Color[] aur = { new Color(0.3f, 1f, 0.7f), new Color(0.4f, 0.8f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.45f, 0.85f) };
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = new GameObject("Wing").transform; wing.SetParent(body, false);
                wing.localPosition = new Vector3(s * 10f, 28f, -4f); wing.localRotation = Quaternion.Euler(0f, s * -25f, 0f);
                for (int f = 0; f < 9; f++)
                {
                    float a = (20f + f * 14f) * s;
                    var fe = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(aur[f % 4] * 0.9f), wing, Vector3.zero, new Vector3(1.6f, 22f - f * 1.2f, 0.3f));
                    fe.transform.localRotation = Quaternion.Euler(0f, 0f, -a);
                    fe.transform.localPosition = Quaternion.Euler(0f, 0f, -a) * new Vector3(0f, 11f - f * 0.6f, 0f);
                }
                wing.gameObject.AddComponent<WingBeat>().side = s;
                Gfx.Prim(PrimitiveType.Sphere, ice2, body, new Vector3(s * 13f, 28f, 0f), new Vector3(8f, 7f, 8f));
                for (int k = 0; k < 4; k++)          // star-light veins down the torso
                    Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.55f, 0.9f, 1f)), body, new Vector3(s * (3f + k * 1.6f), 21f - k * 2f, 5.1f), new Vector3(0.4f, 8f, 0.2f));
            }
            AddPart("LEFT STAR", body, new Vector3(-13f, 33f, 0f), 3.5f, 1, 2.6f, new Color(0.75f, 0.5f, 1f));
            AddPart("RIGHT STAR", body, new Vector3(13f, 33f, 0f), 3.5f, 1, 2.6f, new Color(0.75f, 0.5f, 1f));
            chest = AddPart("STAR HEART", body, new Vector3(0f, 21f, 5.4f), 4.5f, 2, 3f, new Color(0.5f, 0.95f, 1f));
            headCore = AddPart("CROWN JEWEL", head, new Vector3(0f, 6f, 2.2f), 3.5f, 3, 1.8f, new Color(1f, 0.5f, 0.9f));
            armourSize = new Vector3(8f, 8f, 0.8f);
            chestArmour = Gfx.Prim(PrimitiveType.Cube, silver, body, new Vector3(0f, 21f, 5.9f), armourSize).transform;
            armL = Limb(body, new Vector3(-15f, 26f, 0f), new Color(0.7f, 0.85f, 1f), ice2);
            armR = Limb(body, new Vector3(15f, 26f, 0f), new Color(0.7f, 0.85f, 1f), ice2);
            Targeting.AddOccluder(body, 7f);
            UseModel("aurora_warden", 42f, Vector3.zero, 0f, true);
        }

        /// World 4 boss: the TEMPEST LEVIATHAN, a sky serpent of thunderclouds and storm-blue armour plates with
        /// glowing electric cores. It flees round the storm circuit ahead of you, firing back as you chase it.
        void BuildLeviathan()
        {
            body = new GameObject("LeviathanBody").transform;
            body.SetParent(transform, false);
            var plate = Gfx.Solid(new Color(0.25f, 0.32f, 0.6f), 0.8f, 0.6f, new Color(0.05f, 0.08f, 0.2f));
            var cloud = Gfx.Solid(new Color(0.55f, 0.55f, 0.7f), 0.1f, 0f, new Color(0.15f, 0.15f, 0.25f));
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f);
            eyeMat = new Material(Gfx.Solid(new Color(0.6f, 0.95f, 1f), 0.9f, 0f, new Color(0.5f, 0.9f, 1f) * 3f));
            // storm cloud trailing off it
            var storm = new GameObject("StormTrail"); storm.transform.SetParent(body, false); storm.transform.localPosition = new Vector3(0f, 14f, -20f);
            var ps = storm.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.2f; main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f); main.startSize = new ParticleSystem.MinMaxCurve(6f, 14f);
            main.startColor = new Color(0.55f, 0.55f, 0.7f, 0.5f); main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 40f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 8f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Scenery.SoftPuff();
            // the serpent: a chain of armoured segments swimming behind the head
            var segs = new List<Transform>();
            for (int i = 0; i < 12; i++)
            {
                var sg = new GameObject("Seg" + i).transform; sg.SetParent(body, false); sg.localPosition = new Vector3(0f, 16f, -6f - i * 6f);
                float r = Mathf.Lerp(9f, 3f, i / 11f);
                Gfx.Prim(PrimitiveType.Sphere, i % 2 == 0 ? plate : cloud, sg, Vector3.zero, new Vector3(r, r * 0.9f, 7f));
                var fin = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0f, 1f) }, 6);
                var f = Gfx.MeshObj("Spine", fin, gold, sg); f.transform.localPosition = new Vector3(0f, r * 0.45f, 0f); f.transform.localScale = new Vector3(0.8f, r * 0.5f, 1.5f);
                if (i % 3 == 1) Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(0.45f, 0.85f, 1f)), sg, new Vector3(0f, -r * 0.3f, r * 0.2f), Vector3.one * 1.4f);
                segs.Add(sg);
            }
            body.gameObject.AddComponent<Serpent>().segs = segs;
            head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0f, 18f, 4f);
            Gfx.Prim(PrimitiveType.Sphere, plate, head, Vector3.zero, new Vector3(10f, 8f, 14f));
            Gfx.Prim(PrimitiveType.Cube, plate, head, new Vector3(0f, -2.5f, 6f), new Vector3(7f, 2f, 8f));        // jaw
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(-3.2f, 1.5f, 5f), Vector3.one * 1.6f);
            Gfx.Prim(PrimitiveType.Sphere, eyeMat, head, new Vector3(3.2f, 1.5f, 5f), Vector3.one * 1.6f);
            var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.4f, 0.6f), new Vector2(0f, 1f) }, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                var h = Gfx.MeshObj("Horn", horn, gold, head); h.transform.localPosition = new Vector3(s * 3.5f, 4f, -2f); h.transform.localRotation = Quaternion.Euler(-40f, 0f, s * -20f); h.transform.localScale = new Vector3(1f, 7f, 1f);
            }
            AddPart(kind == Kind.Forge ? "SAMURAI HELM" : kind == Kind.Prism ? "LEFT MIRROR SCALE" : kind == Kind.Eternal ? "MOON RUNE" : kind == Kind.Abyssal ? "LEFT ABYSS FIN" : "LEFT STORM CORE", segs[2], new Vector3(-6f, 0f, 0f), 3.5f, 1, 2.4f, new Color(0.45f, 0.85f, 1f));
            AddPart(kind == Kind.Forge ? "BRONZE SHIELD" : kind == Kind.Prism ? "RIGHT MIRROR SCALE" : kind == Kind.Eternal ? "GARDEN RUNE" : kind == Kind.Abyssal ? "RIGHT ABYSS FIN" : "RIGHT STORM CORE", segs[2], new Vector3(6f, 0f, 0f), 3.5f, 1, 2.4f, new Color(0.45f, 0.85f, 1f));
            chest = AddPart(kind == Kind.Forge ? "PHARAOH MASK" : kind == Kind.Prism ? "SHATTERED HEART" : kind == Kind.Eternal ? "ETERNAL CORE" : kind == Kind.Abyssal ? "CORRUPTED CORE" : "STORM HEART", body, new Vector3(0f, 12f, 2f), 4.5f, 2, 3f, new Color(1f, 0.85f, 0.4f));
            headCore = AddPart("CROWN EYE", head, new Vector3(0f, 5f, 3f), 3.5f, 3, 1.8f, new Color(1f, 0.45f, 0.8f));
            armourSize = new Vector3(8f, 7f, 1f);
            chestArmour = Gfx.Prim(PrimitiveType.Cube, gold, body, new Vector3(0f, 12f, 3f), armourSize).transform;
            armL = new GameObject("FinL").transform; armL.SetParent(body, false); armL.localPosition = new Vector3(-8f, 15f, -4f);
            Gfx.Prim(PrimitiveType.Cube, plate, armL, new Vector3(-6f, 0f, 0f), new Vector3(12f, 0.6f, 6f));
            armR = new GameObject("FinR").transform; armR.SetParent(body, false); armR.localPosition = new Vector3(8f, 15f, -4f);
            Gfx.Prim(PrimitiveType.Cube, plate, armR, new Vector3(6f, 0f, 0f), new Vector3(12f, 0.6f, 6f));
            Targeting.AddOccluder(head, 5f);
            UseModel(kind >= Kind.Abyssal ? "eternal_leviathan" : "leviathan", kind == Kind.Eternal ? 96f : kind >= Kind.Abyssal ? 72f : 64f, new Vector3(0f, 4f, -10f), 0f, false);
            TintSerpent();
        }

        /// Each serpent form wears its realm: molten for the Forge, prism-bright for the Fractured Dimension,
        /// moonlit gold for the Eternal One.
        void TintSerpent()
        {
            Color glow = kind == Kind.Forge ? new Color(0.9f, 0.35f, 0.05f) : kind == Kind.Prism ? new Color(0.6f, 0.3f, 0.7f) : kind == Kind.Eternal ? new Color(0.6f, 0.5f, 0.25f) : Color.black;
            if (glow == Color.black) return;
            foreach (var r in body.GetComponentsInChildren<Renderer>())
            {
                if (!r.name.Contains("Mesh")) continue;
                var m = r.material; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow);
                if (m.HasProperty("_EmissionMap") && m.GetTexture("_BaseMap") != null) m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            }
        }

        /// Swap the shape-built body for the sculpted model when it is in the build (weak points and armour stay).
        void UseModel(string name, float size, Vector3 at, float yaw, bool byHeight)
        {
            var mdl = Models.Place(body, name, size, at, yaw, byHeight);
            if (mdl == null) return;
            var keep = new List<Transform> { mdl.transform };
            foreach (var p in parts) keep.Add(p.T);
            if (chestArmour) keep.Add(chestArmour);
            Models.HideShapes(body, keep.ToArray());
            if (IsSerpent) mdl.AddComponent<Sway>();
        }

        Transform Limb(Transform parent, Vector3 at, Color col, Material m = null)
        {
            var mat = m ?? Gfx.Solid(col, 0.3f);
            var sh = new GameObject("Shoulder").transform; sh.SetParent(parent, false); sh.localPosition = at;
            Gfx.Prim(PrimitiveType.Cube, mat, sh, new Vector3(0f, -8f, 0f), new Vector3(5f, 16f, 5f));
            Gfx.Prim(PrimitiveType.Cube, mat, sh, new Vector3(0f, -18f, 2f), new Vector3(7f, 6f, 9f));          // fist
            return sh;
        }

        Part AddPart(string name, Transform parent, Vector3 local, float hp, int phase, float radius, Color glow)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local;
            g.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
            g.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(glow, 0.95f, 0f, glow * 2f);
            g.transform.localScale = Vector3.one * radius * 1.5f;
            var p = new Part { Name = name, T = g.transform, Hp = hp, MaxHp = hp, Phase = phase };
            if (Application.isPlaying)
            {
                p.Tg = Targeting.Register(g.transform, radius, 3, name, d => Hit(p, d), () => PartOpen(p));
                p.Tg.Range = 130f;
            }
            parts.Add(p);
            return p;
        }

        bool PartOpen(Part p)
        {
            if (Phase != p.Phase || p.Hp <= 0f || p.GuardT > 0f) return false;
            if (p == chest || p == headCore) return coreOpenT > 0f;
            return true;
        }

        static Mesh LoadMesh(string path)
        {
            var go = Resources.Load<GameObject>(path);
            if (go == null) return null;
            var mf = go.GetComponentInChildren<MeshFilter>();
            return mf != null ? mf.sharedMesh : null;
        }
        const float ModelYaw = 0f;

        void BuildPortal()
        {
            arena.Eval(arena.Length - 1f, out var p, out var f, out var u);
            portal = new GameObject("NextWorldPortal").transform;
            portal.SetParent(transform.parent, false);
            portal.SetPositionAndRotation(p + u * 3.5f, Quaternion.LookRotation(f, u));
            Gfx.MeshObj("Rim", Gfx.Torus(5.5f, 0.6f, 48, 10), Gfx.Solid(new Color(0.75f, 0.45f, 1f), 0.9f, 0.5f, new Color(0.5f, 0.25f, 1f)), portal);
            Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0.55f, 0.35f, 1f, 0.55f)), portal, Vector3.zero, new Vector3(10f, 10f, 1f)).AddComponent<Twirl>().speed = 40f;
            Gfx.MeshObj("Swirl", Gfx.Torus(3.4f, 0.25f, 40, 6), Gfx.Glow(Gfx.Teal), portal).AddComponent<Twirl>().speed = -120f;
            // carved stone dais, gold diamond keystones and two braziers with violet flame
            var stone = Gfx.Textured(kind == Kind.Forge ? "Tex/obsidian" : kind == Kind.Prism ? "Tex/ice" : kind == Kind.Eternal ? "Tex/moonrock" : kind == Kind.Abyssal ? "Tex/coralstone" : kind == Kind.Leviathan ? "Tex/marble" : kind == Kind.Falcon ? "Tex/frostrock" : kind == Kind.Colossus ? "Tex/temple" : "Tex/mossrock", new Color(1f, 0.95f, 0.85f), 1f);
            var gold = Gfx.Solid(Gfx.Gold, 0.9f, 1f, Gfx.Gold * 0.3f);
            for (int k = 0; k < 3; k++)
            {
                var step = Gfx.Prim(PrimitiveType.Cylinder, stone, portal, new Vector3(0f, -6.3f - k * 0.5f, 0f), new Vector3(14f + k * 3f, 0.25f, 4f + k * 2f));
                step.transform.localRotation = Quaternion.identity;
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Gfx.Prim(PrimitiveType.Cube, stone, portal, new Vector3(sd * 8.5f, -4f, 0f), new Vector3(2.4f, 4.5f, 2.4f));
                Gfx.Prim(PrimitiveType.Cylinder, gold, portal, new Vector3(sd * 8.5f, -1.5f, 0f), new Vector3(2f, 0.3f, 2f));
                Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(new Color(0.8f, 0.45f, 1f)), portal, new Vector3(sd * 8.5f, -0.8f, 0f), new Vector3(1.2f, 1.6f, 1.2f));
                var gem = new GameObject("Keystone"); gem.transform.SetParent(portal, false);
                gem.AddComponent<MeshFilter>().sharedMesh = Gfx.ShardMesh();
                gem.AddComponent<MeshRenderer>().sharedMaterial = Gfx.Solid(new Color(0.85f, 0.5f, 1f), 0.95f, 0f, new Color(0.7f, 0.3f, 1f) * 1.8f);
                gem.transform.localPosition = new Vector3(sd * 5.8f, 0f, -0.4f); gem.transform.localScale = Vector3.one * 1.4f;
            }
            portal.gameObject.SetActive(false);
        }

        // ================================================================ life bars
        void BuildBars()
        {
            ui = new GameObject("BossBars").transform;
            ui.SetParent(rider.transform, false);
            ui.localPosition = new Vector3(0f, 2.35f, 3.4f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.03f, 0.06f, 0.15f)), ui, new Vector3(0f, 0f, 0.02f), new Vector3(1.86f, 0.15f, 0.01f));
            hpTrail = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.85f, 0.4f)), ui, Vector3.zero, new Vector3(1.8f, 0.1f, 0.01f)).transform;
            hpFill = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.28f, 0.22f)), ui, new Vector3(0f, 0f, -0.005f), new Vector3(1.8f, 0.1f, 0.01f)).transform;
            for (int i = 1; i < 3; i++)
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.03f, 0.06f, 0.15f)), ui, new Vector3(-0.9f + 1.8f * i / 3f, 0f, -0.01f), new Vector3(0.015f, 0.12f, 0.01f));
            hpLabel = Stage.Text(ui, new Vector3(0f, 0.15f, 0f), 0.011f, Color.white);
            hint = Stage.Text(ui, new Vector3(0.38f, -0.2f, 0f), 0.008f, new Color(1f, 0.85f, 0.4f));
            heartOn = Gfx.Glow(new Color(1f, 0.35f, 0.5f)); heartOff = Gfx.Glow(new Color(0.2f, 0.22f, 0.3f));
            var nm = Stage.Text(ui, new Vector3(-0.78f, -0.2f, 0f), 0.009f, new Color(0.8f, 0.95f, 1f));
            nm.text = "NABZ";
            for (int i = 0; i < 5; i++)
                hearts.Add(Gfx.Prim(PrimitiveType.Sphere, heartOn, ui, new Vector3(-0.6f + i * 0.12f, -0.2f, 0f), new Vector3(0.09f, 0.09f, 0.03f)).GetComponent<Renderer>());
            ui.gameObject.SetActive(false);
        }

        float Health01()
        {
            if (Defeated) return 0f;
            float total = 0f, left = 0f;
            foreach (var p in parts) { total += p.MaxHp; left += Mathf.Max(0f, p.Hp); }
            return total > 0f ? left / total : 1f;
        }

        void UpdateBars(bool show)
        {
            if (ui.gameObject.activeSelf != show) ui.gameObject.SetActive(show);
            if (!show) return;
            float hp = Health01();
            hpFill.localScale = new Vector3(1.8f * hp, 0.1f, 0.01f);
            hpFill.localPosition = new Vector3(-0.9f + 0.9f * hp, 0f, -0.005f);
            hpShown = Mathf.MoveTowards(hpShown, hp, Time.deltaTime * 0.25f);
            hpTrail.localScale = new Vector3(1.8f * hpShown, 0.1f, 0.01f);
            hpTrail.localPosition = new Vector3(-0.9f + 0.9f * hpShown, 0f, 0f);
            hpLabel.text = Defeated ? $"{Title}  DEFEATED" : $"{Title}   PHASE {Phase}   {Mathf.CeilToInt(hp * 100f)}%";
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].gameObject.SetActive(i < MaxHearts);
                hearts[i].sharedMaterial = i < Hearts ? heartOn : heartOff;
            }
            hint.text = Defeated ? "" : Phase == 1 ? "Shoot the SHOULDER CRYSTALS"
                      : Phase == 2 ? (coreOpenT > 0f ? "<color=#FF5040>CORE OPEN - SHOOT!</color>" : "Core opens after its barrage")
                      : (coreOpenT > 0f ? "<color=#FF5040>HEAD CORE OPEN!</color>" : "Slide the sweep, then the HEAD");
        }

        public void AddHeart() { if (Phase > 0 && !Defeated) Hearts = Mathf.Min(MaxHearts, Hearts + 1); }

        /// Called by Rider.Hurt while in the arena.
        public void LoseHeart(string why)
        {
            if (Phase == 0 || Defeated) return;
            Hearts--;
            if (Hearts > 0) { Hud.Toast($"{why}\n{Hearts} heart{(Hearts == 1 ? "" : "s")} left", 2f); return; }
            Hud.Toast($"{Title} wins this round...\nTry again!", 3f);
            ResetBoss();
        }

        /// For the AutoPilot: distance along the track to the next sweep (slide) and rupture (jump), 999 if none.
        public float SweepAhead => sweepBar != null ? Mathf.Repeat(sweepS - rider.S, arena.Length) : 999f;
        public float RuptureAhead { get { float d = 999f; foreach (var s in spikes) if (!s.Hit) d = Mathf.Min(d, Mathf.Repeat(s.S - rider.S, arena.Length)); return d; } }

        public bool InFight => Phase > 0 && !Defeated && rider.TrackIndex == arenaIndex;

        // ================================================================ flow
        public void ResetBoss()
        {
            if (body) { var au = body.Find("PurifiedAura"); if (au) Destroy(au.gameObject); }
            Phase = 0; fall = 0f; Hearts = MaxHearts; hpShown = 1f; act = Act.Idle; nextAct = 3f; coreOpenT = 0f; sinkY = -45f; spikesThisAct = 0;
            foreach (var s in spikes) if (s.T) Destroy(s.T.gameObject);
            spikes.Clear();
            if (sweepBar) Destroy(sweepBar.gameObject);
            foreach (var p in parts) { p.Hp = p.MaxHp; p.T.gameObject.SetActive(true); if (p.Tg != null) p.Tg.Alive = true; p.GuardT = 0f; }
            if (Creatures.I != null) Creatures.I.ResetAll();
            body.gameObject.SetActive(true);
            body.localPosition = new Vector3(0f, sinkY, 0f); body.localRotation = Quaternion.identity; body.localScale = Vector3.one;
            transform.position = centre;
            if (chestArmour) { chestArmour.gameObject.SetActive(true); chestArmour.localScale = armourSize; }
            // every restart is a fresh stage: the boss is always back to fight. Beating it once only unlocks the next world.
            portal.gameObject.SetActive(false);
            arena.Loops = true;
        }

        void StartPhase(int n)
        {
            Phase = n; act = Act.Recover; actT = 0f; nextAct = n == 1 ? 3f : 2f;
            string how = n == 1 ? "Aim with your LEFT hand: the SHOULDER CRYSTALS turn RED.  Press X!"
                       : n == 2 ? "It hunts you now!  The core only opens after its barrage."
                       : "OVERLOAD!  Slide under the sweeps, then hit the HEAD CORE!";
            Hud.Toast($"{Title}  -  PHASE {n}\n{how}", 4f);
            Sfx.Play(Sfx.Clip("sfx_roar"), 1f, n == 3 ? 0.8f : 1f);
            NabzInput.Rumble(0.9f, 0.6f);
            shake = 1f;
            if (Music.I) Music.I.Play(kind == Kind.Thornback ? "music_boss_w1" : kind == Kind.Falcon ? "music_boss_w3" : kind == Kind.Leviathan ? "music_boss_w4" : kind == Kind.Abyssal ? "music_boss_w5" : kind == Kind.Forge ? "music_boss_w6" : kind == Kind.Prism ? "music_boss_w7" : kind == Kind.Eternal ? "music_boss_w8" : "music_boss_w2");
            if (n == 2 && Creatures.I != null)
            {
                Creatures.I.Spawn(Creatures.Kind.Raptor, arenaIndex, Mathf.Repeat(rider.S + 10f, arena.Length - 12f), 1);
                Creatures.I.Spawn(Creatures.Kind.Raptor, arenaIndex, Mathf.Repeat(rider.S + 14f, arena.Length - 12f), -1);
                Hud.Toast($"{Title} summons flyers!", 2f);
            }
        }

        void Hit(Part p, float dmg)
        {
            if (!PartOpen(p)) return;
            p.Hp -= dmg;
            Sfx.PlayAt(Sfx.Clip("sfx_blast"), p.T.position, 0.8f);
            shake = Mathf.Max(shake, 0.3f);
            // devious: it guards a part you keep hammering, and answers with a shot
            p.RecentHits = Time.time - p.RecentT < 2.5f ? p.RecentHits + 1 : 1; p.RecentT = Time.time;
            if (p.RecentHits >= 3 && p.Hp > 0f && p != chest && p != headCore) { p.GuardT = 3f; p.RecentHits = 0; Hud.Toast($"{Title} guards its {p.Name}!  Hit the other one", 1.6f); BeginAct(Act.Charging); }
            if (p.Hp > 0f) return;
            p.T.gameObject.SetActive(false);
            Targeting.Killed(p.Tg);
            Sfx.Play(Sfx.Clip("sfx_roar"), 1f, 1.1f);
            Hud.Pearls += 20;
            bool phaseDone = true;
            foreach (var q in parts) if (q.Phase == Phase && q.Hp > 0f) phaseDone = false;
            if (!phaseDone) { Hud.Toast($"{p.Name} shattered!", 1.4f); return; }
            if (Phase == 2 && chestArmour) chestArmour.gameObject.SetActive(false);
            if (Phase < 3) { Hud.Toast(Phase == 1 ? "Both crystals shattered!" : "Core destroyed!  Its armour cracks...", 2f); StartPhase(Phase + 1); return; }
            Defeat();
        }

        void Defeat()
        {
            Phase = 4; Beaten = true; act = Act.Idle;
            foreach (var s in spikes) if (s.T) Destroy(s.T.gameObject);
            spikes.Clear();
            if (sweepBar) Destroy(sweepBar.gameObject);
            if (Creatures.I != null) Creatures.I.ResetAll();
            portal.gameObject.SetActive(true);
            arena.Loops = false;
            if (Music.I) Music.I.Play("music_victory", false);
            Sfx.Play(Sfx.Clip("sfx_crumble"), 1f, 0.7f);
            NabzInput.Rumble(1f, 1f);
            if (kind == Kind.Colossus) Progression.SandBurst = true;
            if (Pods.I != null) { float s = Mathf.Min(rider.S + 60f, arena.Length - 5f); Pods.I.OnTrack(arena, s, 0f, 2.6f, Pods.Kind.Ancient); }
            Hud.Toast(kind == Kind.Thornback ? "THORNBACK FALLS!\nGrab the relic, then ride through the portal!"
                    : kind == Kind.Forge ? "THE FORGE LEVIATHAN IS PURIFIED!\nThe broken ages heal.  The Forge Core is yours.  Ride through the portal!"
                    : kind == Kind.Prism ? "THE PRISM LEVIATHAN IS PURIFIED!\nThe dream stops shattering.  The Prism Core is yours.  Ride through the portal!"
                    : kind == Kind.Eternal ? "THE ETERNAL ONE IS PURIFIED!\nIt is a guardian once more.  THE ETERNAL MATRIX IS RESTORED!"
                    : kind == Kind.Abyssal ? "THE ETERNAL LEVIATHAN IS PURIFIED!\nIts first core shines again.  The Abyssal Core is yours.  Ride through the portal!"
                    : kind == Kind.Leviathan ? "THE TEMPEST LEVIATHAN FALLS FROM THE SKY!\nThe STORM HEART is yours.  Ride through the portal!"
                    : kind == Kind.Falcon ? "THE AURORA WARDEN SHATTERS!\nThe STAR HEART is yours.  You conquered all three worlds!"
                                             : "THE SAND COLOSSUS CRUMBLES!\nThe SUN CORE is yours.  SAND BURST unlocked!\nRide through the portal!", 5f);
            OnDefeated?.Invoke();
        }

        // ================================================================ brain
        void BeginAct(Act a) { act = a; actT = 0f; }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            bool inArena = rider.TrackIndex == arenaIndex && rider.State == Rider.Mode.Track;
            if (Phase == 0 && inArena) StartPhase(1);
            UpdateBars(inArena && Phase > 0 && !(PauseMenu.I != null && PauseMenu.I.Open));
            bob += dt;
            if (Defeated)
            {
                if (kind >= Kind.Abyssal && fall < 6f)
                {   // purified, not destroyed: it glows gold-white and rises away, a guardian once more
                    if (fall == 0f) { var aura = Gfx.Prim(PrimitiveType.Sphere, Gfx.Additive(new Color(1f, 0.92f, 0.65f, 0.35f)), body, new Vector3(0f, 30f, 0f), Vector3.one * 70f); aura.name = "PurifiedAura"; }
                    fall += dt; body.localPosition += Vector3.up * fall * 4f * dt; body.Rotate(0f, 25f * dt, 0f);
                    if (fall >= 6f) body.gameObject.SetActive(false);
                }
                else if (fall < 6f) { fall += dt; body.localPosition += Vector3.down * fall * 7f * dt; body.Rotate(8f * dt, 0f, 14f * dt); if (fall >= 6f) body.gameObject.SetActive(false); }
                return;
            }
            if (!inArena || Phase == 0) return;

            foreach (var p in parts) if (p.GuardT > 0f) p.GuardT -= dt;
            coreOpenT = Mathf.Max(0f, coreOpenT - dt);
            if (chestArmour && chestArmour.gameObject.activeSelf)
                chestArmour.localScale = Vector3.Lerp(chestArmour.localScale, coreOpenT > 0f && Phase == 2 ? armourSize * 0.15f : armourSize, dt * 6f);

            // --- movement: rise, then stalk toward your side of the arena, closer each phase
            Vector3 toR = rider.transform.position - centre; toR.y = 0f;
            float reach = arenaR * (Phase == 1 ? 0.3f : Phase == 2 ? 0.45f : 0.55f);
            Vector3 goal = centre + (toR.sqrMagnitude > 1f ? toR.normalized : Vector3.forward) * reach;
            if (IsSerpent && Phase > 0 && Phase < 4)
            {   // storm bolts crackle off the Leviathan through the whole chase
                if (stormArc == null) stormArc = WingsuitCanyon.NewArc("LeviathanBolt", 1.1f);
                stormT -= dt;
                if (stormT <= 0f) { stormT = Random.Range(0.4f, 1.3f); WingsuitCanyon.Jag(stormArc, body.position + Vector3.up * 16f, body.position + Random.onUnitSphere * 45f + Vector3.up * 25f, 6f); stormArc.enabled = true; stormOn = 0.12f; }
                stormOn -= dt; stormArc.enabled = stormOn > 0f;
            }
            else if (stormArc) stormArc.enabled = false;
            if (IsSerpent && Phase > 0 && Phase < 4 && act != Act.Under && act != Act.Sinking)
            {   // THE CHASE: it flees ahead of you round the storm circuit, turning to fire back
                float lead = Phase == 1 ? 60f : Phase == 2 ? 50f : 42f;
                arena.Eval(Mathf.Repeat(rider.S + lead, arena.Length), out var cp, out var cfw, out _);
                Vector3 g2 = cp + Vector3.up * (16f + Mathf.Sin(t * 0.7f) * 5f) + Vector3.Cross(Vector3.up, cfw) * Mathf.Sin(t * 0.45f) * 14f;
                transform.position = Vector3.Lerp(transform.position, g2, dt * 2.5f);
                sinkY = Mathf.MoveTowards(sinkY, 0f, dt * 18f);
                Vector3 look = rider.transform.position - transform.position;
                if (look.sqrMagnitude > 1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), dt * 2.5f);
            }
            else if (act != Act.Under && act != Act.Sinking && act != Act.Emerging)
            {
                transform.position = Vector3.Lerp(transform.position, goal, dt * (Phase == 3 ? 0.8f : 0.45f));
                sinkY = Mathf.MoveTowards(sinkY, 0f, dt * 18f);
                Vector3 look = rider.transform.position - transform.position; look.y = 0f;
                if (look.sqrMagnitude > 1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), dt * 2f);
            }
            shake = Mathf.Max(0f, shake - dt);
            body.localPosition = new Vector3(Mathf.Sin(t * 37f) * shake * 0.5f, sinkY + Mathf.Sin(bob * 0.9f) * 0.8f, 0f);
            eyeMat.SetColor("_EmissionColor", (kind == Kind.Thornback ? new Color(0.2f, 1f, 0.8f) : kind == Kind.Falcon || IsSerpent ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.6f, 0.1f)) * (act == Act.Charging || act == Act.Barrage ? 6f : 2.5f));

            float sw = act == Act.Sweep ? Mathf.Sin(Mathf.Clamp01(actT / 2.6f) * Mathf.PI) : 0f;
            if (armL) armL.localRotation = Quaternion.Euler(-20f - sw * 70f + Mathf.Sin(bob) * 6f, 0f, -10f - sw * 50f);
            if (armR) armR.localRotation = Quaternion.Euler(-20f + Mathf.Sin(bob + 1f) * 6f - (act == Act.Charging || act == Act.Barrage ? 45f : 0f), 0f, 10f);

            // --- choose the next attack (more often and nastier each phase)
            actT += dt;
            if (act == Act.Idle || act == Act.Recover)
            {
                nextAct -= dt;
                if (nextAct <= 0f)
                {
                    float r = Random.value;
                    if (Phase == 1) BeginAct(r < 0.6f ? Act.Charging : Act.Rupture);
                    else if (Phase == 2) BeginAct(r < 0.45f ? Act.Barrage : r < 0.72f ? Act.Sinking : Act.Rupture);
                    else BeginAct(r < 0.38f ? Act.Sweep : r < 0.62f ? Act.Barrage : r < 0.82f ? Act.Sinking : Act.Rupture);
                    nextAct = (Phase == 1 ? 3.2f : Phase == 2 ? 2.4f : 1.7f) * (kind == Kind.Falcon ? 0.8f : IsSerpent ? 0.75f : 1f);   // the Warden attacks faster
                }
            }
            Vector3 muzzle = armR ? armR.TransformPoint(new Vector3(0f, -18f, 4f)) : head.position;
            switch (act)
            {
                case Act.Charging:      // one big cannon shot at where you WILL be
                    if (actT - dt <= 0f) Sfx.PlayAt(Sfx.Clip("sfx_charge"), muzzle, 1f);
                    if (actT >= 1.1f) { Creatures.I?.Fire(muzzle, Predict(1.2f), 32f, new Color(1f, 0.5f, 0.1f)); BeginAct(Act.Recover); }
                    break;
                case Act.Barrage:       // a volley of orbs, then (phase 2) the core opens for a few seconds
                    if (actT - dt <= 0f) { Sfx.PlayAt(Sfx.Clip("sfx_charge"), muzzle, 1f); barrageLeft = Phase == 3 ? 5 : 3; }
                    if (barrageLeft > 0 && actT >= 1f + ((Phase == 3 ? 5 : 3) - barrageLeft) * 0.3f)
                    {
                        barrageLeft--;
                        Creatures.I?.Fire(muzzle, Predict(1f) + Random.insideUnitSphere * 3f, 30f, new Color(1f, 0.4f, 0.15f));
                    }
                    if (barrageLeft <= 0 && actT > 2.4f)
                    {
                        if (Phase == 2) { coreOpenT = 4.5f; Hud.Toast("ITS CORE IS OPEN!  Shoot it now!", 1.8f); Sfx.Play(Sfx.Clip("sfx_lock"), 0.8f, 0.8f); }
                        BeginAct(Act.Recover);
                    }
                    break;
                case Act.Rupture:       // the ground splits: thorns erupt along the track ahead of you
                    if (actT - dt <= 0f) { shake = 0.6f; spikesThisAct = 0; Sfx.Play(Sfx.Clip("sfx_stomp"), 1f, 0.8f); NabzInput.Rumble(0.6f, 0.3f); }
                    if (spikesThisAct < (Phase == 3 ? 3 : 2) && actT >= 0.3f + spikesThisAct * 0.6f) { Slam(spikesThisAct); spikesThisAct++; }
                    if (actT > 2f) BeginAct(Act.Recover);
                    break;
                case Act.Sweep:         // a huge limb sweeps across the track at head height: SLIDE
                    if (actT - dt <= 0f)
                    {
                        sweepS = Mathf.Repeat(rider.S + Mathf.Max(35f, rider.Speed * 2f), arena.Length);
                        arena.Eval(sweepS, out var p, out var f, out var u);
                        sweepBar = new GameObject("SweepWarning").transform;
                        sweepBar.SetParent(transform.parent, false);
                        sweepBar.SetPositionAndRotation(p, Quaternion.LookRotation(f, u));
                        Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.3f, 0.75f, 1f)), sweepBar, new Vector3(0f, 0.05f, 0f), new Vector3(TrackMesh.HalfWidth * 2.2f, 0.05f, 1.2f));
                        var w = Stage.Text(sweepBar, new Vector3(0f, 4.2f, 0f), 0.1f, new Color(0.4f, 0.8f, 1f)); w.text = "SLIDE!";
                        Sfx.Play(Sfx.Clip("sfx_roar"), 0.9f, 1.2f);
                        sweepHit = false; sweepLimb = false;
                    }
                    if (sweepBar != null)
                    {
                        bool live = actT > 0.8f && actT < 2.6f;
                        if (live && !sweepLimb)
                        {
                            sweepLimb = true;
                            Gfx.Prim(PrimitiveType.Cube, Gfx.Textured(kind == Kind.Falcon ? "Tex/ice" : kind == Kind.Colossus ? "Tex/sandstone" : "Tex/mossrock", Color.white, 1f), sweepBar, new Vector3(0f, 2.1f, 0f), new Vector3(TrackMesh.HalfWidth * 3f, 0.9f, 1.6f));
                            Sfx.PlayAt(Sfx.Clip("sfx_blade"), sweepBar.position, 1f);
                        }
                        float ds = Mathf.Abs(Mathf.Repeat(rider.S - sweepS + arena.Length * 0.5f, arena.Length) - arena.Length * 0.5f);
                        if (live && !sweepHit && ds < 1.5f) { sweepHit = true; if (!rider.Sliding) rider.Hurt("Colossal sweep!  SLIDE under it (hold B)"); else Hud.Toast("Great slide!", 0.8f); }
                    }
                    if (actT > 2.8f) { if (sweepBar) Destroy(sweepBar.gameObject); if (Phase == 3) { coreOpenT = 3.5f; Hud.Toast("HEAD CORE OPEN!  Shoot it!", 1.6f); } BeginAct(Act.Recover); }
                    break;
                case Act.Sinking:       // vanishes under the arena...
                    sinkY = Mathf.MoveTowards(sinkY, -55f, dt * 40f);
                    if (actT - dt <= 0f) { Sfx.Play(Sfx.Clip("sfx_burst"), 1f, 0.8f); Hud.Toast($"{Title} went under...  watch out!", 1.6f); }
                    if (sinkY <= -54f) BeginAct(Act.Under);
                    break;
                case Act.Under:         // ...and resurfaces right beside the track ahead of you
                    if (actT > 1.6f)
                    {
                        float s = Mathf.Repeat(rider.S + Mathf.Max(40f, rider.Speed * 2.2f), arena.Length);
                        arena.Eval(s, out var p, out _, out _);
                        Vector3 outward = p - centre; outward.y = 0f;
                        transform.position = new Vector3(p.x, centre.y, p.z) - outward.normalized * 24f;
                        transform.rotation = Quaternion.LookRotation(outward);
                        BeginAct(Act.Emerging);
                    }
                    break;
                case Act.Emerging:
                    sinkY = Mathf.MoveTowards(sinkY, 0f, dt * 45f);
                    if (actT - dt <= 0f) { Sfx.Play(Sfx.Clip("sfx_burst"), 1f, 0.7f); Sfx.Play(Sfx.Clip("sfx_roar"), 1f, 0.9f); shake = 1f; NabzInput.Rumble(1f, 0.5f); Hud.Toast("AMBUSH!", 1f); }
                    if (actT > 1.3f) BeginAct(Phase == 3 ? Act.Sweep : Act.Charging);
                    break;
            }

            // ground ruptures: warning glow, then thorns shoot up; jump them
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var sp = spikes[i];
                sp.Life += dt;
                float rise = Mathf.Clamp01((sp.Life - 0.9f) / 0.2f);
                sp.T.GetChild(0).localScale = new Vector3(1f, Mathf.Max(0.05f, rise), 1f);
                float ds = Mathf.Abs(Mathf.Repeat(rider.S - sp.S + arena.Length * 0.5f, arena.Length) - arena.Length * 0.5f);
                if (!sp.Hit && rise > 0.5f && ds < 1.6f && rider.JumpH < 0.9f)
                {
                    sp.Hit = true;
                    rider.Hurt("Ground rupture!  JUMP the thorns");
                    if (Phase == 0 || i >= spikes.Count) break;      // that was the last heart: the fight reset and cleared the ruptures
                }
                if (sp.Life > 6f) { Destroy(sp.T.gameObject); spikes.RemoveAt(i); }
            }
        }

        Vector3 Predict(float secs)
        {
            float s = Mathf.Repeat(rider.S + rider.Speed * secs, arena.Length);
            arena.Eval(s, out var p, out var f, out var u);
            return p + Vector3.Cross(u, f).normalized * rider.Lat + u * 1.2f;
        }

        void Slam(int k)
        {
            float s = Mathf.Repeat(rider.S + Mathf.Max(30f, rider.Speed * 1.6f) + k * 18f, arena.Length);
            arena.Eval(s, out var p, out var f, out var u);
            var row = new GameObject("Rupture").transform;
            row.SetParent(transform.parent, false);
            row.SetPositionAndRotation(p, Quaternion.LookRotation(f, u));
            var thorns = new GameObject("Thorns").transform; thorns.SetParent(row, false);
            var horn = Gfx.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.5f, 0.6f), new Vector2(0f, 1f) }, 6);
            var mat = Gfx.Solid(kind == Kind.Falcon ? new Color(0.6f, 0.8f, 1f) : kind == Kind.Colossus ? new Color(0.85f, 0.6f, 0.35f) : new Color(0.9f, 0.3f, 0.25f), 0.6f, 0f, new Color(0.8f, 0.2f, 0.1f));
            for (int i = -2; i <= 2; i++)
            {
                var th = Gfx.MeshObj("Thorn", horn, mat, thorns);
                th.transform.localPosition = new Vector3(i * 1.2f, 0f, 0f);
                th.transform.localScale = new Vector3(0.45f, 1.1f, 0.45f);
            }
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(1f, 0.35f, 0.2f)), row, new Vector3(0f, 0.05f, 0f), new Vector3(TrackMesh.HalfWidth * 2.05f, 0.05f, 0.9f));
            var w = Stage.Text(row, new Vector3(0f, 3.5f, 0f), 0.09f, new Color(1f, 0.85f, 0.2f)); w.text = "JUMP!";
            spikes.Add(new Spike { T = row, S = s });
            Sfx.Play(Sfx.Clip("sfx_burst"), 0.8f, 1f);
        }
    }

    public class Twirl : MonoBehaviour { public float speed = 60f; void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self); }

    /// Slow, majestic beat of the Aurora Warden's wings of light.
    public class WingBeat : MonoBehaviour
    {
        public int side = 1; Quaternion rest;
        void Start() => rest = transform.localRotation;
        void Update() => transform.localRotation = rest * Quaternion.Euler(0f, side * Mathf.Sin(Time.time * 1.4f) * 14f, side * Mathf.Sin(Time.time * 1.4f + 0.6f) * 6f);
    }

    /// The Leviathan's body swims: each segment sways a little later than the one before it.
    public class Serpent : MonoBehaviour
    {
        public List<Transform> segs; Vector3[] home;
        void Update()
        {
            if (segs == null) return;
            if (home == null) { home = new Vector3[segs.Count]; for (int i = 0; i < segs.Count; i++) home[i] = segs[i].localPosition; }
            float t = Time.time;
            for (int i = 0; i < segs.Count; i++)
                segs[i].localPosition = home[i] + new Vector3(Mathf.Sin(t * 2f - i * 0.5f) * (1f + i * 0.5f), Mathf.Sin(t * 1.5f - i * 0.4f) * (0.5f + i * 0.3f), 0f);
        }
    }

    /// A slow swimming sway for a sculpted serpent.
    public class Sway : MonoBehaviour
    {
        Quaternion r0;
        void Start() => r0 = transform.localRotation;
        void Update() => transform.localRotation = r0 * Quaternion.Euler(Mathf.Sin(Time.time * 0.9f) * 4f, Mathf.Sin(Time.time * 0.7f) * 9f, Mathf.Sin(Time.time * 1.1f) * 5f);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// LEVEL 2: THE UNDERTOW. Under Greymere the storm drains run into the old sewers, and the sewers run into the Gut.
    /// OBJECTIVE: the way out is through the floodgate, and the floodgate only opens when the Gut is drained.
    /// Find the three flood valves (A, B, C) in the side tunnels and crank each one round by hand
    /// (SEARCH, then a physical PUZZLE under attack). Every valve you turn lowers the blood-water and wakes
    /// something. When all three are done, the floodgate opens, the Gut Worm rises out of the drained channel,
    /// and you RUN for the ladder to the surface.
    public static class Sewer
    {
        public static readonly Vector3 StartPos = new Vector3(0f, 0f, 3f);
        public static readonly Vector3 ExitLadder = new Vector3(0f, 0f, 166f);
        public static Transform Root;
        public static readonly List<Valve> Valves = new List<Valve>();
        public static GameObject Water, Floodgate;
        public static int Turned;
        public const float WaterTop = -0.15f;

        static Material brick, floor, sludge, blood, bone, iron;
        static void Mats()
        {
            brick = G.Tex("sewer_brick", Color.white, 1f, 0.55f); floor = G.Tex("sewer_floor", Color.white, 1f, 0.5f);
            sludge = G.Tex("sludge", Color.white, 1f, 0.95f); blood = G.Tex("blood", Color.white, 1f, 0.92f);
            bone = G.Tex("bone", Color.white, 1f, 0.5f); iron = G.Tex("rust", Color.white, 1f, 0.6f);
        }
        static GameObject Box(Vector3 a, Vector3 b, Material m, bool col = true) => G.Box(Root, a, b, m, col);

        /// A tunnel between two points along x or z: walkways either side of a channel, brick walls, a low ceiling.
        static void Tunnel(Vector3 a, Vector3 b, bool alongZ, float w = 6f, float h = 3.6f, bool channel = true)
        {
            float hw = w * 0.5f;
            if (alongZ)
            {
                float z0 = Mathf.Min(a.z, b.z), z1 = Mathf.Max(a.z, b.z), x = a.x;
                if (channel)
                {
                    Box(new Vector3(x - hw, -0.6f, z0), new Vector3(x - 1.4f, 0f, z1), floor); Box(new Vector3(x + 1.4f, -0.6f, z0), new Vector3(x + hw, 0f, z1), floor);
                    Box(new Vector3(x - 1.4f, -1.2f, z0), new Vector3(x + 1.4f, -0.7f, z1), sludge);
                }
                else Box(new Vector3(x - hw, -0.6f, z0), new Vector3(x + hw, 0f, z1), floor);
                Box(new Vector3(x + hw, h, z0), new Vector3(x - hw, h + 0.4f, z1), brick, false);
            }
            else
            {
                float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), z = a.z;
                Box(new Vector3(x0, -0.6f, z - hw), new Vector3(x1, 0f, z + hw), floor);
                Box(new Vector3(x0, h, z - hw), new Vector3(x1, h + 0.4f, z + hw), brick, false);
            }
        }
        static void WallZ(float x, float z0, float z1, float h = 3.6f) => Box(new Vector3(x - 0.2f, -1.2f, z0), new Vector3(x + 0.2f, h, z1), brick);
        static void WallX(float z, float x0, float x1, float h = 3.6f) => Box(new Vector3(x0, -1.2f, z - 0.2f), new Vector3(x1, h, z + 0.2f), brick);

        public static void Build()
        {
            Root = new GameObject("Sewers").transform; Valves.Clear(); Turned = 0;
            Mats();
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.075f;
            RenderSettings.fogColor = new Color(0.03f, 0.034f, 0.024f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.1f, 0.105f, 0.085f);
            Below.NoReflections();
            // ---- the main tunnel, z 0..118, with side openings at z 30 (west), 60 (east), 90 (west)
            Tunnel(new Vector3(0f, 0f, -4f), new Vector3(0f, 0f, 118f), true);
            WallZ(-3f, -4f, 27f); WallZ(-3f, 33f, 87f); WallZ(-3f, 93f, 118f);
            WallZ(3f, -4f, 57f); WallZ(3f, 63f, 118f);
            WallX(-4f, -3f, 3f, 8f);
            // footbridges over the channel
            foreach (float bz in new[] { 15f, 45f, 75f, 105f }) Box(new Vector3(-1.45f, -0.12f, bz - 0.8f), new Vector3(1.45f, 0f, bz + 0.8f), iron);
            // the entry: a ladder down from the drain above
            Ladder(new Vector3(0f, 0f, -3.4f), 6f, Vector3.forward);
            Box(new Vector3(-1.2f, 3.6f, -4.2f), new Vector3(1.2f, 8f, -2.4f), brick, false);
            G.Prim(PrimitiveType.Cylinder, G.Glow(new Color(0.25f, 0.28f, 0.3f)), Root, new Vector3(0f, 7.9f, -3.3f), new Vector3(1f, 0.02f, 1f));    // grey daylight far above
            // ---- side tunnels to the valve rooms
            Side(-1, 30f, "A"); Side(1, 60f, "B"); Side(-1, 90f, "C");
            // ---- the floodgate and the Gut beyond it
            Floodgate = Box(new Vector3(-3f, -1.2f, 117.6f), new Vector3(3f, 3.6f, 118.2f), iron);
            G.Text(Root, new Vector3(0f, 2.4f, 117.5f), 0.02f, new Color(0.75f, 0.62f, 0.38f), "FLOODGATE\nOPENS WHEN VALVES A  B  C\nARE TURNED");
            Gut();
            // ---- the blood-water in the channels
            Water = G.Prim(PrimitiveType.Quad, G.Solid(new Color(0.16f, 0.015f, 0.01f), 0.97f), Root, new Vector3(0f, WaterTop, 80f), new Vector3(200f, 200f, 1f));
            Water.transform.rotation = Quaternion.Euler(90f, 0f, 0f); Water.name = "BloodWater";
            Gore();
            Lights();
        }

        static void Ladder(Vector3 at, float height, Vector3 over)
        {
            for (int r = 0; r < height / 0.3f; r++) { var rung = G.Prim(PrimitiveType.Cylinder, iron, Root, at + new Vector3(0f, 0.3f + r * 0.3f, 0f), new Vector3(0.04f, 0.45f, 0.04f)); rung.transform.rotation = Quaternion.Euler(0f, 0f, 90f); }
            for (int s = -1; s <= 1; s += 2) G.Prim(PrimitiveType.Cube, iron, Root, at + new Vector3(s * 0.45f, height * 0.5f, 0f), new Vector3(0.05f, height, 0.05f));
            var col = new GameObject("LadderCollider"); col.transform.SetParent(Root, false); col.transform.position = at + new Vector3(0f, height * 0.5f, -0.05f);
            var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(0.9f, height, 0.1f);
            Climbable.Make(Root, new Bounds(at + Vector3.up * height * 0.5f, new Vector3(1f, height, 0.6f)), over);
        }

        static void Side(int dir, float z, string label)
        {
            float x0 = dir * 3f, x1 = dir * 40f;
            Tunnel(new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), false);
            WallX(z - 3f, Mathf.Min(x0, x1), Mathf.Max(x0, x1)); WallX(z + 3f, Mathf.Min(x0, x1), Mathf.Max(x0, x1));
            // the valve room
            float rx0 = Mathf.Min(x1, x1 + dir * 12f), rx1 = Mathf.Max(x1, x1 + dir * 12f);
            Box(new Vector3(rx0, -0.6f, z - 8f), new Vector3(rx1, 0f, z + 8f), floor);
            Box(new Vector3(rx0, 4.5f, z - 8f), new Vector3(rx1, 4.9f, z + 8f), brick, false);
            WallX(z - 8f, rx0, rx1, 4.5f); WallX(z + 8f, rx0, rx1, 4.5f);
            WallZ(x1 + dir * 12f, z - 8f, z + 8f, 4.5f);
            WallZ(x1, z - 8f, z - 3f, 4.5f); WallZ(x1, z + 3f, z + 8f, 4.5f);
            Vector3 vp = new Vector3(x1 + dir * 11.6f, 1.35f, z);
            Valves.Add(Valve.Make(Root, vp, new Vector3(-dir, 0f, 0f), label));
            // the sign at the junction
            var sign = G.Text(Root, new Vector3(-dir * 2.75f, 2.4f, z - 3.5f), 0.02f, new Color(0.55f, 0.5f, 0.35f), (dir < 0 ? "<  " : "") + "VALVE " + label + (dir > 0 ? "  >" : ""));
            sign.transform.rotation = Quaternion.Euler(0f, dir < 0 ? 90f : -90f, 0f);
            sign.transform.position = new Vector3(dir * 2.75f, 2.4f, z - 4f);
            sign.transform.rotation = Quaternion.Euler(0f, dir < 0 ? 90f : -90f, 0f);
            // pipes along the side tunnel
            for (int i = 0; i < 2; i++)
            {
                var pipe = G.Prim(PrimitiveType.Cylinder, iron, Root, new Vector3((x0 + x1) * 0.5f, 3.0f - i * 0.5f, z + 2.6f), new Vector3(0.3f, Mathf.Abs(x1 - x0) * 0.5f, 0.3f));
                pipe.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        public static Vector3 ValveRoom(int i) => i == 0 ? new Vector3(-46f, 0f, 30f) : i == 1 ? new Vector3(46f, 0f, 60f) : new Vector3(-46f, 0f, 90f);
        public static Vector3 ValveStand(int i) => Valves.Count > i ? Valves[i].Stand : ValveRoom(i);

        static void Gut()
        {
            // a long round chamber, the channel deep in the middle, the exit ladder at the far end
            Box(new Vector3(-10f, -0.6f, 118.2f), new Vector3(-3f, 0f, 170f), floor); Box(new Vector3(3f, -0.6f, 118.2f), new Vector3(10f, 0f, 170f), floor);
            Box(new Vector3(-3f, -3f, 118.2f), new Vector3(3f, -2.6f, 160f), sludge);
            Box(new Vector3(-3f, -0.6f, 160f), new Vector3(3f, 0f, 170f), floor);
            Box(new Vector3(-3f, -0.6f, 118.2f), new Vector3(3f, 0f, 124f), floor);      // landing inside the floodgate
            WallZ(-10f, 118f, 170f, 9f); WallZ(10f, 118f, 170f, 9f); WallX(170f, -10f, 10f, 9f);
            WallX(118f, -10f, -3f, 9f); WallX(118f, 3f, 10f, 9f);
            Box(new Vector3(-10f, 9f, 118f), new Vector3(10f, 9.4f, 170f), brick, false);
            // ribs of iron across the ceiling, like the inside of something alive
            for (float z = 122f; z < 168f; z += 4f) { var r = G.Prim(PrimitiveType.Cube, iron, Root, new Vector3(0f, 8.5f, z), new Vector3(20f, 0.5f, 0.4f)); }
            Ladder(new Vector3(0f, 0f, 169.4f), 9f, Vector3.forward);
            G.Prim(PrimitiveType.Cylinder, G.Glow(new Color(0.55f, 0.6f, 0.65f)), Root, new Vector3(0f, 9.38f, 169.2f), new Vector3(1.1f, 0.02f, 1.1f));   // the way out
        }

        static void Gore()
        {
            var rnd = new System.Random(66);
            var skin = G.Tex("skin_drowned", new Color(0.6f, 0.5f, 0.48f), 1f, 0.6f);
            // corpses hanging from hooks in the main tunnel, dripping
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = new Vector3((i % 2 == 0 ? -2.62f : 2.62f), 1.6f, 12f + i * 11f);
                var g = new GameObject("HangingBody").transform; g.SetParent(Root, false); g.position = p;
                G.Prim(PrimitiveType.Cylinder, iron, g, new Vector3(0f, 1.2f, 0f), new Vector3(0.02f, 0.7f, 0.02f));
                G.MeshObj("Body", G.Blob(200 + i, 0.6f), skin, g).transform.localScale = new Vector3(0.45f, 1.2f, 0.35f);
                G.MeshObj("Wound", G.Blob(220 + i, 0.4f), blood, g).transform.localPosition = new Vector3(0f, 0.1f, 0.17f);
                g.Find("Wound").localScale = new Vector3(0.25f, 0.45f, 0.06f);
                for (int k = 0; k < 2; k++) { var gut = G.MeshObj("Gut", G.Blob(240 + i * 3 + k, 0.5f), G.Tex("flesh", Color.white, 1f, 0.9f), g); gut.transform.localPosition = new Vector3(0.05f * k, -0.55f - k * 0.25f, 0.12f); gut.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f); }
                g.gameObject.AddComponent<Sway2>();
                Drips(p + Vector3.down * 0.7f, 6f);
            }
            // bones in piles, skulls split by an axe
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = new Vector3((float)rnd.NextDouble() * 4.6f - 2.3f, 0.03f, (float)rnd.NextDouble() * 115f);
                if (Mathf.Abs(p.x) < 1.5f) p.x = Mathf.Sign(p.x + 0.01f) * 2.2f;
                var b = G.Prim(PrimitiveType.Cylinder, bone, Root, p + Vector3.up * 0.04f, new Vector3(0.04f, 0.18f + (float)rnd.NextDouble() * 0.15f, 0.04f));
                b.transform.rotation = Quaternion.Euler(90f, (float)rnd.NextDouble() * 360f, 0f);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = new Vector3((i % 2 == 0 ? -2.4f : 2.4f), 0.1f, 8f + i * 14f);
                var sk = new GameObject("SplitSkull").transform; sk.SetParent(Root, false); sk.position = p; sk.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                for (int s = -1; s <= 1; s += 2) { var h = G.MeshObj("Half", G.Blob(260 + i, 0.15f), bone, sk); h.transform.localPosition = new Vector3(s * 0.05f, 0.08f, 0f); h.transform.localScale = new Vector3(0.09f, 0.2f, 0.2f); h.transform.localRotation = Quaternion.Euler(0f, 0f, s * 14f); }
                G.Prim(PrimitiveType.Sphere, blood, sk, new Vector3(0f, 0.01f, 0f), new Vector3(0.4f, 0.01f, 0.4f));
            }
            // blood on the walls, and a pool round every hanging body
            for (int i = 0; i < 30; i++)
            {
                float z = (float)rnd.NextDouble() * 116f; int side = i % 2 == 0 ? -1 : 1;
                var q = G.Prim(PrimitiveType.Quad, blood, Root, new Vector3(side * 2.78f, 0.8f + (float)rnd.NextDouble() * 2f, z), new Vector3(0.6f + (float)rnd.NextDouble(), 1f + (float)rnd.NextDouble() * 1.5f, 1f));
                q.transform.rotation = Quaternion.Euler(0f, side * 90f, 0f);
            }
            // drips from the ceiling everywhere
            for (int i = 0; i < 16; i++) Drips(new Vector3(((float)rnd.NextDouble() - 0.5f) * 5f, 3.5f, 4f + i * 7f), 4f);
        }

        public static void Drips(Vector3 at, float rate)
        {
            var g = new GameObject("CeilingDrip"); g.transform.SetParent(Root, false); g.transform.position = at;
            var ps = g.AddComponent<ParticleSystem>();
            var m = ps.main; m.startLifetime = 1.6f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.03f); m.gravityModifier = 1f; m.maxParticles = 60;
            m.startColor = new Color(0.4f, 0f, 0f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = G.Solid(new Color(0.35f, 0f, 0f), 0.95f);
        }

        static void Lights()
        {
            // a few red work lamps; glowing fungus; otherwise only your torch
            var lamps = new List<Vector3>();
            for (float z = 8f; z < 118f; z += 16f) lamps.Add(new Vector3(0f, 3.3f, z));
            lamps.Add(ValveRoom(0) + Vector3.up * 4f); lamps.Add(ValveRoom(1) + Vector3.up * 4f); lamps.Add(ValveRoom(2) + Vector3.up * 4f);
            lamps.Add(new Vector3(0f, 8f, 135f)); lamps.Add(new Vector3(0f, 8f, 155f));
            int li = 0;
            foreach (var p in lamps)
            {
                var g = new GameObject("WorkLamp"); g.transform.SetParent(Root, false); g.transform.position = p;
                bool warm = li++ % 2 == 0;
                var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 11f; l.intensity = warm ? 2.2f : 2.6f; l.color = warm ? new Color(1f, 0.55f, 0.25f) : new Color(0.95f, 0.1f, 0.05f);
                g.AddComponent<Flicker>();
                G.Prim(PrimitiveType.Sphere, G.Glow(new Color(0.9f, 0.1f, 0.05f)), Root, p, Vector3.one * 0.18f);
            }
            var rnd = new System.Random(7);
            var fungus = G.Glow(new Color(0.18f, 0.5f, 0.25f));
            for (int i = 0; i < 70; i++)
            {
                float z = (float)rnd.NextDouble() * 116f; int side = i % 2 == 0 ? -1 : 1;
                var f = G.Prim(PrimitiveType.Sphere, fungus, Root, new Vector3(side * 2.76f, 0.1f + (float)rnd.NextDouble() * 1.2f, z), Vector3.one * (0.04f + (float)rnd.NextDouble() * 0.09f));
            }
        }

        public static void SetWater(float y)
        {
            if (Water != null) { var p = Water.transform.position; p.y = y; Water.transform.position = p; }
        }

        // ------------------------------------------------------------------ the level's story
        public static IEnumerator Run(Story st)
        {
            var P = Player.I;
            st.Held = true;
            Fx.FadeNow(1f, Color.black);
            Snd.Ambience("amb_sewer", 0.8f);
            Fx.Card("LEVEL 2\n\nTHE UNDERTOW");
            yield return new WaitForSeconds(3.5f);
            Fx.Card("OBJECTIVE\n\nTURN THE THREE FLOOD VALVES\nOPEN THE FLOODGATE\nGET OUT");
            yield return new WaitForSeconds(4f);
            Fx.Card("");
            Fx.Fade(0f, Color.black);
            yield return new WaitForSeconds(1.5f);
            st.Held = false;
            st.Objective = "Find and turn valves A, B and C (signs on the walls)";
            st.SetBeat(20, "sewer");
            st.Say("The ladder goes up into grey light, but the drain above has slammed shut.\nThe only way is forward.  Something is squealing in the dark.", 6f);
            Snd.Music("music_sewer", 0.35f);
            Director.I.Tension = 0.8f;
            Director.I.LevelScare = SewerScare;
            // the first rats
            for (int i = 0; i < 6; i++) Rat.Spawn(new Vector3(Random.Range(-2.4f, 2.4f), 0f, 18f + i * 1.3f), 180f, i);
            Zombie.Spawn(new Vector3(-2.2f, 0f, 45f), 180f, 1);
            Roach.Spawn(new Vector3(2.1f, 0f, 52f), 180f, 2);
            Zombie.Spawn(new Vector3(2.2f, 0f, 75f), 180f, 3);
            Worm.Spawn(new Vector3(0f, -0.6f, 66f), 4);
            Roach.Spawn(new Vector3(-2f, 0f, 100f), 180f, 5);
            Spider.Spawn(new Vector3(0f, 3.4f, 82f), 6);
            yield return new WaitForSeconds(5f);
            st.SetObjective("Find and turn valves A, B and C");
            // each valve, in any order
            var started = new bool[3];
            while (Turned < 3)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (!started[i] && Vector3.Distance(P.Feet, ValveRoom(i)) < 8f)
                    {
                        started[i] = true;
                        st.Say($"VALVE {(char)('A' + i)}.  Grip the wheel with both hands and crank it round.", 4.5f);
                        RoomWave(i);
                    }
                    if (Valves[i].Done && !Valves[i].Counted)
                    {
                        Valves[i].Counted = true; Turned++;
                        SetWater(WaterTop - 0.3f * Turned);
                        Snd.Head("gate_open", 0.6f, 0.7f);
                        st.Say(Turned < 3 ? $"The water drops.  {3 - Turned} to go.  Something heard that." : "The last valve.  Far away, the floodgate groans open.", 4.5f);
                        WakeWave(Turned, P);
                    }
                }
                yield return null;
            }
            // the floodgate
            st.SetBeat(24, "floodgate");
            st.SetObjective("Go through the floodgate");
            Snd.At("gate_open", new Vector3(0f, 1f, 118f), 1f, 0.8f, 80f);
            for (float k = 0f; k < 1f; k += Time.deltaTime * 0.3f) { Floodgate.transform.position = new Vector3(0f, 1.2f + k * 4.6f, 117.9f); yield return null; }
            yield return new WaitUntil(() => P.Feet.z > 124f);
            // THE GUT WORM
            st.SetBeat(25, "the gut worm");
            st.SetObjective("RUN.  The ladder at the far end");
            var gw = GutWorm.Spawn(new Vector3(0f, -3f, 128f));
            Snd.Music("music_chase", 0.85f);
            yield return new WaitUntil(() => P.Feet.y > 6f && P.Feet.z > 165f);
            st.SetBeat(26, "surface");
            gw.Stop();
            st.Finished = true;
            Fx.Fade(1f, new Color(0.85f, 0.85f, 0.85f));
            Snd.Music(null); Snd.Ambience("silence", 0f);
            Snd.Head("thunder_0", 1f, 0.9f);
            yield return new WaitForSeconds(3f);
            st.Held = true;
            Fx.Card("LEVEL 2:  THE UNDERTOW  -  COMPLETE\n\nYou climb out into the rain on Lamp Point.\nThe lighthouse is dark.\n\nNEXT:  DEAD AIR");
            yield return new WaitForSeconds(10f);
            Fx.Card("pull both triggers to start Greymere again");
            yield return new WaitUntil(() => GInput.TrigL > 0.8f && GInput.TrigR > 0.8f);
            Game.Load(1);
        }

        static void RoomWave(int i)
        {
            Vector3 c = ValveRoom(i);
            if (i == 0) { Spider.Spawn(c + new Vector3(0f, 4.2f, 2f), 11); for (int k = 0; k < 5; k++) Rat.Spawn(c + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-6f, 6f)), 0f, 20 + k); }
            if (i == 1) { Zombie.Spawn(c + new Vector3(2f, 0f, -5f), 270f, 12); Zombie.Spawn(c + new Vector3(3f, 0f, 5f), 270f, 13); Worm.Spawn(c + new Vector3(-2f, -0.6f, 0f), 14); }
            if (i == 2) { Roach.Spawn(c + new Vector3(0f, 0f, 6f), 0f, 15); Roach.Spawn(c + new Vector3(2f, 0f, -6f), 0f, 16); Spider.Spawn(c + new Vector3(-3f, 4.2f, -3f), 17); }
        }

        static void WakeWave(int n, Player p)
        {
            Vector3 back = -p.Head.forward; back.y = 0f; back.Normalize();
            for (int k = 0; k < 4 + n * 2; k++) Rat.Spawn(p.Feet + back * (6f + k * 0.6f) + Vector3.Cross(Vector3.up, back) * Random.Range(-1.5f, 1.5f), 0f, 40 + n * 10 + k);
            if (n >= 2) Zombie.Spawn(new Vector3(0f, 0f, 20f + n * 20f), 0f, 60 + n);
            if (n >= 1) Roach.Spawn(new Vector3(2.2f, 0f, 40f + n * 20f), 0f, 70 + n);
        }

        /// Sewer scares: a spider drops from the ceiling in front of your face; rats pour out of a pipe; a body falls.
        static bool SewerScare(Player p)
        {
            Vector3 f = p.Head.forward; f.y = 0f; f.Normalize();
            float r = Random.value;
            if (r < 0.4f)
            {
                var s = Spider.Spawn(p.Feet + f * 2.2f + Vector3.up * 3.3f, 99);
                s.DropNow(); return true;
            }
            if (r < 0.7f)
            {
                for (int k = 0; k < 7; k++) Rat.Spawn(p.Feet + f * 6f + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1f, 1f)), 0f, 80 + k);
                Snd.At("rat_" + Random.Range(0, 3), p.Feet + f * 6f, 1f, 0.8f, 20f); return true;
            }
            // a body drops from the dark right in front of you
            var g = G.MeshObj("FallingBody", G.Blob(Random.Range(0, 999), 0.6f), G.Tex("skin_drowned", new Color(0.6f, 0.5f, 0.48f), 1f, 0.6f), Root);
            g.transform.position = p.Head.position + f * 1.4f + Vector3.up * 1.6f; g.transform.localScale = new Vector3(0.45f, 1.1f, 0.35f);
            g.AddComponent<Fall>();
            Snd.Head("stinger", 0.9f); Snd.At("splat", g.transform.position, 1f, 0.8f, 15f);
            return true;
        }
    }

    /// A flood valve: a big iron wheel on the wall. Grip it (grip buttons) with a hand on the rim and crank it round;
    /// two full turns. It squeals, and everything in the sewer hears it.
    public class Valve : MonoBehaviour
    {
        public bool Done, Counted; public float Turn; public string Label;
        public Vector3 Axis, Stand;
        Transform wheel; float lastAng; bool held; float creakT;
        public const float Needed = 720f;
        public static Valve Make(Transform root, Vector3 at, Vector3 facing, string label)
        {
            var g = new GameObject("Valve_" + label); g.transform.SetParent(root, false); g.transform.position = at;
            g.transform.rotation = Quaternion.LookRotation(facing);
            var v = g.AddComponent<Valve>(); v.Label = label; v.Axis = facing; v.Stand = at + facing * 0.9f; v.Stand.y = 0f;
            var iron = G.Tex("rust", new Color(0.9f, 0.6f, 0.5f), 1f, 0.6f);
            G.Prim(PrimitiveType.Cylinder, iron, g.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.12f, 0.15f, 0.12f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            v.wheel = new GameObject("Wheel").transform; v.wheel.SetParent(g.transform, false);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                var rim = G.Prim(PrimitiveType.Cube, iron, v.wheel, new Vector3(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.45f, 0f), new Vector3(0.06f, 0.19f, 0.06f));
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }
            for (int i = 0; i < 3; i++) G.Prim(PrimitiveType.Cube, iron, v.wheel, Vector3.zero, new Vector3(0.9f, 0.05f, 0.04f)).transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
            G.Text(g.transform, new Vector3(0f, 0.75f, 0f), 0.02f, new Color(0.7f, 0.6f, 0.4f), label).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return v;
        }
        float AngleOf(Vector3 p)
        {
            Vector3 l = transform.InverseTransformPoint(p);
            return Mathf.Atan2(l.y, l.x) * Mathf.Rad2Deg;
        }
        void Update()
        {
            var p = Player.I; if (p == null || Done) return;
            float delta = 0f;
            if (GInput.Bot.Active)
            {
                if (GInput.Bot.Use && Vector3.Distance(p.Feet, Stand) < 2f) delta = 150f * Time.deltaTime;
            }
            else
            {
                Transform hand = null;
                if (GInput.GripR > 0.6f && Near(p.RHand.position)) hand = p.RHand;
                else if (GInput.GripL > 0.6f && Near(p.LHand.position)) hand = p.LHand;
                if (hand != null)
                {
                    float a = AngleOf(hand.position);
                    if (held) delta = Mathf.Abs(Mathf.DeltaAngle(lastAng, a));
                    lastAng = a; held = true;
                    GInput.Rumble(0.15f + Mathf.Min(0.5f, delta * 0.05f), 0.02f, hand == p.LHand, hand == p.RHand);
                }
                else held = false;
            }
            if (delta > 0f)
            {
                Turn += delta;
                wheel.localRotation = Quaternion.Euler(0f, 0f, -Turn);
                creakT -= delta;
                if (creakT <= 0f) { creakT = 90f; Snd.At("valve_creak", transform.position, 1f, Random.Range(0.85f, 1.1f), 45f); }
                if (Turn >= Needed) { Done = true; Snd.At("hit_metal", transform.position, 1f, 0.5f, 40f); GInput.Rumble(1f, 0.4f); }
            }
        }
        bool Near(Vector3 hand)
        {
            Vector3 l = transform.InverseTransformPoint(hand);
            float r = new Vector2(l.x, l.y).magnitude;
            return Mathf.Abs(l.z) < 0.2f && r > 0.25f && r < 0.65f;
        }
    }

    public class Sway2 : MonoBehaviour
    {
        float ph; void Start() { ph = Random.value * 6f; }
        void Update() { transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.8f + ph) * 6f, Time.time * 4f + ph * 30f, Mathf.Cos(Time.time * 0.6f + ph) * 5f); }
    }

    public class Fall : MonoBehaviour
    {
        float v; bool landed;
        void Update()
        {
            if (landed) return;
            v += 9.8f * Time.deltaTime; transform.position += Vector3.down * v * Time.deltaTime;
            if (transform.position.y < 0.2f) { landed = true; transform.position = new Vector3(transform.position.x, 0.2f, transform.position.z); transform.rotation = Quaternion.Euler(80f, Random.Range(0f, 360f), 0f); Fx.Splat(transform.position, 1); Snd.At("splat", transform.position, 1f, 0.7f, 15f); }
        }
    }
}

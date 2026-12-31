using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// Chapter 1's piece of Greymere: Mill Row in the fog, Hale's Diner, the hospital gate and St. Brannoch Hospital.
    /// Every surface is registered with its Below version, so the whole place can rot around you.
    public class Town : MonoBehaviour
    {
        public static Town I;
        public Transform Root;
        // places the story uses
        public Vector3 StartPos = new Vector3(1.5f, 0f, -17f), DinerDoor = new Vector3(9f, 0f, 61f), DinerInside = new Vector3(14f, 0f, 61f),
            PipeAt = new Vector3(18.6f, 1.1f, 60.5f), Gate = new Vector3(0f, 0f, 184.5f), GateOver = new Vector3(0f, 0f, 188f),
            LadderBase = new Vector3(25.4f, 0f, 205f), Balcony = new Vector3(25.6f, 4f, 205f), StairRoom = new Vector3(20f, 4f, 203f),
            StairBottom = new Vector3(20f, 0f, 220f), KeyAt = new Vector3(-14f, 1.05f, 206f), ReceptionDoor = new Vector3(-12f, 0f, 222f),
            Ward4Door = new Vector3(10f, 0f, 226f), Ward4Inside = new Vector3(10f, 0f, 233f), TheatreDoor = new Vector3(19f, 0f, 226f),
            TheatreInside = new Vector3(19f, 0f, 233f), LobbyDoor = new Vector3(-14f, 0f, 200f), Exit = new Vector3(-14f, 0f, 190f);
        public Door Ward4, Theatre, FrontDoor;
        public Vector3 SewerGateAt = new Vector3(-5.6f, 0f, -8f);
        public Transform SewerBars, GateLeaf;
        /// After the Night Nurse falls, the hospital gate swings open behind you (so you can run back to the bridge).
        public void OpenGate()
        {
            if (GateLeaf == null) return;
            var c = GateLeaf.GetComponent<BoxCollider>(); if (c) c.enabled = false;
            GateLeaf.rotation = Quaternion.Euler(0f, -100f, 0f);
            Snd.At("door_creak", GateLeaf.position + Vector3.up, 1f, 0.6f, 40f);
        }
        public Transform FrontChains;
        public readonly List<Light> HospitalLights = new List<Light>();
        public readonly List<Renderer> CeilingPanels = new List<Renderer>();
        public readonly List<Vector3> Puddles = new List<Vector3>();
        public Light DinerLight, CarLight;

        // the two looks of every surface
        public enum S { Asphalt, Concrete, Siding, Brick, Tile, Wallpaper, Wood, Roof, Metal }
        public readonly List<(Renderer r, S kind)> Surfaces = new List<(Renderer, S)>();

        public static Town Build()
        {
            var g = new GameObject("Greymere");
            I = g.AddComponent<Town>(); I.Root = g.transform;
            I.Make();
            return I;
        }

        public static Material Fog(S k) => k switch
        {
            S.Asphalt => G.Tex("asphalt", Color.white, 1f, 0.55f),
            S.Concrete => G.Tex("concrete", Color.white, 1f, 0.3f),
            S.Siding => G.Tex("siding", Color.white, 1f, 0.2f),
            S.Brick => G.Tex("brick", Color.white, 1f, 0.25f),
            S.Tile => G.Tex("tile", Color.white, 1f, 0.55f),
            S.Wallpaper => G.Tex("wallpaper", Color.white, 1f, 0.15f),
            S.Wood => G.Tex("wood", Color.white, 1f, 0.35f),
            S.Roof => G.Tex("concrete", new Color(0.35f, 0.33f, 0.32f), 1f, 0.4f),
            _ => G.Tex("rust", new Color(0.6f, 0.6f, 0.62f), 1f, 0.5f),
        };
        public static Material Below(S k) => k switch
        {
            S.Asphalt => G.Tex("grate", Color.white, 1f, 0.7f),
            S.Concrete => G.Tex("rust", Color.white, 1f, 0.6f),
            S.Siding => G.Tex("rust", new Color(0.9f, 0.8f, 0.8f), 1f, 0.6f),
            S.Brick => G.Tex("flesh", Color.white, 1f, 0.85f),
            S.Tile => G.Tex("tile_rot", Color.white, 1f, 0.8f),
            S.Wallpaper => G.Tex("wallpaper_rot", Color.white, 1f, 0.75f),
            S.Wood => G.Tex("rust", new Color(0.7f, 0.6f, 0.55f), 1f, 0.6f),
            S.Roof => G.Tex("rust", new Color(0.5f, 0.4f, 0.4f), 1f, 0.6f),
            _ => G.Tex("rust", Color.white, 1f, 0.6f),
        };

        GameObject B(Vector3 a, Vector3 b, S k, bool col = true)
        {
            var g = G.Box(Root, a, b, Fog(k), col);
            Surfaces.Add((g.GetComponent<Renderer>(), k));
            return g;
        }
        void Wall(Vector3 a, Vector3 b) { var g = new GameObject("Bound"); g.transform.SetParent(Root, false); var c = g.AddComponent<BoxCollider>(); c.center = (a + b) * 0.5f; c.size = new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z)); }

        void Make()
        {
            // ---------------- ground, road and the edge of the world
            B(new Vector3(-45f, -0.6f, -26f), new Vector3(45f, 0f, 186f), S.Concrete);
            B(new Vector3(-5f, 0f, -26f), new Vector3(5f, 0.02f, 186f), S.Asphalt, false);
            B(new Vector3(-45f, -0.6f, 186f), new Vector3(45f, 0f, 260f), S.Concrete);
            Wall(new Vector3(-46f, 0f, -40f), new Vector3(-45f, 10f, 262f)); Wall(new Vector3(45f, 0f, -40f), new Vector3(46f, 10f, 262f));
            Wall(new Vector3(-46f, 0f, 260f), new Vector3(46f, 10f, 262f)); Wall(new Vector3(-46f, 0f, -33f), new Vector3(46f, 10f, -32f));
            Bridge();
            Car();
            // the storm drain gate by the bridge: the way to Level 2, locked
            var gate = new GameObject("DrainCulvert").transform; gate.SetParent(Root, false);
            SewerBars = PilotDressing.SewerGate(gate, Vector3.zero);
            gate.SetPositionAndRotation(new Vector3(-7f, 0f, -8f), Quaternion.Euler(0f, -90f, 0f));
            // a pram left in the road, and pacifiers in the gutter
            PilotDressing.Pram(Root, new Vector3(3.4f, 0f, 36f), 200f);
            for (int i = 0; i < 6; i++) PilotDressing.Pacifier(Root, new Vector3((i % 2 == 0 ? -4.4f : 4.3f), 0.02f, 12f + i * 23f), i * 57f);
            for (int i = 0; i < 18; i++) Puddles.Add(new Vector3((i % 2 == 0 ? -1f : 1f) * (1.5f + (i * 7 % 3)), 0.03f, 4f + i * 9.5f));
            foreach (var p in Puddles) { var w = G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.05f, 0.06f, 0.07f), 0.97f), Root, p, new Vector3(1.6f, 0.005f, 1.1f)); w.name = "Puddle"; }
            // ---------------- Mill Row
            for (int i = 0; i < 10; i++)
            {
                float z = 2f + i * 17f;
                House(new Vector3(-9f, 0f, z), -1, i);
                if (z < 46f || z > 76f) House(new Vector3(9f, 0f, z), 1, i + 20);
            }
            for (int i = 0; i < 9; i++) { Lamp(new Vector3(-6.2f, 0f, i * 22f)); Lamp(new Vector3(6.2f, 0f, 11f + i * 22f)); }
            Diner();
            HospitalGrounds();
            Hospital();
        }

        void Bridge()
        {
            // the rail bridge ends in fog: the deck torn off, the rails bent down into nothing
            B(new Vector3(-6f, -0.6f, -32f), new Vector3(6f, 0f, -26f), S.Concrete);
            var steel = Fog(S.Metal);
            for (int s = -1; s <= 1; s += 2)
            {
                var rail = G.Prim(PrimitiveType.Cube, steel, Root, new Vector3(s * 5.6f, 1f, -29f), new Vector3(0.2f, 2f, 6f));
                Surfaces.Add((rail.GetComponent<Renderer>(), S.Metal));
                var bent = G.Prim(PrimitiveType.Cube, steel, Root, new Vector3(s * 2f, -0.6f, -32.6f), new Vector3(0.12f, 0.12f, 2.4f));
                bent.transform.rotation = Quaternion.Euler(38f, s * 8f, 0f);
            }
            var sign = G.Text(Root, new Vector3(0f, 1.6f, -25.5f), 0.02f, new Color(0.15f, 0.15f, 0.15f), "BRIDGE CLOSED");
            sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            B(new Vector3(-2f, 0f, -25.7f), new Vector3(2f, 1.2f, -25.5f), S.Wood);
        }

        void Car()
        {
            var car = new GameObject("Car").transform; car.SetParent(Root, false); car.position = new Vector3(3.2f, 0f, -20f); car.rotation = Quaternion.Euler(0f, 18f, 0f);
            var paint = G.Solid(new Color(0.22f, 0.25f, 0.28f), 0.7f, 0.3f);
            var glass = G.Solid(new Color(0.05f, 0.06f, 0.07f), 0.95f);
            G.Prim(PrimitiveType.Cube, paint, car, new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 0.7f, 4.4f), true);
            G.Prim(PrimitiveType.Cube, glass, car, new Vector3(0f, 1.2f, -0.3f), new Vector3(1.6f, 0.55f, 2.2f));
            var hood = G.Prim(PrimitiveType.Cube, paint, car, new Vector3(0f, 1.0f, 1.8f), new Vector3(1.75f, 0.15f, 1f)); hood.transform.localRotation = Quaternion.Euler(-25f, 0f, 6f);   // crumpled up
            for (int s = -1; s <= 1; s += 2) G.Prim(PrimitiveType.Sphere, G.Glow(new Color(1f, 0.95f, 0.8f)), car, new Vector3(s * 0.65f, 0.65f, 2.22f), new Vector3(0.22f, 0.15f, 0.05f));
            var lg = new GameObject("Headlights"); lg.transform.SetParent(car, false); lg.transform.localPosition = new Vector3(0f, 0.7f, 2.3f); lg.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            CarLight = lg.AddComponent<Light>(); CarLight.type = LightType.Spot; CarLight.range = 30f; CarLight.spotAngle = 70f; CarLight.intensity = 4f; CarLight.color = new Color(1f, 0.95f, 0.85f); CarLight.renderMode = LightRenderMode.ForcePixel;
            var door = G.Prim(PrimitiveType.Cube, paint, car, new Vector3(-1.2f, 0.75f, 0.2f), new Vector3(0.08f, 0.6f, 1.1f)); door.transform.localRotation = Quaternion.Euler(0f, -55f, 0f);   // left open: you got out
        }

        void House(Vector3 front, int side, int seed)
        {
            var rnd = new System.Random(seed);
            float w = 9f + (float)rnd.NextDouble() * 3f, d = 9f, h = 5.5f + (float)rnd.NextDouble() * 2f;
            float x0 = front.x, x1 = front.x + side * d;
            Vector3 a = new Vector3(Mathf.Min(x0, x1), 0f, front.z), b = new Vector3(Mathf.Max(x0, x1), h, front.z + w);
            B(a, b, seed % 3 == 0 ? S.Brick : S.Siding);
            // roof: a dark ridge
            var roof = G.Prim(PrimitiveType.Cube, Fog(S.Roof), Root, new Vector3((x0 + x1) * 0.5f, h + 0.9f, front.z + w * 0.5f), new Vector3(d * 0.75f, d * 0.75f, w + 0.4f));
            roof.transform.rotation = Quaternion.Euler(0f, 0f, 45f); roof.transform.localScale = new Vector3(d * 0.7f, d * 0.7f, w + 0.4f);
            Surfaces.Add((roof.GetComponent<Renderer>(), S.Roof));
            var pos = roof.transform.position; pos.y = h; roof.transform.position = pos;
            // windows on the street side
            float fx = x0 - side * 0.02f;
            for (int k = 0; k < 2; k++)
                for (int fl = 0; fl < 2; fl++)
                {
                    bool lit = rnd.NextDouble() < 0.12;
                    var win = G.Prim(PrimitiveType.Quad, lit ? G.Glow(new Color(0.55f, 0.45f, 0.28f)) : G.Solid(new Color(0.02f, 0.02f, 0.025f), 0.95f), Root,
                        new Vector3(fx, 1.6f + fl * 2.4f, front.z + 2.2f + k * (w - 4.4f)), new Vector3(1.3f, 1.5f, 1f));
                    win.transform.rotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);
                    if (lit && rnd.NextDouble() < 0.6)
                    {   // someone standing in the window, watching
                        var sil = G.Prim(PrimitiveType.Capsule, G.Solid(new Color(0.01f, 0.01f, 0.01f)), Root, win.transform.position - new Vector3(side * 0.03f, 0.1f, 0f), new Vector3(0.45f, 0.65f, 0.05f));
                        sil.transform.rotation = win.transform.rotation; sil.name = "Watcher";
                    }
                }
            // porch and door
            var door = G.Prim(PrimitiveType.Quad, G.Solid(new Color(0.12f, 0.08f, 0.06f), 0.4f), Root, new Vector3(fx, 1.1f, front.z + w * 0.5f), new Vector3(1.1f, 2.2f, 1f));
            door.transform.rotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);
            B(new Vector3(Mathf.Min(x0, x0 - side * 1.6f), 0f, front.z + w * 0.5f - 1.3f), new Vector3(Mathf.Max(x0, x0 - side * 1.6f), 0.3f, front.z + w * 0.5f + 1.3f), S.Wood);
            // a picket fence along the sidewalk, half fallen
            var fence = Fog(S.Wood);
            for (int k = 0; k < 9; k++)
            {
                if (rnd.NextDouble() < 0.25) continue;
                var pk = G.Prim(PrimitiveType.Cube, fence, Root, new Vector3(x0 - side * 2.4f, 0.5f, front.z + 0.6f + k * (w - 1.2f) / 8f), new Vector3(0.08f, 1f, 0.12f));
                pk.transform.rotation = Quaternion.Euler(rnd.NextDouble() < 0.2 ? 25f : 0f, 0f, (float)rnd.NextDouble() * 6f - 3f);
                Surfaces.Add((pk.GetComponent<Renderer>(), S.Wood));
            }
        }

        void Lamp(Vector3 at)
        {
            var pole = G.Prim(PrimitiveType.Cylinder, Fog(S.Metal), Root, at + Vector3.up * 2.6f, new Vector3(0.12f, 2.6f, 0.12f), true);
            Surfaces.Add((pole.GetComponent<Renderer>(), S.Metal));
            G.Prim(PrimitiveType.Sphere, G.Glow(new Color(0.55f, 0.45f, 0.3f)), Root, at + Vector3.up * 5.3f, new Vector3(0.35f, 0.25f, 0.35f));
        }

        void Diner()
        {
            float x0 = 10f, x1 = 26f, z0 = 52f, z1 = 72f, h = 4.4f;
            // walls with a door gap in the west wall at z 60..62
            B(new Vector3(x0, 0f, z0), new Vector3(x0 + 0.3f, h, 60f), S.Siding); B(new Vector3(x0, 0f, 62f), new Vector3(x0 + 0.3f, h, z1), S.Siding);
            B(new Vector3(x0, 2.6f, 60f), new Vector3(x0 + 0.3f, h, 62f), S.Siding);
            B(new Vector3(x1 - 0.3f, 0f, z0), new Vector3(x1, h, z1), S.Siding);
            B(new Vector3(x0, 0f, z0), new Vector3(x1, h, z0 + 0.3f), S.Siding); B(new Vector3(x0, 0f, z1 - 0.3f), new Vector3(x1, h, z1), S.Siding);
            B(new Vector3(x0, h, z0), new Vector3(x1, h + 0.3f, z1), S.Roof);
            B(new Vector3(x0 + 0.3f, 0f, z0 + 0.3f), new Vector3(x1 - 0.3f, 0.04f, z1 - 0.3f), S.Wood);
            // inside: wallpaper liner, counter, stools, booths, jukebox
            B(new Vector3(x1 - 0.35f, 0f, z0 + 0.3f), new Vector3(x1 - 0.3f, h, z1 - 0.3f), S.Wallpaper, false);
            B(new Vector3(18f, 0f, 55f), new Vector3(19.2f, 1.05f, 69f), S.Wood);
            for (int i = 0; i < 6; i++) G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.5f, 0.06f, 0.05f), 0.6f), Root, new Vector3(17.2f, 0.4f, 56f + i * 2.2f), new Vector3(0.45f, 0.4f, 0.45f), true);
            for (int i = 0; i < 3; i++)
            {
                float z = 54.5f + i * 5.5f;
                B(new Vector3(23f, 0f, z), new Vector3(25.7f, 0.75f, z + 2f), S.Wood);
                G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.45f, 0.05f, 0.04f), 0.5f), Root, new Vector3(24.5f, 0.55f, z - 0.4f), new Vector3(2.4f, 1.1f, 0.5f), true);
                // plates of food left out, grown over
                G.Prim(PrimitiveType.Cylinder, G.Solid(new Color(0.85f, 0.85f, 0.8f), 0.6f), Root, new Vector3(24f, 0.78f, z + 1f), new Vector3(0.3f, 0.01f, 0.3f));
                G.Prim(PrimitiveType.Sphere, G.Solid(new Color(0.2f, 0.28f, 0.18f), 0.2f), Root, new Vector3(24f, 0.82f, z + 1f), new Vector3(0.18f, 0.07f, 0.18f));
            }
            var juke = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.3f, 0.12f, 0.08f), 0.6f, 0.2f, new Color(0.4f, 0.15f, 0.05f)), Root, new Vector3(24.8f, 0.9f, 70.5f), new Vector3(1.1f, 1.8f, 0.8f), true);
            var neon = G.Text(Root, new Vector3(x0 - 0.05f, 3.4f, 61f), 0.04f, new Color(0.9f, 0.2f, 0.15f), "HALE'S DINER");
            neon.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var lg = new GameObject("DinerLight"); lg.transform.SetParent(Root, false); lg.transform.position = new Vector3(18f, 3.8f, 62f);
            DinerLight = lg.AddComponent<Light>(); DinerLight.type = LightType.Point; DinerLight.range = 14f; DinerLight.intensity = 2.2f; DinerLight.color = new Color(1f, 0.78f, 0.5f);
            G.Prim(PrimitiveType.Sphere, G.Glow(new Color(1f, 0.85f, 0.6f)), Root, lg.transform.position, Vector3.one * 0.3f);
            // the safe-room radio on the counter
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.25f, 0.2f, 0.15f), 0.4f), Root, new Vector3(18.6f, 1.2f, 64f), new Vector3(0.4f, 0.25f, 0.2f));
        }

        void HospitalGrounds()
        {
            // the gate: chained shut. Climb it.
            var iron = Fog(S.Metal);
            GateLeaf = new GameObject("GateLeaf").transform; GateLeaf.SetParent(Root, false); GateLeaf.position = new Vector3(-3f, 0f, 186f);
            for (float x = -42f; x <= 42f; x += 0.6f)
            {
                if (Mathf.Abs(x) > 3f && Mathf.Abs(x) < 3.4f) continue;
                var bar = G.Prim(PrimitiveType.Cube, iron, Root, new Vector3(x, 1.25f, 186f), new Vector3(0.05f, 2.5f, 0.05f));
                if (Mathf.Abs(x) < 3f) bar.transform.SetParent(GateLeaf, true);
                Surfaces.Add((bar.GetComponent<Renderer>(), S.Metal));
            }
            B(new Vector3(-42f, 2.4f, 185.95f), new Vector3(42f, 2.5f, 186.05f), S.Metal, false);
            B(new Vector3(-42f, 0.9f, 185.95f), new Vector3(42f, 1.0f, 186.05f), S.Metal, false);
            Wall(new Vector3(-45f, 0f, 185.8f), new Vector3(-3f, 2.55f, 186.2f)); Wall(new Vector3(3f, 0f, 185.8f), new Vector3(45f, 2.55f, 186.2f));
            var gc = GateLeaf.gameObject.AddComponent<BoxCollider>(); gc.center = new Vector3(3f, 1.27f, 0f); gc.size = new Vector3(6f, 2.55f, 0.4f);
            var chain = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.3f, 0.28f, 0.25f), 0.6f, 0.8f), Root, new Vector3(0f, 1.2f, 185.9f), new Vector3(0.5f, 0.35f, 0.08f));
            Climbable.Make(Root, new Bounds(new Vector3(0f, 1.4f, 186f), new Vector3(5.8f, 2.6f, 0.5f)), Vector3.forward);
            var sign = G.Text(Root, new Vector3(0f, 3.2f, 185.8f), 0.03f, new Color(0.7f, 0.68f, 0.6f), "ST. BRANNOCH HOSPITAL");
            sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            // the grounds: dead trees, an ambulance with its doors open, body bags
            var bark = G.Solid(new Color(0.08f, 0.07f, 0.06f), 0.2f);
            var rnd = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3((float)rnd.NextDouble() * 70f - 35f, 0f, 189f + (float)rnd.NextDouble() * 9f);
                if (Mathf.Abs(p.x) < 6f) continue;
                var tr = G.Prim(PrimitiveType.Cylinder, bark, Root, p + Vector3.up * 3f, new Vector3(0.3f, 3f, 0.3f), true);
                for (int k = 0; k < 4; k++) { var br = G.Prim(PrimitiveType.Cylinder, bark, tr.transform, new Vector3(0f, 0.2f + k * 0.18f, 0f), new Vector3(0.4f, 0.5f, 0.4f)); br.transform.localRotation = Quaternion.Euler(50f + k * 7f, k * 95f, 0f); }
            }
            var amb = new GameObject("Ambulance").transform; amb.SetParent(Root, false); amb.position = new Vector3(8f, 0f, 194f); amb.rotation = Quaternion.Euler(0f, 75f, 0f);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.8f, 0.8f, 0.78f), 0.5f), amb, new Vector3(0f, 1.3f, 0f), new Vector3(2.2f, 2.2f, 5.5f), true);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.5f, 0.05f, 0.04f), 0.5f), amb, new Vector3(0f, 1.6f, 0f), new Vector3(2.22f, 0.3f, 5.52f));
            G.Prim(PrimitiveType.Sphere, G.Glow(new Color(0.6f, 0.05f, 0.04f)), amb, new Vector3(0.6f, 2.5f, 2.4f), Vector3.one * 0.25f);
            var bag = G.Solid(new Color(0.05f, 0.05f, 0.06f), 0.85f);
            for (int i = 0; i < 3; i++) { var bg = G.Prim(PrimitiveType.Capsule, bag, Root, new Vector3(-6f + i * 1.1f, 0.18f, 193f + i * 0.4f), new Vector3(0.55f, 0.95f, 0.35f)); bg.transform.rotation = Quaternion.Euler(90f, 10f * i, 0f); }
        }

        void Hospital()
        {
            float x0 = -24f, x1 = 24f, z0 = 200f, z1 = 240f, h = 8f;
            // ---- outer shell (brick), with the chained front door gap at x -16..-12 and the 2nd-floor fire door at z 204..206
            B(new Vector3(x0, 0f, z0), new Vector3(-16f, h, z0 + 0.4f), S.Brick); B(new Vector3(-12f, 0f, z0), new Vector3(x1, h, z0 + 0.4f), S.Brick);
            B(new Vector3(-16f, 2.8f, z0), new Vector3(-12f, h, z0 + 0.4f), S.Brick);
            B(new Vector3(x0, 0f, z1 - 0.4f), new Vector3(x1, h, z1), S.Brick);
            B(new Vector3(x0, 0f, z0), new Vector3(x0 + 0.4f, h, z1), S.Brick);
            B(new Vector3(x1 - 0.4f, 0f, z0), new Vector3(x1, 4f, z1), S.Brick);
            B(new Vector3(x1 - 0.4f, 4f, z0), new Vector3(x1, h, 204f), S.Brick); B(new Vector3(x1 - 0.4f, 4f, 206f), new Vector3(x1, h, z1), S.Brick);
            B(new Vector3(x1 - 0.4f, 6.4f, 204f), new Vector3(x1, h, 206f), S.Brick);
            B(new Vector3(x0, h, z0), new Vector3(x1, h + 0.4f, z1), S.Roof);
            for (int i = 0; i < 12; i++)
                foreach (float y in new[] { 1.8f, 5.6f })
                {   // barred, black windows on the front
                    var w = G.Prim(PrimitiveType.Quad, G.Solid(new Color(0.02f, 0.02f, 0.025f), 0.95f), Root, new Vector3(-22f + i * 4f, y, z0 - 0.02f), new Vector3(1.4f, 1.8f, 1f));
                    w.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            FrontDoor = Door.Make(Root, new Vector3(-16f, 0f, 200.2f), new Vector3(-12f, 2.8f, 200.3f), true, "Chained shut from the inside.");
            FrontChains = G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.3f, 0.28f, 0.25f), 0.6f, 0.8f), Root, new Vector3(-14f, 1.3f, 200.05f), new Vector3(2.6f, 0.4f, 0.08f)).transform;
            // ---- fire escape: ladder up the east wall to the balcony and the fire door
            var steel = Fog(S.Metal);
            for (int r = 0; r < 14; r++) { var rung = G.Prim(PrimitiveType.Cylinder, steel, Root, new Vector3(24.5f, 0.4f + r * 0.3f, 205f), new Vector3(0.04f, 0.4f, 0.04f)); rung.transform.rotation = Quaternion.Euler(90f, 0f, 0f); Surfaces.Add((rung.GetComponent<Renderer>(), S.Metal)); }
            for (int s = -1; s <= 1; s += 2) G.Prim(PrimitiveType.Cube, steel, Root, new Vector3(24.5f, 2.2f, 205f + s * 0.4f), new Vector3(0.05f, 4.4f, 0.05f));
            Climbable.Make(Root, new Bounds(new Vector3(24.5f, 2.2f, 205f), new Vector3(0.4f, 4.4f, 0.9f)), Vector3.left);
            // balcony grate, with the hatch over the ladder
            B(new Vector3(24f, 3.85f, 202f), new Vector3(26.5f, 4f, 203.5f), S.Metal); B(new Vector3(24f, 3.85f, 206.5f), new Vector3(26.5f, 4f, 208f), S.Metal);
            B(new Vector3(26.4f, 4f, 202f), new Vector3(26.5f, 5f, 208f), S.Metal, false);
            // ---- 2nd floor stair room (safe room 2) and the ramp down
            B(new Vector3(16f, 3.7f, z0), new Vector3(24f, 4f, 208f), S.Tile);                   // landing floor
            B(new Vector3(16f, 0f, z0), new Vector3(16.3f, h, 222f), S.Tile);                    // stairwell west wall
            B(new Vector3(16f, 0f, 208f), new Vector3(18f, 4f, 218f), S.Tile);                   // under-stair fill
            B(new Vector3(22f, 0f, 208f), new Vector3(23.6f, 4f, 218f), S.Tile);
            var ramp = G.Prim(PrimitiveType.Cube, Fog(S.Tile), Root, new Vector3(20f, 1.85f, 213f), new Vector3(4f, 0.3f, 10.8f), true);
            ramp.transform.rotation = Quaternion.Euler(21.8f, 0f, 0f); Surfaces.Add((ramp.GetComponent<Renderer>(), S.Tile));
            Wall(new Vector3(17.95f, 4f, 208f), new Vector3(18f, 5.5f, 218f)); Wall(new Vector3(22f, 4f, 208f), new Vector3(22.05f, 5.5f, 218f));
            var lamp = new GameObject("SafeLamp"); lamp.transform.SetParent(Root, false); lamp.transform.position = new Vector3(19f, 5.3f, 202f);
            var sl = lamp.AddComponent<Light>(); sl.type = LightType.Point; sl.range = 7f; sl.intensity = 1.4f; sl.color = new Color(1f, 0.8f, 0.55f);
            G.Prim(PrimitiveType.Sphere, G.Glow(new Color(1f, 0.85f, 0.6f)), Root, lamp.transform.position, Vector3.one * 0.2f);
            G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.25f, 0.2f, 0.15f), 0.4f), Root, new Vector3(17f, 4.5f, 201f), new Vector3(0.4f, 0.25f, 0.2f));
            // ---- ground floor: ceiling, corridor, reception and wards
            B(new Vector3(x0, 4f, z0), new Vector3(16f, 4.3f, z1), S.Tile, false);
            B(new Vector3(16f, 4f, 218f), new Vector3(x1, 4.3f, z1), S.Tile, false);
            B(new Vector3(x0, 0f, z0), new Vector3(x1, 0.03f, z1), S.Tile);
            // corridor z 222..226: south wall with the reception doorway (x -14..-10); offices beyond are closed
            B(new Vector3(x0, 0f, 221.8f), new Vector3(-14f, 4f, 222f), S.Wallpaper); B(new Vector3(-10f, 0f, 221.8f), new Vector3(16f, 4f, 222f), S.Wallpaper);
            B(new Vector3(-14f, 2.6f, 221.8f), new Vector3(-10f, 4f, 222f), S.Wallpaper);
            B(new Vector3(-4f, 0f, z0), new Vector3(-3.8f, 4f, 221.8f), S.Wallpaper);          // reception's east wall
            // north wall: doors into Wards 1-4 and the Theatre
            float[] doorX = { -19f, -9f, 1f, 10f, 19f };
            float wx = x0;
            foreach (float dx in doorX)
            {
                B(new Vector3(wx, 0f, 226f), new Vector3(dx - 0.8f, 4f, 226.2f), S.Wallpaper);
                B(new Vector3(dx - 0.8f, 2.6f, 226f), new Vector3(dx + 0.8f, 4f, 226.2f), S.Wallpaper);
                wx = dx + 0.8f;
            }
            B(new Vector3(wx, 0f, 226f), new Vector3(x1, 4f, 226.2f), S.Wallpaper);
            foreach (float sx in new[] { -14f, -4f, 6f, 14f }) B(new Vector3(sx, 0f, 226.2f), new Vector3(sx + 0.2f, 4f, z1), S.Wallpaper);
            Ward4 = Door.Make(Root, new Vector3(9.2f, 0f, 226f), new Vector3(10.8f, 2.6f, 226.12f), true, "Locked.  WARD 4.");
            Theatre = Door.Make(Root, new Vector3(18.2f, 0f, 226f), new Vector3(19.8f, 2.6f, 226.12f), true, "OPERATING THEATRE.  It won't move.");
            // reception: desk, chairs
            B(new Vector3(-17f, 0f, 205f), new Vector3(-11f, 1.0f, 206.5f), S.Wood);
            for (int i = 0; i < 6; i++) G.Prim(PrimitiveType.Cube, G.Solid(new Color(0.2f, 0.25f, 0.22f), 0.4f), Root, new Vector3(-22f, 0.45f, 210f + i * 1.6f), new Vector3(0.6f, 0.9f, 0.6f), true);
            // wards: beds, IV stands, a body under a sheet
            float[] wardX = { -19f, -9f, 1f, 10f };
            var sheet = G.Tex("gown", new Color(0.85f, 0.85f, 0.82f), 1f, 0.3f);
            foreach (float cx in wardX)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 bp = new Vector3(cx + (k - 1) * 3f, 0f, 236f);
                    G.Prim(PrimitiveType.Cube, Fog(S.Metal), Root, bp + new Vector3(0f, 0.5f, 0f), new Vector3(1f, 0.15f, 2.1f), true);
                    G.Prim(PrimitiveType.Cube, sheet, Root, bp + new Vector3(0f, 0.65f, 0f), new Vector3(0.95f, 0.15f, 2f));
                    G.Prim(PrimitiveType.Cylinder, Fog(S.Metal), Root, bp + new Vector3(0.7f, 0.9f, -0.9f), new Vector3(0.03f, 0.9f, 0.03f));
                }
            // pacifiers everywhere on the hospital floors
            var prnd = new System.Random(12);
            for (int i = 0; i < 26; i++)
            {
                Vector3 at = i < 12 ? new Vector3(-22f + (float)prnd.NextDouble() * 44f, 0.04f, 222.5f + (float)prnd.NextDouble() * 3f)
                           : i < 20 ? new Vector3(-23f + (float)prnd.NextDouble() * 36f, 0.04f, 227f + (float)prnd.NextDouble() * 12f)
                                    : new Vector3(-23f + (float)prnd.NextDouble() * 18f, 0.04f, 201f + (float)prnd.NextDouble() * 20f);
                PilotDressing.Pacifier(Root, at, (float)prnd.NextDouble() * 360f);
            }
            // cots in the wards, some overturned
            var cot = Fog(S.Metal);
            for (int i = 0; i < 6; i++)
            {
                var c = G.Prim(PrimitiveType.Cube, cot, Root, new Vector3(-21f + i * 6.5f, 0.45f, 230f), new Vector3(0.6f, 0.4f, 0.95f), true);
                if (i % 2 == 1) c.transform.rotation = Quaternion.Euler(0f, 20f, 85f);
                Surfaces.Add((c.GetComponent<Renderer>(), S.Metal));
            }
            // corridor ceiling panels: real lights in a few, the rest glow and flicker
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = new Vector3(-21f + i * 6f, 3.95f, 224f);
                var pan = G.Prim(PrimitiveType.Cube, G.Glow(new Color(0.75f, 0.85f, 0.8f)), Root, p, new Vector3(1.2f, 0.05f, 0.5f));
                CeilingPanels.Add(pan.GetComponent<Renderer>());
                pan.AddComponent<Flicker>();
                if (i % 3 == 1)
                {
                    var lg = new GameObject("CorridorLight"); lg.transform.SetParent(Root, false); lg.transform.position = p - Vector3.up * 0.2f;
                    var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 7f; l.intensity = 1.1f; l.color = new Color(0.75f, 0.9f, 0.85f);
                    HospitalLights.Add(l); lg.AddComponent<Flicker>();
                }
            }
            // theatre: the operating table and lamp
            G.Prim(PrimitiveType.Cube, Fog(S.Metal), Root, new Vector3(19f, 0.9f, 234f), new Vector3(1f, 0.1f, 2.2f), true);
            G.Prim(PrimitiveType.Cylinder, Fog(S.Metal), Root, new Vector3(19f, 0.45f, 234f), new Vector3(0.3f, 0.45f, 0.3f));
            G.Prim(PrimitiveType.Cylinder, G.Glow(new Color(0.9f, 0.95f, 0.9f)), Root, new Vector3(19f, 3.6f, 234f), new Vector3(1.2f, 0.08f, 1.2f));
        }
    }

    /// A door you push open with your hand (left trigger) once it is unlocked.
    public class Door : MonoBehaviour
    {
        public bool Locked; public string LockedText; public bool IsOpen;
        Transform slab; float ang;
        public Vector3 Handle => slab.position;
        public static readonly List<Door> All = new List<Door>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public static Door Make(Transform parent, Vector3 a, Vector3 b, bool locked, string text)
        {
            var g = new GameObject("Door"); g.transform.SetParent(parent, false); g.transform.position = new Vector3(a.x, a.y, (a.z + b.z) * 0.5f);
            var d = g.AddComponent<Door>(); d.Locked = locked; d.LockedText = text;
            float w = b.x - a.x, h = b.y - a.y;
            d.slab = G.Prim(PrimitiveType.Cube, G.Tex("wood", new Color(0.55f, 0.5f, 0.45f), 1f, 0.3f), g.transform, new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(w, h, 0.08f), true).transform;
            G.Prim(PrimitiveType.Sphere, G.Solid(new Color(0.5f, 0.45f, 0.3f), 0.8f, 0.9f), d.slab, new Vector3(0.38f, 0f, -0.9f), new Vector3(0.05f, 0.03f, 0.8f));
            return d;
        }
        public void Open(bool slam = false)
        {
            if (IsOpen) return;
            IsOpen = true; Locked = false;
            Snd.At(slam ? "slam" : "door_creak", transform.position + Vector3.up, 1f, slam ? 0.8f : 1f, 25f);
        }
        public void Close(bool slam = true)
        {
            if (!IsOpen) return;
            IsOpen = false;
            Snd.At(slam ? "slam" : "door_creak", transform.position + Vector3.up, 1f, 1f, 30f);
        }
        void Update()
        {
            ang = Mathf.MoveTowards(ang, IsOpen ? 100f : 0f, Time.deltaTime * (IsOpen ? 70f : 300f));
            transform.localRotation = Quaternion.Euler(0f, -ang, 0f);
        }
        /// Hand on the door + left trigger.
        public static Door Touch(Vector3 hand, float range)
        {
            foreach (var d in All) if (!d.IsOpen && Vector3.Distance(hand, d.Handle) < range) return d;
            return null;
        }
    }

    /// Fluorescent panels and bulbs that stutter.
    public class Flicker : MonoBehaviour
    {
        Renderer r; Light l; float t; public bool Dead;
        void Start() { r = GetComponent<Renderer>(); l = GetComponent<Light>(); t = Random.value * 5f; }
        void Update()
        {
            t -= Time.deltaTime;
            if (Dead) { if (r) r.enabled = false; if (l) l.enabled = false; return; }
            if (t <= 0f)
            {
                t = Random.value < 0.85f ? Random.Range(1.5f, 6f) : Random.Range(0.03f, 0.12f);
                bool on = Random.value > 0.12f;
                if (r) r.enabled = on; if (l) l.enabled = on;
            }
        }
    }
}

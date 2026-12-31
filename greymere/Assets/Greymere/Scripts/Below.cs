using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Greymere
{
    /// THE SHIFT: the town turns into the Below around your body. Eight seconds, never skippable.
    /// 1 the radio dies, 3 s of silence  2 a bell, felt in your hands  3 water seeps up round your feet
    /// 4 the walls peel away in wet strips and the rot spreads outward from you  5 the bulbs burst, nearest last.
    public static class Below
    {
        public static bool Active;
        public static bool Running;
        static GameObject water;

        static Cubemap black;
        /// No sky reflections anywhere: wet surfaces only shine where a real light (your torch) hits them.
        public static void NoReflections()
        {
            if (black == null)
            {
                black = new Cubemap(4, TextureFormat.RGBA32, false);
                var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.black;
                for (int f = 0; f < 6; f++) black.SetPixels(px, (CubemapFace)f);
                black.Apply();
            }
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = black;
            RenderSettings.reflectionIntensity = 0f;
        }

        public static void Fog()
        {
            Active = false;
            NoReflections();
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.43f, 0.45f, 0.46f); RenderSettings.fogDensity = 0.06f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);
        }

        public static void Indoors(float dark)
        {
            RenderSettings.ambientLight = Color.Lerp(new Color(0.5f, 0.5f, 0.5f), new Color(0.035f, 0.04f, 0.045f), dark);
            RenderSettings.fogColor = Color.Lerp(new Color(0.43f, 0.45f, 0.46f), new Color(0.01f, 0.012f, 0.014f), dark);
            RenderSettings.fogDensity = Mathf.Lerp(0.055f, 0.09f, dark);
        }

        public static IEnumerator Shift(Vector3 centre)
        {
            Running = true;
            var town = Town.I; var p = Player.I;
            // 1. silence
            Player.RadioDead = true;
            Snd.Ambience("silence", 0f); Snd.Music(null);
            yield return new WaitForSeconds(3f);
            // 2. the bell
            Snd.Head("bell", 1f, 0.8f); GInput.Rumble(0.8f, 1.6f);
            Snd.Head("shift_rise", 0.9f);
            yield return new WaitForSeconds(0.8f);
            // 3. water seeps up through the floor
            if (water == null)
            {
                water = G.Prim(PrimitiveType.Quad, G.Solid(new Color(0.08f, 0.04f, 0.03f), 0.96f), town.Root, Vector3.zero, new Vector3(140f, 140f, 1f));
                water.name = "BelowWater"; water.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
            water.transform.position = new Vector3(centre.x, -0.05f, centre.z);
            // 4. the rot spreads outward from you
            var near = new List<(Renderer r, Town.S k, float d)>();
            foreach (var (r, k) in town.Surfaces) if (r != null) near.Add((r, k, Vector3.Distance(r.bounds.ClosestPoint(centre), centre)));
            near.Sort((a, b) => a.d.CompareTo(b.d));
            Peel(centre);
            float t = 0f; int idx = 0;
            var lights = new List<Light>(town.HospitalLights); lights.Sort((a, b) => Vector3.Distance(b.transform.position, centre).CompareTo(Vector3.Distance(a.transform.position, centre)));
            var panels = new List<Renderer>(town.CeilingPanels); panels.Sort((a, b) => Vector3.Distance(b.transform.position, centre).CompareTo(Vector3.Distance(a.transform.position, centre)));
            int li = 0, pi = 0;
            while (t < 4.4f)
            {
                t += Time.deltaTime;
                float reach = t / 4.4f * 30f;
                while (idx < near.Count && near[idx].d < reach) { var n = near[idx]; n.r.sharedMaterial = Town.Below(n.k); idx++; }
                // 5. bulbs burst one by one, the nearest last
                float k = t / 4.4f;
                while (pi < panels.Count && pi < k * panels.Count) { Pop(panels[pi].transform.position); var f = panels[pi].GetComponent<Flicker>(); if (f) f.Dead = true; pi++; }
                while (li < lights.Count && li < k * lights.Count) { var f = lights[li].GetComponent<Flicker>(); if (f) f.Dead = true; else lights[li].enabled = false; li++; }
                water.transform.position = new Vector3(centre.x, Mathf.Lerp(-0.05f, 0.12f, k), centre.z);
                RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, new Color(0.07f, 0.015f, 0.01f), Time.deltaTime * 1.2f);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.05f, 0.008f, 0.004f), Time.deltaTime * 1.2f);
                yield return null;
            }
            for (; idx < near.Count; idx++) near[idx].r.sharedMaterial = Town.Below(near[idx].k);
            foreach (var r in panels) { var f = r.GetComponent<Flicker>(); if (f) f.Dead = true; }
            Fx.Blood(0.4f); GInput.Rumble(1f, 0.4f);
            p.Flicker(2.5f);
            // the Below's own light: a red emergency beacon turning slowly in the corridor
            var al = new GameObject("Alarm"); al.transform.SetParent(town.Root, false); al.transform.position = new Vector3(2f, 3.6f, 224f);
            var l = al.AddComponent<Light>(); l.type = LightType.Spot; l.range = 18f; l.spotAngle = 55f; l.intensity = 5f; l.color = new Color(0.9f, 0.05f, 0.02f); l.renderMode = LightRenderMode.ForcePixel;
            al.AddComponent<Spin>();
            G.Prim(PrimitiveType.Sphere, G.Glow(new Color(0.8f, 0.03f, 0.02f)), town.Root, al.transform.position, Vector3.one * 0.25f);
            Snd.Ambience("amb_below", 0.9f);
            Player.RadioDead = false;
            Active = true; Running = false;
            FleshGrowth(town);
        }

        static void Pop(Vector3 at) { Snd.At("bulb_pop", at, 0.9f, Random.Range(0.9f, 1.15f), 20f); Fx.Splat(at, 0); }

        /// Wallpaper peeling off in long wet strips around you, as if something is skinning the walls.
        static void Peel(Vector3 c)
        {
            var mat = Town.Fog(Town.S.Wallpaper);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 0.9f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * (1.6f + i * 0.08f), 2.2f + (i % 4) * 0.4f, Mathf.Sin(a) * (1.6f + i * 0.08f));
                var s = G.Prim(PrimitiveType.Quad, mat, null, p, new Vector3(0.35f, 1.6f, 1f));
                s.GetComponent<Renderer>().sharedMaterial = mat;
                s.transform.rotation = Quaternion.LookRotation(p - c);
                s.AddComponent<Strip>().delay = i * 0.08f;
            }
        }

        /// In the Below, meat grows between the bricks and hangs from the ceiling.
        static void FleshGrowth(Town town)
        {
            var meat = G.Tex("flesh", Color.white, 1f, 0.85f);
            var rnd = new System.Random(8);
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = new Vector3(-22f + (float)rnd.NextDouble() * 44f, 3.9f, 222.5f + (float)rnd.NextDouble() * 3f);
                var b = G.MeshObj("Growth", G.Blob(300 + i, 0.8f, 10), meat, town.Root);
                b.transform.position = p; float s = 0.3f + (float)rnd.NextDouble() * 0.6f;
                b.transform.localScale = new Vector3(s, s * (1.5f + (float)rnd.NextDouble() * 2f), s);
                b.AddComponent<Breathe>();
            }
            // hooks and chains hanging in the corridor
            var iron = G.Tex("rust", Color.white, 1f, 0.6f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = new Vector3(-20f + i * 3.6f, 2.6f, 223.2f + (i % 3) * 0.9f);
                G.Prim(PrimitiveType.Cylinder, iron, town.Root, p + Vector3.up * 0.7f, new Vector3(0.02f, 0.7f, 0.02f));
                var hk = G.Prim(PrimitiveType.Cylinder, iron, town.Root, p, new Vector3(0.03f, 0.12f, 0.03f)); hk.transform.rotation = Quaternion.Euler(0f, 0f, 35f);
            }
        }

        /// The whole street outside, too (when you leave the hospital the Below has followed you).
        public static void ConvertAll()
        {
            foreach (var (r, k) in Town.I.Surfaces) if (r != null) r.sharedMaterial = Town.Below(k);
        }
    }

    public class Strip : MonoBehaviour
    {
        public float delay; float t; Vector3 p0; Quaternion r0;
        void Start() { p0 = transform.position; r0 = transform.rotation; }
        void Update()
        {
            t += Time.deltaTime; if (t < delay) return;
            float k = t - delay;
            transform.position = p0 + new Vector3(0f, -k * k * 2.2f, 0f) + transform.forward * -k * 0.4f;
            transform.rotation = r0 * Quaternion.Euler(k * 70f, Mathf.Sin(k * 3f) * 30f, k * 20f);
            if (k > 2.5f) Destroy(gameObject);
        }
    }

    public class Spin : MonoBehaviour { void Update() => transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World); }

    /// Slow pulsing, as if alive.
    public class Breathe : MonoBehaviour
    {
        Vector3 s0; float ph;
        void Start() { s0 = transform.localScale; ph = Random.value * 6f; }
        void Update() { float k = 1f + Mathf.Sin(Time.time * 1.3f + ph) * 0.06f; transform.localScale = new Vector3(s0.x * k, s0.y * (2f - k), s0.z * k); }
    }
}

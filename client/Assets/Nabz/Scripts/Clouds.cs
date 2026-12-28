using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Volumetric-looking clouds from painted cloud sprites (Resources/Clouds/puffs and storm, 2x2 sheets): one
    /// particle system per bank, every cloud a soft billboard that always faces you, held still in the sky.
    /// Much softer and cheaper than spheres; replaces the lumpy sphere clouds of the Cloud Kingdom.
    public static class Clouds
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Material Mat(string sheet)
        {
            if (mats.TryGetValue(sheet, out var m) && m != null) return m;
            var tex = Resources.Load<Texture2D>("Clouds/" + sheet);
            m = Gfx.Fade(Color.white);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            mats[sheet] = m;
            return m;
        }

        /// A bank of cloud billboards: each (position, size in metres, tint).
        public static ParticleSystem Bank(Transform parent, string sheet, IList<(Vector3 p, float size, Color tint)> clouds, string name = "CloudBank")
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1f;
            main.startLifetime = 1e7f; main.startSpeed = 0f; main.maxParticles = Mathf.Max(16, clouds.Count + 4);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 2; ts.numTilesY = 2;
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.99f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat(sheet);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.Facing;     // face the eye position, not the view plane: right for VR
            r.sortMode = ParticleSystemSortMode.Distance;
            r.maxParticleSize = 50f; r.minParticleSize = 0f;
            var rnd = new System.Random(clouds.Count * 31 + sheet.Length);
            foreach (var c in clouds)
            {
                var e = new ParticleSystem.EmitParams
                {
                    position = c.p, startSize = c.size, startColor = c.tint, startLifetime = 1e7f,
                    rotation = (float)rnd.NextDouble() * 20f - 10f, velocity = Vector3.zero, applyShapeToPosition = false
                };
                ps.Emit(e, 1);
            }
            ps.Play(); ps.Pause();          // hold them still in the sky
            return ps;
        }

        /// Blow a bank apart (a cloud wall at Mach 1): every cloud flies outward from the centre and fades.
        public static void Blast(ParticleSystem ps, Vector3 centre, Vector3 push)
        {
            if (ps == null) return;
            var arr = new ParticleSystem.Particle[ps.particleCount];
            int n = ps.GetParticles(arr);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = arr[i].position - centre; d.y *= 0.6f;
                arr[i].velocity = d.normalized * Random.Range(40f, 90f) + push;
                arr[i].remainingLifetime = Random.Range(1.6f, 2.6f);
                arr[i].startLifetime = 2.6f;
            }
            ps.SetParticles(arr, n);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
        }
    }
}

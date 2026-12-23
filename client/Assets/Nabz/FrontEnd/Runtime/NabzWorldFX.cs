using UnityEngine;

namespace Nabz.FrontEnd
{
    /// Builds the intro set: animated sky dome, stars, sea of clouds, floating isles, the Crown Gate, Zuzu and Nabz's streak.
    public class NabzWorldFX : MonoBehaviour
    {
        public Material skyMat;
        public ParticleSystem stars, clouds, motes, converge, burst;
        public Transform gate, zuzu, streak;
        public Renderer gateGlow, gateRing;
        Transform cam, skyDome;

        public static NabzWorldFX Create(Transform cam)
        {
            var w = new GameObject("NabzWorld").AddComponent<NabzWorldFX>();
            w.cam = cam;
            w.Build();
            return w;
        }

        void Build()
        {
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dome.GetComponent<Collider>());
            dome.name = "SkyDome";
            dome.transform.SetParent(transform, false);
            dome.transform.localScale = Vector3.one * 800f;
            skyMat = new Material(NabzRes.Sky);
            dome.GetComponent<MeshRenderer>().sharedMaterial = skyMat;
            skyDome = dome.transform;
            SetDawn(0f);

            stars = Particles("Stars", NabzRes.Dot, 900, 0f, new Vector2(0.25f, 0.9f), new Color(0.9f, 0.95f, 1f, 1f), 1000f);
            var sh = stars.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 300f; sh.radiusThickness = 0f;
            stars.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Burst(stars, 900);

            clouds = Particles("CloudSea", NabzRes.Dot, 260, 0f, new Vector2(35f, 80f), new Color(1f, 1f, 1f, 0.55f), 1000f);
            var cs = clouds.shape; cs.shapeType = ParticleSystemShapeType.Circle; cs.radius = 320f;
            clouds.transform.localPosition = new Vector3(0f, -28f, 0f);
            clouds.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var cv = clouds.velocityOverLifetime; cv.enabled = true; cv.space = ParticleSystemSimulationSpace.World; cv.z = new ParticleSystem.MinMaxCurve(-1.5f);
            cv.x = new ParticleSystem.MinMaxCurve(0f); cv.y = new ParticleSystem.MinMaxCurve(0f);
            Burst(clouds, 260);
            lastClouds = -1f; SetDawn(0f);

            motes = Particles("PollenMotes", NabzRes.Dot, 120, 6f, new Vector2(0.03f, 0.08f), new Color(1f, 0.9f, 0.6f, 0.9f), 12f);
            var ms = motes.shape; ms.shapeType = ParticleSystemShapeType.Sphere; ms.radius = 9f;
            var mn = motes.noise; mn.enabled = true; mn.strength = 0.4f; mn.frequency = 0.3f;
            var me = motes.emission; me.rateOverTime = 10f;
            motes.Stop();

            // floating isles around the horizon
            for (int i = 0; i < 9; i++)
            {
                float a = (i / 9f) * 360f + 20f, d = Random.Range(70f, 160f);
                var p = Quaternion.Euler(0f, a, 0f) * Vector3.forward * d + Vector3.up * Random.Range(-8f, 18f);
                Isle(p, Random.Range(8f, 18f));
            }

            // Crown Gate straight ahead
            gate = new GameObject("CrownGate").transform;
            gate.SetParent(transform, false);
            gate.localPosition = new Vector3(0f, 2.4f, 22f);
            var ring = new GameObject("Ring");
            ring.transform.SetParent(gate, false);
            ring.AddComponent<MeshFilter>().sharedMesh = Torus(4.2f, 0.32f, 64, 12);
            var rr = ring.AddComponent<MeshRenderer>();
            rr.sharedMaterial = NabzRes.Toon;
            Tint(rr, new Color(1f, 0.82f, 0.38f), new Color(0.35f, 0.22f, 0.02f));
            gateRing = rr;
            var glow = NabzRes.Quad(gate, "Glow", Vector3.zero, new Vector2(11.5f, 11.5f), new Material(NabzRes.Ring));
            gateGlow = glow.GetComponent<Renderer>();
            gateGlow.sharedMaterial.SetColor("_Color", new Color(1f, 0.75f, 0.3f, 0f));
            gate.localScale = Vector3.one * 0.001f;

            // Zuzu: pearl companion with teal glow and a sparkle trail
            zuzu = new GameObject("Zuzu").transform;
            zuzu.SetParent(transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(zuzu, false); body.transform.localScale = Vector3.one * 0.22f;
            var br = body.GetComponent<MeshRenderer>(); br.sharedMaterial = NabzRes.Toon; Tint(br, new Color(0.96f, 0.95f, 0.98f), new Color(0.05f, 0.08f, 0.1f));
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(zuzu, false); eye.transform.localPosition = new Vector3(0f, 0.02f, 0.1f); eye.transform.localScale = new Vector3(0.1f, 0.05f, 0.03f);
            var er = eye.GetComponent<MeshRenderer>(); er.sharedMaterial = NabzRes.Toon; Tint(er, new Color(0.1f, 0.9f, 0.85f), new Color(0.2f, 0.9f, 0.85f));
            NabzRes.Quad(zuzu, "Halo", Vector3.zero, new Vector2(0.7f, 0.7f), NabzRes.Tinted(NabzRes.Dot, new Color(0.3f, 1f, 0.9f, 0.55f))).AddComponent<NabzBillboard>();
            Trail(zuzu.gameObject, 0.08f, 0.6f, new Color(0.4f, 1f, 0.95f, 0.8f));
            zuzu.gameObject.SetActive(false);

            // Nabz's speed streak: coral scarf trail + teal sole glow
            streak = new GameObject("NabzStreak").transform;
            streak.SetParent(transform, false);
            NabzRes.Quad(streak, "Core", Vector3.zero, new Vector2(1.6f, 1.6f), NabzRes.Tinted(NabzRes.Dot, new Color(1f, 0.95f, 0.85f, 1f))).AddComponent<NabzBillboard>();
            Trail(streak.gameObject, 0.9f, 0.9f, new Color(1f, 0.45f, 0.35f, 1f));
            var sole = new GameObject("SoleTrail"); sole.transform.SetParent(streak, false); sole.transform.localPosition = Vector3.down * 0.5f;
            Trail(sole, 0.35f, 0.7f, new Color(0.2f, 1f, 0.9f, 1f));
            streak.gameObject.SetActive(false);

            converge = Particles("Converge", NabzRes.Dot, 400, 0f, new Vector2(0.05f, 0.14f), new Color(1f, 0.85f, 0.45f, 1f), 1.6f);
            var cvs = converge.shape; cvs.shapeType = ParticleSystemShapeType.Sphere; cvs.radius = 6f; cvs.radiusThickness = 0.3f;
            var cvl = converge.velocityOverLifetime; cvl.enabled = true; cvl.radial = new ParticleSystem.MinMaxCurve(-4.2f);
            var cvc = converge.colorOverLifetime; cvc.enabled = true; cvc.color = new ParticleSystem.MinMaxGradient(Fade(new Color(0.3f, 1f, 1f), new Color(1f, 0.85f, 0.4f)));
            converge.Stop();

            burst = Particles("Burst", NabzRes.Glint, 200, 0f, new Vector2(0.15f, 0.5f), new Color(1f, 0.85f, 0.45f, 1f), 1.4f);
            var bs = burst.shape; bs.shapeType = ParticleSystemShapeType.Sphere; bs.radius = 0.5f;
            var bm = burst.main; bm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 14f);
            var bc = burst.colorOverLifetime; bc.enabled = true; bc.color = new ParticleSystem.MinMaxGradient(Fade(new Color(1f, 0.9f, 0.5f), new Color(0.7f, 0.3f, 1f)));
            burst.Stop();
        }

        void LateUpdate() { if (cam && skyDome) skyDome.position = cam.position; }

        float lastStars = -1f, lastClouds = -1f;
        ParticleSystem.Particle[] buf;

        public void SetDawn(float d)
        {
            if (skyMat) skyMat.SetFloat("_Dawn", d);
            if (clouds) RefreshAlpha(clouds, Mathf.Lerp(0.1f, 0.55f, d), ref lastClouds);
        }
        public void FadeStars(float a) { RefreshAlpha(stars, a, ref lastStars); }

        void RefreshAlpha(ParticleSystem ps, float a, ref float last)
        {
            a = Mathf.Clamp01(a);
            if (Mathf.Abs(a - last) < 0.02f && !(a == 0f && last != 0f)) return;
            last = a;
            if (buf == null || buf.Length < ps.main.maxParticles) buf = new ParticleSystem.Particle[ps.main.maxParticles];
            int n = ps.GetParticles(buf);
            byte b = (byte)(255f * a);
            for (int i = 0; i < n; i++) { var c = buf[i].startColor; c.a = b; buf[i].startColor = c; }
            ps.SetParticles(buf, n);
        }

        public void BurstAt(Vector3 pos, int count) { burst.transform.position = pos; burst.Emit(count); }

        ParticleSystem Particles(string name, Material m, int max, float rate, Vector2 size, Color color, float life)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = max; main.startLifetime = life; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = true;
            var em = ps.emission; em.rateOverTime = rate;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        static void Burst(ParticleSystem ps, int n) { ps.Emit(n); }

        static Gradient Fade(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        void Isle(Vector3 p, float r)
        {
            var root = new GameObject("Isle").transform; root.SetParent(transform, false); root.localPosition = p;
            Prim(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(r * 2f, 0.8f, r * 2f), new Color(0.32f, 0.68f, 0.3f));
            Prim(PrimitiveType.Sphere, root, Vector3.down * r * 0.5f, new Vector3(r * 1.9f, r * 1.2f, r * 1.9f), new Color(0.78f, 0.62f, 0.42f));
            for (int k = 0; k < 4; k++)
            {
                Vector2 o = Random.insideUnitCircle * r * 0.6f; float h = Random.Range(3f, 6f);
                Prim(PrimitiveType.Cylinder, root, new Vector3(o.x, h * 0.5f, o.y), new Vector3(0.5f, h * 0.5f, 0.5f), new Color(0.45f, 0.3f, 0.16f));
                Prim(PrimitiveType.Sphere, root, new Vector3(o.x, h, o.y), Vector3.one * h * 0.8f, new Color(0.2f, 0.62f, 0.25f));
            }
            var fall = NabzRes.Quad(root, "Waterfall", new Vector3(r * 0.95f, -r * 0.9f, 0f), new Vector2(r * 0.35f, r * 2f), NabzRes.Tinted(NabzRes.Dot, new Color(0.8f, 0.95f, 1f, 0.35f)));
            fall.AddComponent<NabzBillboard>().yOnly = true;
            root.gameObject.AddComponent<NabzBob>();
        }

        void Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = NabzRes.Toon; Tint(r, c, Color.black);
        }

        public static void Tint(Renderer r, Color c, Color emission)
        {
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b); b.SetColor("_Color", c); b.SetColor("_Emission", emission); r.SetPropertyBlock(b);
        }

        static void Trail(GameObject go, float width, float time, Color c)
        {
            var t = go.AddComponent<TrailRenderer>();
            t.time = time; t.minVertexDistance = 0.05f;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(c.a, 0f), new GradientAlphaKey(0f, 1f) });
            t.colorGradient = g;
            t.sharedMaterial = NabzRes.Dot;
            t.alignment = LineAlignment.View;
        }

        static Mesh Torus(float R, float r, int seg, int side)
        {
            var v = new Vector3[(seg + 1) * (side + 1)]; var n = new Vector3[v.Length]; var tri = new int[seg * side * 6];
            int k = 0;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= side; j++)
                {
                    float b = j * Mathf.PI * 2f / side; var nn = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v[k] = c * R + nn * r; n[k] = nn; k++;
                }
            }
            k = 0;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + side + 1;
                    tri[k++] = a; tri[k++] = b; tri[k++] = a + 1; tri[k++] = a + 1; tri[k++] = b; tri[k++] = b + 1;
                }
            var m = new Mesh { name = "CrownGate" }; m.vertices = v; m.normals = n; m.triangles = tri; m.RecalculateBounds();
            return m;
        }
    }
}

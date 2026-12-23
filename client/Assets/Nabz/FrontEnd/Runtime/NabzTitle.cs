using System.Collections.Generic;
using UnityEngine;

namespace Nabz.FrontEnd
{
    /// The animated 3D title. Uses your Logo C PNG if present (Resources/NabzFX/NabzLogo.png), otherwise
    /// builds "NABZ / SKY RUNNER" lettering. Real depth: 14 stacked layers you can look around in VR, with a
    /// cyan/violet energy core in the extrusion, a gold bevel face, a shine sweep, reveal and star glints.
    public class NabzTitle : MonoBehaviour
    {
        [Range(0, 1)] public float reveal;
        [Range(0, 1)] public float energy;
        [Range(0, 1)] public float alpha = 1f;
        public bool glints;
        const int Layers = 14;
        const float LayerGap = 0.012f;

        Material mat;
        readonly List<Renderer> rends = new List<Renderer>();
        readonly List<float> layerOf = new List<float>();
        MaterialPropertyBlock mpb;
        Transform glintRoot;
        Vector2 faceMin, faceMax;
        readonly List<Glint> glintList = new List<Glint>();
        float shimmerT = -2f, nextShimmer = 0.5f, sway;
        [HideInInspector] public Vector3 basePos;

        class Glint { public Transform t; public float life, dur, wait, size; }

        public static NabzTitle Create(Transform parent, Vector3 pos, float width)
        {
            var go = new GameObject("NabzTitle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<NabzTitle>();
            t.Build(width);
            return t;
        }

        void Build(float width)
        {
            mpb = new MaterialPropertyBlock();
            basePos = transform.localPosition;
            if (NabzRes.Logo)
            {
                mat = new Material(NabzRes.Gold) { mainTexture = NabzRes.Logo };
                mat.SetFloat("_UseTexColor", 1f);
                float h = width * NabzRes.Logo.height / Mathf.Max(1f, NabzRes.Logo.width);
                for (int i = Layers - 1; i >= 0; i--)
                {
                    var q = NabzRes.Quad(transform, "LogoLayer" + i, new Vector3(0f, 0f, i * LayerGap), new Vector2(width, h), mat);
                    Add(q.GetComponent<Renderer>(), i / (float)(Layers - 1), new Vector4(-0.5f, 0.5f, -0.5f, 0.5f));
                }
                faceMin = new Vector2(-width * 0.5f, -h * 0.5f); faceMax = -faceMin;

                // Title emblem: Nabz flying out of the gold Crown Gate, behind and above the logo
                var emblem = Resources.Load<Texture2D>("NabzFX/NabzEmblem");
                if (emblem)
                {
                    var em = new Material(NabzRes.Gold) { mainTexture = emblem };
                    em.SetFloat("_UseTexColor", 1f);
                    float es = width * 0.78f;
                    var eq = NabzRes.Quad(transform, "Emblem", new Vector3(0f, h * 0.62f, Layers * LayerGap + 0.04f), new Vector2(es, es), em);
                    Add(eq.GetComponent<Renderer>(), 0f, new Vector4(-0.5f, 0.5f, -0.5f, 0.5f));
                    faceMax = new Vector2(faceMax.x, h * 0.62f + es * 0.5f);
                }
            }
            else
            {
                mat = NabzRes.FontMat(NabzRes.Gold);
                mat.SetFloat("_UseTexColor", 0f);
                float big = width * 0.36f, small = width * 0.12f;
                for (int i = Layers - 1; i >= 0; i--)
                {
                    var layer = new GameObject("Layer" + i).transform;
                    layer.SetParent(transform, false);
                    layer.localPosition = new Vector3(0f, 0f, i * LayerGap);
                    var a = NabzRes.MakeText(layer, "NABZ", new Vector3(0f, small * 0.6f, 0f), big, Color.white, mat);
                    var b = NabzRes.MakeText(layer, "SKY  RUNNER", new Vector3(0f, -big * 0.55f, 0f), small, Color.white, mat);
                    a.fontStyle = FontStyle.Bold; b.fontStyle = FontStyle.Bold;
                    float lf = i / (float)(Layers - 1);
                    Add(a.GetComponent<Renderer>(), lf, Vector4.zero);
                    Add(b.GetComponent<Renderer>(), lf, Vector4.zero);
                }
                faceMin = new Vector2(-width * 0.5f, -big * 0.9f); faceMax = new Vector2(width * 0.5f, big * 0.75f);
            }
            glintRoot = new GameObject("Glints").transform;
            glintRoot.SetParent(transform, false);
            glintRoot.localPosition = new Vector3(0f, 0f, -0.03f);
            for (int i = 0; i < 7; i++)
            {
                var q = NabzRes.Quad(glintRoot, "Glint", Vector3.zero, Vector2.one, NabzRes.Glint);
                q.SetActive(false);
                glintList.Add(new Glint { t = q.transform, wait = Random.Range(0.2f, 1.5f) });
            }
        }

        void Add(Renderer r, float layer, Vector4 bounds)
        {
            rends.Add(r); layerOf.Add(layer);
            r.GetPropertyBlock(mpb);
            mpb.SetFloat("_Layer", layer);
            if (bounds != Vector4.zero) mpb.SetVector("_Bounds", bounds);
            r.SetPropertyBlock(mpb);
            // back layers draw first so the gold face always sits on top of its glowing extrusion
            r.sortingOrder = Mathf.RoundToInt((1f - layer) * 20f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            // shine sweep every ~3.5 s once revealed
            if (reveal > 0.98f)
            {
                nextShimmer -= dt;
                if (nextShimmer <= 0f) { shimmerT = -0.4f; nextShimmer = 3.5f; if (NabzAudio.I) NabzAudio.I.Play("sparkle", 0.25f); }
            }
            shimmerT += dt * 1.4f;
            mat.SetFloat("_Reveal", reveal);
            mat.SetFloat("_Energy", energy);
            mat.SetFloat("_Alpha", alpha);
            mat.SetFloat("_Shimmer", shimmerT);
            // text meshes rebuild their bounds lazily, so refresh them each frame (cheap: ~28 renderers)
            for (int i = 0; i < rends.Count; i++)
            {
                var r = rends[i];
                if (!(r is MeshRenderer) || NabzRes.Logo) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                var b = mf.sharedMesh.bounds;
                r.GetPropertyBlock(mpb);
                mpb.SetVector("_Bounds", new Vector4(b.min.x, b.max.x, b.min.y, b.max.y));
                r.SetPropertyBlock(mpb);
            }
            // gentle float and sway so the depth reads in VR
            sway += dt;
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(sway * 0.9f) * 0.04f;
            transform.localRotation = Quaternion.Euler(Mathf.Sin(sway * 0.6f) * 1.5f, Mathf.Sin(sway * 0.45f) * 4f, 0f);
            UpdateGlints(dt);
        }

        void UpdateGlints(float dt)
        {
            foreach (var g in glintList)
            {
                if (g.life > 0f)
                {
                    g.life -= dt;
                    float k = 1f - g.life / g.dur;
                    float s = Mathf.Sin(k * Mathf.PI) * g.size;
                    g.t.localScale = new Vector3(s, s, 1f);
                    g.t.localRotation = Quaternion.Euler(0f, 0f, k * 90f);
                    if (g.life <= 0f) { g.t.gameObject.SetActive(false); g.wait = Random.Range(0.25f, 1.6f); }
                    continue;
                }
                if (!glints || alpha < 0.5f) continue;
                g.wait -= dt;
                if (g.wait > 0f) continue;
                g.dur = g.life = Random.Range(0.35f, 0.6f);
                g.size = Random.Range(0.18f, 0.42f) * (faceMax.x - faceMin.x) / 3.6f;
                g.t.localPosition = new Vector3(Random.Range(faceMin.x, faceMax.x) * 0.92f, Random.Range(faceMin.y, faceMax.y) * 0.8f, 0f);
                g.t.gameObject.SetActive(true);
                if (Random.value < 0.35f && NabzAudio.I) NabzAudio.I.Play("sparkle", 0.12f);
            }
        }

        public Vector3 FaceWorldPoint(float u, float v)
        {
            return transform.TransformPoint(new Vector3(Mathf.Lerp(faceMin.x, faceMax.x, u), Mathf.Lerp(faceMin.y, faceMax.y, v), 0f));
        }
    }
}

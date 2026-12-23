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
        const float LayerGap = 0.02f;
        const int Slices = 12;
        readonly List<Transform> slices = new List<Transform>();
        Transform emblemT; Vector3 emblemBase; float logoH, popT = -1f;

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
                // The logo is cut into vertical slices that bounce in a rolling wave, left to right,
                // so the whole wordmark jumps and squashes like a cartoon title. Every slice keeps all its depth layers.
                float du = 1f / Slices;
                for (int sIdx = 0; sIdx < Slices; sIdx++)
                {
                    float u0 = sIdx * du;
                    var slice = new GameObject("Slice" + sIdx).transform;
                    slice.SetParent(transform, false);
                    slice.localPosition = new Vector3((u0 + du * 0.5f - 0.5f) * width, 0f, 0f);
                    slices.Add(slice);
                    for (int i = Layers - 1; i >= 0; i--)
                    {
                        var q = NabzRes.Quad(slice, "L" + i, new Vector3(0f, 0f, i * LayerGap), new Vector2(width * du * 1.002f, h), mat);
                        var mf = q.GetComponent<MeshFilter>();
                        var m = Instantiate(mf.sharedMesh);
                        var uv = m.uv;
                        for (int k = 0; k < uv.Length; k++) uv[k].x = u0 + uv[k].x * du;
                        m.uv = uv; mf.sharedMesh = m;
                        Add(q.GetComponent<Renderer>(), i / (float)(Layers - 1), new Vector4(-0.5f - u0 / du, -0.5f + (1f - u0) / du, -0.5f, 0.5f));
                    }
                }
                faceMin = new Vector2(-width * 0.5f, -h * 0.5f); faceMax = -faceMin;
                logoH = h;

                // Nabz bursts out of the gold Crown Gate in front of the wordmark
                var emblem = Resources.Load<Texture2D>("NabzFX/NabzEmblem");
                if (emblem)
                {
                    var em = new Material(NabzRes.Gold) { mainTexture = emblem };
                    em.SetFloat("_UseTexColor", 1f);
                    float es = width * 0.42f;
                    emblemT = new GameObject("EmblemPivot").transform;
                    emblemT.SetParent(transform, false);
                    emblemBase = new Vector3(0f, h * 0.5f + es * 0.36f, -0.05f);
                    emblemT.localPosition = emblemBase;
                    var eq = NabzRes.Quad(emblemT, "Emblem", Vector3.zero, new Vector2(es, es), em);
                    Add(eq.GetComponent<Renderer>(), 0f, new Vector4(-0.5f, 0.5f, -0.5f, 0.5f));
                    eq.GetComponent<Renderer>().sortingOrder = 40;
                    faceMax = new Vector2(faceMax.x, emblemBase.y + es * 0.5f);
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
            sway += dt;
            // the wordmark bounces in a rolling wave, with squash and stretch on every landing
            for (int i = 0; i < slices.Count; i++)
            {
                float ph = sway * 3.2f - i * 0.42f;
                float hop = Mathf.Max(0f, Mathf.Sin(ph));
                float squash = 1f - Mathf.Max(0f, -Mathf.Sin(ph)) * 0.12f;
                var sl = slices[i];
                var lp = sl.localPosition; lp.y = hop * hop * logoH * 0.13f * reveal; sl.localPosition = lp;
                sl.localScale = new Vector3(1f + (1f - squash) * 0.6f, Mathf.Lerp(1f, squash, reveal) * (1f + hop * 0.05f), 1f);
                sl.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(ph) * 2.5f * reveal);
            }
            // Nabz pops out: overshoot towards you, settle, then a heroic hover and wobble
            if (emblemT)
            {
                if (reveal > 0.6f && popT < 0f) { popT = 0f; if (NabzAudio.I) NabzAudio.I.Play("boom", 0.35f); }
                if (popT >= 0f) popT += dt;
                float k = popT < 0f ? 0f : Mathf.Clamp01(popT / 0.9f);
                float over = k <= 0f ? 0f : 1f + Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * 0.45f;
                emblemT.localScale = Vector3.one * over * (1f + Mathf.Sin(sway * 2.4f) * 0.03f);
                emblemT.localPosition = emblemBase + new Vector3(0f, Mathf.Sin(sway * 1.7f) * 0.06f, -Mathf.Lerp(0f, 0.55f, Mathf.Sin(Mathf.Min(k, 1f) * Mathf.PI * 0.5f)));
                emblemT.localRotation = Quaternion.Euler(0f, Mathf.Sin(sway * 0.9f) * 8f, Mathf.Sin(sway * 1.3f) * 4f);
            }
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

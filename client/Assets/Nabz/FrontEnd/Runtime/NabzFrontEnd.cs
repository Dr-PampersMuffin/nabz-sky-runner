using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nabz.FrontEnd
{
    /// Boots before your first scene runs, hides it, and plays: intro cinematic -> animated title -> menu.
    /// PLAY reloads your gameplay scene fresh. Nothing to wire up: drop the folder in Assets and build.
    /// To disable: add an empty text file Resources/NabzFX/DISABLE_FRONTEND.txt
    public class NabzFrontEnd : MonoBehaviour
    {
        public static NabzFrontEnd I;
        static bool booted;
        enum Phase { Intro, Title, Menu, Leaving }

        readonly List<GameObject> hidden = new List<GameObject>();
        int returnScene;
        Phase phase = Phase.Intro;
        float t, prevT, leaveT, titleMoveT = -1f;
        Transform rig, offset;
        public Transform Cam { get; private set; }
        public Transform RightHand { get; private set; }
        public LineRenderer Ray { get; private set; }
        Material faderMat;
        Color fadeColor = Color.black;
        float fade = 1f;
        NabzWorldFX world;
        NabzTitle title;
        NabzMenu menu;
        TextMesh prompt, subtitle;
        Vector3 titleFrom, titleTo = new Vector3(0f, 4.4f, 11f);
        float headY = 1.6f;
        const float IntroEnd = 14.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (booted) return;
            booted = true;
            if (Resources.Load<TextAsset>("NabzFX/DISABLE_FRONTEND") != null) return;
            if (Application.isEditor && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-runTests") >= 0) return;   // automated playtest drives the ride directly
            if (!NabzRes.Load()) return;
            var scene = SceneManager.GetActiveScene();
            var fe = new GameObject("NabzFrontEnd").AddComponent<NabzFrontEnd>();
            fe.returnScene = scene.buildIndex;
            foreach (var go in scene.GetRootGameObjects())
                if (go != fe.gameObject && go.activeSelf) { go.SetActive(false); fe.hidden.Add(go); }
            Debug.Log("[NABZ] Front end started, gameplay scene '" + scene.name + "' paused (" + fe.hidden.Count + " roots)");
        }

        void Awake()
        {
            I = this;
            BuildRig();
            world = NabzWorldFX.Create(Cam);
            world.transform.SetParent(transform, false);
            if (NabzAudio.MusicOverride == null) NabzAudio.MusicOverride = Resources.Load<AudioClip>("Music/music_menu");   // original menu theme
            NabzAudio.Create(transform);
            title = NabzTitle.Create(transform, new Vector3(0f, 2.2f, 7.5f), 11.5f);   // edge to edge in view
            title.reveal = 0f; title.alpha = 0f; title.energy = 0f;
            var textMat = NabzRes.FontMat(NabzRes.Text);
            subtitle = NabzRes.MakeText(transform, "", new Vector3(0f, 1.2f, 3.2f), 0.085f, new Color(1f, 1f, 1f, 0.95f), textMat);
            prompt = NabzRes.MakeText(transform, "PRESS  A  OR  TRIGGER", new Vector3(0f, 1.3f, 4.6f), 0.13f, new Color(1f, 0.85f, 0.4f), textMat);
            prompt.gameObject.SetActive(false);
            NabzDiagnostics.Create(transform, Cam);
            if (NabzSettings.IntroSeen) subtitle.text = "";
        }

        void BuildRig()
        {
            rig = new GameObject("NabzRig").transform;
            rig.SetParent(transform, false);
            offset = new GameObject("CameraOffset").transform;
            offset.SetParent(rig, false);
            if (NabzSettings.Seated) offset.localPosition = new Vector3(0f, 0.45f, 0f);
            var camGO = new GameObject("NabzCamera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(offset, false);
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 1200f;
            camGO.AddComponent<AudioListener>();
            var head = camGO.AddComponent<NabzHeadTracker>();
            Cam = camGO.transform;
            Transform Hand(string n, Color c)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(h.GetComponent<Collider>());
                h.name = n; h.transform.SetParent(offset, false); h.transform.localScale = new Vector3(0.07f, 0.05f, 0.1f);
                var r = h.GetComponent<MeshRenderer>(); r.sharedMaterial = NabzRes.Toon;
                NabzWorldFX.Tint(r, c, new Color(0.05f, 0.25f, 0.3f));
                return h.transform;
            }
            head.leftHand = Hand("LeftGlove", new Color(0.1f, 0.14f, 0.32f));
            head.rightHand = RightHand = Hand("RightGlove", new Color(0.1f, 0.14f, 0.32f));
            var rayGO = new GameObject("Ray");
            rayGO.transform.SetParent(RightHand, false);
            Ray = rayGO.AddComponent<LineRenderer>();
            Ray.useWorldSpace = true; Ray.positionCount = 2;
            Ray.startWidth = 0.008f; Ray.endWidth = 0.002f;
            Ray.sharedMaterial = NabzRes.Tinted(NabzRes.Dot, new Color(0.4f, 1f, 1f, 0.9f));
            Ray.enabled = false;
            var f = NabzRes.Quad(Cam, "Fader", new Vector3(0f, 0f, 0.12f), new Vector2(1.2f, 1.2f), faderMat = NabzRes.Tinted(NabzRes.Text, Color.black));
            f.GetComponent<Renderer>().sortingOrder = 1000;
        }

        bool At(float time) => prevT < time && t >= time;
        static float Ramp(float x, float a, float b) => Mathf.Clamp01((x - a) / (b - a));
        static float Smooth(float x) => x * x * (3f - 2f * x);

        void Update()
        {
            NabzInput.Tick();
            float dt = Time.deltaTime;
            switch (phase)
            {
                case Phase.Intro: UpdateIntro(dt); break;
                case Phase.Title:
                    prompt.color = new Color(1f, 0.85f, 0.4f, 0.55f + 0.45f * Mathf.Sin(Time.time * 3f));
                    if (NabzInput.ADown || NabzInput.TriggerDown) GoMenu();
                    break;
                case Phase.Menu: break;
                case Phase.Leaving:
                    leaveT += dt;
                    fade = Mathf.Clamp01(leaveT / 0.8f);
                    if (leaveT > 1.0f) { leaveT = -999f; SceneManager.LoadScene(returnScene); }
                    break;
            }
            if (titleMoveT >= 0f)
            {
                titleMoveT = Mathf.Min(1f, titleMoveT + dt / 0.9f);
                float k = Smooth(titleMoveT);
                title.basePos = Vector3.Lerp(titleFrom, titleTo, k);
                title.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
                if (titleMoveT >= 1f) titleMoveT = -1f;
            }
            var c = fadeColor; c.a = fade;
            faderMat.SetColor("_Color", c);
        }

        void UpdateIntro(float dt)
        {
            prevT = t; t += dt;
            if (t > 1.2f && (NabzInput.ADown || NabzInput.TriggerDown)) { SkipIntro(); return; }
            var au = NabzAudio.I;
            Vector3 headPos = Cam.position;

            // 0-3 s: black, heartbeat, then the night sky fades in
            if (At(0.2f) || At(1.1f) || At(2.0f)) { au.Play("heart", 0.9f); NabzInput.Haptic(true, 0.35f, 0.08f); NabzInput.Haptic(false, 0.35f, 0.08f); }
            fade = t < 0.6f ? 1f : 1f - Smooth(Ramp(t, 0.6f, 2.6f));
            if (At(1.0f)) subtitle.text = "The Sky Isles are losing their light...";
            if (At(4.6f)) subtitle.text = "";

            // 2.5-7 s: dawn breaks, stars fade, music begins
            if (t < 10.4f) world.SetDawn(0.55f * Smooth(Ramp(t, 2.5f, 7f)));
            world.FadeStars(1f - Ramp(t, 3f, 8f));
            if (At(2.6f)) au.StartMusic(0.35f);
            if (At(6f)) world.motes.Play();

            // 4-5 s: the Crown Gate ignites
            if (At(4f)) { au.Play("chime", 0.6f); world.BurstAt(world.gate.position, 60); }
            float gk = Ramp(t, 4f, 5f);
            world.gate.localScale = Vector3.one * Mathf.Max(0.001f, BackOut(gk));
            world.gateGlow.sharedMaterial.SetColor("_Color", new Color(1f, 0.75f, 0.3f, gk * (0.55f + 0.25f * Mathf.Sin(t * 3f))));

            // 5-9 s: Zuzu loops around you and settles at your side
            if (At(5f)) { world.zuzu.gameObject.SetActive(true); au.Play("zuzu", 0.7f); subtitle.text = "ZUZU:  Nabz! The Crown Gates are waking up!"; }
            if (At(8.8f)) subtitle.text = "";
            if (t >= 5f)
            {
                float zk = Smooth(Ramp(t, 5f, 9f));
                float ang = Mathf.Lerp(150f, 380f, zk) * Mathf.Deg2Rad;
                float rad = Mathf.Lerp(6f, 1.9f, zk);
                Vector3 orbit = new Vector3(Mathf.Sin(ang) * rad, Mathf.Sin(zk * Mathf.PI * 2f) * 0.4f - 0.1f, Mathf.Cos(ang) * rad);
                world.zuzu.position = headPos + orbit;
                Vector3 look = Cam.position - world.zuzu.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) world.zuzu.rotation = Quaternion.LookRotation(look);
                if (At(7f)) au.Play("zuzu", 0.5f);
            }

            // 9.6-11 s: Nabz blasts through the gate and past you
            if (At(9.6f)) { au.Play("whoosh", 0.9f); world.streak.gameObject.SetActive(true); }
            if (t >= 9.6f && t <= 11.2f)
            {
                float sk = Ramp(t, 9.6f, 11.0f);
                Vector3 p0 = new Vector3(0f, 2.6f, 90f), p1 = new Vector3(0f, 2.4f, 22f), p2 = new Vector3(-3.4f, 1.9f, 0f), p3 = new Vector3(-8f, 6f, -40f);
                world.streak.localPosition = sk < 0.45f ? Vector3.Lerp(p0, p1, sk / 0.45f)
                                         : sk < 0.7f ? Vector3.Lerp(p1, p2, (sk - 0.45f) / 0.25f)
                                         : Vector3.Lerp(p2, p3, (sk - 0.7f) / 0.3f);
            }
            if (At(10.3f))
            {
                au.Play("boom", 0.9f); world.BurstAt(world.gate.position, 120);
                NabzInput.Haptic(true, 0.9f, 0.35f); NabzInput.Haptic(false, 0.9f, 0.35f);
                fadeColor = Color.white;
            }
            if (t >= 10.3f && t < 11.2f) { fade = 0.35f * (1f - Ramp(t, 10.3f, 11.0f)); world.SetDawn(Mathf.Lerp(0.55f, 1f, Smooth(Ramp(t, 10.3f, 11.2f)))); }
            if (At(11.2f)) { fade = 0f; fadeColor = Color.black; world.SetDawn(1f); world.streak.gameObject.SetActive(false); }

            // 11-14 s: golden energy converges and the 3D title assembles
            if (At(11.0f)) { world.converge.transform.position = title.transform.position; world.converge.Emit(380); }
            title.alpha = Smooth(Ramp(t, 11.6f, 12.1f));
            title.reveal = Smooth(Ramp(t, 11.7f, 13.6f));
            title.energy = Smooth(Ramp(t, 12.2f, 13.8f));
            if (At(11.7f)) au.FadeMusic(0.55f);
            if (At(13.6f)) { au.Play("chime", 0.8f); world.BurstAt(title.FaceWorldPoint(0.5f, 0.5f), 90); title.glints = true; }
            if (t >= IntroEnd) EnterTitle();
        }

        static float BackOut(float x)
        {
            if (x <= 0f) return 0f;
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        void SkipIntro()
        {
            fade = 0f; fadeColor = Color.black;
            world.SetDawn(1f); world.FadeStars(0f);
            world.gate.localScale = Vector3.one;
            world.gateGlow.sharedMaterial.SetColor("_Color", new Color(1f, 0.75f, 0.3f, 0.6f));
            world.zuzu.gameObject.SetActive(true);
            world.zuzu.position = new Vector3(Cam.position.x + 0.9f, headY - 0.1f, Cam.position.z + 1.7f);
            world.streak.gameObject.SetActive(false);
            if (!world.motes.isPlaying) world.motes.Play();
            subtitle.text = "";
            title.alpha = 1f; title.reveal = 1f; title.energy = 1f; title.glints = true;
            NabzAudio.I.StartMusic(0.55f);
            NabzAudio.I.Play("chime", 0.6f);
            EnterTitle();
        }

        void EnterTitle()
        {
            phase = Phase.Title;
            NabzSettings.IntroSeen = true;
            prompt.gameObject.SetActive(true);
            headY = Mathf.Clamp(NabzHeadTracker.HeadTracked ? Cam.position.y : 1.6f, 0.9f, 2.1f);
        }

        void GoMenu()
        {
            phase = Phase.Menu;
            prompt.gameObject.SetActive(false);
            NabzAudio.I.Play("select", 0.7f);
            titleFrom = title.basePos; titleMoveT = 0f;
            menu = NabzMenu.Create(this, new Vector3(Cam.position.x, headY - 0.15f, Cam.position.z), Quaternion.LookRotation(Vector3.forward));
        }

        public void Play()
        {
            if (phase == Phase.Leaving) return;
            phase = Phase.Leaving; leaveT = 0f; fadeColor = Color.black;
            NabzAudio.I.Play("boom", 0.6f);
            NabzAudio.I.FadeMusic(0f);
            Debug.Log("[NABZ] PLAY -> loading scene index " + returnScene + " with comfort " + NabzSettings.Comfort);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

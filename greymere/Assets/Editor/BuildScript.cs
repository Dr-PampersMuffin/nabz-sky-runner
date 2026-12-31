using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;

/// GREYMERE build for Meta Quest 3 (Android, OpenXR, Vulkan, IL2CPP ARM64).
/// Run by .github/workflows/greymere.yml through game-ci:  -executeMethod BuildScript.BuildQuest
public static class BuildScript
{
    const string AppId = "world.embur.greymere";
    const string ScenePath = "Assets/Greymere/Scenes/Main.unity";
    const string SettingsDir = "Assets/Greymere/Settings";
    const string ShaderRefDir = "Assets/Greymere/Resources/ShaderRefs";

    static readonly string[] RuntimeShaders =
    {
        "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit",
        "Skybox/Procedural", "Skybox/Panoramic", "GUI/Text Shader",
    };

    public static void BuildQuest()
    {
        try
        {
            string version = Arg("-appVersion", "0.1.0");
            int code = int.Parse(Arg("-versionCode", "1"));
            string outPath = Arg("-customBuildPath", "build/Android/greymere.apk");
            if (!outPath.EndsWith(".apk")) outPath = Path.Combine(outPath, "greymere.apk");

            EnsureUrp();
            EnsureShaderRefs();
            EnsureKeepers();
            EnsureXR();
            EnsureScene();
            ConfigurePlayer(version, code);
            AssetDatabase.SaveAssets();

            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var errs = new System.Text.StringBuilder();
            Application.LogCallback grab = (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception) errs.AppendLine(type + ": " + msg + "\n" + st); };
            Application.logMessageReceived += grab;
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Application.logMessageReceived -= grab;
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) errs.AppendLine("[" + step.name + "] " + m.content);
            File.WriteAllText("ci-build.txt", $"result {report.summary.result}  size {report.summary.totalSize / (1024 * 1024)} MB  errors {report.summary.totalErrors}\n" + errs);
            Debug.Log($"[Build] result {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors -> {outPath}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception e)
        {
            Debug.LogError("[Build] failed: " + e);
            try { File.AppendAllText("ci-build.txt", "EXCEPTION " + e + "\n"); } catch { }
            EditorApplication.Exit(1);
        }
    }


    /// Pass 1 (separate Unity launch, before the real build): switch the input backend to the Input System +
    /// legacy ("Both"). OpenXR on Quest needs the Input System for head tracking and controllers. The switch only
    /// takes effect for the next launch, which is why it cannot happen inside BuildQuest.
    public static void Prepare()
    {
        try
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            var so = new SerializedObject(ps[0]);
            var ih = so.FindProperty("activeInputHandler");
            Debug.Log("[Prepare] input handler was " + ih.intValue);
            ih.intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("[Prepare] failed: " + e); EditorApplication.Exit(1); }
    }

    /// Cloud visual test: builds the slice in the editor and renders what the player sees at key places,
    /// in the Fog and after the shift into the Below, into ci-shots/*.png.
    public static void Capture()
    {
        try
        {
            EnsureUrp();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Greymere.Below.Fog();
            var town = Greymere.Town.Build();
            var cam = new GameObject("CaptureCam").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 220f; cam.fieldOfView = 95f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Spot; torch.range = 24f; torch.spotAngle = 52f; torch.intensity = 7f; torch.color = new Color(1f, 0.9f, 0.74f);
            torch.transform.SetParent(cam.transform, false); torch.transform.localPosition = new Vector3(0.2f, -0.3f, 0.2f);
            Directory.CreateDirectory("../ci-shots");
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            int n = 0;
            void Shot(string name, Vector3 eye, Vector3 look, bool indoors, bool light)
            {
                if (indoors) Greymere.Below.Indoors(1f); else if (!Greymere.Below.Active) Greymere.Below.Fog();
                torch.enabled = light;
                cam.backgroundColor = RenderSettings.fogColor;
                cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(look - eye);
                Save(cam, rt, name); n++;
            }
            Shot("01_bridge_start", new Vector3(1.5f, 1.65f, -17f), new Vector3(0f, 1.5f, 10f), false, true);
            Shot("02_bridge_behind", new Vector3(1.5f, 1.65f, -17f), new Vector3(0f, 1f, -40f), false, true);
            Shot("03_mill_row", new Vector3(0f, 1.65f, 30f), new Vector3(0f, 1.5f, 60f), false, true);
            var dr = Greymere.Drowned.Spawn(new Vector3(0.5f, 0f, 36f), 180f, false, 7);
            Shot("04_drowned_close", new Vector3(0f, 1.65f, 33.6f), new Vector3(0.5f, 1.5f, 36f), false, true);
            UnityEngine.Object.DestroyImmediate(dr.gameObject);
            Shot("05_diner_outside", new Vector3(2f, 1.65f, 58f), new Vector3(10f, 2f, 61f), false, true);
            Shot("06_diner_inside", new Vector3(12f, 1.65f, 61f), new Vector3(24f, 1f, 64f), true, false);
            Shot("07_hospital_gate", new Vector3(0f, 1.65f, 178f), new Vector3(0f, 3f, 200f), false, true);
            Shot("08_hospital_front", new Vector3(-6f, 1.65f, 191f), new Vector3(-6f, 4f, 210f), false, true);
            Shot("09_fire_escape", new Vector3(28f, 1.65f, 200f), new Vector3(24.5f, 3f, 205f), false, true);
            Shot("10_corridor_dark", new Vector3(18f, 1.65f, 224f), new Vector3(-20f, 1.4f, 224f), true, true);
            Shot("11_corridor_nolight", new Vector3(18f, 1.65f, 224f), new Vector3(-20f, 1.4f, 224f), true, false);
            Shot("12_ward", new Vector3(-9f, 1.65f, 228f), new Vector3(-9f, 0.8f, 237f), true, true);
            // the Below
            foreach (var (r, k) in town.Surfaces) if (r != null) r.sharedMaterial = Greymere.Town.Below(k);
            Greymere.Below.Active = true;
            RenderSettings.ambientLight = new Color(0.07f, 0.015f, 0.01f); RenderSettings.fogColor = new Color(0.05f, 0.008f, 0.004f); RenderSettings.fogDensity = 0.09f;
            var w = Greymere.Wickman.Spawn(new Vector3(6f, 0f, 224f), 90f, 3);
            Shot("13_below_corridor", new Vector3(18f, 1.65f, 224f), new Vector3(-20f, 1.4f, 224f), false, true);
            Shot("14_wickman_close", new Vector3(8.2f, 1.65f, 224f), new Vector3(6f, 2f, 224f), false, true);
            UnityEngine.Object.DestroyImmediate(w.gameObject);
            var nurse = Greymere.Nurse.Spawn(new Vector3(19f, 0f, 237f), 180f);
            Shot("15_night_nurse", new Vector3(19f, 1.65f, 230f), new Vector3(19f, 2.2f, 237f), false, true);
            UnityEngine.Object.DestroyImmediate(nurse.gameObject);
            var f = Greymere.Ferryman.Spawn(Vector3.zero); f.gameObject.SetActive(true); f.transform.position = new Vector3(-8f, 0f, 224f); f.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Shot("16_ferryman", new Vector3(-3f, 1.65f, 224f), new Vector3(-8f, 1.8f, 224f), false, true);
            Shot("17_below_street", new Vector3(-6f, 1.65f, 191f), new Vector3(0f, 2f, 160f), false, true);
            // the pilot's new horrors (back in the Fog)
            foreach (var (r, k) in town.Surfaces) if (r != null) r.sharedMaterial = Greymere.Town.Fog(k);
            Greymere.Below.Active = false;
            var sis = Greymere.Sister.Spawn(new Vector3(0f, 0f, 224f), 90f, 5);
            Shot("18_ward_sister", new Vector3(2.2f, 1.2f, 224f), new Vector3(0f, 1.5f, 224f), true, true);
            UnityEngine.Object.DestroyImmediate(sis.gameObject);
            Shot("19_sewer_gate", new Vector3(-3.5f, 1.2f, -8f), new Vector3(-7f, 1f, -8f), false, true);
            Shot("20_pram", new Vector3(1.5f, 1.2f, 33.5f), new Vector3(3.4f, 0.6f, 36f), false, true);
            // LEVEL 2: the sewers
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Greymere.Sewer.Build();
            cam = new GameObject("CaptureCam2").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 220f; cam.fieldOfView = 95f; cam.clearFlags = CameraClearFlags.SolidColor;
            rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            torch = new GameObject("Torch2").AddComponent<Light>();
            torch.type = LightType.Spot; torch.range = 24f; torch.spotAngle = 52f; torch.intensity = 7f; torch.color = new Color(1f, 0.9f, 0.74f);
            torch.transform.SetParent(cam.transform, false); torch.transform.localPosition = new Vector3(0.2f, -0.3f, 0.2f);
            void Sew(string name, Vector3 eye, Vector3 look) { cam.backgroundColor = RenderSettings.fogColor; cam.transform.position = eye; cam.transform.rotation = Quaternion.LookRotation(look - eye); Save(cam, rt, name); n++; }
            Sew("21_sewer_tunnel", new Vector3(-2.2f, 1.2f, 6f), new Vector3(-1f, 1f, 30f));
            var rat = Greymere.Rat.Spawn(new Vector3(-2f, 0f, 12f), 180f, 1); var rat2 = Greymere.Rat.Spawn(new Vector3(-2.5f, 0f, 13f), 200f, 2);
            Sew("22_giant_rats", new Vector3(-2.2f, 1.0f, 9.6f), new Vector3(-2.2f, 0.3f, 12.5f));
            var z = Greymere.Zombie.Spawn(new Vector3(-2.2f, 0f, 20f), 180f, 3);
            Sew("23_sewer_worker", new Vector3(-2.2f, 1.2f, 18.2f), new Vector3(-2.2f, 1.5f, 20f));
            var ro = Greymere.Roach.Spawn(new Vector3(2.2f, 0f, 26f), 180f, 4);
            Sew("24_headless_roach", new Vector3(2.2f, 1.0f, 24.2f), new Vector3(2.2f, 0.25f, 26f));
            var sp = Greymere.Spider.Spawn(new Vector3(-2.2f, 3.3f, 36f), 5);
            Sew("25_spider_ceiling", new Vector3(-2.2f, 1.2f, 33f), new Vector3(-2.2f, 3.2f, 36f));
            var wm = Greymere.Worm.Spawn(new Vector3(0f, -0.6f, 44f), 6);
            Sew("26_worm", new Vector3(-2.2f, 1.2f, 41f), new Vector3(0f, 0.2f, 44f));
            Sew("27_valve_room", new Vector3(-44f, 1.2f, 30f), new Vector3(-51.6f, 1.3f, 30f));
            Sew("28_floodgate", new Vector3(0f, 1.2f, 110f), new Vector3(0f, 1.5f, 118f));
            var gw = Greymere.GutWorm.Spawn(new Vector3(0f, 1.6f, 140f));
            Sew("29_gut_worm", new Vector3(-5f, 1.2f, 128f), new Vector3(0f, 2f, 140f));
            Debug.Log($"[Capture] {n} shots");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("[Capture] failed: " + e); EditorApplication.Exit(1); }
    }

    static void Save(Camera cam, RenderTexture rt, string name)
    {
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes("../ci-shots/" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        Debug.Log("[Capture] saved " + name);
    }

    // ---------- rendering ----------

    static void EnsureUrp()
    {
        string assetPath = SettingsDir + "/GM_URP.asset";
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
        if (asset == null)
        {
            Directory.CreateDirectory(SettingsDir);
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            data.renderingMode = RenderingMode.Forward;       // Quest: plain forward, few lights
            AssetDatabase.CreateAsset(data, SettingsDir + "/GM_URP_Renderer.asset");
            asset = UniversalRenderPipelineAsset.Create(data);
            asset.supportsHDR = false;                         // tile GPU: no HDR, no post
            asset.msaaSampleCount = 4;                          // crisp edges in the headset
            asset.renderScale = 1f;
            asset.shadowDistance = 0f;
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            asset.maxAdditionalLightsCount = 4;               // the flashlight, the car, a safe-room lamp, the alarm
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        GraphicsSettings.defaultRenderPipeline = asset;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        QualitySettings.SetQualityLevel(current, false);
    }

    static void EnsureShaderRefs()
    {
        Directory.CreateDirectory(ShaderRefDir);
        foreach (string name in RuntimeShaders)
        {
            var sh = Shader.Find(name);
            if (sh == null) { Debug.LogWarning("[Build] Shader not found: " + name); continue; }
            string path = ShaderRefDir + "/" + name.Replace('/', '_').Replace(' ', '_') + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) AssetDatabase.CreateAsset(new Material(sh), path);
        }
    }

    static void KeepVariant(string shader, string name, params string[] keywords)
    {
        var sh = Shader.Find(shader);
        if (sh == null) return;
        string path = ShaderRefDir + "/keep_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        foreach (var k in keywords) m.EnableKeyword(k);
        if (Array.IndexOf(keywords, "_ALPHATEST_ON") >= 0) { m.SetFloat("_AlphaClip", 1f); m.renderQueue = (int)RenderQueue.AlphaTest; }
        if (Array.IndexOf(keywords, "_SURFACE_TYPE_TRANSPARENT") >= 0) { m.SetFloat("_Surface", 1f); m.renderQueue = (int)RenderQueue.Transparent; }
        EditorUtility.SetDirty(m);
    }

    static void EnsureKeepers()
    {
        KeepVariant("Universal Render Pipeline/Lit", "lit_emission", "_EMISSION");
        KeepVariant("Universal Render Pipeline/Particles/Unlit", "pu_transparent", "_SURFACE_TYPE_TRANSPARENT");
        KeepVariant("Universal Render Pipeline/Lit", "lit_alphatest", "_ALPHATEST_ON");
        KeepVariant("Universal Render Pipeline/Unlit", "unlit_alphatest", "_ALPHATEST_ON");   // tree cards
        AssetDatabase.SaveAssets();
    }

    // ---------- XR: OpenXR with Meta Quest support ----------

    static void EnsureXR()
    {
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget per);
        if (per == null)
        {
            Directory.CreateDirectory("Assets/XR");
            per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, per, true);
        }
        // The Android settings and manager must be saved INSIDE the per-target asset, or the player ships with no XR
        // loader and Quest opens the game as a flat 2D window (what build 3 did).
        var gs = per.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (gs == null || !AssetDatabase.Contains(gs))
        {
            gs = ScriptableObject.CreateInstance<XRGeneralSettings>();
            gs.name = "Android Settings";
            AssetDatabase.AddObjectToAsset(gs, per);
            per.SetSettingsForBuildTarget(BuildTargetGroup.Android, gs);
        }
        if (gs.Manager == null || !AssetDatabase.Contains(gs.Manager))
        {
            var mgr = ScriptableObject.CreateInstance<XRManagerSettings>();
            mgr.name = "Android Providers";
            AssetDatabase.AddObjectToAsset(mgr, per);
            gs.Manager = mgr;
        }
        gs.InitManagerOnStart = true;
        bool ok = XRPackageMetadataStore.AssignLoader(gs.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android);
        foreach (var l in gs.Manager.activeLoaders)
            if (l != null && !AssetDatabase.Contains(l)) { AssetDatabase.AddObjectToAsset(l, per); }
        EditorUtility.SetDirty(per); EditorUtility.SetDirty(gs); EditorUtility.SetDirty(gs.Manager);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset("Assets/XR/XRGeneralSettingsPerBuildTarget.asset", ImportAssetOptions.ForceUpdate);
        Debug.Log($"[Build] OpenXR loader assigned: {ok}, loaders: {gs.Manager.activeLoaders.Count}, init on start: {gs.InitManagerOnStart}");
        if (gs.Manager.activeLoaders.Count == 0) throw new Exception("No XR loader for Android: refusing to build a flat app");

        UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
        var xr = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if (xr == null) { Debug.LogError("[Build] OpenXR settings for Android missing"); return; }
        foreach (var f in xr.GetFeatures())
        {
            string n = f.GetType().Name;
            if (n == "MetaQuestFeature" || n == "OculusTouchControllerProfile" || n == "MetaQuestTouchPlusControllerProfile")
            {
                f.enabled = true;
                Debug.Log("[Build] OpenXR feature on: " + n);
            }
        }
        xr.renderMode = UnityEngine.XR.OpenXR.OpenXRSettings.RenderMode.SinglePassInstanced;
        EditorUtility.SetDirty(xr);
        AssetDatabase.SaveAssets();
    }

    static void EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        // also list it in Build Settings so play mode (the autopilot playtest) can reload it
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void ConfigurePlayer(string version, int code)
    {
        PlayerSettings.companyName = "Embur";
        PlayerSettings.productName = "GREYMERE";
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = code;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SplashScreen.show = false;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Greymere/Resources/GreymereIcon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.Android.forceInternetPermission = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        EditorUserBuildSettings.buildAppBundle = false;

        // signing: the Embur release key (the same keystore as Nabz)
        string ks = Arg("-keystorePath", Environment.GetEnvironmentVariable("NABZ_KEYSTORE_PATH") ?? "");
        string pass = Arg("-keystorePass", "");
        if (!string.IsNullOrEmpty(ks) && File.Exists(ks) && pass.Length > 0)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = pass;
            PlayerSettings.Android.keyaliasName = "nabz";
            PlayerSettings.Android.keyaliasPass = pass;
            Debug.Log("[Build] signing with the Nabz release key");
        }
        else Debug.LogWarning("[Build] no release key: debug-signed build (cannot be uploaded to the Meta store)");
    }

    static string Arg(string name, string fallback)
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == name && !a[i + 1].StartsWith("-")) return a[i + 1];
        return fallback;
    }
}

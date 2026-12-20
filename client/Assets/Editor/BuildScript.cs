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

/// NABZ: SKY RUNNER build for Meta Quest 3 (Android, OpenXR, Vulkan, IL2CPP ARM64).
/// Run by .github/workflows/quest.yml through game-ci:  -executeMethod BuildScript.BuildQuest
public static class BuildScript
{
    const string AppId = "world.embur.nabz";
    const string ScenePath = "Assets/Nabz/Scenes/Main.unity";
    const string SettingsDir = "Assets/Nabz/Settings";
    const string ShaderRefDir = "Assets/Nabz/Resources/ShaderRefs";

    static readonly string[] RuntimeShaders =
    {
        "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit",
        "Skybox/Procedural", "GUI/Text Shader",
    };

    public static void BuildQuest()
    {
        try
        {
            string version = Arg("-appVersion", "0.1.0");
            int code = int.Parse(Arg("-versionCode", "1"));
            string outPath = Arg("-customBuildPath", "build/Android/nabz.apk");
            if (!outPath.EndsWith(".apk")) outPath = Path.Combine(outPath, "nabz.apk");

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
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Build] result {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors -> {outPath}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception e)
        {
            Debug.LogError("[Build] failed: " + e);
            EditorApplication.Exit(1);
        }
    }

    // ---------- rendering ----------

    static void EnsureUrp()
    {
        string assetPath = SettingsDir + "/NZ_URP.asset";
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
        if (asset == null)
        {
            Directory.CreateDirectory(SettingsDir);
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            data.renderingMode = RenderingMode.Forward;       // Quest: plain forward, few lights
            AssetDatabase.CreateAsset(data, SettingsDir + "/NZ_URP_Renderer.asset");
            asset = UniversalRenderPipelineAsset.Create(data);
            asset.supportsHDR = false;                         // tile GPU: no HDR, no post
            asset.msaaSampleCount = 4;                          // crisp edges in the headset
            asset.renderScale = 1f;
            asset.shadowDistance = 0f;
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            asset.maxAdditionalLightsCount = 0;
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
        if (Array.IndexOf(keywords, "_SURFACE_TYPE_TRANSPARENT") >= 0) { m.SetFloat("_Surface", 1f); m.renderQueue = (int)RenderQueue.Transparent; }
        EditorUtility.SetDirty(m);
    }

    static void EnsureKeepers()
    {
        KeepVariant("Universal Render Pipeline/Lit", "lit_emission", "_EMISSION");
        KeepVariant("Universal Render Pipeline/Particles/Unlit", "pu_transparent", "_SURFACE_TYPE_TRANSPARENT");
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
        if (File.Exists(ScenePath)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void ConfigurePlayer(string version, int code)
    {
        PlayerSettings.companyName = "Embur";
        PlayerSettings.productName = "Nabz Sky Runner";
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
        var psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (psAssets != null && psAssets.Length > 0)
        {
            var so = new SerializedObject(psAssets[0]);
            var ih = so.FindProperty("activeInputHandler");
            if (ih != null) { Debug.Log("[Build] input handler was " + ih.intValue + ", set to Both"); ih.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Nabz/Resources/NabzIcon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.Android.forceInternetPermission = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        EditorUserBuildSettings.buildAppBundle = false;

        // signing: the permanent Nabz key (store updates must always be signed with the same key)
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

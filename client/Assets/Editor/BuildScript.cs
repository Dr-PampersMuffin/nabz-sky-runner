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
        "Skybox/Procedural", "Skybox/Panoramic", "GUI/Text Shader",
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

    /// Cloud visual test: builds World 1 in the editor and renders what the player sees at points along the ride,
    /// into ci-shots/*.png. Runs before every build so a broken or empty world is caught before it reaches the headset.
    public static void Capture()
    {
        try
        {
            EnsureUrp();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("World").transform;
            Nabz.TrackMesh.Style = 0;
            Nabz.World1.Sky(root);
            var pk = Nabz.Pickups.Create(null);
            var dr = Nabz.Drones.Create(null);
            var tracks = Nabz.World1.Build(root, pk, dr, out var crown);
            var cam = new GameObject("CaptureCam").AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 4000f; cam.fieldOfView = 90f;
            cam.clearFlags = CameraClearFlags.Skybox;
            Directory.CreateDirectory("../ci-shots");
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            var A = tracks[0];
            var shots = new (string, int, float)[] { ("01_hangar_catapult", 0, 0.02f), ("02_tree_spiral", 0, 0.17f), ("03_crest_top", 0, 0.285f),
                ("04_plunge", 0, 0.32f), ("05_canyon", 0, 0.38f), ("06_arch_roll", 0, 0.52f), ("07_camelback", 0, 0.66f),
                ("08_helix", 0, 0.88f), ("09_waterfall_loop", 1, 0.3f), ("10_cave", 2, 0.29f), ("13_wall_run", 2, 0.4f),
                ("14_storm_climb", 2, 0.66f), ("15_sunset_drop", 2, 0.79f), ("16_crown", 2, 0.97f), ("17_arena", 3, 0.2f) };
            int n = 0;
            foreach (var (name, t, k) in shots)
            {
                var T = tracks[Mathf.Min(t, tracks.Length - 1)];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam, rt, name); n++;
                Debug.Log("[Capture] saved " + name);
            }
            var B = tracks[1];
            A.Eval(A.Length, out var lp, out var lf, out _);
            cam.transform.SetPositionAndRotation(lp + Vector3.up * 3f, Quaternion.LookRotation(B.PosAt(10f) - lp));
            Save(cam, rt, "11_gap_jump"); n++;
            A.Eval(A.Length * 0.1f, out var tp, out _, out _);
            cam.transform.SetPositionAndRotation(tp + new Vector3(-150f, 60f, -150f), Quaternion.LookRotation(tp + Vector3.up * 40f - (tp + new Vector3(-150f, 60f, -150f))));
            Save(cam, rt, "12_overview_tree"); n++;
            var boss = new GameObject("BossPreview").transform;
            boss.position = Nabz.World1.ArenaCentre + Vector3.up * 16f;
            Nabz.Boss.Preview(boss.position, Nabz.Boss.Kind.Thornback);
            tracks[3].Eval(20f, out var ap, out _, out var au);
            cam.transform.SetPositionAndRotation(ap + au * 2f, Quaternion.LookRotation(boss.position - ap));
            Save(cam, rt, "18_thornback_view"); n++;
            var tl = tracks[1];
            if (tl.LoopInfo.Count > 0)
            {
                var li = tl.LoopInfo[0];
                tl.Eval(Mathf.Max(0f, li.S0 - 25f), out var lp0, out var lf0, out var lu0);
                cam.transform.SetPositionAndRotation(lp0 + lu0 * 1.6f, Quaternion.LookRotation(lf0, lu0));
                Save(cam, rt, "19_triple_loop_entry"); n++;
                cam.transform.SetPositionAndRotation(li.C + li.Side * 90f + Vector3.up * 10f, Quaternion.LookRotation(-li.Side));
                Save(cam, rt, "20_triple_loop_side"); n++;
            }
            // ---- World 2: Sunken Desert
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Nabz.TrackMesh.Style = 1;
            var root2 = new GameObject("World2").transform;
            Nabz.World2.Sky(root2);
            var pk2 = Nabz.Pickups.Create(null);
            var dr2 = Nabz.Drones.Create(null);
            var t2 = Nabz.World2.Build(root2, pk2, dr2, out _);
            var cam2 = new GameObject("CaptureCam2").AddComponent<Camera>();
            cam2.nearClipPlane = 0.05f; cam2.farClipPlane = 4000f; cam2.fieldOfView = 90f;
            cam2.clearFlags = CameraClearFlags.Skybox;
            rt = new RenderTexture(960, 540, 24);          // the new scene released the first one
            cam2.targetTexture = rt;
            var shots2 = new (string, int, float)[] { ("w2_01_tower", 0, 0.03f), ("w2_02_dune_surf", 0, 0.12f), ("w2_03_slalom", 0, 0.25f),
                ("w2_04_tunnel", 0, 0.42f), ("w2_05_sandfall", 0, 0.52f), ("w2_06_camelback", 0, 0.75f), ("w2_07_launch", 0, 0.98f),
                ("w2_08_wall_run", 1, 0.25f), ("w2_09_storm", 1, 0.5f), ("w2_10_sea_skim", 1, 0.72f), ("w2_11_crown", 1, 0.97f) };
            foreach (var (name, t, k) in shots2)
            {
                var T = t2[t];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam2.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam2, rt, name); n++;
            }
            Nabz.Boss.Preview(Nabz.World2.ArenaCentre, Nabz.Boss.Kind.Colossus);
            t2[2].Eval(20f, out var ap2, out _, out var au2);
            cam2.transform.SetPositionAndRotation(ap2 + au2 * 2f, Quaternion.LookRotation(Nabz.World2.ArenaCentre + Vector3.up * 10f - ap2));
            Save(cam2, rt, "w2_12_sandcoil"); n++;
            cam2.transform.SetPositionAndRotation(new Vector3(-200f, 180f, -150f), Quaternion.LookRotation(new Vector3(200f, -150f, 450f)));
            Save(cam2, rt, "w2_13_overview"); n++;
            if (t2[0].LoopInfo.Count > 0)
            {
                var li2 = t2[0].LoopInfo[0];
                cam2.transform.SetPositionAndRotation(li2.C + li2.Side * 95f + Vector3.up * 12f, Quaternion.LookRotation(-li2.Side));
                Save(cam2, rt, "w2_14_triple_sun_loop"); n++;
            }
            var br = t2[0].Branch;
            if (br != null)
            {
                t2[0].Eval(t2[0].BranchS0 - 30f, out var fp, out var ff, out var fu);
                cam2.transform.SetPositionAndRotation(fp + fu * 1.6f, Quaternion.LookRotation(ff, fu));
                Save(cam2, rt, "w2_15_canyon_split"); n++;
                br.Eval(br.Length * 0.45f, out var cp, out var cf, out var cu);
                cam2.transform.SetPositionAndRotation(cp + cu * 1.6f, Quaternion.LookRotation(cf, cu));
                Save(cam2, rt, "w2_16_crystal_canyon"); n++;
            }
            {
                var B2 = t2[1];
                B2.Eval(Nabz.World2.ExpressFrom + 60f, out var ep, out var ef, out var eu);
                cam2.transform.SetPositionAndRotation(ep + eu * 1.6f, Quaternion.LookRotation(ef + Vector3.Cross(eu, ef) * 0.6f, eu));
                Save(cam2, rt, "w2_17_express_viaduct"); n++;
                var tm = GameObject.Find("TempleOfMotion");
                if (tm != null) { cam2.transform.SetPositionAndRotation(tm.transform.position + new Vector3(0f, 25f, 0f) + (t2[0].LoopInfo[0].C - tm.transform.position).normalized * 0f + new Vector3(0f, 0f, 0f) - t2[0].LoopInfo[0].Side * 60f, Quaternion.LookRotation(t2[0].LoopInfo[0].Side)); Save(cam2, rt, "w2_18_temple_of_motion"); n++; }
                var ct = GameObject.Find("CrownTemple");
                if (ct != null) { cam2.transform.SetPositionAndRotation(ct.transform.position + new Vector3(0f, 40f, -170f), Quaternion.LookRotation(new Vector3(0f, -0.1f, 1f))); Save(cam2, rt, "w2_19_crown_temple"); n++; }
            }
            // ---- World 3: Aurora Spires
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Nabz.TrackMesh.Style = 2;
            var root3 = new GameObject("World3").transform;
            Nabz.World3.Sky(root3);
            var pk3 = Nabz.Pickups.Create(null);
            var dr3 = Nabz.Drones.Create(null);
            var t3 = Nabz.World3.Build(root3, pk3, dr3, out _);
            var cam3 = new GameObject("CaptureCam3").AddComponent<Camera>();
            cam3.nearClipPlane = 0.05f; cam3.farClipPlane = 4000f; cam3.fieldOfView = 90f;
            cam3.clearFlags = CameraClearFlags.Skybox;
            rt = new RenderTexture(960, 540, 24);
            cam3.targetTexture = rt;
            var shots3 = new (string, int, float)[] { ("w3_01_frost_spire", 0, 0.03f), ("w3_02_glacier_luge", 0, 0.12f), ("w3_03_corkscrew", 0, 0.3f),
                ("w3_04_ice_cave", 0, 0.45f), ("w3_05_aurora_loop", 0, 0.6f), ("w3_06_launch", 0, 0.98f),
                ("w3_07_frozen_falls", 1, 0.15f), ("w3_08_star_loops", 1, 0.4f), ("w3_09_launch_halo", 1, 0.98f),
                ("w3_10_frozen_lake", 2, 0.35f), ("w3_11_citadel_gate", 2, 0.95f) };
            foreach (var (name, t, k) in shots3)
            {
                var T = t3[t];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam3.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam3, rt, name); n++;
            }
            Nabz.Boss.Preview(Nabz.World3.ArenaCentre, Nabz.Boss.Kind.Falcon);
            t3[3].Eval(20f, out var ap3, out _, out var au3);
            cam3.transform.SetPositionAndRotation(ap3 + au3 * 2f, Quaternion.LookRotation(Nabz.World3.ArenaCentre + Vector3.up * 18f - ap3));
            Save(cam3, rt, "w3_12_aurora_warden"); n++;
            {
                t3[0].Eval(t3[0].Length, out var dlp, out var dlf, out _);
                var fl = new Vector3(dlf.x, 0f, dlf.z).normalized;
                cam3.transform.SetPositionAndRotation(dlp + fl * 60f + Vector3.up * 12f, Quaternion.LookRotation(fl + Vector3.down * 0.1f));
                Save(cam3, rt, "w3_13_aurora_dive"); n++;
                var halo = GameObject.Find("TheHalo");
                if (halo != null) { cam3.transform.SetPositionAndRotation(halo.transform.position - halo.transform.forward * 110f + Vector3.up * 6f, Quaternion.LookRotation(halo.transform.forward)); Save(cam3, rt, "w3_14_the_halo"); n++; }
                var br3 = t3[0].Branch;
                if (br3 != null)
                {
                    t3[0].Eval(t3[0].BranchS0 - 30f, out var fp, out var ff, out var fu);
                    cam3.transform.SetPositionAndRotation(fp + fu * 1.6f, Quaternion.LookRotation(ff, fu));
                    Save(cam3, rt, "w3_15_cavern_fork"); n++;
                    br3.Eval(br3.Length * 0.45f, out var cp, out var cf, out var cu);
                    cam3.transform.SetPositionAndRotation(cp + cu * 1.6f, Quaternion.LookRotation(cf, cu));
                    Save(cam3, rt, "w3_16_crystal_cavern"); n++;
                }
                var cit = GameObject.Find("IceCitadel");
                if (cit != null) { cam3.transform.SetPositionAndRotation(cit.transform.position - cit.transform.forward * 230f + Vector3.up * 50f, Quaternion.LookRotation(cit.transform.forward + Vector3.up * 0.05f)); Save(cam3, rt, "w3_17_ice_citadel"); n++; }
                cam3.transform.SetPositionAndRotation(new Vector3(-260f, 260f, -200f), Quaternion.LookRotation(new Vector3(260f, -200f, 600f)));
                Save(cam3, rt, "w3_18_overview"); n++;
            }
            // ---- World 4: Cloud Kingdom
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Nabz.TrackMesh.Style = 3;
            var root4 = new GameObject("World4").transform;
            Nabz.World4.Sky(root4);
            var pk4 = Nabz.Pickups.Create(null);
            var dr4 = Nabz.Drones.Create(null);
            var t4 = Nabz.World4.Build(root4, pk4, dr4, out _);
            var cam4 = new GameObject("CaptureCam4").AddComponent<Camera>();
            cam4.nearClipPlane = 0.05f; cam4.farClipPlane = 4000f; cam4.fieldOfView = 90f;
            cam4.clearFlags = CameraClearFlags.Skybox;
            rt = new RenderTexture(960, 540, 24);
            cam4.targetTexture = rt;
            var shots4 = new (string, int, float)[] { ("w4_01_balcony", 0, 0.02f), ("w4_02_jetstream_split", 0, 0.12f), ("w4_04_dragon_run", 0, 0.7f),
                ("w4_05_cloud_wall", 0, 0.9f), ("w4_08_storm_bridge", 1, 0.05f), ("w4_09_whale_straight", 1, 0.2f), ("w4_10_gauntlet", 1, 0.36f),
                ("w4_11_hyperspeed_lake", 1, 0.62f), ("w4_12_lake_end", 1, 0.9f) };
            foreach (var (name, t, k) in shots4)
            {
                var T = t4[t];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam4.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam4, rt, name); n++;
            }
            {
                var hi = t4[0].Forks.Count > 1 ? t4[0].Forks[1].P : null;
                if (hi != null) { hi.Eval(hi.Length * 0.45f, out var hp, out var hf, out var hu); cam4.transform.SetPositionAndRotation(hp + hu * 1.6f, Quaternion.LookRotation(hf, hu)); Save(cam4, rt, "w4_03_high_stream"); n++; }
                for (int q = 0; q < 3; q++)
                {
                    float ct = 0.15f + q * 0.3f;
                    Vector3 c0 = Nabz.World4.CanyonAt(ct), c1 = Nabz.World4.CanyonAt(ct + 0.01f);
                    cam4.transform.SetPositionAndRotation(c0, Quaternion.LookRotation(c1 - c0));
                    Save(cam4, rt, "w4_0" + (6 + q) + "_wingsuit_canyon_" + q); n++;
                }
            }
            t4[2].Eval(80f, out var bp4, out _, out _);
            Nabz.Boss.Preview(bp4, Nabz.Boss.Kind.Leviathan);
            {
                t4[2].Eval(20f, out var lp4, out var lf4, out var lu4);
                cam4.transform.SetPositionAndRotation(lp4 + lu4 * 2f, Quaternion.LookRotation(bp4 + Vector3.up * 16f - lp4));
                Save(cam4, rt, "w4_13_leviathan"); n++;
                cam4.transform.SetPositionAndRotation(new Vector3(-300f, 420f, -260f), Quaternion.LookRotation(new Vector3(300f, -300f, 900f)));
                Save(cam4, rt, "w4_14_overview"); n++;
            }
            // ---- World 5: Abyssal Kingdom
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Nabz.TrackMesh.Style = 4;
            var root5 = new GameObject("World5").transform;
            Nabz.World5.Sky(root5);
            var pk5 = Nabz.Pickups.Create(null);
            var dr5 = Nabz.Drones.Create(null);
            var t5 = Nabz.World5.Build(root5, pk5, dr5, out _);
            var cam5 = new GameObject("CaptureCam5").AddComponent<Camera>();
            cam5.nearClipPlane = 0.05f; cam5.farClipPlane = 4000f; cam5.fieldOfView = 90f;
            cam5.clearFlags = CameraClearFlags.Skybox;
            rt = new RenderTexture(960, 540, 24);
            cam5.targetTexture = rt;
            Nabz.World5.ApplyRealm(0);
            var shots5 = new (string, int, float)[] { ("w5_01_coral_temple", 0, 0.02f), ("w5_02_drowned_city", 0, 0.15f), ("w5_03_tide_loops", 0, 0.45f),
                ("w5_04_palace_climb", 0, 0.8f), ("w5_07_crystal_reef", 1, 0.3f), ("w5_08_kraken", 1, 0.55f), ("w5_09_pressure_gate", 1, 0.85f) };
            foreach (var (name, t, k) in shots5)
            {
                var T = t5[t];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam5.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam5, rt, name); n++;
            }
            {
                Vector3 s0 = Nabz.World5.Swim1At(0.4f), s1 = Nabz.World5.Swim1At(0.41f);
                cam5.transform.SetPositionAndRotation(s0, Quaternion.LookRotation(s1 - s0)); Save(cam5, rt, "w5_05_swim_city"); n++;
                Vector3 g0 = Nabz.World5.Swim2At(0.3f), g1 = Nabz.World5.Swim2At(0.31f);
                cam5.transform.SetPositionAndRotation(g0, Quaternion.LookRotation(g1 - g0)); Save(cam5, rt, "w5_10_abyssal_gate"); n++;
                var kelp = t5[0].Forks.Count > 0 ? t5[0].Forks[0].P : null;
                if (kelp != null) { kelp.Eval(kelp.Length * 0.5f, out var kp, out var kf, out var ku); cam5.transform.SetPositionAndRotation(kp + ku * 1.6f, Quaternion.LookRotation(kf, ku)); Save(cam5, rt, "w5_06_kelp_current"); n++; }
            }
            Nabz.World5.ApplyRealm(1);
            var shots5b = new (string, int, float)[] { ("w5_11_astral_arrival", 2, 0.03f), ("w5_12_eternal_spiral", 2, 0.25f), ("w5_13_crystal_ring", 2, 0.42f), ("w5_14_star_whale_run", 2, 0.7f), ("w5_15_temple_leap", 2, 0.97f) };
            foreach (var (name, t, k) in shots5b)
            {
                var T = t5[t];
                T.Eval(T.Length * k, out var p, out var f, out var u);
                cam5.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(f, u));
                Save(cam5, rt, name); n++;
            }
            t5[3].Eval(80f, out var bp5, out _, out _);
            Nabz.Boss.Preview(bp5, Nabz.Boss.Kind.Abyssal);
            {
                t5[3].Eval(20f, out var lp5, out _, out var lu5);
                cam5.transform.SetPositionAndRotation(lp5 + lu5 * 2f, Quaternion.LookRotation(bp5 + Vector3.up * 16f - lp5));
                Save(cam5, rt, "w5_16_eternal_leviathan"); n++;
                cam5.transform.SetPositionAndRotation(Nabz.World5.ArenaCentre + new Vector3(-260f, 120f, -260f), Quaternion.LookRotation(new Vector3(260f, -100f, 260f)));
                Save(cam5, rt, "w5_17_sunken_temple"); n++;
            }
            n += CaptureLate(rt);
            Debug.Log($"[Capture] {n} shots, renderers {UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("[Capture] failed: " + e); EditorApplication.Exit(1); }
    }

    /// Worlds 6 to 8: a run of ride shots each, a boss shot and an overview.
    static int CaptureLate(RenderTexture rt)
    {
        int n = 0;
        for (int w = 5; w <= 7; w++)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Nabz.TrackMesh.Style = w;
            Nabz.Creatures.Inferno = w == 5; Nabz.Creatures.Dream = w == 6; Nabz.Creatures.Moon = w == 7;
            var root = new GameObject("World" + (w + 1)).transform;
            var pk = Nabz.Pickups.Create(null);
            var dr = Nabz.Drones.Create(null);
            Nabz.TrackPath[] tr; Vector3 arena; Nabz.Boss.Kind kind;
            if (w == 5) { Nabz.World6.Sky(root); tr = Nabz.World6.Build(root, pk, dr, out _); arena = Nabz.World6.ArenaCentre; kind = Nabz.Boss.Kind.Forge; }
            else if (w == 6) { Nabz.World7.Sky(root); tr = Nabz.World7.Build(root, pk, dr, out _); arena = Nabz.World7.ArenaCentre; kind = Nabz.Boss.Kind.Prism; }
            else { Nabz.World8.Sky(root); tr = Nabz.World8.Build(root, pk, dr, out _); arena = Nabz.World8.ArenaCentre; kind = Nabz.Boss.Kind.Eternal; }
            rt = new RenderTexture(960, 540, 24);      // a new scene destroys the old render texture
            var cam = new GameObject("CaptureCam" + (w + 1)).AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 5000f; cam.fieldOfView = 90f;
            cam.clearFlags = CameraClearFlags.Skybox; cam.targetTexture = rt;
            int k = 1;
            for (int t = 0; t < tr.Length - 1; t++)
                foreach (float f in new[] { 0.05f, 0.25f, 0.45f, 0.65f, 0.85f })
                {
                    if (w == 5)
                    {
                        Nabz.World6.Mood(k % 2 == 0 ? 1f : 0f, 1f);
                        for (int e = 0; e < 3; e++) foreach (var go in Nabz.World6.Eras[e]) go.SetActive(e == k % 3);
                    }
                    var T = tr[t];
                    T.Eval(T.Length * f, out var p, out var fw, out var u);
                    cam.transform.SetPositionAndRotation(p + u * 1.6f, Quaternion.LookRotation(fw, u));
                    Save(cam, rt, "w" + (w + 1) + "_" + k.ToString("00") + "_ride" + (char)('a' + t) + "_" + (int)(f * 100)); n++; k++;
                }
            if (w == 5) { var g0 = Nabz.World6.GlideAt(0.3f); cam.transform.SetPositionAndRotation(g0, Quaternion.LookRotation(Nabz.World6.GlideAt(0.31f) - g0)); Save(cam, rt, "w6_" + (k++).ToString("00") + "_lava_glide"); n++; }
            if (w == 6) { var g0 = Nabz.World7.GlideAt(0.25f); cam.transform.SetPositionAndRotation(g0, Quaternion.LookRotation(Nabz.World7.GlideAt(0.26f) - g0)); Save(cam, rt, "w7_" + (k++).ToString("00") + "_sky_doors"); n++; }
            var last = tr[tr.Length - 1];
            last.Eval(80f, out var bp, out _, out _);
            Nabz.Boss.Preview(bp, kind);
            last.Eval(20f, out var lp, out _, out var lu);
            cam.transform.SetPositionAndRotation(lp + lu * 2f, Quaternion.LookRotation(bp + Vector3.up * 16f - lp));
            Save(cam, rt, "w" + (w + 1) + "_" + (k++).ToString("00") + "_boss"); n++;
            cam.transform.SetPositionAndRotation(arena + new Vector3(-300f, 160f, -300f), Quaternion.LookRotation(new Vector3(300f, -120f, 300f)));
            Save(cam, rt, "w" + (w + 1) + "_" + (k++).ToString("00") + "_overview"); n++;
        }
        return n;
    }

    static void Save(Camera cam, RenderTexture rt, string name)
    {
        Nabz.Clouds.FaceAll(cam.transform.position);       // cloud sprites face the screenshot camera
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes("../ci-shots/" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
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

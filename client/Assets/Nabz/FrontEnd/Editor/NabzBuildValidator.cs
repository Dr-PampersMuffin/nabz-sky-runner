using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Nabz.FrontEnd.EditorTools
{
    /// Runs before every build (including the GitHub cloud build). Fails the build with a clear
    /// [NABZ CHECK] message instead of shipping another APK that opens as a frozen picture.
    public class NabzBuildValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var log = new StringBuilder("[NABZ CHECK] ");
            bool fail = false;
            void Pass(string s) { log.Append("PASS ").Append(s).Append(" | "); }
            void Fail(string s) { log.Append("FAIL ").Append(s).Append(" | "); fail = true; }

            foreach (var s in new[] { "Nabz/Gold", "Nabz/Text", "Nabz/Additive", "Nabz/Toon", "Nabz/Sky" })
                if (Shader.Find(s)) Pass(s); else Fail(s + " shader missing or not compiling");
            foreach (var m in new[] { "M_Gold", "M_Text", "M_Panel", "M_Frame", "M_Dot", "M_Glint", "M_Ring", "M_Toon", "M_Sky" })
            {
                var mat = Resources.Load<Material>("NabzFX/" + m);
                if (mat && mat.shader && mat.shader.name.StartsWith("Nabz/")) Pass(m); else Fail(m + " material missing or lost its shader");
            }

            if (report.summary.platform == BuildTarget.Android)
            {
                if (PlayerSettings.colorSpace == ColorSpace.Linear) Pass("Linear colour"); else Fail("Color space must be Linear for OpenXR");
                string loaders = AndroidLoaders();
                if (loaders == null) log.Append("WARN could not read XR loaders | ");
                else if (loaders.Contains("OpenXR")) Pass("OpenXR loader active (" + loaders + ")");
                else Fail("No OpenXR loader for Android. Enable it in XR Plug-in Management > Android");
            }
            if (fail) { Debug.LogError(log.ToString()); throw new BuildFailedException(log.ToString()); }
            Debug.Log(log.ToString());
        }

        static string AndroidLoaders()
        {
            try
            {
                var t = Type.GetType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget, Unity.XR.Management.Editor");
                var gs = t?.GetMethod("XRGeneralSettingsForBuildTarget", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { BuildTargetGroup.Android });
                var mgr = gs?.GetType().GetProperty("Manager")?.GetValue(gs);
                var list = mgr?.GetType().GetProperty("activeLoaders")?.GetValue(mgr) as IEnumerable;
                if (list == null) return null;
                var sb = new StringBuilder();
                foreach (var l in list) if (l != null) sb.Append(l.GetType().Name).Append(' ');
                return sb.ToString().Trim();
            }
            catch (Exception) { return null; }
        }

        [MenuItem("Nabz/Validate Front End")]
        static void Menu()
        {
            try { new NabzBuildValidator().OnPreprocessBuildManual(); EditorUtility.DisplayDialog("Nabz", "All front-end checks passed. See Console.", "OK"); }
            catch (Exception e) { EditorUtility.DisplayDialog("Nabz", e.Message, "OK"); }
        }

        void OnPreprocessBuildManual()
        {
            var sb = new StringBuilder("[NABZ CHECK] ");
            bool fail = false;
            foreach (var s in new[] { "Nabz/Gold", "Nabz/Text", "Nabz/Additive", "Nabz/Toon", "Nabz/Sky" })
                if (!Shader.Find(s)) { sb.Append("FAIL ").Append(s).Append(" | "); fail = true; }
            string loaders = AndroidLoaders();
            sb.Append("Android XR loaders: ").Append(loaders ?? "unknown");
            if (loaders != null && !loaders.Contains("OpenXR")) fail = true;
            if (fail) throw new Exception(sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}

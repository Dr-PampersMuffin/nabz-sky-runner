using UnityEngine;
using UnityEngine.XR;

namespace Nabz.FrontEnd
{
    /// Live system check: XR active, head tracking, both controllers, frame rate. Logs to logcat with [NABZ]
    /// (adb logcat -s Unity) and raises a big warning if the head pose is not arriving on device.
    public class NabzDiagnostics : MonoBehaviour
    {
        static float fps = 0f;
        float logTimer = 2f, startTime;
        TextMesh warning;
        Transform cam;

        public static void Create(Transform parent, Transform cam)
        {
            var d = new GameObject("NabzDiagnostics").AddComponent<NabzDiagnostics>();
            d.transform.SetParent(parent, false);
            d.cam = cam;
            d.startTime = Time.unscaledTime;
            d.warning = NabzRes.MakeText(d.transform, "", new Vector3(0f, 1.6f, 2f), 0.07f, new Color(1f, 0.4f, 0.35f), NabzRes.FontMat(NabzRes.Text));
        }

        public static string Summary()
        {
            var l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            return "VR: " + (XRSettings.isDeviceActive ? "ON" : "OFF") +
                   "   Head: " + (NabzHeadTracker.HeadTracked ? "LIVE" : "NONE") +
                   "\nHands: " + (l.isValid ? "L " : "- ") + (r.isValid ? "R" : "-") +
                   "   " + Mathf.RoundToInt(fps) + " FPS";
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) fps = Mathf.Lerp(fps, 1f / dt, 0.05f);
            logTimer -= dt;
            if (logTimer <= 0f)
            {
                logTimer = 5f;
                Debug.Log("[NABZ] " + Summary().Replace('\n', ' ') + "  device=" + XRSettings.loadedDeviceName);
            }
            bool onDevice = Application.isMobilePlatform;
            bool bad = onDevice && Time.unscaledTime - startTime > 4f && (!XRSettings.isDeviceActive || !NabzHeadTracker.HeadTracked);
            string msg = bad ? (!XRSettings.isDeviceActive
                ? "VR IS NOT RUNNING\nOpenXR loader is not enabled for Android.\nProject Settings > XR Plug-in Management > Android > OpenXR"
                : "HEAD TRACKING NOT RECEIVED\nCheck OpenXR Meta Quest feature group\nand the Oculus Touch interaction profile.") : "";
            if (warning.text != msg) warning.text = msg;
            if (bad && cam)
            {
                // keep the warning readable even though tracking is broken
                warning.transform.position = cam.position + cam.forward * 2f;
                warning.transform.rotation = Quaternion.LookRotation(cam.forward);
            }
        }
    }
}

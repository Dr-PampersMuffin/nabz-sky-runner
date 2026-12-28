using UnityEngine;
using UnityEngine.XR;

namespace Nabz
{
    /// Frame-rate meter and automatic quality guard for the Quest. Shows the real frame rate on the headset (small,
    /// lower right; Settings > FPS METER turns it off). If the frame rate stays below 90% of the display rate for
    /// 3 seconds, it lowers the render resolution a step (100% > 90% > 80%) and thins the speed effects, so the ride
    /// stays smooth; when there is plenty of headroom again it steps back up.
    public class FpsMeter : MonoBehaviour
    {
        public static int Level;          // 0 full quality, 1 and 2 reduced
        Rider rider; TextMesh text; float acc, slowT, fastT, shown = 72f; int frames;
        static readonly float[] Scales = { 1f, 0.9f, 0.8f };

        public static FpsMeter Create(Rider r)
        {
            var m = new GameObject("FpsMeter").AddComponent<FpsMeter>();
            m.rider = r;
            if (PlayerPrefs.GetInt("nabz_fps", 1) == 1 && r.Head != null)
            {
                m.text = Stage.Text(r.Head, new Vector3(0.2f, -0.17f, 0.6f), 0.0022f, new Color(0.6f, 1f, 0.7f));
                m.text.anchor = TextAnchor.MiddleRight;
            }
            Apply(Level);
            return m;
        }

        static void Apply(int lv)
        {
            try { XRSettings.eyeTextureResolutionScale = Scales[lv]; } catch { }
        }

        void Update()
        {
            acc += Time.unscaledDeltaTime; frames++;
            if (acc < 0.5f) return;
            shown = frames / acc; acc = 0f; frames = 0;
            float target = XRSettings.isDeviceActive && XRDevice.refreshRate > 1f ? XRDevice.refreshRate : 72f;
            if (Time.timeScale > 0.5f && rider != null && rider.State != Rider.Mode.Intro)
            {
                if (shown < target * 0.9f) { slowT += 0.5f; fastT = 0f; }
                else if (shown > target * 0.98f) { fastT += 0.5f; slowT = 0f; }
                if (slowT >= 3f && Level < 2) { Level++; Apply(Level); slowT = 0f; }
                if (fastT >= 20f && Level > 0) { Level--; Apply(Level); fastT = 0f; }
            }
            if (text != null)
                text.text = $"{Mathf.RoundToInt(shown)} fps / {Mathf.RoundToInt(target)}" + (Level > 0 ? $"   res {Mathf.RoundToInt(Scales[Level] * 100)}%" : "");
        }
    }
}

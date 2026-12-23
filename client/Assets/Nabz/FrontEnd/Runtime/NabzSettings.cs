using UnityEngine;

namespace Nabz.FrontEnd
{
    public enum ComfortLevel { Breeze, Rush, Storm }

    /// Persistent player choices. Gameplay scripts read these (NabzSettings.Comfort, .Seated, .MusicOn ...).
    public static class NabzSettings
    {
        public static ComfortLevel Comfort
        {
            get => (ComfortLevel)Mathf.Clamp(PlayerPrefs.GetInt("nabz.comfort", 0), 0, 2);
            set { PlayerPrefs.SetInt("nabz.comfort", (int)value); PlayerPrefs.Save(); }
        }
        public static bool Seated { get => PlayerPrefs.GetInt("nabz.seated", 0) == 1; set { PlayerPrefs.SetInt("nabz.seated", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool MusicOn { get => PlayerPrefs.GetInt("nabz.music", 1) == 1; set { PlayerPrefs.SetInt("nabz.music", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool SnapTurn { get => PlayerPrefs.GetInt("nabz.snap", 1) == 1; set { PlayerPrefs.SetInt("nabz.snap", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool IntroSeen { get => PlayerPrefs.GetInt("nabz.intro", 0) == 1; set { PlayerPrefs.SetInt("nabz.intro", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static int AetherShards => PlayerPrefs.GetInt("nabz.shards", 0);
        public static int PulseCores => PlayerPrefs.GetInt("nabz.pulse", 0);

        public static string ComfortName(ComfortLevel c) => c == ComfortLevel.Breeze ? "BREEZE" : c == ComfortLevel.Rush ? "RUSH" : "STORM";
        public static string ComfortBlurb(ComfortLevel c) =>
            c == ComfortLevel.Breeze ? "Gentle speed, level horizon,\nstrong vignette. Best first ride."
          : c == ComfortLevel.Rush ? "Full speed, lighter vignette.\nFor riders who feel fine."
          : "Maximum thrills, view follows\nthe loops. VR veterans only.";
    }
}

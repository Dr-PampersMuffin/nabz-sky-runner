using UnityEngine;
using UnityEngine.SceneManagement;

namespace Greymere
{
    /// Starts GREYMERE when the app launches: builds the town, the player and the story.
    public class Game : MonoBehaviour
    {
        public static Game I;
        /// 1 = LOW TIDE (the town and the hospital), 2 = THE UNDERTOW (the sewers). Saved between sessions.
        public static int Level = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Spawn();
            SceneManager.sceneLoaded += (s, m) => Spawn();
        }

        static void Spawn()
        {
            if (FindAnyObjectByType<Game>() != null) return;
            new GameObject("GREYMERE").AddComponent<Game>();
        }

        void Start()
        {
            I = this;
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 1f; AudioListener.pause = false;
            G.ClearCache();
            Monster.All.Clear(); Hittables.All.Clear(); Climbable.All.Clear(); Door.All.Clear(); Pickup.All.Clear();
            Below.Active = false; Below.Running = false; Player.RadioDead = false;
            if (Level == 0) Level = Mathf.Clamp(PlayerPrefs.GetInt("greymere_level", 1), 1, 2);
            Below.Fog();
            Town town = null; Vector3 start;
            if (Level == 2) { Sewer.Build(); start = Sewer.StartPos; }
            else { town = Town.Build(); start = town.StartPos; }
            var p = Player.Create(start, 0f);
            Snd.Create(p.Head);
            Fx.Create(p.Head);
            Director.Create();
            Story.Create(town);
            Debug.Log("[GREYMERE] started");
        }

        public static void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        public static void Load(int level)
        {
            Level = level; PlayerPrefs.SetInt("greymere_level", level); PlayerPrefs.Save();
            if (SceneManager.GetActiveScene().buildIndex >= 0) Restart();
            else Fresh(level);
        }

        /// Rebuild the world in place (used where the scene cannot be reloaded, such as the playtest runner).
        public static void Fresh(int level)
        {
            Level = level;
            Time.timeScale = Mathf.Max(Time.timeScale, 1f); GInput.Bot.Move = Vector3.zero;
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                string n = go.name.ToLowerInvariant();
                if (n.Contains("test") || n.Contains("runner")) continue;       // never touch the test framework's own objects
                Destroy(go);
            }
            var g = new GameObject("GREYMERE-loader"); g.AddComponent<Loader>();
        }
        class Loader : MonoBehaviour { void Update() { if (FindAnyObjectByType<Player>() == null) { new GameObject("GREYMERE").AddComponent<Game>(); Destroy(gameObject); } } }
    }
}

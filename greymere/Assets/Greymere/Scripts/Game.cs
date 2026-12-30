using UnityEngine;
using UnityEngine.SceneManagement;

namespace Greymere
{
    /// Starts GREYMERE when the app launches: builds the town, the player and the story.
    public class Game : MonoBehaviour
    {
        public static Game I;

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
            Below.Fog();
            var town = Town.Build();
            var p = Player.Create(town.StartPos, 0f);
            Snd.Create(p.Head);
            Fx.Create(p.Head);
            Director.Create();
            Story.Create(town);
            Debug.Log("[GREYMERE] started");
        }

        public static void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

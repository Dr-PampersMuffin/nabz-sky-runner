using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Nabz
{
    public static class XRSetup
    {
        public static bool Active
        {
            get
            {
                var list = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(list);
                foreach (var d in list) if (d.running) return true;
                return false;
            }
        }

        /// Floor-level tracking so your real height is your height in the game, seated or standing.
        public static void FloorOrigin()
        {
            var list = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(list);
            foreach (var s in list) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }
    }

    /// NABZ: SKY RUNNER. Builds World 1 at start-up and runs the ride: intro on the start ledge, the coaster,
    /// the sky dive, the landing track and the Sky Crown finish, then ride again.
    public class Bootstrap : MonoBehaviour
    {
        Rider rider;
        Pickups pickups;
        Drones drones;
        Transform zuzu;
        Vector3 crown;
        float clock;
        bool timing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Spawn();
            // RuntimeInitializeOnLoad runs only once per app launch. The menu's PLAY reloads the scene, so the ride
            // must also start on every later scene load (this was why PLAY led to an empty world in build 10).
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => Spawn();
        }

        /// Set by the pause menu's MAIN MENU: the next scene load shows the front-end menu instead of the ride.
        public static bool GoToMenu;

        static void Spawn()
        {
            if (GoToMenu) { GoToMenu = false; new GameObject("NabzFrontEnd").AddComponent<Nabz.FrontEnd.NabzFrontEnd>(); return; }
            if (Nabz.FrontEnd.NabzFrontEnd.I != null) return;            // intro/menu still running
            if (FindAnyObjectByType<Bootstrap>() != null) return;
            new GameObject("Nabz").AddComponent<Bootstrap>();
            Debug.Log("[NABZ] Ride started");
        }

        IEnumerator Start()
        {
            // The front end (intro cinematic, title, menu) runs first; PLAY reloads this scene and the ride starts then.
            if (Nabz.FrontEnd.NabzFrontEnd.I != null) { Destroy(gameObject); yield break; }
            Application.targetFrameRate = 90;
            QualitySettings.vSyncCount = 0;
            NabzInput.Init();
            XRSetup.FloorOrigin();

            var world = new GameObject("World").transform;
            World1.Sky(world);
            rider = Rider.Create();
            Sfx.Create(rider.Head);
            Hud.Create(rider);
            pickups = Pickups.Create(rider);
            drones = Drones.Create(rider);
            rider.Tracks = World1.Build(world, pickups, drones, out crown);
            stage = Stage.Create(rider, pickups.ShardCount, pickups.Gates.Count, drones.Count);
            stage.ShowBoard(true);
            var pause = PauseMenu.Create(rider.transform);
            pause.Capture = Capture;
            pause.Apply = ApplySave;
            pause.Restart = RestartStage;
            rider.FellOff = RestartStage;
            pause.MainMenu = () => { GoToMenu = true; UnityEngine.SceneManagement.SceneManager.LoadScene(0); };
            rider.OnFinish = Finish;
            boss = Boss.Create(rider, rider.Tracks.Length - 1, World1.ArenaCentre);
            boss.transform.SetParent(world, true);
            mood = WorldMood.Create(rider, 2);
            rider.FlightTarget = NextGate;
            zuzu = MakeZuzu();
            TitleLogo();

            rider.PlaceOnTrack(0, 2f, 0f);
            rider.State = Rider.Mode.Intro;
            int pending = SaveSystem.PendingLoad;
            if (pending >= 0)
            {
                SaveSystem.PendingLoad = -1;
                var d = SaveSystem.Read(pending);
                if (d != null) { ApplySave(d); Hud.Toast("Continuing from " + SaveSystem.SlotName(pending), 3f); }
            }
            yield return null;
            XRSetup.FloorOrigin();
            Hud.Toast("Hold the RIGHT TRIGGER to start", 9f);
        }

        /// The NABZ: SKY RUNNER logo floating in the sky ahead of the start ledge.
        void TitleLogo()
        {
            var tex = Resources.Load<Texture2D>("NabzLogo");
            if (tex == null) return;
            var mat = Gfx.Fade(Color.white);
            mat.SetTexture("_BaseMap", tex);
            var q = Gfx.Prim(PrimitiveType.Quad, mat, null, Vector3.zero, new Vector3(18f, 18f * tex.height / tex.width, 1f));
            q.name = "TitleLogo";
            rider.Tracks[0].Eval(30f, out var p, out var f, out _);
            q.transform.position = p + f * 22f + Vector3.up * 9f;
            q.transform.rotation = Quaternion.LookRotation(f);
        }

        Transform MakeZuzu()
        {
            // stand-in for the Tripo model: pearl body, gold band, teal eye
            var g = new GameObject("Zuzu").transform;
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Solid(Gfx.Pearl, 0.9f, 0.1f), g, Vector3.zero, new Vector3(0.5f, 0.6f, 0.5f));
            Gfx.MeshObj("Band", Gfx.Torus(0.25f, 0.025f, 24, 6), Gfx.Solid(Gfx.Gold, 0.8f, 1f), g).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Teal), g, new Vector3(0f, 0.08f, 0.21f), Vector3.one * 0.15f);
            return g;
        }

        Vector3 NextGate()
        {
            foreach (var gt in pickups.Gates)
                if (!gt.Passed && Vector3.Dot(gt.transform.position - rider.transform.position, rider.Velocity) > 0f)
                    return gt.transform.position;
            var land = rider.Tracks[Mathf.Min(rider.TrackIndex + 1, rider.Tracks.Length - 1)];
            return land.PosAt(10f);
        }

        void Update()
        {
            if (rider.State == Rider.Mode.Intro)
            {
                introT += Time.deltaTime;
                int left = Mathf.CeilToInt(20f - introT);
                if (left != lastCount && left <= 5 && left > 0) { lastCount = left; Hud.Toast(left.ToString(), 1f); Sfx.Play(Sfx.Chime, 0.6f, 0.8f); }
            }
            if (rider.State == Rider.Mode.Intro && (NabzInput.Run > 0.3f || introT > 20f))
            {
                introT = 0f; lastCount = 0;
                rider.State = Rider.Mode.Track;
                rider.Speed = 6f;
                timing = true; clock = 0f;
                stage.ShowBoard(false);
                Hud.Toast("GO!", 1.5f);
            }
            if (timing) clock += Time.deltaTime;

            if (rider.State == Rider.Mode.Done && Time.time > doneAt + 3.5f && (NabzInput.Continue || PauseMenuWanted()))
            {
                pickups.ResetAll(); drones.ResetAll();
            if (boss) boss.ResetBoss();
            if (mood) mood.ResetMood();
                Hud.Pearls = 0;
                Stage.ResetCounts();
                stage.ShowBoard(true);
                rider.PlaceOnTrack(0, 2f, 0f);
                rider.State = Rider.Mode.Intro;
                Hud.Toast("Hold the RIGHT TRIGGER to ride again", 5f);
            }

            // Zuzu flies just ahead and to the left of you, bobbing, always looking back at you
            Vector3 want = rider.transform.position + rider.transform.forward * 4f - rider.transform.right * 1.6f + Vector3.up * 2.2f
                         + Vector3.up * Mathf.Sin(Time.time * 2.4f) * 0.15f;
            zuzu.position = Vector3.Lerp(zuzu.position, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
            zuzu.rotation = Quaternion.LookRotation(rider.Head.position - zuzu.position);
        }

        SaveData Capture()
        {
            var d = new SaveData();
            if (rider.State == Rider.Mode.Fly || rider.State == Rider.Mode.Gap) { d.track = Mathf.Min(rider.TrackIndex + 1, rider.Tracks.Length - 1); d.s = 0f; d.speed = 20f; }
            else if (rider.State == Rider.Mode.Intro) { d.track = 0; d.s = 2f; d.speed = 0f; }
            else { d.track = rider.TrackIndex; d.s = rider.S; d.speed = rider.Speed; }
            d.clock = clock; d.pearls = Hud.Pearls;
            d.shardsGot = Stage.ShardsGot; d.gatesPassed = Stage.GatesPassed; d.dronesPopped = Stage.DronesPopped;
            d.progress = stage.Progress();
            d.taken = pickups.TakenIndices(); d.gates = pickups.GateIndices(); d.drones = drones.DeadIndices();
            return d;
        }

        void ApplySave(SaveData d)
        {
            pickups.Restore(d.taken, d.gates);
            drones.Restore(d.drones);
            Hud.Pearls = d.pearls;
            Stage.ShardsGot = d.shardsGot; Stage.GatesPassed = d.gatesPassed; Stage.DronesPopped = d.dronesPopped;
            clock = d.clock; timing = true;
            stage.ShowBoard(false);
            rider.PlaceOnTrack(Mathf.Clamp(d.track, 0, rider.Tracks.Length - 1), d.s, Mathf.Max(8f, d.speed));
        }

        void RestartStage()
        {
            pickups.ResetAll(); drones.ResetAll();
            if (boss) boss.ResetBoss();
            if (mood) mood.ResetMood();
            Hud.Pearls = 0; Stage.ResetCounts();
            timing = false; clock = 0f; introT = 0f; lastCount = 0;
            stage.ShowBoard(true);
            rider.PlaceOnTrack(0, 2f, 0f);
            rider.State = Rider.Mode.Intro;
        }

        bool PauseMenuWanted() { if (NabzInput.Slide) { GoToMenu = true; UnityEngine.SceneManagement.SceneManager.LoadScene(0); } return false; }

        Boss boss; WorldMood mood;
        float doneAt, introT;
        Stage stage;
        int lastCount;

        void Finish()
        {
            timing = false; doneAt = Time.time;
            Sfx.Play(Sfx.Bell, 1f, 0.8f);
            Sfx.Play(Sfx.Bell, 0.8f, 1.2f);
            NabzInput.Rumble(1f, 0.6f);
            Hud.Toast((boss && boss.Defeated ? "WORLD 1 CLEAR!  THORNBACK DEFEATED\n" : "") + stage.Results(clock), 600f);
        }
    }
}

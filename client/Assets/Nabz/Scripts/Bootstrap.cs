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
        /// Which world the ride builds: 0 = Sky Isles, 1 = Sunken Desert. Set by the menu, a save, or the portal.
        public static int World;
        static SaveData pendingData;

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

            Hud.SetRunShards(0); Stage.ResetCounts();
            int pending = SaveSystem.PendingLoad;
            if (pending >= 0) { var peek = SaveSystem.Read(pending); if (peek != null) World = Mathf.Clamp(peek.world, 0, 7); }
            if (pendingData != null) World = Mathf.Clamp(pendingData.world, 0, 7);
            World = Mathf.Clamp(World, 0, 7);

            PlayerPrefs.SetInt("nabz_last_world", World); PlayerPrefs.Save();
            TrackMesh.Style = World;      // 0 pearl, 1 sandstone-and-gold temple track, 2 glacier ice, 3 jetstream, 4 water, 5 obsidian forge, 6 crystal, 7 moon
            Creatures.Ice = World == 2; WorldMood.Snow = World == 2; Creatures.Sky = World == 3; Creatures.Ocean = World == 4; WorldMood.Bubbles = World == 4; SkyWhale.Starry = World == 4;
            Creatures.Inferno = World == 5; Creatures.Dream = World == 6; Creatures.Moon = World == 7;
            Rider.LowGravity = World == 7 ? 0.35f : 1f; Rider.GapStretch = World == 7 ? 2.2f : 1f;
            Heartbeat.LavaMat = null; World6.Titan = null;
            Rider.SpeedBonus = 0f; Rider.FlightBonus = 0f; Rider.Glide = false; Rider.Swim = false; Rider.FlightAccel = null; Creatures.OnKilled = null;
            Medusa.Label = World == 4 ? "LANTERN JELLY" : World == 5 ? "EMBER WISP" : World == 6 ? "DREAM JELLY" : World == 7 ? "STAR JELLY" : "SKY MEDUSA"; Medusa.Sting = World == 4 ? "A lantern jelly stung you!  Shoot them for gear" : "A sky medusa stung you!  Shoot them for gear";
            SpeedFX.BarrierName = World == 4 ? "PRESSURE GATE!" : World == 5 ? "HEAT BARRIER!" : World == 6 ? "PRISM BARRIER!" : World == 7 ? "STAR BARRIER!" : "SOUND BARRIER!";
            SpeedFX.BoomName = World == 4 ? "PRESSURE WAVE!  CURRENT BURST!" : World == 5 ? "FIRE BOOM!  THE FORGE ROARS!" : World == 6 ? "PRISM BOOM!  REALITY CRACKS!" : World == 7 ? "STARLIGHT BOOM!  ETERNAL SPEED!" : "MACH 1!  SONIC BOOM!";
            SpeedFX.WallTint = World == 4 ? new Color(0.55f, 0.85f, 1f) : World == 5 ? new Color(1f, 0.6f, 0.35f) : World == 6 ? new Color(0.85f, 0.7f, 1f) : World == 7 ? new Color(0.8f, 0.85f, 1f) : Color.white;
            var world = new GameObject("World").transform;
            if (World == 7) World8.Sky(world); else if (World == 6) World7.Sky(world); else if (World == 5) World6.Sky(world); else if (World == 4) World5.Sky(world); else if (World == 3) World4.Sky(world); else if (World == 2) World3.Sky(world); else if (World == 1) World2.Sky(world); else World1.Sky(world);
            rider = Rider.Create();
            Sfx.Create(rider.Head);
            Hud.Create(rider);
            Targeting.Create(rider);                       // before anything registers targets
            PowerUps.Clear();
            Pods.Create(rider);
            var music = Music.Create(rider);
            pickups = Pickups.Create(rider);
            drones = Drones.Create(rider);
            if (World == 7)
            {
                rider.Tracks = World8.Build(world, pickups, drones, out crown);
                Stage.Gaps = World8.Gaps;
                Stage.Milestones = new[] { "RUNE RINGS", "MOON LEAP", "GARDENS", "HEART", "ETERNAL ONE" };
                Stage.MilestoneAt = new[] { 0.06f, 0.3f, 0.45f, 0.7f, 0.95f };
                Stage.StageLine = "<color=#FFC83D>WORLD 8</color>  <color=#C8D8FF>ETERNITY</color>";
                Stage.BossName = "THE ETERNAL ONE";
            }
            else if (World == 6)
            {
                rider.Tracks = World7.Build(world, pickups, drones, out crown);
                Stage.Gaps = World7.Gaps;
                Stage.Milestones = new[] { "PRISM LOOPS", "MIRROR LAKE", "SKY DOORS", "UPSIDE DOWN", "CLOCKS" };
                Stage.MilestoneAt = new[] { 0.08f, 0.25f, 0.45f, 0.6f, 0.85f };
                Stage.StageLine = "<color=#FFC83D>WORLD 7</color>  <color=#D9A8FF>DREAMFALL</color>";
                Stage.BossName = "PRISM LEVIATHAN";
            }
            else if (World == 5)
            {
                rider.Tracks = World6.Build(world, pickups, drones, out crown);
                Stage.Gaps = World6.Gaps;
                Stage.Milestones = new[] { "TITAN'S SPINE", "EMBER ECHO", "LAVA SEA", "ASH STORM", "FORGE" };
                Stage.MilestoneAt = new[] { 0.06f, 0.25f, 0.45f, 0.65f, 0.95f };
                Stage.StageLine = "<color=#FFC83D>WORLD 6</color>  <color=#FF8A3D>FORGE OF AGES</color>";
                Stage.BossName = "FORGE LEVIATHAN";
            }
            else if (World == 4)
            {
                rider.Tracks = World5.Build(world, pickups, drones, out crown);
                Stage.Gaps = World5.Gaps;
                Stage.Milestones = new[] { "DROWNED CITY", "SWIM", "CRYSTAL REEF", "ASTRAL OCEAN", "LEVIATHAN" };
                Stage.MilestoneAt = new[] { 0.06f, 0.22f, 0.4f, 0.62f, 0.95f };
                Stage.StageLine = "<color=#FFC83D>WORLD 5</color>  <color=#5FF0E0>DEEP BLUE</color>";
                Stage.BossName = "ETERNAL LEVIATHAN";
            }
            else if (World == 3)
            {
                rider.Tracks = World4.Build(world, pickups, drones, out crown);
                Stage.Gaps = World4.Gaps;
                Stage.Milestones = new[] { "JETSTREAM", "MACH 1", "CANYON", "LAKE", "CHASE" };
                Stage.MilestoneAt = new[] { 0.06f, 0.2f, 0.4f, 0.75f, 0.95f };
                Stage.StageLine = "<color=#FFC83D>WORLD 4</color>  <color=#7FE8FF>SKYBREAKER</color>";
                Stage.BossName = "TEMPEST LEVIATHAN";
            }
            else if (World == 2)
            {
                rider.Tracks = World3.Build(world, pickups, drones, out crown);
                Stage.Gaps = World3.Gaps;
                Stage.Milestones = new[] { "LUGE", "AURORA DIVE", "STAR LOOPS", "HALO", "BOSS" };
                Stage.MilestoneAt = new[] { 0.08f, 0.27f, 0.45f, 0.62f, 0.97f };
                Stage.StageLine = "<color=#FFC83D>WORLD 3</color>  <color=#B98CFF>STARFALL</color>";
                Stage.BossName = "AURORA WARDEN";
            }
            else if (World == 1)
            {
                rider.Tracks = World2.Build(world, pickups, drones, out crown);
                Stage.Gaps = World2.Gaps;
                Stage.Milestones = new[] { "DUNE", "SANDFALL", "FLY", "STORM", "BOSS" };
                Stage.MilestoneAt = new[] { 0.1f, 0.3f, 0.48f, 0.72f, 0.97f };
                Stage.StageLine = "<color=#FFC83D>WORLD 2</color>  <color=#FF9A4A>MIRAGE RUN</color>";
                Stage.BossName = "SAND COLOSSUS";
            }
            else
            {
                rider.Tracks = World1.Build(world, pickups, drones, out crown);
                Stage.Gaps = new[] { 300f, 380f, 70f };     // the first ride now launches into a sky dive
                Stage.Milestones = new[] { "PLUNGE", "SKY DIVE", "CAVE", "STORM", "BOSS" };
                Stage.MilestoneAt = new[] { 0.13f, 0.45f, 0.6f, 0.78f, 0.97f };
                Stage.StageLine = "<color=#FFC83D>WORLD 1</color>  <color=#3FE3F0>FIRST LIGHT</color>";
                Stage.BossName = "THORNBACK";
            }
            stage = Stage.Create(rider, pickups.ShardCount, pickups.Gates.Count, drones.Count);
            stage.ShowBoard(true);
            var pause = PauseMenu.Create(rider.transform);
            pause.Capture = Capture;
            pause.Apply = ApplySave;
            pause.Restart = RestartStage;
            rider.FellOff = RestartStage;
            pause.MainMenu = () => { GoToMenu = true; UnityEngine.SceneManagement.SceneManager.LoadScene(0); };
            rider.OnFinish = Finish;
            if (World >= 5)
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World == 7 ? World8.ArenaCentre : World == 6 ? World7.ArenaCentre : World6.ArenaCentre,
                    World == 7 ? Boss.Kind.Eternal : World == 6 ? Boss.Kind.Prism : Boss.Kind.Forge);
                mood = WorldMood.Create(rider, 99, 0f, 0f, 1e9f);
            }
            else if (World == 4)
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World5.ArenaCentre, Boss.Kind.Abyssal);
                mood = WorldMood.Create(rider, 99, 0f, 0f, 1e9f);
            }
            else if (World == 3)
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World4.ArenaCentre, Boss.Kind.Leviathan);
                mood = WorldMood.Create(rider, 99, 0f, 0f, 1e9f);
            }
            else if (World == 2)
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World3.ArenaCentre, Boss.Kind.Falcon);
                mood = WorldMood.Create(rider, 99, 0f, 0f, 1e9f);
            }
            else if (World == 1)
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World2.ArenaCentre, Boss.Kind.Colossus);
                mood = WorldMood.Create(rider, 1, World2.StormFrom, World2.StormTo, World2.SunsetFrom, true);
            }
            else
            {
                boss = Boss.Create(rider, rider.Tracks.Length - 1, World1.ArenaCentre, Boss.Kind.Thornback);
                mood = WorldMood.Create(rider, 2, World1.StormFrom, World1.StormTo, World1.SunsetFrom);
            }
            boss.transform.SetParent(world, true);
            // encounters along the rides: obstacles, reptiles, supply pods (both worlds)
            FpsMeter.Create(rider);
            var hz = Hazards.Create(rider, World == 1);
            var cr = Creatures.Create(rider, World == 1);
            if (World == 7) World8.Encounters(rider, hz, cr, Pods.I, Gear.Create(rider), SpeedFX.Create(rider), world);
            else if (World == 6) World7.Encounters(rider, hz, cr, Pods.I, Gear.Create(rider), SpeedFX.Create(rider), world);
            else if (World == 5) World6.Encounters(rider, hz, cr, Pods.I, Gear.Create(rider), SpeedFX.Create(rider), world);
            else if (World == 4) World5.Encounters(rider, hz, cr, Pods.I, Gear.Create(rider), SpeedFX.Create(rider), world);
            else if (World == 3) World4.Encounters(rider, hz, cr, Pods.I, Gear.Create(rider), SpeedFX.Create(rider), world);
            else if (World == 2) World3.Encounters(rider, hz, cr, Pods.I); else if (World == 1) World2.Encounters(rider, hz, cr, Pods.I); else World1.Encounters(rider, hz, cr, Pods.I);
            music.Play(World == 7 ? "music_w8_ride" : World == 6 ? "music_w7_ride" : World == 5 ? "music_w6_ride" : World == 4 ? "music_w5_ride" : World == 3 ? "music_w4_ride" : World == 2 ? "music_w3_ride" : World == 1 ? "music_w2_ride" : "music_w1_ride");
            rider.FlightTarget = NextGate;
            zuzu = MakeZuzu();
            TitleLogo();

            rider.PlaceOnTrack(0, 2f, 0f);
            rider.State = Rider.Mode.Intro;
            if (pendingData != null) { var pd = pendingData; pendingData = null; ApplySave(pd); Hud.Toast("Save loaded", 3f); }
            else if (pending >= 0)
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

        // a ring the flyer has been chasing for too long (circling it) is given up, so steering moves on
        CrownGate chasing; float chaseFrom; readonly HashSet<CrownGate> givenUp = new HashSet<CrownGate>();
        Vector3 NextGate()
        {
            foreach (var gt in pickups.Gates)
                if (!gt.Passed && !givenUp.Contains(gt) && Vector3.Dot(gt.transform.position - rider.transform.position, rider.Velocity) > 0f)
                {
                    if (gt != chasing) { chasing = gt; chaseFrom = Time.time; }
                    if (Time.time - chaseFrom > 6f) { givenUp.Add(gt); chasing = null; continue; }
                    return gt.transform.position;
                }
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

            if (rider.State == Rider.Mode.Done && Time.time > doneAt + 3.5f && World < 7 && boss && boss.Defeated && NabzInput.Continue)
            {
                // through the portal: on to the next world
                World += 1; SaveSystem.PendingLoad = -1;
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                return;
            }
            if (rider.State == Rider.Mode.Done && Time.time > doneAt + 3.5f && (NabzInput.Continue || PauseMenuWanted()))
            {
                pickups.ResetAll(); drones.ResetAll();
            if (boss) boss.ResetBoss();
            if (Gear.I) Gear.I.ResetAll();
            if (SpeedFX.I) SpeedFX.I.ResetFX();
            if (mood) mood.ResetMood();
                Hud.SetRunShards(0);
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
            d.world = World; d.stage = World == 7 ? "ETERNITY" : World == 6 ? "DREAMFALL" : World == 5 ? "FORGE OF AGES" : World == 4 ? "DEEP BLUE" : World == 3 ? "SKYBREAKER" : World == 2 ? "STARFALL" : World == 1 ? "MIRAGE RUN" : "FIRST LIGHT";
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
            if (d.world != World) { pendingData = d; World = d.world; UnityEngine.SceneManagement.SceneManager.LoadScene(0); return; }
            pickups.Restore(d.taken, d.gates);
            drones.Restore(d.drones);
            Hud.SetRunShards(d.pearls);
            Stage.ShardsGot = d.shardsGot; Stage.GatesPassed = d.gatesPassed; Stage.DronesPopped = d.dronesPopped;
            clock = d.clock; timing = true;
            stage.ShowBoard(false);
            rider.PlaceOnTrack(Mathf.Clamp(d.track, 0, rider.Tracks.Length - 1), d.s, Mathf.Max(8f, d.speed));
        }

        void RestartStage()
        {
            // a clean restart: rebuild the whole stage (every reptile, pod and obstacle comes back), same world
            SaveSystem.PendingLoad = -1; pendingData = null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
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
            string res = stage.Results(clock);
            if (boss && boss.Defeated)
            {
                if (World == 0)
                    res = "WORLD 1 CLEAR!  THORNBACK DEFEATED\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 2");
                else if (World == 1)
                    res = "WORLD 2 CLEAR!  SAND COLOSSUS DEFEATED\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 3");
                else if (World == 2)
                    res = "WORLD 3 CLEAR!  THE AURORA WARDEN IS DEFEATED\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 4");
                else if (World == 3)
                    res = $"WORLD 4 CLEAR!  THE TEMPEST LEVIATHAN IS DEFEATED\nSonic booms {(SpeedFX.I ? SpeedFX.I.Booms : 0)}   Gear found {Gear.Collected}\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 5");
                else if (World == 4)
                    res = $"WORLD 5 CLEAR!  THE ETERNAL LEVIATHAN IS PURIFIED\nThe Abyssal Core is yours.   Gear found {Gear.Collected}\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 6");
                else if (World == 5)
                    res = $"WORLD 6 CLEAR!  THE FORGE LEVIATHAN IS PURIFIED\nThe broken ages are whole.   Gear found {Gear.Collected}\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 7");
                else if (World == 6)
                    res = $"WORLD 7 CLEAR!  THE PRISM LEVIATHAN IS PURIFIED\nThe dream stops shattering.   Gear found {Gear.Collected}\n" + res.Replace("RIDE AGAIN", "ENTER WORLD 8");
                else
                {
                    World8.Restore();
                    res = $"THE ETERNAL MATRIX IS RESTORED!\nNabz healed every guardian of the Eternal Realms.\nGear found {Gear.Collected}\nTHANK YOU FOR PLAYING, HERO\n" + res;
                }
            }
            Hud.Toast(res, 600f);
        }
    }
}

using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Nabz;

/// End-to-end playtest: the AutoPilot rides each world from the start line to the results screen, fighting the
/// boss on the way. Fails on any exception, if the rider never reaches the arena, or if the boss never engages.
/// The full report (jumps, slides, shots, hits, pods, reptiles, boss phases, fps) is written to ci-playtest/.
public class AutopilotPlaytest
{
    [UnityTest, Timeout(1500000)] public IEnumerator World1_SkyIsles() => Ride(0, "WORLD 1  FIRST LIGHT  (Thornback)");
    [UnityTest, Timeout(1500000)] public IEnumerator World2_SunkenDesert() => Ride(1, "WORLD 2  MIRAGE RUN  (Sand Colossus)");
    [UnityTest, Timeout(1500000)] public IEnumerator World3_AuroraSpires() => Ride(2, "WORLD 3  STARFALL  (Aurora Warden)");
    [UnityTest, Timeout(1500000)] public IEnumerator World4_CloudKingdom() => Ride(3, "WORLD 4  SKYBREAKER  (Tempest Leviathan)");
    [UnityTest, Timeout(1500000)] public IEnumerator World5_AbyssalKingdom() => Ride(4, "WORLD 5  DEEP BLUE  (Eternal Leviathan)");
    [UnityTest, Timeout(1500000)] public IEnumerator World6_InfernoCore() => Ride(5, "WORLD 6  FORGE OF AGES  (Forge Leviathan)");
    [UnityTest, Timeout(1500000)] public IEnumerator World7_FracturedDimension() => Ride(6, "WORLD 7  DREAMFALL  (Prism Leviathan)");
    [UnityTest, Timeout(1500000)] public IEnumerator World8_NullCitadel() => Ride(7, "WORLD 8  ETERNITY  (The Eternal One)");

    /// The playtest checks game logic, not pixels: switch every camera off so the software GPU in CI is not the bottleneck.
    static void NoRender()
    {
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        Application.targetFrameRate = -1;
        Time.maximumDeltaTime = 0.1f;
    }

    static IEnumerator Ride(int world, string title)
    {
        LogAssert.ignoreFailingMessages = true;          // we count errors ourselves and report them all
        PlayerPrefs.DeleteAll();
        if (world >= 1) PlayerPrefs.SetInt("nabz_thornback_beaten", 1);
        if (world >= 2) PlayerPrefs.SetInt("nabz_colossus_beaten", 1);
        if (world >= 3) PlayerPrefs.SetInt("nabz_warden_beaten", 1);
        if (world >= 4) PlayerPrefs.SetInt("nabz_leviathan_beaten", 1);
        Bootstrap.World = world; Bootstrap.GoToMenu = false; SaveSystem.PendingLoad = -1;
        // load the real game scene: everything from any previous ride is torn down, a fresh Bootstrap builds the world
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        for (int i = 0; i < 10; i++) yield return null;
        var rider = Object.FindAnyObjectByType<Rider>();
        Assert.IsNotNull(rider, "the ride did not start");
        var ap = AutoPilot.Attach(rider);
        NoRender();
        int restarts = 0, errors = 0, maxTrack = 0, maxPhase = 0;
        Time.timeScale = 2f;
        float t0 = Time.time;
        string partial = "";
        while (Time.time - t0 < 900f)
        {
            if (rider == null)
            {   // the stage restarted itself (missed every ring, or restart): keep riding
                restarts++;
                errors += ap != null ? ap.Errors : 0;
                for (int i = 0; i < 5; i++) yield return null;
                rider = Object.FindAnyObjectByType<Rider>();
                if (rider == null) break;
                ap = AutoPilot.Attach(rider);
                NoRender();
            }
            maxTrack = Mathf.Max(maxTrack, rider.TrackIndex);
            if (Boss.I != null) maxPhase = Mathf.Max(maxPhase, Boss.I.Phase);
            if (rider.State == Rider.Mode.Done) break;
            if (Time.frameCount % 600 == 0)
            {
                Directory.CreateDirectory("ci-playtest");
                File.WriteAllText($"ci-playtest/world{world + 1}_progress.txt", $"t {Time.time - t0:0}s track {rider.TrackIndex} s {rider.S:0} state {rider.State} boss {(Boss.I != null ? Boss.I.Phase : -1)} errors {(ap != null ? ap.Errors : 0)} {(rider.State == Rider.Mode.Fly ? rider.FlightInfo : "")}\n" + (ap != null ? ap.Log.ToString() : ""));
            }
            yield return null;
        }
        Time.timeScale = 1f;
        float secs = Time.time - t0;
        string report = (ap != null ? ap.Report(title, secs) : partial) + $"restarts {restarts}  overall furthest track {maxTrack}  overall boss phase {maxPhase}\n"
            + (world >= 3 ? $"booms {(SpeedFX.I != null ? SpeedFX.I.Booms : -1)}  gear collected {Gear.Collected}  wings level {Progression.WingLevel}\n" : "");
        errors += ap != null ? ap.Errors : 0;
        Directory.CreateDirectory("ci-playtest");
        File.WriteAllText($"ci-playtest/world{world + 1}.txt", report);
        Debug.Log("[Playtest]\n" + report);
        Object.Destroy(ap != null ? ap.gameObject : null);
        Assert.AreEqual(0, errors, "exceptions/errors during the ride:\n" + report);
        Assert.GreaterOrEqual(maxTrack, rider != null ? rider.Tracks.Length - 1 : 2, "never reached the boss arena:\n" + report);
        Assert.GreaterOrEqual(maxPhase, 1, "the boss never engaged:\n" + report);
    }
}

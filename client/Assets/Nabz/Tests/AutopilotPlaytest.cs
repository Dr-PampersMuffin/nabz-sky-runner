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
        if (world == 1) PlayerPrefs.SetInt("nabz_thornback_beaten", 1);
        Bootstrap.World = world; Bootstrap.GoToMenu = false; SaveSystem.PendingLoad = -1;
        yield return null;
        var fe = Object.FindAnyObjectByType<Nabz.FrontEnd.NabzFrontEnd>();
        if (fe != null) Object.Destroy(fe.gameObject);
        Nabz.FrontEnd.NabzFrontEnd.I = null;
        foreach (var b in Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
        yield return null;
        new GameObject("Nabz").AddComponent<Bootstrap>();
        for (int i = 0; i < 5; i++) yield return null;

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
                File.WriteAllText($"ci-playtest/world{world + 1}_progress.txt", $"t {Time.time - t0:0}s track {rider.TrackIndex} s {rider.S:0} state {rider.State} boss {(Boss.I != null ? Boss.I.Phase : -1)} errors {(ap != null ? ap.Errors : 0)}\n" + (ap != null ? ap.Log.ToString() : ""));
            }
            yield return null;
        }
        Time.timeScale = 1f;
        float secs = Time.time - t0;
        string report = (ap != null ? ap.Report(title, secs) : partial) + $"restarts {restarts}  overall furthest track {maxTrack}  overall boss phase {maxPhase}\n";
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

using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Greymere;

/// Plays Chapter 1 from the bridge to the end card with the autopilot and writes a report.
public class ChapterOnePlaytest
{
    [UnityTest, Timeout(1500000)]
    public IEnumerator ChapterOne_LowTide()
    {
        LogAssert.ignoreFailingMessages = true;
        int errors = 0; var errLines = new System.Text.StringBuilder();
        Application.LogCallback grab = (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception) { errors++; if (errors < 15) errLines.AppendLine(msg + "\n" + st); } };
        Application.logMessageReceived += grab;
        Directory.CreateDirectory("ci-playtest");
        yield return null;
        if (Object.FindAnyObjectByType<Game>() == null) new GameObject("GREYMERE").AddComponent<Game>();
        yield return null; yield return null;
        var ap = new GameObject("AutoPilot").AddComponent<AutoPilot>();
        Player.I.Invulnerable = true;
        Time.timeScale = 2f;
        float t0 = Time.time; int frames = 0; float minFps = 999f;
        while (Time.time - t0 < 1100f && !(Story.I != null && Story.I.Finished))
        {
            frames++;
            if (Time.unscaledDeltaTime > 0f) minFps = Mathf.Min(minFps, 1f / Time.unscaledDeltaTime);
            if (frames % 600 == 0) File.WriteAllText("ci-playtest/chapter1_progress.txt", $"t {Time.time - t0:0}  beat {Story.I.Beat} {Story.I.BeatName}  waypoint {ap.Waypoint}  pos {Player.I.Feet:F1}\n" + ap.Log);
            yield return null;
        }
        Time.timeScale = 1f;
        Application.logMessageReceived -= grab;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== GREYMERE  CHAPTER 1  LOW TIDE ===");
        sb.AppendLine($"game time {Time.time - t0:0}s  frames {frames}");
        sb.AppendLine($"finished {Story.I.Finished}  beat {Story.I.Beat} {Story.I.BeatName}  waypoint {ap.Waypoint}");
        sb.AppendLine($"pipe {Player.I.HasPipe}  key {Story.I.HasKey}  boss {(Story.I.Boss != null ? (Story.I.Boss.Defeated ? "defeated" : "alive") : "not met")}  below {Below.Active}");
        sb.AppendLine($"stuck-and-moved {ap.Teleports}  creatures alive {Monster.All.Count}");
        sb.AppendLine($"errors/exceptions {errors}");
        sb.AppendLine(errLines.ToString());
        sb.AppendLine("--- route ---");
        sb.AppendLine(ap.Log.ToString());
        File.WriteAllText("ci-playtest/chapter1.txt", sb.ToString());
        Debug.Log(sb.ToString());
        Assert.IsTrue(Story.I.Finished, "Chapter 1 did not reach its end");
    }
}

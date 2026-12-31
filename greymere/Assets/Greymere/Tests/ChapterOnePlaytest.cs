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
    public IEnumerator Level1_LowTide() { return Play(1, "level1", "LEVEL 1  LOW TIDE"); }

    [UnityTest, Timeout(1500000)]
    public IEnumerator Level2_TheUndertow() { return Play(2, "level2", "LEVEL 2  THE UNDERTOW"); }

    IEnumerator Play(int level, string file, string title)
    {
        LogAssert.ignoreFailingMessages = true;
        int errors = 0; var errLines = new System.Text.StringBuilder();
        Application.LogCallback grab = (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception) { errors++; if (errors < 15) errLines.AppendLine(msg + "\n" + st); } };
        Application.logMessageReceived += grab;
        Directory.CreateDirectory("ci-playtest");
        yield return null;
        Game.Fresh(level);
        float w0 = Time.realtimeSinceStartup;
        while ((Player.I == null || Story.I == null || Game.Level != level || Object.FindAnyObjectByType<Game>() == null) && Time.realtimeSinceStartup - w0 < 20f) yield return null;
        yield return null; yield return null;
        var ap = new GameObject("AutoPilot").AddComponent<AutoPilot>();
        Player.I.Invulnerable = true;
        Time.timeScale = 2f;
        float t0 = Time.time; int frames = 0; float minFps = 999f;
        float r0 = Time.realtimeSinceStartup;
        while (Time.time - t0 < 1100f && Time.realtimeSinceStartup - r0 < 720f && !(Story.I != null && Story.I.Finished))
        {
            frames++;
            if (Time.unscaledDeltaTime > 0f) minFps = Mathf.Min(minFps, 1f / Time.unscaledDeltaTime);
            if (frames % 600 == 0) File.WriteAllText($"ci-playtest/{file}_progress.txt", $"t {Time.time - t0:0}  beat {Story.I.Beat} {Story.I.BeatName}  waypoint {ap.Waypoint}  pos {Player.I.Feet:F1}\n" + ap.Log);
            yield return null;
        }
        Time.timeScale = 1f;
        Application.logMessageReceived -= grab;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"=== GREYMERE  {title} ===");
        sb.AppendLine($"game time {Time.time - t0:0}s  frames {frames}");
        sb.AppendLine($"finished {Story.I.Finished}  beat {Story.I.Beat} {Story.I.BeatName}  waypoint {ap.Waypoint}");
        sb.AppendLine(level == 1 ? $"pipe {Player.I.HasPipe}  ward key {Story.I.HasKey}  boss {(Story.I.Boss != null ? (Story.I.Boss.Defeated ? "defeated" : "alive") : "not met")}  below {Below.Active}" : $"valves turned {Sewer.Turned}/3  objective {Story.I.Objective}");
        sb.AppendLine($"stuck-and-moved {ap.Teleports}  creatures alive {Monster.All.Count}");
        sb.AppendLine($"errors/exceptions {errors}");
        sb.AppendLine(errLines.ToString());
        sb.AppendLine("--- route ---");
        sb.AppendLine(ap.Log.ToString());
        File.WriteAllText($"ci-playtest/{file}.txt", sb.ToString());
        Object.Destroy(ap.gameObject);
        Debug.Log(sb.ToString());
        Assert.IsTrue(Story.I.Finished, title + " did not reach its end");
    }
}

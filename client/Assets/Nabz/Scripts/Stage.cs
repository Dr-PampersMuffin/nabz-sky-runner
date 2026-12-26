using UnityEngine;

namespace Nabz
{
    /// Stage objectives, the progress gauge and the results card for a stage.
    /// Targets come from what is actually placed in the stage, so the numbers are always reachable.
    ///
    /// FIRST LIGHT objectives
    ///   1. Reach the Sky Crown                  (finish)        required
    ///   2. Collect N Aether Shards              (~70% of all)   star
    ///   3. Fly through every Crown Gate                         star
    ///   4. Pop M Scout Drones                                   star
    ///   bonus: beat the par time                                shown on results
    public class Stage : MonoBehaviour
    {
        public static Stage I;
        public static int ShardsGot, GatesPassed, DronesPopped, PodsOpened, Dodges, ReptilesBeaten, Hits;

        public string Name = "FIRST LIGHT";
        public int TotalShards, TotalGates, TotalDrones;
        public int ShardTarget, DroneTarget;
        public float ParSeconds;

        Rider rider;
        float lenA, lenB;
        float[] lens;
        Transform gauge, fill, marker;
        TextMesh gaugeText, board;
        const float GaugeW = 1.6f;

        public static string[] Milestones = { "PLUNGE", "SKY DIVE", "CAVE", "STORM", "BOSS" };
        public static float[] MilestoneAt = { 0.13f, 0.45f, 0.6f, 0.78f, 0.97f };
        public static string StageLine = "<color=#FFC83D>STAGE 1</color>  <color=#3FE3F0>FIRST LIGHT</color>";
        public static string BossName = "THORNBACK";

        public static Stage Create(Rider r, int shards, int gates, int drones)
        {
            var s = new GameObject("Stage").AddComponent<Stage>();
            I = s;
            s.rider = r;
            s.TotalShards = shards; s.TotalGates = gates; s.TotalDrones = drones;
            s.ShardTarget = Mathf.Max(10, Mathf.RoundToInt(shards * 0.7f / 10f) * 10);
            s.DroneTarget = Mathf.Min(5, drones);
            s.lens = new float[r.Tracks.Length]; for (int i = 0; i < r.Tracks.Length; i++) s.lens[i] = r.Tracks[i].Length;
            s.lenA = s.lens[0]; s.lenB = 0f; for (int i = 1; i < s.lens.Length - 1; i++) s.lenB += s.lens[i];
            s.ParSeconds = Mathf.Round(((s.lenA + s.lenB) / 22f + 75f) / 5f) * 5f;   // + time for the boss
            s.BuildGauge();
            s.BuildBoard();
            ResetCounts();
            return s;
        }

        public static void ResetCounts() { ShardsGot = 0; GatesPassed = 0; DronesPopped = 0; PodsOpened = 0; Dodges = 0; ReptilesBeaten = 0; Hits = 0; }

        public static TextMesh Text(Transform parent, Vector3 pos, float size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var tm = g.AddComponent<TextMesh>();
            tm.font = Resources.Load<Font>("NabzFX/NabzFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            g.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            tm.fontSize = 72; tm.characterSize = size; tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.richText = true; tm.color = c;
            return tm;
        }

        /// Progress gauge: a bar floating ahead and above you (moves with your body, not your head),
        /// with a Nabz marker sliding along it and the stage milestones marked.
        void BuildGauge()
        {
            gauge = new GameObject("StageGauge").transform;
            gauge.SetParent(rider.transform, false);
            gauge.localPosition = new Vector3(0f, 2.75f, 3.6f);
            var back = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.04f, 0.1f, 0.24f)), gauge, Vector3.zero, new Vector3(GaugeW + 0.06f, 0.09f, 0.01f));
            back.name = "Back";
            fill = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Gfx.Gold), gauge, new Vector3(-GaugeW * 0.5f, 0f, -0.006f), new Vector3(0.001f, 0.055f, 0.01f)).transform;
            for (int i = 0; i < Milestones.Length; i++)
            {
                float x = -GaugeW * 0.5f + GaugeW * MilestoneAt[i];
                Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Gfx.Teal), gauge, new Vector3(x, 0f, -0.012f), new Vector3(0.012f, 0.11f, 0.01f));
                var t = Text(gauge, new Vector3(x, -0.12f, -0.01f), 0.012f, Color.white);
                t.text = Milestones[i];
            }
            marker = Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(Gfx.Coral), gauge, new Vector3(-GaugeW * 0.5f, 0f, -0.02f), Vector3.one * 0.08f).transform;
            gaugeText = Text(gauge, new Vector3(0f, 0.16f, -0.01f), 0.016f, Color.white);
            gauge.gameObject.SetActive(false);
        }

        /// Objectives board shown on the start ledge before the countdown.
        void BuildBoard()
        {
            var g = new GameObject("ObjectivesBoard").transform;
            g.SetParent(rider.transform, false);
            g.localPosition = new Vector3(0f, 1.75f, 3.0f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.04f, 0.1f, 0.24f)), g, new Vector3(0f, 0f, 0.02f), new Vector3(2.1f, 1.25f, 0.01f));
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Gfx.Gold), g, new Vector3(0f, 0f, 0.03f), new Vector3(2.16f, 1.31f, 0.005f));
            board = Text(g, new Vector3(0f, 0f, 0f), 0.02f, Color.white);
            board.text =
                StageLine + "\n\n" +
                $"<color=#8BEA4B>1</color>  Beat <color=#FF6B4A>{BossName}</color> and ride through the portal\n" +
                $"<color=#8BEA4B>2</color>  Collect <color=#3FE3F0>{ShardTarget}</color> Aether Shards  (of {TotalShards})\n" +
                $"<color=#8BEA4B>3</color>  Fly through all <color=#FFC83D>{TotalGates}</color> Crown Gates\n" +
                $"<color=#8BEA4B>4</color>  Pop <color=#FF6B4A>{DroneTarget}</color> Scout Drones  (point left hand + X)\n\n" +
                $"Par time  <color=#B98CFF>{ParSeconds / 60:0}:{ParSeconds % 60:00}</color>      Each objective = 1 star";
        }

        public void ShowBoard(bool on)
        {
            board.transform.parent.gameObject.SetActive(on);
            gauge.gameObject.SetActive(!on);
        }

        public static float[] Gaps = { 60f, 380f, 70f };
        public float Progress()
        {
            if (rider.State == Rider.Mode.Done) return 1f;
            int ride = lens.Length - 1;                          // the last track is the boss arena
            if (rider.TrackIndex >= ride) return Boss.I != null && Boss.I.Defeated ? 0.99f : 0.95f;
            float total = 0f;
            for (int i = 0; i < ride; i++) total += lens[i] + Gaps[Mathf.Min(i, Gaps.Length - 1)];
            total /= 0.95f;
            float before = 0f;
            for (int i = 0; i < rider.TrackIndex; i++) before += lens[i] + Gaps[Mathf.Min(i, Gaps.Length - 1)];
            if (rider.State == Rider.Mode.Fly || rider.State == Rider.Mode.Gap)
            {
                float span = Gaps[Mathf.Min(rider.TrackIndex, Gaps.Length - 1)];
                var land = rider.Tracks[Mathf.Min(rider.TrackIndex + 1, rider.Tracks.Length - 1)];
                float d = Vector3.Distance(rider.transform.position, land.PosAt(0f));
                return Mathf.Clamp01((before + lens[rider.TrackIndex] + Mathf.Clamp(span - d, 0f, span)) / total);
            }
            float sNow = rider.S;
            if (rider.OnBranch)
            {
                var main = rider.Tracks[rider.TrackIndex];
                sNow = rider.BranchFrom + rider.S / Mathf.Max(1f, rider.Path.Length) * (rider.BranchTo - rider.BranchFrom);
            }
            return Mathf.Clamp01((before + sNow) / total);
        }

        void LateUpdate()
        {
            // during the boss fight the life bars take the gauge's place, so nothing stacks up in view
            bool inArena = rider.TrackIndex >= rider.Tracks.Length - 1 && rider.State != Rider.Mode.Intro;
            if (!board.transform.parent.gameObject.activeSelf && gauge.gameObject.activeSelf == inArena) gauge.gameObject.SetActive(!inArena);
            if (!gauge.gameObject.activeSelf) return;
            float p = Progress();
            fill.localScale = new Vector3(Mathf.Max(0.001f, GaugeW * p), 0.055f, 0.01f);
            fill.localPosition = new Vector3(-GaugeW * 0.5f + GaugeW * p * 0.5f, 0f, -0.006f);
            marker.localPosition = new Vector3(-GaugeW * 0.5f + GaugeW * p, 0f, -0.02f);
            string ok(bool b) => b ? "<color=#8BEA4B>OK</color>" : "";
            gaugeText.text =
                $"<color=#3FE3F0>{ShardsGot}/{ShardTarget}</color> SHARDS {ok(ShardsGot >= ShardTarget)}    " +
                $"<color=#FFC83D>{GatesPassed}/{TotalGates}</color> GATES {ok(GatesPassed >= TotalGates)}    " +
                $"<color=#FF6B4A>{DronesPopped}/{DroneTarget}</color> DRONES {ok(DronesPopped >= DroneTarget)}    " +
                $"{Mathf.RoundToInt(p * 100)}%";
        }

        /// Results card text for the finish.
        public string Results(float seconds)
        {
            int stars = 1 + (ShardsGot >= ShardTarget ? 1 : 0) + (GatesPassed >= TotalGates ? 1 : 0) + (DronesPopped >= DroneTarget ? 1 : 0);
            string starRow = "STARS  " + new string('*', stars) + "<color=#556070>" + new string('*', 4 - stars) + "</color>";
            int s = Mathf.RoundToInt(seconds);
            bool par = seconds <= ParSeconds;
            string tick(bool b) => b ? "<color=#8BEA4B>DONE</color>" : "<color=#FF6B4A>MISSED</color>";
            return
                "<color=#FFC83D>STAGE CLEAR!</color>\n" +
                $"<color=#FFC83D>{starRow}</color>\n\n" +
                $"Beat {BossName}   {tick(true)}\n" +
                $"Shards  {ShardsGot}/{ShardTarget}   {tick(ShardsGot >= ShardTarget)}\n" +
                $"Crown Gates  {GatesPassed}/{TotalGates}   {tick(GatesPassed >= TotalGates)}\n" +
                $"Drones  {DronesPopped}/{DroneTarget}   {tick(DronesPopped >= DroneTarget)}\n" +
                $"Reptiles beaten {ReptilesBeaten}   Pods {PodsOpened}   Dodges {Dodges}   Hits {Hits}\n" +
                $"Time  {s / 60}:{s % 60:00}  (par {ParSeconds / 60:0}:{ParSeconds % 60:00})  {(par ? "<color=#8BEA4B>UNDER PAR!</color>" : "")}\n\n" +
                "<color=#8BEA4B>A</color>  RIDE AGAIN        <color=#FF6B4A>B</color>  MAIN MENU";
        }
    }
}

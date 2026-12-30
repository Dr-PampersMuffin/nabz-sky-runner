using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Greymere
{
    /// Automated playtest driver: walks Chapter 1 from the bridge to the end card through the Bot inputs,
    /// the way a player would (it walks, climbs, picks up, opens doors and swings the pipe at whatever is close).
    public class AutoPilot : MonoBehaviour
    {
        enum A { Walk, Use, Climb, WaitShift, Boss }
        struct W { public Vector3 p; public A a; public W(float x, float y, float z, A a = A.Walk) { p = new Vector3(x, y, z); this.a = a; } }
        readonly List<W> route = new List<W>
        {
            new W(1.5f, 0f, -10f), new W(0f, 0f, 30f), new W(0f, 0f, 55f), new W(8.5f, 0f, 61f), new W(14f, 0f, 61f), new W(17.6f, 0f, 60.5f, A.Use),
            new W(14f, 0f, 61f), new W(8f, 0f, 61f), new W(0f, 0f, 75f), new W(0f, 0f, 182f), new W(0f, 0f, 189f, A.Climb), new W(0f, 0f, 192f),
            new W(27.5f, 0f, 196f), new W(25.3f, 0f, 205f), new W(22.5f, 4f, 205f, A.Climb), new W(21f, 4f, 205f), new W(20f, 4f, 207f),
            new W(20f, 0f, 220f), new W(20f, 0f, 224f), new W(-12f, 0f, 224f), new W(-12f, 0f, 220f), new W(-14f, 0f, 207.5f, A.Use),
            new W(-12f, 0f, 220f), new W(-12f, 0f, 224f), new W(10f, 0f, 224.6f, A.Use), new W(10f, 0f, 230f), new W(10f, 0f, 231f, A.WaitShift),
            new W(10f, 0f, 224.6f), new W(19f, 0f, 224.6f), new W(19f, 0f, 231f), new W(19f, 0f, 233f, A.Boss),
            new W(19f, 0f, 224.6f), new W(-12f, 0f, 224f), new W(-12f, 0f, 220f), new W(-14f, 0f, 203f), new W(-14f, 0f, 199f), new W(-14f, 0f, 191f),
        };
        int i; float stuckT, lastDist = 999f, useT;
        public int Teleports; public int Waypoint => i;
        public readonly StringBuilder Log = new StringBuilder();

        void Start() { GInput.Bot.Active = true; }
        void OnDestroy() { GInput.Bot.Active = false; GInput.Bot.Move = Vector3.zero; GInput.Bot.Use = GInput.Bot.Climb = false; }

        void Update()
        {
            var p = Player.I; var st = Story.I; if (p == null || st == null) return;
            GInput.Bot.Use = false; GInput.Bot.Climb = false; GInput.Bot.Light = false;
            if (st.Held || i >= route.Count) { GInput.Bot.Move = Vector3.zero; return; }
            var w = route[i];
            Vector3 goal = w.p;
            if (w.a == A.Boss && st.Boss != null && !st.Boss.Defeated && st.Boss.Cart != null && st.Boss.Cart.Alive) goal = st.Boss.Cart.HitPoint;
            Vector3 to = goal - p.Feet; to.y = 0f;
            float d = to.magnitude;
            bool arrived = d < (w.a == A.Boss ? 1.6f : 0.9f);
            if (w.a == A.Climb) { GInput.Bot.Climb = true; arrived = Mathf.Abs(p.Feet.y - w.p.y) < 0.4f && d < 1.6f && !p.Climbing; }
            GInput.Bot.Move = arrived && w.a != A.Climb ? Vector3.zero : to.normalized * Mathf.Min(3.2f, d * 1.5f + 0.6f);
            if (arrived)
            {
                bool done = true;
                switch (w.a)
                {
                    case A.Use:
                        useT += Time.deltaTime; GInput.Bot.Use = useT > 0.3f && Time.frameCount % 20 == 0;
                        done = (i == 5 && p.HasPipe) || (i == 21 && st.HasKey) || (i == 24 && Town.I.Ward4.IsOpen) || useT > 12f;
                        break;
                    case A.WaitShift: done = Below.Active; break;
                    case A.Boss: done = st.Boss != null && st.Boss.Defeated; break;
                }
                if (w.a == A.Boss && !done) GInput.Bot.Move = Vector3.zero;
                if (done) { Log.AppendLine($"{Time.time:0}s  waypoint {i} {w.a} at {p.Feet:F0}  beat {st.BeatName}"); i++; useT = 0f; stuckT = 0f; lastDist = 999f; }
                return;
            }
            // stuck? a player would back off and try again; after 12 s the test notes it and moves on
            if (d < lastDist - 0.2f) { lastDist = d; stuckT = 0f; }
            else stuckT += Time.deltaTime;
            if (stuckT > 4f && stuckT < 4.1f) GInput.Bot.Move = Vector3.Cross(Vector3.up, to.normalized) * 2f;
            if (stuckT > 12f)
            {
                Teleports++; Log.AppendLine($"{Time.time:0}s  STUCK before waypoint {i} at {p.Feet:F1}, moved on");
                p.Teleport(w.p + Vector3.up * 0.1f, p.transform.eulerAngles.y); stuckT = 0f; lastDist = 999f;
            }
        }
    }
}

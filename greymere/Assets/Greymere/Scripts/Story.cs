using System.Collections;
using UnityEngine;

namespace Greymere
{
    /// CHAPTER 1: LOW TIDE. Daniel Hale wakes by his car at the broken bridge, walks Mill Row in the fog,
    /// takes shelter in his father's old diner, climbs into St. Brannoch Hospital, and in Ward 4 the town turns.
    public class Story : MonoBehaviour
    {
        public static Story I;
        public bool Held;                        // the player cannot walk (title cards)
        public int Beat;                         // progress, read by the autopilot and the playtest report
        public string BeatName = "intro";
        public bool HasKey, Finished;
        public Nurse Boss;
        public int Deaths;
        Vector3 respawn; float respawnYaw;
        bool busy, outsideBelow, chase;
        Town town;

        public static Story Create(Town t) { var g = new GameObject("Story"); I = g.AddComponent<Story>(); I.town = t; return I; }

        public void Say(string s, float sec = 4f) => Fx.Say(s, sec);

        Player P => Player.I;
        float Dist(Vector3 a) => Vector3.Distance(Flat(P.Feet), Flat(a));
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        void Set(int b, string name) { Beat = b; BeatName = name; Debug.Log($"[Story] beat {b} {name}"); }
        public void SetBeat(int b, string name) => Set(b, name);
        void Respawn(Vector3 at, float yaw) { respawn = at; respawnYaw = yaw; }

        public string Objective = "";
        public void SetObjective(string o) { Objective = o; Say("OBJECTIVE:  " + o, 5f); }
        public Weather Sky;

        void Start()
        {
            if (Game.Level == 2) { Respawn(Sewer.StartPos, 0f); StartCoroutine(Sewer.Run(this)); }
            else { Respawn(town.StartPos, 0f); StartCoroutine(Run()); }
        }

        IEnumerator Run()
        {
            // ---------------- title
            Held = true;
            Fx.FadeNow(1f, Color.black);
            Below.Fog();
            yield return new WaitForSeconds(0.5f);
            Snd.Head("radio_static", 0.5f, 0.8f);
            Fx.Card("G R E Y M E R E");
            yield return new WaitForSeconds(4f);
            Fx.Card("LEVEL 1\n\nLOW TIDE");
            yield return new WaitForSeconds(3.5f);
            Fx.Card("OBJECTIVE\n\nFIND THE KEY");
            yield return new WaitForSeconds(3f);
            Fx.Card("");
            Snd.Ambience("amb_fog", 0.75f);
            Snd.Music("music_weary", 0.32f);
            Sky = Weather.Create();
            Fx.Fade(0f, Color.black);
            yield return new WaitForSeconds(2f);
            Held = false;
            Objective = "Find the key";
            Sky.Strike(1.2f);
            Set(1, "bridge");
            Say("The bridge is gone.  Behind me there is only fog.", 4.5f);
            yield return new WaitForSeconds(5f);
            Snd.Head("cassette_voice", 0.9f);
            Say("The tape plays by itself.  My own voice:\n\"...come back for her...\"", 5f);
            yield return new WaitForSeconds(5.5f);
            Say("Put your hands on the ground and push to move, like an ape.\nPull on walls to climb.  Right trigger: flashlight.  B: objective.", 8f);
            StartCoroutine(GateHint());
            Shoes.Spawn(town.Root, new[] { new Vector3(1f, 0f, -8f), new Vector3(0.5f, 0f, 20f), new Vector3(2f, 0f, 48f), new Vector3(7.5f, 0f, 60.5f), new Vector3(12f, 0f, 61f) });
            Director.I.Tension = 0.4f;

            // ---------------- Mill Row: something is in the road
            yield return new WaitUntil(() => P.Feet.z > 22f);
            Set(2, "mill row");
            var crosser = Drowned.Spawn(new Vector3(-12f, 0f, 46f), 90f, false, 11);
            crosser.HearRange = 4f;
            Say("Small wet footprints.  Child-sized.  Leading on ahead.", 4f);
            Director.I.LevelScare = StreetScare;
            yield return new WaitUntil(() => Dist(town.DinerInside) < 3f || P.Feet.z > 80f);

            // ---------------- the diner: safe room 1
            if (Dist(town.DinerInside) < 3.5f)
            {
                Set(3, "diner");
                Respawn(town.DinerInside, 90f);
                Snd.Music("music_safe", 0.55f); Director.I.Calm(90f);
                Say("Hale's Diner.  Dad's place, before the ferry.\nThe lights still work.  Nothing follows me in here.", 6f);
            }
            Pickup.Make(new Vector3(18.6f, 1.06f, 58.2f), "note", () => Say("Scrawled on a napkin, in my handwriting:\n\"SHE IS IN WARD 4.  DON'T LET THEM TURN THE LIGHTS OFF.\"", 7f));
            Pickup.Make(town.PipeAt, "pipe", () => { P.GivePipe(); Say("A steel pipe.  Swing it like you mean it.", 4f); });
            yield return new WaitUntil(() => P.HasPipe || P.Feet.z > 80f);
            yield return new WaitForSeconds(3f);
            Snd.Head("radio_static", 0.6f);
            if (P.Feet.z < 80f) Say("THE RADIO:  \"...this is Mr. Quiet, keeping you company on the long night.\nSt. Brannoch is taking visitors, Danny.  She's been waiting since seven...\"", 8f);
            yield return new WaitUntil(() => P.Feet.x < 9.5f || P.Feet.z > 75f);

            // ---------------- the street wakes up
            Set(4, "the drowned");
            Snd.Music(null);
            Director.I.Tension = 0.8f;
            Drowned.Spawn(new Vector3(-1.5f, 0f, 70f), 0f, true, 21);
            Drowned.Spawn(new Vector3(2f, 0f, 76f), 0f, true, 22);
            Drowned.Spawn(new Vector3(-2f, 0f, 125f), 180f, false, 23);
            Drowned.Spawn(new Vector3(3f, 0f, 150f), 200f, false, 24);
            Say("Something is climbing out of the puddles.", 3.5f);
            Snd.Head("stinger", 0.7f);
            yield return new WaitUntil(() => P.Feet.z > 176f);

            // ---------------- the hospital gate
            Set(5, "gate");
            Say("St. Brannoch.  The gate is chained.\nGrip the bars and climb.", 5f);
            yield return new WaitUntil(() => P.Feet.z > 187.2f);
            Set(6, "grounds");
            Respawn(town.GateOver, 0f);
            Snd.Ambience("amb_hospital", 0.5f);
            Say("Every window is black.", 3f);
            float hintT = 0f;
            while (P.Feet.y < 3.5f)
            {
                hintT += Time.deltaTime;
                if (Dist(town.LobbyDoor) < 3f && hintT > 3f) { hintT = -20f; Say("Chained from the inside.\nThere's a fire escape round the east side.", 5f); }
                if (hintT > 40f) { hintT = 0f; Say("The fire escape.  East wall.", 4f); }
                yield return null;
            }

            // ---------------- stair room: safe room 2
            yield return new WaitUntil(() => Vector3.Distance(P.Feet, town.StairRoom) < 3.5f);
            Set(7, "stair room");
            Respawn(town.StairRoom, 180f);
            Below.Indoors(1f);
            Snd.Music("music_safe", 0.4f); Director.I.Calm(60f);
            Say("Inside.  It's dark as the lake.\nSomewhere in here, a baby is crying.", 6f);
            Sky.Indoors = true;
            Director.I.LevelScare = HospitalScare;
            StartCoroutine(Cries());
            yield return new WaitUntil(() => P.Feet.y < 1f && P.Feet.z > 216f);

            // ---------------- the corridor
            Set(8, "corridor");
            Snd.Music(null); Snd.Ambience("amb_hospital", 0.8f);
            Director.I.Tension = 1f;
            Drowned.Spawn(new Vector3(-20f, 0f, 224f), 90f, false, 31);
            Sister.Spawn(new Vector3(12f, 0f, 223.5f), 270f, 51);
            Sister.Spawn(new Vector3(-19f, 0f, 233f), 180f, 52);
            Sister.Spawn(new Vector3(-20f, 0f, 212f), 90f, 53);
            StartCoroutine(WardThreeBurst());
            var sleeper = Drowned.Spawn(new Vector3(-9f, 0.7f, 236f), 0f, false, 32); sleeper.Dormant = true;
            StartCoroutine(Sleeper(sleeper));
            var key = Pickup.Make(town.KeyAt, "key", () =>
            {
                HasKey = true; Say("WARD 4.  The tag is wet.  It's not the key I need.", 3.5f);
                Snd.At("slam", new Vector3(-12f, 1f, 222f), 1f, 0.9f, 30f);
                P.Flicker(1.5f);
                StartCoroutine(BehindYou());
            });
            Say("Reception should have keys.", 3f);
            yield return new WaitUntil(() => HasKey);
            Set(9, "ward 4 key");
            yield return new WaitUntil(() => town.Ward4.IsOpen);
            // someone in the far bed, under the sheet, too still
            var body = G.MeshObj("SheetBody", G.Blob(55, 0.5f), G.Tex("gown", new Color(0.8f, 0.8f, 0.78f), 1f, 0.2f), town.Root);
            body.transform.position = new Vector3(10f, 0.95f, 236f); body.transform.localScale = new Vector3(0.6f, 0.35f, 1.8f);
            Say("Someone is in the far bed.  Sheet over the face.", 4f);
            yield return new WaitUntil(() => P.Feet.z > 228.4f && P.Feet.x > 6.3f && P.Feet.x < 13.8f);
            // it sits up
            Snd.At("scream", body.transform.position, 1f, 0.75f, 15f); Snd.Head("stinger", 1f); GInput.Rumble(1f, 0.5f);
            for (float k = 0f; k < 1f; k += Time.deltaTime * 3f) { body.transform.rotation = Quaternion.Euler(-70f * k, 0f, 0f); body.transform.position = new Vector3(10f, 0.95f + k * 0.6f, 236f - k * 0.6f); yield return null; }

            // ---------------- THE SHIFT
            Set(10, "the shift");
            Director.I.Enabled = false;
            yield return StartCoroutine(Below.Shift(P.Feet));
            Set(11, "the below");
            if (body != null) Destroy(body);
            Director.I.Enabled = true; Director.I.Tension = 1f;
            Say("The Below.\nThey can see the light.", 4f);
            Wickman.Spawn(new Vector3(-12f, 0f, 224f), 90f, 41);
            Wickman.Spawn(new Vector3(2f, 0f, 224.2f), 270f, 42);
            town.Theatre.Locked = false;
            yield return new WaitForSeconds(5f);
            town.Theatre.Open(true);
            Say("The theatre door slams open.  Something is breathing in there.", 4f);
            yield return new WaitUntil(() => Dist(town.TheatreInside) < 3f);

            // ---------------- THE NIGHT NURSE
            Set(12, "night nurse");
            town.Theatre.Close(true); town.Theatre.Locked = true; town.Theatre.LockedText = "Shut.  Something is holding it.";
            Boss = Nurse.Spawn(new Vector3(19f, 0f, 238f), 180f);
            Snd.Head("stinger", 1f); Snd.Music("music_chase", 0.8f);
            Say("THE NIGHT NURSE.\nShe brings the dead back.  Break her cart!", 5f);
            yield return new WaitUntil(() => Boss.Defeated);
            bool gotKey = false;
            // the cart's drawer bursts open and a key skids across the tiles to your feet
            Vector3 fw = P.Head.forward; fw.y = 0f; fw.Normalize();
            Vector3 keyAt = P.Feet + fw * 0.7f + Vector3.up * 0.06f;
            Pickup.Make(keyAt, "key", () => { gotKey = true; Say("THE KEY.  Iron, heavy, a tag:  STORM DRAIN.", 4f); });
            Snd.At("hit_metal", keyAt, 0.8f, 1.7f, 15f);
            Say("The cart's drawer bursts open.  A key skids across the tiles to my feet.", 4.5f);
            yield return new WaitUntil(() => gotKey);
            Objective = "Get back to the storm drain by the bridge";

            // ---------------- the Ferryman
            Set(13, "the ferryman");
            Snd.Music(null);
            town.Theatre.Locked = false; town.Theatre.Open(true);
            if (town.FrontChains) Destroy(town.FrontChains.gameObject);
            town.OpenGate();
            town.FrontDoor.Locked = false; town.FrontDoor.Open(true);
            Snd.At("hit_metal", town.LobbyDoor + Vector3.up, 1f, 0.6f, 50f);
            yield return new WaitForSeconds(2f);
            var ferry = Ferryman.Spawn(Vector3.zero);
            ferry.Activate(new Vector3(-21f, 0f, 224f));
            Snd.Head("bell", 0.8f, 0.6f);
            Say("Chains falling, far away.  The front doors.\nAnd something else.  Dragging iron.\nDon't look at it.  Don't stop looking at it.  RUN.", 7f);
            yield return new WaitForSeconds(7f);
            SetObjective("Get back to the storm drain by the bridge");
            yield return new WaitUntil(() => P.Feet.z < 199f && P.Feet.x < 0f);

            // ---------------- outside: the Below has followed
            Set(14, "outside");
            Below.ConvertAll(); outsideBelow = true;
            RenderSettings.fogColor = new Color(0.12f, 0.02f, 0.01f); RenderSettings.fogDensity = 0.07f;
            Snd.Head("bell", 1f, 0.5f);
            Say("The street is rust and meat.  The bell is coming from the lake.", 4f);
            Sky.Indoors = false; Snd.Music("music_weary", 0.4f);
            Drowned.Spawn(new Vector3(-2f, 0f, 150f), 0f, true, 61); Drowned.Spawn(new Vector3(2f, 0f, 110f), 0f, true, 62);
            Drowned.Spawn(new Vector3(-1f, 0f, 70f), 0f, true, 63); Sister.Spawn(new Vector3(1f, 0f, 30f), 0f, 64);
            Director.I.LevelScare = StreetScare;
            yield return new WaitUntil(() => Vector3.Distance(P.Feet, Town.I.SewerGateAt) < 2.8f);
            Say("The key turns in the padlock.", 2f);
            Snd.At("gate_open", Town.I.SewerGateAt + Vector3.up, 1f, 1f, 30f);
            for (float k = 0f; k < 1f; k += Time.deltaTime * 0.5f) { if (Town.I.SewerBars) Town.I.SewerBars.localPosition = new Vector3(0f, 1f + k * 1.9f, 0.3f); yield return null; }

            // ---------------- end of chapter
            Set(15, "end");
            Finished = true;
            ferry.Deactivate();
            Fx.Fade(1f, new Color(0.9f, 0.9f, 0.88f));
            Snd.Ambience("silence", 0f); Snd.Head("bell", 1f, 0.45f);
            yield return new WaitForSeconds(3f);
            Held = true;
            Fx.Card("LEVEL 1:  LOW TIDE  -  COMPLETE\n\nThe woman on the tape was never in Ward 4.\n\nYou climb down into the dark under Greymere.");
            yield return new WaitForSeconds(7f);
            Fx.Card("LEVEL 2\n\nTHE UNDERTOW");
            yield return new WaitForSeconds(3f);
            Game.Load(2);
        }

        IEnumerator GateHint()
        {
            while (Vector3.Distance(P.Feet, town.SewerGateAt) > 4f) { if (Beat > 3) yield break; yield return null; }
            Say("A storm drain, locked with a padlock.  Water runs out of it.\nThe key must be somewhere in this town.", 5f);
        }

        /// Babies crying behind the walls of the hospital, never where you are.
        IEnumerator Cries()
        {
            Vector3[] rooms = { new Vector3(-19f, 1f, 236f), new Vector3(-9f, 1f, 236f), new Vector3(1f, 1f, 236f), new Vector3(10f, 1f, 236f), new Vector3(-14f, 1f, 210f), new Vector3(-21f, 1f, 224f) };
            while (Beat >= 7 && Beat < 14)
            {
                yield return new WaitForSeconds(Random.Range(10f, 22f));
                var at = rooms[Random.Range(0, rooms.Length)];
                if (Vector3.Distance(at, P.Feet) > 5f) Snd.At("baby_cry_" + Random.Range(0, 3), at, Below.Active ? 1f : 0.7f, Below.Active ? 0.85f : 1f, 30f);
            }
        }

        /// A toddler's silhouette runs across the corridor ahead, screaming, and is gone.
        bool HospitalScare(Player p)
        {
            Vector3 f = p.Head.forward; f.y = 0f; f.Normalize();
            Vector3 c = p.Feet + f * 7f;
            if (c.z < 222.3f || c.z > 225.7f) { if (Random.value < 0.5f) { Snd.At("baby_cry_" + Random.Range(0, 3), p.Feet - f * 6f + Vector3.up, 0.9f, 0.9f, 20f); return true; } return false; }
            Vector3 side = Vector3.Cross(Vector3.up, f);
            ShadowChild.Run(new Vector3(c.x, 0f, 222.4f), new Vector3(c.x + side.x * 0.1f, 0f, 225.6f));
            return true;
        }

        bool StreetScare(Player p)
        {
            Vector3 f = p.Head.forward; f.y = 0f; f.Normalize();
            Vector3 c = p.Feet + f * 12f;
            if (Random.value < 0.5f) { ShadowChild.Run(new Vector3(-6f, 0f, c.z), new Vector3(6f, 0f, c.z + 2f)); return true; }
            Sky?.Strike(0.3f); Snd.At("baby_cry_" + Random.Range(0, 3), c + Vector3.up * 3f + Vector3.Cross(Vector3.up, f) * 10f, 0.8f, 0.9f, 30f);
            return true;
        }

        /// When you take the ward key: the lights flicker, and when you turn round she is already there.
        IEnumerator BehindYou()
        {
            yield return new WaitForSeconds(2.2f);
            Vector3 back = -P.Head.forward; back.y = 0f; back.Normalize();
            var s = Sister.Spawn(P.Feet + back * 1.7f, Quaternion.LookRotation(-back).eulerAngles.y, 59);
            float t0 = Time.time;
            while (Time.time - t0 < 6f && Vector3.Angle(P.Head.forward, s.transform.position - P.Head.position) > 50f) yield return null;
            s.JumpScare();
        }

        /// A nurse throws Ward 3's door open as you pass it.
        IEnumerator WardThreeBurst()
        {
            while (Vector3.Distance(P.Feet, new Vector3(1f, 0f, 224f)) > 3f) yield return null;
            var s = Sister.Spawn(new Vector3(1f, 0f, 227.5f), 180f, 58);
            Snd.At("slam", new Vector3(1f, 1f, 226f), 1f, 0.9f, 25f);
            s.JumpScare();
        }

        IEnumerator Sleeper(Drowned d)
        {
            // the body under the sheet in Ward 2 sits up when you come close
            while (d != null && Vector3.Distance(P.Feet, d.transform.position) > 4.5f) yield return null;
            if (d == null) yield break;
            d.Dormant = false; d.Hunting = true;
            Snd.At("gurgle", d.HitPoint, 1f, 0.5f, 20f); Snd.Head("stinger", 0.6f, 1.2f);
        }

        void Update()
        {
            if (P == null) return;
            // chase music when something is hunting you close by
            bool c = false;
            foreach (var m in Monster.All) if (m.Alive && m.Hunting && Vector3.Distance(m.transform.position, P.Feet) < 12f) { c = true; break; }
            if (Boss != null && !Boss.Defeated) c = true;
            if (c != chase) { chase = c; if (Beat >= 4 && Beat != 7) Snd.Music(c ? "music_chase" : Game.Level == 2 ? "music_sewer" : (Beat < 7 || Beat >= 14 ? "music_weary" : null), c ? 0.7f : 0.35f); }
            // indoors and out
            if (GInput.BDown && Objective.Length > 0) Say("OBJECTIVE:  " + Objective, 4f);
            if (Game.Level == 1 && Beat >= 6 && !Below.Active && !Below.Running && !outsideBelow)
            {
                bool inside = P.Feet.z > 200.5f && P.Feet.x > -24f && P.Feet.x < 24f;
                Below.Indoors(inside ? 1f : 0f);
            }
        }

        public void TouchDoor(Door d)
        {
            if (!d.Locked) { d.Open(); return; }
            if (d == town.Ward4 && HasKey) { d.Open(); Say("The key turns.", 2f); return; }
            Say(d.LockedText, 3f); Snd.At("door_creak", d.Handle, 0.5f, 1.6f, 10f);
        }

        bool climbHint;
        public void OnClimb() { if (!climbHint) { climbHint = true; Say("Keep gripping.  Pull yourself up, hand over hand.", 4f); } }

        public void Died()
        {
            if (busy) return;
            StartCoroutine(DeathRoutine(false));
        }

        public void HookedByFerryman()
        {
            if (busy) return;
            StartCoroutine(DeathRoutine(true));
        }

        IEnumerator DeathRoutine(bool hooked)
        {
            busy = true; Deaths++;
            Held = true;
            if (hooked) { Snd.Head("scream", 1f, 0.6f); Snd.Head("grab", 1f, 0.7f); GInput.Rumble(1f, 1.2f); Fx.Blood(1f); }
            Fx.Fade(1f, Color.black);
            yield return new WaitForSeconds(1.6f);
            Fx.Card(hooked ? "He drags you down into the water." : "...");
            P.Revive(respawn, respawnYaw);
            if (Ferryman.I != null && Ferryman.I.isActiveAndEnabled) Ferryman.I.Behind(P, 25f);
            yield return new WaitForSeconds(2.5f);
            Fx.Card("");
            Say(hooked ? "You wake soaked through, in the last safe place." : "You wake in the last safe place.  Your hands are shaking.", 4f);
            Fx.Fade(0f, Color.black);
            Held = false; busy = false;
        }

        public void BossDown() { Say("She folds over her cart.  The dead fall still.", 4f); }
    }
}

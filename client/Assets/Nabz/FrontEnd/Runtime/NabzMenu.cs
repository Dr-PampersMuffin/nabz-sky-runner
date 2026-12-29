using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nabz.FrontEnd
{
    /// Curved carousel of cards floating 2.4 m away at eye level. Scroll with either stick, point with the
    /// right controller ray, select with A or trigger, B goes back. Cards move, the camera never does.
    public class NabzMenu : MonoBehaviour
    {
        class Item
        {
            public string title; public Func<string> sub; public Action act; public bool locked; public Color accent = new Color(1f, 0.82f, 0.35f);
        }
        class Card
        {
            public Transform root; public TextMesh title, sub; public Renderer frame, halo; public BoxCollider col; public float appear;
        }

        NabzFrontEnd fe;
        readonly List<Item> items = new List<Item>();
        readonly List<Card> cards = new List<Card>();
        readonly Stack<Action> back = new Stack<Action>();
        TextMesh header, footer;
        Material textMat;
        int index; float scroll, scrollVel, subTimer;
        const float Radius = 2.4f, Spacing = 24f;

        public static NabzMenu Create(NabzFrontEnd fe, Vector3 center, Quaternion facing)
        {
            var m = new GameObject("NabzMenu").AddComponent<NabzMenu>();
            m.transform.SetParent(fe.transform, false);
            m.transform.SetPositionAndRotation(center, facing);
            m.fe = fe;
            m.textMat = NabzRes.FontMat(NabzRes.Text);
            m.header = NabzRes.MakeText(m.transform, "", new Vector3(0f, 0.62f, Radius + 0.1f), 0.11f, new Color(1f, 0.85f, 0.35f), m.textMat);
            m.footer = NabzRes.MakeText(m.transform, "Point or stick   ·   A select   ·   B back", new Vector3(0f, -0.62f, Radius - 0.1f), 0.045f, new Color(1f, 1f, 1f, 0.7f), m.textMat);
            m.MainPage();
            fe.Ray.enabled = true;
            return m;
        }

        void MainPage()
        {
            back.Clear();
            Show("MAIN  MENU", new List<Item>
            {
                new Item { title = "CONTINUE", sub = () => Nabz.SaveSystem.Any() ? "Resume your ride" : "No save yet", locked = !Nabz.SaveSystem.Any(),
                           act = () => { if (!Nabz.SaveSystem.Any()) return; int last = Nabz.SaveSystem.Last; Nabz.SaveSystem.PendingLoad = last >= 0 ? last : 0; fe.Play(); }, accent = new Color(0.55f, 0.95f, 0.4f) },
                new Item { title = "NEW  GAME", sub = () => "Sky Isles\nFirst Light", act = () => { Nabz.SaveSystem.PendingLoad = -1; Nabz.Bootstrap.World = 0; fe.Play(); } },
                new Item { title = "RESTART  LEVEL", sub = () => "World " + (PlayerPrefs.GetInt("nabz_last_world", 0) + 1) + " from the start",
                           act = () => { Nabz.SaveSystem.PendingLoad = -1; Nabz.Bootstrap.World = PlayerPrefs.GetInt("nabz_last_world", 0); fe.Play(); }, accent = new Color(0.72f, 0.55f, 1f) },
                new Item { title = "LOAD  GAME", sub = () => "3 slots + auto", act = LoadPage, accent = new Color(1f, 0.78f, 0.25f) },
                new Item { title = "UPGRADE  SHOP", sub = () => Nabz.Progression.Bank + " shards in the bank", act = ShopPage, accent = new Color(1f, 0.78f, 0.25f) },
                new Item { title = "WORLDS", sub = () => (Open(4) ? "5" : Open(3) ? "4" : Open(2) ? "3" : Open(1) ? "2" : "1") + " of 8 open", act = WorldsPage },
                new Item { title = "COMFORT", sub = () => NabzSettings.ComfortName(NabzSettings.Comfort), act = CycleComfort, accent = new Color(0.4f, 1f, 0.95f) },
                new Item { title = "CONTROLS", sub = () => "Run, jump, fly", act = ControlsPage, accent = new Color(0.55f, 0.95f, 0.4f) },
                new Item { title = "SETTINGS", sub = () => "Style, music, turning", act = SettingsPage },
                new Item { title = "QUIT", sub = () => "See you soon", act = () => fe.Quit(), accent = new Color(1f, 0.5f, 0.45f) },
            }, 0);
        }

        static bool Open(int w) => w <= 4;      // every built world can be picked straight from WORLDS

        void WorldsPage()
        {
            back.Push(MainPage);
            string[] names = { "SKY ISLES", "SUNKEN DESERT", "AURORA SPIRES", "CLOUD KINGDOM", "ABYSSAL KINGDOM", "INFERNO CORE", "FRACTURED DIMENSION", "NULL CITADEL" };
            var list = new List<Item>();
            for (int i = 0; i < names.Length; i++)
            {
                int w = i;
                list.Add(new Item
                {
                    title = names[i], locked = !Open(w),
                    sub = () => w == 0 ? "World 1\nReady" : w == 1 ? (Open(1) ? "World 2\nReady" : "Beat Thornback") : w == 2 ? (Open(2) ? "World 3\nReady" : "Beat the Sand Colossus") : w == 3 ? (Open(3) ? "World 4\nReady" : "Beat the Aurora Warden") : w == 4 ? (Open(4) ? "World 5\nReady" : "Beat the Tempest Leviathan") : "Coming soon",
                    act = () =>
                    {
                        bool open = Open(w);
                        if (open) { Nabz.SaveSystem.PendingLoad = -1; Nabz.Bootstrap.World = w; fe.Play(); }
                        else { NabzAudio.I.Play("back", 0.5f); NabzInput.Haptic(true, 0.2f, 0.05f); }
                    }
                });
            }
            Show("WORLDS", list, 0);
        }

        /// Spend banked shards on upgrades. Prices rise with each level; everything bought works in every world.
        void ShopAdd(List<Item> list, string name, string what, Func<int> level, int max, int basePrice, Action give)
        {
            list.Add(new Item
            {
                title = name,
                sub = () => level() >= max ? what + "\nMAX" : what + "\nLv " + level() + " > " + (level() + 1) + "   " + basePrice * (level() + 1) + " shards",
                act = () =>
                {
                    if (level() >= max) { NabzAudio.I.Play("chime", 0.2f); return; }
                    if (Nabz.Progression.Buy(basePrice * (level() + 1))) { give(); NabzAudio.I.Play("chime", 0.8f); }
                    else NabzAudio.I.Play("chime", 0.15f);
                }
            });
        }

        void ShopPage()
        {
            var list = new List<Item>();
            ShopAdd(list, "WINGS", "Faster flight, longer glide", () => Nabz.Progression.WingLevel, 5, 300, () => Nabz.Progression.WingLevel++);
            ShopAdd(list, "BOOST", "Higher top speed", () => Nabz.Progression.BootLevel, 5, 300, () => Nabz.Progression.BootLevel++);
            ShopAdd(list, "GLOVES  POWER", "Stronger shots", () => Nabz.Progression.WeaponLevel, 5, 400, () => Nabz.Progression.WeaponLevel++);
            ShopAdd(list, "HEARTS", "Extra heart in boss fights", () => Nabz.Progression.BonusHearts, 2, 700, () => Nabz.Progression.BonusHearts++);
            ShopAdd(list, "GLOVE  SKIN", "Unlock the next glove style", () => Nabz.Progression.SkinsOwned - 1, Nabz.Progression.SkinNames.Length - 1, 250, () => Nabz.Progression.SkinsOwned++);
            ShopAdd(list, "SAND  BURST", "Blast sand and dust away", () => Nabz.Progression.SandBurst ? 1 : 0, 1, 800, () => Nabz.Progression.SandBurst = true);
            list.Add(new Item { title = "BANK", sub = () => Nabz.Progression.Bank + " shards\nCollect more in any world", act = () => { } });
            list.Add(new Item { title = "BACK", sub = () => "", act = GoBack });
            Show("UPGRADE  SHOP", list, 0);
        }

        void SettingsPage()
        {
            back.Push(MainPage);
            Show("SETTINGS", new List<Item>
            {
                new Item { title = "PLAY  STYLE", sub = () => NabzSettings.Seated ? "SEATED" : "STANDING", act = () => { NabzSettings.Seated = !NabzSettings.Seated; } },
                new Item { title = "MUSIC", sub = () => NabzSettings.MusicOn ? "ON" : "OFF", act = () => { NabzSettings.MusicOn = !NabzSettings.MusicOn; NabzAudio.I.FadeMusic(NabzSettings.MusicOn ? 0.55f : 0f); if (NabzSettings.MusicOn) NabzAudio.I.StartMusic(0.55f); } },
                new Item { title = "TURNING", sub = () => NabzSettings.SnapTurn ? "SNAP  (comfort)" : "SMOOTH", act = () => { NabzSettings.SnapTurn = !NabzSettings.SnapTurn; } },
                new Item { title = "GLOVES", sub = () => Nabz.Progression.SkinNames[Nabz.Progression.Skin] + "  (" + Nabz.Progression.SkinsOwned + "/" + Nabz.Progression.SkinNames.Length + ")",
                           act = () => { Nabz.Progression.Skin = (Nabz.Progression.Skin + 1) % Nabz.Progression.SkinsOwned; NabzAudio.I.Play("chime", 0.4f); } },
                new Item { title = "UPGRADES", sub = () => "Gloves " + Nabz.Progression.WeaponLevel + "  Wings " + Nabz.Progression.WingLevel + "  Boost " + Nabz.Progression.BootLevel + "  Hearts +" + Nabz.Progression.BonusHearts + (Nabz.Progression.SandBurst ? "   SAND BURST" : ""), act = () => { NabzAudio.I.Play("chime", 0.3f); } },
                new Item { title = "FPS  METER", sub = () => (PlayerPrefs.GetInt("nabz_fps", 1) == 1 ? "ON" : "OFF") + "\nauto quality keeps it smooth", act = () => { PlayerPrefs.SetInt("nabz_fps", 1 - PlayerPrefs.GetInt("nabz_fps", 1)); PlayerPrefs.Save(); } },
                new Item { title = "SYSTEM  CHECK", sub = NabzDiagnostics.Summary, act = () => { NabzAudio.I.Play("chime", 0.4f); }, accent = new Color(0.7f, 0.5f, 1f) },
                new Item { title = "BACK", sub = () => "", act = GoBack },
            }, 0);
        }

        static readonly string[] Palette = { "#FFC83D", "#FF6B4A", "#3FE3F0", "#B98CFF", "#8BEA4B", "#FF8FD0" };

        /// Flamboyant cartoon titles: each letter in a different bright colour.
        static string Rainbow(string text, int seed)
        {
            var sb = new System.Text.StringBuilder();
            int k = seed;
            foreach (char ch in text)
            {
                if (ch == ' ') { sb.Append(ch); continue; }
                sb.Append("<color=").Append(Palette[k % Palette.Length]).Append('>').Append(ch).Append("</color>");
                k++;
            }
            return sb.ToString();
        }

        void LoadPage()
        {
            back.Push(MainPage);
            var list = new List<Item>();
            for (int i = 0; i < Nabz.SaveSystem.Slots; i++)
            {
                int slot = i;
                bool has = Nabz.SaveSystem.Read(slot) != null;
                list.Add(new Item
                {
                    title = Nabz.SaveSystem.SlotName(slot), locked = !has,
                    sub = () => Nabz.SaveSystem.Summary(slot),
                    act = () => { if (Nabz.SaveSystem.Read(slot) == null) return; Nabz.SaveSystem.PendingLoad = slot; fe.Play(); },
                    accent = new Color(1f, 0.78f, 0.25f)
                });
            }
            list.Add(new Item { title = "BACK", sub = () => "", act = GoBack });
            Show("LOAD  GAME", list, 0);
        }

        void ControlsPage()
        {
            back.Push(MainPage);
            Show("CONTROLS", new List<Item>
            {
                new Item { title = "RUN", sub = () => "Hold the\nRIGHT TRIGGER", act = () => { } },
                new Item { title = "STEER", sub = () => "LEFT STICK\nleft and right", act = () => { } },
                new Item { title = "JUMP", sub = () => "Press A", act = () => { } },
                new Item { title = "SLIDE", sub = () => "Hold B", act = () => { } },
                new Item { title = "STRIKE", sub = () => "Point LEFT hand\nat a drone, press X", act = () => { } },
                new Item { title = "OVERDRIVE", sub = () => "Both triggers\nwhen charged", act = () => { } },
                new Item { title = "FLY", sub = () => "LEFT STICK steers\nback = dive", act = () => { } },
                new Item { title = "COMFORT", sub = () => "Press Y in the ride\nBreeze, Rush, Storm", act = () => { } },
                new Item { title = "WING  MODE", sub = () => "Hold BOTH grips:\nyour hands steer and fly", act = () => { } },
                new Item { title = "PAUSE / SAVE", sub = () => "LEFT MENU button\nor take the headset off", act = () => { } },
                new Item { title = "BACK", sub = () => "", act = GoBack },
            }, 0);
        }

        void CycleComfort()
        {
            NabzSettings.Comfort = (ComfortLevel)(((int)NabzSettings.Comfort + 1) % 3);
            NabzInput.Haptic(true, NabzSettings.Comfort == ComfortLevel.Storm ? 0.8f : 0.3f, 0.1f);
        }

        void GoBack()
        {
            if (back.Count == 0) return;
            NabzAudio.I.Play("back", 0.5f);
            back.Pop()();
        }

        void Show(string title, List<Item> list, int start)
        {
            foreach (var c in cards) Destroy(c.root.gameObject);
            cards.Clear(); items.Clear(); items.AddRange(list);
            header.text = title;
            index = Mathf.Clamp(start, 0, items.Count - 1);
            scroll = index; scrollVel = 0f;
            for (int i = 0; i < items.Count; i++) { var c = MakeCard(items[i], i); c.appear = -0.12f * Mathf.Abs(i - index); cards.Add(c); }
            subTimer = 0f;
        }

        static readonly Color Calm = new Color(1f, 0.8f, 0.32f);   // one accent colour across every card

        Card MakeCard(Item it, int i)
        {
            var c = new Card();
            c.root = new GameObject("Card_" + it.title).transform;
            c.root.SetParent(transform, false);
            NabzRes.Quad(c.root, "Panel", Vector3.zero, new Vector2(0.66f, 0.84f), NabzRes.Tinted(NabzRes.Panel, new Color(0.04f, 0.1f, 0.24f, 0.96f)));
            c.frame = NabzRes.Quad(c.root, "Frame", new Vector3(0f, 0f, -0.002f), new Vector2(0.7f, 0.88f), NabzRes.Tinted(NabzRes.Frame, Calm)).GetComponent<Renderer>();
            c.halo = NabzRes.Quad(c.root, "Halo", new Vector3(0f, 0f, 0.02f), new Vector2(1.3f, 1.5f), NabzRes.Tinted(NabzRes.Dot, new Color(Calm.r, Calm.g, Calm.b, 0f))).GetComponent<Renderer>();
            float th = it.title.Length > 12 ? 0.06f : 0.085f;
            NabzRes.MakeText(c.root, it.title, new Vector3(0.006f, 0.194f, -0.005f), th, new Color(0f, 0f, 0.05f, 0.9f), textMat);   // shadow
            c.title = NabzRes.MakeText(c.root, it.locked ? it.title : it.title, new Vector3(0f, 0.2f, -0.01f), th, it.locked ? new Color(0.6f, 0.6f, 0.7f) : Color.white, textMat);
            c.sub = NabzRes.MakeText(c.root, it.sub(), new Vector3(0f, -0.12f, -0.01f), 0.04f, it.locked ? new Color(0.7f, 0.7f, 0.8f) : Color.white, textMat);
            if (it.locked) NabzRes.MakeText(c.root, "LOCKED", new Vector3(0f, -0.33f, -0.01f), 0.04f, new Color(1f, 0.5f, 0.45f), textMat);
            c.col = c.root.gameObject.AddComponent<BoxCollider>();
            c.col.size = new Vector3(0.66f, 0.84f, 0.05f);
            c.appear = -i * 0.06f;
            return c;
        }

        void Update()
        {
            NabzInput.Tick();
            float dt = Time.deltaTime;
            int before = index;

            // pointing
            Card hovered = null;
            var hand = fe.RightHand;
            Vector3 o = hand.position, d = hand.forward;
            float len = 3.5f;
            if (Physics.Raycast(o, d, out var hit, 6f))
            {
                for (int i = 0; i < cards.Count; i++)
                    if (hit.collider == cards[i].col) { hovered = cards[i]; index = i; len = hit.distance; break; }
            }
            fe.Ray.SetPosition(0, o); fe.Ray.SetPosition(1, o + d * len);

            index = Mathf.Clamp(index + NabzInput.StepX, 0, items.Count - 1);
            if (index != before) { NabzAudio.I.Play("tick", 0.5f); NabzInput.Haptic(true, 0.15f, 0.02f); }

            if (NabzInput.ADown || NabzInput.TriggerDown)
            {
                var it = items[index];
                if (!it.locked) { NabzAudio.I.Play("select", 0.6f); NabzInput.Haptic(true, 0.4f, 0.06f); }
                it.act?.Invoke();
                if (cards.Count > 0 && index < cards.Count && index < items.Count) cards[index].sub.text = items[index].sub();
            }
            else if (NabzInput.BDown) GoBack();

            scroll = Mathf.SmoothDamp(scroll, index, ref scrollVel, 0.12f);
            subTimer -= dt;
            bool refreshSubs = subTimer <= 0f;
            if (refreshSubs) subTimer = 0.5f;
            for (int i = 0; i < cards.Count && i < items.Count; i++)
            {
                var c = cards[i];
                c.appear = Mathf.Min(1f, c.appear + dt * 2.6f);
                float ap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(c.appear));
                float a = (i - scroll) * Spacing * Mathf.Deg2Rad;
                bool sel = i == index;
                float r = Radius - (sel ? 0.25f : 0f) * ap;
                c.root.localPosition = new Vector3(Mathf.Sin(a) * r, (1f - ap) * -0.35f, Mathf.Cos(a) * r);
                c.root.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                float s = (sel ? 1.12f : 0.92f) * Mathf.Lerp(0.3f, 1f, ap);
                c.root.localScale = Vector3.one * s;
                bool visible = Mathf.Abs(a) < 85f * Mathf.Deg2Rad;
                if (c.root.gameObject.activeSelf != visible) c.root.gameObject.SetActive(visible);
                var hc = c.halo.sharedMaterial.GetColor("_Color");
                hc.a = sel ? 0.22f + 0.05f * Mathf.Sin(Time.time * 2f) : 0f;
                c.halo.sharedMaterial.SetColor("_Color", hc);
                c.title.color = items[i].locked ? new Color(0.6f, 0.6f, 0.7f) : sel ? new Color(1f, 0.84f, 0.3f) : Color.white;
                c.sub.color = sel ? Color.white : new Color(0.8f, 0.85f, 0.95f, 0.75f);
                if (refreshSubs && items[i].sub != null) c.sub.text = items[i].sub();
            }
        }
    }
}

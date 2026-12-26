using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Nabz
{
    /// Pause menu in the ride. Opens with the LEFT MENU button (the ≡ button), and by itself when you take the
    /// headset off (the game auto-saves first, and waits for you to press RESUME when you are back).
    /// Big high-contrast rows; left or right stick to move, A to choose, B to go back.
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu I;
        public bool Open { get; private set; }
        public Func<SaveData> Capture;
        public Action<SaveData> Apply;
        public Action Restart, MainMenu;

        Transform panel;
        TextMesh header, sub, footer;
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly List<(TextMesh label, Transform box, string rich, string plain)> rows = new List<(TextMesh, Transform, string, string)>();
        List<(string text, Action act)> items = new List<(string, Action)>();
        int index; float stickCool; bool prevMenu, prevA, prevB, prevPresent = true;
        string mode = "main";
        Transform rig;

        public static PauseMenu Create(Transform rider)
        {
            var p = new GameObject("PauseMenu").AddComponent<PauseMenu>();
            I = p; p.rig = rider;
            p.panel = new GameObject("PausePanel").transform;
            p.panel.SetParent(rider, false);
            p.panel.localPosition = new Vector3(0f, 1.45f, 2.1f);
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.03f, 0.08f, 0.2f)), p.panel, new Vector3(0f, 0f, 0.03f), new Vector3(1.7f, 1.55f, 0.01f));
            Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(Gfx.Gold), p.panel, new Vector3(0f, 0f, 0.04f), new Vector3(1.76f, 1.61f, 0.005f));
            // dim the world behind so nothing else competes with the menu
            Gfx.Prim(PrimitiveType.Quad, Gfx.Fade(new Color(0f, 0.02f, 0.08f, 0.82f)), p.panel, new Vector3(0f, 0f, 0.3f), new Vector3(6f, 4f, 1f));
            p.header = Stage.Text(p.panel, new Vector3(0f, 0.66f, 0f), 0.026f, Color.white);
            p.sub = Stage.Text(p.panel, new Vector3(0f, 0.555f, 0f), 0.012f, new Color(0.55f, 1f, 0.6f));
            p.footer = Stage.Text(p.panel, new Vector3(0f, -0.68f, 0f), 0.012f, new Color(0.8f, 0.9f, 1f));
            p.footer.text = "STICK  up / down      A  choose      B  back";
            p.panel.gameObject.SetActive(false);
            return p;
        }

        static bool Btn(XRNode n, InputFeatureUsage<bool> u) { var d = InputDevices.GetDeviceAtXRNode(n); return d.isValid && d.TryGetFeatureValue(u, out bool v) && v; }

        void Update()
        {
            // headset off / app loses focus -> auto-save and pause; nothing continues until RESUME
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool present = !head.isValid || !head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool up) || up;
            if (prevPresent && !present && !NabzInput.Bot.Active) AutoPause("Welcome back!");
            prevPresent = present;

            bool menu = Btn(XRNode.LeftHand, UnityEngine.XR.CommonUsages.menuButton) || Input.GetKey(KeyCode.Escape);
            if (menu && !prevMenu) { if (Open) Close(); else Show("PAUSED"); }
            prevMenu = menu;
            if (!Open) return;

            Time.timeScale = 0f;
            stickCool -= Time.unscaledDeltaTime;
            float y = NabzInput.Steer.y;
            var rd = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (rd.isValid && rd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 rs) && Mathf.Abs(rs.y) > Mathf.Abs(y)) y = rs.y;
            if (stickCool <= 0f && Mathf.Abs(y) > 0.6f)
            {
                index = Mathf.Clamp(index + (y < 0 ? 1 : -1), 0, items.Count - 1);
                stickCool = 0.25f; Sfx.Play(Sfx.Chime, 0.3f, 1.4f); NabzInput.Rumble(0.15f, 0.03f);
            }
            bool a = Btn(XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton) || Btn(XRNode.RightHand, UnityEngine.XR.CommonUsages.triggerButton) || Input.GetKey(KeyCode.Return);
            bool b = Btn(XRNode.RightHand, UnityEngine.XR.CommonUsages.secondaryButton) || Input.GetKey(KeyCode.Backspace);
            if (a && !prevA && items.Count > 0) { Sfx.Play(Sfx.Bell, 0.5f, 1.5f); NabzInput.Rumble(0.3f, 0.05f); items[index].act(); }
            if (b && !prevB) { if (mode == "main") Close(); else MainPage(header.text); }
            prevA = a; prevB = b;
            Highlight();
        }

        void OnApplicationPause(bool paused) { if (paused && !NabzInput.Bot.Active) AutoPause("Welcome back!"); }
        void OnApplicationFocus(bool focus) { if (!focus && !NabzInput.Bot.Active) AutoPause("Welcome back!"); }

        void AutoPause(string title)
        {
            if (Capture != null) SaveSystem.Write(0, Capture());
            Show(title); sub.text = "Game auto-saved";
        }

        public void Show(string title)
        {
            Open = true;
            // hide the HUD, gauge, objectives and toasts while paused so no text overlaps the menu
            hidden.Clear();
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && !r.transform.IsChildOf(panel) && r.GetComponentInParent<Glove>() == null) { r.enabled = false; hidden.Add(r); }
            panel.gameObject.SetActive(true);
            sub.text = "";
            Time.timeScale = 0f;
            MainPage(title);
        }

        public void Close()
        {
            Open = false;
            panel.gameObject.SetActive(false);
            foreach (var r in hidden) if (r) r.enabled = true;
            hidden.Clear();
            Time.timeScale = 1f;
        }

        void MainPage(string title)
        {
            mode = "main";
            Build(title.StartsWith("Welcome") ? title : "PAUSED", new List<(string, Action)>
            {
                ("<color=#8BEA4B>RESUME</color>", Close),
                ("<color=#FFC83D>SAVE GAME</color>", () => Slots(true)),
                ("<color=#3FE3F0>LOAD GAME</color>", () => Slots(false)),
                ("<color=#B98CFF>RESTART LEVEL</color>", () => { Close(); Restart?.Invoke(); }),
                ("<color=#FF6B4A>MAIN MENU</color>", () => { Close(); if (Capture != null) SaveSystem.Write(0, Capture()); MainMenu?.Invoke(); }),
            });
        }

        void Slots(bool saving)
        {
            mode = "slots";
            var list = new List<(string, Action)>();
            for (int i = saving ? 1 : 0; i < SaveSystem.Slots; i++)
            {
                int slot = i;
                string sum = SaveSystem.Summary(slot).Split('\n')[0];
                list.Add(($"<color=#FFC83D>{SaveSystem.SlotName(slot)}</color>   <size=38>{sum}</size>", () =>
                {
                    if (saving) { SaveSystem.Write(slot, Capture()); Slots(true); sub.text = "Saved to " + SaveSystem.SlotName(slot); }
                    else
                    {
                        var d = SaveSystem.Read(slot);
                        if (d == null) { Hud.Toast("That slot is empty", 2f); return; }
                        Close(); Apply?.Invoke(d); Hud.Toast("Loaded " + SaveSystem.SlotName(slot), 2f);
                    }
                }));
            }
            list.Add(("BACK", () => MainPage("PAUSED")));
            Build(saving ? "SAVE GAME  -  choose a slot" : "LOAD GAME  -  choose a slot", list);
        }

        void Build(string title, List<(string, Action)> list)
        {
            foreach (var r in rows) { Destroy(r.box.gameObject); Destroy(r.label.gameObject); }
            fits.Clear();
            rows.Clear();
            items = list; index = 0;
            header.text = title;
            float top = 0.38f, step = Mathf.Min(0.2f, 0.92f / Mathf.Max(1, list.Count));
            for (int i = 0; i < list.Count; i++)
            {
                var box = Gfx.Prim(PrimitiveType.Cube, Gfx.Glow(new Color(0.08f, 0.18f, 0.38f)), panel, new Vector3(0f, top - i * step, 0.02f), new Vector3(1.5f, step * 0.82f, 0.005f)).transform;
                var t = Stage.Text(panel, new Vector3(0f, top - i * step, 0f), 0.017f, Color.white);
                t.text = list[i].Item1;
                rows.Add((t, box, list[i].Item1, System.Text.RegularExpressions.Regex.Replace(list[i].Item1, "<(/?color[^>]*)>", "")));
            }
            Highlight();
        }

        /// Shrinks a label until it fits inside its row, so long slot summaries never spill over each other.
        readonly Dictionary<TextMesh, float> fits = new Dictionary<TextMesh, float>();
        void Fit(TextMesh t, float maxWidth, float size)
        {
            if (!fits.TryGetValue(t, out float f))
            {
                t.characterSize = 0.016f;
                var r = t.GetComponent<MeshRenderer>();
                float sc = Mathf.Max(1e-4f, panel.lossyScale.x);
                float w = Vector3.ProjectOnPlane(r.bounds.size, panel.forward).magnitude / sc;
                f = w > 0.01f ? Mathf.Min(1f, maxWidth / w * (0.016f / 0.019f)) : 1f;
                if (w > 0.01f) fits[t] = f;
            }
            t.characterSize = size * f;
        }

        void Highlight()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                bool sel = i == index;
                rows[i].box.GetComponent<MeshRenderer>().sharedMaterial = Gfx.Glow(sel ? new Color(0.95f, 0.7f, 0.24f) : new Color(0.08f, 0.18f, 0.38f));
                rows[i].label.characterSize = sel ? 0.019f : 0.016f;
                // selected: plain dark text on gold (coloured letters on gold are unreadable)
                rows[i].label.text = sel ? rows[i].plain : rows[i].rich;
                rows[i].label.color = sel ? new Color(0.03f, 0.06f, 0.15f) : Color.white;
                Fit(rows[i].label, 1.38f, sel ? 0.019f : 0.016f);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Nabz
{
    /// Quest Touch Plus controls (with keyboard fallback for the editor).
    /// Right trigger run/boost · left stick steer · A jump · B slide · X homing strike · Y comfort level ·
    /// grips grab · both triggers Overdrive.
    public static class NabzInput
    {
        static InputAction run, steer, jump, slide, strike, comfort, grip, leftTrig, any;
        static bool made;

        static InputAction Make(string name, InputActionType type, params string[] bindings)
        {
            var a = new InputAction(name, type);
            foreach (var b in bindings) a.AddBinding(b);
            a.Enable();
            return a;
        }

        public static void Init()
        {
            if (made) return;
            made = true;
            run = Make("run", InputActionType.Value, "<XRController>{RightHand}/{Trigger}", "<Keyboard>/w", "<Gamepad>/rightTrigger");
            leftTrig = Make("ltrig", InputActionType.Value, "<XRController>{LeftHand}/{Trigger}", "<Keyboard>/q", "<Gamepad>/leftTrigger");
            steer = new InputAction("steer", InputActionType.Value);
            steer.AddBinding("<XRController>{LeftHand}/{Primary2DAxis}");
            steer.AddBinding("<Gamepad>/leftStick");
            steer.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            steer.Enable();
            jump = Make("jump", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            slide = Make("slide", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}", "<Keyboard>/s", "<Gamepad>/buttonEast");
            strike = Make("strike", InputActionType.Button, "<XRController>{LeftHand}/{PrimaryButton}", "<Keyboard>/f", "<Gamepad>/buttonWest");
            comfort = Make("comfort", InputActionType.Button, "<XRController>{LeftHand}/{SecondaryButton}", "<Keyboard>/c", "<Gamepad>/buttonNorth");
            grip = Make("grip", InputActionType.Value, "<XRController>{RightHand}/{Grip}", "<XRController>{LeftHand}/{Grip}", "<Keyboard>/g");
            any = Make("any", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}", "<XRController>{RightHand}/{TriggerButton}", "<Keyboard>/enter", "<Keyboard>/w");
        }

        // ---- direct XR device reads (Quest controllers through OpenXR), merged with the Input System ----
        static int frame = -1;
        static float xrRunR, xrTrigL, xrGrip, xrGripL, xrGripR;
        static Vector2 xrStick;
        static bool a, b, x, y, pa, pb, px, py, trigBtn, pTrig;

        static float F(XRNode n, InputFeatureUsage<float> u) { var d = InputDevices.GetDeviceAtXRNode(n); return d.isValid && d.TryGetFeatureValue(u, out float v) ? v : 0f; }
        static bool B(XRNode n, InputFeatureUsage<bool> u) { var d = InputDevices.GetDeviceAtXRNode(n); return d.isValid && d.TryGetFeatureValue(u, out bool v) && v; }

        static void Poll()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            pa = a; pb = b; px = x; py = y; pTrig = trigBtn;
            xrRunR = F(XRNode.RightHand, UnityEngine.XR.CommonUsages.trigger);
            xrTrigL = F(XRNode.LeftHand, UnityEngine.XR.CommonUsages.trigger);
            xrGripR = F(XRNode.RightHand, UnityEngine.XR.CommonUsages.grip);
            xrGripL = F(XRNode.LeftHand, UnityEngine.XR.CommonUsages.grip);
            xrGrip = Mathf.Max(xrGripL, xrGripR);
            var ld = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            xrStick = ld.isValid && ld.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 st) ? st : Vector2.zero;
            a = B(XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton);
            b = B(XRNode.RightHand, UnityEngine.XR.CommonUsages.secondaryButton);
            x = B(XRNode.LeftHand, UnityEngine.XR.CommonUsages.primaryButton);
            y = B(XRNode.LeftHand, UnityEngine.XR.CommonUsages.secondaryButton);
            trigBtn = xrRunR > 0.5f;
            if (Bot.Active)
            {   // automated playtest: the AutoPilot drives every input
                xrRunR = Bot.Run; xrTrigL = Bot.Lift; xrStick = Bot.Steer; xrGripL = xrGripR = xrGrip = 0f;
                a = Bot.Jump; b = Bot.Slide; x = Bot.Strike; y = false; trigBtn = Bot.Run > 0.5f;
            }
        }

        /// Inputs written by the AutoPilot during automated playtests (never active in normal play).
        public static class Bot { public static bool Active, Jump, Slide, Strike; public static float Run, Lift; public static Vector2 Steer; }

        static float SafeF(InputAction act) { try { return act.ReadValue<float>(); } catch { return 0f; } }
        static bool Pressed(InputAction act) { try { return act.WasPressedThisFrame(); } catch { return false; } }

        public static float Run { get { Poll(); return Mathf.Clamp01(Mathf.Max(SafeF(run), xrRunR)); } }
        public static float LeftTrigger { get { Poll(); return Mathf.Max(SafeF(leftTrig), xrTrigL); } }
        public static Vector2 Steer
        {
            get
            {
                Poll();
                Vector2 v; try { v = steer.ReadValue<Vector2>(); } catch { v = Vector2.zero; }
                return Vector2.ClampMagnitude(v.sqrMagnitude > xrStick.sqrMagnitude ? v : xrStick, 1f);
            }
        }
        public static bool Jump { get { Poll(); return Pressed(jump) || (a && !pa); } }
        public static bool Slide { get { Poll(); bool k; try { k = slide.IsPressed(); } catch { k = false; } return k || b; } }
        public static bool Strike { get { Poll(); return Pressed(strike) || (x && !px); } }
        public static bool StrikeHeld { get { Poll(); bool k; try { k = strike.IsPressed(); } catch { k = false; } return k || x; } }
        public static bool Comfort { get { Poll(); return Pressed(comfort) || (y && !py); } }
        public static float GripL { get { Poll(); return xrGripL; } }
        public static float GripR { get { Poll(); return xrGripR; } }
        /// Wing mode: hold BOTH grips and your hands become wings / steering.
        public static bool Wings { get { Poll(); return xrGripL > 0.6f && xrGripR > 0.6f; } }
        public static bool Overdrive => Run > 0.8f && LeftTrigger > 0.8f;
        public static bool Continue { get { Poll(); return Pressed(any) || (a && !pa) || (trigBtn && !pTrig); } }

        /// Controller pose straight from the XR device (tracking-space), used to place the gloves.
        public static bool HandPose(XRNode n, out Vector3 pos, out Quaternion rot)
        {
            var d = InputDevices.GetDeviceAtXRNode(n);
            pos = Vector3.zero; rot = Quaternion.identity;
            return d.isValid && d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out pos)
                             && d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rot);
        }

        public static string Debug() { Poll(); return $"trig {xrRunR:0.0}  stick {xrStick.x:0.0},{xrStick.y:0.0}"; }

        /// Controller rumble (0..1). Uses the XR device haptics directly, which OpenXR supports on Quest.
        public static void Rumble(float amp, float seconds, bool left = true, bool right = true)
        {
            amp = Mathf.Clamp01(amp);
            if (amp <= 0.01f) return;
            if (left) InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).SendHapticImpulse(0, amp, seconds);
            if (right) InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, amp, seconds);
        }
    }
}

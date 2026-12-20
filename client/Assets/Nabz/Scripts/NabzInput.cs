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

        public static float Run => Mathf.Clamp01(run.ReadValue<float>());
        public static Vector2 Steer => Vector2.ClampMagnitude(steer.ReadValue<Vector2>(), 1f);
        public static bool Jump => jump.WasPressedThisFrame();
        public static bool Slide => slide.IsPressed();
        public static bool Strike => strike.WasPressedThisFrame();
        public static bool Comfort => comfort.WasPressedThisFrame();
        public static bool Overdrive => run.ReadValue<float>() > 0.8f && leftTrig.ReadValue<float>() > 0.8f;
        public static bool Continue => any.WasPressedThisFrame();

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

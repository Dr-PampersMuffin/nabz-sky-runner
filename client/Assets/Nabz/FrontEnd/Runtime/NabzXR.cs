using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Nabz.FrontEnd
{
    /// Reads Quest controllers straight from the OpenXR runtime (UnityEngine.XR.InputDevices).
    /// Works whatever "Active Input Handling" is set to, so the menu can never ignore the controllers.
    public static class NabzInput
    {
        static int frame = -1;
        public static Vector2 Stick;
        public static bool Trigger, TriggerDown, A, ADown, B, BDown;
        public static int StepX, StepY;
        static bool pT, pA, pB;
        static float holdX, holdY;

        public static void Tick()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            var l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            Vector2 ls = Vector2.zero, rs = Vector2.zero;
            float lt = 0f, rt = 0f;
            bool a = false, b = false, x = false, y = false;
            if (l.isValid)
            {
                l.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out ls);
                l.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out lt);
                l.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out x);
                l.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out y);
            }
            if (r.isValid)
            {
                r.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out rs);
                r.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out rt);
                r.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out a);
                r.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out b);
            }
            Vector2 stick = ls.sqrMagnitude > rs.sqrMagnitude ? ls : rs;
            bool trig = Mathf.Max(lt, rt) > 0.6f;
            a |= x; b |= y;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                float kx = ((k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f) - ((k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f);
                float ky = ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f) - ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1f : 0f);
                if (kx != 0f || ky != 0f) stick = new Vector2(kx, ky);
                a |= k.enterKey.isPressed || k.spaceKey.isPressed;
                b |= k.escapeKey.isPressed || k.backspaceKey.isPressed;
            }
            var m = Mouse.current;
            if (m != null) trig |= m.leftButton.isPressed;
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 gs = g.leftStick.ReadValue();
                if (gs.sqrMagnitude > stick.sqrMagnitude) stick = gs;
                a |= g.buttonSouth.isPressed; b |= g.buttonEast.isPressed;
                trig |= g.rightTrigger.ReadValue() > 0.6f;
            }
#else
            float hx = Input.GetAxisRaw("Horizontal"), hy = Input.GetAxisRaw("Vertical");
            if (hx != 0f || hy != 0f) stick = new Vector2(hx, hy);
            a |= Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.Space);
            b |= Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.Backspace);
            trig |= Input.GetMouseButton(0);
#endif
            Stick = stick;
            TriggerDown = trig && !pT; Trigger = trig; pT = trig;
            ADown = a && !pA; A = a; pA = a;
            BDown = b && !pB; B = b; pB = b;
            StepX = Step(stick.x, ref holdX);
            StepY = Step(stick.y, ref holdY);
        }

        // Edge step with auto-repeat: first step immediately, repeat after 0.45 s every 0.18 s.
        static int Step(float v, ref float hold)
        {
            if (Mathf.Abs(v) < 0.55f) { hold = 0f; return 0; }
            float before = hold;
            hold += Time.unscaledDeltaTime;
            if (before == 0f) return v > 0f ? 1 : -1;
            if (hold > 0.45f) { hold = 0.45f - 0.18f; return v > 0f ? 1 : -1; }
            return 0;
        }

        public static void Haptic(bool right, float amp, float dur)
        {
            var d = InputDevices.GetDeviceAtXRNode(right ? XRNode.RightHand : XRNode.LeftHand);
            if (d.isValid) d.SendHapticImpulse(0u, amp, dur);
        }

        public static bool HandPose(bool right, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            var d = InputDevices.GetDeviceAtXRNode(right ? XRNode.RightHand : XRNode.LeftHand);
            return d.isValid && d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out pos)
                             && d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rot);
        }
    }

    /// Applies headset pose to the camera every frame and right before rendering.
    /// THIS is the fix for "the world is a picture glued to my face": if nothing writes the head pose
    /// into the camera, the whole scene moves with your head. Add this to any VR camera (gameplay too).
    public class NabzHeadTracker : MonoBehaviour
    {
        public Transform leftHand, rightHand;
        public float editorEyeHeight = 1.6f;
        public static bool HeadTracked { get; private set; }
        public static float LastTrackedTime { get; private set; } = -1f;
        static readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        float mYaw, mPitch; bool originSet;

        void OnEnable() { Application.onBeforeRender += Apply; }
        void OnDisable() { Application.onBeforeRender -= Apply; }

        void Update()
        {
            if (!originSet)
            {
                SubsystemManager.GetSubsystems(subsystems);
                foreach (var s in subsystems) if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) originSet = true;
            }
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (!HeadTracked && m != null && m.rightButton.isPressed)
            {
                Vector2 d = m.delta.ReadValue();
                mYaw += d.x * 0.15f; mPitch = Mathf.Clamp(mPitch - d.y * 0.15f, -80f, 80f);
            }
#else
            if (!HeadTracked && Input.GetMouseButton(1))
            {
                mYaw += Input.GetAxis("Mouse X") * 3f; mPitch = Mathf.Clamp(mPitch - Input.GetAxis("Mouse Y") * 3f, -80f, 80f);
            }
#endif
            Apply();
        }

        void Apply()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (head.isValid && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out Vector3 p)
                             && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out Quaternion r))
            {
                HeadTracked = true; LastTrackedTime = Time.unscaledTime;
                transform.localPosition = p; transform.localRotation = r;
            }
            else
            {
                HeadTracked = false;
                transform.localPosition = new Vector3(0f, editorEyeHeight, 0f);
                transform.localRotation = Quaternion.Euler(mPitch, mYaw, 0f);
            }
            Hand(true, rightHand, new Vector3(0.22f, -0.35f, 0.4f));
            Hand(false, leftHand, new Vector3(-0.22f, -0.35f, 0.4f));
        }

        void Hand(bool right, Transform t, Vector3 fallback)
        {
            if (!t) return;
            if (NabzInput.HandPose(right, out var p, out var r)) { t.localPosition = p; t.localRotation = r; }
            else { t.localPosition = transform.localPosition + transform.localRotation * fallback; t.localRotation = transform.localRotation; }
        }
    }
}

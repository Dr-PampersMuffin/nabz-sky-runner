using UnityEngine;
using UnityEngine.XR;
using XRU = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Greymere
{
    /// Quest Touch controllers straight from OpenXR (UnityEngine.XR), with a keyboard fallback in the editor
    /// and a Bot that the autopilot playtest drives.
    public static class GInput
    {
        static int frame = -1;
        public static float GripL, GripR, TrigL, TrigR;
        public static bool TrigLDown, TrigRDown, A, ADown, B, BDown;
        public static Vector2 StickR;
        static bool pTL, pTR, pA, pB;

        public static void Tick()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            var l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            float gl = 0f, gr = 0f, tl = 0f, tr = 0f; bool a = false, b = false; Vector2 rs = Vector2.zero;
            if (l.isValid) { l.TryGetFeatureValue(XRU.grip, out gl); l.TryGetFeatureValue(XRU.trigger, out tl); }
            if (r.isValid)
            {
                r.TryGetFeatureValue(XRU.grip, out gr); r.TryGetFeatureValue(XRU.trigger, out tr);
                r.TryGetFeatureValue(XRU.primaryButton, out a); r.TryGetFeatureValue(XRU.secondaryButton, out b);
                r.TryGetFeatureValue(XRU.primary2DAxis, out rs);
            }
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.eKey.isPressed) tl = 1f;
                if (k.fKey.isPressed) tr = 1f;
                if (k.qKey.isPressed) rs.x = -1f; else if (k.rKey.isPressed) rs.x = 1f;
            }
#endif
            if (Bot.Active) { gl = gr = 0f; tl = Bot.Use ? 1f : 0f; tr = Bot.Light ? 1f : 0f; a = b = false; rs = Vector2.zero; }
            GripL = gl; GripR = gr; TrigL = tl; TrigR = tr; StickR = rs;
            bool tlb = tl > 0.6f, trb = tr > 0.6f;
            TrigLDown = tlb && !pTL; pTL = tlb;
            TrigRDown = trb && !pTR; pTR = trb;
            ADown = a && !pA; A = a; pA = a;
            BDown = b && !pB; B = b; pB = b;
        }

        /// Keyboard walking in the editor (WASD), so the slice can be checked without a headset.
        public static Vector2 EditorMove()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y) * (k.leftShiftKey.isPressed ? 2f : 1f);
#else
            return Vector2.zero;
#endif
        }

        public static bool HandPose(bool right, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            var d = InputDevices.GetDeviceAtXRNode(right ? XRNode.RightHand : XRNode.LeftHand);
            return d.isValid && d.TryGetFeatureValue(XRU.devicePosition, out pos) && d.TryGetFeatureValue(XRU.deviceRotation, out rot);
        }

        public static void Rumble(float amp, float sec, bool left = true, bool right = true)
        {
            if (Bot.Active) return;
            amp = Mathf.Clamp01(amp); if (amp < 0.01f) return;
            if (left) { var d = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); if (d.isValid) d.SendHapticImpulse(0, amp, sec); }
            if (right) { var d = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); if (d.isValid) d.SendHapticImpulse(0, amp, sec); }
        }

        /// Inputs written by the autopilot during automated playtests (never active in normal play).
        public static class Bot
        {
            public static bool Active, Use, Light, Climb;
            public static Vector3 Move;      // world-space desired velocity
        }
    }
}

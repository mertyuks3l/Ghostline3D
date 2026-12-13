using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghostline
{
    /// All player input goes through here, so playtests can drive the game without a keyboard.
    public static class GameInput
    {
        public enum Key { Interact, Vision, Hack1, Hack2, Hack3, Crouch, Pause, Confirm, Debug, Missions }

        public static bool Simulated;
        public static Vector2 SimMove, SimLook;
        public static bool SimSprint;
        static readonly Dictionary<Key, int> simDown = new();
        public static float Sensitivity = 0.11f;

        /// Simulated key press, seen by everything on the next frame.
        public static void Press(Key k) => simDown[k] = Time.frameCount + 1;

        public static Vector2 Move
        {
            get
            {
                if (DebugMenu.Blocking) return Vector2.zero;
                if (Simulated) return SimMove;
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                var v = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                return Vector2.ClampMagnitude(v, 1);
            }
        }

        public static Vector2 Look => DebugMenu.Blocking ? Vector2.zero : Simulated ? SimLook : Mouse.current != null && Cursor.lockState == CursorLockMode.Locked ? Mouse.current.delta.ReadValue() * Sensitivity : Vector2.zero;
        public static bool Sprint => !DebugMenu.Blocking && (Simulated ? SimSprint : Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed);

        /// The debug menu takes the keyboard while it is open. Only the menu itself asks with forMenu.
        public static bool Down(Key key, bool forMenu = false)
        {
            if (!forMenu && DebugMenu.Blocking) return false;
            if (simDown.TryGetValue(key, out int f) && f == Time.frameCount) return true;
            var k = Keyboard.current;
            if (Simulated || k == null) return false;
            return key switch
            {
                Key.Interact => k.eKey.wasPressedThisFrame,
                Key.Vision => k.qKey.wasPressedThisFrame,
                Key.Hack1 => k.digit1Key.wasPressedThisFrame,
                Key.Hack2 => k.digit2Key.wasPressedThisFrame,
                Key.Hack3 => k.digit3Key.wasPressedThisFrame,
                Key.Crouch => k.cKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame,
                Key.Pause => k.escapeKey.wasPressedThisFrame,
                Key.Confirm => k.spaceKey.wasPressedThisFrame,
                Key.Debug => k.f1Key.wasPressedThisFrame,
                Key.Missions => k.tabKey.wasPressedThisFrame && !k.leftAltKey.isPressed,
                _ => false
            };
        }
    }
}

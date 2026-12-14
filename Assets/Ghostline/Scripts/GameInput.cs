using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghostline
{
    /// All player input goes through here. The keys themselves live in Assets/InputSystem_Actions (Player map),
    /// and playtests can press them without a keyboard.
    public static class GameInput
    {
        /// Each name is also the name of an action in the Player map.
        public enum Key { Interact, Vision, Hack1, Hack2, Hack3, Crouch, Jump, Throw, Pause, Confirm, Debug, Missions }

        public static bool Simulated;
        public static Vector2 SimMove, SimLook;
        public static bool SimSprint;
        static readonly Dictionary<Key, int> simDown = new();
        public static float Sensitivity = 0.11f;

        static InputAction move, look, sprint;
        static InputAction[] keys;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bind()
        {
            var map = InputSystem.actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true); look = map.FindAction("Look", true); sprint = map.FindAction("Sprint", true);
            keys = Array.ConvertAll((Key[])Enum.GetValues(typeof(Key)), k => map.FindAction(k.ToString(), true));
            map.Enable();
        }

        /// Simulated key press, seen by everything on the next frame.
        public static void Press(Key k) => simDown[k] = Time.frameCount + 1;

        public static Vector2 Move => DebugMenu.Blocking ? Vector2.zero : Simulated ? SimMove : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
        public static Vector2 Look => DebugMenu.Blocking ? Vector2.zero : Simulated ? SimLook : Cursor.lockState == CursorLockMode.Locked ? look.ReadValue<Vector2>() * Sensitivity : Vector2.zero;
        public static bool Sprint => !DebugMenu.Blocking && (Simulated ? SimSprint : sprint.IsPressed());

        /// The debug menu takes the keyboard while it is open. Only the menu itself asks with forMenu.
        public static bool Down(Key key, bool forMenu = false)
        {
            if (!forMenu && DebugMenu.Blocking) return false;
            if (simDown.TryGetValue(key, out int f) && f == Time.frameCount) return true;
            if (Simulated || !keys[(int)key].WasPressedThisFrame()) return false;
            return key != Key.Missions || Keyboard.current?.leftAltKey.isPressed != true;       // Alt+Tab is for Windows
        }
    }
}

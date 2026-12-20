using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Devour
{
    /// <summary>
    /// One place for all controls, so the game works with either Unity input backend.
    /// Layout (matches the reference video's HUD): WASD move, Shift sprint/dash, Space jump,
    /// LMB light attack, RMB heavy attack, E devour (hold), Q R F C devoured powers,
    /// Tab character creator, T force rain (debug), F1 quality, Esc pause.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Capture mode drives the player with these.</summary>
        public static Vector2 SimMove; public static bool SimSprint;

        public static Vector2 Move
        {
            get
            {
                if (SimMove != Vector2.zero) return SimMove;
                Vector2 v = Vector2.zero;
                if (Held(Key.W)) v.y += 1;
                if (Held(Key.S)) v.y -= 1;
                if (Held(Key.D)) v.x += 1;
                if (Held(Key.A)) v.x -= 1;
#if ENABLE_INPUT_SYSTEM
                var pad = Gamepad.current;
                if (pad != null && pad.leftStick.ReadValue().sqrMagnitude > 0.04f) v = pad.leftStick.ReadValue();
#endif
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Vector2 d = Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.08f : Vector2.zero;
                var pad = Gamepad.current;
                if (pad != null) d += pad.rightStick.ReadValue() * 3.5f;
                return d;
#else
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2f;
#endif
            }
        }

        public static float Zoom
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static bool LightAttack => MouseDown(0) || PadDown(PadButton.West);
        public static bool HeavyAttack => MouseDown(1) || PadDown(PadButton.North);
        public static bool Jump => Down(Key.Space) || PadDown(PadButton.South);
        public static bool Sprint => SimSprint || Held(Key.LeftShift) || PadHeld(PadButton.LeftStick);
        public static bool DashPressed => Down(Key.LeftShift) || PadDown(PadButton.East);
        public static bool DevourHeld => Held(Key.E) || PadHeld(PadButton.RightShoulder);
        public static bool Ability1 => Down(Key.Q);
        public static bool Ability2 => Down(Key.R);
        public static bool Ability3 => Down(Key.F);
        public static bool Ability4 => Down(Key.C);
        public static bool ToggleCreator => Down(Key.Tab);
        public static bool ToggleRain => Down(Key.T);
        public static bool CycleQuality => Down(Key.F1);
        public static bool Pause => Down(Key.Escape);
        public static bool ToggleCodex => Down(Key.J);
        public static bool AnyClick => MouseDown(0);

        public enum Key { W, A, S, D, E, Q, R, F, C, T, J, Space, LeftShift, Tab, Escape, F1 }
        enum PadButton { South, East, West, North, LeftStick, RightShoulder }

#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Controls.KeyControl Ctl(Key k)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            switch (k)
            {
                case Key.W: return kb.wKey; case Key.A: return kb.aKey; case Key.S: return kb.sKey; case Key.D: return kb.dKey;
                case Key.E: return kb.eKey; case Key.Q: return kb.qKey; case Key.R: return kb.rKey; case Key.F: return kb.fKey;
                case Key.C: return kb.cKey; case Key.T: return kb.tKey; case Key.J: return kb.jKey; case Key.Space: return kb.spaceKey;
                case Key.LeftShift: return kb.leftShiftKey; case Key.Tab: return kb.tabKey; case Key.Escape: return kb.escapeKey;
                case Key.F1: return kb.f1Key;
            }
            return null;
        }
        public static bool Held(Key k) { var c = Ctl(k); return c != null && c.isPressed; }
        public static bool Down(Key k) { var c = Ctl(k); return c != null && c.wasPressedThisFrame; }
        static bool MouseDown(int b)
        {
            var m = Mouse.current; if (m == null) return false;
            return b == 0 ? m.leftButton.wasPressedThisFrame : m.rightButton.wasPressedThisFrame;
        }
        static UnityEngine.InputSystem.Controls.ButtonControl Pad(PadButton b)
        {
            var p = Gamepad.current; if (p == null) return null;
            switch (b)
            {
                case PadButton.South: return p.buttonSouth; case PadButton.East: return p.buttonEast;
                case PadButton.West: return p.buttonWest; case PadButton.North: return p.buttonNorth;
                case PadButton.LeftStick: return p.leftStickButton; case PadButton.RightShoulder: return p.rightShoulder;
            }
            return null;
        }
        static bool PadDown(PadButton b) { var c = Pad(b); return c != null && c.wasPressedThisFrame; }
        static bool PadHeld(PadButton b) { var c = Pad(b); return c != null && c.isPressed; }
#else
        static KeyCode Code(Key k)
        {
            switch (k)
            {
                case Key.W: return KeyCode.W; case Key.A: return KeyCode.A; case Key.S: return KeyCode.S; case Key.D: return KeyCode.D;
                case Key.E: return KeyCode.E; case Key.Q: return KeyCode.Q; case Key.R: return KeyCode.R; case Key.F: return KeyCode.F;
                case Key.C: return KeyCode.C; case Key.T: return KeyCode.T; case Key.J: return KeyCode.J; case Key.Space: return KeyCode.Space;
                case Key.LeftShift: return KeyCode.LeftShift; case Key.Tab: return KeyCode.Tab; case Key.Escape: return KeyCode.Escape;
                case Key.F1: return KeyCode.F1;
            }
            return KeyCode.None;
        }
        public static bool Held(Key k) => Input.GetKey(Code(k));
        public static bool Down(Key k) => Input.GetKeyDown(Code(k));
        static bool MouseDown(int b) => Input.GetMouseButtonDown(b);
        static bool PadDown(PadButton b) => false;
        static bool PadHeld(PadButton b) => false;
#endif
    }
}

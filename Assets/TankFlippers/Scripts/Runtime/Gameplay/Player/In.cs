using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Who currently owns the cursor.</summary>
    public static class UIState
    {
        public static bool PhoneOpen, PauseOpen, ChatOpen, PopupOpen, MenuOpen, RepairOpen, BuilderOpen;
        public static bool CursorFree => PhoneOpen || PauseOpen || ChatOpen || PopupOpen || MenuOpen || RepairOpen || BuilderOpen;

        public static void ApplyCursor()
        {
            // Windows has one mouse lock for all programs: a test without a window would take the mouse out of the game somebody plays
            if (Application.isBatchMode) return;
            bool free = CursorFree || NetPlayer.Local == null;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }

    /// <summary>Input helpers (new Input System only). Gameplay input is muted while a UI wants the cursor.</summary>
    public static class In
    {
        public static bool Blocked => UIState.CursorFree || PhotoMode.On;
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad P => Gamepad.current;
        /// <summary>Tests: a key held down (UnityEngine.InputSystem.Key.None = nothing).</summary>
        public static UnityEngine.InputSystem.Key FakeHold = UnityEngine.InputSystem.Key.None;
        public static bool Key(Key k) => (FakeHold != UnityEngine.InputSystem.Key.None && FakeHold == k) || (K != null && K[k].isPressed)
            || PadKey(k);
        /// <summary>Tests: a key press in exactly one frame.</summary>
        public static UnityEngine.InputSystem.Key FakeKey = UnityEngine.InputSystem.Key.None;
        public static int FakeKeyFrame = -1;
        public static bool Down(Key k) => (FakeKeyFrame == Time.frameCount && FakeKey == k) || (K != null && K[k].wasPressedThisFrame)
            || PadDown(k);
        public static bool G(Key k) => !Blocked && Key(k);
        public static bool GDown(Key k) => !Blocked && Down(k);
        /// <summary>Test automation can hold the mouse buttons.</summary>
        public static bool FakeLMB, FakeRMB;
        public static int FakeLMBFrame = -1, FakeRMBFrame = -1;
        public static bool LMB =>
            FakeLMB || (!Blocked && ((M != null && M.leftButton.isPressed) || (P != null && P.rightTrigger.isPressed)));

        public static bool LMBDown =>
            FakeLMBFrame == Time.frameCount
                || (!Blocked && ((M != null && M.leftButton.wasPressedThisFrame) || (P != null && P.rightTrigger.wasPressedThisFrame)));

        public static bool RMB =>
            FakeRMB || (!Blocked && ((M != null && M.rightButton.isPressed) || (P != null && P.leftTrigger.isPressed)));

        public static bool RMBDown =>
            FakeRMBFrame == Time.frameCount
                || (!Blocked && ((M != null && M.rightButton.wasPressedThisFrame) || (P != null && P.leftTrigger.wasPressedThisFrame)));

        public static Vector2 Look => (Blocked ? Vector2.zero : (M != null ? M.delta.ReadValue() : Vector2.zero) + PadLook) + FakeLook;
        /// <summary>Test automation can move the mouse (pixels per frame).</summary>
        public static Vector2 FakeLook;
        public static float Scroll => Blocked ? 0 : (M != null ? M.scroll.ReadValue().y : 0) + PadScroll;
        /// <summary>Test automation can hold the movement keys (x = strafe, y = forward).</summary>
        public static Vector2 FakeMove;
        public static bool FakeJump;

        public static Vector2 Move
        {
            get
            {
                if (FakeMove != Vector2.zero) return FakeMove;
                return Blocked ? Vector2.zero : RawMove;
            }
        }

        /// <summary>The movement keys even while the game itself is muted (the photo mode flies with them).</summary>
        public static Vector2 RawMove
        {
            get
            {
                var v = K == null ? Vector2.zero
                    : new Vector2((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0),
                        (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0));
                if (v == Vector2.zero && P != null) v = P.leftStick.ReadValue(); // (the stick's own dead zone applies)
                return v.sqrMagnitude > 1 ? v.normalized : v;
            }
        }

        // ------------------------------------------------------------------ gamepad
        // Layout (Xbox names): left stick move, right stick look, RT = LMB, LT = RMB, A jump, X interact (E),
        // Y pocket / use (F), B back, LB / RB previous / next tool, L3 sprint (latches until the stick lets go),
        // R3 crouch, d-pad: left / right rotate (Q / R), down drop (G), up high five (H), View phone, Menu pause.
        // LB + RB held together: the chat wheel (chat, wave, dance; HudWheel), picked with the right stick or the d-pad.
        /// <summary>True while the gamepad was the last thing touched: prompts then name pad buttons.</summary>
        public static bool PadActive;
        static int padFrame = -1;
        static bool sprintLatch, stickBusy;

        /// <summary>Right stick in "mouse pixels" for this frame (response curve x·|x| for fine aiming).</summary>
        static Vector2 PadLook
        {
            get
            {
                if (P == null) return Vector2.zero;
                if (WheelHeld) stickBusy = true;
                else if (P.rightStick.ReadValue().sqrMagnitude < 0.06f) stickBusy = false;
                if (stickBusy) return Vector2.zero; // (it points at the chat wheel, or just did)
                var r = P.rightStick.ReadValue();
                return r * r.magnitude * 2400f * Time.unscaledDeltaTime;
            }
        }

        /// <summary>Both shoulder buttons down: the chat wheel is open (its right stick and d-pad do nothing else meanwhile).</summary>
        public static bool WheelHeld => P != null && P.leftShoulder.isPressed && P.rightShoulder.isPressed;

        public static Vector2 WheelStick
        {
            get
            {
                if (P == null) return Vector2.zero;
                var r = P.rightStick.ReadValue();
                return r.sqrMagnitude > 0.2f ? r : P.dpad.ReadValue();
            }
        }

        /// <summary>The right stick for the photo mode.</summary>
        public static Vector2 PadStick => PadLook;
        /// <summary>The shoulder buttons held: 1 = right, -1 = left (zoom in the photo mode).</summary>
        public static float PadZoom => P == null ? 0 : (P.rightShoulder.isPressed ? 1 : 0) - (P.leftShoulder.isPressed ? 1 : 0);

        static float PadScroll => P == null ? 0
            : (P.leftShoulder.wasPressedThisFrame ? 1 : 0) - (P.rightShoulder.wasPressedThisFrame ? 1 : 0);
        public static bool PadBack => P != null && P.buttonEast.wasPressedThisFrame;
        public static bool PadStart => P != null && P.startButton.wasPressedThisFrame;
        public static bool PadSelect => P != null && P.selectButton.wasPressedThisFrame;

        static UnityEngine.InputSystem.Controls.ButtonControl Pad(Key k)
        {
            var p = P;
            if (p == null || WheelHeld && (k == UnityEngine.InputSystem.Key.Q || k == UnityEngine.InputSystem.Key.R
                || k == UnityEngine.InputSystem.Key.G || k == UnityEngine.InputSystem.Key.H))
                return null;
            switch (k)
            {
                case UnityEngine.InputSystem.Key.E: return p.buttonWest;
                case UnityEngine.InputSystem.Key.F: return p.buttonNorth;
                case UnityEngine.InputSystem.Key.Space: return p.buttonSouth;
                case UnityEngine.InputSystem.Key.C: case UnityEngine.InputSystem.Key.LeftCtrl: return p.rightStickButton;
                case UnityEngine.InputSystem.Key.LeftShift: return p.leftStickButton;
                case UnityEngine.InputSystem.Key.Q: return p.dpad.left;
                case UnityEngine.InputSystem.Key.R: return p.dpad.right;
                case UnityEngine.InputSystem.Key.G: return p.dpad.down;
                case UnityEngine.InputSystem.Key.H: return p.dpad.up;
                case UnityEngine.InputSystem.Key.Tab: return p.selectButton;
                case UnityEngine.InputSystem.Key.Escape: return p.buttonEast;
                case UnityEngine.InputSystem.Key.W: return p.leftStick.up;
                case UnityEngine.InputSystem.Key.S: return p.leftStick.down;
                case UnityEngine.InputSystem.Key.A: return p.leftStick.left;
                case UnityEngine.InputSystem.Key.D: return p.leftStick.right;
            }
            return null;
        }

        static bool PadKey(Key k)
        {
            if (k == UnityEngine.InputSystem.Key.LeftShift) return SprintLatched();
            var b = Pad(k);
            return b != null && b.isPressed;
        }

        static bool PadDown(Key k) { var b = Pad(k); return b != null && b.wasPressedThisFrame; }

        static bool SprintLatched()
        {
            if (P == null) return false;
            if (padFrame != Time.frameCount)
            {
                padFrame = Time.frameCount;
                if (P.leftStickButton.wasPressedThisFrame) sprintLatch = true;
                if (P.leftStick.ReadValue().sqrMagnitude < 0.04f) sprintLatch = false;
            }
            return sprintLatch || P.leftStickButton.isPressed;
        }

        /// <summary>Keep <see cref="PadActive"/> up to date (called once per frame by <see cref="PadCursor"/>).</summary>
        public static void TrackDevice()
        {
            var p = P;
            if (p != null)
            {
                bool pad = p.leftStick.ReadValue().sqrMagnitude > 0.09f || p.rightStick.ReadValue().sqrMagnitude > 0.09f
                    || p.buttonSouth.isPressed || p.buttonWest.isPressed ||
                           p.buttonNorth.isPressed || p.buttonEast.isPressed || p.rightTrigger.isPressed || p.leftTrigger.isPressed
                    || p.leftShoulder.isPressed ||
                           p.rightShoulder.isPressed || p.startButton.isPressed || p.selectButton.isPressed
                    || p.dpad.ReadValue().sqrMagnitude > 0.25f;
                if (pad) PadActive = true;
            }
            else PadActive = false;
            if (PadActive
                && ((M != null && (M.delta.ReadValue().sqrMagnitude > 4f || M.leftButton.wasPressedThisFrame))
                    || (K != null
                        && (K.wKey.isPressed || K.aKey.isPressed || K.sKey.isPressed || K.dKey.isPressed || K.spaceKey.isPressed
                            || K.escapeKey.isPressed))))
                PadActive = false;
        }

        static readonly (string key, string pad)[] PadNames =
        {
            ("[Z] wave   [X] dance   [H] high five   [T] chat", "[LB+RB] wave, dance, chat   [H] high five"),
            ("[Z] [X] [H]", "[LB+RB] [H]"), ("[T]", "[LB+RB]"),
            ("[Hold LMB]", "[Hold RT]"), ("[Hold RMB]", "[Hold LT]"), ("[Hold E]", "[Hold X]"), ("[Hold F]", "[Hold Y]"),
            ("[F with net]", "[Y with net]"),
            ("[LMB]", "[RT]"), ("[RMB]", "[LT]"), ("[E]", "[X]"), ("[F]", "[Y]"), ("[G]", "[D-pad ▼]"), ("[H]", "[D-pad ▲]"),
            ("[Q/R]", "[D-pad ◄/►]"),
            ("[Q]", "[D-pad ◄]"), ("[R]", "[D-pad ►]"), ("[TAB]", "[View]"), ("[ESC]", "[B]"), ("[Space]", "[A]"), ("[Ctrl]", "[R3]"),
            ("[Wheel]", "[LB/RB]"),
            ("[Scroll]", "[LB/RB]"), ("[W/S]", "[Left stick]"), ("[A/D]", "[Left stick]"), ("Move the mouse", "Move the right stick"),
            ("move the mouse", "move the right stick"),
            ("with the mouse", "with the right stick"),
        };

        /// <summary>Prompts are written for keyboard and mouse; with a gamepad in hand they name its buttons instead.</summary>
        public static string Prompt(string s)
        {
            if (!PadActive || string.IsNullOrEmpty(s) || s.IndexOf('[') < 0 && s.IndexOf("ouse", System.StringComparison.Ordinal) < 0)
                return s;
            foreach (var (k, p) in PadNames) if (s.Contains(k)) s = s.Replace(k, p);
            return s;
        }
    }
}

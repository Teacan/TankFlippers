using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TF
{
    /// <summary>A virtual gamepad plays the game.</summary>
    public static partial class TestBot
    {
        // ------------------------------------------------------------------ gamepad
        static Gamepad testPad;
        static GamepadState padState;
        static void PadSet(GamepadState s) { padState = s; InputSystem.QueueStateEvent(testPad, s); }

        static IEnumerator PadPress(GamepadButton b, float hold = 0.08f)
        {
            PadSet(padState.WithButton(b, true));
            yield return new WaitForSecondsRealtime(hold);
            PadSet(padState.WithButton(b, false));
            yield return new WaitForSecondsRealtime(0.25f);
        }

        static Vector2 ScreenPos(RectTransform rt)
        {
            var c = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>-tf_test pad: a virtual gamepad plays: the left stick walks, the right stick looks, RB switches tools and
        /// the hint names pad buttons, View opens the phone, the left stick steers the cursor onto the Trophies app, A opens
        /// it, the right stick scrolls the list, B backs out twice, Menu pauses, B resumes, and a key press hands the prompts
        /// back to the keyboard. Prints PAD OK / FAIL.</summary>
        public static IEnumerator PadTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            World.I.S_Meta();
            World.I.Flush();
            HUD.CloseAllPopups();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // (the test window may not have focus)
            // a virtual mouse and keyboard stand in for the real ones while the test runs: the pad cursor then never warps
            // this PC's real cursor, and someone using the PC meanwhile can't hand the prompts back to the mouse
            var realMouse = Mouse.current;
            var realKb = Keyboard.current;
            var vMouse = InputSystem.AddDevice<Mouse>("TFTestMouse");
            var vKb = InputSystem.AddDevice<Keyboard>("TFTestKeyboard");
            if (realMouse != null) InputSystem.DisableDevice(realMouse);
            if (realKb != null) InputSystem.DisableDevice(realKb);
            vMouse.MakeCurrent();
            vKb.MakeCurrent();
            InputState.Change(vMouse.position, new Vector2(Offscreen.Width * 0.5f, Offscreen.Height * 0.5f));
            testPad = InputSystem.AddDevice<Gamepad>("TFTestPad");
            testPad.MakeCurrent();
            padState = new GamepadState();
            yield return new WaitForSecondsRealtime(0.3f);
            var fails = new System.Collections.Generic.List<string>();
            void Check(bool ok, string what)
            {
                Log((ok ? "ok   " : "FAIL ") + what);
                if (!ok) fails.Add(what);
            }

            // 1) walk and look
            var me = NetPlayer.Local.transform;
            Vector3 p0 = me.position;
            float yaw0 = NetPlayer.Local.yaw;
            var s = padState;
            s.rightStick = new Vector2(1, 0);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.35f);
            s.rightStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.1f);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, NetPlayer.Local.yaw));
            s.leftStick = new Vector2(0, 1);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.8f);
            s.leftStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.2f);
            var moved = me.position - p0;
            moved.y = 0;
            Check(turned > 10f, "right stick turns the camera (" + turned.ToString("0") + "°)");
            Check(moved.magnitude > 0.5f, "left stick walks (" + moved.magnitude.ToString("0.00") + " m)");
            Check(In.PadActive, "pad counts as the active device");

            // 2) RB switches tools; the hint above the hotbar names pad buttons
            var tool0 = PlayerTools.I.tool;
            yield return PadPress(GamepadButton.RightShoulder);
            yield return new WaitForSecondsRealtime(0.3f);
            string hint = HUD.ToolHintText;
            // (the test window also hears this PC's real mouse, which hands the prompts back to it: nudge the pad and read again)
            for (int i = 0; i < 3 && !hint.Contains("RT]"); i++)
            {
                s = padState;
                s.rightStick = new Vector2(0.45f, 0);
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.06f);
                s.rightStick = Vector2.zero;
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.1f);
                hint = HUD.ToolHintText;
                Log("hint re-read after a pad nudge (pad active " + In.PadActive + ")");
            }
            Check(PlayerTools.I.tool != tool0, "RB switches the tool (" + tool0 + " -> " + PlayerTools.I.tool + ")");
            Check(hint.Contains("RT]") && !hint.Contains("LMB"), "tool hint names pad buttons: '" + hint + "'");
            yield return Boot.Shot("pd01_pad_hint");

            // 2b) both shoulder buttons: the chat wheel; the right stick points, letting go picks
            var tool1 = PlayerTools.I.tool;
            IEnumerator WheelPick(Vector2 stick, string shot)
            {
                PadSet(padState.WithButton(GamepadButton.LeftShoulder, true));
                yield return new WaitForSecondsRealtime(0.05f);
                PadSet(padState.WithButton(GamepadButton.RightShoulder, true));
                yield return new WaitForSecondsRealtime(0.1f);
                var st = padState;
                st.rightStick = stick;
                PadSet(st);
                yield return new WaitForSecondsRealtime(0.3f);
                if (shot != null) yield return Boot.Shot(shot);
                PadSet(padState.WithButton(GamepadButton.LeftShoulder, false).WithButton(GamepadButton.RightShoulder, false));
                yield return new WaitForSecondsRealtime(0.1f);
                st = padState;
                st.rightStick = Vector2.zero;
                PadSet(st);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            float yaw1 = NetPlayer.Local.yaw;
            yield return WheelPick(new Vector2(0.7f, -0.7f), "pd01b_chat_wheel");
            Check(HUD.LastChat.Contains("Need help!"), "the wheel says 'Need help!' (" + HUD.LastChat + ")");
            Check(PlayerTools.I.tool == tool1, "the tool stays in hand (" + PlayerTools.I.tool + ")");
            yield return WheelPick(new Vector2(-1f, 0), null);
            Check(NetPlayer.Local.emote == 1, "the wheel waves (" + NetPlayer.Local.emote + ")");
            Check(Mathf.Abs(Mathf.DeltaAngle(yaw1, NetPlayer.Local.yaw)) < 12f, "the camera holds still meanwhile");
            yield return WheelPick(new Vector2(0, 1f), null);
            Check(UIState.ChatOpen, "the wheel opens the chat line");
            yield return PadPress(GamepadButton.East);
            Check(!UIState.ChatOpen, "B closes the chat line");

            // 3) View opens the phone; the left stick steers the cursor onto the Trophies app; A opens it
            yield return PadPress(GamepadButton.Select);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Phone.IsOpen, "View opens the phone");
            RectTransform icon = null;
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rt.name == "Icon" && rt.gameObject.activeInHierarchy && rt.parent != null && rt.parent.name == "Trophies")
                    icon = rt;
            Canvas phoneCanvas = icon != null ? icon.GetComponentInParent<Canvas>() : null;
            bool onIcon = false;
            if (icon != null)
            {
                var target = ScreenPos(icon);
                Vector2 m0 = Mouse.current.position.ReadValue();
                float t = 0;
                while (t < 5f)
                {
                    var d = target - Mouse.current.position.ReadValue();
                    if (d.magnitude < 14f) { onIcon = true; break; }
                    s = padState;
                    s.leftStick = Vector2.ClampMagnitude(d / 220f, 1f);
                    if (s.leftStick.magnitude < 0.25f) s.leftStick = s.leftStick.normalized * 0.25f;
                    PadSet(s);
                    yield return null;
                    t += Time.unscaledDeltaTime;
                }
                s = padState;
                s.leftStick = Vector2.zero;
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.15f);
                Log("cursor " + m0 + " -> " + Mouse.current.position.ReadValue() + ", icon at " + target + " after " + t.ToString("0.0")
                    + " s");
            }
            Check(onIcon, "left stick moves the cursor onto the Trophies icon");
            Check(In.PadActive, "pad stays active while it moves the cursor");
            yield return PadPress(GamepadButton.South);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Phone.I.AppName == "Trophies", "A clicks the app open (" + Phone.I.AppName + ")");

            // 4) the right stick scrolls the list under the cursor
            UnityEngine.UI.ScrollRect sr = null;
            foreach (var r in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None))
                if (r.isActiveAndEnabled && r.GetComponentInParent<Canvas>() == phoneCanvas)
                    sr = r;
            float sp0 = sr != null ? sr.verticalNormalizedPosition : -1;
            s = padState;
            s.rightStick = new Vector2(0, -1);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.5f);
            s.rightStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.3f);
            float sp1 = sr != null ? sr.verticalNormalizedPosition : -1;
            Check(sr != null && sp1 < sp0 - 0.05f,
                "right stick scrolls the list (" + sp0.ToString("0.00") + " -> " + sp1.ToString("0.00") + ")");
            yield return Boot.Shot("pd02_pad_phone");

            // 5) B: back to the home screen, then close
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Phone.IsOpen && Phone.I.AppName == "Home", "B goes back to the home screen");
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!Phone.IsOpen, "B again closes the phone");

            // 6) Menu pauses, B resumes
            yield return PadPress(GamepadButton.Start);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Menus.ScreenName == "Pause", "Menu opens the pause menu (" + Menus.ScreenName + ")");
            yield return Boot.Shot("pd03_pad_pause");
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Menus.ScreenName == "None", "B closes the pause menu (" + Menus.ScreenName + ")");

            // 7) a bump rumbles (no way to feel it here: it must just not throw), then a key hands the prompts back
            CamShake.Add(0.4f);
            yield return new WaitForSecondsRealtime(0.4f);
            if (Keyboard.current != null)
            {
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
                yield return new WaitForSecondsRealtime(0.1f);
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.3f);
                hint = HUD.ToolHintText;
                Check(!In.PadActive && (hint.Contains("LMB") || hint.Length == 0), "keyboard takes over again: '" + hint + "'");
            }
            InputSystem.RemoveDevice(testPad);
            testPad = null;
            InputSystem.RemoveDevice(vMouse);
            InputSystem.RemoveDevice(vKb);
            if (realMouse != null) InputSystem.EnableDevice(realMouse);
            if (realKb != null) InputSystem.EnableDevice(realKb);
            yield return Finish(fails.Count == 0 ? "PAD OK" : "PAD FAIL (" + string.Join("; ", fails) + ")");
        }
    }
}

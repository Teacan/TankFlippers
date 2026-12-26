using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Gamepad in menus and on the phone: the left stick (or d-pad) moves the real mouse cursor, A clicks,
    /// the right stick scrolls the list under the cursor. Also tracks which device is in use and plays rumble.</summary>
    public class PadCursor : MonoBehaviour
    {
        static PadCursor I;
        bool clickHeld;
        static float rumbleT, rumbleLen, rumbleLow, rumbleHigh;
        static bool rumbling;
        static readonly List<RaycastResult> hits = new List<RaycastResult>();

        public static void Ensure(GameObject host) { if (I == null) I = host.AddComponent<PadCursor>(); }

        /// <summary>A short shake of the gamepad (strength 0..1). Camera shake calls this, so every bump is felt.</summary>
        public static void Rumble(float strength, float secs = 0.22f)
        {
            if (strength <= 0.01f) return;
            rumbleLow = Mathf.Max(rumbleT > 0 ? rumbleLow : 0, Mathf.Clamp01(strength));
            rumbleHigh = Mathf.Max(rumbleT > 0 ? rumbleHigh : 0, Mathf.Clamp01(strength * 0.7f));
            rumbleLen = rumbleT = Mathf.Max(rumbleT, secs);
        }

        void Update()
        {
            In.TrackDevice();
            var p = Gamepad.current;
            var m = Mouse.current;
            UpdateRumble(p);
            if (p == null || m == null) return;
            bool ui = UIState.CursorFree || NetPlayer.Local == null;
            if (!ui)
            {
                if (clickHeld) SetLeft(m, false);
                return;
            }

            var s = p.leftStick.ReadValue() + p.dpad.ReadValue() * 0.55f;
            if (s.sqrMagnitude > 0.0025f)
            {
                float speed = 1500f * Offscreen.Height / 1080f;
                var pos = m.position.ReadValue() + s * Mathf.Clamp01(s.magnitude) * speed * Time.unscaledDeltaTime;
                pos.x = Mathf.Clamp(pos.x, 0, Offscreen.Width - 1);
                pos.y = Mathf.Clamp(pos.y, 0, Offscreen.Height - 1);
                InputState.Change(m.position, pos);
                if (!Application.isBatchMode) m.WarpCursorPosition(pos); // (tests: hands off the real mouse)
            }
            if (p.buttonSouth.wasPressedThisFrame) SetLeft(m, true);
            else if (clickHeld && !p.buttonSouth.isPressed) SetLeft(m, false);

            float sy = p.rightStick.ReadValue().y;
            if (Mathf.Abs(sy) > 0.15f) ScrollUnder(m.position.ReadValue(), sy * Mathf.Abs(sy) * Time.unscaledDeltaTime);
        }

        void SetLeft(Mouse m, bool down)
        {
            m.CopyState<MouseState>(out var st);
            st = st.WithButton(MouseButton.Left, down);
            InputState.Change(m, st);
            clickHeld = down;
        }

        static void ScrollUnder(Vector2 pos, float amount)
        {
            var es = EventSystem.current;
            if (es == null) return;
            var ped = new PointerEventData(es) { position = pos };
            hits.Clear();
            es.RaycastAll(ped, hits);
            foreach (var h in hits)
            {
                if (h.gameObject == null) continue;
                var sr = h.gameObject.GetComponentInParent<ScrollRect>();
                if (sr == null || sr.content == null) continue;
                float over = sr.content.rect.height - ((RectTransform)sr.transform).rect.height;
                if (over > 1f) sr.verticalNormalizedPosition = Mathf.Clamp01(sr.verticalNormalizedPosition + amount * 1600f / over);
                return;
            }
        }

        static void UpdateRumble(Gamepad p)
        {
            if (rumbleT > 0)
            {
                rumbleT -= Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(rumbleT / Mathf.Max(0.01f, rumbleLen));
                if (p != null) { p.SetMotorSpeeds(rumbleLow * k, rumbleHigh * k); rumbling = true; }
            }
            else if (rumbling)
            {
                rumbling = false;
                if (p != null) p.SetMotorSpeeds(0, 0);
            }
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && Gamepad.current != null)
            {
                Gamepad.current.ResetHaptics();
                rumbleT = 0;
                rumbling = false;
            }
        }

        void OnDestroy()
        {
            if (Gamepad.current != null) Gamepad.current.ResetHaptics();
            if (I == this) I = null;
        }
    }
}

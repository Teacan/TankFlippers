using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TF
{
    /// <summary>The gamepad's chat wheel: hold both shoulder buttons, point the right stick (or the d-pad) at a slice, let go.</summary>
    public partial class HUD
    {
        static readonly (string glyph, string text)[] Slices =
        {
            ("msg", "Type..."), ("heart", "Nice one!"), ("note", "Dance"), ("bang", "Need help!"),
            ("up", "Hand up"), ("van", "To the van!"), ("crew", "Wave"), ("fish", "Watch the fish!"),
        };

        RectTransform wheel;
        readonly Image[] slicePlates = new Image[8];
        readonly Image[] sliceGlyphs = new Image[8];
        readonly TextMeshProUGUI[] sliceTexts = new TextMeshProUGUI[8];
        int slice = -1;
        bool wheelOn;
        float wheelK;
        /// <summary>Tests: the slice pointed at (-1 = none).</summary>
        public static int WheelSlice => I != null && I.wheelOn ? I.slice : -1;
        public static string LastChat => I != null && I.chatLines.Count > 0 ? I.chatLines[I.chatLines.Count - 1].t.text : "";

        void BuildWheel()
        {
            wheel = UIKit.Node(game, "ChatWheel");
            wheel.At(0.5f, 0.5f, Vector2.zero, new Vector2(10, 10));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var at = new Vector2(Mathf.Sin(a) * 340f, Mathf.Cos(a) * 214f);
                var p = UIKit.Panel(wheel, SliceOff, 26, "Slice" + i);
                p.rectTransform.At(0.5f, 0.5f, at, new Vector2(272, 64));
                p.raycastTarget = false;
                sliceGlyphs[i] = Skin.Glyph(p.transform, Slices[i].glyph, UIKit.Aqua, 0, 0.5f, new Vector2(20, 0), 32);
                var t = UIKit.Text(p.transform, Slices[i].text, 25, Color.white, UIKit.Title, TextAlignmentOptions.Left, "Text");
                t.rectTransform.Fill(62, 2, 10, 2);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                slicePlates[i] = p;
                sliceTexts[i] = t;
            }
            var plate = UIKit.Panel(wheel, SliceOff, 20, "HintPlate");
            plate.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(300, 46));
            plate.raycastTarget = false;
            var hint = UIKit.Text(plate.transform, "Point the right stick, let go", 20, Color.white, UIKit.Body, TextAlignmentOptions.Center,
                "Hint");
            hint.rectTransform.Fill(6, 2, 6, 2);
            wheel.gameObject.SetActive(false);
        }

        static readonly Color SliceOff = new Color(0.05f, 0.07f, 0.15f, 0.86f);

        void UpdateWheel(float dt)
        {
            bool on = In.WheelHeld && !In.Blocked && !PhotoMode.On;
            if (on && !wheelOn)
            {
                slice = -1;
                wheel.gameObject.SetActive(true);
                wheel.SetAsLastSibling();
                Sfx.Play(SfxId.Hover, 0.4f);
            }
            if (on)
            {
                var v = In.WheelStick;
                if (v.magnitude > 0.5f)
                {
                    int s = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(v.x, v.y), Mathf.PI * 2f) / (Mathf.PI / 4f)) % 8;
                    if (s != slice) Sfx.Play(SfxId.Hover, 0.35f, 1.2f);
                    slice = s;
                }
            }
            bool picked = wheelOn && !on;
            wheelOn = on;
            wheelK = Mathf.MoveTowards(wheelK, on ? 1 : 0, dt * 9f);
            if (wheel.gameObject.activeSelf)
            {
                wheel.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, wheelK);
                for (int i = 0; i < 8; i++)
                {
                    bool hot = i == slice;
                    slicePlates[i].color = Color.Lerp(slicePlates[i].color, hot ? UIKit.Aqua : SliceOff, 1 - Mathf.Exp(-22f * dt));
                    slicePlates[i].rectTransform.localScale = Vector3.one * (hot ? 1.1f : 1f);
                    sliceTexts[i].color = hot ? UIKit.Ink : Color.white;
                    sliceGlyphs[i].color = hot ? UIKit.Ink : UIKit.Aqua;
                }
                if (!on && wheelK <= 0) wheel.gameObject.SetActive(false);
            }
            if (picked && slice >= 0 && !In.Blocked) Pick(slice);
        }

        void Pick(int s)
        {
            var pt = PlayerTools.I;
            switch (s)
            {
                case 0: OpenChat(); break;
                case 2: if (pt != null) pt.Dance(); break;
                case 4: if (pt != null) pt.HandUp(); break;
                case 6: if (pt != null) pt.Wave(); break;
                default: Send(Slices[s].text); break;
            }
        }
    }
}

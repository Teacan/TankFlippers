// Bars, sliders, switches, key caps and chips.
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>A glass tube filled with coloured liquid: it sloshes to its new level, little bubbles run along it.</summary>
    public class LiquidBar : MonoBehaviour
    {
        Image fill;
        RectTransform fr;
        readonly Image[] bub = new Image[3];
        float w, h, want, shown = -1, flash;
        Color col, colS;
        float gap;

        public static LiquidBar Make(Transform parent, float w, float h, Color c, string name = "Liquid")
        {
            var root = UIKit.Node(parent, name);
            root.sizeDelta = new Vector2(w, h);
            var b = root.gameObject.AddComponent<LiquidBar>();
            b.w = w;
            b.h = h;
            b.col = b.colS = c;
            b.gap = h > 9 ? 2.5f : 1.5f;
            int r = Mathf.Max(2, Mathf.RoundToInt(h * 0.5f));
            var bg = Skin.Img(root, Tex.RoundRect(r), new Color(0.02f, 0.04f, 0.13f, 0.78f), "Tube", Image.Type.Sliced);
            bg.rectTransform.Fill();
            b.fill = Skin.Img(root, Tex.RoundRect(Mathf.Max(1, Mathf.RoundToInt(h * 0.5f - b.gap))), c, "Fill", Image.Type.Sliced);
            b.fr = b.fill.rectTransform;
            b.fr.anchorMin = b.fr.anchorMax = new Vector2(0, 0.5f);
            b.fr.pivot = new Vector2(0, 0.5f);
            b.fr.anchoredPosition = new Vector2(b.gap, 0);
            var g = b.fill.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, 0.34f);
            g.low = new Color(0, 0, 0.15f, 0.2f);
            if (h > 9)
                for (int i = 0; i < b.bub.Length; i++)
                {
                    float s = h * (0.2f + 0.08f * i);
                    b.bub[i] = Skin.Img(root, Skin.Disc, new Color(1, 1, 1, 0.42f), "Bub");
                    b.bub[i].rectTransform.anchorMin = b.bub[i].rectTransform.anchorMax = new Vector2(0, 0.5f);
                    b.bub[i].rectTransform.sizeDelta = new Vector2(s, s);
                }
            var hi = Skin.Img(root, Tex.RoundRect(2), new Color(1, 1, 1, 0.3f), "Shine", Image.Type.Sliced);
            hi.rectTransform.anchorMin = new Vector2(0, 1);
            hi.rectTransform.anchorMax = Vector2.one;
            hi.rectTransform.pivot = new Vector2(0.5f, 1);
            hi.rectTransform.sizeDelta = new Vector2(-h * 1.1f, Mathf.Max(1.5f, h * 0.13f));
            hi.rectTransform.anchoredPosition = new Vector2(0, -h * 0.16f);
            b.Set(0, c, true);
            return b;
        }

        public RectTransform Rt => (RectTransform)transform;

        public void Set(float v01, Color? c = null, bool snap = false)
        {
            v01 = Mathf.Clamp01(v01);
            if (shown >= 0 && v01 > want + 0.02f) flash = 1;
            want = v01;
            if (c.HasValue) col = c.Value;
            if (snap || shown < 0)
            {
                shown = want;
                colS = col;
                Draw();
            }
        }

        void Draw()
        {
            float hh = h - gap * 2, full = w - gap * 2, x = shown <= 0.002f ? 0 : Mathf.Lerp(Mathf.Min(hh, full), full, shown);
            fill.enabled = x > 0;
            fr.sizeDelta = new Vector2(x, hh);
            fill.color = Color.Lerp(colS, Color.white, flash * 0.6f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool move = Mathf.Abs(shown - want) > 0.0005f || flash > 0 || colS != col;
            if (move)
            {
                shown = Mathf.Lerp(shown, want, 1 - Mathf.Exp(-10f * dt));
                if (Mathf.Abs(shown - want) <= 0.0005f) shown = want;
                flash = Mathf.MoveTowards(flash, 0, dt * 2.5f);
                colS = Color.Lerp(colS, col, 1 - Mathf.Exp(-9f * dt));
                if (((Vector4)(colS - col)).sqrMagnitude < 1e-5f) colS = col;
                Draw();
            }
            if (bub[0] == null) return;
            float fx = fr.sizeDelta.x;
            for (int i = 0; i < bub.Length; i++)
            {
                float sz = bub[i].rectTransform.sizeDelta.x, room = fx - h * 0.9f;
                bool on = room > sz * 2;
                if (bub[i].enabled != on) bub[i].enabled = on;
                if (!on) continue;
                float u = Mathf.Repeat(Time.unscaledTime * (0.09f + i * 0.045f) + i * 0.37f, 1f);
                bub[i].rectTransform.anchoredPosition = new Vector2(h * 0.5f + u * room,
                    Mathf.Sin(Time.unscaledTime * (2.1f + i) + i * 2f) * h * 0.13f);
                var c = bub[i].color;
                c.a = 0.45f * Mathf.Clamp01(Mathf.Min(u, 1 - u) * 6f);
                bub[i].color = c;
            }
        }
    }

    /// <summary>Text in which "[E]", "[Hold LMB]", "[Q/R]" … are drawn as key caps and mouse buttons. Everything else is
    /// ordinary rich text.</summary>
    public class KeyText : MonoBehaviour
    {
        public TextMeshProUGUI t;
        RectTransform rt;
        string raw;
        bool pad;
        Vector2 lastSize;
        readonly List<string> keys = new List<string>();
        readonly List<(Image cap, Image icon)> caps = new List<(Image, Image)>();
        Color holdC = UIKit.Sun;

        /// <summary>The colour of the word "Hold" before a key (a dark one on paper).</summary>
        public Color hold
        {
            get => holdC;
            set
            {
                if (holdC == value) return;
                holdC = value;
                if (raw != null) Parse();
            }
        }

        public static KeyText Make(Transform parent, float size, Color c, TMP_FontAsset font = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "KeyText")
        {
            var root = UIKit.Node(parent, name);
            var k = root.gameObject.AddComponent<KeyText>();
            k.rt = root;
            k.t = UIKit.Text(root, "", size, c, font ?? UIKit.Bold, align, "T");
            k.t.rectTransform.Fill();
            return k;
        }

        public RectTransform Rt => rt;

        public string text
        {
            get => raw ?? "";
            set
            {
                if (value == raw && pad == In.PadActive) return;
                raw = value;
                pad = In.PadActive;
                Parse();
            }
        }

        /// <summary>Size of the text when it may be `maxW` wide.</summary>
        public Vector2 Preferred(float maxW) => string.IsNullOrEmpty(t.text) ? Vector2.zero : t.GetPreferredValues(t.text, maxW, 0);

        static readonly StringBuilder sb = new StringBuilder();
        static string Mouse(string k)
        {
            switch (k)
            {
                case "LMB": return "mouseL";
                case "RMB": return "mouseR";
                case "Wheel": case "Scroll": return "mouseW";
                case "Mouse": return "mouse";
            }
            return null;
        }

        void Parse()
        {
            keys.Clear();
            sb.Length = 0;
            string s = raw ?? "";
            // ("[E] Take   [G] Drop": a key and its word stay on one line)
            int i = 0;
            bool list = s.Contains("   [");
            while (i < s.Length)
            {
                int e = s[i] == '[' ? s.IndexOf(']', i) : -1;
                if (e < 0 || e - i > 16 || e == i + 1) { sb.Append(s[i++]); continue; }
                string k = s.Substring(i + 1, e - i - 1);
                i = e + 1;
                bool held = k.StartsWith("Hold "), tight = i < s.Length && ".,:;)!?".IndexOf(s[i]) >= 0;
                if (k.StartsWith("Hold "))
                {
                    sb.Append("<nobr><color=#").Append(ColorUtility.ToHtmlStringRGB(hold)).Append(">Hold</color>");
                    k = k.Substring(5);
                }
                else sb.Append("<nobr>");
                var parts = k.Length > 1 && k.IndexOf('/') > 0 ? k.Split('/') : new[] { k };
                for (int pi = 0; pi < parts.Length; pi++)
                {
                    string p = parts[pi], m = Mouse(p), gap = m != null ? "<space=0.2em>" : "<space=0.42em>";
                    // (the caps are drawn behind the text; a mouse only needs its space)
                    if (held && pi == 0) sb.Append("<space=0.22em>");
                    sb.Append(gap).Append("<link=\"").Append(keys.Count).Append("\">");
                    if (m != null) sb.Append("<color=#00000000>M</color>");
                    else sb.Append("<color=#1a2244>").Append(p).Append("</color>");
                    sb.Append("</link>").Append(tight && pi == parts.Length - 1
                        ? m != null ? "<space=0.05em>" : p.Length > 1 ? "<space=0.33em>" : "<space=0.44em>"
                        : gap);
                    keys.Add(m ?? p);
                }
                if (list)
                {
                    int end = s.IndexOf("   ", i, System.StringComparison.Ordinal);
                    if (end < 0) end = s.Length;
                    string word = s.Substring(i, end - i);
                    if (word.Length < 30 && word.IndexOf('[') < 0 && word.IndexOf('\n') < 0)
                    {
                        sb.Append(word);
                        i = end;
                    }
                }
                sb.Append("</nobr>");
            }
            t.text = sb.ToString();
            lastSize = new Vector2(-1, -1);
            Place();
        }

        void LateUpdate() { if (keys.Count > 0 && rt.rect.size != lastSize) Place(); }

        void Place()
        {
            if (!t.isActiveAndEnabled) { lastSize = new Vector2(-1, -1); return; } // (LateUpdate does it once it shows)
            lastSize = rt.rect.size;
            if (keys.Count > 0) t.ForceMeshUpdate();
            var info = t.textInfo;
            int n = 0;
            for (int l = 0; keys.Count > 0 && l < info.linkCount; l++)
            {
                var li = info.linkInfo[l];
                if (li.linkTextLength <= 0 || !int.TryParse(li.GetLinkID(), out int id) || id >= keys.Count) continue;
                var a = info.characterInfo[li.linkTextfirstCharacterIndex];
                var b = info.characterInfo[li.linkTextfirstCharacterIndex + li.linkTextLength - 1];
                if (n >= caps.Count)
                {
                    var c = Skin.Img(rt, null, Color.white, "Cap");
                    c.transform.SetAsFirstSibling();
                    var ic = Skin.Img(c.transform, null, Color.white, "Icon");
                    ic.rectTransform.Fill();
                    caps.Add((c, ic));
                }
                var (cap, icon) = caps[n++];
                float f = a.pointSize, x0 = a.origin, x1 = b.xAdvance;
                string k = keys[id];
                bool mouse = k.StartsWith("mouse");
                Color? round = pad && k.Length == 1
                    ? k == "A" ? Skin.H("7be07a")
                        : k == "B" ? Skin.H("ff7d78")
                        : k == "X" ? Skin.H("7cc0ff")
                        : k == "Y" ? Skin.H("ffd860")
                        : (Color?)null
                    : null;
                float cy = a.baseLine + f * 0.355f, ch = f * 1.3f, cw = Mathf.Max(ch, x1 - x0 + f * 0.62f);
                if (mouse || round.HasValue) cw = ch;
                cap.sprite = mouse ? IconPainter.MouseIcon(k) : round.HasValue ? Skin.Disc : Skin.KeyCapSprite;
                cap.type = mouse || round.HasValue ? Image.Type.Simple : Image.Type.Sliced;
                cap.color = round ?? Color.white;
                icon.gameObject.SetActive(false);
                cap.gameObject.SetActive(true);
                cap.preserveAspect = mouse;
                cap.rectTransform.sizeDelta = new Vector2(cw, mouse ? ch * 1.1f : ch);
                cap.pixelsPerUnitMultiplier = 26f / Mathf.Max(8f, f * 1.05f);
                cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = cap.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                cap.transform.localPosition =
                    t.transform.localPosition + new Vector3((x0 + x1) * 0.5f, cy - (mouse || round.HasValue ? 0 : f * 0.045f), 0);
            }
            for (int i = n; i < caps.Count; i++) caps[i].cap.gameObject.SetActive(false);
        }
    }

    /// <summary>A tube of water with a bubble to drag; its value stands on the right.</summary>
    public static class WaterSlider
    {
        public static Slider Make(RectTransform parent, float min, float max, float val, Action<float> set, Func<float, string> fmt,
            bool whole = false, float labelW = 96, float size = 26)
        {
            var bg = UIKit.Node(parent, "Slider");
            bg.Fill(0, 0, labelW + 16, 0);
            var hit = bg.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var s = bg.gameObject.AddComponent<Slider>();
            var track = UIKit.Panel(bg, new Color(0.01f, 0.03f, 0.12f, 0.85f), 11, "Track");
            track.raycastTarget = false;
            track.rectTransform.anchorMin = new Vector2(0, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 22);
            var rim = Skin.Img(track.transform, Tex.RoundRect(11, 2), new Color(0.7f, 0.92f, 1f, 0.35f), "Rim", Image.Type.Sliced);
            rim.rectTransform.Fill();
            var fillArea = UIKit.Node(bg, "FillArea");
            fillArea.anchorMin = new Vector2(0, 0.5f);
            fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.sizeDelta = new Vector2(-28, 14);
            var fill = UIKit.Panel(fillArea, UIKit.Aqua, 7, "Fill");
            fill.rectTransform.sizeDelta = new Vector2(16, 0);
            fill.raycastTarget = false;
            var g = fill.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, 0.4f);
            g.low = new Color(0, 0, 0.15f, 0.2f);
            var handleArea = UIKit.Node(bg, "HandleArea");
            handleArea.Fill(20, 0, 20, 0);
            var handle = UIKit.Node(handleArea, "Handle");
            handle.sizeDelta = new Vector2(44, 0);
            var knob = Skin.Bubble(handle, 44, Skin.Paper, null, "Knob");
            var ki = knob.Find("Disc").GetComponent<Image>();
            ki.raycastTarget = true;
            var dot = Skin.Img(knob, Skin.Disc, UIKit.Aqua, "Dot");
            dot.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(15, 15));
            s.fillRect = fill.rectTransform;
            s.handleRect = handle;
            s.targetGraphic = ki;
            s.wholeNumbers = whole;
            s.minValue = min;
            s.maxValue = max;
            s.value = val;
            var label = UIKit.Text(parent, fmt(val), size, UIKit.Sun, UIKit.Title, TextAlignmentOptions.MidlineRight, "Value");
            label.rectTransform.At(1, 0.5f, new Vector2(-8, 0), new Vector2(labelW, 50));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            s.onValueChanged.AddListener(v => { set(v); label.text = fmt(v); });
            return s;
        }
    }

    /// <summary>An on / off switch: the knob slides over, the track fills with colour.</summary>
    public class ToggleSwitch : MonoBehaviour
    {
        bool on;
        float k;
        Image track;
        RectTransform knob;
        Action<bool> change;

        public static ToggleSwitch Make(Transform parent, bool on, Action<bool> change)
        {
            var root = UIKit.Node(parent, "Switch");
            root.sizeDelta = new Vector2(96, 46);
            var s = root.gameObject.AddComponent<ToggleSwitch>();
            s.on = on;
            s.k = on ? 1 : 0;
            s.change = change;
            s.track = Skin.Img(root, Tex.RoundRect(23), Color.white, "Track", Image.Type.Sliced);
            s.track.rectTransform.Fill();
            s.track.raycastTarget = true;
            Skin.Candy(s.track, 23);
            s.knob = Skin.Bubble(root, 40, Skin.Paper, null, "Knob");
            s.knob.anchorMin = s.knob.anchorMax = new Vector2(0, 0.5f);
            s.knob.pivot = new Vector2(0.5f, 0.5f);
            Skin.Glyph(s.knob, "fish", new Color(1f, 0.55f, 0.2f), 0.5f, 0.5f, Vector2.zero, 27).rectTransform.localScale =
                new Vector3(-1, 1, 1);
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = s.track;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                s.on = !s.on;
                Sfx.Play(SfxId.Click, 0.5f, s.on ? 1.25f : 0.9f);
                s.change?.Invoke(s.on);
            });
            root.gameObject.AddComponent<UIHover>();
            s.Draw();
            return s;
        }

        void Draw()
        {
            knob.anchoredPosition = new Vector2(Mathf.Lerp(23, 73, k * k * (3 - 2 * k)), 1);
            track.color = Color.Lerp(Skin.H("3a4572"), Skin.Mint, k);
            knob.localRotation = Quaternion.Euler(0, 0, (k - (on ? 1 : 0)) * 60f);
        }

        void Update()
        {
            float w = on ? 1 : 0;
            if (k == w) return;
            k = Mathf.MoveTowards(k, w, Time.unscaledDeltaTime * 7f);
            Draw();
        }
    }

    /// <summary>A small glass pill with an icon and a line of text; as wide as its text.</summary>
    public class Chip : MonoBehaviour
    {
        public RectTransform rt;
        public Image icon;
        public KeyText t;
        float padL, padR, h, maxW;
        string last;
        bool lastPad;

        public static Chip Make(Transform parent, float h, float size, string glyph, Color c, TMP_FontAsset font = null, float maxW = 600,
            float alpha = 0.84f, string name = "Chip")
        {
            var root = Skin.Glass(parent, Mathf.RoundToInt(Mathf.Min(h * 0.5f, 22)), name, alpha);
            var p = root.gameObject.AddComponent<Chip>();
            p.rt = root;
            p.h = h;
            p.maxW = maxW;
            p.padL = glyph != null ? h * 0.94f : h * 0.42f;
            p.padR = h * 0.44f;
            if (glyph != null) { p.icon = Skin.Glyph(root, glyph, c, 0, 0.5f, new Vector2(h * 0.24f, 0), h * 0.62f); }
            p.t = KeyText.Make(root, size, Color.white, font ?? UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            p.t.t.textWrappingMode = TextWrappingModes.NoWrap;
            p.t.Rt.Fill(p.padL, 0, 0, 1);
            root.sizeDelta = new Vector2(h * 2, h);
            return p;
        }

        public float Width => rt.sizeDelta.x;

        public void Set(string s)
        {
            if (s == last && lastPad == In.PadActive) return;
            last = s;
            lastPad = In.PadActive;
            t.text = s;
            rt.sizeDelta = new Vector2(Mathf.Min(maxW, Mathf.Ceil(t.Preferred(4000).x) + padL + padR), h);
        }
    }
}

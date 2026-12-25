using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Code-built uGUI helpers and the game's visual language (chunky, saturated, outlined).</summary>
    public static class UIKit
    {
        public static readonly Color Navy = Mats.Hex("141a33"), Navy2 = Mats.Hex("1f2850"), Navy3 = Mats.Hex("2c3870"),
            Aqua = Mats.Hex("2ee6d6"), Coral = Mats.Hex("ff5a5f"), Sun = Mats.Hex("ffd23f"), Pink = Mats.Hex("ff4fa0"),
            Lime = Mats.Hex("8cff5a"), Ink = Mats.Hex("0b0f1f"), Cream = Mats.Hex("fff6e6"), Sky = Mats.Hex("5ab4ff"),
            Purple = Mats.Hex("9a5aff");

        static TMP_FontAsset title, body, bold, sym, logo;

        /// <summary>The title font with room for a very thick outline (the logo).</summary>
        public static TMP_FontAsset Logo
        {
            get
            {
                if (logo == null) logo = Make("ChangaOne-Regular", null, 128, 26, 2048);
                return logo != null ? logo : Title;
            }
        }

        public static TMP_FontAsset Title
        {
            get
            {
                if (title == null) Init();
                return title;
            }
        }

        public static TMP_FontAsset Body
        {
            get
            {
                if (body == null) Init();
                return body;
            }
        }

        public static TMP_FontAsset Bold
        {
            get
            {
                if (bold == null) Init();
                return bold;
            }
        }

        static void Init()
        {
            sym = Make("seguisym", null);
            bold = Make("seguibl", sym);
            body = Make("seguisb", sym);
            title = Make("ChangaOne-Regular", bold);
            if (title == null) title = TMP_Settings.defaultFontAsset;
            if (body == null) body = title;
            if (bold == null) bold = title;
        }

        static TMP_FontAsset Make(string file, TMP_FontAsset fallback, int size = 72, int pad = 8, int atlas = 1024)
        {
            var f = Resources.Load<Font>("Fonts/" + file);
            if (f == null) { Debug.LogWarning("[TF] font missing " + file); return null; }
            TMP_FontAsset fa = null;
            try
            {
                fa = TMP_FontAsset.CreateFontAsset(f, size, pad, GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, true);
            }
            catch (Exception e) { Debug.LogWarning("[TF] font asset failed " + e.Message); }
            if (fa == null) return null;
            fa.name = file;
            if (fallback != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            else if (TMP_Settings.defaultFontAsset != null)
                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return fa;
        }

        // ------------------------------------------------------------------ canvas
        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            Offscreen.Adopt(c);
            c.sortingOrder = order;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080) / Mathf.Clamp(Options.UiScale, 0.7f, 1.4f);
            // Expand: the 1920x1080 layout always fits (16:9 identical at 1080p/1440p/4K; ultrawide and 16:10 add margin)
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            Scalers.Add(cs);
            return c;
        }

        static readonly List<CanvasScaler> Scalers = new List<CanvasScaler>();
        static readonly List<Canvas> put = new List<Canvas>();

        /// <summary>Everything written on the screen off (photo mode), or what was on back on.</summary>
        public static void ShowAll(bool on)
        {
            if (on)
            {
                foreach (var c in put) if (c != null) c.enabled = true;
                put.Clear();
                return;
            }
            foreach (var cs in Scalers)
            {
                var c = cs != null ? cs.GetComponent<Canvas>() : null;
                if (c == null || !c.enabled) continue;
                c.enabled = false;
                put.Add(c);
            }
        }

        public static void ApplyScale()
        {
            foreach (var cs in Scalers) if (cs) cs.referenceResolution = new Vector2(1920, 1080) / Mathf.Clamp(Options.UiScale, 0.7f, 1.4f);
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ------------------------------------------------------------------ layout helpers

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Fill(this RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rr, -t);
            return r;
        }

        /// <summary>Anchor at (ax, ay) in 0..1 with pivot the same, positioned by pos with size.</summary>
        public static RectTransform At(this RectTransform r, float ax, float ay, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image Panel(Transform parent, Color c, int radius = 18, string name = "Panel")
        {
            var r = Node(parent, name);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = Tex.RoundRect(radius);
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, TMP_FontAsset font = null,
            TextAlignmentOptions align = TextAlignmentOptions.Left, string name = "Text")
        {
            var r = Node(parent, name);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font ?? Body;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.text = s;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            return t;
        }

        public static TextMeshProUGUI Heading(Transform parent, string s, float size, Color c,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Text(parent, s, size, c, Title, align, "Heading");
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(11, 15, 31, 255);
            t.characterSpacing = 2;
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, Color bg, Color fg, float fontSize = 30,
            string name = "Button", string glyph = null)
        {
            // a flat button: one colour, a thin ink edge, no gloss (the colour is still image.color)
            var img = Panel(parent, bg, 10, name);
            Skin.Flat(img, 10);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1.2f;
            b.colors = cb;
            b.onClick.AddListener(() => { Sfx.Play(SfxId.Click, 0.5f); onClick?.Invoke(); });
            var t = Text(img.transform, label, fontSize, fg, Title, TextAlignmentOptions.Center, "Label");
            float gs = glyph != null ? fontSize * 1.12f : 0;
            t.rectTransform.Fill(10 + (glyph != null ? gs + 14 : 0), 2, 10, 2);
            t.characterSpacing = 2;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            if (glyph != null) Skin.Glyph(img.transform, glyph, fg, 0, 0.5f, new Vector2(Mathf.Max(16, fontSize * 0.55f), 2), gs);
            img.gameObject.AddComponent<UIHover>();
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0.05f, 0.3f);
            sh.effectDistance = new Vector2(0, -3);
            return b;
        }

        public static void SetLabel(Button b, string s)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t) t.text = s;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, float size, int limit = 32)
        {
            var bg = Panel(parent, new Color(1, 1, 1, 0.97f), 12, "Input");
            Skin.Frame(bg.transform, 12);
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            var area = Node(bg.transform, "TextArea");
            area.Fill(14, 6, 14, 6);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text(area, placeholder, size, new Color(0.3f, 0.3f, 0.4f, 0.6f), Body, TextAlignmentOptions.Left, "Placeholder");
            ph.rectTransform.Fill();
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            ph.fontStyle = FontStyles.Italic;
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            var tx = Text(area, "", size, Ink, Body, TextAlignmentOptions.Left, "Text");
            tx.rectTransform.Fill();
            tx.textWrappingMode = TextWrappingModes.NoWrap;
            tx.alignment = TextAlignmentOptions.MidlineLeft;
            field.textViewport = area;
            field.textComponent = tx;
            field.placeholder = ph;
            field.fontAsset = Body;
            field.pointSize = size;
            field.characterLimit = limit;
            field.caretColor = Ink;
            field.customCaretColor = true;
            field.caretWidth = 3;
            field.selectionColor = new Color(0.2f, 0.8f, 1f, 0.4f);
            return field;
        }

        /// <summary>A scroll list. Returns the content transform (vertical layout, fits its children).</summary>
        public static RectTransform ScrollList(Transform parent, out ScrollRect sr, float spacing = 10, int padding = 8)
        {
            var root = Node(parent, "Scroll");
            sr = root.gameObject.AddComponent<ScrollRect>();
            var vp = Node(root, "Viewport");
            vp.Fill();
            vp.gameObject.AddComponent<RectMask2D>();
            var img = vp.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.003f);
            var content = Node(vp, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.padding = new RectOffset(padding, padding, padding, padding);
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            vl.childForceExpandWidth = true;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 40;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        public static LayoutElement Size(Component c, float h = -1, float w = -1, float flexW = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        public static HorizontalLayoutGroup HRow(Transform parent, float spacing = 10, string name = "Row")
        {
            var r = Node(parent, name);
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlHeight = true;
            h.childControlWidth = true;
            h.childForceExpandHeight = true;
            h.childForceExpandWidth = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static string Money(int v) => (v < 0 ? "-$" : "$") + Mathf.Abs(v).ToString("N0");

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return Mats.Hex("c8d0e0");
                case Rarity.Uncommon: return Mats.Hex("6aff8a");
                case Rarity.Rare: return Mats.Hex("4ab4ff");
                case Rarity.Epic: return Mats.Hex("c45aff");
                default: return Mats.Hex("ffb020");
            }
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>Buttons bounce and wiggle a little under the cursor and give way when pressed.</summary>
    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        bool over, down;
        float s = 1;
        PopIn pop;
        void Start() { pop = GetComponent<PopIn>(); }

        public void OnPointerEnter(PointerEventData e)
        {
            over = true;
            Sfx.Play(SfxId.Hover, 0.22f);
        }

        public void OnPointerExit(PointerEventData e) { over = down = false; }
        public void OnPointerDown(PointerEventData e) { down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }

        void OnDisable()
        {
            over = down = false;
            s = 1;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (pop != null) return; // (still popping in)
            float dt = Time.unscaledDeltaTime, to = down ? 0.97f : over ? 1.03f : 1f;
            if (Mathf.Abs(s - to) < 0.0005f) return;
            s = Mathf.Lerp(s, to, 1 - Mathf.Exp(-18 * dt));
            if (Mathf.Abs(s - to) < 0.0005f) s = to;
            transform.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Left/right value picker used in options.</summary>
    public class Selector : MonoBehaviour
    {
        public string[] values;
        public int index;
        public Action<int> onChange;
        TextMeshProUGUI label;

        public static Selector Make(Transform parent, string[] values, int index, Action<int> onChange)
        {
            var row = UIKit.HRow(parent, 6, "Selector");
            var s = row.gameObject.AddComponent<Selector>();
            s.values = values;
            s.index = Mathf.Clamp(index, 0, values.Length - 1);
            s.onChange = onChange;
            var l = UIKit.Button(row.transform, "", () => s.Step(-1), UIKit.Aqua, UIKit.Ink, 28);
            UIKit.Size(l, 50, 54);
            Skin.Glyph(l.transform, "left", UIKit.Ink, 0.5f, 0.5f, new Vector2(-1, 2), 26).rectTransform.pivot = Vector2.one * 0.5f;
            var mid = UIKit.Panel(row.transform, new Color(0.01f, 0.03f, 0.12f, 0.62f), 14);
            UIKit.Size(mid, 50, -1, 1);
            s.label = UIKit.Text(mid.transform, values[s.index], 26, Color.white, UIKit.Bold, TMPro.TextAlignmentOptions.Center);
            s.label.rectTransform.Fill(8, 0, 8, 0);
            s.label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            s.label.enableAutoSizing = true;
            s.label.fontSizeMin = 15;
            s.label.fontSizeMax = 26;
            s.label.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            var r = UIKit.Button(row.transform, "", () => s.Step(1), UIKit.Aqua, UIKit.Ink, 28);
            UIKit.Size(r, 50, 54);
            Skin.Glyph(r.transform, "right", UIKit.Ink, 0.5f, 0.5f, new Vector2(1, 2), 26).rectTransform.pivot = Vector2.one * 0.5f;
            return s;
        }

        public void Step(int d)
        {
            index = (index + d + values.Length) % values.Length;
            label.text = values[index];
            onChange?.Invoke(index);
        }
    }
}

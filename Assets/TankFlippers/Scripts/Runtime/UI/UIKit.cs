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
            Lime = Mats.Hex("8cff5a"), Ink = Mats.Hex("0b0f1f"), Cream = Mats.Hex("fff6e6"), Sky = Mats.Hex("5ab4ff"), Purple = Mats.Hex("9a5aff");

        static TMP_FontAsset title, body, bold, sym;
        public static TMP_FontAsset Title { get { if (title == null) Init(); return title; } }
        public static TMP_FontAsset Body { get { if (body == null) Init(); return body; } }
        public static TMP_FontAsset Bold { get { if (bold == null) Init(); return bold; } }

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

        static TMP_FontAsset Make(string file, TMP_FontAsset fallback)
        {
            var f = Resources.Load<Font>("Fonts/" + file);
            if (f == null) { Debug.LogWarning("[TF] font missing " + file); return null; }
            TMP_FontAsset fa = null;
            try { fa = TMP_FontAsset.CreateFontAsset(f, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true); }
            catch (Exception e) { Debug.LogWarning("[TF] font asset failed " + e.Message); }
            if (fa == null) return null;
            fa.name = file;
            if (fallback != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            else if (TMP_Settings.defaultFontAsset != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return fa;
        }

        // ------------------------------------------------------------------ canvas
        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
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
        public static RectTransform RT(GameObject go) { var r = go.GetComponent<RectTransform>(); if (r == null) r = go.AddComponent<RectTransform>(); return r; }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Fill(this RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
            return r;
        }

        /// <summary>Anchor at (ax, ay) in 0..1 with pivot the same, positioned by pos with size.</summary>
        public static RectTransform At(this RectTransform r, float ax, float ay, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        public static RectTransform Pivot(this RectTransform r, float px, float py) { r.pivot = new Vector2(px, py); return r; }

        public static Image Panel(Transform parent, Color c, int radius = 18, string name = "Panel")
        {
            var r = Node(parent, name);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = Tex.RoundRect(radius);
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        public static Image Shadowed(Transform parent, Color c, int radius = 18, float offset = 8, string name = "Panel")
        {
            var sh = Panel(parent, new Color(0, 0, 0, 0.45f), radius, name + "_Shadow");
            var img = Panel(sh.transform, c, radius, name);
            img.rectTransform.Fill(0, offset, offset, 0);
            img.rectTransform.offsetMin = new Vector2(-offset, offset * 0.0f);
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = new Vector2(-offset * 0.5f, offset * 0.5f);
            img.rectTransform.offsetMax = new Vector2(-offset * 0.5f, offset * 0.5f);
            return img;
        }

        public static Image Outline(Image img, Color c, float w = 4)
        {
            var o = img.gameObject.AddComponent<Outline>();
            o.effectColor = c; o.effectDistance = new Vector2(w, -w);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, TMP_FontAsset font = null, TextAlignmentOptions align = TextAlignmentOptions.Left, string name = "Text")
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

        public static TextMeshProUGUI Heading(Transform parent, string s, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Text(parent, s, size, c, Title, align, "Heading");
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(11, 15, 31, 255);
            t.characterSpacing = 2;
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, Color bg, Color fg, float fontSize = 30, string name = "Button")
        {
            var img = Panel(parent, bg, 16, name);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.selectedColor = Color.white; cb.colorMultiplier = 1.2f; b.colors = cb;
            b.onClick.AddListener(() => { Sfx.Play(SfxId.Click, 0.5f); onClick?.Invoke(); });
            var t = Text(img.transform, label, fontSize, fg, Title, TextAlignmentOptions.Center, "Label");
            t.rectTransform.Fill(10, 4, 10, 4);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            img.gameObject.AddComponent<UIHover>();
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.5f); sh.effectDistance = new Vector2(0, -5);
            return b;
        }

        public static void SetLabel(Button b, string s) { var t = b.GetComponentInChildren<TextMeshProUGUI>(); if (t) t.text = s; }

        public static TMP_InputField Input(Transform parent, string placeholder, float size, int limit = 32)
        {
            var bg = Panel(parent, new Color(1, 1, 1, 0.95f), 12, "Input");
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            var area = Node(bg.transform, "TextArea"); area.Fill(14, 6, 14, 6);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text(area, placeholder, size, new Color(0.3f, 0.3f, 0.4f, 0.6f), Body, TextAlignmentOptions.Left, "Placeholder");
            ph.rectTransform.Fill(); ph.textWrappingMode = TextWrappingModes.NoWrap; ph.fontStyle = FontStyles.Italic;
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            var tx = Text(area, "", size, Ink, Body, TextAlignmentOptions.Left, "Text");
            tx.rectTransform.Fill(); tx.textWrappingMode = TextWrappingModes.NoWrap;
            tx.alignment = TextAlignmentOptions.MidlineLeft;
            field.textViewport = area;
            field.textComponent = tx;
            field.placeholder = ph;
            field.fontAsset = Body;
            field.pointSize = size;
            field.characterLimit = limit;
            field.caretColor = Ink; field.customCaretColor = true; field.caretWidth = 3;
            field.selectionColor = new Color(0.2f, 0.8f, 1f, 0.4f);
            return field;
        }

        /// <summary>A scroll list. Returns the content transform (vertical layout, fits its children).</summary>
        public static RectTransform ScrollList(Transform parent, out ScrollRect sr, float spacing = 10, int padding = 8)
        {
            var root = Node(parent, "Scroll");
            sr = root.gameObject.AddComponent<ScrollRect>();
            var vp = Node(root, "Viewport"); vp.Fill();
            vp.gameObject.AddComponent<RectMask2D>();
            var img = vp.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.003f);
            var content = Node(vp, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing; vl.padding = new RectOffset(padding, padding, padding, padding);
            vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp; sr.content = content; sr.horizontal = false; sr.vertical = true;
            sr.scrollSensitivity = 40; sr.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        public static LayoutElement Size(Component c, float h = -1, float w = -1, float flexW = -1)
        {
            var le = c.GetComponent<LayoutElement>(); if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        public static HorizontalLayoutGroup HRow(Transform parent, float spacing = 10, string name = "Row")
        {
            var r = Node(parent, name);
            var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childControlHeight = true; h.childControlWidth = true; h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }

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

    /// <summary>Little bounce on hover for buttons.</summary>
    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        bool over; float s = 1;
        public void OnPointerEnter(PointerEventData e) { over = true; Sfx.Play(SfxId.Hover, 0.25f); }
        public void OnPointerExit(PointerEventData e) { over = false; }
        void OnDisable() { over = false; s = 1; transform.localScale = Vector3.one; }
        void Update()
        {
            s = Mathf.Lerp(s, over ? 1.05f : 1f, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Left/right value picker used in options.</summary>
    public class Selector : MonoBehaviour
    {
        public string[] values; public int index; public Action<int> onChange; TextMeshProUGUI label;
        public static Selector Make(Transform parent, string[] values, int index, Action<int> onChange)
        {
            var row = UIKit.HRow(parent, 6, "Selector");
            var s = row.gameObject.AddComponent<Selector>();
            s.values = values; s.index = Mathf.Clamp(index, 0, values.Length - 1); s.onChange = onChange;
            var l = UIKit.Button(row.transform, "<", () => s.Step(-1), UIKit.Navy3, Color.white, 28); UIKit.Size(l, 52, 52);
            var mid = UIKit.Panel(row.transform, new Color(0, 0, 0, 0.25f), 10); UIKit.Size(mid, 52, -1, 1);
            s.label = UIKit.Text(mid.transform, values[s.index], 26, Color.white, UIKit.Bold, TMPro.TextAlignmentOptions.Center);
            s.label.rectTransform.Fill(); s.label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            var r = UIKit.Button(row.transform, ">", () => s.Step(1), UIKit.Navy3, Color.white, 28); UIKit.Size(r, 52, 52);
            return s;
        }
        public void Step(int d) { index = (index + d + values.Length) % values.Length; label.text = values[index]; onChange?.Invoke(index); }
    }
}

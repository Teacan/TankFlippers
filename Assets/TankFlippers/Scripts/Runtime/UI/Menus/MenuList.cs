using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The main menu and the pause menu: plain words in a column and one slab of colour behind the chosen one. It glides
    /// to wherever the pointer (or the arrow keys) goes; no boxes, no icons.</summary>
    public class MenuList : MonoBehaviour
    {
        class Row
        {
            public RectTransform rt;
            public TextMeshProUGUI text;
            public CanvasGroup cg;
            public Action act;
            public float width, on;
        }

        readonly List<Row> rows = new List<Row>();
        Slab slab;
        int at;
        float rowH, y, w, t;
        bool placed;
        const float Pad = 26;

        public static MenuList Make(Transform parent, string[] labels, Action[] acts, float width, float rowH, float size, bool slideIn)
        {
            var root = UIKit.Node(parent, "MenuList");
            var m = root.gameObject.AddComponent<MenuList>();
            m.rowH = rowH;
            m.t = slideIn ? 0 : 9;
            root.sizeDelta = new Vector2(width, rowH * labels.Length);
            m.slab = UIKit.Node(root, "Slab").gameObject.AddComponent<Slab>();
            m.slab.color = Skin.H("35d6c9");
            m.slab.raycastTarget = false;
            for (int i = 0; i < labels.Length; i++)
            {
                int n = i;
                var r = new Row { rt = UIKit.Node(root, labels[i]), act = acts[i] };
                m.rows.Add(r);
                r.rt.At(0, 1, new Vector2(0, -i * rowH), new Vector2(width, rowH));
                r.cg = r.rt.gameObject.AddComponent<CanvasGroup>();
                var hit = r.rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                if (i > 0)
                {
                    var line = Skin.Img(r.rt, null, new Color(0.8f, 0.95f, 1f, 0.13f), "Line");
                    line.rectTransform.At(0, 1, new Vector2(Pad, 1), new Vector2(width - Pad * 2, 2));
                }
                r.text = UIKit.Text(r.rt, labels[i], size, Color.white, UIKit.Title, TextAlignmentOptions.MidlineLeft, "Label");
                r.text.characterSpacing = 3;
                r.text.textWrappingMode = TextWrappingModes.NoWrap;
                r.text.rectTransform.Fill(Pad, 0, 0, 0);
                r.width = r.text.GetPreferredValues(labels[i], 4000, 0).x;
                var b = r.rt.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => m.Do(n));
                r.rt.gameObject.AddComponent<Pointer>().enter = () => m.Choose(n);
            }
            m.Step(0);
            return m;
        }

        /// <summary>Tests: does a pointer over each entry really hit it, move the slab there, and would a click press its button?</summary>
        public static string Probe()
        {
            var m = FindAnyObjectByType<MenuList>();
            if (m == null) return "no list  MENU FAIL";
            var cv = m.GetComponentInParent<Canvas>().rootCanvas;
            var hits = new List<RaycastResult>();
            var sb = new System.Text.StringBuilder();
            bool ok = true;
            for (int i = m.rows.Count - 1; i >= 0; i--)
            {
                var r = m.rows[i].rt;
                var e = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                e.position = RectTransformUtility.WorldToScreenPoint(cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera,
                    r.TransformPoint(r.rect.center));
                hits.Clear();
                cv.GetComponent<GraphicRaycaster>().Raycast(e, hits);
                hits.Sort((a, b) => b.depth.CompareTo(a.depth));
                var top = hits.Count > 0 ? hits[0].gameObject : null;
                bool on = top != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) == r.gameObject;
                if (on) ExecuteEvents.ExecuteHierarchy(top, e, ExecuteEvents.pointerEnterHandler);
                on &= m.at == i;
                ok &= on;
                sb.Append(m.rows[i].text.text).Append(on ? " ok, " : " MISSED (" + (top != null ? top.name : "nothing") + "), ");
            }
            return sb + (ok ? " MENU OK" : " MENU FAIL");
        }

        void Choose(int i)
        {
            if (i == at) return;
            at = i;
            Sfx.Play(SfxId.Hover, 0.22f);
        }

        void Do(int i)
        {
            at = i;
            Sfx.Play(SfxId.Click, 0.5f);
            rows[i].act?.Invoke();
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && !Boot.HasArg("test"))
            {
                if (k.downArrowKey.wasPressedThisFrame) Choose((at + 1) % rows.Count);
                else if (k.upArrowKey.wasPressedThisFrame) Choose((at + rows.Count - 1) % rows.Count);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { Do(at); return; }
            }
            Step(Mathf.Min(0.05f, Time.unscaledDeltaTime));
        }

        void Step(float dt)
        {
            t += dt;
            float f = placed ? 1 - Mathf.Exp(-20 * dt) : 1;
            placed = true;
            y = Mathf.Lerp(y, -at * rowH, f);
            w = Mathf.Lerp(w, rows[at].width + Pad * 2 + 44, f);
            float grow = Ease(Mathf.Clamp01((t - 0.12f) / 0.3f));
            slab.rectTransform.At(0, 1, new Vector2(0, y - 5), new Vector2(Mathf.Max(1, w * grow), rowH - 10));
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                r.on = Mathf.Lerp(r.on, i == at ? 1 : 0, f);
                float s = Ease(Mathf.Clamp01((t - i * 0.045f) / 0.32f));
                r.text.color = Color.Lerp(new Color(0.93f, 0.98f, 1f, 0.86f), Skin.H("071427"), r.on * grow);
                r.text.rectTransform.offsetMin = new Vector2(Pad + 12 * r.on - (1 - s) * 50, 0);
                r.cg.alpha = s;
            }
        }

        static float Ease(float k) => 1 - (1 - k) * (1 - k) * (1 - k);

        class Pointer : MonoBehaviour, IPointerEnterHandler
        {
            public Action enter;
            public void OnPointerEnter(PointerEventData e) => enter?.Invoke();
        }

        /// <summary>A flat bar with a slanted end and soft edges.</summary>
        class Slab : MaskableGraphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = GetPixelAdjustedRect();
                float skew = Mathf.Min(r.height * 0.32f, r.width * 0.5f);
                const float f = 1.2f;
                Color32 c = color, o = c;
                o.a = 0;
                Vector2 bl = new Vector2(r.xMin, r.yMin), tl = new Vector2(r.xMin, r.yMax), tr = new Vector2(r.xMax, r.yMax),
                    br = new Vector2(r.xMax - skew, r.yMin);
                foreach (var p in new[] { bl, tl, tr, br }) vh.AddVert(p, c, Vector2.zero);
                foreach (var p in new[] { bl + new Vector2(-f, -f), tl + new Vector2(-f, f), tr + new Vector2(f * 1.4f, f),
                    br + new Vector2(f * 0.8f, -f) })
                    vh.AddVert(p, o, Vector2.zero);
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    vh.AddTriangle(i, i + 4, j + 4);
                    vh.AddTriangle(i, j + 4, j);
                }
            }
        }
    }
}

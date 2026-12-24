using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The tools at the bottom.</summary>
    public partial class HUD
    {
        // ================================================================== hotbar
        class Slot
        {
            public ToolId id;
            public RectTransform rt, cap;
            public Image bg;
            public RawImage ic;
            public float sel, x;
        }

        RectTransform tray, nameTag, hintTag;
        CanvasGroup nameCg, hintCg;
        readonly List<Slot> slots = new List<Slot>();
        string hotbarKey = "";
        TextMeshProUGUI toolName;
        KeyText toolHint;
        float toolNameT, toolHintT, nameX;
        ToolId lastTool = (ToolId)255;
        bool hintPad;
        LiquidBar grime;
        RectTransform grimeBadge;

        void BuildHotbar()
        {
            hintTag = Skin.Glass(game, 18, "ToolHint", 0.7f, null, null, false);
            hintTag.At(0.5f, 0, new Vector2(0, 178), new Vector2(400, 40));
            hintCg = hintTag.gameObject.AddComponent<CanvasGroup>();
            hintCg.alpha = 0;
            hintCg.blocksRaycasts = false;
            // how-to line for the selected tool: sits above its name for a few seconds, never over the view
            toolHint = KeyText.Make(hintTag, 19, new Color(0.93f, 0.97f, 1f), UIKit.Body, TextAlignmentOptions.Center, "Text");
            toolHint.Rt.Fill(16, 6, 16, 6);
            tray = Skin.Glass(game, 26, "Hotbar", 0.8f);
            tray.At(0.5f, 0, new Vector2(0, 14), new Vector2(400, 92));
            nameTag = Skin.Glass(game, 17, "ToolName", 0.86f);
            nameTag.At(0.5f, 0, new Vector2(0, 128), new Vector2(120, 38));
            nameTag.pivot = new Vector2(0.5f, 0);
            nameCg = nameTag.gameObject.AddComponent<CanvasGroup>();
            nameCg.alpha = 0;
            nameCg.blocksRaycasts = false;
            toolName = UIKit.Text(nameTag, "", 24, Color.white, UIKit.Title, TextAlignmentOptions.Center, "T");
            toolName.rectTransform.Fill(0, 0, 0, 0);
            toolName.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void UpdateHotbar(PlayerTools pt, float dt)
        {
            var avail = pt.Available();
            // a window or the phone is open: the tools sink below the edge
            bool away = UIState.CursorFree && !UIState.ChatOpen;
            trayOut = Mathf.Lerp(trayOut, away ? 1 : 0, 1 - Mathf.Exp(-12 * dt));
            tray.anchoredPosition = new Vector2(0, 14 - 150 * trayOut);
            string key = string.Join(",", avail) + "|" + Meta.I.upgrades.Count;
            if (key != hotbarKey)
            {
                hotbarKey = key;
                foreach (var s in slots) Destroy(s.rt.gameObject);
                grime = null;
                grimeBadge = null;
                slots.Clear();
                for (int i = 0; i < avail.Count; i++)
                {
                    var id = avail[i];
                    var s = new Slot { id = id, x = (i - (avail.Count - 1) * 0.5f) * 82f };
                    slots.Add(s);
                    s.bg = UIKit.Panel(tray, Skin.H("24356b"), 16, "Slot");
                    s.bg.raycastTarget = false;
                    Skin.Candy(s.bg, 16);
                    s.rt = s.bg.rectTransform;
                    s.rt.At(0.5f, 0.5f, new Vector2(s.x, 0), new Vector2(74, 74));
                    // the tool itself, rendered from its model, with a soft drop shadow under it
                    var tex = Icons.Tool(id, Meta.I.ToolTier(id));
                    var sh = UIKit.Node(s.rt, "Shadow").gameObject.AddComponent<RawImage>();
                    sh.texture = tex;
                    sh.color = new Color(0, 0, 0.05f, 0.38f);
                    sh.raycastTarget = false;
                    sh.rectTransform.Fill(8, 4, 2, 8);
                    s.ic = UIKit.Node(s.rt, "Icon").gameObject.AddComponent<RawImage>();
                    s.ic.texture = tex;
                    s.ic.raycastTarget = false;
                    s.ic.rectTransform.Fill(5, 7, 5, 5);
                    var cap = Skin.Img(s.rt, Skin.KeyCapSprite, Color.white, "Key", Image.Type.Sliced);
                    cap.pixelsPerUnitMultiplier = 1.25f;
                    s.cap = cap.rectTransform;
                    s.cap.At(0, 1, new Vector2(-4, 5), new Vector2(23, 23));
                    var num = UIKit.Text(cap.transform, ((i + 1) % 10).ToString(), 14, UIKit.Ink, UIKit.Bold, TextAlignmentOptions.Center,
                        "Num");
                    num.rectTransform.Fill(0, 2, 0, 0);
                    int tier = Meta.I.ToolTier(id);
                    for (int k = 0; k < tier - 1 && id != ToolId.Sponge; k++)
                    {
                        float x = (k - (tier - 2) * 0.5f) * 14f;
                        Mid(Skin.Img(s.rt, IconPainter.Glyph("perks"), Skin.Edge, "StarInk"), 19).rectTransform.At(0.5f, 0,
                            new Vector2(x, -4), new Vector2(19, 19)).pivot = new Vector2(0.5f, 0);
                        Mid(Skin.Img(s.rt, IconPainter.Glyph("perks"), UIKit.Sun, "Star"), 14).rectTransform.At(0.5f, 0,
                            new Vector2(x, -1.5f), new Vector2(14, 14)).pivot = new Vector2(0.5f, 0);
                    }
                    if (id == ToolId.Sponge)
                    {
                        // how grimy the sponge is: a little tube along the bottom of its slot, and [R] when it needs wringing out
                        grime = LiquidBar.Make(s.rt, 58, 11, Skin.H("8a6a30"), "Grime");
                        grime.Rt.anchorMin = grime.Rt.anchorMax = new Vector2(0.5f, 0);
                        grime.Rt.pivot = new Vector2(0.5f, 0);
                        grime.Rt.anchoredPosition = new Vector2(0, 5);
                        var gb = Skin.Img(s.rt, Skin.KeyCapSprite, UIKit.Sun, "Wring", Image.Type.Sliced);
                        grimeBadge = gb.rectTransform;
                        grimeBadge.At(1, 1, new Vector2(-6, -4), new Vector2(28, 28));
                        grimeBadge.pivot = new Vector2(0.5f, 0.5f);
                        var gt = UIKit.Text(grimeBadge, "R", 17, UIKit.Ink, UIKit.Bold, TextAlignmentOptions.Center, "Key");
                        gt.rectTransform.Fill(0, 3, 0, 0);
                    }
                }
                tray.sizeDelta = new Vector2(avail.Count * 82f + 14, 92);
            }
            foreach (var s in slots)
            {
                bool on = s.id == pt.tool;
                s.sel = Mathf.Lerp(s.sel, on ? 1 : 0, 1 - Mathf.Exp(-16 * dt));
                float k = s.sel;
                s.bg.color = Color.Lerp(Skin.H("24356b"), UIKit.Aqua, k);
                s.rt.anchoredPosition = new Vector2(s.x, 13f * k);
                s.rt.localScale = Vector3.one * (1 + 0.2f * k);
                s.ic.color = Color.Lerp(new Color(0.84f, 0.88f, 0.96f, 0.92f), Color.white, k);
                if (s.cap.gameObject.activeSelf == In.PadActive) s.cap.gameObject.SetActive(!In.PadActive);
                if (on && s.rt.GetSiblingIndex() != tray.childCount - 1) s.rt.SetAsLastSibling();
                if (on) nameX = Mathf.Lerp(nameX, s.x, nameCg.alpha < 0.05f ? 1 : 1 - Mathf.Exp(-16 * dt));
            }
            if (grime != null)
            {
                float g = PlayerTools.SpongeGrime;
                grime.Set(g, Color.Lerp(Skin.H("e8d070"), Skin.H("6b4c26"), g));
                bool nag = g >= 0.5f;
                if (grimeBadge.gameObject.activeSelf != nag) grimeBadge.gameObject.SetActive(nag);
                if (nag) grimeBadge.localScale =
                    Vector3.one * (g >= 0.85f ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f);
            }
            if (pt.tool != lastTool)
            {
                lastTool = pt.tool;
                toolNameT = 2.2f;
                toolHintT = 6f;
                toolName.text = pt.tool == ToolId.Pickaxe && Meta.I.ToolTier(pt.tool) > 1 ? "Mini Drill"
                    : ItemDB.ToolNames[(int)pt.tool]
                        + (Meta.I.ToolTier(pt.tool) > 1 ? " <color=#ffd23f>Mk" + Meta.I.ToolTier(pt.tool) + "</color>"
                            : "");
                nameTag.sizeDelta = new Vector2(toolName.GetPreferredValues(toolName.text, 4000, 0).x + 34, 38);
                hintPad = !In.PadActive; // (forces the text below)
            }
            if (hintPad != In.PadActive)
            {
                // picking up the pad (or the mouse) renames the buttons in the hint, and shows it again
                if (toolHintT < 3f) toolHintT = 4f;
                hintPad = In.PadActive;
                toolHint.text = (int)pt.tool < ItemDB.ToolHints.Length ? In.Prompt(ItemDB.ToolHints[(int)pt.tool]) : "";
                var p = toolHint.Preferred(980);
                hintTag.sizeDelta = new Vector2(Mathf.Ceil(p.x) + 42, Mathf.Ceil(p.y) + 16);
            }
            toolNameT -= dt;
            nameCg.alpha = away || PlayerTools.LocalTiny ? 0f : Mathf.Clamp01(toolNameT * 2);
            nameTag.anchoredPosition = new Vector2(nameX, 128);
            // the hint fades early once the tool is in use (the crosshair prompts take over)
            toolHintT -= dt * (pt.Busy ? 4f : 1f);
            hintCg.alpha = away || pt.Inspecting || PlayerTools.LocalTiny || toolHint.text.Length == 0 ? 0f
                : Mathf.Clamp01(toolHintT * 1.5f);
        }
    }
}

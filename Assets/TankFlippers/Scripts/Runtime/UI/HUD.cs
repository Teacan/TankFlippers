using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    public enum ToastKind : byte { Info, Good, Bad, Warn, Money, Dex, Sneaky }

    /// <summary>In-game overlay: crosshair, prompts, hotbar, job checklist, toasts, chat, popups.</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        /// <summary>For tests: the how-to line above the hotbar.</summary>
        public static string ToolHintText => I != null && I.toolHint != null ? I.toolHint.text : "";
        public Canvas canvas;
        RectTransform root;
        // crosshair & prompts
        Image dot, ring, holdRing;
        TextMeshProUGUI prompt, prompt2, targetName, targetPct;
        Image pctBg, pctFill;
        // stats
        TextMeshProUGUI money, debt, day, level;
        Image xpFill;
        // job
        RectTransform jobPanel;
        TextMeshProUGUI jobTitle, jobTime;
        string fitFor, fitText;
        /// <summary>A job title on one line beside the clock: long ones get smaller instead of running into it.</summary>
        string FitTitle(string t)
        {
            if (t == fitFor) return fitText;
            float w = jobTitle.GetPreferredValues(t, 4000f, 4000f).x;
            fitFor = t;
            return fitText = w <= 338f ? t : "<size=" + Mathf.Max(18, Mathf.FloorToInt(28f * 338f / w)) + ">" + t + "</size>";
        }
        readonly List<(Task t, TextMeshProUGUI label, Image fill, Image check)> taskRows = new List<(Task, TextMeshProUGUI, Image, Image)>();
        int jobKey = -999;
        // hotbar
        RectTransform hotbar;
        Image grimeFill; TextMeshProUGUI grimeR; RectTransform grimeBadge;
        readonly List<(ToolId id, Image bg, RawImage ic)> slots = new List<(ToolId, Image, RawImage)>();
        string hotbarKey = "";
        TextMeshProUGUI toolName, toolHint; float toolNameT, toolHintT; ToolId lastTool = (ToolId)255; bool hintPad;
        // toasts
        RectTransform toastRoot;
        readonly List<(RectTransform rt, CanvasGroup cg, float t)> toasts = new List<(RectTransform, CanvasGroup, float)>();
        static readonly List<(string, ToastKind)> pendingToasts = new List<(string, ToastKind)>();
        // chat
        RectTransform chatLog; TMP_InputField chatInput;
        readonly List<(TextMeshProUGUI t, float time)> chatLines = new List<(TextMeshProUGUI, float)>();
        // popup
        RectTransform popup; TextMeshProUGUI popTitle, popBody;
        readonly Queue<(string, string)> popQueue = new Queue<(string, string)>();
        // misc
        Image fade; float fadeT;
        TextMeshProUGUI fadeText; float fadeUpUntil;
        TextMeshProUGUI fps, phoneHint, shopHint; float fpsAcc; int fpsN;
        TextMeshProUGUI putBack; float jobBaseH = 96;
        float inspShift, inspShiftShown;
        TextMeshProUGUI netInfo;
        Image vignette;
        float cleanPulse;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("HUD");
            DontDestroyOnLoad(go);
            I = go.AddComponent<HUD>();
            I.Build();
        }

        public static void Destroy_()
        {
            if (I != null) Destroy(I.canvas.gameObject);
            if (I != null) Destroy(I.gameObject);
            I = null;
        }

        void OnDestroy() { if (canvas) Destroy(canvas.gameObject); }

        // ================================================================== build
        void Build()
        {
            canvas = UIKit.MakeCanvas("HUDCanvas", 10);
            root = (RectTransform)canvas.transform;
            // vignette (tinted when hurt/caught)
            vignette = UIKit.Node(root, "Vignette").gameObject.AddComponent<Image>();
            vignette.sprite = Tex.FromTex(Tex.Vignette); vignette.rectTransform.Fill(); vignette.color = new Color(0, 0, 0, 0.35f); vignette.raycastTarget = false;

            // crosshair
            dot = UIKit.Node(root, "Dot").gameObject.AddComponent<Image>();
            dot.sprite = Tex.CircleSprite; dot.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(8, 8)); dot.raycastTarget = false;
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ring = UIKit.Node(root, "Ring").gameObject.AddComponent<Image>();
            ring.sprite = Tex.RoundRect(32, 3); ring.type = Image.Type.Simple; ring.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(34, 34)); ring.rectTransform.pivot = new Vector2(0.5f, 0.5f); ring.raycastTarget = false;
            holdRing = UIKit.Node(root, "Hold").gameObject.AddComponent<Image>();
            holdRing.sprite = Tex.RoundRect(32, 6); holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = 2;
            holdRing.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(52, 52)); holdRing.rectTransform.pivot = new Vector2(0.5f, 0.5f); holdRing.color = UIKit.Sun; holdRing.raycastTarget = false;

            targetName = UIKit.Text(root, "", 30, Color.white, UIKit.Title, TextAlignmentOptions.Bottom, "TargetName");
            targetName.rectTransform.At(0.5f, 0.5f, new Vector2(0, 46), new Vector2(900, 50)); targetName.rectTransform.pivot = new Vector2(0.5f, 0);
            targetName.outlineWidth = 0.25f; targetName.outlineColor = new Color32(11, 15, 31, 255);
            pctBg = UIKit.Panel(root, new Color(0, 0, 0, 0.55f), 8, "PctBg");
            pctBg.rectTransform.At(0.5f, 0.5f, new Vector2(0, 30), new Vector2(220, 16)); pctBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pctFill = UIKit.Panel(pctBg.transform, UIKit.Aqua, 8, "Fill");
            pctFill.rectTransform.anchorMin = new Vector2(0, 0); pctFill.rectTransform.anchorMax = new Vector2(0.5f, 1); pctFill.rectTransform.offsetMin = new Vector2(2, 2); pctFill.rectTransform.offsetMax = new Vector2(-2, -2);
            targetPct = UIKit.Text(root, "", 26, Color.white, UIKit.Title, TextAlignmentOptions.Left, "Pct");
            targetPct.rectTransform.At(0.5f, 0.5f, new Vector2(122, 30), new Vector2(120, 34)); targetPct.rectTransform.pivot = new Vector2(0, 0.5f);
            targetPct.outlineWidth = 0.25f; targetPct.outlineColor = new Color32(11, 15, 31, 255);

            prompt = UIKit.Text(root, "", 28, Color.white, UIKit.Bold, TextAlignmentOptions.Top, "Prompt");
            prompt.rectTransform.At(0.5f, 0.5f, new Vector2(0, -40), new Vector2(1000, 44)); prompt.rectTransform.pivot = new Vector2(0.5f, 1);
            prompt.outlineWidth = 0.28f; prompt.outlineColor = new Color32(11, 15, 31, 255);
            prompt2 = UIKit.Text(root, "", 22, new Color(1, 1, 1, 0.85f), UIKit.Body, TextAlignmentOptions.Top, "Prompt2");
            prompt2.rectTransform.At(0.5f, 0.5f, new Vector2(0, -84), new Vector2(1100, 80)); prompt2.rectTransform.pivot = new Vector2(0.5f, 1);
            prompt2.outlineWidth = 0.28f; prompt2.outlineColor = new Color32(11, 15, 31, 255);

            // ---- stats panel (top-left)
            var stats = UIKit.Panel(root, new Color(0.08f, 0.1f, 0.2f, 0.82f), 20, "Stats");
            stats.rectTransform.At(0, 1, new Vector2(24, -24), new Vector2(360, 150));
            UIKit.Outline(stats, new Color(0, 0, 0, 0.5f), 3);
            money = UIKit.Text(stats.transform, "$0", 46, UIKit.Lime, UIKit.Title, TextAlignmentOptions.Left, "Money");
            money.rectTransform.At(0, 1, new Vector2(20, -10), new Vector2(330, 56)); money.outlineWidth = 0.2f; money.outlineColor = new Color32(11, 15, 31, 255);
            debt = UIKit.Text(stats.transform, "", 20, UIKit.Coral, UIKit.Bold, TextAlignmentOptions.Left, "Debt");
            debt.rectTransform.At(0, 1, new Vector2(22, -64), new Vector2(330, 28));
            day = UIKit.Text(stats.transform, "", 20, new Color(1, 1, 1, 0.8f), UIKit.Bold, TextAlignmentOptions.Right, "Day");
            day.rectTransform.At(1, 1, new Vector2(-18, -18), new Vector2(150, 28));
            level = UIKit.Text(stats.transform, "", 22, UIKit.Sun, UIKit.Title, TextAlignmentOptions.Left, "Level");
            level.rectTransform.At(0, 0, new Vector2(22, 34), new Vector2(200, 30));
            var xpBg = UIKit.Panel(stats.transform, new Color(0, 0, 0, 0.45f), 6, "XpBg");
            xpBg.rectTransform.At(0, 0, new Vector2(20, 16), new Vector2(320, 14));
            xpFill = UIKit.Panel(xpBg.transform, UIKit.Sun, 6, "XpFill");
            xpFill.rectTransform.anchorMin = Vector2.zero; xpFill.rectTransform.anchorMax = new Vector2(0.3f, 1); xpFill.rectTransform.offsetMin = new Vector2(2, 2); xpFill.rectTransform.offsetMax = new Vector2(-2, -2);
            phoneHint = UIKit.Text(root, "<b>[TAB]</b> Phone", 20, new Color(1, 1, 1, 0.75f), UIKit.Body, TextAlignmentOptions.Left, "PhoneHint");
            phoneHint.rectTransform.At(0, 1, new Vector2(30, -182), new Vector2(500, 30)); phoneHint.outlineWidth = 0.25f; phoneHint.outlineColor = new Color32(11, 15, 31, 255);

            // ---- job panel (top-right)
            var jp = UIKit.Panel(root, new Color(0.08f, 0.1f, 0.2f, 0.82f), 20, "Job");
            jobPanel = jp.rectTransform;
            jobPanel.At(1, 1, new Vector2(-24, -24), new Vector2(430, 120));
            UIKit.Outline(jp, new Color(0, 0, 0, 0.5f), 3);
            jobTitle = UIKit.Text(jobPanel, "", 28, Color.white, UIKit.Title, TextAlignmentOptions.TopLeft, "JobTitle");
            jobTitle.rectTransform.At(0, 1, new Vector2(20, -12), new Vector2(390, 70)); jobTitle.outlineWidth = 0.15f; jobTitle.outlineColor = new Color32(11, 15, 31, 255);
            jobTime = UIKit.Text(jobPanel, "", 20, new Color(1, 1, 1, 0.7f), UIKit.Bold, TextAlignmentOptions.TopRight, "JobTime");
            jobTime.rectTransform.At(1, 1, new Vector2(-18, -16), new Vector2(120, 30));
            shopHint = UIKit.Text(root, "", 21, new Color(1, 1, 1, 0.85f), UIKit.Body, TextAlignmentOptions.TopRight, "ShopHint");
            shopHint.rectTransform.At(1, 1, new Vector2(-30, -160), new Vector2(520, 200)); shopHint.outlineWidth = 0.25f; shopHint.outlineColor = new Color32(11, 15, 31, 255);

            // ---- underwater tint (a shrunk diver inside a tank)
            uwTint = UIKit.Panel(root, new Color(0.1f, 0.55f, 0.62f, 0f), 0, "Underwater");
            uwTint.rectTransform.Fill(0, 0, 0, 0); uwTint.raycastTarget = false; uwTint.transform.SetAsFirstSibling();

            // ---- hotbar
            hotbar = UIKit.Node(root, "Hotbar");
            hotbar.At(0.5f, 0, new Vector2(0, 22), new Vector2(900, 92));
            var hl = hotbar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10; hl.childAlignment = TextAnchor.LowerCenter; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false;
            toolName = UIKit.Text(root, "", 30, Color.white, UIKit.Title, TextAlignmentOptions.Bottom, "ToolName");
            toolName.rectTransform.At(0.5f, 0, new Vector2(0, 124), new Vector2(700, 44)); toolName.outlineWidth = 0.25f; toolName.outlineColor = new Color32(11, 15, 31, 255);
            // how-to line for the selected tool: sits above its name for a few seconds, never over the view
            toolHint = UIKit.Text(root, "", 21, new Color(1, 1, 1, 0.9f), UIKit.Body, TextAlignmentOptions.Bottom, "ToolHint");
            toolHint.rectTransform.At(0.5f, 0, new Vector2(0, 170), new Vector2(1100, 56)); toolHint.outlineWidth = 0.28f; toolHint.outlineColor = new Color32(11, 15, 31, 255);
            toolHint.textWrappingMode = TextWrappingModes.Normal;

            BuildTankCard();

            // ---- toasts (right side)
            toastRoot = UIKit.Node(root, "Toasts");
            toastRoot.At(1, 0.5f, new Vector2(-24, 120), new Vector2(520, 600)); toastRoot.pivot = new Vector2(1, 1);

            // ---- chat (bottom-left)
            chatLog = UIKit.Node(root, "Chat");
            chatLog.At(0, 0, new Vector2(24, 140), new Vector2(620, 300));
            var vl = chatLog.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.LowerLeft; vl.spacing = 4; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            chatInput = UIKit.Input(root, "Say something... (Enter to send, Esc to cancel)", 24, 120);
            ((RectTransform)chatInput.transform).At(0, 0, new Vector2(24, 92), new Vector2(620, 44));
            chatInput.gameObject.SetActive(false);
            chatInput.onSubmit.AddListener(SendChat);

            // ---- fps / net
            fps = UIKit.Text(root, "", 18, new Color(1, 1, 1, 0.6f), UIKit.Body, TextAlignmentOptions.BottomRight, "Fps");
            fps.rectTransform.At(1, 0, new Vector2(-12, 8), new Vector2(300, 26));
            netInfo = UIKit.Text(root, "", 18, new Color(1, 1, 1, 0.6f), UIKit.Body, TextAlignmentOptions.BottomLeft, "Net");
            netInfo.rectTransform.At(0, 0, new Vector2(14, 8), new Vector2(600, 26));

            BuildPopup();

            fade = UIKit.Node(root, "Fade").gameObject.AddComponent<Image>();
            fade.rectTransform.Fill(); fade.color = new Color(0.05f, 0.07f, 0.15f, 1); fade.raycastTarget = false;
            fadeText = UIKit.Text(fade.transform, "", 34, new Color(1, 1, 1, 0.9f), UIKit.Title, TextAlignmentOptions.Center, "FadeText");
            fadeText.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(1400, 80));
            fadeT = 1;
            World.OnLocationLoaded += OnLoc;
            Meta.OnChanged += () =>
            {
                jobKey = -999;
                // level up: point the crew at the new perk point
                int lvl = Meta.I.Level;
                if (seenLevel > 0 && lvl > seenLevel && Meta.I.PerkPoints > 0) Toast("LEVEL " + lvl + "! +1 perk point: open Perks on your phone [TAB].", ToastKind.Good);
                seenLevel = lvl;
            };
        }

        int seenLevel;
        void OnLoc() { fadeT = 1; fadeUpUntil = 0; cardShown = null; cardLinger = 0; }

        /// <summary>Darkens the screen before a drive-in swaps the location (the build then happens under the curtain
        /// instead of freezing the picture), with where you're heading in the middle.</summary>
        public static void TravelFade(string where)
        {
            if (I == null) return;
            I.fadeUpUntil = Time.unscaledTime + 3f; // (safety: lifts by itself if the swap never comes)
            I.fadeText.text = string.IsNullOrEmpty(where) ? "" : "Driving to " + where + "…";
        }

        // ------------------------------------------------------------------ tank card (bottom-right)
        // A small card with the stats of the tank you're looking at: water, glass, gravel, fish. It lingers a moment after
        // you look away so it doesn't flicker while you work.
        Image uwTint;
        RectTransform card; CanvasGroup cardCg; Image cardBand; TextMeshProUGUI cardTitle, cardSize, cardFoot, cardPlants;
        readonly (Image fill, TextMeshProUGUI label, TextMeshProUGUI value, RectTransform row)[] cardRows = new (Image, TextMeshProUGUI, TextMeshProUGUI, RectTransform)[4];
        TankRt cardShown; float cardLinger, cardIn;

        void BuildTankCard()
        {
            var p = UIKit.Panel(root, new Color(0.08f, 0.1f, 0.2f, 0.88f), 22, "TankCard");
            card = p.rectTransform;
            card.At(1, 0, new Vector2(-24, 40), new Vector2(330, 196)); card.pivot = new Vector2(1, 0);
            UIKit.Outline(p, new Color(0, 0, 0, 0.5f), 3);
            cardCg = p.gameObject.AddComponent<CanvasGroup>(); cardCg.alpha = 0; cardCg.blocksRaycasts = false; cardCg.interactable = false;
            cardBand = UIKit.Panel(card, UIKit.Aqua, 22, "Band");
            cardBand.rectTransform.anchorMin = new Vector2(0, 1); cardBand.rectTransform.anchorMax = new Vector2(1, 1);
            cardBand.rectTransform.pivot = new Vector2(0.5f, 1); cardBand.rectTransform.offsetMin = new Vector2(0, -44); cardBand.rectTransform.offsetMax = Vector2.zero;
            cardTitle = UIKit.Text(cardBand.transform, "", 24, UIKit.Ink, UIKit.Title, TextAlignmentOptions.Left, "Title");
            cardTitle.rectTransform.Fill(18, 0, 150, 2);
            cardTitle.enableAutoSizing = true; cardTitle.fontSizeMax = 24; cardTitle.fontSizeMin = 15;
            cardSize = UIKit.Text(cardBand.transform, "", 18, new Color(0.04f, 0.06f, 0.12f, 0.75f), UIKit.Bold, TextAlignmentOptions.Right, "Size");
            cardSize.rectTransform.Fill(0, 0, 16, 2);
            cardTitle.textWrappingMode = TextWrappingModes.NoWrap; cardSize.textWrappingMode = TextWrappingModes.NoWrap;
            for (int i = 0; i < 4; i++)
            {
                var row = UIKit.Node(card, "Row" + i);
                row.At(0, 1, new Vector2(16, -56 - i * 34), new Vector2(298, 28)); row.pivot = new Vector2(0, 1);
                var lab = UIKit.Text(row, "", 19, new Color(1, 1, 1, 0.9f), UIKit.Bold, TextAlignmentOptions.Left, "Label");
                lab.rectTransform.At(0, 0.5f, Vector2.zero, new Vector2(80, 28)); lab.rectTransform.pivot = new Vector2(0, 0.5f);
                lab.textWrappingMode = TextWrappingModes.NoWrap;
                var bg = UIKit.Panel(row, new Color(0, 0, 0, 0.45f), 8, "Bar");
                bg.rectTransform.At(0, 0.5f, new Vector2(84, 0), new Vector2(148, 16)); bg.rectTransform.pivot = new Vector2(0, 0.5f);
                var fill = UIKit.Panel(bg.transform, UIKit.Aqua, 8, "Fill");
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.5f, 1); fill.rectTransform.offsetMin = new Vector2(2, 2); fill.rectTransform.offsetMax = new Vector2(-2, -2);
                var val = UIKit.Text(row, "", 18, Color.white, UIKit.Bold, TextAlignmentOptions.Right, "Value");
                val.rectTransform.At(1, 0.5f, Vector2.zero, new Vector2(62, 28)); val.rectTransform.pivot = new Vector2(1, 0.5f);
                val.textWrappingMode = TextWrappingModes.NoWrap;
                cardRows[i] = (fill, lab, val, row);
            }
            cardRows[3].row.gameObject.SetActive(false);
            cardFoot = UIKit.Text(card, "", 19, new Color(1, 1, 1, 0.85f), UIKit.Body, TextAlignmentOptions.Left, "Foot");
            cardFoot.rectTransform.At(0, 0, new Vector2(18, 9), new Vector2(300, 28)); cardFoot.rectTransform.pivot = new Vector2(0, 0);
            cardFoot.textWrappingMode = TextWrappingModes.NoWrap;
            cardPlants = UIKit.Text(card, "", 16, new Color(0.75f, 1f, 0.7f, 0.95f), UIKit.Bold, TextAlignmentOptions.Left, "Plants");
            cardPlants.rectTransform.At(0, 0, new Vector2(18, 36), new Vector2(300, 24)); cardPlants.rectTransform.pivot = new Vector2(0, 0);
            cardPlants.textWrappingMode = TextWrappingModes.NoWrap; cardPlants.overflowMode = TextOverflowModes.Ellipsis;
        }

        void UpdateTankCard(PlayerTools pt, float dt)
        {
            var t = pt != null && !UIState.CursorFree && pt.cardTank != null && pt.cardTank.v != null ? pt.cardTank : null;
            if (t != null) { cardShown = t; cardLinger = 1.4f; }
            else cardLinger -= dt;
            if (cardShown != null && (cardShown.v == null || World.I == null || !World.I.tanks.ContainsKey(cardShown.id))) { cardShown = null; cardLinger = 0; }
            bool show = cardShown != null && cardLinger > 0 && !(pt != null && pt.Inspecting);
            cardIn = Mathf.MoveTowards(cardIn, show ? 1 : 0, dt * (show ? 6f : 3.5f));
            cardCg.alpha = cardIn;
            float e = EaseOut(cardIn);
            card.anchoredPosition = new Vector2(-24 + (1 - e) * 60, 40);
            card.localScale = Vector3.one * (0.94f + 0.06f * e);
            if (cardShown == null || cardIn <= 0) return;
            var tk = cardShown; var v = tk.v; bool pond = v.spec.Pond;
            // header: kind, colour by water, volume
            cardTitle.text = v.title.Length > 0 ? v.title : tk.shop ? "Display tank" : pond ? "Pond" : "Tank";
            Color wc = tk.type == Water.Salt ? UIKit.Sky : tk.type == Water.Brackish ? Mats.Hex("c0a060") : UIKit.Aqua;
            cardBand.color = Color.Lerp(cardBand.color, wc, 1 - Mathf.Exp(-10 * dt));
            var sz = v.spec.size; int litres = Mathf.RoundToInt(sz.x * sz.y * sz.z * v.K * v.K * v.K * 1000f / 10f) * 10;
            string wt = tk.type == Water.Salt ? "Salt" : tk.type == Water.Brackish ? "Brackish" : "Fresh";
            cardTitle.rectTransform.offsetMax = new Vector2(v.title.Length > 0 ? -98 : -150, cardTitle.rectTransform.offsetMax.y);
            cardSize.text = (v.title.Length > 0 ? "" : wt + " · ") + (litres >= 1000 ? (litres >= 100000 ? (litres / 1000).ToString("N0") : (litres / 1000f).ToString("0.#")) + " m³" : litres + " L");
            // rows: water, glass / walls, gravel / bottom
            SetRow(0, "Water", tk.level, wc, tk.level < 0.02f ? "empty" : Mathf.RoundToInt(tk.level * 100) + "%");
            float glass = pond ? v.AvgGlassAbsClean(0) : (v.AvgGlassAbsClean(0) + v.AvgGlassAbsClean(1)) * 0.5f;
            SetRow(1, pond ? "Walls" : "Glass", glass, Color.Lerp(UIKit.Coral, UIKit.Lime, glass), Mathf.FloorToInt(glass * 100) + "%");
            float grav = v.gravel != null ? v.gravel.Clean01 : 1f;
            if (tk.gravelOut > 0.97f && !pond) SetRow(2, "Gravel", 0, UIKit.Coral, "none");
            else if (tk.gravelOut > 0.01f && !pond) SetRow(2, "Gravel", 1 - tk.gravelOut, UIKit.Sun, Mathf.RoundToInt((1 - tk.gravelOut) * 100) + "% bed");
            else SetRow(2, pond ? "Bottom" : "Gravel", grav, Color.Lerp(UIKit.Coral, UIKit.Lime, grav), Mathf.FloorToInt(grav * 100) + "%");
            // air: only while a pump is unplugged (or the air is still coming back)
            bool air = tk.airOut || tk.oxygen < 0.995f;
            if (cardRows[3].row.gameObject.activeSelf != air) cardRows[3].row.gameObject.SetActive(air);
            string plants = v.title.Length > 0 ? "" : Plants.Summary(Plants.In(World.I, tk.id)); // (the ocean park's plants are scenery)
            int sn = World.I.GrowthCount(tk.id, World.Snail), cr = World.I.GrowthCount(tk.id, World.Crust);
            string grow = sn + cr > 0 ? "<color=#ffb060>" + (sn > 0 ? sn + " snail" + (sn > 1 ? "s" : "") : "") + (sn > 0 && cr > 0 ? " · " : "") + (cr > 0 ? cr + " crust" : "") + "</color> <color=#ffffffa0>inside (" + (v.Giant ? "dive in!" : "shrink ray!") + ")</color>" : "";
            string pl = (plants.Length > 0 ? "<color=#8cff5a>✿</color> " + plants : "") + (plants.Length > 0 && grow.Length > 0 ? "\n" : "") + grow;
            if (cardPlants.text != pl) cardPlants.text = pl;
            int plLines = (plants.Length > 0 ? 1 : 0) + (grow.Length > 0 ? 1 : 0);
            cardPlants.rectTransform.sizeDelta = new Vector2(300, Mathf.Max(24, plLines * 24));
            float ch = 196 + (air ? 34 : 0) + plLines * 26;
            if (Mathf.Abs(card.sizeDelta.y - ch) > 0.5f) card.sizeDelta = new Vector2(330, ch);
            if (air)
            {
                bool urgent = tk.airOut && tk.oxygen < 0.35f;
                var ac = tk.oxygen <= 0 ? UIKit.Coral : Color.Lerp(UIKit.Coral, UIKit.Sky, Mathf.InverseLerp(0.1f, 0.7f, tk.oxygen));
                if (urgent) ac = Color.Lerp(ac, Color.white, 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
                string av = tk.oxygen <= 0 ? "none!" : tk.airOut && tk.airSecondsLeft >= 0 ? Mathf.CeilToInt(tk.airSecondsLeft) + " s" : Mathf.FloorToInt(tk.oxygen * 100) + "%";
                SetRow(3, "Air", tk.oxygen, ac, av);
            }
            // footer: fish, health, murk
            int n = 0, sick = 0, dead = 0;
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tk.id) { n++; if (f.a.state == FishState.Dead) dead++; else if (f.a.sick > 0.3f) sick++; }
            string foot = "<b>" + n + "</b> fish";
            if (dead > 0) foot += "  <color=#ff5a5f>" + dead + " dead</color>";
            if (sick > 0) foot += "  <color=#ffd23f>" + sick + " sick</color>";
            if (tk.murk > 0.15f) foot += "  <color=#c0b080>cloudy</color>";
            int strandedN = 0; foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tk.id && f.a.state != FishState.Dead && World.Stranded(tk, f.a.sp, true)) strandedN++;
            if (strandedN > 0) foot += "  <color=#ff5a5f>" + strandedN + " stranded!</color>";
            else if (tk.airOut && tk.oxygen > 0) foot += "  <color=#5ab4ff>pump unplugged</color>";
            if (n == 0 && dead == 0) foot = "<color=#ffffff99>no fish</color>" + (tk.murk > 0.15f ? "  <color=#c0b080>cloudy</color>" : "");
            cardFoot.text = foot;
        }

        void SetRow(int i, string label, float v01, Color c, string value)
        {
            var r = cardRows[i];
            r.label.text = label;
            float want = Mathf.Lerp(0.06f, 1f, Mathf.Clamp01(v01));
            var am = r.fill.rectTransform.anchorMax;
            r.fill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(am.x, want, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime)), 1);
            r.fill.color = c;
            r.value.text = value;
        }

        void BuildPopup()
        {
            var dim = UIKit.Node(root, "Popup");
            dim.Fill();
            var dimImg = dim.gameObject.AddComponent<Image>(); dimImg.color = new Color(0, 0, 0.05f, 0.55f);
            popup = dim;
            var card = UIKit.Panel(dim, UIKit.Cream, 28, "Card");
            card.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(820, 560)); card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Outline(card, UIKit.Ink, 6);
            var band = UIKit.Panel(card.transform, UIKit.Aqua, 28, "Band");
            band.rectTransform.anchorMin = new Vector2(0, 1); band.rectTransform.anchorMax = new Vector2(1, 1); band.rectTransform.pivot = new Vector2(0.5f, 1);
            band.rectTransform.sizeDelta = new Vector2(0, 96); band.rectTransform.anchoredPosition = Vector2.zero;
            popTitle = UIKit.Heading(band.transform, "", 46, Color.white, TextAlignmentOptions.Center);
            popTitle.rectTransform.Fill(20, 6, 20, 6);
            popTitle.textWrappingMode = TextWrappingModes.NoWrap; popTitle.enableAutoSizing = true; popTitle.fontSizeMin = 24; popTitle.fontSizeMax = 46;
            popBody = UIKit.Text(card.transform, "", 26, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft, "Body");
            popBody.rectTransform.Fill(44, 110, 44, 120);
            popBody.enableAutoSizing = true; popBody.fontSizeMin = 16; popBody.fontSizeMax = 26;
            var ok = UIKit.Button(card.transform, "OK!", ClosePopup, UIKit.Coral, Color.white, 34);
            ((RectTransform)ok.transform).At(0.5f, 0, new Vector2(0, 26), new Vector2(260, 70)); ((RectTransform)ok.transform).pivot = new Vector2(0.5f, 0);
            popup.gameObject.SetActive(false);
        }

        // ================================================================== static API
        public static void Toast(string text, ToastKind kind)
        {
            text = In.Prompt(text); // (names pad buttons while the pad is in use)
            if (I == null) { pendingToasts.Add((text, kind)); return; }
            I.AddToast(text, kind);
        }

        /// <summary>Every popup title so far, '|'-separated (for the automated tests).</summary>
        public static string PopupLog = "";
        public static void Popup(string title, string body)
        {
            PopupLog += "|" + title;
            if (I == null) return;
            I.popQueue.Enqueue((title, body));
            if (!I.popup.gameObject.activeSelf) I.NextPopup();
        }

        public static void Chat(string who, string txt, int ch)
        {
            if (I == null) return;
            var col = UIKit.Hex(CharArt.PlayerColors[Mathf.Clamp(ch, 0, 3)]);
            I.AddChat("<color=#" + col + "><b>" + who + ":</b></color> " + txt);
            Sfx.Play(SfxId.Notify, 0.25f, 1.3f);
        }

        public static void CloseAllPopups()
        {
            if (I == null) return;
            I.popQueue.Clear();
            I.NextPopup();
        }

        public static void SysMsg(string txt) { if (I != null) I.AddChat("<color=#ffd23f><i>" + txt + "</i></color>"); }

        public static void OpenChat()
        {
            if (I == null || UIState.ChatOpen) return;
            UIState.ChatOpen = true; UIState.ApplyCursor();
            I.chatInput.gameObject.SetActive(true);
            I.chatInput.text = "";
            I.chatInput.ActivateInputField();
            I.chatInput.Select();
            I.chatOpenFrame = Time.frameCount;
        }
        int chatOpenFrame;

        // ================================================================== toast / chat / popup impl
        string lastToast; float lastToastT;
        void AddToast(string text, ToastKind kind)
        {
            // the same message again within a few seconds just refreshes the existing toast
            if (text == lastToast && Time.unscaledTime - lastToastT < 4f && toasts.Count > 0)
            {
                lastToastT = Time.unscaledTime;
                var top = toasts[0]; top.Item3 = 0; toasts[0] = top;
                return;
            }
            lastToast = text; lastToastT = Time.unscaledTime;
            Color bg; string icon;
            switch (kind)
            {
                case ToastKind.Good: bg = Mats.Hex("1fa86a"); icon = "★"; break;
                case ToastKind.Bad: bg = Mats.Hex("d8364a"); icon = "✖"; break;
                case ToastKind.Warn: bg = Mats.Hex("e08a1e"); icon = "!"; break;
                case ToastKind.Money: bg = Mats.Hex("2a9d3a"); icon = "$"; break;
                case ToastKind.Dex: bg = Mats.Hex("7a3cff"); icon = "◆"; break;
                case ToastKind.Sneaky: bg = Mats.Hex("3a3a5a"); icon = "☻"; break;
                default: bg = Mats.Hex("2a5fc8"); icon = "i"; break;
            }
            var p = UIKit.Panel(toastRoot, bg, 16, "Toast");
            var rt = p.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1);
            UIKit.Outline(p, UIKit.Ink, 3);
            var ic = UIKit.Text(rt, icon, 34, Color.white, UIKit.Title, TextAlignmentOptions.Center, "Icon");
            ic.rectTransform.At(0, 0.5f, new Vector2(8, 0), new Vector2(46, 46)); ic.rectTransform.pivot = new Vector2(0, 0.5f);
            var t = UIKit.Text(rt, text, 22, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Msg");
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = new Vector2(60, 8); t.rectTransform.offsetMax = new Vector2(-14, -8);
            float h = Mathf.Max(56, t.GetPreferredValues(text, 430, 0).y + 20);
            rt.sizeDelta = new Vector2(500, h);
            var cg = p.gameObject.AddComponent<CanvasGroup>();
            toasts.Insert(0, (rt, cg, 0));
            while (toasts.Count > 6) { Destroy(toasts[toasts.Count - 1].rt.gameObject); toasts.RemoveAt(toasts.Count - 1); }
            if (kind == ToastKind.Money) Sfx.Play(SfxId.Cash, 0.5f);
            else if (kind == ToastKind.Bad) Sfx.Play(SfxId.Error, 0.5f);
            else if (kind == ToastKind.Dex) Sfx.Play(SfxId.LevelUp, 0.45f, 1.2f);
            else Sfx.Play(SfxId.Notify, 0.3f);
        }

        void AddChat(string rich)
        {
            var t = UIKit.Text(chatLog, rich, 22, Color.white, UIKit.Body, TextAlignmentOptions.BottomLeft, "Line");
            t.outlineWidth = 0.25f; t.outlineColor = new Color32(11, 15, 31, 255);
            chatLines.Add((t, Time.time));
            while (chatLines.Count > 8) { Destroy(chatLines[0].t.gameObject); chatLines.RemoveAt(0); }
        }

        void SendChat(string s)
        {
            s = s.Trim();
            if (s.Length > 0 && NetGame.I != null)
            {
                var w = new W(); w.B(Cmd.Chat).Str(s);
                NetGame.I.Cmd(w.ToArray());
            }
            CloseChat();
        }

        void CloseChat()
        {
            chatInput.DeactivateInputField();
            chatInput.gameObject.SetActive(false);
            UIState.ChatOpen = false; UIState.ApplyCursor();
        }

        void NextPopup()
        {
            if (popQueue.Count == 0) { popup.gameObject.SetActive(false); UIState.PopupOpen = false; UIState.ApplyCursor(); return; }
            var (t, b) = popQueue.Dequeue();
            popTitle.text = t; popBody.text = b;
            popup.gameObject.SetActive(true);
            popup.localScale = Vector3.one * 0.85f;
            UIState.PopupOpen = true; UIState.ApplyCursor();
            Sfx.Play(SfxId.Open, 0.5f);
        }

        void ClosePopup() { Sfx.Play(SfxId.Close, 0.4f); NextPopup(); }

        // ================================================================== update
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in pendingToasts) AddToast(p.Item1, p.Item2);
            pendingToasts.Clear();
            var world = World.I; var meta = Meta.I;
            bool inGame = world != null && world.root != null && NetPlayer.Local != null;
            // fade
            float fdt = Mathf.Min(dt, 0.05f); // (the frame after a location build is long: don't skip the fade-in)
            if (Time.unscaledTime < fadeUpUntil) fadeT = Mathf.Min(1.15f, fadeT + fdt * 2.6f);
            else if (fadeT > 0) { fadeT -= fdt * 1.3f; }
            fade.color = new Color(0.05f, 0.07f, 0.15f, Mathf.Clamp01(fadeT));
            fadeText.alpha = Mathf.Clamp01(fadeT * 2f - 1f);
            if (fadeT <= 0 && fadeText.text.Length > 0) fadeText.text = "";
            fade.gameObject.SetActive(fadeT > 0);
            if (popup.gameObject.activeSelf)
            {
                popup.localScale = Vector3.Lerp(popup.localScale, Vector3.one, 1 - Mathf.Exp(-14 * dt));
                if ((Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)) || In.PadBack) ClosePopup();
            }
            // chat
            if (UIState.ChatOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseChat();
            if (UIState.ChatOpen && !chatInput.isFocused && Time.frameCount > chatOpenFrame + 2) chatInput.ActivateInputField();
            for (int i = 0; i < chatLines.Count; i++)
            {
                float age = Time.time - chatLines[i].time;
                float a = UIState.ChatOpen ? 1 : Mathf.Clamp01(1 - (age - 10) / 2);
                chatLines[i].t.alpha = a;
            }
            // toasts layout
            float y = 0;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var tt = toasts[i];
                tt.t += dt;
                toasts[i] = tt;
                if (tt.t > 6) { Destroy(tt.rt.gameObject); toasts.RemoveAt(i); }
            }
            // the stack must end above the tank card: the oldest toasts make room
            if (card != null && cardIn > 0.01f)
            {
                float room = 540f + 120f - (40f + card.sizeDelta.y) - 12f, total = 0;
                for (int i = 0; i < toasts.Count; i++) total += toasts[i].rt.sizeDelta.y + 10;
                for (int i = 0; i < toasts.Count - 1 && total > room; i++)
                {
                    var tt = toasts[i];
                    if (tt.t < 5.5f) { tt.t = 5.5f; toasts[i] = tt; }
                    total -= tt.rt.sizeDelta.y + 10;
                }
            }
            for (int i = 0; i < toasts.Count; i++)
            {
                var tt = toasts[i];
                float slide = Mathf.Clamp01(tt.t * 5);
                var pos = new Vector2((1 - EaseOut(slide)) * 540, -y);
                tt.rt.anchoredPosition = Vector2.Lerp(tt.rt.anchoredPosition, pos, tt.t < 0.25f ? 1 : 1 - Mathf.Exp(-14 * dt));
                tt.cg.alpha = Mathf.Clamp01((6 - tt.t) * 2);
                y += tt.rt.sizeDelta.y + 10;
            }

            canvasGroupVisible(inGame);
            if (!inGame) return;

            // stats
            money.text = UIKit.Money(meta.money);
            debt.text = meta.debt > 0 ? "Debt to AquaCorp: " + UIKit.Money(meta.debt) : "<color=#8cff5a>DEBT FREE!</color>";
            day.text = "Day " + meta.day;
            level.text = "LVL " + meta.Level;
            xpFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.02f, 1, meta.LevelProgress), 1);
            int unread = meta.Unread;
            phoneHint.text = In.Prompt("<b>[TAB]</b> Phone") + (unread > 0 ? "  <color=#ff5a5f>● " + unread + " new</color>" : "");

            // job panel
            UpdateJob(world, meta);

            // crosshair, target info, prompts
            var pt = PlayerTools.I;
            bool free = UIState.CursorFree;
            dot.enabled = !free; ring.enabled = !free && pt != null && (pt.aimTank != null || pt.aimProp != null || pt.aimStation != null);
            // while an object is held up close, the name + bar move to the top and the prompts to the bottom
            inspShift = Mathf.MoveTowards(inspShift, pt != null && pt.Inspecting ? 1f : 0f, dt * 5f);
            if (Mathf.Abs(inspShift - inspShiftShown) > 0.001f)
            {
                inspShiftShown = inspShift;
                float s = inspShift * inspShift * (3 - 2 * inspShift);
                targetName.rectTransform.anchoredPosition = new Vector2(0, 46 + 330 * s);
                pctBg.rectTransform.anchoredPosition = new Vector2(0, 30 + 330 * s);
                targetPct.rectTransform.anchoredPosition = new Vector2(122, 30 + 330 * s);
                prompt.rectTransform.anchoredPosition = new Vector2(0, -40 - 260 * s);
                prompt2.rectTransform.anchoredPosition = new Vector2(0, -84 - 260 * s);
            }
            if (pt != null && !free)
            {
                prompt.text = In.Prompt(pt.prompt); prompt2.text = In.Prompt(pt.prompt2); targetName.text = pt.targetName;
                bool hasPct = pt.targetClean >= 0;
                pctBg.gameObject.SetActive(hasPct); targetPct.gameObject.SetActive(hasPct);
                if (hasPct)
                {
                    float c = pt.targetClean;
                    pctFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.04f, 1, c), 1);
                    pctFill.color = Color.Lerp(UIKit.Coral, UIKit.Aqua, c);
                    targetPct.text = Mathf.FloorToInt(c * 100) + "%";
                }
                holdRing.fillAmount = pt.holdProgress; holdRing.enabled = pt.holdProgress > 0.02f;
                dot.color = pt.Busy ? UIKit.Aqua : Color.white;
                float rs = pt.Busy ? 26 + Mathf.Sin(Time.time * 30) * 2 : 34;
                ring.rectTransform.sizeDelta = Vector2.Lerp(ring.rectTransform.sizeDelta, new Vector2(rs, rs), 1 - Mathf.Exp(-20 * dt));
            }
            else { prompt.text = prompt2.text = targetName.text = ""; pctBg.gameObject.SetActive(false); targetPct.gameObject.SetActive(false); holdRing.enabled = false; }

            // underwater: a soft teal wash, gently pulsing
            float uw = PlayerController.Underwater ? (Underwater.PassActive ? 0.04f : 0.2f) + 0.02f * Mathf.Sin(Time.time * 1.7f) : 0f; // the full-screen pass does the real work
            var uc = uwTint.color; uc.a = Mathf.Lerp(uc.a, uw, 1 - Mathf.Exp(-8f * dt)); uwTint.color = uc;
            if (uwTint.enabled != uc.a > 0.003f) uwTint.enabled = uc.a > 0.003f;

            // hotbar + tank card
            if (pt != null) UpdateHotbar(pt, dt);
            UpdateTankCard(pt, dt);

            // fps / net
            fpsAcc += dt; fpsN++;
            if (fpsAcc > 0.5f) { fps.text = Options.ShowFps ? Mathf.RoundToInt(fpsN / fpsAcc) + " FPS" : ""; fpsAcc = 0; fpsN = 0; }
            netInfo.text = NetBoot.IsSolo ? "" : (NetBoot.IsServer ? "HOST · " + NetPlayer.All.Count + "/4 players · " + NetHelp.AddressLine() : "CLIENT · " + NetPlayer.All.Count + " players · ping " + NetBoot.Rtt() + " ms");
            vignette.color = Color.Lerp(vignette.color, PlayerController.Underwater ? new Color(0.02f, 0.2f, 0.26f, 0.85f) : new Color(0, 0, 0, 0.35f), dt * 2);
        }

        bool lastVis = true;
        void canvasGroupVisible(bool v)
        {
            if (v == lastVis) return;
            lastVis = v;
            foreach (Transform c in root)
            {
                if (c == popup || c == fade.transform || c == toastRoot || c == chatLog || c == chatInput.transform) continue;
                c.gameObject.SetActive(v);
            }
        }

        public void Flash(Color c) { vignette.color = c; }

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

        void UpdateJob(World world, Meta meta)
        {
            var j = meta.job;
            bool atJob = j != null && world.locId != 0 && world.locId == j.loc;
            int key = atJob ? j.seed : world.locId == 0 ? -1 : -2;
            if (key != jobKey)
            {
                jobKey = key;
                foreach (var r in taskRows) Destroy(r.label.transform.parent.gameObject);
                taskRows.Clear();
                if (atJob)
                {
                    jobTitle.text = FitTitle(j.title) + "\n<size=20><color=#9fe8ff>" + j.client + " · " + (j.water == Water.Salt ? "Saltwater" : "Freshwater") + "</color></size>";
                    float yy = -96;
                    foreach (int t in Jobs.Order(j))
                    {
                        var row = UIKit.Node(jobPanel, "Task");
                        row.At(0, 1, new Vector2(18, yy), new Vector2(394, 34));
                        var check = UIKit.Panel(row, new Color(1, 1, 1, 0.15f), 6, "Check");
                        check.rectTransform.At(0, 0.5f, Vector2.zero, new Vector2(26, 26)); check.rectTransform.pivot = new Vector2(0, 0.5f);
                        var lab = UIKit.Text(row, Jobs.TaskName(t, j), 20, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "L");
                        lab.rectTransform.At(0, 0.5f, new Vector2(36, 4), new Vector2(300, 30)); lab.rectTransform.pivot = new Vector2(0, 0.5f);
                        lab.textWrappingMode = TextWrappingModes.NoWrap; lab.overflowMode = TextOverflowModes.Ellipsis;
                        var bar = UIKit.Panel(row, new Color(0, 0, 0, 0.4f), 3, "Bar");
                        bar.rectTransform.At(0, 0, new Vector2(36, 0), new Vector2(300, 5));
                        var fill = UIKit.Panel(bar.transform, UIKit.Aqua, 3, "F");
                        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;
                        var pct = UIKit.Text(row, "", 18, new Color(1, 1, 1, 0.8f), UIKit.Bold, TextAlignmentOptions.MidlineRight, "P");
                        pct.rectTransform.At(1, 0.5f, Vector2.zero, new Vector2(60, 30)); pct.rectTransform.pivot = new Vector2(1, 0.5f);
                        taskRows.Add(((Task)t, lab, fill, check));
                        yy -= 38;
                    }
                    jobBaseH = -yy + 16;
                    jobPanel.sizeDelta = new Vector2(430, jobBaseH);
                }
                else
                {
                    jobTitle.text = world.locId == 0 ? meta.shopName + "\n<size=20><color=#9fe8ff>Your shop</color></size>" : (world.info != null ? world.info.name : "");
                    jobBaseH = 96;
                    jobPanel.sizeDelta = new Vector2(430, 96);
                }
            }
            // the client's things that are still out: a warning row at the bottom of the job panel
            string outList = atJob ? world.jobOut : "";
            if (putBack == null)
            {
                putBack = UIKit.Text(jobPanel, "", 19, Color.white, UIKit.Bold, TextAlignmentOptions.TopLeft, "PutBack");
                putBack.rectTransform.At(0, 1, new Vector2(18, -96), new Vector2(394, 56));
                putBack.textWrappingMode = TextWrappingModes.Normal; putBack.overflowMode = TextOverflowModes.Ellipsis;
            }
            bool showOut = !string.IsNullOrEmpty(outList);
            putBack.gameObject.SetActive(showOut);
            if (showOut)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                putBack.text = "<color=#ffb040>Put back in the tank:</color> " + outList;
                putBack.color = new Color(1, 1, 1, pulse);
                putBack.rectTransform.anchoredPosition = new Vector2(18, -jobBaseH + 6);
                jobPanel.sizeDelta = new Vector2(430, jobBaseH + 54);
            }
            else if (jobPanel.sizeDelta.y != jobBaseH) jobPanel.sizeDelta = new Vector2(430, jobBaseH);
            // the hint hangs under the job panel, whatever its height
            shopHint.rectTransform.anchoredPosition = new Vector2(-30, -24 - jobPanel.sizeDelta.y - 16);
            if (atJob)
            {
                int done = 0; bool anyClean = false, sparkle = true;
                foreach (var r in taskRows)
                {
                    float p = meta.prog[(int)r.t];
                    bool cleanTask = Jobs.IsCleaning(r.t);
                    // cleaning bars fill to "done" at 80%; the rest of the bar is the polish toward the spotless bonus
                    r.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(p), 1);
                    bool ok = Jobs.Done(r.t, p), shiny = cleanTask && p >= Jobs.Spotless;
                    if (cleanTask) { anyClean = true; if (!shiny) sparkle = false; }
                    r.check.color = shiny ? new Color(0.5f, 0.95f, 1f) : ok ? UIKit.Lime : new Color(1, 1, 1, 0.15f);
                    r.label.color = shiny ? new Color(0.65f, 0.95f, 1f) : ok ? new Color(0.6f, 1f, 0.6f) : Color.white;
                    var pct = r.label.transform.parent.Find("P").GetComponent<TextMeshProUGUI>();
                    pct.text = shiny ? "★" : ok && cleanTask ? "✓" + Mathf.FloorToInt(p * 100) : ok ? "✓" : Mathf.FloorToInt(p * 100) + "%";
                    if (ok) done++;
                }
                int sec = Mathf.FloorToInt(meta.jobTime);
                jobTime.text = (sec / 60) + ":" + (sec % 60).ToString("00");
                string polish = anyClean ? (sparkle ? "\n<color=#7ff0ff>Spotless! Bonus pay and XP when you finish.</color>" : "\n<color=#9fdcff>Polish the cleaning to 97% for a spotless bonus.</color>") : "";
                shopHint.text = done == taskRows.Count ? (showOut ? "<color=#ffb040><b>Almost!</b></color> Put the client's things back,\nthen drive home with the van." : In.Prompt("<color=#8cff5a><b>All tasks done!</b></color> Drive home with the van (or [E] at the van) to finish.") + polish) : "";
            }
            else
            {
                jobTime.text = "";
                if (world.locId == 0)
                {
                    shopHint.text = meta.job != null ? "Job accepted: <b>" + meta.job.title + "</b>\n" + (Locations.InTownSite(meta.job.loc) ? "Drive the <color=#ffd23f>van</color> to <b>" + Locations.Address(meta.job.loc) + "</b> (follow the beacon)\nor quick travel: " + In.Prompt("[E]") + " at the van." : "Use the <color=#ffd23f>van</color> outside to get there.") : In.Prompt("Open your phone <b>[TAB]</b> to accept a job,\norder supplies or buy fish.");
                    if (meta.ended == 1) shopHint.text = "<color=#ffd23f>You saved the shop!</color> Keep playing as long as you like.";
                }
                else shopHint.text = "";
            }
        }

        void UpdateHotbar(PlayerTools pt, float dt)
        {
            var avail = pt.Available();
            string key = string.Join(",", avail) + "|" + Meta.I.upgrades.Count;
            if (key != hotbarKey)
            {
                hotbarKey = key;
                foreach (var s in slots) Destroy(s.bg.gameObject);
                grimeFill = null; grimeR = null; grimeBadge = null;
                slots.Clear();
                for (int i = 0; i < avail.Count; i++)
                {
                    var id = avail[i];
                    var bg = UIKit.Panel(hotbar, new Color(0.08f, 0.1f, 0.2f, 0.85f), 16, "Slot");
                    bg.rectTransform.sizeDelta = new Vector2(84, 84);
                    UIKit.Outline(bg, new Color(0, 0, 0, 0.6f), 3);
                    // the tool itself, rendered from its model, with a soft drop shadow under it
                    var tex = Icons.Tool(id, Meta.I.ToolTier(id));
                    var sh = new GameObject("Shadow", typeof(RectTransform)).AddComponent<RawImage>();
                    sh.transform.SetParent(bg.transform, false);
                    sh.texture = tex; sh.color = new Color(0, 0, 0, 0.35f); sh.raycastTarget = false;
                    sh.rectTransform.Fill(9, 7, 5, 9);
                    var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<RawImage>();
                    ic.transform.SetParent(bg.transform, false);
                    ic.texture = tex; ic.raycastTarget = false;
                    ic.rectTransform.Fill(6, 10, 8, 6);
                    var num = UIKit.Text(bg.transform, ((i + 1) % 10).ToString(), 18, new Color(1, 1, 1, 0.7f), UIKit.Title, TextAlignmentOptions.TopLeft, "Num");
                    num.rectTransform.Fill(8, 4, 4, 4);
                    int tier = Meta.I.ToolTier(id);
                    var tr = UIKit.Text(bg.transform, tier > 1 ? new string('★', tier - 1) : "", 16, UIKit.Sun, UIKit.Bold, TextAlignmentOptions.Bottom, "Tier");
                    tr.rectTransform.Fill(0, 2, 0, 0);
                    slots.Add((id, bg, ic));
                    if (id == ToolId.Sponge)
                    {
                        // how grimy the sponge is: a little bar along the bottom of its slot
                        var gb = UIKit.Panel(bg.transform, new Color(0, 0, 0, 0.55f), 5, "Grime");
                        gb.rectTransform.anchorMin = new Vector2(0, 0); gb.rectTransform.anchorMax = new Vector2(1, 0); gb.rectTransform.pivot = new Vector2(0.5f, 0);
                        gb.rectTransform.offsetMin = new Vector2(10, 7); gb.rectTransform.offsetMax = new Vector2(-10, 17);
                        grimeFill = UIKit.Panel(gb.transform, Mats.Hex("8a6a30"), 5, "Fill");
                        grimeFill.rectTransform.anchorMin = Vector2.zero; grimeFill.rectTransform.anchorMax = new Vector2(0, 1); grimeFill.rectTransform.offsetMin = new Vector2(1.5f, 1.5f); grimeFill.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);
                        // "R" badge: wring it out
                        grimeBadge = UIKit.Panel(bg.transform, UIKit.Sun, 9, "WringBadge").rectTransform;
                        grimeBadge.At(1, 1, new Vector2(-4, -4), new Vector2(26, 24)); grimeBadge.pivot = new Vector2(1, 1);
                        grimeR = UIKit.Text(grimeBadge, "R", 18, UIKit.Ink, UIKit.Title, TextAlignmentOptions.Center, "Key");
                        grimeR.rectTransform.Fill(0, 0, 0, 0);
                        tr.gameObject.SetActive(false); // the tier stars would sit on the bar
                    }
                }
                hotbar.sizeDelta = new Vector2(avail.Count * 94, 92);
            }
            foreach (var s in slots)
            {
                bool sel = s.id == pt.tool;
                s.bg.color = sel ? UIKit.Aqua * new Color(1, 1, 1, 0.95f) : new Color(0.08f, 0.1f, 0.2f, 0.85f);
                var tgt = sel ? new Vector2(96, 96) : new Vector2(80, 80);
                s.bg.rectTransform.sizeDelta = Vector2.Lerp(s.bg.rectTransform.sizeDelta, tgt, 1 - Mathf.Exp(-16 * dt));
                s.ic.color = sel ? Color.white : new Color(0.82f, 0.85f, 0.92f, 0.92f);
            }
            if (grimeFill != null)
            {
                float g = PlayerTools.SpongeGrime;
                grimeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(g), 1);
                grimeFill.color = Color.Lerp(Mats.Hex("e8d070"), Mats.Hex("5a4020"), g);
                bool nag = g >= 0.5f;
                grimeBadge.gameObject.SetActive(nag);
                if (nag) grimeBadge.localScale = Vector3.one * (g >= 0.85f ? 1f + 0.15f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f);
            }
            if (pt.tool != lastTool)
            {
                lastTool = pt.tool; toolNameT = 2.2f; toolHintT = 6f;
                toolName.text = pt.tool == ToolId.Pickaxe && Meta.I.ToolTier(pt.tool) > 1 ? "Mini Drill" : ItemDB.ToolNames[(int)pt.tool] + (Meta.I.ToolTier(pt.tool) > 1 ? " <color=#ffd23f>Mk" + Meta.I.ToolTier(pt.tool) + "</color>" : "");
                hintPad = !In.PadActive; // (forces the text below)
            }
            if (hintPad != In.PadActive)
            {
                // picking up the pad (or the mouse) renames the buttons in the hint, and shows it again
                if (toolHintT < 3f) toolHintT = 4f;
                hintPad = In.PadActive;
                toolHint.text = (int)pt.tool < ItemDB.ToolHints.Length ? In.Prompt(ItemDB.ToolHints[(int)pt.tool]) : "";
            }
            toolNameT -= dt;
            toolName.alpha = Mathf.Clamp01(toolNameT * 2);
            // the hint fades early once the tool is in use (the crosshair prompts take over)
            toolHintT -= dt * (pt.Busy ? 4f : 1f);
            toolHint.alpha = Mathf.Clamp01(toolHintT * 1.5f) * (pt.Inspecting || PlayerTools.LocalTiny ? 0f : 1f);
            toolName.alpha *= PlayerTools.LocalTiny ? 0f : 1f;
        }

        public static string ToolGlyph(ToolId t)
        {
            switch (t)
            {
                case ToolId.Hands: return "✋";
                case ToolId.Net: return "◒";
                case ToolId.Scraper: return "▰";
                case ToolId.Sponge: return "▩";
                case ToolId.GravelVac: return "⌇";
                case ToolId.Brush: return "♆";
                case ToolId.Hose: return "∿";
                case ToolId.Washer: return "➹";
                case ToolId.Shrink: return "✺";
                case ToolId.Pickaxe: return "⚒";
                case ToolId.Mop: return "≋";
            }
            return "?";
        }
    }
}

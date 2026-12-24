using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    public enum ToastKind : byte { Info, Good, Bad, Warn, Money, Dex, Sneaky }

    /// <summary>In-game overlay: crosshair, prompts, hotbar, job checklist, toasts, chat, popups, the travel wave.
    /// Its look (glass, liquid, key caps) comes from <see cref="Skin"/>.</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        /// <summary>For tests: the how-to line above the hotbar.</summary>
        public static string ToolHintText => I != null && I.toolHint != null ? I.toolHint.text : "";
        public Canvas canvas;
        RectTransform root, game;
        // toasts
        RectTransform toastRoot;
        const float ToastY = -186;
        class ToastItem { public RectTransform rt; public CanvasGroup cg; public float t, life; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        static readonly List<(string, ToastKind)> pendingToasts = new List<(string, ToastKind)>();
        // chat
        RectTransform chatLog;
        TMP_InputField chatInput;
        float chatLift;
        readonly List<(TextMeshProUGUI t, float time)> chatLines = new List<(TextMeshProUGUI, float)>();
        // popup
        RectTransform popup, popWin;
        TextMeshProUGUI popTitle;
        KeyText popBody;
        Image popGlyph, popGlyphS;
        RectTransform starRow;
        readonly RectTransform[] stars = new RectTransform[5];
        int starN, starShown;
        float popT;
        readonly Queue<(string, string)> popQueue = new Queue<(string, string)>();
        // misc
        TextMeshProUGUI fps, netInfo;
        float fpsAcc;
        int fpsN;
        Image vignette, uwTint;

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
            // everything that only shows while you are in the world
            game = UIKit.Node(root, "Game");
            game.Fill();

            // underwater tint (a shrunk diver inside a tank), vignette (tinted when hurt / caught)
            uwTint = UIKit.Panel(game, new Color(0.1f, 0.55f, 0.62f, 0f), 0, "Underwater");
            uwTint.rectTransform.Fill();
            uwTint.raycastTarget = false;
            vignette = Skin.Img(game, Tex.FromTex(Tex.Vignette), new Color(0, 0, 0, 0.32f), "Vignette");
            vignette.rectTransform.Fill();

            BuildAim();
            BuildStats();
            BuildJob();
            BuildHotbar();
            BuildTankCard();

            // ---- toasts: a stack on the left, under the phone chip
            toastRoot = UIKit.Node(root, "Toasts");
            toastRoot.At(0, 1, new Vector2(20, ToastY), new Vector2(520, 600));

            // ---- chat (bottom-left)
            chatLog = UIKit.Node(root, "Chat");
            chatLog.At(0, 0, new Vector2(24, 140), new Vector2(620, 300));
            var vl = chatLog.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.LowerLeft;
            vl.spacing = 4;
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            chatInput = UIKit.Input(root, "Say something... (Enter to send, Esc to cancel)", 24, 120);
            ((RectTransform)chatInput.transform).At(0, 0, new Vector2(24, 88), new Vector2(620, 48));
            chatInput.gameObject.SetActive(false);
            chatInput.onSubmit.AddListener(SendChat);

            // ---- fps / net
            fps = UIKit.Text(game, "", 18, new Color(1, 1, 1, 0.6f), UIKit.Body, TextAlignmentOptions.BottomRight, "Fps");
            fps.rectTransform.At(1, 0, new Vector2(-12, 8), new Vector2(300, 26));
            netInfo = UIKit.Text(game, "", 18, new Color(1, 1, 1, 0.6f), UIKit.Body, TextAlignmentOptions.BottomLeft, "Net");
            netInfo.rectTransform.At(0, 0, new Vector2(14, 8), new Vector2(600, 26));

            BuildPopup();
            BuildCurtain();
            World.OnLocationLoaded += OnLoc;
            Meta.OnChanged += () =>
            {
                jobKey = -999;
                // level up: point the crew at the new perk point
                int lvl = Meta.I.Level;
                if (seenLevel > 0 && lvl > seenLevel)
                {
                    badgePop = 1;
                    if (badge != null) Skin.Burst(badge, 0.5f, 0.5f, Vector2.zero, 16, UIKit.Sun, 260f);
                    if (Meta.I.PerkPoints > 0) Toast("LEVEL " + lvl + "! +1 perk point: [TAB] Perks on your phone", ToastKind.Good);
                }
                seenLevel = lvl;
            };
        }

        int seenLevel;
        void OnLoc()
        {
            fadeT = 1;
            fadeUpUntil = 0;
            cardShown = null;
            cardLinger = 0;
        }

        static Image Mid(Image i, float size)
        {
            i.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(size, size));
            return i;
        }

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

        // ================================================================== crosshair, name aimTag, prompts
        Image dot, dotBack, ring, holdRing, holdBack;
        RectTransform aimTag, ask;
        CanvasGroup tagCg, askCg;
        float tagA, askA, askW = 200, inspShift, fishShift;
        TextMeshProUGUI targetName, targetPct;
        LiquidBar targetBar;
        string tagKey = "";
        KeyText prompt, prompt2;
        string askKey = "";

        void BuildAim()
        {
            holdBack = Mid(Skin.Img(game, Skin.Donut, new Color(0.02f, 0.03f, 0.12f, 0.62f), "HoldBack"), 64);
            holdRing = Mid(Skin.Img(game, Skin.Donut, UIKit.Sun, "Hold", Image.Type.Filled), 62);
            holdRing.fillMethod = Image.FillMethod.Radial360;
            holdRing.fillOrigin = 2;
            holdRing.fillAmount = 0;
            ring = Mid(Skin.Img(game,
                IconPainter.Make("aimring", p => IconPainter.Ring(IconPainter.Circle(p, Vector2.one * 0.5f, 0.44f), 0.034f), 96),
                new Color(1, 1, 1, 0.85f), "Ring"), 34);
            dotBack = Mid(Skin.Img(game, Skin.Disc, new Color(0.02f, 0.03f, 0.1f, 0.55f), "DotBack"), 11);
            dot = Mid(Skin.Img(game, Skin.Disc, Color.white, "Dot"), 7);

            // what you're looking at: name, how clean it is
            aimTag = Skin.Glass(game, 16, "Tag", 0.66f, null, null, false);
            aimTag.At(0.5f, 0.5f, new Vector2(0, 40), new Vector2(200, 60));
            aimTag.pivot = new Vector2(0.5f, 0);
            tagCg = aimTag.gameObject.AddComponent<CanvasGroup>();
            tagCg.alpha = 0;
            tagCg.blocksRaycasts = false;
            targetName = UIKit.Text(aimTag, "", 25, Color.white, UIKit.Title, TextAlignmentOptions.Center, "TargetName");
            targetName.textWrappingMode = TextWrappingModes.NoWrap;
            targetName.overflowMode = TextOverflowModes.Ellipsis;
            targetBar = LiquidBar.Make(aimTag, 190, 15, UIKit.Aqua, "Clean");
            targetBar.Rt.anchorMin = targetBar.Rt.anchorMax = new Vector2(0.5f, 0);
            targetBar.Rt.pivot = new Vector2(0.5f, 0);
            targetBar.Rt.anchoredPosition = new Vector2(-29, 10);
            targetPct = UIKit.Text(aimTag, "", 21, Color.white, UIKit.Title, TextAlignmentOptions.MidlineLeft, "Pct");
            targetPct.rectTransform.At(0.5f, 0, new Vector2(74, 5), new Vector2(64, 26));
            targetPct.rectTransform.pivot = new Vector2(0, 0);
            targetPct.textWrappingMode = TextWrappingModes.NoWrap;

            // what you can do about it
            ask = Skin.Glass(game, 20, "Ask", 0.7f, null, null, false);
            ask.At(0.5f, 0.5f, new Vector2(0, -44), new Vector2(200, 50));
            ask.pivot = new Vector2(0.5f, 1);
            askCg = ask.gameObject.AddComponent<CanvasGroup>();
            askCg.alpha = 0;
            askCg.blocksRaycasts = false;
            prompt = KeyText.Make(ask, 24, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Prompt");
            prompt2 = KeyText.Make(ask, 18, new Color(0.86f, 0.94f, 1f, 0.95f), UIKit.Body, TextAlignmentOptions.Center, "Prompt2");
        }

        void UpdateAim(PlayerTools pt, float dt)
        {
            bool free = UIState.CursorFree, on = pt != null && !free;
            dot.enabled = dotBack.enabled = !free;
            ring.enabled = on && (pt.aimTank != null || pt.aimProp != null || pt.aimStation != null);
            // while an object is held up close, the name + bar move to the top and the prompts to the bottom
            inspShift = Mathf.MoveTowards(inspShift, pt != null && pt.Inspecting ? 1f : 0f, dt * 5f);
            float s = inspShift * inspShift * (3 - 2 * inspShift);
            // with a line in the water they stand above the crosshair: the float is what you watch
            fishShift = Mathf.MoveTowards(fishShift, NightView.I != null && NightView.I.Angling ? 1f : 0f, dt * 5f);
            float fs = fishShift * fishShift * (3 - 2 * fishShift);
            aimTag.anchoredPosition = new Vector2(0, 40 + 330 * s);
            ask.anchoredPosition = new Vector2(0, Mathf.Lerp(-44 - 260 * s, NightView.GaugeY + 26 + ask.sizeDelta.y, fs));

            string name = on ? pt.targetName ?? "" : "";
            bool hasPct = on && pt.targetClean >= 0, tagOn = name.Length > 0 || hasPct;
            if (tagOn)
            {
                string key = name + (hasPct ? "|%" : "|");
                if (key != tagKey)
                {
                    tagKey = key;
                    targetName.text = name;
                    float nw = name.Length > 0 ? Mathf.Min(640, targetName.GetPreferredValues(name, 4000, 0).x) : 0,
                        h = (name.Length > 0 ? 34 : 0) + (hasPct ? 24 : 0) + (name.Length > 0 && hasPct ? 6 : 10);
                    aimTag.sizeDelta = new Vector2(Mathf.Max(nw + 40, hasPct ? 292 : 0), h);
                    targetName.rectTransform.Fill(18, hasPct ? 26 : 2, 18, 1);
                    targetBar.gameObject.SetActive(hasPct);
                    targetPct.gameObject.SetActive(hasPct);
                    if (hasPct) targetBar.Set(pt.targetClean, Color.Lerp(UIKit.Coral, UIKit.Aqua, pt.targetClean), true);
                }
                if (hasPct)
                {
                    float c = pt.targetClean;
                    bool done = c >= 0.995f;
                    targetBar.Set(c, done ? UIKit.Lime : Color.Lerp(UIKit.Coral, UIKit.Aqua, c));
                    targetPct.text = Mathf.FloorToInt(c * 100) + "%";
                    targetPct.color = done ? UIKit.Lime : Color.white;
                }
            }
            tagA = Mathf.MoveTowards(tagA, tagOn ? 1 : 0, dt * 9f);
            tagCg.alpha = tagA;
            aimTag.localScale = Vector3.one * (0.92f + 0.08f * tagA);

            string p1 = on ? In.Prompt(pt.prompt ?? "") : "", p2 = on ? In.Prompt(pt.prompt2 ?? "") : "";
            bool askOn = p1.Length + p2.Length > 0;
            if (askOn)
            {
                string key = p1 + "|" + p2;
                if (key != askKey)
                {
                    askKey = key;
                    prompt.text = p1;
                    prompt2.text = p2;
                    var a = prompt.Preferred(900);
                    var b = prompt2.Preferred(880);
                    float ha = p1.Length > 0 ? Mathf.Max(34, a.y) : 0, hb = p2.Length > 0 ? b.y + 3 : 0;
                    askW = Mathf.Max(p1.Length > 0 ? a.x + 4 : 0, p2.Length > 0 ? b.x + 4 : 0) + 44;
                    ask.sizeDelta = new Vector2(askA <= 0.01f ? askW : ask.sizeDelta.x, ha + hb + 16);
                    prompt.gameObject.SetActive(p1.Length > 0);
                    prompt2.gameObject.SetActive(p2.Length > 0);
                    prompt.Rt.At(0.5f, 1, new Vector2(0, -7), new Vector2(askW - 36, ha));
                    prompt2.Rt.At(0.5f, 1, new Vector2(0, -7 - ha), new Vector2(askW - 36, hb));
                }
            }
            ask.sizeDelta = new Vector2(Mathf.Lerp(ask.sizeDelta.x, askW, 1 - Mathf.Exp(-24 * dt)), ask.sizeDelta.y);
            askA = Mathf.MoveTowards(askA, askOn ? 1 : 0, dt * 9f);
            askCg.alpha = askA;
            ask.localScale = Vector3.one * (0.92f + 0.08f * askA);

            float hold = on ? pt.holdProgress : 0;
            holdRing.enabled = holdBack.enabled = hold > 0.02f;
            holdRing.fillAmount = hold;
            if (on)
            {
                dot.color = pt.Busy ? UIKit.Aqua : Color.white;
                float rs = pt.Busy ? 26 + Mathf.Sin(Time.time * 30) * 2 : 34;
                ring.rectTransform.sizeDelta = Vector2.Lerp(ring.rectTransform.sizeDelta, new Vector2(rs, rs), 1 - Mathf.Exp(-20 * dt));
                ring.color = pt.Busy ? new Color(0.5f, 1f, 0.95f, 0.95f) : new Color(1, 1, 1, 0.85f);
            }
        }

        // ================================================================== level, money, day, phone (top-left)
        RectTransform badge, moneyPill, coin, unreadDot;
        Image xpRing;
        TextMeshProUGUI levelT, moneyT, unreadT;
        Chip dayChip, debtChip, phoneChip;
        float moneyShown = float.NaN, moneyW = 200, badgePop, coinPop, xpShown;
        int moneySeen, unreadSeen;
        float unreadPop;

        void BuildStats()
        {
            moneyPill = Skin.Glass(game, 26, "Money", 0.86f);
            moneyPill.At(0, 1, new Vector2(66, -24), new Vector2(220, 56));
            coin = Skin.Bubble(moneyPill, 38, UIKit.Sun, "coin", "Coin", Skin.H("7a4a00"));
            coin.anchorMin = coin.anchorMax = new Vector2(0, 0.5f);
            coin.anchoredPosition = new Vector2(82, 0);
            moneyT = UIKit.Text(moneyPill, "$0", 38, UIKit.Lime, UIKit.Title, TextAlignmentOptions.MidlineLeft, "MoneyText");
            moneyT.rectTransform.Fill(108, 0, 0, 1);
            moneyT.textWrappingMode = TextWrappingModes.NoWrap;
            moneyT.enableVertexGradient = true;
            moneyT.colorGradient = new VertexGradient(Skin.H("e8ffd0"), Skin.H("e8ffd0"), Skin.H("6df03c"), Skin.H("6df03c"));
            moneyT.color = Color.white;

            badge = UIKit.Node(game, "Level");
            badge.At(0, 1, new Vector2(66, -66), new Vector2(100, 100));
            badge.pivot = new Vector2(0.5f, 0.5f);
            Mid(Skin.Img(badge, IconPainter.SoftRect(40, 18), new Color(0, 0.01f, 0.06f, 0.5f), "Shadow"),
                124).rectTransform.anchoredPosition = new Vector2(0, -5);
            Mid(Skin.Img(badge, Skin.Disc, Skin.Edge, "Back"), 100);
            Mid(Skin.Img(badge, Skin.Donut, Skin.H("27376e"), "Track"), 100);
            xpRing = Mid(Skin.Img(badge, Skin.Donut, UIKit.Aqua, "Xp", Image.Type.Filled), 100);
            xpRing.fillMethod = Image.FillMethod.Radial360;
            xpRing.fillOrigin = 2;
            Skin.Grad(xpRing, Skin.H("9dfff2"), UIKit.Aqua);
            var inner = Skin.Bubble(badge, 73, Skin.H("ffb824"), null, "Inner");
            inner.anchorMin = inner.anchorMax = new Vector2(0.5f, 0.5f);
            var cap = UIKit.Text(badge, "LEVEL", 11.5f, Skin.H("7a4200"), UIKit.Bold, TextAlignmentOptions.Center, "Cap");
            cap.rectTransform.At(0.5f, 0.5f, new Vector2(0, 20), new Vector2(70, 16));
            cap.characterSpacing = 4;
            levelT = UIKit.Heading(badge, "1", 40, Color.white, TextAlignmentOptions.Center);
            levelT.rectTransform.At(0.5f, 0.5f, new Vector2(0, -6), new Vector2(76, 48));
            levelT.characterSpacing = 0;
            levelT.textWrappingMode = TextWrappingModes.NoWrap;

            dayChip = Chip.Make(game, 32, 17, "sun", UIKit.Sun, null, 300, 0.8f, "Day");
            dayChip.rt.At(0, 1, new Vector2(122, -84), dayChip.rt.sizeDelta);
            debtChip = Chip.Make(game, 32, 17, "bank", UIKit.Coral, null, 400, 0.8f, "Debt");
            debtChip.rt.At(0, 1, new Vector2(230, -84), debtChip.rt.sizeDelta);
            phoneChip = Chip.Make(game, 42, 19, "phone", UIKit.Sky, null, 460, 0.84f, "Phone");
            phoneChip.rt.At(0, 1, new Vector2(20, -126), phoneChip.rt.sizeDelta);
            unreadDot = Skin.Bubble(phoneChip.rt, 28, UIKit.Coral, null, "Unread");
            unreadDot.anchorMin = unreadDot.anchorMax = new Vector2(0, 1);
            unreadDot.anchoredPosition = new Vector2(33, -9);
            unreadT = UIKit.Text(unreadDot, "", 16, Color.white, UIKit.Title, TextAlignmentOptions.Center, "N");
            unreadT.rectTransform.Fill(0, 1, 0, 0);
            unreadT.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void UpdateStats(Meta meta, float dt)
        {
            // the money counts up (or down) to what it is, and says by how much
            if (float.IsNaN(moneyShown)) { moneyShown = moneySeen = meta.money; }
            if (meta.money != moneySeen)
            {
                int d = meta.money - moneySeen;
                moneySeen = meta.money;
                coinPop = 1;
                var f = UIKit.Heading(game, (d > 0 ? "+" : "") + UIKit.Money(d), 30, d > 0 ? UIKit.Lime : UIKit.Coral);
                f.textWrappingMode = TextWrappingModes.NoWrap;
                float after = 108 + moneyT.GetPreferredValues(UIKit.Money(meta.money), 4000, 0).x + 24;
                f.rectTransform.At(0, 1, new Vector2(66 + Mathf.Max(moneyW, after) + 14, -34), new Vector2(240, 40));
                f.gameObject.AddComponent<FloatUp>();
                if (d > 0) Skin.Burst(moneyPill, 0, 0.5f, new Vector2(82, 0), 7, UIKit.Sun);
            }
            moneyShown = Mathf.Abs(moneyShown - meta.money) < 1.5f ? meta.money
                : Mathf.Lerp(moneyShown, meta.money, 1 - Mathf.Exp(-7f * dt));
            string ms = UIKit.Money(Mathf.RoundToInt(moneyShown));
            if (moneyT.text != ms) { moneyT.text = ms; moneyW = 108 + moneyT.GetPreferredValues(ms, 4000, 0).x + 24; }
            moneyPill.sizeDelta = new Vector2(Mathf.Lerp(moneyPill.sizeDelta.x, moneyW, 1 - Mathf.Exp(-14 * dt)), 56);
            coinPop = Mathf.MoveTowards(coinPop, 0, dt * 2.2f);
            coin.localScale = Vector3.one * (1 + 0.28f * Mathf.Sin(coinPop * Mathf.PI));
            coin.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(coinPop * 14f) * 16f * coinPop);

            levelT.text = meta.Level.ToString();
            xpShown = Mathf.Lerp(xpShown, meta.LevelProgress, 1 - Mathf.Exp(-5f * dt));
            xpRing.fillAmount = xpShown;
            badgePop = Mathf.MoveTowards(badgePop, 0, dt * 1.4f);
            badge.localScale = Vector3.one * (1 + 0.35f * badgePop * Mathf.Abs(Mathf.Sin(badgePop * 9f)));

            bool dark = World.I != null && World.I.info != null && World.I.locId >= 14 && World.I.locId <= 15;
            dayChip.Set("Day " + meta.day);
            var dg = IconPainter.Glyph(dark ? "night" : "sun");
            if (dayChip.icon.sprite != dg) dayChip.icon.sprite = dg;
            debtChip.Set(meta.debt > 0 ? "<color=#ffb3b0>Debt</color> " + UIKit.Money(meta.debt) : "<color=#8cff5a>Debt free!</color>");
            debtChip.icon.color = meta.debt > 0 ? UIKit.Coral : UIKit.Lime;
            debtChip.rt.anchoredPosition = new Vector2(122 + dayChip.Width + 8, -84);

            int unread = meta.Unread;
            phoneChip.Set(In.Prompt("[TAB]") + " Phone" + (unread > 0 ? "  <color=#ff9d98>" + unread + " new</color>" : ""));
            if (unread > unreadSeen) unreadPop = 1;
            unreadSeen = unread;
            unreadPop = Mathf.MoveTowards(unreadPop, 0, dt * 0.8f);
            if (unreadDot.gameObject.activeSelf != unread > 0) unreadDot.gameObject.SetActive(unread > 0);
            if (unread > 0)
            {
                unreadT.text = unread > 9 ? "9+" : unread.ToString();
                float wob = Mathf.Max(unreadPop, Mathf.Clamp01(Mathf.Sin(Time.unscaledTime * 0.9f) * 6f - 5f) * 0.6f);
                unreadDot.localScale = Vector3.one * (1 + 0.16f * wob);
                unreadDot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 22f) * 14f * wob);
            }
        }

        // ================================================================== job checklist (top-right)
        class TaskRow
        {
            public Task t;
            public RectTransform rt;
            public TextMeshProUGUI label, pct;
            public Image ring, disc, glyph;
            public int state = -1;
            public float shown, pop;
        }

        RectTransform jobPanel, hintPill;
        Image jobPlate;
        VGrad jobShade;
        RectTransform jobIcon;
        Image jobGlyph;
        string jobGlyphName = "";
        TextMeshProUGUI jobTitle, jobSub, jobTime, jobCount;
        RectTransform timePill;
        KeyText shopHint;
        readonly List<TaskRow> taskRows = new List<TaskRow>();
        int jobKey = -999;
        string jobSig = "";
        float jobBaseH = 86, jobH = 86, jobOut, trayOut;
        RectTransform putBack;
        TextMeshProUGUI putBackT;
        const float JobW = 430;

        void BuildJob()
        {
            jobPanel = Skin.Glass(game, 22, "Job", 0.86f);
            jobPanel.At(1, 1, new Vector2(-20, -20), new Vector2(JobW, 86));
            jobPlate = Skin.Img(jobPanel, Tex.RoundRect(16), Color.white, "Plate", Image.Type.Sliced);
            jobPlate.rectTransform.anchorMin = new Vector2(0, 1);
            jobPlate.rectTransform.anchorMax = Vector2.one;
            jobPlate.rectTransform.pivot = new Vector2(0.5f, 1);
            jobPlate.rectTransform.sizeDelta = new Vector2(-16, 70);
            jobPlate.rectTransform.anchoredPosition = new Vector2(0, -8);
            jobShade = Skin.Grad(jobPlate, UIKit.Pink, UIKit.Purple);
            Skin.Frame(jobPlate.transform, 16);
            jobIcon = Skin.Bubble(jobPlate.transform, 52, UIKit.Navy3, "shop", "Icon");
            jobIcon.anchorMin = jobIcon.anchorMax = new Vector2(0, 0.5f);
            jobIcon.anchoredPosition = new Vector2(35, 0);
            jobGlyph = jobIcon.Find("Glyph").GetComponent<Image>();
            jobTitle = UIKit.Heading(jobPlate.transform, "", 27, Color.white, TextAlignmentOptions.MidlineLeft);
            jobTitle.characterSpacing = 0;
            jobTitle.textWrappingMode = TextWrappingModes.NoWrap;
            jobTitle.enableAutoSizing = true;
            jobTitle.fontSizeMin = 14;
            jobTitle.fontSizeMax = 27;
            jobSub = UIKit.Text(jobPlate.transform, "", 17, new Color(1, 1, 1, 0.95f), UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Sub");
            jobSub.textWrappingMode = TextWrappingModes.NoWrap;
            jobSub.enableAutoSizing = true;
            jobSub.fontSizeMin = 12;
            jobSub.fontSizeMax = 17;
            timePill = UIKit.Panel(jobPlate.transform, new Color(0.02f, 0.04f, 0.14f, 0.72f), 13, "Time").rectTransform;
            timePill.At(1, 1, new Vector2(-8, -8), new Vector2(84, 27));
            Skin.Glyph(timePill, "clock", UIKit.Sun, 0, 0.5f, new Vector2(6, 0), 18);
            jobTime = UIKit.Text(timePill, "", 17, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "T");
            jobTime.rectTransform.Fill(22, 0, 9, 1);
            jobTime.textWrappingMode = TextWrappingModes.NoWrap;
            jobCount = UIKit.Text(jobPlate.transform, "", 17, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "Count");
            jobCount.rectTransform.At(1, 0, new Vector2(-14, 7), new Vector2(110, 24));

            // the client's things that are still out: a warning row at the bottom of the job panel
            putBack = UIKit.Node(jobPanel, "PutBack");
            putBack.At(0, 1, Vector2.zero, new Vector2(JobW, 54));
            var wb = Skin.Bubble(putBack, 34, Skin.Orange, "bang", "Warn");
            wb.anchorMin = wb.anchorMax = new Vector2(0, 0.5f);
            wb.anchoredPosition = new Vector2(33, 0);
            putBackT = UIKit.Text(putBack, "", 18, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "T");
            putBackT.rectTransform.Fill(60, 0, 16, 0);
            putBackT.overflowMode = TextOverflowModes.Ellipsis;
            putBackT.enableAutoSizing = true;
            putBackT.fontSizeMin = 14;
            putBackT.fontSizeMax = 18;
            putBack.gameObject.SetActive(false);

            hintPill = Skin.Glass(game, 18, "Hint", 0.72f, null, null, false);
            hintPill.At(1, 1, new Vector2(-20, -120), new Vector2(300, 60));
            shopHint = KeyText.Make(hintPill, 19, new Color(0.95f, 0.98f, 1f, 1f), UIKit.Body, TextAlignmentOptions.MidlineLeft,
                "ShopHint");
            shopHint.Rt.Fill(18, 8, 16, 8);
        }

        void SetHint(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                if (hintPill.gameObject.activeSelf) hintPill.gameObject.SetActive(false);
                return;
            }
            if (!hintPill.gameObject.activeSelf) hintPill.gameObject.SetActive(true);
            if (shopHint.text == s) return;
            shopHint.text = s;
            var p = shopHint.Preferred(JobW - 34);
            hintPill.sizeDelta = new Vector2(Mathf.Min(JobW, Mathf.Ceil(p.x) + 38), Mathf.Ceil(p.y) + 20);
        }

        void UpdateJob(World world, Meta meta, float dt)
        {
            var j = meta.job;
            bool atJob = j != null && world.locId != 0 && world.locId == j.loc;
            int key = atJob ? j.seed : world.locId == 0 ? -1 : -2;
            if (key != jobKey)
            {
                jobKey = key;
                string sig = key + "|" + meta.shopName + "|" + world.locId + "|" + (world.info != null ? world.info.name : "")
                    + (atJob ? "|" + j.title + j.client + j.decorWanted + string.Join(",", Jobs.Order(j)) : "");
                if (sig != jobSig) { jobSig = sig; FillJob(world, meta, j, atJob); }
            }
            string outList = atJob ? world.jobOut : "";
            bool showOut = !string.IsNullOrEmpty(outList);
            if (putBack.gameObject.activeSelf != showOut) putBack.gameObject.SetActive(showOut);
            if (showOut)
            {
                putBackT.text = "<color=#ffc060>Put back in the tank:</color> " + outList;
                putBack.anchoredPosition = new Vector2(0, -jobBaseH + 8);
                putBack.GetChild(0).localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            jobH = Mathf.Lerp(jobH, jobBaseH + (showOut ? 56 : 0), 1 - Mathf.Exp(-14 * dt));
            jobPanel.sizeDelta = new Vector2(JobW, jobH);
            // the tank designer stands where the job panel is: it slides out of the way
            jobOut = Mathf.Lerp(jobOut, UIState.BuilderOpen ? 1 : 0, 1 - Mathf.Exp(-10 * dt));
            float jx = -20 + (JobW + 60) * jobOut;
            jobPanel.anchoredPosition = new Vector2(jx, -20);
            hintPill.anchoredPosition = new Vector2(jx, -20 - jobH - 12); // (hangs under the job panel, whatever its height)
            if (atJob)
            {
                int done = 0;
                bool anyClean = false, sparkle = true;
                foreach (var r in taskRows)
                {
                    float p = meta.prog[(int)r.t];
                    bool cleanTask = Jobs.IsCleaning(r.t), ok = Jobs.Done(r.t, p), shiny = cleanTask && p >= Jobs.Spotless;
                    if (cleanTask)
                    {
                        anyClean = true;
                        if (!shiny) sparkle = false;
                    }
                    if (ok) done++;
                    int st = shiny ? 2 : ok ? 1 : 0;
                    if (st != r.state)
                    {
                        bool up = r.state >= 0 && st > r.state;
                        r.state = st;
                        r.glyph.sprite = IconPainter.Glyph(st == 0 ? IconPainter.TaskGlyph(r.t) : st == 1 ? "check" : "perks");
                        r.disc.color = st == 0 ? Skin.H("31447f") : st == 1 ? Skin.H("35b85c") : Skin.H("22a8d8");
                        r.ring.color = st == 0 ? UIKit.Aqua : st == 1 ? UIKit.Lime : Skin.H("9af2ff");
                        r.label.color = st == 0 ? Color.white
                            : st == 1 ? new Color(0.72f, 1f, 0.72f, 0.85f)
                            : new Color(0.7f, 0.95f, 1f, 0.95f);
                        if (up) { r.pop = 1; Skin.Burst(r.rt, 0, 0.5f, new Vector2(18, 0), 9, r.ring.color); }
                    }
                    // cleaning rings fill to "done" at 80%; the rest is the polish toward the spotless bonus
                    r.shown = Mathf.Lerp(r.shown, Mathf.Clamp01(p), 1 - Mathf.Exp(-8f * dt));
                    r.ring.fillAmount = r.state == 1 && !cleanTask ? 1 : r.shown;
                    r.pct.text = shiny || ok && !cleanTask ? "" : Mathf.FloorToInt(p * 100) + "%";
                    r.pct.color = ok ? new Color(0.72f, 1f, 0.72f, 0.85f) : new Color(1, 1, 1, 0.9f);
                    r.pop = Mathf.MoveTowards(r.pop, 0, dt * 2f);
                    r.ring.transform.parent.localScale = Vector3.one * (1 + 0.45f * Mathf.Sin(r.pop * Mathf.PI));
                }
                int sec = Mathf.FloorToInt(meta.jobTime);
                jobTime.text = (sec / 60) + ":" + (sec % 60).ToString("00");
                jobCount.text = done + " / " + taskRows.Count;
                string polish = anyClean
                    ? (sparkle ? "\n<color=#7ff0ff>Spotless! Bonus pay and XP when you finish.</color>"
                        : "\n<color=#9fdcff>Polish the cleaning to 97% for a spotless bonus.</color>")
                    : "";
                SetHint(done == taskRows.Count
                    ? (showOut ? "<color=#ffb040><b>Almost!</b></color> Put the client's things back, then drive home with the van."
                        : In.Prompt("<color=#8cff5a><b>All tasks done!</b></color> Drive home with the van (or [E] at the van) to finish.")
                            + polish)
                    : "");
            }
            else if (world.locId == 0)
            {
                if (meta.ended == 1) SetHint("<color=#ffd23f>You saved the shop!</color> Keep playing as long as you like.");
                else SetHint(meta.job != null
                    ? "Job accepted: <b>" + meta.job.title + "</b>\n"
                        + (Locations.InTownSite(meta.job.loc)
                            ? "Drive the <color=#ffd23f>van</color> to <b>" + Locations.Address(meta.job.loc)
                                + "</b> (follow the beacon) or quick travel: " + In.Prompt("[E]") + " at the van."
                            : "Use the <color=#ffd23f>van</color> outside to get there.")
                    : In.Prompt("Open your phone [TAB] to accept a job, order supplies or buy fish."));
            }
            else SetHint("");
        }

        void FillJob(World world, Meta meta, JobOffer j, bool atJob)
        {
            foreach (var r in taskRows) Destroy(r.rt.gameObject);
            taskRows.Clear();
            bool shop = world.locId == 0, night = world.locId == 14 || world.locId == 15, salt = atJob && j.water == Water.Salt;
            string g = shop ? "shop" : night ? "night" : atJob ? "drop" : "van";
            if (g != jobGlyphName)
            {
                jobGlyphName = g;
                jobGlyph.sprite = IconPainter.Glyph(g);
                jobIcon.Find("GlyphShadow").GetComponent<Image>().sprite = jobGlyph.sprite;
            }
            Color a = shop ? Skin.H("ff6cb0") : night ? Skin.H("8a6cff") : salt ? Skin.H("5db8ff") : Skin.H("33d9c6"),
                b = shop ? Skin.H("b83a9a") : night ? Skin.H("3d2a96") : salt ? Skin.H("2a5fc4") : Skin.H("157f9c");
            jobShade.top = a;
            jobShade.low = b;
            jobPlate.SetVerticesDirty();
            timePill.gameObject.SetActive(atJob);
            jobCount.gameObject.SetActive(atJob);
            float right = atJob ? 100 : 14;
            jobTitle.rectTransform.Fill(68, 28, right, 5);
            jobSub.rectTransform.Fill(68, 7, atJob ? 70 : 14, 40);
            if (!atJob)
            {
                jobTitle.text = shop ? meta.shopName : world.info != null ? world.info.name : "";
                jobSub.text = shop ? "Your shop" : "On the road";
                jobBaseH = 86;
                return;
            }
            jobTitle.text = j.title;
            jobSub.text = j.client + " · " + (night ? "Night job"
                : j.Viv ? "Vivarium"
                : j.water == Water.Land ? "Terrarium"
                : salt ? "Saltwater"
                : "Freshwater");
            float yy = -88;
            foreach (int t in Jobs.Order(j))
            {
                var r = new TaskRow { t = (Task)t };
                taskRows.Add(r);
                r.rt = UIKit.Node(jobPanel, "Task");
                r.rt.At(0, 1, new Vector2(16, yy), new Vector2(JobW - 32, 36));
                var ic = UIKit.Node(r.rt, "Icon");
                ic.At(0, 0.5f, new Vector2(18, 0), new Vector2(36, 36));
                ic.pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(ic, Skin.Disc, Skin.Edge, "Back"), 37);
                Mid(Skin.Img(ic, Skin.Donut, Skin.H("1c2a5a"), "Track"), 36);
                r.ring = Mid(Skin.Img(ic, Skin.Donut, UIKit.Aqua, "Ring", Image.Type.Filled), 36);
                r.ring.fillMethod = Image.FillMethod.Radial360;
                r.ring.fillOrigin = 2;
                r.ring.fillAmount = 0;
                r.disc = Mid(Skin.Img(ic, Skin.Disc, Color.white, "Disc"), 26);
                r.glyph = Mid(Skin.Img(ic, IconPainter.Glyph("check"), Color.white, "Glyph"), 19);
                r.label = UIKit.Text(r.rt, Jobs.TaskName(t, j), 19, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "L");
                r.label.rectTransform.Fill(46, 0, 58, 1);
                r.label.textWrappingMode = TextWrappingModes.NoWrap;
                r.label.enableAutoSizing = true;
                r.label.fontSizeMin = 12;
                r.label.fontSizeMax = 19;
                r.pct = UIKit.Text(r.rt, "", 18, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "P");
                r.pct.rectTransform.At(1, 0.5f, new Vector2(-2, 0), new Vector2(60, 30));
                r.pct.textWrappingMode = TextWrappingModes.NoWrap;
                yy -= 39;
            }
            jobBaseH = -yy + 8;
        }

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

        // ================================================================== tank card (bottom-right)
        // A small card with the stats of the tank you're looking at: water, glass, gravel, fish. It lingers a moment after
        // you look away so it doesn't flicker while you work.
        RectTransform card;
        CanvasGroup cardCg;
        Image cardBand;
        TextMeshProUGUI cardTitle, cardSize, cardFoot, cardPlants;

        class CardRow
        {
            public RectTransform rt;
            public Image icon;
            public TextMeshProUGUI label, value;
            public LiquidBar bar;
            public string g;
        }

        readonly CardRow[] cardRows = new CardRow[5];
        readonly List<FishSpecies> cardFolk = new List<FishSpecies>();
        TankRt cardShown;
        float cardLinger, cardIn;
        const float CardW = 336;

        void BuildTankCard()
        {
            card = Skin.Glass(game, 22, "TankCard", 0.88f);
            card.At(1, 0, new Vector2(-20, 36), new Vector2(CardW, 192));
            cardCg = card.gameObject.AddComponent<CanvasGroup>();
            cardCg.alpha = 0;
            cardCg.blocksRaycasts = false;
            cardCg.interactable = false;
            cardBand = UIKit.Panel(card, UIKit.Aqua, 14, "Band");
            cardBand.raycastTarget = false;
            Skin.Candy(cardBand, 14);
            cardBand.rectTransform.anchorMin = new Vector2(0, 1);
            cardBand.rectTransform.anchorMax = Vector2.one;
            cardBand.rectTransform.pivot = new Vector2(0.5f, 1);
            cardBand.rectTransform.sizeDelta = new Vector2(-16, 42);
            cardBand.rectTransform.anchoredPosition = new Vector2(0, -8);
            Skin.Glyph(cardBand.transform, "tank", UIKit.Ink, 0, 0.5f, new Vector2(11, 1), 25);
            cardTitle = UIKit.Text(cardBand.transform, "", 23, UIKit.Ink, UIKit.Title, TextAlignmentOptions.MidlineLeft, "Title");
            cardTitle.enableAutoSizing = true;
            cardTitle.fontSizeMax = 23;
            cardTitle.fontSizeMin = 14;
            cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            cardSize = UIKit.Text(cardBand.transform, "", 17, new Color(0.03f, 0.08f, 0.16f, 0.85f), UIKit.Bold,
                TextAlignmentOptions.MidlineRight, "Size");
            cardSize.rectTransform.Fill(0, 3, 14, 0);
            cardSize.textWrappingMode = TextWrappingModes.NoWrap;
            for (int i = 0; i < cardRows.Length; i++)
            {
                var r = cardRows[i] = new CardRow();
                r.rt = UIKit.Node(card, "Row" + i);
                r.rt.At(0, 1, new Vector2(16, -58 - i * 32), new Vector2(CardW - 32, 28));
                r.icon = Skin.Glyph(r.rt, "drop", UIKit.Aqua, 0, 0.5f, Vector2.zero, 22);
                r.label = UIKit.Text(r.rt, "", 18, new Color(1, 1, 1, 0.95f), UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Label");
                r.label.rectTransform.At(0, 0.5f, new Vector2(29, 0), new Vector2(80, 28));
                r.label.textWrappingMode = TextWrappingModes.NoWrap;
                r.bar = LiquidBar.Make(r.rt, 130, 16, UIKit.Aqua, "Bar");
                r.bar.Rt.At(0, 0.5f, new Vector2(98, 0), new Vector2(130, 16));
                r.value = UIKit.Text(r.rt, "", 17.5f, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "Value");
                r.value.rectTransform.At(1, 0.5f, Vector2.zero, new Vector2(74, 28));
                r.value.textWrappingMode = TextWrappingModes.NoWrap;
            }
            cardRows[3].rt.gameObject.SetActive(false);
            cardRows[4].rt.gameObject.SetActive(false);
            Skin.Glyph(card, "fish", UIKit.Sun, 0, 0, new Vector2(15, 10), 25);
            cardFoot = UIKit.Text(card, "", 18.5f, new Color(1, 1, 1, 0.95f), UIKit.Body, TextAlignmentOptions.MidlineLeft, "Foot");
            cardFoot.rectTransform.At(0, 0, new Vector2(46, 9), new Vector2(CardW - 60, 28));
            cardFoot.textWrappingMode = TextWrappingModes.NoWrap;
            cardFoot.enableAutoSizing = true;
            cardFoot.fontSizeMin = 13;
            cardFoot.fontSizeMax = 18.5f;
            cardPlants = UIKit.Text(card, "", 16, new Color(0.75f, 1f, 0.7f, 0.95f), UIKit.Bold, TextAlignmentOptions.BottomLeft, "Plants");
            cardPlants.rectTransform.At(0, 0, new Vector2(18, 38), new Vector2(CardW - 34, 24));
            cardPlants.textWrappingMode = TextWrappingModes.NoWrap;
            cardPlants.overflowMode = TextOverflowModes.Ellipsis;
        }

        void UpdateTankCard(PlayerTools pt, float dt)
        {
            var t = pt != null && !UIState.CursorFree && pt.cardTank != null && pt.cardTank.v != null ? pt.cardTank : null;
            if (t != null) { cardShown = t; cardLinger = 1.4f; }
            else cardLinger -= dt;
            if (cardShown != null && (cardShown.v == null || World.I == null || !World.I.tanks.ContainsKey(cardShown.id)))
            {
                cardShown = null;
                cardLinger = 0;
            }
            bool show = cardShown != null && cardLinger > 0 && !(pt != null && pt.Inspecting);
            cardIn = Mathf.MoveTowards(cardIn, show ? 1 : 0, dt * (show ? 6f : 3.5f));
            cardCg.alpha = cardIn;
            float e = EaseOut(cardIn);
            card.anchoredPosition = new Vector2(-20 + (1 - e) * 60, 36);
            card.localScale = Vector3.one * (0.94f + 0.06f * e);
            if (cardShown == null || cardIn <= 0) return;
            var tk = cardShown;
            var v = tk.v;
            bool pond = v.spec.Pond;
            // header: kind, colour by water, volume
            cardTitle.text = v.title.Length > 0 ? v.title
                : tk.Viv ? "Vivarium"
                : tk.Land ? "Terrarium"
                : tk.shop ? "Display tank"
                : pond ? "Pond"
                : "Tank";
            Color wc = tk.Viv
                ? tk.v.spec.brack ? Skin.H("c9b36a") : Skin.H("4fc49a")
                : tk.Land ? Skin.H("e8a24a")
                : tk.type == Water.Salt ? UIKit.Sky
                : tk.type == Water.Brackish ? Skin.H("d0b070")
                : UIKit.Aqua;
            cardBand.color = Color.Lerp(cardBand.color, wc, 1 - Mathf.Exp(-10 * dt));
            var sz = v.spec.size;
            int litres = Mathf.RoundToInt(sz.x * sz.y * sz.z * v.K * v.K * v.K * 1000f / 10f) * 10;
            if (tk.Viv) litres = Mathf.RoundToInt(v.PoolLitres);
            string wt = tk.Viv
                ? tk.v.spec.brack ? "Brackish pool" : "Pool"
                : tk.Land ? "Dry"
                : tk.type == Water.Salt ? "Salt"
                : tk.type == Water.Brackish ? "Brackish"
                : "Fresh";
            cardTitle.rectTransform.Fill(43, 3, v.title.Length > 0 ? 88 : tk.Viv && tk.v.spec.brack ? 178 : 136, 0);
            cardSize.text =
                (v.title.Length > 0 ? "" : wt + " · ")
                    + (litres >= 1000 ? (litres >= 100000 ? (litres / 1000).ToString("N0") : (litres / 1000f).ToString("0.#")) + " m³"
                        : litres + " L");
            // rows: water, glass / walls, gravel / bottom; terrariums: heat, damp, glass, floor
            string wants = "";
            if (tk.Land)
            {
                bool any = World.I.ClimateWant(tk, out _, out _, out float t0, out float t1, out float h0, out float h1);
                Color Fit(float x, float a, float b, float slack, Color low, Color high) => x < a - slack ? low
                    : x > b + slack ? high
                    : Skin.H("6df03c");
                SetRow(0, "thermo", "Heat", Mathf.InverseLerp(14f, 40f, tk.temp), Fit(tk.temp, t0, t1, 0.6f, UIKit.Sky, UIKit.Coral),
                    Mathf.RoundToInt(tk.temp) + " °C");
                SetRow(1, "drop", "Damp", tk.hum / 100f, Fit(tk.hum, h0, h1, 1.5f, UIKit.Coral, UIKit.Sky), Mathf.RoundToInt(tk.hum) + "%");
                if (any) wants =
                    "<color=#ffd9a0>Wants "
                        + (Mathf.RoundToInt(t1) > Mathf.RoundToInt(t0) ? Mathf.RoundToInt(t0) + "–" + Mathf.RoundToInt(t1)
                            : Mathf.RoundToInt(t0).ToString()) + " °C, " + Mathf.RoundToInt(h0)
                        + (h1 - h0 > 1f ? "–" + Mathf.RoundToInt(h1) : "") + "%</color>";
            }
            else SetRow(0, "drop", "Water", tk.level, wc, tk.level < 0.02f ? "empty" : Mathf.RoundToInt(tk.level * 100) + "%");
            float glass = pond ? v.AvgGlassAbsClean(0) : (v.AvgGlassAbsClean(0) + v.AvgGlassAbsClean(1)) * 0.5f;
            int rg = tk.Viv ? 3 : tk.Land ? 2 : 1, rf = rg + 1;
            if (tk.Viv)
                SetRow(2, "drop", "Pool", tk.level, tk.level < 0.3f ? UIKit.Coral
                    : tk.murk > 0.3f ? Skin.H("b8a860")
                    : wc, tk.level < 0.02f ? "empty" : Mathf.RoundToInt(tk.level * 100) + "%");
            SetRow(rg, "sponge", pond ? "Walls" : "Glass", glass, Clean(glass), Mathf.FloorToInt(glass * 100) + "%");
            float grav = v.gravel != null ? v.gravel.Clean01 : 1f;
            if (tk.gravelOut > 0.97f && !pond) SetRow(rf, "gravel", "Floor", 0, UIKit.Coral, "none");
            else if (tk.gravelOut > 0.01f && !pond)
                SetRow(rf, "gravel", "Floor", 1 - tk.gravelOut, UIKit.Sun, Mathf.RoundToInt((1 - tk.gravelOut) * 100) + "% bed");
            else SetRow(rf, "gravel", pond ? "Bottom" : "Floor", grav, Clean(grav), Mathf.FloorToInt(grav * 100) + "%");
            // air: only while a pump is unplugged (or the air is still coming back)
            bool air = tk.airOut || tk.oxygen < 0.995f;
            if (tk.Land) air = false;
            bool four = air || tk.Land;
            if (cardRows[3].rt.gameObject.activeSelf != four) cardRows[3].rt.gameObject.SetActive(four);
            if (cardRows[4].rt.gameObject.activeSelf != tk.Viv) cardRows[4].rt.gameObject.SetActive(tk.Viv);
            // (the ocean park's plants are scenery)
            string plants = v.title.Length > 0 ? "" : Plants.Summary(Plants.In(World.I, tk.id), tk.Land, 2);
            int sn = World.I.GrowthCount(tk.id, World.Snail), cr = World.I.GrowthCount(tk.id, World.Crust);
            string grow =
                sn + cr > 0 ? "<color=#ffb060>" + (sn > 0 ? sn + " snail" + (sn > 1 ? "s" : "") : "") + (sn > 0 && cr > 0 ? " · " : "")
                    + (cr > 0 ? cr + " crust" : "") + "</color> <color=#ffffffa0>inside (" + (v.Giant ? "dive in!" : "shrink ray!")
                    + ")</color>"
                    : "";
            // what grows in there, the climate it should have, who gets along, and what clings to the glass: a line each
            string pl = plants.Length > 0 ? "<color=#8cff5a>✿</color> " + plants : "";
            int plLines = pl.Length > 0 ? 1 : 0;
            void Line(string s)
            {
                if (s.Length == 0) return;
                pl += (plLines++ > 0 ? "\n" : "") + s;
            }
            Line(wants);
            if (tk.Land) Line(Company(tk));
            Line(grow);
            if (cardPlants.text != pl) cardPlants.text = pl;
            cardPlants.rectTransform.sizeDelta = new Vector2(CardW - 34, Mathf.Max(24, plLines * 24));
            float ch = 194 + (four ? 32 : 0) + (tk.Viv ? 32 : 0) + plLines * 25;
            if (Mathf.Abs(card.sizeDelta.y - ch) > 0.5f) card.sizeDelta = new Vector2(CardW, ch);
            if (air)
            {
                bool urgent = tk.airOut && tk.oxygen < 0.35f;
                var ac = tk.oxygen <= 0 ? UIKit.Coral : Color.Lerp(UIKit.Coral, UIKit.Sky, Mathf.InverseLerp(0.1f, 0.7f, tk.oxygen));
                if (urgent) ac = Color.Lerp(ac, Color.white, 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
                string av = tk.oxygen <= 0 ? "none!"
                    : tk.airOut && tk.airSecondsLeft >= 0 ? Mathf.CeilToInt(tk.airSecondsLeft) + " s"
                    : Mathf.FloorToInt(tk.oxygen * 100) + "%";
                SetRow(3, "bubbles", "Air", tk.oxygen, ac, av);
            }
            // footer: fish, health, murk
            int n = 0, sick = 0, dead = 0, swim = 0;
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tk.id)
            {
                n++;
                if (f.a.sp.critter == null) swim++;
                if (f.a.state == FishState.Dead) dead++;
                else if (f.a.sick > 0.3f) sick++;
            }
            string foot = "<b>" + n + "</b>" + (tk.Land ? n == 1 ? " animal" : " animals" : " fish");
            if (tk.Viv && swim > 0) foot = (n > swim ? "<b>" + (n - swim) + "</b> on land, " : "") + "<b>" + swim + "</b> in the pool";
            int mess = tk.Land ? World.I.Mess(tk.id) : 0;
            if (dead > 0) foot += "  <color=#ff7a7f>" + dead + " dead</color>";
            if (sick > 0) foot += "  <color=#ffd23f>" + sick + " sick</color>";
            if (tk.murk > 0.15f) foot += "  <color=#d8c890>cloudy</color>";
            int strandedN = 0;
            foreach (var f in World.I.fish.Values)
                if (f.c == FC.Tank && f.cid == tk.id && f.a.state != FishState.Dead && World.Stranded(tk, f.a.sp, true))
                    strandedN++;
            if (strandedN > 0) foot += "  <color=#ff7a7f>" + strandedN + " stranded!</color>";
            else if (tk.airOut && tk.oxygen > 0) foot += "  <color=#7cc8ff>pump unplugged</color>";
            if (mess > 0) foot += "  <color=#d8b070>" + mess + (mess == 1 ? " dropping" : " droppings") + "</color>";
            if (n == 0 && dead == 0 && tk.Land)
                foot = "<color=#ffffffaa>nobody home</color>" + (mess > 0 ? "  <color=#d8b070>" + mess + " to pick up</color>" : "");
            else if (n == 0 && dead == 0)
                foot = "<color=#ffffffaa>no fish</color>" + (tk.murk > 0.15f ? "  <color=#d8c890>cloudy</color>" : "");
            cardFoot.text = foot;
        }

        /// <summary>A line about the company in a vivarium: who has a complaint, or that everybody is happy. (Terrariums only mention a
        /// missing pool.)</summary>
        string Company(TankRt t)
        {
            World.I.Residents(t, cardFolk);
            foreach (var s in cardFolk)
            {
                var k = World.Grumble(t, s, cardFolk, out var with);
                if (k != Community.Clash.None) return "<color=#ff9a7a>" + Community.Say(k, s, with) + "</color>";
            }
            if (!t.Viv || cardFolk.Count == 0) return "";
            int kinds = Community.Kinds(cardFolk, out bool pool, out bool land);
            if (World.I.Harmony(t)) return "<color=#8cff5a>A little world: " + kinds + " kinds, friends</color>";
            return kinds >= Community.Full && pool && land ? "<color=#ffffffb0>" + kinds + " kinds, all friends</color>"
                : kinds > 1 ? "<color=#ffffffb0>" + kinds + " kinds, room for more</color>"
                : "";
        }

        /// <summary>Dirty coral over yellow to clean green (straight from red to green went muddy in the middle).</summary>
        static Color Clean(float v) => v < 0.5f ? Color.Lerp(UIKit.Coral, UIKit.Sun, v * 2f)
            : Color.Lerp(UIKit.Sun, Skin.H("6df03c"), v * 2f - 1f);

        void SetRow(int i, string glyph, string label, float v01, Color c, string value)
        {
            var r = cardRows[i];
            if (r.g != glyph) { r.g = glyph; r.icon.sprite = IconPainter.Glyph(glyph); }
            r.label.text = label;
            r.bar.Set(v01, c);
            r.icon.color = Color.Lerp(c, Color.white, 0.25f);
            r.value.text = value;
        }

        // ================================================================== popup
        void BuildPopup()
        {
            popup = UIKit.Node(root, "Popup");
            popup.Fill();
            var dimImg = popup.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0, 0.01f, 0.07f, 0.58f);
            var inner = Skin.Window(popup, 860, 640, " ", UIKit.Aqua, out popWin, "msg");
            popTitle = popWin.Find("Hood/Title").GetComponent<TextMeshProUGUI>();
            var paper = Skin.PaperCard(inner, 24, "Paper");
            paper.Fill(36, 104, 36, 28);
            popBody = KeyText.Make(paper, 25, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft, "Body");
            popBody.hold = Skin.H("d8541a");
            popBody.Rt.Fill(30, 20, 30, 20);
            popBody.t.enableAutoSizing = true;
            popBody.t.fontSizeMin = 15;
            popBody.t.fontSizeMax = 25;
            var hg = popWin.Find("Hood").GetComponentsInChildren<Image>(true);
            foreach (var g in hg)
                if (g.name == "Glyph") popGlyph = g;
                else if (g.name == "GlyphShadow") popGlyphS = g;
            // the five places for a job's stars
            starRow = UIKit.Node(paper, "Stars");
            starRow.At(0.5f, 0, new Vector2(0, 12), new Vector2(520, 106));
            for (int i = 0; i < 5; i++)
            {
                var place = UIKit.Node(starRow, "Place" + i);
                place.At(0.5f, 0.5f, new Vector2((i - 2) * 104, i == 2 ? 4 : i % 4 == 0 ? -5 : 0), new Vector2(100, 100));
                place.pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(place, IconPainter.Glyph("perks"), new Color(0.35f, 0.26f, 0.12f, 0.2f), "Empty"), 86);
                stars[i] = UIKit.Node(place, "Star");
                stars[i].At(0.5f, 0.5f, Vector2.zero, new Vector2(100, 100));
                stars[i].pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(stars[i], IconPainter.Glyph("perks"), Skin.Edge, "Ink"), 112);
                Skin.Grad(Mid(Skin.Img(stars[i], IconPainter.Glyph("perks"), Color.white, "Gold"), 88), Skin.H("ffe98a"), Skin.H("ffb01a"));
            }
            starRow.gameObject.SetActive(false);
            var fish = Skin.Img(inner, IconPainter.Goldfish, Color.white, "Goldfish");
            fish.rectTransform.At(1, 0, new Vector2(-46, 22), new Vector2(118, 84));
            fish.gameObject.AddComponent<Sway>().Set(5f, 0.9f, 0);
            var ok = UIKit.Button(inner, "OK!", ClosePopup, Skin.H("2fc4b8"), Skin.H("071427"), 34);
            ((RectTransform)ok.transform).At(0.5f, 0, new Vector2(0, 20), new Vector2(260, 70));
            popup.gameObject.SetActive(false);
        }

        // ================================================================== the travel wave
        RectTransform fade;
        CanvasGroup fadeCg;
        WaveSheet sea, seaBack;
        TextMeshProUGUI fadeText;
        float fadeT, fadeUpUntil;

        void BuildCurtain()
        {
            fade = UIKit.Node(root, "Fade");
            fade.Fill();
            seaBack = WaveSheet.Make(fade, false, Skin.H("2a7fc0"), Skin.H("5fd0e8"), Color.white, 20, 330, 1.7f, 2f, "SeaBack");
            seaBack.color = new Color(1, 1, 1, 0.6f);
            sea = WaveSheet.Make(fade, false, Skin.H("0b1338"), Skin.H("1f6ea6"), Skin.H("d8fbff"), 16, 420, 1.2f, 0, "Sea");
            var mid = UIKit.Node(fade, "Under");
            mid.Fill();
            fadeCg = mid.gameObject.AddComponent<CanvasGroup>();
            fadeCg.blocksRaycasts = false;
            Skin.Life(mid, 1920, 1080, 26, 5, 0.32f);
            var fish = Mid(Skin.Img(mid, IconPainter.Goldfish, Color.white, "Goldfish"), 200);
            fish.rectTransform.sizeDelta = new Vector2(236, 168);
            fish.rectTransform.anchoredPosition = new Vector2(0, 64);
            fish.gameObject.AddComponent<Sway>().Set(6f, 1.1f, 0);
            fadeText = UIKit.Heading(mid, "", 42, Color.white, TextAlignmentOptions.Center);
            fadeText.rectTransform.At(0.5f, 0.5f, new Vector2(0, -78), new Vector2(1500, 80));
            fadeT = 1;
        }

        /// <summary>The water comes up before a drive-in swaps the location (the build then happens under it instead of
        /// freezing the picture), with where you're heading in the middle.</summary>
        public static void TravelFade(string where)
        {
            if (I == null) return;
            I.fadeUpUntil = Time.unscaledTime + 3f; // (safety: drains by itself if the swap never comes)
            I.fadeText.text = string.IsNullOrEmpty(where) ? "" : "Driving to " + where + "…";
        }

        void UpdateCurtain(float dt)
        {
            float fdt = Mathf.Min(dt, 0.05f); // (the frame after a location build is long: don't skip the fade-in)
            if (Time.unscaledTime < fadeUpUntil) fadeT = Mathf.Min(1.15f, fadeT + fdt * 2.6f);
            else if (fadeT > 0) fadeT -= fdt * 1.3f;
            bool on = fadeT > 0;
            if (fade.gameObject.activeSelf != on) fade.gameObject.SetActive(on);
            if (!on)
            {
                if (fadeText.text.Length > 0) fadeText.text = "";
                return;
            }
            float k = Mathf.Clamp01(fadeT), h = root.rect.height;
            k = k * k * (3 - 2 * k);
            sea.level = Mathf.Lerp(-90, h + 40, k);
            seaBack.level = Mathf.Lerp(-50, h + 90, k);
            fadeCg.alpha = Mathf.Clamp01(fadeT * 3f - 2f);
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
            var col = UIKit.Hex(CharArt.PlayerColors[CharArt.Clamp(ch)]);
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
            UIState.ChatOpen = true;
            UIState.ApplyCursor();
            I.chatInput.gameObject.SetActive(true);
            I.chatInput.text = "";
            I.chatInput.ActivateInputField();
            I.chatInput.Select();
            I.chatOpenFrame = Time.frameCount;
        }

        int chatOpenFrame;

        public void Flash(Color c) { vignette.color = c; }

        // ================================================================== toast / chat / popup impl
        string lastToast;
        float lastToastT;

        void AddToast(string text, ToastKind kind)
        {
            // the same message again within a few seconds just refreshes the existing toast
            if (text == lastToast && Time.unscaledTime - lastToastT < 4f && toasts.Count > 0)
            {
                lastToastT = Time.unscaledTime;
                toasts[0].t = Mathf.Min(toasts[0].t, 0.3f);
                return;
            }
            lastToast = text;
            lastToastT = Time.unscaledTime;
            Color c;
            string glyph;
            bool big = false;
            switch (kind)
            {
                case ToastKind.Good: c = Skin.H("2cc877"); glyph = "perks"; break;
                case ToastKind.Bad: c = Skin.H("f0445a"); glyph = "cross"; break;
                case ToastKind.Warn: c = Skin.H("ff9d2e"); glyph = "bang"; break;
                case ToastKind.Money: c = Skin.H("f5b81e"); glyph = "coin"; break;
                case ToastKind.Dex: c = Skin.H("9a5aff"); glyph = "dex"; break;
                case ToastKind.Sneaky: c = Skin.H("6a66a8"); glyph = "mask"; break;
                default: c = Skin.H("3a8cff"); glyph = "info"; break;
            }
            string show = text;
            if (text.StartsWith("TROPHY  "))
            {
                // "TROPHY  glyph  name  TIER": a cup, the name large
                var part = text.Split(new[] { "  " }, System.StringSplitOptions.RemoveEmptyEntries);
                if (part.Length >= 4)
                {
                    show = "<size=72%><color=#ffd23f>TROPHY UNLOCKED</color></size>\n" + part[2] + "  <size=80%>" + part[3] + "</size>";
                    big = true;
                    c = Skin.H("f5b81e");
                    glyph = "trophy";
                }
            }
            else if (text.StartsWith("LEVEL "))
            {
                int cut = text.IndexOf('!');
                if (cut > 0)
                {
                    show = "<size=125%><color=#ffd23f>" + text.Substring(0, cut + 1) + "</color></size>\n<size=88%>"
                        + text.Substring(cut + 1).Trim() + "</size>";
                    big = true;
                    c = UIKit.Aqua;
                    glyph = "up";
                }
            }
            float ic = big ? 56 : 38, left = ic + 22;
            var rt = Skin.Glass(toastRoot, 20, "Toast", 0.9f, Color.Lerp(c, Skin.GlassTop, 0.52f), Color.Lerp(c, Skin.GlassLow, 0.82f));
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            var bub = Skin.Bubble(rt, ic, c, glyph, "Icon");
            bub.anchorMin = bub.anchorMax = new Vector2(0, 0.5f);
            bub.anchoredPosition = new Vector2(ic * 0.5f + 9, 0);
            bub.gameObject.AddComponent<Sway>().Set(big ? 7f : 3f, big ? 1.6f : 1f, 0);
            var t = KeyText.Make(rt, big ? 22 : 19.5f, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Msg");
            t.text = show;
            var pref = t.Preferred(420);
            t.Rt.Fill(left, 4, 14, 5);
            rt.sizeDelta = new Vector2(Mathf.Min(420, Mathf.Ceil(pref.x) + 4) + left + 18, Mathf.Max(ic + 14, Mathf.Ceil(pref.y) + 20));
            rt.anchoredPosition = new Vector2(-560, 0);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            toasts.Insert(0, new ToastItem { rt = rt, cg = cg, life = big ? 8f : 6f });
            while (toasts.Count > 6)
            {
                Destroy(toasts[toasts.Count - 1].rt.gameObject);
                toasts.RemoveAt(toasts.Count - 1);
            }
            if (big) Skin.Burst(rt, 0, 0.5f, new Vector2(ic * 0.5f + 9, 0), 12, c, 230f);
            if (kind == ToastKind.Money) Sfx.Play(SfxId.Cash, 0.5f);
            else if (kind == ToastKind.Bad) Sfx.Play(SfxId.Error, 0.5f);
            else if (kind == ToastKind.Dex) Sfx.Play(SfxId.LevelUp, 0.45f, 1.2f);
            else Sfx.Play(SfxId.Notify, 0.3f);
        }

        void UpdateToasts(float dt)
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var tt = toasts[i];
                tt.t += dt;
                if (tt.t > tt.life) { Destroy(tt.rt.gameObject); toasts.RemoveAt(i); }
            }
            // it must end above the chat (while somebody talks) or the bottom of the screen: the oldest make room
            bool talk = UIState.ChatOpen;
            for (int i = 0; i < chatLines.Count && !talk; i++) talk = Time.time - chatLines[i].time < 11f;
            float room = root.rect.height + ToastY - (talk ? 160 + chatLift + Mathf.Min(280, chatLines.Count * 34)
                : RadioCard.Showing ? RadioCard.Top + 16
                : 60), total = 0;
            for (int i = 0; i < toasts.Count; i++)
            {
                total += toasts[i].rt.sizeDelta.y + 8;
                if (i > 0 && total > room) toasts[i].t = Mathf.Max(toasts[i].t, toasts[i].life - 0.5f);
            }
            float y = 0;
            for (int i = 0; i < toasts.Count; i++)
            {
                var tt = toasts[i];
                float slide = EaseOut(Mathf.Clamp01(tt.t * 4f)), over = Mathf.Sin(Mathf.Clamp01(tt.t * 2.6f) * Mathf.PI) * 14f;
                float ty = Mathf.Lerp(tt.rt.anchoredPosition.y, -y, tt.t < 0.1f ? 1 : 1 - Mathf.Exp(-14 * dt));
                tt.rt.anchoredPosition = new Vector2((1 - slide) * -560 + over * slide, ty);
                tt.cg.alpha = Mathf.Clamp01((tt.life - tt.t) * 2);
                y += tt.rt.sizeDelta.y + 8;
            }
        }

        void AddChat(string rich)
        {
            var t = UIKit.Text(chatLog, rich, 22, Color.white, UIKit.Body, TextAlignmentOptions.BottomLeft, "Line");
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(11, 15, 31, 255);
            chatLines.Add((t, Time.time));
            while (chatLines.Count > 8) { Destroy(chatLines[0].t.gameObject); chatLines.RemoveAt(0); }
        }

        void SendChat(string s)
        {
            s = s.Trim();
            if (s.Length > 0 && NetGame.I != null)
            {
                var w = new W();
                w.B(Cmd.Chat).Str(s);
                NetGame.I.Cmd(w.ToArray());
            }
            CloseChat();
        }

        void CloseChat()
        {
            chatInput.DeactivateInputField();
            chatInput.gameObject.SetActive(false);
            UIState.ChatOpen = false;
            UIState.ApplyCursor();
        }

        void NextPopup()
        {
            if (popQueue.Count == 0)
            {
                popup.gameObject.SetActive(false);
                UIState.PopupOpen = false;
                UIState.ApplyCursor();
                return;
            }
            var (t, b) = popQueue.Dequeue();
            // a finished job: its stars come down one by one, big, instead of as a line of text
            int at = b.IndexOfAny(new[] { '★', '☆' }), len = 0;
            starN = 0;
            popT = 0;
            starShown = 0;
            while (at >= 0 && at + len < b.Length && (b[at + len] == '★' || b[at + len] == '☆'))
            {
                if (b[at + len] == '★') starN++;
                len++;
            }
            bool rated = len == 5;
            if (rated) b = b.Remove(at, len).Insert(at, "").Replace("\n   +", "\n+");
            popWin.sizeDelta = new Vector2(860, rated ? 800 : 640);
            starRow.gameObject.SetActive(rated);
            popBody.Rt.Fill(30, rated ? 124 : 20, 30, 20);
            popGlyph.sprite = IconPainter.Glyph(rated ? "trophy" : "msg");
            popGlyphS.sprite = popGlyph.sprite;
            for (int i = 0; i < 5; i++) stars[i].localScale = Vector3.zero;
            if (!rated) starN = 0;
            popTitle.text = t;
            popup.gameObject.SetActive(true);
            popBody.text = OnPaper(In.Prompt(b));
            popWin.localScale = Vector3.one * 0.8f;
            UIState.PopupOpen = true;
            UIState.ApplyCursor();
            Sfx.Play(SfxId.Open, 0.5f);
        }

        /// <summary>Text colours meant for dark glass, made dark enough for paper.</summary>
        static string OnPaper(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<color=#([0-9a-fA-F]{6})(?:[0-9a-fA-F]{2})?>",
            m =>
            {
                var c = Skin.H(m.Groups[1].Value.ToLowerInvariant());
            if (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 0.42f) return m.Value;
                Color.RGBToHSV(c, out float h, out float sa, out float v);
                return "<color=#"
                    + UIKit.Hex(Color.HSVToRGB(h, sa < 0.08f ? sa
                        : Mathf.Min(1, sa * 1.5f + 0.25f), v * (h > 0.08f && h < 0.55f ? 0.58f : 0.76f))) + ">";
            });

        /// <summary>The stars drop in one after the other, each with a pling; five of them make the paper rain bubbles.</summary>
        void UpdateStars(float dt)
        {
            popT += dt;
            for (int i = 0; i < starN; i++)
            {
                float k = Mathf.Clamp01((popT - 0.45f - i * 0.24f) / 0.22f);
                if (k <= 0) break;
                stars[i].localScale = Vector3.one * (k + 0.9f * Mathf.Sin(k * Mathf.PI));
                stars[i].localRotation = Quaternion.Euler(0, 0, (1 - k) * 70f + (k >= 1 ? Mathf.Sin(popT * 2.2f + i * 0.8f) * 5f : 0));
                if (k < 0.9f || starShown > i) continue;
                starShown = i + 1;
                Sfx.Play(SfxId.Ding, 0.45f, 0.9f + i * 0.14f);
                Skin.Burst(stars[i], 0.5f, 0.5f, Vector2.zero, 7, UIKit.Sun, 190f);
                if (i == 4)
                {
                    Sfx.Play(SfxId.LevelUp, 0.5f);
                    for (int b = 0; b < 5; b++)
                        Skin.Burst(stars[b], 0.5f, 0.5f, Vector2.zero, 9, b % 2 == 0 ? UIKit.Aqua : UIKit.Sun, 420f);
                }
            }
        }

        void ClosePopup() { Sfx.Play(SfxId.Close, 0.4f); NextPopup(); }

        // ================================================================== update
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in pendingToasts) AddToast(p.Item1, p.Item2);
            pendingToasts.Clear();
            var world = World.I;
            var meta = Meta.I;
            bool inGame = world != null && world.root != null && NetPlayer.Local != null;
            UpdateCurtain(dt);
            if (popup.gameObject.activeSelf)
            {
                popWin.localScale = Vector3.Lerp(popWin.localScale, Vector3.one, 1 - Mathf.Exp(-14 * dt));
                if (starN > 0) UpdateStars(dt);
                if ((Keyboard.current != null
                    && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)) || In.PadBack)
                    ClosePopup();
            }
            // chat
            if (UIState.ChatOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseChat();
            if (UIState.ChatOpen && !chatInput.isFocused && Time.frameCount > chatOpenFrame + 2) chatInput.ActivateInputField();
            // (the song card sits in the chat's corner: the chat stands on top of it)
            chatLift = Mathf.Lerp(chatLift, RadioCard.Showing ? RadioCard.Top + 12 - 88 : 0, 1 - Mathf.Exp(-9 * dt));
            chatLog.anchoredPosition = new Vector2(24, 140 + chatLift);
            ((RectTransform)chatInput.transform).anchoredPosition = new Vector2(24, 88 + chatLift);
            for (int i = 0; i < chatLines.Count; i++)
                chatLines[i].t.alpha = UIState.ChatOpen ? 1 : Mathf.Clamp01(1 - (Time.time - chatLines[i].time - 10) / 2);
            UpdateToasts(dt);

            if (game.gameObject.activeSelf != inGame) game.gameObject.SetActive(inGame);
            if (!inGame) return;

            var pt = PlayerTools.I;
            UpdateStats(meta, dt);
            UpdateJob(world, meta, dt);
            UpdateAim(pt, dt);
            if (pt != null) UpdateHotbar(pt, dt);
            UpdateTankCard(pt, dt);

            // underwater: a soft teal wash, gently pulsing
            // the full-screen pass does the real work
            float uw = PlayerController.Underwater ? (Underwater.PassActive ? 0.04f : 0.2f) + 0.02f * Mathf.Sin(Time.time * 1.7f) : 0f;
            var uc = uwTint.color;
            uc.a = Mathf.Lerp(uc.a, uw, 1 - Mathf.Exp(-8f * dt));
            uwTint.color = uc;
            if (uwTint.enabled != uc.a > 0.003f) uwTint.enabled = uc.a > 0.003f;

            // fps / net
            fpsAcc += dt;
            fpsN++;
            if (fpsAcc > 0.5f)
            {
                fps.text = Options.ShowFps ? Mathf.RoundToInt(fpsN / fpsAcc) + " FPS" : "";
                fpsAcc = 0;
                fpsN = 0;
            }
            netInfo.text = NetBoot.IsSolo ? ""
                : (NetBoot.IsServer ? "HOST · " + NetPlayer.All.Count + "/4 players · " + NetHelp.AddressLine()
                    : "CLIENT · " + NetPlayer.All.Count + " players · ping " + NetBoot.Rtt() + " ms");
            vignette.color = Color.Lerp(vignette.color, PlayerController.Underwater ? new Color(0.02f, 0.2f, 0.26f, 0.85f)
                : new Color(0, 0, 0, 0.32f), dt * 2);
        }
    }

    /// <summary>A number that rises, fades and is gone ("+$250").</summary>
    public class FloatUp : MonoBehaviour
    {
        float t;
        RectTransform rt;
        TextMeshProUGUI tx;
        Vector2 p0;

        void Start()
        {
            rt = (RectTransform)transform;
            tx = GetComponent<TextMeshProUGUI>();
            p0 = rt.anchoredPosition;
        }

        void Update()
        {
            t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float k = Mathf.Clamp01(t / 1.6f);
            rt.anchoredPosition = p0 + new Vector2(0, 26f * k);
            rt.localScale = Vector3.one * (1 + 0.35f * Mathf.Clamp01(1 - t * 5f));
            tx.alpha = Mathf.Clamp01((1 - k) * 3f);
            if (t > 1.6f) Destroy(gameObject);
        }
    }
}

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
    public partial class HUD : MonoBehaviour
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

            SpeechLabels.Build(game);
            HudShy.Build(game);
            BuildAim();
            BuildStats();
            BuildVoice();
            BuildJob();
            BuildHotbar();
            BuildTankCard();
            BuildWheel();
            Taken = new[] { jobPanel, hintPill, moneyPill };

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

        /// <summary>Places on the screen that belong to something else (SpeechLabels stays clear of them).</summary>
        public static RectTransform[] Taken { get; private set; } = new RectTransform[0];

        static Image Mid(Image i, float size)
        {
            i.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(size, size));
            return i;
        }

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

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
            if (UIState.ChatOpen && (In.PadBack || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)) CloseChat();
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
            UpdateVoice(dt);
            UpdateJob(world, meta, dt);
            UpdateAim(pt, dt);
            if (pt != null) UpdateHotbar(pt, dt);
            UpdateTankCard(pt, dt);
            UpdateWheel(dt);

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

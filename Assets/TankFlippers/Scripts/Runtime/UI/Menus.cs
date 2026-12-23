using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Title screen (with a live 3D aquarium behind it), save slots, character select, LAN join,
    /// options and the pause menu.</summary>
    public class Menus : MonoBehaviour
    {
        public static Menus I;
        Canvas canvas;
        RectTransform root, panel;
        enum Screen_ { None, Title, Slots, Chars, Join, Options, Pause, Error, Connecting, Help, Credits }
        Screen_ cur = Screen_.None, optionsBack = Screen_.Title;
        bool joinMode, lanMode;
        int pendingSlot;
        // backdrop
        Transform backdrop;
        TankView backTank;
        readonly List<CharRig> chars = new List<CharRig>();
        float camT;
        int optTab;
        float pingT;
        RectTransform hostList; string hostKey = "";
        TMP_InputField ipField, nameField;
        bool prevBusy;
        TextMeshProUGUI connectingText; float connectT;

        public static void Create()
        {
            if (I != null) return;
            var g = new GameObject("Menus");
            DontDestroyOnLoad(g);
            I = g.AddComponent<Menus>();
            I.canvas = UIKit.MakeCanvas("MenuCanvas", 30);
            I.root = (RectTransform)I.canvas.transform;
        }

        // ================================================================== static API
        /// <summary>Test hook: show a menu screen by index (1 Title, 2 Slots, 3 Chars, 4 Join, 5 Options, 6 Pause, 9 Help, 10 Credits).</summary>
        public static void ShowScreenPublic(int s) { Create(); if (I.backdrop == null) I.BuildBackdrop(); I.Show((Screen_)s); }
        public static void ShowTitle() { Create(); I.BuildBackdrop(); I.Show(Screen_.Title); Music.Play(7); }
        public static void Hide() { if (I == null) return; I.Show(Screen_.None); I.ClearBackdrop(); }
        /// <summary>For tests: which menu screen is showing ("None" in game) and the last error text.</summary>
        public static string ScreenName => I != null ? I.cur.ToString() : "";
        public static string ErrorText => I != null ? I.errorMsg : "";
        public static void ShowError(string msg) { Create(); I.errorMsg = msg; if (I.backdrop == null) I.BuildBackdrop(); I.Show(Screen_.Error); }
        public static void ShowConnecting(string ip) { Create(); I.connectIp = ip; I.connectT = 0; I.Show(Screen_.Connecting); }
        public static void TogglePause() { Create(); if (I.cur == Screen_.Pause || I.cur == Screen_.Options || I.cur == Screen_.Help) I.Show(Screen_.None); else I.Show(Screen_.Pause); }
        string errorMsg = "", connectIp = "";

        /// <summary>options on a given tab: 0 video, 1 audio, 2 controls (tests)</summary>
        public static void ShowOptions(int tab) { I.optTab = tab; I.Show(Screen_.Options); }
        void Show(Screen_ s)
        {
            cur = s;
            if (panel) Destroy(panel.gameObject);
            panel = null;
            bool inGame = Session.InGame;
            UIState.MenuOpen = s != Screen_.None && !inGame;
            UIState.PauseOpen = inGame && (s == Screen_.Pause || s == Screen_.Options || s == Screen_.Help);
            UIState.ApplyCursor();
            if (s == Screen_.None) return;
            panel = UIKit.Node(root, s.ToString()); panel.Fill();
            switch (s)
            {
                case Screen_.Title: BuildTitle(); break;
                case Screen_.Slots: BuildSlots(); break;
                case Screen_.Chars: BuildChars(); break;
                case Screen_.Join: BuildJoin(); break;
                case Screen_.Options: BuildOptions(); break;
                case Screen_.Pause: BuildPause(); break;
                case Screen_.Error: BuildError(); break;
                case Screen_.Connecting: BuildConnecting(); break;
                case Screen_.Help: BuildHelp(); break;
                case Screen_.Credits: BuildCredits(); break;
            }
        }

        // ================================================================== backdrop
        void BuildBackdrop()
        {
            if (backdrop != null) return;
            backdrop = new GameObject("TitleBackdrop").transform;
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("ffd9b0"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.9f, 0.78f), 1.3f, new Vector3(35, 70, 0), new Color(0.62f, 0.62f, 0.78f), new Color(0.42f, 0.34f, 0.3f));
            try
            {
                var lt = Showcase.BuildLivingRoom(backdrop, 7, false);
                backTank = lt.tank;
            }
            catch (Exception e) { Debug.LogWarning("[TF] backdrop failed: " + e.Message); }
            chars.Clear();
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                var g = new GameObject("Char" + i);
                g.transform.SetParent(backdrop, false);
                g.transform.localPosition = CrewSpot[i];
                g.transform.localRotation = Quaternion.Euler(0, CrewYaw(CrewSpot[i]), 0);
                var rig = CharArt.Build(g.transform, CharArt.PlayerLook(i), Layers.Default);
                chars.Add(rig);
            }
            camT = 0;
            if (Boot.Cam != null && Boot.Cam.transform.parent != null) Boot.Cam.transform.SetParent(null);
        }

        void ClearBackdrop()
        {
            if (backdrop != null) Destroy(backdrop.gameObject);
            backdrop = null; backTank = null; chars.Clear();
        }

        // the crew lines up like a class photo (index = character): the tall ones behind, the short ones before them, and
        // three sit on the floor in front
        static readonly Vector3[] CrewSpot =
        {
            new Vector3(-1.42f, 0, -2.4f), new Vector3(-0.57f, 0, -1.15f), new Vector3(-0.18f, 0, -1.8f), new Vector3(-2.24f, 0, -2.3f),
            new Vector3(-1.69f, 0, -1.72f), new Vector3(-0.56f, 0, -2.4f), new Vector3(0.45f, 0, -2.42f), new Vector3(-0.95f, 0, -1.8f),
            new Vector3(0.15f, 0, -1.15f), new Vector3(-1.18f, 0, -1.15f), new Vector3(0.75f, 0, -1.75f), new Vector3(1.59f, 0, -2.4f),
        };
        static readonly int[] Seated = { 8, 1, 9 }, Standing = { 11, 10, 6, 2, 5, 7, 0, 4, 3 };
        static readonly Vector3 Stage = new Vector3(-0.55f, 0, -0.62f);
        // on the character screen the three on the floor make room for the chosen one
        static Vector3 Spot(int i, bool pick) => !pick ? CrewSpot[i] : i == 8 ? new Vector3(0.3f, 0, -1.1f) : i == 1 ? new Vector3(-1.42f, 0, -1.0f) : i == 9 ? new Vector3(-2.1f, 0, -1.05f) : CrewSpot[i];
        static float CrewYaw(Vector3 p) => -8f - p.x * 7f;
        int stagedChar = -1; float stageT;

        /// <summary>On the character screen the chosen one waddles to the front, waves, and shows a dance now and then;
        /// everybody else stands (or walks back) in line.</summary>
        void MoveCrew(float dt)
        {
            bool pick = cur == Screen_.Chars; int sel = CharArt.Clamp(Options.Char);
            if (!pick) stagedChar = -1; else if (stagedChar != sel) { stagedChar = sel; stageT = -1f; }
            for (int i = 0; i < chars.Count; i++)
            {
                if (chars[i] == null) continue;
                var t = chars[i].transform.parent; bool on = pick && i == sel;
                var home = Spot(i, pick); var to = (on ? Stage : home) - t.localPosition; to.y = 0;
                float dist = to.magnitude, v = on ? 2.3f : 1.7f, yaw = on ? 14f : CrewYaw(home);
                bool walk = dist > 0.02f;
                if (walk) { t.localPosition += to * Mathf.Min(1f, v * dt / dist); yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
                bool sit = !on && !walk && Array.IndexOf(Seated, i) >= 0; // (the pose is made for a chair: lower it to the floor)
                var lp = t.localPosition; lp.y = Mathf.MoveTowards(lp.y, sit ? -0.17f : 0f, dt * 1.2f); t.localPosition = lp;
                chars[i].speed = walk ? v : 0f;
                t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-9f * dt));
                int em = sit ? 5 : 0;
                if (on && !walk) { stageT = Mathf.Max(0, stageT) + dt; float u = Mathf.Repeat(stageT, 9f); em = u < 1.7f ? 1 : u > 5f && u < 7.4f ? 2 : 0; }
                else if (!pick && !walk && !sit)
                {
                    // title: someone standing always has a moment
                    float u = Mathf.Repeat(camT + 2f, 4.5f); int who = Standing[(int)((camT + 2f) / 4.5f) * 5 % Standing.Length];
                    if (i == who && u > 1.6f && u < 4f) em = (who & 1) == 0 ? 2 : 1;
                }
                if (chars[i].emote != em) { chars[i].emote = em; chars[i].emoteT = 0; }
            }
        }

        void UpdateBackdropCam(float dt)
        {
            if (backdrop == null || Boot.Cam == null) return;
            camT += dt;
            Vector3 pos, look;
            if (cur == Screen_.Chars && chars.Count == CharArt.PlayerCount)
            {
                // the chosen one walks up to the camera; the panel covers the left third
                pos = Stage + new Vector3(0.62f, 1.22f, 2.7f);
                look = Stage + new Vector3(0.62f, 0.82f, 0);
            }
            else
            {
                // the menu sits on the left, so frame the crew + tank in the right half
                float a = Mathf.Sin(camT * 0.08f) * 0.1f;
                var center = new Vector3(-0.9f, 1.0f, -2.6f);
                pos = center + new Vector3(Mathf.Sin(a) * 4.5f, 0.62f + Mathf.Sin(camT * 0.13f) * 0.06f, Mathf.Cos(a) * 4.5f);
                look = center + new Vector3(1.52f + Mathf.Sin(camT * 0.1f) * 0.06f, -0.07f, 0);
            }
            MoveCrew(dt);
            var t = Boot.Cam.transform;
            float k = 1 - Mathf.Exp(-3f * dt);
            t.position = Vector3.Lerp(t.position, pos, camT < 0.1f ? 1 : k);
            var rot = Quaternion.LookRotation(look - t.position);
            t.rotation = Quaternion.Slerp(t.rotation, rot, camT < 0.1f ? 1 : k);
            Boot.Cam.fieldOfView = 52;
            foreach (var c in chars) if (c) { c.hasLook = true; c.lookAt = t.position; }
        }

        // ================================================================== update
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateBackdropCam(dt);
            var kb = Keyboard.current;
            bool esc = (kb != null && kb.escapeKey.wasPressedThisFrame) || In.PadStart
                       || (In.PadBack && (!Session.InGame || cur == Screen_.Pause || cur == Screen_.Options || cur == Screen_.Help));
            // automated runs: someone at the PC (or their pad) must not pause the bot; the pad test drives a virtual pad
            if (esc && Boot.HasArg("test") && Boot.Arg("test") != "pad") esc = false;
            if (Session.InGame && NetPlayer.Local != null)
            {
                bool busy = UIState.PhoneOpen || UIState.ChatOpen || UIState.PopupOpen || UIState.RepairOpen || UIState.BuilderOpen;
                if (esc && !busy && !prevBusy)
                {
                    if (cur == Screen_.Options) { Options.Save(); Show(Screen_.Pause); }
                    else if (cur == Screen_.Help) Show(Screen_.Pause);
                    else TogglePause();
                }
            }
            else if (esc)
            {
                if (cur == Screen_.Slots || cur == Screen_.Join || cur == Screen_.Error || cur == Screen_.Credits) Show(Screen_.Title);
                else if (cur == Screen_.Chars) Show(joinMode ? Screen_.Title : Screen_.Slots);
                else if (cur == Screen_.Options) { Options.Save(); Show(optionsBack); }
                else if (cur == Screen_.Connecting) { Session.Leave(false); }
            }
            if (cur == Screen_.Join)
            {
                Discovery.Tick();
                pingT -= dt;
                if (pingT <= 0) { pingT = 1.5f; Discovery.Ping(); }
                RefreshHosts();
            }
            if (cur == Screen_.Connecting && connectingText != null)
            {
                connectT += dt;
                connectingText.text = "Connecting to " + connectIp + new string('.', 1 + (int)(connectT * 3) % 3);
                if (connectT > 15) Session.Leave(false);
            }
            if (panel != null) panel.localScale = Vector3.Lerp(panel.localScale, Vector3.one, 1 - Mathf.Exp(-16 * dt));
            Session.Tick(Time.deltaTime);
        }

        void LateUpdate() { prevBusy = UIState.PhoneOpen || UIState.ChatOpen || UIState.PopupOpen || UIState.RepairOpen || UIState.BuilderOpen; }

        // ================================================================== helpers
        RectTransform Card(float w, float h, Color c, float y = 0)
        {
            var card = UIKit.Panel(panel, c, 30, "Card");
            card.rectTransform.At(0.5f, 0.5f, new Vector2(0, y), new Vector2(w, h)); card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UIKit.Outline(card, UIKit.Ink, 6);
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.5f); sh.effectDistance = new Vector2(12, -12);
            return card.rectTransform;
        }

        Button Btn(Transform p, string label, Action a, Color bg, Vector2 pos, Vector2 size, float fs = 34, Color? fg = null)
        {
            var b = UIKit.Button(p, label, a, bg, fg ?? Color.white, fs);
            var rt = (RectTransform)b.transform; rt.At(0.5f, 0.5f, pos, size); rt.pivot = new Vector2(0.5f, 0.5f);
            return b;
        }

        TextMeshProUGUI Label(Transform p, string s, float size, Color c, Vector2 pos, Vector2 box, TMP_FontAsset f = null, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var t = UIKit.Text(p, s, size, c, f ?? UIKit.Body, al);
            t.rectTransform.At(0.5f, 0.5f, pos, box); t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return t;
        }

        void Dim(float a = 0.35f)
        {
            var d = UIKit.Node(panel, "Dim"); d.Fill();
            d.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.12f, a);
        }

        // ================================================================== title
        void BuildTitle()
        {
            var grad = UIKit.Node(panel, "Grad"); grad.anchorMin = new Vector2(0, 0); grad.anchorMax = new Vector2(0.55f, 1); grad.offsetMin = grad.offsetMax = Vector2.zero;
            var gi = grad.gameObject.AddComponent<Image>(); gi.sprite = Tex.GradientH(new Color(0.04f, 0.06f, 0.16f, 0.7f), new Color(0.04f, 0.06f, 0.16f, 0f)); gi.color = Color.white;
            // white base colour: TMP multiplies it with the vertex gradient (aqua x sun came out green)
            var logo = UIKit.Heading(panel, "TANK\nFLIPPERS", 150, Color.white, TextAlignmentOptions.Left);
            logo.rectTransform.At(0, 1, new Vector2(110, -70), new Vector2(900, 360)); logo.lineSpacing = -28;
            logo.outlineWidth = 0.28f; logo.characterSpacing = 4;
            logo.colorGradient = new VertexGradient(UIKit.Sun, UIKit.Sun, UIKit.Coral, UIKit.Pink); logo.enableVertexGradient = true;
            logo.gameObject.AddComponent<Wobble>();
            var sub = UIKit.Text(panel, "Aquarium cleaning · fixing · flipping", 30, Color.white, UIKit.Bold, TextAlignmentOptions.Left, "Sub");
            sub.rectTransform.At(0, 1, new Vector2(118, -430), new Vector2(800, 44)); sub.outlineWidth = 0.25f; sub.outlineColor = new Color32(11, 15, 31, 255);
            string[] labels = { "PLAY SOLO", "HOST LAN GAME", "JOIN LAN GAME", "OPTIONS", "QUIT" };
            Color[] cols = { UIKit.Coral, UIKit.Aqua, UIKit.Sky, UIKit.Navy3, UIKit.Navy2 };
            Action[] acts =
            {
                () => { joinMode = false; lanMode = false; Show(Screen_.Slots); },
                () => { joinMode = false; lanMode = true; Show(Screen_.Slots); },
                () => { joinMode = true; Show(Screen_.Chars); },
                () => { optionsBack = Screen_.Title; Show(Screen_.Options); },
                () => { Application.Quit(); },
            };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = UIKit.Button(panel, labels[i], acts[i], cols[i], i == 1 || i == 0 ? UIKit.Ink : Color.white, 38);
                if (i == 0) UIKit.SetLabel(b, labels[i]);
                ((RectTransform)b.transform).At(0, 1, new Vector2(118, -520 - i * 96), new Vector2(440, 80));
                b.GetComponentInChildren<TextMeshProUGUI>().color = i <= 2 ? UIKit.Ink : Color.white;
            }
            var cred = UIKit.Button(panel, "CREDITS", () => Show(Screen_.Credits), UIKit.Navy2, Color.white, 24);
            ((RectTransform)cred.transform).At(1, 0, new Vector2(-30, 24), new Vector2(200, 56)); ((RectTransform)cred.transform).pivot = new Vector2(1, 0);
            var ver = UIKit.Text(panel, "v1.0 · LAN co-op for up to 4 cleaners", 20, new Color(1, 1, 1, 0.7f), UIKit.Body, TextAlignmentOptions.BottomLeft, "Ver");
            ver.rectTransform.At(0, 0, new Vector2(24, 18), new Vector2(800, 30));
            panel.localScale = Vector3.one * 0.97f;
        }

        // ================================================================== slots
        void BuildSlots()
        {
            Dim(0.4f);
            var card = Card(1240, 640, UIKit.Navy2);
            var h = UIKit.Heading(card, lanMode ? "HOST: PICK A SAVE" : "PICK A SAVE", 60, UIKit.Sun, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -24), new Vector2(1100, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            for (int i = 0; i < 3; i++)
            {
                var s = Session.Peek(i);
                int slot = i;
                var c = UIKit.Panel(card, s.exists ? Mats.Hex("f4f1ea") : new Color(1, 1, 1, 0.08f), 24, "Slot");
                c.rectTransform.At(0.5f, 0.5f, new Vector2(-390 + i * 390, -30), new Vector2(360, 420)); c.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                UIKit.Outline(c, UIKit.Ink, 4);
                var ink = s.exists ? UIKit.Ink : Color.white;
                Label(c.transform, "SLOT " + (i + 1), 26, s.exists ? UIKit.Navy3 : UIKit.Aqua, new Vector2(0, 170), new Vector2(320, 40), UIKit.Title);
                if (s.exists)
                {
                    Label(c.transform, s.shop, 32, ink, new Vector2(0, 118), new Vector2(330, 60), UIKit.Title);
                    Label(c.transform, "Day " + s.day + " · Level " + s.level + "\n" + UIKit.Money(s.money) + " cash\nDebt: " + (s.debt > 0 ? UIKit.Money(s.debt) : "paid!") + "\nFishdex: " + s.dex + " collected\n<size=18><color=#00000088>" + s.when.ToString("g") + "</color></size>", 24, ink, new Vector2(0, 10), new Vector2(330, 180), UIKit.Bold);
                    Btn(c.transform, "CONTINUE", () => { pendingSlot = slot; Show(Screen_.Chars); }, UIKit.Coral, new Vector2(0, -120), new Vector2(300, 66), 30);
                    Btn(c.transform, "Delete", () => { Session.Delete(slot); Show(Screen_.Slots); }, new Color(0.5f, 0.1f, 0.15f), new Vector2(0, -180), new Vector2(160, 40), 20);
                }
                else
                {
                    Label(c.transform, "Empty", 40, new Color(1, 1, 1, 0.5f), new Vector2(0, 50), new Vector2(330, 60), UIKit.Title);
                    Btn(c.transform, "NEW GAME", () => { pendingSlot = slot; Show(Screen_.Chars); }, UIKit.Aqua, new Vector2(0, -120), new Vector2(300, 66), 30, UIKit.Ink);
                }
            }
            var back = UIKit.Button(card, "‹ BACK", () => Show(Screen_.Title), UIKit.Navy3, Color.white, 26);
            ((RectTransform)back.transform).At(0, 0, new Vector2(24, 20), new Vector2(160, 54));
        }

        // ================================================================== characters
        static string FirstName(int ch) => CharArt.PlayerNames[ch].Split(' ')[0];

        void PickChar(int c)
        {
            // a name nobody typed goes along with the character
            for (int i = 0; i < CharArt.PlayerCount; i++) if (Options.Name == FirstName(i)) { Options.Name = FirstName(c); break; }
            Options.Char = c; Sfx.Play(SfxId.Pick, 0.6f); Show(Screen_.Chars);
        }

        void BuildChars()
        {
            var left = UIKit.Panel(panel, new Color(0.06f, 0.08f, 0.18f, 0.88f), 30, "Left");
            left.rectTransform.At(0, 0.5f, new Vector2(60, 0), new Vector2(640, 980)); left.rectTransform.pivot = new Vector2(0, 0.5f);
            UIKit.Outline(left, UIKit.Ink, 6);
            {
                // a big UI scale or an ultra-wide screen leaves less than 1080 units of height: shrink the panel to fit
                float ui = Mathf.Clamp(Options.UiScale, 0.7f, 1.4f), sc = Mathf.Sqrt(Screen.width * ui / 1920f * (Screen.height * ui / 1080f));
                left.rectTransform.localScale = Vector3.one * Mathf.Min(1f, Screen.height / Mathf.Max(0.01f, sc) / 1030f);
            }
            var h = UIKit.Heading(left.transform, "WHO ARE YOU?", 56, UIKit.Sun, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -18), new Vector2(600, 70)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            // the whole crew as portraits, four a row; the chosen one is described below
            Options.Char = CharArt.Clamp(Options.Char);
            const float TW = 139f, TH = 151f, Gap = 10f;
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                int c = i;
                bool sel = Options.Char == i;
                Color col = CharArt.PlayerColors[i];
                var b = UIKit.Panel(left.transform, sel ? col : Color.Lerp(col, UIKit.Navy3, 0.62f), 20, "Char");
                b.rectTransform.At(0, 1, new Vector2(27 + (i % 4) * (TW + Gap), -94 - (i / 4) * (TH + Gap)), new Vector2(TW, TH));
                UIKit.Outline(b, sel ? Color.white : new Color(0, 0, 0, 0.45f), sel ? 6 : 3);
                var btn = b.gameObject.AddComponent<Button>(); btn.onClick.AddListener(() => PickChar(c));
                b.gameObject.AddComponent<UIHover>();
                var ri = UIKit.Node(b.transform, "Portrait").gameObject.AddComponent<RawImage>(); ri.raycastTarget = false; ri.texture = Icons.Char(i);
                ri.rectTransform.At(0.5f, 1, new Vector2(0, -4), new Vector2(TH - 30, TH - 30)); ri.rectTransform.pivot = new Vector2(0.5f, 1);
                var n = UIKit.Text(b.transform, FirstName(i), 22, sel ? UIKit.Ink : Color.white, UIKit.Title, TextAlignmentOptions.Center, "N");
                n.rectTransform.At(0.5f, 0, new Vector2(0, 1), new Vector2(TW - 8, 27)); n.rectTransform.pivot = new Vector2(0.5f, 0);
            }
            {
                int ch = Options.Char;
                var card = UIKit.Panel(left.transform, CharArt.PlayerColors[ch], 20, "About");
                card.rectTransform.At(0.5f, 1, new Vector2(0, -582), new Vector2(586, 142)); card.rectTransform.pivot = new Vector2(0.5f, 1);
                UIKit.Outline(card, UIKit.Ink, 4);
                var n = UIKit.Text(card.transform, CharArt.PlayerNames[ch], 38, UIKit.Ink, UIKit.Title, TextAlignmentOptions.TopLeft, "N");
                n.rectTransform.At(0, 1, new Vector2(24, -10), new Vector2(540, 50));
                var d = UIKit.Text(card.transform, CharArt.PlayerBlurbs[ch], 22, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft, "D");
                d.rectTransform.At(0, 1, new Vector2(24, -60), new Vector2(540, 76));
            }
            var nl = UIKit.Text(left.transform, "YOUR NAME", 22, UIKit.Aqua, UIKit.Title, TextAlignmentOptions.Left, "NameL");
            nl.rectTransform.At(0, 0, new Vector2(30, 190), new Vector2(400, 30));
            nameField = UIKit.Input(left.transform, "Type a name...", 30, 16);
            ((RectTransform)nameField.transform).At(0, 0, new Vector2(30, 124), new Vector2(580, 60));
            if (string.IsNullOrEmpty(Options.Name)) Options.Name = FirstName(Options.Char);
            nameField.text = Options.Name;
            nameField.onValueChanged.AddListener(v => Options.Name = v);
            var back = UIKit.Button(left.transform, "‹ BACK", () => Show(joinMode ? Screen_.Title : Screen_.Slots), UIKit.Navy3, Color.white, 26);
            ((RectTransform)back.transform).At(0, 0, new Vector2(30, 28), new Vector2(170, 70));
            var go = UIKit.Button(left.transform, joinMode ? "FIND GAMES ▶" : "LET'S GO! ▶", () =>
            {
                Options.Name = NetBoot.Sanitize(nameField.text);
                Options.Save();
                if (joinMode) Show(Screen_.Join);
                else { Show(Screen_.None); Session.Host(pendingSlot, lanMode); }
            }, UIKit.Coral, Color.white, 34);
            ((RectTransform)go.transform).At(1, 0, new Vector2(-30, 28), new Vector2(360, 70)); ((RectTransform)go.transform).pivot = new Vector2(1, 0);
        }

        // ================================================================== join
        void BuildJoin()
        {
            Dim(0.4f);
            var card = Card(1000, 760, UIKit.Navy2);
            var h = UIKit.Heading(card, "JOIN A LAN GAME", 58, UIKit.Sky, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -24), new Vector2(900, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            var lbl = UIKit.Text(card, "Games on your network:", 24, Color.white, UIKit.Bold, TextAlignmentOptions.Left, "L");
            lbl.rectTransform.At(0, 1, new Vector2(50, -112), new Vector2(600, 34));
            var listBg = UIKit.Panel(card, new Color(0, 0, 0, 0.3f), 18, "ListBg");
            listBg.rectTransform.At(0.5f, 1, new Vector2(0, -150), new Vector2(900, 340)); listBg.rectTransform.pivot = new Vector2(0.5f, 1);
            hostList = UIKit.ScrollList(listBg.transform, out var sr, 8, 10);
            ((RectTransform)sr.transform).Fill();
            hostKey = "-";
            var il = UIKit.Text(card, "Or enter the host's IP address (LAN, Hamachi 25.x or Tailscale 100.x):", 24, Color.white, UIKit.Bold, TextAlignmentOptions.Left, "IL");
            il.rectTransform.At(0, 0, new Vector2(50, 200), new Vector2(900, 34));
            ipField = UIKit.Input(card, "192.168.0.10", 30, 64);
            ((RectTransform)ipField.transform).At(0, 0, new Vector2(50, 130), new Vector2(560, 62));
            ipField.text = Options.LastIp;
            Btn(card, "CONNECT", () => Connect(ipField.text), UIKit.Coral, Vector2.zero, new Vector2(280, 62), 30).transform.GetComponent<RectTransform>().At(1, 0, new Vector2(-50, 130), new Vector2(300, 62));
            var back = UIKit.Button(card, "‹ BACK", () => Show(Screen_.Chars), UIKit.Navy3, Color.white, 26);
            ((RectTransform)back.transform).At(0, 0, new Vector2(30, 30), new Vector2(170, 60));
            Discovery.Ping(); pingT = 1.5f;
        }

        void RefreshHosts()
        {
            if (hostList == null) return;
            var hosts = Discovery.Snapshot();
            string key = "";
            foreach (var hh in hosts) key += hh.ip + hh.players + hh.where + ";";
            if (key == hostKey) return;
            hostKey = key;
            UIKit.Clear(hostList);
            if (hosts.Count == 0)
            {
                var t = UIKit.Text(hostList, "Searching... (the host must pick HOST LAN GAME)", 24, new Color(1, 1, 1, 0.6f), UIKit.Body, TextAlignmentOptions.Center);
                UIKit.Size(t, 60);
                return;
            }
            foreach (var hh in hosts)
            {
                var row = UIKit.Panel(hostList, Mats.Hex("f4f1ea"), 14, "Host");
                UIKit.Size(row, 76);
                var t = UIKit.Text(row.transform, "<b>" + hh.host + "</b>  <size=20>(" + hh.players + "/4 · at " + hh.where + ")\n" + hh.ip + "</size>", 26, UIKit.Ink, UIKit.Body, TextAlignmentOptions.MidlineLeft);
                t.rectTransform.Fill(20, 0, 200, 0);
                string ip = hh.ip;
                var b = UIKit.Button(row.transform, "JOIN", () => Connect(ip), UIKit.Coral, Color.white, 28);
                ((RectTransform)b.transform).At(1, 0.5f, new Vector2(-12, 0), new Vector2(160, 56)); ((RectTransform)b.transform).pivot = new Vector2(1, 0.5f);
            }
        }

        void Connect(string ip)
        {
            Options.LastIp = ip.Trim(); Options.Save();
            Discovery.StopPing();
            Session.Join(ip);
        }

        void BuildConnecting()
        {
            Dim(0.5f);
            var card = Card(800, 300, UIKit.Navy2);
            connectingText = Label(card, "Connecting...", 36, Color.white, new Vector2(0, 40), new Vector2(740, 80), UIKit.Title);
            Btn(card, "CANCEL", () => Session.Leave(false), UIKit.Coral, new Vector2(0, -80), new Vector2(240, 64), 28);
        }

        void BuildError()
        {
            Dim(0.5f);
            bool longMsg = errorMsg != null && errorMsg.Length > 140;
            bool canRetry = !string.IsNullOrEmpty(NetBoot.LastJoinIp) && errorMsg != null && errorMsg.StartsWith("Couldn't reach");
            float w = longMsg ? 1180 : 900, hgt = longMsg ? 720 : 380;
            var card = Card(w, hgt, Mats.Hex("4a1c2c"));
            var h = UIKit.Heading(card, "UH OH", 60, UIKit.Coral, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -24), new Vector2(800, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            var msg = Label(card, errorMsg, longMsg ? 24 : 28, Color.white, new Vector2(0, longMsg ? 10 : 10), new Vector2(w - 110, longMsg ? 460 : 140), UIKit.Bold, longMsg ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            float by = -hgt * 0.5f + 64;
            if (canRetry)
            {
                string ip = NetBoot.LastJoinIp;
                Btn(card, "TRY AGAIN", () => Session.Join(ip), UIKit.Coral, new Vector2(-140, by), new Vector2(250, 64), 30);
                Btn(card, "BACK", () => Show(Screen_.Title), UIKit.Navy3, new Vector2(140, by), new Vector2(220, 64), 30);
            }
            else Btn(card, "OK", () => Show(Screen_.Title), UIKit.Coral, new Vector2(0, by), new Vector2(220, 64), 30);
        }

        // ================================================================== pause
        void BuildPause()
        {
            Dim(0.55f);
            bool hostLan = !NetBoot.IsSolo && NetBoot.IsServer;
            var card = Card(hostLan ? 720 : 620, hostLan ? 900 : 760, UIKit.Navy2);
            var h = UIKit.Heading(card, "PAUSED", 70, UIKit.Aqua, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -24), new Vector2(560, 90)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            var sub = Label(card, NetBoot.IsSolo ? "(the game keeps running)" : "Multiplayer: the game keeps running", 20, new Color(1, 1, 1, 0.6f), new Vector2(0, 250), new Vector2(560, 30));
            string[] labels = { "RESUME", "HOW TO PLAY", "OPTIONS", NetBoot.IsServer ? "SAVE & QUIT TO TITLE" : "LEAVE GAME", "QUIT TO DESKTOP" };
            Action[] acts =
            {
                () => Show(Screen_.None),
                () => Show(Screen_.Help),
                () => { optionsBack = Screen_.Pause; Show(Screen_.Options); },
                () => Session.Leave(true),
                () => { Session.Save(); Application.Quit(); },
            };
            for (int i = 0; i < labels.Length; i++)
                Btn(card, labels[i], acts[i], i == 0 ? UIKit.Coral : i == 3 ? Mats.Hex("8a2a3a") : UIKit.Navy3, new Vector2(0, 160 - i * 96), new Vector2(480, 78), 30);
            if (hostLan)
            {
                Label(card, "Friends can join at:\n<b>" + NetHelp.AddressLine("   ") + "</b>", 20, UIKit.Sun, new Vector2(0, -310), new Vector2(680, 60));
                if (NetHelp.CanFixFirewall)
                    Btn(card, "FRIENDS CAN'T CONNECT? ALLOW IN FIREWALL", NetHelp.FixFirewall, UIKit.Navy3, new Vector2(0, -385), new Vector2(620, 54), 20);
            }
            panel.localScale = Vector3.one * 0.95f;
        }

        void BuildHelp()
        {
            Dim(0.6f);
            var card = Card(1500, 900, UIKit.Navy2);
            var h = UIKit.Heading(card, "HOW TO PLAY", 60, UIKit.Sun, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -20), new Vector2(1400, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            string left =
                "<color=#2ee6d6><b>THE JOB</b></color>\n" +
                "1. Accept a job on your phone <b>[TAB]</b>, drive there with the <b>van</b>.\n" +
                "2. <b>Catch</b> every fish with the net and release them into the <b>bucket</b> [E].\n" +
                "3. <b>Drain</b> the tank with the hose (LMB).\n" +
                "4. <b>Brush</b> algae inside and on decor, <b>sponge</b> smudges outside ([R] wrings it out), <b>vacuum</b> gravel.\n" +
                "5. <b>Replace</b> broken gear: hold E to unmount, open the delivery box [F], install [E].\n" +
                "6. <b>Refill</b> with the right water from the trailer hoses (green = fresh, blue = salt).\n" +
                "7. Put the fish <b>back</b>, rearrange decor, then finish at the van.\n\n" +
                "<color=#ff5a5f><b>WATCH OUT</b></color>\n" +
                "Fish out of water dry out. Wrong water makes them sick.\n" +
                "Pocketing a client's fish [F with net] is tempting... the client has eyes. ◉";
            string right =
                "<color=#2ee6d6><b>CONTROLS</b></color>\n" +
                "<b>WASD</b> move · <b>Space</b> jump · <b>Shift</b> sprint · <b>Ctrl/C</b> crouch\n" +
                "<b>LMB</b> use tool · <b>RMB</b> alt use / throw\n" +
                "<b>1-8 / wheel</b> switch tools · <b>E</b> interact · <b>Hold E</b> unmount gear\n" +
                "<b>F</b> pocket fish / open package · <b>G</b> drop\n" +
                "<b>Q / R</b> rotate held item · <b>R</b> hose water type\n" +
                "<b>TAB</b> phone · <b>T</b> chat · <b>Esc</b> pause\n" +
                "<b>Z</b> wave · <b>X</b> dance · <b>H</b> high five\n" +
                "<b>N</b> next song · <b>M</b> radio on / off (stations: phone)\n\n" +
                "<color=#ffd23f><b>YOUR SHOP</b></color>\n" +
                "Keep display tanks clean and pretty: shoppers buy fish.\n" +
                "Fix broken gear on the <b>repair bench</b> to resell it.\n" +
                "Fill the <b>Fishdex</b>: rare, goofy, absurd... and horrifying fish await.";
            var l = UIKit.Text(card, left, 24, Color.white, UIKit.Body, TextAlignmentOptions.TopLeft, "L");
            l.rectTransform.At(0, 1, new Vector2(50, -120), new Vector2(680, 660));
            var r = UIKit.Text(card, right, 24, Color.white, UIKit.Body, TextAlignmentOptions.TopLeft, "R");
            r.rectTransform.At(1, 1, new Vector2(-50, -120), new Vector2(680, 660)); r.rectTransform.pivot = new Vector2(1, 1);
            var back = UIKit.Button(card, "‹ BACK", () => Show(Screen_.Pause), UIKit.Coral, Color.white, 28);
            ((RectTransform)back.transform).At(0.5f, 0, new Vector2(0, 26), new Vector2(240, 66)); ((RectTransform)back.transform).pivot = new Vector2(0.5f, 0);
        }

        // ================================================================== credits
        void BuildCredits()
        {
            Dim(0.6f);
            var card = Card(1100, 940, UIKit.Navy2);
            var h = UIKit.Heading(card, "CREDITS", 60, UIKit.Sun, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -20), new Vector2(1000, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            string txt =
                "<size=130%><color=#2ee6d6><b>TANK FLIPPERS</b></color></size>\n" +
                "A co-op aquarium cleaning, fixing and flipping sim.\n\n" +
                "<color=#ffd23f><b>DESIGN & DIRECTION</b></color>\nTeacan\n\n" +
                "<color=#ffd23f><b>CODE, ART & AUDIO</b></color>\nBuilt with Claude (Anthropic). Every model, texture, fish and\nsound effect is generated in code at runtime.\n\n" +
                "<color=#ffd23f><b>MUSIC</b></color>\nTen original songs, produced in FL Studio for Flipper FM 98.7\n\n" +
                "<color=#ffd23f><b>TECH</b></color>\nUnity 6 · Universal Render Pipeline · Netcode for GameObjects\n\n" +
                "<color=#ffd23f><b>FONTS</b></color>\nChanga One by Eduardo Tunni (SIL Open Font License)\nSegoe UI by Microsoft (loaded from your Windows install)\n\n" +
                "<color=#ff5a5f><b>SPECIAL THANKS</b></color>\nEvery goldfish that ever lived in a bowl that was too small.";
            var t = UIKit.Text(card, txt, 24, Color.white, UIKit.Body, TextAlignmentOptions.Top, "Txt");
            t.rectTransform.At(0.5f, 1, new Vector2(0, -110), new Vector2(980, 700)); t.rectTransform.pivot = new Vector2(0.5f, 1);
            var back = UIKit.Button(card, "‹ BACK", () => Show(Screen_.Title), UIKit.Coral, Color.white, 28);
            ((RectTransform)back.transform).At(0.5f, 0, new Vector2(0, 26), new Vector2(240, 66)); ((RectTransform)back.transform).pivot = new Vector2(0.5f, 0);
        }

        // ================================================================== options
        void BuildOptions()
        {
            Dim(0.55f);
            var card = Card(1100, 860, UIKit.Navy2);
            var h = UIKit.Heading(card, "OPTIONS", 60, UIKit.Aqua, TextAlignmentOptions.Center);
            h.rectTransform.At(0.5f, 1, new Vector2(0, -18), new Vector2(1000, 80)); h.rectTransform.pivot = new Vector2(0.5f, 1);
            var tabs = UIKit.Node(card, "Tabs"); tabs.At(0.5f, 1, new Vector2(0, -104), new Vector2(980, 56)); tabs.pivot = new Vector2(0.5f, 1);
            var hl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 10; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            string[] tn = { "VIDEO", "AUDIO", "CONTROLS" };
            for (int i = 0; i < tn.Length; i++) { int t = i; UIKit.Button(tabs, tn[i], () => { optTab = t; Show(Screen_.Options); }, optTab == i ? UIKit.Aqua : UIKit.Navy3, optTab == i ? UIKit.Ink : Color.white, 26); }
            var body = UIKit.Node(card, "Body"); body.Fill(60, 110, 60, 180);
            var vl = body.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 14; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            switch (optTab)
            {
                case 0:
                    Row(body, "Resolution", r => Selector.Make(r, Options.ResNames, Options.Res, v => { Options.Res = v; Options.ApplyDisplay(); }));
                    Row(body, "Display mode", r => Selector.Make(r, Options.ModeNames, Options.Mode, v => { Options.Mode = v; Options.ApplyDisplay(); }));
                    Row(body, "Quality", r => Selector.Make(r, Options.QualityNames, Options.Quality, v => { Options.Quality = v; Options.ApplyDisplay(false); }));
                    Row(body, "VSync", r => Selector.Make(r, new[] { "Off", "On" }, Options.VSync ? 1 : 0, v => { Options.VSync = v == 1; Options.ApplyDisplay(false); }));
                    Row(body, "Ink outlines", r => Selector.Make(r, new[] { "Off", "On" }, Options.Outline, v => { Options.Outline = v; Options.ApplyDisplay(false); }));
                    Row(body, "Field of view", r => Slider(r, 60, 110, Options.Fov, v => Options.Fov = v, v => Mathf.RoundToInt(v) + "°"));
                    Row(body, "UI scale", r => Slider(r, 0.8f, 1.25f, Options.UiScale, v => { Options.UiScale = v; UIKit.ApplyScale(); }, v => Mathf.RoundToInt(v * 100) + "%"));
                    Row(body, "Show FPS", r => Selector.Make(r, new[] { "Off", "On" }, Options.ShowFps ? 1 : 0, v => Options.ShowFps = v == 1));
                    break;
                case 1:
                    Row(body, "Master volume", r => Slider(r, 0, 1, Options.MasterVol, v => Options.MasterVol = v, v => Mathf.RoundToInt(v * 100) + "%"));
                    Row(body, "Music", r => Slider(r, 0, 1, Options.MusicVol, v => Options.MusicVol = v, v => Mathf.RoundToInt(v * 100) + "%"));
                    Row(body, "Radio", r => Selector.Make(r, new[] { "Off", "On" }, Radio.On ? 1 : 0, v => Radio.On = v == 1));
                    Row(body, "Sound effects", r => Slider(r, 0, 1, Options.SfxVol, v => Options.SfxVol = v, v => Mathf.RoundToInt(v * 100) + "%"));
                    break;
                case 2:
                    Row(body, "Mouse sensitivity", r => Slider(r, 0.1f, 3f, Options.Sens, v => Options.Sens = v, v => v.ToString("0.00")));
                    Row(body, "Invert Y", r => Selector.Make(r, new[] { "Off", "On" }, Options.InvertY ? 1 : 0, v => Options.InvertY = v == 1));
                    Row(body, "Head bob", r => Slider(r, 0, 1, Options.Bob, v => Options.Bob = v, v => Mathf.RoundToInt(v * 100) + "%"));
                    Row(body, "Camera shake", r => Slider(r, 0, 1, Options.Shake, v => Options.Shake = v, v => Mathf.RoundToInt(v * 100) + "%"));
                    var keys = UIKit.Text(body, "WASD move · Space jump · Shift sprint · Ctrl crouch · LMB/RMB use · 1-8 tools · E interact · F pocket/open · G drop · Q/R rotate · Tab phone · T chat · Z/X/H emotes · N next song · M radio", 20, new Color(1, 1, 1, 0.7f), UIKit.Body, TextAlignmentOptions.TopLeft);
                    UIKit.Size(keys, 90);
                    break;
            }
            var back = UIKit.Button(card, "DONE", () => { Options.Save(); Show(optionsBack); }, UIKit.Coral, Color.white, 30);
            ((RectTransform)back.transform).At(0.5f, 0, new Vector2(0, 30), new Vector2(260, 70)); ((RectTransform)back.transform).pivot = new Vector2(0.5f, 0);
        }

        void Row(Transform parent, string label, Action<Transform> control)
        {
            var row = UIKit.HRow(parent, 20, "Row");
            UIKit.Size(row, 56);
            var l = UIKit.Text(row.transform, label, 28, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            UIKit.Size(l, 56, 360);
            var holder = UIKit.Node(row.transform, "Ctl");
            UIKit.Size(holder, 56, 560);
            var vl = holder.gameObject.AddComponent<HorizontalLayoutGroup>(); vl.childControlWidth = true; vl.childForceExpandWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = true;
            control(holder);
        }

        static void Slider(Transform parent, float min, float max, float val, Action<float> set, Func<float, string> fmt)
        {
            var row = UIKit.HRow(parent, 14, "SliderRow");
            row.childControlWidth = true; row.childForceExpandWidth = false;
            var bg = UIKit.Node(row.transform, "Slider");
            UIKit.Size(bg, 56, -1, 1);
            var s = bg.gameObject.AddComponent<Slider>();
            var track = UIKit.Panel(bg, new Color(0, 0, 0, 0.4f), 10, "Track");
            track.rectTransform.anchorMin = new Vector2(0, 0.5f); track.rectTransform.anchorMax = new Vector2(1, 0.5f); track.rectTransform.sizeDelta = new Vector2(0, 16);
            var fillArea = UIKit.Node(bg, "FillArea"); fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(-20, 16);
            var fill = UIKit.Panel(fillArea, UIKit.Aqua, 8, "Fill"); fill.rectTransform.sizeDelta = new Vector2(10, 0);
            var handleArea = UIKit.Node(bg, "HandleArea"); handleArea.Fill(14, 0, 14, 0);
            var handle = UIKit.Panel(handleArea, Color.white, 18, "Handle"); handle.rectTransform.sizeDelta = new Vector2(34, 0);
            UIKit.Outline(handle, UIKit.Ink, 3);
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = val;
            var label = UIKit.Text(row.transform, fmt(val), 26, UIKit.Sun, UIKit.Title, TextAlignmentOptions.MidlineRight);
            UIKit.Size(label, 56, 110);
            s.onValueChanged.AddListener(v => { set(v); label.text = fmt(v); });
        }
    }

    /// <summary>Playful bounce for the logo.</summary>
    public class Wobble : MonoBehaviour
    {
        void Update()
        {
            float t = Time.unscaledTime;
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.5f);
            float s = 1 + Mathf.Sin(t * 2.1f) * 0.015f;
            transform.localScale = new Vector3(s, s, 1);
        }
    }
}

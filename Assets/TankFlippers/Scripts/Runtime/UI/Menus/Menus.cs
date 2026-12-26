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
    public partial class Menus : MonoBehaviour
    {
        public static Menus I;
        Canvas canvas;
        RectTransform root, panel;
        enum Screen_ { None, Title, Slots, Chars, Join, Options, Pause, Error, Connecting, Help, Credits }
        Screen_ cur = Screen_.None, optionsBack = Screen_.Title;
        /// <summary>A window that reaches into the top right corner is open (the radio card stays away then).</summary>
        public static bool Wide => I != null && (I.cur == Screen_.Options || I.cur == Screen_.Help || I.cur == Screen_.Credits);
        bool joinMode, lanMode;
        int pendingSlot;
        // backdrop
        Transform backdrop;
        readonly List<CharRig> chars = new List<CharRig>();
        float camT;
        int optTab;
        float pingT;
        RectTransform hostList;
        string hostKey = "";
        TMP_InputField ipField, nameField;
        bool prevBusy;
        TextMeshProUGUI connectingText;
        float connectT;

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
        /// <summary>Test hook: show a menu screen by index (1 Title, 2 Slots, 3 Chars, 4 Join, 5 Options, 6 Pause, 9 Help, 10
        /// Credits).</summary>
        public static void ShowScreenPublic(int s)
        {
            Create();
            if (I.backdrop == null) I.BuildBackdrop();
            I.Show((Screen_)s);
        }

        public static void ShowTitle()
        {
            Create();
            I.BuildBackdrop();
            I.Show(Screen_.Title);
            Music.Play(7);
        }

        public static void Hide()
        {
            if (I == null) return;
            I.Show(Screen_.None);
            I.ClearBackdrop();
        }

        /// <summary>For tests: which menu screen is showing ("None" in game) and the last error text.</summary>
        public static string ScreenName => I != null ? I.cur.ToString() : "";
        public static string ErrorText => I != null ? I.errorMsg : "";

        public static void ShowError(string msg)
        {
            Create();
            I.errorMsg = msg;
            if (I.backdrop == null) I.BuildBackdrop();
            I.Show(Screen_.Error);
        }

        public static void ShowConnecting(string ip)
        {
            Create();
            I.connectIp = ip;
            I.connectT = 0;
            I.Show(Screen_.Connecting);
        }

        public static void TogglePause()
        {
            Create();
            if (I.cur == Screen_.Pause || I.cur == Screen_.Options || I.cur == Screen_.Help) I.Show(Screen_.None);
            else I.Show(Screen_.Pause);
        }

        string errorMsg = "", connectIp = "";

        /// <summary>options on a given tab: 0 video, 1 audio, 2 controls, 3 voice (tests)</summary>
        public static void ShowOptions(int tab) { I.optTab = tab; I.Show(Screen_.Options); }
        public static void ShowHelp() => I.Show(Screen_.Help);
        bool fresh; // the screen just opened (not merely redrawn): its parts pop in

        void Show(Screen_ s)
        {
            fresh = s != cur;
            cur = s;
            if (s != Screen_.Options) VoiceChat.Test(false);
            if (panel) Destroy(panel.gameObject);
            panel = null;
            bool inGame = Session.InGame;
            UIState.MenuOpen = s != Screen_.None && !inGame;
            UIState.PauseOpen = inGame && (s == Screen_.Pause || s == Screen_.Options || s == Screen_.Help);
            UIState.ApplyCursor();
            if (s == Screen_.None) return;
            panel = UIKit.Node(root, s.ToString());
            panel.Fill();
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
            if (fresh) panel.localScale = Vector3.one * 0.97f;
        }

        // ================================================================== backdrop
        void BuildBackdrop()
        {
            if (backdrop != null) return;
            backdrop = new GameObject("TitleBackdrop").transform;
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("ffd9b0"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.9f, 0.78f), 1.3f, new Vector3(35, 70, 0), new Color(0.62f, 0.62f, 0.78f),
                new Color(0.42f, 0.34f, 0.3f));
            try
            {
                Showcase.BuildLivingRoom(backdrop, 7, false);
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
                rig.Fit(true); // (the class photo is composed for the plain figures)
                chars.Add(rig);
            }
            camT = 0;
            if (Boot.Cam != null && Boot.Cam.transform.parent != null) Boot.Cam.transform.SetParent(null);
        }

        void ClearBackdrop()
        {
            if (backdrop != null) Destroy(backdrop.gameObject);
            backdrop = null;
            chars.Clear();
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
        static Vector3 Spot(int i, bool pick) => !pick ? CrewSpot[i]
            : i == 8 ? new Vector3(0.3f, 0, -1.1f)
            : i == 1 ? new Vector3(-1.42f, 0, -1.0f)
            : i == 9 ? new Vector3(-2.1f, 0, -1.05f)
            : CrewSpot[i];

        static float CrewYaw(Vector3 p) => -8f - p.x * 7f;
        int stagedChar = -1;
        float stageT;

        /// <summary>On the character screen the chosen one waddles to the front, waves, and shows a dance now and then;
        /// everybody else stands (or walks back) in line.</summary>
        void MoveCrew(float dt)
        {
            bool pick = cur == Screen_.Chars;
            int sel = CharArt.Clamp(Options.Char);
            if (!pick) stagedChar = -1;
            else if (stagedChar != sel) { stagedChar = sel; stageT = -1f; }
            for (int i = 0; i < chars.Count; i++)
            {
                if (chars[i] == null) continue;
                var t = chars[i].transform.parent;
                bool on = pick && i == sel;
                var home = Spot(i, pick);
                var to = (on ? Stage : home) - t.localPosition;
                to.y = 0;
                float dist = to.magnitude, v = on ? 2.3f : 1.7f, yaw = on ? 14f : CrewYaw(home);
                bool walk = dist > 0.02f;
                if (walk)
                {
                    t.localPosition += to * Mathf.Min(1f, v * dt / dist);
                    yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
                bool sit = !on && !walk && Array.IndexOf(Seated, i) >= 0; // (the pose is made for a chair: lower it to the floor)
                var lp = t.localPosition;
                lp.y = Mathf.MoveTowards(lp.y, sit ? -0.17f : 0f, dt * 1.2f);
                t.localPosition = lp;
                chars[i].speed = walk ? v : 0f;
                t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-9f * dt));
                int em = sit ? 5 : 0;
                if (on && !walk)
                {
                    stageT = Mathf.Max(0, stageT) + dt;
                    float u = Mathf.Repeat(stageT, 9f);
                    em = u < 1.7f ? 1 : u > 5f && u < 7.4f ? 2 : 0;
                }
                else if (!pick && !walk && !sit)
                {
                    // title: someone standing always has a moment
                    float u = Mathf.Repeat(camT + 2f, 4.5f);
                    int who = Standing[(int)((camT + 2f) / 4.5f) * 5 % Standing.Length];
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
                bool title = cur == Screen_.Title; // (the crew stands beside the curtain of water)
                float dist = title ? 5.0f : 4.5f;
                pos = center + new Vector3(Mathf.Sin(a) * dist, 0.62f + Mathf.Sin(camT * 0.13f) * 0.06f, Mathf.Cos(a) * dist);
                look = center + new Vector3((title ? 1.86f : 1.52f) + Mathf.Sin(camT * 0.1f) * 0.06f, -0.07f, 0);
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
            IconPainter.Warm();
            UpdateBackdropCam(dt);
            var kb = Keyboard.current;
            bool esc = (kb != null && kb.escapeKey.wasPressedThisFrame) || In.PadStart
                || (In.PadBack && (!Session.InGame || cur == Screen_.Pause || cur == Screen_.Options || cur == Screen_.Help));
            // automated runs: someone at the PC (or their pad) must not pause the bot; the pad test drives a virtual pad
            if (esc && Boot.HasArg("test") && Boot.Arg("test") != "pad") esc = false;
            if (VoicePage.WantsKeys) esc = false;
            if (esc && PhotoMode.On) { PhotoMode.Close(); esc = false; }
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
                else if (cur == Screen_.Connecting) Session.Leave(false);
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
                if (!Session.Preparing) connectT += dt;
                connectingText.text = (Session.Preparing ? "Getting the town ready" : "Connecting to " + connectIp)
                    + new string('.', 1 + (int)(Time.unscaledTime * 3) % 3);
                if (connectT > 15) Session.Leave(false);
            }
            if (cur == Screen_.Title && panel != null) fitTitle?.Invoke();
            if (panel != null) panel.localScale = Vector3.Lerp(panel.localScale, Vector3.one, 1 - Mathf.Exp(-16 * dt));
            Session.Tick(Time.deltaTime);
        }

        void LateUpdate()
        {
            prevBusy = UIState.PhoneOpen || UIState.ChatOpen || UIState.PopupOpen || UIState.RepairOpen || UIState.BuilderOpen;
        }

        // ================================================================== helpers
        /// <summary>An aquarium window in the middle of the screen; returns the space inside the glass, under the hood.</summary>
        RectTransform Win(float w, float h, string title, Color accent, string glyph, out RectTransform win, Color? top = null,
            Color? low = null)
        {
            var c = Skin.Window(panel, w, h, title, accent, out win, glyph, top, low);
            // a big UI scale leaves less than 1080 units of height: shrink the window to fit
            var r = root.rect;
            win.localScale = Vector3.one * Mathf.Min(1f, r.height * 0.98f / (h + 24), r.width * 0.98f / (w + 40));
            return c;
        }

        Button Btn(Transform p, string label, Action a, Color bg, Vector2 pos, Vector2 size, float fs = 34, Color? fg = null,
            string glyph = null)
        {
            if (bg == UIKit.Coral || bg == UIKit.Aqua) { bg = Skin.H("2fc4b8"); fg = Skin.H("071427"); }
            var b = UIKit.Button(p, label, a, bg, fg ?? Color.white, fs, "Button", glyph);
            var rt = (RectTransform)b.transform;
            rt.At(0.5f, 0.5f, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return b;
        }

        /// <summary>A button anchored at a corner or edge (ax, ay = anchor and pivot).</summary>
        Button BtnAt(Transform p, string label, Action a, Color bg, float ax, float ay, Vector2 pos, Vector2 size, float fs,
            Color? fg = null, string glyph = null)
        {
            var b = Btn(p, label, a, bg, pos, size, fs, fg, glyph);
            ((RectTransform)b.transform).At(ax, ay, pos, size);
            return b;
        }

        TextMeshProUGUI Label(Transform p, string s, float size, Color c, Vector2 pos, Vector2 box, TMP_FontAsset f = null,
            TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var t = UIKit.Text(p, s, size, c, f ?? UIKit.Body, al);
            t.rectTransform.At(0.5f, 0.5f, pos, box);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return t;
        }

        void Dim(float a = 0.35f)
        {
            var d = UIKit.Node(panel, "Dim");
            d.Fill();
            var i = d.gameObject.AddComponent<Image>();
            i.color = Color.white;
            Skin.Grad(i, new Color(0.05f, 0.16f, 0.32f, a * 0.8f), new Color(0.01f, 0.02f, 0.1f, Mathf.Min(1, a * 1.35f)));
        }

        /// <summary>A line with an icon bubble in front.</summary>
        static KeyText IconLine(Transform p, string glyph, Color c, string s, float x, float y, float w, float h, float size, Color fg,
            float bub = 34, TMP_FontAsset font = null)
        {
            var b = Skin.Bubble(p, bub, c, glyph, "Icon");
            b.anchorMin = b.anchorMax = new Vector2(0, 1);
            b.anchoredPosition = new Vector2(x + bub * 0.5f, y - h * 0.5f);
            var t = KeyText.Make(p, size, fg, font ?? UIKit.Body, TextAlignmentOptions.MidlineLeft, "Line");
            t.Rt.At(0, 1, new Vector2(x + bub + 12, y), new Vector2(w - bub - 12, h));
            t.text = s;
            return t;
        }

        // ================================================================== title
        Action fitTitle;
    }
}

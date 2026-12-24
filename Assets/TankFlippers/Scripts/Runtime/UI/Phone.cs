using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The in-game smartphone: jobs, shopping, fish market, Fishdex, messages, bank, shop and crew.</summary>
    public partial class Phone : MonoBehaviour
    {
        public static Phone I;
        Canvas canvas;
        RectTransform frame, screen, page, dim;
        TextMeshProUGUI clock, header;
        Image headerBar;

        enum App
        {
            Home, Jobs, AquaMart, FishMart, Dex, Messages, Bank, Shop, Crew, Perks, FishBay, Night, Trophies, Radio
        }

        App app = App.Home;
        string pageKey = "";
        float open01;
        bool isOpen;
        int martCat;
        int fishFilter;
        ScrollRect scroll;
        float rebuildCd;
        int dexSel = -1, dexFilter;

        static readonly (App app, string label, string glyph, string col)[] Apps =
        {
            (App.Jobs, "Jobs", "jobs", "ff8a2a"), (App.AquaMart, "AquaMart", "mart", "1fc9bb"),
            (App.FishMart, "FishMart", "fish", "3a9cff"),
            (App.Dex, "Fishdex", "dex", "8a4aff"), (App.Messages, "Messages", "msg", "3cc85a"), (App.Bank, "Bank", "bank", "f2b81f"),
            (App.Shop, "My Shop", "shop", "ff4fa0"), (App.Crew, "Crew", "crew", "22b8e8"), (App.Perks, "Perks", "perks", "ff9a1a"),
            (App.FishBay, "FishBay", "bay", "ff5a7a"), (App.Night, "Night", "night", "5a3ad8"),
            (App.Trophies, "Trophies", "trophy", "d9493f"),
            (App.Radio, "Radio", "radio", "c23ae0"), // (on the home screen as a widget, not an icon)
        };
        static Color AppColor(App a)
        {
            foreach (var x in Apps) if (x.app == a) return Mats.Hex(x.col);
            return Mats.Hex("2c3870");
        }

        static string AppGlyph(App a)
        {
            foreach (var x in Apps) if (x.app == a) return x.glyph;
            return "dot";
        }

        static readonly string[] Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        Image headerIcon;
        RectTransform headerBub;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("Phone");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Phone>();
            I.Build();
        }

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
            if (I == this) I = null;
            UIState.PhoneOpen = false;
        }

        public static void Toggle()
        {
            if (I == null) return;
            if (I.isOpen) I.Close(); else Open();
        }

        public static void Open()
        {
            if (I == null || UIState.PauseOpen || UIState.PopupOpen) return;
            I.isOpen = true;
            I.openFrame = Time.frameCount;
            UIState.PhoneOpen = true;
            UIState.ApplyCursor();
            I.canvas.gameObject.SetActive(true);
            I.Go(I.app);
            Sfx.Play(SfxId.Open, 0.5f);
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            UIState.PhoneOpen = false;
            UIState.ApplyCursor();
            Sfx.Play(SfxId.Close, 0.4f);
        }

        public static bool IsOpen => I != null && I.isOpen;
        int openFrame = -1;

        // ================================================================== frame
        void Build()
        {
            canvas = UIKit.MakeCanvas("PhoneCanvas", 20);
            var root = (RectTransform)canvas.transform;
            dim = UIKit.Node(root, "Dim");
            dim.Fill();
            var di = dim.gameObject.AddComponent<Image>();
            di.color = new Color(0.02f, 0.03f, 0.1f, 0.5f);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(Close);

            frame = UIKit.Node(root, "Phone");
            frame.At(0.5f, 0.5f, new Vector2(0, 0), new Vector2(600, 1010));
            frame.pivot = new Vector2(0.5f, 0.5f);
            Color accent = CharArt.PlayerColors[CharArt.Clamp(Options.Char)];
            // soft shadow, side buttons, then the case (accent rim, dark bezel, a thin highlight)
            var shadow = UIKit.Node(frame, "Shadow");
            shadow.Fill(-34, -58, -14, -22);
            var shi = shadow.gameObject.AddComponent<Image>();
            shi.sprite = IconPainter.SoftRect(70, 40);
            shi.type = Image.Type.Sliced;
            shi.color = new Color(0, 0, 0.05f, 0.55f);
            shi.raycastTarget = false;
            foreach (var (x, y, h) in new[] { (-5f, 250f, 70f), (-5f, 340f, 70f), (605f, 290f, 110f) })
            {
                var btn = UIKit.Panel(frame, Mats.Shade(accent, 0.72f), 4, "SideButton");
                btn.rectTransform.At(0, 1, new Vector2(x - 4, -y), new Vector2(10, h));
                btn.raycastTarget = false;
            }
            var body = UIKit.Panel(frame, accent, 64, "PhoneBody");
            body.rectTransform.Fill();
            var rimHi = UIKit.Node(body.transform, "RimLight");
            rimHi.Fill(2, 2, 2, 2);
            var rhi = rimHi.gameObject.AddComponent<Image>();
            rhi.sprite = Tex.RoundRect(62, 3);
            rhi.type = Image.Type.Sliced;
            rhi.color = new Color(1, 1, 1, 0.35f);
            rhi.raycastTarget = false;
            var bezel = UIKit.Panel(body.transform, Mats.Hex("0d1020"), 58, "Bezel");
            bezel.rectTransform.Fill(8, 8, 8, 8);
            var scr = UIKit.Panel(frame, Mats.Hex("1b2348"), 44, "Screen");
            screen = scr.rectTransform;
            screen.Fill(18, 18, 18, 18);
            scr.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            // wallpaper: gradient, drifting bubbles, fish silhouettes and slow waves at the bottom
            var wp = UIKit.Node(screen, "Wallpaper");
            wp.Fill();
            var wpi = wp.gameObject.AddComponent<RawImage>();
            wpi.texture = Gradient();
            wpi.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                var wv = UIKit.Node(wp, "Wave" + i);
                wv.anchorMin = new Vector2(0, 0);
                wv.anchorMax = new Vector2(1, 0);
                wv.pivot = new Vector2(0.5f, 0);
                wv.anchoredPosition = new Vector2(0, -10 + i * 0f);
                wv.sizeDelta = new Vector2(0, 210 - i * 55);
                var wr = wv.gameObject.AddComponent<RawImage>();
                wr.texture = IconPainter.Wave(i * 3 + 1);
                wr.color = new Color(0.75f, 0.9f, 1f, 0.09f + i * 0.04f);
                wr.raycastTarget = false;
                wv.gameObject.AddComponent<WaveScroll>().speed = 0.012f + i * 0.01f;
            }
            for (int i = 0; i < 4; i++)
            {
                var f = UIKit.Node(wp, "FishShadow").gameObject.AddComponent<Image>();
                f.sprite = IconPainter.Glyph("fish");
                f.color = new Color(0.08f, 0.04f, 0.3f, 0.16f);
                f.raycastTarget = false;
                float sz = UnityEngine.Random.Range(44, 84);
                f.rectTransform.At(0, 0, new Vector2(UnityEngine.Random.Range(0, 560), UnityEngine.Random.Range(60, 520)),
                    new Vector2(sz, sz));
                f.gameObject.AddComponent<FishSwim>();
            }
            for (int i = 0; i < 14; i++)
            {
                var b = UIKit.Node(wp, "Bub").gameObject.AddComponent<Image>();
                b.sprite = Tex.RoundRect(32, 3);
                b.color = new Color(1, 1, 1, 0.12f);
                b.raycastTarget = false;
                float s = UnityEngine.Random.Range(14, 46);
                b.rectTransform.At(0, 0, new Vector2(UnityEngine.Random.Range(20, 540), UnityEngine.Random.Range(30, 940)),
                    new Vector2(s, s));
                b.gameObject.AddComponent<Bobber>();
            }
            // status bar
            var status = UIKit.Node(screen, "Status");
            status.At(0, 1, Vector2.zero, new Vector2(564, 44));
            status.anchorMax = new Vector2(1, 1);
            status.sizeDelta = new Vector2(0, 44);
            clock = UIKit.Text(status, "9:41", 22, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Clock");
            clock.rectTransform.Fill(28, 0, 0, 0);
            var bat = UIKit.Text(status, "87%", 19, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "Bat");
            bat.rectTransform.Fill(0, 0, 72, 0);
            var shell = UIKit.Panel(status, Color.white, 6, "Battery");
            shell.sprite = Tex.RoundRect(6, 2);
            shell.rectTransform.At(1, 0.5f, new Vector2(-30, 0), new Vector2(36, 18));
            shell.raycastTarget = false;
            var fill = UIKit.Panel(shell.transform, Color.white, 3, "Fill");
            fill.rectTransform.Fill(3, 3, 9, 3);
            fill.raycastTarget = false;
            var nub = UIKit.Panel(status, Color.white, 2, "Nub");
            nub.rectTransform.At(1, 0.5f, new Vector2(-26, 0), new Vector2(4, 8));
            nub.raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                var bar = UIKit.Panel(status, new Color(1, 1, 1, i < 3 ? 1f : 0.4f), 2, "Signal");
                bar.rectTransform.At(1, 0.5f, new Vector2(-150 + i * 7, -9 + (5 + i * 4) * 0.5f), new Vector2(5, 5 + i * 4));
                bar.rectTransform.pivot = new Vector2(1, 0.5f);
                bar.raycastTarget = false;
            }
            var notch = UIKit.Panel(screen, Mats.Hex("05060c"), 18, "Notch");
            notch.rectTransform.At(0.5f, 1, new Vector2(0, -6), new Vector2(150, 34));
            notch.rectTransform.pivot = new Vector2(0.5f, 1);
            var lens = UIKit.Node(notch.transform, "Lens").gameObject.AddComponent<Image>();
            lens.sprite = Tex.CircleSprite;
            lens.color = Mats.Hex("1a2450");
            lens.rectTransform.At(1, 0.5f, new Vector2(-14, 0), new Vector2(14, 14));
            lens.raycastTarget = false;
            var glint = UIKit.Node(lens.transform, "Glint").gameObject.AddComponent<Image>();
            glint.sprite = Tex.CircleSprite;
            glint.color = new Color(0.6f, 0.7f, 1f, 0.7f);
            glint.rectTransform.At(0.5f, 0.5f, new Vector2(-2, 2), new Vector2(4, 4));
            glint.raycastTarget = false;
            // header
            headerBar = UIKit.Panel(screen, new Color(0, 0, 0, 0.25f), 0, "Header");
            headerBar.rectTransform.anchorMin = new Vector2(0, 1);
            headerBar.rectTransform.anchorMax = new Vector2(1, 1);
            headerBar.rectTransform.pivot = new Vector2(0.5f, 1);
            headerBar.rectTransform.anchoredPosition = new Vector2(0, -44);
            headerBar.rectTransform.sizeDelta = new Vector2(0, 74);
            var hg = headerBar.gameObject.AddComponent<VGrad>();
            hg.tint = true;
            hg.top = new Color(1, 1, 1, 0.2f);
            hg.low = new Color(0.02f, 0, 0.15f, 0.28f);
            var lip = Skin.Img(headerBar.transform, Skin.FadeDown, new Color(0.01f, 0.01f, 0.1f, 0.4f), "Shade");
            lip.rectTransform.anchorMin = Vector2.zero;
            lip.rectTransform.anchorMax = new Vector2(1, 0);
            lip.rectTransform.pivot = new Vector2(0.5f, 1);
            lip.rectTransform.sizeDelta = new Vector2(0, 14);
            lip.rectTransform.anchoredPosition = Vector2.zero;
            var hl = Skin.Img(headerBar.transform, null, new Color(1, 1, 1, 0.3f), "Line");
            hl.rectTransform.anchorMin = Vector2.zero;
            hl.rectTransform.anchorMax = new Vector2(1, 0);
            hl.rectTransform.pivot = new Vector2(0.5f, 0);
            hl.rectTransform.sizeDelta = new Vector2(0, 2);
            hl.rectTransform.anchoredPosition = Vector2.zero;
            var back = UIKit.Button(headerBar.transform, "", () => Go(App.Home), new Color(1, 1, 1, 0.18f), Color.white, 44, "Back");
            ((RectTransform)back.transform).At(0, 0.5f, new Vector2(14, 0), new Vector2(56, 52));
            ((RectTransform)back.transform).pivot = new Vector2(0, 0.5f);
            var bg = UIKit.Node(back.transform, "Glyph").gameObject.AddComponent<Image>();
            bg.sprite = IconPainter.Glyph("back");
            bg.raycastTarget = false;
            bg.rectTransform.Fill(10, 8, 10, 8);
            headerBub = Skin.Bubble(headerBar.transform, 54, UIKit.Aqua, "jobs", "AppIcon");
            headerBub.anchorMin = headerBub.anchorMax = new Vector2(1, 0.5f);
            headerBub.anchoredPosition = new Vector2(-42, 0);
            headerBub.gameObject.AddComponent<Sway>().Set(5f, 0.7f, 0);
            headerIcon = headerBub.Find("Glyph").GetComponent<Image>();
            header = UIKit.Heading(headerBar.transform, "", 38, Color.white, TextAlignmentOptions.Center);
            header.rectTransform.Fill(80, 0, 80, 0);
            // page container
            page = UIKit.Node(screen, "Page");
            page.Fill(0, 30, 0, 118);
            // home bar
            var hb = UIKit.Panel(screen, new Color(1, 1, 1, 0.7f), 4, "HomeBar");
            hb.rectTransform.At(0.5f, 0, new Vector2(0, 10), new Vector2(160, 7));
            hb.rectTransform.pivot = new Vector2(0.5f, 0);
            var glare = UIKit.Node(screen, "Glare");
            glare.Fill();
            var gl = glare.gameObject.AddComponent<RawImage>();
            gl.texture = Glare();
            gl.raycastTarget = false;
            canvas.gameObject.SetActive(false);
            Meta.OnChanged += () => rebuildCd = Mathf.Min(rebuildCd, 0.05f);
        }

        static Texture2D glareTex;
        static Texture2D Glare()
        {
            if (glareTex) return glareTex;
            glareTex = new Texture2D(64, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = x / 63f, v = y / 127f;
                    float d = (1 - u) * 0.55f + v * 0.9f - 0.95f;     // a diagonal sheen across the top-left
                    float a = Mathf.Clamp01(d * 3f) * 0.07f * Mathf.Clamp01((1.25f - d) * 4f);
                    glareTex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            glareTex.Apply();
            return glareTex;
        }

        static Texture2D grad;
        static Texture2D Gradient()
        {
            if (grad) return grad;
            grad = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color a = Mats.Hex("ff7a59"), b = Mats.Hex("7a3cff"), c = Mats.Hex("1a2a6c");
            for (int y = 0; y < 128; y++)
            {
                float t = y / 127f;
                var col = t > 0.5f ? Color.Lerp(b, a, (t - 0.5f) * 2) : Color.Lerp(c, b, t * 2);
                for (int x = 0; x < 4; x++) grad.SetPixel(x, y, col);
            }
            grad.Apply();
            return grad;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            open01 = Mathf.MoveTowards(open01, isOpen ? 1 : 0, dt * 5f);
            float e = isOpen ? 1 - Mathf.Pow(1 - open01, 3) : open01 * open01;
            frame.anchoredPosition = new Vector2(0, Mathf.Lerp(-1150, 0, e));
            frame.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-12, 0, e));
            dim.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.1f, 0.5f * e);
            if (!isOpen && open01 <= 0 && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
            if (!isOpen) return;
            var kb = Keyboard.current;
            bool escP = (kb != null && kb.escapeKey.wasPressedThisFrame) || In.PadBack;
            bool tabP = (kb != null && kb.tabKey.wasPressedThisFrame) || In.PadSelect;
            if ((escP || tabP) && Time.frameCount != openFrame && !AnyInputFocused())
            {
                if (app != App.Home && escP) Go(App.Home); else Close();
                return;
            }
            if (NetPlayer.Local == null) { Close(); return; }
            clock.text = "Day " + Meta.I.day + " · " + (8 + (int)(Meta.I.jobTime / 120) % 12) + ":"
                + ((int)(Meta.I.jobTime / 2) % 60).ToString("00");
            rebuildCd -= dt;
            if (rebuildCd <= 0)
            {
                rebuildCd = 0.4f;
                string k = Key(app);
                if (k != pageKey) Rebuild(true);
            }
        }

        bool AnyInputFocused()
        {
            foreach (var f in page.GetComponentsInChildren<TMP_InputField>()) if (f.isFocused) return true;
            return false;
        }

        public void GoPublic(int a) => Go((App)a);
        /// <summary>For tests: the open app ("Home", "Trophies", …).</summary>
        public string AppName => app.ToString();

        public void ScrollTo(float top01)
        {
            if (scroll != null) { Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = top01; }
        }

        public void TrophyTab(int t) { trophyTab = t; Go(App.Trophies); }

        void Go(App a)
        {
            if (a != app) { Sfx.Play(SfxId.Click, 0.4f, 1.2f); dexSel = -1; }
            app = a;
            Rebuild(false);
        }

        string Key(App a)
        {
            var m = Meta.I;
            var w = World.I;
            switch (a)
            {
                case App.Home:
                    return m.Unread + "|" + (m.job != null) + "|" + m.money + "|" + TimeText() + "|" + m.board.Count + "|" + m.Level + "|"
                        + m.PerkPoints + "|" + RadioKey();
                case App.Jobs:
                    return m.board.Count + "|" + m.active + "|" + (m.job != null ? m.job.seed : 0) + "|" + m.Level + "|"
                        + (w != null ? w.locId : -1) + "|" + m.day;
                case App.AquaMart:
                    return m.money / 1 + "|" + m.Level + "|" + m.upgrades.Count + "|" + martCat + "|" + string.Join(",", m.supplies) + "|"
                        + lookPart + string.Join(",", m.look) + "|" + string.Join(",", m.lookOwned);
                case App.FishMart: return m.money + "|" + m.Level + "|" + fishFilter + "|" + m.DexCount(1);
                case App.Dex: return m.DexCount(1) + "|" + m.DexCount(2) + "|" + m.DexCount(3) + "|" + dexSel + "|" + dexFilter;
                case App.Messages: return m.inbox.Count + "|" + m.Unread;
                case App.Bank: return m.money + "|" + m.debt + "|" + m.jobsDone;
                case App.Shop: return m.shopName + "|" + (w != null ? w.tanks.Count + "|" + w.locId : "") + "|" + m.day;
                case App.Crew: return NetPlayer.All.Count + "|" + string.Join(",", NetPlayer.All.Select(p => p.PlayerName));
                case App.Perks: return m.Level + "|" + string.Join(",", m.perks);
                case App.FishBay: return m.day + "|" + m.bayDay + "|" + m.bayBought + "|" + m.money;
                case App.Trophies:
                    return trophyTab + "|" + Trophies.Earned(m) + "|" + string.Join(",", m.stats) + "|" + m.jobsDone + "|" + m.fishSaved
                        + "|" + m.fishSold + "|" + m.fishDied + "|" + m.day + "|" + m.debt + "|" + m.xp;
                case App.Radio: return RadioKey() + "|" + NetPlayer.All.Count;
                case App.Night:
                    return m.day + "|" + Mathf.RoundToInt(m.heat) + "|" + m.hotSold + "|" + m.Level + "|" + (m.job != null) + "|"
                        + (w != null ? w.locId : -1);
            }
            return "";
        }

        void Rebuild(bool keepScroll)
        {
            float sp = keepScroll && scroll != null ? scroll.verticalNormalizedPosition : 1;
            pageKey = Key(app);
            UIKit.Clear(page);
            scroll = null;
            headerBar.gameObject.SetActive(app != App.Home);
            if (app != App.Home)
            {
                var ac = AppColor(app);
                headerBar.color = new Color(ac.r * 0.62f, ac.g * 0.62f, ac.b * 0.62f, 0.94f);
                headerIcon.sprite = IconPainter.Glyph(AppGlyph(app));
                headerBub.Find("GlyphShadow").GetComponent<Image>().sprite = headerIcon.sprite;
                Skin.Grad(headerBub.Find("Disc").GetComponent<Image>(), Color.Lerp(ac, Color.white, 0.3f), ac);
            }
            switch (app)
            {
                case App.Home: BuildHome(); break;
                case App.Jobs: header.text = "JOBS"; BuildJobs(); break;
                case App.AquaMart: header.text = "AQUAMART"; BuildMart(); break;
                case App.FishMart: header.text = "FISHMART"; BuildFishMart(); break;
                case App.Dex: header.text = "FISHDEX"; BuildDex(); break;
                case App.Messages: header.text = "MESSAGES"; BuildMessages(); break;
                case App.Bank: header.text = "BANK"; BuildBank(); break;
                case App.Shop: header.text = "MY SHOP"; BuildShop(); break;
                case App.Crew: header.text = "CREW"; BuildCrew(); break;
                case App.Perks: header.text = "PERKS"; BuildPerks(); break;
                case App.FishBay: header.text = "FISHBAY"; BuildBay(); break;
                case App.Night: header.text = "NIGHT JOBS"; BuildNight(); break;
                case App.Trophies: header.text = "TROPHIES"; BuildTrophies(); break;
                case App.Radio: header.text = "RADIO"; BuildRadio(); break;
            }
            if (scroll != null && keepScroll) { Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = sp; }
        }

        void Cmd(Action<W> f)
        {
            var w = new W();
            f(w);
            if (NetGame.I != null) NetGame.I.Cmd(w.ToArray());
            rebuildCd = 0.15f;
        }

        // ================================================================== pages
        string TimeText() => (8 + (int)(Meta.I.jobTime / 120) % 12) + ":" + ((int)(Meta.I.jobTime / 2) % 60).ToString("00");

        void BuildHome()
        {
            var m = Meta.I;
            // lock-screen style clock
            var clk = UIKit.Text(page, TimeText(), 92, Color.white, UIKit.Title, TextAlignmentOptions.Center, "BigClock");
            clk.rectTransform.At(0.5f, 1, new Vector2(0, 62), new Vector2(520, 100));
            clk.rectTransform.pivot = new Vector2(0.5f, 1);
            var csh = clk.gameObject.AddComponent<Shadow>();
            csh.effectColor = new Color(0, 0, 0.2f, 0.35f);
            csh.effectDistance = new Vector2(0, -4);
            var date = UIKit.Text(page, Weekdays[(Mathf.Max(1, m.day) - 1) % 7] + "  ·  Day " + m.day, 22, new Color(1, 1, 1, 0.9f),
                UIKit.Bold, TextAlignmentOptions.Center, "Date");
            date.rectTransform.At(0.5f, 1, new Vector2(0, -36), new Vector2(520, 30));
            date.rectTransform.pivot = new Vector2(0.5f, 1);
            // widget: shop, money, level and what's on today
            var wg = UIKit.Panel(page, new Color(1, 1, 1, 0.16f), 28, "Widget");
            wg.rectTransform.At(0.5f, 1, new Vector2(0, -78), new Vector2(522, 132));
            wg.rectTransform.pivot = new Vector2(0.5f, 1);
            var wgr = UIKit.Node(wg.transform, "Rim").gameObject.AddComponent<Image>();
            wgr.sprite = Tex.RoundRect(28, 2);
            wgr.type = Image.Type.Sliced;
            wgr.color = new Color(1, 1, 1, 0.22f);
            wgr.raycastTarget = false;
            wgr.rectTransform.Fill();
            T(wg.transform, m.shopName.ToUpper(), 17, new Color(1, 1, 1, 0.8f), 22, 14, 300, 26, UIKit.Title);
            T(wg.transform, UIKit.Money(m.money), 40, Color.white, 22, 36, 300, 50, UIKit.Title);
            var lvl = UIKit.Panel(wg.transform, new Color(1, 1, 1, 0.9f), 14, "Level");
            lvl.rectTransform.At(1, 1, new Vector2(-20, -16), new Vector2(112, 34));
            lvl.rectTransform.pivot = new Vector2(1, 1);
            var lt = UIKit.Text(lvl.transform, "LEVEL " + m.Level, 18, Mats.Hex("4a2a9a"), UIKit.Title, TextAlignmentOptions.Center, "L");
            lt.rectTransform.Fill();
            float xpk = Mathf.Clamp01(m.LevelProgress);
            var xb = LiquidBar.Make(wg.transform, 176, 15, UIKit.Sun, "Xp");
            xb.Rt.At(1, 1, new Vector2(-20, -60), new Vector2(176, 15));
            xb.Set(xpk, UIKit.Sun, true);
            Skin.Glyph(wg.transform, m.job != null ? "van" : m.board.Count > 0 ? "jobs" : "night", UIKit.Sun, 0, 1, new Vector2(20, -93),
                27);
            string today = m.job != null ? m.job.title
                : m.board.Count > 0 ? m.board.Count + " job offer" + (m.board.Count == 1 ? "" : "s") + " waiting"
                : "No jobs today. Sleep for new offers.";
            var td = T(wg.transform, today, 18, new Color(1, 1, 1, 0.95f), 54, 94, 448, 28, UIKit.Bold);
            td.textWrappingMode = TextWrappingModes.NoWrap;
            td.overflowMode = TextOverflowModes.Ellipsis;
            // the app grid
            var grid = UIKit.Node(page, "Grid");
            grid.At(0.5f, 1, new Vector2(0, -232), new Vector2(526, 440));
            grid.pivot = new Vector2(0.5f, 1);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(124, 136);
            gl.spacing = new Vector2(10, 8);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 4;
            foreach (var a in Apps)
            {
                if (a.app == App.Radio) continue;
                var cell = UIKit.Node(grid, a.label);
                var sh = UIKit.Node(cell, "Shadow").gameObject.AddComponent<Image>();
                sh.sprite = IconPainter.SoftRect(26, 14);
                sh.type = Image.Type.Sliced;
                sh.color = new Color(0.05f, 0, 0.2f, 0.4f);
                sh.raycastTarget = false;
                sh.rectTransform.At(0.5f, 1, new Vector2(0, -6), new Vector2(122, 122));
                sh.rectTransform.pivot = new Vector2(0.5f, 1);
                var icon = UIKit.Node(cell, "Icon").gameObject.AddComponent<Image>();
                icon.sprite = IconPainter.Squircle();
                icon.color = Mats.Hex(a.col);
                icon.rectTransform.At(0.5f, 1, new Vector2(0, 0), new Vector2(96, 96));
                icon.rectTransform.pivot = new Vector2(0.5f, 1);
                // a light rim, so the violet ones don't sink into the wallpaper
                var irim = Skin.Img(icon.transform, Tex.RoundRect(27, 3), new Color(1, 1, 1, 0.34f), "Rim", Image.Type.Sliced);
                irim.rectTransform.Fill();
                var btn = icon.gameObject.AddComponent<Button>();
                var cb = btn.colors;
                cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1);
                cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1);
                btn.colors = cb;
                var target = a.app;
                btn.onClick.AddListener(() => Go(target));
                icon.gameObject.AddComponent<UIHover>();
                var g = UIKit.Node(icon.transform, "Glyph").gameObject.AddComponent<Image>();
                g.sprite = IconPainter.Glyph(a.glyph);
                g.raycastTarget = false;
                g.rectTransform.Fill(17, 17, 17, 17);
                var gsh = g.gameObject.AddComponent<Shadow>();
                gsh.effectColor = new Color(0, 0, 0, 0.22f);
                gsh.effectDistance = new Vector2(0, -2.5f);
                var l = UIKit.Text(cell, a.label, 19, Color.white, UIKit.Bold, TextAlignmentOptions.Top, "L");
                l.rectTransform.At(0.5f, 0, new Vector2(0, 0), new Vector2(130, 32));
                l.rectTransform.pivot = new Vector2(0.5f, 0);
                l.outlineWidth = 0.22f;
                l.outlineColor = new Color32(20, 12, 60, 200);
                int badge = a.app == App.Messages ? m.Unread
                    : a.app == App.Jobs && m.job == null ? m.board.Count
                    : a.app == App.Perks ? m.PerkPoints
                    : 0;
                if (badge > 0)
                {
                    var bd = Skin.Bubble(icon.transform, 40, UIKit.Coral, null, "Badge");
                    bd.anchorMin = bd.anchorMax = Vector2.one;
                    bd.anchoredPosition = new Vector2(-6, -6);
                    bd.gameObject.AddComponent<Sway>().Set(9f, 1.2f, badge);
                    var bt = UIKit.Text(bd, badge.ToString(), 20, Color.white, UIKit.Title, TextAlignmentOptions.Center, "N");
                    bt.rectTransform.Fill();
                }
            }
            BuildRadioWidget();
            var hint = KeyText.Make(page, 16, new Color(1, 1, 1, 0.8f), UIKit.Body, TextAlignmentOptions.Center, "Hint");
            hint.Rt.At(0.5f, 0, new Vector2(0, -6), new Vector2(500, 30));
            hint.text = In.Prompt("[TAB] close    [ESC] back");
        }

        RectTransform List(float top = 0)
        {
            var c = UIKit.ScrollList(page, out scroll, 12, 14);
            ((RectTransform)scroll.transform).Fill(0, 0, 0, top);
            return c;
        }

        /// <summary>A list card: paper or colour with an ink edge, or (see-through colours) a pane of dark glass.</summary>
        Image Card(Transform parent, Color c, float h)
        {
            bool glass = c.a < 0.6f;
            if (glass) c = new Color(0.03f, 0.05f, 0.2f, 0.62f);
            var card = UIKit.Panel(parent, c, 22, "Card");
            UIKit.Size(card, h);
            Dress(card, 22, glass);
            return card;
        }

        static void Dress(Image i, int r, bool glass = false)
        {
            var g = i.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, glass ? 0.08f : 0.16f);
            g.low = new Color(0.2f, 0.06f, 0.3f, glass ? 0 : 0.07f);
            if (glass)
            {
                var rim = Skin.Img(i.transform, Tex.RoundRect(r, 2), new Color(0.75f, 0.9f, 1f, 0.26f), "Rim", Image.Type.Sliced);
                rim.rectTransform.Fill();
            }
            else Skin.Frame(i.transform, r);
        }

        /// <summary>The little window an item's picture stands in: pale water with an ink edge.</summary>
        static RectTransform Tile(Transform p, float x, float y, float w, float h, Color? tint = null, int radius = 16)
        {
            var i = UIKit.Panel(p, Color.white, radius, "IconBg");
            i.raycastTarget = false;
            i.rectTransform.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            var c = tint ?? Skin.H("8fd3e6");
            Skin.Grad(i, Color.Lerp(c, Color.white, 0.62f), Color.Lerp(c, Color.white, 0.12f));
            Skin.Frame(i.transform, radius);
            return i.rectTransform;
        }

        static RectTransform Bub(Transform p, string glyph, Color c, float x, float y, float s)
        {
            var b = Skin.Bubble(p, s, c, glyph, "Icon");
            b.anchorMin = b.anchorMax = new Vector2(0, 1);
            b.anchoredPosition = new Vector2(x + s * 0.5f, -y - s * 0.5f);
            return b;
        }

        /// <summary>Text with key caps in it.</summary>
        static KeyText K(Transform p, string s, float size, Color c, float x, float y, float w, float h,
            TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
        {
            var k = KeyText.Make(p, size, c, UIKit.Body, al, "KeyText");
            k.Rt.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            k.text = In.Prompt(s);
            return k;
        }

        /// <summary>One tab of a row; the open one is lit in the app's colour.</summary>
        static void Tab(Transform row, string label, string glyph, bool on, Color accent, Action act, float size = 19)
        {
            UIKit.Button(row, label, act, on ? accent : Skin.H("29356e"), on ? UIKit.Ink : new Color(1, 1, 1, 0.92f), size, "Tab", glyph);
        }

        /// <summary>A tab with its picture above its name (for rows of many).</summary>
        static void IconTab(Transform row, string label, string glyph, bool on, Color accent, Action act)
        {
            var b = UIKit.Button(row, label, act, on ? accent : Skin.H("29356e"), on ? UIKit.Ink : new Color(1, 1, 1, 0.92f), 14, "Tab");
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.font = UIKit.Bold;
            t.rectTransform.Fill(3, 8, 3, 40);
            t.enableAutoSizing = true;
            t.fontSizeMin = 10;
            t.fontSizeMax = 14;
            t.overflowMode = TextOverflowModes.Overflow;
            var g = Skin.Glyph(b.transform, glyph, on ? UIKit.Ink : Color.white, 0.5f, 1, new Vector2(0, -9), 33);
            g.rectTransform.pivot = new Vector2(0.5f, 1);
        }

        TextMeshProUGUI T(Transform p, string s, float size, Color c, float x, float y, float w, float h, TMP_FontAsset f = null,
            TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
        {
            var t = UIKit.Text(p, s, size, c, f ?? UIKit.Body, al);
            t.rectTransform.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        /// <summary>Resize a top-anchored text to its wrapped height; returns that height.</summary>
        static float Fit(TextMeshProUGUI t, float w)
        {
            float h = Mathf.Ceil(t.GetPreferredValues(t.text, w, 0).y) + 2;
            t.rectTransform.sizeDelta = new Vector2(w, h);
            return h;
        }

        Button B(Transform p, string s, Action a, Color bg, float x, float y, float w, float h, float fs = 24, bool right = false,
            string glyph = null)
        {
            var b = UIKit.Button(p, s, a, bg, Color.white, fs, "Button", glyph);
            var rt = (RectTransform)b.transform;
            if (right) rt.At(1, 1, new Vector2(-x, -y), new Vector2(w, h));
            else rt.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            return b;
        }

        // ---------------------------------------------------------------- Jobs
        void BuildJobs()
        {
            var m = Meta.I;
            var w = World.I;
            var list = List();
            if (m.job != null)
            {
                var j = m.job;
                var card = Card(list, Mats.Hex("ff8a2a"),
                    Locations.InTownSite(j.loc) && w != null && (w.locId == 0 || w.locId == j.loc) ? 284
                        : 250);
                T(card.transform, "ACTIVE JOB", 20, UIKit.Ink, 20, 14, 300, 30, UIKit.Title);
                T(card.transform, j.title, 30, Color.white, 20, 42, 480, 80, UIKit.Title).outlineWidth = 0.2f;
                T(card.transform, Locations.Def(j.loc).name + " · " + j.client + "\nPay: <b>" + UIKit.Money(j.pay) + "</b> + bonuses", 21,
                    UIKit.Ink, 20, 118, 490, 70, UIKit.Bold);
                bool atShop = w != null && w.locId == 0;
                bool atJob = w != null && w.locId == j.loc;
                if (atShop) B(card.transform, "QUICK TRAVEL", () =>
                {
                    Cmd(x => x.B(TF.Cmd.Travel).I(1));
                    Close();
                }, UIKit.Navy3, 20, 184, 290, 56, 25, false, "van");
                if (atJob) B(card.transform, "FINISH & GO HOME", () =>
                {
                    Cmd(x => x.B(TF.Cmd.Travel).I(0));
                    Close();
                }, UIKit.Navy3, 20, 184, 310, 56, 23, false, "return");
                if (Locations.InTownSite(j.loc))
                    T(card.transform, atJob ? "...or drive the van back into the shop's driveway."
                        : "Address: <b>" + Locations.Address(j.loc) + "</b> · or drive there in the van", 18, UIKit.Ink, 20, 246, 480, 30,
                        UIKit.Bold);
                B(card.transform, "Cancel", () => Cmd(x => x.B(TF.Cmd.Abandon)), UIKit.Coral, 20, 184, 140, 56, 22, true);
            }
            if (m.board.Count == 0)
            {
                var c = Card(list, new Color(0, 0, 0, 0.3f), 120);
                T(c.transform, "No jobs right now.\nSleep in the back room to get new offers tomorrow.", 22, Color.white, 20, 20, 480, 90);
            }
            for (int i = 0; i < m.board.Count; i++)
            {
                var j = m.board[i];
                if (m.job != null && i == m.active) continue;
                var ld = Locations.Def(j.loc);
                bool locked = ld.level > m.Level;
                var col = j.story ? Mats.Hex("ffd23f") : locked ? Mats.Hex("3a3f5c") : Mats.Hex("f4f1ea");
                var card = Card(list, col, 300);
                Color ink = locked ? new Color(1, 1, 1, 0.7f) : UIKit.Ink;
                T(card.transform, (j.story ? "★ STORY · "
                    : j.Setup
                        ? (j.water == Water.Land ? "<color=#b0642a>✚ NEW " + (j.Viv ? "VIVARIUM" : "TERRARIUM") + "</color> · "
                            : "<color=#1f9a5a>✚ NEW TANK SETUP</color> · ")
                    : "") + ld.name.ToUpper(), 18, j.story ? UIKit.Coral
                        : UIKit.Navy3, 20, 14, 400, 28, UIKit.Title);
                T(card.transform, new string('★', j.stars) + "<color=#00000033>" + new string('★', Mathf.Max(0, 5 - j.stars)) + "</color>",
                    22, UIKit.Coral, 20, 14, 200, 28, UIKit.Bold, TextAlignmentOptions.TopRight).rectTransform.anchoredPosition =
                    new Vector2(300, -14);
                float y = 40;
                var tt = T(card.transform, j.title, 28, ink, 20, y, 490, 40, UIKit.Title);
                y += Fit(tt, 490) + 8;
                var bt = T(card.transform, j.blurb, 18, ink * new Color(1, 1, 1, 0.85f), 20, y, 490, 40);
                y += Fit(bt, 490) + 8;
                // what there is to do, as pictures first
                float ix = 20;
                foreach (int t in Jobs.Order(j))
                {
                    Bub(card.transform, IconPainter.TaskGlyph((Task)t), locked ? Skin.H("59617f")
                        : j.water == Water.Land ? Skin.H("c07a2a")
                        : j.water == Water.Salt ? Skin.H("3f7fd8")
                        : Skin.H("1fae8a"), ix, y, 38);
                    ix += 44;
                }
                y += 46;
                string tasks = "";
                foreach (int t in Jobs.Order(j)) tasks += (tasks.Length > 0 ? " · " : "") + Jobs.TaskShortName(t, j.loc, j.water);
                var tk = T(card.transform,
                    "<b>" + (j.water == Water.Land ? "<color=#b0642a>" + (j.Viv ? "VIVARIUM" : "TERRARIUM") + "</color>"
                        : j.water == Water.Salt ? "<color=#1e7fd8>SALTWATER</color>"
                        : "<color=#1f9a5a>FRESHWATER</color>") + "</b> · " + j.fish + (j.water == Water.Land ? " animals · " : " fish · ")
                        + tasks, 17, ink, 20, y, 490, 40);
                y += Fit(tk, 490) + 10;
                T(card.transform, UIKit.Money(j.pay), 40, locked ? Color.white : Mats.Hex("1f9a5a"), 20, y, 220, 56, UIKit.Title);
                UIKit.Size(card, y + 76);
                int idx = i;
                if (locked)
                    T(card.transform, "Needs level " + ld.level, 22, UIKit.Coral, 20, y + 12, 260, 40, UIKit.Bold,
                        TextAlignmentOptions.TopRight).rectTransform.anchoredPosition = new Vector2(240, -(y + 14));
                else if (m.job == null)
                    B(card.transform, "ACCEPT", () => Cmd(x => x.B(TF.Cmd.AcceptJob).I(idx)), UIKit.Coral, 18, y - 2, 212, 60, 28, true,
                        "check");
            }
        }

        // ---------------------------------------------------------------- AquaMart
        static readonly string[] CatNames = { "Tools", "Gear", "Decor", "Plants", "Supplies", "Setup", "Care", "Interior" };
        static readonly string[] CatGlyphs = { "sponge", "cog", "castle", "weed", "sack", "tank", "food", "wall" },
            SetupGlyphs = { "tank", "gravel", "wall" };
        static readonly ItemCat[] CatOf = { ItemCat.Tool, ItemCat.Equipment, ItemCat.Decor, ItemCat.Plant, ItemCat.Supply, ItemCat.Tank,
            ItemCat.Care, ItemCat.Tank };
        // (0 aquarium, 1 terrarium, 2 vivarium)
        const int InteriorTab = 7, SetupTab = 5;
        int lookPart, setupPart, martKind;
        static readonly string[] SetupNames = { "Tanks & more", "Floors", "Backdrops" };

        void BuildMart()
        {
            var m = Meta.I;
            var tabs = TabRow(8, 72, 5);
            for (int i = 0; i < CatNames.Length; i++)
            {
                int c = i;
                IconTab(tabs, CatNames[i], CatGlyphs[i], martCat == i, UIKit.Aqua, () =>
                {
                    martCat = c;
                    Rebuild(false);
                });
            }
            if (martCat == InteriorTab) { BuildInterior(); return; }
            bool setup = martCat == SetupTab;
            if (setup)
            {
                var sub = TabRow(90);
                for (int i = 0; i < SetupNames.Length; i++)
                {
                    int p = i;
                    Tab(sub, SetupNames[i], SetupGlyphs[i], setupPart == i, UIKit.Sun, () =>
                    {
                        setupPart = p;
                        Rebuild(false);
                    }, 18);
                }
            }
            else
            {
                // what is left on the supply shelf
                var chips = new[] { Chip.Make(page, 34, 17, "sack", UIKit.Sky, null, 260, 0.6f),
                    Chip.Make(page, 34, 17, "cog", UIKit.Sun, null, 260, 0.6f),
                    Chip.Make(page, 34, 17, "food", Skin.Orange, null, 260, 0.6f),
                    Chip.Make(page, 34, 17, "lizard", Skin.H("c98a3a"), null, 260, 0.6f) };
                string[] what = { "Salt", "Parts", "Fish food", "Critter mix" };
                float tw = 24;
                for (int i = 0; i < 4; i++)
                {
                    chips[i].Set(what[i] + " <color=#ffd23f>" + m.supplies[i] + "</color>");
                    tw += chips[i].Width;
                }
                float cx = -tw * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    chips[i].rt.At(0.5f, 1, new Vector2(cx, -89), chips[i].rt.sizeDelta);
                    chips[i].rt.pivot = new Vector2(0, 1);
                    cx += chips[i].Width + 8;
                }
            }
            var cat = CatOf[martCat];
            bool split = cat != ItemCat.Tool && cat != ItemCat.Supply;
            float listAt = setup ? 138 : 128;
            if (split)
            {
                // for the wet ones or for the dry ones
                var kind = TabRow(listAt, 42);
                string[] kn = { "Aquarium", "Terrarium", "Vivarium" }, kg = { "fish", "lizard", "drop" };
                var kc = new[] { UIKit.Sky, Skin.H("e0a24a"), Skin.H("4fc49a") };
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    Tab(kind, kn[i], kg[i], martKind == i, kc[i], () => { martKind = k; Rebuild(false); }, 18);
                }
                listAt += 48;
            }
            var list = List(listAt);
            var items = ItemDB.All.Where(d => d.cat == cat && !d.hidden).OrderBy(d => d.rep).ThenBy(d => d.price).ToList();
            if (setup) items = items.Where(d => (d.backdrop >= 0 ? 2 : d.substrate >= 0 ? 1 : 0) == setupPart).ToList();
            // (what grows and stands in a terrarium fits a vivarium too: only things of its own are listed there, plus lamps, floors and
            // walls)
            if (split)
                items = items.Where(
                    d => martKind == 2
                        ? d.viv || d.land
                            && (cat == ItemCat.Equipment || cat != ItemCat.Decor && cat != ItemCat.Plant && !(setup && setupPart == 0))
                        : d.land == (martKind == 1) && !d.viv || setup && setupPart == 0 && d.cat == ItemCat.Tank && d.model != PM.TankBox)
                    .OrderBy(d => d.viv ? 0 : martKind > 0 && !d.land ? 2 : 1).ToList(); // (shelves and tables are for both)
            if (cat == ItemCat.Tool) items = items.Where(d => d.tier > 1 || d.tool == ToolId.Washer).ToList();
            foreach (var d in items)
            {
                bool owned = cat == ItemCat.Tool && m.upgrades.Contains(d.id);
                bool locked = d.rep > m.Level;
                var fx = d.cat == ItemCat.Plant ? Plants.Fx(d.model) : PlantFx.None;
                float dn;
                var card = Card(list, locked ? Mats.Hex("3a3f5c") : Mats.Hex("f4f1ea"), 150);
                var iconBg = Tile(card.transform, 13, 13, 124, 124, locked ? Skin.H("6a7398") : (Color?)null);
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.texture = Icons.Item(d);
                ri.raycastTarget = false;
                if (locked) ri.color = new Color(0, 0, 0, 0.6f);
                Color ink = locked ? Color.white : UIKit.Ink;
                string extra = d.cat == ItemCat.Equipment ? " <color=#1e7fd8>(" + ItemDB.EquipName(d) + " · Mk" + d.tier + ")</color>"
                    : d.water == Water.Salt ? " <color=#1e7fd8>(salt)</color>"
                    : d.water == Water.Fresh ? " <color=#1f9a5a>(fresh)</color>"
                    : "";
                T(card.transform, d.name + extra, 22, ink, 150, 12, 360, 34, UIKit.Title);
                string pdesc = d.desc ?? "";
                if (fx != PlantFx.None)
                    pdesc += "\n<color=#" + (locked ? "8cff5a" : "1f8a4a") + "><b>" + Plants.Desc(fx, d.land) + "</b></color>";
                // (a long text makes a taller card)
                dn = Mathf.Max(0,
                    Mathf.Ceil(Fit(T(card.transform, pdesc, 16, ink * new Color(1, 1, 1, 0.8f), 150, 44, 360, 60), 360)) - 54);
                if (dn > 0) UIKit.Size(card, 150 + dn);
                int price = m.Price(d.price);
                string priceTxt = owned ? "<color=#1f9a5a>OWNED</color>"
                    : locked ? "<color=#ff5a5f>LVL " + d.rep + "</color>"
                    : UIKit.Money(price) + (price < d.price ? " <size=60%><color=#8890b0><s>" + UIKit.Money(d.price) + "</s></color></size>"
                        : "");
                T(card.transform, priceTxt, 28, locked ? Color.white : Mats.Hex("1f9a5a"), 150, 102 + dn, 180, 40, UIKit.Title);
                if (!owned && !locked)
                {
                    int id = d.id;
                    bool afford = m.money >= price;
                    B(card.transform, "BUY", () => Cmd(x => x.B(TF.Cmd.Buy).I(id).I(1)), afford ? UIKit.Coral
                        : new Color(0.5f, 0.5f, 0.55f), 14, 92 + dn, 116, 48, 24, true);
                    if (cat == ItemCat.Supply && m.money >= price * 5)
                        B(card.transform, "x5", () => Cmd(x => x.B(TF.Cmd.Buy).I(id).I(5)), UIKit.Navy3, 138, 92 + dn, 70, 48, 22, true);
                }
            }
            var note = Card(list, new Color(0, 0, 0, 0.25f), 80);
            K(note.transform,
                World.I != null && World.I.locId == 0 ? "Orders are delivered to the package spot by the door. [F] opens packages."
                    : "Orders made on a job arrive at your shop when you get back.", 18, Color.white, 16, 12, 500, 60);
        }

        /// <summary>For tests: open AquaMart at a tab.</summary>
        public void TestFishMart(int filter) { fishFilter = filter; GoPublic((int)App.FishMart); }

        public void TestDex(int sel, int filter = 0)
        {
            dexSel = sel;
            dexFilter = filter;
            GoPublic((int)App.Dex);
            dexSel = sel;
            Rebuild(false);
        }

        public void TestMart(int cat, int part = 0, bool land = false, bool viv = false)
        {
            martCat = cat;
            martKind = viv ? 2 : land ? 1 : 0;
            if (cat == SetupTab) setupPart = part; else lookPart = part;
            GoPublic((int)App.AquaMart);
        }

        RectTransform TabRow(float y, float h = 44, float gap = 6)
        {
            var tabs = UIKit.Node(page, "Tabs");
            tabs.anchorMin = new Vector2(0, 1);
            tabs.anchorMax = new Vector2(1, 1);
            tabs.pivot = new Vector2(0.5f, 1);
            tabs.sizeDelta = new Vector2(-24, h);
            tabs.anchoredPosition = new Vector2(0, -y);
            var hl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = gap;
            hl.childControlWidth = true;
            hl.childForceExpandWidth = true;
            hl.childControlHeight = true;
            return tabs;
        }

        /// <summary>Wallpapers and floors for the shop and the workshop behind it: buy once, change as often as you like.</summary>
        void BuildInterior()
        {
            var m = Meta.I;
            var sub = TabRow(90);
            for (int i = 0; i < ShopLooks.Parts; i++)
            {
                int p = i;
                Tab(sub, ShopLooks.PartNames[i], null, lookPart == i, UIKit.Sun, () =>
                {
                    lookPart = p;
                    Rebuild(false);
                }, 18);
            }
            var list = List(138);
            var all = ShopLooks.All[lookPart];
            for (int i = 0; i < all.Length; i++)
            {
                var l = all[i];
                int idx = i, part = lookPart;
                bool own = (m.lookOwned[part] & (1 << i)) != 0, on = m.look[part] == i, locked = !own && l.level > m.Level;
                var card = Card(list, locked ? Mats.Hex("3a3f5c") : on ? Mats.Hex("d9f7e4") : Mats.Hex("f4f1ea"), 150);
                var frame = UIKit.Panel(card.transform, UIKit.Ink, 10, "Frame");
                frame.rectTransform.At(0, 1, new Vector2(12, -12), new Vector2(126, 126));
                var ri = UIKit.Node(frame.transform, "Swatch").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(4, 4, 4, 4);
                ri.texture = ShopLooks.Swatch(part, i);
                ri.raycastTarget = false;
                if (on)
                {
                    var ck = Bub(card.transform, "check", Skin.Mint, 104, 6, 40);
                    ck.gameObject.AddComponent<Sway>().Set(6f, 1f, 0);
                }
                if (l.motif == Motif.None) ri.uvRect = new Rect(0, 0, 1.3f, 1.3f);
                if (locked) ri.color = new Color(0.55f, 0.55f, 0.65f, 1f);
                Color ink = locked ? Color.white : UIKit.Ink;
                T(card.transform, l.name, 24, ink, 152, 12, 360, 34, UIKit.Title);
                T(card.transform, l.desc, 17, ink * new Color(1, 1, 1, 0.8f), 152, 46, 350, 54);
                int price = m.Price(l.price);
                T(card.transform, on ? "<color=#1f9a5a>IT'S UP</color>"
                    : own ? "<color=#1f9a5a>OWNED</color>"
                    : locked ? "<color=#ff8a8f>LVL " + l.level + "</color>"
                    : UIKit.Money(price), 28, Mats.Hex("1f9a5a"), 152, 102, 200, 40, UIKit.Title);
                if (!on && !locked)
                    B(card.transform, own ? "PUT UP" : "BUY", () => Cmd(x => x.B(TF.Cmd.Look).B((byte)part).B((byte)idx)), own ? UIKit.Navy3
                        : m.money >= price ? UIKit.Coral
                        : new Color(0.5f, 0.5f, 0.55f), 14, 98, 120, 44, 22, true);
            }
        }

        // ---------------------------------------------------------------- FishMart
        void BuildFishMart()
        {
            var m = Meta.I;
            var tabs = TabRow(8, 50);
            string[] f = { "Fresh", "Salt", "Terrarium", "Oddities" }, fg = { "drop", "coral", "lizard", "skull" };
            int[] fi = { 0, 1, 3, 2 };
            for (int i = 0; i < f.Length; i++)
            {
                int c = fi[i];
                Tab(tabs, f[i], fg[i], fishFilter == c, c == 3 ? Skin.H("e0a24a") : UIKit.Sky, () =>
                {
                    fishFilter = c;
                    Rebuild(false);
                }, 15.5f);
            }
            K(page, fishFilter == 3 ? "They arrive in a box at the shop. Hold it at a terrarium: [E]."
                : "Fish arrive in a bag at the shop. Hold it, look at a tank and press [E].", 16.5f, new Color(1, 1, 1, 0.9f), 12, 64, 540,
                34, TextAlignmentOptions.Center);
            var list = List(98);
            int lvl = m.Level;
            int maxR = lvl >= 8 ? 3 : lvl >= 5 ? 2 : lvl >= 3 ? 1 : 0;
            var all = FishDB.All.Where(s =>
            {
                bool odd = s.cat != FishCat.Normal;
                if (fishFilter == 2) { if (!odd) return false; }
                else
                {
                    if (odd || s.critter != null != (fishFilter == 3)) return false;
                    if (fishFilter == 0 && s.water == Water.Salt) return false;
                    if (fishFilter == 1 && s.water != Water.Salt) return false;
                }
                if (s.rarity == Rarity.Legendary) return false;
                return (int)s.rarity <= maxR || m.dex[s.id] >= 2;
            }).OrderBy(s => s.rarity).ThenBy(s => s.price).ToList();
            if (all.Count == 0)
            {
                var c = Card(list, new Color(0, 0, 0, 0.3f), 100);
                T(c.transform, "Nothing in stock yet. Catch odd fish on jobs to unlock them here!", 20, Color.white, 16, 16, 500, 80);
            }
            foreach (var s in all)
            {
                float dn = s.critter != null ? 18 : 0; // (one line more: the climate and the menu)
                var card = Card(list, Mats.Hex("f4f1ea"), 130 + dn);
                var iconBg = Tile(card.transform, 13, 13 + dn * 0.5f, 154, 104, UIKit.RarityColor(s.rarity));
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.texture = Icons.Fish(s);
                ri.raycastTarget = false;
                T(card.transform, s.name, 23, UIKit.Ink, 180, 10, 330, 34, UIKit.Title);
                T(card.transform, "<color=#" + UIKit.Hex(UIKit.RarityColor(s.rarity) * 0.75f) + "><b>" + s.rarity + "</b></color> · "
                    + (s.critter != null ? s.critter.BiomeName
                        : s.water == Water.Salt ? "Salt"
                        : s.water == Water.Brackish ? "Brackish"
                        : "Fresh") + (s.cat != FishCat.Normal ? " · " + s.cat : ""), 17, UIKit.Ink, 180, 42, 330, 26);
                if (s.critter != null)
                    T(card.transform,
                        s.critter.Climate + " · "
                            + (s.critter.pool != Water.None ? "<b><color=#1f7a8a>" + s.critter.PoolName + "</color></b>"
                                : s.critter.DietName.ToLowerInvariant()), 14, UIKit.Navy3, 180, 65, 340, 22);
                int sprice = m.Price(s.price);
                T(card.transform, UIKit.Money(sprice), 28, Mats.Hex("1f9a5a"), 180, 76 + dn, 160, 40, UIKit.Title);
                int id = s.id;
                B(card.transform, "BUY", () => Cmd(x => x.B(TF.Cmd.BuyFish).I(id).I(1)), m.money >= sprice ? UIKit.Coral
                    : new Color(0.5f, 0.5f, 0.55f), 14, 70 + dn, 104, 48, 23, true);
                if (m.money >= sprice * 3)
                    B(card.transform, "x3", () => Cmd(x => x.B(TF.Cmd.BuyFish).I(id).I(3)), UIKit.Navy3, 126, 70 + dn, 66, 48, 22, true);
            }
        }

        // ---------------------------------------------------------------- Fishdex
        void BuildDex()
        {
            var m = Meta.I;
            int seen = m.DexCount(1), caught = m.DexCount(2), owned = m.DexCount(3);
            var top = UIKit.Text(page, "Seen <b>" + seen + "</b> · Caught <b>" + caught + "</b> · <color=#ffd040>Collected <b>" + owned
                + "</b></color> / " + FishDB.Count, 22, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Top");
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.sizeDelta = new Vector2(0, 36);
            top.rectTransform.anchoredPosition = new Vector2(0, -6);
            if (dexSel >= 0)
            {
                var s = FishDB.Get(dexSel);
                var card = UIKit.Panel(page, Mats.Hex("f4f1ea"), 24, "Detail");
                card.rectTransform.Fill(14, 14, 14, 50);
                Dress(card, 24);
                var iconBg = Tile(card.transform, 18, 18, 500, 300, UIKit.RarityColor(s.rarity), 20);
                var life = UIKit.Node(iconBg, "Life");
                life.Fill(6, 6, 6, 6);
                life.gameObject.AddComponent<RectMask2D>();
                Skin.Life(life, 488, 288, 9, 0, 0.55f);
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(8, 8, 8, 8);
                ri.texture = Icons.Fish(s, 480, 300);
                ri.raycastTarget = false;
                T(card.transform, s.name, 34, UIKit.Ink, 24, 326, 480, 46, UIKit.Title);
                T(card.transform, "<i>" + s.latin + "</i>", 19, UIKit.Navy3, 24, 370, 480, 30);
                T(card.transform, "<color=#" + UIKit.Hex(UIKit.RarityColor(s.rarity) * 0.75f) + "><b>" + s.rarity.ToString().ToUpper()
                    + "</b></color>  ·  " + (s.critter != null ? s.critter.BiomeName
                        : s.water == Water.Salt ? "Saltwater"
                        : s.water == Water.Brackish ? "Brackish"
                        : "Freshwater") + "  ·  " + s.cat + "  ·  ~" + Mathf.RoundToInt(s.length * 100) + " cm  ·  " + UIKit.Money(s.price),
                    19, UIKit.Ink, 24, 402, 480, 56, UIKit.Bold);
                int dst = m.dex[s.id];
                string status = dst >= 3 ? "<color=#1f8a4a><b>COLLECTED</b></color> - it has lived in your shop."
                    : dst == 2 ? "<color=#c07a10><b>CAUGHT</b></color> on a job. Keep one in your shop to collect it."
                    : "<color=#5a6478><b>SEEN</b></color> only. Catch one and bring it home.";
                T(card.transform, status, 18, UIKit.Ink, 24, 458, 490, 30);
                T(card.transform,
                    s.desc + (s.critter == null ? ""
                        : "\n\n<color=#b0642a><b>Home</b></color>  " + s.critter.Climate
                            + (s.critter.bask > 0 ? ", " + Mathf.RoundToInt(s.critter.bask) + " °C under the lamp" : "")
                            + (s.critter.pool != Water.None
                                ? "\n<color=#1f7a8a><b>Needs</b></color>  a vivarium with a " + s.critter.PoolName
                                : "") + "\n<color=#b0642a><b>Food</b></color>  " + s.critter.DietName
                            + (s.critter.climbs ? "   <color=#b0642a><b>Likes</b></color>  to climb" : "")), 20, UIKit.Ink, 24, 492, 480,
                    240);
                B(card.transform, "BACK", () =>
                {
                    dexSel = -1;
                    Rebuild(true);
                }, UIKit.Navy3, 20, 0, 150, 50, 24, false, "left").transform.GetComponent<RectTransform>()
                    .At(0.5f, 0, new Vector2(0, 20), new Vector2(190, 58));
                return;
            }
            var dt = TabRow(42, 42);
            string[] dn = { "Everyone", "Aquarium", "Terrarium" }, dg = { "dex", "fish", "lizard" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Tab(dt, dn[i], dg[i], dexFilter == i, i == 2 ? Skin.H("e0a24a") : UIKit.Sky, () =>
                {
                    dexFilter = k;
                    Rebuild(false);
                }, 18);
            }
            var c = UIKit.ScrollList(page, out scroll, 10, 12);
            ((RectTransform)scroll.transform).Fill(0, 0, 0, 90);
            var gridGo = UIKit.Node(c, "Grid");
            var gl = gridGo.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(166, 150);
            gl.spacing = new Vector2(8, 8);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            gl.childAlignment = TextAnchor.UpperCenter;
            var fit = gridGo.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach (var s in FishDB.All)
            {
                if (dexFilter != 0 && s.critter != null != (dexFilter == 2)) continue;
                int st = m.dex[s.id];
                var cell = UIKit.Panel(gridGo, st == 0 ? new Color(0, 0, 0, 0.35f)
                    : UIKit.RarityColor(s.rarity) * new Color(1, 1, 1, st >= 3 ? 0.9f : st == 2 ? 0.6f : 0.4f), 16, "Cell");
                Dress(cell, 16, st == 0);
                var ri = UIKit.Node(cell.transform, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(6, 34, 6, 6);
                ri.texture = Icons.Fish(s);
                ri.raycastTarget = false;
                ri.color = st == 0 ? new Color(0, 0, 0, 0.85f) : st == 1 ? new Color(0.55f, 0.6f, 0.7f, 1) : Color.white;
                var l = UIKit.Text(cell.transform, st == 0 ? "???"
                    : s.name, 16, st >= 3 ? UIKit.Ink : Color.white, UIKit.Bold, TextAlignmentOptions.Center, "N");
                l.rectTransform.anchorMin = new Vector2(0, 0);
                l.rectTransform.anchorMax = new Vector2(1, 0);
                l.rectTransform.pivot = new Vector2(0.5f, 0);
                l.rectTransform.sizeDelta = new Vector2(-8, 34);
                l.rectTransform.anchoredPosition = new Vector2(0, 2);
                l.textWrappingMode = TextWrappingModes.NoWrap;
                l.overflowMode = TextOverflowModes.Ellipsis;
                var num = UIKit.Text(cell.transform, "#" + (s.id + 1).ToString("000"), 13, new Color(1, 1, 1, 0.7f), UIKit.Bold,
                    TextAlignmentOptions.TopLeft, "Num");
                num.rectTransform.Fill(8, 0, 0, 4);
                if (st >= 2)
                {
                    // collected = gold star, caught on a job (not home yet) = outlined star
                    var badge = UIKit.Text(cell.transform, st >= 3 ? "★" : "☆", 22, st >= 3 ? UIKit.Sun : new Color(1, 1, 1, 0.75f),
                        UIKit.Bold, TextAlignmentOptions.TopRight, "Badge");
                    badge.rectTransform.Fill(0, 8, 2, 4);
                    badge.outlineWidth = 0.2f;
                    badge.outlineColor = new Color32(20, 20, 40, 255);
                }
                if (st >= 1)
                {
                    var b = cell.gameObject.AddComponent<Button>();
                    int id = s.id;
                    b.onClick.AddListener(() =>
                    {
                        dexSel = id;
                        Sfx.Play(SfxId.Click, 0.4f);
                        Rebuild(false);
                    });
                    cell.gameObject.AddComponent<UIHover>();
                }
            }
        }

        // ---------------------------------------------------------------- Messages
        void BuildMessages()
        {
            var m = Meta.I;
            if (m.Unread > 0) Cmd(x => x.B(TF.Cmd.ReadMsg));
            var list = List();
            if (m.inbox.Count == 0)
            {
                var c = Card(list, new Color(0, 0, 0, 0.3f), 80);
                T(c.transform, "No messages.", 22, Color.white, 20, 20, 400, 40);
            }
            foreach (var msg in m.inbox)
            {
                var text = msg.text;
                var col = msg.from.Contains("Gillbert") || msg.from.Contains("AquaCorp") ? Mats.Hex("ffd9d9")
                    : msg.from.Contains("Barnaby") ? Mats.Hex("fff1c2")
                    : Mats.Hex("e8f4ff");
                var card = Card(list, col, 100);
                var body = K(card.transform, text, 20, UIKit.Ink, 20, 72, 490, 40);
                body.hold = Skin.H("c8480a");
                float h = body.Preferred(490).y;
                body.Rt.sizeDelta = new Vector2(490, h + 4);
                UIKit.Size(card, h + 90);
                var (sg, sc) = Sender(msg.from);
                var av = Bub(card.transform, sg, Mats.Hex(sc), 14, 12, 50);
                if (!msg.read)
                {
                    var nb = Skin.Bubble(av, 20, UIKit.Coral, null, "New");
                    nb.anchorMin = nb.anchorMax = Vector2.one;
                    nb.anchoredPosition = new Vector2(-4, -4);
                }
                OneLine(T(card.transform, msg.from, 22, UIKit.Navy, 76, 12, 350, 30, UIKit.Title));
                T(card.transform, "Day " + msg.day, 16, UIKit.Navy3, 76, 40, 200, 24, UIKit.Bold);
            }
        }

        static (string glyph, string col) Sender(string from)
        {
            if (from.Contains("AquaCorp")) return ("bank", "d8364a");
            if (from.Contains("Barnaby")) return ("heart", "ff9a1a");
            if (from.Contains("Scales")) return ("lizard", "5a8a3a");
            if (from.Contains("Haddock")) return ("bang", "3a5ad8");
            if (from.Contains("AquaMart")) return ("mart", "1fc9bb");
            if (from.Contains("Glass Act")) return ("tank", "3a9cff");
            if (from.Contains("Dispatch")) return ("radio", "ff8a2a");
            if (from.Contains("Kraken")) return ("skull", "7a3cff");
            if (from.Contains("Moss")) return ("leaf", "2fae5a");
            if (from.Contains("Marlow")) return ("fish", "2a8ad8");
            if (from.Contains("Coral")) return ("coral", "ff5a8a");
            if (from.Contains("Castellane")) return ("castle", "a050d8");
            return ("user", "5a6ab0");
        }

        // ---------------------------------------------------------------- Bank
        void BuildBank()
        {
            var m = Meta.I;
            var list = List();
            var card = Card(list, Mats.Hex("1f9a5a"), 170);
            T(card.transform, "BALANCE", 20, new Color(1, 1, 1, 0.8f), 20, 14, 300, 30, UIKit.Title);
            T(card.transform, UIKit.Money(m.money), 64, Color.white, 20, 40, 480, 80, UIKit.Title).outlineWidth = 0.15f;
            T(card.transform, "Level " + m.Level + " · " + m.xp + " XP", 20, Color.white, 20, 124, 480, 30, UIKit.Bold);
            Bub(card.transform, "coin", UIKit.Sun, 424, 34, 88).gameObject.AddComponent<Sway>().Set(7f, 0.6f, 0);
            var debt = Card(list, Mats.Hex("d8364a"), m.debt > 0 ? 260 : 150);
            T(debt.transform, "DEBT TO AQUACORP", 20, new Color(1, 1, 1, 0.85f), 20, 14, 400, 30, UIKit.Title);
            T(debt.transform, m.debt > 0 ? UIKit.Money(m.debt) : "PAID OFF! ♥", 54, Color.white, 20, 40, 480, 70, UIKit.Title);
            if (m.debt > 0)
            {
                float paid = 1 - m.debt / 25000f;
                Bar(debt.transform, paid, UIKit.Sun, 20, 114, 490, 22);
                T(debt.transform, Mathf.RoundToInt(paid * 100) + "% paid", 18, Color.white, 20, 138, 300, 28, UIKit.Bold);
                int[] amounts = { 100, 500, 1000, 5000 };
                float x = 20;
                foreach (var a in amounts)
                {
                    int amt = a;
                    bool ok = m.money >= a;
                    B(debt.transform, "$" + (a >= 1000 ? a / 1000 + "K" : a.ToString()), () => Cmd(w => w.B(TF.Cmd.PayDebt).I(amt)),
                        ok ? UIKit.Navy3 : Skin.H("8a3a4c"), x, 180, 114, 58, 26);
                    x += 122;
                }
            }
            var stats = Card(list, new Color(0, 0, 0, 0.3f), 250);
            T(stats.transform, "CAREER", 20, UIKit.Sun, 20, 14, 400, 30, UIKit.Title);
            T(stats.transform,
                "Jobs done: <b>" + m.jobsDone + "</b>\nFish saved: <b>" + m.fishSaved + "</b>\nFish sold: <b>" + m.fishSold
                    + "</b>\nFish \"borrowed\": <b>" + m.fishStolen + "</b>   Caught stealing: <b>" + m.timesCaught + "</b>\nFish lost: <b>"
                    + m.fishDied + "</b>",
                21, Color.white, 20, 46, 490, 200);
        }

        // ---------------------------------------------------------------- Shop
        void BuildShop()
        {
            var m = Meta.I;
            var w = World.I;
            var list = List();
            var card = Card(list, Mats.Hex("ff4fa0"), 200);
            T(card.transform, "SHOP NAME", 20, new Color(1, 1, 1, 0.85f), 20, 14, 400, 30, UIKit.Title);
            var input = UIKit.Input(card.transform, m.shopName, 26, 28);
            ((RectTransform)input.transform).At(0, 1, new Vector2(20, -50), new Vector2(490, 56));
            input.text = m.shopName;
            B(card.transform, "RENAME", () =>
            {
                var n = input.text;
                if (!string.IsNullOrWhiteSpace(n)) Cmd(x => x.B(TF.Cmd.RenameShop).Str(n));
            }, UIKit.Navy3, 20, 122, 220, 58, 25, false, "check");
            if (w != null && w.locId == 0)
            {
                var sleep = Card(list, Mats.Hex("3a2f6c"), 170);
                T(sleep.transform, "END THE DAY", 20, UIKit.Sun, 20, 14, 400, 30, UIKit.Title);
                T(sleep.transform, "Customers buy fish overnight, tanks get a bit dirty, new jobs appear.", 19, Color.white, 20, 46, 490,
                    56);
                B(sleep.transform, "SLEEP", () =>
                {
                    Cmd(x => x.B(TF.Cmd.Sleep));
                    Close();
                }, UIKit.Purple, 20, 102, 220, 56, 26, false, "night");
                foreach (var t in w.tanks.Values)
                {
                    if (!t.shop) continue;
                    int n = w.CountFish(FC.Tank, t.id);
                    var tc = Card(list, Mats.Hex("f4f1ea"), 130);
                    T(tc.transform, TankLabel(t.v.spec) + " #" + (t.id + 1), 22, UIKit.Ink, 20, 12, 400, 32, UIKit.Title);
                    if (t.Land)
                        T(tc.transform,
                            n + (n == 1 ? " animal · " : " animals · ") + (t.Viv ? "Pool " + Mathf.RoundToInt(t.level * 100) + "% · " : "")
                                + Mathf.RoundToInt(t.temp) + " °C, " + Mathf.RoundToInt(t.hum) + "% damp · Glass "
                                + Mathf.RoundToInt((t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 50) + "% clean"
                                + (w.Mess(t.id) > 0 ? " · " + w.Mess(t.id) + " to pick up" : ""), 17, UIKit.Navy3, 20, 46, 490, 50);
                    else T(tc.transform, n + " fish · " + (t.type == Water.Salt ? "Salt" : t.type == Water.Brackish ? "Brackish" : "Fresh")
                        + " · Glass " + Mathf.RoundToInt((t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 50) + "% clean · Water "
                        + Mathf.RoundToInt(t.level * 100) + "%", 17, UIKit.Navy3, 20, 46, 490, 50);
                    int tid = t.id;
                    B(tc.transform, "Sell tank", () => Cmd(x => x.B(TF.Cmd.SellTank).I(tid)), UIKit.Coral, 14, 74, 170, 46, 20, true,
                        "coin");
                }
            }
            var help = Card(list, new Color(0, 0, 0, 0.3f), 280);
            T(help.transform, "HOW THE SHOP WORKS", 20, UIKit.Sun, 20, 14, 400, 30, UIKit.Title);
            T(help.transform,
                "• Shoppers buy fish from clean, pretty tanks with clear water.\n• Dirty glass or murky water = angry reviews.\n• Fix broken gear on the <b>repair bench</b> in the back and resell or install it.\n• Buy new tanks in AquaMart > Setup.\n• Terrariums need a lamp, the right damp and someone who picks up the droppings.\n• A vivarium has a pool as well: fill it, hang in a pump, and mix animals that get along. Three happy kinds sell best.",
                18, Color.white, 20, 46, 490, 230);
        }

        static string TankLabel(TankSpec s)
        {
            float l = s.size.x * s.size.y * s.size.z * 1000f;
            if (s.water == Water.Land)
                return (s.viv > 0 ? "Vivarium · " : "Terrarium · ") + Mathf.RoundToInt(s.size.x * 100) + "x"
                    + Mathf.RoundToInt(s.size.y * 100) + "x" + Mathf.RoundToInt(s.size.z * 100) + " cm";
            string kind = s.water == Water.Salt ? "Reef tank" : "Tank";
            return kind + " · " + Mathf.RoundToInt(l) + " L";
        }

        // ---------------------------------------------------------------- Crew
        // ---------------------------------------------------------------- Perks
        void BuildPerks()
        {
            var m = Meta.I;
            var top = UIKit.Panel(page, m.PerkPoints > 0 ? Mats.Hex("ffb020") : Skin.H("29356e"), 18, "Points");
            Dress(top, 18);
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.sizeDelta = new Vector2(-24, 64);
            top.rectTransform.anchoredPosition = new Vector2(0, -8);
            var tt = UIKit.Text(top.transform,
                m.PerkPoints > 0 ? "<b>" + m.PerkPoints + "</b> perk point" + (m.PerkPoints == 1 ? "" : "s") + " to spend!"
                    : "No points left. Level up for more!", 26,
                m.PerkPoints > 0 ? UIKit.Ink : Color.white, UIKit.Title, TextAlignmentOptions.Center, "T");
            tt.rectTransform.Fill(10, 0, 10, 18);
            var ts = UIKit.Text(top.transform, "Level " + m.Level + " · one point per level", 16,
                m.PerkPoints > 0 ? new Color(0.05f, 0.06f, 0.12f, 0.75f)
                    : new Color(1, 1, 1, 0.7f), UIKit.Body, TextAlignmentOptions.Center, "S");
            ts.rectTransform.Fill(10, 36, 10, 2);
            var list = List(82);
            foreach (var d in Perks.All)
            {
                int rank = m.Rank(d.id);
                bool maxed = rank >= d.max;
                int need = Perks.LevelFor(d, rank);
                bool levelOk = m.Level >= need;
                var card = Card(list, maxed ? Mats.Hex("e8f8ec") : Mats.Hex("f4f1ea"), 128);
                var ic = UIKit.Panel(card.transform, Mats.Hex(d.col), 18, "Icon");
                ic.rectTransform.At(0, 1, new Vector2(12, -12), new Vector2(84, 84));
                Skin.Candy(ic, 18);
                var g = UIKit.Text(ic.transform, d.glyph, 46, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "G");
                g.rectTransform.Fill();
                g.outlineWidth = 0.2f;
                g.outlineColor = new Color32(11, 15, 31, 255);
                // rank pips under the icon
                string pips = "";
                for (int i = 0; i < d.max; i++) pips += i < rank ? "<color=#ffb020>●</color>" : "<color=#b8b4aa>●</color>";
                T(card.transform, pips, 22, UIKit.Ink, 12, 98, 84, 26, UIKit.Bold, TextAlignmentOptions.Center);
                T(card.transform, d.name, 24, UIKit.Ink, 110, 10, 300, 34, UIKit.Title);
                T(card.transform, d.desc, 17, new Color(0.05f, 0.06f, 0.12f, 0.85f), 110, 42, 290, 60);
                string state = maxed ? "<color=#1f9a5a><b>MAXED</b></color>"
                    : !levelOk ? "<color=#ff5a5f>Rank " + (rank + 1) + " at level " + need + "</color>"
                    : "Rank " + (rank + 1) + " of " + d.max;
                T(card.transform, state, 16, UIKit.Ink, 110, 100, 300, 24);
                if (!maxed)
                {
                    var perk = d.id;
                    bool can = levelOk && m.PerkPoints > 0;
                    var pb = B(card.transform, "", () => Cmd(x => x.B(TF.Cmd.Perk).B((byte)perk)), can ? UIKit.Coral
                        : new Color(0.5f, 0.5f, 0.55f), 14, 32, 68, 64, 38, true);
                    Skin.Glyph(pb.transform, "plus", Color.white, 0.5f, 0.5f, new Vector2(0, 2), 34).rectTransform.pivot =
                        Vector2.one * 0.5f;
                }
            }
        }

        // ---------------------------------------------------------------- Trophies
        int trophyTab;
        void BuildTrophies()
        {
            var m = Meta.I;
            var tabs = TabRow(8, 50);
            Tab(tabs, "Trophies", "trophy", trophyTab == 0, Mats.Hex("ffc21f"), () =>
            {
                trophyTab = 0;
                Rebuild(false);
            }, 21);
            Tab(tabs, "Career stats", "jobs", trophyTab == 1, Mats.Hex("ffc21f"), () =>
            {
                trophyTab = 1;
                Rebuild(false);
            }, 21);
            var list = List(64);
            if (trophyTab == 1) { BuildStats(list, m); return; }

            // summary: how many tiers, and how many trophies reached each medal
            int earned = Trophies.Earned(m);
            var perTier = new int[3];
            foreach (var d in Trophies.All)
            {
                int t = Trophies.Tier(d, m);
                for (int k = 0; k < t; k++) perTier[k]++;
            }
            var sum = Card(list, Mats.Hex("2a2350"), 142);
            T(sum.transform, earned + "<size=60%><color=#b0a8e0> / " + Trophies.Max + "</color></size>", 52, Color.white, 22, 10, 260, 64,
                UIKit.Title);
            T(sum.transform, "medals earned by the crew", 17, new Color(1, 1, 1, 0.7f), 24, 70, 260, 24);
            for (int k = 0; k < 3; k++)
            {
                var md = Skin.Bubble(sum.transform, 66, Mats.Hex(Trophies.TierCols[k]), null, Trophies.TierNames[k]);
                md.anchorMin = md.anchorMax = Vector2.one;
                md.anchoredPosition = new Vector2(-53 - (2 - k) * 76, -49);
                var mt = UIKit.Text(md.transform, perTier[k].ToString(), 28, UIKit.Ink, UIKit.Title, TextAlignmentOptions.Center, "N");
                mt.rectTransform.Fill();
                var ml = UIKit.Text(sum.transform, Trophies.TierNames[k], 14, new Color(1, 1, 1, 0.75f), UIKit.Bold,
                    TextAlignmentOptions.Center, "L" + k);
                ml.rectTransform.At(1, 1, new Vector2(-20 - (2 - k) * 76, -84), new Vector2(66, 20));
                ml.rectTransform.pivot = new Vector2(1, 1);
            }
            Bar(sum.transform, earned / (float)Trophies.Max, Mats.Hex("ffc21f"), 22, 112, 492, 16);

            foreach (var d in Trophies.All)
            {
                int tier = Trophies.Tier(d, m), v = Trophies.Value(d, m);
                var card = Card(list, tier == 3 ? Mats.Hex("fff1c4") : Mats.Hex("f4f1ea"), 122);
                var ic = UIKit.Panel(card.transform, tier > 0 ? Mats.Hex(d.col) : Mats.Hex("b8b4aa"), 18, "Icon");
                ic.rectTransform.At(0, 1, new Vector2(12, -12), new Vector2(78, 78));
                Skin.Candy(ic, 18);
                if (tier > 0)
                {
                    var mr = Skin.Img(ic.transform, Tex.RoundRect(21, 4), Mats.Hex(Trophies.TierCols[tier - 1]), "Medal",
                        Image.Type.Sliced);
                    mr.rectTransform.Fill(-4, -4, -4, -4);
                }
                var g = UIKit.Text(ic.transform, d.glyph, 42, tier > 0 ? Color.white
                    : new Color(1, 1, 1, 0.75f), UIKit.Bold, TextAlignmentOptions.Center, "G");
                g.rectTransform.Fill();
                g.outlineWidth = 0.2f;
                g.outlineColor = new Color32(11, 15, 31, 255);
                // one dot per medal under the icon: earned ones in their metal (silver a shade darker so it reads on the
                // light card), the rest faint
                for (int k = 0; k < 3; k++)
                {
                    var pip = UIKit.Node(card.transform, "Pip" + k).gameObject.AddComponent<Image>();
                    pip.sprite = Tex.CircleSprite;
                    pip.raycastTarget = false;
                    pip.color = k < tier ? Mats.Hex(k == 1 ? "98a6c4" : Trophies.TierCols[k]) : new Color(0.05f, 0.06f, 0.12f, 0.13f);
                    pip.rectTransform.At(0, 1, new Vector2(21 + k * 22, -96), new Vector2(16, 16));
                }
                T(card.transform, d.name, 24, UIKit.Ink, 104, 10, 300, 34, UIKit.Title);
                string tl =
                    tier > 0 ? "<color=#" + (tier == 1 ? "b0682a" : tier == 2 ? "6a7590" : "c08a00") + ">"
                        + Trophies.TierNames[tier - 1].ToUpper() + "</color>"
                        : "<color=#9a968c>LOCKED</color>";
                T(card.transform, tl, 17, UIKit.Ink, 104, 15, 396, 26, UIKit.Title, TextAlignmentOptions.TopRight);
                T(card.transform, d.desc, 17, new Color(0.05f, 0.06f, 0.12f, 0.82f), 104, 44, 396, 26);
                int prev = tier > 0 ? d.tiers[tier - 1] : 0, next = d.tiers[Mathf.Min(tier, 2)];
                float k01 = tier >= 3 ? 1f : Mathf.Clamp01((v - prev) / (float)Mathf.Max(1, next - prev));
                Bar(card.transform, k01, tier >= 3 ? Mats.Hex("ffc21f") : Mats.Hex(d.col), 104, 74, 400, 16);
                string pl = tier >= 3 ? "<b>Complete!</b>  " + Trophies.Num(v, d.unit)
                    : Trophies.Num(v, d.unit) + " / <b>" + Trophies.Num(next, d.unit) + "</b>  for " + Trophies.TierNames[tier];
                T(card.transform, pl, 16, new Color(0.05f, 0.06f, 0.12f, 0.75f), 104, 92, 396, 24);
            }
        }

        static void Bar(Transform p, float k, Color c, float x, float y, float w, float h)
        {
            var b = LiquidBar.Make(p, w, h, c, "Bar");
            b.Rt.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            b.Set(k, c, true);
        }

        void BuildStats(RectTransform list, Meta m)
        {
            StatCard(list, "JOBS", Mats.Hex("ff8a2a"), new[] {
                ("Jobs done", m.jobsDone.ToString("#,0")), ("Five-star jobs", m.Get(Stat.PerfectJobs).ToString("#,0")),
                ("Days in business", m.day.ToString()), ("Level", m.Level + "  <size=80%>(" + m.xp.ToString("#,0") + " XP)</size>"),
                ("Debt left", UIKit.Money(m.debt)) });
            StatCard(list, "FISH", Mats.Hex("3a9cff"), new[] {
                ("Fish netted", m.Get(Stat.Netted).ToString("#,0")), ("Fish rescued", m.fishSaved.ToString("#,0")),
                ("Species caught", m.DexCount(2) + " / " + FishDB.Count), ("Species seen", m.DexCount(1) + " / " + FishDB.Count),
                ("Terrarium jobs", m.Get(Stat.LandJobs).ToString("#,0")),
                ("Fish lost", m.fishDied.ToString("#,0")), ("Fish squashed", m.Get(Stat.Squashed).ToString("#,0")) });
            StatCard(list, "SHOP AND MONEY", Mats.Hex("3cc85a"), new[] {
                ("Money earned", UIKit.Money(m.Get(Stat.Earned))), ("Money spent", UIKit.Money(m.Get(Stat.Spent))),
                ("Fish sold", m.fishSold.ToString("#,0")), ("Tanks sold", m.Get(Stat.TanksSold).ToString("#,0")),
                ("Water poured", m.Get(Stat.Litres).ToString("#,0") + " L"), ("Decor placed", m.Get(Stat.DecorPlaced).ToString("#,0")) });
            StatCard(list, "MISCHIEF", Mats.Hex("ff5a7a"), new[] {
                ("Fish slaps", m.Get(Stat.Slaps).ToString("#,0")), ("High fives", m.Get(Stat.HighFives).ToString("#,0")),
                ("Shoves and hosings", m.Get(Stat.Shoves).ToString("#,0")), ("Fish \"borrowed\"", m.fishStolen.ToString("#,0")),
                ("Clean getaways", m.Get(Stat.Getaways).ToString("#,0")), ("Times caught", m.timesCaught.ToString("#,0")),
                ("Police interest", Mathf.RoundToInt(m.heat) + "%") });
        }

        void StatCard(RectTransform list, string title, Color col, (string label, string value)[] rows)
        {
            var card = Card(list, new Color(0, 0, 0, 0.3f), 58 + rows.Length * 34);
            T(card.transform, title, 20, col, 20, 14, 400, 30, UIKit.Title);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 50 + i * 34;
                if (i % 2 == 0)
                {
                    var z = UIKit.Panel(card.transform, new Color(1, 1, 1, 0.05f), 8, "Z");
                    z.rectTransform.At(0, 1, new Vector2(10, -y + 2), new Vector2(500, 34));
                }
                T(card.transform, rows[i].label, 21, new Color(1, 1, 1, 0.82f), 20, y + 2, 300, 32);
                T(card.transform, rows[i].value, 21, Color.white, 20, y + 2, 480, 32, UIKit.Bold, TextAlignmentOptions.TopRight);
            }
        }

        // ---------------------------------------------------------------- FishBay
        void BuildBay()
        {
            var m = Meta.I;
            var top = UIKit.Panel(page, Mats.Hex("ff6a8a"), 18, "Banner");
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.sizeDelta = new Vector2(-24, 74);
            top.rectTransform.anchoredPosition = new Vector2(0, -8);
            Dress(top, 18);
            var logo = UIKit.Text(top.transform, "<color=#fff4d0>Fish</color><color=#1e3a6a>Bay</color> <size=70%>⚓</size>", 34,
                Color.white, UIKit.Title, TextAlignmentOptions.Center, "Logo");
            logo.rectTransform.Fill(10, 24, 10, 0);
            logo.outlineWidth = 0.15f;
            logo.outlineColor = new Color32(11, 15, 31, 255);
            var tag = UIKit.Text(top.transform, "Pre-loved aquarium stuff · new listings every morning · no refunds", 15, UIKit.Ink,
                UIKit.Body, TextAlignmentOptions.Center, "Tag");
            tag.rectTransform.Fill(10, 4, 10, 48);
            var list = List(92);
            var today = FishBay.Today(m.day);
            for (int i = 0; i < today.Count; i++)
            {
                var l = today[i];
                var d = ItemDB.Get(l.item);
                bool sold = FishBay.Bought(m, i);
                var card = Card(list, sold ? Mats.Hex("d8d4cc") : Mats.Hex("f4f1ea"), 160);
                var iconBg = Tile(card.transform, 13, 13, 120, 120, sold ? Skin.H("a8a8b4") : Skin.H("f0b0a0"));
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.raycastTarget = false;
                ri.texture = Icons.Item(l.cond == BayCond.Mystery ? ItemDB.Get(ItemDB.Package) : d);
                if (l.cond == BayCond.Filthy || l.cond == BayCond.ForParts) ri.color = new Color(0.72f, 0.66f, 0.5f);
                if (sold) ri.color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
                var title = OneLine(T(card.transform, "<b>" + l.title + "</b>", 20, UIKit.Ink, 144, 18, 366, 32));
                title.enableAutoSizing = true;
                title.fontSizeMin = 12;
                title.fontSizeMax = 20;
                string extra = d != null && d.cat == ItemCat.Equipment
                    ? " · Mk" + d.tier + (d.rep > m.Level ? " <color=#9a5aff>(AquaMart: lvl " + d.rep + ")</color>" : "")
                    : "";
                T(card.transform, "<color=#" + FishBay.CondCol(l.cond) + "><b>" + FishBay.CondName(l.cond) + "</b></color>" + extra, 16,
                    UIKit.Ink, 144, 58, 360, 24);
                string stars = "";
                for (int s = 1; s <= 5; s++) stars += l.rating >= s ? "★" : l.rating >= s - 0.5f ? "☆" : "<color=#c8c4bc>★</color>";
                T(card.transform,
                    "<color=#b07a20>" + stars + "</color> " + l.seller + (l.rating < 2.5f ? " <color=#d04030>(dodgy)</color>" : ""), 15,
                    new Color(0.05f, 0.06f, 0.12f, 0.8f), 144, 84, 360, 24);
                string was = d != null && l.cond != BayCond.Mystery && l.cond != BayCond.PartsLot
                    ? " <size=60%><color=#8890b0><s>" + UIKit.Money(d.price) + "</s></color></size>"
                    : "";
                T(card.transform, sold ? "<color=#8890b0>SOLD</color>" : UIKit.Money(l.price) + was, 28, Mats.Hex("1f9a5a"), 144, 110, 220,
                    40, UIKit.Title);
                if (!sold)
                {
                    int idx = i;
                    B(card.transform, "BUY IT NOW", () => Cmd(x => x.B(TF.Cmd.BayBuy).I(idx)), m.money >= l.price ? UIKit.Coral
                        : new Color(0.5f, 0.5f, 0.55f), 14, 102, 164, 48, 21, true);
                }
            }
            var note = Card(list, new Color(0, 0, 0, 0.25f), 92);
            T(note.transform,
                "Used gear arrives as it is: clean it, or repair broken parts at the bench (spare parts kit), then sell it on your shelf. Gear above your level is fair game here. Sellers under 2.5★ sometimes ship junk.",
                16, Color.white, 16, 10, 500, 80);
        }

        // ---------------------------------------------------------------- Night jobs
        void BuildNight()
        {
            var m = Meta.I;
            var w = World.I;
            var top = UIKit.Panel(page, Mats.Hex("1c1640"), 18, "Heat");
            top.rectTransform.anchorMin = new Vector2(0, 1);
            top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.pivot = new Vector2(0.5f, 1);
            top.rectTransform.sizeDelta = new Vector2(-24, 116);
            top.rectTransform.anchoredPosition = new Vector2(0, -8);
            Dress(top, 18, true);
            float h = m.heat / 100f;
            Color hc = h < 0.45f ? UIKit.Lime : h < 0.75f ? UIKit.Sun : UIKit.Coral;
            var ht = UIKit.Text(top.transform, "POLICE INTEREST  <color=#" + UIKit.Hex(hc) + ">" + Mathf.RoundToInt(m.heat) + "%</color>",
                22, Color.white, UIKit.Title, TextAlignmentOptions.TopLeft, "T");
            ht.rectTransform.Fill(18, 70, 18, 10);
            Bar(top.transform, Mathf.Clamp01(h), hc, 18, 42, 504, 18);
            string status = h < 0.25f ? "Nobody's looking. Yet."
                : h < 0.45f ? "Sgt. Haddock has been asking around."
                : h < 0.75f ? "The police are watching your shop."
                : "RED HOT: sell no stolen fish for a few days!";
            var st = UIKit.Text(top.transform,
                status + "\n<size=85%><color=#b0a8e0>Stolen fish sold today: " + m.hotSold
                    + " · it cools off overnight · at 100% they raid the shop</color></size>", 17, Color.white, UIKit.Body,
                TextAlignmentOptions.TopLeft, "S");
            st.rectTransform.Fill(18, 6, 18, 64);
            var list = List(132);
            if (m.Level < 3)
            {
                var c = Card(list, Mats.Hex("2a2050"), 150);
                T(c.transform, "UNKNOWN NUMBER", 18, Mats.Hex("b0a8e0"), 20, 14, 400, 28, UIKit.Title);
                T(c.transform, "\"Heard you're good with fish. Get some experience first (level 3), then we'll talk about... night work.\"",
                    20, Color.white, 20, 46, 480, 90);
                return;
            }
            if (m.job != null || w == null || w.locId != 0)
            {
                var c = Card(list, Mats.Hex("2a2050"), 110);
                T(c.transform, m.job != null ? "Finish (or cancel) your current job first." : "Night jobs start from your shop.", 21,
                    Color.white, 20, 20, 480, 70);
            }
            for (int kind = 1; kind <= 2; kind++)
            {
                var j = Jobs.MakeNight(kind, m.day);
                var card = Card(list, Mats.Hex(kind == 1 ? "1e2a50" : "2e1e4a"), 300);
                T(card.transform, kind == 1 ? "POACHING · " + Locations.Def(j.loc).name.ToUpper() : "HEIST · VILLA GOLDFINCH", 17,
                    Mats.Hex(kind == 1 ? "7ab8ff" : "d0a0ff"), 20, 14, 420, 28, UIKit.Title);
                T(card.transform, "<color=#ff6a6a>" + new string('●', j.stars) + "</color><color=#ffffff33>" + new string('●', 5 - j.stars)
                    + "</color>", 18, Color.white, 20, 14, 490, 28, UIKit.Bold, TextAlignmentOptions.TopRight);
                float y = 42;
                var tt = T(card.transform, j.title, 27, Color.white, 20, y, 490, 40, UIKit.Title);
                y += Fit(tt, 490) + 6;
                var bt = K(card.transform, j.blurb, 17, new Color(1, 1, 1, 0.86f), 20, y, 490, 40);
                bt.t.lineSpacing = 12;
                float bh = bt.Preferred(490).y;
                bt.Rt.sizeDelta = new Vector2(490, bh + 4);
                y += bh + 10;
                string info = kind == 1 ? "Loot: about " + j.fish + " lake fish · four jet boats · one ranger"
                    : "Prize: <b>" + FishDB.Get(j.fish).name + "</b> ($" + FishDB.Get(j.fish).price + ") · plus her other fish";
                var it = T(card.transform, info, 17, UIKit.Sun, 20, y, 490, 30, UIKit.Bold);
                y += Fit(it, 490) + 12;
                UIKit.Size(card, y + 70);
                int k = kind;
                bool can = m.job == null && w != null && w.locId == 0;
                B(card.transform, "GO TONIGHT", () =>
                {
                    Cmd(x => x.B(TF.Cmd.Night).B((byte)k));
                    Close();
                }, can ? Mats.Hex("6a4aff") : new Color(0.4f, 0.4f, 0.45f), 18, y - 2, 252, 60, 25, true, "night");
                Bub(card.transform, kind == 1 ? "net" : "mask", Mats.Hex(kind == 1 ? "3a78e0" : "8a4ae0"), 20, y - 2, 58);
            }
            var note = Card(list, new Color(0, 0, 0, 0.3f), 110);
            T(note.transform,
                "Night jobs don't pay: the fish are the pay. You're home by morning. Stolen fish are hot: sell a few at a time. Sell too many too fast and the police put two and two together.",
                16, Color.white, 16, 12, 500, 90);
        }

        void BuildCrew()
        {
            var list = List();
            foreach (var p in NetPlayer.All)
            {
                int ch = CharArt.Clamp(p.CharId);
                var card = Card(list, CharArt.PlayerColors[ch], 110);
                var ri = UIKit.Node(card.transform, "Portrait").gameObject.AddComponent<RawImage>();
                ri.raycastTarget = false;
                ri.texture = Icons.Char(ch);
                ri.rectTransform.At(0, 0.5f, new Vector2(8, 0), new Vector2(100, 100));
                ri.rectTransform.pivot = new Vector2(0, 0.5f);
                T(card.transform, p.PlayerName + (p.IsOwner ? "  (you)" : ""), 28, UIKit.Ink, 118, 12, 390, 40, UIKit.Title);
                T(card.transform, CharArt.PlayerNames[ch] + " · " + CharArt.PlayerBlurbs[ch], 17, UIKit.Ink, 118, 50, 392, 54);
            }
            var info = Card(list, new Color(0, 0, 0, 0.3f), 230);
            string t =
                NetBoot.IsSolo
                    ? "You are playing <b>solo</b>. To play with friends, choose <b>Host LAN game</b> from the title screen. Your progress carries over."
                    : NetBoot.IsServer
                        ? "You are the <b>host</b>. Friends on your network find you under <b>Join</b>. Over Hamachi or Tailscale they type your address:\n<size=26><b>"
                            + NetHelp.AddressLine("\n") + "</b></size>\nUp to 4 players."
                    : "Connected to the host. Ping: " + NetBoot.Rtt() + " ms";
            float th = Fit(T(info.transform, t, 20, Color.white, 20, 16, 490, 200), 490);
            UIKit.Size(info, th + 36);
            if (NetBoot.IsServer && !NetBoot.IsSolo && NetHelp.CanFixFirewall)
            {
                var fw = Card(list, new Color(0, 0, 0, 0.3f), 200);
                T(fw.transform,
                    "Friends can't connect? Windows blocks games on <b>public</b> networks, and Hamachi and Tailscale count as public. This adds a firewall rule for Tank Flippers only (Windows asks for admin).",
                    17, Color.white, 20, 14, 490, 100);
                B(fw.transform, NetHelp.FirewallBusy ? "WAITING FOR WINDOWS..." : "ALLOW IN FIREWALL", NetHelp.FixFirewall, UIKit.Coral, 20,
                    122, 340, 58, 22, false, "wrench");
            }
            var emotes = Card(list, new Color(0, 0, 0, 0.3f), 160);
            T(emotes.transform, "SOCIAL", 20, UIKit.Sun, 20, 14, 400, 30, UIKit.Title);
            var ek = K(emotes.transform,
                "[Z] wave   [X] dance   [H] high five   [T] chat\n[RMB] shove with bare hands\nHose a friend, or slap them with a netted fish.",
                18, Color.white, 20, 46, 490, 112);
            ek.t.lineSpacing = 26;
        }
    }

    /// <summary>Wallpaper bubble drift.</summary>
    public class Bobber : MonoBehaviour
    {
        RectTransform rt;
        float speed, phase;

        void Awake()
        {
            rt = (RectTransform)transform;
            speed = UnityEngine.Random.Range(12, 30);
            phase = UnityEngine.Random.value * 10;
        }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.y += speed * Time.unscaledDeltaTime;
            p.x += Mathf.Sin(Time.unscaledTime + phase) * 0.3f;
            if (p.y > 980) p.y = -40;
            rt.anchoredPosition = p;
        }
    }

    /// <summary>Slowly scrolls a RawImage horizontally (wallpaper waves).</summary>
    public class WaveScroll : MonoBehaviour
    {
        public float speed = 0.02f;
        RawImage img;
        void Awake() { img = GetComponent<RawImage>(); }

        void Update()
        {
            if (img == null) return;
            var r = img.uvRect;
            r.x = (r.x + speed * Time.unscaledDeltaTime) % 1f;
            r.width = 2.2f;
            img.uvRect = r;
        }
    }

    /// <summary>A fish silhouette drifting across the wallpaper.</summary>
    public class FishSwim : MonoBehaviour
    {
        RectTransform rt;
        float speed, phase, baseY;

        void Awake()
        {
            rt = (RectTransform)transform;
            speed = UnityEngine.Random.Range(14, 34);
            phase = UnityEngine.Random.value * 10;
            baseY = rt.anchoredPosition.y;
        }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.x -= speed * Time.unscaledDeltaTime;
            p.y = baseY + Mathf.Sin(Time.unscaledTime * 0.8f + phase) * 10f;
            if (p.x < -90) { p.x = 640; baseY = UnityEngine.Random.Range(60, 520); }
            rt.anchoredPosition = p;
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(Time.unscaledTime * 0.8f + phase) * 6f);
        }
    }
}

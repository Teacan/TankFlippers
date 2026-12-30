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
                        + m.PerkPoints + "|" + m.fresh.Count + "|" + RadioKey();
                case App.Jobs:
                    return m.board.Count + "|" + m.active + "|" + (m.job != null ? m.job.seed : 0) + "|" + m.Level + "|"
                        + (w != null ? w.locId : -1) + "|" + m.day;
                case App.AquaMart:
                    return m.money / 1 + "|" + m.Level + "|" + m.upgrades.Count + "|" + martCat + "|" + string.Join(",", m.supplies) + "|"
                        + lookPart + string.Join(",", m.look) + "|" + string.Join(",", m.lookOwned) + "|" + m.fresh.Count;
                case App.FishMart: return m.money + "|" + m.Level + "|" + fishFilter + "|" + m.DexCount(1) + "|" + m.day + "|" + m.specialDay;
                case App.Dex: return m.DexCount(1) + "|" + m.DexCount(2) + "|" + m.DexCount(3) + "|" + dexSel + "|" + dexFilter + "|" + m.MorphCount()
                    + "|" + m.dexPaid;
                case App.Messages: return m.inbox.Count + "|" + m.Unread;
                case App.Bank: return m.money + "|" + m.debt + "|" + m.jobsDone;
                case App.Shop: return m.shopName + "|" + (w != null ? w.tanks.Count + "|" + w.locId : "") + "|" + m.day;
                case App.Crew: return NetPlayer.All.Count + "|" + Options.VoiceOn + "|"
                    + string.Join(",", NetPlayer.All.Select(p => p.PlayerName + (VoiceChat.VolumeOf(p.PlayerName) <= 0f)));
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
        static string TimeText() => DayTime.Clock;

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
                    : a.app == App.AquaMart ? m.fresh.Count
                    : a.app == App.Dex ? DexGoals.Waiting(m)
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
        static Button Tab(Transform row, string label, string glyph, bool on, Color accent, Action act, float size = 19)
        {
            return UIKit.Button(row, label, act, on ? accent : Skin.H("29356e"), on ? UIKit.Ink : new Color(1, 1, 1, 0.92f), size, "Tab",
                glyph);
        }

        /// <summary>A tab with its picture above its name (for rows of many).</summary>
        static Button IconTab(Transform row, string label, string glyph, bool on, Color accent, Action act)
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
            return b;
        }

        /// <summary>A small dot on the corner of a tab: something new is in there.</summary>
        static void NewDot(Button tab, bool on)
        {
            if (!on) return;
            var d = Skin.Bubble(tab.transform, 16, UIKit.Coral, null, "New");
            d.anchorMin = d.anchorMax = Vector2.one;
            d.anchoredPosition = new Vector2(-7, -7);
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

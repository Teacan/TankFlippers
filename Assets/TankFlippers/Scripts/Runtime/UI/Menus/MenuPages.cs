using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The pages: title, slots, character select, join, pause, help, credits, options.</summary>
    public partial class Menus
    {
        void BuildTitle()
        {
            // deep water stands along the left edge, the crew behind it on the right
            var back = WaveSheet.Make(panel, true, new Color(0.1f, 0.42f, 0.72f, 0.5f), new Color(0.35f, 0.8f, 0.95f, 0.32f),
                new Color(0.8f, 1f, 1f, 0.5f), 22, 380, 0.8f, 1.3f, "WaterBack");
            back.level = 730;
            back.foamW = 3;
            var water = WaveSheet.Make(panel, true, new Color(0.03f, 0.06f, 0.2f, 0.94f), new Color(0.07f, 0.32f, 0.62f, 0.8f),
                new Color(0.85f, 1f, 1f, 0.95f), 18, 460, 0.65f, 0, "Water");
            water.level = 682;
            var life = UIKit.Node(panel, "Life");
            life.anchorMin = Vector2.zero;
            life.anchorMax = new Vector2(0, 1);
            life.pivot = new Vector2(0, 0.5f);
            life.sizeDelta = new Vector2(620, 0);
            life.gameObject.AddComponent<RectMask2D>();
            Skin.Life(life, 620, root.rect.height, 16, 3, 0.26f);

            var logo = LogoArt.Make(panel, fresh);
            logo.At(0, 1, new Vector2(70, -34), new Vector2(640, 400));
            string[] labels = { "PLAY SOLO", "HOST LAN GAME", "JOIN LAN GAME", "OPTIONS", "CREDITS", "QUIT" };
            Action[] acts =
            {
                () =>
                {
                    joinMode = false;
                    lanMode = false;
                    Show(Screen_.Slots);
                },
                () =>
                {
                    joinMode = false;
                    lanMode = true;
                    Show(Screen_.Slots);
                },
                () => { joinMode = true; Show(Screen_.Chars); },
                () => { optionsBack = Screen_.Title; Show(Screen_.Options); },
                () => Show(Screen_.Credits),
                () => { Application.Quit(); },
            };
            var list = (RectTransform)MenuList.Make(panel, labels, acts, 520, 80, 42, fresh).transform;
            list.At(0, 1, new Vector2(68, -474), list.sizeDelta);
            // (co-op partners need the same version)
            var ver = UIKit.Text(panel, NetBoot.Version.Replace("TF-", "v"), 18, new Color(1, 1, 1, 0.5f), UIKit.Body,
                TextAlignmentOptions.BottomLeft, "Ver");
            ver.rectTransform.At(0, 0, new Vector2(94, 18), new Vector2(300, 28));
            // a big UI scale leaves less than 1080 units of height: logo, list and water shrink to fit (every frame: the canvas has
            // no size yet when the game starts, and the scale can change in the options)
            fitTitle = () =>
            {
                float k = Mathf.Min(1, (root.rect.height - 50) / 960f);
                logo.localScale = list.localScale = Vector3.one * k;
                logo.anchoredPosition = new Vector2(70, -34) * k;
                list.anchoredPosition = new Vector2(68, -474) * k;
                back.level = 730 * k;
                water.level = 682 * k;
                life.sizeDelta = new Vector2(620 * k, 0);
            };
            fitTitle();
        }

        // ================================================================== slots
        void BuildSlots()
        {
            Dim(0.4f);
            var card = Win(1260, 652, lanMode ? "HOST: PICK A SAVE" : "PICK A SAVE", UIKit.Sun, "save", out _);
            Color[] cc = { UIKit.Aqua, UIKit.Coral, UIKit.Sky };
            for (int i = 0; i < 3; i++)
            {
                var s = Session.Peek(i);
                int slot = i;
                float x = -396 + i * 396;
                RectTransform c;
                if (s.exists)
                {
                    c = Skin.PaperCard(card, 24, "Slot");
                    c.At(0.5f, 1, new Vector2(x, -26), new Vector2(366, 408));
                    var band = UIKit.Panel(c, cc[i], 16, "Band");
                    band.raycastTarget = false;
                    Skin.Flat(band, 16);
                    band.rectTransform.At(0.5f, 1, new Vector2(0, -12), new Vector2(342, 62));
                    var t = Label(band.transform, s.shop, 30, UIKit.Ink, new Vector2(0, 1), new Vector2(316, 54), UIKit.Title);
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 16;
                    t.fontSizeMax = 30;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    float y = -88;
                    void Row(string g, Color col, string txt)
                    {
                        IconLine(c, g, col, txt, 26, y, 320, 42, 23, UIKit.Ink, 36, UIKit.Bold);
                        y -= 46;
                    }
                    Row("sun", Skin.Orange, "Day " + s.day + "   <color=#8a7a5c>Level</color> " + s.level);
                    Row("coin", Skin.H("35b85c"), UIKit.Money(s.money) + " <color=#8a7a5c>cash</color>");
                    Row("bank", s.debt > 0 ? UIKit.Coral
                        : Skin.Mint, s.debt > 0 ? UIKit.Money(s.debt) + " <color=#8a7a5c>debt</color>" : "Debt paid!");
                    Row("dex", Skin.H("8a4aff"), s.dex + " <color=#8a7a5c>in the Fishdex</color>");
                    Label(c, "Slot " + (i + 1) + " · saved " + s.when.ToString("g"), 16, new Color(0.35f, 0.28f, 0.18f, 0.8f), Vector2.zero,
                        new Vector2(330, 24), UIKit.Bold).rectTransform.At(0.5f, 1, new Vector2(0, y - 2), new Vector2(330, 24));
                    BtnAt(c, "CONTINUE", () =>
                    {
                        pendingSlot = slot;
                        Show(Screen_.Chars);
                    }, UIKit.Coral, 0, 0, new Vector2(18, 20), new Vector2(256, 74), 31, Color.white);
                    // the bin asks once more: a save is gone for good
                    bool sure = false;
                    Button del = null;
                    Image bin = null;
                    del = BtnAt(c, "", () =>
                    {
                        if (sure)
                        {
                            Session.Delete(slot);
                            Show(Screen_.Slots);
                            return;
                        }
                        sure = true;
                        del.image.color = UIKit.Coral;
                        if (bin) bin.gameObject.SetActive(false);
                        UIKit.SetLabel(del, "Sure?");
                    }, Skin.H("a98d68"), 1, 0, new Vector2(-18, 20), new Vector2(66, 74), 19);
                    bin = Skin.Glyph(del.transform, "trash", Color.white, 0.5f, 0.5f, new Vector2(0, 2), 34);
                    del.GetComponentInChildren<TextMeshProUGUI>().rectTransform.Fill(2, 6, 2, 2);
                }
                else
                {
                    c = Skin.Glass(card, 24, "Slot", 0.5f);
                    c.At(0.5f, 1, new Vector2(x, -26), new Vector2(366, 408));
                    Label(c, "SLOT " + (i + 1), 28, Color.Lerp(cc[i], Color.white, 0.3f), new Vector2(0, 166), new Vector2(320, 40),
                        UIKit.Title);
                    var tk = Skin.Glyph(c, "tank", new Color(1, 1, 1, 0.2f), 0.5f, 0.5f, new Vector2(0, 52), 176);
                    tk.rectTransform.pivot = Vector2.one * 0.5f;
                    Label(c, "An empty tank,\nwaiting for a story", 22, new Color(0.85f, 0.95f, 1f, 0.85f), new Vector2(0, -68),
                        new Vector2(330, 64), UIKit.Body);
                    BtnAt(c, "NEW GAME", () =>
                    {
                        pendingSlot = slot;
                        Show(Screen_.Chars);
                    }, UIKit.Aqua, 0.5f, 0, new Vector2(0, 20), new Vector2(316, 74), 32, UIKit.Ink);
                }
                if (fresh) PopIn.On(c, 0.05f + i * 0.07f, 0.75f);
            }
            BtnAt(card, "BACK", () => Show(Screen_.Title), Skin.H("1c2f63"), 0, 0, new Vector2(26, 26), new Vector2(190, 62), 27,
                Color.white);
        }

        // ================================================================== characters
        static string FirstName(int ch) => CharArt.PlayerNames[ch].Split(' ')[0];
        class CharTile { public Image bg, ring; public RectTransform badge; public TextMeshProUGUI name; }
        CharTile[] tiles;
        Image aboutBg;
        TextMeshProUGUI aboutName, aboutText;

        void PickChar(int c)
        {
            // a name nobody typed goes along with the character
            for (int i = 0; i < CharArt.PlayerCount; i++) if (Options.Name == FirstName(i))
            {
                Options.Name = FirstName(c);
                if (nameField) nameField.SetTextWithoutNotify(Options.Name);
                break;
            }
            Options.Char = c;
            Sfx.Play(SfxId.Pick, 0.6f);
            ShowChar();
        }

        /// <summary>Marks the chosen one among the portraits and introduces them.</summary>
        void ShowChar()
        {
            int ch = Options.Char = CharArt.Clamp(Options.Char);
            for (int i = 0; i < tiles.Length; i++)
            {
                bool sel = i == ch;
                var col = CharArt.PlayerColors[i];
                var t = tiles[i];
                t.bg.color = sel ? col : Color.Lerp(col, Skin.H("1c2a5c"), 0.6f);
                t.ring.enabled = sel;
                t.name.color = sel ? UIKit.Ink : Color.white;
                if (t.badge.gameObject.activeSelf != sel) t.badge.gameObject.SetActive(sel);
            }
            aboutBg.color = Color.Lerp(CharArt.PlayerColors[ch], Color.white, 0.12f);
            aboutName.text = CharArt.PlayerNames[ch];
            aboutText.text = CharArt.PlayerBlurbs[ch];
        }

        void BuildChars()
        {
            var left = Win(660, 990, "WHO ARE YOU?", UIKit.Sun, "crew", out var win);
            win.anchorMin = win.anchorMax = new Vector2(0, 0.5f);
            win.pivot = new Vector2(0, 0.5f);
            win.anchoredPosition = new Vector2(56, 0);
            // the whole crew as portraits, four a row; the chosen one is described below
            Options.Char = CharArt.Clamp(Options.Char);
            const float TW = 143f, TH = 149f, Gap = 10f;
            tiles = new CharTile[CharArt.PlayerCount];
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                int c = i;
                var tl = tiles[i] = new CharTile();
                var b = tl.bg = UIKit.Panel(left, Color.white, 20, "Char");
                Skin.Flat(b, 20);
                b.rectTransform.At(0, 1, new Vector2(29 + (i % 4) * (TW + Gap), -20 - (i / 4) * (TH + Gap)), new Vector2(TW, TH));
                var btn = b.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => PickChar(c));
                b.gameObject.AddComponent<UIHover>();
                var ri = UIKit.Node(b.transform, "Portrait").gameObject.AddComponent<RawImage>();
                ri.raycastTarget = false;
                ri.texture = Icons.Char(i);
                ri.rectTransform.At(0.5f, 1, new Vector2(0, -5), new Vector2(TH - 34, TH - 34));
                ri.rectTransform.pivot = new Vector2(0.5f, 1);
                tl.name = UIKit.Text(b.transform, FirstName(i), 22, Color.white, UIKit.Title, TextAlignmentOptions.Center, "N");
                tl.name.rectTransform.At(0.5f, 0, new Vector2(0, 6), new Vector2(TW - 14, 27));
                tl.name.textWrappingMode = TextWrappingModes.NoWrap;
                tl.ring = Skin.Img(b.transform, Tex.RoundRect(22, 5), Color.white, "Ring", Image.Type.Sliced);
                tl.ring.rectTransform.Fill(-3, -3, -3, -3);
                tl.badge = Skin.Bubble(b.transform, 36, Skin.Mint, "check", "Chosen");
                tl.badge.anchorMin = tl.badge.anchorMax = Vector2.one;
                tl.badge.anchoredPosition = new Vector2(-10, -10);
                if (fresh) PopIn.On(b, 0.02f * i, 0.6f);
            }
            aboutBg = UIKit.Panel(left, Color.white, 20, "About");
            aboutBg.raycastTarget = false;
            Skin.Flat(aboutBg, 20);
            aboutBg.rectTransform.At(0.5f, 1, new Vector2(0, -502), new Vector2(602, 144));
            aboutName = UIKit.Text(aboutBg.transform, "", 37, UIKit.Ink, UIKit.Title, TextAlignmentOptions.TopLeft, "N");
            aboutName.rectTransform.At(0, 1, new Vector2(24, -10), new Vector2(556, 48));
            aboutText = UIKit.Text(aboutBg.transform, "", 21.5f, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft, "D");
            aboutText.rectTransform.At(0, 1, new Vector2(24, -58), new Vector2(556, 76));
            aboutText.enableAutoSizing = true;
            aboutText.fontSizeMin = 15;
            aboutText.fontSizeMax = 21.5f;
            ShowChar();
            IconLine(left, "user", UIKit.Aqua, "YOUR NAME", 30, -656, 400, 34, 23, Color.white, 32, UIKit.Title);
            nameField = UIKit.Input(left, "Type a name...", 30, 16);
            ((RectTransform)nameField.transform).At(0.5f, 1, new Vector2(0, -696), new Vector2(602, 60));
            if (string.IsNullOrEmpty(Options.Name)) Options.Name = FirstName(Options.Char);
            nameField.text = Options.Name;
            nameField.onValueChanged.AddListener(v => Options.Name = v);
            BtnAt(left, "BACK", () => Show(joinMode ? Screen_.Title : Screen_.Slots), Skin.H("1c2f63"), 0, 0, new Vector2(30, 28),
                new Vector2(190, 76), 27, Color.white);
            BtnAt(left, joinMode ? "FIND GAMES" : "LET'S GO!", () =>
            {
                Options.Name = NetBoot.Sanitize(nameField.text);
                Options.Save();
                if (joinMode) Show(Screen_.Join);
                else { Show(Screen_.None); Session.Host(pendingSlot, lanMode); }
            }, UIKit.Coral, 1, 0, new Vector2(-30, 28), new Vector2(392, 76), 36, Color.white);
        }

        // ================================================================== join
        void BuildJoin()
        {
            Dim(0.4f);
            var card = Win(1020, 790, "JOIN A LAN GAME", UIKit.Sky, "enter", out _);
            IconLine(card, "wifi", UIKit.Aqua, "Games on your network", 40, -22, 700, 40, 25, Color.white, 38, UIKit.Title);
            var listBg = UIKit.Panel(card, new Color(0.01f, 0.03f, 0.12f, 0.55f), 20, "ListBg");
            Skin.Img(listBg.transform, Tex.RoundRect(20, 2), new Color(0.7f, 0.9f, 1f, 0.35f), "Rim",
                Image.Type.Sliced).rectTransform.Fill();
            listBg.rectTransform.At(0.5f, 1, new Vector2(0, -72), new Vector2(940, 316));
            hostList = UIKit.ScrollList(listBg.transform, out var sr, 8, 12);
            ((RectTransform)sr.transform).Fill();
            hostKey = "-";
            IconLine(card, "pad", UIKit.Coral,
                "Or type the host's IP address <size=78%><color=#bfe4ff>(LAN, Hamachi 25.x or Tailscale 100.x)</color></size>", 40, -404,
                900, 40, 25, Color.white, 38, UIKit.Title);
            ipField = UIKit.Input(card, "192.168.0.10", 30, 64);
            ((RectTransform)ipField.transform).At(0, 1, new Vector2(40, -456), new Vector2(600, 68));
            ipField.text = Options.LastIp;
            BtnAt(card, "CONNECT", () => Connect(ipField.text), UIKit.Coral, 1, 1, new Vector2(-40, -454), new Vector2(320, 72), 32,
                Color.white);
            BtnAt(card, "BACK", () => Show(Screen_.Chars), Skin.H("1c2f63"), 0, 0, new Vector2(26, 26), new Vector2(190, 62), 27,
                Color.white);
            Discovery.Ping();
            pingT = 1.5f;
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
                var box = UIKit.Node(hostList, "Searching");
                UIKit.Size(box, 270);
                var f = Skin.Img(box, IconPainter.Goldfish, Color.white, "Goldfish");
                f.rectTransform.At(0.5f, 0.5f, new Vector2(0, 38), new Vector2(160, 114));
                f.rectTransform.pivot = Vector2.one * 0.5f;
                f.gameObject.AddComponent<Sway>().Set(8f, 1f, 0);
                Label(box, "Sniffing around for games...", 27, Color.white, new Vector2(0, -52), new Vector2(800, 40), UIKit.Title);
                Label(box, "The host has to pick HOST LAN GAME first.", 21, new Color(1, 1, 1, 0.75f), new Vector2(0, -88),
                    new Vector2(800, 34));
                return;
            }
            foreach (var hh in hosts)
            {
                var row = UIKit.Panel(hostList, Skin.Paper, 16, "Host");
                Skin.Frame(row.transform, 16);
                UIKit.Size(row, 80);
                var b0 = Skin.Bubble(row.transform, 52, UIKit.Aqua, "tank", "Icon");
                b0.anchorMin = b0.anchorMax = new Vector2(0, 0.5f);
                b0.anchoredPosition = new Vector2(44, 1);
                var t = UIKit.Text(row.transform, "<b>" + hh.host + "</b>  <size=20>(" + hh.players + "/4 · at " + hh.where + ")\n" + hh.ip
                    + "</size>", 26, UIKit.Ink, UIKit.Body, TextAlignmentOptions.MidlineLeft);
                t.rectTransform.Fill(84, 2, 210, 0);
                string ip = hh.ip;
                BtnAt(row.transform, "JOIN", () => Connect(ip), UIKit.Coral, 1, 0.5f, new Vector2(-14, 1), new Vector2(176, 60), 29,
                    Color.white);
            }
        }

        void Connect(string ip)
        {
            Options.LastIp = ip.Trim();
            Options.Save();
            Discovery.StopPing();
            Session.Join(ip);
        }

        void BuildConnecting()
        {
            Dim(0.5f);
            var card = Win(820, 420, "HOLD YOUR BREATH", UIKit.Aqua, "wifi", out _);
            var f = Skin.Img(card, IconPainter.Goldfish, Color.white, "Goldfish");
            f.rectTransform.At(0.5f, 1, new Vector2(0, -14), new Vector2(140, 100));
            f.rectTransform.pivot = new Vector2(0.5f, 1);
            f.gameObject.AddComponent<Sway>().Set(10f, 1.3f, 0);
            connectingText = UIKit.Text(card, "Connecting...", 32, Color.white, UIKit.Title, TextAlignmentOptions.Center);
            connectingText.rectTransform.At(0.5f, 1, new Vector2(0, -128), new Vector2(760, 60));
            BtnAt(card, "CANCEL", () => Session.Leave(false), UIKit.Coral, 0.5f, 0, new Vector2(0, 30), new Vector2(250, 68), 29,
                Color.white);
        }

        void BuildError()
        {
            Dim(0.5f);
            bool longMsg = errorMsg != null && errorMsg.Length > 140;
            bool canRetry = !string.IsNullOrEmpty(NetBoot.LastJoinIp) && errorMsg != null && errorMsg.StartsWith("Couldn't reach");
            float w = longMsg ? 1200 : 920, hgt = longMsg ? 780 : 450;
            var card = Win(w, hgt, "UH OH", UIKit.Coral, "bang", out _, Skin.H("a8405a"), Skin.H("3a1230"));
            var paper = Skin.PaperCard(card, 22, "Paper");
            paper.Fill(36, 118, 36, 26);
            var msg = UIKit.Text(paper, errorMsg, longMsg ? 23 : 27, UIKit.Ink, longMsg ? UIKit.Body
                : UIKit.Bold, longMsg ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center, "Msg");
            msg.rectTransform.Fill(30, 18, 30, 18);
            msg.enableAutoSizing = true;
            msg.fontSizeMin = 14;
            msg.fontSizeMax = longMsg ? 23 : 27;
            if (canRetry)
            {
                string ip = NetBoot.LastJoinIp;
                BtnAt(card, "TRY AGAIN", () => Session.Join(ip), UIKit.Coral, 0.5f, 0, new Vector2(-150, 28), new Vector2(280, 70), 30,
                    Color.white);
                BtnAt(card, "BACK", () => Show(Screen_.Title), Skin.H("1c2f63"), 0.5f, 0, new Vector2(150, 28), new Vector2(240, 70), 30,
                    Color.white);
            }
            else BtnAt(card, "OK", () => Show(Screen_.Title), UIKit.Coral, 0.5f, 0, new Vector2(0, 28), new Vector2(240, 70), 32);
        }

        // ================================================================== pause
        void BuildPause()
        {
            Dim(0.5f);
            bool hostLan = !NetBoot.IsSolo && NetBoot.IsServer;
            var card = Win(hostLan ? 720 : 620, hostLan ? 950 : 820, "PAUSED", UIKit.Aqua, "pause", out _);
            UIKit.Text(card, NetBoot.IsSolo ? "The fish keep swimming: the game goes on." : "Multiplayer: the game keeps running.", 20,
                new Color(0.88f, 0.97f, 1f, 0.9f), UIKit.Bold, TextAlignmentOptions.Center).rectTransform.At(0.5f, 1, new Vector2(0, -16),
                new Vector2(580, 30));
            string[] labels = { "RESUME", "HOW TO PLAY", "OPTIONS", "PHOTO MODE", NetBoot.IsServer ? "SAVE & QUIT TO TITLE"
                : "LEAVE GAME", "QUIT TO DESKTOP" };
            Action[] acts =
            {
                () => Show(Screen_.None),
                () => Show(Screen_.Help),
                () => { optionsBack = Screen_.Pause; Show(Screen_.Options); },
                () => { Show(Screen_.None); PhotoMode.Open(); },
                () => Session.Leave(true),
                () => { Session.Save(); Application.Quit(); },
            };
            var list = (RectTransform)MenuList.Make(card, labels, acts, 540, 78, 36, fresh).transform;
            list.At(0.5f, 1, new Vector2(0, -66), list.sizeDelta);
            if (hostLan)
            {
                var g = Skin.Glass(card, 18, "Address", 0.7f);
                g.At(0.5f, 1, new Vector2(0, -590), new Vector2(660, 74));
                var tx = UIKit.Text(g, "Friends can join at:\n<b>" + NetHelp.AddressLine("   ") + "</b>", 20, UIKit.Sun, UIKit.Body,
                    TextAlignmentOptions.Center);
                tx.rectTransform.Fill(14, 4, 14, 4);
                tx.enableAutoSizing = true;
                tx.fontSizeMin = 12;
                tx.fontSizeMax = 20;
                if (NetHelp.CanFixFirewall)
                    BtnAt(card, "FRIENDS CAN'T CONNECT? ALLOW IN FIREWALL", NetHelp.FixFirewall, Skin.H("1c2f63"), 0.5f, 1,
                        new Vector2(0, -678), new Vector2(660, 58), 20, Color.white);
            }
        }

        // ================================================================== help
        void BuildHelp()
        {
            Dim(0.55f);
            var card = Win(1560, 940, "HOW TO PLAY", UIKit.Sun, "help", out _);
            const float PW = 724;
            RectTransform Sheet(float ax, float y, float h, string title, Color c, string glyph)
            {
                var p = Skin.PaperCard(card, 22, "Sheet");
                p.At(ax, 1, new Vector2(ax < 0.5f ? 36 : -36, y), new Vector2(PW, h));
                IconLine(p, glyph, c, title, 20, -12, 600, 44, 30, UIKit.Ink, 44, UIKit.Title);
                return p;
            }
            void Line(RectTransform p, string glyph, Color c, string s, ref float y, float h, float size = 20)
            {
                var t = IconLine(p, glyph, c, s, 24, y, PW - 46, h, size, UIKit.Ink, 36);
                t.hold = Skin.H("c8480a");
                y -= h + 5;
            }
            // left: a job from start to finish, then what to look out for
            var job = Sheet(0, -22, 474, "THE JOB", UIKit.Coral, "jobs");
            float jy = -62;
            Line(job, "phone", UIKit.Sky, "Accept a job on your phone [TAB] and drive there with the van.", ref jy, 40);
            Line(job, "net", UIKit.Aqua, "<b>Catch</b> every fish with the net, let them go in the bucket [E].", ref jy, 40);
            Line(job, "drain", Skin.H("3f7fd8"), "<b>Drain</b> the tank with the hose [LMB].", ref jy, 40);
            Line(job, "brush", Skin.Mint,
                "<b>Brush</b> algae inside and on decor, <b>sponge</b> the outside ([R] wrings it out), <b>vacuum</b> the gravel.", ref jy,
                54);
            Line(job, "cog", Skin.Orange, "<b>Replace</b> broken gear: [Hold E] unmounts it, [F] opens the delivery box, [E] installs.",
                ref jy, 54);
            Line(job, "refill", Skin.H("8a4aff"), "<b>Refill</b> from the trailer hoses: green is fresh water, blue is salt.", ref jy, 40);
            Line(job, "van", UIKit.Pink, "Fish <b>back in</b>, decor in place, then drive home with the van.", ref jy, 40);
            Line(job, "lizard", Skin.H("d98a2b"),
                "<b>Terrariums</b> are dry: animals go in the <b>carrier</b>, a lamp and the <b>spray bottle</b> make the climate.", ref jy,
                54);
            var watch = Sheet(0, -510, 190, "WATCH OUT", Skin.H("f0445a"), "bang");
            float wy = -62;
            Line(watch, "skull", Skin.H("6a6f8a"), "Fish dry out on land, and the wrong water makes them sick.", ref wy, 44);
            Line(watch, "mask", Skin.H("6a4ab8"), "Pocketing a client's fish [F] is tempting... but the client has eyes.", ref wy, 48);
            // right: the keys as they look on your desk
            var keys = Sheet(1, -22, 474, "CONTROLS", Skin.H("3f7fd8"), "pad");
            (string, string)[] kk =
            {
                ("[W] [A] [S] [D]", "move"), ("[LMB]", "use the tool"), ("[Space]", "jump"), ("[RMB]", "other use, throw"),
                ("[Shift]", "sprint"), ("[1] - [8] [Wheel]", "switch tools"),
                ("[Ctrl]", "crouch"), ("[E]", "interact"), ("[TAB]", "phone"), ("[Hold E]", "unmount gear"), ("[T] [" + VoiceChat.TalkKeyName + "]", "chat, talk"),
                ("[F]", "pocket, open"),
                ("[ESC]", "pause"), ("[G]", "drop"), ("[Z] [X] [H]", "wave, dance, high five"), ("[Q/R]", "turn, water type"),
                ("[N] [M]", "next song, radio"), ("[K]", "photo mode"),
            };
            for (int i = 0; i < kk.Length; i++)
            {
                if (kk[i].Item1.Length == 0) continue;
                bool r = i % 2 == 1;
                float x = r ? 368 : 24, y = -66 - (i / 2) * 44;
                var k = KeyText.Make(keys, 18, UIKit.Ink, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Keys");
                k.hold = Skin.H("c8480a");
                k.Rt.At(0, 1, new Vector2(x, y), new Vector2(170, 40));
                k.t.textWrappingMode = TextWrappingModes.NoWrap;
                k.text = kk[i].Item1;
                var l = UIKit.Text(keys, kk[i].Item2, 19, UIKit.Ink, UIKit.Body, TextAlignmentOptions.MidlineLeft, "What");
                l.rectTransform.At(0, 1, new Vector2(x + 172, y), new Vector2(166, 40));
                l.enableAutoSizing = true;
                l.fontSizeMin = 13;
                l.fontSizeMax = 19;
                l.textWrappingMode = TextWrappingModes.NoWrap;
                l.enableAutoSizing = true;
                l.fontSizeMin = 13;
                l.fontSizeMax = 19;
            }
            var shop = Sheet(1, -510, 190, "YOUR SHOP", UIKit.Pink, "shop");
            float sy = -60;
            Line(shop, "tank", UIKit.Aqua, "Keep display tanks clean and pretty: shoppers buy the fish.", ref sy, 36, 19);
            Line(shop, "wrench", Skin.Orange, "Fix broken gear on the <b>repair bench</b> and sell it again.", ref sy, 36, 19);
            Line(shop, "dex", Skin.H("8a4aff"), "Fill the <b>Fishdex</b>: rare, goofy, absurd... and horrifying fish.", ref sy, 36, 19);
            BtnAt(card, "GOT IT", () => Show(Screen_.Pause), UIKit.Coral, 0.5f, 0, new Vector2(0, 26), new Vector2(280, 76), 32,
                Color.white);
        }

        // ================================================================== credits
        void BuildCredits()
        {
            Dim(0.55f);
            var card = Win(1100, 950, "CREDITS", UIKit.Sun, "heart", out _);
            var paper = Skin.PaperCard(card, 24, "Paper");
            paper.Fill(40, 116, 40, 24);
            string txt =
                "A co-op aquarium cleaning, fixing and flipping sim.\n\n" +
                Cap("DESIGN & DIRECTION") + "Teacan\n\n" +
                Cap("CODE, ART & AUDIO")
                    + "Built with Claude (Anthropic). Models, textures, fish and sound effects\nare made in code at runtime, the terrariums and their animals in Blender.\n\n"
                    +
                Cap("MUSIC") + "Ten original songs, produced in FL Studio for Flipper FM 98.7\n\n" +
                Cap("TECH") + "Unity 6 · Universal Render Pipeline · Netcode for GameObjects\n\n" +
                Cap("FONTS")
                    + "Changa One by Eduardo Tunni (SIL Open Font License)\nSegoe UI by Microsoft (loaded from your Windows install)\n\n" +
                Cap("SPECIAL THANKS") + "Every goldfish that ever lived in a bowl that was too small.";
            var t = UIKit.Text(paper, txt, 23, UIKit.Ink, UIKit.Body, TextAlignmentOptions.Top, "Txt");
            t.rectTransform.Fill(30, 16, 30, 22);
            t.enableAutoSizing = true;
            t.fontSizeMin = 15;
            t.fontSizeMax = 23;
            var f = Skin.Img(card, IconPainter.Goldfish, Color.white, "Goldfish");
            f.rectTransform.At(1, 0, new Vector2(-70, 30), new Vector2(150, 107));
            f.gameObject.AddComponent<Sway>().Set(8f, 0.9f, 0);
            BtnAt(card, "BACK", () => Show(Screen_.Title), UIKit.Coral, 0.5f, 0, new Vector2(0, 28), new Vector2(250, 72), 30, Color.white);
        }

        static string Cap(string s) => "<b><size=108%><color=#d8541a>" + s + "</color></size></b>\n";

        // ================================================================== options
        RectTransform optRoot;
        const int VoiceTab = 3;

        void BuildOptions()
        {
            Dim(0.5f);
            var card = Win(1120, 880, "OPTIONS", UIKit.Aqua, "cog", out _);
            optRoot = UIKit.Node(card, "Tab");
            optRoot.Fill();
            FillOptions();
            BtnAt(card, "DONE", () =>
            {
                Options.Save();
                Show(optionsBack);
            }, UIKit.Coral, 0.5f, 0, new Vector2(0, 28), new Vector2(280, 76), 34, Color.white);
        }

        void FillOptions()
        {
            UIKit.Clear(optRoot);
            if (optTab != VoiceTab) VoiceChat.Test(false);
            string[] tn = { "VIDEO", "AUDIO", "VOICE", "CONTROLS" };
            int[] tabs = { 0, 1, VoiceTab, 2 };
            for (int i = 0; i < tn.Length; i++)
            {
                int t = tabs[i];
                bool on = optTab == t;
                BtnAt(optRoot, tn[i], () =>
                {
                    optTab = t;
                    FillOptions();
                }, on ? UIKit.Aqua : Skin.H("1c2f63"), 0.5f, 1, new Vector2((i - 1.5f) * 256, on ? -18 : -22), new Vector2(246, on ? 66 : 58),
                    on ? 29 : 25, on ? UIKit.Ink : Color.white);
            }
            if (optTab == VoiceTab)
            {
                FillVoice();
                return;
            }
            var body = OptBody(98, 116, 8);
            string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";
            switch (optTab)
            {
                case 0:
                    Row(body, "Resolution", r => Pick(r, Options.ResNames, Options.Res, v =>
                    {
                        Options.Res = v;
                        Options.ApplyDisplay();
                    }));
                    Row(body, "Display mode", r => Pick(r, Options.ModeNames, Options.Mode, v =>
                    {
                        Options.Mode = v;
                        Options.ApplyDisplay();
                    }));
                    Row(body, "Quality", r => Pick(r, Options.QualityNames, Options.Quality, v =>
                    {
                        Options.Quality = v;
                        Options.ApplyDisplay(false);
                    }));
                    Row(body, "VSync", r => Flip(r, Options.VSync, v =>
                    {
                        Options.VSync = v;
                        Options.ApplyDisplay(false);
                    }));
                    Row(body, "Ink outlines", r => Flip(r, Options.Outline == 1, v =>
                    {
                        Options.Outline = v ? 1 : 0;
                        Options.ApplyDisplay(false);
                    }));
                    Row(body, "Field of view", r => Slider(r, 60, 110, Options.Fov, v => Options.Fov = v, v => Mathf.RoundToInt(v) + "°"));
                    Row(body, "UI scale", r => Slider(r, 0.8f, 1.25f, Options.UiScale, v =>
                    {
                        Options.UiScale = v;
                        UIKit.ApplyScale();
                    }, Pct));
                    Row(body, "Show FPS", r => Flip(r, Options.ShowFps, v => Options.ShowFps = v));
                    break;
                case 1:
                    Row(body, "Master volume", r => Slider(r, 0, 1, Options.MasterVol, v => Options.MasterVol = v, Pct));
                    Row(body, "Music", r => Slider(r, 0, 1, Options.MusicVol, v => Options.MusicVol = v, Pct));
                    Row(body, "Radio", r => Flip(r, Radio.On, v => Radio.On = v));
                    Row(body, "Sound effects", r => Slider(r, 0, 1, Options.SfxVol, v => Options.SfxVol = v, Pct));
                    break;
                case 2:
                    Row(body, "Mouse sensitivity", r => Slider(r, 0.1f, 3f, Options.Sens, v => Options.Sens = v, v => v.ToString("0.00")));
                    Row(body, "Invert Y", r => Flip(r, Options.InvertY, v => Options.InvertY = v));
                    Row(body, "Head bob", r => Slider(r, 0, 1, Options.Bob, v => Options.Bob = v, Pct));
                    Row(body, "Camera shake", r => Slider(r, 0, 1, Options.Shake, v => Options.Shake = v, Pct));
                    var pc = Skin.PaperCard(body, 18, "Keys");
                    UIKit.Size(pc, 216);
                    var keys = KeyText.Make(pc, 24, UIKit.Ink, UIKit.Body, TextAlignmentOptions.Center, "T");
                    keys.Rt.Fill(12, 10, 12, 10);
                    keys.t.lineSpacing = 40;
                    keys.text =
                        "[W] [A] [S] [D] move   [Space] jump   [Shift] sprint   [Ctrl] crouch   [LMB] [RMB] use\n[1] - [8] tools   [E] interact   [F] pocket, open   [G] drop   [Q/R] turn\n[TAB] phone   [T] chat   [" + VoiceChat.TalkKeyName
                        + "] talk   [Z] [X] [H] emotes   [N] next song   [M] radio";
                    break;
            }
        }

        /// <summary>The space for a tab's rows.</summary>
        RectTransform OptBody(float top, float bottom, float gap)
        {
            var body = UIKit.Node(optRoot, "Body");
            body.Fill(48, bottom, 48, top);
            var vl = body.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = gap;
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            return body;
        }

        static RectTransform Row(Transform parent, string label, Action<RectTransform> control, float h = 66)
        {
            var row = UIKit.Panel(parent, new Color(0.01f, 0.03f, 0.13f, 0.5f), 18, "Row");
            row.raycastTarget = false;
            UIKit.Size(row, h);
            var l = UIKit.Text(row.transform, label, 27, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            l.rectTransform.Fill(24, 0, 0, 0);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            var holder = UIKit.Node(row.transform, "Ctl");
            holder.At(1, 0.5f, new Vector2(-14, 0), new Vector2(600, 54));
            control(holder);
            return row.rectTransform;
        }

        static void Pick(RectTransform r, string[] names, int at, Action<int> set)
        {
            ((RectTransform)Selector.Make(r, names, at, set).transform).Fill(0, 2, 0, 2);
        }

        static void Flip(RectTransform r, bool on, Action<bool> set)
        {
            ((RectTransform)ToggleSwitch.Make(r, on, set).transform).At(1, 0.5f, Vector2.zero, new Vector2(96, 46));
        }

        static void Slider(RectTransform parent, float min, float max, float val, Action<float> set, Func<float, string> fmt)
        {
            WaterSlider.Make(parent, min, max, val, set, fmt);
        }
    }
}

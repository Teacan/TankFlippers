using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Work: the job board, night jobs and the crew.</summary>
    public partial class Phone
    {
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
                    : j.Ill != Ailment.None ? "<color=#0f8f86>✚ TREATMENT</color> · "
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
                if (j.wish > 0)
                    y += Badge(card.transform, y, "castle", Skin.H(Wishes.Of(j).col), "DREAM TANK · " + Wishes.Of(j).name.ToUpper(),
                        "tip up to +$" + Wishes.StylePay(j, 1));
                if (j.twist != Twist.None)
                    y += Badge(card.transform, y, Wishes.Glyph(j.twist), Skin.H(Wishes.Col(j.twist)), Wishes.Title(j.twist), Wishes.Promise(j));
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
            if (m.tutorialDone && VetJobs.Open(m.Level) < VetJobs.Levels.Length) VetTeaser(list, m);
        }

        /// <summary>A coloured strip on a job card: what is special about it and what that pays. Returns the height it takes.</summary>
        static float Badge(Transform card, float y, string glyph, Color c, string title, string pay)
        {
            var b = UIKit.Panel(card, c, 14, "Badge");
            b.raycastTarget = false;
            b.rectTransform.At(0, 1, new Vector2(16, -y), new Vector2(498, 40));
            Skin.Glyph(b.transform, glyph, Color.white, 0, 0.5f, new Vector2(10, 0), 25);
            var t = UIKit.Text(b.transform, title, 18, Color.white, UIKit.Title, TextAlignmentOptions.MidlineLeft, "T");
            t.rectTransform.Fill(44, 0, 220, 0);
            var p = UIKit.Text(b.transform, pay, 17, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "P");
            p.rectTransform.Fill(230, 0, 14, 0);
            foreach (var x in new[] { t, p })
            {
                x.textWrappingMode = TextWrappingModes.NoWrap;
                x.enableAutoSizing = true;
                x.fontSizeMin = 11;
                x.fontSizeMax = x.fontSize;
            }
            return 46;
        }

        /// <summary>The vet's treatment jobs that are still to come: which kind of home at which level.</summary>
        void VetTeaser(RectTransform list, Meta m)
        {
            var card = Card(list, Mats.Hex("3a3f5c"), 112);
            Bub(card.transform, "vet", Skin.H("59617f"), 20, 16, 38);
            T(card.transform, "TREATMENT JOBS", 18, new Color(1, 1, 1, 0.75f), 72, 14, 300, 28, UIKit.Title);
            string s = "";
            for (int i = 0; i < VetJobs.Levels.Length; i++)
                s += (i > 0 ? " · " : "") + (m.Level >= VetJobs.Levels[i] ? "<color=#8cff5a>" + VetJobs.Homes[i] + "</color>"
                    : VetJobs.Homes[i] + " level " + VetJobs.Levels[i]);
            T(card.transform, "Sick animals need a hand. Dr. Gill calls you about:\n" + s, 17, new Color(1, 1, 1, 0.7f), 72, 42, 440, 60);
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

        /// <summary>How loud this friend's voice is for you, and a button that mutes them.</summary>
        void CrewVoice(Transform card, string who)
        {
            bool off = VoiceChat.VolumeOf(who) <= 0f;
            var bar = UIKit.Panel(card, new Color(0.02f, 0.05f, 0.18f, 0.72f), 16, "Voice");
            bar.rectTransform.At(0, 1, new Vector2(12, -112), new Vector2(496, 50));
            B(bar.transform, off ? "UNMUTE" : "MUTE", () => VoiceChat.SetVolume(who, off ? 1f : 0f),
                off ? UIKit.Coral : Skin.H("29356e"), 5, 5, 132, 40, 18, false, off ? "micoff" : "speaker");
            var r = UIKit.Node(bar.transform, "Volume");
            r.At(0, 0.5f, new Vector2(154, 0), new Vector2(330, 44));
            if (off) T(r, "You don't hear them.", 18, Color.white, 6, 0, 320, 44, null, TextAlignmentOptions.MidlineLeft);
            else WaterSlider.Make(r, 0.1f, 2f, VoiceChat.VolumeOf(who), v => VoiceChat.SetVolume(who, v),
                v => Mathf.RoundToInt(v * 100) + "%", false, 74, 21);
        }

        void BuildCrew()
        {
            var list = List();
            foreach (var p in NetPlayer.All)
            {
                int ch = CharArt.Clamp(p.CharId);
                bool voice = Options.VoiceOn && !p.IsOwner;
                var card = Card(list, CharArt.PlayerColors[ch], voice ? 172 : 110);
                var ri = UIKit.Node(card.transform, "Portrait").gameObject.AddComponent<RawImage>();
                ri.raycastTarget = false;
                ri.texture = Icons.Char(ch);
                ri.rectTransform.At(0, 1, new Vector2(8, -5), new Vector2(100, 100));
                T(card.transform, p.PlayerName + (p.IsOwner ? "  (you)" : ""), 28, UIKit.Ink, 118, 12, 390, 40, UIKit.Title);
                T(card.transform, CharArt.PlayerNames[ch] + " · " + CharArt.PlayerBlurbs[ch], 17, UIKit.Ink, 118, 50, 392, 54);
                if (voice) CrewVoice(card.transform, p.PlayerName);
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
                "[Z] wave   [X] dance   [H] high five   [T] chat   [" + VoiceChat.TalkKeyName + "] talk\n[RMB] shove with bare hands\nHose a friend, or slap them with a netted fish.",
                18, Color.white, 20, 46, 490, 112);
            ek.t.lineSpacing = 26;
        }
    }
}

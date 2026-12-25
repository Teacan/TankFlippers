using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Fishdex, messages, bank, shop, perks and trophies.</summary>
    public partial class Phone
    {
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
                T(sleep.transform, m.closed ? "Your sign says CLOSED: nobody buys anything overnight. Tanks get a bit dirty, new jobs appear."
                    : "Customers buy fish overnight, tanks get a bit dirty, new jobs appear.", 19, Color.white, 20, 46, 490, 56);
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
            if (w != null && w.locId == 0)
            {
                int charm = RoomItems.Charm(w), sooner = Mathf.RoundToInt(RoomItems.Pull(charm) * 100f);
                var deco = Card(list, Mats.Hex("f4f1ea"), 150);
                T(deco.transform, "CHARM " + charm, 24, UIKit.Ink, 20, 12, 300, 34, UIKit.Title);
                T(deco.transform, charm == 0 ? "Pictures, plants and odd things bring people in. So far there is nothing to look at."
                    : charm >= RoomItems.FullCharm ? "Everybody in town talks about your shop. Customers come " + sooner + "% sooner."
                    : "Customers come " + sooner + "% sooner because the shop looks nice. Every new piece in the sales room helps.",
                    17, UIKit.Navy3, 20, 46, 490, 48);
                B(deco.transform, "Decorate", () =>
                {
                    martCat = InteriorTab;
                    interior = 0;
                    Go(App.AquaMart);
                }, UIKit.Aqua, 14, 96, 170, 44, 20, true, "wall");
            }
            var help = Card(list, new Color(0, 0, 0, 0.3f), 400);
            T(help.transform, "HOW THE SHOP WORKS", 20, UIKit.Sun, 20, 14, 400, 30, UIKit.Title);
            T(help.transform,
                "• The sign by the front door opens and closes the shop.\n"
                    + "• Shoppers buy fish from clean, pretty tanks with clear water.\n"
                    + "• Dirty glass or murky water = angry reviews.\n"
                    + "• Fix broken gear on the <b>repair bench</b> in the back and resell or install it.\n"
                    + "• Buy new tanks in AquaMart > Setup.\n"
                    + "• Pictures and furniture: AquaMart > Interior. [Hold F] takes a piece down again.\n"
                    + "• Terrariums need a lamp, the right damp and someone who picks up the droppings.\n"
                    + "• A vivarium has a pool as well: fill it, hang in a pump, and mix animals that get along. Three happy kinds sell best.",
                18, Color.white, 20, 46, 490, 350);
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
    }
}

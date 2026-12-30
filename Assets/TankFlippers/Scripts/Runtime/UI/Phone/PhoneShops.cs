using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Spending money: AquaMart, FishMart, FishBay, the interior.</summary>
    public partial class Phone
    {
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

        /// <summary>Did a level-up bring anything like this that nobody has got yet?</summary>
        static bool AnyNew(System.Func<ItemDef, bool> like)
        {
            foreach (int id in Meta.I.fresh) if (ItemDB.Get(id) is ItemDef d && like(d)) return true;
            return false;
        }

        void BuildMart()
        {
            var m = Meta.I;
            var tabs = TabRow(8, 72, 5);
            for (int i = 0; i < CatNames.Length; i++)
            {
                int c = i;
                var tab = IconTab(tabs, CatNames[i], CatGlyphs[i], martCat == i, UIKit.Aqua, () =>
                {
                    martCat = c;
                    Rebuild(false);
                });
                NewDot(tab, AnyNew(d => d.cat == (c == InteriorTab ? ItemCat.Room : CatOf[c])));
            }
            if (martCat == InteriorTab) { BuildInterior(); return; }
            bool setup = martCat == SetupTab;
            if (setup)
            {
                var sub = TabRow(90);
                for (int i = 0; i < SetupNames.Length; i++)
                {
                    int p = i;
                    NewDot(Tab(sub, SetupNames[i], SetupGlyphs[i], setupPart == i, UIKit.Sun, () =>
                    {
                        setupPart = p;
                        Rebuild(false);
                    }, 18), AnyNew(d => d.cat == ItemCat.Tank && (d.backdrop >= 0 ? 2 : d.substrate >= 0 ? 1 : 0) == p));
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
                    NewDot(Tab(kind, kn[i], kg[i], martKind == i, kc[i], () => { martKind = k; Rebuild(false); }, 18),
                        AnyNew(d => d.cat == cat && (d.viv ? 2 : d.land ? 1 : 0) == k));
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
            items = items.OrderBy(d => m.fresh.Contains(d.id) ? 0 : 1).ToList(); // (what the last level brought is on top)
            foreach (var d in items)
            {
                bool isNew = m.fresh.Contains(d.id);
                bool owned = cat == ItemCat.Tool && m.upgrades.Contains(d.id);
                bool locked = d.rep > m.Level;
                var fx = d.cat == ItemCat.Plant ? Plants.Fx(d.model) : PlantFx.None;
                float dn;
                var card = Card(list, locked ? Mats.Hex("3a3f5c") : isNew ? Mats.Hex("ffeecb") : Mats.Hex("f4f1ea"), 150);
                var iconBg = Tile(card.transform, 13, 13, 124, 124, locked ? Skin.H("6a7398") : (Color?)null);
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.texture = Icons.Item(d);
                ri.raycastTarget = false;
                if (locked) ri.color = new Color(0, 0, 0, 0.6f);
                if (isNew)
                {
                    var sign = UIKit.Panel(card.transform, UIKit.Coral, 7, "New");
                    sign.rectTransform.At(0, 1, new Vector2(8, -8), new Vector2(58, 26));
                    UIKit.Text(sign.transform, "NEW", 16, Color.white, UIKit.Title, TMPro.TextAlignmentOptions.Center,
                        "T").rectTransform.Fill();
                }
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
            interior = 1;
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
            // things to put up, or what the walls and the floor are made of
            var kind = TabRow(90);
            NewDot(Tab(kind, "Decoration", "frame", interior == 0, UIKit.Sun, () => { interior = 0; Rebuild(false); }, 18),
                AnyNew(d => d.cat == ItemCat.Room));
            Tab(kind, "Walls and floors", "wall", interior == 1, UIKit.Sun, () => { interior = 1; Rebuild(false); }, 18);
            if (interior == 0) { BuildDecoration(); return; }
            var sub = TabRow(138, 42);
            for (int i = 0; i < ShopLooks.Parts; i++)
            {
                int p = i;
                Tab(sub, ShopLooks.PartNames[i], null, lookPart == i, UIKit.Sun, () =>
                {
                    lookPart = p;
                    Rebuild(false);
                }, 18);
            }
            var list = List(186);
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

        int interior, decoPage;

        /// <summary>Pictures, plants, rugs and curiosities for the shop (<see cref="RoomItems"/>).</summary>
        void BuildDecoration()
        {
            var m = Meta.I;
            var w = World.I;
            var sub = TabRow(138, 42, 4);
            for (int i = 0; i < RoomItems.Pages.Length; i++)
            {
                int p = i;
                NewDot(Tab(sub, RoomItems.Pages[i], null, decoPage == i, UIKit.Aqua, () =>
                {
                    decoPage = p;
                    Rebuild(false);
                }, 16), AnyNew(d => RoomItems.Get(d.model) is RoomItem x && x.page == p));
            }
            var list = List(186);
            var items = RoomItems.All.Where(x => x.page == decoPage && x.price > 0).OrderBy(x => m.fresh.Contains(x.id) ? 0 : 1)
                .ThenBy(x => x.level).ThenBy(x => x.price);
            foreach (var it in items)
            {
                bool isNew = m.fresh.Contains(it.id), locked = it.level > m.Level;
                int have = 0;
                if (w != null && w.locId == 0) foreach (var p in w.props.Values) if (p.def.model == it.m) have++;
                var card = Card(list, locked ? Mats.Hex("3a3f5c") : isNew ? Mats.Hex("ffeecb") : Mats.Hex("f4f1ea"), 168);
                var iconBg = Tile(card.transform, 12, 12, 144, 144, locked ? Skin.H("6a7398") : (Color?)null);
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(4, 4, 4, 4);
                ri.texture = Icons.Item(ItemDB.Get(it.id), 160, 160);
                ri.raycastTarget = false;
                if (locked) ri.color = new Color(0.45f, 0.45f, 0.55f, 1f);
                if (have > 0) Bub(card.transform, "check", Skin.Mint, 122, 6, 36);
                Color ink = locked ? Color.white : UIKit.Ink;
                T(card.transform, it.name, 22, ink, 170, 12, 344, 34, UIKit.Title);
                T(card.transform, it.desc, 16, ink * new Color(1, 1, 1, 0.8f), 170, 44, 340, 66);
                int price = m.Price(it.price), id = it.id;
                T(card.transform, (locked ? "<color=#ff8a8f>LVL " + it.level + "</color>" : UIKit.Money(price))
                    + "  <size=58%><color=#" + (locked ? "c8cce0" : "7a5ac8") + ">charm +" + it.charm + "</color></size>",
                    28, Mats.Hex("1f9a5a"), 170, 118, 240, 40, UIKit.Title);
                if (!locked)
                    B(card.transform, "BUY", () => Cmd(x => x.B(TF.Cmd.Buy).I(id).I(1)), m.money >= price ? UIKit.Coral
                        : new Color(0.5f, 0.5f, 0.55f), 14, 110, 116, 46, 24, true);
            }
            var note = Card(list, new Color(0, 0, 0, 0.25f), 84);
            K(note.transform, "Open the package with [F], look at a wall, the floor or the ceiling and press [LMB]. It pops up to full size.",
                18, Color.white, 16, 12, 500, 64);
        }

        /// <summary>For tests: AquaMart's page with room decoration.</summary>
        public void TestDecoration(int p)
        {
            martCat = InteriorTab;
            interior = 0;
            decoPage = p;
            GoPublic((int)App.AquaMart);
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
                if (s.bred) return false;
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
            if (fishFilter != 3) SpecialCard(list, m);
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

        /// <summary>One fish in a rare colour, every other day or so: the first parent for somebody's breeding plans.</summary>
        void SpecialCard(RectTransform list, Meta m)
        {
            var s = Morphs.Special(m.day, m.Level);
            if (s == null) return;
            bool sold = m.specialDay == m.day;
            var col = Skin.H(Morphs.Cols[(int)s.morph]);
            var card = Card(list, Color.Lerp(col, Color.white, 0.72f), 150);
            var iconBg = Tile(card.transform, 13, 34, 154, 104, col);
            var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
            ri.rectTransform.Fill(5, 5, 5, 5);
            ri.texture = Icons.Fish(s);
            ri.raycastTarget = false;
            if (sold) ri.color = new Color(0.4f, 0.4f, 0.45f, 0.8f);
            T(card.transform, "<color=#b0245a>★ SPECIAL OF THE DAY</color>  one only", 16, UIKit.Ink, 16, 7, 480, 26, UIKit.Bold);
            T(card.transform, s.name, 23, UIKit.Ink, 180, 34, 330, 34, UIKit.Title);
            T(card.transform, "A rare colour, and it runs in the family.", 15.5f, UIKit.Ink, 180, 66, 340, 24);
            int price = Morphs.SpecialPrice(s), id = s.id;
            T(card.transform, sold ? "Sold!" : UIKit.Money(price), 28, sold ? UIKit.Navy3 : Mats.Hex("1f9a5a"), 180, 94, 160, 40, UIKit.Title);
            if (!sold)
                B(card.transform, "BUY", () => Cmd(x => x.B(TF.Cmd.BuyFish).I(id).I(1)), m.money >= price ? UIKit.Coral
                    : new Color(0.5f, 0.5f, 0.55f), 14, 90, 104, 48, 23, true);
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
    }
}

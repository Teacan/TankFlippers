using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The Fishdex: everybody you met, their colours and their mixed children, and what a collection is worth.</summary>
    public partial class Phone
    {
        void BuildDex()
        {
            var m = Meta.I;
            int seen = m.DexCount(1), caught = m.DexCount(2), owned = m.DexCount(3);
            int colours = m.MorphCount();
            var top = UIKit.Text(page, "Seen <b>" + seen + "</b> · Caught <b>" + caught + "</b> · <color=#ffd040>Collected <b>" + owned
                + "</b></color> / " + FishDB.Count + (colours > 0 ? " · <color=#ffb0d0>Colours <b>" + colours + "</b></color>" : ""), 21, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Top");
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
                // (fish have a row of colours below their text: a flatter picture makes room for it)
                float up = s.critter == null ? 62 : 0;
                var iconBg = Tile(card.transform, 18, 18, 500, 300 - up, UIKit.RarityColor(s.rarity), 20);
                var life = UIKit.Node(iconBg, "Life");
                life.Fill(6, 6, 6, 6);
                life.gameObject.AddComponent<RectMask2D>();
                Skin.Life(life, 488, 288 - up, 9, 0, 0.55f);
                var ri = UIKit.Node(iconBg, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(8, 8, 8, 8);
                ri.texture = Icons.Fish(s, 480, s.critter == null ? 220 : 300);
                ri.raycastTarget = false;
                T(card.transform, s.name, 34, UIKit.Ink, 24, 326 - up, 480, 46, UIKit.Title);
                T(card.transform, "<i>" + s.latin + "</i>", 19, UIKit.Navy3, 24, 370 - up, 480, 30);
                T(card.transform, "<color=#" + UIKit.Hex(UIKit.RarityColor(s.rarity) * 0.75f) + "><b>" + s.rarity.ToString().ToUpper()
                    + "</b></color>  ·  " + (s.critter != null ? s.critter.BiomeName
                        : s.water == Water.Salt ? "Saltwater"
                        : s.water == Water.Brackish ? "Brackish"
                        : "Freshwater") + "  ·  " + s.cat + "  ·  ~" + Mathf.RoundToInt(s.length * 100) + " cm  ·  " + UIKit.Money(s.price),
                    up > 0 ? 17.5f : 19, UIKit.Ink, 24, 402 - up, 490, 56, UIKit.Bold);
                int dst = m.dex[s.id];
                if (s.critter == null) ColourRow(card.transform, s, m);
                string status = dst >= 3 ? "<color=#1f8a4a><b>COLLECTED</b></color> - it has lived in your shop."
                    : dst == 2 ? "<color=#c07a10><b>CAUGHT</b></color> on a job. Keep one in your shop to collect it."
                    : "<color=#5a6478><b>SEEN</b></color> only. Catch one and bring it home.";
                T(card.transform, status, 18, UIKit.Ink, 24, (up > 0 ? 434 : 458) - up, 490, 30);
                Hybrid mix = !s.bred ? null : System.Array.Find(s.critter != null ? Nests.Mixed : Breeding.Hybrids, q => q.Kid == s);
                T(card.transform,
                    s.desc + (mix != null ? "\n<color=#c0306a><b>Parents</b></color>  " + mix.a + " × " + mix.b : "") + (s.critter == null ? ""
                        : "\n\n<color=#b0642a><b>Home</b></color>  " + s.critter.Climate
                            + (s.critter.bask > 0 ? ", " + Mathf.RoundToInt(s.critter.bask) + " °C under the lamp" : "")
                            + (s.critter.pool != Water.None
                                ? "\n<color=#1f7a8a><b>Needs</b></color>  a vivarium with a " + s.critter.PoolName
                                : "") + "\n<color=#b0642a><b>Food</b></color>  " + s.critter.DietName
                            + (s.critter.climbs ? "   <color=#b0642a><b>Likes</b></color>  to climb" : "")), up > 0 ? 18.5f : 20, UIKit.Ink, 24, (up > 0 ? 464 : 492) - up, 486, 240);
                B(card.transform, "BACK", () =>
                {
                    dexSel = -1;
                    Rebuild(true);
                }, UIKit.Navy3, 20, 0, 150, 50, 24, false, "left").transform.GetComponent<RectTransform>()
                    .At(0.5f, 0, new Vector2(0, up > 0 ? 11 : 20), new Vector2(190, up > 0 ? 48 : 58));
                return;
            }
            var dt = TabRow(42, 42);
            string[] dn = { "All", "Fish", "Land", "Family" }, dg = { "dex", "fish", "lizard", "heart" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Tab(dt, dn[i], dg[i], dexFilter == i, i == 2 ? Skin.H("e0a24a") : i == 3 ? Skin.H("ff8ab4") : UIKit.Sky, () =>
                {
                    dexFilter = k;
                    Rebuild(false);
                }, 18);
            }
            var c = UIKit.ScrollList(page, out scroll, 10, 12);
            ((RectTransform)scroll.transform).Fill(0, 0, 0, 90);
            if (dexFilter == 0 || dexFilter == 3) Rewards(c, m);
            if (dexFilter == 3) { BuildFamily(c, m); return; }
            var gridGo = DexGrid(c);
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
                ColourDots(cell.transform, m.morphs[s.id]);
                if (st >= 1) Opens(cell, s.id);
            }
        }

        static RectTransform DexGrid(RectTransform c)
        {
            var gridGo = UIKit.Node(c, "Grid");
            var gl = gridGo.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(166, 150);
            gl.spacing = new Vector2(8, 8);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            gl.childAlignment = TextAnchor.UpperCenter;
            var fit = gridGo.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return gridGo;
        }

        /// <summary>A click on this cell opens the page of a species.</summary>
        void Opens(Image cell, int id)
        {
            var b = cell.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() =>
            {
                dexSel = id;
                Sfx.Play(SfxId.Click, 0.4f);
                Rebuild(false);
            });
            cell.gameObject.AddComponent<UIHover>();
        }

        /// <summary>A coloured dot for every variant that lived in the shop.</summary>
        static void ColourDots(Transform cell, byte have)
        {
            float x = 9;
            for (int k = 1; k <= Morphs.Kinds; k++)
            {
                if ((have & 1 << k - 1) == 0) continue;
                var d = Skin.Bubble(cell, 17, Skin.H(Morphs.Cols[k]), null, "Colour" + k);
                d.anchorMin = d.anchorMax = new Vector2(0, 0);
                d.anchoredPosition = new Vector2(x + 8, 42);
                x += 19;
            }
        }

        /// <summary>The page of a fish: its four rare colours, as shadows until you have had one.</summary>
        void ColourRow(Transform card, FishSpecies s, Meta m)
        {
            const float W = 118, Y = 562;
            T(card, "<b>Rare colours</b>  <color=#5a6478>born in your own tanks, now and then</color>", 17, UIKit.Ink, 24, Y - 28, 490, 26);
            for (int k = 1; k <= Morphs.Kinds; k++)
            {
                bool have = m.HasMorph(s, (Morph)k);
                var col = Skin.H(Morphs.Cols[k]);
                float x = 18 + (k - 1) * (W + 9);
                var tile = Tile(card, x, Y, W, 84, have ? col : Skin.H("9aa0b4"), 14);
                var ri = UIKit.Node(tile, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.texture = Icons.Fish(have ? FishDB.Get(Morphs.Id(s, (Morph)k)) : s);
                ri.color = have ? Color.white : new Color(0.1f, 0.1f, 0.2f, 0.75f);
                ri.raycastTarget = false;
                T(card, have ? "<b>" + Morphs.Names[k] + "</b>  $" + Morphs.Price(s, (Morph)k) : "<color=#5a6478>" + Morphs.Names[k] + "</color>", 15.5f, UIKit.Ink, x, Y + 87,
                    W, 24, null, TextAlignmentOptions.Top);
            }
        }

        // ---------------------------------------------------------------- rewards
        /// <summary>What the collection has earned: a line for each track, with the next reward (or the button that hands it over).</summary>
        void Rewards(RectTransform c, Meta m)
        {
            var card = Card(c, Mats.Hex("f4f1ea"), 190);
            T(card.transform, "COLLECTOR'S REWARDS", 20, UIKit.Ink, 20, 9, 400, 30, UIKit.Title);
            for (int k = 0; k < 3; k++)
            {
                var track = (DexGoals.Track)k;
                int i = DexGoals.Next(m, track), have = DexGoals.Have(m, track);
                float y = 40 + k * 48;
                var col = Skin.H(DexGoals.Cols[k]);
                if (i < 0)
                {
                    T(card.transform, "<b>" + DexGoals.Names[k] + "</b>  " + have + "  <color=#1f8a4a><b>all picked up</b></color>", 17.5f, UIKit.Ink, 20, y + 8, 400, 28);
                    continue;
                }
                var g = DexGoals.All[i];
                bool ready = have >= g.need;
                string gift = "$" + g.money.ToString("N0") + (g.gift != PM.None ? " + " + ItemDB.ByModel(g.gift).name : "");
                T(card.transform, "<b>" + DexGoals.Names[k] + "</b>  " + Mathf.Min(have, g.need) + " / " + g.need + "   <color=#1f8a4a><b>" + gift + "</b></color>", 17, UIKit.Ink, 20,
                    y, ready ? 380 : 480, 26);
                var bar = LiquidBar.Make(card.transform, ready ? 372 : 484, 15, col, "Bar" + k);
                bar.Rt.At(0, 1, new Vector2(20, -y - 27), new Vector2(ready ? 372 : 484, 15));
                bar.Set(have / (float)g.need, col);
                if (!ready) continue;
                int id = i;
                B(card.transform, "CLAIM", () => Cmd(x => x.B(TF.Cmd.DexClaim).B((byte)id)), UIKit.Coral, 14, y + 1, 108, 42, 20, true);
            }
        }

        // ---------------------------------------------------------------- family
        /// <summary>The mixed children (who their parents are is half known as soon as you know one of them) and every rare colour so far.</summary>
        void BuildFamily(RectTransform c, Meta m)
        {
            var how = Card(c, new Color(0, 0, 0, 0.3f), 92);
            T(how.transform, "Two grown-ups, clean water, a plant and some food: eggs overnight. Mark the tank <b>not for sale</b>, or a customer buys one of the parents.",
                17, new Color(1, 1, 1, 0.95f), 18, 11, 490, 74);
            var land = Card(c, new Color(0, 0, 0, 0.3f), 92);
            T(land.transform, "In a terrarium: the right climate, clean glass and a hiding place. Their eggs need an <b>incubator</b> (AquaMart, Setup). Special coats run in the family.",
                17, new Color(1, 1, 1, 0.95f), 18, 11, 490, 74);
            var both = new System.Collections.Generic.List<Hybrid>(Breeding.Hybrids);
            both.AddRange(Nests.Mixed);
            foreach (var h in both)
            {
                bool have = m.dex[h.Kid.id] >= 3;
                var card = Card(c, have ? Mats.Hex("f4f1ea") : new Color(0, 0, 0, 0.3f), 104);
                var tile = Tile(card.transform, 11, 11, 122, 82, have ? UIKit.RarityColor(h.Kid.rarity) : Skin.H("6a7090"), 14);
                var ri = UIKit.Node(tile, "Icon").gameObject.AddComponent<RawImage>();
                ri.rectTransform.Fill(5, 5, 5, 5);
                ri.texture = Icons.Fish(h.Kid);
                ri.color = have ? Color.white : new Color(0.05f, 0.05f, 0.14f, 0.9f);
                ri.raycastTarget = false;
                var ink = have ? UIKit.Ink : Color.white;
                T(card.transform, have ? h.Kid.name : "???", 23, ink, 148, 15, 370, 34, UIKit.Title);
                string Who(FishSpecies s) => m.dex[s.id] >= 1 ? s.name : "???";
                T(card.transform, (have ? "<color=#c0306a>♥</color>  " : "<color=#ff8ab4>♥</color>  ") + Who(h.A) + " × " + Who(h.B), 18, ink, 148, 50, 372, 28, UIKit.Bold);
                if (have) Opens(card, h.Kid.id);
                ColourDots(card.transform, m.morphs[h.Kid.id]);
            }
            var grid = DexGrid(c);
            foreach (var s in FishDB.All)
                for (int k = 1; k <= Morphs.Kinds; k++)
                {
                    if ((m.morphs[s.id] & 1 << k - 1) == 0) continue;
                    var v = FishDB.Get(Morphs.Id(s, (Morph)k));
                    var cell = UIKit.Panel(grid, Color.Lerp(Skin.H(Morphs.Cols[k]), Color.white, 0.25f), 16, "Cell");
                    Dress(cell, 16);
                    var ri = UIKit.Node(cell.transform, "Icon").gameObject.AddComponent<RawImage>();
                    ri.rectTransform.Fill(6, 34, 6, 6);
                    ri.texture = Icons.Fish(v);
                    ri.raycastTarget = false;
                    var l = UIKit.Text(cell.transform, v.name, 15, UIKit.Ink, UIKit.Bold, TextAlignmentOptions.Center, "N");
                    l.rectTransform.anchorMin = new Vector2(0, 0);
                    l.rectTransform.anchorMax = new Vector2(1, 0);
                    l.rectTransform.pivot = new Vector2(0.5f, 0);
                    l.rectTransform.sizeDelta = new Vector2(-8, 34);
                    l.rectTransform.anchoredPosition = new Vector2(0, 2);
                    l.textWrappingMode = TextWrappingModes.NoWrap;
                    l.overflowMode = TextOverflowModes.Ellipsis;
                    Opens(cell, s.id);
                }
        }
    }
}

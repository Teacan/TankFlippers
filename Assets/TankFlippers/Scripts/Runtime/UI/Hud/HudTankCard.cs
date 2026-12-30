using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The card of the tank you look at.</summary>
    public partial class HUD
    {
        // ================================================================== tank card (bottom-right)
        // A small card with the stats of the tank you're looking at: water, glass, gravel, fish. It lingers a moment after
        // you look away so it doesn't flicker while you work.
        RectTransform card;
        CanvasGroup cardCg;
        Image cardBand;
        TextMeshProUGUI cardTitle, cardSize, cardFoot, cardPlants;

        class CardRow
        {
            public RectTransform rt;
            public Image icon;
            public TextMeshProUGUI label, value;
            public LiquidBar bar;
            public string g;
        }

        readonly CardRow[] cardRows = new CardRow[5];
        readonly List<FishSpecies> cardFolk = new List<FishSpecies>();
        TankRt cardShown;
        float cardLinger, cardIn;
        const float CardW = 336;

        void BuildTankCard()
        {
            card = Skin.Glass(game, 22, "TankCard", 0.88f);
            card.At(1, 0, new Vector2(-20, 36), new Vector2(CardW, 192));
            cardCg = card.gameObject.AddComponent<CanvasGroup>();
            cardCg.alpha = 0;
            cardCg.blocksRaycasts = false;
            cardCg.interactable = false;
            cardBand = UIKit.Panel(card, UIKit.Aqua, 14, "Band");
            cardBand.raycastTarget = false;
            Skin.Candy(cardBand, 14);
            cardBand.rectTransform.anchorMin = new Vector2(0, 1);
            cardBand.rectTransform.anchorMax = Vector2.one;
            cardBand.rectTransform.pivot = new Vector2(0.5f, 1);
            cardBand.rectTransform.sizeDelta = new Vector2(-16, 42);
            cardBand.rectTransform.anchoredPosition = new Vector2(0, -8);
            Skin.Glyph(cardBand.transform, "tank", UIKit.Ink, 0, 0.5f, new Vector2(11, 1), 25);
            cardTitle = UIKit.Text(cardBand.transform, "", 23, UIKit.Ink, UIKit.Title, TextAlignmentOptions.MidlineLeft, "Title");
            cardTitle.enableAutoSizing = true;
            cardTitle.fontSizeMax = 23;
            cardTitle.fontSizeMin = 14;
            cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            cardSize = UIKit.Text(cardBand.transform, "", 17, new Color(0.03f, 0.08f, 0.16f, 0.85f), UIKit.Bold,
                TextAlignmentOptions.MidlineRight, "Size");
            cardSize.rectTransform.Fill(0, 3, 14, 0);
            cardSize.textWrappingMode = TextWrappingModes.NoWrap;
            for (int i = 0; i < cardRows.Length; i++)
            {
                var r = cardRows[i] = new CardRow();
                r.rt = UIKit.Node(card, "Row" + i);
                r.rt.At(0, 1, new Vector2(16, -58 - i * 32), new Vector2(CardW - 32, 28));
                r.icon = Skin.Glyph(r.rt, "drop", UIKit.Aqua, 0, 0.5f, Vector2.zero, 22);
                r.label = UIKit.Text(r.rt, "", 18, new Color(1, 1, 1, 0.95f), UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Label");
                r.label.rectTransform.At(0, 0.5f, new Vector2(29, 0), new Vector2(80, 28));
                r.label.textWrappingMode = TextWrappingModes.NoWrap;
                r.bar = LiquidBar.Make(r.rt, 130, 16, UIKit.Aqua, "Bar");
                r.bar.Rt.At(0, 0.5f, new Vector2(98, 0), new Vector2(130, 16));
                r.value = UIKit.Text(r.rt, "", 17.5f, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "Value");
                r.value.rectTransform.At(1, 0.5f, Vector2.zero, new Vector2(74, 28));
                r.value.textWrappingMode = TextWrappingModes.NoWrap;
            }
            cardRows[3].rt.gameObject.SetActive(false);
            cardRows[4].rt.gameObject.SetActive(false);
            Skin.Glyph(card, "fish", UIKit.Sun, 0, 0, new Vector2(15, 10), 25);
            cardFoot = UIKit.Text(card, "", 18.5f, new Color(1, 1, 1, 0.95f), UIKit.Body, TextAlignmentOptions.MidlineLeft, "Foot");
            cardFoot.rectTransform.At(0, 0, new Vector2(46, 9), new Vector2(CardW - 60, 28));
            cardFoot.textWrappingMode = TextWrappingModes.NoWrap;
            cardFoot.enableAutoSizing = true;
            cardFoot.fontSizeMin = 13;
            cardFoot.fontSizeMax = 18.5f;
            cardPlants = UIKit.Text(card, "", 16, new Color(0.75f, 1f, 0.7f, 0.95f), UIKit.Bold, TextAlignmentOptions.BottomLeft, "Plants");
            cardPlants.rectTransform.At(0, 0, new Vector2(18, 38), new Vector2(CardW - 34, 24));
            cardPlants.textWrappingMode = TextWrappingModes.NoWrap;
            cardPlants.overflowMode = TextOverflowModes.Ellipsis;
        }

        void UpdateTankCard(PlayerTools pt, float dt)
        {
            var t = pt != null && !UIState.CursorFree && pt.cardTank != null && pt.cardTank.v != null ? pt.cardTank : null;
            if (t != null) { cardShown = t; cardLinger = 1.4f; }
            else cardLinger -= dt;
            if (cardShown != null && (cardShown.v == null || World.I == null || !World.I.tanks.ContainsKey(cardShown.id)))
            {
                cardShown = null;
                cardLinger = 0;
            }
            bool show = cardShown != null && cardLinger > 0 && !(pt != null && pt.Inspecting);
            cardIn = Mathf.MoveTowards(cardIn, show ? 1 : 0, dt * (show ? 6f : 3.5f));
            cardCg.alpha = cardIn;
            float e = EaseOut(cardIn);
            card.anchoredPosition = new Vector2(-20 + (1 - e) * 60, 36);
            card.localScale = Vector3.one * (0.94f + 0.06f * e);
            if (cardShown == null || cardIn <= 0) return;
            var tk = cardShown;
            var v = tk.v;
            bool pond = v.spec.Pond;
            // header: kind, colour by water, volume
            cardTitle.text = v.title.Length > 0 ? v.title
                : tk.Viv ? "Vivarium"
                : tk.Land ? "Terrarium"
                : tk.shop ? "Display tank"
                : pond ? "Pond"
                : "Tank";
            Color wc = tk.Viv
                ? tk.v.spec.brack ? Skin.H("c9b36a") : Skin.H("4fc49a")
                : tk.Land ? Skin.H("e8a24a")
                : tk.type == Water.Salt ? UIKit.Sky
                : tk.type == Water.Brackish ? Skin.H("d0b070")
                : UIKit.Aqua;
            cardBand.color = Color.Lerp(cardBand.color, wc, 1 - Mathf.Exp(-10 * dt));
            var sz = v.spec.size;
            int litres = Mathf.RoundToInt(sz.x * sz.y * sz.z * v.K * v.K * v.K * 1000f / 10f) * 10;
            if (tk.Viv) litres = Mathf.RoundToInt(v.PoolLitres);
            string wt = tk.Viv
                ? tk.v.spec.brack ? "Brackish pool" : "Pool"
                : tk.Land ? "Dry"
                : tk.type == Water.Salt ? "Salt"
                : tk.type == Water.Brackish ? "Brackish"
                : "Fresh";
            cardTitle.rectTransform.Fill(43, 3, v.title.Length > 0 ? 88 : tk.Viv && tk.v.spec.brack ? 178 : 136, 0);
            cardSize.text =
                (v.title.Length > 0 ? "" : wt + " · ")
                    + (litres >= 1000 ? (litres >= 100000 ? (litres / 1000).ToString("N0") : (litres / 1000f).ToString("0.#")) + " m³"
                        : litres + " L");
            // rows: water, glass / walls, gravel / bottom; terrariums: heat, damp, glass, floor
            string wants = "";
            if (tk.Land)
            {
                bool any = World.I.ClimateWant(tk, out _, out _, out float t0, out float t1, out float h0, out float h1);
                Color Fit(float x, float a, float b, float slack, Color low, Color high) => x < a - slack ? low
                    : x > b + slack ? high
                    : Skin.H("6df03c");
                SetRow(0, "thermo", "Heat", Mathf.InverseLerp(14f, 40f, tk.temp), Fit(tk.temp, t0, t1, 0.6f, UIKit.Sky, UIKit.Coral),
                    Mathf.RoundToInt(tk.temp) + " °C");
                SetRow(1, "drop", "Damp", tk.hum / 100f, Fit(tk.hum, h0, h1, 1.5f, UIKit.Coral, UIKit.Sky), Mathf.RoundToInt(tk.hum) + "%");
                if (any) wants =
                    "<color=#ffd9a0>Wants "
                        + (Mathf.RoundToInt(t1) > Mathf.RoundToInt(t0) ? Mathf.RoundToInt(t0) + "–" + Mathf.RoundToInt(t1)
                            : Mathf.RoundToInt(t0).ToString()) + " °C, " + Mathf.RoundToInt(h0)
                        + (h1 - h0 > 1f ? "–" + Mathf.RoundToInt(h1) : "") + "%</color>";
            }
            else SetRow(0, "drop", "Water", tk.level, wc, tk.level < 0.02f ? "empty" : Mathf.RoundToInt(tk.level * 100) + "%");
            float glass = pond ? v.AvgGlassAbsClean(0) : (v.AvgGlassAbsClean(0) + v.AvgGlassAbsClean(1)) * 0.5f;
            int rg = tk.Viv ? 3 : tk.Land ? 2 : 1, rf = rg + 1;
            if (tk.Viv)
                SetRow(2, "drop", "Pool", tk.level, tk.level < 0.3f ? UIKit.Coral
                    : tk.murk > 0.3f ? Skin.H("b8a860")
                    : wc, tk.level < 0.02f ? "empty" : Mathf.RoundToInt(tk.level * 100) + "%");
            SetRow(rg, "sponge", pond ? "Walls" : "Glass", glass, Clean(glass), Mathf.FloorToInt(glass * 100) + "%");
            float grav = v.gravel != null ? v.gravel.Clean01 : 1f;
            if (tk.gravelOut > 0.97f && !pond) SetRow(rf, "gravel", "Floor", 0, UIKit.Coral, "none");
            else if (tk.gravelOut > 0.01f && !pond)
                SetRow(rf, "gravel", "Floor", 1 - tk.gravelOut, UIKit.Sun, Mathf.RoundToInt((1 - tk.gravelOut) * 100) + "% bed");
            else SetRow(rf, "gravel", pond ? "Bottom" : "Floor", grav, Clean(grav), Mathf.FloorToInt(grav * 100) + "%");
            // air: only while a pump is unplugged (or the air is still coming back)
            bool air = tk.airOut || tk.oxygen < 0.995f;
            if (tk.Land) air = false;
            bool four = air || tk.Land;
            if (cardRows[3].rt.gameObject.activeSelf != four) cardRows[3].rt.gameObject.SetActive(four);
            if (cardRows[4].rt.gameObject.activeSelf != tk.Viv) cardRows[4].rt.gameObject.SetActive(tk.Viv);
            // (the ocean park's plants are scenery)
            string plants = v.title.Length > 0 ? "" : Plants.Summary(Plants.In(World.I, tk.id), tk.Land, 2);
            int sn = World.I.GrowthCount(tk.id, World.Snail), cr = World.I.GrowthCount(tk.id, World.Crust);
            string grow =
                sn + cr > 0 ? "<color=#ffb060>" + (sn > 0 ? sn + " snail" + (sn > 1 ? "s" : "") : "") + (sn > 0 && cr > 0 ? " · " : "")
                    + (cr > 0 ? cr + " crust" : "") + "</color> <color=#ffffffa0>inside (" + (v.Giant ? "dive in!" : "shrink ray!")
                    + ")</color>"
                    : "";
            // what grows in there, the climate it should have, who gets along, and what clings to the glass: a line each
            string pl = plants.Length > 0 ? "<color=#8cff5a>✿</color> " + plants : "";
            int plLines = pl.Length > 0 ? 1 : 0;
            void Line(string s)
            {
                if (s.Length == 0) return;
                pl += (plLines++ > 0 ? "\n" : "") + s;
            }
            Line(PatientsLine(tk));
            Line(wants);
            if (tk.Land) Line(Company(tk));
            else if (tk.shop && World.I.locId == 0) NurseryLines(tk, Line);
            Line(grow);
            if (cardPlants.text != pl) cardPlants.text = pl;
            cardPlants.rectTransform.sizeDelta = new Vector2(CardW - 34, Mathf.Max(24, plLines * 24));
            float ch = 194 + (four ? 32 : 0) + (tk.Viv ? 32 : 0) + plLines * 25;
            if (Mathf.Abs(card.sizeDelta.y - ch) > 0.5f) card.sizeDelta = new Vector2(CardW, ch);
            if (air)
            {
                bool urgent = tk.airOut && tk.oxygen < 0.35f;
                var ac = tk.oxygen <= 0 ? UIKit.Coral : Color.Lerp(UIKit.Coral, UIKit.Sky, Mathf.InverseLerp(0.1f, 0.7f, tk.oxygen));
                if (urgent) ac = Color.Lerp(ac, Color.white, 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
                string av = tk.oxygen <= 0 ? "none!"
                    : tk.airOut && tk.airSecondsLeft >= 0 ? Mathf.CeilToInt(tk.airSecondsLeft) + " s"
                    : Mathf.FloorToInt(tk.oxygen * 100) + "%";
                SetRow(3, "bubbles", "Air", tk.oxygen, ac, av);
            }
            // footer: fish, health, murk
            int n = 0, sick = 0, dead = 0, swim = 0;
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tk.id)
            {
                n++;
                if (f.a.sp.critter == null) swim++;
                if (f.a.state == FishState.Dead) dead++;
                else if (f.a.sick > 0.3f) sick++;
            }
            string foot = "<b>" + n + "</b>" + (tk.Land ? n == 1 ? " animal" : " animals" : " fish");
            if (tk.Viv && swim > 0) foot = (n > swim ? "<b>" + (n - swim) + "</b> on land, " : "") + "<b>" + swim + "</b> in the pool";
            int mess = tk.Land ? World.I.Mess(tk.id) : 0;
            if (dead > 0) foot += "  <color=#ff7a7f>" + dead + " dead</color>";
            if (sick > 0) foot += "  <color=#ffd23f>" + sick + " sick</color>";
            if (tk.murk > 0.15f) foot += "  <color=#d8c890>cloudy</color>";
            int strandedN = 0;
            foreach (var f in World.I.fish.Values)
                if (f.c == FC.Tank && f.cid == tk.id && f.a.state != FishState.Dead && World.Stranded(tk, f.a.sp, true))
                    strandedN++;
            if (strandedN > 0) foot += "  <color=#ff7a7f>" + strandedN + " stranded!</color>";
            else if (tk.airOut && tk.oxygen > 0) foot += "  <color=#7cc8ff>pump unplugged</color>";
            if (mess > 0) foot += "  <color=#d8b070>" + mess + (mess == 1 ? " dropping" : " droppings") + "</color>";
            if (n == 0 && dead == 0 && tk.Land)
                foot = "<color=#ffffffaa>nobody home</color>" + (mess > 0 ? "  <color=#d8b070>" + mess + " to pick up</color>" : "");
            else if (n == 0 && dead == 0)
                foot = "<color=#ffffffaa>no fish</color>" + (tk.murk > 0.15f ? "  <color=#d8c890>cloudy</color>" : "");
            cardFoot.text = foot;
        }

        /// <summary>The nursery: eggs, young ones, and what the couple in here is up to tonight (or waiting for).</summary>
        static void NurseryLines(TankRt t, System.Action<string> line)
        {
            if (t.eggs != null)
                line("<color=#ffb48a>●</color> <color=#ffd9b8>" + t.eggs.kids.Length + (t.eggs.kids.Length == 1 ? " egg, hatches" : " eggs, hatch") + " tomorrow</color>");
            int young = 0, days = 0;
            foreach (var f in World.I.fish.Values)
                if (f.c == FC.Tank && f.cid == t.id && f.young > 0 && f.a.state != FishState.Dead) { young++; days = Mathf.Max(days, f.young); }
            if (young > 0) line("<color=#ffd9b8>" + young + " young, grown up in " + days + (days == 1 ? " day" : " days") + "</color>");
            if (t.eggs != null) return;
            foreach (var p in World.I.props.Values)
                if (p.tank == t.id && p.def.model == PM.EggNest)
                {
                    line("<color=#ffb48a>●</color> <color=#ffd9b8>" + p.count + (p.count == 1 ? " egg waits" : " eggs wait") + " for an incubator</color>");
                    return;
                }
            var all = Breeding.Couples(World.I, t);
            if (all.Count == 0) return;
            var l = all[0];
            bool mixed = Nests.Wild(l.a.a.sp) != Nests.Wild(l.b.a.sp);
            string who = mixed ? l.a.a.sp.name + " × " + l.b.a.sp.name : l.kid.name + " couple";
            if (l.need.Length > 0) line("<color=#ff8ab8>♥</color> <color=#ffffffb0>They'd like " + l.need + "</color>");
            else line("<color=#ff6fa8>♥</color> <color=#ffc8dc>" + who + ": " + Mathf.RoundToInt(l.chance * 100) + "% tonight" + (t.fed ? "" : ", more if fed") + "</color>");
        }

        /// <summary>Treatment jobs: the diagnosis (once somebody examined them) and how far the cure is.</summary>
        static string PatientsLine(TankRt t)
        {
            var ill = World.I.Patients(FC.Tank, t.id, out int all, out int unseen, out int waiting, out int well);
            if (ill == Ailment.None) return "";
            if (unseen > 0) return "<color=#7fe8dc>✚ " + all + (all == 1 ? " patient" : " patients") + ", not examined yet</color>";
            var d = Ailments.Get(ill);
            return "<color=#7fe8dc>✚ " + d.name + "</color>  <color=#ffffffb0>" + (well == all ? "cured" : waiting > 0 ? waiting + " to treat" : well + " of " + all + " cured") + "</color>";
        }

        /// <summary>A line about the company in a vivarium: who has a complaint, or that everybody is happy. (Terrariums only mention a
        /// missing pool.)</summary>
        string Company(TankRt t)
        {
            World.I.Residents(t, cardFolk);
            foreach (var s in cardFolk)
            {
                var k = World.Grumble(t, s, cardFolk, out var with);
                if (k != Community.Clash.None) return "<color=#ff9a7a>" + Community.Say(k, s, with) + "</color>";
            }
            if (!t.Viv || cardFolk.Count == 0) return "";
            int kinds = Community.Kinds(cardFolk, out bool pool, out bool land);
            if (World.I.Harmony(t)) return "<color=#8cff5a>A little world: " + kinds + " kinds, friends</color>";
            return kinds >= Community.Full && pool && land ? "<color=#ffffffb0>" + kinds + " kinds, all friends</color>"
                : kinds > 1 ? "<color=#ffffffb0>" + kinds + " kinds, room for more</color>"
                : "";
        }

        /// <summary>Dirty coral over yellow to clean green (straight from red to green went muddy in the middle).</summary>
        static Color Clean(float v) => v < 0.5f ? Color.Lerp(UIKit.Coral, UIKit.Sun, v * 2f)
            : Color.Lerp(UIKit.Sun, Skin.H("6df03c"), v * 2f - 1f);

        void SetRow(int i, string glyph, string label, float v01, Color c, string value)
        {
            var r = cardRows[i];
            if (r.g != glyph) { r.g = glyph; r.icon.sprite = IconPainter.Glyph(glyph); }
            r.label.text = label;
            r.bar.Set(v01, c);
            r.icon.color = Color.Lerp(c, Color.white, 0.25f);
            r.value.text = value;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Below the checklist: how the client's dream tank looks and how today's twist is going (both only ever pay extra).</summary>
    public partial class HUD
    {
        class BonusRow
        {
            public bool style;
            public RectTransform rt;
            public TextMeshProUGUI label, note, pct;
            public Image ring, disc;
            public float shown, pop, was;
        }

        readonly System.Collections.Generic.List<BonusRow> bonusRows = new System.Collections.Generic.List<BonusRow>();
        const float BonusH = 50;
        int rushTick = -1;

        /// <summary>Adds the rows; the height they take.</summary>
        float FillBonus(JobOffer j, float y)
        {
            foreach (var r in bonusRows) Destroy(r.rt.gameObject);
            bonusRows.Clear();
            if (j == null) return 0;
            float y0 = y;
            if (j.wish > 0) y -= AddBonus(y, true, "castle", Skin.H(Wishes.Of(j).col), "Dream tank: " + Wishes.Of(j).name);
            if (j.twist != Twist.None)
                y -= AddBonus(y, false, Wishes.Glyph(j.twist), Skin.H(Wishes.Col(j.twist)),
                    j.twist == Twist.Vip ? Wishes.VipName(j) : j.twist == Twist.Runaways ? "Runaways" : j.twist == Twist.Flood ? "Flooded room"
                        : "Rush job");
            return y0 - y;
        }

        float AddBonus(float y, bool style, string glyph, Color c, string title)
        {
            var r = new BonusRow { style = style };
            bonusRows.Add(r);
            var plate = UIKit.Panel(jobPanel, Color.Lerp(c, new Color(0.03f, 0.05f, 0.16f), 0.72f) * new Color(1, 1, 1, 0.9f), 14, "Bonus");
            r.rt = plate.rectTransform;
            r.rt.At(0, 1, new Vector2(10, y), new Vector2(JobW - 20, BonusH - 5));
            var ic = UIKit.Node(r.rt, "Icon");
            ic.At(0, 0.5f, new Vector2(24, 0), new Vector2(38, 38));
            ic.pivot = new Vector2(0.5f, 0.5f);
            Mid(Skin.Img(ic, Skin.Disc, Skin.Edge, "Back"), 39);
            Mid(Skin.Img(ic, Skin.Donut, Skin.H("1c2a5a"), "Track"), 38);
            r.ring = Mid(Skin.Img(ic, Skin.Donut, Color.Lerp(c, Color.white, 0.35f), "Ring", Image.Type.Filled), 38);
            r.ring.fillMethod = Image.FillMethod.Radial360;
            r.ring.fillOrigin = 2;
            r.ring.fillAmount = 0;
            r.disc = Mid(Skin.Img(ic, Skin.Disc, c, "Disc"), 27);
            Mid(Skin.Img(ic, IconPainter.Glyph(glyph), Color.white, "Glyph"), 19);
            r.label = UIKit.Text(r.rt, title, 18, Color.white, UIKit.Bold, TextAlignmentOptions.TopLeft, "L");
            r.label.rectTransform.Fill(52, 20, 118, 3);
            r.note = UIKit.Text(r.rt, "", 14, new Color(1, 1, 1, 0.82f), UIKit.Body, TextAlignmentOptions.BottomLeft, "N");
            r.note.rectTransform.Fill(52, 3, 118, 21);
            foreach (var t in new[] { r.label, r.note })
            {
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true;
                t.fontSizeMin = 10;
                t.fontSizeMax = t.fontSize;
            }
            r.pct = UIKit.Text(r.rt, "", 19, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "P");
            r.pct.rectTransform.At(1, 0.5f, new Vector2(-12, 0), new Vector2(112, 40));
            r.pct.textWrappingMode = TextWrappingModes.NoWrap;
            return BonusH;
        }

        void UpdateBonus(Meta m, JobOffer j, float dt)
        {
            foreach (var r in bonusRows)
            {
                float v = r.style ? m.style : j.twist == Twist.Rush ? Wishes.RushPay(j, m.jobTime) / Mathf.Max(1f, Wishes.RushPay(j, 0)) : m.twist;
                r.shown = Mathf.Lerp(r.shown, Mathf.Clamp01(v), 1 - Mathf.Exp(-7f * dt));
                r.ring.fillAmount = r.shown;
                int pay = 0;
                string note = "", right = null;
                if (r.style)
                {
                    pay = Wishes.StylePay(j, v);
                    note = Wishes.Say(m.styleHint, j);
                    right = Mathf.RoundToInt(v * 100) + "%";
                }
                else if (j.twist == Twist.Rush)
                {
                    pay = Wishes.RushPay(j, m.jobTime);
                    int left = Mathf.Max(0, Mathf.CeilToInt(Wishes.RushTime(j) - m.jobTime));
                    right = left / 60 + ":" + (left % 60).ToString("00");
                    note = left <= 0 ? "Too late. Do it nicely anyway" : "The bonus melts by the second";
                    if (left <= 60 && left > 0) r.pct.color = left % 2 == 0 ? Color.white : Skin.H("ff8a80");
                    if (left <= 10 && left > 0 && left != rushTick) { rushTick = left; Sfx.Play(SfxId.Clack, 0.25f, 1.6f); r.pop = 1; }
                }
                else if (j.twist == Twist.Vip)
                {
                    pay = Wishes.VipPay(j, v);
                    right = Mathf.RoundToInt(v * 100) + "%";
                    note = v <= 0 ? "Has called the lawyer" : v < 0.5f ? "Not amused. Handle with care" : "Happy. No floor, no long net rides";
                }
                else if (j.twist == Twist.Runaways)
                {
                    pay = Wishes.RunPay(j, v);
                    right = Mathf.RoundToInt(v * 100) + "%";
                    note = v >= 0.999f ? "Everybody is back home" : j.water == Water.Land ? "Catch them with the glove" : "Net them up, quick!";
                }
                else
                {
                    pay = Wishes.FloodPay(j, v);
                    right = Mathf.RoundToInt(v * 100) + "%";
                    note = v >= 0.97f ? "Dry as a biscuit" : "Mop up the dirty water";
                }
                if (r.note.text != note) r.note.text = note;
                r.pct.text = right + (pay > 0 ? "\n<size=74%><color=#a8ff9a>+$" + pay + "</color></size>" : "");
                if (v > r.was + 0.04f && r.was > 0) { r.pop = 1; }
                if (Mathf.Abs(v - r.was) > 0.04f) r.was = v;
                r.pop = Mathf.MoveTowards(r.pop, 0, dt * 2f);
                r.ring.transform.parent.localScale = Vector3.one * (1 + 0.35f * Mathf.Sin(r.pop * Mathf.PI));
            }
        }
    }
}

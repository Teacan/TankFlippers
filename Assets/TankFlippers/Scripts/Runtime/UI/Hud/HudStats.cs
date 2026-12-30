using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Top left: level, money, day, phone.</summary>
    public partial class HUD
    {
        // ================================================================== level, money, day, phone (top-left)
        RectTransform badge, moneyPill, coin, unreadDot;
        Image xpRing;
        TextMeshProUGUI levelT, moneyT, unreadT;
        Chip dayChip, debtChip, phoneChip;
        float moneyShown = float.NaN, moneyW = 200, badgePop, coinPop, xpShown;
        int moneySeen, unreadSeen;
        float unreadPop;

        void BuildStats()
        {
            moneyPill = Skin.Glass(game, 26, "Money", 0.86f);
            moneyPill.At(0, 1, new Vector2(66, -24), new Vector2(220, 56));
            coin = Skin.Bubble(moneyPill, 38, UIKit.Sun, "coin", "Coin", Skin.H("7a4a00"));
            coin.anchorMin = coin.anchorMax = new Vector2(0, 0.5f);
            coin.anchoredPosition = new Vector2(82, 0);
            moneyT = UIKit.Text(moneyPill, "$0", 38, UIKit.Lime, UIKit.Title, TextAlignmentOptions.MidlineLeft, "MoneyText");
            moneyT.rectTransform.Fill(108, 0, 0, 1);
            moneyT.textWrappingMode = TextWrappingModes.NoWrap;
            moneyT.enableVertexGradient = true;
            moneyT.colorGradient = new VertexGradient(Skin.H("e8ffd0"), Skin.H("e8ffd0"), Skin.H("6df03c"), Skin.H("6df03c"));
            moneyT.color = Color.white;

            badge = UIKit.Node(game, "Level");
            badge.At(0, 1, new Vector2(66, -66), new Vector2(100, 100));
            badge.pivot = new Vector2(0.5f, 0.5f);
            Mid(Skin.Img(badge, IconPainter.SoftRect(40, 18), new Color(0, 0.01f, 0.06f, 0.5f), "Shadow"),
                124).rectTransform.anchoredPosition = new Vector2(0, -5);
            Mid(Skin.Img(badge, Skin.Disc, Skin.Edge, "Back"), 100);
            Mid(Skin.Img(badge, Skin.Donut, Skin.H("27376e"), "Track"), 100);
            xpRing = Mid(Skin.Img(badge, Skin.Donut, UIKit.Aqua, "Xp", Image.Type.Filled), 100);
            xpRing.fillMethod = Image.FillMethod.Radial360;
            xpRing.fillOrigin = 2;
            Skin.Grad(xpRing, Skin.H("9dfff2"), UIKit.Aqua);
            var inner = Skin.Bubble(badge, 73, Skin.H("ffb824"), null, "Inner");
            inner.anchorMin = inner.anchorMax = new Vector2(0.5f, 0.5f);
            var cap = UIKit.Text(badge, "LEVEL", 11.5f, Skin.H("7a4200"), UIKit.Bold, TextAlignmentOptions.Center, "Cap");
            cap.rectTransform.At(0.5f, 0.5f, new Vector2(0, 20), new Vector2(70, 16));
            cap.characterSpacing = 4;
            levelT = UIKit.Heading(badge, "1", 40, Color.white, TextAlignmentOptions.Center);
            levelT.rectTransform.At(0.5f, 0.5f, new Vector2(0, -6), new Vector2(76, 48));
            levelT.characterSpacing = 0;
            levelT.textWrappingMode = TextWrappingModes.NoWrap;

            dayChip = Chip.Make(game, 32, 17, "sun", UIKit.Sun, null, 300, 0.8f, "Day");
            dayChip.rt.At(0, 1, new Vector2(122, -84), dayChip.rt.sizeDelta);
            debtChip = Chip.Make(game, 32, 17, "bank", UIKit.Coral, null, 400, 0.8f, "Debt");
            debtChip.rt.At(0, 1, new Vector2(230, -84), debtChip.rt.sizeDelta);
            phoneChip = Chip.Make(game, 42, 19, "phone", UIKit.Sky, null, 460, 0.84f, "Phone");
            phoneChip.rt.At(0, 1, new Vector2(20, -126), phoneChip.rt.sizeDelta);
            unreadDot = Skin.Bubble(phoneChip.rt, 28, UIKit.Coral, null, "Unread");
            unreadDot.anchorMin = unreadDot.anchorMax = new Vector2(0, 1);
            unreadDot.anchoredPosition = new Vector2(33, -9);
            unreadT = UIKit.Text(unreadDot, "", 16, Color.white, UIKit.Title, TextAlignmentOptions.Center, "N");
            unreadT.rectTransform.Fill(0, 1, 0, 0);
            unreadT.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void UpdateStats(Meta meta, float dt)
        {
            // the money counts up (or down) to what it is, and says by how much
            if (float.IsNaN(moneyShown)) moneyShown = moneySeen = meta.money;
            if (meta.money != moneySeen)
            {
                int d = meta.money - moneySeen;
                moneySeen = meta.money;
                coinPop = 1;
                var f = UIKit.Heading(game, (d > 0 ? "+" : "") + UIKit.Money(d), 30, d > 0 ? UIKit.Lime : UIKit.Coral);
                f.textWrappingMode = TextWrappingModes.NoWrap;
                float after = 108 + moneyT.GetPreferredValues(UIKit.Money(meta.money), 4000, 0).x + 24;
                f.rectTransform.At(0, 1, new Vector2(66 + Mathf.Max(moneyW, after) + 14, -34), new Vector2(240, 40));
                f.gameObject.AddComponent<FloatUp>();
                if (d > 0) Skin.Burst(moneyPill, 0, 0.5f, new Vector2(82, 0), 7, UIKit.Sun);
            }
            moneyShown = Mathf.Abs(moneyShown - meta.money) < 1.5f ? meta.money
                : Mathf.Lerp(moneyShown, meta.money, 1 - Mathf.Exp(-7f * dt));
            string ms = UIKit.Money(Mathf.RoundToInt(moneyShown));
            if (moneyT.text != ms) { moneyT.text = ms; moneyW = 108 + moneyT.GetPreferredValues(ms, 4000, 0).x + 24; }
            moneyPill.sizeDelta = new Vector2(Mathf.Lerp(moneyPill.sizeDelta.x, moneyW, 1 - Mathf.Exp(-14 * dt)), 56);
            coinPop = Mathf.MoveTowards(coinPop, 0, dt * 2.2f);
            coin.localScale = Vector3.one * (1 + 0.28f * Mathf.Sin(coinPop * Mathf.PI));
            coin.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(coinPop * 14f) * 16f * coinPop);

            levelT.text = meta.Level.ToString();
            xpShown = Mathf.Lerp(xpShown, meta.LevelProgress, 1 - Mathf.Exp(-5f * dt));
            xpRing.fillAmount = xpShown;
            badgePop = Mathf.MoveTowards(badgePop, 0, dt * 1.4f);
            badge.localScale = Vector3.one * (1 + 0.35f * badgePop * Mathf.Abs(Mathf.Sin(badgePop * 9f)));

            bool dark = World.I != null && World.I.info != null && World.I.locId >= 14 && World.I.locId <= 15;
            dayChip.Set("Day " + meta.day + (DayTime.Running ? "  <color=#ffffffb0>" + DayTime.Clock + "</color>" : ""));
            var dg = IconPainter.Glyph(dark ? "night" : DayTime.Running ? DayTime.Glyph : "sun");
            if (dayChip.icon.sprite != dg) dayChip.icon.sprite = dg;
            debtChip.Set(meta.debt > 0 ? "<color=#ffb3b0>Debt</color> " + UIKit.Money(meta.debt) : "<color=#8cff5a>Debt free!</color>");
            debtChip.icon.color = meta.debt > 0 ? UIKit.Coral : UIKit.Lime;
            debtChip.rt.anchoredPosition = new Vector2(122 + dayChip.Width + 8, -84);

            int unread = meta.Unread;
            phoneChip.Set(In.Prompt("[TAB]") + " Phone" + (unread > 0 ? "  <color=#ff9d98>" + unread + " new</color>" : ""));
            if (unread > unreadSeen) unreadPop = 1;
            unreadSeen = unread;
            unreadPop = Mathf.MoveTowards(unreadPop, 0, dt * 0.8f);
            if (unreadDot.gameObject.activeSelf != unread > 0) unreadDot.gameObject.SetActive(unread > 0);
            if (unread > 0)
            {
                unreadT.text = unread > 9 ? "9+" : unread.ToString();
                float wob = Mathf.Max(unreadPop, Mathf.Clamp01(Mathf.Sin(Time.unscaledTime * 0.9f) * 6f - 5f) * 0.6f);
                unreadDot.localScale = Vector3.one * (1 + 0.16f * wob);
                unreadDot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 22f) * 14f * wob);
            }
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The middle of the screen: crosshair, what you look at, what [E] would do.</summary>
    public partial class HUD
    {
        // ================================================================== crosshair, name aimTag, prompts
        Image dot, dotBack, ring, holdRing, holdBack;
        RectTransform aimTag, ask;
        CanvasGroup tagCg, askCg;
        const float AskY = 116f; // just above the hotbar
        float tagA, askA, askW = 200, askY = AskY;
        TextMeshProUGUI targetName, targetPct;
        LiquidBar targetBar;
        string tagKey = "";
        KeyText prompt, prompt2;
        string askKey = "";

        /// <summary>How high the words at the bottom of the screen reach right now (HudShy stands on top of them).</summary>
        public static float WordsTop => I == null || I.aimTag == null ? 0f : I.aimTag.anchoredPosition.y + I.aimTag.sizeDelta.y;

        void BuildAim()
        {
            holdBack = Mid(Skin.Img(game, Skin.Donut, new Color(0.02f, 0.03f, 0.12f, 0.62f), "HoldBack"), 64);
            holdRing = Mid(Skin.Img(game, Skin.Donut, UIKit.Sun, "Hold", Image.Type.Filled), 62);
            holdRing.fillMethod = Image.FillMethod.Radial360;
            holdRing.fillOrigin = 2;
            holdRing.fillAmount = 0;
            ring = Mid(Skin.Img(game,
                IconPainter.Make("aimring", p => IconPainter.Ring(IconPainter.Circle(p, Vector2.one * 0.5f, 0.44f), 0.034f), 96),
                new Color(1, 1, 1, 0.85f), "Ring"), 34);
            dotBack = Mid(Skin.Img(game, Skin.Disc, new Color(0.02f, 0.03f, 0.1f, 0.55f), "DotBack"), 11);
            dot = Mid(Skin.Img(game, Skin.Disc, Color.white, "Dot"), 7);

            // what you're looking at: name, how clean it is
            aimTag = Skin.Glass(game, 16, "Tag", 0.66f, null, null, false);
            aimTag.At(0.5f, 0, new Vector2(0, 180), new Vector2(200, 60));
            aimTag.pivot = new Vector2(0.5f, 0);
            tagCg = aimTag.gameObject.AddComponent<CanvasGroup>();
            tagCg.alpha = 0;
            tagCg.blocksRaycasts = false;
            targetName = UIKit.Text(aimTag, "", 23, Color.white, UIKit.Title, TextAlignmentOptions.Center, "TargetName");
            targetName.textWrappingMode = TextWrappingModes.NoWrap;
            targetName.overflowMode = TextOverflowModes.Ellipsis;
            targetBar = LiquidBar.Make(aimTag, 190, 15, UIKit.Aqua, "Clean");
            targetBar.Rt.anchorMin = targetBar.Rt.anchorMax = new Vector2(0.5f, 0);
            targetBar.Rt.pivot = new Vector2(0.5f, 0);
            targetBar.Rt.anchoredPosition = new Vector2(-29, 10);
            targetPct = UIKit.Text(aimTag, "", 21, Color.white, UIKit.Title, TextAlignmentOptions.MidlineLeft, "Pct");
            targetPct.rectTransform.At(0.5f, 0, new Vector2(74, 5), new Vector2(64, 26));
            targetPct.rectTransform.pivot = new Vector2(0, 0);
            targetPct.textWrappingMode = TextWrappingModes.NoWrap;

            // what you can do about it
            ask = Skin.Glass(game, 20, "Ask", 0.7f, null, null, false);
            ask.At(0.5f, 0, new Vector2(0, AskY), new Vector2(200, 50));
            ask.pivot = new Vector2(0.5f, 0);
            askCg = ask.gameObject.AddComponent<CanvasGroup>();
            askCg.alpha = 0;
            askCg.blocksRaycasts = false;
            prompt = KeyText.Make(ask, 22, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Prompt");
            prompt2 = KeyText.Make(ask, 17, new Color(0.86f, 0.94f, 1f, 0.95f), UIKit.Body, TextAlignmentOptions.Center, "Prompt2");
        }

        void UpdateAim(PlayerTools pt, float dt)
        {
            bool free = UIState.CursorFree, on = pt != null && !free;
            dot.enabled = dotBack.enabled = !free;
            ring.enabled = on && (pt.aimTank != null || pt.aimProp != null || pt.aimStation != null);
            // only the dot and the ring sit in the view; the words stand in a stack above the hotbar (over the name of the tool you just
            // picked and its how-to line, while those are up)
            float lift = Mathf.Max(nameCg.alpha > 0.02f ? 46f : 0f, hintCg.alpha > 0.02f ? 70f + hintTag.sizeDelta.y : 0f);
            askY = Mathf.Lerp(askY, AskY + lift, 1 - Mathf.Exp(-14f * dt));
            ask.anchoredPosition = new Vector2(0, askY);
            aimTag.anchoredPosition = new Vector2(0, askY + (askA > 0.02f ? ask.sizeDelta.y + 6 : 0));

            string name = on ? pt.targetName ?? "" : "";
            bool hasPct = on && pt.targetClean >= 0, tagOn = name.Length > 0 || hasPct;
            if (tagOn)
            {
                string key = name + (hasPct ? "|%" : "|");
                if (key != tagKey)
                {
                    tagKey = key;
                    targetName.text = name;
                    float nw = name.Length > 0 ? Mathf.Min(640, targetName.GetPreferredValues(name, 4000, 0).x) : 0,
                        h = (name.Length > 0 ? 34 : 0) + (hasPct ? 24 : 0) + (name.Length > 0 && hasPct ? 6 : 10);
                    aimTag.sizeDelta = new Vector2(Mathf.Max(nw + 40, hasPct ? 292 : 0), h);
                    targetName.rectTransform.Fill(18, hasPct ? 26 : 2, 18, 1);
                    targetBar.gameObject.SetActive(hasPct);
                    targetPct.gameObject.SetActive(hasPct);
                    if (hasPct) targetBar.Set(pt.targetClean, Color.Lerp(UIKit.Coral, UIKit.Aqua, pt.targetClean), true);
                }
                if (hasPct)
                {
                    float c = pt.targetClean;
                    bool done = c >= 0.995f;
                    targetBar.Set(c, done ? UIKit.Lime : Color.Lerp(UIKit.Coral, UIKit.Aqua, c));
                    targetPct.text = Mathf.FloorToInt(c * 100) + "%";
                    targetPct.color = done ? UIKit.Lime : Color.white;
                }
            }
            tagA = Mathf.MoveTowards(tagA, tagOn ? 1 : 0, dt * 9f);
            tagCg.alpha = tagA;
            aimTag.localScale = Vector3.one * (0.92f + 0.08f * tagA);

            string p1 = on ? In.Prompt(pt.prompt ?? "") : "", p2 = on ? In.Prompt(pt.prompt2 ?? "") : "";
            bool askOn = p1.Length + p2.Length > 0;
            if (askOn)
            {
                string key = p1 + "|" + p2;
                if (key != askKey)
                {
                    askKey = key;
                    prompt.text = p1;
                    prompt2.text = p2;
                    var a = prompt.Preferred(900);
                    var b = prompt2.Preferred(880);
                    float ha = p1.Length > 0 ? Mathf.Max(34, a.y) : 0, hb = p2.Length > 0 ? b.y + 3 : 0;
                    askW = Mathf.Max(p1.Length > 0 ? a.x + 4 : 0, p2.Length > 0 ? b.x + 4 : 0) + 44;
                    ask.sizeDelta = new Vector2(askA <= 0.01f ? askW : ask.sizeDelta.x, ha + hb + 16);
                    prompt.gameObject.SetActive(p1.Length > 0);
                    prompt2.gameObject.SetActive(p2.Length > 0);
                    prompt.Rt.At(0.5f, 1, new Vector2(0, -7), new Vector2(askW - 36, ha));
                    prompt2.Rt.At(0.5f, 1, new Vector2(0, -7 - ha), new Vector2(askW - 36, hb));
                }
            }
            ask.sizeDelta = new Vector2(Mathf.Lerp(ask.sizeDelta.x, askW, 1 - Mathf.Exp(-24 * dt)), ask.sizeDelta.y);
            askA = Mathf.MoveTowards(askA, askOn ? 1 : 0, dt * 9f);
            askCg.alpha = askA;
            ask.localScale = Vector3.one * (0.92f + 0.08f * askA);

            float hold = on ? pt.holdProgress : 0;
            holdRing.enabled = holdBack.enabled = hold > 0.02f;
            holdRing.fillAmount = hold;
            if (on)
            {
                dot.color = pt.Busy ? UIKit.Aqua : Color.white;
                float rs = pt.Busy ? 26 + Mathf.Sin(Time.time * 30) * 2 : 34;
                ring.rectTransform.sizeDelta = Vector2.Lerp(ring.rectTransform.sizeDelta, new Vector2(rs, rs), 1 - Mathf.Exp(-20 * dt));
                ring.color = pt.Busy ? new Color(0.5f, 1f, 0.95f, 0.95f) : new Color(1, 1, 1, 0.85f);
            }
        }
    }
}

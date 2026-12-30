using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>The shy customer's little panel, above the words at the bottom of the screen: whom they want to meet, how brave they are by
    /// now, and how much of it the animal has had. It also makes the animal in the glove tremble when it tenses up.</summary>
    [DefaultExecutionOrder(910)]
    public class HudShy : MonoBehaviour
    {
        const float W = 372f;
        RectTransform rt;
        CanvasGroup fade;
        TextMeshProUGUI title, alarm;
        LiquidBar trust, nerves;
        RectTransform trustRow, nerveRow;
        float a, tall, shake;
        int titleOf = -1;

        public static void Build(RectTransform game)
        {
            var g = Skin.Glass(game, 18, "Shy", 0.82f);
            g.At(0.5f, 0, new Vector2(0, 292), new Vector2(W, 48));
            g.pivot = new Vector2(0.5f, 0);
            var h = g.gameObject.AddComponent<HudShy>();
            h.rt = g;
            h.fade = g.gameObject.AddComponent<CanvasGroup>();
            h.fade.alpha = 0;
            h.fade.blocksRaycasts = false;
            h.title = UIKit.Text(g, "", 21, Color.white, UIKit.Title, TextAlignmentOptions.Center, "Title");
            h.title.rectTransform.anchorMin = new Vector2(0, 1);
            h.title.rectTransform.anchorMax = Vector2.one;
            h.title.rectTransform.pivot = new Vector2(0.5f, 1);
            h.title.rectTransform.sizeDelta = new Vector2(-24, 34);
            h.title.rectTransform.anchoredPosition = new Vector2(0, -7);
            h.title.textWrappingMode = TextWrappingModes.NoWrap;
            h.title.enableAutoSizing = true;
            h.title.fontSizeMax = 21;
            h.title.fontSizeMin = 14;
            h.trustRow = h.Row("heart", "Courage", new Color(1f, 0.44f, 0.66f), 44, out h.trust);
            h.nerveRow = h.Row("bang", "Nerves", UIKit.Sun, 78, out h.nerves);
            h.alarm = UIKit.Text(g, "!", 46, UIKit.Coral, UIKit.Title, TextAlignmentOptions.Center, "Alarm");
            h.alarm.rectTransform.At(1, 0, new Vector2(-16, 22), new Vector2(34, 54));
            h.alarm.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        RectTransform Row(string glyph, string label, Color c, float y, out LiquidBar bar)
        {
            var r = UIKit.Node(rt, label);
            r.At(0, 1, new Vector2(18, -y), new Vector2(W - 36, 26));
            Skin.Glyph(r, glyph, Color.Lerp(c, Color.white, 0.25f), 0, 0.5f, Vector2.zero, 23);
            var t = UIKit.Text(r, label, 18, new Color(1, 1, 1, 0.95f), UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Label");
            t.rectTransform.At(0, 0.5f, new Vector2(31, 0), new Vector2(90, 26));
            t.textWrappingMode = TextWrappingModes.NoWrap;
            bar = LiquidBar.Make(r, 196, 18, c, "Bar");
            bar.Rt.At(0, 0.5f, new Vector2(118, 0), new Vector2(196, 18));
            return r;
        }

        void LateUpdate()
        {
            var w = World.I;
            var s = w != null ? w.shy : null;
            Npc n = null;
            bool on = s != null && s.here && s.state < 2 && !UIState.CursorFree && w.npcs.TryGetValue(s.npc, out n) && n != null && PlayerController.Cam != null
                && Vector3.Distance(PlayerController.Cam.transform.position, n.transform.position) < 6f && Looking(n);
            float dt = Time.unscaledDeltaTime;
            a = Mathf.MoveTowards(a, on ? 1 : 0, dt * (on ? 6f : 4f));
            fade.alpha = a;
            if (s == null || a <= 0f) return;
            if (titleOf != s.npc * 8 + (int)s.want)
            {
                titleOf = s.npc * 8 + (int)s.want;
                title.text = "Would love to meet " + Shy.Names[(int)s.want];
            }
            bool busy = s.state == 1 || s.trust > 0.01f || s.nerves > 0.01f;
            tall = Mathf.Lerp(tall, busy ? 1 : 0, 1f - Mathf.Exp(-12f * dt));
            rt.sizeDelta = new Vector2(W, Mathf.Lerp(48, 116, tall));
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(rt.anchoredPosition.y, Mathf.Max(252f, HUD.WordsTop + 12f), 1f - Mathf.Exp(-14f * dt)));
            trustRow.gameObject.SetActive(tall > 0.8f);
            nerveRow.gameObject.SetActive(tall > 0.8f);
            trust.Set(s.trust, new Color(1f, 0.44f, 0.66f));
            nerves.Set(s.nerves, Color.Lerp(UIKit.Sun, UIKit.Coral, Mathf.InverseLerp(0.35f, 0.75f, s.nerves)));
            shake = Mathf.MoveTowards(shake, s.tense ? 1f : 0f, dt * 7f);
            alarm.gameObject.SetActive(shake > 0.02f && tall > 0.8f);
            alarm.rectTransform.localScale = Vector3.one * (shake * (1f + 0.18f * Mathf.Sin(Time.unscaledTime * 18f)));
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 41f) * 0.7f * shake);
            Tremble(w, s);
        }

        /// <summary>Only while you look their way (it would be in the way otherwise).</summary>
        static bool Looking(Npc n)
        {
            var c = PlayerController.Cam.transform;
            return Vector3.Angle(c.forward, n.transform.position + Vector3.up * 1.3f - c.position) < 34f;
        }

        void Tremble(World w, ShyRt s)
        {
            if (!s.tense || !w.fish.TryGetValue(s.uid, out var f) || f.c != FC.Net || f.v == null) return;
            var tr = f.v.transform;
            tr.position += new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Sin(Time.time * 83f), Mathf.Sin(Time.time * 67f)) * 0.0035f;
        }
    }
}

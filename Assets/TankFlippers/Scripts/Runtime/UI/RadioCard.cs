using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Calls back once a frame (small live parts on pages that are rebuilt otherwise).</summary>
    public class UiTick : MonoBehaviour
    {
        public Action tick;
        void Update() { if (tick != null) tick(); }
    }

    /// <summary>A row of bars that dance to the song on air.</summary>
    public class EqBars : MonoBehaviour
    {
        Image[] bars; float h, rest;
        public static EqBars Make(Transform parent, int n, float w, float h, Color c, float gap = 0.35f, float rest = 0.08f)
        {
            var root = UIKit.Node(parent, "Eq");
            var e = root.gameObject.AddComponent<EqBars>();
            root.sizeDelta = new Vector2(w, h);
            e.h = h; e.rest = rest; e.bars = new Image[n];
            float step = w / n, bw = step * (1 - gap);
            for (int i = 0; i < n; i++)
            {
                var b = UIKit.Panel(root, c, Mathf.Clamp(Mathf.RoundToInt(bw * 0.4f), 1, 6), "Bar");
                b.raycastTarget = false;
                b.rectTransform.At(0, 0, new Vector2(i * step + step * gap * 0.5f, 0), new Vector2(bw, h * rest));
                e.bars[i] = b;
            }
            return e;
        }
        void Update()
        {
            for (int i = 0; i < bars.Length; i++)
            {
                var s = bars[i].rectTransform.sizeDelta;
                s.y = h * Mathf.Lerp(rest, 1f, Radio.Bar(i, bars.Length));
                bars[i].rectTransform.sizeDelta = s;
            }
        }
    }

    /// <summary>"Now playing": slides in from the left when a new song starts, with its sleeve, and during a jingle with
    /// what DJ Clam has to say. Never takes a click.</summary>
    public class RadioCard : MonoBehaviour
    {
        static RadioCard inst;
        Canvas canvas; CanvasGroup group;
        RectTransform card;
        Image bg, cover, stripe; TextMeshProUGUI top, title, sub, hint; EqBars eq;
        float show, t; bool talk; int shown = -1, warm;
        const float W = 452, HH = 104;

        /// <summary>Show what is on for a few seconds.</summary>
        public static void Show()
        {
            if (inst == null)
            {
                var g = new GameObject("RadioCard"); DontDestroyOnLoad(g);
                inst = g.AddComponent<RadioCard>(); inst.Build();
            }
            inst.show = 6.5f; inst.shown = -1;
        }
        /// <summary>My radio was switched off: say so, briefly.</summary>
        public static void Off() { Show(); inst.show = 1.6f; }

        void OnDestroy() { if (canvas) Destroy(canvas.gameObject); if (inst == this) inst = null; }

        void Build()
        {
            canvas = UIKit.MakeCanvas("RadioCanvas", 31); // (over the title menu; the phone hides it)
            Destroy(canvas.GetComponent<GraphicRaycaster>());
            group = canvas.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            card = UIKit.Node(canvas.transform, "Card");
            var sh = UIKit.Node(card, "Shadow").gameObject.AddComponent<Image>(); sh.sprite = IconPainter.SoftRect(26, 18); sh.type = Image.Type.Sliced; sh.color = new Color(0, 0, 0.05f, 0.5f); sh.raycastTarget = false; sh.rectTransform.Fill(-14, -22, -14, -8);
            bg = UIKit.Panel(card, new Color(0.06f, 0.08f, 0.17f, 0.94f), 22, "Bg"); bg.rectTransform.Fill(); bg.raycastTarget = false;
            var rim = UIKit.Node(card, "Rim").gameObject.AddComponent<Image>(); rim.sprite = Tex.RoundRect(22, 2); rim.type = Image.Type.Sliced; rim.color = new Color(1, 1, 1, 0.16f); rim.raycastTarget = false; rim.rectTransform.Fill();
            stripe = UIKit.Panel(card, Color.white, 3, "Stripe"); stripe.rectTransform.At(0, 0, new Vector2(106, 9), new Vector2(W - 128, 5)); stripe.raycastTarget = false;
            cover = UIKit.Node(card, "Cover").gameObject.AddComponent<Image>(); cover.raycastTarget = false;
            cover.rectTransform.At(0, 0.5f, new Vector2(53, 0), new Vector2(84, 84)); cover.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            top = Line(106, 9, 250, 20, 14.5f, UIKit.Bold); top.characterSpacing = 3;
            title = Line(106, 28, W - 124, 32, 25, UIKit.Title);
            sub = Line(106, 60, W - 200, 24, 17, UIKit.Body); sub.color = new Color(1, 1, 1, 0.78f);
            hint = Line(0, 0, 100, 20, 14, UIKit.Bold); hint.rectTransform.At(1, 0, new Vector2(-18, 18), new Vector2(110, 22)); hint.alignment = TextAlignmentOptions.MidlineRight; hint.color = new Color(1, 1, 1, 0.6f);
            eq = EqBars.Make(card, 9, 72, 22, Color.white); ((RectTransform)eq.transform).At(1, 1, new Vector2(-18, -9), new Vector2(72, 22));
            t = 0; Place();
        }

        TextMeshProUGUI Line(float x, float y, float w, float h, float size, TMP_FontAsset f)
        {
            var l = UIKit.Text(card, "", size, Color.white, f, TextAlignmentOptions.MidlineLeft, "Line");
            l.rectTransform.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            l.textWrappingMode = TextWrappingModes.NoWrap; l.overflowMode = TextOverflowModes.Ellipsis;
            return l;
        }

        void Fill()
        {
            var s = Radio.Song; if (s == null) return;
            var st = Radio.Station; var now = Radio.Now;
            talk = Radio.Talking; shown = Radio.Version;
            cover.sprite = IconPainter.Cover(s);
            stripe.color = s.a;
            foreach (var b in eq.GetComponentsInChildren<Image>()) b.color = s.a;
            bool off = !Radio.On;
            string who = "";
            if (now.by != World.NoOne && World.I != null) { var p = NetPlayer.Get(now.by); if (p != null && NetPlayer.All.Count > 1) who = p.PlayerName; }
            string station = now.mood == Radio.Chase ? "RUN!" : st.name.ToUpperInvariant() + "  " + st.freq;
            top.text = off ? "RADIO OFF" : talk ? "DJ CLAM  ·  " + st.name.ToUpperInvariant() : who != "" ? "PICKED BY " + who.ToUpperInvariant() : station;
            top.color = now.mood == Radio.Chase && !off ? UIKit.Coral : Color.Lerp(st.col, Color.white, 0.35f);
            if (talk && !off)
            {
                title.gameObject.SetActive(false);
                sub.text = Radio.Line; sub.textWrappingMode = TextWrappingModes.Normal; sub.fontSize = 18; sub.color = Color.white;
                sub.rectTransform.At(0, 1, new Vector2(106, -30), new Vector2(W - 126, 54)); sub.alignment = TextAlignmentOptions.TopLeft;
            }
            else
            {
                title.gameObject.SetActive(true); title.text = s.title;
                sub.text = s.artist; sub.textWrappingMode = TextWrappingModes.NoWrap; sub.fontSize = 17; sub.color = new Color(1, 1, 1, 0.78f);
                sub.rectTransform.At(0, 1, new Vector2(106, -60), new Vector2(W - 236, 24)); sub.alignment = TextAlignmentOptions.MidlineLeft;
            }
            hint.text = In.PadActive || (talk && !off) ? "" : off ? "[M] on" : "[N] next";
        }

        void Update()
        {
            // paint one sleeve a frame while nobody is waiting for it, so opening the phone's radio doesn't hitch
            if (warm < RadioDB.Songs.Length && Time.frameCount % 3 == 0) IconPainter.Cover(RadioDB.Songs[warm++]);
            bool hide = Phone.IsOpen || UIState.PauseOpen || !Radio.HasSong;
            if (Radio.On && Radio.Talking) show = Mathf.Max(show, 5.5f); // (stays for the talk, then names the song)
            show -= Time.unscaledDeltaTime;
            float want = show > 0 && !hide ? 1 : 0;
            t = Mathf.MoveTowards(t, want, Time.unscaledDeltaTime * (want > 0 ? 2.6f : 3.6f));
            bool vis = t > 0;
            if (canvas.enabled != vis) canvas.enabled = vis;
            if (!vis) return;
            if (shown != Radio.Version || talk != Radio.Talking) Fill();
            Place();
            float k = 1 + 0.05f * Radio.Pulse;
            cover.rectTransform.localScale = new Vector3(k, k, 1);
            cover.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Radio.Beats * Mathf.PI) * 2.5f * (Radio.Playing ? 1 : 0));
        }

        void Place()
        {
            float e = 1 - Mathf.Pow(1 - t, 3);
            bool game = World.I != null;
            // in the game under the phone hint on the left; on the title in the top right corner
            if (game) card.At(0, 1, new Vector2(Mathf.Lerp(-W - 40, 20, e), -226), new Vector2(W, HH));
            else card.At(1, 1, new Vector2(Mathf.Lerp(W + 40, -24, e), -24), new Vector2(W, HH));
        }
    }
}

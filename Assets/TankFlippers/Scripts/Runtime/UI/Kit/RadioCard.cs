using System;
using TMPro;
using UnityEngine;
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
        Image[] bars;
        float h, rest;

        public static EqBars Make(Transform parent, int n, float w, float h, Color c, float gap = 0.35f, float rest = 0.08f)
        {
            var root = UIKit.Node(parent, "Eq");
            var e = root.gameObject.AddComponent<EqBars>();
            root.sizeDelta = new Vector2(w, h);
            e.h = h;
            e.rest = rest;
            e.bars = new Image[n];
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

    /// <summary>"Now playing": slides in at the bottom left when a new song starts, with its sleeve, and during a jingle with
    /// what DJ Clam has to say. Never takes a click.</summary>
    public class RadioCard : MonoBehaviour
    {
        static RadioCard inst;
        /// <summary>The card is out (the chat moves up over it then).</summary>
        public static bool Showing => inst != null && inst.show > 0 && inst.t > 0;
        Canvas canvas;
        CanvasGroup group;
        RectTransform card;
        Image cover, stripe;
        TextMeshProUGUI top, title, sub;
        KeyText hint;
        EqBars eq;
        float show, t;
        bool talk;
        int shown = -1, warm;
        const float W = 452, HH = 104, InGame = 0.86f, Low = 36;
        /// <summary>Its upper edge in the game, from the bottom of the screen.</summary>
        public const float Top = Low + HH * InGame;

        /// <summary>Show what is on for a few seconds.</summary>
        public static void Show()
        {
            if (inst == null)
            {
                var g = new GameObject("RadioCard");
                DontDestroyOnLoad(g);
                inst = g.AddComponent<RadioCard>();
                inst.Build();
            }
            inst.show = 6.5f;
            inst.shown = -1;
        }

        /// <summary>My radio was switched off: say so, briefly.</summary>
        public static void Off() { Show(); inst.show = 1.6f; }

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
            if (inst == this) inst = null;
        }

        void Build()
        {
            canvas = UIKit.MakeCanvas("RadioCanvas", 31); // (over the title menu; the phone hides it)
            Destroy(canvas.GetComponent<GraphicRaycaster>());
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            card = UIKit.Node(canvas.transform, "Card");
            var glass = Skin.Glass(card, 22, "Glass", 0.9f);
            glass.Fill();
            stripe = UIKit.Panel(card, Color.white, 3, "Stripe");
            stripe.rectTransform.At(0, 0, new Vector2(106, 9), new Vector2(W - 128, 5));
            stripe.raycastTarget = false;
            cover = UIKit.Node(card, "Cover").gameObject.AddComponent<Image>();
            cover.raycastTarget = false;
            cover.rectTransform.At(0, 0.5f, new Vector2(53, 0), new Vector2(84, 84));
            cover.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            top = Line(106, 9, 250, 20, 14.5f, UIKit.Bold);
            top.characterSpacing = 3;
            title = Line(106, 28, W - 124, 32, 25, UIKit.Title);
            sub = Line(106, 60, W - 200, 24, 17, UIKit.Body);
            sub.color = new Color(1, 1, 1, 0.78f);
            hint = KeyText.Make(card, 14, new Color(1, 1, 1, 0.75f), UIKit.Bold, TextAlignmentOptions.MidlineRight, "Hint");
            hint.Rt.At(1, 0, new Vector2(-18, 17), new Vector2(110, 24));
            hint.t.textWrappingMode = TextWrappingModes.NoWrap;
            eq = EqBars.Make(card, 9, 72, 22, Color.white);
            ((RectTransform)eq.transform).At(1, 1, new Vector2(-18, -9), new Vector2(72, 22));
            t = 0;
            Place();
        }

        TextMeshProUGUI Line(float x, float y, float w, float h, float size, TMP_FontAsset f)
        {
            var l = UIKit.Text(card, "", size, Color.white, f, TextAlignmentOptions.MidlineLeft, "Line");
            l.rectTransform.At(0, 1, new Vector2(x, -y), new Vector2(w, h));
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.overflowMode = TextOverflowModes.Ellipsis;
            return l;
        }

        void Fill()
        {
            var s = Radio.Song;
            if (s == null) return;
            var st = Radio.Station;
            var now = Radio.Now;
            talk = Radio.Talking;
            shown = Radio.Version;
            cover.sprite = IconPainter.Cover(s);
            stripe.color = s.a;
            foreach (var b in eq.GetComponentsInChildren<Image>()) b.color = s.a;
            bool off = !Radio.On;
            string who = "";
            if (now.by != World.NoOne && World.I != null)
            {
                var p = NetPlayer.Get(now.by);
                if (p != null && NetPlayer.All.Count > 1) who = p.PlayerName;
            }
            string station = now.mood == Radio.Chase ? "RUN!" : st.name.ToUpperInvariant() + "  " + st.freq;
            top.text = off ? "RADIO OFF"
                : talk ? "DJ CLAM  ·  " + st.name.ToUpperInvariant()
                : who != "" ? "PICKED BY " + who.ToUpperInvariant()
                : station;
            top.color = now.mood == Radio.Chase && !off ? UIKit.Coral : Color.Lerp(st.col, Color.white, 0.35f);
            if (talk && !off)
            {
                title.gameObject.SetActive(false);
                sub.text = Radio.Line;
                sub.textWrappingMode = TextWrappingModes.Normal;
                sub.fontSize = 18;
                sub.color = Color.white;
                sub.rectTransform.At(0, 1, new Vector2(106, -30), new Vector2(W - 126, 54));
                sub.alignment = TextAlignmentOptions.TopLeft;
            }
            else
            {
                title.gameObject.SetActive(true);
                title.text = s.title;
                sub.text = s.artist;
                sub.textWrappingMode = TextWrappingModes.NoWrap;
                sub.fontSize = 17;
                sub.color = new Color(1, 1, 1, 0.78f);
                sub.rectTransform.At(0, 1, new Vector2(106, -60), new Vector2(W - 236, 24));
                sub.alignment = TextAlignmentOptions.MidlineLeft;
            }
            hint.text = In.PadActive || (talk && !off) ? "" : off ? "[M] on" : "[N] next";
        }

        void Update()
        {
            // paint one sleeve a frame while nobody is waiting for it, so opening the phone's radio doesn't hitch
            if (warm < RadioDB.Songs.Length && Time.frameCount % 3 == 0) IconPainter.Cover(RadioDB.Songs[warm++]);
            bool hide = Phone.IsOpen || UIState.PauseOpen || !Radio.HasSong || Menus.Wide;
            if (Radio.On && Radio.Talking) show = Mathf.Max(show, 5.5f); // (stays for the talk, then names the song)
            show -= Time.unscaledDeltaTime;
            float want = show > 0 && !hide ? 1 : 0;
            t = Mathf.MoveTowards(t, want, Time.unscaledDeltaTime * (want > 0 ? 2.6f : 3.6f));
            bool vis = t > 0 && !PhotoMode.On;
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
            // in the game small in the bottom left corner, out of the way; on the title in the top right one
            card.localScale = Vector3.one * (game ? InGame : 1f);
            if (game) card.At(0, 0, new Vector2(Mathf.Lerp(-W - 40, 20, e), Low), new Vector2(W, HH));
            else card.At(1, 1, new Vector2(Mathf.Lerp(W + 40, -24, e), -24), new Vector2(W, HH));
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The phone's Radio app and the "now playing" widget on its home screen.</summary>
    public partial class Phone
    {
        string RadioKey() => Radio.Version + "|" + Radio.On + "|" + Mathf.RoundToInt(Options.MusicVol * 10) + "|" + Radio.Talking;

        /// <summary>A round button with a glyph; (x, y) = its centre from the parent's top left.</summary>
        Button Round(Transform p, string g, float x, float y, float s, Color bg, Color fg, System.Action act)
        {
            var root = Skin.Bubble(p, s, bg.a < 0.9f ? Color.Lerp(Skin.H("33408a"), Color.white, bg.a * 0.5f) : bg, g, "Btn_" + g, fg);
            root.At(0, 1, new Vector2(x, -y), new Vector2(s, s));
            root.pivot = new Vector2(0.5f, 0.5f);
            var img = root.Find("Disc").GetComponent<Image>();
            img.raycastTarget = true;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1);
            cb.selectedColor = Color.white;
            b.colors = cb;
            b.onClick.AddListener(() => { Sfx.Play(SfxId.Click, 0.5f); act(); });
            root.gameObject.AddComponent<UIHover>();
            return b;
        }

        static TextMeshProUGUI OneLine(TextMeshProUGUI t)
        {
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        static string Clock(float s)
        {
            int k = Mathf.Max(0, Mathf.FloorToInt(s));
            return k / 60 + ":" + (k % 60).ToString("00");
        }

        /// <summary>Home screen: what is on, skip and pause right there, a tap opens the app.</summary>
        void BuildRadioWidget()
        {
            var s = Radio.Song;
            var w = UIKit.Panel(page, new Color(0.08f, 0.04f, 0.26f, 0.55f), 26, "RadioWidget");
            w.rectTransform.At(0.5f, 1, new Vector2(0, -664), new Vector2(522, 108));
            var rim = UIKit.Node(w.transform, "Rim").gameObject.AddComponent<Image>();
            rim.sprite = Tex.RoundRect(26, 2);
            rim.type = Image.Type.Sliced;
            rim.color = new Color(1, 1, 1, 0.22f);
            rim.raycastTarget = false;
            rim.rectTransform.Fill();
            var btn = w.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Go(App.Radio));
            var cov = UIKit.Node(w.transform, "Cover").gameObject.AddComponent<Image>();
            cov.raycastTarget = false;
            cov.rectTransform.At(0, 0.5f, new Vector2(13, 0), new Vector2(84, 84));
            if (s != null) cov.sprite = IconPainter.Cover(s);
            else { cov.sprite = IconPainter.Glyph("radio"); }
            var top = OneLine(T(w.transform, Radio.On ? "RADIO  ·  " + Radio.Station.name.ToUpperInvariant() : "RADIO  ·  OFF", 15,
                Color.Lerp(Radio.Station.col, Color.white, 0.45f), 112, 14, 250, 22, UIKit.Bold));
            top.characterSpacing = 2;
            OneLine(T(w.transform, s != null ? s.title : "Flipper FM", 25, Color.white, 112, 35, 268, 34, UIKit.Title));
            OneLine(T(w.transform, s != null ? s.artist : "", 17, new Color(1, 1, 1, 0.75f), 112, 69, 268, 26));
            Round(w.transform, Radio.On ? "pause" : "play", 416, 54, 54, Color.white, Mats.Hex("4a2a9a"), () => Radio.On = !Radio.On);
            Round(w.transform, "next", 480, 54, 54, new Color(1, 1, 1, 0.22f), Color.white, () => Radio.Send(Radio.CmdNext));
        }

        void BuildRadio()
        {
            var s = Radio.Song;
            var now = Radio.Now;
            // ------------------------------------------------ now playing (stays put, the list scrolls below it)
            const float W = 536, H = 312;
            Color ca = s != null ? s.a : UIKit.Aqua, cb = s != null ? s.b : UIKit.Navy2;
            var np = UIKit.Panel(page, Color.Lerp(cb, new Color(0.07f, 0.06f, 0.2f), 0.45f), 26, "NowPlaying");
            np.rectTransform.At(0.5f, 1, new Vector2(0, -12), new Vector2(W, H));
            var rim = UIKit.Node(np.transform, "Rim").gameObject.AddComponent<Image>();
            rim.sprite = Tex.RoundRect(26, 2);
            rim.type = Image.Type.Sliced;
            rim.color = Color.Lerp(ca, Color.white, 0.3f) * new Color(1, 1, 1, 0.55f);
            rim.raycastTarget = false;
            rim.rectTransform.Fill();
            var csh = UIKit.Node(np.transform, "CoverShadow").gameObject.AddComponent<Image>();
            csh.sprite = IconPainter.SoftRect(26, 16);
            csh.type = Image.Type.Sliced;
            csh.color = new Color(0, 0, 0.05f, 0.5f);
            csh.raycastTarget = false;
            csh.rectTransform.At(0, 1, new Vector2(8, -14), new Vector2(176, 176));
            var cov = UIKit.Node(np.transform, "Cover").gameObject.AddComponent<Image>();
            cov.raycastTarget = false;
            if (s != null) cov.sprite = IconPainter.Cover(s);
            cov.rectTransform.At(0, 1, new Vector2(96, -94), new Vector2(152, 152));
            cov.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            string station = Radio.Station.name.ToUpperInvariant() + "  " + Radio.Station.freq;
            var on = OneLine(T(np.transform, !Radio.On ? "SWITCHED OFF" : now.mood == Radio.Chase ? "EMERGENCY BROADCAST" : station, 15,
                Color.Lerp(ca, Color.white, 0.4f), 188, 18, 330, 22, UIKit.Bold));
            on.characterSpacing = 2;
            var ti = T(np.transform, s != null ? s.title : "...", 31, Color.white, 188, 38, 334, 42, UIKit.Title);
            OneLine(ti);
            ti.enableAutoSizing = true;
            ti.fontSizeMin = 21;
            ti.fontSizeMax = 31;
            OneLine(T(np.transform, s != null ? s.artist : "", 19, new Color(1, 1, 1, 0.85f), 188, 78, 330, 28));
            var chip = UIKit.Panel(np.transform, new Color(1, 1, 1, 0.16f), 12, "Genre");
            chip.raycastTarget = false;
            var ct = UIKit.Text(chip.transform, s != null ? s.genre : "", 15, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "G");
            ct.rectTransform.Fill();
            ct.textWrappingMode = TextWrappingModes.NoWrap;
            chip.rectTransform.At(0, 1, new Vector2(188, -112), new Vector2(ct.GetPreferredValues().x + 24, 26));
            var eq = EqBars.Make(np.transform, 22, 330, 30, Color.Lerp(ca, Color.white, 0.15f), 0.3f);
            ((RectTransform)eq.transform).At(0, 1, new Vector2(188, -142), new Vector2(330, 30));
            // progress
            var bar = UIKit.Panel(np.transform, new Color(0, 0, 0, 0.35f), 4, "Bar");
            bar.raycastTarget = false;
            bar.rectTransform.At(0, 1, new Vector2(20, -184), new Vector2(W - 40, 8));
            var fill = UIKit.Panel(bar.transform, Color.Lerp(ca, Color.white, 0.2f), 4, "Fill");
            fill.raycastTarget = false;
            fill.rectTransform.At(0, 0.5f, Vector2.zero, new Vector2(8, 8));
            var dot = UIKit.Node(bar.transform, "Dot").gameObject.AddComponent<Image>();
            dot.sprite = Tex.CircleSprite;
            dot.raycastTarget = false;
            dot.rectTransform.At(0, 0.5f, Vector2.zero, new Vector2(16, 16));
            dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var t0 = T(np.transform, "0:00", 15, new Color(1, 1, 1, 0.75f), 20, 196, 90, 22, UIKit.Bold);
            T(np.transform, s != null ? Clock(s.len)
                : "", 15, new Color(1, 1, 1, 0.75f), W - 110, 196, 90, 22, UIKit.Bold, TextAlignmentOptions.TopRight);
            np.gameObject.AddComponent<UiTick>().tick = () =>
            {
                float len = Radio.HasSong ? Radio.Song.len : 1, k = Mathf.Clamp01(Radio.Pos / len);
                fill.rectTransform.sizeDelta = new Vector2(8 + (W - 48) * k, 8);
                dot.rectTransform.anchoredPosition = new Vector2(4 + (W - 48) * k, 0);
                t0.text = Clock(Radio.Pos);
                float z = 1 + 0.035f * Radio.Pulse;
                cov.rectTransform.localScale = new Vector3(z, z, 1);
            };
            // transport
            Round(np.transform, "prev", 60, 242, 56, new Color(1, 1, 1, 0.18f), Color.white, () => Radio.Send(Radio.CmdPrev));
            Round(np.transform, Radio.On ? "pause" : "play", 134, 242, 72, Color.white, cb, () => Radio.On = !Radio.On);
            Round(np.transform, "next", 208, 242, 56, new Color(1, 1, 1, 0.18f), Color.white, () => Radio.Send(Radio.CmdNext));
            // volume (the same slider as in the options)
            int v = Mathf.RoundToInt(Options.MusicVol * 10);
            void Vol(int d)
            {
                Options.MusicVol = Mathf.Clamp01((v + d) / 10f);
                Options.Save();
                Rebuild(true);
            }
            var minus = UIKit.Button(np.transform, "–", () => Vol(-1), Skin.H("4a56a0"), Color.white, 30, "VolDown");
            ((RectTransform)minus.transform).At(0, 1, new Vector2(276, -219), new Vector2(46, 46));
            var plus = UIKit.Button(np.transform, "+", () => Vol(1), Skin.H("4a56a0"), Color.white, 30, "VolUp");
            ((RectTransform)plus.transform).At(0, 1, new Vector2(470, -219), new Vector2(46, 46));
            for (int i = 0; i < 10; i++)
            {
                var pip = UIKit.Panel(np.transform, i < v ? Color.Lerp(ca, Color.white, 0.25f) : new Color(1, 1, 1, 0.16f), 3, "Pip");
                pip.raycastTarget = false;
                float ph = 10 + i * 2.6f;
                pip.rectTransform.At(0, 1, new Vector2(333 + i * 13, -(259 - ph)), new Vector2(8, ph));
            }
            string foot = Radio.Talking ? "DJ Clam: “" + Radio.Line + "”"
                : now.mood == Radio.Chase ? "This song will end when you are out of here."
                : "“" + Radio.Station.slogan + "”";
            if (now.by != World.NoOne && NetPlayer.All.Count > 1 && !Radio.Talking)
            {
                var p = NetPlayer.Get(now.by);
                if (p != null) foot = "Picked by " + p.PlayerName;
            }
            var ft = T(np.transform, foot, 16, new Color(1, 1, 1, 0.7f), 20, 280, W - 40, 26, UIKit.Body, TextAlignmentOptions.Center);
            OneLine(ft);
            ft.fontStyle = FontStyles.Italic;

            // ------------------------------------------------ stations and songs
            var list = List(H + 20);
            var grid = UIKit.Node(list, "Stations");
            UIKit.Size(grid, 162);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(262, 75);
            gl.spacing = new Vector2(12, 12);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            for (int i = 0; i < RadioDB.Stations.Length; i++)
            {
                var st = RadioDB.Stations[i];
                int si = i;
                bool cur = i == now.station;
                var tile = UIKit.Panel(grid, cur ? st.col : Color.Lerp(st.col, new Color(0.1f, 0.1f, 0.26f), 0.62f), 18, "Station" + i);
                Dress(tile, 18);
                var b = tile.gameObject.AddComponent<Button>();
                var cbk = b.colors;
                cbk.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1);
                b.colors = cbk;
                b.onClick.AddListener(() =>
                {
                    Sfx.Play(SfxId.Click, 0.5f);
                    if (si != Radio.Now.station) Radio.Send(Radio.CmdStation, si);
                });
                if (cur)
                {
                    var r = UIKit.Node(tile.transform, "Rim").gameObject.AddComponent<Image>();
                    r.sprite = Tex.RoundRect(18, 3);
                    r.type = Image.Type.Sliced;
                    r.color = Color.white;
                    r.raycastTarget = false;
                    r.rectTransform.Fill();
                }
                OneLine(T(tile.transform, st.name, 21, Color.white, 16, 11, 232, 30, UIKit.Title));
                OneLine(T(tile.transform, st.freq + (i == 3 ? "" : " FM") + "  ·  " + st.songs.Length + " songs", 16,
                    new Color(1, 1, 1, 0.82f), 16, 41, 220, 24, UIKit.Bold));
            }
            foreach (int id in Radio.Station.songs)
            {
                var g = RadioDB.Songs[id];
                int gi = id;
                bool cur = id == now.song;
                var row = Card(list, cur ? Color.Lerp(g.b, new Color(0.08f, 0.08f, 0.22f), 0.25f) : new Color(0.1f, 0.12f, 0.27f, 0.92f),
                    74);
                var b = row.gameObject.AddComponent<Button>();
                var cbk = b.colors;
                cbk.highlightedColor = new Color(0.86f, 0.86f, 0.95f, 1);
                b.colors = cbk;
                b.onClick.AddListener(() => { Sfx.Play(SfxId.Click, 0.5f); Radio.Send(Radio.CmdSong, gi); });
                var ci = UIKit.Node(row.transform, "Cover").gameObject.AddComponent<Image>();
                ci.sprite = IconPainter.Cover(g);
                ci.raycastTarget = false;
                ci.rectTransform.At(0, 0.5f, new Vector2(9, 0), new Vector2(56, 56));
                OneLine(T(row.transform, g.title, 21, cur ? Color.Lerp(g.a, Color.white, 0.4f)
                    : Color.white, 78, 11, 350, 30, UIKit.Title));
                OneLine(T(row.transform, g.artist + "  ·  " + g.genre, 16, new Color(1, 1, 1, 0.7f), 78, 40, 350, 24));
                if (cur)
                {
                    var e = EqBars.Make(row.transform, 5, 40, 28, Color.Lerp(g.a, Color.white, 0.2f));
                    ((RectTransform)e.transform).At(1, 0.5f, new Vector2(-20, 0), new Vector2(40, 28));
                }
                else T(row.transform, Clock(g.len), 16, new Color(1, 1, 1, 0.6f), 536 - 28 - 90, 26, 74, 24, UIKit.Bold,
                    TextAlignmentOptions.TopRight);
            }
            var note = KeyText.Make(list, 16, new Color(1, 1, 1, 0.8f), UIKit.Body, TextAlignmentOptions.Center, "Note");
            note.text =
                NetPlayer.All.Count > 1
                    ? "The crew shares one radio: whoever turns the knob turns it for everybody. Pause and volume are only yours."
                    : In.Prompt("[N] next song    [M] radio on / off, anywhere in the game");
            UIKit.Size(note, 46);
        }
    }
}

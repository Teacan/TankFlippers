using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The look of the whole interface, "wet and inked": dark tank glass with a light rim for the HUD, bars full of
    /// bubbling liquid, candy buttons, real key caps, and menu windows that are little aquariums (hood, lamp, water, gravel).
    /// Sprites are painted at twice their size, so they stay sharp at 1440p and 4K.</summary>
    public static class Skin
    {
        /// <summary>"rrggbb" to a colour (plain code: the art can be painted without the engine running).</summary>
        public static Color H(string s)
        {
            int v = Convert.ToInt32(s, 16);
            return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f, 1);
        }

        public static readonly Color GlassTop = H("1d4a78"), GlassLow = H("0b1531"), Edge = H("070b1a"),
            Paper = H("fff7e8"), PaperLow = H("f3e3c6"), WaterTop = H("2a86b4"), WaterLow = H("131c46"),
            Orange = H("ff9a3c"), Mint = H("3fdc97");

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Texture2D NewTex(int w, int h, string name, TextureWrapMode wrap = TextureWrapMode.Clamp, bool mip = false)
            => new Texture2D(w, h, TextureFormat.RGBA32, mip) { name = name, wrapMode = wrap, filterMode = mip ? FilterMode.Trilinear
                : FilterMode.Bilinear };

        /// <summary>Puts colour b over colour a.</summary>
        static Color Over(Color a, Color b)
        {
            float o = b.a + a.a * (1 - b.a);
            if (o <= 0.0001f) return Color.clear;
            var c = (b * b.a + a * (a.a * (1 - b.a))) / o;
            c.a = o;
            return c;
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        /// <summary>A nine-sliced rounded box painted by `f(p, d)`: p = position from the bottom left in UI units, d = distance to the
        /// edge (negative inside). The middle row and column stretch.</summary>
        static Sprite Slice(string key, int radius, int pad, Func<Vector2, float, Color> f)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            int half = radius + pad + 1, size = half * 2 * 2;
            float full = half * 2;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * 0.5f, (y + 0.5f) * 0.5f);
                    px[y * size + x] = f(p, IconPainter.Box(p, Vector2.one * full * 0.5f, Vector2.one * (full * 0.5f - pad), radius));
                }
            if (IconPainter.Dump != null) { IconPainter.Dump(key, size, size, px); return null; }
            var t = NewTex(size, size, key);
            t.SetPixels(px);
            t.Apply();
            float b = (half - 0.5f) * 2;
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200, 0, SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
            cache[key] = s;
            return s;
        }

        static float In_(float d, float soft = 0.5f) => Mathf.Clamp01(0.5f - d / (soft * 2f));

        // ------------------------------------------------------------------ overlays
        /// <summary>Over a flat button colour: ink edge, a shine along the top, a darker lip along the bottom.</summary>
        static Sprite ButtonShade(int r) => Slice("btnshade" + r, r, 0, (p, d) =>
        {
            float full = (r + 1) * 2;
            float up = IconPainter.Box(p - new Vector2(0, 6.5f), Vector2.one * full * 0.5f, Vector2.one * full * 0.5f - Vector2.one * 2.5f,
                r - 2.5f);
            float dn = IconPainter.Box(p + new Vector2(0, 5.5f), Vector2.one * full * 0.5f, Vector2.one * full * 0.5f - Vector2.one * 5f,
                r - 5f);
            float dn2 = IconPainter.Box(p, Vector2.one * full * 0.5f, Vector2.one * full * 0.5f - Vector2.one * 5f, r - 5f);
            var c = A(new Color(0.02f, 0.02f, 0.12f), 0.34f * Mathf.Clamp01(0.5f + up) * (p.y < full * 0.5f ? 1 : 0));
            c = Over(c, new Color(1, 1, 1, 0.5f * In_(dn2) * Mathf.Clamp01(0.5f + dn) * (p.y > full * 0.5f ? 1 : 0)));
            c = Over(c, A(Edge, Mathf.Clamp01(0.5f + (d + 2.6f))));
            c.a *= In_(d);
            return c;
        });

        /// <summary>The edge of a flat button: thin ink, a hint of shade along the bottom.</summary>
        static Sprite FlatEdge(int r) => Slice("flatedge" + r, r, 0, (p, d) =>
        {
            float full = (r + 1) * 2,
                up = IconPainter.Box(p - new Vector2(0, 3.2f), Vector2.one * full * 0.5f, Vector2.one * full * 0.5f - Vector2.one * 1.6f,
                    r - 1.6f);
            var c = Over(A(new Color(0.02f, 0.02f, 0.12f), 0.22f * Mathf.Clamp01(0.5f + up) * (p.y < full * 0.5f ? 1 : 0)),
                A(Edge, 0.9f * Mathf.Clamp01(0.5f + (d + 1.7f))));
            c.a *= In_(d);
            return c;
        });

        /// <summary>The rim of a glass panel: ink outside, a light line inside.</summary>
        static Sprite GlassRim(int r) => Slice("glassrim" + r, r, 0, (p, d) =>
        {
            var c = new Color(0.75f, 0.92f, 1f, 0.62f * Mathf.Clamp01(1.4f - Mathf.Abs(d + 3.6f)));
            c = Over(c, A(Edge, 0.92f * Mathf.Clamp01(0.5f + (d + 2.4f))));
            c.a *= In_(d);
            return c;
        });

        /// <summary>Cream paper: ink edge, a shade along the bottom.</summary>
        static Sprite PaperEdge(int r) => Slice("paperedge" + r, r, 0, (p, d) =>
        {
            float full = (r + 1) * 2;
            float up = IconPainter.Box(p - new Vector2(0, 5f), Vector2.one * full * 0.5f, Vector2.one * full * 0.5f - Vector2.one * 2.5f,
                r - 2.5f);
            var c = A(new Color(0.35f, 0.18f, 0.05f), 0.2f * Mathf.Clamp01(0.5f + up) * (p.y < full * 0.5f ? 1 : 0));
            c = Over(c, A(Edge, Mathf.Clamp01(0.5f + (d + 2.6f))));
            c.a *= In_(d);
            return c;
        });

        /// <summary>A key cap: cream top, a thick lip below, ink round it.</summary>
        static Sprite KeyCap() => Slice("keycap", 7, 0, (p, d) =>
        {
            float full = 16;
            float top = IconPainter.Box(p - new Vector2(0, 1.7f), Vector2.one * full * 0.5f,
                new Vector2(full * 0.5f - 1.8f, full * 0.5f - 3.4f), 5f);
            var c = Color.Lerp(H("b9a98c"), H("fffdf6"), In_(top));
            c = Over(c, A(Edge, Mathf.Clamp01(0.5f + (d + 1.8f))));
            c.a = In_(d);
            return c;
        });

        public static Sprite KeyCapSprite => KeyCap();

        public static Sprite Disc => IconPainter.Make("disc", p => IconPainter.Circle(p, Vector2.one * 0.5f, 0.492f), 192);
        static Sprite DiscRing =>
            IconPainter.Make("discring", p => IconPainter.Ring(IconPainter.Circle(p, Vector2.one * 0.5f, 0.462f), 0.03f), 192);
        /// <summary>A thick ring for radial fills.</summary>
        public static Sprite Donut =>
            IconPainter.Make("donut", p => IconPainter.Ring(IconPainter.Circle(p, Vector2.one * 0.5f, 0.43f), 0.058f), 192);

        static Sprite DiscShine =>
            IconPainter.Make("discshine",
                p => Mathf.Max(IconPainter.Circle(p, Vector2.one * 0.5f, 0.41f), 0.30f - (p - new Vector2(0.5f, 0.36f)).magnitude), 192);

        public static Sprite BubbleRing
        {
            get
            {
                if (cache.TryGetValue("bubble", out var s) && s != null) return s;
                var t = NewTex(64, 64, "bubble", TextureWrapMode.Clamp, true);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        var p = new Vector2((x + 0.5f) / 64f, (y + 0.5f) / 64f);
                        float d = IconPainter.Circle(p, Vector2.one * 0.5f, 0.46f) * 64f;
                        float a = 0.10f * In_(d) + 0.62f * Mathf.Clamp01(1.6f - Mathf.Abs(d + 2.4f))
                            + 0.85f * In_(IconPainter.Circle(p, new Vector2(0.34f, 0.67f), 0.085f) * 64f);
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
                    }
                t.Apply(true);
                return cache["bubble"] = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100);
            }
        }

        /// <summary>White at the top fading to nothing at the bottom.</summary>
        public static Sprite FadeDown
        {
            get
            {
                if (cache.TryGetValue("fadedown", out var s) && s != null) return s;
                var t = NewTex(4, 64, "fadedown");
                for (int y = 0; y < 64; y++) for (int x = 0; x < 4; x++)
                {
                    float v = (y + 0.5f) / 64f;
                    t.SetPixel(x, y, new Color(1, 1, 1, v * v));
                }
                t.Apply();
                return cache["fadedown"] = Sprite.Create(t, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100);
            }
        }

        /// <summary>A shaft of lamp light, wide at the bottom, soft at the sides.</summary>
        static Sprite Shaft
        {
            get
            {
                if (cache.TryGetValue("shaft", out var s) && s != null) return s;
                var t = NewTex(64, 128, "shaft");
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float v = (y + 0.5f) / 128f, w = Mathf.Lerp(0.5f, 0.16f, v), u = Mathf.Abs((x + 0.5f) / 64f - 0.5f) / w;
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - u) * Mathf.SmoothStep(0, 1, v)));
                    }
                t.Apply();
                return cache["shaft"] = Sprite.Create(t, new Rect(0, 0, 64, 128), new Vector2(0.5f, 1f), 100);
            }
        }

        static Texture2D pebbles;

        /// <summary>A strip of inked aquarium gravel (tiles sideways).</summary>
        public static Texture2D Pebbles()
        {
            if (pebbles) return pebbles;
            const int W = 1024, H = 128;
            var px = new Color[W * H];
            var rng = new System.Random(11);
            Color[] cols = { Skin.H("e8b878"), Skin.H("c98d58"), Skin.H("f3d6a2"), Skin.H("8fb0b8"), Skin.H("d97f6a"), Skin.H("b7a28e"),
                Skin.H("6fc4b4") };
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int row = 0; row < 7; row++)
                for (int i = 0; i < 34; i++)
                {
                    // back rows first: every stone overlaps the ones behind it
                    float cx = (i + R(0, 0.9f)) * W / 34f, cy = 104 - row * 17 + R(-6, 6), rx = R(15, 25), ry = rx * R(0.62f, 0.86f),
                        rot = R(-0.5f, 0.5f);
                    var col = Color.Lerp(cols[rng.Next(cols.Length)], new Color(0.08f, 0.12f, 0.28f), 0.36f - row * 0.045f);
                    float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
                    int ext = (int)rx + 3;
                    for (int y = Mathf.Max(0, (int)(cy - ext)); y < Mathf.Min(H, cy + ext); y++)
                        for (int x = (int)(cx - ext); x < cx + ext; x++)
                        {
                            float dx = x - cx, dy = y - cy, u = (dx * cs + dy * sn) / rx, v = (-dx * sn + dy * cs) / ry,
                                d = (Mathf.Sqrt(u * u + v * v) - 1) * ry;
                            if (d > 1) continue;
                            var c = Color.Lerp(col, Color.white, Mathf.Clamp01(v * 0.45f - u * 0.18f) * 0.55f);
                            c = Color.Lerp(c, new Color(0.05f, 0.05f, 0.16f), Mathf.Clamp01(-v * 0.5f) * 0.45f);
                            c = Color.Lerp(c, Edge, Mathf.Clamp01(d + 3.4f));
                            c.a = Mathf.Clamp01(0.5f - d);
                            int k = y * W + (x % W + W) % W;
                            px[k] = Over(px[k], c);
                        }
                }
            for (int y = 0; y < 40; y++) for (int x = 0; x < W; x++)
                if (px[y * W + x].a < 1) px[y * W + x] = Over(A(Edge, 1), px[y * W + x]);
            if (IconPainter.Dump != null) { IconPainter.Dump("pebbles", W, H, px); return null; }
            pebbles = NewTex(W, H, "pebbles", TextureWrapMode.Repeat, true);
            pebbles.SetPixels(px);
            pebbles.Apply(true);
            return pebbles;
        }

        // ------------------------------------------------------------------ building blocks
        public static Image Img(Transform parent, Sprite s, Color c, string name, Image.Type type = Image.Type.Simple)
        {
            var i = UIKit.Node(parent, name).gameObject.AddComponent<Image>();
            i.sprite = s;
            i.color = c;
            i.type = type;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>A vertical gradient on an image (absolute colours).</summary>
        public static VGrad Grad(Image i, Color top, Color low)
        {
            var g = i.GetComponent<VGrad>();
            if (g == null) g = i.gameObject.AddComponent<VGrad>();
            g.tint = false;
            g.top = top;
            g.low = low;
            i.SetVerticesDirty();
            return g;
        }

        /// <summary>A piece of tank glass: soft shadow, deep-water gradient, light rim. Put content into the returned rect.</summary>
        public static RectTransform Glass(Transform parent, int radius, string name, float alpha = 0.88f, Color? top = null,
            Color? low = null, bool shadow = true)
        {
            var root = UIKit.Node(parent, name);
            if (shadow)
            {
                var sh = Img(root, IconPainter.SoftRect(radius, 20), new Color(0, 0.01f, 0.06f, 0.42f), "Shadow", Image.Type.Sliced);
                sh.rectTransform.Fill(-16, -22, -16, -10);
            }
            var body = Img(root, Tex.RoundRect(radius), Color.white, "Body", Image.Type.Sliced);
            body.rectTransform.Fill(1, 1, 1, 1);
            Color a = top ?? GlassTop, b = low ?? GlassLow;
            a.a = alpha * 0.94f;
            b.a = alpha;
            Grad(body, a, b);
            var rim = Img(root, GlassRim(radius), Color.white, "Rim", Image.Type.Sliced);
            rim.rectTransform.Fill();
            Grad(rim, Color.white, new Color(1, 1, 1, 0.55f));
            return root;
        }

        /// <summary>A cream paper card.</summary>
        public static RectTransform PaperCard(Transform parent, int radius, string name, Color? top = null, Color? low = null)
        {
            var root = UIKit.Node(parent, name);
            var sh = Img(root, IconPainter.SoftRect(radius, 16), new Color(0, 0.01f, 0.06f, 0.4f), "Shadow", Image.Type.Sliced);
            sh.rectTransform.Fill(-12, -18, -12, -8);
            var body = Img(root, Tex.RoundRect(radius), Color.white, "Body", Image.Type.Sliced);
            body.rectTransform.Fill(1, 1, 1, 1);
            Grad(body, top ?? Paper, low ?? PaperLow);
            Img(root, PaperEdge(radius), Color.white, "Edge", Image.Type.Sliced).rectTransform.Fill();
            return root;
        }

        /// <summary>The ink edge of a cream field.</summary>
        public static Image Frame(Transform on, int radius)
        {
            var i = Img(on, PaperEdge(radius), Color.white, "Edge", Image.Type.Sliced);
            i.rectTransform.Fill();
            return i;
        }

        /// <summary>Turns a plain coloured image into a flat button face (colour stays with the image).</summary>
        public static void Flat(Image img, int radius)
        {
            Img(img.transform, FlatEdge(radius), Color.white, "Shade", Image.Type.Sliced).rectTransform.Fill();
        }

        /// <summary>Turns a plain coloured image into a candy button face (colour stays with the image).</summary>
        public static void Candy(Image img, int radius)
        {
            var g = img.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, 0.2f);
            g.low = new Color(0, 0, 0.1f, 0.12f);
            var sh = Img(img.transform, ButtonShade(radius), Color.white, "Shade", Image.Type.Sliced);
            sh.rectTransform.Fill();
        }

        /// <summary>A shiny round bubble in a colour with a glyph in it.</summary>
        public static RectTransform Bubble(Transform parent, float size, Color c, string glyph, string name = "Bubble", Color? fg = null)
        {
            var root = UIKit.Node(parent, name);
            root.sizeDelta = new Vector2(size, size);
            var d = Img(root, Disc, Color.white, "Disc");
            d.rectTransform.Fill();
            Grad(d, Color.Lerp(c, Color.white, 0.22f), Color.Lerp(c, new Color(0.05f, 0, 0.25f), 0.2f));
            Img(root, DiscShine, new Color(1, 1, 1, 0.26f), "Shine").rectTransform.Fill();
            Img(root, DiscRing, Edge, "Ring").rectTransform.Fill();
            if (!string.IsNullOrEmpty(glyph))
            {
                float m = size * 0.2f;
                var gs = Img(root, IconPainter.Glyph(glyph), new Color(0, 0, 0.1f, 0.28f), "GlyphShadow");
                gs.rectTransform.Fill(m, m - size * 0.035f, m, m + size * 0.035f);
                var g = Img(root, IconPainter.Glyph(glyph), fg ?? Color.white, "Glyph");
                g.rectTransform.Fill(m, m, m, m);
            }
            return root;
        }

        public static Image Glyph(Transform parent, string glyph, Color c, float ax, float ay, Vector2 pos, float size)
        {
            var i = Img(parent, IconPainter.Glyph(glyph), c, "G_" + glyph);
            i.rectTransform.At(ax, ay, pos, new Vector2(size, size));
            return i;
        }

        /// <summary>Rising bubbles and (optionally) passing fish behind something. Never takes a click.</summary>
        public static void Life(RectTransform area, float w, float h, int bubbles, int fish, float alpha = 0.3f)
        {
            for (int i = 0; i < bubbles; i++)
            {
                var b = Img(area, BubbleRing, new Color(1, 1, 1, alpha), "Bub");
                float s = UnityEngine.Random.Range(9f, 30f);
                b.rectTransform.At(0, 0, new Vector2(UnityEngine.Random.Range(0, w), UnityEngine.Random.Range(0, h)), new Vector2(s, s));
                var r = b.gameObject.AddComponent<RiseBubble>();
                r.w = w;
                r.h = h;
            }
            for (int i = 0; i < fish; i++)
            {
                var f = Img(area, IconPainter.Glyph("fish"), new Color(0.02f, 0.05f, 0.2f, 0.3f), "Fish");
                float s = UnityEngine.Random.Range(46f, 96f);
                f.rectTransform.At(0, 0, new Vector2(UnityEngine.Random.Range(0, w), UnityEngine.Random.Range(h * 0.2f, h * 0.85f)),
                    new Vector2(s, s));
                var r = f.gameObject.AddComponent<PassingFish>();
                r.w = w;
                r.h = h;
            }
        }

        /// <summary>A handful of bubbles bursts out of a point (something was finished).</summary>
        public static void Burst(RectTransform parent, float ax, float ay, Vector2 pos, int n, Color c, float speed = 170f)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Img(parent, i % 3 == 0 ? Disc : BubbleRing, Color.Lerp(c, Color.white, UnityEngine.Random.value * 0.5f), "Bit");
                float s = UnityEngine.Random.Range(6f, 17f);
                b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(ax, ay);
                b.rectTransform.sizeDelta = new Vector2(s, s);
                b.rectTransform.anchoredPosition = pos;
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                b.gameObject.AddComponent<BurstBit>().v =
                    new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * UnityEngine.Random.Range(0.4f, 1f);
            }
        }

        // ------------------------------------------------------------------ the aquarium window
        /// <summary>A menu window: an aquarium with a hood (the title), lamp light, bubbles, fish going by and gravel along the
        /// bottom. Returns the space inside the glass; its top edge is right under the hood.</summary>
        public static RectTransform Window(Transform parent, float w, float h, string title, Color accent, out RectTransform root,
            string glyph = null, Color? top = null, Color? low = null)
        {
            const float Hood = 96, Over_ = 16;
            const int R = 30;
            root = UIKit.Node(parent, "Window");
            root.At(0.5f, 0.5f, Vector2.zero, new Vector2(w, h));
            root.pivot = new Vector2(0.5f, 0.5f);
            // (clicks don't fall through)
            var block = root.gameObject.AddComponent<Image>();
            block.color = Color.clear;
            Img(root, IconPainter.SoftRect(R + 8, 44), new Color(0, 0.01f, 0.07f, 0.62f), "Shadow",
                Image.Type.Sliced).rectTransform.Fill(-38, -58, -38, -20);
            // the glass box, everything in it cut to its round corners
            var box = Img(root, Tex.RoundRect(R), Color.white, "Water", Image.Type.Sliced);
            box.rectTransform.Fill(0, 0, 0, 34);
            box.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Grad(box, top ?? Color.Lerp(WaterTop, accent, 0.12f), low ?? WaterLow);
            float bh = h - 34;
            for (int i = 0; i < 4; i++)
            {
                var s = Img(box.transform, Shaft, A(Color.Lerp(accent, Color.white, 0.6f), 0.13f), "Shaft");
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.16f + i * 0.23f, 1);
                s.rectTransform.pivot = new Vector2(0.5f, 1);
                s.rectTransform.sizeDelta = new Vector2(w * 0.3f, bh * 0.95f);
                s.rectTransform.anchoredPosition = Vector2.zero;
                s.gameObject.AddComponent<Sway>().Set(5f, 0.23f + i * 0.07f, i * 1.7f, -4f + i * 3f);
            }
            Life((RectTransform)box.transform, w, bh, Mathf.RoundToInt(w * h / 60000f), w > 700 ? 3 : 2);
            var weedc = Color.Lerp(low ?? WaterLow, H("2fae78"), 0.5f);
            foreach (var (ax, x, sz, k) in new[] { (0f, 34f, 170f, 0), (0f, 92f, 118f, 1), (1f, -40f, 150f, 2), (1f, -96f, 190f, 3) })
            {
                var wd = Img(box.transform, IconPainter.Glyph("weed"), A(weedc, 0.85f), "Weed");
                wd.rectTransform.anchorMin = wd.rectTransform.anchorMax = new Vector2(ax, 0);
                wd.rectTransform.pivot = new Vector2(0.5f, 0);
                wd.rectTransform.sizeDelta = new Vector2(sz * 0.8f, sz);
                wd.rectTransform.anchoredPosition = new Vector2(x, 8);
                wd.gameObject.AddComponent<Sway>().Set(4f, 0.6f + k * 0.13f, k * 2f);
            }
            var gr = UIKit.Node(box.transform, "Gravel");
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = new Vector2(1, 0);
            gr.pivot = new Vector2(0.5f, 0);
            gr.sizeDelta = new Vector2(0, 46);
            gr.anchoredPosition = new Vector2(0, -4);
            var gi = gr.gameObject.AddComponent<RawImage>();
            gi.texture = Pebbles();
            gi.raycastTarget = false;
            gi.uvRect = new Rect(0.13f, 0, w / 368f, 1);
            // lamp light right under the hood
            var glow = Img(box.transform, FadeDown, A(Color.Lerp(accent, Color.white, 0.55f), 0.42f), "Glow");
            glow.rectTransform.anchorMin = new Vector2(0, 1);
            glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.pivot = new Vector2(0.5f, 1);
            glow.rectTransform.sizeDelta = new Vector2(0, 150);
            glow.rectTransform.anchoredPosition = new Vector2(0, -30);
            var rim = Img(root, GlassRim(R), Color.white, "Rim", Image.Type.Sliced);
            rim.rectTransform.Fill(0, 0, 0, 34);
            // content
            var inner = UIKit.Node(root, "Content");
            inner.Fill(0, 0, 0, Hood);
            // the hood: dark plastic with a handle, a lamp strip under it
            var lamp = Img(root, Tex.RoundRect(6), Color.Lerp(accent, Color.white, 0.72f), "Lamp", Image.Type.Sliced);
            lamp.rectTransform.anchorMin = new Vector2(0, 1);
            lamp.rectTransform.anchorMax = Vector2.one;
            lamp.rectTransform.pivot = new Vector2(0.5f, 1);
            lamp.rectTransform.sizeDelta = new Vector2(-90, 12);
            lamp.rectTransform.anchoredPosition = new Vector2(0, -(Hood - 7));
            var handle = Img(root, Tex.RoundRect(12), H("0d1430"), "Handle", Image.Type.Sliced);
            handle.rectTransform.At(0.5f, 1, new Vector2(0, 11), new Vector2(150, 30));
            handle.rectTransform.pivot = new Vector2(0.5f, 1);
            Img(handle.transform, GlassRim(12), new Color(1, 1, 1, 0.8f), "Rim", Image.Type.Sliced).rectTransform.Fill();
            var hood = Img(root, Tex.RoundRect(24), Color.white, "Hood", Image.Type.Sliced);
            hood.rectTransform.anchorMin = new Vector2(0, 1);
            hood.rectTransform.anchorMax = Vector2.one;
            hood.rectTransform.pivot = new Vector2(0.5f, 1);
            hood.rectTransform.sizeDelta = new Vector2(Over_ * 2, Hood - 4);
            hood.rectTransform.anchoredPosition = Vector2.zero;
            Grad(hood, H("33427c"), H("141c3f"));
            Img(hood.transform, GlassRim(24), new Color(1, 1, 1, 0.9f), "Rim", Image.Type.Sliced).rectTransform.Fill();
            if (!string.IsNullOrEmpty(title))
            {
                var t = UIKit.Heading(hood.transform, title, 54, Color.white, TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true;
                t.fontSizeMin = 26;
                t.fontSizeMax = 54;
                t.name = "Title";
                t.enableVertexGradient = true;
                t.colorGradient = new VertexGradient(Color.Lerp(accent, Color.white, 0.55f), Color.Lerp(accent, Color.white, 0.55f), accent,
                    accent);
                t.rectTransform.Fill(96, 4, 96, 4);
                if (glyph != null)
                {
                    var b = Bubble(hood.transform, 62, accent, glyph, "HoodIcon");
                    b.anchorMin = b.anchorMax = new Vector2(0, 0.5f);
                    b.anchoredPosition = new Vector2(54, 0);
                }
            }
            return inner;
        }
    }

    /// <summary>A vertical colour gradient over any UI graphic. `tint`: top and low are laid over the graphic's own colour with
    /// their alpha, otherwise they multiply it.</summary>
    public class VGrad : BaseMeshEffect
    {
        public Color top = Color.white, low = Color.white;
        public bool tint;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            float a = float.MaxValue, b = float.MinValue;
            UIVertex v = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                a = Mathf.Min(a, v.position.y);
                b = Mathf.Max(b, v.position.y);
            }
            float h = Mathf.Max(0.01f, b - a);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                var g = Color.Lerp(low, top, (v.position.y - a) / h);
                Color c = v.color;
                if (tint)
                {
                    float al = c.a;
                    c = Color.Lerp(c, new Color(g.r, g.g, g.b), g.a);
                    c.a = al;
                }
                else c *= g;
                v.color = c;
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Rocks gently round its pivot.</summary>
    public class Sway : MonoBehaviour
    {
        float amp, freq, phase, rest;

        public void Set(float a, float f, float p, float r = 0)
        {
            amp = a;
            freq = f;
            phase = p;
            rest = r;
        }

        void Update()
        {
            transform.localRotation = Quaternion.Euler(0, 0, rest + Mathf.Sin(Time.unscaledTime * freq * 2f + phase) * amp);
        }
    }

    /// <summary>A bubble that wobbles up through its window and starts again at the bottom.</summary>
    public class RiseBubble : MonoBehaviour
    {
        public float w = 500, h = 500;
        RectTransform rt;
        float speed, phase, size;

        void Start()
        {
            rt = (RectTransform)transform;
            size = rt.sizeDelta.x;
            speed = 16f + size * 1.3f;
            phase = UnityEngine.Random.value * 10;
        }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.y += speed * Time.unscaledDeltaTime;
            p.x += Mathf.Sin(Time.unscaledTime * 1.6f + phase) * 9f * Time.unscaledDeltaTime;
            if (p.y > h + size) { p.y = -size; p.x = UnityEngine.Random.Range(0, w); }
            rt.anchoredPosition = p;
        }
    }

    /// <summary>One bubble of a burst: shoots out, slows, rises and fades.</summary>
    public class BurstBit : MonoBehaviour
    {
        public Vector2 v;
        float t;
        RectTransform rt;
        Image im;
        Color c;

        void Start()
        {
            rt = (RectTransform)transform;
            im = GetComponent<Image>();
            c = im.color;
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            t += dt;
            v *= Mathf.Exp(-3.2f * dt);
            v.y += 70f * dt;
            rt.anchoredPosition += v * dt;
            var k = c;
            k.a *= Mathf.Clamp01((0.9f - t) * 3f);
            im.color = k;
            if (t > 0.9f) Destroy(gameObject);
        }
    }

    /// <summary>A fish silhouette that swims through a window and comes back some other way.</summary>
    public class PassingFish : MonoBehaviour
    {
        public float w = 500, h = 500;
        RectTransform rt;
        float speed, phase, y;
        int dir;

        void Start()
        {
            rt = (RectTransform)transform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            dir = UnityEngine.Random.value < 0.5f ? 1 : -1;
            New();
            y = rt.anchoredPosition.y;
        }

        void New() { speed = UnityEngine.Random.Range(24f, 58f); phase = UnityEngine.Random.value * 10; }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.x += dir * speed * Time.unscaledDeltaTime;
            p.y = y + Mathf.Sin(Time.unscaledTime * 0.7f + phase) * 12f;
            if (p.x < -140 || p.x > w + 140)
            {
                dir = -dir;
                New();
                y = UnityEngine.Random.Range(h * 0.2f, h * 0.85f);
                p.x = Mathf.Clamp(p.x, -130, w + 130);
            }
            rt.anchoredPosition = p; // (the glyph looks left)
            rt.localScale = new Vector3(-dir, 1 + 0.03f * Mathf.Sin(Time.unscaledTime * 6f + phase), 1);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(Time.unscaledTime * 0.7f + phase) * 5f * dir);
        }
    }

    /// <summary>A glass tube filled with coloured liquid: it sloshes to its new level, little bubbles run along it.</summary>
    public class LiquidBar : MonoBehaviour
    {
        Image fill;
        RectTransform fr;
        readonly Image[] bub = new Image[3];
        float w, h, want, shown = -1, flash;
        Color col, colS;
        float gap;

        public static LiquidBar Make(Transform parent, float w, float h, Color c, string name = "Liquid")
        {
            var root = UIKit.Node(parent, name);
            root.sizeDelta = new Vector2(w, h);
            var b = root.gameObject.AddComponent<LiquidBar>();
            b.w = w;
            b.h = h;
            b.col = b.colS = c;
            b.gap = h > 9 ? 2.5f : 1.5f;
            int r = Mathf.Max(2, Mathf.RoundToInt(h * 0.5f));
            var bg = Skin.Img(root, Tex.RoundRect(r), new Color(0.02f, 0.04f, 0.13f, 0.78f), "Tube", Image.Type.Sliced);
            bg.rectTransform.Fill();
            b.fill = Skin.Img(root, Tex.RoundRect(Mathf.Max(1, Mathf.RoundToInt(h * 0.5f - b.gap))), c, "Fill", Image.Type.Sliced);
            b.fr = b.fill.rectTransform;
            b.fr.anchorMin = b.fr.anchorMax = new Vector2(0, 0.5f);
            b.fr.pivot = new Vector2(0, 0.5f);
            b.fr.anchoredPosition = new Vector2(b.gap, 0);
            var g = b.fill.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, 0.34f);
            g.low = new Color(0, 0, 0.15f, 0.2f);
            if (h > 9)
                for (int i = 0; i < b.bub.Length; i++)
                {
                    float s = h * (0.2f + 0.08f * i);
                    b.bub[i] = Skin.Img(root, Skin.Disc, new Color(1, 1, 1, 0.42f), "Bub");
                    b.bub[i].rectTransform.anchorMin = b.bub[i].rectTransform.anchorMax = new Vector2(0, 0.5f);
                    b.bub[i].rectTransform.sizeDelta = new Vector2(s, s);
                }
            var hi = Skin.Img(root, Tex.RoundRect(2), new Color(1, 1, 1, 0.3f), "Shine", Image.Type.Sliced);
            hi.rectTransform.anchorMin = new Vector2(0, 1);
            hi.rectTransform.anchorMax = Vector2.one;
            hi.rectTransform.pivot = new Vector2(0.5f, 1);
            hi.rectTransform.sizeDelta = new Vector2(-h * 1.1f, Mathf.Max(1.5f, h * 0.13f));
            hi.rectTransform.anchoredPosition = new Vector2(0, -h * 0.16f);
            b.Set(0, c, true);
            return b;
        }

        public RectTransform Rt => (RectTransform)transform;

        public void Set(float v01, Color? c = null, bool snap = false)
        {
            v01 = Mathf.Clamp01(v01);
            if (shown >= 0 && v01 > want + 0.02f) flash = 1;
            want = v01;
            if (c.HasValue) col = c.Value;
            if (snap || shown < 0)
            {
                shown = want;
                colS = col;
                Draw();
            }
        }

        void Draw()
        {
            float hh = h - gap * 2, full = w - gap * 2, x = shown <= 0.002f ? 0 : Mathf.Lerp(Mathf.Min(hh, full), full, shown);
            fill.enabled = x > 0;
            fr.sizeDelta = new Vector2(x, hh);
            fill.color = Color.Lerp(colS, Color.white, flash * 0.6f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool move = Mathf.Abs(shown - want) > 0.0005f || flash > 0 || colS != col;
            if (move)
            {
                shown = Mathf.Lerp(shown, want, 1 - Mathf.Exp(-10f * dt));
                if (Mathf.Abs(shown - want) <= 0.0005f) shown = want;
                flash = Mathf.MoveTowards(flash, 0, dt * 2.5f);
                colS = Color.Lerp(colS, col, 1 - Mathf.Exp(-9f * dt));
                if (((Vector4)(colS - col)).sqrMagnitude < 1e-5f) colS = col;
                Draw();
            }
            if (bub[0] == null) return;
            float fx = fr.sizeDelta.x;
            for (int i = 0; i < bub.Length; i++)
            {
                float sz = bub[i].rectTransform.sizeDelta.x, room = fx - h * 0.9f;
                bool on = room > sz * 2;
                if (bub[i].enabled != on) bub[i].enabled = on;
                if (!on) continue;
                float u = Mathf.Repeat(Time.unscaledTime * (0.09f + i * 0.045f) + i * 0.37f, 1f);
                bub[i].rectTransform.anchoredPosition = new Vector2(h * 0.5f + u * room,
                    Mathf.Sin(Time.unscaledTime * (2.1f + i) + i * 2f) * h * 0.13f);
                var c = bub[i].color;
                c.a = 0.45f * Mathf.Clamp01(Mathf.Min(u, 1 - u) * 6f);
                bub[i].color = c;
            }
        }
    }

    /// <summary>Text in which "[E]", "[Hold LMB]", "[Q/R]" … are drawn as key caps and mouse buttons. Everything else is
    /// ordinary rich text.</summary>
    public class KeyText : MonoBehaviour
    {
        public TextMeshProUGUI t;
        RectTransform rt;
        string raw;
        bool pad;
        Vector2 lastSize;
        readonly List<string> keys = new List<string>();
        readonly List<(Image cap, Image icon)> caps = new List<(Image, Image)>();
        Color holdC = UIKit.Sun;

        /// <summary>The colour of the word "Hold" before a key (a dark one on paper).</summary>
        public Color hold
        {
            get => holdC;
            set
            {
                if (holdC == value) return;
                holdC = value;
                if (raw != null) Parse();
            }
        }

        public static KeyText Make(Transform parent, float size, Color c, TMP_FontAsset font = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "KeyText")
        {
            var root = UIKit.Node(parent, name);
            var k = root.gameObject.AddComponent<KeyText>();
            k.rt = root;
            k.t = UIKit.Text(root, "", size, c, font ?? UIKit.Bold, align, "T");
            k.t.rectTransform.Fill();
            return k;
        }

        public RectTransform Rt => rt;

        public string text
        {
            get => raw ?? "";
            set
            {
                if (value == raw && pad == In.PadActive) return;
                raw = value;
                pad = In.PadActive;
                Parse();
            }
        }

        /// <summary>Size of the text when it may be `maxW` wide.</summary>
        public Vector2 Preferred(float maxW) => string.IsNullOrEmpty(t.text) ? Vector2.zero : t.GetPreferredValues(t.text, maxW, 0);

        static readonly StringBuilder sb = new StringBuilder();
        static string Mouse(string k)
        {
            switch (k)
            {
                case "LMB": return "mouseL";
                case "RMB": return "mouseR";
                case "Wheel": case "Scroll": return "mouseW";
                case "Mouse": return "mouse";
            }
            return null;
        }

        void Parse()
        {
            keys.Clear();
            sb.Length = 0;
            string s = raw ?? "";
            // ("[E] Take   [G] Drop": a key and its word stay on one line)
            int i = 0;
            bool list = s.Contains("   [");
            while (i < s.Length)
            {
                int e = s[i] == '[' ? s.IndexOf(']', i) : -1;
                if (e < 0 || e - i > 16 || e == i + 1) { sb.Append(s[i++]); continue; }
                string k = s.Substring(i + 1, e - i - 1);
                i = e + 1;
                bool held = k.StartsWith("Hold "), tight = i < s.Length && ".,:;)!?".IndexOf(s[i]) >= 0;
                if (k.StartsWith("Hold "))
                {
                    sb.Append("<nobr><color=#").Append(ColorUtility.ToHtmlStringRGB(hold)).Append(">Hold</color>");
                    k = k.Substring(5);
                }
                else sb.Append("<nobr>");
                var parts = k.Length > 1 && k.IndexOf('/') > 0 ? k.Split('/') : new[] { k };
                for (int pi = 0; pi < parts.Length; pi++)
                {
                    string p = parts[pi], m = Mouse(p), gap = m != null ? "<space=0.2em>" : "<space=0.42em>";
                    // (the caps are drawn behind the text; a mouse only needs its space)
                    if (held && pi == 0) sb.Append("<space=0.22em>");
                    sb.Append(gap).Append("<link=\"").Append(keys.Count).Append("\">");
                    if (m != null) sb.Append("<color=#00000000>M</color>");
                    else sb.Append("<color=#1a2244>").Append(p).Append("</color>");
                    sb.Append("</link>").Append(tight && pi == parts.Length - 1
                        ? m != null ? "<space=0.05em>" : p.Length > 1 ? "<space=0.33em>" : "<space=0.44em>"
                        : gap);
                    keys.Add(m ?? p);
                }
                if (list)
                {
                    int end = s.IndexOf("   ", i, System.StringComparison.Ordinal);
                    if (end < 0) end = s.Length;
                    string word = s.Substring(i, end - i);
                    if (word.Length < 30 && word.IndexOf('[') < 0 && word.IndexOf('\n') < 0)
                    {
                        sb.Append(word);
                        i = end;
                    }
                }
                sb.Append("</nobr>");
            }
            t.text = sb.ToString();
            lastSize = new Vector2(-1, -1);
            Place();
        }

        void LateUpdate() { if (keys.Count > 0 && rt.rect.size != lastSize) Place(); }

        void Place()
        {
            if (!t.isActiveAndEnabled) { lastSize = new Vector2(-1, -1); return; } // (LateUpdate does it once it shows)
            lastSize = rt.rect.size;
            if (keys.Count > 0) t.ForceMeshUpdate();
            var info = t.textInfo;
            int n = 0;
            for (int l = 0; keys.Count > 0 && l < info.linkCount; l++)
            {
                var li = info.linkInfo[l];
                if (li.linkTextLength <= 0 || !int.TryParse(li.GetLinkID(), out int id) || id >= keys.Count) continue;
                var a = info.characterInfo[li.linkTextfirstCharacterIndex];
                var b = info.characterInfo[li.linkTextfirstCharacterIndex + li.linkTextLength - 1];
                if (n >= caps.Count)
                {
                    var c = Skin.Img(rt, null, Color.white, "Cap");
                    c.transform.SetAsFirstSibling();
                    var ic = Skin.Img(c.transform, null, Color.white, "Icon");
                    ic.rectTransform.Fill();
                    caps.Add((c, ic));
                }
                var (cap, icon) = caps[n++];
                float f = a.pointSize, x0 = a.origin, x1 = b.xAdvance;
                string k = keys[id];
                bool mouse = k.StartsWith("mouse");
                Color? round = pad && k.Length == 1
                    ? k == "A" ? Skin.H("7be07a")
                        : k == "B" ? Skin.H("ff7d78")
                        : k == "X" ? Skin.H("7cc0ff")
                        : k == "Y" ? Skin.H("ffd860")
                        : (Color?)null
                    : null;
                float cy = a.baseLine + f * 0.355f, ch = f * 1.3f, cw = Mathf.Max(ch, x1 - x0 + f * 0.62f);
                if (mouse || round.HasValue) cw = ch;
                cap.sprite = mouse ? IconPainter.MouseIcon(k) : round.HasValue ? Skin.Disc : Skin.KeyCapSprite;
                cap.type = mouse || round.HasValue ? Image.Type.Simple : Image.Type.Sliced;
                cap.color = round ?? Color.white;
                icon.gameObject.SetActive(false);
                cap.gameObject.SetActive(true);
                cap.preserveAspect = mouse;
                cap.rectTransform.sizeDelta = new Vector2(cw, mouse ? ch * 1.1f : ch);
                cap.pixelsPerUnitMultiplier = 26f / Mathf.Max(8f, f * 1.05f);
                cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = cap.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                cap.transform.localPosition =
                    t.transform.localPosition + new Vector3((x0 + x1) * 0.5f, cy - (mouse || round.HasValue ? 0 : f * 0.045f), 0);
            }
            for (int i = n; i < caps.Count; i++) caps[i].cap.gameObject.SetActive(false);
        }
    }

    /// <summary>A tube of water with a bubble to drag; its value stands on the right.</summary>
    public static class WaterSlider
    {
        public static Slider Make(RectTransform parent, float min, float max, float val, Action<float> set, Func<float, string> fmt,
            bool whole = false, float labelW = 96, float size = 26)
        {
            var bg = UIKit.Node(parent, "Slider");
            bg.Fill(0, 0, labelW + 16, 0);
            var hit = bg.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var s = bg.gameObject.AddComponent<Slider>();
            var track = UIKit.Panel(bg, new Color(0.01f, 0.03f, 0.12f, 0.85f), 11, "Track");
            track.raycastTarget = false;
            track.rectTransform.anchorMin = new Vector2(0, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 22);
            var rim = Skin.Img(track.transform, Tex.RoundRect(11, 2), new Color(0.7f, 0.92f, 1f, 0.35f), "Rim", Image.Type.Sliced);
            rim.rectTransform.Fill();
            var fillArea = UIKit.Node(bg, "FillArea");
            fillArea.anchorMin = new Vector2(0, 0.5f);
            fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.sizeDelta = new Vector2(-28, 14);
            var fill = UIKit.Panel(fillArea, UIKit.Aqua, 7, "Fill");
            fill.rectTransform.sizeDelta = new Vector2(16, 0);
            fill.raycastTarget = false;
            var g = fill.gameObject.AddComponent<VGrad>();
            g.tint = true;
            g.top = new Color(1, 1, 1, 0.4f);
            g.low = new Color(0, 0, 0.15f, 0.2f);
            var handleArea = UIKit.Node(bg, "HandleArea");
            handleArea.Fill(20, 0, 20, 0);
            var handle = UIKit.Node(handleArea, "Handle");
            handle.sizeDelta = new Vector2(44, 0);
            var knob = Skin.Bubble(handle, 44, Skin.Paper, null, "Knob");
            var ki = knob.Find("Disc").GetComponent<Image>();
            ki.raycastTarget = true;
            var dot = Skin.Img(knob, Skin.Disc, UIKit.Aqua, "Dot");
            dot.rectTransform.At(0.5f, 0.5f, Vector2.zero, new Vector2(15, 15));
            s.fillRect = fill.rectTransform;
            s.handleRect = handle;
            s.targetGraphic = ki;
            s.wholeNumbers = whole;
            s.minValue = min;
            s.maxValue = max;
            s.value = val;
            var label = UIKit.Text(parent, fmt(val), size, UIKit.Sun, UIKit.Title, TextAlignmentOptions.MidlineRight, "Value");
            label.rectTransform.At(1, 0.5f, new Vector2(-8, 0), new Vector2(labelW, 50));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            s.onValueChanged.AddListener(v => { set(v); label.text = fmt(v); });
            return s;
        }
    }

    /// <summary>An on / off switch: the knob slides over, the track fills with colour.</summary>
    public class ToggleSwitch : MonoBehaviour
    {
        bool on;
        float k;
        Image track;
        RectTransform knob;
        Action<bool> change;

        public static ToggleSwitch Make(Transform parent, bool on, Action<bool> change)
        {
            var root = UIKit.Node(parent, "Switch");
            root.sizeDelta = new Vector2(96, 46);
            var s = root.gameObject.AddComponent<ToggleSwitch>();
            s.on = on;
            s.k = on ? 1 : 0;
            s.change = change;
            s.track = Skin.Img(root, Tex.RoundRect(23), Color.white, "Track", Image.Type.Sliced);
            s.track.rectTransform.Fill();
            s.track.raycastTarget = true;
            Skin.Candy(s.track, 23);
            s.knob = Skin.Bubble(root, 40, Skin.Paper, null, "Knob");
            s.knob.anchorMin = s.knob.anchorMax = new Vector2(0, 0.5f);
            s.knob.pivot = new Vector2(0.5f, 0.5f);
            Skin.Glyph(s.knob, "fish", new Color(1f, 0.55f, 0.2f), 0.5f, 0.5f, Vector2.zero, 27).rectTransform.localScale =
                new Vector3(-1, 1, 1);
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = s.track;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                s.on = !s.on;
                Sfx.Play(SfxId.Click, 0.5f, s.on ? 1.25f : 0.9f);
                s.change?.Invoke(s.on);
            });
            root.gameObject.AddComponent<UIHover>();
            s.Draw();
            return s;
        }

        void Draw()
        {
            knob.anchoredPosition = new Vector2(Mathf.Lerp(23, 73, k * k * (3 - 2 * k)), 1);
            track.color = Color.Lerp(Skin.H("3a4572"), Skin.Mint, k);
            knob.localRotation = Quaternion.Euler(0, 0, (k - (on ? 1 : 0)) * 60f);
        }

        void Update()
        {
            float w = on ? 1 : 0;
            if (k == w) return;
            k = Mathf.MoveTowards(k, w, Time.unscaledDeltaTime * 7f);
            Draw();
        }
    }

    /// <summary>Pops in when it appears: grows past its size and settles, optionally after a delay.</summary>
    public class PopIn : MonoBehaviour
    {
        public float delay, from = 0.6f;
        float t;
        CanvasGroup cg;

        void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable() { t = -delay; Apply(); }

        public static T On<T>(T c, float delay, float from = 0.6f) where T : Component
        {
            var p = c.gameObject.AddComponent<PopIn>();
            p.delay = delay;
            p.from = from;
            p.t = -delay;
            p.Apply();
            return c;
        }

        void Apply()
        {
            float k = Mathf.Clamp01(t / 0.34f), s = 1 + (from - 1) * Mathf.Pow(1 - k, 3) * Mathf.Cos(k * 7f);
            transform.localScale = new Vector3(s, s, 1);
            if (cg != null) cg.alpha = Mathf.Clamp01(t / 0.12f);
        }

        void Update()
        {
            t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            Apply();
            if (t > 0.34f)
            {
                transform.localScale = Vector3.one;
                if (cg != null) cg.alpha = 1;
                Destroy(this);
            }
        }
    }

    /// <summary>A body of water with a rolling, foaming edge: rising from the bottom, or (side) standing on the left.</summary>
    public class WaveSheet : MaskableGraphic
    {
        public bool side;
        public float level, amp = 14, len = 260, speed = 1, phase, foamW = 5;
        public Color deep = Color.blue, near = Color.cyan, foam = Color.white;

        public static WaveSheet Make(Transform parent, bool side, Color deep, Color near, Color foam, float amp, float len, float speed,
            float phase, string name = "Water")
        {
            var w = UIKit.Node(parent, name).gameObject.AddComponent<WaveSheet>();
            w.rectTransform.Fill();
            w.raycastTarget = false;
            w.side = side;
            w.deep = deep;
            w.near = near;
            w.foam = foam;
            w.amp = amp;
            w.len = len;
            w.speed = speed;
            w.phase = phase;
            return w;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float L = side ? r.height : r.width, t = Time.unscaledTime * speed;
            int n = Mathf.Clamp(Mathf.CeilToInt(L / 22f), 8, 160);
            var f0 = foam;
            f0.a = 0;
            for (int i = 0; i <= n; i++)
            {
                float u = L * i / n,
                    e = level + amp
                        * (0.65f * Mathf.Sin(u / len * Mathf.PI * 2f + t + phase)
                            + 0.35f * Mathf.Sin(u / len * 11.3f - t * 1.3f + phase * 2f));
                void V(float a, Color c)
                {
                    vh.AddVert(side ? new Vector3(r.xMin + a, r.yMin + u) : new Vector3(r.xMin + u, r.yMin + a), c * color, Vector4.zero);
                }
                // (soft edges: the interface is not anti-aliased)
                V(0, deep);
                V(e, near);
                V(e + 1.6f, foam);
                V(e + foamW, foam);
                V(e + foamW + 2.4f, f0);
                if (i == 0) continue;
                int k = i * 5, j = k - 5;
                for (int q = 0; q < 4; q++)
                {
                    vh.AddTriangle(j + q, k + q, k + q + 1);
                    vh.AddTriangle(j + q, k + q + 1, j + q + 1);
                }
            }
        }

        void Update() { SetVerticesDirty(); }
    }

    /// <summary>A small glass pill with an icon and a line of text; as wide as its text.</summary>
    public class Chip : MonoBehaviour
    {
        public RectTransform rt;
        public Image icon;
        public KeyText t;
        float padL, padR, h, maxW;
        string last;
        bool lastPad;

        public static Chip Make(Transform parent, float h, float size, string glyph, Color c, TMP_FontAsset font = null, float maxW = 600,
            float alpha = 0.84f, string name = "Chip")
        {
            var root = Skin.Glass(parent, Mathf.RoundToInt(Mathf.Min(h * 0.5f, 22)), name, alpha);
            var p = root.gameObject.AddComponent<Chip>();
            p.rt = root;
            p.h = h;
            p.maxW = maxW;
            p.padL = glyph != null ? h * 0.94f : h * 0.42f;
            p.padR = h * 0.44f;
            if (glyph != null) { p.icon = Skin.Glyph(root, glyph, c, 0, 0.5f, new Vector2(h * 0.24f, 0), h * 0.62f); }
            p.t = KeyText.Make(root, size, Color.white, font ?? UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            p.t.t.textWrappingMode = TextWrappingModes.NoWrap;
            p.t.Rt.Fill(p.padL, 0, 0, 1);
            root.sizeDelta = new Vector2(h * 2, h);
            return p;
        }

        public float Width => rt.sizeDelta.x;

        public void Set(string s)
        {
            if (s == last && lastPad == In.PadActive) return;
            last = s;
            lastPad = In.PadActive;
            t.text = s;
            rt.sizeDelta = new Vector2(Mathf.Min(maxW, Mathf.Ceil(t.Preferred(4000).x) + padL + padR), h);
        }
    }
}

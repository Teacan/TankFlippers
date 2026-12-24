using System;
using System.Collections.Generic;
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
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Vector-style UI art rasterised from signed distance functions: app glyphs, squircle icon
    /// backgrounds, soft shadows and wallpaper waves. Everything is cached.</summary>
    public static partial class IconPainter
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // ------------------------------------------------------------------ SDF primitives (unit box, y up, d < 0 inside)
        public static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        public static float Box(Vector2 p, Vector2 c, Vector2 half, float rad)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * rad;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - rad;
        }

        public static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        public static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        public static float Ring(float d, float w) => Mathf.Abs(d) - w;
        public static float Sub(float a, float b) => Mathf.Max(a, -b);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        public static Vector2[] StarPts(Vector2 c, float r, float inner, int n = 5, float rot = 90f)
        {
            var v = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = (rot + i * 180f / n) * Mathf.Deg2Rad, rr = i % 2 == 0 ? r : r * inner;
                v[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
            }
            return v;
        }

        /// <summary>Rasterise an SDF (unit space) to a white sprite with anti-aliased alpha.</summary>
        public static Sprite Make(string key, Func<Vector2, float> sdf, int size = 128)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = sdf(new Vector2((x + 0.5f) / size, (y + 0.5f) / size));
                    byte a = (byte)(Mathf.Clamp01(0.5f - d * size) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            if (Dump != null) { Dump(key, size, size, Array.ConvertAll(px, c => (Color)c)); return null; }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear };
            t.SetPixels32(px);
            t.Apply(true);
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            cache[key] = s;
            Tick(sw);
            return s;
        }

        // painting an icon takes a few milliseconds: the title screen paints them all ahead, one every few frames, so opening
        // the phone or starting a job doesn't hitch
        public static int Painted;
        public static double PaintMs;
        static int warm;
        static void Tick(System.Diagnostics.Stopwatch sw) { Painted++; PaintMs += sw.Elapsed.TotalMilliseconds; }
        static readonly string[] All =
            ("jobs,mart,fish,dex,msg,bank,shop,crew,perks,bay,night,trophy,radio,net,sponge,brush,drain,refill,gravel,coral,cog,sack,plug,return,box,drop,tank,check,bubbles,back,prev,next,play,pause,"
                +
                "sun,phone,van,coin,clock,cross,plus,heart,bang,info,skull,mask,leaf,castle,user,wrench,food,light,stock,shelf,wall,weed,snail,boot,swap,up,left,right,enter,leave,save,trash,help,note,pad,monitor,speaker,power,wifi,crown,cloud,rain,fog").Split(
                ',');

        public static void Warm()
        {
            if (warm > All.Length + 2 || Time.frameCount % 3 != 0) return;
            if (warm < All.Length) Glyph(All[warm]);
            else MouseIcon(warm == All.Length ? "mouseL" : warm == All.Length + 1 ? "mouseR" : "mouseW");
            warm++;
        }

        // ------------------------------------------------------------------ glyphs for the phone apps
        public static Sprite Glyph(string name)
        {
            switch (name)
            {
                case "jobs": // clipboard with a clip and ticked lines
                    return Make("g_jobs", p =>
                    {
                        float board = Sub(Box(p, V(0.5f, 0.45f), V(0.3f, 0.38f), 0.06f), Box(p, V(0.5f, 0.43f), V(0.23f, 0.3f), 0.03f));
                        float clip = Box(p, V(0.5f, 0.83f), V(0.13f, 0.07f), 0.04f);
                        float lines = Mathf.Min(Box(p, V(0.55f, 0.56f), V(0.11f, 0.025f), 0.02f),
                            Mathf.Min(Box(p, V(0.55f, 0.43f), V(0.11f, 0.025f), 0.02f), Box(p, V(0.55f, 0.3f), V(0.11f, 0.025f), 0.02f)));
                        float dots = Mathf.Min(Circle(p, V(0.37f, 0.56f), 0.035f),
                            Mathf.Min(Circle(p, V(0.37f, 0.43f), 0.035f), Circle(p, V(0.37f, 0.3f), 0.035f)));
                        return Mathf.Min(Mathf.Min(board, clip), Mathf.Min(lines, dots));
                    });
                case "mart": // shopping bag
                    return Make("g_mart", p =>
                    {
                        float bag = Poly(p, new[] { V(0.2f, 0.62f), V(0.8f, 0.62f), V(0.85f, 0.14f), V(0.15f, 0.14f) });
                        bag = Mathf.Min(bag, Box(p, V(0.5f, 0.17f), V(0.35f, 0.04f), 0.04f));
                        float handle = Ring(Circle(p, V(0.5f, 0.64f), 0.17f), 0.035f);
                        handle = Mathf.Max(handle, 0.62f - p.y);
                        float bubble = Circle(p, V(0.5f, 0.37f), 0.09f);
                        return Mathf.Min(Sub(bag, bubble), handle);
                    });
                case "fish": // a fish facing left
                    return Make("g_fish", p =>
                    {
                        var q = new Vector2((p.x - 0.44f) / 1.0f, (p.y - 0.5f) / 0.62f);
                        float body = q.magnitude - 0.27f;
                        float tail = Poly(p, new[] { V(0.64f, 0.5f), V(0.9f, 0.72f), V(0.84f, 0.5f), V(0.9f, 0.28f) });
                        float fin = Poly(p, new[] { V(0.36f, 0.64f), V(0.52f, 0.76f), V(0.56f, 0.64f) });
                        float eye = Circle(p, V(0.3f, 0.54f), 0.04f);
                        float gill = Ring(Circle(p, V(0.24f, 0.5f), 0.17f), 0.016f);
                        gill = Mathf.Max(gill, -(p.x - 0.38f));
                        gill = Mathf.Max(gill, Mathf.Abs(p.y - 0.5f) - 0.09f);
                        return Sub(Sub(Mathf.Min(Mathf.Min(body, tail), fin), eye), gill);
                    });
                case "dex": // open book with a fish on the page
                    return Make("g_dex", p =>
                    {
                        float l = Poly(p, new[] { V(0.12f, 0.74f), V(0.47f, 0.68f), V(0.47f, 0.2f), V(0.12f, 0.26f) });
                        float r = Poly(p, new[] { V(0.53f, 0.68f), V(0.88f, 0.74f), V(0.88f, 0.26f), V(0.53f, 0.2f) });
                        var q = new Vector2((p.x - 0.68f), (p.y - 0.48f) / 0.6f);
                        float fish = Mathf.Min(q.magnitude - 0.09f, Poly(p, new[] { V(0.76f, 0.48f), V(0.83f, 0.55f), V(0.83f, 0.41f) }));
                        float lines = Mathf.Min(Box(p, V(0.3f, 0.55f), V(0.11f, 0.02f), 0.015f),
                            Mathf.Min(Box(p, V(0.3f, 0.45f), V(0.11f, 0.02f), 0.015f), Box(p, V(0.3f, 0.35f), V(0.08f, 0.02f), 0.015f)));
                        return Sub(Sub(Mathf.Min(l, r), fish), lines);
                    });
                case "msg": // speech bubble with three dots
                    return Make("g_msg", p =>
                    {
                        float b = Box(p, V(0.5f, 0.55f), V(0.36f, 0.25f), 0.14f);
                        float tail = Poly(p, new[] { V(0.24f, 0.36f), V(0.42f, 0.32f), V(0.18f, 0.16f) });
                        float dots = Mathf.Min(Circle(p, V(0.33f, 0.55f), 0.05f),
                            Mathf.Min(Circle(p, V(0.5f, 0.55f), 0.05f), Circle(p, V(0.67f, 0.55f), 0.05f)));
                        return Sub(Mathf.Min(b, tail), dots);
                    });
                case "bank": // bank building
                    return Make("g_bank", p =>
                    {
                        float roof = Poly(p, new[] { V(0.5f, 0.88f), V(0.88f, 0.68f), V(0.12f, 0.68f) });
                        roof = Sub(roof, Circle(p, V(0.5f, 0.75f), 0.045f));
                        float cols = 9f;
                        for (int i = 0; i < 4; i++) cols = Mathf.Min(cols, Box(p, V(0.24f + i * 0.173f, 0.44f), V(0.045f, 0.18f), 0.01f));
                        float bas = Box(p, V(0.5f, 0.2f), V(0.38f, 0.05f), 0.02f);
                        float lintel = Box(p, V(0.5f, 0.64f), V(0.36f, 0.03f), 0.01f);
                        return Mathf.Min(Mathf.Min(roof, cols), Mathf.Min(bas, lintel));
                    });
                case "shop": // storefront with a scalloped awning
                    return Make("g_shop", p =>
                    {
                        float body = Sub(Box(p, V(0.5f, 0.34f), V(0.32f, 0.22f), 0.03f), Box(p, V(0.6f, 0.26f), V(0.09f, 0.14f), 0.02f));
                        body = Sub(body, Box(p, V(0.34f, 0.36f), V(0.09f, 0.07f), 0.02f));
                        float aw = Box(p, V(0.5f, 0.72f), V(0.38f, 0.08f), 0.02f);
                        for (int i = 0; i < 4; i++) aw = Mathf.Min(aw, Circle(p, V(0.215f + i * 0.19f, 0.64f), 0.095f));
                        aw = Mathf.Max(aw, Mathf.Abs(p.x - 0.5f) - 0.38f);
                        return Mathf.Min(body, aw);
                    });
                case "crew": // two people
                    return Make("g_crew", p =>
                    {
                        float a = Mathf.Min(Circle(p, V(0.38f, 0.66f), 0.12f), Box(p, V(0.38f, 0.28f), V(0.2f, 0.16f), 0.14f));
                        float b = Mathf.Min(Circle(p, V(0.66f, 0.7f), 0.1f), Box(p, V(0.66f, 0.36f), V(0.17f, 0.15f), 0.12f));
                        float cut = Mathf.Min(Circle(p, V(0.38f, 0.66f), 0.16f), Box(p, V(0.38f, 0.28f), V(0.24f, 0.2f), 0.16f));
                        return Mathf.Min(a, Sub(b, cut));
                    });
                case "perks": // star
                    return Make("g_perks", p => Poly(p, StarPts(V(0.5f, 0.48f), 0.4f, 0.45f)) - 0.02f);
                case "bay": // price tag
                    return Make("g_bay", p =>
                    {
                        var v = new[] { V(0.14f, 0.5f), V(0.36f, 0.78f), V(0.86f, 0.78f), V(0.86f, 0.22f), V(0.36f, 0.22f) };
                        float tag = Poly(p, v) - 0.03f;
                        float hole = Circle(p, V(0.34f, 0.5f), 0.06f);
                        float dollar = Mathf.Min(Ring(Circle(p, V(0.62f, 0.5f), 0.12f), 0.035f),
                            Box(p, V(0.62f, 0.5f), V(0.025f, 0.2f), 0.01f));
                        return Sub(Sub(tag, hole), dollar);
                    });
                case "night": // crescent moon and a star
                    return Make("g_night", p =>
                    {
                        float moon = Sub(Circle(p, V(0.44f, 0.48f), 0.32f), Circle(p, V(0.6f, 0.6f), 0.28f));
                        float star = Poly(p, StarPts(V(0.72f, 0.3f), 0.11f, 0.42f));
                        float star2 = Poly(p, StarPts(V(0.8f, 0.62f), 0.06f, 0.42f));
                        return Mathf.Min(moon, Mathf.Min(star, star2));
                    });
                case "trophy": // a cup with two handles on a stand, a star punched out of the bowl
                    return Make("g_trophy", p =>
                    {
                        float cup = Mathf.Max(Circle(p, V(0.5f, 0.64f), 0.25f), p.y - 0.8f);
                        cup = Mathf.Min(cup, Box(p, V(0.5f, 0.8f), V(0.27f, 0.035f), 0.02f));
                        float handles = Mathf.Min(Ring(Circle(p, V(0.25f, 0.66f), 0.1f), 0.03f),
                            Ring(Circle(p, V(0.75f, 0.66f), 0.1f), 0.03f));
                        float stem = Box(p, V(0.5f, 0.32f), V(0.045f, 0.09f), 0.01f);
                        float stand = Mathf.Min(Box(p, V(0.5f, 0.19f), V(0.19f, 0.05f), 0.025f),
                            Box(p, V(0.5f, 0.26f), V(0.11f, 0.03f), 0.015f));
                        float star = Poly(p, StarPts(V(0.5f, 0.6f), 0.1f, 0.45f));
                        return Sub(Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(stem, stand)), star);
                    });
                case "radio": // a boombox: handle, two speakers, a tape slot
                    return Make("g_radio", p =>
                    {
                        float box = Box(p, V(0.5f, 0.4f), V(0.4f, 0.24f), 0.07f);
                        float handle = Mathf.Max(Ring(Box(p, V(0.5f, 0.66f), V(0.27f, 0.15f), 0.08f), 0.03f), 0.62f - p.y);
                        float cut = Mathf.Min(Ring(Circle(p, V(0.29f, 0.37f), 0.13f), 0.022f),
                            Ring(Circle(p, V(0.71f, 0.37f), 0.13f), 0.022f));
                        cut = Mathf.Min(cut, Box(p, V(0.5f, 0.55f), V(0.13f, 0.035f), 0.02f));
                        cut = Mathf.Min(cut, Mathf.Min(Circle(p, V(0.29f, 0.37f), 0.045f), Circle(p, V(0.71f, 0.37f), 0.045f)));
                        return Mathf.Min(Sub(box, cut), handle);
                    });
                case "note": // two notes under one beam
                    return Make("g_note",
                        p => Mathf.Min(Mathf.Min(Oval(p, V(0.29f, 0.24f), 0.13f, 0.095f), Oval(p, V(0.69f, 0.32f), 0.13f, 0.095f)),
                            Mathf.Min(Mathf.Min(Seg(p, V(0.39f, 0.26f), V(0.39f, 0.74f), 0.028f),
                                Seg(p, V(0.79f, 0.34f), V(0.79f, 0.82f), 0.028f)),
                                Poly(p, new[] { V(0.362f, 0.6f), V(0.818f, 0.68f), V(0.818f, 0.86f), V(0.362f, 0.78f) }))));
                case "play": return Make("g_play", p => Poly(p, new[] { V(0.3f, 0.8f), V(0.3f, 0.2f), V(0.8f, 0.5f) }) - 0.04f);
                case "pause":
                    return Make("g_pause",
                        p => Mathf.Min(Box(p, V(0.33f, 0.5f), V(0.1f, 0.3f), 0.04f), Box(p, V(0.67f, 0.5f), V(0.1f, 0.3f), 0.04f)));
                case "next":
                    return Make("g_next",
                        p => Mathf.Min(
                            Mathf.Min(Poly(p, new[] { V(0.14f, 0.76f), V(0.14f, 0.24f), V(0.46f, 0.5f) }),
                                Poly(p, new[] { V(0.46f, 0.76f), V(0.46f, 0.24f), V(0.78f, 0.5f) })) - 0.03f,
                            Box(p, V(0.85f, 0.5f), V(0.035f, 0.29f), 0.03f)));
                case "prev":
                    return Make("g_prev", p =>
                    {
                        p.x = 1 - p.x;
                        return Mathf.Min(
                            Mathf.Min(Poly(p, new[] { V(0.14f, 0.76f), V(0.14f, 0.24f), V(0.46f, 0.5f) }),
                                Poly(p, new[] { V(0.46f, 0.76f), V(0.46f, 0.24f), V(0.78f, 0.5f) })) - 0.03f,
                            Box(p, V(0.85f, 0.5f), V(0.035f, 0.29f), 0.03f));
                    });
                case "back":
                    return Make("g_back",
                        p => Mathf.Min(Seg(p, V(0.58f, 0.78f), V(0.32f, 0.5f), 0.07f), Seg(p, V(0.32f, 0.5f), V(0.58f, 0.22f), 0.07f)));
            }
            var more = Shape(name);
            if (more != null) return Make("g_" + name, more);
            return Make("g_dot", p => Circle(p, V(0.5f, 0.5f), 0.3f));
        }

        // ------------------------------------------------------------------ backgrounds and decoration
        /// <summary>Squircle with a top-to-bottom shade (tint it with Image.color) and a soft rim light.</summary>
        public static Sprite Squircle(int size = 128, float radius = 0.24f)
        {
            string key = "sq" + size + radius;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float d = Box(p, V(0.5f, 0.5f), V(0.5f, 0.5f), radius);
                    float a = Mathf.Clamp01(0.5f - d * size);
                    float v = Mathf.Lerp(0.8f, 1.08f, p.y);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 0.025f) * size / 2.2f) * (p.y > 0.5f ? 0.25f : 0f);
                    float gloss = p.y > 0.55f ? Mathf.Clamp01((p.y - 0.55f) * 3f) * 0.08f : 0f;
                    float c = Mathf.Clamp01(v + rim + gloss);
                    px[y * size + x] = new Color(c, c, c, a);
                }
            t.SetPixels(px);
            t.Apply(true);
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            cache[key] = s;
            return s;
        }

        /// <summary>A rounded rectangle with a blurred edge, 9-sliced: drop shadows.</summary>
        public static Sprite SoftRect(int radius = 40, int blur = 24)
        {
            string key = "soft" + radius + "_" + blur;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            int size = (radius + blur) * 2 + 4;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = Box(p, Vector2.zero, Vector2.one * (half - blur - 2), radius);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + blur * 0.5f) / blur));
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            int b = radius + blur + 1;
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
            cache[key] = s;
            return s;
        }

        /// <summary>Tileable wave band (white, alpha), the crest along the top: wallpaper sea.</summary>
        public static Texture2D Wave(int seed)
        {
            string key = "wave" + seed;
            if (cache.TryGetValue(key, out var s) && s != null) return s.texture;
            int w = 256, h = 96;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = key, wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w * Mathf.PI * 2f;
                    float crest = h * 0.72f + Mathf.Sin(u * 2 + seed) * h * 0.1f + Mathf.Sin(u * 3 + seed * 2.1f) * h * 0.05f;
                    float a = Mathf.Clamp01(crest - y + 0.5f);
                    float foam = Mathf.Clamp01(1f - Mathf.Abs(crest - y - 2f) / 2.5f) * 0.6f;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a * 0.55f + foam)));
                }
            t.Apply();
            cache[key] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return t;
        }
    }
}

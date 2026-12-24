using UnityEngine;

namespace TF
{
    /// <summary>The record sleeves of the radio: every song has its own little picture, painted from shapes.</summary>
    public static partial class IconPainter
    {
        const int CoverSize = 160;
        static Color K(string h) => Mats.Hex(h);

        static float Oval(Vector2 p, Vector2 c, float rx, float ry)
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            float m = q.magnitude;
            return (m - 1f) * Mathf.Min(rx, ry);
        }

        static Vector2 Rot(Vector2 p, Vector2 c, float deg)
        {
            float a = deg * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a);
            p -= c;
            return new Vector2(p.x * k + p.y * s, -p.x * s + p.y * k) + c;
        }

        /// <summary>Lay a shape (d below 0 = inside) over the picture.</summary>
        static void Ink(ref Color c, float d, Color col)
        {
            float a = Mathf.Clamp01(0.5f - d * CoverSize) * col.a;
            if (a <= 0) return;
            float keep = c.a;
            c = Color.Lerp(c, new Color(col.r, col.g, col.b, 1), a);
            c.a = keep;
        }

        /// <summary>A fish looking left, for the sleeves.</summary>
        static float Fishy(Vector2 p, Vector2 c, float s)
        {
            p = (p - c) / s;
            float d = Mathf.Min(Oval(p, V(0, 0), 0.5f, 0.34f),
                Poly(p, new[] { V(0.36f, 0), V(0.82f, 0.34f), V(0.7f, 0), V(0.82f, -0.34f) }) - 0.03f);
            return Mathf.Min(d, Poly(p, new[] { V(-0.12f, 0.28f), V(0.12f, 0.5f), V(0.26f, 0.22f) }) - 0.02f) * s;
        }

        static void Eye(ref Color c, Vector2 p, Vector2 at, float r, Vector2 look)
        {
            Ink(ref c, Circle(p, at, r * 1.22f), K("1a1630"));
            Ink(ref c, Circle(p, at, r), Color.white);
            Ink(ref c, Circle(p, at + look * r * 0.4f, r * 0.52f), K("1a1630"));
        }

        public static Sprite Cover(Song s)
        {
            string key = "cover_" + s.cover;
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            var t = new Texture2D(CoverSize, CoverSize, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear };
            var px = new Color[CoverSize * CoverSize];
            for (int y = 0; y < CoverSize; y++)
                for (int x = 0; x < CoverSize; x++)
                {
                    var p = new Vector2((x + 0.5f) / CoverSize, (y + 0.5f) / CoverSize);
                    var c = Color.Lerp(s.b, s.a, p.y);
                    c.a = 1;
                    Paint(s, p, ref c);
                    // a sleeve: worn edge, a sheen from the top left
                    float e = Box(p, V(0.5f, 0.5f), V(0.5f, 0.5f), 0.12f);
                    c = Color.Lerp(c, Color.white,
                        Mathf.Clamp01(1f - Mathf.Abs(e + 0.018f) * 90f) * 0.22f + Mathf.Clamp01((p.y - p.x) * 2f - 0.5f) * 0.08f);
                    c.a = Mathf.Clamp01(0.5f - e * CoverSize);
                    px[y * CoverSize + x] = c;
                }
            t.SetPixels(px);
            t.Apply(true);
            sp = Sprite.Create(t, new Rect(0, 0, CoverSize, CoverSize), new Vector2(0.5f, 0.5f), 100);
            cache[key] = sp;
            return sp;
        }

        static void Paint(Song s, Vector2 p, ref Color c)
        {
            Color ink = K("1a1630");
            switch (s.cover)
            {
                case "funk": // seventies stripes, a sponge in sunglasses
                    {
                        string[] st = { "7a2a2a", "d8482e", "f28a2a", "ffc84a", "fff0c8" };
                        c = K("f6dfae");
                        for (int i = 0; i < 5; i++) Ink(ref c, Circle(p, V(0.98f, 0.02f), 1.02f - i * 0.115f), K(st[i]));
                        Ink(ref c, Circle(p, V(0.98f, 0.02f), 0.45f), K("f6dfae"));
                        var q = Rot(p, V(0.45f, 0.47f), -8);
                        float sponge = Box(q, V(0.45f, 0.47f), V(0.26f, 0.23f), 0.07f)
                            + Mathf.Sin(Mathf.Atan2(q.y - 0.47f, q.x - 0.45f) * 14f) * 0.007f;
                        Ink(ref c, sponge - 0.022f, ink);
                        Ink(ref c, sponge, K("ffd83a"));
                        foreach (var h in new[] { V(0.27f, 0.62f), V(0.62f, 0.3f), V(0.29f, 0.33f), V(0.5f, 0.655f), V(0.64f, 0.42f) })
                            Ink(ref c, Oval(q, h, 0.034f, 0.026f), K("e0a81e"));
                        float shades = Mathf.Min(Box(q, V(0.335f, 0.53f), V(0.1f, 0.06f), 0.04f),
                            Mathf.Min(Box(q, V(0.565f, 0.53f), V(0.1f, 0.06f), 0.04f), Box(q, V(0.45f, 0.565f), V(0.24f, 0.014f), 0.01f)));
                        Ink(ref c, shades, ink);
                        Ink(ref c,
                            Mathf.Min(Seg(q, V(0.29f, 0.52f), V(0.33f, 0.56f), 0.008f), Seg(q, V(0.52f, 0.52f), V(0.56f, 0.56f), 0.008f)),
                            new Color(1, 1, 1, 0.75f));
                        Ink(ref c, Mathf.Max(Ring(Oval(q, V(0.45f, 0.42f), 0.1f, 0.08f), 0.013f), q.y - 0.4f), ink);
                        break;
                    }
                case "lofi": // a bowl by the window at night, somebody asleep in it
                    {
                        c = Color.Lerp(K("4a3a92"), K("241a58"), p.y);
                        Ink(ref c, Box(p, V(0.5f, 0.66f), V(0.36f, 0.27f), 0.02f), K("6e5fc8")); // window
                        Ink(ref c, Sub(Circle(p, V(0.7f, 0.76f), 0.085f), Circle(p, V(0.735f, 0.785f), 0.075f)), K("ffe9a8"));
                        foreach (var h in new[] { V(0.26f, 0.8f), V(0.4f, 0.86f), V(0.56f, 0.7f), V(0.22f, 0.62f) })
                            Ink(ref c, Circle(p, h, 0.009f), Color.white);
                        Ink(ref c,
                            Mathf.Min(Box(p, V(0.5f, 0.66f), V(0.012f, 0.27f), 0),
                                Ring(Box(p, V(0.5f, 0.66f), V(0.36f, 0.27f), 0.02f), 0.018f)), K("2a1c50"));
                        Ink(ref c, p.y - 0.17f, K("c8784a"));
                        Ink(ref c, Mathf.Abs(p.y - 0.17f) - 0.008f, K("8a4a30"));
                        float bowl = Mathf.Max(Circle(p, V(0.5f, 0.37f), 0.25f), Mathf.Max(p.y - 0.55f, 0.15f - p.y));
                        Ink(ref c, bowl - 0.015f, K("e8f4ff"));
                        Ink(ref c, bowl, K("8ab4ff"));
                        Ink(ref c, Mathf.Max(bowl, p.y - 0.48f), K("4a86f0"));
                        Ink(ref c, Fishy(p, V(0.47f, 0.32f), 0.24f), K("ff9a2e"));
                        Ink(ref c, Mathf.Max(Ring(Circle(p, V(0.415f, 0.345f), 0.026f), 0.007f), p.y - 0.345f), ink); // asleep
                        foreach (var (at, z) in new[] { (V(0.63f, 0.6f), 0.03f), (V(0.71f, 0.67f), 0.042f) })
                            Ink(ref c,
                                Mathf.Min(Seg(p, at + V(-z, z), at + V(z, z), 0.009f),
                                    Mathf.Min(Seg(p, at + V(z, z), at + V(-z, -z), 0.009f), Seg(p, at + V(-z, -z), at + V(z, -z), 0.009f))),
                                Color.white);
                        break;
                    }
                case "bossa": // the famous wavy pavement, a big sun, a palm
                    {
                        c = Color.Lerp(K("ffe08a"), K("ff9a5a"), p.y);
                        Ink(ref c, Circle(p, V(0.62f, 0.62f), 0.2f), K("ff5a4a"));
                        Ink(ref c, p.y - 0.46f, K("1f9a8a"));
                        if (p.y < 0.4f)
                        {
                            float w = Mathf.Sin(p.x * 14f + Mathf.Sin(p.y * 30f) * 0.4f) * 0.035f;
                            float k = Mathf.Sin((p.y + w) * 62f);
                            c = Color.Lerp(K("173a4a"), K("f6f2e4"), Mathf.Clamp01(k * 5f + 0.5f));
                        }
                        Ink(ref c, Mathf.Abs(p.y - 0.405f) - 0.012f, K("0f5a5a"));
                        float trunk = Ring(Circle(p, V(0.82f, 0.38f), 0.6f), 0.022f);
                        trunk = Mathf.Max(trunk, Mathf.Max(0.3f - p.y, p.y - 0.73f));
                        trunk = Mathf.Max(trunk, p.x - 0.5f);
                        Ink(ref c, trunk, K("4a2a24"));
                        for (int i = 0; i < 6; i++)
                        {
                            float a = (-25 + i * 46) * Mathf.Deg2Rad;
                            var tip = V(0.34f, 0.73f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * 0.25f + V(0, -0.05f);
                            var mid = V(0.34f, 0.73f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * 0.14f + V(0, 0.03f);
                            Ink(ref c, Mathf.Min(Seg(p, V(0.34f, 0.73f), mid, 0.026f), Seg(p, mid, tip, 0.019f)), i % 2 == 0 ? K("0f6a4a")
                                : K("1a8a5a"));
                        }
                        break;
                    }
                case "surf": // sun rays, a wave, a board
                    {
                        float an = Mathf.Atan2(p.y - 0.42f, p.x - 0.5f) / Mathf.PI * 11f;
                        c = Color.Lerp(K("ffd24a"), K("ffb02a"), Mathf.Clamp01(Mathf.Sin(an * Mathf.PI) * 9f + 0.5f));
                        Ink(ref c, Circle(p, V(0.5f, 0.42f), 0.2f), K("ff6a3a"));
                        var q = Rot(p, V(0.6f, 0.52f), 32);
                        float board = Oval(q, V(0.6f, 0.52f), 0.085f, 0.36f);
                        Ink(ref c, board - 0.018f, ink);
                        Ink(ref c, board, K("fff4e0"));
                        Ink(ref c, Mathf.Max(board, Mathf.Abs(q.x - 0.6f) - 0.022f), K("ff4f7a"));
                        Ink(ref c, Mathf.Max(board, Mathf.Abs(q.y - 0.62f) - 0.03f), K("22b8c8"));
                        float w1 = p.y - 0.33f - Mathf.Abs(Mathf.Sin(p.x * 9f + 0.4f)) * 0.07f,
                            w2 = p.y - 0.2f - Mathf.Abs(Mathf.Sin(p.x * 9f + 1.7f)) * 0.07f;
                        Ink(ref c, w1, Color.white);
                        Ink(ref c, w1 + 0.03f, K("2aa0e8"));
                        Ink(ref c, w2, Color.white);
                        Ink(ref c, w2 + 0.03f, K("1668c0"));
                        break;
                    }
                case "disco": // the ball, made of bubbles and mirrors
                    {
                        float an = Mathf.Atan2(p.y - 0.56f, p.x - 0.5f);
                        c = Color.Lerp(c, K("ffb0f0"), Mathf.Clamp01(Mathf.Sin(an * 9f) * 3f - 1.2f) * 0.4f);
                        Ink(ref c, Seg(p, V(0.5f, 0.8f), V(0.5f, 1.1f), 0.008f), Color.white);
                        float ball = Circle(p, V(0.5f, 0.56f), 0.27f);
                        Ink(ref c, ball - 0.018f, K("3a0a5a"));
                        if (ball < 0)
                        {
                            var n = (p - V(0.5f, 0.56f)) / 0.27f;
                            float lat = Mathf.Asin(Mathf.Clamp(n.y, -1, 1)),
                                lon = Mathf.Asin(Mathf.Clamp(n.x / Mathf.Max(0.05f, Mathf.Cos(lat)), -1, 1));
                            float u = lon / Mathf.PI * 9f, v = lat / Mathf.PI * 9f;
                            int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v);
                            float h = Mathf.Abs(Mathf.Sin(iu * 12.9f + iv * 78.2f) * 43758f) % 1f;
                            float fu = u - iu, fv = v - iv;
                            var m = Color.Lerp(K("7a5ad8"), K("f4f0ff"), h);
                            if (h > 0.8f) m = K("ffe06a");
                            if (h < 0.12f) m = K("ff5ab8");
                            if (fu < 0.1f || fv < 0.1f) m = K("4a2a8a");
                            c = Color.Lerp(m, K("2a1058"), Mathf.Clamp01(n.magnitude * 1.1f - 0.55f) * 0.6f);
                        }
                        foreach (var (b, r) in new[] { (V(0.14f, 0.2f), 0.07f), (V(0.3f, 0.1f), 0.04f), (V(0.84f, 0.18f), 0.09f),
                            (V(0.68f, 0.09f), 0.035f), (V(0.12f, 0.72f), 0.04f), (V(0.9f, 0.76f), 0.05f) })
                        {
                            Ink(ref c, Circle(p, b, r), new Color(1, 1, 1, 0.22f));
                            Ink(ref c, Ring(Circle(p, b, r), 0.008f), Color.white);
                            Ink(ref c, Circle(p, b + V(-r, r) * 0.4f, r * 0.17f), Color.white);
                        }
                        break;
                    }
                case "sneaky": // a spotlight, a hat, two eyes in the dark
                    {
                        c = Color.Lerp(K("0a0e24"), K("1c2a5a"), p.y);
                        float cone = Poly(p, new[] { V(0.86f, 1.05f), V(0.94f, 1.05f), V(0.86f, 0.05f), V(0.14f, 0.05f) });
                        Ink(ref c, cone, new Color(1f, 0.95f, 0.6f, 0.22f));
                        Ink(ref c, Oval(p, V(0.5f, 0.1f), 0.38f, 0.075f), K("e8d890"));
                        // the shrimp: a hook of a body with legs, under a trench-coat hat
                        float body = 9;
                        for (int i = 0; i < 9; i++)
                        {
                            float a = (75 - i * 31) * Mathf.Deg2Rad;
                            body = Mathf.Min(body,
                                Circle(p, V(0.47f, 0.4f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.17f, 0.105f - i * 0.0085f));
                        }
                        for (int i = 0; i < 4; i++)
                            Ink(ref c, Seg(p, V(0.44f + i * 0.045f, 0.34f - i * 0.01f), V(0.33f + i * 0.04f, 0.24f - i * 0.012f), 0.01f),
                                K("c8503a"));
                        Ink(ref c, body - 0.018f, ink);
                        Ink(ref c, body, K("ff8a5a"));
                        for (int i = 1; i < 6; i++)
                        {
                            float a = (60 - i * 33) * Mathf.Deg2Rad;
                            var d0 = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            Ink(ref c, Mathf.Max(Seg(p, V(0.47f, 0.4f) + d0 * 0.09f, V(0.47f, 0.4f) + d0 * 0.27f, 0.007f), body),
                                K("d8583a"));
                        }
                        Eye(ref c, p, V(0.44f, 0.595f), 0.042f, V(-1, -0.2f));
                        Eye(ref c, p, V(0.55f, 0.605f), 0.042f, V(-1, -0.2f));
                        var q = Rot(p, V(0.5f, 0.68f), 7);
                        Ink(ref c, Oval(q, V(0.5f, 0.675f), 0.24f, 0.036f) - 0.004f, K("12162c"));
                        Ink(ref c, Box(q, V(0.5f, 0.76f), V(0.13f, 0.08f), 0.05f), K("2c3350"));
                        Ink(ref c, Box(q, V(0.5f, 0.7f), V(0.132f, 0.022f), 0), K("c83a4a"));
                        Ink(ref c,
                            Mathf.Min(Seg(p, V(0.4f, 0.54f), V(0.16f, 0.62f), 0.006f), Seg(p, V(0.4f, 0.53f), V(0.13f, 0.5f), 0.006f)),
                            K("ff8a5a"));
                        break;
                    }
                case "polka": // dots, and the captain's squeeze box
                    {
                        c = K("d8303e");
                        var g = new Vector2(p.x * 6f, p.y * 6f);
                        if (Mathf.FloorToInt(g.y) % 2 == 0) g.x += 0.5f;
                        var f = new Vector2(g.x - Mathf.Floor(g.x), g.y - Mathf.Floor(g.y));
                        Ink(ref c, Circle(f, V(0.5f, 0.5f), 0.24f) / 6f, K("ffe0d0"));
                        var q = Rot(p, V(0.5f, 0.46f), 10);
                        float bend = (q.x - 0.5f);
                        q.y += bend * bend * 0.8f;
                        float bel = Box(q, V(0.5f, 0.48f), V(0.24f, 0.2f + 0.014f * Mathf.Sin(q.x * 90f)), 0.01f);
                        Ink(ref c, bel - 0.02f, ink);
                        Ink(ref c, bel, Mathf.Sin(q.x * 90f) > 0 ? K("fff4e0") : K("2a6ad0"));
                        float l = Box(q, V(0.21f, 0.48f), V(0.085f, 0.24f), 0.04f), r = Box(q, V(0.79f, 0.48f), V(0.085f, 0.24f), 0.04f);
                        Ink(ref c, Mathf.Min(l, r) - 0.02f, ink);
                        Ink(ref c, Mathf.Min(l, r), K("ffc23a"));
                        for (int i = 0; i < 5; i++)
                        {
                            Ink(ref c, Circle(q, V(0.19f, 0.32f + i * 0.08f), 0.02f), K("fffaf0"));
                            Ink(ref c, Circle(q, V(0.24f, 0.36f + i * 0.08f), 0.016f), ink);
                        }
                        for (int i = 0; i < 6; i++)
                        {
                            Ink(ref c, Box(q, V(0.8f, 0.3f + i * 0.072f), V(0.055f, 0.03f), 0.008f), K("fffaf0"));
                            if (i % 3 != 2) Ink(ref c, Box(q, V(0.775f, 0.336f + i * 0.072f), V(0.03f, 0.014f), 0.004f), ink);
                        }
                        Ink(ref c, Box(p, V(0.5f, 0.86f), V(0.17f, 0.055f), 0.05f) - 0.012f, ink);
                        Ink(ref c, Box(p, V(0.5f, 0.87f), V(0.17f, 0.05f), 0.05f), Color.white);
                        Ink(ref c, Box(p, V(0.5f, 0.82f), V(0.13f, 0.02f), 0.01f), K("1c3a7a"));
                        Ink(ref c, Oval(p, V(0.5f, 0.79f), 0.11f, 0.018f), ink);
                        Ink(ref c, Circle(p, V(0.5f, 0.87f), 0.026f), K("ffc23a"));
                        break;
                    }
                case "waltz": // a jellyfish dancing in the moonlight
                    {
                        c = Color.Lerp(K("0e1a5a"), K("3a6ad0"), p.y * p.y);
                        Ink(ref c, Circle(p, V(0.76f, 0.8f), 0.2f), new Color(1, 1, 0.85f, 0.18f));
                        Ink(ref c, Circle(p, V(0.76f, 0.8f), 0.12f), K("fff4c8"));
                        Ink(ref c, Circle(p, V(0.72f, 0.83f), 0.022f), K("e8d8a0"));
                        Ink(ref c, Circle(p, V(0.8f, 0.77f), 0.03f), K("e8d8a0"));
                        for (int i = 0; i < 5; i++)
                        {
                            float x0 = 0.3f + i * 0.075f;
                            float w = Mathf.Sin(p.y * 22f + i * 1.3f) * 0.022f;
                            float d = Mathf.Abs(p.x - x0 - w) - (i % 2 == 0 ? 0.017f : 0.01f);
                            d = Mathf.Max(d, Mathf.Max(p.y - 0.46f, 0.1f + (i % 3) * 0.05f - p.y));
                            Ink(ref c, d, i % 2 == 0 ? K("ff9ae0") : K("ffd0f4"));
                        }
                        float bell = Mathf.Max(Oval(p, V(0.45f, 0.46f), 0.25f, 0.27f),
                            0.45f - p.y + Mathf.Abs(Mathf.Sin(p.x * 27f)) * 0.03f);
                        Ink(ref c, bell - 0.05f, new Color(1f, 0.6f, 0.95f, 0.22f));
                        Ink(ref c, bell, K("ff7ad0"));
                        Ink(ref c, Mathf.Max(bell, Oval(p, V(0.37f, 0.61f), 0.09f, 0.055f)), K("ffc8f0"));
                        Eye(ref c, p, V(0.39f, 0.52f), 0.032f, V(0.6f, 0.6f));
                        Eye(ref c, p, V(0.52f, 0.52f), 0.032f, V(0.6f, 0.6f));
                        foreach (var h in new[] { V(0.15f, 0.85f), V(0.3f, 0.92f), V(0.12f, 0.4f), V(0.88f, 0.45f), V(0.8f, 0.25f) })
                            Ink(ref c, Poly(p, StarPts(h, 0.026f, 0.35f, 4)), Color.white);
                        break;
                    }
                case "reggae": // red, gold and green, a turtle taking it easy
                    {
                        float d0 = p.x * 0.55f + p.y;
                        c = d0 < 0.55f ? K("1a9a4a") : d0 < 0.98f ? K("ffcf2e") : K("e03a30");
                        Ink(ref c, Circle(p, V(0.5f, 0.5f), 0.36f), K("fff0c0"));
                        foreach (var (a, b) in new[] { (V(0.3f, 0.36f), V(0.2f, 0.26f)), (V(0.62f, 0.36f), V(0.72f, 0.26f)) })
                        {
                            Ink(ref c, Seg(p, a, b, 0.062f), ink);
                            Ink(ref c, Seg(p, a, b, 0.044f), K("7ac84a"));
                        }
                        Ink(ref c, Circle(p, V(0.75f, 0.52f), 0.128f), ink);
                        Ink(ref c, Circle(p, V(0.75f, 0.52f), 0.11f), K("8ada5a"));
                        float shell = Mathf.Max(Oval(p, V(0.44f, 0.36f), 0.27f, 0.29f), 0.34f - p.y);
                        Ink(ref c, shell - 0.02f, ink);
                        Ink(ref c, shell, K("a8642a"));
                        for (int i = 0; i < 3; i++)
                            Ink(ref c, Mathf.Max(Poly(p, StarPts(V(0.29f + i * 0.15f, i == 1 ? 0.51f : 0.43f), 0.07f, 0.88f, 6)), shell),
                                K("d8944a"));
                        Ink(ref c,
                            Mathf.Min(Box(p, V(0.73f, 0.55f), V(0.045f, 0.03f), 0.02f),
                                Mathf.Min(Box(p, V(0.83f, 0.55f), V(0.045f, 0.03f), 0.02f), Box(p, V(0.76f, 0.567f), V(0.11f, 0.009f), 0))),
                            ink);
                        Ink(ref c, Mathf.Max(Ring(Circle(p, V(0.78f, 0.5f), 0.045f), 0.008f), p.y - 0.49f), ink);
                        Ink(ref c, Box(p, V(0.745f, 0.635f), V(0.105f, 0.045f), 0.035f), K("e03a30"));
                        Ink(ref c, Box(p, V(0.745f, 0.63f), V(0.107f, 0.013f), 0), K("ffcf2e"));
                        Ink(ref c, Box(p, V(0.745f, 0.602f), V(0.107f, 0.013f), 0), K("1a9a4a"));
                        break;
                    }
                case "synth": // 1986: a striped sun, a grid, a fin
                    {
                        c = Color.Lerp(K("ff5a8a"), K("1c0a4a"), Mathf.Clamp01((p.y - 0.36f) * 1.7f));
                        float sun = Circle(p, V(0.5f, 0.56f), 0.27f);
                        float cut = Mathf.Sin((p.y - 0.29f) * 95f) - (p.y - 0.36f) * 7f;
                        if (sun < 0.01f && !(p.y < 0.6f && cut > -0.15f))
                            Ink(ref c, sun, Color.Lerp(K("ff3a8a"), K("ffe04a"), (p.y - 0.3f) * 2f));
                        if (p.y < 0.36f)
                        {
                            float z = 0.09f / (0.37f - p.y), gx = (p.x - 0.5f) * z * 26f, gz = z * 9f;
                            c = K("180640");
                            float lx = Mathf.Abs(gx - Mathf.Round(gx)) / Mathf.Max(0.4f, z * 26f / CoverSize * 2f) * 6f,
                                lz = Mathf.Abs(gz - Mathf.Round(gz)) * 7f;
                            c = Color.Lerp(K("ff4ad8"), c, Mathf.Clamp01(Mathf.Min(lx, lz)));
                        }
                        Ink(ref c, Mathf.Abs(p.y - 0.36f) - 0.008f, K("ffd0f8"));
                        float fin = Mathf.Max(Sub(Circle(p, V(0.6f, 0.34f), 0.24f), Circle(p, V(0.76f, 0.44f), 0.2f)), 0.355f - p.y);
                        fin = Mathf.Max(fin, 0.42f - p.x);
                        Ink(ref c, fin - 0.014f, K("4af0ff"));
                        Ink(ref c, fin, K("14063a"));
                        foreach (var h in new[] { V(0.12f, 0.86f), V(0.3f, 0.93f), V(0.86f, 0.9f), V(0.9f, 0.66f), V(0.09f, 0.6f),
                            V(0.66f, 0.92f) })
                            Ink(ref c, Circle(p, h, 0.008f), Color.white);
                        break;
                    }
                default: // a phone off the hook
                    {
                        Ink(ref c, Circle(p, V(0.5f, 0.5f), 0.36f), new Color(1, 1, 1, 0.12f));
                        var q = Rot(p, V(0.5f, 0.5f), 38);
                        float hs = Mathf.Min(Box(q, V(0.5f, 0.6f), V(0.24f, 0.05f), 0.04f),
                            Mathf.Min(Box(q, V(0.3f, 0.52f), V(0.07f, 0.1f), 0.035f), Box(q, V(0.7f, 0.52f), V(0.07f, 0.1f), 0.035f)));
                        Ink(ref c, hs - 0.02f, ink);
                        Ink(ref c, hs, K("e8463c"));
                        for (int i = 0; i < 3; i++) Ink(ref c, Circle(p, V(0.38f + i * 0.12f, 0.2f), 0.028f), Color.white);
                        break;
                    }
            }
        }
    }
}

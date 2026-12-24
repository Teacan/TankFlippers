using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // The painted sheets behind the glass: posters of their own, and what shows above and between the sculpted walls.
    public static partial class BackArt
    {
        /// <summary>A little painting (2 : 1) that tiles sideways: x counts in heights (0..2), y from the bottom (0..1).</summary>
        sealed class Sheet
        {
            public readonly int W, H;
            public readonly Color[] px;
            public readonly System.Random r;

            public Sheet(int h, int seed)
            {
                H = h;
                W = h * 2;
                px = new Color[W * H];
                r = new System.Random(seed);
            }

            public float R(float a, float b) => a + (float)r.NextDouble() * (b - a);

            public void Fill(Func<float, float, Color> f)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = f((x + 0.5f) / H, (y + 0.5f) / H);
            }

            public void Grad(string top, string mid, string bot, float at = 0.5f)
            {
                Color a = Mats.Hex(top), m = Mats.Hex(mid), b = Mats.Hex(bot);
                for (int y = 0; y < H; y++)
                {
                    float v = (y + 0.5f) / H;
                    var c = v > at ? Color.Lerp(m, a, (v - at) / (1f - at)) : Color.Lerp(b, m, v / at);
                    for (int x = 0; x < W; x++) px[y * W + x] = c;
                }
            }

            /// <summary>Noise that joins up at the sides.</summary>
            public static float N(float x, float y, float scale, int seed)
            {
                float t = Mathf.Repeat(x, 2f) / 2f, a = Tex.Fbm(Mathf.Repeat(x, 2f) * scale, y * scale, seed, 3),
                    b = Tex.Fbm((Mathf.Repeat(x, 2f) - 2f) * scale + 100f, y * scale, seed, 3),
                    a0 = Tex.Fbm(Mathf.Repeat(x, 2f) * scale + 100f, y * scale, seed, 3);
                return Mathf.Lerp(a0, b, Mathf.SmoothStep(0, 1, (t - 0.75f) * 4f)) * 1f + 0f * a;
            }

            /// <summary>Paints where `d(dx, dy)` (metres-ish, from the centre) is below 0, with a soft pixel edge.</summary>
            public void Shape(float cx, float cy, float ext, Func<float, float, float> d, Func<float, float, Color> col, float soft = 0f)
            {
                float edge = Mathf.Max(soft, 1.2f / H);
                int x0 = Mathf.FloorToInt((cx - ext) * H), x1 = Mathf.CeilToInt((cx + ext) * H),
                    y0 = Mathf.Max(0, Mathf.FloorToInt((cy - ext) * H)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt((cy + ext) * H));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f) / H - cx, dy = (y + 0.5f) / H - cy, v = Mathf.Clamp01(-d(dx, dy) / edge + 0.5f);
                        if (v <= 0) continue;
                        int i = y * W + ((x % W) + W) % W;
                        var c = col(dx, dy);
                        px[i] = Color.Lerp(px[i], new Color(c.r, c.g, c.b, 1f), v * c.a);
                    }
            }

            public void Disc(float x, float y, float rad, Color c, float soft = 0f) =>
                Shape(x, y, rad + soft, (a, b) => Mathf.Sqrt(a * a + b * b) - rad, (a, b) => c, soft);

            /// <summary>A soft light: brightest in the middle.</summary>
            public void Light(float x, float y, float rad, Color c) => Shape(x, y, rad, (a, b) => -1f, (a, b) =>
            {
                float k = Mathf.Clamp01(1f - Mathf.Sqrt(a * a + b * b) / rad);
                return new Color(c.r, c.g, c.b, c.a * k * k);
            });

            public void Oval(float x, float y, float rx, float ry, float ang, Color c, float soft = 0f)
            {
                float co = Mathf.Cos(ang), si = Mathf.Sin(ang), m = Mathf.Min(rx, ry);
                Shape(x, y, Mathf.Max(rx, ry) + soft, (a, b) =>
                {
                    float u = (a * co + b * si) / rx, v = (-a * si + b * co) / ry;
                    return (Mathf.Sqrt(u * u + v * v) - 1f) * m;
                }, (a, b) => c, soft);
            }

            /// <summary>A pointed leaf from (x, y) in direction `ang`: a lighter half, a vein, ribs.</summary>
            public void Leaf(float x, float y, float len, float wid, float ang, Color c, float ribs = 0f)
            {
                float co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                Color hi = c * 1.22f, lo = c * 0.78f;
                hi.a = lo.a = c.a;
                float W2(float t) => wid * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t), 0.72f));
                Shape(x + co * len * 0.5f, y + si * len * 0.5f, len * 0.62f, (a, b) =>
                {
                    float u = (a * co + b * si) / len + 0.5f, v = -a * si + b * co;
                    if (u < 0 || u > 1) return 1f;
                    return Mathf.Abs(v) - W2(u) * (ribs > 0 ? 0.86f + 0.14f * Mathf.Cos(u * ribs * 6.28f) : 1f);
                }, (a, b) =>
                {
                    float u = (a * co + b * si) / len + 0.5f, v = -a * si + b * co;
                    if (Mathf.Abs(v) < len * 0.009f) return lo;
                    float rb = Mathf.Repeat((u - Mathf.Abs(v) / wid * 0.5f) * 9f, 1f);
                    return rb < 0.12f && ribs > 0 ? lo : v > 0 ? hi : c;
                });
            }

            /// <summary>A stroke through the points.</summary>
            public void Line(List<Vector2> p, float w0, float w1, Color c)
            {
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    Vector2 a = p[i], b = p[i + 1];
                    float ra = Mathf.Lerp(w0, w1, i / (float)(p.Count - 1)), rb = Mathf.Lerp(w0, w1, (i + 1f) / (p.Count - 1));
                    var ab = b - a;
                    float l2 = Mathf.Max(1e-8f, ab.sqrMagnitude);
                    var m = (a + b) * 0.5f;
                    Shape(m.x, m.y, ab.magnitude * 0.5f + Mathf.Max(ra, rb) + 0.01f, (dx, dy) =>
                    {
                        var q = new Vector2(m.x + dx, m.y + dy) - a;
                        float t = Mathf.Clamp01(Vector2.Dot(q, ab) / l2);
                        return (q - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
                    }, (dx, dy) => c);
                }
            }

            /// <summary>Everything below a hilly line (periodic).</summary>
            public void Hills(float baseY, float amp, int seed, Color c, Color low, float freq = 1f)
            {
                float a = (seed * 0.37f) % 6.28f, b = (seed * 0.71f) % 6.28f, d = (seed * 1.3f) % 6.28f;
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 6.2832f * freq,
                        h = baseY + amp
                            * (0.5f * Mathf.Sin(u * 2f + a) + 0.3f * Mathf.Sin(u * 5f + b) + 0.2f * Mathf.Sin(u * 11f + d)
                                + 0.12f * Mathf.Sin(u * 23f + a));
                    for (int y = 0; y < H; y++)
                    {
                        float v = (y + 0.5f) / H, k = Mathf.Clamp01((h - v) * H + 0.5f);
                        if (k <= 0) break;
                        var cc = Color.Lerp(low, c, v / Mathf.Max(0.01f, h));
                        px[y * W + x] = Color.Lerp(px[y * W + x], new Color(cc.r, cc.g, cc.b), k * c.a);
                    }
                }
            }

            /// <summary>Slanting sun rays from above.</summary>
            public void Rays(Color c, float strength, int seed, float reach = 1f)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float v = (y + 0.5f) / H, u = ((x + 0.5f) / W + (1f - v) * 0.1f) * 6.2832f,
                            s = 0.5f + 0.5f * Mathf.Sin(u * 5f + seed) * Mathf.Sin(u * 3f + seed * 2.1f + 0.6f * v)
                                + 0.22f * Mathf.Sin(u * 11f + seed * 0.7f);
                        float k = Mathf.Clamp01((s - 0.5f) * 1.8f) * Mathf.Clamp01((v - 1f + reach) / reach) * strength;
                        px[y * W + x] = Color.Lerp(px[y * W + x], c, k);
                    }
            }

            public void Fish(float x, float y, float s, int dir, Color c, float tall = 0.5f)
            {
                Oval(x, y, s, s * tall, 0, c);
                Shape(x - dir * s * 1.25f, y, s, (a, b) =>
                {
                    float u = a * dir / s;
                    return u > 0.55f || u < -0.45f ? 1f : (Mathf.Abs(b) / s - (0.14f + 0.44f * (0.55f - u))) * s;
                }, (a, b) => c);
            }

            public void Eyes(float x, float y, float s, Color white)
            {
                foreach (int e in new[] { -1, 1 })
                {
                    Disc(x + e * s * 0.62f, y, s * 0.5f, white);
                    Disc(x + e * s * 0.62f + s * 0.1f, y - s * 0.04f, s * 0.2f, new Color(0.05f, 0.05f, 0.08f));
                }
            }
        }

        static readonly Dictionary<int, Texture2D> posters = new Dictionary<int, Texture2D>();
        static readonly Dictionary<int, Sheet> sheets = new Dictionary<int, Sheet>();

        static Color H(string h, float a = 1f)
        {
            var c = Mats.Hex(h);
            c.a = a;
            return c;
        }

        static Texture2D Poster(int type)
        {
            if (posters.TryGetValue(type, out var t) && t != null) return t;
            if (All[type].tile != null) return posters[type] = BlendArt.Tex(All[type].tile);
            var s = Paint(type);
            t = new Texture2D(s.W, s.H, TextureFormat.RGBA32, true) { name = "poster" + type, wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels(s.px);
            t.Apply(true, true);
            posters[type] = t;
            return t;
        }

        static Color[] PosterPixels(int type, out int w, out int h)
        {
            if (All[type].tile != null)
            {
                var t = BlendArt.Tile(All[type].tile);
                w = t.w;
                h = t.h;
                var c = new Color[t.C.Length];
                for (int i = 0; i < c.Length; i++) c[i] = t.C[i];
                return c;
            }
            var s = Paint(type);
            w = s.W;
            h = s.H;
            return s.px;
        }

        static Sheet Paint(int type)
        {
            if (sheets.TryGetValue(type, out var s)) return s;
            bool big = !All[type].wall || type == Forest || type == Bamboo || type == Kelp || type == Mangrove || type == Grass;
            s = new Sheet(big ? 256 : 64, 100 + type * 7);
            switch (type)
            {
                case LightScreen: s.Grad("fbfdfd", "e6eff2", "c9d8de", 0.45f); break;
                case TealFilm: s.Grad("1b5560", "123f4a", "08222b", 0.5f); break;
                case BlackFilm: s.Grad("1c1f21", "121415", "0a0b0c", 0.5f); break;
                case Ocean: PaintOcean(s); break;
                case Midnight: PaintMidnight(s); break;
                case Jungle: PaintJungle(s); break;
                case Space: PaintSpace(s); break;
                case Forest: PaintForest(s); break;
                case Bamboo: PaintBamboo(s); break;
                case Kelp: PaintKelp(s); break;
                case Mangrove: PaintMangrove(s); break;
                case Grass: PaintMeadow(s); break;
                case Canyon: s.Grad("7fb8d8", "e8b088", "8a3a2a"); break;
                case Lava: s.Grad("120a14", "3a1218", "7a2010", 0.35f); break;
                case Waterfall: s.Grad("4a8f8a", "1f5a5a", "0c2c30"); s.Rays(H("c8fff0"), 0.35f, 4); break;
                case SandFall: s.Grad("5ab8d0", "2f86a8", "8a5a34", 0.3f); s.Rays(H("e8fbff"), 0.35f, 3); break;
                case Reef: s.Grad("48b8f0", "1c6fc0", "141a58", 0.45f); s.Rays(H("d0f4ff"), 0.4f, 5); break;
                case Temple: s.Grad("3a9aa8", "1c5f74", "0f2c34"); s.Rays(H("c8fff0"), 0.4f, 2); break;
                case Wreck: s.Grad("2f7f9a", "17506e", "0a1c2c"); s.Rays(H("c0f0ff"), 0.3f, 6); break;
                case Ice: s.Grad("d8f6ff", "7cc8f0", "1c4f9a"); break;
                case Moss: case Plants: s.Grad("1a4a26", "12381c", "0a2010"); break;
                case Roots: case Branches: s.Grad("5a7a4a", "3a4a2c", "1c1610"); break;
                default: s.Grad("4a7f98", "2a5268", "101e2a"); break;
            }
            sheets[type] = s;
            return s;
        }

        static void PaintOcean(Sheet s)
        {
            s.Grad("63d2f4", "2489d8", "0c2f7e", 0.55f);
            s.Rays(H("d8f8ff"), 0.55f, 3, 0.9f);
            // a far reef in three steps, lighter the further away
            s.Hills(0.27f, 0.07f, 3, H("2f7fcb"), H("1d58a8"));
            foreach (var x in new[] { 0.3f, 1.35f }) for (int i = 0; i < 5; i++)
            {
                var p = new List<Vector2>
                    { new Vector2(x + i * 0.035f, 0.22f), new Vector2(x + i * 0.045f - 0.02f, 0.33f + 0.03f * (i % 3)) };
                s.Line(p, 0.012f, 0.008f, H("2a74c0"));
            }
            // the whale
            {
                float x = 1.36f, y = 0.66f;
                var c = H("2f78c8");
                s.Oval(x, y, 0.19f, 0.075f, 0.06f, c);
                s.Oval(x + 0.05f, y - 0.03f, 0.13f, 0.05f, 0.06f, H("4f9ae0"));
                s.Line(new List<Vector2> { new Vector2(x - 0.15f, y), new Vector2(x - 0.24f, y + 0.02f),
                    new Vector2(x - 0.29f, y + 0.05f) }, 0.035f, 0.012f, c);
                s.Oval(x - 0.31f, y + 0.085f, 0.055f, 0.02f, 0.9f, c);
                s.Oval(x - 0.335f, y + 0.045f, 0.055f, 0.018f, -0.35f + 3.14f, c);
                s.Oval(x + 0.02f, y - 0.075f, 0.05f, 0.018f, -0.9f, c);
                s.Disc(x + 0.125f, y + 0.012f, 0.014f, H("e8f8ff"));
                s.Disc(x + 0.129f, y + 0.012f, 0.007f, H("0c2f6e"));
                s.Line(new List<Vector2> { new Vector2(x + 0.185f, y - 0.012f), new Vector2(x + 0.14f, y - 0.026f),
                    new Vector2(x + 0.1f, y - 0.022f) }, 0.004f, 0.003f, H("1c55a0"));
            }
            for (int i = 0; i < 26; i++)
            {
                float a = s.R(0, 6.28f), r = Mathf.Sqrt(s.R(0, 1));
                s.Fish(0.55f + Mathf.Cos(a) * r * 0.2f, 0.6f + Mathf.Sin(a) * r * 0.09f, s.R(0.011f, 0.017f), 1,
                    H(i % 3 == 0 ? "a8e4f8" : "1f62b4"), 0.42f);
            }
            s.Hills(0.17f, 0.075f, 11, H("1b56a6"), H("123a80"));
            for (int i = 0; i < 9; i++)
            {
                float x = s.R(0, 2f), h = s.R(0.06f, 0.15f);
                for (int k = -2; k <= 2; k++)
                    s.Line(new List<Vector2> { new Vector2(x, 0.1f), new Vector2(x + k * 0.022f, 0.14f + h * 0.5f),
                        new Vector2(x + k * 0.035f, 0.15f + h) }, 0.009f, 0.006f, H("174b98"));
            }
            s.Hills(0.08f, 0.06f, 23, H("0e2f74"), H("081c4c"));
            for (int i = 0; i < 6; i++) { float x = s.R(0, 2f); s.Disc(x, 0.1f, s.R(0.03f, 0.06f), H("0e2f74")); }
            for (int i = 0; i < 40; i++)
            {
                float x = s.R(0, 2f), y = s.R(0.1f, 1f), r = s.R(0.003f, 0.009f);
                s.Disc(x, y, r, H("bff0ff", 0.5f));
                s.Disc(x + r * 0.2f, y - r * 0.2f, r * 0.7f, H("4aa8e4", 0.5f));
            }
        }

        static void PaintMidnight(Sheet s)
        {
            s.Grad("0b1226", "070b16", "030408");
            s.Hills(0.12f, 0.06f, 5, H("0d1830"), H("05070d"));
            s.Hills(0.06f, 0.05f, 17, H("060a14"), H("020306"));
            for (int i = 0; i < 90; i++)
            {
                float x = s.R(0, 2f), y = s.R(0.05f, 1f), r = s.R(0.0015f, 0.0042f);
                var c = H(i % 5 == 0 ? "c08aff" : i % 3 == 0 ? "4affd0" : "5ab8ff");
                if (i % 6 == 0) s.Light(x, y, r * 7f, new Color(c.r, c.g, c.b, 0.5f));
                s.Disc(x, y, r, new Color(c.r, c.g, c.b, s.R(0.45f, 0.95f)));
            }
            // three jellyfish that make their own light, and an anglerfish keeping very still
            foreach (var p in new[] { new Vector3(0.4f, 0.62f, 0.07f), new Vector3(1.05f, 0.4f, 0.045f), new Vector3(1.72f, 0.7f, 0.055f) })
            {
                s.Light(p.x, p.y, p.z * 3f, H("4a8aff", 0.45f));
                for (int k = -2; k <= 2; k++)
                {
                    var l = new List<Vector2>();
                    for (int i = 0; i <= 6; i++)
                        l.Add(new Vector2(p.x + k * p.z * 0.32f + Mathf.Sin(i * 1.3f + k) * p.z * 0.12f, p.y - i * p.z * 0.4f));
                    s.Line(l, p.z * 0.07f, p.z * 0.02f, H("6ab8ff", 0.7f));
                }
                s.Shape(p.x, p.y, p.z * 1.2f, (a, b) => b < 0 ? 1f : Mathf.Sqrt(a * a + b * b * 1.5f) - p.z,
                    (a, b) => Color.Lerp(H("3a6ae0", 0.9f), H("b8f0ff", 0.95f), b / p.z));
            }
            s.Light(1.42f, 0.27f, 0.09f, H("ffe08a", 0.7f));
            s.Oval(1.55f, 0.2f, 0.075f, 0.055f, 0, H("111a30"));
            s.Line(new List<Vector2> { new Vector2(1.53f, 0.25f), new Vector2(1.47f, 0.3f), new Vector2(1.42f, 0.275f) }, 0.004f, 0.003f,
                H("1a2644"));
            s.Disc(1.42f, 0.268f, 0.011f, H("fff2b0"));
            s.Disc(1.51f, 0.215f, 0.012f, H("e8f0ff"));
            s.Disc(1.507f, 0.215f, 0.005f, H("05070d"));
            for (int k = 0; k < 5; k++)
                s.Shape(1.492f + k * 0.011f, 0.178f, 0.012f, (a, b) => Mathf.Abs(a) - 0.004f * (1f + b / 0.012f), (a, b) => H("dfe8ff"));
        }

        static void PaintJungle(Sheet s)
        {
            s.Grad("8ad07a", "2f7a48", "0c2a1a", 0.5f);
            s.Rays(H("f4ffc0"), 0.6f, 7, 1f);
            void Bush(int n, float y0, float y1, float l0, float l1, string[] c, float dark)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = s.R(0, 2f), y = s.R(y0, y1), a = s.R(-0.5f, 3.6f), l = s.R(l0, l1);
                    var k = H(c[s.r.Next(c.Length)]) * dark;
                    k.a = 1;
                    s.Leaf(x, y, l, l * s.R(0.28f, 0.5f), a, k, s.r.Next(3) == 0 ? 6f : 0f);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float x = i * 0.29f + s.R(-0.05f, 0.05f), w = s.R(0.014f, 0.034f);
                s.Line(new List<Vector2> { new Vector2(x, -0.05f), new Vector2(x + 0.03f, 0.5f), new Vector2(x - 0.01f, 1.05f) }, w * 1.3f,
                    w, H("3a6a40"));
            }
            Bush(90, 0.1f, 0.95f, 0.08f, 0.17f, new[] { "5aa850", "4a9a58", "78b84a" }, 0.95f);
            for (int i = 0; i < 9; i++)
            {
                float x = s.R(0, 2f), l = s.R(0.35f, 0.8f);
                var p = new List<Vector2>();
                for (int k = 0; k <= 10; k++) p.Add(new Vector2(x + 0.03f * Mathf.Sin(k * 0.8f + i), 1.02f - l * k / 10f));
                s.Line(p, 0.006f, 0.004f, H("2a5a2c"));
                for (int k = 1; k <= 10; k++) s.Leaf(p[k].x, p[k].y, 0.045f, 0.022f, k % 2 == 0 ? -0.5f : 3.6f, H("4fae44"));
            }
            Bush(70, 0f, 0.7f, 0.12f, 0.24f, new[] { "2f8a42", "3a9a3c", "237a4a" }, 0.9f);
            s.Oval(0.62f, 0.44f, 0.1f, 0.06f, 0, H("07180e"), 0.03f);
            s.Eyes(0.62f, 0.445f, 0.036f, H("fff6b0"));
            for (int i = 0; i < 5; i++)
            {
                float x = s.R(0, 2f), y = s.R(0.4f, 0.8f);
                var c = H(i % 2 == 0 ? "ff6a7a" : "ffb03a");
                for (int k = 0; k < 6; k++) s.Leaf(x, y, 0.05f, 0.026f, k * 1.047f, c);
                s.Disc(x, y, 0.012f, H("fff2a0"));
            }
            Bush(46, -0.08f, 0.32f, 0.18f, 0.34f, new[] { "155a34", "1c6a34", "0f4a30" }, 0.85f);
            Bush(14, 0.92f, 1.1f, 0.2f, 0.36f, new[] { "155a34", "0f4a30" }, 0.8f);
        }

        static void PaintSpace(Sheet s)
        {
            s.Fill((x, y) =>
            {
                float n = Sheet.N(x, y, 2.6f, 9), m = Sheet.N(x + 0.7f, y, 4.5f, 31);
                var c = Color.Lerp(H("080616"), H("2c1660"), Mathf.Clamp01((n - 0.35f) * 2.6f));
                c = Color.Lerp(c, H("b23a9a"), Mathf.Clamp01((n - 0.55f) * 3.2f) * 0.75f);
                return Color.Lerp(c, H("2a9ad8"), Mathf.Clamp01((m - 0.58f) * 4f) * 0.55f);
            });
            for (int i = 0; i < 260; i++)
            {
                float x = s.R(0, 2f), y = s.R(0, 1f), r = s.R(0.0012f, 0.0034f);
                s.Disc(x, y, r, H(i % 7 == 0 ? "ffd8a0" : i % 5 == 0 ? "a8d0ff" : "ffffff", s.R(0.4f, 1f)));
            }
            for (int i = 0; i < 12; i++)
            {
                float x = s.R(0, 2f), y = s.R(0.1f, 1f), r = s.R(0.012f, 0.026f);
                s.Light(x, y, r * 1.4f, H("c8e0ff", 0.6f));
                s.Shape(x, y, r, (a, b) => (Mathf.Sqrt(Mathf.Abs(a)) + Mathf.Sqrt(Mathf.Abs(b)) - Mathf.Sqrt(r)) * 0.1f,
                    (a, b) => H("ffffff"));
            }
            // the ringed planet: back half of the ring, ball, front half
            {
                float x = 0.55f, y = 0.62f, r = 0.15f;
                void Ring(bool front) => s.Shape(x, y, r * 2.2f, (a, b) =>
                {
                    float u = a * 0.94f + b * 0.34f, v = (-a * 0.34f + b * 0.94f) / 0.26f;
                    if (front != v < 0) return 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    return Mathf.Abs(d - r * 1.7f) - r * 0.28f;
                }, (a, b) =>
                {
                    float u = a * 0.94f + b * 0.34f, v = (-a * 0.34f + b * 0.94f) / 0.26f, d = Mathf.Sqrt(u * u + v * v) / r;
                    return d > 1.74f && d < 1.8f ? H("5a3a78") : H(d < 1.62f ? "ffdf9a" : "f0a868");
                });
                s.Light(x, y, r * 2.2f, H("ff9a6a", 0.4f));
                Ring(false);
                s.Shape(x, y, r * 1.05f, (a, b) => Mathf.Sqrt(a * a + b * b) - r, (a, b) =>
                {
                    float bn = Mathf.Repeat((b + a * 0.3f) / r * 2.6f + 0.25f * Mathf.Sin(a / r * 4f), 1f);
                    var c = bn < 0.4f ? H("f28a5a") : bn < 0.7f ? H("ffb870") : H("d8605a");
                    return (a * -0.7f + b * 0.7f) < -r * 0.32f ? Color.Lerp(c, H("5a2050"), 0.6f) : c;
                });
                Ring(true);
            }
            s.Shape(1.5f, 0.36f, 0.08f, (a, b) => Mathf.Sqrt(a * a + b * b) - 0.07f, (a, b) => a - b > 0.045f ? H("6a7a9a") : H("d0dcec"));
            s.Disc(1.48f, 0.38f, 0.014f, H("a8b6cc"));
            s.Disc(1.515f, 0.345f, 0.009f, H("8c9ab4"));
            s.Disc(1.475f, 0.335f, 0.008f, H("a8b6cc"));
            {
                float x = 1.2f, y = 0.74f;
                s.Shape(x, y - 0.1f, 0.14f, (a, b) => Mathf.Abs(a) - 0.018f - (0.08f - b) * 0.22f + (b > 0.08f ? 1f : 0f),
                    (a, b) => H("b8ffb0", 0.3f * Mathf.Clamp01((b + 0.1f) / 0.14f)));
                s.Oval(x, y + 0.018f, 0.024f, 0.024f, 0, H("a8f4ff"));
                s.Oval(x, y, 0.055f, 0.017f, 0.08f, H("c8d0dc"));
                s.Oval(x, y - 0.006f, 0.05f, 0.009f, 0.08f, H("7a86a0"));
                for (int k = -2; k <= 2; k++) s.Disc(x + k * 0.018f, y - 0.004f, 0.0045f, H(k % 2 == 0 ? "ffe04a" : "ff6a8a"));
                s.Disc(x - 0.004f, y + 0.024f, 0.008f, H("7ae05a"));
            }
            s.Line(new List<Vector2> { new Vector2(1.96f, 0.93f), new Vector2(1.8f, 0.86f), new Vector2(1.7f, 0.815f) }, 0.001f, 0.007f,
                H("dff4ff", 0.85f));
            s.Disc(1.7f, 0.815f, 0.011f, H("ffffff"));
        }

        static void PaintForest(Sheet s)
        {
            s.Grad("a8d890", "4a9a78", "14402e", 0.5f);
            s.Rays(H("f8ffd0"), 0.65f, 5, 1f);
            for (int layer = 0; layer < 3; layer++) for (int i = 0; i < 5 + layer; i++)
            {
                float x = (i + s.R(0.1f, 0.9f)) / (5 + layer) * 2f, w = s.R(0.02f, 0.045f) * (0.7f + layer * 0.35f);
                var c = H(layer == 0 ? "6ab088" : layer == 1 ? "3f8266" : "245a46");
                s.Line(new List<Vector2> { new Vector2(x, -0.05f), new Vector2(x, 0.06f), new Vector2(x + 0.01f, 0.25f),
                    new Vector2(x, 1.05f) }, w * 1.9f, w * 0.8f, c);
                foreach (int k in new[] { -1, 1 })
                    s.Line(new List<Vector2> { new Vector2(x, 0.2f), new Vector2(x + k * w * 1.6f, 0.06f),
                        new Vector2(x + k * w * 3f, -0.02f) }, w * 0.5f, w * 0.3f, c);
            }
            for (int i = 0; i < 60; i++)
                s.Leaf(s.R(0, 2f), s.R(0.85f, 1.05f), s.R(0.06f, 0.13f), s.R(0.03f, 0.05f), s.R(-2.6f, -0.5f),
                    H(i % 2 == 0 ? "2a7a44" : "4a9a4a"));
            s.Hills(0.07f, 0.05f, 9, H("1c4a34"), H("0c2a1c"));
        }

        static void PaintBamboo(Sheet s)
        {
            s.Grad("dcf0a0", "86bc6a", "2f6a44", 0.45f);
            s.Rays(H("ffffe0"), 0.55f, 2, 1f);
            for (int layer = 0; layer < 2; layer++) for (int i = 0; i < 16; i++)
            {
                float x = (i + s.R(0.1f, 0.9f)) / 16f * 2f, w = 0.007f + layer * 0.006f;
                var c = H(layer == 0 ? "8fc474" : "5a9c4c");
                s.Line(new List<Vector2> { new Vector2(x, -0.05f), new Vector2(x + s.R(-0.03f, 0.03f), 1.05f) }, w, w, c);
                for (float y = s.R(0.02f, 0.1f); y < 1f; y += 0.12f) s.Oval(x, y, w * 1.4f, 0.004f, 0, H(layer == 0 ? "c0e09a" : "9acb6a"));
            }
            for (int i = 0; i < 90; i++)
                s.Leaf(s.R(0, 2f), s.R(0.35f, 1.05f), s.R(0.05f, 0.1f), 0.014f, s.R(-2.7f, -0.4f), H(i % 3 == 0 ? "a8d85a" : "5ea044"));
        }

        static void PaintKelp(Sheet s)
        {
            s.Grad("b0f0c0", "2fa48c", "0a3a50", 0.6f);
            s.Rays(H("f4ffd8"), 0.65f, 8, 1f);
            s.Hills(0.12f, 0.06f, 4, H("1c6a6a"), H("0c3c4c"));
            for (int layer = 0; layer < 2; layer++) for (int i = 0; i < 10; i++)
            {
                float x = (i + s.R(0f, 1f)) / 10f * 2f, ph = s.R(0, 6f);
                var c = H(layer == 0 ? "3f9a80" : "2a6f58");
                var p = new List<Vector2>();
                for (int k = 0; k <= 14; k++) p.Add(new Vector2(x + 0.025f * Mathf.Sin(k * 0.6f + ph), k / 14f * 1.05f));
                s.Line(p, 0.004f, 0.003f, c);
                for (int k = 1; k <= 14; k++) s.Leaf(p[k].x, p[k].y, s.R(0.06f, 0.1f), 0.02f, k % 2 == 0 ? 0.5f : 2.7f, c);
            }
        }

        static void PaintMangrove(Sheet s)
        {
            s.Grad("d8f0b0", "5ab09a", "3a5a3c", 0.5f);
            s.Rays(H("ffffe0"), 0.6f, 6, 1f);
            for (int i = 0; i < 7; i++)
            {
                float x = (i + s.R(0.2f, 0.8f)) / 7f * 2f, y = s.R(0.55f, 0.75f);
                var c = H(i % 2 == 0 ? "5a9a84" : "44806c");
                s.Line(new List<Vector2> { new Vector2(x, 1.05f), new Vector2(x, y) }, 0.02f, 0.018f, c);
                for (int k = -3; k <= 3; k++)
                {
                    var p = new List<Vector2>();
                    for (int j = 0; j <= 7; j++)
                    {
                        float t = j / 7f;
                        p.Add(new Vector2(x + k * 0.06f * Mathf.Sin(t * 1.57f), y * (1f - t * t)));
                    }
                    s.Line(p, 0.009f, 0.006f, c);
                }
            }
            s.Hills(0.07f, 0.04f, 12, H("5a6a3c"), H("3a4a2a"));
            for (int i = 0; i < 40; i++)
                s.Leaf(s.R(0, 2f), s.R(0.88f, 1.05f), s.R(0.05f, 0.09f), 0.035f, s.R(-2.7f, -0.4f), H(i % 2 == 0 ? "3a9048" : "6ab84a"));
        }

        static void PaintMeadow(Sheet s)
        {
            s.Grad("7fd4f8", "bfecf4", "a8dca0", 0.42f);
            foreach (var p in new[] { new Vector3(0.35f, 0.84f, 0.06f), new Vector3(1.2f, 0.9f, 0.045f), new Vector3(1.75f, 0.8f, 0.055f) })
                for (int k = -2; k <= 2; k++)
                    s.Disc(p.x + k * p.z * 0.8f, p.y + (k % 2 == 0 ? p.z * 0.25f
                        : 0), p.z * (1f - Mathf.Abs(k) * 0.22f), H("ffffff", 0.95f));
            s.Hills(0.62f, 0.06f, 5, H("a8d8a0"), H("8ac888"));
            s.Hills(0.5f, 0.06f, 14, H("7cc46a"), H("5aac54"));
            foreach (var x in new[] { 0.7f, 0.78f, 1.5f })
            {
                s.Line(new List<Vector2> { new Vector2(x, 0.5f), new Vector2(x, 0.62f) }, 0.007f, 0.006f, H("6a4a30"));
                s.Disc(x, 0.67f, 0.05f, H("4a9a48"));
                s.Disc(x - 0.015f, 0.685f, 0.03f, H("6ab858"));
            }
            s.Hills(0.38f, 0.05f, 21, H("5ab048"), H("3a8a38"));
        }

        // ------------------------------------------------------------------ running water, running sand
        static Texture2D waterTex, sandTex;

        /// <summary>Long pale streaks, tiling both ways; v runs down the fall.</summary>
        static Texture2D Streaks(string name, Color a, Color b, Color c, float hard, int seed)
        {
            const int W = 32, HH = 128;
            var t = new Texture2D(W, HH, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear };
            var px = new Color[W * HH];
            for (int y = 0; y < HH; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)HH, u = x / (float)W;
                    float n(float yy) => Tex.Fbm(u * 9f, yy * 5f, seed, 2);
                    float k = Mathf.Lerp(n(v), n(v - 1f), Mathf.SmoothStep(0, 1, v)),
                        k2 = Mathf.Lerp(Tex.ValueNoise(u * 16f + 40, v * 12f, seed + 3),
                            Tex.ValueNoise(u * 16f + 40, (v - 1f) * 12f + 12f * 0f, seed + 3), Mathf.SmoothStep(0, 1, v));
                    var q = Color.Lerp(a, b, Mathf.Clamp01((k - 0.5f) * hard + 0.5f));
                    px[y * W + x] = Color.Lerp(q, c, Mathf.Clamp01((k2 - 0.62f) * hard * 1.4f));
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        public static Texture2D WaterTex
        {
            get
            {
                if (waterTex == null) waterTex = Streaks("watertex", H("5fc4ec"), H("bfeeff"), H("ffffff"), 5f, 4);
                return waterTex;
            }
        }

        public static Texture2D SandTex
        {
            get
            {
                if (sandTex == null) sandTex = Streaks("sandtex", H("e6bd78"), H("f3d294"), H("fff0c4"), 3f, 9);
                return sandTex;
            }
        }
    }
}

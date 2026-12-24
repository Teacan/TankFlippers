using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace TF
{
    /// <summary>The motifs of the shop's wallpapers and floors. Seamless: 0..1 in both directions is one tile.</summary>
    public enum Motif : byte
    {
        None, Bubbles, FishSchool, Kelp, Scales, Stripes, Coral, Puffers, Retro, Stars, Damask, Map,
        Planks, Herringbone, PoolTiles, Checker, Terrazzo, Sand, Hexagons, Carpet, Koi, Coins,
        Brick, Pegboard, Osb, Corrugated, Subway, Blueprint, Hull,
        CheckerPlate, Epoxy, Studs, RoughPlanks, AntiSlip, Grating, Paint
    }

    /// <summary>Paints the wallpapers and floors as smooth shapes at any size (a sharp one for the room, a small one for the
    /// phone), one row per thread. Nothing here touches Unity objects until the pixels are done.</summary>
    public static class LookTex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(ShopLook l, int size)
        {
            string key = l.name + size;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            var px = new Color32[size * size];
            Color a = l.a, b = l.b, c = l.c;
            var m = l.motif;
            Parallel.For(0, size, y =>
            {
                var p = new Pen { px = 1.2f / size, a = a, b = b, c = c };
                for (int x = 0; x < size; x++) px[y * size + x] = p.At(m, (x + 0.5f) / size, (y + 0.5f) / size);
            });
            t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Look_" + l.name, wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return cache[key] = t;
        }

        /// <summary>One thread's brush: colour <c>o</c> is painted over by shapes given as signed distances (tile units).</summary>
        struct Pen
        {
            public float px;
            public Color a, b, c;
            Color o;

            static float Frac(float v) => v - Mathf.Floor(v);
            static float Wrap(float v) => v - Mathf.Round(v); // nearest copy of a repeating thing: -0.5..0.5

            static float H(int x, int y, int s)
            {
                unchecked
                {
                    uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
                }
            }

            static int Mod(int v, int n) { v %= n; return v < 0 ? v + n : v; }
            static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
            static Color Sh(Color c, float k) => k <= 1f ? new Color(c.r * k, c.g * k, c.b * k, 1f) : Color.Lerp(c, Color.white, k - 1f);

            void Fill(float d, Color col, float al = 1f)
            {
                float k = Mathf.Clamp01(0.5f - d / px) * al;
                if (k > 0f) o = Color.LerpUnclamped(o, col, k);
            }

            void Line(float d, float w, Color col, float al = 1f) => Fill(Mathf.Abs(d) - w * 0.5f, col, al);

            /// <summary>A soft edge: full inside, gone at distance <paramref name="w"/> outside.</summary>
            void Soft(float d, float w, Color col, float al)
            {
                float k = Mathf.Clamp01(-d / w) * al;
                if (k > 0f) o = Color.LerpUnclamped(o, col, k);
            }

            static float Box(float x, float y, float hx, float hy, float r = 0f)
            {
                float dx = Mathf.Abs(x) - hx + r, dy = Mathf.Abs(y) - hy + r;
                return Mathf.Min(Mathf.Max(dx, dy), 0f) + Len(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)) - r;
            }

            static float Seg(float x, float y, float x0, float y0, float x1, float y1)
            {
                float bx = x1 - x0, by = y1 - y0, t = Mathf.Clamp01(((x - x0) * bx + (y - y0) * by) / (bx * bx + by * by + 1e-9f));
                return Len(x - x0 - bx * t, y - y0 - by * t);
            }

            /// <summary>Signed distance to an ellipse (good enough near its edge).</summary>
            static float Ell(float x, float y, float rx, float ry)
            {
                float k = Len(x / rx, y / ry);
                return (k - 1f) * Mathf.Min(rx, ry) * Mathf.Lerp(1f, k, 0.4f);
            }

            static void Rot(ref float x, ref float y, float deg)
            {
                float r = deg * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r), nx = x * c + y * s;
                y = -x * s + y * c;
                x = nx;
            }

            static float Star(float x, float y, float r, float inner, int n)
            {
                float an = Mathf.PI / n, ang = Mathf.Atan2(x, y);
                ang = Mathf.Abs(ang - Mathf.Round(ang / (2f * an)) * 2f * an);
                float l = Len(x, y), qx = l * Mathf.Sin(ang), qy = l * Mathf.Cos(ang);
                float ix = r * inner * Mathf.Sin(an), iy = r * inner * Mathf.Cos(an) - r; // edge from the tip (0, r) to the notch
                float nx = -iy, ny = ix, nl = Len(nx, ny);
                return (qx * nx + (qy - r) * ny) / nl;
            }

            /// <summary>Smooth noise that repeats after n cells.</summary>
            static float Noise(float x, float y, int nx, int ny, int s)
            {
                int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                float fx = x - ix, fy = y - iy;
                fx = fx * fx * (3 - 2 * fx);
                fy = fy * fy * (3 - 2 * fy);
                float A = H(Mod(ix, nx), Mod(iy, ny), s), B = H(Mod(ix + 1, nx), Mod(iy, ny), s), C = H(Mod(ix, nx), Mod(iy + 1, ny), s),
                    D = H(Mod(ix + 1, nx), Mod(iy + 1, ny), s);
                return Mathf.Lerp(Mathf.Lerp(A, B, fx), Mathf.Lerp(C, D, fx), fy);
            }

            static float Fbm(float u, float v, int n, int s, int oct = 3)
            {
                float r = 0, w = 0.5f, t = 0;
                for (int i = 0; i < oct; i++)
                {
                    r += w * Noise(u * n, v * n, n, n, s + i * 7);
                    t += w;
                    w *= 0.5f;
                    n *= 2;
                }
                return r / t;
            }

            // ---- small motifs, centred on (0,0), about 1 unit = the size given
            void Fish(float x, float y, float s, Color body, Color fin, bool stripes = false)
            {
                x /= s;
                y /= s;
                float keep = px;
                px /= s;
                Fill(Ell(x + 0.52f, y - 0.16f, 0.2f, 0.13f), fin);
                Fill(Ell(x + 0.52f, y + 0.16f, 0.2f, 0.13f), fin);
                Fill(Ell(x + 0.02f, y - 0.24f, 0.2f, 0.12f), fin);
                float d = Ell(x - 0.02f, y, 0.44f, 0.27f);
                Fill(d, body);
                if (stripes)
                {
                    Fill(Mathf.Max(d, Mathf.Abs(x - 0.06f) - 0.035f), fin);
                    Fill(Mathf.Max(d, Mathf.Abs(x + 0.14f) - 0.035f), fin);
                }
                else Fill(Ell(x + 0.02f, y + 0.05f, 0.11f, 0.07f), fin);
                Fill(Len(x - 0.27f, y - 0.06f) - 0.075f, Color.white);
                Fill(Len(x - 0.29f, y - 0.06f) - 0.04f, new Color(0.1f, 0.13f, 0.2f));
                px = keep;
            }

            void Puffer(float x, float y, float s, Color body, Color belly)
            {
                x /= s;
                y /= s;
                float keep = px;
                px /= s;
                Fill(Star(x, y, 0.56f, 0.76f, 14), Sh(body, 0.78f));
                float d = Len(x, y) - 0.42f;
                Fill(Ell(x + 0.44f, y, 0.1f, 0.16f), Sh(body, 0.78f));
                Fill(Ell(x - 0.44f, y, 0.1f, 0.16f), Sh(body, 0.78f));
                Fill(d, body);
                Fill(Mathf.Max(d + 0.02f, Ell(x, y + 0.3f, 0.36f, 0.26f)), belly);
                var ink = new Color(0.13f, 0.14f, 0.2f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Fill(Len(x - i * 0.17f, y - 0.08f) - 0.105f, Color.white);
                    Fill(Len(x - i * 0.15f, y - 0.06f) - 0.05f, ink);
                    Fill(Seg(x, y, i * 0.06f, 0.15f, i * 0.28f, 0.24f) - 0.028f, ink); // the brows of someone who has seen your prices
                }
                float m = Mathf.Abs(Len(x, y + 0.26f) - 0.11f);
                if (y > -0.24f) Fill(m - 0.022f, ink);
                px = keep;
            }

            void Coral(float x, float y, float s, Color col)
            {
                x /= s;
                y /= s;
                float keep = px;
                px /= s;
                float d = Seg(x, y, 0, -0.5f, 0, -0.05f) - 0.065f;
                for (int i = -1; i <= 1; i += 2)
                {
                    d = Mathf.Min(d, Seg(x, y, 0, -0.2f, i * 0.26f, 0.1f) - 0.055f);
                    d = Mathf.Min(d, Seg(x, y, i * 0.26f, 0.1f, i * 0.28f, 0.34f) - 0.05f);
                    d = Mathf.Min(d, Seg(x, y, i * 0.16f, -0.02f, i * 0.42f, -0.04f) - 0.045f);
                    d = Mathf.Min(d, Seg(x, y, i * 0.42f, -0.04f, i * 0.47f, 0.12f) - 0.045f);
                    d = Mathf.Min(d, Seg(x, y, 0, 0f, i * 0.12f, 0.28f) - 0.05f);
                    d = Mathf.Min(d, Seg(x, y, i * 0.12f, 0.28f, i * 0.1f, 0.47f) - 0.045f);
                }
                Fill(d, col);
                Fill(d + 0.032f, Sh(col, 1.25f), 0.7f);
                px = keep;
            }

            public Color32 At(Motif m, float u, float v)
            {
                o = a;
                switch (m)
                {
                    case Motif.Bubbles:
                        {
                            float g = Mathf.Sin((v + 0.03f * Mathf.Sin(u * 12.566f)) * 12.566f);
                            o = Color.Lerp(a, b, 0.18f + 0.18f * g);
                            for (int i = 0; i < 15; i++)
                            {
                                float r = 0.028f + 0.07f * H(i, 1, 5) * H(i, 2, 5) * 1.6f,
                                    x = Wrap(u - (i % 4 + 0.5f + 0.5f * (H(i, 3, 5) - 0.5f)) / 4f),
                                    y = Wrap(v - (i / 4 + 0.5f + 0.55f * (H(i, 4, 5) - 0.5f)) / 4f);
                                float d = Len(x, y) - r;
                                Fill(d, b, 0.55f);
                                Line(d + 0.004f, 0.009f, c);
                                Fill(Ell(x + r * 0.36f, y - r * 0.4f, r * 0.26f, r * 0.18f), Color.white, 0.95f);
                                Fill(Len(x - r * 0.4f, y + r * 0.42f) - r * 0.09f, Color.white, 0.8f);
                            }
                            break;
                        }
                    case Motif.FishSchool:
                        for (int r = 0; r < 4; r++)
                            for (int k = 0; k < 3; k++)
                            {
                                float x = Wrap(u - (k + (r % 2) * 0.5f + 0.25f) / 3f),
                                    y = Wrap(v - (r + 0.5f) / 4f - 0.012f * Mathf.Sin((k + r) * 2.1f));
                                bool odd = r == 2 && k == 1; // the one who missed the briefing
                                if (odd) x = -x;
                                Fish(x, y, 0.2f, odd ? c : r % 2 == 0 ? b : Color.Lerp(b, a, 0.45f), odd ? Sh(c, 0.75f) : Sh(b, 0.8f),
                                    r % 2 == 1);
                                if (!odd)
                                {
                                    Line(Len(x - 0.125f, y - 0.03f) - 0.009f, 0.0035f, b, 0.8f);
                                    Line(Len(x - 0.142f, y - 0.052f) - 0.006f, 0.003f, b, 0.8f);
                                }
                            }
                        break;
                    case Motif.Kelp:
                        o = Color.Lerp(a, Sh(a, 1.12f), 0.5f + 0.5f * Mathf.Sin(u * 18.85f));
                        for (int k = 0; k < 6; k++)
                        {
                            bool back = k % 2 == 1;
                            float x0 = (k + 0.5f) / 6f, sway = 0.022f * Mathf.Sin(v * 6.2832f * (1 + k % 2) + k * 1.7f);
                            var col = back ? Color.Lerp(a, b, 0.45f) : b;
                            float x = Wrap(u - x0 - sway);
                            Line(x, back ? 0.008f : 0.012f, col);
                            int n = back ? 7 : 6;
                            float cell = Mathf.Round(v * n - 0.25f * k), yy = v - (cell + 0.25f * k) / n;
                            for (int s = -1; s <= 1; s += 2)
                            {
                                float lx = x - s * 0.036f, ly = yy - 0.02f - s * 0.02f;
                                Rot(ref lx, ref ly, s * 38f);
                                float d = Ell(lx, ly, 0.038f, 0.0145f);
                                Fill(d, s > 0 ? col : Sh(col, 0.88f));
                                if (!back) Line(Mathf.Max(Mathf.Abs(ly) - 0.0008f, d + 0.006f), 0.002f, Sh(col, 1.3f));
                            }
                        }
                        for (int i = 0; i < 6; i++)
                            Line(Len(Wrap(u - (i + 1f) / 6f), Wrap(v - H(i, 2, 9))) - 0.007f - 0.006f * H(i, 3, 9), 0.004f, c, 0.9f);
                        break;
                    case Motif.Scales:
                        {
                            const int N = 6; // rows go from top to bottom, each one overlapping the row below
                            for (int r = 1; r >= -1; r--)
                            {
                                int row = Mathf.FloorToInt(v * N) - r + 0;
                                row = Mathf.FloorToInt(v * N) + (r == 1 ? -1 : r == 0 ? 0 : 1);
                                float off = Mod(row, 2) * 0.5f, cell = Mathf.Round(u * N - off - 0.5f);
                                float x = u * N - off - 0.5f - cell, y = v * N - row - 0.55f;
                                float R = 0.6f, d = Len(x, Mathf.Min(y, 0f)) - R;
                                if (y > 0) d = Mathf.Abs(x) - R;
                                d /= N;
                                if (d > 0.01f) continue;
                                float h = H(Mod((int)cell, N), Mod(row, N), 3);
                                var col = h < 0.5f ? Color.Lerp(a, b, h * 1.6f) : Color.Lerp(a, Sh(a, 1.25f), (h - 0.5f) * 1.6f);
                                Fill(d, c);
                                Fill(d + 0.007f, col);
                                Soft(d + 0.007f, 0.05f, Sh(col, 1.3f), 0.35f);
                                Line(d + 0.028f, 0.003f, Sh(col, 1.35f), 0.7f);
                            }
                            break;
                        }
                    case Motif.Stripes:
                        {
                            float x = Mathf.Abs(Wrap(u * 3f)) / 3f; // three wide stripes per tile
                            Fill(x - 0.083f, b);
                            float rope = x - 0.108f;
                            Line(rope, 0.014f, Sh(c, 0.8f));
                            Fill(Mathf.Max(Mathf.Abs(rope) - 0.006f, Mathf.Abs(Wrap((v * 28f) + rope * 60f)) / 28f - 0.011f), c);
                            for (int k = 0; k < 3; k++) for (int j = 0; j < 2; j++)
                            {
                                float ax = Wrap(u - k / 3f), ay = Wrap(v - (j + (k % 2) * 0.5f + 0.25f) / 2f); // anchors
                                float d = Mathf.Abs(Len(ax, ay - 0.036f) - 0.009f) - 0.0032f;
                                d = Mathf.Min(d, Seg(ax, ay, 0, 0.026f, 0, -0.038f) - 0.0042f);
                                d = Mathf.Min(d, Seg(ax, ay, -0.018f, 0.014f, 0.018f, 0.014f) - 0.0036f);
                                float arc = Mathf.Abs(Len(ax, ay + 0.006f) - 0.032f) - 0.0042f;
                                if (ay < -0.012f) d = Mathf.Min(d, arc);
                                Fill(d, a, 0.85f);
                            }
                            break;
                        }
                    case Motif.Coral:
                        o = Color.Lerp(a, Sh(a, 0.96f), Fbm(u, v, 3, 4));
                        for (int i = 0; i < 9; i++)
                        {
                            float x = Wrap(u - (i % 3 + 0.5f * (i / 3 % 2) + 0.2f) / 3f), y = Wrap(v - (i / 3 + 0.5f) / 3f);
                            int k = (i * 2 + i / 3) % 3;
                            Rot(ref x, ref y, (H(i, 1, 8) - 0.5f) * 34f);
                            Coral(x, y, 0.23f + 0.05f * H(i, 2, 8), k == 0 ? b : k == 1 ? c : Color.Lerp(b, c, 0.5f));
                        }
                        for (int i = 0; i < 9; i++)
                            Fill(Len(Wrap(u - (i % 3 + 0.5f * (i / 3 % 2) + 0.7f) / 3f), Wrap(v - (i / 3 + 0.92f) / 3f)) - 0.008f
                                - 0.006f * H(i, 5, 8), i % 2 == 0 ? b
                                    : c, 0.8f);
                        break;
                    case Motif.Puffers:
                        Fill(Len(Wrap(u * 8f), Wrap(v * 8f)) / 8f - 0.011f, Sh(a, 0.9f));
                        for (int i = 0; i < 4; i++)
                        {
                            float x = Wrap(u - (i % 2 + (i / 2) * 0.5f + 0.25f) / 2f), y = Wrap(v - (i / 2 + 0.5f) / 2f);
                            // one of them is upside down. Nobody asks.
                            Fill(Len(x, y) - 0.17f, a);
                            Rot(ref x, ref y, i == 2 ? 180f : (i - 1.5f) * 9f);
                            Puffer(x, y, 0.29f, i % 3 == 0 ? b : Color.Lerp(b, c, 0.55f), Sh(a, 1.7f));
                        }
                        break;
                    case Motif.Retro:
                        for (int i = 0; i < 16; i++)
                        {
                            float x = Wrap(u - (i % 4 + 0.5f + 0.35f * (H(i, 1, 6) - 0.5f)) / 4f),
                                y = Wrap(v - (i / 4 + 0.5f + 0.35f * (H(i, 2, 6) - 0.5f)) / 4f);
                            Rot(ref x, ref y, H(i, 3, 6) * 360f);
                            var col = i % 3 == 0 ? b : i % 3 == 1 ? c : new Color(0.16f, 0.16f, 0.24f);
                            switch ((i * 7 + i / 4) % 5)
                            {
                                case 0:
                                    Fill(Mathf.Max(Mathf.Abs(y - 0.012f * Mathf.Sin(x * 95f)) - 0.0065f, Mathf.Abs(x) - 0.07f), col);
                                    break;
                                case 1:
                                {
                                    float t = Mathf.Max(-y - 0.028f, Mathf.Abs(x) * 0.866f + y * 0.5f - 0.028f);
                                    Fill(t, col);
                                    Fill(t + 0.013f, i % 2 == 0 ? a : Sh(col, 1.4f));
                                    break;
                                }
                                case 2: Line(Len(x, y) - 0.03f, 0.011f, col); break;
                                case 3: for (int k = -1; k <= 1; k++) Fill(Box(x, y - k * 0.02f, 0.045f, 0.005f, 0.004f), col); break;
                                default:
                                {
                                    float d = Len(x, y) - 0.042f;
                                    Fill(Mathf.Max(d, y), col);
                                    Fill(Len(x, y - 0.024f) - 0.008f, col);
                                    break;
                                }
                            }
                        }
                        break;
                    case Motif.Stars:
                        o = Color.Lerp(a, b, Mathf.Pow(Fbm(u, v, 3, 11, 4), 1.6f) * 0.75f);
                        for (int i = 0; i < 70; i++)
                            Fill(Len(Wrap(u - H(i, 1, 13)), Wrap(v - H(i, 2, 13))) - 0.0012f - 0.0028f * H(i, 3, 13) * H(i, 3, 13),
                                Color.Lerp(Color.white, c, H(i, 4, 13)), 0.9f);
                        for (int i = 0; i < 7; i++)
                        {
                            float x = Wrap(u - (H(i, 5, 13) * 0.6f + (i % 3)) / 3f), y = Wrap(v - (H(i, 6, 13) * 0.6f + i / 3) / 3f),
                                r = 0.024f + 0.02f * H(i, 7, 13);
                            Soft(Len(x, y) - r * 1.8f, r * 1.8f, c, 0.35f);
                            Fill(Star(x, y, r, 0.42f, i % 2 == 0 ? 4 : 5), Color.Lerp(c, Color.white, 0.35f));
                        }
                        { // a jellyfish that took a wrong turn at the reef
                            float x = Wrap(u - 0.62f), y = Wrap(v - 0.52f);
                            float d = Mathf.Max(Ell(x, y, 0.06f, 0.05f), -y - 0.004f);
                            for (int k = -2; k <= 2; k++) if (y < 0)
                                Fill(Mathf.Max(Mathf.Abs(x - k * 0.021f - 0.006f * Mathf.Sin(y * 90f + k)) - 0.0035f, -y - 0.085f
                                    + 0.01f * Mathf.Abs(k)), Color.Lerp(b, Color.white, 0.55f), 0.85f);
                            Fill(d, Color.Lerp(b, Color.white, 0.72f));
                            Fill(Ell(x + 0.02f, y - 0.022f, 0.018f, 0.01f), Color.white, 0.8f);
                        }
                        break;
                    case Motif.Damask:
                        for (int i = 0; i < 2; i++)
                        {
                            float x = Mathf.Abs(Wrap(u * 2f - i * 0.5f)) * 0.5f, y = Wrap(v - i * 0.5f); // mirrored left-right
                            float ogee = x - 0.125f - 0.105f * Mathf.Cos(y * 6.2832f);
                            if (i == 0) Line(ogee * 0.8f, 0.008f, c, 0.85f);
                            float d = Mathf.Min(Ell(x, y - 0.03f, 0.04f, 0.11f), Ell(x, y + 0.16f, 0.018f, 0.05f));
                            Fill(d, b);
                            Fill(d + 0.012f, a);
                            Fill(Ell(x, y - 0.03f, 0.016f, 0.06f), c);
                            for (int k = 0; k < 3; k++)
                            {
                                float lx = x - 0.062f - 0.012f * k, ly = y - 0.09f + k * 0.085f;
                                Rot(ref lx, ref ly, 52f - 26f * k);
                                Fill(Ell(lx, ly, 0.052f - 0.008f * k, 0.017f), b);
                                Fill(Mathf.Max(Mathf.Abs(ly) - 0.0014f, Mathf.Abs(lx) - 0.034f), a);
                            }
                            // two little fish kiss where the leaves meet
                            Fish(-(x - 0.055f), y + 0.225f, 0.075f, c, Sh(c, 0.75f));
                        }
                        break;
                    case Motif.Map:
                        {
                            o = Color.Lerp(a, Sh(a, 0.86f), Fbm(u, v, 4, 21, 4) * 0.9f);
                            float isl(float cx, float cy, float r, float s)
                            {
                                float x = Wrap(u - cx), y = Wrap(v - cy), an = Mathf.Atan2(y, x);
                                return Len(x, y * 1.25f) - r * (1f + 0.16f * Mathf.Sin(an * 3f + s) + 0.09f * Mathf.Sin(an * 7f + s * 2f));
                            }
                            float land = Mathf.Min(isl(0.26f, 0.3f, 0.15f, 1f),
                                Mathf.Min(isl(0.76f, 0.62f, 0.17f, 4f), isl(0.2f, 0.8f, 0.09f, 2.4f)));
                            Line(land - 0.022f, 0.0035f, c, 0.5f);
                            Line(land - 0.044f, 0.003f, c, 0.3f);
                            Fill(land, Color.Lerp(a, b, 0.55f));
                            Line(land, 0.006f, c);
                            for (int i = 0; i < 26; i++) // the dashed way
                            {
                                float t = i / 26f, t2 = (i + 0.55f) / 26f;
                                Vector2 W(float q) => new Vector2(0.26f + 0.5f * q, 0.3f + 0.32f * q + 0.07f * Mathf.Sin(q * 9f));
                                var p0 = W(t);
                                var p1 = W(t2);
                                float x = Wrap(u - p0.x), y = Wrap(v - p0.y);
                                Fill(Seg(x, y, 0, 0, p1.x - p0.x, p1.y - p0.y) - 0.0035f, c);
                            }
                            {
                                float x = Wrap(u - 0.77f), y = Wrap(v - 0.63f);
                                var red = new Color(0.82f, 0.2f, 0.18f);
                                Fill(Mathf.Min(Seg(x, y, -0.03f, -0.03f, 0.03f, 0.03f), Seg(x, y, -0.03f, 0.03f, 0.03f, -0.03f)) - 0.008f,
                                    red);
                            }
                            {
                                float x = Wrap(u - 0.62f), y = Wrap(v - 0.17f);
                                Line(Len(x, y) - 0.062f, 0.004f, c);
                                Fill(Star(x, y, 0.085f, 0.24f, 4), c);
                                Rot(ref x, ref y, 45f);
                                Fill(Star(x, y, 0.05f, 0.3f, 4), Sh(c, 1.3f));
                                Fill(Len(x, y) - 0.012f, a);
                            }
                            // mountains
                            for (int i = 0; i < 3; i++)
                            {
                                float x = Wrap(u - 0.24f - i * 0.05f), y = Wrap(v - 0.84f + 0.012f * (i % 2));
                                if (i < 2) { Fill(Mathf.Max(-(y + 0.02f), Mathf.Abs(x) * 0.8f + y - 0.015f), c, 0.9f); }
                            }
                            {
                                float x = Wrap(u - 0.53f), y = Wrap(v - 0.88f);
                                for (int k = 0; k < 3; k++)
                                {
                                    float h = Mathf.Abs(Len(x + 0.03f - k * 0.035f, y) - 0.014f) - 0.0035f;
                                    if (y > -0.002f) Fill(h, b);
                                }
                                Fill(Len(x - 0.066f, y - 0.022f) - 0.012f, b);
                            } // a sea serpent, to scale
                            break;
                        }
                    // ------------------------------------------------------------ floors
                    case Motif.Planks:
                    case Motif.RoughPlanks:
                        {
                            bool rough = m == Motif.RoughPlanks;
                            int N = rough ? 5 : 8;
                            int row = Mathf.FloorToInt(v * N);
                            float fy = v * N - row;
                            float sh = H(row, 1, 2), x = Frac(u + sh);
                            int nb = 2;
                            int seg = Mathf.FloorToInt(x * nb);
                            float fx = x * nb - seg;
                            float h = H(row, seg, 4);
                            var col = Color.Lerp(a, b, h * 0.75f);
                            float grain = Noise(u * 4f + sh * 8f, v * N * 9f, 4, N * 9, 6) * 0.6f
                                + Noise(u * 11f, v * N * 22f, 11, N * 22, 7) * 0.4f;
                            o = Color.Lerp(col, Sh(col, 0.84f), Mathf.Clamp01(grain * 1.3f - 0.35f));
                            if (H(row, seg, 9) < (rough ? 0.75f : 0.3f))
                            {
                                float kx = (fx - 0.2f - 0.6f * H(row, seg, 10)) / nb, ky = (fy - 0.5f) / N;
                                float d = Ell(kx, ky, 0.02f, 0.009f);
                                Fill(d, Sh(col, 0.7f));
                                Line(d - 0.007f, 0.003f, Sh(col, 0.8f), 0.8f);
                            }
                            float e = Mathf.Min(Mathf.Min(fy, 1f - fy) / N, Mathf.Min(fx, 1f - fx) / nb);
                            Fill(e - (rough ? 0.004f : 0.0022f), Sh(c, 0.9f));
                            if (rough) for (int s = -1; s <= 1; s += 2)
                                for (int k = 0; k < 2; k++)
                                    Fill(Len((fx - (k == 0 ? 0.03f : 0.97f)) / nb, (fy - 0.5f - s * 0.28f) / N) - 0.0045f,
                                        new Color(0.3f, 0.3f, 0.34f));
                            break;
                        }
                    case Motif.Herringbone:
                        {
                            // blocks 1 x 4 on a 45 degree grid: tile = 4 x 4 units rotated back into a square repeat
                            const int U = 8;
                            float x = u * U, y = v * U;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            const int L = 4;
                            int k = Mod(ix - iy, 2 * L);
                            float lx, ly;
                            int id;
                            // lying: runs along x
                            if (k < L)
                            {
                                lx = x - ix + k;
                                ly = y - iy;
                                id = Mod(ix - k, U) * 31 + Mod(iy, U);
                            }
                            else
                            {
                                int kk = Mod(iy - ix, 2 * L) - 1;
                                kk = Mod(kk, 2 * L);
                                lx = y - iy + kk;
                                ly = x - ix;
                                id = 500 + Mod(iy - kk, U) * 31 + Mod(ix, U);
                                if (kk >= L) { lx = y - iy; }
                            }
                            float h = H(id, 3, 5);
                            var col = Color.Lerp(a, b, h * 0.8f);
                            float gr = Noise(lx * 2f + id, ly * 9f, 512, 512, 8);
                            o = Color.Lerp(col, Sh(col, 0.86f), gr * 0.8f);
                            float e = Mathf.Min(Mathf.Min(ly, 1f - ly), Mathf.Min(lx, L - lx)) / U;
                            Fill(e - 0.003f, c);
                            break;
                        }
                    case Motif.PoolTiles:
                        {
                            const int N = 10;
                            float x = u * N, y = v * N;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            float h = H(Mod(ix, N), Mod(iy, N), 4);
                            var col = h < 0.33f ? a : h < 0.72f ? b : Color.Lerp(a, b, 0.5f);
                            o = c;
                            float d = Box(x - ix - 0.5f, y - iy - 0.5f, 0.45f, 0.45f, 0.08f) / N;
                            Fill(d, col);
                            Soft(d, 0.02f, Sh(col, 1.12f), 0.7f);
                            // light ripples
                            float w = Mathf.Sin(u * 12.566f + 1.6f * Mathf.Sin(v * 12.566f))
                                + Mathf.Sin(v * 18.85f + 1.4f * Mathf.Sin(u * 6.2832f + 1f));
                            Fill((Mathf.Abs(w) - 0.13f) * 0.03f, Color.white, 0.32f);
                            break;
                        }
                    case Motif.Checker:
                        {
                            const int N = 4;
                            float x = u * N, y = v * N;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            var col = ((ix + iy) & 1) == 0 ? a : b;
                            o = c;
                            float d = Box(x - ix - 0.5f, y - iy - 0.5f, 0.493f, 0.493f, 0.01f) / N;
                            Fill(d, col);
                            float mar = Fbm(u, v, 6, 3, 4);
                            Fill((Mathf.Abs(mar - 0.5f) - 0.012f) * 0.12f, Color.Lerp(col, Color.gray, 0.45f), 0.55f);
                            break;
                        }
                    case Motif.Terrazzo:
                        o = Color.Lerp(a, Sh(a, 0.95f), Fbm(u, v, 12, 2));
                        for (int i = 0; i < 2; i++)
                        {
                            int N = i == 0 ? 9 : 17;
                            float x = u * N, y = v * N;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            for (int gx = -1; gx <= 1; gx++) for (int gy = -1; gy <= 1; gy++)
                            {
                                int cx = Mod(ix + gx, N), cy = Mod(iy + gy, N);
                                float h = H(cx, cy, 30 + i);
                                if (h < 0.25f) continue;
                                float px0 = x - ix - gx - 0.2f - 0.6f * H(cx, cy, 31 + i),
                                    py0 = y - iy - gy - 0.2f - 0.6f * H(cx, cy, 33 + i);
                                Rot(ref px0, ref py0, h * 700f);
                                float r = 0.17f + 0.2f * H(cx, cy, 35 + i);
                                float d = Mathf.Max(Mathf.Max(Mathf.Abs(px0) - r, Mathf.Abs(py0) - r * 0.7f),
                                    Mathf.Abs(px0 * 0.7f + py0 * 0.7f) - r * 0.85f) / N;
                                int k = (int)(h * 97f) % 5;
                                Fill(d, k == 0 ? b
                                    : k == 1 ? c
                                    : k == 2 ? Color.Lerp(b, c, 0.5f)
                                    : k == 3 ? new Color(0.36f, 0.4f, 0.46f)
                                    : new Color(0.98f, 0.8f, 0.45f));
                            }
                        }
                        break;
                    case Motif.Sand:
                        {
                            float n = Fbm(u, v, 4, 6), w = Mathf.Sin((v * 11f + 0.55f * Mathf.Sin(u * 12.566f) + n * 1.2f) * 6.2832f);
                            o = Color.Lerp(a, b, Mathf.Clamp01(0.42f + 0.34f * w));
                            o = Color.Lerp(o, Sh(b, 0.9f), H((int)(u * 480), (int)(v * 480), 2) > 0.93f ? 0.35f : 0f);
                            for (int i = 0; i < 5; i++)
                            {
                                float x = Wrap(u - H(i, 1, 17)), y = Wrap(v - H(i, 2, 17));
                                Rot(ref x, ref y, H(i, 3, 17) * 360f);
                                if (i < 2)
                                {
                                    Fill(Star(x + 0.006f, y + 0.006f, 0.045f, 0.45f, 5), Sh(b, 0.75f), 0.6f);
                                    Fill(Star(x, y, 0.045f, 0.45f, 5) - 0.003f, c);
                                    for (int k = 0; k < 5; k++)
                                    {
                                        float t = k * 1.2566f;
                                        Fill(Len(x - Mathf.Sin(t) * 0.02f, y - Mathf.Cos(t) * 0.02f) - 0.0028f, Sh(c, 1.4f));
                                    }
                                }
                                else
                                {
                                    float d = Mathf.Max(Len(x, y) - 0.026f, -y - 0.016f);
                                    Fill(d, Color.white);
                                    for (int k = -2; k <= 2; k++)
                                        Fill(Mathf.Max(Mathf.Abs(x - (y + 0.02f) * k * 0.32f) - 0.0012f, d + 0.002f), Sh(c, 0.95f), 0.7f);
                                }
                            }
                            break;
                        }
                    case Motif.Hexagons:
                        {
                            const int NX = 6, NY = 6; // rows of flat-topped cells, squeezed a hair so they repeat
                            float x = u * NX, y = v * NY, best = 9f, second = 9f;
                            int bx = 0, by = 0;
                            for (int r = Mathf.FloorToInt(y) - 1; r <= Mathf.FloorToInt(y) + 1; r++)
                                for (int q = Mathf.FloorToInt(x) - 1; q <= Mathf.FloorToInt(x) + 1; q++)
                                {
                                float cx = q + 0.5f + (Mod(r, 2)) * 0.5f, cy = r + 0.5f, dd = Len(x - cx, (y - cy) * 0.93f);
                                if (dd < best)
                                {
                                    second = best;
                                    best = dd;
                                    bx = q;
                                    by = r;
                                }
                                else if (dd < second) second = dd;
                            }
                            float e = (second - best) * 0.5f / NX, h = H(Mod(bx, NX), Mod(by, NY), 12);
                            o = c;
                            var col = h < 0.18f ? b : h < 0.36f ? Color.Lerp(a, b, 0.5f) : Color.Lerp(a, Sh(a, 0.94f), h);
                            Fill(0.0045f - e, col);
                            Soft(0.0045f - e, 0.03f, Sh(col, 1.08f), 0.5f);
                            break;
                        }
                    case Motif.Carpet:
                        {
                            float n = H((int)(u * 340), (int)(v * 340), 3);
                            o = Color.Lerp(a, Sh(a, 0.88f), n * 0.7f);
                            for (int i = 0; i < 8; i++)
                            {
                                float x = Wrap(u - (i % 2 + (i / 2 % 2) * 0.5f + 0.25f) / 2f), y = Wrap(v - (i / 2 + 0.5f) / 4f);
                                float w1 = Len(x, y + 0.05f);
                                for (int k = 0; k < 3; k++) if (y > -0.05f)
                                    Line(w1 - 0.045f - k * 0.035f, 0.013f, k == 1 ? c : b, 0.85f - 0.12f * n);
                            }
                            break;
                        }
                    case Motif.Koi:
                        {
                            float w = Fbm(u, v, 4, 2);
                            o = Color.Lerp(a, b, w * 0.8f);
                            float rp = Mathf.Sin(u * 12.566f + 2f * Mathf.Sin(v * 6.2832f))
                                + Mathf.Sin(v * 12.566f + 1.7f * Mathf.Sin(u * 12.566f));
                            Fill((Mathf.Abs(rp) - 0.09f) * 0.03f, Color.white, 0.22f);
                            for (int i = 0; i < 4; i++) // lily pads
                            {
                                float x = Wrap(u - H(i, 1, 41)), y = Wrap(v - H(i, 2, 41)), r = 0.05f + 0.025f * H(i, 4, 41);
                                Rot(ref x, ref y, H(i, 3, 41) * 360f);
                                float d = Mathf.Max(Len(x, y) - r, -(Mathf.Abs(y) - (x - 0.004f) * 0.5f) * 0.9f);
                                Fill(d - 0.004f, Sh(a, 0.7f), 0.4f);
                                var g = new Color(0.33f, 0.66f, 0.38f);
                                Fill(d, g);
                                Line(Mathf.Max(d + 0.012f, d + 0.012f), 0.003f, Sh(g, 1.25f), 0.6f);
                            }
                            for (int i = 0; i < 4; i++)
                            {
                                float x = Wrap(u - (i % 2 + 0.3f + 0.4f * H(i, 1, 40)) / 2f),
                                    y = Wrap(v - (i / 2 + 0.3f + 0.4f * H(i, 2, 40)) / 2f);
                                Rot(ref x, ref y, i * 97f + 30f);
                                float bend = 0.035f * Mathf.Sin(x * 16f);
                                y -= bend;
                                float hw = 0.03f * Mathf.Sqrt(Mathf.Clamp01(1f - (x - 0.01f) * (x - 0.01f) / 0.0115f));
                                float d = Mathf.Abs(y) - hw;
                                if (Mathf.Abs(x - 0.01f) > 0.107f) d = 0.02f;
                                for (int s = -1; s <= 1; s += 2)
                                {
                                    float fx = x - 0.045f, fy = y - s * 0.032f;
                                    Rot(ref fx, ref fy, s * -35f);
                                    Fill(Ell(fx, fy, 0.026f, 0.011f), Sh(c, 1.5f), 0.9f);
                                    float tx = x + 0.115f, ty = y - s * 0.014f;
                                    Rot(ref tx, ref ty, s * -24f);
                                    Fill(Ell(tx, ty, 0.03f, 0.011f), Sh(c, 1.5f), 0.9f);
                                }
                                Fill(d, i == 1 ? new Color(0.98f, 0.95f, 0.9f) : i == 2 ? new Color(1f, 0.8f, 0.3f) : c);
                                if (i != 2)
                                {
                                    var pt = i == 1 ? c : new Color(0.98f, 0.95f, 0.9f);
                                    Fill(Mathf.Max(d + 0.002f, Ell(x - 0.05f, y, 0.024f, 0.02f)), pt);
                                    Fill(Mathf.Max(d + 0.002f, Ell(x + 0.03f, y - 0.006f, 0.022f, 0.02f)), pt);
                                }
                                for (int s = -1; s <= 1; s += 2)
                                    Fill(Len(x - 0.09f, y - s * 0.012f) - 0.0042f, new Color(0.12f, 0.14f, 0.2f));
                            }
                            break;
                        }
                    case Motif.Coins:
                        o = Sh(b, 0.72f);
                        for (int k = 0; k < 90; k++)
                        {
                            float r = 0.05f + 0.022f * H(k, 1, 51), x = Wrap(u - H(k, 2, 51)), y = Wrap(v - H(k, 3, 51));
                            float d = Len(x, y) - r;
                            if (d > 0.02f) continue;
                            float t = H(k, 4, 51);
                            bool silver = t > 0.88f, gem = t > 0.8f && t <= 0.84f;
                            var col = silver ? new Color(0.83f, 0.87f, 0.92f) : Color.Lerp(a, b, t * 0.7f);
                            if (gem)
                            {
                                d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) * 0.7f + (Mathf.Abs(x) + Mathf.Abs(y)) * 0.35f - r * 0.62f;
                                col = t > 0.82f ? new Color(0.9f, 0.25f, 0.35f) : new Color(0.25f, 0.75f, 0.6f);
                                Fill(d - 0.005f, Sh(b, 0.5f), 0.7f);
                                Fill(d, col);
                                Fill(d + 0.014f, Sh(col, 1.3f));
                                continue;
                            }
                            Fill(d - 0.006f, Sh(b, 0.5f), 0.6f);
                            Fill(d, col);
                            Line(d + 0.011f, 0.004f, Sh(col, 0.78f));
                            Rot(ref x, ref y, t * 360f);
                            if (k % 3 == 0) Fish(x, y, r * 1.15f, Sh(col, 0.76f), Sh(col, 0.68f));
                            else Fill(Star(x, y, r * 0.5f, 0.45f, 5), Sh(col, 0.78f));
                            Soft(Ell(x + r * 0.35f, y - r * 0.4f, r * 0.4f, r * 0.2f), 0.012f, Color.white, 0.5f);
                        }
                        break;
                    // ------------------------------------------------------------ the back room
                    case Motif.Brick:
                    case Motif.Subway:
                        {
                            bool sub = m == Motif.Subway;
                            int NY = sub ? 12 : 14, NX = sub ? 5 : 5;
                            float y = v * NY;
                            int iy = Mathf.FloorToInt(y);
                            float x = u * NX + (iy & 1) * 0.5f;
                            int ix = Mathf.FloorToInt(x);
                            float h = H(Mod(ix, NX), Mod(iy, NY), 14);
                            o = c;
                            float d = Box((x - ix - 0.5f) / NX, (y - iy - 0.5f) / NY, 0.5f / NX - (sub ? 0.0035f : 0.006f),
                                0.5f / NY - (sub ? 0.0035f : 0.006f), 0.005f);
                            if (sub)
                            {
                                var col = h > 0.93f ? b : Color.Lerp(a, Sh(a, 0.95f), h);
                                Fill(d, Sh(col, 0.88f));
                                Fill(d + 0.0055f, col);
                                Fill(Mathf.Max(d + 0.009f, Mathf.Abs((y - iy - 0.74f) / NY) - 0.0022f), Color.white, 0.8f);
                            }
                            else
                            {
                                var col = h > 0.88f ? Sh(b, 0.85f) : Color.Lerp(a, b, h * 0.9f);
                                float n = Fbm(u, v, 24, 15);
                                d += (n - 0.5f) * 0.006f;
                                Fill(d, Color.Lerp(col, Sh(col, 0.85f), n));
                                Soft(d, 0.03f, Sh(col, 1.08f), 0.25f);
                            }
                            break;
                        }
                    case Motif.Pegboard:
                        {
                            const int N = 12;
                            float n = Fbm(u, v, 9, 3);
                            o = Color.Lerp(a, b, n * 0.6f);
                            float d = Len(Wrap(u * N - 0.5f), Wrap(v * N - 0.5f)) / N;
                            Fill(Len(Wrap(u * N - 0.5f), Wrap(v * N - 0.5f - 0.05f)) / N - 0.0145f, Sh(a, 1.25f), 0.8f);
                            Fill(d - 0.0125f, c);
                            float e = Mathf.Min(Mathf.Abs(Wrap(u)), 1f);
                            Line(e, 0.007f, Sh(b, 0.75f));
                            break;
                        }
                    case Motif.Osb:
                        o = Color.Lerp(a, b, 0.5f);
                        for (int layer = 0; layer < 4; layer++)
                        {
                            int N = 8 + layer;
                            float x = u * N, y = v * N;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            for (int gx = -1; gx <= 1; gx++) for (int gy = -1; gy <= 1; gy++)
                            {
                                int cx = Mod(ix + gx, N), cy = Mod(iy + gy, N);
                                float qx = x - ix - gx - H(cx, cy, 60 + layer), qy = y - iy - gy - H(cx, cy, 64 + layer),
                                    h = H(cx, cy, 68 + layer);
                                Rot(ref qx, ref qy, h * 180f);
                                float d = Box(qx, qy, 0.55f + 0.25f * h, 0.16f + 0.08f * H(cx, cy, 72), 0.03f) / N;
                                var col = Color.Lerp(a, b, H(cx, cy, 76 + layer));
                                if (h > 0.9f) col = Sh(c, 1f);
                                Fill(d - 0.0018f, Sh(b, 0.78f), 0.6f);
                                Fill(d, col);
                                Line(Mathf.Max(d + 0.004f, Mathf.Abs(qy / N - 0.004f)), 0.0016f, Sh(col, 0.85f), 0.6f);
                            }
                        }
                        break;
                    case Motif.Corrugated:
                        {
                            const int N = 10;
                            float s = Mathf.Sin(u * N * 6.2832f);
                            o = Color.Lerp(Sh(a, 0.72f), Sh(a, 1.16f), 0.5f + 0.5f * s);
                            o = Color.Lerp(o, b, Mathf.Clamp01(Fbm(u, v, 5, 9, 4) * 2.4f - 1.45f) * 0.8f);
                            Line(Wrap(v - 0.02f), 0.006f, Sh(a, 0.6f));
                            for (int k = 0; k < 5; k++)
                            {
                                float x = Wrap(u - (k + 0.125f) / 5f), y = Wrap(v - 0.055f);
                                Fill(Len(x, y) - 0.0095f, Sh(a, 0.62f));
                                Fill(Len(x + 0.001f, y - 0.0015f) - 0.0065f, Sh(a, 1.25f));
                            }
                            break;
                        }
                    case Motif.Blueprint:
                        {
                            Line(Wrap(u * 16f) / 16f, 0.0018f, c, 0.22f);
                            Line(Wrap(v * 16f) / 16f, 0.0018f, c, 0.22f);
                            Line(Wrap(u * 4f) / 4f, 0.003f, c, 0.3f);
                            Line(Wrap(v * 4f) / 4f, 0.003f, c, 0.3f);
                            // a tank with measurements
                            const float L = 0.0052f;
                            float x = Wrap(u - 0.27f), y = Wrap(v - 0.7f);
                            Line(Box(x, y, 0.15f, 0.09f), L, c);
                            Line(Mathf.Max(Mathf.Abs(y - 0.05f - 0.004f * Mathf.Sin(x * 80f)), Mathf.Abs(x) - 0.148f), L * 0.8f, c);
                            Line(Mathf.Max(Mathf.Abs(y + 0.115f), Mathf.Abs(x) - 0.15f), L * 0.7f, b);
                            Fill(Mathf.Max(Mathf.Abs(Mathf.Abs(x) - 0.15f) - 0.002f, Mathf.Abs(y + 0.115f) - 0.014f), b);
                            Fish(x + 0.02f, y + 0.02f, 0.11f, a, c);
                            // a gear
                            x = Wrap(u - 0.75f);
                            y = Wrap(v - 0.72f);
                            Line(Mathf.Min(Star(x, y, 0.1f, 0.8f, 9), Len(x, y) - 0.078f), L, c);
                            Line(Len(x, y) - 0.03f, L, c);
                            Line(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y) - 0.12f), 0.0025f, b);
                            Line(Mathf.Max(Mathf.Abs(y), Mathf.Abs(x) - 0.12f), 0.0025f, b);
                            // the famous shark-proof bucket
                            x = Wrap(u - 0.24f);
                            y = Wrap(v - 0.24f);
                            float side = Mathf.Abs(x) - 0.06f - (y + 0.07f) * 0.22f;
                            Line(Mathf.Max(side, Mathf.Abs(y) - 0.075f), L, c);
                            {
                                float r = Len(x, y - 0.075f) - 0.085f;
                                if (y > 0.075f) Line(r, L * 0.8f, c);
                            }
                            // a pump that hums
                            x = Wrap(u - 0.72f);
                            y = Wrap(v - 0.25f);
                            Line(Box(x, y, 0.045f, 0.075f, 0.045f), L, c);
                            Line(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y - 0.1f) - 0.028f), L, c);
                            for (int s = -1; s <= 1; s += 2)
                                Line(Mathf.Max(Mathf.Abs(Len(x, y + 0.01f) - 0.09f), 0.02f - s * x), L * 0.8f, b);
                            break;
                        }
                    case Motif.Hull:
                        {
                            const int N = 5;
                            float y = v * N;
                            int iy = Mathf.FloorToInt(y);
                            float fy = y - iy, x = Frac(u + (iy & 1) * 0.25f);
                            float hx = Mathf.Min(x, Mathf.Abs(x - 0.5f));
                            hx = Mathf.Min(hx, 1f - x);
                            float n = Fbm(u, v, 7, 5, 4);
                            o = Color.Lerp(a, b, H(iy, x < 0.5f ? 0 : 1, 6) * 0.5f + 0.2f * n);
                            float e = Mathf.Min(Mathf.Min(fy, 1f - fy) / N, hx);
                            Soft(-(0.02f - e), 0.02f, o, 0f);
                            Fill(e - 0.004f, Sh(a, 0.55f));
                            Line(Mathf.Min(fy / N, 1f) - 0.0075f, 0.004f, Sh(a, 1.25f), 0.7f);
                            float rx = Wrap(u * 16f - 0.5f) / 16f, ry = (Mathf.Min(fy, 1f - fy)) / N - 0.024f;
                            Fill(Len(rx + 0.0015f, ry + 0.0015f) - 0.0088f, Sh(a, 0.55f), 0.8f);
                            Fill(Len(rx, ry) - 0.0075f, Sh(a, 1.2f));
                            o = Color.Lerp(o, c, Mathf.Clamp01(n * 2.6f - 1.65f) * 0.75f);
                            break;
                        }
                    case Motif.CheckerPlate:
                        {
                            const int N = 8;
                            float n = Fbm(u, v, 5, 8);
                            o = Color.Lerp(a, Sh(a, 0.92f), n);
                            float x = u * N, y = v * N;
                            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                            float qx = x - ix - 0.5f, qy = y - iy - 0.5f;
                            Rot(ref qx, ref qy, ((ix + iy) & 1) == 0 ? 45f : -45f);
                            float d = Ell(qx, qy, 0.4f, 0.105f) / N;
                            Fill(Ell(qx + 0.03f, qy + 0.04f, 0.42f, 0.115f) / N, Sh(a, 0.66f), 0.8f);
                            Fill(d, b);
                            Soft(d, 0.008f, Sh(b, 1.35f), 0.8f);
                            break;
                        }
                    case Motif.Epoxy:
                        o = Color.Lerp(a, b, Mathf.SmoothStep(0.25f, 0.75f, Fbm(u, v, 3, 9, 4)));
                        {
                            float n = Fbm(u + 0.13f, v, 4, 19, 4);
                            Fill((Mathf.Abs(n - 0.5f) - 0.015f) * 0.2f, Sh(b, 1.35f), 0.4f);
                        }
                        for (int i = 0; i < 130; i++)
                            Fill(Len(Wrap(u - H(i, 1, 83)), Wrap(v - H(i, 2, 83))) - 0.0018f - 0.003f * H(i, 3, 83),
                                i % 3 == 0 ? Color.white
                                    : c, 0.8f);
                        break;
                    case Motif.Studs:
                        {
                            const int N = 12;
                            float x = Wrap(u * N - 0.5f) / N, y = Wrap(v * N - 0.5f) / N;
                            o = Color.Lerp(a, Sh(a, 0.92f), Fbm(u, v, 8, 1));
                            Fill(Len(x + 0.002f, y + 0.0035f) - 0.0285f, Sh(a, 0.62f));
                            float d = Len(x, y) - 0.0265f;
                            Fill(d, b);
                            Soft(Len(x + 0.006f, y - 0.007f) - 0.014f, 0.012f, Sh(b, 1.3f), 0.6f);
                            if (Mathf.Min(Mathf.Abs(Wrap(u * 2f)), Mathf.Abs(Wrap(v * 2f))) / 2f < 0.004f) o = Sh(a, 0.6f);
                            break;
                        }
                    case Motif.AntiSlip:
                        {
                            float g = H((int)(u * 420), (int)(v * 420), 5);
                            o = Color.Lerp(a, b, g * 0.55f + 0.25f * Fbm(u, v, 6, 3));
                            if (g > 0.965f) o = Color.Lerp(o, Color.white, 0.55f);
                            float w = Mathf.Min(Mathf.Abs(Wrap(u)), Mathf.Abs(Wrap(v)));
                            if (w < 0.03f)
                            {
                                float s = Wrap((u + v) * 9f);
                                o = s > 0 ? c : new Color(0.17f, 0.18f, 0.2f);
                                o = Color.Lerp(o, a, g * 0.35f);
                            }
                            break;
                        }
                    case Motif.Grating:
                        {
                            const int N = 12;
                            o = Sh(a, 0.34f);
                            { float n = Fbm(u, v, 5, 4); o = Color.Lerp(o, c, Mathf.Clamp01(n * 2f - 0.8f) * 0.5f); }
                            float x = Wrap(u * N) / N, y = Wrap(v * 4f) / 4f;
                            Fill(Mathf.Abs(y) - 0.0095f, Sh(a, 0.8f));
                            Fill(Mathf.Abs(x) - 0.0135f, a);
                            Fill(Mathf.Abs(x + 0.006f) - 0.004f, b);
                            if (H((int)(u * N + 0.5f) % N, 2, 9) > 0.93f && Mathf.Abs(Wrap(v - 0.6f)) < 0.05f)
                                Fish(Wrap(v - 0.6f), x * 0.8f - 0.03f, 0.05f, c, Sh(c, 0.7f));
                            break;
                        }
                    case Motif.Paint:
                        o = Color.Lerp(a, Sh(a, 0.9f), Fbm(u, v, 6, 4));
                        for (int i = 0; i < 16; i++)
                        {
                            float x = Wrap(u - H(i, 1, 91)), y = Wrap(v - H(i, 2, 91)), an = Mathf.Atan2(y, x),
                                r = 0.02f + 0.055f * H(i, 3, 91) * H(i, 4, 91) * 1.6f, l = Len(x, y);
                            float d = l - r * (1f + 0.22f * Mathf.Sin(an * (4 + i % 3) + i) + 0.14f * Mathf.Sin(an * 9f + i * 2f));
                            Color col = i % 5 == 0 ? b
                                : i % 5 == 1 ? c
                                : i % 5 == 2 ? new Color(0.98f, 0.82f, 0.25f)
                                : i % 5 == 3 ? new Color(0.35f, 0.78f, 0.5f)
                                : new Color(0.62f, 0.42f, 0.86f);
                            Fill(d, col);
                            Fill(Ell(x + r * 0.35f, y - r * 0.35f, r * 0.25f, r * 0.14f), Color.white, 0.5f);
                            for (int k = 0; k < 5; k++)
                            {
                                float t = k * 1.2566f + i;
                                Fill(Len(x - Mathf.Cos(t) * r * 1.7f, y - Mathf.Sin(t) * r * 1.6f) - r * (0.08f + 0.12f * H(i, k, 95)),
                                    col);
                            }
                        }
                        break;
                }
                o.a = 1f;
                return o;
            }
        }
    }
}

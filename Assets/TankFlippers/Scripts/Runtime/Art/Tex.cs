using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Procedural textures (particles, UI, surfaces).</summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        static Texture2D New(int w, int h, string name, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip) { name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            return t;
        }

        public static float Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float ValueNoise(float x, float y, int seed = 0)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float x, float y, int seed = 0, int oct = 4)
        {
            float v = 0, a = 0.5f;
            for (int i = 0; i < oct; i++) { v += a * ValueNoise(x, y, seed + i * 17); x *= 2.03f; y *= 2.03f; a *= 0.5f; }
            return v;
        }

        // ------------------------------------------------------------ particles
        public static Texture2D SoftCircle
        {
            get
            {
                if (cache.TryGetValue("soft", out var t)) return t;
                t = New(64, 64, "soft", true, TextureWrapMode.Clamp);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
                        float a = Mathf.Clamp01(1 - d); a = a * a;
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                t.Apply();
                cache["soft"] = t;
                return t;
            }
        }

        static Texture2D Shape(string key, int w, int h, System.Func<float, float, Color> f, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            if (cache.TryGetValue(key, out var t)) return t;
            t = New(w, h, key, true, wrap);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f));
            t.Apply(); cache[key] = t; return t;
        }

        /// <summary>A soap sud: nearly solid white with a blue-ish belly, a crisp rim and a highlight.</summary>
        public static Texture2D Sud => Shape("sud", 64, 64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y), shade = Mathf.Clamp01((x * 0.5f - y * 0.85f) * 0.9f + d * 0.25f);
            var c = Color.Lerp(new Color(1f, 1f, 1f), new Color(0.72f, 0.88f, 0.96f), shade);
            if (d > 0.8f) c = Color.Lerp(c, new Color(0.55f, 0.76f, 0.88f), Mathf.Clamp01((d - 0.8f) * 9f));
            if ((new Vector2(x, y) - new Vector2(-0.32f, 0.36f)).magnitude < 0.17f) c = Color.white;
            c.a = Mathf.Clamp01((0.97f - d) * 16f) * (d > 0.8f ? 0.95f : 0.82f); return c;
        });

        /// <summary>A thin ring (ripples on water).</summary>
        public static Texture2D Ring => Shape("ring", 128, 128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) * 13f), Mathf.Clamp01(1f - Mathf.Abs(d - 0.6f) * 16f) * 0.45f));
        });

        /// <summary>A pastel rainbow, one half arc.</summary>
        public static Texture2D Rainbow => Shape("rainbow", 128, 128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + (y + 0.6f) * (y + 0.6f)) / 1.35f, u = Mathf.InverseLerp(0.62f, 0.94f, d);
            var c = Color.HSVToRGB(Mathf.Lerp(0.78f, 0f, u), 0.55f, 1f);
            c.a = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f) * Mathf.Clamp01((y + 0.75f) * 1.4f) * (d > 0.62f && d < 0.94f ? 1f : 0f); return c;
        });

        /// <summary>A strip of running water, along x: solid in the middle, frayed and streaky at the edges. Tiles in x.</summary>
        public static Texture2D Stream => Shape("stream", 128, 32, (x, y) =>
        {
            float a = (x + 1f) * Mathf.PI, wob = 0.72f + 0.12f * Mathf.Sin(a * 3f) + 0.09f * Mathf.Sin(a * 5f + 1.7f + Mathf.Sign(y) * 0.8f) + 0.05f * Mathf.Sin(a * 11f + 0.4f);
            float edge = Mathf.Clamp01((wob - Mathf.Abs(y)) * 7f), streak = 0.72f + 0.28f * Mathf.Sin(a * 4f + y * 6f + Mathf.Sin(a * 2f) * 2f);
            return new Color(1f, 1f, 1f, edge * streak);
        }, TextureWrapMode.Repeat);

        public static Texture2D Vignette
        {
            get
            {
                if (cache.TryGetValue("vignette", out var c)) return c;
                int n = 128;
                var t = New(n, n, "vignette", false, TextureWrapMode.Clamp);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                        float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                        float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - 0.55f) / 0.6f));
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                t.Apply();
                cache["vignette"] = t;
                return t;
            }
        }

        public static Texture2D HardCircle
        {
            get
            {
                if (cache.TryGetValue("hard", out var t)) return t;
                t = New(64, 64, "hard", true, TextureWrapMode.Clamp);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
                        float a = Mathf.Clamp01((1 - d) * 12f);
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                t.Apply();
                cache["hard"] = t;
                return t;
            }
        }

        public static Texture2D Bubble
        {
            get
            {
                if (cache.TryGetValue("bubble", out var t)) return t;
                t = New(64, 64, "bubble", true, TextureWrapMode.Clamp);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / 32f - Vector2.one;
                        float d = p.magnitude;
                        float ring = Mathf.Clamp01(1 - Mathf.Abs(d - 0.82f) * 9f);
                        float fill = d < 0.9f ? 0.18f : 0f;
                        float hl = Mathf.Clamp01(1 - Vector2.Distance(p, new Vector2(-0.35f, 0.35f)) * 5f);
                        float a = Mathf.Clamp01(Mathf.Max(ring, fill) + hl) * Mathf.Clamp01((1 - d) * 20f);
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                t.Apply();
                cache["bubble"] = t;
                return t;
            }
        }

        public static Texture2D Sparkle
        {
            get
            {
                if (cache.TryGetValue("sparkle", out var t)) return t;
                t = New(64, 64, "sparkle", true, TextureWrapMode.Clamp);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / 32f - Vector2.one;
                        float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
                        float star = Mathf.Clamp01(1 - (Mathf.Pow(ax, 0.5f) + Mathf.Pow(ay, 0.5f)) * 1.1f);
                        star = Mathf.Clamp01(star * 3f);
                        float core = Mathf.Clamp01(1 - p.magnitude * 3f);
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(star + core)));
                    }
                t.Apply();
                cache["sparkle"] = t;
                return t;
            }
        }

        public static Texture2D Splat
        {
            get
            {
                if (cache.TryGetValue("splat", out var t)) return t;
                t = New(64, 64, "splat", true, TextureWrapMode.Clamp);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / 32f - Vector2.one;
                        float ang = Mathf.Atan2(p.y, p.x);
                        float r = 0.55f + 0.2f * Mathf.Sin(ang * 5f) + 0.1f * Mathf.Sin(ang * 11f + 1f);
                        float a = Mathf.Clamp01((r - p.magnitude) * 14f);
                        t.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                t.Apply();
                cache["splat"] = t;
                return t;
            }
        }

        // ------------------------------------------------------------ UI sprites
        /// <summary>Rounded rectangle sprite with 9-slice borders.</summary>
        public static Sprite RoundRect(int radius = 24, int border = 0)
        {
            string key = "rr" + radius + "_" + border;
            if (spriteCache.TryGetValue(key, out var s)) return s;
            // (painted at twice the size, so corners stay crisp at 1440p and 4K)
            int size = (radius * 2 + 4) * 2, rad = radius * 2, bor = border * 2;
            var t = New(size, size, key, false, TextureWrapMode.Clamp);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, rad, size - rad);
                    float cy = Mathf.Clamp(y + 0.5f, rad, size - rad);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(rad - d + 0.5f);
                    if (bor > 0) a *= Mathf.Clamp01(d - (rad - bor) + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200, 0, SpriteMeshType.FullRect, Vector4.one * (rad + 2));
            spriteCache[key] = s;
            return s;
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (spriteCache.TryGetValue("circle", out var s)) return s;
                var t = HardCircle;
                s = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100);
                spriteCache["circle"] = s;
                return s;
            }
        }

        public static Sprite FromTex(Texture2D t)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100);
        }

        /// <summary>Diagonal stripe pattern for UI accents.</summary>
        public static Sprite Stripes
        {
            get
            {
                if (spriteCache.TryGetValue("stripes", out var s)) return s;
                var t = New(32, 32, "stripes", false, TextureWrapMode.Repeat);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        float v = ((x + y) % 16) < 8 ? 1f : 0f;
                        t.SetPixel(x, y, new Color(1, 1, 1, v));
                    }
                t.Apply();
                s = Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                spriteCache["stripes"] = s;
                return s;
            }
        }

        public static Sprite Gradient(Color top, Color bottom)
        {
            string key = "grad" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            if (spriteCache.TryGetValue(key, out var s)) return s;
            var t = New(4, 64, key, false, TextureWrapMode.Clamp);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, Color.Lerp(bottom, top, y / 63f));
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100);
            spriteCache[key] = s;
            return s;
        }

        /// <summary>Left-to-right gradient with a smooth (smoothstep) falloff, e.g. a menu side shade.</summary>
        public static Sprite GradientH(Color left, Color right)
        {
            string key = "gradH" + ColorUtility.ToHtmlStringRGBA(left) + ColorUtility.ToHtmlStringRGBA(right);
            if (spriteCache.TryGetValue(key, out var s)) return s;
            var t = New(128, 4, key, false, TextureWrapMode.Clamp);
            for (int x = 0; x < 128; x++)
                for (int y = 0; y < 4; y++) t.SetPixel(x, y, Color.Lerp(left, right, Mathf.SmoothStep(0, 1, x / 127f)));
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, 128, 4), new Vector2(0.5f, 0.5f), 100);
            spriteCache[key] = s;
            return s;
        }

        // ------------------------------------------------------------ surfaces
        public static Texture2D Planks(Color baseC, Color dark, int seed = 1)
        {
            string key = "planks" + ColorUtility.ToHtmlStringRGB(baseC) + seed;
            if (cache.TryGetValue(key, out var t)) return t;
            int W = 256, H = 256;
            t = New(W, H, key);
            int rows = 4;
            for (int y = 0; y < H; y++)
            {
                int row = y * rows / H;
                float rowOff = Hash(row, 7, seed) * W;
                for (int x = 0; x < W; x++)
                {
                    float xx = (x + rowOff) % W;
                    int plank = (int)(xx / (W / 2f));
                    float tone = Hash(row, plank, seed) * 0.18f - 0.09f;
                    float grain = Fbm(xx * 0.02f, y * 0.25f, seed) * 0.25f;
                    Color c = Color.Lerp(baseC, dark, grain + 0.1f) * (1 + tone);
                    float ly = (y % (H / rows));
                    if (ly < 2 || (xx % (W / 2f)) < 2) c = dark * 0.8f;
                    c.a = 1;
                    t.SetPixel(x, y, c);
                }
            }
            t.Apply();
            cache[key] = t;
            return t;
        }

        public static Texture2D Tiles(Color a, Color b, Color grout, int count = 4, bool checker = true)
        {
            string key = "tiles" + ColorUtility.ToHtmlStringRGB(a) + ColorUtility.ToHtmlStringRGB(b) + count + checker;
            if (cache.TryGetValue(key, out var t)) return t;
            int S = 256;
            t = New(S, S, key);
            int ts = S / count;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int tx = x / ts, ty = y / ts;
                    bool alt = checker && ((tx + ty) % 2 == 1);
                    Color c = alt ? b : a;
                    c *= 0.95f + Hash(tx, ty, 3) * 0.08f;
                    int lx = x % ts, ly = y % ts;
                    if (lx < 3 || ly < 3) c = grout;
                    else if (lx < 6 || ly < 6) c *= 1.06f;
                    c.a = 1;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            cache[key] = t;
            return t;
        }

        public static Texture2D Noisy(Color a, Color b, float scale, int seed = 0, string tag = "noisy")
        {
            string key = tag + ColorUtility.ToHtmlStringRGB(a) + ColorUtility.ToHtmlStringRGB(b) + scale + seed;
            if (cache.TryGetValue(key, out var t)) return t;
            int S = 128;
            t = New(S, S, key);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // tileable fbm by blending
                    float u = (float)x / S, v = (float)y / S;
                    float n = TileFbm(u, v, scale, seed);
                    Color c = Color.Lerp(a, b, n);
                    c.a = 1;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            cache[key] = t;
            return t;
        }

        static float TileFbm(float u, float v, float scale, int seed)
        {
            float a = Fbm(u * scale, v * scale, seed);
            float b = Fbm((u - 1) * scale, v * scale, seed);
            float c = Fbm(u * scale, (v - 1) * scale, seed);
            float d = Fbm((u - 1) * scale, (v - 1) * scale, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float[] grain256;
        /// <summary>A tiling 256 x 256 paper / plaster grain (0..1), worked out once and shared by every wall finish.</summary>
        static float[] Grain256
        {
            get
            {
                if (grain256 != null) return grain256;
                const int S = 256;
                grain256 = new float[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                        grain256[y * S + x] = TileFbm((float)x / S, (float)y / S, 16, 5) * 0.6f + TileFbm((float)x / S, (float)y / S, 48, 9) * 0.4f;
                return grain256;
            }
        }

        /// <summary>Wall finish, 256 px per tile with anti-aliased edges: 0 stripes with a pin line, 1 staggered dots,
        /// 2 a diamond trellis with buds, 3 waves, 4 bricks (each its own shade, bevelled, recessed mortar), 5 plaster,
        /// 6 a fine grid. A faint paper / plaster grain sits under every pattern.</summary>
        public static Texture2D Wallpaper(Color bg, Color fg, int pattern, int seed = 0)
        {
            string key = "wall2" + ColorUtility.ToHtmlStringRGB(bg) + ColorUtility.ToHtmlStringRGB(fg) + pattern;
            if (cache.TryGetValue(key, out var t)) return t;
            const int S = 256;
            t = New(S, S, key);
            var px = new Color[S * S];
            float Cov(float d) => Mathf.Clamp01(0.5f - d); // signed distance in pixels -> coverage
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float f = 0, shade = 1f;
                    switch (pattern)
                    {
                        case 0: // wide stripe + a thin pin line between
                            {
                                float u = x % 64 + 0.5f;
                                f = Cov(Mathf.Abs(u - 16f) - 12f);
                                f = Mathf.Max(f, 0.55f * Cov(Mathf.Abs(u - 44f) - 1.2f));
                                break;
                            }
                        case 1: // staggered dots
                            {
                                int row = y / 64; float ox = row % 2 == 0 ? 0 : 32;
                                float cx = ((x + ox) % 64) - 32 + 0.5f, cy = (y % 64) - 32 + 0.5f;
                                f = Cov(Mathf.Sqrt(cx * cx + cy * cy) - 9f);
                                break;
                            }
                        case 2: // diamond trellis with a little bud in each diamond
                            {
                                float dx = Mathf.Abs((x % 64) - 32 + 0.5f), dy = Mathf.Abs((y % 64) - 32 + 0.5f);
                                float line = Mathf.Abs(dx + dy - 32f) * 0.7071f - 1.4f;
                                float bud = Mathf.Sqrt(dx * dx + dy * dy) - 4.5f;
                                f = Mathf.Max(Cov(line), 0.8f * Cov(bud));
                                break;
                            }
                        case 3: // waves
                            {
                                float yy = (y % 42) - 21f;
                                float w = Mathf.Sin(x / (float)S * Mathf.PI * 8f) * 9f;
                                f = Cov(Mathf.Abs(yy - w) * 0.8f - 2f);
                                break;
                            }
                        case 4: // bricks: own shade per brick, a bevel and recessed mortar
                            {
                                int row = y / 32; int off = row % 2 == 0 ? 0 : 32;
                                int col = (x + off) / 64;
                                float bx = (x + off) % 64 + 0.5f, by = y % 32 + 0.5f;
                                float edge = Mathf.Min(Mathf.Min(bx, 64 - bx), Mathf.Min(by, 32 - by));
                                f = Cov(edge - 2.5f); // mortar
                                shade = 0.9f + 0.18f * Hash(col, row, 31 + seed);
                                if (by > 29 && f < 0.5f) shade *= 0.86f;      // shadow under the brick
                                else if (by < 5 && f < 0.5f) shade *= 1.06f;  // lit top edge
                                break;
                            }
                        case 5: // plaster: soft mottling
                            f = Mathf.SmoothStep(0, 0.45f, TileFbm((float)x / S, (float)y / S, 5, seed) - 0.42f);
                            break;
                        case 6: // fine grid
                            {
                                float gx = Mathf.Abs((x % 32) - 0.5f), gy = Mathf.Abs((y % 32) - 0.5f);
                                f = Cov(Mathf.Min(Mathf.Min(gx, 32 - gx), Mathf.Min(gy, 32 - gy)) - 0.9f);
                                break;
                            }
                    }
                    Color c = Color.Lerp(bg, fg, f) * shade;
                    c *= 0.965f + 0.06f * Grain256[y * S + x];
                    c.a = 1;
                    px[y * S + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            cache[key] = t;
            return t;
        }

        public static Texture2D Gravel(Color a, Color b, Color c, int seed)
        {
            string key = "gravel" + ColorUtility.ToHtmlStringRGB(a) + seed;
            if (cache.TryGetValue(key, out var t)) return t;
            int S = 128;
            t = New(S, S, key);
            // voronoi pebbles
            int cells = 12;
            var pts = new Vector2[cells * cells];
            var cols = new Color[cells * cells];
            for (int j = 0; j < cells; j++)
                for (int i = 0; i < cells; i++)
                {
                    pts[j * cells + i] = new Vector2(i + Hash(i, j, seed), j + Hash(i, j, seed + 9)) / cells;
                    float r = Hash(i, j, seed + 33);
                    cols[j * cells + i] = r < 0.45f ? a : (r < 0.8f ? b : c);
                }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / S, (y + 0.5f) / S);
                    float d1 = 9, d2 = 9; int best = 0;
                    int ci = (int)(p.x * cells), cj = (int)(p.y * cells);
                    for (int oj = -1; oj <= 1; oj++)
                        for (int oi = -1; oi <= 1; oi++)
                        {
                            int ii = (ci + oi + cells) % cells, jj = (cj + oj + cells) % cells;
                            Vector2 q = pts[jj * cells + ii];
                            Vector2 dq = q - p;
                            dq.x -= Mathf.Round(dq.x); dq.y -= Mathf.Round(dq.y);
                            float d = dq.magnitude;
                            if (d < d1) { d2 = d1; d1 = d; best = jj * cells + ii; }
                            else if (d < d2) d2 = d;
                        }
                    float edge = Mathf.Clamp01((d2 - d1) * cells * 3f);
                    Color col = cols[best] * (0.55f + 0.45f * edge);
                    col *= 1f + Mathf.Clamp01(0.06f - d1) * 3f;
                    col.a = 1;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            cache[key] = t;
            return t;
        }
    }
}

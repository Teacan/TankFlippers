using UnityEngine;

namespace TF
{
    /// <summary>The painted skins.</summary>
    public static partial class FishArt
    {
        // ------------------------------------------------------------------ texture
        public static Texture2D BodyTexture(FishSpecies s)
        {
            const int W = 256, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "fishTex_" + s.id, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, anisoLevel = 2 };
            var px = new Color[W * H];
            int seed = s.id * 17;
            float ps = s.patScale;
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;
                float th = v * Mathf.PI * 2f;
                float hy = Mathf.Cos(th);   // 1 top, -1 bottom
                float sx = Mathf.Sin(th);   // side
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W; // 0 tail -> 1 head
                    Color c = Color.Lerp(s.belly, s.c1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.75f, 0.15f, hy)));
                    // darker back
                    c = Color.Lerp(c, Mats.Shade(s.c1, 0.82f), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1f, hy)) * 0.5f);
                    float n = Tex.Fbm(u * 10f, hy * 5f + sx * 2f, seed);
                    switch (s.pattern)
                    {
                        case Pattern.VStripes:
                        {
                            float cnt = 3f + 3f * ps;
                            float f = Mathf.Repeat(u * cnt + hy * 0.15f, 1f);
                            if (f < 0.32f && u > 0.12f && u < 0.92f) c = Color.Lerp(c, s.c2, 0.92f);
                            break;
                        }
                        case Pattern.HStripes:
                        {
                            float cnt = 2.5f * ps;
                            float f = Mathf.Repeat(hy * cnt + 0.5f, 1f);
                            if (f < 0.35f) c = Color.Lerp(c, s.c2, 0.9f);
                            else if (f > 0.85f && s.c3 != Color.black) c = Color.Lerp(c, s.c3, 0.5f);
                            break;
                        }
                        case Pattern.Spots:
                        {
                            float sp = SpotField(u * 12f * ps, hy * 5f * ps + sx * 3f, seed);
                            if (sp > 0.6f) c = Color.Lerp(c, s.c2, 0.9f);
                            else if (sp > 0.52f) c = Color.Lerp(c, s.c3, 0.6f);
                            break;
                        }
                        case Pattern.Gradient:
                        {
                            float g = ps < 0 ? 1 - u : u;
                            float sharp = Mathf.Abs(ps) > 1.5f ? 10f : 2.2f;
                            float k = 1f / (1f + Mathf.Exp(-(g - 0.5f) * sharp));
                            Color gc = Color.Lerp(s.c2, s.c1, k);
                            c = Color.Lerp(gc, s.belly, Mathf.Clamp01(-hy - 0.2f) * 0.6f);
                            if (Mathf.Abs(ps) > 2.5f) c = Color.Lerp(s.c1, s.c2, u > 0.75f ? 1 : 0);
                            break;
                        }
                        case Pattern.ClownBands:
                        {
                            float[] centers = { 0.2f, 0.52f, 0.8f };
                            float[] widths = { 0.04f, 0.06f, 0.05f };
                            for (int k = 0; k < 3; k++)
                            {
                                float bandU = centers[k] + Mathf.Sin(hy * 2.5f) * 0.015f;
                                float d = Mathf.Abs(u - bandU);
                                if (d < widths[k]) c = s.c2;
                                else if (d < widths[k] + 0.012f) c = s.c3;
                            }
                            if (u < 0.06f) c = s.c3;
                            break;
                        }
                        case Pattern.Patches:
                        {
                            float p1 = Tex.Fbm(u * 4f * ps, hy * 2.5f * ps + sx, seed + 5);
                            float p2 = Tex.Fbm(u * 5f * ps + 9, hy * 3f * ps, seed + 11);
                            if (p1 > 0.55f) c = s.c2;
                            if (p2 > 0.62f) c = s.c3;
                            break;
                        }
                        case Pattern.NeonLine:
                        {
                            float lineY = 0.18f;
                            float d = Mathf.Abs(hy - lineY);
                            if (d < 0.11f * ps + 0.04f && u > 0.25f && u < 0.95f)
                                c = Color.Lerp(s.c2, Color.white, 0.15f * (1 - d * 8));
                            if (hy < 0.0f && u < 0.55f && s.c3 != Color.black) c = Color.Lerp(c, s.c3, 0.85f);
                            break;
                        }
                        case Pattern.Scales:
                        {
                            float su = u * 28f * ps, sv = hy * 9f * ps;
                            float row = Mathf.Floor(sv);
                            float off = (row % 2) * 0.5f;
                            float fu = Mathf.Repeat(su + off, 1f), fv = Mathf.Repeat(sv, 1f);
                            float arc = Mathf.Abs(Mathf.Sqrt((fu - 0.5f) * (fu - 0.5f) + fv * fv) - 0.5f);
                            if (arc < 0.08f) c = Mats.Shade(c, 0.8f);
                            else c = Color.Lerp(c, s.c2, fv * 0.25f);
                            break;
                        }
                        case Pattern.Rainbow:
                        {
                            float h = Mathf.Repeat(u * ps + hy * 0.2f, 1f);
                            c = Color.HSVToRGB(h, 0.75f, 1f);
                            c = Color.Lerp(c, Color.white, Mathf.Clamp01(-hy - 0.4f) * 0.5f);
                            break;
                        }
                        case Pattern.Tiger:
                        {
                            float[] centers = { 0.28f, 0.48f, 0.66f, 0.86f };
                            foreach (var cc in centers)
                            {
                                float bu = cc + hy * 0.04f;
                                if (Mathf.Abs(u - bu) < 0.045f * ps && hy > -0.75f) c = s.c2;
                            }
                            break;
                        }
                        case Pattern.Polka:
                        {
                            float su = u * 14f * ps, sv = hy * 5f * ps + sx * 2.5f;
                            float fu = Mathf.Repeat(su, 1f) - 0.5f, fv = Mathf.Repeat(sv + Mathf.Floor(su) * 0.5f, 1f) - 0.5f;
                            if (fu * fu + fv * fv < 0.07f) c = s.c2;
                            break;
                        }
                        case Pattern.Galaxy:
                        {
                            c = Color.Lerp(s.c1, s.c2, Tex.Fbm(u * 6f, hy * 4f + sx, seed) * 0.8f);
                            c = Color.Lerp(c, s.c3, Mathf.Clamp01(Tex.Fbm(u * 3f + 4, hy * 2f, seed + 3) - 0.45f) * 1.5f);
                            if (Tex.Hash(x, y, seed) > 0.985f) c = Color.white;
                            break;
                        }
                        case Pattern.Checker:
                        {
                            bool a = (Mathf.FloorToInt(u * 12) + Mathf.FloorToInt((hy + 1) * 4)) % 2 == 0;
                            c = a ? s.c1 : s.c2;
                            break;
                        }
                        case Pattern.Barcode:
                        {
                            int bar = Mathf.FloorToInt(u * 64);
                            float bw = Tex.Hash(bar, 3, seed);
                            if (u > 0.2f && u < 0.85f && hy > -0.6f && bw > 0.5f) c = s.c2;
                            break;
                        }
                        case Pattern.Swirl:
                        {
                            float w = Mathf.Sin(u * 26f * ps + Mathf.Sin(hy * 7f + sx * 3f) * 2.2f + n * 3f);
                            if (w > 0.45f) c = Color.Lerp(c, s.c2, 0.92f);
                            else if (w < -0.75f) c = Color.Lerp(c, s.c3, 0.7f);
                            break;
                        }
                        case Pattern.Mosaic:
                        {
                            float m = SpotField(u * 7f, hy * 3f + sx * 2, seed + 2);
                            if (m > 0.62f) c = s.c2;
                            else if (m < 0.2f && u > 0.5f) c = s.c3;
                            if (Mathf.Abs(u - 0.72f) < 0.015f) c = Color.Lerp(c, Color.black, 0.8f);
                            break;
                        }
                        case Pattern.Bones:
                        {
                            c = s.c1;
                            // spine
                            if (Mathf.Abs(hy - 0.1f) < 0.06f && u > 0.1f && u < 0.85f) c = s.c2;
                            // ribs
                            float rib = Mathf.Repeat(u * 14f, 1f);
                            if (rib < 0.18f && u > 0.25f && u < 0.72f && hy > -0.7f && hy < 0.15f) c = s.c2;
                            // skull
                            if (u > 0.82f)
                            {
                                c = s.c2;
                                float ex = (u - 0.9f) * 6f, ey = hy - 0.25f;
                                if (ex * ex + ey * ey < 0.06f) c = s.c1;
                            }
                            break;
                        }
                        case Pattern.Stitches:
                        {
                            float p1 = Mathf.Repeat(u * 3.2f + Mathf.Sin(hy * 3f) * 0.2f, 1f);
                            int patch = Mathf.FloorToInt(u * 3.2f + Mathf.Sin(hy * 3f) * 0.2f) + (hy > 0.2f ? 7 : 0);
                            float tone = Tex.Hash(patch, 1, seed);
                            c = tone < 0.33f ? s.c1 : tone < 0.66f ? s.c2 : Color.Lerp(s.c1, s.c3, 0.6f);
                            bool seam = p1 < 0.025f || Mathf.Abs(hy - 0.2f) < 0.02f;
                            if (seam) c = new Color(0.15f, 0.08f, 0.08f);
                            bool cross = (p1 < 0.06f && Mathf.Repeat(hy * 18f, 1f) < 0.25f)
                                || (Mathf.Abs(hy - 0.2f) < 0.06f && Mathf.Repeat(u * 60f, 1f) < 0.2f);
                            if (cross) c = new Color(0.2f, 0.1f, 0.1f);
                            break;
                        }
                        case Pattern.Bread:
                        {
                            float crust = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.6f, hy));
                            c = Color.Lerp(s.c1, s.c2, crust);
                            if (Tex.Hash(x / 3, y / 3, seed) > 0.93f && hy > 0.3f) c = Mats.Shade(c, 0.75f);
                            // score marks across the top
                            if (hy > 0.7f && Mathf.Repeat(u * 4f + 0.3f, 1f) < 0.06f) c = s.c3;
                            break;
                        }
                        case Pattern.Eyespot:
                        {
                            float p1 = Tex.Fbm(u * 5f, hy * 3f + sx, seed + 5);
                            if (p1 > 0.58f) c = Color.Lerp(c, s.c2, 0.85f);
                            float ex = (u - 0.1f) * 3f, ey = hy - 0.35f;
                            float d = ex * ex + ey * ey;
                            if (d < 0.04f) c = s.c3;
                            else if (d < 0.07f) c = s.c2;
                            break;
                        }
                        case Pattern.Waffle:
                        {
                            float gu = Mathf.Repeat(u * 10f, 1f), gv = Mathf.Repeat((sx + 1) * 6f, 1f);
                            if (gu < 0.18f || gv < 0.18f) c = s.c2;
                            else c = Color.Lerp(s.c1, s.c3, 0.15f);
                            break;
                        }
                        case Pattern.Speckle:
                        {
                            float h1 = Tex.Hash(Mathf.FloorToInt(u * 70 * ps), Mathf.FloorToInt((hy + sx * 0.5f) * 18 * ps), seed);
                            if (h1 > 0.9f) c = Color.Lerp(c, s.c2, 0.85f);
                            else if (h1 < 0.05f) c = Color.Lerp(c, s.c3, 0.7f);
                            break;
                        }
                        case Pattern.Banded:
                        {
                            float cnt = 4f * ps;
                            float f = Mathf.Repeat(u * cnt + Mathf.Sin(hy * 2f) * 0.05f, 1f);
                            if (f < 0.42f && hy > -0.85f) c = s.c2;
                            break;
                        }
                    }
                    if (s.pattern == Pattern.Traffic || s.pattern == Pattern.Sandwich) c = Silly(s, u, hy, sx, c);
                    // subtle shading noise
                    c *= 0.94f + 0.08f * n;
                    c.a = 1;
                    px[y * W + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>The coats of two hybrids: a traffic light, and a sandwich in layers.</summary>
        static Color Silly(FishSpecies s, float u, float hy, float sx, Color c)
        {
            if (s.pattern == Pattern.Traffic)
            {
                // a black box on each side with the three lights in it, a yellow edge round it (blue and yellow parents)
                float y = Mathf.Asin(Mathf.Clamp(hy, -1f, 1f)) / (Mathf.PI * 0.5f), x = (u - 0.56f) / 0.115f;
                float box = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y) / 0.52f);
                if (box < 1.22f) c = s.c2;
                if (box < 1f) c = new Color(0.09f, 0.1f, 0.13f);
                string[] lamp = { "ff3a30", "ffc21f", "3aff6a" };
                for (int i = 0; i < 3; i++)
                {
                    float ly = 0.33f - i * 0.33f, d = Mathf.Sqrt(x * x * 0.55f + (y - ly) * (y - ly) / 0.021f);
                    if (d < 1f) c = Color.Lerp(Color.white, Mats.Hex(lamp[i]), Mathf.Clamp01(0.55f + d * 0.6f));
                }
                if (u < 0.16f || u > 0.86f) c = Color.Lerp(c, s.c3, 0.75f);
                return c;
            }
            float w = hy + 0.05f * Mathf.Sin(u * 23f) + 0.025f * Mathf.Sin(u * 41f + sx);
            if (hy > 0.32f || hy < -0.42f)
            {
                // toast: a darker crust along the edge
                float n = Tex.Fbm(u * 16f, hy * 9f + sx * 4f, 5);
                c = Color.Lerp(s.belly, s.c1, 0.35f + n * 0.7f);
                return Mathf.Abs(hy - 0.36f) < 0.05f || Mathf.Abs(hy + 0.46f) < 0.05f ? Mats.Shade(s.c1, 0.72f) : c;
            }
            return w > 0.16f ? Color.Lerp(s.c2, new Color(0.75f, 0.95f, 0.45f), 0.35f + 0.35f * Mathf.Sin(u * 50f))
                : w > 0.0f ? s.c3
                : w > -0.13f ? new Color(1f, 0.8f, 0.2f)
                : w > -0.24f ? new Color(0.98f, 0.66f, 0.62f)
                : Mats.Hex("f8f0dc");
        }

        static float SpotField(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float best = 0;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = ix + ox, cy = iy + oy;
                    float px = cx + Tex.Hash(cx, cy, seed), py = cy + Tex.Hash(cx, cy, seed + 1);
                    float r = 0.2f + Tex.Hash(cx, cy, seed + 2) * 0.25f;
                    float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    best = Mathf.Max(best, 1f - d / r * 0.4f);
                }
            return best;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>
    /// Paint for the colour variants (<see cref="Morphs"/>): takes the finished picture and mesh of the plain fish and maps them onto
    /// the variant's own colours, light to light and dark to dark. So every species keeps its stripes and spots, whoever drew them.
    /// </summary>
    public static class MorphArt
    {
        /// <summary>A colour ramp from dark to light.</summary>
        class Ramp
        {
            readonly float[] at;
            readonly Color[] c;

            public Ramp(params (float at, string hex)[] stops)
            {
                at = new float[stops.Length];
                c = new Color[stops.Length];
                for (int i = 0; i < stops.Length; i++)
                {
                    at[i] = stops[i].at;
                    c[i] = Mats.Hex(stops[i].hex);
                }
            }

            public Color At(float v)
            {
                for (int i = 1; i < at.Length; i++)
                    if (v <= at[i]) return Color.Lerp(c[i - 1], c[i], Mathf.InverseLerp(at[i - 1], at[i], v));
                return c[c.Length - 1];
            }
        }

        static readonly Ramp[] skin =
        {
            null,
            new Ramp((0f, "f2a6a0"), (0.3f, "ffc9bf"), (0.6f, "ffe9e2"), (1f, "ffffff")),
            new Ramp((0f, "7a3c06"), (0.25f, "c87a10"), (0.55f, "f7b51c"), (0.8f, "ffd95a"), (1f, "fff3b8")),
            new Ramp((0f, "160a4a"), (0.28f, "7a18d8"), (0.5f, "ff1fa8"), (0.72f, "18e0ff"), (1f, "c8ff5a")),
            new Ramp((0f, "0c0826"), (0.35f, "2a1470"), (0.65f, "5a2ac0"), (0.85f, "b04ae0"), (1f, "ffb0f0")),
        };
        static readonly Ramp[] fins =
        {
            null,
            new Ramp((0f, "e8304a"), (0.1f, "e8304a"), (0.2f, "ffb4ac"), (0.6f, "ffdcd4"), (1f, "ffffff")),
            new Ramp((0f, "3a1c04"), (0.12f, "6a3606"), (0.4f, "e89a14"), (0.75f, "ffcb3a"), (1f, "fff0b0")),
            new Ramp((0f, "0a0630"), (0.12f, "1a0c50"), (0.4f, "ff2ab0"), (0.7f, "12c8f0"), (1f, "14d8a8")),
            new Ramp((0f, "080418"), (0.12f, "140a3a"), (0.45f, "4a28b8"), (0.75f, "7a48e8"), (1f, "a870ff")),
        };

        static float Light(Color c) => c.r * 0.35f + c.g * 0.5f + c.b * 0.15f;

        public static FishArt.FishVisual Dress(FishArt.FishVisual plain, FishSpecies s)
        {
            int m = (int)s.morph;
            bool glow = s.morph == Morph.Neon || s.morph == Morph.Galaxy;
            var tex = Paint(plain.body.GetTexture(Mats._BaseMap) as Texture2D, s);
            string tag = "morph" + s.id;
            float spec = s.morph == Morph.Golden ? 0.3f : 0.14f;
            var body = Mats.Toon(Color.white, tex, false, s.morph == Morph.Golden ? 0.6f : 0.4f, spec, tag);
            var parts = Mats.Toon(Color.white, null, true, 0.3f, spec, tag);
            if (glow)
            {
                // (the vertex glow of the shader at a third of its strength: shines at night, still has a shape by day)
                float k = s.morph == Morph.Neon ? 0.75f : 0.6f;
                body.SetFloat("_GlowStrength", k);
                parts.SetFloat("_GlowStrength", k);
            }
            return new FishArt.FishVisual { mesh = Tint(plain.mesh, fins[m], glow, s), body = body, parts = plain.mesh.subMeshCount < 2 ? body : parts,
                swimAmp = plain.swimAmp, swimFreq = plain.swimFreq, flap = plain.flap, bend = plain.bend };
        }

        /// <summary>The fins, eyes and hats (vertex colours); the painted body keeps its white ones.</summary>
        static Mesh Tint(Mesh src, Ramp r, bool glow, FishSpecies s)
        {
            var mesh = Object.Instantiate(src);
            mesh.name = src.name + "_" + s.morph;
            var col = mesh.colors32;
            if (col.Length == 0) return mesh;
            // (how much of the paint shines by itself: 0 all, 255 none)
            byte body = s.morph == Morph.Neon ? (byte)90 : (byte)205, fin = (byte)195;
            var isBody = new bool[col.Length];
            foreach (int i in src.GetIndices(0)) isBody[i] = true;
            for (int i = 0; i < col.Length; i++)
            {
                byte a = col[i].a;
                if (isBody[i]) { if (glow) col[i].a = body; continue; }
                if (a == 0) continue; // (lights stay lights: halos, lures, the gleam in an eye)
                Color32 c = r.At(Light(col[i]));
                col[i] = new Color32(c.r, c.g, c.b, glow && Light(col[i]) > 0.12f ? fin : a);
            }
            mesh.colors32 = col;
            return mesh;
        }

        static Texture2D Paint(Texture2D src, FishSpecies s)
        {
            int w = src != null ? Mathf.Min(src.width, 512) : 256, h = src != null ? Mathf.Min(src.height, 512) : 128;
            var px = src != null ? Read(src, w, h) : null;
            var ramp = skin[(int)s.morph];
            var mark = px;
            var res = new Color[w * h];
            // how light the plain fish is on the whole: a black molly has to end up as golden as a goldfish
            float lo = 1f, hi = 0f, sum = 0f;
            if (px != null)
            {
                for (int i = 0; i < px.Length; i += 7)
                {
                    float l = Light(px[i]);
                    lo = Mathf.Min(lo, l);
                    hi = Mathf.Max(hi, l);
                    sum += l;
                }
                sum /= Mathf.Max(1, px.Length / 7);
            }
            float span = Mathf.Max(0.12f, hi - lo), mid = Mathf.Clamp01((sum - lo) / span), lift = 0.62f - mid;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    var c = mark != null ? mark[i] : Color.gray;
                    float t = Mathf.Clamp01((Light(c) - lo) / span);
                    t = Mathf.Clamp01(t + lift * (1f - Mathf.Abs(t * 2f - 1f) * 0.6f));
                    Color.RGBToHSV(c, out float hue, out float sat, out _);
                    var o = ramp.At(t);
                    switch (s.morph)
                    {
                        case Morph.Albino:
                            // a memory of the old colour in the markings
                            o = Color.Lerp(o, Color.HSVToRGB(hue, 0.28f, 1f), sat * 0.3f);
                            break;
                        case Morph.Golden:
                        {
                            // scales like coins
                            float row = Mathf.Floor(v * 26f), fu = Mathf.Repeat(u * 34f + row % 2f * 0.5f, 1f) - 0.5f, fv = Mathf.Repeat(v * 26f, 1f);
                            float rim = Mathf.Abs(Mathf.Sqrt(fu * fu + fv * fv) - 0.55f);
                            o *= rim < 0.09f ? 0.86f : 1f + 0.1f * fv;
                            break;
                        }
                        case Morph.Neon:
                        {
                            // markings in the other colour of the tube
                            float shift = sat > 0.35f ? Mathf.Sin(hue * Mathf.PI * 2f) * 0.18f : 0f;
                            o = ramp.At(Mathf.Clamp01(t + shift));
                            break;
                        }
                        case Morph.Galaxy:
                        {
                            float n = Tex.Fbm(u * 5f + s.id * 0.13f, v * 4f, 71), n2 = Tex.Fbm(u * 7f + 9f, v * 6f, 23);
                            o = Color.Lerp(o, new Color(0.12f, 0.42f, 0.95f), Mathf.SmoothStep(0.5f, 0.72f, n) * 0.75f);
                            o = Color.Lerp(o, new Color(0.98f, 0.3f, 0.75f), Mathf.SmoothStep(0.56f, 0.76f, n2) * 0.6f);
                            float star = Star(u * w / 9f, v * h / 9f, s.id);
                            o = Color.Lerp(o, new Color(1f, 0.97f, 0.9f), star);
                            break;
                        }
                    }
                    o.a = 1f;
                    res[i] = o;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "morph_" + s.id, wrapMode = src != null ? src.wrapMode : TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, anisoLevel = 2 };
            tex.SetPixels(res);
            tex.Apply(true);
            return tex;
        }

        /// <summary>One cell in five has a star in it, some are big.</summary>
        static float Star(float x, float y, int seed)
        {
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float pick = Tex.Hash(cx, cy, seed);
            if (pick > 0.24f) return 0f;
            float px = cx + 0.3f + 0.4f * Tex.Hash(cx, cy, seed + 1), py = cy + 0.3f + 0.4f * Tex.Hash(cx, cy, seed + 2);
            float r = pick < 0.05f ? 0.3f : 0.15f, d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
            return Mathf.Clamp01((r - d) / 0.12f);
        }

        /// <summary>The pixels of a texture, readable or not.</summary>
        static Color[] Read(Texture2D src, int w, int h)
        {
            if (src.isReadable && src.width == w && src.height == h) return src.GetPixels();
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            var px = t.GetPixels();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(t);
            return px;
        }
    }
}

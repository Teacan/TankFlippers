using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>
    /// A tank's LED: a spot light inside the hood pointing down, with an animated water-caustic cookie masked to
    /// the tank's footprint (so the light stays in the tank instead of spilling onto the wall behind). Every peer
    /// builds it itself from the installed equipment (<see cref="World"/> calls <see cref="TankView.SetLed"/>).
    /// </summary>
    public static class TankLight
    {
        public const int Frames = 8, Res = 128;
        static readonly Dictionary<int, Texture2D[]> cache = new Dictionary<int, Texture2D[]>();

        /// <summary>Colour + strength of an LED model (warm white bar, pink full spectrum, blue reef).</summary>
        public static (Color col, float k) Look(PM m)
        {
            switch (m)
            {
                case PM.LightReef: return (new Color(0.62f, 0.78f, 1f), 1.5f);
                case PM.LightSpectrum: return (new Color(1f, 0.86f, 0.95f), 1.3f);
                case PM.TUVStrip: return (new Color(0.93f, 0.95f, 1f), 0.95f);
                case PM.TUVTwin: return (new Color(0.95f, 0.96f, 1f), 1.15f);
                case PM.TSunDeck: return (new Color(1f, 0.95f, 0.82f), 1.35f);
                default: return (new Color(1f, 0.96f, 0.88f), 1.0f);
            }
        }

        /// <summary>Half the tank diagonal grown a bit: the cone has to reach every corner of the gravel.</summary>
        public static float SpotAngle(Vector3 size, float depth)
        {
            float halfDiag = Mathf.Sqrt(size.x * size.x + size.z * size.z) * 0.5f * 1.04f;
            return Mathf.Clamp(2f * Mathf.Atan(halfDiag / Mathf.Max(0.1f, depth)) * Mathf.Rad2Deg, 30f, 160f);
        }

        /// <summary>Cookie frames for a footprint of this width : depth ratio (cached per 0.25 step).</summary>
        public static Texture2D[] Cookies(Vector3 size)
        {
            float aspect = Mathf.Clamp(Mathf.Round(size.x / Mathf.Max(0.05f, size.z) * 4f) / 4f, 0.5f, 8f);
            int key = Mathf.RoundToInt(aspect * 4);
            if (cache.TryGetValue(key, out var arr) && arr[0] != null) return arr;
            arr = new Texture2D[Frames];
            // the footprint rectangle inside the cookie square (the square encloses the cone's circle)
            float diag = Mathf.Sqrt(aspect * aspect + 1f) * 1.04f;
            float hx = 0.5f * aspect / diag, hz = 0.5f / diag;
            var px = new Color32[Res * Res];
            for (int f = 0; f < Frames; f++)
            {
                float t = f / (float)Frames * Mathf.PI * 2f;
                for (int y = 0; y < Res; y++)
                    for (int x = 0; x < Res; x++)
                    {
                        float u = (x + 0.5f) / Res - 0.5f, v = (y + 0.5f) / Res - 0.5f;
                        float mask =
                            Mathf.SmoothStep(0, 1, Mathf.Clamp01((hx - Mathf.Abs(u)) / 0.035f)) * Mathf.SmoothStep(0, 1,
                                Mathf.Clamp01((hz - Mathf.Abs(v)) / 0.035f));
                        // caustics in physical units: one tank depth ≈ the short side
                        float c = 0;
                        if (mask > 0)
                        {
                            float pu = u / (2 * hz), pv = v / (2 * hz);
                            c = Caustic(pu * 4.2f, pv * 4.2f, t, 0) * 0.65f + Caustic(pu * 7.1f + 3.1f, pv * 7.1f + 1.7f, -t, 9) * 0.45f;
                        }
                        float val = mask * (0.5f + 0.5f * Mathf.Clamp01(c));
                        byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(val) * 255);
                        px[y * Res + x] = new Color32(b, b, b, b);
                    }
                var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false, true)
                    { name = "LedCookie" + key + "_" + f, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                arr[f] = tex;
            }
            cache[key] = arr;
            return arr;
        }

        /// <summary>Worley F2 − F1 network: bright wavy lines like light through a rippling surface. Feature points
        /// circle with the frame time, so the 8 frames loop seamlessly.</summary>
        static float Caustic(float x, float y, float t, int salt)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float f1 = 9, f2 = 9;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = ix + ox, cy = iy + oy;
                    float h1 = Hash(cx, cy, salt), h2 = Hash(cx, cy, salt + 1), h3 = Hash(cx, cy, salt + 2);
                    float ang = t + h3 * 6.283f;
                    float fx = cx + 0.5f + (h1 - 0.5f) * 0.6f + Mathf.Cos(ang) * 0.22f;
                    float fy = cy + 0.5f + (h2 - 0.5f) * 0.6f + Mathf.Sin(ang) * 0.22f;
                    float d = (fx - x) * (fx - x) + (fy - y) * (fy - y);
                    if (d < f1) { f2 = f1; f1 = d; }
                    else if (d < f2) f2 = d;
                }
            float e = Mathf.Sqrt(f2) - Mathf.Sqrt(f1);
            return 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(e / 0.16f));
        }

        static float Hash(int x, int y, int s)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / (float)0x1000000;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The floors of a terrarium: a repeating relief from Blender with its own picture, the layers you see through the glass (clay
    /// balls for drainage, then earth) and loose pieces on top: leaves, bark, moss, stones, tufts. Deterministic from the tank's
    /// seed.</summary>
    public static class TerraFloor
    {
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        /// <summary>How many times life size a floor is laid (big enclosures get a bigger pattern, not a finer mesh).</summary>
        static float Scale(float sx, float sz) => Mathf.Clamp(Mathf.Min(sx, sz) / 0.5f, 0.75f, 2.4f);

        public static Material Mat(int type, float sx, float sz)
        {
            var t = BlendArt.Tile(FloorArt.Get(type).tile);
            return BlendArt.TileMat(t.name, t.size * Scale(sx, sz), 1.12f);
        }

        /// <summary>The bed (UV = the point on the floor in metres, the material scales the picture) and what lies on it.</summary>
        public static Mesh Build(int type, float sx, float sz, float y0, System.Func<float, float, float> hf, int seed, BedShape plan,
            out Mesh loose, out float sway)
        {
            var core = new Vector2(sx, sz);
            var def = FloorArt.Get(type);
            var t = BlendArt.Tile(def.tile);
            float sc = Scale(sx, sz), cell = 0.0085f * sc;
            var r = new System.Random(seed * 13 + type);
            if (plan != null)
            {
                sx = plan.sx;
                sz = plan.sz;
            }
            int nx = Mathf.Clamp(Mathf.RoundToInt(sx / cell), 16, 240), nz = Mathf.Clamp(Mathf.RoundToInt(sz / cell), 12, 150);
            float Hf(float x, float z) => hf(x, z) + t.depth * sc * (t.At(x / sc, z / sc) - 0.35f);
            var mb = new MB { keepFlush = true };
            mb.Grid(new Vector3(0, y0, 0), new Vector2(sx - 0.004f, sz - 0.004f), nx, nz, White, Hf, (x, z) => White);
            mb.UVFromXZ(0);
            plan?.Cut(mb, 0.002f, null);
            // (bent glass: every straight piece of the outline is a side of its own)
            var loop = plan != null ? TankShape.Offset(plan.o, -0.002f) : null;
            int sides = loop != null ? loop.Count : 4;
            var l = new MB { keepFlush = true };
            // the cut through the ground behind the glass: drainage balls, then earth that gets lighter towards the top
            float leca = def.wet ? 0.36f : 0f, high = 0;
            for (int i = 0; i <= 24; i++)
            {
                float q = (i / 24f - 0.5f);
                high = Mathf.Max(high, Mathf.Max(hf(q * sx, sz * 0.5f), Mathf.Max(hf(-sx * 0.5f, q * sz), hf(sx * 0.5f, q * sz))));
            }
            // (a high bank, a vivarium: only a ragged edge of what lies on top; the earth below it is VivView's)
            bool deep = high > 0.09f;
            int Rows = deep ? 2 : 6, run = 0;
            float gone = 0, fine = loop != null ? Mathf.Max(0.008f, BedShape.Length(loop) / 700f) : 0.008f;
            for (int side = 0; side < sides; side++)
            {
                float len = loop != null ? (loop[(side + 1) % sides] - loop[side]).magnitude : side < 2 ? sx : sz;
                int n = loop != null ? Mathf.Max(1, Mathf.RoundToInt(len / fine)) : Mathf.Clamp(Mathf.RoundToInt(len / fine), 12, 220),
                    st = l.VertCount;
                var nr = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.left : Vector3.right;
                if (loop != null)
                {
                    var d = (loop[(side + 1) % sides] - loop[side]) / Mathf.Max(1e-5f, len);
                    nr = new Vector3(-d.y, 0, d.x);
                }
                Vector2 At(float f)
                {
                    if (loop != null) return Vector2.Lerp(loop[side], loop[(side + 1) % sides], f);
                    float a = (f - 0.5f) * (len - 0.004f);
                    return side == 0 ? new Vector2(a, sz * 0.5f - 0.002f)
                        : side == 1 ? new Vector2(-a, -sz * 0.5f + 0.002f)
                        : side == 2 ? new Vector2(-sx * 0.5f + 0.002f, a)
                        : new Vector2(sx * 0.5f - 0.002f, -a);
                }
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= Rows; j++)
                    {
                        var p = At(i / (float)n);
                        float k = j / (float)Rows, top = Hf(p.x, p.y), h = top * k,
                            wob = Tex.Fbm((i + run) * 0.09f + (loop != null ? 0 : side * 5f), j * 0.6f, seed + 3, 2);
                        var c = t.Col((gone + i * len / n) / sc, (h + (loop != null ? 0 : side * 0.07f)) / sc);
                        if (deep) h = top - (0.006f + 0.018f * wob) * (1f - k);
                        l.Vert(new Vector3(p.x, y0 + h, p.y), nr, p, Flora.Shade(c, (0.5f + 0.42f * k) * (0.8f + 0.4f * wob)));
                    }
                for (int i = 0; i < n; i++) for (int j = 0; j < Rows; j++)
                {
                    int a = st + i * (Rows + 1) + j, b = a + Rows + 1;
                    l.Quad(a, b, b + 1, a + 1);
                }
                run += n;
                gone += len;
                if (leca > 0 && !deep && side != 1 && loop == null)
                {
                    float rad = 0.0062f * Mathf.Sqrt(sc);
                    int m = Mathf.Clamp(Mathf.FloorToInt((len - rad * 2f) / (rad * 1.9f)), 4, 170);
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < m; i++) Ball(l, At((i + 0.5f + (row & 1) * 0.4f) / (m + 0.5f)), nr, y0, rad, row, r);
                }
            }
            if (leca > 0 && !deep && loop != null)
            {
                float rad = 0.0062f * Mathf.Sqrt(sc);
                int m = Mathf.Clamp(Mathf.FloorToInt(gone / (rad * 1.9f)), 12, 700);
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < m; i++)
                    {
                        var p = BedShape.Along(loop, (i + (row & 1) * 0.5f) * gone / m, out var nr);
                        Ball(l, p, new Vector3(nr.x, 0, nr.y), y0, rad, row, r);
                    }
            }
            Loose(type, new FloorArt.Bed { solid = mb, leaf = l, hf = Hf, y0 = y0, sx = sx, sz = sz, core = core, shape = plan,
                q = Mathf.Sqrt(sc), r = r });
            sway = 0.004f;
            if (plan != null)
            {
                plan.Cut(l, 0.0015f, null);
                plan.Fold(l);
                plan.Fold(mb);
            }
            loose = l.ToMesh("terra_loose");
            return mb.ToMesh("terra_floor");
        }

        static readonly Color32[] Clay = { Mats.C32("b8704a"), Mats.C32("a05c3a"), Mats.C32("c98660"), Mats.C32("8e4e30") };

        /// <summary>A ball of the drainage layer, pressed against the glass at `p`.</summary>
        static void Ball(MB l, Vector2 p, Vector3 nr, float y0, float rad, int row, System.Random r)
        {
            float a = rad * (0.85f + (float)r.NextDouble() * 0.3f);
            int s0 = l.VertCount;
            TankView.Stone(l, new Vector3(p.x, y0 + rad * (0.95f + row * 1.7f), p.y) - nr * (a * 0.72f), new Vector3(a, a * 0.95f, a),
                new Vector3((float)r.NextDouble() * 90f, (float)r.NextDouble() * 360f, 0), r, nr, Clay, 0.5f);
            for (int v = s0; v < l.VertCount; v++) l.UV[v] = p;
        }

        /// <summary>One kind of piece, `n` = pieces per square metre, up to `max`; most lie flat, some stand up a little.</summary>
        static void Lay(FloorArt.Bed b, int n, int max, float s0, float s1, float tilt, params string[] models)
        {
            float cell = 1f / Mathf.Sqrt(n) / b.q;
            b.Scatter(cell, 0.8f, 0.03f, max, (x, z, k) =>
            {
                string m = models[b.r.Next(models.Length)];
                float s = b.R(s0, s1) * k;
                var q = Quaternion.FromToRotation(Vector3.up, b.Nrm(x, z)) * Quaternion.Euler(b.R(-tilt, tilt), b.R(0, 360),
                    b.R(-tilt, tilt));
                float sh = b.R(0.86f, 1.08f);
                b.leaf.Append(BlendArt.Mesh(m), Matrix4x4.TRS(b.At(x, z, 0.0015f), q, Vector3.one * s),
                    Flora.Shade(new Color32(236, 236, 236, 255), sh));
            });
        }

        static void Loose(int type, FloorArt.Bed b)
        {
            switch (type)
            {
                case FloorArt.Coco: Lay(b, 190, 90, 0.8f, 1.3f, 14, "PcCoco1", "PcCoco2", "PcFibre", "PcFibre"); break;
                case FloorArt.Desert:
                    Lay(b, 60, 44, 0.7f, 1.4f, 8, "PcStone1", "PcStone2", "PcStone1", "PcStone2", "PcClay1");
                    Lay(b, 14, 10, 0.8f, 1.2f, 4, "PcTuft");
                    Lay(b, 40, 24, 0.7f, 1f, 6, "PcStraw");
                    break;
                case FloorArt.Sphagnum:
                    Lay(b, 90, 60, 0.8f, 1.5f, 12, "PcMoss1", "PcMoss2", "PcMoss3");
                    Lay(b, 26, 18, 0.8f, 1.2f, 16, "PcLeaf1", "PcLeaf3", "PcHeart");
                    Lay(b, 14, 9, 0.7f, 1.1f, 6, "PcFrond");
                    break;
                case FloorArt.Forest:
                    Lay(b, 330, 170, 0.8f, 1.35f, 22, "PcLeaf1", "PcLeaf2", "PcLeaf3", "PcLeaf4");
                    Lay(b, 40, 26, 0.8f, 1.3f, 10, "PcTwig");
                    Lay(b, 24, 16, 0.8f, 1.4f, 6, "PcMoss1", "PcMoss2");
                    break;
                case FloorArt.CorkChips: Lay(b, 330, 160, 0.8f, 1.4f, 24, "PcBark1", "PcBark2", "PcBark3", "PcCork1", "PcCork2"); break;
                case FloorArt.Mud:
                    Lay(b, 26, 18, 0.8f, 1.5f, 6, "PcMoss1", "PcMoss3");
                    Lay(b, 40, 26, 0.8f, 1.2f, 14, "PcLeaf2", "PcLeaf4", "PcTwig");
                    Lay(b, 20, 12, 0.7f, 1.2f, 6, "PcStone1");
                    break;
                case FloorArt.Beech: Lay(b, 420, 190, 0.8f, 1.3f, 26, "PcBeech1", "PcBeech2"); break;
                case FloorArt.Carpet: Lay(b, 5, 4, 0.9f, 1.2f, 2, "PcTurf"); break;
                case FloorArt.Leca:
                    Lay(b, 200, 110, 0.8f, 1.2f, 40, "PcClay1", "PcClay2");
                    Lay(b, 26, 16, 0.8f, 1.3f, 6, "PcMoss1", "PcMoss2", "PcMoss3");
                    break;
            }
        }

        static readonly Dictionary<string, Mesh> samples = new Dictionary<string, Mesh>();

        /// <summary>A slab of floor in plain vertex colours (sacks, mats, icons).</summary>
        public static Mesh Sample(int type, float sx, float sz)
        {
            string key = type + "_" + Mathf.RoundToInt(sx * 1000) + "_" + Mathf.RoundToInt(sz * 1000);
            if (samples.TryGetValue(key, out var done) && done != null) return done;
            var t = BlendArt.Tile(FloorArt.Get(type).tile);
            var mb = new MB { keepFlush = true };
            const float sc = 0.8f;
            float Hf(float x, float z) => t.depth * sc * (t.At(x / sc, z / sc) - 0.6f);
            mb.Grid(Vector3.zero, new Vector2(sx, sz), Mathf.RoundToInt(sx / 0.0046f), Mathf.RoundToInt(sz / 0.0046f), White, Hf,
                (x, z) => t.Col(x / sc, z / sc));
            Loose(type, new FloorArt.Bed { solid = mb, leaf = mb, hf = Hf, y0 = 0, sx = sx, sz = sz, core = new Vector2(sx, sz), q = 0.62f,
                r = new System.Random(type * 5 + 3) });
            return samples[key] = mb.ToMesh("terrasample");
        }
    }

    public static partial class BackArt
    {
        /// <summary>The walls made in Blender, and what grows on them.</summary>
        static void TerraWall(BackWall w, int type)
        {
            var t = BlendArt.Tile(All[type].tile);
            float sc = w.sample ? 0.56f : Mathf.Clamp(w.H / 0.5f, 0.7f, 2.2f) * 0.94f;
            w.swayAmp = 0.005f;
            w.Tiled(t, sc);
            float s = w.sample ? 0.55f : Mathf.Sqrt(sc);
            float area = w.L * w.H / (sc * sc);
            void Grow(float perM2, int max, float lie, float s0, float s1, float yMin, params string[] models)
            {
                int n = Mathf.Min(max, Mathf.RoundToInt(perM2 * area));
                for (int i = 0; i < n; i++)
                {
                    float u = w.R(0.03f, 0.97f) * w.L, y = w.R(yMin, 0.95f) * w.H;
                    w.Put(models[w.r.Next(models.Length)], u, y, w.R(s0, s1) * s, w.R(0, 360), lie, 0.001f);
                }
            }
            switch (type)
            {
                case Cork:
                    Grow(16, 26, 1f, 0.8f, 1.3f, 0.3f, "PcMoss1", "PcMoss2");
                    Grow(5, 8, 0.75f, 0.7f, 1f, 0.4f, "PcFrond");
                    break;
                case TreeFern:
                    Grow(12, 20, 0.7f, 0.8f, 1.2f, 0.35f, "PcFrond", "PcBloom");
                    Grow(18, 30, 1f, 0.8f, 1.3f, 0.2f, "PcMoss1", "PcMoss3");
                    break;
                case Ledges: Grow(8, 12, 0.35f, 0.7f, 1f, 0.3f, "PcTuft"); break;
                case Fig: Grow(150, 240, 0.9f, 0.8f, 1.3f, 0.12f, "PcFig", "PcFig", "PcHeart"); break;
                case JungleWall:
                    Grow(20, 34, 0.7f, 0.8f, 1.35f, 0.25f, "PcFrond", "PcBloom", "PcFrond");
                    Grow(50, 84, 0.85f, 0.8f, 1.2f, 0.2f, "PcFig", "PcHeart");
                    Grow(24, 40, 1f, 0.9f, 1.5f, 0.15f, "PcMoss1", "PcMoss2", "PcMoss3");
                    break;
                case Coconut: Grow(7, 12, 0.7f, 0.8f, 1.1f, 0.4f, "PcFrond", "PcBloom"); break;
                case LostCity:
                    Grow(44, 70, 0.9f, 0.8f, 1.2f, 0.3f, "PcFig", "PcHeart");
                    Grow(16, 26, 1f, 0.8f, 1.3f, 0.1f, "PcMoss1", "PcMoss2");
                    Grow(5, 8, 0.7f, 0.8f, 1.1f, 0.5f, "PcFrond");
                    break;
                case Termite: Grow(6, 10, 0.3f, 0.7f, 1f, 0.15f, "PcTuft"); break;
            }
        }
    }
}

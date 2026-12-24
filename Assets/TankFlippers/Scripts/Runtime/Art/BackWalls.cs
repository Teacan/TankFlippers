using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // The sculpted walls: one method each. Sizes are written for a 50 cm tall tank and multiplied by w.q.
    public static partial class BackArt
    {
        static void Sculpt(BackWall w, int type)
        {
            if (All[type].tile != null) { TerraWall(w, type); return; }
            switch (type)
            {
                case Rocks: RockWall(w); break;
                case Slate: SlateStack(w); break;
                case Basalt: BasaltColumns(w); break;
                case Canyon: RedCanyon(w); break;
                case Lava: LavaVent(w); break;
                case Roots: RootWall(w); break;
                case Forest: FloodedForest(w); break;
                case Branches: BranchTangle(w); break;
                case Bamboo: BambooGrove(w); break;
                case Moss: MossWall(w); break;
                case Plants: PlantWall(w); break;
                case Grass: GrassBank(w); break;
                case Waterfall: WaterfallCliff(w); break;
                case SandFall: SandFalls(w); break;
                case Reef: CoralReef(w); break;
                case Kelp: KelpForest(w); break;
                case Mangrove: MangroveRoots(w); break;
                case Temple: SunkenTemple(w); break;
                case Wreck: ShipwreckHull(w); break;
                case Ice: IceCave(w); break;
            }
        }

        // ------------------------------------------------------------------ shared
        static readonly Color32[] Greens = { C("7ed348"), C("5cb83a"), C("9be25a"), C("3f9a34") };
        static readonly Color32 MossHem = C("1f5a24");

        static int Cnt(BackWall w, float every, int min = 1) => Mathf.Max(min, Mathf.RoundToInt(w.L / (every * w.q)));
        static Color32 Gl(string h) => Mats.Glow(C(h));

        /// <summary>Domes on a jittered grid (0..1): boulders, moss cushions, corals' rock. `id` = which one is on top.</summary>
        static float Domes(BackWall w, float u, float y, float size, int k, out float id, float flatten = 0.8f)
        {
            float cell = size * w.q;
            int ci = Mathf.FloorToInt(u / cell), cj = Mathf.FloorToInt(y / cell);
            float best = 0;
            id = 0;
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                {
                    int gi = ci + a, gj = cj + b, s = w.seed + k;
                    float cx = (gi + 0.2f + 0.6f * Tex.Hash(gi, gj, s)) * cell, cy = (gj + 0.2f + 0.6f * Tex.Hash(gi, gj, s + 1)) * cell;
                    float r = cell * (0.6f + 0.45f * Tex.Hash(gi, gj, s + 2)), h = 0.5f + 0.5f * Tex.Hash(gi, gj, s + 3);
                    float dx = (u - cx) / r, dy = (y - cy) / (r * flatten), q = 1f - dx * dx - dy * dy;
                    if (q > 0)
                    {
                        float v = h * Mathf.Sqrt(q);
                        if (v > best) { best = v; id = Tex.Hash(gi, gj, s + 4); }
                    }
                }
            return best;
        }

        /// <summary>Tries `n` random spots and calls `put` wherever the wall has a ledge to stand on.</summary>
        static void OnLedges(BackWall w, int n, float from, float to, Action<float, float, Vector3, Vector3> put, float need = 0.42f)
        {
            for (int i = 0; i < n; i++)
            {
                float u = w.R(0.03f, 0.97f) * w.L, y = w.R(from, to);
                float t = Mathf.Min(to, w.Top(u) - 0.01f * w.q);
                y = w.Ledge(u, y, Mathf.Min(t, y + 0.16f * w.q), need);
                if (y < 0) continue;
                put(u, y, w.On(u, y), w.Nrm(u, y));
            }
        }

        static void MossOnLedges(BackWall w, int n, float from, float to, float size)
        {
            OnLedges(w, n, from, to, (u, y, p, nn) =>
            {
                float s = size * w.q * w.R(0.7f, 1.3f);
                var g = Flora.Pick(w.r, Greens);
                Flora.Cushion(w.solid, w.r, p - nn * (s * 0.2f), (nn + Vector3.up * 0.6f).normalized, s, s * 0.55f, g, MossHem);
                if (w.R() < 0.6f)
                    Flora.Tuft(w.leaf, w.r, p + nn * (s * 0.3f), Vector3.up, 5, s * 1.0f, s * 0.16f, 0.6f, Flora.Shade(g, 0.6f),
                        Flora.Shade(g, 1.1f), 0.5f, w.In(u) * 0.3f);
            });
        }

        /// <summary>Stones lying at the foot of a wall.</summary>
        static void FootRocks(BackWall w, float every, float size, Color32 top, Color32 low, float mossy = 0f)
        {
            int n = Cnt(w, every);
            for (int i = 0; i < n; i++)
            {
                float u = (i + w.R(0.15f, 0.85f)) / n * w.L, s = size * w.q * w.R(0.6f, 1.25f);
                if (u < s || u > w.L - s) continue;
                float bed = Bed(w), d = Mathf.Min(w.Dep(u, bed) + s * w.R(0.1f, 0.5f), w.maxD * 1.05f);
                Flora.Rock(w.solid, w.r, w.P(u, bed + s * 0.15f, d), new Vector3(s * 1.15f, s * 0.8f, s * 0.8f), w.R(0, 360),
                    Flora.Shade(top, w.R(0.85f, 1.1f)), low, 7, 0.24f, mossy, Greens[1]);
            }
        }

        /// <summary>About where the floor's surface is at the back glass.</summary>
        static float Bed(BackWall w) => Mathf.Clamp(w.H * 0.12f, 0.035f, 0.12f) * 1.25f;

        /// <summary>A limb laid out in wall space (u, y, depth), so it follows a bent back.</summary>
        static List<Vector3> Path(BackWall w, List<Vector3> uyd)
        {
            var o = new List<Vector3>(uyd.Count);
            foreach (var p in uyd) o.Add(w.P(Mathf.Clamp(p.x, 0.004f, w.L - 0.004f), p.y, Mathf.Clamp(p.z, 0.002f, w.maxD * 1.12f)));
            return o;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        // ------------------------------------------------------------------ stone
        /// <summary>Boulder beside boulder, three sizes, wedged into a dark wall up to `top`; moss on some.</summary>
        static void Boulders(BackWall w, Func<float, float> top, Color32[] cols, Color32 low, Color32 dark, float mossy)
        {
            float q = w.q;
            w.Relief((u, y) => 0.12f + 0.4f * Domes(w, u, y, 0.15f, 0, out _), u => Mathf.Max(0.02f, top(u) - 0.03f * q),
                (u, y, k, n, h) => n.y > 0.55f ? Mix(dark, Greens[1], mossy) : Mix(dark, low, k * 0.8f), 0.03f, true, dark);
            foreach (var pass in new[] { new Vector3(0.118f, 0.074f, 1f), new Vector3(0.082f, 0.044f, 0.8f),
                new Vector3(0.05f, 0.022f, 0.6f) })
            {
                float st = pass.x * q;
                int nu = Mathf.Min(110, Mathf.CeilToInt(w.L / st)), ny = Mathf.CeilToInt(w.H / (st * 0.78f));
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        float u = (i + 0.5f + (j & 1) * 0.5f + w.R(-0.22f, 0.22f)) * w.L / nu,
                            y = (j + 0.4f + w.R(-0.2f, 0.2f)) * st * 0.78f, s = pass.y * q * w.R(0.82f, 1.18f);
                        if (w.R() > pass.z || y > top(u) - s * 0.35f || y < Bed(w) * 0.3f) continue;
                        u = Mathf.Clamp(u, s * 1.06f, w.L - s * 1.06f);
                        float dp = Mathf.Min(s * 0.95f, w.maxD * 0.52f),
                            d = Mathf.Min(w.Dep(u, Mathf.Min(y, w.Top(u) - 0.02f * q)) + dp * w.R(0.1f, 0.45f), w.maxD * 1.04f - dp);
                        var c = Flora.Shade(Flora.Pick(w.r, cols), w.R(0.82f, 1.14f));
                        Flora.Rock(w.solid, w.r, w.P(u, y, d), new Vector3(s * w.R(1f, 1.25f), s * w.R(0.68f, 0.86f), dp), w.R(-22f, 22f),
                            c, low, s > 0.05f * q ? 9 : 7, 0.17f, w.R() < mossy ? w.R(0.55f, 1f) : 0f, Flora.Pick(w.r, Greens));
                    }
            }
        }

        static void RockWall(BackWall w)
        {
            int pal = Mathf.Abs(w.seed) % 3;
            Color32[] cols = pal == 0 ? new[] { C("b3a184"), C("9a8466"), C("c8b898"), C("8f8478") }
                : pal == 1 ? new[] { C("dca05c"), C("c27f42"), C("ecbf84"), C("b0683c") }
                : new[] { C("93a9bc"), C("7890a6"), C("b4c4d0"), C("8a94a8") };
            Color32 a = cols[0], low = pal == 0 ? C("4a3a2c")
                : pal == 1 ? C("5e2f1a")
                : C("2f3e52"), b = pal == 0 ? C("1c1612") : pal == 1 ? C("2c150c") : C("141c28");
            Boulders(w, u => w.H * Mathf.Clamp(0.6f + 0.42f * w.N(u, 0.3f, 0.2f, 9), 0.5f, 0.985f), cols, low, b, 0.4f);
            MossOnLedges(w, Cnt(w, 0.07f), 0.1f * w.H, w.H * 0.95f, 0.02f);
            OnLedges(w, Cnt(w, 0.14f), 0.2f * w.H, w.H * 0.9f, (u, y, p, n) =>
            {
                if (w.R() < 0.55f) Flora.Fern(w.leaf, w.r, p, Vector3.up + w.In(u) * 0.8f, 5, 0.075f * w.q, C("2a7a2e"), C("86dc4e"), 0.8f);
                else Flora.Rosette(w.leaf, w.r, p, Vector3.up + w.In(u) * 0.7f, 6, 0.05f * w.q, 0.024f * w.q, 0.45f, 0.4f, C("1f6a34"),
                    C("56b84a"), 0.6f);
            });
            FootRocks(w, 0.17f, 0.045f, a, low, 0.5f);
        }

        static void SlateStack(BackWall w)
        {
            float q = w.q;
            Color32 dark = C("12161d");
            Func<float, float> top = u => w.H * Mathf.Clamp(0.72f + 0.34f * w.N(u, 0.3f, 0.28f, 9), 0.6f, 0.97f);
            w.Relief((u, y) => 0.12f, top, (u, y, k, n, h) => dark, 0.06f, false, dark);
            Color32[] pal = { C("5a7494"), C("43566f"), C("7e96ae"), C("34425a"), C("5f7a74"), C("a4684a") };
            var slabs = new List<Vector4>(); // u0, u1, y1, depth
            float y0 = 0;
            int row = 0;
            float maxLen = w.In(0) == w.In(w.L) ? 0.3f : 0.14f;
            while (y0 < w.H)
            {
                float h = (w.R() < 0.3f ? w.R(0.032f, 0.046f) : w.R(0.014f, 0.026f)) * q, u = 0.003f;
                while (u < w.L - 0.012f)
                {
                    float l = Mathf.Min(w.R(0.09f, maxLen) * q, w.L - 0.003f - u);
                    if (w.L - 0.003f - (u + l) < 0.04f * q) l = w.L - 0.003f - u;
                    float uc = u + l * 0.5f, d = w.maxD * Mathf.Clamp(0.22f + 0.75f * w.N(uc, y0, 0.16f, 3) + w.R(-0.22f, 0.22f), 0.2f, 1f);
                    if (y0 + h < top(uc))
                    {
                        var c = Flora.Shade(w.R() < 0.16f ? pal[5] : pal[(int)(w.N(uc, y0, 0.2f, 5) * 4.99f)], w.R(0.84f, 1.14f));
                        var rot = w.Rot(uc) * Quaternion.Euler(0, w.R(-5f, 5f), w.R(-1.6f, 1.6f));
                        Flora.Block(w.solid, w.r, w.P(uc, y0 + h * 0.5f, d * 0.5f),
                            new Vector3(l * w.R(0.95f, 0.99f), h * 0.93f, d * w.R(0.96f, 1f)), rot, c, 0.16f, 1.35f, 0.4f);
                        slabs.Add(new Vector4(u, u + l, y0 + h, d));
                    }
                    u += l;
                }
                y0 += h;
                row++;
            }
            w.Shape((u, y) =>
            {
                foreach (var s in slabs) if (u >= s.x && u <= s.y && y < s.z) return s.w;
                return w.maxD * 0.1f;
            }, top, 0.02f);
            // moss and ferns out of the gaps
            foreach (var s in slabs)
                if (w.R() < 0.14f)
                {
                    float u = Mathf.Lerp(s.x, s.y, w.R(0.15f, 0.85f));
                    if (w.Dep(u, s.z + 0.01f * q) > s.w - 0.012f * q) continue;
                    var p = w.P(u, s.z, s.w - 0.008f * q);
                    var g = Flora.Pick(w.r, Greens);
                    if (w.R() < 0.72f)
                        Flora.Cushion(w.solid, w.r, p, Vector3.up + w.In(u) * 0.3f, 0.02f * q * w.R(0.7f, 1.4f), 0.011f * q, g, MossHem);
                    else Flora.Fern(w.leaf, w.r, p, Vector3.up + w.In(u), 4, 0.06f * q, C("2a7a2e"), C("86dc4e"), 0.8f);
                }
            // plates leaning at the foot
            for (int i = 0, n = Cnt(w, 0.3f); i < n; i++)
            {
                float u = (i + w.R(0.2f, 0.8f)) / n * w.L, hh = w.R(0.07f, 0.14f) * q, l = w.R(0.05f, 0.1f) * q;
                if (u < l || u > w.L - l) continue;
                Flora.Block(w.solid, w.r, w.P(u, Bed(w) + hh * 0.35f, w.maxD * 1.0f), new Vector3(l, hh, 0.014f * q),
                    w.Rot(u) * Quaternion.Euler(-24f, w.R(-20f, 20f), w.R(-16f, 16f)), Flora.Shade(pal[w.r.Next(5)], 1.1f), 0.5f, 1.25f,
                    0.6f);
            }
        }

        static void BasaltColumns(BackWall w)
        {
            float q = w.q, rad = 0.029f * q;
            Color32 dark = C("14161c");
            var cols = new List<Vector4>(); // u, depth, height, radius
            float wave(float u) => w.N(u, 0.2f, 0.34f, 3);
            for (int row = 0; row < 3; row++)
            {
                float d = Mathf.Lerp(rad * 0.95f, w.maxD - rad * 0.9f, row / 2f), b = row == 0 ? 0.95f : row == 1 ? 0.62f : 0.2f,
                    amp = row == 0 ? 0.3f : row == 1 ? 0.62f : 0.72f;
                for (float u = rad * (row == 1 ? 1.9f : 1.05f); u < w.L - rad; u += rad * 1.76f)
                {
                    float h = w.H * Mathf.Clamp(b + (wave(u) - 0.5f) * amp * 1.7f + w.R(-0.07f, 0.07f), 0.06f, 0.985f);
                    if (row == 2 && h < Bed(w) * 0.9f) continue;
                    cols.Add(new Vector4(u, d + w.R(-0.004f, 0.004f) * q, h, rad * w.R(0.96f, 1.04f)));
                }
            }
            foreach (var k in cols)
            {
                var tint = Mix(C("353c4e"), Mix(C("5c6a86"), C("76605a"), w.R()), w.R());
                tint = Flora.Shade(tint, 0.55f + 0.75f * k.y / w.maxD);
                float y = 0;
                float yaw = w.R(0, 60);
                while (y < k.z)
                {
                    float h = Mathf.Min(w.R(0.07f, 0.17f) * q, k.z - y);
                    if (k.z - (y + h) < 0.03f * q) h = k.z - y;
                    Hex(w.solid, w.P(k.x, y, k.y), h, k.w * w.R(0.93f, 1f), w.Rot(k.x) * Quaternion.Euler(0, yaw + w.R(-3f, 3f), 0),
                        Flora.Shade(tint, w.R(0.9f, 1.1f)), Flora.Shade(Mix(tint, C("a8b2c2"), 0.45f), 1.05f));
                    y += h;
                }
                if (w.R() < 0.3f && k.z < w.H * 0.94f)
                    Flora.Cushion(w.solid, w.r, w.P(k.x, k.z - 0.002f, k.y), Vector3.up, k.w * w.R(0.6f, 0.95f), 0.012f * q,
                        Flora.Pick(w.r, Greens), MossHem);
                else if (w.R() < 0.12f && k.z < w.H * 0.85f)
                    Flora.Tuft(w.leaf, w.r, w.P(k.x, k.z, k.y), Vector3.up, 8, 0.06f * q, 0.006f * q, 0.7f, C("3a7a2a"), C("b0e060"), 0.8f);
            }
            w.Shape((u, y) =>
            {
                float d = 0;
                foreach (var k in cols) if (k.z > y && Mathf.Abs(k.x - u) < k.w) d = Mathf.Max(d, k.y + k.w * 0.85f);
                return d;
            }, u => w.H * 0.97f, 0.02f);
            // the dark between them
            BackWall.Quad(w.solid, w.P(0.002f, 0, 0), w.P(w.L * 0.5f, 0, 0), w.P(w.L * 0.5f, w.H * 0.6f, 0), w.P(0.002f, w.H * 0.6f, 0),
                w.In(w.L * 0.25f), dark);
            BackWall.Quad(w.solid, w.P(w.L * 0.5f, 0, 0), w.P(w.L - 0.002f, 0, 0), w.P(w.L - 0.002f, w.H * 0.6f, 0),
                w.P(w.L * 0.5f, w.H * 0.6f, 0), w.In(w.L * 0.75f), dark);
            // broken drums at the foot
            for (int i = 0, n = Cnt(w, 0.34f); i < n; i++)
            {
                float u = (i + w.R(0.2f, 0.8f)) / n * w.L;
                if (u < 0.05f * q || u > w.L - 0.05f * q) continue;
                Hex(w.solid, w.P(u, Bed(w) + rad * 0.4f, w.maxD * 1.02f), w.R(0.05f, 0.09f) * q, rad * 0.95f,
                    w.Rot(u) * Quaternion.Euler(0, w.R(-40, 40), 82f), C("545e70"), C("8d97a8"));
            }
        }

        /// <summary>A six-sided drum, flat faces, a chamfered light top.</summary>
        static void Hex(MB mb, Vector3 at, float h, float rad, Quaternion rot, Color32 side, Color32 top)
        {
            var b = new Vector3[6];
            var t = new Vector3[6];
            var c = new Vector3[6];
            float ch = Mathf.Min(h * 0.2f, rad * 0.16f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                b[i] = at + rot * (o * rad);
                t[i] = at + rot * (o * rad + Vector3.up * (h - ch));
                c[i] = at + rot * (o * (rad - ch) + Vector3.up * h);
            }
            var up = rot * Vector3.up;
            int m = mb.Vert(at + rot * new Vector3(0, h, 0), up, Vector2.zero, top);
            int st = mb.VertCount;
            foreach (var p in c) mb.Vert(p, up, Vector2.zero, top);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                float a = (i + 0.5f) * Mathf.PI / 3f;
                var n = rot * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                BackWall.Quad(mb, b[i], b[j], t[j], t[i], n, Flora.Shade(side, 0.88f + 0.06f * (i % 3)));
                BackWall.Quad(mb, t[i], t[j], c[j], c[i], (n + up).normalized, Mix(side, top, 0.6f));
                mb.Tri(m, st + j, st + i);
            }
        }

        static void RedCanyon(BackWall w)
        {
            float q = w.q;
            Color32[] pal = { C("c2482c"), C("e58242"), C("a5382a"), C("f3c98a"), C("d8632f"), C("8c2c2c"), C("eda35c") };
            Color32 deep = C("3d1018");
            float Band(float u, float y) => y / (0.036f * q) + 1.6f * w.N(u, y * 0.2f, 0.4f, 2);
            w.Relief((u, y) =>
            {
                float f = Band(u, y);
                int i = Mathf.FloorToInt(f);
                f -= i;
                float d0 = Tex.Hash(i, 3, w.seed), d1 = Tex.Hash(i + 1, 3, w.seed),
                    lay = Mathf.Lerp(d0, d1, Smooth(0.72f, 1f, f)) - 0.35f * Mathf.Pow(Mathf.Abs(2f * f - 1f), 6f);
                float flute = w.N(u, y * 0.22f, 0.13f, 4), big = w.N(u, y * 0.4f, 0.4f, 5, 2);
                return Mathf.Clamp01(0.95f * big * 0.6f + 0.75f * Mathf.Pow(flute, 1.3f) + 0.2f * lay - 0.06f);
            }, u => w.H * Mathf.Clamp(0.7f + 0.4f * Smooth(0.35f, 0.62f, w.N(u, 0.3f, 0.22f, 9)), 0.6f, 0.98f), (u, y, k, n, h) =>
            {
                int i = Mathf.FloorToInt(Band(u, y));
                var c = pal[(int)(Tex.Hash(i, 9, w.seed) * 6.99f)];
                c = Mix(deep, c, 0.12f + k * 1.55f);
                return n.y > 0.55f ? Mix(c, C("ffd9a0"), (n.y - 0.55f) * 1.6f) : c;
            }, 0.02f, false, deep, 0.05f, 0.011f);
            // a stone arch and rounded boulders in front
            for (int a = 0, m = Mathf.Max(1, Mathf.FloorToInt(w.L / (1.1f * q))); a < m; a++)
            {
                float uc = w.L * (a + 0.3f) / m, span = Mathf.Min(0.15f * q, w.L * 0.2f), ht = Mathf.Min(0.24f * q, w.H * 0.55f);
                var pts = new List<Vector3>();
                var cc = new List<Color32>();
                var rr = new List<float>();
                for (int i = 0; i <= 14; i++)
                {
                    float t = i / 14f, s = Mathf.PI * t;
                    pts.Add(new Vector3(uc - Mathf.Cos(s) * span, Mathf.Sin(s) * ht + 0.004f,
                        w.maxD * (0.62f + 0.3f * Mathf.Sin(s * 0.5f + 0.6f))));
                    rr.Add(q * (0.026f + 0.016f * Mathf.Abs(Mathf.Cos(s)) + 0.005f * Mathf.Sin(i * 2.1f)));
                    cc.Add(pal[(int)(Tex.Hash(Mathf.RoundToInt(pts[i].y / (0.03f * q)), 9, w.seed) * 6.99f)]);
                }
                w.solid.Tube(Path(w, pts), rr, 9, pal[0], true, cc);
            }
            FootRocks(w, 0.16f, 0.04f, C("e08a4a"), C("5a1c18"));
            OnLedges(w, Cnt(w, 0.12f), 0.12f * w.H, w.H * 0.95f,
                (u, y, p, n) => Flora.Tuft(w.leaf, w.r, p, Vector3.up, 9, 0.055f * q, 0.005f * q, 0.7f, C("9a7a2a"), C("ffe07a"), 0.8f,
                    w.In(u) * 0.3f), 0.35f);
        }

        static void LavaVent(BackWall w)
        {
            float q = w.q;
            Color32 a = C("5e5468"), m = C("2c2632"), b = C("0a080c");
            // the cracks first: the rock next to them glows red
            var cracks = new List<List<Vector2>>();
            for (int i = 0, n = Cnt(w, 0.13f, 3); i < n; i++)
            {
                var c = new List<Vector2>();
                var p = new Vector2((i + w.R(0.1f, 0.9f)) / n * w.L, w.R(0.05f, 0.75f) * w.H);
                float an = w.R(0.9f, 2.2f);
                int st = 6 + w.r.Next(7);
                for (int s = 0; s < st; s++)
                {
                    c.Add(p);
                    an = Mathf.Clamp(an + w.R(-0.8f, 0.8f), 0.3f, 2.8f);
                    p += new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * (w.R(0.018f, 0.036f) * q);
                    p.x = Mathf.Clamp(p.x, 0.012f, w.L - 0.012f);
                }
                cracks.Add(c);
                if (st > 8)
                {
                    var c2 = new List<Vector2>();
                    p = c[3];
                    an = w.R() < 0.5f ? 0.3f : 2.8f;
                    for (int s = 0; s < 5; s++)
                    {
                        c2.Add(p);
                        an += w.R(-0.6f, 0.6f);
                        p += new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * (w.R(0.016f, 0.03f) * q);
                        p.x = Mathf.Clamp(p.x, 0.012f, w.L - 0.012f);
                    }
                    cracks.Add(c2);
                }
            }
            float Near(float u, float y)
            {
                float best = 9f;
                foreach (var c in cracks) foreach (var p in c)
                {
                    float d = (p.x - u) * (p.x - u) + (p.y - y) * (p.y - y);
                    if (d < best) best = d;
                }
                return Mathf.Sqrt(best);
            }
            w.Relief((u, y) => 0.62f * Domes(w, u, y, 0.12f, 0, out _, 1f) + 0.4f * (1f - Mathf.Abs(2f * w.N(u, y, 0.07f, 5) - 1f)) - 0.1f,
                u => w.H * Mathf.Clamp(0.55f + 0.5f * w.N(u, 0.3f, 0.2f, 9), 0.5f, 0.98f), (u, y, k, n, h) =>
                {
                    k += (h - 0.5f) * 0.2f;
                    var c = k < 0.35f ? Mix(b, m, k / 0.35f) : Mix(m, a, (k - 0.35f) / 0.5f);
                    float g = 1f - Near(u, y) / (0.045f * q);
                    if (g <= 0) return c;
                    var hot = Mix(c, C("a8300e"), g * 0.85f);
                    hot.a = (byte)(255 - 60 * g);
                    return hot;
                }, 0.027f, true, b);
            foreach (var c in cracks)
            {
                var pts = new List<Vector3>();
                var rad = new List<float>();
                var pt2 = new List<Vector3>();
                var rad2 = new List<float>();
                for (int i = 0; i < c.Count; i++)
                {
                    if (c[i].y > w.Top(c[i].x) - 0.01f * q) break;
                    float t = i / (float)(c.Count - 1), k = 0.35f + Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 0.95f, t));
                    pts.Add(w.On(c[i].x, c[i].y, 0.001f));
                    rad.Add(0.0062f * q * k);
                    pt2.Add(w.On(c[i].x, c[i].y, 0.0042f * q));
                    rad2.Add(0.0034f * q * k);
                }
                if (pts.Count < 3) continue;
                w.solid.Tube(pts, rad, 5, Gl("ff5a12"));
                w.solid.Tube(pt2, rad2, 5, Gl("ffc23a"));
            }
            // chimneys with a pool of lava on top, dripping down their sides
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(w.L / (0.62f * q))); i < n; i++)
            {
                float u = (i + (n == 1 ? 0.68f : w.R(0.3f, 0.7f))) / n * w.L, h = Mathf.Min(w.R(0.24f, 0.32f) * q, w.H * 0.62f),
                    r0 = Mathf.Min(0.078f * q, w.maxD * 0.6f), r1 = r0 * 0.42f, d = w.maxD * 0.62f;
                w.solid.Push(w.P(u, 0, d), w.Rot(u));
                for (int s = 0; s < 6; s++)
                {
                    float y0 = h * s / 6f, y1 = h * (s + 1) / 6f;
                    w.solid.Cylinder(new Vector3(w.R(-0.002f, 0.002f) * q, y0, 0), y1 - y0,
                        Mathf.Lerp(r0, r1, Mathf.Pow(s / 6f, 0.7f)) * w.R(1.02f, 1.12f),
                        Mathf.Lerp(r0, r1, Mathf.Pow((s + 1) / 6f, 0.7f)) * 0.98f, 9, Flora.Shade(C("584a52"), w.R(0.8f, 1.25f)), true);
                }
                w.solid.Torus(new Vector3(0, h, 0), r1 * 0.95f, r1 * 0.26f, 12, 6, C("4a3a3e"));
                w.solid.Disc(new Vector3(0, h + r1 * 0.06f, 0), r1 * 0.85f, 12, Vector3.up, Gl("ffb030"));
                for (int k = 0; k < 4; k++)
                {
                    float an = w.R(0.1f, 3.04f), len = w.R(0.3f, 0.85f);
                    var pts = new List<Vector3>();
                    var rad = new List<float>();
                    for (int s = 0; s <= 5; s++)
                    {
                        float t = s / 5f * len, rr = Mathf.Lerp(r1, r0, Mathf.Pow(t, 1.4f)) * 1.04f;
                        pts.Add(new Vector3(Mathf.Cos(an) * rr, h * (1f - t) + (s == 0 ? r1 * 0.12f : 0), Mathf.Sin(an) * rr));
                        rad.Add(0.007f * q * (s == 5 ? 1.3f : 1f));
                    }
                    w.solid.Tube(pts, rad, 5, Gl("ff7a1e"));
                    w.solid.Sphere(pts[5], 0.009f * q, Gl("ffa02a"), 5, 6);
                }
                w.solid.Pop();
                w.vents.Add(new Vector3(u, h + 0.01f * q, d));
            }
            FootRocks(w, 0.18f, 0.04f, C("56505e"), b);
        }

        // ------------------------------------------------------------------ wood
        static void Soil(BackWall w, float amount, Func<float, float> top, string light, string mid, string dark, string pebble)
        {
            Color32 a = C(light), m = C(mid), b = C(dark), pb = C(pebble);
            w.Relief((u, y) => amount * (0.45f + 0.55f * Domes(w, u, y, 0.09f, 0, out _) + 0.3f * (w.N(u, y, 0.05f, 3) - 0.5f)), top,
                (u, y, k, n, h) =>
                {
                    float s = w.N(u, y, 0.07f, 4), z = Mathf.Repeat(y / (0.13f * w.q) + 0.8f * w.N(u, y * 0.3f, 0.4f, 6), 1f);
                var c = Mix(b, m, k / amount * 1.1f);
                c = Mix(c, a, (s - 0.48f) * 3f);
                    return z < 0.22f ? Mix(c, b, 0.5f) : h > 0.965f ? pb : Flora.Shade(c, 0.86f + 0.28f * h);
                }, 0.019f, true, b);
        }

        static void RootWall(BackWall w)
        {
            float q = w.q;
            Soil(w, 0.34f, u => w.H * Mathf.Clamp(0.9f + 0.16f * w.N(u, 0.3f, 0.25f, 9), 0.86f, 0.985f), "7a4a26", "4a2c18", "140a06",
                "c0a27a");
            Color32[] cA = { C("b87a42"), C("d09a58"), C("9a6236"), C("e0b070") },
                cB = { C("5f3f27"), C("6f4a2c"), C("4d3220"), C("7a5636") };
            var perches = new List<Vector4>();
            void Root(float u, float y, float rad, float len, int depth, float lean)
            {
                var p = new List<Vector3>();
                int n = Mathf.Max(5, Mathf.RoundToInt(len / (0.045f * q)));
                int k = w.r.Next(4);
                float ph = w.R() * 6f, amp = w.R(0.3f, 0.9f);
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, rr = Mathf.Lerp(rad, rad * 0.35f, t);
                    p.Add(new Vector3(u, Mathf.Max(y, -0.01f),
                        w.Dep(u, Mathf.Max(0.001f, y)) + rr * (0.55f + 0.75f * Mathf.Max(0f, Mathf.Sin(t * 7f * amp + ph)))
                            + (depth > 1 ? w.maxD * 0.2f * Mathf.Sin(Mathf.PI * t) : 0f)));
                    if (y < 0) break;
                    if (depth > 0 && i > 1 && i < n - 1 && w.R() < 0.3f)
                        Root(u, y, rr * 0.6f, len * (1f - t) * w.R(0.5f, 0.9f), depth - 1, lean + (w.R() < 0.5f ? -0.8f : 0.8f));
                    if (depth > 0 && w.R() < 0.2f) perches.Add(new Vector4(p[i].x, p[i].y, p[i].z + rr * 0.4f, rr));
                    lean = Mathf.Clamp(lean + w.R(-0.45f, 0.45f), -1.3f, 1.3f);
                    u += Mathf.Sin(lean) * len / n;
                    y -= Mathf.Cos(lean) * len / n;
                    if (u < 0.02f * q || u > w.L - 0.02f * q) lean = -lean;
                }
                Flora.Limb(w.solid, Path(w, p), rad, rad * 0.35f, cA[k], cB[k], rad > 0.012f * q ? 8 : 6, 0.1f, w.r);
            }
            for (int i = 0, n = Cnt(w, 0.16f, 3); i < n; i++)
                Root((i + w.R(0.1f, 0.9f)) / n * w.L, w.H * w.R(0.93f, 1f), w.R(0.018f, 0.03f) * q, w.H * w.R(0.9f, 1.15f), 2,
                    w.R(-0.6f, 0.6f));
            for (int i = 0, n = Cnt(w, 0.07f, 4); i < n; i++)
                Root((i + w.R(0f, 1f)) / n * w.L, w.H * w.R(0.55f, 0.98f), w.R(0.006f, 0.012f) * q, w.H * w.R(0.35f, 0.8f), 1,
                    w.R(-1f, 1f));
            for (int i = 0, n = Cnt(w, 0.05f, 6); i < n; i++)
                Root(w.R(0.02f, 0.98f) * w.L, w.H * w.R(0.3f, 0.98f), w.R(0.0025f, 0.0045f) * q, w.H * w.R(0.12f, 0.35f), 0, w.R(-1f, 1f));
            int shroom = 0;
            foreach (var p in perches)
            {
                var at = w.P(p.x, p.y, p.z);
                var o = Vector3.up * 0.9f + w.In(p.x) * 0.7f;
                float t = w.R();
                if (t < 0.4f)
                    Flora.Cushion(w.solid, w.r, at - o * (p.w * 0.1f), o, 0.022f * q * w.R(0.7f, 1.2f), 0.013f * q, Flora.Pick(w.r, Greens),
                        MossHem);
                else if (t < 0.62f) Flora.Fern(w.leaf, w.r, at, o, 5, 0.065f * q, C("2a7a2e"), C("86dc4e"), 0.8f);
                else if (t < 0.8f && shroom++ < 2 + w.L / (0.3f * q)) for (int k = 0; k < 3; k++)
                    Flora.Mushroom(w.solid, at + w.Along(p.x) * (w.R(-0.02f, 0.02f) * q), o + w.Along(p.x) * w.R(-0.5f, 0.5f),
                        0.034f * q * w.R(0.6f, 1.15f), C("f4ead2"), C(k == 1 ? "f28a3a" : "e0453a"), C("fff6e0"), w.r);
            }
        }

        static void BranchTangle(BackWall w)
        {
            float q = w.q;
            Color32 a = C("7a5636"), b = C("1b120c"), m = C("46311f"), moss = C("4f9a34");
            // cork bark behind: deep upright furrows, moss in patches
            w.Relief((u, y) =>
            {
                float x = u / (0.052f * q) + 1.1f * w.N(u, y * 0.5f, 0.2f, 8) + 0.5f * Mathf.Sin(y / (0.05f * q)), f = Mathf.Repeat(x, 1f),
                    z = Mathf.Repeat(y / (0.11f * q) + 3.7f * Tex.Hash(Mathf.FloorToInt(x), 3, w.seed), 1f);
                return 0.1f + 0.34f * Mathf.Pow(Mathf.Sin(Mathf.PI * f), 0.6f) * (z < 0.1f ? 0.35f : 1f) + 0.1f * w.N(u, y, 0.03f, 3);
            },
                u => w.H * Mathf.Clamp(0.84f + 0.24f * w.N(u, 0.3f, 0.2f, 9), 0.8f, 0.985f), (u, y, k, n, h) =>
                {
                    k += (h - 0.5f) * 0.1f;
                    var c = k < 0.24f ? Mix(b, m, k / 0.24f) : Mix(m, a, (k - 0.24f) / 0.22f);
                    return w.N(u, y, 0.14f, 6) > 0.6f ? Mix(c, Flora.Shade(moss, 0.55f + k * 1.6f), 0.75f) : c;
                }, 0.0155f, true, b);
            Color32 l0 = C("a8743f"), l1 = C("f2d6a0");
            var tips = new List<Vector3>();
            var forks = new List<Vector3>();
            void Grow(float u, float y, float d, float an, float len, float rad, int gen)
            {
                var p = new List<Vector3> { new Vector3(u, y, d) };
                int n = 5 + gen * 2;
                float an0 = an;
                for (int i = 0; i < n; i++)
                {
                    an += w.R(-0.42f, 0.42f);
                    u += Mathf.Cos(an) * len / n;
                    y += Mathf.Sin(an) * len / n;
                    float rr = Mathf.Lerp(rad, rad * 0.45f, (i + 1f) / n);
                    if (u < 0.015f * q || u > w.L - 0.015f * q) an = Mathf.PI - an;
                    if (y < 0.02f || y > w.H * 0.97f) an = -an;
                    y = Mathf.Clamp(y, 0.01f, w.H * 0.98f);
                    d = Mathf.Clamp(d + w.R(-0.02f, 0.026f) * q, w.maxD * 0.42f + rr, w.maxD * 1.05f - rr);
                    p.Add(new Vector3(u, y, d));
                }
                Flora.Limb(w.solid, Path(w, p), rad, rad * 0.4f, Mix(l0, l1, 0.3f * (2 - gen)), Mix(l0, l1, 0.45f + 0.27f * (2 - gen)),
                    gen > 1 ? 9 : gen > 0 ? 7 : 5, 0.13f, w.r);
                tips.Add(p[n]);
                if (gen <= 0) return;
                for (int k = 0, kids = 3 + w.r.Next(2); k < kids; k++)
                {
                    int at = 1 + w.r.Next(n - 1);
                    forks.Add(new Vector3(p[at].x, p[at].y, p[at].z));
                    Grow(p[at].x, p[at].y, p[at].z, an0 + (k % 2 == 0 ? 1f : -1f) * w.R(0.5f, 1.2f), len * w.R(0.42f, 0.66f),
                        rad * w.R(0.42f, 0.58f), gen - 1);
                }
            }
            for (int i = 0, n = Mathf.Max(3, Cnt(w, 0.24f)); i < n; i++)
            {
                float u = (i + w.R(0.2f, 0.8f)) / n * w.L;
                bool down = i % 3 == 2;
                Grow(u, down ? w.H * 0.97f : 0.0f, w.maxD * 0.55f, down ? -w.R(0.9f, 2.2f)
                    : w.R(0.8f, 2.3f), Mathf.Min(w.H * 1.05f, 0.62f * q), w.R(0.018f, 0.026f) * q, 2);
            }
            foreach (var f in forks)
            {
                var at = w.P(f.x, f.y, Mathf.Min(f.z, w.maxD) + 0.004f * q);
                var up = Vector3.up + w.In(f.x) * 0.5f;
                var g = Flora.Pick(w.r, Greens);
                float t = w.R();
                if (t < 0.42f)
                {
                    Flora.Cushion(w.solid, w.r, at, up, 0.02f * q, 0.013f * q, g, MossHem);
                    Flora.Tuft(w.leaf, w.r, at + Vector3.up * (0.006f * q), Vector3.up, 6, 0.028f * q, 0.004f * q, 0.8f,
                        Flora.Shade(g, 0.6f), g, 0.6f);
                }
                else if (t < 0.62f)
                    Flora.Rosette(w.leaf, w.r, at, up, 7, 0.036f * q, 0.017f * q, 0.35f, 0.3f, C("1c5a38"), C("4fb08a"), 0.5f);
            }
        }

        static void FloodedForest(BackWall w)
        {
            float q = w.q;
            int n = Mathf.Max(2, Mathf.RoundToInt(w.L / (0.42f * q)));
            var tr = new List<Vector4>();
            for (int i = 0; i < n; i++)
            {
                float r0 = Mathf.Min(w.R(0.045f, 0.075f) * q, w.maxD * 0.46f);
                tr.Add(new Vector4((i + w.R(0.25f, 0.75f)) / n * w.L, r0 + 0.004f, r0, w.R() * 6f));
            }
            float Mud(float u) => Bed(w) * 0.85f + w.H * 0.1f * w.N(u, 0.3f, 0.2f, 9);
            Func<float, float, float> dep = (u, y) =>
            {
                float d = 0;
                foreach (var t in tr)
                {
                    float fl = t.z * (1f + 0.9f * Mathf.Exp(-y / (0.09f * w.H + 0.001f))), x = Mathf.Abs(u - t.x) / fl;
                    if (x < 1f) d = Mathf.Max(d, t.y + t.z * Mathf.Sqrt(1f - x * x));
                }
                return d;
            };
            // the bank they stand in
            w.Relief((u, y) => 0.6f + 0.4f * w.N(u, y, 0.12f, 2), Mud,
                (u, y, k, nn, h) => nn.y > 0.4f ? Mix(C("3a5a26"), C("7ab83e"), h) : Mix(C("20140c"), C("5a3c22"), k), 0.03f, true,
                C("1a100a"), 0.03f);
            foreach (var t in tr)
            {
                // a ridged trunk, flaring into buttress roots
                const int rings = 14, seg = 22;
                int st = w.solid.VertCount;
                int lob = 5 + w.r.Next(2);
                Color32 bark = Mix(C("8a5a34"), C("a87442"), w.R()), low = C("2a170d"), lich = C("8fae6a");
                var pos = new Vector3[rings + 1, seg + 1];
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float f = j / (float)rings, y = w.H * 0.995f * Mathf.Pow(f, 1.35f), a = i * Mathf.PI * 2f / seg,
                            fl = Mathf.Exp(-Mathf.Max(0f, y - Bed(w)) / (0.17f * w.H));
                        float rr =
                            t.z * (0.86f + 0.12f * Mathf.Sin(a * 9f + 1.7f * Mathf.Sin(f * 5f + t.w))
                                + fl * (0.2f + 1.9f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * lob * 0.5f + t.w)), 3f)));
                        float du = Mathf.Cos(a) * rr, dd = Mathf.Sin(a) * rr;
                        dd = Mathf.Max(dd, -t.y + 0.003f);
                        dd = Mathf.Min(dd, w.maxD * 1.12f - t.y);
                        du = Mathf.Clamp(du, -t.x + 0.003f, w.L - t.x - 0.003f);
                        pos[j, i] = w.P(t.x + du + 0.012f * q * Mathf.Sin(f * 4f + t.w), y, t.y + dd);
                    }
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i <= seg; i++)
                    {
                        var du = pos[j, (i + 1) % seg] - pos[j, (i + seg - 1) % seg];
                        var dv = pos[Mathf.Min(rings, j + 1), i] - pos[Mathf.Max(0, j - 1), i];
                        float a = i * Mathf.PI * 2f / seg, f = j / (float)rings;
                        float ridge = 0.5f + 0.5f * Mathf.Sin(a * 9f + 1.7f * Mathf.Sin(f * 5f + t.w));
                        var c = Mix(low, bark, 0.15f + 0.95f * ridge);
                        if (w.N(i * 0.03f * q, pos[j, i].y, 0.06f, 7) > 0.6f) c = Mix(c, lich, 0.6f);
                        if (j < 4) c = Mix(c, C("4c8a30"), 0.5f - j * 0.12f);
                        w.solid.Vert(pos[j, i], Vector3.Cross(dv, du).normalized, Vector2.zero, c);
                    }
                for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++)
                {
                    int a = st + j * (seg + 1) + i, b = a + seg + 1;
                    w.solid.Quad(a, b, b + 1, a + 1);
                }
            }
            w.Shape((u, y) => Mathf.Max(dep(u, y), y < Mud(u) ? w.maxD * 0.7f : 0f),
                u => Mathf.Max(dep(u, w.H * 0.5f) > 0 ? w.H * 0.98f : 0f, Mud(u)), 0.015f);
            // lianas from trunk to trunk and down
            for (int i = 0, m = Mathf.Max(3, n * 2); i < m; i++)
            {
                float u0 = w.R(0.02f, 0.98f) * w.L, u1 = Mathf.Clamp(u0 + w.R(-0.35f, 0.35f) * q, 0.01f, w.L - 0.01f), y0 = w.H * 0.99f,
                    y1 = i % 2 == 0 ? w.H * 0.97f : w.H * w.R(0.15f, 0.5f), sag = w.R(0.1f, 0.4f) * w.H;
                var p = new List<Vector3>();
                for (int k = 0; k <= 12; k++)
                {
                    float t = k / 12f;
                    p.Add(new Vector3(Mathf.Lerp(u0, u1, t), Mathf.Lerp(y0, y1, t) - sag * 4f * t * (1 - t),
                        w.maxD * (0.75f + 0.25f * Mathf.Sin(t * 5f + i))));
                }
                var pp = Path(w, p);
                Flora.Limb(w.solid, pp, 0.0045f * q, 0.0032f * q, C("5a7a34"), C("7aa844"), 5);
                for (int k = 1; k < 12; k++) if (w.R() < 0.75f)
                    for (int s = -1; s <= 1; s += 2)
                        Flora.Leaf(w.leaf, pp[k], w.Along(p[k].x) * s + Vector3.down * 0.5f + w.In(p[k].x) * 0.4f,
                            w.In(p[k].x) + Vector3.up * 0.4f, 0.034f * q * w.R(0.8f, 1.3f), 0.017f * q, 0.4f, C("2e7a30"), C("90dc50"),
                            0.45f, 3);
            }
            // plants perched on the bark, ferns on the bank
            foreach (var t in tr) for (int k = 0; k < 2; k++)
            {
                float y = w.H * w.R(0.35f, 0.85f);
                var at = w.P(t.x, y, t.y + t.z * 0.86f);
                var o = w.In(t.x) + Vector3.up * 0.9f;
                Flora.Rosette(w.leaf, w.r, at, o, 9, 0.06f * q, 0.012f * q, 0.42f, 0.35f, C("2e7a3a"), C("a6e85c"), 0.5f);
                Flora.Rosette(w.leaf, w.r, at + o * (0.008f * q), o, 5, 0.026f * q, 0.011f * q, 0.6f, 0.1f, C("d8325a"), C("ff7a8c"), 0.3f,
                    3);
            }
            for (int i = 0, m = Cnt(w, 0.1f, 4); i < m; i++)
            {
                float u = (i + w.R()) / m * w.L;
                if (dep(u, 0.03f) > 0) continue;
                Flora.Fern(w.leaf, w.r, w.P(u, Mud(u) * 0.96f, w.maxD * w.R(0.3f, 0.8f)), Vector3.up + w.In(u) * 0.5f, 5, 0.09f * q,
                    C("2a7a2e"), C("86dc4e"), 0.9f);
            }
        }

        static void BambooGrove(BackWall w)
        {
            float q = w.q;
            Color32[] g = { C("9ccf4a"), C("7ab63c"), C("c9d65a"), C("5f9e38"), C("e0cf6a") };
            for (int row = 0; row < 3; row++)
            {
                float d = w.maxD * (0.2f + 0.33f * row), step = (row == 2 ? 0.075f : 0.036f) * q;
                for (float u = step * w.R(0.3f, 0.7f) + 0.012f * q; u < w.L - 0.014f * q; u += step * w.R(0.8f, 1.35f))
                {
                    float rad = w.R(0.009f, 0.0145f) * q * (row == 2 ? 1.12f : 1f),
                        h = w.H * (row == 0 ? w.R(0.9f, 0.985f) : row == 1 ? w.R(0.6f, 0.98f) : w.R(0.25f, 0.9f));
                    var c = Flora.Shade(Flora.Pick(w.r, g), 0.6f + 0.22f * row + w.R(-0.05f, 0.05f));
                    float lean = w.R(-0.035f, 0.035f), y = 0, dd = d + w.R(-0.1f, 0.1f) * w.maxD;
                    bool first = true;
                    w.solid.Push(w.P(u, 0, dd), w.Rot(u) * Quaternion.Euler(0, w.R(0, 360), lean * 57f));
                    while (y < h - 0.004f)
                    {
                        float l = Mathf.Min(w.R(0.07f, 0.115f) * q, h - y);
                        if (h - y - l < 0.02f * q) l = h - y;
                        w.solid.Cylinder(new Vector3(0, y, 0), l, rad, rad * 0.93f, 9, Flora.Shade(c, w.R(0.93f, 1.07f)), false);
                        if (!first)
                        {
                            w.solid.Cylinder(new Vector3(0, y - 0.0028f * q, 0), 0.0056f * q, rad * 1.17f, rad * 1.17f, 9,
                                Mix(c, C("f6f2c8"), 0.55f), true);
                            w.solid.Cylinder(new Vector3(0, y - 0.008f * q, 0), 0.005f * q, rad * 1.0f, rad * 1.02f, 9,
                                Flora.Shade(c, 0.55f), false);
                        }
                        first = false;
                        y += l;
                    }
                    w.solid.Disc(new Vector3(0, h, 0), rad * 0.93f, 9, Vector3.up, C("f0e8b8"));
                    w.solid.Disc(new Vector3(0, h + 0.0006f, 0), rad * 0.62f, 9, Vector3.up, C("4a4a22"));
                    w.solid.Pop();
                    // sprays of narrow leaves
                    if (row > 0) for (int k = 0, m = 1 + w.r.Next(3); k < m; k++)
                    {
                        float yy = h * w.R(0.4f, 0.97f);
                        var at = w.P(u, yy, dd + rad);
                        int sd = w.R() < 0.5f ? -1 : 1;
                        for (int i = 0; i < 4; i++)
                            Flora.Leaf(w.leaf, at,
                                w.Along(u) * (sd * w.R(0.4f, 1f)) + w.In(u) * w.R(0.1f, 0.6f) + Vector3.up * w.R(-0.7f, 0.45f),
                                Vector3.up + w.In(u) * 0.7f, w.R(0.05f, 0.085f) * q, 0.011f * q, 0.55f, C("4a8a2c"), C("b8ec5e"), 0.8f, 3);
                    }
                }
            }
            w.Shape((u, y) => w.maxD * 0.55f, u => w.H * 0.95f, 0.06f);
            FootRocks(w, 0.11f, 0.03f, C("b4b8ae"), C("4a5048"), 0.35f);
            for (int i = 0, n = Cnt(w, 0.2f); i < n; i++)
            {
                float u = (i + w.R()) / n * w.L;
                w.solid.Push(w.P(u, Bed(w) * 0.8f, w.maxD), w.Rot(u) * Quaternion.Euler(w.R(-8, 8), 0, w.R(-8, 8)));
                for (int k = 0; k < 4; k++)
                    w.solid.Cone(new Vector3(0, k * 0.012f * q, 0), 0.03f * q, (0.014f - k * 0.0024f) * q, 8, k % 2 == 0 ? C("a8743c")
                        : C("d8b070"), false);
                w.solid.Pop();
            }
        }

        // ------------------------------------------------------------------ green
        static void MossWall(BackWall w)
        {
            float q = w.q;
            Color32[] g = { C("6cc23c"), C("48a838"), C("a8e64e"), C("2f8a42"), C("cdf060") };
            Color32 deep = C("0b2a14");
            w.Relief((u, y) => 0.16f + 0.34f * Domes(w, u, y, 0.16f, 0, out _, 0.92f) + 0.1f * w.N(u, y, 0.05f, 3),
                u => w.H * Mathf.Clamp(0.92f + 0.12f * w.N(u, 0.3f, 0.12f, 9), 0.88f, 0.99f),
                (u, y, k, n, h) => Mix(deep, C("245c26"), k * 1.2f + (h - 0.5f) * 0.3f), 0.03f, true, deep, 0.02f);
            // cushion next to cushion, big ones first, each its own green
            foreach (var pass in new[] { new Vector3(0.088f, 0.05f, 0.82f), new Vector3(0.056f, 0.03f, 0.75f),
                new Vector3(0.036f, 0.018f, 0.55f) })
            {
                float st = pass.x * q;
                int nu = Mathf.Min(130, Mathf.CeilToInt(w.L / st)), ny = Mathf.CeilToInt(w.H * 0.95f / st);
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < ny; j++)
                    {
                        float u = (i + 0.5f + w.R(-0.42f, 0.42f)) * w.L / nu, y = (j + 0.5f + w.R(-0.42f, 0.42f)) * w.H * 0.95f / ny;
                        float rad = pass.y * q * w.R(0.72f, 1.2f);
                        if (w.R() > pass.z || y > w.Top(u) - rad * 0.5f || y < Bed(w) * 0.6f || u < rad * 0.6f || u > w.L - rad * 0.6f)
                            continue;
                        Domes(w, u, y, 0.2f, 40, out float id, 1f);
                        var c = Flora.Shade(g[(int)(Mathf.Repeat(id * 5f + (w.R() < 0.3f ? w.R() * 5f : 0f), 4.99f))], w.R(0.86f, 1.12f));
                        var n = (w.Nrm(u, y) * 0.5f + w.In(u)).normalized;
                        var at = w.On(u, y, -0.004f * q);
                        float hh = rad * w.R(0.62f, 0.85f);
                        Flora.Cushion(w.solid, w.r, at, n, rad, hh, c, Mix(deep, c, 0.3f), rad > 0.035f * q ? 11 : 8);
                        for (int k = 0, m = rad > 0.03f * q ? 5 : 3; k < m; k++) // sprigs standing off it all round
                        {
                            float an = w.R(0, 6.28f), e = w.R(0.1f, 0.85f);
                            var o = (w.Along(u) * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an)) * e;
                            var root = at + o * rad + n * (hh * Mathf.Sqrt(1f - e * e) * 0.92f);
                            Flora.Tuft(w.leaf, w.r, root, (n + o * 0.8f + Vector3.up * 0.25f).normalized, 4, w.R(0.012f, 0.021f) * q,
                                0.0046f * q, 0.7f, Flora.Shade(c, 0.85f), Flora.Shade(c, 1.28f), 0.2f, n * 0.3f);
                        }
                        // long beards under the big ones, spore stalks on top of a few
                        if (rad > 0.04f * q && w.R() < 0.3f) for (int k = 0; k < 7; k++)
                            Flora.Blade(w.leaf, at + w.Along(u) * (w.R(-0.7f, 0.7f) * rad) + n * (hh * 0.4f) + Vector3.down * (rad * 0.5f),
                                Vector3.down, w.Along(u), w.R(0.035f, 0.075f) * q, 0.0066f * q, w.In(u) * (0.012f * q),
                                Flora.Shade(c, 0.6f), Flora.Shade(c, 1.1f), 0.8f);
                        if (w.R() < 0.07f) for (int k = 0; k < 6; k++)
                        {
                            var o = at + n * (hh * 0.8f) + w.Along(u) * (w.R(-0.4f, 0.4f) * rad);
                            var b = w.In(u) * (w.R(0.006f, 0.016f) * q);
                            float l = w.R(0.026f, 0.042f) * q;
                            Flora.Blade(w.leaf, o, Vector3.up, w.Along(u), l, 0.0026f * q, b, C("8a3a22"), C("d8603a"), 0.4f, 2);
                            w.leaf.Sphere(o + Vector3.up * (l * 0.88f) + b, 0.0052f * q, Flora.Loose(C("ff7a3a"), 0.4f), 4, 6);
                        }
                    }
            }
            // stones it hasn't swallowed yet
            for (int i = 0, n = Cnt(w, 0.3f); i < n; i++)
            {
                float u = (i + w.R(0.2f, 0.8f)) / n * w.L, y = w.H * w.R(0.2f, 0.7f), s = w.R(0.026f, 0.042f) * q;
                if (u < s || u > w.L - s) continue;
                Flora.Rock(w.solid, w.r, w.On(u, y, -s * 0.1f), new Vector3(s * 1.2f, s * 0.9f, s * 0.8f), w.R(0, 360), C("aab0b4"),
                    C("4c5458"));
            }
            OnLedges(w, Cnt(w, 0.24f), 0.2f * w.H, w.H * 0.9f, (u, y, p, n) =>
            {
                for (int k = 0; k < 3; k++)
                    Flora.Mushroom(w.solid, p + w.Along(u) * (w.R(-0.018f, 0.018f) * q),
                        Vector3.up + w.In(u) * 0.6f + w.Along(u) * w.R(-0.4f, 0.4f), 0.03f * q * w.R(0.6f, 1.1f), C("f6efdc"), C("e8b34a"),
                        C("fff4d0"), w.r);
            }, 0.3f);
        }

        static void PlantWall(BackWall w)
        {
            float q = w.q;
            Color32 deep = C("0c2a16");
            w.swayAmp = 0.009f * q;
            w.Relief((u, y) => 0.16f + 0.3f * Domes(w, u, y, 0.13f, 0, out _), u => w.H * 0.975f,
                (u, y, k, n, h) => Mix(deep, C("2c6a2c"), k * 1.6f + (h - 0.5f) * 0.3f), 0.03f, false, deep, 0.02f);
            float st = 0.046f * q;
            int nu = Mathf.Min(120, Mathf.Max(4, Mathf.RoundToInt(w.L / st))), ny = Mathf.Max(3, Mathf.RoundToInt(w.H * 0.95f / st));
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nu; i++)
                {
                    float u = Mathf.Clamp((i + 0.5f + w.R(-0.35f, 0.35f) + (j & 1) * 0.5f) / nu * w.L, 0.02f * q, w.L - 0.02f * q),
                        y = (j + 0.5f + w.R(-0.3f, 0.3f)) / ny * w.H * 0.95f;
                    if (y < Bed(w) * 0.7f) continue;
                    // one kind per patch
                    Domes(w, u, y, 0.19f, 40, out float id, 1f);
                    int kind = (int)(id * 6.99f);
                    if (w.R() < 0.1f) kind = w.r.Next(7);
                    var at = w.On(u, y);
                    var o = w.In(u) + Vector3.up * 0.55f;
                    float k = q * w.R(0.85f, 1.15f);
                    switch (kind)
                    {
                        case 0:
                            Flora.Rosette(w.leaf, w.r, at, o, 6, 0.056f * k, 0.036f * k, 0.36f, 0.25f, C("174d2a"), C("3f9e4a"), 0.4f);
                            if (w.R() < 0.16f)
                                Flora.Flower(w.leaf, at + o.normalized * (0.045f * k), w.In(u) + Vector3.up * 0.3f, 0.015f * k, 4,
                                    C("ffffff"), C("f0e070"), 0.3f);
                            break;
                        case 1:
                            Flora.Rosette(w.leaf, w.r, at, o, 7, 0.088f * k, 0.017f * k, 0.4f, 0.65f, C("2a7a34"), C("7ed04e"), 0.7f);
                            break;
                        case 2:
                            for (int s = 0; s < 3; s++)
                            {
                                var b = at + (w.Along(u) * w.R(-0.016f, 0.016f) + Vector3.up * w.R(-0.012f, 0.012f)) * q;
                                for (int t = 0; t < 3; t++)
                                    Flora.Rosette(w.leaf, w.r, b + (w.In(u) * 0.6f + Vector3.up * 0.8f) * (0.012f * k * t), o, 4,
                                        (0.03f - t * 0.005f) * k, 0.016f * k, 0.25f, 0.2f, C("8e1c34"), C(t == 2 ? "ff7a86" : "e2405c"),
                                        0.35f, 3);
                            }
                            break;
                        case 3:
                            Flora.Rosette(w.leaf, w.r, at, o, 8, 0.05f * k, 0.022f * k, 0.3f, 0.3f, C("4f9a2a"), C("c0ee5e"), 0.5f);
                            break;
                        case 4: Flora.Fern(w.leaf, w.r, at, o, 5, 0.085f * k, C("24702e"), C("6fcc4a"), 0.7f); break;
                        case 5:
                            Flora.Rosette(w.leaf, w.r, at, o, 7, 0.062f * k, 0.026f * k, 0.38f, 0.5f, C("5a2a5e"), C("c274c8"), 0.55f);
                            break;
                        default:
                            Flora.Tuft(w.leaf, w.r, at, o.normalized, 12, 0.06f * k, 0.0056f * k, 0.8f, C("3a8a2e"), C("9ee85c"), 0.7f,
                                w.In(u) * 0.2f);
                            break;
                    }
                }
        }

        static void GrassBank(BackWall w)
        {
            float q = w.q;
            const int steps = 4;
            float[] hh = { 0.27f, 0.47f, 0.65f, 0.8f }, dd = { 1f, 0.76f, 0.52f, 0.3f };
            w.swayAmp = 0.014f * q;
            float Hs(int i, float u) => w.H * (hh[i] + 0.09f * (w.N(u, i * 0.7f, 0.22f, 10 + i) - 0.5f));
            float Ds(int i, float u) => Mathf.Clamp01(dd[i] + 0.22f * (w.N(u, i * 0.9f, 0.16f, 20 + i) - 0.5f));
            float lip = 0.016f * q;
            w.Relief((u, y) =>
            {
                float d = 0;
                for (int i = 0; i < steps; i++)
                {
                    float t = Hs(i, u);
                    if (y < t)
                    {
                        d = Mathf.Max(d, Ds(i, u) * (y > t - lip ? 1f : 0.9f + 0.05f * Mathf.Sin(y / (0.02f * q) + 4f * w.N(u, y, 0.1f, 3)))
                            - 0.1f * Mathf.Clamp01((t - lip - y) / (0.12f * q)));
                    }
                }
                return d;
            }, u => Hs(steps - 1, u) + 0.002f, (u, y, k, n, h) =>
            {
                for (int i = 0; i < steps; i++)
                {
                    float t = Hs(i, u);
                    if (y < t + 0.004f * q && y > t - lip * (0.8f + 1.2f * w.N(u, 0.4f, 0.02f, 4, 2)))
                        return Mix(C("3f8a2a"), C("7cc63e"), h);
                }
                if (n.y > 0.5f) return C("4f9a30");
                float z = w.N(u, y * 2.4f, 0.12f, 6);
                var c = z > 0.56f ? C("a8733f") : z > 0.44f ? C("7d5230") : C("573620");
                return Mix(C("2c1a10"), c, 0.45f + k * 0.7f + (h - 0.5f) * 0.2f);
            }, 0.017f, false, C("2c1a10"), 0.02f, 0.011f);
            for (int i = 0; i < steps; i++)
            {
                float d1 = i + 1 < steps ? dd[i + 1] : 0.06f;
                for (float u = 0.008f * q; u < w.L - 0.008f * q; u += 0.0085f * q)
                {
                    float d = Mathf.Lerp(Ds(i, u), d1, Mathf.Pow(w.R(), 1.6f)) * w.maxD - 0.004f * q;
                    var at = w.P(u, Hs(i, u) - 0.004f * q, d);
                    float l = w.R(0.04f, 0.085f) * q * (i == steps - 1 ? 1.35f : 1f);
                    bool edge = d > w.maxD * (Ds(i, u) - 0.07f);
                    for (int k = 0; k < 3; k++)
                        Flora.Blade(w.leaf, at + w.Along(u) * (w.R(-0.006f, 0.006f) * q), Vector3.up,
                            w.Along(u) + w.In(u) * w.R(-0.7f, 0.7f), l * w.R(0.6f, 1f), 0.0062f * q,
                            (edge ? w.In(u) * w.R(0.3f, 0.9f) : w.In(u) * w.R(-0.2f, 0.4f)) * l + w.Along(u) * (w.R(-0.4f, 0.4f) * l),
                            C("2f7a26"), Flora.Shade(Mix(C("8ed84a"), C("d6ee6a"), w.R() * w.R()), w.R(0.86f, 1.05f)), 0.9f);
                    if (w.R() < 0.05f)
                    {
                        float fl = w.R(0.05f, 0.085f) * q;
                        var b = w.In(u) * (w.R(0f, 0.03f) * q) + w.Along(u) * (w.R(-0.02f, 0.02f) * q);
                        int f = w.r.Next(5);
                        Flora.Blade(w.leaf, at, Vector3.up, w.Along(u), fl, 0.003f * q, b, C("3f8a2a"), C("6ab83c"), 0.9f);
                        Flora.Flower(w.leaf, at + Vector3.up * (fl * 0.88f) + b, Vector3.up * 0.6f + w.In(u), w.R(0.011f, 0.016f) * q,
                            f < 3 ? 9 : 5, C(f < 3 ? "ffffff" : f == 3 ? "ffd23a" : "ff7ab8"), C(f == 3 ? "f09a20" : "ffc928"), 0.9f);
                    }
                }
            }
            // stones and root ends in the soil
            for (int i = 0, n = Cnt(w, 0.09f, 4); i < n; i++)
            {
                float u = (i + w.R(0.1f, 0.9f)) / n * w.L, y = w.R(0.1f, 0.62f) * w.H, s = w.R(0.01f, 0.02f) * q;
                if (u < s || u > w.L - s) continue;
                Flora.Rock(w.solid, w.r, w.On(u, y, -s * 0.15f), new Vector3(s * 1.2f, s * 0.9f, s * 0.8f), w.R(0, 360),
                    Flora.Pick(w.r, C("cfc6b4"), C("a89f90"), C("d8b48a")), C("5a5048"));
            }
            // the resident
            {
                float u = w.L * w.R(0.3f, 0.7f), y = Hs(0, u) * 0.62f;
                var o = w.On(u, y, -0.002f);
                var i = w.In(u);
                var a = w.Along(u);
                float s = 0.0125f * q;
                w.solid.Disc(o + i * 0.003f, s * 1.7f, 12, i, C("1c0f08"));
                var p = new List<Vector3> { o - i * s, o + i * (s * 2f) + Vector3.up * s,
                    o + i * (s * 3.6f) + Vector3.up * (s * 3f) + a * (s * 0.6f),
                    o + i * (s * 4f) + Vector3.up * (s * 5.4f) + a * (s * 1.6f) };
                w.solid.Tube(p, new[] { s, s * 1.06f, s, s * 0.95f }, 9, C("f08a94"), true,
                    new[] { C("d86a78"), C("f08a94"), C("ffc0b8"), C("f59aa2") });
                var hd = p[3];
                w.solid.Sphere(hd + Vector3.up * (s * 0.2f), s * 1.02f, C("f59aa2"), 7, 9);
                foreach (int e in new[] { -1, 1 })
                {
                    var ep = hd + Vector3.up * (s * 0.75f) + i * (s * 0.55f) + a * (e * s * 0.5f);
                    w.solid.Sphere(ep, s * 0.42f, C("ffffff"), 6, 8);
                    w.solid.Sphere(ep + (i + Vector3.up * 0.2f) * (s * 0.3f), s * 0.19f, C("16141c"), 5, 6);
                }
            }
        }

        // ------------------------------------------------------------------ falling things
        static void Pour(BackWall w, float u0, float y0, float y1, float width, bool sand)
        {
            float q = w.q;
            var f = new BackFall { sand = sand, width = width * 1.15f, inward = w.In(u0) };
            float st = 0.013f * q, d = w.Dep(u0, y0) + 0.004f * q, len = 0;
            var last = Vector3.zero;
            bool first = true;
            float drift = 0;
            for (float y = y0; y > y1 - st; y -= st)
            {
                // it follows the rock out over every ledge, then falls free until the rock comes out to meet it again
                float dr = 0;
                for (int k = -1; k <= 1; k++) dr = Mathf.Max(dr, w.Dep(u0 + k * width * 0.3f, Mathf.Max(y, 0.001f)));
                d = Mathf.Max(dr + 0.0055f * q, d - 0.0007f * q);
                d = Mathf.Min(d, w.maxD * 1.12f);
                float t = (y0 - y) / Mathf.Max(0.01f, y0 - y1),
                    ww = width * (sand ? Mathf.Lerp(0.62f, 0.95f, t) : Mathf.Lerp(0.72f, 1.12f, Mathf.Sqrt(t)))
                        * (0.94f + 0.12f * w.N(0.4f, y, 0.05f, 31));
                drift += (w.N(0.7f, y, 0.09f, 33) - 0.5f) * 0.0016f * q;
                float u = u0 + drift;
                var c = w.P(u, y, d + (sand ? 0.0035f : 0.0075f) * q);
                if (!first) len += (c - last).magnitude;
                last = c;
                first = false;
                f.c.Add(c);
                f.l.Add(w.P(u - ww * 0.5f, y, d));
                f.rr.Add(w.P(u + ww * 0.5f, y, d));
                f.v.Add(len);
                f.n.Add((w.In(u) + Vector3.up * 0.25f).normalized);
                if (y > y1) f.foot = w.P(u, y1, d);
                if (!sand && y > w.H * 0.88f) f.foot = w.P(u, y1, d);
            }
            if (f.c.Count > 2) w.falls.Add(f);
        }

        static void WaterfallCliff(BackWall w)
        {
            float q = w.q;
            Color32 a = C("93a08f"), m = C("56635c"), b = C("1b2422"), moss = C("7ed348"), mossD = C("2f8a2c");
            int nf = Mathf.Max(1, Mathf.RoundToInt(w.L / (1.3f * q)));
            var us = new float[nf];
            for (int i = 0; i < nf; i++) us[i] = (i + 0.5f + (nf == 1 ? 0.1f : w.R(-0.12f, 0.12f))) / nf * w.L;
            float up = w.sample ? 0f : Mathf.Min(0.24f * q, w.H * 0.55f), wd = 0.095f * q;
            float Crest(float u)
            {
                float k = 0;
                foreach (var c in us) k = Mathf.Max(k, Mathf.Exp(-Mathf.Pow((u - c) / (0.27f * q), 2f)));
                return k;
            }
            float Chan(float u)
            {
                float k = 0;
                foreach (var c in us) k = Mathf.Max(k, 1f - Smooth(wd * 0.42f, wd * 0.85f, Mathf.Abs(u - c)));
                return k;
            }
            Func<float, float> top = u =>
            {
                float c = Crest(u), bump = Domes(w, u, 0.03f * q, 0.11f, 50, out _);
                return w.H * (0.8f + 0.18f * c) + (up * c * (0.86f + 0.2f * bump) + 0.05f * w.H * bump * (1f - c))
                    - (w.sample ? 0 : 0.028f * q * Chan(u));
            };
            w.Relief((u, y) =>
            {
                // terraces: each step stands out at its top... and falls back above it
                float ch = Chan(u), t = y / Mathf.Max(0.01f, top(u)) * w.H / (0.115f * q) + 0.45f * w.N(u, 0.1f, 0.3f, 6),
                    f = Mathf.Repeat(t, 1f);
                float led = 1f - f;
                float bo = Domes(w, u, y, 0.12f, 0, out _),
                    r = 0.22f + 0.5f * bo + 0.28f * Smooth(0.02f, 0.9f, led < 0.15f ? 0f : 1f - led) + 0.16f * w.N(u, y, 0.05f, 5);
                float cas = 0.3f + 0.45f * Smooth(0.15f, 0.8f, f);
                return Mathf.Lerp(r, cas, ch) * (y > w.H ? 0.9f : 1f);
            }, top, (u, y, k, n, h) =>
            {
                k += (h - 0.5f) * 0.16f;
                var c = k < 0.38f ? Mix(b, m, k / 0.38f) : Mix(m, a, (k - 0.38f) / 0.45f);
                c = Mix(c, C("2f4a48"), Chan(u) * 0.55f);
                return n.y > 0.45f && Chan(u) < 0.6f ? Mix(c, h > 0.4f ? moss : mossD, (n.y - 0.45f) * 3.2f) : c;
            }, 0.026f, true, b);
            foreach (var u in us)
            {
                Pour(w, u, w.Top(u) - 0.004f * q, Mathf.Min(Bed(w), w.H * 0.3f), wd, false);
                // the pond it comes from: boulders round a gap
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++)
                {
                    float uu = u + s * (wd * (0.72f + k * 0.55f));
                    if (uu < 0.03f * q || uu > w.L - 0.03f * q) continue;
                    float sz = (0.036f - k * 0.008f) * q;
                    Flora.Rock(w.solid, w.r, w.P(uu, w.Top(uu) - sz * 0.25f, w.maxD * 0.42f),
                        new Vector3(sz * 1.1f, sz * 0.85f, Mathf.Min(sz, w.maxD * 0.4f)), w.R(0, 360), a, b, 7, 0.2f, 0.7f, moss);
                }
                // a crooked little pine on the edge
                if (!w.sample)
                {
                    float uu = Mathf.Clamp(u + (u > w.L * 0.5f ? -1f : 1f) * wd * 1.35f, 0.05f * q, w.L - 0.05f * q),
                        s = u > w.L * 0.5f ? -1f : 1f;
                    var p = new List<Vector3>();
                    float y = w.Top(uu) - 0.012f * q;
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f;
                        p.Add(new Vector3(uu + s * (0.02f * Mathf.Sin(t * 4f) + 0.045f * t) * q, y + 0.13f * t * q,
                            w.maxD * (0.4f + 0.3f * t)));
                    }
                    var pp = Path(w, p);
                    Flora.Limb(w.solid, pp, 0.0095f * q, 0.004f * q, C("6a4528"), C("8a5e38"), 7, 0.1f, w.r);
                    foreach (var k in new[] { 3, 4, 5 })
                    {
                        Flora.Cushion(w.solid, w.r, pp[k] + w.Along(uu) * (s * (k == 4 ? -0.03f : 0.015f) * q) + Vector3.up * (0.004f * q),
                            Vector3.up, (0.046f - (k - 3) * 0.007f) * q, 0.022f * q, C("5cb84a"), C("1d5a30"), 9);
                    }
                }
            }
            MossOnLedges(w, Cnt(w, 0.05f), 0.1f * w.H, w.H + up, 0.022f);
            OnLedges(w, Cnt(w, 0.09f), 0.3f * w.H, w.H + up, (u, y, p, n) =>
            {
                if (Chan(u) > 0.2f) return;
                float t = w.R();
                var o = Vector3.up + w.In(u) * 0.8f;
                if (t < 0.55f) Flora.Fern(w.leaf, w.r, p, o, 6, 0.08f * q, C("2a7a2e"), C("86dc4e"), 0.8f);
                else if (t < 0.8f)
                {
                    Flora.Rosette(w.leaf, w.r, p, o, 9, 0.052f * q, 0.012f * q, 0.42f, 0.35f, C("2e7a3a"), C("a6e85c"), 0.4f);
                    Flora.Rosette(w.leaf, w.r, p + o * (0.007f * q), o, 5, 0.024f * q, 0.011f * q, 0.6f, 0.1f, C("e0345a"), C("ff8a94"),
                        0.3f, 3);
                }
                else for (int k = 0; k < 8; k++)
                    Flora.Blade(w.leaf, p + w.Along(u) * (w.R(-0.02f, 0.02f) * q) + w.In(u) * (0.004f * q), Vector3.down, w.Along(u),
                        w.R(0.05f, 0.11f) * q, 0.007f * q, w.In(u) * (0.02f * q), C("2f7a2a"), C("a2e65a"), 0.8f);
            }, 0.35f);
            FootRocks(w, 0.17f, 0.045f, a, b, 0.4f);
        }

        static void SandFalls(BackWall w)
        {
            // u, y, width
            float q = w.q;
            Color32 a = C("f0be78"), m = C("bd7a42"), b = C("4a2415");
            int nf = Mathf.Max(2, Mathf.RoundToInt(w.L / (0.3f * q)));
            var fl = new List<Vector4>();
            for (int i = 0; i < nf; i++)
                fl.Add(new Vector4((i + 0.5f + w.R(-0.18f, 0.18f)) / nf * w.L, w.H * (i % 2 == 0 ? w.R(0.74f, 0.86f) : w.R(0.5f, 0.64f)),
                    w.R(0.032f, 0.055f) * q));
            float Ch(float u, float y)
            {
                float k = 0;
                foreach (var f in fl) if (y < f.y + 0.02f * q) k = Mathf.Max(k, 1f - Smooth(f.z * 0.6f, f.z * 1.3f, Mathf.Abs(u - f.x)));
                return k;
            }
            w.Relief((u, y) =>
            {
                float f = Mathf.Repeat(y / (0.14f * q) + 0.5f * w.N(u, 0.1f, 0.3f, 6), 1f),
                    r = 0.16f + 0.42f * Domes(w, u, y, 0.14f, 0, out _, 0.55f) + 0.36f * Smooth(0.25f, 0.85f, f) * (f > 0.93f ? 0.6f : 1f)
                        + 0.18f * w.N(u, y * 2f, 0.07f, 5);
                foreach (var s in fl)
                {
                    float x = (u - s.x) / (s.z * 0.75f), z = (y - s.y) / (s.z * 0.62f);
                    if (x * x + z * z < 1f) return 0.05f;
                }
                return Mathf.Lerp(r, 0.24f + 0.3f * Smooth(0.3f, 0.85f, f), Ch(u, y) * 0.8f);
            }, u => w.H * Mathf.Clamp(0.86f + 0.2f * w.N(u, 0.3f, 0.2f, 9), 0.8f, 0.985f), (u, y, k, n, h) =>
            {
                foreach (var s in fl)
                {
                    float x = (u - s.x) / (s.z * 0.8f), z = (y - s.y) / (s.z * 0.66f);
                    if (x * x + z * z < 1f) return C("2a130c");
                }
                float band = Mathf.Repeat(y / (0.045f * q) + 1.2f * w.N(u, y * 0.3f, 0.3f, 2), 1f);
                k += (h - 0.5f) * 0.14f;
                var c = k < 0.35f ? Mix(b, m, k / 0.35f) : Mix(m, a, (k - 0.35f) / 0.4f);
                if (band < 0.25f) c = Mix(c, C("a8502c"), 0.45f);
                return n.y > 0.5f ? Mix(c, C("ffe2a6"), (n.y - 0.5f) * 2.4f) : c;
            }, 0.024f, true, b, 0.04f, 0.018f);
            foreach (var f in fl)
            {
                float bed = Bed(w);
                Pour(w, f.x, f.y - f.z * 0.1f, bed + 0.018f * q, f.z, true);
                var at = w.falls[w.falls.Count - 1].foot;
                Flora.Cushion(w.solid, w.r, new Vector3(at.x, w.y0 + bed - 0.004f * q, at.z), Vector3.up, f.z * 1.9f, 0.03f * q,
                    C("fbe0a4"), C("e8c080"), 16);
                Flora.Cushion(w.solid, w.r, w.P(f.x, f.y - f.z * 0.42f, w.Dep(f.x, f.y - f.z * 0.9f) * 0.7f), Vector3.up, f.z * 0.72f,
                    f.z * 0.34f, C("f7dca2"), C("e0b878"));
            }
            OnLedges(w, Cnt(w, 0.1f), 0.15f * w.H, w.H * 0.95f, (u, y, p, n) =>
            {
                if (Ch(u, y) > 0.1f) return;
                if (w.R() < 0.5f)
                    Flora.Cushion(w.solid, w.r, p - n * (0.004f * q), Vector3.up + w.In(u) * 0.2f, w.R(0.018f, 0.034f) * q, 0.009f * q,
                        C("ffe6b0"), C("e0b878"));
                else Flora.Tuft(w.leaf, w.r, p, Vector3.up, 8, 0.055f * q, 0.0055f * q, 0.6f, C("5a8a3a"), C("cdea7a"), 0.8f,
                    w.In(u) * 0.3f);
            }, 0.45f);
            FootRocks(w, 0.2f, 0.038f, a, b);
        }

        // ------------------------------------------------------------------ sea
        static void CoralReef(BackWall w)
        {
            float q = w.q;
            Color32 deep = C("1a1030");
            Color32[] cr = { C("7a4a9a"), C("c45a92"), C("5a5a8a"), C("d8804a"), C("8a6a5a") };
            w.Relief((u, y) => 0.12f + 0.62f * Domes(w, u, y, 0.15f, 0, out _) + 0.22f * w.N(u, y, 0.05f, 5),
                u => w.H * Mathf.Clamp(0.66f + 0.34f * w.N(u, 0.3f, 0.24f, 9), 0.58f, 0.96f), (u, y, k, n, h) =>
                {
                float s = w.N(u, y, 0.08f, 3), s2 = w.N(u, y, 0.045f, 4);
                var c = s > 0.58f ? cr[1] : s > 0.5f ? cr[0] : s < 0.4f ? cr[2] : cr[4];
                if (s2 > 0.64f) c = cr[3];
                return Mix(deep, c, 0.15f + k * 1.25f + (h - 0.5f) * 0.2f);
            }, 0.024f, true, deep);
            Color32[] bright = { C("ff7ab0"), C("ffb03a"), C("b06aff"), C("40d8c8"), C("ff6a4a"), C("f8e04a"), C("7ae05a") };
            float st = 0.082f * q;
            int nu = Mathf.Min(90, Mathf.Max(4, Mathf.RoundToInt(w.L / st))), ny = Mathf.Max(3, Mathf.RoundToInt(w.H * 0.92f / st));
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nu; i++)
                {
                    float u = Mathf.Clamp((i + 0.5f + w.R(-0.4f, 0.4f) + (j & 1) * 0.5f) / nu * w.L, 0.035f * q, w.L - 0.035f * q),
                        y = (j + 0.5f + w.R(-0.35f, 0.35f)) / ny * w.H * 0.92f;
                    if (y < Bed(w) * 0.8f || y > w.Top(u) - 0.02f * q) continue;
                    var n = w.Nrm(u, y);
                    var at = w.On(u, y, -0.003f * q);
                    var o = (n + Vector3.up * 0.7f).normalized;
                    var c = Flora.Pick(w.r, bright);
                    float k = q * w.R(0.8f, 1.2f);
                    int t = w.r.Next(16);
                    if (t < 3) Flora.Brain(w.solid, w.r, at, o, 0.034f * k, c, Flora.Shade(c, 0.5f));
                    else if (t < 7) for (int s = 0; s < 3; s++)
                        Flora.Staghorn(w.solid, w.r, at + w.Along(u) * (w.R(-0.012f, 0.012f) * q), o + w.Along(u) * w.R(-0.7f, 0.7f),
                            0.026f * k, 0.0062f * k, c, Mix(c, C("ffffff"), 0.6f), 2);
                    else if (t < 9) Flora.Tubes(w.solid, w.r, at, o, 4, 0.06f * k, 0.0115f * k, c, Mix(c, C("ffffff"), 0.35f));
                    else if (t < 11) Flora.Fan(w.leaf, w.r, at, (Vector3.up + w.In(u) * 0.35f).normalized, w.Along(u), 0.085f * k, c, 0.6f);
                    else if (t < 13)
                        Flora.Anemone(w.solid, w.leaf, w.r, at, o, 0.036f * k, Flora.Shade(c, 0.8f), Flora.Shade(c, 0.85f),
                            Mix(c, C("fff6c0"), 0.75f), 0.55f);
                    else if (t < 14)
                    {
                        w.solid.Push(at + o * (0.022f * k),
                            Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.4f + n * 0.5f).normalized));
                        w.solid.Cylinder(new Vector3(0, -0.024f * k, 0), 0.024f * k, 0.008f * k, 0.016f * k, 8, Flora.Shade(c, 0.7f),
                            false);
                        w.solid.Cylinder(Vector3.zero, 0.007f * k, 0.03f * k, 0.044f * k, 13, Flora.Shade(c, 0.75f), true);
                        w.solid.Disc(new Vector3(0, 0.0074f * k, 0), 0.036f * k, 13, Vector3.up, Mix(c, C("ffffff"), 0.25f));
                        w.solid.Pop();
                    }
                    else if (t < 15) for (int s = 0; s < 6; s++)
                        Flora.Blade(w.leaf, at + w.Along(u) * (w.R(-0.012f, 0.012f) * q), o, w.Along(u), w.R(0.07f, 0.12f) * k, 0.0075f * k,
                            w.In(u) * (w.R(0f, 0.03f) * q) + w.Along(u) * (w.R(-0.03f, 0.03f) * q), Flora.Shade(c, 0.7f),
                            Mix(c, C("ffffff"), 0.3f), 0.9f, 4);
                    else Flora.Starfish(w.solid, at + n * (0.004f * q), n, 0.024f * k, C(w.R() < 0.5f ? "ff8a3a" : "4a9aff"), w.R() * 3f);
                }
        }

        static void KelpForest(BackWall w)
        {
            float q = w.q;
            Color32 a = C("8a7f98"), m = C("4c4260"), b = C("120f1e");
            w.swayAmp = 0.03f * q;
            w.reach = 0.6f;
            Boulders(w, u => w.H * Mathf.Clamp(0.1f + 0.36f * w.N(u, 0.3f, 0.24f, 9), 0.2f, 0.42f),
                new[] { a, m, C("a0587a"), C("6a7488") }, m, b, 0.15f);
            float step = 0.058f * q;
            for (float u = step * 0.6f; u < w.L - 0.02f * q; u += step * w.R(0.7f, 1.4f))
            {
                float y0 = w.Top(u) * w.R(0.4f, 0.8f), d0 = w.Dep(u, y0) * 0.9f, h = w.H * w.R(0.6f, 0.93f) - y0, ph = w.R() * 6f;
                int seg = Mathf.Max(5, Mathf.RoundToInt(h / (0.045f * q)));
                bool far = w.R() < 0.4f;
                Color32 s0 = C(far ? "2f4a1c" : "5a4a14"), s1 = C(far ? "5f8a2c" : "b8942a"), l0 = C(far ? "2f5a20" : "6a5a14"),
                    l1 = C(far ? "7fb03a" : "f0c83c");
                if (far) d0 *= 0.45f;
                Vector3 Pt(float t) => w.P(u + 0.02f * q * Mathf.Sin(t * 3f + ph), y0 + h * t, d0 + 0.012f * q * Mathf.Sin(t * 5f + ph));
                float Ww(float t) => Mathf.Pow(t, 1.3f);
                int st = w.leaf.VertCount;
                float sw = 0.0036f * q;
                var nn = (w.In(u) + Vector3.up * 0.5f).normalized;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    var c = Flora.Loose(Mix(s0, s1, t), Ww(t));
                    w.leaf.Vert(Pt(t) - w.Along(u) * sw, nn, Vector2.zero, c);
                    w.leaf.Vert(Pt(t) + w.Along(u) * sw, nn, Vector2.zero, c);
                }
                for (int i = 0; i < seg; i++)
                {
                    int k = st + i * 2;
                    w.leaf.Quad(k, k + 1, k + 3, k + 2);
                    w.leaf.Quad(k, k + 2, k + 3, k + 1);
                }
                for (int i = 1; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    int sd = (i & 1) == 0 ? 1 : -1;
                    var p = Pt(t);
                    var dir = w.Along(u) * (sd * w.R(0.5f, 1f)) + Vector3.up * w.R(0.35f, 1.5f) + w.In(u) * w.R(-0.1f, 0.6f);
                    w.leaf.Sphere(p + dir.normalized * (0.007f * q), new Vector3(0.0052f, 0.0068f, 0.0052f) * q, 5, 7,
                        Flora.Loose(l1, Ww(t)));
                    Flora.Leaf(w.leaf, p + dir.normalized * (0.012f * q), dir, w.In(u) + Vector3.up * 0.3f, w.R(0.06f, 0.125f) * q,
                        w.R(0.016f, 0.024f) * q, w.R(0.4f, 1.1f), Flora.Shade(l0, w.R(0.75f, 1.05f)), Flora.Shade(l1, w.R(0.85f, 1.1f)),
                        0.35f, 5, 0.3f, Ww(t) * 0.85f);
                }
            }
            for (int i = 0, n = Cnt(w, 0.13f, 3); i < n; i++)
            {
                float u = (i + w.R(0.15f, 0.85f)) / n * w.L, y = w.Top(u) * w.R(0.45f, 0.85f);
                if (y < Bed(w)) continue;
                var nn = w.Nrm(u, y);
                var at = w.On(u, y);
                int t = w.r.Next(4);
                if (t == 0) Flora.Starfish(w.solid, at + nn * (0.004f * q), nn, 0.03f * q, C("ff7a30"), w.R() * 3f);
                else if (t == 1)
                {
                    w.solid.Sphere(at, 0.014f * q, C("4a2a6a"), 7, 10);
                    for (int k = 0; k < 22; k++)
                    {
                        float z = 1f - 2f * (k + 0.5f) / 22f, an = k * 2.4f, r = Mathf.Sqrt(1 - z * z);
                        var dv = new Vector3(Mathf.Cos(an) * r, z, Mathf.Sin(an) * r);
                        if (Vector3.Dot(dv, nn) < -0.2f) continue;
                        w.solid.Push(at + dv * (0.012f * q), Quaternion.FromToRotation(Vector3.up, dv));
                        w.solid.Cone(Vector3.zero, 0.018f * q, 0.0022f * q, 5, C("8a5ac0"), false);
                        w.solid.Pop();
                    }
                }
                else Flora.Anemone(w.solid, w.leaf, w.r, at, nn + Vector3.up * 0.5f, 0.026f * q, C("a83a6a"), C("e86a90"), C("ffe0c0"),
                    0.2f);
            }
        }

        static void MangroveRoots(BackWall w)
        {
            float q = w.q;
            w.reach = 0.65f;
            Color32 r0 = C("c27a48"), r1 = C("6a3a22"), alg = C("5a7e26");
            w.Relief((u, y) => 0.5f + 0.5f * w.N(u, y, 0.12f, 2), u => Bed(w) * 0.95f + 0.09f * w.H * w.N(u, 0.3f, 0.18f, 9),
                (u, y, k, n, h) => n.y > 0.5f ? Mix(C("8a7048"), C("a88c5a"), h) : Mix(C("2c2013"), C("6a5232"), k), 0.03f, false,
                C("2c2013"), 0.03f);
            int hubs = Mathf.Max(1, Mathf.RoundToInt(w.L / (0.52f * q)));
            for (int hb = 0; hb < hubs; hb++)
            {
                float uh = (hb + 0.5f + w.R(-0.14f, 0.14f)) / hubs * w.L, dh = w.maxD * 0.42f, yh = w.H * w.R(0.7f, 0.82f),
                    span = Mathf.Min(0.3f * q, w.L / hubs * 0.62f);
                Flora.Limb(w.solid,
                    Path(w, new List<Vector3> { new Vector3(uh + 0.02f * q, w.H * 0.99f, dh), new Vector3(uh + 0.008f * q, w.H * 0.9f, dh),
                        new Vector3(uh, yh, dh) }), 0.034f * q, 0.03f * q, C("9a6a48"), r0, 11, 0.08f, w.r);
                w.solid.Sphere(w.P(uh, yh, dh), 0.034f * q, r0, 7, 10);
                int n = 11;
                for (int i = 0; i < n; i++)
                {
                    float s = (i + 0.5f + w.R(-0.3f, 0.3f)) / n * 2f - 1f, reach = span * s * w.R(0.8f, 1.15f),
                        dd = w.maxD * w.R(0.12f, 1f), ys = yh + w.R(-0.05f, 0.1f) * w.H, bul = w.R(0.5f, 0.8f),
                        rad = w.R(0.0085f, 0.0145f) * q;
                    var p = new List<Vector3>();
                    var col = new List<Color32>();
                    var rr = new List<float>();
                    for (int k = 0; k <= 11; k++)
                    {
                        float t = k / 11f, x = Mathf.Sin(t * Mathf.PI * 0.5f);
                        float y = ys * (1f - Mathf.Pow(t, 1f + bul * 1.6f));
                        p.Add(new Vector3(uh + reach * Mathf.Pow(x, 0.8f), y, Mathf.Lerp(dh, dd, x)));
                        rr.Add(Mathf.Lerp(rad, rad * 0.78f, t) * w.R(0.93f, 1.07f));
                        var c = Mix(r0, r1, t);
                        if (y < w.H * 0.4f) c = Mix(c, alg, 0.55f * (1f - y / (w.H * 0.4f)));
                        col.Add(c);
                    }
                    var pp = Path(w, p);
                    w.solid.Tube(pp, rr, 7, r0, true, col);
                    // a fork near the bottom
                    if (w.R() < 0.6f)
                    {
                        var f = p[7];
                        float e = f.x + (s < 0 ? -1f : 1f) * w.R(0.03f, 0.07f) * q;
                        Flora.Limb(w.solid,
                            Path(w, new List<Vector3> { f, new Vector3(Mathf.Lerp(f.x, e, 0.7f), f.y * 0.62f, f.z),
                                new Vector3(e, 0f, f.z) }), rad * 0.7f, rad * 0.5f, Mix(r0, r1, 0.7f), Mix(r1, alg, 0.4f), 6);
                    }
                    // oysters and sponges on its knee
                    for (int k = 6; k <= 9; k++) if (w.R() < 0.42f)
                        for (int o = 0; o < 3; o++)
                        {
                            float an = w.R(0, 6.28f);
                            var at = pp[k] + (w.In(p[k].x) * Mathf.Abs(Mathf.Cos(an)) + w.Along(p[k].x) * Mathf.Sin(an)) * (rr[k] * 0.9f)
                                + Vector3.up * (w.R(-0.012f, 0.012f) * q);
                            float z = w.R(0.007f, 0.012f) * q;
                            if (k == 6 && o == 0) w.solid.Sphere(at, z * 1.2f, C("ff8a3a"), 6, 8);
                            else Flora.Rock(w.solid, w.r, at, new Vector3(z * 1.3f, z * 0.8f, z), w.R(0, 360), C("e8e2d4"), C("6a6478"), 6,
                                0.35f);
                        }
                }
                // aerial roots on their way down, and leaves over the rim
                for (int i = 0; i < 4; i++)
                {
                    float u = uh + w.R(-1f, 1f) * span;
                    if (u < 0.01f || u > w.L - 0.01f) continue;
                    float y = w.H * w.R(0.35f, 0.7f), d = w.maxD * w.R(0.3f, 0.9f);
                    Flora.Limb(w.solid,
                        Path(w, new List<Vector3> { new Vector3(u, w.H * 0.985f, d), new Vector3(u + 0.006f * q, (w.H + y) * 0.5f, d),
                            new Vector3(u, y, d) }), 0.0052f * q, 0.0036f * q, C("8a5e40"), C("d8b478"), 6);
                }
                for (int i = 0; i < 7; i++)
                {
                    float u = Mathf.Clamp(uh + w.R(-1f, 1f) * span, 0.03f * q, w.L - 0.03f * q);
                    Flora.Rosette(w.leaf, w.r, w.P(u, w.H * w.R(0.86f, 0.97f), w.maxD * w.R(0.3f, 0.8f)),
                        w.In(u) + Vector3.up * w.R(-0.4f, 0.8f), 7, 0.055f * q, 0.024f * q, 0.35f, 0.35f, C("2a7038"), C("8ad84e"), 0.5f);
                }
            }
        }

        // ------------------------------------------------------------------ built by hands (or fins)
        static void SunkenTemple(BackWall w)
        {
            float q = w.q;
            Color32 dark = C("1a1712");
            Color32[] pal = { C("d8b878"), C("bd9a60"), C("a58a62"), C("e6cc94"), C("94a068") };
            int nn = Mathf.Max(1, Mathf.RoundToInt(w.L / (1.25f * q)));
            var niche = new List<float>();
            for (int i = 0; i < nn; i++) niche.Add((i + 0.5f) / nn * w.L);
            float nw = Mathf.Min(0.135f * q, w.L * 0.2f), nh = Mathf.Min(0.36f * q, w.H * 0.74f);
            Func<float, float> top = u => w.H * Mathf.Clamp(0.68f + 0.55f * (w.N(u, 0.3f, 0.2f, 9) - 0.35f), 0.55f, 0.97f);
            w.Relief((u, y) => 0.1f, u => w.H * 0.93f * (top(u) / w.H), (u, y, k, n, h) => dark, 0.08f, false, dark);
            bool InNiche(float u0, float u1, float y)
            {
                foreach (var c in niche) if (u1 > c - nw && u0 < c + nw && y < nh) return true;
                return false;
            }
            float y0 = 0;
            float maxLen = w.In(0) == w.In(w.L) ? 0.22f : 0.12f;
            var blocks = new List<Vector4>();
            while (y0 < w.H)
            {
                float h = w.R(0.06f, 0.085f) * q, u = 0.003f;
                while (u < w.L - 0.012f)
                {
                    // (a step past the edge: u = c + nw rounded back into the niche for ever)
                    float l = Mathf.Min(w.R(0.11f, maxLen) * q, w.L - 0.003f - u);
                    if (w.L - 0.003f - (u + l) < 0.05f * q) l = w.L - 0.003f - u;
                    foreach (var c in niche) if (u < c - nw - 0.001f && u + l > c - nw && y0 < nh) l = c - nw - u;
                    if (InNiche(u, u + 0.001f, y0))
                    {
                        foreach (var c in niche) if (u >= c - nw - 0.002f && u < c + nw + 0.0005f)
                        {
                            u = c + nw + 0.001f;
                            break;
                        }
                        continue;
                    }
                    float uc = u + l * 0.5f, d = w.maxD * (0.42f + w.R(-0.05f, 0.09f));
                    bool gone = w.R() < 0.045f;
                    if (y0 + h < top(uc) && !gone && l > 0.012f * q)
                    {
                        var c = Flora.Shade(Flora.Pick(w.r, pal), w.R(0.86f, 1.06f));
                        if (y0 < w.H * 0.25f) c = Mix(c, C("6a8a4a"), 0.3f);
                        Flora.Block(w.solid, w.r, w.P(uc, y0 + h * 0.5f, d * 0.5f), new Vector3(l * 0.965f, h * 0.94f, d),
                            w.Rot(uc) * Quaternion.Euler(0, w.R(-1.5f, 1.5f), w.R(-1f, 1f)), c, 0.09f, 1.2f, 0.5f);
                        blocks.Add(new Vector4(u, u + l, y0 + h, d));
                        if (w.R() < 0.3f && l > 0.1f * q) Glyph(w, uc, y0 + h * 0.5f, d, h * 0.36f, Flora.Shade(c, 0.62f));
                    }
                    u += l;
                }
                y0 += h;
            }
            foreach (var c in niche)
            {
                // frame, lintel, steps
                float d = w.maxD * 0.62f;
                var stone = C("ecd49c");
                int side = 0;
                foreach (int s in new[] { -1, 1 })
                {
                    float uu = c + s * (nw + 0.004f * q), hh = nh - 0.032f * q, cr = 0.026f * q;
                    w.solid.Push(w.P(uu, 0, d), w.Rot(uu));
                    w.solid.Cylinder(Vector3.zero, Bed(w) + 0.012f * q, cr * 1.5f, cr * 1.4f, 14, Flora.Shade(stone, 0.85f));
                    float y = Bed(w) + 0.012f * q;
                    int dr = 0;
                    while (y < hh)
                    {
                        float l = Mathf.Min(0.06f * q, hh - y);
                        w.solid.Cylinder(new Vector3((dr % 2 == 0 ? 0.0012f : -0.0014f) * q, y, 0), l * 0.965f, cr * 1.02f, cr, 12,
                            Flora.Shade(stone, dr % 2 == 0 ? 1f : 0.92f), true);
                        y += l;
                        dr++;
                    }
                    if (hh > nh * 0.7f)
                    {
                        w.solid.Cylinder(new Vector3(0, hh, 0), 0.016f * q, cr * 1.05f, cr * 1.5f, 14, stone);
                        w.solid.Box(new Vector3(0, hh + 0.022f * q, 0), new Vector3(cr * 3.2f, 0.012f * q, cr * 3f),
                            Flora.Shade(stone, 1.05f));
                    }
                    if (side++ == 1)
                    {
                        w.solid.Push(new Vector3(s * 0.05f * q, Bed(w) + cr * 0.6f, w.maxD * 0.5f), Quaternion.Euler(0, 24f * s, 86f));
                        w.solid.Cylinder(new Vector3(0, -0.04f * q, 0), 0.07f * q, cr, cr, 12, Flora.Shade(stone, 0.95f), true);
                        w.solid.Pop();
                    }
                    w.solid.Pop();
                }
                Flora.Block(w.solid, w.r, w.P(c, nh + 0.018f * q, d * 0.55f), new Vector3(nw * 2.3f, 0.04f * q, d * 1.1f),
                    w.Rot(c) * Quaternion.Euler(0, 0, -1.5f), stone, 0.12f, 1.15f, 0.5f);
                BackWall.Quad(w.solid, w.P(c - nw, 0, 0.004f), w.P(c + nw, 0, 0.004f), w.P(c + nw, nh, 0.004f), w.P(c - nw, nh, 0.004f),
                    w.In(c), C("241d18"));
                FishGod(w, c, nh, nw);
            }
            w.Shape((u, y) =>
            {
                foreach (var c in niche) if (Mathf.Abs(u - c) < nw && y < nh) return w.maxD * 0.55f;
                foreach (var b in blocks) if (u >= b.x && u <= b.y && y < b.z) return b.w;
                return w.maxD * 0.1f;
            }, top, 0.02f);
            // vines hanging over the edge, moss in the joints
            for (int i = 0, n = Cnt(w, 0.11f, 3); i < n; i++)
            {
                float u = (i + w.R(0.1f, 0.9f)) / n * w.L, t = top(u), len = w.R(0.08f, 0.3f) * q;
                var p = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                    p.Add(new Vector3(u + 0.014f * q * Mathf.Sin(k * 1.1f + i), t - 0.01f * q - len * k / 8f, w.maxD * 0.5f + 0.006f * q));
                foreach (var c in niche) if (Mathf.Abs(u - c) < nw * 1.3f && t - len < nh) { p = null; break; }
                if (p == null) continue;
                var pp = Path(w, p);
                Flora.Limb(w.solid, pp, 0.0034f * q, 0.002f * q, C("4a7a30"), C("7ab84a"), 5);
                for (int k = 0; k <= 8; k++) for (int s = -1; s <= 1; s += 2)
                    Flora.Leaf(w.leaf, pp[k], w.Along(u) * s + Vector3.down * 0.6f + w.In(u) * 0.3f, w.In(u) + Vector3.up * 0.3f,
                        0.026f * q * w.R(0.8f, 1.2f), 0.018f * q, 0.3f, C("2e7a30"), C("90dc50"), 0.35f, 3);
            }
            foreach (var b in blocks) if (w.R() < 0.16f)
            {
                float u = Mathf.Lerp(b.x, b.y, w.R(0.1f, 0.9f));
                if (w.Dep(u, b.z + 0.02f * q) > w.maxD * 0.2f) continue;
                Flora.Cushion(w.solid, w.r, w.P(u, b.z, b.w * 0.6f), Vector3.up + w.In(u) * 0.2f, 0.026f * q, 0.012f * q,
                    Flora.Pick(w.r, Greens), MossHem);
            }
            FootRocks(w, 0.2f, 0.034f, C("cdb98e"), C("4a4232"), 0.3f);
        }

        static void Glyph(BackWall w, float u, float y, float d, float s, Color32 c)
        {
            w.solid.Push(w.P(u, y, d + 0.0005f), w.Rot(u));
            int k = w.r.Next(4);
            float th = s * 0.13f;
            if (k == 0)
            {
                var p = new List<Vector3>();
                for (int i = 0; i <= 16; i++)
                {
                    float a = i * 0.72f, r = s * (0.14f + 0.05f * i);
                    p.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
                }
                Flora.Limb(w.solid, p, th, th, c, c, 5);
            }
            else if (k == 1)
            {
                w.solid.Sphere(Vector3.zero, new Vector3(s * 0.85f, s * 0.48f, th), 6, 12, c);
                w.solid.Push(new Vector3(-s * 1.05f, 0, 0), Quaternion.Euler(0, 0, 45));
                w.solid.Box(Vector3.zero, new Vector3(s * 0.55f, s * 0.55f, th * 1.4f), c);
                w.solid.Pop();
                w.solid.Sphere(new Vector3(s * 0.45f, s * 0.1f, th * 0.8f), s * 0.12f, Flora.Shade(c, 1.8f), 5, 7);
            }
            else if (k == 2) for (int i = -1; i <= 1; i++)
            {
                var p = new List<Vector3>();
                for (int j = 0; j <= 10; j++)
                    p.Add(new Vector3((j / 5f - 1f) * s * 1.6f, i * s * 0.55f + Mathf.Sin(j * 1.25f) * s * 0.17f, 0));
                Flora.Limb(w.solid, p, th * 0.9f, th * 0.9f, c, c, 5);
            }
            else
            {
                w.solid.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                w.solid.Torus(Vector3.zero, s * 0.72f, th, 16, 5, c);
                w.solid.Pop();
                w.solid.Sphere(Vector3.zero, new Vector3(s * 0.3f, s * 0.3f, th * 1.3f), 5, 8, c);
            }
            w.solid.Pop();
        }

        /// <summary>The idol in the temple: a fat stone fish with a crown, enormous eyes and nothing to say.</summary>
        static void FishGod(BackWall w, float u, float nh, float nw)
        {
            float s = Mathf.Min(nw * 0.86f, nh * 0.34f), md = Mathf.Min(1f, w.maxD * 0.62f / (s * 0.75f));
            Color32 st = C("a9b58c"), hi = C("cfd8a8"), lo = C("5e6a4a"), gold = C("f0c04a");
            var mb = w.solid;
            mb.Push(w.P(u, Bed(w), w.maxD * 0.42f), w.Rot(u), new Vector3(1, 1, md));
            mb.RoundBox(new Vector3(0, s * 0.16f, 0), new Vector3(s * 1.9f, s * 0.32f, s * 1.1f), s * 0.06f, C("8a7c5c"), 2);
            mb.RoundBox(new Vector3(0, s * 0.4f, 0), new Vector3(s * 1.5f, s * 0.2f, s * 0.95f), s * 0.05f, C("b5a47c"), 2);
            var c = new Vector3(0, s * 1.3f, 0);
            mb.Sphere(c, new Vector3(s * 0.84f, s * 0.86f, s * 0.62f), 14, 20, st);
            mb.Sphere(c + new Vector3(0, -s * 0.2f, s * 0.2f), new Vector3(s * 0.62f, s * 0.55f, s * 0.48f), 10, 16, hi);
            foreach (int e in new[] { -1, 1 })
            {
                float er = s * (e < 0 ? 0.33f : 0.27f);
                var ep = c + new Vector3(e * s * 0.36f, s * 0.34f, s * 0.42f);
                mb.Sphere(ep, er, C("f6f0da"), 10, 14);
                mb.Sphere(ep + new Vector3(e * er * 0.12f, -er * 0.05f, er * 0.62f), er * 0.52f, Gl("38e0c8"), 8, 12);
                mb.Sphere(ep + new Vector3(e * er * 0.14f, -er * 0.05f, er * 1.02f), er * 0.24f, C("10201e"), 6, 8);
                // heavy lids
                mb.Push(ep + new Vector3(0, er * 0.75f, er * 0.2f), Quaternion.Euler(0, 0, e * -16f));
                mb.RoundBox(Vector3.zero, new Vector3(er * 2.1f, er * 0.42f, er * 1.3f), er * 0.16f, lo, 2);
                mb.Pop();
                // ear fins
                for (int k = 0; k < 4; k++)
                {
                    mb.Push(c + new Vector3(e * s * 0.72f, s * (0.12f - k * 0.02f), -s * 0.05f),
                        Quaternion.Euler(0, 0, e * (-50f - k * 24f)));
                    mb.RoundBox(new Vector3(0, s * 0.26f, 0), new Vector3(s * 0.13f, s * 0.52f, s * 0.12f), s * 0.05f, k % 2 == 0 ? st : lo,
                        2);
                    mb.Pop();
                }
            }
            // "oh."
            mb.Push(c + new Vector3(0, -s * 0.3f, s * 0.6f), Quaternion.Euler(90, 0, 0));
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1.25f, 1f, 0.8f));
            mb.Torus(Vector3.zero, s * 0.2f, s * 0.085f, 16, 8, C("d88a6a"));
            mb.Pop();
            mb.Disc(new Vector3(0, 0.0f, 0), s * 0.2f, 14, Vector3.up, C("2a1a18"));
            mb.Pop();
            mb.Cylinder(c + new Vector3(0, s * 0.7f, 0), s * 0.2f, s * 0.42f, s * 0.46f, 14, gold, true);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + 0.22f;
                mb.Push(c + new Vector3(Mathf.Cos(a) * s * 0.44f, s * 0.88f, Mathf.Sin(a) * s * 0.44f));
                mb.Cone(Vector3.zero, s * 0.22f, s * 0.12f, 6, gold, false);
                mb.Sphere(new Vector3(0, s * 0.23f, 0), s * 0.045f, C("ff5a6a"), 5, 7);
                mb.Pop();
            }
            mb.Pop();
        }

        static void ShipwreckHull(BackWall w)
        {
            float q = w.q;
            Color32 dark = C("0f0c10");
            Color32[] pal = { C("8a5f3c"), C("76502f"), C("9c7048"), C("664428"), C("6f6a4a") };
            Func<float, float> top =
                u => w.H * Mathf.Clamp(0.86f + 0.1f * Mathf.Cos(u / w.L * 6.28f) + 0.12f * (w.N(u, 0.3f, 0.12f, 9) - 0.5f), 0.72f, 0.985f);
            float Prof(float y) => w.maxD * (0.36f + 0.4f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(y / w.H * 0.82f + 0.1f)));
            var holes = new List<Vector4>();
            holes.Add(new Vector4(w.L * 0.72f, w.H * 0.42f, 0.13f * q, 0.105f * q));
            for (float u = w.L * 0.72f + 1.3f * q; u < w.L - 0.2f * q; u += 1.3f * q)
                holes.Add(new Vector4(u, w.H * w.R(0.3f, 0.5f), 0.13f * q, 0.1f * q));
            for (float u = w.L * 0.72f - 1.3f * q; u > 0.2f * q; u -= 1.3f * q)
                holes.Add(new Vector4(u, w.H * w.R(0.3f, 0.5f), 0.11f * q, 0.1f * q));
            bool Hole(float u, float y, float g = 1f)
            {
                foreach (var h in holes)
                {
                    float x = (u - h.x) / (h.z * g), z = (y - h.y) / (h.w * g);
                    if (x * x + z * z < 1f) return true;
                }
                return false;
            }
            w.Relief((u, y) => 0.06f, top, (u, y, k, n, h) => dark, 0.08f, false, dark);
            float y0 = 0, maxLen = w.In(0) == w.In(w.L) ? 0.56f : 0.14f;
            int row = 0;
            // ribs
            for (float u = 0.06f * q; u < w.L - 0.03f * q; u += 0.12f * q)
            {
                var p = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                {
                    float y = top(u) * k / 8f;
                    p.Add(new Vector3(u, y, Prof(y) - 0.022f * q));
                }
                if (Hole(u, holes[0].y, 0.8f)) continue;
                Flora.Limb(w.solid, Path(w, p), 0.0125f * q, 0.0125f * q, C("5a3c24"), C("6e4c2e"), 6);
            }
            while (y0 < w.H)
            {
                float h = 0.046f * q * w.R(0.9f, 1.12f), u = 0.003f;
                float yc = y0 + h * 0.5f, tilt = Mathf.Atan2(Prof(y0 + h) - Prof(y0), h) * Mathf.Rad2Deg;
                while (u < w.L - 0.012f)
                {
                    float l = Mathf.Min(w.R(0.22f, maxLen) * q, w.L - 0.003f - u);
                    if (w.L - 0.003f - (u + l) < 0.05f * q) l = w.L - 0.003f - u;
                    var c = Flora.Shade(Flora.Pick(w.r, pal), w.R(0.82f, 1.1f));
                    if (y0 < w.H * 0.3f) c = Mix(c, C("4f7a4a"), 0.28f);
                    // cut the plank at the hole's edge
                    int parts = Mathf.Max(1, Mathf.CeilToInt(l / (0.03f * q)));
                    int from = -1;
                    for (int i = 0; i <= parts; i++)
                    {
                        float x = u + l * (i + 0.5f) / parts;
                        bool on = i < parts && !Hole(x, yc) && yc + h * 0.3f < top(x);
                        if (on && from < 0) from = i;
                        if (on || from < 0) continue;
                        float a = u + l * from / parts, b = u + l * i / parts;
                        if (from > 0) a -= w.R(0f, 0.02f) * q;
                        if (i < parts) b += w.R(0f, 0.02f) * q;
                        from = -1;
                        float m = (a + b) * 0.5f;
                        Flora.Block(w.solid, w.r, w.P(m, yc, Prof(yc) - 0.006f * q), new Vector3((b - a) * 0.988f, h * 0.93f, 0.017f * q),
                            w.Rot(m) * Quaternion.Euler(tilt, 0, w.R(-0.7f, 0.7f)), c, 0.1f, 1.2f, 0.55f);
                        foreach (float e in new[] { a + 0.012f * q, b - 0.012f * q }) if (b - a > 0.05f * q)
                            w.solid.Sphere(w.P(e, yc, Prof(yc) + 0.0025f * q), 0.0032f * q, C("35302e"), 4, 6);
                    }
                    u += l;
                }
                y0 += h;
                row++;
            }
            // two wales with a gold line, the name nobody can read any more
            foreach (float k in new[] { 0.7f, 0.16f })
            {
                float y = w.H * k;
                var p = new List<Vector3>();
                int n = Mathf.Max(4, Mathf.RoundToInt(w.L / (0.05f * q)));
                void Flush(float rad, float up, Color32 c)
                {
                    if (p.Count > 1)
                    {
                        var pts = new List<Vector3>();
                        foreach (var v in p) pts.Add(new Vector3(v.x, v.y + up, v.z + (up != 0 ? 0.006f * q : 0)));
                        Flora.Limb(w.solid, Path(w, pts), rad, rad, c, c, 6);
                    }
                }
                for (int i = 0; i <= n + 1; i++)
                {
                    float u = Mathf.Min(w.L * i / n, w.L);
                    if (i <= n && !Hole(u, y, 1.1f) && y < top(u) - 0.02f * q)
                    {
                        p.Add(new Vector3(u, y, Prof(y) + 0.004f * q));
                        continue;
                    }
                    Flush(0.0135f * q, 0, C("5e3a22"));
                    if (k > 0.5f) Flush(0.0045f * q, 0.012f * q, C("e8b83e"));
                    p.Clear();
                }
            }
            // portholes
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(w.L / (0.4f * q))); i < n; i++)
            {
                float u = (i + 0.4f) / n * w.L, y = w.H * 0.5f, r = 0.036f * q;
                if (Hole(u, y, 1.35f) || u < r * 1.4f || u > w.L - r * 1.4f) continue;
                w.solid.Push(w.P(u, y, Prof(y) + 0.004f * q), w.Rot(u) * Quaternion.Euler(90, 0, 0));
                w.solid.Torus(Vector3.zero, r, r * 0.24f, 20, 8, C("d8a03c"));
                w.solid.Disc(new Vector3(0, r * 0.05f, 0), r * 0.95f, 18, Vector3.up, C("17303c"));
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    w.solid.Sphere(new Vector3(Mathf.Cos(a) * r, r * 0.22f, Mathf.Sin(a) * r), r * 0.11f, C("8a6424"), 5, 6);
                }
                w.solid.Pop();
                foreach (int e in new[] { -1, 1 })
                {
                    var ep = w.P(u + e * r * 0.34f, y - r * 0.1f, Prof(y) + 0.0085f * q);
                    if (i % 2 == 0)
                    {
                        w.solid.Sphere(ep, r * 0.24f, C("fff6d0"), 6, 8);
                        w.solid.Sphere(ep + w.In(u) * (r * 0.16f) + w.Along(u) * (r * 0.06f), r * 0.12f, C("14121a"), 5, 6);
                    }
                }
            }
            // anchor on its chain
            {
                float u = Mathf.Min(w.L * 0.12f, 0.16f * q) + 0.02f * q, y1 = w.H * 0.68f, d = Prof(y1) + 0.018f * q, ys = w.H * 0.3f;
                int k = 0;
                Color32 iron = C("4e545e"), rust = C("9a5630");
                for (float y = y1; y > ys + 0.02f * q; y -= 0.0165f * q, k++)
                {
                    w.solid.Push(w.P(u, y, d), w.Rot(u) * Quaternion.Euler(0, k % 2 == 0 ? 0 : 90, 0) * Quaternion.Euler(90, 0, 0));
                    w.solid.Push(Vector3.zero, Quaternion.identity, new Vector3(0.72f, 1f, 1.1f));
                    w.solid.Torus(Vector3.zero, 0.0092f * q, 0.0026f * q, 10, 5, k % 3 == 0 ? rust : iron);
                    w.solid.Pop();
                    w.solid.Pop();
                }
                float s = 0.075f * q;
                w.solid.Push(w.P(u, ys, d), w.Rot(u) * Quaternion.Euler(0, 0, 7f));
                w.solid.Cylinder(new Vector3(0, -s * 1.5f, 0), s * 1.5f, s * 0.1f, s * 0.085f, 8, iron);
                w.solid.RoundBox(new Vector3(0, -s * 0.2f, 0), new Vector3(s * 0.95f, s * 0.13f, s * 0.13f), s * 0.04f, rust, 1);
                var arc = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = Mathf.PI * (1.08f + 0.84f * i / 10f);
                    arc.Add(new Vector3(Mathf.Cos(a) * s * 0.78f, -s * 0.72f + Mathf.Sin(a) * s * 0.8f, 0));
                }
                Flora.Limb(w.solid, arc, s * 0.1f, s * 0.1f, iron, iron, 8);
                foreach (int e in new[] { 0, 10 })
                {
                    w.solid.Push(arc[e], Quaternion.Euler(0, 0, e == 0 ? 24f : -24f));
                    w.solid.Cone(new Vector3(0, -s * 0.05f, 0), s * 0.38f, s * 0.2f, 6, rust);
                    w.solid.Pop();
                }
                w.solid.Pop();
            }
            w.Shape((u, y) => Hole(u, y) ? w.maxD * 0.1f : Prof(y), top, 0.025f);
            // barnacles, weed, and somebody at home in the big hole
            for (int i = 0, n = Cnt(w, 0.035f, 8); i < n; i++)
            {
                float u = w.R(0.02f, 0.98f) * w.L, y = w.H * w.R(0.1f, 0.55f);
                if (Hole(u, y, 1.05f)) continue;
                float s = w.R(0.005f, 0.0095f) * q;
                w.solid.Push(w.P(u, y, Prof(y) + 0.002f * q), w.Rot(u) * Quaternion.Euler(90 + w.R(-12, 12), 0, 0));
                w.solid.Cylinder(Vector3.zero, s, s, s * 0.55f, 7, C("e8e2d2"), false);
                w.solid.Disc(new Vector3(0, s * 0.92f, 0), s * 0.5f, 7, Vector3.up, C("4a4048"));
                w.solid.Pop();
            }
            for (int i = 0, n = Cnt(w, 0.08f, 4); i < n; i++)
            {
                float u = (i + w.R()) / n * w.L, y = w.H * 0.7f;
                if (Hole(u, y - 0.06f * q, 1.1f)) continue;
                for (int k = 0; k < 5; k++)
                    Flora.Blade(w.leaf, w.P(Mathf.Clamp(u + w.R(-0.014f, 0.014f) * q, 0.004f, w.L - 0.004f), y - 0.004f * q,
                        Prof(y) + 0.012f * q), Vector3.down, w.Along(u), w.R(0.05f, 0.13f) * q, 0.009f * q, w.In(u) * (0.014f * q),
                        C("2f6a34"), C("8ec850"), 0.8f, 4);
            }
            {
                var h = holes[0];
                float s = 0.026f * q;
                foreach (int e in new[] { -1, 1 })
                {
                    var ep = w.P(h.x + e * s * 1.15f, h.y - 0.01f * q, w.maxD * 0.1f + s);
                    w.solid.Sphere(ep, s, Gl("ffe9a0"), 9, 12);
                    w.solid.Sphere(ep + w.In(h.x) * (s * 0.72f), s * 0.42f, C("120e16"), 7, 9);
                }
                var body = C("c0496a");
                w.solid.Sphere(w.P(h.x, h.y - 0.045f * q, 0.02f * q), new Vector3(0.07f, 0.045f, 0.02f) * q, 8, 14, body);
                foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 2; k++)
                {
                    var p = new List<Vector3>();
                    for (int i = 0; i <= 7; i++)
                    {
                        float t = i / 7f;
                        p.Add(new Vector3(h.x + e * (0.03f + 0.05f * k + 0.075f * t) * q,
                            h.y - 0.05f * q - 0.075f * q * Mathf.Sin(t * 2.6f) + 0.05f * q * t * k,
                            Mathf.Lerp(0.02f * q, Prof(h.y) + 0.014f * q, Mathf.Sqrt(t))));
                    }
                    Flora.Limb(w.solid, Path(w, p), 0.0125f * q, 0.004f * q, body, C("ff9aa8"), 8);
                }
            }
        }

        static void IceCave(BackWall w)
        {
            float q = w.q;
            Color32 a = C("eafbff"), m = C("74c8f4"), b = C("2370cc"), deep = C("0d2a6a");
            w.Relief((u, y) =>
                0.04f + 0.72f * Mathf.Max(Domes(w, u, y * 0.45f, 0.13f, 0, out _, 1f), 0.7f * Domes(w, u, y * 0.45f, 0.07f, 30, out _, 1f))
                    + 0.24f * (1f - Mathf.Abs(2f * w.N(u, y, 0.09f, 5, 2) - 1f)),
                u => w.H * Mathf.Clamp(0.92f + 0.12f * w.N(u, 0.3f, 0.2f, 9), 0.88f, 0.99f), (u, y, k, n, h) =>
                {
                k = k * 1.05f + (h - 0.5f) * 0.26f;
                var c = k < 0.28f ? Mix(deep, b, k / 0.28f) : k < 0.6f ? Mix(b, m, (k - 0.28f) / 0.32f) : Mix(m, a, (k - 0.6f) / 0.3f);
                if (n.y > 0.5f) c = C("ffffff");
                c.a = (byte)(255 - 26 * Mathf.Clamp01(1f - k));
                return c;
            }, 0.036f, true, deep, 0.05f, 0.05f);
            for (int i = 0, n = Cnt(w, 0.03f, 6); i < n; i++)
            {
                float u = (i + w.R()) / n * w.L, len = Mathf.Min(w.R(0.04f, 0.16f) * q * (0.5f + w.N(u, 0.1f, 0.2f, 12)), w.H * 0.4f),
                    rad = 0.0085f * q + len * 0.05f;
                if (u < rad || u > w.L - rad) continue;
                float d = Mathf.Clamp(w.maxD * w.R(0.25f, 0.95f), rad, w.maxD), y = w.H * 0.985f;
                var p = new List<Vector3>();
                var rr = new List<float>();
                var cc = new List<Color32>();
                for (int k = 0; k <= 5; k++)
                {
                    float t = k / 5f;
                    p.Add(w.P(u, y - len * t, d));
                    rr.Add(Mathf.Max(0.0004f, rad * Mathf.Pow(1f - t, 0.8f) * (1f + 0.1f * Mathf.Sin(k * 2.6f))));
                    cc.Add(Mix(a, m, t * 0.8f));
                }
                w.solid.Tube(p, rr, 7, a, true, cc);
            }
            // a frozen shelf they hang from, crystals growing at the foot
            for (int i = 0, n = Cnt(w, 0.12f, 3); i < n; i++)
            {
                float u = (i + 0.5f) / n * w.L;
                Flora.Rock(w.solid, w.r, w.P(u, w.H * 0.965f, w.maxD * 0.5f), new Vector3(w.L / n * 0.56f, 0.02f * q, w.maxD * 0.5f),
                    w.R(-8, 8), a, m, 8, 0.16f);
            }
            for (int i = 0, n = Cnt(w, 0.17f, 2); i < n; i++)
            {
                float u = (i + w.R(0.2f, 0.8f)) / n * w.L;
                if (u < 0.05f * q || u > w.L - 0.05f * q) continue;
                for (int k = 0; k < 5; k++)
                {
                    float h = w.R(0.05f, 0.14f) * q * (k == 0 ? 1.2f : 0.75f), rad = h * w.R(0.13f, 0.18f);
                    w.solid.Push(w.P(u, Bed(w) * 0.7f, w.maxD * 0.9f),
                        w.Rot(u) * Quaternion.Euler(k == 0 ? 6f : w.R(8f, 34f), 0, k == 0 ? 0 : (k - 2.5f) * 19f));
                    var c = Mats.Glow(k % 2 == 0 ? C("5ac8ff") : C("a8ecff"));
                    c.a = 225;
                    w.solid.Cylinder(Vector3.zero, h, rad * 0.86f, rad, 6, c, false);
                    w.solid.Cone(new Vector3(0, h, 0), rad * 1.7f, rad, 6, Mix(c, C("ffffff"), 0.5f), false);
                    w.solid.Pop();
                }
            }
            // the one who didn't leave in time
            {
                float s = Mathf.Min(0.078f * q, w.H * 0.17f), u = w.L * w.R(0.34f, 0.44f), y = w.H * 0.55f;
                var at = w.P(u, y, w.maxD * 0.84f);
                Flora.Rock(w.solid, w.r, w.P(u, y, w.maxD * 0.3f), new Vector3(s * 1.75f, s * 1.3f, w.maxD * 0.34f), 0, m, b, 12, 0.1f);
                Color32 or = C("f79a4e"), fin = C("e06a3a");
                w.solid.Push(at, w.Rot(u) * Quaternion.Euler(0, 0, 14f));
                w.solid.Sphere(Vector3.zero, new Vector3(s, s * 0.66f, s * 0.42f), 9, 14, or);
                w.solid.Push(new Vector3(-s * 1.15f, 0, 0));
                w.solid.Sphere(new Vector3(0, s * 0.26f, 0), new Vector3(s * 0.34f, s * 0.36f, s * 0.12f), 6, 8, fin);
                w.solid.Sphere(new Vector3(0, -s * 0.26f, 0), new Vector3(s * 0.34f, s * 0.36f, s * 0.12f), 6, 8, fin);
                w.solid.Pop();
                w.solid.Sphere(new Vector3(-s * 0.05f, s * 0.68f, 0), new Vector3(s * 0.42f, s * 0.26f, s * 0.1f), 6, 8, fin);
                foreach (int e in new[] { 0, 1 })
                {
                    var ep = new Vector3(s * (0.42f + e * 0.42f), s * (0.26f - e * 0.02f), s * (0.36f - e * 0.1f));
                    w.solid.Sphere(ep, s * 0.23f, C("ffffff"), 8, 10);
                    w.solid.Sphere(ep + new Vector3(s * 0.05f, 0, s * 0.18f), s * 0.085f, C("16141c"), 6, 8);
                }
                w.solid.Sphere(new Vector3(s * 0.82f, -s * 0.18f, s * 0.14f), new Vector3(s * 0.12f, s * 0.15f, s * 0.12f), 6, 8,
                    C("5a2430"));
                w.solid.Pop();
                for (int k = 0; k < 11; k++)
                {
                    float an = k * 0.571f;
                    Flora.Rock(w.solid, w.r,
                        at + w.Along(u) * (Mathf.Cos(an) * s * 1.72f) + Vector3.up * (Mathf.Sin(an) * s * 1.12f) - w.In(u) * (s * 0.1f),
                        new Vector3(s * 0.42f, s * 0.34f, s * 0.3f) * w.R(0.8f, 1.15f), w.R(0, 360), a, m, 6, 0.3f);
                }
            }
        }
    }
}

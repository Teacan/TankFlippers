using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The shelves you put up in the shop (see <see cref="Shelves"/>) and their flat packs. Origin = middle of the
    /// footprint on the floor, front = +z.</summary>
    public static class ShelfArt
    {
        static Color32 C(string h) => Mats.C32(h);

        /// <summary>A plate cut along an outline (seen from the front, counter-clockwise, star-shaped round
        /// <paramref name="mid"/>), from depth z0 (back) to z1 (front).</summary>
        public static void Slab(MB mb, IList<Vector2> o, Vector2 mid, float z0, float z1, Color32 face, Color32 edge)
        {
            int n = o.Count;
            for (int s = 0; s < 2; s++)
            {
                float z = s == 0 ? z1 : z0;
                var nn = s == 0 ? Vector3.forward : Vector3.back;
                int c = mb.Vert(new Vector3(mid.x, mid.y, z), nn, Vector2.zero, face);
                int st = mb.V.Count;
                foreach (var p in o) mb.Vert(new Vector3(p.x, p.y, z), nn, Vector2.zero, face);
                for (int i = 0; i < n; i++)
                {
                    int a = st + i, b = st + (i + 1) % n;
                    if (s == 0) mb.Tri(c, a, b); else mb.Tri(c, b, a);
                }
            }
            Rim(mb, o, z0, z1, edge, false);
        }

        /// <summary>The wall along an outline (smooth normals), facing out or in.</summary>
        static void Rim(MB mb, IList<Vector2> o, float z0, float z1, Color32 col, bool inward)
        {
            int n = o.Count, st = mb.V.Count;
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = o[i % n], q = o[(i + 1) % n], r = o[(i + n - 1) % n];
                var t = ((q - p).normalized + (p - r).normalized).normalized;
                var nn = new Vector3(t.y, -t.x, 0) * (inward ? -1f : 1f);
                mb.Vert(new Vector3(p.x, p.y, z0), nn, Vector2.zero, col);
                mb.Vert(new Vector3(p.x, p.y, z1), nn, Vector2.zero, col);
            }
            for (int i = 0; i < n; i++)
            {
                int a = st + i * 2;
                if (inward) mb.Quad(a, a + 1, a + 3, a + 2); else mb.Quad(a, a + 2, a + 3, a + 1);
            }
        }

        /// <summary>A hollow box along an outline: walls of thickness t from z0 to z1 with a rounded-off front edge.</summary>
        static void Shell(MB mb, IList<Vector2> o, float t, float z0, float z1, Color32 outside, Color32 inside, Color32 lip)
        {
            int n = o.Count;
            var inn = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = o[i], q = o[(i + 1) % n], r = o[(i + n - 1) % n];
                var tt = ((q - p).normalized + (p - r).normalized).normalized;
                inn.Add(p - new Vector2(tt.y, -tt.x) * t);
            }
            Rim(mb, o, z0, z1, outside, false);
            Rim(mb, inn, z0, z1, inside, true);
            int st = mb.V.Count;
            for (int i = 0; i <= n; i++)
            {
                var a = o[i % n];
                var b = inn[i % n];
                mb.Vert(new Vector3(a.x, a.y, z1), Vector3.forward, Vector2.zero, lip);
                mb.Vert(new Vector3(b.x, b.y, z1), Vector3.forward, Vector2.zero, lip);
            }
            for (int i = 0; i < n; i++) { int a = st + i * 2; mb.Quad(a, a + 2, a + 3, a + 1); }
        }

        /// <summary>A smooth closed curve through the points.</summary>
        static List<Vector2> Smooth(IList<Vector2> k, int per)
        {
            var l = new List<Vector2>();
            int n = k.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = k[(i + n - 1) % n], b = k[i], c = k[(i + 1) % n], d = k[(i + 2) % n];
                for (int j = 0; j < per; j++)
                {
                    float t = (float)j / per, t2 = t * t, t3 = t2 * t;
                    l.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            return l;
        }

        /// <summary>The right half of an outline from the bottom up, mirrored to a closed counter-clockwise loop.</summary>
        static List<Vector2> Mirror(params Vector2[] right)
        {
            var l = new List<Vector2>(right);
            for (int i = right.Length - 1; i >= 0; i--) if (right[i].x > 0.001f) l.Add(new Vector2(-right[i].x, right[i].y));
            return l;
        }

        static readonly Color32 Oak = Mats.C32("d9a566"), OakD = Mats.C32("b9824a"), OakL = Mats.C32("ecc48a"), Rail = Mats.C32("fff6e0"),
            White = Mats.C32("f3f5f7"), WhiteD = Mats.C32("cfd8e0"), Teal = Mats.C32("22aebb"), TealD = Mats.C32("16808f"),
            TealL = Mats.C32("7fdde0"), Yel = Mats.C32("ffc83a"), YelD = Mats.C32("e89c22");

        public static void Build(MB mb, PM m)
        {
            switch (m)
            {
                case PM.ShelfSmall: Small(mb); break;
                case PM.ShelfTall: Tall(mb); break;
                case PM.ShelfFish: Fish(mb); break;
                default: FlatPack(mb, Shelves.ShelfOf(m)); break;
            }
        }

        /// <summary>The board under a row of wares, with the rail the price tags stick to.</summary>
        static void Board(MB mb, float top, float w, float d, Color32 wood, float t = 0.03f)
        {
            mb.Box(new Vector3(0, top - t * 0.5f, 0), new Vector3(w, t, d), wood);
            mb.Box(new Vector3(0, top - 0.024f, d * 0.5f + 0.006f), new Vector3(w, 0.05f, 0.012f), Rail);
        }

        static void Small(MB mb)
        {
            var s = Shelves.Size(PM.ShelfSmall);
            float w = s.x, d = s.z - 0.02f;
            var ys = Shelves.SmallY;
            foreach (var x in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(x * (w * 0.5f - 0.02f), 0.43f, 0), new Vector3(0.04f, 0.74f, d), 0.012f, Oak, 2);
                foreach (var z in new[] { -0.11f, 0.11f })
                    mb.Cylinder(new Vector3(x * (w * 0.5f - 0.06f), 0, z), 0.07f, 0.014f, 0.024f, 12, OakD);
            }
            mb.Box(new Vector3(0, 0.43f, -d * 0.5f + 0.012f), new Vector3(w - 0.07f, 0.72f, 0.02f), OakL);
            Board(mb, ys[0], w - 0.08f, d - 0.02f, Oak);
            Board(mb, ys[1], w - 0.08f, d - 0.02f, Oak);
            // the top overhangs a little, with a low gallery at the back so nothing rolls off
            mb.RoundBox(new Vector3(0, ys[2] - 0.02f, 0), new Vector3(w + 0.03f, 0.04f, d + 0.02f), 0.014f, OakL, 2);
            mb.Box(new Vector3(0, ys[2] - 0.022f, d * 0.5f + 0.016f), new Vector3(w - 0.06f, 0.034f, 0.012f), Rail);
            mb.RoundBox(new Vector3(0, ys[2] + 0.02f, -d * 0.5f + 0.012f), new Vector3(w - 0.02f, 0.06f, 0.022f), 0.01f, Oak, 2);
        }

        static void Tall(MB mb)
        {
            var s = Shelves.Size(PM.ShelfTall);
            float w = s.x, d = s.z - 0.01f;
            foreach (var x in new[] { -1f, 1f })
                mb.RoundBox(new Vector3(x * (w * 0.5f - 0.016f), 0.82f, 0), new Vector3(0.032f, 1.64f, d), 0.01f, White, 2);
            mb.Box(new Vector3(0, 0.82f, -d * 0.5f + 0.01f), new Vector3(w - 0.05f, 1.6f, 0.018f), TealL);
            mb.Box(new Vector3(0, 0.035f, 0.0f), new Vector3(w - 0.05f, 0.07f, d - 0.05f), WhiteD);
            foreach (var y in Shelves.TallY) Board(mb, y, w - 0.062f, d - 0.02f, White);
            mb.Box(new Vector3(0, 1.625f, 0), new Vector3(w - 0.05f, 0.03f, d - 0.02f), White);
            // a header board shaped like a wave
            var o = new List<Vector2>();
            const int N = 28;
            float hw = w * 0.5f;
            o.Add(new Vector2(-hw, 1.6f));
            o.Add(new Vector2(hw, 1.6f));
            for (int i = 0; i <= N; i++)
            {
                float u = 1f - 2f * i / N;
                o.Add(new Vector2(u * hw, 1.72f + 0.02f * Mathf.Cos(u * Mathf.PI * 3f)));
            }
            Slab(mb, o, new Vector2(0, 1.65f), d * 0.5f - 0.03f, d * 0.5f, Teal, TealD);
        }

        static void Fish(MB mb)
        {
            float d = Shelves.Size(PM.ShelfFish).z - 0.02f, z0 = -d * 0.5f, z1 = d * 0.5f;
            Vector2 P(float x, float y) => new Vector2(x, y);
            var body = Smooth(Mirror(P(0.13f, 0.2f), P(0.3f, 0.27f), P(0.385f, 0.42f), P(0.4f, 0.72f), P(0.385f, 1.02f), P(0.335f, 1.27f),
                P(0.22f, 1.48f), P(0.08f, 1.575f)), 5);
            // tail: the foot it stands on
            var tail = Smooth(Mirror(P(0.1f, 0.06f), P(0.24f, 0.0f), P(0.44f, 0.012f), P(0.4f, 0.12f), P(0.27f, 0.2f), P(0.12f, 0.27f)), 5);
            for (int i = 0; i < tail.Count; i++) tail[i] = new Vector2(tail[i].x, Mathf.Max(0f, tail[i].y));
            Slab(mb, tail, P(0, 0.14f), z0 + 0.02f, z1 - 0.03f, Yel, YelD);
            // side fins
            foreach (var s in new[] { -1f, 1f })
            {
                var fin = new List<Vector2>();
                foreach (var p in Smooth(new[] { P(0.36f, 0.78f), P(0.45f, 0.7f), P(0.485f, 0.78f), P(0.47f, 0.93f), P(0.37f, 0.98f) }, 5))
                    fin.Add(p);
                if (s < 0)
                {
                    fin.Reverse();
                    for (int i = 0; i < fin.Count; i++) fin[i] = P(-fin[i].x, fin[i].y);
                }
                Slab(mb, fin, P(s * 0.42f, 0.84f), -0.05f, 0.02f, Yel, YelD);
            }
            // the belly: an open shell with a light back wall
            // (back wall and face end inside the shell's thickness, so no two faces share a plane)
            List<Vector2> In(List<Vector2> o)
            {
                var r = new List<Vector2>();
                foreach (var p in o) r.Add(P(p.x * 0.965f, 0.88f + (p.y - 0.88f) * 0.98f));
                return r;
            }
            Slab(mb, In(body), P(0, 0.85f), z0 + 0.003f, z0 + 0.02f, TealL, Teal);
            Shell(mb, body, 0.03f, z0, z1, Teal, TealD, TealL);
            // boards, cut to the belly
            foreach (var y in Shelves.FishY)
            {
                float hw = 0f;
                foreach (var p in body) if (Mathf.Abs(p.y - y + 0.015f) < 0.09f)
                    hw = hw == 0f ? Mathf.Abs(p.x) : Mathf.Min(hw, Mathf.Abs(p.x));
                Board(mb, y, hw * 2f - 0.06f, d - 0.03f, White);
            }
            // the face above the top board: a plate with a big mouth and googly eyes
            var face = new List<Vector2>();
            foreach (var p in body) if (p.y > 1.4f) face.Add(p);
            face.Sort((a, b) => Mathf.Atan2(a.y - 1.42f, a.x).CompareTo(Mathf.Atan2(b.y - 1.42f, b.x)));
            Slab(mb, In(face), P(0, 1.45f), z1 - 0.05f, z1 - 0.004f, Teal, TealD);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(s * 0.115f, 1.52f, z1 - 0.005f), new Vector3(0.09f, 0.09f, 0.055f), C("ffffff"), 10, 18);
                mb.Sphere(new Vector3(s * 0.115f - 0.014f, 1.508f + s * 0.012f, z1 + 0.034f), new Vector3(0.04f, 0.04f, 0.024f),
                    C("1c2430"), 8, 14);
            }
            mb.Push(new Vector3(0, 1.425f, z1 + 0.002f), Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, 0.045f, 0.016f, 20, 8, C("ff7f6a"));
            mb.Pop();
            mb.Push(new Vector3(0, 1.425f, z1 - 0.002f), Quaternion.Euler(90, 0, 0));
            mb.Disc(Vector3.zero, 0.04f, 18, Vector3.up, C("7a2b34"));
            mb.Pop();
        }

        /// <summary>The carton: long, flat, with straps and a drawing of what is supposed to come out.</summary>
        static void FlatPack(MB mb, PM shelf)
        {
            Color32 card = C("d6ab74"), cardD = C("b98a55"), ink = C("2a3a4a"), strap = shelf == PM.ShelfTall ? Teal
                : shelf == PM.ShelfFish ? Yel
                : C("ff7a4a");
            const float L = 0.78f, H = 0.44f, D = 0.13f;
            mb.RoundBox(new Vector3(0, H * 0.5f, 0), new Vector3(L, H, D), 0.012f, card, 2);
            mb.Box(new Vector3(0, H * 0.5f, 0), new Vector3(L + 0.004f, 0.05f, D + 0.004f), cardD); // tape
            foreach (var x in new[] { -0.27f, 0.27f })
                mb.Box(new Vector3(x, H * 0.5f, 0), new Vector3(0.035f, H + 0.008f, D + 0.01f), strap);
            // the label: the shelf as a drawing, no words, as is tradition
            float z = D * 0.5f + 0.003f;
            mb.Box(new Vector3(0, H * 0.5f, z), new Vector3(0.4f, 0.36f, 0.006f), C("fffaf0"));
            void Line(float x0, float y0, float x1, float y1)
            {
                var a = new Vector2(x0, y0);
                var b = new Vector2(x1, y1);
                var dd = b - a;
                mb.Push(new Vector3((x0 + x1) * 0.5f, H * 0.5f + (y0 + y1) * 0.5f, z + 0.005f),
                    Quaternion.Euler(0, 0, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg));
                mb.Box(Vector3.zero, new Vector3(dd.magnitude + 0.008f, 0.008f, 0.004f), ink);
                mb.Pop();
            }
            var s = Shelves.Size(shelf);
            float k = Mathf.Min(0.3f / s.y, 0.22f / s.x), w = s.x * k * 0.5f, h = s.y * k * 0.5f, cx = -0.08f;
            if (shelf == PM.ShelfFish)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a0 = i / 16f * Mathf.PI * 2f, a1 = (i + 1) / 16f * Mathf.PI * 2f;
                    Line(cx + Mathf.Cos(a0) * w * 0.8f, 0.02f + Mathf.Sin(a0) * h * 0.85f, cx + Mathf.Cos(a1) * w * 0.8f,
                        0.02f + Mathf.Sin(a1) * h * 0.85f);
                }
                Line(cx, -h * 0.75f, cx - 0.06f, -h - 0.01f);
                Line(cx, -h * 0.75f, cx + 0.06f, -h - 0.01f);
                Line(cx - 0.06f, -h - 0.01f, cx + 0.06f, -h - 0.01f);
            }
            else
            {
                Line(cx - w, -h, cx - w, h);
                Line(cx + w, -h, cx + w, h);
                Line(cx - w, h, cx + w, h);
            }
            foreach (var y in Shelves.Boards(shelf))
            {
                float yy = y * k - h;
                if (yy < h - 0.01f)
                {
                    float ww = shelf == PM.ShelfFish ? w * 0.72f : w;
                    Line(cx - ww, yy, cx + ww, yy);
                }
            }
            // the happy little builder with the hammer
            mb.Sphere(new Vector3(0.12f, H * 0.5f + 0.055f, z + 0.004f), new Vector3(0.03f, 0.03f, 0.004f), ink, 6, 14);
            mb.Sphere(new Vector3(0.12f, H * 0.5f + 0.055f, z + 0.006f), new Vector3(0.023f, 0.023f, 0.004f), C("fffaf0"), 6, 14);
            Line(0.12f, 0.022f, 0.12f, -0.06f);
            Line(0.12f, -0.06f, 0.095f, -0.12f);
            Line(0.12f, -0.06f, 0.145f, -0.12f);
            Line(0.12f, 0.0f, 0.085f, -0.035f);
            Line(0.12f, 0.0f, 0.155f, 0.045f);
            Line(0.145f, 0.075f, 0.175f, 0.055f);
        }

        /// <summary>The solid parts of a standing shelf (centre, size): you can aim at the wares between them.</summary>
        public static List<Bounds> Solids(PM m)
        {
            var s = Shelves.Size(m);
            var l = new List<Bounds>();
            float d = s.z - 0.02f;
            void B(float x, float y, float z, float w, float h, float dd) => l.Add(new Bounds(new Vector3(x, y, z), new Vector3(w, h, dd)));
            bool fish = m == PM.ShelfFish;
            float bw = fish ? 0.74f : s.x - 0.04f, y0 = fish ? 0f : 0.0f;
            B(0, (s.y + y0) * 0.5f, -d * 0.5f + 0.015f, fish ? 0.8f : s.x, s.y - y0, 0.03f);
            foreach (var x in new[] { -1f, 1f })
                B(x * (fish ? 0.385f : s.x * 0.5f - 0.018f), fish ? 0.75f : s.y * 0.48f, 0, 0.036f, fish ? 1.0f : s.y * 0.94f, d);
            foreach (var y in Shelves.Boards(m)) B(0, y - 0.018f, 0.005f, bw, 0.036f, d);
            if (m == PM.ShelfTall) B(0, 1.66f, 0, s.x, 0.12f, d);
            if (fish) { B(0, 1.5f, 0, 0.5f, 0.22f, d); B(0, 0.12f, 0, 0.8f, 0.24f, d - 0.06f); }
            return l;
        }
    }
}

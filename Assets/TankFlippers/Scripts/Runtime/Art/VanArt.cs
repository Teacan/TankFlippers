using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The shop's delivery van: a side profile (sloped windshield, short hood, tall cargo box) extruded across
    /// the width with bevelled edges, then glass with reflections, door seams, mirrors, wheel wells, lights, bumpers,
    /// the shop logo and a goldfish mascot on the roof. Origin at ground centre, front = +Z, about 2 m × 5 m.</summary>
    public static class VanArt
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        public const float HalfW = 1.0f;

        // side profile (z, y) with a corner radius per point, clockwise seen from +x
        static readonly Vector3[] Profile =
        {
            new Vector3(-2.32f, 0.42f, 0.05f),
            new Vector3(-2.32f, 2.02f, 0.18f),
            new Vector3(1.22f, 2.02f, 0.24f),
            new Vector3(2.02f, 1.3f, 0.14f),
            new Vector3(2.62f, 1.12f, 0.16f),
            new Vector3(2.7f, 0.52f, 0.08f),
            new Vector3(2.64f, 0.42f, 0.04f),
        };

        static List<Vector2> Outline()
        {
            var pts = new List<Vector2>();
            int n = Profile.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Profile[(i + n - 1) % n], p = Profile[i], b = Profile[(i + 1) % n];
                float r = Profile[i].z;
                Vector2 p0 = p + (a - p).normalized * Mathf.Min(r, (a - p).magnitude * 0.45f);
                Vector2 p1 = p + (b - p).normalized * Mathf.Min(r, (b - p).magnitude * 0.45f);
                for (int k = 0; k <= 4; k++)
                {
                    float t = k / 4f;
                    pts.Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p + t * t * p1);   // quadratic corner
                }
            }
            return pts;
        }

        static List<Vector2> Offset(List<Vector2> o, float d, out List<Vector2> normals)
        {
            int n = o.Count;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                var a = o[i];
                var b = o[(i + 1) % n];
                area += a.x * b.y - b.x * a.y;
            }
            float s = area > 0 ? 1f : -1f;
            var res = new List<Vector2>(n);
            normals = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                var e1 = (o[i] - o[(i + n - 1) % n]).normalized;
                var e2 = (o[(i + 1) % n] - o[i]).normalized;
                var n1 = new Vector2(e1.y, -e1.x) * s;
                var n2 = new Vector2(e2.y, -e2.x) * s;
                var m = (n1 + n2).normalized;
                normals.Add(m);
                float k = Mathf.Max(0.5f, Vector2.Dot(m, n1));
                res.Add(o[i] - m * d / k);
            }
            return res;
        }

        public const float WheelX = 0.9f, WheelR = 0.38f, WheelZF = 1.65f, WheelZR = -1.5f;

        /// <summary>The end of the tailpipe: low on the driver's side, behind the back wheel.</summary>
        public static readonly Vector3 Pipe = new Vector3(-1.05f, 0.27f, -2.06f);

        /// <summary>One wheel centred on the origin, axle along x (sd = which side: +1 right, -1 left).</summary>
        public static void Wheel(MB mb, int sd)
        {
            Color32 chrome = C("d4d8de"), tire = C("1c1c22");
            mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 90));
            mb.Cylinder(new Vector3(0, -0.13f, 0), 0.26f, 0.38f, 0.38f, 20, tire);
            mb.Torus(new Vector3(0, sd * -0.13f, 0), 0.35f, 0.035f, 20, 5, tire);
            mb.Torus(new Vector3(0, sd * 0.13f, 0), 0.35f, 0.035f, 20, 5, tire);
            float face = sd * -0.137f;
            mb.Disc(new Vector3(0, face, 0), 0.31f, 20, new Vector3(0, -sd, 0), C("2e2e36"));
            mb.Disc(new Vector3(0, face - sd * 0.004f, 0), 0.21f, 18, new Vector3(0, -sd, 0), chrome);
            mb.Disc(new Vector3(0, face - sd * 0.008f, 0), 0.1f, 14, new Vector3(0, -sd, 0), C("a8acb4"));
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f;
                mb.Sphere(new Vector3(Mathf.Cos(a) * 0.14f, face - sd * 0.01f, Mathf.Sin(a) * 0.14f), 0.018f, C("70747c"), 4, 6);
            }
            // a tread stripe so you can see it roll
            mb.Box(new Vector3(0.36f, -0.13f, 0), new Vector3(0.04f, 0.27f, 0.08f), C("3a3a44"));
            mb.Box(new Vector3(-0.36f, -0.13f, 0), new Vector3(0.04f, 0.27f, 0.08f), C("3a3a44"));
            mb.Pop();
        }

        public static MB Build(bool wheels = true)
        {
            var mb = new MB();
            Color32 body = C("f6f2e6"), stripe = C("2fb8d8"), stripe2 = C("ff8a2a"), dark = C("2a2c36"), trim = C("3a3e4a");
            Color32 glass = C("24344c"), glassHi = C("5a7a9a"), chrome = C("d4d8de"), tire = C("1c1c22");
            var o = Outline();
            var full = Offset(o, 0f, out var nrm);
            var inset = Offset(o, 0.07f, out _);
            int n = o.Count;
            // body shell: bevel, flat sides of the profile band, bevel; caps on both sides
            float[] xs = { -HalfW, -HalfW + 0.07f, HalfW - 0.07f, HalfW };
            for (int sl = 0; sl < 3; sl++)
            {
                var A = sl == 0 ? inset : full;
                var B = sl == 2 ? inset : full;
                float sxA = sl == 0 ? -1 : 0, sxB = sl == 2 ? 1 : 0;
                int st = mb.V.Count;
                for (int i = 0; i <= n; i++)
                {
                    int k = i % n;
                    var na = new Vector3(sxA * 0.9f, nrm[k].y, nrm[k].x).normalized;
                    var nb = new Vector3(sxB * 0.9f, nrm[k].y, nrm[k].x).normalized;
                    mb.Vert(new Vector3(xs[sl], A[k].y, A[k].x), na, new Vector2(i, 0), body);
                    mb.Vert(new Vector3(xs[sl + 1], B[k].y, B[k].x), nb, new Vector2(i, 1), body);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = st + i * 2, b = a + 2;
                    mb.Quad(a, b, b + 1, a + 1);
                }
            }
            Vector2 cen = Vector2.zero;
            foreach (var p in inset) cen += p;
            cen /= n;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                int st = mb.V.Count;
                mb.Vert(new Vector3(sd * HalfW, cen.y, cen.x), new Vector3(sd, 0, 0), Vector2.zero, body);
                for (int i = 0; i < n; i++)
                    mb.Vert(new Vector3(sd * HalfW, inset[i].y, inset[i].x), new Vector3(sd, 0, 0), Vector2.zero, body);
                for (int i = 0; i < n; i++)
                {
                    int a = st + 1 + i, b = st + 1 + (i + 1) % n;
                    var pa = mb.V[a] - mb.V[st];
                    var pb = mb.V[b] - mb.V[st];
                    if (Vector3.Dot(Vector3.Cross(pa, pb), new Vector3(sd, 0, 0)) > 0) mb.Tri(st, a, b);
                    else mb.Tri(st, b, a);
                }
            }

            // ---- the tailpipe, a proper chrome one
            mb.Tube(new List<Vector3> { new Vector3(-0.5f, 0.3f, -1.9f), new Vector3(-0.8f, 0.28f, -1.96f),
                new Vector3(-0.94f, 0.27f, -2.01f), Pipe }, new[] { 0.045f, 0.045f, 0.052f, 0.062f }, 10, chrome);
            mb.Sphere(Pipe + new Vector3(0.012f, 0, 0.005f), new Vector3(0.012f, 0.046f, 0.046f), dark, 5, 10);

            // ---- windshield and side glass
            Vector2 wA = Profile[2], wB = Profile[3];
            Vector2 wd = (wB - wA).normalized, wn = new Vector2(wd.y, -wd.x);
            if (wn.y < 0) wn = -wn;
            Vector2 w0 = wA + wd * 0.2f + wn * 0.004f, w1 = wB - wd * 0.12f + wn * 0.004f;
            Vector3 P(float x, Vector2 zy) => new Vector3(x, zy.y, zy.x);
            mb.QuadFace(P(-0.86f, w1), P(0.86f, w1), P(0.86f, w0), P(-0.86f, w0), glass);
            // a diagonal sheen across the windshield
            {
                Vector2 m0 = Vector2.Lerp(w0, w1, 0.15f) + wn * 0.002f, m1 = Vector2.Lerp(w0, w1, 0.55f) + wn * 0.002f;
                mb.QuadFace(P(-0.3f, m1), P(0.05f, m1), P(-0.25f, m0), P(-0.55f, m0), glassHi);
                mb.QuadFace(P(0.28f, m1), P(0.42f, m1), P(0.24f, m0), P(0.12f, m0), glassHi);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = sd * (HalfW + 0.004f);
                // cab side window, its front edge parallel to the windshield
                var a = new Vector3(x, 1.38f, 1.2f);
                var b = new Vector3(x, 1.88f, 1.2f);
                var c = new Vector3(x, 1.88f, 1.4f);
                var d = new Vector3(x, 1.38f, 1.93f);
                if (sd > 0) mb.QuadFace(a, b, c, d, glass); else mb.QuadFace(d, c, b, a, glass);
                var h0 = new Vector3(x + sd * 0.001f, 1.46f, 1.3f);
                var h1 = new Vector3(x + sd * 0.001f, 1.8f, 1.42f);
                var h2 = new Vector3(x + sd * 0.001f, 1.8f, 1.52f);
                var h3 = new Vector3(x + sd * 0.001f, 1.46f, 1.42f);
                if (sd > 0) mb.QuadFace(h0, h1, h2, h3, glassHi); else mb.QuadFace(h3, h2, h1, h0, glassHi);
                // door seams, handles, sliding-door track and the fuel cap
                mb.Box(new Vector3(x, 1.2f, 1.13f), new Vector3(0.008f, 1.5f, 0.014f), trim);
                mb.Box(new Vector3(x, 0.86f, 2.08f), new Vector3(0.008f, 0.8f, 0.014f), trim);
                mb.Box(new Vector3(x + sd * 0.01f, 1.28f, 1.24f), new Vector3(0.02f, 0.04f, 0.14f), dark);
                if (sd > 0)
                {
                    mb.Box(new Vector3(x, 1.2f, 1.0f), new Vector3(0.008f, 1.5f, 0.014f), trim);
                    mb.Box(new Vector3(x, 1.2f, -0.35f), new Vector3(0.008f, 1.5f, 0.014f), trim);
                    mb.Box(new Vector3(x, 1.93f, 0.3f), new Vector3(0.008f, 0.014f, 1.36f), trim);
                    mb.Box(new Vector3(x + 0.01f, 1.25f, -0.22f), new Vector3(0.02f, 0.04f, 0.16f), dark);
                }
                else mb.Disc(new Vector3(x, 1.05f, -1.75f), 0.07f, 12, Vector3.left, trim);
                // lower skirt and the stripes (the shop name sits on the stripe band)
                mb.RoundBox(new Vector3(sd * (HalfW - 0.005f), 0.5f, 0.15f), new Vector3(0.05f, 0.16f, 4.75f), 0.03f, trim, 2);
                mb.Box(new Vector3(sd * (HalfW + 0.003f), 0.74f, -0.06f), new Vector3(0.01f, 0.1f, 4.5f), stripe);
                mb.Box(new Vector3(sd * (HalfW + 0.003f), 0.83f, -0.06f), new Vector3(0.01f, 0.035f, 4.5f), stripe2);
                // logo: a round badge with a cartoon fish and bubbles at the back of the cargo box
                Logo(mb, sd, new Vector3(sd * (HalfW + 0.005f), 1.5f, -1.45f));
                // wheel wells
                foreach (var wz in new[] { 1.65f, -1.5f }) WheelWell(mb, sd, wz, tire);
                // mirror on an arm by the A-pillar
                mb.Box(new Vector3(sd * 1.06f, 1.42f, 1.98f), new Vector3(0.14f, 0.04f, 0.05f), dark);
                mb.RoundBox(new Vector3(sd * 1.15f, 1.48f, 1.98f), new Vector3(0.07f, 0.24f, 0.15f), 0.03f, dark, 2);
                mb.Box(new Vector3(sd * 1.15f, 1.48f, 1.93f), new Vector3(0.05f, 0.18f, 0.01f), glassHi);
            }
            // wipers
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var root = P(sd * 0.3f, w1 + wn * 0.01f);
                mb.Push(root, Quaternion.LookRotation(new Vector3(0, wd.y, wd.x)) * Quaternion.Euler(0, 0, 0));
                mb.Box(new Vector3(-sd * 0.25f, 0, -0.02f), new Vector3(0.5f, 0.015f, 0.02f), dark);
                mb.Pop();
            }

            // ---- front: grille, round headlights in chrome rings, indicators, bumper, plate
            float fz = 2.655f;
            mb.RoundBox(new Vector3(0, 0.86f, fz), new Vector3(0.78f, 0.24f, 0.05f), 0.04f, dark, 2);
            for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, 0.79f + i * 0.07f, fz + 0.03f), new Vector3(0.7f, 0.018f, 0.01f), chrome);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.Disc(new Vector3(sd * 0.66f, 0.9f, fz + 0.01f), 0.125f, 18, new Vector3(0, 0.1f, 1f), G("fff6d0"));
                mb.Push(new Vector3(sd * 0.66f, 0.9f, fz + 0.005f), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, 0.13f, 0.022f, 18, 6, chrome);
                mb.Pop();
                mb.RoundBox(new Vector3(sd * 0.9f, 0.9f, fz - 0.01f), new Vector3(0.1f, 0.08f, 0.04f), 0.015f, G("ffa030"), 1);
            }
            mb.RoundBox(new Vector3(0, 0.48f, 2.69f), new Vector3(2.04f, 0.2f, 0.2f), 0.07f, dark, 2);
            mb.Box(new Vector3(0, 0.5f, 2.795f), new Vector3(0.5f, 0.12f, 0.01f), C("f4f4ec"));
            mb.Box(new Vector3(0, 0.5f, 2.8f), new Vector3(0.42f, 0.04f, 0.005f), C("2a4a8a"));
            // ---- rear: split doors with windows, tall tail lights, bumper, step and plate
            float rz = -2.325f;
            mb.Box(new Vector3(0, 1.22f, rz), new Vector3(0.014f, 1.56f, 0.008f), trim);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.QuadFace(new Vector3(sd * 0.1f, 1.38f, rz - 0.002f), new Vector3(sd * 0.1f, 1.86f, rz - 0.002f),
                    new Vector3(sd * 0.78f, 1.86f, rz - 0.002f), new Vector3(sd * 0.78f, 1.38f, rz - 0.002f), glass, true);
                mb.RoundBox(new Vector3(sd * 0.88f, 1.02f, rz - 0.01f), new Vector3(0.13f, 0.42f, 0.04f), 0.03f, G("ff3828"), 1);
                mb.RoundBox(new Vector3(sd * 0.88f, 0.76f, rz - 0.01f), new Vector3(0.13f, 0.1f, 0.04f), 0.02f, G("fff0d0"), 1);
                mb.Box(new Vector3(sd * 0.16f, 1.15f, rz - 0.02f), new Vector3(0.04f, 0.16f, 0.03f), dark);
            }
            mb.RoundBox(new Vector3(0, 0.48f, -2.36f), new Vector3(2.04f, 0.2f, 0.16f), 0.06f, dark, 2);
            mb.Box(new Vector3(0, 0.36f, -2.42f), new Vector3(0.7f, 0.05f, 0.22f), C("6a6e78"));
            mb.Box(new Vector3(0, 0.62f, -2.33f), new Vector3(0.5f, 0.12f, 0.01f), C("f4f4ec"));

            // ---- roof: rails, cross bars, ladder, hose reel and the goldfish mascot
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.Box(new Vector3(sd * 0.72f, 2.1f, -0.5f), new Vector3(0.05f, 0.05f, 3.2f), C("9aa0a8"));
                foreach (var pz in new[] { -2.0f, -0.5f, 1.0f })
                    mb.Box(new Vector3(sd * 0.72f, 2.05f, pz), new Vector3(0.06f, 0.07f, 0.06f), dark);
            }
            for (int i = 0; i < 4; i++) mb.Box(new Vector3(0, 2.13f, -1.9f + i * 0.95f), new Vector3(1.5f, 0.035f, 0.05f), C("9aa0a8"));
            // ladder lying on the rack
            for (int sd = -1; sd <= 1; sd += 2)
                mb.Box(new Vector3(-0.35f + sd * 0.17f, 2.17f, -0.9f), new Vector3(0.04f, 0.03f, 2.0f), C("c8ccd2"));
            for (int i = 0; i < 7; i++)
                mb.Box(new Vector3(-0.35f, 2.17f, -1.8f + i * 0.3f), new Vector3(0.34f, 0.022f, 0.03f), C("c8ccd2"));
            // hose reel
            mb.Push(new Vector3(0.38f, 2.38f, 0.55f), Quaternion.Euler(0, 0, 90));
            mb.Cylinder(new Vector3(0, -0.16f, 0), 0.32f, 0.12f, 0.12f, 12, C("6a6e78"));
            mb.Torus(Vector3.zero, 0.2f, 0.06f, 18, 6, C("40c060"));
            mb.Torus(new Vector3(0, 0.1f, 0), 0.19f, 0.055f, 18, 6, C("38b058"));
            mb.Torus(new Vector3(0, -0.1f, 0), 0.19f, 0.055f, 18, 6, C("38b058"));
            mb.Cylinder(new Vector3(0, 0.15f, 0), 0.02f, 0.27f, 0.27f, 16, C("ff8a2a"));
            mb.Cylinder(new Vector3(0, -0.17f, 0), 0.02f, 0.27f, 0.27f, 16, C("ff8a2a"));
            mb.Pop();
            for (int sd = -1; sd <= 1; sd += 2)
                mb.Box(new Vector3(0.38f + sd * 0.15f, 2.24f, 0.55f), new Vector3(0.03f, 0.22f, 0.12f), dark);
            Mascot(mb, new Vector3(0, 2.62f, -1.35f));

            // ---- wheels: tyre, sidewall, steel rim with lug nuts and a hub cap (separate objects on a drivable van)
            if (wheels)
                foreach (var wz in new[] { WheelZF, WheelZR })
                    foreach (var sd in new[] { 1, -1 })
                    {
                        mb.Push(new Vector3(sd * WheelX, WheelR, wz));
                        Wheel(mb, sd);
                        mb.Pop();
                    }
            return mb;
        }

        /// <summary>A closed, double-sided flat polygon (fins and tails).</summary>
        static void Fan(MB mb, Vector3 centre, Color32 c, Vector3 normal, params Vector3[] pts)
        {
            var closed = new Vector3[pts.Length + 1];
            for (int i = 0; i < pts.Length; i++) closed[i] = pts[i];
            closed[pts.Length] = pts[0];
            mb.FlatFan(closed, centre, c, c, normal);
        }

        static void WheelWell(MB mb, int sd, float wz, Color32 c)
        {
            float x = sd * (HalfW + 0.024f), cy = 0.38f, R = 0.47f, baseY = 0.43f;
            float a0 = Mathf.Asin((baseY - cy) / R);
            int st = mb.V.Count;
            var nrm = new Vector3(sd, 0, 0);
            mb.Vert(new Vector3(x, baseY, wz), nrm, Vector2.zero, c);
            const int seg = 16;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, Mathf.PI - a0, i / (float)seg);
                mb.Vert(new Vector3(x, cy + Mathf.Sin(a) * R, wz + Mathf.Cos(a) * R), nrm, Vector2.zero, c);
            }
            for (int i = 0; i < seg; i++)
            {
                int p = st + 1 + i, q = p + 1;
                var pa = mb.V[p] - mb.V[st];
                var pb = mb.V[q] - mb.V[st];
                if (Vector3.Dot(Vector3.Cross(pa, pb), nrm) > 0) mb.Tri(st, p, q); else mb.Tri(st, q, p);
            }
        }

        static void Logo(MB mb, int sd, Vector3 c)
        {
            var n = new Vector3(sd, 0, 0);
            mb.Disc(c, 0.4f, 28, n, C("2fb8d8"));
            mb.Disc(c + n * 0.003f, 0.35f, 28, n, C("d8f4fa"));
            // fish body (flattened ellipsoid), tail, fin and eye; it faces the front of the van
            var f = c + n * 0.01f;
            mb.Sphere(f + new Vector3(0, -0.02f, 0.04f), new Vector3(0.02f, 0.13f, 0.19f), C("ff8a2a"), 6, 12);
            Fan(mb, f + new Vector3(0, -0.02f, -0.2f), C("ff6a1a"), n, f + new Vector3(0, -0.02f, -0.12f), f + new Vector3(0, 0.1f, -0.27f),
                f + new Vector3(0, -0.14f, -0.27f));
            Fan(mb, f + new Vector3(0, 0.11f, -0.03f), C("ff6a1a"), n, f + new Vector3(0, 0.08f, 0.04f), f + new Vector3(0, 0.17f, -0.04f),
                f + new Vector3(0, 0.08f, -0.08f));
            mb.Sphere(f + new Vector3(sd * 0.012f, 0.01f, 0.14f), 0.026f, C("ffffff"), 5, 7);
            mb.Sphere(f + new Vector3(sd * 0.03f, 0.01f, 0.15f), 0.013f, C("1a1a22"), 4, 6);
            // bubbles
            float[] bz = { 0.26f, 0.21f, 0.12f }, by = { 0.07f, 0.17f, 0.24f }, br = { 0.03f, 0.022f, 0.016f };
            for (int i = 0; i < 3; i++)
            {
                mb.Disc(f + new Vector3(0, by[i], bz[i]), br[i], 12, n, C("2fb8d8"));
                mb.Disc(f + n * 0.002f + new Vector3(0, by[i], bz[i]), br[i] * 0.6f, 12, n, C("d8f4fa"));
            }
        }

        /// <summary>A big cartoon goldfish on a bracket on the roof.</summary>
        static void Mascot(MB mb, Vector3 c)
        {
            Color32 orange = C("ff8a2a"), fin = C("ff6a1a"), white = C("ffffff"), black = C("1a1a22");
            for (int sd = -1; sd <= 1; sd += 2) mb.Cylinder(c + new Vector3(0, -0.5f, sd * 0.2f), 0.32f, 0.025f, 0.025f, 6, C("6a6e78"));
            mb.Box(c + new Vector3(0, -0.47f, 0), new Vector3(0.14f, 0.04f, 0.6f), C("6a6e78"));
            mb.Sphere(c, new Vector3(0.2f, 0.3f, 0.46f), orange, 10, 16);
            mb.Sphere(c + new Vector3(0, -0.06f, 0.08f), new Vector3(0.17f, 0.2f, 0.36f), C("ffb050"), 8, 12);
            // tail: two lobes
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var t0 = c + new Vector3(0, 0, -0.4f);
                Fan(mb, c + new Vector3(0, sd * 0.13f, -0.62f), fin, Vector3.right, t0, c + new Vector3(0, sd * 0.32f, -0.78f),
                    c + new Vector3(0, sd * 0.06f, -0.68f));
            }
            // dorsal fin
            Fan(mb, c + new Vector3(0, 0.32f, -0.07f), fin, Vector3.right, c + new Vector3(0, 0.26f, 0.12f),
                c + new Vector3(0, 0.46f, -0.08f), c + new Vector3(0, 0.25f, -0.26f));
            // eyes, pupils and lips
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.Sphere(c + new Vector3(sd * 0.15f, 0.08f, 0.28f), 0.075f, white, 8, 10);
                mb.Sphere(c + new Vector3(sd * 0.205f, 0.09f, 0.31f), 0.035f, black, 6, 8);
                mb.Sphere(c + new Vector3(sd * 0.225f, 0.11f, 0.32f), 0.01f, white, 4, 5);
            }
            mb.Push(c + new Vector3(0, -0.04f, 0.455f), Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, 0.05f, 0.022f, 14, 6, C("ff5a6a"));
            mb.Pop();
        }
    }
}

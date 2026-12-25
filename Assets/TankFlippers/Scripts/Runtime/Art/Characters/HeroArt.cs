using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Toolkit for the playable characters (they are in Heroes.cs and HeroesStreet.cs): big-headed cartoon people made of
    /// chunky, soft shapes that stay clean under the ink outline, with springy bits (<see cref="CharJiggle"/>) and
    /// living eyes (<see cref="HeroFace"/>). They use the same <see cref="CharRig"/> as the NPCs.</summary>
    public static partial class HeroArt
    {
        // ------------------------------------------------------------------ context
        internal class Ctx
        {
            public CharRig rig;
            public Transform root, body, head;
            public int layer;
            public CharLook l;
            public CharJiggle jig;
            public MB torso = new MB(), skull = new MB();
        }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        static Color32 H(string h) => Mats.C32(h);
        static Color32 Sh(Color32 c, float k) => Mats.Shade(c, k);

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), a.a);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        static Transform Node(Ctx c, string name, Transform parent, Vector3 pos, Quaternion? rot = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = rot ?? Quaternion.identity;
            t.gameObject.layer = c.layer;
            return t;
        }

        /// <summary>Adds the built geometry as a mesh object (meshes are cached per hero and part name).</summary>
        static GameObject Mesh(Ctx c, string name, MB mb, Transform parent)
        {
            string k = "hero" + c.l.hero + "/" + name;
            if (!meshes.TryGetValue(k, out var m) || m == null) { m = mb.ToMesh(k); meshes[k] = m; }
            var g = Mats.MakeObj(name, m, Mats.Vertex, parent);
            g.layer = c.layer;
            return g;
        }

        /// <summary>A springy part: its geometry is built around the pivot at the origin.</summary>
        static Transform Dangle(Ctx c, string name, Transform parent, Vector3 pos, MB mb, Vector3 tip, float stiff = 110f, float damp = 9f,
            float max = 35f, float sway = 0f, float freq = 1.5f, float phase = 0f)
        {
            var t = Node(c, name, parent, pos);
            Mesh(c, name + "Mesh", mb, t);
            c.jig.Add(t, tip, stiff, damp, max, sway, freq, phase);
            return t;
        }

        // ------------------------------------------------------------------ shapes
        /// <summary>A direction pushed out to a superellipsoid (n = 2 ball, 3+ soft box).</summary>
        static Vector3 Squ(Vector3 d, float n)
        {
            if (Mathf.Abs(n - 2f) < 0.01f) return d;
            float s = Mathf.Pow(Mathf.Abs(d.x), n) + Mathf.Pow(Mathf.Abs(d.y), n) + Mathf.Pow(Mathf.Abs(d.z), n);
            return d * Mathf.Pow(s, -1f / n);
        }

        static void Soft(MB mb, Vector3 at, Quaternion rot, Vector3 r, Color32 col, float n = 2.5f, int lat = 10, int lon = 18)
        {
            mb.Push(at, rot);
            BodyArt.Blob(mb, Vector3.zero, d => Vector3.Scale(Squ(d, n), r), lat, lon, (d, p) => col);
            mb.Pop();
        }

        static void Soft(MB mb, Vector3 at, Vector3 r, Color32 col, float n = 2.5f, int lat = 10, int lon = 18) =>
            Soft(mb, at, Quaternion.identity, r, col, n, lat, lon);

        /// <summary>Tapered, round-ended tube through the points.</summary>
        static void Noodle(MB mb, Vector3[] p, float[] r, Color32 c, int seg = 10, bool ballStart = true, bool ballEnd = true)
        {
            mb.Tube(p, r, seg, c, false);
            if (ballStart) mb.Sphere(p[0], r[0], c, Mathf.Max(6, seg - 3), seg);
            if (ballEnd) mb.Sphere(p[p.Length - 1], r[r.Length - 1], c, Mathf.Max(6, seg - 3), seg);
        }

        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1 - t;
            return a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
        }

        static void Curve(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float r0, float r1, Color32 col, int n = 8, int seg = 10,
            float bulge = 0f)
        {
            var p = new Vector3[n + 1];
            var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                p[i] = Bez(a, b, c, d, t);
                r[i] = Mathf.Lerp(r0, r1, t) + Mathf.Sin(t * Mathf.PI) * bulge;
            }
            Noodle(mb, p, r, col, seg);
        }

        /// <summary>A triangle turned to face the way its first vertex' normal points.</summary>
        static void T3(MB mb, int a, int b, int c)
        {
            if (Vector3.Dot(Vector3.Cross(mb.V[b] - mb.V[a], mb.V[c] - mb.V[a]), mb.N[a]) >= 0) mb.Tri(a, b, c);
            else mb.Tri(a, c, b);
        }

        /// <summary>A flat fin: a 2D outline in the local YZ plane (x = z, y = y), thick in the middle, thin at the rim.</summary>
        static void Fin(MB mb, Vector2[] o, float thick, Color32 c, Color32 rim)
        {
            var cen = Vector2.zero;
            foreach (var q in o) cen += q;
            cen /= o.Length;
            // smooth the outline (Catmull-Rom)
            var s = new List<Vector2>();
            int n = o.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = o[(i + n - 1) % n], p1 = o[i], p2 = o[(i + 1) % n], p3 = o[(i + 2) % n];
                for (int k = 0; k < 4; k++)
                {
                    float t = k / 4f, t2 = t * t, t3 = t2 * t;
                    s.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                int ci = mb.Vert(V(sd * thick, cen.y, cen.x), V(sd, 0, 0), Vector2.zero, c);
                int m0 = mb.VertCount;
                foreach (var q in s)
                {
                    var w = Vector2.Lerp(cen, q, 0.72f);
                    mb.Vert(V(sd * thick * 0.92f, w.y, w.x), V(sd, (w.y - cen.y) * 0.8f, (w.x - cen.x) * 0.8f), Vector2.zero, c);
                }
                int r0 = mb.VertCount;
                foreach (var q in s)
                {
                    var w = (q - cen).normalized;
                    mb.Vert(V(sd * thick * 0.12f, q.y, q.x), V(sd * 0.7f, w.y, w.x), Vector2.zero, rim);
                }
                int S = s.Count;
                for (int i = 0; i < S; i++)
                {
                    int j = (i + 1) % S;
                    T3(mb, ci, m0 + i, m0 + j);
                    T3(mb, m0 + i, r0 + i, r0 + j);
                    T3(mb, m0 + i, r0 + j, m0 + j);
                }
            }
        }

        // ------------------------------------------------------------------ bodies
        /// <summary>A body silhouette from a handful of keys (y, half width, front depth, back depth), read smoothly.</summary>
        internal class Prof
        {
            readonly float[] k;
            readonly int n;
            public float ex = 2.4f;

            public Prof(float ex, params float[] keys)
            {
                k = keys;
                n = keys.Length / 4;
                this.ex = ex;
            }

            public float Y0 => k[0];
            public float Y1 => k[(n - 1) * 4];

            float Val(int ch, float y)
            {
                if (y <= k[0]) return k[ch];
                if (y >= k[(n - 1) * 4]) return k[(n - 1) * 4 + ch];
                int i = 0;
                while (i < n - 2 && y > k[(i + 1) * 4]) i++;
                float y1 = k[i * 4], y2 = k[(i + 1) * 4], v1 = k[i * 4 + ch], v2 = k[(i + 1) * 4 + ch], h = y2 - y1, t = (y - y1) / h;
                float s = (v2 - v1) / h;
                float m1 = i > 0 ? Slope(s, (v1 - k[(i - 1) * 4 + ch]) / (y1 - k[(i - 1) * 4])) : s;
                float m2 = i < n - 2 ? Slope(s, (k[(i + 2) * 4 + ch] - v2) / (k[(i + 2) * 4] - y2)) : s;
                float t2 = t * t, t3 = t2 * t;
                return (2 * t3 - 3 * t2 + 1) * v1 + (t3 - 2 * t2 + t) * h * m1 + (-2 * t3 + 3 * t2) * v2 + (t3 - t2) * h * m2;
            }

            static float Slope(float a, float b) => a * b <= 0 ? 0 : 2f * a * b / (a + b); // no overshoot
            public CharArt.Ring At(float y) => new CharArt.Ring(y, Val(1, y), Val(2, y), Val(3, y), ex);
            public float W(float y) => Val(1, y);
            public float Front(float x, float y) => Side(x, y, 2);
            public float Back(float x, float y) => Side(x, y, 3);

            float Side(float x, float y, int ch)
            {
                float u = Mathf.Clamp01(Mathf.Abs(x) / Mathf.Max(1e-4f, Val(1, y)));
                return Val(ch, y) * Mathf.Pow(Mathf.Max(0, 1f - Mathf.Pow(u, ex)), 1f / ex);
            }
        }

        internal struct Band
        {
            public float y0, y1, inf;
            public Color32 c;

            public Band(float y0, float y1, Color32 c, float inf = 0)
            {
                this.y0 = y0;
                this.y1 = y1;
                this.c = c;
                this.inf = inf;
            }
        }

        /// <summary>The body skin: the profile lofted in one colour, with bands (belts, hems, shorts) in their own, pushed out a
        /// bit.</summary>
        static void Body(MB mb, Prof p, Color32 baseC, Band[] bands, int rings = 22, int seg = 28)
        {
            var ys = new List<float>();
            if (bands != null) foreach (var b in bands)
            {
                ys.Add(Mathf.Clamp(b.y0, p.Y0, p.Y1));
                ys.Add(Mathf.Clamp(b.y1, p.Y0, p.Y1));
            }
            int fix = ys.Count;
            for (int i = 0; i <= rings; i++)
            {
                float y = Mathf.Lerp(p.Y0, p.Y1, i / (float)rings);
                bool near = false;
                if (i > 0 && i < rings) for (int k = 0; k < fix; k++)
                    if (Mathf.Abs(ys[k] - y) < 0.012f) near = true;
                if (!near) ys.Add(y);
            }
            ys.Sort();
            for (int i = ys.Count - 1; i > 0; i--) if (ys[i] - ys[i - 1] < 1e-4f) ys.RemoveAt(i);
            var r = new CharArt.Ring[ys.Count];
            var bc = new Color32[ys.Count - 1];
            var inf = new float[ys.Count - 1];
            for (int i = 0; i < r.Length; i++) r[i] = p.At(ys[i]);
            for (int i = 0; i < bc.Length; i++)
            {
                float ym = (ys[i] + ys[i + 1]) * 0.5f;
                bc[i] = baseC;
                if (bands != null) foreach (var b in bands)
                    if (ym >= b.y0 && ym <= b.y1) { bc[i] = b.c; inf[i] = b.inf; }
            }
            CharArt.Loft(mb, r, bc, inf, seg, true);
        }

        /// <summary>A panel lying on a surface z = F(x, y): pockets, bellies, stripes, prints, mouths. map takes (u, v) in 0..1
        /// to (x, y). The rim folds back into the surface so it reads as a patch with thickness.</summary>
        static void Decal(MB mb, Func<float, float, float> F, Func<float, float, Vector2> map, int nu, int nv, float off, Color32 c,
            float skirt = 0.012f)
        {
            var id = new int[nu + 1, nv + 1];
            Vector3 Nrm(float x, float y)
            {
                const float h = 0.004f;
                return new Vector3(-(F(x + h, y) - F(x - h, y)) / (2 * h), -(F(x, y + h) - F(x, y - h)) / (2 * h), 1f).normalized;
            }
            var P = new Vector3[nu + 1, nv + 1];
            var Nn = new Vector3[nu + 1, nv + 1];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    var q = map(i / (float)nu, j / (float)nv);
                    var n = Nrm(q.x, q.y);
                    Nn[i, j] = n;
                    P[i, j] = V(q.x, q.y, F(q.x, q.y)) + n * off;
                    id[i, j] = mb.Vert(P[i, j], n, new Vector2(i / (float)nu, j / (float)nv), c);
                }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    T3(mb, id[i, j], id[i + 1, j], id[i + 1, j + 1]);
                    T3(mb, id[i, j], id[i + 1, j + 1], id[i, j + 1]);
                }
            if (skirt <= 0) return;
            void Edge(int i0, int j0, int i1, int j1)
            {
                int a = id[i0, j0], b = id[i1, j1];
                int e = mb.Vert(P[i0, j0] - Nn[i0, j0] * skirt, Nn[i0, j0], Vector2.zero, c),
                    f = mb.Vert(P[i1, j1] - Nn[i1, j1] * skirt, Nn[i1, j1], Vector2.zero, c);
                mb.Tri(a, b, f);
                mb.Tri(a, f, e);
                mb.Tri(a, f, b);
                mb.Tri(a, e, f);
            }
            for (int i = 0; i < nu; i++) { Edge(i, 0, i + 1, 0); Edge(i, nv, i + 1, nv); }
            for (int j = 0; j < nv; j++) { Edge(0, j, 0, j + 1); Edge(nu, j, nu, j + 1); }
        }

        static Func<float, float, Vector2> Rect(float cx, float cy, float w, float h, float topK = 1f)
            => (u, v) => new Vector2(cx + (u - 0.5f) * w * Mathf.Lerp(1f, topK, v), cy + (v - 0.5f) * h);

        static Func<float, float, Vector2> Disc(float cx, float cy, float rx, float ry)
            => (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                return new Vector2(cx + Mathf.Cos(a) * rx * v, cy + Mathf.Sin(a) * ry * v);
            };

        // ------------------------------------------------------------------ heads
        internal class HeadP
        {
            public Vector3 c;
            public float w, up, down, d, n = 2.25f, top = 0f, bot = -0.12f, cheek = 0.01f, chin = 0.02f, lean = 0f;

            public Vector3 Shape(Vector3 q)
            {
                var s = Squ(q, n);
                float t = q.y > 0 ? top : bot, front = Mathf.Clamp01(q.z), low = Mathf.Clamp01(-q.y), hi = Mathf.Clamp01(q.y);
                float x = s.x * w * (1f + t * q.y * q.y);
                x += Mathf.Sign(q.x) * cheek * Mathf.Clamp01(1f - Mathf.Abs(q.y + 0.25f) * 2.8f) * Mathf.Clamp01(Mathf.Abs(q.x) * 1.5f);
                float y = s.y * (q.y > 0 ? up : down);
                float z = s.z * d + chin * low * low * front + lean * hi * hi;
                return new Vector3(x, y, z);
            }

            public Vector3 At(Vector3 dir, float grow = 1f) => c + Shape(dir.normalized) * grow;
        }

        /// <summary>Front height map of a head: z for (x, y), so face parts can lie on any head shape.</summary>
        internal class FaceMap
        {
            const int N = 80;
            readonly float[,] z = new float[N, N];
            readonly float R, cx, cy;

            public FaceMap(float R, float cx, float cy)
            {
                this.R = R;
                this.cx = cx;
                this.cy = cy;
                for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) z[i, j] = -9f;
            }

            public void Add(Vector3[,] P, Vector3 c)
            {
                int lat = P.GetLength(0) - 1, lon = P.GetLength(1) - 1;
                for (int j = 0; j < lat; j++)
                    for (int i = 0; i < lon; i++)
                    {
                        Vector3 a = P[j, i] + c, b = P[j, i + 1] + c, q = P[j + 1, i + 1] + c, d = P[j + 1, i] + c;
                        if (a.z + b.z + q.z + d.z < c.z * 4f) continue;
                        Tri(a, b, q);
                        Tri(a, q, d);
                    }
            }

            public FaceMap Done()
            {
                for (int it = 0; it < 10; it++)
                {
                    var o = (float[,])z.Clone();
                    for (int j = 0; j < N; j++)
                        for (int i = 0; i < N; i++)
                        {
                            if (o[i, j] > -8f) continue;
                            float s = 0;
                            int n = 0;
                            for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
                            {
                                int x = i + a, y = j + b;
                                if (x < 0 || y < 0 || x >= N || y >= N || o[x, y] < -8f) continue;
                                s += o[x, y];
                                n++;
                            }
                            if (n > 0) z[i, j] = s / n - 0.006f;
                        }
                }
                return this;
            }

            float Px(int i) => (i / (float)(N - 1) * 2f - 1f) * R;

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(den) < 1e-10f) return;
                int Lo(float v, float o) => Mathf.Clamp(Mathf.FloorToInt(((v - o) / R + 1f) * 0.5f * (N - 1)), 0, N - 1);
                int x0 = Lo(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), cx),
                    x1 = Mathf.Min(N - 1, Lo(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), cx) + 1);
                int y0 = Lo(Mathf.Min(a.y, Mathf.Min(b.y, c.y)), cy),
                    y1 = Mathf.Min(N - 1, Lo(Mathf.Max(a.y, Mathf.Max(b.y, c.y)), cy) + 1);
                for (int j = y0; j <= y1; j++)
                    for (int i = x0; i <= x1; i++)
                    {
                        float x = Px(i) + cx, y = Px(j) + cy;
                        float w1 = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / den,
                            w2 = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / den, w3 = 1 - w1 - w2;
                        if (w1 < -0.002f || w2 < -0.002f || w3 < -0.002f) continue;
                        z[i, j] = Mathf.Max(z[i, j], w1 * a.z + w2 * b.z + w3 * c.z);
                    }
            }

            public float Z(float x, float y)
            {
                float fx = Mathf.Clamp(((x - cx) / R + 1f) * 0.5f * (N - 1), 0, N - 1.001f),
                    fy = Mathf.Clamp(((y - cy) / R + 1f) * 0.5f * (N - 1), 0, N - 1.001f);
                int i = (int)fx, j = (int)fy;
                fx -= i;
                fy -= j;
                return Mathf.Lerp(Mathf.Lerp(z[i, j], z[i + 1, j], fx), Mathf.Lerp(z[i, j + 1], z[i + 1, j + 1], fx), fy);
            }
        }

        static FaceMap Skull(MB mb, HeadP h, Color32 c, Func<Vector3, Vector3, Color32> col = null)
        {
            var P = BodyArt.Blob(mb, h.c, h.Shape, 24, 34, col ?? ((d, p) => c));
            var m = new FaceMap(0.36f, h.c.x, h.c.y);
            m.Add(P, h.c);
            return m.Done();
        }

        /// <summary>A shell over the head between two heights (hats, scarves, stubble): top is the pole unless t0 is set.</summary>
        static void Shell(MB mb, HeadP h, float grow, Func<float, float> t0, Func<float, float> t1, Color32 c, int lat = 10, int lon = 32,
            Vector3? shift = null)
        {
            var o = h.c + (shift ?? Vector3.zero);
            var id = new int[lat + 1, lon + 1];
            var P = new Vector3[lat + 1, lon + 1];
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    float ph = i / (float)lon * Mathf.PI * 2f, a = t0 != null ? t0(ph)
                        : 0f, th = Mathf.Lerp(a, t1(ph), j / (float)lat) * Mathf.Deg2Rad;
                    P[j, i] = h.Shape(V(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph))) * grow;
                }
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    var du = P[j, i == lon ? 1 : i + 1] - P[j, i == 0 ? lon - 1 : i - 1];
                    var dv = P[Mathf.Min(lat, j + 1), i] - P[Mathf.Max(0, j - 1), i];
                    var n = Vector3.Cross(dv, du);
                    if (n.sqrMagnitude < 1e-12f) n = P[j, i];
                    if (Vector3.Dot(n, P[j, i]) < 0) n = -n;
                    id[j, i] = mb.Vert(o + P[j, i], n.normalized, Vector2.zero, c);
                }
            // rolled edges so the shell has a thickness
            for (int e = t0 != null ? 0 : 1; e < 2; e++)
            {
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= lon; i++) { pts.Add(o + P[e == 0 ? 0 : lat, i] * 0.985f); rr.Add(0.011f); }
                mb.Tube(pts, rr, 6, Sh(c, 0.93f), false);
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    T3(mb, id[j, i], id[j + 1, i], id[j + 1, i + 1]);
                    T3(mb, id[j, i], id[j + 1, i + 1], id[j, i + 1]);
                }
        }

        // ------------------------------------------------------------------ faces
        internal class Face
        {
            public Color32 skin, brow, lip, iris = new Color32(60, 40, 30, 255), lid;
            public float ex = 0.07f, ey = 0.2f, rx = 0.055f, ry = 0.062f, rz = 0.042f, sink = 0.35f, yaw, roll;
            public float lidL = -40f, lidR = -40f, rollL, rollR, crossL, crossR, irisA = 36f, pupilA = 22f, slit = 1f;
            // 0 smile, 1 big grin, 2 smirk, 3 wide, 4 pursed, 5 hidden (moustache), 6 nervous, 7 flat with a fang
            public float my = 0.07f, mw = 0.055f;
            public int mouth;
            public float browR = 0.013f, browGap = 0.02f, browIn, browOut;
            public bool lashes;
            public Color32 lash = new Color32(38, 26, 34, 255);
            public Func<float, float, float> F, Fm; // the face, and the surface the mouth sits on
            public float eyeL = 1f, eyeR = 1f;        // size of each eye
            public Action<MB, int> own;               // a beak or a jaw instead of a drawn mouth, built per expression
        }

        /// <summary>A cap of the unit ball around +z.</summary>
        static void Cap(MB mb, float deg, float r, Color32 c, float sx = 1f, float sy = 1f, float ox = 0f, float oy = 0f, int lat = 4,
            int lon = 18)
        {
            int st = mb.VertCount;
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    float th = deg * Mathf.Deg2Rad * j / lat, ph = i / (float)lon * Mathf.PI * 2f;
                    var d = V(Mathf.Sin(th) * Mathf.Cos(ph) * sx + ox, Mathf.Sin(th) * Mathf.Sin(ph) * sy + oy, Mathf.Cos(th)).normalized;
                    mb.Vert(d * r, d, Vector2.zero, c);
                }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = st + j * (lon + 1) + i, b = a + lon + 1;
                    T3(mb, a, b, b + 1);
                    T3(mb, a, b + 1, a + 1);
                }
        }

        /// <summary>The three parts of an eye, round the middle of a ball of radius 1.</summary>
        internal static MB EyeBall(int lat = 14, int lon = 20)
        {
            var mb = new MB();
            mb.Sphere(Vector3.zero, 1f, H("fdfaf4"), lat, lon);
            return mb;
        }

        internal static MB EyePupil(Face f, int lat = 4, int lon = 18)
        {
            var mb = new MB();
            float sy = f.rx / f.ry;
            var glint = Mats.Glow(new Color32(255, 255, 255, 255));
            Cap(mb, f.irisA + 3.5f, 1.03f, Sh(f.iris, 0.55f), 1f, sy, 0, 0, lat, lon);
            Cap(mb, f.irisA, 1.05f, f.iris, 1f, sy, 0, 0, lat, lon);
            Cap(mb, f.pupilA, 1.07f, H("15121c"), f.slit > 1f ? f.slit : 1f, sy / (f.slit > 1f ? f.slit * 1.5f : 1f), 0, 0, lat, lon);
            Cap(mb, 8.5f, 1.1f, glint, 1f, sy, 0.24f, 0.26f, lat, lon);
            Cap(mb, 4f, 1.1f, glint, 1f, sy, -0.2f, -0.2f, lat, lon);
            return mb;
        }

        internal static MB EyeLid(Face f, float s, int lat = 8, int lon = 20)
        {
            var mb = new MB();
            BodyArt.Blob(mb, Vector3.zero, d => d * 1.13f, lat, lon, (d, p) => f.lid, ph => Mathf.PI * 0.5f);
            mb.Torus(Vector3.zero, 1.12f, 0.055f, lon + 2, 6, f.lashes ? f.lash : Sh(f.lid, 0.72f));
            if (f.lashes)
                for (int q = 0; q < 3; q++)
                {
                    float a = (38f + q * 19f) * Mathf.Deg2Rad;
                    var d = V(s * Mathf.Sin(a), 0, Mathf.Cos(a));
                    mb.Tube(new[] { d * 1.1f, d * 1.36f + Vector3.up * 0.12f, d * 1.55f + Vector3.up * 0.34f },
                        new[] { 0.09f, 0.075f, 0.02f }, 6, f.lash);
                }
            return mb;
        }

        static void Eyes(Ctx c, Face f, Transform parent)
        {
            var hf = c.rig.gameObject.AddComponent<HeroFace>();
            c.rig.face = hf;
            var root = Node(c, "Eyes", parent, Vector3.zero);
            c.rig.eyes = root;
            hf.lidOpen = new[] { f.lidL, f.lidR };
            hf.lidRoll = new[] { f.rollL, f.rollR };
            hf.cross = new[] { f.crossL, f.crossR };
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, k = i == 0 ? f.eyeL : f.eyeR;
                var eye = Node(c, "Eye" + i, root, V(s * f.ex, f.ey, f.F(s * f.ex, f.ey) - f.rz * f.sink), E(0, s * f.yaw, s * f.roll));
                eye.localScale = V(f.rx * k, f.ry * k, f.rz);
                Mesh(c, "Ball", EyeBall(), eye);
                var pn = Node(c, "Pupil" + i, eye, Vector3.zero);
                Mesh(c, "PupilMesh", EyePupil(f), pn);
                hf.pupils[i] = pn;
                pn.localRotation = E(0, hf.cross[i], 0);
                var ln = Node(c, "Lid" + i, eye, Vector3.zero);
                Mesh(c, "Lid" + (i == 0 ? "L" : "R"), EyeLid(f, s), ln);
                hf.lids[i] = ln;
                ln.localRotation = E(0, 0, hf.lidRoll[i]) * E(hf.lidOpen[i], 0, 0);
            }
        }

        /// <summary>One mesh per expression: mouth, brows and (when the eyeballs hide) drawn-on eyes.</summary>
        static void Faces(Ctx c, Face f, Transform parent)
        {
            c.rig.faces = new GameObject[BodyArt.ExprCount];
            for (int e = 0; e < BodyArt.ExprCount; e++)
            {
                var mb = new MB();
                FaceMesh(mb, f, e);
                var g = Mesh(c, "Face" + e, mb, parent);
                g.SetActive(e == 0);
                c.rig.faces[e] = g;
            }
        }

        internal static void FaceMesh(MB mb, Face f, int expr)
        {
            var F = f.F;
            var M = f.Fm ?? f.F;
            Color32 line = Sh(f.skin, 0.34f), dark = H("4a1420"), teeth = H("fbf7ee"), tongue = H("f0707e"), ink = H("2a1c22");
            float w = f.mw, my = f.my;
            void Line(Func<float, float, float> S, Func<float, Vector2> q, int n, float r0, float r1, Color32 col, float off = 0.002f)
            {
                var p = new Vector3[n + 1];
                var r = new float[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n;
                    var v = q(u);
                    p[i] = V(v.x, v.y, S(v.x, v.y) + off);
                    r[i] = Mathf.Lerp(r0, r1, Mathf.Sin(u * Mathf.PI));
                }
                Noodle(mb, p, r, col, 7);
            }
            // an open mouth between an upper and a lower edge (u across): dark inside, teeth, tongue and a lip rim
            void Mouth(Func<float, float> top, Func<float, float> bot, float hw, float cx, float teethTop, float teethBot, bool tng,
                float rim = 0.0065f)
            {
                Vector2 P(float u, float v)
                {
                    float x = (u - 0.5f) * 2f;
                    return new Vector2(cx + x * hw, Mathf.Lerp(bot(x), top(x), v));
                }
                Decal(mb, M, P, 14, 3, 0.002f, dark, 0);
                if (tng) Decal(mb, M, (u, v) =>
                {
                    float x = (u - 0.5f) * 2f, b = bot(x * 0.6f), h = (top(0) - bot(0)) * 0.5f * Mathf.Sqrt(Mathf.Max(0, 1f - x * x));
                    return new Vector2(cx + x * hw * 0.6f, b + 0.002f + v * h);
                }, 10, 2, 0.0035f, tongue, 0);
                if (teethTop > 0) Decal(mb, M, (u, v) =>
                {
                    float x = (u - 0.5f) * 2f;
                    float t = top(x), b = Mathf.Max(bot(x), t - teethTop);
                    return new Vector2(cx + x * hw * 0.97f, Mathf.Lerp(b, t, v));
                }, 14, 1, 0.005f, teeth, 0);
                if (teethBot > 0) Decal(mb, M, (u, v) =>
                {
                    float x = (u - 0.5f) * 2f;
                    float b = bot(x), t = Mathf.Min(top(x), b + teethBot);
                    return new Vector2(cx + x * hw * 0.94f, Mathf.Lerp(b, t, v));
                }, 14, 1, 0.005f, Sh(teeth, 0.95f), 0);
                var rp = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 28; i++)
                {
                    float a = i / 28f * 2f;
                    var q = a <= 1f ? P(a, 1f) : P(2f - a, 0f);
                    rp.Add(V(q.x, q.y, M(q.x, q.y) + 0.003f));
                    rr.Add(rim);
                }
                mb.Tube(rp, rr, 7, f.lip, false);
            }
            if (f.own != null) f.own(mb, expr);
            else switch (expr)
            {
                case BodyArt.ExprShocked:
                    Mouth(x => my + 0.005f + w * 0.62f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)),
                        x => my - 0.012f - w * 0.62f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)), w * 0.55f, 0, 0, 0, true);
                    break;
                case BodyArt.ExprAngry:
                    Mouth(x => my + 0.014f - x * x * 0.012f, x => my - 0.02f - x * x * 0.008f, w * 0.95f, 0, 0.017f, 0.016f, false);
                    for (int k = -2; k <= 2; k++)
                        Line(M, u => new Vector2(k * w * 0.36f, my - 0.018f + u * 0.028f), 2, 0.0014f, 0.0014f, Sh(teeth, 0.6f), 0.006f);
                    break;
                case BodyArt.ExprLaugh:
                    Mouth(x => my + 0.018f + x * x * 0.012f,
                        x => my + 0.018f + x * x * 0.012f - w * 0.95f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)), w * 1.12f, 0, 0.018f, 0, true);
                    break;
                case BodyArt.ExprSputter:
                    Mouth(x => my + 0.014f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)), x => my - 0.014f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)),
                        0.017f, 0.01f, 0, 0, false, 0.009f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * w * 1.25f;
                        Soft(mb, V(x, my + 0.012f, M(x, my + 0.012f) - 0.014f), V(0.042f, 0.036f, 0.036f), Mix(f.skin, H("f07070"), 0.25f),
                            2f);
                    }
                    break;
                case BodyArt.ExprDizzy:
                    Line(M, u => new Vector2((u * 2 - 1) * w, my + Mathf.Sin(u * Mathf.PI * 4f) * 0.008f), 16, 0.005f, 0.0065f, line);
                    Soft(mb, V(w * 0.45f, my - 0.014f, M(w * 0.45f, my - 0.014f) + 0.002f), V(0.015f, 0.02f, 0.008f), tongue, 2f);
                    break;
                case BodyArt.ExprHurt: // teeth clenched, the corners down, a lip that trembles
                    Mouth(x => my + 0.017f - x * x * 0.012f + Mathf.Sin(x * 8f) * 0.0025f,
                        x => my - 0.019f - x * x * 0.014f + Mathf.Sin(x * 9f + 1f) * 0.0035f, w * 1.08f, 0, 0.019f, 0.017f, false);
                    for (int k = -2; k <= 2; k++)
                        Line(M, u => new Vector2(k * w * 0.4f, my - 0.022f + u * 0.034f), 2, 0.0014f, 0.0014f, Sh(teeth, 0.6f), 0.006f);
                    break;
                case BodyArt.ExprTalk:
                    Mouth(x => my + 0.009f - x * x * 0.004f, x => my + 0.005f - w * 0.42f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)), w * 0.72f,
                        0, 0.011f, 0, true);
                    break;
                default: Neutral(); break;
            }

            void Neutral()
            {
                switch (f.mouth)
                {
                    default:
                        Line(M, u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * w, my + x * x * w * 0.4f);
                        }, 10, 0.0045f, 0.0072f, line);
                        break;
                    case 1: // a big lazy grin, higher on one side
                        Mouth(x => my + 0.012f + x * x * 0.012f + x * 0.008f,
                            x => my + 0.012f + x * x * 0.012f + x * 0.008f - w * 0.55f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)), w, 0.006f,
                            0.019f, 0, true);
                        break;
                    case 2: // a smirk with a gap in the teeth
                        Mouth(x => my + 0.004f + Mathf.Max(0, x + 0.4f) * 0.017f,
                            x => my + 0.002f + Mathf.Max(0, x + 0.4f) * 0.017f
                                - 0.026f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)) * Mathf.Clamp01(0.45f + x * 0.6f), w, 0.004f, 0.04f, 0,
                            false);
                        Line(M, u => new Vector2(w * 0.3f, my - 0.011f + u * 0.024f), 2, 0.0036f, 0.0036f, dark, 0.004f);
                        break;
                    case 3: // ear to ear
                        Line(M, u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * w,
                                my + Mathf.Pow(Mathf.Abs(x), 3f) * w * 0.32f - Mathf.Cos(x * Mathf.PI * 0.5f) * 0.006f);
                        }, 20, 0.006f, 0.0075f, line);
                        break;
                    case 4: // not impressed
                        Soft(mb, V(0, my + 0.006f, M(0, my) + 0.001f), V(w * 0.9f, 0.012f, 0.013f), f.lip, 2f);
                        Soft(mb, V(0, my - 0.013f, M(0, my - 0.013f) + 0.001f), V(w * 0.75f, 0.015f, 0.016f),
                            Mix(f.lip, H("ffffff"), 0.12f), 2f);
                        Line(M, u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * w, my - 0.002f - x * x * 0.011f);
                        }, 8, 0.0035f, 0.0045f, Sh(f.lip, 0.45f), 0.0125f);
                        break;
                    case 5: break;
                    case 7: // bored, with one tooth out
                        Line(M, u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * w, my + x * 0.004f - Mathf.Max(0, Mathf.Abs(x) - 0.6f) * 0.012f);
                        }, 12, 0.0048f, 0.0072f, line);
                        mb.Push(V(w * 0.48f, my + 0.001f, M(w * 0.48f, my) + 0.003f), E(188, 0, 0));
                        mb.Cone(Vector3.zero, 0.024f, 0.0095f, 9, teeth);
                        mb.Pop();
                        break;
                    case 6: // "I am fine": clenched teeth with braces
                        Mouth(x => my + 0.017f + x * x * 0.004f + Mathf.Sin(x * 7f) * 0.002f,
                            x => my - 0.015f + x * x * 0.012f + Mathf.Sin(x * 6f) * 0.002f, w, 0, 0.018f, 0.018f, false);
                        Line(M, u => new Vector2((u * 2 - 1) * w * 0.92f, my + 0.002f), 8, 0.0014f, 0.0016f, Sh(teeth, 0.5f), 0.0055f);
                        Line(M, u => new Vector2((u * 2 - 1) * w * 0.88f, my + 0.01f), 8, 0.002f, 0.002f, H("8fa0b4"), 0.0075f);
                        for (int k = -2; k <= 2; k++)
                            mb.Box(V(k * w * 0.36f, my + 0.01f, M(k * w * 0.36f, my + 0.01f) + 0.009f), V(0.008f, 0.009f, 0.004f),
                                H("b8c6d6"));
                        break;
                }
            }

            // ---- eyes drawn on the face (the eyeballs are hidden for these)
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * f.ex, r = f.rx * 0.82f, ey = f.ey;
                switch (expr)
                {
                    case BodyArt.ExprLaugh:
                        Line(F, u => new Vector2(ex + (u * 2 - 1) * r, ey - r * 0.35f + Mathf.Sin(u * Mathf.PI) * r * 0.95f), 12, 0.0065f,
                            0.0095f, ink, 0.004f);
                        break;
                    case BodyArt.ExprSputter:
                        Line(F, u => new Vector2(ex + s * (Mathf.Abs(u * 2 - 1) * r * 1.7f - r * 0.85f), ey + (u * 2 - 1) * r * 0.75f), 8,
                            0.0065f, 0.0085f, ink, 0.004f);
                        break;
                    case BodyArt.ExprHurt: // squeezed shut, and tears
                        Line(F, u => new Vector2(ex + s * (Mathf.Abs(u * 2 - 1) * r * 1.7f - r * 0.85f), ey + (u * 2 - 1) * r * 0.62f), 8,
                            0.0065f, 0.0088f, ink, 0.004f);
                        for (int k = 0; k < 2; k++)
                        {
                            float tx = ex + s * r * (0.55f + k * 0.5f), ty = ey - r * (0.85f + k * 0.75f), q = 1f - k * 0.25f;
                            Soft(mb, V(tx, ty, F(tx, ty) + 0.003f), V(0.0115f * q, 0.017f * q, 0.008f), H("8fd8ff"), 2f);
                        }
                        break;
                    case BodyArt.ExprDizzy:
                        Line(F, u =>
                        {
                            float a = u * Mathf.PI * 4.6f * s, q = r * (0.12f + u * 0.95f);
                            return new Vector2(ex + Mathf.Cos(a) * q, ey + Mathf.Sin(a) * q);
                        }, 40, 0.0045f, 0.0065f, ink, 0.004f);
                        break;
                }
            }

            // ---- brows
            if (f.browR <= 0) return;
            for (int s = -1; s <= 1; s += 2)
            {
                float lift = 0, inner = f.browIn, outer = f.browOut, k = s < 0 ? f.eyeL : f.eyeR; // (heights are of eye size)
                switch (expr)
                {
                    case BodyArt.ExprShocked: lift = 0.5f; break;
                    case BodyArt.ExprAngry:
                        inner = -0.55f;
                        outer = 0.35f;
                        lift = -0.1f;
                        break;
                    case BodyArt.ExprLaugh: lift = 0.3f; break;
                    case BodyArt.ExprHurt:
                        inner = 0.6f;
                        outer = -0.35f;
                        lift = 0.05f;
                        break;
                    case BodyArt.ExprSputter:
                        inner = 0.35f;
                        outer = -0.3f;
                        lift = -0.25f;
                        break;
                    case BodyArt.ExprDizzy: lift = s > 0 ? 0.4f : -0.1f; break;
                    default: if (f.mouth == 2 && s > 0) lift = 0.35f; break; // one eyebrow says it all
                }
                float x0 = f.ex - f.rx * 0.85f, x1 = f.ex + f.rx * 0.95f, y0 = f.ey + f.ry * k + f.browGap;
                var p = new Vector3[7];
                var r = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 6f, x = s * Mathf.Lerp(x0, x1, u),
                        y = y0 + f.ry * (lift + Mathf.Lerp(inner, outer, u) + Mathf.Sin(u * Mathf.PI) * 0.22f);
                    p[i] = V(x, y, F(x, y) + f.browR * 0.5f);
                    r[i] = f.browR * (1.1f - u * 0.45f);
                }
                Noodle(mb, p, r, f.brow, 8);
            }
        }

        // ------------------------------------------------------------------ hands, arms, legs
        /// <summary>A cartoon hand (three fat fingers and a thumb) in the same hand space as <see cref="BodyArt.Hand"/>:
        /// wrist at the origin, fingers along +z, palm facing -y, thumb on -x for a right hand.</summary>
        public static void Hand(MB mb, Vector3 at, Quaternion rot, float scale, float curl, Color32 col, bool right, float thumbCurl)
        {
            int tri0 = mb.TriCount;
            mb.Push(at, rot, V(right ? scale : -scale, scale, scale));
            mb.Sphere(V(0, 0, 0.004f), V(0.031f, 0.026f, 0.03f), col, 7, 12);
            Soft(mb, V(0, 0, 0.044f), V(0.047f, 0.027f, 0.045f), col, 2.6f, 9, 16);
            float[] fx = { -0.029f, 0f, 0.029f }, fl = { 0.068f, 0.075f, 0.062f }, fr = { 0.0168f, 0.0176f, 0.016f };
            float[] bend = { 0.6f, 1.0f, 0.8f }, seg = { 0.42f, 0.32f, 0.26f };
            for (int i = 0; i < 3; i++)
            {
                float c = Mathf.Clamp01(curl + (i - 1) * 0.05f), a = 0;
                var p = V(fx[i], 0.001f, 0.074f - Mathf.Abs(i - 1) * 0.006f);
                var pts = new Vector3[4];
                var rs = new float[4];
                pts[0] = p;
                rs[0] = fr[i] * 1.05f;
                for (int k = 0; k < 3; k++)
                {
                    a += c * 80f * bend[k] + 4f;
                    var d = V((i - 1) * 0.16f * (1f - c), -Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)).normalized;
                    p += d * fl[i] * seg[k];
                    pts[k + 1] = p;
                    rs[k + 1] = fr[i] * (k == 2 ? 0.98f : 1.02f);
                    if (k < 2) mb.Sphere(p, rs[k + 1], col, 6, 9);
                }
                Noodle(mb, pts, rs, col, 9);
            }
            float tc = thumbCurl >= 0 ? thumbCurl : curl;
            var tp = V(-0.036f, -0.006f, 0.024f);
            var td = Vector3.Lerp(V(-0.78f, -0.2f, 0.6f), V(-0.2f, -0.78f, 0.6f), tc).normalized;
            var t1 = tp + td * 0.036f;
            var td2 = Vector3.Lerp(td, V(0.55f, -0.45f, 0.7f).normalized, 0.25f + tc * 0.5f).normalized;
            mb.Sphere(t1, 0.0175f, col, 6, 9);
            Noodle(mb, new[] { tp, t1, t1 + td2 * 0.027f }, new[] { 0.018f, 0.0175f, 0.0165f }, col, 9);
            mb.Pop();
            if (!right) mb.FlipFrom(tri0);
        }

        internal class ArmP
        {
            public Vector3 at;
            public float len = 0.46f, r0 = 0.055f, r1 = 0.042f, sleeveTo = 1f, sleeveUp = 0.012f, hand = 1.3f;
            // 0 none, 1 sleeve cuff, 2 flared glove
            public Color32 arm, sleeve, handC;
            public int cuff;
            public Action<MB, bool> extra;
        }

        static void Arms(Ctx c, ArmP a)
        {
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1;
                string nm = right ? "ArmR" : "ArmL";
                var t = Node(c, nm, c.body, V(right ? a.at.x : -a.at.x, a.at.y, a.at.z));
                var mb = new MB();
                float L = a.len;
                Vector3 P(float u) => V(0, -L * u, Mathf.Sin(u * Mathf.PI) * 0.008f);
                float R(float u) => Mathf.Lerp(a.r0, a.r1, u) + Mathf.Sin(Mathf.Clamp01(u * 1.6f - 0.6f) * Mathf.PI) * 0.004f;
                void Part(float u0, float u1, float grow, Color32 col, bool b0, bool b1)
                {
                    var p = new Vector3[8];
                    var r = new float[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float u = Mathf.Lerp(u0, u1, i / 7f);
                        p[i] = P(u);
                        r[i] = R(u) + grow;
                    }
                    Noodle(mb, p, r, col, 18, b0, b1);
                }
                if (a.sleeveTo < 0.98f) Part(0, 1, 0, a.arm, a.sleeveTo <= 0, true);
                if (a.sleeveTo > 0)
                {
                    Part(0, a.sleeveTo, a.sleeveUp, a.sleeve, true, false);
                    mb.Torus(P(a.sleeveTo), R(a.sleeveTo) + a.sleeveUp * 0.8f, a.cuff == 1 ? 0.014f
                        : 0.009f, 18, 7, Sh(a.sleeve, a.cuff == 1 ? 0.8f : 0.88f));
                }
                if (a.cuff == 2)
                {
                    // rubber / leather glove: a flared, rolled cuff
                    mb.Cylinder(P(1f) + V(0, 0.0f, 0), 0.075f, a.r1 + 0.006f, a.r1 + 0.024f, 16, a.handC, false);
                    mb.Torus(P(1f) + V(0, 0.075f, 0), a.r1 + 0.022f, 0.009f, 18, 6, Sh(a.handC, 0.9f));
                    mb.Sphere(P(1f), a.r1 + 0.008f, a.handC, 7, 14);
                }
                a.extra?.Invoke(mb, right);
                Mesh(c, nm + "Mesh", mb, t);
                var rot = Quaternion.LookRotation(Vector3.down, right ? Vector3.right : Vector3.left);
                var wrist = P(1f) + V(0, -0.008f, 0);
                var open = new MB();
                Hand(open, wrist, rot, a.hand, 0.26f, a.handC, right, 0.12f);
                var grip = new MB();
                Hand(grip, wrist, rot, a.hand, 0.82f, a.handC, right, 0.7f);
                var og = Mesh(c, nm + "Open", open, t);
                var gg = Mesh(c, nm + "Grip", grip, t);
                gg.SetActive(false);
                var pm = Node(c, "Palm", t, wrist + rot * (V(0, -0.02f, 0.048f) * a.hand));
                var fm = Node(c, "Fist", t, wrist + rot * (BodyArt.FistCentre * a.hand));
                var hd = Node(c, "Hand", t, V(0, wrist.y - 0.0535f * a.hand, 0.012f));
                if (right)
                {
                    c.rig.armR = t;
                    c.rig.gripR = gg;
                    c.rig.openR = og;
                    c.rig.palmR = pm;
                    c.rig.fistR = fm;
                    c.rig.handR = hd;
                }
                else
                {
                    c.rig.armL = t;
                    c.rig.gripL = gg;
                    c.rig.openL = og;
                    c.rig.palmL = pm;
                    c.rig.handL = hd;
                }
            }
        }

        /// <summary>Legs from the hips to the floor; shoe builds the foot with y = 0 at the floor under the ankle.</summary>
        static void Legs(Ctx c, float x, float hip, float r0, float r1, Color32 leg, float pantsTo, Color32 pants, float pantsUp,
            Action<MB, bool> shoe, float splay = 6f)
        {
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1;
                string nm = right ? "LegR" : "LegL";
                var t = Node(c, nm, c.root, V(right ? x : -x, hip, 0));
                var mb = new MB();
                float L = hip - 0.05f;
                void Part(float u1, float grow, Color32 col)
                {
                    var p = new Vector3[7];
                    var r = new float[7];
                    for (int i = 0; i < 7; i++)
                    {
                        float u = i / 6f * u1;
                        p[i] = V(0, -L * u + 0.01f, Mathf.Sin(u * Mathf.PI) * 0.01f);
                        r[i] = Mathf.Lerp(r0, r1, u) + grow;
                    }
                    Noodle(mb, p, r, col, 14, true, false);
                }
                Part(1f, 0, leg);
                if (pantsTo > 0)
                {
                    Part(pantsTo, pantsUp, pants);
                    mb.Torus(V(0, -L * pantsTo + 0.01f, Mathf.Sin(pantsTo * Mathf.PI) * 0.01f),
                        Mathf.Lerp(r0, r1, pantsTo) + pantsUp * 0.85f, 0.011f, 18, 6, Sh(pants, 0.86f));
                }
                mb.Push(V(0, -hip, 0), E(0, right ? splay : -splay, 0));
                shoe(mb, right);
                mb.Pop();
                Mesh(c, nm + "Mesh", mb, t);
                if (right) c.rig.legR = t; else c.rig.legL = t;
            }
        }

        /// <summary>A chunky shoe: rounded sole, puffy upper with a big toe box.</summary>
        static void Shoe(MB mb, float w, float len, float h, Color32 upper, Color32 sole, float soleH = 0.03f, Color32? toe = null)
        {
            float zc = len * 0.5f - 0.075f;
            Soft(mb, V(0, soleH, zc), V(w + 0.008f, soleH, len * 0.5f + 0.008f), sole, 3.2f, 8, 22);
            Upper(mb, V(0, soleH + 0.01f, zc), w, len * 0.5f, h, upper, toe);
        }

        /// <summary>The puffy top of a shoe; the toe cap is its own shell so the colour edge stays crisp.</summary>
        static void Upper(MB mb, Vector3 at, float w, float hl, float h, Color32 col, Color32? toe, float toeDeg = 56f)
        {
            Vector3 Shape(Vector3 d, float g)
            {
                var s = Squ(d, 2.3f);
                return V(s.x * w * (1f + 0.1f * d.z) * g, d.y > 0 ? s.y * h * (1f - 0.22f * Mathf.Max(0, d.z)) * g : s.y * 0.015f,
                    s.z * hl * g);
            }
            BodyArt.Blob(mb, at, d => Shape(d, 1f), 14, 26, (d, p) => col);
            if (!toe.HasValue) return;
            // pole forward: y -> z, z -> -y
            BodyArt.Blob(mb, at, d => Shape(V(d.x, -d.z, d.y), 1.05f), 8, 28, (d, p) => toe.Value, ph => toeDeg * Mathf.Deg2Rad);
        }

        /// <summary>A strap that lies on the front of the body and runs over the shoulder down the back.</summary>
        static void Strap(MB mb, Prof p, float x, float y0, float y1, float r, Color32 c)
        {
            float top = y0;
            while (top < p.Y1 && p.W(top) > Mathf.Abs(x) * 1.03f) top += 0.004f;
            var pts = new List<Vector3>();
            var rr = new List<float>();
            void Add(Vector3 v) { pts.Add(v); rr.Add(r); }
            for (int i = 0; i <= 8; i++)
            {
                float y = Mathf.Lerp(y0, top - 0.012f, i / 8f);
                Add(V(x, y, p.Front(x, y) + r * 0.35f));
            }
            Add(V(x, top + r * 0.4f, 0));
            for (int i = 8; i >= 0; i--)
            {
                float y = Mathf.Lerp(y1, top - 0.012f, i / 8f);
                Add(V(x, y, -p.Back(x, y) - r * 0.35f));
            }
            Noodle(mb, pts.ToArray(), rr.ToArray(), c, 9);
        }

        // ------------------------------------------------------------------ build
        public static CharRig Build(Transform parent, CharLook l, int layer)
        {
            var root = new GameObject("Char");
            root.transform.SetParent(parent, false);
            root.layer = layer;
            var c = new Ctx { rig = root.AddComponent<CharRig>(), root = root.transform, layer = layer, l = l };
            c.rig.hero = true;
            c.rig.bounce = 1f;
            c.jig = root.AddComponent<CharJiggle>();
            c.root = c.rig.size = Node(c, "Size", root.transform, Vector3.zero);
            c.body = c.rig.body = Node(c, "Body", c.root, Vector3.zero);
            switch (l.hero)
            {
                case 0: Finn(c); break;
                case 1: Coral(c); break;
                case 2: Gus(c); break;
                case 3: Blub(c); break;
                case 4: Axel(c); break;
                case 5: Kevin(c); break;
                case 6: Major(c); break;
                case 7: Olga(c); break;
                case 8: Spike(c); break;
                case 9: Dusa(c); break;
                case 10: Duke(c); break;
                default: Lou(c); break;
            }
            Mesh(c, "Torso", c.torso, c.body);
            Mesh(c, "HeadMesh", c.skull, c.head);
            // eyes near the camera's height
            float eye = c.head.localPosition.y + 0.2f;
            if (c.rig.eyes != null && c.rig.eyes.childCount > 0)
            {
                float y = 0;
                for (int i = 0; i < c.rig.eyes.childCount; i++) y += c.root.InverseTransformPoint(c.rig.eyes.GetChild(i).position).y;
                eye = y / c.rig.eyes.childCount;
            }
            c.rig.EyeY = eye;
            c.rig.sizeK = Mathf.Clamp(Mathf.Lerp(eye, NetPlayer.EyeH, 0.65f) / eye, 1f, 1.32f);
            c.rig.Fit(false);
            c.rig.rends = root.GetComponentsInChildren<Renderer>(true);
            return c.rig;
        }

        static Transform Head(Ctx c, float y, float z = 0)
        {
            c.head = c.rig.head = Node(c, "Head", c.body, V(0, y, z));
            return c.head;
        }
    }
}

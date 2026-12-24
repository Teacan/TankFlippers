using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Procedural mesh builder with a transform stack and sub-meshes.</summary>
    public class MB
    {
        public readonly List<Vector3> V = new List<Vector3>(1024);
        public readonly List<Vector3> N = new List<Vector3>(1024);
        public readonly List<Vector2> UV = new List<Vector2>(1024);
        public readonly List<Color32> C = new List<Color32>(1024);
        readonly List<List<int>> subs = new List<List<int>> { new List<int>(2048) };
        int sub;
        Matrix4x4 m = Matrix4x4.identity;
        Matrix4x4 mN = Matrix4x4.identity;
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

        public int VertCount => V.Count;

        // ---------------------------------------------------------------- no z-fighting
        // Every flat face (boxes, quads, the flats of rounded boxes) is remembered: first corner, and the vertex step to its far
        // edge (0 = four corners in a row). Before the mesh is made, faces that lie exactly in the plane of an earlier face, look
        // the same way and overlap it in another colour are lifted off it by half a millimetre: what was built later is the
        // detail that was meant to be on top.
        struct Face { public int v, row, sub, disc; }
        readonly List<Face> faces = new List<Face>();
        const float Fight = 0.0003f, Lift = 0.0005f;
        /// <summary>Tests: faces lifted so far, and the time spent on it (ms).</summary>
        public static int Lifted;
        public static double LiftMs;
        /// <summary>Off for art that is flush on purpose or rebuilt all the time.</summary>
        public bool keepFlush;

        static int[] zOrder = new int[0];
        static float[] zArea = new float[0];
        static int[] zHead = new int[0], zNext = new int[0];
        static float[] zD = new float[0];
        static int[] zKey = new int[0];
        static readonly List<int> zUsed = new List<int>();

        static int ZHash(Vector3 n, int bin)
        {
            unchecked
            {
                return ((Mathf.RoundToInt(n.x * 90f) * 73856093) ^ (Mathf.RoundToInt(n.y * 90f) * 19349663) ^ (Mathf.RoundToInt(n.z * 90f)
                    * 83492791) ^ (bin * 805306457)) & 0x7fffffff;
            }
        }

        // a round face: its ring as a polygon, for the same test
        static readonly List<Vector3> pa = new List<Vector3>(), pb = new List<Vector3>();
        void Poly(Face f, List<Vector3> o)
        {
            o.Clear();
            if (f.disc > 0)
            {
                for (int i = 0; i < f.disc; i++) o.Add(V[f.v + 1 + i]);
                return;
            }
            Corners(f, out int a, out int b, out int c, out int d);
            o.Add(V[a]);
            o.Add(V[b]);
            o.Add(V[c]);
            o.Add(V[d]);
        }

        static bool Apart(List<Vector3> p, List<Vector3> q, Vector3 n)
        {
            for (int i = 0; i < p.Count; i++)
            {
                var ax = Vector3.Cross(n, p[(i + 1) % p.Count] - p[i]);
                float l = ax.magnitude;
                if (l < 1e-6f) continue;
                ax /= l;
                float a0 = float.MaxValue, a1 = -a0, b0 = a0, b1 = -a0;
                foreach (var v in p)
                {
                    float t = Vector3.Dot(ax, v);
                    if (t < a0) a0 = t;
                    if (t > a1) a1 = t;
                }
                foreach (var v in q)
                {
                    float t = Vector3.Dot(ax, v);
                    if (t < b0) b0 = t;
                    if (t > b1) b1 = t;
                }
                if (Mathf.Min(a1, b1) - Mathf.Max(a0, b0) < 0.0002f) return true;
            }
            return false;
        }

        void Corners(Face f, out int a, out int b, out int c, out int d)
        {
            a = f.v;
            b = f.v + 1;
            if (f.row == 0) { c = f.v + 2; d = f.v + 3; } else { c = f.v + f.row + 1; d = f.v + f.row; }
        }

        /// <summary>Two flat quads in one plane really overlap (separating axis test, touching edges don't count).</summary>
        bool Overlap(Face f, Face g, Vector3 n)
        {
            if (f.disc > 0 || g.disc > 0)
            {
                Poly(f, pa);
                Poly(g, pb);
                return !Apart(pa, pb, n) && !Apart(pb, pa, n);
            }
            Corners(f, out int a0, out int a1, out int a2, out int a3);
            Corners(g, out int b0, out int b1, out int b2, out int b3);
            Vector3 p0 = V[a0], p1 = V[a1], p2 = V[a2], p3 = V[a3], q0 = V[b0], q1 = V[b1], q2 = V[b2], q3 = V[b3];
            const float e = 0.0002f;
            if (Mathf.Max(Mathf.Max(p0.x, p1.x), Mathf.Max(p2.x, p3.x)) < Mathf.Min(Mathf.Min(q0.x, q1.x), Mathf.Min(q2.x, q3.x)) - e
                || Mathf.Max(Mathf.Max(q0.x, q1.x), Mathf.Max(q2.x, q3.x)) < Mathf.Min(Mathf.Min(p0.x, p1.x), Mathf.Min(p2.x, p3.x)) - e)
                return false;
            if (Mathf.Max(Mathf.Max(p0.y, p1.y), Mathf.Max(p2.y, p3.y)) < Mathf.Min(Mathf.Min(q0.y, q1.y), Mathf.Min(q2.y, q3.y)) - e
                || Mathf.Max(Mathf.Max(q0.y, q1.y), Mathf.Max(q2.y, q3.y)) < Mathf.Min(Mathf.Min(p0.y, p1.y), Mathf.Min(p2.y, p3.y)) - e)
                return false;
            if (Mathf.Max(Mathf.Max(p0.z, p1.z), Mathf.Max(p2.z, p3.z)) < Mathf.Min(Mathf.Min(q0.z, q1.z), Mathf.Min(q2.z, q3.z)) - e
                || Mathf.Max(Mathf.Max(q0.z, q1.z), Mathf.Max(q2.z, q3.z)) < Mathf.Min(Mathf.Min(p0.z, p1.z), Mathf.Min(p2.z, p3.z)) - e)
                return false;
            for (int k = 0; k < 4; k++)
            {
                var ax = k == 0 ? p1 - p0 : k == 1 ? p3 - p0 : k == 2 ? q1 - q0 : q3 - q0;
                ax = Vector3.Cross(n, ax);
                float l = ax.magnitude;
                if (l < 1e-6f) continue;
                ax /= l;
                float a = Vector3.Dot(ax, p0), b = Vector3.Dot(ax, p1), c = Vector3.Dot(ax, p2), d = Vector3.Dot(ax, p3);
                float s = Vector3.Dot(ax, q0), t = Vector3.Dot(ax, q1), u = Vector3.Dot(ax, q2), w = Vector3.Dot(ax, q3);
                if (Mathf.Min(Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)), Mathf.Max(Mathf.Max(s, t), Mathf.Max(u, w)))
                    - Mathf.Max(Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)), Mathf.Min(Mathf.Min(s, t), Mathf.Min(u, w))) < e)
                    return false;
            }
            return true;
        }

        void NoFights()
        {
            int nf = faces.Count;
            if (nf < 2 || keepFlush) return;
            double t0 = Time.realtimeSinceStartupAsDouble;
            // biggest first: whatever is smaller is the detail on top (same size: the later one)
            if (zOrder.Length < nf) { zOrder = new int[nf * 5 / 4 + 16]; zArea = new float[zOrder.Length]; }
            for (int i = 0; i < nf; i++)
            {
                var f = faces[i];
                float ar;
                if (f.disc > 0) ar = Mathf.PI * (V[f.v + 1] - V[f.v]).sqrMagnitude;
                else
                {
                    Corners(f, out int a, out int b, out int c, out int d);
                    ar = Vector3.Cross(V[b] - V[a], V[d] - V[a]).magnitude;
                }
                zOrder[i] = i;
                zArea[i] = -ar * (1f - i * 1e-7f);
            }
            System.Array.Sort(zArea, zOrder, 0, nf);
            int size = 64;
            while (size < nf * 2) size <<= 1;
            if (zHead.Length < size)
            {
                zHead = new int[size];
                for (int i = 0; i < size; i++) zHead[i] = -1;
            }
            if (zNext.Length < nf)
            {
                zNext = new int[nf * 5 / 4 + 16];
                zD = new float[zNext.Length];
                zKey = new int[zNext.Length];
            }
            int mask = zHead.Length - 1;
            zUsed.Clear();
            for (int s = 0; s < nf; s++)
            {
                int i = zOrder[s];
                var f = faces[i];
                var n = N[f.v];
                float d = Vector3.Dot(n, V[f.v]), lifted = 0;
                var col = C[f.v];
                for (int round = 0; round < 8; round++)
                {
                    float bf = d * 1000f;
                    int bin = Mathf.FloorToInt(bf);
                    float fr = bf - bin;
                    float up = 0;
                    int from = fr < Fight * 1000f ? -1 : 0, to = fr > 1f - Fight * 1000f ? 1 : 0;
                    for (int o = from; o <= to; o++)
                    {
                        int key = ZHash(n, bin + o);
                        for (int j = zHead[key & mask]; j >= 0; j = zNext[j])
                        {
                            if (zKey[j] != key || Mathf.Abs(zD[j] - d) > Fight) continue;
                            var g = faces[j];
                            var gc = C[g.v];
                            // same colour: nobody can tell
                            if (g.sub == f.sub && gc.r == col.r && gc.g == col.g && gc.b == col.b && gc.a == col.a) continue;
                            if (Vector3.Dot(N[g.v], n) < 0.9995f || !Overlap(f, g, n)) continue;
                            up = Mathf.Max(up, zD[j] + Lift - d);
                        }
                    }
                    if (up <= 0) break;
                    lifted += up;
                    d += up;
                    if (f.disc > 0)
                    {
                        for (int q = 0; q <= f.disc + 1; q++) V[f.v + q] += n * up;
                        continue;
                    }
                    Corners(f, out int a, out int b, out int c, out int e);
                    V[a] += n * up;
                    V[b] += n * up;
                    V[c] += n * up;
                    V[e] += n * up;
                }
                if (lifted > 0) Lifted++;
                int k = ZHash(n, Mathf.FloorToInt(d * 1000f)), h = k & mask;
                zD[i] = d;
                zKey[i] = k;
                if (zHead[h] < 0) zUsed.Add(h);
                zNext[i] = zHead[h];
                zHead[h] = i;
            }
            foreach (var h in zUsed) zHead[h] = -1;
            double ms = (Time.realtimeSinceStartupAsDouble - t0) * 1000.0;
            LiftMs += ms;
            LoadProf.fightMs += ms;
        }

        void CopyFaces(MB o, int baseV)
        {
            foreach (var f in o.faces) faces.Add(new Face { v = f.v + baseV, row = f.row, sub = sub, disc = f.disc });
        }

        public void Sub(int i)
        {
            while (subs.Count <= i) subs.Add(new List<int>(512));
            sub = i;
        }

        public void Push(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            stack.Push(m);
            m = m * Matrix4x4.TRS(pos, rot, scale);
            mN = m.inverse.transpose;
        }

        public void Push(Vector3 pos, Quaternion rot) => Push(pos, rot, Vector3.one);
        public void Push(Vector3 pos) => Push(pos, Quaternion.identity, Vector3.one);

        public void Push(Matrix4x4 mat)
        {
            stack.Push(m);
            m = m * mat;
            mN = m.inverse.transpose;
        }

        public void Pop()
        {
            m = stack.Pop();
            mN = m.inverse.transpose;
        }

        public int Vert(Vector3 p, Vector3 n, Vector2 uv, Color32 c)
        {
            V.Add(m.MultiplyPoint3x4(p));
            Vector3 nn = mN.MultiplyVector(n);
            N.Add(nn.sqrMagnitude > 1e-12f ? nn.normalized : Vector3.up);
            UV.Add(uv);
            C.Add(c);
            return V.Count - 1;
        }

        /// <summary>Triangle indices so far in the current sub-mesh; with <see cref="FlipFrom"/> for mirrored parts.</summary>
        public int TriCount => subs[sub].Count;

        /// <summary>Turns round every triangle added since <paramref name="start"/>: a part built under a mirroring Push
        /// (a left hand) comes out inside out otherwise, and only its far side is drawn.</summary>
        public void FlipFrom(int start)
        {
            var t = subs[sub];
            for (int i = start; i + 2 < t.Count; i += 3)
            {
                int k = t[i + 1];
                t[i + 1] = t[i + 2];
                t[i + 2] = k;
            }
        }

        /// <summary>From vertex `start` on: UV = the vertex' own (x, z).</summary>
        public void UVFromXZ(int start)
        {
            for (int i = start; i < V.Count; i++) UV[i] = new Vector2(V[i].x, V[i].z);
        }

        public void Tri(int a, int b, int c)
        {
            var t = subs[sub];
            t.Add(a);
            t.Add(b);
            t.Add(c);
        }

        public void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        // ---------------------------------------------------------------- primitives
        public void QuadFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color32 c, bool doubleSided = false)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p3 - p0).normalized;
            int a = Vert(p0, n, new Vector2(0, 0), c);
            int b = Vert(p1, n, new Vector2(1, 0), c);
            int cc = Vert(p2, n, new Vector2(1, 1), c);
            int d = Vert(p3, n, new Vector2(0, 1), c);
            Quad(a, b, cc, d);
            faces.Add(new Face { v = a, sub = sub });
            if (doubleSided)
            {
                int a2 = Vert(p0, -n, new Vector2(0, 0), c);
                int b2 = Vert(p1, -n, new Vector2(1, 0), c);
                int c2 = Vert(p2, -n, new Vector2(1, 1), c);
                int d2 = Vert(p3, -n, new Vector2(0, 1), c);
                Quad(a2, d2, c2, b2);
                faces.Add(new Face { v = a2, sub = sub });
            }
        }

        static readonly Vector3[] boxN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public void Box(Vector3 center, Vector3 size, Color32 c)
        {
            Vector3 h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = boxN[f];
                Vector3 u, v;
                FaceBasis(n, out u, out v);
                Vector3 fc = center + Vector3.Scale(n, h);
                Vector3 hu = Vector3.Scale(u, h);
                Vector3 hv = Vector3.Scale(v, h);
                float su = Mathf.Abs(Vector3.Dot(u, size)), sv = Mathf.Abs(Vector3.Dot(v, size));
                int a = Vert(fc - hu - hv, n, new Vector2(0, 0), c);
                int b = Vert(fc + hu - hv, n, new Vector2(su, 0), c);
                int cc = Vert(fc + hu + hv, n, new Vector2(su, sv), c);
                int d = Vert(fc - hu + hv, n, new Vector2(0, sv), c);
                Quad(a, b, cc, d);
                faces.Add(new Face { v = a, sub = sub });
            }
        }

        /// <summary>Rounded box: subdivided cube projected onto a rounded shell (smooth normals).</summary>
        public void RoundBox(Vector3 center, Vector3 size, float radius, Color32 c, int seg = 3)
        {
            Vector3 h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f);
            Vector3 inner = h - Vector3.one * radius;
            int res = seg * 2 + 1;
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = boxN[f];
                Vector3 u, v;
                FaceBasis(n, out u, out v);
                int start = V.Count;
                for (int j = 0; j <= res; j++)
                    for (int i = 0; i <= res; i++)
                    {
                        float fu = (float)i / res * 2f - 1f;
                        float fv = (float)j / res * 2f - 1f;
                        // distribute vertices: put more near edges
                        fu = Spread(fu, seg, res);
                        fv = Spread(fv, seg, res);
                        Vector3 p = Vector3.Scale(n, h) + Vector3.Scale(u, h) * fu + Vector3.Scale(v, h) * fv;
                        Vector3 cl = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - cl;
                        Vector3 nn = d.sqrMagnitude > 1e-10f ? d.normalized : n;
                        Vector3 q = cl + nn * radius;
                        Vert(center + q, nn, new Vector2((float)i / res, (float)j / res), c);
                    }
                for (int j = 0; j < res; j++)
                    for (int i = 0; i < res; i++)
                    {
                        int a = start + j * (res + 1) + i;
                        Quad(a, a + 1, a + res + 2, a + res + 1);
                    }
                faces.Add(new Face { v = start + seg * (res + 1) + seg, row = res + 1, sub = sub }); // the flat middle
            }
        }

        static void FaceBasis(Vector3 n, out Vector3 u, out Vector3 v)
        {
            if (Mathf.Abs(n.y) > 0.5f) { u = Vector3.right; v = n.y > 0 ? Vector3.back : Vector3.forward; }
            else { u = Vector3.Cross(Vector3.up, n); v = Vector3.up; }
        }

        static float Spread(float f, int seg, int res)
        {
            // map evenly spaced [-1,1] so that the middle quad is large and edge quads are small
            float s = Mathf.Sign(f);
            float a = Mathf.Abs(f);
            float edge = (float)seg / res * 2f; // portion used by rounding
            if (a > 1f - edge) return f; // edge segments evenly spaced
            return s * Mathf.Lerp(0, 1f - edge, a / Mathf.Max(0.0001f, 1f - edge));
        }

        public void Cylinder(Vector3 baseC, float height, float rBottom, float rTop, int seg, Color32 c, bool caps = true, int rings = 1)
        {
            int start = V.Count;
            float slope = (rBottom - rTop) / Mathf.Max(0.0001f, height);
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float rad = Mathf.Lerp(rBottom, rTop, t);
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 n = (dir + Vector3.up * slope).normalized;
                    Vert(baseC + dir * rad + Vector3.up * height * t, n, new Vector2((float)i / seg, t), c);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + r * (seg + 1) + i;
                    int b = a + seg + 1;
                    Quad(a, b, b + 1, a + 1);
                }
            if (caps)
            {
                if (rTop > 0.0001f) Disc(baseC + Vector3.up * height, rTop, seg, Vector3.up, c);
                if (rBottom > 0.0001f) Disc(baseC, rBottom, seg, Vector3.down, c);
            }
        }

        public void Disc(Vector3 center, float r, int seg, Vector3 normal, Color32 c)
        {
            Quaternion q = Quaternion.FromToRotation(Vector3.up, normal);
            int ci = Vert(center, normal, new Vector2(0.5f, 0.5f), c);
            int start = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                Vector3 d = q * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vert(center + d * r, normal, new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f), c);
            }
            for (int i = 0; i < seg; i++)
            {
                Tri(ci, start + i + 1, start + i);
            }
            faces.Add(new Face { v = ci, disc = seg, sub = sub });
        }

        public void Sphere(Vector3 center, Vector3 radii, int lat, int lon, Color32 c)
        {
            int start = V.Count;
            for (int y = 0; y <= lat; y++)
            {
                float v = (float)y / lat;
                float th = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = (float)x / lon;
                    float ph = u * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    Vector3 p = Vector3.Scale(d, radii);
                    Vector3 n = new Vector3(d.x / Mathf.Max(radii.x, 1e-4f), d.y / Mathf.Max(radii.y, 1e-4f),
                        d.z / Mathf.Max(radii.z, 1e-4f)).normalized;
                    Vert(center + p, n, new Vector2(u, 1 - v), c);
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x;
                    int b = a + lon + 1;
                    Quad(a, a + 1, b + 1, b);
                }
        }

        public void Sphere(Vector3 center, float r, Color32 c, int lat = 10, int lon = 14) => Sphere(center, Vector3.one * r, lat, lon, c);
        public void Sphere(Vector3 center, Vector3 radii, Color32 c, int lat = 10, int lon = 14) => Sphere(center, radii, lat, lon, c);

        public void Capsule(Vector3 center, float height, float radius, Color32 c, int seg = 12)
        {
            float half = Mathf.Max(0, height * 0.5f - radius);
            int lat = seg / 2 + 1;
            int start = V.Count;
            int rows = 0;
            for (int y = 0; y <= lat * 2 + 1; y++)
            {
                float th;
                float off;
                if (y <= lat) { th = (float)y / lat * Mathf.PI * 0.5f; off = half; }
                else { th = Mathf.PI * 0.5f + (float)(y - lat - 1) / lat * Mathf.PI * 0.5f; off = -half; }
                for (int x = 0; x <= seg; x++)
                {
                    float ph = (float)x / seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    Vert(center + d * radius + Vector3.up * off, d, new Vector2((float)x / seg, (float)y / (lat * 2 + 1)), c);
                }
                rows++;
            }
            for (int y = 0; y < rows - 1; y++)
                for (int x = 0; x < seg; x++)
                {
                    int a = start + y * (seg + 1) + x;
                    int b = a + seg + 1;
                    Quad(a, a + 1, b + 1, b);
                }
        }

        public void Torus(Vector3 center, float R, float r, int segU, int segV, Color32 c, float arc = 1f)
        {
            int start = V.Count;
            for (int i = 0; i <= segU; i++)
            {
                float u = (float)i / segU * Mathf.PI * 2f * arc;
                Vector3 cu = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                for (int j = 0; j <= segV; j++)
                {
                    float v = (float)j / segV * Mathf.PI * 2f;
                    Vector3 n = cu * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                    Vert(center + cu * R + n * r, n, new Vector2((float)i / segU, (float)j / segV), c);
                }
            }
            for (int i = 0; i < segU; i++)
                for (int j = 0; j < segV; j++)
                {
                    int a = start + i * (segV + 1) + j;
                    int b = a + segV + 1;
                    Quad(a, a + 1, b + 1, b);
                }
        }

        /// <summary>Surface of revolution around Y. profile.x = radius, profile.y = height.</summary>
        public void Lathe(IList<Vector2> profile, int seg, Color32 c, float twist = 0f)
        {
            int start = V.Count;
            int n = profile.Count;
            for (int j = 0; j < n; j++)
            {
                Vector2 p = profile[j];
                Vector2 prev = profile[Mathf.Max(0, j - 1)];
                Vector2 next = profile[Mathf.Min(n - 1, j + 1)];
                Vector2 tan = (next - prev).normalized;
                Vector2 n2 = new Vector2(tan.y, -tan.x); // outward
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f + twist * j;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 nn = dir * n2.x + Vector3.up * n2.y;
                    Vert(dir * p.x + Vector3.up * p.y, nn, new Vector2((float)i / seg, (float)j / (n - 1)), c);
                }
            }
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + j * (seg + 1) + i;
                    int b = a + seg + 1;
                    Quad(a, b, b + 1, a + 1);
                }
        }

        /// <summary>Tube swept along a path. radius per point. Uses parallel transport frames.</summary>
        public void Tube(IList<Vector3> path, IList<float> radius, int seg, Color32 c, bool capEnds = true, IList<Color32> colors = null)
        {
            int n = path.Count;
            if (n < 2) return;
            int start = V.Count;
            Vector3 t0 = (path[1] - path[0]).normalized;
            Vector3 nrm = Vector3.Cross(t0, Mathf.Abs(t0.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            for (int j = 0; j < n; j++)
            {
                Vector3 t = j == 0 ? t0 : (j == n - 1 ? (path[j] - path[j - 1]).normalized : (path[j + 1] - path[j - 1]).normalized);
                if (j > 0)
                {
                    // parallel transport
                    nrm = Vector3.ProjectOnPlane(nrm, t).normalized;
                    if (nrm.sqrMagnitude < 1e-6f) nrm = Vector3.Cross(t, Vector3.up).normalized;
                }
                Vector3 bin = Vector3.Cross(t, nrm);
                Color32 cc = colors != null ? colors[j] : c;
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    Vector3 d = nrm * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Vert(path[j] + d * radius[j], d, new Vector2((float)i / seg, (float)j / (n - 1)), cc);
                }
            }
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + j * (seg + 1) + i;
                    int b = a + seg + 1;
                    Quad(a, a + 1, b + 1, b);
                }
            if (capEnds)
            {
                if (radius[0] > 0.0001f) CapRing(path[0], -(path[1] - path[0]).normalized, start, seg, colors != null ? colors[0] : c);
                if (radius[n - 1] > 0.0001f)
                    CapRing(path[n - 1], (path[n - 1] - path[n - 2]).normalized, start + (n - 1) * (seg + 1), seg,
                        colors != null ? colors[n - 1]
                            : c);
            }
        }

        void CapRing(Vector3 centerLocal, Vector3 dirLocal, int ringStart, int seg, Color32 c)
        {
            // ring verts are already transformed; build cap in world (builder) space
            Vector3 cw = m.MultiplyPoint3x4(centerLocal);
            Vector3 nw = mN.MultiplyVector(dirLocal).normalized;
            V.Add(cw);
            N.Add(nw);
            UV.Add(new Vector2(0.5f, 0.5f));
            C.Add(c);
            int ci = V.Count - 1;
            int s = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                V.Add(V[ringStart + i]);
                N.Add(nw);
                UV.Add(Vector2.zero);
                C.Add(c);
            }
            for (int i = 0; i < seg; i++)
            {
                // orientation check
                Vector3 a = V[s + i] - cw, b = V[s + i + 1] - cw;
                if (Vector3.Dot(Vector3.Cross(a, b), nw) > 0) Tri(ci, s + i, s + i + 1);
                else Tri(ci, s + i + 1, s + i);
            }
        }

        public void Cone(Vector3 baseC, float height, float r, int seg, Color32 c, bool cap = true)
        {
            Cylinder(baseC, height, r, 0.0001f, seg, c, false);
            if (cap) Disc(baseC, r, seg, Vector3.down, c);
        }

        /// <summary>Flat double-sided polygon fan in the XY plane (shape must be star-shaped around centroid).</summary>
        public void FlatFan(IList<Vector3> outline, Vector3 centroid, Color32 inner, Color32 outer, Vector3 normal)
        {
            Vector3 wn = outline.Count > 1 ? Vector3.Cross(outline[0] - centroid, outline[1] - centroid).normalized : normal;
            if (wn.sqrMagnitude < 0.5f) wn = normal;
            for (int side = 0; side < 2; side++)
            {
                Vector3 n = side == 0 ? wn : -wn;
                int ci = Vert(centroid, n, new Vector2(0.5f, 0.5f), inner);
                int s = V.Count;
                for (int i = 0; i < outline.Count; i++) Vert(outline[i], n, new Vector2((float)i / outline.Count, 1), outer);
                for (int i = 0; i < outline.Count - 1; i++)
                {
                    if (side == 0) Tri(ci, s + i, s + i + 1); else Tri(ci, s + i + 1, s + i);
                }
            }
        }

        /// <summary>Double-sided ribbon strip between two polylines.</summary>
        public void Strip(IList<Vector3> a, IList<Vector3> b, IList<Color32> ca, IList<Color32> cb)
        {
            int n = Mathf.Min(a.Count, b.Count);
            for (int side = 0; side < 2; side++)
            {
                int s = V.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 t = (i < n - 1 ? a[i + 1] - a[i] : a[i] - a[i - 1]);
                    Vector3 w = b[i] - a[i];
                    Vector3 nn = Vector3.Cross(t, w).normalized;
                    if (side == 1) nn = -nn;
                    Vert(a[i], nn, new Vector2((float)i / (n - 1), 0), ca[i]);
                    Vert(b[i], nn, new Vector2((float)i / (n - 1), 1), cb[i]);
                }
                for (int i = 0; i < n - 1; i++)
                {
                    int p = s + i * 2;
                    if (side == 0) Quad(p, p + 2, p + 3, p + 1);
                    else Quad(p, p + 1, p + 3, p + 2);
                }
            }
        }

        /// <summary>Grid plane in XZ (y up), subdivided, with height function.</summary>
        public void Grid(Vector3 center, Vector2 size, int nx, int nz, Color32 c, System.Func<float, float, float> height = null,
            System.Func<float, float, Color32> color = null)
        {
            int start = V.Count;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = (float)i / nx, v = (float)j / nz;
                    float x = (u - 0.5f) * size.x, z = (v - 0.5f) * size.y;
                    float y = height != null ? height(x, z) : 0;
                    Vert(center + new Vector3(x, y, z), Vector3.up, new Vector2(u, v), color != null ? color(x, z) : c);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = start + j * (nx + 1) + i;
                    Quad(a, a + nx + 1, a + nx + 2, a + 1);
                }
            if (height != null)
            {
                // recompute normals by finite differences
                float dx = size.x / nx, dz = size.y / nz;
                for (int j = 0; j <= nz; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float x = ((float)i / nx - 0.5f) * size.x, z = ((float)j / nz - 0.5f) * size.y;
                        float hL = height(x - dx, z), hR = height(x + dx, z), hD = height(x, z - dz), hU = height(x, z + dz);
                        Vector3 n = new Vector3(hL - hR, 2 * Mathf.Min(dx, dz), hD - hU).normalized;
                        int idx = start + j * (nx + 1) + i;
                        N[idx] = mN.MultiplyVector(n).normalized;
                    }
            }
        }

        public void Append(Mesh mesh, Matrix4x4 mat, Color32 tint, int submeshTarget = -1)
        {
            var vs = mesh.vertices;
            var ns = mesh.normals;
            var uvs = mesh.uv;
            var cs = mesh.colors32;
            int prevSub = sub;
            Push(mat);
            int baseIdx = V.Count;
            for (int i = 0; i < vs.Length; i++)
            {
                Color32 c = cs != null && cs.Length == vs.Length ? Mul(cs[i], tint) : tint;
                Vert(vs[i], ns != null && ns.Length == vs.Length ? ns[i]
                    : Vector3.up, uvs != null && uvs.Length == vs.Length ? uvs[i] : Vector2.zero, c);
            }
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                Sub(submeshTarget >= 0 ? submeshTarget : s);
                var tris = mesh.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3) Tri(baseIdx + tris[i], baseIdx + tris[i + 1], baseIdx + tris[i + 2]);
            }
            Pop();
            Sub(prevSub);
        }

        /// <summary>Copies another builder's geometry (all of it into the current sub-mesh) at a position and yaw.</summary>
        public void Add(MB o, Vector3 pos, float yaw)
        {
            Push(pos, Quaternion.Euler(0, yaw, 0));
            int b = V.Count;
            for (int i = 0; i < o.V.Count; i++) Vert(o.V[i], o.N[i], o.UV[i], o.C[i]);
            CopyFaces(o, b);
            foreach (var s in o.subs) for (int i = 0; i + 2 < s.Count; i += 3) Tri(b + s[i], b + s[i + 1], b + s[i + 2]);
            Pop();
        }

        /// <summary>Copies another builder's geometry at a position, yaw and uniform scale, its colours blended toward
        /// <paramref name="fade"/> by <paramref name="t"/> (distance haze).</summary>
        public void Add(MB o, Vector3 pos, float yaw, float scale, Color32 fade, float t)
        {
            Push(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
            int b = V.Count;
            CopyFaces(o, b);
            for (int i = 0; i < o.V.Count; i++) Vert(o.V[i], o.N[i], o.UV[i], t > 0f ? Color32.Lerp(o.C[i], fade, t) : o.C[i]);
            foreach (var s in o.subs) for (int i = 0; i + 2 < s.Count; i += 3) Tri(b + s[i], b + s[i + 1], b + s[i + 2]);
            Pop();
        }

        public static Color32 Mul(Color32 a, Color32 b) =>
            new Color32((byte)(a.r * b.r / 255), (byte)(a.g * b.g / 255), (byte)(a.b * b.b / 255), (byte)(a.a * b.a / 255));

        /// <summary>Empties the builder so it can be reused (e.g. for a mesh rebuilt every frame).</summary>
        public void Clear()
        {
            V.Clear();
            N.Clear();
            UV.Clear();
            C.Clear();
            faces.Clear();
            foreach (var s in subs) s.Clear();
            sub = 0;
            stack.Clear();
            m = Matrix4x4.identity;
            mN = Matrix4x4.identity;
        }

        /// <summary>Writes the built geometry into an existing mesh (no new Mesh allocation).</summary>
        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, UV);
            mesh.SetColors(C);
            mesh.subMeshCount = 1;
            mesh.SetTriangles(subs[0], 0, false);
            mesh.RecalculateBounds();
        }

        public Mesh ToMesh(string name = "mesh")
        {
            NoFights();
            double t0 = LoadProf.Now;
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, UV);
            mesh.SetColors(C);
            int used = 0;
            for (int i = 0; i < subs.Count; i++) if (subs[i].Count > 0 || i == 0) used = i + 1;
            mesh.subMeshCount = used;
            for (int i = 0; i < used; i++) mesh.SetTriangles(subs[i], i, false);
            mesh.RecalculateBounds();
            LoadProf.meshMs += LoadProf.Now - t0;
            LoadProf.meshes++;
            LoadProf.verts += V.Count;
            return mesh;
        }

        /// <summary>One big thing in pieces of `size` metres, so that only what is in view has to be drawn. Faces that share a plane are
        /// taken care of first.</summary>
        public List<MB> Cells(float size)
        {
            NoFights();
            var cells = new SortedDictionary<int, MB>();
            var maps = new Dictionary<int, Dictionary<int, int>>();
            for (int s = 0; s < subs.Count; s++)
                for (int i = 0; i + 2 < subs[s].Count; i += 3)
                {
                    var c = (V[subs[s][i]] + V[subs[s][i + 1]] + V[subs[s][i + 2]]) / 3f;
                    int key = (Mathf.FloorToInt(c.x / size) + 500) * 1000 + Mathf.FloorToInt(c.z / size) + 500;
                    if (!cells.TryGetValue(key, out var mb))
                    {
                        cells[key] = mb = new MB { keepFlush = true };
                        maps[key] = new Dictionary<int, int>();
                    }
                    var map = maps[key];
                    while (mb.subs.Count <= s) mb.subs.Add(new List<int>());
                    for (int k = 0; k < 3; k++)
                    {
                        int v = subs[s][i + k];
                        if (!map.TryGetValue(v, out int n))
                        {
                            map[v] = n = mb.V.Count;
                            mb.V.Add(V[v]);
                            mb.N.Add(N[v]);
                            mb.UV.Add(UV[v]);
                            mb.C.Add(C[v]);
                        }
                        mb.subs[s].Add(n);
                    }
                }
            return new List<MB>(cells.Values);
        }
    }
}

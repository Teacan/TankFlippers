using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>No z-fighting: faces that share a plane are lifted apart when the mesh is made.</summary>
    public partial class MB
    {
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
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A rectangle on the plan (x/z) that may be turned any way: a house in a bend, a garden, a car park.</summary>
    public struct Box2
    {
        /// <summary>Its middle, the way it faces (unit length), half its width and half its depth.</summary>
        public Vector2 c, f;
        public float hx, hz;

        public Box2(Vector2 c, Vector2 f, float hx, float hz)
        {
            this.c = c;
            this.f = f;
            this.hx = hx;
            this.hz = hz;
        }

        public static implicit operator Box2(Rect r) => new Box2(r.center, Vector2.up, r.width * 0.5f, r.height * 0.5f);

        /// <summary>The part x0..x1, z0..z1 of the space at `at` that is turned by `yaw`.</summary>
        public static Box2 Of(Vector3 at, float yaw, float x0, float x1, float z0, float z1)
        {
            float a = yaw * Mathf.Deg2Rad;
            var b = new Box2(new Vector2(at.x, at.z), new Vector2(Mathf.Sin(a), Mathf.Cos(a)), (x1 - x0) * 0.5f, (z1 - z0) * 0.5f);
            b.c = b.P((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
            return b;
        }

        /// <summary>To its right.</summary>
        public Vector2 R => new Vector2(f.y, -f.x);
        /// <summary>From its own space to the plan.</summary>
        public Vector2 P(float x, float z) => new Vector2(c.x + f.y * x + f.x * z, c.y - f.x * x + f.y * z);
        /// <summary>From the plan to its own space.</summary>
        public Vector2 In(float x, float z)
        {
            x -= c.x;
            z -= c.y;
            return new Vector2(x * f.y - z * f.x, x * f.x + z * f.y);
        }

        public float Radius => Mathf.Sqrt(hx * hx + hz * hz);
        public Box2 Grown(float m) => new Box2(c, f, hx + m, hz + m);

        public bool Contains(float x, float z)
        {
            var p = In(x, z);
            return Mathf.Abs(p.x) <= hx && Mathf.Abs(p.y) <= hz;
        }

        /// <summary>How far a point is from it (0 inside).</summary>
        public float Dist(float x, float z)
        {
            var p = In(x, z);
            float dx = Mathf.Max(Mathf.Abs(p.x) - hx, 0f), dz = Mathf.Max(Mathf.Abs(p.y) - hz, 0f);
            return dx == 0 ? dz : dz == 0 ? dx : Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Do they overlap, or come closer to each other than m?</summary>
        public bool Hits(in Box2 o, float m = 0f)
        {
            float dx = o.c.x - c.x, dz = o.c.y - c.y, far = Radius + o.Radius + m;
            if (dx * dx + dz * dz > far * far) return false;
            float k = Mathf.Abs(f.x * o.f.x + f.y * o.f.y), s = Mathf.Abs(f.x * o.f.y - f.y * o.f.x);
            const float E = 1e-4f;
            return Mathf.Abs(dx * f.y - dz * f.x) < hx + o.hx * k + o.hz * s + m - E
                && Mathf.Abs(dx * f.x + dz * f.y) < hz + o.hx * s + o.hz * k + m - E
                && Mathf.Abs(dx * o.f.y - dz * o.f.x) < o.hx + hx * k + hz * s + m - E
                && Mathf.Abs(dx * o.f.x + dz * o.f.y) < o.hz + hx * s + hz * k + m - E;
        }

        /// <summary>The part of the line from a to b that lies in it (0..1 along the line).</summary>
        public bool Cut(Vector2 a, Vector2 b, out float t0, out float t1)
        {
            Vector2 p = In(a.x, a.y), d = In(b.x, b.y) - p;
            t0 = 0;
            t1 = 1;
            for (int i = 0; i < 2; i++)
            {
                float h = i == 0 ? hx : hz;
                if (Mathf.Abs(d[i]) < 1e-6f)
                {
                    if (Mathf.Abs(p[i]) > h) return false;
                    continue;
                }
                float u = (-h - p[i]) / d[i], v = (h - p[i]) / d[i];
                t0 = Mathf.Max(t0, Mathf.Min(u, v));
                t1 = Mathf.Min(t1, Mathf.Max(u, v));
            }
            return t1 > t0;
        }

        public Rect Bounds
        {
            get
            {
                float x = hx * Mathf.Abs(f.y) + hz * Mathf.Abs(f.x), z = hx * Mathf.Abs(f.x) + hz * Mathf.Abs(f.y);
                return Rect.MinMaxRect(c.x - x, c.y - z, c.x + x, c.y + z);
            }
        }
    }

    /// <summary>A plot of land with four corners, clockwise from the front left (seen from the house, looking at the street): its two
    /// sides needn't be parallel, so neighbours in a bend share one fence.</summary>
    public struct Quad2
    {
        public Vector2 a, b, c, d;

        public static implicit operator Quad2(Box2 b)
            => new Quad2 { a = b.P(-b.hx, b.hz), b = b.P(b.hx, b.hz), c = b.P(b.hx, -b.hz), d = b.P(-b.hx, -b.hz) };
        public static implicit operator Quad2(Rect r) => (Box2)r;

        public Vector2 this[int i] => (i & 3) == 0 ? a : (i & 3) == 1 ? b : (i & 3) == 2 ? c : d;
        public Vector2 Mid => (a + b + c + d) * 0.25f;

        static float Turn(Vector2 p, Vector2 q, float x, float z) => (q.x - p.x) * (z - p.y) - (q.y - p.y) * (x - p.x);

        public bool Contains(float x, float z) => Turn(a, b, x, z) <= 0 && Turn(b, c, x, z) <= 0 && Turn(c, d, x, z) <= 0
            && Turn(d, a, x, z) <= 0;

        /// <summary>How far a point is from its edge (inside or outside).</summary>
        public float Edge(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < 4; i++) best = Mathf.Min(best, Seg(this[i], this[i + 1], x, z));
            return best;
        }

        /// <summary>How far a point is from the line from p to q.</summary>
        public static float Seg(Vector2 p, Vector2 q, float x, float z)
        {
            Vector2 d = q - p, v = new Vector2(x - p.x, z - p.y);
            float t = Mathf.Clamp01(Vector2.Dot(v, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
            return (v - d * t).magnitude;
        }

        public Rect Bounds
        {
            get
            {
                Vector2 lo = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d)), hi = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
                return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            }
        }
    }

    /// <summary>Many boxes, and quickly which of them are near.</summary>
    public sealed class BoxMap
    {
        const float Cell = 16f;
        readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();
        readonly List<Box2> all = new List<Box2>();
        public int Count => all.Count;
        public Box2 this[int i] => all[i];

        static int I(float v) => Mathf.FloorToInt(v / Cell);
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        public void Add(Box2 b)
        {
            var r = b.Bounds;
            for (int x = I(r.xMin); x <= I(r.xMax); x++)
                for (int z = I(r.yMin); z <= I(r.yMax); z++)
                {
                    if (!cells.TryGetValue(Key(x, z), out var l)) cells[Key(x, z)] = l = new List<int>();
                    l.Add(all.Count);
                }
            all.Add(b);
        }

        public bool Hits(in Box2 b, float m = 0f)
        {
            var r = b.Bounds;
            for (int x = I(r.xMin - m); x <= I(r.xMax + m); x++)
                for (int z = I(r.yMin - m); z <= I(r.yMax + m); z++)
                    if (cells.TryGetValue(Key(x, z), out var l))
                        foreach (int i in l) if (all[i].Hits(b, m)) return true;
            return false;
        }

        public bool Contains(float x, float z)
        {
            if (cells.TryGetValue(Key(I(x), I(z)), out var l)) foreach (int i in l) if (all[i].Contains(x, z)) return true;
            return false;
        }
    }

    /// <summary>A number for every spot of the plan, worked out once on a lattice.</summary>
    public sealed class Field
    {
        public readonly float x0, z0, cell;
        public readonly int nx, nz;
        public readonly float[] v;

        public Field(float x0, float z0, float x1, float z1, float cell, System.Func<float, float, float> f = null)
        {
            this.x0 = x0;
            this.z0 = z0;
            this.cell = cell;
            nx = Mathf.CeilToInt((x1 - x0) / cell) + 1;
            nz = Mathf.CeilToInt((z1 - z0) / cell) + 1;
            v = new float[nx * nz];
            if (f == null) return;
            System.Threading.Tasks.Parallel.For(0, nx, i =>
            {
                for (int j = 0; j < nz; j++) v[i * nz + j] = f(x0 + i * cell, z0 + j * cell);
            });
        }

        /// <summary>Between the four points round a spot (past the edge: what the edge says).</summary>
        public float At(float x, float z)
        {
            x = Mathf.Clamp((x - x0) / cell, 0f, nx - 1.001f);
            z = Mathf.Clamp((z - z0) / cell, 0f, nz - 1.001f);
            int i = (int)x, j = (int)z, k = i * nz + j;
            x -= i;
            z -= j;
            return (v[k] * (1f - x) + v[k + nz] * x) * (1f - z) + (v[k + 1] * (1f - x) + v[k + nz + 1] * x) * z;
        }

        /// <summary>The same, rounder: a cubic spline through the lattice.</summary>
        public float Smooth(float x, float z)
        {
            x = Mathf.Clamp((x - x0) / cell, 1f, nx - 2.001f);
            z = Mathf.Clamp((z - z0) / cell, 1f, nz - 2.001f);
            int i = (int)x, j = (int)z;
            x -= i;
            z -= j;
            float Row(int jj) => Bs(v[(i - 1) * nz + jj], v[i * nz + jj], v[(i + 1) * nz + jj], v[Mathf.Min(i + 2, nx - 1) * nz + jj], x);
            return Bs(Row(j - 1), Row(j), Row(j + 1), Row(Mathf.Min(j + 2, nz - 1)), z);
        }

        /// <summary>Uniform cubic B-spline.</summary>
        static float Bs(float a, float b, float c, float d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return ((1f - 3f * t + 3f * t2 - t3) * a + (4f - 6f * t2 + 3f * t3) * b + (1f + 3f * t + 3f * t2 - 3f * t3) * c + t3 * d) / 6f;
        }

        /// <summary>How far a point is from the edge of a polygon: more than 0 outside, less than 0 inside.</summary>
        public static float Outside(Vector2[] poly, float x, float z)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i];
                best = Mathf.Min(best, Quad2.Seg(a, b, x, z));
                if (a.y > z != b.y > z && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -best : best;
        }
    }
}

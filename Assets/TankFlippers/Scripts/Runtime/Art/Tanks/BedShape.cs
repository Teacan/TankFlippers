using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The ground plan of a floor in a tank with bent or slanted glass: the bed reaches up to the panes everywhere. The dirt only
    /// knows the inner box (TankSpec.size): what lies outside of it wears the dirt of the spot mirrored at the box's edge, and
    /// cleaning out there cleans that spot. (Convex outlines only, like all of TankShape's.)</summary>
    public sealed class BedShape
    {
        /// <summary>The glass, clockwise from above.</summary>
        public readonly List<Vector2> o;
        /// <summary>The inner box (width, depth), the box round everything, and how much of that is floor.</summary>
        public readonly Vector2 core;
        public readonly float sx, sz, fill;
        readonly Vector2[] at, n;

        public BedShape(List<Vector2> outline, Vector3 size)
        {
            o = outline;
            core = new Vector2(size.x, size.z);
            at = new Vector2[o.Count];
            n = new Vector2[o.Count];
            float mx = 0, mz = 0;
            for (int i = 0; i < o.Count; i++)
            {
                var d = (o[(i + 1) % o.Count] - o[i]).normalized;
                at[i] = o[i];
                n[i] = new Vector2(-d.y, d.x);
                mx = Mathf.Max(mx, Mathf.Abs(o[i].x));
                mz = Mathf.Max(mz, Mathf.Abs(o[i].y));
            }
            sx = mx * 2f;
            sz = mz * 2f;
            fill = Mathf.Clamp01(TankShape.Area(o) / (sx * sz));
        }

        /// <summary>How far a point is from the nearest glass (negative = outside).</summary>
        public float Room(float x, float z)
        {
            float d = float.MaxValue;
            for (int i = 0; i < n.Length; i++) d = Mathf.Min(d, (at[i].x - x) * n[i].x + (at[i].y - z) * n[i].y);
            return d;
        }

        /// <summary>A piece as wide as `margin` at (x, z): pushed in until it fits behind the glass. False = it lies outside.</summary>
        public bool Keep(ref float x, ref float z, float margin)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n.Length; i++)
                {
                    float d = (at[i].x - x) * n[i].x + (at[i].y - z) * n[i].y;
                    if (pass == 0 && d < 0) return false;
                    if (d >= margin) continue;
                    x -= n[i].x * (margin - d);
                    z -= n[i].y * (margin - d);
                }
            return Room(x, z) > margin * 0.4f;
        }

        public static float Length(List<Vector2> loop)
        {
            float l = 0;
            for (int i = 0; i < loop.Count; i++) l += (loop[(i + 1) % loop.Count] - loop[i]).magnitude;
            return l;
        }

        /// <summary>The point `s` metres along a loop, and which way is out there.</summary>
        public static Vector2 Along(List<Vector2> loop, float s, out Vector2 nr)
        {
            for (int i = 0; ; i++)
            {
                var a = loop[i % loop.Count];
                var d = loop[(i + 1) % loop.Count] - a;
                float l = d.magnitude;
                if (s > l && i < loop.Count * 2) { s -= l; continue; }
                d /= Mathf.Max(1e-6f, l);
                nr = new Vector2(-d.y, d.x);
                return a + d * Mathf.Min(s, l);
            }
        }

        static float Ping(float v, float h)
        {
            v = Mathf.Repeat(v + h, 4f * h);
            return (v > 2f * h ? 4f * h - v : v) - h;
        }

        /// <summary>Where the dirt of a point of the floor is kept (inside the box: right there).</summary>
        public Vector2 Fold(Vector2 p) => new Vector2(Ping(p.x, core.x * 0.5f), Ping(p.y, core.y * 0.5f));

        public void Fold(MB mb)
        {
            float hx = core.x * 0.5f, hz = core.y * 0.5f;
            for (int i = 0; i < mb.UV.Count; i++)
            {
                var u = mb.UV[i];
                if (Mathf.Abs(u.x) > hx || Mathf.Abs(u.y) > hz) mb.UV[i] = Fold(u);
            }
        }

        struct P
        {
            public Vector3 v, n;
            public Vector2 uv;
            public Color c;

            public static P Mix(in P a, in P b, float t) => new P
            {
                v = Vector3.LerpUnclamped(a.v, b.v, t),
                n = Vector3.LerpUnclamped(a.n, b.n, t).normalized,
                uv = Vector2.LerpUnclamped(a.uv, b.uv, t),
                c = Color.LerpUnclamped(a.c, b.c, t)
            };
        }

        /// <summary>Everything that sticks out through the glass is cut off, `inset` before it. `under` = the height of the ground: a cut
        /// plank or stone gets a cut face that goes down to it (null = nothing is closed).</summary>
        public void Cut(MB mb, float inset, System.Func<float, float, float> under)
        {
            int nv = mb.VertCount;
            var outside = new bool[nv];
            bool any = false;
            float hx = core.x * 0.5f - inset, hz = core.y * 0.5f - inset;
            for (int i = 0; i < nv; i++)
            {
                var v = mb.V[i];
                if (Mathf.Abs(v.x) <= hx && Mathf.Abs(v.z) <= hz || Room(v.x, v.z) >= inset - 1e-5f) continue;
                any = outside[i] = true;
            }
            if (!any) return;
            var t = mb.Tris;
            var keep = new List<int>(t.Count);
            var extra = new List<int>();
            var poly = new List<P>(12);
            var next = new List<P>(12);
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                if (!outside[a] && !outside[b] && !outside[c])
                {
                    keep.Add(a);
                    keep.Add(b);
                    keep.Add(c);
                    continue;
                }
                poly.Clear();
                foreach (int k in new[] { a, b, c }) poly.Add(new P { v = mb.V[k], n = mb.N[k], uv = mb.UV[k], c = mb.C[k] });
                var up = Vector3.Cross(poly[1].v - poly[0].v, poly[2].v - poly[0].v);
                Clip(poly, next, inset);
                if (poly.Count < 3) continue;
                int st = mb.VertCount;
                foreach (var p in poly) mb.Vert(p.v, p.n, p.uv, p.c);
                for (int k = 1; k < poly.Count - 1; k++)
                {
                    extra.Add(st);
                    extra.Add(st + k);
                    extra.Add(st + k + 1);
                }
                if (under != null && up.y > up.magnitude * 0.3f) Face(mb, poly, extra, inset, under);
            }
            t.Clear();
            t.AddRange(keep);
            t.AddRange(extra);
        }

        void Clip(List<P> poly, List<P> next, float inset)
        {
            for (int e = 0; e < n.Length && poly.Count >= 3; e++)
            {
                bool over = false;
                foreach (var p in poly) over |= Out(e, p.v, inset) > 1e-5f;
                if (!over) continue;
                next.Clear();
                for (int k = 0; k < poly.Count; k++)
                {
                    P p = poly[k], q = poly[(k + 1) % poly.Count];
                    float dp = Out(e, p.v, inset), dq = Out(e, q.v, inset);
                    if (dp <= 0) next.Add(p);
                    if (dp <= 0 != dq <= 0) next.Add(P.Mix(p, q, dp / (dp - dq)));
                }
                poly.Clear();
                poly.AddRange(next);
            }
        }

        float Out(int e, Vector3 v, float inset) => (v.x - at[e].x) * n[e].x + (v.z - at[e].y) * n[e].y + inset;

        void Face(MB mb, List<P> poly, List<int> tris, float inset, System.Func<float, float, float> under)
        {
            for (int k = 0; k < poly.Count; k++)
            {
                P p = poly[k], q = poly[(k + 1) % poly.Count];
                for (int e = 0; e < n.Length; e++)
                {
                    if (Mathf.Abs(Out(e, p.v, inset)) > 2e-5f || Mathf.Abs(Out(e, q.v, inset)) > 2e-5f) continue;
                    float yp = Mathf.Min(p.v.y, under(p.v.x, p.v.z)), yq = Mathf.Min(q.v.y, under(q.v.x, q.v.z));
                    var nr = new Vector3(n[e].x, 0, n[e].y);
                    var c = p.c * 0.74f;
                    c.a = p.c.a;
                    int st = mb.Vert(p.v, nr, p.uv, c);
                    mb.Vert(q.v, nr, q.uv, c);
                    mb.Vert(new Vector3(q.v.x, yq, q.v.z), nr, q.uv, c);
                    mb.Vert(new Vector3(p.v.x, yp, p.v.z), nr, p.uv, c);
                    bool turn = Vector3.Dot(Vector3.Cross(q.v - p.v, Vector3.down), nr) < 0;
                    foreach (int j in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) tris.Add(st + j);
                    break;
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Footprints of the unusual tank shapes Glass Act builds. Every shape fully contains the tank's inner
    /// rectangle (spec.size): the glass only ever bulges OUTWARD from it. Fish, gravel, decor, tools and the job logic keep
    /// working inside the rectangle, and the four glass panes keep their usual transforms (front, back, left, right);
    /// only their meshes follow the shape. Points are tank-local (x, z) as Vector2(x, z).</summary>
    public static class TankShape
    {
        public const int Rect = 0, Bow = 1, Round = 2, Hex = 3, Oct = 4, Capsule = 5, Diamond = 6, Triangle = 7, Count = 8;
        public static readonly string[] Names = { "Classic", "Bow Front", "Round", "Hexagon", "Octagon", "Capsule", "Diamond", "Triangle" };
        /// <summary>Price multiplier: bent glass costs more.</summary>
        public static readonly float[] PriceMul = { 1f, 1.25f, 1.5f, 1.3f, 1.35f, 1.4f, 1.3f, 1.25f };

        /// <summary>The start and end corner of a pane: 0 front (-x→+x), 1 back (+x→-x), 2 left (-z→+z), 3 right (+z→-z).
        /// Walking the panes in the order 0, 3, 1, 2 goes once round the tank.</summary>
        public static void Corners(Vector3 s, int pane, out Vector2 a, out Vector2 b)
        {
            float W = s.x * 0.5f, D = s.z * 0.5f;
            switch (pane)
            {
                case 0: a = new Vector2(-W, D); b = new Vector2(W, D); break;
                case 1: a = new Vector2(W, -D); b = new Vector2(-W, -D); break;
                case 2: a = new Vector2(-W, -D); b = new Vector2(-W, D); break;
                default: a = new Vector2(W, D); b = new Vector2(W, -D); break;
            }
        }

        /// <summary>The glass of one pane as a polyline from its start corner to its end corner.</summary>
        public static List<Vector2> Pane(int shape, Vector3 s, int pane)
        {
            Corners(s, pane, out var a, out var b);
            var pts = new List<Vector2> { a };
            // outward
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x);
            float half = (b - a).magnitude * 0.5f;
            var mid = (a + b) * 0.5f;
            bool side = pane >= 2; // left / right
            float W = s.x * 0.5f, D = s.z * 0.5f;
            switch (shape)
            {
                case Bow:
                    if (pane == 0) Arc(pts, a, b, n, Mathf.Min(half, s.z * 0.28f));
                    break;
                case Round:
                    {
                        // an ellipse through all four corners (a circle when width = depth)
                        float A = W * 1.41421f, B = D * 1.41421f;
                        float ta = Mathf.Atan2(a.y / B, a.x / A), tb = Mathf.Atan2(b.y / B, b.x / A);
                        float dt = Mathf.DeltaAngle(ta * Mathf.Rad2Deg, tb * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        int k = Segs(Mathf.Max(A, B) * 1.6f);
                        for (int i = 1; i < k; i++)
                        {
                            float t = ta + dt * i / k;
                            pts.Add(new Vector2(Mathf.Cos(t) * A, Mathf.Sin(t) * B));
                        }
                        break;
                    }
                case Hex:
                    if (side) pts.Add(mid + n * half * 0.577f);
                    break;
                case Oct:
                    {
                        float k = Mathf.Min(W, D) * 0.42f;
                        pts.Add(a + d * k + n * k);
                        pts.Add(b - d * k + n * k);
                        break;
                    }
                case Capsule:
                    if (side) Arc(pts, a, b, n, half);
                    break;
                case Diamond:
                    pts.Add(mid + n * (side ? W : D));
                    break;
                case Triangle:
                    if (pane == 0) pts.Add(mid + n * 2f * D);
                    else if (pane == 2) pts.Add(new Vector2(-2f * W, -D));
                    else if (pane == 3) pts.Add(new Vector2(2f * W, -D));
                    break;
            }
            pts.Add(b);
            return pts;
        }

        static int Segs(float len) => Mathf.Clamp(Mathf.RoundToInt(len * 10f), 6, 28);

        /// <summary>A circular arc from a to b bulging out along n by the sagitta sg (up to a half circle).</summary>
        static void Arc(List<Vector2> pts, Vector2 a, Vector2 b, Vector2 n, float sg)
        {
            float c = (b - a).magnitude * 0.5f;
            if (sg < 0.001f || c < 0.001f) return;
            float r = (c * c + sg * sg) / (2f * sg);
            var mid = (a + b) * 0.5f;
            var ctr = mid - n * (r - sg);
            float ta = Mathf.Atan2(a.y - ctr.y, a.x - ctr.x), tb = Mathf.Atan2(b.y - ctr.y, b.x - ctr.x);
            float d1 = Mathf.DeltaAngle(ta * Mathf.Rad2Deg, tb * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float d2 = d1 > 0 ? d1 - Mathf.PI * 2f : d1 + Mathf.PI * 2f;
            var apex = mid + n * sg;
            // take whichever way round passes the apex
            float tm1 = ta + d1 * 0.5f, tm2 = ta + d2 * 0.5f;
            var m1 = ctr + new Vector2(Mathf.Cos(tm1), Mathf.Sin(tm1)) * r;
            var m2 = ctr + new Vector2(Mathf.Cos(tm2), Mathf.Sin(tm2)) * r;
            float dt = (m1 - apex).sqrMagnitude <= (m2 - apex).sqrMagnitude ? d1 : d2;
            int k = Segs(Mathf.Abs(dt) * r);
            for (int i = 1; i < k; i++)
            {
                float t = ta + dt * i / k;
                pts.Add(ctr + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r);
            }
        }

        /// <summary>The whole outline, clockwise from above (front, right, back, left), no repeated points.</summary>
        public static List<Vector2> Outline(int shape, Vector3 s)
        {
            var o = new List<Vector2>();
            foreach (int p in new[] { 0, 3, 1, 2 })
            {
                var pane = Pane(shape, s, p);
                for (int i = 0; i < pane.Count - 1; i++) o.Add(pane[i]);
            }
            return o;
        }

        /// <summary>The outline pushed outward (or inward for a negative amount).</summary>
        public static List<Vector2> Offset(List<Vector2> o, float amt)
        {
            var r = new List<Vector2>(o.Count);
            for (int i = 0; i < o.Count; i++)
            {
                var p0 = o[(i - 1 + o.Count) % o.Count];
                var p1 = o[i];
                var p2 = o[(i + 1) % o.Count];
                var d0 = (p1 - p0).normalized;
                var d1 = (p2 - p1).normalized;
                var n0 = new Vector2(-d0.y, d0.x);
                var n1 = new Vector2(-d1.y, d1.x);
                var nm = (n0 + n1);
                if (nm.sqrMagnitude < 0.0001f) nm = n1;
                nm.Normalize();
                float k = Mathf.Clamp(1f / Mathf.Max(0.35f, Vector2.Dot(nm, n1)), 1f, 2.5f);
                r.Add(p1 + nm * amt * k);
            }
            return r;
        }

        public static float Area(List<Vector2> o)
        {
            float a = 0;
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return Mathf.Abs(a) * 0.5f;
        }

        /// <summary>Half extents of the footprint (x, z).</summary>
        public static Vector2 Extents(int shape, Vector3 s)
        {
            if (shape == Rect) return new Vector2(s.x * 0.5f, s.z * 0.5f);
            var e = Vector2.zero;
            foreach (var p in Outline(shape, s))
            {
                e.x = Mathf.Max(e.x, Mathf.Abs(p.x));
                e.y = Mathf.Max(e.y, Mathf.Abs(p.y));
            }
            return e;
        }

        /// <summary>Water volume in litres (footprint area × height).</summary>
        public static float Litres(int shape, Vector3 s) => (shape == Rect ? s.x * s.z : Area(Outline(shape, s))) * s.y * 1000f;

        /// <summary>The back-most z of the outline at x (where gear hangs on the back glass).</summary>
        public static float BackZ(List<Vector2> o, float x)
        {
            float best = 0;
            bool any = false;
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                if ((p.x - x) * (q.x - x) > 0 || Mathf.Abs(p.x - q.x) < 1e-5f) continue;
                float z = Mathf.Lerp(p.y, q.y, (x - p.x) / (q.x - p.x));
                if (!any || z < best) { best = z; any = true; }
            }
            return any ? best : 0;
        }

        /// <summary>How far the outline reaches to both sides at depth z (the shorter side counts).</summary>
        public static float HalfWidth(List<Vector2> o, float z)
        {
            float l = 0, r = 0;
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                if ((p.y - z) * (q.y - z) > 0 || Mathf.Abs(p.y - q.y) < 1e-5f) continue;
                float x = Mathf.Lerp(p.x, q.x, (z - p.y) / (q.y - p.y));
                l = Mathf.Max(l, -x);
                r = Mathf.Max(r, x);
            }
            return Mathf.Min(l, r);
        }

        // ------------------------------------------------------------------ mesh helpers
        /// <summary>A solid prism of a convex outline between y0 and y1 (top, bottom and sides).</summary>
        public static void Prism(MB mb, List<Vector2> o, float y0, float y1, Color32 side, Color32 top, bool bottom = true)
        {
            var c = Vector2.zero;
            foreach (var p in o) c += p;
            c /= o.Count;
            int ct = mb.Vert(new Vector3(c.x, y1, c.y), Vector3.up, Vector2.zero, top);
            int st = mb.VertCount;
            foreach (var p in o) mb.Vert(new Vector3(p.x, y1, p.y), Vector3.up, Vector2.zero, top);
            for (int i = 0; i < o.Count; i++) mb.Tri(ct, st + i, st + (i + 1) % o.Count);
            if (bottom)
            {
                int cb = mb.Vert(new Vector3(c.x, y0, c.y), Vector3.down, Vector2.zero, side);
                int sb = mb.VertCount;
                foreach (var p in o) mb.Vert(new Vector3(p.x, y0, p.y), Vector3.down, Vector2.zero, side);
                for (int i = 0; i < o.Count; i++) mb.Tri(cb, sb + (i + 1) % o.Count, sb + i);
            }
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var dd = (q - p).normalized;
                var nn = new Vector3(-dd.y, 0, dd.x);
                int a = mb.Vert(new Vector3(p.x, y0, p.y), nn, Vector2.zero, side),
                    b = mb.Vert(new Vector3(q.x, y0, q.y), nn, Vector2.zero, side);
                int cc = mb.Vert(new Vector3(q.x, y1, q.y), nn, Vector2.zero, side),
                    d = mb.Vert(new Vector3(p.x, y1, p.y), nn, Vector2.zero, side);
                mb.Quad(a, b, cc, d);
            }
        }

        /// <summary>A thin rail along the outline at height y (frame rims).</summary>
        public static void Rail(MB mb, List<Vector2> o, float y, float h, float t, Color32 col)
        {
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var mid = (p + q) * 0.5f;
                float len = (q - p).magnitude;
                if (len < 0.001f) continue;
                float yaw = Mathf.Atan2(q.x - p.x, q.y - p.y) * Mathf.Rad2Deg;
                mb.Push(new Vector3(mid.x, y, mid.y), Quaternion.Euler(0, yaw, 0));
                mb.Box(Vector3.zero, new Vector3(t, h, len + t * 0.9f), col);
                mb.Pop();
            }
        }

        /// <summary>Indices of outline points where the glass turns sharply (frame posts go there).</summary>
        public static List<int> SharpCorners(List<Vector2> o, float minDeg = 22f)
        {
            var r = new List<int>();
            for (int i = 0; i < o.Count; i++)
            {
                var p0 = o[(i - 1 + o.Count) % o.Count];
                var p1 = o[i];
                var p2 = o[(i + 1) % o.Count];
                if (Vector2.Angle(p1 - p0, p2 - p1) >= minDeg) r.Add(i);
            }
            return r;
        }
    }
}

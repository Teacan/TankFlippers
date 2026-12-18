using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town's street network (root-local, y = 0): junction nodes and the roads between them as polylines.
    /// Built deterministically by <see cref="Locations"/>; the town art draws asphalt, kerbs and markings from it and
    /// <see cref="TownView"/> drives the traffic on its lanes (right-hand traffic): lane → turn through a junction → lane.</summary>
    public class RoadNet
    {
        public const float Half = 3.5f, Walk = 1.8f, LaneOff = 1.75f, Clear = Half + Walk, StopAt = 9.2f;

        public class Node
        {
            public Vector3 p;
            public bool lights;          // a crossing with traffic lights
            public float round;          // > 0: a roundabout of this radius
            public readonly List<int> edges = new List<int>();
        }

        public class Edge
        {
            public int a, b;
            public Vector3[] pts;
            public float[] cum;
            public float len, speed = 9f;
        }

        /// <summary>A drivable piece: a lane along a road or a turn through a junction.</summary>
        public class Path
        {
            public readonly List<Vector3> pts;
            public readonly float[] cum;
            public readonly float len;
            public Path(List<Vector3> p)
            {
                pts = p; cum = new float[p.Count];
                for (int i = 1; i < p.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(p[i - 1], p[i]);
                len = Mathf.Max(0.01f, cum[p.Count - 1]);
            }
            public Vector3 At(float s, out Vector3 dir) => RoadNet.At(pts, cum, s, out dir);
        }

        public readonly List<Node> nodes = new List<Node>();
        public readonly List<Edge> edges = new List<Edge>();
        readonly Dictionary<int, Path> lanes = new Dictionary<int, Path>();
        readonly Dictionary<long, Path> turns = new Dictionary<long, Path>();

        public int AddNode(Vector3 p, bool lights = false, float round = 0f)
        {
            nodes.Add(new Node { p = p, lights = lights, round = round });
            return nodes.Count - 1;
        }

        /// <summary>A road from node a to node b through the given points (the node centres are added at both ends).</summary>
        /// <summary>The same network moved by f (the town round a job site sits in its own frame).</summary>
        public RoadNet Transformed(System.Func<Vector3, Vector3> f)
        {
            var n = new RoadNet();
            foreach (var nd in nodes) n.AddNode(f(nd.p), nd.lights, nd.round);
            foreach (var e in edges)
            {
                var mid = new List<Vector3>();
                for (int i = 1; i < e.pts.Length - 1; i++) mid.Add(f(e.pts[i]));
                n.AddEdge(e.a, e.b, mid, e.speed);
            }
            return n;
        }

        public int AddEdge(int a, int b, IList<Vector3> mid = null, float speed = 9f)
        {
            var l = new List<Vector3> { nodes[a].p };
            if (mid != null) foreach (var m in mid) if ((m - l[l.Count - 1]).sqrMagnitude > 0.01f) l.Add(m);
            if ((nodes[b].p - l[l.Count - 1]).sqrMagnitude > 0.01f) l.Add(nodes[b].p);
            var e = new Edge { a = a, b = b, pts = l.ToArray(), speed = speed };
            e.cum = new float[e.pts.Length];
            for (int i = 1; i < e.pts.Length; i++) e.cum[i] = e.cum[i - 1] + Vector3.Distance(e.pts[i - 1], e.pts[i]);
            e.len = e.cum[e.pts.Length - 1];
            edges.Add(e);
            nodes[a].edges.Add(edges.Count - 1); nodes[b].edges.Add(edges.Count - 1);
            return edges.Count - 1;
        }

        // ------------------------------------------------------------------ polyline helpers
        public static Vector3 At(IList<Vector3> pts, float[] cum, float s, out Vector3 dir)
        {
            int n = pts.Count;
            if (s <= 0) { dir = (pts[1] - pts[0]).normalized; return pts[0]; }
            if (s >= cum[n - 1]) { dir = (pts[n - 1] - pts[n - 2]).normalized; return pts[n - 1]; }
            int lo = 0, hi = n - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (cum[m] <= s) lo = m; else hi = m; }
            float seg = Mathf.Max(1e-4f, cum[lo + 1] - cum[lo]);
            dir = (pts[lo + 1] - pts[lo]) / seg;
            return Vector3.Lerp(pts[lo], pts[lo + 1], (s - cum[lo]) / seg);
        }

        /// <summary>The part of a polyline between arc lengths s0 and s1.</summary>
        public static List<Vector3> Sub(IList<Vector3> pts, float[] cum, float s0, float s1)
        {
            var r = new List<Vector3> { At(pts, cum, s0, out _) };
            for (int i = 0; i < pts.Count; i++) if (cum[i] > s0 + 0.01f && cum[i] < s1 - 0.01f) r.Add(pts[i]);
            r.Add(At(pts, cum, s1, out _));
            return r;
        }

        /// <summary>The polyline pushed sideways: d &gt; 0 = to the right of its direction of travel.</summary>
        public static List<Vector3> Offset(IList<Vector3> pts, float d)
        {
            var r = new List<Vector3>(pts.Count);
            for (int i = 0; i < pts.Count; i++) r.Add(pts[i] + Side(pts, i) * d);
            return r;
        }

        /// <summary>The right-hand side direction at point i (mitred at corners).</summary>
        public static Vector3 Side(IList<Vector3> pts, int i)
        {
            Vector3 d0 = i > 0 ? (pts[i] - pts[i - 1]).normalized : (pts[1] - pts[0]).normalized;
            Vector3 d1 = i < pts.Count - 1 ? (pts[i + 1] - pts[i]).normalized : d0;
            var n0 = new Vector3(d0.z, 0, -d0.x); var n1 = new Vector3(d1.z, 0, -d1.x);
            var n = n0 + n1; if (n.sqrMagnitude < 1e-4f) n = n1;
            n.Normalize();
            float k = Mathf.Clamp(1f / Mathf.Max(0.4f, Vector3.Dot(n, n1)), 1f, 2.2f);
            return n * k;
        }

        public static List<Vector3> Reverse(List<Vector3> l) { var r = new List<Vector3>(l); r.Reverse(); return r; }

        // ------------------------------------------------------------------ junctions
        /// <summary>Where the road art of an edge stops at a node (the junction patch takes over).</summary>
        public float DrawClear(int node)
        {
            var n = nodes[node];
            return n.round > 0 ? n.round - 0.6f : n.edges.Count >= 3 ? Clear : 0f;
        }

        /// <summary>Where a lane stops at a node (stop line / the roundabout's give-way line).</summary>
        public float LaneClear(int node)
        {
            var n = nodes[node];
            return n.round > 0 ? n.round + 0.6f : n.edges.Count >= 3 ? StopAt : 0f;
        }

        public int EndNode(int e, bool fwd) => fwd ? edges[e].b : edges[e].a;
        public int StartNode(int e, bool fwd) => fwd ? edges[e].a : edges[e].b;

        /// <summary>The unit direction from a node into one of its roads.</summary>
        public Vector3 ArmDir(int node, int e)
        {
            var ed = edges[e];
            var d = ed.a == node ? ed.pts[1] - ed.pts[0] : ed.pts[ed.pts.Length - 2] - ed.pts[ed.pts.Length - 1];
            d.y = 0; return d.normalized;
        }

        /// <summary>At a T-junction: the side road (the arm with no arm straight across from it).</summary>
        public bool IsStem(int node, int e)
        {
            var n = nodes[node];
            if (n.edges.Count != 3 || n.lights || n.round > 0) return false;
            var d = ArmDir(node, e);
            foreach (var o in n.edges) if (o != e && Vector3.Dot(ArmDir(node, o), d) < -0.9f) return false;
            return true;
        }

        /// <summary>A lane of an edge (fwd = from a to b), right of the centre line, ending at the stop lines.</summary>
        public Path Lane(int e, bool fwd)
        {
            int key = e * 2 + (fwd ? 1 : 0);
            if (lanes.TryGetValue(key, out var p)) return p;
            var ed = edges[e];
            float c0 = LaneClear(ed.a), c1 = LaneClear(ed.b);
            var mid = Sub(ed.pts, ed.cum, Mathf.Min(c0, ed.len * 0.45f), Mathf.Max(ed.len - c1, ed.len * 0.55f));
            if (!fwd) mid.Reverse();
            p = new Path(Offset(mid, LaneOff));
            lanes[key] = p;
            return p;
        }

        /// <summary>The way through a junction from the end of one lane to the start of another.</summary>
        public Path Turn(int node, int inE, bool inFwd, int outE, bool outFwd)
        {
            long key = ((long)node * 4096 + inE * 2 + (inFwd ? 1 : 0)) * 4096 + outE * 2 + (outFwd ? 1 : 0);
            if (turns.TryGetValue(key, out var p)) return p;
            var a = Lane(inE, inFwd); var b = Lane(outE, outFwd);
            var s = a.pts[a.pts.Count - 1]; var t = b.pts[0];
            var din = (s - a.pts[a.pts.Count - 2]).normalized; var dout = (b.pts[1] - t).normalized;
            var n = nodes[node];
            var l = new List<Vector3> { s };
            if (n.round > 0)
            {
                // round the island anticlockwise (right-hand traffic)
                float rr = n.round - 3.0f;
                float a0 = Mathf.Atan2(s.z - n.p.z, s.x - n.p.x) + 0.42f, a1 = Mathf.Atan2(t.z - n.p.z, t.x - n.p.x) - 0.42f;
                while (a1 <= a0 + 0.05f) a1 += Mathf.PI * 2f;
                int k = Mathf.Max(3, Mathf.CeilToInt((a1 - a0) / 0.14f));
                for (int i = 0; i <= k; i++) { float ang = Mathf.Lerp(a0, a1, (float)i / k); l.Add(n.p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * rr); }
            }
            else if (Vector3.Dot(din, dout) < 0.97f)
            {
                // a quadratic curve whose control point is where the two lanes would meet
                var c = Meet(s, din, t, dout);
                for (int i = 1; i < 10; i++)
                {
                    float u = i / 10f;
                    l.Add((1 - u) * (1 - u) * s + 2 * (1 - u) * u * c + u * u * t);
                }
            }
            l.Add(t);
            p = new Path(l);
            turns[key] = p;
            return p;
        }

        static Vector3 Meet(Vector3 p, Vector3 d, Vector3 q, Vector3 e)
        {
            // p + d*u = q - e*v (2D)
            float den = d.x * -e.z - d.z * -e.x;
            if (Mathf.Abs(den) < 1e-4f) return (p + q) * 0.5f;
            var w = q - p;
            float u = (w.x * -e.z - w.z * -e.x) / den;
            if (u < 0 || u > 40f) return (p + q) * 0.5f;
            return p + d * u;
        }

        /// <summary>Traffic light state of one axis at a crossing: 0 red, 1 amber, 2 green.</summary>
        public static int LightState(int node, bool northSouth, float t)
        {
            float c = Mathf.Repeat(t + node * 7.3f, 22f);
            if (northSouth) return c < 8f ? 2 : c < 10f ? 1 : 0;
            return c >= 11f && c < 19f ? 2 : c >= 19f && c < 21f ? 1 : 0;
        }

        public static bool NorthSouth(Vector3 dir) => Mathf.Abs(dir.z) > Mathf.Abs(dir.x);
    }
}

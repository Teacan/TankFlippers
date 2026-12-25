using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>How the streets meet. A junction is drawn from the ends of the roads that really arrive there (wherever a
    /// curve or a bend puts them and whatever way they point): the asphalt fills the shape between their kerbs, and kerb and
    /// sidewalk run round every corner from the end of one road to the start of the next, so nothing is left open.</summary>
    public static partial class Locations
    {
        /// <summary>The end of a road at a junction: a point on its centre line, the way out along it, its right-hand side
        /// (looking out).</summary>
        struct Arm { public int edge; public Vector3 p, u, r; public float ang; }

        /// <summary>The roads of a node in clockwise order, cut where their own drawing stops.</summary>
        static List<Arm> Arms(RoadNet net, int ni)
        {
            var l = new List<Arm>();
            var n = net.nodes[ni];
            foreach (var ei in n.edges)
            {
                var e = net.edges[ei];
                // exactly the end of the strip drawn along the road
                var mid = RoadNet.Sub(e.pts, e.cum, net.DrawClear(e.a), e.len - net.DrawClear(e.b));
                bool start = e.a == ni;
                int i = start ? 0 : mid.Count - 1;
                var side = RoadNet.Side(mid, i);
                side.y = 0;
                side.Normalize();
                var a = new Arm { edge = ei, p = mid[i], r = start ? side : -side };
                a.u = new Vector3(-a.r.z, 0, a.r.x);
                var d = a.p - n.p;
                a.ang = Mathf.Atan2(d.x, d.z);
                l.Add(a);
            }
            l.Sort((x, y) => x.ang.CompareTo(y.ang));
            return l;
        }

        static bool Cross(Vector3 p, Vector3 d, Vector3 q, Vector3 e, out Vector3 at)
        {
            float den = d.x * e.z - d.z * e.x;
            at = (p + q) * 0.5f;
            if (Mathf.Abs(den) < 0.05f) return false;
            float u = ((q.x - p.x) * e.z - (q.z - p.z) * e.x) / den;
            at = p + d * u;
            return true;
        }

        /// <summary>The line `off` metres right of road a's centre, round the corner into the line `off` metres left of the
        /// next road's (both roads as seen from the junction).</summary>
        static List<Vector3> CornerLine(Vector3 c, float round, Arm a, Arm b, float off)
        {
            Vector3 p = a.p + a.r * off, q = b.p - b.r * off;
            var l = new List<Vector3>();
            void Bez(Vector3 s, Vector3 k, Vector3 t, int n)
            {
                for (int i = 0; i <= n; i++)
                {
                    float v = i / (float)n;
                    if (i == 0 && l.Count > 0) continue;
                    var m = (1 - v) * (1 - v) * s + 2f * (1 - v) * v * k + v * v * t;
                    m.y = Mathf.Lerp(s.y, t.y, v);
                    l.Add(m);
                }
            }
            if (round > 0)
            {
                // onto the roundabout's rim, along it, and off again
                float R = round + off - RoadNet.Half, h = Mathf.Asin(Mathf.Clamp01(off / R)), ease = 0.2f;
                float a0 = Mathf.Atan2(a.u.x, a.u.z) + h, a1 = Mathf.Atan2(b.u.x, b.u.z) - h;
                while (a1 < a0) a1 += Mathf.PI * 2f;
                Vector3 Rim(float g) => c + new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * R;
                Bez(p, Rim(a0), Rim(a0 + ease), 6);
                const int K = 20;
                for (int i = 1; i <= K; i++) l.Add(Rim(Mathf.Lerp(a0 + ease, a1 - ease, i / (float)K)));
                Bez(Rim(a1 - ease), Rim(a1), q, 6);
                return l;
            }
            const int N = 10;
            if (Vector3.Dot(a.u, b.u) > -0.8f)
            {
                // a corner: round it (the two lines meet in front of both ends, else a straight join)
                bool ok = Cross(p, a.u, q, b.u, out var k) && Vector3.Dot(k - p, a.u) <= 0.05f && Vector3.Dot(k - q, b.u) <= 0.05f;
                Bez(p, ok ? k : (p + q) * 0.5f, q, N);
            }
            else
            {
                // straight across (no road on this side): an easy curve from one road into the other
                float d = Vector3.Distance(p, q) / 3f;
                Vector3 k0 = p - a.u * d, k1 = q - b.u * d;
                for (int i = 0; i <= N; i++)
                {
                    float v = i / (float)N, w = 1 - v;
                    l.Add(w * w * w * p + 3f * w * w * v * k0 + 3f * w * v * v * k1 + v * v * v * q);
                }
            }
            return l;
        }

        /// <summary>A strip between two lines of equally many points (b lies left of a, seen along them, from above).</summary>
        static void Between(MB mb, List<Vector3> a, List<Vector3> b, float y, Color32 c)
        {
            int s = mb.VertCount;
            for (int i = 0; i < a.Count; i++)
            {
                mb.Vert(a[i] + Vector3.up * y, Vector3.up, Vector2.zero, c);
                mb.Vert(b[i] + Vector3.up * y, Vector3.up, Vector2.zero, c);
            }
            for (int i = 0; i + 1 < a.Count; i++) { int k = s + i * 2; mb.Quad(k, k + 1, k + 3, k + 2); }
        }

        /// <summary>A vertical band along a line, facing its right-hand side (as seen from above, walking along it).</summary>
        static void Face(MB mb, List<Vector3> l, float y0, float y1, Color32 c)
        {
            int s = mb.VertCount;
            for (int i = 0; i < l.Count; i++)
            {
                var d = l[Mathf.Min(i + 1, l.Count - 1)] - l[Mathf.Max(i - 1, 0)];
                var n = new Vector3(d.z, 0, -d.x).normalized;
                mb.Vert(l[i] + Vector3.up * y0, n, Vector2.zero, c);
                mb.Vert(l[i] + Vector3.up * y1, n, Vector2.zero, c);
            }
            for (int i = 0; i + 1 < l.Count; i++) { int k = s + i * 2; mb.Quad(k, k + 1, k + 3, k + 2); }
        }

        /// <summary>One junction (a crossing, a T, a roundabout): asphalt, kerbs, sidewalks, zebra crossings and lines.</summary>
        static void Junction(MB mb, RoadNet net, int ni)
        {
            Color32 asphalt = C("5a5a64"), line = C("f0f0e0"), conc = C("c9c5bd"), curb = C("dedad2");
            const float Hf = RoadNet.Half, Ck = RoadNet.Half + 0.14f, Cl = RoadNet.Clear;
            var n = net.nodes[ni];
            var arms = Arms(net, ni);
            var ring = new List<Vector3>();
            for (int i = 0; i < arms.Count; i++)
            {
                Arm a = arms[i], b = arms[(i + 1) % arms.Count];
                var kerb = CornerLine(n.p, n.round, a, b, Hf);
                var top = CornerLine(n.p, n.round, a, b, Ck);
                var outer = CornerLine(n.p, n.round, a, b, Cl);
                ring.Add(a.p - a.r * Hf);
                ring.AddRange(kerb);
                // (going clockwise the junction is on the right, the houses on the left)
                Between(mb, kerb, top, 0.07f, curb);
                Between(mb, top, outer, 0.035f, conc);
                Face(mb, kerb, -0.01f, 0.07f, Mats.Shade(curb, 0.82f));
                var back = new List<Vector3>(top);
                back.Reverse();
                Face(mb, back, 0.03f, 0.07f, Mats.Shade(curb, 0.9f));
                back = new List<Vector3>(outer);
                back.Reverse();
                Face(mb, back, -0.3f, 0.035f, Mats.Shade(conc, 0.85f));
            }
            int m = mb.Vert(n.p, Vector3.up, Vector2.zero, asphalt), r0 = mb.VertCount;
            foreach (var p in ring) mb.Vert(p, Vector3.up, Vector2.zero, asphalt);
            for (int i = 0; i < ring.Count; i++) mb.Tri(m, r0 + i, r0 + (i + 1) % ring.Count);
            foreach (var a in arms)
            {
                var e = net.edges[a.edge];
                bool start = e.a == ni;
                // a point on the road this far from the node, and the way out there
                void On(float s, System.Action draw)
                {
                    // (as steep as the road there: level lines sank into a street that starts to climb)
                    var a0 = RoadNet.At(e.pts, e.cum, start ? s - 0.4f : e.len - s + 0.4f, out _);
                    var a1 = RoadNet.At(e.pts, e.cum, start ? s + 0.4f : e.len - s - 0.4f, out _);
                    mb.Push((a0 + a1) * 0.5f, Quaternion.LookRotation(a1 - a0));
                    draw();
                    mb.Pop();
                }
                if (n.round > 0)
                {
                    // give way to the ring
                    On(n.round + 0.9f, () =>
                    {
                        for (float x = -Hf + 0.3f; x < -0.2f; x += 0.7f)
                            mb.Box(new Vector3(x + 0.2f, 0.007f, 0), new Vector3(0.4f, 0.014f, 0.3f), line);
                    });
                    On(n.round + 5.6f, () =>
                    {
                        for (float x = -Hf + 0.5f; x < Hf - 0.3f; x += 0.9f)
                            mb.Box(new Vector3(x, 0.007f, 0), new Vector3(0.5f, 0.014f, 2.6f), line);
                    });
                    continue;
                }
                On(7.0f, () =>
                {
                    for (float x = -Hf + 0.5f; x < Hf - 0.3f; x += 0.9f)
                        mb.Box(new Vector3(x, 0.007f, 0), new Vector3(0.5f, 0.014f, 2.8f), line);
                });
                // stop line (lights) or a dashed give-way line (side road of a T)
                if (n.lights) On(8.85f, () => mb.Box(new Vector3(-Hf * 0.5f, 0.007f, 0), new Vector3(Hf - 0.2f, 0.014f, 0.3f), line));
                else if (net.IsStem(ni, a.edge)) On(8.85f, () =>
                {
                    for (float x = -Hf + 0.3f; x < -0.2f; x += 0.7f)
                        mb.Box(new Vector3(x + 0.2f, 0.007f, 0), new Vector3(0.4f, 0.014f, 0.3f), line);
                });
            }
        }
    }
}

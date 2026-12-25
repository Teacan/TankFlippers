using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Garden ponds: rim, steps, lilies, and the wall that keeps you from falling in.</summary>
    public partial class TankView
    {
        Transform[] lilies;
        float[] lilyYaw;

        /// <summary>Stone edge of a sunken pond: outer walls (mostly below the lawn), a ring of irregular natural flagstones
        /// that overhang the water a little (and a lot at three corners, so the water reads as a rounded, natural pool
        /// from above), colliders to stand on, rock steps in the fourth corner, and an invisible blocker over the water so
        /// the crew can't walk in (only players collide with <see cref="Layers.PlayerBlock"/>). The basin itself stays a
        /// box (water, walls, dirt and fish need that): only what you see at the rim is organic.</summary>
        void BuildPondEdge(Vector3 s, System.Random rng)
        {
            var mb = new MB();
            float top = glassBottom + s.y, wall = 0.18f, ow = s.x + 0.024f + wall * 2, od = s.z + 0.024f + wall * 2;
            Color32 dark = C("4e4c46");
            mb.Box(new Vector3(0, top * 0.5f, s.z * 0.5f + 0.012f + wall * 0.5f), new Vector3(ow, top, wall), dark);
            mb.Box(new Vector3(0, top * 0.5f, -s.z * 0.5f - 0.012f - wall * 0.5f), new Vector3(ow, top, wall), dark);
            mb.Box(new Vector3(s.x * 0.5f + 0.012f + wall * 0.5f, top * 0.5f, 0), new Vector3(wall, top, s.z + 0.024f), dark);
            mb.Box(new Vector3(-s.x * 0.5f - 0.012f - wall * 0.5f, top * 0.5f, 0), new Vector3(wall, top, s.z + 0.024f), dark);
            mb.Box(new Vector3(0, glassBottom * 0.5f, 0), new Vector3(ow, glassBottom, od), dark);
            Color32[] stones = { C("b8b0a0"), C("a8a294"), C("c8c0ae"), C("9a968c"), C("bab4a2"), C("8e8a80") };
            const float over = 0.035f, depth = 0.33f;
            float ch = top + 0.075f;

            // the rim path (inner edge of the stones), clockwise from above, starting at the step corner (-x, +z) and
            // running along the front: rounded at the other three corners
            float hx = s.x * 0.5f - over, hz = s.z * 0.5f - over;
            float R = Mathf.Min(s.x, s.z) * 0.3f;
            pondR = R;
            var path = new List<Vector2>();
            void Line(Vector2 a, Vector2 b)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.02f));
                for (int i = 0; i < n; i++) path.Add(Vector2.Lerp(a, b, i / (float)n));
            }
            void Arc(Vector2 c, float a0, float a1)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * R / 0.02f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    path.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R);
                }
            }
            Line(new Vector2(-hx, hz), new Vector2(hx - R, hz));
            Arc(new Vector2(hx - R, hz - R), 90, 0);
            Line(new Vector2(hx, hz - R), new Vector2(hx, -hz + R));
            Arc(new Vector2(hx - R, -hz + R), 0, -90);
            Line(new Vector2(hx - R, -hz), new Vector2(-hx + R, -hz));
            Arc(new Vector2(-hx + R, -hz + R), -90, -180);
            Line(new Vector2(-hx, -hz + R), new Vector2(-hx, hz));
            path.Add(new Vector2(-hx, hz));
            var cum = new float[path.Count];
            for (int i = 1; i < path.Count; i++) cum[i] = cum[i - 1] + (path[i] - path[i - 1]).magnitude;
            float total = cum[path.Count - 1];
            Vector2 At(float t, out Vector2 nrm)
            {
                t = Mathf.Clamp(t, 0, total);
                int i = System.Array.BinarySearch(cum, t);
                if (i < 0) i = ~i - 1;
                i = Mathf.Clamp(i, 0, path.Count - 2);
                var a = path[i];
                var b = path[i + 1];
                float f = cum[i + 1] - cum[i] > 1e-5f ? (t - cum[i]) / (cum[i + 1] - cum[i]) : 0;
                // outward, for a clockwise path
                var d = (b - a).normalized;
                nrm = new Vector2(-d.y, d.x);
                return Vector2.Lerp(a, b, f);
            }
            // how far out from p (along n) a stone has to reach to cover the hole in the lawn, plus a little
            float holeX = s.x * 0.5f + 0.012f + wall + 0.045f, holeZ = s.z * 0.5f + 0.012f + wall + 0.045f;
            float Reach(Vector2 p, Vector2 n)
            {
                float r = 1.2f; // where the ray leaves the hole's rectangle
                if (n.x > 0.05f) r = Mathf.Min(r, (holeX - p.x) / n.x);
                else if (n.x < -0.05f) r = Mathf.Min(r, (-holeX - p.x) / n.x);
                if (n.y > 0.05f) r = Mathf.Min(r, (holeZ - p.y) / n.y);
                else if (n.y < -0.05f) r = Mathf.Min(r, (-holeZ - p.y) / n.y);
                return Mathf.Max(0f, r);
            }
            bool NearSteps(Vector2 p) => p.x < -s.x * 0.5f + 0.75f && p.y > s.z * 0.5f - 0.75f;
            // walk round the rim laying flagstones
            float t0 = 0;
            while (t0 < total - 0.05f)
            {
                float l = 0.2f + (float)rng.NextDouble() * 0.2f;
                float t1 = Mathf.Min(total, t0 + l);
                if (total - t1 < 0.14f) t1 = total;
                const float gap = 0.006f;
                int k = Mathf.Clamp(Mathf.CeilToInt((t1 - t0) / 0.09f), 2, 6);
                float d = depth + ((float)rng.NextDouble() - 0.3f) * 0.07f;
                float lip = ((float)rng.NextDouble() - 0.4f) * 0.035f;            // the inner edge wanders a little
                var inner = new List<Vector2>();
                var outer = new List<Vector2>();
                for (int i = 0; i <= k; i++)
                {
                    float t = Mathf.Lerp(t0 + gap, t1 - gap, i / (float)k);
                    var p = At(t, out var n);
                    bool calm = NearSteps(p);
                    var pi = p - n * (calm ? 0 : lip + ((float)rng.NextDouble() - 0.5f) * 0.012f);
                    float r = Mathf.Max(d + ((float)rng.NextDouble() - 0.5f) * 0.05f, Reach(p, n));
                    inner.Add(pi);
                    outer.Add(p + n * r);
                }
                // clockwise from above: along the inner edge, then back along the outer one
                var poly = new List<Vector2>();
                for (int i = 0; i <= k; i++) poly.Add(inner[i]);
                for (int i = k; i >= 0; i--) poly.Add(outer[i]);
                poly.Reverse(); // (the inner edge runs clockwise round the pond = anticlockwise round the stone)
                float y1 = ch - 0.012f + (float)rng.NextDouble() * 0.02f;
                Slab(mb, poly, top - 0.03f, y1, 0.018f, stones[rng.Next(stones.Length)]);
                t0 = t1;
            }
            // the square corner over the steps
            {
                float d = Reach(new Vector2(-hx, hz), new Vector2(-0.7071f, 0.7071f)) * 0.7071f + 0.01f;
                var poly = new List<Vector2> { new Vector2(-hx - d, hz + d), new Vector2(-hx - 0.004f, hz + d),
                    new Vector2(-hx - 0.004f, hz + 0.004f), new Vector2(-hx - d, hz + 0.004f) };
                Slab(mb, poly, top - 0.03f, ch - 0.004f, 0.018f, stones[rng.Next(stones.Length)]);
            }
            // a few pebbles and moss tufts on the coping
            for (int i = 0; i < 12; i++)
            {
                var p = At((float)rng.NextDouble() * total, out var n) + n * (0.12f + (float)rng.NextDouble() * 0.14f);
                var e = new Vector3(p.x, ch + 0.012f, p.y);
                if (i % 2 == 0) mb.Sphere(e, new Vector3(0.03f, 0.016f, 0.025f), C("7a9a4a"), 4, 6);
                else mb.Sphere(e, new Vector3(0.022f, 0.016f, 0.02f), stones[rng.Next(stones.Length)], 4, 6);
            }
            // grass tufts tucked in at the rounded corners, where the stones meet the lawn
            Color32 grassA = C("5a8a3a"), grassB = C("8ab850");
            foreach (var cn in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            {
                var cc = new Vector2(cn.x * (holeX - 0.06f), cn.y * (holeZ - 0.06f));
                for (int b = 0; b < 9; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, len = 0.14f + (float)rng.NextDouble() * 0.16f;
                    var bp = new Vector3(cc.x + Mathf.Cos(a) * 0.06f, ch - 0.01f, cc.y + Mathf.Sin(a) * 0.06f);
                    var tip = bp + new Vector3(Mathf.Cos(a) * len * 0.35f, len, Mathf.Sin(a) * len * 0.35f);
                    mb.Tube(new List<Vector3> { bp, Vector3.Lerp(bp, tip, 0.6f) + Vector3.up * 0.01f, tip },
                        new List<float> { 0.007f, 0.005f, 0.0015f }, 4, b % 2 == 0 ? grassA
                            : grassB);
                }
            }
            var edge = Mats.MakeObj("PondEdge", mb.ToMesh("pond_edge"), Mats.Toon(Color.white, null, false, 0.2f, 0.05f, "pondedge"),
                transform);
            void Box(Vector3 c, Vector3 sz)
            {
                var bc = edge.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = sz;
            }
            // collide from behind the liner (the coping's overhang must not cover the walls for tools)
            float inner0 = 0.014f, dc = depth - over - inner0;
            float zc = s.z * 0.5f + inner0 + dc * 0.5f, xc = s.x * 0.5f + inner0 + dc * 0.5f;
            Box(new Vector3(0, ch * 0.5f, zc), new Vector3(s.x + (inner0 + dc) * 2f, ch, dc));
            Box(new Vector3(0, ch * 0.5f, -zc), new Vector3(s.x + (inner0 + dc) * 2f, ch, dc));
            Box(new Vector3(xc, ch * 0.5f, 0), new Vector3(dc, ch, s.z + inner0 * 2f));
            Box(new Vector3(-xc, ch * 0.5f, 0), new Vector3(dc, ch, s.z + inner0 * 2f));
            // rock steps in one corner, so the crew can climb into a drained pond and back out
            pondSteps.Clear();
            {
                var sm = new MB();
                float floorY = glassBottom + Mathf.Clamp(s.y * 0.12f, 0.035f, 0.12f) * 0.8f, rise = (ch - floorY) / 3f, run = 0.3f,
                    w = 0.55f;
                for (int k = 0; k < 2; k++)
                {
                    float topK = floorY + rise * (2 - k);  // k = 0: the higher step against the wall
                    var c = new Vector3(-s.x * 0.5f + run * (k + 0.5f), (glassBottom + topK) * 0.5f, s.z * 0.5f - w * 0.5f);
                    var sz = new Vector3(run, topK - glassBottom, w);
                    // an irregular slab of rock that fills the collider's box (its top is the tread)
                    var poly = new List<Vector2>();
                    int n = 7;
                    float ph = (float)rng.NextDouble() * 6.28f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -i / (float)n * Mathf.PI * 2f + ph; // clockwise from above
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float m = 1f / Mathf.Max(Mathf.Abs(dir.x) / (run * 0.5f), Mathf.Abs(dir.y) / (w * 0.5f)); // to the box's edge
                        m *= 0.96f + (float)rng.NextDouble() * 0.06f;
                        var q = new Vector2(c.x, c.z) + dir * m;
                        q.x = Mathf.Clamp(q.x, -s.x * 0.5f + 0.004f, c.x + run * 0.5f + 0.01f);
                        q.y = Mathf.Min(q.y, s.z * 0.5f - 0.004f);
                        poly.Add(q);
                    }
                    Slab(sm, poly, glassBottom, topK, 0.025f, stones[(k + 2) % stones.Length]);
                    Box(c, sz);
                    pondSteps.Add(new Bounds(c, sz));
                }
                // pebbles at the foot of the steps
                for (int i = 0; i < 5; i++)
                    sm.Sphere(new Vector3(-s.x * 0.5f + 0.62f + (float)rng.NextDouble() * 0.12f, floorY + 0.01f,
                        s.z * 0.5f - 0.05f - (float)rng.NextDouble() * 0.5f), new Vector3(0.03f, 0.018f, 0.026f),
                        stones[rng.Next(stones.Length)], 4, 6);
                Mats.MakeObj("PondSteps", sm.ToMesh("pond_steps"), Mats.Toon(Color.white, null, false, 0.2f, 0.05f, "pondedge"), transform);
            }
            var blk = new GameObject("PondBlocker");
            blk.transform.SetParent(transform, false);
            blk.layer = Layers.PlayerBlock;
            pondBlocker = blk.AddComponent<BoxCollider>();
            pondBlocker.center = new Vector3(0, ch + 1.0f, 0);
            pondBlocker.size = new Vector3(s.x - over, 2.0f, s.z - over);
            pondEdgeTop = ch;
        }

        /// <summary>Radius of the rounded pond corners (inner rim), 0 for tanks.</summary>
        float pondR;
        /// <summary>The pond's rock steps (tank space): the walls and bottom behind them get no dirt.</summary>
        readonly List<Bounds> pondSteps = new List<Bounds>();

        /// <summary>A flat rock: outline o (clockwise from above, roughly convex) from y0 up to y1, with a bevel round the
        /// top edge so it reads as a stone and not a box.</summary>
        static void Slab(MB mb, List<Vector2> o, float y0, float y1, float bev, Color32 col)
        {
            var c = Vector2.zero;
            foreach (var p in o) c += p;
            c /= o.Count;
            var ins = new List<Vector2>(o.Count);
            foreach (var p in o)
            {
                var d = c - p;
                float l = d.magnitude;
                ins.Add(l > bev * 2.5f ? p + d / l * bev : Vector2.Lerp(p, c, 0.4f));
            }
            float ym = y1 - bev;
            Color32 topC = Mats.Shade(col, 1.06f), sideC = Mats.Shade(col, 0.82f);
            int ct = mb.Vert(new Vector3(c.x, y1, c.y), Vector3.up, Vector2.zero, topC);
            int st = mb.VertCount;
            foreach (var p in ins) mb.Vert(new Vector3(p.x, y1, p.y), Vector3.up, Vector2.zero, topC);
            for (int i = 0; i < ins.Count; i++) mb.Tri(ct, st + i, st + (i + 1) % ins.Count);
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var pi = ins[i];
                var qi = ins[(i + 1) % o.Count];
                var dd = (q - p);
                if (dd.sqrMagnitude < 1e-8f) continue;
                dd.Normalize();
                var nn = new Vector3(-dd.y, 0, dd.x);
                int a = mb.Vert(new Vector3(p.x, y0, p.y), nn, Vector2.zero, sideC),
                    b = mb.Vert(new Vector3(q.x, y0, q.y), nn, Vector2.zero, sideC);
                int cc = mb.Vert(new Vector3(q.x, ym, q.y), nn, Vector2.zero, col),
                    d = mb.Vert(new Vector3(p.x, ym, p.y), nn, Vector2.zero, col);
                mb.Quad(a, b, cc, d);
                var bn = (nn + Vector3.up).normalized;
                int e = mb.Vert(new Vector3(p.x, ym, p.y), bn, Vector2.zero, col),
                    f = mb.Vert(new Vector3(q.x, ym, q.y), bn, Vector2.zero, col);
                int g = mb.Vert(new Vector3(qi.x, y1, qi.y), bn, Vector2.zero, topC),
                    h = mb.Vert(new Vector3(pi.x, y1, pi.y), bn, Vector2.zero, topC);
                mb.Quad(e, f, g, h);
            }
        }

        /// <summary>Is there rock at this spot of the pond: its steps, or the stones round its three rounded corners (tank space)?</summary>
        public bool InPondStone(Vector3 p)
        {
            foreach (var b in pondSteps) if (b.Contains(p)) return true;
            float hx = spec.size.x * 0.5f - 0.035f, hz = spec.size.z * 0.5f - 0.035f;
            if (pondR < 0.05f || p.y < glassBottom + spec.size.y - 0.12f || p.x < 0 && p.z > 0) return false;
            float dx = Mathf.Abs(p.x) - (hx - pondR), dz = Mathf.Abs(p.z) - (hz - pondR);
            return dx > 0 && dz > 0 && dx * dx + dz * dz > pondR * pondR;
        }

        /// <summary>Ponds: no dirt where nobody can see or reach it, behind and under the rock steps and in the top band of
        /// wall under the overhanging corner stones. Deterministic (built from the spec), so every peer agrees.</summary>
        void MaskPondHidden()
        {
            var s = spec.size;
            float top = glassBottom + s.y, hx = s.x * 0.5f - 0.035f, hz = s.z * 0.5f - 0.035f, R = pondR;
            bool Hidden(Vector3 tl)
            {
                foreach (var b in pondSteps)
                {
                    var e = b;
                    e.Expand(0.07f);
                    if (e.Contains(tl)) return true;
                }
                if (R > 0.05f && tl.y > top - 0.12f)
                {
                    // the three rounded corners (+x+z, +x-z, -x-z): outside the arc = under the rock
                    foreach (var cn in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                    {
                        var cc = new Vector2(cn.x * (hx - R), cn.y * (hz - R));
                        if ((tl.x - cc.x) * cn.x > 0 && (tl.z - cc.y) * cn.y > 0
                            && new Vector2(tl.x - cc.x, tl.z - cc.y).magnitude > R + 0.01f)
                            return true;
                    }
                }
                return false;
            }
            for (int i = 0; i < 4; i++)
            {
                if (panes[i] == null) continue;
                var pt = panes[i].transform;
                var lp = pt.localPosition;
                var lr = pt.localRotation;
                panes[i].MaskOut(p => Hidden(lr * p + lp));
            }
            if (gravel != null)
            {
                var gt = gravel.transform;
                var lp = gt.localPosition;
                var lr = gt.localRotation;
                gravel.MaskOut(p =>
                {
                    var tl = lr * p + lp;
                    foreach (var b in pondSteps)
                    {
                        var e = b;
                        e.Expand(0.07f);
                        e.size = new Vector3(e.size.x, 10f, e.size.z);
                        if (e.Contains(tl)) return true;
                    }
                    return false;
                });
            }
        }

        BoxCollider pondBlocker;
        float pondEdgeTop;
        /// <summary>The local player is down in this (pond) basin.</summary>
        public bool LocalInPond { get; private set; }
        /// <summary>The local player is standing inside this tank (not a pond: that's LocalInPond).</summary>
        public bool LocalInTank { get; private set; }

        /// <summary>Climbing into a tank: is the local player's body inside the glass?</summary>
        void UpdateLocalInTank()
        {
            var pc = PlayerController.I;
            // (in a giant tank you swim: World.TinyTank)
            if (pc == null || spec.Pond || Giant || pc.TinyS < 0.99f) { LocalInTank = false; return; }
            var lp = transform.InverseTransformPoint(pc.transform.position);
            var s = spec.size;
            LocalInTank = Mathf.Abs(lp.x) < s.x * 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f && lp.y > glassBottom - 0.15f
                && lp.y < glassBottom + s.y * 0.85f;
        }

        /// <summary>With water in the pond an invisible wall keeps the local player out; once it's drained they can
        /// climb in (and the wall stays off until they're back out and clear of the edge).</summary>
        void UpdatePondBlocker()
        {
            if (pondBlocker == null) return;
            var pc = PlayerController.I;
            if (pc != null)
            {
                var lp = transform.InverseTransformPoint(pc.transform.position);
                var s = spec.size;
                bool inInner = Mathf.Abs(lp.x) < s.x * 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f && lp.y < pondEdgeTop - 0.15f;
                bool nearEdge = Mathf.Abs(lp.x) < s.x * 0.5f + 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f + 0.5f && lp.y < pondEdgeTop + 0.4f;
                if (!LocalInPond && inInner) LocalInPond = true;
                else if (LocalInPond && !nearEdge) LocalInPond = false;
            }
            bool on = level > 0.2f && !LocalInPond;
            if (pondBlocker.enabled != on) pondBlocker.enabled = on;
        }

        /// <summary>Floating lily pads (some with a flower) for ponds.</summary>
        void BuildLilies(Vector3 s, System.Random rng)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(s.x * s.z * 1.6f), 3, 12);
            lilies = new Transform[n];
            lilyYaw = new float[n];
            for (int i = 0; i < n; i++)
            {
                var mb = new MB();
                float r = 0.07f + (float)rng.NextDouble() * 0.07f;
                var pts = new List<Vector3>();
                for (int k = 0; k <= 20; k++)
                {
                    float a = 0.35f + k / 20f * (Mathf.PI * 2f - 0.7f); // a notch cut out of the pad
                    pts.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                }
                pts.Add(Vector3.zero);
                mb.FlatFan(pts, new Vector3(0, 0.002f, 0), C("5aa040"), C("3a7a30"), Vector3.up);
                if (rng.NextDouble() < 0.35)
                {
                    Color32 petal = rng.NextDouble() < 0.5 ? C("ffc0d8") : C("fff4f8");
                    for (int k = 0; k < 7; k++)
                    {
                        mb.Push(new Vector3(r * 0.2f, 0.012f, 0), Quaternion.Euler(-35, k * 360f / 7f, 0));
                        mb.Sphere(new Vector3(0, 0, 0.022f), new Vector3(0.012f, 0.006f, 0.026f), petal, 4, 6);
                        mb.Pop();
                    }
                    mb.Sphere(new Vector3(r * 0.2f, 0.022f, 0), 0.011f, C("ffd040"), 4, 6);
                }
                var go = Mats.MakeObj("Lily" + i, mb.ToMesh("lily"), Mats.Vertex, transform, false);
                go.transform.localPosition = new Vector3(((float)rng.NextDouble() - 0.5f) * (s.x - 0.3f), glassBottom + s.y * 0.9f,
                    ((float)rng.NextDouble() - 0.5f) * (s.z - 0.3f));
                lilies[i] = go.transform;
                lilyYaw[i] = (float)rng.NextDouble() * 360f;
            }
        }

        /// <summary>Bubbles only rise while water covers the air stone, live just long enough to reach the
        /// surface and pop there: a drained tank has none, and a draining tank loses them from the top down.</summary>
        void UpdateBubbles()
        {
            if (bubbles == null) return;
            float depth = WaterTopLocal - bubbles.transform.localPosition.y;
            var em = bubbles.emission;
            em.rateOverTime = depth > 0.05f ? airRate * Mathf.Clamp01((depth - 0.05f) / 0.12f) : 0f;
            var main = bubbles.main;
            main.startLifetime = Mathf.Clamp(depth / 0.2f, 0.1f, 8f);
            int n = bubbles.particleCount;
            if (n == 0) return;
            if (bubbleBuf == null || bubbleBuf.Length < n) bubbleBuf = new ParticleSystem.Particle[Mathf.Max(64, n * 2)];
            n = bubbles.GetParticles(bubbleBuf, n);
            float topW = WaterTopWorld - 0.004f;
            bool changed = false;
            for (int i = 0; i < n; i++)
                if (bubbleBuf[i].position.y > topW && bubbleBuf[i].remainingLifetime > 0)
                {
                    bubbleBuf[i].remainingLifetime = 0;
                    changed = true;
                }
            if (changed) bubbles.SetParticles(bubbleBuf, n);
        }
    }
}

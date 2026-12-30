using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town's streets: asphalt, kerbs, markings, lamps, signs, traffic lights.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ the street network
        static void Arc(List<Vector3> l, Vector3 c, float r, float a0, float a1, float step = 6f)
        {
            int k = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / step));
            for (int i = 0; i <= k; i++)
            {
                float a = Mathf.Lerp(a0, a1, (float)i / k) * Mathf.Deg2Rad;
                l.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r);
            }
        }

        static RoadNet BuildNet()
        {
            var n = new RoadNet();
            float Z = StreetZ;
            Vector3 Y(float x, float z, float h) => new Vector3(x, h, z);
            int mW = n.AddNode(Y(AveW, Z, HWest)), m1 = n.AddNode(Y(Ave1, Z, 0), true), m2 = n.AddNode(Y(Ave2, Z, 0), true);
            int m3 = n.AddNode(Y(Ave3, Z, 0), false, RoundR), mE = n.AddNode(Y(AveE, Z, HEast));
            int s1 = n.AddNode(Y(Ave1, SouthZ, HSouth), TownJobs), s2 = n.AddNode(Y(Ave2, SouthZ, HSouth)),
                s3 = n.AddNode(Y(Ave3, SouthZ, HSouth), TownJobs);
            int n1 = n.AddNode(Y(Ave1, NorthZ, HNorth)), n2 = n.AddNode(Y(Ave2, NorthZ, HNorth)),
                n3 = n.AddNode(Y(Ave3, NorthZ, HNorth + 0.5f));
            int nW = n.AddNode(Y(AveW, NorthZ, HNorthW)), nE = n.AddNode(Y(AveE, NorthZ, HNorthE));
            var grades = new Dictionary<int, float[]>(); // where a road climbs or falls between its junctions
            // Main Street: up to Sparky's in the west and Glass Act in the east
            grades[n.AddEdge(mW, m1, null, 8.5f)] = new[] { 57f, HWest, 80f, 0f };
            n.AddEdge(m1, m2, null, 8f);
            n.AddEdge(m2, m3, null, 8.5f);
            grades[n.AddEdge(m3, mE, null, 9.5f)] = new[] { 43f, HEast };
            // the avenues
            n.AddEdge(m1, s1, null, 8f);
            n.AddEdge(m1, n1, null, 8f);
            n.AddEdge(m2, s2, null, 8f);
            n.AddEdge(m2, n2, null, 8f);
            n.AddEdge(m3, s3, null, 8.5f);
            n.AddEdge(m3, n3, null, 8.5f);
            // the ring road: sweeping corners, a bend behind the park and an S-bend in the east. South Street is level in
            // front of the job sites.
            const float R = 20f;
            var sw = new List<Vector3> { V(AveW, SouthZ + R) };
            Arc(sw, V(AveW + R, SouthZ + R), R, 180f, 270f);
            grades[n.AddEdge(mW, s1, sw, 10f)] = new[] { -54f, HSouth };
            n.AddEdge(s1, s2, null, 10f);
            n.AddEdge(s2, s3, null, 10f);
            var se = new List<Vector3> { V(AveE - R, SouthZ) };
            Arc(se, V(AveE - R, SouthZ + R), R, -90f, 0f);
            for (float z = SouthZ + R + 2.5f; z < Z - 1f; z += 2.5f)
            {
                float u = (z - (SouthZ + R)) / (Z - (SouthZ + R));
                se.Add(V(AveE + 7f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * u), z));
            }
            grades[n.AddEdge(s3, mE, se, 9f)] = new[] { 53f, HSouth };
            n.AddEdge(mE, nE, null, 9f);
            n.AddEdge(mW, nW, null, 9f);
            n.AddEdge(nE, n3, null, 9.5f);
            n.AddEdge(n3, n2, null, 10f);
            var bump = new List<Vector3>();
            for (float x = Ave2 - 2.5f; x > Ave1 + 1f; x -= 2.5f) bump.Add(V(x, NorthZ + Bend(x)));
            n.AddEdge(n2, n1, bump, 8f);
            n.AddEdge(n1, nW, null, 9.5f);
            // Hillcrest: up the mountain from both ends of North Street, two plateaus with the villas in between
            var hc = new List<Vector3> { V(AveW, UpZ - R) };
            Arc(hc, V(AveW + R, UpZ - R), R, 180f, 90f);
            Arc(hc, V(AveE - R, UpZ - R), R, 90f, 0f);
            grades[n.AddEdge(nW, nE, hc, 9f)] = new[] { 60f, HHillW, 147f, HHillW, 187f, HHillE, 282f, HHillE };
            if (TownJobs)
            {
                // Harbour Heights: two avenues down to Harbour Road, which loops round to Coast Road by the sea
                int hA = n.AddNode(Y(Ave1, HarbourZ, HHarbour)), hB = n.AddNode(Y(Ave3, HarbourZ, HHarbour));
                int cA = n.AddNode(Y(Ave1, CoastZ, HCoast)), cB = n.AddNode(Y(Ave3, CoastZ, HCoast));
                n.AddEdge(s1, hA, null, 9f);
                n.AddEdge(s3, hB, null, 9f);
                n.AddEdge(hA, hB, null, 9f);
                n.AddEdge(cA, cB, null, 9.5f);
                var wl = new List<Vector3>();
                Arc(wl, V(DistW + R, HarbourZ - R), R, 90f, 180f);
                Arc(wl, V(DistW + R, CoastZ + R), R, 180f, 270f);
                grades[n.AddEdge(hA, cA, wl, 10f)] = new[] { 62f, HHarbour, -86f, HCoast };
                var el = new List<Vector3>();
                Arc(el, V(DistE - R, HarbourZ - R), R, 90f, 0f);
                Arc(el, V(DistE - R, CoastZ + R), R, 0f, -90f);
                grades[n.AddEdge(hB, cB, el, 10f)] = new[] { 58f, HHarbour, -(DistE - R - Ave3 + 2f), HCoast };
            }
            for (int i = 0; i < n.edges.Count; i++) n.Grade(i, grades.TryGetValue(i, out var g) ? g : new float[0]);
            return n;
        }

        // ------------------------------------------------------------------ roads, kerbs, markings
        /// <summary>A strip along a polyline between two side offsets (right of travel = +), with an optional kerb face.</summary>
        static void Ribbon(MB mb, List<Vector3> pts, float o0, float o1, float y, Color32 c, float face = 0f)
        {
            int start = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i);
                mb.Vert(pts[i] + sd * o0 + Vector3.up * y, Vector3.up, Vector2.zero, c);
                mb.Vert(pts[i] + sd * o1 + Vector3.up * y, Vector3.up, Vector2.zero, c);
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = start + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o1 > o0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
            if (face <= 0f) return;
            // the vertical face at o0 (a kerb facing the road)
            int fs = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i);
                var n = -sd.normalized * Mathf.Sign(o1 - o0);
                mb.Vert(pts[i] + sd * o0 + Vector3.up * (y - face), n, Vector2.zero, Mats.Shade(c, 0.82f));
                mb.Vert(pts[i] + sd * o0 + Vector3.up * y, n, Vector2.zero, Mats.Shade(c, 0.82f));
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = fs + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o1 > o0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
        }

        /// <summary>The outer edge of a sidewalk: a low wall down into the ground beside it.</summary>
        static void Skirt(MB mb, List<Vector3> pts, float o, float y, float depth, Color32 c)
        {
            int start = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i) * o;
                var n = sd.normalized;
                mb.Vert(pts[i] + sd + Vector3.up * y, n, Vector2.zero, c);
                mb.Vert(pts[i] + sd + Vector3.up * (y - depth), n, Vector2.zero, c);
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = start + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o > 0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
        }

        /// <summary>Dashes along a polyline (centre lines, give-way lines).</summary>
        static void Dashes(MB mb, List<Vector3> pts, float off, float dash, float gap, float w, Color32 c)
        {
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            float len = cum[pts.Count - 1];
            for (float s = gap * 0.5f; s + dash < len; s += dash + gap)
            {
                var a = RoadNet.At(pts, cum, s, out var d);
                var b = RoadNet.At(pts, cum, s + dash, out _);
                var sd = new Vector3(d.z, 0, -d.x).normalized;
                var m = (a + b) * 0.5f + sd * off;
                mb.Push(m + Vector3.up * 0.004f, Quaternion.LookRotation((b - a).sqrMagnitude > 1e-4f ? b - a : d));
                mb.Box(Vector3.zero, new Vector3(w, 0.008f, (b - a).magnitude), c);
                mb.Pop();
            }
        }

        static void Streets(Transform root, LocInfo info, RoadNet net, System.Random rng)
        {
            var mb = new MB();
            Color32 asphalt = C("5a5a64"), line = C("f0f0e0"), conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"),
                yellow = C("f2c43a");
            const float Hf = RoadNet.Half, Wk = RoadNet.Walk;
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                float c0 = net.DrawClear(e.a), c1 = net.DrawClear(e.b);
                var mid = RoadNet.Sub(e.pts, e.cum, c0, e.len - c1);
                // (cut along the lines on it: in a bend on a slope one wide strip comes up through them here and there)
                var cuts = new[] { -Hf, -Hf + 0.22f, -Hf + 0.32f, 0f, Hf - 0.32f, Hf - 0.22f, Hf };
                for (int i = 0; i + 1 < cuts.Length; i++) Ribbon(mb, mid, cuts[i], cuts[i + 1], 0f, asphalt);
                Ribbon(mb, mid, Hf - 0.32f, Hf - 0.22f, 0.008f, line);
                Ribbon(mb, mid, -Hf + 0.22f, -Hf + 0.32f, 0.008f, line);
                Dashes(mb, mid, 0f, 2f, 2f, 0.14f, line);
                // kerbs and sidewalks on both sides
                foreach (var sg in new[] { 1f, -1f })
                {
                    Ribbon(mb, mid, sg * Hf, sg * (Hf + 0.14f), 0.07f, curb, 0.075f);
                    Ribbon(mb, mid, sg * (Hf + 0.14f), sg * (Hf + Wk), 0.035f, conc);
                    Skirt(mb, mid, sg * (Hf + Wk), 0.035f, 0.32f, Mats.Shade(conc, 0.85f));
                }
                // paving joints across the sidewalks
                var cum = new float[mid.Count];
                for (int i = 1; i < mid.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(mid[i - 1], mid[i]);
                for (float s = 0.8f; s < cum[mid.Count - 1]; s += 1.6f)
                {
                    var p = RoadNet.At(mid, cum, s, out var d);
                    var sd = new Vector3(d.z, 0, -d.x).normalized;
                    foreach (var sg in new[] { 1f, -1f })
                    {
                        mb.Push(p + sd * sg * (Hf + 0.14f + (Wk - 0.14f) * 0.5f) + Vector3.up * 0.038f, Quaternion.LookRotation(d));
                        mb.Box(Vector3.zero, new Vector3(Wk - 0.14f, 0.004f, 0.025f), joint);
                        mb.Pop();
                    }
                }
            }
            // junctions
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (net.nodes[ni].edges.Count < 3) continue;
                Junction(mb, net, ni);
                if (net.nodes[ni].round > 0) Roundabout(mb, net, ni, rng);
            }
            // car parks: fish store front, Mega Mart, Glass Act yard, Sparky's
            mb.Box(new Vector3(46f, 0.004f, 7.9f), new Vector3(19f, 0.02f, 6.4f), C("6a6a72"));
            TownArt.ParkingBays(mb, 37.5f, 54.4f, 10.4f, 4.8f);
            mb.Box(new Vector3(39.8f, 0.004f, 34.0f), new Vector3(19.6f, 0.02f, 21f), C("6a6a72")); // (Scales & Tails stands on the corner)
            mb.Box(new Vector3(56.8f, 0.004f, 41.45f), new Vector3(14.4f, 0.02f, 6.1f), C("6a6a72"));
            mb.Box(new Vector3(56.8f, 0.004f, 23.95f), new Vector3(14.4f, 0.02f, 0.9f), C("b8b4ac"));
            for (int row = 0; row < 2; row++)
                for (float x = 31.5f; x <= 49f; x += 2.7f)
                    mb.Box(new Vector3(x, 0.016f, row == 0 ? 29.0f : 37.6f), new Vector3(0.1f, 0.01f, 4.8f), line);
            mb.Box(new Vector3(115f, 0.004f, 8.0f) + GlassOff, new Vector3(24f, 0.02f, 6.2f), C("8a8a90"));
            for (float x = 104f; x < 127f; x += 1.2f)
                mb.Box(new Vector3(x, 0.016f, 5.2f) + GlassOff, new Vector3(0.6f, 0.01f, 0.25f), yellow);
            mb.Box(new Vector3(-56f, 0.004f, 24.4f) + SparkyOff, new Vector3(20f, 0.02f, 4.6f), C("6a6a72"));
            for (float x = -65f; x <= -47f; x += 2.7f)
                mb.Box(new Vector3(x, 0.016f, 24.4f) + SparkyOff, new Vector3(0.1f, 0.01f, 4.4f), line);
            // our driveway (van + trailer) out to the sidewalk
            float vx = info.van.x, vz = info.van.z, z0 = StreetZ - StreetHalf;
            mb.Box(new Vector3(vx - 2.4f, 0.004f, vz), new Vector3(10.2f, 0.03f, 3.0f), C("b8b4ac"));
            mb.Box(new Vector3(vx + 2.2f, 0.004f, (vz + 1.5f + z0 - 1.8f) * 0.5f), new Vector3(7.2f, 0.03f, z0 - 1.8f - vz - 1.5f),
                C("b8b4ac"));
            for (float x = vx - 7.3f; x < vx + 2.6f; x += 2.0f) mb.Box(new Vector3(x, 0.02f, vz), new Vector3(0.025f, 0.004f, 3.0f), joint);
            foreach (var c in mb.Cells(48f)) EnvArt.Obj("Streets", c, root, Vector3.zero, 0, false);

            // walkers stroll the inner half of every straight stretch of sidewalk, and through the park
            foreach (var e in net.edges)
            {
                for (int i = 0; i < e.flat.Length - 1; i++)
                {
                    var a = e.flat[i];
                    var b = e.flat[i + 1];
                    a.y = b.y = 0;
                    if ((b - a).magnitude < 24f) continue;
                    var d = (b - a).normalized;
                    var sd = new Vector3(d.z, 0, -d.x);
                    if (i == 0) a += d * (net.DrawClear(e.a) + 0.5f);
                    if (i == e.flat.Length - 2) b -= d * (net.DrawClear(e.b) + 0.5f);
                    foreach (var sg in new[] { 1f, -1f })
                    {
                        var p = a + sd * sg * (RoadNet.Half + 1.2f);
                        var q = b + sd * sg * (RoadNet.Half + 1.2f);
                        info.walkLanes.Add(new Vector4(p.x, p.z, q.x, q.z));
                    }
                }
            }
            info.walkLanes.Add(new Vector4(0.6f, 23.5f, 0.6f, 46f));
            info.walkLanes.Add(new Vector4(-15f, 34.6f, 15f, 34.6f));
            // and up and down the public stairways
            foreach (var st in StairTab) if (TownJobs || st.y > SouthZ - 20f) info.walkLanes.Add(new Vector4(st.x, st.y, st.x, st.z));
        }

        static void Roundabout(MB mb, RoadNet net, int ni, System.Random rng)
        {
            var n = net.nodes[ni];
            var c = n.p;
            Color32 line = C("f0f0e0"), curb = C("dedad2");
            mb.Torus(c + new Vector3(0, 0.002f, 0), 5.35f, 0.05f, 56, 3, line);
            mb.Cylinder(c, 0.14f, 4.9f, 4.9f, 40, curb);
            mb.Cylinder(c + new Vector3(0, 0.14f, 0), 0.06f, 4.75f, 4.75f, 40, C("5fb84a"));
            TownArt.FishStatue(mb, c + new Vector3(0, 0.2f, 0), 1.6f, C("ff8a3a"));
            TownArt.Flowers(mb, c + new Vector3(0, 0.1f, 3.2f), new Vector2(3.2f, 0.9f), rng);
            TownArt.Flowers(mb, c + new Vector3(0, 0.1f, -3.2f), new Vector2(3.2f, 0.9f), rng);
            Solid(c + new Vector3(0, 1.5f, 0), new Vector3(6.6f, 3f, 6.6f));
        }

        // ------------------------------------------------------------------ lamps, trees, signs, benches, bus stops, traffic lights
        static void StreetFurniture(Transform root, RoadNet net, System.Random rng)
        {
            var lamp = HouseArt.StreetLight(false);
            var mb = new MB();
            const float Kerb = RoadNet.Half + 0.38f;
            // bus stops (their shelter stands at the back of the sidewalk)
            foreach (var (p,
                yaw) in new[] { (G3(-107f, StreetZ + RoadNet.Half + 1.95f), 180f), (G3(64f, StreetZ - RoadNet.Half - 2.0f), 0f),
                    (G3(Ave2 + RoadNet.Half + 1.95f, SouthZ + 12f), 270f),
                (G3(66f, NorthZ + RoadNet.Half + 1.95f), 180f), (G3(24f, UpZ - RoadNet.Half - 2.0f), 0f),
                (G3(-90f, HarbourZ - RoadNet.Half - 2.0f), 0f) })
            {
                TownArt.BusStop(mb, p, yaw);
                var q = Quaternion.Euler(0, yaw, 0);
                Solid(p + q * new Vector3(0, 1.2f, -0.62f), new Vector3(3.4f, 2.4f, 0.2f), yaw);
                keepFree.Add(MM(p.x - 3f, p.z - 3f, p.x + 3f, p.z + 3f));
            }
            // along every road: lamps, hydrants, bins and street trees on both sides
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                float s0 = net.DrawClear(e.a) + 3.5f, s1 = e.len - net.DrawClear(e.b) - 3.5f;
                int k = 0;
                for (float s = s0 + 4f; s < s1; s += 9f, k++)
                {
                    var p = RoadNet.At(e.pts, e.cum, s, out var d);
                    var right = new Vector3(d.z, 0, -d.x).normalized;
                    float sg = k % 2 == 0 ? 1f : -1f;
                    var kerb = p + right * sg * Kerb;
                    float face = YawOf(-right * sg);
                    if (Clear(kerb))
                    {
                        Put(lamp, kerb, face);
                        keepInfo.lamps.Add(kerb + lotOff + Quaternion.Euler(0, face, 0) * new Vector3(0, 4.12f, 1.05f));
                        Solid(kerb + Vector3.up * 2f, new Vector3(0.2f, 4f, 0.2f));
                        // something else on the kerb now and then, two metres on
                        var extra = kerb + d * 2.2f;
                        double r = rng.NextDouble();
                        if (Clear(extra))
                        {
                            if (r < 0.14)
                            {
                                TownArt.Hydrant(mb, extra);
                                Solid(extra + Vector3.up * 0.35f, new Vector3(0.3f, 0.7f, 0.3f));
                            }
                            else if (r < 0.26)
                            {
                                Put(TrashBin(C("3a7a4a")), extra);
                                Solid(extra + Vector3.up * 0.4f, new Vector3(0.6f, 0.8f, 0.6f));
                            }
                            else if (r < 0.31) TownArt.Bollard(mb, extra);
                        }
                    }
                    // a street tree on the lawn behind the sidewalk, either side
                    foreach (var tsg in new[] { 1f, -1f })
                    {
                        if (rng.NextDouble() < 0.45) continue;
                        var tp = p + d * (4.5f * tsg) + right * tsg * (RoadNet.Clear + 1.1f + (float)rng.NextDouble() * 0.6f);
                        var tr = MM(tp.x - 0.8f, tp.z - 0.8f, tp.x + 0.8f, tp.z + 0.8f);
                        if (!Free(tr) || !Clear(tp) || InsideRoom(tp.x, tp.z)) continue;
                        tp = G3(tp, -0.06f);
                        Put(rng.NextDouble() < 0.35 ? Maple(rng) : Tree(rng), tp, (float)rng.NextDouble() * 360f);
                        Solid(tp + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
                        taken.Add(tr);
                    }
                }
            }
            // traffic lights: a pole on the near right corner of every arm, its head over the lane
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (!net.nodes[ni].lights) continue;
                foreach (var hd in LightHeads(net, ni))
                {
                    var pole = new MB();
                    Color32 dark = C("2a2e34"), lens = C("3a3e44");
                    pole.Cylinder(Vector3.zero, 5.0f, 0.09f, 0.08f, 10, dark);
                    pole.Push(new Vector3(0, 4.85f, 0), Quaternion.identity);
                    pole.Box(new Vector3(1.1f, 0, 0), new Vector3(2.3f, 0.09f, 0.09f), dark);
                    pole.Pop();
                    // the head over the lane, and a small one on the pole
                    foreach (var (hp, s) in new[] { (hd.headLocal, 1f), (new Vector3(0, 2.6f, 0.12f), 0.7f) })
                    {
                        pole.RoundBox(hp + new Vector3(0, 0, -0.02f), new Vector3(0.36f, 1.02f, 0.26f) * s, 0.04f, dark, 1);
                        for (int i = 0; i < 3; i++)
                        {
                            var lp = hp + new Vector3(0, (0.32f - i * 0.32f) * s, 0.115f * s);
                            pole.Disc(lp, 0.12f * s, 14, Vector3.forward, lens);
                            pole.Box(lp + new Vector3(0, 0.13f * s, 0.06f * s), new Vector3(0.28f, 0.02f, 0.14f) * s, dark);
                        }
                        pole.Box(hp + new Vector3(0, 0, -0.17f * s), new Vector3(0.5f, 1.16f, 0.03f) * s, C("f2c43a"));
                    }
                    Put(pole, hd.pole, hd.yaw);
                    Solid(hd.pole + Vector3.up * 2.5f, new Vector3(0.22f, 5f, 0.22f));
                }
            }
            // signs: speed limits, give way at the side roads, parking, fish crossing by the park
            foreach (var (p, yaw, kind) in new[] { (G3(-86f, StreetZ - Kerb), 270f, 0), (G3(172f, StreetZ + Kerb), 90f, 0),
                (V(55.6f, 5.4f), 0f, 2), (V(-4f, StreetZ + Kerb), 90f, 3), (V(42f, StreetZ - Kerb), 270f, 3),
                (G3(Ave1 + Kerb, SouthZ + 30f), 180f, 0), (G3(Ave3 - Kerb, NorthZ - 26f), 0f, 0) })
                TownArt.RoadSign(mb, p, yaw, kind);
            for (int ni = 0; ni < net.nodes.Count; ni++)
                foreach (var ei in net.nodes[ni].edges)
                {
                    if (!net.IsStem(ni, ei)) continue;
                    // right of the traffic coming in
                    var u = net.ArmDir(ni, ei);
                    var r = new Vector3(-u.z, 0, u.x);
                    TownArt.RoadSign(mb, net.nodes[ni].p + u * 10.4f + r * Kerb, YawOf(u), 1);
                }
            TownArt.BikeRack(mb, new Vector3(18f, 0, 10.4f), 0, rng);
            TownArt.BikeRack(mb, new Vector3(-20f, 0, 22.6f), 180, rng);
            Put(mb, Vector3.zero);
            // billboards out by the ring road, wherever the houses left room
            foreach (var (bx, bz, yaw, bg, ac, txt, size,
                tc) in new[] { (-135f, -10f, 90f, "2fb8d8", "ff8a3a", "BUY BUBBLES", 0.7f, "ffffff"),
                    (202f, 46f, -90f, "ffd040", "e84a4a", "GLASS ACT · custom tanks", 0.45f, "2a2c34"),
                (-136f, 52f, 90f, "e84a4a", "f4f4f4", "MEGA MART · open 24/7", 0.5f, "ffffff"),
                (201f, -14f, -90f, "1f7fb8", "ffd040", "SEA LIFE BAY · this way", 0.45f, "ffffff") })
            {
                var q = Quaternion.Euler(0, yaw, 0);
                Vector3 at = default;
                bool found = false;
                for (int k = 0; k < 9 && !found; k++)
                {
                    at = G3(bx, bz + (k % 2 == 0 ? k : -k) * 3f, -0.1f);
                    var fr = RectOf(at, yaw, -4.2f, 4.2f, -0.8f, 0.8f);
                    if (!Free(fr)) continue;
                    taken.Add(fr);
                    found = true;
                }
                if (!found) continue;
                var bb = new MB();
                TownArt.Billboard(bb, Vector3.zero, 0f, C(bg), C(ac));
                Put(bb, at, yaw);
                Solid(at + Vector3.up * 2f, new Vector3(6f, 4f, 0.5f), yaw);
                Label(root, txt, at + q * new Vector3(1.0f, 6.3f, 0.14f), yaw, size, H(tc));
            }
            // street-level directions to the stores
            SignBoard(root, "<  SPARKY'S SPARES          REEF & RIPPLE  ·  GLASS ACT  >", new Vector3(-19.5f, 2.4f, 10.7f), 0,
                new Vector2(7.0f, 0.45f), C("2a5a8a"), C("f4f4f4"), H("ffffff"), 0.22f);
            var sp = new MB();
            foreach (var x in new[] { -3.2f, 3.2f }) sp.Cylinder(new Vector3(x, 0, 0), 2.2f, 0.05f, 0.05f, 8, C("a8acb4"));
            Put(sp, new Vector3(-19.5f, 0, 10.68f));
            foreach (var x in new[] { -3.2f, 3.2f }) Solid(new Vector3(-19.5f + x, 1.2f, 10.68f), new Vector3(0.14f, 2.4f, 0.14f));
        }

        /// <summary>A traffic light: where its pole stands, its head (pole-local), which way it faces, which axis it shows.</summary>
        public struct LightHead { public Vector3 pole, headLocal; public float yaw; public bool ns; }

        public static List<LightHead> LightHeads(RoadNet net, int ni)
        {
            var l = new List<LightHead>();
            var n = net.nodes[ni];
            foreach (var ei in n.edges)
            {
                var u = net.ArmDir(ni, ei);              // from the crossing out along the arm
                var r = new Vector3(-u.z, 0, u.x);        // right-hand side of the traffic coming in (it drives along -u)
                var pole = n.p + u * (RoadNet.Clear + 0.6f) + r * (RoadNet.Half + 0.45f);
                // pole-local: +z faces the oncoming cars (along u), the arm reaches over their lane (+x)
                l.Add(new LightHead { pole = pole, headLocal = new Vector3(2.15f, 4.35f, 0.12f), yaw = YawOf(u),
                    ns = RoadNet.NorthSouth(u) });
            }
            return l;
        }
    }
}

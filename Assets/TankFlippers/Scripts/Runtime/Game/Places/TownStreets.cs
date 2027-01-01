using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town's streets: asphalt, kerbs, markings, lamps, signs, traffic lights.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ roads, kerbs, markings
        /// <summary>A strip along a polyline between two side offsets (right of travel = +).</summary>
        static void Ribbon(MB mb, List<Vector3> pts, float o0, float o1, float y, Color32 c)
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
        }

        /// <summary>Dashes along a polyline (centre lines), from m0 behind its start to m1 before its end. They follow every bend and
        /// slope of the road (straight ones sank in or hung over where a street starts to climb).</summary>
        static void Dashes(MB mb, List<Vector3> pts, float m0, float m1, float dash, float gap, float w, Color32 c)
        {
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            for (float s = m0 + gap * 0.5f; s + dash < cum[pts.Count - 1] - m1; s += dash + gap)
                Ribbon(mb, RoadNet.Sub(pts, cum, s, s + dash), -w * 0.5f, w * 0.5f, 0.009f, c);
        }

        /// <summary>How much of a street's end the zebra crossing and its stop line take up (no centre line there).</summary>
        static float PaintClear(RoadNet net, int node) => net.nodes[node].End ? 0f
            : net.nodes[node].round > 0 ? 3.6f : net.nodes[node].edges.Count >= 3 ? 3.9f : 0f;

        /// <summary>The kerb and the sidewalk on one side of a street (sg 1 = right of its direction), closed on every side. At the ways
        /// into the lots the kerb is lowered to the asphalt.</summary>
        static void Kerbside(MB mb, List<Vector3> mid, float sg, List<WayIn> ways)
        {
            Color32 conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"), drive = C("b8b4ac");
            const float Hf = RoadNet.Half, Ck = RoadNet.Half + 0.14f, Cl = RoadNet.Clear, Ease = 0.6f, Low = 0.014f;
            var cum = new float[mid.Count];
            for (int i = 1; i < mid.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(mid[i - 1], mid[i]);
            float len = cum[mid.Count - 1];
            // where on this side the ways in are
            var open = new List<Vector2>();
            foreach (var wy in ways)
                for (int i = 0; i + 1 < mid.Count; i++)
                {
                    Vector3 a = mid[i], d = mid[i + 1] - a;
                    var v = new Vector3(wy.at.x - a.x, 0, wy.at.y - a.z);
                    var u = new Vector3(d.x, 0, d.z);
                    float l = u.magnitude, along = Vector3.Dot(v, u / l), off = (v.x * u.z - v.z * u.x) / l * sg;
                    // (one right at the end of a street goes on in the next)
                    float before = i == 0 ? wy.half + Ease : 0, after = i == mid.Count - 2 ? wy.half + Ease : 0;
                    if (along < -before || along > l + after || off < Hf || off > Cl + 0.5f) continue;
                    float at = cum[i] + along * d.magnitude / l;
                    open.Add(new Vector2(at - wy.half, at + wy.half));
                    break;
                }
            float Kerb(float s)
            {
                float k = 1f;
                foreach (var o in open) k = Mathf.Min(k, Mathf.Clamp01(Mathf.Max(o.x - s, s - o.y) / Ease));
                return k;
            }
            // the street's own points and those where a kerb goes down or up
            var at0 = new List<float>(cum);
            foreach (var o in open)
                foreach (var s in new[] { o.x - Ease, o.x, o.y, o.y + Ease }) if (s > 0.05f && s < len - 0.05f) at0.Add(s);
            at0.Sort();
            var pts = new List<Vector3>();
            var ks = new List<float>();
            float last = -1f;
            foreach (var s in at0)
            {
                if (s - last < 0.01f) continue;
                last = s;
                pts.Add(RoadNet.At(mid, cum, s, out _));
                ks.Add(Kerb(s));
            }
            // a strip along the street from (o0, y0) to (o1, y1); `n`: which way it faces, sideways (0 = up)
            void Strip(float o0, System.Func<float, float> y0, float o1, System.Func<float, float> y1,
                System.Func<float, Color32> c, float n)
            {
                int st = mb.VertCount;
                for (int i = 0; i < pts.Count; i++)
                {
                    var sd = RoadNet.Side(pts, i) * sg;
                    var nr = n == 0 ? Vector3.up : sd.normalized * n;
                    mb.Vert(pts[i] + sd * o0 + Vector3.up * y0(ks[i]), nr, Vector2.zero, c(ks[i]));
                    mb.Vert(pts[i] + sd * o1 + Vector3.up * y1(ks[i]), nr, Vector2.zero, c(ks[i]));
                }
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    int a = st + i * 2;
                    if (sg > 0 == n <= 0) mb.Quad(a, a + 2, a + 3, a + 1); else mb.Quad(a, a + 1, a + 3, a + 2);
                }
            }
            float Top(float k) => Mathf.Lerp(Low, 0.07f, k);
            float In(float k) => Mathf.Lerp(Low, 0.035f, k);
            Color32 Pave(float k) => Color32.Lerp(drive, conc, k);
            Color32 face = Mats.Shade(curb, 0.82f), back = Mats.Shade(curb, 0.9f), skirt = Mats.Shade(conc, 0.85f);
            Strip(Hf, _ => -0.005f, Hf, Top, _ => face, -1f);
            Strip(Hf, Top, Ck, Top, _ => curb, 0);
            Strip(Ck, k => In(k) - 0.01f, Ck, Top, _ => back, 1f);
            Strip(Ck, In, Cl, _ => 0.035f, Pave, 0);
            Strip(Cl, _ => -0.285f, Cl, _ => 0.035f, _ => skirt, 1f);
            // paving joints across it
            for (float s = 0.8f; s < len; s += 1.6f)
            {
                if (Kerb(s) < 1f) continue;
                var p = RoadNet.At(mid, cum, s, out var d);
                var sd = new Vector3(d.z, 0, -d.x).normalized;
                mb.Push(p + sd * sg * (Ck + Cl) * 0.5f + Vector3.up * 0.038f, Quaternion.LookRotation(d));
                mb.Box(Vector3.zero, new Vector3(Cl - Ck, 0.004f, 0.025f), joint);
                mb.Pop();
            }
        }

        /// <summary>The edge of a country road: a strip of gravel that runs out into the grass.</summary>
        static void Shoulder(MB mb, List<Vector3> mid, float sg)
        {
            Color32 gravel = C("a79f8f"), dust = C("8f9a68");
            const float Hf = RoadNet.Half;
            void Strip(float o0, float y0, Color32 c0, float o1, float y1, Color32 c1)
            {
                int st = mb.VertCount;
                for (int i = 0; i < mid.Count; i++)
                {
                    var sd = RoadNet.Side(mid, i) * sg;
                    float k = 1f + 0.12f * Mathf.Sin(i * 1.7f + sg);
                    mb.Vert(mid[i] + sd * o0 + Vector3.up * y0, Vector3.up, Vector2.zero, c0);
                    mb.Vert(mid[i] + sd * (o1 > Hf + 1.2f ? Hf + (o1 - Hf) * k : o1) + Vector3.up * y1, Vector3.up, Vector2.zero, c1);
                }
                for (int i = 0; i + 1 < mid.Count; i++)
                {
                    int a = st + i * 2;
                    if (sg > 0) mb.Quad(a, a + 2, a + 3, a + 1); else mb.Quad(a, a + 1, a + 3, a + 2);
                }
            }
            Strip(Hf, 0f, gravel, Hf + 0.8f, -0.02f, gravel);
            Strip(Hf + 0.8f, -0.02f, gravel, Hf + 1.7f, -0.2f, dust);
        }

        /// <summary>Where a sidewalk stops: a low ramp down to the ground.</summary>
        static void WalkEnd(MB mb, Vector3 p, Vector3 outward, Vector3 side)
        {
            Color32 conc = C("c9c5bd");
            Vector3 a = p + side * RoadNet.Half, b = p + side * RoadNet.Clear, up = Vector3.up;
            int i = mb.Vert(a + up * 0.07f, up, Vector2.zero, conc), j = mb.Vert(b + up * 0.035f, up, Vector2.zero, conc);
            int k = mb.Vert(b + outward * 0.9f - up * 0.25f, up, Vector2.zero, conc), l = mb.Vert(a + outward * 0.9f - up * 0.03f, up,
                Vector2.zero, conc);
            if (Vector3.Dot(Vector3.Cross(side, outward), up) < 0) mb.Quad(i, l, k, j); else mb.Quad(i, j, k, l);
        }

        /// <summary>A way from the street into a lot: a point on the outer edge of the sidewalk (town space) and half its width.</summary>
        public struct WayIn { public string name; public Vector2 at; public float half; public int loc; }

        /// <summary>The driveway of a job's lot: where it meets the street (site-local x), half its width. The van stands along the street
        /// (HouseFront) and swings out to its left: the way out lies ahead of it, as wide as van and trailer need.</summary>
        static void SiteDrive(int loc, out float x, out float half)
        {
            half = 2.6f;
            switch (loc)
            {
                case 1: x = -3.0f + DriveAhead; break;
                case 4: x = -2.1f + DriveAhead; break;
                case 7: x = -0.6f + DriveAhead; break;
                case 12:
                case 13: x = YardDriveX; half = 1.7f; break;
                case 17: x = -11.6f; half = 4.5f; break; // the car parks of the zoo and the Sea Life park
                case 18: x = -17f; half = 5f; break;
                default: x = -3.2f + DriveAhead; break;
            }
        }

        /// <summary>From the van on its spot to the middle of the way out.</summary>
        public const float DriveAhead = 6.0f;

        /// <summary>Every way from a street into a lot: our driveway, the stores' car parks, the job sites.</summary>
        public static List<WayIn> WaysIn()
        {
            const float N = StreetZ + RoadNet.Clear, S = StreetZ - RoadNet.Clear;
            var l = new List<WayIn>
            {
                new WayIn { name = "our shop", at = new Vector2(ShopVan.x - 2.4f, S), half = 5.1f },
                new WayIn { name = "Reef & Ripple", at = new Vector2(46f, S), half = 9.5f },
                new WayIn { name = "Mega Mart", at = new Vector2(MartGate.center.x, N), half = MartGate.width * 0.5f },
                new WayIn { name = "Glass Act", at = new Vector2(115f + GlassOff.x, S), half = 12f },
                new WayIn { name = "Sparky's Spares", at = new Vector2(-56f + SparkyOff.x, N), half = 10f },
                new WayIn { name = "gas station", at = new Vector2(114.6f + GasOff.x, N), half = 13.1f },
                new WayIn { name = "breeding station", at = new Vector2(StationDrive, StationRect.yMax), half = 5.5f },
            };
            if (TownJobs)
                foreach (int loc in SiteLocs())
                {
                    SiteDrive(loc, out float x, out float half);
                    var p = SiteToTown(loc, new Vector3(x, 0, SiteRoadZ(loc) - RoadNet.Clear));
                    l.Add(new WayIn { name = Def(loc).name, at = new Vector2(p.x, p.z), half = half, loc = loc });
                }
            return l;
        }

        /// <summary>Mega Mart's car park meets Main Street here (the rest of its edge is a strip of lawn).</summary>
        static readonly Rect MartGate = MM(36.8f, StreetZ + RoadNet.Clear, 46.2f, 23.5f);

        static void Streets(Transform root, LocInfo info, RoadNet net, System.Random rng)
        {
            var mb = new MB();
            Color32 asphalt = C("5a5a64"), line = C("f0f0e0"), joint = C("a9a59d"), yellow = C("f2c43a"), park = C("6a6a72");
            const float Hf = RoadNet.Half;
            var ways = WaysIn();
            const float Town = 9f; // (so far out of a junction a country road still has sidewalks)
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                float c0 = net.DrawClear(e.a), c1 = net.DrawClear(e.b);
                var mid = RoadNet.Sub(e.pts, e.cum, c0, e.len - c1);
                // (cut along the lines on it: in a bend on a slope one wide strip comes up through them here and there)
                var cuts = new[] { -Hf, -Hf + 0.22f, -Hf + 0.32f, 0f, Hf - 0.32f, Hf - 0.22f, Hf };
                for (int i = 0; i + 1 < cuts.Length; i++) Ribbon(mb, mid, cuts[i], cuts[i + 1], 0f, asphalt);
                // (no lines on the streets people live in)
                if (e.country || Core(e))
                {
                    Ribbon(mb, mid, Hf - 0.32f, Hf - 0.22f, 0.008f, line);
                    Ribbon(mb, mid, -Hf + 0.22f, -Hf + 0.32f, 0.008f, line);
                    Dashes(mb, mid, PaintClear(net, e.a), PaintClear(net, e.b), 2f, 2f, 0.14f, line);
                }
                if (!e.country)
                {
                    // kerbs and sidewalks on both sides
                    foreach (var sg in new[] { 1f, -1f }) Kerbside(mb, mid, sg, ways);
                    continue;
                }
                float s0 = c0 + Town, s1 = e.len - c1 - Town;
                List<Vector3> from = RoadNet.Sub(e.pts, e.cum, c0, s0), open = RoadNet.Sub(e.pts, e.cum, s0, s1),
                    to = RoadNet.Sub(e.pts, e.cum, s1, e.len - c1);
                foreach (var sg in new[] { 1f, -1f })
                {
                    Kerbside(mb, from, sg, ways);
                    Kerbside(mb, to, sg, ways);
                    Shoulder(mb, open, sg);
                    WalkEnd(mb, open[0], (open[1] - open[0]).normalized, RoadNet.Side(open, 0) * sg);
                    int n = open.Count - 1;
                    WalkEnd(mb, open[n], (open[n - 1] - open[n]).normalized, RoadNet.Side(open, n) * sg);
                }
            }
            // junctions
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (net.nodes[ni].edges.Count < 3 && !net.nodes[ni].End) continue;
                Junction(mb, net, ni);
                if (net.nodes[ni].round > 0 && !net.nodes[ni].End) Roundabout(mb, net, ni, rng);
            }
            // car parks: fish store front, Mega Mart, Glass Act yard, Sparky's
            // (each of them right up to the sidewalk)
            const float South = StreetZ - RoadNet.Clear, North = StreetZ + RoadNet.Clear;
            mb.Box(new Vector3(46f, 0.004f, (4.7f + South) * 0.5f), new Vector3(19f, 0.02f, South - 4.7f), park);
            mb.Box(new Vector3(MartGate.center.x, 0.004f, MartGate.center.y), new Vector3(MartGate.width, 0.02f, MartGate.height), park);
            TownArt.ParkingBays(mb, 37.5f, 54.4f, 10.4f, 4.8f);
            mb.Box(new Vector3(39.8f, 0.004f, 34.0f), new Vector3(19.6f, 0.02f, 21f), C("6a6a72")); // (Scales & Tails stands on the corner)
            mb.Box(new Vector3(56.8f, 0.004f, 41.45f), new Vector3(14.4f, 0.02f, 6.1f), C("6a6a72"));
            mb.Box(new Vector3(56.8f, 0.004f, 23.95f), new Vector3(14.4f, 0.02f, 0.9f), C("b8b4ac"));
            for (int row = 0; row < 2; row++)
                for (float x = 31.5f; x <= 49f; x += 2.7f)
                    mb.Box(new Vector3(x, 0.016f, row == 0 ? 29.0f : 37.6f), new Vector3(0.1f, 0.01f, 4.8f), line);
            mb.Box(new Vector3(115f, 0.004f, (4.9f + South) * 0.5f) + GlassOff, new Vector3(24f, 0.02f, South - 4.9f), C("8a8a90"));
            for (float x = 104f; x < 127f; x += 1.2f)
                mb.Box(new Vector3(x, 0.016f, 5.2f) + GlassOff, new Vector3(0.6f, 0.01f, 0.25f), yellow);
            mb.Box(new Vector3(-56f, 0.004f, (North + 26.7f) * 0.5f) + SparkyOff, new Vector3(20f, 0.02f, 26.7f - North), park);
            for (float x = -65f; x <= -47f; x += 2.7f)
                mb.Box(new Vector3(x, 0.016f, 24.4f) + SparkyOff, new Vector3(0.1f, 0.01f, 4.4f), line);
            // our driveway (van + trailer) out to the sidewalk
            float vx = info.van.x, vz = info.van.z, z0 = StreetZ - StreetHalf;
            float pad0 = vz - 1.5f, pad1 = z0 - 1.8f, padZ = (pad0 + pad1) * 0.5f, padL = pad1 - pad0;
            mb.Box(new Vector3(vx - 2.4f, 0.004f, padZ), new Vector3(10.2f, 0.03f, padL), C("b8b4ac"));
            for (float x = vx - 7.3f; x < vx + 2.6f; x += 2.0f)
                mb.Box(new Vector3(x, 0.02f, padZ), new Vector3(0.025f, 0.004f, padL), joint);
            // (a stone sill where the paving of a big place begins right behind the sidewalk)
            foreach (var w in ways)
            {
                if (w.loc != 17 && w.loc != 18 && w.at != new Vector2(StationDrive, StationRect.yMax)) continue;
                float sill = LandH(w.at.x, w.at.y), up = StreetGap(w.at.x, w.at.y + 0.6f) > 0f ? 1f : -1f;
                mb.Box(new Vector3(w.at.x, sill - 0.045f, w.at.y + up * 0.1f), new Vector3(w.half * 2f + 0.3f, 0.13f, 0.5f), joint);
            }
            foreach (var c in mb.Cells(48f)) EnvArt.Obj("Streets", c, root, Vector3.zero, 0, false);

            // walkers stroll the inner half of every straight stretch of sidewalk, and through the park
            foreach (var e in net.edges)
            {
                if (e.country) continue;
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
        }

        /// <summary>A street of the core (else of a suburb).</summary>
        static bool Core(RoadNet.Edge e) => !e.country && e.max.y < 100f && e.min.x > -140f;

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
                (G3(66f, NorthZ + RoadNet.Half + 1.95f), 180f), (G3(52f, UpZ - RoadNet.Half - 2.0f), 0f),
                (G3(-62f, HarbourZ + RoadNet.Half + 1.95f), 180f), (G3(-350f, 34f + RoadNet.Half + 1.95f), 180f),
                (G3(-276f, CoastZ - RoadNet.Half - 2.0f), 0f) })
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
                if (e.country) continue;
                float s0 = net.DrawClear(e.a) + 3.5f, s1 = e.len - net.DrawClear(e.b) - 3.5f, step = Core(e) ? 10f : 15f;
                int k = 0;
                for (float s = s0 + 4f; s < s1; s += step, k++)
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
                        var tr = Around(tp.x, tp.z, 0.8f);
                        if (!Free(tr) || !Clear(tp) || InsideRoom(tp.x, tp.z) || OnBorder(tp.x, tp.z)) continue;
                        // (a block of flats or a shop stands right at the sidewalk: what is left beside it is the way into its yard)
                        if (Gardens.Exists(g => g.lot.kind != 2 && g.q.Contains(tp.x, tp.z))) continue;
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
            // billboards by the roads out of town, wherever there is room
            foreach (var (bx, bz, yaw, bg, ac, txt, size,
                tc) in new[] { (-172f, 40f, 100f, "2fb8d8", "ff8a3a", "BUY BUBBLES", 0.7f, "ffffff"),
                    (212f, 30f, 90f, "ffd040", "e84a4a", "GLASS ACT · custom tanks", 0.45f, "2a2c34"),
                (-150f, 2f, -90f, "e84a4a", "f4f4f4", "MEGA MART · open 24/7", 0.5f, "ffffff"),
                (-114f, -138f, 80f, "1f7fb8", "ffd040", "SEA LIFE BAY · this way", 0.45f, "ffffff") })
            {
                var q = Quaternion.Euler(0, yaw, 0);
                Vector3 at = default;
                bool found = false;
                for (int k = 0; k < 9 && !found; k++)
                {
                    at = G3(bx, bz + (k % 2 == 0 ? k : -k) * 3f, -0.1f);
                    var fr = Box2.Of(at, yaw, -4.2f, 4.2f, -0.8f, 0.8f);
                    if (!Free(fr) || StreetGap(at.x, at.z) < 5f) continue;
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
            // the name of every suburb where its first street begins
            foreach (var (x, z, yaw, name, sub) in new[] { (-243f, 41.5f, 90f, "WILLOWBROOK", "please drive slowly, frogs crossing"),
                (28.5f, 196f, 180f, "HILLCREST", "the high life, seven metres up"), (-203f, CoastZ - 6.6f, 90f, "CORAL COVE", "mind the seagulls") })
            {
                var at = G3(x, z);
                var post = new MB();
                foreach (float k in new[] { -1.5f, 1.5f }) post.Box(new Vector3(k, 0.9f, -0.06f), new Vector3(0.12f, 1.8f, 0.1f), C("8a6a48"));
                Put(post, at, yaw);
                Solid(at + Vector3.up, new Vector3(3.3f, 2f, 0.2f), yaw);
                SignBoard(root, name, at + Vector3.up * 1.62f, yaw, new Vector2(3.6f, 0.7f), C("3a6a3a"), C("f4e8c8"), H("fff8e0"), 0.4f);
                SignBoard(root, sub, at + Vector3.up * 1.05f, yaw, new Vector2(3.2f, 0.32f), C("f4e8c8"), C("3a6a3a"), H("2a4a2a"), 0.17f);
                taken.Add(Around(x, z, 2f));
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

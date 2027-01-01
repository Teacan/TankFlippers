using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The lie of the land in and round the town: a gentle country between three metres below the shop's floor (the coast) and
    /// seven above it (the top of Hillcrest). One function rules it all: <see cref="LandH"/>, the height of the ground at a town-space
    /// point. Roads carry their own height profile (<see cref="RoadNet.Grade"/>), big lots and houses stand on level
    /// <see cref="Pad"/>s, and between them the ground is blended smoothly. It is a pure function of the layout (no random numbers), so
    /// every peer, the traffic, the pedestrians and the van all stand on the same ground.</summary>
    public static partial class Locations
    {
        /// <summary>A level piece of ground at a fixed height. `hard`: a quay, the ground doesn't lean on it.</summary>
        struct Pad
        {
            public Box2 r;
            public float h;
            public bool hard;
            /// <summary>A street cuts its corner off: there the ground belongs to the street.</summary>
            public bool cut;
        }

        static RoadNet plan;                 // the street network with its heights, in town space
        static bool planJobs;
        static readonly List<Pad> pads = new List<Pad>();
        static int bigPads;                  // the first pads are the big lots (the ground mesh follows their edges)
        static Field baseH, farH, seaD, hullD;
        // the part of the map anybody ever sees up close (all on a 40 m lattice)
        const float MapX0 = -520f, MapX1 = 560f, MapZ0 = -440f, MapZ1 = 440f;

        /// <summary>The town's street network (built once; the layout never changes).</summary>
        static RoadNet Plan()
        {
            if (plan != null && planJobs == TownJobs) return plan;
            planJobs = TownJobs;
            plan = BuildNet();
            RoadBuckets();
            if (seaD == null)
            {
                seaD = new Field(-800f, -500f, 840f, -60f, 5f, (x, z) => Field.Outside(SeaPoly, x, z));
                hullD = new Field(-800f, -500f, 840f, 760f, 10f, (x, z) => Field.Outside(LandPoly, x, z));
            }
            pads.Clear();
            void P(Box2 r, float h, bool hard = false) => pads.Add(new Pad { r = r, h = h, hard = hard });
            foreach (var e in Estates()) P(e.r, e.y);
            P(MM(64, 0, 96, 33), 0);         // the roundabout
            P(QuayRect, HHarbour, true);
            if (TownJobs) foreach (var s in SiteTable) pads.Add(new Pad { r = SiteLotTown(s.loc), h = RoadH(s.x, s.road),
                cut = s.loc == 18 });
            bigPads = pads.Count;
            BuildBase();
            PlanLots(plan);                  // every house on level ground of its own (Lots.cs) ...
            foreach (var l in Lots) P(l.pad, l.at.y);
            PadBuckets();
            BuildBase();                     // ... which the land then follows
            PlanGardens(plan);
            return plan;
        }

        // ------------------------------------------------------------------ what is near a point
        struct RoadSeg { public float ax, az, ay, dx, dz, dy, l2; public int e; }
        const float NearCell = 16f, RoadSee = 28f;
        static readonly Dictionary<long, RoadSeg[]> roadNear = new Dictionary<long, RoadSeg[]>();
        static readonly Dictionary<long, int[]> padNear = new Dictionary<long, int[]>();
        static readonly int[] noPads = new int[0];

        static long NearKey(float x, float z) => ((long)Mathf.FloorToInt(x / NearCell) << 32) ^ (uint)Mathf.FloorToInt(z / NearCell);

        static void Bucket<T>(Dictionary<long, List<T>> all, Rect r, float reach, T what)
        {
            for (float x = Mathf.Floor((r.xMin - reach) / NearCell); x <= Mathf.Floor((r.xMax + reach) / NearCell); x++)
                for (float z = Mathf.Floor((r.yMin - reach) / NearCell); z <= Mathf.Floor((r.yMax + reach) / NearCell); z++)
                {
                    long key = NearKey((x + 0.5f) * NearCell, (z + 0.5f) * NearCell);
                    if (!all.TryGetValue(key, out var l)) all[key] = l = new List<T>();
                    l.Add(what);
                }
        }

        static void RoadBuckets()
        {
            var all = new Dictionary<long, List<RoadSeg>>();
            for (int ei = 0; ei < plan.edges.Count; ei++)
            {
                var p = plan.edges[ei].pts;
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    Vector3 a = p[i], d = p[i + 1] - a;
                    var s = new RoadSeg { ax = a.x, ay = a.y, az = a.z, dx = d.x, dy = d.y, dz = d.z, l2 = d.x * d.x + d.z * d.z, e = ei };
                    // (long straight pieces in short ones: their boxes would be far too big)
                    int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(s.l2) / 24f));
                    var seen = new HashSet<long>();
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 u = a + d * (k / (float)n), v = a + d * ((k + 1f) / n);
                        var r = MM(Mathf.Min(u.x, v.x), Mathf.Min(u.z, v.z), Mathf.Max(u.x, v.x), Mathf.Max(u.z, v.z));
                        for (float x = Mathf.Floor((r.xMin - RoadSee) / NearCell); x <= Mathf.Floor((r.xMax + RoadSee) / NearCell); x++)
                            for (float z = Mathf.Floor((r.yMin - RoadSee) / NearCell); z <= Mathf.Floor((r.yMax + RoadSee) / NearCell); z++)
                            {
                                long key = NearKey((x + 0.5f) * NearCell, (z + 0.5f) * NearCell);
                                if (!seen.Add(key)) continue;
                                if (!all.TryGetValue(key, out var l)) all[key] = l = new List<RoadSeg>();
                                l.Add(s);
                            }
                    }
                }
            }
            roadNear.Clear();
            foreach (var kv in all) roadNear[kv.Key] = kv.Value.ToArray();
        }

        static void PadBuckets()
        {
            var all = new Dictionary<long, List<int>>();
            for (int i = 0; i < pads.Count; i++) Bucket(all, pads[i].r.Bounds, pads[i].hard ? 0f : PadReach, i);
            padNear.Clear();
            foreach (var kv in all) padNear[kv.Key] = kv.Value.ToArray();
        }

        static int[] PadsNear(float x, float z) => padNear.TryGetValue(NearKey(x, z), out var l) ? l : noPads;

        static float SegDist2(in RoadSeg s, float x, float z, out float t)
        {
            float px = x - s.ax, pz = z - s.az;
            t = s.l2 > 1e-6f ? Mathf.Clamp01((px * s.dx + pz * s.dz) / s.l2) : 0f;
            px -= s.dx * t;
            pz -= s.dz * t;
            return px * px + pz * pz;
        }

        /// <summary>How far the middle of the nearest road is (99 = more than 28 m), how high it lies there, and which it is.</summary>
        static float RoadDist(float x, float z, out float y, out int edge)
        {
            y = 0;
            edge = -1;
            if (!roadNear.TryGetValue(NearKey(x, z), out var l)) return 99f;
            float best = RoadSee * RoadSee;
            foreach (var s in l)
            {
                float d = SegDist2(s, x, z, out float t);
                if (d >= best) continue;
                best = d;
                y = s.ay + s.dy * t;
                edge = s.e;
            }
            return edge < 0 ? 99f : Mathf.Sqrt(best);
        }

        static float RoadDist(float x, float z) => RoadDist(x, z, out _, out _);

        /// <summary>How far a point is from the outer edge of the nearest sidewalk, circles and roundabouts too (less than 0 = on the
        /// street).</summary>
        static float StreetGap(float x, float z)
        {
            float d = RoadDist(x, z) - RoadNet.Clear;
            if (d > 90f) return d;
            foreach (var n in plan.nodes)
                if (n.round > 0) d = Mathf.Min(d, Vector2.Distance(new Vector2(x, z), new Vector2(n.p.x, n.p.z)) - n.round - RoadNet.Walk);
            return d;
        }

        /// <summary>Does a box stay m metres off every street?</summary>
        static bool OffStreet(in Box2 b, float m = 0f)
        {
            if (StreetGap(b.c.x, b.c.y) > b.Radius + m) return true;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = ((Quad2)b)[i], d = ((Quad2)b)[i + 1] - p;
                int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 1.2f));
                for (int k = 0; k < n; k++) if (StreetGap(p.x + d.x * k / n, p.y + d.y * k / n) < m - 0.02f) return false;
            }
            return StreetGap(b.c.x, b.c.y) >= m;
        }

        /// <summary>Height of the road nearest to a point.</summary>
        static float RoadH(float x, float z)
        {
            float best = float.MaxValue, h = 0;
            foreach (var e in plan.edges)
            {
                float d = RoadNear(e, x, z, float.MaxValue, out var y);
                if (d < best) { best = d; h = y; }
            }
            return h;
        }

        /// <summary>Plan distance from a point to a road's centre line (float.MaxValue if further than `reach`) and the
        /// road's height there.</summary>
        static float RoadNear(RoadNet.Edge e, float x, float z, float reach, out float y)
        {
            y = 0;
            if (x < e.min.x - reach || x > e.max.x + reach || z < e.min.y - reach || z > e.max.y + reach) return float.MaxValue;
            float best = float.MaxValue;
            var p = e.pts;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                float ax = p[i].x, az = p[i].z, bx = p[i + 1].x - ax, bz = p[i + 1].z - az;
                float l2 = bx * bx + bz * bz;
                float t = l2 > 1e-6f ? Mathf.Clamp01(((x - ax) * bx + (z - az) * bz) / l2) : 0f;
                float dx = x - ax - bx * t, dz = z - az - bz * t, d = dx * dx + dz * dz;
                if (d < best) { best = d; y = Mathf.Lerp(p[i].y, p[i + 1].y, t); }
            }
            return Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------ heights
        /// <summary>The land between the streets and lots: every one of them pulls it to its own height, near ones far more than distant
        /// ones (Shepard interpolation on a lattice). Notes how far the nearest of them is, too.</summary>
        static void BuildBase()
        {
            var src = new List<Vector4>(); // x, z, height, weight
            foreach (var e in plan.edges)
                for (float s = 2f; s < e.len; s += 5f)
                {
                    var p = RoadNet.At(e.pts, e.cum, s, out _);
                    src.Add(new Vector4(p.x, p.z, p.y, 5f));
                }
            foreach (var pd in pads)
            {
                if (pd.hard) continue;
                int nx = Mathf.Max(1, Mathf.RoundToInt(pd.r.hx * 2f / 9f)), nz = Mathf.Max(1, Mathf.RoundToInt(pd.r.hz * 2f / 9f));
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        var p = pd.r.P(pd.r.hx * (2f * i + 1f - nx) / nx, pd.r.hz * (2f * j + 1f - nz) / nz);
                        src.Add(new Vector4(p.x, p.y, pd.h, 9f));
                    }
            }
            var arr = src.ToArray();
            const float Cell = 8f;
            farH = new Field(MapX0, MapZ0, MapX1, MapZ1, Cell);
            var far = farH;
            baseH = new Field(MapX0, MapZ0, MapX1, MapZ1, Cell, (x, z) =>
            {
                float sw = 0, sh = 0, best = float.MaxValue;
                for (int k = 0; k < arr.Length; k++)
                {
                    float dx = arr[k].x - x, dz = arr[k].y - z, d2 = dx * dx + dz * dz + 6f;
                    float w = arr[k].w / (d2 * d2);
                    sw += w;
                    sh += w * arr[k].z;
                    if (d2 < best) best = d2;
                }
                far.v[Mathf.RoundToInt((x - far.x0) / Cell) * far.nz + Mathf.RoundToInt((z - far.z0) / Cell)] = Mathf.Sqrt(best);
                return sh / sw;
            });
        }

        /// <summary>The land without its roads, level lots and hills.</summary>
        static float BaseAt(float x, float z) => baseH.Smooth(x, z);

        const float RoadFlat = RoadNet.Clear + 0.3f, RoadReach = 9f, PadReach = 11f;

        /// <summary>How far the shore is: more than 0 on land, less in the water.</summary>
        static float ShoreDist(float x, float z) => z > -70f ? 99f : seaD.At(x, z);

        /// <summary>The height of the ground (metres above the shop's floor) at a town-space point: exact on the roads and level lots,
        /// smooth in between, with the hills outside the settled land and the bottom of the sea.</summary>
        public static float LandH(float x, float z)
        {
            Plan();
            // how strongly the nearest roads and lots hold the ground
            float sw = 0, sh = 0, near = 99f, street = 99f;
            foreach (int i in PadsNear(x, z))
            {
                float d = pads[i].r.Dist(x, z);
                if (pads[i].cut && d < 4f) d = Mathf.Max(d, 4f - StreetGap(x, z));
                if (d <= 0f) return pads[i].h;
                if (d >= PadReach || pads[i].hard) continue;
                float w = (1f - S01(d, 0f, PadReach)) / (d * Mathf.Sqrt(d) + 1e-3f);
                sw += w;
                sh += w * pads[i].h;
                near = Mathf.Min(near, d);
            }
            if (roadNear.TryGetValue(NearKey(x, z), out var segs))
                for (int i = 0; i < segs.Length;)
                {
                    // (all pieces of one road follow each other)
                    int e = segs[i].e;
                    float best = float.MaxValue, y = 0;
                    for (; i < segs.Length && segs[i].e == e; i++)
                    {
                        float d2 = SegDist2(segs[i], x, z, out float t);
                        if (d2 >= best) continue;
                        best = d2;
                        y = segs[i].ay + segs[i].dy * t;
                    }
                    float d = Mathf.Max(0f, Mathf.Sqrt(best) - RoadFlat);
                    near = Mathf.Min(near, d);
                    street = Mathf.Min(street, d);
                    if (d >= RoadReach) continue;
                    float w = (1f - S01(d, 0f, RoadReach)) / (d * Mathf.Sqrt(d) + 1e-3f);
                    sw += w;
                    sh += w * y;
                }
            // (the circles at the dead ends and the roundabout are wider than their road)
            foreach (var n in plan.nodes)
            {
                if (n.round <= 0) continue;
                float cx = x - n.p.x, cz = z - n.p.z, r = n.round + RoadNet.Walk + 0.3f, d2 = cx * cx + cz * cz;
                if (d2 > (r + RoadReach) * (r + RoadReach)) continue;
                float d = Mathf.Max(0f, Mathf.Sqrt(d2) - r), w = (1f - S01(d, 0f, RoadReach)) / (d * Mathf.Sqrt(d) + 1e-3f)
                    * S01(street, 0f, 2.5f);
                sw += w;
                sh += w * n.p.y;
                near = Mathf.Min(near, d);
            }
            float h = BaseAt(x, z);
            // open land is never perfectly smooth: a little by the lots, soft swells further out
            if (near > 2f) h += (Pn(x, z, 0.045f, 3.7f) - 0.5f) * 0.9f * S01(near, 3f, 24f);
            float open = near > 20f ? S01(farH.At(x, z), 24f, 70f) : 0f;
            if (open > 0f) h += open * (Pn(x, z, 0.013f, 8.9f) - 0.35f) * 5.5f;
            h = Wild(x, z, h);
            float shore = ShoreDist(x, z);
            if (shore < 26f) h = Mathf.Lerp(ShoreH(shore), h, S01(shore, 5f, 26f));
            const float W0 = 0.16f; // the free land's own weight: equal to a road or lot about 3 m away
            return (sh + h * W0) / (sw + W0);
        }

        /// <summary>The beach and the bottom of the sea, by the way to the shoreline.</summary>
        static float ShoreH(float d) => SeaY + (d > 0 ? d * 0.12f : Mathf.Max(d * 0.13f, -11f));

        /// <summary>Where you stand at a town-space point.</summary>
        /// <summary>Tests: what makes the ground as high as it is here.</summary>
        public static string WhyHigh(float x, float z)
        {
            string s = "land " + LandH(x, z).ToString("F2") + ", base " + BaseAt(x, z).ToString("F2") + ", road "
                + RoadDist(x, z, out float y, out int e).ToString("F2")
                + " m off at " + y.ToString("F2") + (e >= 0 ? " (" + plan.edges[e].name + ")" : "") + ", shore "
                    + ShoreDist(x, z).ToString("F1");
            foreach (int i in PadsNear(x, z)) if (pads[i].r.Dist(x, z) < PadReach) s += "\n      pad " + i + " at "
                + pads[i].h.ToString("F2") + ", " + pads[i].r.Dist(x, z).ToString("F2")
                + " m off, middle " + pads[i].r.c.ToString("F1") + " size " + (pads[i].r.hx * 2f).ToString("F1") + " x "
                    + (pads[i].r.hz * 2f).ToString("F1") + (pads[i].hard ? " hard" : "");
            return s;
        }

        public static float LandY(float x, float z) => Fine(x, z) ? LandH(x, z) : LandMeshH(x, z);

        /// <summary>A town-space point on the ground (plus `up` metres).</summary>
        static Vector3 G3(float x, float z, float up = 0f) => new Vector3(x, LandY(x, z) + up, z);
        static Vector3 G3(Vector3 p, float up = 0f) => new Vector3(p.x, LandY(p.x, p.z) + up, p.z);

        /// <summary>How the ground tilts at a point: the rotation that lays something with this yaw flat on it.</summary>
        static Quaternion Lay(float x, float z, float yaw, float len = 1.6f, float wid = 0.8f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 f = q * Vector3.forward * len, r = q * Vector3.right * wid;
            var df = new Vector3(2f * f.x, LandY(x + f.x, z + f.z) - LandY(x - f.x, z - f.z), 2f * f.z);
            var dr = new Vector3(2f * r.x, LandY(x + r.x, z + r.z) - LandY(x - r.x, z - r.z), 2f * r.z);
            return Quaternion.LookRotation(df, Vector3.Cross(df, dr));
        }

        /// <summary>The ground under a world-space point at the loaded location: the town's land, or the flat floor of
        /// a location outside the town.</summary>
        public static float GroundY(LocInfo info, Transform root, Vector3 world)
        {
            if (info == null || !info.town || info.townFrame == null) return root != null ? root.position.y : 0f;
            var l = info.townFrame.InverseTransformPoint(world);
            l.y = LandY(l.x, l.z);
            return info.townFrame.TransformPoint(l).y;
        }

        // ------------------------------------------------------------------ the ground mesh of the town
        /// <summary>The map in squares of 40 m: where there is a street, a lot or a path the ground is drawn (and walked on) in full
        /// detail, everywhere else by the coarse land mesh.</summary>
        const float Square = 40f, GroundCell = 1.5f;
        const int SqX = (int)((MapX1 - MapX0) / Square), SqZ = (int)((MapZ1 - MapZ0) / Square);
        static bool[,] fine;

        static bool Fine(float x, float z)
        {
            if (fine == null) FindFine();
            int i = Mathf.FloorToInt((x - MapX0) / Square), j = Mathf.FloorToInt((z - MapZ0) / Square);
            return i >= 0 && j >= 0 && i < SqX && j < SqZ && fine[i, j];
        }

        static void FindFine()
        {
            Plan();
            if (trail.Count == 0) LandPrep();
            var f = new bool[SqX, SqZ];
            System.Threading.Tasks.Parallel.For(0, SqX, i =>
            {
                for (int j = 0; j < SqZ; j++)
                    for (int k = 0; k < 81 && !f[i, j]; k++)
                    {
                        float x = MapX0 + (i + k % 9 / 8f) * Square, z = MapZ0 + (j + k / 9 / 8f) * Square;
                        bool yes = RoadDist(x, z) < 14f || TrailDist(x, z) < 6f;
                        foreach (int n in PadsNear(x, z)) yes |= !pads[n].hard && pads[n].r.Dist(x, z) < 6f;
                        f[i, j] = yes;
                    }
            });
            fine = f;
        }

        /// <summary>The town's ground: a grid whose lines follow the edges of the big lots, with holes where the job
        /// sites bring their own lawns, coloured by slope, a few centimetres lower under the streets (they have their own
        /// surface). The same mesh is the collider.</summary>
        static System.Collections.IEnumerator TownGround(Transform root, List<Rect> holes)
        {
            Fine(0, 0);
            // the lines of a row or a column of squares
            float[] Lines(float a, bool alongX)
            {
                var l = new List<float> { a, a + Square };
                void Line(float v, bool must)
                {
                    if (v <= a + 0.3f || v >= a + Square - 0.3f)
                    {
                        // (a hole's edge so close to the square's: the square gives way)
                        if (must && Mathf.Abs(v - a) > 1e-3f && Mathf.Abs(v - a - Square) < 0.31f && v < a + Square) l.Add(v);
                        else if (must && v > a && v < a + 0.31f) l.Add(v);
                        return;
                    }
                    for (int i = l.Count - 1; i >= 0; i--)
                    {
                        if (Mathf.Abs(l[i] - v) >= 0.3f) continue;
                        if (!must) return;
                        if (l[i] != a && l[i] != a + Square && !Must(l[i])) l.RemoveAt(i);
                    }
                    if (!l.Contains(v)) l.Add(v);
                }
                bool Must(float v)
                {
                    foreach (var h in holes)
                        if (Mathf.Abs((alongX ? h.xMin : h.yMin) - v) < 1e-3f || Mathf.Abs((alongX ? h.xMax : h.yMax)
                            - v) < 1e-3f) return true;
                    return false;
                }
                foreach (var h in holes)
                {
                    Line(alongX ? h.xMin : h.yMin, true);
                    Line(alongX ? h.xMax : h.yMax, true);
                }
                for (int i = 0; i < bigPads; i++)
                {
                    var b = pads[i].r.Bounds;
                    foreach (float o in new[] { 0f, 1.2f })
                    {
                        Line((alongX ? b.xMin : b.yMin) - o, false);
                        Line((alongX ? b.xMax : b.yMax) + o, false);
                    }
                }
                l.Sort();
                var r = new List<float>();
                for (int i = 0; i + 1 < l.Count; i++)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt((l[i + 1] - l[i]) / GroundCell));
                    for (int k = 0; k < n; k++) r.Add(Mathf.Lerp(l[i], l[i + 1], k / (float)n));
                }
                r.Add(l[l.Count - 1]);
                return r.ToArray();
            }
            var gxs = new float[SqX][];
            var gzs = new float[SqZ][];
            for (int i = 0; i < SqX; i++) gxs[i] = Lines(MapX0 + i * Square, true);
            for (int j = 0; j < SqZ; j++) gzs[j] = Lines(MapZ0 + j * Square, false);
            var todo = new List<Vector2Int>();
            for (int i = 0; i < SqX; i++) for (int j = 0; j < SqZ; j++) if (fine[i, j]) todo.Add(new Vector2Int(i, j));
            yield return null;
            const int Lot = 24;
            for (int from = 0; from < todo.Count; from += Lot)
            {
                var done = new MB[Mathf.Min(Lot, todo.Count - from)];
                System.Threading.Tasks.Parallel.For(0, done.Length, k => done[k] = GroundSquare(gxs, gzs, todo[from + k], holes));
                yield return null;
                for (int k = 0; k < done.Length; k++)
                {
                    if (done[k].VertCount == 0) continue;
                    var mesh = done[k].ToMesh("townground");
                    var mats = new[] { landTex, landFlat, landMown };
                    System.Array.Resize(ref mats, mesh.subMeshCount);
                    var go = Mats.MakeObj("LandTown" + todo[from + k].x + "_" + todo[from + k].y, mesh, mats, root, false);
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.AddComponent<GroundMark>();
                    if (k % 8 == 7) yield return null;
                }
            }
        }

        static MB GroundSquare(float[][] gxs, float[][] gzs, Vector2Int sq, List<Rect> holes)
        {
            float[] gx = gxs[sq.x], gz = gzs[sq.y];
            int nx = gx.Length, nz = gz.Length;
            var hs = new float[nx, nz];
            var sink = new float[nx, nz];
            var col = new Color[nx, nz];
            var rock = new float[nx, nz];
            var nrm = new Vector3[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = gx[i], z = gz[j];
                    hs[i, j] = LandH(x, z);
                    sink[i, j] = 0.13f * (1f - S01(StreetGap(x, z), -0.05f, 1.1f));
                    float sx = (LandH(x + 0.6f, z) - LandH(x - 0.6f, z)) / 1.2f, sz = (LandH(x, z + 0.6f) - LandH(x, z - 0.6f)) / 1.2f;
                    nrm[i, j] = new Vector3(-sx, 1f, -sz).normalized;
                    col[i, j] = LandColor(x, z, hs[i, j] - BaseAt(x, z), Mathf.Sqrt(sx * sx + sz * sz), out rock[i, j]);
                }
            var mb = new MB();
            var ix = new Dictionary<int, int>();
            int Vx(int i, int j, int s)
            {
                int key = (i * nz + j) * 3 + s;
                if (ix.TryGetValue(key, out var v)) return v;
                Color c = col[i, j];
                if (s != 1) c = new Color(c.r / avgTex.r, c.g / avgTex.g, c.b / avgTex.b, 1f);
                return ix[key] = mb.Vert(new Vector3(gx[i], hs[i, j] - 0.01f - sink[i, j], gz[j]), nrm[i, j],
                    new Vector2(gx[i], gz[j]), (Color32)c);
            }
            for (int i = 0; i + 1 < nx; i++)
                for (int j = 0; j + 1 < nz; j++)
                {
                    var c = new Vector2((gx[i] + gx[i + 1]) * 0.5f, (gz[j] + gz[j + 1]) * 0.5f);
                    bool hole = false;
                    foreach (var h in holes) if (h.Contains(c)) { hole = true; break; }
                    if (hole) continue;
                    int s = Mathf.Max(Mathf.Max(rock[i, j], rock[i, j + 1]), Mathf.Max(rock[i + 1, j + 1], rock[i + 1, j])) > 0.03f ? 1
                        : Mown(c.x, c.y) ? 2 : 0;
                    int a = Vx(i, j, s), b = Vx(i, j + 1, s), cc = Vx(i + 1, j + 1, s), d = Vx(i + 1, j, s);
                    mb.Sub(s);
                    // split along the flatter diagonal, so slopes stay smooth
                    if (Mathf.Abs(hs[i, j] - hs[i + 1, j + 1]) <= Mathf.Abs(hs[i, j + 1] - hs[i + 1, j])) mb.Quad(a, b, cc, d);
                    else mb.Quad(b, cc, d, a);
                    // an apron down the outer edge hides any gap to the coarse land
                    void Apron(int va, int vb)
                    {
                        mb.Quad(va, vb, mb.Vert(mb.V[vb] + Vector3.down * 0.8f, mb.N[vb], mb.UV[vb], mb.C[vb]),
                            mb.Vert(mb.V[va] + Vector3.down * 0.8f, mb.N[va], mb.UV[va], mb.C[va]));
                    }
                    if (i == 0 && !(sq.x > 0 && fine[sq.x - 1, sq.y])) Apron(b, a);
                    if (i == nx - 2 && !(sq.x + 1 < SqX && fine[sq.x + 1, sq.y])) Apron(d, cc);
                    if (j == nz - 2 && !(sq.y + 1 < SqZ && fine[sq.x, sq.y + 1])) Apron(cc, b);
                    if (j == 0 && !(sq.y > 0 && fine[sq.x, sq.y - 1])) Apron(a, d);
                }
            return mb;
        }

        /// <summary>The streets' own collider: asphalt, sidewalks and junctions as one smooth surface.</summary>
        static void StreetCollider(Transform root, RoadNet net)
        {
            var mb = new MB();
            foreach (var e in net.edges) Ribbon(mb, new List<Vector3>(e.pts), -RoadNet.Clear, RoadNet.Clear, 0f, White);
            for (int i = 0; i < net.nodes.Count; i++)
            {
                var n = net.nodes[i];
                if (n.round > 0) mb.Disc(n.p, n.round + RoadNet.Walk, 40, Vector3.up, White);
                else if (n.edges.Count >= 3)
                {
                    // the shape between its roads
                    int m = mb.Vert(n.p, Vector3.up, Vector2.zero, White), r0 = mb.VertCount;
                    var arms = Arms(net, i);
                    for (int k = 0; k < arms.Count; k++)
                    {
                        mb.Vert(arms[k].p - arms[k].r * RoadNet.Clear, Vector3.up, Vector2.zero, White);
                        foreach (var p in CornerLine(n.p, 0, arms[k], arms[(k + 1) % arms.Count], RoadNet.Clear)) mb.Vert(p, Vector3.up,
                            Vector2.zero, White);
                    }
                    int count = mb.VertCount - r0;
                    for (int k = 0; k < count; k++) mb.Tri(m, r0 + k, r0 + (k + 1) % count);
                }
            }
            var go = new GameObject("StreetCollider");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshCollider>().sharedMesh = mb.ToMesh("streetcol");
            go.AddComponent<GroundMark>();
        }
    }

    /// <summary>Marks a collider as ground: the van drives on it and never bumps into it.</summary>
    public class GroundMark : MonoBehaviour { }
}

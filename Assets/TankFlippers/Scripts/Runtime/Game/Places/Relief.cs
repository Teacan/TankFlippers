using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town's relief: it stands on a mountainside that steps down to the sea. Main Street (and the shop, at
    /// height 0) lies on a middle terrace; the avenues climb north to North Street and on to Hillcrest, a row of
    /// plateaus under the forest hill, and drop south to South Street, Harbour Road and the coast far below.
    /// One function rules it all: <see cref="LandH"/>, the height of the ground at a town-space point. Roads carry their
    /// own height profile (<see cref="RoadNet.Grade"/>), big lots are level <see cref="Pad"/>s, and between them the
    /// ground is blended smoothly. It is a pure function of the layout (no random numbers), so every peer, the traffic,
    /// the pedestrians and the van all stand on the same hill.</summary>
    public static partial class Locations
    {
        /// <summary>A level terrace (town-space x/z) at a fixed height.</summary>
        struct Pad { public Rect r; public float h; }

        // terrace heights (metres above the shop's floor)
        public const float HWest = 5f, HEast = 5.5f, HSouth = -8f, HNorth = 10.5f, HNorthW = 13f, HNorthE = 14f, HHillW = 23f, HHillE = 28f,
            HHarbour = -21f, HCoast = -36f;

        static RoadNet plan;                 // the street network with its heights, in town space
        static bool planJobs;
        static readonly List<Pad> pads = new List<Pad>();
        static float[,] baseH;               // the smooth slope between everything, on a coarse lattice
        const float BaseCell = 4f, BaseX0 = -200f, BaseX1 = 328f, BaseZ1 = 280f;
        static float BaseZ0 => TownJobs ? CoastZ - 24f : -140f;

        /// <summary>The town's street network (built once; the layout never changes).</summary>
        static RoadNet Plan()
        {
            if (plan != null && planJobs == TownJobs) return plan;
            planJobs = TownJobs;
            plan = BuildNet();
            pads.Clear();
            baseH = null;
            void P(Rect r, float h) => pads.Add(new Pad { r = r, h = h });
            P(MM(-16, -13.5f, 16, 12.6f), 0);                                    // the shop
            P(MM(33.2f, -12.5f, 59, 12.6f), 0);                                  // Reef & Ripple
            P(MM(-19, 19, 19, 50), 0);                                           // Guppy Park
            P(MM(28, 23, 66, 62), 0);                                            // Mega Mart
            P(MM(64, 0, 96, 33), 0);                                             // the roundabout
            P(Shift(SparkyLot, SparkyOff), HWest);                               // Sparky's Spares
            // Glass Act, the gas station
            P(Shift(GlassLot, GlassOff), HEast);
            P(Shift(GasLot, GasOff), HEast);
            if (TownJobs)
                foreach (var s in SiteTable) P(SiteLotTown(s.loc), RoadH(s.x, s.road));
            bigPads = pads.Count;
            BuildBase();
            PlanLots(plan);   // every house on a level terrace of its own (Lots.cs) ...
            PadBuckets();
            BuildBase();      // ... which the slope then follows
            PlanGardens(plan);
            return plan;
        }

        // the terraces near a point (16 m cells, each listing those within reach)
        const float PadCell = 16f;
        static int[,][] padNear;
        static readonly int[] noPads = new int[0];

        static void PadBuckets()
        {
            int nx = Mathf.CeilToInt((BaseX1 - BaseX0) / PadCell), nz = Mathf.CeilToInt((BaseZ1 - BaseZ0) / PadCell);
            var l = new List<int>[nx, nz];
            for (int i = 0; i < pads.Count; i++)
            {
                var r = pads[i].r;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - PadReach - BaseX0) / PadCell)),
                    x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((r.xMax + PadReach - BaseX0) / PadCell));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - PadReach - BaseZ0) / PadCell)),
                    z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((r.yMax + PadReach - BaseZ0) / PadCell));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) (l[x, z] ??= new List<int>()).Add(i);
            }
            padNear = new int[nx, nz][];
            for (int x = 0; x < nx; x++) for (int z = 0; z < nz; z++) padNear[x, z] = l[x, z] != null ? l[x, z].ToArray() : noPads;
        }

        static int[] PadsNear(float x, float z)
        {
            int i = Mathf.FloorToInt((x - BaseX0) / PadCell), j = Mathf.FloorToInt((z - BaseZ0) / PadCell);
            return i < 0 || j < 0 || i >= padNear.GetLength(0) || j >= padNear.GetLength(1) ? noPads : padNear[i, j];
        }

        static Rect Shift(Rect r, Vector3 o) => new Rect(r.x + o.x, r.y + o.z, r.width, r.height);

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

        static float RectDist(Rect r, float x, float z)
        {
            float dx = Mathf.Max(Mathf.Max(r.xMin - x, x - r.xMax), 0f), dz = Mathf.Max(Mathf.Max(r.yMin - z, z - r.yMax), 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The slope between the terraces: every road and every terrace pulls the ground to its own height, near
        /// ones far more than distant ones (Shepard interpolation on a 4 m lattice).</summary>
        static void BuildBase()
        {
            var src = new List<Vector4>(); // x, z, height, weight
            foreach (var e in plan.edges)
                for (float s = 2f; s < e.len; s += 4f)
                {
                    var p = RoadNet.At(e.pts, e.cum, s, out _);
                    src.Add(new Vector4(p.x, p.z, p.y, 4f));
                }
            foreach (var pd in pads)
                for (float x = pd.r.xMin + 3f; x < pd.r.xMax; x += 7f)
                    for (float z = pd.r.yMin + 3f; z < pd.r.yMax; z += 7f) src.Add(new Vector4(x, z, pd.h, 7f));
            int nx = Mathf.CeilToInt((BaseX1 - BaseX0) / BaseCell) + 1, nz = Mathf.CeilToInt((BaseZ1 - BaseZ0) / BaseCell) + 1;
            baseH = new float[nx, nz];
            var arr = src.ToArray();
            float z0 = BaseZ0;
            System.Threading.Tasks.Parallel.For(0, nx, i =>
            {
                float x = BaseX0 + i * BaseCell;
                for (int j = 0; j < nz; j++)
                {
                    float z = z0 + j * BaseCell, sw = 0, sh = 0;
                    for (int k = 0; k < arr.Length; k++)
                    {
                        float dx = arr[k].x - x, dz = arr[k].y - z, d2 = dx * dx + dz * dz + 6f;
                        float w = arr[k].w / (d2 * d2);
                        sw += w;
                        sh += w * arr[k].z;
                    }
                    baseH[i, j] = sh / sw;
                }
            });
        }

        /// <summary>The mountainside without its roads, terraces and hills (a smooth cubic through the lattice).</summary>
        static float BaseAt(float x, float z)
        {
            float fx = Mathf.Clamp((x - BaseX0) / BaseCell, 1f, baseH.GetLength(0) - 2.001f),
                fz = Mathf.Clamp((z - BaseZ0) / BaseCell, 1f, baseH.GetLength(1) - 2.001f);
            int i = (int)fx, j = (int)fz;
            fx -= i;
            fz -= j;
            float Row(int jj)
            {
                float a = baseH[i - 1, jj], b = baseH[i, jj], c = baseH[i + 1, jj], d = baseH[Mathf.Min(i + 2, baseH.GetLength(0) - 1), jj];
                return Bs(a, b, c, d, fx);
            }
            return Bs(Row(j - 1), Row(j), Row(j + 1), Row(Mathf.Min(j + 2, baseH.GetLength(1) - 1)), fz);
        }

        /// <summary>Uniform cubic B-spline.</summary>
        static float Bs(float a, float b, float c, float d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return ((1f - 3f * t + 3f * t2 - t3) * a + (4f - 6f * t2 + 3f * t3) * b + (1f + 3f * t + 3f * t2 - 3f * t3) * c + t3 * d) / 6f;
        }

        const float RoadFlat = RoadNet.Clear + 0.3f, RoadReach = 9f, PadReach = 11f;

        /// <summary>The height of the ground (metres above the shop's floor) at a town-space point: exact on the roads and
        /// terraces, smooth in between, with the hills and mountains outside the town.</summary>
        public static float LandH(float x, float z)
        {
            Plan();
            // how strongly the nearest roads and terraces hold the ground
            float sw = 0, sh = 0, near = 99f;
            foreach (int i in PadsNear(x, z))
            {
                float d = RectDist(pads[i].r, x, z);
                if (d <= 0f) return pads[i].h;
                if (d >= PadReach) continue;
                float w = (1f - S01(d, 0f, PadReach)) / (d * Mathf.Sqrt(d) + 1e-3f); // (between two terraces: an even bank)
                sw += w;
                sh += w * pads[i].h;
                near = Mathf.Min(near, d);
            }
            var es = plan.edges;
            for (int i = 0; i < es.Count; i++)
            {
                float d = RoadNear(es[i], x, z, RoadFlat + 22f, out var y);
                if (d > 1e6f) continue;
                d = Mathf.Max(0f, d - RoadFlat);
                near = Mathf.Min(near, d);
                if (d >= RoadReach) continue;
                float w = (1f - S01(d, 0f, RoadReach)) / (d * Mathf.Sqrt(d) + 1e-3f);
                sw += w;
                sh += w * y;
            }
            float h = BaseAt(x, z);
            // the ground between the lots is never perfectly smooth
            if (near > 2f) h += (Pn(x, z, 0.045f, 3.7f) - 0.5f) * 1.6f * S01(near, 2f, 14f);
            h = Wild(x, z, h);
            const float W0 = 0.16f; // the free slope's own weight: equal to a road or terrace about 3 m away
            return (sh + h * W0) / (sw + W0);
        }

        /// <summary>Where you stand at a town-space point.</summary>
        public static float LandY(float x, float z) => InTownRect(x, z) ? LandH(x, z) : LandMeshH(x, z);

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

        /// <summary>The ground under a world-space point at the loaded location: the town's hillside, or the flat floor of
        /// a location outside the town.</summary>
        public static float GroundY(LocInfo info, Transform root, Vector3 world)
        {
            if (info == null || !info.town || info.townFrame == null) return root != null ? root.position.y : 0f;
            var l = info.townFrame.InverseTransformPoint(world);
            l.y = LandY(l.x, l.z);
            return info.townFrame.TransformPoint(l).y;
        }

        // ------------------------------------------------------------------ the ground mesh of the town
        /// <summary>The part of the land drawn (and walked on) at full detail; the coarse land mesh starts at its edge.
        /// All four sides lie on the coarse lattice.</summary>
        public const float TownX0 = -170f, TownX1 = 300f, TownZ1 = 187f;
        static float TownZ0 => LandZ0;
        static bool InTownRect(float x, float z) => x >= TownX0 && x <= TownX1 && z >= TownZ0 && z <= TownZ1;

        /// <summary>The town's ground: a grid whose lines follow the kerbs and the terraces' edges, with holes where the job
        /// sites bring their own lawns, coloured by slope, a few centimetres lower under the streets (they have their own
        /// surface). The same mesh is the collider.</summary>
        const float GroundCell = 1.5f;

        static System.Collections.IEnumerator TownGround(Transform root, List<Rect> holes)
        {
            var xs = new List<float>();
            var zs = new List<float>();
            void Lines(List<float> l, float a, float b, params float[] off)
            {
                foreach (var o in off) { l.Add(a - o); l.Add(b + o); }
            }
            // (the house terraces aren't on lines of their own: the grid is fine enough for the level strip round each house)
            for (int pi = 0; pi < bigPads; pi++)
            {
                var p = pads[pi];
                Lines(xs, p.r.xMin, p.r.xMax, 0f, 1.2f, 3f, 5.5f);
                Lines(zs, p.r.yMin, p.r.yMax, 0f, 1.2f, 3f, 5.5f);
            }
            foreach (var sw in stepWalls)
            {
                // both sides of the gap between two gardens
                Vector3 a = sw.at + Quaternion.Euler(0, sw.yaw, 0) * new Vector3(sw.x0, 0, 0),
                    b = sw.at + Quaternion.Euler(0, sw.yaw, 0) * new Vector3(sw.x1, 0, 0);
                if (Mathf.Abs(a.x - b.x) > Mathf.Abs(a.z - b.z)) { xs.Add(a.x); xs.Add(b.x); }
                else { zs.Add(a.z); zs.Add(b.z); }
            }
            foreach (var e in plan.edges)
                for (int i = 0; i + 1 < e.flat.Length; i++)
                {
                    var a = e.flat[i];
                    var b = e.flat[i + 1];
                    if (Mathf.Abs(a.x - b.x) < 0.01f && Mathf.Abs(a.z - b.z) > 8f) Lines(xs, a.x, a.x, 5.2f, 6.4f, 8.5f, 11f);
                    else if (Mathf.Abs(a.z - b.z) < 0.01f && Mathf.Abs(a.x - b.x) > 8f) Lines(zs, a.z, a.z, 5.2f, 6.4f, 8.5f, 11f);
                }
            float[] Fill(List<float> l, float a, float b)
            {
                l.Add(a);
                l.Add(b);
                l.RemoveAll(v => v < a || v > b);
                l.Sort();
                var r = new List<float>();
                for (int i = 0; i < l.Count; i++)
                {
                    // lines closer than 35 cm merge (never a hole's edge)
                    if (r.Count > 0 && l[i] - r[r.Count - 1] < 0.35f && i < l.Count - 1)
                    {
                        bool Edge(float v)
                        {
                            foreach (var h in holes)
                                if (Mathf.Abs(h.xMin - v) < 1e-3f || Mathf.Abs(h.xMax - v) < 1e-3f || Mathf.Abs(h.yMin - v) < 1e-3f
                                    || Mathf.Abs(h.yMax - v) < 1e-3f)
                                    return true;
                            return false;
                        }
                        if (l[i] - r[r.Count - 1] < 1e-3f) continue;
                        if (!Edge(l[i])) continue;
                        if (!Edge(r[r.Count - 1]) && r.Count > 1) r.RemoveAt(r.Count - 1);
                    }
                    if (r.Count > 0)
                    {
                        float gap = l[i] - r[r.Count - 1];
                        int n = Mathf.CeilToInt(gap / GroundCell);
                        float from = r[r.Count - 1];
                        for (int k = 1; k < n; k++) r.Add(from + gap * k / n);
                    }
                    r.Add(l[i]);
                }
                return r.ToArray();
            }
            var gx = Fill(xs, TownX0, TownX1);
            var gz = Fill(zs, TownZ0, TownZ1);
            int nx = gx.Length, nz = gz.Length;
            var hs = new float[nx, nz];
            var sink = new float[nx, nz];
            var col = new Color[nx, nz];
            var rock = new float[nx, nz];
            var nrm = new Vector3[nx, nz];
            System.Threading.Tasks.Parallel.For(0, nx, i =>
            {
                for (int j = 0; j < nz; j++)
                {
                    float x = gx[i], z = gz[j];
                    hs[i, j] = LandH(x, z);
                    float d = 99f;
                    foreach (var e in plan.edges) d = Mathf.Min(d, RoadNear(e, x, z, 9f, out _));
                    foreach (var n in plan.nodes) if (n.round > 0)
                        d = Mathf.Min(d,
                            Vector2.Distance(new Vector2(x, z), new Vector2(n.p.x, n.p.z)) - n.round - RoadNet.Walk + RoadNet.Clear);
                    sink[i, j] = 0.13f * (1f - S01(d, RoadNet.Clear - 0.05f, RoadNet.Clear + 1.1f));
                    float sx = (LandH(x + 0.6f, z) - LandH(x - 0.6f, z)) / 1.2f, sz = (LandH(x, z + 0.6f) - LandH(x, z - 0.6f)) / 1.2f;
                    nrm[i, j] = new Vector3(-sx, 1f, -sz).normalized;
                    col[i, j] = LandColor(x, z, hs[i, j] - BaseAt(x, z), Mathf.Sqrt(sx * sx + sz * sz), out rock[i, j]);
                }
            });
            const int CH = 40;
            yield return null;
            for (int ci = 0; ci < nx - 1; ci += CH)
                for (int cj = 0; cj < nz - 1; cj += CH)
                {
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
                    int i1 = Mathf.Min(ci + CH, nx - 1), j1 = Mathf.Min(cj + CH, nz - 1);
                    for (int i = ci; i < i1; i++)
                        for (int j = cj; j < j1; j++)
                        {
                            var c = new Vector2((gx[i] + gx[i + 1]) * 0.5f, (gz[j] + gz[j + 1]) * 0.5f);
                            bool hole = false;
                            foreach (var h in holes) if (h.Contains(c)) { hole = true; break; }
                            if (hole) continue;
                            int s = Mathf.Max(Mathf.Max(rock[i, j], rock[i, j + 1]), Mathf.Max(rock[i + 1, j + 1], rock[i + 1, j])) > 0.03f
                                ? 1
                                : Mown(c.x, c.y) ? 2 : 0;
                            int a = Vx(i, j, s), b = Vx(i, j + 1, s), cc = Vx(i + 1, j + 1, s), d = Vx(i + 1, j, s);
                            mb.Sub(s);
                            // split along the flatter diagonal, so slopes stay smooth
                            if (Mathf.Abs(hs[i, j] - hs[i + 1, j + 1]) <= Mathf.Abs(hs[i, j + 1] - hs[i + 1, j])) mb.Quad(a, b, cc, d);
                            else mb.Quad(b, cc, d, a);
                            // an apron down the outer edge hides any gap to the coarse land
                            void Apron(int va, int vb)
                            {
                                mb.Quad(va, vb, mb.Vert(mb.V[vb] + Vector3.down * 1.5f, mb.N[vb], mb.UV[vb], mb.C[vb]),
                                    mb.Vert(mb.V[va] + Vector3.down * 1.5f, mb.N[va], mb.UV[va], mb.C[va]));
                            }
                            if (i == 0) Apron(b, a);
                            if (i == nx - 2) Apron(d, cc);
                            if (j == nz - 2) Apron(cc, b);
                        }
                    if (mb.VertCount == 0) continue;
                    var mesh = mb.ToMesh("townground");
                    var mats = new[] { landTex, landFlat, landMown };
                    System.Array.Resize(ref mats, mesh.subMeshCount);
                    var go = Mats.MakeObj("LandTown" + ci + "_" + cj, mesh, mats, root, false);
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.AddComponent<GroundMark>();
                    yield return null;
                }
        }

        /// <summary>The streets' own collider: asphalt, sidewalks and junctions as one smooth surface.</summary>
        static void StreetCollider(Transform root, RoadNet net)
        {
            var mb = new MB();
            foreach (var e in net.edges)
            {
                var l = new List<Vector3>(e.pts);
                Ribbon(mb, l, -RoadNet.Clear, RoadNet.Clear, 0f, White);
            }
            foreach (var n in net.nodes)
                if (n.round > 0) mb.Disc(n.p, n.round + RoadNet.Walk, 40, Vector3.up, White);
                else if (n.edges.Count >= 3)
                    mb.QuadFace(n.p + new Vector3(-RoadNet.Clear, 0, -RoadNet.Clear), n.p + new Vector3(-RoadNet.Clear, 0, RoadNet.Clear),
                        n.p + new Vector3(RoadNet.Clear, 0, RoadNet.Clear), n.p + new Vector3(RoadNet.Clear, 0, -RoadNet.Clear), White);
            var go = new GameObject("StreetCollider");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshCollider>().sharedMesh = mb.ToMesh("streetcol");
            go.AddComponent<GroundMark>();
        }

        // ------------------------------------------------------------------ walls, rails and steps
        /// <summary>Along every street: a railing where the ground drops away behind the sidewalk, a dry-stone wall where
        /// the slope starts right behind it. Runs after the buildings (they stand closer than any wall).</summary>
        static void StreetEdges(RoadNet net)
        {
            Color32 stone = C("a59a88"), cap = C("c8beac"), steel = C("4a5560");
            const float Step = 4f, Off = RoadNet.Clear + 0.35f;
            railLines.Clear();
            foreach (var e in net.edges)
            {
                float s0 = net.DrawClear(e.a) + 1.5f, s1 = e.len - net.DrawClear(e.b) - 1.5f;
                for (float s = s0; s + Step <= s1; s += Step)
                {
                    var a = RoadNet.At(e.pts, e.cum, s, out var da);
                    var b = RoadNet.At(e.pts, e.cum, s + Step, out var db);
                    foreach (var sg in new[] { 1f, -1f })
                    {
                        Vector3 ra = new Vector3(da.z, 0, -da.x).normalized * sg, rb = new Vector3(db.z, 0, -db.x).normalized * sg;
                        Vector3 pa = a + ra * Off, pb = b + rb * Off, m = (pa + pb) * 0.5f, o = (ra + rb).normalized;
                        float drop = m.y - LandH(m.x + o.x * 3.2f, m.z + o.z * 3.2f);
                        // where a level lot is cut into the slope right beside the street: a wall holds the street up
                        bool cliff = Held(Chunk(m), pa - ra * 0.35f, pb - rb * 0.35f, o);
                        if (Mathf.Abs(drop) < 1.0f) continue;
                        var rc = MM(Mathf.Min(pa.x, pb.x) - 0.1f, Mathf.Min(pa.z, pb.z) - 0.1f, Mathf.Max(pa.x, pb.x) + 0.1f,
                            Mathf.Max(pa.z, pb.z) + 0.1f);
                        bool free = true;
                        foreach (var t in lotRects) if (t.Overlaps(rc)) { free = false; break; }
                        if (!free && !cliff || !Clear(m)) continue;
                        if (cliff) { pa -= ra * 0.2f; pb -= rb * 0.2f; m = (pa + pb) * 0.5f; }
                        var run = pb - pa;
                        float len = run.magnitude;
                        float yaw = YawOf(run);
                        var mb = Chunk(m);
                        // (a plot that ends here needs no fence of its own)
                        if (Mathf.Abs(run.z) < 0.05f)
                            railLines.Add(new Line { alongX = true, c = m.z, a = Mathf.Min(pa.x, pb.x),
                                b = Mathf.Max(pa.x, pb.x), w = 0.6f });
                        if (Mathf.Abs(run.x) < 0.05f)
                            railLines.Add(new Line { c = m.x, a = Mathf.Min(pa.z, pb.z), b = Mathf.Max(pa.z, pb.z), w = 0.6f });
                        if (drop > 0)
                        {
                            mb.Push(m, Quaternion.LookRotation(run));
                            foreach (var y in new[] { 0.55f, 1.0f })
                                mb.Box(new Vector3(0, y, 0), new Vector3(0.06f, 0.06f, len), y > 0.9f ? Mats.Shade(steel, 1.25f) : steel);
                            mb.Pop();
                            foreach (var p in new[] { pa, (pa + pb) * 0.5f })
                                mb.Box(p + Vector3.up * 0.42f, new Vector3(0.09f, 1.2f, 0.09f), steel);
                            Solid(m + Vector3.up * 0.55f, new Vector3(0.14f, 1.1f + Mathf.Abs(run.y), len), yaw);
                        }
                        else
                        {
                            float hgt = Mathf.Min(1.1f, -drop * 0.6f);
                            mb.Push(m, Quaternion.LookRotation(run));
                            mb.Box(new Vector3(0, hgt * 0.5f - 0.15f, 0.02f), new Vector3(0.36f, hgt + 0.3f, len + 0.04f),
                                Mats.Shade(stone, 0.92f + 0.14f * Hash01((int)(m.x * 3), (int)(m.z * 3), 7)));
                            mb.Box(new Vector3(0, hgt + 0.03f, 0.02f), new Vector3(0.46f, 0.1f, len + 0.04f), cap);
                            for (int k = 0; k < 5; k++)
                            {
                                float u = -len * 0.5f + (k + 0.5f) * len / 5f,
                                    v = 0.12f + 0.55f * hgt * Hash01((int)(m.x * 5) + k, (int)(m.z * 5), 9);
                                foreach (var side in new[] { -0.185f, 0.185f })
                                    mb.Box(new Vector3(side, v, u), new Vector3(0.02f, 0.2f, 0.5f),
                                        Mats.Shade(stone, 0.78f + 0.3f * Hash01((int)(m.x * 7) + k, (int)(m.z * 7), 5)));
                            }
                            mb.Pop();
                            Solid(m + Vector3.up * (hgt * 0.5f), new Vector3(0.4f, hgt + 0.3f + Mathf.Abs(run.y), len), yaw);
                        }
                    }
                }
            }
        }

        /// <summary>A stone wall from the outer edge of a sidewalk (a to b, `o` = away from the street) down to the ground beside it, where
        /// that lies more than half a metre lower. Courses of blocks and a coping; the railing stands on it.</summary>
        static bool Held(MB mb, Vector3 a, Vector3 b, Vector3 o)
        {
            const float Row = 0.5f, Block = 1.1f, Thick = 0.22f;
            Vector3 ga = a + o * 0.7f, gb = b + o * 0.7f;
            float g = Mathf.Min(LandH(ga.x, ga.z), LandH(gb.x, gb.z));
            if (Mathf.Max(a.y - LandH(ga.x, ga.z), b.y - LandH(gb.x, gb.z)) < 0.5f) return false;
            Color32 stone = C("a59a88"), cap = C("c8beac");
            var d = b - a;
            float len = new Vector2(d.x, d.z).magnitude, bottom = g - 0.3f;
            var u = new Vector3(d.x, 0, d.z) / len;
            Vector3 P(float s, float y) => new Vector3(a.x + u.x * s + o.x * Thick, y, a.z + u.z * s + o.z * Thick);
            float Top(float s) => Mathf.Lerp(a.y, b.y, s / len) - 0.02f;
            bool right = Vector3.Dot(Vector3.Cross(Vector3.up, u), o) > 0;
            int r0 = Mathf.FloorToInt(bottom / Row), r1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) / Row);
            // (counted along the street, so the blocks go on from one piece of wall to the next)
            float run0 = a.x * u.x + a.z * u.z;
            for (int r = r0; r <= r1; r++)
            {
                float y0 = Mathf.Max(bottom, r * Row), y1 = (r + 1) * Row, shift = r % 2 == 0 ? 0 : Block * 0.5f;
                for (int k = Mathf.FloorToInt((run0 - shift) / Block); k * Block + shift < run0 + len; k++)
                {
                    float s0 = Mathf.Max(0, k * Block + shift - run0), s1 = Mathf.Min(len, (k + 1) * Block + shift - run0);
                    float t0 = Mathf.Min(y1, Top(s0)), t1 = Mathf.Min(y1, Top(s1));
                    if (s1 - s0 < 0.01f || t0 <= y0 && t1 <= y0) continue;
                    t0 = Mathf.Max(t0, y0);
                    t1 = Mathf.Max(t1, y0);
                    var c = Mats.Shade(stone, 0.8f + 0.28f * Hash01(k, r, (int)(a.x + a.z)));
                    if (right) mb.QuadFace(P(s0, y0), P(s0, t0), P(s1, t1), P(s1, y0), c);
                    else mb.QuadFace(P(s0, y0), P(s1, y0), P(s1, t1), P(s0, t0), c);
                }
            }
            mb.Push((a + b) * 0.5f + o * (Thick * 0.5f + 0.03f), Quaternion.LookRotation(d));
            mb.Box(new Vector3(0, 0.03f, 0), new Vector3(Thick + 0.08f, 0.12f, d.magnitude + 0.02f), cap);
            mb.Pop();
            return true;
        }

        /// <summary>A public stairway straight up or down the slope between two streets (north-south, 2.4 m wide): stone
        /// steps where it's steep, slabs where it's level, a handrail on both sides and lamps at the ends.</summary>
        static void Stairway(float x, float z0, float z1)
        {
            Color32 stone = C("bdb4a4"), side = C("938a7c"), steel = C("2f8fb0");
            const float W = 2.4f;
            bool alt = false;
            for (float z = z0; z < z1 - 0.05f;)
            {
                float d = 0.7f, ya = LandH(x, z), yb = LandH(x, Mathf.Min(z1, z + d));
                float rise = Mathf.Abs(yb - ya);
                if (rise > 0.17f) { d = Mathf.Max(0.3f, d * 0.17f / rise); yb = LandH(x, Mathf.Min(z1, z + d)); }
                if (z + d > z1) d = z1 - z;
                float top = Mathf.Max(ya, yb) + 0.03f;
                var p = new Vector3(x, top - 0.2f, z + d * 0.5f);
                Chunk(p).Box(p, new Vector3(W, 0.4f, d + 0.01f), alt ? stone : Mats.Shade(stone, 0.95f));
                foreach (var sx in new[] { -1f, 1f })
                    Chunk(p).Box(p + new Vector3(sx * (W * 0.5f + 0.1f), 0.06f, 0), new Vector3(0.2f, 0.5f, d + 0.01f), side);
                alt = !alt;
                z += d;
            }
            const float P = 2.4f;
            for (float z = z0 + 0.3f; z < z1 - 0.2f; z += P)
            {
                float e = Mathf.Min(P, z1 - 0.2f - z);
                foreach (var sx in new[] { -1f, 1f })
                {
                    float px = x + sx * (W * 0.5f + 0.1f);
                    Vector3 a = new Vector3(px, LandH(x, z), z), b = new Vector3(px, LandH(x, z + e), z + e), m = (a + b) * 0.5f;
                    if (Mathf.Abs(LandH(x, z - 1f) - LandH(x, z + e + 1f)) < 0.35f) continue;
                    var mb = Chunk(m);
                    mb.Box(a + Vector3.up * 0.65f, new Vector3(0.06f, 1.0f, 0.06f), steel);
                    mb.Push(m + Vector3.up * 1.12f, Quaternion.LookRotation(b - a));
                    mb.Box(Vector3.zero, new Vector3(0.07f, 0.07f, (b - a).magnitude), steel);
                    mb.Pop();
                }
            }
        }

        /// <summary>Things on the ground that the van may drive over (its collision boxes skip them).</summary>
        static readonly List<Rect> lotRects = new List<Rect>();   // houses, shops and lots: no wall or railing goes there
    }

    /// <summary>Marks a collider as ground: the van drives on it and never bumps into it.</summary>
    public class GroundMark : MonoBehaviour { }
}

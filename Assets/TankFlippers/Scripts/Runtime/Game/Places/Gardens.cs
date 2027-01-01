using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Who owns which piece of land, and what closes it off. Every house, shop and block of flats has a plot that reaches to its
    /// neighbours' (one fence between two of them), the big lots and the job sites have theirs. Fences, hedges and walls
    /// follow the slope without gaps and leave openings only for paths and driveways. Inside a plot the grass is mown, outside it
    /// grows wild (<see cref="Mown"/>), the green is the same everywhere.</summary>
    public static partial class Locations
    {
        /// <summary>The plot of a building in one of the streets.</summary>
        public sealed class Garden
        {
            public Quad2 q;       // town space, up to its fences; its front (a to b) lies along the street
            public Box2 r;        // while it grows
            public Lot lot;
            /// <summary>Metres it has grown to the left, to the right and to the back.</summary>
            public readonly float[] grown = new float[3];
            public readonly bool[] done = new bool[3];
            /// <summary>A yard behind a shop or flats: the way in is beside the building (else at the back).</summary>
            public bool gate;
        }

        /// <summary>A big lot in the town: from its fences to the sidewalk, and where along the street it is open.</summary>
        struct Estate
        {
            public Rect r;
            public float y;             // how high it lies
            public bool south;          // it lies south of its street
            public FenceArt.Style style;
            public Vector2[] open;      // x from .. to
            public Vector2 back;        // an opening at the back, too (x from .. to)
        }

        public static readonly List<Garden> Gardens = new List<Garden>();

        static readonly Color32 FWhite = new Color32(0xf6, 0xf2, 0xea, 255), FLeaf = new Color32(0x4a, 0x8a, 0x3a, 255),
            FLeafDark = new Color32(0x3a, 0x7a, 0x3a, 255), FStone = new Color32(0xb4, 0xaa, 0x98, 255),
            FCap = new Color32(0xd0, 0xc7, 0xb6, 255), FIron = new Color32(0x3a, 0x40, 0x4a, 255),
            FTeal = new Color32(0x2f, 0x8f, 0xb0, 255), FOak = new Color32(0xb0, 0x86, 0x58, 255),
            FGrey = new Color32(0x9a, 0x96, 0x90, 255), FBrown = new Color32(0x8a, 0x60, 0x40, 255);

        static Estate[] Estates()
        {
            const float S = StreetZ - RoadNet.Clear - 0.25f, N = StreetZ + RoadNet.Clear + 0.25f;
            var hedge = new FenceArt.Style(FenceArt.Kind.Hedge, 0.95f, FLeafDark, FWhite);
            return new[]
            {
                // our shop: open where the van swings out onto the street
                new Estate { r = MM(-19.5f, -13.2f, 18.8f, S), south = true, open = new[] { new Vector2(-14.4f, 8.1f) },
                    style = new FenceArt.Style(FenceArt.Kind.Picket, 0.95f, FWhite, FTeal) },
                new Estate { r = MM(31f, -13.7f, 61.3f, S), south = true, open = new[] { new Vector2(36.2f, 55.8f) }, style = hedge },
                new Estate { r = MM(128.8f, -18.3f, 162.2f, S), south = true, open = new[] { new Vector2(133.8f, 158.2f) },
                    style = new FenceArt.Style(FenceArt.Kind.Bars, 1.25f, FTeal, new Color32(0xe4, 0xe6, 0xe8, 255)) },
                new Estate { r = MM(-99.6f, N, -72.4f, 45f), open = new[] { new Vector2(-96.2f, -75.8f) },
                    style = new FenceArt.Style(FenceArt.Kind.Boards, 1.3f, FGrey, new Color32(0x5a, 0x5e, 0x66, 255)) },
                new Estate { r = MM(30.9f, N, 65.6f, 61.4f), open = new[] { new Vector2(36.6f, 46.4f), new Vector2(48.9f, 65.6f) },
                    style = hedge },
                new Estate { r = MM(131.7f, N, 160.2f, 48f), open = new[] { new Vector2(131.7f, 160.2f) }, style = hedge },
                new Estate { r = MM(-19f, N, 18.6f, 49.6f), open = new[] { new Vector2(-1.7f, 1.7f) }, back = new Vector2(-1.5f, 1.5f),
                    style = new FenceArt.Style(FenceArt.Kind.Bars, 1.15f, new Color32(0x2a, 0x5a, 0x40, 255), FStone) },
                // the breeding station, open to its jetty at the back
                new Estate { r = StationRect, y = HCoast, south = true, open = new[] { new Vector2(StationDrive - 5.7f, StationDrive
                    + 5.7f) },
                    back = new Vector2(StationRect.xMin + 0.5f, StationRect.xMax - 0.5f),
                    style = new FenceArt.Style(FenceArt.Kind.Picket, 0.95f, FWhite, FTeal) },
            };
        }

        /// <summary>A plot that has grown by d: to the left (0), to the right (1; looking at the street), to the back (2).</summary>
        static Box2 Grow(Box2 r, int side, float d)
        {
            if (side == 2) return new Box2(r.c - r.f * (d * 0.5f), r.f, r.hx, r.hz + d * 0.5f);
            return new Box2(r.c + r.R * (side == 0 ? -d : d) * 0.5f, r.f, r.hx + d * 0.5f, r.hz);
        }

        /// <summary>The strip that is new after growing by d.</summary>
        static Box2 Strip(Box2 r, int side, float d)
        {
            if (side == 2) return new Box2(r.c - r.f * (r.hz + d * 0.5f), r.f, r.hx, d * 0.5f);
            return new Box2(r.c + r.R * (side == 0 ? -1f : 1f) * (r.hx + d * 0.5f), r.f, d * 0.5f, r.hz);
        }

        /// <summary>Hands out the land (called by Plan() when the ground is known): every plot starts as the building with its front
        /// garden and grows to both sides and to the back, a bit at a time and all of them at once, until it meets a neighbour, a street,
        /// a big lot, the hills or the beach. Then neighbours in a row move their fences together.</summary>
        static void PlanGardens(RoadNet net)
        {
            Gardens.Clear();
            var used = new BoxMap();
            SpokenFor(used, new BoxMap());
            var of = new Dictionary<Lot, Garden>();
            foreach (var l in Lots)
            {
                bool h = l.kind == 2;
                var g = new Garden { lot = l, r = Box2.Of(l.at, l.yaw, h ? l.b.min.x : -l.w * 0.5f, h ? l.b.max.x : l.w * 0.5f, -l.d,
                    h ? l.front - 0.25f : -0.5f) };
                Gardens.Add(g);
                of[l] = g;
            }
            bool Open(Garden g, int side, float d)
            {
                var s = Strip(g.r, side, d);
                if (used.Hits(s) || !OffStreet(s, 0.1f) || !OnLand(s, 1f, 11f) || InMountain(s.c.x, s.c.y)) return false;
                foreach (var o in Gardens) if (o != g && o.r.Hits(s)) return false;
                return true;
            }
            const float Step = 0.5f;
            for (float d = 0; d < 20f; d += Step)
                foreach (var g in Gardens)
                {
                    bool core = Core(net.edges[g.lot.edge]);
                    for (int side = 0; side < 3; side++)
                    {
                        if (g.done[side]) continue;
                        if (g.grown[side] + Step > (side == 2 ? core ? 12f : 19f : core ? 4.5f : 6f) + 0.01f) { g.done[side] = true;
                            continue; }
                        // (right up to what is in the way)
                        foreach (float go in new[] { Step, 0.25f, 0.12f, 0.06f, 0.03f })
                        {
                            if (!Open(g, side, go)) { g.done[side] = true; continue; }
                            g.r = Grow(g.r, side, go);
                            g.grown[side] += go;
                            if (go == Step) break;
                        }
                    }
                }
            foreach (var g in Gardens) g.q = g.r;
            foreach (var g in Gardens)
                if (g.lot.next != null && of.TryGetValue(g.lot.next, out var n)) Share(g.lot.side > 0 ? g : n, g.lot.side > 0 ? n : g,
                    used);
            plots.Clear();
            foreach (var g in Gardens) plots.Add(g.q);
            foreach (var e in Estates()) plots.Add(e.r);
            mownPlots = plots.Count;
            foreach (var r in SiteLots()) plots.Add(r);
            var near = new Dictionary<long, List<int>>();
            for (int i = 0; i < plots.Count; i++) Bucket(near, plots[i].Bounds, 2f, i);
            plotNear.Clear();
            foreach (var kv in near) plotNear[kv.Key] = kv.Value.ToArray();
        }

        /// <summary>Two neighbours (l has the other on its right) and the gap between them: one fence down its middle for both.</summary>
        static void Share(Garden l, Garden r, BoxMap used)
        {
            Vector2 a = l.q.b, b = r.q.a;
            if (l.r.f == r.r.f && (b - a).magnitude < 0.08f || (b - a).magnitude > 6.5f) return;
            Vector2 f = (l.r.f + r.r.f).normalized, front = (a + b) * 0.5f;
            bool OffWalk(Vector2 p, Vector2 q)
            {
                for (int i = 0; i <= 12; i++)
                {
                    var m = Vector2.Lerp(p, q, i / 12f);
                    if (StreetGap(m.x, m.y) < 0.06f) return false;
                }
                return true;
            }
            // (where the street bends towards them they keep off it a little further)
            bool found = false;
            for (float off = l.lot.kind != 2 || r.lot.kind != 2 ? 9f : 0.25f; off < 3f && !found; off += 0.3f)
            {
                front = (a + b) * 0.5f;
                for (int i = 0; i < 4; i++) front += f * (StreetGap(front.x, front.y) - off);
                found = OffWalk(l.q.a, front) && OffWalk(front, r.q.b);
            }
            if (!found)
            {
                front = (a + b) * 0.5f;
                if (!OffWalk(l.q.a, front) || !OffWalk(front, r.q.b)) return;
            }
            // through the middle between them where the shorter of the two ends
            float deep = Mathf.Min(l.r.hz, r.r.hz) * 2f;
            Vector2 back = (l.q.b - l.r.f * deep + r.q.a - r.r.f * deep) * 0.5f, dir = (back - front).normalized;
            bool Meet(Vector2 p, Vector2 q, out Vector2 at)
            {
                Vector2 e = q - p;
                float den = dir.x * e.y - dir.y * e.x;
                at = default;
                if (Mathf.Abs(den) < 1e-3f) return false;
                at = front + dir * (((p.x - front.x) * e.y - (p.y - front.y) * e.x) / den);
                return true;
            }
            if (!Meet(l.q.d, l.q.c, out var lc) || !Meet(r.q.c, r.q.d, out var rd)) return;
            if ((lc - l.q.c).magnitude > 9f || (rd - r.q.d).magnitude > 9f) return;
            // not through a house, and not into anything else
            foreach (var g in new[] { l, r })
            {
                var foot = g.lot.foot.Grown(0.3f);
                if (foot.Cut(front, g == l ? lc : rd, out float t0, out float t1) && t1 - t0 > 0.02f) return;
                Vector2 from = g == l ? l.q.c : r.q.d, to = g == l ? lc : rd;
                for (int k = 0; k <= 6; k++)
                    for (int m = 0; m <= 6; m++)
                    {
                        var p = Vector2.Lerp(Vector2.Lerp(from, to, k / 6f), Vector2.Lerp(g == l ? a : b, front, k / 6f), m / 6f);
                        if (used.Contains(p.x, p.y) || StreetGap(p.x, p.y) < 0.02f) return;
                        foreach (var o in Gardens)
                            if (o != l && o != r && (o.r.c - p).sqrMagnitude < 900f && o.q.Contains(p.x, p.y)) return;
                    }
            }
            l.q.b = r.q.a = front;
            l.q.c = lc;
            r.q.d = rd;
        }

        /// <summary>Does a fence (nearly) run here (town space)? No trees there.</summary>
        static bool OnBorder(float x, float z, float m = 0.6f)
        {
            if (plotNear.TryGetValue(NearKey(x, z), out var l)) foreach (int i in l) if (plots[i].Edge(x, z) < m) return true;
            return false;
        }

        /// <summary>Every plot and every big lot (town space), then the job sites (they bring their own lawns).</summary>
        static readonly List<Quad2> plots = new List<Quad2>();
        static int mownPlots;
        static readonly Dictionary<long, int[]> plotNear = new Dictionary<long, int[]>();

        /// <summary>Is the grass cut here (town space)? In every plot and on every big lot.</summary>
        public static bool Mown(float x, float z)
        {
            if (plotNear.TryGetValue(NearKey(x, z), out var l)) foreach (int i in l) if (i < mownPlots
                && plots[i].Contains(x, z)) return true;
            return false;
        }

        // ================================================================== putting fences up
        /// <summary>An opening along a fence (metres from its start, from .. to), with a gate that opens by itself or just two
        /// posts.</summary>
        struct Gap
        {
            public float a, b;
            public bool gate, posts;
            public bool inner;          // from yard to yard: whoever fences this line next leaves it open, too
        }

        /// <summary>A line that is closed already, and how far beside it.</summary>
        struct Line { public Vector2 a, b; public float w; }

        /// <summary>Puts up fences in one space (the town, or a job's lot): one builder for all of them, so that no line is fenced
        /// twice.</summary>
        sealed class Fences
        {
            public readonly Transform root;
            readonly System.Func<float, float, float> ground;
            readonly SortedDictionary<int, (MB wood, MB leaf)> cells = new SortedDictionary<int, (MB, MB)>();
            readonly List<Line> lines = new List<Line>();
            /// <summary>What stands in the way of a fence and closes the line itself: a building, a planted wall, a trunk, a bus
            /// shelter (with its lower and upper end).</summary>
            public readonly List<(Box2 r, float lo, float hi)> walls = new List<(Box2, float, float)>();
            readonly Transform solids;
            /// <summary>The land under and beside the fences (nothing else may stand there).</summary>
            public readonly List<Box2> strips = new List<Box2>();
            /// <summary>The middle of every gate (nothing may stand in its way).</summary>
            public readonly List<Vector2> gates = new List<Vector2>();
            /// <summary>Metres of fence, and how many of its colliders.</summary>
            public float length;
            public int boxes;
            const float Cell = 32f;

            /// <summary>While this is a list, sides are only written down (see <see cref="YardGates"/>).</summary>
            public List<Planned> plan;
            /// <summary>In the town: no fence stands on a sidewalk.</summary>
            public bool offStreet;

            public Fences(Transform root, System.Func<float, float, float> ground)
            {
                this.root = root;
                this.ground = ground;
                solids = new GameObject("FenceSolids").transform;
                solids.SetParent(root, false);
            }

            /// <summary>Something else closes this line (a planted wall, a railing, the fence of a job's lot).</summary>
            public void Closed(Vector2 a, Vector2 b, float w = 0.45f) => lines.Add(new Line { a = a, b = b, w = w });

            (MB wood, MB leaf) At(Vector3 p)
            {
                int key = Mathf.FloorToInt((p.x + 800f) / Cell) * 1000 + Mathf.FloorToInt((p.z + 800f) / Cell);
                if (!cells.TryGetValue(key, out var c)) cells[key] = c = (new MB { keepFlush = true }, new MB { keepFlush = true });
                return c;
            }

            Vector3 G(float x, float z) => new Vector3(x, ground(x, z), z);

            /// <summary>The same along x (at z = c) or along z (at x = c); its openings are places on that axis.</summary>
            public void Side(bool alongX, float c, float a, float b, Vector2 o, FenceArt.Style s, int seed, params Gap[] gaps)
            {
                for (int i = 0; i < gaps.Length; i++) { gaps[i].a -= a; gaps[i].b -= a; }
                Side(alongX ? new Vector2(a, c) : new Vector2(c, a), alongX ? new Vector2(b, c) : new Vector2(c, b), o, s, seed, gaps);
            }

            /// <summary>Closes the line from a to b, except for its openings and what is closed already. `o` = the side it shows.</summary>
            public void Side(Vector2 a, Vector2 b, Vector2 o, FenceArt.Style s, int seed, params Gap[] gaps)
            {
                float len = (b - a).magnitude;
                if (len < 0.3f) return;
                if (plan != null)
                {
                    plan.Add(new Planned { a = a, b = b, o = o, s = s, seed = seed, gaps = new List<Gap>(gaps) });
                    return;
                }
                Vector2 u = (b - a) / len, side = new Vector2(u.y, -u.x);
                var free = new List<Vector2> { new Vector2(0, len) };
                void Cut(float from, float to)
                {
                    for (int i = free.Count - 1; i >= 0; i--)
                    {
                        var v = free[i];
                        if (to <= v.x || from >= v.y) continue;
                        free.RemoveAt(i);
                        if (to < v.y) free.Insert(i, new Vector2(to, v.y));
                        if (from > v.x) free.Insert(i, new Vector2(v.x, from));
                    }
                }
                foreach (var g in gaps) Cut(g.a, g.b);
                foreach (var l in lines)
                {
                    // (one that runs the same way, so close that it is the same)
                    Vector2 d = l.b - l.a;
                    float p = Vector2.Dot(l.a - a, u), q = Vector2.Dot(l.b - a, u);
                    if (Mathf.Max(p, q) <= 0 || Mathf.Min(p, q) >= len || Mathf.Abs(Vector2.Dot(d, side)) > 0.12f * d.magnitude) continue;
                    float at0 = Mathf.Clamp(p, 0, len), at1 = Mathf.Clamp(q, 0, len);
                    float Off(float at) => Mathf.Abs(Vector2.Dot(l.a - a, side) + (at - p) / (q - p) * Vector2.Dot(d, side));
                    if (Off(at0) < l.w && Off(at1) < l.w) Cut(Mathf.Min(at0, at1), Mathf.Max(at0, at1));
                }
                foreach (var (r, lo, hi) in walls)
                {
                    if (!r.Cut(a, b, out float t0, out float t1)) continue;
                    var m = a + u * (t0 + t1) * 0.5f * len;
                    float at = ground(m.x, m.y) + 0.6f;
                    if (at > lo && at < hi) Cut(t0 * len, t1 * len);
                }
                foreach (var part in free)
                {
                    var v = part;
                    if (offStreet)
                    {
                        while (v.x < v.y && StreetGap(a.x + u.x * v.x, a.y + u.y * v.x) < -0.03f) v.x += 0.06f;
                        while (v.x < v.y && StreetGap(a.x + u.x * v.y, a.y + u.y * v.y) < -0.03f) v.y -= 0.06f;
                    }
                    if (v.y - v.x < 0.25f) continue;
                    Vector2 p = a + u * v.x, q = a + u * v.y;
                    lines.Add(new Line { a = p, b = q, w = 0.45f });
                    bool g0 = false, g1 = false;
                    foreach (var g in gaps)
                    {
                        g0 |= (g.posts || g.gate) && Mathf.Abs(g.b - v.x) < 0.01f;
                        g1 |= (g.posts || g.gate) && Mathf.Abs(g.a - v.y) < 0.01f;
                    }
                    Run(p, q, o, s, seed, g0, g1);
                    strips.Add(new Box2((p + q) * 0.5f, u, 0.45f, (v.y - v.x) * 0.5f + 0.45f));
                }
                foreach (var g in gaps)
                {
                    if (!g.gate) continue;
                    // it swings open for whoever comes
                    var m = a + u * (g.a + g.b) * 0.5f;
                    if (g.inner)
                    {
                        // (the neighbour has hung it already)
                        bool hung = false;
                        foreach (var l in lines)
                        {
                            Vector2 d = l.b - l.a;
                            float t = Vector2.Dot(m - l.a, d) / Mathf.Max(1e-4f, d.sqrMagnitude);
                            hung |= t > 0.01f && t < 0.99f && (m - l.a - d * t).sqrMagnitude < l.w * l.w
                                && Mathf.Abs(Vector2.Dot(d.normalized, u)) > 0.99f;
                        }
                        if (hung) continue;
                        lines.Add(new Line { a = a + u * g.a, b = a + u * g.b, w = 0.45f });
                    }
                    // (no tree right behind it)
                    strips.Add(new Box2(m, u, 1.5f, 0.9f));
                    float post = s.kind == FenceArt.Kind.Bars || s.kind == FenceArt.Kind.Wall ? 0.42f : 0.16f;
                    gates.Add(m);
                    AutoDoor.Gate(root, G(m.x, m.y), Quaternion.LookRotation(new Vector3(o.x, 0, o.y)), g.b - g.a - post - 0.02f, s, seed);
                }
            }

            /// <summary>One piece without an opening, from a to b in plan.</summary>
            void Run(Vector2 a, Vector2 b, Vector2 o, FenceArt.Style s, int seed, bool gateA, bool gateB)
            {
                var dir = new Vector3(b.x - a.x, 0, b.y - a.y);
                // it shows its good side to `o`
                if (Vector3.Dot(Vector3.Cross(dir, Vector3.up), new Vector3(o.x, 0, o.y)) < 0)
                {
                    (a, b) = (b, a);
                    (gateA, gateB) = (gateB, gateA);
                    dir = -dir;
                }
                float len = dir.magnitude;
                dir /= len;
                length += len;
                var across = Vector3.Cross(dir, Vector3.up);
                Vector3 P(float u) => G(a.x + dir.x * u, a.y + dir.z * u);
                // a post every few metres, more of them where the ground is uneven
                var posts = new List<Vector3> { P(0) };
                void Bay(float u0, float u1, Vector3 p0, Vector3 p1)
                {
                    float w = 0;
                    for (int k = 1; k < 4; k++)
                        w = Mathf.Max(w, Mathf.Abs(P(Mathf.Lerp(u0, u1, k * 0.25f)).y - Mathf.Lerp(p0.y, p1.y, k * 0.25f)));
                    if (w > 0.08f && u1 - u0 > 0.5f)
                    {
                        float m = (u0 + u1) * 0.5f;
                        var pm = P(m);
                        Bay(u0, m, p0, pm);
                        Bay(m, u1, pm, p1);
                    }
                    else posts.Add(p1);
                }
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / s.Bay));
                for (int i = 0; i < bays; i++) Bay(len * i / bays, len * (i + 1f) / bays, P(len * i / bays), P(len * (i + 1f) / bays));
                var at = posts.ToArray();
                int n = at.Length - 1;
                for (int i = 0; i <= n; i++)
                {
                    var c = At(at[i]);
                    bool gate = i == 0 ? gateA : i == n && gateB;
                    if (i < n)
                    {
                        // along the slope: x runs with the ground, y stays upright
                        float bay = new Vector2(at[i + 1].x - at[i].x, at[i + 1].z - at[i].z).magnitude;
                        var x = dir + Vector3.up * ((at[i + 1].y - at[i].y) / bay);
                        var m = new Matrix4x4(x, new Vector4(0, 1, 0, 0), across, new Vector4(at[i].x, at[i].y, at[i].z, 1));
                        c.wood.Push(m);
                        c.leaf.Push(m);
                        FenceArt.Panel(c.wood, c.leaf, s, bay, seed * 97 + i);
                        c.wood.Pop();
                        c.leaf.Pop();
                    }
                    c.wood.Push(at[i], Quaternion.LookRotation(across));
                    FenceArt.Post(c.wood, s, gate);
                    c.wood.Pop();
                }
                // boxes as long as the ground is straight
                for (int i = 0; i < n;)
                {
                    int j = i + 1;
                    while (j < n)
                    {
                        bool straight = true;
                        for (int k = i + 1; k <= j && straight; k++)
                            straight = Mathf.Abs(at[k].y - Mathf.Lerp(at[i].y, at[j + 1].y,
                                Vector3.Dot(at[k] - at[i], dir) / Vector3.Dot(at[j + 1] - at[i], dir))) < 0.05f;
                        if (!straight) break;
                        j++;
                    }
                    var run = at[j] - at[i];
                    var go = new GameObject("Solid");
                    go.transform.SetParent(solids, false);
                    go.transform.localPosition = (at[i] + at[j]) * 0.5f + Vector3.up * (s.height * 0.5f - 0.1f);
                    // (a short piece over a step in the ground stands upright: tilted, its foot would stick out)
                    bool stub = new Vector2(run.x, run.z).sqrMagnitude < 1f;
                    go.transform.localRotation = Quaternion.LookRotation(stub ? dir : run);
                    go.AddComponent<BoxCollider>().size = stub
                        ? new Vector3(s.Thick, s.height + 0.2f + Mathf.Abs(run.y), new Vector2(run.x, run.z).magnitude)
                        : new Vector3(s.Thick, s.height + 0.2f, run.magnitude);
                    boxes++;
                    i = j;
                }
            }

            /// <summary>Makes things of it all.</summary>
            public void Done()
            {
                foreach (var c in cells.Values)
                {
                    void One(MB mb, Material mat)
                    {
                        if (mb.VertCount == 0) return;
                        var d = EnvArt.Obj("Fence", mb, root, Vector3.zero, 0, false, mat).AddComponent<Detail>();
                        d.size = 1.2f;
                        d.solid = true;
                    }
                    One(c.wood, null);
                    One(c.leaf, HouseArt.HedgeMat);
                }
            }
        }

        // ------------------------------------------------------------------ the town
        static readonly FenceArt.Style[] FrontStyles =
        {
            new FenceArt.Style(FenceArt.Kind.Picket, 0.9f, FWhite, FWhite),
            new FenceArt.Style(FenceArt.Kind.Hedge, 0.8f, FLeaf, FWhite),
            new FenceArt.Style(FenceArt.Kind.Wall, 0.6f, FStone, FCap),
            new FenceArt.Style(FenceArt.Kind.Picket, 0.9f, new Color32(0xa8, 0xcc, 0xd8, 255), FWhite),
            new FenceArt.Style(FenceArt.Kind.Rails, 0.95f, FOak, FBrown),
            new FenceArt.Style(FenceArt.Kind.Hedge, 0.95f, new Color32(0x5a, 0x9a, 0x3e, 255), FOak),
            new FenceArt.Style(FenceArt.Kind.Picket, 0.9f, new Color32(0xc8, 0xd8, 0xa8, 255), FWhite),
        };
        static readonly FenceArt.Style[] SideStyles =
        {
            new FenceArt.Style(FenceArt.Kind.Boards, 1.35f, FOak, FBrown),
            new FenceArt.Style(FenceArt.Kind.Hedge, 1.2f, FLeaf, FWhite),
            new FenceArt.Style(FenceArt.Kind.Boards, 1.35f, FGrey, FGrey),
            new FenceArt.Style(FenceArt.Kind.Hedge, 1.1f, FLeafDark, FWhite),
            new FenceArt.Style(FenceArt.Kind.Boards, 1.3f, FBrown, new Color32(0x6a, 0x48, 0x30, 255)),
        };

        /// <summary>All fences of the town. Runs after the buildings.</summary>
        static System.Collections.IEnumerator TownFences(Transform root)
        {
            var w = new Fences(root, LandH) { plan = new List<Planned>(), offStreet = true };
            foreach (Transform t in townSolids)
            {
                if (!t.TryGetComponent<BoxCollider>(out var bc)) continue;
                var h = bc.size * 0.5f;
                var p = t.localPosition;
                w.walls.Add((Box2.Of(p, t.localEulerAngles.y, -h.x - 0.02f, h.x + 0.02f, -h.z - 0.02f, h.z + 0.02f), p.y - h.y, p.y + h.y));
            }
            foreach (var s in SiteLots())
            {
                Quad2 q = s;
                for (int i = 0; i < 4; i++) w.Closed(q[i], q[i + 1]);
            }
            int seed = 100;
            foreach (var e in Estates())
            {
                seed += 2;
                var r = e.r;
                float zf = e.south ? r.yMax : r.yMin, zb = e.south ? r.yMin : r.yMax;
                var gaps = new List<Gap>();
                foreach (var o in e.open) gaps.Add(new Gap { a = o.x, b = o.y, posts = o.x > r.xMin + 0.1f || o.y < r.xMax - 0.1f });
                w.Side(true, zf, r.xMin, r.xMax, new Vector2(0, e.south ? 1 : -1), e.style, seed, gaps.ToArray());
                w.Side(false, r.xMin, r.yMin, r.yMax, Vector2.left, e.style, seed + 31);
                w.Side(false, r.xMax, r.yMin, r.yMax, Vector2.right, e.style, seed + 32);
                if (e.back.y > e.back.x)
                    w.Side(true, zb, r.xMin, r.xMax, new Vector2(0, e.south ? -1 : 1), e.style, seed + 33,
                        new Gap { a = e.back.x, b = e.back.y, posts = true });
                else w.Side(true, zb, r.xMin, r.xMax, new Vector2(0, e.south ? -1 : 1), e.style, seed + 33);
            }
            yield return null;
            // the streets' houses, shops and flats: first all fronts, then what lies between and behind them
            int n = 0;
            foreach (var g in Gardens)
            {
                if (++n % 12 == 0) yield return null;
                var l = g.lot;
                var turn = Quaternion.Euler(0, l.yaw, 0);
                Vector2 a = g.q.a, b = g.q.b, u = (b - a).normalized;
                float len = (b - a).magnitude;
                Gap Hole(float x, float half, bool gate)
                {
                    var p = l.at + turn * new Vector3(x, 0, 0);
                    float m = Vector2.Dot(new Vector2(p.x, p.z) - a, u);
                    return new Gap { a = m - half, b = m + half, gate = gate, posts = true };
                }
                if (l.kind == 2)
                {
                    var s = FrontStyles[(l.seed & 0xffff) % FrontStyles.Length];
                    var door = Hole(l.doorX, 0.8f, true);
                    if (float.IsNaN(l.carX)) w.Side(a, b, g.r.f, s, l.seed & 0xfff, door);
                    else w.Side(a, b, g.r.f, s, l.seed & 0xfff, door, Hole(l.carX, 1.5f, true));
                }
                else
                {
                    // the gaps beside a building that stands right at the sidewalk; through the wider one goes the way into the yard
                    var h = Hole(0, l.w * 0.5f, false);
                    h.posts = false;
                    float left = h.a, right = len - h.b, m = left > right ? left * 0.5f : len - right * 0.5f;
                    var s = new FenceArt.Style(FenceArt.Kind.Boards, 1.7f, FBrown, new Color32(0x6a, 0x48, 0x30, 255));
                    g.gate = Mathf.Max(left, right) > 1.7f;
                    if (!g.gate) w.Side(a, b, g.r.f, s, l.seed & 0xfff, h);
                    else w.Side(a, b, g.r.f, s, l.seed & 0xfff, h, new Gap { a = m - 0.55f, b = m + 0.55f, gate = true });
                }
            }
            foreach (var g in Gardens)
            {
                if (++n % 12 == 0) yield return null;
                var l = g.lot;
                var s = SideStyles[(l.seed >> 4 & 0xffff) % SideStyles.Length];
                for (int side = 1; side < 4; side++)
                {
                    // right, back, left
                    Vector2 a = g.q[side], b = g.q[side + 1], u = (b - a).normalized, d = new Vector2(-u.y, u.x);
                    float len = (b - a).magnitude;
                    // out into the open at the back, where the ground is most even (nobody gets shut in: neither here nor behind it)
                    float gate = 0, best = 99f;
                    if (side == 2) for (float v = 2f; v < len - 1.9f; v += 0.8f)
                    {
                        Vector2 at = a + u * v, o = at + d * 1.2f, p = at + u * 0.6f, q = at - u * 0.6f;
                        float dh = Mathf.Abs(LandH(p.x, p.y) - LandH(q.x, q.y))
                            + 0.5f * Mathf.Abs(LandH(o.x, o.y) - LandH(at.x, at.y)) + 0.02f * Mathf.Abs(v - len * 0.35f);
                        if (Mown(o.x, o.y) && (l.kind == 2 || g.gate)) dh += 50f;
                        foreach (var r in SiteLots()) if (r.Contains(o)) dh += 50f;
                        foreach (var (r, _, _) in w.walls) if (r.Dist(at.x, at.y) < 0.8f) dh += 50f;
                        if (dh >= best) continue;
                        best = dh;
                        gate = v;
                    }
                    if (best < 20f) w.Side(a, b, d, s, (l.seed & 0xfff) + 3, new Gap { a = gate - 0.6f, b = gate + 0.6f, gate = true });
                    else w.Side(a, b, d, s, (l.seed & 0xfff) + side);
                }
            }
            yield return null;
            // every yard gets a way in
            var plan = w.plan;
            var shut = new List<Box2>();
            foreach (var (r, lo, hi) in w.walls)
            {
                float at = LandH(r.c.x, r.c.y) + 0.6f;
                if (at > lo && at < hi) shut.Add(r);
            }
            var yards = new YardGates(plan, shut, SiteLots());
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var work = System.Threading.Tasks.Task.Run(yards.Run);
            while (!work.IsCompleted) yield return null;
            if (work.IsFaulted) Debug.LogException(work.Exception);
            Debug.Log("[TF] yards: " + yards.opened + " closed ones got a gate, " + yards.left + " left, " + clock.ElapsedMilliseconds
                + " ms: " + string.Join(", ", yards.log));
            w.plan = null;
            foreach (var s in plan)
            {
                if (++n % 40 == 0) yield return null;
                w.Side(s.a, s.b, s.o, s.s, s.seed, s.gaps.ToArray());
            }
            yield return null;
            w.Done();
            foreach (var b in w.strips) taken.Add(b);
            foreach (var g in Gardens) GardenThings(g, w.gates);
            Debug.Log("[TF] fences: " + w.length.ToString("F0") + " m, " + w.boxes + " boxes, " + Gardens.Count + " gardens");
        }

        // ------------------------------------------------------------------ a job's lot
        /// <summary>What a job's lot is closed off with: along the street, and on the other sides.</summary>
        static void SiteStyles(int loc, out FenceArt.Style front, out FenceArt.Style side)
        {
            FenceArt.Style F(FenceArt.Kind k, float h, Color32 a, Color32 b) => new FenceArt.Style(k, h, a, b);
            switch (loc)
            {
                case 2: // the dorm
                    front = F(FenceArt.Kind.Wall, 0.6f, new Color32(0xb0, 0x6a, 0x50, 255), FCap);
                    side = F(FenceArt.Kind.Boards, 1.4f, FGrey, FGrey);
                    break;
                case 3: // the dentist
                    front = side = F(FenceArt.Kind.Hedge, 0.9f, FLeafDark, FWhite);
                    break;
                case 12: // the pond garden (its own fence goes on in this one)
                    front = F(FenceArt.Kind.Picket, 0.95f, new Color32(0xd8, 0xc8, 0xa8, 255), new Color32(0xd8, 0xc8, 0xa8, 255));
                    side = F(FenceArt.Kind.Hedge, 1.15f, FLeaf, FWhite);
                    break;
                case 5: // Sushi Zen
                case 13: // the koi garden
                    front = side = F(FenceArt.Kind.Bamboo, 1.25f, new Color32(0xc8, 0xb8, 0x78, 255), new Color32(0x8a, 0x74, 0x40, 255));
                    break;
                case 6: // the villa and the manor: iron between stone pillars
                case 16:
                    front = F(FenceArt.Kind.Bars, 1.35f, FIron, new Color32(0xd8, 0xce, 0xba, 255));
                    side = F(FenceArt.Kind.Hedge, 1.3f, FLeafDark, FWhite);
                    break;
                case 7: // the lab
                    front = side = F(FenceArt.Kind.Bars, 1.6f, FIron, new Color32(0x7a, 0x80, 0x88, 255));
                    break;
                case 8: // the farm
                    front = side = F(FenceArt.Kind.Rails, 1.2f, FBrown, FBrown);
                    break;
                case 9: // the oceanarium
                    front = side = F(FenceArt.Kind.Bars, 1.2f, FTeal, new Color32(0xe4, 0xe6, 0xe8, 255));
                    break;
                case 10: // the lighthouse
                    front = side = F(FenceArt.Kind.Rails, 1.0f, new Color32(0xb8, 0xb0, 0xa4, 255), FGrey);
                    break;
                case 11: // Splashtopia
                    front = side = F(FenceArt.Kind.Picket, 1.0f, new Color32(0x6a, 0xc4, 0xe8, 255), FWhite);
                    break;
                default:
                    front = F(FenceArt.Kind.Picket, 0.9f, FWhite, FWhite);
                    side = F(FenceArt.Kind.Hedge, 1.15f, FLeaf, FWhite);
                    break;
            }
        }

        /// <summary>Closes a job's lot on all four sides (site-local, level ground), open for the driveway and the path to the door.
        /// `shut`: from .. to along the street the place has a fence of its own (with a way in).</summary>
        static void SiteFence(Transform root, int loc, float doorX, Vector2 shut = default)
        {
            var l = SiteLotLocal(loc);
            const float In = 0.22f;
            float x0 = l.xMin + In, x1 = l.xMax - In, z0 = l.yMin + In, z1 = l.yMax - In - 0.03f;
            SiteStyles(loc, out var front, out var side);
            SiteDrive(loc, out float dx, out float half);
            var w = new Fences(root, (x, z) => 0f);
            var drive = new Gap { a = dx - half - 0.25f, b = dx + half + 0.25f, posts = true };
            var path = new Gap { a = doorX - 1.05f, b = doorX + 1.05f, gate = true };
            if (shut.y > shut.x) w.Side(true, z1, x0, x1, Vector2.up, front, loc * 2, drive, new Gap { a = shut.x, b = shut.y });
            else if (path.b < drive.a || path.a > drive.b) w.Side(true, z1, x0, x1, Vector2.up, front, loc * 2, drive, path);
            else
            {
                // (side by side: one way in for both)
                drive.a = Mathf.Min(drive.a, path.a);
                drive.b = Mathf.Max(drive.b, path.b);
                w.Side(true, z1, x0, x1, Vector2.up, front, loc * 2, drive);
            }
            w.Side(false, x0, z0, z1, Vector2.left, side, loc + 40);
            w.Side(false, x1, z0, z1, Vector2.right, side, loc + 60);
            // (a house that reaches back to the edge of its lot closes it)
            w.Side(true, z0, x0, x1, Vector2.down, side, loc + 80, new Gap { a = shut.x, b = shut.y });
            w.Done();
        }

        // ------------------------------------------------------------------ for tests
        public struct Property
        {
            public string name;
            public Quad2 r;
            /// <summary>Metres that are meant to be open, and how far beside the line something may stand that closes it.</summary>
            public float open, reach;
        }

        /// <summary>Every property in the town, town space (the zoo and the Sea Life park have walls of their own).</summary>
        public static List<Property> AllPlots()
        {
            var all = new List<Property>();
            foreach (var g in Gardens)
                all.Add(new Property
                {
                    name = (g.lot.kind == 2 ? "house" : g.lot.kind == 1 ? "flats" : "shop") + " at " + g.lot.at.ToString("F0"),
                    r = g.q,
                    open = (g.lot.kind != 2 ? 1.1f : float.IsNaN(g.lot.carX) ? 1.6f : 4.6f) + 2.4f,
                    reach = 1.5f
                });
            int k = 0;
            foreach (var e in Estates())
            {
                float o = e.back.y - e.back.x;
                foreach (var v in e.open) o += v.y - v.x;
                all.Add(new Property { name = "estate " + k++, r = e.r, open = o, reach = 0.8f });
            }
            if (!TownJobs) return all;
            foreach (int loc in SiteLocs())
            {
                if (loc == 17 || loc == 18) continue;
                var l = SiteLotTown(loc);
                all.Add(new Property { name = Def(loc).name, r = MM(l.xMin + 0.22f, l.yMin + 0.22f, l.xMax - 0.22f, l.yMax - 0.22f),
                    open = IsYardJob(loc) ? 3.9f + 2.6f : 6.9f, reach = 0.6f });
            }
            return all;
        }

        /// <summary>In the grounds of the zoo or the Sea Life park (pens and tanks: nobody is meant to get in there).</summary>
        public static bool InPark(float x, float z)
            => TownJobs && (SiteLotTown(17).Contains(new Vector2(x, z)) || SiteLotTown(18).Contains(new Vector2(x, z)));

        /// <summary>Inside the town limits.</summary>
        public static bool InLimits(float x, float z)
        {
            Plan();
            return hullD.At(x, z) < 6f && ShoreDist(x, z) > -2f;
        }

        public static Color LawnTint() => LGrass * avgTex;

        /// <summary>Is this the beach (or its edge, where sand lies in the grass)?</summary>
        public static bool Sandy(float x, float z) => ShoreDist(x, z) < 12f;

        public static Color GroundTint(float x, float z, out bool rock)
        {
            float h = LandH(x, z), sx = (LandH(x + 0.6f, z) - LandH(x - 0.6f, z)) / 1.2f,
                sz = (LandH(x, z + 0.6f) - LandH(x, z - 0.6f)) / 1.2f;
            var c = LandColor(x, z, h - BaseAt(x, z), Mathf.Sqrt(sx * sx + sz * sz), out float rs);
            rock = rs > 0.03f;
            return c;
        }

        public static bool SiteFrontNorth(int loc) => Site(loc, out var d) && d.yaw == 0;
        public static float SiteStreet(int loc) => SiteRoadZ(loc);

        // ------------------------------------------------------------------ what stands in the back gardens
        /// <summary>Something to look at over the fence: a shed, vegetables, washing on the line, a paddling pool, a trampoline.</summary>
        static void GardenThings(Garden g, List<Vector2> gates)
        {
            var l = g.lot;
            if (g.grown[2] < 4.5f) return;
            var r = new System.Random(l.seed ^ 0x2e6d);
            float Rf() => (float)r.NextDouble();
            var q = Quaternion.Euler(0, l.yaw, 0);
            // the free strip behind the house, in the frame of the house
            float a = l.yaw * Mathf.Deg2Rad;
            var fr = new Box2(new Vector2(l.at.x, l.at.z), new Vector2(Mathf.Sin(a), Mathf.Cos(a)), 0, 0);
            Vector2 c0 = fr.In(g.q.a.x, g.q.a.y), c1 = fr.In(g.q.b.x, g.q.b.y), c2 = fr.In(g.q.c.x, g.q.c.y), c3 = fr.In(g.q.d.x, g.q.d.y);
            float x0 = Mathf.Max(c0.x, c3.x) + 1.7f, x1 = Mathf.Min(c1.x, c2.x) - 1.7f, z0 = Mathf.Max(c2.y, c3.y) + 1.5f,
                z1 = (l.kind == 2 ? l.b.min.z : -l.d) - 1.6f;
            int n = 1 + r.Next(2) + (g.grown[2] > 11f ? 1 : 0), kind = r.Next(5);
            for (int i = 0; i < n; i++, kind = (kind + 1 + r.Next(4)) % 5)
            {
                float x = Mathf.Lerp(x0, x1, n == 1 ? Rf() : (i + 0.15f + 0.7f * Rf()) / n), z = Mathf.Lerp(z0, z1, Rf() * 0.8f);
                var mb = new MB();
                Vector3 box = TownArt.GardenThing(mb, kind, r);
                // (big things a little further from the fences)
                float big = Mathf.Max(0f, new Vector2(box.x, box.z).magnitude * 0.5f - 1.2f);
                if (x1 - x0 < 2f * big || z1 - z0 < big) continue;
                x = Mathf.Clamp(x, x0 + big, x1 - big);
                z = Mathf.Max(z, z0 + big);
                var p = G3(l.at + q * new Vector3(x, 0, z));
                if (LandSlope(p.x, p.z) > 0.22f) continue;
                float yaw = l.yaw + (kind == 0 ? 0 : (Rf() - 0.5f) * 30f);
                var room = Box2.Of(p, yaw, -box.x * 0.5f, box.x * 0.5f, -box.z * 0.5f, box.z * 0.5f);
                if (gates.Exists(m => room.Dist(m.x, m.y) < 1.3f)) continue;
                Put(mb, p + Vector3.down * 0.03f, Lay(p.x, p.z, yaw, box.z * 0.5f + 0.2f, box.x * 0.5f + 0.2f));
                if (box.y > 0.1f) Solid(p + Vector3.up * box.y * 0.5f, box, yaw);
                taken.Add(Box2.Of(p, yaw, -box.x * 0.6f - 0.4f, box.x * 0.6f + 0.4f, -box.z * 0.6f - 0.4f, box.z * 0.6f + 0.4f));
            }
        }
    }
}

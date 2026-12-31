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
            public Rect r;        // town space, up to its fences
            public Vector2 f;     // the way to the street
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
            public bool south;          // it lies south of its street
            public FenceArt.Style style;
            public Vector2[] open;      // x from .. to
            public Vector2 back;        // an opening at the back, too (x from .. to)
        }

        public static readonly List<Garden> Gardens = new List<Garden>();
        const float SideMost = 4.5f, BackMost = 9f;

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
                new Estate { r = MM(131.7f, N, 160.2f, 46.8f), open = new[] { new Vector2(131.7f, 160.2f) }, style = hedge },
                // Guppy Park, with the stairway at its back
                new Estate { r = MM(-19f, N, 18.6f, 49.6f), open = new[] { new Vector2(-1.7f, 1.7f) }, back = new Vector2(-1.5f, 1.5f),
                    style = new FenceArt.Style(FenceArt.Kind.Bars, 1.15f, new Color32(0x2a, 0x5a, 0x40, 255), FStone) },
            };
        }

        static Rect Grow(Rect r, Vector2 dir, float d)
        {
            if (dir.x > 0.5f) r.xMax += d;
            else if (dir.x < -0.5f) r.xMin -= d;
            else if (dir.y > 0.5f) r.yMax += d;
            else r.yMin -= d;
            return r;
        }

        /// <summary>The strip that is new after growing by d.</summary>
        static Rect Strip(Rect r, Vector2 dir, float d)
        {
            const float E = 0.02f;
            if (dir.x > 0.5f) return MM(r.xMax + E, r.yMin + E, r.xMax + d, r.yMax - E);
            if (dir.x < -0.5f) return MM(r.xMin - d, r.yMin + E, r.xMin - E, r.yMax - E);
            if (dir.y > 0.5f) return MM(r.xMin + E, r.yMax + E, r.xMax - E, r.yMax + d);
            return MM(r.xMin + E, r.yMin - d, r.xMax - E, r.yMin - E);
        }

        static Vector2 Turn(Garden g, int side) => side == 2 ? -g.f : side == 0 ? new Vector2(-g.f.y, g.f.x) : new Vector2(g.f.y, -g.f.x);

        /// <summary>Hands out the land (called by Plan() when the ground is known): every plot starts as the building with its front
        /// garden and grows to both sides and to the back, a bit at a time and all of them at once, until it meets a neighbour, a street,
        /// a big lot or a slope.</summary>
        static void PlanGardens(RoadNet net)
        {
            Gardens.Clear();
            var used = new List<Rect>();
            int lots = SpokenFor(net, used, new List<Rect>());
            // (the job sites reach exactly as far as their own fences)
            var sites = SiteLots();
            for (int i = 0; i < lots; i++)
                foreach (var s in sites)
                    if (used[i].Contains(s.center) && Mathf.Abs(used[i].width - s.width) < 1.1f
                        && Mathf.Abs(used[i].height - s.height) < 1.1f)
                        used[i] = s;
            // (a hedge is half a metre thick: it stays off the sidewalk)
            for (int i = lots; i < used.Count; i++)
                used[i] = MM(used[i].xMin - 0.1f, used[i].yMin - 0.1f, used[i].xMax + 0.1f, used[i].yMax + 0.1f);
            int roads = used.Count;
            foreach (var e in Estates()) used.Add(e.r);
            // the town ends here
            used.Add(MM(HillX0 - 99f, -999f, HillX0 + 2.5f, 999f));
            used.Add(MM(HillX1 - 2.5f, SouthZ1, HillX1 + 99f, 999f));
            foreach (var l in Lots)
            {
                var f = Quaternion.Euler(0, l.yaw, 0) * Vector3.forward;
                bool h = l.kind == 2;
                Gardens.Add(new Garden { lot = l, f = new Vector2(Mathf.Round(f.x), Mathf.Round(f.z)),
                    r = RectOf(l.at, l.yaw, h ? l.b.min.x : -l.w * 0.5f, h ? l.b.max.x : l.w * 0.5f, h ? l.b.min.z : -l.d,
                        h ? l.front - 0.25f : -0.5f) });
            }
            const float Step = 0.5f;
            for (float d = 0; d < BackMost; d += Step)
                foreach (var g in Gardens)
                    for (int side = 0; side < 3; side++)
                    {
                        if (g.done[side]) continue;
                        if (g.grown[side] + Step > (side == 2 ? BackMost : SideMost) + 0.01f) { g.done[side] = true; continue; }
                        var dir = Turn(g, side);
                        float go = Step;
                        var strip = Strip(g.r, dir, Step);
                        void Stop(Rect o)
                        {
                            if (!o.Overlaps(strip)) return;
                            // right up to it
                            go = Mathf.Min(go, Mathf.Max(0, Away(g.r, dir, o)));
                            g.done[side] = true;
                        }
                        foreach (var o in used) Stop(o);
                        foreach (var o in Gardens) if (o != g) Stop(o.r);
                        // not over the edge of the terrace into the slope
                        var n = Grow(g.r, dir, go);
                        for (int k = 0; k <= 2 && go > 0; k++)
                        {
                            float u = k * 0.5f, x = Mathf.Abs(dir.x) > 0.5f ? (dir.x > 0 ? n.xMax : n.xMin) : Mathf.Lerp(n.xMin, n.xMax, u),
                                z = Mathf.Abs(dir.y) > 0.5f ? (dir.y > 0 ? n.yMax : n.yMin) : Mathf.Lerp(n.yMin, n.yMax, u);
                            if (Mathf.Abs(LandH(x, z) - g.lot.at.y) < (side == 2 ? 1.9f : 2.1f)) continue;
                            go = 0;
                            g.done[side] = true;
                        }
                        g.r = Grow(g.r, dir, go);
                        g.grown[side] += go;
                    }
            // no strip of wilderness between two fences that nobody can walk through: they move together and become one
            foreach (var g in Gardens)
                for (int side = 0; side < 3; side++)
                {
                    const float Narrow = 1.8f;
                    var dir = Turn(g, side);
                    var strip = Strip(g.r, dir, Narrow);
                    float gap = Narrow, half = 1f;
                    void Near(Rect o, bool garden, bool street)
                    {
                        if (!o.Overlaps(strip)) return;
                        float to = Away(g.r, dir, o);
                        if (to >= gap) return;
                        gap = Mathf.Max(0, to);
                        half = street ? 0f : garden ? 0.5f : 1f;
                    }
                    for (int i = 0; i < used.Count; i++) Near(used[i], false, i >= lots && i < roads);
                    foreach (var o in Gardens) if (o != g) Near(o.r, true, false);
                    if (gap >= Narrow || gap < 0.01f || half == 0f) continue;
                    // (the neighbour comes the other half of the way if this is the side they face each other with; else it is all ours)
                    if (half == 0.5f)
                        foreach (var o in Gardens)
                        {
                            if (o == g || !o.r.Overlaps(strip) || Mathf.Abs(Away(g.r, dir, o.r) - gap) > 0.01f) continue;
                            int back = Turn(o, 0) == -dir ? 0 : Turn(o, 1) == -dir ? 1 : Turn(o, 2) == -dir ? 2 : -1;
                            var s2 = back < 0 ? default : Strip(o.r, -dir, gap);
                            bool free = back >= 0;
                            foreach (var u in used) free &= !u.Overlaps(s2);
                            foreach (var u in Gardens) free &= u == o || u == g || !u.r.Overlaps(s2);
                            if (free) o.r = Grow(o.r, -dir, gap * 0.5f);
                            else half = 1f;
                            break;
                        }
                    g.r = Grow(g.r, dir, gap * half);
                }
            plots.Clear();
            foreach (var g in Gardens) plots.Add(g.r);
            foreach (var e in Estates()) plots.Add(e.r);
        }

        /// <summary>How far it is from a plot's side to another rectangle.</summary>
        static float Away(Rect r, Vector2 dir, Rect o) => dir.x > 0.5f ? o.xMin - r.xMax : dir.x < -0.5f ? r.xMin - o.xMax
            : dir.y > 0.5f ? o.yMin - r.yMax : r.yMin - o.yMax;

        /// <summary>Does a fence (nearly) run here (town space)? No trees there.</summary>
        static bool OnBorder(float x, float z, float m = 0.6f)
        {
            bool On(Rect r) => x > r.xMin - m && x < r.xMax + m && z > r.yMin - m && z < r.yMax + m
                && !(x > r.xMin + m && x < r.xMax - m && z > r.yMin + m && z < r.yMax - m);
            foreach (var r in plots) if (On(r)) return true;
            foreach (var r in SiteLots()) if (On(r)) return true;
            return false;
        }

        /// <summary>Every plot and every big lot (town space; the job sites bring their own lawns).</summary>
        static readonly List<Rect> plots = new List<Rect>();

        /// <summary>Is the grass cut here (town space)? In every plot and on every big lot.</summary>
        public static bool Mown(float x, float z)
        {
            var p = new Vector2(x, z);
            foreach (var r in plots) if (r.Contains(p)) return true;
            return false;
        }

        // ================================================================== putting fences up
        /// <summary>An opening along a fence (a coordinate along it, from .. to), with a gate that opens by itself or just two posts.</summary>
        struct Gap
        {
            public float a, b;
            public bool gate, posts;
        }

        /// <summary>A line that is closed already: along x (at z = c) or along z (at x = c), from a to b, and what lies up to `w`
        /// beside it.</summary>
        struct Line
        {
            public bool alongX;
            public float c, a, b, w;
        }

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
            public readonly List<(Rect r, float lo, float hi)> walls = new List<(Rect, float, float)>();
            readonly Transform solids;
            /// <summary>The land under and beside the fences (nothing else may stand there).</summary>
            public readonly List<Rect> strips = new List<Rect>();
            /// <summary>Metres of fence, and how many of its colliders.</summary>
            public float length;
            public int boxes;
            const float Cell = 32f;

            public Fences(Transform root, System.Func<float, float, float> ground)
            {
                this.root = root;
                this.ground = ground;
                solids = new GameObject("FenceSolids").transform;
                solids.SetParent(root, false);
            }

            /// <summary>Something else closes this line (a planted wall, a railing, the fence of a job's lot).</summary>
            public void Closed(bool alongX, float c, float a, float b, float w = 0.45f)
                => lines.Add(new Line { alongX = alongX, c = c, a = Mathf.Min(a, b), b = Mathf.Max(a, b), w = w });

            (MB wood, MB leaf) At(Vector3 p)
            {
                int key = Mathf.FloorToInt((p.x + 480f) / Cell) * 1000 + Mathf.FloorToInt((p.z + 480f) / Cell);
                if (!cells.TryGetValue(key, out var c)) cells[key] = c = (new MB { keepFlush = true }, new MB { keepFlush = true });
                return c;
            }

            Vector3 G(float x, float z) => new Vector3(x, ground(x, z), z);

            /// <summary>Closes a line, except for its openings and what is closed already. `o` = the side it shows.</summary>
            public void Side(bool alongX, float c, float a, float b, Vector2 o, FenceArt.Style s, int seed, params Gap[] gaps)
            {
                var free = new List<Vector2> { new Vector2(Mathf.Min(a, b), Mathf.Max(a, b)) };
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
                foreach (var l in lines) if (l.alongX == alongX && Mathf.Abs(l.c - c) < l.w) Cut(l.a, l.b);
                foreach (var (r, lo, hi) in walls)
                {
                    if (alongX ? c < r.yMin || c > r.yMax || r.xMax < a || r.xMin > b : c < r.xMin || c > r.xMax || r.yMax < a || r.yMin > b)
                        continue;
                    float at = (alongX ? ground(r.center.x, c) : ground(c, r.center.y)) + 0.6f;
                    if (at > lo && at < hi) Cut(alongX ? r.xMin : r.yMin, alongX ? r.xMax : r.yMax);
                }
                foreach (var v in free)
                {
                    if (v.y - v.x < 0.25f) continue;
                    lines.Add(new Line { alongX = alongX, c = c, a = v.x, b = v.y, w = 0.45f });
                    bool g0 = false, g1 = false;
                    foreach (var g in gaps)
                    {
                        g0 |= (g.posts || g.gate) && Mathf.Abs(g.b - v.x) < 0.01f;
                        g1 |= (g.posts || g.gate) && Mathf.Abs(g.a - v.y) < 0.01f;
                    }
                    Run(alongX ? new Vector2(v.x, c) : new Vector2(c, v.x), alongX ? new Vector2(v.y, c) : new Vector2(c, v.y), o, s, seed,
                        g0, g1);
                    const float M = 0.45f;
                    strips.Add(alongX ? MM(v.x - M, c - M, v.y + M, c + M) : MM(c - M, v.x - M, c + M, v.y + M));
                }
                foreach (var g in gaps) if (g.gate) Gate(alongX, c, g, o, s, seed);
            }

            /// <summary>A gate in the opening (it swings open for whoever comes).</summary>
            void Gate(bool alongX, float c, Gap g, Vector2 o, FenceArt.Style s, int seed)
            {
                float m = (g.a + g.b) * 0.5f, post = s.kind == FenceArt.Kind.Bars || s.kind == FenceArt.Kind.Wall ? 0.42f : 0.16f;
                var p = alongX ? G(m, c) : G(c, m);
                AutoDoor.Gate(root, p, Quaternion.LookRotation(new Vector3(o.x, 0, o.y)), g.b - g.a - post - 0.02f, s, seed);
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
                    go.transform.localRotation = Quaternion.LookRotation(run);
                    go.AddComponent<BoxCollider>().size = new Vector3(s.Thick, s.height + 0.2f, run.magnitude);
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

        /// <summary>The railings along the streets (StreetEdges): they close a front, too.</summary>
        static readonly List<Line> railLines = new List<Line>();

        /// <summary>All fences of the town. Runs after the buildings, the planted walls between the terraces and the railings along the
        /// streets.</summary>
        static System.Collections.IEnumerator TownFences(Transform root)
        {
            var w = new Fences(root, LandH);
            foreach (var l in railLines) w.Closed(l.alongX, l.c, l.a, l.b);
            foreach (Transform t in townSolids)
            {
                if (!t.TryGetComponent<BoxCollider>(out var bc)) continue;
                var size = bc.size * 0.5f;
                var p = t.localPosition;
                float yaw = t.localEulerAngles.y * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(yaw)), k = Mathf.Abs(Mathf.Cos(yaw)),
                    hx = size.x * k + size.z * s + 0.02f, hz = size.x * s + size.z * k + 0.02f;
                w.walls.Add((MM(p.x - hx, p.z - hz, p.x + hx, p.z + hz), p.y - size.y, p.y + size.y));
            }
            foreach (var s in SiteLots())
            {
                w.Closed(true, s.yMin, s.xMin, s.xMax);
                w.Closed(true, s.yMax, s.xMin, s.xMax);
                w.Closed(false, s.xMin, s.yMin, s.yMax);
                w.Closed(false, s.xMax, s.yMin, s.yMax);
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
                var q = Quaternion.Euler(0, l.yaw, 0);
                bool ax = Mathf.Abs(g.f.y) > 0.5f; // its front runs along x
                float c = ax ? (g.f.y > 0 ? g.r.yMax : g.r.yMin) : g.f.x > 0 ? g.r.xMax : g.r.xMin;
                float a = ax ? g.r.xMin : g.r.yMin, b = ax ? g.r.xMax : g.r.yMax;
                Gap Hole(float x, float half, bool gate)
                {
                    var p = l.at + q * new Vector3(x, 0, 0);
                    float m = ax ? p.x : p.z;
                    return new Gap { a = m - half, b = m + half, gate = gate, posts = true };
                }
                if (l.kind == 2)
                {
                    var s = FrontStyles[(l.seed & 0xffff) % FrontStyles.Length];
                    var door = Hole(l.doorX, 0.8f, true);
                    if (float.IsNaN(l.carX)) w.Side(ax, c, a, b, g.f, s, l.seed & 0xfff, door);
                    else w.Side(ax, c, a, b, g.f, s, l.seed & 0xfff, door, Hole(l.carX, 1.5f, true));
                }
                else
                {
                    // the gaps beside a building that stands right at the sidewalk; through the wider one goes the way into the yard
                    var h = Hole(0, l.w * 0.5f, false);
                    h.posts = false;
                    float left = h.a - a, right = b - h.b, m = left > right ? a + left * 0.5f : b - right * 0.5f;
                    var s = new FenceArt.Style(FenceArt.Kind.Boards, 1.7f, FBrown, new Color32(0x6a, 0x48, 0x30, 255));
                    g.gate = Mathf.Max(left, right) > 1.7f;
                    if (!g.gate) w.Side(ax, c, a, b, g.f, s, l.seed & 0xfff, h);
                    else w.Side(ax, c, a, b, g.f, s, l.seed & 0xfff, h, new Gap { a = m - 0.55f, b = m + 0.55f, gate = true });
                }
            }
            foreach (var g in Gardens)
            {
                if (++n % 12 == 0) yield return null;
                var l = g.lot;
                var s = SideStyles[(l.seed >> 4 & 0xffff) % SideStyles.Length];
                for (int side = 0; side < 3; side++)
                {
                    var d = Turn(g, side);
                    bool along = Mathf.Abs(d.y) > 0.5f;
                    float a = along ? g.r.xMin : g.r.yMin, b = along ? g.r.xMax : g.r.yMax,
                        c = along ? (d.y > 0 ? g.r.yMax : g.r.yMin) : d.x > 0 ? g.r.xMax : g.r.xMin;
                    // out into the open at the back, where the ground is most even (nobody gets shut in: neither here nor behind it)
                    float gate = 0, best = 99f;
                    if (side == 2) for (float u = a + 2f; u < b - 1.9f; u += 0.8f)
                    {
                        Vector2 at = along ? new Vector2(u, c) : new Vector2(c, u), e = along ? Vector2.right : Vector2.up,
                            o = at + d * 1.2f;
                        float dh = Mathf.Abs(LandH(at.x + e.x * 0.6f, at.y + e.y * 0.6f) - LandH(at.x - e.x * 0.6f, at.y - e.y * 0.6f))
                            + 0.5f * Mathf.Abs(LandH(o.x, o.y) - LandH(at.x, at.y)) + 0.02f * Mathf.Abs(u - Mathf.Lerp(a, b, 0.35f));
                        if (Mown(o.x, o.y) && (l.kind == 2 || g.gate)) dh += 50f;
                        foreach (var r in SiteLots()) if (r.Contains(o)) dh += 50f;
                        foreach (var (r, _, _) in w.walls)
                            if (at.x > r.xMin - 0.8f && at.x < r.xMax + 0.8f && at.y > r.yMin - 0.8f && at.y < r.yMax + 0.8f) dh += 50f;
                        if (dh >= best) continue;
                        best = dh;
                        gate = u;
                    }
                    if (best < 20f)
                        w.Side(along, c, a, b, d, s, (l.seed & 0xfff) + 3, new Gap { a = gate - 0.6f, b = gate + 0.6f, gate = true });
                    else w.Side(along, c, a, b, d, s, (l.seed & 0xfff) + side + 1);
                }
            }
            yield return null;
            w.Done();
            taken.AddRange(w.strips);
            foreach (var g in Gardens) GardenThings(g);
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
            public Rect r;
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
                    r = g.r,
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
        public static bool InLimits(float x, float z) => x > HillX0 + 1f && x < EastX(z) - 1f && z < HillZ1;

        public static Color LawnTint() => LGrass * avgTex;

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
        static void GardenThings(Garden g)
        {
            var l = g.lot;
            if (g.grown[2] < 4.5f) return;
            var r = new System.Random(l.seed ^ 0x2e6d);
            float Rf() => (float)r.NextDouble();
            var q = Quaternion.Euler(0, l.yaw, 0);
            // the free strip behind the house, in the frame of the house
            var inv = Quaternion.Inverse(q);
            Vector3 c0 = inv * (new Vector3(g.r.xMin, 0, g.r.yMin) - new Vector3(l.at.x, 0, l.at.z)),
                c1 = inv * (new Vector3(g.r.xMax, 0, g.r.yMax) - new Vector3(l.at.x, 0, l.at.z));
            float x0 = Mathf.Min(c0.x, c1.x) + 1.7f, x1 = Mathf.Max(c0.x, c1.x) - 1.7f, z0 = Mathf.Min(c0.z, c1.z) + 1.5f,
                z1 = (l.kind == 2 ? l.b.min.z : -l.d) - 1.6f;
            int n = 1 + r.Next(2), kind = r.Next(5);
            for (int i = 0; i < n; i++, kind = (kind + 1 + r.Next(4)) % 5)
            {
                float x = Mathf.Lerp(x0, x1, n == 1 ? Rf() : (i + 0.15f + 0.7f * Rf()) / n), z = Mathf.Lerp(z0, z1, Rf() * 0.8f);
                var p = G3(l.at + q * new Vector3(x, 0, z));
                if (LandSlope(p.x, p.z) > 0.22f) continue;
                var mb = new MB();
                Vector3 box = TownArt.GardenThing(mb, kind, r);
                float yaw = l.yaw + (kind == 0 ? 0 : (Rf() - 0.5f) * 30f);
                Put(mb, p + Vector3.down * 0.03f, Lay(p.x, p.z, yaw, box.z * 0.5f + 0.2f, box.x * 0.5f + 0.2f));
                if (box.y > 0.1f) Solid(p + Vector3.up * box.y * 0.5f, box, yaw);
                taken.Add(MM(p.x - box.x * 0.6f - 0.4f, p.z - box.z * 0.6f - 0.4f, p.x + box.x * 0.6f + 0.4f, p.z + box.z * 0.6f + 0.4f));
            }
        }
    }
}

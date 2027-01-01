using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>No yard without a way in. Before the fences of the town are put up, this looks at the whole plan from above: what can be
    /// reached from Main Street, and which yards are closed on all sides (between blocks of flats, behind a row of shops). Each of those
    /// gets a gate into the next yard that has a way out.</summary>
    public static partial class Locations
    {
        /// <summary>A side of a plot that is about to get its fence.</summary>
        sealed class Planned
        {
            public Vector2 a, b, o;
            public FenceArt.Style s;
            public int seed;
            public List<Gap> gaps;
        }

        sealed class YardGates
        {
            const float Cell = 0.25f, Body = 0.4f;
            /// <summary>What is smaller than this (m²) is no yard, only the gap between a wall and a fence.</summary>
            public const float Least = 2.5f;
            const short Solid = 1, Reached = 2, First = 4;
            readonly List<Planned> sides;
            readonly List<Box2> walls;
            readonly List<Rect> sites;
            readonly float x0, z0;
            readonly int nx, nz;
            readonly short[] map;
            readonly int[] todo;
            public int opened, left;
            /// <summary>Where the new gates are, for the log.</summary>
            public readonly List<string> log = new List<string>();

            sealed class Yard
            {
                public short id;
                public int n;
                public Rect r;
            }

            public YardGates(List<Planned> sides, List<Box2> walls, List<Rect> sites)
            {
                this.sides = sides;
                this.walls = walls;
                this.sites = sites;
                Vector2 lo = Vector2.zero, hi = Vector2.zero;
                foreach (var s in sides)
                {
                    lo = Vector2.Min(lo, Vector2.Min(s.a, s.b));
                    hi = Vector2.Max(hi, Vector2.Max(s.a, s.b));
                }
                x0 = lo.x - 4f;
                z0 = lo.y - 4f;
                nx = Mathf.CeilToInt((hi.x + 4f - x0) / Cell);
                nz = Mathf.CeilToInt((hi.y + 4f - z0) / Cell);
                map = new short[nx * nz];
                todo = new int[nx * nz];
            }

            /// <summary>Off the main thread: nothing but numbers.</summary>
            public void Run()
            {
                foreach (var w in walls) Paint(w.Grown(Body));
                foreach (var r in sites) Paint(r);
                foreach (var s in sides)
                {
                    float len = (s.b - s.a).magnitude, at = 0;
                    if (len < 0.3f) continue;
                    var u = (s.b - s.a) / len;
                    var gaps = new List<Gap>(s.gaps);
                    gaps.Sort((p, q) => p.a.CompareTo(q.a));
                    void Closed(float from, float to)
                    {
                        if (to > from) Paint(new Box2(s.a + u * (from + to) * 0.5f, u, Body, (to - from) * 0.5f + 0.05f));
                    }
                    foreach (var g in gaps)
                    {
                        Closed(at, Mathf.Min(g.a, len));
                        at = Mathf.Max(at, g.b);
                    }
                    Closed(at, len);
                }
                Flood(Index(0f, StreetZ), Reached, out _);
                var yards = new List<Yard>();
                short id = First;
                for (int i = 0; i < map.Length; i++)
                {
                    if (map[i] != 0) continue;
                    int n = Flood(i, id, out var r);
                    if (n * Cell * Cell < Least) continue;
                    yards.Add(new Yard { id = id, n = n, r = r });
                    if (++id == short.MaxValue) break;
                }
                var open = new HashSet<short> { Reached };
                for (bool more = true; more;)
                {
                    more = false;
                    for (int i = yards.Count - 1; i >= 0; i--)
                    {
                        if (!Gate(yards[i], open)) continue;
                        open.Add(yards[i].id);
                        yards.RemoveAt(i);
                        opened++;
                        more = true;
                    }
                }
                left = yards.Count;
            }

            int Index(float x, float z) => (int)((z - z0) / Cell) * nx + (int)((x - x0) / Cell);

            short At(Vector2 p)
            {
                int i = (int)((p.x - x0) / Cell), j = (int)((p.y - z0) / Cell);
                return i < 0 || j < 0 || i >= nx || j >= nz ? Solid : map[j * nx + i];
            }

            void Paint(Box2 b)
            {
                var r = b.Bounds;
                int i0 = Mathf.Max(0, (int)((r.xMin - x0) / Cell)), i1 = Mathf.Min(nx - 1, (int)((r.xMax - x0) / Cell) + 1);
                int j0 = Mathf.Max(0, (int)((r.yMin - z0) / Cell)), j1 = Mathf.Min(nz - 1, (int)((r.yMax - z0) / Cell) + 1);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        if (b.Contains(x0 + (i + 0.5f) * Cell, z0 + (j + 0.5f) * Cell)) map[j * nx + i] = Solid;
            }

            int Flood(int from, short mark, out Rect r)
            {
                int head = 0, tail = 0, i0 = nx, i1 = 0, j0 = nz, j1 = 0;
                map[from] = mark;
                todo[tail++] = from;
                while (head < tail)
                {
                    int k = todo[head++], i = k % nx, j = k / nx;
                    i0 = Mathf.Min(i0, i);
                    i1 = Mathf.Max(i1, i);
                    j0 = Mathf.Min(j0, j);
                    j1 = Mathf.Max(j1, j);
                    if (i > 0 && map[k - 1] == 0) { map[k - 1] = mark; todo[tail++] = k - 1; }
                    if (i < nx - 1 && map[k + 1] == 0) { map[k + 1] = mark; todo[tail++] = k + 1; }
                    if (j > 0 && map[k - nx] == 0) { map[k - nx] = mark; todo[tail++] = k - nx; }
                    if (j < nz - 1 && map[k + nx] == 0) { map[k + nx] = mark; todo[tail++] = k + nx; }
                }
                r = Rect.MinMaxRect(x0 + i0 * Cell, z0 + j0 * Cell, x0 + (i1 + 1) * Cell, z0 + (j1 + 1) * Cell);
                return tail;
            }

            /// <summary>The best place for a gate between this yard and one with a way out: free on both sides, level, in the middle of its
            /// fence.</summary>
            bool Gate(Yard y, HashSet<short> open)
            {
                Planned at = null;
                float where = 0, best = 99f;
                foreach (var s in sides)
                {
                    float len = (s.b - s.a).magnitude;
                    if (len < 1.9f || Mathf.Min(s.a.x, s.b.x) > y.r.xMax + 1.2f || Mathf.Max(s.a.x, s.b.x) < y.r.xMin - 1.2f
                        || Mathf.Min(s.a.y, s.b.y) > y.r.yMax + 1.2f || Mathf.Max(s.a.y, s.b.y) < y.r.yMin - 1.2f) continue;
                    Vector2 u = (s.b - s.a) / len, side = new Vector2(u.y, -u.x);
                    for (float v = 0.9f; v <= len - 0.9f; v += 0.3f)
                    {
                        var p = s.a + u * v;
                        if (s.gaps.Exists(g => v > g.a - 0.9f && v < g.b + 0.9f)) continue;
                        bool All(float off, System.Func<short, bool> ok) =>
                            ok(At(p + side * off)) && ok(At(p + side * off + u * 0.35f)) && ok(At(p + side * off - u * 0.35f));
                        bool Ours(short k) => k == y.id;
                        bool Free(short k) => open.Contains(k);
                        foreach (float off in new[] { 0.7f, 1.05f })
                        {
                            if (!(All(off, Ours) && All(-off, Free)) && !(All(-off, Ours) && All(off, Free))) continue;
                            float step = Mathf.Abs(LandH(p.x + side.x, p.y + side.y) - LandH(p.x - side.x, p.y - side.y))
                                + Mathf.Abs(LandH(p.x + u.x * 0.6f, p.y + u.y * 0.6f) - LandH(p.x - u.x * 0.6f, p.y - u.y * 0.6f));
                            float cost = step * 2f + 0.02f * Mathf.Abs(v - len * 0.5f);
                            if (step > 0.6f || cost >= best) break;
                            best = cost;
                            at = s;
                            where = v;
                            break;
                        }
                    }
                }
                if (at == null) return false;
                log.Add((y.n * Cell * Cell).ToString("F0") + " m² round " + y.r.center.ToString("F0") + " at "
                    + (at.a + (at.b - at.a).normalized * where).ToString("F1"));
                // (two plots share a fence, or have one each a step apart: the gate goes through all of them)
                Vector2 way = (at.b - at.a).normalized, m = at.a + way * where;
                foreach (var s in sides)
                {
                    float len = (s.b - s.a).magnitude;
                    if (len < 1.3f) continue;
                    var u = (s.b - s.a) / len;
                    float v = Vector2.Dot(m - s.a, u);
                    if (v < 0.6f || v > len - 0.6f || Mathf.Abs(u.x * way.y - u.y * way.x) > 0.12f
                        || Mathf.Abs(Vector2.Dot(m - s.a, new Vector2(u.y, -u.x))) > 1.05f) continue;
                    s.gaps.Add(new Gap { a = v - 0.6f, b = v + 0.6f, gate = true, inner = true });
                }
                return true;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Walking paths for NPCs: a lazily sampled 0.25 m grid over the level (a cell is free if a person fits
    /// there and the floor is at the walker's height) searched with A*. Cells are probed only when the search
    /// reaches them and are cached until the next location loads.</summary>
    public static class NavGrid
    {
        const float Cell = 0.25f, Radius = 0.26f;
        static readonly Dictionary<long, bool> free = new Dictionary<long, bool>();
        static float cacheY = float.NaN;
        static int cacheLoc = -1;

        /// <summary>Something solid moved (a tank was set up, moved or sold): probe the cells again.</summary>
        public static void Invalidate() => free.Clear();

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        /// <summary>A person can walk straight from a to b (nothing solid in the way, flat ground).</summary>
        public static bool Clear(Vector3 a, Vector3 b)
        {
            var d = b - a;
            d.y = 0;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            var p1 = a + Vector3.up * (0.32f + Radius);
            var p2 = a + Vector3.up * 1.5f;
            return !Physics.CapsuleCast(p1, p2, Radius - 0.02f, d / len, len, Layers.World, QueryTriggerInteraction.Ignore);
        }

        static bool Free(int x, int z, float y)
        {
            int loc = World.I != null ? World.I.epoch : -1; // a new epoch = a freshly built location
            if (loc != cacheLoc || Mathf.Abs(y - cacheY) > 0.2f)
            {
                free.Clear();
                cacheLoc = loc;
                cacheY = y;
            }
            long k = Key(x, z);
            if (free.TryGetValue(k, out var f)) return f;
            f = FitsAt(new Vector3(x * Cell, y, z * Cell), y);
            free[k] = f;
            return f;
        }

        /// <summary>A person fits at <paramref name="c"/> (nothing solid round them, a floor under them at height y).</summary>
        static bool FitsAt(Vector3 c, float y)
        {
            return !Physics.CheckCapsule(c + Vector3.up * (0.32f + Radius), c + Vector3.up * 1.5f, Radius, Layers.World,
                QueryTriggerInteraction.Ignore)
                && Physics.Raycast(c + Vector3.up * 0.3f, Vector3.down, out var g, 0.7f, Layers.World, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(g.point.y - y) < 0.2f;
        }

        /// <summary>True if a person standing at p would be inside something (a sofa, a counter, a wall).</summary>
        public static bool Stuck(Vector3 p) => !FitsAt(p, p.y);

        /// <summary>The closest spot to p where a person fits, searched ring by ring out to <paramref name="maxR"/> metres
        /// (p itself when it's free, or when nothing nearby is).</summary>
        public static Vector3 FreeSpot(Vector3 p, float maxR = 2.5f)
        {
            if (FitsAt(p, p.y)) return p;
            int cx = Mathf.RoundToInt(p.x / Cell), cz = Mathf.RoundToInt(p.z / Cell), rings = Mathf.CeilToInt(maxR / Cell);
            for (int r = 1; r <= rings; r++)
            {
                float best = float.MaxValue;
                var bp = p;
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r || !Free(cx + dx, cz + dz, p.y)) continue;
                        var c = new Vector3((cx + dx) * Cell, p.y, (cz + dz) * Cell);
                        float d = (c - p).sqrMagnitude;
                        if (d < best) { best = d; bp = c; }
                    }
                if (best < float.MaxValue) return bp;
            }
            return p;
        }

        static readonly List<Vector3> tmp = new List<Vector3>();

        /// <summary>Waypoints from <paramref name="from"/> to <paramref name="to"/> (on the walker's floor height). If the goal is
        /// inside something, walks to the closest free spot it can reach. Returns false if no move is possible.</summary>
        public static bool Find(Vector3 from, Vector3 to, List<Vector3> path)
        {
            path.Clear();
            float y = from.y;
            to.y = y;
            if (Clear(from, to)) { path.Add(to); return true; }
            int sx = Mathf.RoundToInt(from.x / Cell), sz = Mathf.RoundToInt(from.z / Cell);
            int gx = Mathf.RoundToInt(to.x / Cell), gz = Mathf.RoundToInt(to.z / Cell);
            var open = new SortedSet<(float f, long k)>();
            var g = new Dictionary<long, float>();
            var came = new Dictionary<long, long>();
            long start = Key(sx, sz), goal = Key(gx, gz);
            g[start] = 0;
            open.Add((H(sx, sz, gx, gz), start));
            long best = start;
            float bestH = H(sx, sz, gx, gz);
            int expand = 0;
            while (open.Count > 0 && expand++ < 5000)
            {
                var cur = open.Min;
                open.Remove(cur);
                long k = cur.k;
                if (k == goal)
                {
                    best = k;
                    bestH = 0;
                    break;
                }
                int x = (int)(k >> 32), z = (int)(uint)k;
                float hk = H(x, z, gx, gz);
                if (hk < bestH) { bestH = hk; best = k; }
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz;
                        if (!Free(nx, nz, y)) continue;
                        if (dx != 0 && dz != 0 && (!Free(x + dx, z, y) || !Free(x, z + dz, y))) continue; // no corner cutting
                        long nk = Key(nx, nz);
                        float ng = g[k] + (dx != 0 && dz != 0 ? 1.414f : 1f);
                        if (g.TryGetValue(nk, out var old))
                        {
                            if (old <= ng) continue;
                            open.Remove((old + H(nx, nz, gx, gz), nk));
                        }
                        g[nk] = ng;
                        came[nk] = k;
                        open.Add((ng + H(nx, nz, gx, gz), nk));
                    }
            }
            if (best == start) return false;
            tmp.Clear();
            for (long k = best; k != start; k = came[k]) tmp.Add(new Vector3((int)(k >> 32) * Cell, y, (int)(uint)k * Cell));
            tmp.Reverse();
            if (best == goal) tmp[tmp.Count - 1] = to;
            // string-pull: skip every waypoint the walker can see past
            var at = from;
            for (int i = 0; i < tmp.Count; i++)
            {
                int far = i;
                for (int j = tmp.Count - 1; j > i; j--) if (Clear(at, tmp[j])) { far = j; break; }
                path.Add(tmp[far]);
                at = tmp[far];
                i = far;
            }
            return path.Count > 0;
        }

        static float H(int x, int z, int gx, int gz)
        {
            int dx = Mathf.Abs(x - gx), dz = Mathf.Abs(z - gz);
            return Mathf.Max(dx, dz) + 0.414f * Mathf.Min(dx, dz);
        }
    }
}

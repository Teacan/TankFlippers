using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Where a fish fits inside a tank: rocks, wrecks, wood, pipes and gear as a coarse 3D grid made from the real models, and how
    /// far every spot is from the nearest of them. Leaves and plants are soft: fish swim through those. Made again when the
    /// decoration changes; the server uses it (and the title screen's own tank).</summary>
    public sealed class FishMap
    {
        /// <summary>The room for fish of one size: the cells they fit into (all connected), and for every other cell the nearest of
        /// those.</summary>
        public sealed class Layer
        {
            public float need;
            public bool[] free;
            public int[] exit;
            public readonly List<int> cells = new List<int>();
        }

        const int MaxCells = 52000;
        static readonly float[] Needs = { 0.007f, 0.018f, 0.032f, 0.05f };
        /// <summary>How far the middle of a fish stays from the glass (0.4 of its length, see the bounds in FishSim.Step): behind a castle
        /// there
        /// may be room for a tetra, but not for a betta.</summary>
        static readonly float[] Margins = { 0.012f, 0.022f, 0.035f, 0.055f, 0.085f, 0.13f };
        static int builtFrame = -1;

        readonly TankView v;
        readonly Layer[] layers = new Layer[Needs.Length * (Margins.Length + 1)];
        readonly bool[] tried = new bool[Needs.Length * (Margins.Length + 1)];
        readonly List<(PropRt p, Vector3 at, float yaw)> seen = new List<(PropRt, Vector3, float)>();
        float next, seenOut = -1;
        int seenBack = -1, seenPipes;
        int nx, ny, nz;
        float cell;
        Vector3 o;
        bool[] under;
        float[] clear;

        /// <summary>Tests: swim as if nothing were there.</summary>
        public static bool Off;
        /// <summary>How often this one was made (tests).</summary>
        public int Built { get; private set; }
        public float Cell => cell;

        FishMap(TankView v) { this.v = v; }

        /// <summary>The tank's map, up to date within half a second. null = not made yet (one tank per frame).</summary>
        public static FishMap Of(World w, TankRt t)
        {
            if (t.v == null || Off) return null;
            if (t.swim == null) t.swim = new FishMap(t.v);
            t.swim.Check(t.local != null ? t.local : w != null ? (IEnumerable<PropRt>)w.props.Values : null, t.id, w);
            return t.swim.clear != null ? t.swim : null;
        }

        void Check(IEnumerable<PropRt> props, int id, World w)
        {
            if (Time.time < next || props == null || builtFrame == Time.frameCount) return;
            next = Time.time + 0.5f + 0.1f * (id & 3);
            int n = 0;
            bool same = clear != null && Mathf.Abs(v.GravelOut - seenOut) < 0.06f && v.spec.background == seenBack
                && TankLines.Made(v) == seenPipes;
            foreach (var p in props)
            {
                if (p.tank != id || !Hard(p, w)) continue;
                if (same)
                    same = n < seen.Count && seen[n].p == p && (seen[n].at - v.WorldToLocal(p.T.position)).sqrMagnitude < 0.00015f
                        && Mathf.Abs(Mathf.DeltaAngle(seen[n].yaw, p.T.eulerAngles.y)) < 4f;
                n++;
            }
            if (same && n == seen.Count) return;
            seen.Clear();
            foreach (var p in props)
                if (p.tank == id && Hard(p, w)) seen.Add((p, v.WorldToLocal(p.T.position), p.T.eulerAngles.y));
            seenOut = v.GravelOut;
            seenBack = v.spec.background;
            seenPipes = TankLines.Made(v);
            builtFrame = Time.frameCount;
            Build();
        }

        /// <summary>Something a fish has to swim round (what somebody drives about in, holds or grows is not).</summary>
        public static bool Hard(PropRt p, World w) => p.v != null && p.v.mf != null && p.holder == World.NoOne
            && !PropView.IsPlant(p.def.model) && p.def.cat != ItemCat.Plant && !ItemDB.IsJunk(p.def.id)
            && (w == null || w.rides.Count == 0 || !w.rides.ContainsValue(p.id));

        void Build()
        {
            var s = v.spec.size;
            cell = Mathf.Max(0.016f, Mathf.Pow(s.x * s.y * s.z / MaxCells, 1f / 3f));
            nx = Mathf.Max(3, Mathf.CeilToInt(s.x / cell));
            ny = Mathf.Max(3, Mathf.CeilToInt(s.y / cell));
            nz = Mathf.Max(3, Mathf.CeilToInt(s.z / cell));
            o = new Vector3(-nx * cell * 0.5f, v.glassBottom, -nz * cell * 0.5f);
            int count = nx * ny * nz;
            clear = new float[count];
            under = new bool[count];
            for (int i = 0; i < count; i++) clear[i] = 9f;
            for (int i = 0; i < layers.Length; i++) { layers[i] = null; tried[i] = false; }
            var inv = v.transform.worldToLocalMatrix;
            foreach (var (p, _, _) in seen)
            {
                Mark(p.v.mf, inv);
                var chest = p.v.GetComponent<ChestView>();
                if (chest != null && chest.LidFilter != null) Mark(chest.LidFilter, inv);
            }
            Mark(TankLines.Of(v), inv, true);
            if (v.spec.Pond)
                for (int i = 0; i < count; i++) if (v.InPondStone(Mid(i))) clear[i] = 0;
            for (int k = 0; k < nz; k++) for (int i = 0; i < nx; i++)
            {
                float bed = v.BedY(X(i), Z(k));
                for (int j = 0; j < ny && Y(j) < bed; j++) under[At(i, j, k)] = true;
            }
            FillHollows();
            Spread();
            Built++;
        }

        int At(int i, int j, int k) => (k * ny + j) * nx + i;
        float X(int i) => o.x + (i + 0.5f) * cell;
        float Y(int j) => o.y + (j + 0.5f) * cell;
        float Z(int k) => o.z + (k + 0.5f) * cell;
        int Cx(float x) => Mathf.Clamp((int)((x - o.x) / cell), 0, nx - 1);
        int Cy(float y) => Mathf.Clamp((int)((y - o.y) / cell), 0, ny - 1);
        int Cz(float z) => Mathf.Clamp((int)((z - o.z) / cell), 0, nz - 1);
        int CellOf(Vector3 p) => At(Cx(p.x), Cy(p.y), Cz(p.z));
        Vector3 Mid(int c) => new Vector3(X(c % nx), Y(c / nx % ny), Z(c / nx / ny));

        static Vector3[] pts = new Vector3[0];

        void Mark(MeshFilter mf, Matrix4x4 inv, bool fresh = false)
        {
            if (mf == null || !MeshRay.Faces(mf.sharedMesh, out var mv, out var mt, fresh)) return;
            var m = inv * mf.transform.localToWorldMatrix;
            // (nothing of it in here: the hood, a filter behind the glass)
            if (pts.Length < mv.Length) pts = new Vector3[mv.Length + 256];
            for (int i = 0; i < mv.Length; i++) pts[i] = m.MultiplyPoint3x4(mv[i]);
            float step = cell * 0.75f;
            for (int i = 0; i < mt.Length; i += 3)
            {
                Vector3 a = pts[mt[i]], e1 = pts[mt[i + 1]] - a, e2 = pts[mt[i + 2]] - a;
                float l = Mathf.Max(e1.sqrMagnitude, Mathf.Max(e2.sqrMagnitude, (e1 - e2).sqrMagnitude));
                int n = Mathf.Min(160, Mathf.CeilToInt(Mathf.Sqrt(l) / step));
                if (n < 1) n = 1;
                for (int p = 0; p <= n; p++) for (int q = 0; q <= n - p; q++) Dot(a + e1 * (p / (float)n) + e2 * (q / (float)n));
            }
        }

        void Dot(Vector3 p)
        {
            float x = (p.x - o.x) / cell, y = (p.y - o.y) / cell, z = (p.z - o.z) / cell;
            if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) return;
            clear[At((int)x, (int)y, (int)z)] = 0;
        }

        /// <summary>Scratch: how many sides of a cell are shut, later: is it out of bounds.</summary>
        static byte[] shutIn = new byte[0];

        /// <summary>Rocks and castles are hollow shells, and a gap of a finger's width is enough to get into them: what has something hard
        /// (or the ground) on at least five of its six sides counts as part of it.</summary>
        void FillHollows()
        {
            int count = clear.Length;
            if (shutIn.Length < count) shutIn = new byte[count];
            System.Array.Clear(shutIn, 0, count);
            Look(nx, 1, ny, nx, nz, nx * ny);
            Look(ny, nx, nx, 1, nz, nx * ny);
            Look(nz, nx * ny, nx, 1, ny, nx);
            for (int i = 0; i < count; i++) if (shutIn[i] >= 5) clear[i] = 0;
        }

        /// <summary>Along every row of `n` cells (`step` apart), there and back: from where on is something in the way?</summary>
        void Look(int n, int step, int rows, int rowStep, int walls, int wallStep)
        {
            for (int w = 0; w < walls; w++) for (int r = 0; r < rows; r++)
            {
                int a = w * wallStep + r * rowStep, z = a + (n - 1) * step;
                bool hit = false;
                for (int c = a, i = 0; i < n; i++, c += step) if (clear[c] <= 0 || under[c]) hit = true; else if (hit) shutIn[c]++;
                hit = false;
                for (int c = z, i = 0; i < n; i++, c -= step) if (clear[c] <= 0 || under[c]) hit = true; else if (hit) shutIn[c]++;
            }
        }

        /// <summary>From "something is here" to the distance to it, everywhere (two sweeps, near enough to straight lines).</summary>
        void Spread()
        {
            float a = cell, b = cell * 1.414f, c = cell * 1.732f;
            for (int pass = 0; pass < 2; pass++)
            {
                int d = pass == 0 ? -1 : 1;
                for (int kk = 0; kk < nz; kk++) for (int jj = 0; jj < ny; jj++) for (int ii = 0; ii < nx; ii++)
                {
                    int i = pass == 0 ? ii : nx - 1 - ii, j = pass == 0 ? jj : ny - 1 - jj, k = pass == 0 ? kk : nz - 1 - kk,
                        at = At(i, j, k);
                    float best = clear[at];
                    if (best <= 0) continue;
                    // the thirteen neighbours already done in this sweep
                    for (int dk = -1; dk <= 0; dk++) for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                    {
                        if (dk == 0 && (dj > 0 || dj == 0 && di >= 0)) continue;
                        int x = i - di * d, y = j - dj * d, z = k - dk * d;
                        if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) continue;
                        int far = (di != 0 ? 1 : 0) + (dj != 0 ? 1 : 0) + (dk != 0 ? 1 : 0);
                        best = Mathf.Min(best, clear[At(x, y, z)] + (far == 1 ? a : far == 2 ? b : c));
                    }
                    clear[at] = best;
                }
            }
            for (int i = 0; i < clear.Length; i++) clear[i] = Mathf.Max(0, clear[i] - cell * 0.5f);
        }

        /// <summary>The room for a fish that needs `radius` round its middle and stays `reach` away from the glass (less, if the tank is
        /// too
        /// full or too small for that).</summary>
        public Layer For(float radius, float reach)
        {
            int k = 0, m = 0;
            while (k + 1 < Needs.Length && Needs[k + 1] <= radius + 0.003f) k++;
            while (m + 1 < Margins.Length && Margins[m] < reach) m++;
            for (; ; m = Margins.Length)
            {
                for (int n = k; n >= 0; n--)
                {
                    int i = m * Needs.Length + n;
                    if (!tried[i]) { tried[i] = true; layers[i] = Make(Needs[n], m < Margins.Length ? Margins[m] : -1f); }
                    if (layers[i] != null) return layers[i];
                }
                if (m == Margins.Length) return null;
            }
        }

        static int[] queue = new int[0];

        /// <summary>`margin` = how far inside the swimming room its middle has to stay (below 0: anywhere).</summary>
        Layer Make(float need, float margin)
        {
            int count = clear.Length, water = 0;
            var b = v.SwimBoundsLocal;
            float mx = margin < 0 ? 9f : b.extents.x - margin, z0 = margin < 0 ? -9f : b.min.z + margin,
                z1 = margin < 0 ? 9f : b.max.z - margin;
            if (mx < 0 || z1 < z0) return null;
            if (shutIn.Length < count) shutIn = new byte[count];
            for (int c = 0, z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++, c++)
                shutIn[c] = (byte)(under[c] || Mathf.Abs(X(x)) > mx || Z(z) < z0 || Z(z) > z1 ? 1 : 0);
            var l = new Layer { need = need, free = new bool[count], exit = new int[count] };
            if (queue.Length < count) queue = new int[count];
            var part = new int[count];
            int parts = 0, best = 0, bestN = 0;
            for (int s = 0; s < count; s++)
            {
                if (shutIn[s] != 0) continue;
                water++;
                if (part[s] != 0 || clear[s] < need) continue;
                int n = Flood(s, ++parts, part, need);
                if (n > bestN) { bestN = n; best = parts; }
            }
            if (bestN < water * 0.16f) return null;
            // everything else points at the nearest cell of the biggest room
            int tail = 0;
            for (int i = 0; i < count; i++)
            {
                l.free[i] = part[i] == best;
                l.exit[i] = l.free[i] ? i : -1;
                if (!l.free[i]) continue;
                l.cells.Add(i);
                queue[tail++] = i;
            }
            for (int head = 0; head < tail; head++)
            {
                int c = queue[head];
                for (int d = 0; d < 6; d++)
                {
                    int e = Beside(c, d);
                    if (e < 0 || l.exit[e] >= 0) continue;
                    l.exit[e] = l.exit[c];
                    queue[tail++] = e;
                }
            }
            return l;
        }

        int Flood(int s, int no, int[] part, float need)
        {
            int tail = 0;
            queue[tail++] = s;
            part[s] = no;
            for (int head = 0; head < tail; head++)
                for (int d = 0; d < 6; d++)
                {
                    int e = Beside(queue[head], d);
                    if (e < 0 || part[e] != 0 || shutIn[e] != 0 || clear[e] < need) continue;
                    part[e] = no;
                    queue[tail++] = e;
                }
            return tail;
        }

        int Beside(int c, int d)
        {
            int i = c % nx, j = c / nx % ny, k = c / nx / ny;
            switch (d)
            {
                case 0: return i > 0 ? c - 1 : -1;
                case 1: return i < nx - 1 ? c + 1 : -1;
                case 2: return j > 0 ? c - nx : -1;
                case 3: return j < ny - 1 ? c + nx : -1;
                case 4: return k > 0 ? c - nx * ny : -1;
                default: return k < nz - 1 ? c + nx * ny : -1;
            }
        }

        /// <summary>Metres to the nearest hard thing (smooth between the cells).</summary>
        public float Clear(Vector3 p)
        {
            float x = Mathf.Clamp((p.x - o.x) / cell - 0.5f, 0, nx - 1.001f), y = Mathf.Clamp((p.y - o.y) / cell - 0.5f, 0, ny - 1.001f),
                z = Mathf.Clamp((p.z - o.z) / cell - 0.5f, 0, nz - 1.001f);
            int i = (int)x, j = (int)y, k = (int)z, a = At(i, j, k), up = nx, back = nx * ny;
            x -= i;
            y -= j;
            z -= k;
            float Row(int c) => clear[c] + (clear[c + 1] - clear[c]) * x;
            float lo = Mathf.Lerp(Row(a), Row(a + up), y), hi = Mathf.Lerp(Row(a + back), Row(a + back + up), y);
            return Mathf.Lerp(lo, hi, z);
        }

        /// <summary>The way out: away from the nearest thing (not longer than 1; 0 = all the same here).</summary>
        public Vector3 Away(Vector3 p)
        {
            float e = cell * 0.8f;
            var g = new Vector3(Clear(p + Vector3.right * e) - Clear(p - Vector3.right * e),
                Clear(p + Vector3.up * e) - Clear(p - Vector3.up * e), Clear(p + Vector3.forward * e) - Clear(p - Vector3.forward * e));
            float m = g.magnitude;
            return m > 1e-5f ? g / m : Vector3.zero;
        }

        public bool Fits(Layer l, Vector3 p) => l.free[CellOf(p)];

        /// <summary>The nearest spot to p where such a fish fits.</summary>
        public Vector3 Nearest(Layer l, Vector3 p)
        {
            int c = CellOf(p);
            return l.free[c] || l.exit[c] < 0 ? p : Mid(l.exit[c]);
        }

        /// <summary>The way out for one that is stuck: the nearest spot, and the same one until it is there (`way`, -1 = none yet). Asked
        /// anew
        /// on every step, a fish between two of them turned back and forth inside the castle for good. `top` = the water's surface: half
        /// empty tanks have no way out over the roof.</summary>
        public Vector3 Out(Layer l, Vector3 p, float top, ref int way)
        {
            if (way < 0 || way >= l.free.Length || !l.free[way]) way = l.exit[CellOf(p)];
            if (way < 0) return p;
            if (Mid(way).y <= top) return Mid(way);
            float best = float.MaxValue;
            foreach (int c in l.cells)
            {
                var q = Mid(c);
                float d = (q - p).sqrMagnitude;
                if (q.y > top || d >= best) continue;
                best = d;
                way = c;
            }
            return Mid(way);
        }

        /// <summary>Anywhere such a fish fits.</summary>
        public Vector3 Random(Layer l, System.Random r) => Mid(l.cells[r.Next(l.cells.Count)])
            + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * cell * 0.8f;

        /// <summary>Can it swim straight from a to b? `last` = the last spot on the way where it still fits.</summary>
        public bool Sees(Layer l, Vector3 a, Vector3 b, out Vector3 last)
        {
            last = a;
            var d = b - a;
            int n = Mathf.Min(400, Mathf.CeilToInt(d.magnitude / (cell * 0.7f)));
            for (int i = 1; i <= n; i++)
            {
                var p = a + d * (i / (float)n);
                if (!l.free[CellOf(p)]) return false;
                last = p;
            }
            return true;
        }
    }
}

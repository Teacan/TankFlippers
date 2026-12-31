using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace TF
{
    /// <summary>Solid rock with rooms, windows and tanks cut out of it. A shape says how deep in the rock a point is (metres, more than
    /// 0 = rock, less = air); the rock's skin gets boulders and grain, and is turned into chunky meshes (surface nets). The same
    /// field answers where a coral or a lamp can sit (<see cref="Hit"/>).</summary>
    public sealed class Cavern
    {
        public Func<Vector3, float> shape;
        /// <summary>What is cut or set in after the boulders: crisp things (windows, dripstones), with nothing but a little grain on
        /// them.</summary>
        public Func<Vector3, float, float> late;
        /// <summary>How rough the rock is here (0 = as smooth as the shape itself: under a path).</summary>
        public Func<Vector3, float> rough = p => 1f;
        /// <summary>Which of the materials a face gets.</summary>
        public Func<Vector3, int> kind = p => 0;
        /// <summary>Colour of a face: where it is, where it looks, how open it lies (0 = deep in a crack), a random number.</summary>
        public Func<Vector3, Vector3, float, float, Color32> paint;
        public float bulge = 0.55f, bulgeSize = 1.7f, grain = 0.14f, grainSize = 0.5f;
        /// <summary>1 = every face flat, 0 = all round.</summary>
        public float flat = 0.5f;
        public int seed = 1;
        public int Tris { get; private set; }

        // ------------------------------------------------------------------ the parts a shape is made of (less than 0 = inside)
        public static float Ell(Vector3 p, Vector3 c, Vector3 r)
        {
            p -= c;
            var a = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z);
            var b = new Vector3(a.x / r.x, a.y / r.y, a.z / r.z);
            float k0 = a.magnitude, k1 = b.magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }

        public static float Box(Vector3 p, Vector3 c, Vector3 half, float round)
        {
            var q = new Vector3(Mathf.Abs(p.x - c.x) - half.x + round, Mathf.Abs(p.y - c.y) - half.y + round,
                Mathf.Abs(p.z - c.z) - half.z + round);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - round;
        }

        /// <summary>A stick from a to b, r0 thick at a and r1 at b (pillars, tunnels, dripstones).</summary>
        public static float Stick(Vector3 p, Vector3 a, Vector3 b, float r0, float r1)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude);
            return (p - a - d * t).magnitude - Mathf.Lerp(r0, r1, t);
        }

        /// <summary>Both together, melted into one over k metres.</summary>
        public static float Join(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        /// <summary>Rock set into the air of `f` (d = distance to that rock, less than 0 inside it).</summary>
        public static float Fill(float f, float d, float k) => -Join(-f, d, k);

        // ------------------------------------------------------------------ noise (own: it runs on every core at once)
        static float Hash(int x, int y, int z, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + s * 1103515245);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        public static float Noise(Vector3 p, int s = 0)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float u = p.x - x, v = p.y - y, w = p.z - z;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            w = w * w * (3f - 2f * w);
            float L(int k, int j) => Mathf.LerpUnclamped(Hash(x, y + j, z + k, s), Hash(x + 1, y + j, z + k, s), u);
            return Mathf.LerpUnclamped(Mathf.LerpUnclamped(L(0, 0), L(0, 1), v), Mathf.LerpUnclamped(L(1, 0), L(1, 1), v), w);
        }

        /// <summary>How far it is to the middle of the nearest boulder (one per unit).</summary>
        static float Boulders(Vector3 p, int s)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float best = 9f;
            for (int k = -1; k <= 1; k++)
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        int a = x + i, b = y + j, c = z + k;
                        float dx = a + Hash(a, b, c, s) - p.x, dy = b + Hash(a, b, c, s + 1) - p.y, dz = c + Hash(a, b, c, s + 2) - p.z;
                        best = Mathf.Min(best, dx * dx + dy * dy + dz * dz);
                    }
            return Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------ the field
        public float At(Vector3 p)
        {
            float f = shape(p), g = 0, far = bulge * 1.4f + grain + 0.7f;
            if (Mathf.Abs(f) < far || late != null) g = grain * (Noise(p / grainSize, seed) * 2f - 1f);
            if (Mathf.Abs(f) < far)
            {
                float r = rough(p);
                var q = new Vector3(p.x, p.y * 1.25f, p.z) / bulgeSize; // (boulders lie flatter than they are wide)
                if (r > 0.001f) f += r * (bulge * 1.6f * (0.52f - Boulders(q, seed * 7)) + g);
            }
            return late != null ? late(p, f + g * 0.35f) : f;
        }

        /// <summary>Out of the rock, into the air.</summary>
        public Vector3 Normal(Vector3 p, float e = 0.14f)
        {
            var n = new Vector3(At(p + new Vector3(e, 0, 0)) - At(p - new Vector3(e, 0, 0)),
                At(p + new Vector3(0, e, 0)) - At(p - new Vector3(0, e, 0)), At(p + new Vector3(0, 0, e)) - At(p - new Vector3(0, 0, e)));
            return n.sqrMagnitude < 1e-10f ? Vector3.up : -n.normalized;
        }

        /// <summary>From o along d through the air: where does it meet the rock?</summary>
        public bool Hit(Vector3 o, Vector3 d, float far, out Vector3 p, out Vector3 n)
        {
            d.Normalize();
            p = o;
            n = Vector3.up;
            if (At(o) > 0) return false;
            for (float t = 0; t < far;)
            {
                float f = At(o + d * t);
                if (f > -0.015f)
                {
                    p = o + d * t;
                    n = Normal(p);
                    return true;
                }
                t += Mathf.Clamp(-f * 0.6f, 0.03f, 0.6f);
            }
            return false;
        }

        // ------------------------------------------------------------------ the meshes
        /// <summary>One lump of the finished rock.</summary>
        public sealed class Piece
        {
            public GameObject go;
            public Mesh mesh;
            public Bounds box;
            public int kind;
        }

        /// <summary>Is there something of `late` within this distance of a point? (Lumps that would be nothing but rock or air are not
        /// looked at any closer, unless this says so.)</summary>
        public Func<Vector3, float, bool> busy = (p, far) => false;

        sealed class Lump { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Color32> c = new List<Color32>(); }

        static readonly int[] Order = Sequence(65535);
        static int[] Sequence(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            return a;
        }

        /// <summary>The rock between min and max in lumps of n cells (the lights are shared out per lump: eight each, so they had better
        /// be small). All of them are worked out at once on every core.</summary>
        public List<Piece> Build(Transform root, string name, Vector3 min, Vector3 max, float cell, int n, bool shadows,
            params Material[] mats)
        {
            float size = cell * n, reach = size * 0.87f + bulge * 1.1f + grain + 0.35f;
            int nx = Mathf.CeilToInt((max.x - min.x) / size), ny = Mathf.CeilToInt((max.y - min.y) / size),
                nz = Mathf.CeilToInt((max.z - min.z) / size);
            var done = new Lump[nx * ny * nz][];
            Parallel.For(0, done.Length, at =>
            {
                var low = min + new Vector3(at % nx, at / nx % ny, at / nx / ny) * size;
                var mid = low + Vector3.one * (size * 0.5f);
                if (Mathf.Abs(shape(mid)) * 0.8f > reach && !busy(mid, reach)) return;
                done[at] = Carve(low, cell, n, mats.Length);
            });
            var all = new List<Piece>();
            for (int at = 0; at < done.Length; at++)
            {
                if (done[at] == null) continue;
                for (int k = 0; k < mats.Length; k++)
                {
                    var l = done[at][k];
                    if (l == null) continue;
                    var mesh = new Mesh { name = name };
                    int count = l.v.Count;
                    if (count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(l.v);
                    mesh.SetNormals(l.n);
                    mesh.SetColors(l.c);
                    mesh.SetUVs(0, new Vector2[count]);
                    if (count <= Order.Length) mesh.SetTriangles(Order, 0, count, 0, false);
                    else mesh.SetTriangles(Sequence(count), 0, false);
                    mesh.RecalculateBounds();
                    Tris += count / 3;
                    all.Add(new Piece { go = Mats.MakeObj(name, mesh, mats[k], root, shadows), mesh = mesh, box = mesh.bounds, kind = k });
                }
                done[at] = null;
            }
            return all;
        }

        /// <summary>One lump. The samples lie on the grid all lumps share, so that they fit together without a gap.</summary>
        Lump[] Carve(Vector3 low, float cell, int n, int kinds)
        {
            int s = n + 2, m = n + 1; // (samples from -1 to n, cells from -1 to n - 1)
            var g = new float[s * s * s];
            var o = low - Vector3.one * cell;
            bool rock = false, air = false;
            for (int k = 0, at = 0; k < s; k++)
                for (int j = 0; j < s; j++)
                    for (int i = 0; i < s; i++, at++)
                    {
                        g[at] = At(o + new Vector3(i, j, k) * cell);
                        if (g[at] > 0) rock = true;
                        else air = true;
                    }
            if (!rock || !air) return null;
            var vert = new int[m * m * m];
            var pos = new List<Vector3>();
            var v8 = new float[8];
            for (int k = 0; k < m; k++)
                for (int j = 0; j < m; j++)
                    for (int i = 0; i < m; i++)
                    {
                        int at = (k * m + j) * m + i, full = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            v8[c] = g[((k + (c >> 2)) * s + j + (c >> 1 & 1)) * s + i + (c & 1)];
                            if (v8[c] > 0) full++;
                        }
                        vert[at] = -1;
                        if (full == 0 || full == 8) continue;
                        var sum = Vector3.zero;
                        int hits = 0;
                        for (int c = 0; c < 8; c++)
                            for (int b = 1; b < 8; b <<= 1)
                            {
                                if ((c & b) != 0 || v8[c] > 0 == v8[c | b] > 0) continue;
                                float t = v8[c] / (v8[c] - v8[c | b]);
                                sum += new Vector3((c & 1) + (b == 1 ? t : 0), (c >> 1 & 1) + (b == 2 ? t : 0), (c >> 2)
                                    + (b == 4 ? t : 0));
                                hits++;
                            }
                        vert[at] = pos.Count;
                        pos.Add(o + (new Vector3(i, j, k) + sum / hits) * cell);
                    }
            var nor = new Vector3[pos.Count];
            var open = new float[pos.Count];
            for (int i = 0; i < nor.Length; i++)
            {
                nor[i] = Normal(pos[i]);
                open[i] = Mathf.Clamp01((-At(pos[i] + nor[i] * 1.1f) / 1.1f + -At(pos[i] + nor[i] * 0.4f) / 0.4f) * 0.55f);
            }
            var parts = new Lump[kinds];
            bool any = false;
            // (turn: which way round a face goes is known from where rock and air are. Its normals would mostly say the same, but not in
            // a sharp crack, and a face the wrong way round is a hole)
            void Face(int a, int b, int c, bool turn)
            {
                if (turn) (b, c) = (c, b);
                Vector3 pa = pos[a], pb = pos[b], pc = pos[c], mid = (pa + pb + pc) / 3f, fn = Vector3.Cross(pb - pa, pc - pa);
                if (fn.sqrMagnitude < 1e-12f) return;
                fn.Normalize();
                int kd = kind(mid);
                if (kd < 0) return;
                var l = parts[kd];
                if (l == null) parts[kd] = l = new Lump();
                any = true;
                var q = mid * 97f;
                var col = paint(mid, fn, (open[a] + open[b] + open[c]) / 3f, Hash((int)q.x, (int)q.y, (int)q.z, seed));
                void V(int i)
                {
                    l.v.Add(pos[i]);
                    l.n.Add(Vector3.Dot(nor[i], fn) > 0 ? Vector3.Lerp(nor[i], fn, flat).normalized : fn);
                    l.c.Add(col);
                }
                V(a);
                V(b);
                V(c);
            }
            void Quad(int a, int b, int c, int d, bool turn)
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                if ((pos[a] - pos[c]).sqrMagnitude < (pos[b] - pos[d]).sqrMagnitude) { Face(a, b, c, turn); Face(a, c, d, turn); }
                else { Face(b, c, d, turn); Face(b, d, a, turn); }
            }
            int C(int i, int j, int k) => vert[(k * m + j) * m + i];
            for (int k = 1; k <= n; k++)
                for (int j = 1; j <= n; j++)
                    for (int i = 1; i <= n; i++)
                    {
                        bool r = g[(k * s + j) * s + i] > 0;
                        if (r != g[(k * s + j) * s + i + 1] > 0) Quad(C(i, j - 1, k - 1), C(i, j, k - 1), C(i, j, k), C(i, j - 1, k), !r);
                        if (r != g[(k * s + j + 1) * s + i] > 0) Quad(C(i - 1, j, k - 1), C(i, j, k - 1), C(i, j, k), C(i - 1, j, k), r);
                        if (r != g[((k + 1) * s + j) * s + i] > 0) Quad(C(i - 1, j - 1, k), C(i, j - 1, k), C(i, j, k), C(i - 1, j, k), !r);
                    }
            return any ? parts : null;
        }
    }
}

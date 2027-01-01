using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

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

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 p; public uint n; public Color32 c; }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        };

        static uint Pack(Vector3 n) => (byte)(sbyte)Mathf.RoundToInt(n.x * 127f) | (uint)(byte)(sbyte)Mathf.RoundToInt(n.y * 127f) << 8
            | (uint)(byte)(sbyte)Mathf.RoundToInt(n.z * 127f) << 16;

        sealed class Lump { public readonly List<Corner> v = new List<Corner>(); public Vector3 lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f; }

        static readonly ushort[] Order = Sequence();
        static ushort[] Sequence()
        {
            var a = new ushort[65535];
            for (int i = 0; i < a.Length; i++) a[i] = (ushort)i;
            return a;
        }

        /// <summary>A block of rock that is being cut into lumps on other cores, while the game goes on. Whoever ordered it takes the
        /// finished lumps one by one (<see cref="Take"/>: that has to happen on the main thread).</summary>
        public sealed class Quarry
        {
            readonly Cavern rock;
            readonly Transform root;
            readonly string name;
            readonly Vector3 min;
            readonly float cell, size, reach;
            readonly int n, nx, ny, total;
            readonly bool shadows;
            readonly Material[] mats;
            readonly ConcurrentQueue<Lump[]> ready = new ConcurrentQueue<Lump[]>();
            readonly Func<Vector3, bool> want;
            int next, cut;
            volatile Exception broke;

            internal Quarry(Cavern rock, Transform root, string name, Vector3 min, Vector3 max, float cell, int n, bool shadows,
                Func<Vector3, bool> want, Material[] mats)
            {
                this.rock = rock;
                this.root = root;
                this.name = name;
                this.min = min;
                this.cell = cell;
                this.n = n;
                this.shadows = shadows;
                this.want = want;
                this.mats = mats;
                size = cell * n;
                reach = size * 0.87f + rock.bulge * 1.1f + rock.grain + 0.35f;
                nx = Mathf.CeilToInt((max.x - min.x) / size);
                ny = Mathf.CeilToInt((max.y - min.y) / size);
                total = nx * ny * Mathf.CeilToInt((max.z - min.z) / size);
            }

            /// <summary>Everything is cut (and may still have to be taken).</summary>
            public bool Cut => Volatile.Read(ref cut) >= total;
            public bool Empty => Cut && ready.IsEmpty;

            /// <summary>Cuts until nothing is left (on as many threads at once as you like).</summary>
            public void Work()
            {
                int at;
                while ((at = Interlocked.Increment(ref next) - 1) < total)
                {
                    try
                    {
                        var low = min + new Vector3(at % nx, at / nx % ny, at / nx / ny) * size;
                        var mid = low + Vector3.one * (size * 0.5f);
                        if ((want == null || want(mid)) && (Mathf.Abs(rock.shape(mid)) * 0.8f <= reach || rock.busy(mid, reach)))
                        {
                            var l = rock.Carve(low, cell, n, mats.Length);
                            if (l != null) ready.Enqueue(l);
                        }
                    }
                    catch (Exception e) { broke = e; }
                    Interlocked.Increment(ref cut);
                }
            }

            /// <summary>One finished lump becomes something to look at. False = none is ready.</summary>
            public bool Take(List<Piece> into, Func<Bounds, int, bool> solid = null)
            {
                if (broke != null)
                {
                    Debug.LogException(broke);
                    broke = null;
                }
                if (!ready.TryDequeue(out var lump)) return false;
                for (int k = 0; k < mats.Length; k++)
                {
                    var l = lump[k];
                    if (l == null) continue;
                    var mesh = new Mesh { name = name };
                    int count = l.v.Count;
                    mesh.SetVertexBufferParams(count, Layout);
                    mesh.SetVertexBufferData(l.v, 0, 0, count, 0, Quiet);
                    if (count <= Order.Length)
                    {
                        mesh.SetIndexBufferParams(count, IndexFormat.UInt16);
                        mesh.SetIndexBufferData(Order, 0, 0, count, Quiet);
                    }
                    else
                    {
                        var all = new int[count];
                        for (int i = 0; i < count; i++) all[i] = i;
                        mesh.SetIndexBufferParams(count, IndexFormat.UInt32);
                        mesh.SetIndexBufferData(all, 0, 0, count, Quiet);
                    }
                    var box = new Bounds();
                    box.SetMinMax(l.lo, l.hi);
                    mesh.subMeshCount = 1;
                    mesh.SetSubMesh(0, new SubMeshDescriptor(0, count) { bounds = box, vertexCount = count }, Quiet);
                    mesh.bounds = box;
                    rock.Tris += count / 3;
                    // (what nobody bumps into does not have to stay in memory as well)
                    if (solid == null || !solid(box, k)) mesh.UploadMeshData(true);
                    into.Add(new Piece { go = Mats.MakeObj(name, mesh, mats[k], root, shadows), mesh = mesh, box = box, kind = k });
                }
                return true;
            }

            const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices
                | MeshUpdateFlags.DontNotifyMeshUsers;
        }

        /// <summary>The rock between min and max in lumps of n cells (the lights are shared out per lump: eight each, so they had better
        /// be small). `want` = only the lumps with such a middle.</summary>
        public Quarry Quarried(Transform root, string name, Vector3 min, Vector3 max, float cell, int n, bool shadows,
            Func<Vector3, bool> want, params Material[] mats) => new Quarry(this, root, name, min, max, cell, n, shadows, want, mats);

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
            List<Vector3> pos = new List<Vector3>(), slope = new List<Vector3>();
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
                        sum /= hits;
                        pos.Add(o + (new Vector3(i, j, k) + sum) * cell);
                        // (which way it slopes is in the eight samples round it already)
                        float u = sum.x, v = sum.y, w = sum.z;
                        slope.Add(-new Vector3(
                            ((v8[1] - v8[0]) * (1 - v) + (v8[3] - v8[2]) * v) * (1 - w) + ((v8[5] - v8[4]) * (1 - v) + (v8[7] - v8[6]) * v) * w,
                            ((v8[2] - v8[0]) * (1 - u) + (v8[3] - v8[1]) * u) * (1 - w) + ((v8[6] - v8[4]) * (1 - u) + (v8[7] - v8[5]) * u) * w,
                            ((v8[4] - v8[0]) * (1 - u) + (v8[5] - v8[1]) * u) * (1 - v) + ((v8[6] - v8[2]) * (1 - u) + (v8[7] - v8[3]) * u) * v));
                    }
            var nor = new Vector3[pos.Count];
            var open = new float[pos.Count];
            for (int i = 0; i < nor.Length; i++)
            {
                nor[i] = slope[i].sqrMagnitude > 1e-9f ? slope[i].normalized : Vector3.up;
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
                    l.v.Add(new Corner { p = pos[i], n = Pack(Vector3.Dot(nor[i], fn) > 0 ? Vector3.Lerp(nor[i], fn, flat).normalized : fn),
                        c = col });
                    l.lo = Vector3.Min(l.lo, pos[i]);
                    l.hi = Vector3.Max(l.hi, pos[i]);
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

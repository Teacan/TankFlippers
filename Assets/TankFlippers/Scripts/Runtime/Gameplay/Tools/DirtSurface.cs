using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum DirtKind : byte { Algae, Smudge, Debris, Grime, Slime, Mud }

    /// <summary>
    /// A cleanable surface. Dirt is stored as a small R8 3D volume in the renderer's object space.
    /// Strokes subtract with clamp at 0 which is commutative -> every peer converges to the same state.
    /// Glass panes are "layered": nz = 2 (z=0 inner algae, z=1 outer smudges).
    /// </summary>
    public class DirtSurface : MonoBehaviour
    {
        public static readonly Dictionary<int, DirtSurface> Registry = new Dictionary<int, DirtSurface>();
        public static event Action<DirtSurface> OnSurfaceCleaned;

        public int id = -1;
        public string label = "Surface";
        public DirtKind kind = DirtKind.Algae;
        public int nx, ny, nz;
        public byte[] data;
        public Vector3 min, size;
        public bool layered;
        /// <summary>A gravel bed: every stone samples the dirt at its own middle (its UVs hold that point), so it is either
        /// dirty or clean as a whole.</summary>
        public bool stones;
        public long initialSum, sum;
        public long[] layerInit = new long[2], layerSum = new long[2];
        public Renderer rend;
        public bool cleanedFired;

        Texture3D tex;
        bool texDirty;
        MaterialPropertyBlock mpb;
        float highlight;
        /// <summary>Optional: 1 where a voxel can hold dirt (it shades a point of the visible mesh). Voxels in the
        /// air around a prop or deep inside it would count as dirt nobody can see or reach.</summary>
        public byte[] mask;
        int maskCells = -1;
        public int Cells => maskCells;

        /// <summary>Near-done outline: rings what is left per layer once a surface is this clean (relative). Finding dirt is a
        /// skill: without the Eagle Eye perk there is no outline and no glow at all; its second rank shows it much earlier.</summary>
        public static float RevealAt => Meta.I == null || Meta.I.Rank(Perk.EagleEye) <= 0 ? 2f
            : Meta.I.Rank(Perk.EagleEye) >= 2 ? 0.6f
            : 0.88f;

        Vector2 reveal, revealShown;

        public float Clean01 => initialSum <= 0 ? 1f : 1f - (float)sum / initialSum;
        public long LayerSum(int l) => layerSum[l];
        public float LayerClean01(int l) => layerInit[l] <= 0 ? 1f : 1f - (float)layerSum[l] / layerInit[l];
        /// <summary>The rest that wipes itself off (0 = the usual 1-2 %): a craggy wall has corners no brush gets into.</summary>
        public float finish;

        /// <summary>Absolute cleanliness for display (a lightly dirty surface reads ~90%, a filthy one 0%).</summary>
        public float LayerAbsClean01(int l)
        {
            long cells = maskCells > 0 ? maskCells : (long)nx * ny * (layered ? 1 : nz);
            if (cells <= 0) return 1f;
            return 1f - Mathf.Clamp01(layerSum[l] / (cells * 255f) / 0.35f);
        }

        public void Setup(Renderer r, Vector3 min, Vector3 size, int nx, int ny, int nz, bool layered = false)
        {
            rend = r;
            this.min = min;
            this.size = size;
            this.nx = nx;
            this.ny = ny;
            this.nz = nz;
            this.layered = layered;
            data = new byte[nx * ny * nz];
            tex = new Texture3D(nx, ny, nz, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                name = "dirt_" + label };
            mpb = new MaterialPropertyBlock();
            Apply();
        }

        public void Register(int newId)
        {
            if (id >= 0 && Registry.TryGetValue(id, out var cur) && cur == this) Registry.Remove(id);
            id = newId;
            Registry[id] = this;
        }

        void OnDestroy()
        {
            if (id >= 0 && Registry.TryGetValue(id, out var cur) && cur == this) Registry.Remove(id);
            if (tex != null) Destroy(tex);
        }

        int Idx(int x, int y, int z) => (z * ny + y) * nx + x;

        // ------------------------------------------------------------------ generation
        /// <summary>Fill with a procedural dirt pattern. amount 0..1.</summary>
        /// <param name="accumulate">Add the new pattern on top of the existing dirt (daily regrowth) instead of replacing it.</param>
        public void Generate(int seed, float amount, DirtKind k, int layer = -1, bool accumulate = false)
        {
            if (data == null) return;
            kind = k;
            for (int z = 0; z < nz; z++)
            {
                if (layer >= 0 && z != layer) continue;
                bool outer = layered && z == 1;
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        float u = (x + 0.5f) / nx, v = (y + 0.5f) / ny, w = (z + 0.5f) / nz;
                        float val;
                        if (layered && !outer)
                        {
                            // inner algae: blotchy, heavier near the bottom and corners
                            float n = Tex.Fbm(u * 5f * size.x, v * 5f * size.y, seed, 4);
                            float spots = Tex.Fbm(u * 14f * size.x + 7, v * 14f * size.y, seed + 1, 2);
                            float bottom = Mathf.Lerp(0.35f, -0.25f, v);
                            float corner = Mathf.Max(Mathf.SmoothStep(0.1f, 0f, u), Mathf.SmoothStep(0.9f, 1f, u)) * 0.3f;
                            float blob = Mathf.SmoothStep(0.42f, 0.62f, n + bottom * 0.5f + corner);
                            float dots = Mathf.SmoothStep(0.62f, 0.7f, spots) * 0.8f;
                            val = Mathf.Clamp01(Mathf.Max(blob * (0.55f + 0.45f * spots), dots) * amount * 1.25f);
                            if (val < 0.08f) val = 0;
                        }
                        else if (outer)
                        {
                            // fingerprints and smears: sparse spots + diagonal streak
                            float spots = 0;
                            float n = Tex.Fbm(u * 3f * size.x + 11, v * 3f * size.y, seed + 5, 3);
                            float s = Tex.ValueNoise(u * 18f * size.x, v * 18f * size.y, seed + 9);
                            spots = Mathf.SmoothStep(0.55f, 0.75f, n) * (0.5f + 0.5f * s);
                            float streak = Mathf.SmoothStep(0.85f, 1f, Mathf.Sin((u * size.x + v * size.y) * 9f + seed) * 0.5f + 0.5f)
                                * Mathf.SmoothStep(0.5f, 0.7f, n);
                            val = Mathf.Clamp01((spots + streak * 0.7f) * amount * 1.4f);
                            if (val < 0.12f) val = 0;
                        }
                        else
                        {
                            Vector3 p = new Vector3(u * size.x, v * size.y, w * size.z);
                            float n = Tex.Fbm(p.x * 5f + p.z * 3.3f, p.y * 5f + p.z * 1.7f, seed, 4);
                            float baseAmt;
                            switch (k)
                            {
                                case DirtKind.Debris:
                                {
                                    float d = Tex.Fbm(p.x * 9f, p.z * 9f, seed + 3, 3);
                                    baseAmt = Mathf.SmoothStep(0.42f, 0.62f, d) + Mathf.SmoothStep(0.6f, 0.8f, n) * 0.5f;
                                    break;
                                }
                                case DirtKind.Grime:
                                    baseAmt = Mathf.SmoothStep(0.35f, 0.7f, n) + 0.25f;
                                    break;
                                default:
                                    // algae coat: heavier on top
                                    baseAmt = Mathf.SmoothStep(0.3f, 0.65f, n) + v * 0.35f;
                                    break;
                            }
                            val = Mathf.Clamp01(baseAmt * amount);
                            if (val < 0.1f) val = 0;
                        }
                        int idx = Idx(x, y, z);
                        if (mask != null && mask[idx] == 0) val = 0;
                        if (layered && (x == 0 || x == nx - 1)) val = 0; // the edge of the pane, which nothing reaches
                        data[idx] = accumulate ? (byte)Mathf.Min(255, data[idx] + (int)(val * 255f)) : (byte)(val * 255f);
                    }
            }
            Recount(true);
            cleanedFired = sum <= 0;
            Apply();
        }

        static readonly Dictionary<(Mesh, int, int, int), byte[]> maskCache = new Dictionary<(Mesh, int, int, int), byte[]>();

        /// <summary>How far from the wood its leaves get dirty: well inside a brush stroke, less on a small piece.</summary>
        static float LeafReach(Mesh m) => Mathf.Clamp(m.bounds.extents.magnitude * 0.2f, 0.024f, 0.045f);

        /// <summary>Restrict dirt to the voxels that the shader actually reads at the mesh surface, and only where that
        /// surface can be seen (and so reached with a tool) from outside: points sampled densely over all triangles are
        /// splatted into depth maps from 14 directions; a point that is not (nearly) the first surface along any of them
        /// is inside the model or deep in a crack, and holds no dirt. Deterministic, so every peer agrees.</summary>
        public void MaskToMesh(Mesh mesh)
        {
            if (mesh == null || data == null) return;
            var key = (mesh, nx, ny, nz);
            if (!maskCache.TryGetValue(key, out var m))
            {
                double began = LoadProf.Clock;
                m = new byte[nx * ny * nz];
                var verts = mesh.vertices;
                var tris = mesh.triangles;
                float vx = size.x / nx, vy = size.y / ny, vz = size.z / nz;
                float vmin = Mathf.Min(vx, Mathf.Min(vy, vz));
                float step = Mathf.Max(0.0015f, 0.45f * vmin);
                // 1. dense surface samples
                // (thousands of leaves, each smaller than a cell: one sample apiece)
                var pts = new List<Vector3>(4096);
                bool fine = tris.Length > 24000;
                var solid = MeshRay.Solid(mesh, tris); // (what a tool can touch: the wood under the leaves)
                var isSolid = new HashSet<int>(solid ?? new List<int>());
                var touch = new List<Vector3>();
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int first = pts.Count;
                    Vector3 a = verts[tris[t]], b = verts[tris[t + 1]], c = verts[tris[t + 2]];
                    float longest = Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude));
                    int k = fine && longest < step * 2.4f ? 0 : Mathf.Clamp(Mathf.CeilToInt(longest / step), 1, 96);
                    if (k == 0) pts.Add((a + b + c) / 3f);
                    for (int i = 0; i <= k && k > 0; i++)
                        for (int j = 0; j <= k - i; j++)
                            pts.Add(a + (b - a) * ((float)i / k) + (c - a) * ((float)j / k));
                    if (isSolid.Contains(t / 3)) for (int i = first; i < pts.Count; i++) touch.Add(pts[i]);
                }
                // 2. depth maps from 14 directions (6 axes, 8 diagonals)
                var dirs = new List<Vector3>(14);
                for (int ax = 0; ax < 3; ax++) for (int sg = -1; sg <= 1; sg += 2)
                {
                    var d = Vector3.zero;
                    d[ax] = sg;
                    dirs.Add(d);
                }
                for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2) dirs.Add(new Vector3(sx, sy, sz).normalized);
                float px = Mathf.Max(0.002f, vmin * 0.7f);
                float eps = Mathf.Max(0.006f, vmin * 1.3f);
                var b0 = mesh.bounds;
                float ext = b0.extents.magnitude * 2f + px * 2f;
                int res = Mathf.Clamp(Mathf.CeilToInt(ext / px), 8, 160);
                float cell = ext / res;
                var maps = new float[dirs.Count][];
                var us = new Vector3[dirs.Count];
                var vs = new Vector3[dirs.Count];
                for (int di = 0; di < dirs.Count; di++)
                {
                    var d = dirs[di];
                    var u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    us[di] = u;
                    vs[di] = Vector3.Cross(d, u);
                    var map = new float[res * res];
                    for (int i = 0; i < map.Length; i++) map[i] = float.MaxValue;
                    maps[di] = map;
                }
                var cen = b0.center;
                int Pix(int di, Vector3 p, out float depth)
                {
                    var q = p - cen;
                    depth = Vector3.Dot(q, dirs[di]);
                    int ix = Mathf.Clamp(Mathf.FloorToInt(Vector3.Dot(q, us[di]) / cell + res * 0.5f), 0, res - 1);
                    int iy = Mathf.Clamp(Mathf.FloorToInt(Vector3.Dot(q, vs[di]) / cell + res * 0.5f), 0, res - 1);
                    return iy * res + ix;
                }
                // (every direction has a map of its own, every sample is judged by itself: the cores share the work, the result is the
                // same)
                System.Threading.Tasks.Parallel.For(0, dirs.Count, di =>
                {
                    var map = maps[di];
                    for (int i = 0; i < pts.Count; i++)
                    {
                        int pi = Pix(di, pts[i], out float dep);
                        if (dep < map[pi]) map[pi] = dep;
                    }
                });
                var seen = new bool[pts.Count];
                const int Lot = 2048;
                System.Threading.Tasks.Parallel.For(0, (pts.Count + Lot - 1) / Lot, lot =>
                {
                    for (int i = lot * Lot, end = Mathf.Min(pts.Count, i + Lot); i < end; i++)
                        for (int di = 0; di < dirs.Count && !seen[i]; di++)
                        {
                            int pi = Pix(di, pts[i], out float dep);
                            seen[i] = dep <= maps[di][pi] + eps;
                        }
                });
                // 3. mark the trilinear footprint of every visible sample
                for (int n = 0; n < pts.Count; n++)
                {
                    if (!seen[n]) continue;
                    var p = pts[n];
                    float fx = (p.x - min.x) / vx - 0.5f, fy = (p.y - min.y) / vy - 0.5f, fz = (p.z - min.z) / vz - 0.5f;
                    int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy), z0 = Mathf.FloorToInt(fz);
                    for (int dz = 0; dz < 2; dz++)
                    {
                        int z = Mathf.Clamp(z0 + dz, 0, nz - 1);
                        for (int dy = 0; dy < 2; dy++)
                        {
                            int y = Mathf.Clamp(y0 + dy, 0, ny - 1);
                            for (int dx = 0; dx < 2; dx++) m[Idx(Mathf.Clamp(x0 + dx, 0, nx - 1), y, z)] = 1;
                        }
                    }
                }
                // 4. leaves get dirty only as far out as a tool on the wood still reaches: what is beyond could never be cleaned
                if (solid != null)
                {
                    var near = Near(touch, LeafReach(mesh));
                    for (int i = 0; i < m.Length; i++) m[i] &= near[i];
                }
                maskCache[key] = m;
                LoadProf.maskMs += LoadProf.Clock - began;
            }
            mask = m;
            maskCells = 0;
            for (int i = 0; i < m.Length; i++) maskCells += m[i];
            bool changed = false;
            for (int i = 0; i < data.Length; i++) if (m[i] == 0 && data[i] != 0) { data[i] = 0; changed = true; }
            if (changed) { Recount(true); texDirty = true; }
        }

        /// <summary>No dirt where hidden(cell centre in this surface's local space) says nobody can see or reach it (pond
        /// walls behind the rock steps). Deterministic, so every peer agrees; call it before Generate.</summary>
        public void MaskOut(Func<Vector3, bool> hidden)
        {
            if (data == null) return;
            if (mask == null)
            {
                mask = new byte[data.Length];
                for (int i = 0; i < mask.Length; i++) mask[i] = 1;
            }
            int cells = 0;
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        int idx = Idx(x, y, z);
                        if (mask[idx] != 0
                            && hidden(min + Vector3.Scale(size, new Vector3((x + 0.5f) / nx, (y + 0.5f) / ny, (z + 0.5f) / nz))))
                        {
                            mask[idx] = 0;
                            data[idx] = 0;
                        }
                        if (!layered || z == 0) cells += mask[idx];
                    }
            maskCells = cells;
            Recount(true);
            texDirty = true;
        }

        /// <summary>The cells within r of any of these points (this surface's local space).</summary>
        public byte[] Near(List<Vector3> pts, float r)
        {
            var c = new byte[data.Length];
            var done = new HashSet<int>();
            float vx = size.x / nx, vy = size.y / ny, vz = size.z / nz;
            int rx = Mathf.CeilToInt(r / vx), ry = Mathf.CeilToInt(r / vy), rz = Mathf.CeilToInt(r / vz);
            foreach (var p in pts)
            {
                int px = Mathf.Clamp((int)((p.x - min.x) / vx), 0, nx - 1), py = Mathf.Clamp((int)((p.y - min.y) / vy), 0, ny - 1),
                    pz = Mathf.Clamp((int)((p.z - min.z) / vz), 0, nz - 1);
                if (!done.Add(Idx(px, py, pz))) continue;
                for (int z = Mathf.Max(0, pz - rz); z <= Mathf.Min(nz - 1, pz + rz); z++)
                    for (int y = Mathf.Max(0, py - ry); y <= Mathf.Min(ny - 1, py + ry); y++)
                        for (int x = Mathf.Max(0, px - rx); x <= Mathf.Min(nx - 1, px + rx); x++)
                        {
                            float dx = (x - px) * vx, dy = (y - py) * vy, dz = (z - pz) * vz;
                            if (dx * dx + dy * dy + dz * dz <= r * r) c[Idx(x, y, z)] = 1;
                        }
            }
            return c;
        }

        /// <summary>Dirt only in these cells from now on. (A mask of its own: the one from MaskToMesh is shared by all props with this
        /// mesh.)</summary>
        public void Only(byte[] cells)
        {
            if (data == null || cells.Length != data.Length) return;
            var m = new byte[data.Length];
            maskCells = 0;
            for (int i = 0; i < m.Length; i++)
            {
                m[i] = (byte)(cells[i] != 0 && (mask == null || mask[i] != 0) ? 1 : 0);
                maskCells += m[i];
                if (m[i] == 0) data[i] = 0;
            }
            mask = m;
            Recount(true);
            texDirty = true;
        }

        public void Recount(bool asInitial)
        {
            sum = 0;
            layerSum[0] = layerSum[1] = 0;
            for (int z = 0; z < nz; z++)
            {
                long ls = 0;
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++) ls += data[Idx(x, y, z)];
                sum += ls;
                if (layered && z < 2) layerSum[z] = ls; else layerSum[0] += ls;
            }
            if (asInitial)
            {
                initialSum = sum;
                layerInit[0] = layerSum[0];
                layerInit[1] = layerSum[1];
            }
        }

        // ------------------------------------------------------------------ strokes
        /// <summary>Apply a cleaning stroke at local position. Returns the amount removed.</summary>
        public int Stroke(Vector3 local, float radius, int strength, int layer)
        {
            if (data == null) return 0;
            float fx = (local.x - min.x) / size.x * nx - 0.5f;
            float fy = (local.y - min.y) / size.y * ny - 0.5f;
            float fz = (local.z - min.z) / size.z * nz - 0.5f;
            float rx = radius / size.x * nx, ry = radius / size.y * ny, rz = radius / size.z * nz;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(fx - rx)), x1 = Mathf.Min(nx - 1, Mathf.CeilToInt(fx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(fy - ry)), y1 = Mathf.Min(ny - 1, Mathf.CeilToInt(fy + ry));
            int z0, z1;
            if (layered) z0 = z1 = Mathf.Clamp(layer, 0, nz - 1);
            else if (nz <= 2) { z0 = 0; z1 = nz - 1; }
            else { z0 = Mathf.Max(0, Mathf.FloorToInt(fz - rz)); z1 = Mathf.Min(nz - 1, Mathf.CeilToInt(fz + rz)); }
            if (ny <= 2 && !layered) { y0 = 0; y1 = ny - 1; }
            int removed = 0;
            for (int z = z0; z <= z1; z++)
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x - fx) / Mathf.Max(rx, 0.001f);
                        float dy = ny <= 2 && !layered ? 0 : (y - fy) / Mathf.Max(ry, 0.001f);
                        float dz = layered || nz <= 2 ? 0 : (z - fz) / Mathf.Max(rz, 0.001f);
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 > 1f) continue;
                        float fall = 1f - d2 * d2;
                        int sub = Mathf.RoundToInt(strength * fall);
                        if (sub <= 0) continue;
                        int i = Idx(x, y, z);
                        int cur = data[i];
                        if (cur == 0) continue;
                        int nv = cur - sub;
                        if (nv < 6) nv = 0; // no annoying leftovers
                        data[i] = (byte)nv;
                        removed += cur - nv;
                    }
            if (removed > 0)
            {
                sum -= removed;
                int l = layered ? Mathf.Clamp(layer, 0, 1) : 0;
                layerSum[l] -= removed;
                texDirty = true;
                // auto-finish when almost clean
                if (layered)
                {
                    if (layerInit[l] > 0 && layerSum[l] > 0 && layerSum[l] < layerInit[l] * 0.012f) ClearLayer(l);
                }
                else if (initialSum > 0 && sum > 0 && sum < initialSum * (finish > 0 ? finish : mask != null ? 0.025f : 0.012f))
                    ClearLayer(-1); // props: no hunting for the last specks
                if (sum <= 0 && !cleanedFired)
                {
                    cleanedFired = true;
                    OnSurfaceCleaned?.Invoke(this);
                }
            }
            return removed;
        }

        /// <summary>Edge length of a dirt cell (metres, surface space): shorter pushes than this can't move anything.</summary>
        public float CellSize
        {
            get
            {
                float c = Mathf.Min(size.x / nx, layered || ny > 2 ? size.y / ny : 99f);
                return layered || nz <= 2 ? c : Mathf.Min(c, size.z / nz);
            }
        }

        /// <summary>A sponge that is full lifts nothing: it pushes the dirt under it along with the swipe (`delta`), piling it up
        /// where the swipe ends. Dirt is moved, never made or lost, so the surface gets no cleaner. Returns the dirt moved.</summary>
        public int Smear(Vector3 local, Vector3 delta, float radius, int layer)
        {
            if (data == null) return 0;
            int sx = Mathf.RoundToInt(delta.x / size.x * nx), sy = Mathf.RoundToInt(delta.y / size.y * ny),
                sz = Mathf.RoundToInt(delta.z / size.z * nz);
            if (layered || nz <= 2) sz = 0;
            if (ny <= 2 && !layered) sy = 0;
            if (sx == 0 && sy == 0 && sz == 0) return 0;
            float fx = (local.x - min.x) / size.x * nx - 0.5f, fy = (local.y - min.y) / size.y * ny - 0.5f,
                fz = (local.z - min.z) / size.z * nz - 0.5f;
            float rx = Mathf.Max(radius / size.x * nx, 0.001f), ry = Mathf.Max(radius / size.y * ny, 0.001f),
                rz = Mathf.Max(radius / size.z * nz, 0.001f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(fx - rx)), x1 = Mathf.Min(nx - 1, Mathf.CeilToInt(fx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(fy - ry)), y1 = Mathf.Min(ny - 1, Mathf.CeilToInt(fy + ry));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(fz - rz)), z1 = Mathf.Min(nz - 1, Mathf.CeilToInt(fz + rz));
            if (layered) z0 = z1 = Mathf.Clamp(layer, 0, nz - 1);
            else if (nz <= 2) { z0 = 0; z1 = nz - 1; }
            if (ny <= 2 && !layered) { y0 = 0; y1 = ny - 1; }
            int moved = 0;
            // front of the push first: every cell moves into the room the one ahead of it just made, so nothing is ever lost
            for (int iz = z0; iz <= z1; iz++)
                for (int iy = y0; iy <= y1; iy++)
                    for (int ix = x0; ix <= x1; ix++)
                    {
                        int x = sx > 0 ? x0 + x1 - ix : ix, y = sy > 0 ? y0 + y1 - iy : iy, z = sz > 0 ? z0 + z1 - iz : iz;
                        float dx = (x - fx) / rx, dy = ny <= 2 && !layered ? 0 : (y - fy) / ry, dz = layered || nz <= 2 ? 0 : (z - fz) / rz;
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 > 1f) continue;
                        int i = Idx(x, y, z), cur = data[i];
                        if (cur == 0) continue;
                        int tx = x + sx, ty = y + sy, tz = z + sz;
                        if (tx < 0 || ty < 0 || tz < 0 || tx >= nx || ty >= ny || tz >= nz || (layered && (tx == 0 || tx == nx - 1)))
                            continue; // it stays put at the edge
                        int to = Idx(tx, ty, tz);
                        if (mask != null && mask[to] == 0) continue;
                        // most of it comes along, a streak stays behind (every fourth cell drags less: finger-wide streaks)
                        float part = (0.72f - 0.3f * d2) * (((x * 3 + y * 5 + z) & 3) == 0 ? 0.55f : 1f);
                        int take = Mathf.Min(cur < 12 ? cur : Mathf.RoundToInt(cur * part), 255 - data[to]);
                        if (take <= 0) continue;
                        data[i] = (byte)(cur - take);
                        data[to] = (byte)(data[to] + take);
                        moved += take;
                    }
            if (moved > 0) { Recount(false); texDirty = true; }
            return moved;
        }

        /// <summary>Is this world point over the pane (not past its edge)? Always true for things that are not flat panes.</summary>
        public bool Covers(Vector3 world, float margin = 0f)
        {
            if (!layered) return true;
            var l = ToLocal(world);
            return l.x > min.x + margin && l.x < min.x + size.x - margin && l.y > min.y + margin && l.y < min.y + size.y - margin;
        }

        /// <summary>Dirt value (0..255) at a local position.</summary>
        public int SampleAt(Vector3 local, int layer)
        {
            if (data == null) return 0;
            int x = Mathf.Clamp(Mathf.FloorToInt((local.x - min.x) / size.x * nx), 0, nx - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((local.y - min.y) / size.y * ny), 0, ny - 1);
            int z = layered ? Mathf.Clamp(layer, 0, nz - 1) : Mathf.Clamp(Mathf.FloorToInt((local.z - min.z) / size.z * nz), 0, nz - 1);
            if (!layered && nz <= 2)
            {
                int m = 0;
                for (int k = 0; k < nz; k++) m = Mathf.Max(m, data[Idx(x, y, k)]);
                return m;
            }
            return data[Idx(x, y, z)];
        }

        public void ClearLayer(int l)
        {
            for (int z = 0; z < nz; z++)
            {
                if (l >= 0 && layered && z != l) continue;
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++) data[Idx(x, y, z)] = 0;
            }
            Recount(false);
            texDirty = true;
            if (sum <= 0 && !cleanedFired)
            {
                cleanedFired = true;
                OnSurfaceCleaned?.Invoke(this);
            }
        }

        // ------------------------------------------------------------------ snapshot (late join / resync)
        public byte[] Snapshot()
        {
            // simple RLE: (count, value) pairs
            var outp = new List<byte>(data.Length / 4);
            int i = 0;
            while (i < data.Length)
            {
                byte v = data[i];
                int run = 1;
                while (i + run < data.Length && data[i + run] == v && run < 255) run++;
                outp.Add((byte)run);
                outp.Add(v);
                i += run;
            }
            return outp.ToArray();
        }

        public void LoadSnapshot(byte[] rle, long initSum, long init0, long init1)
        {
            int o = 0;
            for (int i = 0; i + 1 < rle.Length && o < data.Length; i += 2)
            {
                int run = rle[i];
                byte v = rle[i + 1];
                for (int k = 0; k < run && o < data.Length; k++) data[o++] = v;
            }
            // (an older save can have dirt where no tool gets to)
            if (mask != null) for (int i = 0; i < data.Length; i++)
                if (mask[i] == 0) data[i] = 0;
            Recount(false);
            initialSum = initSum;
            layerInit[0] = init0;
            layerInit[1] = init1;
            cleanedFired = sum <= 0;
            texDirty = true;
        }

        public uint Checksum()
        {
            uint h = 2166136261;
            for (int i = 0; i < data.Length; i++) { h ^= data[i]; h *= 16777619; }
            return h;
        }

        // ------------------------------------------------------------------ visuals
        public void SetHighlight(float h)
        {
            if (Meta.I == null || Meta.I.Rank(Perk.EagleEye) <= 0) h = 0; // the glow comes with the perk
            if (Mathf.Abs(h - highlight) < 0.01f) return;
            highlight = h;
            Apply();
        }

        void LateUpdate()
        {
            if (texDirty) { texDirty = false; Upload(); }
            // near-done outline: once ~90 % of a layer is gone, ring the rest so the last specks are easy to find
            reveal.x = RevealWanted(layered ? LayerClean01(0) : Clean01, layered ? layerSum[0] : sum, layered ? layerInit[0] : initialSum);
            reveal.y = layered ? RevealWanted(LayerClean01(1), layerSum[1], layerInit[1]) : 0;
            var next = Vector2.MoveTowards(revealShown, reveal, Time.deltaTime * 2.5f);
            if (next != revealShown) { revealShown = next; Apply(); }
        }

        static float RevealWanted(float clean, long left, long init) => init > 0 && left > 0 && clean >= RevealAt ? 1f : 0f;
        public float RevealShown(int l) => l == 1 ? revealShown.y : revealShown.x;

        void Upload()
        {
            if (tex == null) return;
            tex.SetPixelData(data, 0);
            tex.Apply(false);
        }

        public void Apply()
        {
            if (rend == null || mpb == null) return;
            Upload();
            rend.GetPropertyBlock(mpb);
            mpb.SetTexture(Mats._DirtVol, tex);
            mpb.SetVector(Mats._DirtMin, new Vector4(min.x, min.y, min.z, mapper != null ? 1f : 0f));
            // (w: a pane's outermost column never holds dirt, the glass there looks like the column next to it)
            mpb.SetVector(Mats._DirtSize, new Vector4(size.x, size.y, size.z, layered ? 1.5f / nx : 0f));
            mpb.SetFloat(Mats._DirtEnabled, stones ? 2f : 1f);
            mpb.SetFloat(Mats._Highlight, highlight);
            mpb.SetVector(Mats._DirtReveal, new Vector4(revealShown.x, revealShown.y, 0, 0));
            if (!layered)
            {
                Color a, b;
                switch (kind)
                {
                    case DirtKind.Debris: a = new Color(0.36f, 0.27f, 0.16f); b = new Color(0.2f, 0.16f, 0.09f); break;
                    case DirtKind.Grime: a = new Color(0.32f, 0.3f, 0.22f); b = new Color(0.16f, 0.15f, 0.1f); break;
                    case DirtKind.Slime: a = new Color(0.55f, 0.75f, 0.2f); b = new Color(0.3f, 0.5f, 0.1f); break;
                    case DirtKind.Mud: a = new Color(0.42f, 0.3f, 0.2f); b = new Color(0.25f, 0.17f, 0.1f); break;
                    default: a = new Color(0.36f, 0.5f, 0.14f); b = new Color(0.18f, 0.28f, 0.08f); break;
                }
                mpb.SetColor(Mats._DirtColor, a);
                mpb.SetColor(Mats._DirtColor2, b);
            }
            rend.SetPropertyBlock(mpb);
            if (also == null) return;
            if (alsoAt != Vector3.zero) mpb.SetVector(Mats._DirtMin, new Vector4(min.x - alsoAt.x, min.y - alsoAt.y, min.z - alsoAt.z, 0));
            also.SetPropertyBlock(mpb);
            if (alsoAt != Vector3.zero) mpb.SetVector(Mats._DirtMin, new Vector4(min.x, min.y, min.z, mapper != null ? 1f : 0f));
        }

        static readonly int _GlassX = Shader.PropertyToID("_GlassX"), _GlassZ = Shader.PropertyToID("_GlassZ");

        /// <summary>The tank this piece stands in: leaves that would grow through a pane end there (TF_Natural.shader). null =
        /// none.</summary>
        public static void Glass(PropView pv, TankView v)
        {
            var rend = pv.rend;
            var mpb = pv.dirt != null ? pv.dirt.mpb : new MaterialPropertyBlock();
            if (mpb == null) return;
            Vector4 gx = Vector4.zero, gz = Vector4.zero;
            if (v != null && v.spec.shape == 0 && !v.spec.Pond)
            {
                var tr = rend.transform;
                var s = v.spec.size;
                var o = v.transform.InverseTransformPoint(tr.position);
                Vector3 ax = v.transform.InverseTransformVector(tr.right * tr.lossyScale.x),
                    ay = v.transform.InverseTransformVector(tr.up * tr.lossyScale.y),
                    az = v.transform.InverseTransformVector(tr.forward * tr.lossyScale.z);
                float hx = s.x * 0.5f - 0.002f, hz = s.z * 0.5f - 0.002f;
                gx = new Vector4(ax.x, ay.x, az.x, o.x) / hx;
                gz = new Vector4(ax.z, ay.z, az.z, o.z) / hz;
            }
            mpb.SetVector(_GlassX, gx);
            mpb.SetVector(_GlassZ, gz);
            rend.SetPropertyBlock(mpb);
        }

        Renderer also;
        /// <summary>A second renderer that wears the same dirt (the leaves on a backdrop wall, the grass on a floor).</summary>
        public void Also(Renderer r) { also = r; Apply(); }
        /// <summary>The same for a part that moves (a chest's lid): `at` = where its origin is on the model the dirt was made for.</summary>
        public void Also(Renderer r, Vector3 at) { alsoAt = at; Also(r); }
        Vector3 alsoAt;

        /// <summary>Bent glass (shaped tanks): maps a world point to the unrolled pane (x = along the glass).
        /// The mesh's UVs carry the same unrolled coordinate, so the shader samples dirt by UV.</summary>
        public System.Func<Vector3, Vector3> mapper;
        /// <summary>World-space point to local stroke position.</summary>
        public Vector3 ToLocal(Vector3 world) => mapper != null ? mapper(world) : rend.transform.InverseTransformPoint(world);
    }
}

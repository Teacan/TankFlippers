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
        public long initialSum, sum;
        public long[] layerInit = new long[2], layerSum = new long[2];
        public Renderer rend;
        public bool cleanedFired;
        public object owner; // e.g. TankView / PropView

        Texture3D tex;
        bool texDirty;
        MaterialPropertyBlock mpb;
        float highlight;

        public float Clean01 => initialSum <= 0 ? 1f : 1f - (float)sum / initialSum;
        public float LayerClean01(int l) => layerInit[l] <= 0 ? 1f : 1f - (float)layerSum[l] / layerInit[l];
        public bool IsClean => sum <= 0;
        /// <summary>Absolute cleanliness for display (a lightly dirty surface reads ~90%, a filthy one 0%).</summary>
        public float LayerAbsClean01(int l)
        {
            long cells = (long)nx * ny * (layered ? 1 : nz);
            if (cells <= 0) return 1f;
            return 1f - Mathf.Clamp01(layerSum[l] / (cells * 255f) / 0.35f);
        }

        public void Setup(Renderer r, Vector3 min, Vector3 size, int nx, int ny, int nz, bool layered = false)
        {
            rend = r; this.min = min; this.size = size; this.nx = nx; this.ny = ny; this.nz = nz; this.layered = layered;
            data = new byte[nx * ny * nz];
            tex = new Texture3D(nx, ny, nz, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "dirt_" + label };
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
                            float streak = Mathf.SmoothStep(0.85f, 1f, Mathf.Sin((u * size.x + v * size.y) * 9f + seed) * 0.5f + 0.5f) * Mathf.SmoothStep(0.5f, 0.7f, n);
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
                        data[idx] = accumulate ? (byte)Mathf.Min(255, data[idx] + (int)(val * 255f)) : (byte)(val * 255f);
                    }
            }
            Recount(true);
            cleanedFired = sum <= 0;
            Apply();
        }

        public void Recount(bool asInitial)
        {
            sum = 0; layerSum[0] = layerSum[1] = 0;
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
                initialSum = sum; layerInit[0] = layerSum[0]; layerInit[1] = layerSum[1];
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
            if (layered) { z0 = z1 = Mathf.Clamp(layer, 0, nz - 1); }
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
                else if (initialSum > 0 && sum > 0 && sum < initialSum * 0.012f) ClearLayer(-1);
                if (sum <= 0 && !cleanedFired)
                {
                    cleanedFired = true;
                    OnSurfaceCleaned?.Invoke(this);
                }
            }
            return removed;
        }

        /// <summary>Dirt value (0..255) at a local position.</summary>
        public int SampleAt(Vector3 local, int layer)
        {
            if (data == null) return 0;
            int x = Mathf.Clamp(Mathf.FloorToInt((local.x - min.x) / size.x * nx), 0, nx - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((local.y - min.y) / size.y * ny), 0, ny - 1);
            int z = layered ? Mathf.Clamp(layer, 0, nz - 1) : Mathf.Clamp(Mathf.FloorToInt((local.z - min.z) / size.z * nz), 0, nz - 1);
            if (!layered && nz <= 2) { int m = 0; for (int k = 0; k < nz; k++) m = Mathf.Max(m, data[Idx(x, y, k)]); return m; }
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
                outp.Add((byte)run); outp.Add(v);
                i += run;
            }
            return outp.ToArray();
        }

        public void LoadSnapshot(byte[] rle, long initSum, long init0, long init1)
        {
            int o = 0;
            for (int i = 0; i + 1 < rle.Length && o < data.Length; i += 2)
            {
                int run = rle[i]; byte v = rle[i + 1];
                for (int k = 0; k < run && o < data.Length; k++) data[o++] = v;
            }
            Recount(false);
            initialSum = initSum; layerInit[0] = init0; layerInit[1] = init1;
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
            if (Mathf.Abs(h - highlight) < 0.01f) return;
            highlight = h;
            Apply();
        }

        void LateUpdate()
        {
            if (texDirty) { texDirty = false; Upload(); }
        }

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
            mpb.SetVector(Mats._DirtMin, min);
            mpb.SetVector(Mats._DirtSize, size);
            mpb.SetFloat(Mats._DirtEnabled, 1f);
            mpb.SetFloat(Mats._Highlight, highlight);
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
        }

        /// <summary>World-space point to local stroke position.</summary>
        public Vector3 ToLocal(Vector3 world) => rend.transform.InverseTransformPoint(world);
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Trees, bushes, grass, flowers, mushrooms and logs from the Pandazole nature pack (baked by
    /// Editor/TFPackArt into Resources/PackArt/Nature). Without the pack there are our own bushes, toadstools and stumps
    /// (Tools/blender/p_meadow.py), grass, ferns and wild flowers come from <see cref="Meadow"/>, and for the rest the functions return
    /// null / do
    /// nothing and the callers build their procedural plants. Callers hand in a private Random (seeded with one
    /// draw from the shared one), so the town is laid out the same with or without the pack.</summary>
    public static class NatureArt
    {
        // hand-picked from the pack (Tank Flippers > Import Asset Packs, then the "packs" test shows them all)
        static readonly int[] RoundIds = { 17, 18, 19, 20, 21, 27, 28, 29, 30 };   // broadleaf, birch, poplar
        static readonly int[] PineIds = { 1, 2, 3, 4, 23, 24, 26, 37 };
        static readonly int[] PalmIds = { 6, 7, 8, 9, 10, 13 };
        static readonly int[] FancyIds = { 5, 14, 22, 25 };                         // umbrella crowns and a willow
        static readonly int[] FallIds = { 17, 19, 20, 21, 27, 28, 29, 30 };
        static readonly int[] GrassIds = { 1, 2, 3, 4, 5, 6, 15, 16, 17, 18, 19, 20, 21, 29, 30 };
        static readonly int[] TallGrassIds = { 5, 6, 15, 16, 29, 30 };

        public enum Kind { Round, Pine, Palm, Fancy, Fall }

        public static bool Has => PackArt.Get("Tree_28_Spring") != null;

        static List<Mesh> Set(Kind k)
        {
            switch (k)
            {
                case Kind.Pine: return PackArt.Pick("Tree_{0:00}_Spring", PineIds);
                case Kind.Palm: return PackArt.Pick("Tree_{0:00}_Spring", PalmIds);
                case Kind.Fancy: return PackArt.Pick("Tree_{0:00}_Spring", FancyIds);
                case Kind.Fall: return PackArt.Pick("Tree_{0:00}_Fall", FallIds);
                default: return PackArt.Pick("Tree_{0:00}_Spring", RoundIds);
            }
        }

        static readonly Color32 NightTint = new Color32(120, 150, 150, 255);

        /// <summary>A pack tree (origin at the trunk on the ground) or null. `size` scales the pack's own size
        /// (median ≈ 5.4 m); each tree varies ±12 % on top.</summary>
        public static MB Tree(Kind k, System.Random r, bool dark = false, float size = 0.8f)
        {
            var set = Set(k);
            if (set.Count == 0) return null;
            var m = set[r.Next(set.Count)];
            float s = size * (0.88f + (float)r.NextDouble() * 0.24f);
            var mb = new MB();
            mb.Append(m, Matrix4x4.Scale(Vector3.one * s), dark ? NightTint : new Color32(255, 255, 255, 255));
            return mb;
        }

        static List<Mesh> flowers, bushes, mushrooms, logs;

        /// <summary>The pack's flowers that have coloured petals and stand tall enough to see.</summary>
        static List<Mesh> Flowers
        {
            get
            {
                if (flowers != null) return flowers;
                flowers = new List<Mesh>();
                foreach (var m in PackArt.Family("Flower_"))
                {
                    if (m.bounds.size.y < 0.1f) continue;
                    int petals = 0;
                    foreach (var c in m.colors32)
                    {
                        Color.RGBToHSV(c, out float h, out float s, out float v);
                        if (s > 0.3f && v > 0.35f && (h < 0.17f || h > 0.5f)) petals++;
                    }
                    if (petals >= 6) flowers.Add(m);
                }
                return flowers;
            }
        }

        static List<Mesh> Bushes => bushes ?? (bushes = Or(PackArt.Family("Bush_"), "NBushA", "NBushB", "NBushC", "NBushD", "NBushE"));
        static List<Mesh> Mushrooms => mushrooms ?? (mushrooms = Or(PackArt.Family("Mashroom_"), "NToadstools"));
        static List<Mesh> Logs => logs ?? (logs = Or(PackArt.Family("Log_"), "NStump"));

        /// <summary>The pack's models, or without it our own.</summary>
        static List<Mesh> Or(List<Mesh> pack, params string[] own)
        {
            if (pack.Count > 0) return pack;
            var l = new List<Mesh>();
            foreach (var n in own) l.Add(BlendArt.Mesh(n));
            return l;
        }

        /// <summary>A plant and its coarse copy for the distance.</summary>
        static void Both(Locations.Greens g, Mesh m, Vector3 p, float yaw, float size)
        {
            PackArt.Put(g.bush, m, p, yaw, size);
            PackArt.Put(g.far, Coarse(m), p, yaw, size);
        }

        public static void Bush(Locations.Greens g, System.Random r, Vector3 p, float size = 1f)
        {
            var l = Bushes;
            if (l.Count == 0) return;
            var m = l[r.Next(l.Count)];
            float yaw = (float)r.NextDouble() * 360f;
            Both(g, m, p, yaw, size * (0.75f + (float)r.NextDouble() * 0.45f));
        }

        static readonly Dictionary<Mesh, Mesh> coarse = new Dictionary<Mesh, Mesh>();

        /// <summary>The same shape with a fraction of the triangles: all corners in one cell of a coarse grid become one.</summary>
        static Mesh Coarse(Mesh m)
        {
            if (coarse.TryGetValue(m, out var c) && c != null) return c;
            var b = m.bounds;
            float cell = Mathf.Max(b.size.x, b.size.y, b.size.z) / 5f;
            var vs = m.vertices;
            var ns = m.normals;
            var cs = m.colors32;
            var of = new Dictionary<Vector3Int, int>();
            var at = new int[vs.Length];
            var sumV = new List<Vector3>();
            var sumN = new List<Vector3>();
            var sumC = new List<Vector4>();
            var count = new List<int>();
            for (int i = 0; i < vs.Length; i++)
            {
                var q = (vs[i] - b.min) / cell;
                var key = new Vector3Int(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), Mathf.FloorToInt(q.z));
                if (!of.TryGetValue(key, out int k))
                {
                    of[key] = k = sumV.Count;
                    sumV.Add(Vector3.zero);
                    sumN.Add(Vector3.zero);
                    sumC.Add(Vector4.zero);
                    count.Add(0);
                }
                at[i] = k;
                sumV[k] += vs[i];
                sumN[k] += ns[i];
                sumC[k] += (Vector4)(Color)cs[i];
                count[k]++;
            }
            for (int k = 0; k < count.Count; k++)
            {
                sumV[k] /= count[k];
                sumC[k] /= count[k];
                sumN[k] = sumN[k].sqrMagnitude > 1e-6f ? sumN[k].normalized : Vector3.up;
            }
            var tri = new List<int>();
            var had = new HashSet<(int, int, int)>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int x = at[t[i]], y = at[t[i + 1]], z = at[t[i + 2]];
                    if (x == y || y == z || x == z) continue;
                    // (the smallest first: the same triangle always looks the same)
                    var key = x < y && x < z ? (x, y, z) : y < x && y < z ? (y, z, x) : (z, x, y);
                    if (!had.Add(key)) continue;
                    tri.Add(x);
                    tri.Add(y);
                    tri.Add(z);
                }
            }
            c = new Mesh { name = m.name + "_far" };
            c.SetVertices(sumV);
            c.SetNormals(sumN);
            c.SetUVs(0, new Vector2[sumV.Count]);
            c.SetColors(sumC.ConvertAll(x => (Color32)(Color)x));
            c.SetTriangles(tri, 0);
            c.RecalculateBounds();
            coarse[m] = c;
            return c;
        }

        /// <summary>One flower, `size` × its pack size, but never taller than `maxH` (foxgloves would reach the windows).</summary>
        public static void Flower(MB mb, System.Random r, Vector3 p, float size = 1.5f, float maxH = 0.6f)
        {
            var l = Flowers;
            if (l.Count == 0) return;
            var m = l[r.Next(l.Count)];
            float s = size * (0.8f + (float)r.NextDouble() * 0.4f);
            s = Mathf.Min(s, maxH / Mathf.Max(0.05f, m.bounds.size.y));
            PackArt.Put(mb, m, p, (float)r.NextDouble() * 360f, s);
        }

        public static void Mushroom(MB mb, System.Random r, Vector3 p)
        {
            var l = Mushrooms;
            if (l.Count == 0) return;
            PackArt.Put(mb, l[r.Next(l.Count)], p, (float)r.NextDouble() * 360f, 0.7f + (float)r.NextDouble() * 0.6f);
        }

        public static void Log(Locations.Greens g, System.Random r, Vector3 p)
        {
            var l = Logs;
            if (l.Count == 0) return;
            var m = l[r.Next(l.Count)];
            float yaw = (float)r.NextDouble() * 360f;
            Both(g, m, p, yaw, 0.8f + (float)r.NextDouble() * 0.3f);
        }

        public static void GrassClump(MB mb, System.Random r, Vector3 p, bool tall = false)
        {
            var l = PackArt.Pick("Grass_{0:00}", tall ? TallGrassIds : GrassIds);
            if (l.Count == 0) return; // (the meadow does it)
            PackArt.Put(mb, l[r.Next(l.Count)], p, (float)r.NextDouble() * 360f, (tall ? 0.7f : 0.55f) + (float)r.NextDouble() * 0.3f);
        }

        /// <summary>A flower bed's planting: pack flowers in a `len` × `depth` patch (centre `at`, on its soil), or false.</summary>
        public static bool FlowerPatch(MB mb, System.Random r, Vector3 at, float len, float depth, float density = 7f, float maxH = 0.6f)
        {
            if (Flowers.Count == 0) return false;
            int n = Mathf.Max(2, Mathf.RoundToInt(len * depth * density));
            for (int i = 0; i < n; i++)
            {
                var p = at + new Vector3(((float)r.NextDouble() - 0.5f) * len, 0, ((float)r.NextDouble() - 0.5f) * depth);
                Flower(mb, r, p, 1.3f, maxH);
                if (i % 3 == 0) GrassClump(mb, r, p + new Vector3(0.06f, 0, 0.04f));
            }
            return true;
        }

        /// <summary>Lawn grass from the pack: clumps scattered over `area` where `ok` allows (null without the pack).
        /// Lit like everything else (the pack clumps are chunky enough for the outline).</summary>
        public static MB Lawn(System.Random r, Rect area, int count, System.Func<float, float, bool> ok)
        {
            if (PackArt.Pick("Grass_{0:00}", GrassIds).Count == 0) return null;
            var mb = new MB();
            int placed = 0;
            for (int tries = 0; tries < count * 4 && placed < count; tries++)
            {
                float x = area.xMin + (float)r.NextDouble() * area.width, z = area.yMin + (float)r.NextDouble() * area.height;
                if (!ok(x, z)) continue;
                placed++;
                var p = new Vector3(x, 0, z);
                double k = r.NextDouble();
                if (k < 0.07) Flower(mb, r, p, 1.2f);
                else GrassClump(mb, r, p, k > 0.85);
            }
            return mb;
        }
    }
}

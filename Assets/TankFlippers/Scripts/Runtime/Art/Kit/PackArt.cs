using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Models baked from Asset Store packs (Editor/TFPackArt: cars, trees and plants, ship decor) into
    /// vertex-coloured meshes under Resources/PackArt. They are git-ignored (EULA), so every caller has a procedural
    /// fallback. Callers that place things with a shared seed draw the same random numbers either way (one
    /// <c>rng.Next()</c> per object, then a private Random), so peers with and without the packs build the same layout.</summary>
    public static class PackArt
    {
        static Dictionary<string, Mesh> all;
        static readonly Dictionary<string, List<Mesh>> families = new Dictionary<string, List<Mesh>>();
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        static void Load()
        {
            if (all != null) return;
            all = new Dictionary<string, Mesh>();
            if (!Application.isPlaying) return;
            foreach (var m in Resources.LoadAll<Mesh>("PackArt")) all[m.name] = m;
        }

        /// <summary>How many pack meshes this PC has (0 = none imported).</summary>
        public static int Count { get { Load(); return all.Count; } }

        public static Mesh Get(string name) { Load(); return all.TryGetValue(name, out var m) ? m : null; }

        /// <summary>All meshes whose name starts with `prefix` (and contains `has`, if given), sorted by name.</summary>
        public static List<Mesh> Family(string prefix, string has = null)
        {
            string key = prefix + "|" + has;
            if (families.TryGetValue(key, out var l)) return l;
            Load();
            l = new List<Mesh>();
            foreach (var kv in all)
                if (kv.Key.StartsWith(prefix, System.StringComparison.Ordinal) && (has == null || kv.Key.Contains(has))) l.Add(kv.Value);
            l.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            families[key] = l;
            return l;
        }

        /// <summary>Named members of a family that exist on this PC (e.g. hand-picked tree numbers).</summary>
        public static List<Mesh> Pick(string fmt, int[] ids)
        {
            string key = fmt + "#" + string.Join(",", ids);
            if (families.TryGetValue(key, out var l)) return l;
            l = new List<Mesh>();
            foreach (var i in ids)
            {
                var m = Get(string.Format(System.Globalization.CultureInfo.InvariantCulture, fmt, i));
                if (m != null) l.Add(m);
            }
            families[key] = l;
            return l;
        }

        /// <summary>The mesh as a builder (to merge it into a bigger mesh), scaled and turned.</summary>
        public static MB Mb(Mesh m, float scale = 1f, float yaw = 0f)
        {
            var mb = new MB();
            mb.Append(m, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, yaw, 0), Vector3.one * scale), White);
            return mb;
        }

        /// <summary>Appends the mesh into `mb` at a position, yaw and scale.</summary>
        public static void Put(MB mb, Mesh m, Vector3 pos, float yaw, float scale = 1f) =>
            mb.AppendKept(m, Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale), White);
    }
}

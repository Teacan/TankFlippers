using System.Collections.Generic;
using System.Globalization;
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
                var m = Get(string.Format(CultureInfo.InvariantCulture, fmt, i));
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

        // ------------------------------------------------------------------ cars
        public class CarModel
        {
            public string name;
            public Mesh full, body;
            public Mesh[] wheels;
            public Vector3[] wheelPos;
            public float len, wid, hgt, wheelR;
            /// <summary>Taxi, ambulance, police, fire engine, school bus, ice cream van, food truck: keep their livery.</summary>
            public bool special;
            /// <summary>The body paint (most common bright colour), which <see cref="Painted"/> swaps.</summary>
            public Color32 paint;
            public bool hasPaint;
        }

        static List<CarModel> cars;
        static List<CarModel> smallCars, regular, special;
        // the pack's liveried vehicles (by model number); the rest are plain cars that get the town's paint colours
        static readonly HashSet<string> Specials = new HashSet<string> { "Car_03", "Car_07", "Car_09", "Car_10", "Car_11", "Car_12",
            "Car_13" };

        /// <summary>Plain cars of the pack (repainted per car).</summary>
        public static List<CarModel> Regular { get { Split(); return regular; } }
        /// <summary>Taxis, ambulances, police cars, ice cream vans… (rare in traffic and car parks).</summary>
        public static List<CarModel> Special { get { Split(); return special; } }

        static void Split()
        {
            if (regular != null) return;
            regular = new List<CarModel>();
            special = new List<CarModel>();
            foreach (var c in SmallCars) (c.special ? special : regular).Add(c);
            if (regular.Count == 0) regular.AddRange(special);
        }

        /// <summary>A plain car for a parking space or a lane: mostly regular cars in the town's colours, now and then a
        /// liveried one. Deterministic in (a, b). Returns the mesh to draw (full = with wheels).</summary>
        public static CarModel Choose(int a, int b, out Color32? paint)
        {
            paint = null;
            if (SmallCars.Count == 0) return null;
            if (Special.Count > 0 && (a * 7 + b * 3) % 6 == 0) return Special[(a + b) % Special.Count];
            paint = TownArt.CarColors[b % TownArt.CarColors.Length];
            return Regular[(a * 5 + b) % Regular.Count];
        }

        static readonly Dictionary<string, Mesh> painted = new Dictionary<string, Mesh>();

        /// <summary>A copy of `src` (a car's full or body mesh) with its paint swapped for `to` (shading kept).</summary>
        public static Mesh Painted(CarModel cm, Mesh src, Color32? to)
        {
            if (to == null || !cm.hasPaint) return src;
            var t = to.Value;
            string key = src.name + "#" + t.r + "," + t.g + "," + t.b;
            if (painted.TryGetValue(key, out var m)) return m;
            Color.RGBToHSV(cm.paint, out float ph, out float ps, out float pv);
            Color.RGBToHSV(t, out float th, out float ts, out float tv);
            var cols = src.colors32;
            for (int i = 0; i < cols.Length; i++)
            {
                Color.RGBToHSV(cols[i], out float h, out float s, out float v);
                float dh = Mathf.Abs(h - ph);
                dh = Mathf.Min(dh, 1 - dh);
                if (dh > 0.045f || s < ps * 0.6f) continue;
                float k = v / Mathf.Max(0.05f, pv);
                var c = Color.HSVToRGB(th, Mathf.Clamp01(ts * s / Mathf.Max(0.05f, ps)), Mathf.Clamp01(tv * k));
                cols[i] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), cols[i].a);
            }
            m = Object.Instantiate(src);
            m.name = key;
            m.colors32 = cols;
            painted[key] = m;
            return m;
        }

        static void FindPaint(CarModel c)
        {
            var count = new Dictionary<int, int>();
            var cols = c.body.colors32;
            foreach (var col in cols)
            {
                Color.RGBToHSV(col, out float h, out float s, out float v);
                if (s < 0.35f || v < 0.3f) continue;
                int key = col.r << 16 | col.g << 8 | col.b;
                count.TryGetValue(key, out int n);
                count[key] = n + 1;
            }
            int best = -1, bestN = 0;
            foreach (var kv in count) if (kv.Value > bestN) { bestN = kv.Value; best = kv.Key; }
            if (best < 0 || bestN < cols.Length / 12) return;
            c.paint = new Color32((byte)(best >> 16), (byte)(best >> 8), (byte)best, 255);
            c.hasPaint = true;
        }

        /// <summary>The pack's cars that fit a parking space and a lane (no buses).</summary>
        public static List<CarModel> SmallCars
        {
            get
            {
                if (smallCars != null) return smallCars;
                smallCars = new List<CarModel>();
                foreach (var c in Cars) if (c.len <= 5.5f) smallCars.Add(c);
                return smallCars;
            }
        }

        /// <summary>The pack's cars (empty without the vehicle pack): body and wheels apart, so traffic can roll them.</summary>
        public static List<CarModel> Cars
        {
            get
            {
                if (cars != null) return cars;
                cars = new List<CarModel>();
                if (!Application.isPlaying) return cars;
                var txt = Resources.Load<TextAsset>("PackArt/Cars/cars");
                if (txt == null) return cars;
                var inv = CultureInfo.InvariantCulture;
                foreach (var line in txt.text.Split('\n'))
                {
                    var l = line.Trim();
                    if (l.Length == 0 || l[0] == '#') continue;
                    var p = l.Split(' ');
                    if (p.Length < 6) continue;
                    int n = int.Parse(p[5], inv);
                    if (p.Length < 6 + n * 3) continue;
                    var c = new CarModel
                    {
                        name = p[0], full = Get(p[0]), body = Get(p[0] + "_Body"),
                        len = float.Parse(p[1], inv), wid = float.Parse(p[2], inv), hgt = float.Parse(p[3], inv),
                        wheelR = float.Parse(p[4], inv),
                        wheels = new Mesh[n], wheelPos = new Vector3[n]
                    };
                    bool ok = c.full != null && c.body != null;
                    for (int i = 0; i < n; i++)
                    {
                        c.wheels[i] = Get(p[0] + "_W" + i);
                        ok &= c.wheels[i] != null;
                        c.wheelPos[i] = new Vector3(float.Parse(p[6 + i * 3], inv), float.Parse(p[7 + i * 3], inv),
                            float.Parse(p[8 + i * 3], inv));
                    }
                    if (!ok) continue;
                    c.special = Specials.Contains(c.name);
                    FindPaint(c);
                    cars.Add(c);
                }
                return cars;
            }
        }
    }
}

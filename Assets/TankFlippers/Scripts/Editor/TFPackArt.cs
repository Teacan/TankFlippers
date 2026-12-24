using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Art from Asset Store packs the owner bought: the "Vehicle Toon Pack - Volume 1" (traffic and parked cars),
    /// the Pandazole nature pack (trees, bushes, grass, flowers, mushrooms, logs) and, once imported, an ocean pack (ship
    /// decor for the fish tanks). None of them may live in this public repo (Asset Store EULA): whoever owns them imports
    /// them into their own editor and runs Tank Flippers > Import Asset Packs. That bakes every model into a plain
    /// vertex-coloured mesh under Resources/PackArt (git-ignored): the texture colour under each vertex goes into its
    /// colour, so the models use the game's own toon material and outline and look like the rest of the world.
    /// The game finds them with <see cref="PackArt"/> and falls back to its procedural art without them.</summary>
    public static class TFPackArt
    {
        const string Out = "Assets/TankFlippers/Resources/PackArt";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [MenuItem("Tank Flippers/Import Asset Packs (cars, nature, ocean)")]
        public static void Import() => Bake(false);

        public static void Bake(bool quiet)
        {
            var rep = new List<string>();
            Directory.CreateDirectory(Out);
            Cars(rep);
            Nature(rep);
            Ocean(rep);
            TFPandazole.Quiet = quiet;
            try { TFPandazole.Import(); } finally { TFPandazole.Quiet = false; }
            File.WriteAllText(StampPath, Stamp());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TFPackArt]\n" + string.Join("\n", rep));
            if (!Application.isBatchMode && !quiet)
                EditorUtility.DisplayDialog("Asset packs",
                    string.Join("\n", rep.Take(40)) + "\n\nThese files stay on this PC (git-ignored). Build the game to use them.", "OK");
        }

        // ------------------------------------------------------------------ automatic bake
        /// <summary>Bump when the bake changes, so every editor with the packs bakes again once.</summary>
        const int BakeVersion = 3;
        static string StampPath => Out + "/bake.txt";

        static bool HasFolder(string part) =>
            Directory.GetDirectories("Assets").Any(d => Path.GetFileName(d).IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Which packs this editor has and which bake made the art: when it differs from the stamp the art is stale.</summary>
        static string Stamp() => "v" + BakeVersion + " cars=" + HasFolder("VEHICLE TOON") + " nature=" + HasFolder("Pandazole") + " ocean="
            + (OceanPrefabs().Count > 0);

        /// <summary>Opening the project (or importing a pack) bakes the packs by itself, so nobody has to find the menu.</summary>
        [InitializeOnLoadMethod]
        static void AutoBake()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    return;
                bool any = HasFolder("VEHICLE TOON") || HasFolder("Pandazole") || OceanPrefabs().Count > 0;
                string old = File.Exists(StampPath) ? File.ReadAllText(StampPath).Trim() : "";
                if (!any && old.Length == 0) return;
                if (old == Stamp()) return;
                Debug.Log("[TFPackArt] asset packs changed (" + (old.Length == 0 ? "first bake" : old) + " -> " + Stamp()
                    + "): baking them into the game's look");
                try
                {
                    EditorUtility.DisplayProgressBar("Tank Flippers", "Baking the Asset Store packs into the game's toon look...", 0.5f);
                    Bake(quiet: true);
                }
                finally { EditorUtility.ClearProgressBar(); }
            };
        }

        [MenuItem("Tank Flippers/Remove Asset Pack Art")]
        public static void Remove()
        {
            AssetDatabase.DeleteAsset(Out);
            Debug.Log("[TFPackArt] removed; the procedural art is back");
        }

        // ------------------------------------------------------------------ geometry
        class Geo
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Color32> c = new List<Color32>();
            public int Count => v.Count;

            public void Add(Geo o)
            {
                v.AddRange(o.v);
                n.AddRange(o.n);
                c.AddRange(o.c);
            }

            public Bounds Bounds()
            {
                var b = new Bounds(v.Count > 0 ? v[0] : Vector3.zero, Vector3.zero);
                foreach (var p in v) b.Encapsulate(p);
                return b;
            }

            public Geo Moved(Matrix4x4 m)
            {
                var g = new Geo();
                var nm = m.inverse.transpose;
                bool flip = m.determinant < 0;
                for (int i = 0; i < v.Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int j = flip ? i + (k == 0 ? 0 : 3 - k) : i + k;
                        g.v.Add(m.MultiplyPoint3x4(v[j]));
                        g.n.Add(nm.MultiplyVector(n[j]).normalized);
                        g.c.Add(c[j]);
                    }
                return g;
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetColors(c);
                var t = new int[v.Count];
                for (int i = 0; i < t.Length; i++) t[i] = i;
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static readonly Dictionary<Texture2D, (Color[] px, int w, int h)> pixelCache =
            new Dictionary<Texture2D, (Color[] px, int w, int h)>();

        /// <summary>The prefab's LOD0 meshes (those `take` accepts) in prefab-root space, one vertex per triangle corner.
        /// `faceColour`: one texture sample per triangle (palette textures, where a corner may sit on a swatch edge);
        /// otherwise per corner (gradient atlases).</summary>
        static Geo Gather(GameObject prefab, Func<MeshFilter, bool> take, bool faceColour)
        {
            var g = new Geo();
            if (prefab == null) return g;
            var root = prefab.transform;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || Skip(mf) || (take != null && !take(mf))) continue;
                var mesh = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr != null && !mr.enabled) continue;
                var mats = mr != null ? mr.sharedMaterials : new Material[0];
                var toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var nm = toRoot.inverse.transpose;
                bool flip = toRoot.determinant < 0;
                var v = mesh.vertices;
                var nn = mesh.normals;
                var uv = mesh.uv;
                var vc = mesh.colors;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < mats.Length ? mats[s] : (mats.Length > 0 ? mats[mats.Length - 1] : null);
                    Texture2D tex = null;
                    Color tint = Color.white;
                    if (mat != null)
                    {
                        if (mat.HasProperty("_BaseMap")) tex = mat.GetTexture("_BaseMap") as Texture2D;
                        if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex") as Texture2D;
                        if (mat.HasProperty("_BaseColor")) tint = mat.GetColor("_BaseColor");
                        else if (mat.HasProperty("_Color")) tint = mat.GetColor("_Color");
                    }
                    (Color[] px, int w, int h) pix = default;
                    if (tex != null && !pixelCache.TryGetValue(tex, out pix))
                    {
                        pix = Pixels(tex);
                        pixelCache[tex] = pix;
                    }
                    Color Sample(Vector2 u)
                    {
                        if (pix.px == null) return Color.white;
                        int x = Mathf.Clamp((int)(Mathf.Repeat(u.x, 1f) * pix.w), 0, pix.w - 1),
                            y = Mathf.Clamp((int)(Mathf.Repeat(u.y, 1f) * pix.h), 0, pix.h - 1);
                        return pix.px[y * pix.w + x];
                    }
                    var idx = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        Color face = tint;
                        if (faceColour && uv.Length == v.Length) face *= Sample((uv[idx[i]] + uv[idx[i + 1]] + uv[idx[i + 2]]) / 3f);
                        for (int k = 0; k < 3; k++)
                        {
                            int kk = flip ? (k == 0 ? 0 : 3 - k) : k;
                            int vi = idx[i + kk];
                            g.v.Add(toRoot.MultiplyPoint3x4(v[vi]));
                            g.n.Add(nn.Length > vi ? nm.MultiplyVector(nn[vi]).normalized : Vector3.up);
                            Color c = faceColour ? face : tint * (uv.Length > vi ? Sample(uv[vi]) : Color.white);
                            if (vc != null && vc.Length == v.Length) c *= vc[vi];
                            c.a = 1f;
                            g.c.Add(c);
                        }
                    }
                }
            }
            return g;
        }

        static bool Skip(MeshFilter mf)
        {
            string n = mf.gameObject.name.ToLowerInvariant();
            return n.Contains("lod1") || n.Contains("lod2") || n.Contains("lod3") || n.Contains("collider") || n.Contains("shadow");
        }

        static (Color[] px, int w, int h) Pixels(Texture2D tex)
        {
            if (tex.isReadable) return (tex.GetPixels(), tex.width, tex.height);
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
            if (ti != null && !ti.isReadable)
            {
                ti.isReadable = true;
                ti.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(tex));
                if (tex != null && tex.isReadable) return (tex.GetPixels(), tex.width, tex.height);
            }
            int w = tex.width, h = tex.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t2 = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t2.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t2.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t2.GetPixels();
            UnityEngine.Object.DestroyImmediate(t2);
            return (px, w, h);
        }

        /// <summary>A touch more saturation and a lighter shadow end, like the game's own palette (bright, chalky toon).</summary>
        static void Stylise(Geo g, float sat, float lift)
        {
            for (int i = 0; i < g.c.Count; i++)
            {
                Color c = g.c[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                s = Mathf.Clamp01(s * sat);
                v = Mathf.Clamp01(v + (1f - v) * lift);
                var o = Color.HSVToRGB(h, s, v);
                o.a = 1f;
                g.c[i] = o;
            }
        }

        static void Save(Mesh m, string folder, string name)
        {
            string dir = Out + "/" + folder;
            Directory.CreateDirectory(dir);
            string path = dir + "/" + name + ".asset";
            m.name = name;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }

        static List<string> Prefabs(string pathPart) => AssetDatabase.FindAssets("t:Prefab")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.IndexOf(pathPart, StringComparison.OrdinalIgnoreCase) >= 0 && !p.StartsWith(Out))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        static float Median(List<float> l)
        {
            if (l.Count == 0) return 0;
            var s = l.OrderBy(x => x).ToList();
            return s[s.Count / 2];
        }

        // ------------------------------------------------------------------ cars
        static bool IsWheel(MeshFilter mf)
        {
            string n = mf.gameObject.name;
            var p = mf.transform.parent;
            return (n.Length >= 3 && n[0] == 'W' && (n[1] == 'F' || n[1] == 'R'))
                || (p != null && p.name.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        static void Cars(List<string> rep)
        {
            var list = Prefabs("VEHICLE TOON PACK")
                .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith("CAR", StringComparison.OrdinalIgnoreCase)).ToList();
            if (list.Count == 0) { rep.Add("vehicle pack: not imported (keeps the procedural cars)"); return; }
            var cars = new List<(string name, Geo body, Geo[] wheels)>();
            foreach (var p in list)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                var body = Gather(prefab, mf => !IsWheel(mf), true);
                // every wheel on its own (trucks have six), front ones first
                var names = prefab.GetComponentsInChildren<MeshFilter>(true).Where(IsWheel).Select(mf => mf.gameObject.name).Distinct()
                    .OrderBy(n => n.Length > 1 && n[1] == 'F' ? 0 : 1).ThenBy(n => n, StringComparer.Ordinal).ToList();
                var wheels = names.Select(wn => Gather(prefab, mf => mf.gameObject.name == wn, true)).ToArray();
                var front = names.Select((n, i) => (n, i)).Where(x => x.n.Length > 1 && x.n[1] == 'F').Select(x => x.i).ToList();
                var rear = names.Select((n, i) => (n, i)).Where(x => x.n.Length > 1 && x.n[1] == 'R').Select(x => x.i).ToList();
                if (body.Count == 0 || wheels.Length < 4 || wheels.Any(w => w.Count == 0) || front.Count == 0 || rear.Count == 0)
                {
                    rep.Add(Path.GetFileName(p) + ": unexpected layout, skipped");
                    continue;
                }
                // front = +z: the pack's front wheels may sit on either end
                float fz = front.Average(i => wheels[i].Bounds().center.z), rz = rear.Average(i => wheels[i].Bounds().center.z);
                if (fz < rz)
                {
                    var turn = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
                    body = body.Moved(turn);
                    for (int i = 0; i < wheels.Length; i++) wheels[i] = wheels[i].Moved(turn);
                }
                string num = new string(Path.GetFileNameWithoutExtension(p).Where(char.IsDigit).ToArray());
                cars.Add(("Car_" + num.PadLeft(2, '0'), body, wheels));
            }
            if (cars.Count == 0) return;
            // one scale for the whole pack (a food truck stays bigger than a hatchback): the median car is CarWidth wide.
            // The toon bodies are short and chunky; they get a little longer (wheels stay round, they only move apart).
            float s = CarWidth / Median(cars.Select(c => c.body.Bounds().size.x).ToList());
            var info = new StringBuilder();
            info.AppendLine("# name length width height wheelRadius wheelCount | wheel centres (x y z)...   (generated by TFPackArt)");
            foreach (var (name, body0, wheels0) in cars)
            {
                var bb = body0.Bounds();
                float floor = wheels0.Min(w => w.Bounds().min.y);
                var m = Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Translate(new Vector3(-bb.center.x, -floor, -bb.center.z));
                var stretch = Matrix4x4.Scale(new Vector3(1, 1, CarStretch));
                var body = body0.Moved(stretch * m);
                Stylise(body, 1.08f, 0.04f);
                var full = new Geo();
                full.Add(body);
                var centres = new Vector3[wheels0.Length];
                float rad = 0;
                for (int i = 0; i < wheels0.Length; i++)
                {
                    var w = wheels0[i].Moved(m);
                    var wb = w.Bounds();
                    var c = wb.center;
                    c.z *= CarStretch;
                    w = w.Moved(Matrix4x4.Translate(new Vector3(0, 0, c.z - wb.center.z)));
                    Stylise(w, 1f, 0.02f);
                    full.Add(w);
                    centres[i] = c;
                    rad = Mathf.Max(rad, wb.extents.y);
                    Save(w.Moved(Matrix4x4.Translate(-c)).ToMesh(name + "_W" + i), "Cars", name + "_W" + i);
                }
                Save(body.ToMesh(name + "_Body"), "Cars", name + "_Body");
                Save(full.ToMesh(name), "Cars", name);
                var fb = full.Bounds();
                info.Append(name).Append(' ').Append(F(fb.size.z)).Append(' ').Append(F(fb.size.x)).Append(' ').Append(F(fb.size.y))
                    .Append(' ').Append(F(rad)).Append(' ').Append(centres.Length);
                foreach (var c in centres) info.Append(' ').Append(F(c.x)).Append(' ').Append(F(c.y)).Append(' ').Append(F(c.z));
                info.AppendLine();
                rep.Add(name + ": " + F(fb.size.z) + " x " + F(fb.size.x) + " x " + F(fb.size.y) + " m, " + centres.Length + " wheels, "
                    + full.Count + " verts");
            }
            File.WriteAllText(Out + "/Cars/cars.txt", info.ToString());
            AssetDatabase.ImportAsset(Out + "/Cars/cars.txt");
        }

        const float CarWidth = 1.9f, CarStretch = 1.12f;

        static string F(float f) => f.ToString("0.###", Inv);

        // ------------------------------------------------------------------ nature
        // family prefix, file filter, median target height (m; 0 = use the tree scale so the pack keeps its proportions)
        static readonly (string prefix, string must, float target)[] NatureFams =
        {
            ("Tree_", "_Spring", 5.4f),
            ("Tree_", "_Fall", 0f),
            ("Bush_", null, 1.05f),
            ("Grass_", null, 0.42f),
            ("Flower_", null, 0.38f),
            ("Mashroom_", null, 0.3f),
            ("Log_", null, 0f),
            ("TreeTrunk_", null, 0f),
            ("Foliage_", null, 0.55f),
            ("Plant_", null, 0.8f),
            ("Stick", null, 0f),
        };

        static void Nature(List<string> rep)
        {
            var all = Prefabs("Pandazole").Where(p => p.IndexOf("/Prefabs/", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (all.Count == 0)
            {
                rep.Add("nature pack: not imported (keeps the procedural trees and plants)");
                return;
            }
            float treeScale = 1f;
            int total = 0;
            long verts = 0;
            foreach (var (prefix, must, target) in NatureFams)
            {
                var files = all.Where(p =>
                {
                    string f = Path.GetFileNameWithoutExtension(p);
                    if (!f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
                    if (prefix == "Tree_" && f.StartsWith("TreeTrunk", StringComparison.OrdinalIgnoreCase)) return false;
                    return must == null || f.EndsWith(must, StringComparison.OrdinalIgnoreCase);
                }).ToList();
                if (files.Count == 0) continue;
                var geos =
                    files.Select(
                        p => (Path.GetFileNameWithoutExtension(p), Gather(AssetDatabase.LoadAssetAtPath<GameObject>(p), null, false)))
                        .Where(x => x.Item2.Count > 0).ToList();
                float nativeH = Median(geos.Select(x => x.Item2.Bounds().size.y).ToList());
                float s = target > 0 ? target / Mathf.Max(nativeH, 1e-4f) : treeScale;
                if (prefix == "Tree_" && must == "_Spring") treeScale = s;
                var heights = new List<float>();
                foreach (var (name, g0) in geos)
                {
                    var b = g0.Bounds();
                    if (b.size.y * s < 0.03f) continue; // flat leaf decals: they'd flicker on the ground
                    // origin: the prefab pivot in x/z (the trunk), the lowest point on the ground
                    var g = g0.Moved(Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Translate(new Vector3(0, -b.min.y, 0)));
                    Stylise(g, 1.06f, 0.03f);
                    Save(g.ToMesh(name), "Nature", name);
                    heights.Add(b.size.y * s);
                    total++;
                    verts += g.Count;
                }
                rep.Add(prefix + (must ?? "") + ": " + geos.Count + " models, height " + F(heights.Min()) + "-" + F(heights.Max())
                    + " m (median " + F(Median(heights)) + "), native median " + F(nativeH) + ", ~" + (verts / Math.Max(1, total))
                    + " verts each so far");
            }
            rep.Add("nature: " + total + " models baked");
        }

        // ------------------------------------------------------------------ ocean (decor for the fish tanks)
        // words that mark a prefab as part of an ocean / ship pack (any Asset Store folder but the two above)
        static readonly string[] OceanWords = { "ocean", "sea", "ship", "boat", "pirate", "marine", "underwater", "nautic", "sail",
            "galleon", "wreck", "island", "beach" };
        // which decor each pack model becomes. size 0: it replaces a procedural model and is fitted evenly into that
        // model's bounds (turned 90 degrees if that fits better). size > 0: its own decor item, its longest side = size (m),
        // small enough for a standard tank. The procedural fallbacks in PropArt have about the same proportions.
        static readonly (PM m, string prefab, float size)[] OceanItems =
        {
            (PM.ShipWreck, "CrashedShip", 0), (PM.TreasureChest, "Chest", 0), (PM.Anemone, "Anemone", 0),
            (PM.PirateShip, "PirateShip", 0.32f), (PM.Submarine, "Submarine", 0.22f), (PM.SeaMine, "SeaMine", 0.2f),
            (PM.SeaBase, "UnderwaterBase", 0.3f), (PM.OldChest, "ChestOld", 0.125f), (PM.Rowboat, "SmallBoat", 0.26f),
            (PM.Buoy, "Buoy", 0.16f), (PM.ReefCoral, "Coral", 0.26f), (PM.CoralSprig, "SmallCoral", 0.14f),
            (PM.SeaGrass, "LongPlant", 0.24f),
        };
        // older ocean packs without those names: words in the prefab name, fitted into these models
        static readonly (PM m, string[] words)[] OceanMap =
        {
            (PM.ShipWreck, new[] { "ship", "boat", "galleon", "wreck", "sail" }),
            (PM.TreasureChest, new[] { "chest", "treasure" }),
            (PM.Lighthouse, new[] { "lighthouse" }),
            (PM.Diver, new[] { "diver" }),
        };

        public static List<string> OceanPrefabs() => AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.StartsWith("Assets/") && !p.StartsWith("Assets/TankFlippers")
                && p.IndexOf("Pandazole", StringComparison.OrdinalIgnoreCase) < 0
                && p.IndexOf("VEHICLE TOON", StringComparison.OrdinalIgnoreCase) < 0
                && p.IndexOf("TextMesh Pro", StringComparison.OrdinalIgnoreCase) < 0
                && OceanWords.Any(w => p.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();

        static void Ocean(List<string> rep)
        {
            var all = OceanPrefabs();
            if (all.Count == 0) { rep.Add("ocean pack: not imported (the procedural ocean decor stays)"); return; }
            // every model, shrunk to fit a tank (at most 0.32 m), for the "packs" gallery
            var geos = new Dictionary<string, Geo>();
            foreach (var p in all)
            {
                var g = Gather(AssetDatabase.LoadAssetAtPath<GameObject>(p), null, true);
                if (g.Count == 0 || g.Count > 200000) continue;
                geos[p] = g;
                var b = g.Bounds();
                float s = 0.32f / Mathf.Max(0.001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                var fitted =
                    g.Moved(Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z)));
                Stylise(fitted, 1.08f, 0.04f);
                string name = "Ocean_" + new string(Path.GetFileNameWithoutExtension(p).Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')
                    .ToArray());
                Save(fitted.ToMesh(name), "Ocean", name);
            }
            rep.Add("ocean pack: " + geos.Count + " models (PackArt/Ocean)");
            var done = new HashSet<PM>();
            string Find(Func<string, bool> ok) => geos.Keys.Where(p => ok(Path.GetFileNameWithoutExtension(p)))
                .OrderByDescending(p => geos[p].Count).FirstOrDefault();
            foreach (var (m, prefab, size) in OceanItems)
            {
                string pick = Find(n => n.Equals(prefab, StringComparison.OrdinalIgnoreCase));
                if (pick == null) continue;
                if (size > 0) { SaveSized(m, geos[pick], size); rep.Add(m + " <- " + prefab + " (" + F(size) + " m)"); }
                else rep.Add(m + " <- " + prefab + " (scaled x" + F(SaveFitted(m, geos[pick])) + " to fit the tank)");
                done.Add(m);
            }
            foreach (var (m, words) in OceanMap)
            {
                if (done.Contains(m)) continue;
                string pick = Find(n => words.Any(w => n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0));
                if (pick == null) continue;
                rep.Add(m + " <- " + Path.GetFileNameWithoutExtension(pick) + " (scaled x" + F(SaveFitted(m, geos[pick]))
                    + " to fit the tank)");
            }
        }

        /// <summary>Its own decor item: longest side = size, standing on y = 0, centred in x/z.</summary>
        static void SaveSized(PM m, Geo g, float size)
        {
            var b = g.Bounds();
            float s = size / Mathf.Max(1e-4f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            var fitted = g.Moved(Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z)));
            Stylise(fitted, 1.08f, 0.04f);
            Save(fitted.ToMesh(m.ToString()), "Props", m.ToString());
        }

        /// <summary>Replaces a procedural model: scaled evenly into its bounds (so colliders and dirt stay the same for
        /// players without the pack). Returns the scale.</summary>
        static float SaveFitted(PM m, Geo g)
        {
            var fit = PropArt.Get(m).bounds;
            var b = g.Bounds();
            // turn it 90 degrees if its long side then lines up with the box's
            if ((b.size.x > b.size.z) != (fit.size.x > fit.size.z))
            {
                g = g.Moved(Matrix4x4.Rotate(Quaternion.Euler(0, 90, 0)));
                b = g.Bounds();
            }
            float s = Mathf.Min(fit.size.x / Mathf.Max(1e-4f, b.size.x),
                Mathf.Min(fit.size.y / Mathf.Max(1e-4f, b.size.y), fit.size.z / Mathf.Max(1e-4f, b.size.z)));
            var fitted =
                g.Moved(Matrix4x4.Translate(new Vector3(fit.center.x, fit.min.y, fit.center.z)) * Matrix4x4.Scale(Vector3.one * s)
                    * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z)));
            Stylise(fitted, 1.08f, 0.04f);
            var mesh = fitted.ToMesh(m.ToString());
            mesh.bounds = fit;
            Save(mesh, "Props", m.ToString());
            return s;
        }
    }
}

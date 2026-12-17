using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Optional art from the free "Pandazole Nature Environment Low Poly Pack" (Unity Asset Store).
    /// The pack can't live in this public repo (Asset Store EULA), so it is never committed: whoever has it imports it
    /// in their own editor (Package Manager > My Assets) and runs Tank Flippers > Import Pandazole Decor. This bakes the
    /// matching corals, crystals, gem nodes, rocks and bones into vertex-coloured meshes under
    /// Resources/Pandazole (git-ignored), and PropArt.Get uses them instead of the procedural models.
    /// Every baked mesh is fitted to the exact bounds of the procedural model it replaces, so colliders and prop dirt
    /// stay the same for players who don't have the pack (co-op stays in sync).</summary>
    public static class TFPandazole
    {
        const string OutDir = "Assets/TankFlippers/Resources/Pandazole";

        // which prefabs (by file name keywords, first match wins) replace which model
        static readonly (PM m, string[] keys)[] Map =
        {
            (PM.Geode, new[] { "geode", "amethyst" }),
            (PM.CrystalCluster, new[] { "crystal" }),
            (PM.QuartzSpire, new[] { "quartz", "crystal" }),
            (PM.MineralRock, new[] { "gem", "mineral", "ore", "node" }),
            (PM.TableCoral, new[] { "coral" }),
            (PM.TubeCoral, new[] { "coral" }),
            (PM.PillarRocks, new[] { "pillar", "column", "cliff" }),
            (PM.MossyBoulder, new[] { "boulder", "rock", "stone" }),
            (PM.WhaleBones, new[] { "rib", "skeleton", "bone" }),
        };

        [MenuItem("Tank Flippers/Import Pandazole Decor")]
        public static void Import()
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.IndexOf("pandazole", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (prefabs.Count == 0)
            {
                Debug.Log("[TFPandazole] pack not found (no prefab path contains \"Pandazole\")");
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Pandazole pack not found",
                    "No prefabs with \"Pandazole\" in their path. Get the free pack in the Asset Store (Add to My Assets), then import it in Window > Package Manager > My Assets, and run this again.", "OK");
                return;
            }
            Directory.CreateDirectory(OutDir);
            var used = new HashSet<string>();
            var report = new List<string>();
            foreach (var (m, keys) in Map)
            {
                string pick = null;
                foreach (var k in keys)
                {
                    pick = prefabs.FirstOrDefault(p => !used.Contains(p) && Path.GetFileNameWithoutExtension(p).IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (pick != null) break;
                }
                if (pick == null) { report.Add(m + ": no match (keeps the procedural model)"); continue; }
                used.Add(pick);
                var mesh = Bake(AssetDatabase.LoadAssetAtPath<GameObject>(pick), PropArt.Get(m).bounds);
                if (mesh == null) { report.Add(m + ": " + pick + " has no mesh"); continue; }
                mesh.name = m.ToString();
                string outPath = OutDir + "/" + m + ".asset";
                AssetDatabase.DeleteAsset(outPath);
                AssetDatabase.CreateAsset(mesh, outPath);
                report.Add(m + " <- " + pick + " (" + mesh.vertexCount + " verts)");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[TFPandazole]\n" + string.Join("\n", report));
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Pandazole decor", string.Join("\n", report) + "\n\nThese files stay on this PC (git-ignored). Build the game to use them.", "OK");
        }

        [MenuItem("Tank Flippers/Remove Pandazole Decor")]
        public static void Remove()
        {
            AssetDatabase.DeleteAsset(OutDir);
            Debug.Log("[TFPandazole] removed; the procedural models are back");
        }

        /// <summary>All LOD0 meshes of the prefab in one mesh, the atlas colour under each vertex baked into its colour,
        /// stretched to fit `fit` exactly (same size, same floor, same centre).</summary>
        static Mesh Bake(GameObject prefab, Bounds fit)
        {
            if (prefab == null) return null;
            var root = prefab.transform;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var cols = new List<Color32>(); var tris = new List<int>();
            var pixelCache = new Dictionary<Texture2D, (Color[] px, int w, int h)>();
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                string n = mf.gameObject.name.ToLowerInvariant();
                if (n.Contains("lod1") || n.Contains("lod2") || n.Contains("lod3") || n.Contains("collider")) continue;
                var mesh = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                var mats = mr != null ? mr.sharedMaterials : new Material[0];
                var toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var v = mesh.vertices; var nn = mesh.normals; var uv = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < mats.Length ? mats[s] : (mats.Length > 0 ? mats[mats.Length - 1] : null);
                    Texture2D tex = null; Color tint = Color.white;
                    if (mat != null)
                    {
                        if (mat.HasProperty("_BaseMap")) tex = mat.GetTexture("_BaseMap") as Texture2D;
                        if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex") as Texture2D;
                        if (mat.HasProperty("_BaseColor")) tint = mat.GetColor("_BaseColor");
                        else if (mat.HasProperty("_Color")) tint = mat.GetColor("_Color");
                    }
                    (Color[] px, int w, int h) pix = default;
                    if (tex != null && !pixelCache.TryGetValue(tex, out pix)) { pix = Pixels(tex); pixelCache[tex] = pix; }
                    // one vertex per triangle corner: low poly flat colours don't blur across faces
                    var idx = mesh.GetTriangles(s);
                    for (int i = 0; i < idx.Length; i++)
                    {
                        int k = idx[i];
                        verts.Add(toRoot.MultiplyPoint3x4(v[k]));
                        norms.Add(nn.Length > k ? toRoot.MultiplyVector(nn[k]).normalized : Vector3.up);
                        Color c = tint;
                        if (pix.px != null && uv.Length > k)
                        {
                            var u = uv[k];
                            int x = Mathf.Clamp((int)(Mathf.Repeat(u.x, 1f) * pix.w), 0, pix.w - 1), y = Mathf.Clamp((int)(Mathf.Repeat(u.y, 1f) * pix.h), 0, pix.h - 1);
                            c *= pix.px[y * pix.w + x];
                        }
                        c.a = 1f;
                        cols.Add(c);
                        tris.Add(verts.Count - 1);
                    }
                }
            }
            if (verts.Count == 0) return null;
            // fit to the procedural model's bounds
            var b = new Bounds(verts[0], Vector3.zero);
            foreach (var p in verts) b.Encapsulate(p);
            var sc = new Vector3(Div(fit.size.x, b.size.x), Div(fit.size.y, b.size.y), Div(fit.size.z, b.size.z));
            for (int i = 0; i < verts.Count; i++)
            {
                var p = verts[i] - b.center;
                verts[i] = new Vector3(p.x * sc.x, p.y * sc.y, p.z * sc.z) + fit.center;
                var n = norms[i];
                norms[i] = new Vector3(Div(n.x, sc.x), Div(n.y, sc.y), Div(n.z, sc.z)).normalized;
            }
            var outMesh = new Mesh { indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            outMesh.SetVertices(verts); outMesh.SetNormals(norms); outMesh.SetColors(cols); outMesh.SetTriangles(tris, 0);
            outMesh.RecalculateBounds();
            outMesh.bounds = fit;
            return outMesh;
        }

        static float Div(float a, float b) => Mathf.Abs(b) > 1e-6f ? a / b : 1f;

        static (Color[] px, int w, int h) Pixels(Texture2D tex)
        {
            if (tex.isReadable) return (tex.GetPixels(), tex.width, tex.height);
            // make the atlas readable (an import setting of the local pack, never committed)
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
            if (ti != null && !ti.isReadable)
            {
                ti.isReadable = true; ti.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(tex));
                if (tex != null && tex.isReadable) return (tex.GetPixels(), tex.width, tex.height);
            }
            int w = tex.width, h = tex.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t2 = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t2.ReadPixels(new Rect(0, 0, w, h), 0, 0); t2.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t2.GetPixels();
            UnityEngine.Object.DestroyImmediate(t2);
            return (px, w, h);
        }
    }
}

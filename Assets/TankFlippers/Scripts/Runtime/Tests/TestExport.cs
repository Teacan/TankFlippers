using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Not a check but a tool: writes models of the game (fish, animals, people, props) to files that Blender can read, so they
    /// can sit for the paintings and posters on the walls (Tools/art).</summary>
    public static partial class TestBot
    {
        /// <summary>-tf_test models -tf_out DIR: every fish and land animal, everybody with a name, the heroes, the zoo and the tank
        /// decor.</summary>
        public static IEnumerator ExportModels()
        {
            string dir = Boot.Arg("out", Path.Combine(Boot.ShotDir, "../models"));
            Directory.CreateDirectory(dir);
            var stage = new GameObject("Stage").transform;
            stage.position = new Vector3(0, -500, 0);
            var texs = new Dictionary<Texture, string>();
            int n = 0;
            foreach (var s in FishDB.All)
            {
                var v = FishArt.Get(s);
                Save("fish_" + s.name, new[] { (v.mesh, Matrix4x4.identity, v.Mats) });
                if (++n % 8 == 0) yield return null;
            }
            foreach (var d in ItemDB.All)
            {
                if (d.cat != ItemCat.Decor && d.cat != ItemCat.Plant && d.cat != ItemCat.Equipment || PropArt.IsNatural(d.model)) continue;
                var m = PropArt.Get(d.model);
                if (m != null) Save("prop_" + d.model, new[] { (m, Matrix4x4.identity, new[] { Mats.Vertex }) });
                if (++n % 8 == 0) yield return null;
            }
            for (int i = 1; i <= Crowd.Looks; i++) yield return Figure("npc_" + Crowd.Named(i).model.Substring(2), CharArt.NpcLook(i));
            for (int i = 0; i < CharArt.PlayerCount; i++) yield return Figure("hero_" + i, CharArt.PlayerLook(i));
            foreach (ZooArt.Kind k in System.Enum.GetValues(typeof(ZooArt.Kind)))
            {
                var h = new GameObject("zoo").transform;
                h.SetParent(stage, false);
                ZooArt.Build(k, h);
                yield return null;
                Gather("zoo_" + k, h);
                Object.Destroy(h.gameObject);
            }
            Log("MODELS " + n + " in " + dir);

            IEnumerator Figure(string name, CharLook l)
            {
                var h = new GameObject(name).transform;
                h.SetParent(stage, false);
                CharArt.Build(h, l, 0);
                for (int i = 0; i < 20; i++) yield return null;
                Gather(name, h);
                Object.Destroy(h.gameObject);
                n++;
            }

            void Gather(string name, Transform h)
            {
                var parts = new List<(Mesh, Matrix4x4, Material[])>();
                var back = h.worldToLocalMatrix;
                foreach (var r in h.GetComponentsInChildren<Renderer>())
                {
                    if (r is SkinnedMeshRenderer sm)
                    {
                        var baked = new Mesh();
                        sm.BakeMesh(baked, true);
                        parts.Add((baked, back * sm.transform.localToWorldMatrix, sm.sharedMaterials));
                    }
                    else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                        parts.Add((mf.sharedMesh, back * r.transform.localToWorldMatrix, r.sharedMaterials));
                }
                Save(name, parts);
            }

            void Save(string name, IEnumerable<(Mesh mesh, Matrix4x4 at, Material[] mats)> parts)
            {
                using var w = new BinaryWriter(File.Create(Path.Combine(dir, Clean(name) + ".tfx")), Encoding.UTF8);
                foreach (var (mesh, at, mats) in parts)
                {
                    if (!mesh.isReadable) continue;
                    var P = mesh.vertices;
                    var N = mesh.normals;
                    var U = mesh.uv;
                    var C = mesh.colors32;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        var mat = mats[Mathf.Min(sub, mats.Length - 1)];
                        var tris = mesh.GetTriangles(sub);
                        if (tris.Length == 0) continue;
                        w.Write(1);
                        var tint = mat != null && mat.HasProperty(Mats._BaseColor) ? mat.GetColor(Mats._BaseColor) : Color.white;
                        w.Write(tint.r);
                        w.Write(tint.g);
                        w.Write(tint.b);
                        w.Write(tint.a);
                        w.Write(TexName(mat != null && mat.HasProperty(Mats._BaseMap) ? mat.GetTexture(Mats._BaseMap) : null));
                        w.Write(P.Length);
                        w.Write(tris.Length);
                        for (int i = 0; i < P.Length; i++)
                        {
                            var p = at.MultiplyPoint3x4(P[i]);
                            var q = i < N.Length ? at.MultiplyVector(N[i]).normalized : Vector3.up;
                            var u = i < U.Length ? U[i] : Vector2.zero;
                            foreach (float f in new[] { p.x, p.y, p.z, q.x, q.y, q.z, u.x, u.y }) w.Write(f);
                            var c = i < C.Length ? C[i] : new Color32(255, 255, 255, 255);
                            w.Write(c.r);
                            w.Write(c.g);
                            w.Write(c.b);
                            w.Write(c.a);
                        }
                        foreach (int t in tris) w.Write(t);
                    }
                }
                w.Write(0);
            }

            // (textures aren't readable: draw each into a target once and save that)
            string TexName(Texture t)
            {
                if (t == null) return "";
                if (texs.TryGetValue(t, out var f)) return f;
                f = "tex" + texs.Count + ".png";
                var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var was = RenderTexture.active;
                Graphics.Blit(t, rt);
                RenderTexture.active = rt;
                var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
                c.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(dir, f), c.EncodeToPNG());
                Object.Destroy(c);
                return texs[t] = f;
            }

            string Clean(string s)
            {
                var b = new StringBuilder();
                foreach (char c in s) if (char.IsLetterOrDigit(c) || c == '_') b.Append(c);
                return b.ToString();
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Something that a script elsewhere moves (an animal, the cabin of a cable car, a carousel): it never becomes part of a
    /// bigger mesh, and Sight doesn't look for it in its old place.</summary>
    public sealed class Moves : MonoBehaviour
    {
        public static void Mark(Transform t)
        {
            if (t != null && !t.TryGetComponent<Moves>(out _)) t.gameObject.AddComponent<Moves>();
        }
    }

    /// <summary>Fewer, bigger things for the graphics card: the furniture, fences and plants of a place that never move become one mesh
    /// per room (or patch of garden) and material. Colliders and everything that has a script on it stay as they were.</summary>
    public static class Bundle
    {
        struct Key : System.IEquatable<Key>
        {
            public Material mat;
            public int where, layer, size;
            public ShadowCastingMode shadow;
            public bool Equals(Key o) => mat == o.mat && where == o.where && layer == o.layer && size == o.size && shadow == o.shadow;
            public override bool Equals(object o) => o is Key k && Equals(k);
            public override int GetHashCode() => ((mat.GetHashCode() * 31 + where) * 31 + layer) * 31 + size * 7 + (int)shadow;
        }

        sealed class Group
        {
            public readonly List<CombineInstance> parts = new List<CombineInstance>();
            public readonly List<MeshRenderer> from = new List<MeshRenderer>();
            public float biggest;
            public int verts;
        }

        /// <summary>Things bigger than this (radius, metres) are worth a look of their own: houses, big trees.</summary>
        const float Big = 3f, Patch = 20f;
        /// <summary>`where` of a thing: below this = in that room, from here on = a patch of ground.</summary>
        const int Outside = 1000000;

        /// <summary>Joins what stands under `root`; `only` = just the things of this name. Returns how many things went.</summary>
        public static int Join(Transform root, string only = null, float patch = Patch)
        {
            var rooms = root.GetComponentsInChildren<RoomWalls>(true);
            var inv = root.worldToLocalMatrix;
            var groups = new Dictionary<Key, Group>();
            var order = new List<Key>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (only != null && r.name != only) continue;
                if (!r.enabled || r.HasPropertyBlock() || Scripted(r.transform, root)) continue;
                var f = r.GetComponent<MeshFilter>();
                var m = f != null ? f.sharedMesh : null;
                if (m == null || !m.isReadable || m.vertexCount == 0 || m.vertexCount > 30000) continue;
                if (!m.HasVertexAttribute(VertexAttribute.Color) || !m.HasVertexAttribute(VertexAttribute.Normal)) continue;
                var at = inv * r.transform.localToWorldMatrix;
                float rad = r.bounds.extents.magnitude;
                if (rad > Big || at.determinant <= 0) continue;
                var mats = r.sharedMaterials;
                if (mats.Length != m.subMeshCount || !System.Array.TrueForAll(mats, Solid)) continue;
                int where = Where(rooms, r.bounds.center, inv, patch);
                for (int s = 0; s < mats.Length; s++)
                {
                    if (m.GetSubMesh(s).indexCount == 0) continue;
                    var key = new Key { mat = mats[s], where = where, layer = r.gameObject.layer, shadow = r.shadowCastingMode,
                        size = rad < 0.25f ? 0 : rad < 0.9f ? 1 : 2 };
                    if (!groups.TryGetValue(key, out var g))
                    {
                        groups[key] = g = new Group();
                        order.Add(key);
                    }
                    g.parts.Add(new CombineInstance { mesh = m, subMeshIndex = s, transform = at });
                    g.from.Add(r);
                    g.biggest = Mathf.Max(g.biggest, rad);
                    g.verts += m.vertexCount;
                }
            }
            // a thing goes as a whole or not at all: all of its materials must have found company
            var stay = new HashSet<MeshRenderer>();
            foreach (var g in groups.Values) if (g.parts.Count < 2) stay.UnionWith(g.from);
            var gone = new HashSet<MeshRenderer>();
            foreach (var key in order)
            {
                var g = groups[key];
                for (int i = g.parts.Count - 1; i >= 0; i--) if (stay.Contains(g.from[i]))
                {
                    g.parts.RemoveAt(i);
                    g.from.RemoveAt(i);
                }
                if (g.parts.Count == 0) continue;
                var mesh = new Mesh { name = "bundle", indexFormat = g.verts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.CombineMeshes(g.parts.ToArray(), true, true, false);
                mesh.RecalculateBounds();
                var go = new GameObject("Bundle") { layer = key.layer };
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = key.mat;
                r.shadowCastingMode = key.shadow;
                var d = go.AddComponent<Detail>();
                d.size = Mathf.Max(0.05f, g.biggest);
                // (from across the town nobody sees through a window what stands in a house: only walls and floor are drawn then)
                if (key.where < Outside) d.lod = Detail.Near;
                gone.UnionWith(g.from);
            }
            foreach (var r in gone)
            {
                var f = r.GetComponent<MeshFilter>();
                // (at once: Sight learns what there is before this frame is over)
                Object.DestroyImmediate(r);
                Object.DestroyImmediate(f);
            }
            return gone.Count;
        }

        /// <summary>Glass and water keep their own place in the order of drawing; writing has its own way of drawing.</summary>
        static bool Solid(Material m) => m != null && m.renderQueue <= (int)RenderQueue.GeometryLast && m.shader.name.StartsWith("TF/Toon");

        /// <summary>Does a script look after this thing, or after one it hangs on? (Walls and what is built onto them count too.)</summary>
        static bool Scripted(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
            {
                if (!t.TryGetComponent<MonoBehaviour>(out _)) continue;
                foreach (var b in t.GetComponents<MonoBehaviour>()) if (!(b is Scenery)) return true;
            }
            return false;
        }

        /// <summary>The room it stands in, or the patch of ground.</summary>
        static int Where(RoomWalls[] rooms, Vector3 c, Matrix4x4 inv, float patch)
        {
            for (int i = 0; i < rooms.Length; i++) if (rooms[i].Inside(c)) return i;
            var p = inv.MultiplyPoint3x4(c);
            return Outside + (Mathf.FloorToInt(p.x / patch) + 400) * 1000 + Mathf.FloorToInt(p.z / patch) + 400;
        }
    }
}

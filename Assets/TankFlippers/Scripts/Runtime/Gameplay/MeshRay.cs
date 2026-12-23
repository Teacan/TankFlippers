using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Exact ray tests against a mesh's triangles (props only have box colliders, which miss hollows and
    /// make spots unreachable). Vertex / index arrays are cached per mesh.</summary>
    public static class MeshRay
    {
        class Data { public Vector3[] v; public int[] t; public Bounds b; }
        static readonly Dictionary<Mesh, Data> cache = new Dictionary<Mesh, Data>();

        static Data Get(Mesh m)
        {
            if (m == null) return null;
            if (cache.TryGetValue(m, out var d)) return d;
            if (!m.isReadable) { cache[m] = null; return null; }
            d = new Data { v = m.vertices, t = m.triangles, b = m.bounds };
            if (cache.Count > 256) cache.Clear();
            cache[m] = d;
            return d;
        }

        /// <summary>Ray in mesh space (dir need not be unit length; t is in units of dir). Two-sided: the returned
        /// normal always faces the ray origin.</summary>
        /// <summary>The last hit met the back of a triangle: the ray started inside the thing.</summary>
        public static bool FromInside { get; private set; }

        public static bool CastLocal(Mesh m, Vector3 o, Vector3 dir, float maxT, out float t, out Vector3 n)
        {
            t = maxT; n = Vector3.up;
            var d = Get(m);
            if (d == null) return false;
            var eb = d.b; eb.Expand(0.002f);
            if (!eb.IntersectRay(new Ray(o, dir), out float bt) || bt > maxT * dir.magnitude) return false;
            var v = d.v; var tr = d.t;
            bool hit = false;
            for (int i = 0; i < tr.Length; i += 3)
            {
                var a = v[tr[i]]; var e1 = v[tr[i + 1]] - a; var e2 = v[tr[i + 2]] - a;
                var p = Vector3.Cross(dir, e2);
                float det = Vector3.Dot(e1, p);
                if (det > -1e-9f && det < 1e-9f) continue;
                float inv = 1f / det;
                var s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                var q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(dir, q) * inv;
                if (w < 0f || u + w > 1f) continue;
                float tt = Vector3.Dot(e2, q) * inv;
                if (tt <= 1e-5f || tt >= t) continue;
                t = tt; hit = true;
                n = Vector3.Cross(e1, e2);
            }
            if (!hit) return false;
            n = n.normalized;
            FromInside = Vector3.Dot(n, dir) > 0;
            if (FromInside) n = -n;
            return true;
        }

        /// <summary>World-space ray against the mesh drawn by `tr` (handles scale). Normal in world space, facing the ray.</summary>
        public static bool Cast(Mesh m, Transform tr, Vector3 origin, Vector3 dir, float maxDist, out Vector3 point, out Vector3 normal)
        {
            point = Vector3.zero; normal = Vector3.up;
            if (m == null || tr == null) return false;
            var o = tr.InverseTransformPoint(origin);
            var dl = tr.InverseTransformVector(dir.normalized); // t stays in world metres
            if (!CastLocal(m, o, dl, maxDist, out float t, out var nl)) return false;
            point = tr.TransformPoint(o + dl * t);
            var s = tr.lossyScale;
            normal = tr.rotation * new Vector3(nl.x / NZ(s.x), nl.y / NZ(s.y), nl.z / NZ(s.z));
            normal = normal.sqrMagnitude > 1e-8f ? normal.normalized : -dir.normalized;
            return true;
        }

        static float NZ(float f) => Mathf.Abs(f) < 1e-5f ? 1e-5f : f;
    }
}

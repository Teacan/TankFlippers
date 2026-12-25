using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Exact ray tests against a mesh's triangles (props only have box colliders, which miss hollows and
    /// make spots unreachable). Vertex / index arrays are cached per mesh.</summary>
    public static class MeshRay
    {
        class Data
        {
            public Vector3[] v;
            public int[] t;
            public Bounds b;
            public Vector3[] lo, hi;
        }

        // big meshes: neighbours sorted into boxes of forty triangles, so a ray looks at a few boxes instead of 25,000 faces
        const int Chunk = 40 * 3, Big = 3000 * 3;
        static readonly Dictionary<Mesh, Data> cache = new Dictionary<Mesh, Data>();

        static Data Get(Mesh m)
        {
            if (m == null) return null;
            if (cache.TryGetValue(m, out var d)) return d;
            if (!m.isReadable) { cache[m] = null; return null; }
            d = new Data { v = m.vertices, t = m.triangles, b = m.bounds };
            if (d.t.Length > Big) Sort(d, m);
            if (cache.Count > 256) cache.Clear();
            cache[m] = d;
            return d;
        }

        /// <summary>The corners and triangles a ray can hit (what is soft is left out, see Solid). `fresh` = the mesh changes while the game
        /// runs: read it now, don't keep it.</summary>
        public static bool Faces(Mesh m, out Vector3[] v, out int[] t, bool fresh = false)
        {
            if (fresh && m != null)
            {
                v = m.vertices;
                t = m.triangles;
                return true;
            }
            var d = Get(m);
            v = d != null ? d.v : null;
            t = d != null ? d.t : null;
            return d != null;
        }

        /// <summary>Leaves and moss of a big aquascape piece are nothing to sit on, hold or scrub: rays go through them. This is what they
        /// do hit, the stone and wood (triangle numbers); null = every triangle counts.</summary>
        public static List<int> Solid(Mesh m, int[] t)
        {
            if (t.Length <= Big || !m.name.StartsWith("S_")) return null;
            var uv = m.uv; // (see TF_Natural.hlsl for uv.x)
            var solid = new List<int>(t.Length / 3);
            for (int i = 0; i < t.Length / 3; i++) if (uv[t[i * 3]].x < 32 * 64) solid.Add(i);
            return solid.Count == 0 || solid.Count == t.Length / 3 ? null : solid;
        }

        static void Sort(Data d, Mesh m)
        {
            var t = d.t;
            int n = t.Length / 3;
            var keep = Solid(m, t);
            if (keep == null)
            {
                keep = new List<int>(n);
                for (int i = 0; i < n; i++) keep.Add(i);
            }
            uint Spread(uint x)
            {
                x &= 1023;
                x = (x | x << 16) & 0x030000FF;
                x = (x | x << 8) & 0x0300F00F;
                x = (x | x << 4) & 0x030C30C3;
                return (x | x << 2) & 0x09249249;
            }
            var key = new uint[keep.Count];
            var idx = keep.ToArray();
            var s = d.b.size;
            float k = 1023f / Mathf.Max(0.001f, Mathf.Max(s.x, Mathf.Max(s.y, s.z)));
            for (int i = 0; i < idx.Length; i++)
            {
                var c = ((d.v[t[idx[i] * 3]] + d.v[t[idx[i] * 3 + 1]] + d.v[t[idx[i] * 3 + 2]]) / 3f - d.b.min) * k;
                key[i] = Spread((uint)Mathf.Max(0, c.x)) | Spread((uint)Mathf.Max(0, c.y)) << 1 | Spread((uint)Mathf.Max(0, c.z)) << 2;
            }
            System.Array.Sort(key, idx);
            var r = new int[idx.Length * 3];
            for (int i = 0; i < idx.Length; i++) for (int j = 0; j < 3; j++) r[i * 3 + j] = t[idx[i] * 3 + j];
            int nc = (r.Length + Chunk - 1) / Chunk;
            d.lo = new Vector3[nc];
            d.hi = new Vector3[nc];
            d.t = r;
            for (int c = 0; c < nc; c++)
            {
                var lo = Vector3.one * 1e9f;
                var hi = -lo;
                for (int i = c * Chunk; i < Mathf.Min(r.Length, (c + 1) * Chunk); i++)
                {
                    lo = Vector3.Min(lo, d.v[r[i]]);
                    hi = Vector3.Max(hi, d.v[r[i]]);
                }
                d.lo[c] = lo;
                d.hi[c] = hi;
            }
        }

        static bool InBox(Vector3 lo, Vector3 hi, Vector3 o, Vector3 inv, float max)
        {
            float a = (lo.x - o.x) * inv.x, b = (hi.x - o.x) * inv.x, t0 = Mathf.Min(a, b), t1 = Mathf.Max(a, b);
            a = (lo.y - o.y) * inv.y;
            b = (hi.y - o.y) * inv.y;
            t0 = Mathf.Max(t0, Mathf.Min(a, b));
            t1 = Mathf.Min(t1, Mathf.Max(a, b));
            a = (lo.z - o.z) * inv.z;
            b = (hi.z - o.z) * inv.z;
            t0 = Mathf.Max(t0, Mathf.Min(a, b));
            t1 = Mathf.Min(t1, Mathf.Max(a, b));
            return t1 >= Mathf.Max(t0, 0f) && t0 <= max;
        }

        /// <summary>The last hit met the back of a triangle: the ray started inside the thing.</summary>
        public static bool FromInside { get; private set; }

        /// <summary>Ray in mesh space (dir need not be unit length; t is in units of dir). Two-sided: the returned
        /// normal always faces the ray origin.</summary>
        public static bool CastLocal(Mesh m, Vector3 o, Vector3 dir, float maxT, out float t, out Vector3 n)
        {
            t = maxT;
            n = Vector3.up;
            var d = Get(m);
            if (d == null) return false;
            var eb = d.b;
            eb.Expand(0.002f);
            if (!eb.IntersectRay(new Ray(o, dir), out float bt) || bt > maxT * dir.magnitude) return false;
            var v = d.v;
            var tr = d.t;
            bool hit = false;
            float Inv(float x) => 1f / (Mathf.Abs(x) < 1e-7f ? (x < 0 ? -1e-7f : 1e-7f) : x);
            var idir = new Vector3(Inv(dir.x), Inv(dir.y), Inv(dir.z));
            for (int i = 0; i < tr.Length; i += 3)
            {
                if (d.lo != null && i % Chunk == 0 && !InBox(d.lo[i / Chunk], d.hi[i / Chunk], o, idir, t))
                {
                    i += Chunk - 3;
                    continue;
                }
                var a = v[tr[i]];
                var e1 = v[tr[i + 1]] - a;
                var e2 = v[tr[i + 2]] - a;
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
                t = tt;
                hit = true;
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
            point = Vector3.zero;
            normal = Vector3.up;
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

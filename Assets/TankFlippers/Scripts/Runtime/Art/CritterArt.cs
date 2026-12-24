using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Materials and still pictures of the land animals (icons, posters); CritterView moves the living ones.</summary>
    public static class CritterArt
    {
        public static Material Mat(Critter c)
        {
            var t = BlendArt.Tex(c.TexName);
            if (t == null) t = BlendArt.Tex(c.model);
            return Mats.Toon(Color.white, t, false, 0.12f, 0.1f, "critter");
        }

        /// <summary>Where a snake's body lies when it is coiled up: `s` units behind the neck, r = half its thickness. The head rests in
        /// the middle.</summary>
        public static void Coil(float s, float r, out Vector3 p, out Vector3 fwd, float a0 = 0f)
        {
            float a = r * 1.7f, pitch = r * 2.15f, k = pitch / (2 * Mathf.PI); // radius a + k * angle; length = a*angle + k*angle^2/2
            float an = (-a + Mathf.Sqrt(a * a + 2 * k * s)) / k, rad = a + k * an, t = a0 - an;
            p = new Vector3(Mathf.Cos(t) * rad, 0, Mathf.Sin(t) * rad);
            fwd = new Vector3(-Mathf.Sin(t), 0, Mathf.Cos(t));
        }

        static readonly Dictionary<string, Mesh> stills = new Dictionary<string, Mesh>();

        /// <summary>The animal as one plain mesh, one unit from nose to tail (snakes lie coiled up).</summary>
        public static Mesh Still(Critter c)
        {
            if (stills.TryGetValue(c.model, out var m) && m != null) return m;
            var b = BlendArt.Get(c.model);
            float norm = 1f / Mathf.Max(0.01f, b.mesh.bounds.size.z);
            int nb = b.Rigged ? b.bones.Length : 0;
            var src = b.mesh;
            var P = src.vertices;
            var N = src.normals;
            var W = src.boneWeights;
            var M = new Matrix4x4[Mathf.Max(1, nb)];
            for (int i = 0; i < nb; i++) M[i] = Matrix4x4.identity;
            if (c.kind == CritKind.Snake)
            {
                float r = src.bounds.size.x * 0.5f;
                int s1 = b.Bone("s1");
                for (int i = 0; i < nb; i++)
                {
                    string n = b.bones[i];
                    bool body = n[0] == 's' && char.IsDigit(n[1]);
                    int at = body ? i : s1;
                    Coil(b.head[s1].z - b.head[at].z, r, out var p, out var f, 0.6f);
                    M[i] = Matrix4x4.TRS(p + Vector3.up * b.head[at].y, Quaternion.LookRotation(f, Vector3.up), Vector3.one)
                        * Matrix4x4.Translate(-b.head[at]);
                }
                norm *= 1.9f; // (a coil is small: a picture may show it bigger)
            }
            if (nb > 0)
                for (int i = 0; i < P.Length; i++)
                {
                    var w = W[i];
                    Vector3 p = Vector3.zero, n = Vector3.zero;
                    void Add(int bi, float k)
                    {
                        if (k <= 0) return;
                        p += M[bi].MultiplyPoint3x4(P[i]) * k;
                        n += M[bi].MultiplyVector(N[i]) * k;
                    }
                    Add(w.boneIndex0, w.weight0);
                    Add(w.boneIndex1, w.weight1);
                    Add(w.boneIndex2, w.weight2);
                    Add(w.boneIndex3, w.weight3);
                    float sum = w.weight0 + w.weight1 + w.weight2 + w.weight3;
                    P[i] = p / Mathf.Max(0.001f, sum) * norm;
                    N[i] = n.normalized;
                }
            m = new Mesh { name = "still_" + c.model, indexFormat = src.indexFormat, vertices = P, normals = N, colors32 = src.colors32,
                uv = src.uv, triangles = src.triangles };
            m.RecalculateBounds();
            return stills[c.model] = m;
        }
    }
}

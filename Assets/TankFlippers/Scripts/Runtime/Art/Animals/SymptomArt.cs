using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What an illness looks like: small patches sown over an animal's own mesh (white grains, frayed fin edges, old skin, …).
    /// They move with the body and disappear one by one while it recovers.</summary>
    public class SymptomView : MonoBehaviour
    {
        const int Rim = 6, VertsPer = Rim + 1, IdxPer = Rim * 3;
        Mesh mesh;
        Renderer rend;
        int[] tris;
        int patches, shown = -1;

        // ------------------------------------------------------------------ the animal's skin
        class Skin
        {
            public Vector3[] v, n;
            public int[] t;
            public float[] area;
            public Bounds b;
            public BoneWeight[] w;
        }

        static readonly Dictionary<Mesh, Skin> skins = new Dictionary<Mesh, Skin>();

        static Skin Of(Mesh m)
        {
            if (skins.TryGetValue(m, out var s)) return s;
            if (skins.Count > 24) skins.Clear();
            s = new Skin { v = m.vertices, n = m.normals, t = m.triangles, b = m.bounds, w = m.boneWeights };
            s.area = new float[s.t.Length / 3];
            for (int i = 0; i < s.area.Length; i++)
            {
                Vector3 a = s.v[s.t[i * 3]], b = s.v[s.t[i * 3 + 1]], c = s.v[s.t[i * 3 + 2]];
                s.area[i] = Vector3.Cross(b - a, c - a).magnitude;
            }
            return skins[m] = s;
        }

        /// <summary>How an illness is drawn: number of patches, their size (share of the animal), how many sit together, colours from the
        /// middle to the edge, how far the middle and the edge stand off the skin.</summary>
        struct Look
        {
            public int n, bunch;
            public float r, spread, mid, rim;
            public string[] cols;
            public float edge;
        }

        static Look LookOf(Ailment a)
        {
            switch (a)
            {
                case Ailment.Ich:
                    return new Look { n = 64, bunch = 1, r = 0.0165f, mid = 0.7f, rim = 0.05f, cols = new[] { "ffffff", "f4f7fb" },
                        edge = 0.9f };
                case Ailment.FinRot:
                    return new Look { n = 110, bunch = 1, r = 0.024f, mid = 0.12f, rim = 0.1f,
                        cols = new[] { "d8323a", "f1e7d8", "b3262f", "f7efe2" }, edge = 0.92f };
                case Ailment.Bone:
                    return new Look { n = 34, bunch = 1, r = 0.034f, mid = 0.55f, rim = 0.04f, cols = new[] { "f08c86", "e8776f" },
                        edge = 0.9f };
                case Ailment.Shed:
                    return new Look { n = 96, bunch = 8, r = 0.036f, spread = 0.1f, mid = 0.06f, rim = 0.3f,
                        cols = new[] { "f0ebdc", "ded7c6", "f7f3e8" }, edge = 0.86f };
                case Ailment.Fungus:
                    return new Look { n = 90, bunch = 10, r = 0.03f, spread = 0.1f, mid = 0.45f, rim = 0.08f,
                        cols = new[] { "8d7a62", "6d5c48", "a8967c" }, edge = 0.8f };
                default:
                    return new Look { n = 100, bunch = 1, r = 0.032f, mid = 0.1f, rim = 0.08f,
                        cols = new[] { "d8202c", "c21623", "e23a3f", "8c0d17" }, edge = 0.95f };
            }
        }

        /// <summary>Where it shows: 0 = never here, 1 = right here.</summary>
        static float Weight(Ailment a, Skin s, bool[] leg, Vector3 p, Vector3 n, int vert)
        {
            Vector3 q = p - s.b.center, e = s.b.extents;
            bool onLeg = leg != null && s.w.Length > 0 && leg[s.w[vert].boneIndex0];
            switch (a)
            {
                case Ailment.FinRot:
                {
                    // the ends of the fins: far above, far below, far back
                    float out_ = Mathf.Max(Mathf.Abs(q.y) / Mathf.Max(0.001f, e.y), -q.z / Mathf.Max(0.001f, e.z));
                    return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.97f, out_));
                }
                case Ailment.Bone: return onLeg ? 1f : 0f;
                case Ailment.Shed: return onLeg ? 1.6f : n.y > -0.2f ? 1f : 0.2f;
                case Ailment.RedLeg: return onLeg ? 1f : n.y < -0.25f ? 0.9f : 0f;
                case Ailment.Fungus: return n.y > -0.3f ? 1f : 0.2f;
            }
            return 1f;
        }

        static int Draw(float[] sum, System.Random rng)
        {
            int k = System.Array.BinarySearch(sum, (float)rng.NextDouble() * sum[sum.Length - 1]);
            return Mathf.Clamp(k < 0 ? ~k : k, 0, sum.Length - 1);
        }

        public static SymptomView Attach(FishView fv, Ailment ill)
        {
            var smr = fv.rend as SkinnedMeshRenderer;
            var src = smr != null ? smr.sharedMesh : fv.rend.GetComponent<MeshFilter>().sharedMesh;
            var go = new GameObject("Symptoms");
            go.layer = Layers.Fish;
            go.transform.SetParent(fv.rend.transform, false);
            var sv = go.AddComponent<SymptomView>();
            sv.Build(src, ill, fv.species, new System.Random(fv.name.GetHashCode()));
            if (smr != null)
            {
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = sv.mesh;
                r.bones = smr.bones;
                r.rootBone = smr.rootBone;
                r.localBounds = smr.localBounds;
                r.quality = SkinQuality.Bone4;
                sv.rend = r;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = sv.mesh;
                sv.rend = go.AddComponent<MeshRenderer>();
            }
            sv.rend.sharedMaterial = Mats.VertexCullOff;
            sv.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return sv;
        }

        void Build(Mesh src, Ailment ill, FishSpecies sp, System.Random rng)
        {
            var s = Of(src);
            var k = LookOf(ill);
            float R() => (float)rng.NextDouble();
            bool[] leg = null;
            if (sp.critter != null && BlendArt.Get(sp.critter.model) is Blend b && b.Rigged)
            {
                leg = new bool[b.bones.Length];
                for (int i = 0; i < leg.Length; i++)
                    leg[i] = b.bones[i].StartsWith("fleg") || b.bones[i].StartsWith("hleg") || b.bones[i].StartsWith("leg");
            }
            // a snake is long and thin: its patches go by how thick it is
            float size = sp.critter != null ? Mathf.Min(s.b.size.z, 5f * s.b.size.y) : s.b.size.z;
            var sum = new float[s.area.Length];
            float acc = 0;
            for (int i = 0; i < sum.Length; i++)
            {
                int v = s.t[i * 3];
                acc += s.area[i] * Weight(ill, s, leg, s.v[v], s.n[v], v);
                sum[i] = acc;
            }
            patches = acc <= 0 ? 0 : k.n;
            var P = new List<Vector3>();
            var N = new List<Vector3>();
            var C = new List<Color32>();
            var W = new List<BoneWeight>();
            tris = new int[patches * IdxPer];
            float[] near = null;
            for (int i = 0; i < patches; i++)
            {
                if (k.bunch > 1 && i % k.bunch == 0) near = Bunch(s, sum, Centre(s, Draw(sum, rng)), size * k.spread);
                int t = Draw(near ?? sum, rng) * 3;
                int a = s.t[t], bb = s.t[t + 1], c = s.t[t + 2];
                float u = R(), w = R();
                if (u + w > 1f) { u = 1f - u; w = 1f - w; }
                var p = s.v[a] + (s.v[bb] - s.v[a]) * u + (s.v[c] - s.v[a]) * w;
                var n = (s.n[a] * (1f - u - w) + s.n[bb] * u + s.n[c] * w).normalized;
                Patch(P, N, C, i, p, n, size * k.r * Mathf.Lerp(0.65f, 1.25f, R()), k, Mats.C32(k.cols[rng.Next(k.cols.Length)]), rng);
                if (s.w.Length > 0)
                {
                    var bw = s.w[u > w && u > 1f - u - w ? bb : w > 1f - u - w ? c : a];
                    for (int q = 0; q < VertsPer; q++) W.Add(bw);
                }
            }
            mesh = new Mesh { name = "Symptoms" };
            mesh.SetVertices(P);
            mesh.SetNormals(N);
            mesh.SetColors(C);
            if (W.Count > 0)
            {
                mesh.boneWeights = W.ToArray();
                mesh.bindposes = src.bindposes;
            }
            mesh.bounds = src.bounds;
        }

        static Vector3 Centre(Skin s, int tri) => (s.v[s.t[tri * 3]] + s.v[s.t[tri * 3 + 1]] + s.v[s.t[tri * 3 + 2]]) / 3f;

        /// <summary>The same dice, but only for the skin round one spot.</summary>
        static float[] Bunch(Skin s, float[] sum, Vector3 at, float r)
        {
            var near = new float[sum.Length];
            float acc = 0;
            for (int i = 0; i < near.Length; i++)
            {
                if ((Centre(s, i) - at).sqrMagnitude < r * r) acc += sum[i] - (i > 0 ? sum[i - 1] : 0f);
                near[i] = acc;
            }
            return acc > 0 ? near : null;
        }

        void Patch(List<Vector3> P, List<Vector3> N, List<Color32> C, int i, Vector3 p, Vector3 n, float r, Look k, Color32 col,
            System.Random rng)
        {
            var side = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var up = Vector3.Cross(side, n);
            int v0 = P.Count;
            P.Add(p + n * r * k.mid);
            N.Add(n);
            C.Add(col);
            var dark = new Color32((byte)(col.r * k.edge), (byte)(col.g * k.edge), (byte)(col.b * k.edge), 255);
            float turn = (float)rng.NextDouble() * 6.28f;
            for (int j = 0; j < Rim; j++)
            {
                float a = turn + j * Mathf.PI * 2f / Rim, rr = r * Mathf.Lerp(0.7f, 1.15f, (float)rng.NextDouble());
                var d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                P.Add(p + d * rr + n * r * k.rim);
                N.Add((n + d * (k.mid > k.rim ? 0.5f : -0.2f)).normalized);
                C.Add(dark);
                tris[i * IdxPer + j * 3] = v0;
                tris[i * IdxPer + j * 3 + 1] = v0 + 1 + (j + 1) % Rim;
                tris[i * IdxPer + j * 3 + 2] = v0 + 1 + j;
            }
        }

        /// <summary>0 = badly ill (all of it), 1 = healthy (nothing left).</summary>
        public void Set(float cure)
        {
            int n = Mathf.CeilToInt(patches * Mathf.Clamp01(1f - cure));
            if (n == shown || mesh == null) return;
            shown = n;
            mesh.SetTriangles(tris, 0, n * IdxPer, 0, false);
        }

        /// <summary>Swims and glows like the body it sits on.</summary>
        public void Follow(MaterialPropertyBlock mpb) { if (rend != null) rend.SetPropertyBlock(mpb); }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}

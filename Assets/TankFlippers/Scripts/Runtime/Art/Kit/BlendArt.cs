using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>A model made in Blender (Tools/blender, exported to Resources/Terra): the mesh and, for animals, its skeleton.</summary>
    public sealed class Blend
    {
        public string name;
        public Mesh mesh, hull;
        public string[] bones;
        public int[] parent;
        public Vector3[] head, tail;
        public bool Rigged => bones != null;
        public int Bone(string n) => bones == null ? -1 : Array.IndexOf(bones, n);
    }

    /// <summary>A repeating relief made in Blender: heights and colours of one tile of `size` metres (posters: colours only).</summary>
    public sealed class Tile
    {
        // (colours as vertex colours: linear)
        public string name;
        public int w, h;
        public float size, depth;
        public float[] H;
        public Color32[] C;
        static int Mod(int a, int n) { a %= n; return a < 0 ? a + n : a; }

        /// <summary>Height 0..1 at (x, y) metres.</summary>
        public float At(float x, float y)
        {
            float u = x / size * w - 0.5f, v = y / size * h - 0.5f;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            u -= i;
            v -= j;
            int i0 = Mod(i, w), i1 = Mod(i + 1, w), j0 = Mod(j, h) * w, j1 = Mod(j + 1, h) * w;
            return Mathf.Lerp(Mathf.Lerp(H[j0 + i0], H[j0 + i1], u), Mathf.Lerp(H[j1 + i0], H[j1 + i1], u), v);
        }

        public Color32 Col(float x, float y) => C[Mod(Mathf.FloorToInt(y / size * h), h) * w + Mod(Mathf.FloorToInt(x / size * w), w)];
    }

    /// <summary>Loads what `Tools/blender` exports: "TFM1" models (positions, normals, colours or a picture, bones) and "TFT1"
    /// tiles.</summary>
    public static class BlendArt
    {
        static readonly Dictionary<string, Blend> models = new Dictionary<string, Blend>();
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();

        static byte[] Load(string name)
        {
            var a = Resources.Load<TextAsset>((name.StartsWith("S_") ? "Scape/" : "Terra/") + name);
            if (a == null) { Debug.LogError("[TF] no Blender model " + name); return null; }
            var b = a.bytes;
            Resources.UnloadAsset(a);
            return b;
        }

        public static Texture2D Tex(string name)
        {
            if (texs.TryGetValue(name, out var t) && t != null) return t;
            return texs[name] = Resources.Load<Texture2D>("Terra/" + name);
        }

        public static Mesh Mesh(string name) => Get(name).mesh;
        public static Mesh Hull(string name) => Get(name).hull;

        public static Blend Get(string name)
        {
            if (models.TryGetValue(name, out var m) && m.mesh != null) return m;
            m = new Blend { name = name };
            var d = Load(name);
            if (d != null && Encoding.ASCII.GetString(d, 0, 4) == "TFM2")
            {
                m.mesh = Packed(name, d, out m.hull);
                return models[name] = m;
            }
            if (d == null || Encoding.ASCII.GetString(d, 0, 4) != "TFM1")
            {
                m.mesh = new Mesh { name = name };
                return models[name] = m;
            }
            int p = 4, flags = d[p];
            p++;
            int nv = (int)BitConverter.ToUInt32(d, p), nt = (int)BitConverter.ToUInt32(d, p + 4);
            p += 8;
            float F()
            {
                float f = BitConverter.ToSingle(d, p);
                p += 4;
                return f;
            }
            var P = new Vector3[nv];
            for (int i = 0; i < nv; i++) P[i] = new Vector3(F(), F(), F());
            var N = new Vector3[nv];
            for (int i = 0; i < nv; i++, p += 3) N[i] = new Vector3((sbyte)d[p], (sbyte)d[p + 1], (sbyte)d[p + 2]).normalized;
            var mesh = new Mesh { name = name, indexFormat = nv < 65535 ? UnityEngine.Rendering.IndexFormat.UInt16
                : UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = P;
            mesh.normals = N;
            if ((flags & 1) != 0)
            {
                var c = new Color32[nv];
                for (int i = 0; i < nv; i++, p += 4) c[i] = new Color32(d[p], d[p + 1], d[p + 2], d[p + 3]);
                mesh.colors32 = c;
            }
            if ((flags & 2) != 0)
            {
                var u = new Vector2[nv];
                for (int i = 0; i < nv; i++) u[i] = new Vector2(F(), F());
                mesh.uv = u;
            }
            var T = new int[nt * 3];
            // (Blender's y and z are swapped, which turns every triangle round)
            for (int i = 0; i < T.Length; i++)
            {
                int k = i % 3 == 1 ? i + 1 : i % 3 == 2 ? i - 1 : i;
                if (nv < 65535) { T[k] = BitConverter.ToUInt16(d, p); p += 2; }
                else { T[k] = BitConverter.ToInt32(d, p); p += 4; }
            }
            mesh.triangles = T;
            if ((flags & 4) != 0)
            {
                int nb = d[p++];
                m.bones = new string[nb];
                m.parent = new int[nb];
                m.head = new Vector3[nb];
                m.tail = new Vector3[nb];
                for (int i = 0; i < nb; i++)
                {
                    int l = d[p++];
                    m.bones[i] = Encoding.UTF8.GetString(d, p, l);
                    p += l;
                    m.parent[i] = (sbyte)d[p++];
                    m.head[i] = new Vector3(F(), F(), F());
                    m.tail[i] = new Vector3(F(), F(), F());
                }
                var bw = new BoneWeight[nv];
                int q = p + nv * 4;
                for (int i = 0; i < nv; i++)
                    bw[i] = new BoneWeight { boneIndex0 = d[p + i * 4], boneIndex1 = d[p + i * 4 + 1], boneIndex2 = d[p + i * 4 + 2],
                        boneIndex3 = d[p + i * 4 + 3], weight0 = d[q + i * 4] / 255f, weight1 = d[q + i * 4 + 1] / 255f,
                        weight2 = d[q + i * 4 + 2] / 255f, weight3 = d[q + i * 4 + 3] / 255f };
                mesh.boneWeights = bw;
                var bp = new Matrix4x4[nb];
                for (int i = 0; i < nb; i++) bp[i] = Matrix4x4.Translate(-m.head[i]);
                mesh.bindposes = bp;
            }
            mesh.RecalculateBounds();
            m.mesh = mesh;
            return models[name] = m;
        }

        /// <summary>"TFM2": a piece of an aquascape (Tools/blender/s_kit.py). Everything is packed: positions in 1/65535 of the box, uvs in
        /// 1/4096; each point's material goes into uv.x (64 per slice, see TF_Natural.hlsl).</summary>
        static Mesh Packed(string name, byte[] d, out Mesh hull)
        {
            int nv = (int)BitConverter.ToUInt32(d, 4), nt = (int)BitConverter.ToUInt32(d, 8), p = 12;
            float F()
            {
                float f = BitConverter.ToSingle(d, p);
                p += 4;
                return f;
            }
            var lo = new Vector3(F(), F(), F());
            var sz = (new Vector3(F(), F(), F()) - lo) / 65535f;
            int U(int at) => d[at] | d[at + 1] << 8;
            var P = new Vector3[nv];
            for (int i = 0; i < nv; i++, p += 6) P[i] = new Vector3(lo.x + U(p) * sz.x, lo.y + U(p + 2) * sz.y, lo.z + U(p + 4) * sz.z);
            var N = new Vector3[nv];
            for (int i = 0; i < nv; i++, p += 3) N[i] = new Vector3((sbyte)d[p], (sbyte)d[p + 1], (sbyte)d[p + 2]).normalized;
            var C = new Color32[nv];
            for (int i = 0; i < nv; i++, p += 4) C[i] = new Color32(d[p], d[p + 1], d[p + 2], d[p + 3]);
            var S = new Vector2[nv];
            for (int i = 0; i < nv; i++) S[i].x = d[p++] * 64f;
            for (int i = 0; i < nv; i++, p += 4) S[i] = new Vector2(S[i].x + U(p) / 4096f, U(p + 2) / 4096f);
            var T = new int[nt * 3];
            bool small = nv < 65535;
            for (int i = 0; i < T.Length; i++)
            {
                int k = i % 3 == 1 ? i + 1 : i % 3 == 2 ? i - 1 : i;
                if (small) { T[k] = U(p); p += 2; } else { T[k] = BitConverter.ToInt32(d, p); p += 4; }
            }
            var m = new Mesh { name = name, indexFormat = small ? UnityEngine.Rendering.IndexFormat.UInt16
                : UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = P;
            m.normals = N;
            m.colors32 = C;
            m.uv = S;
            m.triangles = T;
            m.RecalculateBounds();
            // what you aim at and touch: a light skin round the whole piece, leaves included
            int hv = (int)BitConverter.ToUInt32(d, p), ht = (int)BitConverter.ToUInt32(d, p + 4);
            p += 8;
            P = new Vector3[hv];
            for (int i = 0; i < hv; i++, p += 6) P[i] = new Vector3(lo.x + U(p) * sz.x, lo.y + U(p + 2) * sz.y, lo.z + U(p + 4) * sz.z);
            T = new int[ht * 3];
            for (int i = 0; i < T.Length; i++, p += 2) T[i % 3 == 1 ? i + 1 : i % 3 == 2 ? i - 1 : i] = U(p);
            hull = new Mesh { name = name + "_hull" };
            hull.vertices = P;
            hull.triangles = T;
            hull.RecalculateBounds();
            return m;
        }

        static readonly byte[] lin = new byte[256];
        static bool linOk;

        public static Color32 Lin(Color32 c) => new Color32(Lin(c.r), Lin(c.g), Lin(c.b), c.a);

        static byte Lin(byte s)
        {
            if (!linOk)
            {
                linOk = true;
                for (int i = 0; i < 256; i++) lin[i] = (byte)Mathf.RoundToInt(Mathf.GammaToLinearSpace(i / 255f) * 255f);
            }
            return lin[s];
        }

        public static Tile Tile(string name)
        {
            if (tiles.TryGetValue(name, out var t)) return t;
            var d = Load(name);
            if (d == null || Encoding.ASCII.GetString(d, 0, 4) != "TFT1")
                return tiles[name] = new Tile { name = name, w = 1, h = 1, size = 1, depth = 0.01f, H = new float[1], C = new Color32[1] };
            t = new Tile { name = name, w = BitConverter.ToUInt16(d, 4), h = BitConverter.ToUInt16(d, 6),
                size = BitConverter.ToSingle(d, 8), depth = BitConverter.ToSingle(d, 12) };
            int n = t.w * t.h, p = 16;
            t.H = new float[n];
            t.C = new Color32[n];
            for (int i = 0; i < n; i++, p += 2) t.H[i] = BitConverter.ToUInt16(d, p) / 65535f;
            for (int i = 0; i < n; i++, p += 3) t.C[i] = new Color32(Lin(d[p]), Lin(d[p + 1]), Lin(d[p + 2]), 255);
            return tiles[name] = t;
        }

        /// <summary>The picture of a tile as a material: `scale` = metres one repeat covers.</summary>
        public static Material TileMat(string name, float scale, float max)
        {
            var tex = Tex(name);
            int k = Mathf.RoundToInt(scale * 1000f);
            var m = Mats.Lamplit(Mats.Toon(Color.white, tex, false, 0.05f, 0f, "tile" + name + k), max);
            m.SetTextureScale("_BaseMap", Vector2.one / scale);
            return m;
        }

        /// <summary>Adds a model to a mesh builder.</summary>
        public static void Put(MB mb, string name, Vector3 pos, Quaternion rot, float s, Color32? tint = null) =>
            mb.Append(Mesh(name), Matrix4x4.TRS(pos, rot, Vector3.one * s), tint ?? White);
        static readonly Color32 White = new Color32(255, 255, 255, 255);
    }
}

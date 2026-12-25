using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Chests: a body and a lid on a hinge.</summary>
    public static partial class PropArt
    {
        // ------------------------------------------------------------------ chests: a body + a lid on a hinge
        static bool skipLid;
        static readonly HashSet<PM> external = new HashSet<PM>();
        static readonly Dictionary<int, Mesh> chestParts = new Dictionary<int, Mesh>();
        public static bool HasLid(PM m) => m == PM.TreasureChest || m == PM.OldChest;

        /// <summary>Where the lid's hinge sits in the chest's model space.</summary>
        public static Vector3 ChestHinge(PM m) => packHinge.TryGetValue(m, out var ph) ? ph
            : m == PM.OldChest ? new Vector3(0, 0.084f, -0.044f)
            : new Vector3(0, 0.07f, -0.04f);

        static readonly Dictionary<PM, Vector3> packHinge = new Dictionary<PM, Vector3>();

        /// <summary>A chest from an imported pack is one mesh, but its lid is a part of its own (no shared vertices): take the
        /// connected piece that reaches the top as the lid, everything else stays the body. False if it can't be told apart.</summary>
        static bool SplitPackChest(PM m, Mesh full)
        {
            int kb = (int)m * 4;
            if (chestParts.ContainsKey(kb)) return packHinge.ContainsKey(m);
            if (!full.isReadable) return false;
            var vs = full.vertices;
            var ns = full.normals;
            var cs = full.colors32;
            var ts = full.triangles;
            if (vs.Length == 0 || ns.Length != vs.Length || cs.Length != vs.Length) return false;
            var idOf = new Dictionary<Vector3Int, int>();
            var par = new List<int>();
            var key = new int[vs.Length];
            int Find(int x)
            {
                while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; }
                return x;
            }
            for (int i = 0; i < vs.Length; i++)
            {
                var q = Vector3Int.RoundToInt(vs[i] * 10000f);
                if (!idOf.TryGetValue(q, out key[i]))
                {
                    key[i] = par.Count;
                    idOf[q] = key[i];
                    par.Add(key[i]);
                }
            }
            for (int t = 0; t < ts.Length; t += 3)
            {
                int a = Find(key[ts[t]]);
                par[Find(key[ts[t + 1]])] = a;
                par[Find(key[ts[t + 2]])] = a;
            }
            var b = full.bounds;
            int top = -1;
            float ty = float.MinValue;
            for (int i = 0; i < vs.Length; i++) if (vs[i].y > ty) { ty = vs[i].y; top = Find(key[i]); }
            float lidLow = float.MaxValue, lidBack = float.MaxValue, bodyTop = float.MinValue;
            bool rest = false;
            for (int i = 0; i < vs.Length; i++)
            {
                if (Find(key[i]) == top) { lidLow = Mathf.Min(lidLow, vs[i].y); lidBack = Mathf.Min(lidBack, vs[i].z); }
                else
                {
                    rest = true;
                    if (vs[i].z > b.center.z) bodyTop = Mathf.Max(bodyTop, vs[i].y);
                }
            }
            if (!rest || lidLow < b.min.y + b.size.y * 0.2f) return false;
            var hinge = new Vector3(0, Mathf.Clamp(bodyTop, lidLow, b.max.y), lidBack);
            Mesh Part(bool lid)
            {
                var pv = new List<Vector3>();
                var pn = new List<Vector3>();
                var pc = new List<Color32>();
                var pt = new List<int>();
                for (int t = 0; t < ts.Length; t += 3)
                {
                    if ((Find(key[ts[t]]) == top) != lid) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int i = ts[t + k];
                        pt.Add(pv.Count);
                        pv.Add(lid ? vs[i] - hinge : vs[i]);
                        pn.Add(ns[i]);
                        pc.Add(cs[i]);
                    }
                }
                var me = new Mesh { name = m + (lid ? "_packlid" : "_packbody") };
                me.SetVertices(pv);
                me.SetNormals(pn);
                me.SetColors(pc);
                me.SetTriangles(pt, 0);
                me.RecalculateBounds();
                return me;
            }
            var body = Part(false);
            body.bounds = b;
            chestParts[kb] = body;
            chestParts[kb + 2] = Part(true);
            packHinge[m] = hinge;
            return true;
        }

        /// <summary>The chest without its lid (bounds kept from the whole model: collider + dirt volume unchanged).
        /// Null when the art comes from an imported pack and its lid can't be separated.</summary>
        public static Mesh ChestBody(PM m, bool broken)
        {
            if (!HasLid(m)) return null;
            var full = Get(m, broken);
            if (!broken && external.Contains(m)) return SplitPackChest(m, full) ? chestParts[(int)m * 4] : null;
            int key = (int)m * 4 + (broken ? 1 : 0);
            if (chestParts.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            skipLid = true;
            try { Build(mb, m, broken); } finally { skipLid = false; }
            mesh = mb.ToMesh(m + "_body");
            mesh.bounds = full.bounds;
            chestParts[key] = mesh;
            return mesh;
        }

        /// <summary>The lid, closed, in hinge space (rotate it about x: negative opens).</summary>
        public static Mesh ChestLid(PM m, bool broken)
        {
            if (!HasLid(m)) return null;
            int key = (int)m * 4 + 2 + (broken ? 1 : 0);
            if (chestParts.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            bool old = m == PM.OldChest;
            if (old) mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.2f, 1.1f));
            Color32 w = C("7a4a24"), gold = C("ffc830"), inner = C("4a2a12");
            HalfBarrel(mb, 0f, 0.12f, 0.04f, 0.04f, 12, w, inner);
            HalfBarrel(mb, -0.045f, 0.01f, 0.0415f, 0.04f, 12, gold, gold);
            HalfBarrel(mb, 0.045f, 0.01f, 0.0415f, 0.04f, 12, gold, gold);
            mb.Box(new Vector3(0, -0.004f, 0.0815f), new Vector3(0.014f, 0.014f, 0.003f), gold); // the hasp over the lock
            if (old)
            {
                mb.Pop();
                Hue(mb, 0, 0.08f, 0.72f);
                var rng = new System.Random(4242);
                for (int i = 0; i < 3; i++)
                    mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.1f, 0.03f + (float)rng.NextDouble() * 0.015f,
                        0.03f + (float)rng.NextDouble() * 0.03f), 0.005f, C("d8d0c0"), 3, 5);
            }
            mesh = mb.ToMesh(m + "_lid");
            chestParts[key] = mesh;
            return mesh;
        }

        /// <summary>The whole chest with its lid shut: what of it can get dirty. (What only shows while it is open stays clean, and nobody
        /// has
        /// to scrub the inside of a chest that is shut.) null = the lid can't be told apart.</summary>
        public static Mesh ChestShut(PM m, bool broken)
        {
            var body = ChestBody(m, broken);
            var lid = body != null ? ChestLid(m, broken) : null;
            if (lid == null) return null;
            int key = (int)m * 4 + (broken ? 1 : 0);
            if (chestShut.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var mb = new MB { keepFlush = true };
            var white = new Color32(255, 255, 255, 255);
            mb.Append(body, Matrix4x4.identity, white);
            mb.Append(lid, Matrix4x4.Translate(ChestHinge(m)), white);
            return chestShut[key] = mb.ToMesh(m + "_shut");
        }

        static readonly Dictionary<int, Mesh> chestShut = new Dictionary<int, Mesh>();

        /// <summary>Half a barrel along x (centre cx, length len): the arc rises from z = zc + r (front, y 0) over to
        /// z = zc - r (back, the hinge at the origin when zc = r), with end caps and a flat underside.</summary>
        static void HalfBarrel(MB mb, float cx, float len, float r, float zc, int seg, Color32 c, Color32 under)
        {
            float x0 = cx - len * 0.5f, x1 = cx + len * 0.5f;
            var a = new int[seg + 1];
            var b = new int[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float t = Mathf.PI * i / seg;
                var n = new Vector3(0, Mathf.Sin(t), Mathf.Cos(t));
                a[i] = mb.Vert(new Vector3(x0, r * n.y, zc + r * n.z), n, new Vector2(0, i / (float)seg), c);
                b[i] = mb.Vert(new Vector3(x1, r * n.y, zc + r * n.z), n, new Vector2(1, i / (float)seg), c);
            }
            for (int i = 0; i < seg; i++) mb.Quad(a[i], b[i], b[i + 1], a[i + 1]);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = sd < 0 ? x0 : x1;
                var n = new Vector3(sd, 0, 0);
                int ctr = mb.Vert(new Vector3(x, 0, zc), n, new Vector2(0.5f, 0), c);
                var rim = new int[seg + 1];
                for (int i = 0; i <= seg; i++)
                {
                    float t = Mathf.PI * i / seg;
                    rim[i] = mb.Vert(new Vector3(x, r * Mathf.Sin(t), zc + r * Mathf.Cos(t)), n,
                        new Vector2(0.5f + 0.5f * Mathf.Cos(t), Mathf.Sin(t)), c);
                }
                for (int i = 0; i < seg; i++)
                {
                    if (sd > 0) mb.Tri(ctr, rim[i + 1], rim[i]); else mb.Tri(ctr, rim[i], rim[i + 1]);
                }
            }
            mb.QuadFace(new Vector3(x0, 0, zc - r), new Vector3(x1, 0, zc - r), new Vector3(x1, 0, zc + r), new Vector3(x0, 0, zc + r),
                under);
        }

        static void BuildTreasureChest(MB mb, System.Random rng)
        {
            Color32 w = C("7a4a24"), gold = C("ffc830");
            mb.Box(new Vector3(0, 0.035f, 0), new Vector3(0.12f, 0.07f, 0.08f), w);
            if (!skipLid) // (in a placed chest the lid is a separate, hinged part: ChestView)
            {
                mb.Push(new Vector3(0, 0.07f, -0.04f), Quaternion.Euler(-35, 0, 0));
                mb.Push(new Vector3(0, 0, 0.04f), Quaternion.Euler(0, 0, 90), new Vector3(1, 1, 1));
                mb.Cylinder(new Vector3(0, -0.06f, 0), 0.12f, 0.04f, 0.04f, 12, w, true, 1);
                mb.Pop();
                mb.Pop();
            }
            // the dark inside under the coins
            else mb.Box(new Vector3(0, 0.0695f, 0), new Vector3(0.116f, 0.001f, 0.076f), C("3a2210"));
            mb.Box(new Vector3(-0.045f, 0.035f, 0.041f), new Vector3(0.01f, 0.07f, 0.002f), gold);
            mb.Box(new Vector3(0.045f, 0.035f, 0.041f), new Vector3(0.01f, 0.07f, 0.002f), gold);
            mb.Box(new Vector3(0, 0.06f, 0.042f), new Vector3(0.016f, 0.02f, 0.004f), gold);
            for (int i = 0; i < 18; i++)
                mb.Cylinder(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.1f, 0.068f + (float)rng.NextDouble() * 0.012f,
                    ((float)rng.NextDouble() - 0.5f) * 0.06f), 0.003f, 0.009f, 0.009f, 8, G("ffd040"));
            mb.Sphere(new Vector3(0.02f, 0.08f, 0.0f), 0.012f, G("ff3060"), 5, 8);
        }

        static void BuildOldChest(MB mb, bool broken, System.Random rng)
        {
            int s0 = mb.VertCount;
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.2f, 1.1f));
            Build(mb, PM.TreasureChest, broken);
            mb.Pop();
            Hue(mb, s0, 0.08f, 0.72f);
            for (int i = 0; i < 6; i++)
                mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0.02f + (float)rng.NextDouble() * 0.06f,
                    0.045f), 0.006f, C("d8d0c0"), 3, 5); // barnacles
        }
    }
}

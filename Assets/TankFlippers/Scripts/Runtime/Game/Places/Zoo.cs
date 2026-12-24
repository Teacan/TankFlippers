using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;
using Mode = TF.ZooView.Mode;

namespace TF
{
    // ====================================================================== 17 Wildwood Zoo: the grounds round the Rainforest House
    // A real zoo on a 60 x 87 m lot by the sea. Drop-off and gate on the street side (+z), then the promenade with a topiary
    // elephant, the elephants on its left and the giraffes and zebras on its right (you see them from the street), and the
    // Rainforest House (the tanks: Venues.ZooHouse, at the origin) in the middle of a ring path. Along the ring: flamingos and
    // penguins on the left, monkeys and meerkats on the right, lions, pandas and hippos along the back.
    //      z  51 ---- street ---- drop-off, van, bus stop
    //      z  36 ---- gate, ticket huts, hedge
    //         17..33   ELEPHANTS (-x)      | promenade |  GIRAFFES + ZEBRAS (+x)
    //         10..17   snack stands        | ring path |  snack stands
    //        -11..10   FLAMINGOS, PENGUINS | the house |  MONKEYS, MEERKATS
    //        -17..-11                        ring path
    //        -36..-17  LIONS               |  PANDAS   |  HIPPOS
    // ZooArt has the animals, ZooView moves them (every peer for itself).
    public static partial class Locations
    {
        const float ZooX = 29.6f, ZooBack = -35.6f, ZooGateZ = 36f;

        // ------------------------------------------------------------------ building blocks
        static void Tri3(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 from, Color32 col)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            n.Normalize();
            bool f = Vector3.Dot(n, (a + b + c) / 3f - from) < 0;
            if (f) n = -n;
            int i = mb.Vert(a, n, Vector2.zero, col), j = mb.Vert(b, n, Vector2.zero, col), k = mb.Vert(c, n, Vector2.zero, col);
            if (f) mb.Tri(i, k, j); else mb.Tri(i, j, k);
        }

        /// <summary>A faceted boulder; mossy where it faces the sky.</summary>
        static void Boulder(MB mb, Vector3 c, Vector3 s, System.Random r, Color32 col, float moss = 0.5f)
        {
            const int A = 5, B = 8;
            var p = new Vector3[A + 1, B];
            float top = 0.86f + 0.2f * (float)r.NextDouble(), spin = (float)r.NextDouble() * 6f;
            Color32 green = C("7aa84e");
            for (int i = 0; i <= A; i++)
                for (int j = 0; j < B; j++)
                {
                    float th = Mathf.PI * i / A, ph = spin + Mathf.PI * 2f * (j + 0.5f * (i & 1)) / B, k = i == 0 || i == A ? top
                        : 0.8f + 0.34f * (float)r.NextDouble();
                    p[i, j] = c
                        + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * s.x, Mathf.Cos(th) * s.y, Mathf.Sin(th) * Mathf.Sin(ph) * s.z) * k;
                }
            for (int i = 0; i < A; i++)
                for (int j = 0; j < B; j++)
                {
                    int q = (j + 1) % B;
                    float sh = 0.9f + 0.18f * (float)r.NextDouble();
                    var cc = Mats.Shade(col, sh);
                    void T(Vector3 a, Vector3 b, Vector3 d)
                    {
                        var n = Vector3.Cross(b - a, d - a).normalized;
                        if (Vector3.Dot(n, (a + b + d) / 3f - c) < 0) n = -n;
                        Tri3(mb, a, b, d, c, n.y > 0.72f && moss > 0 ? Color32.Lerp(cc, green, moss) : cc);
                    }
                    if ((i & 1) == 0) { T(p[i, j], p[i, q], p[i + 1, j]); T(p[i, q], p[i + 1, q], p[i + 1, j]); }
                    else { T(p[i, j], p[i, q], p[i + 1, q]); T(p[i, j], p[i + 1, q], p[i + 1, j]); }
                }
        }

        static BoxCollider ZBox(GameObject go, Vector3 a, Vector3 b, float y0, float y1, float thick)
        {
            var c = new GameObject("c") { layer = go.layer };
            c.transform.SetParent(go.transform, false);
            var d = b - a;
            d.y = 0;
            float len = d.magnitude;
            c.transform.localPosition = new Vector3((a.x + b.x) * 0.5f, (y0 + y1) * 0.5f, (a.z + b.z) * 0.5f);
            c.transform.localRotation = Quaternion.LookRotation(d / len);
            var bc = c.AddComponent<BoxCollider>();
            bc.size = new Vector3(thick, y1 - y0, len);
            return bc;
        }

        static GameObject ZCols(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            return go;
        }

        /// <summary>A wall of piled rock from a to b (a pen's back or side).</summary>
        static void RockWall(Transform root, System.Random r, Vector3 a, Vector3 b, float h, Color32 col, float depth = 0.9f)
        {
            var mb = new MB();
            float len = Vector3.Distance(a, b);
            var d = (b - a) / len;
            var side = new Vector3(d.z, 0, -d.x);
            for (float s = 0.3f; s < len; s += 1.15f + 0.5f * (float)r.NextDouble())
            {
                float hh = h * (0.78f + 0.4f * (float)r.NextDouble()), off = ((float)r.NextDouble() - 0.5f) * 0.3f;
                Boulder(mb, a + d * s + side * off + Vector3.up * hh * 0.42f, new Vector3(1.05f, hh * 0.6f, depth), r,
                    Mats.Shade(col, 0.92f + 0.14f * (float)r.NextDouble()));
                if (r.NextDouble() < 0.5)
                    Boulder(mb, a + d * (s + 0.5f) + side * ((r.NextDouble() < 0.5 ? -1f : 1f) * depth * 0.6f) + Vector3.up * hh * 0.12f,
                        new Vector3(0.7f, hh * 0.32f, 0.55f), r, Mats.Shade(col, 0.88f));
            }
            EnvArt.Obj("RockWall", mb, root, Vector3.zero, 0, false);
            ZBox(ZCols(root, "RockCol"), a, b, 0, 5f, depth * 1.3f);
        }

        /// <summary>A fence of round logs along a pen. Nothing gets over it: an unseen net goes on up to 5 m.</summary>
        static void LogFence(Transform root, float h, Color32 wood, params Vector3[] p)
        {
            var mb = new MB();
            var cols = ZCols(root, "FenceCol");
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], b = p[i + 1];
                float len = Vector3.Distance(a, b);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.9f));
                var d = (b - a) / len;
                for (int k = i == 0 ? 0 : 1; k <= n; k++)
                {
                    var q = Vector3.Lerp(a, b, k / (float)n);
                    mb.Cylinder(q, h + 0.1f, 0.095f, 0.085f, 9, Mats.Shade(wood, 0.86f));
                    mb.Cylinder(q + Vector3.up * (h + 0.1f), 0.05f, 0.1f, 0.06f, 9, Mats.Shade(wood, 1.12f));
                }
                foreach (var y in new[] { h * 0.36f, h * 0.68f, h })
                    mb.Tube(new[] { a + Vector3.up * y, b + Vector3.up * y }, new[] { 0.055f, 0.055f }, 8, wood);
                mb.Push((a + b) * 0.5f, Quaternion.LookRotation(d));
                mb.Box(new Vector3(0, 0.08f, 0), new Vector3(0.34f, 0.18f, len + 0.3f), C("b8ae98"));
                mb.Pop();
                ZBox(cols, a, b, 0, 5f, 0.24f);
            }
            EnvArt.Obj("LogFence", mb, root, Vector3.zero, 0, false);
        }

        static Material zooGlass;

        /// <summary>Panes between posts on a low stone wall.</summary>
        static void GlassFence(Transform root, float baseH, float h, Color32 stone, params Vector3[] p)
        {
            var mb = new MB();
            var gl = new MB();
            var cols = ZCols(root, "GlassCol");
            Color32 post = C("4a5a50");
            if (zooGlass == null)
            {
                zooGlass = Mats.Glass();
                zooGlass.SetColor("_Tint", new Color(0.75f, 0.95f, 0.95f, 0.05f));
            }
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], b = p[i + 1];
                float len = Vector3.Distance(a, b);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.3f));
                var d = (b - a) / len;
                mb.Push((a + b) * 0.5f, Quaternion.LookRotation(d));
                mb.Box(new Vector3(0, baseH * 0.5f, 0), new Vector3(0.36f, baseH, len + 0.36f), stone);
                mb.Box(new Vector3(0, baseH + 0.03f, 0), new Vector3(0.46f, 0.07f, len + 0.46f), Mats.Shade(stone, 1.12f));
                mb.Box(new Vector3(0, h, 0), new Vector3(0.09f, 0.07f, len), post);
                mb.Pop();
                for (int k = i == 0 ? 0 : 1; k <= n; k++)
                    mb.Cylinder(Vector3.Lerp(a, b, k / (float)n) + Vector3.up * baseH, h - baseH + 0.04f, 0.05f, 0.05f, 8, post);
                gl.QuadFace(a + Vector3.up * baseH, b + Vector3.up * baseH, b + Vector3.up * h, a + Vector3.up * h, C("ffffff"));
                ZBox(cols, a, b, 0, 5f, 0.3f);
            }
            EnvArt.Obj("GlassFence", mb, root, Vector3.zero, 0, false);
            Mats.MakeObj("GlassFencePane", gl.ToMesh("zoopane"), zooGlass, root, false);
        }

        /// <summary>A soft-edged patch on the ground (sand, mud, shallow water).</summary>
        static void Patch(MB mb, Vector3 c, float rx, float rz, float square, float rough, int seed, Color32 inner, Color32 outer)
        {
            const int N = 56;
            var o = new List<Vector3>();
            var rr = new System.Random(seed);
            float p1 = (float)rr.NextDouble() * 6f, p2 = (float)rr.NextDouble() * 6f, p3 = (float)rr.NextDouble() * 6f;
            for (int i = 0; i <= N; i++)
            {
                float a = i % N * Mathf.PI * 2f / N, ca = Mathf.Cos(a), sa = Mathf.Sin(a),
                    k = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(ca), square) + Mathf.Pow(Mathf.Abs(sa), square), 1f / square);
                k *= 1f - rough + rough * (0.5f * Mathf.Sin(a * 3f + p1) + 0.3f * Mathf.Sin(a * 5f + p2) + 0.2f * Mathf.Sin(a * 8f + p3));
                o.Add(c + new Vector3(ca * rx * k, 0, sa * rz * k));
            }
            mb.FlatFan(o, c, inner, outer, Vector3.up);
        }

        static void PondPatch(MB mb, Vector3 c, float rx, float rz, int seed, Color32 rim)
        {
            Patch(mb, c + Vector3.up * 0.012f, rx * 1.16f, rz * 1.16f, 2.2f, 0.09f, seed, rim, rim);
            Patch(mb, c + Vector3.up * 0.024f, rx * 1.03f, rz * 1.03f, 2.2f, 0.09f, seed, C("bfe8e4"), C("e4f6f0"));
            Patch(mb, c + Vector3.up * 0.036f, rx, rz, 2.2f, 0.09f, seed, C("4ab0c8"), C("8ad8dc"));
        }

        static void Acacia(Transform root, System.Random r, Vector3 at, float h)
        {
            var mb = new MB();
            Color32 bark = C("8a6a48");
            float lean = ((float)r.NextDouble() - 0.5f) * 1.2f;
            var top = new Vector3(lean, h * 0.78f, 0.2f);
            mb.Tube(new[] { Vector3.zero, new Vector3(lean * 0.2f, h * 0.35f, 0), new Vector3(lean * 0.7f, h * 0.62f, 0.1f), top },
                new[] { 0.24f, 0.18f, 0.14f, 0.09f }, 9, bark);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + (float)r.NextDouble();
                mb.Tube(new[] { new Vector3(lean * 0.6f, h * 0.55f, 0.08f),
                    top + new Vector3(Mathf.Cos(a) * h * 0.26f, h * 0.06f, Mathf.Sin(a) * h * 0.24f) }, new[] { 0.085f, 0.04f }, 6, bark);
            }
            Color32 leaf = C("8aa83e");
            mb.Sphere(top + new Vector3(0, h * 0.13f, 0), new Vector3(h * 0.42f, h * 0.085f, h * 0.38f), leaf, 7, 14);
            mb.Sphere(top + new Vector3(h * 0.17f, h * 0.2f, 0.2f), new Vector3(h * 0.27f, h * 0.07f, h * 0.25f), Mats.Shade(leaf, 1.12f),
                6, 12);
            mb.Sphere(top + new Vector3(-h * 0.2f, h * 0.17f, -0.2f), new Vector3(h * 0.25f, h * 0.065f, h * 0.22f), Mats.Shade(leaf, 0.9f),
                6, 12);
            TreeObj(root, mb, at, (float)r.NextDouble() * 360f, "Acacia");
        }

        static void Baobab(Transform root, System.Random r, Vector3 at, float h)
        {
            var mb = new MB();
            Color32 bark = C("b09070");
            ZooArt.Loft(mb, new[] { Vector3.zero, new Vector3(0, h * 0.2f, 0), new Vector3(0, h * 0.5f, 0), new Vector3(0, h * 0.72f, 0),
                new Vector3(0, h * 0.78f, 0) },
                new[] { new Vector2(h * 0.2f, h * 0.2f), new Vector2(h * 0.155f, h * 0.155f), new Vector2(h * 0.16f, h * 0.16f),
                    new Vector2(h * 0.1f, h * 0.1f), new Vector2(0.05f, 0.05f) }, 14, 4,
                (u, v) => Mathf.Repeat(v * 7f, 1f) < 0.3f ? Mats.Shade(bark, 0.88f) : bark);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f, l = h * (0.24f + 0.1f * (float)r.NextDouble());
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var e = new Vector3(0, h * (0.86f + 0.12f * (float)r.NextDouble()), 0) + d * l;
                mb.Tube(new[] { new Vector3(0, h * 0.66f, 0), new Vector3(0, h * 0.78f, 0) + d * l * 0.5f, e },
                    new[] { h * 0.055f, h * 0.035f, h * 0.015f }, 7, bark);
                mb.Sphere(e, new Vector3(h * 0.13f, h * 0.075f, h * 0.13f), Mats.Shade(C("6fa23c"), 0.9f + 0.2f * (float)r.NextDouble()), 6,
                    9);
            }
            var go = EnvArt.Obj("Baobab", mb, root, at, 0, false);
            var bc = go.AddComponent<CapsuleCollider>();
            bc.radius = h * 0.18f;
            bc.height = h;
            bc.center = Vector3.up * h * 0.5f;
        }

        static void Bamboo(MB mb, System.Random r, Vector3 at, float rx, float rz, int n, float h)
        {
            for (int i = 0; i < n; i++)
            {
                var p = at + new Vector3(((float)r.NextDouble() * 2 - 1) * rx, 0, ((float)r.NextDouble() * 2 - 1) * rz);
                float hh = h * (0.7f + 0.5f * (float)r.NextDouble()), lx = ((float)r.NextDouble() - 0.5f) * 0.9f,
                    lz = ((float)r.NextDouble() - 0.5f) * 0.9f;
                var c = Mats.Shade(C("88b848"), 0.85f + 0.3f * (float)r.NextDouble());
                var top = p + new Vector3(lx, hh, lz);
                mb.Tube(new[] { p, Vector3.Lerp(p, top, 0.5f) - new Vector3(lx, 0, lz) * 0.12f, top }, new[] { 0.045f, 0.038f, 0.015f }, 6,
                    c);
                for (int k = 1; k < 6; k++)
                    mb.Sphere(Vector3.Lerp(p, top, k / 6.5f), new Vector3(0.05f, 0.02f, 0.05f), Mats.Shade(c, 0.8f), 3, 6);
                for (int k = 0; k < 7; k++)
                {
                    var q = Vector3.Lerp(p, top, 0.45f + 0.09f * k);
                    mb.Push(q, Quaternion.Euler(20f + 30f * (float)r.NextDouble(), k * 137f + i * 40f, 0));
                    mb.Sphere(new Vector3(0, 0, 0.26f), new Vector3(0.05f, 0.008f, 0.27f),
                        Mats.Shade(C("6aa23a"), 0.85f + 0.3f * (float)r.NextDouble()), 3, 6);
                    mb.Pop();
                }
            }
        }

        static void Reeds(MB mb, System.Random r, Vector3 at, float rad, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, q = rad * Mathf.Sqrt((float)r.NextDouble()),
                    h = 0.7f + 0.7f * (float)r.NextDouble();
                var p = at + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q);
                mb.Cylinder(p, h, 0.014f, 0.008f, 5, C("7a9a48"), false);
                if (i % 3 == 0) mb.Sphere(p + Vector3.up * h, new Vector3(0.03f, 0.11f, 0.03f), C("7a5030"), 5, 6);
            }
        }

        /// <summary>What lives here: a slanted board on two legs with a little golden animal on top.</summary>
        static void InfoBoard(Transform root, Vector3 pos, float yaw, string title, string joke, Kind k, float statue)
        {
            var mb = new MB();
            Color32 wood = C("7a5636"), green = C("2e5a34");
            foreach (var sx in new[] { -0.62f, 0.62f }) mb.Cylinder(new Vector3(sx, 0, 0), 0.72f, 0.05f, 0.05f, 8, wood);
            mb.Push(new Vector3(0, 0.8f, 0), Quaternion.Euler(-48f, 0, 0));
            mb.RoundBox(Vector3.zero, new Vector3(1.72f, 0.92f, 0.07f), 0.03f, wood, 1);
            mb.Box(new Vector3(0, 0, 0.036f), new Vector3(1.58f, 0.78f, 0.02f), green);
            mb.Pop();
            ZooArt.Statue(mb, k, new Vector3(-0.98f, 1.03f, -0.1f), 62f, statue, C("e8b83c"));
            mb.Cylinder(new Vector3(-0.98f, 0, -0.1f), 1.0f, 0.06f, 0.05f, 8, wood);
            mb.Cylinder(new Vector3(-0.98f, 0.98f, -0.1f), 0.05f, 0.19f, 0.19f, 14, wood);
            var go = EnvArt.Obj("InfoBoard", mb, root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(-0.1f, 0.55f, -0.05f);
            bc.size = new Vector3(1.9f, 1.1f, 0.6f);
            var face = new GameObject("Face").transform;
            face.SetParent(go.transform, false);
            face.localPosition = new Vector3(0, 0.8f, 0);
            face.localRotation = Quaternion.Euler(-48f, 0, 0);
            Label(face, title, new Vector3(0, 0.2f, 0.05f), 0, title.Length > 12 ? 0.15f : 0.2f, H("ffe9a8"));
            Label(face, joke, new Vector3(0, -0.13f, 0.05f), 0, 0.082f, H("f4f8ec"));
        }

        /// <summary>A little hut with a straw roof and a counter window towards +z.</summary>
        static void ZooHut(Transform root, Vector3 pos, float yaw, string sign, Color32 trim)
        {
            var mb = new MB();
            Color32 wood = C("9a7048"), straw = C("dcb868");
            const float W = 3.4f, D = 2.6f, Hh = 2.5f;
            mb.Box(new Vector3(0, Hh * 0.5f, 0), new Vector3(W, Hh, D), wood);
            for (float y = 0.3f; y < Hh; y += 0.3f)
                mb.Box(new Vector3(0, y, 0), new Vector3(W + 0.03f, 0.025f, D + 0.03f), Mats.Shade(wood, 0.8f));
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f })
                mb.Cylinder(new Vector3(x * W * 0.5f, 0, z * D * 0.5f), Hh, 0.12f, 0.12f, 9, Mats.Shade(wood, 0.85f));
            mb.Box(new Vector3(0, 1.55f, D * 0.5f + 0.01f), new Vector3(1.9f, 1.0f, 0.06f), C("24382c"));
            mb.Box(new Vector3(0, 1.0f, D * 0.5f + 0.2f), new Vector3(2.2f, 0.08f, 0.5f), trim);
            mb.Box(new Vector3(0, 2.1f, D * 0.5f + 0.04f), new Vector3(2.1f, 0.1f, 0.1f), trim);
            mb.Push(new Vector3(0, Hh - 0.1f, 0), Quaternion.Euler(0, 45f, 0), new Vector3(1.12f, 1f, 1.12f));
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3(0, i * 0.42f, 0), 0.52f, 2.75f - i * 0.68f, 2.0f - i * 0.66f, 4, Mats.Shade(straw, 1f - i * 0.05f),
                    true);
            mb.Pop();
            var go = EnvArt.Obj("ZooHut", mb, root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, Hh * 0.5f, 0.05f);
            bc.size = new Vector3(W + 0.2f, Hh, D + 0.4f);
            Label(go.transform, sign, new Vector3(0, 2.26f, D * 0.5f + 0.13f), 0, 0.26f, H("fff4d0"));
        }

        /// <summary>The gate: two rock towers with golden lions on top, a log beam with the zoo's name, turnstiles.</summary>
        static void ZooGate(Transform root, System.Random r)
        {
            var mb = new MB();
            Color32 rock = C("a89c88"), log = C("7a5232"), gold = C("e8b83c");
            var go = ZCols(root, "GateCol");
            var at = new Vector3(0, 0, ZooGateZ);
            foreach (var s in new[] { -1f, 1f })
            {
                float x = s * 6.4f;
                for (int i = 0; i < 5; i++)
                    Boulder(mb, at + new Vector3(x + ((float)r.NextDouble() - 0.5f) * 0.2f, 0.7f + i * 1.0f, 0),
                        new Vector3(1.55f - i * 0.14f, 0.95f, 1.45f - i * 0.12f), r, Mats.Shade(rock, 0.94f + 0.03f * i), i == 4 ? 0.8f
                            : 0.25f);
                mb.Cylinder(at + new Vector3(x, 5.1f, 0), 0.3f, 1.0f, 0.95f, 12, C("d8ccb4"));
                ZooArt.Statue(mb, Kind.Lion, at + new Vector3(x, 5.4f, 0), s * 12f, 1.25f, gold);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = at + new Vector3(x, 2.5f, 0);
                bc.size = new Vector3(2.8f, 5f, 2.6f);
            }
            foreach (var y in new[] { 4.15f, 5.75f })
                mb.Tube(new[] { at + new Vector3(-6.2f, y, 0.1f), at + new Vector3(6.2f, y, 0.1f) }, new[] { 0.26f, 0.26f }, 12, log);
            mb.RoundBox(at + new Vector3(0, 4.95f, 0.1f), new Vector3(10.4f, 1.45f, 0.36f), 0.1f, C("2e5a34"), 2);
            mb.Box(at + new Vector3(0, 4.95f, 0.1f), new Vector3(10.0f, 1.2f, 0.42f), C("356a3c"));
            for (int i = 0; i < 13; i++)
            {
                float x = -5.0f + i * 0.833f;
                mb.Sphere(at + new Vector3(x, 5.48f, 0.34f), 0.055f, G("fff0b8"), 5, 7);
                mb.Sphere(at + new Vector3(x, 4.42f, 0.34f), 0.055f, G("fff0b8"), 5, 7);
            }
            for (int i = 0; i < 26; i++)
            {
                float x = -6f + i * 0.48f;
                mb.Push(at + new Vector3(x, 5.98f, 0.1f),
                    Quaternion.Euler((float)r.NextDouble() * 50f - 25f, (float)r.NextDouble() * 360f, 0));
                mb.Sphere(new Vector3(0, 0.06f, 0.1f), new Vector3(0.15f, 0.05f, 0.26f),
                    Mats.Shade(C("5a9a3e"), 0.8f + 0.4f * (float)r.NextDouble()), 4, 7);
                mb.Pop();
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -4.4f + i * 2.2f;
                mb.RoundBox(at + new Vector3(x, 0.52f, 0), new Vector3(0.34f, 1.04f, 1.4f), 0.05f, C("356a3c"), 1);
                mb.Box(at + new Vector3(x, 1.07f, 0), new Vector3(0.4f, 0.06f, 1.46f), gold);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = at + new Vector3(x, 0.55f, 0);
                bc.size = new Vector3(0.36f, 1.1f, 1.42f);
            }
            var g = EnvArt.Obj("ZooGate", mb, root, Vector3.zero, 0, false);
            Label(g.transform, "WILDWOOD ZOO", at + new Vector3(0, 5.0f, 0.34f), 0, 1.02f, H("ffe9a8"), true);
            Label(g.transform, "SEE YOU LATER, ALLIGATOR", at + new Vector3(0, 4.95f, -0.14f), 180, 0.58f, H("ffe9a8"), true);
        }

        static void SignPost(Transform root, Vector3 pos, params (string text, float yaw, Color32 c)[] arms)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 3.3f, 0.08f, 0.06f, 9, C("7a5636"));
            mb.Sphere(new Vector3(0, 3.36f, 0), 0.11f, C("e8b83c"), 7, 9);
            var go = ZCols(root, "SignPost");
            go.transform.localPosition = pos;
            float y = 3.05f;
            foreach (var (text, yaw, c) in arms)
            {
                // the arrow points along +x of its own frame; the writing is on both sides
                var q = Quaternion.Euler(0, yaw, 0);
                mb.Push(new Vector3(0, y, 0), q);
                mb.Box(new Vector3(0.68f, 0, 0), new Vector3(1.3f, 0.27f, 0.05f), c);
                mb.QuadFace(new Vector3(1.33f, 0.2f, 0.025f), new Vector3(1.6f, 0, 0.025f), new Vector3(1.6f, 0, 0.025f),
                    new Vector3(1.33f, -0.2f, 0.025f), c, true);
                mb.QuadFace(new Vector3(1.33f, 0.2f, -0.025f), new Vector3(1.6f, 0, -0.025f), new Vector3(1.6f, 0, -0.025f),
                    new Vector3(1.33f, -0.2f, -0.025f), c, true);
                mb.Pop();
                Label(go.transform, text, new Vector3(0, y, 0) + q * new Vector3(0.7f, 0, 0.035f), yaw, 0.16f, Color.white);
                Label(go.transform, text, new Vector3(0, y, 0) + q * new Vector3(0.7f, 0, -0.035f), yaw + 180f, 0.16f, Color.white);
                y -= 0.33f;
            }
            EnvArt.Obj("SignPostMesh", mb, go.transform, Vector3.zero, 0, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = Vector3.up * 1.2f;
            bc.size = new Vector3(0.2f, 2.4f, 0.2f);
        }

        // the colours of the place
        static readonly Color32 ZooWood = C("9a6e44"), ZooRock = C("a89c88"), ZooRed = C("b88a6a"),
            ZooStone = C("b8ae98"), ZooSand = C("e6cf96"), ZooSand2 = C("cfae6c");

        // ------------------------------------------------------------------ the grounds
        static void ZooHedge(Transform root, System.Random r, float x0, float z0, float x1, float z1, float h = 0.95f)
        {
            bool ax = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
            float len = ax ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            EnvArt.Obj("Hedge", HouseArt.Hedge(len, h, 0.7f, r, C("4a8a3a")), root, new Vector3((x0 + x1) * 0.5f, 0, (z0 + z1) * 0.5f),
                ax ? 0 : 90, true, HouseArt.HedgeMat);
        }

        static void ZooGrounds(Transform root, LocInfo info, System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var lot = SiteLotLocal(17);
            float front = lot.yMax;
            var zv = root.gameObject.AddComponent<ZooView>();
            zv.Setup(root, !Scenic);
            // (flags)
            var pv = root.gameObject.AddComponent<ParkView>();
            pv.Setup(root, info, false);
            Outside(root, new Vector3(0, 0, (lot.yMin + lot.yMax) * 0.5f), new Vector2(lot.width, lot.height), H("7cc860"), H("62b050"),
                rng, false);

            ZooPaths(root, lot, front);
            ZooGate(root, r, pv);
            ZooRocks(root, r);
            var gm = new MB(); // everything flat on the ground of the pens
            ElephantPen(root, r, zv, gm);
            SavannaPen(root, r, zv, gm);
            FlamingoPen(root, r, zv, gm);
            PenguinPool(root, r, zv);
            MonkeyIsland(root, r, zv, gm);
            MeerkatPens(root, r, zv, gm);
            BackPens(root, r, zv, gm);
            ZooJungle(root, r, zv);
            ZooDropOff(root, info, r, front);
        }

        static void ZooPaths(Transform root, Rect lot, float front)
        {
            // ================================================== paths
            {
                var pm = Mats.Toon(Color.white, Tex.Tiles(H("d6bf94"), H("cab084"), H("ac9468"), 4, true), false, 0.12f, 0.03f, "zoopave");
                pm.SetTextureScale(Mats._BaseMap, new Vector2(0.4f, 0.4f));
                var rects = new List<Rect> { Rect.MinMaxRect(-6.7f, 10.2f, 6.7f, 37.4f), Rect.MinMaxRect(-29.2f, 10.2f, -6.7f, 16.8f),
                    Rect.MinMaxRect(6.7f, 10.2f, 29.2f, 16.8f), Rect.MinMaxRect(-19.8f, -11.2f, -14.9f, 10.2f),
                    Rect.MinMaxRect(14.9f, -11.2f, 19.8f, 10.2f), Rect.MinMaxRect(-29.2f, -16.8f, 29.2f, -11.2f) };
                var pave = new MB();
                foreach (var q in rects)
                    pave.Box(new Vector3(q.center.x, -0.02f, q.center.y), new Vector3(q.width, 0.1f, q.height),
                        new Color32(255, 255, 255, 255));
                var go = Mats.MakeObj("Paving", pave.ToMesh("zoopave"), pm, root, false);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
                foreach (var q in rects)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(q.center.x, -0.02f, q.center.y);
                    bc.size = new Vector3(q.width, 0.1f, q.height);
                }
                var asp = new MB();
                asp.Box(new Vector3(0, -0.035f, (37.4f + front) * 0.5f), new Vector3(lot.width - 0.2f, 0.1f, front - 37.4f), C("565a64"));
                EnvArt.Obj("DropOff", asp, root, Vector3.zero, 0).GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                var line = new MB();
                for (int i = 0; i < 6; i++)
                    line.Box(new Vector3(12.2f + i * 3.1f, 0.02f, 40.4f), new Vector3(0.12f, 0.03f, 5.2f), C("f0f0e6"));
                for (int i = 0; i < 8; i++)
                    line.Box(new Vector3(-3.6f + i * 1.03f, 0.02f, (38f + front) * 0.5f), new Vector3(0.55f, 0.03f, front - 39.2f),
                        C("f0f0e6"));
                // paw prints lead the way round
                void Paw(Vector3 p, float yaw)
                {
                    line.Push(p, Quaternion.Euler(0, yaw, 0));
                    line.Cylinder(new Vector3(0, 0.03f, -0.05f), 0.012f, 0.17f, 0.17f, 14, C("8a6a44"));
                    for (int k = 0; k < 4; k++)
                        line.Cylinder(new Vector3(-0.21f + k * 0.14f, 0.03f, k == 0 || k == 3 ? 0.13f : 0.21f), 0.012f, 0.07f, 0.07f, 10,
                            C("8a6a44"));
                    line.Pop();
                }
                for (int i = 0; i < 9; i++)
                {
                    Paw(new Vector3((i % 2 == 0 ? -4.6f : -4.0f), 0, 32f - i * 1.7f), 180);
                    Paw(new Vector3(-8f - i * 1.05f, 0, i % 2 == 0 ? 13.2f : 13.8f), -90);
                    Paw(new Vector3(i % 2 == 0 ? -17.6f : -17f, 0, 9f - i * 2.1f), 180);
                    Paw(new Vector3(-13f + i * 3.2f, 0, i % 2 == 0 ? -14.3f : -13.7f), 90);
                    Paw(new Vector3(i % 2 == 0 ? 17.6f : 17f, 0, -9f + i * 2.1f), 0);
                }
                EnvArt.Obj("ZooLines", line, root, Vector3.zero, 0, false).GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>The gate, the huts and the hedge along the street.</summary>
        static void ZooGate(Transform root, System.Random r, ParkView pv)
        {
            // ================================================== gate, huts, the hedge along the street
            ZooGate(root, r);
            ZooHut(root, new Vector3(10.2f, 0, 35.4f), 0, "TICKETS", C("c8402e"));
            ZooHut(root, new Vector3(-10.2f, 0, 35.4f), 0, "LOST PARENTS", C("2f7fb0"));
            foreach (var s in new[] { -1f, 1f })
            {
                ZooHedge(root, r, s * 12.2f, 35.6f, s * 29.4f, 35.6f, 1.15f);
                ZBox(ZCols(root, "HedgeCol"), new Vector3(s * 7.4f, 0, 35.7f), new Vector3(s * 29.7f, 0, 35.7f), 0, 5f, 0.5f);
                var fl = new MB();
                HouseArt.Flowers(fl, new Vector3(s * 20.8f, 0, 36.5f), 17f, 0.8f, r);
                EnvArt.Obj("FrontFlowers", fl, root, Vector3.zero, 0, false);
                Color32[] fcs = { C("e0563a"), C("ffd23f"), C("4aa85a"), C("2f94bc") };
                for (int i = 0; i < 4; i++) pv.Flag(new Vector3(s * (14.4f + i * 4.6f), 0, 37.0f), fcs[(i + (s > 0 ? 2 : 0)) % 4]);
            }
            // the topiary elephant in its flower bed
            {
                var bed = new MB();
                var c = new Vector3(0, 0, 25.4f);
                bed.Cylinder(c, 0.42f, 2.5f, 2.42f, 32, ZooStone);
                bed.Cylinder(c + Vector3.up * 0.3f, 0.14f, 2.25f, 2.25f, 32, C("6a4a32"));
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.698f;
                    HouseArt.Flowers(bed, c + new Vector3(Mathf.Cos(a) * 1.95f, 0.42f, Mathf.Sin(a) * 1.95f), 0.8f, 0.6f, r);
                }
                var bo = EnvArt.Obj("TopiaryBed", bed, root, Vector3.zero, 0, false);
                var bc = bo.AddComponent<CapsuleCollider>();
                bc.center = c + Vector3.up * 0.3f;
                bc.radius = 2.5f;
                bc.height = 6.2f;
                var tp = new MB();
                ZooArt.Statue(tp, Kind.Elephant, c + Vector3.up * 0.4f, 18f, 0.78f, C("56a03e"));
                for (int i = 0; i < tp.UV.Count; i++) tp.UV[i] *= 1.4f;
                EnvArt.Obj("Topiary", tp, root, Vector3.zero, 0, false, HouseArt.HedgeMat);
            }
            SignPost(root, new Vector3(3.6f, 0.03f, 18.6f), ("ELEPHANTS", 180, C("6a7a94")), ("GIRAFFES", 0, C("d08a2e")),
                ("LIONS", 128, C("b8602c")), ("PANDAS", 90, C("3a3a44")), ("HIPPOS", 58, C("8c6a90")), ("MONKEYS", 20, C("8a5a34")),
                ("PENGUINS", 160, C("2f7fb0")), ("RAINFOREST HOUSE", 90, C("2e7a44")));
            {
                // the zoo map
                var m = new MB();
                foreach (var sx in new[] { -1.2f, 1.2f }) m.Cylinder(new Vector3(sx, 0, 0), 2.6f, 0.07f, 0.07f, 8, C("7a5636"));
                m.RoundBox(new Vector3(0, 1.7f, 0), new Vector3(2.7f, 1.8f, 0.1f), 0.04f, C("f4ecd2"), 1);
                m.Box(new Vector3(0, 1.7f, 0.055f), new Vector3(2.4f, 1.5f, 0.02f), C("a8dc9a"));
                void Pl(float x, float y, float w, float h, Color32 c) =>
                    m.Box(new Vector3(x, 1.7f + y, 0.07f), new Vector3(w, h, 0.02f), c);
                Pl(0, 0.05f, 0.7f, 0.36f, C("2e7a44"));
                Pl(-0.75f, -0.42f, 0.7f, 0.4f, C("8a98ac"));
                Pl(0.75f, -0.42f, 0.7f, 0.4f, C("e8b050"));
                Pl(-0.95f, 0.14f, 0.26f, 0.2f, C("ff8fa8"));
                Pl(-0.95f, -0.08f, 0.26f, 0.18f, C("6ac8e8"));
                Pl(0.95f, 0.14f, 0.26f, 0.2f, C("8a5a34"));
                Pl(0.95f, -0.08f, 0.26f, 0.18f, C("d8b07c"));
                Pl(-0.75f, 0.52f, 0.6f, 0.3f, C("c8702c"));
                Pl(0, 0.52f, 0.6f, 0.3f, C("6aa23a"));
                Pl(0.75f, 0.52f, 0.6f, 0.3f, C("8c6a90"));
                Pl(0, -0.5f, 0.2f, 0.4f, C("e6d8bc"));
                Pl(0.02f, -0.66f, 0.12f, 0.06f, C("e0402e"));
                EnvArt.Obj("ZooMap", m, root, new Vector3(-5.4f, 0.03f, 31.4f), 62);
                Label(root, "YOU ARE HERE. THE LION IS NOT.", new Vector3(-5.4f, 2.86f, 31.4f), 62, 0.2f, H("2e4a30"));
            }
        }

        /// <summary>Rock all round the back and the sides, tall trees behind it.</summary>
        static void ZooRocks(Transform root, System.Random r)
        {
            // ================================================== rock all round the back and the sides
            RockWall(root, r, new Vector3(-ZooX, 0, ZooBack), new Vector3(ZooX, 0, ZooBack), 3.0f, ZooRock);
            foreach (var s in new[] { -1f, 1f })
            {
                RockWall(root, r, new Vector3(s * ZooX, 0, ZooBack), new Vector3(s * ZooX, 0, -0.5f), 2.6f, ZooRock, 0.7f);
                RockWall(root, r, new Vector3(s * ZooX, 0, -0.5f), new Vector3(s * ZooX, 0, 10.4f), 2.2f, ZooRock, 0.7f);
                RockWall(root, r, new Vector3(s * ZooX, 0, 10.4f), new Vector3(s * ZooX, 0, 35.4f), 1.7f, ZooRock, 0.7f);
            }

            // tall trees between the pens and the ocean park's big white hall, a few on the other side
            for (int i = 0; i < 13; i++)
            {
                var tr = NatureArt.Tree(i % 3 == 2 ? NatureArt.Kind.Round
                    : NatureArt.Kind.Pine, r, false, 1.25f + 0.35f * (float)r.NextDouble()) ?? Tree(r);
                TreeObj(root, tr, new Vector3(29.5f, 0, -34.4f + i * 5.2f + (float)r.NextDouble()), (float)r.NextDouble() * 360f);
            }
        }

        static void ElephantPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== ELEPHANTS
            {
                var pen = Rect.MinMaxRect(-28.7f, 17.3f, -7.2f, 32.9f);
                LogFence(root, 1.25f, ZooWood, new Vector3(-29f, 0, 17f), new Vector3(-6.9f, 0, 17f), new Vector3(-6.9f, 0, 33.2f),
                    new Vector3(-29f, 0, 33.2f));
                Patch(gm, new Vector3(-18f, 0.012f, 25.1f), 11.4f, 8.3f, 5f, 0.03f, 3, ZooSand, C("dcc080"));
                Patch(gm, new Vector3(-13.2f, 0.02f, 21.4f), 3.4f, 2.2f, 2.4f, 0.1f, 4, ZooSand2, C("dcc080"));
                PondPatch(gm, new Vector3(-23.6f, 0.02f, 21.4f), 3.0f, 2.2f, 5, C("a88a54"));
                Baobab(root, r, new Vector3(-24.8f, 0, 29.2f), 5.4f);
                var bm = new MB();
                Boulder(bm, new Vector3(-10.2f, 0.4f, 30.4f), new Vector3(1.3f, 1.1f, 1.0f), r, ZooRed);
                Boulder(bm, new Vector3(-11.8f, 0.2f, 31.2f), new Vector3(0.8f, 0.6f, 0.7f), r, ZooRed);
                Boulder(bm, new Vector3(-27.4f, 0.3f, 24.6f), new Vector3(0.9f, 0.8f, 1.0f), r, ZooRed);
                // the hay rack
                for (int i = 0; i < 4; i++)
                    bm.Cylinder(new Vector3(-17.4f + (i % 2) * 2.2f, 0, 30.6f + (i / 2) * 1.1f), 1.9f, 0.07f, 0.07f, 8, C("7a5636"));
                bm.Box(new Vector3(-16.3f, 1.9f, 31.15f), new Vector3(2.7f, 0.1f, 1.7f), C("8a6242"));
                for (int i = 0; i < 9; i++)
                    bm.Sphere(new Vector3(-17.2f + i * 0.23f, 0.5f + 0.18f * Mathf.Sin(i * 2f), 31.1f + 0.2f * Mathf.Cos(i * 3f)),
                        new Vector3(0.5f, 0.42f, 0.5f), Mats.Shade(C("e8cc6a"), 0.9f + 0.2f * (float)r.NextDouble()), 5, 7);
                EnvArt.Obj("ElephantRocks", bm, root, Vector3.zero, 0, false);
                var no = new List<Vector3> { new Vector3(-24.8f, 29.2f, 1.3f), new Vector3(-10.8f, 30.6f, 1.7f),
                    new Vector3(-16.3f, 31.2f, 1.5f), new Vector3(-23.6f, 21.4f, 1.4f) };
                zv.Add(Kind.Elephant, Mode.Walk, pen, 0, 1.08f, no, new Vector3(-12.4f, 0, 24.5f), 120);
                zv.Add(Kind.Elephant, Mode.Walk, pen, 0, 0.95f, no, new Vector3(-19.4f, 0, 24.8f), 200);
                zv.Add(Kind.Elephant, Mode.Walk, pen, 0, 0.5f, no, new Vector3(-16.4f, 0, 21.4f), 160);
                InfoBoard(root, new Vector3(-13.5f, 0.03f, 16.2f), 180, "ELEPHANTS", "They never forget.\nEspecially not unpaid tickets.",
                    Kind.Elephant, 0.12f);
                InfoBoard(root, new Vector3(-6.0f, 0.03f, 21.5f), 90, "ELEPHANTS", "Splash zone. You were warned.", Kind.Elephant, 0.12f);
            }
        }

        /// <summary>Giraffes and zebras.</summary>
        static void SavannaPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== GIRAFFES + ZEBRAS
            {
                var pen = Rect.MinMaxRect(7.2f, 17.3f, 28.7f, 32.9f);
                LogFence(root, 1.25f, ZooWood, new Vector3(29f, 0, 17f), new Vector3(6.9f, 0, 17f), new Vector3(6.9f, 0, 33.2f),
                    new Vector3(29f, 0, 33.2f));
                Patch(gm, new Vector3(18f, 0.012f, 25.1f), 11.4f, 8.3f, 5f, 0.03f, 13, C("d8cc78"), C("b4c060"));
                Patch(gm, new Vector3(15.2f, 0.02f, 22.6f), 4.2f, 2.4f, 2.4f, 0.1f, 14, C("e6d08a"), C("d8cc78"));
                PondPatch(gm, new Vector3(24.4f, 0.02f, 29.2f), 2.6f, 1.7f, 15, C("b89a5e"));
                Acacia(root, r, new Vector3(9.6f, 0, 30.4f), 5.6f);
                Acacia(root, r, new Vector3(26.6f, 0, 20.2f), 5.0f);
                Acacia(root, r, new Vector3(19.0f, 0, 31.4f), 4.6f);
                var bm = new MB();
                Boulder(bm, new Vector3(13.6f, 0.3f, 31.2f), new Vector3(0.9f, 0.8f, 0.7f), r, ZooRed);
                ZooArt.Loft(bm, new[] { new Vector3(22.2f, 0, 19.6f), new Vector3(22.2f, 0.7f, 19.6f), new Vector3(22.3f, 1.3f, 19.6f),
                    new Vector3(22.35f, 1.6f, 19.6f) },
                    new[] { new Vector2(0.75f, 0.75f), new Vector2(0.48f, 0.5f), new Vector2(0.3f, 0.3f), new Vector2(0.05f, 0.05f) }, 9, 2,
                    (u, v) => Mathf.Repeat(v * 4.5f, 1f) < 0.4f ? C("a8703e") : C("ba824c"));
                // a feeding basket up where giraffes eat
                bm.Cylinder(new Vector3(17.6f, 0, 27.6f), 4.0f, 0.09f, 0.08f, 9, C("7a5636"));
                bm.Cylinder(new Vector3(17.6f, 3.7f, 27.6f), 0.5f, 0.5f, 0.68f, 14, C("8a6242"));
                for (int i = 0; i < 9; i++)
                    bm.Sphere(new Vector3(17.6f + 0.4f * Mathf.Cos(i * 2.4f), 4.25f, 27.6f + 0.4f * Mathf.Sin(i * 2.4f)),
                        new Vector3(0.24f, 0.17f, 0.24f), Mats.Shade(C("6aa83a"), 0.85f + 0.3f * (float)r.NextDouble()), 5, 7);
                EnvArt.Obj("SavannaRocks", bm, root, Vector3.zero, 0, false);
                var no = new List<Vector3> { new Vector3(9.6f, 30.4f, 0.9f), new Vector3(26.6f, 20.2f, 0.9f),
                    new Vector3(19.0f, 31.4f, 0.9f), new Vector3(13.6f, 31.2f, 0.9f), new Vector3(22.2f, 19.6f, 0.9f),
                    new Vector3(17.6f, 27.6f, 0.5f), new Vector3(24.4f, 29.2f, 1.0f) };
                zv.Add(Kind.Giraffe, Mode.Walk, pen, 0, 1.05f, no, new Vector3(14.2f, 0, 26.4f), 60);
                zv.Add(Kind.Giraffe, Mode.Walk, pen, 0, 0.95f, no, new Vector3(21.6f, 0, 25.4f), 230);
                zv.Add(Kind.Giraffe, Mode.Walk, pen, 0, 0.6f, no, new Vector3(11.0f, 0, 21.0f), 150);
                for (int i = 0; i < 4; i++) zv.Add(Kind.Zebra, Mode.Walk, pen, 0, i == 3 ? 0.68f : 1f, no);
                InfoBoard(root, new Vector3(13.5f, 0.03f, 16.2f), 180, "GIRAFFES", "Good view of the parking lot.", Kind.Giraffe, 0.09f);
                InfoBoard(root, new Vector3(22.5f, 0.03f, 16.2f), 180, "ZEBRAS",
                    "Black with white stripes.\nOr was it the other way round?", Kind.Zebra, 0.24f);
                InfoBoard(root, new Vector3(6.0f, 0.03f, 29.5f), -90, "GIRAFFES", "Please don't offer them your hat.", Kind.Giraffe, 0.09f);
            }
        }

        static void FlamingoPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== FLAMINGOS
            {
                LogFence(root, 0.95f, C("e8dcc0"), new Vector3(-29f, 0, 10.1f), new Vector3(-20.1f, 0, 10.1f),
                    new Vector3(-20.1f, 0, -0.4f));
                RockWall(root, r, new Vector3(-29.2f, 0, -0.7f), new Vector3(-20.3f, 0, -0.7f), 1.9f, ZooRock, 0.6f);
                Patch(gm, new Vector3(-24.6f, 0.012f, 4.9f), 4.7f, 5.0f, 4f, 0.03f, 23, ZooSand, C("d8c890"));
                PondPatch(gm, new Vector3(-24.6f, 0.02f, 4.7f), 3.4f, 3.6f, 24, C("ecdcae"));
                var bm = new MB();
                Reeds(bm, r, new Vector3(-27.4f, 0, 1.6f), 0.7f, 26);
                Reeds(bm, r, new Vector3(-27.6f, 0, 8.2f), 0.7f, 26);
                Reeds(bm, r, new Vector3(-21.4f, 0, 1.0f), 0.4f, 14);
                Boulder(bm, new Vector3(-24.2f, 0.1f, 4.4f), new Vector3(0.7f, 0.35f, 0.6f), r, ZooRock);
                EnvArt.Obj("Reeds", bm, root, Vector3.zero, 0, false);
                PalmTree(root, new Vector3(-28.0f, 0, 5.2f), r, 0.95f);
                var no = new List<Vector3> { new Vector3(-24.2f, 4.4f, 0.6f), new Vector3(-28.0f, 5.2f, 0.4f) };
                for (int i = 0; i < 8; i++)
                    zv.Add(Kind.Flamingo, Mode.Wade, Rect.MinMaxRect(-27.6f, 1.3f, -21.4f, 8.6f), 0.01f,
                        0.9f + 0.2f * (float)r.NextDouble(), no);
                zv.Ripple(new Vector3(-23f, 0.07f, 6.2f), 1f);
                zv.Ripple(new Vector3(-26f, 0.07f, 3.2f), 1f);
                InfoBoard(root, new Vector3(-19.2f, 0.03f, 5.0f), 90, "FLAMINGOS", "Pink from eating shrimp.\nYou are what you eat.",
                    Kind.Flamingo, 0.24f);
            }
        }

        /// <summary>A pool behind glass, an ice floe behind it.</summary>
        static void PenguinPool(Transform root, System.Random r, ZooView zv)
        {
            // ================================================== PENGUINS: a pool behind glass, an ice floe behind it
            {
                const float wy = 1.15f, top = 1.32f;
                var pool = Rect.MinMaxRect(-25.3f, -10.7f, -20.3f, -1.3f);
                GlassFence(root, 0.3f, 2.0f, C("dce8ee"), new Vector3(-20.1f, 0, -1.0f), new Vector3(-20.1f, 0, -11f),
                    new Vector3(-29.2f, 0, -11f));
                var bm = new MB();
                Color32 ice = C("eef8fc"), ice2 = C("cfe8f2");
                bm.Box(new Vector3(-22.8f, 0.03f, -6f), new Vector3(5.2f, 0.06f, 9.6f), C("7ac4e0"));
                bm.Box(new Vector3(-25.4f, wy * 0.5f, -6f), new Vector3(0.3f, wy, 9.8f), ice2);
                bm.Box(new Vector3(-27.3f, top * 0.5f, -6f), new Vector3(3.9f, top, 9.7f), ice);
                for (int i = 0; i < 11; i++)
                    Boulder(bm, new Vector3(-25.5f + 0.2f * Mathf.Sin(i * 2.1f), top * 0.62f, -10.4f + i * 0.9f),
                        new Vector3(0.55f, 0.72f, 0.6f), r, i % 2 == 0 ? ice
                            : ice2, 0);
                for (int i = 0; i < 7; i++)
                    Boulder(bm, new Vector3(-28.9f, top + 0.3f, -10.2f + i * 1.45f),
                        new Vector3(0.8f, 1.2f + 0.9f * Mathf.Abs(Mathf.Sin(i * 1.7f)), 0.95f), r, i % 2 == 0 ? ice
                            : ice2, 0);
                bm.Push(new Vector3(-25.0f, 1.55f, -3.2f), Quaternion.Euler(0, 90, 0));
                HouseArt.Beam(bm, new Vector3(0, 0.55f, -1.4f), new Vector3(0, -0.36f, 1.0f), 0.9f, 0.08f, C("6ac8e8"));
                foreach (var s in new[] { -1f, 1f })
                    HouseArt.Beam(bm, new Vector3(s * 0.46f, 0.68f, -1.4f), new Vector3(s * 0.46f, -0.22f, 1.0f), 0.08f, 0.22f,
                        C("ff8a3a"));
                bm.Pop();
                EnvArt.Obj("PenguinIce", bm, root, Vector3.zero, 0, false);
                if (penguinWater == null)
                {
                    penguinWater = Mats.Glass();
                    penguinWater.SetColor("_Tint", new Color(0.25f, 0.66f, 0.86f, 0.42f));
                }
                var wm = new MB();
                void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => wm.QuadFace(a, b, c, d, C("ffffff"));
                Q(new Vector3(pool.xMin, wy, pool.yMin), new Vector3(pool.xMin, wy, pool.yMax), new Vector3(pool.xMax, wy, pool.yMax),
                    new Vector3(pool.xMax, wy, pool.yMin));
                Q(new Vector3(pool.xMax, 0.05f, pool.yMin), new Vector3(pool.xMax, wy, pool.yMin), new Vector3(pool.xMax, wy, pool.yMax),
                    new Vector3(pool.xMax, 0.05f, pool.yMax));
                Q(new Vector3(pool.xMin, 0.05f, pool.yMin), new Vector3(pool.xMin, wy, pool.yMin), new Vector3(pool.xMax, wy, pool.yMin),
                    new Vector3(pool.xMax, 0.05f, pool.yMin));
                Mats.MakeObj("PenguinWater", wm.ToMesh("penguinwater"), penguinWater, root, false);
                for (int i = 0; i < 5; i++) zv.Add(Kind.Penguin, Mode.Swim, pool, 0.62f, 1f);
                for (int i = 0; i < 7; i++)
                    zv.Add(Kind.Penguin, Mode.Waddle, Rect.MinMaxRect(-28.0f, -10.0f, -26.0f, -1.6f), top, i == 6 ? 0.62f : 1f);
                zv.Ripple(new Vector3(-22.4f, wy + 0.02f, -4f), 1f);
                zv.Ripple(new Vector3(-23.4f, wy + 0.02f, -8.4f), 1f);
                InfoBoard(root, new Vector3(-19.2f, 0.03f, -9.6f), 90, "PENGUINS", "Always dressed for the office.\nNever once turned up.",
                    Kind.Penguin, 0.42f);
            }
        }

        static void MonkeyIsland(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== MONKEYS
            {
                GlassFence(root, 0.5f, 2.5f, ZooStone, new Vector3(29.2f, 0, 10.1f), new Vector3(20.1f, 0, 10.1f),
                    new Vector3(20.1f, 0, -0.4f));
                RockWall(root, r, new Vector3(29.2f, 0, -0.7f), new Vector3(20.3f, 0, -0.7f), 2.4f, ZooRock, 0.6f);
                Patch(gm, new Vector3(24.6f, 0.012f, 4.9f), 4.7f, 5.0f, 4f, 0.03f, 33, C("c89a5e"), C("a8b45a"));
                var bm = new MB();
                var perch = new List<Vector3>();
                Color32 lg = C("8a6242"), rope = C("d8bc84");
                (float x, float z, float h)[] poles = { (21.9f, 2.2f, 2.6f), (24.4f, 1.6f, 3.9f), (27.4f, 2.4f, 3.2f), (22.4f, 7.6f, 3.4f),
                    (25.2f, 5.0f, 4.6f), (27.6f, 7.8f, 2.7f) };
                foreach (var (x, z, h) in poles)
                {
                    bm.Cylinder(new Vector3(x, 0, z), h, 0.14f, 0.11f, 10, lg);
                    bm.Cylinder(new Vector3(x, h, z), 0.09f, 0.55f, 0.55f, 14, C("a87c50"));
                    perch.Add(new Vector3(x, h + 0.09f, z));
                    bm.Cylinder(new Vector3(x, h * 0.55f, z), 0.08f, 0.45f, 0.45f, 12, C("a87c50"));
                    perch.Add(new Vector3(x + 0.32f, h * 0.55f + 0.08f, z));
                }
                for (int i = 0; i < 6; i++)
                {
                    var a = poles[i];
                    var b = poles[(i + 2) % 6];
                    Vector3 p = new Vector3(a.x, a.h * 0.92f, a.z), q = new Vector3(b.x, b.h * 0.92f, b.z);
                    var l = new List<Vector3>();
                    var rr = new List<float>();
                    for (int k = 0; k <= 10; k++)
                    {
                        float u = k / 10f;
                        l.Add(Vector3.Lerp(p, q, u) - Vector3.up * (0.5f * Mathf.Sin(u * Mathf.PI)));
                        rr.Add(0.028f);
                    }
                    bm.Tube(l, rr, 6, rope);
                }
                perch.Add(new Vector3(23.2f, 0.02f, 4.4f));
                perch.Add(new Vector3(26.6f, 0.02f, 3.8f));
                perch.Add(new Vector3(24.0f, 0.02f, 8.6f));
                perch.Add(new Vector3(21.4f, 0.02f, 5.2f));
                Boulder(bm, new Vector3(28.0f, 0.4f, 5.2f), new Vector3(0.9f, 0.8f, 1.0f), r, ZooRock);
                perch.Add(new Vector3(27.9f, 1.08f, 5.2f));
                for (int i = 0; i < 4; i++)
                    bm.Tube(new[] { new Vector3(23.6f + i * 0.35f, 0.05f, 6.4f), new Vector3(23.7f + i * 0.35f, 0.09f, 6.55f),
                        new Vector3(23.85f + i * 0.35f, 0.06f, 6.62f) }, new[] { 0.015f, 0.04f, 0.012f }, 6, C("ffd83a"));
                EnvArt.Obj("MonkeyFrame", bm, root, Vector3.zero, 0, false);
                // the tyre swing, with somebody on it
                bm = new MB();
                bm.Tube(new[] { Vector3.zero, new Vector3(0, -1.75f, 0) }, new[] { 0.025f, 0.025f }, 6, rope);
                bm.Push(new Vector3(0, -2.15f, 0), Quaternion.Euler(90f, 0, 0));
                bm.Torus(Vector3.zero, 0.36f, 0.12f, 20, 9, C("2e2e34"));
                bm.Pop();
                var arm = new MB();
                arm.Tube(new[] { new Vector3(25.2f, 3.7f, 5.0f), new Vector3(23.4f, 3.4f, 6.0f) }, new[] { 0.09f, 0.06f }, 8, lg);
                EnvArt.Obj("SwingArm", arm, root, Vector3.zero, 0, false);
                var sw = EnvArt.Obj("TyreSwing", bm, root, new Vector3(23.4f, 3.35f, 6.0f), 0, false);
                zv.Swing(sw.transform, 24f);
                var rider = ZooArt.Build(Kind.Monkey, sw.transform, 0.9f);
                rider.tf.localPosition = new Vector3(0, -2.5f, 0);
                rider.armL.localRotation = Quaternion.Euler(-165f, 0, 12f);
                rider.armR.localRotation = Quaternion.Euler(-165f, 0, -12f);
                for (int i = 0; i < 6; i++)
                {
                    var b = zv.Add(Kind.Monkey, Mode.Climb, Rect.MinMaxRect(20.6f, 0.2f, 28.8f, 9.6f), 0, i > 3 ? 0.7f : 1f, null,
                        perch[i * 2]);
                    b.perches = perch;
                    b.at = i * 2;
                }
                InfoBoard(root, new Vector3(19.2f, 0.03f, 5.0f), -90, "MONKEYS", "Hold on to your phone.\nAnd your sandwich.", Kind.Monkey,
                    0.42f);
            }
        }

        /// <summary>Meerkats and tortoises.</summary>
        static void MeerkatPens(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== MEERKATS + TORTOISES
            {
                GlassFence(root, 0.62f, 1.15f, ZooStone, new Vector3(20.1f, 0, -1.0f), new Vector3(20.1f, 0, -11f),
                    new Vector3(29.2f, 0, -11f));
                Patch(gm, new Vector3(24.6f, 0.012f, -6.0f), 4.7f, 4.9f, 5f, 0.02f, 43, ZooSand, ZooSand2);
                var bm = new MB();
                var holes = new[] { new Vector3(21.6f, 0, -3.0f), new Vector3(22.6f, 0, -5.4f), new Vector3(21.5f, 0, -7.6f),
                    new Vector3(23.8f, 0, -9.4f), new Vector3(24.6f, 0, -3.6f), new Vector3(26.2f, 0, -9.0f),
                    new Vector3(24.2f, 0, -7.0f) };
                foreach (var h in holes)
                {
                    bm.Torus(h + Vector3.up * 0.03f, 0.24f, 0.11f, 16, 6, C("c89a58"));
                    bm.Cylinder(h + Vector3.up * 0.02f, 0.02f, 0.2f, 0.2f, 14, C("3a2a1c"));
                }
                Boulder(bm, new Vector3(27.8f, 0.4f, -3.0f), new Vector3(1.0f, 0.9f, 0.9f), r, ZooRed, 0.1f);
                Boulder(bm, new Vector3(28.2f, 0.3f, -6.8f), new Vector3(0.8f, 0.6f, 1.1f), r, ZooRed, 0.1f);
                Boulder(bm, new Vector3(26.7f, 0.15f, -2.2f), new Vector3(0.6f, 0.4f, 0.5f), r, ZooRed, 0.1f);
                foreach (var (x, z, h) in new[] { (27.0f, -5.2f, 1.7f), (28.4f, -9.6f, 2.1f), (22.0f, -1.7f, 1.2f) })
                {
                    bm.Capsule(new Vector3(x, h * 0.5f, z), h, 0.17f, C("4e9a4a"), 10);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        bm.Tube(new[] { new Vector3(x, h * 0.42f + s * 0.12f, z), new Vector3(x + s * 0.4f, h * 0.45f + s * 0.12f, z),
                            new Vector3(x + s * 0.43f, h * 0.75f + s * 0.1f, z) }, new[] { 0.09f, 0.1f, 0.08f }, 8, C("5aa854"));
                    }
                    bm.Sphere(new Vector3(x, h + 0.02f, z), new Vector3(0.09f, 0.06f, 0.09f), C("ff7a9a"), 5, 7);
                }
                EnvArt.Obj("Burrows", bm, root, Vector3.zero, 0, false);
                foreach (var h in holes)
                    zv.Add(Kind.Meerkat, Mode.Peek, Rect.MinMaxRect(20.5f, -10.6f, 28.8f, -1.2f), 0.02f, 1.25f, null, h);
                var no = new List<Vector3> { new Vector3(27.8f, -3.0f, 1.0f), new Vector3(28.2f, -6.8f, 1.0f),
                    new Vector3(27.0f, -5.2f, 0.4f), new Vector3(28.4f, -9.6f, 0.4f) };
                foreach (var h in holes) no.Add(new Vector3(h.x, h.z, 0.3f));
                zv.Add(Kind.Tortoise, Mode.Walk, Rect.MinMaxRect(20.6f, -10.5f, 28.4f, -1.3f), 0.015f, 1.1f, no,
                    new Vector3(25.6f, 0, -5.4f));
                zv.Add(Kind.Tortoise, Mode.Walk, Rect.MinMaxRect(20.6f, -10.5f, 28.4f, -1.3f), 0.015f, 0.8f, no,
                    new Vector3(22.8f, 0, -8.0f));
                InfoBoard(root, new Vector3(19.2f, 0.03f, -5.0f), -90, "MEERKATS", "They saw you first.", Kind.Meerkat, 0.6f);
                InfoBoard(root, new Vector3(25.5f, 0.03f, -11.9f), 180, "GIANT TORTOISES",
                    "Older than your landlord.\nFaster than the post.", Kind.Tortoise, 0.34f);
            }
        }

        /// <summary>Lions, pandas and hippos along the back.</summary>
        static void BackPens(Transform root, System.Random r, ZooView zv, MB gm)
        {
            // ================================================== LIONS, PANDAS, HIPPOS along the back
            GlassFence(root, 0.5f, 2.6f, ZooStone, new Vector3(-29.2f, 0, -17f), new Vector3(29.2f, 0, -17f));
            RockWall(root, r, new Vector3(-10f, 0, -17.7f), new Vector3(-10f, 0, ZooBack), 2.6f, ZooRock, 0.7f);
            RockWall(root, r, new Vector3(10f, 0, -17.7f), new Vector3(10f, 0, ZooBack), 2.6f, ZooRock, 0.7f);
            {
                Patch(gm, new Vector3(-19.8f, 0.012f, -26.2f), 9.3f, 9.0f, 5f, 0.03f, 53, C("e0c484"), C("c4b868"));
                PondPatch(gm, new Vector3(-14.0f, 0.02f, -21.4f), 2.2f, 1.6f, 54, C("b89a5e"));
                // the lions' rock: a den below, a ledge to survey the kingdom from
                var bm = new MB();
                var pr = C("c09a78");
                Boulder(bm, new Vector3(-23.6f, 0.8f, -31.8f), new Vector3(2.2f, 1.9f, 1.8f), r, pr, 0.2f);
                Boulder(bm, new Vector3(-17.8f, 0.8f, -32.0f), new Vector3(1.9f, 1.8f, 1.7f), r, pr, 0.2f);
                Boulder(bm, new Vector3(-20.6f, 2.5f, -32.2f), new Vector3(3.6f, 0.85f, 2.0f), r, pr, 0.2f);
                Boulder(bm, new Vector3(-20.2f, 2.3f, -29.6f), new Vector3(1.6f, 0.5f, 2.2f), r, Mats.Shade(pr, 1.06f), 0.1f);
                Boulder(bm, new Vector3(-22.6f, 3.4f, -33.4f), new Vector3(1.6f, 1.2f, 1.2f), r, pr, 0.3f);
                bm.Box(new Vector3(-20.7f, 0.9f, -33.0f), new Vector3(3.4f, 1.8f, 0.6f), C("2a2020"));
                EnvArt.Obj("PrideRock", bm, root, Vector3.zero, 0, false);
                Acacia(root, r, new Vector3(-27.2f, 0, -29.6f), 4.8f);
                Acacia(root, r, new Vector3(-12.4f, 0, -32.6f), 4.2f);
                var pen = Rect.MinMaxRect(-28.6f, -34.6f, -11.0f, -17.6f);
                var no = new List<Vector3> { new Vector3(-23.6f, -31.8f, 2.4f), new Vector3(-17.8f, -32.0f, 2.2f),
                    new Vector3(-20.6f, -31.4f, 2.6f), new Vector3(-27.2f, -29.6f, 0.6f), new Vector3(-12.4f, -32.6f, 0.6f),
                    new Vector3(-14.0f, -21.4f, 1.6f) };
                zv.Add(Kind.Lion, Mode.Walk, pen, 0, 1.25f, no, new Vector3(-20.4f, 0, -22.4f), 20);
                zv.Add(Kind.Lioness, Mode.Walk, pen, 0, 1.15f, no, new Vector3(-24.6f, 0, -24.0f), 60);
                zv.Add(Kind.Lioness, Mode.Walk, pen, 0, 1.12f, no, new Vector3(-16.4f, 0, -26.2f), 300);
                zv.Add(Kind.Lioness, Mode.Walk, pen, 0, 0.55f, no, new Vector3(-23.0f, 0, -21.0f), 0);
                zv.Add(Kind.Lioness, Mode.Walk, pen, 0, 0.52f, no, new Vector3(-18.6f, 0, -20.2f), 90);
                // the king on his ledge
                var king = zv.Add(Kind.Lioness, Mode.Walk, Rect.MinMaxRect(-20.4f, -29.4f, -20.0f, -29.0f), 2.76f, 1.1f, null,
                    new Vector3(-20.2f, 0, -29.2f), 8f);
                king.speed = 0;
                king.lie = king.lieTo = 1f;
                king.t = 1e9f;
                InfoBoard(root, new Vector3(-20f, 0.03f, -15.9f), 0, "LIONS", "Asleep 20 hours a day.\nStill the boss.", Kind.Lion, 0.28f);
            }
            {
                Patch(gm, new Vector3(0, 0.012f, -26.2f), 9.3f, 9.0f, 5f, 0.03f, 63, C("8ac85e"), C("78b850"));
                PondPatch(gm, new Vector3(5.6f, 0.02f, -22.0f), 2.0f, 1.5f, 64, C("b8b49a"));
                var bm = new MB();
                Bamboo(bm, r, new Vector3(-7.4f, 0, -31.0f), 1.7f, 3.4f, 34, 5.0f);
                Bamboo(bm, r, new Vector3(0, 0, -34.0f), 7.5f, 0.6f, 42, 5.4f);
                Bamboo(bm, r, new Vector3(7.8f, 0, -30.4f), 1.3f, 3.0f, 26, 4.6f);
                EnvArt.Obj("Bamboo", bm, root, Vector3.zero, 0, false);
                // a red pavilion on a platform
                bm = new MB();
                Color32 lac = C("c83a2a"), tile = C("3a6a5a");
                bm.Box(new Vector3(0, 0.25f, -30.2f), new Vector3(5.0f, 0.5f, 3.6f), C("b8946a"));
                foreach (var x in new[] { -2.1f, 2.1f }) foreach (var z in new[] { -31.6f, -28.8f })
                    bm.Cylinder(new Vector3(x, 0.5f, z), 2.5f, 0.12f, 0.12f, 10, lac);
                bm.Box(new Vector3(0, 2.95f, -30.2f), new Vector3(4.6f, 0.2f, 3.2f), lac);
                bm.Push(new Vector3(0, 3.0f, -30.2f), Quaternion.Euler(0, 45f, 0), new Vector3(1.25f, 1f, 1f));
                bm.Cylinder(Vector3.zero, 0.35f, 3.5f, 2.6f, 4, tile, true);
                bm.Cylinder(new Vector3(0, 0.35f, 0), 1.1f, 2.6f, 0.3f, 4, Mats.Shade(tile, 1.1f), true);
                bm.Sphere(new Vector3(0, 1.5f, 0), 0.22f, C("e8b83c"), 7, 9);
                bm.Pop();
                HouseArt.Beam(bm, new Vector3(0, 0.0f, -26.9f), new Vector3(0, 0.44f, -28.5f), 1.6f, 0.12f, C("a88458"));
                Boulder(bm, new Vector3(-3.6f, 0.2f, -24.6f), new Vector3(1.0f, 0.6f, 0.8f), r, ZooRock);
                bm.Tube(new[] { new Vector3(-6.6f, 0.3f, -23.6f), new Vector3(-4.6f, 0.36f, -21.8f) }, new[] { 0.3f, 0.26f }, 10,
                    C("8a6a48"));
                EnvArt.Obj("PandaPavilion", bm, root, Vector3.zero, 0, false);
                var no = new List<Vector3> { new Vector3(-7.4f, -31.0f, 3.2f), new Vector3(7.8f, -30.4f, 2.8f),
                    new Vector3(0, -30.2f, 3.2f), new Vector3(5.6f, -22.0f, 1.5f), new Vector3(-3.6f, -24.6f, 1.0f),
                    new Vector3(-5.6f, -22.7f, 1.4f), new Vector3(1.4f, -20.2f, 0.9f), new Vector3(-1.2f, -19.8f, 0.7f) };
                var pen = Rect.MinMaxRect(-9.0f, -33.0f, 9.0f, -17.7f);
                zv.Add(Kind.PandaSit, Mode.Sit, pen, 0, 1.2f, null, new Vector3(1.4f, 0, -20.2f), 6f);
                zv.Add(Kind.PandaSit, Mode.Sit, pen, 0, 0.72f, null, new Vector3(-1.2f, 0, -19.8f), -12f);
                zv.Add(Kind.PandaSit, Mode.Sit, pen, 0.5f, 1.1f, null, new Vector3(0.8f, 0, -29.6f), 14f);
                zv.Add(Kind.Panda, Mode.Walk, pen, 0, 1.2f, no, new Vector3(-2.4f, 0, -22.4f), 60);
                zv.Add(Kind.Panda, Mode.Walk, pen, 0, 1.1f, no, new Vector3(6.4f, 0, -25.6f), 200);
                InfoBoard(root, new Vector3(-3.2f, 0.03f, -15.9f), 0, "GIANT PANDAS", "Eat 14 hours a day.\nNo regrets.", Kind.Panda,
                    0.34f);
            }
            {
                const float wy = 1.16f;
                var pool = Rect.MinMaxRect(11.0f, -26.2f, 28.8f, -17.35f);
                Patch(gm, new Vector3(19.8f, 0.012f, -26.2f), 9.3f, 9.0f, 5f, 0.03f, 73, C("b89468"), C("a8a860"));
                var bm = new MB();
                bm.Box(new Vector3(pool.center.x, 0.03f, pool.center.y), new Vector3(pool.width, 0.06f, pool.height), C("8a9a6a"));
                for (float x = 11.2f; x < 29f; x += 1.15f)
                    Boulder(bm, new Vector3(x, 0.55f, -26.5f + 0.2f * Mathf.Sin(x * 2f)), new Vector3(0.85f, 0.85f, 0.7f), r, ZooRock);
                bm.Box(new Vector3(pool.center.x, wy * 0.5f, -26.4f), new Vector3(pool.width, wy, 0.3f), C("8a8070"));
                // the mud beach behind the pool, a bit higher, and a little waterfall
                bm.Box(new Vector3(19.9f, 0.5f, -30.9f), new Vector3(18.4f, 1.0f, 8.8f), C("b08a5e"));
                for (int i = 0; i < 6; i++)
                    bm.Sphere(new Vector3(17.5f + i * 1.3f, 1.0f, -29.6f - (i % 3) * 0.9f), new Vector3(0.9f, 0.04f, 0.6f), C("8a6844"), 4,
                        9);
                Boulder(bm, new Vector3(27.0f, 1.8f, -33.4f), new Vector3(2.0f, 2.2f, 1.5f), r, ZooRock);
                Boulder(bm, new Vector3(24.4f, 1.4f, -34.2f), new Vector3(1.6f, 1.5f, 1.1f), r, ZooRock);
                bm.Box(new Vector3(27.2f, 2.0f, -31.75f), new Vector3(0.9f, 2.4f, 0.12f), C("b8e8f4"));
                bm.Box(new Vector3(27.2f, 1.03f, -29.2f), new Vector3(1.0f, 0.06f, 5.2f), C("9adcec"));
                bm.Box(new Vector3(27.2f, 1.1f, -26.55f), new Vector3(0.9f, 0.1f, 1.0f), C("b8e8f4"));
                Reeds(bm, r, new Vector3(12.6f, 1.0f, -27.8f), 0.9f, 30);
                EnvArt.Obj("HippoBank", bm, root, Vector3.zero, 0, false);
                PalmTree(root, new Vector3(12.6f, 0.9f, -33.4f), r, 1.1f);
                PalmTree(root, new Vector3(20.6f, 0.9f, -34.2f), r, 1.0f);
                if (hippoWater == null)
                {
                    hippoWater = Mats.Glass();
                    hippoWater.SetColor("_Tint", new Color(0.34f, 0.62f, 0.5f, 0.5f));
                }
                var wm = new MB();
                wm.QuadFace(new Vector3(pool.xMin, wy, pool.yMin), new Vector3(pool.xMin, wy, pool.yMax),
                    new Vector3(pool.xMax, wy, pool.yMax), new Vector3(pool.xMax, wy, pool.yMin), C("ffffff"));
                wm.QuadFace(new Vector3(pool.xMin, 0.05f, pool.yMax), new Vector3(pool.xMin, wy, pool.yMax),
                    new Vector3(pool.xMax, wy, pool.yMax), new Vector3(pool.xMax, 0.05f, pool.yMax), C("ffffff"));
                Mats.MakeObj("HippoWater", wm.ToMesh("hippowater"), hippoWater, root, false);
                var swim = Rect.MinMaxRect(11.6f, -25.4f, 28.4f, -17.9f);
                zv.Add(Kind.Hippo, Mode.Bathe, swim, 0.06f, 1.08f, null, new Vector3(16.4f, 0, -20.6f), 30);
                zv.Add(Kind.Hippo, Mode.Bathe, swim, 0.06f, 1.0f, null, new Vector3(23.4f, 0, -21.8f), 330);
                zv.Add(Kind.Hippo, Mode.Walk, Rect.MinMaxRect(13.8f, -33.4f, 24.6f, -27.9f), 1.0f, 0.95f, null,
                    new Vector3(20.4f, 0, -30.4f), 340);
                zv.Add(Kind.Hippo, Mode.Walk, Rect.MinMaxRect(13.8f, -33.4f, 24.6f, -27.9f), 1.0f, 0.5f, null,
                    new Vector3(16.4f, 0, -29.4f), 20);
                zv.Ripple(new Vector3(18f, wy + 0.02f, -22f), 1f);
                zv.Ripple(new Vector3(25f, wy + 0.02f, -20f), 1f);
                InfoBoard(root, new Vector3(20f, 0.03f, -15.9f), 0, "HIPPOS", "That is not a log.", Kind.Hippo, 0.2f);
            }
            {
                var go = EnvArt.Obj("PenGround", gm, root, Vector3.zero, 0, false).GetComponent<MeshRenderer>();
                go.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Round the Rainforest House: jungle, macaws, snacks, benches.</summary>
        static void ZooJungle(Transform root, System.Random r, ZooView zv)
        {
            // ================================================== round the Rainforest House: jungle, macaws, snacks, benches
            foreach (var s in new[] { -1f, 1f })
            {
                PalmTree(root, new Vector3(s * 5.2f, 0, 11.6f), r, 1.05f);
                PalmTree(root, new Vector3(s * 12.8f, 0, 11.7f), r, 1.2f);
                ZooHedge(root, r, s * 6.4f, 10.9f, s * 11.6f, 10.9f, 0.7f);
                ZooHedge(root, r, s * 14.75f, -9.4f, s * 14.75f, -1.6f, 0.7f);
                ZooHedge(root, r, s * 14.75f, 1.8f, s * 14.75f, 9.4f, 0.7f);
                ZooHedge(root, r, s * 2.6f, -10.9f, s * 13.6f, -10.9f, 0.7f);
                // macaws on their stands either side of the door
                var pm = new MB();
                pm.Cylinder(Vector3.zero, 0.36f, 0.42f, 0.36f, 14, C("6a4a32"));
                pm.Cylinder(new Vector3(0, 0.36f, 0), 1.35f, 0.045f, 0.04f, 8, C("8a6242"));
                pm.Tube(new[] { new Vector3(-0.62f, 1.7f, 0), new Vector3(0.62f, 1.7f, 0) }, new[] { 0.035f, 0.035f }, 8, C("8a6242"));
                foreach (var x in new[] { -0.66f, 0.66f }) pm.Cylinder(new Vector3(x, 1.68f, 0), 0.12f, 0.08f, 0.09f, 10, C("c8ccd0"));
                var po = EnvArt.Obj("MacawStand", pm, root, new Vector3(s * 3.3f, 0.03f, 12.4f), s * 10f, false);
                var pc = po.AddComponent<BoxCollider>();
                pc.center = Vector3.up * 0.9f;
                pc.size = new Vector3(0.7f, 1.8f, 0.7f);
                foreach (var x in new[] { -0.33f, 0.3f })
                    zv.Add(Kind.Macaw, Mode.Perch, new Rect(s * 3.3f - 1f, 11.4f, 2f, 2f), 1.76f, 1.15f, null,
                        new Vector3(s * 3.3f + x, 0, 12.4f), s * 10f + x * 40f);
            }
            Kiosk(root, "BANANA SPLITS", new Vector3(-26.6f, 0.03f, 13.5f), 90, C("ffe08a"), C("e0a020"), 1);
            Kiosk(root, "LION'S SHARE BURGERS", new Vector3(26.6f, 0.03f, 13.5f), -90, C("e87a4a"), C("c8402e"), 3);
            Kiosk(root, "GIFT SAFARI", new Vector3(-11.0f, 0.03f, -12.6f), 180, C("8ac86a"), C("4a9a4a"), 3);
            foreach (var (bx, bz, by) in new[] { (-5.6f, 27.4f, 90f), (5.6f, 23.4f, -90f), (-22.6f, 15.6f, 180f), (18.2f, 15.6f, 180f),
                (-15.6f, 0f, -90f), (15.6f, 0f, 90f), (4.2f, -11.9f, 180f), (-14.6f, -12.0f, 180f) })
                EnvArt.Obj("Bench", HouseArt.Bench(C("8a5a34")), root, new Vector3(bx, 0.03f, bz), by);
            foreach (var (lx, lz, ly) in new[] { (-6.2f, 19.0f, 90f), (6.2f, 19.0f, -90f), (-6.2f, 31.8f, 90f), (6.2f, 33.0f, -90f),
                (-19.4f, 10.8f, 90f), (19.4f, 10.8f, -90f), (-15.4f, -11.6f, 180f), (15.4f, -11.6f, 180f) })
                EnvArt.Obj("ZooLight", HouseArt.StreetLight(false), root, new Vector3(lx, 0, lz), ly, false);
            {
                // balloons for sale
                var b = new MB();
                b.Box(new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.7f, 0.6f), C("e0563a"));
                b.Box(new Vector3(0, 0.94f, 0), new Vector3(1.1f, 0.06f, 0.7f), C("ffd23f"));
                foreach (var x in new[] { -0.4f, 0.4f })
                {
                    b.Push(new Vector3(x, 0.2f, 0.33f), Quaternion.Euler(90, 0, 0));
                    b.Cylinder(new Vector3(0, -0.03f, 0), 0.06f, 0.2f, 0.2f, 14, C("3a3a40"));
                    b.Pop();
                }
                Color32[] bc = { C("ff5a5a"), C("ffd23f"), C("4ac86a"), C("4aa8f0"), C("ff8ad0"), C("a878f0"), C("ff9a3a") };
                for (int i = 0; i < 15; i++)
                {
                    float a = i * 2.4f, q = 0.16f + 0.05f * i;
                    var p = new Vector3(Mathf.Cos(a) * q, 2.5f + 0.34f * Mathf.Sin(i * 1.9f) + 0.02f * i, Mathf.Sin(a) * q);
                    b.Sphere(p, new Vector3(0.2f, 0.25f, 0.2f), bc[i % 7], 8, 10);
                    b.Cone(p + Vector3.up * -0.29f, 0.06f, 0.035f, 6, bc[i % 7]);
                    b.Tube(new[] { p + Vector3.up * -0.27f, new Vector3(0, 0.98f, 0) }, new[] { 0.005f, 0.005f }, 3, C("f4f4f0"));
                }
                EnvArt.Obj("Balloons", b, root, new Vector3(5.2f, 0.03f, 27.0f), -70f, false).AddComponent<BoxCollider>().center =
                    new Vector3(0, 0.6f, 0);
            }
            foreach (var (tx, tz) in new[] { (-12.9f, 34.4f), (13.0f, 34.4f), (-28.2f, 16.4f), (28.2f, 16.4f) })
            {
                var pl = HouseArt.Planter(r, C("7a5636"));
                EnvArt.Obj("Planter", pl, root, new Vector3(tx, 0, tz), 0);
            }
        }

        /// <summary>Bus stop, parked cars, the crew's van.</summary>
        static void ZooDropOff(Transform root, LocInfo info, System.Random r, float front)
        {
            // ================================================== the drop-off: bus stop, parked cars, the crew's van
            {
                var bs = new MB();
                TownArt.BusStop(bs, Vector3.zero, 0);
                var bso = EnvArt.Obj("ZooBus", bs, root, new Vector3(7.6f, 0, front - 1.9f), 0, false);
                var bc = bso.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 1.2f, -0.6f);
                bc.size = new Vector3(3.5f, 2.4f, 0.3f);
                var cars = new MB();
                Color32[] cc = { C("4a8ad8"), C("f0c040"), C("d8484a"), C("58b878") };
                var co = ZCols(root, "ParkedCars");
                int ci = 0;
                foreach (var i in new[] { 0, 1, 3, 4 })
                {
                    float x = 13.75f + i * 3.1f;
                    int style = r.Next(4);
                    cars.Push(new Vector3(x, 0.015f, 40.4f), Quaternion.Euler(0, 180, 0));
                    TownArt.Car(cars, cc[ci++], style);
                    cars.Pop();
                    var b = co.AddComponent<BoxCollider>();
                    b.center = new Vector3(x, 0.8f, 40.4f);
                    b.size = new Vector3(1.9f, 1.6f, TownArt.CarLength(style));
                }
                EnvArt.Obj("ParkedCarsMesh", cars, root, Vector3.zero, 0, false);
            }
            info.van = new Vector3(-13f, 0, 42.6f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.08f, 38.8f), 180);
            info.trashPos = new Vector3(-7.6f, 0, 38.6f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            info.driveArea = Rect.MinMaxRect(-28.5f, 38f, 28.5f, front + 8f);
            info.visitSpots.AddRange(new[] { new Vector3(-4.4f, 0, 22f), new Vector3(-4.6f, 0, 29.4f), new Vector3(4.6f, 0, 20.8f),
                new Vector3(4.4f, 0, 31f), new Vector3(-10.6f, 0, 15.4f), new Vector3(-18.4f, 0, 15.2f), new Vector3(10.4f, 0, 15.4f),
                new Vector3(18.8f, 0, 14.6f), new Vector3(24.2f, 0, 12.2f), new Vector3(-23.6f, 0, 12.4f),
                new Vector3(-18.6f, 0, 7.4f), new Vector3(-18.6f, 0, 2.6f), new Vector3(-18.6f, 0, -4.4f), new Vector3(-18.6f, 0, -7.4f),
                new Vector3(18.6f, 0, 7.4f), new Vector3(18.6f, 0, 2.6f), new Vector3(18.6f, 0, -2.6f), new Vector3(18.6f, 0, -7.6f),
                new Vector3(-24.6f, 0, -15.2f), new Vector3(-16.6f, 0, -15.4f), new Vector3(-0.4f, 0, -15.4f), new Vector3(2.6f, 0, -15.2f),
                new Vector3(15.8f, 0, -15.4f), new Vector3(24.4f, 0, -15.2f) });
        }

        static Material penguinWater, hippoWater;
    }
}

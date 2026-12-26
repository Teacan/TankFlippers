using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The lake in the middle of Wildwood Zoo, between the animals of the front and the houses at the back: the wooden bridge
    /// the promenade crosses it on, lily pads, reeds, an island for the ducks, boats nobody may take.</summary>
    public static partial class Locations
    {
        /// <summary>The middle of the left half of the lake; the right one is its mirror image. Half sizes.</summary>
        static readonly Vector3 LakeC = new Vector3(-16.4f, 0, 31.6f);
        const float LakeRX = 11.9f, LakeRZ = 10.2f, LakeTop = 0.05f;

        static void ZooLake(Transform root, System.Random r, ZooView zv, MB gm)
        {
            ZooBridge(root);
            foreach (var s in new[] { -1f, 1f })
            {
                var c = new Vector3(LakeC.x * -s, 0, LakeC.z);
                int seed = s < 0 ? 81 : 82;
                Patch(gm, c + Vector3.up * 0.012f, LakeRX + 0.9f, LakeRZ + 0.8f, 3.4f, 0.05f, seed, C("d8c890"), C("a8b86a"));
                Patch(gm, c + Vector3.up * 0.024f, LakeRX + 0.15f, LakeRZ + 0.12f, 3.4f, 0.05f, seed, C("c8ece6"), C("e4f6f0"));
                Patch(gm, c + Vector3.up * 0.036f, LakeRX - 0.2f, LakeRZ - 0.2f, 3.4f, 0.05f, seed, C("2f96b4"), C("7cd0d8"));
                LakeShore(root, r, c, s);
                LakeWalls(root, c);
                for (int i = 0; i < 7; i++)
                    zv.Ripple(c + new Vector3(((float)r.NextDouble() - 0.5f) * 16f, LakeTop + 0.02f, ((float)r.NextDouble() - 0.5f) * 14f),
                        1.2f);
            }
            // under the bridge the two halves are one
            gm.Box(new Vector3(0, 0.02f, LakeC.z), new Vector3(9.6f, 0.03f, 15f), C("4aa8c0"));
            LakeIsland(root, r);
            LakeBoats(root, zv);
        }

        /// <summary>Planks with a rope rail, level with the ways on both ends.</summary>
        static void ZooBridge(Transform root)
        {
            var q = zooBridge;
            var mb = new MB();
            Color32 wood = C("b08a5c"), dark = C("7a5636"), rope = C("e0cc9a");
            var pr = new System.Random(4);
            int n = Mathf.RoundToInt(q.height / 0.32f);
            for (int i = 0; i < n; i++)
                mb.Box(new Vector3(0, 0.03f, q.yMin + (i + 0.5f) * q.height / n), new Vector3(q.width, 0.1f, q.height / n - 0.035f),
                    Mats.Shade(wood, 0.88f + 0.2f * (float)pr.NextDouble()));
            var go = ZCols(root, "ZooBridge");
            var floor = go.AddComponent<BoxCollider>();
            floor.center = new Vector3(0, -0.02f, q.center.y);
            floor.size = new Vector3(q.width, 0.2f, q.height);
            foreach (var s in new[] { -1f, 1f })
            {
                float x = s * (q.xMax - 0.1f);
                mb.Box(new Vector3(x, 0.12f, q.center.y), new Vector3(0.2f, 0.14f, q.height - 1.6f), dark);
                int posts = 12;
                Vector3 last = Vector3.zero;
                for (int i = 0; i <= posts; i++)
                {
                    var at = new Vector3(x, 0, Mathf.Lerp(q.yMin + 0.9f, q.yMax - 0.9f, i / (float)posts));
                    mb.Cylinder(at + Vector3.down * 0.2f, 1.36f, 0.1f, 0.085f, 9, dark);
                    mb.Sphere(at + Vector3.up * 1.18f, 0.12f, C("e8b83c"), 6, 9);
                    if (i > 0)
                        foreach (var y in new[] { 0.55f, 1.02f })
                        {
                            var mid = (at + last) * 0.5f + Vector3.up * (y - 0.12f);
                            mb.Tube(new[] { last + Vector3.up * y, Vector3.Lerp(last + Vector3.up * y, mid, 0.62f) + Vector3.down * 0.02f,
                                mid,
                                Vector3.Lerp(at + Vector3.up * y, mid, 0.62f) + Vector3.down * 0.02f, at + Vector3.up * y },
                                new[] { 0.03f, 0.03f, 0.03f, 0.03f, 0.03f }, 6, rope);
                        }
                    last = at;
                }
                ZBox(go, new Vector3(x, 0, q.yMin + 0.8f), new Vector3(x, 0, q.yMax - 0.8f), 0, 1.25f, 0.2f);
                // lanterns on the ends
                foreach (var z in new[] { q.yMin + 0.9f, q.yMax - 0.9f })
                {
                    mb.Cylinder(new Vector3(x, 1.1f, z), 1.1f, 0.06f, 0.05f, 8, dark);
                    mb.RoundBox(new Vector3(x, 2.3f, z), new Vector3(0.26f, 0.32f, 0.26f), 0.05f, G("ffe9a0"), 1);
                    mb.Cylinder(new Vector3(x, 2.47f, z), 0.14f, 0.24f, 0.04f, 8, dark);
                }
            }
            EnvArt.Obj("ZooBridgeMesh", mb, root, Vector3.zero, 0, false);
        }

        static void LakeShore(Transform root, System.Random r, Vector3 c, float s)
        {
            var mb = new MB();
            // stones, reeds and iris round the edge
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f + 0.05f * (float)r.NextDouble(), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float k = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(ca), 3.4f) + Mathf.Pow(Mathf.Abs(sa), 3.4f), 1f / 3.4f);
                var p = c + new Vector3(ca * LakeRX * k * 0.99f, 0, sa * LakeRZ * k * 0.99f);
                if (Mathf.Abs(p.x) < 5.4f) continue;
                if (i % 5 == 3) { Reeds(mb, r, p, 0.75f, 20); continue; }
                float sz = 0.32f + 0.34f * (float)r.NextDouble();
                Boulder(mb, p + Vector3.up * 0.06f, new Vector3(sz * 1.3f, sz * 0.7f, sz), r, ZooRock, 0.4f);
            }
            // lily pads, some in flower
            Color32[] bloom = { C("ff9ac0"), C("fff4f8"), C("ffd23f") };
            for (int i = 0; i < 26; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, q = 3.5f + 5.5f * (float)r.NextDouble(),
                    rad = 0.28f + 0.2f * (float)r.NextDouble();
                var p = c + new Vector3(Mathf.Cos(a) * q * 1.1f, LakeTop + 0.006f + i * 0.0004f, Mathf.Sin(a) * q);
                if (Mathf.Abs(p.x) < 5.6f) continue;
                mb.Push(p, Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0));
                var o = new List<Vector3>();
                for (int k = 0; k <= 12; k++)
                {
                    float b = (0.09f + 0.82f * k / 12f) * Mathf.PI * 2f;
                    o.Add(new Vector3(Mathf.Cos(b) * rad, 0, Mathf.Sin(b) * rad));
                }
                o.Add(Vector3.zero);
                mb.FlatFan(o, new Vector3(-rad * 0.2f, 0, 0), C("8ac85a"), Mats.Shade(C("4a9a46"), 0.9f + 0.25f * (float)r.NextDouble()),
                    Vector3.up);
                if (i % 4 == 0)
                {
                    var bc = bloom[i / 4 % 3];
                    for (int k = 0; k < 7; k++)
                    {
                        mb.Push(new Vector3(0.05f, 0.03f, 0), Quaternion.Euler(-38f, k * 51.4f, 0));
                        mb.Sphere(new Vector3(0, 0, 0.09f), new Vector3(0.045f, 0.018f, 0.1f), bc, 4, 6);
                        mb.Pop();
                    }
                    mb.Sphere(new Vector3(0.05f, 0.06f, 0), 0.04f, C("ffd23f"), 5, 6);
                }
                mb.Pop();
            }
            EnvArt.Obj("LakeShore", mb, root, Vector3.zero, 0, false);
            // a weeping willow leans over the water
            var wt = new MB();
            Color32 bark = C("7a6248"), leaf = C("8ab84a");
            wt.Tube(new[] { Vector3.zero, new Vector3(0.2f, 1.6f, 0), new Vector3(0.7f, 3.1f, 0.1f), new Vector3(1.3f, 4.2f, 0.1f) },
                new[] { 0.42f, 0.3f, 0.22f, 0.12f }, 10, bark);
            wt.Sphere(new Vector3(1.1f, 4.5f, 0.1f), new Vector3(2.3f, 1.1f, 2.2f), leaf, 8, 14);
            for (int i = 0; i < 30; i++)
            {
                float a = i * 2.4f, q = 1.0f + 1.2f * Mathf.Sqrt(i / 30f), h = 1.7f + 1.5f * (float)r.NextDouble();
                var p = new Vector3(1.1f + Mathf.Cos(a) * q, 4.4f, 0.1f + Mathf.Sin(a) * q);
                wt.Tube(new[] { p, p + new Vector3(Mathf.Cos(a) * 0.3f, -h * 0.5f, Mathf.Sin(a) * 0.3f),
                    p + new Vector3(Mathf.Cos(a) * 0.34f, -h, Mathf.Sin(a) * 0.34f) },
                    new[] { 0.2f, 0.17f, 0.03f }, 5, Mats.Shade(leaf, 0.86f + 0.3f * (float)r.NextDouble()));
            }
            TreeObj(root, wt, new Vector3(-s * -27.6f, 0, s < 0 ? 40.6f : 22.4f), s < 0 ? -30f : 160f, "Willow");
        }

        /// <summary>Nobody walks (or drives) into the lake.</summary>
        static void LakeWalls(Transform root, Vector3 c)
        {
            var go = ZCols(root, "LakeCol");
            go.layer = Layers.PlayerBlock;
            float x0 = c.x - LakeRX, x1 = c.x + LakeRX, z0 = c.z - LakeRZ, z1 = c.z + LakeRZ;
            const float Cut = 2.2f;
            var p = new[] { new Vector3(x0 + Cut, 0, z0), new Vector3(x1 - Cut, 0, z0), new Vector3(x1, 0, z0 + Cut),
                new Vector3(x1, 0, z1 - Cut),
                new Vector3(x1 - Cut, 0, z1), new Vector3(x0 + Cut, 0, z1), new Vector3(x0, 0, z1 - Cut), new Vector3(x0, 0, z0 + Cut) };
            for (int i = 0; i < 8; i++) ZBox(go, p[i], p[(i + 1) % 8], -0.5f, 5f, 0.3f);
        }

        static void LakeIsland(Transform root, System.Random r)
        {
            var mb = new MB();
            var c = new Vector3(LakeC.x, 0, LakeC.z);
            mb.Sphere(c + Vector3.up * -0.1f, new Vector3(2.7f, 0.5f, 2.1f), C("8ac85e"), 8, 18);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 0.571f;
                Boulder(mb, c + new Vector3(Mathf.Cos(a) * 2.65f, 0.02f, Mathf.Sin(a) * 2.05f), new Vector3(0.5f, 0.3f, 0.42f), r, ZooRock,
                    0.3f);
            }
            // the ducks' own house, with a chimney
            Color32 red = C("c8503a"), straw = C("dcb868");
            mb.Box(c + new Vector3(0.2f, 0.72f, -0.3f), new Vector3(1.3f, 0.72f, 1.0f), red);
            mb.Box(c + new Vector3(0.2f, 0.62f, 0.21f), new Vector3(0.4f, 0.5f, 0.04f), C("2a2020"));
            mb.Box(c + new Vector3(0.2f, 0.89f, 0.225f), new Vector3(0.5f, 0.06f, 0.05f), C("f6f2ea"));
            HouseArt.Beam(mb, c + new Vector3(-0.7f, 1.05f, -0.3f), c + new Vector3(0.24f, 1.6f, -0.3f), 1.3f, 0.09f, straw);
            HouseArt.Beam(mb, c + new Vector3(1.1f, 1.05f, -0.3f), c + new Vector3(0.16f, 1.6f, -0.3f), 1.3f, 0.09f, straw);
            mb.Box(c + new Vector3(0.7f, 1.5f, -0.5f), new Vector3(0.18f, 0.5f, 0.18f), C("8a5a4a"));
            HouseArt.Beam(mb, c + new Vector3(0.2f, 0.42f, 0.3f), c + new Vector3(0.3f, 0.05f, 2.2f), 0.5f, 0.05f, C("b08a5c"));
            var go = EnvArt.Obj("DuckIsland", mb, root, Vector3.zero, 0, false);
            Label(go.transform, "NO QUACKING AFTER 10", c + new Vector3(0.2f, 1.13f, 0.24f), 0, 0.085f, H("fff4d0"));
            PalmTree(root, c + new Vector3(-1.6f, 0.25f, -0.5f), r, 0.8f);
            // the other half has a spouting whale
            var w = new MB();
            var k = new Vector3(-LakeC.x, 0, LakeC.z);
            w.Sphere(k + Vector3.up * 0.1f, new Vector3(1.5f, 0.8f, 1.0f), C("4a8ac0"), 10, 18);
            w.Sphere(k + new Vector3(0.1f, -0.02f, 0), new Vector3(1.5f, 0.62f, 1.03f), C("dce8ee"), 8, 18);
            w.Tube(new[] { k + new Vector3(-1.2f, 0.2f, 0), k + new Vector3(-1.9f, 0.55f, 0), k + new Vector3(-2.2f, 1.1f, 0) },
                new[] { 0.42f, 0.24f, 0.1f }, 9, C("4a8ac0"));
            foreach (var s in new[] { -1f, 1f })
            {
                w.Push(k + new Vector3(-2.24f, 1.18f, s * 0.3f), Quaternion.Euler(s * 24f, s * 18f, 0));
                w.Sphere(Vector3.zero, new Vector3(0.22f, 0.07f, 0.42f), C("4a8ac0"), 6, 10);
                w.Pop();
                w.Sphere(k + new Vector3(1.15f, 0.34f, s * 0.62f), 0.11f, C("ffffff"), 7, 9);
                w.Sphere(k + new Vector3(1.21f, 0.35f, s * 0.67f), 0.06f, C("22202a"), 6, 8);
            }
            EnvArt.Obj("LakeWhale", w, root, Vector3.zero, 0, false);
        }

        /// <summary>Pedal swans at their jetty, one of them adrift.</summary>
        static void LakeBoats(Transform root, ZooView zv)
        {
            var j = new MB();
            Color32 wood = C("a88458"), dark = C("7a5636");
            for (int i = 0; i < 9; i++)
                j.Box(new Vector3(24.6f - i * 0.42f, 0.1f, 40.2f), new Vector3(0.38f, 0.08f, 1.5f),
                    Mats.Shade(wood, 0.9f + 0.05f * (i % 3)));
            foreach (var x in new[] { 24.6f, 21.4f }) foreach (var z in new[] { 39.5f, 40.9f })
                j.Cylinder(new Vector3(x, -0.1f, z), 0.7f, 0.08f, 0.08f, 8, dark);
            EnvArt.Obj("SwanJetty", j, root, Vector3.zero, 0, false);
            var mb = new MB();
            Color32 white = C("fbfaf4");
            mb.Sphere(new Vector3(0, 0.12f, -0.1f), new Vector3(0.62f, 0.34f, 1.05f), white, 9, 18);
            mb.Box(new Vector3(0, 0.36f, -0.15f), new Vector3(0.8f, 0.1f, 0.9f), C("d8484a"));
            mb.Box(new Vector3(0, 0.62f, -0.6f), new Vector3(0.8f, 0.5f, 0.1f), C("d8484a"));
            mb.Tube(new[] { new Vector3(0, 0.3f, 0.75f), new Vector3(0, 0.9f, 1.05f), new Vector3(0, 1.4f, 0.9f),
                new Vector3(0, 1.62f, 0.98f) },
                new[] { 0.24f, 0.15f, 0.12f, 0.13f }, 10, white);
            mb.Sphere(new Vector3(0, 1.62f, 1.05f), new Vector3(0.16f, 0.15f, 0.21f), white, 8, 10);
            mb.Cone(new Vector3(0, 1.58f, 1.2f), 0.02f, 0.02f, 6, C("ff8a3a"));
            mb.Sphere(new Vector3(0, 1.58f, 1.3f), new Vector3(0.07f, 0.045f, 0.15f), C("ff8a3a"), 6, 8);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(s * 0.12f, 1.66f, 1.12f), 0.035f, C("22202a"), 5, 7);
                mb.Push(new Vector3(s * 0.6f, 0.42f, -0.3f), Quaternion.Euler(-14f, s * 8f, s * -16f));
                mb.Sphere(Vector3.zero, new Vector3(0.1f, 0.3f, 0.72f), white, 7, 12);
                mb.Pop();
            }
            var mesh = mb.ToMesh("swanboat");
            foreach (var (x, z, yaw, amp) in new[] { (22.8f, 38.4f, 80f, 2.2f), (20.6f, 38.0f, 110f, 2.6f), (12.8f, 26.4f, 215f, 3.4f) })
            {
                var pivot = new GameObject("SwanBoat").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = new Vector3(x, 0.02f, z);
                pivot.localRotation = Quaternion.Euler(0, yaw, 0);
                var b = Mats.MakeObj("Swan", mesh, Mats.Vertex, pivot);
                zv.Bob(b.transform, amp);
            }
        }
    }
}

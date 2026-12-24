using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Moon Lake (14, the night job): water, islands, lily pads, and the extras of a break-in.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ 14: Moon Lake (night job: poaching)
        static void Lake(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("7a8ad0"), 0.5f, new Vector3(24, 21, 0), H("44507c"), H("1a1e2e"), H("050916"), H("26325a"), H("090b15"), 0.2f, 1f);
            const float A = 66f, B = 46f, wy = 0.05f;
            var lc = new Vector3(0, 0, 4f - B); // (the dock's shore stays where the car park is)
            info.lakeCenter = lc;
            info.lakeA = A;
            info.lakeB = B;
            info.lakeY = wy;
            Outside(root, new Vector3(0, 0, -51f), new Vector2(230, 170), H("2a4a3a"), H("223f30"), rng, false, true);
            // the water: an ellipse of dark glassy water, a rim of mud, the moon's path across it
            {
                var m = new Mesh { name = "LakeWater" };
                // deep and dark in the middle, a paler shallow along the shore
                const int n = 120;
                float[] rk = { 0.45f, 0.86f, 0.965f, 1f };
                Color32[] rc = { C("0f1f3a"), C("142a4c"), C("234a62"), C("37606a") };
                var v = new List<Vector3> { Vector3.zero };
                var col = new List<Color32> { C("0b1830") };
                var tri = new List<int>();
                for (int k = 0; k < rk.Length; k++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2 / n;
                        v.Add(new Vector3(Mathf.Cos(a) * A * rk[k], 0, Mathf.Sin(a) * B * rk[k]));
                        col.Add(rc[k]);
                    }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    tri.AddRange(new[] { 0, 1 + j, 1 + i });
                    for (int k = 1; k < rk.Length; k++)
                    {
                        int p = 1 + (k - 1) * n, q = 1 + k * n;
                        tri.AddRange(new[] { p + i, p + j, q + i, q + i, p + j, q + j });
                    }
                }
                m.SetVertices(v);
                m.SetTriangles(tri, 0);
                m.SetColors(col);
                m.RecalculateNormals();
                m.RecalculateBounds();
                var wgo = Mats.MakeObj("LakeWater", m, Mats.Toon(Color.white, null, false, 0.12f, 0.5f, "lakewater"), root, false);
                wgo.transform.localPosition = lc + Vector3.up * wy;
                var rim = new MB();
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                    Vector3 P(float a, float k) => lc + new Vector3(Mathf.Cos(a) * A * k, wy * 0.6f, Mathf.Sin(a) * B * k);
                    rim.QuadFace(P(a0, 1.0f), P(a1, 1.0f), P(a1, 1.07f), P(a0, 1.07f), C("3a3226"), true);
                }
                EnvArt.Obj("LakeRim", rim, root, Vector3.zero, 0, false);
                // the moon's reflection (the moon itself is in the sky, where the light comes from)
                var path = new Mesh { name = "MoonPath" };
                var pv = new List<Vector3>();
                var pc = new List<Color32>();
                var pt = new List<int>();
                for (int i = 0; i <= 12; i++)
                {
                    float k = i / 12f, z = Mathf.Lerp(-B * 0.95f, B * 0.6f, k), x = Mathf.Lerp(-24f, 0.5f, k),
                        w = Mathf.Lerp(2.6f, 7.5f, k);
                    pv.Add(new Vector3(x - w, 0, z));
                    pv.Add(new Vector3(x + w, 0, z));
                    byte al = (byte)(70 * Mathf.Sin(k * Mathf.PI));
                    pc.Add(new Color32(220, 228, 255, 0));
                    pc.Add(new Color32(220, 228, 255, 0));
                    pc[pc.Count - 2] = new Color32(220, 228, 255, al);
                    pc[pc.Count - 1] = new Color32(220, 228, 255, al);
                    if (i > 0) { int b = pv.Count - 4; pt.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
                }
                path.SetVertices(pv);
                path.SetColors(pc);
                path.SetTriangles(pt, 0);
                path.RecalculateBounds();
                var pgo = Mats.MakeObj("MoonPath", path, Mats.Particle(null, true), root, false);
                pgo.transform.localPosition = lc + Vector3.up * (wy + 0.01f);
            }
            Islands(root, info, rng, lc);
            // invisible shore: nobody walks into the lake (the dock gap is fenced along its sides)
            {
                foreach (var sx in new[] { -1f, 1f })
                {
                    var g = new GameObject("ShoreDock");
                    g.transform.SetParent(root, false);
                    g.transform.localPosition = new Vector3(4f + sx * 3.1f, 1f, lc.z + B * 1.005f);
                    g.AddComponent<BoxCollider>().size = new Vector3(4f, 2f, 0.3f);
                }
                int segs = 110;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * Mathf.PI * 2 / segs, a1 = (i + 1) * Mathf.PI * 2 / segs;
                    var p0 = lc + new Vector3(Mathf.Cos(a0) * A * 1.02f, 0, Mathf.Sin(a0) * B * 1.02f);
                    var p1 = lc + new Vector3(Mathf.Cos(a1) * A * 1.02f, 0, Mathf.Sin(a1) * B * 1.02f);
                    var mid = (p0 + p1) * 0.5f;
                    if (Mathf.Abs(mid.x - 4f) < 2.2f && mid.z > lc.z) continue; // the dock
                    var go = new GameObject("Shore" + i);
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = mid + Vector3.up * 1f;
                    go.transform.localRotation = Quaternion.LookRotation(p1 - p0);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.3f, 2f, (p1 - p0).magnitude + 0.2f);
                }
            }
            // the dock, with two jet boats moored beside it
            {
                float dx = 4f, z0 = lc.z + B + 1.6f, z1 = lc.z + B - 10.5f;
                var dk = new MB();
                for (float z = z1; z < z0; z += 0.32f)
                    dk.Box(new Vector3(dx, 0.28f, z + 0.15f), new Vector3(2.0f, 0.06f, 0.28f), (int)(z * 3.1f) % 2 == 0 ? C("6a5236")
                        : C("5e482e"));
                for (float z = z1 + 0.2f; z < z0; z += 2f) foreach (var sx in new[] { -0.95f, 0.95f })
                    dk.Cylinder(new Vector3(dx + sx, -0.4f, z), 0.7f, 0.08f, 0.08f, 8, C("4a3a26"));
                dk.Box(new Vector3(dx, 0.14f, (z0 + z1) * 0.5f), new Vector3(2.0f, 0.22f, z0 - z1), C("3e3020"));
                EnvArt.Obj("Dock", dk, root, Vector3.zero, 0, true);
                info.dock = new Bounds(new Vector3(dx, 0.3f, (z0 + z1) * 0.5f), new Vector3(2.0f, 0.6f, z0 - z1));
                foreach (var sx in new[] { -1.1f, 1.1f })
                {
                    var rail = new GameObject("DockEdge");
                    rail.transform.SetParent(root, false);
                    rail.transform.localPosition = new Vector3(dx + sx, 1f, (z0 + z1) * 0.5f - 0.6f);
                    var bc = rail.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.12f, 2f, z0 - z1 - 1.2f);
                }
                var endc = new GameObject("DockEnd");
                endc.transform.SetParent(root, false);
                endc.transform.localPosition = new Vector3(dx, 1f, z1 - 0.08f);
                endc.AddComponent<BoxCollider>().size = new Vector3(2.2f, 2f, 0.12f);
                // lamp post at the land end
                var lamp = new MB();
                lamp.Cylinder(Vector3.zero, 2.6f, 0.05f, 0.05f, 8, C("2a2a30"));
                lamp.Box(new Vector3(0, 2.6f, 0.15f), new Vector3(0.08f, 0.06f, 0.4f), C("2a2a30"));
                lamp.Sphere(new Vector3(0, 2.5f, 0.34f), 0.1f, Mats.Glow(C("ffd890")), 6, 8);
                EnvArt.Obj("DockLamp", lamp, root, new Vector3(dx + 1.2f, 0, z0 - 0.6f), 0);
                PointLight(root, new Vector3(dx + 1.2f, 2.3f, z0 - 0.3f), H("ffc878"), 9, 1.3f);
                // one jet boat for each of the crew
                foreach (var bz in new[] { z1 + 1.8f, z1 + 5.8f })
                    foreach (var sx in new[] { -2.3f, 2.3f })
                    {
                        info.boatPos.Add(new Vector3(dx + sx, wy, bz));
                        info.boatYaw.Add(180);
                    }
                // a beacon at the dock's end: the way home from anywhere on the lake
                var mast = new MB();
                for (int i = 0; i < 6; i++)
                    mast.Cylinder(new Vector3(0, 0.3f + i * 0.75f, 0), 0.75f, 0.09f - i * 0.006f, 0.084f - i * 0.006f, 10,
                        i % 2 == 0 ? C("c8402e")
                            : C("e8e2d0"));
                mast.Cylinder(new Vector3(0, 4.8f, 0), 0.06f, 0.2f, 0.2f, 12, C("2a2a30"));
                mast.Sphere(new Vector3(0, 5.05f, 0), 0.2f, Mats.Glow(C("ffd070")), 8, 12);
                mast.Cone(new Vector3(0, 5.22f, 0), 0.2f, 0.24f, 12, C("2a2a30"));
                EnvArt.Obj("Beacon", mast, root, new Vector3(dx - 0.82f, 0, z1 + 0.2f), 0, false);
                PointLight(root, new Vector3(dx - 0.82f, 4.7f, z1 + 0.2f), H("ffc878"), 12, 1.1f);
                // the sign stands beside the dock, angled to the path from the car park
                var signAt = new Vector3(dx + 3.6f, 0, z0 + 1.2f);
                float signYaw = -25f;
                var sign = new MB();
                sign.Box(new Vector3(0, 1.85f, 0), new Vector3(1.9f, 1.0f, 0.06f), C("3a5a2a"));
                sign.Box(new Vector3(0, 1.85f, 0.0f), new Vector3(1.98f, 1.08f, 0.04f), C("e8e0c0"));
                sign.Cylinder(new Vector3(-0.7f, 0, -0.06f), 1.4f, 0.05f, 0.05f, 6, C("4a3a26"));
                sign.Cylinder(new Vector3(0.7f, 0, -0.06f), 1.4f, 0.05f, 0.05f, 6, C("4a3a26"));
                EnvArt.Obj("NoFishing", sign, root, signAt, signYaw);
                Label(root, "NO FISHING\n<size=45%>MOON LAKE NATURE RESERVE\nby order of the Park Ranger</size>",
                    signAt + Quaternion.Euler(0, signYaw, 0) * new Vector3(0, 1.87f, 0.045f), signYaw, 0.26f, H("f4f0e0"));
            }
            // the ranger station on the far shore, a light in its window
            {
                var hut = new MB();
                var hc = lc + new Vector3(6f, 0, -B - 4.5f);
                hut.Box(new Vector3(0, 1.3f, 0), new Vector3(4.2f, 2.6f, 3.2f), C("6a5a3a"));
                hut.Box(new Vector3(0, 2.75f, 0), new Vector3(4.8f, 0.3f, 3.8f), C("3a4a2a"));
                hut.Box(new Vector3(-0.9f, 1.5f, 1.61f), new Vector3(0.9f, 0.7f, 0.04f), Mats.Glow(C("ffd888")));
                hut.Box(new Vector3(0.9f, 1.0f, 1.61f), new Vector3(0.8f, 1.9f, 0.04f), C("4a3a24"));
                hut.Cylinder(new Vector3(2.6f, 0, 1.2f), 5f, 0.04f, 0.04f, 6, C("c0c0c0"));
                hut.Box(new Vector3(2.95f, 4.6f, 1.2f), new Vector3(0.7f, 0.45f, 0.02f), C("3a7a3a"));
                EnvArt.Obj("RangerStation", hut, root, hc, 0);
                PointLight(root, hc + new Vector3(-0.9f, 1.6f, 2.4f), H("ffc070"), 6, 1.0f);
                Label(root, "RANGER STATION", hc + new Vector3(0, 3.3f, 1.95f), 180, 0.45f, H("e8f0c0"));
            }
            // trees and reeds all round the shore
            // (a dozen different trees, planted many times over: the forest is thick along the shore and thins out behind)
            var wood = new Mesh[12];
            for (int i = 0; i < wood.Length; i++) wood[i] = Tree(rng, true).ToMesh("laketree");
            for (int i = 0; i < 230; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, off = 4f + Mathf.Pow((float)rng.NextDouble(), 1.7f) * 34f;
                float x = lc.x + Mathf.Cos(a) * (A + off), z = lc.z + Mathf.Sin(a) * (B + off), yaw = (float)rng.NextDouble() * 360f,
                    s = 0.85f + (float)rng.NextDouble() * 0.5f;
                int which = rng.Next(wood.Length);
                if (z > lc.z + B - 4f && x > -13f && x < 13f) continue; // the parking spot and the dock path
                if (z > 26f || Mathf.Abs(x) > 112f) continue; // the road, the world's edge
                if (z < lc.z - B && Mathf.Abs(x - 6f) < 6f && z > lc.z - B - 9f) continue; // the ranger station
                Planted(root, wood[which], new Vector3(x, 0, z), yaw, s);
            }
            var reeds = new Mesh[6];
            for (int i = 0; i < reeds.Length; i++)
            {
                var rm = new MB();
                for (int k = 0; k < 3; k++)
                {
                    rm.Add(Reeds(rng), new Vector3(((float)rng.NextDouble() - 0.5f) * 1.3f, 0, ((float)rng.NextDouble() - 0.5f) * 0.7f),
                        (float)rng.NextDouble() * 360f);
                }
                reeds[i] = rm.ToMesh("reeds");
            }
            void ReedAt(Vector3 at, float s)
            {
                var o = Mats.MakeObj("Reeds", reeds[rng.Next(reeds.Length)], Mats.Vertex, root);
                o.transform.localPosition = at;
                o.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                o.transform.localScale = Vector3.one * s;
            }
            for (int i = 0; i < 80; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, k = 0.985f + (float)rng.NextDouble() * 0.055f;
                var at = lc + new Vector3(Mathf.Cos(a) * A * k, 0, Mathf.Sin(a) * B * k);
                if (Mathf.Abs(at.x - 4f) < 5f && at.z > lc.z) continue;
                ReedAt(at, 1f + (float)rng.NextDouble() * 0.6f);
            }
            foreach (var isl in info.islands)
                for (int i = 0; i < 7; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2, r = isl.y * (0.97f + (float)rng.NextDouble() * 0.12f);
                    ReedAt(new Vector3(isl.x + Mathf.Cos(a) * r, 0, isl.z + Mathf.Sin(a) * r), 0.9f + (float)rng.NextDouble() * 0.5f);
                }
            LilyPads(root, info, rng, lc, A, B, wy);
            info.van = new Vector3(-4.5f, 0, lc.z + B + 6.5f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(1.5f, 0.05f, lc.z + B + 4.2f), 180);
            info.customerPos = new Vector3(0, 0, -90);
            info.customerYaw = 0;
            info.customerLook = 14;
            info.trashPos = new Vector3(-50, 0, 30);
            info.music = 6;
        }

        static GameObject Planted(Transform root, Mesh m, Vector3 at, float yaw, float s)
        {
            var go = Mats.MakeObj("Tree", m, Mats.Vertex, root);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * s;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1f, 0);
            bc.size = new Vector3(0.4f, 2f, 0.4f);
            return go;
        }

        /// <summary>Wooded islands to hide behind: a muddy waterline, a grassy hump high enough to stop the searchlight, trees,
        /// rocks.</summary>
        static void Islands(Transform root, LocInfo info, System.Random rng, Vector3 lc)
        {
            // offset from the lake's middle, radius
            Vector3[] at = { new Vector3(-25f, 8f, -7f), new Vector3(21f, 6.8f, 11f), new Vector3(7f, 5.4f, -22f),
                new Vector3(-43f, 5f, 13f), new Vector3(45f, 5.6f, -9f), new Vector3(-9f, 4.4f, 17f), new Vector3(29f, 4.2f, -29f) };
            int id = 0;
            foreach (var a in at)
            {
                var c = new Vector3(lc.x + a.x, a.y, lc.z + a.z);
                info.islands.Add(c);
                float R = a.y, top = 1.7f + R * 0.17f, ph = (float)rng.NextDouble() * 6f;
                const int seg = 28;
                float[] k = { 1.12f, 1f, 0.86f, 0.62f, 0.34f, 0f }, h = { -0.35f, 0.12f, 0.34f, 0.72f, 0.94f, 1f };
                Color32[] cc = { C("3a3226"), C("453a2a"), C("2f5138"), C("2c5238"), C("32593c"), C("345c3e") };
                float Rad(int r, float an) =>
                    R * k[r] * (1f + (r < 4 ? 0.05f * Mathf.Sin(an * 3f + ph) + 0.035f * Mathf.Sin(an * 5f - ph) : 0f));
                var col = new Mesh { name = "island" };
                var cv = new List<Vector3>();
                var ct = new List<int>();
                for (int r = 0; r < k.Length; r++)
                    for (int s = 0; s <= seg; s++)
                    {
                        float an = s * Mathf.PI * 2f / seg;
                        cv.Add(new Vector3(Mathf.Cos(an) * Rad(r, an), h[r] < 0.2f ? h[r] : h[r] * top, Mathf.Sin(an) * Rad(r, an)));
                    }
                for (int r = 0; r + 1 < k.Length; r++)
                    for (int s = 0; s < seg; s++)
                    {
                        int p = r * (seg + 1) + s, q = p + seg + 1;
                        ct.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 });
                    }
                col.SetVertices(cv);
                col.SetTriangles(ct, 0);
                col.RecalculateNormals();
                col.RecalculateBounds();
                var cl = new List<Color32>();
                for (int r = 0; r < k.Length; r++) for (int s = 0; s <= seg; s++) cl.Add(cc[r]);
                col.SetColors(cl);
                var go = Mats.MakeObj("Island" + id++, col, Mats.Vertex, root);
                go.transform.localPosition = new Vector3(c.x, 0, c.z);
                go.AddComponent<MeshCollider>().sharedMesh = col;
                float Y(float rr)
                {
                    for (int r = 0; r + 1 < k.Length; r++) if (rr <= k[r] && rr >= k[r + 1])
                    {
                        float f = Mathf.InverseLerp(k[r], k[r + 1], rr);
                        return Mathf.Lerp(h[r] < 0.2f ? h[r] : h[r] * top, h[r + 1] * top, f);
                    }
                    return 0;
                }
                int trees = Mathf.RoundToInt(R * 0.9f);
                for (int i = 0; i < trees; i++)
                {
                    float an = (i + (float)rng.NextDouble() * 0.7f) / trees * Mathf.PI * 2f, rr = 0.12f + (float)rng.NextDouble() * 0.56f;
                    TreeObj(root, Tree(rng, true), new Vector3(c.x + Mathf.Cos(an) * R * rr, Y(rr) - 0.12f, c.z + Mathf.Sin(an) * R * rr),
                        (float)rng.NextDouble() * 360f);
                }
                var rk = new MB();
                for (int i = 0; i < 6; i++)
                {
                    float an = (float)rng.NextDouble() * Mathf.PI * 2f, rr = 0.8f + (float)rng.NextDouble() * 0.24f,
                        s = 0.22f + (float)rng.NextDouble() * 0.42f;
                    rk.Push(new Vector3(Mathf.Cos(an) * R * rr, Y(rr), Mathf.Sin(an) * R * rr),
                        Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, 0));
                    rk.Sphere(Vector3.zero, new Vector3(s, s * 0.62f, s * 0.8f), i % 2 == 0 ? C("4a5260") : C("3c4452"), 5, 7);
                    rk.Pop();
                }
                EnvArt.Obj("IslandRocks", rk, root, new Vector3(c.x, 0, c.z), 0, false);
            }
        }

        /// <summary>Lily pads in quiet corners: along the shore and in the lee of the islands.</summary>
        static void LilyPads(Transform root, LocInfo info, System.Random rng, Vector3 lc, float A, float B, float wy)
        {
            var mb = new MB();
            Color32[] g = { C("2e6a48"), C("35774e"), C("285e42") };
            for (int i = 0; i < 34; i++)
            {
                Vector3 c;
                if (i % 3 == 0)
                {
                    var isl = info.islands[rng.Next(info.islands.Count)];
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = isl.y + 1.4f + (float)rng.NextDouble() * 2f;
                    c = new Vector3(isl.x + Mathf.Cos(a) * r, 0, isl.z + Mathf.Sin(a) * r);
                }
                else
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, k = 0.9f + (float)rng.NextDouble() * 0.06f;
                    c = lc + new Vector3(Mathf.Cos(a) * A * k, 0, Mathf.Sin(a) * B * k);
                }
                if (c.z > lc.z + B - 14f && Mathf.Abs(c.x - 4f) < 9f) continue; // the boats' way out
                int n = 3 + rng.Next(5);
                for (int p = 0; p < n; p++)
                {
                    float r = 0.16f + (float)rng.NextDouble() * 0.2f, off = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var q = c + new Vector3(((float)rng.NextDouble() - 0.5f) * 2.2f, wy + 0.012f + p * 0.0015f,
                        ((float)rng.NextDouble() - 0.5f) * 2.2f);
                    // round, with a slit
                    int st = mb.Vert(q, Vector3.up, Vector2.zero, Mats.Shade(g[p % 3], 1.15f));
                    const int seg = 12;
                    for (int s = 0; s <= seg; s++)
                    {
                        float an = off + 0.25f + s * (Mathf.PI * 2f - 0.5f) / seg;
                        mb.Vert(q + new Vector3(Mathf.Cos(an) * r, 0, Mathf.Sin(an) * r), Vector3.up, Vector2.zero, g[p % 3]);
                    }
                    for (int s = 0; s < seg; s++) mb.Tri(st, st + 2 + s, st + 1 + s);
                    if (p == 0 && i % 2 == 0) for (int l = 0; l < 7; l++)
                    {
                        float an = l * Mathf.PI * 2f / 7f;
                        mb.Push(q + new Vector3(Mathf.Cos(an) * 0.035f, 0.03f, Mathf.Sin(an) * 0.035f),
                            Quaternion.Euler(0, -an * Mathf.Rad2Deg, 35f));
                        mb.Sphere(Vector3.zero, new Vector3(0.05f, 0.012f, 0.022f), C("f4d8e8"), 4, 6);
                        mb.Pop();
                    }
                }
            }
            EnvArt.Obj("LilyPads", mb, root, Vector3.zero, 0, false);
        }

        /// <summary>The heist variant of Villa Goldfinch: a door to the bedrooms (the owner comes down through it) and
        /// the rooms she checks when something wakes her.</summary>
        static void HeistExtras(LocInfo info)
        {
            // the whole house: the hall (x -7..7, z -6..6) and the wing behind it (kitchen, master bedroom, bathroom)
            info.house = Rect.MinMaxRect(-7f, -11.4f, 7f, 6f);
            // the front door (double, 2.2 m) and the kitchen's garden door lock; everything else is wall or window
            info.heistDoors.Add(new HeistDoor { pos = new Vector3(0, 0, 6.07f), yaw = 0, width = 2.2f, height = 3.0f, front = true });
            foreach (var ws in info.wing)
            {
                if (!ws.HasOutDoor) continue;
                var od = ws.outDoor;
                float yaw;
                if (od.x <= ws.min.x + 0.01f) { yaw = -90; od.x -= 0.07f; }
                else if (od.x >= ws.max.x - 0.01f) { yaw = 90; od.x += 0.07f; }
                else { yaw = 180; od.z -= 0.07f; }
                info.heistDoors.Add(new HeistDoor { pos = od, yaw = yaw, width = DoorW, height = DoorH });
            }
            info.doorbell = new Vector3(1.55f, 1.25f, 6.175f);
            info.doorbellYaw = 0;
            info.lurePos = new Vector3(0.6f, 0, 9.4f);
            info.frontInside = new Vector3(0, 0, 4.9f);
            info.customerPos = new Vector3(0, 0, -90);
            info.music = 6;
        }
    }
}

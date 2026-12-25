using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Crystals, shells, reef and wrecks.</summary>
    public static partial class PropArt
    {
        static void BuildGeode(MB mb, System.Random rng)
        {
            // half a geode standing on its edge, the purple inside facing the glass (+z)
            mb.Push(new Vector3(0, 0.062f, 0), Quaternion.Euler(72, 0, 0));
            int s0 = mb.VertCount;
            var prof = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float a = i / 8f * Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Sin(a) * 0.07f, -Mathf.Cos(a) * 0.066f));
            }
            prof.Add(new Vector2(0.066f, 0.004f));
            prof.Add(new Vector2(0.056f, 0.004f));
            for (int i = 8; i >= 0; i--)
            {
                float a = i / 8f * Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Sin(a) * 0.056f, -Mathf.Cos(a) * 0.05f));
            }
            mb.Lathe(prof, 18, C("6a5a50"));
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                var lp = mb.V[i];
                float r = lp.magnitude;
                float n = Tex.ValueNoise(lp.x * 70f + lp.z * 31f, lp.y * 70f, seed) - 0.5f;
                bool inner = mb.N[i].y > -0.2f && r < 0.1f && Vector3.Dot(mb.N[i], lp) < 0;
                mb.V[i] = lp + mb.N[i] * n * (inner ? 0.002f : 0.008f);
                mb.C[i] = inner ? Color32.Lerp(C("5a2a8a"), C("b080e8"), n + 0.5f)
                    : Color32.Lerp(C("5a4a40"), C("8a7a6a"), n + 0.5f);
            }
            mb.Pop();
            // a band of white quartz along the rim, crystals packed inside
            mb.Push(new Vector3(0, 0.062f, 0), Quaternion.Euler(72, 0, 0));
            mb.Torus(new Vector3(0, 0.004f, 0), 0.061f, 0.0055f, 22, 5, C("ece4f4"));
            for (int i = 0; i < 34; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, b = 0.15f + (float)rng.NextDouble() * 1.25f;
                var dirIn = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                var at = dirIn * 0.05f;
                float len = 0.012f + (float)rng.NextDouble() * 0.016f;
                Color32 body = Color32.Lerp(C("7a3ac0"), C("c890ff"), (float)rng.NextDouble());
                Crystal(mb, at, (-dirIn + Random3(rng) * 0.3f + Vector3.up * 0.4f).normalized, len,
                    0.0045f + (float)rng.NextDouble() * 0.0025f, body, i % 3 == 0 ? G("e0b0ff")
                        : C("e8c8ff"));
            }
            mb.Pop();
            // a few loose crystals on the gravel
            Crystal(mb, new Vector3(0.07f, 0, 0.05f), new Vector3(0.6f, 0.5f, 0.3f).normalized, 0.03f, 0.007f, C("8a4ad0"),
                G("d8a8ff"));
            Crystal(mb, new Vector3(-0.065f, 0, 0.06f), new Vector3(-0.4f, 0.6f, 0.5f).normalized, 0.022f, 0.006f, C("9a5ae0"),
                C("e8c8ff"));
        }

        static void BuildCrystalCluster(MB mb, System.Random rng)
        {
            Rock(mb, Vector3.zero, new Vector3(0.09f, 0.035f, 0.08f), C("4a4a58"), C("2e2e3a"), rng, 0.3f);
            Color32[] body = { C("30c8e8"), C("e870c8"), C("8a60e8"), C("40e0c0") };
            Color32[] tip = { G("a0f4ff"), G("ffb0f0"), G("c8b0ff"), G("a0ffe8") };
            Crystal(mb, new Vector3(0, 0.02f, 0), new Vector3(0.05f, 1f, 0.02f).normalized, 0.14f, 0.017f, body[0], tip[0]);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                float tilt = 0.35f + (float)rng.NextDouble() * 0.7f;
                var dir = new Vector3(Mathf.Cos(a) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(a) * Mathf.Sin(tilt));
                var at = new Vector3(Mathf.Cos(a) * 0.015f, 0.018f, Mathf.Sin(a) * 0.013f);
                int k = (i + 1) % 4;
                Crystal(mb, at, dir, 0.045f + (float)rng.NextDouble() * 0.06f, 0.008f + (float)rng.NextDouble() * 0.006f,
                    body[k], tip[k]);
            }
        }

        static void BuildQuartzSpire(MB mb, System.Random rng)
        {
            Rock(mb, Vector3.zero, new Vector3(0.07f, 0.03f, 0.06f), C("8a8278"), C("5a544c"), rng, 0.3f);
            Crystal(mb, new Vector3(0, 0.015f, 0), new Vector3(-0.08f, 1f, 0.05f).normalized, 0.19f, 0.022f, C("dcecf8"),
                G("ffffff"));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                var dir = new Vector3(Mathf.Cos(a) * 0.55f, 1f, Mathf.Sin(a) * 0.55f).normalized;
                Crystal(mb, new Vector3(Mathf.Cos(a) * 0.018f, 0.015f, Mathf.Sin(a) * 0.016f), dir,
                    0.04f + (float)rng.NextDouble() * 0.05f, 0.008f + (float)rng.NextDouble() * 0.004f,
                    Color32.Lerp(C("c8dcec"), C("f4f8ff"), (float)rng.NextDouble()), C("ffffff"));
            }
        }

        static void BuildMineralRock(MB mb, System.Random rng)
        {
            Rock(mb, Vector3.zero, new Vector3(0.13f, 0.09f, 0.11f), C("5a5650"), C("3a3632"), rng, 0.32f);
            // gold nuggets, green malachite patches, a few ruby and sapphire points
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, h = 0.02f + (float)rng.NextDouble() * 0.06f;
                var at = new Vector3(Mathf.Cos(a) * 0.055f * (1f - h * 4f), h, Mathf.Sin(a) * 0.045f * (1f - h * 4f));
                float s = 0.008f + (float)rng.NextDouble() * 0.008f;
                if (i < 5) mb.Sphere(at, new Vector3(s * 1.3f, s * 0.8f, s), 4, 6, i % 2 == 0 ? C("f0c040") : C("d8a028"));
                else mb.Sphere(at, new Vector3(s * 1.5f, s * 0.5f, s * 1.2f), 4, 6, C("2aa070"));
            }
            Crystal(mb, new Vector3(0.02f, 0.075f, 0.01f), new Vector3(0.3f, 1f, 0.3f).normalized, 0.045f, 0.009f, C("d02040"),
                G("ff7090"));
            Crystal(mb, new Vector3(-0.03f, 0.06f, 0.02f), new Vector3(-0.6f, 0.8f, 0.4f).normalized, 0.032f, 0.007f,
                C("2050d0"), G("80b0ff"));
            Crystal(mb, new Vector3(0.04f, 0.05f, -0.02f), new Vector3(0.7f, 0.6f, -0.3f).normalized, 0.026f, 0.006f,
                C("d02040"), C("ff90a8"));
        }

        static void BuildClamShell(MB mb)
        {
            Shell(mb, new Vector3(0, 0.004f, -0.055f), Quaternion.identity, 0.08f, 0.11f, 0.03f, 7, C("e8e0d0"), C("b8a888"),
                false);
            Shell(mb, new Vector3(0, 0.014f, -0.055f), Quaternion.Euler(-58, 0, 0), 0.08f, 0.11f, 0.03f, 7, C("e8e0d0"),
                C("b8a888"), true);
            // the frilly blue mantle along the lower lip, and the pearl
            var lip = new List<Vector3>();
            var lr = new List<float>();
            var lc = new List<Color32>();
            for (int i = 0; i <= 20; i++)
            {
                float u = i / 20f * 2f - 1f, a = u * 1.15f;
                lip.Add(new Vector3(Mathf.Sin(a) * 0.078f * 0.95f,
                    0.012f + Mathf.Sin(i * 1.9f) * 0.002f, -0.055f + Mathf.Cos(a) * 0.104f * 0.92f));
                lr.Add(0.006f);
                lc.Add(i % 2 == 0 ? G("40b0ff") : C("4a3ac8"));
            }
            mb.Tube(lip, lr, 6, C("4a3ac8"), true, lc);
            mb.Sphere(new Vector3(0, 0.02f, -0.01f), 0.014f, C("fff8f4"), 8, 12);
        }

        static void BuildConch(MB mb)
        {
            // a log spiral tube lying on its side, pink inside the opening, knobs on the top whorl
            mb.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 20, 78));
            var path = new List<Vector3>();
            var rad = new List<float>();
            var cols = new List<Color32>();
            int n = 34;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, th = t * Mathf.PI * 2f * 2.6f;
                float R = 0.004f + 0.032f * t * t;
                path.Add(new Vector3(Mathf.Cos(th) * R, (1f - t) * 0.09f - 0.03f, Mathf.Sin(th) * R));
                rad.Add(0.002f + 0.03f * t * t);
                cols.Add(i == n ? C("ff9ab0") : Color32.Lerp(C("e8d4b0"), C("c89870"), Mathf.Abs(Mathf.Sin(th * 1.5f))));
            }
            mb.Tube(path, rad, 12, C("e8d4b0"), true, cols);
            for (int i = 12; i < n; i += 3)
            {
                float t = i / (float)n, th = t * Mathf.PI * 2f * 2.6f, R = 0.004f + 0.032f * t * t;
                var at = new Vector3(Mathf.Cos(th) * R, (1f - t) * 0.09f - 0.03f + 0.002f + 0.03f * t * t * 0.8f,
                    Mathf.Sin(th) * R);
                mb.Cone(at, 0.01f + t * 0.008f, 0.004f, 5, C("d8c0a0"), false);
            }
            mb.Disc(path[n] + (path[n] - path[n - 1]).normalized * 0.0006f, rad[n] * 0.85f, 12,
                (path[n] - path[n - 1]).normalized, C("ffb0c0"));
            mb.Pop();
        }

        static void BuildScallops(MB mb)
        {
            Color32[] a = { C("f08a50"), C("f0a0b8"), C("f4e4c8") }, b = { C("c05a30"), C("d07090"), C("c8b090") };
            Vector3[] at = { new Vector3(-0.045f, 0.003f, 0.01f), new Vector3(0.035f, 0.003f, -0.02f),
                new Vector3(0.025f, 0.012f, 0.045f) };
            float[] yaw = { 30f, -50f, 160f }, tilt = { 0f, 0f, 22f };
            for (int i = 0; i < 3; i++)
            {
                float s = i == 1 ? 1.15f : 0.95f;
                mb.Push(at[i], Quaternion.Euler(tilt[i], yaw[i], 0), Vector3.one * s);
                Shell(mb, new Vector3(0, 0, -0.025f), Quaternion.Euler(180, 0, 0), 0.04f, 0.05f, 0.008f, 9, a[i], b[i], false);
                mb.Box(new Vector3(0, -0.003f, -0.027f), new Vector3(0.022f, 0.004f, 0.008f), b[i]); // the little "ears"
                mb.Pop();
            }
        }

        static void BuildStarfish(MB mb)
        {
            Color32 a = C("f07838"), b = C("ffa860");
            mb.Sphere(new Vector3(0, 0.008f, 0), new Vector3(0.02f, 0.009f, 0.02f), 6, 10, a);
            for (int i = 0; i < 5; i++)
            {
                float ang = i / 5f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 5; k++)
                {
                    float t = k / 5f;
                    path.Add(d * t * 0.07f
                        + Vector3.up * (0.007f + Mathf.Sin(t * Mathf.PI) * 0.006f + (i == 2 ? t * t * 0.02f : 0)));
                    rad.Add(Mathf.Lerp(0.011f, 0.0025f, t));
                }
                mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1, 0.6f, 1));
                mb.Tube(path, rad, 7, a);
                mb.Pop();
                for (int k = 1; k < 5; k++) mb.Sphere(path[k] + Vector3.up * rad[k] * 0.5f, rad[k] * 0.32f, b, 3, 5);
            }
        }

        static void BuildTableCoral(MB mb, System.Random rng)
        {
            Color32 a = C("2f8f82"), b = C("78d8b8");
            mb.Cylinder(Vector3.zero, 0.05f, 0.018f, 0.012f, 9, C("6a7a68"));
            float[] ys = { 0.05f, 0.085f, 0.11f };
            Vector3[] off = { Vector3.zero, new Vector3(0.03f, 0, 0.02f), new Vector3(-0.025f, 0, -0.015f) };
            float[] rs = { 0.085f, 0.055f, 0.035f };
            for (int i = 0; i < 3; i++)
            {
                if (i > 0)
                    mb.Cylinder(new Vector3(off[i].x * 0.5f, ys[i - 1], off[i].z * 0.5f), ys[i] - ys[i - 1], 0.008f, 0.006f, 6,
                        a);
                int s0 = mb.VertCount;
                mb.Sphere(new Vector3(off[i].x, ys[i], off[i].z), new Vector3(rs[i], 0.008f, rs[i] * 0.85f), 6, 20, a);
                int seed = rng.Next(1000);
                for (int v = s0; v < mb.V.Count; v++)
                {
                    var p = mb.V[v] - new Vector3(off[i].x, ys[i], off[i].z);
                    float edge = new Vector2(p.x / rs[i], p.z / (rs[i] * 0.85f)).magnitude;
                    float wob = Mathf.Sin(Mathf.Atan2(p.z, p.x) * 9f) * 0.004f;
                    mb.V[v] += new Vector3(p.x, 0, p.z).normalized * wob * edge + Vector3.up * edge * edge * 0.006f;
                    mb.C[v] = edge > 0.85f ? b : Color32.Lerp(a, b, Tex.ValueNoise(p.x * 200f, p.z * 200f, seed) * 0.6f);
                }
                for (int k = 0; k < 10; k++)
                {
                    float an = (float)rng.NextDouble() * Mathf.PI * 2f, r = (float)rng.NextDouble() * rs[i] * 0.8f;
                    mb.Sphere(new Vector3(off[i].x + Mathf.Cos(an) * r, ys[i] + 0.007f, off[i].z + Mathf.Sin(an) * r * 0.85f),
                        0.003f, G("b0ffe0"), 3, 5);
                }
            }
        }

        static void BuildTubeCoral(MB mb, System.Random rng)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f, r = Mathf.Sqrt(i / 16f) * 0.045f;
                var b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = 0.11f - r * 1.2f + (float)rng.NextDouble() * 0.02f;
                var dir = new Vector3(b.x * 3f, 1f, b.z * 3f).normalized;
                mb.Push(b, Quaternion.FromToRotation(Vector3.up, dir));
                Color32 c = Color32.Lerp(C("e85a20"), C("ffa030"), (float)rng.NextDouble());
                mb.Cylinder(Vector3.zero, h, 0.007f, 0.0085f, 8, c, false);
                mb.Torus(new Vector3(0, h, 0), 0.0075f, 0.0022f, 10, 4, G("ffe060"));
                mb.Disc(new Vector3(0, h - 0.003f, 0), 0.007f, 8, Vector3.up, C("5a2010"));
                mb.Pop();
            }
        }

        static void BuildPillarRocks(MB mb, System.Random rng)
        {
            // basalt columns packed on a hex grid, flat tops at different heights
            float r = 0.019f, dx = r * 1.73f;
            Vector2[] cells = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0.5f, 0.87f),
                new Vector2(-0.5f, 0.87f), new Vector2(0.5f, -0.87f), new Vector2(-0.5f, -0.87f), new Vector2(1.5f, 0.87f),
                new Vector2(-1.5f, -0.87f), new Vector2(2f, 0) };
            float[] hs = { 0.15f, 0.11f, 0.12f, 0.08f, 0.095f, 0.13f, 0.06f, 0.05f, 0.07f, 0.035f };
            for (int i = 0; i < cells.Length; i++)
            {
                var b = new Vector3(cells[i].x * dx, 0, cells[i].y * dx);
                Color32 c = Color32.Lerp(C("3a3e44"), C("5a5e66"), (float)rng.NextDouble());
                mb.Push(b, Quaternion.Euler(0, 30, 0));
                mb.Cylinder(Vector3.zero, hs[i], r * 0.98f, r * 0.94f, 6, c, true);
                mb.Pop();
            }
        }

        static void BuildMossyBoulder(MB mb, System.Random rng)
        {
            int s0 = mb.VertCount;
            Rock(mb, Vector3.zero, new Vector3(0.15f, 0.11f, 0.13f), C("7a7a74"), C("54544e"), rng, 0.28f);
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                var p = mb.V[i];
                float moss = mb.N[i].y + (Tex.ValueNoise(p.x * 40f, p.z * 40f + p.y * 30f, seed) - 0.5f) * 0.9f;
                if (moss > 0.45f)
                {
                    mb.C[i] = Color32.Lerp(C("3a7a2a"), C("6ab040"), Tex.ValueNoise(p.x * 90f, p.z * 90f, seed + 3));
                    mb.V[i] += mb.N[i] * 0.003f;
                }
            }
            for (int i = 0; i < 4; i++)
                Fuzzy(mb, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.07f, 0.1f + (float)rng.NextDouble() * 0.01f,
                    ((float)rng.NextDouble() - 0.5f) * 0.06f), 0.014f, C("3a7a2a"), C("7ac048"), rng, 1f);
        }

        static void BuildWhaleBones(MB mb)
        {
            Color32 a = C("e8dcc0"), b = C("bfae88");
            // the spine half sunk into the gravel, ribs arching up on both sides
            var spine = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                spine.Add(new Vector3((t - 0.5f) * 0.22f, 0.01f + Mathf.Sin(t * Mathf.PI) * 0.012f, Mathf.Sin(t * 3f) * 0.01f));
            }
            for (int i = 0; i <= 10; i++)
            {
                mb.Sphere(spine[i], new Vector3(0.008f, 0.009f, 0.011f) * (i == 0 ? 1.6f : 1f), 4, 7, i % 2 == 0 ? a : b);
                if (i < 10) mb.Box(spine[i] + Vector3.up * 0.009f, new Vector3(0.004f, 0.01f, 0.004f), a);
            }
            for (int i = 2; i <= 8; i += 1)
            {
                float t = i / 10f, size = Mathf.Sin(t * Mathf.PI) * 0.9f + 0.2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int k = 0; k <= 7; k++)
                    {
                        float u = k / 7f * Mathf.PI * 0.85f;
                        path.Add(spine[i] + new Vector3(0.004f * k * (i < 5 ? -1 : 1) * 0.3f, Mathf.Sin(u) * 0.07f * size,
                            side * (1f - Mathf.Cos(u)) * 0.045f * size));
                        rad.Add(Mathf.Lerp(0.0045f, 0.002f, k / 7f));
                    }
                    mb.Tube(path, rad, 5, Color32.Lerp(a, b, (i % 3) / 3f));
                }
            }
            // the skull end
            mb.Sphere(spine[0] + new Vector3(-0.03f, 0.008f, 0), new Vector3(0.035f, 0.016f, 0.025f), 6, 10, a);
            mb.Sphere(spine[0] + new Vector3(-0.025f, 0.016f, 0.014f), 0.006f, C("3a3020"), 3, 5);
            mb.Sphere(spine[0] + new Vector3(-0.025f, 0.016f, -0.014f), 0.006f, C("3a3020"), 3, 5);
        }

        static void BuildBeastSkull(MB mb, bool broken)
        {
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1.6f, 1.1f, 1.9f));
            int s0 = mb.VertCount;
            Build(mb, PM.Skull, broken);
            Hue(mb, s0, -1f, 0.92f);
            mb.Pop();
            // horns
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f;
                    path.Add(new Vector3(sd * (0.05f + t * 0.06f), 0.08f + Mathf.Sin(t * 2.2f) * 0.05f, 0.01f - t * 0.05f));
                    rad.Add(Mathf.Lerp(0.012f, 0.002f, t));
                }
                mb.Tube(path, rad, 6, C("d8ccb0"));
            }
        }

        static void BuildPirateShip(MB mb)
        {
            Color32 w = C("7a4a26"), w2 = C("a06a3a"), sail = C("efe6cc");
            var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.05f, 0.012f), new Vector2(0.085f, 0.05f),
                new Vector2(0.1f, 0.1f) };
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, 1.55f));
            mb.Lathe(prof, 18, w);
            mb.Pop();
            mb.Box(new Vector3(0, 0.097f, 0), new Vector3(0.18f, 0.01f, 0.29f), w2);
            mb.Box(new Vector3(0, 0.125f, -0.12f), new Vector3(0.16f, 0.05f, 0.07f), w);  // stern castle
            mb.Box(new Vector3(0, 0.155f, -0.12f), new Vector3(0.17f, 0.008f, 0.075f), w2);
            for (int i = 0; i < 3; i++)
            {
                float z = -0.06f + i * 0.075f, h = i == 1 ? 0.17f : 0.14f;
                mb.Cylinder(new Vector3(0, 0.1f, z), h, 0.006f, 0.005f, 8, w);
                for (int k = 0; k < 2; k++)
                {
                    float y0 = 0.13f + k * 0.065f * (h / 0.17f), sw = 0.15f - k * 0.04f;
                    mb.Box(new Vector3(0, y0 + 0.052f, z), new Vector3(sw + 0.01f, 0.005f, 0.005f), w);
                    mb.QuadFace(new Vector3(-sw * 0.5f, y0 + 0.05f, z + 0.004f), new Vector3(sw * 0.5f, y0 + 0.05f, z + 0.004f),
                        new Vector3(sw * 0.45f, y0, z + 0.016f), new Vector3(-sw * 0.45f, y0, z + 0.016f), sail, true);
                }
            }
            mb.QuadFace(new Vector3(0, 0.255f, 0.015f), new Vector3(0, 0.255f, -0.03f), new Vector3(0, 0.225f, -0.03f),
                new Vector3(0, 0.225f, 0.015f), C("1a1a1a"), true); // the skull flag
            mb.Sphere(new Vector3(0.001f, 0.241f, -0.008f), 0.006f, C("f0f0f0"), 4, 6);
            mb.Cylinder(new Vector3(0, 0.1f, 0.15f), 0.09f, 0.004f, 0.003f, 6, w); // bowsprit (leans forward below)
            for (int k = -2; k <= 2; k++)
                mb.Cylinder(new Vector3(k < 0 ? -0.098f : 0.098f, 0.07f, k * 0.05f), 0.012f, 0.006f, 0.006f, 6, C("2a2a2a"));
        }

        static void BuildSubmarine(MB mb)
        {
            Color32 y = C("ffc832"), y2 = C("e0a020"), d = C("3a3a44");
            mb.Sphere(new Vector3(0, 0.07f, 0), new Vector3(0.065f, 0.06f, 0.105f), 12, 16, y);
            mb.RoundBox(new Vector3(0, 0.13f, 0.01f), new Vector3(0.045f, 0.045f, 0.06f), 0.015f, y2);
            mb.Cylinder(new Vector3(0.008f, 0.15f, 0.02f), 0.012f, 0.004f, 0.004f, 6, d);
            mb.Box(new Vector3(0.008f, 0.162f, 0.026f), new Vector3(0.008f, 0.006f, 0.016f), d);
            for (int i = -1; i <= 1; i++) for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.Disc(new Vector3(sd * 0.06f, 0.075f, i * 0.035f), 0.011f, 10, new Vector3(sd, 0, 0), G("bfeaff"));
                mb.Push(new Vector3(sd * 0.059f, 0.075f, i * 0.035f), Quaternion.Euler(0, 0, 90));
                mb.Torus(Vector3.zero, 0.012f, 0.0025f, 10, 4, d);
                mb.Pop();
            }
            mb.Push(new Vector3(0, 0.07f, -0.1f), Quaternion.Euler(-90, 0, 0));
            mb.Cone(Vector3.zero, 0.02f, 0.012f, 8, d);
            mb.Pop();
            for (int k = 0; k < 3; k++)
            {
                mb.Push(new Vector3(0, 0.07f, -0.11f), Quaternion.Euler(0, 0, k * 120));
                mb.Box(new Vector3(0, 0.012f, 0), new Vector3(0.006f, 0.022f, 0.004f), d);
                mb.Pop();
            }
            mb.Box(new Vector3(0, 0.07f, -0.085f), new Vector3(0.12f, 0.006f, 0.02f), y2);
            mb.Box(new Vector3(0, 0.0f + 0.005f, 0), new Vector3(0.03f, 0.01f, 0.08f), d); // keel it rests on
        }

        static void BuildSeaMine(MB mb)
        {
            Color32 mm = C("2e3036"), m2 = C("8a8f99");
            mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.07f, 0.02f, 0.07f), C("4a4038"));
            for (int i = 0; i < 6; i++) mb.Torus(new Vector3(0, 0.03f + i * 0.012f, 0), 0.005f, 0.0015f, 8, 3, m2);
            mb.Sphere(new Vector3(0, 0.145f, 0), 0.045f, mm, 10, 14);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 2.4f, e = (i % 3 - 1) * 0.6f;
                var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)).normalized;
                mb.Push(new Vector3(0, 0.145f, 0) + dir * 0.04f, Quaternion.FromToRotation(Vector3.up, dir));
                mb.Cylinder(Vector3.zero, 0.016f, 0.005f, 0.004f, 6, m2);
                mb.Sphere(new Vector3(0, 0.017f, 0), 0.005f, G("ff4030"), 3, 5);
                mb.Pop();
            }
            mb.Cylinder(new Vector3(0, 0.185f, 0), 0.012f, 0.004f, 0.004f, 6, m2);
        }

        static void BuildSeaBase(MB mb)
        {
            Color32 hull = C("d8dde4"), dark = C("5a6270"), win = G("9fe8ff");
            mb.Box(new Vector3(0, 0.012f, 0), new Vector3(0.21f, 0.024f, 0.29f), dark);
            void Dome(Vector3 c, float r)
            {
                mb.Sphere(c, new Vector3(r, r * 0.9f, r), 10, 14, hull);
                for (int k = 0; k < 6; k++)
                {
                    float a = k / 6f * Mathf.PI * 2;
                    mb.Disc(c + new Vector3(Mathf.Cos(a) * r * 0.97f, r * 0.35f, Mathf.Sin(a) * r * 0.97f), r * 0.16f, 8,
                        new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)), win);
                }
            }
            Dome(new Vector3(0, 0.03f, -0.03f), 0.085f);
            Dome(new Vector3(-0.06f, 0.03f, 0.1f), 0.045f);
            Dome(new Vector3(0.065f, 0.03f, 0.09f), 0.04f);
            mb.Push(new Vector3(-0.03f, 0.05f, 0.05f), Quaternion.Euler(90, 20, 0));
            mb.Cylinder(Vector3.zero, 0.07f, 0.014f, 0.014f, 10, hull);
            mb.Pop();
            mb.Push(new Vector3(0.03f, 0.05f, 0.04f), Quaternion.Euler(90, -25, 0));
            mb.Cylinder(Vector3.zero, 0.07f, 0.014f, 0.014f, 10, hull);
            mb.Pop();
            mb.Cylinder(new Vector3(0, 0.1f, -0.03f), 0.11f, 0.008f, 0.006f, 8, dark);   // antenna mast
            mb.Sphere(new Vector3(0, 0.215f, -0.03f), 0.008f, G("ff5050"), 4, 6);
        }

        static void BuildRowboat(MB mb)
        {
            Color32 w = C("8a5a32"), w2 = C("b07a46");
            // the hull: up the outside, over the rim, down the inside (a shell without an inside vanishes from above)
            Color32 inner = C("6e4626"), rim = C("c08a52");
            var tilt = Quaternion.Euler(0, 0, 8);
            var stretch = new Vector3(1f, 1f, 2.1f);
            mb.Push(Vector3.zero, tilt, stretch);
            mb.Lathe(new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.04f, 0.01f), new Vector2(0.053f, 0.027f),
                new Vector2(0.058f, 0.045f), new Vector2(0.06f, 0.073f) }, 20, w);
            mb.Lathe(new List<Vector2> { new Vector2(0.06f, 0.073f), new Vector2(0.0592f, 0.075f), new Vector2(0.0545f, 0.075f),
                new Vector2(0.0538f, 0.073f) }, 20, rim);
            mb.Lathe(new List<Vector2> { new Vector2(0.0538f, 0.073f), new Vector2(0.052f, 0.045f), new Vector2(0.047f, 0.029f),
                new Vector2(0.036f, 0.016f), new Vector2(0.001f, 0.008f) }, 20, inner);
            mb.Pop();
            for (int i = -1; i <= 1; i++) mb.Box(new Vector3(0, 0.05f, i * 0.06f), new Vector3(0.1f, 0.006f, 0.022f), w2);
            mb.Push(new Vector3(0.03f, 0.06f, 0), Quaternion.Euler(80, 10, 0));
            mb.Cylinder(new Vector3(0, -0.1f, 0), 0.2f, 0.003f, 0.003f, 6, w2);
            mb.Box(new Vector3(0, 0.1f, 0), new Vector3(0.02f, 0.045f, 0.003f), w2);
            mb.Pop();
        }

        static void BuildBuoy(MB mb)
        {
            Color32 r = C("e8403a"), wht = C("f2f2ee");
            mb.Cylinder(Vector3.zero, 0.05f, 0.05f, 0.045f, 14, r);
            mb.Cylinder(new Vector3(0, 0.05f, 0), 0.03f, 0.045f, 0.035f, 14, wht);
            mb.Cylinder(new Vector3(0, 0.08f, 0), 0.04f, 0.035f, 0.022f, 14, r);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f;
                mb.Cylinder(new Vector3(Mathf.Cos(a) * 0.018f, 0.12f, Mathf.Sin(a) * 0.018f), 0.03f, 0.003f, 0.003f, 5,
                    C("3a3a3a"));
            }
            mb.Box(new Vector3(0, 0.152f, 0), new Vector3(0.045f, 0.004f, 0.045f), C("3a3a3a"));
            mb.Sphere(new Vector3(0, 0.135f, 0), 0.012f, G("ffe060"), 5, 8);
        }

        static void BuildReefCoral(MB mb, System.Random rng)
        {
            int s0 = mb.VertCount;
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 2.1f, 1f));
            Branch(mb, Vector3.zero, Vector3.up, 0.1f, 0.014f, 4, rng, C("8a3ab0"), C("e0a0ff"), false);
            mb.Pop();
            Hue(mb, s0, 0.8f, 1.05f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Stones, wood and ornaments.</summary>
    public static partial class PropArt
    {
        static void BuildRiverStone(MB mb, System.Random rng)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0, ((float)rng.NextDouble() - 0.5f) * 0.08f);
                float s = 0.025f + (float)rng.NextDouble() * 0.02f;
                mb.Sphere(p + Vector3.up * s * 0.4f, new Vector3(s * 1.3f, s * 0.6f, s), 6, 10,
                    Color32.Lerp(C("8a8a80"), C("c8c0b0"), (float)rng.NextDouble()));
            }
        }

        static void BuildSlateStack(MB mb, System.Random rng)
        {
            float y = 0;
            for (int i = 0; i < 5; i++)
            {
                float w = 0.16f - i * 0.02f;
                mb.Push(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.02f, y, 0),
                    Quaternion.Euler(0, (float)rng.NextDouble() * 40 - 20, 0));
                mb.RoundBox(new Vector3(0, 0.0125f, 0), new Vector3(w, 0.025f, w * 0.7f), 0.006f,
                    Color32.Lerp(C("3a4048"), C("5a626a"), (float)rng.NextDouble()), 1);
                mb.Pop();
                y += 0.025f;
                if (i == 1) y += 0.03f; // cave gap
            }
            mb.Box(new Vector3(-0.06f, 0.04f, 0), new Vector3(0.02f, 0.03f, 0.06f), C("3a4048"));
            mb.Box(new Vector3(0.06f, 0.04f, 0), new Vector3(0.02f, 0.03f, 0.06f), C("3a4048"));
        }

        static void BuildArchRock(MB mb, System.Random rng)
        {
            var path = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i <= 12; i++)
            {
                float a = i / 12f * Mathf.PI;
                path.Add(new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.12f, 0));
                rad.Add(0.035f + 0.008f * Mathf.Sin(i * 1.7f));
            }
            int s0 = mb.VertCount;
            mb.Tube(path, rad, 10, C("8a7a68"));
            Roughen(mb, s0, 0.008f, rng, C("6a5a48"), C("a89a80"));
        }

        static void BuildDriftwood(MB mb, PM m, System.Random rng)
        {
            Color32 a = m == PM.Driftwood ? C("6a4a2a") : C("3a2a1e"), b2 = m == PM.Driftwood ? C("a07850") : C("6a5040");
            Branch(mb, new Vector3(0, 0.01f, 0), new Vector3(0.5f, 0.8f, 0.1f).normalized, m == PM.Driftwood ? 0.12f : 0.1f,
                m == PM.Driftwood ? 0.02f : 0.012f, m == PM.Driftwood ? 3 : 4, rng, a, b2, false);
            mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 80));
            mb.Cylinder(new Vector3(0, -0.1f, 0), 0.2f, 0.022f, 0.016f, 8, a);
            mb.Pop();
        }

        static void BuildCastle(MB mb)
        {
            Color32 s = C("d8c8a0"), d = C("b0a078"), roof = C("c04040");
            mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.16f, 0.1f, 0.1f), s);
            for (int i = -1; i <= 1; i += 2)
            {
                mb.Cylinder(new Vector3(i * 0.08f, 0, 0.05f), 0.16f, 0.03f, 0.03f, 12, s);
                mb.Cone(new Vector3(i * 0.08f, 0.16f, 0.05f), 0.07f, 0.036f, 12, roof);
                mb.Cylinder(new Vector3(i * 0.08f, 0, -0.05f), 0.13f, 0.026f, 0.026f, 12, s);
                mb.Cone(new Vector3(i * 0.08f, 0.13f, -0.05f), 0.06f, 0.032f, 12, roof);
            }
            mb.Cylinder(new Vector3(0, 0.1f, 0), 0.1f, 0.035f, 0.035f, 12, s);
            mb.Cone(new Vector3(0, 0.2f, 0), 0.09f, 0.042f, 12, roof);
            mb.Box(new Vector3(0.001f, 0.3f, 0), new Vector3(0.002f, 0.04f, 0.002f), C("444444"));
            mb.QuadFace(new Vector3(0, 0.32f, 0), new Vector3(0, 0.32f, 0.03f), new Vector3(0, 0.3f, 0.03f),
                new Vector3(0, 0.3f, 0), C("ffd040"), true);
            mb.Box(new Vector3(0, 0.03f, 0.051f), new Vector3(0.04f, 0.06f, 0.004f), C("3a2a1a"));
            for (int i = 0; i < 5; i++)
                mb.Box(new Vector3(-0.06f + i * 0.03f, 0.107f, 0.045f), new Vector3(0.015f, 0.015f, 0.012f), d);
        }

        static void BuildShipwreck(MB mb)
        {
            Color32 w = C("6a4428"), w2 = C("8a5a34");
            mb.Push(new Vector3(0, 0.0f, 0), Quaternion.Euler(0, 0, 18));
            var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.05f, 0.01f), new Vector2(0.07f, 0.05f),
                new Vector2(0.075f, 0.09f) };
            mb.Push(new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(1f, 1f, 2.6f));
            mb.Lathe(prof, 16, w);
            mb.Pop();
            // deck
            mb.Box(new Vector3(0, 0.085f, 0), new Vector3(0.13f, 0.008f, 0.34f), w2);
            for (int i = -3; i <= 3; i++) mb.Box(new Vector3(0, 0.09f, i * 0.045f), new Vector3(0.13f, 0.002f, 0.004f), w);
            // broken mast
            mb.Push(new Vector3(0, 0.09f, 0.04f), Quaternion.Euler(-15, 0, 10));
            mb.Cylinder(Vector3.zero, 0.22f, 0.008f, 0.006f, 8, w);
            mb.Box(new Vector3(0, 0.16f, 0), new Vector3(0.12f, 0.006f, 0.006f), w);
            mb.QuadFace(new Vector3(-0.05f, 0.155f, 0.002f), new Vector3(0.05f, 0.155f, 0.002f),
                new Vector3(0.04f, 0.07f, 0.03f), new Vector3(-0.045f, 0.08f, 0.02f), C("d8ccb0"), true);
            mb.Pop();
            // hole
            mb.Sphere(new Vector3(0.068f, 0.05f, -0.05f), new Vector3(0.012f, 0.03f, 0.04f), 6, 8, C("1a1008"));
            mb.Pop();
            mb.Sphere(new Vector3(0.1f, 0.01f, 0.12f), 0.012f, C("2a2a2a"), 5, 8); // cannon ball
        }

        static void BuildDiver(MB mb)
        {
            Color32 suit = C("c89030"), brass = C("e0b040"), glass = C("203040");
            mb.Cylinder(new Vector3(-0.02f, 0, 0), 0.07f, 0.016f, 0.018f, 10, suit);
            mb.Cylinder(new Vector3(0.02f, 0, 0), 0.07f, 0.016f, 0.018f, 10, suit);
            mb.Box(new Vector3(-0.02f, 0.008f, 0.008f), new Vector3(0.024f, 0.016f, 0.04f), C("333333"));
            mb.Box(new Vector3(0.02f, 0.008f, 0.008f), new Vector3(0.024f, 0.016f, 0.04f), C("333333"));
            mb.RoundBox(new Vector3(0, 0.11f, 0), new Vector3(0.07f, 0.08f, 0.05f), 0.02f, suit);
            mb.Sphere(new Vector3(0, 0.18f, 0), 0.038f, brass, 10, 14);
            mb.Disc(new Vector3(0, 0.18f, 0.037f), 0.02f, 14, Vector3.forward, glass);
            mb.Torus(new Vector3(0, 0.18f, 0.036f), 0.021f, 0.004f, 14, 4, brass);
            mb.Push(new Vector3(0, 0.18f, 0.036f), Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, 0.021f, 0.004f, 14, 4, brass);
            mb.Pop();
            mb.Cylinder(new Vector3(-0.05f, 0.08f, 0), 0.06f, 0.012f, 0.012f, 8, suit);
            mb.Cylinder(new Vector3(0.05f, 0.08f, 0), 0.06f, 0.012f, 0.012f, 8, suit);
            mb.Cylinder(new Vector3(0, 0.1f, -0.035f), 0.07f, 0.018f, 0.018f, 10, C("8a8a8a"));
        }

        static void BuildSkull(MB mb)
        {
            Color32 b = C("ece4cc");
            mb.Sphere(new Vector3(0, 0.05f, 0), new Vector3(0.045f, 0.042f, 0.05f), 10, 14, b);
            mb.RoundBox(new Vector3(0, 0.018f, 0.025f), new Vector3(0.05f, 0.03f, 0.04f), 0.01f, b, 2);
            mb.Sphere(new Vector3(-0.017f, 0.052f, 0.04f), 0.013f, C("201810"), 6, 8);
            mb.Sphere(new Vector3(0.017f, 0.052f, 0.04f), 0.013f, C("201810"), 6, 8);
            mb.Sphere(new Vector3(0, 0.035f, 0.05f), new Vector3(0.006f, 0.008f, 0.004f), 4, 6, C("201810"));
            for (int i = 0; i < 6; i++)
                mb.Box(new Vector3(-0.014f + i * 0.0056f, 0.015f, 0.046f), new Vector3(0.0045f, 0.008f, 0.003f), C("fff8e0"));
        }

        static void BuildRubberDuck(MB mb)
        {
            Color32 y = C("ffd21a");
            mb.Sphere(new Vector3(0, 0.03f, 0), new Vector3(0.045f, 0.03f, 0.055f), 10, 14, y);
            mb.Sphere(new Vector3(0, 0.07f, 0.025f), 0.027f, y, 10, 14);
            mb.Sphere(new Vector3(0, 0.065f, 0.052f), new Vector3(0.016f, 0.006f, 0.014f), 5, 8, C("ff7a10"));
            mb.Sphere(new Vector3(-0.014f, 0.078f, 0.045f), 0.005f, C("111111"), 4, 6);
            mb.Sphere(new Vector3(0.014f, 0.078f, 0.045f), 0.005f, C("111111"), 4, 6);
            mb.Cone(new Vector3(0, 0.03f, -0.05f), 0.03f, 0.015f, 6, y);
        }

        static void BuildToilet(MB mb)
        {
            Color32 w = C("f4f4f0");
            mb.Cylinder(Vector3.zero, 0.05f, 0.025f, 0.035f, 14, w);
            mb.Push(new Vector3(0, 0.05f, 0.01f), Quaternion.identity, new Vector3(1f, 1f, 1.3f));
            mb.Torus(Vector3.zero, 0.035f, 0.01f, 18, 6, w);
            mb.Disc(new Vector3(0, -0.005f, 0), 0.03f, 16, Vector3.up, C("6ab0d0"));
            mb.Pop();
            mb.RoundBox(new Vector3(0, 0.09f, -0.045f), new Vector3(0.08f, 0.08f, 0.03f), 0.008f, w, 2);
            mb.Box(new Vector3(0.03f, 0.12f, -0.028f), new Vector3(0.012f, 0.004f, 0.004f), C("c0c0c8"));
            mb.Push(new Vector3(0, 0.06f, -0.04f), Quaternion.Euler(-80, 0, 0), new Vector3(1, 1, 1.3f));
            mb.Cylinder(Vector3.zero, 0.006f, 0.045f, 0.045f, 16, C("e0e0e0"));
            mb.Pop();
        }

        static void BuildPineappleHouse(MB mb)
        {
            int s0 = mb.VertCount;
            mb.Sphere(new Vector3(0, 0.09f, 0), new Vector3(0.07f, 0.09f, 0.07f), 14, 18, C("f0a020"));
            for (int i = s0; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                float a = Mathf.Atan2(p.z, p.x);
                float d = Mathf.Sin(a * 9f + p.y * 90f) * Mathf.Sin(a * 9f - p.y * 90f);
                mb.C[i] = d > 0.2f ? C("c07010") : C("f8b030");
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2;
                Leaf(mb, new Vector3(0, 0.17f, 0), new Vector3(Mathf.Cos(a) * 0.5f, 1, Mathf.Sin(a) * 0.5f).normalized,
                    0.09f + (i % 3) * 0.02f, 0.016f, C("3aa040"));
            }
            mb.Box(new Vector3(0, 0.04f, 0.066f), new Vector3(0.035f, 0.06f, 0.01f), C("4a90c0"));
            mb.Disc(new Vector3(0.035f, 0.11f, 0.06f), 0.014f, 12, new Vector3(0.4f, 0, 1).normalized, C("80d0ff"));
            mb.Torus(new Vector3(-0.04f, 0.1f, 0.058f), 0.014f, 0.003f, 12, 4, C("808890"));
        }

        static void BuildMoai(MB mb)
        {
            Color32 s = C("7a7a72");
            mb.RoundBox(new Vector3(0, 0.1f, 0), new Vector3(0.08f, 0.2f, 0.07f), 0.015f, s, 2);
            mb.RoundBox(new Vector3(0, 0.13f, 0.04f), new Vector3(0.025f, 0.06f, 0.025f), 0.008f, s, 1);
            mb.Box(new Vector3(0, 0.165f, 0.033f), new Vector3(0.07f, 0.015f, 0.012f), Mats.Shade(s, 0.8f));
            mb.Box(new Vector3(0, 0.07f, 0.036f), new Vector3(0.04f, 0.008f, 0.006f), Mats.Shade(s, 0.6f));
            mb.Box(new Vector3(0, 0.2f, 0), new Vector3(0.082f, 0.02f, 0.072f), C("a04a3a"));
        }

        static void BuildGnome(MB mb)
        {
            mb.Cylinder(Vector3.zero, 0.06f, 0.03f, 0.022f, 12, C("3060c0"));
            mb.Sphere(new Vector3(0, 0.075f, 0), 0.022f, C("f0c0a0"), 8, 10);
            mb.Sphere(new Vector3(0, 0.072f, 0.02f), 0.008f, C("f09080"), 5, 6);
            mb.Cone(new Vector3(0, 0.05f, 0.012f), 0.035f, 0.02f, 10, C("f4f4f4"));
            mb.Push(new Vector3(0, 0.085f, 0), Quaternion.Euler(-10, 0, 0));
            mb.Cone(Vector3.zero, 0.07f, 0.024f, 12, C("d02a2a"));
            mb.Pop();
        }

        static void BuildColumns(MB mb)
        {
            Color32 m2 = C("e8e2d4");
            mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.2f, 0.02f, 0.06f), m2);
            mb.Cylinder(new Vector3(-0.07f, 0.02f, 0), 0.16f, 0.018f, 0.016f, 12, m2);
            mb.Cylinder(new Vector3(0.07f, 0.02f, 0), 0.1f, 0.018f, 0.016f, 12, m2);
            mb.Box(new Vector3(-0.07f, 0.185f, 0), new Vector3(0.05f, 0.012f, 0.05f), m2);
            mb.Push(new Vector3(0.03f, 0.02f, 0.05f), Quaternion.Euler(0, 30, 90));
            mb.Cylinder(Vector3.zero, 0.08f, 0.017f, 0.017f, 12, m2);
            mb.Pop();
        }

        static void BuildLighthouse(MB mb)
        {
            for (int i = 0; i < 5; i++)
                mb.Cylinder(new Vector3(0, i * 0.04f, 0), 0.04f, 0.045f - i * 0.004f, 0.041f - i * 0.004f, 14,
                    i % 2 == 0 ? C("f0f0f0")
                        : C("d02a2a"));
            mb.Cylinder(new Vector3(0, 0.2f, 0), 0.035f, 0.027f, 0.027f, 12, G("fff0a0"));
            mb.Cone(new Vector3(0, 0.235f, 0), 0.04f, 0.035f, 12, C("303030"));
            mb.Torus(new Vector3(0, 0.2f, 0), 0.032f, 0.003f, 14, 4, C("303030"));
        }

        static void BuildVolcano(MB mb, System.Random rng)
        {
            var prof = new List<Vector2> { new Vector2(0.12f, 0), new Vector2(0.09f, 0.05f), new Vector2(0.05f, 0.12f),
                new Vector2(0.03f, 0.15f), new Vector2(0.02f, 0.14f) };
            int s0 = mb.VertCount;
            mb.Lathe(prof, 18, C("4a3030"));
            Roughen(mb, s0, 0.006f, rng, C("3a2424"), C("5a3a34"));
            for (int i = s0; i < mb.V.Count; i++) if (mb.V[i].y > 0.1f)
                mb.C[i] = Color32.Lerp(mb.C[i], G("ff6020"), (mb.V[i].y - 0.1f) / 0.05f);
            mb.Disc(new Vector3(0, 0.14f, 0), 0.022f, 12, Vector3.up, G("ffa020"));
        }

        static void BuildTinySofa(MB mb)
        {
            Color32 f = C("c04a6a");
            mb.RoundBox(new Vector3(0, 0.025f, 0), new Vector3(0.16f, 0.03f, 0.07f), 0.01f, f, 2);
            mb.RoundBox(new Vector3(0, 0.06f, -0.028f), new Vector3(0.16f, 0.06f, 0.018f), 0.008f, f, 2);
            mb.RoundBox(new Vector3(-0.075f, 0.045f, 0), new Vector3(0.018f, 0.05f, 0.07f), 0.008f, f, 2);
            mb.RoundBox(new Vector3(0.075f, 0.045f, 0), new Vector3(0.018f, 0.05f, 0.07f), 0.008f, f, 2);
            mb.RoundBox(new Vector3(-0.035f, 0.045f, 0.005f), new Vector3(0.065f, 0.015f, 0.055f), 0.006f, Mats.Shade(f, 1.15f),
                2);
            mb.RoundBox(new Vector3(0.035f, 0.045f, 0.005f), new Vector3(0.065f, 0.015f, 0.055f), 0.006f, Mats.Shade(f, 1.15f),
                2);
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * 0.07f, 0, (i < 2 ? -1 : 1) * 0.025f), 0.012f, 0.005f, 0.004f, 6,
                    C("4a3020"));
        }

        static void BuildDoNotTapSign(MB mb)
        {
            mb.Cylinder(Vector3.zero, 0.12f, 0.005f, 0.005f, 6, C("8a6a4a"));
            mb.Box(new Vector3(0, 0.12f, 0.006f), new Vector3(0.12f, 0.06f, 0.008f), C("fff4d0"));
            mb.Box(new Vector3(0, 0.12f, 0.0105f), new Vector3(0.1f, 0.012f, 0.001f), C("d02020"));
            mb.Box(new Vector3(0, 0.1f, 0.0105f), new Vector3(0.07f, 0.006f, 0.001f), C("202020"));
            mb.Box(new Vector3(0, 0.14f, 0.0105f), new Vector3(0.06f, 0.006f, 0.001f), C("202020"));
        }

        static void BuildGoldStatue(MB mb)
        {
            Color32 g = C("ffc830");
            mb.Cylinder(Vector3.zero, 0.04f, 0.05f, 0.045f, 16, C("2a2a2a"));
            mb.Push(new Vector3(0, 0.12f, 0), Quaternion.Euler(-60, 0, 0), Vector3.one * 0.18f);
            var fs = FishDB.ByName("Goldfish") ?? FishDB.Get(0);
            var fishMesh = FishArt.Get(fs).mesh;
            mb.Pop();
            mb.Append(fishMesh, Matrix4x4.TRS(new Vector3(0, 0.12f, 0), Quaternion.Euler(-60, 0, 0), Vector3.one * 0.18f), g,
                0);
            mb.Cylinder(new Vector3(0, 0.04f, 0), 0.03f, 0.012f, 0.012f, 8, g);
        }

        static void BuildUfo(MB mb)
        {
            mb.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(20, 0, 8));
            mb.Sphere(Vector3.zero, new Vector3(0.12f, 0.025f, 0.12f), 10, 20, C("b0b8c8"));
            mb.Sphere(new Vector3(0, 0.025f, 0), new Vector3(0.05f, 0.04f, 0.05f), 8, 14, C("80f0c0"));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2;
                mb.Sphere(new Vector3(Mathf.Cos(a) * 0.1f, -0.004f, Mathf.Sin(a) * 0.1f), 0.008f, i % 2 == 0 ? G("ff40c0")
                    : G("40ffd0"), 4, 6);
            }
            mb.Pop();
        }

        static void BuildSunkenCar(MB mb)
        {
            Color32 p = C("3aa0c8"), dark = C("202428");
            mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 8));
            mb.RoundBox(new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.07f, 0.14f), 0.025f, p, 2);
            mb.RoundBox(new Vector3(-0.02f, 0.1f, 0), new Vector3(0.16f, 0.06f, 0.12f), 0.02f, p, 2);
            mb.Box(new Vector3(-0.02f, 0.1f, 0.061f), new Vector3(0.13f, 0.04f, 0.002f), C("204050"));
            mb.Box(new Vector3(-0.02f, 0.1f, -0.061f), new Vector3(0.13f, 0.04f, 0.002f), C("204050"));
            for (int i = 0; i < 4; i++)
            {
                mb.Push(new Vector3((i % 2 == 0 ? -1 : 1) * 0.09f, 0.025f, (i < 2 ? -1 : 1) * 0.07f),
                    Quaternion.Euler(90, 0, 0));
                mb.Cylinder(new Vector3(0, -0.012f, 0), 0.024f, 0.028f, 0.028f, 12, dark);
                mb.Pop();
            }
            mb.Box(new Vector3(0.151f, 0.05f, 0.04f), new Vector3(0.004f, 0.015f, 0.025f), C("fff0c0"));
            mb.Box(new Vector3(0.151f, 0.05f, -0.04f), new Vector3(0.004f, 0.015f, 0.025f), C("fff0c0"));
            mb.Pop();
        }

        static void BuildBathtub(MB mb)
        {
            Color32 w = C("f4f0ea");
            var prof = new List<Vector2> { new Vector2(0.001f, 0.02f), new Vector2(0.05f, 0.022f), new Vector2(0.065f, 0.06f),
                new Vector2(0.068f, 0.08f), new Vector2(0.06f, 0.082f), new Vector2(0.055f, 0.04f),
                new Vector2(0.001f, 0.035f) };
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1.9f, 1f, 1f));
            mb.Lathe(prof, 20, w);
            mb.Pop();
            for (int i = 0; i < 4; i++)
                mb.Sphere(new Vector3((i % 2 == 0 ? -1 : 1) * 0.09f, 0.01f, (i < 2 ? -1 : 1) * 0.035f), 0.012f, C("d0a030"), 5,
                    6);
            mb.Cylinder(new Vector3(0.12f, 0.08f, 0), 0.04f, 0.004f, 0.004f, 6, C("c0c0c8"));
        }

        static void BuildGameConsole(MB mb)
        {
            mb.RoundBox(new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.04f, 0.1f), 0.01f, C("2a2a34"), 2);
            mb.Box(new Vector3(-0.04f, 0.041f, 0.01f), new Vector3(0.05f, 0.002f, 0.04f), C("4a4a5a"));
            mb.Sphere(new Vector3(0.04f, 0.042f, 0.02f), 0.007f, G("ff3050"), 4, 6);
            mb.Sphere(new Vector3(0.055f, 0.042f, 0.005f), 0.007f, G("30a0ff"), 4, 6);
            mb.Box(new Vector3(0, 0.02f, 0.051f), new Vector3(0.02f, 0.004f, 0.002f), G("40ff60"));
            var cable = new List<Vector3> { new Vector3(0.06f, 0.02f, -0.05f), new Vector3(0.1f, 0.005f, -0.08f),
                new Vector3(0.14f, 0.005f, -0.02f) };
            mb.Tube(cable, new List<float> { 0.004f, 0.004f, 0.004f }, 4, C("111111"));
            mb.RoundBox(new Vector3(0.15f, 0.008f, 0.0f), new Vector3(0.06f, 0.016f, 0.035f), 0.008f, C("2a2a34"), 2);
        }

        static void BuildTombstone(MB mb)
        {
            Color32 s = C("8a8f96");
            mb.RoundBox(new Vector3(0, 0.07f, 0), new Vector3(0.09f, 0.14f, 0.025f), 0.02f, s, 2);
            mb.Box(new Vector3(0, 0.1f, 0.013f), new Vector3(0.05f, 0.008f, 0.002f), C("4a4f56"));
            mb.Box(new Vector3(0, 0.11f, 0.013f), new Vector3(0.008f, 0.04f, 0.002f), C("4a4f56"));
            mb.Box(new Vector3(0, 0.005f, 0.03f), new Vector3(0.1f, 0.01f, 0.06f), C("5a4a3a"));
        }

        static void BuildCreepyDoll(MB mb)
        {
            mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.05f, 0.06f, 0.03f), 0.012f, C("a05a7a"), 2);
            mb.Sphere(new Vector3(0, 0.095f, 0), 0.032f, C("f0e0d8"), 10, 12);
            mb.Sphere(new Vector3(-0.012f, 0.1f, 0.026f), 0.009f, C("101010"), 5, 6);
            mb.Sphere(new Vector3(0.012f, 0.1f, 0.026f), 0.009f, C("101010"), 5, 6);
            mb.Sphere(new Vector3(-0.012f, 0.1f, 0.033f), 0.0025f, G("ff2020"), 3, 4);
            mb.Sphere(new Vector3(0.012f, 0.1f, 0.033f), 0.0025f, G("ff2020"), 3, 4);
            mb.Box(new Vector3(0, 0.082f, 0.03f), new Vector3(0.02f, 0.002f, 0.002f), C("701010"));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI;
                mb.Cylinder(new Vector3(Mathf.Cos(a) * 0.03f, 0.06f, -0.01f + Mathf.Sin(a) * 0.01f), 0.06f, 0.006f, 0.004f, 4,
                    C("3a2010"), false);
            }
            mb.Cylinder(new Vector3(-0.015f, 0, 0), 0.015f, 0.008f, 0.008f, 6, C("f0e0d8"));
            mb.Cylinder(new Vector3(0.015f, 0, 0), 0.015f, 0.008f, 0.008f, 6, C("f0e0d8"));
        }

        static void BuildBoot(MB mb)
        {
            Color32 lea = C("5a3a22"), sole = C("2a2018");
            mb.RoundBox(new Vector3(0, 0.03f, 0.04f), new Vector3(0.1f, 0.06f, 0.24f), 0.025f, lea);
            mb.RoundBox(new Vector3(0, 0.12f, -0.04f), new Vector3(0.1f, 0.2f, 0.1f), 0.03f, lea);
            mb.Box(new Vector3(0, 0.005f, 0.03f), new Vector3(0.11f, 0.012f, 0.27f), sole);
            mb.Torus(new Vector3(0, 0.22f, -0.04f), 0.045f, 0.008f, 10, 5, sole);
            mb.Box(new Vector3(0, 0.08f, 0.11f), new Vector3(0.06f, 0.004f, 0.02f), C("d8d0b0"));
        }
    }
}

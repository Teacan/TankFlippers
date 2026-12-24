using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Plants and the first corals.</summary>
    public static partial class PropArt
    {
        static void BuildRedLudwigia(MB mb, System.Random rng)
        {
            for (int s = 0; s < 6; s++)
            {
                float a = s / 6f * Mathf.PI * 2, r = 0.02f + (float)rng.NextDouble() * 0.03f;
                Vector3 b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = 0.18f + (float)rng.NextDouble() * 0.12f;
                mb.Cylinder(b, h, 0.004f, 0.003f, 5, C("7a2a2a"), false);
                for (int k = 2; k < 9; k++)
                {
                    float y = h * k / 9f;
                    for (int q = 0; q < 2; q++)
                    {
                        float la = k * 1.3f + q * Mathf.PI;
                        Vector3 d = new Vector3(Mathf.Cos(la), 0.3f, Mathf.Sin(la));
                        Leaf(mb, b + Vector3.up * y, d, 0.035f, 0.012f, Color32.Lerp(C("a8323a"), C("ff7050"), k / 9f));
                    }
                }
            }
        }

        static void BuildCarpetGrass(MB mb, System.Random rng)
        {
            mb.Box(new Vector3(0, 0.005f, 0), new Vector3(0.2f, 0.01f, 0.14f), C("3d6b2a"));
            for (int i = 0; i < 160; i++)
            {
                Vector3 b = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.2f, 0.008f,
                    ((float)rng.NextDouble() - 0.5f) * 0.14f);
                Vector3 d = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 1,
                    ((float)rng.NextDouble() - 0.5f) * 0.6f).normalized;
                Leaf(mb, b, d, 0.02f + (float)rng.NextDouble() * 0.015f, 0.004f,
                    Color32.Lerp(C("4a9a32"), C("9ee070"), (float)rng.NextDouble()));
            }
        }

        static void BuildCactusPlant(MB mb)
        {
            Color32 g = C("3c9a46");
            mb.Capsule(new Vector3(0, 0.1f, 0), 0.2f, 0.035f, g, 12);
            mb.Push(new Vector3(0.05f, 0.1f, 0), Quaternion.Euler(0, 0, -50));
            mb.Capsule(new Vector3(0, 0.03f, 0), 0.08f, 0.02f, g, 10);
            mb.Pop();
            mb.Push(new Vector3(-0.05f, 0.13f, 0), Quaternion.Euler(0, 0, 50));
            mb.Capsule(new Vector3(0, 0.03f, 0), 0.07f, 0.018f, g, 10);
            mb.Pop();
            mb.Sphere(new Vector3(0, 0.205f, 0), 0.015f, C("ff5aa0"), 5, 8);
            mb.Cylinder(Vector3.zero, 0.04f, 0.05f, 0.06f, 14, C("c86a3a"));
        }

        static void BuildBrainCoral(MB mb)
        {
            int start = mb.VertCount;
            mb.Sphere(new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.07f, 0.09f), 14, 20, C("b8a040"));
            for (int i = start; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                float w = Mathf.Sin(p.x * 160f + Mathf.Sin(p.z * 90f) * 2f);
                mb.V[i] = p + mb.N[i] * w * 0.004f;
                mb.C[i] = w > 0.3f ? C("d8c070") : C("8a7a30");
                if (mb.V[i].y < 0) mb.V[i] = new Vector3(mb.V[i].x, 0, mb.V[i].z);
            }
        }

        static void BuildAnemone(MB mb, System.Random rng)
        {
            mb.Cylinder(Vector3.zero, 0.03f, 0.05f, 0.045f, 14, C("b0405a"));
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = (float)rng.NextDouble() * 0.04f;
                Vector3 b = new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r);
                Vector3 d = new Vector3(Mathf.Cos(a) * r * 8f, 1, Mathf.Sin(a) * r * 8f).normalized;
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 4; k++)
                {
                    path.Add(b + d * k * 0.022f + new Vector3(Mathf.Sin(k + i) * 0.004f, 0, 0));
                    rad.Add(Mathf.Lerp(0.006f, 0.004f, k / 4f));
                }
                var cols = new List<Color32>();
                for (int k = 0; k <= 4; k++) cols.Add(k == 4 ? G("ff9ad0") : C("e06aa0"));
                mb.Tube(path, rad, 5, C("e06aa0"), true, cols);
            }
        }

        static void BuildMushroomCoral(MB mb)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f;
                Vector3 b = new Vector3(Mathf.Cos(a) * 0.05f * (i > 0 ? 1 : 0), 0.008f * i, Mathf.Sin(a) * 0.05f * (i > 0 ? 1 : 0));
                mb.Cylinder(b, 0.012f, 0.035f, 0.04f, 16, i % 2 == 0 ? G("40e0c0") : G("ff7ae0"));
                mb.Sphere(b + new Vector3(0, 0.012f, 0), 0.008f, C("2a6a5a"), 4, 6);
            }
        }
    }
}

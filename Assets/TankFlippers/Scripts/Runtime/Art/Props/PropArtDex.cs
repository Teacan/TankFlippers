using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The four pieces only the Fishdex gives away (<see cref="DexGoals"/>).</summary>
    public static partial class PropArt
    {
        static void BuildDex(MB mb, PM m)
        {
            if (m == PM.DexGuppy) BuildDexGuppy(mb);
            else if (m == PM.DexPearl) BuildDexPearl(mb);
            else if (m == PM.DexGlobe) BuildDexGlobe(mb);
            else BuildDexHelix(mb);
        }

        /// <summary>A round marble foot with a gold rim; returns its height.</summary>
        static float DexFoot(MB mb, float r, Color32 stone)
        {
            mb.Cylinder(Vector3.zero, 0.016f, r, r * 0.96f, 28, stone);
            mb.Torus(new Vector3(0, 0.017f, 0), r * 0.93f, 0.0035f, 28, 6, C("ffcf4a"));
            mb.Cylinder(new Vector3(0, 0.016f, 0), 0.014f, r * 0.82f, r * 0.74f, 28, stone);
            return 0.03f;
        }

        /// <summary>A golden guppy leaping out of a golden wave.</summary>
        static void BuildDexGuppy(MB mb)
        {
            float y = DexFoot(mb, 0.062f, C("3a2a5a"));
            Color32 gold = C("ffc62a"), deep = C("d88a12"), pale = C("ffe9a0");
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                mb.Push(new Vector3(Mathf.Cos(a) * 0.026f, y, Mathf.Sin(a) * 0.026f), Quaternion.Euler(Mathf.Sin(a) * 34f, 0, -Mathf.Cos(a) * 34f));
                mb.Cone(Vector3.zero, i % 2 == 0 ? 0.05f : 0.036f, 0.013f, 8, i % 2 == 0 ? gold : deep);
                mb.Sphere(new Vector3(0, i % 2 == 0 ? 0.05f : 0.036f, 0), 0.0045f, pale, 6, 8);
                mb.Pop();
            }
            mb.Cylinder(new Vector3(0, y, 0), 0.05f, 0.012f, 0.007f, 10, deep);
            var fish = FishArt.Get(FishDB.ByName("Guppy")).mesh;
            var at = Matrix4x4.TRS(new Vector3(0, y + 0.1f, 0.004f), Quaternion.Euler(-52, 0, 0), new Vector3(0.17f, 0.17f, 0.17f));
            int from = mb.VertCount;
            mb.Append(fish, at, gold, 0);
            // (a bit of shading by hand: dark below, light above)
            for (int i = from; i < mb.V.Count; i++)
                mb.C[i] = Color32.Lerp(mb.N[i].y > 0 ? gold : deep, mb.N[i].y > 0 ? pale : deep, Mathf.Abs(mb.N[i].y) * 0.6f);
            foreach (float x in new[] { -0.011f, 0.011f }) mb.Sphere(new Vector3(x, y + 0.146f, 0.033f), 0.005f, C("2a1a08"), 6, 8);
        }

        /// <summary>An open giant clam with a glowing pearl on a velvet tongue.</summary>
        static void BuildDexPearl(MB mb)
        {
            Color32 rim = C("8a6ad0"), shell = C("e8dcf4"), lip = C("ff9ac8"), tongue = C("d84a90");
            void Shell(float tilt, float side)
            {
                mb.Push(new Vector3(0, 0.022f, -0.05f), Quaternion.Euler(tilt, 0, 0));
                const int Ribs = 9, Seg = 54, Rings = 7;
                int at = mb.VertCount;
                for (int j = 0; j <= Rings; j++)
                    for (int i = 0; i <= Seg; i++)
                    {
                        float a = i / (float)Seg * Mathf.PI, k = j / (float)Rings, wave = Mathf.Cos(a * Ribs * 2f);
                        float r = k * (0.105f + 0.008f * wave * k);
                        float bowl = Mathf.Sin(k * Mathf.PI * 0.5f) * 0.03f * (1.4f - k) + wave * 0.004f * k;
                        var p = new Vector3(Mathf.Cos(a) * r, -side * (0.03f - bowl), Mathf.Sin(a) * r);
                        var c = k > 0.95f ? lip : Color32.Lerp(rim, shell, 0.35f + 0.65f * (wave * 0.5f + 0.5f) * k);
                        mb.Vert(p, Vector3.up * side, new Vector2(k, a), c);
                    }
                for (int j = 0; j < Rings; j++)
                    for (int i = 0; i < Seg; i++)
                    {
                        int a = at + j * (Seg + 1) + i, b = a + Seg + 1;
                        mb.Quad(a, a + 1, b + 1, b);
                        mb.Quad(a, b, b + 1, a + 1);
                    }
                mb.Pop();
            }
            Shell(0f, 1f);
            Shell(-58f, -1f);
            mb.Sphere(new Vector3(0, 0.018f, 0.004f), new Vector3(0.07f, 0.014f, 0.045f), 8, 20, tongue);
            mb.Sphere(new Vector3(0, 0.05f, 0.006f), 0.027f, Mats.Glow(C("ffe8f4")), 14, 20);
            mb.Sphere(new Vector3(-0.009f, 0.062f, 0.026f), 0.006f, Mats.Glow(C("ffffff")), 6, 8);
            for (int i = 0; i < 7; i++)
                mb.Sphere(new Vector3(Mathf.Sin(i * 2.4f) * 0.085f, 0.004f, 0.06f + Mathf.Cos(i * 1.7f) * 0.03f), 0.006f + i % 3 * 0.002f, i % 2 == 0 ? C("f4e4ff") : C("c8b8e8"), 6, 8);
        }

        /// <summary>A galaxy in a bowl: a dark globe full of coloured mist and stars, held by a silver claw.</summary>
        static void BuildDexGlobe(MB mb)
        {
            float y = DexFoot(mb, 0.056f, C("1e2440"));
            Color32 silver = C("c8d4e8");
            var mid = new Vector3(0, y + 0.075f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) / 4f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Tube(new List<Vector3> { d * 0.026f + Vector3.up * (y - 0.002f), d * 0.046f + Vector3.up * (y + 0.012f), d * 0.063f + Vector3.up * (y + 0.045f),
                    d * 0.0615f + Vector3.up * (y + 0.072f) }, new List<float> { 0.007f, 0.006f, 0.0045f, 0.002f }, 8, silver);
            }
            int from = mb.VertCount;
            mb.Sphere(mid, 0.06f, C("140c34"), 34, 44);
            Color deepBlue = Mats.Hex("1a0f4a"), violet = Mats.Hex("7a2ae0"), pink = Mats.Hex("ff4ab0"), cyan = Mats.Hex("2ac8ff");
            for (int i = from; i < mb.V.Count; i++)
            {
                var n = (mb.V[i] - mid) / 0.06f;
                float swirl = Mathf.Atan2(n.z, n.x) + n.y * 2.6f, band = Mathf.Sin(swirl * 2f + Tex.Fbm(n.x * 3f + 4f, n.y * 3f + n.z * 2f, 9) * 5f);
                var c = Color.Lerp(deepBlue, violet, Mathf.SmoothStep(-0.4f, 0.7f, band));
                c = Color.Lerp(c, pink, Mathf.SmoothStep(0.55f, 1f, band) * 0.8f);
                c = Color.Lerp(c, cyan, Mathf.SmoothStep(0.35f, 0.9f, Mathf.Sin(swirl * 3f + 1.7f)) * 0.45f);
                Color32 q = c;
                mb.C[i] = new Color32(q.r, q.g, q.b, 225);
            }
            var rng = new System.Random(77);
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, h = (float)rng.NextDouble() * 1.8f - 0.9f, q = Mathf.Sqrt(1f - h * h);
                mb.Sphere(mid + new Vector3(Mathf.Cos(a) * q, h, Mathf.Sin(a) * q) * 0.0598f, i % 7 == 0 ? 0.0026f : 0.0013f, Mats.Glow(i % 5 == 0 ? C("ffe08a") : C("ffffff")), 4, 6);
            }
            mb.Torus(mid, 0.082f, 0.0024f, 40, 6, Mats.Glow(C("a86a98")));
        }

        /// <summary>The family tree: two strands of coral wound round each other, a pearl for every generation.</summary>
        static void BuildDexHelix(MB mb)
        {
            float y = DexFoot(mb, 0.058f, C("2a4a4a"));
            const int N = 40;
            const float H = 0.22f, R = 0.034f;
            var a = new List<Vector3>();
            var b = new List<Vector3>();
            var ra = new List<float>();
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N, w = t * Mathf.PI * 3.6f, r = R * (0.8f + 0.2f * Mathf.Sin(t * Mathf.PI));
                a.Add(new Vector3(Mathf.Cos(w) * r, y + t * H, Mathf.Sin(w) * r));
                b.Add(new Vector3(-Mathf.Cos(w) * r, y + t * H, -Mathf.Sin(w) * r));
                ra.Add(Mathf.Lerp(0.0075f, 0.004f, t));
            }
            mb.Tube(a, ra, 8, C("ff5a8a"));
            mb.Tube(b, ra, 8, C("3ac8d8"));
            for (int i = 2; i < N; i += 4)
            {
                mb.Tube(new List<Vector3> { a[i], b[i] }, new List<float> { 0.0025f, 0.0025f }, 6, C("fff0d0"));
                mb.Sphere(Vector3.Lerp(a[i], b[i], 0.5f), 0.0062f, i % 8 == 2 ? Mats.Glow(C("ffd24a")) : C("fff8ec"), 8, 10);
            }
            mb.Sphere(a[N], 0.0095f, Mats.Glow(C("a83a60")), 8, 10);
            mb.Sphere(b[N], 0.0095f, Mats.Glow(C("2a90a0")), 8, 10);
        }
    }
}

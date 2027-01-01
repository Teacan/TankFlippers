using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The big animals of Sea Life Bay (sharks, mantas, turtles, jellyfish), too large for the fish of the game: one mesh each,
    /// nose
    /// +z, in metres. <see cref="CaveLife"/> lets them swim.</summary>
    public static class SeaGiants
    {
        static Color32 C(string h) => Mats.C32(h);

        /// <summary>Lets the toon shader bend a body from head (+z) to tail (-z): metres of sway at the tail, waves along it,
        /// speed.</summary>
        public static void Undulate(GameObject go, float len, float amp, float freq, float speed, float flap = 0f)
        {
            var mr = go.GetComponent<MeshRenderer>();
            var b = new MaterialPropertyBlock();
            b.SetFloat(Mats._SwimAmp, amp);
            b.SetFloat(Mats._SwimFreq, freq);
            b.SetFloat(Mats._SwimSpeed, speed);
            b.SetFloat(Mats._SwimPhase, len * 3.7f);
            b.SetFloat(Mats._SwimHead, len * 0.4f);
            b.SetFloat(Mats._SwimTail, -len * 0.5f);
            b.SetFloat(Mats._FlapAmp, flap);
            mr.SetPropertyBlock(b);
        }

        // ------------------------------------------------------------------ animals (nose +z, metres)
        /// <summary>kind 0 reef shark, 1 hammerhead, 2 whale shark, 3 dolphin.</summary>
        public static MB Shark(float L, int kind)
        {
            var mb = new MB();
            Color32 skin = kind == 2 ? C("3c5a78") : kind == 3 ? C("6a94b8") : kind == 1 ? C("7a8c98") : C("5c7488"), belly = C("e8eef0"),
                dark = Mats.Shade(skin, 0.78f);
            float R = L * (kind == 2 ? 0.115f : kind == 3 ? 0.105f : 0.095f);
            // a lofted body: rings from nose to tail
            float[] kz = { 0.5f, 0.47f, 0.4f, 0.28f, 0.12f, -0.06f, -0.22f, -0.34f, -0.43f, -0.47f };
            float[] kr = kind == 2 ? new[] { 0.62f, 0.82f, 0.95f, 1.0f, 1.0f, 0.86f, 0.6f, 0.36f, 0.2f, 0.14f }
                : kind == 3 ? new[] { 0.1f, 0.2f, 0.62f, 0.9f, 1.0f, 0.86f, 0.58f, 0.34f, 0.18f, 0.12f }
                : new[] { 0.06f, 0.3f, 0.62f, 0.92f, 1.0f, 0.84f, 0.56f, 0.32f, 0.18f, 0.13f };
            const int N = 14;
            int rings = kz.Length;
            for (int side = 0; side < 1; side++)
                for (int i = 0; i + 1 < rings; i++)
                    for (int k = 0; k < N; k++)
                    {
                        Vector3 P(int ri, int kk)
                        {
                            float a = kk * Mathf.PI * 2f / N;
                            float r = kr[ri] * R;
                            return new Vector3(Mathf.Cos(a) * r * (kind == 2 ? 1.12f : 0.86f), Mathf.Sin(a) * r * (kind == 2 ? 0.86f : 1f),
                                kz[ri] * L);
                        }
                        float am = (k + 0.5f) * Mathf.PI * 2f / N;
                        bool low = Mathf.Sin(am) < -0.35f;
                        mb.QuadFace(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), low ? belly : skin, true);
                    }
            void Fin(Color32 c, params Vector3[] p)
            {
                var m = Vector3.zero;
                foreach (var q in p) m += q;
                mb.FlatFan(new List<Vector3>(p) { p[0] }, m / p.Length, c, Mats.Shade(c, 0.9f), Vector3.right);
            }
            float h = L;
            // dorsal, second dorsal, pectorals
            Fin(dark, new Vector3(0, R * 0.9f, 0.10f * h), new Vector3(0, R * 0.95f + h * (kind == 3 ? 0.075f : 0.105f), -0.05f * h),
                new Vector3(0, R * 0.95f + h * 0.06f, -0.055f * h), new Vector3(0, R * 0.78f, -0.07f * h));
            if (kind != 3)
                Fin(dark, new Vector3(0, R * 0.5f, -0.25f * h), new Vector3(0, R * 0.5f + h * 0.03f, -0.31f * h),
                    new Vector3(0, R * 0.3f, -0.32f * h));
            foreach (var s in new[] { -1f, 1f })
            {
                Fin(dark, new Vector3(s * R * 0.7f, -R * 0.4f, 0.2f * h),
                    new Vector3(s * (R * 0.8f + h * (kind == 3 ? 0.1f : 0.17f)), -R * 0.7f - h * 0.045f, 0.06f * h),
                    new Vector3(s * (R * 0.8f + h * 0.1f), -R * 0.6f - h * 0.02f, 0.055f * h),
                    new Vector3(s * R * 0.7f, -R * 0.5f, 0.1f * h));
                float ez = (kind == 2 ? 0.44f : 0.41f) * h, ex = R * (kind == 2 ? 0.98f : 0.52f);
                if (kind != 1) mb.Sphere(new Vector3(s * ex, R * 0.14f, ez), h * 0.0085f + 0.02f, C("14141c"), 6, 8);
                if (kind == 0 || kind == 1) for (int g = 0; g < 4; g++)
                    mb.Box(new Vector3(s * R * 0.76f, -R * 0.02f, (0.27f - g * 0.016f) * h), new Vector3(0.02f, R * 0.7f, 0.012f), dark);
            }
            if (kind == 1)
            {
                mb.RoundBox(new Vector3(0, 0, 0.485f * h), new Vector3(h * 0.27f, R * 0.42f, h * 0.06f), R * 0.12f, skin, 1);
                foreach (var s in new[] { -1f, 1f })
                    mb.Sphere(new Vector3(s * h * 0.137f, 0, 0.49f * h), 0.05f + h * 0.006f, C("14141c"), 6, 8);
            }
            if (kind == 3)
            {
                mb.Sphere(new Vector3(0, -R * 0.2f, 0.52f * h), new Vector3(R * 0.26f, R * 0.18f, h * 0.055f), skin, 6, 10); // beak
                foreach (var s in new[] { -1f, 1f })
                    Fin(dark, new Vector3(0, 0, -0.44f * h), new Vector3(s * h * 0.12f, 0.01f, -0.53f * h),
                        new Vector3(s * h * 0.05f, 0.01f, -0.5f * h), new Vector3(0, 0, -0.485f * h)); // flukes
            }
            else
            {
                Fin(dark, new Vector3(0, R * 0.1f, -0.43f * h), new Vector3(0, h * 0.13f, -0.57f * h),
                    new Vector3(0, h * 0.11f, -0.565f * h), new Vector3(0, 0, -0.475f * h));
                Fin(dark, new Vector3(0, -R * 0.1f, -0.43f * h), new Vector3(0, -h * 0.075f, -0.53f * h),
                    new Vector3(0, -h * 0.06f, -0.53f * h), new Vector3(0, 0, -0.475f * h));
            }
            if (kind == 2)
            {
                // the whale shark's star map, and its letterbox mouth
                var r = new System.Random(5);
                for (int i = 0; i < 130; i++)
                {
                    float z = Mathf.Lerp(-0.4f, 0.44f, (float)r.NextDouble()),
                        a = Mathf.Lerp(0.05f, 0.95f, (float)r.NextDouble()) * Mathf.PI;
                    int j = 0;
                    while (j < rings - 2 && kz[j + 1] > z) j++;
                    float rr = Mathf.Lerp(kr[j], kr[j + 1], Mathf.InverseLerp(kz[j], kz[j + 1], z)) * R;
                    mb.Sphere(new Vector3(Mathf.Cos(a) * rr * 1.13f, Mathf.Sin(a) * rr * 0.87f, z * h),
                        new Vector3(0.05f, 0.05f, 0.05f) * (0.7f + (float)r.NextDouble() * 0.6f) * h / 9f, C("cfe2ee"), 4, 6);
                }
                mb.Box(new Vector3(0, -R * 0.05f, 0.5f * h), new Vector3(R * 1.15f, R * 0.24f, 0.05f), C("16202a"));
            }
            return mb;
        }

        public static MB Manta(float W)
        {
            var mb = new MB();
            Color32 top = C("2c3a4c"), low = C("e4eaee");
            const int N = 18;
            for (int s = 0; s < 2; s++)
            {
                var a = new List<Vector3>();
                var b = new List<Vector3>();
                var ca = new List<Color32>();
                for (int i = 0; i <= N; i++)
                {
                    float x = Mathf.Lerp(-1f, 1f, i / (float)N), ax = Mathf.Abs(x);
                    float th = 0.085f * W * Mathf.Pow(1f - ax, 1.4f) * (s == 0 ? 1f : -0.7f);
                    a.Add(new Vector3(x * W * 0.5f, th, W * (0.27f - 0.34f * Mathf.Pow(ax, 1.5f))));
                    b.Add(new Vector3(x * W * 0.5f, th * 0.35f, W * (-0.2f - 0.02f * ax + 0.04f * Mathf.Sin(ax * 3f)) + W * 0.08f * ax));
                    ca.Add(s == 0 ? top : low);
                }
                mb.Strip(a, b, ca, ca);
            }
            mb.Sphere(new Vector3(0, 0, W * 0.06f), new Vector3(W * 0.1f, W * 0.07f, W * 0.23f), top, 8, 12);
            mb.Sphere(new Vector3(0, -W * 0.012f, W * 0.06f), new Vector3(W * 0.094f, W * 0.066f, W * 0.22f), low, 8, 12);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Tube(new[] { new Vector3(s * W * 0.07f, 0, W * 0.25f), new Vector3(s * W * 0.085f, -W * 0.01f, W * 0.33f),
                    new Vector3(s * W * 0.065f, -W * 0.02f, W * 0.37f) }, new[] { W * 0.018f, W * 0.014f, W * 0.006f }, 6, top);
                mb.Sphere(new Vector3(s * W * 0.1f, W * 0.012f, W * 0.23f), W * 0.013f, C("0c0c12"), 6, 8);
                mb.Sphere(new Vector3(s * W * 0.16f, W * 0.05f, W * 0.1f), new Vector3(W * 0.055f, W * 0.012f, W * 0.03f), low, 5, 8);
            }
            mb.Tube(new[] { new Vector3(0, 0, -W * 0.2f), new Vector3(0, 0.02f * W, -W * 0.5f), new Vector3(0, 0, -W * 0.72f) },
                new[] { W * 0.014f, W * 0.008f, W * 0.003f }, 5, top);
            return mb;
        }

        public static MB Turtle(float L)
        {
            var mb = new MB();
            Color32 shell = C("6a7a3c"), plate = C("8a9a50"), skin = C("7ab08a");
            mb.Sphere(Vector3.zero, new Vector3(L * 0.36f, L * 0.16f, L * 0.45f), shell, 9, 14);
            mb.Sphere(new Vector3(0, -L * 0.03f, 0), new Vector3(L * 0.33f, L * 0.12f, L * 0.42f), C("e8dca8"), 8, 12);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var p = i == 6 ? new Vector3(0, L * 0.145f, 0) : new Vector3(Mathf.Cos(a) * L * 0.2f, L * 0.115f, Mathf.Sin(a) * L * 0.25f);
                mb.Sphere(p, new Vector3(L * 0.085f, L * 0.03f, L * 0.1f), plate, 5, 8);
            }
            mb.Sphere(new Vector3(0, L * 0.03f, L * 0.55f), new Vector3(L * 0.1f, L * 0.09f, L * 0.13f), skin, 8, 10);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(s * L * 0.075f, L * 0.06f, L * 0.61f), L * 0.022f, C("14141c"), 5, 8);
                mb.Push(new Vector3(s * L * 0.3f, 0, L * 0.26f), Quaternion.Euler(0, s * 32f, 0));
                mb.Sphere(new Vector3(s * L * 0.24f, 0, 0), new Vector3(L * 0.3f, L * 0.025f, L * 0.1f), skin, 5, 10);
                mb.Pop();
                mb.Push(new Vector3(s * L * 0.24f, 0, -L * 0.36f), Quaternion.Euler(0, s * -40f, 0));
                mb.Sphere(new Vector3(s * L * 0.1f, 0, 0), new Vector3(L * 0.15f, L * 0.02f, L * 0.08f), skin, 5, 8);
                mb.Pop();
            }
            return mb;
        }

        public static MB Jellyfish(Color32 bell, Color32 frill, System.Random r)
        {
            var mb = new MB();
            var gb = Mats.Glow(bell);
            var gf = Mats.Glow(frill);
            mb.Lathe(new List<Vector2> { new Vector2(0.94f, 0f), new Vector2(1f, 0.12f), new Vector2(0.93f, 0.36f),
                new Vector2(0.72f, 0.6f), new Vector2(0.4f, 0.76f), new Vector2(0.001f, 0.82f) }, 16, gb);
            mb.Lathe(new List<Vector2> { new Vector2(0.001f, 0.34f), new Vector2(0.5f, 0.24f), new Vector2(0.94f, 0f) }, 16, gf);
            for (int i = 0; i < 4; i++)
                mb.Sphere(new Vector3(Mathf.Cos(i * 1.57f) * 0.34f, 0.72f, Mathf.Sin(i * 1.57f) * 0.34f), new Vector3(0.2f, 0.05f, 0.2f),
                    gf, 5, 8);
            for (int i = 0; i < 9; i++)
            {
                bool arm = i < 4;
                float a = i * 2.399f, rr = arm ? 0.2f : 0.78f, len = arm ? 1.5f : 2.3f;
                var p = new List<Vector3>();
                var w = new List<float>();
                float ph = (float)r.NextDouble() * 6f;
                for (int k = 0; k <= 7; k++)
                {
                    float u = k / 7f;
                    p.Add(new Vector3(Mathf.Cos(a) * rr + Mathf.Sin(u * 6f + ph) * 0.12f * u, 0.1f - u * len,
                        Mathf.Sin(a) * rr + Mathf.Cos(u * 5f + ph) * 0.12f * u));
                    w.Add(Mathf.Lerp(arm ? 0.1f : 0.03f, 0.01f, u));
                }
                mb.Tube(p, w, 4, arm ? gf : gb);
            }
            return mb;
        }
    }
}

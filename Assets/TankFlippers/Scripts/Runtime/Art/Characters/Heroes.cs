using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The eight playable characters. All lengths in metres, +z is forward, y = 0 the floor (heads: y = 0 the neck).</summary>
    public static partial class HeroArt
    {
        // ================================================================== 0 Finn: lanky, sleepy, socks in sandals
        static void Finn(Ctx c)
        {
            Color32 skin = c.l.skin, hair = c.l.hair, shirt = c.l.shirt, shorts = c.l.pants, orange = c.l.accent, sock = H("fbf7ee");
            var r = c.rig;
            r.height = 1.8f;
            r.hip = 0.6f;
            r.waddle = 3f;
            r.lean = -4f;
            r.cadence = 0.85f;
            r.armOut = 5f;
            r.armUp = 8f;
            var p = new Prof(2.4f, 0.52f, 0.12f, 0.09f, 0.1f, 0.6f, 0.168f, 0.118f, 0.125f, 0.72f, 0.158f, 0.112f, 0.11f, 0.84f, 0.155f,
                0.114f, 0.102f, 0.97f, 0.176f, 0.116f, 0.11f, 1.06f, 0.165f, 0.1f, 0.1f, 1.115f, 0.1f, 0.072f, 0.075f, 1.14f, 0.062f,
                0.058f, 0.058f);
            Body(c.torso, p, shirt, new[] { new Band(0.5f, 0.655f, shorts), new Band(0.655f, 0.69f, Sh(shirt, 0.86f), 0.014f),
                new Band(0.69f, 0.86f, shirt, 0.011f) });
            // shirt print: a sunset over a wave
            Decal(c.torso, p.Front, Disc(0, 0.945f, 0.062f, 0.062f), 22, 3, 0.004f, orange);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.915f - i * 0.022f;
                Decal(c.torso, p.Front,
                    (u, v) => new Vector2((u - 0.5f) * 0.19f, y + Mathf.Sin(u * Mathf.PI * 4f + i) * 0.006f + (v - 0.5f) * 0.011f), 18, 1,
                    0.007f, i == 1 ? H("ffd97a")
                        : H("f7fbff"));
            }
            // neck, crew collar and a shark tooth on a cord
            c.torso.Cylinder(V(0, 1.09f, -0.004f), 0.12f, 0.056f, 0.052f, 16, skin);
            c.torso.Torus(V(0, 1.128f, 0), 0.066f, 0.014f, 20, 7, Sh(shirt, 0.86f));
            for (int s = -1; s <= 1; s += 2)
                Curve(c.torso, V(s * 0.072f, 1.112f, 0.03f), V(s * 0.06f, 1.1f, p.Front(s * 0.05f, 1.09f) + 0.008f),
                    V(s * 0.03f, 1.085f, p.Front(0, 1.085f) + 0.008f), V(0, 1.077f, p.Front(0, 1.077f) + 0.006f), 0.0062f, 0.0062f,
                    H("5a3a24"), 7, 7);
            c.torso.Push(V(0, 1.078f, p.Front(0, 1.075f) + 0.016f), E(188, 0, 0));
            c.torso.Cone(V(0, -0.012f, 0), 0.048f, 0.017f, 10, H("fffaf0"));
            c.torso.Pop();

            Head(c, 1.16f);
            var h = new HeadP { c = V(0, 0.2f, 0), w = 0.166f, up = 0.2f, down = 0.215f, d = 0.176f, n = 2.35f, bot = -0.1f, chin = 0.035f,
                cheek = 0.006f };
            var m = Skull(c.skull, h, skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Soft(c.skull, V(s * 0.172f, 0.19f, -0.01f), E(0, s * 22f, s * -10f), V(0.02f, 0.05f, 0.034f), skin, 2f);
                Soft(c.skull, V(s * 0.186f, 0.192f, 0.0f), E(0, s * 22f, s * -10f), V(0.01f, 0.03f, 0.02f), Sh(skin, 0.82f), 2f, 6, 10);
            }
            // the nose, and sun cream across it
            Soft(c.skull, V(0, 0.168f, m.Z(0, 0.168f) + 0.02f), E(-12, 0, 0), V(0.034f, 0.05f, 0.042f), Mix(skin, H("f08070"), 0.16f),
                2.1f);
            Color32 zinc = H("f4fbff");
            Soft(c.skull, V(0, 0.186f, m.Z(0, 0.186f) + 0.019f), E(-12, 0, 0), V(0.036f, 0.018f, 0.0425f), zinc, 2.4f);
            for (int s = -1; s <= 1; s += 2)
                Decal(c.skull, m.Z,
                    (u, v) => new Vector2(s * Mathf.Lerp(0.026f, 0.12f, u),
                        0.182f + (v - 0.5f) * Mathf.Lerp(0.032f, 0.022f, u) + Mathf.Sin(u * 5f) * 0.003f), 8, 2, 0.004f, zinc);
            // chin tuft
            Soft(c.skull, h.At(V(0, -0.86f, 0.62f)) + V(0, 0.004f, 0.004f), E(20, 0, 0), V(0.024f, 0.034f, 0.02f), Sh(hair, 0.82f), 2f);
            var f = new Face { skin = skin, brow = Sh(hair, 0.72f), lip = Mix(Sh(skin, 0.82f), H("d06060"), 0.25f),
                lid = Mix(skin, H("c07860"), 0.22f), iris = c.l.eye, ex = 0.06f, ey = 0.252f, rx = 0.052f, ry = 0.058f, lidL = -6f,
                lidR = -12f, rollL = 5f, rollR = -5f, my = 0.082f, mw = 0.066f, mouth = 1, browR = 0.012f, browGap = 0.012f, browIn = 0.05f,
                browOut = -0.12f, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);

            // sun-bleached mop: a cap of hair with shaggy locks, over it the slouchy beanie
            Shell(c.skull, h, 1.07f, null, ph => Mathf.Cos(ph) > 0 ? Mathf.Lerp(112f, 58f, Mathf.Pow(Mathf.Cos(ph), 0.7f))
                : Mathf.Lerp(112f, 128f, -Mathf.Cos(ph)), hair);
            for (int s = -1; s <= 1; s += 2)
            {
                var mb = new MB();
                for (int i = 0; i < 3; i++)
                {
                    float z = 0.055f - i * 0.075f;
                    float L = 0.2f + (i % 2) * 0.05f;
                    Curve(mb, V(0, 0, z), V(s * 0.03f, -0.05f, z), V(s * 0.03f, -L * 0.7f, z * 1.1f), V(s * 0.055f, -L, z * 1.15f + 0.012f),
                        0.042f, 0.007f, i == 1 ? Sh(hair, 0.93f) : hair, 7, 10, 0.012f);
                }
                Dangle(c, "Locks" + s, c.head, V(s * 0.166f, 0.27f, -0.005f), mb, V(s * 0.03f, -0.22f, 0), 90f, 7f, 22f);
            }
            {
                var mb = new MB();
                for (int i = -2; i <= 2; i++)
                {
                    float L = 0.27f - Mathf.Abs(i) * 0.02f + (i & 1) * 0.03f;
                    Curve(mb, V(i * 0.058f, 0, Mathf.Abs(i) * 0.012f), V(i * 0.062f, -0.08f, -0.05f), V(i * 0.066f, -L * 0.75f, -0.03f),
                        V(i * 0.074f, -L, -0.06f), 0.046f, 0.008f, (i & 1) == 0 ? hair : Sh(hair, 0.92f), 7, 10, 0.012f);
                }
                Dangle(c, "LocksBack", c.head, V(0, 0.27f, -0.15f), mb, V(0, -0.26f, -0.04f), 80f, 7f, 24f);
            }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 2; i++)
                Curve(c.skull, V(s * (0.12f + i * 0.026f), 0.268f, 0.112f - i * 0.03f),
                    V(s * (0.14f + i * 0.024f), 0.25f, 0.128f - i * 0.035f), V(s * (0.145f + i * 0.025f), 0.24f, 0.118f - i * 0.03f),
                    V(s * (0.168f + i * 0.018f), 0.185f + i * 0.02f, 0.1f - i * 0.035f), 0.026f, 0.006f, i == 0 ? Sh(hair, 0.95f) : hair, 7,
                    9, 0.005f);
            var bh = new HeadP { c = V(0, 0.285f, -0.008f), w = 0.186f, up = 0.165f, down = 0.12f, d = 0.192f, n = 2.1f, bot = 0, chin = 0,
                cheek = 0, lean = -0.055f };
            Shell(c.skull, bh, 1f, null, ph => 92f, orange);
            c.skull.Push(V(0, 0.29f, -0.006f), E(-7, 0, 0), V(1f, 1.5f, 1.03f));
            c.skull.Torus(Vector3.zero, 0.187f, 0.022f, 30, 9, Sh(orange, 0.84f));
            c.skull.Pop();
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f;
                c.skull.Push(V(0, 0.29f, -0.006f), E(-7, 0, 0));
                Soft(c.skull, V(Mathf.Cos(a) * 0.207f, 0, Mathf.Sin(a) * 0.212f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0),
                    V(0.0045f, 0.026f, 0.012f), Sh(orange, 0.74f), 2.4f, 5, 8);
                c.skull.Pop();
            }
            {
                var mb = new MB();
                Curve(mb, V(0, -0.02f, 0.02f), V(0, 0.03f, 0), V(0, 0.06f, -0.03f), V(0, 0.05f, -0.075f), 0.055f, 0.02f, orange, 7, 12);
                mb.Sphere(V(0, 0.045f, -0.11f), 0.05f, H("fff6e6"), 9, 14);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f, y = 1f - i / 4.5f, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                    mb.Sphere(V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q) * 0.032f + V(0, 0.045f, -0.11f), 0.026f, H("fff6e6"), 5, 8);
                }
                Dangle(c, "Pom", c.head, V(0, 0.435f, -0.06f), mb, V(0, 0.05f, -0.11f), 120f, 6f, 45f);
            }

            Arms(c, new ArmP { at = V(0.172f, 1.045f, 0), len = 0.5f, r0 = 0.047f, r1 = 0.036f, arm = skin, sleeve = shirt,
                sleeveTo = 0.38f, sleeveUp = 0.02f, handC = skin, hand = 1.28f, extra = (mb, right) =>
                {
                    if (!right) for (int i = 0; i < 3; i++)
                    mb.Torus(V(0, -0.445f + i * 0.02f, 0.002f), 0.041f, 0.0085f, 18, 6, i == 1 ? H("fff0c8")
                        : i == 0 ? orange
                        : H("3ad0b0"));
                } });
            Legs(c, 0.088f, 0.6f, 0.066f, 0.05f, skin, 0.52f, shorts, 0.02f, (mb, right) =>
            {
                // tennis socks in sandals. On purpose.
                mb.Cylinder(V(0, 0.07f, 0), 0.12f, 0.053f, 0.056f, 16, sock, false);
                mb.Torus(V(0, 0.19f, 0), 0.053f, 0.012f, 18, 6, sock);
                for (int i = 0; i < 2; i++) mb.Torus(V(0, 0.152f - i * 0.026f, 0), 0.0535f, 0.0065f, 18, 5, i == 0 ? orange : shirt);
                Soft(mb, V(0, 0.016f, 0.055f), V(0.068f, 0.018f, 0.142f), H("6a4428"), 3f, 7, 20);
                Soft(mb, V(0, 0.06f, 0.05f), V(0.056f, 0.046f, 0.12f), sock, 2.2f, 9, 18);
                foreach (var z in new[] { 0.035f, 0.11f })
                {
                    mb.Push(V(0, 0.03f, z), E(90, 0, 0), V(1f, 1f, z > 0.1f ? 1.12f : 1.35f));
                    mb.Torus(Vector3.zero, 0.061f, 0.013f, 20, 6, H("8a5a34"), 1f);
                    mb.Pop();
                }
            });
            // flower print on the shorts' sides
            Decal(c.torso, p.Front, Disc(-0.1f, 0.6f, 0.02f, 0.02f), 12, 2, 0.004f, orange);
            Decal(c.torso, p.Front, Disc(0.085f, 0.625f, 0.016f, 0.016f), 12, 2, 0.004f, shirt);
        }

        // ================================================================== 1 Coral: small, punk, never takes the flippers off
        static void Coral(Ctx c)
        {
            Color32 skin = c.l.skin, suit = c.l.shirt, pink = c.l.hair, teal = c.l.accent, tank = H("ffcf3a"), strap = H("55557a");
            var r = c.rig;
            r.height = 1.66f;
            r.hip = 0.46f;
            r.waddle = 5f;
            r.cadence = 1.15f;
            r.armOut = 9f;
            r.armUp = 18f;
            r.footLift = 1f;
            var p = new Prof(2.35f, 0.39f, 0.11f, 0.09f, 0.1f, 0.46f, 0.172f, 0.125f, 0.14f, 0.54f, 0.17f, 0.124f, 0.135f, 0.655f, 0.134f,
                0.108f, 0.104f, 0.77f, 0.156f, 0.13f, 0.112f, 0.87f, 0.158f, 0.112f, 0.105f, 0.925f, 0.1f, 0.075f, 0.075f, 0.955f, 0.062f,
                0.058f, 0.058f);
            Body(c.torso, p, suit, new[] { new Band(0.585f, 0.635f, teal, 0.012f), new Band(0.92f, 0.955f, teal, 0.004f) });
            // chevron, zip, weight belt
            for (int s = -1; s <= 1; s += 2)
                Decal(c.torso, p.Front,
                    (u, v) => new Vector2(s * Mathf.Lerp(0.004f, 0.13f, u), Mathf.Lerp(0.745f, 0.825f, u) + (v - 0.5f) * 0.03f), 8, 1,
                    0.004f, teal);
            c.torso.Tube(new[] { V(0, 0.65f, p.Front(0, 0.65f)), V(0, 0.75f, p.Front(0, 0.75f)), V(0, 0.84f, p.Front(0, 0.84f)),
                V(0, 0.92f, p.Front(0, 0.92f)) }, new[] { 0.007f, 0.007f, 0.007f, 0.007f }, 6, H("c8d0dc"));
            Soft(c.torso, V(0, 0.61f, p.Front(0, 0.61f) + 0.018f), V(0.034f, 0.03f, 0.014f), H("e8eef4"), 4f, 8, 14);
            foreach (var x in new[] { -0.105f, 0.105f })
                Soft(c.torso, V(x, 0.61f, p.Front(x, 0.61f) + 0.014f), E(0, x * 330f, 0), V(0.032f, 0.036f, 0.022f), H("8a92a4"), 3.6f, 8,
                    14);
            // air tank with stickers, valve, harness, and the regulator dangling on its hose
            float tz = -p.Back(0, 0.7f) - 0.07f;
            Soft(c.torso, V(0, 0.71f, tz), V(0.082f, 0.23f, 0.082f), tank, 3.2f, 14, 22);
            foreach (var y in new[] { 0.6f, 0.82f }) c.torso.Torus(V(0, y, tz), 0.082f, 0.011f, 22, 6, strap);
            c.torso.Cylinder(V(0, 0.93f, tz), 0.05f, 0.026f, 0.022f, 12, H("b8c0cc"));
            c.torso.Push(V(0, 0.975f, tz), E(0, 0, 90));
            c.torso.Cylinder(V(0, -0.05f, 0), 0.1f, 0.017f, 0.017f, 10, H("e84a5a"));
            c.torso.Pop();
            for (int s = -1; s <= 1; s += 2) Strap(c.torso, p, s * 0.096f, 0.63f, 0.7f, 0.014f, strap);
            {
                var mb = new MB();
                Curve(mb, V(0, 0, 0), V(0.015f, -0.05f, 0.03f), V(0.02f, -0.1f, 0.02f), V(0f, -0.13f, 0.012f), 0.011f, 0.011f, H("3c3c56"),
                    8, 8);
                Soft(mb, V(-0.002f, -0.15f, 0.018f), V(0.03f, 0.03f, 0.022f), teal, 2.4f);
                Soft(mb, V(-0.002f, -0.15f, 0.04f), V(0.017f, 0.017f, 0.006f), H("e8fffa"), 2.2f, 6, 12);
                Dangle(c, "Regulator", c.body, V(0.075f, 0.905f, 0.095f), mb, V(0, -0.15f, 0.015f), 90f, 5f, 40f);
            }
            Curve(c.torso, V(0.03f, 0.95f, tz), V(0.13f, 1.0f, -0.1f), V(0.12f, 0.98f, 0.03f), V(0.075f, 0.905f, 0.095f), 0.011f, 0.011f,
                H("3c3c56"), 10, 8);
            c.torso.Cylinder(V(0, 0.92f, 0), 0.08f, 0.054f, 0.05f, 16, skin);

            Head(c, 0.965f);
            var h = new HeadP { c = V(0, 0.185f, 0), w = 0.192f, up = 0.19f, down = 0.172f, d = 0.186f, n = 2.2f, bot = -0.26f,
                cheek = 0.016f, chin = 0.02f };
            var m = Skull(c.skull, h, skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Soft(c.skull, V(s * 0.196f, 0.175f, -0.015f), E(0, s * 22f, s * -8f), V(0.019f, 0.044f, 0.032f), skin, 2f);
                c.skull.Push(V(s * 0.208f, 0.128f, -0.01f), E(0, 0, 90));
                c.skull.Torus(Vector3.zero, 0.022f, 0.0065f, 14, 6, H("ffd75a"));
                c.skull.Pop();
                c.skull.Sphere(V(s * 0.213f, 0.2f, -0.012f), 0.009f, H("ffd75a"), 6, 8);
                for (int i = 0; i < 3; i++)
                    Decal(c.skull, m.Z, Disc(s * (0.085f + i * 0.026f), 0.108f + (i == 1 ? 0.018f : 0f), 0.0062f, 0.0062f), 10, 1, 0.0015f,
                        Sh(skin, 0.68f), 0);
            }
            Soft(c.skull, V(0, 0.134f, m.Z(0, 0.134f) + 0.008f), V(0.022f, 0.018f, 0.02f), Mix(skin, H("e86a6a"), 0.2f), 2f);
            var f = new Face { skin = skin, brow = pink, lip = H("b8406a"), lid = H("8a3a8a"), iris = c.l.eye, ex = 0.076f, ey = 0.198f,
                rx = 0.06f, ry = 0.068f, lidL = -26f, lidR = -34f, rollL = -7f, rollR = 7f, my = 0.066f, mw = 0.05f, mouth = 2,
                browR = 0.0125f, browGap = -0.002f, browIn = -0.2f, browOut = 0.08f, lashes = true, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // undercut + a mohawk like a coral branch
            Shell(c.skull, h, 1.035f, null, ph => Mathf.Cos(ph) > 0 ? Mathf.Lerp(82f, 48f, Mathf.Pow(Mathf.Cos(ph), 0.8f))
                : Mathf.Lerp(82f, 122f, -Mathf.Cos(ph)), Sh(pink, 0.6f));
            {
                var mb = new MB();
                var o = V(0, 0.3f, 0);
                for (int i = 0; i < 8; i++)
                {
                    float a = Mathf.Lerp(14f, -114f, i / 7f) * Mathf.Deg2Rad;
                    var d = V(0, Mathf.Cos(a), Mathf.Sin(a));
                    var b = h.At(d, 0.96f) - o;
                    float L = (0.205f - Mathf.Abs(i - 1.8f) * 0.02f) * (i % 2 == 0 ? 1f : 0.86f);
                    var up = (d + V(0, 0.55f, -0.1f)).normalized;
                    var tip = b + up * L + V(0, 0, -0.04f - i * 0.006f);
                    var col = i % 2 == 0 ? pink : Mix(pink, H("ff9ac8"), 0.45f);
                    Curve(mb, b, b + d * L * 0.35f, b + up * L * 0.7f, tip, 0.05f, 0.012f, col, 7, 10, 0.006f);
                    if (i > 0 && i < 6) for (int s = -1; s <= 1; s += 2)
                    {
                        var q = b + up * L * 0.45f;
                        Curve(mb, q, q + V(s * 0.03f, 0.01f, 0), q + V(s * 0.05f, 0.03f, 0), q + V(s * 0.048f, 0.065f, -0.008f), 0.024f,
                            0.011f, col, 5, 8);
                    }
                }
                Dangle(c, "Mohawk", c.head, o, mb, V(0, 0.26f, -0.03f), 190f, 8f, 16f);
            }
            // diving mask parked on the forehead
            {
                var at = V(0, 0.338f, m.Z(0, 0.338f) + 0.012f);
                var q = E(-40, 0, 0);
                Soft(c.skull, at, q, V(0.112f, 0.044f, 0.034f), teal, 3.4f, 12, 24);
                Soft(c.skull, at + q * V(0, 0.002f, 0.014f), q, V(0.096f, 0.031f, 0.026f), H("bdf4ff"), 3.4f, 10, 22);
                for (int i = 0; i < 2; i++)
                {
                    c.skull.Push(at, q);
                    float x0 = -0.05f + i * 0.026f;
                    Decal(c.skull, (x, y) => 0.0405f,
                        (u, v) => new Vector2(x0 + (v - 0.5f) * 0.026f + (u - 0.5f) * 0.012f, 0.002f + (v - 0.5f) * 0.034f), 1, 1, 0f,
                        H("ffffff"), 0);
                    c.skull.Pop();
                }
                c.skull.Push(V(0, 0.302f, 0), E(-14, 0, 0), V(0.96f, 1.7f, 0.94f));
                c.skull.Torus(Vector3.zero, 0.186f, 0.0115f, 32, 7, H("34344c"));
                c.skull.Pop();
            }

            Arms(c, new ArmP { at = V(0.158f, 0.868f, 0), len = 0.42f, r0 = 0.045f, r1 = 0.034f, arm = skin, sleeve = suit,
                sleeveTo = 0.84f, sleeveUp = 0.006f, cuff = 0, handC = skin, hand = 1.2f, extra = (mb, right) =>
                {
                    mb.Torus(V(0, -0.355f, 0.003f), 0.045f, 0.011f, 18, 6, teal);
                    mb.Torus(V(0, -0.1f, 0.003f), 0.0515f, 0.009f, 18, 6, teal);
                } });
            Legs(c, 0.088f, 0.46f, 0.074f, 0.05f, suit, 0, suit, 0, (mb, right) =>
            {
                // flippers: a rubber boot and a long ribbed blade (she says it's called TANK FLIPPERS for a reason)
                mb.Torus(V(0, 0.115f, 0), 0.052f, 0.012f, 18, 6, Sh(teal, 0.8f));
                Soft(mb, V(0, 0.05f, 0.025f), V(0.062f, 0.055f, 0.1f), Sh(teal, 0.86f), 2.4f, 10, 20);
                mb.Push(V(0, 0.026f, 0.2f), E(4, 0, 0));
                BodyArt.Blob(mb, Vector3.zero, d =>
                {
                    var s = Squ(d, 3f);
                    return V(s.x * (0.082f + 0.05f * d.z), s.y * 0.017f, s.z * 0.19f + Mathf.Cos(d.x * 6f) * 0.014f * Mathf.Clamp01(d.z));
                }, 10, 26, (d, q) => teal);
                for (int s = -1; s <= 1; s++)
                    Curve(mb, V(s * 0.03f, 0.016f, -0.1f), V(s * 0.042f, 0.024f, 0f), V(s * 0.055f, 0.022f, 0.08f),
                        V(s * 0.068f, 0.012f, 0.16f), 0.014f, 0.006f, Sh(teal, 0.78f), 6, 7);
                mb.Pop();
            }, 13f);
        }

        // ================================================================== 2 Gus: a barrel in oilskins with a bubble pipe
        static void Gus(Ctx c)
        {
            Color32 skin = c.l.skin, coat = c.l.shirt, navy = c.l.pants, white = c.l.hair, dark = Sh(coat, 0.84f);
            var r = c.rig;
            r.height = 1.68f;
            r.hip = 0.34f;
            r.waddle = 9f;
            r.cadence = 1.1f;
            r.armOut = 24f;
            r.kick = 0.4f;
            r.armUp = 22f;
            var p = new Prof(2.2f, 0.24f, 0.29f, 0.265f, 0.26f, 0.32f, 0.292f, 0.275f, 0.262f, 0.48f, 0.288f, 0.3f, 0.255f, 0.62f, 0.28f,
                0.305f, 0.24f, 0.76f, 0.262f, 0.265f, 0.22f, 0.87f, 0.222f, 0.2f, 0.185f, 0.935f, 0.15f, 0.14f, 0.14f, 0.965f, 0.11f, 0.11f,
                0.11f);
            Body(c.torso, p, coat, new[] { new Band(0.24f, 0.285f, dark) }, 24, 32);
            // oilskin: storm flap with toggles, pockets, a navy roll-neck under the collar
            Decal(c.torso, p.Front, (u, v) => new Vector2(Mathf.Lerp(-0.035f, 0.045f, u), Mathf.Lerp(0.29f, 0.87f, v)), 3, 16, 0.012f,
                Sh(coat, 1.04f), 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.37f + i * 0.13f, z = p.Front(0, y) + 0.018f;
                Soft(c.torso, V(0.005f, y, z), E(0, 0, 90), V(0.013f, 0.036f, 0.013f), H("7a4a2a"), 2.2f, 7, 10);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Decal(c.torso, p.Front, Rect(s * 0.155f, 0.4f, 0.125f, 0.12f), 6, 5, 0.016f, Sh(coat, 0.9f), 0.03f);
                Decal(c.torso, p.Front, Rect(s * 0.155f, 0.46f, 0.145f, 0.045f), 6, 2, 0.028f, dark, 0.03f);
            }
            c.torso.Push(V(0, 0.925f, 0), Quaternion.identity, V(1f, 1f, 0.96f));
            c.torso.Torus(Vector3.zero, 0.152f, 0.036f, 28, 9, dark);
            c.torso.Torus(V(0, 0.03f, 0), 0.118f, 0.03f, 26, 8, navy);
            c.torso.Pop();

            Head(c, 0.94f);
            var h = new HeadP { c = V(0, 0.165f, 0.01f), w = 0.2f, up = 0.18f, down = 0.17f, d = 0.182f, n = 2.4f, bot = 0.02f,
                chin = 0.01f, cheek = 0.018f };
            var m = Skull(c.skull, h, skin,
                (d, q) => Mix(skin, H("f07a6a"),
                    0.35f * Mathf.Clamp01(1f - new Vector2(Mathf.Abs(d.x) - 0.6f, d.y + 0.18f).magnitude * 2.6f)));
            for (int s = -1; s <= 1; s += 2)
                Soft(c.skull, V(s * 0.208f, 0.16f, -0.01f), E(0, s * 24f, 0), V(0.024f, 0.05f, 0.036f), Mix(skin, H("f07a6a"), 0.25f), 2f);
            Soft(c.skull, V(0, 0.152f, m.Z(0, 0.152f) + 0.03f), V(0.05f, 0.044f, 0.046f), H("ea7a66"), 2f, 12, 18);
            // beard: a full bib with fat curls that swing, moustache on top
            var bh = new HeadP { c = h.c, w = h.w * 1.1f, up = h.up, down = h.down * 1.12f, d = h.d * 1.14f, n = h.n, bot = 0.06f,
                chin = 0.03f, cheek = 0.018f };
            var B = BodyArt.Blob(c.skull, bh.c, d => bh.Shape(V(d.x, -d.y, d.z)), 14, 34, (d, q) => white, ph =>
            {
                float q = Mathf.Cos(ph);
                return Mathf.Deg2Rad * (q > 0.05f ? Mathf.Lerp(96f, 64f, q * q) : Mathf.Lerp(40f, 96f, Mathf.InverseLerp(-0.5f, 0.05f, q)));
            }, true);
            var bm = new FaceMap(0.36f, h.c.x, h.c.y);
            bm.Add(B, bh.c);
            bm.Done();
            {
                var mb = new MB();
                for (int i = -2; i <= 2; i++)
                {
                    float L = 0.215f - Mathf.Abs(i) * 0.035f;
                    Curve(mb, V(i * 0.066f, 0.03f, -Mathf.Abs(i) * 0.024f), V(i * 0.08f, -0.05f, 0.045f - Mathf.Abs(i) * 0.02f),
                        V(i * 0.07f, -L * 0.8f, 0.05f), V(i * 0.045f, -L, 0.075f), 0.062f, 0.012f, (i & 1) == 0 ? white : Sh(white, 0.93f),
                        8, 12, 0.012f);
                }
                Dangle(c, "Beard", c.head, V(0, 0.03f, 0.135f), mb, V(0, -0.2f, 0.05f), 70f, 6f, 24f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float z0 = m.Z(0, 0.1f);
                Curve(c.skull, V(s * 0.012f, 0.108f, z0 + 0.034f), V(s * 0.06f, 0.115f, z0 + 0.045f), V(s * 0.12f, 0.085f, z0 + 0.0f),
                    V(s * 0.16f, 0.12f, z0 - 0.04f), 0.037f, 0.011f, H("efcf98"), 9, 12, 0.008f);
            }
            var f = new Face { skin = skin, brow = white, lip = H("c86a5a"), lid = Mix(skin, H("d87860"), 0.3f), iris = c.l.eye,
                ex = 0.074f, ey = 0.205f, rx = 0.044f, ry = 0.048f, rz = 0.036f, lidL = -48f, lidR = 14f, rollR = -6f, my = 0.045f,
                mw = 0.052f, mouth = 5, browR = 0.022f, browGap = 0.02f, browIn = -0.05f, browOut = 0.1f, eyeL = 1.12f, F = m.Z,
                Fm = (x, y) => Mathf.Max(m.Z(x, y), bm.Z(x, y)) };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // captain's hat, with passengers
            float hy = 0.33f;
            c.skull.Push(V(0, hy, -0.008f), E(-7, 0, 5));
            c.skull.Cylinder(V(0, -0.045f, 0), 0.077f, 0.2f, 0.204f, 32, navy, true);
            c.skull.Torus(V(0, 0.03f, 0), 0.203f, 0.009f, 32, 6, H("ffd75a"));
            BodyArt.Blob(c.skull, V(0, 0.062f, 0), d =>
            {
                var s = Squ(d, 2.5f);
                return V(s.x * 0.238f, s.y * (d.y > 0 ? 0.062f : 0.045f) + 0.035f * Mathf.Clamp01(d.z) * Mathf.Abs(d.z), s.z * 0.232f);
            }, 12, 32, (d, q) => H("fbfaf4"));
            c.skull.Push(V(0, -0.032f, 0.175f), E(12, 0, 0));
            BodyArt.Blob(c.skull, Vector3.zero, d => V(d.x * 0.15f, d.y * 0.014f, d.z * (d.z > 0 ? 0.088f : 0.05f)), 8, 26,
                (d, q) => H("22283c"));
            c.skull.Pop();
            Soft(c.skull, V(0, 0.028f, 0.212f), V(0.032f, 0.03f, 0.012f), H("ffd75a"), 2.4f, 8, 16);
            Soft(c.skull, V(0.004f, 0.028f, 0.222f), V(0.016f, 0.009f, 0.006f), navy, 2f, 6, 12);
            c.skull.Cone(V(-0.02f, 0.028f, 0.222f), 0.001f, 0.001f, 4, navy);
            foreach (var (x, y, z,
                s) in new[] { (-0.15f, 0.108f, 0.09f, 1f), (-0.105f, 0.118f, 0.13f, 0.75f), (-0.17f, 0.1f, 0.035f, 0.7f) })
            {
                c.skull.Push(V(x, y, z), E(18, 0, 22), Vector3.one * s);
                c.skull.Cylinder(V(0, -0.012f, 0), 0.044f, 0.034f, 0.018f, 10, H("d8d2c4"), false);
                c.skull.Torus(V(0, 0.032f, 0), 0.018f, 0.006f, 12, 6, H("f0ebe0"));
                c.skull.Disc(V(0, 0.03f, 0), 0.017f, 10, Vector3.up, H("4a4038"));
                c.skull.Pop();
            }
            c.skull.Pop();
            // bubble pipe
            {
                float z = bm.Z(0.06f, 0.05f);
                Curve(c.skull, V(0.05f, 0.06f, z - 0.01f), V(0.075f, 0.05f, z + 0.05f), V(0.09f, 0.03f, z + 0.09f),
                    V(0.1f, 0.055f, z + 0.105f), 0.011f, 0.013f, H("8a4a28"), 8, 9);
                c.skull.Push(V(0.1f, 0.06f, z + 0.105f));
                c.skull.Lathe(new[] { new Vector2(0.004f, -0.02f), new Vector2(0.024f, -0.012f), new Vector2(0.031f, 0.015f),
                    new Vector2(0.029f, 0.05f), new Vector2(0.022f, 0.05f), new Vector2(0.018f, 0.03f), new Vector2(0.001f, 0.03f) }, 16,
                    H("8a4a28"));
                c.skull.Torus(V(0, 0.048f, 0), 0.026f, 0.006f, 16, 6, H("ffd75a"));
                c.skull.Pop();
                var em = Node(c, "PipeBubbles", c.head, V(0.1f, 0.125f, z + 0.105f)).gameObject.AddComponent<HeroBubbles>();
                em.every = 0.55f;
                em.size = 0.032f;
                em.Init(c.root, 5, c.layer);
            }

            Arms(c, new ArmP { at = V(0.218f, 0.835f, 0), len = 0.42f, r0 = 0.07f, r1 = 0.056f, arm = coat, sleeve = coat, sleeveTo = 0.9f,
                sleeveUp = 0.012f, cuff = 1, handC = skin, hand = 1.42f });
            Legs(c, 0.125f, 0.34f, 0.098f, 0.085f, navy, 0, navy, 0, (mb, right) =>
            {
                Color32 boot = c.l.shoes, sole = H("f0e6d2");
                mb.Cylinder(V(0, 0.07f, 0), 0.13f, 0.094f, 0.102f, 20, boot, false);
                mb.Torus(V(0, 0.2f, 0), 0.1f, 0.015f, 22, 7, sole);
                Shoe(mb, 0.095f, 0.285f, 0.085f, boot, sole, 0.026f);
            }, 12f);
        }

        // ================================================================== 3 B.L.U.B.: a butler robot flown by a goldfish
        static Material bowlGlass, bowlWater;
        static void Blub(Ctx c)
        {
            Color32 metal = c.l.shirt, dark = c.l.pants, cyan = c.l.accent, navy = H("2c3650"), red = H("ee4a48");
            var r = c.rig;
            r.height = 1.62f;
            r.hip = 0.4f;
            r.waddle = 5f;
            r.cadence = 1.1f;
            r.armOut = 11f;
            r.armUp = 16f;
            r.bounce = 0.6f;
            var p = new Prof(2.9f, 0.33f, 0.12f, 0.1f, 0.1f, 0.38f, 0.19f, 0.155f, 0.15f, 0.48f, 0.218f, 0.18f, 0.172f, 0.66f, 0.226f,
                0.188f, 0.178f, 0.8f, 0.212f, 0.176f, 0.166f, 0.875f, 0.17f, 0.142f, 0.138f, 0.905f, 0.135f, 0.125f, 0.125f);
            Body(c.torso, p, metal, new[] { new Band(0.415f, 0.455f, dark, 0.014f), new Band(0.455f, 0.872f, navy) }, 22, 30);
            // tailcoat painted on: lapels, and two tails at the back
            for (int s = -1; s <= 1; s += 2)
            {
                var tb = new MB();
                tb.Push(Vector3.zero, E(8, 0, s * 4f));
                BodyArt.Blob(tb, V(0, -0.12f, 0), d =>
                {
                    var q = Squ(d, 3f);
                    return V(q.x * (0.07f + d.y * 0.022f), q.y * 0.15f, q.z * 0.016f);
                }, 10, 18, (d, q) => navy);
                tb.Pop();
                Dangle(c, "Tails" + s, c.body, V(s * 0.085f, 0.47f, -0.172f), tb, V(0, -0.25f, -0.02f), 80f, 6f, 40f);
            }
            Decal(c.torso, p.Front, (u, v) => new Vector2((u - 0.5f) * 2f * Mathf.Lerp(0.15f, 0.045f, v), Mathf.Lerp(0.455f, 0.862f, v)),
                12, 14, 0.005f, metal, 0.012f); // shirt front
            // the face is on the chest: a little screen
            var sc = V(0, 0.65f, p.Front(0, 0.65f) + 0.004f);
            Soft(c.torso, sc, V(0.112f, 0.088f, 0.03f), dark, 4.5f, 12, 26);
            Soft(c.torso, sc + V(0, 0, 0.012f), V(0.096f, 0.073f, 0.024f), H("10202e"), 4.5f, 12, 26);
            Soft(c.torso, V(-0.05f, 0.51f, p.Front(0, 0.51f) + 0.004f), V(0.018f, 0.018f, 0.012f), Mats.Glow(H("50f090")), 2.2f, 7, 12);
            Soft(c.torso, V(0f, 0.51f, p.Front(0, 0.51f) + 0.004f), V(0.018f, 0.018f, 0.012f), Mats.Glow(H("ffc84a")), 2.2f, 7, 12);
            Soft(c.torso, V(0.05f, 0.51f, p.Front(0, 0.51f) + 0.004f), V(0.018f, 0.018f, 0.012f), Mats.Glow(H("ff5a5a")), 2.2f, 7, 12);
            ScreenFaces(c, sc + V(0, 0, 0.037f), Mats.Glow(Mix(cyan, H("ffffff"), 0.35f)));
            // bow tie
            {
                float y = 0.815f, z = p.Front(0, y) + 0.022f;
                for (int s = -1; s <= 1; s += 2) BodyArt.Blob(c.torso, V(s * 0.048f, y, z), d =>
                {
                    var q = Squ(d, 2.6f);
                    return V(q.x * 0.046f, q.y * (0.026f + 0.016f * (d.x * s)), q.z * 0.018f);
                }, 10, 18, (d, q) => red);
                Soft(c.torso, V(0, y, z + 0.008f), V(0.017f, 0.02f, 0.019f), Sh(red, 0.82f), 2.4f, 8, 12);
            }
            c.torso.Cylinder(V(0, 0.89f, 0), 0.04f, 0.115f, 0.12f, 26, dark, false);

            // the bowl
            Head(c, 0.925f);
            const float R = 0.24f, BY = 0.245f;
            c.skull.Torus(V(0, 0.03f, 0), 0.145f, 0.034f, 32, 10, cyan);
            c.skull.Disc(V(0, 0.035f, 0), 0.145f, 26, Vector3.up, dark);
            c.skull.Torus(V(0, -0.004f, 0), 0.135f, 0.02f, 30, 8, Sh(metal, 0.8f));
            c.skull.Torus(V(0, BY + 0.215f, 0), 0.112f, 0.0125f, 30, 8, H("e6fbff"));
            BodyArt.Blob(c.skull, V(0, BY, 0), d =>
            {
                var q = d * (R * 0.955f);
                if (q.y > -0.142f)
                {
                    float k = 0.176f / Mathf.Max(0.176f, new Vector2(q.x, q.z).magnitude);
                    q.x *= k;
                    q.z *= k;
                    q.y = -0.142f
                        + (Mathf.Sin(q.x * 60f) + Mathf.Cos(q.z * 50f)) * 0.004f * Mathf.Clamp01(1f - new Vector2(q.x, q.z).magnitude * 6f);
                }
                return q;
            }, 22, 26, (d, q) => d.y < -0.6f ? H("f0b860") : H("ffd684"));
            foreach (var (x, z, s, col) in new[] { (-0.09f, -0.045f, 1f, "3fbf6a"), (-0.065f, -0.08f, 0.72f, "5fd884"),
                (0.1f, -0.06f, 0.85f, "3fbf6a") })
                for (int i = 0; i < 3; i++)
                    Curve(c.skull, V(x + i * 0.013f, 0.095f, z), V(x + (i - 1) * 0.03f, 0.15f, z), V(x + (i - 1) * 0.02f, 0.2f, z),
                        V(x + (i - 1) * 0.05f, 0.1f + (0.17f - i * 0.025f) * s, z + 0.012f), 0.0125f, 0.005f, H(col), 6, 7, 0.003f);
            foreach (var (x, z, s, col) in new[] { (0.05f, 0.075f, 0.024f, "ff8ab0"), (0.085f, 0.045f, 0.017f, "8ad0ff"),
                (-0.03f, 0.1f, 0.016f, "ffffff") })
                c.skull.Sphere(V(x, 0.108f, z), s, H(col), 7, 10);
            {
                var gb = new MB();
                gb.Sphere(V(0, BY, 0), R, new Color32(180, 230, 255, 255), 22, 30);
                var g = Mesh(c, "Bowl", gb, c.head);
                if (bowlGlass == null)
                {
                    bowlGlass = Mats.Glass();
                    bowlGlass.renderQueue = 3002;
                    bowlGlass.SetColor("_Tint", new Color(0.85f, 0.97f, 1f, 0.05f));
                    bowlGlass.SetColor("_EdgeColor", new Color(1, 1, 1, 0));
                }
                g.GetComponent<MeshRenderer>().sharedMaterial = bowlGlass;
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var wb = new MB();
                BodyArt.Blob(wb, V(0, BY, 0), d =>
                {
                    var q = d * (R * 0.962f);
                    if (q.y > 0.105f)
                    {
                        float k = 0.204f / Mathf.Max(0.204f, new Vector2(q.x, q.z).magnitude);
                        q = V(q.x * k, 0.105f, q.z * k);
                    }
                    return q;
                }, 24, 28, (d, q) => new Color32(255, 255, 255, 0));
                var w = Mesh(c, "BowlWater", wb, c.head);
                if (bowlWater == null)
                {
                    bowlWater = Mats.Water();
                    bowlWater.renderQueue = 3001;
                    bowlWater.SetFloat("_WaveAmp", 0f);
                    bowlWater.SetColor(Mats._ShallowColor, new Color(0.42f, 0.84f, 1f, 0.24f));
                    bowlWater.SetColor(Mats._DeepColor, new Color(0.25f, 0.68f, 0.9f, 0.34f));
                    bowlWater.SetColor("_FoamColor", new Color(0.92f, 1f, 1f, 0.5f));
                }
                w.GetComponent<MeshRenderer>().sharedMaterial = bowlWater;
                w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the pilot, in a bowler hat
            {
                var sp = FishDB.ByName("Goldfish") ?? FishDB.Get(0);
                var pn = Node(c, "Pilot", c.head, V(0, BY, 0));
                var pf = FishView.Create(sp, pn, 0.23f / Mathf.Max(0.05f, sp.length));
                Mats.SetLayerRecursive(pf.gameObject, c.layer);
                foreach (var col in pf.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(col); // it must not be nettable
                var hb = new MB();
                hb.Push(V(0, 0.054f, 0.058f), E(12, 0, 6));
                hb.Cylinder(V(0, 0, 0), 0.007f, 0.033f, 0.033f, 18, navy);
                hb.Sphere(V(0, 0.008f, 0), V(0.021f, 0.024f, 0.021f), navy, 9, 14);
                hb.Torus(V(0, 0.01f, 0), 0.0215f, 0.0035f, 16, 5, red);
                hb.Pop();
                Mesh(c, "Bowler", hb, pn);
                var bp = pn.gameObject.AddComponent<BowlPilot>();
                bp.rig = r;
                bp.home = V(0, BY - 0.005f, 0.015f);
                bp.room = 0.05f;
            }
            {
                // antenna on a spring
                var mb = new MB();
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 40; i++)
                {
                    float u = i / 40f, a = u * Mathf.PI * 2f * 5f;
                    pts.Add(V(Mathf.Cos(a) * 0.014f, u * 0.13f, Mathf.Sin(a) * 0.014f));
                    rr.Add(0.0055f);
                }
                mb.Tube(pts, rr, 6, Sh(metal, 0.72f));
                Noodle(mb, new[] { V(0, 0.12f, 0), V(0, 0.34f, 0) }, new[] { 0.008f, 0.007f }, Sh(metal, 0.72f), 8);
                mb.Sphere(V(0, 0.36f, 0), 0.028f, Mats.Glow(red), 9, 14);
                Dangle(c, "Antenna", c.head, V(0.165f, 0.035f, -0.075f), mb, V(0, 0.36f, 0), 150f, 3.2f, 38f);
                Soft(c.skull, V(0.165f, 0.03f, -0.075f), V(0.03f, 0.024f, 0.03f), dark, 2.6f, 8, 14);
            }

            Arms(c, new ArmP { at = V(0.232f, 0.79f, 0), len = 0.43f, r0 = 0.042f, r1 = 0.038f, arm = dark, sleeve = dark, sleeveTo = 0,
                handC = c.l.HandC, hand = 1.34f, extra = (mb, right) =>
                {
                    Soft(mb, V(0, 0, 0), V(0.066f, 0.064f, 0.066f), metal, 2.2f, 12, 18);
                    for (int i = 0; i < 6; i++) mb.Torus(V(0, -0.095f - i * 0.046f, 0.006f), 0.04f, 0.0125f, 18, 7, Sh(dark, 1.22f));
                    mb.Cylinder(V(0, -0.445f, 0), 0.07f, 0.055f, 0.05f, 20, metal);
                mb.Torus(V(0, -0.375f, 0), 0.049f, 0.008f, 18, 6, cyan);
                } });
            Legs(c, 0.105f, 0.4f, 0.052f, 0.046f, dark, 0, dark, 0, (mb, right) =>
            {
                for (int i = 0; i < 3; i++) mb.Torus(V(0, 0.27f - i * 0.05f, 0.006f), 0.05f, 0.014f, 18, 7, Sh(dark, 1.22f));
                Soft(mb, V(0, 0.022f, 0.035f), V(0.108f, 0.024f, 0.145f), Sh(dark, 0.72f), 3f, 7, 24);
                Upper(mb, V(0, 0.034f, 0.035f), 0.1f, 0.136f, 0.095f, metal, cyan, 50f);
                mb.Cylinder(V(0, 0.09f, 0), 0.055f, 0.07f, 0.055f, 18, Sh(metal, 0.82f));
            }, 9f);
        }

        /// <summary>B.L.U.B.'s chest screen: glowing pixel-smooth faces, one per expression.</summary>
        static void ScreenFaces(Ctx c, Vector3 at, Color32 glow)
        {
            c.rig.faces = new GameObject[BodyArt.ExprCount];
            for (int e = 0; e < BodyArt.ExprCount; e++)
            {
                var mb = new MB();
                void L(Func<float, Vector2> q, int n, float w)
                {
                    var p = new Vector3[n + 1];
                    var r = new float[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        var v = q(i / (float)n);
                        p[i] = V(v.x, v.y, 0);
                        r[i] = w;
                    }
                    mb.Push(Vector3.zero, Quaternion.identity, V(1, 1, 0.35f));
                    Noodle(mb, p, r, glow, 8);
                    mb.Pop();
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 0.044f, y = 0.02f;
                    switch (e)
                    {
                        case BodyArt.ExprShocked:
                            L(u => new Vector2(x + Mathf.Cos(u * 6.2832f) * 0.018f, y + Mathf.Sin(u * 6.2832f) * 0.022f), 18, 0.0045f);
                            break;
                        case BodyArt.ExprAngry:
                            L(u => new Vector2(x + s * (u * 0.044f - 0.022f), y - 0.01f + u * 0.024f), 3, 0.007f);
                            break;
                        case BodyArt.ExprLaugh:
                            L(u => new Vector2(x + (u * 2 - 1) * 0.022f, y - 0.008f + Mathf.Sin(u * Mathf.PI) * 0.022f), 10, 0.0065f);
                            break;
                        case BodyArt.ExprHurt:
                        case BodyArt.ExprSputter:
                            L(u => new Vector2(x + s * (Mathf.Abs(u * 2 - 1) * 0.034f - 0.016f), y + (u * 2 - 1) * 0.018f), 8, 0.006f);
                            break;
                        case BodyArt.ExprDizzy:
                            L(u => new Vector2(x + (u - 0.5f) * 0.036f, y + (u - 0.5f) * 0.036f), 2, 0.0055f);
                            L(u => new Vector2(x + (u - 0.5f) * 0.036f, y - (u - 0.5f) * 0.036f), 2, 0.0055f);
                            break;
                        default: mb.Sphere(V(x, y, 0), V(0.0145f, 0.022f, 0.004f), glow, 8, 16); break;
                    }
                }
                switch (e)
                {
                    case BodyArt.ExprShocked:
                        L(u => new Vector2(Mathf.Cos(u * 6.2832f) * 0.013f, -0.036f + Mathf.Sin(u * 6.2832f) * 0.013f), 16, 0.0045f);
                        break;
                    case BodyArt.ExprAngry:
                        L(u => new Vector2((u * 2 - 1) * 0.034f, -0.032f + Mathf.Abs(Mathf.Repeat(u * 4f, 2f) - 1f) * 0.012f - 0.006f), 16,
                            0.0048f);
                        break;
                    case BodyArt.ExprLaugh:
                        L(u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * 0.034f, -0.024f - (1 - x * x) * 0.028f);
                        }, 12, 0.005f);
                        L(u => new Vector2((u * 2 - 1) * 0.034f, -0.024f), 3, 0.005f);
                        break;
                    case BodyArt.ExprHurt:
                        L(u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * 0.034f, -0.03f - x * x * 0.013f + Mathf.Sin(u * 22f) * 0.0035f);
                        }, 22, 0.0052f);
                        break;
                    case BodyArt.ExprSputter: L(u => new Vector2((u * 2 - 1) * 0.012f, -0.034f), 2, 0.0075f); break;
                    case BodyArt.ExprDizzy:
                        L(u => new Vector2((u * 2 - 1) * 0.034f, -0.034f + Mathf.Sin(u * 12.57f) * 0.007f), 18, 0.0048f);
                        break;
                    default:
                        L(u =>
                        {
                            float x = u * 2 - 1;
                            return new Vector2(x * 0.032f, -0.036f + x * x * 0.014f);
                        }, 10, 0.0055f);
                        break;
                }
                var g = Mesh(c, "Screen" + e, mb, c.body);
                g.transform.localPosition = at;
                g.SetActive(e == 0);
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c.rig.faces[e] = g;
            }
        }

        // ================================================================== 4 Axel: an axolotl in a hoodie, limbs optional
        static void Axel(Ctx c)
        {
            Color32 skin = c.l.skin, hoodie = c.l.shirt, shorts = c.l.pants, gill = c.l.hair, dark = Sh(hoodie, 0.84f), cream = H("fff3ea");
            var r = c.rig;
            r.height = 1.42f;
            r.hip = 0.27f;
            r.waddle = 7f;
            r.cadence = 1.35f;
            r.armOut = 15f;
            r.armUp = 40f;
            r.bounce = 1.5f;
            var p = new Prof(2.2f, 0.19f, 0.12f, 0.1f, 0.11f, 0.27f, 0.195f, 0.17f, 0.17f, 0.39f, 0.212f, 0.192f, 0.18f, 0.54f, 0.196f,
                0.176f, 0.162f, 0.68f, 0.166f, 0.14f, 0.138f, 0.765f, 0.125f, 0.108f, 0.108f, 0.79f, 0.1f, 0.095f, 0.095f);
            Body(c.torso, p, hoodie,
                new[] { new Band(0.19f, 0.305f, shorts), new Band(0.305f, 0.345f, dark, 0.016f), new Band(0.345f, 0.42f, hoodie, 0.01f) });
            // pouch, zip-less front with a print, hood lying on the back, drawstrings
            Decal(c.torso, p.Front, (u, v) =>
            {
                float w = Mathf.Lerp(0.13f, 0.085f, v);
                return new Vector2((u - 0.5f) * 2f * w, Mathf.Lerp(0.365f, 0.475f, v));
            }, 12, 5, 0.022f, Sh(hoodie, 0.9f), 0.036f);
            Decal(c.torso, p.Front, Disc(0, 0.575f, 0.045f, 0.045f), 20, 2, 0.004f, cream); // paw print of a webbed foot
            Decal(c.torso, p.Front, Disc(0, 0.563f, 0.017f, 0.014f), 14, 2, 0.007f, gill);
            for (int i = -1; i <= 1; i++)
                Decal(c.torso, p.Front, Disc(i * 0.019f, 0.588f - Mathf.Abs(i) * 0.005f, 0.0075f, 0.0095f), 10, 1, 0.007f, gill);
            c.torso.Push(V(0, 0.775f, -0.008f), E(10, 0, 0), V(1f, 1.1f, 1.02f));
            c.torso.Torus(Vector3.zero, 0.12f, 0.042f, 30, 10, dark);
            c.torso.Pop();
            Soft(c.torso, V(0, 0.72f, -0.165f), E(-24, 0, 0), V(0.135f, 0.095f, 0.07f), hoodie, 2.3f, 12, 22);
            for (int s = -1; s <= 1; s += 2)
            {
                var mb = new MB();
                Curve(mb, Vector3.zero, V(0, -0.04f, 0.022f), V(s * 0.004f, -0.09f, 0.026f), V(s * 0.004f, -0.125f, 0.028f), 0.008f, 0.008f,
                    cream, 6, 7);
                Soft(mb, V(s * 0.004f, -0.135f, 0.028f), V(0.0125f, 0.016f, 0.0125f), cream, 2.2f, 7, 10);
                Dangle(c, "String" + s, c.body, V(s * 0.05f, 0.755f, 0.132f), mb, V(0, -0.13f, 0.02f), 60f, 4f, 50f);
            }

            Head(c, 0.785f);
            var h = new HeadP { c = V(0, 0.155f, 0.02f), w = 0.268f, up = 0.168f, down = 0.15f, d = 0.2f, n = 2.25f, bot = 0.02f,
                top = -0.08f, cheek = 0.02f, chin = 0.02f };
            var m = Skull(c.skull, h, skin, (d, q) => Mix(skin, cream, Mathf.Clamp01((-d.y - 0.25f) * 1.8f)));
            for (int s = -1; s <= 1; s += 2)
            {
                Decal(c.skull, m.Z, Disc(s * 0.172f, 0.118f, 0.036f, 0.021f), 16, 2, 0.002f, Mix(skin, H("ff6a8a"), 0.5f), 0);
                Decal(c.skull, m.Z, Disc(s * 0.022f, 0.165f, 0.007f, 0.0055f), 10, 1, 0.002f, Sh(skin, 0.5f), 0);
                foreach (var (x, y, q) in new[] { (0.05f, 0.285f, 0.011f), (0.092f, 0.268f, 0.0075f), (0.026f, 0.262f, 0.006f) })
                    Decal(c.skull, m.Z, Disc(s * x, y, q, q * 0.8f), 10, 1, 0.002f, Mix(skin, gill, 0.45f), 0);
                // gills: three feathery stalks a side, never still
                for (int i = 0; i < 3; i++)
                {
                    float el = new[] { 52f, 17f, -16f }[i], L = new[] { 0.21f, 0.235f, 0.18f }[i];
                    var mb = new MB();
                    mb.Push(Vector3.zero, E(0, s * 20f, 0) * E(0, 0, s * (el - 90f)));
                    int teeth = 13;
                    BodyArt.Blob(mb, V(0, L * 0.58f, -0.004f), d =>
                    {
                        float a = Mathf.Acos(Mathf.Clamp(d.y, -1, 1));
                        float k = 1f + 0.2f * Mathf.Cos(a * teeth);
                        return V(d.x * 0.056f * k, d.y * L * 0.5f, d.z * 0.017f);
                    }, 40, 14, (d, q) => Mix(H("ff86a8"), gill, Mathf.Clamp01(0.5f - d.y * 0.6f)));
                    Curve(mb, V(0, -0.03f, 0), V(0, L * 0.3f, 0.012f), V(s * -0.012f, L * 0.7f, 0.012f), V(s * -0.02f, L * 1.04f, 0.004f),
                        0.034f, 0.0125f, Mix(gill, skin, 0.2f), 8, 10);
                    mb.Pop();
                    Dangle(c, "Gill" + s + i, c.head, V(s * (0.228f - (i == 0 ? 0.03f : 0)), 0.135f + (1 - i) * 0.062f, -0.045f), mb,
                        E(0, s * 20f, 0) * (E(0, 0, s * (el - 90f)) * V(0, L, 0)), 85f, 5f, 38f, 6f, 2.1f, i * 0.9f + s);
                }
            }
            var f = new Face { skin = skin, brow = Mix(skin, gill, 0.6f), lip = Mix(Sh(skin, 0.85f), gill, 0.35f),
                lid = Mix(skin, H("ff8aa8"), 0.35f), iris = c.l.eye, ex = 0.158f, ey = 0.208f, rx = 0.052f, ry = 0.056f, rz = 0.044f,
                yaw = 30f, lidL = -62f, lidR = -58f, crossL = -9f, crossR = 7f, irisA = 44f, pupilA = 33f, my = 0.1f, mw = 0.13f, mouth = 3,
                browR = 0.0f, eyeR = 1.08f, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);

            // tail: two springy pieces and a fin
            {
                var a = new MB();
                Curve(a, V(0, 0, 0.05f), V(0, -0.03f, -0.05f), V(0, -0.06f, -0.1f), V(0, -0.065f, -0.16f), 0.085f, 0.055f, skin, 8, 14);
                var t1 = Dangle(c, "Tail", c.body, V(0, 0.27f, -0.13f), a, V(0, -0.065f, -0.16f), 85f, 6f, 38f, 5f, 2.2f);
                var b = new MB();
                Curve(b, Vector3.zero, V(0, 0.0f, -0.07f), V(0, 0.05f, -0.13f), V(0, 0.14f, -0.19f), 0.055f, 0.012f, skin, 9, 12);
                Fin(b, new[] { new Vector2(0.02f, 0.045f), new Vector2(-0.07f, 0.075f), new Vector2(-0.14f, 0.15f),
                    new Vector2(-0.215f, 0.225f), new Vector2(-0.245f, 0.13f), new Vector2(-0.18f, 0.02f), new Vector2(-0.08f, -0.05f),
                    new Vector2(0.01f, -0.045f) }, 0.014f, Mix(gill, skin, 0.3f), gill);
                var t2 = Node(c, "Tail2", t1, V(0, -0.065f, -0.16f));
                Mesh(c, "Tail2Mesh", b, t2);
                c.jig.Add(t2, V(0, 0.1f, -0.2f), 60f, 4.5f, 45f, 9f, 2.2f, 1.1f);
            }
            Arms(c, new ArmP { at = V(0.165f, 0.675f, 0), len = 0.34f, r0 = 0.055f, r1 = 0.048f, arm = skin, sleeve = hoodie,
                sleeveTo = 0.86f, sleeveUp = 0.016f, cuff = 1, handC = skin, hand = 1.16f, extra = (mb, right) =>
                {
                    if (right) return; // the arm that grew back still has its plaster
                    Soft(mb, V(-0.066f, -0.17f, 0.012f), E(0, 0, 2), V(0.007f, 0.03f, 0.018f), H("f2c79a"), 3f, 8, 12);
                Soft(mb, V(-0.07f, -0.17f, 0.012f), E(90, 0, 2), V(0.007f, 0.03f, 0.018f), H("f2c79a"), 3f, 8, 12);
                } });
            Legs(c, 0.1f, 0.27f, 0.078f, 0.054f, skin, 0.42f, shorts, 0.022f, (mb, right) =>
            {
                // webbed feet
                Soft(mb, V(0, 0.034f, 0.01f), V(0.058f, 0.036f, 0.07f), skin, 2.2f, 9, 16);
                BodyArt.Blob(mb, V(0, 0.016f, 0.075f), d =>
                {
                    float a = Mathf.Atan2(d.x, d.z);
                    float q = 1f + 0.2f * Mathf.Cos(a * 5f) * Mathf.Clamp01(d.z * 1.5f);
                    return V(d.x * 0.1f * q, d.y * 0.017f, d.z * 0.092f * q);
                }, 8, 40, (d, q) => Mix(skin, gill, 0.28f));
                for (int i = -1; i <= 1; i++)
                {
                    var d = V(Mathf.Sin(i * 0.72f), 0, Mathf.Cos(i * 0.72f));
                    Noodle(mb, new[] { V(0, 0.03f, 0.04f), V(0, 0.026f, 0.06f) + d * 0.06f, V(0, 0.022f, 0.068f) + d * 0.105f },
                        new[] { 0.026f, 0.02f, 0.017f }, skin, 9);
                }
            }, 14f);
        }

        // ================================================================== 5 Kevin: "a shark"
        static void Kevin(Ctx c)
        {
            Color32 suit = c.l.shirt, belly = H("f4f8fb"), deep = Sh(suit, 0.8f), skin = c.l.skin, gum = H("e8607c"), tooth = H("fffdf6");
            var r = c.rig;
            r.height = 1.72f;
            r.hip = 0.26f;
            r.waddle = 11f;
            r.cadence = 1.4f;
            r.armOut = 25f;
            r.kick = 0.55f;
            r.armUp = 30f;
            r.bounce = 2.4f;
            var p = new Prof(2.15f, 0.15f, 0.17f, 0.15f, 0.15f, 0.22f, 0.245f, 0.215f, 0.215f, 0.36f, 0.284f, 0.25f, 0.24f, 0.54f, 0.276f,
                0.242f, 0.232f, 0.74f, 0.24f, 0.206f, 0.2f, 0.9f, 0.212f, 0.178f, 0.18f, 0.97f, 0.195f, 0.16f, 0.17f, 1.03f, 0.175f, 0.11f,
                0.15f);
            Body(c.torso, p, suit, null, 26, 32);
            Decal(c.torso, p.Front, (u, v) =>
            {
                float y = Mathf.Lerp(0.2f, 0.985f, v),
                    w = 0.185f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(v * 0.8f + 0.12f, 0, 1) * Mathf.PI), 0.45f);
                return new Vector2((u - 0.5f) * 2f * w, y);
            }, 14, 22, 0.005f, belly, 0.014f);
            Soft(c.torso, V(0, 1.0f, -0.012f), V(0.188f, 0.075f, 0.168f), suit, 2.2f, 12, 26); // neck
            // the zipper nobody is supposed to notice
            Decal(c.torso, p.Front, (u, v) => new Vector2((u - 0.5f) * 0.05f, Mathf.Lerp(0.36f, 0.965f, v)), 3, 24, 0.007f, Sh(suit, 0.62f),
                0.012f);
            for (int i = 0; i < 24; i++)
            {
                float y = 0.375f + i * 0.0245f;
                Soft(c.torso, V((i & 1) == 0 ? -0.006f : 0.006f, y, p.Front(0, y) + 0.01f), V(0.0125f, 0.0105f, 0.006f), H("d5dde6"), 3f, 5,
                    8);
            }
            {
                var mb = new MB();
                mb.Push(V(0, -0.026f, 0.006f), E(90, 0, 0));
                mb.Torus(Vector3.zero, 0.021f, 0.0075f, 18, 7, H("ffd75a"));
                mb.Pop();
                Soft(mb, V(0, 0.004f, 0), V(0.014f, 0.016f, 0.009f), H("ffd75a"), 3f, 6, 10);
                Dangle(c, "ZipTab", c.body, V(0, 0.945f, p.Front(0, 0.945f) + 0.018f), mb, V(0, -0.045f, 0.004f), 60f, 3f, 60f);
            }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++)
            {
                float y = 0.93f - i * 0.045f;
                Curve(c.torso, V(s * p.W(y) * 0.985f, y + 0.02f, 0.045f), V(s * (p.W(y) + 0.004f), y + 0.01f, 0.06f),
                    V(s * (p.W(y) + 0.004f), y - 0.01f, 0.06f), V(s * p.W(y) * 0.985f, y - 0.022f, 0.045f), 0.008f, 0.008f, Sh(suit, 0.62f),
                    5, 7);
            }
            // back fin and tail: inflatable, so they wobble
            {
                var mb = new MB();
                Fin(mb, new[] { new Vector2(0.03f, 0.14f), new Vector2(-0.05f, 0.13f), new Vector2(-0.15f, 0.1f),
                    new Vector2(-0.235f, 0.035f), new Vector2(-0.17f, -0.01f), new Vector2(-0.12f, -0.07f), new Vector2(-0.08f, -0.13f),
                    new Vector2(0.03f, -0.15f) }, 0.036f, suit, deep);
                Dangle(c, "Dorsal", c.body, V(0, 0.72f, -0.18f), mb, V(0, 0.03f, -0.22f), 120f, 6f, 28f);
                var a = new MB();
                Curve(a, V(0, 0.02f, 0.06f), V(0, -0.02f, -0.06f), V(0, -0.07f, -0.12f), V(0, -0.055f, -0.21f), 0.135f, 0.05f, suit, 9, 16);
                var t1 = Dangle(c, "Tail", c.body, V(0, 0.33f, -0.17f), a, V(0, -0.055f, -0.21f), 80f, 5f, 34f, 4f, 1.9f);
                var b = new MB();
                Fin(b, new[] { new Vector2(0.05f, 0.035f), new Vector2(-0.04f, 0.07f), new Vector2(-0.12f, 0.19f),
                    new Vector2(-0.19f, 0.235f), new Vector2(-0.165f, 0.1f), new Vector2(-0.12f, 0.02f), new Vector2(-0.15f, -0.07f),
                    new Vector2(-0.17f, -0.14f), new Vector2(-0.09f, -0.105f), new Vector2(0.0f, -0.045f), new Vector2(0.05f, -0.035f) },
                    0.032f, suit, deep);
                var t2 = Node(c, "Tail2", t1, V(0, -0.055f, -0.2f));
                Mesh(c, "Tail2Mesh", b, t2);
                c.jig.Add(t2, V(0, 0.03f, -0.17f), 60f, 4f, 45f, 9f, 1.9f, 1.2f);
            }

            Head(c, 1.045f);
            // hood: a shark's head with the mouth cut open for the face
            var hood = new HeadP { c = V(0, 0.215f, -0.03f), w = 0.222f, up = 0.265f, down = 0.24f, d = 0.215f, n = 2.2f, bot = -0.08f,
                top = -0.06f, chin = 0.02f, cheek = 0 };
            BodyArt.Blob(c.skull, hood.c, d =>
            {
                var q = hood.Shape(d);
                float e = new Vector2(q.x / 0.142f, (q.y + 0.045f) / 0.15f).magnitude;
                if (d.z > 0 && e < 1f) q.z = Mathf.Min(q.z, 0.09f);
                return q;
            }, 34, 44, (d, q) =>
            {
                float e = new Vector2(q.x / 0.15f, (q.y + 0.045f) / 0.158f).magnitude;
                return d.z > 0 && e < 1.02f ? H("7a2438") : d.z > 0.1f && q.y < -0.13f ? belly : suit;
            });
            var h = new HeadP { c = V(0, 0.172f, 0.035f), w = 0.124f, up = 0.14f, down = 0.132f, d = 0.146f, n = 2.2f, bot = -0.2f,
                chin = 0.012f, cheek = 0.012f };
            var m = Skull(c.skull, h, skin);
            // gums and teeth round the opening
            {
                var pts = new List<Vector3>();
                var rr = new List<float>();
                int n = 40;
                Vector3 Rim(float a)
                {
                    float x = Mathf.Cos(a) * 0.145f, y = 0.17f + Mathf.Sin(a) * 0.152f;
                    float qx = x / hood.w, qy = (y - hood.c.y) / 0.25f;
                    return V(x, y,
                        hood.c.z + hood.d
                            * Mathf.Pow(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.Abs(qx), 2.2f) - Mathf.Pow(Mathf.Abs(qy), 2.2f)), 1f / 2.2f)
                            - 0.006f);
                }
                for (int i = 0; i <= n; i++) { pts.Add(Rim(i / (float)n * Mathf.PI * 2f)); rr.Add(0.024f); }
                c.skull.Tube(pts, rr, 9, gum, false);
                for (int i = 0; i < 16; i++)
                {
                    float a = (i + 0.5f) / 16f * Mathf.PI * 2f;
                    var at = Rim(a);
                    var inw = V(-Mathf.Cos(a), -Mathf.Sin(a), 0.25f).normalized;
                    if (Mathf.Abs(Mathf.Sin(a)) < 0.3f) continue; // none at the corners
                    c.skull.Push(at + inw * 0.006f + V(0, 0, 0.012f), Quaternion.FromToRotation(Vector3.up, inw));
                    c.skull.Cone(Vector3.zero, Mathf.Sin(a) > 0 ? 0.052f : 0.04f, 0.019f, 9, tooth);
                    c.skull.Pop();
                }
            }
            // snout with dim little shark eyes looking two different ways
            var sq = E(-10, 0, 0);
            c.skull.Push(V(0, 0.385f, 0.03f), sq);
            BodyArt.Blob(c.skull, Vector3.zero, d =>
            {
                var q = Squ(d, 2.15f);
                float zz = Mathf.Clamp01(d.z);
                return V(q.x * (0.198f - 0.1f * zz * zz), q.y * (d.y > 0 ? 0.105f - 0.03f * zz : 0.07f - 0.02f * zz),
                    q.z * (d.z > 0 ? 0.31f : 0.2f));
            }, 18, 34, (d, q) => d.y < -0.28f && d.z > 0 ? belly : suit);
            c.skull.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                var at = V(s * 0.15f, 0.45f, 0.09f);
                c.skull.Sphere(at, 0.044f, H("fdfaf4"), 11, 16);
                c.skull.Sphere(at + V(s > 0 ? 0.008f : -0.017f, s > 0 ? 0.017f : 0.003f, s > 0 ? 0.022f : 0.0205f), 0.0245f, H("15121c"), 9,
                    14);
                c.skull.Sphere(at + V(s > 0 ? 0.013f : -0.021f, s > 0 ? 0.034f : 0.021f, s > 0 ? 0.036f : 0.036f), 0.0068f,
                    Mats.Glow(H("ffffff")), 5, 8);
                Soft(c.skull, V(s * 0.062f, 0.455f, 0.232f), E(-10, s * 25f, s * 35f), V(0.0045f, 0.006f, 0.014f), Sh(suit, 0.5f), 2f, 6,
                    10);
            }
            Soft(c.skull, V(0, 0.13f, m.Z(0, 0.13f) + 0.012f), V(0.022f, 0.02f, 0.024f), Mix(skin, H("f08080"), 0.3f), 2f);
            // thick glasses
            {
                float gy = 0.182f, gz = m.Z(0.052f, gy) + 0.031f;
                Color32 fr = H("26222e");
                for (int s = -1; s <= 1; s += 2)
                {
                    c.skull.Push(V(s * 0.054f, gy, gz), E(90, 0, 0) * E(0, 0, s * -6f));
                    c.skull.Torus(Vector3.zero, 0.046f, 0.0085f, 24, 7, fr);
                    c.skull.Pop();
                    Noodle(c.skull, new[] { V(s * 0.099f, gy + 0.006f, gz - 0.006f), V(s * 0.125f, gy + 0.008f, gz - 0.07f) },
                        new[] { 0.0075f, 0.0075f }, fr, 7);
                }
                Noodle(c.skull, new[] { V(-0.012f, gy + 0.008f, gz + 0.002f), V(0, gy + 0.013f, gz + 0.005f),
                    V(0.012f, gy + 0.008f, gz + 0.002f) }, new[] { 0.0075f, 0.0075f, 0.0075f }, fr, 7);
                // taped
                Soft(c.skull, V(0.005f, gy + 0.011f, gz + 0.004f), E(0, 0, 8), V(0.014f, 0.013f, 0.0095f), H("fbf7ee"), 3.4f, 7, 12);
            }
            var f = new Face { skin = skin, brow = H("8a5030"), lip = Mix(Sh(skin, 0.82f), H("d86a6a"), 0.3f),
                lid = Mix(skin, H("e09080"), 0.25f), iris = c.l.eye, ex = 0.053f, ey = 0.183f, rx = 0.037f, ry = 0.04f, rz = 0.028f,
                sink = 0.3f, lidL = -66f, lidR = -62f, crossL = 9f, crossR = -7f, irisA = 32f, pupilA = 17f, my = 0.078f, mw = 0.046f,
                mouth = 6, browR = 0.009f, browGap = 0.017f, browIn = 0.35f, browOut = -0.3f, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            Curve(c.skull, V(0.01f, 0.298f, 0.15f), V(0.03f, 0.3f, 0.178f), V(0.05f, 0.285f, 0.182f), V(0.07f, 0.262f, 0.168f), 0.017f,
                0.005f, H("8a5030"), 6, 8);
            Curve(c.skull, V(-0.01f, 0.3f, 0.15f), V(-0.015f, 0.3f, 0.182f), V(-0.03f, 0.29f, 0.186f), V(-0.045f, 0.268f, 0.178f), 0.017f,
                0.005f, H("8a5030"), 6, 8);

            Arms(c, new ArmP { at = V(0.215f, 0.8f, 0), len = 0.4f, r0 = 0.066f, r1 = 0.052f, arm = suit, sleeve = suit, sleeveTo = 0.92f,
                sleeveUp = 0.008f, cuff = 1, handC = skin, hand = 1.24f, extra = (mb, right) =>
                {
                    // a fin sewn to each sleeve
                    mb.Push(V(right ? 0.055f : -0.055f, -0.19f, 0), E(0, right ? 90f : -90f, 0));
                Fin(mb, new[] { new Vector2(-0.02f, 0.08f), new Vector2(0.035f, 0.045f), new Vector2(0.1f, -0.03f),
                    new Vector2(0.115f, -0.12f), new Vector2(0.055f, -0.1f), new Vector2(-0.02f, -0.09f) }, 0.018f, suit, deep);
                mb.Pop();
                } });
            Legs(c, 0.118f, 0.26f, 0.112f, 0.09f, suit, 0, suit, 0, (mb, right) =>
            {
                Color32 red = c.l.shoes;
                mb.Torus(V(0, 0.105f, 0), 0.085f, 0.018f, 22, 8, deep);
                Shoe(mb, 0.082f, 0.27f, 0.072f, red, H("fdfaf2"), 0.026f, H("fdfaf2"));
                for (int i = 0; i < 3; i++)
                    Noodle(mb, new[] { V(-0.034f, 0.1f - i * 0.009f, 0.078f + i * 0.026f), V(0, 0.111f - i * 0.0095f, 0.08f + i * 0.026f),
                        V(0.034f, 0.1f - i * 0.009f, 0.078f + i * 0.026f) }, new[] { 0.0065f, 0.0065f, 0.0065f }, H("fdfaf2"), 6);
            }, 12f);
        }

        // ================================================================== 6 Major Bubbles: the diver ornament that climbed out
        static void Major(Ctx c)
        {
            Color32 suit = c.l.shirt, brass = c.l.accent, bd = Sh(brass, 0.72f), leather = H("8a5232"), skin = c.l.skin, tache = c.l.hair;
            var r = c.rig;
            r.height = 1.6f;
            r.hip = 0.36f;
            r.waddle = 7f;
            r.cadence = 0.95f;
            r.armOut = 19f;
            r.armUp = 38f;
            r.bounce = 0.7f;
            var p = new Prof(2.3f, 0.26f, 0.15f, 0.13f, 0.13f, 0.34f, 0.225f, 0.185f, 0.19f, 0.46f, 0.248f, 0.208f, 0.205f, 0.6f, 0.244f,
                0.204f, 0.2f, 0.74f, 0.242f, 0.19f, 0.188f, 0.83f, 0.224f, 0.17f, 0.17f, 0.89f, 0.178f, 0.15f, 0.15f, 0.92f, 0.15f, 0.14f,
                0.14f);
            Body(c.torso, p, suit, new[] { new Band(0.435f, 0.485f, leather, 0.014f), new Band(0.755f, 0.92f, brass, 0.022f) }, 24, 32);
            // corselet with rivets, weight belt with lead, seams
            c.torso.Push(V(0, 0.757f, 0), Quaternion.identity, V(1f, 1f, 0.8f));
            c.torso.Torus(Vector3.zero, 0.262f, 0.018f, 36, 8, bd);
            c.torso.Pop();
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-150f, 150f, i / 8f) * Mathf.Deg2Rad;
                c.torso.Sphere(V(Mathf.Sin(a) * 0.262f, 0.775f, Mathf.Cos(a) * 0.21f), 0.0165f, Mix(brass, H("ffffff"), 0.35f), 7, 10);
            }
            Soft(c.torso, V(0, 0.46f, p.Front(0, 0.46f) + 0.018f), V(0.042f, 0.036f, 0.014f), brass, 4f, 8, 16);
            Soft(c.torso, V(0, 0.46f, p.Front(0, 0.46f) + 0.028f), V(0.022f, 0.017f, 0.01f), leather, 4f, 7, 12);
            foreach (var x in new[] { -0.15f, 0.15f })
                Soft(c.torso, V(x, 0.45f, p.Front(x, 0.45f) + 0.018f), E(0, x * 260f, 0), V(0.04f, 0.052f, 0.026f), H("7c8290"), 3.6f, 9,
                    14);
            for (int s = -1; s <= 1; s += 2)
                Curve(c.torso, V(s * 0.06f, 0.5f, p.Front(s * 0.06f, 0.5f) + 0.003f),
                    V(s * 0.065f, 0.58f, p.Front(s * 0.065f, 0.58f) + 0.004f), V(s * 0.08f, 0.67f, p.Front(s * 0.08f, 0.67f) + 0.004f),
                    V(s * 0.1f, 0.74f, p.Front(s * 0.1f, 0.74f) + 0.003f), 0.0065f, 0.0065f, Sh(suit, 0.72f), 7, 6);
            {
                // still has the price tag on
                var mb = new MB();
                Noodle(mb, new[] { Vector3.zero, V(0.004f, -0.045f, 0.012f) }, new[] { 0.0045f, 0.0045f }, H("f4efe2"), 6);
                Soft(mb, V(0.006f, -0.092f, 0.014f), E(0, 0, 6), V(0.036f, 0.05f, 0.0075f), H("fff3b8"), 4f, 9, 16);
                Soft(mb, V(0.004f, -0.06f, 0.02f), V(0.0075f, 0.0075f, 0.004f), H("e85a4a"), 2f, 5, 8);
                for (int i = 0; i < 2; i++)
                    Soft(mb, V(0.007f, -0.09f - i * 0.018f, 0.021f), E(0, 0, 6), V(0.021f - i * 0.006f, 0.0045f, 0.003f), H("c0503c"), 3f,
                        5, 8);
                Dangle(c, "PriceTag", c.body, V(0.225f, 0.44f, 0.115f), mb, V(0.006f, -0.13f, 0.014f), 55f, 3.5f, 60f);
            }

            Head(c, 0.9f);
            const float R = 0.25f, CY = 0.255f;
            c.skull.Torus(V(0, 0.022f, 0), 0.17f, 0.032f, 32, 9, bd);
            c.skull.Torus(V(0, 0.06f, 0), 0.165f, 0.018f, 32, 8, brass);
            BodyArt.Blob(c.skull, V(0, CY, 0), d =>
            {
                var q = V(d.x * R, d.y * R * 1.04f, d.z * R);
                if (d.z > 0 && new Vector2(q.x, q.y).magnitude < 0.15f) q.z = Mathf.Min(q.z, 0.13f);
                return q;
            }, 34, 44, (d, q) => d.z > 0 && new Vector2(q.x, q.y).magnitude < 0.152f ? H("24353c") : brass);
            // seams and the front port with bolts
            {
                var sp = new List<Vector3>();
                var sr = new List<float>();
                for (int i = 0; i <= 30; i++)
                {
                    float a = Mathf.Lerp(38f, 322f, i / 30f) * Mathf.Deg2Rad;
                    sp.Add(V(0, CY + Mathf.Sin(a) * R * 1.05f, Mathf.Cos(a) * R * 1.01f));
                    sr.Add(0.0105f);
                }
                c.skull.Tube(sp, sr, 7, bd);
            }
            c.skull.Push(V(0, CY, 0.2f), E(90, 0, 0));
            c.skull.Torus(Vector3.zero, 0.156f, 0.031f, 40, 10, Mix(brass, H("fff0b0"), 0.22f));
            c.skull.Pop();
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) / 8f * Mathf.PI * 2f;
                c.skull.Sphere(V(Mathf.Cos(a) * 0.158f, CY + Mathf.Sin(a) * 0.158f, 0.228f), V(0.0165f, 0.0165f, 0.012f), bd, 7, 10);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                c.skull.Push(V(s * 0.226f, CY + 0.01f, -0.015f), E(0, 0, s * -90f));
                c.skull.Cylinder(V(0, -0.02f, 0), 0.036f, 0.092f, 0.086f, 26, bd);
                c.skull.Torus(V(0, 0.018f, 0), 0.077f, 0.016f, 28, 8, Mix(brass, H("fff0b0"), 0.22f));
                c.skull.Sphere(V(0, 0.006f, 0), V(0.068f, 0.024f, 0.068f), H("a8ece0"), 8, 20);
                for (int i = -1; i <= 1; i++)
                    Noodle(c.skull, new[] { V(i * 0.034f, 0.024f, -0.066f), V(i * 0.034f, 0.036f, 0), V(i * 0.034f, 0.024f, 0.066f) },
                        new[] { 0.0085f, 0.0085f, 0.0085f }, bd, 7);
                c.skull.Pop();
            }
            c.skull.Cylinder(V(0, CY + R * 0.98f, 0), 0.045f, 0.055f, 0.045f, 20, bd);
            c.skull.Torus(V(0, CY + R * 0.98f + 0.045f, 0), 0.043f, 0.011f, 22, 7, brass);
            c.skull.Disc(V(0, CY + R * 0.98f + 0.046f, 0), 0.042f, 16, Vector3.up, H("24353c"));
            // green fuzz and a stowaway snail
            foreach (var (az, el, s) in new[] { (-60f, 52f, 0.075f), (-85f, 40f, 0.055f), (-40f, 66f, 0.05f), (120f, 58f, 0.07f),
                (150f, 35f, 0.05f) })
            {
                var d = E(-el, az, 0) * Vector3.forward;
                Soft(c.skull, V(0, CY, 0) + V(d.x * R, d.y * R * 1.04f, d.z * R) * 0.985f, Quaternion.FromToRotation(Vector3.up, d),
                    V(s, 0.022f, s * 0.85f), Mix(H("5fae4a"), H("8fd05a"), (az + 90f) / 240f), 2.2f, 7, 14);
            }
            {
                var d = (E(-58f, 48f, 0) * Vector3.forward).normalized;
                c.skull.Push(V(0, CY, 0) + V(d.x * R, d.y * R * 1.04f, d.z * R), Quaternion.FromToRotation(Vector3.up, d) * E(0, -50f, 0));
                Color32 sn = H("ffd9a0"), sh = H("c8603c");
                Soft(c.skull, V(0, 0.012f, 0.012f), V(0.02f, 0.014f, 0.052f), sn, 2f, 8, 14);
                Noodle(c.skull, new[] { V(0, 0.015f, 0.052f), V(0, 0.04f, 0.066f) }, new[] { 0.014f, 0.0135f }, sn, 9);
                for (int s = -1; s <= 1; s += 2)
                {
                    Noodle(c.skull, new[] { V(s * 0.006f, 0.045f, 0.068f), V(s * 0.012f, 0.066f, 0.074f) }, new[] { 0.004f, 0.004f }, sn,
                        6);
                    c.skull.Sphere(V(s * 0.012f, 0.07f, 0.075f), 0.0085f, H("221c28"), 6, 8);
                }
                c.skull.Push(V(0, 0.046f, -0.006f), E(0, 0, 90));
                c.skull.Torus(Vector3.zero, 0.02f, 0.018f, 20, 9, sh);
                c.skull.Sphere(Vector3.zero, V(0.02f, 0.024f, 0.02f), Mix(sh, sn, 0.45f), 8, 12);
                c.skull.Pop();
                c.skull.Pop();
            }
            {
                // the air hose, chewed off long ago
                var mb = new MB();
                Vector3 a = Vector3.zero, b1 = V(0, 0.09f, -0.07f), b2 = V(0.02f, 0.1f, -0.2f), e = V(0.05f, -0.12f, -0.21f);
                Color32 hose = H("d8604a");
                Curve(mb, a, b1, b2, e, 0.021f, 0.021f, hose, 14, 12);
                for (int i = 1; i < 12; i++)
                {
                    float t = i / 12f;
                    var q = Bez(a, b1, b2, e, t);
                    var dd = (Bez(a, b1, b2, e, t + 0.02f) - q).normalized;
                    mb.Push(q, Quaternion.FromToRotation(Vector3.up, dd));
                    mb.Torus(Vector3.zero, 0.0215f, 0.0075f, 16, 6, Sh(hose, 0.8f));
                    mb.Pop();
                }
                mb.Sphere(e + V(0, -0.012f, 0), V(0.014f, 0.012f, 0.014f), H("24353c"), 6, 10);
                Dangle(c, "AirHose", c.head, V(0, CY + 0.17f, -0.185f), mb, V(0.04f, 0f, -0.21f), 70f, 4.5f, 40f);
                c.skull.Push(V(0, CY + 0.165f, -0.178f), E(-45, 0, 0));
                c.skull.Cylinder(V(0, -0.02f, 0), 0.05f, 0.042f, 0.036f, 18, bd);
                c.skull.Pop();
            }
            // the face behind the port, and the moustache that doesn't fit
            var h = new HeadP { c = V(0, CY - 0.008f, 0.085f), w = 0.128f, up = 0.135f, down = 0.13f, d = 0.115f, n = 2.2f, bot = 0.02f,
                cheek = 0.014f, chin = 0.01f };
            var m = Skull(c.skull, h, skin,
                (d, q) => Mix(skin, H("f08a78"),
                    0.4f * Mathf.Clamp01(1f - new Vector2(Mathf.Abs(d.x) - 0.6f, d.y + 0.15f).magnitude * 2.4f)));
            Soft(c.skull, V(0, CY - 0.006f, m.Z(0, CY - 0.006f) + 0.016f), V(0.036f, 0.031f, 0.034f), H("ee8a74"), 2f, 10, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                float z = m.Z(0, CY - 0.045f);
                Curve(c.skull, V(s * 0.006f, CY - 0.04f, z + 0.02f), V(s * 0.09f, CY - 0.045f, z + 0.06f),
                    V(s * 0.15f, CY - 0.1f, z + 0.075f), V(s * 0.205f, CY - 0.035f, z + 0.06f), 0.034f, 0.02f, tache, 11, 12, 0.006f);
                Curve(c.skull, V(s * 0.205f, CY - 0.035f, z + 0.06f), V(s * 0.225f, CY - 0.008f, z + 0.054f),
                    V(s * 0.215f, CY + 0.022f, z + 0.052f), V(s * 0.188f, CY + 0.012f, z + 0.056f), 0.02f, 0.007f, tache, 7, 10);
            }
            var f = new Face { skin = skin, brow = tache, lip = H("c05a50"), lid = Mix(skin, H("e08070"), 0.3f), iris = c.l.eye, ex = 0.05f,
                ey = CY + 0.045f, rx = 0.041f, ry = 0.045f, rz = 0.032f, lidL = -56f, lidR = -30f, crossL = 3f, crossR = -3f,
                my = CY - 0.082f, mw = 0.038f, mouth = 5, browR = 0.015f, browGap = 0.004f, browIn = -0.12f, browOut = 0.12f, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            {
                var em = Node(c, "HelmetBubbles", c.head, V(0, CY + R + 0.07f, 0)).gameObject.AddComponent<HeroBubbles>();
                em.every = 0.42f;
                em.size = 0.036f;
                em.rise = 0.42f;
                em.Init(c.root, 7, c.layer);
            }

            Arms(c, new ArmP { at = V(0.232f, 0.795f, 0), len = 0.4f, r0 = 0.074f, r1 = 0.058f, arm = suit, sleeve = suit, sleeveTo = 0,
                cuff = 2, handC = c.l.HandC, hand = 1.38f, extra = (mb, right) =>
                {
                    for (int i = 0; i < 3; i++)
                    mb.Torus(V(0, -0.1f - i * 0.075f, 0.006f), 0.0665f - i * 0.004f, 0.017f, 20, 8, i == 1 ? Sh(suit, 1.06f) : suit);
                    Soft(mb, V(right ? 0.05f : -0.05f, -0.17f, 0.03f), E(0, right ? 60f : -60f, 0), V(0.03f, 0.036f, 0.014f),
                        Sh(suit, 0.8f),
                    4f, 8, 12); // patch
                } });
            Legs(c, 0.118f, 0.36f, 0.104f, 0.09f, suit, 0, suit, 0, (mb, right) =>
            {
                for (int i = 0; i < 2; i++) mb.Torus(V(0, 0.265f - i * 0.07f, 0.006f), 0.09f, 0.022f, 22, 8, suit);
                Color32 lead = c.l.shoes;
                mb.Cylinder(V(0, 0.06f, 0), 0.085f, 0.092f, 0.086f, 20, leather, false);
                mb.Torus(V(0, 0.145f, 0), 0.088f, 0.013f, 22, 7, bd);
                Shoe(mb, 0.1f, 0.3f, 0.082f, leather, lead, 0.036f, brass);
                mb.Push(V(0, 0.085f, 0.06f), E(0, 0, 0));
                Soft(mb, V(0, 0.02f, 0), V(0.088f, 0.018f, 0.017f), Sh(leather, 0.7f), 3f, 7, 14);
                Soft(mb, V(right ? 0.045f : -0.045f, 0.038f, 0.004f), V(0.017f, 0.012f, 0.02f), brass, 3.4f, 7, 10);
                mb.Pop();
            }, 11f);
        }

        // ================================================================== 7 Olga: an octopus who has cleaned for thirty years
        static void Olga(Ctx c)
        {
            Color32 skin = c.l.skin, pale = Mix(skin, H("ffe0c8"), 0.6f), dress = c.l.shirt, apron = H("fbf6ea"), scarf = c.l.hair,
                dot = H("fffaf0"), glove = c.l.HandC, spot = Sh(skin, 0.78f);
            var r = c.rig;
            r.height = 1.6f;
            r.hip = 0.3f;
            r.waddle = 8f;
            r.cadence = 1.2f;
            r.armOut = 17f;
            r.kick = 0.5f;
            r.armUp = 26f;
            var p = new Prof(2.15f, 0.13f, 0.305f, 0.275f, 0.27f, 0.2f, 0.292f, 0.262f, 0.255f, 0.34f, 0.254f, 0.228f, 0.216f, 0.5f, 0.21f,
                0.19f, 0.172f, 0.62f, 0.206f, 0.194f, 0.164f, 0.74f, 0.194f, 0.172f, 0.15f, 0.82f, 0.156f, 0.13f, 0.126f, 0.87f, 0.1f, 0.1f,
                0.1f);
            Body(c.torso, p, dress, new[] { new Band(0.13f, 0.165f, Sh(dress, 0.8f), 0.01f), new Band(0.505f, 0.55f, apron, 0.014f) }, 26,
                34);
            // apron: bib, skirt with a frill, pocket with a cloth in it, a big bow at the back
            Decal(c.torso, p.Front, (u, v) =>
            {
                float y = Mathf.Lerp(0.2f + Mathf.Abs(Mathf.Sin(u * Mathf.PI * 7f)) * -0.012f * (1 - v), 0.52f, v);
                return new Vector2((u - 0.5f) * 2f * Mathf.Lerp(0.19f, 0.15f, v), y);
            }, 28, 8, 0.01f, apron, 0.018f);
            Decal(c.torso, p.Front, Rect(0, 0.66f, 0.21f, 0.23f, 0.82f), 10, 7, 0.01f, apron, 0.018f);
            for (int s = -1; s <= 1; s += 2) Strap(c.torso, p, s * 0.082f, 0.755f, 0.56f, 0.015f, apron);
            Decal(c.torso, p.Front, Rect(0.075f, 0.375f, 0.11f, 0.095f), 6, 4, 0.03f, Sh(apron, 0.9f), 0.03f);
            Soft(c.torso, V(0.075f, 0.43f, p.Front(0.075f, 0.43f) + 0.02f), E(0, 12, 10), V(0.036f, 0.03f, 0.013f), H("6ac8f0"), 2.6f, 8,
                12);
            {
                float bz = -p.Back(0, 0.53f) - 0.02f;
                for (int s = -1; s <= 1; s += 2)
                    Soft(c.torso, V(s * 0.062f, 0.545f, bz), E(0, 0, s * 18f), V(0.062f, 0.038f, 0.024f), apron, 2.3f, 9, 16);
                Soft(c.torso, V(0, 0.535f, bz - 0.012f), V(0.022f, 0.024f, 0.02f), Sh(apron, 0.9f), 2.3f, 8, 12);
                var mb = new MB();
                for (int s = -1; s <= 1; s += 2)
                    Soft(mb, V(s * 0.032f, -0.085f, -0.02f), E(10, 0, s * 12f), V(0.024f, 0.085f, 0.009f), apron, 3f, 8, 12);
                Dangle(c, "BowTails", c.body, V(0, 0.525f, bz - 0.006f), mb, V(0, -0.17f, -0.03f), 65f, 5f, 40f);
            }

            Head(c, 0.85f);
            var h = new HeadP { c = V(0, 0.175f, 0.015f), w = 0.204f, up = 0.37f, down = 0.165f, d = 0.19f, n = 2.15f, top = 0.12f,
                bot = -0.02f, cheek = 0.022f, chin = 0.012f, lean = -0.17f };
            var m = Skull(c.skull, h, skin, (d, q) => Mix(skin, pale, Mathf.Clamp01((-d.y - 0.2f) * 1.3f)));
            foreach (var (x, y, z, s) in new[] { (0.35f, 0.92f, 0.35f, 0.042f), (-0.45f, 0.85f, 0.2f, 0.034f), (0.05f, 1f, -0.1f, 0.03f),
                (0.6f, 0.8f, -0.4f, 0.044f), (-0.5f, 0.75f, -0.6f, 0.046f), (0.05f, 0.7f, -0.9f, 0.04f) })
            {
                var d = V(x, y, z).normalized;
                Soft(c.skull, h.At(d, 0.985f), Quaternion.FromToRotation(Vector3.up, V(d.x, d.y * 0.6f, d.z)), V(s, 0.012f, s * 0.85f),
                    spot, 2f, 6, 14);
            }
            for (int s = -1; s <= 1; s += 2)
                Decal(c.skull, m.Z, Disc(s * 0.128f, 0.108f, 0.034f, 0.023f), 16, 2, 0.002f, Mix(skin, H("ff4a6a"), 0.45f), 0);
            Soft(c.skull, V(0.072f, 0.062f, m.Z(0.072f, 0.062f)), V(0.008f, 0.008f, 0.006f), H("4a2030"), 2f, 6, 9); // beauty spot
            var f = new Face { skin = skin, brow = Sh(skin, 0.5f), lip = H("c22a50"), lid = H("59b8d8"), iris = c.l.eye, ex = 0.082f,
                ey = 0.192f, rx = 0.06f, ry = 0.064f, lidL = -3f, lidR = -9f, rollL = 6f, rollR = -6f, irisA = 40f, pupilA = 20f,
                slit = 1.5f, my = 0.062f, mw = 0.046f, mouth = 4, browR = 0.0125f, browGap = 0.01f, browIn = -0.12f, browOut = 0.1f,
                lashes = true, F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // polka-dot headscarf round the mantle, knotted in front
            Func<float, float> t0 = ph => 41f + 5f * Mathf.Cos(ph), t1 = ph =>
            {
                float q = Mathf.Cos(ph);
                return q > 0 ? Mathf.Lerp(94f, 63f, Mathf.Pow(q, 0.8f)) : Mathf.Lerp(94f, 106f, -q);
            };
            Shell(c.skull, h, 1.055f, t0, t1, scarf, 12, 40);
            for (int i = 0; i < 26; i++)
            {
                float ph = i * 0.2417f * 2f, a = Mathf.Lerp(t0(ph), t1(ph), (i % 3) * 0.3f + 0.2f) * Mathf.Deg2Rad;
                var d = V(Mathf.Sin(a) * Mathf.Sin(ph), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(ph));
                Vector3 q = h.At(d, 1.058f),
                    qa = h.At(V(Mathf.Sin(a + 0.03f) * Mathf.Sin(ph), Mathf.Cos(a + 0.03f), Mathf.Sin(a + 0.03f) * Mathf.Cos(ph)), 1.058f),
                    qb = h.At(V(Mathf.Sin(a) * Mathf.Sin(ph + 0.04f), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(ph + 0.04f)), 1.058f);
                var n = Vector3.Cross(qa - q, qb - q).normalized;
                if (Vector3.Dot(n, d) < 0) n = -n;
                Soft(c.skull, q, Quaternion.FromToRotation(Vector3.up, n), V(0.0155f, 0.0035f, 0.0155f), dot, 2f, 5, 12);
            }
            {
                var kt = h.At(V(0, Mathf.Cos(52f * Mathf.Deg2Rad), Mathf.Sin(52f * Mathf.Deg2Rad)), 1.07f);
                Soft(c.skull, kt + V(0, 0, 0.012f), V(0.034f, 0.03f, 0.028f), Sh(scarf, 0.86f), 2.3f, 9, 14);
                for (int s = -1; s <= 1; s += 2)
                {
                    var mb = new MB();
                    mb.Push(Vector3.zero, E(-14, s * 8f, s * -38f));
                    BodyArt.Blob(mb, V(0, 0.075f, 0), d => V(d.x * (0.03f + 0.014f * d.y), d.y * 0.085f, d.z * 0.0165f), 12, 16,
                        (d, q) => scarf);
                    for (int i = 0; i < 2; i++)
                        Soft(mb, V(0.008f * (i == 0 ? 1 : -1), 0.06f + i * 0.045f, 0.0155f), E(90, 0, 0), V(0.0095f, 0.003f, 0.0095f), dot,
                            2f, 5, 10);
                    mb.Pop();
                    Dangle(c, "Knot" + s, c.head, kt + V(s * 0.014f, 0.008f, 0.012f), mb, E(-14, s * 8f, s * -38f) * V(0, 0.15f, 0), 130f,
                        6f, 30f);
                }
            }

            // front arms do the work, four back arms hold the kit
            Arms(c, new ArmP { at = V(0.182f, 0.765f, 0.01f), len = 0.42f, r0 = 0.054f, r1 = 0.043f, arm = skin, sleeve = dress,
                sleeveTo = 0.24f, sleeveUp = 0.028f, cuff = 2, handC = glove, hand = 1.32f });
            Tentacle(c, "Sponge", V(-0.13f, 0.7f, -0.13f), V(-0.34f, 0.72f, -0.24f), V(-0.46f, 0.92f, -0.2f), V(-0.42f, 1.16f, -0.12f),
                0.047f, 0.022f, skin, pale, 0f, mb =>
                {
                    Soft(mb, V(0, 0.045f, 0.01f), E(0, 0, 14), V(0.062f, 0.028f, 0.042f), H("ffe04a"), 4f, 9, 18);
                    Soft(mb, V(-0.006f, 0.074f, 0.01f), E(0, 0, 14), V(0.063f, 0.012f, 0.043f), H("4ac06a"), 4f, 7, 18);
                });
            Tentacle(c, "Spray", V(0.13f, 0.7f, -0.13f), V(0.33f, 0.7f, -0.25f), V(0.47f, 0.86f, -0.24f), V(0.45f, 1.1f, -0.14f), 0.047f,
                0.022f, skin, pale, 1.6f, mb =>
                {
                    mb.Push(V(0, 0.02f, 0.012f), E(6, 0, -8));
                Soft(mb, V(0, 0.02f, 0), V(0.036f, 0.062f, 0.03f), H("4ab8f0"), 3.4f, 11, 18);
                Soft(mb, V(0, 0.012f, 0.028f), V(0.022f, 0.026f, 0.006f), H("ffffff"), 3f, 7, 12);
                mb.Cylinder(V(0, 0.078f, 0), 0.028f, 0.016f, 0.014f, 12, H("fbfbf6"));
                Soft(mb, V(0, 0.115f, 0.012f), V(0.016f, 0.014f, 0.036f), H("ff5a5a"), 3.4f, 8, 12);
                Noodle(mb, new[] { V(0, 0.1f, 0.022f), V(0, 0.078f, 0.032f) }, new[] { 0.006f, 0.006f }, H("ff5a5a"), 6);
                mb.Pop();
                });
            Tentacle(c, "Brush", V(-0.12f, 0.56f, -0.13f), V(-0.3f, 0.42f, -0.26f), V(-0.45f, 0.42f, -0.28f), V(-0.5f, 0.62f, -0.2f),
                0.045f, 0.021f, skin, pale, 2.9f, mb =>
                {
                    mb.Push(V(0, 0.028f, 0), E(0, 25, -22));
                    Soft(mb, V(0, 0.02f, 0), V(0.034f, 0.018f, 0.075f), H("c88a4a"), 3f, 8, 18);
                    for (int i = 0; i < 8; i++)
                    Soft(mb, V(((i & 1) - 0.5f) * 0.03f, 0.05f, -0.054f + (i / 2) * 0.036f), V(0.013f, 0.022f, 0.015f), H("fff3d0"), 2.6f,
                        6, 10);
                    mb.Pop();
                });
            Tentacle(c, "Duster", V(0.12f, 0.56f, -0.13f), V(0.29f, 0.4f, -0.27f), V(0.46f, 0.36f, -0.3f), V(0.53f, 0.55f, -0.22f), 0.045f,
                0.021f, skin, pale, 4.3f, mb =>
                {
                    Noodle(mb, new[] { V(0.0f, -0.02f, 0), V(0.02f, 0.09f, 0) }, new[] { 0.0095f, 0.0095f }, H("8a5a34"), 8);
                    for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f, y = 1f - i / 5.5f, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                    Soft(mb, V(0.032f, 0.15f, 0) + V(Mathf.Cos(a) * q * 0.036f, y * 0.055f, Mathf.Sin(a) * q * 0.036f),
                        V(0.03f, 0.036f, 0.03f), (i & 1) == 0 ? H("ff8ac0") : H("ffb0d6"), 2f, 7, 10);
                }
                });
            Legs(c, 0.125f, 0.3f, 0.075f, 0.052f, skin, 0, skin, 0, (mb, right) =>
            {
                // fluffy slippers
                Color32 fl = c.l.shoes;
                Soft(mb, V(0, 0.016f, 0.05f), V(0.082f, 0.018f, 0.14f), Sh(fl, 0.72f), 3f, 7, 22);
                Soft(mb, V(0, 0.05f, 0.07f), V(0.08f, 0.054f, 0.115f), fl, 2.3f, 10, 20);
                mb.Torus(V(0, 0.058f, 0.0f), 0.058f, 0.025f, 22, 8, Mix(fl, H("ffffff"), 0.35f));
                mb.Sphere(V(0, 0.108f, 0.1f), 0.034f, H("fffaf4"), 9, 13);
            }, 14f);
        }

        /// <summary>A back arm: three springy links along a curve, suckers on the inside, something useful at the end.</summary>
        static void Tentacle(Ctx c, string name, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float r0, float r1, Color32 skin, Color32 pale,
            float phase, Action<MB> item)
        {
            const int links = 3;
            Transform par = c.body;
            Vector3 at = a;
            for (int k = 0; k < links; k++)
            {
                float t0 = k / (float)links, t1 = (k + 1f) / links;
                var o = Bez(a, b, d, e, t0);
                var end = Bez(a, b, d, e, t1);
                var mb = new MB();
                var p = new Vector3[7];
                var r = new float[7];
                var q = new Vector3[7];
                var qr = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float t = Mathf.Lerp(t0, t1, i / 6f);
                    var w = Bez(a, b, d, e, t);
                    p[i] = w - o;
                    r[i] = Mathf.Lerp(r0, r1, t);
                    var inner = Vector3.ProjectOnPlane(new Vector3(-Mathf.Sign(a.x), 0.35f, 0.5f),
                        (Bez(a, b, d, e, Mathf.Min(1, t + 0.02f)) - Bez(a, b, d, e, Mathf.Max(0, t - 0.02f))).normalized).normalized;
                    q[i] = p[i] + inner * r[i] * 0.42f;
                    qr[i] = r[i] * 0.72f;
                    if (i % 2 == 1) mb.Sphere(p[i] + inner * r[i] * 1.06f, r[i] * 0.32f, Mix(pale, H("ffffff"), 0.35f), 6, 10);
                }
                Noodle(mb, p, r, skin, 12);
                Noodle(mb, q, qr, pale, 10);
                if (k == links - 1)
                {
                    mb.Push(p[6]);
                    item(mb);
                    mb.Pop();
                }
                var t2 = Node(c, name + k, par, k == 0 ? a : o - at);
                Mesh(c, name + k + "Mesh", mb, t2);
                c.jig.Add(t2, end - o, 75f - k * 12f, 6f - k, 26f, 3.5f + k * 3.5f, 1.35f, phase - k * 0.8f);
                par = t2;
                at = o;
            }
        }
    }
}

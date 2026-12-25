using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Meshes for tools as they appear in the world while in use (touching glass, dipped into a tank)
    /// and for the water trailer. Pure MB code so it can be previewed outside Unity.
    /// Contact tools: origin = the contact point, local +z points INTO the surface, +y runs up the handle.</summary>
    public static class GearArt
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        // ------------------------------------------------------------------ water trailer
        // Van-local layout: the trailer bed sits behind the van (-z); fresh tank in front, salt tank behind.
        // The hose reels hang on the +x side, which faces the house / shop at every location.
        public const float TrailerZ = -4.55f, TankFreshZ = -3.8f, TankSaltZ = -5.3f, ReelX = 1.18f, ReelY = 1.0f;
        public static float TankZ(int idx) => idx == 1 ? TankSaltZ : TankFreshZ;
        public static readonly Color[] HoseColors = { Mats.Hex("38c070"), Mats.Hex("2f74e0") };
        /// <summary>Trailer-local point where a hose leaves its reel.</summary>
        public static Vector3 ReelOut(int idx) => new Vector3(ReelX + 0.05f, ReelY - 0.28f, TankZ(idx));

        public static void Trailer(MB mb)
        {
            Color32 frame = C("3a3f4a"), steel = C("a8b0bc"), dark = C("23232c");
            // hitch + bed + rails
            mb.Box(new Vector3(0, 0.5f, -2.75f), new Vector3(0.14f, 0.1f, 1.0f), frame);
            mb.Sphere(new Vector3(0, 0.56f, -2.3f), 0.07f, steel, 5, 7);
            mb.RoundBox(new Vector3(0, 0.62f, TrailerZ), new Vector3(1.9f, 0.14f, 3.0f), 0.04f, frame, 2);
            foreach (var x in new[] { -0.93f, 0.93f })
                mb.Box(new Vector3(x, 0.78f, TrailerZ), new Vector3(0.05f, 0.18f, 2.9f), C("ffd040"));
            mb.Box(new Vector3(0, 0.78f, TrailerZ - 1.47f), new Vector3(1.9f, 0.18f, 0.05f), C("ffd040"));
            mb.Box(new Vector3(0.6f, 0.62f, TrailerZ - 1.52f), new Vector3(0.22f, 0.1f, 0.04f), G("ff4030"));
            mb.Box(new Vector3(-0.6f, 0.62f, TrailerZ - 1.52f), new Vector3(0.22f, 0.1f, 0.04f), G("ff4030"));
            foreach (var wx in new[] { 1.02f, -1.02f })
            {
                mb.Push(new Vector3(wx, 0.34f, TrailerZ), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(new Vector3(0, -0.13f, 0), 0.26f, 0.34f, 0.34f, 14, dark);
                mb.Cylinder(new Vector3(0, -0.14f, 0), 0.28f, 0.17f, 0.17f, 10, steel);
                mb.Pop();
                mb.RoundBox(new Vector3(wx, 0.74f, TrailerZ), new Vector3(0.3f, 0.06f, 0.9f), 0.025f, frame, 1);
            }
            // the two big water tanks
            for (int i = 0; i < 2; i++)
            {
                float z = TankZ(i);
                Color32 body = i == 0 ? C("3fcfa0") : C("3f8ff0"), band = Mats.Shade(body, 0.72f), hc = HoseColors[i];
                mb.Cylinder(new Vector3(0, 0.69f, z), 1.3f, 0.66f, 0.66f, 22, body, false, 3);
                mb.Sphere(new Vector3(0, 1.99f, z), new Vector3(0.66f, 0.2f, 0.66f), body, 6, 22);
                mb.Cylinder(new Vector3(0, 2.13f, z), 0.1f, 0.17f, 0.17f, 12, band);
                foreach (var y in new[] { 0.82f, 1.36f, 1.88f }) mb.Cylinder(new Vector3(0, y, z), 0.06f, 0.675f, 0.675f, 22, band, false);
                // the field below the word: the level window towards the van, fish / star where no reel is in front of it; all of it lies
                // on the round barrel
                foreach (var sx in new[] { 1f, -1f })
                {
                    mb.Push(new Vector3(0, 0, z), Quaternion.Euler(0, sx > 0 ? -44f : 224f, 0));
                    mb.Box(new Vector3(0.655f, 1.12f, 0), new Vector3(0.03f, 0.4f, 0.1f), C("e8fbff"));
                    mb.Box(new Vector3(0.665f, 1.08f, 0), new Vector3(0.02f, 0.28f, 0.066f), G(i == 0 ? "80ffd0" : "80c8ff"));
                    mb.Pop();
                    if (sx > 0) continue;
                    if (i == 0)
                    {
                        mb.Sphere(new Vector3(-0.645f, 1.12f, z + 0.04f), new Vector3(0.05f, 0.11f, 0.19f), C("ffffff"), 6, 12);
                        mb.Push(new Vector3(-0.655f, 1.12f, z - 0.12f), Quaternion.Euler(0, 14f, 0));
                        mb.QuadFace(new Vector3(0, 0, 0.06f), new Vector3(0, 0.1f, -0.13f), new Vector3(0, 0, -0.09f),
                            new Vector3(0, -0.1f, -0.13f), C("ffffff"), true);
                        mb.Pop();
                    }
                    else for (int k = 0; k < 5; k++)
                    {
                        float a = k / 5f * Mathf.PI * 2;
                        mb.Sphere(new Vector3(-0.65f, 1.12f + Mathf.Cos(a) * 0.085f, z + Mathf.Sin(a) * 0.085f),
                            new Vector3(0.025f, 0.05f, 0.05f), C("ffffff"), 4, 8);
                    }
                }
                // hose reel on the +x side: bracket, drum, side plates, wound hose, crank
                mb.Box(new Vector3(0.82f, ReelY - 0.2f, z), new Vector3(0.32f, 0.06f, 0.1f), frame);
                mb.Box(new Vector3(ReelX - 0.18f, ReelY - 0.1f, z), new Vector3(0.05f, 0.25f, 0.1f), frame);
                mb.Push(new Vector3(ReelX, ReelY, z), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(new Vector3(0, -0.15f, 0), 0.3f, 0.13f, 0.13f, 14, steel);
                mb.Cylinder(new Vector3(0, -0.16f, 0), 0.025f, 0.36f, 0.36f, 18, C("ff8a2a"));
                mb.Cylinder(new Vector3(0, 0.135f, 0), 0.025f, 0.36f, 0.36f, 18, C("ff8a2a"));
                for (int k = 0; k < 5; k++) mb.Torus(new Vector3(0, -0.11f + k * 0.055f, 0), 0.2f + (k % 2) * 0.012f, 0.028f, 18, 6, hc);
                mb.Torus(new Vector3(0, -0.08f, 0), 0.26f, 0.028f, 18, 6, Mats.Shade(hc, 0.9f));
                mb.Torus(new Vector3(0, 0.03f, 0), 0.26f, 0.028f, 18, 6, Mats.Shade(hc, 0.9f));
                mb.Cylinder(new Vector3(0, 0.15f, 0), 0.08f, 0.04f, 0.04f, 8, steel);
                mb.Pop();
                mb.Push(new Vector3(ReelX + 0.24f, ReelY + 0.04f, z), Quaternion.Euler(0, 0, -90));
                mb.Cylinder(new Vector3(0, -0.02f, 0.2f), 0.14f, 0.022f, 0.022f, 6, C("f0f0f0"));
                mb.Pop();
                // hook the nozzle hangs on
                mb.Box(new Vector3(ReelX + 0.2f, ReelY + 0.07f, z + 0.24f), new Vector3(0.16f, 0.025f, 0.025f), steel);
            }
        }

        /// <summary>A nozzle hanging on its hook, with a loop of hose down into the reel. Local to the reel centre.</summary>
        public static void HangingNozzle(MB nm, int i)
        {
            Color32 hc = HoseColors[i];
            var path = new List<Vector3> { new Vector3(0.05f, -0.27f, 0.04f), new Vector3(0.22f, -0.31f, 0.09f),
                new Vector3(0.3f, -0.16f, 0.12f), new Vector3(0.27f, 0.045f, 0.11f) };
            nm.Tube(path, new[] { 0.026f, 0.026f, 0.026f, 0.026f }, 8, hc);
            nm.Push(new Vector3(0.27f, 0.02f, 0.24f), Quaternion.Euler(90, 0, 0));
            NozzleGun(nm, hc);
            nm.Pop();
        }

        // ------------------------------------------------------------------ spray nozzle (trailer hoses)
        /// <summary>Where water leaves the nozzle, and where the hose plugs in (nozzle local).</summary>
        public static readonly Vector3 NozzleTip = new Vector3(0, 0.025f, 0.23f), NozzleHoseIn = new Vector3(0, -0.13f, -0.025f);

        /// <summary>Pistol-grip garden spray nozzle. Grip at the origin, barrel along +z.</summary>
        public static void NozzleGun(MB mb, Color32 body)
        {
            Color32 dark = C("2a2a34"), metal = C("c8d0d8"), orange = C("ff8a2a");
            // grip (slightly raked back) with finger ridges
            mb.Push(new Vector3(0, -0.045f, -0.012f), Quaternion.Euler(-12, 0, 0));
            mb.RoundBox(Vector3.zero, new Vector3(0.036f, 0.12f, 0.046f), 0.014f, body, 2);
            for (int k = 0; k < 3; k++)
                mb.Box(new Vector3(0, -0.035f + k * 0.03f, 0.022f), new Vector3(0.03f, 0.008f, 0.012f), Mats.Shade(body, 0.8f));
            mb.Pop();
            // trigger lever in front of the grip
            mb.Push(new Vector3(0, -0.02f, 0.045f), Quaternion.Euler(-18, 0, 0));
            mb.RoundBox(new Vector3(0, -0.03f, 0), new Vector3(0.016f, 0.085f, 0.014f), 0.005f, dark, 1);
            mb.Pop();
            // barrel + spray head
            mb.Push(new Vector3(0, 0.025f, -0.045f), Quaternion.Euler(90, 0, 0));
            mb.Cylinder(Vector3.zero, 0.2f, 0.021f, 0.018f, 12, body);
            mb.Cylinder(new Vector3(0, 0.19f, 0), 0.045f, 0.03f, 0.03f, 14, orange);
            mb.Cylinder(new Vector3(0, 0.233f, 0), 0.006f, 0.022f, 0.022f, 14, metal);
            mb.Pop();
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * Mathf.PI * 2;
                mb.Box(new Vector3(Mathf.Cos(a) * 0.03f, 0.025f + Mathf.Sin(a) * 0.03f, 0.165f), new Vector3(0.008f, 0.008f, 0.03f),
                    Mats.Shade(orange, 0.85f));
            }
            // hose connector under the grip
            mb.Cylinder(new Vector3(0, -0.135f, -0.025f), 0.035f, 0.02f, 0.02f, 10, metal);
        }

        // ------------------------------------------------------------------ sponge (outside glass, props)
        /// <summary>The sponge's colours by tier, from fresh (grime 0) to murky (1).</summary>
        public static void SpongeColors(int tier, float grime, out Color32 foam, out Color32 pad)
        {
            foam = (Color32)Color.Lerp(tier == 2 ? Mats.Hex("ff8fc0")
                : Mats.Hex("ffe04a"), tier == 2 ? Mats.Hex("8a6a4a") : Mats.Hex("7a8a3a"), grime);
            pad = (Color32)Color.Lerp(tier == 2 ? Mats.Hex("2fa8d8")
                : Mats.Hex("3ab868"), tier == 2 ? Mats.Hex("33505a") : Mats.Hex("3a4a2a"), grime);
        }

        public static void Sponge(MB mb, Color32 sponge, Color32 scour, int tier = 1)
        {
            // scour pad with a scalloped edge on the contact face (+z), a soft pinched foam block behind it
            float w = tier == 2 ? 0.084f : 0.077f, h = tier == 2 ? 0.054f : 0.049f;
            ToolKit.Soft(mb, w + 0.002f, h + 0.002f, -0.022f, 0f, 0.006f, scour, 0f, 3.6f, 40, 0.028f, 14);
            // the Mega Sponge has a white middle layer
            if (tier == 2) ToolKit.Soft(mb, w - 0.001f, h - 0.001f, -0.036f, -0.02f, 0.004f, ToolKit.Chalk, 0f, 3.6f, 32);
            ToolKit.Soft(mb, w - 0.003f, h - 0.003f, -0.118f, tier == 2 ? -0.034f : -0.02f, 0.016f, sponge, 0.008f, 3.6f, 32);
            ToolKit.Pores(mb, w - 0.003f, h - 0.003f, -0.102f, tier == 2 ? -0.05f : -0.036f, 0.008f, 3.6f, Mats.Shade(sponge, 0.78f), 5);
        }

        /// <summary>Magnet Sponge: a magnet shell on the back of the sponge block (the hand grips it).</summary>
        public static void SpongeMagnetCap(MB mb, Color32 accent)
        {
            // a fat horseshoe magnet, red with bright feet, let into a blue shell
            ToolKit.Soft(mb, 0.074f, 0.046f, -0.134f, -0.112f, 0.007f, C("2a7ae0"), 0f, 3.6f, 30);
            var arc = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float a = i / 10f * Mathf.PI;
                arc.Add(new Vector3(-Mathf.Sin(a) * 0.026f - 0.006f, Mathf.Cos(a) * 0.024f, -0.136f));
            }
            var rad = new float[11];
            for (int i = 0; i < 11; i++) rad[i] = 0.0095f;
            mb.Tube(arc, rad, 8, C("e8413c"));
            foreach (var s in new[] { -1f, 1f })
                mb.Tube(new List<Vector3> { new Vector3(-0.006f, s * 0.024f, -0.136f), new Vector3(0.016f, s * 0.024f, -0.136f) },
                    new[] { 0.0098f, 0.0098f }, 8, ToolKit.Chalk);
            foreach (var s in new[] { -1f, 1f })
                mb.Tube(new List<Vector3> { new Vector3(0.036f, s * 0.012f, -0.136f), new Vector3(0.05f, s * 0.006f, -0.136f) },
                    new[] { 0.003f, 0.001f }, 6, accent); // sparks of pull
        }

        /// <summary>Magnet Sponge inner pad: scour face on the glass (+z at the origin), a slim magnet block behind it.</summary>
        public static void SpongeInner(MB mb, Color32 accent)
        {
            mb.RoundBox(new Vector3(0, 0, -0.008f), new Vector3(0.13f, 0.08f, 0.016f), 0.006f, C("3ab060"), 1);
            mb.RoundBox(new Vector3(0, 0, -0.026f), new Vector3(0.125f, 0.075f, 0.022f), 0.01f, C("ffe040"), 2);
            mb.RoundBox(new Vector3(0, 0, -0.043f), new Vector3(0.11f, 0.06f, 0.012f), 0.005f, C("2a7ae0"), 2);
            mb.Box(new Vector3(0, 0.02f, -0.05f), new Vector3(0.03f, 0.012f, 0.004f), accent);
        }

        // ------------------------------------------------------------------ long algae brush
        public static void Brush(MB mb, int tier, Color32 accent, float len)
        {
            Color32 head = tier >= 3 ? C("6a4fd8") : tier == 2 ? C("d9483a") : C("2a8ae0");
            Color32 bristle = tier >= 3 ? C("bfe9ff")
                : tier == 2 ? C("d99a56")
                : ToolKit.Chalk, tip = tier >= 3 ? G("8ff2ff") : tier == 2 ? C("f4c47a") : C("8fd8ff");
            // a rounded paddle full of fat tufts
            ToolKit.Soft(mb, 0.036f, 0.078f, -0.086f, -0.05f, 0.012f, head, 0f, 2.7f, 26);
            ToolKit.Soft(mb, 0.033f, 0.074f, -0.054f, -0.046f, 0.003f, Mats.Shade(head, 0.72f), 0f, 2.7f, 26);
            for (int ix = -1; ix <= 1; ix++)
                for (int iy = -2; iy <= 2; iy++)
                {
                    if (ix != 0 && Mathf.Abs(iy) == 2) continue;
                    float x = ix * 0.0195f, y = iy * 0.0265f;
                    mb.Push(new Vector3(x, y, -0.048f), Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, -ix * 5f));
                    mb.Cylinder(Vector3.zero, 0.036f, 0.0082f, 0.0102f, 8, bristle, false);
                    mb.Cylinder(new Vector3(0, 0.035f, 0), 0.013f, 0.0103f, 0.0094f, 8, tip);
                    mb.Pop();
                }
            // the diamond
            if (tier >= 3)
            {
                mb.Push(new Vector3(0, -0.018f, -0.09f), Quaternion.Euler(-90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.008f, 0.02f, 0.015f, 6, G("9ff6ff"), true);
                mb.Pop();
            }
            // swan neck into the pole
            mb.Tube(new List<Vector3> { new Vector3(0, 0.03f, -0.08f), new Vector3(0, 0.075f, -0.094f), new Vector3(0, 0.12f, -0.09f),
                new Vector3(0, 0.165f, -0.072f), new Vector3(0, 0.2f, -0.065f) },
                new[] { 0.017f, 0.0165f, 0.015f, 0.0145f, 0.0145f }, 10, head);
            mb.Push(new Vector3(0, 0, -0.065f));
            float top = len - 0.26f;
            mb.Cylinder(new Vector3(0, 0.19f, 0), 0.03f, 0.018f, 0.018f, 12, accent);
            ToolKit.Rod(mb, 0.21f, Mathf.Max(0.01f, top - 0.21f), 0.0125f, ToolKit.Cream, accent);
            ToolKit.Handle(mb, top, 0.24f, 0.019f, accent);
            mb.Pop();
        }

        public static Vector3 BrushGrip(float len) => new Vector3(0, len - 0.14f, -0.065f);

        /// <summary>Mop handle: from the swivel at the origin up +y (the head is a separate piece, <see cref="MopHead"/>).</summary>
        public static void MopPole(MB mb, Color32 accent, float len)
        {
            mb.Sphere(new Vector3(0, 0.022f, 0), 0.026f, ToolKit.Steel, 7, 12);                        // swivel
            mb.Cylinder(new Vector3(0, 0.03f, 0), 0.075f, 0.026f, 0.019f, 12, C("3a7ad8"));             // socket
            ToolKit.Rod(mb, 0.1f, len - 0.38f, 0.0145f, C("f0c98a"), accent);
            ToolKit.Handle(mb, len - 0.29f, 0.26f, 0.0195f, accent);
        }

        public static Vector3 MopGrip(float len) => new Vector3(0, len - 0.16f, 0);

        /// <summary>Mop head lying on the floor: origin on the floor under its middle, +z = the way it is pushed.
        /// <paramref name="wet"/> 0..1 darkens the strands.</summary>
        public static void MopHead(MB mb, float wet)
        {
            var strand = (Color32)Color.Lerp(Mats.Hex("f2f0e8"), Mats.Hex("9aa8b0"), wet);
            var strand2 = (Color32)Color.Lerp(Mats.Hex("e4e0d4"), Mats.Hex("84929c"), wet);
            // the bar, and a thick fringe of yarn on both sides, a blue one now and then
            mb.RoundBox(new Vector3(0, 0.036f, 0), new Vector3(0.3f, 0.026f, 0.066f), 0.012f, C("3a7ad8"), 2);
            var rng = new System.Random(5);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var yarn = (Color32)Color.Lerp(Mats.Hex("58b4ec"), Mats.Hex("3f7ea8"), wet);
            const int N = 11;
            for (int i = 0; i < N; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float x = -0.136f + i / (N - 1f) * 0.272f, reach = R(0.062f, 0.1f), fan = (i - (N - 1) * 0.5f) / N * 0.05f;
                    var path = new List<Vector3> { new Vector3(x, 0.034f, k * 0.022f), new Vector3(x + fan * 0.3f, 0.03f, k * 0.046f),
                        new Vector3(x + fan * 0.7f, 0.016f, k * (0.03f + reach * 0.62f)),
                        new Vector3(x + fan + R(-0.006f, 0.006f), 0.0135f, k * (0.03f + reach)) };
                    mb.Tube(path, new[] { 0.0105f, 0.0135f, 0.0145f, 0.0125f }, 7, (i * 2 + k) % 5 == 0 ? yarn
                        : (i + k) % 3 == 0 ? strand2
                        : strand);
                    mb.Sphere(path[3], 0.0125f, (i * 2 + k) % 5 == 0 ? yarn : (i + k) % 3 == 0 ? strand2 : strand, 5, 7);
                }
        }

        /// <summary>Small hand scrub brush for cleaning objects in the hands: bristles touch at the origin (+z into the
        /// surface), the handle runs back along +y towards the hand.</summary>
        public static void HandBrush(MB mb, Color32 accent)
        {
            Color32 head = C("2a8ae0"), bristle = C("f4f4f4"), tip = C("d8e8f0");
            mb.RoundBox(new Vector3(0, 0.005f, -0.034f), new Vector3(0.042f, 0.07f, 0.018f), 0.007f, head, 2);
            for (int i = 0; i < 12; i++)
            {
                var c = new Vector3(((i % 3) - 1) * 0.012f, -0.022f + (i / 3) * 0.0135f, -0.013f);
                mb.Box(c, new Vector3(0.008f, 0.008f, 0.026f), bristle);
                mb.Box(c + new Vector3(0, 0, 0.0115f), new Vector3(0.0085f, 0.0085f, 0.003f), tip);
            }
            // handle: angled up and away from the bristles, with a grippy accent band
            mb.Push(new Vector3(0, 0.035f, -0.04f), Quaternion.Euler(-18, 0, 0));
            mb.Cylinder(Vector3.zero, 0.13f, 0.011f, 0.013f, 10, head);
            mb.Cylinder(new Vector3(0, 0.05f, 0), 0.07f, 0.0145f, 0.0145f, 10, accent);
            mb.Sphere(new Vector3(0, 0.13f, 0), 0.013f, head, 5, 8);
            mb.Pop();
        }

        /// <summary>Where the fist closes on the hand brush's handle, and the handle's direction (both brush-local).</summary>
        public static readonly Vector3 HandBrushGrip =
            new Vector3(0, 0.035f, -0.04f) + Quaternion.Euler(-18, 0, 0) * new Vector3(0, 0.085f, 0);
        public static readonly Vector3 HandBrushAxis = Quaternion.Euler(-18, 0, 0) * Vector3.up;

        /// <summary>A round tin of fish flakes with a shaker lid: centre at the origin, lid up (+y).</summary>
        public static void FoodTin(MB mb)
        {
            Color32 tin = Mats.C32("ff8a2c"), dark = Mats.C32("d8602a"), lid = Mats.C32("2f8fb0"), cream = Mats.C32("fff4dc"),
                ink = Mats.C32("28303c");
            mb.Cylinder(new Vector3(0, -0.05f, 0), 0.082f, 0.034f, 0.034f, 20, tin);
            mb.Torus(new Vector3(0, -0.048f, 0), 0.0335f, 0.003f, 20, 6, dark);
            // the label: a cream band with a fat little fish on both sides
            mb.Cylinder(new Vector3(0, -0.034f, 0), 0.05f, 0.0348f, 0.0348f, 20, cream, false);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Push(new Vector3(0, -0.009f, 0.0345f * s), Quaternion.Euler(0, s < 0 ? 180 : 0, 0));
                mb.Sphere(new Vector3(0.002f, 0, 0), new Vector3(0.013f, 0.0095f, 0.003f), Mats.C32("ff5a4a"), 6, 12);
                mb.Sphere(new Vector3(-0.0135f, 0.004f, 0), new Vector3(0.005f, 0.0058f, 0.0022f), Mats.C32("e03c34"), 5, 8);
                mb.Sphere(new Vector3(-0.0135f, -0.004f, 0), new Vector3(0.005f, 0.0058f, 0.0022f), Mats.C32("e03c34"), 5, 8);
                mb.Sphere(new Vector3(0.0085f, 0.003f, 0.0025f), 0.0028f, cream, 5, 8);
                mb.Sphere(new Vector3(0.0092f, 0.003f, 0.0046f), 0.0014f, ink, 4, 6);
                mb.Pop();
            }
            // shaker lid with its holes
            mb.Cylinder(new Vector3(0, 0.032f, 0), 0.018f, 0.0365f, 0.034f, 20, lid);
            mb.Cylinder(new Vector3(0, 0.05f, 0), 0.006f, 0.026f, 0.023f, 18, Mats.C32("3fb0d4"));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                mb.Cylinder(new Vector3(Mathf.Cos(a) * 0.0135f, 0.0552f, Mathf.Sin(a) * 0.0135f), 0.0014f, 0.0032f, 0.0032f, 8, ink);
            }
        }

        // ------------------------------------------------------------------ gravel vacuum
        /// <summary>`ext` = how far the telescopic handle is pulled out, so the hand stays above the rim of a deep tank.</summary>
        public static void VacTube(MB mb, MB clear, int tier, Color32 accent, float ext = 0f)
        {
            // bell mouth, clear tube, a green pump head with a rubber grip, hose out of the top
            Color32 body = tier >= 3 ? C("5a48c8") : C("3fae6a");
            mb.Lathe(new[] { new Vector2(0.052f, 0.03f), new Vector2(0.064f, 0.022f), new Vector2(0.069f, 0.008f), new Vector2(0.066f, 0f),
                new Vector2(0.055f, 0f), new Vector2(0.05f, 0.02f) }, 22, accent);
            ToolKit.ClearTube(clear, 0.02f, 0.42f, 0.052f, C("bfe8ff"));
            if (tier >= 2) mb.Torus(new Vector3(0, 0.23f, 0), 0.054f, 0.006f, 22, 6, tier >= 3 ? G("a98bff") : accent);
            mb.Cylinder(new Vector3(0, 0.425f, 0), 0.024f, 0.059f, 0.059f, 20, accent);
            mb.Lathe(new[] { new Vector2(0.056f, 0.447f), new Vector2(0.058f, 0.462f), new Vector2(0.05f, 0.485f),
                new Vector2(0.032f, 0.505f), new Vector2(0.023f, 0.52f) }, 18, body);
            if (ext > 0.001f)
            {
                mb.Cylinder(new Vector3(0, 0.515f, 0), ext + 0.01f, 0.0165f, 0.0165f, 14, ToolKit.Steel);
                mb.Cylinder(new Vector3(0, 0.512f, 0), 0.024f, 0.0235f, 0.0235f, 14, accent);
            }
            ToolKit.Handle(mb, 0.52f + ext, 0.13f, 0.024f, accent, false);
            mb.Cylinder(new Vector3(0, 0.66f + ext, 0), 0.03f, 0.026f, 0.026f, 12, ToolKit.Steel);
        }

        public static Vector3 VacGrip(float ext) => new Vector3(0, 0.585f + ext, 0);
        public static Vector3 VacHoseOut(float ext) => new Vector3(0, 0.685f + ext, 0);

        /// <summary>One of the stones whirling in the tube.</summary>
        public static void VacPebble(MB mb, int seed)
        {
            var rng = new System.Random(seed);
            Color32[] cs = { C("c9a878"), C("a88a66"), C("e4d2ae"), C("8f9aa4") };
            float r = 0.0095f + (float)rng.NextDouble() * 0.005f;
            mb.Sphere(Vector3.zero, new Vector3(r, r * 0.75f, r * 0.9f), cs[seed % cs.Length], 5, 8);
        }

        // ------------------------------------------------------------------ fish net (dipped into the tank)
        /// <summary>Hoop in the local XY plane facing +z (the sweep direction); the bag trails behind (-z);
        /// the pole runs up +y from the top of the hoop.</summary>
        public static void Net(MB mb, MB clear, int tier, Color32 accent, float poleLen, float hoopR)
        {
            mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, hoopR, 0.0115f, 26, 7, accent);
            mb.Pop();
            // rubber bumpers left and right, so it doesn't scratch the glass
            foreach (var s in new[] { -1f, 1f })
            {
                var p = new List<Vector3>();
                var rr0 = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float a = (s < 0 ? 180f : 0f) + (i - 3) * 9f - s * 10f;
                    p.Add(new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0) * hoopR);
                    rr0[i] = 0.0158f;
                }
                mb.Tube(p, rr0, 9, ToolKit.Rubber);
            }
            // the bag: tinted gauze with a wide string mesh over it, a knot at the end
            var str = new Color32(250, 255, 250, 255);
            var gauze = ToolKit.A(tier >= 2 ? C("9ff0d8") : C("d8fff0"), 80);
            float depth = hoopR * 1.75f;
            const int J = 6, K = 8;
            float RR(float u) => hoopR * (0.97f - 0.72f * u * u);
            Vector3 Q(float ang, float u) => new Vector3(Mathf.Cos(ang) * RR(u), Mathf.Sin(ang) * RR(u) - u * u * 0.03f, -u * depth);
            for (int k = 0; k < K; k++)
            {
                float a0 = k / (float)K * Mathf.PI * 2f, a1 = (k + 1f) / K * Mathf.PI * 2f;
                var p = new List<Vector3>();
                var q = new List<Vector3>();
                var c = new List<Color32>();
                var rad = new float[J + 1];
                for (int j = 0; j <= J; j++)
                {
                    p.Add(Q(a0, j / (float)J));
                    q.Add(Q(a1, j / (float)J));
                    c.Add(gauze);
                    rad[j] = 0.0032f;
                }
                clear.Strip(p, q, c, c);
                mb.Tube(p, rad, 5, str, false);
            }
            foreach (var u in new[] { 0.3f, 0.58f, 0.82f })
            {
                mb.Push(new Vector3(0, -u * u * 0.03f, -u * depth), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, RR(u), 0.0032f, 18, 5, str);
                mb.Pop();
            }
            mb.Sphere(new Vector3(0, -0.03f, -depth), new Vector3(RR(1f) * 1.05f, RR(1f) * 1.05f, RR(1f) * 0.8f), accent, 7, 12);
            // a fork carries the hoop, then the telescopic pole
            foreach (var s in new[] { -1f, 1f })
                mb.Tube(new List<Vector3> { new Vector3(s * hoopR * 0.52f, hoopR * 0.855f, 0),
                    new Vector3(s * hoopR * 0.42f, hoopR * 1.12f, 0), new Vector3(s * hoopR * 0.12f, hoopR * 1.38f, 0),
                    new Vector3(0, hoopR * 1.62f, 0) }, new[] { 0.0085f, 0.009f, 0.0095f, 0.0095f }, 8, ToolKit.Steel);
            float y0 = hoopR * 1.55f, end = hoopR + poleLen, mid = Mathf.Lerp(y0, end, 0.45f);
            mb.Cylinder(new Vector3(0, y0, 0), 0.05f, 0.017f, 0.0145f, 12, accent);
            ToolKit.Rod(mb, y0 + 0.04f, mid - y0 - 0.04f, 0.0115f, ToolKit.Steel, accent);
            // the lock you never screw tight enough
            mb.Cylinder(new Vector3(0, mid - 0.02f, 0), 0.05f, 0.019f, 0.021f, 12, ToolKit.Rubber);
            mb.Push(new Vector3(0.022f, mid + 0.005f, 0), Quaternion.Euler(0, 0, -90));
            mb.Cylinder(Vector3.zero, 0.014f, 0.008f, 0.011f, 8, accent);
            mb.Pop();
            ToolKit.Rod(mb, mid + 0.02f, end - 0.24f - mid - 0.02f, 0.0155f, C("f0b45c"), ToolKit.Cream);
            ToolKit.Handle(mb, end - 0.24f, 0.22f, 0.02f, accent);
            if (tier >= 2)
            {
                // the Pro Net's lucky charm: a little fish on the fork
                mb.Push(new Vector3(0, hoopR * 1.3f, 0.022f));
                mb.Sphere(Vector3.zero, new Vector3(0.016f, 0.011f, 0.008f), C("ffb52e"), 7, 12);
                mb.Sphere(new Vector3(-0.018f, 0.005f, 0), new Vector3(0.006f, 0.007f, 0.004f), C("ff8a2a"), 5, 8);
                mb.Sphere(new Vector3(-0.018f, -0.005f, 0), new Vector3(0.006f, 0.007f, 0.004f), C("ff8a2a"), 5, 8);
                mb.Sphere(new Vector3(0.009f, 0.003f, 0.006f), 0.0028f, C("1c2430"), 5, 8);
                mb.Pop();
            }
        }

        /// <summary>The Grabby Glove on its pole: the pole goes up (+y), the fingers point down, the palm looks forward (+z).</summary>
        public static void Glove(MB mb, float poleLen, bool shut)
        {
            BlendArt.Put(mb, shut ? "TGloveShut" : "TGloveOpen", Vector3.zero, Quaternion.identity, 1f);
            float y0 = 0.07f, end = poleLen, mid = Mathf.Lerp(y0, end, 0.42f);
            Color32 teal = C("2fa890");
            ToolKit.Rod(mb, y0, mid - y0, 0.0115f, ToolKit.Steel, teal);
            mb.Cylinder(new Vector3(0, mid - 0.02f, 0), 0.05f, 0.019f, 0.021f, 12, ToolKit.Rubber);
            if (end - 0.24f - mid - 0.02f > 0.02f)
                ToolKit.Rod(mb, mid + 0.02f, end - 0.24f - mid - 0.02f, 0.0155f, C("f0b45c"), ToolKit.Cream);
            ToolKit.Handle(mb, end - 0.24f, 0.22f, 0.02f, teal);
        }

        public static Vector3 GloveGrip(float poleLen) => new Vector3(0, poleLen - 0.1f, 0);
        /// <summary>The hollow of the hand: what it holds sits here.</summary>
        public static readonly Vector3 GlovePalm = new Vector3(0, -0.072f, 0.036f);
        public static Vector3 NetGrip(float poleLen, float hoopR) => new Vector3(0, hoopR + poleLen - 0.1f, 0);
        public static Vector3 NetBag(float hoopR) => new Vector3(0, -0.01f, -hoopR * 0.9f);

        // ------------------------------------------------------------------ siphon
        /// <summary>Rigid J-tube hooked over the tank rim: strainer at the origin (in the water), straight up
        /// <paramref name="up"/> metres to the rim, then hooked over it towards -z.</summary>
        public static void SiphonHook(MB mb, MB clear, float up, Color32 hose)
        {
            Color32 cap = C("ff8a2a");
            // strainer basket
            mb.Lathe(new[] { new Vector2(0.004f, -0.024f), new Vector2(0.024f, -0.02f), new Vector2(0.031f, -0.004f),
                new Vector2(0.031f, 0.034f), new Vector2(0.024f, 0.05f), new Vector2(0.018f, 0.056f) }, 14, cap);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * Mathf.PI * 2;
                mb.Push(new Vector3(Mathf.Cos(a) * 0.0305f, 0.014f, Mathf.Sin(a) * 0.0305f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0));
                mb.RoundBox(Vector3.zero, new Vector3(0.005f, 0.03f, 0.009f), 0.002f, C("4a2a18"), 1);
                mb.Pop();
            }
            // the clear J with the water in it
            var path = new List<Vector3> { new Vector3(0, 0.05f, 0), new Vector3(0, up * 0.5f, 0), new Vector3(0, up, 0),
                new Vector3(0, up + 0.045f, -0.02f), new Vector3(0, up + 0.066f, -0.075f), new Vector3(0, up + 0.045f, -0.135f),
                new Vector3(0, up, -0.158f), new Vector3(0, up - 0.08f, -0.16f) };
            var r0 = new float[path.Count];
            var r1 = new float[path.Count];
            for (int i = 0; i < path.Count; i++) { r0[i] = 0.0125f; r1[i] = 0.0185f; }
            clear.Tube(path, r0, 10, ToolKit.A(C("5cc4ff"), 150), false);
            clear.Tube(path, r1, 14, ToolKit.A(C("d8f4ff"), 80), false);
            // a clamp with a wing screw sits on the rim
            mb.RoundBox(new Vector3(0, up + 0.012f, -0.08f), new Vector3(0.05f, 0.03f, 0.2f), 0.012f, C("2f8fb0"), 2);
            mb.Cylinder(new Vector3(0, up - 0.05f, -0.172f), 0.045f, 0.012f, 0.012f, 10, ToolKit.Steel);
            mb.Sphere(new Vector3(0, up - 0.055f, -0.172f), new Vector3(0.022f, 0.01f, 0.01f), cap, 6, 10);
            mb.Cylinder(new Vector3(0, up - 0.125f, -0.16f), 0.06f, 0.0235f, 0.0235f, 12, hose);
            mb.Cylinder(new Vector3(0, up - 0.075f, -0.16f), 0.014f, 0.0265f, 0.0265f, 12, ToolKit.Brass);
        }

        public static Vector3 SiphonOut(float up) => new Vector3(0, up - 0.12f, -0.16f);
    }
}

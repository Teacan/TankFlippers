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
            foreach (var x in new[] { -0.93f, 0.93f }) mb.Box(new Vector3(x, 0.78f, TrailerZ), new Vector3(0.05f, 0.18f, 2.9f), C("ffd040"));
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
                mb.Cylinder(new Vector3(0, 0.69f, z), 1.3f, 0.66f, 0.66f, 22, body, false, true, 3);
                mb.Sphere(new Vector3(0, 1.99f, z), new Vector3(0.66f, 0.2f, 0.66f), body, 6, 22);
                mb.Cylinder(new Vector3(0, 2.13f, z), 0.1f, 0.17f, 0.17f, 12, band);
                foreach (var y in new[] { 0.82f, 1.36f, 1.88f }) mb.Cylinder(new Vector3(0, y, z), 0.06f, 0.675f, 0.675f, 22, band, false);
                // level window + fish / star emblem on both sides
                foreach (var sx in new[] { 1f, -1f })
                {
                    mb.Box(new Vector3(sx * 0.665f, 1.25f, z + 0.38f), new Vector3(0.02f, 0.75f, 0.09f), C("e8fbff"));
                    mb.Box(new Vector3(sx * 0.67f, 1.12f, z + 0.38f), new Vector3(0.02f, 0.5f, 0.07f), G(i == 0 ? "80ffd0" : "80c8ff"));
                    if (i == 0) { mb.Sphere(new Vector3(sx * 0.67f, 1.62f, z - 0.15f), new Vector3(0.03f, 0.12f, 0.2f), C("ffffff"), 5, 8); mb.Cone(new Vector3(sx * 0.67f, 1.62f, z - 0.35f + 0.02f), 0.001f, 0.1f, 4, C("ffffff")); }
                    else for (int k = 0; k < 5; k++) { float a = k / 5f * Mathf.PI * 2; mb.Box(new Vector3(sx * 0.67f, 1.62f + Mathf.Cos(a) * 0.08f, z - 0.15f + Mathf.Sin(a) * 0.08f), new Vector3(0.02f, 0.07f, 0.07f), C("ffffff")); }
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
            var path = new List<Vector3> { new Vector3(0.05f, -0.27f, 0.04f), new Vector3(0.22f, -0.31f, 0.09f), new Vector3(0.3f, -0.16f, 0.12f), new Vector3(0.27f, 0.045f, 0.11f) };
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
            for (int k = 0; k < 3; k++) mb.Box(new Vector3(0, -0.035f + k * 0.03f, 0.022f), new Vector3(0.03f, 0.008f, 0.012f), Mats.Shade(body, 0.8f));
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
            for (int k = 0; k < 6; k++) { float a = k / 6f * Mathf.PI * 2; mb.Box(new Vector3(Mathf.Cos(a) * 0.03f, 0.025f + Mathf.Sin(a) * 0.03f, 0.165f), new Vector3(0.008f, 0.008f, 0.03f), Mats.Shade(orange, 0.85f)); }
            // hose connector under the grip
            mb.Cylinder(new Vector3(0, -0.135f, -0.025f), 0.035f, 0.02f, 0.02f, 10, metal);
        }

        // ------------------------------------------------------------------ sponge (outside glass, props)
        public static void Sponge(MB mb, Color32 sponge, Color32 scour)
        {
            // scour pad on the contact face (+z), sponge block behind it
            mb.RoundBox(new Vector3(0, 0, -0.012f), new Vector3(0.15f, 0.095f, 0.024f), 0.008f, scour, 1);
            mb.RoundBox(new Vector3(0, 0, -0.07f), new Vector3(0.145f, 0.09f, 0.095f), 0.03f, sponge, 2);
            var rng = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float x = (float)rng.NextDouble() * 0.12f - 0.06f, z = -0.03f - (float)rng.NextDouble() * 0.08f;
                bool top = i % 2 == 0;
                mb.Sphere(new Vector3(x, top ? 0.043f : -0.043f, z), new Vector3(0.007f, 0.003f, 0.007f), Mats.Shade(sponge, 0.72f), 3, 5);
            }
        }

        /// <summary>Magnet Sponge: a magnet shell on the back of the sponge block (the hand grips it).</summary>
        public static void SpongeMagnetCap(MB mb, Color32 accent)
        {
            Color32 shell = C("2a7ae0");
            mb.RoundBox(new Vector3(0, 0, -0.123f), new Vector3(0.15f, 0.094f, 0.018f), 0.008f, shell, 2);
            mb.Box(new Vector3(-0.04f, 0, -0.133f), new Vector3(0.045f, 0.06f, 0.004f), C("e03a3a"));
            mb.Box(new Vector3(0.04f, 0, -0.133f), new Vector3(0.045f, 0.06f, 0.004f), accent);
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
        public static void Brush(MB mb, Color32 accent, float len)
        {
            Color32 head = C("2a8ae0"), bristle = C("f0f0f0");
            mb.RoundBox(new Vector3(0, 0, -0.065f), new Vector3(0.06f, 0.14f, 0.035f), 0.012f, head, 2);
            for (int i = 0; i < 14; i++)
                mb.Box(new Vector3(((i % 2) - 0.5f) * 0.026f, -0.055f + (i / 2) * 0.018f, -0.024f), new Vector3(0.014f, 0.014f, 0.048f), bristle);
            mb.Push(new Vector3(0, 0.06f, -0.065f));
            mb.Cylinder(Vector3.zero, len - 0.06f, 0.016f, 0.016f, 8, C("e8e0d0"));
            mb.Cylinder(new Vector3(0, len - 0.3f, 0), 0.22f, 0.022f, 0.022f, 8, accent);
            mb.Pop();
        }
        public static Vector3 BrushGrip(float len) => new Vector3(0, len - 0.14f, -0.065f);

        /// <summary>Mop handle: from the swivel at the origin up +y (the head is a separate piece, <see cref="MopHead"/>).</summary>
        public static void MopPole(MB mb, Color32 accent, float len)
        {
            mb.Sphere(new Vector3(0, 0.02f, 0), 0.022f, C("9098a8"), 5, 8);                  // swivel
            mb.Cylinder(new Vector3(0, 0.02f, 0), 0.06f, 0.019f, 0.016f, 8, C("9098a8"));     // ferrule
            mb.Cylinder(new Vector3(0, 0.07f, 0), len - 0.07f, 0.015f, 0.015f, 8, C("e8c890"));
            mb.Cylinder(new Vector3(0, len - 0.32f, 0), 0.24f, 0.02f, 0.02f, 8, accent);       // grip
            mb.Sphere(new Vector3(0, len, 0), 0.02f, accent, 5, 8);
        }
        public static Vector3 MopGrip(float len) => new Vector3(0, len - 0.16f, 0);

        /// <summary>Mop head lying on the floor: origin on the floor under its middle, +z = the way it is pushed.
        /// <paramref name="wet"/> 0..1 darkens the strands.</summary>
        public static void MopHead(MB mb, float wet)
        {
            var strand = (Color32)Color.Lerp(Mats.Hex("f2f0e8"), Mats.Hex("9aa8b0"), wet);
            var strand2 = (Color32)Color.Lerp(Mats.Hex("e4e0d4"), Mats.Hex("84929c"), wet);
            mb.RoundBox(new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.022f, 0.06f), 0.008f, C("3a7ad8"), 2); // the bar
            var rng = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float x = -0.15f + i / 25f * 0.3f;
                for (int k = -1; k <= 1; k += 2)
                {
                    float z = k * (0.035f + (float)rng.NextDouble() * 0.05f);
                    var top = new Vector3(x, 0.025f, k * 0.02f);
                    var foot = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.03f, 0.006f, z);
                    var d = foot - top;
                    mb.Push(top, Quaternion.FromToRotation(Vector3.down, d.normalized));
                    mb.Cylinder(new Vector3(0, -d.magnitude, 0), d.magnitude, 0.008f, 0.007f, 4, (i + k) % 3 == 0 ? strand2 : strand, false, false);
                    mb.Pop();
                }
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
        public static readonly Vector3 HandBrushGrip = new Vector3(0, 0.035f, -0.04f) + Quaternion.Euler(-18, 0, 0) * new Vector3(0, 0.085f, 0);
        public static readonly Vector3 HandBrushAxis = Quaternion.Euler(-18, 0, 0) * Vector3.up;

        // ------------------------------------------------------------------ gravel vacuum
        /// <summary>Clear intake tube standing in the gravel: intake at the origin, tube up +y.</summary>
        /// <summary>A round tin of fish flakes with a shaker lid: centre at the origin, lid up (+y).</summary>
        public static void FoodTin(MB mb)
        {
            Color32 tin = Mats.C32("ff8a2c"), dark = Mats.C32("d8602a"), lid = Mats.C32("2f8fb0"), cream = Mats.C32("fff4dc"), ink = Mats.C32("28303c");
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

        public static void VacTube(MB mb, Color32 accent)
        {
            Color32 clear = new Color32(190, 230, 255, 255);
            mb.Cylinder(new Vector3(0, 0.0f, 0), 0.48f, 0.055f, 0.055f, 16, clear, false);
            mb.Cylinder(new Vector3(0, 0.0f, 0), 0.025f, 0.06f, 0.06f, 16, accent, false);
            mb.Cylinder(new Vector3(0, 0.46f, 0), 0.04f, 0.06f, 0.06f, 16, accent);
            mb.Cone(new Vector3(0, 0.5f, 0), 0.07f, 0.045f, 12, C("40a060"));
            mb.Cylinder(new Vector3(0, 0.55f, 0), 0.05f, 0.024f, 0.024f, 10, C("40a060"));
        }
        public static readonly Vector3 VacGrip = new Vector3(0, 0.42f, 0), VacHoseOut = new Vector3(0, 0.6f, 0);

        /// <summary>Gravel being sucked up the tube (scaled along y by how clogged it is).</summary>
        public static void VacGravel(MB mb)
        {
            var rng = new System.Random(11);
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = (float)rng.NextDouble() * 0.04f, y = (float)rng.NextDouble();
                Color32 c = Color.HSVToRGB(0.08f + (float)rng.NextDouble() * 0.06f, 0.25f + (float)rng.NextDouble() * 0.3f, 0.45f + (float)rng.NextDouble() * 0.45f);
                mb.Sphere(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 0.009f + (float)rng.NextDouble() * 0.008f, c, 3, 5);
            }
        }

        // ------------------------------------------------------------------ fish net (dipped into the tank)
        /// <summary>Hoop in the local XY plane facing +z (the sweep direction); the bag trails behind (-z);
        /// the pole runs up +y from the top of the hoop.</summary>
        public static void Net(MB mb, Color32 accent, float poleLen, float hoopR)
        {
            mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, hoopR, 0.011f, 24, 5, accent);
            mb.Pop();
            var bagCol = new Color32(235, 255, 240, 255);
            int mer = 12;
            for (int k = 0; k < mer; k++)
            {
                float ang = k / (float)mer * Mathf.PI * 2f;
                var pth = new List<Vector3>();
                for (int j = 0; j <= 5; j++)
                {
                    float u = j / 5f;
                    float rr = hoopR * (1f - u * 0.8f);
                    pth.Add(new Vector3(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr - u * 0.03f, -u * hoopR * 1.7f));
                }
                mb.Tube(pth, new[] { 0.0028f, 0.0028f, 0.0028f, 0.0028f, 0.0028f, 0.0028f }, 4, bagCol, false);
            }
            for (int j = 1; j <= 4; j++)
            {
                float u = j / 5f, rr = hoopR * (1f - u * 0.8f);
                mb.Push(new Vector3(0, -u * 0.03f, -u * hoopR * 1.7f), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, rr, 0.0028f, 16, 3, bagCol);
                mb.Pop();
            }
            mb.Sphere(new Vector3(0, -0.03f, -hoopR * 1.7f), hoopR * 0.22f, bagCol, 4, 8);
            // pole: telescopic, two tones
            mb.Push(new Vector3(0, hoopR, 0));
            mb.Cylinder(Vector3.zero, poleLen * 0.55f, 0.012f, 0.012f, 8, C("c8c8d0"));
            mb.Cylinder(new Vector3(0, poleLen * 0.53f, 0), poleLen * 0.47f, 0.016f, 0.016f, 8, C("c8904a"));
            mb.Cylinder(new Vector3(0, poleLen * 0.52f, 0), 0.04f, 0.02f, 0.02f, 8, C("2a2a36"));
            mb.Cylinder(new Vector3(0, poleLen - 0.2f, 0), 0.2f, 0.022f, 0.022f, 8, C("2a2a36"));
            mb.Pop();
        }
        public static Vector3 NetGrip(float poleLen, float hoopR) => new Vector3(0, hoopR + poleLen - 0.1f, 0);
        public static Vector3 NetBag(float hoopR) => new Vector3(0, -0.01f, -hoopR * 0.9f);

        // ------------------------------------------------------------------ siphon
        /// <summary>Rigid J-tube hooked over the tank rim: strainer at the origin (in the water), straight up
        /// <paramref name="up"/> metres to the rim, then hooked over it towards -z.</summary>
        public static void SiphonHook(MB mb, float up, Color32 hose)
        {
            Color32 clear = new Color32(200, 235, 255, 255);
            mb.Cylinder(new Vector3(0, -0.02f, 0), 0.08f, 0.026f, 0.026f, 10, C("2a2a36"));
            for (int k = 0; k < 8; k++) { float a = k / 8f * Mathf.PI * 2; mb.Sphere(new Vector3(Mathf.Cos(a) * 0.026f, 0.02f, Mathf.Sin(a) * 0.026f), 0.006f, C("101018"), 2, 4); }
            var path = new List<Vector3> { new Vector3(0, 0.05f, 0), new Vector3(0, up * 0.5f, 0), new Vector3(0, up, 0), new Vector3(0, up + 0.07f, -0.05f), new Vector3(0, up + 0.03f, -0.13f), new Vector3(0, up - 0.06f, -0.16f) };
            mb.Tube(path, new[] { 0.017f, 0.017f, 0.017f, 0.017f, 0.017f, 0.017f }, 8, clear);
            mb.Cylinder(new Vector3(0, up - 0.12f, -0.16f), 0.06f, 0.022f, 0.022f, 8, hose);
        }
        public static Vector3 SiphonOut(float up) => new Vector3(0, up - 0.12f, -0.16f);
    }
}

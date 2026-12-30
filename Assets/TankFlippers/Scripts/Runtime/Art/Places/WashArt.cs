using UnityEngine;

namespace TF
{
    /// <summary>The Soapy Whale car wash: the bay with the whale on its roof, the gantry and its brushes.</summary>
    public static class WashArt
    {
        public const float HalfW = 2.9f, HalfL = 5.6f, High = 3.7f;
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        /// <summary>The bay, open at both ends and on top; origin = the middle of its floor, vans come in from -z.</summary>
        public static void Bay(MB mb)
        {
            Color32 white = C("f4f6f8"), aqua = C("36c0de"), navy = C("1f3a6e"), yellow = C("ffc93a"), dark = C("2a2c34");
            // the floor with its drain, stripes at both ends, rails for the wheels
            mb.Box(new Vector3(0, 0.02f, 0), new Vector3(HalfW * 2f + 0.6f, 0.04f, HalfL * 2f + 1.4f), C("8a939b"));
            mb.Box(new Vector3(0, 0.045f, 0), new Vector3(0.55f, 0.012f, HalfL * 2f - 0.8f), dark);
            for (float z = -HalfL + 0.5f; z < HalfL - 0.4f; z += 0.16f)
                mb.Box(new Vector3(0, 0.054f, z), new Vector3(0.55f, 0.01f, 0.05f), C("b4bcc4"));
            foreach (float end in new[] { -1f, 1f })
                for (int i = -7; i <= 7; i++)
                    mb.Box(new Vector3(i * 0.42f, 0.046f, end * (HalfL + 0.4f)), new Vector3(0.42f, 0.012f, 0.4f), i % 2 == 0 ? yellow : dark);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * HalfW;
                mb.RoundBox(new Vector3(s * 1.5f, 0.1f, 0), new Vector3(0.14f, 0.16f, HalfL * 2f - 1.2f), 0.05f, yellow, 1);
                // a low splash wall with bubbles painted on it
                mb.Box(new Vector3(x, 0.6f, 0), new Vector3(0.16f, 1.12f, HalfL * 2f), white);
                mb.Box(new Vector3(x, 0.3f, 0), new Vector3(0.19f, 0.34f, HalfL * 2f), aqua);
                mb.RoundBox(new Vector3(x, 1.18f, 0), new Vector3(0.24f, 0.1f, HalfL * 2f), 0.04f, navy, 1);
                for (int i = 0; i < 9; i++)
                {
                    var p = new Vector3(x, 0.62f + 0.24f * Mathf.Sin(i * 2.4f), -HalfL + 0.9f + i * 1.2f);
                    float r = 0.1f + 0.07f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                    foreach (float o in new[] { -1f, 1f })
                    {
                        mb.Disc(p + new Vector3(o * 0.099f, 0, 0), r, 14, new Vector3(o, 0, 0), C("9fe4f4"));
                        mb.Disc(p + new Vector3(o * 0.102f, r * 0.35f, -r * 0.3f), r * 0.28f, 8, new Vector3(o, 0, 0), white);
                    }
                }
                foreach (float z in new[] { -HalfL, HalfL })
                {
                    mb.RoundBox(new Vector3(x, High * 0.5f, z), new Vector3(0.34f, High, 0.34f), 0.06f, white, 1);
                    mb.Box(new Vector3(x, 0.35f, z), new Vector3(0.4f, 0.7f, 0.4f), navy);
                }
                mb.RoundBox(new Vector3(x, High, 0), new Vector3(0.3f, 0.32f, HalfL * 2f + 0.3f), 0.06f, aqua, 1);
                mb.Box(new Vector3(x - s * 0.17f, High - 0.05f, 0), new Vector3(0.05f, 0.07f, HalfL * 2f - 0.6f), G("c8f4ff"));
            }
            // a header at both ends, rubber strips hanging from it
            var strips = new[] { C("ff6aa8"), C("ffffff"), C("36c0de"), C("ffffff") };
            foreach (float end in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(0, High + 0.06f, end * HalfL), new Vector3(HalfW * 2f + 0.5f, 0.78f, 0.4f), 0.08f, aqua, 1);
                mb.Box(new Vector3(0, High - 0.36f, end * HalfL), new Vector3(HalfW * 2f + 0.52f, 0.08f, 0.42f), yellow);
                for (int i = 0; i < 13; i++)
                {
                    float x = -2.46f + i * 0.41f;
                    mb.Push(new Vector3(x, High - 0.38f, end * (HalfL - 0.02f)), Quaternion.Euler(0, 0, Mathf.Sin(i * 2.1f) * 3f));
                    mb.Box(new Vector3(0, -0.3f, 0), new Vector3(0.3f, 0.6f + 0.05f * Mathf.Sin(i * 1.3f), 0.03f), strips[i % 4]);
                    mb.Pop();
                }
            }
            Whale(mb, new Vector3(-0.35f, High + 0.42f, -HalfL));
            // three bottles of soap and the pump against the wall outside
            var soap = new[] { C("ff6aa8"), C("ffd23f"), C("7be07b") };
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-HalfW - 0.5f, 0, -1.2f + i * 0.75f);
                mb.Cylinder(p, 0.85f, 0.26f, 0.26f, 14, soap[i]);
                mb.Cylinder(p + Vector3.up * 0.85f, 0.14f, 0.26f, 0.1f, 14, soap[i]);
                mb.Cylinder(p + Vector3.up * 0.99f, 0.12f, 0.08f, 0.08f, 10, white);
                mb.Box(p + new Vector3(-0.255f, 0.45f, 0), new Vector3(0.02f, 0.3f, 0.26f), white);
            }
            mb.RoundBox(new Vector3(-HalfW - 0.5f, 0.45f, 1.6f), new Vector3(0.55f, 0.9f, 0.8f), 0.08f, navy, 1);
            mb.Disc(new Vector3(-HalfW - 0.78f, 0.6f, 1.6f), 0.17f, 16, Vector3.left, white);
            mb.Box(new Vector3(-HalfW - 0.785f, 0.65f, 1.6f), new Vector3(0.01f, 0.12f, 0.02f), C("e8403a"));
        }

        /// <summary>The asphalt round the bay (x0..x1 along its whole depth, on to x2 along the street) and the arrows on it.</summary>
        public static void Apron(MB mb, float x0, float x1, float x2, float z0, float z1, float z2)
        {
            Color32 grey = C("4c4d57"), line = C("f4f2ec");
            mb.Box(new Vector3((x0 + x1) * 0.5f, 0.004f, (z0 + z2) * 0.5f), new Vector3(x1 - x0, 0.02f, z2 - z0), grey);
            mb.Box(new Vector3((x1 + x2) * 0.5f, 0.004f, (z0 + z1) * 0.5f), new Vector3(x2 - x1, 0.02f, z1 - z0), grey);
            void Arrow(float x, float z, float yaw)
            {
                mb.Push(new Vector3(x, 0.018f, z), Quaternion.Euler(0, yaw, 0));
                mb.Box(new Vector3(0, 0, -0.35f), new Vector3(0.22f, 0.006f, 1.1f), line);
                var tip = new[] { new Vector3(-0.5f, 0.004f, 0.15f), new Vector3(0, 0.004f, 0.95f), new Vector3(0.5f, 0.004f, 0.15f),
                    new Vector3(-0.5f, 0.004f, 0.15f) };
                mb.FlatFan(tip, new Vector3(0, 0.004f, 0.4f), line, line, Vector3.up);
                mb.Pop();
            }
            Arrow(0, -HalfL - 1.55f, 0);
            Arrow(0, HalfL + 2.4f, 0);
            Arrow(4.4f, HalfL + 7.2f, 90);
            Arrow(6.3f, 2.5f, 180);
            Arrow(6.3f, -5.5f, 180);
        }

        /// <summary>The whale on the roof: swimming to the left, in a shower cap, blowing suds.</summary>
        static void Whale(MB mb, Vector3 p)
        {
            Color32 blue = C("3a78d8"), belly = C("dff0fb"), deep = C("2c5fb4"), white = C("ffffff"), ink = C("16203a"), pink = C("ff7ab0");
            mb.Push(p);
            mb.Sphere(new Vector3(0, 0.78f, 0), new Vector3(1.5f, 0.82f, 0.8f), blue, 12, 22);
            mb.Sphere(new Vector3(-0.12f, 0.55f, 0), new Vector3(1.36f, 0.62f, 0.76f), belly, 10, 20);
            mb.Tube(new[] { new Vector3(1.1f, 0.85f, 0), new Vector3(1.75f, 1.0f, 0), new Vector3(2.2f, 1.4f, 0), new Vector3(2.35f, 1.75f, 0) },
                new[] { 0.52f, 0.3f, 0.17f, 0.12f }, 12, blue);
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Push(new Vector3(2.38f, 1.85f, s * 0.36f), Quaternion.Euler(s * 24f, s * -20f, 14f));
                mb.Sphere(Vector3.zero, new Vector3(0.24f, 0.08f, 0.5f), deep, 6, 12);
                mb.Pop();
                // flippers, eyes, rosy cheeks
                mb.Push(new Vector3(-0.2f, 0.4f, s * 0.78f), Quaternion.Euler(s * 38f, s * 18f, -18f));
                mb.Sphere(Vector3.zero, new Vector3(0.42f, 0.08f, 0.22f), deep, 6, 12);
                mb.Pop();
                mb.Sphere(new Vector3(-0.8f, 0.98f, s * 0.63f), new Vector3(0.2f, 0.24f, 0.11f), white, 8, 12);
                mb.Sphere(new Vector3(-0.84f, 0.96f, s * 0.71f), new Vector3(0.1f, 0.15f, 0.05f), ink, 6, 10);
                mb.Sphere(new Vector3(-0.88f, 1.03f, s * 0.75f), new Vector3(0.04f, 0.045f, 0.02f), white, 5, 8);
                mb.Sphere(new Vector3(-0.6f, 0.68f, s * 0.74f), new Vector3(0.13f, 0.07f, 0.03f), pink, 5, 10);
            }
            // a wide smile round the front
            var smile = new Vector3[13];
            var r = new float[13];
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 12f);
                smile[i] = new Vector3(-0.1f - Mathf.Cos(a) * 1.38f, 0.62f + 0.14f * Mathf.Abs(Mathf.Sin(a)), Mathf.Sin(a) * 0.77f);
                r[i] = 0.028f;
            }
            mb.Tube(smile, r, 6, ink);
            // the shower cap
            mb.Sphere(new Vector3(-0.35f, 1.42f, 0), new Vector3(0.66f, 0.42f, 0.58f), pink, 10, 18);
            mb.Push(new Vector3(-0.35f, 1.34f, 0), Quaternion.Euler(0, 0, 4f), new Vector3(1.12f, 1f, 1f));
            mb.Torus(Vector3.zero, 0.56f, 0.07f, 22, 6, C("ffd6e6"));
            mb.Pop();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, h = 0.25f + 0.6f * (i / 9f), k = Mathf.Sqrt(1 - h * h);
                mb.Sphere(new Vector3(-0.35f + Mathf.Cos(a) * k * 0.65f, 1.42f + h * 0.41f, Mathf.Sin(a) * k * 0.57f), 0.055f, white, 5, 8);
            }
            // suds from the blowhole
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.1f, h = i * 0.13f;
                mb.Sphere(new Vector3(0.45f + Mathf.Cos(a) * 0.12f * i * 0.5f, 1.62f + h, Mathf.Sin(a) * 0.12f * i * 0.5f), 0.1f + 0.022f * i,
                    i % 3 == 1 ? C("bfeefa") : white, 7, 10);
            }
            mb.Pop();
        }

        static Mesh gantry, brush;

        /// <summary>The frame that rolls along the bay: two legs and a bar over the top, with spray nozzles.</summary>
        public static Mesh Gantry()
        {
            if (gantry != null) return gantry;
            var mb = new MB();
            Color32 navy = C("1f3a6e"), steel = C("c4ccd4"), yellow = C("ffc93a");
            foreach (float s in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(s * 2.5f, 1.72f, 0), new Vector3(0.24f, 3.3f, 0.34f), 0.05f, navy, 1);
                mb.RoundBox(new Vector3(s * 2.5f, 0.16f, 0), new Vector3(0.3f, 0.24f, 0.7f), 0.06f, yellow, 1);
                for (int i = 0; i < 6; i++) mb.Cylinder(new Vector3(s * 2.36f, 0.5f + i * 0.4f, 0.12f), 0.05f, 0.035f, 0.02f, 8, steel);
            }
            mb.RoundBox(new Vector3(0, 3.42f, 0), new Vector3(5.2f, 0.22f, 0.36f), 0.05f, navy, 1);
            for (int i = -5; i <= 5; i++) mb.Box(new Vector3(i * 0.42f, 3.29f, 0.1f), new Vector3(0.06f, 0.06f, 0.06f), steel);
            gantry = mb.ToMesh("WashGantry");
            Object.DontDestroyOnLoad(gantry);
            return gantry;
        }

        /// <summary>A roll of bristles standing on the origin, 2.2 m long.</summary>
        public static Mesh Brush()
        {
            if (brush != null) return brush;
            var mb = new MB();
            const float R = 0.5f, L = 2.2f;
            var cols = new[] { C("ff5fa2"), C("38c4e4"), C("ff5fa2"), C("ffe25a") };
            mb.Cylinder(Vector3.zero, L, 0.09f, 0.09f, 10, C("c4ccd4"));
            for (int k = 0; k < 12; k++)
                for (int i = 0; i < 6; i++)
                {
                    mb.Push(new Vector3(0, (i + 0.5f) * L / 6f, 0), Quaternion.Euler(0, k * 30f + i * 11f, 0));
                    mb.Box(new Vector3(0, 0, R * 0.55f), new Vector3(0.1f, L / 6f * 0.9f, R * 0.9f), cols[(k + i) % 4]);
                    mb.Pop();
                }
            brush = mb.ToMesh("WashBrush");
            Object.DontDestroyOnLoad(brush);
            return brush;
        }
    }
}

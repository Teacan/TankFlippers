using UnityEngine;

namespace TF
{
    /// <summary>Town pieces: cars, storefronts, street furniture, the park, a gas station and the stores' fittings.
    /// Everything draws into a given MB with the origin on the ground; "front" is +z.</summary>
    public static class TownArt
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        static float Rf(System.Random r) => (float)r.NextDouble();

        public static readonly Color32[] CarColors =
        {
            Mats.C32("e84a4a"), Mats.C32("3a7ae0"), Mats.C32("f2c43a"), Mats.C32("f4f2ec"), Mats.C32("2e3440"), Mats.C32("4ab07a"),
            Mats.C32("ff8a3a"), Mats.C32("9a6ad8"), Mats.C32("7ac8e0"), Mats.C32("c8ccd4"), Mats.C32("8a2a3a"), Mats.C32("f08ab8")
        };

        // ------------------------------------------------------------------ cars
        /// <summary>A small car: 0 hatchback, 1 sedan, 2 pickup, 3 minivan. Origin on the ground, front +z.</summary>
        public static void Car(MB mb, Color32 body, int style, bool wheels = true)
        {
            Color32 glass = C("2a3a52"), glassHi = C("5a7a9a"), dark = C("26262e"), bumper = C("9aa0aa"), tyre = C("1c1c22");
            float L = style == 0 ? 3.7f : style == 1 ? 4.4f : style == 2 ? 5.0f : 4.6f, W = 1.74f;
            float bodyH = style == 3 ? 0.62f : 0.55f, y0 = 0.3f;
            mb.RoundBox(new Vector3(0, y0 + bodyH * 0.5f, 0), new Vector3(W, bodyH, L), 0.14f, body, 2);
            // cabin: z range and height per style
            float c0, c1, ch;
            if (style == 0)
            {
                c0 = -L * 0.5f + 0.25f;
                c1 = 0.55f;
                ch = 0.62f;
            }
            else if (style == 1)
            {
                c0 = -0.95f;
                c1 = 0.75f;
                ch = 0.55f;
            }
            else if (style == 2)
            {
                c0 = 0.05f;
                c1 = 1.25f;
                ch = 0.66f;
            }
            else
            {
                c0 = -L * 0.5f + 0.2f;
                c1 = 1.0f;
                ch = 0.78f;
            }
            float cy = y0 + bodyH + ch * 0.5f - 0.02f, cz = (c0 + c1) * 0.5f, cl = c1 - c0;
            mb.RoundBox(new Vector3(0, cy, cz), new Vector3(W - 0.16f, ch, cl), 0.16f, body, 2);
            // windows: sides, windscreen, rear
            foreach (var sd in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sd * (W * 0.5f - 0.075f), cy + 0.04f, cz), new Vector3(0.02f, ch * 0.62f, cl - 0.3f), glass);
                mb.Box(new Vector3(sd * (W * 0.5f - 0.07f), cy + 0.04f, cz), new Vector3(0.015f, ch * 0.62f, 0.06f), body); // B pillar
            }
            mb.Push(new Vector3(0, cy + 0.03f, c1 - 0.02f), Quaternion.Euler(-28, 0, 0));
            mb.Box(Vector3.zero, new Vector3(W - 0.36f, ch * 0.7f, 0.03f), glass);
            mb.Box(new Vector3(-0.35f, 0.08f, 0.018f), new Vector3(0.25f, 0.05f, 0.005f), glassHi);
            mb.Pop();
            mb.Push(new Vector3(0, cy + 0.03f, c0 + 0.02f), Quaternion.Euler(22, 0, 0));
            mb.Box(Vector3.zero, new Vector3(W - 0.4f, ch * 0.6f, 0.03f), glass);
            mb.Pop();
            if (style == 2)
            {
                // open load bed with a crate in it
                float b0 = -L * 0.5f + 0.1f, b1 = c0 - 0.08f;
                mb.Box(new Vector3(0, y0 + bodyH + 0.01f, (b0 + b1) * 0.5f), new Vector3(W - 0.2f, 0.03f, b1 - b0), Mats.Shade(body, 0.6f));
                foreach (var sd in new[] { -1f, 1f })
                    mb.Box(new Vector3(sd * (W * 0.5f - 0.05f), y0 + bodyH + 0.18f, (b0 + b1) * 0.5f), new Vector3(0.08f, 0.36f, b1 - b0),
                        body);
                mb.Box(new Vector3(0, y0 + bodyH + 0.18f, b0 + 0.04f), new Vector3(W - 0.1f, 0.36f, 0.08f), body);
                mb.Box(new Vector3(0.1f, y0 + bodyH + 0.22f, (b0 + b1) * 0.5f), new Vector3(0.7f, 0.42f, 0.6f), C("b08850"));
            }
            // lights, bumpers, grille, plate
            float fz = L * 0.5f, ly = y0 + bodyH * 0.62f;
            foreach (var sd in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(sd * (W * 0.5f - 0.28f), ly, fz - 0.01f), new Vector3(0.3f, 0.14f, 0.06f), 0.04f, G("fff6d8"), 1);
                mb.RoundBox(new Vector3(sd * (W * 0.5f - 0.24f), ly, -fz + 0.01f), new Vector3(0.26f, 0.12f, 0.06f), 0.03f, G("ff3a30"), 1);
                // mirrors
                mb.RoundBox(new Vector3(sd * (W * 0.5f + 0.06f), y0 + bodyH + 0.12f, c1 - 0.25f), new Vector3(0.12f, 0.1f, 0.16f), 0.03f,
                    body, 1);
                // door handles + seam
                mb.Box(new Vector3(sd * (W * 0.5f + 0.002f), y0 + bodyH * 0.72f, cz + 0.2f), new Vector3(0.02f, 0.04f, 0.16f), dark);
                mb.Box(new Vector3(sd * (W * 0.5f + 0.001f), y0 + bodyH * 0.5f, cz - 0.02f), new Vector3(0.006f, bodyH * 0.8f, 0.012f),
                    Mats.Shade(body, 0.75f));
            }
            mb.RoundBox(new Vector3(0, y0 + 0.1f, fz + 0.03f), new Vector3(W + 0.02f, 0.18f, 0.14f), 0.05f, bumper, 1);
            mb.RoundBox(new Vector3(0, y0 + 0.1f, -fz - 0.03f), new Vector3(W + 0.02f, 0.18f, 0.14f), 0.05f, bumper, 1);
            mb.Box(new Vector3(0, ly - 0.02f, fz + 0.005f), new Vector3(0.62f, 0.14f, 0.02f), dark);
            mb.Box(new Vector3(0, y0 + 0.24f, -fz - 0.02f), new Vector3(0.42f, 0.11f, 0.02f), C("f4f0e4"));
            if (wheels)
                foreach (var wz in new[] { L * 0.5f - 0.75f, -L * 0.5f + 0.75f })
                    foreach (var sd in new[] { -1f, 1f })
                    {
                        mb.Push(new Vector3(sd * (W * 0.5f - 0.12f), 0.32f, wz), Quaternion.Euler(0, 0, 90));
                        mb.Cylinder(new Vector3(0, -0.11f, 0), 0.22f, 0.32f, 0.32f, 14, tyre);
                        mb.Disc(new Vector3(0, sd * -0.112f, 0), 0.18f, 12, new Vector3(0, -sd, 0), C("b8bcc4"));
                        mb.Pop();
                    }
        }

        public static float CarLength(int style) => style == 0 ? 3.7f : style == 1 ? 4.4f : style == 2 ? 5.0f : 4.6f;

        // ------------------------------------------------------------------ buildings
        /// <summary>A closed shop or office building: front at z = 0 facing +z, body back to -d. Ground floor shop
        /// window + door + striped awning, upper floors with windows, flat roof with parapet and roof clutter.</summary>
        /// <returns>The height of the sign band (centre) over the awning.</returns>
        public static float Storefront(MB mb, System.Random r, float w, float d, int floors, Color32 wall, Color32 trim, Color32 awningA,
            bool shop = true, bool brick = false)
        {
            float gf = 3.4f, uf = 2.9f, h = gf + uf * (floors - 1);
            Color32 glass = C("34506c"), glassHi = C("7aa0c0"), dark = C("2a2c34"), wall2 = Mats.Shade(wall, 0.9f);
            mb.Box(new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, d), wall);
            mb.Box(new Vector3(0, 0.15f, -d * 0.5f), new Vector3(w + 0.1f, 0.3f, d + 0.1f), C("8c8579"));
            if (brick)
                for (float y = 0.45f; y < h - 0.2f; y += 0.26f)
                    mb.Box(new Vector3(0, y, 0.004f), new Vector3(w, 0.022f, 0.012f), Mats.Shade(wall, 0.82f));
            // corner pilasters and floor bands
            foreach (var sd in new[] { -1f, 1f })
                mb.Box(new Vector3(sd * (w * 0.5f - 0.15f), h * 0.5f, 0.03f), new Vector3(0.3f, h, 0.08f), trim);
            for (int f = 1; f < floors; f++) mb.Box(new Vector3(0, gf + uf * (f - 1) - 0.05f, 0.04f), new Vector3(w, 0.12f, 0.1f), trim);
            // cornice + parapet
            mb.Box(new Vector3(0, h + 0.05f, -d * 0.5f), new Vector3(w + 0.3f, 0.18f, d + 0.3f), trim);
            mb.Box(new Vector3(0, h + 0.4f, 0.0f), new Vector3(w + 0.3f, 0.6f, 0.2f), wall2);
            mb.Box(new Vector3(0, h + 0.4f, -d), new Vector3(w + 0.3f, 0.6f, 0.2f), wall2);
            foreach (var sd in new[] { -1f, 1f })
                mb.Box(new Vector3(sd * (w * 0.5f + 0.05f), h + 0.4f, -d * 0.5f), new Vector3(0.2f, 0.6f, d), wall2);
            mb.Box(new Vector3(0, h + 0.72f, 0.0f), new Vector3(w + 0.4f, 0.06f, 0.26f), trim);
            // roof clutter: AC units, a vent, sometimes a water tank
            int ac = 1 + r.Next(3);
            for (int i = 0; i < ac; i++)
            {
                var p = new Vector3((Rf(r) - 0.5f) * (w - 2f), h + 0.14f, -d * (0.3f + Rf(r) * 0.4f));
                mb.RoundBox(p + new Vector3(0, 0.35f, 0), new Vector3(1.0f, 0.7f, 0.8f), 0.05f, C("c8ccd0"), 1);
                mb.Cylinder(p + new Vector3(0, 0.71f, 0), 0.03f, 0.3f, 0.3f, 14, C("70747c"));
            }
            if (r.NextDouble() < 0.35)
            {
                var p = new Vector3((Rf(r) - 0.5f) * (w - 3f), h + 0.14f, -d * 0.7f);
                for (int k = 0; k < 4; k++)
                    mb.Box(p + new Vector3(k < 2 ? -0.5f : 0.5f, 0.6f, k % 2 == 0 ? -0.5f : 0.5f), new Vector3(0.08f, 1.2f, 0.08f),
                        C("6a5a4a"));
                mb.Cylinder(p + new Vector3(0, 1.2f, 0), 1.4f, 0.75f, 0.75f, 14, C("8a6a4a"));
                mb.Cone(p + new Vector3(0, 2.6f, 0), 0.5f, 0.8f, 14, C("5a4a3a"));
            }
            // ground floor
            float doorX = shop ? w * 0.28f : 0f;
            if (shop)
            {
                float wx0 = -w * 0.5f + 0.45f, wx1 = doorX - 0.8f;
                mb.Box(new Vector3((wx0 + wx1) * 0.5f, 1.55f, 0.03f), new Vector3(wx1 - wx0 + 0.16f, 2.3f, 0.06f), trim);
                mb.Box(new Vector3((wx0 + wx1) * 0.5f, 1.55f, 0.06f), new Vector3(wx1 - wx0, 2.1f, 0.03f), glass);
                for (float x = wx0 + 1.6f; x < wx1 - 0.3f; x += 1.6f)
                    mb.Box(new Vector3(x, 1.55f, 0.08f), new Vector3(0.06f, 2.1f, 0.03f), trim);
                mb.Box(new Vector3(wx0 + 0.7f, 2.2f, 0.082f), new Vector3(0.5f, 0.06f, 0.005f), glassHi);
                mb.Box(new Vector3(wx0 + 0.55f, 2.05f, 0.082f), new Vector3(0.3f, 0.05f, 0.005f), glassHi);
                // some goods behind the glass
                for (float x = wx0 + 0.5f; x < wx1 - 0.3f; x += 0.7f)
                {
                    Color32 gc = CarColors[r.Next(CarColors.Length)];
                    mb.Box(new Vector3(x, 0.75f + Rf(r) * 0.25f, -0.25f), new Vector3(0.36f, 0.4f + Rf(r) * 0.3f, 0.3f), gc);
                }
                mb.Box(new Vector3((wx0 + wx1) * 0.5f, 0.55f, -0.3f), new Vector3(wx1 - wx0, 0.04f, 0.5f), C("d8d0c0"));
                // right-hand window
                float rx0 = doorX + 0.8f, rx1 = w * 0.5f - 0.45f;
                if (rx1 - rx0 > 0.6f)
                {
                    mb.Box(new Vector3((rx0 + rx1) * 0.5f, 1.55f, 0.03f), new Vector3(rx1 - rx0 + 0.16f, 2.3f, 0.06f), trim);
                    mb.Box(new Vector3((rx0 + rx1) * 0.5f, 1.55f, 0.06f), new Vector3(rx1 - rx0, 2.1f, 0.03f), glass);
                }
                // glass door with a push bar
                mb.Box(new Vector3(doorX, 1.15f, 0.03f), new Vector3(1.3f, 2.4f, 0.06f), trim);
                mb.Box(new Vector3(doorX, 1.1f, 0.06f), new Vector3(1.06f, 2.2f, 0.03f), Mats.Shade(glass, 0.85f));
                mb.Box(new Vector3(doorX, 1.05f, 0.09f), new Vector3(0.8f, 0.05f, 0.04f), C("c8ccd4"));
                mb.Box(new Vector3(doorX, 0.03f, 0.45f), new Vector3(1.6f, 0.06f, 0.9f), C("b8b2a8"));
                // awning
                if (awningA.a > 0)
                {
                    Color32 awB = C("f8f4ec");
                    int n = Mathf.Max(4, Mathf.RoundToInt(w / 0.55f));
                    float aw = w - 0.4f, sw = aw / n;
                    for (int i = 0; i < n; i++)
                    {
                        mb.Push(new Vector3(-aw * 0.5f + sw * (i + 0.5f), 2.95f, 0.55f), Quaternion.Euler(24, 0, 0));
                        mb.Box(Vector3.zero, new Vector3(sw, 0.05f, 1.25f), i % 2 == 0 ? awningA : awB);
                        mb.Pop();
                        mb.Box(new Vector3(-aw * 0.5f + sw * (i + 0.5f), 2.58f, 1.12f), new Vector3(sw, 0.22f, 0.03f), i % 2 == 0 ? awningA
                            : awB);
                    }
                }
            }
            else
            {
                // residential entrance: canopy + door, windows either side
                mb.Box(new Vector3(0, 1.15f, 0.03f), new Vector3(1.4f, 2.4f, 0.06f), trim);
                mb.Box(new Vector3(0, 1.1f, 0.06f), new Vector3(1.1f, 2.2f, 0.03f), C("4a5a6a"));
                mb.Box(new Vector3(0, 2.55f, 0.5f), new Vector3(2.0f, 0.1f, 1.0f), trim);
                mb.Box(new Vector3(0, 0.03f, 0.5f), new Vector3(2.0f, 0.06f, 1.0f), C("b8b2a8"));
                for (float x = -w * 0.5f + 1.4f; x < w * 0.5f - 1f; x += 2.2f)
                {
                    if (Mathf.Abs(x) < 1.6f) continue;
                    Window(mb, new Vector3(x, 1.6f, 0), trim, glass, glassHi);
                }
            }
            // upper floors
            for (int f = 1; f < floors; f++)
            {
                float y = gf + uf * (f - 1) + 1.45f;
                for (float x = -w * 0.5f + 1.3f; x < w * 0.5f - 0.9f; x += 2.1f)
                {
                    Window(mb, new Vector3(x, y, 0), trim, glass, glassHi);
                    if (!shop && f >= 1 && r.NextDouble() < 0.3)
                    {
                        // a little balcony with a plant
                        mb.Box(new Vector3(x, y - 0.72f, 0.4f), new Vector3(1.3f, 0.08f, 0.8f), trim);
                        mb.Box(new Vector3(x, y - 0.45f, 0.78f), new Vector3(1.3f, 0.5f, 0.04f), dark);
                        mb.Sphere(new Vector3(x + 0.4f, y - 0.5f, 0.5f), 0.22f, C("5fb84a"), 5, 7);
                    }
                }
            }
            // side windows
            foreach (var sd in new[] { -1f, 1f })
                for (int f = 0; f < floors; f++)
                    for (float z = -1.6f; z > -d + 1f; z -= 2.6f)
                    {
                        float y = f == 0 ? 1.7f : gf + uf * (f - 1) + 1.45f;
                        mb.Box(new Vector3(sd * (w * 0.5f + 0.02f), y, z), new Vector3(0.05f, 1.15f, 0.95f), trim);
                        mb.Box(new Vector3(sd * (w * 0.5f + 0.04f), y, z), new Vector3(0.03f, 0.97f, 0.77f), glass);
                    }
            return shop ? 3.55f : h - 0.5f;
        }

        static void Window(MB mb, Vector3 c, Color32 trim, Color32 glass, Color32 glassHi)
        {
            mb.Box(c + new Vector3(0, 0, 0.03f), new Vector3(1.05f, 1.3f, 0.06f), trim);
            mb.Box(c + new Vector3(0, 0, 0.06f), new Vector3(0.86f, 1.1f, 0.03f), glass);
            mb.Box(c + new Vector3(0, 0, 0.08f), new Vector3(0.05f, 1.1f, 0.02f), trim);
            mb.Box(c + new Vector3(-0.2f, 0.32f, 0.081f), new Vector3(0.22f, 0.04f, 0.005f), glassHi);
            mb.Box(c + new Vector3(0, -0.7f, 0.1f), new Vector3(1.18f, 0.07f, 0.16f), trim);
        }

        // ------------------------------------------------------------------ street furniture
        public static void Hydrant(MB mb, Vector3 p)
        {
            Color32 red = C("e8403a"), cap = C("c8302a");
            mb.Cylinder(p, 0.08f, 0.16f, 0.16f, 12, cap);
            mb.Cylinder(p + new Vector3(0, 0.08f, 0), 0.5f, 0.12f, 0.12f, 12, red);
            mb.Sphere(p + new Vector3(0, 0.6f, 0), new Vector3(0.13f, 0.1f, 0.13f), cap, 6, 10);
            mb.Cylinder(p + new Vector3(0, 0.68f, 0), 0.06f, 0.04f, 0.03f, 8, cap);
            foreach (var sd in new[] { -1f, 1f })
            {
                mb.Push(p + new Vector3(sd * 0.12f, 0.4f, 0), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(Vector3.zero, 0.08f * sd, 0.05f, 0.05f, 8, cap);
                mb.Pop();
            }
            mb.Cylinder(p + new Vector3(0, 0.36f, 0.1f), 0.08f, 0.065f, 0.065f, 8, cap);
        }

        public static void Bollard(MB mb, Vector3 p)
        {
            mb.Cylinder(p, 0.9f, 0.09f, 0.09f, 10, C("3a3e46"));
            mb.Cylinder(p + new Vector3(0, 0.7f, 0), 0.08f, 0.095f, 0.095f, 10, C("ffd040"));
            mb.Sphere(p + new Vector3(0, 0.9f, 0), 0.09f, C("3a3e46"), 5, 8);
        }

        /// <summary>A pole with a sign: 0 round speed limit, 1 triangle warning, 2 parking, 3 fish crossing (!).</summary>
        public static void RoadSign(MB mb, Vector3 p, float yaw, int kind)
        {
            mb.Push(p, Quaternion.Euler(0, yaw, 0));
            mb.Cylinder(Vector3.zero, 2.3f, 0.04f, 0.04f, 8, C("a8acb4"));
            var c = new Vector3(0, 2.2f, 0.05f);
            if (kind == 0)
            {
                mb.Disc(c + new Vector3(0, 0, 0.01f), 0.32f, 20, Vector3.forward, C("e8403a"));
                mb.Disc(c + new Vector3(0, 0, 0.02f), 0.25f, 20, Vector3.forward, C("ffffff"));
                mb.Box(c + new Vector3(-0.07f, 0, 0.03f), new Vector3(0.05f, 0.22f, 0.005f), C("1a1a1a"));
                mb.Box(c + new Vector3(0.07f, 0, 0.03f), new Vector3(0.12f, 0.18f, 0.005f), C("1a1a1a"));
                mb.Box(c + new Vector3(0.07f, 0, 0.032f), new Vector3(0.05f, 0.12f, 0.005f), C("ffffff"));
            }
            else if (kind == 1 || kind == 3)
            {
                var a = c + new Vector3(0, 0.33f, 0.01f);
                var b = c + new Vector3(-0.34f, -0.25f, 0.01f);
                var d = c + new Vector3(0.34f, -0.25f, 0.01f);
                mb.FlatFan(new[] { a, d, b, a }, (a + b + d) / 3f, C("e8403a"), C("e8403a"), Vector3.forward);
                var s = 0.72f;
                var m = (a + b + d) / 3f + new Vector3(0, 0, 0.01f);
                mb.FlatFan(new[] { m + (a - m) * s, m + (d - m) * s, m + (b - m) * s, m + (a - m) * s }, m, C("ffffff"), C("ffffff"),
                    Vector3.forward);
                if (kind == 3)
                {
                    // a fish crossing the road
                    mb.Sphere(m + new Vector3(0.0f, -0.04f, 0.012f), new Vector3(0.12f, 0.06f, 0.01f), C("1a1a1a"), 4, 8);
                    var t0 = m + new Vector3(0.1f, -0.04f, 0.012f);
                    mb.FlatFan(new[] { t0, t0 + new Vector3(0.08f, 0.06f, 0), t0 + new Vector3(0.08f, -0.06f, 0), t0 },
                        t0 + new Vector3(0.05f, 0, 0), C("1a1a1a"), C("1a1a1a"), Vector3.forward);
                }
                else mb.Box(m + new Vector3(0, -0.02f, 0.01f), new Vector3(0.04f, 0.16f, 0.005f), C("1a1a1a"));
            }
            else
            {
                mb.RoundBox(c, new Vector3(0.5f, 0.5f, 0.03f), 0.04f, C("2a6ae0"), 1);
                mb.Box(c + new Vector3(-0.04f, 0, 0.02f), new Vector3(0.06f, 0.32f, 0.005f), C("ffffff"));
                mb.Box(c + new Vector3(0.04f, 0.09f, 0.02f), new Vector3(0.14f, 0.14f, 0.005f), C("ffffff"));
                mb.Box(c + new Vector3(0.04f, 0.09f, 0.022f), new Vector3(0.06f, 0.06f, 0.005f), C("2a6ae0"));
            }
            mb.Pop();
        }

        public static void BusStop(MB mb, Vector3 p, float yaw)
        {
            mb.Push(p, Quaternion.Euler(0, yaw, 0));
            Color32 frame = C("3a4a5a"), glass = C("a8d0e8");
            foreach (var x in new[] { -1.6f, 1.6f })
            {
                mb.Box(new Vector3(x, 1.2f, -0.6f), new Vector3(0.08f, 2.4f, 0.08f), frame);
                mb.Box(new Vector3(x, 1.2f, 0.5f), new Vector3(0.08f, 2.4f, 0.08f), frame);
            }
            mb.Box(new Vector3(0, 2.45f, 0), new Vector3(3.5f, 0.1f, 1.4f), frame);
            mb.Box(new Vector3(0, 1.3f, -0.62f), new Vector3(3.2f, 1.9f, 0.03f), glass);
            mb.Box(new Vector3(-1.62f, 1.3f, 0), new Vector3(0.03f, 1.9f, 1.1f), glass);
            mb.Box(new Vector3(0, 0.45f, -0.4f), new Vector3(2.6f, 0.06f, 0.35f), C("b08050"));
            mb.Box(new Vector3(1.0f, 1.4f, -0.6f), new Vector3(0.7f, 1.0f, 0.03f), C("ffd040"));
            mb.Box(new Vector3(1.0f, 1.4f, -0.58f), new Vector3(0.55f, 0.75f, 0.01f), C("2fb8d8"));
            mb.Cylinder(new Vector3(2.1f, 0, 0.3f), 2.8f, 0.04f, 0.04f, 8, C("a8acb4"));
            mb.Disc(new Vector3(2.1f, 2.75f, 0.33f), 0.28f, 18, Vector3.forward, C("2fb860"));
            mb.Disc(new Vector3(2.1f, 2.75f, 0.34f), 0.2f, 18, Vector3.forward, C("ffffff"));
            mb.Box(new Vector3(2.1f, 2.75f, 0.35f), new Vector3(0.18f, 0.14f, 0.005f), C("2fb860"));
            mb.Pop();
        }

        public static void BikeRack(MB mb, Vector3 p, float yaw, System.Random r)
        {
            mb.Push(p, Quaternion.Euler(0, yaw, 0));
            Color32 steel = C("a8acb4");
            for (int i = 0; i < 4; i++)
            {
                mb.Push(new Vector3(-0.9f + i * 0.6f, 0.0f, 0), Quaternion.Euler(-90, 90, 0));   // an upright hoop along z
                mb.Torus(Vector3.zero, 0.4f, 0.025f, 14, 4, steel, 0.5f);
                mb.Pop();
            }
            for (int b = 0; b < 2; b++)
            {
                if (r.NextDouble() < 0.3) continue;
                float x = -0.6f + b * 1.2f;
                Color32 fc = CarColors[r.Next(CarColors.Length)];
                foreach (var z in new[] { -0.5f, 0.5f })
                {
                    mb.Push(new Vector3(x + 0.08f, 0.33f, z), Quaternion.Euler(0, 0, 90));
                    mb.Torus(Vector3.zero, 0.31f, 0.025f, 16, 4, C("26262e"));
                    mb.Pop();
                }
                HouseArt.Beam(mb, new Vector3(x + 0.08f, 0.33f, -0.5f), new Vector3(x + 0.08f, 0.75f, 0.2f), 0.04f, 0.04f, fc);
                HouseArt.Beam(mb, new Vector3(x + 0.08f, 0.33f, 0.5f), new Vector3(x + 0.08f, 0.75f, 0.2f), 0.04f, 0.04f, fc);
                HouseArt.Beam(mb, new Vector3(x + 0.08f, 0.75f, 0.2f), new Vector3(x + 0.08f, 0.8f, -0.25f), 0.04f, 0.04f, fc);
                mb.Box(new Vector3(x + 0.08f, 0.85f, -0.3f), new Vector3(0.1f, 0.05f, 0.22f), C("26262e"));
                mb.Box(new Vector3(x + 0.08f, 0.95f, 0.38f), new Vector3(0.5f, 0.03f, 0.03f), C("26262e"));
            }
            mb.Pop();
        }

        public static void Flowers(MB mb, Vector3 c, Vector2 size, System.Random r)
        {
            mb.Box(c + new Vector3(0, 0.12f, 0), new Vector3(size.x, 0.24f, size.y), C("8a8478"));
            mb.Box(c + new Vector3(0, 0.25f, 0), new Vector3(size.x - 0.12f, 0.02f, size.y - 0.12f), C("5a4030"));
            r = new System.Random(r.Next());
            if (NatureArt.FlowerPatch(mb, r, c + new Vector3(0, 0.26f, 0), size.x - 0.3f, size.y - 0.3f, 6f)) return;
            Color32[] fl = { C("ff5a7a"), C("ffd040"), C("ffffff"), C("b07aff"), C("ff8a3a") };
            int n = Mathf.RoundToInt(size.x * size.y * 9);
            for (int i = 0; i < n; i++)
            {
                var p = c + new Vector3((Rf(r) - 0.5f) * (size.x - 0.2f), 0.28f, (Rf(r) - 0.5f) * (size.y - 0.2f));
                mb.Sphere(p + new Vector3(0, 0.08f, 0), 0.1f, C("4a9a3a"), 4, 6);
                mb.Sphere(p + new Vector3(0, 0.2f, 0), 0.055f, fl[r.Next(fl.Length)], 4, 6);
            }
        }

        /// <summary>A three-tier fountain (water as flat glowing-blue discs; TownView adds the spray).</summary>
        public static void Fountain(MB mb, Vector3 c)
        {
            Color32 stone = C("d8d0c0"), stoneD = C("b8b0a0"), water = C("5ac0e8");
            mb.Cylinder(c, 0.5f, 3.2f, 3.2f, 32, stone);
            mb.Cylinder(c + new Vector3(0, 0.5f, 0), 0.08f, 3.3f, 3.3f, 32, stoneD);
            mb.Cylinder(c + new Vector3(0, 0.05f, 0), 0.42f, 2.95f, 2.95f, 32, water, true);
            mb.Cylinder(c, 1.4f, 0.45f, 0.35f, 16, stone);
            mb.Cylinder(c + new Vector3(0, 1.4f, 0), 0.25f, 1.4f, 1.5f, 24, stone);
            mb.Cylinder(c + new Vector3(0, 1.45f, 0), 0.22f, 1.3f, 1.3f, 24, water);
            mb.Cylinder(c + new Vector3(0, 1.65f, 0), 1.0f, 0.25f, 0.2f, 12, stone);
            mb.Cylinder(c + new Vector3(0, 2.65f, 0), 0.18f, 0.7f, 0.8f, 18, stone);
            mb.Cylinder(c + new Vector3(0, 2.7f, 0), 0.14f, 0.62f, 0.62f, 18, water);
            // a fish on top, spitting water
            FishStatue(mb, c + new Vector3(0, 2.83f, 0), 0.55f, C("ff8a3a"));
        }

        /// <summary>A chunky cartoon fish standing on its tail fin (the town mascot).</summary>
        public static void FishStatue(MB mb, Vector3 p, float s, Color32 body)
        {
            Color32 fin = Mats.Shade(body, 0.85f), eye = C("ffffff"), pupil = C("1a1a22");
            mb.Push(p, Quaternion.identity, Vector3.one * s);
            mb.Sphere(new Vector3(0, 1.25f, 0), new Vector3(0.48f, 0.95f, 0.58f), body, 10, 14);
            mb.Cone(new Vector3(0, 0.3f, 0), 0.5f, 0.32f, 10, fin);
            mb.FlatFan(new[] { new Vector3(0, 0.35f, 0), new Vector3(0, 0.0f, 0.42f), new Vector3(0, 0.12f, 0),
                new Vector3(0, 0.0f, -0.42f), new Vector3(0, 0.35f, 0) },
                new Vector3(0, 0.12f, 0), fin, fin, Vector3.right);
            foreach (var sd in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(sd * 0.36f, 1.75f, 0.28f), 0.17f, eye, 6, 8);
                mb.Sphere(new Vector3(sd * 0.44f, 1.77f, 0.33f), 0.08f, pupil, 5, 6);
                mb.Push(new Vector3(sd * 0.45f, 1.15f, 0.05f), Quaternion.Euler(0, 0, sd * 40));
                mb.Sphere(Vector3.zero, new Vector3(0.08f, 0.28f, 0.2f), fin, 5, 8);
                mb.Pop();
            }
            mb.Torus(new Vector3(0, 2.15f, 0.0f), 0.16f, 0.06f, 12, 6, C("ff5a5a"));
            mb.Sphere(new Vector3(0, 1.4f, -0.56f), new Vector3(0.05f, 0.5f, 0.18f), fin, 5, 8);
            mb.Pop();
        }

        public static void Playground(MB mb, Vector3 p, float yaw)
        {
            mb.Push(p, Quaternion.Euler(0, yaw, 0));
            Color32 red = C("e8503a"), blue = C("3a8ae0"), yellow = C("ffd040"), wood = C("b08050"), sand = C("e8d8a8");
            mb.Box(new Vector3(0, 0.01f, 0), new Vector3(9f, 0.04f, 6f), sand);
            // slide tower
            foreach (var x in new[] { -3.6f, -2.4f }) foreach (var z in new[] { -1.0f, 0.2f })
                mb.Box(new Vector3(x, 1.1f, z), new Vector3(0.12f, 2.2f, 0.12f), wood);
            mb.Box(new Vector3(-3.0f, 1.3f, -0.4f), new Vector3(1.4f, 0.08f, 1.4f), wood);
            mb.Cone(new Vector3(-3.0f, 2.2f, -0.4f), 0.8f, 1.0f, 4, red);
            mb.Push(new Vector3(-1.4f, 0.75f, -0.4f), Quaternion.Euler(0, 0, -32));
            mb.Box(Vector3.zero, new Vector3(2.4f, 0.05f, 0.7f), yellow);
            foreach (var z in new[] { -0.36f, 0.36f }) mb.Box(new Vector3(0, 0.12f, z), new Vector3(2.4f, 0.22f, 0.05f), yellow);
            mb.Pop();
            for (int i = 0; i < 6; i++) mb.Box(new Vector3(-3.0f, 0.2f + i * 0.2f, 0.45f), new Vector3(0.6f, 0.04f, 0.06f), blue);
            // swings
            Color32 iron = C("5a6a7a");
            HouseArt.Beam(mb, new Vector3(1.2f, 0, -1.2f), new Vector3(1.6f, 2.3f, -1.2f), 0.08f, 0.08f, iron);
            HouseArt.Beam(mb, new Vector3(2.0f, 0, -1.2f), new Vector3(1.6f, 2.3f, -1.2f), 0.08f, 0.08f, iron);
            HouseArt.Beam(mb, new Vector3(1.2f, 0, 1.6f), new Vector3(1.6f, 2.3f, 1.6f), 0.08f, 0.08f, iron);
            HouseArt.Beam(mb, new Vector3(2.0f, 0, 1.6f), new Vector3(1.6f, 2.3f, 1.6f), 0.08f, 0.08f, iron);
            mb.Box(new Vector3(1.6f, 2.3f, 0.2f), new Vector3(0.1f, 0.1f, 2.9f), iron);
            foreach (var z in new[] { -0.4f, 0.8f })
            {
                foreach (var dz in new[] { -0.2f, 0.2f })
                    mb.Box(new Vector3(1.6f, 1.6f, z + dz), new Vector3(0.02f, 1.4f, 0.02f), C("a8acb4"));
                mb.Box(new Vector3(1.6f, 0.9f, z), new Vector3(0.3f, 0.05f, 0.5f), red);
            }
            // spring rider
            mb.Cylinder(new Vector3(3.4f, 0, 1.8f), 0.4f, 0.06f, 0.06f, 8, C("c8c8c8"));
            FishStatue(mb, new Vector3(3.4f, 0.35f, 1.8f), 0.32f, C("3ac0e0"));
            mb.Pop();
        }

        public static void GasStation(MB mb, Vector3 p)
        {
            Color32 white = C("f4f2ec"), red = C("e8403a"), pole = C("a8acb4"), dark = C("2a2c34");
            mb.Push(p);
            mb.Box(new Vector3(0, 0.02f, 0), new Vector3(14f, 0.04f, 10f), C("c8c4bc"));
            foreach (var x in new[] { -4.5f, 4.5f }) foreach (var z in new[] { -2.5f, 2.5f })
                mb.Box(new Vector3(x, 2.4f, z), new Vector3(0.35f, 4.8f, 0.35f), white);
            mb.Box(new Vector3(0, 4.9f, 0), new Vector3(11.5f, 0.5f, 7.5f), white);
            mb.Box(new Vector3(0, 4.78f, 0), new Vector3(11.6f, 0.22f, 7.6f), red);
            for (int i = -1; i <= 1; i += 2)
            {
                var pz = new Vector3(0, 0, i * 1.6f);
                mb.Box(pz + new Vector3(0, 0.1f, 0), new Vector3(6f, 0.2f, 0.9f), C("b8b2a8"));
                foreach (var x in new[] { -1.8f, 1.8f })
                {
                    mb.RoundBox(pz + new Vector3(x, 0.95f, 0), new Vector3(0.7f, 1.5f, 0.5f), 0.06f, white, 1);
                    mb.Box(pz + new Vector3(x, 1.35f, 0.26f), new Vector3(0.5f, 0.3f, 0.02f), dark);
                    mb.Box(pz + new Vector3(x, 1.38f, 0.27f), new Vector3(0.4f, 0.12f, 0.01f), G("8cff5a"));
                    mb.Box(pz + new Vector3(x, 1.7f, 0), new Vector3(0.72f, 0.12f, 0.52f), red);
                    mb.Box(pz + new Vector3(x + 0.38f, 0.9f, 0), new Vector3(0.08f, 0.35f, 0.1f), dark);
                }
            }
            mb.Pop();
            // price sign pole
            mb.Box(p + new Vector3(6.2f, 2.8f, 4.0f), new Vector3(0.25f, 5.6f, 0.25f), pole);
            mb.RoundBox(p + new Vector3(6.2f, 5.6f, 4.0f), new Vector3(1.8f, 2.2f, 0.3f), 0.08f, red, 1);
            for (int i = 0; i < 3; i++)
                mb.Box(p + new Vector3(6.2f, 5.1f + i * 0.45f, 4.16f), new Vector3(1.4f, 0.32f, 0.02f), G("ffe080"));
        }

        /// <summary>White parking-bay lines: a row of bays along x between x0 and x1, opening towards +z at z.</summary>
        public static void ParkingBays(MB mb, float x0, float x1, float z, float depth, float bay = 2.7f)
        {
            Color32 line = C("f4f2ec");
            for (float x = x0; x <= x1 + 0.01f; x += bay)
                mb.Box(new Vector3(x, 0.012f, z - depth * 0.5f), new Vector3(0.1f, 0.01f, depth), line);
            mb.Box(new Vector3((x0 + x1) * 0.5f, 0.012f, z - depth), new Vector3(x1 - x0, 0.01f, 0.1f), line);
        }

        public static void Billboard(MB mb, Vector3 p, float yaw, Color32 bg, Color32 accent)
        {
            mb.Push(p, Quaternion.Euler(0, yaw, 0));
            foreach (var x in new[] { -2.4f, 2.4f }) mb.Box(new Vector3(x, 2.5f, -0.1f), new Vector3(0.25f, 5f, 0.25f), C("5a5e66"));
            mb.Box(new Vector3(0, 5.5f, 0), new Vector3(7.2f, 3.4f, 0.2f), C("e8e4dc"));
            mb.Box(new Vector3(0, 5.5f, 0.11f), new Vector3(6.9f, 3.1f, 0.02f), bg);
            mb.Sphere(new Vector3(-1.8f, 5.4f, 0.14f), new Vector3(1.2f, 0.75f, 0.05f), accent, 6, 12);
            mb.Box(new Vector3(-0.5f, 5.4f, 0.14f), new Vector3(0.6f, 0.9f, 0.04f), accent);
            mb.Box(new Vector3(0, 3.85f, 0.4f), new Vector3(7f, 0.08f, 0.8f), C("5a5e66"));
            mb.Pop();
        }

        // ------------------------------------------------------------------ store fittings
        /// <summary>A metal wall shelf / gondola side: `levels` boards, front at +z, origin bottom centre.</summary>
        public static void StoreShelf(MB mb, float w, float h, float d, int levels, Color32 frame, Color32 board, bool back = true)
        {
            foreach (var x in new[] { -w * 0.5f + 0.03f, w * 0.5f - 0.03f })
                mb.Box(new Vector3(x, h * 0.5f, 0), new Vector3(0.06f, h, d), frame);
            if (back) mb.Box(new Vector3(0, h * 0.5f, -d * 0.5f + 0.015f), new Vector3(w, h, 0.03f), Mats.Shade(board, 0.85f));
            for (int i = 0; i < levels; i++)
            {
                float y = 0.12f + i * (h - 0.2f) / levels;
                mb.Box(new Vector3(0, y, 0), new Vector3(w - 0.08f, 0.04f, d), board);
                mb.Box(new Vector3(0, y - 0.02f, d * 0.5f), new Vector3(w - 0.08f, 0.07f, 0.02f), C("f4f0e4"));
            }
            mb.Box(new Vector3(0, h + 0.02f, 0), new Vector3(w, 0.04f, d), frame);
        }

        public static float ShelfY(float h, int levels, int i) => 0.12f + i * (h - 0.2f) / levels + 0.02f;

        /// <summary>A product box with a colour band (tools have no model of their own).</summary>
        public static void ProductBox(MB mb, Vector3 size, Color32 c, Color32 band)
        {
            mb.RoundBox(new Vector3(0, size.y * 0.5f, 0), size, 0.015f, c, 1);
            mb.Box(new Vector3(0, size.y * 0.55f, size.z * 0.5f + 0.003f), new Vector3(size.x * 0.9f, size.y * 0.3f, 0.004f), band);
            mb.Box(new Vector3(0, size.y * 0.55f, size.z * 0.5f + 0.005f), new Vector3(size.x * 0.5f, size.y * 0.1f, 0.004f), C("ffffff"));
        }

        public static void Pegboard(MB mb, float w, float h, Color32 board)
        {
            mb.Box(new Vector3(0, h * 0.5f + 0.5f, 0), new Vector3(w, h, 0.03f), board);
            for (float x = -w * 0.5f + 0.1f; x < w * 0.5f; x += 0.1f)
                for (float y = 0.6f; y < h + 0.45f; y += 0.1f)
                    mb.Box(new Vector3(x, y, 0.016f), new Vector3(0.012f, 0.012f, 0.002f), Mats.Shade(board, 0.7f));
        }

        /// <summary>A wall of TVs showing glowing nonsense (electronics store).</summary>
        public static void TvWall(MB mb, int nx, int ny, System.Random r)
        {
            Color32[] scr = { G("40c0ff"), G("ff6a3a"), G("8cff5a"), G("ff4fa0"), G("ffd040"), G("9a7aff") };
            for (int x = 0; x < nx; x++)
                for (int y = 0; y < ny; y++)
                {
                    var c = new Vector3((x - (nx - 1) * 0.5f) * 1.25f, 1.1f + y * 0.82f, 0);
                    mb.RoundBox(c, new Vector3(1.15f, 0.72f, 0.08f), 0.03f, C("1a1a22"), 1);
                    mb.Box(c + new Vector3(0, 0, 0.042f), new Vector3(1.03f, 0.6f, 0.005f), scr[r.Next(scr.Length)]);
                    mb.Sphere(c + new Vector3((Rf(r) - 0.5f) * 0.6f, (Rf(r) - 0.5f) * 0.2f, 0.048f), new Vector3(0.18f, 0.1f, 0.005f),
                        G("ffffff"), 4, 8);
                }
        }

        /// <summary>A rack of glass sheets leaning in an A-frame (tank workshop).</summary>
        public static void GlassRack(MB mb, int sheets)
        {
            Color32 steel = C("5a6a7a"), glass = C("bfe6f0"), edge = C("8ac8d8");
            mb.Box(new Vector3(0, 0.08f, 0), new Vector3(3.0f, 0.16f, 1.3f), steel);
            foreach (var x in new[] { -1.4f, 1.4f })
            {
                HouseArt.Beam(mb, new Vector3(x, 0.16f, -0.55f), new Vector3(x, 1.9f, 0), 0.08f, 0.08f, steel);
                HouseArt.Beam(mb, new Vector3(x, 0.16f, 0.55f), new Vector3(x, 1.9f, 0), 0.08f, 0.08f, steel);
            }
            mb.Box(new Vector3(0, 1.9f, 0), new Vector3(2.9f, 0.08f, 0.08f), steel);
            for (int i = 0; i < sheets; i++)
            {
                float sd = i % 2 == 0 ? 1f : -1f, k = i / 2;
                mb.Push(new Vector3(0, 0.95f, sd * (0.12f + k * 0.07f)), Quaternion.Euler(sd * -14f, 0, 0));
                mb.Box(Vector3.zero, new Vector3(2.4f - k * 0.2f, 1.5f - k * 0.1f, 0.012f), glass);
                mb.Box(new Vector3(0, 0.75f - k * 0.05f, 0), new Vector3(2.4f - k * 0.2f, 0.02f, 0.016f), edge);
                mb.Pop();
            }
        }

        public static void CuttingTable(MB mb)
        {
            Color32 steel = C("6a7a8a"), felt = C("2f6a5a"), glass = C("bfe6f0");
            mb.Box(new Vector3(0, 0.88f, 0), new Vector3(3.2f, 0.08f, 1.8f), steel);
            mb.Box(new Vector3(0, 0.93f, 0), new Vector3(3.1f, 0.02f, 1.7f), felt);
            foreach (var x in new[] { -1.5f, 1.5f }) foreach (var z in new[] { -0.8f, 0.8f })
                mb.Box(new Vector3(x, 0.44f, z), new Vector3(0.08f, 0.88f, 0.08f), steel);
            mb.Box(new Vector3(0.2f, 0.95f, 0.1f), new Vector3(1.6f, 0.01f, 1.0f), glass);
            // cutting bridge with the wheel head
            mb.Box(new Vector3(-0.4f, 1.05f, 0), new Vector3(0.08f, 0.12f, 1.9f), C("ffd040"));
            mb.RoundBox(new Vector3(-0.4f, 1.15f, 0.3f), new Vector3(0.18f, 0.14f, 0.18f), 0.03f, C("e8503a"), 1);
            // silicone tubes and a caulking gun
            for (int i = 0; i < 3; i++) mb.Cylinder(new Vector3(1.2f, 0.96f, -0.6f + i * 0.08f), 0.03f, 0.025f, 0.025f, 8, C("f4f0e4"));
            mb.Box(new Vector3(1.0f, 0.98f, 0.55f), new Vector3(0.4f, 0.05f, 0.06f), C("2a7ac8"));
        }

        /// <summary>A round showroom podium with a glowing ring (the custom tank preview stands on it).</summary>
        public static void Podium(MB mb, float r)
        {
            mb.Cylinder(Vector3.zero, 0.12f, r, r, 40, C("2a3040"));
            mb.Cylinder(new Vector3(0, 0.12f, 0), 0.03f, r - 0.05f, r - 0.05f, 40, C("3a4258"));
            mb.Torus(new Vector3(0, 0.13f, 0), r - 0.02f, 0.025f, 48, 4, G("40e0ff"));
        }

        /// <summary>The build bay: a low platform with corner posts, a hoist rail and work lamps.</summary>
        public static void BuildBay(MB mb)
        {
            Color32 steel = C("4a5a6a"), yellow = C("ffd040"), dark = C("26262e");
            mb.Box(new Vector3(0, 0.1f, 0), new Vector3(3.4f, 0.2f, 2.0f), steel);
            for (float x = -1.6f; x <= 1.61f; x += 0.4f)
                mb.Box(new Vector3(x, 0.205f, 0.98f), new Vector3(0.2f, 0.01f, 0.05f), (Mathf.RoundToInt(x / 0.4f) & 1) == 0 ? yellow
                    : dark);
            foreach (var x in new[] { -1.8f, 1.8f }) mb.Box(new Vector3(x, 1.7f, -0.9f), new Vector3(0.14f, 3.4f, 0.14f), yellow);
            mb.Box(new Vector3(0, 3.4f, -0.9f), new Vector3(3.8f, 0.16f, 0.16f), yellow);
            mb.Box(new Vector3(0.4f, 3.0f, -0.9f), new Vector3(0.3f, 0.3f, 0.3f), dark);
            mb.Cylinder(new Vector3(0.4f, 2.2f, -0.9f), 0.8f, 0.012f, 0.012f, 6, C("a8acb4"));
            foreach (var x in new[] { -1.5f, 1.5f })
            {
                mb.Cylinder(new Vector3(x, 3.1f, -0.75f), 0.15f, 0.12f, 0.18f, 12, dark);
                mb.Disc(new Vector3(x, 3.1f, -0.75f), 0.15f, 12, Vector3.down, G("fff0c0"));
            }
        }

        /// <summary>A shop counter with a till.</summary>
        public static void CounterTill(MB mb, float len, Color32 body, Color32 top)
        {
            mb.Box(new Vector3(0, 0.5f, 0), new Vector3(len, 1.0f, 0.7f), body);
            mb.Box(new Vector3(0, 1.02f, 0), new Vector3(len + 0.08f, 0.05f, 0.78f), top);
            mb.Box(new Vector3(0, 0.5f, 0.36f), new Vector3(len - 0.2f, 0.7f, 0.02f), Mats.Shade(body, 1.15f));
            mb.RoundBox(new Vector3(len * 0.25f, 1.17f, 0), new Vector3(0.42f, 0.22f, 0.34f), 0.03f, C("3a3a44"), 1);
            mb.Box(new Vector3(len * 0.25f, 1.36f, -0.06f), new Vector3(0.34f, 0.18f, 0.02f), G("40e0a0"));
            mb.Box(new Vector3(-len * 0.3f, 1.06f, 0.05f), new Vector3(0.3f, 0.04f, 0.2f), C("ffd040"));
        }
    }
}

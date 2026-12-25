using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Furniture: origin bottom centre, front = +Z.</summary>
    public static partial class EnvArt
    {
        // ------------------------------------------------------------------ furniture (origin bottom centre, front = +Z)
        public static MB Sofa(Color32 fabric, float width = 2f)
        {
            var mb = new MB();
            Color32 f2 = Mats.Shade(fabric, 1.12f);
            mb.RoundBox(new Vector3(0, 0.25f, 0), new Vector3(width, 0.3f, 0.9f), 0.06f, fabric, 2);
            mb.RoundBox(new Vector3(0, 0.6f, -0.35f), new Vector3(width, 0.6f, 0.22f), 0.08f, fabric, 2);
            mb.RoundBox(new Vector3(-width * 0.5f + 0.1f, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.9f), 0.08f, fabric, 2);
            mb.RoundBox(new Vector3(width * 0.5f - 0.1f, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.9f), 0.08f, fabric, 2);
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 0.8f));
            float cw = (width - 0.4f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + 0.2f + cw * (i + 0.5f);
                mb.RoundBox(new Vector3(x, 0.45f, 0.05f), new Vector3(cw - 0.03f, 0.12f, 0.72f), 0.05f, f2, 2);
                mb.RoundBox(new Vector3(x, 0.68f, -0.2f), new Vector3(cw - 0.06f, 0.38f, 0.14f), 0.06f, f2, 2);
            }
            mb.RoundBox(new Vector3(-width * 0.3f, 0.62f, -0.05f), new Vector3(0.32f, 0.32f, 0.12f), 0.06f, C("f0d060"), 2);
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * (width * 0.5f - 0.1f), 0, (i < 2 ? -1 : 1) * 0.35f), 0.1f, 0.03f, 0.02f, 8,
                    C("3a2a1a"));
            return mb;
        }

        public static MB Table(Vector3 size, Color32 wood, bool round = false)
        {
            var mb = new MB();
            if (round) mb.Cylinder(new Vector3(0, size.y - 0.04f, 0), 0.04f, size.x * 0.5f, size.x * 0.5f, 24, wood);
            else mb.RoundBox(new Vector3(0, size.y - 0.02f, 0), new Vector3(size.x, 0.04f, size.z), 0.012f, wood, 1);
            Color32 leg = Mats.Shade(wood, 0.8f);
            if (round)
            {
                mb.Cylinder(Vector3.zero, size.y - 0.04f, 0.04f, 0.04f, 10, leg);
                mb.Cylinder(Vector3.zero, 0.03f, size.x * 0.25f, size.x * 0.25f, 16, leg);
            }
            else
                for (int i = 0; i < 4; i++)
                    mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * (size.x * 0.5f - 0.05f), (size.y - 0.04f) * 0.5f,
                        (i < 2 ? -1 : 1) * (size.z * 0.5f - 0.05f)), new Vector3(0.05f, size.y - 0.04f, 0.05f), leg);
            return mb;
        }

        public static MB Shelf(Vector3 size, Color32 wood, int shelves, System.Random rng, bool books = true)
        {
            var mb = new MB();
            mb.Box(new Vector3(-size.x * 0.5f + 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z), wood);
            mb.Box(new Vector3(size.x * 0.5f - 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z), wood);
            mb.Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + 0.01f), new Vector3(size.x, size.y, 0.02f), Mats.Shade(wood, 0.8f));
            for (int i = 0; i <= shelves; i++)
            {
                float y = 0.02f + i * (size.y - 0.04f) / shelves;
                mb.Box(new Vector3(0, y, 0), new Vector3(size.x, 0.03f, size.z), wood);
                if (i < shelves && books)
                {
                    float x = -size.x * 0.5f + 0.05f;
                    float sh = (size.y - 0.04f) / shelves;
                    while (x < size.x * 0.5f - 0.08f)
                    {
                        if (rng.NextDouble() < 0.15) { x += 0.08f; continue; }
                        float bw = 0.025f + (float)rng.NextDouble() * 0.03f, bh = sh * (0.55f + (float)rng.NextDouble() * 0.3f);
                        Color32 bc = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.6f + (float)rng.NextDouble() * 0.3f);
                        if (rng.NextDouble() < 0.12)
                        {
                            // a little pot or trinket instead
                            mb.Cylinder(new Vector3(x + 0.04f, y + 0.015f, 0), 0.08f, 0.035f, 0.04f, 10, bc);
                            mb.Sphere(new Vector3(x + 0.04f, y + 0.12f, 0), 0.05f, C("4a9a40"), 5, 8);
                            x += 0.1f;
                            continue;
                        }
                        mb.Box(new Vector3(x + bw * 0.5f, y + 0.015f + bh * 0.5f, 0.01f), new Vector3(bw, bh, size.z * 0.75f), bc);
                        x += bw + 0.003f;
                    }
                }
            }
            return mb;
        }

        /// <summary>Shop shelving stocked with fish-food cans, boxed gear and bottles.</summary>
        public static MB ProductShelf(Vector3 size, Color32 frame, int shelves, System.Random rng)
        {
            var mb = new MB();
            mb.Box(new Vector3(-size.x * 0.5f + 0.02f, size.y * 0.5f, 0), new Vector3(0.04f, size.y, size.z), frame);
            mb.Box(new Vector3(size.x * 0.5f - 0.02f, size.y * 0.5f, 0), new Vector3(0.04f, size.y, size.z), frame);
            mb.Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + 0.01f), new Vector3(size.x, size.y, 0.02f), Mats.Shade(frame, 0.75f));
            // header board
            mb.Box(new Vector3(0, size.y + 0.12f, -size.z * 0.3f), new Vector3(size.x, 0.24f, 0.04f), Mats.Shade(frame, 1.15f));
            Color32[] brand = { C("ff6a3a"), C("2fb8e0"), C("ffd040"), C("40c070"), C("ff4fa0"), C("7a5cff"), C("f4f4f4") };
            for (int i = 0; i <= shelves; i++)
            {
                float y = 0.1f + i * (size.y - 0.14f) / shelves;
                mb.Box(new Vector3(0, y, 0), new Vector3(size.x - 0.04f, 0.03f, size.z), C("e8e8ec"));
                // price strip
                mb.Box(new Vector3(0, y - 0.005f, size.z * 0.5f), new Vector3(size.x - 0.04f, 0.05f, 0.012f), brand[i % brand.Length]);
                if (i == shelves) break;
                float sh = (size.y - 0.14f) / shelves;
                float x = -size.x * 0.5f + 0.08f;
                int kind = rng.Next(3);
                Color32 col = brand[rng.Next(brand.Length)];
                while (x < size.x * 0.5f - 0.12f)
                {
                    if (rng.NextDouble() < 0.18) { kind = rng.Next(3); col = brand[rng.Next(brand.Length)]; }
                    if (kind == 0)
                    {
                        // fish food cans: colored body, white label band, lid
                        float h = Mathf.Min(sh * 0.55f, 0.16f);
                        for (int z = 0; z < 2; z++)
                        {
                            var p = new Vector3(x + 0.045f, y + 0.015f, size.z * 0.18f - z * 0.13f);
                            mb.Cylinder(p, h, 0.04f, 0.04f, 10, col);
                            mb.Cylinder(p + new Vector3(0, h * 0.35f, 0), h * 0.3f, 0.0405f, 0.0405f, 10, C("fff8e8"));
                            mb.Cylinder(p + new Vector3(0, h, 0), 0.012f, 0.042f, 0.042f, 10, Mats.Shade(col, 0.7f));
                        }
                        x += 0.1f;
                    }
                    else if (kind == 1)
                    {
                        // boxed gear: box with a stripe and a little window
                        float bw = 0.16f + (float)rng.NextDouble() * 0.1f, bh = Mathf.Min(sh * 0.75f, 0.32f);
                        var p = new Vector3(x + bw * 0.5f, y + 0.015f + bh * 0.5f, 0.02f);
                        mb.Box(p, new Vector3(bw, bh, size.z * 0.7f), col);
                        mb.Box(p + new Vector3(0, bh * 0.25f, size.z * 0.35f + 0.002f), new Vector3(bw * 0.92f, bh * 0.18f, 0.004f),
                            C("fff8e8"));
                        mb.Box(p + new Vector3(0, -bh * 0.12f, size.z * 0.35f + 0.003f), new Vector3(bw * 0.5f, bh * 0.3f, 0.004f),
                            C("9fe0ff"));
                        x += bw + 0.02f;
                    }
                    else
                    {
                        // water conditioner bottles
                        float h = Mathf.Min(sh * 0.6f, 0.22f);
                        var p = new Vector3(x + 0.04f, y + 0.015f, 0.04f);
                        mb.Cylinder(p, h * 0.75f, 0.035f, 0.035f, 8, col);
                        mb.Cylinder(p + new Vector3(0, h * 0.75f, 0), h * 0.15f, 0.035f, 0.014f, 8, col);
                        mb.Cylinder(p + new Vector3(0, h * 0.9f, 0), h * 0.12f, 0.016f, 0.016f, 8, C("f4f4f4"));
                        mb.Box(p + new Vector3(0, h * 0.35f, 0.034f), new Vector3(0.05f, h * 0.3f, 0.004f), C("fff8e8"));
                        x += 0.085f;
                    }
                }
            }
            return mb;
        }

        public static MB Lamp(Color32 shade, bool floor = true)
        {
            var mb = new MB();
            float h = floor ? 1.55f : 0.45f;
            mb.Cylinder(Vector3.zero, 0.03f, floor ? 0.16f : 0.09f, floor ? 0.16f : 0.08f, 16, C("2a2a2a"));
            mb.Cylinder(new Vector3(0, 0.03f, 0), h - 0.2f, 0.015f, 0.015f, 8, C("c0a060"));
            mb.Cylinder(new Vector3(0, h - 0.22f, 0), floor ? 0.28f : 0.18f, floor ? 0.22f : 0.13f, floor ? 0.14f : 0.08f, 20, shade,
                false);
            mb.Sphere(new Vector3(0, h - 0.15f, 0), 0.05f, G("fff0c0"), 5, 8);
            return mb;
        }

        public static MB PottedPlant(System.Random rng, float h = 0.9f, Color32? pot = null)
        {
            var mb = new MB();
            Color32 pc = pot ?? C("c8643a");
            mb.Cylinder(Vector3.zero, 0.28f, 0.14f, 0.18f, 16, pc);
            mb.Cylinder(new Vector3(0, 0.26f, 0), 0.02f, 0.17f, 0.17f, 16, C("3a2a1a"));
            int leaves = 14;
            for (int i = 0; i < leaves; i++)
            {
                float a = i / (float)leaves * Mathf.PI * 2 + (float)rng.NextDouble();
                Vector3 d = new Vector3(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.5f).normalized;
                var stem = new List<Vector3> { new Vector3(0, 0.27f, 0), new Vector3(0, 0.27f, 0) + d * h * 0.4f };
                mb.Tube(stem, new List<float> { 0.01f, 0.008f }, 4, C("3a6a2a"), false);
                PropArt.Leaf(mb, stem[1], (d + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))).normalized, h * 0.45f, 0.09f,
                    Color32.Lerp(C("2a7a3a"), C("7acc5a"), (float)rng.NextDouble()));
            }
            return mb;
        }

        /// <summary>A small plain mat with a border and fringes (the big woven rugs: <see cref="PictureArt.Rug"/>).</summary>
        public static MB Rug(Vector2 size, Color32 a, Color32 b)
        {
            var mb = new MB();
            float edge = Mathf.Min(size.x, size.y) * 0.09f;
            mb.RoundBox(new Vector3(0, 0.006f, 0), new Vector3(size.x, 0.012f, size.y), 0.005f, a, 1);
            mb.Box(new Vector3(0, 0.013f, 0), new Vector3(size.x - edge * 2f, 0.002f, size.y - edge * 2f), b);
            mb.Box(new Vector3(0, 0.0145f, 0), new Vector3(size.x - edge * 3f, 0.002f, size.y - edge * 3f), a);
            // woven stripes across the middle, thinner towards the ends
            int n = Mathf.Max(3, Mathf.RoundToInt(size.x / 0.2f) | 1);
            float step = (size.x - edge * 4f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * step, w = step * Mathf.Lerp(0.5f, 0.2f, Mathf.Abs(i - (n - 1) * 0.5f) / n * 2f);
                mb.Box(new Vector3(x, 0.016f, 0), new Vector3(w, 0.002f, size.y - edge * 4f), b);
            }
            int tufts = Mathf.RoundToInt(size.y / 0.06f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < tufts; i++)
                    mb.Box(new Vector3(s * (size.x * 0.5f + 0.02f), 0.004f, (i + 0.5f) / tufts * size.y - size.y * 0.5f),
                        new Vector3(0.05f, 0.005f, 0.022f), b);
            return mb;
        }

        public static MB TV(float w = 1.2f)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.25f, 0), new Vector3(w + 0.3f, 0.5f, 0.45f), 0.02f, C("3a2e28"), 1);
            mb.Box(new Vector3(0, 0.5f + w * 0.3f, 0), new Vector3(w, w * 0.58f, 0.05f), C("111114"));
            mb.Box(new Vector3(0, 0.5f + w * 0.3f, 0.026f), new Vector3(w - 0.04f, w * 0.58f - 0.04f, 0.002f), G("3060a0"));
            mb.Box(new Vector3(0, 0.52f, 0), new Vector3(0.3f, 0.04f, 0.2f), C("111114"));
            return mb;
        }

        public static MB Bed(Color32 sheet, Color32 frame)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.2f, 0), new Vector3(1.5f, 0.25f, 2.1f), frame);
            mb.RoundBox(new Vector3(0, 0.42f, 0.05f), new Vector3(1.45f, 0.2f, 2f), 0.06f, C("f4f4f4"), 2);
            mb.RoundBox(new Vector3(0, 0.5f, 0.25f), new Vector3(1.5f, 0.08f, 1.6f), 0.04f, sheet, 2);
            mb.RoundBox(new Vector3(-0.35f, 0.56f, -0.75f), new Vector3(0.6f, 0.14f, 0.4f), 0.06f, C("ffffff"), 2);
            mb.RoundBox(new Vector3(0.35f, 0.56f, -0.75f), new Vector3(0.6f, 0.14f, 0.4f), 0.06f, C("ffffff"), 2);
            mb.Box(new Vector3(0, 0.6f, -1.05f), new Vector3(1.6f, 1.2f, 0.08f), frame);
            return mb;
        }

        public static MB Desk(Color32 wood, bool computer)
        {
            var mb = Table(new Vector3(1.4f, 0.75f, 0.7f), wood);
            if (computer)
            {
                mb.Box(new Vector3(0, 0.77f, -0.15f), new Vector3(0.25f, 0.02f, 0.18f), C("222222"));
                mb.Box(new Vector3(0, 0.95f, -0.15f), new Vector3(0.04f, 0.35f, 0.04f), C("222222"));
                mb.Box(new Vector3(0, 1.08f, -0.13f), new Vector3(0.62f, 0.38f, 0.03f), C("1a1a1e"));
                mb.Box(new Vector3(0, 1.08f, -0.114f), new Vector3(0.58f, 0.34f, 0.002f), G("50a0e0"));
                mb.Box(new Vector3(0, 0.765f, 0.1f), new Vector3(0.45f, 0.02f, 0.15f), C("2a2a2e"));
                mb.RoundBox(new Vector3(0.32f, 0.77f, 0.1f), new Vector3(0.06f, 0.025f, 0.1f), 0.012f, C("2a2a2e"), 1);
                mb.Cylinder(new Vector3(-0.5f, 0.75f, 0.1f), 0.11f, 0.04f, 0.04f, 10, C("ffffff")); // mug
            }
            return mb;
        }

        public static MB Chair(Color32 c)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.06f, 0.45f), 0.02f, c, 1);
            mb.RoundBox(new Vector3(0, 0.75f, -0.2f), new Vector3(0.45f, 0.55f, 0.05f), 0.02f, c, 1);
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * 0.19f, 0.21f, (i < 2 ? -1 : 1) * 0.19f), new Vector3(0.035f, 0.42f, 0.035f),
                    Mats.Shade(c, 0.7f));
            return mb;
        }

        public static MB Counter(float length, Color32 body, Color32 top, bool sink = false)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.44f, 0), new Vector3(length, 0.88f, 0.6f), body);
            mb.Box(new Vector3(0, 0.9f, 0.01f), new Vector3(length + 0.02f, 0.04f, 0.64f), top);
            int doors = Mathf.Max(1, Mathf.RoundToInt(length / 0.5f));
            for (int i = 0; i < doors; i++)
            {
                float x = -length * 0.5f + length * (i + 0.5f) / doors;
                mb.Box(new Vector3(x, 0.45f, 0.302f), new Vector3(length / doors - 0.03f, 0.75f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x, 0.78f, 0.312f), new Vector3(0.12f, 0.015f, 0.015f), C("c0c0c8"));
            }
            if (sink)
            {
                mb.Box(new Vector3(0, 0.9f, 0.0f), new Vector3(0.5f, 0.045f, 0.4f), C("c8ccd0"));
                mb.Box(new Vector3(0, 0.9f, 0.0f), new Vector3(0.44f, 0.05f, 0.34f), C("8a8e94"));
                mb.Cylinder(new Vector3(0, 0.92f, -0.22f), 0.25f, 0.015f, 0.015f, 8, C("d0d4d8"));
                mb.Box(new Vector3(0, 1.16f, -0.14f), new Vector3(0.03f, 0.03f, 0.18f), C("d0d4d8"));
            }
            return mb;
        }

        public static MB Fridge()
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.9f, 0), new Vector3(0.75f, 1.8f, 0.7f), 0.04f, C("eef2f4"), 2);
            mb.Box(new Vector3(0, 1.25f, 0.352f), new Vector3(0.7f, 0.01f, 0.01f), C("b0b4b8"));
            mb.Box(new Vector3(0.3f, 1.45f, 0.37f), new Vector3(0.03f, 0.3f, 0.03f), C("b0b4b8"));
            mb.Box(new Vector3(0.3f, 0.9f, 0.37f), new Vector3(0.03f, 0.4f, 0.03f), C("b0b4b8"));
            mb.Box(new Vector3(-0.15f, 1.5f, 0.355f), new Vector3(0.08f, 0.08f, 0.01f), C("ff5050"));
            mb.Box(new Vector3(-0.05f, 1.42f, 0.355f), new Vector3(0.1f, 0.12f, 0.01f), C("f0f0a0"));
            return mb;
        }

        // ------------------------------------------------------------------ house rooms: kitchen, bathroom, bedroom
        /// <summary>A fitted kitchen run (origin bottom centre, front +z, its back on the wall at z = -0.3): base units under a
        /// worktop, a sink with a mixer tap at <paramref name="sinkX"/>, a hob over an oven at <paramref name="hobX"/>, a
        /// tiled splashback, wall cupboards and a cooker hood. A window (<paramref name="gapX"/>, <paramref name="gapW"/>) keeps
        /// its stretch of wall free of tiles and cupboards.</summary>
        public static MB Kitchen(float length, Color32 body, Color32 top, Color32 tile, float sinkX, float hobX, float gapX = float.NaN,
            float gapW = 0f)
        {
            bool InGap(float a, float b) => !float.IsNaN(gapX) && b > gapX - gapW * 0.5f && a < gapX + gapW * 0.5f;
            var mb = Counter(length, body, top, false);
            Color32 steel = C("d4d8dc"), steelD = C("8a8e94");
            // sink: a steel bowl sunk into the worktop, a draining board and a swan-neck tap
            mb.Box(new Vector3(sinkX, 0.905f, 0.02f), new Vector3(0.78f, 0.012f, 0.48f), steel);
            mb.Box(new Vector3(sinkX - 0.12f, 0.906f, 0.02f), new Vector3(0.44f, 0.014f, 0.38f), steelD);
            for (int i = 0; i < 5; i++)
                mb.Box(new Vector3(sinkX + 0.24f, 0.913f, -0.12f + i * 0.07f), new Vector3(0.24f, 0.004f, 0.012f), Mats.Shade(steel, 0.9f));
            mb.Cylinder(new Vector3(sinkX - 0.12f, 0.92f, -0.2f), 0.27f, 0.017f, 0.014f, 8, steel);
            mb.Box(new Vector3(sinkX - 0.12f, 1.18f, -0.12f), new Vector3(0.024f, 0.024f, 0.18f), steel);
            mb.Cylinder(new Vector3(sinkX - 0.12f, 1.12f, -0.04f), 0.07f, 0.012f, 0.012f, 6, steel);
            mb.Box(new Vector3(sinkX - 0.03f, 1.0f, -0.2f), new Vector3(0.1f, 0.018f, 0.018f), steel);
            // hob: black glass with four rings, controls on the front edge, an oven under it
            mb.Box(new Vector3(hobX, 0.924f, 0.02f), new Vector3(0.6f, 0.01f, 0.52f), C("16161a"));
            for (int i = 0; i < 4; i++)
                mb.Torus(new Vector3(hobX + (i % 2 == 0 ? -0.14f : 0.14f), 0.931f, 0.02f + (i < 2 ? -0.12f : 0.12f)), i == 1 ? 0.085f
                    : 0.065f, 0.005f, 18, 3, i == 1 ? G("ff5a2a") : C("4a4a52"));
            mb.Box(new Vector3(hobX, 0.42f, 0.312f), new Vector3(0.58f, 0.62f, 0.014f), C("2a2a30"));
            mb.Box(new Vector3(hobX, 0.4f, 0.321f), new Vector3(0.44f, 0.32f, 0.004f), C("4a3a34"));
            mb.Box(new Vector3(hobX, 0.67f, 0.34f), new Vector3(0.44f, 0.022f, 0.022f), steel);
            for (int i = 0; i < 4; i++) mb.Cylinder(new Vector3(hobX - 0.2f + i * 0.13f, 0.79f, 0.318f), 0.02f, 0.022f, 0.02f, 10, steelD);
            // splashback: small glazed tiles up to the wall cupboards
            float tx0 = -length * 0.5f, tx1 = length * 0.5f;
            foreach (var (a, b) in float.IsNaN(gapX) ? new[] { (tx0, tx1) }
                : new[] { (tx0, gapX - gapW * 0.5f), (gapX + gapW * 0.5f, tx1) })
                if (b - a > 0.05f)
                    mb.Box(new Vector3((a + b) * 0.5f, 1.21f, -0.293f), new Vector3(b - a, 0.58f, 0.012f), Mats.Shade(tile, 0.8f));
            for (float y = 0.935f; y < 1.48f; y += 0.1f)
                for (float x = tx0 + 0.005f; x < tx1 - 0.05f; x += 0.15f)
                {
                    float w = Mathf.Min(0.14f, tx1 - 0.005f - x);
                    if (InGap(x, x + w)) continue;
                    mb.Box(new Vector3(x + w * 0.5f, y + 0.045f, -0.285f), new Vector3(w, 0.09f, 0.006f),
                        Mats.Shade(tile, 0.96f + (Mathf.Abs(Mathf.Sin(x * 37f + y * 91f)) * 0.08f)));
                }
            // wall cupboards (a cooker hood over the hob)
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 0.6f));
            float uw = length / n;
            for (int i = 0; i < n; i++)
            {
                float x = tx0 + uw * (i + 0.5f);
                if (InGap(x - uw * 0.5f, x + uw * 0.5f)) continue;
                if (Mathf.Abs(x - hobX) < uw * 0.5f)
                {
                    mb.Box(new Vector3(hobX, 1.6f, -0.08f), new Vector3(0.62f, 0.1f, 0.44f), steel);
                    mb.Box(new Vector3(hobX, 1.55f, 0.06f), new Vector3(0.5f, 0.006f, 0.12f), G("fff0c8"));
                    mb.Box(new Vector3(hobX, 1.98f, -0.17f), new Vector3(0.28f, 0.66f, 0.24f), steel);
                    continue;
                }
                mb.Box(new Vector3(x, 1.86f, -0.13f), new Vector3(uw - 0.01f, 0.68f, 0.34f), body);
                mb.Box(new Vector3(x, 1.86f, 0.044f), new Vector3(uw - 0.04f, 0.64f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x + (i % 2 == 0 ? 1 : -1) * (uw * 0.5f - 0.07f), 1.6f, 0.055f), new Vector3(0.015f, 0.12f, 0.015f),
                    C("c0c0c8"));
            }
            // a few things on the worktop: a kettle, a fruit bowl, a chopping board
            float kx = hobX + (hobX < sinkX ? -0.55f : 0.55f);
            if (kx > tx0 + 0.15f && kx < tx1 - 0.15f)
            {
                mb.Cylinder(new Vector3(kx, 0.92f, -0.12f), 0.2f, 0.08f, 0.065f, 12, C("d84a3a"));
                mb.Box(new Vector3(kx + 0.09f, 1.03f, -0.12f), new Vector3(0.03f, 0.12f, 0.03f), C("2a2a30"));
            }
            float bx = (sinkX + hobX) * 0.5f;
            if (Mathf.Abs(bx - sinkX) > 0.6f && Mathf.Abs(bx - hobX) > 0.5f)
            {
                mb.Cylinder(new Vector3(bx, 0.92f, -0.05f), 0.07f, 0.1f, 0.14f, 14, C("e8e0d4"));
                mb.Sphere(new Vector3(bx - 0.04f, 1.0f, -0.05f), 0.045f, C("e84a3a"), 6, 8);
                mb.Sphere(new Vector3(bx + 0.05f, 1.0f, -0.03f), 0.045f, C("f0b030"), 6, 8);
                mb.Sphere(new Vector3(bx, 1.0f, -0.1f), 0.045f, C("8ac040"), 6, 8);
            }
            return mb;
        }

        /// <summary>A bathtub on its side of the room (origin bottom centre, 1.7 m along x, taps at -x), full of foam.</summary>
        public static MB Bathtub(Color32 c, bool feet = false)
        {
            var mb = new MB();
            float lift = feet ? 0.12f : 0f;
            mb.RoundBox(new Vector3(0, lift + 0.25f, 0), new Vector3(1.7f, 0.5f, 0.76f), 0.05f, c, 2);
            Color32 rim = Mats.Shade(c, 1.06f);
            mb.RoundBox(new Vector3(0, lift + 0.52f, 0.33f), new Vector3(1.72f, 0.06f, 0.1f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(0, lift + 0.52f, -0.33f), new Vector3(1.72f, 0.06f, 0.1f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(-0.8f, lift + 0.52f, 0), new Vector3(0.12f, 0.06f, 0.76f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(0.8f, lift + 0.52f, 0), new Vector3(0.12f, 0.06f, 0.76f), 0.025f, rim, 1);
            mb.Box(new Vector3(0, lift + 0.47f, 0), new Vector3(1.5f, 0.01f, 0.56f), C("9ac8e4"));
            var r = new System.Random(5);
            for (int i = 0; i < 14; i++)
                mb.Sphere(new Vector3(-0.55f + (float)r.NextDouble() * 1.2f, lift + 0.49f, ((float)r.NextDouble() - 0.5f) * 0.44f),
                    0.04f + (float)r.NextDouble() * 0.05f, C("f8fbff"), 5, 7);
            mb.Cylinder(new Vector3(-0.8f, lift + 0.55f, -0.2f), 0.14f, 0.016f, 0.014f, 8, C("d4d8dc"));
            mb.Box(new Vector3(-0.74f, lift + 0.68f, -0.2f), new Vector3(0.14f, 0.02f, 0.02f), C("d4d8dc"));
            if (feet)
                for (int i = 0; i < 4; i++)
                    mb.Sphere(new Vector3((i % 2 == 0 ? -1 : 1) * 0.7f, 0.06f, (i < 2 ? -1 : 1) * 0.28f), new Vector3(0.06f, 0.07f, 0.06f),
                        C("d4aa3a"), 5, 7);
            return mb;
        }

        /// <summary>A toilet (origin bottom centre, front +z, the cistern against the wall at -z), lid up.</summary>
        public static MB Toilet()
        {
            var mb = new MB();
            Color32 w = C("f4f6f8"), w2 = C("e4e8ec");
            mb.Cylinder(new Vector3(0, 0, 0.04f), 0.36f, 0.13f, 0.17f, 16, w);
            mb.Push(new Vector3(0, 0.38f, 0.08f), Quaternion.identity, new Vector3(1f, 1f, 1.3f));
            mb.Cylinder(new Vector3(0, -0.04f, 0), 0.06f, 0.17f, 0.19f, 18, w);
            mb.Torus(new Vector3(0, 0.035f, 0), 0.155f, 0.03f, 18, 6, w2);
            mb.Disc(new Vector3(0, 0.025f, 0), 0.13f, 16, Vector3.up, C("a8c8dc"));
            mb.Pop();
            mb.Push(new Vector3(0, 0.44f, -0.12f), Quaternion.Euler(-12, 0, 0));
            mb.RoundBox(new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.42f, 0.03f), 0.04f, w2, 2);
            mb.Pop();
            mb.RoundBox(new Vector3(0, 0.62f, -0.25f), new Vector3(0.42f, 0.42f, 0.17f), 0.03f, w, 2);
            mb.RoundBox(new Vector3(0, 0.845f, -0.25f), new Vector3(0.44f, 0.03f, 0.19f), 0.012f, w2, 1);
            mb.Cylinder(new Vector3(0, 0.858f, -0.25f), 0.012f, 0.03f, 0.03f, 10, C("c0c4c8"));
            return mb;
        }

        /// <summary>A washbasin unit with a mirror and a light over it (origin bottom centre, front +z, back on the wall at
        /// -0.25).</summary>
        public static MB Vanity(float width, Color32 body)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.42f, 0), new Vector3(width, 0.76f, 0.46f), body);
            mb.Box(new Vector3(0, 0.03f, 0.02f), new Vector3(width - 0.04f, 0.06f, 0.44f), Mats.Shade(body, 0.6f));
            int doors = Mathf.Max(1, Mathf.RoundToInt(width / 0.45f));
            for (int i = 0; i < doors; i++)
            {
                float x = -width * 0.5f + width * (i + 0.5f) / doors;
                mb.Box(new Vector3(x, 0.44f, 0.232f), new Vector3(width / doors - 0.03f, 0.62f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x, 0.66f, 0.243f), new Vector3(0.1f, 0.014f, 0.014f), C("c0c0c8"));
            }
            mb.Box(new Vector3(0, 0.82f, 0.01f), new Vector3(width + 0.02f, 0.04f, 0.5f), C("eceae4"));
            mb.Push(new Vector3(0, 0.842f, 0.03f), Quaternion.identity, new Vector3(1f, 1f, 0.72f));
            mb.Cylinder(Vector3.zero, 0.012f, 0.2f, 0.2f, 20, C("f6f8fa"));
            mb.Disc(new Vector3(0, 0.013f, 0), 0.17f, 20, Vector3.up, C("c8d4dc"));
            mb.Pop();
            mb.Cylinder(new Vector3(0, 0.84f, -0.17f), 0.16f, 0.014f, 0.012f, 8, C("d4d8dc"));
            mb.Box(new Vector3(0, 0.99f, -0.12f), new Vector3(0.022f, 0.022f, 0.12f), C("d4d8dc"));
            float mw = Mathf.Min(width * 0.85f, 1.1f);
            mb.Box(new Vector3(0, 1.45f, -0.235f), new Vector3(mw + 0.06f, 0.78f, 0.025f), C("e8e4da"));
            mb.Box(new Vector3(0, 1.45f, -0.22f), new Vector3(mw, 0.72f, 0.006f), C("b4ccd8"));
            mb.Push(new Vector3(-mw * 0.18f, 1.5f, -0.215f), Quaternion.Euler(0, 0, 35));
            mb.Box(Vector3.zero, new Vector3(0.05f, 0.5f, 0.002f), C("e4f0f6"));
            mb.Box(new Vector3(0.09f, 0, 0), new Vector3(0.02f, 0.4f, 0.002f), C("e4f0f6"));
            mb.Pop();
            mb.Box(new Vector3(0, 1.9f, -0.2f), new Vector3(mw * 0.7f, 0.05f, 0.08f), C("d4d8dc"));
            mb.Box(new Vector3(0, 1.872f, -0.17f), new Vector3(mw * 0.66f, 0.008f, 0.04f), G("fff4dc"));
            // a toothbrush mug and a soap bottle
            mb.Cylinder(new Vector3(width * 0.5f - 0.15f, 0.84f, -0.12f), 0.1f, 0.035f, 0.035f, 10, C("6ab0d8"));
            mb.Cylinder(new Vector3(width * 0.5f - 0.15f, 0.92f, -0.12f), 0.1f, 0.006f, 0.006f, 4, C("f04a6a"));
            mb.RoundBox(new Vector3(-width * 0.5f + 0.15f, 0.92f, -0.12f), new Vector3(0.07f, 0.16f, 0.05f), 0.02f, C("f0d060"), 1);
            return mb;
        }

        /// <summary>A two-door wardrobe (origin bottom centre, front +z, back on the wall).</summary>
        public static MB Wardrobe(float width, Color32 wood)
        {
            var mb = new MB();
            Color32 d = Mats.Shade(wood, 1.08f), dd = Mats.Shade(wood, 0.8f);
            mb.Box(new Vector3(0, 0.06f, 0), new Vector3(width - 0.04f, 0.12f, 0.56f), dd);
            mb.Box(new Vector3(0, 1.06f, 0), new Vector3(width, 1.88f, 0.6f), wood);
            mb.Box(new Vector3(0, 2.03f, 0.01f), new Vector3(width + 0.06f, 0.06f, 0.64f), dd);
            for (int k = 0; k < 2; k++)
            {
                float x = (k == 0 ? -1 : 1) * width * 0.25f;
                mb.Box(new Vector3(x, 1.06f, 0.304f), new Vector3(width * 0.5f - 0.03f, 1.8f, 0.012f), d);
                mb.Box(new Vector3(x, 1.5f, 0.312f), new Vector3(width * 0.5f - 0.15f, 0.7f, 0.006f), Mats.Shade(d, 0.95f));
                mb.Box(new Vector3(x, 0.66f, 0.312f), new Vector3(width * 0.5f - 0.15f, 0.7f, 0.006f), Mats.Shade(d, 0.95f));
                mb.Box(new Vector3(k == 0 ? -0.05f : 0.05f, 1.08f, 0.325f), new Vector3(0.02f, 0.16f, 0.02f), C("c8a848"));
            }
            // a suitcase on top
            mb.RoundBox(new Vector3(width * 0.15f, 2.18f, 0), new Vector3(0.55f, 0.24f, 0.36f), 0.03f, C("6a3a2a"), 1);
            return mb;
        }

        /// <summary>A bedside table with a drawer and a little lamp (origin bottom centre, front +z).</summary>
        public static MB Nightstand(Color32 wood, Color32 shade)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.27f, 0), new Vector3(0.46f, 0.5f, 0.4f), wood);
            mb.Box(new Vector3(0, 0.525f, 0), new Vector3(0.5f, 0.03f, 0.43f), Mats.Shade(wood, 0.85f));
            mb.Box(new Vector3(0, 0.38f, 0.202f), new Vector3(0.4f, 0.18f, 0.01f), Mats.Shade(wood, 1.1f));
            mb.Box(new Vector3(0, 0.38f, 0.212f), new Vector3(0.1f, 0.016f, 0.016f), C("c8a848"));
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * 0.2f, 0.01f, (i < 2 ? -1 : 1) * 0.16f), new Vector3(0.04f, 0.02f, 0.04f),
                    Mats.Shade(wood, 0.6f));
            mb.Cylinder(new Vector3(-0.08f, 0.54f, -0.04f), 0.03f, 0.07f, 0.07f, 12, C("e8e0d4"));
            mb.Cylinder(new Vector3(-0.08f, 0.57f, -0.04f), 0.18f, 0.014f, 0.014f, 6, C("c8a848"));
            mb.Cylinder(new Vector3(-0.08f, 0.7f, -0.04f), 0.16f, 0.12f, 0.08f, 16, Mats.Glow(shade), false);
            mb.RoundBox(new Vector3(0.12f, 0.56f, 0.04f), new Vector3(0.14f, 0.03f, 0.2f), 0.01f, C("4a6aa8"), 1); // a book
            return mb;
        }

        public static MB CeilingLamp(Color32 c)
        {
            var mb = new MB();
            mb.Cylinder(new Vector3(0, -0.5f, 0), 0.5f, 0.006f, 0.006f, 6, C("222222"));
            mb.Cylinder(new Vector3(0, -0.72f, 0), 0.22f, 0.25f, 0.06f, 20, c, false);
            mb.Sphere(new Vector3(0, -0.66f, 0), 0.06f, G("fff2d0"), 6, 8);
            return mb;
        }

        public static MB Crate(Vector3 s, Color32 wood)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, s.y * 0.5f, 0), s, wood);
            Color32 d = Mats.Shade(wood, 0.75f);
            mb.Box(new Vector3(0, s.y * 0.5f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            mb.Box(new Vector3(0, s.y * 0.15f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            mb.Box(new Vector3(0, s.y * 0.85f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            return mb;
        }

        public static MB Barrel(Color32 c)
        {
            var mb = new MB();
            var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.26f, 0), new Vector2(0.3f, 0.45f),
                new Vector2(0.26f, 0.9f), new Vector2(0.001f, 0.9f) };
            mb.Lathe(prof, 18, c);
            mb.Torus(new Vector3(0, 0.15f, 0), 0.275f, 0.012f, 18, 4, C("3a3a3a"));
            mb.Torus(new Vector3(0, 0.75f, 0), 0.275f, 0.012f, 18, 4, C("3a3a3a"));
            return mb;
        }

        public static MB Pipe(Vector3 a, Vector3 b, float r, Color32 c)
        {
            var mb = new MB();
            mb.Tube(new List<Vector3> { a, b }, new List<float> { r, r }, 12, c);
            return mb;
        }

        public static MB Door(Color32 c)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 1.05f, 0), new Vector3(0.95f, 2.1f, 0.05f), c);
            mb.Box(new Vector3(0, 1.45f, 0.03f), new Vector3(0.7f, 0.7f, 0.01f), Mats.Shade(c, 1.1f));
            mb.Box(new Vector3(0, 0.55f, 0.03f), new Vector3(0.7f, 0.7f, 0.01f), Mats.Shade(c, 1.1f));
            mb.Sphere(new Vector3(0.38f, 1.0f, 0.05f), 0.035f, C("d0b050"), 5, 8);
            return mb;
        }

        public static MB Railing(float len, Color32 c)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 1.0f, 0), new Vector3(len, 0.05f, 0.06f), c);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.8f));
            for (int i = 0; i <= n; i++) mb.Box(new Vector3(-len * 0.5f + len * i / n, 0.5f, 0), new Vector3(0.04f, 1f, 0.04f), c);
            mb.Box(new Vector3(0, 0.5f, 0), new Vector3(len, 0.03f, 0.03f), c);
            return mb;
        }

        public static MB Sign(Vector2 size, Color32 bg, Color32 fg)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0, 0), new Vector3(size.x, size.y, 0.05f), 0.02f, bg, 1);
            // a line under the words, not through them
            mb.Box(new Vector3(0, size.y * -0.28f, 0.026f), new Vector3(size.x * 0.85f, size.y * 0.055f, 0.004f), fg);
            return mb;
        }
    }
}

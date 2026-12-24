using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What comes in a box or a sack: parcels, buckets, gravel, floor and backdrop samples, the cleaning table.</summary>
    public static partial class PropArt
    {
        // ------------------------------------------------------------------ cleaning table parts (animated by CleanTableView)
        static Mesh tableLegs, tableLid, tableLamp;

        static void Bar(MB mb, Vector3 a, Vector3 b, float r, Color32 c)
        {
            var d = b - a;
            mb.Push(a, Quaternion.FromToRotation(Vector3.up, d.normalized));
            mb.Cylinder(Vector3.zero, d.magnitude, r, r, 8, c);
            mb.Pop();
        }

        /// <summary>Chrome X legs, pivot under the table top (y = 0.82 → 0).</summary>
        public static Mesh TableLegs()
        {
            if (tableLegs != null) return tableLegs;
            var mb = new MB();
            Color32 chrome = C("c8ccd4"), dark = C("5a5e66");
            foreach (var x in new[] { -0.44f, 0.44f })
            {
                Bar(mb, new Vector3(x, -0.81f, -0.22f), new Vector3(x, -0.01f, 0.24f), 0.014f, chrome);
                Bar(mb, new Vector3(x, -0.81f, 0.24f), new Vector3(x, -0.01f, -0.22f), 0.014f, chrome);
                mb.Cylinder(new Vector3(x - 0.02f, -0.41f, 0.01f), 0.04f, 0.02f, 0.02f, 8, dark); // hinge pin
                foreach (var z in new[] { -0.22f, 0.24f }) mb.Sphere(new Vector3(x, -0.815f, z), 0.022f, dark, 5, 8); // rubber feet
            }
            Bar(mb, new Vector3(-0.44f, -0.41f, 0.01f), new Vector3(0.44f, -0.41f, 0.01f), 0.011f, chrome);
            tableLegs = mb.ToMesh("table_legs");
            return tableLegs;
        }

        /// <summary>The suitcase lid standing up as a backboard: quilted cream velvet with brushes strapped in. Pivot = back
        /// hinge.</summary>
        public static Mesh TableLid()
        {
            if (tableLid != null) return tableLid;
            var mb = new MB();
            Color32 lea = C("2e0812"), gold = C("e8c060"), vel = C("efe2c8");
            mb.RoundBox(new Vector3(0, 0.23f, 0.02f), new Vector3(1.04f, 0.46f, 0.04f), 0.012f, lea, 2);
            mb.Box(new Vector3(0, 0.23f, -0.001f), new Vector3(0.96f, 0.4f, 0.006f), vel);
            for (int ix = 0; ix < 9; ix++)
                for (int iy = 0; iy < 4; iy++)
                {
                    float x = -0.42f + ix * 0.105f + (iy % 2) * 0.052f, y = 0.08f + iy * 0.1f;
                    if (x > 0.46f) continue;
                    mb.Sphere(new Vector3(x, y, -0.005f), 0.006f, C("b8a888"), 3, 5);
                }
            mb.Box(new Vector3(0, 0.455f, -0.003f), new Vector3(1.0f, 0.012f, 0.01f), gold);
            mb.Box(new Vector3(0, 0.008f, -0.003f), new Vector3(1.0f, 0.012f, 0.01f), gold);
            foreach (var x in new[] { -0.5f, 0.5f }) mb.Box(new Vector3(x, 0.23f, -0.003f), new Vector3(0.012f, 0.46f, 0.01f), gold);
            // strapped brushes and a scraper
            for (int i = 0; i < 5; i++)
            {
                float x = -0.34f + i * 0.17f;
                mb.Cylinder(new Vector3(x, 0.08f, -0.018f), 0.24f, 0.01f, 0.008f, 6, i == 2 ? C("2f3540") : C("b07a4a"));
                mb.Box(new Vector3(x, 0.34f, -0.018f), new Vector3(i == 2 ? 0.06f : 0.035f, 0.05f, 0.016f), i == 2 ? C("a0a8b4")
                    : i % 2 == 0 ? C("f4f0e4")
                    : C("3a3a44"));
                mb.Box(new Vector3(x, 0.2f, -0.012f), new Vector3(0.05f, 0.022f, 0.008f), C("1a040a"));
            }
            // the handle on the outside: it's the suitcase
            mb.Push(new Vector3(0, 0.38f, 0.042f), Quaternion.Euler(0, 0, 90));
            mb.Torus(Vector3.zero, 0.07f, 0.012f, 12, 5, C("1a040a"), 0.5f);
            mb.Pop();
            tableLid = mb.ToMesh("table_lid");
            return tableLid;
        }

        /// <summary>Articulated ring-light magnifier, pivot at its brass base. Head (glowing ring) at about (-0.2, 0.52, -0.16).</summary>
        public static Mesh TableLamp()
        {
            if (tableLamp != null) return tableLamp;
            var mb = new MB();
            Color32 brass = C("c89a40"), dark = C("3a3a44");
            mb.Cylinder(Vector3.zero, 0.02f, 0.05f, 0.045f, 14, brass);
            var elbow = new Vector3(0.0f, 0.36f, 0.04f);
            var head = LampHead;
            Bar(mb, new Vector3(0, 0.02f, 0), elbow, 0.009f, brass);
            Bar(mb, elbow, head + new Vector3(0.05f, 0.02f, 0.03f), 0.008f, brass);
            mb.Sphere(elbow, 0.016f, dark, 5, 8);
            var aim = new Vector3(0, 1.12f, 0.04f) - new Vector3(0.42f, 0.862f, 0.2f) - head; // at the gimbal, from the lamp's base
            mb.Push(head, Quaternion.FromToRotation(Vector3.down, aim.normalized));
            mb.Torus(Vector3.zero, 0.075f, 0.016f, 24, 6, dark);
            mb.Torus(new Vector3(0, -0.006f, 0), 0.075f, 0.009f, 24, 5, G("fff4d0"));
            mb.Disc(new Vector3(0, -0.002f, 0), 0.06f, 20, Vector3.down, new Color32(200, 230, 255, 255));
            mb.Pop();
            tableLamp = mb.ToMesh("table_lamp");
            return tableLamp;
        }

        public static readonly Vector3 LampHead = new Vector3(-0.1f, 0.66f, -0.02f);

        static void BuildPackage(MB mb)
        {
            Color32 card = C("c89a5a");
            mb.Box(new Vector3(0, 0.15f, 0), new Vector3(0.4f, 0.3f, 0.3f), card);
            mb.Box(new Vector3(0, 0.301f, 0), new Vector3(0.4f, 0.002f, 0.06f), C("d8c070"));
            mb.Box(new Vector3(0, 0.15f, 0.151f), new Vector3(0.18f, 0.1f, 0.002f), C("f4f4f4"));
            mb.Box(new Vector3(-0.03f, 0.17f, 0.1525f), new Vector3(0.1f, 0.01f, 0.001f), C("2080d0"));
            mb.Box(new Vector3(-0.02f, 0.14f, 0.1525f), new Vector3(0.12f, 0.006f, 0.001f), C("333333"));
            mb.Box(new Vector3(0.05f, 0.12f, 0.1525f), new Vector3(0.04f, 0.006f, 0.001f), C("333333"));
        }

        static void BuildBucket(MB mb)
        {
            Color32 b = C("ff7a20");
            var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.13f, 0), new Vector2(0.16f, 0.3f),
                new Vector2(0.17f, 0.31f), new Vector2(0.155f, 0.305f), new Vector2(0.125f, 0.02f),
                new Vector2(0.001f, 0.02f) };
            mb.Lathe(prof, 24, b);
            // wire bail: hinged on two ears just under the rim, arcing over the top, with a grip
            Color32 wire = C("c0c0c8"), grip = C("2a2a30");
            foreach (int sx in new[] { -1, 1 })
            {
                mb.RoundBox(new Vector3(sx * 0.158f, 0.272f, 0), new Vector3(0.016f, 0.045f, 0.03f), 0.006f, b, 1);
                mb.Cylinder(new Vector3(sx * 0.15f, 0.278f, 0), 0.026f, 0.007f, 0.007f, 8, wire);
            }
            mb.Push(new Vector3(0, 0.278f, 0), Quaternion.Euler(-90 + 14, 0, 0)); // leaning back a little, like a resting bail
            mb.Torus(Vector3.zero, 0.172f, 0.0045f, 22, 5, wire, 0.5f);
            mb.Push(new Vector3(0, 0, 0.172f), Quaternion.Euler(0, 0, 90));
            mb.Cylinder(new Vector3(0, -0.045f, 0), 0.09f, 0.011f, 0.011f, 10, grip);
            mb.Pop();
            mb.Pop();
            mb.Box(new Vector3(0, 0.15f, 0.145f), new Vector3(0.12f, 0.05f, 0.01f), C("f4f4f4"));
        }

        static void BuildGravelBag(MB mb, PM m)
        {
            // a plump burlap sack, tied at the top, with a window showing the gravel inside
            mb.keepFlush = true; // (a floor sample has thousands of faces: comparing them all takes minutes)
            int fl = FloorOf(m);
            Color32 sack = C("c8a878"), sackD = C("a8885a");
            mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.15f), 0.06f, sack, 2);
            mb.Cylinder(new Vector3(0, 0.255f, 0), 0.05f, 0.05f, 0.035f, 10, sackD);
            mb.Torus(new Vector3(0, 0.255f, 0), 0.04f, 0.009f, 12, 6, C("6a4a2a"));
            mb.Sphere(new Vector3(0, 0.3f, 0), 0.045f, sack, 6, 8);
            // a window with a real bit of the floor behind it, and the label band in its colour
            mb.RoundBox(new Vector3(0, 0.108f, 0.074f), new Vector3(0.196f, 0.134f, 0.016f), 0.012f, C("f4f0e4"), 1);
            mb.Append(FloorArt.Sample(fl, 0.31f, 0.2f),
                Matrix4x4.TRS(new Vector3(0, 0.108f, 0.0835f), Quaternion.Euler(90, 0, 0), Vector3.one * 0.55f),
                new Color32(255, 255, 255, 255));
            mb.Box(new Vector3(0, 0.19f, 0.076f), new Vector3(0.2f, 0.018f, 0.004f), fl < 6 ? C("2f8fb0")
                : FloorArt.IsLand(fl) ? C("5a9a3c")
                : C("e0683a"));
        }

        static void BuildSoftFloorSample(MB mb, PM m)
        {
            // a carpet that grew on a jute mat, rolled up like the real ones, with one end lying open
            mb.keepFlush = true;
            int fl = FloorOf(m);
            Color32 jute = C("a88a5c"), juteD = C("7e6440"), strap = C("5a3420"), brass = C("d8b050");
            var grow = FloorArt.Get(fl).cols;
            Color32 g0 = FloorArt.IsLand(fl) ? grow[0]
                : fl == FloorArt.Seagrass ? C("4e9a3e")
                : fl == FloorArt.Moss ? C("5c8a2c")
                : fl == FloorArt.Clover ? C("4a9440")
                : C("62a838");
            const float W = 0.4f, RR = 0.088f;
            mb.Push(new Vector3(-W * 0.5f, RR, -0.05f), Quaternion.Euler(0, 0, -90));
            mb.Cylinder(Vector3.zero, W, RR, RR, 24, jute, true, 1);
            mb.Pop();
            foreach (int s in new[] { -1, 1 })
            {
                // the spiral on both ends: jute, green, jute, green
                for (int k = 0; k < 4; k++)
                {
                    mb.Push(new Vector3(s * (W * 0.5f + 0.001f + k * 0.0012f), RR, -0.05f), Quaternion.Euler(0, 0, 90));
                    mb.Torus(Vector3.zero, 0.016f + k * 0.019f, 0.0085f, 18, 6, k % 2 == 0 ? g0 : juteD, 0.6f);
                    mb.Pop();
                }
                mb.Push(new Vector3(s * 0.12f, RR, -0.05f), Quaternion.Euler(0, 0, 90));
                mb.Torus(Vector3.zero, RR + 0.002f, 0.007f, 26, 6, strap);
                mb.Pop();
                mb.RoundBox(new Vector3(s * 0.12f, RR * 2f + 0.004f, -0.05f), new Vector3(0.026f, 0.012f, 0.032f), 0.004f,
                    brass, 1);
            }
            mb.RoundBox(new Vector3(0, 0.007f, 0.075f), new Vector3(W, 0.014f, 0.2f), 0.004f, juteD, 1);
            mb.Append(FloorArt.Sample(fl, 0.42f, 0.2f),
                Matrix4x4.TRS(new Vector3(0, 0.017f, 0.08f), Quaternion.identity, Vector3.one * 0.92f),
                new Color32(255, 255, 255, 255));
        }

        static void BuildFloorSample(MB mb, PM m)
        {
            // a slatted crate, open at the top, with a laid-out piece of the floor in it
            mb.keepFlush = true;
            int fl = m - PM.FloorCoral + FloorArt.Coral;
            Color32 w0 = C("c89a5e"), w1 = C("b0844c"), iron = C("5a5e68");
            const float W = 0.42f, H = 0.17f, D = 0.3f;
            mb.Box(new Vector3(0, H * 0.45f, 0), new Vector3(W - 0.03f, H * 0.86f, D - 0.03f), C("4a3420"));
            for (int k = 0; k < 3; k++)
            {
                float y = 0.03f + k * 0.055f;
                var c = k % 2 == 0 ? w0 : w1;
                foreach (int s in new[] { -1, 1 })
                {
                    mb.RoundBox(new Vector3(0, y, s * (D * 0.5f - 0.008f)), new Vector3(W, 0.044f, 0.016f), 0.004f, c, 1);
                    mb.RoundBox(new Vector3(s * (W * 0.5f - 0.008f), y, 0), new Vector3(0.016f, 0.044f, D - 0.034f), 0.004f, c,
                        1);
                }
            }
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                mb.RoundBox(new Vector3(sx * (W * 0.5f - 0.012f), H * 0.5f, sz * (D * 0.5f - 0.004f)),
                    new Vector3(0.036f, H + 0.01f, 0.016f), 0.004f, iron, 1);
            mb.Append(FloorArt.Sample(fl, W - 0.036f, D - 0.036f), Matrix4x4.Translate(new Vector3(0, H * 0.94f, 0)),
                new Color32(255, 255, 255, 255));
        }

        static void BuildBackdropPanel(MB mb, PM m)
        {
            mb.keepFlush = true;
            BackArt.Sample(mb, m - PM.BackClear);
        }

        static void BuildTableCase(MB mb)
        {
            // a very fancy suitcase: wine-red leather, gold piping, brass corners and latches, monogram plate
            Color32 lea = C("2e0812"), leaD = C("1a040a"), gold = C("e8c060"), brass = C("c89a40");
            mb.RoundBox(new Vector3(0, 0.225f, 0), new Vector3(0.62f, 0.42f, 0.15f), 0.03f, lea, 3);
            mb.RoundBox(new Vector3(0, 0.225f, 0), new Vector3(0.628f, 0.428f, 0.014f), 0.032f, gold, 3); // the split line
            foreach (var x in new[] { -1f, 1f }) foreach (var y in new[] { 0.025f, 0.425f })
                foreach (var z in new[] { -1f, 1f })
                    mb.RoundBox(new Vector3(x * 0.295f, y, z * 0.062f), new Vector3(0.05f, 0.05f, 0.04f), 0.012f, brass, 2);
            foreach (var x in new[] { -0.17f, 0.17f })
            {
                mb.RoundBox(new Vector3(x, 0.415f, 0.05f), new Vector3(0.06f, 0.035f, 0.03f), 0.008f, gold, 2);
                mb.Box(new Vector3(x, 0.405f, 0.067f), new Vector3(0.02f, 0.012f, 0.004f), leaD);
            }
            // handle on two gold mounts
            foreach (var x in new[] { -0.085f, 0.085f })
                mb.RoundBox(new Vector3(x, 0.44f, 0), new Vector3(0.03f, 0.025f, 0.04f), 0.008f, gold, 2);
            mb.Push(new Vector3(0, 0.445f, 0), Quaternion.Euler(-90, 0, 0));
            mb.Torus(Vector3.zero, 0.085f, 0.014f, 14, 6, leaD, 0.5f);
            mb.Pop();
            // monogram plate + engraved lines
            mb.RoundBox(new Vector3(0, 0.25f, 0.077f), new Vector3(0.12f, 0.06f, 0.006f), 0.01f, C("f0d070"), 1);
            mb.Box(new Vector3(0, 0.26f, 0.0805f), new Vector3(0.07f, 0.008f, 0.002f), C("8a6a20"));
            mb.Box(new Vector3(0, 0.243f, 0.0805f), new Vector3(0.045f, 0.006f, 0.002f), C("8a6a20"));
            // luggage tag on a string
            mb.Push(new Vector3(0.11f, 0.39f, 0.08f), Quaternion.Euler(0, 0, -14));
            mb.Box(new Vector3(0, -0.04f, 0), new Vector3(0.05f, 0.075f, 0.003f), C("f4ead0"));
            mb.Box(new Vector3(0, -0.025f, 0.002f), new Vector3(0.034f, 0.006f, 0.002f), C("2f8fb0"));
            mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.003f, 0.03f, 0.003f), C("8a7a5a"));
            mb.Pop();
            // feet
            foreach (var x in new[] { -0.22f, 0.22f })
                mb.Cylinder(new Vector3(x, -0.002f, 0), 0.012f, 0.014f, 0.014f, 8, brass);
        }

        static void BuildCleanTable(MB mb)
        {
            // the static part of the unfolded table (legs, lid and lamp are animated children, see CleanTableView)
            Color32 lea = C("2e0812"), gold = C("e8c060"), brass = C("c89a40");
            mb.RoundBox(new Vector3(0, 0.84f, 0.02f), new Vector3(1.04f, 0.04f, 0.58f), 0.012f, lea, 2);
            mb.Box(new Vector3(0, 0.861f, 0.02f), new Vector3(0.96f, 0.004f, 0.5f), C("0c2c1e"));                 // green felt
            mb.Box(new Vector3(0, 0.846f, -0.271f), new Vector3(1.05f, 0.03f, 0.008f), gold);
            mb.Box(new Vector3(0, 0.846f, 0.311f), new Vector3(1.05f, 0.03f, 0.008f), gold);
            foreach (var x in new[] { -0.521f, 0.521f })
                mb.Box(new Vector3(x, 0.846f, 0.02f), new Vector3(0.008f, 0.03f, 0.59f), gold);
            // where the halves meet
            mb.Box(new Vector3(0, 0.8625f, 0.02f), new Vector3(0.006f, 0.003f, 0.5f), gold);
            // turntable: brass base, wine velvet top
            mb.Cylinder(new Vector3(0, 0.862f, 0.04f), 0.022f, 0.155f, 0.15f, 28, brass);
            mb.Cylinder(new Vector3(0, 0.884f, 0.04f), 0.011f, 0.138f, 0.136f, 28, C("3a0614"));
            mb.Torus(new Vector3(0, 0.884f, 0.04f), 0.145f, 0.005f, 28, 5, gold);
            // brush caddy, front right
            mb.RoundBox(new Vector3(0.39f, 0.9f, -0.16f), new Vector3(0.14f, 0.08f, 0.08f), 0.01f, C("1a040a"), 2);
            for (int i = 0; i < 3; i++)
            {
                float x = 0.35f + i * 0.04f;
                mb.Cylinder(new Vector3(x, 0.92f, -0.16f), 0.11f, 0.008f, 0.007f, 6, C("b07a4a"));
                mb.Box(new Vector3(x, 1.04f, -0.16f), new Vector3(0.025f, 0.03f, 0.012f), i == 1 ? C("f4f0e4") : C("3a3a44"));
            }
            // nameplate
            mb.RoundBox(new Vector3(0, 0.842f, -0.296f), new Vector3(0.16f, 0.026f, 0.006f), 0.004f, C("f0d070"), 1);
        }
    }
}

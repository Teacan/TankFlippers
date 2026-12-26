using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;

namespace TF
{
    /// <summary>More life at the zoo: the Skyride (a cable car over the lake, for animals only), the keeper's round and the food
    /// terrace.</summary>
    public static partial class Locations
    {
        const float SkyX = 21.5f, SkyY = 9.4f, SkyHalf = 1.35f;
        static readonly float[] skyTowers = { 68.2f, 46.2f, 21.2f, -10.9f, -36.9f };

        /// <summary>The rope between two towers sags a little: height at z.</summary>
        static float RopeY(float z)
        {
            for (int i = 0; i + 1 < skyTowers.Length; i++)
            {
                float a = skyTowers[i], b = skyTowers[i + 1];
                if (z > a || z < b) continue;
                float u = (a - z) / (a - b);
                return SkyY - (a - b) * 0.09f * u * (1f - u);
            }
            return SkyY;
        }

        static void ZooExtras(Transform root, ZooView zv, System.Random r)
        {
            Skyride(root, zv);
            FoodTerrace(root);
            if (!Scenic) zv.Keeper(ZooLoop());
            // butterflies over the flowers
            foreach (var (x, z) in new[] { (-38.6f, 7.4f), (38.8f, 7.6f), (-21f, 20f), (21f, 20f), (-47f, 32f), (0f, 62f) })
                zv.Butterflies(new Vector3(x, 0, z), 3.4f, 0.5f, 1.9f, 5);
        }

        static void Skyride(Transform root, ZooView zv)
        {
            var mb = new MB();
            Color32 red = C("d8484a"), white = C("fbf6ea"), dark = C("3a4048");
            float front = skyTowers[0], back = skyTowers[skyTowers.Length - 1];
            for (int i = 0; i < skyTowers.Length; i++)
            {
                float z = skyTowers[i];
                bool end = i == 0 || i == skyTowers.Length - 1;
                mb.Cylinder(new Vector3(SkyX, 0, z), 0.4f, 0.5f, 0.44f, 14, C("b8ae98"));
                for (int k = 0; k < 6; k++)
                    mb.Cylinder(new Vector3(SkyX, 0.4f + k * 1.5f, z), 1.5f, 0.25f - k * 0.016f, 0.234f - k * 0.016f, 12, k % 2 == 0 ? red
                        : white);
                mb.Sphere(new Vector3(SkyX, SkyY + 0.62f, z), 0.2f, C("e8b83c"), 8, 12);
                if (!end)
                {
                    mb.RoundBox(new Vector3(SkyX, SkyY + 0.34f, z), new Vector3(SkyHalf * 2f + 0.5f, 0.2f, 0.26f), 0.06f, dark, 1);
                    foreach (var s in new[] { -1f, 1f })
                        foreach (var dz in new[] { -0.3f, 0.3f })
                        {
                            mb.Push(new Vector3(SkyX + s * SkyHalf, SkyY + 0.13f, z + dz), Quaternion.Euler(0, 0, 90f));
                            mb.Cylinder(new Vector3(0, -0.05f, 0), 0.1f, 0.12f, 0.12f, 12, C("8a8e94"));
                            mb.Pop();
                        }
                }
                else SkyWheel(root, zv, new Vector3(SkyX, SkyY - 0.05f, z));
                RoundCol(root, new Vector3(SkyX, 0, z), 0.42f, 5f);
            }
            // both ropes, and the way of the cabins: down on one side, round the wheel, back on the other
            var way = new List<Vector3>();
            foreach (var s in new[] { 1f, -1f })
            {
                var pts = new List<Vector3>();
                for (float z = front; z > back + 0.01f; z -= 1.75f) pts.Add(new Vector3(SkyX + s * SkyHalf, RopeY(z), z));
                pts.Add(new Vector3(SkyX + s * SkyHalf, SkyY, back));
                var rad = new List<float>();
                foreach (var _ in pts) rad.Add(0.028f);
                mb.Tube(pts, rad, 5, dark);
                if (s < 0) pts.Reverse();
                way.AddRange(pts);
                float end = s > 0 ? back : front;
                for (int k = 1; k < 8; k++)
                {
                    float a = k / 8f * Mathf.PI;
                    way.Add(new Vector3(SkyX + s * Mathf.Cos(a) * SkyHalf, SkyY, end - s * Mathf.Sin(a) * SkyHalf));
                }
            }
            NoShadow(EnvArt.Obj("SkyRope", mb, root, Vector3.zero, 0, false));
            zv.Skyride(way, new[] { (Kind.PandaSit, 0), (Kind.Goat, 1), (Kind.Penguin, 0), (Kind.Capybara, 0), (Kind.Sheep, 0),
                (Kind.Meerkat, 0),
                (Kind.Tortoise, 0), (Kind.Duck, 0) });
            InfoBoard(root, new Vector3(23.6f, 0.03f, 67.9f), 180, "THE SKYRIDE", "Animals only. Humans\nmay wave.", Kind.Penguin, 0.6f);
        }

        /// <summary>One of the two big wheels the rope runs round.</summary>
        static void SkyWheel(Transform root, ZooView zv, Vector3 at)
        {
            var mb = new MB();
            Color32 red = C("d8484a");
            mb.Torus(Vector3.zero, SkyHalf - 0.06f, 0.09f, 32, 7, red);
            for (int i = 0; i < 6; i++)
            {
                mb.Push(Vector3.zero, Quaternion.Euler(0, i * 60f, 0));
                mb.Box(new Vector3(0, 0, SkyHalf * 0.5f), new Vector3(0.1f, 0.1f, SkyHalf - 0.1f), C("fbf6ea"));
                mb.Pop();
            }
            mb.Cylinder(new Vector3(0, -0.14f, 0), 0.3f, 0.26f, 0.26f, 14, C("3a4048"));
            var go = EnvArt.Obj("SkyWheel", mb, root, at, 0, false);
            zv.Spin(go.transform, Vector3.up, 42f);
        }

        /// <summary>Beside the hippos: three stands, tables under parasols, lamps on a string.</summary>
        static void FoodTerrace(Transform root)
        {
            Kiosk(root, "HOT DIGGITY DOGS", new Vector3(32.2f, 0.03f, -20.4f), 90, C("f4d060"), C("d8484a"), 3);
            Kiosk(root, "SLOTH COFFEE", new Vector3(32.2f, 0.03f, -26.4f), 90, C("a87850"), C("6a4a34"), 3);
            Kiosk(root, "POLAR SCOOPS", new Vector3(32.2f, 0.03f, -32.4f), 90, C("a8d8f0"), C("4aa8d8"), 1);
            int n = 0;
            foreach (var (x, z) in new[] { (37.0f, -19.4f), (40.8f, -21.8f), (37.2f, -24.6f), (40.6f, -27.2f), (37.0f, -30.0f),
                (40.8f, -32.4f), (37.4f, -34.4f) })
                CafeTable(root, new Vector3(x, 0.03f, z), 60 + n++);
            var mb = new MB();
            var posts = new[] { new Vector3(35.0f, 0, -17.4f), new Vector3(42.3f, 0, -17.4f), new Vector3(42.3f, 0, -26.6f),
                new Vector3(42.3f, 0, -35.8f),
                new Vector3(35.0f, 0, -35.8f), new Vector3(35.0f, 0, -29.4f), new Vector3(35.0f, 0, -23.4f) };
            var cols = ZCols(root, "TerraceCol");
            foreach (var p in posts)
            {
                mb.Cylinder(p, 3.5f, 0.07f, 0.055f, 8, C("5a4630"));
                mb.Sphere(p + Vector3.up * 3.52f, 0.1f, C("e8b83c"), 6, 8);
                ZBox(cols, p + new Vector3(-0.08f, 0, 0), p + new Vector3(0.08f, 0, 0), 0, 3f, 0.16f);
            }
            Color32[] bulbs = { G("ffd23f"), G("ff8a6a"), G("7ad8f0"), G("9ae87a"), G("ff9ad0") };
            int b = 0;
            foreach (var (i, j) in new[] { (0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (6, 0), (6, 2), (0, 2), (5, 2), (4, 2) })
            {
                Vector3 a = posts[i] + Vector3.up * 3.42f, c = posts[j] + Vector3.up * 3.42f;
                float len = (c - a).magnitude;
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 10; k++)
                {
                    float u = k / 10f;
                    pts.Add(Vector3.Lerp(a, c, u) + Vector3.down * len * 0.22f * u * (1f - u));
                    rad.Add(0.012f);
                    if (k > 0 && k < 10) mb.Sphere(pts[k] + Vector3.down * 0.09f, 0.075f, bulbs[b++ % bulbs.Length], 6, 8);
                }
                mb.Tube(pts, rad, 4, C("3a3a40"));
            }
            NoShadow(EnvArt.Obj("TerraceLights", mb, root, Vector3.zero, 0, false));
            EnvArt.Obj("ZooBin", TrashBin(C("6a5a3a")), root, new Vector3(35.4f, 0.03f, -17.9f), 0);
        }
    }
}

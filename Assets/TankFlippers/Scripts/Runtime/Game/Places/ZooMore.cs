using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;
using Mode = TF.ZooView.Mode;

namespace TF
{
    /// <summary>The later pens of Wildwood Zoo: farm, kangaroos, sea lion show, capybaras in their hot spring, rhinos and ostriches,
    /// peacocks on the lawn, red pandas, the aviary, and right at the back tigers, goat mountain and bears.</summary>
    public static partial class Locations
    {
        static Vector3 P3(float x, float y, float z) => new Vector3(x, y, z);

        static void MorePens(Transform root, System.Random r, ZooView zv, MB gm)
        {
            FarmPen(root, r, zv, gm);
            RooPen(root, r, zv, gm);
            SeaLionPool(root, r, zv);
            HotSpring(root, r, zv, gm);
            RhinoPen(root, r, zv, gm);
            PeacockLawn(root, r, zv, gm);
            RedPandaTrees(root, r, zv, gm);
            Aviary(root, r, zv, gm);
            TigerTemple(root, r, zv, gm);
            GoatMountain(root, r, zv, gm);
            BearBrook(root, r, zv, gm);
            ZooCarousel(root, zv);
            foreach (var p in new[] { P3(-10f, 0, 27f), P3(-22.4f, 0, 36f) }) DuckFamily(zv, p);
        }

        /// <summary>A bale of straw, somewhere.</summary>
        static void Bale(MB mb, Vector3 at, float yaw, float s = 1f)
        {
            mb.Push(at, Quaternion.Euler(0, yaw, 0), Vector3.one * s);
            mb.RoundBox(P3(0, 0.36f, 0), P3(1.25f, 0.72f, 0.8f), 0.1f, C("e8cc6a"), 2);
            foreach (var x in new[] { -0.3f, 0.3f }) mb.Box(P3(x, 0.36f, 0), P3(0.05f, 0.75f, 0.83f), C("b0643a"));
            mb.Pop();
        }

        static void Trough(MB mb, Vector3 at, float yaw, float len, Color32 fill)
        {
            mb.Push(at, Quaternion.Euler(0, yaw, 0));
            Color32 wood = C("8a6242");
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Box(P3(0, 0.36f, s * 0.24f), P3(len, 0.34f, 0.06f), wood);
                mb.Box(P3(s * len * 0.5f, 0.3f, 0), P3(0.08f, 0.6f, 0.56f), Mats.Shade(wood, 0.85f));
            }
            mb.Box(P3(0, 0.34f, 0), P3(len, 0.24f, 0.44f), fill);
            mb.Pop();
        }

        // ================================================================== FARM
        static void FarmPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var pen = Rect.MinMaxRect(-57.8f, 69.7f, -36.9f, 84.6f);
            LogFence(root, 1.1f, C("f0ece0"), P3(-58.4f, 0, 69f), P3(-36.2f, 0, 69f), P3(-36.2f, 0, 85.2f), P3(-58.4f, 0, 85.2f));
            Patch(gm, P3(-50.6f, 0.012f, 79.4f), 7.4f, 5.2f, 3f, 0.06f, 101, ZooSand, C("a8c060"));
            Patch(gm, P3(-41.4f, 0.014f, 73.2f), 3.6f, 2.6f, 2.4f, 0.1f, 102, ZooSand2, C("a8c060"));
            var mb = new MB();
            FarmBarn(mb, P3(-52.4f, 0, 82.2f));
            Trough(mb, P3(-42.2f, 0, 72.8f), 0, 2.6f, C("e0c060"));
            Trough(mb, P3(-39.2f, 0, 78.8f), 90, 2.2f, C("7ac8dc"));
            Bale(mb, P3(-45.0f, 0, 82.6f), 10);
            Bale(mb, P3(-43.6f, 0, 82.9f), -14);
            Bale(mb, P3(-44.4f, 0.72f, 82.7f), 4);
            Bale(mb, P3(-42.4f, 0, 81.7f), 60);
            Bale(mb, P3(-56.6f, 0, 77.4f), 80);
            // a wheelbarrow nobody put away
            mb.Push(P3(-47.6f, 0, 80.6f), Quaternion.Euler(0, 35f, 0));
            mb.RoundBox(P3(0, 0.55f, 0), P3(0.72f, 0.34f, 1.0f), 0.08f, C("d8484a"), 1);
            mb.Sphere(P3(0, 0.72f, 0), P3(0.34f, 0.2f, 0.46f), C("9a6a3a"), 6, 10);
            mb.Push(P3(0, 0.22f, 0.66f), Quaternion.Euler(0, 0, 90f));
            mb.Cylinder(P3(0, -0.05f, 0), 0.1f, 0.21f, 0.21f, 14, C("3a3a40"));
            mb.Pop();
            foreach (var s in new[] { -1f, 1f })
            {
                HouseArt.Beam(mb, P3(s * 0.28f, 0.4f, 0.6f), P3(s * 0.34f, 0.72f, -1.15f), 0.06f, 0.06f, C("a87c50"));
                mb.Cylinder(P3(s * 0.28f, 0, -0.42f), 0.42f, 0.03f, 0.03f, 6, C("8a8e94"));
            }
            mb.Pop();
            var go = EnvArt.Obj("FarmBarn", mb, root, Vector3.zero, 0, false);
            Label(go.transform, "EE-I-EE-I-OH", P3(-52.4f, 3.05f, 79.86f), 180, 0.42f, H("fff4d8"));
            WindPump(root, zv, P3(-39.0f, 0, 83.0f));
            var no = new List<Vector3> { P3(-54.4f, 82.2f, 2.9f), P3(-50.4f, 82.2f, 2.9f), P3(-44.2f, 82.6f, 1.5f), P3(-42.2f, 72.8f, 0.9f),
                P3(-39.2f, 78.8f, 0.9f),
                P3(-56.6f, 77.4f, 0.8f), P3(-47.6f, 80.6f, 0.8f), P3(-39.0f, 83.0f, 0.9f) };
            for (int i = 0; i < 5; i++) zv.Add(Kind.Goat, Mode.Walk, pen, 0, i > 3 ? 0.72f : 1.15f, no, null, float.NaN, i);
            for (int i = 0; i < 5; i++) zv.Add(Kind.Sheep, Mode.Walk, pen, 0, i > 3 ? 0.7f : 1.25f, no);
            for (int i = 0; i < 3; i++) zv.Add(Kind.Llama, Mode.Walk, pen, 0, i > 1 ? 1.0f : 1.5f, no, null, float.NaN, i);
            InfoBoard(root, P3(-47.2f, 0.03f, 68.2f), 180, "PETTING FARM", "The goats pet back.\nCheck your pockets after.", Kind.Goat,
                0.5f);
            InfoBoard(root, P3(-35.4f, 0.03f, 77.0f), 90, "LLAMAS", "Spitting distance: this one.", Kind.Llama, 0.36f);
        }

        static void FarmBarn(MB mb, Vector3 at)
        {
            Color32 red = C("c23b30"), white = C("fbf6ea"), roof = C("5a5f6c");
            const float W = 6.4f, D = 4.2f, Hh = 2.7f;
            mb.Push(at, Quaternion.identity);
            mb.Box(P3(0, Hh * 0.5f, 0), P3(W, Hh, D), red);
            for (float x = -W * 0.5f + 0.4f; x < W * 0.5f; x += 0.42f)
                mb.Box(P3(x, Hh * 0.5f, 0), P3(0.03f, Hh, D + 0.03f), Mats.Shade(red, 0.86f));
            // a gambrel roof: steep below, flat above; the gable is boarded up in red
            foreach (var s in new[] { -1f, 1f })
            {
                HouseArt.Beam(mb, P3(s * (W * 0.5f + 0.3f), Hh - 0.1f, 0), P3(s * W * 0.33f, Hh + 1.2f, 0), D + 0.7f, 0.14f, roof);
                HouseArt.Beam(mb, P3(s * W * 0.34f, Hh + 1.14f, 0), P3(0, Hh + 1.95f, 0), D + 0.7f, 0.14f, Mats.Shade(roof, 1.12f));
                float z = s * (D * 0.5f - 0.03f);
                mb.QuadFace(P3(-W * 0.5f, Hh, z), P3(-W * 0.33f, Hh + 1.15f, z), P3(W * 0.33f, Hh + 1.15f, z), P3(W * 0.5f, Hh, z), red,
                    true);
                mb.QuadFace(P3(-W * 0.33f, Hh + 1.15f, z), P3(0, Hh + 1.9f, z), P3(0, Hh + 1.9f, z), P3(W * 0.33f, Hh + 1.15f, z), red,
                    true);
                mb.Box(P3(s * W * 0.5f, Hh * 0.5f, -D * 0.5f), P3(0.16f, Hh, 0.12f), white);
            }
            float f = -D * 0.5f - 0.04f;
            mb.Box(P3(0, 1.05f, f), P3(2.6f, 2.1f, 0.08f), Mats.Shade(red, 0.8f));
            foreach (var x in new[] { -1.3f, 0f, 1.3f }) mb.Box(P3(x, 1.05f, f - 0.05f), P3(0.12f, 2.1f, 0.05f), white);
            mb.Box(P3(0, 2.12f, f - 0.05f), P3(2.75f, 0.13f, 0.05f), white);
            foreach (var x in new[] { -0.65f, 0.65f }) foreach (var s in new[] { -1f, 1f })
            {
                mb.Push(P3(x, 1.05f, f - 0.05f), Quaternion.Euler(0, 0, s * 58f));
                mb.Box(Vector3.zero, P3(2.3f, 0.1f, 0.04f), white);
                mb.Pop();
            }
            mb.Box(P3(0, Hh + 1.05f, f + 0.02f), P3(0.9f, 0.9f, 0.08f), white);
            mb.Box(P3(0, Hh + 1.05f, f - 0.03f), P3(0.72f, 0.72f, 0.06f), C("3a2a22"));
            mb.Sphere(P3(0, Hh + 0.86f, f - 0.05f), P3(0.34f, 0.2f, 0.12f), C("e8cc6a"), 6, 10);
            mb.Cylinder(P3(0, Hh + 1.95f, 0), 0.75f, 0.03f, 0.03f, 6, C("3a3a40"));
            mb.Pop();
        }

        /// <summary>A wind wheel on a lattice mast, turning.</summary>
        static void WindPump(Transform root, ZooView zv, Vector3 at)
        {
            var mb = new MB();
            Color32 steel = C("b8c0c8");
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                mb.Tube(new[] { P3(sx * 0.62f, 0, sz * 0.62f), P3(sx * 0.1f, 5.6f, sz * 0.1f) }, new[] { 0.05f, 0.04f }, 6, steel);
            for (int i = 1; i < 5; i++)
            {
                float y = i * 1.1f, q = Mathf.Lerp(0.62f, 0.1f, y / 5.6f);
                mb.Box(P3(0, y, q), P3(q * 2f, 0.05f, 0.04f), steel);
                mb.Box(P3(0, y, -q), P3(q * 2f, 0.05f, 0.04f), steel);
                mb.Box(P3(q, y, 0), P3(0.04f, 0.05f, q * 2f), steel);
                mb.Box(P3(-q, y, 0), P3(0.04f, 0.05f, q * 2f), steel);
            }
            mb.Box(P3(0, 5.75f, 0.75f), P3(0.05f, 0.05f, 1.6f), steel);
            mb.Box(P3(0, 5.78f, 1.6f), P3(0.05f, 0.62f, 0.8f), C("d8484a"));
            EnvArt.Obj("WindPump", mb, root, at, 0, false);
            var w = new MB();
            w.Sphere(Vector3.zero, 0.13f, C("d8484a"), 7, 9);
            for (int i = 0; i < 12; i++)
            {
                w.Push(Vector3.zero, Quaternion.Euler(0, 0, i * 30f));
                w.Push(P3(0, 0.68f, 0), Quaternion.Euler(0, 28f, 0));
                w.Box(Vector3.zero, P3(0.28f, 0.95f, 0.025f), i % 2 == 0 ? C("f4f0e6") : C("dfe4e8"));
                w.Pop();
                w.Pop();
            }
            var wheel = EnvArt.Obj("WindWheel", w, root, at + P3(0, 5.75f, -0.24f), 0, false);
            zv.Spin(wheel.transform, Vector3.forward, 70f);
        }

        // ================================================================== KANGAROOS
        static void Gum(Transform root, System.Random r, Vector3 at, float h)
        {
            var mb = new MB();
            Color32 bark = C("e8dcc8"), leaf = C("7aa878");
            mb.Tube(new[] { Vector3.zero, P3(0.15f, h * 0.4f, 0), P3(-0.1f, h * 0.7f, 0.1f), P3(0.2f, h * 0.92f, 0.1f) },
                new[] { 0.24f, 0.17f, 0.12f, 0.06f }, 9, bark);
            mb.Tube(new[] { P3(0.1f, h * 0.45f, 0), P3(0.9f, h * 0.75f, 0.3f) }, new[] { 0.1f, 0.04f }, 7, bark);
            foreach (var y in new[] { 0.12f, 0.27f, 0.39f }) mb.Sphere(P3(0.1f, h * y, 0.12f), P3(0.12f, 0.2f, 0.1f), C("b89a80"), 5, 8);
            foreach (var (x, y, z, s) in new[] { (0.2f, 0.98f, 0.1f, 0.24f), (-0.5f, 0.86f, 0.3f, 0.17f), (1.0f, 0.8f, 0.3f, 0.17f),
                (0.3f, 0.86f, -0.6f, 0.16f) })
                mb.Sphere(P3(x, h * y, z), P3(h * s, h * s * 0.55f, h * s), Mats.Shade(leaf, 0.9f + 0.22f * (float)r.NextDouble()), 7, 11);
            TreeObj(root, mb, at, (float)r.NextDouble() * 360f, "Gum");
        }

        static void RooPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var pen = Rect.MinMaxRect(36.9f, 69.7f, 57.8f, 84.6f);
            LogFence(root, 1.35f, C("b8764a"), P3(58.4f, 0, 85.2f), P3(36.2f, 0, 85.2f), P3(36.2f, 0, 69f), P3(58.4f, 0, 69f));
            Patch(gm, P3(47.3f, 0.012f, 77.1f), 10.9f, 7.8f, 5f, 0.03f, 111, C("d8885a"), C("c8b06a"));
            Patch(gm, P3(44.0f, 0.02f, 74.4f), 4.4f, 2.6f, 2.4f, 0.1f, 112, C("e09a68"), C("d8885a"));
            PondPatch(gm, P3(53.4f, 0.02f, 72.8f), 2.3f, 1.5f, 113, C("b87a50"));
            Gum(root, r, P3(39.6f, 0, 82.4f), 6.4f);
            Gum(root, r, P3(56.0f, 0, 78.6f), 5.6f);
            var bm = new MB();
            Color32 ayers = C("c8603a");
            Boulder(bm, P3(50.6f, 0.7f, 82.4f), P3(3.6f, 1.6f, 1.6f), r, ayers, 0);
            Boulder(bm, P3(47.4f, 0.4f, 83.0f), P3(1.6f, 1.0f, 1.1f), r, ayers, 0);
            Boulder(bm, P3(40.2f, 0.2f, 72.0f), P3(0.8f, 0.6f, 0.7f), r, ayers, 0);
            foreach (var (x, z, h) in new[] { (45.0f, 81.2f, 1.7f), (43.6f, 82.2f, 1.1f) })
                for (int k = 0; k < 4; k++)
                    bm.Cylinder(P3(x, h * k * 0.24f, z), h * 0.3f, 0.42f - k * 0.1f, 0.3f - k * 0.08f, 9,
                        Mats.Shade(C("b06a44"), 1f - k * 0.04f));
            // a road sign, of course
            bm.Cylinder(P3(38.6f, 0, 70.6f), 1.9f, 0.05f, 0.05f, 8, C("8a8e94"));
            bm.Push(P3(38.6f, 2.15f, 70.6f), Quaternion.Euler(0, -52f, 45f));
            bm.RoundBox(Vector3.zero, P3(1.0f, 1.0f, 0.05f), 0.02f, C("f4c22a"), 1);
            bm.Box(P3(0, 0, -0.028f), P3(0.9f, 0.9f, 0.02f), C("2a2a30"));
            bm.Box(P3(0, 0, -0.04f), P3(0.84f, 0.84f, 0.02f), C("f4c22a"));
            bm.Pop();
            bm.keepFlush = true;
            BlendArt.Put(bm, "ZKangaroo", P3(38.6f, 1.76f, 70.6f) + Quaternion.Euler(0, -52f, 0) * P3(0, 0, -0.07f),
                Quaternion.Euler(0, 38f, 0) * Quaternion.Euler(0, 0, 0), 0.7f,
                C("2a2a30"));
            EnvArt.Obj("RooRocks", bm, root, Vector3.zero, 0, false);
            var no = new List<Vector3> { P3(50.6f, 82.4f, 3.4f), P3(47.4f, 83.0f, 1.8f), P3(45.0f, 81.2f, 0.8f), P3(43.6f, 82.2f, 0.8f),
                P3(39.6f, 82.4f, 0.8f), P3(56.0f, 78.6f, 0.8f),
                P3(53.4f, 72.8f, 1.9f), P3(40.2f, 72.0f, 0.9f), P3(38.6f, 70.6f, 0.5f) };
            for (int i = 0; i < 6; i++)
                zv.Add(i % 3 == 1 ? Kind.KangarooMum : Kind.Kangaroo, Mode.Walk, pen, 0, i == 5 ? 0.85f : i == 0 ? 1.75f : 1.5f, no);
            InfoBoard(root, P3(47.2f, 0.03f, 68.2f), 180, "KANGAROOS", "Built-in pockets.\nNature's finest cargo pants.", Kind.Kangaroo,
                0.4f);
            InfoBoard(root, P3(35.4f, 0.03f, 79.0f), -90, "KANGAROOS", "They can't walk backwards.\nNever had a reason to.",
                Kind.KangarooMum, 0.4f);
        }

        // ================================================================== SEA LIONS
        static void SeaLionPool(Transform root, System.Random r, ZooView zv)
        {
            const float wy = 1.25f, top = 1.5f;
            var pool = Rect.MinMaxRect(-19.6f, 47.3f, -7.35f, 65.1f);
            GlassFence(root, 0.35f, 2.1f, C("dce8ee"), P3(-28.4f, 0, 46.9f), P3(-7f, 0, 46.9f), P3(-7f, 0, 65.5f), P3(-28.4f, 0, 65.5f));
            RockWall(root, r, P3(-28.7f, 0, 46.9f), P3(-28.7f, 0, 65.5f), 2.6f, ZooRock, 0.6f);
            var bm = new MB();
            Color32 stone = C("d8ccb4"), wet = C("b8a88c");
            bm.Box(P3(pool.center.x, 0.03f, pool.center.y), P3(pool.width, 0.06f, pool.height), C("5ab8dc"));
            bm.Box(P3(-19.75f, wy * 0.5f, 56.2f), P3(0.3f, wy, 18.2f), C("9ad4e8"));
            bm.Box(P3(-24.0f, top * 0.5f, 56.2f), P3(8.3f, top, 18.2f), stone);
            for (int i = 0; i < 15; i++)
                Boulder(bm, P3(-20.1f + 0.25f * Mathf.Sin(i * 2.1f), top * 0.62f, 47.8f + i * 1.2f), P3(0.7f, 0.86f, 0.8f), r,
                    i % 2 == 0 ? wet
                        : ZooRock, 0.1f);
            foreach (var (x, z, s) in new[] { (-26.6f, 49.4f, 1.3f), (-26.8f, 63.2f, 1.4f), (-24.6f, 48.6f, 0.8f) })
                Boulder(bm, P3(x, top + 0.2f, z), P3(s, s * 0.8f, s), r, ZooRock, 0.2f);
            // the stage, and a wave painted on boards behind it
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                bm.Push(P3(-22.6f, top + 0.2f, 56.2f), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0));
                bm.Box(P3(0, 0, 1.12f), P3(0.45f, 0.4f, 0.08f), i % 2 == 0 ? C("e0484a") : C("fbf6ea"));
                bm.Pop();
            }
            bm.Cylinder(P3(-22.6f, top, 56.2f), 0.4f, 1.12f, 1.12f, 24, C("fbf6ea"));
            bm.Cylinder(P3(-22.6f, top + 0.4f, 56.2f), 0.05f, 1.22f, 1.22f, 24, C("ffd23f"));
            for (int i = 0; i < 9; i++)
            {
                float z = 52.0f + i * 1.05f, h = 2.7f + 0.55f * Mathf.Sin(i * 1.1f);
                bm.Cylinder(P3(-27.6f, top, z), h, 0.6f, 0.6f, 12, i % 2 == 0 ? C("3a94c8") : C("4aa8d8"));
                bm.Sphere(P3(-27.6f, top + h, z), P3(0.6f, 0.34f, 0.6f), C("f4fbff"), 7, 12);
            }
            bm.RoundBox(P3(-26.86f, top + 2.05f, 56.2f), P3(0.12f, 1.25f, 6.4f), 0.05f, C("fff4d8"), 1);
            // a hoop above the water
            bm.Tube(new[] { P3(-12.6f, 0, 51.0f), P3(-12.6f, 3.2f, 51.0f), P3(-12.6f, 3.55f, 51.4f) }, new[] { 0.07f, 0.06f, 0.05f }, 8,
                C("8a8e94"));
            bm.Push(P3(-12.6f, 2.75f, 51.9f), Quaternion.Euler(90f, 0, 0));
            bm.Torus(Vector3.zero, 0.78f, 0.07f, 26, 8, C("ff8a3a"));
            bm.Pop();
            // the keeper's bucket, empty again
            bm.Cylinder(P3(-21.4f, top, 59.4f), 0.34f, 0.16f, 0.2f, 14, C("c8ccd0"));
            bm.Sphere(P3(-21.4f, top + 0.3f, 59.4f), P3(0.17f, 0.06f, 0.17f), C("6a8a9a"), 5, 10);
            var go = EnvArt.Obj("SeaLionStage", bm, root, Vector3.zero, 0, false);
            Label(go.transform, "SEA LION SHOW", P3(-26.78f, top + 2.26f, 56.2f), 90, 0.72f, H("d8484a"));
            Label(go.transform, "DAILY, ALL DAY, WHENEVER THEY FEEL LIKE IT", P3(-26.78f, top + 1.7f, 56.2f), 90, 0.2f, H("3a5a7a"));
            if (sealWater == null)
            {
                sealWater = Mats.Glass();
                sealWater.SetColor("_Tint", new Color(0.2f, 0.62f, 0.84f, 0.36f));
            }
            var wm = new MB();
            void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => wm.QuadFace(a, b, c, d, C("ffffff"));
            Q(P3(pool.xMin, wy, pool.yMin), P3(pool.xMin, wy, pool.yMax), P3(pool.xMax, wy, pool.yMax), P3(pool.xMax, wy, pool.yMin));
            Q(P3(pool.xMax, 0.05f, pool.yMin), P3(pool.xMax, wy, pool.yMin), P3(pool.xMax, wy, pool.yMax), P3(pool.xMax, 0.05f, pool.yMax));
            Q(P3(pool.xMin, 0.05f, pool.yMin), P3(pool.xMin, wy, pool.yMin), P3(pool.xMax, wy, pool.yMin), P3(pool.xMax, 0.05f, pool.yMin));
            Q(P3(pool.xMin, 0.05f, pool.yMax), P3(pool.xMax, 0.05f, pool.yMax), P3(pool.xMax, wy, pool.yMax), P3(pool.xMin, wy, pool.yMax));
            Mats.MakeObj("SeaLionWater", wm.ToMesh("sealwater"), sealWater, root, false);
            for (int i = 0; i < 4; i++)
                zv.Add(Kind.SeaLion, Mode.Cruise, pool, 0.55f, i == 3 ? 1.3f : 2.0f, null, null, float.NaN, i == 3 ? 1 : 0);
            var star = zv.Add(Kind.SeaLion, Mode.Show, Rect.MinMaxRect(-24f, 55f, -21f, 57.5f), top + 0.45f, 2.1f, null,
                P3(-22.7f, 0, 56.2f), 90);
            star.prop = Ball(zv);
            foreach (var (x, z, y, s) in new[] { (-23.6f, 51.4f, 60f, 1.95f), (-22.2f, 61.6f, 130f, 2.05f), (-25.4f, 60.6f, 95f, 1.8f),
                (-22.4f, 49.8f, 80f, 1.0f), (-24.6f, 53.0f, 110f, 0.95f) })
                zv.Add(Kind.SeaLion, Mode.Show, new Rect(x - 1f, z - 1f, 2f, 2f), top, s, null, P3(x, 0, z), y, s < 1.2f ? 1 : 0);
            zv.Ripple(P3(-12f, wy + 0.02f, 60f), 1.3f);
            zv.Ripple(P3(-15f, wy + 0.02f, 52f), 1.3f);
            InfoBoard(root, P3(-6.1f, 0.03f, 61.6f), 90, "SEA LIONS", "Works for fish.\nRefuses overtime.", Kind.SeaLion, 0.42f);
            InfoBoard(root, P3(-13.4f, 0.03f, 66.4f), 0, "SPLASH ZONE", "Rows 1 to 10.\nThere are no rows.", Kind.SeaLion, 0.42f);
        }

        static Transform Ball(ZooView zv)
        {
            var mb = new MB();
            Color32[] cs = { C("e0484a"), C("fbf6ea"), C("3a94c8"), C("fbf6ea"), C("ffd23f"), C("fbf6ea") };
            const int N = 24, M = 12;
            const float R = 0.21f;
            Vector3 S(int i, int j)
            {
                float a = i * Mathf.PI * 2f / N, b = j * Mathf.PI / M;
                return P3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * R;
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    int v = mb.V.Count;
                    foreach (var p in new[] { S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1) })
                        mb.Vert(p, p.normalized, Vector2.zero, cs[i / 4]);
                    mb.Tri(v, v + 1, v + 2);
                    mb.Tri(v, v + 2, v + 3);
                }
            return zv.Prop("Ball", mb);
        }

        // ================================================================== CAPYBARAS
        static void HotSpring(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var c = P3(18.4f, 0, 55.4f);
            LogFence(root, 0.95f, C("a8b04a"), P3(29.1f, 0, 46.9f), P3(7f, 0, 46.9f), P3(7f, 0, 65.5f), P3(29.1f, 0, 65.5f),
                P3(29.1f, 0, 46.9f));
            Patch(gm, P3(18f, 0.012f, 56.2f), 10.6f, 8.9f, 5f, 0.03f, 121, C("a8cc6a"), C("8ac05a"));
            Patch(gm, c + Vector3.up * 0.02f, 7.4f, 5.6f, 2.3f, 0.08f, 122, C("cbbf9e"), C("b8c87a"));
            PondPatch(gm, c + Vector3.up * 0.02f, 5.6f, 3.9f, 123, C("a89c88"));
            var bm = new MB();
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                Boulder(bm, c + P3(Mathf.Cos(a) * 6.3f, 0.1f, Mathf.Sin(a) * 4.5f), P3(0.72f, 0.42f + 0.2f * (i % 3 == 0 ? 1 : 0), 0.6f), r,
                    i % 2 == 0 ? ZooRock : C("8e8878"), 0.3f);
            }
            // a spout of hot water out of a bamboo pipe, over a pile of stones
            Boulder(bm, P3(18.4f, 0.8f, 61.0f), P3(2.2f, 1.5f, 1.3f), r, C("8e8878"), 0.4f);
            Boulder(bm, P3(16.6f, 0.5f, 60.8f), P3(1.3f, 1.0f, 1.0f), r, ZooRock, 0.4f);
            Boulder(bm, P3(20.4f, 0.5f, 60.9f), P3(1.4f, 1.1f, 1.0f), r, ZooRock, 0.4f);
            bm.Tube(new[] { P3(18.4f, 2.3f, 61.2f), P3(18.4f, 2.0f, 59.7f) }, new[] { 0.14f, 0.14f }, 10, C("a8c04a"));
            bm.Tube(new[] { P3(18.4f, 1.98f, 59.68f), P3(18.4f, 1.5f, 59.3f), P3(18.4f, 0.05f, 59.1f) }, new[] { 0.09f, 0.11f, 0.17f }, 9,
                C("cceef4"));
            Bamboo(bm, r, P3(10.0f, 0, 63.4f), 1.6f, 0.9f, 26, 4.6f);
            Bamboo(bm, r, P3(26.6f, 0, 63.2f), 1.7f, 1.0f, 28, 5.0f);
            foreach (var (x, z) in new[] { (11.0f, 58.6f), (25.6f, 52.0f) }) StoneLantern(bm, P3(x, 0, z));
            // towels on a bench, a rubber duck
            bm.Box(P3(24.4f, 0.42f, 59.6f), P3(1.7f, 0.09f, 0.5f), C("b08a5c"));
            foreach (var x in new[] { 23.7f, 25.1f }) bm.Box(P3(x, 0.2f, 59.6f), P3(0.1f, 0.4f, 0.44f), C("8a6242"));
            for (int i = 0; i < 3; i++)
            {
                bm.RoundBox(P3(23.9f, 0.53f + i * 0.12f, 59.6f), P3(0.52f, 0.12f, 0.38f), 0.05f, i % 2 == 0 ? C("fbf6ea") : C("f0a0b0"), 1);
                bm.RoundBox(P3(24.8f, 0.53f + i * 0.12f, 59.6f), P3(0.52f, 0.12f, 0.38f), 0.05f, i % 2 == 0 ? C("8ad0d8") : C("fbf6ea"), 1);
            }
            EnvArt.Obj("HotSpring", bm, root, Vector3.zero, 0, false);
            Cherry(root, r, P3(9.8f, 0, 50.4f), 4.6f);
            Cherry(root, r, P3(26.8f, 0, 57.6f), 4.2f);
            // five in the tub, each with an orange on its head
            foreach (var (x, z, y, s) in new[] { (15.0f, 55.0f, 150f, 1.3f), (17.2f, 53.4f, 185f, 1.35f), (19.8f, 53.2f, 172f, 1.25f),
                (22.0f, 54.8f, 215f, 1.3f), (18.2f, 56.6f, 195f, 0.8f) })
            {
                var b = zv.Add(Kind.Capybara, Mode.Soak, new Rect(x - 1f, z - 1f, 2f, 2f), -0.2f * s + 0.03f, s, null, P3(x, 0, z), y);
                Orange(b.g.head, P3(0, 0.094f, 0.075f), 0.052f);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, q = 0.35f + 0.55f * (float)r.NextDouble();
                zv.Bob(Orange(zv.Holder(c + P3(Mathf.Cos(a) * 4.9f * q, 0.09f, Mathf.Sin(a) * 3.2f * q + 0.5f)), Vector3.zero, 0.075f), 7f);
            }
            for (int i = 0; i < 6; i++) zv.Steam(c + P3(Mathf.Cos(i * 1.05f) * 3.4f, 0.1f, Mathf.Sin(i * 1.05f) * 2.2f));
            var pen = Rect.MinMaxRect(7.6f, 47.5f, 28.5f, 65.0f);
            var no = new List<Vector3> { P3(18.4f, 55.4f, 5.9f), P3(14.6f, 55.4f, 3.6f), P3(22.2f, 55.4f, 3.6f), P3(18.4f, 61.0f, 2.6f),
                P3(10.0f, 63.4f, 1.9f), P3(26.6f, 63.2f, 2.0f),
                P3(11.0f, 58.6f, 0.6f), P3(25.6f, 52.0f, 0.6f), P3(24.4f, 59.6f, 1.1f), P3(9.8f, 50.4f, 0.7f), P3(26.8f, 57.6f, 0.7f) };
            foreach (var (x, z, s) in new[] { (10.4f, 55.0f, 1.3f), (13.0f, 49.0f, 1.2f), (23.6f, 49.4f, 1.3f), (12.0f, 61.0f, 0.75f),
                (11.4f, 53.4f, 0.7f) })
                zv.Add(Kind.Capybara, Mode.Walk, pen, 0, s, no, P3(x, 0, z));
            InfoBoard(root, P3(6.1f, 0.03f, 56.8f), -90, "CAPYBARAS", "Nothing to do today.\nAlready behind schedule.", Kind.Capybara,
                0.5f);
            InfoBoard(root, P3(15.4f, 0.03f, 66.4f), 0, "HOT SPRING", "38 degrees. Bring your own orange.", Kind.Capybara, 0.5f);
        }

        static Transform Orange(Transform on, Vector3 at, float rad)
        {
            var mb = new MB();
            mb.Sphere(Vector3.zero, rad, C("ff9a2a"), 9, 14);
            mb.Cylinder(P3(0, rad * 0.95f, 0), rad * 0.3f, rad * 0.1f, rad * 0.08f, 6, C("6a5030"));
            mb.Push(P3(0, rad * 1.1f, 0), Quaternion.Euler(-24f, 40f, 0));
            mb.Sphere(P3(0, 0, rad * 0.5f), P3(rad * 0.28f, rad * 0.07f, rad * 0.5f), C("5aa83a"), 5, 8);
            mb.Pop();
            var t = Mats.MakeObj("Orange", mb.ToMesh("orange"), Mats.Vertex, on, false).transform;
            t.localPosition = at;
            return t;
        }

        static void StoneLantern(MB mb, Vector3 p)
        {
            Color32 st = C("b8b4a6");
            mb.Cylinder(p, 0.16f, 0.34f, 0.3f, 6, st);
            mb.Cylinder(p + P3(0, 0.16f, 0), 0.66f, 0.12f, 0.1f, 8, st);
            mb.Cylinder(p + P3(0, 0.82f, 0), 0.12f, 0.2f, 0.32f, 6, st);
            mb.Cylinder(p + P3(0, 0.94f, 0), 0.32f, 0.2f, 0.2f, 6, G("ffe0a0"));
            mb.Cylinder(p + P3(0, 1.26f, 0), 0.3f, 0.5f, 0.08f, 6, Mats.Shade(st, 0.9f));
            mb.Sphere(p + P3(0, 1.6f, 0), 0.09f, st, 6, 8);
        }

        static void Cherry(Transform root, System.Random r, Vector3 at, float h)
        {
            var mb = new MB();
            Color32 bark = C("6a4a42");
            mb.Tube(new[] { Vector3.zero, P3(0.2f, h * 0.3f, 0), P3(-0.1f, h * 0.55f, 0.1f) }, new[] { 0.24f, 0.18f, 0.12f }, 9, bark);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + 0.3f;
                var e = P3(Mathf.Cos(a) * h * 0.32f, h * (0.72f + 0.12f * (i % 2)), Mathf.Sin(a) * h * 0.32f);
                mb.Tube(new[] { P3(0, h * 0.5f, 0.05f), e }, new[] { 0.09f, 0.03f }, 6, bark);
                mb.Sphere(e, P3(h * 0.21f, h * 0.15f, h * 0.21f), Mats.Shade(C("ffb0cc"), 0.94f + 0.1f * (float)r.NextDouble()), 7, 11);
            }
            mb.Sphere(P3(0, h * 0.92f, 0), P3(h * 0.27f, h * 0.18f, h * 0.27f), C("ffc4da"), 8, 12);
            TreeObj(root, mb, at, 0, "Cherry");
        }

        // ================================================================== RHINOS + OSTRICHES
        static void RhinoPen(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var pen = Rect.MinMaxRect(-57.9f, 47.6f, -36.9f, 64.9f);
            LogFence(root, 1.45f, ZooWood, P3(-58.4f, 0, 46.9f), P3(-36.2f, 0, 46.9f), P3(-36.2f, 0, 65.5f), P3(-58.4f, 0, 65.5f));
            Patch(gm, P3(-47.3f, 0.012f, 56.2f), 10.9f, 9.0f, 5f, 0.03f, 131, C("d8c07e"), C("b4c060"));
            Patch(gm, P3(-52.4f, 0.02f, 51.8f), 4.0f, 2.8f, 2.3f, 0.12f, 132, C("8a6844"), C("a88458"));
            PondPatch(gm, P3(-41.0f, 0.02f, 62.2f), 2.5f, 1.7f, 133, C("a88a54"));
            Acacia(root, r, P3(-56.0f, 0, 62.6f), 5.2f);
            Acacia(root, r, P3(-39.4f, 0, 50.0f), 4.6f);
            var bm = new MB();
            Boulder(bm, P3(-49.6f, 0.4f, 63.8f), P3(1.4f, 1.1f, 0.9f), r, ZooRed);
            Boulder(bm, P3(-57.0f, 0.3f, 56.0f), P3(0.8f, 0.8f, 1.1f), r, ZooRed);
            for (int k = 0; k < 4; k++)
                bm.Cylinder(P3(-44.4f, k * 0.52f, 63.6f), 0.62f, 0.75f - k * 0.17f, 0.56f - k * 0.15f, 9,
                    Mats.Shade(C("b8703e"), 1f - k * 0.04f));
            // a scratching post, and the eggs of the ostriches
            bm.Cylinder(P3(-46.6f, 0, 54.0f), 1.5f, 0.24f, 0.22f, 12, C("7a5636"));
            foreach (var y in new[] { 0.5f, 0.8f, 1.1f }) bm.Torus(P3(-46.6f, y, 54.0f), 0.24f, 0.05f, 18, 6, C("d8bc84"));
            bm.Torus(P3(-54.6f, 0.05f, 58.8f), 0.7f, 0.16f, 20, 6, C("c8a868"));
            for (int i = 0; i < 5; i++)
                bm.Sphere(P3(-54.6f + 0.3f * Mathf.Cos(i * 1.26f), 0.16f, 58.8f + 0.3f * Mathf.Sin(i * 1.26f)), P3(0.13f, 0.17f, 0.13f),
                    C("f6ecd4"), 7, 9);
            EnvArt.Obj("RhinoRocks", bm, root, Vector3.zero, 0, false);
            var no = new List<Vector3> { P3(-41.0f, 62.2f, 1.8f), P3(-56.0f, 62.6f, 0.9f), P3(-39.4f, 50.0f, 0.9f), P3(-49.6f, 63.8f, 1.4f),
                P3(-57.0f, 56.0f, 1.0f), P3(-44.4f, 63.6f, 1.0f),
                P3(-46.6f, 54.0f, 0.5f), P3(-54.6f, 58.8f, 0.9f) };
            zv.Add(Kind.Rhino, Mode.Walk, pen, 0, 3.3f, no, P3(-42.6f, 0, 55.6f), 70);
            zv.Add(Kind.Rhino, Mode.Walk, pen, 0, 3.0f, no, P3(-51.4f, 0, 52.4f), 30);
            zv.Add(Kind.Rhino, Mode.Walk, pen, 0, 1.6f, no, P3(-48.6f, 0, 50.0f), 60);
            for (int i = 0; i < 4; i++)
                zv.Add(Kind.Ostrich, Mode.Walk, pen, 0, i == 3 ? 1.5f : 2.15f, no, null, float.NaN, i % 3 == 1 ? 1 : 0);
            InfoBoard(root, P3(-35.4f, 0.03f, 57.0f), 90, "RHINOS", "Bad eyesight. At this weight,\nthat's your problem.", Kind.Rhino,
                0.5f);
            InfoBoard(root, P3(-47.4f, 0.03f, 46.0f), 180, "OSTRICHES", "70 km/h. No licence.", Kind.Ostrich, 0.42f);
            InfoBoard(root, P3(-44.6f, 0.03f, 66.4f), 0, "RHINOS", "Do not honk. They honk back.", Kind.Rhino, 0.5f);
        }

        // ================================================================== PEACOCKS: no fence at all
        static void PeacockLawn(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var c = P3(-47.2f, 0, 32.6f);
            var mb = new MB();
            Color32 white = C("fbf6ea"), gold = C("e8b83c"), roof = C("2a8a8a");
            mb.Cylinder(c, 0.2f, 2.9f, 2.8f, 8, C("d8ccb4"));
            mb.Cylinder(c + P3(0, 0.2f, 0), 0.05f, 2.65f, 2.65f, 8, C("eadfc8"));
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                var p = c + P3(Mathf.Cos(a) * 2.45f, 0.2f, Mathf.Sin(a) * 2.45f);
                mb.Cylinder(p, 2.5f, 0.1f, 0.09f, 10, white);
                mb.Sphere(p + P3(0, 2.5f, 0), P3(0.16f, 0.1f, 0.16f), gold, 6, 9);
                float a2 = (i + 1.5f) * Mathf.PI / 4f;
                var q = c + P3(Mathf.Cos(a2) * 2.45f, 0.2f, Mathf.Sin(a2) * 2.45f);
                mb.Tube(new[] { p + P3(0, 2.4f, 0), (p + q) * 0.5f + P3(0, 2.15f, 0), q + P3(0, 2.4f, 0) }, new[] { 0.06f, 0.05f, 0.06f },
                    7, white);
                if (i % 2 == 0) continue;
                mb.Tube(new[] { p + P3(0, 0.75f, 0), q + P3(0, 0.75f, 0) }, new[] { 0.05f, 0.05f }, 7, white);
            }
            mb.Cylinder(c + P3(0, 2.75f, 0), 0.9f, 3.1f, 1.2f, 8, roof, true);
            mb.Cylinder(c + P3(0, 3.65f, 0), 0.75f, 1.25f, 0.08f, 8, Mats.Shade(roof, 1.15f), true);
            mb.Sphere(c + P3(0, 4.5f, 0), 0.16f, gold, 7, 10);
            var go = EnvArt.Obj("Pavilion", mb, root, Vector3.zero, 0, false);
            for (int i = 0; i < 4; i++)
            {
                var k = ZCols(root, "PavilionCol");
                k.transform.localPosition = c;
                k.transform.localRotation = Quaternion.Euler(0, i * 45f, 0);
                var bc = k.AddComponent<BoxCollider>();
                bc.center = P3(0, 0.12f, 0);
                bc.size = P3(5.2f, 0.25f, 2.2f);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                var k = go.AddComponent<BoxCollider>();
                k.center = c + P3(Mathf.Cos(a) * 2.45f, 1.4f, Mathf.Sin(a) * 2.45f);
                k.size = P3(0.24f, 2.6f, 0.24f);
            }
            // rings of flowers in the four corners, and rugs for a picnic
            var fl = new MB();
            foreach (var (x, z) in new[] { (-55.0f, 40.4f), (-39.4f, 40.4f), (-55.0f, 25.0f), (-39.4f, 25.0f) })
            {
                Patch(gm, P3(x, 0.014f, z), 1.9f, 1.9f, 2f, 0.04f, 141, C("7a5a3c"), C("8a6a48"));
                for (int k = 0; k < 6; k++)
                {
                    fl.Push(P3(x, 0, z), Quaternion.Euler(0, k * 60f, 0));
                    HouseArt.Flowers(fl, P3(0, 0, 1.15f), 1.3f, 0.7f, r);
                    fl.Pop();
                }
            }
            EnvArt.Obj("LawnFlowers", fl, root, Vector3.zero, 0, false);
            var rug = new MB();
            foreach (var (x, z, y, c1) in new[] { (-41.6f, 34.6f, 20f, C("e0484a")), (-53.4f, 33.4f, -34f, C("3a94c8")),
                (-46.4f, 25.4f, 8f, C("e8a83c")) })
            {
                rug.Push(P3(x, 0.02f, z), Quaternion.Euler(0, y, 0));
                for (int i = 0; i < 6; i++) for (int k = 0; k < 5; k++)
                    rug.Box(P3(-0.9f + i * 0.36f, 0, -0.72f + k * 0.36f), P3(0.36f, 0.025f, 0.36f), (i + k) % 2 == 0 ? c1 : C("fbf6ea"));
                rug.RoundBox(P3(0.5f, 0.2f, 0.3f), P3(0.56f, 0.34f, 0.38f), 0.05f, C("c89a5a"), 1);
                rug.Tube(new[] { P3(0.26f, 0.36f, 0.3f), P3(0.5f, 0.64f, 0.3f), P3(0.74f, 0.36f, 0.3f) }, new[] { 0.025f, 0.025f, 0.025f },
                    6, C("a87c40"));
                rug.Cylinder(P3(-0.4f, 0.02f, -0.2f), 0.02f, 0.18f, 0.2f, 14, white);
                rug.Sphere(P3(-0.4f, 0.07f, -0.2f), P3(0.1f, 0.06f, 0.1f), C("e8c070"), 6, 9);
                rug.Cylinder(P3(-0.02f, 0.02f, -0.34f), 0.17f, 0.045f, 0.05f, 9, C("e0484a"));
                rug.Pop();
            }
            EnvArt.Obj("Picnic", rug, root, Vector3.zero, 0, false);
            var area = Rect.MinMaxRect(-57.4f, 22.8f, -37.0f, 42.6f);
            var no = new List<Vector3> { P3(c.x, c.z, 3.1f), P3(-55.0f, 40.4f, 1.9f), P3(-39.4f, 40.4f, 1.9f), P3(-55.0f, 25.0f, 1.9f),
                P3(-39.4f, 25.0f, 1.9f), P3(-41.6f, 34.6f, 1.3f),
                P3(-53.4f, 33.4f, 1.3f), P3(-46.4f, 25.4f, 1.3f) };
            for (int i = 0; i < 7; i++) zv.Add(i < 3 ? Kind.Peacock : Kind.Peahen, Mode.Walk, area, 0, i < 3 ? 1.4f : 1.2f, no).free = true;
            InfoBoard(root, P3(-37.2f, 0.03f, 29.4f), 90, "PEACOCKS", "No fence. They consider\nYOU the exhibit.", Kind.Peacock, 0.5f);
        }

        // ================================================================== RED PANDAS
        static void RedPandaTrees(Transform root, System.Random r, ZooView zv, MB gm)
        {
            GlassFence(root, 0.5f, 2.6f, ZooStone, P3(58.4f, 0, 43.2f), P3(36.2f, 0, 43.2f), P3(36.2f, 0, 21.8f), P3(58.4f, 0, 21.8f));
            Patch(gm, P3(47.3f, 0.012f, 32.5f), 10.8f, 10.3f, 5f, 0.03f, 151, C("8ac05e"), C("78b04e"));
            Patch(gm, P3(45.0f, 0.02f, 31.0f), 5.4f, 4.6f, 2.3f, 0.1f, 152, C("b89a68"), C("8ac05e"));
            PondPatch(gm, P3(53.6f, 0.02f, 26.4f), 2.2f, 1.6f, 153, C("a89c88"));
            var bm = new MB();
            Color32 bark = C("6e5138"), log = C("a07a50"), moss = C("7aa84a");
            // thick trunks, and logs from one to the next: the red pandas' high road
            var trunks = new[] { P3(41.0f, 0, 38.6f), P3(47.4f, 0, 35.8f), P3(53.6f, 0, 38.0f), P3(43.6f, 0, 29.4f), P3(50.4f, 0, 29.8f) };
            var hs = new[] { 3.0f, 3.9f, 3.3f, 2.5f, 3.2f };
            var perches = new List<Vector3>();
            var ways = new List<(int, int)>();
            var hub = new int[trunks.Length];
            for (int i = 0; i < trunks.Length; i++)
            {
                var t = trunks[i];
                bm.Cylinder(t, hs[i], 0.46f, 0.34f, 12, bark);
                for (int k = 0; k < 7; k++)
                    bm.Tube(new[] { t + P3(Mathf.Cos(k * 0.9f) * 0.4f, 0.02f, Mathf.Sin(k * 0.9f) * 0.4f),
                        t + P3(Mathf.Cos(k * 0.9f) * 0.42f, hs[i] * 0.94f, Mathf.Sin(k * 0.9f) * 0.42f) * 0.98f },
                        new[] { 0.07f, 0.04f }, 5, Mats.Shade(bark, 0.88f));
                bm.Cylinder(t + P3(0, hs[i], 0), 0.12f, 0.95f, 0.95f, 14, log);
                bm.Cylinder(t + P3(0, hs[i] + 0.12f, 0), 0.03f, 0.88f, 0.88f, 14, moss);
                hub[i] = perches.Count;
                perches.Add(t + P3(0, hs[i] + 0.15f, 0));
            }
            foreach (var (a, b) in new[] { (0, 1), (1, 2), (0, 3), (1, 3), (1, 4), (2, 4), (3, 4) })
            {
                Vector3 p = trunks[a] + P3(0, hs[a] + 0.02f, 0), q = trunks[b] + P3(0, hs[b] + 0.02f, 0);
                bm.Tube(new[] { p, (p + q) * 0.5f + P3(0, -0.12f, 0), q }, new[] { 0.17f, 0.15f, 0.17f }, 9, log);
                int n = Mathf.Max(2, Mathf.RoundToInt((q - p).magnitude / 1.5f)), last = hub[a];
                for (int k = 1; k < n; k++)
                {
                    float u = k / (float)n;
                    perches.Add(Vector3.Lerp(p, q, u) + P3(0, 0.15f - 0.12f * Mathf.Sin(u * Mathf.PI), 0));
                    ways.Add((last, perches.Count - 1));
                    last = perches.Count - 1;
                }
                ways.Add((last, hub[b]));
            }
            // down to the ground
            foreach (var (i, d) in new[] { (3, P3(-2.6f, 0, -2.0f)), (2, P3(2.6f, 0, -1.6f)), (4, P3(1.8f, 0, -3.0f)) })
            {
                Vector3 p = trunks[i] + P3(0, hs[i], 0), q = trunks[i] + d * 1.15f + P3(0, 0.12f, 0);
                bm.Tube(new[] { p, q }, new[] { 0.15f, 0.19f }, 9, log);
                int last = hub[i];
                for (int k = 1; k <= 3; k++)
                {
                    perches.Add(Vector3.Lerp(p, q, k / 3.2f) + P3(0, 0.17f, 0));
                    ways.Add((last, perches.Count - 1));
                    last = perches.Count - 1;
                }
                perches.Add(q + d.normalized * 0.9f + P3(0, -0.1f, 0));
                ways.Add((last, perches.Count - 1));
            }
            Bamboo(bm, r, P3(56.4f, 0, 32.6f), 1.2f, 3.6f, 30, 4.4f);
            Bamboo(bm, r, P3(46.6f, 0, 41.4f), 3.4f, 0.8f, 26, 4.0f);
            // a hut on stilts, with a name plate
            bm.Cylinder(trunks[1] + P3(0, hs[1] + 0.15f, 0.36f), 0.7f, 0.46f, 0.46f, 12, C("c8583a"));
            bm.Cylinder(trunks[1] + P3(0, hs[1] + 0.85f, 0.36f), 0.42f, 0.66f, 0.08f, 12, C("5a4a3a"));
            Boulder(bm, P3(39.6f, 0.3f, 26.0f), P3(1.1f, 0.8f, 0.9f), r, ZooRock);
            EnvArt.Obj("RedPandaTrees", bm, root, Vector3.zero, 0, false);
            var area = Rect.MinMaxRect(37f, 22.6f, 57.8f, 42.4f);
            for (int i = 0; i < 5; i++)
            {
                int at = i < 4 ? new[] { 0, 2, 3, 4 }[i] : 8;
                var b = zv.Add(Kind.RedPanda, Mode.Climb, area, 0, i == 4 ? 0.75f : 1.05f, null, perches[at]);
                b.perches = zv.Shifted(perches);
                b.ways = ways;
                b.at = at;
            }
            InfoBoard(root, P3(35.4f, 0.03f, 31.0f), -90, "RED PANDAS", "Not a panda. Not a fox.\nExtremely aware of being cute.",
                Kind.RedPanda, 0.6f);
            InfoBoard(root, P3(46.4f, 0.03f, 44.2f), 0, "RED PANDAS", "Sleeps 17 hours.\nPoses for the other 7.", Kind.RedPanda, 0.6f);
        }

        // ================================================================== AVIARY
        static void Aviary(Transform root, System.Random r, ZooView zv, MB gm)
        {
            var c = P3(-36.4f, 0, -26.4f);
            const float R = 5.9f, Hh = 7.2f;
            Patch(gm, c + Vector3.up * 0.012f, R, R, 2f, 0.02f, 161, C("8ac05e"), C("78b04e"));
            PondPatch(gm, c + P3(1.4f, 0.02f, 1.6f), 1.7f, 1.2f, 162, C("a89c88"));
            var mb = new MB();
            Color32 iron = C("2e6a5a"), gold = C("e8b83c");
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int k = 0; k <= 12; k++)
                {
                    float u = k / 12f, y = u < 0.45f ? u / 0.45f * 3.6f
                        : 3.6f + Mathf.Sin((u - 0.45f) / 0.55f * Mathf.PI * 0.5f) * (Hh - 3.6f),
                        q = u < 0.45f ? R : R * Mathf.Cos((u - 0.45f) / 0.55f * Mathf.PI * 0.5f);
                    pts.Add(c + P3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q));
                    rr.Add(0.05f);
                }
                mb.Tube(pts, rr, 6, iron);
            }
            foreach (var (y, q) in new[] { (0.5f, R), (1.7f, R), (3.6f, R), (5.3f, R * 0.86f), (6.5f, R * 0.6f) })
                mb.Torus(c + P3(0, y, 0), q, 0.045f, 48, 5, iron);
            mb.Cylinder(c, 0.45f, R + 0.18f, R + 0.12f, 32, ZooStone, false);
            mb.Cylinder(c + P3(0, 0.45f, 0), 0.02f, R + 0.12f, R - 0.2f, 32, ZooStone, false);
            mb.Sphere(c + P3(0, Hh + 0.15f, 0), 0.3f, gold, 8, 12);
            mb.Cone(c + P3(0, Hh + 0.4f, 0), 0.8f, 0.1f, 8, gold);
            // two trees to sit in, a swing
            var seats = new List<Vector3>();
            foreach (var (x, z, h) in new[] { (-2.4f, -1.6f, 3.6f), (1.8f, -2.6f, 4.4f) })
            {
                var p = c + P3(x, 0, z);
                mb.Tube(new[] { p, p + P3(0.2f, h * 0.5f, 0), p + P3(0, h, 0.1f) }, new[] { 0.2f, 0.14f, 0.07f }, 9, C("8a6a4a"));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.35f, y = h * (0.45f + 0.12f * i);
                    var e = p + P3(Mathf.Cos(a) * 1.35f, y + 0.25f, Mathf.Sin(a) * 1.35f);
                    mb.Tube(new[] { p + P3(0.1f, y, 0), e }, new[] { 0.07f, 0.035f }, 6, C("8a6a4a"));
                    seats.Add(Vector3.Lerp(p + P3(0.1f, y, 0), e, 0.72f) + P3(0, 0.05f, 0));
                    mb.Sphere(e, P3(0.55f, 0.32f, 0.55f), Mats.Shade(C("5aa83e"), 0.86f + 0.28f * (float)r.NextDouble()), 6, 9);
                }
            }
            EnvArt.Obj("AviaryCage", mb, root, Vector3.zero, 0, false);
            var cols = ZCols(root, "AviaryCol");
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, b = (i + 1) * Mathf.PI / 8f;
                ZBox(cols, c + P3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R), c + P3(Mathf.Cos(b) * R, 0, Mathf.Sin(b) * R), 0, 5f, 0.25f);
            }
            var area = new Rect(c.x - 4.6f, c.z - 4.6f, 9.2f, 9.2f);
            for (int i = 0; i < seats.Count; i += 2)
                zv.Add(Kind.Macaw, Mode.Perch, area, seats[i].y, 1.15f, null, P3(seats[i].x, 0, seats[i].z));
            for (int i = 0; i < 5; i++) zv.Add(Kind.Macaw, Mode.Fly, area, 3.4f + 0.5f * i, 1.2f, null, c);
            var no = new List<Vector3> { P3(c.x - 2.4f, c.z - 1.6f, 0.6f), P3(c.x + 1.8f, c.z - 2.6f, 0.6f),
                P3(c.x + 1.4f, c.z + 1.6f, 1.2f) };
            for (int i = 0; i < 3; i++) zv.Add(Kind.Flamingo, Mode.Wade, new Rect(c.x - 3.6f, c.z - 3.6f, 7.2f, 7.2f), 0, 0.9f, no);
            InfoBoard(root, P3(-36.4f, 0.03f, -18.4f), 0, "AVIARY", "Free hairdos.\nYou don't get to choose.", Kind.Macaw, 0.6f);
            InfoBoard(root, P3(-36.4f, 0.03f, -34.6f), 180, "MACAWS", "Repeats everything.\nWe apologise.", Kind.Macaw, 0.6f);
        }

        // ================================================================== TIGERS
        static void TigerTemple(Transform root, System.Random r, ZooView zv, MB gm)
        {
            GlassFence(root, 0.5f, 2.8f, ZooStone, P3(-58.4f, 0, -44f), P3(-21.4f, 0, -44f));
            RockWall(root, r, P3(-21.4f, 0, -44.8f), P3(-21.4f, 0, ZooBack), 3.0f, ZooRock, 0.7f);
            Patch(gm, P3(-40.0f, 0.012f, -51.8f), 18.0f, 7.3f, 6f, 0.03f, 171, C("9ac45e"), C("78b04e"));
            Patch(gm, P3(-38.0f, 0.02f, -49.6f), 8.0f, 3.4f, 2.4f, 0.1f, 172, C("d0b878"), C("9ac45e"));
            PondPatch(gm, P3(-28.4f, 0.02f, -48.6f), 3.4f, 2.4f, 173, C("a89c88"));
            var bm = new MB();
            Color32 st = C("b4aa90"), mossy = C("8a9a6a");
            // what is left of a temple: steps, pillars, a stone tiger's head with a doorway in its mouth
            for (int i = 0; i < 4; i++)
                bm.Box(P3(-44f, 0.2f + i * 0.4f, -55.6f - i * 0.35f), P3(9.6f - i * 1.1f, 0.4f, 5.6f - i * 0.7f), i % 2 == 0 ? st
                    : Mats.Shade(st, 0.93f));
            foreach (var (x, h) in new[] { (-47.2f, 2.6f), (-40.8f, 1.7f), (-46.2f, 3.0f), (-41.8f, 3.0f) })
            {
                float z = Mathf.Abs(x + 44f) > 2.9f ? -53.6f : -55.2f, y0 = Mathf.Abs(x + 44f) > 2.9f ? 0.4f : 1.2f;
                bm.Cylinder(P3(x, y0, z), h, 0.34f, 0.3f, 10, st);
                bm.Box(P3(x, y0 + 0.08f, z), P3(0.85f, 0.16f, 0.85f), mossy);
                bm.Box(P3(x, y0 + h + 0.07f, z), P3(0.8f, 0.16f, 0.8f), st);
            }
            bm.RoundBox(P3(-44f, 3.0f, -57.4f), P3(4.6f, 2.8f, 1.6f), 0.5f, st, 3);
            bm.Box(P3(-44f, 2.35f, -56.7f), P3(1.7f, 1.5f, 0.5f), C("2a2622"));
            foreach (var s in new[] { -1f, 1f })
            {
                bm.Sphere(P3(-44f + s * 1.9f, 4.3f, -57.2f), P3(0.6f, 0.6f, 0.4f), st, 7, 11);
                bm.Sphere(P3(-44f + s * 1.1f, 3.65f, -56.6f), P3(0.34f, 0.24f, 0.16f), C("e8b83c"), 6, 10);
                bm.Cone(P3(-44f + s * 0.5f, 3.08f, -56.44f), -0.5f, 0.13f, 7, C("f4ecd8"));
            }
            bm.Sphere(P3(-44f, 3.3f, -56.5f), P3(0.4f, 0.26f, 0.24f), Mats.Shade(st, 0.8f), 6, 10);
            for (int i = 0; i < 7; i++)
                bm.Box(P3(-50.4f + i * 1.7f + 0.4f * Mathf.Sin(i * 5f), 0.2f, -51.4f - 0.8f * Mathf.Cos(i * 3f)), P3(0.8f, 0.4f, 0.6f),
                    i % 2 == 0 ? st : mossy);
            Boulder(bm, P3(-24.4f, 0.8f, -56.8f), P3(2.4f, 1.8f, 1.6f), r, ZooRock, 0.5f);
            Boulder(bm, P3(-31.2f, 0.5f, -57.4f), P3(1.7f, 1.2f, 1.2f), r, ZooRock, 0.5f);
            Boulder(bm, P3(-35.0f, 0.35f, -53.0f), P3(1.9f, 0.7f, 1.3f), r, ZooRock, 0.2f);
            Bamboo(bm, r, P3(-55.4f, 0, -56.4f), 2.4f, 1.6f, 40, 5.2f);
            Bamboo(bm, r, P3(-36.6f, 0, -57.8f), 2.4f, 0.8f, 26, 4.8f);
            Reeds(bm, r, P3(-25.2f, 0, -47.6f), 0.8f, 26);
            EnvArt.Obj("TigerTemple", bm, root, Vector3.zero, 0, false);
            PalmTree(root, P3(-56.4f, 0, -48.4f), r, 1.2f);
            PalmTree(root, P3(-33.0f, 0, -56.2f), r, 1.3f);
            PalmTree(root, P3(-23.6f, 0, -52.6f), r, 1.1f);
            var pen = Rect.MinMaxRect(-58.0f, -58.2f, -22.4f, -44.9f);
            var no = new List<Vector3> { P3(-44f, -56.6f, 5.4f), P3(-47.6f, -56.0f, 3.2f), P3(-40.4f, -56.0f, 3.2f),
                P3(-28.4f, -48.6f, 2.6f), P3(-24.4f, -56.8f, 2.4f), P3(-31.2f, -57.4f, 1.8f),
                P3(-35.0f, -53.0f, 1.9f), P3(-55.4f, -56.4f, 2.6f), P3(-36.6f, -57.8f, 2.4f), P3(-56.4f, -48.4f, 0.7f),
                P3(-33.0f, -56.2f, 0.7f), P3(-23.6f, -52.6f, 0.7f),
                P3(-25.2f, -47.6f, 0.9f), P3(-46f, -51.4f, 1.6f), P3(-49.4f, -51.4f, 1.6f), P3(-42.4f, -51.4f, 1.4f) };
            zv.Add(Kind.Tiger, Mode.Walk, pen, 0, 2.4f, no, P3(-38.4f, 0, -47.4f), 80);
            zv.Add(Kind.Tiger, Mode.Walk, pen, 0, 2.2f, no, P3(-52.6f, 0, -47.4f), 30);
            zv.Add(Kind.Tiger, Mode.Walk, pen, 0, 1.1f, no, P3(-42.0f, 0, -46.6f), 20);
            zv.Add(Kind.Tiger, Mode.Walk, pen, 0, 1.0f, no, P3(-34.6f, 0, -47.6f), 300);
            // one of them has the best seat in the house
            var lord = zv.Add(Kind.Tiger, Mode.Walk, new Rect(-35.2f, -53.2f, 0.4f, 0.4f), 0.98f, 2.35f, null, P3(-35.0f, 0, -53.0f), 40);
            lord.speed = 0;
            lord.lie = lord.lieTo = 1f;
            lord.t = 1e9f;
            InfoBoard(root, P3(-40.0f, 0.03f, -42.9f), 0, "TIGERS",
                "No two have the same stripes.\nYou may come closer to check.\nPlease don't.", Kind.Tiger, 0.5f);
            InfoBoard(root, P3(-27.6f, 0.03f, -42.9f), 0, "TIGERS", "Loves water. Hates bath time.\nWe know.", Kind.Tiger, 0.5f);
        }

        // ================================================================== GOAT MOUNTAIN
        static void GoatMountain(Transform root, System.Random r, ZooView zv, MB gm)
        {
            LogFence(root, 1.1f, C("8a6a48"), P3(-20.6f, 0, -44f), P3(20.6f, 0, -44f));
            var c = P3(0, 0, -52.4f);
            Patch(gm, P3(0, 0.012f, -51.8f), 20.0f, 7.3f, 6f, 0.03f, 181, C("a8b878"), C("8ac05e"));
            PondPatch(gm, P3(1.2f, 0.02f, -46.6f), 3.6f, 1.5f, 182, C("a89c88"));
            var bm = new MB();
            Color32 rock = C("a8a294");
            var perches = new List<Vector3>();
            // rocks piled up in rings, each with a grassy ledge on top
            const float Top = 7.2f;
            for (int ring = 0; ring < 5; ring++)
            {
                float y = 0.75f + ring * 1.45f, k = 1f - ring / 5f, rx = 11.4f * k * 0.9f, rz = 5.0f * k * 0.9f;
                int n = ring == 4 ? 1 : Mathf.RoundToInt(15 * k); // (there is only one summit)
                for (int i = 0; i < n; i++)
                {
                    float a = (i + ring * 0.37f) * Mathf.PI * 2f / n;
                    var p = c + P3(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz);
                    if (ring == 4) p = c;
                    float w = ring == 4 ? 1.9f : 1.7f + 0.5f * (float)r.NextDouble();
                    Boulder(bm, p + Vector3.up * (y * 0.5f), P3(w * 1.15f, y * 0.46f + 0.2f, w), r,
                        Mats.Shade(rock, 0.9f + 0.16f * (float)r.NextDouble()), 0.12f);
                    var o = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0) * P3(0, 0, ring == 4 ? 0 : w * 0.16f);
                    float ty = y + 0.36f;
                    // (a stub of rock that widens downwards, with a cushion of grass on it)
                    bm.Cylinder(p + o + P3(0, ty - 1.15f, 0), 1.12f, w * 0.8f, w * 0.46f, 9, Mats.Shade(rock, 0.95f), false);
                    bm.Sphere(p + o + P3(0, ty - 0.1f, 0), P3(w * 0.54f, 0.13f, w * 0.54f),
                        Mats.Shade(C("8ab85a"), 0.9f + 0.2f * (float)r.NextDouble()), 6, 12);
                    if (p.z > c.z - rz * 0.72f) perches.Add(p + o + P3(0, ty + 0.03f, 0));
                }
            }
            // a waterfall from the third ring into the pond
            bm.Tube(new[] { P3(1.2f, 5.0f, -51.4f), P3(1.2f, 4.7f, -49.9f), P3(1.2f, 2.6f, -49.0f), P3(1.2f, 0.06f, -47.5f) },
                new[] { 0.35f, 0.42f, 0.5f, 0.62f }, 10, C("c8eef6"));
            foreach (var s in new[] { -1f, 1f }) Boulder(bm, P3(1.2f + s * 1.0f, 2.2f, -49.7f), P3(0.6f, 2.6f, 0.7f), r, rock, 0.2f);
            // the summit: a cross with a rope, and a tiny flag
            bm.Cylinder(c + P3(0.7f, Top - 0.4f, -0.5f), 2.2f, 0.07f, 0.06f, 8, C("7a5636"));
            bm.Box(c + P3(1.12f, Top + 1.5f, -0.5f), P3(0.8f, 0.46f, 0.03f), C("e0484a"));
            bm.Box(c + P3(1.12f, Top + 1.5f, -0.515f), P3(0.5f, 0.12f, 0.03f), C("fbf6ea"));
            EnvArt.Obj("GoatMountain", bm, root, Vector3.zero, 0, false);
            AlpineHut(root, r, P3(-15.6f, 0, -54.6f), 20f);
            foreach (var (x, z, h) in new[] { (15.4f, -56.4f, 4.6f), (17.8f, -52.8f, 3.8f), (12.8f, -57.6f, 4.0f), (-19.0f, -50.0f, 3.6f) })
                Fir(root, r, P3(x, 0, z), h);
            for (int i = 0; i < 8; i++)
            {
                int at = (i * 5 + 1) % perches.Count;
                var b = zv.Add(Kind.Goat, Mode.Climb, Rect.MinMaxRect(-19f, -58f, 19f, -45f), 0, i > 5 ? 0.75f : 1.15f, null, perches[at],
                    float.NaN, i);
                b.perches = zv.Shifted(perches);
                b.at = at;
            }
            var pen = Rect.MinMaxRect(-19.8f, -50.4f, 19.8f, -44.7f);
            var no = new List<Vector3> { P3(1.2f, -46.6f, 2.8f), P3(-2f, -46.8f, 1.6f), P3(0, -51f, 4.5f), P3(-6f, -51f, 4.2f),
                P3(6f, -51f, 4.2f), P3(-11f, -51.4f, 3.2f), P3(11f, -51.4f, 3.2f),
                P3(-19.0f, -50.0f, 0.8f) };
            foreach (var x in new[] { -14f, -8f, 9f, 15f })
                zv.Add(Kind.Goat, Mode.Walk, pen, 0, 1.15f, no, P3(x, 0, -46.4f), float.NaN, (int)(x + 20f));
            InfoBoard(root, P3(-6.0f, 0.03f, -42.9f), 0, "GOAT MOUNTAIN", "7.2 metres. Conquered daily.\nBy goats.", Kind.Goat, 0.5f);
        }

        static void Fir(Transform root, System.Random r, Vector3 at, float h)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, h * 0.3f, 0.17f, 0.12f, 8, C("6a4a34"));
            for (int i = 0; i < 4; i++)
                mb.Cone(P3(0, h * (0.18f + i * 0.2f), 0), h * 0.36f, h * (0.27f - i * 0.055f), 11,
                    Mats.Shade(C("3a7a4a"), 0.9f + 0.09f * i + 0.06f * (float)r.NextDouble()));
            TreeObj(root, mb, at, (float)r.NextDouble() * 360f, "Fir");
        }

        static void AlpineHut(Transform root, System.Random r, Vector3 at, float yaw)
        {
            var mb = new MB();
            Color32 wood = C("9a6a42"), stone = C("b8b4a6");
            mb.Box(P3(0, 0.35f, 0), P3(3.6f, 0.7f, 2.8f), stone);
            for (int i = 0; i < 7; i++)
                mb.Box(P3(0, 0.82f + i * 0.24f, 0), P3(3.5f, 0.22f, 2.7f), i % 2 == 0 ? wood : Mats.Shade(wood, 0.92f));
            foreach (var s in new[] { -1f, 1f })
            {
                HouseArt.Beam(mb, P3(s * 2.3f, 2.2f, 0), P3(0, 3.35f, 0), 3.7f, 0.16f, C("6a4a34"));
                mb.QuadFace(P3(-1.75f, 2.4f, s * 1.33f), P3(0, 3.25f, s * 1.33f), P3(0, 3.25f, s * 1.33f), P3(1.75f, 2.4f, s * 1.33f), wood,
                    true);
                mb.Box(P3(s * 1.05f, 1.6f, 1.38f), P3(0.7f, 0.65f, 0.05f), C("ffe9b0"));
                mb.Box(P3(s * 1.05f, 1.18f, 1.48f), P3(0.86f, 0.2f, 0.24f), C("7a5232"));
                for (int k = 0; k < 5; k++)
                    mb.Sphere(P3(s * 1.05f - 0.32f + k * 0.16f, 1.34f, 1.5f), 0.09f, k % 2 == 0 ? C("e0484a") : C("ff9ac0"), 5, 7);
            }
            mb.Box(P3(0, 1.2f, 1.38f), P3(0.8f, 1.5f, 0.06f), C("5a3a26"));
            mb.Box(P3(1.0f, 3.2f, -0.6f), P3(0.36f, 0.9f, 0.36f), stone);
            var go = EnvArt.Obj("AlpineHut", mb, root, at, yaw, false);
            Label(go.transform, "SCHNITZEL INN", P3(0, 2.62f, 1.4f), 0, 0.26f, H("fff4d8"));
        }

        // ================================================================== BEARS
        static void BearBrook(Transform root, System.Random r, ZooView zv, MB gm)
        {
            GlassFence(root, 0.5f, 2.8f, ZooStone, P3(21.4f, 0, -44f), P3(58.4f, 0, -44f));
            RockWall(root, r, P3(21.4f, 0, -44.8f), P3(21.4f, 0, ZooBack), 3.0f, ZooRock, 0.7f);
            Patch(gm, P3(40.0f, 0.012f, -51.8f), 18.0f, 7.3f, 6f, 0.03f, 191, C("8ab85a"), C("78b04e"));
            // the brook: down the rocks at the back, along the glass
            foreach (var (x, z, rx, rz,
                s) in new[] { (36.0f, -51.6f, 3.8f, 3.4f, 192), (32.0f, -48.4f, 4.4f, 2.3f, 193), (26.6f, -47.6f, 3.4f, 1.9f, 194) })
                PondPatch(gm, P3(x, 0.018f + (s - 192) * 0.002f, z), rx, rz, s, C("b8a888"));
            var bm = new MB();
            Color32 rock = C("9a948a");
            for (int i = 0; i < 3; i++)
            {
                float h = 0.9f + i * 0.8f, z = -55.2f - i * 1.1f;
                foreach (var x in new[] { 33.4f, 34.8f, 37.2f, 38.6f })
                    Boulder(bm, P3(x, h * 0.45f, z), P3(1.1f, h * 0.7f, 1.0f), r, Mats.Shade(rock, 0.94f + 0.05f * i), 0.35f);
                bm.Box(P3(36.0f, h * 0.5f - 0.1f, z), P3(2.3f, h, 1.2f), C("8ed0e4"));
                bm.Box(P3(36.0f, h * 0.5f - 0.12f, z + 0.63f), P3(2.1f, h, 0.1f), C("d4f2f8"));
            }
            for (int i = 0; i < 6; i++)
                bm.Sphere(P3(35.1f + i * 0.36f, 0.08f, -54.3f + 0.1f * Mathf.Sin(i * 2f)), P3(0.3f, 0.14f, 0.24f), C("f4fcff"), 5, 8);
            Boulder(bm, P3(53.4f, 1.2f, -57.0f), P3(3.6f, 2.4f, 1.8f), r, rock, 0.5f);
            Boulder(bm, P3(49.6f, 0.8f, -57.4f), P3(2.2f, 1.7f, 1.4f), r, rock, 0.5f);
            Boulder(bm, P3(56.6f, 0.8f, -55.0f), P3(1.8f, 1.7f, 1.6f), r, rock, 0.5f);
            bm.Sphere(P3(52.8f, 0.7f, -55.4f), P3(1.2f, 1.1f, 0.4f), C("2a2222"), 8, 14);
            bm.Tube(new[] { P3(43.0f, 0.34f, -48.2f), P3(46.8f, 0.4f, -49.6f) }, new[] { 0.36f, 0.3f }, 12, C("7a5a3e"));
            // bees, honey, and a sign that didn't help
            bm.Cylinder(P3(46.0f, 0, -56.4f), 3.6f, 0.26f, 0.2f, 10, C("6a4a34"));
            for (int i = 0; i < 5; i++)
                bm.Sphere(P3(46.45f, 2.5f + i * 0.13f, -56.1f), P3(0.3f - Mathf.Abs(i - 2) * 0.05f, 0.1f, 0.3f - Mathf.Abs(i - 2) * 0.05f),
                    C("e0a83a"), 5, 12);
            Reeds(bm, r, P3(29.4f, 0, -50.2f), 0.8f, 26);
            Reeds(bm, r, P3(39.6f, 0, -49.4f), 0.6f, 20);
            EnvArt.Obj("BearBrook", bm, root, Vector3.zero, 0, false);
            foreach (var (x, z, h) in new[] { (24.0f, -56.8f, 5.6f), (27.4f, -57.8f, 4.8f), (30.2f, -56.6f, 5.2f), (42.2f, -57.8f, 5.4f),
                (57.2f, -48.0f, 4.8f), (55.8f, -51.4f, 4.0f) })
                Fir(root, r, P3(x, 0, z), h);
            var pen = Rect.MinMaxRect(39.6f, -56.0f, 58.0f, -44.9f);
            var no = new List<Vector3> { P3(36.0f, -51.6f, 4.0f), P3(53.4f, -57.0f, 3.4f), P3(49.6f, -57.4f, 2.2f), P3(56.6f, -55.0f, 2.0f),
                P3(43.8f, -48.5f, 1.2f), P3(46.2f, -49.4f, 1.2f),
                P3(46.0f, -56.4f, 0.6f), P3(42.2f, -57.8f, 0.8f), P3(57.2f, -48.0f, 0.8f), P3(55.8f, -51.4f, 0.8f),
                P3(39.6f, -49.4f, 0.8f) };
            zv.Add(Kind.Bear, Mode.Walk, pen, 0, 2.3f, no, P3(50.4f, 0, -47.6f), 40);
            zv.Add(Kind.Bear, Mode.Walk, pen, 0, 2.1f, no, P3(44.4f, 0, -53.0f), 300);
            zv.Add(Kind.Bear, Mode.Walk, pen, 0, 0.95f, no, P3(48.4f, 0, -51.6f), 100);
            zv.Add(Kind.Bear, Mode.Walk, pen, 0, 0.9f, no, P3(52.6f, 0, -50.4f), 200);
            var fisher = zv.Add(Kind.Bear, Mode.Fish, new Rect(33f, -54f, 5f, 5f), -0.12f, 2.35f, null, P3(34.0f, 0, -51.4f), 142f);
            zv.Salmon(P3(37.6f, 0.0f, -51.6f), P3(35.4f, 1.0f, -55.6f), fisher);
            zv.Salmon(P3(35.2f, 0.0f, -52.4f), P3(36.6f, 1.8f, -56.6f), null);
            foreach (var p in new[] { P3(36f, 0.08f, -52f), P3(31.6f, 0.08f, -48.4f), P3(26.4f, 0.08f, -47.6f) }) zv.Ripple(p, 1.2f);
            InfoBoard(root, P3(38.6f, 0.03f, -42.9f), 0, "BROWN BEARS", "Fresh salmon. Self-service.", Kind.Bear, 0.5f);
            InfoBoard(root, P3(50.6f, 0.03f, -42.9f), 0, "BROWN BEARS", "Wave. They wave back.\nIt's a whole thing.", Kind.Bear, 0.5f);
        }

        // ================================================================== ducks, carousel
        static void DuckFamily(ZooView zv, Vector3 at)
        {
            var area = Rect.MinMaxRect(LakeC.x - LakeRX + 1.2f, LakeC.z - LakeRZ + 1.2f, LakeC.x + LakeRX - 1.2f, LakeC.z + LakeRZ - 1.2f);
            var no = new List<Vector3> { P3(LakeC.x, LakeC.z, 3.0f) };
            var mum = zv.Add(Kind.Duck, Mode.Paddle, area, LakeTop - 0.2f, 0.62f, no, at, float.NaN, 1);
            var last = mum;
            for (int i = 0; i < 5; i++)
            {
                var k = zv.Add(Kind.Duck, Mode.Paddle, area, LakeTop - 0.085f, 0.27f, null, at + P3(0, 0, -0.5f - 0.3f * i), float.NaN, 2);
                k.leader = last;
                last = k;
            }
            zv.Add(Kind.Duck, Mode.Paddle, area, LakeTop - 0.21f, 0.66f, no, at + P3(3f, 0, 2f), float.NaN, 0);
        }

        /// <summary>A carousel where you ride what you have just seen.</summary>
        static void ZooCarousel(Transform root, ZooView zv)
        {
            var c = P3(47.4f, 0.03f, 56.4f);
            Color32 cream = C("fff4d8"), red = C("d8484a"), gold = C("e8b83c"), teal = C("2a9a9a");
            var fix = new MB();
            fix.Cylinder(Vector3.zero, 0.14f, 4.9f, 4.8f, 36, C("d8ccb4"));
            EnvArt.Obj("CarouselBase", fix, root, c, 0, false);
            var mb = new MB();
            mb.Cylinder(P3(0, 0.14f, 0), 0.16f, 4.5f, 4.5f, 36, C("c89a64"));
            mb.Torus(P3(0, 0.26f, 0), 4.5f, 0.07f, 48, 6, gold);
            mb.Cylinder(P3(0, 0.3f, 0), 3.0f, 0.95f, 0.95f, 12, cream);
            for (int i = 0; i < 12; i++)
            {
                mb.Push(P3(0, 1.7f, 0), Quaternion.Euler(0, i * 30f + 15f, 0));
                mb.RoundBox(P3(0, 0, 0.94f), P3(0.36f, 1.7f, 0.06f), 0.03f, i % 2 == 0 ? red : teal, 1);
                mb.Pop();
            }
            // the roof: stripes that run to the point
            const int N = 24;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N;
                var col = i % 2 == 0 ? red : cream;
                Vector3 p = P3(Mathf.Cos(a) * 4.9f, 3.35f, Mathf.Sin(a) * 4.9f), q = P3(Mathf.Cos(b) * 4.9f, 3.35f, Mathf.Sin(b) * 4.9f),
                    t = P3(0, 5.2f, 0);
                mb.QuadFace(p, t, t, q, col, true);
                mb.QuadFace(p, q, q + P3(0, -0.42f, 0), p + P3(0, -0.42f, 0), i % 2 == 0 ? cream : teal, true);
                mb.Sphere((p + q) * 0.5f + P3(0, -0.46f, 0), 0.075f, G("ffe9a0"), 5, 7);
            }
            mb.Sphere(P3(0, 5.3f, 0), 0.24f, gold, 8, 12);
            var turn = EnvArt.Obj("Carousel", mb, root, c, 0, false).transform;
            zv.Spin(turn, Vector3.up, 16f);
            var riders = new (Kind k, float s, Color32 col)[] { (Kind.Zebra, 0.62f, C("fbf6ea")), (Kind.Kangaroo, 1.15f, C("e8a85a")),
                (Kind.Giraffe, 0.4f, C("ffd23f")), (Kind.Tiger, 1.55f, C("ff9a4a")),
                (Kind.Elephant, 0.4f, C("9ac0e0")), (Kind.Ostrich, 1.25f, C("ff9ac0")), (Kind.Rhino, 1.55f, C("b0a8e0")),
                (Kind.Capybara, 1.5f, C("c89a64")) };
            for (int i = 0; i < 16; i++)
            {
                var (k, s, col) = riders[(i * 3 + (i > 7 ? 1 : 0)) % 8];
                float a = i * 22.5f, q = i % 2 == 0 ? 3.75f : 2.15f;
                if (i % 2 == 1 && i % 4 != 1) continue;
                var one = new MB();
                one.keepFlush = true;
                ZooArt.Statue(one, k, Vector3.zero, 90f, s, col);
                one.RoundBox(P3(0, s * ZooArt.Back(k), 0), P3(0.42f, 0.12f, 0.34f), 0.05f, red, 1);
                one.Cylinder(P3(0, -0.6f, 0), 3.9f, 0.028f, 0.028f, 7, gold);
                var h = new GameObject("Seat").transform;
                h.SetParent(turn, false);
                h.localPosition = Quaternion.Euler(0, a, 0) * P3(0, 0.5f, q);
                h.localRotation = Quaternion.Euler(0, a, 0);
                var ride = Mats.MakeObj("Rider", one.ToMesh("rider" + k), Mats.Vertex, h).transform;
                zv.Ride(ride, i * 1.3f);
            }
            var col2 = ZCols(root, "CarouselCol");
            for (int i = 0; i < 4; i++)
            {
                var k = new GameObject("c");
                k.transform.SetParent(col2.transform, false);
                k.transform.localPosition = c;
                k.transform.localRotation = Quaternion.Euler(0, i * 45f, 0);
                var bc = k.AddComponent<BoxCollider>();
                bc.center = P3(0, 1.8f, 0);
                bc.size = P3(9.3f, 3.6f, 3.9f);
            }
            foreach (var (x, z) in new[] { (39.6f, 49.4f), (39.6f, 63.4f), (55.4f, 49.4f), (55.4f, 63.4f), (55.8f, 56.4f) })
                CafeTable(root, P3(x, 0.03f, z), (int)(x + z));
        }

        /// <summary>A round table under a parasol, with four stools.</summary>
        static void CafeTable(Transform root, Vector3 at, int seed)
        {
            var mb = new MB();
            Color32[] cs = { C("e0484a"), C("2a9a9a"), C("e8a83c"), C("6a8ad8") };
            var c = cs[(uint)seed % 4];
            mb.Cylinder(Vector3.zero, 0.05f, 0.34f, 0.34f, 14, C("8a8e94"));
            mb.Cylinder(Vector3.zero, 2.6f, 0.035f, 0.035f, 8, C("c8ccd0"));
            mb.Cylinder(P3(0, 0.74f, 0), 0.05f, 0.6f, 0.6f, 20, C("fbf6ea"));
            const int N = 12;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N;
                Vector3 p = P3(Mathf.Cos(a) * 1.55f, 2.15f, Mathf.Sin(a) * 1.55f),
                    q = P3(Mathf.Cos(b) * 1.55f, 2.15f, Mathf.Sin(b) * 1.55f), t = P3(0, 2.68f, 0);
                mb.QuadFace(p, t, t, q, i % 2 == 0 ? c : C("fbf6ea"), true);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.571f + 0.6f;
                var p = P3(Mathf.Cos(a) * 1.05f, 0, Mathf.Sin(a) * 1.05f);
                mb.Cylinder(p, 0.44f, 0.05f, 0.05f, 8, C("8a8e94"));
                mb.Cylinder(p + P3(0, 0.44f, 0), 0.07f, 0.21f, 0.21f, 14, c);
            }
            var r = new System.Random(seed);
            for (int i = 0; i < 2; i++)
            {
                var p = P3(-0.25f + i * 0.45f, 0.79f, 0.1f - i * 0.2f);
                if (r.NextDouble() < 0.5) mb.Cylinder(p, 0.17f, 0.045f, 0.055f, 9, C("e0484a"));
                else
                {
                    mb.Cylinder(p, 0.02f, 0.13f, 0.15f, 12, C("ffffff"));
                    mb.Sphere(p + P3(0, 0.05f, 0), P3(0.09f, 0.05f, 0.07f), C("e0a050"), 5, 8);
                }
            }
            var go = EnvArt.Obj("CafeTable", mb, root, at, 0, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = P3(0, 0.4f, 0);
            bc.size = P3(1.7f, 0.8f, 1.7f);
        }

        static Material sealWater;
    }
}

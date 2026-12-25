using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>0: our own shop, with its shelves and the Decor Studio.</summary>
    public static partial class Locations
    {
        /// <summary>A shelf you can put things on: 4 boards x 3 spots, colliders per board (so things on it can be
        /// picked off), price tags under each spot on a sales shelf.</summary>
        static void ShelfStation(Transform root, LocInfo info, int id, Vector3 size, Color32 wood, Vector3 pos, float yaw, bool sale,
            string sign)
        {
            const int levels = 4;
            var mb = EnvArt.Shelf(size, wood, levels, new System.Random(id), false);
            // a price rail on each board front
            for (int i = 0; i < levels; i++)
            {
                float y = 0.02f + i * (size.y - 0.04f) / levels;
                mb.Box(new Vector3(0, y - 0.005f, size.z * 0.5f - 0.004f), new Vector3(size.x - 0.06f, 0.05f, 0.008f), sale ? C("f4f0e4")
                    : C("5a5a64"));
            }
            var go = EnvArt.Obj("Shelf" + id, mb, root, pos, yaw, false);
            go.layer = Layers.Interact;
            var it = go.AddComponent<Interact>();
            it.kind = IK.Shelf;
            it.id = id;
            void Box(Vector3 c, Vector3 s)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
            Box(new Vector3(-size.x * 0.5f + 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z));
            Box(new Vector3(size.x * 0.5f - 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z));
            Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + 0.01f), new Vector3(size.x, size.y, 0.02f));
            for (int i = 0; i <= levels; i++)
                Box(new Vector3(0, 0.02f + i * (size.y - 0.04f) / levels, 0), new Vector3(size.x, 0.03f, size.z));
            Label(go.transform, sign, new Vector3(0, size.y + 0.18f, 0.1f), 0, 0.22f, sale ? H("ffd040") : H("e0e0e0"));
            for (int i = 0; i < levels; i++)
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.02f + i * (size.y - 0.04f) / levels + 0.016f;
                    var lp = new Vector3((k - 1) * size.x * 0.32f, y, 0.02f);
                    info.shelfSlots.Add(new ShelfSlot { pos = go.transform.TransformPoint(lp), yaw = go.transform.eulerAngles.y,
                        sale = sale, shelf = id });
                    var tag = sale ? PriceCard.Make(go.transform, new Vector3(lp.x, y - 0.024f, size.z * 0.5f + 0.006f), 0.24f, 0.1f)
                        : null;
                    info.shelfTags.Add(tag);
                }
        }

        /// <summary>The Decor Studio in the back room: a craft table with a cutting mat, glue gun and pegboard.
        /// Arrange decor on the mat, then glue it into one new piece.</summary>
        static void DecoStudio(Transform root, LocInfo info, Vector3 pos, float yaw)
        {
            var mb = new MB();
            Color32 wood = C("b08050"), woodD = C("8a6038"), mat = C("2f7a5a"), cork = C("c8a070");
            float top = Workshop.DecoTop;
            mb.Box(new Vector3(0, top - 0.03f, 0), new Vector3(1.8f, 0.06f, 0.9f), wood);
            mb.Box(new Vector3(0, top + 0.002f, 0.03f), new Vector3(1.66f, 0.004f, 0.76f), mat);
            for (int i = 0; i <= 10; i++)
                mb.Box(new Vector3(-0.8f + i * 0.16f, top + 0.0045f, 0.03f), new Vector3(0.004f, 0.002f, 0.74f), C("5aa080"));
            for (int i = 0; i <= 4; i++)
                mb.Box(new Vector3(0, top + 0.0045f, -0.33f + i * 0.18f), new Vector3(1.64f, 0.002f, 0.004f), C("5aa080"));
            foreach (var x in new[] { -0.82f, 0.82f }) foreach (var z in new[] { -0.38f, 0.38f })
                mb.Box(new Vector3(x, (top - 0.06f) * 0.5f, z), new Vector3(0.07f, top - 0.06f, 0.07f), woodD);
            mb.Box(new Vector3(0, 0.22f, 0), new Vector3(1.66f, 0.03f, 0.78f), woodD);
            // bins of pebbles on the lower shelf
            var rr = new System.Random(7);
            for (int b = 0; b < 3; b++)
            {
                float bx = -0.55f + b * 0.55f;
                mb.Box(new Vector3(bx, 0.3f, 0.05f), new Vector3(0.42f, 0.13f, 0.5f), C("3a6a8a"));
                Color32 pc = b == 0 ? C("9a948a") : b == 1 ? C("5a4a44") : C("d8d0c0");
                for (int k = 0; k < 9; k++)
                    mb.Sphere(new Vector3(bx - 0.15f + (float)rr.NextDouble() * 0.3f, 0.37f, -0.15f + (float)rr.NextDouble() * 0.4f),
                        0.03f + (float)rr.NextDouble() * 0.02f, Mats.Shade(pc, 0.85f + (float)rr.NextDouble() * 0.3f), 4, 6);
            }
            // pegboard with tools
            mb.Box(new Vector3(0, top + 0.55f, -0.43f), new Vector3(1.8f, 1.0f, 0.03f), cork);
            for (int ix = 0; ix < 17; ix++) for (int iy = 0; iy < 9; iy++)
                mb.Box(new Vector3(-0.8f + ix * 0.1f, top + 0.1f + iy * 0.1f, -0.414f), new Vector3(0.012f, 0.012f, 0.002f), C("8a6a40"));
            mb.Box(new Vector3(-0.55f, top + 0.62f, -0.36f), new Vector3(0.5f, 0.02f, 0.12f), woodD);   // little paint shelf
            Color32[] paints = { C("ff6a3a"), C("ffd040"), C("40c0ff"), C("ff4fa0"), C("60d060") };
            for (int k = 0; k < 5; k++)
            {
                mb.Cylinder(new Vector3(-0.75f + k * 0.1f, top + 0.63f, -0.36f), 0.07f, 0.03f, 0.03f, 10, C("f4f0e4"));
                mb.Cylinder(new Vector3(-0.75f + k * 0.1f, top + 0.7f, -0.36f), 0.012f, 0.031f, 0.031f, 10, paints[k]);
            }
            // scissors + brushes on hooks
            mb.Push(new Vector3(0.15f, top + 0.7f, -0.4f), Quaternion.Euler(0, 0, 20));
            mb.Box(Vector3.zero, new Vector3(0.02f, 0.18f, 0.01f), C("a0a8b4"));
            mb.Torus(new Vector3(0, -0.11f, 0), 0.025f, 0.007f, 10, 4, C("ff6a3a"));
            mb.Pop();
            mb.Push(new Vector3(0.2f, top + 0.7f, -0.4f), Quaternion.Euler(0, 0, -20));
            mb.Box(Vector3.zero, new Vector3(0.02f, 0.18f, 0.01f), C("a0a8b4"));
            mb.Torus(new Vector3(0, -0.11f, 0), 0.025f, 0.007f, 10, 4, C("ff6a3a"));
            mb.Pop();
            for (int k = 0; k < 3; k++)
            {
                mb.Cylinder(new Vector3(0.4f + k * 0.08f, top + 0.45f, -0.4f), 0.2f, 0.008f, 0.007f, 6, C("b07a4a"));
                mb.Box(new Vector3(0.4f + k * 0.08f, top + 0.68f, -0.4f), new Vector3(0.03f, 0.05f, 0.012f), paints[k + 1]);
            }
            // hot glue gun on its stand, back right of the mat
            mb.Push(new Vector3(0.62f, top, -0.22f), Quaternion.Euler(0, -30, 0));
            mb.Box(new Vector3(0, 0.015f, 0), new Vector3(0.12f, 0.03f, 0.09f), C("3a3a44"));
            mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.05f, 0.07f, 0.16f), 0.02f, C("40c0ff"), 2);
            mb.RoundBox(new Vector3(0, 0.06f, -0.05f), new Vector3(0.04f, 0.1f, 0.04f), 0.015f, C("2a8ac0"), 2);
            mb.Cylinder(new Vector3(0, 0.12f, 0.08f), 0.04f, 0.008f, 0.004f, 8, C("c8ccd4"));
            mb.Cylinder(new Vector3(0, 0.125f, -0.08f), 0.09f, 0.008f, 0.008f, 8, C("f4f0e0"));
            mb.Pop();
            var go = EnvArt.Obj("DecoTable", mb, root, pos, yaw, false);
            go.layer = Layers.Interact;
            var it = go.AddComponent<Interact>();
            it.kind = IK.DecoTable;
            void Box(Vector3 c, Vector3 s)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
            Box(new Vector3(0, top - 0.03f, 0), new Vector3(1.8f, 0.06f, 0.9f));
            Box(new Vector3(0, top + 0.55f, -0.43f), new Vector3(1.8f, 1.0f, 0.04f));
            Box(new Vector3(0, 0.4f, 0), new Vector3(1.72f, 0.8f, 0.82f));
            Label(go.transform, "DECOR STUDIO", new Vector3(0, top + 1.2f, -0.4f), 0, 0.22f, H("ff8ad8"));
            info.decoTable = go.transform;
        }

        // ------------------------------------------------------------------ 0: the shop
        static void Shop(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0dc"), 1.25f, new Vector3(48, 35, 0), H("a8b8d8"), H("6a5a50"), H("4f9ae8"), H("cfe8ff"), H("8aa0b0"));
            // light switch by the front door (inside, right of the door)
            LightSwitch(root, new Vector3(-1.75f, 1.3f, 4.97f), 180);
            ShopSign.Hang(root, new Vector3(1.75f, 1.62f, 4.96f), 180);
            ShopSign.Hang(root, new Vector3(1.75f, 1.62f, 5.24f), 0);
            ShopSign.Neon(root, new Vector3(4.2f, 2.02f, 4.86f));
            // sales floor 14 x 10, back room 14 x 5 behind (-z)
            var st = new RoomStyle { wallA = H("bfe6e8"), wallB = H("9fd4d8"), wallPattern = 3, floorA = H("e8e0d0"), floorB = H("c8bca8"),
                floorType = 4, height = 3.4f, trim = H("2f8fb0") };
            st.ext = new ExtStyle { wall = 0, wallC = H("f6f3ea"), trim = H("2f8fb0"), roof = 1, awning = H("2f8fb0"), canopy = false,
                skip = 1 << 1, door = H("2f8fb0"), plinth = H("6a7a80") };
            ShopLooks.Style(st, 0);
            info.lookStyles[0] = st;
            info.lookRooms[0] = Room(root, new Vector3(-7, 0, -5), new Vector3(7, 0, 5), st,
                // wall 1 (-z) runs from +x to -x, so offset -4.5 puts the back door at x = +4.5, lined up with the
                // back room's door (its wall 0 runs -x to +x) and the delivery pad behind it
                new List<Vector4> { new Vector4(0, 0, 2.2f, 2.6f), new Vector4(1, -4.5f, 1.4f, 2.3f) },
                new List<Vector4> { new Vector4(0, -4.2f, 3.6f, 1.6f), new Vector4(0, 4.2f, 3.6f, 1.6f) });
            var back = new RoomStyle { wallA = H("d8d0c4"), wallB = H("c8bcb0"), wallPattern = 0, floorA = H("8a8a8a"),
                floorB = H("6a6a6a"), floorType = 2, height = 3.0f, trim = H("6a5a4a") };
            back.ext = new ExtStyle { wall = 1, wallC = H("b8644a"), wallC2 = H("d8d0c4"), trim = H("e8e0d4"), roof = 1, skip = 1 << 0,
                porchLight = false, canopy = false, plinth = H("7a7468") };
            ShopLooks.Style(back, 1);
            info.lookStyles[1] = back;
            info.lookRooms[1] = Room(root, new Vector3(-7, 0, -10.2f), new Vector3(7, 0, -5.2f), back,
                new List<Vector4> { new Vector4(0, 4.5f, 1.4f, 2.3f) }, null);
            // shop sign over the door
            var sign = EnvArt.Obj("ShopSign", EnvArt.Sign(new Vector2(5.2f, 1.0f), C("2f8fb0"), C("ffd040")), root,
                new Vector3(0, 3.38f, 5.22f), 0, false);
            FitSign(Label(sign.transform, Meta.I.shopName.ToUpper(), new Vector3(0, 0.05f, 0.04f), 0, 0.6f, H("fff8e0")), 4.7f, 0.6f);
            // counter with register
            EnvArt.Obj("Counter", EnvArt.Counter(3.0f, C("2f8fb0"), C("f0e8d8")), root, new Vector3(4.6f, 0, 2.6f), -90);
            var reg = new MB();
            reg.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.45f, 0.24f, 0.35f), 0.03f, C("3a3a44"));
            reg.Box(new Vector3(0, 0.3f, -0.05f), new Vector3(0.36f, 0.18f, 0.02f), G("40e0a0"));
            EnvArt.Obj("Register", reg, root, new Vector3(4.6f, 0.95f, 2.4f), -90);
            Station(root, IK.Radio, RadioProp.Case(), new Vector3(4.62f, 0.95f, 3.55f), -78);
            RadioProp.Attach(root.GetChild(root.childCount - 1).gameObject);
            // computer for ordering
            Station(root, IK.Computer, EnvArt.Desk(C("8a6a4a"), true), new Vector3(5.6f, 0, -3.6f), -90, "SHOP PC", H("40e0ff"));
            // decor
            EnvArt.Obj("Plant1", EnvArt.PottedPlant(rng, 1.2f), root, new Vector3(-6.3f, 0, 4.3f), 0);
            EnvArt.Obj("Plant2", EnvArt.PottedPlant(rng, 1.0f), root, new Vector3(6.3f, 0, 4.3f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(3.0f, 2.0f), C("2f8fb0"), C("ffd040")), root, new Vector3(0, 0, 3.5f), 0, false);
            // stocked shelving along the left wall + an island in the middle of the floor
            // the real one: gear for sale (shoppers buy what's on it), see ShelfStation
            ShelfStation(root, info, 0, new Vector3(2.4f, 2.0f, 0.5f), C("2f8fb0"), new Vector3(-6.7f, 0, 1.95f), 90, true,
                "GEAR FOR SALE");
            // (three shelves full of set dressing stood here; the numbers they drew are still drawn, or the town changes)
            EnvArt.ProductShelf(new Vector3(2.4f, 2.0f, 0.5f), C("2f8fb0"), 4, rng);
            EnvArt.ProductShelf(new Vector3(2.0f, 1.3f, 0.45f), C("ff8a2a"), 3, rng);
            EnvArt.ProductShelf(new Vector3(2.0f, 1.3f, 0.45f), C("ff8a2a"), 3, rng);
            // posters + decor on the walls
            EnvArt.Obj("Poster1", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("ffd040"), C("ff6a3a")), root,
                new Vector3(-2.5f, 1.9f, -4.97f), 0, false);
            EnvArt.Obj("Poster2", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("2fb8e0"), C("ffd040")), root,
                new Vector3(2.5f, 1.9f, -4.97f), 0, false);
            EnvArt.Obj("Poster3", EnvArt.FishPoster(new Vector2(0.8f, 1.0f), C("ff4fa0"), C("40d0ff")), root,
                new Vector3(6.97f, 1.9f, 0.4f), -90, false);
            EnvArt.Obj("Bench", EnvArt.Sofa(C("ff8a2a"), 1.6f), root, new Vector3(3.2f, 0, 4.3f), 180);
            EnvArt.Obj("Lamp1", EnvArt.Lamp(C("ffd040")), root, new Vector3(5.5f, 0, 4.55f), 0);
            for (int i = 0; i < 3; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f0e0")), root, new Vector3(-4 + i * 4, 3.4f, 0), 0, false);
            PointLight(root, new Vector3(-4, 3.0f, 0), H("fff0d8"), 9, 0.9f);
            PointLight(root, new Vector3(4, 3.0f, 0), H("fff0d8"), 9, 0.9f);
            PointLight(root, new Vector3(0, 2.6f, -7.7f), H("ffe8c8"), 10, 1.0f);
            EnvArt.Obj("Barnaby", EnvArt.Painting(new Vector2(0.8f, 1.0f), 77), root, new Vector3(-6.92f, 1.8f, -2.5f), 90, false);
            // back room: repair bench, sell bin, shelves, delivery
            info.benchPos = new Vector3(-4.5f, 0, -9.4f);
            var bench = new MB();
            bench.Box(new Vector3(0, 0.88f, 0), new Vector3(2.2f, 0.08f, 0.9f), C("b08050"));
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -0.38f, 0.38f })
                bench.Box(new Vector3(x, 0.44f, z), new Vector3(0.08f, 0.88f, 0.08f), C("5a5a64"));
            bench.Box(new Vector3(0, 1.5f, -0.42f), new Vector3(2.2f, 1.1f, 0.05f), C("8a7a6a"));
            for (int i = 0; i < 6; i++)
                bench.Box(new Vector3(-0.9f + i * 0.35f, 1.6f, -0.37f), new Vector3(0.05f, 0.3f, 0.04f), C("a0a0aa"));
            // rubber work mat with a grid, a lamp at the back, the Spare Parts Kit organiser (left) and the scrap bin (right)
            bench.Box(new Vector3(0, 0.922f, 0.04f), new Vector3(1.96f, 0.004f, 0.78f), C("2e5a46"));
            for (int i = 0; i <= 12; i++)
                bench.Box(new Vector3(-0.96f + i * 0.16f, 0.9245f, 0.04f), new Vector3(0.004f, 0.001f, 0.76f), C("4a8068"));
            for (int i = 0; i <= 4; i++)
                bench.Box(new Vector3(0, 0.9245f, -0.34f + i * 0.19f), new Vector3(1.94f, 0.001f, 0.004f), C("4a8068"));
            bench.Cylinder(new Vector3(0.42f, 0.92f, -0.36f), 0.55f, 0.018f, 0.018f, 8, C("5a5a64"));
            bench.Box(new Vector3(0.42f, 1.46f, -0.25f), new Vector3(0.03f, 0.03f, 0.24f), C("5a5a64"));
            bench.Cylinder(new Vector3(0.42f, 1.38f, -0.14f), 0.08f, 0.09f, 0.05f, 14, C("e8c040"));
            bench.Disc(new Vector3(0.42f, 1.379f, -0.14f), 0.085f, 14, Vector3.down, G("fff4c8"));
            var kit = Bench.Kit;
            var ks = Bench.KitSize;
            bench.Box(kit + new Vector3(0, ks.y * 0.5f, 0), ks, C("e8a030"));
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
            {
                var cpos = kit + new Vector3(-0.09f + i * 0.09f, ks.y + 0.001f, -0.045f + j * 0.09f);
                bench.Box(cpos, new Vector3(0.078f, 0.004f, 0.078f), C("8a5a18"));
                bench.Box(cpos + new Vector3(0, 0.006f, 0), new Vector3(0.03f, 0.01f, 0.03f), i == 1 ? C("c8ccd4")
                    : j == 0 ? C("2a2a2e")
                    : C("f0f0f0"));
            }
            var sb = Bench.Scrap;
            var ss = Bench.ScrapSize;
            bench.Box(sb + new Vector3(0, 0.006f, 0), new Vector3(ss.x, 0.012f, ss.z), C("8a2a2a"));
            bench.Box(sb + new Vector3(0, ss.y * 0.5f, ss.z * 0.5f - 0.006f), new Vector3(ss.x, ss.y, 0.012f), C("c83a3a"));
            bench.Box(sb + new Vector3(0, ss.y * 0.5f, -ss.z * 0.5f + 0.006f), new Vector3(ss.x, ss.y, 0.012f), C("c83a3a"));
            bench.Box(sb + new Vector3(ss.x * 0.5f - 0.006f, ss.y * 0.5f, 0), new Vector3(0.012f, ss.y, ss.z), C("c83a3a"));
            bench.Box(sb + new Vector3(-ss.x * 0.5f + 0.006f, ss.y * 0.5f, 0), new Vector3(0.012f, ss.y, ss.z), C("c83a3a"));
            bench.Box(sb + new Vector3(0, ss.y * 0.62f, ss.z * 0.5f + 0.001f), new Vector3(ss.x * 0.7f, 0.035f, 0.004f), C("f4e8d0"));
            Station(root, IK.Bench, bench, info.benchPos, 0, "REPAIR BENCH", H("ffd040"));
            Label(root, "SCRAP", info.benchPos + Bench.Scrap + new Vector3(0, ss.y * 0.62f, ss.z * 0.5f + 0.004f), 0, 0.05f, C("8a2a2a"));
            Label(root, "SPARE PARTS", info.benchPos + Bench.Kit + new Vector3(0, ks.y * 0.55f, ks.z * 0.5f + 0.004f), 0, 0.035f,
                C("5a3a08"));
            info.sellPos = new Vector3(-0.5f, 0, -9.3f);
            var bin = new MB();
            bin.Box(new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.9f, 0.9f), C("40a060"));
            bin.Box(new Vector3(0, 0.91f, 0), new Vector3(1.1f, 0.02f, 0.7f), C("204830"));
            bin.Box(new Vector3(0, 0.6f, 0.455f), new Vector3(0.6f, 0.25f, 0.01f), C("ffd040"));
            Station(root, IK.SellBin, bin, info.sellPos, 0, "SELL $", H("b0ffb0"));
            ShelfStation(root, info, 1, new Vector3(2.4f, 2.2f, 0.5f), C("8a8a94"), new Vector3(3.5f, 0, -9.9f), 0, false, "STORAGE");
            DecoStudio(root, info, new Vector3(-2.6f, 0, -5.68f), 180);
            EnvArt.Obj("Crate1", EnvArt.Crate(new Vector3(0.7f, 0.6f, 0.7f), C("b08850")), root, new Vector3(5.8f, 0, -6.2f), 20);
            EnvArt.Obj("Crate2", EnvArt.Crate(new Vector3(0.6f, 0.5f, 0.6f), C("a07840")), root, new Vector3(5.9f, 0.6f, -6.2f), 50);
            EnvArt.Obj("Barrel", EnvArt.Barrel(C("2f8fb0")), root, new Vector3(-6.3f, 0, -6.0f), 0);
            info.deliveryPos = new Vector3(4.5f, 0, -7.2f);
            var pad = new MB();
            pad.Box(new Vector3(0, 0.005f, 0), new Vector3(2.0f, 0.01f, 1.6f), C("ffd040"));
            pad.Box(new Vector3(0, 0.008f, 0), new Vector3(1.8f, 0.01f, 1.4f), C("3a3a44"));
            EnvArt.Obj("DeliveryPad", pad, root, info.deliveryPos, 0, false);
            Label(root, "DELIVERIES", info.deliveryPos + new Vector3(0, 0.02f, 0.95f), 0, 0.2f, H("ffd040")).transform.localRotation =
                Quaternion.Euler(90, 180, 0); // reads from the door
            info.trashPos = new Vector3(-6.2f, 0, -8.0f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            // van & spawn
            info.van = new Vector3(-6.5f, 0, 9.5f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.05f, 2.2f), 180);
            info.vanHome = info.van;
            info.vanHomeYaw = info.vanYaw;
            Town(root, info);
            info.placeArea = new Bounds(new Vector3(-1.0f, 0, -0.5f), new Vector3(11.5f, 4, 8.5f));
            info.keepClear.Add(new Bounds(new Vector3(4.5f, 1, -4.0f), new Vector3(1.9f, 4, 2.2f)));   // back-room door
            info.keepClear.Add(new Bounds(new Vector3(0f, 1, 4.0f), new Vector3(2.8f, 4, 2.2f)));      // front door
            info.shopperDoor = new Vector3(0, 0, 8.0f);
            info.shopperInside = new Vector3(0, 0, 3.0f);
            info.music = 0;
        }
    }
}

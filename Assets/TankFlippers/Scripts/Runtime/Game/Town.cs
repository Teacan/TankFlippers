using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>The town around the shop (location 0): Coral Street with a roundabout at each end, a park, neighbours,
    /// and three stores you can walk or drive to: Reef &amp; Ripple (fish and decor), Sparky's Spares (equipment,
    /// spare parts, repairs) and Glass Act (tanks, custom-built to order). Built deterministically on every peer.</summary>
    public static partial class Locations
    {
        public const float StreetZ = 16.5f, StreetHalf = 3.5f, TownEndX = 140f, RoundX = 152f, RoundR = 10.5f, LaneOff = 1.75f;
        public const int StoreFish = 0, StoreElectro = 1, StoreGlass = 2;
        public static readonly string[] StoreNames = { "Reef & Ripple", "Sparky's Spares", "Glass Act" };

        static MB[] townChunks;
        static Transform townSolids;
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        static MB Chunk(float x)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((x + 240f) / 40f), 0, townChunks.Length - 1);
            if (townChunks[i] == null) townChunks[i] = new MB();
            return townChunks[i];
        }

        /// <summary>Adds a piece of town decor to the merged mesh of its strip.</summary>
        static void Put(MB src, Vector3 pos, float yaw = 0) => Chunk(pos.x).Add(src, pos, yaw);

        /// <summary>A static box collider (players, props and the van bump into it).</summary>
        static void Solid(Vector3 c, Vector3 size, float yaw = 0)
        {
            var go = new GameObject("Solid");
            go.transform.SetParent(townSolids, false);
            go.transform.localPosition = c;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<BoxCollider>().size = size;
        }

        static void Wall(Transform root, Vector3 c, Vector3 size)
        {
            var go = new GameObject("TownEdge");
            go.transform.SetParent(root, false);
            go.transform.localPosition = c;
            go.layer = Layers.PlayerBlock;
            go.AddComponent<BoxCollider>().size = size;
        }

        static void StoreLamp(Transform root, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("StoreLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        static void SignBoard(Transform root, string text, Vector3 pos, float yaw, Vector2 size, Color32 bg, Color32 edge, Color textC, float textSize, bool glow = false)
        {
            var mb = new MB();
            mb.RoundBox(Vector3.zero, new Vector3(size.x, size.y, 0.1f), 0.04f, bg, 1);
            mb.Box(new Vector3(0, 0, -0.015f), new Vector3(size.x + 0.1f, size.y + 0.1f, 0.08f), edge);
            var go = EnvArt.Obj("Sign", mb, root, pos, yaw, false);
            Label(go.transform, text, new Vector3(0, 0, 0.056f), 0, textSize, textC, glow);
        }

        // ================================================================== the town
        static void Town(Transform root, LocInfo info, System.Random rng)
        {
            info.town = true;
            townChunks = new MB[13];
            townSolids = new GameObject("TownSolids").transform;
            townSolids.SetParent(root, false);
            Color grassA = H("6fc05a"), grassB = H("58a848");
            Ground(root, Rect.MinMaxRect(-430, -300, 430, 330), grassA, grassB);
            info.driveArea = Rect.MinMaxRect(-168f, -40f, 168f, 70f);
            // invisible town limits (behind the tree line)
            Wall(root, new Vector3(-171, 3, 15), new Vector3(1, 6, 120));
            Wall(root, new Vector3(171, 3, 15), new Vector3(1, 6, 120));
            Wall(root, new Vector3(0, 3, -43), new Vector3(344, 6, 1));
            Wall(root, new Vector3(0, 3, 73), new Vector3(344, 6, 1));

            Streets(root, info, rng);
            ShopLot(root, info, rng);
            Buildings(root, info, rng);
            Park(root, rng);
            FishStore(root, info, rng);
            ElectroStore(root, info, rng);
            GlassStore(root, info, rng);
            StreetFurniture(root, info, rng);
            Forest(root, rng);

            for (int i = 0; i < townChunks.Length; i++)
                if (townChunks[i] != null && townChunks[i].VertCount > 0) EnvArt.Obj("Town" + i, townChunks[i], root, Vector3.zero, 0, false);
            townChunks = null;

            // grass tufts on the lawns (unlit, like the job yards)
            var tuftMat = Mats.Particle(null, false);
            Color32 tb = Mats.Shade((Color32)grassB, 1.05f), tt = Mats.Shade((Color32)grassA, 1.38f);
            var tufts = HouseArt.GrassTufts(rng, Rect.MinMaxRect(-16f, 23f, 16f, 47f), 700, tb, tt, (x, z) => Mathf.Abs(x) > 1.4f && Mathf.Abs(z - 34f) > 1.4f && new Vector2(x, z - 34f).magnitude > 4.2f);
            Mats.MakeObj("ParkTufts", tufts.ToMesh("parktufts"), tuftMat, root, false);
            var t2 = HouseArt.GrassTufts(rng, Rect.MinMaxRect(-14f, 5.6f, 12f, 11f), 300, tb, tt, (x, z) => Mathf.Abs(x) > 0.9f && !(x < -2f && z < 11.2f && z > 7.8f));
            Mats.MakeObj("ShopTufts", t2.ToMesh("shoptufts"), tuftMat, root, false);
        }

        // ------------------------------------------------------------------ roads
        static void Streets(Transform root, LocInfo info, System.Random rng)
        {
            var mb = new MB();
            Color32 asphalt = C("5a5a64"), line = C("f0f0e0"), conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"), yellow = C("f2c43a");
            float z0 = StreetZ - StreetHalf, z1 = StreetZ + StreetHalf, X = TownEndX + 6f;
            mb.Box(new Vector3(0, -0.004f, StreetZ), new Vector3(2 * X, 0.012f, StreetHalf * 2), asphalt);
            for (float x = -X + 1f; x < X - 1f; x += 4f) mb.Box(new Vector3(x, 0.003f, StreetZ), new Vector3(2f, 0.01f, 0.14f), line);
            foreach (var z in new[] { z0 + 0.25f, z1 - 0.25f }) mb.Box(new Vector3(0, 0.003f, z), new Vector3(2 * X, 0.01f, 0.1f), line);
            // sidewalks + kerbs
            foreach (var sg in new[] { -1f, 1f })
            {
                float zc = StreetZ + sg * (StreetHalf + 0.9f), zk = StreetZ + sg * (StreetHalf + 0.04f);
                mb.Box(new Vector3(0, 0.012f, zc), new Vector3(2 * X, 0.045f, 1.8f), conc);
                for (float x = -X + 0.8f; x < X; x += 1.6f) mb.Box(new Vector3(x, 0.036f, zc), new Vector3(0.025f, 0.004f, 1.8f), joint);
                mb.Box(new Vector3(0, 0.025f, zk), new Vector3(2 * X, 0.09f, 0.14f), curb);
            }
            // zebra crossings
            foreach (var cx in new[] { 0f, 46f, -56f, 112f, -100f })
                for (float z = z0 + 0.5f; z < z1 - 0.4f; z += 0.9f) mb.Box(new Vector3(cx, 0.004f, z), new Vector3(3.2f, 0.01f, 0.5f), line);
            // roundabouts at both ends (traffic turns around here)
            foreach (var sx in new[] { -1f, 1f })
            {
                var c = new Vector3(sx * RoundX, 0, StreetZ);
                mb.Cylinder(c + new Vector3(0, -0.012f, 0), 0.014f, RoundR, RoundR, 48, asphalt);
                mb.Torus(c + new Vector3(0, 0.003f, 0), RoundR - 0.3f, 0.06f, 48, 3, line);
                mb.Cylinder(c, 0.14f, 4.9f, 4.9f, 40, curb);
                mb.Cylinder(c + new Vector3(0, 0.14f, 0), 0.06f, 4.75f, 4.75f, 40, C("5fb84a"));
                TownArt.FishStatue(mb, c + new Vector3(0, 0.2f, 0), 1.6f, sx < 0 ? C("ff8a3a") : C("3ac0e0"));
                TownArt.Flowers(mb, c + new Vector3(0, 0.1f, 3.2f), new Vector2(3.2f, 0.9f), rng);
                TownArt.Flowers(mb, c + new Vector3(0, 0.1f, -3.2f), new Vector2(3.2f, 0.9f), rng);
                Solid(c + new Vector3(0, 1.5f, 0), new Vector3(6.6f, 3f, 6.6f));
                // a sidewalk ring around the roundabout's outside edge
                mb.Torus(c + new Vector3(0, 0.02f, 0), RoundR + 0.9f, 0.05f, 48, 3, curb);
            }
            // parking areas: fish store front, Mega Mart, Glass Act yard
            mb.Box(new Vector3(46f, 0.004f, 7.9f), new Vector3(19f, 0.02f, 6.4f), C("6a6a72"));
            TownArt.ParkingBays(mb, 37.5f, 54.4f, 10.4f, 4.8f);
            mb.Box(new Vector3(83f, 0.004f, 28.2f), new Vector3(34f, 0.02f, 12.2f), C("6a6a72"));
            for (int row = 0; row < 2; row++)
            {
                float zr = row == 0 ? 23.0f : 33.4f;
                for (float x = 67.5f; x <= 98.6f; x += 2.7f) mb.Box(new Vector3(x, 0.016f, row == 0 ? zr + 2.4f : zr - 2.4f), new Vector3(0.1f, 0.01f, 4.8f), line);
            }
            mb.Box(new Vector3(115f, 0.004f, 8.0f), new Vector3(24f, 0.02f, 6.2f), C("8a8a90"));
            for (float x = 104f; x < 127f; x += 1.2f) mb.Box(new Vector3(x, 0.016f, 5.2f), new Vector3(0.6f, 0.01f, 0.25f), yellow);
            mb.Box(new Vector3(-56f, 0.004f, 24.4f), new Vector3(20f, 0.02f, 4.6f), C("6a6a72"));
            for (float x = -65f; x <= -47f; x += 2.7f) mb.Box(new Vector3(x, 0.016f, 24.4f), new Vector3(0.1f, 0.01f, 4.4f), line);
            // our driveway (van + trailer) out to the sidewalk
            float vx = info.van.x, vz = info.van.z;
            mb.Box(new Vector3(vx - 2.4f, 0.004f, vz), new Vector3(10.2f, 0.03f, 3.0f), C("b8b4ac"));
            mb.Box(new Vector3(vx + 2.2f, 0.004f, (vz + 1.5f + z0 - 1.8f) * 0.5f), new Vector3(7.2f, 0.03f, z0 - 1.8f - vz - 1.5f), C("b8b4ac"));
            for (float x = vx - 7.3f; x < vx + 2.6f; x += 2.0f) mb.Box(new Vector3(x, 0.02f, vz), new Vector3(0.025f, 0.004f, 3.0f), joint);
            EnvArt.Obj("Streets", mb, root, Vector3.zero, 0, false);

            // traffic loop: east on the south lane, round the east roundabout, west on the north lane, round the west one
            var path = info.trafficPath;
            float zs = StreetZ - LaneOff, zn = StreetZ + LaneOff, rr = RoundR - 3.0f;
            float ex = Mathf.Sqrt(rr * rr - LaneOff * LaneOff);
            for (float x = -RoundX + ex; x < RoundX - ex; x += 6f) path.Add(new Vector3(x, 0, zs));
            float a0 = Mathf.Atan2(-LaneOff, -ex), a1 = Mathf.Atan2(LaneOff, -ex) + Mathf.PI * 2f;
            for (float a = a0; a < a1; a += 0.16f) path.Add(new Vector3(RoundX + Mathf.Cos(a) * rr, 0, StreetZ + Mathf.Sin(a) * rr));
            for (float x = RoundX - ex; x > -RoundX + ex; x -= 6f) path.Add(new Vector3(x, 0, zn));
            a0 = Mathf.Atan2(LaneOff, ex); a1 = Mathf.Atan2(-LaneOff, ex) + Mathf.PI * 2f;
            for (float a = a0; a < a1; a += 0.16f) path.Add(new Vector3(-RoundX + Mathf.Cos(a) * rr, 0, StreetZ + Mathf.Sin(a) * rr));
            // pedestrians stroll along both sidewalks and through the park
            info.walkLanes.Add(new Vector4(-136f, StreetZ - StreetHalf - 1.3f, 136f, StreetZ - StreetHalf - 1.3f));
            info.walkLanes.Add(new Vector4(-136f, StreetZ + StreetHalf + 1.3f, 136f, StreetZ + StreetHalf + 1.3f));
            info.walkLanes.Add(new Vector4(0.6f, 23.5f, 0.6f, 46f));
            info.walkLanes.Add(new Vector4(-15f, 34.6f, 15f, 34.6f));
        }

        // ------------------------------------------------------------------ our own lot
        static void ShopLot(Transform root, LocInfo info, System.Random rng)
        {
            var mb = new MB();
            Color32 pave = C("d2cab8");
            float front = 5.16f, walk0 = StreetZ - StreetHalf - 1.8f;
            for (float z = front + 0.7f; z < walk0 - 0.25f; z += 0.62f)
                for (int k = -1; k <= 1; k += 2)
                {
                    mb.Push(new Vector3(k * 0.31f + ((float)rng.NextDouble() - 0.5f) * 0.06f, 0.008f, z), Quaternion.Euler(0, ((float)rng.NextDouble() - 0.5f) * 8f, 0));
                    mb.Box(Vector3.zero, new Vector3(0.56f, 0.04f, 0.52f), Mats.Shade(pave, 0.9f + (float)rng.NextDouble() * 0.15f));
                    mb.Pop();
                }
            Put(mb, Vector3.zero);
            foreach (var (x0, x1) in new[] { (-6.75f, -1.75f), (1.75f, 6.75f) })
                EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, 0.5f, 0.55f, rng, C("3a7a3a")), root, new Vector3((x0 + x1) * 0.5f, 0, front + 0.42f), 0, false, HouseArt.HedgeMat);
            foreach (var k in new[] { -1.35f, 1.35f }) EnvArt.Obj("Planter", HouseArt.Planter(rng, C("5a6a78")), root, new Vector3(k, 0, front + 0.8f), 0, false);
            EnvArt.Obj("Bench", HouseArt.Bench(C("b08050")), root, new Vector3(4.4f, 0, front + 1.75f), 180);
            Put(HouseArt.Mailbox(C("2a4a8a")), new Vector3(7.4f, 0, walk0 - 0.4f));
            // a sign by the street pointing at the shop
            SignBoard(root, Meta.I.shopName.ToUpper(), new Vector3(9.6f, 1.6f, walk0 - 0.3f), 0, new Vector2(2.6f, 0.7f), C("2f8fb0"), C("ffd040"), H("fff8e0"), 0.32f);
            var post = new MB(); foreach (var x in new[] { -1.1f, 1.1f }) post.Box(new Vector3(x, 0.65f, 0), new Vector3(0.1f, 1.3f, 0.1f), C("5a5e66"));
            Put(post, new Vector3(9.6f, 0, walk0 - 0.35f));
            Solid(new Vector3(9.6f, 1f, walk0 - 0.32f), new Vector3(2.7f, 2f, 0.2f));
        }

        // ------------------------------------------------------------------ neighbours along the street
        static void Buildings(Transform root, LocInfo info, System.Random rng)
        {
            float southF = 5.5f, northF = 27.5f;
            // (x, width, depth, floors, kind 0 shop / 1 apartments / 2 house, name, wall, awning, north side)
            var list = new (float x, float w, float d, int fl, int kind, string name, string wall, string awn, bool north)[]
            {
                (-26f, 13f, 10f, 2, 0, "THE BUBBLE TEA HOUSE", "f0d8c8", "ff8ab8", false),
                (-48f, 14f, 11f, 3, 1, null, "e8dcc8", "", false),
                (-70f, 12f, 10f, 2, 0, "SPIN CYCLE LAUNDROMAT", "cfe0ec", "3a8ae0", false),
                (-92f, 0, 0, 1, 2, null, "", "", false),
                (-112f, 0, 0, 1, 2, null, "", "", false),
                (-131f, 12f, 9f, 2, 0, "OLD TOM'S BAIT & TACKLE", "e8d0a0", "3a7a4a", false),
                (22f, 11f, 10f, 2, 0, "LOAF STORY BAKERY", "f4e8d0", "e8503a", false),
                (68f, 0, 0, 1, 2, null, "", "", false),
                (88f, 12f, 10f, 2, 0, "POST & PARCELS", "f4f2ec", "2a5aa0", false),
                (136f, 0, 0, 1, 2, null, "", "", false),
                (-30f, 14f, 10f, 1, 0, "THE SALTY SPOON DINER", "c8e8e0", "e84a4a", true),
                (-80f, 0, 0, 1, 2, null, "", "", true),
                (-98f, 12f, 10f, 2, 0, "CLIP JOINT BARBERS", "f0d0c8", "3a3a44", true),
                (-118f, 15f, 11f, 3, 1, null, "d8c8b8", "", true),
                (-136f, 0, 0, 1, 2, null, "", "", true),
                (28f, 12f, 10f, 2, 0, "BOOKWORM BOOKS", "d8e8c8", "5a3a8a", true),
                (50f, 0, 0, 1, 2, null, "", "", true),
                (134f, 0, 0, 1, 2, null, "", "", true),
            };
            foreach (var b in list)
            {
                float zf = b.north ? northF : southF, yaw = b.north ? 180f : 0f;
                var at = new Vector3(b.x, 0, zf);
                if (b.kind == 2)
                {
                    var house = HouseArt.NeighborHouse(rng, false, out float ndx);
                    Put(house, at, yaw);
                    var hb = house.ToMesh("nh").bounds;
                    var hc = Quaternion.Euler(0, yaw, 0) * hb.center;
                    Solid(at + hc, hb.size, yaw);
                    float dx = b.north ? b.x - ndx : b.x + ndx; // the door (the yaw mirrors x on the north side)
                    // path to the sidewalk + a mailbox + hedges
                    var pm = new MB();
                    float zs = b.north ? StreetZ + StreetHalf + 1.8f : StreetZ - StreetHalf - 1.8f;
                    float from = b.north ? zf - 0.6f : zf + 0.6f;
                    for (float z = Mathf.Min(from, zs) + 0.3f; z < Mathf.Max(from, zs) - 0.2f; z += 0.62f)
                        pm.Box(new Vector3(dx, 0.008f, z), new Vector3(1.0f, 0.04f, 0.5f), Mats.Shade(C("d2cab8"), 0.92f + (float)rng.NextDouble() * 0.1f));
                    Put(pm, Vector3.zero);
                    Put(HouseArt.Mailbox(TownArt.CarColors[rng.Next(TownArt.CarColors.Length)]), new Vector3(dx + 1.0f, 0, b.north ? zs + 0.4f : zs - 0.4f));
                    foreach (var k in new[] { -1f, 1f })
                        EnvArt.Obj("Hedge", HouseArt.Hedge(2.2f, 0.55f, 0.5f, rng, C("4a8a3a")), root, new Vector3(dx + k * 2.2f, 0, b.north ? zs + 0.6f : zs - 0.6f), 0, false, HouseArt.HedgeMat);
                    // a car in the drive
                    if (rng.NextDouble() < 0.6)
                    {
                        var car = new MB(); int st = rng.Next(4);
                        TownArt.Car(car, TownArt.CarColors[rng.Next(TownArt.CarColors.Length)], st);
                        var cp = new Vector3(dx + (dx > b.x ? -4.2f : 4.2f), 0, b.north ? zs + 3.4f : zs - 3.4f);
                        Put(car, cp, b.north ? 0 : 180);
                        Solid(cp + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, TownArt.CarLength(st)));
                    }
                    continue;
                }
                var mb = new MB();
                float signY = TownArt.Storefront(mb, rng, b.w, b.d, b.fl, C(b.wall), C("fbf8f2"), b.kind == 0 ? C(b.awn) : new Color32(0, 0, 0, 0), b.kind == 0, rng.NextDouble() < 0.4);
                Put(mb, at, yaw);
                Solid(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 2.5f, -b.d * 0.5f), new Vector3(b.w, 5f, b.d), yaw);
                if (b.name != null)
                {
                    var sp = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, signY + 0.3f, 0.32f);
                    SignBoard(root, b.name, sp, yaw, new Vector2(Mathf.Min(b.w - 1.2f, b.name.Length * 0.34f + 1.0f), 0.75f), C("2a2c34"), C(b.awn), H("fff4dc"), 0.34f);
                }
                // a bench and a planter by the door
                var side = Quaternion.Euler(0, yaw, 0);
                if (b.kind == 0)
                {
                    Put(HouseArt.Planter(rng, C("5a6a78")), at + side * new Vector3(-b.w * 0.28f, 0, 1.2f));
                    if (rng.NextDouble() < 0.6) { var bp = at + side * new Vector3(-b.w * 0.05f, 0, 1.5f); Put(HouseArt.Bench(C("b08050")), bp, yaw); Solid(bp + Vector3.up * 0.4f, new Vector3(1.7f, 0.8f, 0.6f), yaw); }
                }
            }
            // the diner gets tables outside, the café a few parasols
            for (int i = 0; i < 3; i++)
            {
                var t = new MB();
                t.Cylinder(Vector3.zero, 0.72f, 0.04f, 0.04f, 8, C("3a3e46"));
                t.Cylinder(new Vector3(0, 0.72f, 0), 0.04f, 0.4f, 0.4f, 16, C("f4f2ec"));
                t.Cylinder(new Vector3(0, 0.76f, 0), 1.5f, 0.03f, 0.03f, 6, C("a8acb4"));
                t.Cone(new Vector3(0, 2.0f, 0), 0.45f, 1.1f, 12, i % 2 == 0 ? C("ff8ab8") : C("fff4e8"));
                foreach (var a in new[] { 0f, 180f }) { t.Push(Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.65f), Quaternion.Euler(0, a, 0)); t.Box(new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.05f, 0.4f), C("3a3e46")); t.Box(new Vector3(0, 0.7f, 0.18f), new Vector3(0.4f, 0.45f, 0.04f), C("3a3e46")); t.Pop(); }
                var tp = new Vector3(-30f + i * 2.4f, 0, 7.3f);
                Put(t, tp, 90);
                Solid(tp + Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.9f));
            }
            // Mega Mart: big box store behind its car park
            {
                var mm = new MB();
                TownArt.Storefront(mm, rng, 32f, 17f, 2, C("f4f2ec"), C("e84a4a"), C("e84a4a"), true, false);
                var at = new Vector3(83f, 0, 34.6f);
                Put(mm, at, 180);
                Solid(at + new Vector3(0, 3f, 8.5f), new Vector3(32f, 6f, 17f));
                SignBoard(root, "MEGA MART", at + new Vector3(0, 7.4f, -0.4f), 180, new Vector2(9f, 1.8f), C("e84a4a"), C("ffd040"), H("fff8e8"), 1.0f);
                SignBoard(root, "open 24/7 · everything · probably", at + new Vector3(0, 3.6f, -0.35f), 180, new Vector2(7f, 0.5f), C("2a2c34"), C("e84a4a"), H("ffd040"), 0.24f);
                // trolleys
                var tr = new MB();
                for (int i = 0; i < 5; i++)
                {
                    tr.Box(new Vector3(i * 0.35f, 0.55f, 0), new Vector3(0.55f, 0.4f, 0.8f), C("a8acb4"));
                    tr.Box(new Vector3(i * 0.35f, 0.15f, 0), new Vector3(0.5f, 0.05f, 0.75f), C("5a5e66"));
                    tr.Box(new Vector3(i * 0.35f, 0.85f, -0.42f), new Vector3(0.5f, 0.04f, 0.04f), C("e84a4a"));
                }
                Put(tr, new Vector3(70f, 0, 32.4f), 90);
                // shoppers' cars in the bays
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 11; i++)
                    {
                        if (rng.NextDouble() < 0.4) continue;
                        var car = new MB(); int st = rng.Next(4);
                        TownArt.Car(car, TownArt.CarColors[rng.Next(TownArt.CarColors.Length)], st);
                        var cp = new Vector3(68.85f + i * 2.7f, 0, row == 0 ? 25.4f : 31.0f);
                        Put(car, cp, row == 0 ? 180 : 0);
                        Solid(cp + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, TownArt.CarLength(st)));
                    }
            }
            // gas station
            {
                var gs = new MB();
                TownArt.GasStation(gs, Vector3.zero);
                var at = new Vector3(115f, 0, 30.5f);
                Put(gs, at);
                foreach (var x in new[] { -4.5f, 4.5f }) foreach (var z in new[] { -2.5f, 2.5f }) Solid(at + new Vector3(x, 2.4f, z), new Vector3(0.4f, 4.8f, 0.4f));
                foreach (var z in new[] { -1.6f, 1.6f }) Solid(at + new Vector3(0, 0.9f, z), new Vector3(4.4f, 1.8f, 0.6f));
                var kiosk = new MB();
                TownArt.Storefront(kiosk, rng, 10f, 6f, 1, C("f4f2ec"), C("e8403a"), C("e8403a"), true);
                Put(kiosk, at + new Vector3(0, 0, 10.5f), 180);
                Solid(at + new Vector3(0, 2f, 13.5f), new Vector3(10f, 4f, 6f));
                SignBoard(root, "FUEL UP", at + new Vector3(0, 5.15f, -3.8f), 180, new Vector2(4f, 0.6f), C("e8403a"), C("f4f2ec"), H("ffffff"), 0.42f);
            }
        }

        // ------------------------------------------------------------------ Guppy Park (across from the shop)
        static void Park(Transform root, System.Random rng)
        {
            var mb = new MB();
            Color32 gravel = C("e0d4b8"), stone = C("c8c0b0");
            float zA = StreetZ + StreetHalf + 1.8f;
            mb.Box(new Vector3(0, 0.006f, (zA + 47f) * 0.5f), new Vector3(2.6f, 0.03f, 47f - zA), gravel);
            mb.Box(new Vector3(0, 0.006f, 34f), new Vector3(32f, 0.03f, 2.6f), gravel);
            mb.Cylinder(new Vector3(0, 0.0f, 34f), 0.035f, 5.2f, 5.2f, 40, gravel);
            TownArt.Fountain(mb, new Vector3(0, 0, 34f));
            Solid(new Vector3(0, 0.6f, 34f), new Vector3(6.4f, 1.2f, 6.4f));
            Solid(new Vector3(0, 2.2f, 34f), new Vector3(1.0f, 4f, 1.0f));
            TownArt.Playground(mb, new Vector3(-8.5f, 0, 42f), 0);
            Solid(new Vector3(-11.5f, 1.2f, 41.6f), new Vector3(1.6f, 2.4f, 1.6f));
            TownArt.Flowers(mb, new Vector3(-7f, 0, 28f), new Vector2(5f, 1.4f), rng);
            TownArt.Flowers(mb, new Vector3(7f, 0, 28f), new Vector2(5f, 1.4f), rng);
            TownArt.Flowers(mb, new Vector3(9f, 0, 40f), new Vector2(3f, 3f), rng);
            Put(mb, Vector3.zero);
            // benches facing the fountain
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 6.6f, 0, 34f + Mathf.Cos(a) * 6.6f);
                float yaw = i * 60f + 30f + 180f;
                Put(HouseArt.Bench(C("b08050")), p, yaw);
                Solid(p + Vector3.up * 0.4f, new Vector3(1.7f, 0.8f, 0.6f), yaw);
            }
            // a low hedge along the sidewalk with an opening for the path
            foreach (var (x0, x1) in new[] { (-15.5f, -1.8f), (1.8f, 15.5f) })
                EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, 0.6f, 0.6f, rng, C("4a8a3a")), root, new Vector3((x0 + x1) * 0.5f, 0, zA + 0.5f), 0, false, HouseArt.HedgeMat);
            SignBoard(root, "GUPPY PARK", new Vector3(-3.6f, 1.5f, zA + 1.3f), 180, new Vector2(2.4f, 0.6f), C("3a7a3a"), C("f4e8c8"), H("fff8e0"), 0.3f);
            // trees around the edge of the park
            for (int i = 0; i < 16; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (12.5f + (float)rng.NextDouble() * 2.5f), z = zA + 3f + (i / 2) * 3.0f;
                if (z > 47f) break;
                var p = new Vector3(x, 0, z);
                Put(i % 3 == 0 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f);
                Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
            }
        }

        // ------------------------------------------------------------------ shared store helpers
        /// <summary>One thing for sale on a shelf: its model, a buy collider (IK.StoreItem) and a price tag.</summary>
        static void ShopItem(Transform root, LocInfo info, int store, int item, Vector3 pos, float yaw, Vector3 room, float front = -1f)
        {
            var d = ItemDB.Get(item);
            if (d == null) return;
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = store, item = item, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var go = new GameObject("StoreItem" + idx);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.layer = Layers.Interact;
            Mesh mesh; Bounds b;
            if (d.model != PM.None)
            {
                mesh = PropArt.Get(d.model);
                b = mesh.bounds;
            }
            else
            {
                // tools have no model of their own: a product box in the store's colours
                var bm = new MB();
                Color32 bc0 = d.cat == ItemCat.Tool ? C("2f6ab0") : C("b08850"), band = d.tool == ToolId.Washer ? C("ffd040") : C("ff8a3a");
                TownArt.ProductBox(bm, new Vector3(0.42f, 0.32f, 0.22f), bc0, band);
                mesh = bm.ToMesh("productbox");
                b = mesh.bounds;
            }
            float s = Mathf.Min(1.6f, room.x / Mathf.Max(0.01f, b.size.x), room.y / Mathf.Max(0.01f, b.size.y), room.z / Mathf.Max(0.01f, b.size.z));
            var vis = Mats.MakeObj("Vis", mesh, PropView.IsPlant(d.model) ? Mats.VertexCullOff : Mats.Vertex, go.transform);
            vis.layer = Layers.Interact;
            vis.transform.localScale = Vector3.one * s;
            vis.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s + 0.005f, -b.center.z * s);
            var col = go.AddComponent<BoxCollider>();
            col.size = Vector3.Max(new Vector3(b.size.x * s, b.size.y * s, b.size.z * s), new Vector3(0.22f, 0.16f, 0.2f));
            col.center = new Vector3(0, col.size.y * 0.5f, 0);
            var it = go.AddComponent<Interact>(); it.kind = IK.StoreItem; it.id = idx;
            // price tag on the shelf edge below the item
            // (on a shelf the card clips onto the front lip; on a plinth it stands just in front of the item)
            float ty = front > 0 ? -0.04f : -0.035f; if (front <= 0) front = room.z * 0.5f + 0.02f;
            var card = new MB(); card.Box(Vector3.zero, new Vector3(Mathf.Min(room.x, 0.5f), 0.066f, 0.006f), C("ffe36a"));
            var cg = EnvArt.Obj("Tag", card, go.transform, new Vector3(0, ty, front), 0, false);
            slot.tag = Label(go.transform, "", new Vector3(0, ty, front + 0.005f), 0, 0.055f, H("1e3a4a"));
            slot.tag.rectTransform.sizeDelta = new Vector2(0.6f, 0.12f);
            slot.label = d.name;
        }

        /// <summary>A display tank with live fish of one species (local visuals) you can buy from (IK.StoreFish).</summary>
        static void FishTank(Transform root, LocInfo info, FishSpecies sp, TankSpec spec, Vector3 pos, float yaw, int count, bool feature = false)
        {
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = StoreFish, fish = sp.id, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var tv = TankView.Build(root, spec, pos, yaw, 600 + info.storeTanks.Count);
            info.storeTanks.Add(tv.transform);
            tv.SetWater(0.95f, 0f, spec.water);
            var lt = tv.gameObject.AddComponent<LocalTank>();
            lt.tank = tv;
            lt.AddFish(sp, count);
            var it = tv.gameObject.AddComponent<Interact>(); it.kind = IK.StoreFish; it.id = idx;
            // a price card on the stand
            float y = Mathf.Max(0.25f, spec.standHeight * 0.55f), z = spec.size.z * 0.5f + 0.09f;
            var card = new MB(); card.RoundBox(Vector3.zero, new Vector3(0.62f, 0.26f, 0.012f), 0.02f, feature ? C("ffe9a8") : C("fffaf0"), 1);
            EnvArt.Obj("Card", card, tv.transform, new Vector3(0, y, z - 0.01f), 0, false);
            slot.tag = Label(tv.transform, "", new Vector3(0, y, z), 0, 0.07f, H("1e3a4a"));
            slot.tag.rectTransform.sizeDelta = new Vector2(0.7f, 0.3f);
            slot.label = sp.name;
        }

        static TankSpec Spec(Vector3 size, int frame, int stand, float sh, int sub, int bg, Water w, System.Random r)
            => new TankSpec { size = size, frame = frame, stand = stand, standHeight = sh, substrate = sub, background = bg, water = w, seed = r.Next() };

        static RoomStyle StoreStyle(string wallA, string wallB, int pattern, string floorA, string floorB, int floorType, string trim, ExtStyle ext)
            => new RoomStyle { wallA = H(wallA), wallB = H(wallB), wallPattern = pattern, floorA = H(floorA), floorB = H(floorB), floorType = floorType, height = 3.6f, trim = H(trim), ext = ext };

        /// <summary>The fish species a town store keeps in its display tanks (deterministic per seed).</summary>
        static List<FishSpecies> StoreFishList(System.Random r, Water water, int n, int maxRarity)
        {
            var pool = new List<FishSpecies>();
            foreach (var s in FishDB.All) if (s.cat == FishCat.Normal && s.water == water && (int)s.rarity <= maxRarity && s.rarity != Rarity.Legendary) pool.Add(s);
            pool.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.id.CompareTo(b.id));
            var res = new List<FishSpecies>();
            // a spread from cheap to fancy
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((i + (float)r.NextDouble() * 0.9f) / n * pool.Count), 0, pool.Count - 1);
                res.Add(pool[k]); pool.RemoveAt(k);
            }
            return res;
        }

        // ------------------------------------------------------------------ Reef & Ripple: fish, decor, plants, gravel
        static void FishStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 36f, X1 = 56f, Z0 = -10f, Z1 = 4f, CX = 46f;
            var ext = new ExtStyle { wall = 2, wallC = H("e8f6f4"), trim = H("1a8a9a"), roof = 1, awning = H("1a8a9a"), canopy = true, door = H("1a8a9a"), plinth = H("6a7a80") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1), StoreStyle("bfe8f0", "a8dce8", 3, "e8f4f4", "c8e0e4", 1, "1a8a9a", ext),
                new List<Vector4> { new Vector4(0, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(0, -6f, 4f, 1.8f), new Vector4(0, 6f, 4f, 1.8f) });
            SignBoard(root, "REEF & RIPPLE", new Vector3(CX, 3.55f, Z1 + 0.25f), 0, new Vector2(6.4f, 1.0f), C("1a8a9a"), C("ffd040"), H("fffbe8"), 0.62f);
            SignBoard(root, "fish · decor · plants", new Vector3(CX, 2.85f, Z1 + 0.24f), 0, new Vector2(3.2f, 0.36f), C("fffbe8"), C("1a8a9a"), H("1a6a7a"), 0.2f);
            var lights = H("eaf8ff");
            StoreLamp(root, new Vector3(41f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(51f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(46f, 3.1f, -8f), H("bfe8ff"), 9f, 0.8f);
            for (int i = 0; i < 4; i++) EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f8f8")), root, new Vector3(39.5f + i * 4.6f, 3.6f, -3f), 0, false);

            int lvl = Meta.I != null ? Meta.I.Level : 1;
            var r = new System.Random(rng.Next());
            // freshwater wall: 6 tanks along the back
            var fresh = StoreFishList(r, Water.Fresh, 6, 2);
            for (int i = 0; i < fresh.Count; i++)
            {
                var spec = Spec(new Vector3(1.2f, 0.55f, 0.45f), i % 2 == 0 ? 0 : 6, 2, 0.8f, r.Next(6) % 5, 1, Water.Fresh, r);
                FishTank(root, info, fresh[i], spec, new Vector3(38.6f + i * 3.0f, 0, Z0 + 0.62f), 0, 4 + r.Next(4));
            }
            Label(root, "FRESHWATER", new Vector3(CX, 2.75f, Z0 + 0.12f), 0, 0.36f, H("1a6a7a"));
            // saltwater wall on the right, under a blue light
            var salt = StoreFishList(r, Water.Salt, 3, 2);
            for (int i = 0; i < salt.Count; i++)
            {
                var spec = Spec(new Vector3(1.4f, 0.6f, 0.5f), 5, 2, 0.75f, 4, 3, Water.Salt, r);
                FishTank(root, info, salt[i], spec, new Vector3(X1 - 0.65f, 0, -6.8f + i * 3.0f), -90, 3 + r.Next(3));
            }
            Label(root, "SALTWATER", new Vector3(X1 - 0.12f, 2.75f, -3.8f), -90, 0.36f, H("2a5aa0"));
            StoreLamp(root, new Vector3(X1 - 1.5f, 2.6f, -3.8f), H("7ab8ff"), 7f, 1.0f);
            // the fish of the week: something rare on a gold stand in the middle of the floor
            var rare = StoreFishList(r, r.NextDouble() < 0.5 ? Water.Fresh : Water.Salt, 1, 3);
            if (rare.Count > 0 && rare[0].rarity < Rarity.Rare)
            {
                foreach (var s in FishDB.All) if (s.cat == FishCat.Normal && s.rarity == Rarity.Rare && s.water != Water.Brackish) { rare[0] = s; if (r.NextDouble() < 0.3) break; }
            }
            if (rare.Count > 0)
            {
                var spec = Spec(new Vector3(1.4f, 0.7f, 0.6f), 3, 3, 0.65f, 4, rare[0].water == Water.Salt ? 3 : 4, rare[0].water == Water.Salt ? Water.Salt : Water.Fresh, r);
                FishTank(root, info, rare[0], spec, new Vector3(51.0f, 0, -6.4f), 0, 2, true);
                Label(root, "FISH OF THE WEEK", new Vector3(51.0f, 2.25f, -6.4f), 0, 0.28f, H("ff8a2a"));
            }
            // decor, plants, gravel and supplies on two gondolas
            var items = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Plant) items.Add(d.id);
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Decor) items.Add(d.id);
            foreach (var d in ItemDB.All) if (!d.hidden && d.substrate >= 0) items.Add(d.id);
            items.Add(ItemDB.SaltMix);
            var food = ItemDB.All.Find(d => d.cat == ItemCat.Supply && d.model == PM.None);
            if (food != null) items.Add(food.id);
            int next = 0;
            const float GW = 6f, GH = 1.5f, GD = 0.9f; const int GL = 3, PerRow = 6;
            foreach (var gz in new[] { -2.4f, 0.4f })
            {
                var g = new MB();
                TownArt.StoreShelf(g, GW, GH, GD, GL, C("1a8a9a"), C("f4f0e4"), false);
                g.Box(new Vector3(0, GH * 0.5f, 0), new Vector3(GW - 0.1f, GH - 0.1f, 0.04f), C("cfe8ec"));
                var gc = new Vector3(43.0f, 0, gz);
                EnvArt.Obj("Gondola", g, root, gc, 0, false);
                Solid(gc + new Vector3(0, GH * 0.5f, 0), new Vector3(GW, GH, GD));
                foreach (var face in new[] { 1f, -1f })
                    for (int lv = 0; lv < GL; lv++)
                        for (int k = 0; k < PerRow && next < items.Count; k++)
                        {
                            float x = gc.x + (k - (PerRow - 1) * 0.5f) * (GW - 0.3f) / PerRow;
                            var p = new Vector3(x, TownArt.ShelfY(GH, GL, lv), gc.z + face * GD * 0.25f);
                            ShopItem(root, info, StoreFish, items[next++], p, face > 0 ? 0 : 180, new Vector3(0.8f, (GH - 0.2f) / GL - 0.1f, GD * 0.42f), GD * 0.25f + 0.014f);
                        }
            }
            // counter by the door, the assistant behind it
            var counter = new MB(); TownArt.CounterTill(counter, 3.2f, C("1a8a9a"), C("f4f0e4"));
            EnvArt.Obj("Counter", counter, root, new Vector3(X0 + 2.7f, 0, 1.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(X0 + 1.5f, 0, 1.2f), yaw = 90, look = 3, store = StoreFish,
                lines = new[] { "Welcome to Reef & Ripple!", "Bags are free. Fish are not.", "Please don't tap the glass.", "Fresh stock every morning!", "Hold a bag and buy more of the same: same bag!" } });
            Label(root, "Buy fish right out of the tanks. Same fish again? Same bag!", new Vector3(X0 + 0.12f, 2.3f, 1.2f), 90, 0.16f, H("1a5a6a"));
            // decoration: posters, plants, bubble columns, a rug
            EnvArt.Obj("Poster", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("2fb8e0"), C("ffd040")), root, new Vector3(X0 + 0.08f, 1.9f, -5.5f), 90, false);
            EnvArt.Obj("Poster", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("ff6a3a"), C("40d0ff")), root, new Vector3(X0 + 0.08f, 1.9f, -2.2f), 90, false);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(X1 - 0.8f, 0, Z1 - 0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.1f), root, new Vector3(X1 - 2.6f, 0, Z1 - 0.7f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.6f, 1.6f), C("1a8a9a"), C("ffd040")), root, new Vector3(CX, 0, Z1 - 1.2f), 0, false);
            var bub = new MB();
            foreach (var bx in new[] { -1.6f, 1.6f })
            {
                bub.Cylinder(new Vector3(bx, 0, 0), 0.2f, 0.28f, 0.28f, 16, C("2a3040"));
                bub.Cylinder(new Vector3(bx, 0.2f, 0), 1.7f, 0.2f, 0.2f, 16, G("40c8ff"));
                bub.Cylinder(new Vector3(bx, 1.9f, 0), 0.12f, 0.26f, 0.26f, 16, C("2a3040"));
            }
            EnvArt.Obj("BubbleColumns", bub, root, new Vector3(CX, 0, 2.5f), 0);
            // a school of hanging fish mobiles
            var mob = new MB();
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(40f + i * 3.6f, 2.7f + (i % 2) * 0.2f, -4.5f + (i % 3) * 1.2f);
                mob.Cylinder(p + new Vector3(0, 0.5f, 0), 0.4f, 0.005f, 0.005f, 4, C("a8acb4"));
                mob.Push(p, Quaternion.Euler(0, 0, 90)); TownArt.FishStatue(mob, Vector3.zero, 0.22f, TownArt.CarColors[i * 2 % TownArt.CarColors.Length]); mob.Pop();
            }
            EnvArt.Obj("Mobiles", mob, root, Vector3.zero, 0, false);
            // cars parked out front
            for (int i = 0; i < 6; i++)
            {
                if (i == 2 || i == 3 || rng.NextDouble() < 0.45) continue; // keep the walk to the door clear
                var car = new MB(); int st = rng.Next(4);
                TownArt.Car(car, TownArt.CarColors[rng.Next(TownArt.CarColors.Length)], st);
                var cp = new Vector3(38.85f + i * 2.7f, 0, 8.0f);
                Put(car, cp, rng.NextDouble() < 0.5 ? 0 : 180);
                Solid(cp + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, TownArt.CarLength(st)));
            }
        }

        // ------------------------------------------------------------------ Sparky's Spares: equipment, spare parts, repairs
        static void ElectroStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = -66f, X1 = -46f, Z0 = 27f, Z1 = 41f, CX = -56f;
            var ext = new ExtStyle { wall = 1, wallC = H("c8644a"), wallC2 = H("e0d8cc"), trim = H("2a2c34"), roof = 1, awning = H("ffd040"), canopy = true, door = H("ffd040"), plinth = H("5a5e66") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1), StoreStyle("f0ece4", "e0dcd4", 0, "5a5e66", "4a4e56", 2, "ffd040", ext),
                new List<Vector4> { new Vector4(1, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(1, -6f, 4f, 1.8f), new Vector4(1, 6f, 4f, 1.8f) });
            SignBoard(root, "SPARKY'S SPARES", new Vector3(CX, 3.55f, Z0 - 0.25f), 180, new Vector2(7.2f, 1.0f), C("2a2c34"), C("ffd040"), H("ffd040"), 0.6f, true);
            SignBoard(root, "pumps · heaters · lights · repairs", new Vector3(CX, 2.85f, Z0 - 0.24f), 180, new Vector2(4.2f, 0.36f), C("ffd040"), C("2a2c34"), H("2a2c34"), 0.2f);
            StoreLamp(root, new Vector3(-61f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            StoreLamp(root, new Vector3(-51f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            for (int i = 0; i < 4; i++) EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("e8e8e0")), root, new Vector3(-62.5f + i * 4.6f, 3.6f, 34f), 0, false);
            // back wall: equipment + spare parts
            var equip = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Equipment) equip.Add(d.id);
            equip.Add(ItemDB.SpareParts);
            {
                const float W = 7.5f, Hh = 2.1f, D = 0.55f; const int L = 3, Per = 5;
                var sh = new MB(); TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"));
                var sc = new Vector3(-58f, 0, Z1 - 0.4f);
                EnvArt.Obj("WallShelf", sh, root, sc, 180, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(W, Hh, D));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < equip.Count; k++)
                    {
                        var p = new Vector3(sc.x - (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per, TownArt.ShelfY(Hh, L, lv), sc.z - 0.04f);
                        ShopItem(root, info, StoreElectro, equip[n++], p, 180, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f), D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "EQUIPMENT", new Vector3(sc.x, Hh + 0.35f, sc.z - 0.1f), 180, 0.3f, H("2a2c34"));
            }
            // left wall: tool upgrades on a pegboard shelf
            var tools = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Tool) tools.Add(d.id);
            {
                const float W = 7.5f, Hh = 1.6f, D = 0.5f; const int L = 2, Per = 5;
                var pb = new MB(); TownArt.Pegboard(pb, W, 1.2f, C("c8a070"));
                EnvArt.Obj("Pegboard", pb, root, new Vector3(X0 + 0.12f, 2.25f, 34.5f), 90, false);
                var sh = new MB(); TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"), false);
                var sc = new Vector3(X0 + 0.4f, 0, 34.5f);
                EnvArt.Obj("ToolShelf", sh, root, sc, 90, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(D, Hh, W));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < tools.Count; k++)
                    {
                        var p = new Vector3(sc.x + 0.04f, TownArt.ShelfY(Hh, L, lv), sc.z + (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per);
                        ShopItem(root, info, StoreElectro, tools[n++], p, 90, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f), D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "TOOL UPGRADES", new Vector3(X0 + 0.15f, 3.2f, 34.5f), 90, 0.3f, H("2a2c34"));
            }
            // right wall: a wall of TVs
            var tvs = new MB(); TownArt.TvWall(tvs, 4, 2, rng);
            EnvArt.Obj("TvWall", tvs, root, new Vector3(X1 - 0.12f, 0, 36.5f), -90, false);
            // repair desk with the technician behind it
            info.repairDesk = new Vector3(-50.5f, 0, 37.2f);
            var desk = new MB();
            desk.Box(new Vector3(0, 0.95f, 0), new Vector3(2.6f, 0.08f, 1.0f), C("8a6a4a"));
            foreach (var x in new[] { -1.2f, 1.2f }) desk.Box(new Vector3(x, 0.47f, 0), new Vector3(0.1f, 0.94f, 0.9f), C("2a2c34"));
            desk.Box(new Vector3(0, 0.5f, 0.45f), new Vector3(2.4f, 0.8f, 0.04f), C("ffd040"));
            desk.RoundBox(new Vector3(-0.8f, 1.08f, -0.2f), new Vector3(0.36f, 0.18f, 0.3f), 0.03f, C("3a3a44"), 1);   // soldering station
            desk.Box(new Vector3(-0.8f, 1.12f, -0.04f), new Vector3(0.2f, 0.06f, 0.01f), G("ff6a3a"));
            desk.Cylinder(new Vector3(0.6f, 0.99f, -0.1f), 0.5f, 0.015f, 0.015f, 6, C("5a5e66"));                       // magnifier lamp
            desk.Torus(new Vector3(0.6f, 1.5f, 0.05f), 0.12f, 0.02f, 14, 4, C("5a5e66"));
            desk.Disc(new Vector3(0.6f, 1.5f, 0.05f), 0.11f, 14, Vector3.up, G("fff0c0"));
            for (int i = 0; i < 4; i++) desk.Sphere(new Vector3(0.1f + i * 0.12f, 1.0f, 0.2f), 0.03f, TownArt.CarColors[i], 4, 6);
            Station(root, IK.RepairDesk, desk, info.repairDesk, 180, "REPAIR SERVICE", H("ffd040"));
            info.keepers.Add(new Keeper { pos = info.repairDesk + new Vector3(0, 0, 1.0f), yaw = 180, look = 5, store = StoreElectro,
                lines = new[] { "Broken pump? Hand it over.", "I fix anything that hums.", "Bring broken gear here, I'll fix it on the spot.", "Don't lick the batteries." } });
            // till by the door
            var till = new MB(); TownArt.CounterTill(till, 2.6f, C("2a2c34"), C("ffd040"));
            EnvArt.Obj("Counter", till, root, new Vector3(-62.0f, 0, 30.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(-63.2f, 0, 30.2f), yaw = 90, look = 7, store = StoreElectro,
                lines = new[] { "Welcome to Sparky's!", "If it hums, we sell it.", "Batteries not included. Ever.", "Cheaper than online, and no waiting!" } });
            // clutter: cable reels, boxes, a neon OPEN in the window
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.8f, 0.6f, 0.6f), C("b08850")), root, new Vector3(-48f, 0, 39.5f), 15);
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.6f, 0.5f, 0.6f), C("a07840")), root, new Vector3(-48.2f, 0.6f, 39.6f), 40);
            var reel = new MB(); foreach (var x in new[] { -0.3f, 0.3f }) { reel.Push(new Vector3(x, 0.5f, 0), Quaternion.Euler(0, 0, 90)); reel.Cylinder(new Vector3(0, -0.06f, 0), 0.12f, 0.5f, 0.5f, 18, C("b08050")); reel.Pop(); }
            reel.Push(new Vector3(0, 0.5f, 0), Quaternion.Euler(0, 0, 90)); reel.Cylinder(new Vector3(0, -0.3f, 0), 0.6f, 0.38f, 0.38f, 18, C("e84a4a")); reel.Pop();
            EnvArt.Obj("CableReel", reel, root, new Vector3(-53.5f, 0, 39.8f), 0);
            var neon = new MB(); neon.RoundBox(Vector3.zero, new Vector3(1.2f, 0.5f, 0.04f), 0.08f, C("1a1a22"), 1);
            EnvArt.Obj("Neon", neon, root, new Vector3(-50f, 1.8f, Z0 + 0.3f), 180, false);
            Label(root, "OPEN", new Vector3(-50f, 1.8f, Z0 + 0.27f), 180, 0.34f, H("ff4fa0"), true);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.6f, 1.6f), C("2a2c34"), C("ffd040")), root, new Vector3(CX, 0, Z0 + 1.2f), 0, false);
        }

        // ------------------------------------------------------------------ Glass Act: tanks and custom builds
        static void GlassStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 102f, X1 = 128f, Z0 = -14f, Z1 = 4f, CX = 115f, PX = 116f;
            var ext = new ExtStyle { wall = 4, wallC = H("dfe6ea"), trim = H("2a6ab0"), roof = 1, canopy = false, door = H("2a6ab0"), plinth = H("5a6a7a") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1), StoreStyle("f4f6f8", "e4e8ec", 0, "c8ccd0", "b8bcc0", 2, "2a6ab0", ext),
                new List<Vector4> { new Vector4(0, -7f, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(0, -2f, 4f, 2.0f), new Vector4(0, -11f, 1.6f, 1.6f) });
            SignBoard(root, "GLASS ACT", new Vector3(X0 + 6f, 3.6f, Z1 + 0.25f), 0, new Vector2(5.0f, 1.0f), C("2a6ab0"), C("bfe6f0"), H("ffffff"), 0.66f);
            SignBoard(root, "custom aquariums · any size · any style", new Vector3(X0 + 6f, 2.95f, Z1 + 0.24f), 0, new Vector2(4.4f, 0.34f), C("ffffff"), C("2a6ab0"), H("2a5a8a"), 0.18f);
            // a (closed) roll-up workshop door on the front
            var roll = new MB();
            roll.Box(new Vector3(0, 1.7f, 0), new Vector3(4.2f, 3.4f, 0.06f), C("a8b0bc"));
            for (float y = 0.2f; y < 3.4f; y += 0.22f) roll.Box(new Vector3(0, y, 0.035f), new Vector3(4.2f, 0.03f, 0.01f), C("8a929e"));
            roll.Box(new Vector3(0, 3.45f, 0.05f), new Vector3(4.6f, 0.2f, 0.2f), C("2a6ab0"));
            EnvArt.Obj("RollDoor", roll, root, new Vector3(123f, 0, Z1 + 0.2f), 0, false);
            StoreLamp(root, new Vector3(108f, 3.1f, -5f), H("f4f8ff"), 11f, 1.1f);
            StoreLamp(root, new Vector3(122f, 3.1f, -6f), H("fff4e0"), 11f, 1.0f);
            for (int i = 0; i < 2; i++) EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f0f0")), root, new Vector3(105.5f + i * 6f, 3.6f, -5f), 0, false);
            // glass partition between showroom and workshop, open at the front
            var part = new MB();
            part.Box(new Vector3(0, 0.5f, 0), new Vector3(0.14f, 1.0f, 12.6f), C("2a6ab0"));
            for (float z = -6.2f; z <= 6.21f; z += 2.1f) part.Box(new Vector3(0, 1.8f, z), new Vector3(0.1f, 3.6f, 0.08f), C("2a6ab0"));
            var pc = new Vector3(PX, 0, Z0 + 6.4f);
            EnvArt.Obj("Partition", part, root, pc, 0, false);
            Solid(pc + new Vector3(0, 1.8f, 0), new Vector3(0.16f, 3.6f, 12.6f));
            var pg = new MB(); pg.Box(new Vector3(0, 2.3f, 0), new Vector3(0.02f, 2.6f, 12.5f), new Color32(255, 255, 255, 255));
            var pgo = Mats.MakeObj("PartitionGlass", pg.ToMesh("partglass"), Mats.Glass(), root, false);
            pgo.transform.localPosition = pc;
            // showroom tanks with fish
            var r = new System.Random(rng.Next());
            var t1 = TankView.Build(root, Spec(new Vector3(2.2f, 0.7f, 0.6f), 1, 1, 0.65f, 5, 4, Water.Fresh, r), new Vector3(106f, 0, Z0 + 0.75f), 0, 650);
            var t2 = TankView.Build(root, Spec(new Vector3(1.6f, 0.9f, 0.7f), 5, 4, 0.5f, 4, 3, Water.Salt, r), new Vector3(111.5f, 0, Z0 + 0.85f), 0, 651);
            foreach (var (tv, w) in new[] { (t1, Water.Fresh), (t2, Water.Salt) })
            {
                tv.SetWater(0.95f, 0f, w);
                var lt = tv.gameObject.AddComponent<LocalTank>(); lt.tank = tv;
                var sp = StoreFishList(r, w, 2, 1);
                foreach (var s in sp) lt.AddFish(s, 4);
                info.storeTanks.Add(tv.transform);
                PropView.Create(PM.Driftwood, tv.decorRoot, false, false).transform.localPosition = new Vector3(-0.4f, tv.baseY, 0);
                PropView.Create(w == Water.Salt ? PM.BrainCoral : PM.AmazonSword, tv.decorRoot, false, false).transform.localPosition = new Vector3(0.35f, tv.baseY, -0.05f);
            }
            Label(root, "BUILT HERE", new Vector3(109f, 2.6f, Z0 + 0.12f), 0, 0.34f, H("2a6ab0"));
            // stock tanks in their boxes along the partition
            var stock = new List<int> { ItemDB.TankNano, ItemDB.TankStd, ItemDB.TankBig, ItemDB.TankReef, ItemDB.TableCase };
            var plinth = new MB(); plinth.Box(new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.2f, 10.6f), C("2a3040"));
            EnvArt.Obj("Plinth", plinth, root, new Vector3(PX - 1.0f, 0, -6.6f), 0);
            for (int i = 0; i < stock.Count; i++)
                ShopItem(root, info, StoreGlass, stock[i], new Vector3(PX - 1.0f, 0.2f, -10.8f + i * 2.1f), -90, new Vector3(1.0f, 0.7f, 0.9f));
            // the custom-tank counter with the preview podium in front of it
            info.glassPreview = new Vector3(109f, 0, -6.2f);
            var pod = new MB(); TownArt.Podium(pod, 2.0f);
            EnvArt.Obj("Podium", pod, root, info.glassPreview, 0);
            info.tankCounter = new Vector3(103.6f, 0, -6.2f);
            var cmb = new MB(); TownArt.CounterTill(cmb, 2.4f, C("2a6ab0"), C("f4f6f8"));
            cmb.Box(new Vector3(-0.3f, 1.35f, 0), new Vector3(0.7f, 0.45f, 0.04f), C("1a1a22"));                    // a tablet with the designer on it
            cmb.Box(new Vector3(-0.3f, 1.35f, 0.022f), new Vector3(0.62f, 0.37f, 0.005f), G("40e0ff"));
            Station(root, IK.TankCounter, cmb, info.tankCounter, 90, "CUSTOM TANKS", H("40e0ff"));
            info.keepers.Add(new Keeper { pos = info.tankCounter + new Vector3(-1.0f, 0, 0), yaw = 90, look = 9, store = StoreGlass,
                lines = new[] { "Welcome to Glass Act!", "Any size, any style. Tell me your dream tank.", "Custom tanks are built while you wait.", "Mind the silicone, it's still wet." } });
            // workshop: glass rack, cutting table, the build bay where orders come together
            var rack = new MB(); TownArt.GlassRack(rack, 6);
            EnvArt.Obj("GlassRack", rack, root, new Vector3(126.4f, 0, -4.5f), 90);
            var cut = new MB(); TownArt.CuttingTable(cut);
            EnvArt.Obj("CuttingTable", cut, root, new Vector3(121.5f, 0, -1.6f), 0);
            info.buildBay = new Vector3(122f, 0, -10.6f);
            var bay = new MB(); TownArt.BuildBay(bay);
            EnvArt.Obj("BuildBay", bay, root, info.buildBay, 0, false);
            Solid(info.buildBay + new Vector3(0, 0.1f, 0), new Vector3(3.4f, 0.2f, 2.0f));
            info.glassBay = new Vector3(119.0f, 0, -7.4f);
            var pad = new MB();
            pad.Box(new Vector3(0, 0.005f, 0), new Vector3(1.8f, 0.01f, 1.6f), C("ffd040"));
            pad.Box(new Vector3(0, 0.008f, 0), new Vector3(1.6f, 0.01f, 1.4f), C("3a3a44"));
            EnvArt.Obj("PickupPad", pad, root, info.glassBay, 0, false);
            Label(root, "PICK-UP", info.glassBay + new Vector3(0, 0.02f, 0.9f), 0, 0.2f, H("ffd040")).transform.localRotation = Quaternion.Euler(90, 180, 0);
            info.keepers.Add(new Keeper { pos = new Vector3(123.9f, 0, -8.9f), yaw = -135, look = 11, store = StoreGlass,
                lines = new[] { "Measure twice, cut once.", "Silicone is drying. Don't poke it.", "Your tank will be on the pad when it's done.", "I've cut myself zero times. Today." } });
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(1.0f, 0.8f, 1.0f), C("b08850")), root, new Vector3(126.5f, 0, -12.6f), 10);
            EnvArt.Obj("Barrel", EnvArt.Barrel(C("2a6ab0")), root, new Vector3(126.6f, 0, -0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.2f), root, new Vector3(X0 + 0.7f, 0, Z1 - 0.7f), 0);
            // a Glass Act van in the yard
            var gv = new MB(); TownArt.Car(gv, C("f4f6f8"), 3);
            gv.Box(new Vector3(0.88f, 0.9f, 0), new Vector3(0.02f, 0.3f, 2.6f), C("2a6ab0"));
            gv.Box(new Vector3(-0.88f, 0.9f, 0), new Vector3(0.02f, 0.3f, 2.6f), C("2a6ab0"));
            Put(gv, new Vector3(124f, 0, 8.3f), 90);
            Solid(new Vector3(124f, 0.75f, 8.3f), new Vector3(4.6f, 1.5f, 1.8f));
        }

        // ------------------------------------------------------------------ lamps, trees, signs, benches, bus stops
        static void StreetFurniture(Transform root, LocInfo info, System.Random rng)
        {
            // street furniture stands at the kerb; pedestrians walk the inner half of the sidewalk
            float zs = StreetZ - StreetHalf - 0.38f, zn = StreetZ + StreetHalf + 0.38f;
            var lamp = HouseArt.StreetLight(false);
            bool Busy(float x) => Mathf.Abs(x - info.van.x) < 2.4f || Mathf.Abs(x) < 1.8f || Mathf.Abs(x - 46f) < 2.2f || Mathf.Abs(x + 56f) < 2.2f || Mathf.Abs(x - 112f) < 2.2f || Mathf.Abs(x + 100f) < 2.2f;
            for (float x = -TownEndX + 4f; x < TownEndX - 2f; x += 14f)
            {
                float xs = Busy(x) ? x + 3.2f : x, xn = Busy(x + 7f) ? x + 10.2f : x + 7f;
                if (xs > info.van.x - 4.5f && xs < info.van.x + 15f) xs = xs < info.van.x + 5f ? info.van.x - 5.5f : info.van.x + 16f; // our driveway: room to swing out
                Put(lamp, new Vector3(xs, 0, zs), 0); Solid(new Vector3(xs, 2f, zs), new Vector3(0.2f, 4f, 0.2f));
                if (xn < TownEndX - 2f) { Put(lamp, new Vector3(xn, 0, zn), 180); Solid(new Vector3(xn, 2f, zn), new Vector3(0.2f, 4f, 0.2f)); }
            }
            var mb = new MB();
            foreach (var x in new[] { -40f, 11.5f, 60f, 100f, -120f }) { TownArt.Hydrant(mb, new Vector3(x, 0, zs)); Solid(new Vector3(x, 0.35f, zs), new Vector3(0.3f, 0.7f, 0.3f)); }
            foreach (var x in new[] { -86f, 38f, 76f }) { TownArt.Hydrant(mb, new Vector3(x, 0, zn)); Solid(new Vector3(x, 0.35f, zn), new Vector3(0.3f, 0.7f, 0.3f)); }
            // bus stops
            TownArt.BusStop(mb, new Vector3(-38f, 0, 22.45f), 180); Solid(new Vector3(-38f, 1.2f, 23.07f), new Vector3(3.4f, 2.4f, 0.2f));
            TownArt.BusStop(mb, new Vector3(64f, 0, 10.55f), 0); Solid(new Vector3(64f, 1.2f, 9.93f), new Vector3(3.4f, 2.4f, 0.2f));
            // bike racks, bollards, signs
            TownArt.BikeRack(mb, new Vector3(18f, 0, 10.4f), 0, rng);
            TownArt.BikeRack(mb, new Vector3(33f, 0, 22.6f), 180, rng);
            foreach (var x in new[] { 43.8f, 48.2f, -53.8f, -58.2f }) TownArt.Bollard(mb, new Vector3(x, 0, x > 0 ? zs : zn));
            TownArt.RoadSign(mb, new Vector3(42f, 0, zs), 90, 3);
            TownArt.RoadSign(mb, new Vector3(-4f, 0, zn), -90, 3);
            TownArt.RoadSign(mb, new Vector3(-130f, 0, zs), 90, 0);
            TownArt.RoadSign(mb, new Vector3(130f, 0, zn), -90, 0);
            TownArt.RoadSign(mb, new Vector3(55.6f, 0, 5.4f), 0, 2);
            TownArt.RoadSign(mb, new Vector3(-24f, 0, zn), -90, 1);
            TownArt.Billboard(mb, new Vector3(-150f, 0, 36f), 160, C("2fb8d8"), C("ff8a3a"));
            TownArt.Billboard(mb, new Vector3(148f, 0, -6f), -20, C("ffd040"), C("e84a4a"));
            Put(mb, new Vector3(0, 0, 0));
            Label(root, "BUY BUBBLES", new Vector3(-150f, 6.3f, 36f) + Quaternion.Euler(0, 160, 0) * new Vector3(1.4f, 0, 0.14f), 160, 0.7f, H("ffffff"));
            Label(root, "GLASS ACT · custom tanks", new Vector3(148f, 6.3f, -6f) + Quaternion.Euler(0, -20, 0) * new Vector3(1.0f, 0, 0.14f), -20, 0.45f, H("2a2c34"));
            // trash cans by the stores
            foreach (var p in new[] { new Vector3(43.5f, 0, zs), new Vector3(-59.5f, 0, zn), new Vector3(106f, 0, zs), new Vector3(-6f, 0, zn), new Vector3(25f, 0, zs) })
            {
                Put(TrashBin(C("3a7a4a")), p);
                Solid(p + Vector3.up * 0.4f, new Vector3(0.6f, 0.8f, 0.6f));
            }
            // street trees on the lawn strips between lots
            foreach (var x in new[] { -16f, -37f, -59f, -78f, -102f, -122f, 14f, 31f, 60f, 78f, 97f, 132f })
            {
                var p = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 2f, 0, 9.5f + (float)rng.NextDouble());
                Put(Tree(rng), p, (float)rng.NextDouble() * 360f); Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
            }
            foreach (var x in new[] { -20f, -42f, -70f, -90f, -108f, -128f, 20f, 38f, 60f, 104f, 126f })
            {
                var p = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 2f, 0, 23.5f + (float)rng.NextDouble());
                Put(rng.NextDouble() < 0.4 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f); Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
            }
            // street-level directions to the stores
            SignBoard(root, "<  SPARKY'S SPARES          REEF & RIPPLE  ·  GLASS ACT  >", new Vector3(-21.5f, 2.4f, 10.7f), 0, new Vector2(7.0f, 0.45f), C("2a5a8a"), C("f4f4f4"), H("ffffff"), 0.22f);
            var sp = new MB(); foreach (var x in new[] { -3.2f, 3.2f }) sp.Cylinder(new Vector3(x, 0, 0), 2.2f, 0.05f, 0.05f, 8, C("a8acb4"));
            Put(sp, new Vector3(-21.5f, 0, 10.68f));
            foreach (var x in new[] { -3.2f, 3.2f }) Solid(new Vector3(-21.5f + x, 1.2f, 10.68f), new Vector3(0.14f, 2.4f, 0.14f));
        }

        // ------------------------------------------------------------------ the world beyond: forest and hills
        static void Forest(Transform root, System.Random rng)
        {
            // dense tree belts behind the lots and past the roundabouts
            for (int i = 0; i < 260; i++)
            {
                float x, z;
                int band = i % 4;
                if (band == 0) { x = -165f + (float)rng.NextDouble() * 330f; z = -18f - (float)rng.NextDouble() * 24f; }
                else if (band == 1) { x = -165f + (float)rng.NextDouble() * 330f; z = 52f + (float)rng.NextDouble() * 20f; }
                else { x = (band == 2 ? -1 : 1) * (164f + (float)rng.NextDouble() * 6f); z = -40f + (float)rng.NextDouble() * 110f; }
                if (Mathf.Abs(z - StreetZ) < 14f && Mathf.Abs(x) > 160f) continue;
                if (InsideRoom(x, z)) continue;
                if (x > 101f && x < 129f && z > -15f && z < 5f) continue;
                if (x > 35f && x < 57f && z > -11f && z < 5f) continue;
                if (x > 66f && x < 100f && z > 33f && z < 52f) continue;
                var p = new Vector3(x, 0, z);
                Put(rng.NextDouble() < 0.3 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f);
            }
            // hills on the horizon hide the edge of the world
            var hills = new MB();
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f, d = 300f + (float)rng.NextDouble() * 40f;
                var p = new Vector3(Mathf.Cos(a) * d * 1.05f, -4f, 15f + Mathf.Sin(a) * d * 0.75f);
                Color32 c = Mats.Shade(C("6aa860"), 0.8f + (float)rng.NextDouble() * 0.25f);
                TownArt.Hill(hills, p, 70f + (float)rng.NextDouble() * 50f, 22f + (float)rng.NextDouble() * 26f, c);
            }
            Mats.MakeObj("Hills", hills.ToMesh("hills"), Mats.Vertex, root, false);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The backyard ponds (12, 13) and what stands round them.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ 12 / 13: backyard ponds
        /// <summary>Garden behind a house with a sunken pond (variant 0 suburban, 1 Japanese koi garden). The van
        /// parks on the road, the crew comes in through the garden gate.</summary>
        static void Backyard(Transform root, LocInfo info, System.Random rng, int variant)
        {
            bool koi = variant == 1;
            if (koi) Lights(H("ffe4c0"), 1.15f, new Vector3(32, 210, 0), H("c0b8d0"), H("6a5a50"), H("6a90d8"), H("ffd8b0"), H("a8a0a8"),
                0.6f);
            else Lights(H("fff4e0"), 1.25f, new Vector3(48, 120, 0), H("b8c4d8"), H("6a5a48"), H("58a8f0"), H("fff0d8"), H("a0a8b0"));
            // the pond (sunken: the water sits a little above the lawn, the stone edge a hand higher)
            var ps = koi ? new Vector3(3.6f, 0.9f, 2.4f) : new Vector3(2.4f, 0.7f, 1.6f);
            float sink = ps.y + 0.03f + 0.075f - 0.25f; // the stone edge stands 25 cm proud of the lawn: easy to step onto
            var pc = koi ? new Vector3(0.2f, 0, 0.3f) : new Vector3(0.6f, 0, 0.7f);
            float ow = ps.x + 0.024f + 0.36f, od = ps.z + 0.024f + 0.36f;
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = ps, frame = 7, stand = 0, standHeight = 0, substrate = koi ? 4 : 5, background = 0,
                    seed = rng.Next() }, pos = new Vector3(pc.x, -sink, pc.z), yaw = 0 });
            // house behind the garden (its rooms: Rooms.cs), lawn with a hole for the pond, road in front
            var st = koi ? new RoomStyle { wallA = H("5a4232"), wallB = H("4a3426"), wallPattern = 0, floorA = H("8a6a4a"),
                floorB = H("6a4a30"), floorType = 0, height = 3.2f, trim = H("2a2a2a") }
                : new RoomStyle { wallA = H("f0e4cc"), wallB = H("e4d4b8"), wallPattern = 0, floorA = H("9a6a4a"),
                    floorB = H("6a4630"), floorType = 0, height = 3.0f, trim = H("ffffff") };
            st.ext = koi ? new ExtStyle { wall = 3, wallC = H("5a4232"), trim = H("2a2a2a"), roofTex = 1, roofC = H("34363c"), pitch = 26f,
                plinth = H("6a6660") }
                : new ExtStyle { wall = 0, wallC = H("f0e4cc"), trim = H("ffffff"), roofC = H("8a5a48"), shutter = H("4a6a8a"),
                    chimney = true };
            PondHouse(root, info, st, koi);
            bool onLot = lotClip.HasValue;
            if (onLot) treeKeepOut.Add(Rect.MinMaxRect(-15f, -4.5f, -9f, 7f));
            Outside(root, new Vector3(0, 0, 3f), new Vector2(40, 28), koi ? H("6aa850") : H("7cc860"), koi ? H("5a9844") : H("62b050"), rng,
                true, false,
                Rect.MinMaxRect(pc.x - ow * 0.5f, pc.z - od * 0.5f, pc.x + ow * 0.5f, pc.z + od * 0.5f));
            if (onLot)
            {
                info.van = new Vector3(YardDriveX, 0, 3.2f);
                info.vanYaw = 0;
                // the driveway beside the garden, under the van and its trailer and out to the sidewalk
                float z0 = info.van.z - 7.5f, z1 = SiteRoadZ(12) - RoadNet.Clear;
                var dr = new MB();
                dr.Box(new Vector3(YardDriveX, 0.004f, (z0 + z1) * 0.5f), new Vector3(3.0f, 0.03f, z1 - z0), C("b8b4ac"));
                for (float z = z0 + 2f; z < z1 - 0.5f; z += 2f)
                    dr.Box(new Vector3(YardDriveX, 0.02f, z), new Vector3(3.0f, 0.004f, 0.025f), C("a9a59d"));
                EnvArt.Obj("Driveway", dr, root, Vector3.zero, 0, false);
            }
            else { info.van = new Vector3(-3.2f, 0, 11.6f); info.vanYaw = 90; }
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.05f, 9.6f), 180);
            info.trashPos = new Vector3(-5.6f, 0, 9.8f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            // garden fence with a gate opening towards the road
            float fx = 7.4f, fz0 = -4.6f, fz1 = 8.4f, gate = 1.3f;
            Color32 wood = koi ? C("c8b070") : C("d8c8a8");
            System.Func<float, MB> fence = len => koi ? BambooFence(len) : PicketFence(len, wood);
            // (beside the house a gate leads to the lawns on either side)
            const float SideGate = 1.3f;
            foreach (float sx in new[] { -fx, fx })
            {
                float fz2 = fz0 + 0.5f, fz3 = fz2 + SideGate;
                EnvArt.Obj("Fence", fence(fz2 - fz0), root, new Vector3(sx, 0, (fz0 + fz2) * 0.5f), 90);
                EnvArt.Obj("Fence", fence(fz1 - fz3), root, new Vector3(sx, 0, (fz3 + fz1) * 0.5f), 90);
                AutoDoor.Gate(root, new Vector3(sx, 0, (fz2 + fz3) * 0.5f), Quaternion.Euler(0, sx < 0 ? 270 : 90, 0), SideGate - 0.18f,
                    new FenceArt.Style(koi ? FenceArt.Kind.Bamboo : FenceArt.Kind.Picket, koi ? 1.45f : 0.95f, wood, wood), koi ? 1 : 2);
            }
            EnvArt.Obj("FenceF1", fence(fx - gate), root, new Vector3(-(fx + gate) * 0.5f, 0, fz1), 0);
            EnvArt.Obj("FenceF2", fence(fx - gate), root, new Vector3((fx + gate) * 0.5f, 0, fz1), 0);
            info.keepClear.Add(new Bounds(new Vector3(0, 1, fz1), new Vector3(gate * 2f, 2, 1.5f)));
            if (onLot) SiteFence(root, siteNow, 0, new Vector2(-fx - 0.05f, fx + 0.05f)); // (this one goes on round the lot)
            // reeds and stones around the pond
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? -1 : 1;
                var at = pc + new Vector3(sx * (ps.x * 0.5f + 0.42f), 0, sz * (ps.z * 0.5f + 0.38f));
                EnvArt.Obj("Reeds" + i, Reeds(rng), root, at, (float)rng.NextDouble() * 360, false);
            }
            if (!koi)
            {
                EnvArt.Obj("BBQ", Barbecue(), root, new Vector3(5.0f, 0, -2.9f), -30);
                EnvArt.Obj("PatioTable", EnvArt.Table(new Vector3(1.0f, 0.72f, 1.0f), C("f4f4f4"), true), root,
                    new Vector3(-4.4f, 0, -2.4f), 0);
                EnvArt.Obj("Parasol", Parasol(C("e85a4a"), C("f8f0e0")), root, new Vector3(-4.4f, 0, -2.4f), 20, false);
                EnvArt.Obj("PatioChair1", EnvArt.Chair(C("f4f4f4")), root, new Vector3(-5.3f, 0, -2.2f), 100);
                EnvArt.Obj("PatioChair2", EnvArt.Chair(C("f4f4f4")), root, new Vector3(-3.5f, 0, -2.6f), -80);
                EnvArt.Obj("Shed", Shed(C("7a9a6a"), C("6a4a30")), root, new Vector3(5.6f, 0, 5.8f), -90);
                for (int i = 0; i < 3; i++)
                    EnvArt.Obj("Gnome" + i, Gnome(rng), root,
                        pc + new Vector3(-ps.x * 0.5f - 0.7f + i * 0.35f, 0, ps.z * 0.5f + 0.75f + (i % 2) * 0.2f), 160 + i * 20, false);
                for (int i = 0; i < 2; i++)
                    EnvArt.Obj("Flowers" + i, FlowerBed(rng, 5.5f), root, new Vector3(i == 0 ? -fx + 0.45f : fx - 0.45f, 0, 3.0f), 90,
                        false);
                foreach (var bx in new[] { -2.9f, 2.9f })
                    EnvArt.Obj("FlowersBack", FlowerBed(rng, 3.8f), root, new Vector3(bx, 0, -4.2f), 0, false);
                info.customerPos = new Vector3(4.2f, 0, -2.2f);
                info.customerYaw = 220;
                info.customerLook = 12;
                info.music = 1;
            }
            else
            {
                for (int i = 0; i < 2; i++)
                    EnvArt.Obj("Lantern" + i, StoneLantern(), root,
                        pc + new Vector3((i == 0 ? -1 : 1) * (ps.x * 0.5f + 0.9f), 0, -ps.z * 0.5f - 0.5f), i * 30);
                TreeObj(root, Maple(rng), new Vector3(-5.2f, 0, -2.8f), 0, "Maple0");
                TreeObj(root, Maple(rng), new Vector3(5.4f, 0, 4.6f), 120, "Maple1");
                EnvArt.Obj("Bamboo0", BambooClump(rng), root, new Vector3(6.4f, 0, -3.4f), 0, false);
                EnvArt.Obj("Bamboo1", BambooClump(rng), root, new Vector3(-6.4f, 0, 6.2f), 0, false);
                EnvArt.Obj("Gravel", RakedGravel(new Vector2(4.2f, 2.6f)), root, new Vector3(-4.2f, 0, 4.2f), 0, false);
                EnvArt.Obj("GravelRock", RakedRock(), root, new Vector3(-4.6f, 0, 4.0f), 0);
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f;
                    var sp = Vector3.Lerp(new Vector3(0, 0, 8.6f), new Vector3(pc.x + ps.x * 0.5f + 0.9f, 0, pc.z + ps.z * 0.5f + 0.9f), t)
                        + new Vector3(Mathf.Sin(t * 5f) * 0.4f, 0, 0);
                    EnvArt.Obj("Step" + i, SteppingStone(rng), root, sp, (float)rng.NextDouble() * 360, false);
                }
                EnvArt.Obj("Bench", EnvArt.Table(new Vector3(1.4f, 0.42f, 0.42f), C("8a8478"), false), root, new Vector3(3.6f, 0, -2.6f),
                    0);
                info.customerPos = new Vector3(-3.6f, 0, -2.4f);
                info.customerYaw = 140;
                info.customerLook = 13;
                info.music = 1;
            }
        }

        /// <summary>Site-local x of the driveway beside a pond garden.</summary>
        const float YardDriveX = -12f;

        static MB PicketFence(float len, Color32 wood)
        {
            var mb = new MB();
            for (float x = -len * 0.5f; x <= len * 0.5f + 0.01f; x += 1.3f)
                mb.Box(new Vector3(Mathf.Min(x, len * 0.5f), 0.55f, 0), new Vector3(0.09f, 1.1f, 0.09f), Mats.Shade(wood, 0.85f));
            mb.Box(new Vector3(0, 0.3f, 0.06f), new Vector3(len, 0.07f, 0.03f), Mats.Shade(wood, 0.92f));
            mb.Box(new Vector3(0, 0.8f, 0.06f), new Vector3(len, 0.07f, 0.03f), Mats.Shade(wood, 0.92f));
            for (float x = -len * 0.5f + 0.08f; x < len * 0.5f - 0.04f; x += 0.16f)
            {
                mb.Box(new Vector3(x, 0.47f, 0.085f), new Vector3(0.1f, 0.94f, 0.02f), wood);
                mb.Push(new Vector3(x, 0.94f, 0.085f), Quaternion.Euler(0, 0, 45));
                mb.Box(Vector3.zero, new Vector3(0.071f, 0.071f, 0.02f), wood);
                mb.Pop();
            }
            return mb;
        }

        static MB BambooFence(float len)
        {
            var mb = new MB();
            Color32 a = C("c8b878"), b = C("b0a060"), tie = C("3a2a1a");
            int n = Mathf.RoundToInt(len / 0.075f);
            for (int i = 0; i <= n; i++)
            {
                float x = -len * 0.5f + len * i / n, h = 1.55f + Mathf.Sin(i * 1.7f) * 0.04f;
                mb.Cylinder(new Vector3(x, 0, 0), h, 0.034f, 0.032f, 6, i % 3 == 0 ? b : a, true);
            }
            for (int k = 0; k < 3; k++) mb.Box(new Vector3(0, 0.35f + k * 0.5f, 0.045f), new Vector3(len, 0.04f, 0.025f), C("8a7440"));
            for (int k = 0; k < 3; k++) for (float x = -len * 0.5f + 0.6f; x < len * 0.5f; x += 1.2f)
                mb.Box(new Vector3(x, 0.35f + k * 0.5f, 0.06f), new Vector3(0.05f, 0.07f, 0.02f), tie);
            return mb;
        }

        static MB Reeds(System.Random rng)
        {
            var mb = new MB();
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = (float)rng.NextDouble() * 0.16f,
                    h = 0.6f + (float)rng.NextDouble() * 0.5f;
                var b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                var lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.08f;
                mb.Tube(new List<Vector3> { b, b + lean * 0.4f + Vector3.up * h * 0.5f, b + lean + Vector3.up * h },
                    new[] { 0.012f, 0.009f, 0.004f }, 4, i % 2 == 0 ? C("5a9a3a") : C("6aaa48"));
                if (i % 3 == 0) mb.Capsule(b + lean * 0.9f + Vector3.up * (h * 0.86f), 0.11f, 0.017f, C("7a4a24"), 6);
            }
            return mb;
        }

        static MB Gnome(System.Random rng)
        {
            var mb = new MB();
            Color32 coat = rng.NextDouble() < 0.5 ? C("3a6ad0") : C("3a9a5a");
            mb.Cylinder(Vector3.zero, 0.04f, 0.09f, 0.09f, 10, C("6a5a4a"));
            mb.Cylinder(new Vector3(0, 0.04f, 0), 0.17f, 0.085f, 0.06f, 10, coat);
            mb.Sphere(new Vector3(0, 0.25f, 0), new Vector3(0.06f, 0.06f, 0.06f), C("f4c8a0"), 6, 8);
            mb.Sphere(new Vector3(0, 0.215f, 0.035f), new Vector3(0.055f, 0.06f, 0.035f), C("f4f4f0"), 6, 8);
            mb.Sphere(new Vector3(0, 0.255f, 0.058f), 0.014f, C("e89080"), 4, 6);
            mb.Cone(new Vector3(0, 0.29f, 0), 0.17f, 0.063f, 10, C("d82a2a"));
            mb.Sphere(new Vector3(-0.07f, 0.12f, 0.03f), 0.022f, C("f4c8a0"), 4, 6);
            mb.Sphere(new Vector3(0.07f, 0.12f, 0.03f), 0.022f, C("f4c8a0"), 4, 6);
            return mb;
        }

        static MB Barbecue()
        {
            var mb = new MB();
            Color32 blk = C("1e1e22"), metal = C("8a8a90");
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                mb.Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.26f, 0, Mathf.Sin(a) * 0.26f),
                    new Vector3(Mathf.Cos(a) * 0.12f, 0.62f, Mathf.Sin(a) * 0.12f) }, new[] { 0.014f, 0.014f }, 5, metal);
            }
            mb.Sphere(new Vector3(0, 0.72f, 0), new Vector3(0.27f, 0.16f, 0.27f), blk, 8, 14);
            mb.Sphere(new Vector3(0, 0.83f, 0), new Vector3(0.25f, 0.13f, 0.25f), Mats.Shade(blk, 1.3f), 8, 14);
            mb.Box(new Vector3(0, 0.98f, 0), new Vector3(0.12f, 0.025f, 0.03f), metal);
            mb.Sphere(new Vector3(0.24f, 0.66f, 0.1f), 0.02f, C("c83a2a"), 4, 6);
            return mb;
        }

        static MB Parasol(Color32 a, Color32 b)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 2.2f, 0.025f, 0.025f, 6, C("e8e8e8"));
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                var pts = new List<Vector3> { new Vector3(Mathf.Cos(a0) * 1.2f, 1.95f, Mathf.Sin(a0) * 1.2f),
                    new Vector3(Mathf.Cos(a1) * 1.2f, 1.95f, Mathf.Sin(a1) * 1.2f) };
                mb.FlatFan(pts, new Vector3(0, 2.25f, 0), k % 2 == 0 ? a : b, k % 2 == 0 ? a : b, Vector3.up);
            }
            return mb;
        }

        static MB Shed(Color32 wall, Color32 roof)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 1.0f, 0), new Vector3(2.0f, 2.0f, 1.6f), wall);
            mb.Push(new Vector3(0, 2.15f, -0.42f), Quaternion.Euler(-28, 0, 0));
            mb.Box(Vector3.zero, new Vector3(2.2f, 0.06f, 1.05f), roof);
            mb.Pop();
            mb.Push(new Vector3(0, 2.15f, 0.42f), Quaternion.Euler(28, 0, 0));
            mb.Box(Vector3.zero, new Vector3(2.2f, 0.06f, 1.05f), roof);
            mb.Pop();
            mb.Box(new Vector3(0, 0.85f, 0.81f), new Vector3(0.8f, 1.7f, 0.03f), Mats.Shade(wall, 0.8f));
            mb.Sphere(new Vector3(0.28f, 0.9f, 0.83f), 0.03f, C("d8c040"), 4, 6);
            return mb;
        }

        static MB FlowerBed(System.Random rng, float len)
        {
            rng = new System.Random(rng.Next());
            var mb = new MB();
            mb.Box(new Vector3(0, 0.04f, 0), new Vector3(len, 0.08f, 0.6f), C("5a3a24"));
            if (NatureArt.FlowerPatch(mb, rng, new Vector3(0, 0.08f, 0), len - 0.15f, 0.45f, 9f)) return mb;
            Color32[] fl = { C("ff5a8a"), C("ffd040"), C("a05aff"), C("ff8a3a"), C("ffffff") };
            for (int i = 0; i < len * 9; i++)
            {
                var p = new Vector3(((float)rng.NextDouble() - 0.5f) * (len - 0.1f), 0.08f, ((float)rng.NextDouble() - 0.5f) * 0.5f);
                float h = 0.12f + (float)rng.NextDouble() * 0.2f;
                mb.Cylinder(p, h, 0.006f, 0.006f, 3, C("4a8a3a"));
                mb.Sphere(p + Vector3.up * h, 0.035f + (float)rng.NextDouble() * 0.02f, fl[rng.Next(fl.Length)], 4, 6);
            }
            return mb;
        }

        static MB StoneLantern()
        {
            var mb = new MB();
            Color32 st = C("9a968c"), dk = C("7a766e");
            mb.Cylinder(Vector3.zero, 0.12f, 0.24f, 0.22f, 8, dk);
            mb.Cylinder(new Vector3(0, 0.12f, 0), 0.55f, 0.09f, 0.08f, 8, st);
            mb.RoundBox(new Vector3(0, 0.72f, 0), new Vector3(0.42f, 0.12f, 0.42f), 0.03f, dk, 2);
            mb.RoundBox(new Vector3(0, 0.9f, 0), new Vector3(0.3f, 0.26f, 0.3f), 0.02f, st, 2);
            mb.Box(new Vector3(0, 0.9f, 0.151f), new Vector3(0.14f, 0.14f, 0.01f), Mats.Glow(C("ffd890")));
            mb.Box(new Vector3(0, 0.9f, -0.151f), new Vector3(0.14f, 0.14f, 0.01f), Mats.Glow(C("ffd890")));
            mb.Cone(new Vector3(0, 1.03f, 0), 0.24f, 0.32f, 8, dk);
            mb.Sphere(new Vector3(0, 1.3f, 0), 0.05f, st, 5, 6);
            return mb;
        }

        static MB Maple(System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(NatureArt.Kind.Fall, r, false, 0.75f);
            if (pk != null) return pk;
            rng = r;
            var mb = new MB();
            mb.Tube(new List<Vector3> { Vector3.zero, new Vector3(0.1f, 0.9f, 0), new Vector3(-0.1f, 1.7f, 0.1f) },
                new[] { 0.12f, 0.09f, 0.06f }, 7, C("5a3a2a"));
            Color32[] leaves = { C("d8402a"), C("e8602a"), C("c02a2a"), C("f08a30") };
            for (int i = 0; i < 7; i++)
            {
                var c = new Vector3(((float)rng.NextDouble() - 0.5f) * 1.6f, 1.7f + (float)rng.NextDouble() * 0.7f,
                    ((float)rng.NextDouble() - 0.5f) * 1.6f);
                mb.Sphere(c, new Vector3(0.7f, 0.42f, 0.7f) * (0.7f + (float)rng.NextDouble() * 0.4f), leaves[rng.Next(leaves.Length)], 6,
                    9);
            }
            return mb;
        }

        static MB BambooClump(System.Random rng)
        {
            var mb = new MB();
            for (int i = 0; i < 11; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = (float)rng.NextDouble() * 0.45f,
                    h = 2.6f + (float)rng.NextDouble() * 1.4f;
                var b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                mb.Cylinder(b, h, 0.04f, 0.03f, 6, i % 2 == 0 ? C("6a9a3a") : C("7aaa48"));
                for (float y = 0.4f; y < h; y += 0.45f) mb.Cylinder(b + Vector3.up * y, 0.025f, 0.046f, 0.046f, 6, C("5a8a30"));
                mb.Sphere(b + Vector3.up * h, new Vector3(0.35f, 0.5f, 0.35f), C("5aa040"), 5, 7);
            }
            return mb;
        }

        static MB RakedGravel(Vector2 size)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.01f, 0), new Vector3(size.x, 0.02f, size.y), C("e8e4da"));
            for (float z = -size.y * 0.5f + 0.1f; z < size.y * 0.5f; z += 0.12f)
                mb.Box(new Vector3(0, 0.022f, z), new Vector3(size.x - 0.05f, 0.006f, 0.025f), C("cfcac0"));
            mb.Box(new Vector3(0, 0.03f, size.y * 0.5f), new Vector3(size.x + 0.1f, 0.06f, 0.08f), C("7a766e"));
            mb.Box(new Vector3(0, 0.03f, -size.y * 0.5f), new Vector3(size.x + 0.1f, 0.06f, 0.08f), C("7a766e"));
            return mb;
        }

        static MB RakedRock()
        {
            var mb = new MB();
            mb.Sphere(new Vector3(0, 0.2f, 0), new Vector3(0.45f, 0.35f, 0.38f), C("6a6a64"), 6, 9);
            mb.Sphere(new Vector3(0.35f, 0.12f, 0.2f), new Vector3(0.22f, 0.18f, 0.2f), C("7a7a72"), 5, 7);
            return mb;
        }

        static MB SteppingStone(System.Random rng)
        {
            var mb = new MB();
            mb.Sphere(new Vector3(0, 0.0f, 0), new Vector3(0.28f + (float)rng.NextDouble() * 0.08f, 0.035f, 0.24f), C("a8a49a"), 4, 9);
            return mb;
        }
    }
}

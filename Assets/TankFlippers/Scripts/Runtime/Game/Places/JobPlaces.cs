using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The day jobs from Grandma Edna to Splashtopia (1 to 11; 3, the dentist, is in Clinic.cs).</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ 1: Grandma Edna
        static void Edna(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffe8c8"), 1.2f, new Vector3(40, 60, 0), H("b0b0c8"), H("6a5040"), H("5aa0e8"), H("ffe0c0"), H("9aa0a0"));
            var st = new RoomStyle { wallA = H("f0d8d8"), wallB = H("e0b8c0"), wallPattern = 1, floorA = H("9a6a4a"), floorB = H("6a4630"),
                floorType = 0 };
            float D = 7;
            st.ext = new ExtStyle { wall = 0, wallC = H("f4dcd4"), trim = H("fffaf4"), roofC = H("6a4a58"), shutter = H("8a4a6a"),
                windowBoxes = true, chimney = true, door = H("6a9a6a"), number = "12", plain = 2 };
            // behind the parlour: her kitchen (a side door to the garden), the bathroom and her bedroom
            var wing = new[] { new WingRoom(RoomKind.Kitchen, -3.4f, -1.0f, -2.4f, true), new WingRoom(RoomKind.Bath, -0.8f, 1.05f, 0.25f),
                new WingRoom(RoomKind.Bedroom, 1.25f, 3.4f, 2.4f) };
            Wing(root, info, -D / 2, 4.2f, 2.5f, st.ext, new WingLook
            {
                units = C("cfdcc0"), worktop = C("8a6a4a"), tile = C("f4e4d4"), kitchenWall = H("f6eedc"), kitchenWall2 = H("e4d8bc"),
                bathWall = H("f6e0e6"), bathWall2 = H("e8c8d2"), tub = C("f4f0f6"), vanity = C("f0e8ec"),
                bedWall = H("f0e2e8"), bedWall2 = H("d8b8c8"), bedPattern = 2, carpetA = H("b89aa8"), carpetB = H("98788a"),
                sheet = C("d88aa8"), bedWood = C("8a5a3a"), wardrobe = C("8a5a3a"),
            }, wing, 1101);
            var open = new List<Vector4> { new Vector4(0, 1.6f, 1.1f, 2.2f) };
            WingDoors(open, -3.5f, 3.5f, wing);
            Room(root, new Vector3(-3.5f, 0, -D / 2), new Vector3(3.5f, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(2, 0, 1.6f, 1.2f) });
            HouseFront(root, info, rng, D, H("7cc860"), H("62b050"), false, 1.6f, 0);
            EnvArt.Obj("Sofa", EnvArt.Sofa(C("c86a8a"), 2.0f), root, new Vector3(0.4f, 0, 1.9f), 180);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.4f, 1.6f), C("8a4a6a"), C("f0c870")), root, new Vector3(0.4f, 0, 0.4f), 0, false);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.7f, 0.45f, 0.7f), C("8a5a34"), true), root, new Vector3(0.4f, 0, 0.5f), 0);
            EnvArt.Obj("Lamp", EnvArt.Lamp(C("f4d0a0")), root, new Vector3(-2.9f, 0, 2.9f), 0);
            EnvArt.Obj("Shelf", EnvArt.Shelf(new Vector3(1.0f, 1.8f, 0.35f), C("7a4a2a"), 4, rng), root, new Vector3(2.8f, 0, -1.0f), -90);
            EnvArt.Obj("Painting", EnvArt.Painting(new Vector2(0.7f, 0.5f), 3), root, new Vector3(-1.5f, 1.7f, 3.42f), 180, false);
            EnvArt.Obj("Painting2", EnvArt.Painting(new Vector2(0.5f, 0.6f), 5), root, new Vector3(-3.42f, 1.6f, -1.6f), 90, false);
            EnvArt.Obj("Chair", EnvArt.Chair(C("c86a8a")), root, new Vector3(-2.4f, 0, 0.8f), 120);
            EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f8e0c0")), root, new Vector3(0, 2.8f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.4f, 0), H("ffe0c0"), 7, 0.8f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(0.9f, 0.5f, 0.4f), frame = 1, stand = 1, standHeight = 0.7f, substrate = 0,
                    background = 1, seed = rng.Next() }, pos = new Vector3(-1.0f, 0, -3.05f), yaw = 0 });
            info.customerPos = new Vector3(1.9f, 0, 1.0f);
            info.customerYaw = 200;
            info.customerLook = 1;
            info.roam.AddRange(new[] { new Vector3(0.4f, 0, 1.12f), new Vector3(-1.8f, 0, 1.7f), new Vector3(2.1f, 0, -0.6f),
                new Vector3(-2.6f, 0, -0.6f) });
            info.music = 1;
        }

        // ------------------------------------------------------------------ 2: Dorm
        static void Dorm(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("e8e0ff"), 0.9f, new Vector3(25, 120, 0), H("9090b8"), H("4a4050"), H("2a3a6a"), H("e08a6a"), H("5a5060"), 0.3f, 0.2f);
            var st = new RoomStyle { wallA = H("c8d8a8"), wallB = H("a8b888"), wallPattern = 0, floorA = H("6a6a8a"), floorB = H("4a4a6a"),
                floorType = 3, height = 2.6f };
            float D = 5;
            st.ext = new ExtStyle { wall = 1, wallC = H("a85a40"), wallC2 = H("d8cfc4"), trim = H("e8e2d6"), roof = 1, door = H("3a5a8a"),
                number = "4B", canopy = false, plain = 2 };
            // a shower room and a kitchenette at the back
            var wing = new[] { new WingRoom(RoomKind.Bath, -2.4f, -0.6f, -1.5f), new WingRoom(RoomKind.Kitchen, -0.4f, 2.4f, 1.7f) };
            Wing(root, info, -D / 2, 2.6f, 2.35f, st.ext, new WingLook
            {
                units = C("e4e4e0"), worktop = C("3a3a40"), tile = C("d4dce4"), kitchenWall = H("e4ead4"), kitchenWall2 = H("c8d0b4"),
                kitchenFloorA = H("c8c4bc"), kitchenFloorB = H("8a8680"),
                bathWall = H("dce8e4"), bathWall2 = H("b8ccc4"), vanity = C("d8d8d4"),
            }, wing, 1102);
            var open = new List<Vector4> { new Vector4(0, 1.3f, 1.0f, 2.1f) };
            WingDoors(open, -2.5f, 2.5f, wing);
            Room(root, new Vector3(-2.5f, 0, -D / 2), new Vector3(2.5f, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(2, 0.5f, 1.2f, 1.0f) });
            HouseFront(root, info, rng, D, H("5aa048"), H("4a8a3a"), false, 1.3f, 1);
            EnvArt.Obj("Bed", EnvArt.Bed(C("5a7ac8"), C("4a3a2a")), root, new Vector3(-1.4f, 0, 0.3f), 90);
            EnvArt.Obj("Desk", EnvArt.Desk(C("9a7a5a"), true), root, new Vector3(1.7f, 0, -0.4f), -90);
            EnvArt.Obj("Chair", EnvArt.Chair(C("e04040")), root, new Vector3(1.1f, 0, -0.4f), 90);
            for (int i = 0; i < 9; i++)
            {
                var can = new MB();
                can.Cylinder(Vector3.zero, 0.12f, 0.033f, 0.033f, 8, rng.NextDouble() < 0.5 ? C("40e060") : C("e04080"));
                EnvArt.Obj("Can", can, root, new Vector3(((float)rng.NextDouble() - 0.5f) * 4f, 0, ((float)rng.NextDouble() - 0.5f) * 3.5f),
                    0, false);
            }
            EnvArt.Obj("Pizza", EnvArt.Crate(new Vector3(0.45f, 0.05f, 0.45f), C("e8c890")), root, new Vector3(0.2f, 0, 1.3f), 17, false);
            EnvArt.Obj("Poster", EnvArt.Painting(new Vector2(0.6f, 0.9f), 11), root, new Vector3(0.8f, 1.6f, -2.42f), 0, false);
            PointLight(root, new Vector3(0.5f, 2.2f, 0), H("d0c0ff"), 6, 0.9f);
            PointLight(root, new Vector3(1.6f, 1.0f, -0.4f), H("40ff80"), 2.5f, 0.6f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(0.6f, 0.4f, 0.35f), frame = 5, stand = 2, standHeight = 0.75f, substrate = 3,
                    background = 5, seed = rng.Next() }, pos = new Vector3(0.6f, 0, -2.1f), yaw = 0 });
            info.customerPos = new Vector3(-0.4f, 0, 1.6f);
            info.customerYaw = 160;
            info.customerLook = 2;
            info.roam.AddRange(new[] { new Vector3(0.5f, 0, 0.4f), new Vector3(-0.3f, 0, -1.3f), new Vector3(-1.4f, 0, 1.7f) });
            info.music = 2;
        }

        // ------------------------------------------------------------------ 4: Pemberton House
        static void Pemberton(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d0"), 1.3f, new Vector3(45, 70, 0), H("b0c0d8"), H("6a5a40"), H("5aa0f0"), H("d8ecff"), H("90a0a8"));
            var st = new RoomStyle { wallA = H("f4e8c8"), wallB = H("e0d0a8"), wallPattern = 2, floorA = H("b88a5a"), floorB = H("8a603a"),
                floorType = 0, height = 2.8f };
            float D = 9;
            st.ext = new ExtStyle { wall = 0, wallC = H("c8dcec"), trim = H("ffffff"), roofC = H("4a5060"), shutter = H("2a4a6a"),
                windowBoxes = true, chimney = true, door = H("c84a3a"), number = "27", plain = 2 };
            // a family home: a big kitchen (side door to the garden), the bathroom and the parents' bedroom at the back
            var wing = new[] { new WingRoom(RoomKind.Kitchen, -4.9f, -0.4f, -3.4f, true), new WingRoom(RoomKind.Bath, -0.2f, 2.0f, 1.4f),
                new WingRoom(RoomKind.Bedroom, 2.2f, 4.9f, 4.2f) };
            Wing(root, info, -D / 2, 4.2f, 2.5f, st.ext, new WingLook
            {
                units = C("f2efe8"), worktop = C("4a4a52"), tile = C("dce8f0"), kitchenWall = H("eef2f4"), kitchenWall2 = H("d4dce4"),
                bedWall = H("dce6f0"), bedWall2 = H("b8c8dc"), bedPattern = 0, carpetA = H("8a9ab0"), carpetB = H("6a7a90"),
                sheet = C("e8e4d8"), bedWood = C("6a4a34"), wardrobe = C("f0ece4"),
            }, wing, 1104);
            var open = new List<Vector4> { new Vector4(0, 2.5f, 1.2f, 2.2f) };
            WingDoors(open, -5f, 5f, wing);
            Room(root, new Vector3(-5, 0, -D / 2), new Vector3(5, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(0, -2, 2.4f, 1.3f), new Vector4(2, 0, 2.0f, 1.3f) });
            HouseFront(root, info, rng, D, H("80d068"), H("68b858"), false, 2.5f, 0);
            EnvArt.Obj("Sofa", EnvArt.Sofa(C("5a8ac8"), 2.6f), root, new Vector3(0, 0, 1.6f), 180);
            EnvArt.Obj("TV", EnvArt.TV(1.4f), root, new Vector3(-0.3f, 0, -4.2f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(3.0f, 2.2f), C("c86a3a"), C("f0e0a0")), root, new Vector3(0, 0, -0.5f), 0, false);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(1.2f, 0.42f, 0.6f), C("8a5a34")), root, new Vector3(0, 0, 0.2f), 0);
            EnvArt.Obj("Shelf", EnvArt.Shelf(new Vector3(1.2f, 2.0f, 0.4f), C("8a5a34"), 4, rng), root, new Vector3(4.6f, 0, 2.5f), -90);
            for (int i = 0; i < 6; i++)
            {
                var toy = new MB();
                toy.RoundBox(Vector3.up * 0.06f, Vector3.one * 0.12f, 0.03f, rng.NextDouble() < 0.5 ? C("ff4040") : C("40a0ff"));
                EnvArt.Obj("Toy", toy, root, new Vector3(((float)rng.NextDouble() - 0.5f) * 7f, 0, ((float)rng.NextDouble() - 0.5f) * 6f),
                    (float)rng.NextDouble() * 90, false);
            }
            EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f8e8c0")), root, new Vector3(0, 2.8f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.4f, 0), H("fff0d0"), 9, 0.8f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.2f, 0.55f, 0.45f), frame = 0, stand = 1, standHeight = 0.72f, substrate = 0,
                    background = 4, seed = rng.Next() }, pos = new Vector3(-4.55f, 0, -1.4f), yaw = 90 });
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(0.7f, 0.45f, 0.4f), frame = 1, stand = 1, standHeight = 0.8f, substrate = 1,
                    background = 1, seed = rng.Next() }, pos = new Vector3(3.0f, 0, -4.1f), yaw = 0 });
            info.customerPos = new Vector3(-2.0f, 0, 1.3f);
            info.customerYaw = 200;
            info.customerLook = 4;
            info.roam.AddRange(new[] { new Vector3(1.9f, 0, 0.5f), new Vector3(3.8f, 0, 2.6f), new Vector3(-3.6f, 0, -1.4f),
                new Vector3(0.6f, 0, 2.6f) });
            info.music = 1;
        }

        // ------------------------------------------------------------------ 5: Sushi Zen
        static void Sushi(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffd8a8"), 0.7f, new Vector3(20, 200, 0), H("8070a0"), H("4a3020"), H("1a1a40"), H("f08a5a"), H("3a3040"), 0.2f, 0.6f);
            var st = new RoomStyle { wallA = H("e8dcc0"), wallB = H("c8b890"), wallPattern = 4, floorA = H("5a3a24"), floorB = H("3a2418"),
                floorType = 0, height = 3.0f, trim = H("2a1a10") };
            float D = 9;
            st.ext = new ExtStyle { wall = 3, wallC = H("5a3e2c"), trim = H("2a1a10"), roofTex = 1, roofC = H("3a3e48"),
                awning = H("c83a2a"), door = H("c83a2a"), plinth = H("5a5650"), pitch = 26f, canopy = false };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 4.4f, 2.7f, st.ext, new WingLook { trim = H("2a1a10"), door = C("c83a2a"), bathWall = H("e8dcc0"),
                bathWall2 = H("d4c49c"), bathFloorA = H("5a4a3c"), bathFloorB = H("3a2e26") }, SushiRooms, 1105);
            var open = new List<Vector4> { new Vector4(0, 0, 1.4f, 2.3f) };
            WingDoors(open, -5f, 5f, SushiRooms);
            Room(root, new Vector3(-5, 0, -D / 2), new Vector3(5, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(0, -3, 2.2f, 1.2f), new Vector4(0, 3, 2.2f, 1.2f) });
            HouseFront(root, info, rng, D, H("5a8a48"), H("4a7a3a"), true, 0, 1);
            FacadeSign(root, "SUSHI ZEN", new Vector3(0, 2.86f, D / 2 + 0.21f), new Vector2(2.6f, 0.55f), C("2a1a10"), C("c83a2a"),
                H("ffd8a0"), 0.4f, true);
            foreach (var lx in new[] { -1.1f, 1.1f })
            {
                var ln = new MB();
                ln.Box(new Vector3(0, 0.42f, -0.2f), new Vector3(0.04f, 0.04f, 0.42f), C("2a1a10"));
                ln.Cylinder(new Vector3(0, 0.3f, 0), 0.12f, 0.01f, 0.01f, 4, C("2a1a10"));
                ln.Sphere(Vector3.zero, new Vector3(0.2f, 0.28f, 0.2f), G("ff5a3a"), 8, 12);
                ln.Cylinder(new Vector3(0, 0.24f, 0), 0.05f, 0.1f, 0.1f, 10, C("2a1a10"));
                ln.Cylinder(new Vector3(0, -0.3f, 0), 0.05f, 0.1f, 0.1f, 10, C("2a1a10"));
                EnvArt.Obj("SushiLantern", ln, root, new Vector3(lx, 1.95f, D / 2 + 0.6f), 0, false);
            }
            DoorPlates(root, SushiRooms, -D / 2, C("c83a2a"), H("ffe8c0"), "KITCHEN", "WC", "TATAMI");
            Piece(root, "RCat", new Vector3(1.35f, 0, 3.95f), 200, 1f, Box(0.5f, 0.9f, 0.44f));
            EnvArt.Obj("Bar", EnvArt.Counter(5.0f, C("3a2418"), C("e8d8b0")), root, new Vector3(0, 0, -1.5f), 0);
            for (int i = 0; i < 6; i++)
            {
                var stool = new MB();
                stool.Cylinder(Vector3.zero, 0.7f, 0.04f, 0.04f, 6, C("2a2a2a"));
                stool.Cylinder(new Vector3(0, 0.7f, 0), 0.06f, 0.2f, 0.2f, 12, C("c83a2a"));
                EnvArt.Obj("Stool", stool, root, new Vector3(-2.2f + i * 0.9f, 0, -0.7f), 0);
            }
            for (int i = 0; i < 3; i++)
            {
                var lan = new MB();
                lan.Sphere(Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), G("ff6a3a"));
                lan.Cylinder(new Vector3(0, 0.28f, 0), 0.6f, 0.01f, 0.01f, 4, C("2a2a2a"));
                EnvArt.Obj("Lantern", lan, root, new Vector3(-3 + i * 3, 2.2f, 1.5f), 0, false);
                PointLight(root, new Vector3(-3 + i * 3, 2.0f, 1.5f), H("ff9a5a"), 5, 1.0f);
            }
            EnvArt.Obj("Table1", EnvArt.Table(new Vector3(1.0f, 0.4f, 0.8f), C("3a2418")), root, new Vector3(-3.2f, 0, 2.4f), 0);
            EnvArt.Obj("Table2", EnvArt.Table(new Vector3(1.0f, 0.4f, 0.8f), C("3a2418")), root, new Vector3(3.2f, 0, 2.4f), 0);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(2.0f, 0.7f, 0.55f), frame = 0, stand = 4, standHeight = 0.6f, substrate = 4,
                    background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(0, 0, -3.9f), yaw = 0 });
            info.customerPos = new Vector3(1.8f, 0, -2.6f);
            info.customerYaw = 160;
            info.customerLook = 5;
            info.roam.AddRange(new[] { new Vector3(1.8f, 0, -2.6f), new Vector3(-1.4f, 0, -2.6f), new Vector3(3.6f, 0, 0.6f),
                new Vector3(0, 0, 2.6f) });
            info.music = 3;
        }

        // ------------------------------------------------------------------ 6: Villa
        static void Villa(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff4e0"), 1.35f, new Vector3(55, 40, 0), H("c0c0d8"), H("7a6a50"), H("5ab0ff"), H("e8f4ff"), H("b0b8c0"));
            var st = new RoomStyle { wallA = H("f8f0e0"), wallB = H("e8d8b8"), wallPattern = 2, floorA = H("f0ece4"), floorB = H("2a2a2a"),
                floorType = 4, height = 4.0f, trim = H("d4aa3a") };
            float D = 12;
            st.ext = new ExtStyle { wall = 2, wallC = H("f4e6cc"), trim = H("fffaf0"), roof = 2, roofTex = 1, roofC = H("c0603a"),
                shutter = H("3a6a5a"), windowBoxes = true, chimney = true, portico = true, door = H("6a3a2a"), plinth = H("b8ac98"),
                pitch = 24f, number = "1", plain = 2, doorLeaf = !nightMode };
            // the private rooms behind the hall: a kitchen with a side door, the master bedroom, a marble bathroom
            var wing = new[] { new WingRoom(RoomKind.Kitchen, -6.8f, -3.0f, -4.5f, true), new WingRoom(RoomKind.Bedroom, -2.8f, 2.8f, 2.0f),
                new WingRoom(RoomKind.Bath, 3.0f, 6.8f, 4.5f) };
            Wing(root, info, -D / 2, 5.0f, 3.0f, st.ext, new WingLook
            {
                units = C("2a3a4a"), worktop = C("ece8e0"), tile = C("f4f0ea"), kitchenWall = H("f4efe4"), kitchenWall2 = H("e0d6c4"),
                kitchenFloorA = H("f0ece4"), kitchenFloorB = H("2a2a2a"),
                bathWall = H("f4f0ea"), bathWall2 = H("e0d8cc"), bathFloorA = H("f4f2ee"), bathFloorB = H("c8bca8"), tub = C("fbfaf6"),
                vanity = C("2a3a4a"),
                bedWall = H("f0e6d2"), bedWall2 = H("dccaa8"), bedPattern = 2, carpetA = H("8a2a4a"), carpetB = H("6a1a34"),
                sheet = C("8a2a4a"), bedWood = C("4a2a1a"), wardrobe = C("5a3a24"), trim = H("d4aa3a"),
            }, wing, 1106);
            var open = new List<Vector4> { new Vector4(0, 0, 2.2f, 3.0f) };
            WingDoors(open, -7f, 7f, wing);
            Room(root, new Vector3(-7, 0, -D / 2), new Vector3(7, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(0, -4, 2.6f, 2.0f), new Vector4(0, 4, 2.6f, 2.0f), new Vector4(2, 0, 3f, 2f),
                    new Vector4(3, 0, 3f, 2f) });
            HouseFront(root, info, rng, D, H("78d060"), H("60b850"), false, 0, 0);
            EnvArt.Obj("Sofa1", EnvArt.Sofa(C("8a2a4a"), 2.6f), root, new Vector3(-3.5f, 0, 2.5f), 180);
            EnvArt.Obj("Sofa2", EnvArt.Sofa(C("8a2a4a"), 2.6f), root, new Vector3(3.5f, 0, 2.5f), 180);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(5f, 3f), C("8a2a4a"), C("d4aa3a")), root, new Vector3(0, 0, 0.5f), 0, false);
            for (int i = 0; i < 2; i++)
            {
                var col = new MB();
                col.Cylinder(Vector3.zero, 4f, 0.25f, 0.22f, 14, C("f8f4ec"));
                col.Box(new Vector3(0, 0.1f, 0), new Vector3(0.6f, 0.2f, 0.6f), C("e8e0d0"));
                EnvArt.Obj("Column", col, root, new Vector3(i == 0 ? -2.6f : 2.6f, 0, -4.2f), 0);
            }
            var statue = new MB();
            statue.Box(new Vector3(0, 0.5f, 0), new Vector3(0.6f, 1f, 0.6f), C("e8e0d0"));
            statue.Sphere(new Vector3(0, 1.4f, 0), new Vector3(0.35f, 0.5f, 0.3f), C("d4aa3a"), 8, 12);
            EnvArt.Obj("Statue", statue, root, new Vector3(-6.0f, 0, -4.8f), 0);
            EnvArt.Obj("Painting", EnvArt.Painting(new Vector2(1.6f, 1.1f), 21), root, new Vector3(0, 3.1f, -5.92f), 0, false);
            EnvArt.Obj("Chandelier", EnvArt.CeilingLamp(C("f4d470")), root, new Vector3(0, 4.0f, 0.5f), 0, false);
            PointLight(root, new Vector3(0, 3.4f, 0.5f), H("fff0c8"), 12, 1.1f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(2.4f, 0.8f, 0.7f), frame = 3, stand = 3, standHeight = 0.65f, substrate = 4,
                    background = 1, seed = rng.Next() }, pos = new Vector3(0, 0, -5.3f), yaw = 0 });
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(0.8f, 0.5f, 0.45f), frame = 3, stand = 3, standHeight = 0.8f, substrate = 1,
                    background = 1, seed = rng.Next() }, pos = new Vector3(6.4f, 0, 0.5f), yaw = -90 });
            info.customerPos = new Vector3(1.2f, 0, 1.4f);
            info.customerYaw = 200;
            info.customerLook = 6;
            info.roam.AddRange(new[] { new Vector3(-2.0f, 0, 1.0f), new Vector3(2.0f, 0, 0.9f), new Vector3(-4.8f, 0, -3.2f),
                new Vector3(5.2f, 0, 0.5f), new Vector3(-3.5f, 0, 3.6f) });
            info.music = 4;
        }

        // ------------------------------------------------------------------ 7: Lab
        static void Lab(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("8060c0"), 0.35f, new Vector3(30, 10, 0), H("403060"), H("201830"), H("0a0a20"), H("302050"), H("100818"), 0.1f, 0.9f);
            var st = new RoomStyle { wallA = H("5a6a6a"), wallB = H("4a5858"), wallPattern = 0, floorA = H("4a4a50"), floorB = H("3a3a40"),
                floorType = 2, height = 3.0f, trim = H("2a2a30") };
            float D = 10;
            st.ext = new ExtStyle { wall = 4, wallC = H("8a9298"), trim = H("3a3e44"), roof = 1, door = H("5a6a5a"), canopy = false,
                plinth = H("5a5e60"), number = "13" };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 4.6f, 2.8f, st.ext, new WingLook { trim = H("2a2a30"), door = C("5a6a5a"), leaves = true }, LabRooms,
                1107);
            var open = new List<Vector4> { new Vector4(0, 4, 1.2f, 2.2f) };
            WingDoors(open, -6f, 6f, LabRooms);
            Room(root, new Vector3(-6, 0, -D / 2), new Vector3(6, 0, D / 2), st, open, null);
            DoorPlates(root, LabRooms, -D / 2, C("ffd23a"), Ink, "SPECIMENS", "THEATRE", "CONTROL");
            HouseFront(root, info, rng, D, H("3a5a3a"), H("2a4a30"), true, 4.0f, 1);
            FacadeSign(root, "KRAKEN LABS", new Vector3(4, 2.72f, D / 2 + 0.21f), new Vector2(2.3f, 0.42f), C("1a1e24"), C("3a3e44"),
                H("60ff90"), 0.3f, true);
            for (int i = 0; i < 5; i++)
                EnvArt.Obj("Pipe" + i,
                    EnvArt.Pipe(new Vector3(-6, 2.6f - i * 0.12f, -4.8f + i * 0.3f), new Vector3(6, 2.6f - i * 0.12f, -4.8f + i * 0.3f),
                        0.06f, C("6a7a6a")), root, Vector3.zero, 0, false);
            EnvArt.Obj("Desk", EnvArt.Desk(C("3a3a40"), true), root, new Vector3(4.6f, 0, 1.0f), -90);
            for (int i = 0; i < 4; i++)
            {
                var jar = new MB();
                jar.Cylinder(Vector3.zero, 0.5f, 0.15f, 0.15f, 12, G("40ff80"));
                jar.Cylinder(new Vector3(0, 0.5f, 0), 0.05f, 0.16f, 0.16f, 12, C("4a4a50"));
                jar.Sphere(new Vector3(0, 0.25f, 0), 0.08f, C("e0e0c0"));
                EnvArt.Obj("Jar", jar, root, new Vector3(-5.2f + i * 0.5f, 0.9f, 3.8f), 0, false);
            }
            EnvArt.Obj("JarShelf", EnvArt.Shelf(new Vector3(2.4f, 0.9f, 0.5f), C("3a3a40"), 1, rng, false), root,
                new Vector3(-4.5f, 0, 4.0f), 180);
            PointLight(root, new Vector3(-4.5f, 1.6f, 3.6f), H("40ff80"), 4, 1.2f);
            PointLight(root, new Vector3(0, 2.6f, 0), H("a080ff"), 10, 0.8f);
            PointLight(root, new Vector3(4, 2.0f, -3), H("ff40a0"), 6, 0.8f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.6f, 0.8f, 0.6f), frame = 5, stand = 4, standHeight = 0.5f, substrate = 5,
                    background = 5, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-2.0f, 0, -4.4f), yaw = 0 });
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.0f, 0.9f, 0.6f), frame = 4, stand = 4, standHeight = 0.5f, substrate = 3,
                    background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(2.4f, 0, -4.4f), yaw = 0 });
            info.customerPos = new Vector3(3.8f, 0, 1.0f);
            info.customerYaw = 250;
            info.customerLook = 7;
            info.roam.AddRange(new[] { new Vector3(3.4f, 0, 0), new Vector3(0, 0, -2.6f), new Vector3(-3f, 0, 0.6f), new Vector3(1.6f, 0,
                2.8f) });
            info.music = 5;
        }

        // ------------------------------------------------------------------ 8: Farm
        static void Farm(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff8e8"), 1.2f, new Vector3(50, 80, 0), H("b0b8c8"), H("6a6050"), H("70b0f0"), H("e0f0ff"), H("a0a8b0"));
            var st = new RoomStyle { wallA = H("c8ccd0"), wallB = H("b0b4b8"), wallPattern = 0, floorA = H("7a7a80"), floorB = H("5a5a60"),
                floorType = 2, height = 5.0f, trim = H("4a6a8a") };
            float D = 16;
            st.ext = new ExtStyle { wall = 3, wallC = H("b03a2a"), trim = H("f4f0e8"), roof = 3, roofC = H("5a5050"), door = H("b03a2a"),
                plinth = H("7a7468") };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 4.6f, 3.0f, st.ext, new WingLook { trim = H("4a6a8a"), door = C("4a6a8a"), leaves = true },
                FarmRooms, 1108);
            var open = new List<Vector4> { new Vector4(0, 0, 4.0f, 3.6f) };
            WingDoors(open, -9f, 9f, FarmRooms);
            Room(root, new Vector3(-9, 0, -D / 2), new Vector3(9, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(2, 0, 6f, 1.4f), new Vector4(3, 0, 6f, 1.4f) });
            HouseFront(root, info, rng, D, H("8ad070"), H("70b860"), false, 0, 2);
            DoorPlates(root, FarmRooms, -D / 2, C("4a6a8a"), Color.white, "HATCHERY", "FEED", "OFFICE");
            for (int i = 0; i < 6; i++)
                EnvArt.Obj("Barrel" + i, EnvArt.Barrel(i % 2 == 0 ? C("2f6fb0") : C("e0a030")), root, new Vector3(-8.2f, 0, -6 + i * 1.0f),
                    0);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("Crate" + i, EnvArt.Crate(new Vector3(0.9f, 0.8f, 0.9f), C("b08850")), root, new Vector3(8.0f, 0, -5 + i * 1.2f),
                    i * 13);
            EnvArt.Obj("Pipe", EnvArt.Pipe(new Vector3(-9, 4.2f, -6), new Vector3(9, 4.2f, -6), 0.12f, C("4a6a8a")), root, Vector3.zero, 0,
                false);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("Lamp" + i, EnvArt.CeilingLamp(C("e0e0e0")), root, new Vector3(-6 + i * 4, 5.0f, 0), 0, false);
            PointLight(root, new Vector3(-4, 4.2f, -2), H("fff8e8"), 12, 1.0f);
            PointLight(root, new Vector3(4, 4.2f, -2), H("fff8e8"), 12, 1.0f);
            for (int i = 0; i < 3; i++)
                info.tankSlots.Add(new TankSlot
                    { spec = new TankSpec { size = new Vector3(2.2f, 0.8f, 0.8f), frame = 4, stand = 2, standHeight = 0.6f, substrate = 5,
                        background = 0, seed = rng.Next() }, pos = new Vector3(-5.2f + i * 5.2f, 0, -5.8f), yaw = 0 });
            info.customerPos = new Vector3(5.0f, 0, 3.0f);
            info.customerYaw = 200;
            info.customerLook = 8;
            info.roam.AddRange(new[] { new Vector3(0, 0, -3.6f), new Vector3(-5f, 0, -3.4f), new Vector3(5f, 0, -3.4f), new Vector3(3f, 0,
                3f) });
            info.music = 1;
        }

        // ------------------------------------------------------------------ 9: Oceanarium
        static void Oceanarium(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("a0c8ff"), 0.6f, new Vector3(40, 30, 0), H("4060a0"), H("203048"), H("2a60b0"), H("9ad0ff"), H("405060"));
            var st = new RoomStyle { wallA = H("1a3a5a"), wallB = H("16304c"), wallPattern = 0, floorA = H("2a3a4a"), floorB = H("1a2a3a"),
                floorType = 1, height = 6.0f, trim = H("40c0ff") };
            float D = 16;
            st.ext = new ExtStyle { wall = 2, wallC = H("e8f0f4"), trim = H("40c0ff"), roof = 1, door = H("1a6a9a"), plinth = H("7a8a94"),
                canopy = false };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 5.0f, 3.2f, st.ext, new WingLook { trim = H("40c0ff"), door = C("1a6a9a"), leaves = true },
                OceanRooms, 1109);
            var open = new List<Vector4> { new Vector4(0, 0, 3.0f, 3.0f) };
            WingDoors(open, -10f, 10f, OceanRooms);
            Room(root, new Vector3(-10, 0, -D / 2), new Vector3(10, 0, D / 2), st, open, null);
            DoorPlates(root, OceanRooms, -D / 2, C("40c0ff"), H("0e2c44"), "PUMPS", "SICK BAY", "DIVERS");
            HouseFront(root, info, rng, D, H("78c868"), H("60b058"), false, 0, 1);
            FacadeSign(root, "OCEANARIUM", new Vector3(0, 4.5f, D / 2 + 0.22f), new Vector2(8.4f, 1.3f), C("1a6a9a"), C("40c0ff"),
                Color.white, 1.0f);
            {
                // big round porthole windows either side of the entrance, fish swimming behind the glass
                var pw = new MB();
                foreach (var px in new[] { -6.2f, 6.2f })
                {
                    pw.Push(new Vector3(px, 2.6f, D / 2 + 0.16f), Quaternion.Euler(90, 0, 0));
                    pw.Cylinder(new Vector3(0, -0.02f, 0), 0.1f, 1.55f, 1.55f, 32, C("40c0ff"));
                    pw.Cylinder(new Vector3(0, -0.01f, 0), 0.1f, 1.35f, 1.35f, 32, C("1e5a88"));
                    pw.Pop();
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k / 12f * Mathf.PI * 2f;
                        pw.Sphere(new Vector3(px + Mathf.Cos(a) * 1.45f, 2.6f + Mathf.Sin(a) * 1.45f, D / 2 + 0.27f), 0.05f, C("d8e8f0"), 4,
                            6);
                    }
                    var r2 = new System.Random((int)(px * 10));
                    for (int f = 0; f < 4; f++)
                    {
                        var fp = new Vector3(px + ((float)r2.NextDouble() - 0.5f) * 1.6f, 2.6f + ((float)r2.NextDouble() - 0.5f) * 1.4f,
                            D / 2 + 0.19f);
                        Color32 fc = f % 2 == 0 ? C("ffb030") : C("ff6a8a");
                        pw.Sphere(fp, new Vector3(0.22f, 0.12f, 0.02f), fc, 5, 8);
                        pw.Cone(fp + new Vector3(0.2f, 0, 0), 0.0f, 0.1f, 4, fc);
                        pw.Push(fp + new Vector3(0.18f, 0, 0), Quaternion.Euler(0, 0, -90));
                        pw.Cone(Vector3.zero, 0.14f, 0.09f, 6, fc);
                        pw.Pop();
                    }
                }
                EnvArt.Obj("Portholes", pw, root, Vector3.zero, 0, false);
            }
            for (int i = 0; i < 4; i++)
            {
                var bench = new MB();
                bench.Box(new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.1f, 0.5f), C("c8a070"));
                bench.Box(new Vector3(-1, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.4f), C("5a5a64"));
                bench.Box(new Vector3(1, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.4f), C("5a5a64"));
                EnvArt.Obj("Bench" + i, bench, root, new Vector3(-5 + (i % 2) * 10, 0, 1.5f + (i / 2) * 2.5f), 0);
            }
            EnvArt.Obj("Railing", EnvArt.Railing(14f, C("40c0ff")), root, new Vector3(0, 0, -3.6f), 0);
            PointLight(root, new Vector3(0, 4.5f, -5), H("60b0ff"), 14, 1.3f);
            PointLight(root, new Vector3(-7, 3f, 3), H("80d0ff"), 9, 0.7f);
            PointLight(root, new Vector3(7, 3f, 3), H("80d0ff"), 9, 0.7f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(5.0f, 1.6f, 1.4f), frame = 2, stand = 4, standHeight = 0.5f, substrate = 4,
                    background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-2.5f, 0, -6.6f), yaw = 0 });
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.4f, 1.2f, 1.0f), frame = 2, stand = 4, standHeight = 0.5f, substrate = 1,
                    background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(5.5f, 0, -6.6f), yaw = 0 });
            info.customerPos = new Vector3(6.0f, 0, 3.5f);
            info.customerYaw = 200;
            info.customerLook = 9;
            info.roam.AddRange(new[] { new Vector3(0, 0, 0), new Vector3(6f, 0, -2.2f), new Vector3(-6f, 0, -2.2f), new Vector3(8.6f, 0,
                -4.6f) });
            info.music = 4;
        }

        // ------------------------------------------------------------------ 10: Lighthouse
        static void Lighthouse(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("8090c0"), 0.4f, new Vector3(25, 300, 0), H("40486a"), H("1a1a2a"), H("0a1020"), H("3a4a70"), H("101420"), 0.6f, 1f);
            var st = new RoomStyle { wallA = H("8a7a6a"), wallB = H("6a5a4a"), wallPattern = 0, floorA = H("5a4030"), floorB = H("3a2818"),
                floorType = 0, height = 3.2f, trim = H("2a1a10") };
            float D = 8;
            st.ext = new ExtStyle { wall = 1, wallC = H("8a8a86"), wallC2 = H("b8b5ac"), trim = H("e8e4da"), roofC = H("3a4048"),
                chimney = true, door = H("2a4a5a"), number = "1887" };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 4.4f, 3.2f, st.ext, new WingLook { trim = H("2a1a10"), door = C("2a4a5a") }, LightRooms, 1110);
            var open = new List<Vector4> { new Vector4(0, 0, 1.2f, 2.2f) };
            WingDoors(open, -4f, 4f, LightRooms);
            Room(root, new Vector3(-4, 0, -D / 2), new Vector3(4, 0, D / 2), st, open,
                new List<Vector4> { new Vector4(2, 0, 1f, 1f) });
            roomRects.Add(Rect.MinMaxRect(5.4f, -4.4f, 9.8f, 0.8f));
            HouseFront(root, info, rng, D, H("4a6050"), H("3a5040"), true, 0, 3);
            EnvArt.Obj("LighthouseTower", HouseArt.LighthouseTower(11f, true), root, new Vector3(7.6f, 0, -1.8f), 200f);
            {
                var beam = new MB();
                beam.Cone(Vector3.zero, 9f, 1.4f, 16, new Color32(255, 240, 190, 40), false);
                var bg = Mats.MakeObj("LighthouseBeam", beam.ToMesh("lhbeam"), Mats.Particle(null, true), root, false);
                bg.transform.localPosition = new Vector3(7.6f, 11.8f, -1.8f);
                bg.transform.localRotation = Quaternion.Euler(0, 0, 90);
                bg.AddComponent<Spin>().speed = 25f;
            }
            EnvArt.Obj("Chair", EnvArt.Chair(C("4a3020")), root, new Vector3(2.5f, 0, 1.5f), 220);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.8f, 0.7f, 0.8f), C("4a3020"), true), root, new Vector3(2.0f, 0, 0.6f), 0);
            for (int i = 0; i < 5; i++)
            {
                var candle = new MB();
                candle.Cylinder(Vector3.zero, 0.15f, 0.025f, 0.025f, 8, C("f0e8d0"));
                candle.Sphere(new Vector3(0, 0.18f, 0), new Vector3(0.015f, 0.03f, 0.015f), G("ffc040"));
                EnvArt.Obj("Candle", candle, root, new Vector3(1.8f + i * 0.08f, 0.71f, 0.5f + (i % 2) * 0.15f), 0, false);
            }
            PointLight(root, new Vector3(2, 1.2f, 0.6f), H("ffb040"), 5, 1.4f);
            PointLight(root, new Vector3(-2, 2.5f, -2), H("6080ff"), 6, 0.5f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.4f, 0.7f, 0.5f), frame = 3, stand = 3, standHeight = 0.65f, substrate = 5,
                    background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-1.5f, 0, -3.55f), yaw = 0 });
            info.customerPos = new Vector3(2.5f, 0, 1.5f);
            info.customerYaw = 220;
            info.customerLook = 10;
            info.roam.AddRange(new[] { new Vector3(0.2f, 0, -2.2f), new Vector3(-2.6f, 0, 0.6f), new Vector3(0.4f, 0, 2.4f) });
            info.music = 5;
        }

        // ------------------------------------------------------------------ 11: Splashtopia
        static void Splashtopia(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d8"), 1.3f, new Vector3(55, 50, 0), H("c0d0f0"), H("7a6a60"), H("40a8ff"), H("ffe8f8"), H("a0b0c0"), 0.7f);
            var st = new RoomStyle { wallA = H("ffd8f0"), wallB = H("ffb8e0"), wallPattern = 3, floorA = H("40c8e0"), floorB = H("ffd040"),
                floorType = 4, height = 8.0f, trim = H("ff60a0") };
            float D = 20;
            st.ext = new ExtStyle { doorLeaf = false, wall = 2, wallC = H("ffd0e8"), trim = H("ff60a0"), roof = 1, door = H("40c8e0"),
                plinth = H("40c8e0"), canopy = false, parapet = 0.9f };
            st.ext.plain = 2;
            Wing(root, info, -D / 2, 5.0f, 3.2f, st.ext, new WingLook { trim = H("ff60a0"), door = C("40c8e0"), leaves = true },
                SplashRooms, 1111);
            var open = new List<Vector4> { new Vector4(0, 0, 4f, 4f) };
            WingDoors(open, -12f, 12f, SplashRooms);
            Room(root, new Vector3(-12, 0, -D / 2), new Vector3(12, 0, D / 2), st, open, null);
            DoorPlates(root, SplashRooms, -D / 2, C("ff60a0"), Color.white, "LOCKERS", "SHOWERS", "SNACKS", "FIRST AID");
            HouseFront(root, info, rng, D, H("80e070"), H("68c858"), false, 0, 1);
            FacadeSign(root, "SPLASHTOPIA", new Vector3(0, 5.9f, D / 2 + 0.22f), new Vector2(12.5f, 2.0f), C("ff60a0"), C("ffd040"),
                H("fff8c0"), 1.5f);
            {
                // wave mural along the base of the facade
                var wv = new MB();
                for (int i = 0; i < 48; i++)
                {
                    float x = -12.2f + i * 0.51f;
                    wv.Sphere(new Vector3(x, 0.95f + Mathf.Sin(i * 0.9f) * 0.12f, D / 2 + 0.16f), new Vector3(0.32f, 0.3f, 0.02f),
                        i % 2 == 0 ? C("40c8e0") : C("6ad8f0"), 5, 8);
                }
                wv.Box(new Vector3(0, 0.6f, D / 2 + 0.165f), new Vector3(24.3f, 0.6f, 0.02f), C("40c8e0"));
                EnvArt.Obj("Waves", wv, root, Vector3.zero, 0, false);
            }
            for (int i = 0; i < 8; i++)
            {
                var b = new MB();
                b.Sphere(Vector3.zero, new Vector3(0.4f, 0.5f, 0.4f), i % 3 == 0 ? C("ff4080") : i % 3 == 1 ? C("40c0ff") : C("ffd040"));
                b.Cylinder(new Vector3(0, -2f, 0), 1.6f, 0.005f, 0.005f, 3, C("ffffff"));
                EnvArt.Obj("Balloon", b, root, new Vector3(-10 + i * 2.8f, 5.5f + (i % 2), 6f), 0, false);
            }
            EnvArt.Obj("Railing", EnvArt.Railing(20f, C("ff60a0")), root, new Vector3(0, 0, -3.2f), 0);
            PointLight(root, new Vector3(0, 6f, -6), H("ffffff"), 18, 1.3f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(9.0f, 3.0f, 3.0f), frame = 5, stand = 4, standHeight = 0.6f, substrate = 4,
                    background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(0, 0, -7.2f), yaw = 0 });
            info.customerPos = new Vector3(7.0f, 0, 2.0f);
            info.customerYaw = 200;
            info.customerLook = 11;
            info.roam.AddRange(new[] { new Vector3(0, 0, -1.8f), new Vector3(6f, 0, 0), new Vector3(-6f, 0, 0), new Vector3(11f, 0, -5f) });
            info.music = 4;
        }
    }
}

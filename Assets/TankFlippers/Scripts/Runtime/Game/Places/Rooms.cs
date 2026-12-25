using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What stands in the back rooms of the job houses that aren't homes (restaurant, lab, farm, aquarium, lighthouse, water park,
    /// stores), the ground floor of the two garden houses, and small rooms inside big halls. The walls, doors and lamps of a wing:
    /// Houses.cs. The models: Tools/blender/p_rooms.py.</summary>
    public static partial class Locations
    {
        /// <summary>A model that stands about; `box` = what of it is solid (centre, size), none = you walk through.</summary>
        static GameObject Piece(Transform root, string model, Vector3 pos, float yaw, float s = 1f, Bounds? box = null)
        {
            // (straight from the file: the big ones have too many faces to be taken apart and put together for every place)
            var go = Mats.MakeObj(model, BlendArt.Mesh(model), Mats.Vertex, root);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * s;
            if (box.HasValue)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = box.Value.center;
                bc.size = box.Value.size;
            }
            return go;
        }

        /// <summary>One room of a wing while it is being furnished: back wall at z0, the wall with the door at z1.</summary>
        class Fit
        {
            public Transform root;
            public float x0, x1, z0, z1, h, door;
            public WingLook look;
            /// <summary>A window in the back wall: x, width, height.</summary>
            public Action<float, float, float> win;
            /// <summary>A place where the people of the house like to stand: x, z.</summary>
            public Action<float, float> spot;
            public float Cx => (x0 + x1) * 0.5f;

            /// <summary>Against the back wall; `half` = half the model's depth.</summary>
            public GameObject Back(string model, float x, float half, Bounds? box = null) =>
                Piece(root, model, new Vector3(x, 0, z0 + half), 0, 1f, box);

            public GameObject Left(string model, float z, float half, Bounds? box = null) =>
                Piece(root, model, new Vector3(x0 + half, 0, z), 90, 1f, box);

            public GameObject Right(string model, float z, float half, Bounds? box = null) =>
                Piece(root, model, new Vector3(x1 - half, 0, z), -90, 1f, box);

            public GameObject Put(string name, MB mb, float x, float z, float yaw = 0, bool solid = true, float y = 0) =>
                EnvArt.Obj(name, mb, root, new Vector3(x, y, z), yaw, solid);

            /// <summary>A sign that fits its text. Wall: 0 back, 1 left, 2 right; `at` = x or z along it.</summary>
            public void Sign(int wall, float at, float y, string text, Color32 bg, Color ink, float letters = 0.1f)
            {
                int n = 0, lines = 1, c = 0;
                foreach (var ch in text)
                {
                    if (ch == '\n') { lines++; c = 0; }
                    else n = Mathf.Max(n, ++c);
                }
                var p = wall == 0 ? new Vector3(at, y, z0 + 0.005f) : new Vector3(wall == 1 ? x0 + 0.005f : x1 - 0.005f, y, at);
                Plate(root, text, p, wall == 0 ? 0 : wall == 1 ? 90 : -90, new Vector2(n * letters * 0.66f + 0.2f, lines * letters * 1.3f
                    + 0.12f), bg, ink, letters);
            }

            public RoomStyle Style(string wallA, string wallB, int pattern, string floorA, string floorB, int floor, string trim) =>
                new RoomStyle { wallA = H(wallA), wallB = H(wallB), wallPattern = pattern, floorA = H(floorA), floorB = H(floorB),
                    floorType = floor, height = h, trim = H(trim), wainscot = 0 };
        }

        static readonly Color Ink = H("2a2a30");

        static RoomStyle Furnish(RoomKind kind, Fit f)
        {
            switch (kind)
            {
                case RoomKind.SushiKitchen: return SushiKitchen(f);
                case RoomKind.Tatami: return TatamiRoom(f);
                case RoomKind.Specimens: return SpecimenRoom(f);
                case RoomKind.Theatre: return TheatreRoom(f);
                case RoomKind.Console: return ConsoleRoom(f);
                case RoomKind.Hatchery: return HatcheryRoom(f);
                case RoomKind.FeedStore: return FeedRoom(f);
                case RoomKind.Office: return OfficeRoom(f);
                case RoomKind.Pumps: return PumpRoom(f);
                case RoomKind.SickBay: return SickBay(f);
                case RoomKind.Divers: return DiversRoom(f);
                case RoomKind.Galley: return GalleyRoom(f);
                case RoomKind.Stairs: return StairsRoom(f);
                case RoomKind.Cabin: return CabinRoom(f);
                case RoomKind.Lockers: return LockerRoom(f);
                case RoomKind.Showers: return ShowerRoom(f);
                case RoomKind.Snacks: return SnackRoom(f);
                case RoomKind.FirstAid: return FirstAidRoom(f);
                default: return StockRoom(f);
            }
        }

        // ================================================================== 5: Sushi Zen
        static readonly WingRoom[] SushiRooms =
        {
            new WingRoom(RoomKind.SushiKitchen, -4.9f, 0.1f, -3.0f, true), new WingRoom(RoomKind.Toilet, 0.3f, 2.3f, 1.7f),
            new WingRoom(RoomKind.Tatami, 2.5f, 4.9f, 3.8f),
        };

        static RoomStyle SushiKitchen(Fit f)
        {
            f.Back("RRange", f.x0 + 1.05f, 0.39f, Box(1.74f, 0.92f, 0.76f));
            f.Put("KitchenSink", EnvArt.Counter(1.9f, C("c8d2da"), C("9aa6b2"), true), f.x0 + 3.05f, f.z0 + 0.32f);
            f.win(f.x0 + 3.05f, 0.9f, 0.9f);
            f.Put("KitchenFridge", EnvArt.Fridge(), f.x1 - 0.45f, f.z0 + 0.4f);
            Piece(f.root, "RTuna", new Vector3(f.x0 + 2.6f, 0, f.z0 + 2.2f), 0, 1f, Box(1.9f, 0.92f, 0.72f));
            f.Right("RRice", f.z0 + 2.5f, 0.32f, Box(1.2f, 0.62f, 0.56f));
            f.Sign(2, f.z0 + 2.5f, 1.65f, "TODAY: FISH\nTOMORROW: FISH", C("c83a2a"), H("ffe8c0"));
            PointLight(f.root, new Vector3(f.x0 + 1.05f, 1.4f, f.z0 + 0.9f), H("ff9a4a"), 3f, 0.8f);
            f.spot(f.x0 + 2.6f, f.z0 + 1.3f);
            f.spot(f.x0 + 2.6f, f.z0 + 3.3f);
            return f.Style("e2e8ea", "c8d4d8", 6, "8a98a2", "d4dce0", 4, "8a98a2");
        }

        static RoomStyle TatamiRoom(Fit f)
        {
            Piece(f.root, "RTatami", new Vector3(f.Cx, 0, f.z0 + 1.6f), 90, 1f, Box(1.4f, 0.36f, 0.84f));
            f.Back("RShoji", f.Cx, 0.03f);
            f.Sign(1, f.z1 - 1.1f, 1.6f, "SHOES OFF.\nSOCKS OPTIONAL.", C("3a2418"), H("ffd8a0"), 0.085f);
            var lan = new MB();
            lan.Sphere(Vector3.zero, new Vector3(0.2f, 0.27f, 0.2f), G("ff6a3a"));
            lan.Cylinder(new Vector3(0, 0.26f, 0), 0.6f, 0.01f, 0.01f, 4, C("2a2a2a"));
            f.Put("Lantern", lan, f.x1 - 0.45f, f.z1 - 0.5f, 0, false, 2.0f);
            f.spot(f.Cx, f.z1 - 0.8f);
            return f.Style("ecdfc0", "d8c698", 4, "c6b870", "a89a58", 3, "4a2c1c");
        }

        // ================================================================== 7: Dr. Kraken's basement lab
        static readonly WingRoom[] LabRooms =
        {
            new WingRoom(RoomKind.Specimens, -5.9f, -1.9f, -3.9f), new WingRoom(RoomKind.Theatre, -1.7f, 1.7f, 0.35f),
            new WingRoom(RoomKind.Console, 1.9f, 5.9f, 4.6f),
        };

        static RoomStyle SpecimenRoom(Fit f)
        {
            var b = Box(0.9f, 2.4f, 0.9f);
            f.Back("RPod", f.x0 + 0.65f, 0.6f, b);
            f.Back("RPodB", f.x0 + 2.0f, 0.6f, b);
            f.Back("RPod", f.x0 + 3.35f, 0.6f, b);
            f.Left("RPodB", f.z0 + 2.4f, 0.6f, b);
            f.Sign(2, f.z0 + 2.4f, 1.6f, "DO NOT FEED.\nDO NOT TAP.\nDO NOT MARRY.", C("ffd23a"), Ink);
            PointLight(f.root, new Vector3(f.x0 + 1.3f, 1.5f, f.z0 + 1.6f), H("50ff98"), 4.5f, 1.1f);
            PointLight(f.root, new Vector3(f.x0 + 2.8f, 1.5f, f.z0 + 1.6f), H("ffa050"), 4f, 0.8f);
            f.spot(f.Cx + 0.4f, f.z0 + 1.9f);
            f.spot(f.Cx, f.z1 - 1.0f);
            return f.Style("52666a", "42545a", 0, "3e4048", "33353c", 2, "26282e");
        }

        /// <summary>Glowing jars on a shelf along the back wall.</summary>
        static MB JarShelf(float w, string glow)
        {
            var mb = new MB();
            for (int i = 0; i < 3; i++)
            {
                float y = 0.9f + i * 0.5f;
                mb.Box(new Vector3(0, y, 0), new Vector3(w, 0.035f, 0.3f), C("3a3e46"));
                for (int k = 0; k < 4; k++)
                {
                    if ((i + k) % 4 == 3) continue;
                    var p = new Vector3((k - 1.5f) * w * 0.23f, y + 0.018f, 0);
                    mb.Cylinder(p, 0.28f, 0.085f, 0.085f, 12, G(k == 1 ? "ffa050" : glow));
                    mb.Cylinder(p + Vector3.up * 0.28f, 0.035f, 0.09f, 0.09f, 12, C("4a4a50"));
                }
            }
            return mb;
        }

        static RoomStyle TheatreRoom(Fit f)
        {
            Piece(f.root, "ROpTable", new Vector3(f.Cx, 0, f.z0 + 2.2f), 0, 1f, Box(1.9f, 0.9f, 0.7f));
            f.Back("RCoil", f.x1 - 0.65f, 0.65f, Box(0.8f, 1.75f, 0.8f));
            f.Put("JarShelf", JarShelf(1.5f, "50ff98"), f.x0 + 0.85f, f.z0 + 0.17f, 0, false);
            f.Left("DCart", f.z0 + 2.3f, 0.3f, Box(0.5f, 0.82f, 0.45f));
            f.Sign(2, f.z0 + 2.7f, 1.7f, "STERILE AREA\n(MOSTLY)", C("e8eef0"), H("c83a3a"), 0.12f);
            PointLight(f.root, new Vector3(f.Cx, 1.8f, f.z0 + 2.4f), H("fff4d0"), 3.5f, 1.0f);
            PointLight(f.root, new Vector3(f.x1 - 0.65f, 1.7f, f.z0 + 1.2f), H("b090ff"), 3f, 1.0f);
            f.spot(f.Cx, f.z0 + 1.2f);
            f.spot(f.Cx - 0.2f, f.z1 - 1.0f);
            return f.Style("5e7472", "4c605e", 6, "8a9896", "5c6a6a", 4, "2a2a30");
        }

        static RoomStyle ConsoleRoom(Fit f)
        {
            f.Back("RConsole", f.x0 + 1.1f, 0.38f, Box(1.9f, 1.85f, 0.74f));
            f.Put("KrakenBed", EnvArt.Bed(C("5a3a8a"), C("3a3a40")), f.x1 - 0.92f, f.z0 + 1.13f);
            f.Left("RCoffee", f.z0 + 2.7f, 0.31f, Box(1.24f, 0.9f, 0.58f));
            WovenRug(f.root, "persian", 1.7f, new Vector3(f.x0 + 1.9f, 0, f.z0 + 1.9f));
            f.Sign(2, f.z1 - 1.3f, 1.6f, "GENIUS ASLEEP.\nKNOCK TWICE,\nTHEN RUN.", C("ffd23a"), Ink, 0.095f);
            f.spot(f.x0 + 1.1f, f.z0 + 1.35f);
            f.spot(f.x0 + 2.1f, f.z1 - 1.0f);
            return f.Style("6a5a8a", "584a76", 0, "4a4458", "3c3848", 3, "2a2a30");
        }

        // ================================================================== 8: BigFin Fish Farm
        static readonly WingRoom[] FarmRooms =
        {
            new WingRoom(RoomKind.Hatchery, -8.9f, -2.0f, -2.7f), new WingRoom(RoomKind.FeedStore, -1.8f, 3.5f, 2.6f, true),
            new WingRoom(RoomKind.Office, 3.7f, 8.9f, 7.3f),
        };

        static RoomStyle HatcheryRoom(Fit f)
        {
            var b = Box(2.4f, 1.75f, 0.62f);
            f.Back("RJars", f.x0 + 1.75f, 0.36f, b);
            f.Back("RJars", f.x0 + 4.3f, 0.36f, b);
            f.Left("RJars", f.z0 + 2.75f, 0.36f, b);
            f.win(f.x0 + 6.2f, 0.9f, 1.0f);
            Piece(f.root, "RFryTub", new Vector3(f.x0 + 3.1f, 0, f.z0 + 2.75f), 0, 1f, Box(1.4f, 0.68f, 1.4f));
            f.Put("Barrel", EnvArt.Barrel(C("2f6fb0")), f.x1 - 0.45f, f.z0 + 0.5f);
            f.Sign(2, f.z0 + 2.4f, 1.65f, "SHH.\nEGGS.", C("ffd23a"), Ink, 0.2f);
            f.spot(f.x0 + 1.9f, f.z0 + 1.35f);
            f.spot(f.x0 + 4.9f, f.z0 + 1.9f);
            return f.Style("cfe0dc", "b6ccc8", 6, "8a9aa0", "74848c", 2, "3a7ab0");
        }

        static RoomStyle FeedRoom(Fit f)
        {
            var rack = Box(2.0f, 2.05f, 0.54f);
            f.Back("RStock", f.x0 + 1.05f, 0.29f, rack);
            f.Back("RStock", f.x0 + 3.1f, 0.29f, rack);
            f.Left("RSacks", f.z0 + 2.7f, 0.52f, Box(1.3f, 0.66f, 0.95f));
            Piece(f.root, "RSacks", new Vector3(f.x0 + 2.55f, 0, f.z0 + 2.75f), 12, 1f, Box(1.3f, 0.66f, 0.95f));
            f.Right("RBoots", f.z0 + 1.2f, 0.005f);
            f.Sign(1, f.z0 + 2.7f, 1.7f, "FISH FOOD.\nNOT A SNACK.\n(WE CHECKED.)", C("3a7ab0"), Color.white);
            f.spot(f.x0 + 4.4f, f.z0 + 1.9f);
            f.spot(f.x0 + 2.0f, f.z0 + 1.35f);
            return f.Style("cdb48a", "b89c70", 0, "8a7c68", "766a58", 2, "6e4a2c");
        }

        static RoomStyle OfficeRoom(Fit f)
        {
            f.Put("OfficeDesk", EnvArt.Desk(C("8a6a4a"), true), f.x0 + 1.4f, f.z0 + 0.45f);
            f.Put("OfficeChair", EnvArt.Chair(C("b03a2a")), f.x0 + 1.4f, f.z0 + 1.2f, 180);
            Piece(f.root, "RTrophy", new Vector3(f.x0 + 1.4f, 1.85f, f.z0 + 0.005f), 0);
            f.win(f.x0 + 3.3f, 1.2f, 1.1f);
            f.Put("OfficeShelf", EnvArt.Shelf(new Vector3(1.2f, 1.9f, 0.32f), C("8a6a4a"), 4, new System.Random(8)), f.x1 - 0.18f,
                f.z0 + 0.85f, -90);
            f.Put("OfficeSofa", EnvArt.Sofa(C("b03a2a"), 1.5f), f.x1 - 0.5f, f.z0 + 2.6f, -90);
            f.Left("RCoffee", f.z0 + 2.9f, 0.31f, Box(1.24f, 0.9f, 0.58f));
            WovenRug(f.root, "stripe", 2.0f, new Vector3(f.Cx, 0, f.z0 + 2.2f));
            f.Sign(1, f.z0 + 2.9f, 1.75f, "EMPLOYEE OF THE MONTH:\nTHE PUMP", C("b03a2a"), H("fff0d8"), 0.09f);
            f.Put("OfficeTable", EnvArt.Table(new Vector3(0.5f, 0.42f, 0.9f), C("8a6a4a")), f.x1 - 1.45f, f.z0 + 2.6f);
            Piece(f.root, "DMagazines", new Vector3(f.x1 - 1.45f, 0.435f, f.z0 + 2.55f), 80);
            Piece(f.root, "DCooler", new Vector3(f.x0 + 0.3f, 0, f.z1 - 0.55f), 90, 1f, Box(0.4f, 1.3f, 0.4f));
            f.Put("OfficePlant", EnvArt.PottedPlant(new System.Random(5), 1.1f), f.x1 - 0.42f, f.z1 - 0.45f);
            f.spot(f.x0 + 2.4f, f.z0 + 1.7f);
            f.spot(f.Cx, f.z1 - 1.0f);
            return f.Style("e8d8b4", "d6c294", 0, "9a6a4a", "7a5236", 0, "6e4a2c");
        }

        // ================================================================== 9: Oceanarium
        static readonly WingRoom[] OceanRooms =
        {
            new WingRoom(RoomKind.Pumps, -9.9f, -4.4f, -8.4f), new WingRoom(RoomKind.SickBay, -4.2f, 3.7f, 2.5f),
            new WingRoom(RoomKind.Divers, 3.9f, 9.9f, 8.4f),
        };

        static RoomStyle PumpRoom(Fit f)
        {
            var b = Box(2.6f, 1.75f, 0.84f);
            f.Back("RPumps", f.x0 + 1.4f, 0.45f, b);
            f.Back("RPumps", f.x0 + 4.05f, 0.45f, b);
            f.Right("RStock", f.z0 + 2.7f, 0.29f, Box(2.0f, 2.05f, 0.54f));
            for (int i = 0; i < 2; i++) f.Put("Barrel", EnvArt.Barrel(i == 0 ? C("2f6fb0") : C("e8743a")), f.x0 + 0.45f,
                f.z0 + 1.9f + i * 0.8f);
            for (int i = 0; i < 3; i++)
                f.Put("Pipe", EnvArt.Pipe(new Vector3(f.x0, f.h - 0.25f - i * 0.16f, f.z0 + 0.3f + i * 0.35f), new Vector3(f.x1, f.h - 0.25f
                    - i * 0.16f, f.z0 + 0.3f + i * 0.35f), 0.07f, C(i == 1 ? "e8743a" : "d8e0e6")), 0, 0, 0, false);
            f.Sign(1, f.z1 - 0.95f, 1.65f, "DO NOT TURN\nTHE RED WHEEL.\nANY OF THEM.", C("ffd23a"), Ink, 0.09f);
            Packing(f.root, f.Cx + 0.35f, f.z0 + 2.75f, 0);
            f.spot(f.x0 + 1.9f, f.z0 + 1.6f);
            f.spot(f.Cx, f.z1 - 1.0f);
            return f.Style("38566e", "2e485e", 0, "5a6670", "4c5660", 2, "40c0ff");
        }

        static RoomStyle SickBay(Fit f)
        {
            Piece(f.root, "RSickTub", new Vector3(f.x0 + 1.35f, 0, f.z0 + 1.6f), 20, 1f, Box(1.66f, 0.76f, 1.66f));
            Piece(f.root, "RFryTub", new Vector3(f.x0 + 3.6f, 0, f.z0 + 1.35f), 40, 1f, Box(1.4f, 0.68f, 1.4f));
            f.Back("RFeed", f.x1 - 1.55f, 0.4f, Box(1.9f, 0.92f, 0.72f));
            f.Put("SickDesk", EnvArt.Desk(C("d8e0e6"), true), f.x0 + 0.42f, f.z1 - 1.1f, 90);
            f.Put("SickShelf", EnvArt.Shelf(new Vector3(1.4f, 1.9f, 0.32f), C("d8e0e6"), 4, new System.Random(9)), f.x1 - 0.18f,
                f.z0 + 2.6f,
                -90);
            f.Sign(0, f.x0 + 2.4f, 1.75f, "SICK BAY\nPLEASE WHISPER.\nTHEY HAVE NO EARS, BUT STILL.", C("e8f4f8"), H("1a5a8a"), 0.12f);
            f.Sign(0, f.x1 - 1.55f, 1.75f, "BREAKFAST, LUNCH\nAND DOLPHIN", C("40c0ff"), H("0e2c44"), 0.1f);
            LabIsland(f.root, f.x0 + 5.0f, f.z0 + 3.1f, 180);
            f.spot(f.x0 + 2.6f, f.z0 + 2.9f);
            f.spot(f.x1 - 1.6f, f.z0 + 1.5f);
            return f.Style("b8dce8", "a0ccdc", 3, "c8d8e0", "8ab0c4", 4, "2a9ac0");
        }

        static RoomStyle DiversRoom(Fit f)
        {
            f.Back("RSuits", f.x0 + 1.2f, 0.3f, Box(2.0f, 1.85f, 0.5f));
            f.Back("RLockers", f.x0 + 3.35f, 0.25f, Box(1.8f, 1.92f, 0.46f));
            f.Back("RCoffee", f.x1 - 0.75f, 0.31f, Box(1.24f, 0.9f, 0.58f));
            f.Put("DiversBench", HouseArt.Bench(C("c8a070")), f.x0 + 2.4f, f.z0 + 2.4f);
            f.Sign(1, f.z0 + 2.4f, 1.7f, "COUNT YOUR FINGERS.\nTHEN THE SHARKS.", C("e8743a"), H("fff0d8"), 0.1f);
            Piece(f.root, "RRings", new Vector3(f.x1 - 0.55f, 0, f.z1 - 1.5f), -90, 1f, Box(1.4f, 1.0f, 0.8f));
            f.Sign(0, f.x1 - 0.75f, 1.85f, "COFFEE IS NOT\nA WETSUIT WARMER", C("40c0ff"), H("0e2c44"), 0.085f);
            Bottles(f.root, f.x0 + 0.25f, f.z0 + 3.5f, 90);
            f.spot(f.x0 + 3.2f, f.z0 + 1.4f);
            f.spot(f.x1 - 1.0f, f.z0 + 1.6f);
            return f.Style("3a6e8c", "305e7a", 3, "8a9aa6", "6c7c88", 1, "40c0ff");
        }

        // ================================================================== 10: the haunted lighthouse
        static readonly WingRoom[] LightRooms =
        {
            new WingRoom(RoomKind.Galley, -3.9f, -1.1f, -3.0f, true), new WingRoom(RoomKind.Stairs, -0.9f, 1.3f, 0.2f),
            new WingRoom(RoomKind.Cabin, 1.5f, 3.9f, 3.0f),
        };

        static RoomStyle Old(Fit f, string a, string b) => f.Style(a, b, 0, "5a4030", "46301f", 0, "2a1a10");

        static RoomStyle GalleyRoom(Fit f)
        {
            f.Back("RStove", f.x0 + 0.5f, 0.42f, Box(0.76f, 0.9f, 0.62f));
            f.Put("GalleySink", EnvArt.Counter(1.6f, C("5a6a72"), C("6a5040"), true), f.x1 - 0.85f, f.z0 + 0.32f);
            f.win(f.x1 - 0.85f, 0.7f, 0.8f);
            f.Put("GalleyTable", EnvArt.Table(new Vector3(0.75f, 0.7f, 0.75f), C("5a3a24"), true), f.x1 - 0.7f, f.z1 - 1.75f);
            f.Put("GalleyChair", EnvArt.Chair(C("4a3020")), f.x1 - 0.7f, f.z1 - 1.1f, 175);
            f.Sign(2, f.z0 + 1.3f, 1.7f, "ONE CUP OF TEA\nSINCE 1887", C("2a4a5a"), H("e8dcb8"), 0.09f);
            PointLight(f.root, new Vector3(f.x0 + 0.6f, 0.8f, f.z0 + 1.1f), H("ff8a3a"), 3.5f, 1.2f);
            f.spot(f.x0 + 1.1f, f.z0 + 1.35f);
            f.spot(f.x0 + 0.8f, f.z1 - 1.5f);
            return Old(f, "8a7a62", "74664f");
        }

        static RoomStyle StairsRoom(Fit f)
        {
            Piece(f.root, "RSpiral", new Vector3(f.Cx, 0, f.z0 + 1.02f), 150, 1f, Box(1.35f, 2.6f, 1.35f));
            f.Left("RSeaChest", f.z1 - 1.3f, 0.3f, Box(1.0f, 0.5f, 0.56f));
            f.Sign(2, f.z0 + 2.7f, 1.65f, "TO THE LAMP:\n214 STEPS.\nTAKE A SANDWICH.", C("e8dcb8"), H("3a2418"), 0.085f);
            PointLight(f.root, new Vector3(f.Cx, 2.7f, f.z0 + 1.1f), H("ffe8a8"), 3.5f, 1.3f);
            f.spot(f.Cx + 0.35f, f.z0 + 2.4f);
            return Old(f, "8c8c86", "787872");
        }

        static RoomStyle CabinRoom(Fit f)
        {
            f.Put("KeeperBed", EnvArt.Bed(C("3a5a6a"), C("5a3a24")), f.x0 + 0.86f, f.z0 + 1.13f);
            f.win(f.x1 - 0.4f, 0.5f, 0.8f);
            Piece(f.root, "RHelm", new Vector3(f.x1 - 0.005f, 1.6f, f.z0 + 1.5f), -90);
            f.Sign(1, f.z0 + 2.9f, 1.55f, "BACK IN\n5 MINUTES.\n- K., 1887", C("e8dcb8"), H("3a2418"), 0.1f);
            PointLight(f.root, new Vector3(f.x1 - 0.5f, 1.6f, f.z1 - 1.0f), H("ffb040"), 3.5f, 0.8f);
            f.spot(f.x1 - 0.7f, f.z0 + 2.9f);
            return Old(f, "5e6e72", "4e5c60");
        }

        // ================================================================== 11: Splashtopia
        static readonly WingRoom[] SplashRooms =
        {
            new WingRoom(RoomKind.Lockers, -11.9f, -6.7f, -9.6f), new WingRoom(RoomKind.Showers, -6.5f, 0.0f, -5.6f),
            new WingRoom(RoomKind.Snacks, 0.2f, 6.4f, 5.6f), new WingRoom(RoomKind.FirstAid, 6.6f, 11.9f, 9.6f),
        };

        static RoomStyle LockerRoom(Fit f)
        {
            var b = Box(1.8f, 1.92f, 0.46f);
            f.Back("RLockers", f.x0 + 0.95f, 0.25f, b);
            f.Back("RLockers", f.x0 + 2.85f, 0.25f, b);
            Piece(f.root, "RRings", new Vector3(f.x1 - 0.8f, 0, f.z0 + 0.75f), -20, 1f, Box(1.4f, 1.0f, 0.8f));
            f.Put("LockerBench", HouseArt.Bench(C("ff60a0")), f.x0 + 1.9f, f.z0 + 2.0f);
            f.Put("LockerPlant", EnvArt.PottedPlant(new System.Random(5), 1.1f), f.x0 + 0.5f, f.z1 - 0.7f);
            f.Sign(1, f.z0 + 2.3f, 1.7f, "NOT LIABLE FOR LOST SOCKS,\nWATCHES OR DAVE.", C("40c8e0"), Color.white, 0.09f);
            f.Sign(2, f.z0 + 2.6f, 1.7f, "NO RUNNING.\nWADDLING IS FINE.", C("ff60a0"), Color.white, 0.11f);
            f.spot(f.x0 + 2.6f, f.z0 + 1.3f);
            f.spot(f.Cx + 0.6f, f.z1 - 1.3f);
            return f.Style("ffe0f0", "ffc4e2", 3, "40c8e0", "f4fcff", 4, "ff60a0");
        }

        static RoomStyle ShowerRoom(Fit f)
        {
            f.Back("RShowers", f.x0 + 1.65f, 0.005f);
            for (int i = 0; i < 2; i++)
                f.Put("ShowerBasin", EnvArt.Vanity(0.8f, C("ffd040")), f.x0 + 3.85f + i * 0.95f, f.z0 + 0.26f);
            // two cubicles along the right wall
            var wall = new MB();
            float cz = f.z0 + 1.35f;
            for (int i = 0; i < 3; i++)
                wall.Box(new Vector3(0, 1.1f, i * 1.0f), new Vector3(1.4f, 1.8f, 0.04f), i % 2 == 0 ? C("ff60a0") : C("ffd040"));
            for (int i = 0; i < 2; i++)
            {
                f.Put("CubicleToilet", EnvArt.Toilet(), f.x1 - 0.36f, cz + 0.5f + i, -90);
                wall.Push(new Vector3(-0.7f, 1.1f, i * 1.0f + 0.12f), Quaternion.Euler(0, i == 0 ? -72f : -20f, 0));
                wall.Box(new Vector3(0, 0, 0.38f), new Vector3(0.035f, 1.75f, 0.76f), C("40c8e0"));
                wall.Pop();
            }
            var go = f.Put("Cubicles", wall, f.x1 - 0.7f, cz, 0, false);
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            f.Sign(1, f.z0 + 2.2f, 1.7f, "PLEASE RINSE\nTHE DUCK", C("ffd040"), Ink, 0.13f);
            f.Put("ShowerBench", HouseArt.Bench(C("ffd040")), f.x0 + 3.1f, f.z0 + 2.75f, 180);
            f.Left("HLinen", f.z0 + 3.45f, 0.21f, Box(1.0f, 1.75f, 0.4f));
            f.spot(f.x0 + 4.2f, f.z0 + 1.3f);
            f.spot(f.x0 + 1.6f, f.z0 + 2.3f);
            return f.Style("c4f0f8", "a4e4f0", 6, "f4fcff", "58c8dc", 4, "ffd040");
        }

        static RoomStyle SnackRoom(Fit f)
        {
            f.Put("SnackCounter", EnvArt.Counter(3.0f, C("ff60a0"), C("fff4e0")), f.x0 + 1.6f, f.z0 + 0.32f);
            Piece(f.root, "RPopcorn", new Vector3(f.x0 + 0.65f, 0.95f, f.z0 + 0.32f), 0);
            Piece(f.root, "RSlush", new Vector3(f.x0 + 1.55f, 0.95f, f.z0 + 0.3f), 0);
            f.win(f.x0 + 2.5f, 0.8f, 0.8f);
            f.Put("SnackFridge", EnvArt.Fridge(), f.x0 + 3.6f, f.z0 + 0.4f);
            f.Back("RStock", f.x1 - 1.05f, 0.29f, Box(2.0f, 2.05f, 0.54f));
            f.Put("SnackTable", EnvArt.Table(new Vector3(0.9f, 0.74f, 0.9f), C("40c8e0"), true), f.x0 + 1.4f, f.z0 + 2.9f);
            f.Put("SnackChair", EnvArt.Chair(C("ffd040")), f.x0 + 0.65f, f.z0 + 2.9f, 90);
            f.Put("SnackChair", EnvArt.Chair(C("ff60a0")), f.x0 + 2.15f, f.z0 + 2.9f, -95);
            f.Sign(1, f.z0 + 2.4f, 1.75f, "NACHOS COUNT AS\nA VEGETABLE HERE", C("ff60a0"), Color.white, 0.11f);
            f.spot(f.x0 + 1.6f, f.z0 + 1.3f);
            f.spot(f.x1 - 1.4f, f.z0 + 1.6f);
            return f.Style("fff0b8", "ffe28a", 0, "ff8ab8", "fff4f8", 4, "40c8e0");
        }

        static RoomStyle FirstAidRoom(Fit f)
        {
            f.Back("RCot", f.x0 + 1.15f, 0.44f, Box(1.9f, 0.7f, 0.7f));
            f.Put("AidDesk", EnvArt.Desk(C("ffffff"), true), f.x1 - 1.0f, f.z0 + 0.45f);
            f.Put("AidChair", EnvArt.Chair(C("ff60a0")), f.x1 - 1.0f, f.z0 + 1.2f, 180);
            f.win(f.x0 + 3.0f, 0.9f, 0.9f);
            Piece(f.root, "RRings", new Vector3(f.x1 - 0.5f, 0, f.z1 - 1.6f), -90, 1f, Box(1.4f, 1.0f, 0.8f));
            f.Put("AidPlant", EnvArt.PottedPlant(new System.Random(3), 1.0f), f.x0 + 0.45f, f.z1 - 0.9f);
            f.Put("AidSofa", EnvArt.Sofa(C("ff9ac0"), 1.6f), f.x0 + 0.5f, f.z0 + 2.75f, 90);
            f.Sign(1, f.z0 + 2.75f, 1.75f, "BRAIN FREEZE: 2 MINUTES.\nDIGNITY: NO KNOWN CURE.", C("e8505c"), Color.white, 0.095f);
            f.spot(f.x0 + 2.2f, f.z0 + 1.6f);
            f.spot(f.x1 - 1.9f, f.z0 + 1.6f);
            return f.Style("f4fafc", "dcecf2", 6, "e8505c", "ffffff", 4, "e8505c");
        }

        // ================================================================== a store's stock room
        static RoomStyle StockRoom(Fit f)
        {
            var b = Box(2.0f, 2.05f, 0.54f);
            for (float x = f.x0 + 1.05f; x < f.x1 - 0.9f; x += 2.15f) f.Back("RStock", x, 0.29f, b);
            f.Left("RCoffee", f.z1 - 0.7f, 0.31f, Box(1.24f, 0.9f, 0.58f));
            f.Sign(2, f.z1 - 0.7f, 1.6f, "EVERY BOX SAYS\n'MISC'", C("ffd23a"), Ink, 0.09f);
            HangPicture(f.root, "eotm", 0.46f, Frame.Wood, new Vector3(f.x0 + 0.004f, 1.72f, f.z1 - 0.7f), Quaternion.Euler(0, 90, 0));
            return f.Style("d8dcd8", "c4cac4", 0, "8a8f92", "787d80", 2, "5a6a70");
        }

        /// <summary>A sign over every door to a wing, on the main room's back wall.</summary>
        static void DoorPlates(Transform root, WingRoom[] rooms, float backZ, Color32 bg, Color ink, params string[] names)
        {
            for (int i = 0; i < rooms.Length; i++)
                Plate(root, names[i], new Vector3(rooms[i].door, DoorH + 0.3f, backZ + 0.015f), 0,
                    new Vector2(names[i].Length * 0.095f + 0.24f,
                    0.24f), bg, ink, 0.14f);
        }

        // ================================================================== small rooms inside a hall
        /// <summary>A room built into a corner of a hall: `r` = its floor (root-local),
        /// `walls` = which sides need a wall (1 +z, 2 -z, 4 -x,
        /// 8 +x; the others are the hall's own), its door in side `side` at `at` along it.</summary>
        static void Cubby(Transform root, Rect r, float h, int walls, int side, float at, string wall, string trim, string sign,
            int side2 = 0, float atB = 0)
        {
            const float T = 0.14f;
            var mb = new MB();
            Color32 w = C(wall), t = C(trim);
            void Side(int bit)
            {
                if ((walls & bit) == 0) return;
                bool alongX = bit <= 2;
                float a = alongX ? r.xMin : r.yMin, b = alongX ? r.xMax : r.yMax;
                // (closes the corner where two of the room's own walls meet)
                if (alongX && (walls & 4) != 0) a -= T * 0.5f;
                if (alongX && (walls & 8) != 0) b += T * 0.5f;
                float at2 = bit == 1 ? r.yMax : bit == 2 ? r.yMin : bit == 4 ? r.xMin : r.xMax;
                void Bit(float from, float to, float y0, float y1, float thick, Color32 c)
                {
                    if (to - from < 0.01f) return;
                    float m = (from + to) * 0.5f, l = to - from;
                    var p = alongX ? new Vector3(m, (y0 + y1) * 0.5f, at2) : new Vector3(at2, (y0 + y1) * 0.5f, m);
                    mb.Box(p, alongX ? new Vector3(l, y1 - y0, thick) : new Vector3(thick, y1 - y0, l), c);
                }
                void Run(float from, float to)
                {
                    Bit(from, to, 0, h, T, w);
                    Bit(from, to, 0, 0.14f, T + 0.04f, t);
                }
                if (bit == side || bit == side2)
                {
                    float o = bit == side ? at : atB;
                    Run(a, o - DoorW * 0.5f);
                    Run(o + DoorW * 0.5f, b);
                    Bit(o - DoorW * 0.5f, o + DoorW * 0.5f, DoorH, h, T, w);
                }
                else Run(a, b);
                Bit(a, b, h - 0.12f, h + 0.04f, T + 0.06f, t);
            }
            // the hall's own walls get a coat of the room's paint and a skirting board (hang things 8 mm in front of them, not 4)
            void Coat(int bit)
            {
                if ((walls & bit) != 0) return;
                bool alongX = bit <= 2;
                float at2 = bit == 1 ? r.yMax : bit == 2 ? r.yMin : bit == 4 ? r.xMin : r.xMax, into = bit == 1 || bit == 8 ? -1f : 1f;
                float l = alongX ? r.width : r.height;
                Vector3 P(float y, float d) => alongX ? new Vector3(r.center.x, y, at2 + into * d) : new Vector3(at2 + into * d, y,
                    r.center.y);
                mb.Box(P(h * 0.5f, 0.0025f), alongX ? new Vector3(l, h, 0.005f) : new Vector3(0.005f, h, l), w);
                mb.Box(P(0.07f, 0.01f), alongX ? new Vector3(l, 0.14f, 0.02f) : new Vector3(0.02f, 0.14f, l), t);
            }
            foreach (var bit in new[] { 1, 2, 4, 8 })
            {
                Side(bit);
                Coat(bit);
            }
            mb.Box(new Vector3(r.center.x, h + 0.03f, r.center.y), new Vector3(r.width, 0.05f, r.height), C("e8e4da"));
            mb.Box(new Vector3(r.center.x, h + 0.085f, r.center.y), new Vector3(r.width, 0.05f, r.height), Mats.Shade(t, 0.8f));
            var tiles = new MB();
            tiles.Box(new Vector3(r.center.x, 0.002f, r.center.y), new Vector3(r.width, 0.01f, r.height), new Color32(255, 255, 255, 255));
            var fs = new RoomStyle { floorA = Color.Lerp(H(wall), Color.white, 0.35f), floorB = Color.Lerp(H(wall), H(trim), 0.55f),
                floorType = 4 };
            Mats.MakeObj("CubbyFloor", tiles.ToMesh("cubbyfloor"), EnvArt.FloorMat(fs), root, false);
            var go = EnvArt.Obj("Cubby", mb, root, Vector3.zero, 0, false);
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            void Door(int s, float o)
            {
                float yaw = s == 1 ? 0 : s == 2 ? 180 : s == 4 ? -90 : 90;
                var q = Quaternion.Euler(0, yaw, 0);
                var d = s <= 2 ? new Vector3(o, 0, s == 1 ? r.yMax : r.yMin) : new Vector3(s == 4 ? r.xMin : r.xMax, 0, o);
                AutoDoor.Hang(root, d, q, DoorW, DoorH, AutoDoor.Kind.Panel, t, w);
                Plate(root, sign, d + q * new Vector3(0, DoorH + 0.24f, T * 0.5f + 0.005f), yaw,
                    new Vector2(sign.Length * 0.095f + 0.2f, 0.24f), t, Color.white, 0.14f);
            }
            Door(side, at);
            if (side2 != 0) Door(side2, atB);
            EnvArt.Obj("CubbyLamp", EnvArt.CeilingLamp(C("f8ecd8")), root, new Vector3(r.center.x, h, r.center.y), 0, false);
            PointLight(root, new Vector3(r.center.x, h - 0.5f, r.center.y), H("ffe8c8"), Mathf.Max(r.width, r.height) + 1f, 0.8f);
        }

        /// <summary>The keepers' two rooms in the back corners of the zoo's Rainforest House:
        /// the animals' kitchen and the nursery.</summary>
        static void ZooBackRooms(Transform root, float W, float D)
        {
            float z0 = -D * 0.5f, z1 = z0 + 3.5f;
            var kitchen = Rect.MinMaxRect(8.6f, z0, W, z1);
            Cubby(root, kitchen, 2.7f, 1 | 4, 1, 9.6f, "d8cca4", "3a6a4a", "ANIMAL KITCHEN");
            Piece(root, "RFeed", new Vector3(12.0f, 0, z0 + 0.4f), 0, 1f, Box(1.9f, 0.92f, 0.72f));
            Piece(root, "RStock", new Vector3(9.75f, 0, z0 + 0.29f), 0, 1f, Box(2.0f, 2.05f, 0.54f));
            Piece(root, "RCoffee", new Vector3(W - 0.31f, 0, z0 + 2.3f), -90, 1f, Box(1.24f, 0.9f, 0.58f));
            Plate(root, "THE MELONS ARE\nFOR THE TAPIRS", new Vector3(12.0f, 1.75f, z0 + 0.012f), 0, new Vector2(1.5f, 0.4f), C("3a6a4a"),
                H("f0e4b0"), 0.11f);
            var nursery = Rect.MinMaxRect(-W, z0, -8.6f, z1);
            Cubby(root, nursery, 2.7f, 1 | 8, 1, -9.6f, "d8cca4", "3a6a4a", "NURSERY");
            Piece(root, "RJars", new Vector3(-12.4f, 0, z0 + 0.36f), 0, 1f, Box(2.4f, 1.75f, 0.62f));
            Piece(root, "RFryTub", new Vector3(-13.0f, 0, z0 + 2.4f), 30, 1f, Box(1.4f, 0.68f, 1.4f));
            Piece(root, "RBoots", new Vector3(-9.75f, 0, z0 + 0.005f), 0);
            Plate(root, "THEY ALL LOOK\nLIKE THEIR DAD", new Vector3(-W + 0.012f, 1.75f, z0 + 2.3f), 90, new Vector2(1.4f, 0.4f),
                C("3a6a4a"),
                H("f0e4b0"), 0.11f);
        }

        // ================================================================== 12, 13: the houses behind the ponds
        /// <summary>The house at the end of the garden, open to visitors:
        /// the kitchen, the living room with the terrace door, the bedroom and,
        /// behind it, the bathroom. Koi: a tea room with a shoji wall instead of sofa and telly.</summary>
        static void PondHouse(Transform root, LocInfo info, RoomStyle main, bool koi)
        {
            const float Z0 = -10.6f, Z1 = -4.6f, ZB = -8.0f, XA = -2.8f, XB = 2.8f, W2 = 0.1f, ZD = -6.4f;
            float h = main.height;
            var trim = main.trim;
            RoomStyle S(string a, string b, int pat, string fa, string fb, int floor) => new RoomStyle { wallA = H(a), wallB = H(b),
                wallPattern = pat, floorA = H(fa), floorB = H(fb), floorType = floor, height = h, trim = trim, wainscot = 0 };
            // doors: (wall, offset from the wall's middle seen from inside, width, height); wall 0 +z, 1 -z, 2 -x, 3 +x
            float mid = (Z0 + Z1) * 0.5f, midB = (ZB + W2 + Z1) * 0.5f, cxL = (XA + XB) * 0.5f, cxR = (XB + W2 + 7f) * 0.5f;
            var kitchen = S(koi ? "e4d8bc" : "f4e8c8", koi ? "d0c09c" : "e4d2a4", 6, "e8e4dc", koi ? "8a8478" : "c08a5a", 4);
            var living = koi ? S("efe4c8", "dccba0", 4, "c6b870", "a89a58", 3) : S("cfe0d8", "b8d0c4", 1, "9a6a4a", "6a4630", 0);
            var bed = S(koi ? "d8d0c0" : "d8dcf0", koi ? "c4baa4" : "c4cae4", koi ? 4 : 1, koi ? "8a6a4a" : "7a8ab0", koi ? "6a4a30"
                : "66769c", koi ? 0 : 3);
            var bath = S("e4f0f4", "c8dce4", 6, "f0f4f6", "8aa4b4", 4);
            Room(root, new Vector3(-7, 0, Z0), new Vector3(XA - W2, 0, Z1), kitchen,
                new List<Vector4> { new Vector4(3, mid - ZD, DoorW, DoorH) },
                new List<Vector4> { new Vector4(0, -4.6f - (XA - W2 - 7f) * 0.5f, 1.6f, 1.2f) });
            Room(root, new Vector3(XA + W2, 0, Z0), new Vector3(XB - W2, 0, Z1), living,
                new List<Vector4> { new Vector4(0, 0, DoorW, DoorH), new Vector4(2, ZD - mid, DoorW, DoorH), new Vector4(3, mid - ZD, DoorW,
                    DoorH) }, new List<Vector4> { new Vector4(0, -1.8f, 1.1f, 1.2f), new Vector4(0, 1.8f, 1.1f, 1.2f) });
            Room(root, new Vector3(XB + W2, 0, ZB + W2), new Vector3(7, 0, Z1), bed,
                new List<Vector4> { new Vector4(2, ZD - midB, DoorW, DoorH), new Vector4(1, cxR - 3.6f, DoorW, DoorH) },
                new List<Vector4> { new Vector4(0, 4.6f - cxR, 1.6f, 1.2f) });
            Room(root, new Vector3(XB + W2, 0, Z0), new Vector3(7, 0, ZB - W2), bath,
                new List<Vector4> { new Vector4(0, 3.6f - cxR, DoorW, DoorH) }, null);
            // thresholds across the gaps between the rooms, one skin round the house
            var thr = new MB();
            Color32 tc = Mats.Shade((Color32)trim, 0.8f);
            foreach (var x in new[] { XA, XB }) thr.Box(new Vector3(x, -0.05f, ZD), new Vector3(W2 * 2f, 0.1f, DoorW), tc);
            thr.Box(new Vector3(3.6f, -0.05f, ZB), new Vector3(DoorW, 0.1f, W2 * 2f), tc);
            var tg = Mats.MakeObj("Thresholds", thr.ToMesh("thresholds"), Mats.Vertex, root);
            tg.AddComponent<MeshCollider>().sharedMesh = tg.GetComponent<MeshFilter>().sharedMesh;
            HouseArt.Exterior(root, new Vector3(-7, 0, Z0), new Vector3(7, 0, Z1), h, main.ext, new List<Vector4> { new Vector4(0, 0, DoorW,
                DoorH) }, new List<Vector4> { new Vector4(0, -4.6f, 1.6f, 1.2f), new Vector4(0, -1.8f, 1.1f, 1.2f), new Vector4(0, 1.8f,
                1.1f, 1.2f), new Vector4(0, 4.6f, 1.6f, 1.2f) });
            void Say(RoomKind k, float x0, float x1, float z0, float z1, Vector3 door)
            {
                info.wing.Add(new WingSpace { kind = k, min = new Vector3(x0, 0, z0), max = new Vector3(x1, h, z1), door = door,
                    outDoor = k == RoomKind.Living ? new Vector3(0, 0, Z1) : new Vector3(float.NaN, 0, 0) });
                var c = new Vector3((x0 + x1) * 0.5f, h, (z0 + z1) * 0.5f);
                EnvArt.Obj("PondLamp", EnvArt.CeilingLamp(C(koi ? "f0e0b8" : "f8ecd8")), root, c, 0, false);
                PointLight(root, c + Vector3.down * 0.5f, H("ffe8c8"), Mathf.Max(x1 - x0, z1 - z0) + 1.5f, 0.75f);
            }
            Say(RoomKind.Kitchen, -7, XA - W2, Z0, Z1, new Vector3(XA, 0, ZD));
            Say(RoomKind.Living, XA + W2, XB - W2, Z0, Z1, new Vector3(0, 0, Z1));
            Say(RoomKind.Bedroom, XB + W2, 7, ZB + W2, Z1, new Vector3(XB, 0, ZD));
            Say(RoomKind.Bath, XB + W2, 7, Z0, ZB - W2, new Vector3(3.6f, 0, ZB));
            info.keepClear.Add(new Bounds(new Vector3(0, 1, Z1 + 0.7f), new Vector3(DoorW + 0.4f, 2, 1.6f)));
            PondKitchen(root, koi, Z0);
            if (koi) TeaRoom(root, Z0);
            else LivingRoom(root, Z0, cxL);
            PondBed(root, koi, ZB + W2, Z0);
        }

        static void PondKitchen(Transform root, bool koi, float z0)
        {
            EnvArt.Obj("PondFridge", EnvArt.Fridge(), root, new Vector3(-6.55f, 0, z0 + 0.4f), 0);
            EnvArt.Obj("PondRun", EnvArt.Kitchen(3.1f, koi ? C("6a4a32") : C("f2efe8"), koi ? C("3a3430") : C("8a6a4a"), C("e8eef0"), 0.5f,
                -0.8f), root, new Vector3(-4.55f, 0, z0 + 0.3f), 0);
            EnvArt.Obj("PondTable", EnvArt.Table(new Vector3(1.3f, 0.75f, 0.8f), C("9a7a5a")), root, new Vector3(-5.2f, 0, -7.3f), 0);
            foreach (var (x, z, y) in new[] { (-5.6f, -6.65f, 180f), (-4.8f, -6.65f, 178f), (-5.6f, -7.95f, 0f), (-4.8f, -7.95f, 4f) })
                EnvArt.Obj("PondChair", EnvArt.Chair(C(koi ? "8a6a4a" : "c8503a")), root, new Vector3(x, 0, z), y);
            EnvArt.Obj("PondPlant", EnvArt.PottedPlant(new System.Random(12), 0.9f), root, new Vector3(-6.6f, 0, -5.0f), 0);
            if (!koi) Piece(root, "RCoffee", new Vector3(-6.69f, 0, -8.6f), 90, 1f, Box(1.24f, 0.9f, 0.58f));
            else Piece(root, "RRice", new Vector3(-6.6f, 0, -8.6f), 90, 1f, Box(1.2f, 0.62f, 0.56f));
        }

        static void LivingRoom(Transform root, float z0, float cx)
        {
            WovenRug(root, "wave", 2.9f, new Vector3(cx, 0, -8.6f));
            EnvArt.Obj("LivingTv", EnvArt.TV(1.5f), root, new Vector3(cx, 0, z0 + 0.4f), 0);
            EnvArt.Obj("LivingSofa", EnvArt.Sofa(C("c8503a"), 2.0f), root, new Vector3(cx, 0, -7.5f), 180);
            EnvArt.Obj("LivingTable", EnvArt.Table(new Vector3(1.0f, 0.4f, 0.5f), C("8a6a4a")), root, new Vector3(cx, 0, -8.7f), 0);
            Piece(root, "DMagazines", new Vector3(cx, 0.415f, -8.7f), 10);
            EnvArt.Obj("LivingShelf", EnvArt.Shelf(new Vector3(1.4f, 1.9f, 0.32f), C("8a6a4a"), 4, new System.Random(12)), root,
                new Vector3(-2.5f, 0, -8.9f), 90);
            EnvArt.Obj("LivingLamp", EnvArt.Lamp(C("ffd040")), root, new Vector3(2.3f, 0, -10.1f), 0);
            Piece(root, "RTrophy", new Vector3(2.695f, 1.7f, -8.7f), -90);
            Plate(root, "THE POND WAS\nDAVE'S IDEA", new Vector3(-2.695f, 1.65f, -5.2f), 90, new Vector2(1.0f, 0.36f), C("4a6a8a"),
                Color.white,
                0.095f);
        }

        static void TeaRoom(Transform root, float z0)
        {
            Piece(root, "RTatami", new Vector3(0, 0, -8.5f), 0, 1f, Box(1.4f, 0.36f, 0.84f));
            Piece(root, "RShoji", new Vector3(-0.95f, 0, z0 + 0.03f), 0);
            Piece(root, "RShoji", new Vector3(0.95f, 0, z0 + 0.03f), 0);
            Piece(root, "RCat", new Vector3(2.35f, 0, -10.1f), -35, 1f, Box(0.5f, 0.9f, 0.44f));
            EnvArt.Obj("TeaPlant", EnvArt.PottedPlant(new System.Random(13), 1.1f), root, new Vector3(-2.3f, 0, -10.1f), 0);
            EnvArt.Obj("TeaShelf", EnvArt.Shelf(new Vector3(1.4f, 0.8f, 0.32f), C("4a3426"), 2, new System.Random(13)), root,
                new Vector3(-2.5f, 0, -8.7f), 90);
            // by the terrace door: a low bench to take the shoes off
            EnvArt.Obj("TeaBench", EnvArt.Table(new Vector3(0.42f, 0.4f, 1.1f), C("4a3426")), root, new Vector3(2.45f, 0, -5.3f), 0);
            Plate(root, "SHOES OFF.\nTHE KOI CAN TELL.", new Vector3(2.695f, 1.6f, -8.0f), -90, new Vector2(1.25f, 0.36f), C("3a2a1e"),
                H("ffe0b0"), 0.095f);
        }

        static void PondBed(Transform root, bool koi, float zBed, float z0)
        {
            var wood = koi ? C("4a3426") : C("8a6a4a");
            // the bed's head on the right wall, the wardrobe by the bathroom door, a desk under the window
            EnvArt.Obj("PondBed", EnvArt.Bed(koi ? C("b8504a") : C("6a8ac8"), wood), root, new Vector3(5.85f, 0, -6.5f), -90);
            EnvArt.Obj("PondNight", EnvArt.Nightstand(wood, C("f8e0b0")), root, new Vector3(6.72f, 0, -5.35f), -90);
            EnvArt.Obj("PondWardrobe", EnvArt.Wardrobe(1.2f, wood), root, new Vector3(5.1f, 0, zBed + 0.31f), 0);
            float b = z0;
            EnvArt.Obj("PondTub", EnvArt.Bathtub(C("f6f8fa"), koi), root, new Vector3(6.6f, 0, b + 1.2f), -90);
            EnvArt.Obj("PondToilet", EnvArt.Toilet(), root, new Vector3(4.9f, 0, b + 0.36f), 0);
            EnvArt.Obj("PondVanity", EnvArt.Vanity(0.8f, C("e8e4dc")), root, new Vector3(3.6f, 0, b + 0.26f), 0);
            EnvArt.Obj("PondMat", EnvArt.Rug(new Vector2(0.9f, 0.55f), C("6ab0d8"), C("f4f8fa")), root, new Vector3(4.6f, 0, b + 1.4f), 0,
                false);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Dr. Molar's practice: reception and waiting room in front, behind them the treatment room, the X-ray room, the lab and the
    /// patients' toilet (rooms of a back wing, see Houses.cs). Who sits and screams in there: <see cref="ClinicView"/>.</summary>
    public static partial class Locations
    {
        static readonly Color Mint = H("3fb3b8"), MintLight = H("e4f3f3"), MintWall = H("cfe7e8");

        static MB Molar(string model, float s = 1f)
        {
            var mb = new MB();
            BlendArt.Put(mb, model, Vector3.zero, Quaternion.identity, s);
            return mb;
        }

        static Bounds Box(float w, float h, float d, float x = 0, float z = 0) =>
            new Bounds(new Vector3(x, h * 0.5f, z), new Vector3(w, h, d));

        /// <summary>A sign on a wall: `lines` in capitals on a coloured plate (its back at `pos`, facing `yaw`).</summary>
        static void Plate(Transform root, string text, Vector3 pos, float yaw, Vector2 size, Color32 bg, Color ink, float letters)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0, 0.012f), new Vector3(size.x, size.y, 0.024f), 0.012f, bg, 1);
            var go = EnvArt.Obj("Plate", mb, root, pos, yaw, false);
            Label(go.transform, text, new Vector3(0, 0, 0.028f), 0, letters, ink);
        }

        // ------------------------------------------------------------------ the rooms behind
        static readonly WingRoom[] ClinicRooms =
        {
            new WingRoom(RoomKind.Surgery, -4.4f, -1.4f, -2.3f), new WingRoom(RoomKind.XRay, -1.2f, 0.75f, -0.65f),
            new WingRoom(RoomKind.Lab, 0.95f, 2.95f, 2.3f), new WingRoom(RoomKind.Toilet, 3.15f, 4.4f, 3.75f),
        };

        /// <summary>Where the treatment chair stands (its seat's middle on the floor, head end to the back).</summary>
        public static readonly Vector3 DentChair = new Vector3(-3.0f, 0, -7.0f);

        static RoomStyle ClinicStyle(float h, Color floorB) => new RoomStyle { wallA = MintLight, wallB = MintWall, wallPattern = 3,
            floorA = H("eef3f4"), floorB = floorB, floorType = 4, height = h, trim = H("ffffff"), wainscot = 0 };

        /// <summary>The treatment room: the chair with its lamp and spittoon, the work top with the sink, a trolley,
        /// the light box.</summary>
        static RoomStyle SurgeryRoom(Transform root, WingRoom r, float z0, float z1, float h, System.Action<float, float, float> backWin)
        {
            float cx = (r.x0 + r.x1) * 0.5f;
            var p = DentChair;
            Piece(root, "DChair", p, 0, 1f, Box(0.62f, 0.75f, 1.9f, 0, 0.1f));
            Piece(root, "DStool", p + new Vector3(-1.05f, 0, 0.75f), 0, 1f, Box(0.4f, 0.55f, 0.4f));
            Piece(root, "DCart", new Vector3(r.x1 - 0.32f, 0, -5.75f), -90, 1f, Box(0.5f, 0.82f, 0.45f));
            EnvArt.Obj("SurgeryTop", EnvArt.Counter(r.x1 - r.x0 - 0.04f, C("ffffff"), C("3fb3b8"), true), root, new Vector3(cx, 0,
                z0 + 0.32f), 0);
            Piece(root, "DJaws", new Vector3(r.x0 + 0.5f, 0.92f, z0 + 0.34f), 25);
            Piece(root, "DGlassTeeth", new Vector3(r.x1 - 0.55f, 0.92f, z0 + 0.3f), -10);
            backWin(cx, 1.3f, 0.95f);
            Piece(root, "DBigBrush", new Vector3(r.x0 + 0.005f, 1.95f, -6.2f), 90);
            Plate(root, "BRUSH TWICE A DAY\nOR MEET HIM AGAIN", new Vector3(r.x0 + 0.005f, 1.5f, -6.2f), 90, new Vector2(1.3f, 0.34f),
                C("1f7a86"),
                Color.white, 0.085f);
            Piece(root, "DLightbox", new Vector3(r.x1 - 0.005f, 1.62f, -6.6f), -90);
            return ClinicStyle(h, H("a9d8da"));
        }

        /// <summary>The X-ray room: the machine, the lead apron, somebody's jaw on the wall.</summary>
        static RoomStyle XRayRoom(Transform root, WingRoom r, float z0, float z1, float h)
        {
            Piece(root, "DXray", new Vector3(-0.3f, 0, z0 + 0.42f), 0, 1f, Box(0.72f, 2f, 0.72f, 0, 0.05f));
            Piece(root, "DApron", new Vector3(r.x1 - 0.005f, 1.35f, -5.1f), -90);
            Piece(root, "DLightbox", new Vector3(r.x1 - 0.005f, 1.6f, -6.3f), -90);
            EnvArt.Obj("XRayBench", EnvArt.Shelf(new Vector3(1.0f, 0.9f, 0.32f), C("e8eef0"), 2, new System.Random(41), true), root,
                new Vector3(r.x1 - 0.17f, 0, -6.35f), -90);
            Plate(root, "HOLD STILL\nSAY CHEESE", new Vector3(r.x0 + 0.005f, 1.65f, -6.2f), 90, new Vector2(0.8f, 0.36f), C("ffd23a"),
                H("2a2a30"), 0.095f);
            return ClinicStyle(h, H("9fb6cc"));
        }

        /// <summary>The lab: new teeth on the left, the steriliser on the right.</summary>
        static RoomStyle LabRoom(Transform root, WingRoom r, float z0, float z1, float h, System.Action<float, float, float> backWin)
        {
            float cx = (r.x0 + r.x1) * 0.5f;
            EnvArt.Obj("LabTop", EnvArt.Counter(r.x1 - r.x0 - 0.04f, C("ffffff"), C("d8a868")), root, new Vector3(cx, 0, z0 + 0.32f), 0);
            Piece(root, "DSteri", new Vector3(r.x1 - 0.42f, 0.92f, z0 + 0.32f), 0);
            Piece(root, "DPlaster", new Vector3(cx - 0.25f, 0.92f, z0 + 0.36f), 8);
            Piece(root, "DJaws", new Vector3(r.x0 + 0.28f, 0.92f, z0 + 0.34f), 30);
            backWin(cx, 0.9f, 0.9f);
            // a shelf full of other people's teeth
            var sh = new MB();
            for (int i = 0; i < 4; i++) sh.Box(new Vector3(0, 0.55f + i * 0.42f, 0), new Vector3(1.5f, 0.03f, 0.24f), C("d8a868"));
            foreach (var x in new[] { -0.735f, 0.735f }) sh.Box(new Vector3(x, 1.0f, 0), new Vector3(0.03f, 2.0f, 0.24f), C("c4925a"));
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 3; k++)
                    if ((i * 3 + k) % 5 != 3)
                        BlendArt.Put(sh, "DPlaster", new Vector3(-0.47f + k * 0.47f, 0.566f + i * 0.42f, 0.01f), Quaternion.identity, 1f);
            EnvArt.Obj("LabShelf", sh, root, new Vector3(r.x0 + 0.13f, 0, -6.4f), 90);
            Piece(root, "DStool", new Vector3(cx, 0, z0 + 0.95f), 0, 1f, Box(0.4f, 0.55f, 0.4f));
            Plate(root, "ONE OF THESE\nIS YOURS", new Vector3(r.x1 - 0.005f, 1.65f, -6.3f), -90, new Vector2(0.9f, 0.36f), C("1f7a86"),
                Color.white, 0.095f);
            return ClinicStyle(h, H("d6c6a4"));
        }

        static RoomStyle ToiletRoom(Transform root, WingRoom r, float z0, float z1, RoomStyle st, Color32 door,
            System.Action<float, float, float> backWin)
        {
            float cx = (r.x0 + r.x1) * 0.5f;
            EnvArt.Obj("ToiletSeat", EnvArt.Toilet(), root, new Vector3(cx, 0, z0 + 0.36f), 0);
            EnvArt.Obj("ToiletBasin", EnvArt.Vanity(0.7f, C("e4eef0")), root, new Vector3(r.x1 - 0.25f, 0, z0 + 1.7f), -90);
            EnvArt.Obj("ToiletPlant", EnvArt.PottedPlant(new System.Random(5), 0.8f), root, new Vector3(r.x1 - 0.3f, 0, z1 - 1.2f), 0);
            backWin(cx, 0.55f, 0.6f);
            AutoDoor.Hang(root, new Vector3(r.door, 0, z1 + WingGap * 0.5f), Quaternion.Euler(0, 180, 0), DoorW, DoorH, AutoDoor.Kind.Panel,
                door, C("ffffff"));
            return st;
        }

        // ------------------------------------------------------------------ 3: Dentist
        static void Dentist(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffffff"), 1.3f, new Vector3(50, 20, 0), H("c0d0e0"), H("708090"), H("6ab0f0"), H("e0f4ff"), H("a0b0c0"));
            var st = new RoomStyle { wallA = H("e8f4f4"), wallB = H("d0e8e8"), wallPattern = 3, floorA = H("e0e8ec"), floorB = H("b8c8d0"),
                floorType = 1, height = 2.9f, trim = H("40b0c0") };
            float D = 8;
            st.ext = new ExtStyle { wall = 2, wallC = H("f4f8f8"), trim = H("40b0c0"), roof = 1, awning = H("40b0c0"), door = H("40b0c0"),
                canopy = false, plinth = H("9aa8ac"), number = "88", plain = 2 };
            Wing(root, info, -D / 2, 4.6f, 2.6f, st.ext, new WingLook { trim = H("ffffff"), door = C("3fb3b8"), clinic = true },
                ClinicRooms, 1103);
            var open = new List<Vector4> { new Vector4(0, 0, 1.6f, 2.3f) };
            WingDoors(open, -4.5f, 4.5f, ClinicRooms);
            Room(root, new Vector3(-4.5f, 0, -D / 2), new Vector3(4.5f, 0, D / 2), st, open, new List<Vector4> { new Vector4(0, -2.8f,
                2.0f, 1.3f) });
            HouseFront(root, info, rng, D, H("78c868"), H("60b058"), false, 0, 1);
            FacadeSign(root, "DR. MOLAR  ·  DENTAL", new Vector3(0, 2.8f, D / 2 + 0.21f), new Vector2(3.4f, 0.5f), C("40b0c0"), C("ffffff"),
                Color.white, 0.3f);
            WaitingRoom(root, rng);
            Reception(root);
            foreach (var (r, s) in new[] { (ClinicRooms[0], "TREATMENT"), (ClinicRooms[1], "X-RAY"), (ClinicRooms[2], "LAB"),
                (ClinicRooms[3], "WC") })
                Plate(root, s, new Vector3(r.door, 2.38f, -3.985f), 0, new Vector2(s.Length > 5 ? 1.0f : 0.62f, 0.2f), C("40b0c0"),
                    Color.white, 0.115f);
            foreach (var x in new[] { -2f, 2f }) EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("ffffff")), root, new Vector3(x, 2.9f, 0), 0,
                false);
            PointLight(root, new Vector3(0, 2.5f, 0), H("f0f8ff"), 9, 0.9f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.6f, 0.6f, 0.45f), frame = 6, stand = 2, standHeight = 0.7f, substrate = 4,
                    background = 1, seed = rng.Next() }, pos = new Vector3(0.8f, 0, -3.6f), yaw = 0 });
            info.customerPos = new Vector3(1.0f, 0, 0.9f);
            info.customerYaw = 0;
            info.customerLook = 3;
            info.roam.AddRange(new[] { new Vector3(-1.0f, 0, 1.4f), new Vector3(0.9f, 0, -2.2f), new Vector3(-3.75f, 0, -5.2f),
                new Vector3(-2.1f, 0, -5.0f),
                new Vector3(-0.65f, 0, -5.6f), new Vector3(2.1f, 0, -6.4f), new Vector3(0.6f, 0, 3.0f) });
            info.music = 1;
            if (!Scenic) root.gameObject.AddComponent<ClinicView>().Setup(root);
        }

        /// <summary>Chairs along the walls (<see cref="ClinicView"/> knows them by <see cref="WaitChair"/>), old magazines,
        /// a corner for children,
        /// the water cooler and the proudest molar in town.</summary>
        static void WaitingRoom(Transform root, System.Random rng)
        {
            for (int i = 0; i < 9; i++)
            {
                WaitChair(i, out var p, out float yaw);
                EnvArt.Obj("Chair" + i, EnvArt.Chair(i % 3 == 1 ? C("ffb52a") : C("40b0c0")), root, p, yaw);
            }
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(1.1f, 0.4f, 0.5f), C("e0e0e0")), root, new Vector3(-2.4f, 0, -0.5f), 90);
            Piece(root, "DMagazines", new Vector3(-2.4f, 0.415f, -0.5f), 90);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(1.6f, 1.3f), C("ffb52a"), C("fff0c8")), root, new Vector3(-3.45f, 0, 2.75f), 0, false);
            EnvArt.Obj("ToyTable", EnvArt.Table(new Vector3(0.7f, 0.42f, 0.5f), C("d8a868")), root, new Vector3(-3.6f, 0, 2.9f), 0);
            Piece(root, "DBeads", new Vector3(-3.6f, 0.435f, 2.9f), 12);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(-4.1f, 0, 1.75f), 0);
            Piece(root, "DMascot", new Vector3(-1.75f, 0, 3.2f), 140, 1f, Box(0.8f, 1.3f, 0.8f));
            Piece(root, "DCooler", new Vector3(4.3f, 0, 1.35f), -90, 1f, Box(0.36f, 1.35f, 0.4f));
            Plate(root, "DAYS WITHOUT\nA SCREAM:  0", new Vector3(-4.49f, 1.75f, -0.5f), 90, new Vector2(1.5f, 0.56f), C("ffffff"),
                H("d83a4a"), 0.17f);
            Plate(root, "THE FISH ARE NOT\nWAITING. THEY LIVE HERE.", new Vector3(4.49f, 1.75f, -0.4f), -90, new Vector2(1.9f, 0.46f),
                C("40b0c0"), Color.white,
                0.12f);
        }

        /// <summary>The chairs of the waiting room: 0-4 on the left wall, 5-8 on the right one.</summary>
        public static void WaitChair(int i, out Vector3 pos, out float yaw)
        {
            bool left = i < 5;
            pos = left ? new Vector3(-4.1f, 0, -2f + i * 0.75f) : new Vector3(4.1f, 0, -2f + (i - 5) * 0.75f);
            yaw = left ? 90f : -90f;
        }

        /// <summary>The reception: behind it somebody on the phone, on it a bell nobody hears.</summary>
        static void Reception(Transform root)
        {
            var at = new Vector3(2.35f, 0, 2.55f);
            var mb = EnvArt.Counter(2.6f, C("ffffff"), C("40b0c0"));
            // a raised front to lean on, a stripe, a screen, a phone, a bell, a pot of brushes
            mb.RoundBox(new Vector3(0, 1.02f, 0.3f), new Vector3(2.66f, 0.24f, 0.05f), 0.015f, C("ffffff"), 1);
            mb.RoundBox(new Vector3(0, 1.16f, 0.27f), new Vector3(2.7f, 0.04f, 0.2f), 0.012f, C("40b0c0"), 1);
            mb.RoundBox(new Vector3(0.95f, 1.16f, -0.02f), new Vector3(0.5f, 0.32f, 0.03f), 0.012f, C("2b3a4a"), 1);
            mb.Box(new Vector3(0.95f, 1.16f, -0.037f), new Vector3(0.45f, 0.27f, 0.004f), G("a8ecf4"));
            mb.Box(new Vector3(0.95f, 0.95f, -0.02f), new Vector3(0.05f, 0.14f, 0.03f), C("2b3a4a"));
            mb.RoundBox(new Vector3(0.88f, 0.93f, -0.19f), new Vector3(0.4f, 0.02f, 0.14f), 0.006f, C("e8eef0"), 1);
            mb.RoundBox(new Vector3(-0.15f, 0.945f, -0.08f), new Vector3(0.18f, 0.05f, 0.2f), 0.015f, C("d8404c"), 1);
            mb.Capsule(new Vector3(-0.15f, 0.99f, -0.16f), 0.16f, 0.022f, C("b02a38"));
            mb.Cylinder(new Vector3(-0.75f, 1.18f, 0.27f), 0.008f, 0.05f, 0.05f, 16, C("2b3a4a"));
            mb.Sphere(new Vector3(-0.75f, 1.188f, 0.27f), new Vector3(0.042f, 0.034f, 0.042f), C("ffcf4a"), 8, 14);
            mb.Sphere(new Vector3(-0.75f, 1.226f, 0.27f), 0.008f, C("ffcf4a"), 5, 7);
            // she's short: a step to stand on
            mb.RoundBox(new Vector3(0.05f, 0.09f, -0.65f), new Vector3(1.1f, 0.18f, 0.6f), 0.015f, C("40b0c0"), 1);
            EnvArt.Obj("Desk", mb, root, at, 180);
            Piece(root, "DJaws", at + new Vector3(-0.95f, 1.18f, -0.27f), 160, 0.75f);
            Piece(root, "DGlassTeeth", at + new Vector3(0.35f, 1.18f, -0.27f), 200);
            Plate(root, "NOW SERVING  7\nYOUR NUMBER  94", at + new Vector3(0, 0.55f, -0.318f), 180, new Vector2(1.3f, 0.4f), C("2b3a4a"),
                H("ffcf4a"), 0.13f);
            EnvArt.Obj("Files", EnvArt.Shelf(new Vector3(1.0f, 1.7f, 0.32f), C("e8eef0"), 4, new System.Random(17)), root,
                new Vector3(3.9f, 0, 3.8f), 180);
        }
    }
}

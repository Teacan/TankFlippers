using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // ====================================================================== house wings: kitchen, bathroom, bedroom
    // A job house is its main room (the living room or shop floor, where the tanks are) plus, for the homes, a
    // single-storey wing behind it: the rooms side by side, each with a door from the main room, furnished, lit and
    // under one flat-roofed exterior in the house's own materials. The residents potter about between "roam spots"
    // all over the house (LocInfo.roam) instead of standing in one place.
    /// <summary>A built wing room (root-local): its floor rectangle, the middle of its doorway from the main room and, if it
    /// has one, the middle of its door out to the garden (else NaN). Tests and the night jobs read it.</summary>
    public class WingSpace
    {
        public Locations.RoomKind kind;
        public Vector3 min, max, door, outDoor;
        public Vector3 Center => (min + max) * 0.5f;
        public bool HasOutDoor => !float.IsNaN(outDoor.x);
    }

    public static partial class Locations
    {
        /// <summary>(from Surgery on: the dentist's, Clinic.cs; from SushiKitchen on: Rooms.cs)</summary>
        public enum RoomKind
        {
            Kitchen, Bath, Bedroom, Living, Surgery, XRay, Lab, Toilet, SushiKitchen, Tatami, Specimens, Theatre, Console, Hatchery,
                FeedStore, Office,
            Pumps, SickBay, Divers, Galley, Stairs, Cabin, Lockers, Showers, Snacks, FirstAid, Stock
        }

        /// <summary>One room of a back wing: its x range (inner faces, root-local), what it is, the x of its door from the
        /// main room, and whether a door in its back wall leads out to the garden.</summary>
        class WingRoom
        {
            public RoomKind kind;
            public float x0, x1, door;
            public bool backDoor;

            public WingRoom(RoomKind k, float x0, float x1, float door, bool back = false)
            {
                kind = k;
                this.x0 = x0;
                this.x1 = x1;
                this.door = door;
                backDoor = back;
            }
        }

        /// <summary>Gap between the main room's back wall and the wing's front wall (the two walls overlap a little, so no
        /// void shows in a doorway).</summary>
        const float WingGap = 0.2f, DoorW = 1.0f, DoorH = 2.1f;

        /// <summary>Colours of a wing's rooms.</summary>
        class WingLook
        {
            public Color kitchenWall = H("f4ecd8"), kitchenWall2 = H("e0d4b8"), kitchenFloorA = H("e8e4dc"), kitchenFloorB = H("b8b0a4");
            public Color32 units = C("f2efe8"), worktop = C("6a5a4a"), tile = C("e8eef0");
            public Color bathWall = H("e4f0f4"), bathWall2 = H("c8dce4"), bathFloorA = H("f0f4f6"), bathFloorB = H("8aa4b4");
            public Color32 tub = C("f6f8fa"), vanity = C("e8e4dc");
            public Color bedWall = H("e8dcec"), bedWall2 = H("d4c4dc"), carpetA = H("8a7a9a"), carpetB = H("6a5a7a");
            public Color32 sheet = C("6a8ac8"), bedWood = C("7a5a3a"), wardrobe = C("8a6a4a");
            public Color trim = H("f4f0ea");
            public Color32 door = C("8a6a4a");
            /// <summary>Doors in the doorways to the main room (homes leave them open).</summary>
            public bool leaves;
            public bool clinic;
            public int bedPattern = 1;
            /// <summary>What hangs over the bed, in the bathroom and by the kitchen table.</summary>
            public string bedPic = "lilies", bathPic = "frogking", kitchenPic = "stilllife";
            public float bedPicHigh = 0.45f;
            /// <summary>And on the wall beside the door (null = nothing).</summary>
            public string bedDoor, bathDoor, kitchenDoor;
        }

        /// <summary>The doors a main room needs in its back wall (wall 1) to reach its wing rooms.</summary>
        static void WingDoors(List<Vector4> openings, float minX, float maxX, WingRoom[] rooms)
        {
            float cx = (minX + maxX) * 0.5f;
            foreach (var r in rooms) openings.Add(new Vector4(1, cx - r.door, DoorW, DoorH));
        }

        /// <summary>Higher rooms get bigger pictures.</summary>
        static float Tall(float h) => Mathf.Lerp(1f, 1.9f, Mathf.InverseLerp(2.5f, 3.1f, h));

        /// <summary>A picture on the wall with the door, in the middle of the wider side of it (the wardrobe's corner stays
        /// free).</summary>
        static void BesideDoor(Transform root, string name, WingRoom r, float z1, float h)
        {
            float high = 0.44f * Tall(h);
            var size = PictureArt.Size(name, high);
            float a0 = r.x0 + 0.75f, a1 = r.door - 0.62f, b0 = r.door + 0.62f, b1 = r.x1 - 0.75f;
            bool left = a1 - a0 > b1 - b0;
            if ((left ? a1 - a0 : b1 - b0) < size.x + 0.15f) return;
            HangPicture(root, name, high, Frame.Wood, new Vector3(left ? (a0 + a1) * 0.5f : (b0 + b1) * 0.5f, 1.45f + high * 0.45f,
                z1 - 0.004f),
                Quaternion.Euler(0, 180, 0));
        }

        /// <summary>Builds the wing behind a main room whose back wall's inner face is at z = <paramref name="backZ"/>. Call it
        /// before the main room is built (the yard's trees then skip the wing) and give the main room
        /// <see cref="WingDoors"/> and an exterior with <c>plain = 2</c> (no downspouts, door steps or back eave there).</summary>
        static void Wing(Transform root, LocInfo info, float backZ, float depth, float h, ExtStyle mainExt, WingLook look, WingRoom[] rooms,
            int seed)
        {
            var rng = new System.Random(seed); // its own stream: the location's shared one draws the same numbers as before
            float z1 = backZ - WingGap, z0 = z1 - depth, cz = (z0 + z1) * 0.5f;
            float fx0 = rooms[0].x0, fx1 = rooms[rooms.Length - 1].x1, fcx = (fx0 + fx1) * 0.5f;
            var extOpen = new List<Vector4>();
            var extWin = new List<Vector4>();
            var thr = new MB();
            float tall = Tall(h);
            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                bool first = i == 0, last = i == rooms.Length - 1;
                float rcx = (r.x0 + r.x1) * 0.5f, w = r.x1 - r.x0;
                var open = new List<Vector4> { new Vector4(0, r.door - rcx, DoorW, DoorH) };
                var win = new List<Vector4>();
                // a window in the back wall (x, width, height) and / or in an outer side wall (z offset, width, height)
                void BackWin(float x, float ww, float wh)
                {
                    win.Add(new Vector4(1, rcx - x, ww, wh));
                    extWin.Add(new Vector4(1, fcx - x, ww, wh));
                }
                void SideWin(bool left, float z, float ww, float wh)
                {
                    if (left) { win.Add(new Vector4(2, z - cz, ww, wh)); extWin.Add(new Vector4(2, z - cz, ww, wh)); }
                    else { win.Add(new Vector4(3, cz - z, ww, wh)); extWin.Add(new Vector4(3, cz - z, ww, wh)); }
                }
                // a door out to the garden: in an end room through its outer side wall, otherwise through the back wall
                float backDoorX = r.x1 - 0.75f;
                int bdWall = !r.backDoor ? -1 : first ? 2 : last ? 3 : 1;
                if (bdWall == 1)
                {
                    open.Add(new Vector4(1, rcx - backDoorX, DoorW, DoorH));
                    extOpen.Add(new Vector4(1, fcx - backDoorX, DoorW, DoorH));
                }
                else if (bdWall >= 2)
                {
                    open.Add(new Vector4(bdWall, 0, DoorW, DoorH));
                    extOpen.Add(new Vector4(bdWall, 0, DoorW, DoorH));
                }
                RoomStyle st;
                var name = r.kind.ToString();
                // a resident's spot, kept inside the room
                void Spot(float x, float z) =>
                    info.roam.Add(new Vector3(Mathf.Clamp(x, r.x0 + 0.35f, r.x1 - 0.35f), 0, Mathf.Clamp(z, z0 + 0.35f, z1 - 0.35f)));
                bool doorR = r.door >= rcx; // the door from the main room is in the right half
                switch (r.kind)
                {
                    case RoomKind.Kitchen:
                    {
                        st = new RoomStyle { wallA = look.kitchenWall, wallB = look.kitchenWall2, wallPattern = 6,
                            floorA = look.kitchenFloorA, floorB = look.kitchenFloorB, floorType = 1, height = h, trim = look.trim,
                            wainscot = 0 };
                        // a fitted run along the back wall: the fridge at the left end, a hob, the sink under a window
                        EnvArt.Obj(name + "Fridge", EnvArt.Fridge(), root, new Vector3(r.x0 + 0.42f, 0, z0 + 0.4f), 0);
                        float runA = r.x0 + 0.82f, runB = bdWall == 1 ? backDoorX - DoorW * 0.5f - 0.2f : r.x1 - 0.05f;
                        float L = runB - runA, kc = (runA + runB) * 0.5f;
                        if (L > 1.4f)
                        {
                            float sink, hob;
                            if (L < 2.3f) { hob = runA + 0.32f; sink = runB - 0.41f; }
                            else
                            {
                                sink = Mathf.Clamp(kc + L * 0.2f, runA + 1.3f, runB - 0.42f);
                                hob = Mathf.Max(runA + 0.32f, Mathf.Min(kc - L * 0.22f, sink - 0.95f));
                            }
                            float wx = Mathf.Clamp(sink, r.x0 + 0.6f, (bdWall == 1 ? backDoorX - DoorW * 0.5f - 0.15f : r.x1) - 0.6f);
                            BackWin(wx, 0.9f, 1.0f);
                            EnvArt.Obj(name + "Run", EnvArt.Kitchen(L, look.units, look.worktop, look.tile, sink - kc, hob - kc,
                                wx - kc, 1.1f), root, new Vector3(kc, 0, z0 + 0.3f), 0);
                            Spot(sink, z0 + 1.05f);
                            Spot(hob, z0 + 1.05f);
                        }
                        else Spot(rcx, z0 + 1.2f);
                        // a little table for two on the side away from the door
                        float tx = doorR ? r.x0 + 1.0f : r.x1 - 1.0f, tz = z1 - 1.3f;
                        if (depth > 3.4f && w > 2.6f)
                        {
                            EnvArt.Obj(name + "Table", EnvArt.Table(new Vector3(0.8f, 0.75f, 0.8f), C("9a7a5a"), true), root,
                                new Vector3(tx, 0, tz), 0);
                            EnvArt.Obj(name + "Chair1", EnvArt.Chair(C("c8a878")), root, new Vector3(tx - 0.62f, 0, tz), 90);
                            EnvArt.Obj(name + "Chair2", EnvArt.Chair(C("c8a878")), root, new Vector3(tx + 0.62f, 0, tz + 0.05f), -90);
                            var vase = new MB();
                            vase.Cylinder(Vector3.zero, 0.16f, 0.05f, 0.04f, 10, C("4a8ac8"));
                            vase.Sphere(new Vector3(0, 0.22f, 0), 0.07f, C("f05a7a"), 5, 7);
                            EnvArt.Obj(name + "Vase", vase, root, new Vector3(tx, 0.75f, tz), 0, false);
                            Spot(tx, tz - 0.85f);
                        }
                        if (first && bdWall != 2) SideWin(true, z1 - 1.3f, 1.0f, 1.0f);
                        else if (last && bdWall != 3) SideWin(false, z1 - 1.3f, 1.0f, 1.0f);
                        if (bdWall >= 2 && !Scenic) Spot(bdWall == 2 ? r.x0 + 0.7f : r.x1 - 0.7f, cz);
                        // (by the table, on the wall to the next room)
                        HangPicture(root, look.kitchenPic, 0.4f * tall, Frame.Wood, new Vector3(last ? r.x0 + 0.004f : r.x1 - 0.004f, 1.66f,
                            z1 - 1.3f),
                            Quaternion.Euler(0, last ? 90 : -90, 0));
                        EnvArt.Obj(name + "Rug", EnvArt.Rug(new Vector2(1.4f, 0.7f), C("c86a3a"), C("f0d8a0")), root,
                            new Vector3(Mathf.Clamp(rcx, r.x0 + 1.5f, r.x1 - 0.8f), 0, z0 + 1.0f), 0, false);
                        break;
                    }
                    case RoomKind.Bath:
                    {
                        st = new RoomStyle { wallA = look.bathWall, wallB = look.bathWall2, wallPattern = 6, floorA = look.bathFloorA,
                            floorB = look.bathFloorB, floorType = 4, height = h, trim = H("ffffff"), wainscot = 0 };
                        bool tub = w >= 1.85f && depth >= 3.2f;
                        var towel = new MB();
                        towel.Box(new Vector3(0, 1.1f, 0), new Vector3(0.6f, 0.025f, 0.025f), C("d4d8dc"));
                        towel.RoundBox(new Vector3(0, 0.9f, 0.01f), new Vector3(0.5f, 0.42f, 0.04f), 0.015f,
                            rng.NextDouble() < 0.5 ? C("f0a0b0")
                                : C("a0d0a8"), 1);
                        if (tub)
                        {
                            // the tub along the back wall under a window, the toilet on the side wall away from the door, the basin
                            // opposite
                            EnvArt.Obj(name + "Tub", EnvArt.Bathtub(look.tub, w > 3.4f), root, new Vector3(rcx, 0, z0 + 0.39f), 0);
                            BackWin(rcx, 0.8f, 0.7f);
                            bool loL = doorR;
                            float sideZ = z0 + 1.45f, vz = Mathf.Min(z1 - 1.35f, sideZ + 1.15f);
                            EnvArt.Obj(name + "Toilet", EnvArt.Toilet(), root, new Vector3(loL ? r.x0 + 0.38f : r.x1 - 0.38f, 0, sideZ),
                                loL ? 90 : -90);
                            EnvArt.Obj(name + "Vanity", EnvArt.Vanity(0.8f, look.vanity), root,
                                new Vector3(loL ? r.x1 - 0.25f : r.x0 + 0.25f, 0, vz), loL ? -90
                                    : 90);
                            EnvArt.Obj(name + "Towel", towel, root,
                                new Vector3(loL ? r.x0 + 0.03f : r.x1 - 0.03f, 0, Mathf.Min(z1 - 0.7f, sideZ + 1.0f)), loL ? 90
                                    : -90, false);
                            Spot(loL ? r.x1 - 0.85f : r.x0 + 0.85f, vz);
                            HangPicture(root, look.bathPic, 0.36f * tall, Frame.White, new Vector3(loL ? r.x0 + 0.004f : r.x1 - 0.004f,
                                1.62f, sideZ),
                                Quaternion.Euler(0, loL ? 90 : -90, 0));
                            if (w > 3.4f)
                                EnvArt.Obj(name + "Plant", EnvArt.PottedPlant(rng, 0.9f), root,
                                    new Vector3(loL ? r.x0 + 0.35f : r.x1 - 0.35f, 0, z1 - 0.4f), 0);
                        }
                        else
                        {
                            // a small bathroom: a shower in the back corner, the toilet against the back wall beside it, the basin on
                            // the side wall
                            bool shL = !doorR;
                            EnvArt.Obj(name + "Shower", Shower(C("6ab0d8")), root,
                                new Vector3(shL ? r.x0 + 0.47f : r.x1 - 0.47f, 0, z0 + 0.47f), shL ? 0
                                    : -90);
                            float tx = shL ? Mathf.Max(r.x0 + 1.25f, r.x1 - 0.4f) : Mathf.Min(r.x1 - 1.25f, r.x0 + 0.4f);
                            EnvArt.Obj(name + "Toilet", EnvArt.Toilet(), root, new Vector3(tx, 0, z0 + 0.35f), 0);
                            BackWin(tx, 0.55f, 0.6f);
                            float vz = Mathf.Min(z1 - 1.0f, z0 + 1.45f);
                            EnvArt.Obj(name + "Vanity", EnvArt.Vanity(0.7f, look.vanity), root,
                                new Vector3(shL ? r.x0 + 0.25f : r.x1 - 0.25f, 0, vz), shL ? 90
                                    : -90);
                            EnvArt.Obj(name + "Towel", towel, root,
                                new Vector3(shL ? r.x1 - 0.03f : r.x0 + 0.03f, 0, Mathf.Min(z1 - 0.8f, z0 + 1.5f)), shL ? -90
                                    : 90, false);
                            Spot(shL ? r.x0 + 0.85f : r.x1 - 0.85f, vz);
                            HangPicture(root, look.bathPic, 0.36f * tall, Frame.White, new Vector3(shL ? r.x1 - 0.004f : r.x0 + 0.004f,
                                1.62f,
                                Mathf.Min(z1 - 0.8f, z0 + 1.5f)), Quaternion.Euler(0, shL ? -90 : 90, 0));
                        }
                        EnvArt.Obj(name + "Mat", EnvArt.Rug(new Vector2(0.9f, 0.55f), C("6ab0d8"), C("f4f8fa")), root,
                            new Vector3(rcx, 0, tub ? z0 + 1.0f : z0 + 1.2f), 0, false);
                        break;
                    }
                    case RoomKind.Surgery: st = SurgeryRoom(root, r, z0, z1, h, BackWin); break;
                    case RoomKind.XRay: st = XRayRoom(root, r, z0, z1, h); break;
                    case RoomKind.Lab: st = LabRoom(root, r, z0, z1, h, BackWin); break;
                    case RoomKind.Toilet:
                        st = look.clinic ? ClinicStyle(h, H("a9d8da")) : new RoomStyle { wallA = look.bathWall, wallB = look.bathWall2,
                            wallPattern = 6, floorA = look.bathFloorA, floorB = look.bathFloorB, floorType = 4, height = h,
                                trim = look.trim,
                            wainscot = 0 };
                        ToiletRoom(root, r, z0, z1, st, look.door, BackWin);
                        break;
                    default:
                        st = Furnish(r.kind, new Fit { root = root, x0 = r.x0, x1 = r.x1, z0 = z0, z1 = z1, h = h, door = r.door,
                            look = look,
                            win = BackWin, spot = Spot });
                        if (look.leaves && bdWall != 1)
                            AutoDoor.Hang(root, new Vector3(r.door, 0, z1 + WingGap * 0.5f), Quaternion.Euler(0, 180, 0), DoorW, DoorH,
                                AutoDoor.Kind.Panel, look.door, look.trim);
                        break;
                    case RoomKind.Bedroom:
                    {
                        st = new RoomStyle { wallA = look.bedWall, wallB = look.bedWall2, wallPattern = look.bedPattern,
                            floorA = look.carpetA, floorB = look.carpetB, floorType = 3, height = h, trim = look.trim };
                        // the headboard on the back wall (in a narrow room the bed goes to the side away from the door),
                        // bedside tables where they fit, a wardrobe on a side wall by the door, a rug at the foot of the bed
                        float bx = w < 2.9f ? (doorR ? r.x0 + 0.85f : r.x1 - 0.85f) : rcx;
                        EnvArt.Obj(name + "Bed", EnvArt.Bed(look.sheet, look.bedWood), root, new Vector3(bx, 0, z0 + 1.13f), 0);
                        foreach (var sx in new[] { -1.05f, 1.05f })
                            if (bx + sx - 0.25f > r.x0 + 0.01f && bx + sx + 0.25f < r.x1 - 0.01f)
                                EnvArt.Obj(name + "Nightstand", EnvArt.Nightstand(look.bedWood, C("f8e0b0")), root,
                                    new Vector3(bx + sx, 0, z0 + 0.26f), 0);
                        bool wardL = last || (!first && doorR);
                        float wz = Mathf.Max(z0 + 2.5f, z1 - 0.75f);
                        if (w >= 2.6f && depth >= 3.6f && (wardL ? r.door - r.x0 : r.x1 - r.door) > 1.25f)
                            EnvArt.Obj(name + "Wardrobe", EnvArt.Wardrobe(1.2f, look.wardrobe), root,
                                new Vector3(wardL ? r.x0 + 0.31f : r.x1 - 0.31f, 0, wz), wardL ? 90
                                    : -90);
                        WovenRug(root, "stripe", Mathf.Min(1.75f, 2f * Mathf.Min(bx - r.x0, r.x1 - bx) - 0.1f),
                            new Vector3(bx, 0, z0 + 2.75f), 180);
                        HangPicture(root, look.bedPic, look.bedPicHigh, Frame.Gilt, new Vector3(bx, 1.55f + look.bedPicHigh * 0.55f,
                            z0 + 0.004f),
                            Quaternion.identity);
                        Spot(bx, z0 + 2.55f);
                        float gapL = bx - 0.8f - r.x0, gapR = r.x1 - bx - 0.8f;
                        if (w >= 5f && !first && !last) Spot(bx + 1.0f, z1 - 1.2f); // (an armchair stands beside the bed: BigRoom)
                        else if (Mathf.Max(gapL, gapR) > 0.6f)
                            Spot(gapR >= gapL ? bx + 0.8f + gapR * 0.5f : bx - 0.8f - gapL * 0.5f, z0 + 1.5f);
                        bool backWin = false;
                        foreach (var sx in new[] { -1.85f, 1.85f })
                            if (bx + sx > r.x0 + 0.6f && bx + sx < r.x1 - 0.6f)
                            {
                                BackWin(bx + sx, 0.8f, 1.1f);
                                backWin = true;
                            }
                        if (last) SideWin(false, cz, 1.2f, 1.1f);
                        else if (first) SideWin(true, cz, 1.2f, 1.1f);
                        else if (!backWin) BackWin(bx + (bx > rcx ? -1.4f : 1.4f), 0.6f, 1.0f);
                        break;
                    }
                }
                if (w > 3.4f) BigRoom(root, r.kind, r.x0, r.x1, z0, z1, doorR, first || last);
                string beside = r.kind == RoomKind.Bedroom ? look.bedDoor : r.kind == RoomKind.Bath ? look.bathDoor
                    : r.kind == RoomKind.Kitchen ? look.kitchenDoor : null;
                if (beside != null) BesideDoor(root, beside, r, z1, h);
                Room(root, new Vector3(r.x0, 0, z0), new Vector3(r.x1, 0, z1), st, open, win);
                var od = new Vector3(float.NaN, 0, 0);
                if (bdWall == 1) od = new Vector3(backDoorX, 0, z0);
                else if (bdWall == 2) od = new Vector3(r.x0, 0, cz);
                else if (bdWall == 3) od = new Vector3(r.x1, 0, cz);
                info.wing.Add(new WingSpace { kind = r.kind, min = new Vector3(r.x0, 0, z0), max = new Vector3(r.x1, h, z1),
                    door = new Vector3(r.door, 0, backZ - WingGap * 0.5f), outDoor = od });
                EnvArt.Obj(name + "Lamp", EnvArt.CeilingLamp(C("f8ecd8")), root, new Vector3(rcx, h, cz), 0, false);
                PointLight(root, new Vector3(rcx, h - 0.45f, cz), H("ffe8c8"), Mathf.Max(w, depth) + 1.5f, 0.75f);
                // a threshold across the gap between the main room's wall and this room's
                thr.Box(new Vector3(r.door, -0.05f, backZ - WingGap * 0.5f), new Vector3(DoorW, 0.1f, WingGap),
                    Mats.Shade((Color32)look.trim, 0.8f));
                if (!Scenic) info.keepClear.Add(new Bounds(new Vector3(r.door, 1, backZ + 0.6f), new Vector3(DoorW + 0.3f, 2, 1.4f)));
            }
            var tg = Mats.MakeObj("Thresholds", thr.ToMesh("thresholds"), Mats.Vertex, root);
            tg.AddComponent<MeshCollider>().sharedMesh = tg.GetComponent<MeshFilter>().sharedMesh;
            // one exterior round the whole wing: the house's walls, a flat roof with a low parapet, a back door
            var ext = mainExt.Copy();
            ext.roof = 1;
            ext.parapet = 0.2f;
            ext.skip = 1;
            ext.plain = 0;
            ext.chimney = false;
            ext.portico = false;
            ext.canopy = true;
            ext.number = null;
            ext.awning = Color.clear;
            var wingRoot = new GameObject("WingExterior").transform;
            wingRoot.SetParent(root, false);
            HouseArt.Exterior(wingRoot, new Vector3(fx0, 0, z0), new Vector3(fx1, 0, z1), h, ext, extOpen, extWin);
        }

        /// <summary>A shower tray with a curtain on a rail (origin bottom centre of the 0.9 m tray, in a corner).</summary>
        static MB Shower(Color32 curtain)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.04f, 0), new Vector3(0.9f, 0.08f, 0.9f), C("f4f6f8"));
            mb.Cylinder(new Vector3(0, 0.081f, 0), 0.004f, 0.05f, 0.05f, 10, C("8a8e94"));
            mb.Box(new Vector3(0.45f, 2.0f, 0), new Vector3(0.025f, 0.025f, 0.9f), C("d4d8dc"));
            mb.Box(new Vector3(0, 2.0f, 0.45f), new Vector3(0.9f, 0.025f, 0.025f), C("d4d8dc"));
            for (int k = 0; k < 7; k++)
                mb.Box(new Vector3(0.45f, 1.1f, -0.38f + k * 0.11f), new Vector3(0.02f + (k % 2) * 0.03f, 1.75f, 0.11f),
                    Mats.Shade(curtain, k % 2 == 0 ? 1f : 0.88f));
            mb.Cylinder(new Vector3(-0.42f, 0.9f, -0.42f), 1.0f, 0.012f, 0.012f, 6, C("d4d8dc"));
            mb.Cylinder(new Vector3(-0.38f, 1.9f, -0.38f), 0.03f, 0.08f, 0.06f, 12, C("d4d8dc"));
            return mb;
        }
    }
}

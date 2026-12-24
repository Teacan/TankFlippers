using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    public class TankSlot
    {
        public TankSpec spec;
        public Vector3 pos;
        public float yaw;
        /// <summary>Ocean park: the tank's name, who lives in it (species names, cycled) and how much decor it gets.</summary>
        public string title = "";
        public string[] fish;
        public int fishN, decor;
    }
    /// <summary>A glass lift up to a giant tank's gallery: root-local cabin floor centre at the bottom, the height it climbs, the yaw
    /// its bottom door faces (the top door is on the opposite side).</summary>
    public class LiftSpot
    {
        public Vector3 pos;
        public float rise;
        public Transform car;
        public Collider gateDown, gateUp;
    }

    public class LocInfo
    {
        public string name;
        public Vector3[] spawns = new Vector3[4];
        public float spawnYaw;
        public Vector3 van;
        public float vanYaw;
        /// <summary>Jobs: a painted loading zone in front of the house (root-local centre, yaw) where the client's
        /// delivery and whatever rode along in the van is laid out.</summary>
        public bool hasLoadZone;
        public Vector3 loadZone;
        public float loadZoneYaw;
        public List<TankSlot> tankSlots = new List<TankSlot>();
        public Vector3 customerPos;
        public float customerYaw;
        public int customerLook;
        public Vector3 trashPos, deliveryPos, sellPos, benchPos;
        public Bounds placeArea;
        /// <summary>Root-local zones (doorways) where no tank may stand.</summary>
        public List<Bounds> keepClear = new List<Bounds>();
        /// <summary>Root-local spots all over a house (sofa, kitchen sink, bathroom basin, bedroom...) where its residents
        /// potter about. Empty = they keep to <see cref="customerPos"/>.</summary>
        public readonly List<Vector3> roam = new List<Vector3>();
        /// <summary>Big venues (zoo, Sea Life): root-local spots where visitors wander, look at the tanks and get in the
        /// way. <see cref="visitors"/> = how many come.</summary>
        public readonly List<Vector3> visitSpots = new List<Vector3>();
        public int visitors;
        public readonly List<LiftSpot> lifts = new List<LiftSpot>();
        /// <summary>The rooms of the house's back wing (Houses.cs).</summary>
        public readonly List<WingSpace> wing = new List<WingSpace>();

        /// <summary>Moves a tank footprint (root-local centre, half width) sideways out of any keep-clear zone.</summary>
        public Vector3 ClearOfDoors(Vector3 pos, float half)
        {
            foreach (var b in keepClear)
            {
                var e = b;
                e.Expand(new Vector3(half * 2f, 0, half * 2f));
                if (!e.Contains(new Vector3(pos.x, b.center.y, pos.z))) continue;
                float left = e.min.x - 0.05f, right = e.max.x + 0.05f;
                pos.x = Mathf.Abs(pos.x - left) < Mathf.Abs(pos.x - right) ? left : right;
            }
            return pos;
        }

        public bool BlocksDoor(Vector3 pos, float half)
        {
            foreach (var b in keepClear)
            {
                var e = b;
                e.Expand(new Vector3(half * 2f, 0, half * 2f));
                if (e.Contains(new Vector3(pos.x, b.center.y, pos.z))) return true;
            }
            return false;
        }

        public int music;
        /// <summary>Shop only: sales room and back room with their styles, for new wallpaper and floors.</summary>
        public readonly GameObject[] lookRooms = new GameObject[2];
        public readonly RoomStyle[] lookStyles = new RoomStyle[2];
        public Vector3 shopperDoor, shopperInside;
        /// <summary>Water trailer hose reels (root-local): [0] fresh, [1] salt. hoseLen = how far a hose unrolls.</summary>
        public Vector3[] hoseReels;
        public float hoseLen = 30f;
        /// <summary>Shop only: the Decor Studio station (its local +y up, work mat on top at Workshop.DecoTop).</summary>
        public Transform decoTable;
        /// <summary>Shop only: shelf spots (world space, filled in by the builder).</summary>
        public List<ShelfSlot> shelfSlots = new List<ShelfSlot>();
        public readonly List<PriceCard> shelfTags = new List<PriceCard>();
        /// <summary>Night lake: ellipse centre (root-local), half axes, water height; jet boat moorings; dock deck.</summary>
        public Vector3 lakeCenter;
        public float lakeA, lakeB, lakeY;
        /// <summary>Islands in the lake: x, y (radius at the waterline), z. Boats go round them, the searchlight stops at them.</summary>
        public readonly List<Vector3> islands = new List<Vector3>();
        public List<Vector3> boatPos = new List<Vector3>();
        public List<float> boatYaw = new List<float>();
        public Bounds dock;
        /// <summary>Night heist: the house interior (root-local x/z).</summary>
        public Rect house;
        /// <summary>Night heist: the doors that lock (root-local), the doorbell by the front door, where a resident who
        /// answers the bell stands outside looking round, and the spot just inside the front door.</summary>
        public readonly List<HeistDoor> heistDoors = new List<HeistDoor>();
        public Vector3 doorbell, lurePos, frontInside;
        public float doorbellYaw;
        /// <summary>The water trailer's current yaw (it swings behind the van while driving).</summary>
        public float trailerYaw;
        /// <summary>Where the van may drive (root-local x/z). Empty = a box around where it was parked.</summary>
        public Rect driveArea;
        /// <summary>Town (the shop location only): the stores' buy spots, counters, the van's home spot, traffic and walkers.</summary>
        public bool town;
        public Vector3 vanHome;
        public float vanHomeYaw;
        /// <summary>The transform the town was built under (the root at the shop; a frame round the job's lot at a job).</summary>
        public Transform townFrame;
        /// <summary>At a job in town: where the shop's van spot is (root-local). Driving the van there finishes the job.</summary>
        public bool hasHome;
        public Vector3 homeSpot;
        public float homeYaw;
        public readonly List<StoreSlot> storeSlots = new List<StoreSlot>();
        public Vector3 repairDesk, tankCounter, glassBay, glassPreview, buildBay;
        /// <summary>The town's street network (traffic lanes, junctions, lights).</summary>
        public RoadNet roads;
        // x0, z0, x1, z1 (root-local sidewalk segments; the walkers find the ground themselves)
        public readonly List<Vector4> walkLanes = new List<Vector4>();
        public readonly List<Keeper> keepers = new List<Keeper>();
        public readonly List<Transform> storeTanks = new List<Transform>();
    }

    /// <summary>Something for sale in a town store: an item on a shelf or the fish in a display tank (root-local position).</summary>
    public class StoreSlot
    {
        public int store, item = -1, fish = -1;
        public Vector3 pos;
        public float yaw;
        public TextMeshPro tag;
        public PriceCard card;
    }
    /// <summary>A shop assistant behind a counter (built and animated locally by TownView).</summary>
    public class Keeper
    {
        public Vector3 pos;
        public float yaw;
        public int look, store;
        public string[] lines;
    }

    public class LocDef
    {
        public int id;
        public string name, blurb, client;
        public int level;
        public Water water;
        public int look;
        public bool salt => water == Water.Salt;
    }

    public enum IK : byte
    {
        Van, SellBin, Bench, Trash, Customer, Computer, Door, SupplyShelf, Bed, Hose, LightSwitch, DecoTable, Shelf, Boat, StoreItem,
        StoreFish, RepairDesk, TankCounter, HeistDoor, Doorbell, Lift, Radio
    }

    /// <summary>A door of the heist villa that locks: the middle of its opening at floor level (in the middle of the wall),
    /// the yaw its outside faces, its size; wide ones are double doors.</summary>
    public class HeistDoor
    {
        public Vector3 pos;
        public float yaw, width, height;
        public bool front;
        public Vector3 Out => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        public Vector3 Outside(float d) => pos + Out * d;
    }

    public class Interact : MonoBehaviour
    {
        public IK kind;
        public int id;

        public string Prompt
        {
            get
            {
                switch (kind)
                {
                    case IK.Van:
                        return World.I != null && World.I.locId == 0 ? "Van: quick travel to the job"
                            : "Van: finish the job & quick travel home";
                    case IK.SellBin: return "Sell bin: drop items or fish to sell";
                    case IK.Bench: return "Repair bench: take broken equipment apart here";
                    case IK.Trash: return "Trash: throw junk away";
                    case IK.Customer: return "Talk";
                    case IK.Computer: return "Shop computer: order supplies";
                    case IK.SupplyShelf: return "Supply shelf";
                    case IK.Bed: return "Sleep until tomorrow";
                    case IK.LightSwitch: return "Light switch";
                    case IK.Radio: return "Radio";
                    case IK.DecoTable: return "Decor Studio";
                    case IK.Shelf: return "Shelf";
                    case IK.Boat: return "Jet boat";
                    case IK.StoreItem: return "Buy";
                    case IK.StoreFish: return "Buy fish";
                    case IK.RepairDesk: return "Parts counter: Spare Parts Kits";
                    case IK.TankCounter: return "Design a custom tank";
                    case IK.Hose: return id == 1 ? "Grab the SALT water hose" : "Grab the FRESH water hose";
                    default: return "Use";
                }
            }
        }
    }

    public static partial class Locations
    {
        public static readonly List<LocDef> Defs = new List<LocDef>
        {
            new LocDef { id = 0, name = "Barnaby's Bubbles", blurb = "Your aquarium shop. Home sweet home.", client = "", level = 1 },
            new LocDef
                { id = 1, name = "Grandma Edna's Apartment", blurb = "A cosy flat that smells of biscuits. The goldfish are 30 years old.",
                    client = "Grandma Edna", level = 1, water = Water.Fresh, look = 1 },
            new LocDef { id = 2, name = "Dorm Room 4B", blurb = "A student's nano tank. Contains fish, socks and regret.",
                client = "Kevin (Student)", level = 1, water = Water.Fresh, look = 2 },
            new LocDef { id = 3, name = "Dr. Molar's Dental Office", blurb = "The waiting room tank. Patients stare at it while screaming.",
                client = "Dr. Molar", level = 2, water = Water.Fresh, look = 3 },
            new LocDef { id = 4, name = "Pemberton House", blurb = "Suburban family, two tanks, three kids, zero cleaning.",
                client = "Mrs. Pemberton", level = 2, water = Water.Fresh, look = 4 },
            new LocDef { id = 5, name = "Sushi Zen", blurb = "A restaurant with a saltwater tank. The fish are VERY nervous.",
                client = "Chef Takumi", level = 3, water = Water.Salt, look = 5 },
            new LocDef { id = 6, name = "Villa Goldfinch", blurb = "Old money, gold frames, rare fish. Don't touch the statues.",
                client = "Lady Goldfinch", level = 4, water = Water.Fresh, look = 6 },
            new LocDef { id = 7, name = "Dr. Kraken's Basement Lab", blurb = "Glowing tanks. Strange fish. Do not read the labels.",
                client = "Dr. Kraken", level = 5, water = Water.Salt, look = 7 },
            new LocDef { id = 8, name = "BigFin Fish Farm", blurb = "Industrial breeding tanks. Lots of fish, lots of muck.",
                client = "Farmer Bertha", level = 6, water = Water.Fresh, look = 8 },
            new LocDef { id = 9, name = "Oceanarium City Aquarium", blurb = "The big leagues. A public reef display with a crowd watching.",
                client = "Curator Ines", level = 7, water = Water.Salt, look = 9 },
            new LocDef { id = 10, name = "Haunted Lighthouse", blurb = "The keeper vanished in 1887. His tank did not.",
                client = "The Keeper (?)", level = 8, water = Water.Salt, look = 10 },
            new LocDef
                { id = 11, name = "Splashtopia Mega Tank", blurb = "The theme park's legendary mega tank. Home of the Leviathan Guppy.",
                    client = "Gillbert Sharkowitz", level = 9, water = Water.Salt, look = 11 },
            new LocDef
                { id = 12, name = "The Hendersons' Backyard",
                    blurb = "A garden pond behind a suburban house. Gnomes, a barbecue and a LOT of leaves.", client = "Dave Henderson",
                    level = 2, water = Water.Fresh, look = 12 },
            new LocDef
                { id = 13, name = "Tanaka Koi Garden",
                    blurb = "A serene koi garden with stone lanterns. The koi are older than you and twice as calm.",
                    client = "Mrs. Tanaka", level = 5, water = Water.Fresh, look = 13 },
            new LocDef { id = 14, name = "Moon Lake Nature Reserve", blurb = "A protected lake. No fishing. Especially not at night.",
                client = "Ranger Rick", level = 3, water = Water.Fresh, look = 14 },
            new LocDef { id = 15, name = "Villa Goldfinch (at night)", blurb = "The lights are on, the doors are locked. Somebody's home.",
                client = "Lady Goldfinch", level = 3, water = Water.Fresh, look = 6 },
            // the big clients (Coast Road): a manor with a grand hall, the zoo's aquarium house, the Sea Life centre
            new LocDef
                { id = 16, name = "Castellane Manor",
                    blurb = "A manor on the coast. A marble hall, a library gallery and a tank the length of a bus.",
                    client = "Baroness Castellane", level = 7, water = Water.Fresh, look = 17 },
            new LocDef
                { id = 17, name = "Wildwood Zoo",
                    blurb = "Past the elephants, left at the penguins: the Rainforest House, with a flooded forest tank, a Lake Malawi wall and a lot of school trips.",
                    client = "Keeper Moss", level = 9, water = Water.Fresh, look = 18 },
            new LocDef
                { id = 18, name = "Sea Life Bay",
                    blurb = "The ocean park on the bay: an indoor sea as long as three buses, a shark tunnel, a kelp tower and a dolphin arena. You clean these tanks from the inside.",
                    client = "Director Marlow", level = 11, water = Water.Salt, look = 19 },
        };

        public static LocDef Def(int id) => id >= 0 && id < Defs.Count ? Defs[id] : Defs[0];
        /// <summary>Outdoor garden-pond jobs (no outside glass to wipe, pond fish).</summary>
        public static bool IsPond(int id) => id == 12 || id == 13;
        /// <summary>Night-job locations (lake poaching, fish heist).</summary>
        public static bool IsNight(int id) => id == 14 || id == 15;
        /// <summary>The big venues (16-18): bigger buildings, bigger tanks, better pay.</summary>
        public static bool IsVenue(int id) => id >= 16 && id <= 18;
        /// <summary>Day-job locations: 1-13 and the venues.</summary>
        public static bool IsDayJob(int id) => id >= 1 && id <= 13 || IsVenue(id);
        /// <summary>Sea Life Bay: a tank so big it is never drained, re-stocked or rebuilt (no deep tasks, no gear swaps).</summary>
        public static bool Massive(int id) => id == 18;
        /// <summary>The heist house starts with every room light off.</summary>
        /// <summary>Set while building a night variant of a day location (lights become moonlight).</summary>
        static bool nightMode;

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        static Color H(string h) => Mats.Hex(h);

        public static LocInfo Build(int loc, int seed, Transform root)
        {
            FinishKeep();
            var rng = new System.Random(seed * 31 + loc);
            roomRects.Clear();
            roomLights.Clear();
            roomLamps.Clear();
            var info = new LocInfo { name = Def(loc).name };
            scenery = 0;
            lotClip = null;
            activeSite = 0;
            treeKeepOut.Clear();
            lotOff = Vector3.zero;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            switch (loc)
            {
                case 0: Shop(root, info, rng); info.townFrame = root; break;
                case 14: Lake(root, info, rng); break;
                case 15:
                    nightMode = true;
                    Villa(root, info, rng);
                    nightMode = false;
                    HeistExtras(info);
                    break;
                default:
                    if (InTownSite(loc)) BuildJobInTown(loc, rng, root, info);
                    else BuildSite(loc, rng, root, info);
                    break;
            }
            HideTown();
            DressTanks(loc, info);
            if (IsDayJob(loc)) LoadingZone(root, info, InTownSite(loc) ? SiteLotLocal(loc) : (Rect?)null);
            Debug.Log("[TF] Built location " + loc + " in " + sw.ElapsedMilliseconds + " ms" + (info.town ? " (in town)" : ""));
            info.hoseReels = new[] { TrailerReel(info.van, info.vanYaw, 0), TrailerReel(info.van, info.vanYaw, 1) };
            info.trailerYaw = info.vanYaw;
            if (info.driveArea.width < 1f) info.driveArea = new Rect(info.van.x - 28f, info.van.z - 22f, 56f, 44f);
            float far = 0;
            foreach (var ts in info.tankSlots) far = Mathf.Max(far, Vector3.Distance(ts.pos, info.hoseReels[0]));
            if (loc == 0)
            {
                var pa = info.placeArea;
                foreach (var cx in new[] { pa.min.x, pa.max.x }) foreach (var cz in new[] { pa.min.z, pa.max.z })
                    far = Mathf.Max(far, Vector3.Distance(new Vector3(cx, 0, cz), info.hoseReels[0]));
            }
            info.hoseLen = Mathf.Clamp(far * 1.6f + 10f, 26f, 75f);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if ((r.name.Contains("Lamp") || r.name.Contains("Chandelier")) && r.GetComponentInParent<Scenery>(true) == null)
                    roomLamps.Add(r);
            return info;
        }

        // ------------------------------------------------------------------ shared pieces
        /// <summary>Footprints of every room built this location, so outdoor trees never grow indoors.</summary>
        static readonly List<Rect> roomRects = new List<Rect>();

        static Vector3 lastMin, lastMax;

        static GameObject Room(Transform root, Vector3 min, Vector3 max, RoomStyle st, List<Vector4> openings = null,
            List<Vector4> windows = null)
        {
            lastMin = min;
            lastMax = max;
            roomRects.Add(Rect.MinMaxRect(min.x + lotOff.x - 1.6f, min.z + lotOff.z - 1.6f, max.x + lotOff.x + 1.6f,
                max.z + lotOff.z + 1.6f));
            return EnvArt.Room(root, min, max, st, openings, windows);
        }

        static bool InsideRoom(float x, float z)
        {
            foreach (var r in roomRects) if (r.Contains(new Vector2(x, z))) return true;
            return false;
        }

        /// <param name="hole">root-local x/z rect left open in the lawn (a sunken pond goes there).</param>
        static void Outside(Transform root, Vector3 center, Vector2 size, Color grassA, Color grassB, System.Random rng, bool trees = true,
            bool night = false, Rect? hole = null)
        {
            var mb = new MB();
            var pieces = new List<Bounds>();
            if (hole == null) pieces.Add(new Bounds(center + new Vector3(0, -0.06f, 0), new Vector3(size.x, 0.1f, size.y)));
            else
            {
                var h = hole.Value;
                float x0 = center.x - size.x * 0.5f, x1 = center.x + size.x * 0.5f, z0 = center.z - size.y * 0.5f,
                    z1 = center.z + size.y * 0.5f;
                void Piece(float ax, float bx, float az, float bz)
                {
                    if (bx - ax > 0.001f && bz - az > 0.001f)
                        pieces.Add(new Bounds(new Vector3((ax + bx) * 0.5f, -0.06f, (az + bz) * 0.5f),
                            new Vector3(bx - ax, 0.1f, bz - az)));
                }
                Piece(x0, x1, h.yMax, z1);
                Piece(x0, x1, z0, h.yMin);
                Piece(x0, h.xMin, h.yMin, h.yMax);
                Piece(h.xMax, x1, h.yMin, h.yMax);
            }
            if (lotClip.HasValue)
                for (int i = pieces.Count - 1; i >= 0; i--)
                {
                    var pc = pieces[i];
                    var cr = ClipLot(Rect.MinMaxRect(pc.min.x, pc.min.z, pc.max.x, pc.max.z));
                    if (cr.width < 0.01f || cr.height < 0.01f) { pieces.RemoveAt(i); continue; }
                    pieces[i] = new Bounds(new Vector3(cr.center.x, pc.center.y, cr.center.y), new Vector3(cr.width, pc.size.y, cr.height));
                }
            foreach (var pc in pieces) mb.Box(pc.center, pc.size, new Color32(255, 255, 255, 255));
            var g = Mats.MakeObj("Ground", mb.ToMesh("ground"), Mats.Behind(GrassMat(grassA, grassB), 24), root);
            foreach (var pc in pieces)
            {
                var bc = g.AddComponent<BoxCollider>();
                bc.center = pc.center;
                bc.size = pc.size;
            }
            // road (in town the town's street runs past instead)
            if (!lotClip.HasValue)
            {
                var road = new MB();
                road.Box(center + new Vector3(0, -0.005f, size.y * 0.5f - 3f), new Vector3(size.x, 0.01f, 5f), C("5a5a64"));
                for (float x = -size.x * 0.5f + 1; x < size.x * 0.5f; x += 3f)
                    road.Box(center + new Vector3(x, 0.001f, size.y * 0.5f - 3f), new Vector3(1.4f, 0.01f, 0.15f), C("f0f0e0"));
                EnvArt.Obj("Road", road, root, Vector3.zero, 0, false);
            }
            if (trees)
            {
                for (int i = 0; i < 14; i++)
                {
                    float x = center.x + ((float)rng.NextDouble() - 0.5f) * size.x;
                    float z = center.z + ((float)rng.NextDouble() - 0.5f) * size.y;
                    if (Mathf.Abs(x - center.x) < size.x * 0.32f && Mathf.Abs(z - center.z) < size.y * 0.32f) continue;
                    if (InsideRoom(x, z)) continue;
                    if (z > center.z + size.y * 0.5f - 6f) continue;
                    if (!TreeOk(x, z)) { rng.NextDouble(); continue; }
                    TreeObj(root, Tree(rng, night), new Vector3(x, 0, z), (float)rng.NextDouble() * 360);
                }
            }
        }

        static Material GrassMat(Color grassA, Color grassB)
        {
            if (lotClip.HasValue) { grassA = H("6fc05a"); grassB = H("58a848"); } // on a town lot: the same lawn as all round it
            var tex = Tex.Noisy(grassA, grassB, 6f, 11, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            var m = Mats.Toon(Color.white, tex, false, 0.1f, 0.02f, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            m.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            return m;
        }

        /// <summary>Extra lawn (with a collider) around the lot so the world doesn't end behind the house.</summary>
        static void Ground(Transform root, Rect r, Color grassA, Color grassB)
        {
            r = ClipLot(r);
            if (r.width < 0.05f || r.height < 0.05f) return;
            var mb = new MB();
            mb.Box(new Vector3(r.center.x, -0.06f, r.center.y), new Vector3(r.width, 0.1f, r.height), new Color32(255, 255, 255, 255));
            var g = Mats.MakeObj("GroundX", mb.ToMesh("groundx"), Mats.Behind(GrassMat(grassA, grassB), 24), root);
            g.AddComponent<BoxCollider>();
        }

        /// <summary>A tree in a yard or along a street: a Pandazole broadleaf or pine where the pack is imported,
        /// else a procedural one. Takes exactly one number from `rng` either way (same layout on every peer).</summary>
        public static MB Tree(System.Random rng, bool dark = false)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(r.NextDouble() < 0.22 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, dark, 0.78f);
            if (pk != null) return pk;
            rng = r;
            var mb = new MB();
            float h = 2.2f + (float)rng.NextDouble() * 1.6f;
            mb.Cylinder(Vector3.zero, h * 0.55f, 0.16f, 0.11f, 8, C("7a5234"));
            Color32 leaf = dark ? C("2e5a48") : (rng.NextDouble() < 0.5 ? C("5fb84a") : C("7ac850"));
            mb.Sphere(new Vector3(0, h * 0.62f, 0), new Vector3(1.1f, 0.9f, 1.1f) * (0.8f + (float)rng.NextDouble() * 0.3f), leaf, 7, 10);
            mb.Sphere(new Vector3(0.35f, h * 0.82f, 0.1f), new Vector3(0.7f, 0.6f, 0.7f), Mats.Shade(leaf, 1.12f), 6, 9);
            mb.Sphere(new Vector3(-0.3f, h * 0.75f, -0.2f), new Vector3(0.6f, 0.55f, 0.6f), Mats.Shade(leaf, 0.92f), 6, 9);
            return mb;
        }

        /// <summary>A tree as its own object with a trunk collider (the crown doesn't block anyone).</summary>
        static GameObject TreeObj(Transform root, MB mb, Vector3 pos, float yaw, string name = "Tree")
        {
            var go = EnvArt.Obj(name, mb, root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1f, 0);
            bc.size = new Vector3(0.4f, 2f, 0.4f);
            return go;
        }

        /// <summary>Lawn grass: clumps from the nature pack (lit) or the procedural blades (unlit, so the outline pass
        /// doesn't ink every blade). One number from `rng` either way.</summary>
        static void Tufts(Transform root, string name, System.Random rng, Rect area, int count, Color32 tb, Color32 tt,
            System.Func<float, float, bool> ok)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Lawn(r, area, count / 3, ok);
            if (pk != null) { Mats.MakeObj(name, pk.ToMesh(name), Mats.Vertex, root, false); return; }
            var t = HouseArt.GrassTufts(r, area, count, tb, tt, ok);
            Mats.MakeObj(name, t.ToMesh(name), Mats.Particle(null, false), root, false);
        }

        public static GameObject Van(Transform root, Vector3 pos, float yaw)
        {
            if (Scenic) return null; // scenery: the one real van is wherever its crew parked it
            var go = EnvArt.Obj("Van", VanArt.Build(false), root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1.16f, 0.23f);
            bc.size = new Vector3(2.02f, 2.32f, 5.08f);
            // wheels are their own objects so they can roll and steer (VanDrive)
            int wi = 0;
            foreach (var wz in new[] { VanArt.WheelZF, VanArt.WheelZR })
                foreach (var sd in new[] { -1, 1 })
                {
                    var wm = new MB();
                    VanArt.Wheel(wm, sd);
                    var w = Mats.MakeObj("Wheel" + wi++, wm.ToMesh("vanwheel"), Mats.Vertex, go.transform);
                    w.transform.localPosition = new Vector3(sd * VanArt.WheelX, VanArt.WheelR, wz);
                }
            var it = go.AddComponent<Interact>();
            it.kind = IK.Van;
            VanLettering(go.transform);
            WaterTrailer(root, pos, yaw);
            return go;
        }

        /// <summary>The free field on each side of the van for the shop's name: between two seams, clear of handle, stripes and door track.
        /// (side, z middle, width, y bottom, y top)</summary>
        public static readonly (float side, float z, float w, float y0, float y1)[] VanFields =
            { (1f, 0.43f, 0.94f, 0.92f, 1.86f), (-1f, 0.03f, 1.3f, 0.92f, 1.86f) };

        /// <summary>The name in two lines and what we do below it, each line exactly as wide as the block, the block in the middle of its
        /// field.</summary>
        static void VanLettering(Transform van)
        {
            var lines = new[] { ("BARNABY'S", "1a6a90"), ("BUBBLES", "1a6a90"), ("cleaning · fixing · flipping", "3a4a5a") };
            foreach (var f in VanFields)
            {
                var t = new TextMeshPro[3];
                var cap = new float[3];
                float total = 0, gap = f.w * 0.075f;
                for (int i = 0; i < 3; i++)
                {
                    t[i] = Label(van, lines[i].Item1, Vector3.zero, f.side * 90f, 1f, H(lines[i].Item2));
                    t[i].alignment = TextAlignmentOptions.Capline;
                    cap[i] = FitLine(t[i], f.w);
                    total += cap[i] + (i > 0 ? gap : 0);
                }
                float y = (f.y0 + f.y1 + total) * 0.5f;
                for (int i = 0; i < 3; i++)
                {
                    t[i].transform.localPosition = new Vector3(f.side * 1.012f, y - cap[i] * 0.5f, f.z);
                    y -= cap[i] + gap;
                }
            }
        }

        // ------------------------------------------------------------------ water trailer (hitched behind the van)
        /// <summary>Root-local point where a hose leaves its reel.</summary>
        public static Vector3 TrailerReel(Vector3 vanPos, float vanYaw, int idx) =>
            vanPos + Quaternion.Euler(0, vanYaw, 0) * GearArt.ReelOut(idx);

        static void WaterTrailer(Transform root, Vector3 vanPos, float vanYaw)
        {
            var mb = new MB();
            GearArt.Trailer(mb);
            var tr = EnvArt.Obj("WaterTrailer", mb, root, vanPos, vanYaw, false);
            var bc = tr.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1.2f, GearArt.TrailerZ);
            bc.size = new Vector3(1.9f, 1.8f, 3.0f);
            var hitch = tr.AddComponent<BoxCollider>();
            hitch.center = new Vector3(0, 0.5f, -2.75f);
            hitch.size = new Vector3(0.3f, 0.3f, 1.0f);
            for (int i = 0; i < 2; i++)
            {
                float z = GearArt.TankZ(i);
                string word = i == 0 ? "FRESH" : "SALT";
                Color lc = i == 0 ? H("e8fff4") : H("eaf4ff");
                // the word lies round the barrel, in the field between the two upper bands
                foreach (float s in new[] { 1f, -1f })
                {
                    var t = Label(tr.transform, word, new Vector3(s * 0.672f, 1.65f, z), s * 90f, 1f, lc);
                    t.alignment = TextAlignmentOptions.Capline;
                    FitLine(t, 1.02f, 0.27f);
                    Wrap(t, 0.672f);
                }
                // grab zone (separate from the trailer collider so the aim ray finds it)
                var grab = new GameObject("HoseReel" + i);
                grab.transform.SetParent(tr.transform, false);
                grab.transform.localPosition = new Vector3(GearArt.ReelX + 0.08f, GearArt.ReelY - 0.05f, z);
                grab.layer = Layers.Interact;
                var gc = grab.AddComponent<BoxCollider>();
                gc.size = new Vector3(0.5f, 0.95f, 0.95f);
                var gi = grab.AddComponent<Interact>();
                gi.kind = IK.Hose;
                gi.id = i;
                // the nozzle hanging on its hook while the hose is rolled up
                var nm = new MB();
                GearArt.HangingNozzle(nm, i);
                var nz = Mats.MakeObj("HoseNozzle" + i, nm.ToMesh("hosenozzle" + i), Mats.Vertex, tr.transform);
                nz.transform.localPosition = new Vector3(GearArt.ReelX, GearArt.ReelY, z);
            }
        }

        /// <summary>Text as wide as "width", but its capitals no taller than "maxCap" (metres). Returns the height of the
        /// capitals.</summary>
        static float FitLine(TextMeshPro t, float width, float maxCap = 99f)
        {
            float full = Mathf.Max(0.01f, t.GetPreferredValues(t.text).x), size = t.fontSize * width / full;
            var fi = t.font.faceInfo;
            float cap = fi.capLine / fi.pointSize * fi.scale * 0.1f;
            t.fontSize = Mathf.Min(size, maxCap / Mathf.Max(0.001f, cap));
            return cap * t.fontSize;
        }

        /// <summary>Words stay on their board: as big as planned, but never wider than "width" (the shop's name can be long).</summary>
        public static TextMeshPro FitSign(TextMeshPro t, float width, float size)
        {
            t.fontSize = size * 10f;
            float w = t.GetPreferredValues(t.text).x;
            if (w > width) t.fontSize *= width / w;
            return t;
        }

        /// <summary>Bends a label round an upright cylinder of this radius (its middle stays where it is).</summary>
        static void Wrap(TextMeshPro t, float r)
        {
            t.OnPreRenderText += info =>
            {
                for (int m = 0; m < info.materialCount; m++)
                {
                    var mi = info.meshInfo[m];
                    for (int i = 0; i < mi.vertexCount; i++)
                    {
                        var p = mi.vertices[i];
                        float a = p.x / r;
                        mi.vertices[i] = new Vector3(Mathf.Sin(a) * r, p.y, p.z + r - Mathf.Cos(a) * r);
                    }
                }
            };
            t.ForceMeshUpdate();
        }

        static Material labelMat;
        public static TextMeshPro Label(Transform parent, string text, Vector3 localPos, float yaw, float size, Color col,
            bool glow = false)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0); // TMP reads from behind its +Z
            var t = go.AddComponent<TextMeshPro>();
            t.font = UIKit.Title;
            // one-sided: no mirrored word from behind
            if (labelMat == null)
            {
                labelMat = new Material(t.font.material) { name = "WorldLabel" };
                labelMat.SetFloat("_CullMode", 2f);
            }
            t.fontSharedMaterial = labelMat;
            t.text = text;
            t.fontSize = size * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = col;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(8, 2);
            if (glow) { t.fontMaterial.EnableKeyword("GLOW_ON"); }
            return t;
        }

        static void Station(Transform root, IK kind, MB mb, Vector3 pos, float yaw, string label = null, Color? lc = null)
        {
            var go = EnvArt.Obj(kind.ToString(), mb, root, pos, yaw);
            var it = go.AddComponent<Interact>();
            it.kind = kind;
            go.layer = Layers.Interact;
            if (label != null)
            {
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                Label(go.transform, label, new Vector3(0, b.max.y + 0.25f, 0), 0, 0.22f, lc ?? Color.white);
            }
        }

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

        public static MB TrashBin(Color32 c)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 0.7f, 0.24f, 0.28f, 14, c);
            mb.Cylinder(new Vector3(0, 0.7f, 0), 0.06f, 0.3f, 0.3f, 14, Mats.Shade(c, 0.8f));
            mb.Torus(new Vector3(0, 0.82f, 0), 0.08f, 0.015f, 10, 5, Mats.Shade(c, 0.7f), 0.5f);
            return mb;
        }

        /// <summary>Finds a flat, free patch beside the path in front of the client's door and paints a loading zone
        /// on it (yellow border, corner chevrons, hatching, LOADING ZONE). Every peer finds the same spot: it runs on
        /// the freshly built, identical level geometry before any prop exists.</summary>
        static void LoadingZone(Transform root, LocInfo info, Rect? lot)
        {
            Physics.SyncTransforms();
            var door = info.spawns[0];
            door.y = 0;
            var inward = Quaternion.Euler(0, info.spawnYaw, 0) * Vector3.forward;
            var outward = -inward;
            var right = new Vector3(outward.z, 0, -outward.x);
            // prefer the side the van is on (shorter walk with the boxes)
            var toVan = info.van - door;
            toVan.y = 0;
            float vanSide = Vector3.Dot(toVan, right) >= 0 ? 1f : -1f;
            var half = new Vector3(1.35f, 0.45f, 0.95f);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0, yaw + root.eulerAngles.y, 0);
            float[] outD = { 2.8f, 3.8f, 2.0f, 4.8f, 6.0f };
            float[] sideD = { 2.6f, -2.6f, 3.6f, -3.6f, 1.9f, -1.9f, 4.8f, -4.8f };
            foreach (var d in outD)
                foreach (var so in sideD)
                {
                    var c = door + outward * d + right * (so * vanSide);
                    if (lot.HasValue
                        && !(c.x > lot.Value.xMin + 1.6f && c.x < lot.Value.xMax - 1.6f && c.z > lot.Value.yMin + 1.6f
                            && c.z < lot.Value.yMax - 1.6f))
                        continue;
                    var wc = root.TransformPoint(c);
                    if (!Physics.Raycast(wc + Vector3.up * 1.2f, Vector3.down, out var g0, 2.5f, Layers.World,
                        QueryTriggerInteraction.Ignore))
                        continue;
                    float gy = g0.point.y;
                    if (Mathf.Abs(gy - root.position.y) > 0.4f) continue;
                    if (Physics.CheckBox(new Vector3(wc.x, gy + 0.75f, wc.z), half, rot,
                        Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.PlayerBlock), QueryTriggerInteraction.Ignore))
                        continue;
                    bool ok = true;
                    foreach (var cx in new[] { -1f, 0f, 1f })
                        foreach (var cz in new[] { -1f, 1f })
                        {
                            var cp = new Vector3(wc.x, 0, wc.z) + rot * new Vector3(cx * half.x, 0, cz * half.z);
                            if (!Physics.Raycast(new Vector3(cp.x, gy + 1.2f, cp.z), Vector3.down, out var g, 2f, Layers.World,
                                QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - gy) > 0.08f)
                                ok = false;
                            var lc = root.InverseTransformPoint(cp);
                            foreach (var rr in roomRects)
                                if (lc.x > rr.xMin + 1.6f && lc.x < rr.xMax - 1.6f && lc.z > rr.yMin + 1.6f && lc.z < rr.yMax - 1.6f)
                                    ok = false; // indoors
                        }
                    if (!ok || OverVan(info, c, yaw, half)) continue;
                    c.y = gy - root.position.y;
                    info.hasLoadZone = true;
                    info.loadZone = c;
                    info.loadZoneYaw = yaw;
                    LoadPad(root, c, yaw, new Vector2(half.x, half.z));
                    return;
                }
        }

        /// <summary>True when the zone would overlap the van's parking box (the driven van is not built yet when the
        /// level is, so the physics test above can't see it).</summary>
        static bool OverVan(LocInfo info, Vector3 c, float yaw, Vector3 half)
        {
            var toVan = Quaternion.Inverse(Quaternion.Euler(0, info.vanYaw, 0));
            var zr = Quaternion.Euler(0, yaw, 0);
            for (int ix = -2; ix <= 2; ix++)
                for (int iz = -1; iz <= 1; iz++)
                {
                    var p = toVan * (c + zr * new Vector3(ix * half.x * 0.5f, 0, iz * half.z) - info.van);
                    if (Mathf.Abs(p.x) < 1.5f && Mathf.Abs(p.z) < 3.1f) return true;
                }
            var fromZone = Quaternion.Inverse(zr);
            foreach (var cx in new[] { -1.5f, 1.5f })
                foreach (var cz in new[] { -3.1f, 0f, 3.1f })
                {
                    var p = fromZone * (info.van + Quaternion.Euler(0, info.vanYaw, 0) * new Vector3(cx, 0, cz) - c);
                    if (Mathf.Abs(p.x) < half.x && Mathf.Abs(p.z) < half.z) return true;
                }
            return false;
        }

        static void LoadPad(Transform root, Vector3 c, float yaw, Vector2 half)
        {
            var mb = new MB();
            Color32 yel = C("ffc82e"), dark = C("2c2f38");
            const float lw = 0.09f, y = 0.012f, th = 0.012f;
            // a dark painted bed, the yellow border, then diagonal hatching across it
            mb.Box(new Vector3(0, y - 0.004f, 0), new Vector3(half.x * 2f, th, half.y * 2f), dark);
            mb.Box(new Vector3(0, y, half.y - lw * 0.5f), new Vector3(half.x * 2f, th, lw), yel);
            mb.Box(new Vector3(0, y, -half.y + lw * 0.5f), new Vector3(half.x * 2f, th, lw), yel);
            mb.Box(new Vector3(half.x - lw * 0.5f, y, 0), new Vector3(lw, th, half.y * 2f), yel);
            mb.Box(new Vector3(-half.x + lw * 0.5f, y, 0), new Vector3(lw, th, half.y * 2f), yel);
            float inX = half.x - lw * 1.6f, inZ = half.y - lw * 1.6f;
            for (float x = -inX - inZ * 2f; x < inX + inZ * 2f; x += 0.42f)
            {
                // a 45° stripe from (x, -inZ) to (x + 2 inZ, inZ), clipped to the bed in x
                float x0 = x, z0 = -inZ, x1 = x + 2f * inZ, z1 = inZ;
                if (x0 < -inX) { z0 += (-inX - x0) * (z1 - z0) / (x1 - x0); x0 = -inX; }
                if (x1 > inX) { z1 -= (x1 - inX) * (z1 - z0) / (x1 - x); x1 = inX; }
                if (x1 - x0 < 0.05f) continue;
                var mid = new Vector3((x0 + x1) * 0.5f, y + 0.001f, (z0 + z1) * 0.5f);
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
                float ang = Mathf.Atan2(x1 - x0, z1 - z0) * Mathf.Rad2Deg;
                mb.Push(Matrix4x4.TRS(mid, Quaternion.Euler(0, ang, 0), Vector3.one));
                mb.Box(Vector3.zero, new Vector3(0.07f, th, len), Mats.Shade(yel, 0.86f));
                mb.Pop();
            }
            var go = EnvArt.Obj("LoadingZone", mb, root, c, yaw, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the words along the edge nearest the house, read by someone walking out of the door
            var lbl = Label(root, "LOADING ZONE", c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.03f, -half.y - 0.22f), yaw, 0.2f,
                H("ffc82e"));
            lbl.transform.localRotation = Quaternion.Euler(90, yaw, 0);
        }

        static void Spawns(LocInfo info, Vector3 at, float yaw)
        {
            info.spawnYaw = yaw;
            var right = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward;
            // host stands at the centre (in front of the door), others fan out beside them
            float[] side = { 0f, 0.9f, -0.9f, 1.8f };
            for (int i = 0; i < 4; i++) info.spawns[i] = at + right * side[i];
        }

        /// <param name="doorX">x of the front door (the wall-0 opening offset; rooms are centred on x = 0).</param>
        static void HouseFront(Transform root, LocInfo info, System.Random rng, float roomD, Color grassA, Color grassB, bool night = false,
            float doorX = 0, int yard = 0)
        {
            var hmin = lastMin;
            var hmax = lastMax;
            if (Scenic) night = false;
            if (nightMode)
            {
                night = true;
                grassA = H("2e5040");
                grassB = H("264636");
            }
            Outside(root, new Vector3(0, 0, roomD * 0.5f + 6f), new Vector2(46, 18 + roomD), grassA, grassB, rng, true, night);
            float vanX = doorX > 1.5f ? doorX - 4.6f : -3.2f;
            info.van = new Vector3(vanX, 0, roomD * 0.5f + 5.5f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            // the crew arrives on the path in front of the door, looking straight at it
            Spawns(info, new Vector3(doorX, 0.05f, roomD * 0.5f + 2.6f), 180);
            // trash next to the van: dump junk on the way out
            info.trashPos = new Vector3(vanX - 2.6f, 0, roomD * 0.5f + 3.6f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            float lawnZ0 = roomD * 0.5f + 6f - (9f + roomD * 0.5f), lawnZ1 = roomD * 0.5f + 6f + (9f + roomD * 0.5f);
            Yard(root, info, rng, hmin, hmax, Rect.MinMaxRect(-23, lawnZ0, 23, lawnZ1), roomD + 12f, grassA, grassB, night, doorX, yard);
        }

        /// <summary>Kerb appeal: sidewalks, a path, a driveway, hedges, street lights and the neighbours across the road.</summary>
        /// <param name="yard">0 residential, 1 commercial, 2 rural, 3 coastal (the sea across the road)</param>
        static void Yard(Transform root, LocInfo info, System.Random rng, Vector3 hmin, Vector3 hmax, Rect lawn, float roadZ, Color grassA,
            Color grassB, bool night, float doorX, int yard)
        {
            var r = new System.Random(rng.Next());
            const float L = 40f;
            bool tm = lotClip.HasValue; // on a town lot: the town's street, sidewalks and neighbours are already there
            float front = hmax.z + 0.16f, walk0 = tm ? roadZ - RoadNet.Clear : roadZ - 4.3f, far1 = roadZ + 4.3f, back = hmin.z - 14f;
            info.driveArea = Rect.MinMaxRect(-L + 2f, back + 2f, L - 2f, roadZ + 3.2f);
            float farEnd = yard == 3 ? far1 + 0.4f : roadZ + 30f;
            // the world goes on past the lot: lawn either side, behind the house and across the road
            Ground(root, Rect.MinMaxRect(-L, back, lawn.xMin, lawn.yMax), grassA, grassB);
            Ground(root, Rect.MinMaxRect(lawn.xMax, back, L, lawn.yMax), grassA, grassB);
            Ground(root, Rect.MinMaxRect(lawn.xMin, back, lawn.xMax, lawn.yMin), grassA, grassB);
            Ground(root, Rect.MinMaxRect(-L, lawn.yMax, L, farEnd), grassA, grassB);
            var mb = new MB();
            Color32 conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"), pave = C("d2cab8");
            if (!tm) foreach (var x0 in new[] { -L, lawn.xMax })
            {
                float x1 = x0 < 0 ? lawn.xMin : L;
                mb.Box(new Vector3((x0 + x1) * 0.5f, -0.005f, roadZ), new Vector3(x1 - x0, 0.01f, 5f), C("5a5a64"));
                for (float x = x0 + 1f; x < x1 - 0.7f; x += 3f)
                    mb.Box(new Vector3(x, 0.001f, roadZ), new Vector3(1.4f, 0.01f, 0.15f), C("f0f0e0"));
            }
            if (!tm) foreach (var sg in new[] { -1f, 1f })
            {
                float zc = roadZ + sg * 3.46f, zk = roadZ + sg * 2.55f;
                mb.Box(new Vector3(0, 0.012f, zc), new Vector3(2 * L, 0.045f, 1.68f), conc);
                for (float x = -L + 0.8f; x < L; x += 1.6f) mb.Box(new Vector3(x, 0.036f, zc), new Vector3(0.025f, 0.004f, 1.68f), joint);
                mb.Box(new Vector3(0, 0.025f, zk), new Vector3(2 * L, 0.09f, 0.14f), curb);
            }
            // driveway under the van and trailer, out to the road
            float vx = info.van.x, vz = info.van.z;
            mb.Box(new Vector3(vx - 2.4f, 0.004f, vz), new Vector3(10.2f, 0.03f, 3.0f), C("b8b4ac"));
            if (walk0 - vz - 1.5f > 0.1f)
                mb.Box(new Vector3(vx, 0.004f, (vz + 1.5f + walk0) * 0.5f), new Vector3(2.8f, 0.03f, walk0 - vz - 1.5f), C("b8b4ac"));
            for (float x = vx - 7.3f; x < vx + 2.6f; x += 2.0f) mb.Box(new Vector3(x, 0.02f, vz), new Vector3(0.025f, 0.004f, 3.0f), joint);
            // stepping-stone path from the door to the sidewalk
            for (float z = front + 0.7f; z < walk0 - 0.25f; z += 0.62f)
                for (int k = -1; k <= 1; k += 2)
                {
                    mb.Push(new Vector3(doorX + k * 0.31f + ((float)r.NextDouble() - 0.5f) * 0.06f, 0.008f, z),
                        Quaternion.Euler(0, ((float)r.NextDouble() - 0.5f) * 8f, 0));
                    mb.Box(Vector3.zero, new Vector3(0.56f, 0.04f, 0.52f), Mats.Shade(pave, 0.9f + (float)r.NextDouble() * 0.15f));
                    mb.Pop();
                }
            if (yard <= 1)
            {
                Color32 leaf = yard == 0 ? C("4a8a3a") : C("3a7a3a");
                float gap = yard == 0 ? 1.05f : 1.75f, hz = front + 0.42f;
                foreach (var (x0, x1) in new[] { (hmin.x + 0.25f, doorX - gap), (doorX + gap, hmax.x - 0.25f) })
                {
                    if (x1 - x0 < 0.8f) continue;
                    EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, yard == 0 ? 0.62f : 0.5f, 0.55f, r, leaf), root,
                        new Vector3((x0 + x1) * 0.5f, 0, hz), 0, false, HouseArt.HedgeMat);
                    if (yard == 0) HouseArt.Flowers(mb, new Vector3((x0 + x1) * 0.5f, 0, hz + 0.5f), x1 - x0 - 0.2f, 0.3f, r);
                }
            }
            if (yard == 0)
            {
                Color32[] boxes = { C("2a4a8a"), C("c83a2a"), C("2a2a30"), C("3a6a3a"), C("f4f0e8") };
                EnvArt.Obj("Mailbox", HouseArt.Mailbox(boxes[r.Next(boxes.Length)]), root, new Vector3(doorX + 1.0f, 0, walk0 - 0.4f), 0,
                    false);
                EnvArt.Obj("Gnome", Gnome(r), root, new Vector3(doorX - 1.5f, 0, front + 1.5f), 160f, false);
            }
            if (yard == 1)
            {
                foreach (var k in new[] { -1.35f, 1.35f })
                    EnvArt.Obj("Planter", HouseArt.Planter(r, C("5a6a78")), root, new Vector3(doorX + k, 0, front + 0.8f), 0, false);
                EnvArt.Obj("Bench", HouseArt.Bench(C("b08050")), root, new Vector3(doorX + 2.4f, 0, front + 3.2f), -90);
            }
            if (yard == 0 || yard >= 2)
                foreach (var fx in new[] { -13.5f, 13.5f })
                {
                    if (Mathf.Abs(fx) < Mathf.Max(Mathf.Abs(hmin.x), Mathf.Abs(hmax.x)) + 0.6f) continue;
                    float z0 = front - 0.4f, z1 = walk0 - 0.3f;
                    var f = yard == 0 ? PicketFence(z1 - z0, C("f4f0e8")) : HouseArt.RailFence(z1 - z0, C("9a7a5a"));
                    EnvArt.Obj("Fence", f, root, new Vector3(fx, 0, (z0 + z1) * 0.5f), 90);
                }
            // street lights along both sidewalks (lit after dark)
            if (yard != 2 && !tm)
            {
                for (float x = -L + 6f; x < L - 4f; x += 12.5f)
                {
                    float xx = x + ((float)r.NextDouble() - 0.5f) * 1.5f;
                    if (Mathf.Abs(xx - doorX) < 1.8f || Mathf.Abs(xx - vx) < 2.2f) xx += 3.4f;
                    EnvArt.Obj("Streetlight", HouseArt.StreetLight(night), root, new Vector3(xx, 0, walk0 + 0.3f), 0, false);
                    if (night && Mathf.Abs(xx) < 17f) StreetGlow(root, new Vector3(xx, 3.9f, walk0 + 1.3f));
                }
                if (yard != 3) for (float x = -L + 12f; x < L - 4f; x += 12.5f)
                    EnvArt.Obj("Streetlight", HouseArt.StreetLight(night), root, new Vector3(x, 0, far1 - 0.3f), 180, false);
            }
            // across the road
            if (tm) { }
            else if (yard <= 1)
            {
                Color32 leaf = C("4a8a3a");
                for (int i = 0; i < 6; i++)
                {
                    float x = -32f + i * 12.8f + ((float)r.NextDouble() - 0.5f) * 2f, z = far1 + 4.5f + (float)r.NextDouble() * 1.5f;
                    EnvArt.Obj("Neighbor", HouseArt.NeighborHouse(r, night, out float ndx), root, new Vector3(x, 0, z), 180);
                    float dx = x - ndx;
                    for (float pz = far1 + 0.35f; pz < z - 0.85f; pz += 0.62f)
                        mb.Box(new Vector3(dx, 0.008f, pz), new Vector3(1.0f, 0.04f, 0.5f),
                            Mats.Shade(pave, 0.92f + (float)r.NextDouble() * 0.1f));
                    foreach (var k in new[] { -1f, 1f })
                        EnvArt.Obj("Hedge", HouseArt.Hedge(2.0f, 0.55f, 0.5f, r, leaf), root, new Vector3(dx + k * 1.9f, 0, z - 0.5f), 0,
                            false, HouseArt.HedgeMat);
                    for (int t = 0; t < 2; t++)
                        TreeObj(root, Tree(r, night),
                            new Vector3(x + ((float)r.NextDouble() - 0.5f) * 9f, 0, z + 9f + (float)r.NextDouble() * 8f),
                            (float)r.NextDouble() * 360);
                }
            }
            else if (yard == 2)
            {
                var crops = new MB();
                for (int row = 0; row < 9; row++)
                {
                    float z = far1 + 1.8f + row * 1.3f;
                    crops.Box(new Vector3(0, 0.0f, z), new Vector3(2 * L - 4, 0.06f, 0.75f), C("6a4a30"));
                    for (float x = -L + 2.5f; x < L - 2.5f; x += 0.9f)
                        crops.Box(new Vector3(x + (row % 2) * 0.45f, 0.17f, z), new Vector3(0.32f, 0.3f, 0.32f),
                            Mats.Shade(C("6ab840"), 0.85f + (float)r.NextDouble() * 0.3f));
                }
                EnvArt.Obj("Crops", crops, root, Vector3.zero, 0, false);
                EnvArt.Obj("FieldFence", HouseArt.RailFence(2 * L - 2, C("9a7a5a")), root, new Vector3(0, 0, far1 + 0.6f), 0);
                var silo = new MB();
                silo.Cylinder(Vector3.zero, 9f, 2.0f, 2.0f, 20, C("c8ccd0"));
                silo.Sphere(new Vector3(0, 9f, 0), new Vector3(2.0f, 1.3f, 2.0f), C("a8acb0"), 8, 20);
                for (int k = 1; k < 9; k++) silo.Torus(new Vector3(0, k, 0), 2.01f, 0.03f, 24, 3, C("9aa0a8"));
                EnvArt.Obj("Silo", silo, root, new Vector3(22f, 0, far1 + 19f), 0);
                EnvArt.Obj("Silo", silo, root, new Vector3(27f, 0, far1 + 21f), 0);
                foreach (var hp in new[] { new Vector3(-10.5f, 0, front + 3f), new Vector3(-11.2f, 0, front + 4.4f),
                    new Vector3(10.8f, 0, front + 2.6f) })
                    EnvArt.Obj("Hay", HouseArt.HayBale(), root, hp, (float)r.NextDouble() * 360f);
            }
            else
            {
                var beach = new MB();
                beach.Box(new Vector3(0, -0.2f, far1 + 3.2f), new Vector3(2 * L, 0.42f, 5.6f), night ? C("8a8068") : C("e0d0a0"));
                for (int i = 0; i < 40; i++)
                {
                    float x = -L + (float)r.NextDouble() * 2 * L, s = 0.3f + (float)r.NextDouble() * 0.7f;
                    beach.Sphere(new Vector3(x, 0, far1 + 5.8f + (float)r.NextDouble() * 0.6f), new Vector3(s * 1.3f, s * 0.8f, s),
                        Mats.Shade(C("5a5a60"), 0.8f + (float)r.NextDouble() * 0.4f), 4, 6);
                }
                EnvArt.Obj("Beach", beach, root, Vector3.zero, 0, false);
                var sea = new MB();
                sea.Box(new Vector3(0, -0.4f, far1 + 66f), new Vector3(240f, 0.1f, 120f), night ? C("16304a") : C("2a6a8a"));
                Mats.MakeObj("Sea", sea.ToMesh("sea"), Mats.Toon(Color.white, null, false, 0.15f, 0.5f, "sea"), root, false);
            }
            // trees in the extra lawn around the lot
            for (int i = 0; i < 18; i++)
            {
                float x = ((float)r.NextDouble() * 2 - 1) * (L - 2), z = back + 2 + (float)r.NextDouble() * (walk0 - back - 4);
                if (x > lawn.xMin + 1 && x < lawn.xMax - 1 && z > lawn.yMin) continue;
                if (InsideRoom(x, z)) continue;
                if (!TreeOk(x, z)) { r.NextDouble(); continue; }
                TreeObj(root, Tree(r, night), new Vector3(x, 0, z), (float)r.NextDouble() * 360);
            }
            EnvArt.Obj("Yard", mb, root, Vector3.zero, 0, false);
            // grass tufts on the front lawn (off the path, driveway and beds)
            // unlit (the outline pass would ink every thin blade black), coloured like the sunlit lawn
            Color32 tb = Mats.Shade((Color32)grassB, night ? 0.9f : 1.05f), tt = Mats.Shade((Color32)grassA, night ? 1.1f : 1.38f);
            float tx = tm ? Mathf.Min(-lotClip.Value.xMin, lotClip.Value.xMax) - 0.4f : 22f;
            Tufts(root, "Tufts", r, Rect.MinMaxRect(-tx, front, tx, walk0 - 0.1f), 900, tb, tt, (x, z) =>
                Mathf.Abs(x - doorX) > 0.85f && !(x > vx - 7.6f && x < vx + 2.8f && Mathf.Abs(z - vz) < 1.7f)
                    && !(Mathf.Abs(x - vx) < 1.6f && z > vz)
                    && !(z < front + 1.1f && x > hmin.x - 0.4f && x < hmax.x + 0.4f) && !InsideRoom(x, z)
                    || (z > front + 1.1f && Mathf.Abs(x) > 14f));
            if (yard != 3 && !tm)
            {
                Tufts(root, "Tufts2", r, Rect.MinMaxRect(-L, far1 + 0.3f, L, far1 + 4f), 260, tb, tt, (x, z) => true);
            }
        }

        /// <summary>A shop sign on a facade (board + text, optional neon glow).</summary>
        static void FacadeSign(Transform root, string text, Vector3 pos, Vector2 size, Color32 bg, Color32 edge, Color textC,
            float textSize, bool glow = false)
        {
            var mb = new MB();
            mb.RoundBox(Vector3.zero, new Vector3(size.x, size.y, 0.08f), 0.03f, bg, 1);
            mb.Box(new Vector3(0, 0, -0.01f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.06f), edge);
            var go = EnvArt.Obj("FacadeSign", mb, root, pos, 0, false);
            Label(go.transform, text, new Vector3(0, 0, 0.045f), 0, textSize, textC, glow);
        }

        static void StreetGlow(Transform root, Vector3 pos)
        {
            if (Scenic) return;
            var go = new GameObject("StreetGlow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = H("ffd8a0");
            l.range = 11f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
        }

        static void Lights(Color sun, float intensity, Vector3 euler, Color sky, Color ground, Color top, Color hor, Color bot,
            float clouds = 0.5f, float stars = 0f)
        {
            if (Scenic) return;
            if (nightMode)
            {
                sun = H("7a8ad0");
                intensity = 0.5f;
                euler = new Vector3(30, 210, 0);
                sky = H("4a5684");
                ground = H("1e2234");
                top = H("060a18");
                hor = H("2a365c");
                bot = H("0a0c16");
                clouds = 0.25f;
                stars = 1f;
            }
            Boot.SetLighting(sun, intensity, euler, sky, ground);
            Boot.SetSky(top, hor, bot, clouds, stars);
        }

        static void PointLight(Transform root, Vector3 pos, Color c, float range, float intensity)
        {
            if (Scenic) return;
            var go = new GameObject("PointLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            roomLights.Add((l, intensity));
        }

        // ------------------------------------------------------------------ room lights + light switch
        static readonly List<(Light l, float on)> roomLights = new List<(Light, float)>();
        static readonly List<Renderer> roomLamps = new List<Renderer>();
        static float lightsK = 1f, lightsTarget = 1f;
        static readonly MaterialPropertyBlock lampMpb = new MaterialPropertyBlock();
        static readonly int _GlowStrength = Shader.PropertyToID("_GlowStrength");

        /// <summary>A wall switch for the room lights: off, the room goes dim and the tank LEDs carry the scene.</summary>
        static void LightSwitch(Transform root, Vector3 pos, float yaw)
        {
            if (Scenic) return;
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0, 0.008f), new Vector3(0.09f, 0.13f, 0.016f), 0.006f, C("f4f0e8"));
            mb.RoundBox(new Vector3(0, 0, 0.02f), new Vector3(0.032f, 0.055f, 0.014f), 0.006f, C("e0d8cc"));
            mb.Box(new Vector3(0, -0.045f, 0.017f), new Vector3(0.012f, 0.006f, 0.002f), G("ffd040"));
            Station(root, IK.LightSwitch, mb, pos, yaw);
        }

        /// <summary>Switch every room light of the loaded location (and the bulbs in the lamp models).</summary>
        public static void SetRoomLights(bool on, bool instant)
        {
            lightsTarget = on ? 1f : 0f;
            if (instant) lightsK = lightsTarget;
            if (instant) ApplyLights();
        }

        /// <summary>Called every frame by World: fades the room lights after a switch flick.</summary>
        public static void TickLights(float dt)
        {
            if (Mathf.Approximately(lightsK, lightsTarget)) return;
            // a quick flicker on the way up, like a fluorescent tube catching
            lightsK = Mathf.MoveTowards(lightsK, lightsTarget, dt * (lightsTarget > lightsK ? 3f : 6f));
            ApplyLights();
        }

        static void ApplyLights()
        {
            float k = lightsK;
            if (lightsTarget > 0.5f && k < 0.98f && Mathf.Sin(Time.time * 60f) > 0.3f) k *= 0.35f;
            roomLights.RemoveAll(x => x.l == null);
            foreach (var (l, on) in roomLights) l.intensity = on * Mathf.Lerp(0.04f, 1f, k);
            roomLamps.RemoveAll(r => r == null);
            foreach (var r in roomLamps)
            {
                r.GetPropertyBlock(lampMpb);
                lampMpb.SetFloat(_GlowStrength, Mathf.Lerp(0.1f, 2.5f, k));
                r.SetPropertyBlock(lampMpb);
            }
            int loc = World.I != null ? World.I.locId : -1;
            // a dark house: just the moon through the windows and the tank LEDs
            if (loc == Jobs.HeistLoc) Boot.SetDim(Mathf.Lerp(0.22f, 1f, k));
            else if (!IsNight(loc)) Boot.SetDim(Mathf.Lerp(0f, 1f, k));      // (out on the lake the moon stays up)
        }

        // ------------------------------------------------------------------ 14: Moon Lake (night job: poaching)
        static void Lake(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("7a8ad0"), 0.5f, new Vector3(24, 21, 0), H("44507c"), H("1a1e2e"), H("050916"), H("26325a"), H("090b15"), 0.2f, 1f);
            const float A = 66f, B = 46f, wy = 0.05f;
            var lc = new Vector3(0, 0, 4f - B); // (the dock's shore stays where the car park is)
            info.lakeCenter = lc;
            info.lakeA = A;
            info.lakeB = B;
            info.lakeY = wy;
            Outside(root, new Vector3(0, 0, -51f), new Vector2(230, 170), H("2a4a3a"), H("223f30"), rng, false, true);
            // the water: an ellipse of dark glassy water, a rim of mud, the moon's path across it
            {
                var m = new Mesh { name = "LakeWater" };
                // deep and dark in the middle, a paler shallow along the shore
                const int n = 120;
                float[] rk = { 0.45f, 0.86f, 0.965f, 1f };
                Color32[] rc = { C("0f1f3a"), C("142a4c"), C("234a62"), C("37606a") };
                var v = new List<Vector3> { Vector3.zero };
                var col = new List<Color32> { C("0b1830") };
                var tri = new List<int>();
                for (int k = 0; k < rk.Length; k++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2 / n;
                        v.Add(new Vector3(Mathf.Cos(a) * A * rk[k], 0, Mathf.Sin(a) * B * rk[k]));
                        col.Add(rc[k]);
                    }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    tri.AddRange(new[] { 0, 1 + j, 1 + i });
                    for (int k = 1; k < rk.Length; k++)
                    {
                        int p = 1 + (k - 1) * n, q = 1 + k * n;
                        tri.AddRange(new[] { p + i, p + j, q + i, q + i, p + j, q + j });
                    }
                }
                m.SetVertices(v);
                m.SetTriangles(tri, 0);
                m.SetColors(col);
                m.RecalculateNormals();
                m.RecalculateBounds();
                var wgo = Mats.MakeObj("LakeWater", m, Mats.Toon(Color.white, null, false, 0.12f, 0.5f, "lakewater"), root, false);
                wgo.transform.localPosition = lc + Vector3.up * wy;
                var rim = new MB();
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                    Vector3 P(float a, float k) => lc + new Vector3(Mathf.Cos(a) * A * k, wy * 0.6f, Mathf.Sin(a) * B * k);
                    rim.QuadFace(P(a0, 1.0f), P(a1, 1.0f), P(a1, 1.07f), P(a0, 1.07f), C("3a3226"), true);
                }
                EnvArt.Obj("LakeRim", rim, root, Vector3.zero, 0, false);
                // the moon's reflection (the moon itself is in the sky, where the light comes from)
                var path = new Mesh { name = "MoonPath" };
                var pv = new List<Vector3>();
                var pc = new List<Color32>();
                var pt = new List<int>();
                for (int i = 0; i <= 12; i++)
                {
                    float k = i / 12f, z = Mathf.Lerp(-B * 0.95f, B * 0.6f, k), x = Mathf.Lerp(-24f, 0.5f, k),
                        w = Mathf.Lerp(2.6f, 7.5f, k);
                    pv.Add(new Vector3(x - w, 0, z));
                    pv.Add(new Vector3(x + w, 0, z));
                    byte al = (byte)(70 * Mathf.Sin(k * Mathf.PI));
                    pc.Add(new Color32(220, 228, 255, 0));
                    pc.Add(new Color32(220, 228, 255, 0));
                    pc[pc.Count - 2] = new Color32(220, 228, 255, al);
                    pc[pc.Count - 1] = new Color32(220, 228, 255, al);
                    if (i > 0) { int b = pv.Count - 4; pt.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
                }
                path.SetVertices(pv);
                path.SetColors(pc);
                path.SetTriangles(pt, 0);
                path.RecalculateBounds();
                var pgo = Mats.MakeObj("MoonPath", path, Mats.Particle(null, true), root, false);
                pgo.transform.localPosition = lc + Vector3.up * (wy + 0.01f);
            }
            Islands(root, info, rng, lc);
            // invisible shore: nobody walks into the lake (the dock gap is fenced along its sides)
            {
                foreach (var sx in new[] { -1f, 1f })
                {
                    var g = new GameObject("ShoreDock");
                    g.transform.SetParent(root, false);
                    g.transform.localPosition = new Vector3(4f + sx * 3.1f, 1f, lc.z + B * 1.005f);
                    g.AddComponent<BoxCollider>().size = new Vector3(4f, 2f, 0.3f);
                }
                int segs = 110;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * Mathf.PI * 2 / segs, a1 = (i + 1) * Mathf.PI * 2 / segs;
                    var p0 = lc + new Vector3(Mathf.Cos(a0) * A * 1.02f, 0, Mathf.Sin(a0) * B * 1.02f);
                    var p1 = lc + new Vector3(Mathf.Cos(a1) * A * 1.02f, 0, Mathf.Sin(a1) * B * 1.02f);
                    var mid = (p0 + p1) * 0.5f;
                    if (Mathf.Abs(mid.x - 4f) < 2.2f && mid.z > lc.z) continue; // the dock
                    var go = new GameObject("Shore" + i);
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = mid + Vector3.up * 1f;
                    go.transform.localRotation = Quaternion.LookRotation(p1 - p0);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.3f, 2f, (p1 - p0).magnitude + 0.2f);
                }
            }
            // the dock, with two jet boats moored beside it
            {
                float dx = 4f, z0 = lc.z + B + 1.6f, z1 = lc.z + B - 10.5f;
                var dk = new MB();
                for (float z = z1; z < z0; z += 0.32f)
                    dk.Box(new Vector3(dx, 0.28f, z + 0.15f), new Vector3(2.0f, 0.06f, 0.28f), (int)(z * 3.1f) % 2 == 0 ? C("6a5236")
                        : C("5e482e"));
                for (float z = z1 + 0.2f; z < z0; z += 2f) foreach (var sx in new[] { -0.95f, 0.95f })
                    dk.Cylinder(new Vector3(dx + sx, -0.4f, z), 0.7f, 0.08f, 0.08f, 8, C("4a3a26"));
                dk.Box(new Vector3(dx, 0.14f, (z0 + z1) * 0.5f), new Vector3(2.0f, 0.22f, z0 - z1), C("3e3020"));
                EnvArt.Obj("Dock", dk, root, Vector3.zero, 0, true);
                info.dock = new Bounds(new Vector3(dx, 0.3f, (z0 + z1) * 0.5f), new Vector3(2.0f, 0.6f, z0 - z1));
                foreach (var sx in new[] { -1.1f, 1.1f })
                {
                    var rail = new GameObject("DockEdge");
                    rail.transform.SetParent(root, false);
                    rail.transform.localPosition = new Vector3(dx + sx, 1f, (z0 + z1) * 0.5f - 0.6f);
                    var bc = rail.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.12f, 2f, z0 - z1 - 1.2f);
                }
                var endc = new GameObject("DockEnd");
                endc.transform.SetParent(root, false);
                endc.transform.localPosition = new Vector3(dx, 1f, z1 - 0.08f);
                endc.AddComponent<BoxCollider>().size = new Vector3(2.2f, 2f, 0.12f);
                // lamp post at the land end
                var lamp = new MB();
                lamp.Cylinder(Vector3.zero, 2.6f, 0.05f, 0.05f, 8, C("2a2a30"));
                lamp.Box(new Vector3(0, 2.6f, 0.15f), new Vector3(0.08f, 0.06f, 0.4f), C("2a2a30"));
                lamp.Sphere(new Vector3(0, 2.5f, 0.34f), 0.1f, Mats.Glow(C("ffd890")), 6, 8);
                EnvArt.Obj("DockLamp", lamp, root, new Vector3(dx + 1.2f, 0, z0 - 0.6f), 0);
                PointLight(root, new Vector3(dx + 1.2f, 2.3f, z0 - 0.3f), H("ffc878"), 9, 1.3f);
                // one jet boat for each of the crew
                foreach (var bz in new[] { z1 + 1.8f, z1 + 5.8f })
                    foreach (var sx in new[] { -2.3f, 2.3f })
                    {
                        info.boatPos.Add(new Vector3(dx + sx, wy, bz));
                        info.boatYaw.Add(180);
                    }
                // a beacon at the dock's end: the way home from anywhere on the lake
                var mast = new MB();
                for (int i = 0; i < 6; i++)
                    mast.Cylinder(new Vector3(0, 0.3f + i * 0.75f, 0), 0.75f, 0.09f - i * 0.006f, 0.084f - i * 0.006f, 10,
                        i % 2 == 0 ? C("c8402e")
                            : C("e8e2d0"));
                mast.Cylinder(new Vector3(0, 4.8f, 0), 0.06f, 0.2f, 0.2f, 12, C("2a2a30"));
                mast.Sphere(new Vector3(0, 5.05f, 0), 0.2f, Mats.Glow(C("ffd070")), 8, 12);
                mast.Cone(new Vector3(0, 5.22f, 0), 0.2f, 0.24f, 12, C("2a2a30"));
                EnvArt.Obj("Beacon", mast, root, new Vector3(dx - 0.82f, 0, z1 + 0.2f), 0, false);
                PointLight(root, new Vector3(dx - 0.82f, 4.7f, z1 + 0.2f), H("ffc878"), 12, 1.1f);
                // the sign stands beside the dock, angled to the path from the car park
                var signAt = new Vector3(dx + 3.6f, 0, z0 + 1.2f);
                float signYaw = -25f;
                var sign = new MB();
                sign.Box(new Vector3(0, 1.85f, 0), new Vector3(1.9f, 1.0f, 0.06f), C("3a5a2a"));
                sign.Box(new Vector3(0, 1.85f, 0.0f), new Vector3(1.98f, 1.08f, 0.04f), C("e8e0c0"));
                sign.Cylinder(new Vector3(-0.7f, 0, -0.06f), 1.4f, 0.05f, 0.05f, 6, C("4a3a26"));
                sign.Cylinder(new Vector3(0.7f, 0, -0.06f), 1.4f, 0.05f, 0.05f, 6, C("4a3a26"));
                EnvArt.Obj("NoFishing", sign, root, signAt, signYaw);
                Label(root, "NO FISHING\n<size=45%>MOON LAKE NATURE RESERVE\nby order of the Park Ranger</size>",
                    signAt + Quaternion.Euler(0, signYaw, 0) * new Vector3(0, 1.87f, 0.045f), signYaw, 0.26f, H("f4f0e0"));
            }
            // the ranger station on the far shore, a light in its window
            {
                var hut = new MB();
                var hc = lc + new Vector3(6f, 0, -B - 4.5f);
                hut.Box(new Vector3(0, 1.3f, 0), new Vector3(4.2f, 2.6f, 3.2f), C("6a5a3a"));
                hut.Box(new Vector3(0, 2.75f, 0), new Vector3(4.8f, 0.3f, 3.8f), C("3a4a2a"));
                hut.Box(new Vector3(-0.9f, 1.5f, 1.61f), new Vector3(0.9f, 0.7f, 0.04f), Mats.Glow(C("ffd888")));
                hut.Box(new Vector3(0.9f, 1.0f, 1.61f), new Vector3(0.8f, 1.9f, 0.04f), C("4a3a24"));
                hut.Cylinder(new Vector3(2.6f, 0, 1.2f), 5f, 0.04f, 0.04f, 6, C("c0c0c0"));
                hut.Box(new Vector3(2.95f, 4.6f, 1.2f), new Vector3(0.7f, 0.45f, 0.02f), C("3a7a3a"));
                EnvArt.Obj("RangerStation", hut, root, hc, 0);
                PointLight(root, hc + new Vector3(-0.9f, 1.6f, 2.4f), H("ffc070"), 6, 1.0f);
                Label(root, "RANGER STATION", hc + new Vector3(0, 3.3f, 1.95f), 180, 0.45f, H("e8f0c0"));
            }
            // trees and reeds all round the shore
            // (a dozen different trees, planted many times over: the forest is thick along the shore and thins out behind)
            var wood = new Mesh[12];
            for (int i = 0; i < wood.Length; i++) wood[i] = Tree(rng, true).ToMesh("laketree");
            for (int i = 0; i < 230; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, off = 4f + Mathf.Pow((float)rng.NextDouble(), 1.7f) * 34f;
                float x = lc.x + Mathf.Cos(a) * (A + off), z = lc.z + Mathf.Sin(a) * (B + off), yaw = (float)rng.NextDouble() * 360f,
                    s = 0.85f + (float)rng.NextDouble() * 0.5f;
                int which = rng.Next(wood.Length);
                if (z > lc.z + B - 4f && x > -13f && x < 13f) continue; // the parking spot and the dock path
                if (z > 26f || Mathf.Abs(x) > 112f) continue; // the road, the world's edge
                if (z < lc.z - B && Mathf.Abs(x - 6f) < 6f && z > lc.z - B - 9f) continue; // the ranger station
                Planted(root, wood[which], new Vector3(x, 0, z), yaw, s);
            }
            var reeds = new Mesh[6];
            for (int i = 0; i < reeds.Length; i++)
            {
                var rm = new MB();
                for (int k = 0; k < 3; k++)
                {
                    rm.Add(Reeds(rng), new Vector3(((float)rng.NextDouble() - 0.5f) * 1.3f, 0, ((float)rng.NextDouble() - 0.5f) * 0.7f),
                        (float)rng.NextDouble() * 360f);
                }
                reeds[i] = rm.ToMesh("reeds");
            }
            void ReedAt(Vector3 at, float s)
            {
                var o = Mats.MakeObj("Reeds", reeds[rng.Next(reeds.Length)], Mats.Vertex, root);
                o.transform.localPosition = at;
                o.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                o.transform.localScale = Vector3.one * s;
            }
            for (int i = 0; i < 80; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, k = 0.985f + (float)rng.NextDouble() * 0.055f;
                var at = lc + new Vector3(Mathf.Cos(a) * A * k, 0, Mathf.Sin(a) * B * k);
                if (Mathf.Abs(at.x - 4f) < 5f && at.z > lc.z) continue;
                ReedAt(at, 1f + (float)rng.NextDouble() * 0.6f);
            }
            foreach (var isl in info.islands)
                for (int i = 0; i < 7; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2, r = isl.y * (0.97f + (float)rng.NextDouble() * 0.12f);
                    ReedAt(new Vector3(isl.x + Mathf.Cos(a) * r, 0, isl.z + Mathf.Sin(a) * r), 0.9f + (float)rng.NextDouble() * 0.5f);
                }
            LilyPads(root, info, rng, lc, A, B, wy);
            info.van = new Vector3(-4.5f, 0, lc.z + B + 6.5f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(1.5f, 0.05f, lc.z + B + 4.2f), 180);
            info.customerPos = new Vector3(0, 0, -90);
            info.customerYaw = 0;
            info.customerLook = 14;
            info.trashPos = new Vector3(-50, 0, 30);
            info.music = 6;
        }

        static GameObject Planted(Transform root, Mesh m, Vector3 at, float yaw, float s)
        {
            var go = Mats.MakeObj("Tree", m, Mats.Vertex, root);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * s;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1f, 0);
            bc.size = new Vector3(0.4f, 2f, 0.4f);
            return go;
        }

        /// <summary>Wooded islands to hide behind: a muddy waterline, a grassy hump high enough to stop the searchlight, trees,
        /// rocks.</summary>
        static void Islands(Transform root, LocInfo info, System.Random rng, Vector3 lc)
        {
            // offset from the lake's middle, radius
            Vector3[] at = { new Vector3(-25f, 8f, -7f), new Vector3(21f, 6.8f, 11f), new Vector3(7f, 5.4f, -22f),
                new Vector3(-43f, 5f, 13f), new Vector3(45f, 5.6f, -9f), new Vector3(-9f, 4.4f, 17f), new Vector3(29f, 4.2f, -29f) };
            int id = 0;
            foreach (var a in at)
            {
                var c = new Vector3(lc.x + a.x, a.y, lc.z + a.z);
                info.islands.Add(c);
                float R = a.y, top = 1.7f + R * 0.17f, ph = (float)rng.NextDouble() * 6f;
                const int seg = 28;
                float[] k = { 1.12f, 1f, 0.86f, 0.62f, 0.34f, 0f }, h = { -0.35f, 0.12f, 0.34f, 0.72f, 0.94f, 1f };
                Color32[] cc = { C("3a3226"), C("453a2a"), C("2f5138"), C("2c5238"), C("32593c"), C("345c3e") };
                float Rad(int r, float an) =>
                    R * k[r] * (1f + (r < 4 ? 0.05f * Mathf.Sin(an * 3f + ph) + 0.035f * Mathf.Sin(an * 5f - ph) : 0f));
                var col = new Mesh { name = "island" };
                var cv = new List<Vector3>();
                var ct = new List<int>();
                for (int r = 0; r < k.Length; r++)
                    for (int s = 0; s <= seg; s++)
                    {
                        float an = s * Mathf.PI * 2f / seg;
                        cv.Add(new Vector3(Mathf.Cos(an) * Rad(r, an), h[r] < 0.2f ? h[r] : h[r] * top, Mathf.Sin(an) * Rad(r, an)));
                    }
                for (int r = 0; r + 1 < k.Length; r++)
                    for (int s = 0; s < seg; s++)
                    {
                        int p = r * (seg + 1) + s, q = p + seg + 1;
                        ct.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 });
                    }
                col.SetVertices(cv);
                col.SetTriangles(ct, 0);
                col.RecalculateNormals();
                col.RecalculateBounds();
                var cl = new List<Color32>();
                for (int r = 0; r < k.Length; r++) for (int s = 0; s <= seg; s++) cl.Add(cc[r]);
                col.SetColors(cl);
                var go = Mats.MakeObj("Island" + id++, col, Mats.Vertex, root);
                go.transform.localPosition = new Vector3(c.x, 0, c.z);
                go.AddComponent<MeshCollider>().sharedMesh = col;
                float Y(float rr)
                {
                    for (int r = 0; r + 1 < k.Length; r++) if (rr <= k[r] && rr >= k[r + 1])
                    {
                        float f = Mathf.InverseLerp(k[r], k[r + 1], rr);
                        return Mathf.Lerp(h[r] < 0.2f ? h[r] : h[r] * top, h[r + 1] * top, f);
                    }
                    return 0;
                }
                int trees = Mathf.RoundToInt(R * 0.9f);
                for (int i = 0; i < trees; i++)
                {
                    float an = (i + (float)rng.NextDouble() * 0.7f) / trees * Mathf.PI * 2f, rr = 0.12f + (float)rng.NextDouble() * 0.56f;
                    TreeObj(root, Tree(rng, true), new Vector3(c.x + Mathf.Cos(an) * R * rr, Y(rr) - 0.12f, c.z + Mathf.Sin(an) * R * rr),
                        (float)rng.NextDouble() * 360f);
                }
                var rk = new MB();
                for (int i = 0; i < 6; i++)
                {
                    float an = (float)rng.NextDouble() * Mathf.PI * 2f, rr = 0.8f + (float)rng.NextDouble() * 0.24f,
                        s = 0.22f + (float)rng.NextDouble() * 0.42f;
                    rk.Push(new Vector3(Mathf.Cos(an) * R * rr, Y(rr), Mathf.Sin(an) * R * rr),
                        Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, 0));
                    rk.Sphere(Vector3.zero, new Vector3(s, s * 0.62f, s * 0.8f), i % 2 == 0 ? C("4a5260") : C("3c4452"), 5, 7);
                    rk.Pop();
                }
                EnvArt.Obj("IslandRocks", rk, root, new Vector3(c.x, 0, c.z), 0, false);
            }
        }

        /// <summary>Lily pads in quiet corners: along the shore and in the lee of the islands.</summary>
        static void LilyPads(Transform root, LocInfo info, System.Random rng, Vector3 lc, float A, float B, float wy)
        {
            var mb = new MB();
            Color32[] g = { C("2e6a48"), C("35774e"), C("285e42") };
            for (int i = 0; i < 34; i++)
            {
                Vector3 c;
                if (i % 3 == 0)
                {
                    var isl = info.islands[rng.Next(info.islands.Count)];
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = isl.y + 1.4f + (float)rng.NextDouble() * 2f;
                    c = new Vector3(isl.x + Mathf.Cos(a) * r, 0, isl.z + Mathf.Sin(a) * r);
                }
                else
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, k = 0.9f + (float)rng.NextDouble() * 0.06f;
                    c = lc + new Vector3(Mathf.Cos(a) * A * k, 0, Mathf.Sin(a) * B * k);
                }
                if (c.z > lc.z + B - 14f && Mathf.Abs(c.x - 4f) < 9f) continue; // the boats' way out
                int n = 3 + rng.Next(5);
                for (int p = 0; p < n; p++)
                {
                    float r = 0.16f + (float)rng.NextDouble() * 0.2f, off = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var q = c + new Vector3(((float)rng.NextDouble() - 0.5f) * 2.2f, wy + 0.012f + p * 0.0015f,
                        ((float)rng.NextDouble() - 0.5f) * 2.2f);
                    // round, with a slit
                    int st = mb.Vert(q, Vector3.up, Vector2.zero, Mats.Shade(g[p % 3], 1.15f));
                    const int seg = 12;
                    for (int s = 0; s <= seg; s++)
                    {
                        float an = off + 0.25f + s * (Mathf.PI * 2f - 0.5f) / seg;
                        mb.Vert(q + new Vector3(Mathf.Cos(an) * r, 0, Mathf.Sin(an) * r), Vector3.up, Vector2.zero, g[p % 3]);
                    }
                    for (int s = 0; s < seg; s++) mb.Tri(st, st + 2 + s, st + 1 + s);
                    if (p == 0 && i % 2 == 0) for (int l = 0; l < 7; l++)
                    {
                        float an = l * Mathf.PI * 2f / 7f;
                        mb.Push(q + new Vector3(Mathf.Cos(an) * 0.035f, 0.03f, Mathf.Sin(an) * 0.035f),
                            Quaternion.Euler(0, -an * Mathf.Rad2Deg, 35f));
                        mb.Sphere(Vector3.zero, new Vector3(0.05f, 0.012f, 0.022f), C("f4d8e8"), 4, 6);
                        mb.Pop();
                    }
                }
            }
            EnvArt.Obj("LilyPads", mb, root, Vector3.zero, 0, false);
        }

        /// <summary>The heist variant of Villa Goldfinch: a door to the bedrooms (the owner comes down through it) and
        /// the rooms she checks when something wakes her.</summary>
        static void HeistExtras(LocInfo info)
        {
            // the whole house: the hall (x -7..7, z -6..6) and the wing behind it (kitchen, master bedroom, bathroom)
            info.house = Rect.MinMaxRect(-7f, -11.4f, 7f, 6f);
            // the front door (double, 2.2 m) and the kitchen's garden door lock; everything else is wall or window
            info.heistDoors.Add(new HeistDoor { pos = new Vector3(0, 0, 6.07f), yaw = 0, width = 2.2f, height = 3.0f, front = true });
            foreach (var ws in info.wing)
            {
                if (!ws.HasOutDoor) continue;
                var od = ws.outDoor;
                float yaw;
                if (od.x <= ws.min.x + 0.01f) { yaw = -90; od.x -= 0.07f; }
                else if (od.x >= ws.max.x - 0.01f) { yaw = 90; od.x += 0.07f; }
                else { yaw = 180; od.z -= 0.07f; }
                info.heistDoors.Add(new HeistDoor { pos = od, yaw = yaw, width = DoorW, height = DoorH });
            }
            info.doorbell = new Vector3(1.55f, 1.25f, 6.175f);
            info.doorbellYaw = 0;
            info.lurePos = new Vector3(0.6f, 0, 9.4f);
            info.frontInside = new Vector3(0, 0, 4.9f);
            info.customerPos = new Vector3(0, 0, -90);
            info.music = 6;
        }

        // ------------------------------------------------------------------ 0: the shop
        static void Shop(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0dc"), 1.25f, new Vector3(48, 35, 0), H("a8b8d8"), H("6a5a50"), H("4f9ae8"), H("cfe8ff"), H("8aa0b0"));
            // light switch by the front door (inside, right of the door)
            LightSwitch(root, new Vector3(-1.75f, 1.3f, 4.97f), 180);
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
            EnvArt.Obj("Lamp1", EnvArt.Lamp(C("ffd040")), root, new Vector3(1.9f, 0, 4.5f), 0);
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

        // ------------------------------------------------------------------ 3: Dentist
        static void Dentist(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffffff"), 1.3f, new Vector3(50, 20, 0), H("c0d0e0"), H("708090"), H("6ab0f0"), H("e0f4ff"), H("a0b0c0"));
            var st = new RoomStyle { wallA = H("e8f4f4"), wallB = H("d0e8e8"), wallPattern = 3, floorA = H("e0e8ec"), floorB = H("b8c8d0"),
                floorType = 1, height = 2.9f, trim = H("40b0c0") };
            float D = 8;
            st.ext = new ExtStyle { wall = 2, wallC = H("f4f8f8"), trim = H("40b0c0"), roof = 1, awning = H("40b0c0"), door = H("40b0c0"),
                canopy = false, plinth = H("9aa8ac"), number = "88" };
            Room(root, new Vector3(-4.5f, 0, -D / 2), new Vector3(4.5f, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.6f, 2.3f) },
                new List<Vector4> { new Vector4(0, -2.8f, 2.0f, 1.3f) });
            HouseFront(root, info, rng, D, H("78c868"), H("60b058"), false, 0, 1);
            FacadeSign(root, "DR. MOLAR  ·  DENTAL", new Vector3(0, 2.8f, D / 2 + 0.21f), new Vector2(3.4f, 0.5f), C("40b0c0"), C("ffffff"),
                Color.white, 0.3f);
            for (int i = 0; i < 5; i++)
                EnvArt.Obj("Chair" + i, EnvArt.Chair(C("40b0c0")), root, new Vector3(-3.9f, 0, -2f + i * 0.75f), 90);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("ChairR" + i, EnvArt.Chair(C("40b0c0")), root, new Vector3(3.9f, 0, -1.5f + i * 0.75f), -90);
            EnvArt.Obj("Desk", EnvArt.Counter(2.4f, C("ffffff"), C("40b0c0")), root, new Vector3(2.2f, 0, 2.8f), 180);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.9f, 0.4f, 0.5f), C("e0e0e0")), root, new Vector3(-2.5f, 0, 0), 90);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(-4.0f, 0, 3.4f), 0);
            var tooth = new MB();
            tooth.Sphere(new Vector3(0, 0.25f, 0), new Vector3(0.25f, 0.22f, 0.18f), C("ffffff"));
            tooth.Capsule(new Vector3(-0.1f, 0.05f, 0), 0.25f, 0.07f, C("ffffff"));
            tooth.Capsule(new Vector3(0.1f, 0.05f, 0), 0.25f, 0.07f, C("ffffff"));
            EnvArt.Obj("ToothSign", tooth, root, new Vector3(-2.0f, 2.0f, -3.9f), 0, false);
            EnvArt.Obj("CeilLamp1", EnvArt.CeilingLamp(C("ffffff")), root, new Vector3(-2, 2.9f, 0), 0, false);
            EnvArt.Obj("CeilLamp2", EnvArt.CeilingLamp(C("ffffff")), root, new Vector3(2, 2.9f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.5f, 0), H("f0f8ff"), 9, 0.9f);
            info.tankSlots.Add(new TankSlot
                { spec = new TankSpec { size = new Vector3(1.6f, 0.6f, 0.45f), frame = 6, stand = 2, standHeight = 0.7f, substrate = 4,
                    background = 1, seed = rng.Next() }, pos = new Vector3(0.8f, 0, -3.6f), yaw = 0 });
            info.customerPos = new Vector3(2.2f, 0, 3.4f);
            info.customerYaw = 180;
            info.customerLook = 3;
            info.music = 1;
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
            Room(root, new Vector3(-5, 0, -D / 2), new Vector3(5, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.4f, 2.3f) },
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
            Room(root, new Vector3(-6, 0, -D / 2), new Vector3(6, 0, D / 2), st, new List<Vector4> { new Vector4(0, 4, 1.2f, 2.2f) }, null);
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
            Room(root, new Vector3(-9, 0, -D / 2), new Vector3(9, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 4.0f, 3.6f) },
                new List<Vector4> { new Vector4(2, 0, 6f, 1.4f), new Vector4(3, 0, 6f, 1.4f) });
            HouseFront(root, info, rng, D, H("8ad070"), H("70b860"), false, 0, 2);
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
            Room(root, new Vector3(-10, 0, -D / 2), new Vector3(10, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 3.0f, 3.0f) },
                null);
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
            Room(root, new Vector3(-4, 0, -D / 2), new Vector3(4, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.2f, 2.2f) },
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
            info.music = 5;
        }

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
            // house behind the garden (closed: it's just the backdrop), lawn with a hole for the pond, road in front
            var st = koi ? new RoomStyle { wallA = H("5a4232"), wallB = H("4a3426"), wallPattern = 0, floorA = H("8a6a4a"),
                floorB = H("6a4a30"), floorType = 0, height = 3.2f, trim = H("2a2a2a") }
                : new RoomStyle { wallA = H("f0e4cc"), wallB = H("e4d4b8"), wallPattern = 0, floorA = H("9a6a4a"),
                    floorB = H("6a4630"), floorType = 0, height = 3.0f, trim = H("ffffff") };
            st.ext = koi ? new ExtStyle { wall = 3, wallC = H("5a4232"), trim = H("2a2a2a"), roofTex = 1, roofC = H("34363c"), pitch = 26f,
                plinth = H("6a6660") }
                : new ExtStyle { wall = 0, wallC = H("f0e4cc"), trim = H("ffffff"), roofC = H("8a5a48"), shutter = H("4a6a8a"),
                    chimney = true };
            Room(root, new Vector3(-7, 0, -10.6f), new Vector3(7, 0, -4.6f), st, null,
                new List<Vector4> { new Vector4(0, -3.6f, 1.6f, 1.2f), new Vector4(0, 3.6f, 1.6f, 1.2f) });
            EnvArt.Obj("BackDoor", EnvArt.Door(koi ? C("3a2a1e") : C("f4f4f4")), root, new Vector3(0, 0, -4.415f), 0, false);
            bool onLot = lotClip.HasValue;
            if (onLot) treeKeepOut.Add(Rect.MinMaxRect(-15f, -4.5f, -9f, 7f));
            Outside(root, new Vector3(0, 0, 3f), new Vector2(40, 28), koi ? H("6aa850") : H("7cc860"), koi ? H("5a9844") : H("62b050"), rng,
                true, false,
                Rect.MinMaxRect(pc.x - ow * 0.5f, pc.z - od * 0.5f, pc.x + ow * 0.5f, pc.z + od * 0.5f));
            if (onLot) { info.van = new Vector3(-12f, 0, 3.2f); info.vanYaw = 0; }
            else { info.van = new Vector3(-3.2f, 0, 11.6f); info.vanYaw = 90; }
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.05f, 9.6f), 180);
            info.trashPos = new Vector3(-5.6f, 0, 9.8f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            // garden fence with a gate opening towards the road
            float fx = 7.4f, fz0 = -4.6f, fz1 = 8.4f, gate = 1.3f;
            Color32 wood = koi ? C("c8b070") : C("d8c8a8");
            System.Func<float, MB> fence = len => koi ? BambooFence(len) : PicketFence(len, wood);
            EnvArt.Obj("FenceL", fence(fz1 - fz0), root, new Vector3(-fx, 0, (fz0 + fz1) * 0.5f), 90);
            EnvArt.Obj("FenceR", fence(fz1 - fz0), root, new Vector3(fx, 0, (fz0 + fz1) * 0.5f), 90);
            EnvArt.Obj("FenceF1", fence(fx - gate), root, new Vector3(-(fx + gate) * 0.5f, 0, fz1), 0);
            EnvArt.Obj("FenceF2", fence(fx - gate), root, new Vector3((fx + gate) * 0.5f, 0, fz1), 0);
            info.keepClear.Add(new Bounds(new Vector3(0, 1, fz1), new Vector3(gate * 2f, 2, 1.5f)));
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
                EnvArt.Obj("FlowersBack", FlowerBed(rng, 8f), root, new Vector3(0, 0, -4.2f), 0, false);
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

        // ------------------------------------------------------------------ 11: Splashtopia
        static void Splashtopia(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d8"), 1.3f, new Vector3(55, 50, 0), H("c0d0f0"), H("7a6a60"), H("40a8ff"), H("ffe8f8"), H("a0b0c0"), 0.7f);
            var st = new RoomStyle { wallA = H("ffd8f0"), wallB = H("ffb8e0"), wallPattern = 3, floorA = H("40c8e0"), floorB = H("ffd040"),
                floorType = 4, height = 8.0f, trim = H("ff60a0") };
            float D = 20;
            st.ext = new ExtStyle { doorLeaf = false, wall = 2, wallC = H("ffd0e8"), trim = H("ff60a0"), roof = 1, door = H("40c8e0"),
                plinth = H("40c8e0"), canopy = false, parapet = 0.9f };
            Room(root, new Vector3(-12, 0, -D / 2), new Vector3(12, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 4f, 4f) }, null);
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
            info.music = 4;
        }
    }
}

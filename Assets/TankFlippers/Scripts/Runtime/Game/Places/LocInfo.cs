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
        /// <summary>The zoo: in which house it stands (0 aquariums, 1 terrariums, 2 vivariums); extra = always a clean show tank, never
        /// part of a job.</summary>
        public int home;
        public bool extra;
        /// <summary>The climate that belongs here (-1 = the job says).</summary>
        public int biome = -1;
        /// <summary>It stands in a hollow in the rock (<see cref="SeaCave"/>). `glass`: can this point of its front be seen, or is there
        /// stone before it (null = glass all round)? `solid`: is there rock here? `hatch` = before the door divers get in by. All of
        /// them root-local.</summary>
        public bool rock;
        public System.Func<Vector3, bool> glass, solid;
        public Vector3 hatch;
        public float hatchYaw;
    }
    /// <summary>One of the zoo's three houses: its door, and where the client waits when it is today's.</summary>
    public struct ZooHome
    {
        public string name;
        public Vector3 door, client;
        public float clientYaw;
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
        /// <summary>The zoo's houses (null anywhere else).</summary>
        public ZooHome[] homes;
        /// <summary>The house a job at the zoo is about.</summary>
        public static int HomeOf(JobOffer j) => j == null || j.water != Water.Land ? 0 : j.Viv ? 2 : 1;
        /// <summary>The tanks a job is about: all of them, at the zoo those of one house.</summary>
        public List<TankSlot> SlotsFor(JobOffer j) => homes == null ? tankSlots : tankSlots.FindAll(s => s.home == HomeOf(j) && !s.extra);
        public Vector3 customerPos;
        public float customerYaw;
        public int customerLook;
        /// <summary>The heads of the street lamps (root-local).</summary>
        public bool hasWash;               // the car wash in town: the middle of its bay, vans come in from behind its -z end
        public Vector3 wash;
        public float washYaw;
        public readonly List<Vector3> lamps = new List<Vector3>();
        public Vector3 trashPos, deliveryPos, sellPos, benchPos;
        public Bounds placeArea;
        /// <summary>Root-local zones (doorways) where no tank may stand.</summary>
        public List<Bounds> keepClear = new List<Bounds>();
        /// <summary>The shop: what hangs on its walls and ceiling for good (switch, sign, lamps). No decoration goes there.</summary>
        public List<Bounds> wallKeep = new List<Bounds>();
        /// <summary>Root-local spots all over a house (sofa, kitchen sink, bathroom basin, bedroom...) where its residents
        /// potter about. Empty = they keep to <see cref="customerPos"/>.</summary>
        public readonly List<Vector3> roam = new List<Vector3>();
        /// <summary>Big venues (zoo, Sea Life): root-local spots where visitors wander, look at the tanks and get in the
        /// way. <see cref="visitors"/> = how many come.</summary>
        public readonly List<Vector3> visitSpots = new List<Vector3>();
        public int visitors;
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
        /// <summary>The water trailer is not behind the van: it was towed to where the water is needed (the zoo). Its spot is that of a van
        /// it would hang behind.</summary>
        public bool trailerParked;
        public Vector3 trailerSpot;
        public float trailerSpotYaw;
        /// <summary>How many golf carts stand ready here (the zoo).</summary>
        public int carts;
        /// <summary>Where they may drive (root-local x/z).</summary>
        public Rect cartArea;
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
        /// <summary>The pens of the Reef Nursery, in the order of their numbers.</summary>
        public readonly List<TankSlot> pens = new List<TankSlot>();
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
        StoreFish, RepairDesk, TankCounter, HeistDoor, Doorbell, Radio, OpenSign, Cart, Pen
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
                    case IK.Cart: return "Golf cart";
                    case IK.OpenSign: return "Open / closed sign";
                    case IK.DecoTable: return "Decor Studio";
                    case IK.Shelf: return "Shelf";
                    case IK.Boat: return "Jet boat";
                    case IK.StoreItem: return "Buy";
                    case IK.StoreFish: return "Buy fish";
                    case IK.Pen: return "Sea pen";
                    case IK.RepairDesk: return "Parts counter: Spare Parts Kits";
                    case IK.TankCounter: return "Design a custom tank";
                    case IK.Hose: return id == 1 ? "Grab the SALT water hose" : "Grab the FRESH water hose";
                    default: return "Use";
                }
            }
        }
    }
}

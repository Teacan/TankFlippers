using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum FC : byte { None, Tank, Bucket, Net, Pocket, Floor, Bag, Gone }

    public static class Op
    {
        public const byte SnapBegin = 1, SnapEnd = 2, LoadLoc = 3, TankSpawn = 4, TankWater = 5, TankRemove = 6,
            PropSpawn = 7, PropPlace = 8, PropHold = 9, PropRemove = 10, PropBroken = 11, PropThrow = 12,
            FishSpawn = 13, FishMove = 14, FishRemove = 15, Strokes = 16, DirtSnap = 17, Fx = 18, Toast = 19,
            Chat = 20, Meta = 21, NpcSpawn = 22, NpcGoal = 23, NpcRemove = 24, NpcSay = 25, PropContent = 26,
            Sound = 27, Popup = 28, DirtClear = 29, Caught = 30, Hose = 31, NpcReact = 32, Air = 33, Lights = 34, Gravel = 35,
            PropParts = 36, Night = 37, Van = 38, Bench = 39, Tiny = 40, Growth = 41, TankMove = 42, Puddle = 43, Ride = 44,
            Feed = 46, Backdrop = 47, Climate = 48, HighFive = 49, Door = 50, Price = 51, Hurt = 52, Vet = 53, Cart = 54, Clock = 55, Wash = 56,
            Breed = 57, Shy = 58,
            Radio = 60;
    }

    public class TankRt
    {
        public int id;
        public TankView v;
        public float level, murk;
        public Water type;
        public float sentLevel = -1, sentMurk = -1;
        public bool shop; // belongs to player's shop (persisted)
        /// <summary>One of our pens in the sea (SeaPen): ours like a display tank, but no customer ever sees it.</summary>
        public bool Pen => v != null && v.spec.Pen;
        /// <summary>It stands in the shop: customers buy out of it, it can be moved, changed and sold.</summary>
        public bool Display => shop && !Pen;
        /// <summary>Server: one of the park's clean show tanks, not part of today's job.</summary>
        public bool show;
        public int dirtSeed;
        /// <summary>Air left in the water (1 = fine). Drains while <see cref="airOut"/> (its working air pump was
        /// unplugged) and fish breathe it; at 0 they suffocate. Server-driven, replicated via Op.Air.</summary>
        public float oxygen = 1f;
        public bool airOut;
        public float sentOxygen = 1f;
        public bool sentAirOut;
        /// <summary>Server: seconds of air the fish have left at the current rate (for the HUD).</summary>
        public float airSecondsLeft = -1;
        public float strandWarnAt = -99, gaspWarnAt = -99;
        /// <summary>Server: plant multipliers for air life and healing (refreshed every tick).</summary>
        public float plantAir = 1f, plantHeal = 1f;
        /// <summary>How much of the gravel bed has been scooped out (0..1); pouring runs it back down on the server.</summary>
        public float gravelOut;
        public bool pouring;
        public float sentGravel;
        /// <summary>Server: food in the water: seconds the fish still go for it, and where it was poured in (tank-local).</summary>
        public float feedT;
        public Vector3 feedAt;
        /// <summary>A terrarium: no water, but a climate (WorldTerra).</summary>
        public bool Land => type == Water.Land;
        /// <summary>A vivarium: a terrarium with a pool (`level` and `murk` are the pool's). `Dry` = land and no pool.</summary>
        public bool Viv => type == Water.Land && v != null && v.spec.viv > 0;
        public bool Dry => type == Water.Land && !Viv;
        /// <summary>The water fish find in here (Land = none).</summary>
        public Water Wet => Viv ? v.PoolWater : type;
        /// <summary>Server: the species with a complaint about their neighbours or their pool (Community).</summary>
        public readonly HashSet<int> grumbles = new HashSet<int>();
        public float companyAt, grumbleSince, grumbleSaid = -99;
        // 255 = the mix, else a Diet
        public float temp = 24f, hum = 45f, sentTemp = -99, sentHum = -99;
        /// <summary>What the thermostat of a terrarium is set to (the dial on the front glass; it needs a heat lamp).</summary>
        public float dial = World.RoomTemp;
        /// <summary>The front doors of a terrarium stand open. Server: for how long, and how long with nobody near.</summary>
        public bool doors;
        /// <summary>Percent on top of the usual price for the fish in a display tank.</summary>
        public byte mark;
        public float doorT, alone;
        public TerraMap map;
        /// <summary>Server: what the fish have to swim round.</summary>
        public FishMap swim;
        public List<PropRt> local /* a display terrarium in a store, not part of the world */;
        public float climWarnAt = -99;
        public byte foodKind = 255;
        /// <summary>The eggs in there (null: none), and whether somebody fed them since the last night (that puts them in the mood).</summary>
        public Clutch eggs;
        public bool fed;
    }

    /// <summary>Eggs waiting to hatch in a tank: what is in each one, and where they lie (tank space).</summary>
    public class Clutch
    {
        public int[] kids;
        public Vector3 at;
        public EggView view;
    }

    public class PropRt
    {
        public int id;
        public ItemDef def;
        public PropView v;
        public int tank = -1, slot = -1;
        public ulong holder = World.NoOne;
        public bool broken;
        /// <summary>Percent on top of the usual price (on a sales shelf).</summary>
        public byte mark;
        public int content = -1, count;     // package / fish-bag content (item id or species id)
        public int dirtSeed;
        public byte dirtAmt;
        /// <summary>On a golf cart: cart * CartArt.Spots + spot (-1 = not on one).</summary>
        public int cart = -1;
        public bool flying;
        public Vector3 vel;
        public ulong thrower = World.NoOne;
        public float flyT;
        /// <summary>Glued-together decor: the pieces it's made of (null for everything else).</summary>
        public List<Part> parts;
        /// <summary>Server: a point known to be inside the level for the current flight (falls back here if the landing is bad).</summary>
        public Vector3 flySafe;
        /// <summary>Server: who this prop last bonked and when (a prop never hits the same person twice in one flight).</summary>
        public long bonkKey = -1;
        public float bonkAt = -9;
        public Transform T => v.transform;
    }

    public class FishRt
    {
        public FishAgent a;
        public FishView v;
        public FC c;
        public int cid;
        public Vector3 netPos;
        public float netYaw, netPitch;
        public bool hasNet;
        public bool stolen;
        /// <summary>Taken on a night job: selling it raises the police's interest (Meta.heat).</summary>
        public bool hot;
        /// <summary>Born in one of our own tanks. Sea Life Bay pays for that.</summary>
        public bool bred;
        public Vector3 floorVel;
        /// <summary>A patient on a treatment job (WorldVet): what it has, whether somebody examined it, whether it got the right remedy,
        /// and how far it has recovered (1 = healthy again).</summary>
        public Ailment ill;
        public bool examined, dosed;
        public float cure;
        public bool Sick => ill != Ailment.None && cure < 1f && a.state != FishState.Dead;
        /// <summary>Server: the recovery everybody knows about.</summary>
        public float sentCure;
        /// <summary>Days until it is grown up (0 = it is).</summary>
        public byte young;
    }

    public class PropTag : MonoBehaviour { public int id; }
}

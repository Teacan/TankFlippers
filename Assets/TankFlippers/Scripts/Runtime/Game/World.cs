using System;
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
            PropParts = 36, Night = 37, Van = 38, Bench = 39, Tiny = 40, Growth = 41, TankMove = 42, Puddle = 43, Ride = 44, Lift = 45,
            Feed = 46, Backdrop = 47, Climate = 48, HighFive = 49, Radio = 60;
    }

    public class TankRt
    {
        public int id;
        public TankView v;
        public float level, murk;
        public Water type;
        public float sentLevel = -1, sentMurk = -1;
        public bool shop; // belongs to player's shop (persisted)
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
        public TerraMap map;
        public List<PropRt> local /* a display terrarium in a store, not part of the world */;
        public float climWarnAt = -99;
        public byte foodKind = 255;
    }

    public class PropRt
    {
        public int id;
        public ItemDef def;
        public PropView v;
        public int tank = -1, slot = -1;
        public ulong holder = World.NoOne;
        public bool broken;
        public int content = -1, count;     // package / fish-bag content (item id or species id)
        public int dirtSeed;
        public byte dirtAmt;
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
        public Vector3 floorVel;
    }

    /// <summary>The replicated game world of the current location. Same code runs on host and clients;
    /// only the server emits events, everybody applies them.</summary>
    public partial class World : MonoBehaviour
    {
        /// <summary>True while a late-join snapshot is being applied; with <see cref="loadedAt"/> it tells views
        /// whether something just appeared (animate it) or was already there.</summary>
        [System.NonSerialized] public bool snapApplying;
        [System.NonSerialized] public float loadedAt;
        public bool JustAppeared => !snapApplying && Time.time - loadedAt > 1f;

        float shelfTagT;

        /// <summary>Price tags on the sales shelf follow what's on it (and how clean it is).</summary>
        void TickShelfTags(float dt)
        {
            shelfTagT -= dt;
            if (shelfTagT > 0 || info == null) return;
            shelfTagT = 0.3f;
            for (int i = 0; i < info.shelfTags.Count && i < info.shelfSlots.Count; i++)
            {
                var tag = info.shelfTags[i];
                if (tag == null) continue;
                tag.Show(PriceCard.For(Workshop.OnShelf(this, i)));
            }
        }

        public const ulong NoOne = ulong.MaxValue;
        public static World I;
        public Transform root;
        public int epoch, locId = -1, locSeed;
        public LocInfo info;
        public bool synced;
        public readonly Dictionary<int, TankRt> tanks = new Dictionary<int, TankRt>();
        public readonly Dictionary<int, PropRt> props = new Dictionary<int, PropRt>();
        public readonly Dictionary<int, FishRt> fish = new Dictionary<int, FishRt>();
        public readonly Dictionary<int, Npc> npcs = new Dictionary<int, Npc>();
        public int nextPropId = 10000, nextFishId = 1, nextTankId = 0, nextNpcId = 1;
        public static event Action OnLocationLoaded;
        /// <summary>Who carries the water trailer's hoses (0 fresh, 1 salt). NoOne = rolled up on the reel.</summary>
        public readonly ulong[] hoseHolder = { NoOne, NoOne };

        public int HoseOf(ulong who)
        {
            for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] == who && who != NoOne) return i;
            return -1;
        }

        readonly W outBatch = new W();
        System.Random srng = new System.Random(1234);

        bool IsServer => NetBoot.IsServer;

        void Awake() { I = this; gameObject.AddComponent<Rides>(); }

        // ------------------------------------------------------------------ emitting (server)
        public W E(byte op) { outBatch.B(op); return outBatch; }

        /// <summary>Applies the events written since mark on the server and queues them for clients.</summary>
        int mark;

        public void Commit()
        {
            if (outBatch.Len == mark) return;
            var arr = outBatch.ToArray();
            var seg = new byte[arr.Length - mark];
            Buffer.BlockCopy(arr, mark, seg, 0, seg.Length);
            mark = outBatch.Len;
            ApplyAll(seg);
        }

        public void Flush()
        {
            Commit();
            if (outBatch.Len == 0) return;
            if (NetGame.I != null) NetGame.I.Broadcast(outBatch.ToArray());
            outBatch.Clear();
            mark = 0;
        }

        // ------------------------------------------------------------------ applying (everyone)
        public void ApplyAll(byte[] data)
        {
            var r = new R(data);
            while (r.More)
            {
                byte op = r.B();
                try { Apply(op, r); }
                catch (Exception e) { Debug.LogError("[TF] apply op " + op + " failed: " + e); return; }
            }
        }

        void Apply(byte op, R r)
        {
            switch (op)
            {
                case Op.SnapBegin: synced = true; snapApplying = true; break;
                case Op.SnapEnd: snapApplying = false; break;
                case Op.LoadLoc:
                    {
                        int ep = r.I(), loc = r.I(), seed = r.I();
                        DoLoadLocation(ep, loc, seed);
                        loadedAt = Time.time;
                        break;
                    }
                case Op.TankSpawn:
                    {
                        int id = r.I();
                        var spec = ReadSpec(r);
                        var pos = r.V();
                        float yaw = r.F();
                        float lvl = r.F(), murk = r.F();
                        var type = (Water)r.B();
                        int ds = r.I();
                        byte da = r.B();
                        bool shop = r.Bo();
                        if (!synced) break;
                        DoSpawnTank(id, spec, pos, yaw, lvl, murk, type, ds, da, shop);
                        break;
                    }
                case Op.TankWater:
                    {
                        int id = r.I();
                        float lvl = r.F(), murk = r.F();
                        byte wb = r.B();
                        var type = (Water)(wb & 63);
                        if (tanks.TryGetValue(id, out var t))
                        {
                            t.level = lvl;
                            t.murk = murk;
                            t.type = type;
                            if (t.Land) t.v.SetBrack((wb & 64) != 0);
                            t.v.SetWater(lvl, murk, type);
                        }
                        break;
                    }
                case Op.PropParts:
                    {
                        int id = r.I();
                        int n = r.B();
                        var list = new List<Part>(n);
                        for (int i = 0; i < n; i++) list.Add(new Part { item = r.I(), pos = r.V(), rot = r.Q() });
                        if (props.TryGetValue(id, out var p))
                        {
                            p.parts = list;
                            bool had = p.v.dirt != null;
                            p.v.BuildCreation(list, id);
                            if (!had && p.v.dirt != null)
                            {
                                p.v.dirt.kind = DirtKind.Algae;
                                p.v.dirt.Register(PropDirtId(id));
                            }
                            p.v.name = "Prop_" + id + "_" + Workshop.CreationName(list);
                        }
                        break;
                    }
                case Op.Gravel:
                    {
                        int id = r.I();
                        int sub = r.B();
                        float outK = r.B() / 255f;
                        if (tanks.TryGetValue(id, out var t))
                        {
                            t.gravelOut = outK;
                            if (t.v != null) t.v.SetGravel(sub, outK);
                        }
                        break;
                    }
                case Op.Backdrop:
                    {
                        int id = r.I();
                        int type = r.B();
                        if (tanks.TryGetValue(id, out var t) && t.v != null) PutBackdrop(t, type);
                        break;
                    }
                case Op.Night: ApplyNight(r); break;
                case Op.Van: ApplyTown(r); break;
                case Op.Bench: ApplyBench(r); break;
                case Op.Tiny: ApplyTiny(r); break;
                case Op.Growth: ApplyGrowth(r); break;
                case Op.TankMove: ApplyTankMove(r); break;
                case Op.Puddle: ApplyPuddle(r); break;
                case Op.Ride: ApplyRide(r); break;
                case Op.Lift: ApplyLift(r); break;
                case Op.HighFive:
                {
                    ulong a = r.U(), b = r.U();
                    if (synced) HighFive.Begin(a, b);
                    break;
                }
                case Op.Feed:
                    {
                        int tid = r.I();
                        var at = r.V();
                        ulong who = r.U();
                        byte food = r.B();
                        if (synced && tanks.TryGetValue(tid, out var ft)) Feeding.Begin(ft, at, who, food);
                        break;
                    }
                case Op.Climate: ApplyClimate(r); break;
                case Op.Radio: TF.Radio.Get().Apply(Cue.Read(r)); break;
                case Op.Lights:
                    {
                        lightsOff = r.Bo();
                        if (synced) Locations.SetRoomLights(!lightsOff, false);
                        break;
                    }
                case Op.Air:
                    {
                        int id = r.I();
                        float ox = r.B() / 255f;
                        bool outA = r.Bo();
                        float secs = r.U16();
                        if (tanks.TryGetValue(id, out var t))
                        {
                            t.oxygen = ox;
                            t.airOut = outA;
                            t.airSecondsLeft = secs >= 65535 ? -1 : secs;
                        }
                        break;
                    }
                case Op.TankRemove:
                    {
                        int id = r.I();
                        if (tanks.TryGetValue(id, out var t))
                        {
                            UnregisterTankDirt(t);
                            Destroy(t.v.gameObject);
                            tanks.Remove(id);
                            NavGrid.Invalidate();
                        }
                        var gone = new List<int>();
                        foreach (var g in growths.Values) if (g.tank == id) gone.Add(g.id);
                        foreach (var gid in gone) growths.Remove(gid);
                        break;
                    }
                case Op.PropSpawn:
                    {
                        int id = r.I(), item = r.I();
                        var pos = r.V();
                        var rot = r.Q();
                        bool broken = r.Bo();
                        int tank = r.I(), slot = r.I();
                        ulong holder = r.U();
                        int ds = r.I();
                        byte da = r.B();
                        int content = r.I(), count = r.I();
                        if (!synced) break;
                        DoSpawnProp(id, item, pos, rot, broken, tank, slot, holder, ds, da, content, count);
                        break;
                    }
                case Op.PropPlace:
                    {
                        int id = r.I();
                        var pos = r.V();
                        var rot = r.Q();
                        int tank = r.I(), slot = r.I();
                        if (props.TryGetValue(id, out var p)) DoPlace(p, pos, rot, tank, slot);
                        break;
                    }
                case Op.PropHold:
                    {
                        int id = r.I();
                        ulong h = r.U();
                        if (props.TryGetValue(id, out var p))
                        {
                            p.holder = h;
                            p.flying = false;
                            if (h != NoOne)
                            {
                                p.tank = -1;
                                p.slot = -1;
                                p.T.SetParent(root, true);
                            }
                            SetPropColliders(p, h == NoOne);
                        }
                        break;
                    }
                case Op.PropThrow:
                    {
                        int id = r.I();
                        var pos = r.V();
                        var vel = r.V();
                        ulong by = r.U();
                        if (props.TryGetValue(id, out var p))
                        {
                            p.holder = NoOne;
                            p.tank = -1;
                            p.slot = -1;
                            p.T.SetParent(root, true);
                            p.T.position = pos;
                            p.vel = vel;
                            p.flying = true;
                            p.thrower = by;
                            p.flyT = 0;
                            SetPropColliders(p, false);
                        }
                        break;
                    }
                case Op.PropRemove:
                    {
                        int id = r.I();
                        if (props.TryGetValue(id, out var p))
                        {
                            if (p.v.dirt != null) DirtSurface.Registry.Remove(p.v.dirt.id);
                            if (Shelves.IsShelf(p.def.model)) { p.v.gameObject.SetActive(false); NavGrid.Invalidate(); }
                            Destroy(p.v.gameObject);
                            props.Remove(id);
                        }
                        break;
                    }
                case Op.PropBroken:
                    {
                        int id = r.I();
                        bool b = r.Bo();
                        if (props.TryGetValue(id, out var p)) { p.broken = b; p.v.Build(p.def.model, b, false); }
                        break;
                    }
                case Op.PropContent:
                    {
                        int id = r.I(), c = r.I(), n = r.I();
                        if (props.TryGetValue(id, out var p))
                        {
                            p.content = c;
                            p.count = n;
                            if (p.def.cat == ItemCat.Care) ShowTray(p);
                        }
                        break;
                    }
                case Op.FishSpawn:
                    {
                        int uid = r.I(), sp = r.I();
                        var c = (FC)r.B();
                        int cid = r.I();
                        var pos = r.V();
                        byte flags = r.B();
                        float sick = r.F();
                        bool dead = r.Bo();
                        bool owned = r.Bo();
                        bool stolen = r.Bo();
                        bool hot = r.Bo();
                        if (!synced) break;
                        DoSpawnFish(uid, sp, c, cid, pos, flags, sick, dead, owned, stolen, hot);
                        break;
                    }
                case Op.FishMove:
                    {
                        int uid = r.I();
                        var c = (FC)r.B();
                        int cid = r.I();
                        var pos = r.V();
                        float sick = r.F();
                        bool dead = r.Bo();
                        bool stolen = r.Bo();
                        bool hot = r.Bo();
                        if (fish.TryGetValue(uid, out var f)) DoMoveFish(f, c, cid, pos, sick, dead, stolen, hot);
                        break;
                    }
                case Op.FishRemove:
                    {
                        int uid = r.I();
                        if (fish.TryGetValue(uid, out var f))
                        {
                            if (f.v) Destroy(f.v.gameObject);
                            fish.Remove(uid);
                        }
                        break;
                    }
                case Op.Strokes:
                    {
                        int ep = r.I();
                        ulong from = r.U();
                        int n = r.U16();
                        bool skip = ep != epoch || from == NetBoot.LocalId;
                        for (int i = 0; i < n; i++)
                        {
                            int sid = r.I();
                            var lp = r.V();
                            float rad = r.F();
                            int str = r.U16();
                            int layer = (sbyte)r.B();
                            bool smear = layer >= PlayerTools.SmearCode;
                            var push = smear ? r.V() : Vector3.zero;
                            if (skip || !DirtSurface.Registry.TryGetValue(sid, out var ds)) continue;
                            if (smear) ds.Smear(lp, push, rad, layer - PlayerTools.SmearCode - 1);
                            else ds.Stroke(lp, rad, str, layer);
                        }
                        break;
                    }
                case Op.DirtSnap:
                    {
                        int ep = r.I(), sid = r.I();
                        long init = r.L(), i0 = r.L(), i1 = r.L();
                        var rle = r.Bytes();
                        if (ep == epoch && DirtSurface.Registry.TryGetValue(sid, out var ds)) ds.LoadSnapshot(rle, init, i0, i1);
                        break;
                    }
                case Op.DirtClear:
                    {
                        int ep = r.I(), sid = r.I();
                        if (ep == epoch && DirtSurface.Registry.TryGetValue(sid, out var ds))
                        {
                            ds.ClearLayer(0);
                            if (ds.layered) ds.ClearLayer(1);
                        }
                        break;
                    }
                case Op.Fx:
                    {
                        byte kind = r.B();
                        var p = r.V();
                        var d = r.V();
                        PlayFx(kind, p, d);
                        break;
                    }
                case Op.Sound:
                    {
                        byte kind = r.B();
                        var p = r.V();
                        Sfx.At((SfxId)kind, p);
                        break;
                    }
                case Op.Toast:
                    {
                        string txt = r.Str();
                        int col = r.I();
                        ulong to = r.U();
                        if (to == NoOne || to == NetBoot.LocalId) HUD.Toast(txt, (ToastKind)col);
                        break;
                    }
                case Op.Popup:
                    {
                        string title = r.Str(), body = r.Str();
                        ulong to = r.U();
                        if (to == NoOne || to == NetBoot.LocalId) HUD.Popup(title, body);
                        break;
                    }
                case Op.Chat:
                    {
                        string who = r.Str(), txt = r.Str();
                        int ch = r.I();
                        HUD.Chat(who, txt, ch);
                        break;
                    }
                case Op.Meta:
                    {
                        var b = r.Bytes();
                        string outList = r.Str();
                        if (!IsServer) { Meta.I.Read(new R(b)); jobOut = outList; }
                        Meta.Changed();
                        if (locId == 0) ShopLooks.Refresh(info);
                        break;
                    }
                case Op.NpcSpawn:
                    {
                        int id = r.I();
                        int kind = r.I();
                        var pos = r.V();
                        float yaw = r.F();
                        int look = r.I();
                        string name = r.Str();
                        if (!synced) break;
                        if (npcs.TryGetValue(id, out var old)) { Destroy(old.gameObject); npcs.Remove(id); }
                        var n = Npc.Create(root, id, kind, pos, yaw, look, name);
                        npcs[id] = n;
                        break;
                    }
                case Op.NpcGoal:
                    {
                        int id = r.I();
                        var goal = r.V();
                        byte mood = r.B();
                        if (npcs.TryGetValue(id, out var n)) { n.goal = goal; n.mood = mood; }
                        break;
                    }
                case Op.NpcSay:
                    {
                        int id = r.I();
                        string s = r.Str();
                        if (npcs.TryGetValue(id, out var n)) n.Say(s);
                        break;
                    }
                case Op.NpcReact:
                    {
                        int id = r.I();
                        var kind = (NpcHit)r.B();
                        var dir = r.V();
                        var face = (Face)r.B();
                        string line = r.Str();
                        if (npcs.TryGetValue(id, out var n)) n.React(kind, dir, face, line);
                        break;
                    }
                case Op.NpcRemove:
                    {
                        int id = r.I();
                        if (npcs.TryGetValue(id, out var n)) { Destroy(n.gameObject); npcs.Remove(id); }
                        break;
                    }
                case Op.Hose:
                    {
                        int idx = r.B();
                        ulong holder = r.U();
                        if (idx >= 0 && idx < hoseHolder.Length) hoseHolder[idx] = holder;
                        break;
                    }
                case Op.Caught:
                    {
                        ulong who = r.U();
                        int npc = r.I();
                        if (npcs.TryGetValue(npc, out var n)) n.Say("HEY! THIEF!");
                        if (who == NetBoot.LocalId)
                        {
                            HUD.Toast("CAUGHT STEALING! Fish returned and you got fined.", ToastKind.Bad);
                            CamShake.Add(0.5f);
                        }
                        break;
                    }
                default:
                    throw new Exception("unknown op " + op);
            }
        }

        // ------------------------------------------------------------------ spec io
        public static void WriteSpec(W w, TankSpec s)
        {
            w.V(s.size).B((byte)((s.frame & 15) | (s.shape & 15) << 4)).B((byte)((s.stand & 15) | (s.big & 15) << 4)).F(s.standHeight)
                .B((byte)s.water).B((byte)s.substrate).B((byte)s.background).I(s.seed)
                .B((byte)((s.glassBottomVisible ? 1 : 0) | (s.viv & 7) << 1 | (s.brack ? 16 : 0)));
        }

        public static TankSpec ReadSpec(R r)
        {
            var size = r.V();
            int fb = r.B(), sb = r.B();
            var s = new TankSpec { size = size, frame = fb & 15, shape = fb >> 4, stand = sb & 15, big = sb >> 4, standHeight = r.F(),
                water = (Water)r.B(), substrate = r.B(), background = r.B(), seed = r.I() };
            // (a plain yes / no before the vivariums)
            int x = r.B();
            s.glassBottomVisible = (x & 1) != 0;
            s.viv = Mathf.Min(x >> 1 & 7, VivShape.Count - 1);
            s.brack = (x & 16) != 0;
            return s;
        }

        // ------------------------------------------------------------------ location
        void DoLoadLocation(int ep, int loc, int seed)
        {
            LoadProf.Begin();
            ClearWorld(false);
            LoadProf.Mark("clear");
            epoch = ep;
            locId = loc;
            locSeed = seed;
            synced = true;
            root = new GameObject("Location_" + loc).transform;
            lightsOff = false;
            night = new NightState();
            PlayerController.InBoat = false;
            PlayerController.CamOverride = false;
            info = Locations.Build(loc, seed, root);
            LoadProf.Mark("rest");
            Locations.SetRoomLights(!lightsOff, true);
            if (Locations.IsNight(loc)) NightView.Attach(this);
            ResetTown();
            for (int i = 0; i < hoseHolder.Length; i++) hoseHolder[i] = NoOne;
            Hoses.Build(root, info);
            Debug.Log("[TF] Loaded location " + loc + " seed " + seed + " epoch " + ep);
            OnLocationLoaded?.Invoke();
            LoadProf.Mark("after");
            LoadProf.End("" + loc);
            tidyIn = 3;
        }

        int tidyIn;
        /// <summary>A few frames after a trip, still under the fade: frees the meshes and textures of the place we left (nothing
        /// else did: every trip used to cost another few hundred MB).</summary>
        void Tidy() { if (tidyIn > 0 && --tidyIn == 0) Resources.UnloadUnusedAssets(); }

        public void ClearWorld(bool leaving = true)
        {
            Locations.ReleaseTown(leaving);
            ResetBench();
            ClearRides();
            ClearTiny();
            ClearPuddles();
            foreach (var t in tanks.Values) if (t.v) Destroy(t.v.gameObject);
            foreach (var p in props.Values) if (p.v) Destroy(p.v.gameObject);
            foreach (var f in fish.Values) if (f.v) Destroy(f.v.gameObject);
            foreach (var n in npcs.Values) if (n) Destroy(n.gameObject);
            tanks.Clear();
            props.Clear();
            fish.Clear();
            npcs.Clear();
            DirtSurface.Registry.Clear();
            if (root) Destroy(root.gameObject);
            root = null;
            info = null;
            locId = -1;
        }

        // ------------------------------------------------------------------ tanks
        public static int PaneId(int tank, int pane) => 1000 + tank * 8 + pane;
        public static int PropDirtId(int prop) => 1000000 + prop;

        void DoSpawnTank(int id, TankSpec spec, Vector3 pos, float yaw, float lvl, float murk, Water type, int ds, byte da, bool shop)
        {
            if (tanks.TryGetValue(id, out var old)) { UnregisterTankDirt(old); Destroy(old.v.gameObject); }
            var tv = TankView.Build(root, spec, pos, yaw, id);
            Sight.Add(tv);
            var t = new TankRt { id = id, v = tv, level = lvl, murk = murk, type = type, shop = shop, dirtSeed = ds,
                gravelOut = (spec.substrate & 64) != 0 ? 1f
                    : 0f };
            tv.level = lvl;
            tv.murk = murk;
            tv.waterType = type;
            if (info != null) foreach (var sl in info.tankSlots)
                if (sl.title.Length > 0 && (sl.pos - pos).sqrMagnitude < 0.01f) tv.title = sl.title;
            tv.SetWater(lvl, murk, type);
            float amt = da / 255f;
            for (int i = 0; i < 4; i++)
            {
                if (amt > 0)
                {
                    // the rocks hide the back glass inside
                    if (!(i == 1 && tv.RockWall)) tv.panes[i].Generate(ds * 7 + i, amt, DirtKind.Algae, 0);
                    // back outside faces the wall; ponds have no outside
                    if (i != 1 && !spec.Pond) tv.panes[i].Generate(ds * 13 + i, Mathf.Clamp01(amt * 1.1f), DirtKind.Smudge, 1);
                }
                tv.panes[i].Register(PaneId(id, i));
            }
            if (tv.backDirt != null)
            {
                if (amt > 0) tv.backDirt.Generate(ds * 7 + 5, amt, DirtKind.Algae);
                tv.backDirt.Register(PaneId(id, 5));
            }
            if (tv.gravel != null)
            {
                if (amt > 0) tv.gravel.Generate(ds * 3 + 1, amt, DirtKind.Debris);
                tv.gravel.Register(PaneId(id, 4));
            }
            tanks[id] = t;
            if (id >= nextTankId) nextTankId = id + 1;
            NavGrid.Invalidate(); // shoppers walk round the new tank
        }

        void UnregisterTankDirt(TankRt t)
        {
            for (int i = 0; i < Surfaces; i++) DirtSurface.Registry.Remove(PaneId(t.id, i));
        }

        /// <summary>Things of a tank that get dirty, by pane number: 0-3 the glass, 4 the floor, 5 a sculpted back wall.</summary>
        public const int Surfaces = 6;

        /// <summary>Another backdrop goes up (every peer): the new wall is clean, and the algae on the glass behind it is gone.</summary>
        void PutBackdrop(TankRt t, int type)
        {
            DirtSurface.Registry.Remove(PaneId(t.id, 5));
            t.v.SetBackdrop(type, true);
            if (t.v.backDirt == null) return;
            t.v.backDirt.Register(PaneId(t.id, 5));
            t.v.panes[1].ClearLayer(0);
        }

        // ------------------------------------------------------------------ props
        void DoSpawnProp(int id, int item, Vector3 pos, Quaternion rot, bool broken, int tank, int slot, ulong holder, int ds, byte da,
            int content, int count)
        {
            if (props.TryGetValue(id, out var old))
            {
                if (old.v.dirt) DirtSurface.Registry.Remove(old.v.dirt.id);
                Destroy(old.v.gameObject);
                props.Remove(id);
            }
            var def = ItemDB.Get(item);
            if (def == null) return;
            bool dirt = def.cat == ItemCat.Decor || def.cat == ItemCat.Plant || def.cat == ItemCat.Equipment;
            var pv = PropView.Create(def.model, root, broken, dirt);
            pv.name = "Prop_" + id + "_" + def.name;
            if (def.scale != 1f) pv.transform.localScale = Vector3.one * def.scale;
            if (def.cat == ItemCat.Care && count <= 0) count = def.units; // a new tray is full (an empty one is gone)
            var p = new PropRt { id = id, def = def, v = pv, broken = broken, content = content, count = count, dirtSeed = ds,
                dirtAmt = da };
            var tag = pv.gameObject.AddComponent<PropTag>();
            tag.id = id;
            props[id] = p;
            if (pv.dirt != null)
            {
                pv.dirt.kind = def.cat == ItemCat.Equipment ? DirtKind.Grime : DirtKind.Algae;
                if (da > 0) pv.dirt.Generate(ds, da / 255f, pv.dirt.kind);
                pv.dirt.Register(PropDirtId(id));
            }
            if (holder != NoOne)
            {
                p.holder = holder;
                pv.transform.SetParent(root, false);
                pv.transform.position = pos;
                SetPropColliders(p, false);
            }
            else DoPlace(p, pos, rot, tank, slot);
            if (da > 0 && holder == NoOne && tank >= 0 && slot < 0 && PropArt.IsNatural(def.model) && tanks.TryGetValue(tank, out var st)
                && !st.shop)
                Scapes.Reachable(p, st.v);
            if (id >= nextPropId) nextPropId = id + 1;
            if (def.cat == ItemCat.Care) ShowTray(p);
            else if (Shelves.IsShelf(def.model)) { NavGrid.Invalidate(); Physics.SyncTransforms(); } // shoppers walk round it
        }

        void DoPlace(PropRt p, Vector3 pos, Quaternion rot, int tank, int slot)
        {
            p.holder = NoOne;
            p.flying = false;
            p.tank = tank;
            p.slot = slot;
            Transform parent = root;
            if (tank >= 0 && tanks.TryGetValue(tank, out var t))
            {
                parent = slot >= 0 ? t.v.slots[slot] : t.v.decorRoot;
            }
            p.T.SetParent(parent, false);
            if (slot >= 0) { p.T.localPosition = Vector3.zero; p.T.localRotation = Quaternion.identity; }
            else { p.T.position = pos; p.T.rotation = rot; }
            p.T.localScale = Vector3.one * p.def.scale;
            if (PropArt.IsNatural(p.def.model))
            {
                // (only water moves the leaves)
                TankRt wt = null;
                if (tank >= 0) tanks.TryGetValue(tank, out wt);
                p.v.rend.sharedMaterial = wt != null && !wt.Land ? NatArt.Mat : NatArt.Still;
                FallView.Home(p.v, wt != null && slot < 0 ? wt.v : null);
                DirtSurface.Glass(p.v, wt != null && PropArt.Get(p.def.model).bounds.max.y * p.def.scale < wt.v.spec.size.y ? wt.v : null);
            }
            SetPropColliders(p, true);
        }

        void SetPropColliders(PropRt p, bool on)
        {
            // (out of its tank: the leaves are whole again)
            if (p.v)
            {
                p.v.SetCol(on);
                if (!on && PropArt.IsNatural(p.def.model)) { DirtSurface.Glass(p.v, null); FallView.Home(p.v, null); }
            }
        }

        public PropRt PropAt(Collider c)
        {
            if (c == null) return null;
            var tag = c.GetComponentInParent<PropTag>();
            if (tag != null && props.TryGetValue(tag.id, out var p)) return p;
            return null;
        }

        public TankRt TankOf(Collider c)
        {
            if (c == null) return null;
            var tv = c.GetComponentInParent<TankView>();
            if (tv != null && tanks.TryGetValue(tv.index, out var t)) return t;
            return null;
        }

        /// <summary>The water in <paramref name="t"/> is too shallow for a fish of this size to swim in.</summary>
        public static bool Stranded(TankRt t, FishSpecies sp, bool shown)
        {
            // (land animals stand on their own feet)
            var v = t.v;
            if (v == null || sp.critter != null) return false;
            if (v.Viv)
                return (shown ? v.PoolTopLocal : v.PoolTopAt(t.level)) - v.BedY(v.PoolDeep.x, v.PoolDeep.z) < Mathf.Max(0.02f,
                    sp.length * 0.3f);
            float top = shown ? v.WaterTopLocal : v.glassBottom + v.spec.size.y * 0.92f * t.level;
            return top - v.baseY < Mathf.Max(0.025f, sp.length * 0.3f);
        }

        public PropRt EquipIn(TankRt t, EquipType e)
        {
            foreach (var p in props.Values) if (p.tank == t.id && p.slot == (int)e) return p;
            return null;
        }

        // ------------------------------------------------------------------ fish
        void DoSpawnFish(int uid, int sp, FC c, int cid, Vector3 pos, byte flags, float sick, bool dead, bool owned, bool stolen, bool hot)
        {
            if (fish.TryGetValue(uid, out var old))
            {
                if (old.v) Destroy(old.v.gameObject);
                fish.Remove(uid);
            }
            var s = FishDB.Get(sp);
            var a = new FishAgent { uid = uid, sp = s, pos = pos, flags = flags, sick = sick, owned = owned, yaw = (uid * 77) % 360 };
            a.state = dead ? FishState.Dead : FishState.Swim;
            var f = new FishRt { a = a, stolen = stolen };
            f.v = FishView.Create(s, root);
            f.v.name = "Fish_" + uid + "_" + s.name;
            fish[uid] = f;
            DoMoveFish(f, c, cid, pos, sick, dead, stolen, hot);
            if (uid >= nextFishId) nextFishId = uid + 1;
        }

        /// <summary>In a giant tank a fish is as long as it is in the sea, not as long as the scaled-up aquarium would make it:
        /// how many times its aquarium length (small reef fish 2.6x, sharks and rays 6x).</summary>
        public static float GiantFish(FishSpecies s) => Mathf.Lerp(2.6f, 6f, Mathf.InverseLerp(0.22f, 0.45f, s.length));

        void DoMoveFish(FishRt f, FC c, int cid, Vector3 pos, float sick, bool dead, bool stolen, bool hot)
        {
            // (a new home: start thinking afresh, on the ground)
            if (f.c != c || f.cid != cid)
            {
                f.a.mind = null;
                f.a.surf = 0;
                f.a.wet = 0;
            }
            f.a.sentSick = sick;
            f.c = c;
            f.cid = cid;
            f.a.sick = sick;
            f.stolen = stolen;
            f.hot = hot;
            f.a.state = dead ? FishState.Dead
                : c == FC.Tank ? FishState.Swim
                : c == FC.Floor ? FishState.Floor
                : c == FC.Bucket ? FishState.Bucket
                : c == FC.Pocket ? FishState.Pocket
                : FishState.Netted;
            f.a.pos = pos;
            f.netPos = pos;
            f.hasNet = false;
            f.a.dryTime = 0;
            Transform parent = root;
            TankRt t0 = null;
            if (c == FC.Tank && tanks.TryGetValue(cid, out t0)) parent = t0.v.fishRoot;
            f.v.transform.SetParent(parent, false);
            bool inGiant = c == FC.Tank && t0 != null && t0.v != null && t0.v.Giant;
            f.v.rate = inGiant ? 1.4f / Mathf.Sqrt(t0.v.K) : 1f;
            f.v.transform.localScale = Vector3.one * (inGiant ? GiantFish(f.a.sp) / t0.v.K : 1f);
            f.v.transform.localPosition = pos;
            f.v.dead = dead;
            f.v.pale = sick;
            f.v.wet = 0;
            f.v.held = c == FC.Net || c == FC.Bucket || c == FC.Bag;
            f.v.flopping = c == FC.Floor && !dead;
            f.v.viewModel = c == FC.Net && (ulong)cid == NetBoot.LocalId;
            bool visible = c == FC.Tank || c == FC.Floor || c == FC.Net || c == FC.Bucket;
            f.v.gameObject.SetActive(visible && c != FC.Gone);
            // landing on the floor: a first big flop off wherever it fell from
            f.floorVel = c == FC.Floor && !dead ? new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(1.2f, 2.4f),
                UnityEngine.Random.Range(-1.2f, 1.2f))
                : Vector3.zero;
        }

        public List<FishRt> FishIn(FC c, int cid)
        {
            var l = new List<FishRt>();
            foreach (var f in fish.Values) if (f.c == c && f.cid == cid) l.Add(f);
            return l;
        }

        public int CountFish(FC c, int cid)
        {
            int n = 0;
            foreach (var f in fish.Values) if (f.c == c && f.cid == cid) n++;
            return n;
        }

        // ------------------------------------------------------------------ fx
        public static void PlayFx(byte kind, Vector3 p, Vector3 d)
        {
            switch (kind)
            {
                case 0: Fx.Splash(p, d, 16); Sfx.At(SfxId.Splash, p); break;
                case 1: Fx.Sparkle(p, 10); Sfx.At(SfxId.Sparkle, p); break;
                case 2: Fx.Coins(p, 14); Sfx.At(SfxId.Coin, p); break;
                case 3: Fx.Stars(p, 10); Sfx.At(SfxId.Bonk, p); break;
                case 4: Fx.Smoke(p, 6); Sfx.At(SfxId.Pop, p); break;
                case 5: Fx.Dust(p, d, new Color(0.8f, 0.7f, 0.5f), 8); Sfx.At(SfxId.Pop, p); break;
                case 6: Fx.Bubbles(p, 8); Sfx.At(SfxId.Bubble, p); break;
                case 7:
                    Fx.Stars(p, 18);
                    Fx.Sparkle(p, 12);
                    Sfx.At(SfxId.HighFive, p);
                    break;
                case 8: Fx.Splash(p, d, 6); Sfx.At(SfxId.Slap, p); break;
                case 9: ShrinkBeam.Play(p, d); break;
                case 10: Rides.HonkFx(p, (PM)Mathf.RoundToInt(d.x)); break;
            }
        }

        // ------------------------------------------------------------------ per frame
        float airT;
        readonly Dictionary<int, ItemDef> ledTmp = new Dictionary<int, ItemDef>();
        // made on first use: Unity objects can't be created in a MonoBehaviour's field initializer (the editor throws)
        MaterialPropertyBlock glowMpb;
        static readonly int _GlowStrength = Shader.PropertyToID("_GlowStrength");
        /// <summary>The room lights were switched off with a light switch (resets on every location load).</summary>
        public bool lightsOff;

        /// <summary>Bubble rate per tank from its installed, working air gear (every peer derives it itself).</summary>
        void UpdateAir()
        {
            if (glowMpb == null) glowMpb = new MaterialPropertyBlock();
            foreach (var t in tanks.Values) if (t.v != null)
            {
                t.v.airRate = t.Land ? 0f : 3f;
                ledTmp[t.id] = null;
                if (t.Land)
                {
                    t.v.SetHeat(0, false);
                    t.v.SetMister(0);
                    t.v.pumpWant = 0;
                }
            }
            foreach (var p in props.Values)
            {
                // an LED only shines while it's plugged into a tank
                if (p.def != null && (p.def.equip == EquipType.Light || p.def.land && p.def.equip == EquipType.Heater) && p.v != null
                    && p.v.rend != null)
                {
                    bool shine = p.tank >= 0 && p.slot >= 0 && !p.broken;
                    p.v.rend.GetPropertyBlock(glowMpb);
                    glowMpb.SetFloat(_GlowStrength, shine ? 2.5f : 0.25f);
                    p.v.rend.SetPropertyBlock(glowMpb);
                }
                if (p.tank < 0 || p.slot < 0 || p.broken || p.def == null || !tanks.TryGetValue(p.tank, out var t) || t.v == null) continue;
                if (t.Land)
                {
                    if (p.def.equip == EquipType.Heater) t.v.SetHeat(p.def.tier, p.def.model != PM.TCeramicHeater);
                    else if (p.def.equip == EquipType.Filter) t.v.SetMister(p.def.tier);
                    else if (p.def.equip == EquipType.AirPump) t.v.pumpWant = Mathf.Max(1, p.def.tier);
                    else if (p.def.equip == EquipType.Light) ledTmp[t.id] = p.def;
                }
                else if (p.def.equip == EquipType.AirPump) t.v.airRate += 26f;
                else if (p.def.equip == EquipType.Filter) t.v.airRate += 9f;
                else if (p.def.equip == EquipType.Light) ledTmp[t.id] = p.def;
            }
            foreach (var t in tanks.Values)
            {
                if (t.v == null) continue;
                if (t.Land) t.v.SetPump(t.v.pumpWant);
                var d = ledTmp.TryGetValue(t.id, out var ld) ? ld : null;
                if (d != null) { var (c, k) = TankLight.Look(d.model); t.v.SetLed(true, c, k); }
                // the park's own floodlights and air curtain
                else if (t.v.Giant) { t.v.SetLed(true, new Color(0.8f, 0.92f, 1f), 1.5f); t.v.airRate = 34f; }
                else t.v.SetLed(false, Color.white, 1f);
                t.v.plantGlow = Plants.In(this, t.id)[(int)PlantFx.Glow] > 0;
            }
            ledTmp.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Locations.TickLights(dt);
            Tidy();
            TickShelfTags(dt);
            airT -= dt;
            if (airT <= 0) { airT = 0.5f; UpdateAir(); }
            // held props follow their holder's hand
            foreach (var p in props.Values)
            {
                if (p.holder != NoOne)
                {
                    var np = NetPlayer.Get(p.holder);
                    if (np != null)
                    {
                        var hp = np.HoldPoint(p);
                        p.T.position = Vector3.Lerp(p.T.position, hp.pos, 1f - Mathf.Exp(-25f * dt));
                        p.T.rotation = Quaternion.Slerp(p.T.rotation, hp.rot, 1f - Mathf.Exp(-20f * dt));
                    }
                }
                else if (p.flying) FlyProp(p, dt);
            }
            if (IsServer) RunSpills(); // outside the loop: a bursting bag removes its prop
            // fish visuals
            foreach (var f in fish.Values)
            {
                var a = f.a;
                if (f.v == null) continue;
                if (f.c == FC.Tank)
                {
                    if (!IsServer && f.hasNet)
                    {
                        float k = 1f - Mathf.Exp(-8f * dt);
                        a.pos = Vector3.Lerp(a.pos, f.netPos, k);
                        a.yaw = Mathf.LerpAngle(a.yaw, f.netYaw, k);
                        a.pitch = Mathf.LerpAngle(a.pitch, f.netPitch, k);
                    }
                    f.v.transform.localPosition = a.pos;
                    var want = a.state == FishState.Dead ? Quaternion.Euler(0, a.yaw, 0) : FishSim.Rot(a);
                    f.v.transform.localRotation =
                        a.sp.critter != null ? Quaternion.Slerp(f.v.transform.localRotation, want, 1f - Mathf.Exp(-9f * dt))
                            : want; // (up a wall in one smooth move)
                    f.v.swimSpeed01 = a.speed01;
                    // too little water to swim in: lying on its side on the gravel, flopping
                    bool stranded = a.state != FishState.Dead && tanks.TryGetValue(f.cid, out var st) && Stranded(st, a.sp, true);
                    if (f.v.flopping != stranded) f.v.flopping = stranded;
                    f.v.puff = a.puff;
                    f.v.wet = a.wet;
                    if (a.state == FishState.Dead && tanks.TryGetValue(f.cid, out var t))
                    {
                        // dead fish float to the top (or sink if water is gone)
                        // (on land it stays where it is)
                        float top = t.Dry ? -9f : t.v.FloatLocal - 0.02f;
                        if (t.Land && a.sp.critter != null) continue;
                        a.pos.y = Mathf.MoveTowards(a.pos.y, Mathf.Max(t.v.baseY + 0.03f, top), dt * 0.08f);
                    }
                }
                else if (f.c == FC.Net)
                {
                    var np = NetPlayer.Get((ulong)f.cid);
                    if (np != null)
                    {
                        var hp = np.NetBagPoint();
                        bool wet = np.NetInWorld;
                        int idx = 0;
                        foreach (var o in fish.Values)
                        {
                            if (o == f) break;
                            if (o.c == FC.Net && o.cid == f.cid) idx++;
                        }
                        // in the water the catch wriggles around inside the bag, out of it the fish flop
                        var wig = wet
                            ? new Vector3(Mathf.Sin(Time.time * 3.1f + idx) * 0.03f, Mathf.Sin(Time.time * 2.3f + idx * 2) * 0.02f, 0)
                            : Vector3.zero;
                        f.v.transform.position = hp.pos + hp.rot * (new Vector3((idx - 1) * 0.04f, 0, 0) + wig);
                        f.v.transform.rotation = hp.rot * Quaternion.Euler(0, 90 + (wet ? Mathf.Sin(Time.time * 4f + idx) * 30f : 0), 0);
                        f.v.flopping = !wet || a.sp.critter != null && Mathf.Sin(Time.time * 0.9f + a.uid) > -0.3f;
                        if (wet) f.v.swimSpeed01 = 1f;
                        f.v.viewModel = np.IsOwner && !wet;
                    }
                }
                else if (f.c == FC.Bucket)
                {
                    if (props.TryGetValue(f.cid, out var b) && a.sp.critter != null) { InCarrier(f, b); continue; }
                    if (props.TryGetValue(f.cid, out b))
                    {
                        int pct = BucketPct(b);
                        if (pct < BucketLow)
                        {
                            // no water: lying on the bottom, flopping
                            float k = (f.a.uid % 5) * 1.256f;
                            f.v.transform.position = b.T.TransformPoint(new Vector3(Mathf.Cos(k) * 0.05f, 0.04f, Mathf.Sin(k) * 0.05f));
                            f.v.transform.rotation = b.T.rotation * Quaternion.Euler(0, k * Mathf.Rad2Deg, 0);
                            f.v.flopping = true;
                        }
                        else
                        {
                            float ang = Time.time * (0.6f + (f.a.uid % 5) * 0.2f) + f.a.uid;
                            float top = PropView.BucketWaterY(pct / 100f) - 0.04f;
                            float y = Mathf.Min(0.17f + (f.a.uid % 3) * 0.03f, top - (f.a.uid % 3) * 0.02f);
                            f.v.transform.position =
                                b.T.TransformPoint(new Vector3(Mathf.Cos(ang) * 0.07f, Mathf.Max(0.05f, y), Mathf.Sin(ang) * 0.07f));
                            f.v.transform.rotation = b.T.rotation * Quaternion.Euler(0, -ang * Mathf.Rad2Deg, 0);
                            f.v.flopping = false;
                            f.v.swimSpeed01 = 0.2f;
                        }
                    }
                    else f.v.gameObject.SetActive(false);
                }
                else if (f.c == FC.Floor)
                {
                    if (a.sp.critter != null) { Scurry(f, dt); continue; }
                    // flop around on the floor
                    if (a.state != FishState.Dead)
                    {
                        f.floorVel.y -= 9.8f * dt;
                        var pos = f.v.transform.position + f.floorVel * dt;
                        if (Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var hit, 0.32f, Layers.Solid,
                            QueryTriggerInteraction.Ignore))
                        {
                            pos.y = hit.point.y + 0.02f;
                            if (UnityEngine.Random.value < dt * 2.5f)
                                f.floorVel = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(1.2f, 2.0f),
                                    UnityEngine.Random.Range(-0.6f, 0.6f));
                            else f.floorVel = Vector3.zero;
                        }
                        f.v.transform.position = pos;
                        f.v.transform.rotation = Quaternion.Euler(0, a.uid * 40 + Time.time * 60,
                            90 + Mathf.Sin(Time.time * 18 + a.uid) * 25);
                    }
                }
            }
            if (IsServer) ServerUpdate(dt);
        }

        void LateUpdate()
        {
            if (IsServer) Flush();
        }

        /// <summary>Server: a resting point for a prop near <paramref name="want"/> that is inside the level: never on the far
        /// side of a wall from <paramref name="safeFrom"/> (a point known to be in the room) and always on a floor. Falls back
        /// to the floor under <paramref name="safeFrom"/>.</summary>
        public static Vector3 SafeGround(Vector3 want, Vector3 safeFrom)
        {
            if (Physics.Linecast(safeFrom, want, out var wall, Layers.World, QueryTriggerInteraction.Ignore))
                want = wall.point + (safeFrom - wall.point).normalized * 0.14f;
            // (a ray that starts inside something misses it: then it would find the ground under the floor)
            if (!Physics.CheckSphere(want + Vector3.up * 0.25f, 0.03f, Layers.World, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(want + Vector3.up * 0.25f, Vector3.down, out var down, 6f, Layers.Ground, QueryTriggerInteraction.Ignore)
                && down.point.y > safeFrom.y - 3f)
                return down.point;
            if (Physics.Raycast(safeFrom + Vector3.up * 0.1f, Vector3.down, out down, 6f, Layers.Ground, QueryTriggerInteraction.Ignore))
                return down.point;
            return safeFrom;
        }

        /// <summary>Server: the chest of a player (or the hold point if they're gone): a safe 'inside the room' reference.</summary>
        public Vector3 ChestOf(ulong who, Vector3 fallback)
        {
            var np = NetPlayer.Get(who);
            return np != null ? np.transform.position + Vector3.up * 1.0f : fallback;
        }

        void FlyProp(PropRt p, float dt)
        {
            p.flyT += dt;
            p.vel.y -= 9.8f * dt;
            var from = p.T.position;
            var to = from + p.vel * dt;
            p.T.Rotate(new Vector3(300, 120, 0) * dt, Space.Self);
            if (Physics.Linecast(from, to, out var hit, Layers.Solid, QueryTriggerInteraction.Ignore) || p.flyT > 4f)
            {
                p.flying = false;
                if (IsServer)
                {
                    // back off the surface it hit (never rest half inside a wall), then settle on what's below
                    Vector3 land = hit.collider != null ? hit.point + hit.normal * 0.12f : to;
                    land = SafeGround(land, p.flySafe);
                    float yaw = p.T.eulerAngles.y;
                    var w = E(Op.PropPlace);
                    w.I(p.id).V(land).Q(Quaternion.Euler(0, yaw, 0)).I(-1).I(-1);
                    E(Op.Sound).B((byte)SfxId.Thud).V(land);
                    Commit();
                    QueueSpill(p, hit.collider != null ? hit.point : to, false); // a bucket empties, a fish bag bursts
                }
                else p.T.position = hit.collider != null ? hit.point : to;
            }
            else p.T.position = to;
            if (IsServer && p.flying) ServerCheckBonk(p);
        }
    }

    public class PropTag : MonoBehaviour { public int id; }
}

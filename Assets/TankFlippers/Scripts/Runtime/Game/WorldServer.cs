using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public static class Cmd
    {
        public const byte Hold = 1, Place = 2, Throw = 3, Open = 4, NetSwing = 5, NetRelease = 6, NetPocket = 7, NetFromPocket = 8,
            NetScoop = 9, Water = 10, Murk = 11, Unmount = 12, Install = 13, Interact = 15, Buy = 16, AcceptJob = 17,
            PayDebt = 18, Spray = 37, Shove = 38, Chat = 19, BagRelease = 20, Feed = 21, Strokes = 22, DropAll = 23, NetDrop = 24,
            ReadMsg = 25, Sleep = 26,
            RenameShop = 27, SellTank = 28, Travel = 29, NetSlap = 30, Abandon = 31, PlaceTank = 32, BuyFish = 33, HighFive = 34,
            NetCatch = 39, HoseGrab = 40, HoseDrop = 41, NpcGag = 42, Stomp = 43, Perk = 44, Scoop = 45, Pour = 46, Unfold = 47, Fold = 48,
            TableTurn = 49, Shelve = 50, BayBuy = 51, Night = 52, Unboard = 53, Poach = 54,
            VanSeat = 55, VanLeave = 56, VanPose = 57, VanHonk = 58, StoreBuy = 59, CustomOrder = 60, Bench = 61, Tiny = 62,
            Bucket = 63, Mop = 64, Chest = 65, Heist = 66, Lift = 67, SetShelf = 68, PackShelf = 69, CareUse = 70, Look = 71, Backdrop = 72,
            Mist = 73, FishLine = 91, Radio = 90;
    }

    public partial class World
    {
        public readonly HashSet<int> jobFish = new HashSet<int>();
        int jobStockTotal; // setup jobs: fish delivered in bags
        public readonly HashSet<int> jobDecorNew = new HashSet<int>();
        public readonly HashSet<int> jobJunk = new HashSet<int>();
        public readonly Dictionary<int, int> jobSlotsNeeded = new Dictionary<int, int>(); // tank*8+slot -> 1
        /// <summary>The client's own decor / plants (prop id -> item id) and equipment slots (tank*8+slot -> item id):
        /// all of it must be back in a tank (working, for equipment) before the crew may drive home.</summary>
        public readonly Dictionary<int, int> jobDecorOrig = new Dictionary<int, int>(), jobSlotOrig = new Dictionary<int, int>();
        readonly HashSet<int> jobEquipIds = new HashSet<int>(), jobSlotTouched = new HashSet<int>();
        bool IsClientEquipment(PropRt p) => p != null && jobEquipIds.Contains(p.id);
        /// <summary>Replicated (network tail of Op.Meta): what still has to go back in, for the HUD and the van.</summary>
        public string jobOut = "";
        bool allCaughtOnce;
        /// <summary>Per fish / per tank job state, so a crew can do one tank after the other: fish that have been out of
        /// their tank at least once, tanks that were drained, tanks that were drained and then refilled.</summary>
        readonly HashSet<int> jobFishCaught = new HashSet<int>(), tanksDrained = new HashSet<int>(), tanksRefilled = new HashSet<int>();
        float taskTimer, fishStreamTimer, checksumTimer, waterSendTimer, shopperTimer;
        int customerNpc = -1;
        float customerStateT;
        bool customerWatching;
        public readonly List<(int item, int content, int count)> pendingDeliveries = new List<(int, int, int)>();
        readonly Dictionary<int, int> jobGravelOrig = new Dictionary<int, int>();
        readonly HashSet<int> jobGravelPoured = new HashSet<int>();
        readonly Dictionary<int, int> jobBack = new Dictionary<int, int>(); // setup jobs: tank -> the backdrop the client bought
        public byte[] shopData;
        readonly Dictionary<ulong, List<(int sp, float sick, bool stolen, FC c, bool hot)>> carry =
            new Dictionary<ulong, List<(int, float, bool, FC, bool)>>();

        // ------------------------------------------------------------------ server helpers
        public void S_Toast(string text, ToastKind k = ToastKind.Info, ulong to = NoOne)
        {
            E(Op.Toast).Str(text).I((int)k).U(to);
        }

        /// <summary>The host's radio changed its tune (<see cref="TF.Radio"/>): everybody hears it.</summary>
        public void S_Radio(Cue c) { c.Write(E(Op.Radio)); Commit(); }
        public void S_Popup(string title, string body, ulong to = NoOne) { E(Op.Popup).Str(title).Str(body).U(to); }

        /// <summary>Food in the water: everyone hurries over and weaves through the flakes, first at the surface, then deeper
        /// as they sink.</summary>
        void FeedFish(TankRt t, List<FishAgent> list, Bounds b, float dt)
        {
            bool on = t.feedT > 0;
            foreach (var a in list) a.eager = on && a.state == FishState.Swim;
            if (!on) return;
            t.feedT -= dt;
            float age = Feeding.MealTime - t.feedT, deep = Mathf.Max(0, age - 4f) * 0.032f;
            if (age < 0.6f) return; // the tin is just coming out
            foreach (var a in list)
            {
                if (a.state != FishState.Swim || a.retarget > dt * 2f && a.retarget < 1.6f && (a.target - a.pos).sqrMagnitude > 0.0015f)
                    continue;
                var p = t.feedAt + new Vector3(((float)srng.NextDouble() - 0.5f) * 0.2f, -0.008f - deep * (float)srng.NextDouble(),
                    ((float)srng.NextDouble() - 0.5f) * 0.2f);
                a.target = Vector3.Max(b.min, Vector3.Min(b.max, p));
                a.retarget = 0.45f + (float)srng.NextDouble() * 0.9f;
            }
        }

        public void S_Fx(byte kind, Vector3 p, Vector3 d) { E(Op.Fx).B(kind).V(p).V(d); }
        public void S_Sound(SfxId s, Vector3 p) { E(Op.Sound).B((byte)s).V(p); }
        public void S_Meta() { metaDirty = true; }
        bool metaDirty;
        /// <summary>Bump a career counter. Frequent ones (litres, sprays) ride along with the next Meta broadcast,
        /// at most every 2 s, instead of sending the whole Meta per command.</summary>
        public void S_Stat(Stat st, int n = 1) { Meta.I.stats[(int)st] += n; statsPending = true; }
        bool statsPending;
        float statsFlushT, litresAcc;
        readonly Dictionary<ulong, float> lastGag = new Dictionary<ulong, float>();

        void FlushMeta()
        {
            if (statsPending && Time.unscaledTime >= statsFlushT) metaDirty = true;
            if (!metaDirty) return;
            metaDirty = false;
            statsPending = false;
            statsFlushT = Time.unscaledTime + 2f;
            var mw = new W();
            Meta.I.Write(mw);
            E(Op.Meta).Bytes(mw.ToArray()).Str(jobOut ?? "");
        }

        public void S_LoadLocation(int loc, int seed)
        {
            E(Op.LoadLoc).I(epoch + 1).I(loc).I(seed);
            Commit();
            jobFish.Clear();
            jobDecorNew.Clear();
            jobJunk.Clear();
            jobSlotsNeeded.Clear();
            jobDecorOrig.Clear();
            jobSlotOrig.Clear();
            jobEquipIds.Clear();
            jobSlotTouched.Clear();
            jobOut = "";
            allCaughtOnce = false;
            jobFishCaught.Clear();
            tanksDrained.Clear();
            tanksRefilled.Clear();
            customerNpc = -1;
            shoppers.Clear();
            visitors.Clear();
            shopperTimer = 8f;
            jobGravelOrig.Clear();
            jobGravelPoured.Clear();
            jobBack.Clear();
            jobClimate.Clear();
            jobHome.Clear();
            jobPool.Clear();
            jobStockTotal = 0;
            jobBrought.Clear();
            loadNext = 0;
            ResetNightServer();
            nextPropId = 10000;
            nextFishId = 1;
            nextTankId = 0;
            nextNpcId = 1;
            Discovery.Info.where = Locations.Def(loc).name;
        }

        public TankRt S_SpawnTank(TankSpec spec, Vector3 pos, float yaw, float lvl, float murk, Water type, int ds, byte da, bool shop)
        {
            int id = nextTankId++;
            var w = E(Op.TankSpawn);
            w.I(id);
            WriteSpec(w, spec);
            w.V(pos).F(yaw).F(lvl).F(murk).B((byte)type).I(ds).B(da).Bo(shop);
            Commit();
            return tanks[id];
        }

        public PropRt S_SpawnProp(int item, Vector3 pos, Quaternion rot, bool broken = false, int tank = -1, int slot = -1, int ds = 0,
            byte da = 0, int content = -1, int count = 0, ulong holder = NoOne)
        {
            int id = nextPropId++;
            E(Op.PropSpawn).I(id).I(item).V(pos).Q(rot).Bo(broken).I(tank).I(slot).U(holder).I(ds).B(da).I(content).I(count);
            Commit();
            return props.TryGetValue(id, out var p) ? p : null;
        }

        public FishRt S_SpawnFish(int sp, FC c, int cid, Vector3 pos, float sick = 0, bool dead = false, bool owned = true,
            bool stolen = false, bool hot = false)
        {
            int uid = nextFishId++;
            E(Op.FishSpawn).I(uid).I(sp).B((byte)c).I(cid).V(pos).B(0).F(sick).Bo(dead).Bo(owned).Bo(stolen).Bo(hot);
            Commit();
            Dex(sp, 1);
            DexIfShop(sp, c, cid);
            return fish[uid];
        }

        public void S_MoveFish(FishRt f, FC c, int cid, Vector3 pos)
        {
            if (c != FC.Tank && jobFish.Contains(f.a.uid)) jobFishCaught.Add(f.a.uid); // counted even if it's put straight back
            // anything netted on a night job is stolen goods
            if (Locations.IsNight(locId) && (c == FC.Net || c == FC.Pocket || c == FC.Bucket)) f.hot = true;
            E(Op.FishMove).I(f.a.uid).B((byte)c).I(cid).V(pos).F(f.a.sick).Bo(f.a.state == FishState.Dead).Bo(f.stolen).Bo(f.hot);
            Commit();
            DexIfShop(f.a.sp.id, c, cid);
        }

        /// <summary>A fish only counts as obtained (Fishdex level 3) once it lives in one of your shop tanks:
        /// catching it on a job is level 2.</summary>
        void DexIfShop(int sp, FC c, int cid)
        {
            if (c == FC.Tank && tanks.TryGetValue(cid, out var t) && t.shop) Dex(sp, 3);
        }

        /// <summary>Loading the shop re-registers its fish silently (old saves get their shop fish as obtained).</summary>
        bool dexQuiet;

        public void S_RemoveFish(FishRt f) { E(Op.FishRemove).I(f.a.uid); Commit(); }
        public void S_RemoveProp(PropRt p) { E(Op.PropRemove).I(p.id); Commit(); }

        void S_Water(TankRt t)
        {
            E(Op.TankWater).I(t.id).F(t.level).F(t.murk).B((byte)((int)t.type | (t.Viv && t.v.spec.brack ? 64 : 0)));
            t.sentLevel = t.level;
            t.sentMurk = t.murk;
            Commit();
        }

        void Dex(int sp, byte lvl)
        {
            if (sp < 0 || sp >= Meta.I.dex.Length) return;
            if (Meta.I.dex[sp] < lvl)
            {
                Meta.I.dex[sp] = lvl;
                if (!dexQuiet)
                {
                    var n = FishDB.Get(sp).name;
                    if (lvl == 2) S_Toast("Fishdex: caught a " + n + "! Keep one in your shop to collect it.", ToastKind.Dex);
                    else if (lvl == 3) S_Toast("Fishdex: " + n + " added to your collection!", ToastKind.Dex);
                }
                S_Meta();
            }
        }

        public void Money(int delta, string why = null, Vector3? at = null)
        {
            Meta.I.money += delta;
            if (why != null)
                S_Toast((delta >= 0 ? "+$" : "-$") + Mathf.Abs(delta) + "  " + why, delta >= 0 ? ToastKind.Money : ToastKind.Bad);
            if (at.HasValue && delta > 0) S_Fx(2, at.Value, Vector3.up);
            S_Meta();
        }

        // ------------------------------------------------------------------ server tick
        void ServerUpdate(float dt)
        {
            if (locId < 0) return;
            var rng = srng;
            Gifts();
            if (Locations.IsNight(locId)) NightTick(dt);
            TownTick(dt);
            BenchTick(dt);
            TinyTick(dt);
            PuddleTick(dt);
            // tanks: water level animation & fish
            foreach (var t in tanks.Values)
            {
                bool filterOk = false;
                foreach (var p in props.Values)
                    if (p.tank == t.id && p.slot == (int)(t.Land ? EquipType.AirPump : EquipType.Filter) && !p.broken)
                        filterOk = true; // (a pool has a pump)
                if (t.pouring)
                {
                    t.gravelOut = Mathf.Max(0, t.gravelOut - dt / 2.4f);
                    if (t.gravelOut <= 0)
                    {
                        t.pouring = false;
                        if (t.v.gravel != null) { E(Op.DirtClear).I(epoch).I(t.v.gravel.id); Commit(); }
                        S_Fx(1, t.v.transform.TransformPoint(new Vector3(0, t.v.baseY + 0.05f, 0)), Vector3.up);
                        S_Toast("New floor: " + FloorArt.Get(t.v.spec.substrate & 63).name + "!", ToastKind.Good);
                    }
                    if (t.sentGravel - t.gravelOut > 0.06f || t.gravelOut <= 0) S_Gravel(t, t.v.spec.substrate & 63);
                }
                var lfx = Plants.In(this, t.id);
                float clearRate = (filterOk ? 0.004f : 0f) + 0.0025f * Plants.Stack(lfx[(int)PlantFx.ClearWater]);
                if (clearRate > 0 && t.level > 0.3f && t.murk > 0) t.murk = Mathf.Max(0, t.murk - dt * clearRate);
                t.plantAir = 1f + 0.8f * Plants.Stack(lfx[(int)PlantFx.MoreAir]);
                t.plantHeal = 1f + 1.5f * Plants.Stack(lfx[(int)PlantFx.Healing]);
                var list = new List<FishAgent>();
                foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id) list.Add(f.a);
                if (t.Land) { LandTick(t, list, dt); continue; }
                bool shallow = t.level < 0.3f;
                UpdateOxygen(t, filterOk, dt);
                // threat: nearest player net
                Vector3? threat = null;
                foreach (var np in NetPlayer.All)
                {
                    if (np.tool != (int)ToolId.Net) continue;
                    var lp = t.v.WorldToLocal(np.AimPoint);
                    if (t.v.SwimBoundsLocal.Contains(lp)) { threat = lp; break; }
                }
                if (!threat.HasValue && rides.Count > 0) threat = VehicleThreat(t); // fish scatter from a tiny diver's car / sub / boat
                var b = t.v.SwimBoundsLocal;
                if (t.level < 1f)
                {
                    float top = t.v.WaterTopLocal - 0.02f;
                    var mx = b.max;
                    mx.y = Mathf.Max(b.min.y + 0.02f, Mathf.Min(mx.y, top));
                    b.max = mx;
                }
                // out of air: everyone crowds the surface, gulping
                if (t.oxygen < 0.4f && t.level > 0.1f)
                    foreach (var a in list)
                        if (a.state == FishState.Swim && a.target.y < b.max.y - 0.04f)
                        {
                            a.target = new Vector3(a.target.x, b.max.y - 0.01f, a.target.z);
                            a.retarget = Mathf.Max(a.retarget, 1.5f);
                        }
                FeedFish(t, list, b, dt);
                var lost = list.FindAll(a => a.sp.critter != null); // land animals in an aquarium (somebody filled it with them inside)
                if (lost.Count > 0)
                {
                    list.RemoveAll(a => a.sp.critter != null);
                    CritterSim.Step(this, t, lost, dt, threat, rng);
                }
                FishSim.Step(list, b, t.v.Giant ? dt * 1.25f / Mathf.Sqrt(t.v.K) : dt, threat, shallow, rng); // (the giants cruise)
                list.AddRange(lost);
                int strandedN = 0;
                foreach (var a in list)
                {
                    var f = fish[a.uid];
                    if (a.state == FishState.Dead) continue;
                    bool wrongWater =
                        !(a.sp.water == t.type || (t.type == Water.Brackish && a.sp.water != Water.None) || a.sp.water == Water.None);
                    if (t.type == Water.Brackish && a.sp.water != Water.Brackish) wrongWater = Time.time % 3 < 1.5f;
                    bool stranded = Stranded(t, a.sp, false);
                    if (stranded)
                    {
                        // lying on the gravel: it flops about a bit and doesn't last long
                        strandedN++;
                        a.dryTime += dt;
                        a.pos.y = t.v.baseY + 0.012f;
                        a.pitch = 0;
                        a.speed01 = 0;
                        a.vel = Vector3.zero;
                        if (rng.NextDouble() < dt * 1.5)
                        {
                            var inner = t.v.spec.size * 0.5f;
                            a.pos.x = Mathf.Clamp(a.pos.x + ((float)rng.NextDouble() - 0.5f) * 0.08f, -inner.x + 0.04f, inner.x - 0.04f);
                            a.pos.z = Mathf.Clamp(a.pos.z + ((float)rng.NextDouble() - 0.5f) * 0.08f, -inner.z + 0.04f, inner.z - 0.04f);
                            a.yaw += ((float)rng.NextDouble() - 0.5f) * 120f;
                        }
                    }
                    else if (a.sp.critter != null) a.dryTime = 0;
                    else if (shallow) a.dryTime = Mathf.Min(a.dryTime + dt * 0.3f, 40f);
                    else a.dryTime = Mathf.Max(0, a.dryTime - dt);
                    float oldSick = a.sick;
                    float hardy = Meta.I.HardyMul;
                    if (wrongWater && t.level > 0.05f) a.sick += dt / 45f * hardy;
                    if (stranded && a.dryTime > 2f) a.sick += dt / (11f + a.uid % 7) * hardy; // ~13–19 s on dry gravel
                    else if (a.dryTime > 20f) a.sick += dt / 60f * hardy;              // long in very shallow water
                    bool noAir = t.oxygen <= 0f && t.level > 0.1f && !stranded;
                    if (noAir) a.sick += dt / (8f + a.uid % 9) * hardy;                // 8–16 s each, not all in the same second
                    if (a.sick > 0 && !wrongWater && a.dryTime <= 0 && !noAir) a.sick = Mathf.Max(0, a.sick - dt / 120f * t.plantHeal);
                    if (Mathf.Abs(a.sick - oldSick) > 0.05f || (a.sick >= 1f))
                    {
                        if (a.sick >= 1f)
                            KillFish(f, wrongWater
                                ? (a.sp.critter != null ? "it can't swim" : "wrong water")
                                : stranded ? "stranded without water"
                                : noAir ? "no air"
                                : "no water");
                        else S_MoveFish(f, f.c, f.cid, a.pos);
                    }
                }
                if (strandedN > 0 && Time.time - t.strandWarnAt > 20f)
                {
                    t.strandWarnAt = Time.time;
                    S_Toast(strandedN + (strandedN == 1 ? " fish is" : " fish are") + " flopping on dry gravel! Refill fast or net "
                        + (strandedN == 1 ? "it" : "them") + " out!", ToastKind.Bad);
                }
            }
            // fish outside tanks
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if (f.a.state == FishState.Dead) continue;
                if (f.c == FC.Floor)
                {
                    if (f.a.sp.critter != null) { f.a.dryTime = 0; continue; } // (it's having the time of its life)
                    f.a.dryTime += dt * Meta.I.HardyMul;
                    if (f.a.dryTime > 22f) KillFish(f, "flopped too long");
                }
                else if (f.c == FC.Bucket) BucketFishTick(f, dt);
                else if (f.c == FC.Net)
                {
                    if (f.a.sp.critter != null) { f.a.dryTime = 0; continue; }
                    f.a.dryTime += dt;
                    if (f.a.dryTime > 30f && (int)(f.a.dryTime * 2) % 10 == 0)
                    {
                        f.a.sick = Mathf.Min(1, f.a.sick + 0.1f);
                        S_MoveFish(f, f.c, f.cid, f.a.pos);
                        if (f.a.sick >= 1) KillFish(f, "kept in the net too long");
                        else S_Toast("A fish in your net needs water!", ToastKind.Warn, (ulong)f.cid);
                    }
                }
            }
            // water level changes
            waterSendTimer += dt;
            if (waterSendTimer > 0.1f)
            {
                waterSendTimer = 0;
                foreach (var t in tanks.Values) if (Mathf.Abs(t.level - t.sentLevel) > 0.004f || Mathf.Abs(t.murk - t.sentMurk) > 0.01f)
                    S_Water(t);
            }
            // fish stream
            fishStreamTimer += dt;
            if (fishStreamTimer > 0.1f && NetGame.I != null)
            {
                fishStreamTimer = 0;
                var list = new List<FishRt>();
                foreach (var f in fish.Values) if (f.c == FC.Tank) list.Add(f);
                for (int start = 0; start < list.Count; start += 60)
                {
                    int n = Mathf.Min(60, list.Count - start);
                    var w = new W();
                    w.I(epoch);
                    w.U16((ushort)n);
                    for (int k = start; k < start + n; k++)
                    {
                        var a = list[k].a;
                        w.I(a.uid).S((short)Mathf.Clamp(a.pos.x * 2000, -32000, 32000)).S((short)Mathf.Clamp(a.pos.y * 2000, -32000, 32000))
                            .S((short)Mathf.Clamp(a.pos.z * 2000, -32000, 32000)).B((byte)(Mathf.Repeat(a.yaw, 360) / 360f * 255))
                            .B((byte)((Mathf.Clamp(a.pitch, -60, 60) + 60) / 120f * 255)).B((byte)(Mathf.Clamp01(a.speed01) * 255))
                            .B((byte)(Mathf.Clamp01(a.puff) * 255)).B(a.surf > 0 ? a.surf : a.wet);
                    }
                    NetGame.I.SendFish(w.ToArray());
                }
            }
            // tasks
            taskTimer += dt;
            if (taskTimer > 0.5f) { taskTimer = 0; EvaluateTasks(); }
            if (Meta.I.job != null && locId != 0) Meta.I.jobTime += dt;
            // dirt checksums
            checksumTimer += dt;
            if (checksumTimer > 4f && NetGame.I != null)
            {
                checksumTimer = 0;
                var w = new W();
                w.I(epoch);
                w.U16((ushort)DirtSurface.Registry.Count);
                foreach (var kv in DirtSurface.Registry) w.I(kv.Key).U(kv.Value.Checksum());
                NetGame.I.SendChecksums(w.ToArray());
            }
            for (int i = 0; i < hoseHolder.Length; i++)
                if (hoseHolder[i] != NoOne && NetPlayer.Get(hoseHolder[i]) == null)
                {
                    E(Op.Hose).B((byte)i).U(NoOne);
                    Commit();
                }
            ServerNpcs(dt);
            FlushMeta();
        }

        /// <summary>Air in a tank: a working air pump keeps it topped up. Unplug it (with fish inside) and the fish
        /// use it up: about 40–100 s depending on how many there are, twice that with a running filter.</summary>
        void UpdateOxygen(TankRt t, bool filterOk, float dt)
        {
            var pump = EquipIn(t, EquipType.AirPump);
            bool pumpOk = pump != null && !pump.broken;
            if (pumpOk) t.airOut = false;
            int alive = 0;
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.state != FishState.Dead) alive++;
            float secs = -1;
            if (t.airOut && alive > 0 && t.level > 0.1f)
            {
                float life = Mathf.Clamp(100f - alive * 5f, 40f, 100f) * (filterOk ? 2f : 1f) * t.plantAir;
                t.oxygen = Mathf.Max(0, t.oxygen - dt / life);
                secs = t.oxygen * life;
                if (t.oxygen < 0.35f && t.oxygen > 0 && Time.time - t.gaspWarnAt > 25f)
                {
                    t.gaspWarnAt = Time.time;
                    S_Toast("The fish are gasping for air! Plug an air pump back in!", ToastKind.Bad);
                }
            }
            else t.oxygen = Mathf.Min(1f, t.oxygen + dt * (pumpOk ? 0.1f : 0.03f));
            t.airSecondsLeft = secs;
            if (Mathf.Abs(t.oxygen - t.sentOxygen) > 0.02f || t.airOut != t.sentAirOut || t.oxygen >= 1f && t.sentOxygen < 1f
                || t.oxygen <= 0f && t.sentOxygen > 0f)
            {
                t.sentOxygen = t.oxygen;
                t.sentAirOut = t.airOut;
                E(Op.Air).I(t.id).B((byte)Mathf.RoundToInt(t.oxygen * 255)).Bo(t.airOut)
                    .U16((ushort)(secs < 0 ? 65535 : Mathf.Clamp(Mathf.RoundToInt(secs), 0, 65534)));
                Commit();
            }
        }

        // ------------------------------------------------------------------ workshop
        static W WriteParts(W w, int id, List<Part> parts)
        {
            w.I(id).B((byte)parts.Count);
            foreach (var pt in parts) w.I(pt.item).V(pt.pos).Q(pt.rot);
            return w;
        }

        public void S_Parts(PropRt p, List<Part> parts) { WriteParts(E(Op.PropParts), p.id, parts); Commit(); }

        /// <summary>Decor Studio: every piece on the mat becomes part of one new decor piece, as arranged.</summary>
        void Glue(ulong from, PropRt held)
        {
            if (held != null)
            {
                S_Toast("Put the " + Workshop.Name(held) + " down on the mat first [LMB], arranged how you like.", ToastKind.Info, from);
                return;
            }
            var pieces = Workshop.DecoPieces(this);
            if (pieces.Count < 2)
            {
                S_Toast("Arrange at least two decorations, stones or plants on the mat (stack them!), then glue them into one piece.",
                    ToastKind.Info, from);
                return;
            }
            foreach (var p in pieces)
            {
                if (p.v.dirt == null) continue;
                float c = p.v.dirt.LayerAbsClean01(0);
                if (c < 0.8f)
                {
                    S_Toast("Glue won't stick to grime: clean the " + Workshop.Name(p) + " first (" + Mathf.RoundToInt(c * 100)
                        + "% clean).", ToastKind.Warn, from);
                    return;
                }
            }
            // origin: under the middle of the pieces, on the mat, facing like the table
            var st = info.decoTable;
            Vector3 mid = Vector3.zero;
            foreach (var p in pieces) mid += p.T.position;
            mid /= pieces.Count;
            var lm = st.InverseTransformPoint(mid);
            lm.y = Workshop.DecoTop;
            var origin = st.TransformPoint(lm);
            var orot = Quaternion.Euler(0, st.eulerAngles.y + 180f, 0); // faces the person at the table
            var inv = Matrix4x4.TRS(origin, orot, Vector3.one).inverse;
            var parts = new List<Part>();
            foreach (var p in pieces)
            {
                var pm = Matrix4x4.TRS(p.T.position, p.T.rotation, Vector3.one);
                if (p.parts != null) foreach (var sub in p.parts) Add(pm * Matrix4x4.TRS(sub.pos, sub.rot, Vector3.one), sub.item);
                else Add(pm, p.def.id);
            }
            void Add(Matrix4x4 world, int item)
            {
                var m = inv * world;
                parts.Add(new Part { item = item, pos = m.GetColumn(3), rot = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)) });
            }
            if (parts.Count > Workshop.MaxParts)
            {
                S_Toast("Too many pieces: " + parts.Count + " (max " + Workshop.MaxParts + "). Take a few off the mat.", ToastKind.Warn,
                    from);
                return;
            }
            foreach (var p in pieces) S_RemoveProp(p);
            var c2 = S_SpawnProp(ItemDB.Creation, origin, orot);
            S_Parts(c2, parts);
            S_Sound(SfxId.Sparkle, origin);
            S_Fx(1, origin + Vector3.up * 0.15f, Vector3.up);
            S_Fx(5, origin + Vector3.up * 0.1f, Vector3.up);
            Meta.I.xp += 10;
            S_Meta();
            S_Toast("You made: " + Workshop.CreationName(parts) + "! Worth about $" + Workshop.Value(c2) + ", beauty " + Workshop.Beauty(c2)
                + ". Shoppers love handmade decor.", ToastKind.Good);
        }

        /// <summary>FishBay orders ship straight away: new gear in its box, used gear as it is (grime and all).</summary>
        void BayDeliver(FishBay.Listing l)
        {
            var d = ItemDB.Get(l.item);
            if (d == null) return;
            if (l.cond == BayCond.PartsLot) { Meta.I.supplies[1] += 3; return; }
            bool broken = l.cond == BayCond.ForParts || (l.scam && d.cat == ItemCat.Equipment);
            int dirt = l.scam ? 255 : l.dirt;
            if (l.cond == BayCond.New && !l.scam || l.cond == BayCond.Mystery)
            {
                if (locId == 0) S_SpawnProp(ItemDB.Package, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.id, 1);
                else pendingDeliveries.Add((ItemDB.Package, d.id, 1));
            }
            else if (locId == 0)
                S_SpawnProp(d.id, DeliveryPoint(), Quaternion.Euler(0, srng.Next(0, 360), 0), broken, -1, -1, srng.Next(1, 9999),
                    (byte)dirt);
            else pendingDeliveries.Add((-2, d.id, broken ? 1 : 0));
            if (l.scam)
                Meta.I.AddMsg(l.seller,
                    Pick("lol it worked when i packed it. no refunds", "item was perfect when it left me!! 1 star for YOU",
                        "pls dont leave bad feedback my cat ate the instructions", "sold as seen. what you see is what you get :)"));
        }

        /// <summary>One-off presents from Great-Uncle Barnaby as you level up.</summary>
        void Gifts()
        {
            var m = Meta.I;
            if (m.tutorialDone && (m.gifts & 2) == 0)
            {
                m.gifts |= 2;
                m.AddMsg("Great-Uncle Barnaby",
                    "I cleared my dusty old stock off the shop floor, there's room for yours now! I've sent you a flat-packed shelf and a tray of Sunny Flakes. Carry the shelf where you want it, put it up, then set the tray on it with [E]. Customers buy it tin by tin. AquaMart has more under Care and Setup, and wallpaper under Interior!");
                var sb = ItemDB.ByModel(PM.ShelfBoxSmall);
                var fl = ItemDB.ByModel(PM.CareFlakes);
                if (locId == 0) { DeliverNow(sb, 1); DeliverNow(fl, 1); }
                else { pendingDeliveries.Add((-1, sb.id, 1)); pendingDeliveries.Add((-2, fl.id, 0)); }
                S_Toast("Barnaby sent you a shelf and something to put on it! Check your messages.", ToastKind.Good);
                S_Meta();
            }
            if (!m.tutorialDone || (m.gifts & 1) != 0 || m.Level < 2) return;
            m.gifts |= 1;
            m.AddMsg("Great-Uncle Barnaby",
                "Level 2! I'm proud of you, kiddo. I've sent you my old cleaning table: it's the fancy suitcase in the back room. Unfold it (hold it, press F), clamp an ornament in the gimbal and scrub away. Gets into every nook.");
            var d = ItemDB.Get(ItemDB.TableCase);
            if (locId == 0) DeliverNow(d, 1); else pendingDeliveries.Add((-1, d.id, 1));
            S_Toast("Barnaby sent you a present! Check your messages.", ToastKind.Good);
            S_Meta();
        }

        void S_Gravel(TankRt t, int sub)
        {
            t.sentGravel = t.gravelOut;
            E(Op.Gravel).I(t.id).B((byte)sub).B((byte)Mathf.RoundToInt(t.gravelOut * 255));
            Commit();
        }

        /// <summary>A backdrop panel in hand goes up in a tank: your own at any time (what was there comes back into your hands), a
        /// client's new tank where they bought one.</summary>
        void PutUpBackdrop(ulong from, int id, int tid)
        {
            if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.backdrop < 0) return;
            if (!tanks.TryGetValue(tid, out var t) || t.v == null || t.v.spec.Pond) return;
            var np = NetPlayer.Get(from);
            if (np == null
                || Vector3.Distance(np.transform.position, t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f
                    + 2.5f)
                return;
            int type = p.def.backdrop, old = t.v.spec.background;
            bool mine = locId == 0 && t.shop, ordered = jobBack.TryGetValue(tid, out int want);
            if (!mine && !ordered)
            {
                S_Toast("The client likes the wall they have. Yours goes into your own tanks.", ToastKind.Warn, from);
                return;
            }
            if (!mine && want != type)
            {
                S_Toast("The client ordered the " + BackArt.Get(want).name + " for this one.", ToastKind.Warn, from);
                return;
            }
            if (type > 0 && BackArt.IsLand(type) != t.Land)
            {
                S_Toast(t.Land ? "That one is made for aquariums. Terrariums get cork, clay and jungle (AquaMart > Setup)."
                    : "That wall is made for terrariums. It would fall apart in water.", ToastKind.Warn, from);
                return;
            }
            if (old == type)
            {
                S_Toast(type == 0 ? "There's nothing behind this tank already." : "That's the one it already has.", ToastKind.Info, from);
                return;
            }
            foreach (var d in tiny.Values) if (d.tank == tid && d.state == 3)
            {
                S_Toast("There's a diver in there! Out first.", ToastKind.Warn, from);
                return;
            }
            S_RemoveProp(p);
            E(Op.Backdrop).I(tid).B((byte)type);
            Commit();
            Physics.SyncTransforms();
            ClearOfWall(t);
            t.map = null; // (new ledges to climb)
            S_Sound(SfxId.Place, t.v.transform.position + Vector3.up);
            S_Sound(SfxId.Thud, t.v.transform.position + Vector3.up);
            if (BackArt.Get(type).wall && t.level > 0.2f) { t.murk = Mathf.Clamp01(t.murk + 0.08f); S_Water(t); }
            S_Toast(type == 0 ? "Bare glass. Very modern." : "The " + BackArt.Get(type).name + " is up!", ToastKind.Good, from);
            if (mine && old > 0)
                S_SpawnProp(ItemDB.BackItem(old), np.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 0,
                    from);
            S_Stat(Stat.DecorPlaced);
        }

        /// <summary>Decor, snails and crust that the new wall would swallow move out in front of it.</summary>
        void ClearOfWall(TankRt t)
        {
            foreach (var p in new List<PropRt>(props.Values))
            {
                if (p.tank != t.id || p.slot >= 0 || p.holder != NoOne) continue;
                var lp = t.v.WorldToLocal(p.T.position);
                var to = InFront(t.v, p.def, lp);
                if (to.z > lp.z + 0.002f)
                {
                    E(Op.PropPlace).I(p.id).V(t.v.LocalToWorld(to)).Q(p.T.rotation).I(t.id).I(-1);
                    Commit();
                }
            }
            foreach (var g in new List<GrowthRt>(growths.Values))
            {
                if (g.tank != t.id
                    || g.pos.z > t.v.BackZ(g.pos.x, 0.02f, g.pos.y - 0.02f, g.pos.y + 0.02f) + 0.004f && Seated(t, g.pos, g.nrm))
                    continue;
                if (GrowthSpot(t, g.kind, out var np, out var nn)) E(Op.Growth).B(3).I(g.id).V(np).V(nn);
                else E(Op.Growth).B(2).I(g.id).B(0);
                Commit();
            }
        }

        /// <summary>A spot for a decoration (tank space) that keeps it out of a sculpted back wall.</summary>
        static Vector3 InFront(TankView v, ItemDef d, Vector3 lp)
        {
            if (v.backDirt == null) return lp;
            var e = PropArt.Get(d.model).bounds.extents * d.scale;
            float back = v.BackZ(lp.x, Mathf.Max(e.x, e.z) * 0.75f, v.baseY, v.baseY + e.y * 2f) + Mathf.Min(e.x, e.z) * 0.8f;
            lp.z = Mathf.Max(lp.z, Mathf.Min(back, v.spec.size.z * 0.5f - Mathf.Min(0.05f + e.z * 0.5f, v.spec.size.z * 0.3f)));
            return lp;
        }

        /// <summary>Why this player can't scoop gravel out of this tank right now (null = go ahead).</summary>
        string GravelBlock(ulong from, TankRt t)
        {
            var np = NetPlayer.Get(from);
            if (np == null || t.v.spec.Pond) return "";
            bool allowed = (locId == 0 && t.shop) || (Meta.I.job != null && Meta.I.job.Has(Task.GravelSwap));
            if (!allowed) return "The client didn't ask for new gravel. Leave it in!";
            if (Vector3.Distance(np.transform.position, t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f + 2.2f)
                return "";
            if (t.level > 0.08f) return "Drain the tank first: you can't scoop gravel out of a full tank.";
            if (CountAlive(t.id) > 0) return t.Land ? "Catch the animals first!" : "Catch the fish first!";
            foreach (var p in props.Values)
                if (p.tank == t.id && p.slot < 0 && p.holder == NoOne && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                    return "Take the decorations and plants out first (" + p.def.name + ").";
            return null;
        }

        public int CountAlive(int tankId)
        {
            int n = 0;
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == tankId && f.a.state != FishState.Dead) n++;
            return n;
        }

        void KillFish(FishRt f, string why)
        {
            f.a.state = FishState.Dead;
            f.a.sick = 1;
            S_MoveFish(f, f.c, f.cid, f.a.pos);
            Meta.I.fishDied++;
            S_Toast("Oh no! " + f.a.sp.name + " died (" + why + ").", ToastKind.Bad);
            S_Sound(SfxId.Sad, f.v.transform.position);
            S_Meta();
        }

        // ------------------------------------------------------------------ late join snapshot
        public byte[] BuildSnapshot()
        {
            var w = new W();
            w.B(Op.SnapBegin);
            w.B(Op.LoadLoc).I(epoch).I(locId).I(locSeed);
            for (int i = 0; i < hoseHolder.Length; i++) w.B(Op.Hose).B((byte)i).U(hoseHolder[i]);
            foreach (var t in tanks.Values)
            {
                w.B(Op.TankSpawn).I(t.id);
                WriteSpec(w, t.v.spec);
                w.V(t.v.transform.localPosition).F(t.v.transform.localEulerAngles.y).F(t.level).F(t.murk).B((byte)t.type).I(t.dirtSeed).B(0)
                    .Bo(t.shop);
            }
            foreach (var p in props.Values)
            {
                w.B(Op.PropSpawn).I(p.id).I(p.def.id).V(p.T.position).Q(p.T.rotation).Bo(p.broken).I(p.tank).I(p.slot).U(p.holder)
                    .I(p.dirtSeed).B(0).I(p.content).I(p.count);
            }
            foreach (var f in fish.Values)
            {
                w.B(Op.FishSpawn).I(f.a.uid).I(f.a.sp.id).B((byte)f.c).I(f.cid).V(f.c == FC.Tank ? f.a.pos : f.v.transform.localPosition)
                    .B(f.a.flags).F(f.a.sick).Bo(f.a.state == FishState.Dead).Bo(f.a.owned).Bo(f.stolen).Bo(f.hot);
            }
            if (lightsOff) w.B(Op.Lights).Bo(true);
            foreach (var p in props.Values) if (p.parts != null) WriteParts(w.B(Op.PropParts), p.id, p.parts);
            foreach (var t in tanks.Values)
                if (t.gravelOut > 0) w.B(Op.Gravel).I(t.id).B((byte)t.v.spec.substrate).B((byte)Mathf.RoundToInt(t.gravelOut * 255));
            foreach (var t in tanks.Values)
                if (t.oxygen < 1f || t.airOut)
                    w.B(Op.Air).I(t.id).B((byte)Mathf.RoundToInt(t.oxygen * 255)).Bo(t.airOut)
                        .U16((ushort)(t.airSecondsLeft < 0 ? 65535 : Mathf.Clamp(Mathf.RoundToInt(t.airSecondsLeft), 0, 65534)));
            foreach (var t in tanks.Values) if (t.Land) WriteClimate(w.B(Op.Climate), t);
            foreach (var kv in DirtSurface.Registry)
            {
                var d = kv.Value;
                w.B(Op.DirtSnap).I(epoch).I(kv.Key).L(d.initialSum).L(d.layerInit[0]).L(d.layerInit[1]).Bytes(d.Snapshot());
            }
            foreach (var n in npcs.Values)
            {
                w.B(Op.NpcSpawn).I(n.id).I(n.kind).V(n.transform.position).F(n.transform.eulerAngles.y).I(n.look).Str(n.npcName);
                w.B(Op.NpcGoal).I(n.id).V(n.goal).B(n.mood);
            }
            WriteNightSnapshot(w);
            WriteTownSnapshot(w);
            if (TF.Radio.HasSong)
            {
                var c = TF.Radio.Now;
                c.pos = TF.Radio.Pos;
                c.by = NoOne;
                c.Write(w.B(Op.Radio));
                TF.Radio.Tell();
            }
            if (bench.prop >= 0) WriteBench(w.B(Op.Bench));
            WriteTinySnapshot(w);
            WritePuddleSnapshot(w);
            var mw = new W();
            Meta.I.Write(mw);
            w.B(Op.Meta).Bytes(mw.ToArray()).Str(jobOut ?? "");
            w.B(Op.SnapEnd);
            return w.ToArray();
        }

        public byte[] DirtSnapshotOf(int sid)
        {
            if (!DirtSurface.Registry.TryGetValue(sid, out var d)) return null;
            var w = new W();
            w.B(Op.DirtSnap).I(epoch).I(sid).L(d.initialSum).L(d.layerInit[0]).L(d.layerInit[1]).Bytes(d.Snapshot());
            return w.ToArray();
        }

        // ------------------------------------------------------------------ commands from players
        public void HandleCmd(ulong from, byte[] data)
        {
            var r = new R(data);
            try
            {
                while (r.More) HandleOne(from, r.B(), r);
            }
            catch (Exception e) { Debug.LogError("[TF] cmd from " + from + " failed: " + e); }
        }

        void HandleOne(ulong from, byte cmd, R r)
        {
            var np = NetPlayer.Get(from);
            switch (cmd)
            {
                case Cmd.Strokes:
                    {
                        int ep = r.I();
                        int n = r.U16();
                        var w = E(Op.Strokes);
                        w.I(ep).U(from).U16((ushort)n);
                        for (int i = 0; i < n; i++)
                        {
                            w.I(r.I()).V(r.V()).F(r.F()).U16(r.U16());
                            byte lay = r.B();
                            w.B(lay);
                            if ((sbyte)lay >= PlayerTools.SmearCode) w.V(r.V());
                        }
                        Commit();
                        break;
                    }
                case Cmd.Hold:
                    {
                        int id = r.I();
                        if (!props.TryGetValue(id, out var p) || p.holder != NoOne) break;
                        if (HeldBy(from) != null) break;
                        if (p.tank >= 0 && tanks.TryGetValue(p.tank, out var gt0) && gt0.v != null && gt0.v.Giant)
                        {
                            S_Toast("That's bigger than your van. It stays where it is.", ToastKind.Info, from);
                            break;
                        }
                        if (HoseOf(from) >= 0)
                        {
                            S_Toast("Your hands are full of hose. [G] puts it back.", ToastKind.Info, from);
                            break;
                        }
                        if (p.def.cat == ItemCat.Equipment && p.slot >= 0) break; // must unmount first
                        if (p.def.model == PM.CleanTable || Shelves.IsShelf(p.def.model)) break; // fold it up first (hold F)
                        if (BenchLocked(id))
                        {
                            S_Toast("It's in pieces! Put it back together first.", ToastKind.Info, from);
                            break;
                        }
                        if (TinyOf(from) != null)
                        {
                            S_Toast("You're far too small to lift that!", ToastKind.Info, from);
                            break;
                        }
                        if (RiderOf(id) != NoOne)
                        {
                            S_Toast("Someone tiny is driving that! Let them park first.", ToastKind.Info, from);
                            break;
                        }
                        if (CarriedBy(from) != NoOne)
                        {
                            S_Toast("Your hands are full of tiny friend. [G] puts them down.", ToastKind.Info, from);
                            break;
                        }
                        if (bench.prop == id) { bench = new BenchState(); SendBench(); }
                        if (p.def.model == PM.Bucket && CountFish(FC.Bucket, p.id) > 0 && false) break;
                        // lifted out: no longer afloat
                        if (p.count == 1 && Rides.Floats(p.def.model))
                        {
                            E(Op.PropContent).I(p.id).I(p.content).I(0);
                            Commit();
                        }
                        E(Op.PropHold).I(id).U(from);
                        Commit();
                        S_Sound(SfxId.Pick, p.T.position);
                        break;
                    }
                case Cmd.Place:
                    {
                        int id = r.I();
                        var pos = r.V();
                        var rot = r.Q();
                        int tank = r.I();
                        if (!props.TryGetValue(id, out var p) || p.holder != from) break;
                        int slot = -1;
                        if (tank >= 0 && tanks.TryGetValue(tank, out var t))
                        {
                            if (p.def.cat == ItemCat.Equipment) tank = -1; // equipment goes in via Install
                            else
                            {
                                var lp = t.v.WorldToLocal(pos);
                                var inner = t.v.spec.size * 0.5f;
                                lp.x = Mathf.Clamp(lp.x, -inner.x + 0.04f, inner.x - 0.04f);
                                lp.z = Mathf.Clamp(lp.z, -inner.z + 0.04f, inner.z - 0.04f);
                                Scapes.Keep(p.def, t.v, ref lp, Mathf.DeltaAngle(t.v.transform.eulerAngles.y, rot.eulerAngles.y));
                                lp.y = Mathf.Max(lp.y, t.v.baseY - 0.02f);
                                if (t.v.backDirt != null)
                                    lp.z = Mathf.Max(lp.z, Mathf.Min(t.v.BackZ(lp.x, 0.03f, lp.y, lp.y + 0.05f) + 0.02f, inner.z - 0.04f));
                                pos = t.v.LocalToWorld(lp);
                                if (Meta.I.job != null && Meta.I.job.Has(Task.Rearrange)
                                    && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                                    jobDecorNew.Add(p.id);
                                if (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant) S_Stat(Stat.DecorPlaced);
                            }
                        }
                        else tank = -1;
                        E(Op.PropPlace).I(id).V(pos).Q(rot).I(tank).I(slot);
                        Commit();
                        S_Sound(SfxId.Place, pos);
                        if (tank >= 0) { S_Fx(6, pos, Vector3.up); ScapePlaced(p); }
                        break;
                    }
                case Cmd.Throw:
                    {
                        int id = r.I();
                        var pos = r.V();
                        var vel = r.V();
                        if (!props.TryGetValue(id, out var p) || p.holder != from) break;
                        NightNoise(16f, from);
                        vel = Vector3.ClampMagnitude(vel, 14f);
                        // the throw starts at the hand: if that pokes through a wall, start on this side of it
                        var safe = ChestOf(from, pos);
                        if (Physics.Linecast(safe, pos, out var wh, Layers.World, QueryTriggerInteraction.Ignore))
                            pos = wh.point + (safe - wh.point).normalized * 0.14f;
                        E(Op.PropThrow).I(id).V(pos).V(vel).U(from);
                        Commit();
                        p.flySafe = safe;
                        S_Sound(SfxId.Whoosh, pos);
                        break;
                    }
                case Cmd.Open:
                    {
                        int id = r.I();
                        float yaw = r.F();
                        if (!props.TryGetValue(id, out var p)) break;
                        OpenPackage(from, p, yaw);
                        break;
                    }
                case Cmd.NetSwing:
                    {
                        // where the swing started and its direction: only the hit counts
                        r.V();
                        r.V();
                        int tankId = r.I();
                        var hit = r.V();
                        NetSwing(from, tankId, hit);
                        break;
                    }
                case Cmd.Bucket: BucketCmd(from, r); break;
                case Cmd.Mist:
                {
                    int tid = r.I();
                    var at = r.V();
                    MistCmd(np, tid, at);
                    break;
                }
                case Cmd.Mop: MopCmd(from, r); break;
                case Cmd.Chest: ChestCmd(from, r); break;
                case Cmd.NetRelease:
                    {
                        byte kind = r.B();
                        int target = r.I();
                        var at = r.V();
                        NetRelease(from, kind, target, at);
                        break;
                    }
                case Cmd.NetDrop:
                    {
                        var at = r.V();
                        foreach (var f in FishIn(FC.Net, (int)from))
                        {
                            f.a.dryTime = 0;
                            S_MoveFish(f, FC.Floor, 0, ToLocalRoot(at + UnityEngine.Random.insideUnitSphere * 0.1f));
                        }
                        break;
                    }
                case Cmd.NetPocket:
                    {
                        var net = FishIn(FC.Net, (int)from);
                        if (net.Count == 0) break;
                        foreach (var f in net)
                        {
                            bool customers = f.a.owned && locId != 0;
                            if (customers && CustomerSees(np))
                            {
                                CaughtStealing(from, f);
                                return;
                            }
                            if (customers) { f.stolen = true; Meta.I.fishStolen++; }
                            S_MoveFish(f, FC.Pocket, (int)from, Vector3.zero);
                        }
                        S_Sound(SfxId.Pocket, np != null ? np.transform.position : Vector3.zero);
                        S_Toast(net.Count == 1 ? "Pocketed " + net[0].a.sp.name + ". Shhh..." : "Pocketed " + net.Count + " fish. Shhh...",
                            ToastKind.Sneaky, from);
                        S_Meta();
                        break;
                    }
                case Cmd.NetFromPocket:
                    {
                        if (CountFish(FC.Net, (int)from) >= NetCapacity()) break;
                        var pocket = FishIn(FC.Pocket, (int)from);
                        if (pocket.Count == 0)
                        {
                            S_Toast("Your pockets are empty (of fish).", ToastKind.Info, from);
                            break;
                        }
                        var f = pocket[0];
                        f.a.dryTime = 0;
                        S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
                        break;
                    }
                case Cmd.NetScoop:
                    {
                        int bucket = r.I();
                        if (CountFish(FC.Net, (int)from) >= NetCapacity())
                        {
                            S_Toast("Net is full.", ToastKind.Info, from);
                            break;
                        }
                        var inB = FishIn(FC.Bucket, bucket);
                        if (inB.Count == 0) break;
                        var f = inB[0];
                        f.a.dryTime = 0;
                        S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
                        S_Sound(SfxId.Splash, np != null ? np.AimPoint : Vector3.zero);
                        break;
                    }
                case Cmd.NetSlap:
                    {
                        ulong target = r.U();
                        var victim = NetPlayer.Get(target);
                        if (victim == null || np == null || CountFish(FC.Net, (int)from) == 0) break;
                        if (Vector3.Distance(victim.transform.position, np.transform.position) > 2.6f) break;
                        S_Fx(8, victim.transform.position + Vector3.up * 1.5f,
                            (victim.transform.position - np.transform.position).normalized);
                        NetGame.I.Knock(target, (victim.transform.position - np.transform.position).normalized * 3.5f + Vector3.up * 2f,
                            "FISH SLAP!");
                        S_Stat(Stat.Slaps);
                        S_Meta();
                        break;
                    }
                case Cmd.Water:
                    {
                        int tid = r.I();
                        float delta = r.F();
                        byte tb = r.B();
                        // bit 7: spray from the pressure washer
                        bool wash = (tb & 0x80) != 0;
                        var type = (Water)(tb & 0x7f);
                        NightNoise(3f, from);
                        if (!tanks.TryGetValue(tid, out var t)) break;
                        if (t.Dry || t.Land && wash)
                        {
                            if (delta <= 0) break;
                            if (wash)
                            {
                                MistCmd(np, tid, t.v.LocalToWorld(Vector3.up * t.v.WaterTopLocal), 0.7f);
                                break;
                            }
                            if (Time.time - t.climWarnAt > 6f)
                            {
                                t.climWarnAt = Time.time;
                                S_Toast("That's a terrarium! It wants a drizzle, not a lake. Take the spray bottle.", ToastKind.Warn, from);
                            }
                            break;
                        }
                        delta = Mathf.Clamp(delta, -0.2f, 0.2f);
                        if (delta > 0)
                        {
                            if (wash)
                            {
                                // the pressure washer runs on tap water: a slow trickle, only from someone holding one near the tank
                                if (type != Water.Fresh || np == null || (ToolId)np.tool != ToolId.Washer || !Meta.I.HasTool(ToolId.Washer))
                                    break;
                                if (t.v == null || Vector3.Distance(np.transform.position, t.v.transform.position) > 10f) break;
                                delta = Mathf.Min(delta, 0.006f);
                            }
                            // filling only comes out of the water trailer's hoses: you must be holding the right one
                            else if (type != Water.Fresh && type != Water.Salt) break;
                            else if (hoseHolder[type == Water.Salt ? 1 : 0] != from)
                            {
                                S_Toast("Grab the " + (type == Water.Salt ? "SALT" : "FRESH") + " hose from the water trailer first!",
                                    ToastKind.Warn, from);
                                break;
                            }
                            var into = t.Viv && type == Water.Salt ? Water.Brackish : type; // (a pool never gets saltier than a mangrove)
                            if (t.level < 0.06f && into != t.Wet)
                            {
                                if (type == Water.Salt)
                                {
                                    if (Meta.I.supplies[0] <= 0)
                                    {
                                        S_Toast("You need Sea Salt Mix to make saltwater! (AquaMart > Supplies)", ToastKind.Warn, from);
                                        break;
                                    }
                                    Meta.I.supplies[0]--;
                                    S_Meta();
                                    S_Toast("Used 1 Sea Salt Mix.", ToastKind.Info, from);
                                }
                                SetWet(t, into);
                            }
                            else if (into != t.Wet && t.Wet != Water.Brackish)
                            {
                                SetWet(t, Water.Brackish);
                                S_Toast(t.Viv ? "Salt in the pool: it's BRACKISH now, like a mangrove swamp. Drain it fully to reset."
                                    : "You mixed fresh and salt water! It's BRACKISH now. Drain it fully to reset.", ToastKind.Warn, from);
                            }
                            t.murk = Mathf.Max(0, t.murk - delta * 0.6f);
                            litresAcc += Mathf.Min(delta, 1f - t.level) * TankLitres(t);
                            if (litresAcc >= 1f)
                            {
                                int l = (int)litresAcc;
                                litresAcc -= l;
                                S_Stat(Stat.Litres, l);
                            }
                        }
                        float before = t.level;
                        t.level = Mathf.Clamp01(t.level + delta);
                        // keeps running over the rim
                        if (delta > 0 && before + delta > 1f && !t.Viv) Overflow(t, (before + delta - 1f) * TankLitres(t));
                        if (delta < 0 && t.level <= 0.15f) tanksDrained.Add(t.id);
                        if (t.level <= 0.01f) { t.murk = 0; }
                        break;
                    }
                case Cmd.Murk:
                    {
                        int tid = r.I();
                        float delta = r.F();
                        if (!tanks.TryGetValue(tid, out var t) || t.Dry) break;
                        t.murk = Mathf.Clamp01(t.murk + Mathf.Clamp(delta, -0.1f, 0.1f));
                        break;
                    }
                case Cmd.Unmount:
                    {
                        int id = r.I();
                        if (!props.TryGetValue(id, out var p) || p.slot < 0 || HeldBy(from) != null) break;
                        if (p.tank >= 0 && jobSlotOrig.ContainsKey(p.tank * 8 + p.slot)) jobSlotTouched.Add(p.tank * 8 + p.slot);
                        var pos = p.T.position;
                        bool pumpOut = p.def.equip == EquipType.AirPump && !p.broken && p.tank >= 0 && tanks.TryGetValue(p.tank, out var pt)
                            && pt.level > 0.1f
                            && CountAlive(p.tank) > 0;
                        int pumpTank = p.tank;
                        E(Op.PropHold).I(id).U(from);
                        Commit();
                        S_Sound(SfxId.Unscrew, pos);
                        if (pumpOut && tanks.TryGetValue(pumpTank, out var at))
                        {
                            at.airOut = true;
                            int n = CountAlive(pumpTank);
                            float life =
                                Mathf.Clamp(100f - n * 5f, 40f, 100f) * (EquipIn(at, EquipType.Filter) is PropRt fp && !fp.broken ? 2f : 1f)
                                    * at.plantAir * at.oxygen;
                            S_Toast("Air pump unplugged! The fish have about " + Mathf.RoundToInt(life / 5f) * 5
                                + " s of air. Plug a pump back in!", ToastKind.Warn);
                        }
                        S_Toast(p.broken ? "Removed broken " + p.def.name + ". Bring it to the repair bench at the shop!"
                            : "Removed " + p.def.name + ".", ToastKind.Info, from);
                        break;
                    }
                case Cmd.Install:
                    {
                        int id = r.I(), tid = r.I();
                        if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.cat != ItemCat.Equipment) break;
                        if (!tanks.TryGetValue(tid, out var t)) break;
                        int slot = (int)p.def.equip;
                        if (p.def.pond && !t.v.spec.Pond)
                        {
                            S_Toast(p.def.name + " is outdoor gear for garden ponds: it doesn't fit a tank.", ToastKind.Warn, from);
                            break;
                        }
                        if (!p.def.pond && t.v.spec.Pond)
                        {
                            S_Toast("That's aquarium gear: a pond needs weatherproof pond gear (Pond Box Filter, Pond Aerator).",
                                ToastKind.Warn, from);
                            break;
                        }
                        if (p.def.land && !t.Land)
                        {
                            S_Toast(p.def.name + " is terrarium gear. In water it would be a very short, very bright idea.", ToastKind.Warn,
                                from);
                            break;
                        }
                        if (!p.def.land && t.Land)
                        {
                            S_Toast("That's aquarium gear: a terrarium needs a heat lamp, a UV light and a misting system"
                                + (t.Viv ? ", and its pool a pool pump." : "."), ToastKind.Warn, from);
                            break;
                        }
                        if (t.Dry && p.def.equip == EquipType.AirPump)
                        {
                            S_Toast("There's no pool in here. A pump without water just hums.", ToastKind.Warn, from);
                            break;
                        }
                        if (EquipIn(t, p.def.equip) != null)
                        {
                            S_Toast("There is already a " + (t.Land ? LandGear(p.def.equip) : p.def.equip.ToString())
                                + " installed. Hold E on it to remove it.", ToastKind.Warn, from);
                            break;
                        }
                        if (p.def.water != Water.None && p.def.water != t.type && t.level > 0.1f)
                        {
                            S_Toast(p.def.name + " only works in " + p.def.water + "water.", ToastKind.Warn, from);
                            break;
                        }
                        E(Op.PropPlace).I(id).V(Vector3.zero).Q(Quaternion.identity).I(tid).I(slot);
                        Commit();
                        S_Sound(SfxId.Screw, t.v.transform.position);
                        S_Fx(1, p.T.position, Vector3.up);
                        if (p.broken) S_Toast("That one is broken... it won't work.", ToastKind.Warn, from);
                        else S_Toast("Installed " + p.def.name + "!", ToastKind.Good, from);
                        break;
                    }
                case Cmd.Bench: BenchCmd(from, r); break;
                case Cmd.Tiny: TinyCmd(from, r); break;
                case Cmd.Lift: LiftCmd(r); break;
                case Cmd.Interact:
                    {
                        byte kind = r.B();
                        int id = r.I();
                        InteractStation(from, (IK)kind, id);
                        break;
                    }
                case Cmd.Buy:
                    {
                        int item = r.I(), count = r.I();
                        Buy(from, item, Mathf.Clamp(count, 1, 20));
                        break;
                    }
                case Cmd.BuyFish:
                    {
                        int sp = r.I(), count = r.I();
                        BuyFish(from, sp, Mathf.Clamp(count, 1, 10));
                        break;
                    }
                case Cmd.Spray:
                case Cmd.Shove:
                    {
                        NightNoise(12f, from);
                        ulong target = r.U();
                        float power = Mathf.Clamp(r.F(), 0.2f, 2f);
                        var victim = NetPlayer.Get(target);
                        if (victim == null || np == null || target == from) break;
                        float range = cmd == Cmd.Shove ? 2.2f : 7f;
                        if (Vector3.Distance(victim.transform.position, np.transform.position) > range) break;
                        if (lastGag.TryGetValue(target, out var lt) && Time.time - lt < (cmd == Cmd.Shove ? 0.6f : 0.35f)) break;
                        lastGag[target] = Time.time;
                        var dir = (victim.transform.position - np.transform.position);
                        dir.y = 0;
                        dir = dir.normalized;
                        string txt = cmd == Cmd.Shove ? "Shoved by " + np.PlayerName + "!"
                            : power > 1.2f ? "PRESSURE WASHED by " + np.PlayerName + "!"
                            : "Hosed down by " + np.PlayerName + "!";
                        NetGame.I.Knock(target,
                            dir * (cmd == Cmd.Shove ? 3.2f : 2.2f * power) + Vector3.up * (cmd == Cmd.Shove ? 1.5f : 0.6f * power), txt);
                        if (cmd == Cmd.Spray) S_Fx(0, victim.transform.position + Vector3.up * 1.4f, -dir);
                        else S_Sound(SfxId.Bonk, victim.transform.position + Vector3.up * 1.2f);
                        S_Stat(Stat.Shoves);
                        break;
                    }
                case Cmd.Scoop:
                    {
                        int tid = r.I();
                        if (!tanks.TryGetValue(tid, out var t) || t.v == null) break;
                        string why = GravelBlock(from, t);
                        if (why != null) { S_Toast(why, ToastKind.Warn, from); break; }
                        if (t.gravelOut >= 1f) break;
                        t.gravelOut = Mathf.Min(1f, t.gravelOut + 0.05f);
                        int sub = t.v.spec.substrate & 63;
                        if (t.gravelOut >= 1f)
                        {
                            sub |= 64;
                            S_Toast("The old floor is out! Now put in the new one.", ToastKind.Good, from);
                        }
                        S_Gravel(t, sub);
                        if (Mathf.Repeat(t.gravelOut, 0.15f) < 0.05f) S_Sound(SfxId.Gravel, t.v.transform.position);
                        break;
                    }
                case Cmd.Pour:
                    {
                        int id = r.I(), tid = r.I();
                        if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.substrate < 0) break;
                        if (!tanks.TryGetValue(tid, out var t) || t.v == null || t.v.spec.Pond) break;
                        var pnp = NetPlayer.Get(from);
                        if (pnp == null
                            || Vector3.Distance(pnp.transform.position,
                                t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f + 2.5f)
                            break;
                        if (FloorArt.IsLand(p.def.substrate) != t.Land)
                        {
                            S_Toast(t.Land ? "That's aquarium gravel. A terrarium wants soil, sand or moss (AquaMart > Setup)."
                                : "That's a terrarium floor. In water it turns into soup.", ToastKind.Warn, from);
                            break;
                        }
                        if (t.gravelOut < 0.99f)
                        {
                            S_Toast("Scoop the old gravel out first: drain the tank, then hold E on the gravel with empty hands.",
                                ToastKind.Warn, from);
                            break;
                        }
                        S_RemoveProp(p);
                        t.pouring = true;
                        jobGravelPoured.Add(t.id);
                        S_Gravel(t, p.def.substrate);
                        S_Sound(SfxId.Gravel, t.v.transform.position);
                        if (t.level > 0.2f)
                        {
                            t.murk = Mathf.Clamp01(t.murk + 0.45f);
                            S_Water(t);
                            S_Toast("Pouring gravel into water clouds it right up!", ToastKind.Warn, from);
                        }
                        break;
                    }
                case Cmd.Backdrop: PutUpBackdrop(from, r.I(), r.I()); break;
                case Cmd.Unfold:
                    {
                        int id = r.I();
                        var pos = r.V();
                        float yaw = r.F();
                        if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.model != PM.TableCase) break;
                        var np2 = NetPlayer.Get(from);
                        if (np2 == null || Vector3.Distance(Flat(np2.transform.position), Flat(pos)) > 3.2f) break;
                        // room for it: nothing solid where the table and its lid go
                        var rot = Quaternion.Euler(0, yaw, 0);
                        if (Physics.CheckBox(pos + rot * new Vector3(0, 0.75f, 0.03f), new Vector3(0.5f, 0.6f, 0.3f), rot, Layers.World,
                            QueryTriggerInteraction.Ignore))
                        {
                            S_Toast("Not enough room here: the table needs about a metre of floor.", ToastKind.Warn, from);
                            break;
                        }
                        S_RemoveProp(p);
                        S_SpawnProp(ItemDB.CleanTable, pos, rot);
                        S_Toast("Ta-da! Put a dirty ornament on the turntable, then work at the table with E.", ToastKind.Good, from);
                        break;
                    }
                case Cmd.Fold:
                    {
                        int id = r.I();
                        if (!props.TryGetValue(id, out var p) || p.def.model != PM.CleanTable || p.holder != NoOne) break;
                        if (HeldBy(from) != null) break;
                        if (Workshop.TableItem(this, p) != null)
                        {
                            S_Toast("Take the " + Workshop.Name(Workshop.TableItem(this, p)) + " off the table first.", ToastKind.Warn,
                                from);
                            break;
                        }
                        var at = p.T.position;
                        var rot = p.T.rotation;
                        S_RemoveProp(p);
                        S_SpawnProp(ItemDB.TableCase, at, rot);
                        S_Sound(SfxId.Close, at);
                        S_Fx(5, at + Vector3.up * 0.3f, Vector3.up);
                        break;
                    }
                case Cmd.TableTurn:
                    {
                        // the worker turned the object in the gimbal: everyone sees the new pose
                        int id = r.I();
                        var pos = r.V();
                        var rot = r.Q();
                        if (!props.TryGetValue(id, out var p) || p.holder != NoOne) break;
                        var table = Workshop.TableOf(this, p);
                        if (table == null || Vector3.Distance(pos, p.T.position) > 0.6f) break;
                        E(Op.PropPlace).I(id).V(pos).Q(rot).I(-1).I(-1);
                        Commit();
                        break;
                    }
                case Cmd.Shelve: ShelveCmd(from, r); break;
                case Cmd.SetShelf:
                {
                    int id = r.I();
                    var pos = r.V();
                    float yaw = r.F();
                    SetShelf(from, id, pos, yaw);
                    break;
                }
                case Cmd.PackShelf: PackShelf(from, r.I()); break;
                case Cmd.CareUse:
                {
                    int id = r.I(), tid = r.I();
                    var at = r.V();
                    UseCare(from, id, tid, at);
                    break;
                }
                case Cmd.Look:
                {
                    int part = r.B(), idx = r.B();
                    BuyLook(from, part, idx);
                    break;
                }
                case Cmd.Night:
                    {
                        int kind = r.B();
                        if (locId != 0 || Meta.I.job != null || Meta.I.Level < 3 || kind < 1 || kind > 2) break;
                        Meta.I.job = Jobs.MakeNight(kind, Meta.I.day);
                        Meta.I.active = -1;
                        S_Meta();
                        BeginTrip();
                        break;
                    }
                case Cmd.Heist: HeistCmd(from, r); break;
                case Cmd.Unboard:
                {
                    var pos = r.V();
                    float yaw = r.F();
                    UnboardBoat(from, pos, yaw);
                    break;
                }
                case Cmd.Poach:
                {
                    int spot = r.I();
                    byte tier = r.B(), good = r.B();
                    Poach(from, spot, tier, good);
                    break;
                }
                case Cmd.FishLine:
                {
                    byte st = r.B();
                    var bp = r.V();
                    if (locId == Jobs.LakeLoc && night.BoatOf(from) >= 0 || st == 0)
                    {
                        E(Op.Night).B(6).U(from).B(st).V(bp);
                        Commit();
                    }
                    break;
                }
                case Cmd.VanSeat:
                {
                    int seat = r.B();
                    VanBoard(from, seat);
                    break;
                }
                case Cmd.VanLeave:
                {
                    var pos = r.V();
                    float yaw = r.F(), tyaw = r.F();
                    VanLeave(from, pos, yaw, tyaw);
                    break;
                }
                case Cmd.VanPose:
                {
                    var pos = r.V();
                    float yaw = r.F(), tyaw = r.F();
                    VanPose(from, pos, yaw, tyaw);
                    break;
                }
                case Cmd.VanHonk: VanHonk(from); break;
                case Cmd.Radio:
                {
                    byte what = r.B(), arg = r.B();
                    TF.Radio.Get().Command(from, what, arg);
                    break;
                }
                case Cmd.StoreBuy:
                {
                    int slot = r.I();
                    StoreBuy(from, slot);
                    break;
                }
                case Cmd.CustomOrder:
                {
                    int spec = r.I();
                    CustomOrder(from, spec);
                    break;
                }
                case Cmd.BayBuy:
                    {
                        int idx = r.I();
                        var today = FishBay.Today(Meta.I.day);
                        if (idx < 0 || idx >= today.Count || FishBay.Bought(Meta.I, idx))
                        {
                            S_Toast("Sorry, that listing has ended.", ToastKind.Info, from);
                            break;
                        }
                        var l = today[idx];
                        if (Meta.I.money < l.price) { S_Toast("Not enough money!", ToastKind.Bad, from); break; }
                        Meta.I.money -= l.price;
                        S_Stat(Stat.Spent, l.price);
                        if (Meta.I.bayDay != Meta.I.day) { Meta.I.bayDay = Meta.I.day; Meta.I.bayBought = 0; }
                        Meta.I.bayBought |= 1 << idx;
                        BayDeliver(l);
                        S_Toast("FishBay: you bought \"" + l.title + "\" for $" + l.price
                            + (locId == 0 ? ". It's on the delivery pad!" : ". It'll be at your shop."), ToastKind.Money);
                        S_Meta();
                        break;
                    }
                case Cmd.Perk:
                    {
                        var p = (TF.Perk)r.B();
                        if ((int)p >= (int)TF.Perk.Count) break;
                        var d = Perks.Get(p);
                        int rank = Meta.I.Rank(p);
                        if (rank >= d.max || Meta.I.PerkPoints <= 0) break;
                        if (Meta.I.Level < Perks.LevelFor(d, rank))
                        {
                            S_Toast(d.name + " rank " + (rank + 1) + " needs level " + Perks.LevelFor(d, rank) + ".", ToastKind.Warn, from);
                            break;
                        }
                        Meta.I.perks[(int)p]++;
                        S_Toast("Perk: " + d.name + (d.max > 1 ? " rank " + (rank + 1) : "") + "!", ToastKind.Good);
                        S_Sound(SfxId.LevelUp, NetPlayer.Get(from) != null ? NetPlayer.Get(from).transform.position : Vector3.zero);
                        S_Meta();
                        break;
                    }
                case Cmd.Stomp:
                    {
                        NightNoise(8f, from);
                        // a player standing in a tank put a foot down: a fish near that foot may not make it
                        int tid = r.I();
                        var foot = r.V();
                        var sp = NetPlayer.Get(from);
                        if (sp == null || !tanks.TryGetValue(tid, out var t) || t.level < 0.05f) break;
                        var lp = t.v.WorldToLocal(sp.transform.position);
                        var inner = t.v.spec.size * 0.5f;
                        if (Mathf.Abs(lp.x) > inner.x + 0.1f || Mathf.Abs(lp.z) > inner.z + 0.1f
                            || lp.y > t.v.glassBottom + t.v.spec.size.y + 0.3f)
                            break; // not actually in there
                        var lf = t.v.WorldToLocal(foot);
                        FishRt hit = null;
                        float best = 0.42f;
                        foreach (var f in fish.Values)
                        {
                            if (f.c != FC.Tank || f.cid != tid || f.a.state == FishState.Dead) continue;
                            // swimming well above your boots
                            var d = f.a.pos - lf;
                            if (d.y > 0.55f) continue;
                            d.y = 0;
                            float m = d.magnitude;
                            if (m < best) { best = m; hit = f; }
                        }
                        if (hit == null) break;
                        S_Fx(0, t.v.LocalToWorld(hit.a.pos), Vector3.up);
                        S_Sound(SfxId.Squish, t.v.LocalToWorld(hit.a.pos));
                        KillFish(hit, "stepped on by " + sp.PlayerName);
                        S_Stat(Stat.Squashed);
                        break;
                    }
                case Cmd.NpcGag:
                    {
                        int nid = r.I();
                        var kind = (NpcHit)r.B();
                        if (np == null || !npcs.TryGetValue(nid, out var nv) || nv == null) break;
                        float range = kind == NpcHit.Shove ? 2.4f : kind == NpcHit.FishSlap ? 2.8f : 8f;
                        if (kind == NpcHit.Bonk) break; // only the server's own flight check makes bonks
                        if (kind == NpcHit.FishSlap && CountFish(FC.Net, (int)from) == 0) break;
                        if (Vector3.Distance(nv.transform.position, np.transform.position) > range) break;
                        var dir = nv.transform.position - np.transform.position;
                        dir.y = 0;
                        S_NpcHit(nv, kind, dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward, null);
                        if (kind == NpcHit.FishSlap)
                        {
                            S_Fx(8, nv.transform.position + Vector3.up * 1.5f, dir.normalized);
                            S_Stat(Stat.Slaps);
                            S_Meta();
                        }
                        break;
                    }
                case Cmd.HighFive:
                    {
                        // both may ask at the same moment: one clap (whoever is in one already is busy)
                        var o = NetPlayer.Get(r.U());
                        if (o == null || np == null || o == np || np.fiveT >= 0f || o.fiveT >= 0f || !HighFive.Reach(np, o, 1.2f)
                            || !HighFive.Can(np) || !HighFive.Can(o))
                            break;
                        E(Op.HighFive).U(np.OwnerClientId).U(o.OwnerClientId);
                        Commit();
                        S_Toast(np.PlayerName + " high-fived " + o.PlayerName + "!", ToastKind.Good);
                        S_Stat(Stat.HighFives);
                        S_Meta();
                        break;
                    }
                case Cmd.AcceptJob:
                    {
                        int idx = r.I();
                        AcceptJob(from, idx);
                        break;
                    }
                case Cmd.Travel:
                    {
                        int where = r.I();
                        if (where == 0 && locId != 0 && Meta.I.job != null)
                        {
                            if (MayLeaveJob(from)) BeginTrip();
                            break;
                        }
                        if (where == 1 && locId == 0 && Meta.I.job != null) { BeginTrip(); break; }
                        break;
                    }
                case Cmd.Abandon:
                    {
                        if (Meta.I.job == null) break;
                        Meta.I.job = null;
                        Meta.I.active = -1;
                        Meta.I.AddMsg("Dispatch", "Job cancelled. The client is not thrilled.");
                        S_Toast("Job cancelled.", ToastKind.Warn);
                        S_Meta();
                        if (locId != 0) TravelHome();
                        break;
                    }
                case Cmd.PayDebt:
                    {
                        int amt = Mathf.Min(r.I(), Meta.I.money, Meta.I.debt);
                        if (amt <= 0) break;
                        Meta.I.money -= amt;
                        Meta.I.debt -= amt;
                        S_Toast("Paid $" + amt + " to AquaCorp. Remaining debt: $" + Meta.I.debt, ToastKind.Money);
                        Story.OnDebtPaid();
                        S_Meta();
                        break;
                    }
                case Cmd.Chat:
                    {
                        string txt = r.Str();
                        if (txt.Length > 120) txt = txt.Substring(0, 120);
                        txt = txt.Replace("<", "‹").Replace(">", "›");
                        E(Op.Chat).Str(np != null ? np.PlayerName : "?").Str(txt).I(np != null ? np.CharId : 0);
                        break;
                    }
                case Cmd.BagRelease:
                    {
                        int id = r.I(), tid = r.I();
                        if (!props.TryGetValue(id, out var p) || p.holder != from || !ItemDB.IsBag(p.def.model)) break;
                        if (!tanks.TryGetValue(tid, out var t)) break;
                        if (FishDB.Get(p.content).critter != null)
                        {
                            var cs = FishDB.Get(p.content);
                            string no = Refuses(cs, t);
                            if (no != null) { S_Toast(no, ToastKind.Warn, from); break; }
                            var near = np != null ? t.v.WorldToLocal(np.AimPoint) : Vector3.zero;
                            int cn = Mathf.Max(1, p.count);
                            S_RemoveProp(p);
                            for (int i = 0; i < cn; i++)
                                MarkSetupFish(S_SpawnFish(cs.id, FC.Tank, tid, DropSpot(t, cs, near), 0, false, false));
                            S_SplashIn(t);
                            S_Sound(SfxId.Clack, t.v.transform.position);
                            ClimateHint(t, cs, from);
                            CompanyHint(t, cs, from);
                            break;
                        }
                        if (t.Land && Refuses(FishDB.Get(p.content), t) is string nope)
                        {
                            S_Toast(nope, ToastKind.Warn, from);
                            break;
                        }
                        if (t.level < 0.4f) { S_Toast("Fill the tank with water first!", ToastKind.Warn, from); break; }
                        var sp = FishDB.Get(p.content);
                        for (int i = 0; i < Mathf.Max(1, p.count); i++)
                        {
                            var f = S_SpawnFish(p.content, FC.Tank, tid, t.Viv ? DropSpot(t, sp, Vector3.zero)
                                : t.v.WorldToLocal(t.v.transform.position
                                    + Vector3.up * (t.v.WaterTopWorld - t.v.transform.position.y - 0.08f)), 0, false, false);
                            MarkSetupFish(f); // a setup job's fish belong to the client from now on (counted, and fined if they die)
                        }
                        if (sp.water != t.Wet)
                            S_Toast(sp.name + " needs " + (sp.water == Water.Brackish ? "brackish water" : sp.water + "water")
                                + "! It will get sick in here.", ToastKind.Warn, from);
                        else CompanyHint(t, sp, from);
                        if (t.Viv) t.v.HoldLid(1.2f);
                        S_Fx(0, SurfaceOf(t), Vector3.up);
                        S_RemoveProp(p);
                        break;
                    }
                case Cmd.Feed:
                    {
                        int tid = r.I();
                        if (!tanks.TryGetValue(tid, out var t)) break;
                        var at = r.V();
                        if (!CanFeed(t)) break; // still busy with the last tin
                        if (t.Land && !FishOnly(t))
                        {
                            if (Meta.I.supplies[3] <= 0)
                            {
                                S_Toast("No critter food. Order Critter Mix in AquaMart (Supplies).", ToastKind.Info, from);
                                break;
                            }
                            Meta.I.supplies[3]--;
                            S_Meta();
                            Meal(t, at, from, 0.3f);
                            S_Toast("Dinner is served. Some of it is still walking.", ToastKind.Good, from);
                            break;
                        }
                        if (Meta.I.supplies[2] <= 0)
                        {
                            S_Toast("No fish food. Order Fish Food Deluxe in AquaMart.", ToastKind.Info, from);
                            break;
                        }
                        Meta.I.supplies[2]--;
                        S_Meta();
                        Meal(t, at, from, 0.3f);
                        S_Toast("Fed the fish. They look delighted.", ToastKind.Good, from);
                        break;
                    }
                case Cmd.DropAll:
                    {
                        NightNoise(5f, from);
                        var held = HeldBy(from);
                        if (held != null)
                        {
                            var pos = SafeGround(held.T.position, ChestOf(from, held.T.position));
                            E(Op.PropPlace).I(held.id).V(pos).Q(Quaternion.Euler(0, held.T.eulerAngles.y, 0)).I(-1).I(-1);
                            Commit();
                        }
                        break;
                    }
                case Cmd.ReadMsg:
                    {
                        foreach (var m in Meta.I.inbox) m.read = true;
                        S_Meta();
                        break;
                    }
                case Cmd.Sleep:
                    {
                        if (locId != 0) break;
                        NewDay(true);
                        break;
                    }
                case Cmd.RenameShop:
                    {
                        string n = NetBoot.Sanitize(r.Str());
                        Meta.I.shopName = n;
                        S_Meta();
                        break;
                    }
                case Cmd.PlaceTank:
                    {
                        int tid = r.I();
                        var pos = r.V();
                        float yaw = r.F();
                        MoveTankCmd(from, tid, pos, yaw);
                        break;
                    }
                case Cmd.SellTank:
                    {
                        int tid = r.I();
                        if (locId != 0 || !tanks.TryGetValue(tid, out var t) || !t.shop) break;
                        if (CountFish(FC.Tank, tid) > 0)
                        {
                            S_Toast("Take the fish out first!", ToastKind.Warn, from);
                            break;
                        }
                        foreach (var p in new List<PropRt>(props.Values)) if (p.tank == tid) S_RemoveProp(p);
                        int value = (int)(t.v.spec.size.x * 120) + BackArt.Get(t.v.spec.background).price * 2 / 5;
                        E(Op.TankRemove).I(tid);
                        Commit();
                        S_Stat(Stat.TanksSold);
                        Money(value, "Sold a tank");
                        break;
                    }
                case Cmd.NetCatch:
                    {
                        int uid = r.I(), tankId = r.I();
                        var at = r.V();
                        NetCatch(from, np, uid, tankId, at);
                        break;
                    }
                case Cmd.HoseGrab:
                    {
                        int idx = r.B();
                        if (idx < 0 || idx >= hoseHolder.Length || np == null || info == null || info.hoseReels == null) break;
                        if (TinyOf(from) != null || CarriedBy(from) != NoOne) break;
                        if (hoseHolder[idx] != NoOne && hoseHolder[idx] != from)
                        {
                            S_Toast(NetPlayer.Get(hoseHolder[idx]) != null ? NetPlayer.Get(hoseHolder[idx]).PlayerName + " has that hose."
                                : "Someone has that hose.", ToastKind.Info, from);
                            break;
                        }
                        if (HeldBy(from) != null)
                        {
                            S_Toast("Put down what you're holding first.", ToastKind.Info, from);
                            break;
                        }
                        if (vanSeat[0] != NoOne || VanSeatOf(from) >= 0)
                        {
                            S_Toast("Not while the van is on the move!", ToastKind.Info, from);
                            break;
                        }
                        var reel = root.TransformPoint(info.hoseReels[idx]);
                        var flat = np.transform.position - reel;
                        flat.y = 0;
                        if (flat.magnitude > 4.5f) break;
                        for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] == from && i != idx) E(Op.Hose).B((byte)i).U(NoOne);
                        E(Op.Hose).B((byte)idx).U(from);
                        Commit();
                        S_Sound(SfxId.Pick, reel);
                        break;
                    }
                case Cmd.HoseDrop:
                    {
                        int idx = r.B();
                        if (idx < 0 || idx >= hoseHolder.Length || hoseHolder[idx] != from) break;
                        E(Op.Hose).B((byte)idx).U(NoOne);
                        Commit();
                        if (info != null && info.hoseReels != null) S_Sound(SfxId.Reel, root.TransformPoint(info.hoseReels[idx]));
                        break;
                    }
                default:
                    Debug.LogWarning("[TF] unknown cmd " + cmd);
                    r = null;
                    return;
            }
        }

        public PropRt HeldBy(ulong who)
        {
            foreach (var p in props.Values) if (p.holder == who) return p;
            return null;
        }

        /// <summary>How many fish fit in the net (the client's counter uses the same number).</summary>
        public static int NetCapacity() => Meta.I.ToolTier(ToolId.Net) >= 2 ? 6 : 3;

        Vector3 ToLocalRoot(Vector3 world) => root.InverseTransformPoint(world);

        // ------------------------------------------------------------------ net
        void NetSwing(ulong from, int tankId, Vector3 hit)
        {
            NightNoise(4f, from); // splashing about in someone's tank at night
            int cap = NetCapacity();
            if (tankId < 0)
            {
                if (CountFish(FC.Net, (int)from) >= cap) return;
                FishRt fl = null;
                float fd = 0.45f;
                foreach (var f in fish.Values) if (f.c == FC.Floor)
                {
                    float d = Vector3.Distance(f.v.transform.position, hit);
                    if (d < fd) { fd = d; fl = f; }
                }
                if (fl != null)
                {
                    fl.a.dryTime = 0;
                    S_MoveFish(fl, FC.Net, (int)from, Vector3.zero);
                    S_Sound(SfxId.Pick, hit);
                }
                return;
            }
            if (!tanks.TryGetValue(tankId, out var t)) return;
            if (CountFish(FC.Net, (int)from) >= cap)
            {
                S_Toast("Net is full!  [E] put them in a bucket or tank   [F] pocket", ToastKind.Info, from);
                return;
            }
            float radius = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.26f : 0.19f;
            FishRt best = null;
            float bestD = 999;
            foreach (var f in fish.Values)
            {
                if (f.c != FC.Tank || f.cid != tankId) continue;
                var wp = t.v.LocalToWorld(f.a.pos);
                float d = Vector3.Distance(wp, hit);
                float size = Mathf.Clamp(f.a.sp.length, 0.05f, 0.6f);
                if (f.a.sp.length > 1.0f) continue; // too big to net
                if (d < radius + size * 0.5f && d < bestD) { best = f; bestD = d; }
            }
            if (best == null) return;
            // fast skittish fish may dodge
            if (best.a.sp.behave == Behave.Skittish && srng.NextDouble() < 0.35)
            {
                S_Toast(best.a.sp.name + " dodged!", ToastKind.Info, from);
                best.a.retarget = 0;
                return;
            }
            best.a.dryTime = 0;
            S_MoveFish(best, FC.Net, (int)from, Vector3.zero);
            S_Fx((byte)(t.Land && best.a.sp.critter != null ? 1 : 0), t.v.LocalToWorld(best.a.pos), Vector3.up);
            Dex(best.a.sp.id, 2);
            if (best.a.sp.cat == FishCat.Horror)
                S_Toast("You caught... " + best.a.sp.name + ". It's staring at you.", ToastKind.Info, from);
        }

        /// <summary>Net minigame: the client saw its net hoop sweep over a fish. The server checks the claim against
        /// its own simulation (with slack for latency) and rolls a dodge that gets smaller as the fish tires.</summary>
        void NetCatch(ulong from, NetPlayer np, int uid, int tankId, Vector3 at)
        {
            if (np == null || !tanks.TryGetValue(tankId, out var t) || !fish.TryGetValue(uid, out var f)) return;
            if (f.c != FC.Tank || f.cid != tankId) return;
            if (Vector3.Distance(np.EyePos, at) > 4.5f) return;
            if (CountFish(FC.Net, (int)from) >= NetCapacity())
            {
                S_Toast("Net is full!  [E] put them in a bucket or tank   [F] pocket", ToastKind.Info, from);
                return;
            }
            if (f.a.sp.length > 1.0f)
            {
                if (!lastGag.TryGetValue(from + 1000, out var lt) || Time.time - lt > 3f)
                {
                    lastGag[from + 1000] = Time.time;
                    S_Toast(f.a.sp.name + " is way too big for this net. It looks offended.", ToastKind.Info, from);
                }
                return;
            }
            var wp = t.v.LocalToWorld(f.a.pos);
            float hoop = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.17f : 0.13f;
            float size = Mathf.Clamp(f.a.sp.length, 0.04f, 0.6f);
            if (Vector3.Distance(wp, at) > hoop + size * 0.5f + 0.28f) return; // latency slack
            if (f.a.state != FishState.Dead)
            {
                float dodge = f.a.sp.behave == Behave.Skittish ? 0.5f
                    : f.a.sp.behave == Behave.Teleport ? 0.4f
                    : 0.06f + (int)f.a.sp.rarity * 0.07f;
                dodge *= 1f - Mathf.Clamp01(f.a.stress) * 0.85f; // tired fish give up
                if (srng.NextDouble() < dodge)
                {
                    f.a.retarget = 0;
                    f.a.stress = Mathf.Min(1f, f.a.stress + 0.25f);
                    f.a.vel += (wp - at).normalized * 0.6f;
                    if (f.a.sp.behave == Behave.Teleport)
                    {
                        f.a.pos = FishSim.RandomIn(t.Viv ? t.v.PoolBounds : t.v.SwimBoundsLocal, srng);
                        f.a.flags |= 1;
                    }
                    S_Toast(f.a.sp.name + (f.a.sp.behave == Behave.Teleport ? " phased right through the net!" : " wriggled out!"),
                        ToastKind.Info, from);
                    S_Fx(6, wp, Vector3.up);
                    return;
                }
            }
            f.a.dryTime = 0;
            f.a.stress = 0;
            S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
            S_Fx((byte)(t.Land && f.a.sp.critter != null ? 1 : 0), wp, Vector3.up);
            S_Sound(SfxId.Catch, wp);
            S_Stat(Stat.Netted);
            Dex(f.a.sp.id, 2);
            if (f.a.sp.cat == FishCat.Horror) S_Toast("You caught... " + f.a.sp.name + ". It's staring at you.", ToastKind.Info, from);
            else if (f.a.sp.rarity >= Rarity.Rare) S_Toast("Nice catch! " + f.a.sp.name + "!", ToastKind.Good, from);
        }

        void NetRelease(ulong from, byte kind, int target, Vector3 at)
        {
            var net = FishIn(FC.Net, (int)from);
            if (net.Count == 0) return;
            if (kind == 0) // bucket
            {
                if (!props.TryGetValue(target, out var b) || !ItemDB.IsBucket(b.def.model)) return;
                bool dry = b.def.model == PM.TCarrier;
                var no = net.FindAll(f => f.a.sp.critter != null != dry);
                net.RemoveAll(f => f.a.sp.critter != null != dry);
                if (no.Count > 0)
                    S_Toast(dry ? "The carrier is dry inside. The " + no[0].a.sp.name + " goes into the bucket."
                        : "The " + no[0].a.sp.name + " can't swim! Animals with lungs go into the critter carrier.", ToastKind.Warn, from);
                if (net.Count == 0) return;
                if (dry)
                {
                    if (CountFish(FC.Bucket, b.id) + net.Count > 24)
                    {
                        S_Toast("The carrier is packed. Let some of them out first.", ToastKind.Warn, from);
                        return;
                    }
                    foreach (var f in net)
                    {
                        f.a.dryTime = 0;
                        S_MoveFish(f, FC.Bucket, b.id, Vector3.zero);
                        if (f.a.owned) Meta.I.fishSaved++;
                    }
                    S_Sound(SfxId.Clack, b.T.position);
                    S_Fx(1, b.T.position + Vector3.up * 0.2f, Vector3.up);
                    S_Meta();
                    return;
                }
                if (BucketPct(b) < BucketLow)
                {
                    S_Toast("The bucket is empty! Fill it with water first: hold it at a tank and press [E], or spray it with a trailer hose.",
                        ToastKind.Warn, from);
                    return;
                }
                // loot isn't "saved"
                foreach (var f in net)
                {
                    f.a.dryTime = 0;
                    S_MoveFish(f, FC.Bucket, b.id, Vector3.zero);
                    if (f.a.owned && !f.hot) Meta.I.fishSaved++;
                }
                S_Fx(0, b.T.position + Vector3.up * 0.3f, Vector3.up);
                S_Meta();
            }
            else if (kind == 1) // tank
            {
                if (!tanks.TryGetValue(target, out var t)) return;
                Vector3 near;
                {
                    var no = net.Find(f => Refuses(f.a.sp, t) != null);
                    if (no != null) S_Toast(Refuses(no.a.sp, t), ToastKind.Warn, from);
                    net.RemoveAll(f => Refuses(f.a.sp, t) != null);
                    near = t.v.WorldToLocal(at);
                    bool any = false;
                    foreach (var f in net) if (f.a.sp.critter != null)
                    {
                        CritterToTank(f, t, near);
                        any = true;
                        if (f == net[0]) { ClimateHint(t, f.a.sp, from); CompanyHint(t, f.a.sp, from); }
                    }
                    net.RemoveAll(f => f.a.sp.critter != null);
                    if (any) { S_SplashIn(t); S_Sound(SfxId.Pop, t.v.LocalToWorld(near)); }
                    if (net.Count == 0) return;
                }
                if (t.level < 0.35f)
                {
                    S_Toast("Not enough water in this tank! Fill it from the water trailer first.", ToastKind.Warn, from);
                    return;
                }
                foreach (var f in net)
                {
                    f.a.dryTime = 0;
                    var lp = DropSpot(t, f.a.sp, near);
                    f.a.pos = lp;
                    S_MoveFish(f, FC.Tank, t.id, lp);
                    if (f.a.sp.water != t.Wet && f.a.sp.water != Water.None)
                        S_Toast(f.a.sp.name + " is a " + f.a.sp.water + "water fish! Wrong tank!", ToastKind.Warn, from);
                    if (locId == 0 && f.stolen) { f.stolen = false; }
                    if (locId == 0) f.a.owned = false;
                }
                CompanyHint(t, net[0].a.sp, from);
                S_Fx(0, SurfaceOf(t), Vector3.up);
            }
            else if (kind == 2) // sell bin
            {
                int total = 0;
                var hotOnes = new List<FishRt>();
                foreach (var f in net)
                {
                    int price = f.a.state == FishState.Dead ? 1 : Mathf.Max(3, f.a.sp.price / 2);
                    total += price;
                    Meta.I.fishSold++;
                    if (f.hot && f.a.state != FishState.Dead) hotOnes.Add(f);
                    S_RemoveFish(f);
                }
                Money(total, "Sold fish at the bin", at);
                foreach (var f in hotOnes) HotSold(f, false);
                if (hotOnes.Count > 0) { CheckRaid(); S_Meta(); } // once, after the whole batch: a raid confiscates every other hot fish
            }
        }

        bool CustomerSees(NetPlayer np)
        {
            if (np == null || customerNpc < 0 || !npcs.TryGetValue(customerNpc, out var n)) return false;
            if (!customerWatching) return false;
            var eye = n.transform.position + Vector3.up * 1.6f;
            var to = np.transform.position + Vector3.up * 1.3f - eye;
            if (to.magnitude > 11f) return false;
            float ang = Vector3.Angle(n.transform.forward, to);
            if (ang > 70f) return false;
            if (Physics.Raycast(eye, to.normalized, out var hit, to.magnitude - 0.3f, Layers.Solid & ~(1 << Layers.Glass),
                QueryTriggerInteraction.Ignore))
                return false;
            return true;
        }

        void CaughtStealing(ulong who, FishRt f)
        {
            Meta.I.timesCaught++;
            int fine = Mathf.Max(50, f.a.sp.price * 2);
            Meta.I.money -= fine;
            Meta.I.xp = Mathf.Max(0, Meta.I.xp - 20);
            // everything in the net goes back into its bucket / carrier
            foreach (var nf in FishIn(FC.Net, (int)who)) ToBox(nf);
            E(Op.Caught).U(who).I(customerNpc);
            if (npcs.TryGetValue(customerNpc, out var n)) { E(Op.NpcGoal).I(n.id).V(n.goal).B(3); }
            S_Toast("Fined $" + fine + " for attempted fish theft!", ToastKind.Bad);
            S_Meta();
        }

        // ------------------------------------------------------------------ packages
        void OpenPackage(ulong from, PropRt p, float yaw)
        {
            if (p.def.model == PM.Package)
            {
                var pos = p.T.position;
                var d = ItemDB.Get(p.content);
                S_RemoveProp(p);
                S_Fx(5, pos + Vector3.up * 0.2f, Vector3.up);
                if (d == null) return;
                for (int i = 0; i < Mathf.Max(1, p.count); i++)
                    S_SpawnProp(d.id, pos + new Vector3(i * 0.25f, 0, 0), Quaternion.Euler(0, yaw + 180, 0));
                S_Toast("Unboxed: " + d.name, ToastKind.Info, from);
            }
            else if (p.def.model == PM.TankBox)
            {
                if (locId != 0) { S_Toast("Set up new tanks in your shop.", ToastKind.Warn, from); return; }
                var pos = p.T.position;
                pos.y = 0;
                var spec = ItemDB.BoxSpec(p.def.id, p.content, srng.Next());
                if (!info.placeArea.Contains(new Vector3(pos.x, 1, pos.z)))
                {
                    S_Toast("Open the tank box on the shop floor.", ToastKind.Warn, from);
                    return;
                }
                float snapYaw = Mathf.Round(yaw / 90f) * 90f + 180;
                var half = FootHalf(spec, snapYaw);
                // big builds: slide it in from the walls so the whole footprint stands in the room
                var pa = info.placeArea;
                if (half.x * 2f + 0.1f > pa.size.x || half.y * 2f + 0.1f > pa.size.z)
                {
                    S_Toast("This tank is too big for the room! Try turning it (it faces you when you open it).", ToastKind.Warn, from);
                    return;
                }
                pos.x = Mathf.Clamp(pos.x, pa.min.x + half.x + 0.05f, pa.max.x - half.x - 0.05f);
                pos.z = Mathf.Clamp(pos.z, pa.min.z + half.y + 0.05f, pa.max.z - half.y - 0.05f);
                if (info.BlocksDoor(ToLocalRoot(pos), Mathf.Max(half.x, half.y) + 0.15f))
                {
                    S_Toast("Keep the doorway clear! Open the box somewhere else.", ToastKind.Warn, from);
                    return;
                }
                foreach (var t in tanks.Values)
                {
                    var th = FootHalf(t.v.spec, t.v.transform.eulerAngles.y);
                    var tp = t.v.transform.position;
                    if (Mathf.Abs(tp.x - pos.x) < th.x + half.x + 0.3f && Mathf.Abs(tp.z - pos.z) < th.y + half.y + 0.3f)
                    {
                        S_Toast("Too close to another tank.", ToastKind.Warn, from);
                        return;
                    }
                }
                foreach (var sh in props.Values)
                {
                    if (!Shelves.IsShelf(sh.def.model)) continue;
                    var ss = Shelves.Size(sh.def.model);
                    bool sd = Mathf.RoundToInt(sh.T.eulerAngles.y / 90f) % 2 != 0;
                    var sp = sh.T.position;
                    if (Mathf.Abs(sp.x - pos.x) < (sd ? ss.z : ss.x) * 0.5f + half.x + 0.05f
                        && Mathf.Abs(sp.z - pos.z) < (sd ? ss.x : ss.z) * 0.5f + half.y + 0.05f)
                    {
                        S_Toast("There's a shelf in the way.", ToastKind.Warn, from);
                        return;
                    }
                }
                S_RemoveProp(p);
                spec.substrate |= 64; // comes bare: build it up from the glass
                var nt = S_SpawnTank(spec, ToLocalRoot(pos), snapYaw, 0f, 0f, spec.water, 0, 0, true);
                nt.gravelOut = 1f;
                S_Fx(5, pos + Vector3.up * 0.5f, Vector3.up);
                if (spec.viv > 0)
                    S_Toast("New vivarium set up! It's bare: pour in a bag of soil, put up a wall, stand rocks and roots on the shore, fill the pool with a hose (fresh, or salt for a mangrove), then hang in a pool pump, a heat lamp and a UV light. Fish and animals come last, and check who gets along with whom.",
                        ToastKind.Good, from);
                else if (spec.water == Water.Land)
                    S_Toast("New terrarium set up! It's bare: pour in a bag of soil or sand, put up a wall, add plants and a cave, then a heat lamp, a UV light and (for the jungle) a misting system. The animals come last.",
                        ToastKind.Good, from);
                else S_Toast(
                    "New tank set up! It's bare: pour in a bag of gravel (AquaMart > Setup > Floors), put up a backdrop if you like, add decor, fill it with a hose, then add fish.",
                    ToastKind.Good, from);
            }
        }

        /// <summary>Half extents (x, z) of a tank's footprint (frame and stand included) turned to a 90-degree yaw.</summary>
        public static Vector2 FootHalf(TankSpec s, float yaw)
        {
            var e = TankShape.Extents(s.shape, s.size) + new Vector2(0.06f, 0.06f);
            int q = Mathf.RoundToInt(yaw / 90f) & 1;
            return q == 1 ? new Vector2(e.y, e.x) : e;
        }

        void Buy(ulong from, int item, int count)
        {
            var d = ItemDB.Get(item);
            if (d == null || d.hidden) return;
            if (d.cat == ItemCat.Tool && Meta.I.upgrades.Contains(d.id))
            {
                S_Toast("You already own that.", ToastKind.Info, from);
                return;
            }
            if (d.rep > Meta.I.Level) { S_Toast("Requires level " + d.rep + ".", ToastKind.Warn, from); return; }
            if (d.cat == ItemCat.Tool) count = 1;
            int cost = Meta.I.Price(d.price) * count;
            if (Meta.I.money < cost) { S_Toast("Not enough money!", ToastKind.Bad, from); return; }
            Meta.I.money -= cost;
            S_Stat(Stat.Spent, cost);
            if (d.cat == ItemCat.Supply)
            {
                int idx = ItemDB.SupplyIdx(d.id);
                Meta.I.supplies[idx] += count;
                S_Toast("Bought " + count + "x " + d.name + " (in stock: " + Meta.I.supplies[idx] + ")", ToastKind.Money, from);
            }
            else if (d.cat == ItemCat.Tool)
            {
                Meta.I.upgrades.Add(d.id);
                S_Toast("Unlocked " + d.name + "!", ToastKind.Good);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    if (locId == 0) DeliverNow(d, 1);
                    else pendingDeliveries.Add((d.cat == ItemCat.Tank ? -1
                        : d.cat == ItemCat.Care ? -2
                        : ItemDB.Package, d.id, d.cat == ItemCat.Care ? 0 : 1));
                }
                S_Toast(locId == 0 ? "Ordered " + count + "x " + d.name + " - delivered to the back room!"
                    : "Ordered " + count + "x " + d.name + " - delivered to your shop.", ToastKind.Money, from);
            }
            S_Meta();
        }

        public void BuyFish(ulong from, int sp, int count)
        {
            var s = FishDB.Get(sp);
            int cost = Meta.I.Price(s.price) * count;
            if (Meta.I.money < cost) { S_Toast("Not enough money!", ToastKind.Bad, from); return; }
            Meta.I.money -= cost;
            S_Stat(Stat.Spent, cost);
            if (locId == 0) S_SpawnProp(ItemDB.BagFor(s), DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, sp, count);
            else pendingDeliveries.Add((ItemDB.BagFor(s), sp, count));
            Dex(sp, 1);
            S_Toast("Bought " + count + "x " + s.name + ".", ToastKind.Money, from);
            S_Meta();
        }

        Vector3 DeliveryPoint()
        {
            var b = info.deliveryPos;
            int n = 0;
            foreach (var p in props.Values)
                if (p.holder == NoOne && p.tank < 0 && Vector3.Distance(p.T.position, root.TransformPoint(b)) < 1.4f)
                    n++;
            return root.TransformPoint(b + new Vector3((n % 4 - 1.5f) * 0.45f, 0.05f, (n / 4 % 3 - 1) * 0.45f));
        }

        void DeliverNow(ItemDef d, int count)
        {
            if (d.cat == ItemCat.Tank) S_SpawnProp(d.id, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.id, 1);
            else if (d.cat == ItemCat.Care) S_SpawnProp(d.id, DeliveryPoint(), Quaternion.identity); // comes ready to put on a shelf
            else S_SpawnProp(ItemDB.Package, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.id, count);
        }

        // ------------------------------------------------------------------ stations
        void InteractStation(ulong from, IK kind, int id)
        {
            var held = HeldBy(from);
            switch (kind)
            {
                case IK.Van:
                    if (locId == 0)
                    {
                        if (held != null) { VanStash(from, held); return; }
                        if (vanSeat[0] != NoOne)
                        {
                            S_Toast("Someone's driving the van! Wait until it's parked.", ToastKind.Info, from);
                            return;
                        }
                        if (Meta.I.job != null) BeginTrip();
                        else if (!UnloadByHand()) S_Toast("No job accepted. Open your phone (TAB) > Jobs.", ToastKind.Info, from);
                    }
                    else
                    {
                        if (held != null && !held.broken
                            && (jobDecorOrig.ContainsKey(held.id) || held.def.cat == ItemCat.Equipment && IsClientEquipment(held)))
                        {
                            S_Toast("That's the client's " + held.def.name + "! It goes back in the tank.", ToastKind.Warn, from);
                            return;
                        }
                        if (held != null && held.def.model == PM.CleanTable)
                        {
                            S_Toast("Fold the table up first (hold [F]).", ToastKind.Info, from);
                            return;
                        }
                        if (held != null && held.def.model == PM.Bucket && Meta.I.job != null && Meta.I.job.Night)
                        {
                            RackBucket(from, held);
                            return;
                        }
                        if (held != null)
                        {
                            int bk = BroughtKey(held);
                            if (bk != int.MinValue)
                            {
                                // your own things that came along: back in the van, home with you
                                jobBrought.Remove(bk);
                                string nm = Workshop.Name(held);
                                var hp = held.T.position;
                                S_RemoveProp(held);
                                S_Sound(SfxId.Door, hp);
                                S_Toast("Packed the " + nm + " back into the van.", ToastKind.Info, from);
                                return;
                            }
                        }
                        if (held != null
                            && (held.def.cat == ItemCat.Equipment || held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant
                                || held.def.model == PM.Package))
                        {
                            // stash an item in the van to take it home
                            if (held.def.model == PM.Package)
                                pendingDeliveries.Add((ItemDB.Package, held.content, Mathf.Max(1, held.count)));
                            else pendingDeliveries.Add((-2, held.def.id, held.broken ? 1 : 0));
                            S_RemoveProp(held);
                            S_Toast("Stashed in the van. It will be at your shop.", ToastKind.Info, from);
                            return;
                        }
                        if (MayLeaveJob(from))
                        {
                            if (Meta.I.job != null) BeginTrip(); else FinishJob();
                        }
                    }
                    break;
                case IK.DecoTable:
                    Glue(from, held);
                    break;
                case IK.SellBin:
                    if (held != null)
                    {
                        int price;
                        if (held.def.cat == ItemCat.Equipment)
                            price = held.broken ? Mathf.Max(5, held.def.price / 10) : held.def.price * 6 / 10;
                        else if (held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant) price = Workshop.Value(held) / 2;
                        else if (ItemDB.IsBag(held.def.model))
                        {
                            var s = FishDB.Get(held.content);
                            price = s.price * Mathf.Max(1, held.count) / 2;
                        }
                        else if (held.def.model == PM.TableCase || Shelves.IsBox(held.def.model)) price = held.def.price / 2;
                        else if (held.def.cat == ItemCat.Care) price = Mathf.Max(1, Workshop.Value(held) / 2);
                        else price = 1;
                        var at = held.T.position;
                        S_RemoveProp(held);
                        Money(price, "Sold " + Workshop.Name(held), at);
                    }
                    else S_Toast("Hold an item, or use the net (E) to sell fish here.", ToastKind.Info, from);
                    break;
                case IK.Trash:
                    if (held != null && !held.broken && (jobDecorOrig.ContainsKey(held.id) || IsClientEquipment(held)))
                    {
                        S_Toast("You can't throw away the client's " + held.def.name + "!", ToastKind.Warn, from);
                        break;
                    }
                    if (held != null)
                    {
                        var at = held.T.position;
                        bool junk = ItemDB.IsJunk(held.def.id) || held.def.model == PM.Package;
                        S_RemoveProp(held);
                        S_Fx(4, at, Vector3.up);
                        if (junk) { Meta.I.xp += 2; S_Meta(); }
                        S_Toast(junk ? "Junk trashed." : "Threw away " + held.def.name + ".", ToastKind.Info, from);
                    }
                    break;
                case IK.Customer:
                    if (customerNpc >= 0 && npcs.TryGetValue(customerNpc, out var n))
                    {
                        string line = Meta.I.job != null ? Story.CustomerLine(Meta.I.job, srng) : "Thank you dear!";
                        E(Op.NpcSay).I(n.id).Str(line);
                    }
                    break;
                case IK.Bed:
                    if (locId == 0) NewDay(true);
                    break;
                case IK.Boat: BoardBoat(from, id); break;
                case IK.RepairDesk: PartsCounter(from, held); break;
                case IK.LightSwitch:
                    E(Op.Lights).Bo(!lightsOff);
                    Commit();
                    S_Sound(SfxId.Click, NetPlayer.Get(from) != null ? NetPlayer.Get(from).transform.position : Vector3.zero);
                    break;
            }
        }

        // ------------------------------------------------------------------ jobs
        void AcceptJob(ulong from, int idx)
        {
            if (idx < 0 || idx >= Meta.I.board.Count) return;
            if (Meta.I.job != null)
            {
                S_Toast("You already have a job. Finish or cancel it first.", ToastKind.Warn, from);
                return;
            }
            var j = Meta.I.board[idx];
            if (Locations.Def(j.loc).level > Meta.I.Level)
            {
                S_Toast("Requires level " + Locations.Def(j.loc).level + ".", ToastKind.Warn, from);
                return;
            }
            Meta.I.active = idx;
            Meta.I.job = j;
            for (int i = 0; i < Meta.I.prog.Length; i++) Meta.I.prog[i] = 0;
            Meta.I.jobTime = 0;
            S_Toast("Job accepted: " + j.title + ". Hop in the van!", ToastKind.Good);
            S_Meta();
        }

        public void GoToJob()
        {
            var j = Meta.I.job;
            if (j == null) return;
            // the van's cargo rides along (night jobs: it stays at the shop); the shop save below still holds it
            // as if unloaded on the delivery pad, so nothing is lost if the game ends at the job
            var along = AtShop && !j.Night ? new List<Cargo>(vanCargo) : new List<Cargo>();
            if (j.Night) CargoToShop();
            // anything still in someone's hands stays in the shop, set down where they stood (it used to vanish)
            foreach (var p in new List<PropRt>(props.Values))
            {
                if (p.holder == NoOne || ItemDB.IsBag(p.def.model)) continue;
                var hnp = NetPlayer.Get(p.holder);
                var at = hnp != null ? hnp.transform.position + hnp.transform.forward * 0.5f : p.T.position;
                at = SafeGround(at, hnp != null ? hnp.transform.position + Vector3.up * 1.2f : at + Vector3.up);
                E(Op.PropPlace).I(p.id).V(at).Q(Quaternion.Euler(0, p.T.eulerAngles.y, 0)).I(-1).I(-1);
            }
            Commit();
            SaveShop();
            CarryFish();
            S_LoadLocation(j.loc, j.seed);
            PopulateJob(j);
            UnloadAlong(along);
            RestoreCarry();
            for (int i = 0; i < Meta.I.prog.Length; i++) Meta.I.prog[i] = 0;
            Meta.I.jobTime = 0;
            S_Meta();
            S_Popup(j.title, j.blurb + "\n\n<b>Tasks:</b> see the list on the right.\nClient: " + j.client);
            Music.Play(info.music);
        }

        void PopulateJob(JobOffer j)
        {
            if (j.water == Water.Land)
            {
                if (j.Setup) PopulateTerraSetup(j); else PopulateTerra(j);
                return;
            }
            if (j.Setup) { PopulateSetup(j); return; }
            if (j.Night) { PopulateNight(j); return; }
            var rng = new System.Random(j.seed);
            var def = Locations.Def(j.loc);
            int maxR = Mathf.Clamp(def.level / 2, 0, 4);
            bool weird = j.loc == 7 || j.loc == 10 || j.loc == 2 || j.loc == 11;
            int fishLeft = j.fish;
            int brokenLeft = j.broken;
            var decorPool = new List<ItemDef>();
            bool pond = Locations.IsPond(j.loc);
            // ponds get stones, wood and hardy plants (plus the odd gnome), not castles and shipwrecks
            string[] pondDecor = { "River Stones", "Slate Stack", "Lava Rock", "Driftwood", "Moss Ball", "Vallisneria", "Java Fern",
                "Anubias", "Garden Gnome", "Stone Head" };
            foreach (var d in ItemDB.All)
                if ((d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) && (d.water == Water.None || d.water == j.water) && !d.hidden
                    && !d.land && Scapes.Loose(d) && (!pond || System.Array.IndexOf(pondDecor, d.name) >= 0))
                    decorPool.Add(d);
            if (decorPool.Count == 0) foreach (var d in ItemDB.All)
                if (d.cat == ItemCat.Decor && !d.hidden) decorPool.Add(d);
            // the ocean park: only today's tanks are dirty, the others are clean show tanks (stocked, but not part of the job)
            bool park = Locations.Massive(j.loc);
            int todayA = -1, todayB = -1;
            if (park)
            {
                Jobs.ParkToday(j.seed, out todayA, out todayB);
                decorPool.RemoveAll(d => System.Array.IndexOf(ParkDecorNo, d.name) >= 0);
            }
            int si = Scapes.For(j);
            var scape = si < 0 ? null : Scapes.All[si];
            for (int ti = 0; ti < info.tankSlots.Count; ti++)
            {
                var slot = info.tankSlots[ti];
                var spec = slot.spec;
                spec.water = j.water;
                var sc = ti == 0 ? scape : null;
                var at = slot.pos;
                if (sc != null) { spec = sc.Spec(spec); at = Scapes.Back(sc, slot.pos, slot.yaw, slot.spec.size); }
                bool show = park && ti != todayA && ti != todayB;
                int dirt = show ? 0 : j.dirt;
                float murk = dirt / 255f * 0.65f;
                var t = S_SpawnTank(spec, at, slot.yaw, 1f, murk, j.water, rng.Next(1, 99999), (byte)dirt, false);
                t.show = show;
                // equipment
                var types = pond ? new List<EquipType> { EquipType.Filter, EquipType.AirPump }
                    : new List<EquipType> { EquipType.Filter, EquipType.Heater, EquipType.Light,
                        j.water == Water.Salt ? EquipType.Skimmer
                            : EquipType.AirPump };
                if (park) types.Clear(); // (the park has its own machine rooms)
                if (sc != null && sc.open) types.Remove(EquipType.Light); // (something grows out of the top: no hood)
                foreach (var et in types)
                {
                    int tier = Mathf.Clamp(1 + def.level / 4, 1, 3);
                    var ed = pond ? ItemDB.PondEquip(et, tier) : ItemDB.Equip(et, tier);
                    if (ed == null) continue;
                    bool broken = brokenLeft > 0
                        && (rng.NextDouble() < 0.5 || ti == info.tankSlots.Count - 1 && et == types[types.Count - 1]
                            || brokenLeft >= types.Count);
                    if (broken) brokenLeft--;
                    var p = S_SpawnProp(ed.id, Vector3.zero, Quaternion.identity, broken, t.id, (int)et, rng.Next(), (byte)(j.dirt * 0.8f));
                    jobSlotOrig[t.id * 8 + (int)et] = ed.id;
                    jobEquipIds.Add(p.id);
                    if (broken)
                    {
                        jobSlotsNeeded[t.id * 8 + (int)et] = 1;
                        // replacement in a package next to the van
                        var rep = pond ? ItemDB.PondEquip(et, ed.tier) : ItemDB.Equip(et, ed.tier);
                        S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0, rep.id, 1);
                    }
                }
                // decor
                // a 14 m tank had 56
                int nDecor = pond ? 3 + rng.Next(0, 3) : Mathf.Min(24, Mathf.RoundToInt(spec.size.x * 4 + rng.Next(0, 3)));
                if (park) nDecor = slot.decor;
                if (sc != null) { nDecor = 0; S_Scape(t, sc, (byte)Mathf.Clamp(dirt + 30, 0, 255), rng); }
                for (int k = 0; k < nDecor; k++)
                {
                    var d = decorPool[rng.Next(decorPool.Count)];
                    var lp = new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.85f, 0,
                        ((float)rng.NextDouble() - 0.5f) * spec.size.z * 0.7f - spec.size.z * 0.05f);
                    lp.y = t.v.baseY - 0.01f;
                    lp = InFront(t.v, d, lp);
                    float dy = (float)rng.NextDouble() * 360;
                    if (PropArt.IsNatural(d.model))
                    {
                        Scapes.Keep(d, t.v, ref lp, dy);
                        lp.y = t.v.BedY(lp.x, lp.z) - 0.005f;
                    }
                    var dp = S_SpawnProp(d.id, t.v.LocalToWorld(lp), t.v.transform.rotation * Quaternion.Euler(0, dy, 0), false, t.id, -1,
                        rng.Next(), (byte)(show ? 0 : Mathf.Clamp(j.dirt + 30, 0, 255)));
                    jobDecorOrig[dp.id] = d.id;
                }
                // junk
                int nJunk = ti == 0 ? j.junk : 0;
                int[] junkIds = { ItemDB.Boot, ItemDB.Can, ItemDB.Sock };
                for (int k = 0; k < nJunk; k++)
                {
                    var lp = new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.8f, t.v.baseY,
                        ((float)rng.NextDouble() - 0.5f) * spec.size.z * 0.6f);
                    // (in front of the picture, not inside a rock)
                    if (sc != null)
                    {
                        lp.z = spec.size.z * (0.24f + 0.12f * (float)rng.NextDouble());
                        lp.y = t.v.BedY(lp.x, lp.z) + 0.01f;
                    }
                    int junk = junkIds[rng.Next(3)];
                    lp = InFront(t.v, ItemDB.Get(junk), lp);
                    var p = S_SpawnProp(junk, t.v.LocalToWorld(lp),
                        t.v.transform.rotation * Quaternion.Euler(0, rng.Next(360), rng.Next(-30, 30)), false, t.id, -1);
                    jobJunk.Add(p.id);
                }
                // fish
                int nFish = ti == info.tankSlots.Count - 1 ? fishLeft
                    : Mathf.Min(fishLeft, Mathf.CeilToInt(j.fish * spec.size.x / TotalWidth()));
                if (park) nFish = slot.fishN;
                fishLeft -= nFish;
                for (int k = 0; k < nFish; k++)
                {
                    FishSpecies sp;
                    if (sc != null) sp = FishDB.ByName(sc.fish[k % sc.fish.Length]) ?? FishDB.Roll(rng, j.water, 1, false, false);
                    else if (park) sp = FishDB.ByName(slot.fish[k % slot.fish.Length]) ?? FishDB.Roll(rng, j.water, 1, false, false);
                    else if (j.loc == 11 && k == 0) sp = FishDB.ByName("Leviathan Guppy") ?? FishDB.Roll(rng, j.water, 4, true, true);
                    else if (pond) sp = FishDB.RollPond(rng, maxR, j.loc == 13, false);
                    else sp = FishDB.Roll(rng, j.water, maxR, j.loc == 7 || j.loc == 10, weird);
                    if (!park && spec.size.x < 0.8f && sp.length > 0.25f) sp = FishDB.Roll(rng, j.water, 1, false, false);
                    var f = S_SpawnFish(sp.id, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, rng), 0, false, true);
                    jobFish.Add(f.a.uid);
                }
            }
            // the fish bucket waits by the van
            S_SpawnProp(ItemDB.Bucket, BucketSpot(), Quaternion.identity);
            // new gravel for a gravel swap: one bag per tank, a different kind than what's in there now
            if (j.Has(Task.GravelSwap))
            {
                int k = 0;
                foreach (var t in tanks.Values)
                {
                    jobGravelOrig[t.id] = t.v.spec.substrate & 63;
                    int sub = PickFloor(rng, j.water, def.level, t.v.spec.substrate & 63);
                    S_SpawnProp(ItemDB.FloorItem(sub), LoadSpot(loadNext++), LoadRot);
                    k++;
                }
            }
            // decor to add
            for (int k = 0; k < j.decorWanted; k++)
            {
                var d = decorPool[rng.Next(decorPool.Count)];
                S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0, d.id, 1);
            }
            JobPeople(j);
            // the neglected tanks have snails and lime crust inside: a job for a shrunk diver (paid per critter)
            foreach (var t in new List<TankRt>(tanks.Values))
                if (!t.shop && !t.show && t.level > 0.3f && !t.v.spec.Pond)
                {
                    int n = Mathf.Clamp(j.dirt / 70 + rng.Next(0, 3), 1, 6) + (t.v.Giant && t.v.RimWorld > root.position.y + 5f ? 3 : 0);
                    for (int k = 0; k < n; k++)
                        S_SpawnGrowth(t, rng.NextDouble() < 0.45 ? Snail : Crust, 0.4f + (float)rng.NextDouble() * 0.6f);
                }
        }

        /// <summary>A tank floor a client could want: fits the water, not grander than the job, not the one they have.</summary>
        static int PickFloor(System.Random rng, Water w, int level, int not)
        {
            var pool = new List<int>();
            for (int i = 0; i < FloorArt.Count; i++) if (i != not && FloorArt.Get(i).level <= level + 1 && FloorArt.Fits(i, w)) pool.Add(i);
            return pool[rng.Next(pool.Count)];
        }

        static int PickBack(System.Random rng, Water w, int level)
        {
            var pool = new List<int>();
            for (int i = 1; i < BackArt.Count; i++) if (BackArt.Get(i).level <= level + 1 && BackArt.Fits(i, w))
            {
                pool.Add(i);
                if (BackArt.Get(i).wall) pool.Add(i);
            }
            return pool[rng.Next(pool.Count)];
        }

        /// <summary>Things that look silly as big as a house.</summary>
        static readonly string[] ParkDecorNo = { "Moss Ball", "Garden Gnome" };

        float TotalWidth()
        {
            float w = 0;
            foreach (var s in info.tankSlots) w += s.spec.size.x;
            return Mathf.Max(0.1f, w);
        }

        /// <summary>Setup job: bare, dry tanks; everything the client ordered is laid out by the van.</summary>
        void PopulateSetup(JobOffer j)
        {
            var rng = new System.Random(j.seed);
            var def = Locations.Def(j.loc);
            int maxR = Mathf.Clamp(def.level / 2, 0, 3);
            var vr = LoadRot;
            // a neat grid in the loading zone in front of the house (or beside the van)
            Vector3 Next() => LoadSpot(loadNext++);
            int fishLeft = j.fish;
            var decorPool = new List<ItemDef>();
            foreach (var d in ItemDB.All)
                if ((d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) && (d.water == Water.None || d.water == j.water) && !d.hidden
                    && !d.land && Scapes.Loose(d) && d.price >= 12)
                    decorPool.Add(d);
            for (int ti = 0; ti < info.tankSlots.Count; ti++)
            {
                var slot = info.tankSlots[ti];
                var spec = slot.spec;
                spec.water = j.water;
                int sub = PickFloor(rng, j.water, def.level, -1);
                spec.background = 0; // the backdrop is part of the order too
                spec.substrate = (spec.substrate & ~63) | sub | 64; // bare: no gravel yet
                var t = S_SpawnTank(spec, slot.pos, slot.yaw, 0f, 0f, j.water, rng.Next(1, 99999), (byte)j.dirt, false);
                // the client's gravel (the same kind the tank was designed for)
                S_SpawnProp(ItemDB.FloorItem(sub), Next(), vr);
                int back = PickBack(rng, j.water, def.level);
                jobBack[t.id] = back;
                S_SpawnProp(ItemDB.BackItem(back), Next(), vr);
                // the gear, boxed
                var types = new List<EquipType> { EquipType.Filter, EquipType.Heater, EquipType.Light,
                    j.water == Water.Salt ? EquipType.Skimmer
                        : EquipType.AirPump };
                foreach (var et in types)
                {
                    var ed = ItemDB.Equip(et, Mathf.Clamp(1 + def.level / 4, 1, 3));
                    if (ed == null) continue;
                    jobSlotsNeeded[t.id * 8 + (int)et] = 1;
                    S_SpawnProp(ItemDB.Package, Next(), vr, false, -1, -1, 0, 0, ed.id, 1);
                }
                // the fish, bagged by species (one to three kinds per tank)
                int nFish = ti == info.tankSlots.Count - 1 ? fishLeft
                    : Mathf.Min(fishLeft, Mathf.CeilToInt(j.fish * spec.size.x / TotalWidth()));
                fishLeft -= nFish;
                int kinds = Mathf.Clamp(1 + rng.Next(0, 3), 1, Mathf.Max(1, nFish));
                for (int k = 0; k < kinds && nFish > 0; k++)
                {
                    int c = k == kinds - 1 ? nFish : Mathf.Max(1, nFish / (kinds - k));
                    nFish -= c;
                    var sp = FishDB.Roll(rng, j.water, maxR, false, false);
                    if (spec.size.x < 0.8f && sp.length > 0.25f) sp = FishDB.Roll(rng, j.water, 0, false, false);
                    S_SpawnProp(ItemDB.FishBag, Next(), vr, false, -1, -1, 0, 0, sp.id, c);
                    jobStockTotal += c;
                }
            }
            for (int k = 0; k < j.decorWanted; k++)
            {
                var d = decorPool[rng.Next(decorPool.Count)];
                S_SpawnProp(ItemDB.Package, Next(), vr, false, -1, -1, 0, 0, d.id, 1);
            }
            JobPeople(j);
        }

        void EvaluateTasks()
        {
            var j = Meta.I.job;
            if (j == null || locId == 0 || locId != j.loc) return;
            var pr = Meta.I.prog;
            float Avg(Func<TankRt, float> f)
            {
                float s = 0;
                int n = 0;
                foreach (var t in tanks.Values)
                {
                    if (t.show) continue;
                    s += f(t);
                    n++;
                }
                return n == 0 ? 1 : s / n;
            }
            // per tank: drained once, then refilled with the right water (tanks can be done one after the other)
            foreach (var t in tanks.Values)
            {
                if (t.level <= 0.15f) tanksDrained.Add(t.id);
                if (tanksDrained.Contains(t.id) && t.level >= 0.88f && RightWater(t, j)) tanksRefilled.Add(t.id);
            }
            // catch: every job fish has been out of its tank at least once (a fish counts once, wherever it is now)
            int alive = 0, caught = 0, back = 0, stolen = 0;
            foreach (var uid in jobFish)
            {
                if (!fish.TryGetValue(uid, out var f)) continue;
                if (f.a.state == FishState.Dead) continue;
                alive++;
                if (f.c != FC.Tank) jobFishCaught.Add(uid);
                if (f.stolen) { stolen++; continue; }
                if (!jobFishCaught.Contains(uid)) continue;
                caught++;
                // returned: caught, then put back into a tank that has water in it again
                if (f.c == FC.Tank && tanks.TryGetValue(f.cid, out var ft)
                    && (ft.Land && f.a.sp.critter != null || ft.level >= (ft.Viv ? 0.35f : 0.6f) && f.a.sp.critter == null && !ft.Dry))
                    back++;
            }
            int caughtAll = 0;
            foreach (var uid in jobFish) if (jobFishCaught.Contains(uid) && fish.TryGetValue(uid, out var f) && f.a.state != FishState.Dead)
                caughtAll++;
            if (alive == 0 || caughtAll >= alive) allCaughtOnce = true;
            pr[(int)Task.Catch] = allCaughtOnce ? 1 : caughtAll / (float)alive;
            float drainSum = 0, refillSum = 0;
            int wetN = 0, outN = 0, inN = 0;
            foreach (var t in tanks.Values)
            {
                if (t.Dry) continue;
                wetN++;
                bool was = tanksDrained.Contains(t.id);
                if (was) outN++;
                if (tanksRefilled.Contains(t.id)) inN++;
                drainSum += was ? 1 : Mathf.Clamp01((1 - t.level) / 0.85f);
                refillSum += tanksRefilled.Contains(t.id) ? 1 : was ? Mathf.Clamp01(t.level / 0.9f) * (RightWater(t, j) ? 1 : 0.5f) : 0;
            }
            pr[(int)Task.Drain] = wetN == 0 ? 1 : drainSum / wetN;
            pr[(int)Task.GlassIn] = Avg(t => t.v.AvgGlassClean(0));
            pr[(int)Task.GlassOut] = Avg(t => t.v.AvgGlassClean(1));
            pr[(int)Task.Gravel] = Avg(t => t.v.gravel != null ? t.v.gravel.Clean01 : 1);
            float ds = 0;
            int dn = 0;
            foreach (var p in props.Values)
                if ((p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant) && p.v.dirt != null && p.v.dirt.initialSum > 0)
                {
                    ds += p.v.dirt.Clean01;
                    dn++;
                }
            pr[(int)Task.Decor] = dn == 0 ? 1 : ds / dn;
            int need = jobSlotsNeeded.Count, ok = 0;
            foreach (var kv in jobSlotsNeeded)
            {
                int tid = kv.Key / 8, slot = kv.Key % 8;
                foreach (var p in props.Values) if (p.tank == tid && p.slot == slot && !p.broken) { ok++; break; }
            }
            // (setup jobs: the backdrop counts like a piece of gear)
            foreach (var kv in jobBack)
            {
                need++;
                if (tanks.TryGetValue(kv.Key, out var bt) && bt.v.spec.background == kv.Value) ok++;
            }
            pr[(int)Task.Equip] = need == 0 ? 1 : ok / (float)need;
            pr[(int)Task.Refill] = wetN == 0 ? 1 : refillSum / wetN;
            // return: of the fish that are not stolen, how many went out and came back (none out yet = nothing returned)
            int returnable = alive - stolen;
            pr[(int)Task.Return] = returnable <= 0 ? (allCaughtOnce ? 1 : 0) : Mathf.Clamp01(back / (float)returnable);
            int junkLeft = 0;
            foreach (var id in jobJunk) if (props.ContainsKey(id)) junkLeft++;
            pr[(int)Task.Junk] = jobJunk.Count == 0 ? 1 : 1 - junkLeft / (float)jobJunk.Count;
            int placed = 0;
            foreach (var id in jobDecorNew) if (props.TryGetValue(id, out var p) && p.tank >= 0) placed++;
            pr[(int)Task.Rearrange] = j.decorWanted == 0 ? 1 : Mathf.Clamp01(placed / (float)j.decorWanted);
            // gravel swap: half for scooping the old bed out, half for a new bag poured in
            float swap = 0;
            foreach (var t in tanks.Values)
                swap += jobGravelPoured.Contains(t.id) ? 0.5f + 0.5f * (1f - t.gravelOut) : 0.5f * t.gravelOut;
            pr[(int)Task.GravelSwap] = tanks.Count == 0 ? 1 : swap / tanks.Count;
            // setup jobs
            pr[(int)Task.Pour] = Avg(t => 1f - t.gravelOut);
            pr[(int)Task.Install] = pr[(int)Task.Equip];
            int stocked = 0;
            foreach (var uid in jobFish)
                if (fish.TryGetValue(uid, out var sf) && sf.a.state != FishState.Dead && sf.c == FC.Tank
                    && tanks.TryGetValue(sf.cid, out var st)
                    && (st.Land && sf.a.sp.critter != null || st.level >= (st.Viv ? 0.35f : 0.6f) && st.Wet == sf.a.sp.water))
                    stocked++;
            pr[(int)Task.Stock] = jobStockTotal <= 0 ? 1 : Mathf.Clamp01(stocked / (float)jobStockTotal);
            if (j.Has(Task.Climate)) pr[(int)Task.Climate] = Avg(ClimateProgress);
            if (j.Night) NightProgress(j);
            var outNow = OutOfTankList();
            if (outNow != jobOut) jobOut = outNow;
            S_Meta();
        }

        /// <summary>The kind of water this tank should hold at a job: the job's, or what lives in the pool of a client's
        /// vivarium.</summary>
        bool RightWater(TankRt t, JobOffer j) => t.Viv ? !jobPool.TryGetValue(t.id, out var w) || t.Wet == w : t.type == j.water;
        readonly Dictionary<int, Water> jobPool = new Dictionary<int, Water>();

        /// <summary>The client's things that are not (back) in a tank: decor taken out, equipment slots without a
        /// working item (taken out, or broken and not replaced yet). Empty = the crew may leave.</summary>
        public string OutOfTankList()
        {
            var names = new List<string>();
            foreach (var kv in jobDecorOrig)
            {
                if (!props.TryGetValue(kv.Key, out var p)) continue; // gone (lost): fined at payout instead
                if (p.tank < 0 || p.holder != NoOne || p.flying) names.Add(p.def.name);
            }
            foreach (var kv in jobSlotOrig)
            {
                // only slots the crew emptied: a broken original nobody touched just lowers the pay (Equip task)
                if (!jobSlotTouched.Contains(kv.Key)) continue;
                int tid = kv.Key / 8, slot = kv.Key % 8;
                bool working = false;
                foreach (var p in props.Values) if (p.tank == tid && p.slot == slot && !p.broken && p.holder == NoOne)
                {
                    working = true;
                    break;
                }
                if (!working)
                {
                    var d = ItemDB.Get(kv.Value);
                    names.Add((d != null ? d.name : "Equipment") + (jobSlotsNeeded.ContainsKey(kv.Key) ? " (replace it)" : ""));
                }
            }
            if (names.Count == 0) return "";
            if (names.Count > 3) return string.Join(", ", names.GetRange(0, 3)) + " +" + (names.Count - 3) + " more";
            return string.Join(", ", names);
        }

        /// <summary>Server gate for leaving a job: everything of the client's must be back in its tank.</summary>
        bool MayLeaveJob(ulong from)
        {
            if (Meta.I.job == null || locId == 0) return true;
            jobOut = OutOfTankList();
            if (jobOut.Length == 0) return true;
            S_Toast("Put the client's things back in the tank first: " + jobOut, ToastKind.Warn, from);
            S_Sound(SfxId.Error, root.TransformPoint(info.van));
            S_Meta();
            return false;
        }

        int LostClientItems(out int value)
        {
            int n = 0;
            value = 0;
            foreach (var kv in jobDecorOrig) if (!props.ContainsKey(kv.Key))
            {
                n++;
                var d = ItemDB.Get(kv.Value);
                value += d != null ? d.price : 20;
            }
            return n;
        }

        public float JobCompletion()
        {
            var j = Meta.I.job;
            if (j == null) return 0;
            float s = 0;
            int n = 0;
            for (int i = 0; i < (int)Task.Count; i++) if (j.Has((Task)i))
            {
                s += Mathf.Clamp01(Meta.I.prog[i] / Jobs.DoneAt((Task)i));
                n++;
            }
            return n == 0 ? 1 : s / n;
        }

        /// <summary>The job has cleaning tasks and every one of them is polished to <see cref="Jobs.Spotless"/>.</summary>
        public static bool JobSpotless()
        {
            var j = Meta.I.job;
            if (j == null) return false;
            int n = 0;
            for (int i = 0; i < (int)Task.Count; i++)
                if (j.Has((Task)i) && Jobs.IsCleaning((Task)i))
                {
                    n++;
                    if (Meta.I.prog[i] < Jobs.Spotless) return false;
                }
            return n > 0;
        }

        public void FinishJob()
        {
            var j = Meta.I.job;
            if (j == null) { TravelHome(); return; }
            if (j.Night) { FinishNight(false, null); return; }
            EvaluateTasks();
            float comp = JobCompletion();
            int dead = 0, stolen = 0, missing = 0, stolenValue = 0;
            foreach (var uid in jobFish)
            {
                if (!fish.TryGetValue(uid, out var f)) { missing++; continue; }
                if (f.a.state == FishState.Dead) dead++;
                else if (f.stolen) { stolen++; stolenValue += f.a.sp.price; }
                else if (f.c != FC.Tank && f.c != FC.Pocket) missing++;
            }
            int pay = Mathf.RoundToInt(j.pay * (0.1f + 0.9f * comp) * Meta.I.PayMul);
            var sb = new System.Text.StringBuilder();
            sb.Append("Completion: <b>" + Mathf.RoundToInt(comp * 100) + "%</b>\n");
            sb.Append("Pay: $" + pay + "  <color=#8890b0>(job worth $" + j.pay
                + (Meta.I.PayMul > 1f ? ", Smooth Talker +" + Mathf.RoundToInt((Meta.I.PayMul - 1f) * 100) + "%" : "") + ")</color>\n");
            if (comp < 0.35f) sb.Append("<color=#ff9a40>" + j.client + " is not impressed with the half-done job.</color>\n");
            int timeBonus = 0;
            float par = 240 + j.stars * 120;
            if (comp > 0.9f && Meta.I.jobTime < par)
            {
                timeBonus = Mathf.RoundToInt(j.pay * 0.2f);
                sb.Append("Speed bonus: +$" + timeBonus + "\n");
            }
            bool spotless = JobSpotless() && comp > 0.99f;
            int spotlessBonus = spotless ? Mathf.RoundToInt(j.pay * 0.25f * Meta.I.PayMul) : 0;
            if (spotless) sb.Append("<color=#7ff0ff>Spotless! Every surface sparkles: +$" + spotlessBonus + "</color>\n");
            int deathPenalty = dead * Mathf.Max(20, j.pay / 10);
            if (dead > 0) sb.Append((j.water == Water.Land ? "Dead animals (" : "Dead fish (") + dead + "): -$" + deathPenalty + "\n");
            int missPenalty = missing * Mathf.Max(15, j.pay / 15);
            if (missing > 0)
                sb.Append((j.water == Water.Land ? "Animals left in the carrier / on the floor (" : "Fish left in bucket/floor (") + missing
                    + "): -$" + missPenalty + "\n");
            int stealPenalty = 0;
            if (stolen > 0)
            {
                double chance = 0.2 + 0.12 * (stolen - 1);
                if (srng.NextDouble() < chance)
                {
                    stealPenalty = stolenValue * 2 + 50;
                    sb.Append("<color=#ff6060>" + j.client + " noticed " + stolen
                        + (j.water == Water.Land ? " missing animals! -$" : " missing fish! -$") + stealPenalty + "</color>\n");
                    Meta.I.timesCaught++;
                }
                else sb.Append("<color=#a0a0ff>Nobody noticed the " + stolen + (j.water == Water.Land ? " animals" : " fish")
                    + " in your pockets...</color>\n");
            }
            int lost = LostClientItems(out int lostValue), lostPenalty = 0;
            if (lost > 0)
            {
                lostPenalty = Mathf.RoundToInt(lostValue * 1.5f) + 10 * lost;
                sb.Append("<color=#ff9a40>Client's items lost (" + lost + "): -$" + lostPenalty + "</color>\n");
            }
            float wet = WetLitres();
            int wetPenalty = 0;
            if (wet > 0.3f)
            {
                wetPenalty = Mathf.RoundToInt(15 + wet * 4);
                sb.Append("<color=#ff9a40>Water on " + j.client + "'s floor (" + Mathf.RoundToInt(Mathf.Max(1, wet)) + " L): -$"
                    + wetPenalty + "</color>\n");
            }
            int total =
                Mathf.Max(0, pay + timeBonus + spotlessBonus - deathPenalty - missPenalty - stealPenalty - lostPenalty - wetPenalty);
            // 5 stars = spotless
            int stars = Mathf.Clamp(Mathf.RoundToInt(comp * 4.4f + (spotless ? 0.6f : 0f) - dead - (stealPenalty > 0 ? 2 : 0)), 1, 5);
            int xp = Mathf.RoundToInt((40 + j.pay * 0.15f) * (0.4f + stars * 0.12f) * (0.25f + 0.75f * comp) * (spotless ? 1.35f : 1f));
            sb.Append("\n<size=140%>Total: <b>$" + total + "</b></size>\n");
            sb.Append(new string('★', stars) + new string('☆', 5 - stars) + "   +" + xp + " XP"
                + (spotless ? " <color=#7ff0ff>(spotless +35%)</color>" : ""));
            int oldLevel = Meta.I.Level;
            Meta.I.money += total;
            Meta.I.xp += xp;
            Meta.I.jobsDone++;
            S_Stat(Stat.Earned, total);
            if (stars >= 5) S_Stat(Stat.PerfectJobs);
            if (j.water == Water.Land) S_Stat(j.Viv ? Stat.PoolJobs : Stat.LandJobs);
            if (Meta.I.Level > oldLevel) sb.Append("\n\n<color=#ffd040>LEVEL UP! You are now level " + Meta.I.Level + "!</color>");
            S_Popup("JOB COMPLETE: " + j.title, sb.ToString());
            Story.OnJobDone(j, stars);
            // remove the offer
            if (Meta.I.active >= 0 && Meta.I.active < Meta.I.board.Count) Meta.I.board.RemoveAt(Meta.I.active);
            Meta.I.active = -1;
            Meta.I.job = null;
            if (!Meta.I.tutorialDone) Meta.I.tutorialDone = true;
            S_Meta();
            TravelHome();
            NewDay(false);
        }

        public void TravelHome()
        {
            CarryFish();
            var usedUp = BroughtUsedUp();
            // stash broken equipment held by players (your own gear that came along is already in the shop save)
            foreach (var p in props.Values) if (p.holder != NoOne && p.def.cat == ItemCat.Equipment && BroughtKey(p) == int.MinValue)
                pendingDeliveries.Add((-2, p.def.id, p.broken ? 1 : 0));
            S_LoadLocation(0, 1);
            LoadShop();
            foreach (var c in usedUp) RemoveShopCopy(c);
            RestoreCarry();
            foreach (var d in pendingDeliveries)
            {
                if (d.item == ItemDB.FishBag || d.item == ItemDB.CritterBox)
                    S_SpawnProp(d.item, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.content, d.count);
                else if (d.item == -2) S_SpawnProp(d.content, DeliveryPoint(), Quaternion.identity, d.count == 1);
                else if (d.item == -1) S_SpawnProp(d.content, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.content, 1);
                else if (d.item == -3)
                    S_SpawnProp(ItemDB.CustomTank, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.content, 1);
                else S_SpawnProp(ItemDB.Package, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.content, d.count);
            }
            pendingDeliveries.Clear();
            Music.Play(0);
            S_Meta();
        }

        void CarryFish()
        {
            carry.Clear();
            foreach (var f in fish.Values)
            {
                if (f.c != FC.Pocket && f.c != FC.Net) continue;
                if (f.a.state == FishState.Dead) continue;
                ulong who = (ulong)f.cid;
                if (!carry.TryGetValue(who, out var l)) carry[who] = l = new List<(int, float, bool, FC, bool)>();
                l.Add((f.a.sp.id, f.a.sick, f.stolen, f.c, f.hot));
            }
        }

        void RestoreCarry()
        {
            foreach (var kv in carry)
                foreach (var e in kv.Value)
                    S_SpawnFish(e.sp, e.c, (int)kv.Key, Vector3.zero, e.sick, false, false, e.stolen, e.hot);
            carry.Clear();
        }

        readonly List<FishRt> hotOvernight = new List<FishRt>();

        public void NewDay(bool slept)
        {
            Meta.I.day++;
            hotOvernight.Clear();
            // passive shop sales while away
            if (locId == 0)
            {
                int sold = 0, income = 0, soldLand = 0;
                foreach (var t in new List<TankRt>(tanks.Values))
                {
                    if (!t.shop) continue;
                    float clean = Mathf.Clamp01((t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f);
                    int decor = 0;
                    foreach (var p in props.Values) if (p.tank == t.id && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                        decor += Workshop.Beauty(p);
                    decor += ScapeBeauty(t);
                    var pfx = Plants.In(this, t.id);
                    float chance =
                        Mathf.Clamp(0.15f + 0.35f * clean + decor * 0.01f + 0.08f * Plants.Stack(pfx[(int)PlantFx.Popular])
                            - 0.04f * pfx[(int)PlantFx.Fake], 0.05f, 0.8f);
                    float priceMul = 1f + 0.12f * Plants.Stack(pfx[(int)PlantFx.SellsMore]);
                    if (t.Land) chance = Mathf.Clamp(chance - 0.05f * Mess(t.id) - (ClimateOk(t) ? 0 : 0.1f), 0.05f, 0.8f);
                    int lived = t.Land ? CountAlive(t.id) : 0; // (whoever moves out in the evening leaves something behind too)
                    foreach (var f in FishIn(FC.Tank, t.id))
                    {
                        if (f.a.state == FishState.Dead) { S_RemoveFish(f); continue; }
                        if (srng.NextDouble() < chance)
                        {
                            int price = Mathf.RoundToInt(f.a.sp.price * (0.9f + 0.5f * clean) * (f.a.sick > 0.3f ? 0.5f : 1f) * priceMul);
                            income += price;
                            sold++;
                            if (f.a.sp.critter != null) soldLand++;
                            if (f.hot) hotOvernight.Add(f);
                            S_RemoveFish(f);
                        }
                    }
                    // cloudiness creeps in overnight: a running filter and water-clearing plants hold it back
                    bool filt = EquipIn(t, EquipType.Filter) is PropRt fp && !fp.broken;
                    if (t.Viv)
                        t.murk = Mathf.Clamp01(PumpRuns(t) ? t.murk * 0.4f
                            : t.murk + 0.18f * (1f - 0.4f * Plants.Stack(pfx[(int)PlantFx.ClearWater]) / 1.9f));
                    if (t.Land)
                    {
                        NightMess(t, lived);
                        if (t.Viv) S_Water(t);
                        continue;
                    }
                    t.murk = Mathf.Clamp01(
                        t.murk + 0.08f * (filt ? 0.4f : 1f) * (1f - 0.4f * Plants.Stack(pfx[(int)PlantFx.ClearWater]) / 1.9f));
                }
                OvernightCare(out int bits, out int careIncome);
                if (sold > 0 || bits > 0)
                {
                    Meta.I.money += income + careIncome;
                    Meta.I.fishSold += sold;
                    S_Stat(Stat.Earned, income + careIncome);
                    string what =
                        (sold > 0 ? "<b>" + (soldLand == 0 ? sold + " fish"
                            : soldLand == sold ? sold + (sold == 1 ? " animal" : " animals")
                            : (sold - soldLand) + " fish and " + soldLand + (soldLand == 1 ? " animal" : " animals"))
                            + "</b> from your display tanks"
                            : "") + (sold > 0 && bits > 0 ? " and " : "")
                            + (bits > 0 ? "<b>" + bits + (bits == 1 ? " piece" : " pieces") + " of fish care</b> from your shelves" : "");
                    S_Popup("Shop report - Day " + Meta.I.day,
                        "While you were away, customers bought " + what + ".\nIncome: <b>$" + (income + careIncome)
                            + "</b>\n\nTip: clean tanks with lots of decor sell better" + (bits > 0 ? ", and full shelves do too!" : "!"));
                }
                else if (slept) S_Toast("Day " + Meta.I.day + ". Rise and shine!", ToastKind.Info);
                // stolen fish sold overnight still count; then the police's interest cools off a little
                foreach (var hf in hotOvernight)
                {
                    Meta.I.hotSold++;
                    Meta.I.heat = Mathf.Min(100f, Meta.I.heat + 5f + 6f * Meta.I.hotSold);
                }
                if (hotOvernight.Count > 0)
                    S_Toast(hotOvernight.Count + " stolen fish sold overnight. The police noticed.", ToastKind.Warn);
                hotOvernight.Clear();
                CoolHeat();
                CheckRaid();
                // re-generate dirt on shop tanks
                foreach (var t in tanks.Values)
                {
                    if (!t.shop) continue;
                    // dirt grows on top of whatever is left, but a freshly cleaned tank stays nice for a few days:
                    // only a faint film while it's spotless, more once it's slipping, full speed when neglected
                    float glass = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
                    float grow = glass > 0.95f ? 0.035f : glass > 0.85f ? 0.07f : glass > 0.7f ? 0.12f : 0.2f;
                    var dfx = Plants.In(this, t.id);
                    float algae = grow * (1f - 0.35f * Plants.Stack(dfx[(int)PlantFx.LessAlgae]) / 1.6f);
                    for (int i = 0; i < 4; i++)
                    {
                        if (!(i == 1 && t.v.RockWall))
                            t.v.panes[i].Generate(Meta.I.day * 17 + t.id * 5 + i, algae, DirtKind.Algae, 0, true);
                        if (i != 1) t.v.panes[i].Generate(Meta.I.day * 19 + i, grow * 0.9f, DirtKind.Smudge, 1, true);
                    }
                    if (t.v.backDirt != null) t.v.backDirt.Generate(Meta.I.day * 23 + t.id * 5, algae, DirtKind.Algae, -1, true);
                    if (t.level > 0.3f && !t.Land) GrowSome(t, 1 + srng.Next(0, 3));
                    if (t.v.gravel)
                    {
                        float gc = t.v.gravel.Clean01;
                        float ggrow =
                            (gc > 0.95f ? 0.04f
                                : gc > 0.8f ? 0.1f
                                : 0.2f) * (1f - 0.4f * Plants.Stack(dfx[(int)PlantFx.CleanGravel]) / 1.6f);
                        t.v.gravel.Generate(Meta.I.day * 3, ggrow, DirtKind.Debris, -1, true);
                    }
                }
                ResendShopDirt();
            }
            Jobs.GenerateBoard(Meta.I, srng);
            Story.OnNewDay();
            S_Meta();
        }

        /// <summary>Tests: dirt was changed by hand, bring the clients up to date.</summary>
        public void TestResendDirt() => ResendShopDirt();

        void ResendShopDirt()
        {
            // dirt changed on the server outside of strokes: push snapshots to clients
            Flush();
            if (NetGame.I == null) return;
            foreach (var t in tanks.Values)
                for (int i = 0; i < Surfaces; i++)
                {
                    var b = DirtSnapshotOf(PaneId(t.id, i));
                    if (b != null) NetGame.I.BroadcastRaw(b);
                }
        }

        // ------------------------------------------------------------------ shop persistence
        public void SaveShop()
        {
            if (locId != 0) return;
            var w = new W();
            w.I(-ShopFormat); // negative = format version marker (v1 saves start with the tank count)
            w.I(tanks.Count);
            foreach (var t in tanks.Values)
            {
                w.I(t.id);
                WriteSpec(w, t.v.spec);
                w.V(t.v.transform.localPosition).F(t.v.transform.localEulerAngles.y).F(t.level).F(t.murk).B((byte)t.type);
                float clean = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
                w.B((byte)Mathf.Clamp((1 - clean) * 255, 0, 255));
                // v8: the climate
                w.B((byte)Mathf.Clamp(Mathf.RoundToInt(t.temp * 5f), 0, 255)).B((byte)Mathf.Clamp(Mathf.RoundToInt(t.hum * 2f), 0, 255));
                // v2: the exact dirt volumes (4 panes, gravel, v7: the back wall), RLE like the network snapshots
                for (int i = 0; i < Surfaces; i++)
                {
                    var ds = TankSurface(t, i);
                    w.Bo(ds != null);
                    if (ds != null) w.Bytes(ds.Snapshot());
                }
            }
            int np = CargoSaveCount;
            foreach (var p in props.Values) if (p.holder == NoOne && !p.flying) np++;
            w.I(np);
            WriteCargoSave(w);
            foreach (var p in props.Values)
            {
                if (p.holder != NoOne || p.flying) continue;
                w.I(p.def.id).V(root.InverseTransformPoint(p.T.position)).Q(Quaternion.Inverse(root.rotation) * p.T.rotation).Bo(p.broken)
                    .I(p.tank).I(p.slot).I(p.content).I(p.count);
                // v3: glued pieces
                w.B((byte)(p.parts?.Count ?? 0));
                if (p.parts != null) foreach (var pt in p.parts) w.I(pt.item).V(pt.pos).Q(pt.rot);
            }
            // (runaways are back in the carrier in the morning)
            bool Keep(FishRt f) => f.c == FC.Tank || f.c == FC.Bucket || f.c == FC.Floor && f.a.sp.critter != null;
            int nf = 0;
            foreach (var f in fish.Values) if (Keep(f)) nf++;
            w.I(nf);
            foreach (var f in fish.Values)
            {
                if (!Keep(f)) continue;
                int tank = f.c == FC.Tank ? f.cid : -2; // -2 = in the bucket
                w.I(f.a.sp.id).I(tank).V(f.a.pos).F(f.a.sick).Bo(f.a.state == FishState.Dead).Bo(f.hot);
            }
            // v5: snails and mineral crust inside the tanks
            int ng = 0;
            foreach (var g in growths.Values) if (tanks.ContainsKey(g.tank)) ng++;
            w.I(ng);
            foreach (var g in growths.Values) if (tanks.ContainsKey(g.tank)) w.I(g.tank).B(g.kind).V(g.pos).V(g.nrm).F(g.size);
            shopData = w.ToArray();
        }

        public void LoadShop()
        {
            dexQuiet = true;
            try { LoadShopInner(); } finally { dexQuiet = false; }
        }

        void LoadShopInner()
        {
            if (shopData == null) { NewShop(); return; }
            var r = new R(shopData);
            var map = new Dictionary<int, int>();
            var shift = new Dictionary<int, Vector3>(); // tanks moved out of a doorway take their contents along
            int nt = r.I(), ver = 1;
            if (nt < 0) { ver = -nt; nt = r.I(); }
            bool exactDirt = false;
            for (int i = 0; i < nt; i++)
            {
                int oldId = r.I();
                var spec = ReadSpec(r);
                var pos = r.V();
                float yaw = r.F();
                float lvl = r.F(), murk = r.F();
                var type = (Water)r.B();
                byte dirt = r.B();
                float temp = 24f, hum = 45f;
                if (ver >= 8) { temp = r.B() / 5f; hum = r.B() / 2f; }
                var clear = info.ClearOfDoors(pos, Mathf.Max(spec.size.x, spec.size.z) * 0.5f + 0.15f); // old saves: never wall off a door
                if (clear != pos) shift[oldId] = clear - pos;
                var t = S_SpawnTank(spec, clear, yaw, lvl, murk, type, Meta.I.day * 7 + i, dirt, true);
                map[oldId] = t.id;
                t.temp = temp;
                t.hum = hum;
                if (t.Land) S_Climate(t);
                if (ver >= 2)
                    for (int k = 0; k < (ver >= 7 ? 6 : 5); k++)
                    {
                        if (!r.Bo()) continue;
                        var rle = r.Bytes();
                        var ds = TankSurface(t, k);
                        if (ds == null) continue;
                        ds.LoadSnapshot(rle, 0, 0, 0);
                        ds.Recount(true);
                        ds.Apply();
                        exactDirt = true;
                    }
            }
            int np = r.I();
            PropRt bucket = null, carrier = null;
            for (int i = 0; i < np; i++)
            {
                int item = r.I();
                var pos = r.V();
                var rot = r.Q();
                bool broken = r.Bo();
                int tank = r.I(), slot = r.I(), content = r.I(), count = r.I();
                List<Part> parts = null;
                if (ver >= 3)
                {
                    int n = r.B();
                    if (n > 0)
                    {
                        parts = new List<Part>(n);
                        for (int k = 0; k < n; k++) parts.Add(new Part { item = r.I(), pos = r.V(), rot = r.Q() });
                    }
                }
                if (tank >= 0 && shift.TryGetValue(tank, out var sh)) pos += sh;
                if (tank >= 0 && !map.TryGetValue(tank, out tank)) tank = -1;
                // old saves could hold duplicates
                if (item == ItemDB.Bucket && bucket != null || item == ItemDB.Carrier && carrier != null) continue;
                int keepSlot = tank >= 0 ? slot
                    : slot <= -100 && (-100 - slot < info.shelfSlots.Count || -100 - slot >= Shelves.First) ? slot
                    : -1; // shelf spots survive too
                var p = S_SpawnProp(item, root.TransformPoint(pos), root.rotation * rot, broken, tank, keepSlot, 0, 0, content, count);
                if (parts != null) S_Parts(p, parts);
                if (item == ItemDB.Bucket) bucket = p;
                else if (item == ItemDB.Carrier) carrier = p;
            }
            LostWares();
            ShopExtras();
            foreach (var p in props.Values)
                if (p.def.model == PM.Bucket) bucket = p;
                else if (p.def.model == PM.TCarrier) carrier = p;
            int nf = r.I();
            for (int i = 0; i < nf; i++)
            {
                int sp = r.I(), tank = r.I();
                var pos = r.V();
                float sick = r.F();
                bool dead = r.Bo();
                bool hot = ver >= 4 && r.Bo();
                if (tank >= 0 && map.TryGetValue(tank, out var nt2)) S_SpawnFish(sp, FC.Tank, nt2, pos, sick, dead, false, false, hot);
                else if (tank == -2 && FishDB.Get(sp).critter != null)
                {
                    if (carrier != null) S_SpawnFish(sp, FC.Bucket, carrier.id, Vector3.zero, sick, dead, false, false, hot);
                }
                else if (tank == -2 && bucket != null)
                {
                    BucketWaterFor(bucket);
                    S_SpawnFish(sp, FC.Bucket, bucket.id, Vector3.zero, sick, dead, false, false, hot);
                }
            }
            if (ver >= 5)
            {
                int ng = r.I();
                for (int i = 0; i < ng; i++)
                {
                    int tank = r.I();
                    byte kind = r.B();
                    var gp = r.V();
                    var gn = r.V();
                    float size = r.F();
                    if (map.TryGetValue(tank, out var nt3))
                    {
                        E(Op.Growth).B(0).I(nextGrowthId++).I(nt3).B(kind).V(gp).V(gn).F(size);
                        Commit();
                    }
                }
            }
            if (ver < 6)
            {
                // v6: the starter tanks come with air pumps; older shops get one for every filled tank that has none
                var pump = ItemDB.Equip(EquipType.AirPump, 1);
                foreach (var t in new List<TankRt>(tanks.Values))
                    if (t.shop && t.level > 0.1f && EquipIn(t, EquipType.AirPump) == null && pump != null)
                        S_SpawnProp(pump.id, Vector3.zero, Quaternion.identity, false, t.id, (int)EquipType.AirPump);
            }
            if (exactDirt) ResendShopDirt();
            OldWorlds();
        }

        /// <summary>v6 = v5 plus the air pump hand-out for older shops (same layout), v7 = a sixth surface: the back wall,
        /// v8 = temperature and humidity of every tank.</summary>
        const int ShopFormat = 8;

        static DirtSurface TankSurface(TankRt t, int i) => i < 4 ? t.v.panes[i] : i == 4 ? t.v.gravel : t.v.backDirt;

        void NewShop()
        {
            // starter shop: two tanks with a few fish
            var rng = new System.Random(42);
            var s1 = ItemDB.TankSpecFor(ItemDB.TankStd, 11);
            var t1 = S_SpawnTank(s1, new Vector3(-4.5f, 0, -4.4f), 0, 0.95f, 0.1f, Water.Fresh, 5, 60, true);
            var s2 = ItemDB.TankSpecFor(ItemDB.TankNano, 12);
            var t2 = S_SpawnTank(s2, new Vector3(-1.5f, 0, -4.5f), 0, 0.95f, 0.1f, Water.Fresh, 6, 60, true);
            foreach (var t in new[] { t1, t2 })
            {
                // the nano tank's filter is broken (it sits in the tank, sputtering): unmounting it and fixing it at the
                // repair bench is the tutorial
                S_SpawnProp(ItemDB.Equip(EquipType.Filter, 1).id, Vector3.zero, Quaternion.identity, t == t2, t.id, (int)EquipType.Filter);
                S_SpawnProp(ItemDB.Equip(EquipType.Heater, 1).id, Vector3.zero, Quaternion.identity, false, t.id, (int)EquipType.Heater);
                S_SpawnProp(ItemDB.Equip(EquipType.Light, 1).id, Vector3.zero, Quaternion.identity, false, t.id, (int)EquipType.Light);
                S_SpawnProp(ItemDB.Equip(EquipType.AirPump, 1).id, Vector3.zero, Quaternion.identity, false, t.id, (int)EquipType.AirPump);
            }
            S_SpawnProp(ItemDB.ByModel(PM.JavaFern).id, t1.v.LocalToWorld(new Vector3(-0.3f, t1.v.baseY, -0.05f)), Quaternion.identity,
                false, t1.id);
            S_SpawnProp(ItemDB.ByModel(PM.RiverStone).id, t1.v.LocalToWorld(new Vector3(0.25f, t1.v.baseY, 0.02f)), Quaternion.identity,
                false, t1.id);
            for (int i = 0; i < 4; i++)
                S_SpawnFish(FishDB.ByName("Guppy").id, FC.Tank, t1.id, FishSim.RandomIn(t1.v.SwimBoundsLocal, rng), 0, false, false);
            for (int i = 0; i < 2; i++)
                S_SpawnFish(FishDB.ByName("Zebra Danio").id, FC.Tank, t2.id, FishSim.RandomIn(t2.v.SwimBoundsLocal, rng), 0, false, false);
            S_SpawnProp(ItemDB.Package, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, ItemDB.ByModel(PM.Castle).id, 1);
            Meta.I.supplies[0] = 1;
            Meta.I.supplies[1] = 1;
            Meta.I.supplies[2] = 3;
            Meta.I.supplies[3] = 2;
            ShopExtras();
        }

        void ShopExtras()
        {
            bool bucket = false, carrier = false;
            foreach (var p in props.Values)
            {
                bucket |= p.def.model == PM.Bucket;
                carrier |= p.def.model == PM.TCarrier;
            }
            if (!bucket) S_SpawnProp(ItemDB.Bucket, BucketSpot(), Quaternion.identity);
            if (!carrier) S_SpawnProp(ItemDB.Carrier, CarrierSpotByVan(), Quaternion.Euler(0, vanYaw + 90f, 0));
        }

        /// <summary>Where the fish bucket waits: on the ground beside the van, on the side without the hose reels
        /// (or in front of it / on the other side when something stands there).</summary>
        public Vector3 BucketSpot()
        {
            Vector3 vp;
            float vy;
            if (InTown) { vp = vanPos; vy = vanYaw; }
            else { vp = root.TransformPoint(info.van); vy = info.vanYaw + root.eulerAngles.y; }
            var q = Quaternion.Euler(0, vy, 0);
            var from = vp + Vector3.up * 1.2f;
            foreach (var off in new[] { new Vector3(-1.75f, 0, -0.5f), new Vector3(-1.75f, 0, 1.1f), new Vector3(-1.7f, 0, -2.3f),
                new Vector3(0.4f, 0, 3.4f), new Vector3(1.85f, 0, 1.3f) })
            {
                var at = vp + q * off;
                if (Physics.CheckBox(at + Vector3.up * 0.4f, new Vector3(0.24f, 0.3f, 0.24f), Quaternion.Euler(0, vy, 0), Layers.World,
                    QueryTriggerInteraction.Ignore))
                    continue;
                return SafeGround(at, from);
            }
            return SafeGround(vp + q * new Vector3(-1.75f, 0, -0.5f), from);
        }

        // ------------------------------------------------------------------ the loading zone and what rides along
        /// <summary>Things that came along to the job in the van: prop id → what it was. The shop save holds a copy
        /// of each (see <see cref="WriteCargoSave"/>), so on the way home only what got used up is taken out of it.</summary>
        readonly Dictionary<int, Cargo> jobBrought = new Dictionary<int, Cargo>();
        int loadNext;

        /// <summary>The i-th spot in the job's loading zone: rows of five, filled from the house side outwards
        /// (beside the van where a job has no zone).</summary>
        public Vector3 LoadSpot(int i)
        {
            if (info.hasLoadZone)
            {
                int col = i % 5, row = i / 5;
                return root.TransformPoint(
                    info.loadZone + Quaternion.Euler(0, info.loadZoneYaw, 0) * new Vector3((col - 2) * 0.5f, 0.03f, -0.5f + row * 0.5f));
            }
            var vr = Quaternion.Euler(0, info.vanYaw, 0);
            return root.TransformPoint(info.van + vr * new Vector3(-1.6f - (i / 6) * 0.6f, 0.02f, 1.3f - (i % 6) * 0.55f));
        }

        Quaternion LoadRot => Quaternion.Euler(0, (info.hasLoadZone ? info.loadZoneYaw : info.vanYaw) + root.eulerAngles.y, 0);

        void UnloadAlong(List<Cargo> along)
        {
            if (along.Count == 0) return;
            var names = new List<string>();
            foreach (var c in along)
            {
                var p = S_SpawnProp(c.item, LoadSpot(loadNext++), LoadRot, c.broken, -1, -1, c.ds, c.da, c.content, c.count);
                if (p == null) continue;
                jobBrought[p.id] = c;
                names.Add(c.item == ItemDB.CustomTank ? "custom tank" : Workshop.Name(p));
            }
            if (names.Count == 0) return;
            string list = names.Count > 3 ? string.Join(", ", names.GetRange(0, 3)) + " +" + (names.Count - 3) + " more"
                : string.Join(", ", names);
            S_Toast("Unloaded the van " + (info.hasLoadZone ? "into the loading zone" : "beside it") + ": " + list
                + ". It all rides home with you.", ToastKind.Info);
            S_Sound(SfxId.Clack, LoadSpot(0) + Vector3.up * 0.4f);
        }

        /// <summary>Same kind of thing as a cargo record (the cleaning table may have been unfolded and folded since).</summary>
        static bool SameAs(PropRt p, Cargo c)
        {
            var d = ItemDB.Get(c.item);
            if (d != null && d.model == PM.TableCase) return p.def.model == PM.TableCase || p.def.model == PM.CleanTable;
            return p.def.id == c.item && p.content == c.content;
        }

        /// <summary>The <see cref="jobBrought"/> key this prop stands for (int.MinValue: it didn't come along).</summary>
        int BroughtKey(PropRt held)
        {
            if (jobBrought.ContainsKey(held.id)) return held.id;
            if (jobDecorOrig.ContainsKey(held.id) || jobEquipIds.Contains(held.id)) return int.MinValue;
            foreach (var kv in jobBrought)
                if (SameAs(held, kv.Value) && (!props.TryGetValue(kv.Key, out var orig) || orig.tank >= 0)) return kv.Key;
            return int.MinValue;
        }

        /// <summary>What came along and won't come back: put in the client's tank, glued, sold or binned. Everything
        /// still lying about (or in someone's hands) rides home.</summary>
        List<Cargo> BroughtUsedUp()
        {
            var used = new List<Cargo>();
            if (jobBrought.Count == 0) return used;
            var pool = new List<PropRt>();
            foreach (var p in props.Values) if (p.tank < 0 && !jobDecorOrig.ContainsKey(p.id) && !jobEquipIds.Contains(p.id)) pool.Add(p);
            foreach (var kv in jobBrought)
            {
                int idx = props.TryGetValue(kv.Key, out var same) ? pool.IndexOf(same) : -1;
                if (idx < 0) for (int i = 0; i < pool.Count; i++)
                    if (!jobBrought.ContainsKey(pool[i].id) && SameAs(pool[i], kv.Value)) { idx = i; break; }
                if (idx >= 0) pool.RemoveAt(idx); else used.Add(kv.Value);
            }
            jobBrought.Clear();
            return used;
        }

        /// <summary>Takes the shop save's copy of a used-up cargo item off the delivery pad.</summary>
        void RemoveShopCopy(Cargo c)
        {
            var pad = root.TransformPoint(info.deliveryPos);
            PropRt best = null;
            float bd = float.MaxValue;
            foreach (var p in props.Values)
            {
                if (p.tank >= 0 || p.holder != NoOne || p.def.id != c.item || p.content != c.content) continue;
                float d = (p.T.position - pad).sqrMagnitude;
                if (d < bd) { bd = d; best = p; }
            }
            if (best != null) S_RemoveProp(best);
        }
    }
}

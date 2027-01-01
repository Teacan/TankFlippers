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
            Bucket = 63, Mop = 64, Chest = 65, Heist = 66, SetShelf = 68, PackShelf = 69, CareUse = 70, Look = 71, Backdrop = 72,
            Mist = 73, Door = 74, Dial = 75, Price = 76, Vet = 77, Room = 78, CartSeat = 79, CartLeave = 80, CartPose = 81,
            CartPut = 82, CartHonk = 83, DexClaim = 84, Pet = 85, Nest = 86, FishLine = 91, Radio = 90;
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
        readonly Dictionary<ulong, List<(int sp, float sick, bool stolen, FC c, bool hot, byte young)>> carry =
            new Dictionary<ulong, List<(int, float, bool, FC, bool, byte)>>();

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
            int more = Meta.I.Unlocked();
            if (more > 0)
                S_Toast(more == 1 ? "Something new in the shops! It wears a NEW sign until you get one."
                    : more + " new things in the shops! They wear a NEW sign until you get one.", ToastKind.Good);
            statsFlushT = Time.unscaledTime + 2f;
            var mw = new W();
            Meta.I.Write(mw);
            E(Op.Meta).Bytes(mw.ToArray()).Str(jobOut ?? "");
        }

        public void S_LoadLocation(int loc, int seed)
        {
            showing = null;
            if (Locations.IsNight(loc)) Meta.I.hours = DayTime.Tonight(Meta.I.hours);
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
            ResetVet();
            ResetWish();
            ResetShy();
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

        public TankRt S_SpawnTank(TankSpec spec, Vector3 pos, float yaw, float lvl, float murk, Water type, int ds, byte da, bool shop,
            bool show = false)
        {
            int id = nextTankId++;
            var w = E(Op.TankSpawn);
            w.I(id);
            WriteSpec(w, spec);
            w.V(pos).F(yaw).F(lvl).F(murk).B((byte)type).I(ds).B(da).B((byte)((shop ? 1 : 0) | (show ? 2 : 0)));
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
            bool stolen = false, bool hot = false, byte young = 0, bool bred = false)
        {
            int uid = nextFishId++;
            E(Op.FishSpawn).I(uid).I(sp).B((byte)c).I(cid).V(pos).B((byte)(young << 4)).F(sick).Bo(dead).Bo(owned).Bo(stolen)
                .B((byte)((hot ? 1 : 0) | (bred || young > 0 ? 2 : 0)));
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
            if (sp >= Morphs.Step)
            {
                if (lvl >= 3) DexColour(FishDB.Get(sp));
                sp %= Morphs.Step;
            }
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
            Gifts();
            if (Locations.IsNight(locId)) NightTick(dt);
            TownTick(dt);
            BenchTick(dt);
            ShowTick();
            TinyTick(dt);
            PuddleTick(dt);
            foreach (var t in tanks.Values) TickTank(t, dt);
            TickLooseFish(dt);
            VetTick(dt);
            WishTick(dt);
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
                SendFishPositions();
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
                SendChecksums();
            }
            FreeLostHoses();
            ServerNpcs(dt);
            FlushMeta();
        }

        /// <summary>Fish outside a tank: on the floor, in a bucket, in a net.</summary>
        void TickLooseFish(float dt)
        {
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
        }

        void SendFishPositions()
        {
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

        /// <summary>Every player compares these with their own dirt; surfaces that drifted are sent again.</summary>
        void SendChecksums()
        {
            var w = new W();
            w.I(epoch);
            w.U16((ushort)DirtSurface.Registry.Count);
            foreach (var kv in DirtSurface.Registry) w.I(kv.Key).U(kv.Value.Checksum());
            NetGame.I.SendChecksums(w.ToArray());
        }

        /// <summary>Hoses of players who left.</summary>
        void FreeLostHoses()
        {
            for (int i = 0; i < hoseHolder.Length; i++)
                if (hoseHolder[i] != NoOne && NetPlayer.Get(hoseHolder[i]) == null)
                {
                    E(Op.Hose).B((byte)i).U(NoOne);
                    Commit();
                }
        }

        /// <summary>How cloudy the water of a dirty tank at the Sea Life is.</summary>
        const float ParkMurk = 0.38f;

        /// <summary>One tank for one server tick: pouring, clearing water, air, and the fish that live in it.</summary>
        void TickTank(TankRt t, float dt)
        {
            var rng = srng;
            if (t.Pen) Tide(t, dt);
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
            // (behind the rock run the pumps of the Sea Life: whatever comes off the glass is soon out of the water)
            if (t.v.bay != null && !t.shop) t.murk = Mathf.Min(t.murk, ParkMurk * (1f - t.v.panes[0].LayerClean01(0) * 0.6f - t.v.gravel.LayerClean01(0) * 0.4f));
            if (clearRate > 0 && t.level > 0.3f && t.murk > 0 && !Stale(t)) t.murk = Mathf.Max(0, t.murk - dt * clearRate);
            t.plantAir = 1f + 0.8f * Plants.Stack(lfx[(int)PlantFx.MoreAir]);
            t.plantHeal = 1f + 1.5f * Plants.Stack(lfx[(int)PlantFx.Healing]);
            var list = new List<FishAgent>();
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id) list.Add(f.a);
            if (t.Land) { LandTick(t, list, dt); return; }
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
            FishSim.Step(list, b, t.v.Giant ? dt * 1.25f / Mathf.Sqrt(t.v.K) : dt, threat, shallow, rng,
                list.Count > 0 ? FishMap.Of(this, t) : null); // (the giants cruise)
            list.AddRange(lost);
            int strandedN = 0;
            foreach (var a in list) TickFish(t, a, shallow, dt, ref strandedN);
            if (strandedN > 0 && Time.time - t.strandWarnAt > 20f)
            {
                t.strandWarnAt = Time.time;
                S_Toast(strandedN + (strandedN == 1 ? " fish is" : " fish are") + " flopping on dry gravel! Refill fast or net "
                    + (strandedN == 1 ? "it" : "them") + " out!", ToastKind.Bad);
            }
        }

        /// <summary>How a fish in a tank is doing: wrong water, no water, no air. Any of them makes it sick, and then it dies.</summary>
        void TickFish(TankRt t, FishAgent a, bool shallow, float dt, ref int strandedN)
        {
            var rng = srng;
            var f = fish[a.uid];
            if (a.state == FishState.Dead) return;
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
    }
}

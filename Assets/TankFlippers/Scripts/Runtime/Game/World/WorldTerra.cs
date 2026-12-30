using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Terrariums: the climate (temperature and humidity), the dry carrier and the boxes animals travel in, and animals that
    /// got loose on the floor. Everything else about them (glass, floor, jobs, shop) runs through the same code as the aquariums.</summary>
    public partial class World
    {
        public const float RoomTemp = 20f, RoomHum = 35f;
        static readonly List<FishSpecies> wantBuf = new List<FishSpecies>();

        // ------------------------------------------------------------------ climate
        /// <summary>The climate this terrarium should have: that of its animals. With nobody home (a job: they wait in the carrier) that
        /// of the animals that belong here.</summary>
        public bool ClimateWant(TankRt t, out float wt, out float wh, out float t0, out float t1, out float h0, out float h1)
        {
            wantBuf.Clear();
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.sp.critter != null && f.a.state != FishState.Dead)
                wantBuf.Add(f.a.sp);
            if (wantBuf.Count == 0 && jobHome.Count > 0) foreach (var f in fish.Values)
                if (f.a.sp.critter != null && f.a.state != FishState.Dead && jobHome.TryGetValue(f.a.uid, out int hm) && hm == t.id)
                    wantBuf.Add(f.a.sp); // (those who live here)
            if (wantBuf.Count == 0 && locId != 0 && (IsServer || tanks.Count == 1)) foreach (var f in fish.Values)
                if (f.a.sp.critter != null && f.a.owned && f.a.state != FishState.Dead) wantBuf.Add(f.a.sp);
            return CritterDB.Want(wantBuf, out wt, out wh, out t0, out t1, out h0, out h1);
        }

        public bool ClimateOk(TankRt t)
        {
            ClimateWant(t, out _, out _, out float t0, out float t1, out float h0, out float h1);
            return t.temp >= t0 - 0.6f && t.temp <= t1 + 0.6f && t.hum >= h0 - 1.5f && t.hum <= h1 + 1.5f;
        }

        /// <summary>Server: how badly a species feels in this climate (0 = fine, 1 = awful).</summary>
        static float ClimateOff(TankRt t, Critter c)
        {
            float a = Mathf.Max(0, Mathf.Max(c.tMin - 2.5f - t.temp, t.temp - c.tMax - 2.5f)) / 8f,
                b = Mathf.Max(0, Mathf.Max(c.hMin - 9f - t.hum, t.hum - c.hMax - 12f)) / 35f;
            return Mathf.Clamp01(Mathf.Max(a, b));
        }

        void ClimateTick(TankRt t, float dt)
        {
            ClimateWant(t, out _, out float wh, out _, out _, out _, out _);
            int lamp = 0, rain = 0;
            float green = 0, damp = 0;
            bool bowl = false;
            foreach (var p in props.Values)
            {
                if (p.tank != t.id) continue;
                if (p.slot == (int)EquipType.Heater && !p.broken) lamp = Mathf.Max(1, p.def.tier);
                else if (p.slot == (int)EquipType.Filter && !p.broken) rain = Mathf.Max(1, p.def.tier);
                else if (ItemDB.IsBowl(p.def.model)) bowl = true;
                else if (p.def.cat == ItemCat.Plant && p.def.theme == "tropic")
                {
                    green++;
                    if (Plants.Fx(p.def.model) == PlantFx.Damp) damp++;
                }
                // (a bank of moss is a sponge)
                else if (PropArt.IsNatural(p.def.model) && (p.def.cat == ItemCat.Plant || p.def.theme == "tropic"))
                {
                    green += p.def.land ? 2 : 1;
                    damp += p.def.land ? 1f : 0.5f;
                }
            }
            bool wet = FloorArt.Get(t.v.spec.substrate & 63).wet && t.gravelOut < 0.5f;
            float lake = t.Viv ? t.level : 0; // (open water, and what the waterfall throws into the air)
            // (a lamp heats up to what its thermostat says: the round dial on the front glass)
            if (lamp > 0) t.temp = Mathf.MoveTowards(t.temp, t.dial, dt * (lamp == 3 ? 1.1f : lamp == 2 ? 0.65f : 0.4f));
            else t.temp = Mathf.MoveTowards(t.temp, RoomTemp, dt * 0.05f);
            float rest = RoomHum + (bowl ? 4f : 0) + (wet ? 6f : 0) + Mathf.Min(12f, green * 2f) + lake * (t.v.pump > 0 ? 24f : 12f),
                keep = Mathf.Clamp01(green * 0.07f + lake * 0.35f + Mathf.Min(0.45f, damp * 0.18f) + (wet ? 0.25f : 0)
                    + (bowl ? 0.12f : 0));
            if (rain > 0 && t.hum < wh) t.hum = Mathf.MoveTowards(t.hum, wh, dt * (rain == 3 ? 4f : rain == 2 ? 2.2f : 1.2f));
            else t.hum = Mathf.MoveTowards(t.hum, rest, dt * (t.hum > rest ? 0.16f * (1f - keep * 0.7f) : 0.4f));
            if (Mathf.Abs(t.temp - t.sentTemp) > 0.25f || Mathf.Abs(t.hum - t.sentHum) > 0.8f) S_Climate(t);
        }

        static void WriteClimate(W w, TankRt t) => w.I(t.id).B((byte)Mathf.Clamp(Mathf.RoundToInt(t.temp * 5f), 0, 255))
            .B((byte)Mathf.Clamp(Mathf.RoundToInt(t.hum * 2f), 0, 255)).B((byte)Mathf.RoundToInt(t.dial * 5f));

        void S_Climate(TankRt t)
        {
            t.sentTemp = t.temp;
            t.sentHum = t.hum;
            WriteClimate(E(Op.Climate), t);
            Commit();
        }

        void ApplyClimate(R r)
        {
            int id = r.I();
            float a = r.B() / 5f, b = r.B() / 2f, d = r.B() / 5f;
            if (IsServer || !tanks.TryGetValue(id, out var t)) return;
            t.temp = a;
            t.hum = b;
            t.dial = d;
        }

        public const float DialMin = 14f, DialMax = 40f;

        /// <summary>Cmd.Dial: somebody turned the thermostat of a terrarium.</summary>
        void OnDial(ulong from, R r, NetPlayer np)
        {
            int id = r.I();
            float to = r.B() / 5f;
            if (!tanks.TryGetValue(id, out var t) || !t.Land || !NearTank(np, t)) return;
            t.dial = Mathf.Clamp(to, DialMin, DialMax);
            S_Climate(t);
        }

        // ------------------------------------------------------------------ the front doors
        /// <summary>Cmd.Door: open or shut the two glass doors.</summary>
        void OnDoor(ulong from, R r, NetPlayer np)
        {
            int id = r.I();
            bool open = r.Bo();
            if (!tanks.TryGetValue(id, out var t) || !t.Land || t.v == null || !t.v.HasDoors || !NearTank(np, t)) return;
            S_Door(t, open);
        }

        void S_Door(TankRt t, bool open)
        {
            if (t.doors == open) return;
            E(Op.Door).I(t.id).Bo(open);
            Commit();
        }

        void ApplyDoor(R r)
        {
            int id = r.I();
            bool open = r.Bo();
            if (!tanks.TryGetValue(id, out var t)) return;
            t.doors = open;
            t.doorT = t.alone = 0;
        }

        /// <summary>Server: doors that stay open. With nobody near they fall shut; somebody who stands there and chats loses a
        /// gecko.</summary>
        void DoorTick(TankRt t, List<FishAgent> list, float dt)
        {
            if (!t.doors) return;
            t.doorT += dt;
            bool near = false;
            foreach (var np in NetPlayer.All) if (np != null && t.v.DistTo(np.transform.position + Vector3.up) < 3.5f) near = true;
            t.alone = near ? 0 : t.alone + dt;
            if (t.alone > 4f) { S_Door(t, false); return; }
            if (t.doorT < 15f || srng.NextDouble() > dt * 0.07f) return;
            var who = list.FindAll(a => a.sp.critter != null && a.state == FishState.Swim && a.pos.z > 0
                && a.sp.critter.kind != CritKind.Snail);
            if (who.Count == 0) return;
            var a0 = who[srng.Next(who.Count)];
            t.doorT = 0;
            var from = t.v.LocalToWorld(new Vector3(a0.pos.x * 0.7f, t.v.baseY + 0.1f, t.v.spec.size.z * 0.5f + 0.05f));
            var to = t.v.LocalToWorld(new Vector3(a0.pos.x * 0.7f, t.v.baseY + 0.1f, t.v.spec.size.z * 0.5f + 0.35f));
            S_MoveFish(fish[a0.uid], FC.Floor, 0, ToLocalRoot(SafeGround(to, from) + Vector3.up * 0.03f));
            list.Remove(a0);
            S_Sound(SfxId.Pop, to);
            S_Toast("The " + a0.sp.name + " saw the open doors and left. Grab it!", ToastKind.Warn);
        }

        /// <summary>Server: what the climate does to one animal. True while it feels bad (it doesn't get better then).</summary>
        bool ClimateHurts(TankRt t, FishAgent a, float dt, ref FishAgent worst, ref float worstBy)
        {
            if (a.sp.critter == null) return false;
            if (t.type != Water.Land) return false;
            float off = ClimateOff(t, a.sp.critter);
            if (off <= 0) return false;
            // (it sulks, goes pale and won't sell, but it doesn't die of a cold)
            if (a.sick < 0.9f) a.sick = Mathf.Min(0.9f, a.sick + dt / 190f * (0.35f + off) * Meta.I.HardyMul);
            if (off > worstBy) { worstBy = off; worst = a; }
            return true;
        }

        void ClimateWarn(TankRt t, FishAgent a)
        {
            if (a == null || Time.time - t.climWarnAt < 45f || a.sick < 0.12f) return;
            t.climWarnAt = Time.time;
            var c = a.sp.critter;
            string what =
                t.temp < c.tMin - 2.5f
                    ? "is shivering: " + Mathf.RoundToInt(t.temp) + " °C, it wants " + c.Temp + ". A heat lamp on the lid fixes that!"
                    : t.temp > c.tMax + 2.5f ? "is melting: " + Mathf.RoundToInt(t.temp) + " °C, it wants " + c.Temp + "."
                    : t.hum < c.hMin
                        ? "is drying out: " + Mathf.RoundToInt(t.hum) + "% humidity, it wants " + c.Hum
                            + ". Spray it, or install a misting system!"
                    : "is getting mouldy: " + Mathf.RoundToInt(t.hum) + "% humidity, it wants " + c.Hum + ". Let it dry.";
            S_Toast("The " + a.sp.name + " " + what, ToastKind.Warn);
        }

        /// <summary>Cmd.Mist: a few squirts with the spray bottle (or the pressure washer, for people in a hurry).</summary>
        void MistCmd(NetPlayer np, int tid, Vector3 at, float k = 2.4f)
        {
            if (np == null || !tanks.TryGetValue(tid, out var t) || !t.Land
                || !NearTank(np, t) && t.v.DistTo(np.transform.position + Vector3.up) > 4f)
                return;
            t.hum = Mathf.Min(100f, t.hum + k);
            S_Climate(t);
            t.v.HoldLid(0.8f);
            S_Stat(Stat.Mists);
            foreach (var f in fish.Values)
                if (f.c == FC.Tank && f.cid == tid && (t.v.LocalToWorld(f.a.pos) - at).sqrMagnitude < 0.02f && f.a.sp.critter != null
                    && f.a.sp.critter.kind == CritKind.Chameleon)
                    f.a.stress = 0; // (chameleons drink the drops)
        }

        /// <summary>Server, every frame: a terrarium's climate and its animals.</summary>
        void LandTick(TankRt t, List<FishAgent> list, float dt)
        {
            ClimateTick(t, dt);
            DoorTick(t, list, dt);
            // the glove is after the animals, the net after what swims in the pool
            Vector3? threat = null, netAt = null;
            var b = t.v.SwimBoundsLocal;
            b.Expand(new Vector3(0, 0.1f, 0));
            foreach (var np in NetPlayer.All)
            {
                if (np.tool != (int)ToolId.Glove && np.tool != (int)ToolId.Net) continue;
                var lp = t.v.WorldToLocal(np.AimPoint);
                if (!b.Contains(lp)) continue;
                if (np.tool == (int)ToolId.Glove) threat = lp;
                else netAt = lp;
            }
            bool food = t.feedT > 0;
            if (food) t.feedT -= dt;
            bool served = food && Feeding.MealTime - t.feedT > 0.7f;
            foreach (var a in list) a.eager = served && a.state == FishState.Swim;
            CompanyTick(t);
            var pool = list.FindAll(a => a.sp.critter == null);
            if (pool.Count > 0) list = list.FindAll(a => a.sp.critter != null);
            if (t.Viv) PoolTick(t, pool, dt, netAt, served);
            CritterSim.Step(this, t, list, dt, threat, srng);
            FishAgent worst = null;
            float worstBy = 0;
            foreach (var a in list)
            {
                if (a.state == FishState.Dead) continue;
                a.dryTime = 0;
                bool bad = ClimateHurts(t, a, dt, ref worst, ref worstBy) | Sulks(t, a, dt);
                if (!bad && a.sick > 0) a.sick = Mathf.Max(0, a.sick - dt / 110f * t.plantHeal);
                if (Mathf.Abs(a.sick - a.sentSick) > 0.08f)
                {
                    a.sentSick = a.sick;
                    var f = fish[a.uid];
                    S_MoveFish(f, f.c, f.cid, a.pos);
                }
            }
            if (!t.show) ClimateWarn(t, worst);
        }

        /// <summary>How far a job's terrarium is from the climate its animals want (1 = just right). Once right it stays ticked
        /// off.</summary>
        float ClimateProgress(TankRt t)
        {
            if (!t.Land || jobClimate.Contains(t.id)) return 1f;
            if (ClimateOk(t)) { jobClimate.Add(t.id); return 1f; }
            ClimateWant(t, out float wt, out float wh, out _, out _, out _, out _);
            return Mathf.Clamp(1f - 0.5f * Mathf.Clamp01(Mathf.Abs(t.temp - wt) / 10f) - 0.5f * Mathf.Clamp01(Mathf.Abs(t.hum - wh) / 40f),
                0f, 0.94f);
        }

        readonly HashSet<int> jobClimate = new HashSet<int>();
        /// <summary>Server, at a job: which terrarium an animal (uid) came from.</summary>
        readonly Dictionary<int, int> jobHome = new Dictionary<int, int>();

        static string LandGear(EquipType e) => e == EquipType.Heater ? "heat lamp"
            : e == EquipType.Light ? "UV light"
            : e == EquipType.AirPump ? "pool pump"
            : "rain system";

        /// <summary>Droppings and shed skins lying about in a terrarium.</summary>
        public int Mess(int tank)
        {
            int n = 0;
            foreach (var p in props.Values) if (p.tank == tank && ItemDB.IsJunk(p.def.id)) n++;
            return n;
        }

        /// <summary>What the animals leave behind overnight: the daily spot clean.</summary>
        void NightMess(TankRt t, int n)
        {
            int have = Mess(t.id);
            if (n == 0) return;
            int add = Mathf.Min(5 - have, 1 + srng.Next(0, 1 + Mathf.Min(3, n)));
            for (int i = 0; i < add; i++) SpawnMess(t, srng);
        }

        internal PropRt SpawnMess(TankRt t, System.Random rng)
        {
            bool shed = false;
            foreach (var f in fish.Values)
                if (f.c == FC.Tank && f.cid == t.id && f.a.sp.critter != null
                    && (f.a.sp.critter.kind == CritKind.Snake || f.a.sp.critter.kind == CritKind.Lizard))
                    shed = true;
            var s = t.v.spec.size;
            int id = shed && rng.NextDouble() < 0.25 ? ItemDB.ShedSkin : ItemDB.Droppings;
            var lp = Vector3.zero;
            // (in a vivarium: on the bank; manners are manners)
            for (int k = 0; k < (t.Viv ? 24 : 1); k++)
            {
                lp = new Vector3(((float)rng.NextDouble() - 0.5f) * s.x * 0.8f, 0, ((float)rng.NextDouble() - 0.4f) * s.z * 0.66f);
                lp = InFront(t.v, ItemDB.Get(id), lp);
                if (!t.Viv || VivShape.Shore(t.v.spec.viv, s, t.v.spec.seed, lp.x, lp.z) > 0.035f) break;
            }
            lp.y = t.v.BedY(lp.x, lp.z) - 0.001f;
            return S_SpawnProp(id, t.v.LocalToWorld(lp), t.v.transform.rotation * Quaternion.Euler(0, rng.Next(360), 0), false, t.id, -1);
        }

        /// <summary>The carrier waits next to the bucket.</summary>
        public Vector3 CarrierSpotByVan()
        {
            float vy = InTown ? vanYaw : info.vanYaw + root.eulerAngles.y;
            var q = Quaternion.Euler(0, vy, 0);
            var b = BucketSpot();
            foreach (var off in new[] { new Vector3(0, 0, 0.62f), new Vector3(0, 0, -0.62f), new Vector3(-0.55f, 0, 0),
                new Vector3(-0.5f, 0, 0.7f), new Vector3(0.6f, 0, 0) })
            {
                var at = b + q * off;
                if (Physics.CheckBox(at + Vector3.up * 0.35f, new Vector3(0.2f, 0.2f, 0.2f), q, Layers.World,
                    QueryTriggerInteraction.Ignore))
                    continue;
                return SafeGround(at, b + Vector3.up * 1.1f);
            }
            return b + q * new Vector3(0, 0, 0.62f);
        }

        // ------------------------------------------------------------------ boxes
        /// <summary>The box animals of this kind wait in: the bucket for fish, the carrier for everything on legs.</summary>
        public PropRt BoxFor(FishSpecies s)
        {
            var m = s.critter != null ? PM.TCarrier : PM.Bucket;
            PropRt b = null;
            foreach (var p in props.Values) if (p.def.model == m) b = p;
            return b;
        }

        /// <summary>Puts an animal into its box (water for the fish), or into tank 0 / away if there is none.</summary>
        void ToBox(FishRt f, bool elseRemove = false)
        {
            var b = BoxFor(f.a.sp);
            if (b != null)
            {
                if (f.a.sp.critter == null) BucketWaterFor(b);
                S_MoveFish(f, FC.Bucket, b.id, Vector3.zero);
                return;
            }
            if (elseRemove) { S_RemoveFish(f); return; }
            foreach (var t in tanks.Values) if (t.Land == (f.a.sp.critter != null))
            {
                S_MoveFish(f, FC.Tank, t.id, t.v.SwimBoundsLocal.center);
                return;
            }
            S_MoveFish(f, FC.Tank, 0, tanks.ContainsKey(0) ? tanks[0].v.SwimBoundsLocal.center : Vector3.zero);
        }

        /// <summary>No room for that in a vivarium's pool.</summary>
        static bool TooBig(FishSpecies s) => s.critter == null && s.length > 0.17f;

        /// <summary>Can this animal live in there at all? (Null = yes, else what to tell the player.)</summary>
        static string Refuses(FishSpecies s, TankRt t)
        {
            if (s.critter != null)
                return t.Land || t.level < 0.06f ? null : "The " + s.name + " can't swim! It needs a terrarium, not an aquarium.";
            if (t.Viv && TooBig(s)) return "The pool is far too small for a " + s.name + ".";
            if (t.Viv) return t.level < 0.35f ? "The pool is nearly dry! Fill it from the water trailer (or with a bucket) first." : null;
            return t.Land ? "That's a terrarium: no water, no " + s.name + "."
                : t.level < 0.35f ? "Not enough water in this tank! Fill it from the water trailer first."
                : null;
        }

        /// <summary>Where an animal lands that is let into a tank at `near` (tank space).</summary>
        static Vector3 DropSpot(TankRt t, FishSpecies s, Vector3 near)
        {
            var b = t.v.SwimBoundsLocal;
            if (t.Viv && s.critter == null)
            {
                var d = t.v.PoolDeep;
                d.y = Mathf.Lerp(t.v.BedY(d.x, d.z), t.v.PoolTopAt(t.level), 0.6f);
                return d;
            }
            if (s.critter == null)
            {
                var c = b.center;
                c.y = Mathf.Min(c.y, t.v.WaterTopLocal - 0.08f);
                return c;
            }
            float x = Mathf.Clamp(near.x, b.min.x + 0.03f, b.max.x - 0.03f), z = Mathf.Clamp(near.z, b.min.z + 0.03f, b.max.z - 0.03f);
            return new Vector3(x + Random.Range(-0.04f, 0.04f), t.v.BedY(x, z) + 0.05f, z + Random.Range(-0.04f, 0.04f));
        }

        void S_SplashIn(TankRt t)
        {
            t.v.HoldLid(1.2f);
            if (t.Land) S_Fx(1, t.v.LocalToWorld(new Vector3(0, (t.Viv ? t.v.PoolTopLocal : t.v.baseY) + 0.05f, 0)), Vector3.up);
            else S_Fx(0, t.v.transform.position + Vector3.up * (t.v.WaterTopWorld - t.v.transform.position.y), Vector3.up);
        }

        /// <summary>Cmd.Bucket with the carrier in hand: 1 = let them out into the terrarium, 3 = let them out on the floor.</summary>
        void CarrierCmd(ulong from, NetPlayer np, PropRt b, byte sub, int target)
        {
            if (b.holder != from) return;
            var inB = FishIn(FC.Bucket, b.id);
            if (inB.Count == 0) { S_Toast("The carrier is empty.", ToastKind.Info, from); return; }
            if (sub == 1)
            {
                if (!tanks.TryGetValue(target, out var t) || !NearTank(np, t)) return;
                string why = Refuses(inB[0].a.sp, t);
                if (why != null) { S_Toast(why, ToastKind.Warn, from); return; }
                // at a job with several terrariums everybody gets out at home (guests that live nowhere here get out anywhere)
                if (jobHome.Count > 0 && inB.Exists(f => jobHome.TryGetValue(f.a.uid, out int h) && h != t.id))
                {
                    var here = inB.FindAll(f => !jobHome.TryGetValue(f.a.uid, out int h) || h == t.id);
                    if (here.Count == 0)
                    {
                        S_Toast("They all shake their heads: nobody in this carrier lives here. Try another terrarium.", ToastKind.Info,
                            from);
                        return;
                    }
                    S_Toast((here.Count == 1 ? "One moves back in here" : here.Count + " move back in here") + ", "
                        + (inB.Count - here.Count) + " still in the carrier: they live next door.", ToastKind.Info, from);
                    inB = here;
                }
                var near = t.v.WorldToLocal(np.AimPoint);
                foreach (var f in inB) CritterToTank(f, t, near);
                S_SplashIn(t);
                S_Sound(SfxId.Clack, t.v.transform.position);
                ClimateHint(t, inB[0].a.sp, from);
                CompanyHint(t, inB[0].a.sp, from);
            }
            else if (sub == 3) { Escape(inB, b.T.position + np.transform.forward * 0.4f); }
        }

        void CritterToTank(FishRt f, TankRt t, Vector3 near)
        {
            f.a.dryTime = 0;
            if (locId == 0) { f.stolen = false; f.a.owned = false; }
            var p = DropSpot(t, f.a.sp, near);
            f.a.pos = p;
            S_MoveFish(f, FC.Tank, t.id, p);
        }

        void ClimateHint(TankRt t, FishSpecies s, ulong from)
        {
            if (s.critter == null || !t.Land || ClimateOff(t, s.critter) <= 0) return;
            S_Toast(s.name + ": likes " + s.critter.Climate + ". In here: " + Mathf.RoundToInt(t.temp) + " °C, " + Mathf.RoundToInt(t.hum)
                + "%.", ToastKind.Info, from);
        }

        /// <summary>The door popped open: everyone out, onto the floor.</summary>
        void Escape(List<FishRt> list, Vector3 at)
        {
            foreach (var f in list)
                S_MoveFish(f, FC.Floor, 0, ToLocalRoot(at + new Vector3(Random.Range(-0.25f, 0.25f), 0.05f, Random.Range(-0.25f, 0.25f))));
            S_Sound(SfxId.Clack, at);
            S_Fx(1, at + Vector3.up * 0.1f, Vector3.up);
            int n = list.Count;
            if (n > 0)
                S_Toast(n == 1 ? "The " + list[0].a.sp.name + " is out and exploring the room. Grab it before it finds the sofa!"
                    : n + " animals are out and exploring the room. Grab them before they find the sofa!", ToastKind.Warn);
        }

        /// <summary>A thrown carrier or box of animals hit something.</summary>
        void SpillCritters(PropRt p, Vector3 at)
        {
            TankRt tank = null;
            foreach (var t in tanks.Values) if (t.v != null && t.Land && t.v.InsideTank(at, 0.03f)) tank = t;
            var list = new List<FishRt>();
            if (p.def.model == PM.TCarrier) list = FishIn(FC.Bucket, p.id);
            else
            {
                int n = Mathf.Max(1, p.count), sp = p.content;
                byte young = YoungIn(p);
                S_RemoveProp(p);
                for (int i = 0; i < n; i++)
                {
                    var f = S_SpawnFish(sp, FC.Floor, 0, ToLocalRoot(at), 0, false, false, false, false, young);
                    MarkSetupFish(f);
                    list.Add(f);
                }
            }
            if (list.Count == 0) return;
            if (tank != null)
            {
                var near = tank.v.WorldToLocal(at);
                foreach (var f in list) CritterToTank(f, tank, near);
                S_SplashIn(tank);
                S_Toast("Special delivery! Straight into the terrarium.", ToastKind.Good);
            }
            else Escape(list, at);
        }

        // ------------------------------------------------------------------ drawing them outside their enclosure (every peer)
        /// <summary>Sitting in the carrier: side by side, looking out through the bars, shrunk a little if they are too long for
        /// it.</summary>
        void InCarrier(FishRt f, PropRt b)
        {
            int i = 0, n = 0;
            foreach (var o in fish.Values) if (o.c == FC.Bucket && o.cid == f.cid)
            {
                if (o == f) i = n;
                n++;
            }
            CarrierSpot(f.a.sp, i, n, out var p, out float yaw, out float s);
            var tr = f.v.transform;
            tr.position = b.T.TransformPoint(p);
            tr.rotation = b.T.rotation * Quaternion.Euler(0, yaw, 0);
            tr.localScale = Vector3.one * s;
            f.v.flopping = false;
            f.v.swimSpeed01 = 0;
        }

        public static void CarrierSpot(FishSpecies s, int i, int n, out Vector3 p, out float yaw, out float scale)
        {
            bool snake = s.critter != null && s.critter.kind == CritKind.Snake;
            float room = n <= 1 ? 0.25f : n <= 2 ? 0.17f : 0.12f;
            scale = Mathf.Min(1f, snake ? room * 2.1f / s.length : room / s.length);
            // (and the lid has to shut)
            if (!snake && s.critter != null) scale = Mathf.Min(scale, 0.118f / Mathf.Max(0.01f, s.length * s.critter.Tall * 1.08f));
            int row = i / 3, col = i % 3, inRow = Mathf.Min(3, n - row * 3);
            p = new Vector3((col - (inRow - 1) * 0.5f) * 0.1f, 0.029f + row * 0.002f, (n > 3 ? (row % 2 == 0 ? 0.035f : -0.045f) : 0f));
            yaw = snake ? i * 70f : (n <= 1 ? 74f : 12f + (i * 53 % 50) - 25f);
        }

        /// <summary>Loose on the floor: short dashes from place to place round the spot where it got out, the same on every screen (they
        /// follow from the server's clock).</summary>
        void Scurry(FishRt f, float dt)
        {
            var a = f.a;
            if (a.state == FishState.Dead || root == null) return;
            var c = a.sp.critter;
            float T = NetBoot.NM != null && NetBoot.NM.IsListening ? (float)(NetBoot.NM.ServerTime.Time % 7200.0) : Time.time;
            bool slow = c.kind == CritKind.Tortoise || c.kind == CritKind.Snail || c.kind == CritKind.Chameleon;
            float hz = slow ? 0.11f : c.kind == CritKind.Snake ? 0.2f : 0.36f, R = slow ? 0.28f : 0.62f, u = T * hz + a.uid * 0.37f;
            int k = Mathf.FloorToInt(u);
            float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - k) / 0.62f));
            Vector3 Spot(int i)
            {
                float x = Tex.Hash(i, a.uid * 7 + 1, 3) * 2f - 1f, z = Tex.Hash(i, a.uid * 7 + 2, 5) * 2f - 1f;
                return new Vector3(x, 0, z) * R;
            }
            var o = root.TransformPoint(a.pos) + Vector3.up * 0.12f;
            Vector3 p0 = Safe(o, Spot(k)), p1 = Safe(o, Spot(k + 1)), p = Vector3.Lerp(p0, p1, w);
            if (Physics.Raycast(p + Vector3.up * 0.25f, Vector3.down, out var hit, 2.5f, Layers.Solid, QueryTriggerInteraction.Ignore))
                p.y = hit.point.y + 0.002f;
            else p.y = o.y - 0.12f;
            var tr = f.v.transform;
            var d = p1 - p0;
            d.y = 0;
            tr.position = (tr.position - p).sqrMagnitude > 1f ? p : Vector3.Lerp(tr.position, p, 1f - Mathf.Exp(-14f * dt));
            if (d.sqrMagnitude > 1e-4f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-9f * dt));
            f.v.flopping = false;
            f.v.puff = 0;
            f.v.swimSpeed01 = w > 0 && w < 1 ? 1f : 0f;
        }

        static Vector3 Safe(Vector3 o, Vector3 d) =>
            Physics.Raycast(o, d.normalized, out var h, d.magnitude + 0.1f, Layers.Solid, QueryTriggerInteraction.Ignore)
                ? o + d.normalized * Mathf.Max(0, h.distance - 0.1f)
                : o + d;
    }

    /// <summary>A box of bought animals: they sit in it and look out.</summary>
    public class BoxView : MonoBehaviour
    {
        PropView pv;
        int propId = -1, shown = -99, shownN;
        readonly List<FishView> minis = new List<FishView>();

        public static void Attach(PropView pv)
        {
            if (pv.GetComponent<BoxView>() == null) pv.gameObject.AddComponent<BoxView>().pv = pv;
        }

        void LateUpdate()
        {
            if (propId < 0)
            {
                var tag = GetComponent<PropTag>();
                if (tag != null) propId = tag.id;
            }
            if (World.I == null || propId < 0 || !World.I.props.TryGetValue(propId, out var p)) return;
            int n = Mathf.Clamp(p.count, 1, 6);
            if (p.content == shown && n == shownN) return;
            shown = p.content;
            shownN = n;
            foreach (var m in minis) if (m != null) Destroy(m.gameObject);
            minis.Clear();
            var s = FishDB.Get(p.content);
            if (s == null || s.critter == null) return;
            for (int i = 0; i < n; i++)
            {
                World.CarrierSpot(s, i, n, out var at, out float yaw, out float k);
                var v = FishView.Create(s, pv.rend.transform);
                v.held = true;
                v.transform.localPosition = at;
                v.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                v.transform.localScale = Vector3.one * (k * Mathf.Lerp(1f, Breeding.Size(World.YoungIn(p)), 0.6f));
                minis.Add(v);
                foreach (var r in v.GetComponentsInChildren<Renderer>()) r.gameObject.layer = pv.rend.gameObject.layer;
            }
        }
    }
}

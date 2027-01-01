using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The shop as bytes: snapshots for guests who join late, and the save file.</summary>
    public partial class World
    {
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
                    .B((byte)((t.shop ? 1 : 0) | (t.show ? 2 : 0)));
            }
            foreach (var p in props.Values)
            {
                w.B(Op.PropSpawn).I(p.id).I(p.def.id).V(p.T.position).Q(p.T.rotation).Bo(p.broken).I(p.tank).I(p.slot).U(p.holder)
                    .I(p.dirtSeed).B(0).I(p.content).I(p.count);
            }
            foreach (var f in fish.Values)
            {
                w.B(Op.FishSpawn).I(f.a.uid).I(f.a.sp.id).B((byte)f.c).I(f.cid).V(f.c == FC.Tank ? f.a.pos : f.v.transform.localPosition)
                    .B((byte)(f.a.flags & 15 | f.young << 4)).F(f.a.sick).Bo(f.a.state == FishState.Dead).Bo(f.a.owned).Bo(f.stolen)
                    .B((byte)((f.hot ? 1 : 0) | (f.bred ? 2 : 0)));
            }
            foreach (var f in fish.Values) if (f.ill != Ailment.None) WriteVet(w.B(Op.Vet), f);
            WriteBreedSnapshot(w);
            if (lightsOff) w.B(Op.Lights).Bo(true);
            foreach (var p in props.Values) if (p.parts != null) WriteParts(w.B(Op.PropParts), p.id, p.parts);
            foreach (var t in tanks.Values)
                if (t.gravelOut > 0) w.B(Op.Gravel).I(t.id).B((byte)t.v.spec.substrate).B((byte)Mathf.RoundToInt(t.gravelOut * 255));
            foreach (var t in tanks.Values)
                if (t.oxygen < 1f || t.airOut)
                    w.B(Op.Air).I(t.id).B((byte)Mathf.RoundToInt(t.oxygen * 255)).Bo(t.airOut)
                        .U16((ushort)(t.airSecondsLeft < 0 ? 65535 : Mathf.Clamp(Mathf.RoundToInt(t.airSecondsLeft), 0, 65534)));
            foreach (var t in tanks.Values) if (t.Land) WriteClimate(w.B(Op.Climate), t);
            foreach (var t in tanks.Values) if (t.doors) w.B(Op.Door).I(t.id).Bo(true);
            foreach (var t in tanks.Values) if (t.mark > 0) w.B(Op.Price).B(1).I(t.id).B(t.mark);
            foreach (var p in props.Values) if (p.mark > 0) w.B(Op.Price).B(0).I(p.id).B(p.mark);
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
            WriteShySnapshot(w);
            WriteNightSnapshot(w);
            WriteTownSnapshot(w);
            WriteCartSnapshot(w);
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
                w.B((byte)Mathf.RoundToInt(t.dial * 5f)).B(t.mark); // v9: its thermostat, and the price of its fish
                WriteClutch(w, t); // v10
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
                w.B(p.mark); // v9: what you put on top of its price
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
                w.I(f.a.sp.id).I(tank).V(f.a.pos).F(f.a.sick).Bo(f.a.state == FishState.Dead)
                    .B((byte)((f.hot ? 1 : 0) | (f.bred ? 2 : 0))).B(f.young); // (its age: v10)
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
                float dial = ver >= 9 ? r.B() / 5f : temp;
                byte dear = ver >= 9 ? r.B() : (byte)0;
                var eggs = ver >= 10 ? ReadClutch(r, out bool fed) : NoClutch(out fed);
                var clear = info.ClearOfDoors(pos, Mathf.Max(spec.size.x, spec.size.z) * 0.5f + 0.15f); // old saves: never wall off a door
                // (a pen stands where its rock is)
                int pen = SeaPen.Of(spec);
                if (pen >= 0)
                {
                    if (pen >= info.pens.Count) { clear = pos; }
                    else { clear = info.pens[pen].pos; yaw = info.pens[pen].yaw; }
                    Meta.I.pens |= 1 << pen;
                    lvl = 1f;
                }
                if (clear != pos) shift[oldId] = pen >= 0 ? Vector3.zero : clear - pos;
                var t = S_SpawnTank(spec, clear, yaw, lvl, murk, type, Meta.I.day * 7 + i, dirt, true);
                map[oldId] = t.id;
                t.temp = temp;
                t.hum = hum;
                t.dial = Mathf.Clamp(dial, DialMin, DialMax);
                t.mark = dear;
                if (dear > 0) { E(Op.Price).B(1).I(t.id).B(dear); Commit(); }
                S_Fed(t, fed);
                if (eggs != null) S_Clutch(t, eggs.at, eggs.kids);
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
                byte markUp = ver >= 9 ? r.B() : (byte)0;
                if (tank >= 0 && shift.TryGetValue(tank, out var sh)) pos += sh;
                if (tank >= 0 && !map.TryGetValue(tank, out tank)) tank = -1;
                // old saves could hold duplicates
                if (item == ItemDB.Bucket && bucket != null || item == ItemDB.Carrier && carrier != null) continue;
                // (an early save has a stone in gear slot 1,065,353,216: it stands on the floor of its tank instead)
                int keepSlot = tank >= 0 ? slot < tanks[tank].v.slots.Length ? slot : -1
                    : slot <= -100 && (-100 - slot < info.shelfSlots.Count || -100 - slot >= Shelves.First) ? slot
                    : -1; // shelf spots survive too
                var p = S_SpawnProp(item, root.TransformPoint(pos), root.rotation * rot, broken, tank, keepSlot, 0, 0, content, count);
                if (parts != null) S_Parts(p, parts);
                p.mark = markUp;
                if (item == ItemDB.Bucket) bucket = p;
                else if (item == ItemDB.Carrier) carrier = p;
            }
            LostWares();
            ShopExtras();
            LostPens();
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
                int more = ver >= 4 ? r.B() : 0; // (1 = stolen goods, 2 = born here)
                bool hot = (more & 1) != 0, bred = (more & 2) != 0;
                byte age = ver >= 10 ? r.B() : (byte)0;
                if (tank >= 0 && map.TryGetValue(tank, out var nt2)) S_SpawnFish(sp, FC.Tank, nt2, pos, sick, dead, false, false, hot, age, bred);
                else if (tank == -2 && FishDB.Get(sp).critter != null)
                {
                    if (carrier != null) S_SpawnFish(sp, FC.Bucket, carrier.id, Vector3.zero, sick, dead, false, false, hot);
                }
                else if (tank == -2 && bucket != null)
                {
                    BucketWaterFor(bucket);
                    S_SpawnFish(sp, FC.Bucket, bucket.id, Vector3.zero, sick, dead, false, false, hot, age, bred);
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
        /// v8 = temperature and humidity of every tank, v9 = thermostats and prices, v10 = eggs and young fish.</summary>
        const int ShopFormat = 10;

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
            FirstDecor();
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
    }
}

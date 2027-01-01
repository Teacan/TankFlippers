using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A job from accepting it to the payout: who lives there, what is dirty, how far it is done; and the night after.</summary>
    public partial class World
    {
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
            var sw = System.Diagnostics.Stopwatch.StartNew();
            SaveShop();
            long saved = sw.ElapsedMilliseconds;
            CarryFish();
            S_LoadLocation(j.loc, j.seed);
            long there = sw.ElapsedMilliseconds;
            double masks = LoadProf.maskMs, fishes = LoadProf.fishMs;
            ZooToday(j);
            PopulateJob(j);
            ShowTanks(j);
            if (j.Ill != Ailment.None) PopulateVet(j);
            StartTwist(j);
            if (sw.ElapsedMilliseconds > 250)
                Debug.Log("[TF] slow trip to " + j.loc + ": saving " + saved + " ms, the place " + (there - saved) + " ms, what's in it "
                    + (sw.ElapsedMilliseconds - there) + " ms (new dirt masks " + (LoadProf.maskMs - masks).ToString("F0")
                    + ", new fish " + (LoadProf.fishMs - fishes).ToString("F0") + ")");
            UnloadAlong(along);
            RestoreCarry();
            for (int i = 0; i < Meta.I.prog.Length; i++) Meta.I.prog[i] = 0;
            Meta.I.jobTime = 0;
            S_Meta();
            S_Popup(j.title, j.blurb + ZooHint(j) + "\n\n<b>Tasks:</b> see the list on the right.\nClient: " + j.client);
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
            // the ocean park: there are real tanks only behind today's windows (SeaCave)
            bool park = Locations.Massive(j.loc);
            int todayA = -1, todayB = -1;
            if (park)
            {
                Jobs.ParkToday(j.seed, out todayA, out todayB);
                decorPool.RemoveAll(d => System.Array.IndexOf(ParkDecorNo, d.name) >= 0);
            }
            int si = Scapes.For(j);
            var scape = si < 0 ? null : Scapes.All[si];
            var slots = info.SlotsFor(j);
            for (int ti = 0; ti < slots.Count; ti++)
            {
                if (park && ti != todayA && ti != todayB) continue;
                var slot = slots[ti];
                var spec = slot.spec;
                spec.water = j.water;
                var sc = ti == 0 ? scape : null;
                var at = slot.pos;
                if (sc != null) { spec = sc.Spec(spec); at = Scapes.Back(sc, slot.pos, slot.yaw, slot.spec.size); }
                int dirt = j.dirt;
                float murk = park ? ParkMurk : dirt / 255f * 0.65f;
                var t = S_SpawnTank(spec, at, slot.yaw, 1f, murk, j.water, rng.Next(1, 99999), (byte)dirt, false);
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
                        && (rng.NextDouble() < 0.5 || ti == slots.Count - 1 && et == types[types.Count - 1]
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
                    // (not where there is rock)
                    for (int tries = 0; slot.solid != null && tries < 20
                        && slot.solid(root.InverseTransformPoint(t.v.LocalToWorld(lp + Vector3.up * 0.06f))); tries++)
                    {
                        lp.x = ((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.85f;
                        lp.z = ((float)rng.NextDouble() - 0.4f) * spec.size.z * 0.8f;
                    }
                    lp = InFront(t.v, d, lp);
                    float dy = (float)rng.NextDouble() * 360;
                    if (PropArt.IsNatural(d.model))
                    {
                        Scapes.Keep(d, t.v, ref lp, dy);
                        lp.y = t.v.BedY(lp.x, lp.z) - 0.005f;
                    }
                    var dp = S_SpawnProp(d.id, t.v.LocalToWorld(lp), t.v.transform.rotation * Quaternion.Euler(0, dy, 0), false, t.id, -1,
                        rng.Next(), (byte)Mathf.Clamp(j.dirt + 30, 0, 255));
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
                int nFish = ti == slots.Count - 1 ? fishLeft
                    : Mathf.Min(fishLeft, Mathf.CeilToInt(j.fish * spec.size.x / TotalWidth(j)));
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
            if (j.wish > 0) foreach (int id in WishOrder(j, rng))
                S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0, id, 1);
            else for (int k = 0; k < j.decorWanted; k++)
            {
                var d = decorPool[rng.Next(decorPool.Count)];
                S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0, d.id, 1);
            }
            JobPeople(j);
            // the neglected tanks have snails and lime crust inside: a job for a shrunk diver (paid per critter)
            foreach (var t in new List<TankRt>(tanks.Values))
                if (!t.shop && !t.show && t.level > 0.3f && !t.v.spec.Pond)
                {
                    int n = Mathf.Clamp(j.dirt / 70 + rng.Next(0, 3), 1, 6) + (t.v.K > 4.5f ? 3 : 0);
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

        float TotalWidth(JobOffer j)
        {
            float w = 0;
            foreach (var s in info.SlotsFor(j)) w += s.spec.size.x;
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
            var slots = info.SlotsFor(j);
            for (int ti = 0; ti < slots.Count; ti++)
            {
                var slot = slots[ti];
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
                int nFish = ti == slots.Count - 1 ? fishLeft
                    : Mathf.Min(fishLeft, Mathf.CeilToInt(j.fish * spec.size.x / TotalWidth(j)));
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
            if (j.wish > 0) foreach (int id in WishOrder(j, rng)) S_SpawnProp(ItemDB.Package, Next(), vr, false, -1, -1, 0, 0, id, 1);
            else for (int k = 0; k < j.decorWanted; k++)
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
                if (t.show) continue;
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
                if (t.Dry || t.show) continue;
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
            pr[(int)Task.GravelSwap] = Avg(t => jobGravelPoured.Contains(t.id) ? 0.5f + 0.5f * (1f - t.gravelOut) : 0.5f * t.gravelOut);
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
            if (j.Ill != Ailment.None) VetProgress();
            WishProgress(j);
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
                int weight = i == (int)Task.Treat ? 3 : 1; // (they called about the patients, not about the glass)
                s += Mathf.Clamp01(Meta.I.prog[i] / Jobs.DoneAt((Task)i)) * weight;
                n += weight;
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
            CountNearlyWell();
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
            if (comp > 0.9f && Meta.I.jobTime < par && j.twist != Twist.Rush)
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
                if (j.twist == Twist.Flood) wetPenalty = Mathf.Min(wetPenalty, j.pay / 8); // (it was like that when they came)
                sb.Append("<color=#ff9a40>Water on " + j.client + "'s floor (" + Mathf.RoundToInt(Mathf.Max(1, wet)) + " L): -$"
                    + wetPenalty + "</color>\n");
            }
            int dosePenalty = Mathf.Min(vetWrong, 5) * WrongDose;
            if (dosePenalty > 0) sb.Append("<color=#ff9a40>Wrong medicine (" + vetWrong + "x): -$" + dosePenalty + "</color>\n");
            int extra = WishPay(j, comp, sb, out float wishXp) + CleanTip(j, sb);
            int total = Mathf.Max(0, pay + timeBonus + spotlessBonus + extra - deathPenalty - missPenalty - stealPenalty - lostPenalty - wetPenalty
                - dosePenalty);
            // 5 stars = spotless
            int stars = Mathf.Clamp(Mathf.RoundToInt(comp * 4.4f + (spotless ? 0.6f : 0f) - dead - (stealPenalty > 0 ? 2 : 0)), 1, 5);
            int xp = Mathf.RoundToInt((40 + j.pay * 0.15f) * (0.4f + stars * 0.12f) * (0.25f + 0.75f * comp) * (spotless ? 1.35f : 1f) * wishXp);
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
            if (Meta.I.Level > oldLevel)
                sb.Append("\n\n<color=#ffd040>LEVEL UP! You are now level " + Meta.I.Level + "!</color>" + VetJobs.News(oldLevel,
                    Meta.I.Level));
            lastReport = sb.ToString();
            S_Popup("JOB COMPLETE: " + j.title, lastReport);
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
                if (!carry.TryGetValue(who, out var l)) carry[who] = l = new List<(int, float, bool, FC, bool, byte)>();
                l.Add((f.a.sp.id, f.a.sick, f.stolen, f.c, f.hot, f.young));
            }
        }

        void RestoreCarry()
        {
            foreach (var kv in carry)
                foreach (var e in kv.Value)
                    S_SpawnFish(e.sp, e.c, (int)kv.Key, Vector3.zero, e.sick, false, false, e.stolen, e.hot, e.young);
            carry.Clear();
        }

        readonly List<FishRt> hotOvernight = new List<FishRt>();

        public void NewDay(bool slept)
        {
            Meta.I.day++;
            if (slept) Meta.I.hours = DayTime.NextMorning(Meta.I.hours);
            hotOvernight.Clear();
            // passive shop sales while away
            if (locId == 0)
            {
                int sold = 0, income = 0, soldLand = 0;
                foreach (var t in new List<TankRt>(tanks.Values))
                {
                    if (t.Pen) foreach (var f in FishIn(FC.Tank, t.id)) if (f.a.state == FishState.Dead) S_RemoveFish(f); // (the tide takes them)
                    if (!t.Display) continue;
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
                        if (srng.NextDouble() < chance && !Meta.I.closed && t.mark != Breeding.Keep && f.young == 0)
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
                else if (slept) S_Toast("Day " + Meta.I.day + (Meta.I.closed ? ". The sign says CLOSED, so nobody bought anything."
                    : ". Rise and shine!"), ToastKind.Info);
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
                    if (t.Pen)
                    {
                        // (out in the sea only the window needs a wipe now and then)
                        t.v.panes[0].Generate(Meta.I.day * 17 + t.id * 5, 0.07f, DirtKind.Algae, 0, true);
                        continue;
                    }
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
                    if (t.level > 0.3f && !t.Land && srng.NextDouble() < 0.35) GrowSome(t, 1);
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
                BreedNight();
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
    }
}

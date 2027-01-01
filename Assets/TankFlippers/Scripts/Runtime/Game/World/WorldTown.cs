using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Something riding in the back of the van (a prop taken out of the world until it's unloaded).</summary>
    public struct Cargo { public int item, content, count, ds; public byte da; public bool broken; }

    /// <summary>Town (location 0) state and commands: the drivable van (seats, pose, cargo), buying in the town stores,
    /// the repair desk and Glass Act's custom-tank orders. Replicated with Op.Van.</summary>
    public partial class World
    {
        public const int VanSeats = 4, CargoMax = 12;
        public readonly ulong[] vanSeat = { NoOne, NoOne, NoOne, NoOne };
        /// <summary>Last known van pose (the driver streams it; everybody else places the van from the driver's player).</summary>
        public Vector3 vanPos;
        public float vanYaw, vanTrailerYaw;
        readonly List<Cargo> vanCargo = new List<Cargo>();
        /// <summary>How many things ride in the van (replicated).</summary>
        public int vanCargoCount;
        /// <summary>Replicated progress of the Glass Act order (see <see cref="OrderLeftNow"/>).</summary>
        public int orderSpecRep = -1;
        public float orderLeftRep, orderTotalRep, orderRepTime;
        public bool InTown => info != null && info.town;
        /// <summary>In town at the shop itself (cargo, stores, orders); at a job in town only the van drives.</summary>
        public bool AtShop => InTown && locId == 0;

        public int VanSeatOf(ulong id)
        {
            for (int i = 0; i < vanSeat.Length; i++) if (vanSeat[i] == id) return i;
            return -1;
        }

        public float OrderLeftNow => Mathf.Max(0, orderLeftRep - (Time.time - orderRepTime));
        public Vector3 VanHome => root != null && info != null ? root.TransformPoint(info.vanHome) : Vector3.zero;

        // ------------------------------------------------------------------ prices and gates (shared with the UI)
        /// <summary>Buying in person: 15% off the phone price (and you take it home right away).</summary>
        public static int StorePrice(int basePrice) => Mathf.Max(1, Meta.I.Price(basePrice) * 85 / 100);
        /// <summary>FishMart's rarity gate by level.</summary>
        public static int FishGate(int level) => level >= 8 ? 3 : level >= 5 ? 2 : level >= 3 ? 1 : 0;

        /// <summary>The fish store stocks one rarity above FishMart.</summary>
        public static int StoreFishLevel(FishSpecies s)
        {
            if (s.rarity == Rarity.Legendary) return 99;
            for (int l = 1; l <= 10; l++) if ((int)s.rarity <= Mathf.Min(3, FishGate(l) + 1)) return l;
            return 99;
        }

        public static bool StoreFishOk(FishSpecies s) =>
            Meta.I.Level >= StoreFishLevel(s) || Meta.I.dex[s.id] >= 2 && s.rarity != Rarity.Legendary;
        /// <summary>Sparky's parts counter sells Spare Parts Kits over the counter (repairs happen at your own bench).</summary>
        public static int KitPrice => Meta.I.Price(ItemDB.Get(ItemDB.SpareParts).price);

        // ------------------------------------------------------------------ every peer
        void ResetTown()
        {
            for (int i = 0; i < vanSeat.Length; i++) vanSeat[i] = NoOne;
            vanCargo.Clear();
            vanCargoCount = 0;
            vanAway = false;
            if (!InTown) return;
            vanPos = root.TransformPoint(info.vanHome);
            vanYaw = info.vanHomeYaw + root.eulerAngles.y;
            vanTrailerYaw = vanYaw;
            var van = root.Find("Van");
            if (van != null) van.gameObject.AddComponent<VanDrive>().Init(this, van, info.trailerParked ? null : root.Find("WaterTrailer"));
            var tv = new GameObject("TownView");
            tv.transform.SetParent(root, false);
            tv.AddComponent<TownView>().Init(this);
        }

        void ApplyTown(R r)
        {
            byte k = r.B();
            switch (k)
            {
                case 0:
                    for (int i = 0; i < vanSeat.Length; i++) vanSeat[i] = r.U();
                    vanPos = r.V();
                    vanYaw = r.F();
                    vanTrailerYaw = r.F();
                    break;
                case 1:
                    vanPos = r.V();
                    vanYaw = r.F();
                    vanTrailerYaw = r.F();
                    float mud = r.B() / 255f;
                    if (!IsServer) Meta.I.vanDirt = mud;
                    break;
                case 2: vanCargoCount = r.I(); break;
                case 3:
                    orderSpecRep = r.I();
                    orderLeftRep = r.F();
                    orderTotalRep = r.F();
                    orderRepTime = Time.time;
                    break;
                case 4:
                {
                    var p = r.V();
                    if (TownView.I != null) TownView.I.Honked(p); else Sfx.At(SfxId.Horn, p, 0.9f);
                    break;
                }
                case 5: HUD.TravelFade(r.Str()); break; // a drive-in is about to swap the location
            }
        }

        void WriteVan(W w)
        {
            w.B(0);
            foreach (var s in vanSeat) w.U(s);
            w.V(vanPos).F(vanYaw).F(vanTrailerYaw);
        }

        void WriteTownSnapshot(W w)
        {
            if (!InTown) return;
            WriteVan(w.B(Op.Van));
            w.B(Op.Van).B(2).I(vanCargo.Count);
            w.B(Op.Van).B(3).I(Meta.I.orderSpec).F(Meta.I.orderLeft).F(Meta.I.orderTotal);
        }

        // ------------------------------------------------------------------ server: the van
        void S_Van() { WriteVan(E(Op.Van)); Commit(); }

        void VanBoard(ulong from, int seat)
        {
            var np = NetPlayer.Get(from);
            if (np == null || !InTown || VanSeatOf(from) >= 0) return;
            var flat = np.transform.position - vanPos;
            flat.y = 0;
            if (flat.magnitude > 6f) return;
            if (HeldBy(from) != null)
            {
                S_Toast("Put down what you're holding first [G] (or stash it in the van [E]).", ToastKind.Info, from);
                return;
            }
            for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] == from)
            {
                S_Toast("Hang the water hose back up first.", ToastKind.Info, from);
                return;
            }
            bool hoseOut = false;
            for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] != NoOne) hoseOut = true;
            if (seat < 0 || seat >= vanSeat.Length || vanSeat[seat] != NoOne || seat == 0 && hoseOut)
            {
                seat = -1;
                for (int i = 0; i < vanSeat.Length; i++) if (vanSeat[i] == NoOne && !(i == 0 && hoseOut))
                {
                    seat = i;
                    break;
                }
            }
            if (seat < 0) { S_Toast("The van is full!", ToastKind.Info, from); return; }
            if (seat > 0 && vanSeat[0] == NoOne && hoseOut)
                S_Toast("Someone is using a water hose: nobody drives until it's hung back up.", ToastKind.Info, from);
            vanSeat[seat] = from;
            S_Van();
            S_Sound(SfxId.Door, vanPos + Vector3.up);
        }

        void VanLeave(ulong from, Vector3 pos, float yaw, float tyaw)
        {
            int s = VanSeatOf(from);
            if (s < 0) return;
            if (s == 0) SetVanPose(from, pos, yaw, tyaw);
            vanSeat[s] = NoOne;
            S_Van();
            S_Sound(SfxId.Door, vanPos + Vector3.up);
            if (s == 0) TryUnloadCargo();
        }

        void VanPose(ulong from, Vector3 pos, float yaw, float tyaw)
        {
            if (VanSeatOf(from) != 0) return;
            SetVanPose(from, pos, yaw, tyaw);
        }

        void SetVanPose(ulong from, Vector3 pos, float yaw, float tyaw)
        {
            if (float.IsNaN(pos.x) || float.IsNaN(pos.z) || float.IsNaN(yaw) || float.IsNaN(tyaw)) return;
            var np = NetPlayer.Get(from);
            // clients may lie: the van is where its driver sits
            if (np != null)
            {
                var d = np.transform.position - pos;
                d.y = 0;
                if (d.magnitude > 10f) return;
            }
            var l = root.InverseTransformPoint(pos);
            var a = info.driveArea;
            l.x = Mathf.Clamp(l.x, a.xMin, a.xMax);
            l.z = Mathf.Clamp(l.z, a.yMin, a.yMax);
            var p = root.TransformPoint(l);
            p.y = Locations.GroundY(info, root, p);
            float y = Mathf.Repeat(yaw, 360f), ty = Mathf.Repeat(tyaw, 360f);
            // everyone learns where the van is (the driver streams this at 4 Hz), so it stays put when the driver gets out
            var step = p - vanPos;
            step.y = 0;
            VanRolled(step.magnitude);
            E(Op.Van).B(1).V(p).F(y).F(ty).B((byte)(Meta.I.vanDirt * 255f));
            Commit();
            if (AtShop && !vanAway)
            {
                var h = p - VanHome;
                h.y = 0;
                if (h.magnitude > 20f) vanAway = true;
            }
            Arrive(from, p);
        }

        float arriveLock;

        /// <summary>Driving into the accepted job's driveway takes the crew there; driving a job's van back into the shop's
        /// driveway finishes the job (the same as the phone's quick travel, just on wheels).</summary>
        void Arrive(ulong driver, Vector3 vanWorld)
        {
            var j = Meta.I.job;
            if (j == null || Time.time < arriveLock) return;
            Vector3 spot;
            float radius;
            if (locId == 0 && Locations.SiteVan(j.loc, out var sv, out _))
            {
                spot = root.TransformPoint(sv);
                radius = 6.5f;
            }
            else if (locId == j.loc && info.hasHome) { spot = root.TransformPoint(info.homeSpot); radius = 6.5f; }
            else return;
            var d = vanWorld - spot;
            d.y = 0;
            if (d.magnitude > radius) return;
            if (locId != 0 && !MayLeaveJob(driver)) { arriveLock = Time.time + 4f; return; }
            arriveLock = Time.time + 4f;
            // fade everyone's screen out first, then swap the world while it's dark; the crew stays in its seats
            BeginTrip(true);
        }

        /// <summary>Sets off: from the shop to the job, or from the job home. Everyone's screen fades first (the world is swapped
        /// while it's covered); the phone and the van's [E] go this way too.</summary>
        void BeginTrip(bool drove = false)
        {
            if (travelKind != 0 && Time.time < travelAt + 1f || Meta.I.job == null) return;
            travelKind = locId == 0 ? 1 : 2;
            travelDrove = drove;
            travelAt = Time.time + 0.6f;
            E(Op.Van).B(5).Str(locId == 0 ? Locations.Def(Meta.I.job.loc).name : "the shop");
            Commit();
        }

        int travelKind;
        float travelAt;
        bool travelDrove;

        /// <summary>The swap a drive-in started (see <see cref="Arrive"/>), once the screens are dark.</summary>
        void TickTravel()
        {
            if (travelKind == 0 || Time.time < travelAt) return;
            int kind = travelKind;
            travelKind = 0;
            var seats = (ulong[])vanSeat.Clone();
            int ep = epoch;
            if (kind == 1)
            {
                var j = Meta.I.job;
                if (j == null || locId != 0) return;
                if (travelDrove) S_Toast("Arrived at " + Locations.Def(j.loc).name + "!", ToastKind.Good);
                GoToJob();
            }
            else
            {
                if (locId == 0) return;
                FinishJob();
            }
            if (epoch == ep || !InTown) return;
            // still sitting in the van, now parked in the new driveway
            bool any = false;
            for (int i = 0; i < vanSeat.Length; i++)
                if (seats[i] != NoOne && NetPlayer.Get(seats[i]) != null && VanSeatOf(seats[i]) < 0)
                {
                    vanSeat[i] = seats[i];
                    any = true;
                }
            if (any) S_Van();
        }

        readonly Dictionary<ulong, float> lastHonk = new Dictionary<ulong, float>();
        void VanHonk(ulong from)
        {
            if (!InTown || VanSeatOf(from) < 0) return;
            if (lastHonk.TryGetValue(from, out var t) && Time.time - t < 0.6f) return;
            lastHonk[from] = Time.time;
            E(Op.Van).B(4).V(vanPos + Vector3.up * 1.2f);
            Commit();
        }

        void VanPlayerLeft(ulong id)
        {
            int s = VanSeatOf(id);
            if (s < 0) return;
            vanSeat[s] = NoOne;
            S_Van();
        }

        /// <summary>Server: something thrown hit the van: in it goes, exactly as if it had been carried over ([E]). What doesn't belong
        /// in there bounces off as from any wall. True when it's gone.</summary>
        bool ThrownIntoVan(PropRt p, Collider hit)
        {
            if (hit == null || p.thrower == NoOne || NetPlayer.Get(p.thrower) == null) return false;
            var st = hit.GetComponentInParent<Interact>();
            if (st == null || st.kind != IK.Van) return false;
            if (AtShop) { VanStash(p.thrower, p); return !props.ContainsKey(p.id); }
            return locId != 0 && PackIntoVan(p.thrower, p);
        }

        void VanStash(ulong from, PropRt held)
        {
            var np = NetPlayer.Get(from);
            if (np == null || !AtShop) return;
            if (Vector3.Distance(np.transform.position, vanPos) > (held.holder == from ? 7f : 20f)) return;
            if (held.def.model == PM.CleanTable)
            {
                S_Toast("Fold the table up first (hold [F]), then it fits in the van.", ToastKind.Info, from);
                return;
            }
            if (held.def.model == PM.Bucket && held.holder == from && BagForTheRoad(from, held)) return;
            if (ItemDB.IsBucket(held.def.model) || held.parts != null)
            {
                S_Toast("That doesn't fit in the van. Carry it.", ToastKind.Info, from);
                return;
            }
            if (vanCargo.Count >= CargoMax)
            {
                S_Toast("The van is full! Park it at the shop to unload.", ToastKind.Warn, from);
                return;
            }
            vanCargo.Add(new Cargo { item = held.def.id, content = held.content, count = held.count, broken = held.broken,
                ds = held.dirtSeed, da = held.dirtAmt });
            string nm = held.def.id == ItemDB.CustomTank ? "custom tank" : Workshop.Name(held);
            S_RemoveProp(held);
            E(Op.Van).B(2).I(vanCargo.Count);
            Commit();
            S_Sound(SfxId.Door, vanPos + Vector3.up);
            S_Toast("Stashed the " + nm + " in the van (" + vanCargo.Count + "/" + CargoMax + "). It rides along to your next job"
                + (Meta.I.job == null ? "" : " (" + Locations.Def(Meta.I.job.loc).name + ")")
                + ", or unloads when you come back and park at the shop.", ToastKind.Info, from);
        }

        bool AtHome()
        {
            var d = vanPos - VanHome;
            d.y = 0;
            return d.magnitude < 14f;
        }

        /// <summary>The van has been out on the road since it last unloaded (parking at home only unloads after a trip,
        /// so packing it for a job doesn't throw everything straight back out).</summary>
        bool vanAway;

        /// <summary>[E] at the parked van with empty hands and no job: unload by hand.</summary>
        bool UnloadByHand()
        {
            if (!AtShop || vanCargo.Count == 0 || vanSeat[0] != NoOne || !AtHome()) return false;
            vanAway = true;
            TryUnloadCargo();
            return true;
        }

        void SpawnCargo(Cargo c) => S_SpawnProp(c.item, DeliveryPoint(), Quaternion.identity, c.broken, -1, -1, c.ds, c.da, c.content,
            c.count);

        void TryUnloadCargo()
        {
            if (!AtShop || vanCargo.Count == 0 || vanSeat[0] != NoOne || !AtHome() || !vanAway) return;
            vanAway = false;
            int n = vanCargo.Count;
            foreach (var c in vanCargo) SpawnCargo(c);
            vanCargo.Clear();
            E(Op.Van).B(2).I(0);
            Commit();
            S_Sound(SfxId.Clack, root.TransformPoint(info.deliveryPos) + Vector3.up * 0.5f);
            S_Toast("Unloaded the van: " + n + (n == 1 ? " thing is" : " things are") + " on the delivery pad in the back room.",
                ToastKind.Good);
        }

        /// <summary>Leaving town: whatever still rides in the van ends up in the back room.</summary>
        void CargoToShop()
        {
            if (!AtShop || vanCargo.Count == 0) return;
            foreach (var c in vanCargo) SpawnCargo(c);
            vanCargo.Clear();
            E(Op.Van).B(2).I(0);
            Commit();
        }

        /// <summary>Saves write van cargo as if it were already unloaded (nothing is lost when you quit mid-drive).</summary>
        int CargoSaveCount => AtShop ? vanCargo.Count : 0;

        void WriteCargoSave(W w)
        {
            if (!AtShop) return;
            int i = 0;
            foreach (var c in vanCargo)
            {
                var lp = info.deliveryPos + new Vector3((i % 4 - 1.5f) * 0.45f, 0.05f, (i / 4 % 3 - 1) * 0.45f);
                w.I(c.item).V(lp).Q(Quaternion.identity).Bo(c.broken).I(-1).I(-1).I(c.content).I(c.count);
                w.B(0);
                i++;
            }
        }

        // ------------------------------------------------------------------ server: buying in the stores
        void StoreBuy(ulong from, int slot)
        {
            var np = NetPlayer.Get(from);
            if (np == null || !AtShop || slot < 0 || slot >= info.storeSlots.Count || VanSeatOf(from) >= 0) return;
            var s = info.storeSlots[slot];
            var at = root.TransformPoint(s.pos);
            var flat = np.transform.position - at;
            flat.y = 0;
            if (flat.magnitude > 4.5f) return;
            var held = HeldBy(from);
            var chest = np.transform.position + Vector3.up * 1.2f + np.transform.forward * 0.45f;
            var rot = Quaternion.Euler(0, np.transform.eulerAngles.y, 0);
            if (s.fish >= 0)
            {
                var sp = FishDB.Get(s.fish);
                if (!StoreFishOk(sp))
                {
                    S_Toast("You need level " + StoreFishLevel(sp) + " to buy a " + sp.name + ".", ToastKind.Warn, from);
                    return;
                }
                int price = StorePrice(sp.price);
                bool addToBag = held != null && ItemDB.IsBag(held.def.model) && held.content == sp.id;
                if (held != null && !addToBag)
                {
                    S_Toast(ItemDB.IsBag(held.def.model)
                        ? (sp.critter != null || held.def.model == PM.CritterBox
                            ? "One kind of animal per box! Put that one down first [G]."
                            : "One kind of fish per bag! Put that bag down first [G].")
                        : "Hands full! Put down the " + Workshop.Name(held) + " first [G].", ToastKind.Info, from);
                    return;
                }
                if (addToBag && held.count >= 10)
                {
                    S_Toast(sp.critter != null ? "That box is full (10 animals). Let them out somewhere first."
                        : "That bag is full (10 fish). Release them somewhere first.", ToastKind.Info, from);
                    return;
                }
                if (Meta.I.money < price)
                {
                    S_Toast("Not enough money! A " + sp.name + " costs $" + price + ".", ToastKind.Bad, from);
                    return;
                }
                Meta.I.money -= price;
                S_Stat(Stat.Spent, price);
                int n = 1;
                if (addToBag)
                {
                    n = Mathf.Max(1, held.count) + 1;
                    E(Op.PropContent).I(held.id).I(sp.id).I(n);
                    Commit();
                }
                else S_SpawnProp(ItemDB.BagFor(sp), chest, rot, false, -1, -1, 0, 0, sp.id, 1, from);
                Dex(sp.id, 1);
                S_Sound(sp.critter != null ? SfxId.Clack : SfxId.Splash, at + Vector3.up);
                S_Toast("Bought a " + sp.name + " for $" + price
                    + (n > 1 ? " (" + n + (sp.critter != null ? " in the box)" : " in the bag)") : "")
                    + (sp.critter != null ? ". Look at a terrarium and press [E] to let it out."
                        : ". Look at a tank and press [E] to release it."), ToastKind.Money, from);
                S_Meta();
                return;
            }
            var d = ItemDB.Get(s.item);
            if (d == null || d.hidden) return;
            if (d.cat == ItemCat.Tool && Meta.I.upgrades.Contains(d.id))
            {
                S_Toast("You already own the " + d.name + ".", ToastKind.Info, from);
                return;
            }
            if (d.rep > Meta.I.Level)
            {
                S_Toast("You need level " + d.rep + " for the " + d.name + ".", ToastKind.Warn, from);
                return;
            }
            bool inHand = d.cat != ItemCat.Supply && d.cat != ItemCat.Tool;
            if (inHand && held != null)
            {
                S_Toast("Hands full! Put down the " + Workshop.Name(held) + " first [G] (or stash it in the van).", ToastKind.Info, from);
                return;
            }
            int cost = StorePrice(d.price);
            if (Meta.I.money < cost)
            {
                S_Toast("Not enough money! The " + d.name + " costs $" + cost + ".", ToastKind.Bad, from);
                return;
            }
            Meta.I.money -= cost;
            S_Stat(Stat.Spent, cost);
            Meta.I.fresh.Remove(d.id);
            if (d.cat == ItemCat.Supply)
            {
                int idx = ItemDB.SupplyIdx(d.id);
                Meta.I.supplies[idx]++;
                S_Toast("Bought " + d.name + " for $" + cost + " (in stock: " + Meta.I.supplies[idx] + ").", ToastKind.Money, from);
            }
            else if (d.cat == ItemCat.Tool)
            {
                Meta.I.upgrades.Add(d.id);
                S_Fx(5, at + Vector3.up * 0.3f, Vector3.up);
                S_Toast("Unlocked the " + d.name + "! It's on your toolbelt now.", ToastKind.Good, from);
            }
            else
            {
                if (d.model == PM.TankBox) S_SpawnProp(d.id, chest, rot, false, -1, -1, 0, 0, d.id, 1, from);
                else S_SpawnProp(d.id, chest, rot, false, -1, -1, 0, 0, -1, 0, from);
                S_Toast("Bought the " + d.name + " for $" + cost + ". Carry it home, or stash it in the van [E].", ToastKind.Money, from);
            }
            S_Sound(SfxId.Cash, at + Vector3.up * 0.5f);
            S_Meta();
        }

        void PartsCounter(ulong from, PropRt held)
        {
            if (!AtShop) return;
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(np.transform.position, root.TransformPoint(info.repairDesk)) > 4.5f) return;
            int price = KitPrice;
            if (Meta.I.money < price)
            {
                S_Toast("A Spare Parts Kit is $" + price + ". Not enough money!", ToastKind.Bad, from);
                return;
            }
            Meta.I.money -= price;
            S_Stat(Stat.Spent, price);
            Meta.I.supplies[1]++;
            var at = root.TransformPoint(info.repairDesk) + Vector3.up * 1.1f;
            S_Sound(SfxId.Cash, at);
            S_Toast(held != null && held.broken
                ? "One Spare Parts Kit. Fix that " + held.def.name + " yourself at your shop's repair bench!"
                : "Spare Parts Kit bought (" + Meta.I.supplies[1] + " in stock). Repairs happen at your own bench.", ToastKind.Money, from);
            S_Meta();
        }

        // ------------------------------------------------------------------ server: Glass Act custom tanks
        float orderSendT;

        void CustomOrder(ulong from, int packed)
        {
            var np = NetPlayer.Get(from);
            if (np == null || !AtShop) return;
            if (Vector3.Distance(np.transform.position, root.TransformPoint(info.tankCounter)) > 6f) return;
            if (Meta.I.orderSpec != -1)
            {
                S_Toast("Glass Act is still building your last order.", ToastKind.Info, from);
                return;
            }
            var bk = BackArt.Get(ItemDB.CustomSpec(packed, 1).background);
            if (packed == -1 || bk.level > Meta.I.Level)
            {
                S_Toast("The " + bk.name + " needs level " + bk.level + ".", ToastKind.Warn, from);
                return;
            }
            int price = Meta.I.Price(ItemDB.CustomPrice(packed));
            if (Meta.I.money < price)
            {
                S_Toast("Not enough money! That build costs $" + price + ".", ToastKind.Bad, from);
                return;
            }
            Meta.I.money -= price;
            S_Stat(Stat.Spent, price);
            Meta.I.orderSpec = packed;
            Meta.I.orderTotal = Meta.I.orderLeft = ItemDB.CustomBuildTime(packed);
            S_Order();
            S_Sound(SfxId.Cash, root.TransformPoint(info.tankCounter) + Vector3.up);
            S_Toast("Order placed: " + ItemDB.CustomName(packed) + " for $" + price + ". Ready in about "
                + Mathf.RoundToInt(Meta.I.orderLeft) + " seconds!", ToastKind.Money);
            S_Meta();
        }

        void S_Order()
        {
            E(Op.Van).B(3).I(Meta.I.orderSpec).F(Meta.I.orderLeft).F(Meta.I.orderTotal);
            Commit();
            orderSendT = 1f;
        }

        void TownTick(float dt)
        {
            TickTravel();
            var m = Meta.I;
            if (m.orderSpec == -1) return;
            m.orderLeft -= dt;
            orderSendT -= dt;
            if (m.orderLeft <= 0) CompleteOrder();
            else if (orderSendT <= 0) S_Order();
        }

        void CompleteOrder()
        {
            var m = Meta.I;
            int packed = m.orderSpec;
            m.orderSpec = -1;
            m.orderLeft = m.orderTotal = 0;
            if (AtShop)
            {
                var at = root.TransformPoint(info.glassBay) + Vector3.up * 0.05f;
                S_SpawnProp(ItemDB.CustomTank, at, Quaternion.identity, false, -1, -1, 0, 0, packed, 1);
                S_Sound(SfxId.Ding, at + Vector3.up);
                S_Fx(5, at + Vector3.up * 0.6f, Vector3.up);
                S_Toast("Your custom tank is ready! Pick it up from the yellow pad in Glass Act's workshop.", ToastKind.Good);
            }
            else
            {
                pendingDeliveries.Add((-3, packed, 1));
                S_Toast("Glass Act finished your custom tank: it'll be delivered to the shop.", ToastKind.Good);
            }
            m.AddMsg("Glass Act",
                "Your " + ItemDB.CustomName(packed)
                    + " is ready! Silicone's dry, glass is polished. Open the box on your shop floor. Pleasure doing business!");
            S_Order();
            S_Meta();
        }
    }
}

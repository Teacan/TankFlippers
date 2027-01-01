using UnityEngine;

namespace TF
{
    /// <summary>Parcels, orders from the phone and everything with an [E] that stands in a place.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ packages
        void OpenPackage(ulong from, PropRt p, float yaw)
        {
            if (p.def.model == PM.Package)
            {
                // (torn open in the hands: what was in it lands on the floor in front of you, side by side)
                var pos = p.T.position;
                var d = ItemDB.Get(p.content);
                var safe = ChestOf(from, pos);
                S_RemoveProp(p);
                S_Fx(5, pos + Vector3.up * 0.2f, Vector3.up);
                if (d == null) return;
                int n = Mathf.Max(1, p.count);
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                for (int i = 0; i < n; i++)
                    S_SpawnProp(d.id, SafeGround(pos + side * ((i - (n - 1) * 0.5f) * 0.25f), safe), Quaternion.Euler(0, yaw + 180, 0));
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
                float high = spec.size.y + 0.9f;
                string piece = RoomPieceIn(new Bounds(ToLocalRoot(pos) + Vector3.up * (high * 0.5f), new Vector3(half.x * 2f - 0.06f, high, half.y * 2f - 0.06f)));
                if (piece != null)
                {
                    S_Toast(piece + ". [Hold F] takes it down.", ToastKind.Warn, from);
                    return;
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
            Meta.I.fresh.Remove(d.id);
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
            bool special = s.morph != Morph.None;
            if (s.bred || special && !SpecialOpen(sp)) return;
            if (special) count = 1;
            int cost = special ? Morphs.SpecialPrice(s) : Meta.I.Price(s.price) * count;
            if (Meta.I.money < cost) { S_Toast("Not enough money!", ToastKind.Bad, from); return; }
            Meta.I.money -= cost;
            if (special) Meta.I.specialDay = Meta.I.day;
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
        /// <summary>On a job: what may not go in the van (and the player is told why).</summary>
        bool StaysOut(ulong from, PropRt held)
        {
            if (!held.broken && (jobDecorOrig.ContainsKey(held.id) || held.def.cat == ItemCat.Equipment && IsClientEquipment(held)))
            {
                S_Toast("That's the client's " + held.def.name + "! It goes back in the tank.", ToastKind.Warn, from);
                return true;
            }
            if (held.def.model != PM.CleanTable) return false;
            S_Toast("Fold the table up first (hold [F]).", ToastKind.Info, from);
            return true;
        }

        /// <summary>On a job: a thing goes into the van, carried or thrown. False when the van has no use for it.</summary>
        bool PackIntoVan(ulong from, PropRt held)
        {
            if (held.holder != from && StaysOut(from, held)) return false;
            if (held.def.model == PM.Bucket && Meta.I.job != null && Meta.I.job.Night)
            {
                RackBucket(from, held);
                return held.holder == from || !held.flying && rackedBy.ContainsKey(held.id);
            }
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
                return true;
            }
            if (held.def.cat != ItemCat.Equipment && held.def.cat != ItemCat.Decor && held.def.cat != ItemCat.Plant
                && held.def.model != PM.Package)
                return false;
            // stash an item in the van to take it home
            var at = held.T.position;
            if (held.def.model == PM.Package) pendingDeliveries.Add((ItemDB.Package, held.content, Mathf.Max(1, held.count)));
            else pendingDeliveries.Add((-2, held.def.id, held.broken ? 1 : 0));
            S_RemoveProp(held);
            S_Sound(SfxId.Door, at);
            S_Toast("Stashed in the van. It will be at your shop.", ToastKind.Info, from);
            return true;
        }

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
                        if (vanCargo.Count > 0 && VanAtNursery) TakeFromVan(from);
                        else if (Meta.I.job != null) BeginTrip();
                        else if (!UnloadByHand()) S_Toast("No job accepted. Open your phone (TAB) > Jobs.", ToastKind.Info, from);
                    }
                    else
                    {
                        if (held != null && (StaysOut(from, held) || PackIntoVan(from, held))) return;
                        if (MayLeaveJob(from))
                        {
                            if (Meta.I.job != null) BeginTrip(); else FinishJob();
                        }
                    }
                    break;
                case IK.DecoTable: Glue(from, held); break;
                case IK.Pen: RentPen(from, id); break;
                case IK.SellBin:
                    if (id == 1) { SeaLifeTub(from, held); break; }
                    if (held != null && held.def.model == PM.A_Barnaby)
                    {
                        S_Toast("Sell Barnaby? He'd know. He'd always know.", ToastKind.Warn, from);
                        break;
                    }
                    if (held != null && held.def.model == PM.Incubator && Hatchery.Of(held).n > 0)
                    {
                        S_Toast("Somebody lives in there! Take them out first.", ToastKind.Warn, from);
                        break;
                    }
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
                        else if (held.def.model == PM.TableCase || held.def.model == PM.Incubator || Shelves.IsBox(held.def.model) || held.def.cat == ItemCat.Room)
                            price = held.def.price / 2;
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
                    if (held != null && held.def.model == PM.A_Barnaby)
                    {
                        S_Toast("Barnaby doesn't go in the trash. He built this place.", ToastKind.Warn, from);
                        break;
                    }
                    if (held != null && Ailments.IsVets(held.def.model))
                    {
                        S_Toast("That belongs to Dr. Gill! It's not going in there.", ToastKind.Warn, from);
                        break;
                    }
                    if (held != null)
                    {
                        var at = held.T.position;
                        bool junk = ItemDB.IsJunk(held.def.id) || held.def.model == PM.Package;
                        S_RemoveProp(held);
                        S_Fx(4, at, Vector3.up);
                        if (junk) { Meta.I.xp += 2; S_Meta(); }
                        S_Toast(held.def.id == ItemDB.Dustpan ? "Dustpan empty again." : junk ? "Junk trashed." : "Threw away "
                            + held.def.name + ".", ToastKind.Info, from);
                    }
                    break;
                case IK.Customer:
                    if (shy != null && shy.npc == id) { ShyTalk(shy); break; }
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
                case IK.OpenSign: FlipSign(from); break;
                case IK.LightSwitch:
                    E(Op.Lights).Bo(!lightsOff);
                    Commit();
                    S_Sound(SfxId.Click, NetPlayer.Get(from) != null ? NetPlayer.Get(from).transform.position : Vector3.zero);
                    break;
            }
        }
    }
}

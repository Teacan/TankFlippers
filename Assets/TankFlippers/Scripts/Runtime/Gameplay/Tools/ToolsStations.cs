using UnityEngine;

namespace TF
{
    /// <summary>Stations: what they say when you look at them and what [E] does.</summary>
    public partial class PlayerTools
    {
        string StationPrompt(Interact st, PropRt held)
        {
            var world = World.I;
            switch (st.kind)
            {
                case IK.Van:
                    if (world.locId == 0 && held != null)
                        return "Stash the " + (held.def.id == ItemDB.CustomTank ? "custom tank" : Workshop.Name(held)) + " in the van";
                    if (world.locId == 0)
                        return Meta.I.job != null
                            ? "Drive to: " + Meta.I.job.title
                                + (world.vanCargoCount > 0 ? " (" + world.vanCargoCount + " in the back)" : "")
                            : world.vanCargoCount > 0 ? "Unload the van (" + world.vanCargoCount + ")"
                            : "Van (accept a job on your phone first)";
                    if (Meta.I.job != null && Meta.I.job.Night)
                    {
                        if (held != null && held.def.model == PM.Bucket)
                        {
                            int nb = world.CountFish(FC.Bucket, held.id);
                            return "Stow the bucket on the van" + (nb > 0 ? " (" + nb + " fish)" : "");
                        }
                        int loot = 0;
                        foreach (var f in world.fish.Values) if (World.IsLoot(f)) loot++;
                        return loot > 0 ? "Drive off into the night with the loot (" + loot + " fish)" : "Drive off (empty-handed)";
                    }
                    if (held != null && held.def.model == PM.CleanTable) return "Fold the table up first (hold [F])";
                    if (held != null && held.def.model != PM.Bucket) return "Put the " + Workshop.Name(held) + " in the van";
                    if (!string.IsNullOrEmpty(world.jobOut)) return "Put back first: " + world.jobOut;
                    return "Finish job & drive home (" + Mathf.RoundToInt(world.JobCompletion() * 100) + "% done)";
                case IK.SellBin:
                    if (held != null) return "Sell " + held.def.name + " for $" + SellPrice(held);
                    return "Sell bin (hold an item, or E with fish in the net)";
                case IK.Trash: return held != null ? "Trash " + held.def.name : "Trash can";
                case IK.Bench:
                    if (world.bench.prop >= 0 && world.props.TryGetValue(world.bench.prop, out var onb))
                        return held != null ? "The bench is busy (" + onb.def.name + ")" : "Work on the " + onb.def.name;
                    if (held != null && held.def.cat == ItemCat.Equipment)
                        return (held.broken ? "Take the " + held.def.name + " apart and fix it"
                            : "Service the " + held.def.name + " (take it apart, clean it)") + " (Spare Parts Kits: " + Meta.I.supplies[1]
                            + ")";
                    return "Repair bench: bring broken equipment and take it apart here";
                case IK.Lift: return ParkView.LiftPrompt(st.id);
                case IK.Computer: return "Use shop PC";
                case IK.StoreItem:
                case IK.StoreFish: return TownView.BuyPrompt(st.id, held);
                case IK.RepairDesk: return "Buy a Spare Parts Kit ($" + World.KitPrice + ")";
                case IK.TankCounter: return Meta.I.orderSpec != -1 ? "Check on your custom tank" : "Design a custom tank";
                case IK.Customer: return "Talk";
                case IK.Radio: return !Radio.On ? "Switch the radio on" : "Next song";
                case IK.OpenSign: return Meta.I.closed ? "Open the shop" : "Close the shop (no customers)";
                case IK.Bed: return "Sleep (next day)";
                case IK.LightSwitch: return world.lightsOff ? "Switch the lights on" : "Switch the lights off (show off the tank LEDs)";
                case IK.Boat:
                {
                    ulong d = world.night.boatDriver[Mathf.Clamp(st.id, 0, NightState.Boats - 1)];
                    if (d != World.NoOne) return "Someone's driving this one";
                    return held != null ? "Put down the " + held.def.name + " first" : "Hop in the jet boat";
                }
                case IK.Shelf:
                {
                    bool sale = st.id == 0;
                    if (held == null)
                        return sale ? "Gear for sale: put clean, working gear or decor here and shoppers buy it"
                            : "Storage shelf: hold something and press E to put it here";
                    if (!Workshop.Shelvable(held)) return "That doesn't go on a shelf";
                    if (!sale) return "Put the " + Workshop.Name(held) + " on the shelf";
                    int sp = Workshop.ShelfPrice(held);
                    return sp > 0 ? "Put the " + Workshop.Name(held) + " up for sale ($" + sp + ")"
                        : "Put it on the shelf (" + (held.broken ? "broken: won't sell" : "won't sell") + ")";
                }
                case IK.DecoTable:
                {
                    if (held != null)
                        return Workshop.Gluable(held) ? "Put it on the mat with [LMB] (Q/R turn it), then glue with empty hands"
                            : "Only decor, stones, plants and junk can be glued";
                    var pcs = Workshop.DecoPieces(world);
                    if (pcs.Count < 2) return "Decor Studio: arrange 2+ decorations or stones on the mat, then glue them into one";
                    return "Glue the " + pcs.Count + " pieces together";
                }
                default: return st.Prompt;
            }
        }

        static int SellPrice(PropRt held)
        {
            if (held.def.cat == ItemCat.Equipment) return held.broken ? Mathf.Max(5, held.def.price / 10) : held.def.price * 6 / 10;
            if (held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant) return Workshop.Value(held) / 2;
            if (held.def.model == PM.TableCase || Shelves.IsBox(held.def.model) || held.def.cat == ItemCat.Room) return held.def.price / 2;
            if (held.def.cat == ItemCat.Care) return Mathf.Max(1, Workshop.Value(held) / 2);
            if (ItemDB.IsBag(held.def.model)) return FishDB.Get(held.content).price * Mathf.Max(1, held.count) / 2;
            return 1;
        }

        /// <summary>Second prompt line in the town stores (price, level, what happens).</summary>
        string StoreInfo(Interact st)
        {
            switch (st.kind)
            {
                case IK.StoreItem:
                case IK.StoreFish: return TownView.BuyInfo(st.id);
                case IK.Radio:
                    return Radio.HasSong
                        ? "On air: " + Radio.Song.title + " by " + Radio.Song.artist + " · stations on your phone, [M] = off"
                        : "";
                case IK.RepairDesk: return "You have " + Meta.I.supplies[1] + ". Fix broken gear yourself at your shop's repair bench";
                case IK.TankCounter:
                    if (Meta.I.orderSpec != -1)
                        return "Building: " + ItemDB.CustomName(Meta.I.orderSpec) + " (" + Mathf.CeilToInt(World.I.OrderLeftNow)
                            + " s left)";
                    return "Pick the size, frame, stand and backdrop. Built while you wait";
            }
            return "";
        }

        void UseStation(Interact st, PropRt held)
        {
            switch (st.kind)
            {
                case IK.Lift:
                {
                    byte li = (byte)(st.id >> 2), lu = ParkView.LiftWant(st.id);
                    Cmd(w => w.B(TF.Cmd.Lift).B(li).B(lu));
                    Sfx.Play(SfxId.Click, 0.6f);
                    return;
                }
                case IK.Radio:
                    if (!Radio.On) Radio.On = true; else Radio.Send(Radio.CmdNext);
                    if (vm) vm.Kick(0.3f);
                    return;
                case IK.Computer: Phone.Open(); return;
                case IK.StoreItem:
                case IK.StoreFish:
                {
                    int sid = st.id;
                    Cmd(w => w.B(TF.Cmd.StoreBuy).I(sid));
                    if (vm) vm.Grab();
                    return;
                }
                case IK.TankCounter: TankBuilderUI.Open(); return;
                case IK.Shelf:
                    if (held != null && Workshop.Shelvable(held))
                    {
                        int hid = held.id, sh = st.id;
                        var at = aimPoint;
                        Cmd(w => w.B(TF.Cmd.Shelve).I(hid).I(sh).V(at));
                        if (vm) vm.Kick(0.3f);
                    }
                    else if (held == null)
                        HUD.Toast(st.id == 0 ? "Hold a clean, working item and press E to put it up for sale."
                            : "Hold something and press E to store it here.", ToastKind.Info);
                    return;
                case IK.Bench:
                    if (World.I.bench.prop >= 0 && World.I.props.ContainsKey(World.I.bench.prop))
                    {
                        if (held == null) StartBench();
                        else HUD.Toast("The bench is busy: put that down and finish the job on it first.", ToastKind.Info);
                    }
                    else if (held != null && held.def.cat == ItemCat.Equipment)
                    {
                        int hid = held.id;
                        Cmd(w => w.B(TF.Cmd.Bench).B(0).I(hid).F(0));
                        benchAutoT = 1.5f;
                        if (vm) vm.Kick(0.3f);
                    }
                    else HUD.Toast("Bring broken (or grubby) equipment here and press [E] to take it apart.", ToastKind.Info);
                    return;
            }
            byte k = (byte)st.kind;
            int id = st.id;
            Cmd(w => w.B(TF.Cmd.Interact).B(k).I(id));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What players ask for (`Cmd.*`): every command is checked here before anything happens, since a client may lie.</summary>
    public partial class World
    {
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
                case Cmd.Strokes: OnStrokes(from, r); break;
                case Cmd.Hold: OnHold(from, r); break;
                case Cmd.Place: OnPlace(from, r); break;
                case Cmd.Throw: OnThrow(from, r); break;
                case Cmd.Open: OnOpen(from, r); break;
                case Cmd.NetSwing: OnNetSwing(from, r); break;
                case Cmd.Bucket: BucketCmd(from, r); break;
                case Cmd.Mist: OnMist(r, np); break;
                case Cmd.Door: OnDoor(from, r, np); break;
                case Cmd.Dial: OnDial(from, r, np); break;
                case Cmd.Price: OnPrice(from, r); break;
                case Cmd.Vet: OnVet(from, r, np); break;
                case Cmd.Room: RoomCmd(from, r); break;
                case Cmd.Mop: MopCmd(from, r); break;
                case Cmd.Chest: ChestCmd(from, r); break;
                case Cmd.NetRelease: OnNetRelease(from, r); break;
                case Cmd.NetDrop: OnNetDrop(from, r); break;
                case Cmd.NetPocket: OnNetPocket(from, np); break;
                case Cmd.NetFromPocket: OnNetFromPocket(from); break;
                case Cmd.NetScoop: OnNetScoop(from, r, np); break;
                case Cmd.NetSlap: OnNetSlap(from, r, np); break;
                case Cmd.Water: OnWater(from, r, np); break;
                case Cmd.Murk: OnMurk(r); break;
                case Cmd.Unmount: OnUnmount(from, r); break;
                case Cmd.Install: OnInstall(from, r); break;
                case Cmd.Bench: BenchCmd(from, r); break;
                case Cmd.Tiny: TinyCmd(from, r); break;
                case Cmd.Interact: OnInteract(from, r); break;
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
                case Cmd.Shove: OnSpray(from, cmd, r, np); break;
                case Cmd.Scoop: OnScoop(from, r); break;
                case Cmd.Pour: OnPour(from, r); break;
                case Cmd.Backdrop: PutUpBackdrop(from, r.I(), r.I()); break;
                case Cmd.Unfold: OnUnfold(from, r); break;
                case Cmd.Fold: OnFold(from, r); break;
                case Cmd.TableTurn: OnTableTurn(r); break;
                case Cmd.Shelve: ShelveCmd(from, r); break;
                case Cmd.SetShelf: OnSetShelf(from, r); break;
                case Cmd.PackShelf: PackShelf(from, r.I()); break;
                case Cmd.CareUse: OnCareUse(from, r); break;
                case Cmd.Look:
                {
                    int part = r.B(), idx = r.B();
                    BuyLook(from, part, idx);
                    break;
                }
                case Cmd.Night: OnNight(r); break;
                case Cmd.Heist: HeistCmd(from, r); break;
                case Cmd.Unboard: OnUnboard(from, r); break;
                case Cmd.Poach: OnPoach(from, r); break;
                case Cmd.FishLine: OnFishLine(from, r); break;
                case Cmd.VanSeat:
                {
                    int seat = r.B();
                    VanBoard(from, seat);
                    break;
                }
                case Cmd.VanLeave: OnVanLeave(from, r); break;
                case Cmd.VanPose: OnVanPose(from, r); break;
                case Cmd.VanHonk: VanHonk(from); break;
                case Cmd.CartSeat: OnCartSeat(from, r); break;
                case Cmd.CartLeave: OnCartLeave(from, r); break;
                case Cmd.CartPose: OnCartPose(from, r); break;
                case Cmd.CartPut: OnCartPut(from, r); break;
                case Cmd.CartHonk: OnCartHonk(from); break;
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
                case Cmd.BayBuy: OnBayBuy(from, r); break;
                case Cmd.Perk: OnPerk(from, r); break;
                case Cmd.Stomp: OnStomp(from, r); break;
                case Cmd.NpcGag: OnNpcGag(from, r, np); break;
                case Cmd.HighFive: OnHighFive(r, np); break;
                case Cmd.AcceptJob:
                {
                    int idx = r.I();
                    AcceptJob(from, idx);
                    break;
                }
                case Cmd.Travel: OnTravel(from, r); break;
                case Cmd.Abandon: OnAbandon(); break;
                case Cmd.PayDebt: OnPayDebt(r); break;
                case Cmd.Chat: OnChat(r, np); break;
                case Cmd.BagRelease: OnBagRelease(from, r, np); break;
                case Cmd.Feed: OnFeed(from, r); break;
                case Cmd.DexClaim: OnDexClaim(from, r); break;
                case Cmd.Pet: OnPet(from, r, np); break;
                case Cmd.Nest: OnNest(from, r, np); break;
                case Cmd.DropAll: OnDropAll(from); break;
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
                case Cmd.RenameShop: OnRenameShop(r); break;
                case Cmd.PlaceTank: OnPlaceTank(from, r); break;
                case Cmd.SellTank: OnSellTank(from, r); break;
                case Cmd.NetCatch: OnNetCatch(from, r, np); break;
                case Cmd.HoseGrab: OnHoseGrab(from, r, np); break;
                case Cmd.HoseDrop: OnHoseDrop(from, r); break;
                default:
                    Debug.LogWarning("[TF] unknown cmd " + cmd);
                    return;
            }
        }

        void OnStrokes(ulong from, R r)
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
        }

        void OnHold(ulong from, R r)
        {
            int id = r.I();
            if (!props.TryGetValue(id, out var p) || p.holder != NoOne) return;
            if (HeldBy(from) != null) return;
            if (p.tank >= 0 && tanks.TryGetValue(p.tank, out var gt0) && gt0.v != null && gt0.v.Giant)
            {
                S_Toast("That's bigger than your van. It stays where it is.", ToastKind.Info, from);
                return;
            }
            if (HoseOf(from) >= 0)
            {
                S_Toast("Your hands are full of hose. [G] puts it back.", ToastKind.Info, from);
                return;
            }
            if (p.def.cat == ItemCat.Equipment && p.slot >= 0) return; // must unmount first
            if (p.def.model == PM.CleanTable || Shelves.IsShelf(p.def.model) || RoomItems.IsUp(p)) return; // fold it up first (hold F)
            if (BenchLocked(id))
            {
                S_Toast("It's in pieces! Put it back together first.", ToastKind.Info, from);
                return;
            }
            if (TinyOf(from) != null)
            {
                S_Toast("You're far too small to lift that!", ToastKind.Info, from);
                return;
            }
            if (RiderOf(id) != NoOne)
            {
                S_Toast("Someone tiny is driving that! Let them park first.", ToastKind.Info, from);
                return;
            }
            if (CarriedBy(from) != NoOne)
            {
                S_Toast("Your hands are full of tiny friend. [G] puts them down.", ToastKind.Info, from);
                return;
            }
            if (bench.prop == id) { bench = new BenchState(); SendBench(); }
            if (CaseOpen(p)) S_Case(p, p.count & ~1); // (nobody carries it open)
            if (Meta.I.fresh.Remove(p.def.id)) S_Meta();
            // lifted out: no longer afloat
            if (p.count == 1 && Rides.Floats(p.def.model))
            {
                E(Op.PropContent).I(p.id).I(p.content).I(0);
                Commit();
            }
            E(Op.PropHold).I(id).U(from);
            Commit();
            S_Sound(SfxId.Pick, p.T.position);
        }

        void OnPlace(ulong from, R r)
        {
            int id = r.I();
            var pos = r.V();
            var rot = r.Q();
            int tank = r.I();
            if (!props.TryGetValue(id, out var p) || p.holder != from) return;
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
        }

        void OnThrow(ulong from, R r)
        {
            int id = r.I();
            var pos = r.V();
            var vel = r.V();
            if (!props.TryGetValue(id, out var p) || p.holder != from) return;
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
        }

        void OnOpen(ulong from, R r)
        {
            int id = r.I();
            float yaw = r.F();
            if (!props.TryGetValue(id, out var p)) return;
            OpenPackage(from, p, yaw);
        }

        void OnNetSwing(ulong from, R r)
        {
            // where the swing started and its direction: only the hit counts
            r.V();
            r.V();
            int tankId = r.I();
            var hit = r.V();
            NetSwing(from, tankId, hit);
        }

        void OnMist(R r, NetPlayer np)
        {
            int tid = r.I();
            var at = r.V();
            MistCmd(np, tid, at);
        }

        void OnWater(ulong from, R r, NetPlayer np)
        {
            int tid = r.I();
            float delta = r.F();
            byte tb = r.B();
            // bit 7: spray from the pressure washer
            bool wash = (tb & 0x80) != 0;
            var type = (Water)(tb & 0x7f);
            NightNoise(3f, from);
            if (!tanks.TryGetValue(tid, out var t) || t.Pen) return; // (the tide does that)
            if (t.Dry || t.Land && wash)
            {
                if (delta <= 0) return;
                if (wash)
                {
                    MistCmd(np, tid, t.v.LocalToWorld(Vector3.up * t.v.WaterTopLocal), 0.7f);
                    return;
                }
                if (Time.time - t.climWarnAt > 6f)
                {
                    t.climWarnAt = Time.time;
                    S_Toast("That's a terrarium! It wants a drizzle, not a lake. Take the spray bottle.", ToastKind.Warn, from);
                }
                return;
            }
            delta = Mathf.Clamp(delta, -0.2f, 0.2f);
            if (delta > 0)
            {
                if (wash)
                {
                    // the pressure washer runs on tap water: a slow trickle, only from someone holding one near the tank
                    if (type != Water.Fresh || np == null || (ToolId)np.tool != ToolId.Washer || !Meta.I.HasTool(ToolId.Washer))
                        return;
                    if (t.v == null || Vector3.Distance(np.transform.position, t.v.transform.position) > 10f) return;
                    delta = Mathf.Min(delta, 0.006f);
                }
                // filling only comes out of the water trailer's hoses: you must be holding the right one
                else if (type != Water.Fresh && type != Water.Salt) return;
                else if (hoseHolder[type == Water.Salt ? 1 : 0] != from)
                {
                    S_Toast("Grab the " + (type == Water.Salt ? "SALT" : "FRESH") + " hose from the water trailer first!",
                        ToastKind.Warn, from);
                    return;
                }
                var into = t.Viv && type == Water.Salt ? Water.Brackish : type; // (a pool never gets saltier than a mangrove)
                if (t.level < 0.06f && into != t.Wet)
                {
                    if (type == Water.Salt)
                    {
                        if (Meta.I.supplies[0] <= 0)
                        {
                            S_Toast("You need Sea Salt Mix to make saltwater! (AquaMart > Supplies)", ToastKind.Warn, from);
                            return;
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
            if (t.level <= 0.01f) t.murk = 0;
        }

        void OnMurk(R r)
        {
            int tid = r.I();
            float delta = r.F();
            if (!tanks.TryGetValue(tid, out var t) || t.Dry) return;
            t.murk = Mathf.Clamp01(t.murk + Mathf.Clamp(delta, -0.1f, 0.1f));
        }

        void OnUnmount(ulong from, R r)
        {
            int id = r.I();
            if (!props.TryGetValue(id, out var p) || p.slot < 0 || HeldBy(from) != null) return;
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
        }

        void OnInstall(ulong from, R r)
        {
            int id = r.I(), tid = r.I();
            if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.cat != ItemCat.Equipment) return;
            if (!tanks.TryGetValue(tid, out var t)) return;
            int slot = (int)p.def.equip;
            if (t.Pen)
            {
                S_Toast("The sea brings air, warmth and clean water by itself. No gear needed out here.", ToastKind.Info, from);
                return;
            }
            if (p.def.pond && !t.v.spec.Pond)
            {
                S_Toast(p.def.name + " is outdoor gear for garden ponds: it doesn't fit a tank.", ToastKind.Warn, from);
                return;
            }
            if (!p.def.pond && t.v.spec.Pond)
            {
                S_Toast("That's aquarium gear: a pond needs weatherproof pond gear (Pond Box Filter, Pond Aerator).",
                    ToastKind.Warn, from);
                return;
            }
            if (p.def.land && !t.Land)
            {
                S_Toast(p.def.name + " is terrarium gear. In water it would be a very short, very bright idea.", ToastKind.Warn,
                    from);
                return;
            }
            if (!p.def.land && t.Land)
            {
                S_Toast("That's aquarium gear: a terrarium needs a heat lamp, a UV light and a misting system"
                    + (t.Viv ? ", and its pool a pool pump." : "."), ToastKind.Warn, from);
                return;
            }
            if (t.Dry && p.def.equip == EquipType.AirPump)
            {
                S_Toast("There's no pool in here. A pump without water just hums.", ToastKind.Warn, from);
                return;
            }
            if (EquipIn(t, p.def.equip) != null)
            {
                S_Toast("There is already a " + (t.Land ? LandGear(p.def.equip) : p.def.equip.ToString())
                    + " installed. Hold E on it to remove it.", ToastKind.Warn, from);
                return;
            }
            if (p.def.water != Water.None && p.def.water != t.type && t.level > 0.1f)
            {
                S_Toast(p.def.name + " only works in " + p.def.water + "water.", ToastKind.Warn, from);
                return;
            }
            E(Op.PropPlace).I(id).V(Vector3.zero).Q(Quaternion.identity).I(tid).I(slot);
            Commit();
            S_Sound(SfxId.Screw, t.v.transform.position);
            S_Fx(1, p.T.position, Vector3.up);
            if (p.broken) S_Toast("That one is broken... it won't work.", ToastKind.Warn, from);
            else S_Toast("Installed " + p.def.name + "!", ToastKind.Good, from);
            if (!p.broken && t.Land && p.def.equip == EquipType.Heater && !ClimateOk(t))
                S_Toast("Now turn the thermostat: the round dial at the top left of the glass. The needle belongs in the green.",
                    ToastKind.Info, from);
        }

        void OnInteract(ulong from, R r)
        {
            byte kind = r.B();
            int id = r.I();
            InteractStation(from, (IK)kind, id);
        }

        void OnSpray(ulong from, byte cmd, R r, NetPlayer np)
        {
            NightNoise(12f, from);
            ulong target = r.U();
            float power = Mathf.Clamp(r.F(), 0.2f, 2f);
            var victim = NetPlayer.Get(target);
            if (victim == null || np == null || target == from) return;
            float range = cmd == Cmd.Shove ? 2.2f : 7f;
            if (Vector3.Distance(victim.transform.position, np.transform.position) > range) return;
            if (lastGag.TryGetValue(target, out var lt) && Time.time - lt < (cmd == Cmd.Shove ? 0.6f : 0.35f)) return;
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
        }

        /// <summary>Strokes of the broom until the dustpan is full, and dustpans in the floor of a tank.</summary>
        const int SweepsPerPan = 5, PansPerTank = 3;

        void OnScoop(ulong from, R r)
        {
            int tid = r.I();
            if (!tanks.TryGetValue(tid, out var t) || t.v == null) return;
            string why = GravelBlock(from, t);
            if (why != null) { S_Toast(why, ToastKind.Warn, from); return; }
            if (t.gravelOut >= 1f) return;
            // it is swept onto a dustpan, and that has to be emptied
            var pan = HeldBy(from);
            if (pan != null && pan.def.id != ItemDB.Dustpan || HoseOf(from) >= 0 || TinyOf(from) != null
                || CarriedBy(from) != NoOne) return;
            int sub = t.v.spec.substrate & 63;
            if (pan != null && pan.count >= 100)
            {
                S_Toast("The dustpan is full: empty it into the trash can.", ToastKind.Warn, from);
                return;
            }
            if (pan == null) pan = S_SpawnProp(ItemDB.Dustpan, ChestOf(from, t.v.transform.position), Quaternion.identity, false, -1, -1,
                0, 0,
                sub, 0, from);
            int load = Mathf.Min(100, pan.count + 100 / SweepsPerPan);
            E(Op.PropContent).I(pan.id).I(sub).I(load);
            t.gravelOut = Mathf.Min(1f, t.gravelOut + 1f / (SweepsPerPan * PansPerTank));
            if (t.gravelOut >= 0.995f)
            {
                t.gravelOut = 1f;
                S_Toast("That was the last of it! Dustpan to the trash can, then put in the new floor.", ToastKind.Good, from);
            }
            else if (load >= 100) S_Toast("Dustpan full! Off to the trash can with it.", ToastKind.Info, from);
            S_Gravel(t, t.gravelOut >= 1f ? sub | 64 : sub);
            S_Sound(SfxId.Gravel, t.v.transform.position);
        }

        void OnPour(ulong from, R r)
        {
            int id = r.I(), tid = r.I();
            if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.substrate < 0) return;
            if (!tanks.TryGetValue(tid, out var t) || t.v == null || t.v.spec.Pond) return;
            var pnp = NetPlayer.Get(from);
            if (pnp == null
                || Vector3.Distance(pnp.transform.position,
                    t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f + 2.5f)
                return;
            if (FloorArt.IsLand(p.def.substrate) != t.Land)
            {
                S_Toast(t.Land ? "That's aquarium gravel. A terrarium wants soil, sand or moss (AquaMart > Setup)."
                    : "That's a terrarium floor. In water it turns into soup.", ToastKind.Warn, from);
                return;
            }
            if (t.gravelOut < 0.99f)
            {
                S_Toast("Sweep the old floor out first: drain the tank, then hold [E] on the floor with empty hands.",
                    ToastKind.Warn, from);
                return;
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
        }

        void OnUnfold(ulong from, R r)
        {
            int id = r.I();
            var pos = r.V();
            float yaw = r.F();
            if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.model != PM.TableCase) return;
            var np2 = NetPlayer.Get(from);
            if (np2 == null || Vector3.Distance(Flat(np2.transform.position), Flat(pos)) > 3.2f) return;
            // room for it: nothing solid where the table and its lid go
            var rot = Quaternion.Euler(0, yaw, 0);
            if (Physics.CheckBox(pos + rot * new Vector3(0, 0.75f, 0.03f), new Vector3(0.5f, 0.6f, 0.3f), rot, Layers.World,
                QueryTriggerInteraction.Ignore))
            {
                S_Toast("Not enough room here: the table needs about a metre of floor.", ToastKind.Warn, from);
                return;
            }
            S_RemoveProp(p);
            S_SpawnProp(ItemDB.CleanTable, pos, rot);
            S_Toast("Ta-da! Put a dirty ornament on the turntable, then work at the table with E.", ToastKind.Good, from);
        }

        void OnFold(ulong from, R r)
        {
            int id = r.I();
            if (!props.TryGetValue(id, out var p) || p.def.model != PM.CleanTable || p.holder != NoOne) return;
            if (HeldBy(from) != null) return;
            if (Workshop.TableItem(this, p) != null)
            {
                S_Toast("Take the " + Workshop.Name(Workshop.TableItem(this, p)) + " off the table first.", ToastKind.Warn,
                    from);
                return;
            }
            var at = p.T.position;
            var rot = p.T.rotation;
            S_RemoveProp(p);
            S_SpawnProp(ItemDB.TableCase, at, rot);
            S_Sound(SfxId.Close, at);
            S_Fx(5, at + Vector3.up * 0.3f, Vector3.up);
        }

        void OnTableTurn(R r)
        {
            // the worker turned the object in the gimbal: everyone sees the new pose
            int id = r.I();
            var pos = r.V();
            var rot = r.Q();
            if (!props.TryGetValue(id, out var p) || p.holder != NoOne) return;
            var table = Workshop.TableOf(this, p);
            if (table == null || Vector3.Distance(pos, p.T.position) > 0.6f) return;
            E(Op.PropPlace).I(id).V(pos).Q(rot).I(-1).I(-1);
            Commit();
        }

        void OnSetShelf(ulong from, R r)
        {
            int id = r.I();
            var pos = r.V();
            float yaw = r.F();
            SetShelf(from, id, pos, yaw);
        }

        void OnCareUse(ulong from, R r)
        {
            int id = r.I(), tid = r.I();
            var at = r.V();
            UseCare(from, id, tid, at);
        }

        void OnNight(R r)
        {
            int kind = r.B();
            if (locId != 0 || Meta.I.job != null || Meta.I.Level < 3 || kind < 1 || kind > 2) return;
            Meta.I.job = Jobs.MakeNight(kind, Meta.I.day);
            Meta.I.active = -1;
            S_Meta();
            BeginTrip();
        }

        void OnUnboard(ulong from, R r)
        {
            var pos = r.V();
            float yaw = r.F();
            UnboardBoat(from, pos, yaw);
        }

        void OnPoach(ulong from, R r)
        {
            int spot = r.I();
            byte tier = r.B(), good = r.B();
            Poach(from, spot, tier, good);
        }

        void OnFishLine(ulong from, R r)
        {
            byte st = r.B();
            var bp = r.V();
            if (locId == Jobs.LakeLoc && night.BoatOf(from) >= 0 || st == 0)
            {
                E(Op.Night).B(6).U(from).B(st).V(bp);
                Commit();
            }
        }

        void OnVanLeave(ulong from, R r)
        {
            var pos = r.V();
            float yaw = r.F(), tyaw = r.F();
            VanLeave(from, pos, yaw, tyaw);
        }

        void OnVanPose(ulong from, R r)
        {
            var pos = r.V();
            float yaw = r.F(), tyaw = r.F();
            VanPose(from, pos, yaw, tyaw);
        }

        void OnBayBuy(ulong from, R r)
        {
            int idx = r.I();
            var today = FishBay.Today(Meta.I.day);
            if (idx < 0 || idx >= today.Count || FishBay.Bought(Meta.I, idx))
            {
                S_Toast("Sorry, that listing has ended.", ToastKind.Info, from);
                return;
            }
            var l = today[idx];
            if (Meta.I.money < l.price) { S_Toast("Not enough money!", ToastKind.Bad, from); return; }
            Meta.I.money -= l.price;
            S_Stat(Stat.Spent, l.price);
            if (Meta.I.bayDay != Meta.I.day) { Meta.I.bayDay = Meta.I.day; Meta.I.bayBought = 0; }
            Meta.I.bayBought |= 1 << idx;
            BayDeliver(l);
            S_Toast("FishBay: you bought \"" + l.title + "\" for $" + l.price
                + (locId == 0 ? ". It's on the delivery pad!" : ". It'll be at your shop."), ToastKind.Money);
            S_Meta();
        }

        void OnPerk(ulong from, R r)
        {
            var p = (TF.Perk)r.B();
            if ((int)p >= (int)TF.Perk.Count) return;
            var d = Perks.Get(p);
            int rank = Meta.I.Rank(p);
            if (rank >= d.max || Meta.I.PerkPoints <= 0) return;
            if (Meta.I.Level < Perks.LevelFor(d, rank))
            {
                S_Toast(d.name + " rank " + (rank + 1) + " needs level " + Perks.LevelFor(d, rank) + ".", ToastKind.Warn, from);
                return;
            }
            Meta.I.perks[(int)p]++;
            S_Toast("Perk: " + d.name + (d.max > 1 ? " rank " + (rank + 1) : "") + "!", ToastKind.Good);
            S_Sound(SfxId.LevelUp, NetPlayer.Get(from) != null ? NetPlayer.Get(from).transform.position : Vector3.zero);
            S_Meta();
        }

        void OnStomp(ulong from, R r)
        {
            NightNoise(8f, from);
            // a player standing in a tank put a foot down: a fish near that foot may not make it
            int tid = r.I();
            var foot = r.V();
            var sp = NetPlayer.Get(from);
            if (sp == null || !tanks.TryGetValue(tid, out var t) || t.level < 0.05f) return;
            var lp = t.v.WorldToLocal(sp.transform.position);
            var inner = t.v.spec.size * 0.5f;
            if (Mathf.Abs(lp.x) > inner.x + 0.1f || Mathf.Abs(lp.z) > inner.z + 0.1f
                || lp.y > t.v.glassBottom + t.v.spec.size.y + 0.3f)
                return; // not actually in there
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
            if (hit == null) return;
            S_Fx(0, t.v.LocalToWorld(hit.a.pos), Vector3.up);
            S_Sound(SfxId.Squish, t.v.LocalToWorld(hit.a.pos));
            KillFish(hit, "stepped on by " + sp.PlayerName);
            S_Stat(Stat.Squashed);
        }

        void OnNpcGag(ulong from, R r, NetPlayer np)
        {
            int nid = r.I();
            var kind = (NpcHit)r.B();
            if (np == null || !npcs.TryGetValue(nid, out var nv) || nv == null) return;
            float range = kind == NpcHit.Shove ? 2.4f : kind == NpcHit.FishSlap ? 2.8f : 8f;
            if (kind == NpcHit.Bonk) return; // only the server's own flight check makes bonks
            if (kind == NpcHit.FishSlap && CountFish(FC.Net, (int)from) == 0) return;
            if (Vector3.Distance(nv.transform.position, np.transform.position) > range) return;
            var dir = nv.transform.position - np.transform.position;
            dir.y = 0;
            S_NpcHit(nv, kind, dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward, null);
            if (kind == NpcHit.FishSlap)
            {
                S_Fx(8, nv.transform.position + Vector3.up * 1.5f, dir.normalized);
                S_Stat(Stat.Slaps);
                S_Meta();
            }
        }

        void OnHighFive(R r, NetPlayer np)
        {
            // both may ask at the same moment: one clap (whoever is in one already is busy)
            var o = NetPlayer.Get(r.U());
            if (o == null || np == null || o == np || np.fiveT >= 0f || o.fiveT >= 0f || !HighFive.Reach(np, o, 1.2f)
                || !HighFive.Can(np) || !HighFive.Can(o))
                return;
            E(Op.HighFive).U(np.OwnerClientId).U(o.OwnerClientId);
            Commit();
            S_Toast(np.PlayerName + " high-fived " + o.PlayerName + "!", ToastKind.Good);
            S_Stat(Stat.HighFives);
            S_Meta();
        }

        void OnTravel(ulong from, R r)
        {
            int where = r.I();
            if (where == 0 && locId != 0 && Meta.I.job != null)
            {
                if (MayLeaveJob(from)) BeginTrip();
                return;
            }
            if (where == 1 && locId == 0 && Meta.I.job != null) { BeginTrip(); return; }
        }

        void OnAbandon()
        {
            if (Meta.I.job == null) return;
            Meta.I.job = null;
            Meta.I.active = -1;
            Meta.I.AddMsg("Dispatch", "Job cancelled. The client is not thrilled.");
            S_Toast("Job cancelled.", ToastKind.Warn);
            S_Meta();
            if (locId != 0) TravelHome();
        }

        void OnPayDebt(R r)
        {
            int amt = Mathf.Min(r.I(), Meta.I.money, Meta.I.debt);
            if (amt <= 0) return;
            Meta.I.money -= amt;
            Meta.I.debt -= amt;
            S_Toast("Paid $" + amt + " to AquaCorp. Remaining debt: $" + Meta.I.debt, ToastKind.Money);
            Story.OnDebtPaid();
            S_Meta();
        }

        void OnChat(R r, NetPlayer np)
        {
            string txt = r.Str();
            if (txt.Length > 120) txt = txt.Substring(0, 120);
            txt = txt.Replace("<", "‹").Replace(">", "›");
            E(Op.Chat).Str(np != null ? np.PlayerName : "?").Str(txt).I(np != null ? np.CharId : 0);
        }

        void OnBagRelease(ulong from, R r, NetPlayer np)
        {
            int id = r.I(), tid = r.I();
            if (!props.TryGetValue(id, out var p) || p.holder != from || !ItemDB.IsBag(p.def.model)) return;
            if (!tanks.TryGetValue(tid, out var t)) return;
            if (FishDB.Get(p.content).critter != null)
            {
                var cs = FishDB.Get(p.content);
                string no = Refuses(cs, t);
                if (no != null) { S_Toast(no, ToastKind.Warn, from); return; }
                var near = np != null ? t.v.WorldToLocal(np.AimPoint) : Vector3.zero;
                int cn = Mathf.Max(1, p.count);
                byte young = YoungIn(p);
                S_RemoveProp(p);
                for (int i = 0; i < cn; i++)
                    MarkSetupFish(S_SpawnFish(cs.id, FC.Tank, tid, DropSpot(t, cs, near), 0, false, false, false, false, young));
                S_SplashIn(t);
                S_Sound(SfxId.Clack, t.v.transform.position);
                ClimateHint(t, cs, from);
                CompanyHint(t, cs, from);
                return;
            }
            if (t.Land && Refuses(FishDB.Get(p.content), t) is string nope)
            {
                S_Toast(nope, ToastKind.Warn, from);
                return;
            }
            if (t.level < 0.4f) { S_Toast("Fill the tank with water first!", ToastKind.Warn, from); return; }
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
        }

        void OnFeed(ulong from, R r)
        {
            int tid = r.I();
            if (!tanks.TryGetValue(tid, out var t)) return;
            var at = r.V();
            if (!CanFeed(t)) return; // still busy with the last tin
            if (t.Land && !FishOnly(t))
            {
                if (Meta.I.supplies[3] <= 0)
                {
                    S_Toast("No critter food. Order Critter Mix in AquaMart (Supplies).", ToastKind.Info, from);
                    return;
                }
                Meta.I.supplies[3]--;
                S_Meta();
                Meal(t, at, from, 0.3f);
                S_Toast("Dinner is served. Some of it is still walking.", ToastKind.Good, from);
                return;
            }
            if (Meta.I.supplies[2] <= 0)
            {
                S_Toast("No fish food. Order Fish Food Deluxe in AquaMart.", ToastKind.Info, from);
                return;
            }
            Meta.I.supplies[2]--;
            S_Meta();
            Meal(t, at, from, 0.3f);
            S_Toast("Fed the fish. They look delighted.", ToastKind.Good, from);
        }

        void OnDropAll(ulong from)
        {
            NightNoise(5f, from);
            var held = HeldBy(from);
            if (held != null)
            {
                var pos = SafeGround(held.T.position, ChestOf(from, held.T.position));
                E(Op.PropPlace).I(held.id).V(pos).Q(Quaternion.Euler(0, held.T.eulerAngles.y, 0)).I(-1).I(-1);
                Commit();
            }
        }

        void OnRenameShop(R r)
        {
            string n = NetBoot.Sanitize(r.Str());
            Meta.I.shopName = n;
            S_Meta();
        }

        void OnPlaceTank(ulong from, R r)
        {
            int tid = r.I();
            var pos = r.V();
            float yaw = r.F();
            MoveTankCmd(from, tid, pos, yaw);
        }

        void OnSellTank(ulong from, R r)
        {
            int tid = r.I();
            if (locId != 0 || !tanks.TryGetValue(tid, out var t) || !t.Display) return;
            if (CountFish(FC.Tank, tid) > 0)
            {
                S_Toast("Take the fish out first!", ToastKind.Warn, from);
                return;
            }
            foreach (var p in new List<PropRt>(props.Values)) if (p.tank == tid) S_RemoveProp(p);
            int value = (int)(t.v.spec.size.x * 120) + BackArt.Get(t.v.spec.background).price * 2 / 5;
            E(Op.TankRemove).I(tid);
            Commit();
            S_Stat(Stat.TanksSold);
            Money(value, "Sold a tank");
        }

        void OnHoseGrab(ulong from, R r, NetPlayer np)
        {
            int idx = r.B();
            if (idx < 0 || idx >= hoseHolder.Length || np == null || info == null || info.hoseReels == null) return;
            if (TinyOf(from) != null || CarriedBy(from) != NoOne) return;
            if (hoseHolder[idx] != NoOne && hoseHolder[idx] != from)
            {
                S_Toast(NetPlayer.Get(hoseHolder[idx]) != null ? NetPlayer.Get(hoseHolder[idx]).PlayerName + " has that hose."
                    : "Someone has that hose.", ToastKind.Info, from);
                return;
            }
            if (HeldBy(from) != null)
            {
                S_Toast("Put down what you're holding first.", ToastKind.Info, from);
                return;
            }
            if (CartSeatOf(from) >= 0) return;
            if (vanSeat[0] != NoOne || VanSeatOf(from) >= 0)
            {
                S_Toast("Not while the van is on the move!", ToastKind.Info, from);
                return;
            }
            var reel = root.TransformPoint(info.hoseReels[idx]);
            var flat = np.transform.position - reel;
            flat.y = 0;
            if (flat.magnitude > 4.5f) return;
            for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] == from && i != idx) E(Op.Hose).B((byte)i).U(NoOne);
            E(Op.Hose).B((byte)idx).U(from);
            Commit();
            S_Sound(SfxId.Pick, reel);
        }

        void OnHoseDrop(ulong from, R r)
        {
            int idx = r.B();
            if (idx < 0 || idx >= hoseHolder.Length || hoseHolder[idx] != from) return;
            E(Op.Hose).B((byte)idx).U(NoOne);
            Commit();
            if (info != null && info.hoseReels != null) S_Sound(SfxId.Reel, root.TransformPoint(info.hoseReels[idx]));
        }

        public PropRt HeldBy(ulong who)
        {
            foreach (var p in props.Values) if (p.holder == who) return p;
            return null;
        }

        /// <summary>How many fish fit in the net (the client's counter uses the same number).</summary>
        public static int NetCapacity() => Meta.I.ToolTier(ToolId.Net) >= 2 ? 6 : 3;
        /// <summary>Room for this one: animals sit in the glove one at a time.</summary>
        bool NetFull(ulong who, FishSpecies s) => CountFish(FC.Net, (int)who) >= (s.critter != null ? 1 : NetCapacity());
        static string FullText(FishSpecies s) => s.critter != null ? "One at a time! [E] at a terrarium or the carrier lets it go."
            : "Net is full!  [E] put them in a bucket or tank   [F] pocket";

        Vector3 ToLocalRoot(Vector3 world) => root.InverseTransformPoint(world);
    }
}

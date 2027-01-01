using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Empty hands: pick up, put down, use, tease the customer, high five.</summary>
    public partial class PlayerTools
    {
        // ================================================================== HANDS
        bool HandsUpdate(PropRt held, in Aim aim, float dt, bool reelHandled)
        {
            var world = World.I;
            if (moveTank >= 0 && MoveUpdate(held)) return false;
            if (held == null)
            {
                if (HatchDial(dt)) return true;
                if (DialUpdate(dt)) return dialTank != null;
                EmptyHands(aim, dt, reelHandled, world);
                DoorOffer();
                return false;
            }

            // ---- holding something
            if (Inspecting) return InspectUpdate(held, dt);
            if (ShelfBoxUpdate(held) || RoomUpdate(held)) { targetName = held.def.name; return false; }
            if (!reelHandled && RemedyUpdate(held, aim, world))
            {
                targetName = held.def.name;
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                return false;
            }
            targetName = (held.def.id == ItemDB.CustomTank ? ItemDB.CustomName(held.content) : Workshop.Name(held))
                + (held.broken ? " (BROKEN)" : "");
            if (In.Down(Key.Q)) np.holdYaw -= 45;
            if (In.Down(Key.R)) np.holdYaw += 45;
            if (In.Key(Key.Q)) np.holdYaw -= 90 * dt;
            if (In.Key(Key.R)) np.holdYaw += 90 * dt;
            string extra = "";
            bool isPackage = held.def.model == PM.Package || held.def.model == PM.TankBox;
            if (isPackage) extra = "[F] Open   ";
            if (held.def.model == PM.TableCase) extra = "[F] Unfold the cleaning table here   ";
            if (held.def.model == PM.EggNest) extra = "They belong into an incubator   ";
            int bucketPct = held.def.model == PM.Bucket ? World.BucketPct(held)
                : 0, bucketFish = held.def.model == PM.Bucket ? world.CountFish(FC.Bucket, held.id) : 0;
            LookIntoBucket(held, world, bucketPct, bucketFish, ref extra);
            if (CanInspect(held))
            {
                extra = "[F] Clean it in your hands   ";
                if (In.Down(Key.F)) { StartInspect(held); return false; }
            }
            if (held.def.id == ItemDB.Dustpan && aimTank != null && !reelHandled && aimStation == null && GravelScoopable(aimTank))
            {
                ScoopGravel(dt);
                if (engaged)
                {
                    if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                    return true;
                }
            }
            // context actions with E
            PropRt aimTable = aimProp != null && aimProp.def.model == PM.CleanTable ? aimProp
                : aimProp != null ? Workshop.TableOf(world, aimProp)
                : null;
            if (reelHandled) { }
            else if (aimTable != null) ClampOnTable(held, world, aimTable);
            else if (held.def.model == PM.EggNest && aimProp != null && aimProp.def.model == PM.Incubator) EggsToIncubator(held);
            else if (StockUpdate(held) || CareAtTank(held)) { }
            else if (aimStation != null && HeistAim(dt, true)) { }
            else if (aimStation != null && aimStation.kind == IK.Cart)
            {
                LoadCart(held, aim);
                return false;
            }
            else if (aimStation != null)
            {
                prompt = "[E] " + StationPrompt(aimStation, held);
                if (In.Down(Key.E)) UseStation(aimStation, held);
                if (aimStation.kind == IK.StoreItem || aimStation.kind == IK.StoreFish || aimStation.kind == IK.RepairDesk
                    || aimStation.kind == IK.Radio)
                    prompt2 = StoreInfo(aimStation);
            }
            else if (aimTank != null && held.def.cat == ItemCat.Equipment) InstallGear(held);
            else if (aimTank != null && held.def.substrate >= 0 && !aimTank.v.spec.Pond) PourFloor(held);
            else if (aimTank != null && held.def.backdrop >= 0 && !aimTank.v.spec.Pond)
            {
                PutUpBackdrop(held, world, ref extra);
            }
            else if (aimTank != null && held.def.model == PM.TCarrier) CarrierAtTank(held);
            else if (aimTank != null && ItemDB.IsBag(held.def.model)) ReleaseBag(held);
            else if (aimTank != null && held.def.model == PM.Bucket) BucketAtTank(held, bucketPct, bucketFish);
            OpenOrTip(held, aim, world, isPackage, bucketPct, bucketFish, aimTable);
            PlaceHeld(held, aim, world, extra);
            return false;
        }

        /// <summary>Nothing in hand: what you look at decides what [E] and [F] do.</summary>
        void EmptyHands(in Aim aim, float dt, bool reelHandled, World world)
        {
            if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            if (aimTank != null && aimTank.Land && Time.time > whiffAt) ShowDroppings(world, aimTank);
            if (aimProp != null && aimProp.holder == World.NoOne && aimProp.def.model == PM.CleanTable)
            {
                LookAtTable(dt, world);
                return;
            }
            if (aimProp != null && aimProp.holder == World.NoOne && (ShelfHands(dt) || RoomHands(dt))) return;
            if (aimProp != null && aimProp.holder == World.NoOne && Workshop.TableOf(world, aimProp) is PropRt onTable)
            {
                targetName = Workshop.Name(aimProp);
                prompt = "[E] Work on it at the cleaning table";
                prompt2 = "[F] Take it off the table";
                if (In.Down(Key.E)) { StartTable(onTable, aimProp); return; }
                if (In.Down(Key.F))
                {
                    int id = aimProp.id;
                    Cmd(w => w.B(TF.Cmd.Hold).I(id));
                    Sfx.Play(SfxId.Pick, 0.5f);
                    if (vm) vm.Grab();
                }
                return;
            }
            if (aimProp != null && aimProp.holder == World.NoOne && aimProp.def.model == PM.VetCase)
            {
                LookAtCase(aim);
                return;
            }
            if (aimProp != null && aimProp.holder == World.NoOne && aimProp.def.model == PM.Incubator)
            {
                LookAtIncubator(dt, world);
                return;
            }
            if (aimProp != null && aimProp.tank >= 0 && aimTank != null && Examine(dt, world, aimTank))
            {
                // (a leaf in the way doesn't keep the doctor from the patients)
                targetName = TankWord(aimTank);
                return;
            }
            if (aimProp != null && aimProp.holder == World.NoOne)
            {
                LookAtThing(dt, world);
                return;
            }
            holdProgress = 0;
            if (reelHandled) return;
            if (aimStation != null && HeistAim(dt, false)) return;
            if (aimStation != null)
            {
                LookAtStation();
                if (aimNpc != null && world.shy is ShyRt shy && shy.npc == aimNpc.id && shy.here && shy.state < 2)
                    prompt2 = "Dreams of " + Shy.Names[(int)shy.want] + ": hold a calm one out to them with the Grabby Glove";
                return;
            }
            if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = "[RMB] Shove   [H] High five";
                if (In.RMBDown && gagCd <= 0)
                {
                    gagCd = 0.6f;
                    ulong id = aimPlayer.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.Shove).U(id).F(1));
                }
                return;
            }
            if (aimTank != null && GravelScoopable(aimTank))
            {
                ScoopGravel(dt);
                return;
            }
            if (aimTank != null) LookAtTank(dt, world);
            else moveHoldT = 0;
        }

        float whiffAt;

        /// <summary>Droppings are small and brown, and so is the floor: they smell visibly while you look for them.</summary>
        void ShowDroppings(World world, TankRt t)
        {
            whiffAt = Time.time + 0.32f;
            foreach (var p in world.props.Values)
            {
                if (p.tank != t.id || !ItemDB.IsJunk(p.def.id)) continue;
                var b = p.v.col.bounds;
                Fx.Whiff(b.center + Vector3.up * b.extents.y);
            }
        }

        /// <summary>Where the thing in your hand would stand (ignores glass, so it can go into a tank), and putting it there or throwing
        /// it.</summary>
        void PlaceHeld(PropRt held, in Aim aim, World world, string extra)
        {
            // placement target (ignores glass so you can place inside tanks)
            bool canPlace = false;
            Vector3 pp = Vector3.zero;
            int ptank = -1;
            if (aim.hitN && aim.hn.normal.y > 0.55f && aim.hn.distance < 3.2f)
            {
                var col = aim.hn.collider;
                var t = world.TankOf(col);
                var pr = world.PropAt(col);
                if (pr != null && pr.tank >= 0) ptank = pr.tank;
                else if (t != null && col == t.v.substrateCol) ptank = t.id;
                if (pr != held) { canPlace = true; pp = aim.hn.point; }
                if (ptank < 0 && t != null && col != t.v.substrateCol) canPlace = false; // no placing on tank frames
            }
            var prot = Quaternion.Euler(0, np.yaw + np.holdYaw + Carry.Turn(held), 0);
            // the decorate view: a decoration aimed into a tank floats there, the glass fades, the view zooms in
            TankRt dtank = null;
            bool onBed = aim.hitN && ptank >= 0 && world.tanks.TryGetValue(ptank, out var bedTank)
                && aim.hn.collider == bedTank.v.substrateCol;
            if (!onBed && aimStation == null
                && ScapeBed(held, ptank >= 0 && world.tanks.TryGetValue(ptank, out var scTank) ? scTank : aimTank, ref pp))
            {
                onBed = canPlace = true;
                if (ptank < 0) ptank = aimTank.id;
            }
            bool deco = canPlace && ptank >= 0 && Decorates(held) && aimStation == null && world.tanks.TryGetValue(ptank, out dtank);
            DecorateAim(deco, dtank, deco && onBed, held, ref pp, ref prot);
            if (world.locId == 0 && In.Down(Key.V))
            {
                GridOn = !GridOn;
                HUD.Toast(GridOn ? "Floor grid on [V]" : "Floor grid off [V]", ToastKind.Info);
            }
            bool snapped = canPlace && ptank < 0 && GridSnap(ref pp, ref prot, aim.hn);
            marker.gameObject.SetActive(canPlace && !deco);
            if (canPlace)
            {
                marker.position = pp + Vector3.up * 0.01f;
                marker.rotation = snapped ? prot : Quaternion.identity;
            }
            if (deco)
            {
                prompt = decoSnap ? "[LMB] Fits like it grew there" : "[LMB] Set it down here";
                if (!decoSnap && decoSet >= 0)
                    extra = Scapes.PartText(held.def.model) + (Scapes.Partner(world, dtank, held) ? ": hold it next to its neighbour" : "")
                        + "   " + extra;
                prompt2 = extra + "[Q/R] or [Scroll] Turn it   [G] Drop";
            }
            else
            {
                if (string.IsNullOrEmpty(prompt)) prompt = canPlace
                    ? (ptank >= 0 ? "[LMB] Place in tank" : snapped ? "[LMB] Place (on the grid)" : "[LMB] Place")
                    : "";
                prompt2 = extra + "[RMB] Throw   [Q/R] Rotate   [G] Drop" + (world.locId == 0
                    ? (GridOn ? "   [V] Grid off" : "   [V] Grid on")
                    : "");
            }
            if (In.LMBDown && canPlace)
            {
                int id = held.id;
                Cmd(w => w.B(TF.Cmd.Place).I(id).V(pp).Q(prot).I(ptank));
            }
            else if (In.RMBDown && !deco)
            {
                int id = held.id;
                var cam = PlayerController.Cam.transform;
                var v = cam.forward * 8.5f + Vector3.up * 1.5f;
                var from = held.T.position;
                Cmd(w => w.B(TF.Cmd.Throw).I(id).V(from).V(v));
                if (vm) vm.Kick(0.6f);
            }
        }

        /// <summary>Empty hands at the cleaning table: work on what is clamped in, take it off, fold the table up.</summary>
        void LookAtTable(float dt, World world)
        {
            var onIt = Workshop.TableItem(world, aimProp);
            targetName = "Cleaning table";
            if (onIt != null)
            {
                prompt = "[E] Work on the " + Workshop.Name(onIt) + " at the table";
                prompt2 = Mathf.RoundToInt((onIt.v.dirt != null ? onIt.v.dirt.Clean01 : 1f) * 100) + "% clean   [F] Take it off";
                if (In.Down(Key.E)) { StartTable(aimProp, onIt); return; }
                if (In.Down(Key.F))
                {
                    int id = onIt.id;
                    Cmd(w => w.B(TF.Cmd.Hold).I(id));
                    Sfx.Play(SfxId.Pick, 0.5f);
                }
                eHold = 0;
                holdProgress = 0;
            }
            else
            {
                prompt = "Hold a dirty ornament and press E to clamp it in";
                prompt2 = "[Hold F] Fold it back into its suitcase";
                if (In.Key(Key.F))
                {
                    if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                    eHold += dt;
                    holdProgress = eHold / 0.7f;
                    if (eHold >= 0.7f)
                    {
                        int id = aimProp.id;
                        Cmd(w => w.B(TF.Cmd.Fold).I(id));
                        eHold = -99;
                    }
                }
                else { eHold = 0; holdProgress = 0; }
            }
        }

        /// <summary>Empty hands, something lies or stands there: pick it up, unscrew it, open its lid.</summary>
        void LookAtThing(float dt, World world)
        {
            targetName = Workshop.Name(aimProp) + (aimProp.broken ? " (BROKEN)" : "");
            int shelfSlot = Workshop.ShelfSlotOf(aimProp);
            if (aimProp.def.cat == ItemCat.Care)
                prompt2 = Shelves.Units(aimProp) + "/" + aimProp.def.units + " left"
                    + (Shelves.SlotAt(world, shelfSlot, out var cs) && cs.sale
                        ? ", on sale for $" + Workshop.ShelfPrice(aimProp) + " a piece" + PriceKey(0, aimProp.id, aimProp.mark)
                        : "");
            else if (Shelves.SlotAt(world, shelfSlot, out var gs) && gs.sale)
            {
                int sp = Workshop.ShelfPrice(aimProp);
                prompt2 = sp > 0 ? "On sale: $" + sp + (sp < Workshop.Value(aimProp) ? " (cleaner = pricier)" : "")
                        + PriceKey(0, aimProp.id, aimProp.mark)
                    : aimProp.broken ? "Broken: nobody will buy it"
                    : "Not for sale";
            }
            if (aimProp.slot >= 0)
            {
                prompt = "[Hold E] Remove " + aimProp.def.name;
                if (In.Key(Key.E))
                {
                    if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                    eHold += dt;
                    holdProgress = eHold / 0.6f;
                    if (eHold >= 0.6f)
                    {
                        int id = aimProp.id;
                        Cmd(w => w.B(TF.Cmd.Unmount).I(id));
                        eHold = -99;
                    }
                }
                else { eHold = 0; holdProgress = 0; }
            }
            else
            {
                prompt = "[E] Pick up " + Workshop.Name(aimProp);
                if (aimProp.def.model == PM.Bucket)
                {
                    int bp = World.BucketPct(aimProp), bf = world.CountFish(FC.Bucket, aimProp.id);
                    prompt2 = (bp < 2 ? "Empty: scoop water from a tank or spray it with a trailer hose"
                        : bp + "% " + World.BucketType(aimProp).ToString().ToLower() + " water")
                        + (bf > 0 ? ", " + bf + " fish inside" : "");
                }
                if (aimProp.def.model == PM.TCarrier) prompt2 = CarrierText(aimProp);
                if (aimProp.def.model == PM.EggNest) prompt2 = "They need an incubator (AquaMart: Setup, Terrarium)";
                if (aimProp.def.id == ItemDB.CustomTank) prompt2 = "Contains: " + ItemDB.CustomName(aimProp.content);
                else if (aimProp.def.model == PM.Package || aimProp.def.model == PM.TankBox)
                {
                    var c = ItemDB.Get(aimProp.content);
                    if (c != null) prompt2 = "Contains: " + c.name;
                }
                if (ItemDB.IsBag(aimProp.def.model))
                    prompt2 = Mathf.Max(1, aimProp.count) + "x " + FishDB.Get(aimProp.content).name;
                if (World.IsChest(aimProp))
                {
                    prompt2 = World.ChestOpen(aimProp) ? "[F] Close the lid" : "[F] Open the lid";
                    if (In.Down(Key.F))
                    {
                        int cid = aimProp.id;
                        Cmd(w => w.B(TF.Cmd.Chest).I(cid));
                        if (vm) vm.Kick(0.3f);
                    }
                }
                else if (aimProp.tank >= 0 && Rides.KindOf(aimProp).mode != RideMode.None
                    && (world.RiderOf(aimProp.id) != World.NoOne || Available().Contains(ToolId.Shrink)))
                    prompt2 = world.RiderOf(aimProp.id) != World.NoOne ? "Someone tiny is driving it!"
                        : "Shrink down and swim in: tiny divers can drive this!";
                if (In.Down(Key.E))
                {
                    int id = aimProp.id;
                    Cmd(w => w.B(TF.Cmd.Hold).I(id));
                    Sfx.Play(SfxId.Pick, 0.5f);
                    if (vm) vm.Grab();
                }
            }
        }

        /// <summary>[P] changes what a ware costs; says what it is set to.</summary>
        string PriceKey(byte kind, int id, int mark)
        {
            if (In.Down(Key.P))
            {
                Cmd(w => w.B(TF.Cmd.Price).B(kind).I(id));
                Sfx.Play(SfxId.Click, 0.5f, 1f + mark * 0.02f);
            }
            return "   [P] " + (kind == 1 ? "Fish prices: " : "Price: ") + Workshop.MarkText(mark);
        }

        /// <summary>Empty hands at a station: [E] uses it, a customer can be shoved.</summary>
        void LookAtStation()
        {
            if (aimStation.kind == IK.Cart) { LookAtCart(); return; }
            targetName = aimStation.kind == IK.Customer ? NpcName(aimStation.id) : "";
            prompt = "[E] " + StationPrompt(aimStation, null);
            if (In.Down(Key.E))
            {
                UseStation(aimStation, null);
                if (vm) vm.Grab();
            }
            if (aimStation.kind == IK.Van && VanDrive.I != null)
            {
                prompt2 = VanDrive.I.EnterPrompt();
                if (In.Down(Key.F)) VanDrive.I.RequestSeat();
            }
            else if (aimStation.kind == IK.StoreItem || aimStation.kind == IK.StoreFish || aimStation.kind == IK.TankCounter
                || aimStation.kind == IK.RepairDesk || aimStation.kind == IK.Radio)
                prompt2 = StoreInfo(aimStation);
            if (aimNpc != null && Vector3.Distance(origin(), aimNpc.transform.position) < 2.4f)
            {
                prompt += "   [RMB] Shove";
                if (In.RMBDown && gagCd <= 0) { gagCd = 0.6f; NpcGag(aimNpc, NpcHit.Shove); }
            }
        }

        /// <summary>A drained tank of your own: the old floor goes out by hand.</summary>
        /// <summary>The old floor goes out with a hand broom and a dustpan; a full pan has to be carried to the trash can.</summary>
        void ScoopGravel(float dt)
        {
            targetName = TankWord(aimTank);
            var t = aimTank;
            var pan = Held;
            int load = pan != null ? pan.count : 0;
            string what = t.v.gravel != null ? t.v.gravel.label.ToLowerInvariant() : "gravel";
            prompt2 = TankInfo(t);
            if (load >= 100)
            {
                sweepT = -1f;
                prompt = "The dustpan is full: empty it into the trash can";
                return;
            }
            prompt = "[Hold E] Sweep out the " + what + " (" + Mathf.RoundToInt(t.gravelOut * 100) + "% out)";
            if (!In.Key(Key.E))
            {
                sweepT = -1f;
                if (pan == null) MoveOffer(t, dt);
                return;
            }
            // where they look, on the floor of the tank
            var tv = t.v;
            var cam = PlayerController.Cam.transform;
            Vector3 o = tv.WorldToLocal(cam.position), d = tv.transform.InverseTransformDirection(cam.forward), sz = tv.spec.size;
            float bed = tv.BedY(0, 0), k = d.y < -0.05f ? (bed - o.y) / d.y : 0.8f;
            var at = o + d * Mathf.Clamp(k, 0.1f, 4f);
            at = new Vector3(Mathf.Clamp(at.x, -sz.x * 0.5f + 0.08f, sz.x * 0.5f - 0.08f), 0,
                Mathf.Clamp(at.z, -sz.z * 0.5f + 0.06f, sz.z * 0.5f - 0.06f));
            at.y = tv.BedY(at.x, at.z) + 0.02f;
            if (sweepT < 0f) { sweepT = 0f; sweepAt = at; sweepN = 0; }
            sweepAt = Vector3.Lerp(sweepAt, at, 1f - Mathf.Exp(-5f * dt));
            sweepT += dt;
            var p = tv.LocalToWorld(sweepAt);
            np.AimPoint = p;
            engaged = true;
            EnsureWorldTool(WorldTool.BroomId);
            wt.Show(true);
            int sub = tv.spec.substrate & 63;
            wt.PoseSweep(tv, p, origin(), sweepT, load / 100f, sub, cam);
            if (PlayerController.I != null) PlayerController.I.LeanTo = p;
            int n = Mathf.FloorToInt(sweepT / WorldTool.StrokeTime + 0.55f);
            if (n <= sweepN) return;
            sweepN = n;
            int tid = t.id;
            Cmd(w => w.B(TF.Cmd.Scoop).I(tid));
            var (ga, gb, gc) = TankView.SubstrateColors(sub);
            var mouth = wt.model.TransformPoint(new Vector3(0, -0.05f, 0.165f));
            Fx.Dust(mouth, Vector3.up, ga, 7);
            Fx.Dust(mouth, Vector3.up, gb, 4);
            Sfx.Play(SfxId.Gravel, 0.3f, Random.Range(0.92f, 1.12f));
        }

        /// <summary>Empty hands at a tank: feed whoever lives in it.</summary>
        void LookAtTank(float dt, World world)
        {
            targetName = TankWord(aimTank);
            if (Examine(dt, world, aimTank)) return;
            bool anyFish = world.CountAlive(aimTank.id) > 0;
            prompt = anyFish
                ? aimTank.Land && !World.FishOnly(aimTank) ? "[E] Feed the animals (critter mix: " + Meta.I.supplies[3] + ")"
                    : "[E] Feed fish (food: " + Meta.I.supplies[2] + ")"
                : aimTank.Land
                    ? aimTank.gravelOut > 0.97f ? "Bare glass: pour in soil or sand first (hold a sack, [E])"
                        : aimTank.Viv && aimTank.level < 0.35f ? "Fill the pool: take a hose from the trailer, or a bucket"
                        : "Nobody home: hold a critter box" + (aimTank.Viv ? " or a fish bag" : "") + " and press [E]"
                : aimTank.gravelOut > 0.97f && !aimTank.v.spec.Pond ? "Empty tank: pour gravel in first (hold a bag, [E])"
                : aimTank.level < 0.4f ? "Fill it with the hose, then add fish" : "No fish yet: hold a fish bag and press [E]";
            prompt2 = TankInfo(aimTank);
            var meal = anyFish ? Feeding.At(aimTank.id) : null;
            if (anyFish && aimTank.Display && world.locId == 0) prompt2 += PriceKey(1, aimTank.id, aimTank.mark);
            if (meal != null) prompt = meal.Eaten > 2 ? aimTank.Land ? "Crunch, crunch..." : "Nom nom nom..." : "Din-dins!";
            else if (anyFish && In.Down(Key.E)) FeedTank(aimTank);
            MoveOffer(aimTank, dt);
        }

        /// <summary>What is in the bucket or the carrier you hold; tips it out on the floor.</summary>
        void LookIntoBucket(PropRt held, World world, int bucketPct, int bucketFish, ref string extra)
        {
            if (held.def.model == PM.Bucket)
            {
                targetName =
                    (World.Travel ? "Travel tank: " : "Fish bucket: ") + (bucketPct < 2 ? "empty" : bucketPct + "% "
                        + World.BucketType(held).ToString().ToLower() + " water")
                        + (bucketFish > 0 ? ", " + bucketFish + " fish" : "");
                if (aimTank == null && (bucketPct >= 2 || bucketFish > 0)) extra = "[F] Tip it out   ";
            }
            if (held.def.model == PM.TCarrier)
            {
                int inC = world.CountFish(FC.Bucket, held.id);
                targetName =
                    "Critter carrier: " + (inC == 0 ? "empty"
                        : inC == 1 ? world.FishIn(FC.Bucket, held.id)[0].a.sp.name
                        : inC + " animals");
                if (aimTank == null && inC > 0)
                {
                    extra = "[F] Let them out on the floor   ";
                    if (aimStation == null && In.Down(Key.F))
                    {
                        int id = held.id;
                        Cmd(w => w.B(TF.Cmd.Bucket).B(3).I(id).I(-1));
                        if (vm) vm.Kick(0.6f);
                    }
                }
            }
        }

        /// <summary>Holding something at the cleaning table.</summary>
        void ClampOnTable(PropRt held, World world, PropRt aimTable)
        {
            var occupant = Workshop.TableItem(world, aimTable);
            if (occupant != null) prompt = "The table is busy (" + Workshop.Name(occupant) + ")";
            else if (!Workshop.TableOk(held))
                prompt = held.v.dirt == null ? "Only things that get dirty go in the gimbal" : "Too big for the table";
            else
            {
                prompt = "[E] Clamp the " + Workshop.Name(held) + " in the gimbal";
                if (In.Down(Key.E))
                {
                    var rot = Quaternion.Euler(0, aimTable.T.eulerAngles.y + 180f, 0); // front faces the worker
                    var pos = Workshop.PivotFor(held, Workshop.HoldCentre(aimTable, held), rot);
                    int id = held.id;
                    Cmd(w => w.B(TF.Cmd.Place).I(id).V(pos).Q(rot).I(-1));
                    tableAutoFor = aimTable.id;
                    tableAutoT = 1.5f;
                    Sfx.Play(SfxId.Clack, 0.5f, 1.2f);
                }
            }
        }

        /// <summary>Holding a filter, a heater, a lamp at a tank.</summary>
        void InstallGear(PropRt held)
        {
            bool pondT = aimTank.v.spec.Pond;
            prompt = held.def.pond != pondT
                ? (pondT ? "Ponds need pond gear (Pond Box Filter, Pond Aerator)" : held.def.name + " is for garden ponds")
                : held.def.land != aimTank.Land
                    ? (aimTank.Land ? "Terrariums need heat lamps, UV lights and misting systems"
                        : held.def.name + " is for terrariums")
                : aimTank.Dry && held.def.equip == EquipType.AirPump ? "A pool pump needs a pool: that's for vivariums"
                : "[E] Install " + held.def.name + (aimTank.Land
                    ? held.def.equip == EquipType.Filter || held.def.equip == EquipType.AirPump
                        ? " behind the " + TankWord(aimTank).ToLowerInvariant()
                        : " on the lid"
                    : pondT ? " at the pond"
                    : " in tank");
            if (In.Down(Key.E)) { int id = held.id, tid = aimTank.id; Cmd(w => w.B(TF.Cmd.Install).I(id).I(tid)); }
        }

        /// <summary>Holding a sack of gravel or soil at a tank.</summary>
        void PourFloor(PropRt held)
        {
            if (FloorArt.IsLand(held.def.substrate) != aimTank.Land)
                prompt = aimTank.Land ? "Aquarium gravel: a terrarium wants soil, sand or moss" : held.def.name + " is for terrariums";
            else if (aimTank.gravelOut >= 0.99f)
            {
                prompt = "[E] Pour in the " + held.def.name;
                if (In.Down(Key.E))
                {
                    int id = held.id, tid = aimTank.id;
                    Cmd(w => w.B(TF.Cmd.Pour).I(id).I(tid));
                    if (vm) vm.Kick(0.4f);
                }
            }
            else prompt = aimTank.gravelOut > 0 ? "Sweep out the rest of the old floor first"
                : "Drain it and scoop the old floor out first (empty hands, hold E)";
        }

        /// <summary>Holding a backdrop at a tank.</summary>
        void PutUpBackdrop(PropRt held, World world, ref string extra)
        {
            bool mine = world.locId == 0 && aimTank.Display, order = Meta.I.job != null && Meta.I.job.Setup;
            int has = aimTank.v.spec.background;
            if (held.def.backdrop > 0 && BackArt.IsLand(held.def.backdrop) != aimTank.Land)
                prompt = held.def.name + (aimTank.Land ? " is for aquariums" : " is for terrariums");
            else prompt = !mine && !order ? "Backdrops go into your own tanks"
                : has == held.def.backdrop
                    ? (has == 0 ? "This tank has no backdrop" : "This tank has that backdrop already")
                : held.def.backdrop == 0 ? "[E] Take down the " + BackArt.Get(has).name : "[E] Put up the " + held.def.name;
            if (mine && has > 0 && has != held.def.backdrop) extra = "Up now: " + BackArt.Get(has).name + " (you get it back)\n";
            if ((mine || order) && has != held.def.backdrop && In.Down(Key.E))
            {
                int id = held.id, tid = aimTank.id;
                Cmd(w => w.B(TF.Cmd.Backdrop).I(id).I(tid));
                if (vm) vm.Kick(0.5f);
            }
        }

        /// <summary>Holding a fish bag or a critter box at a tank.</summary>
        void ReleaseBag(PropRt held)
        {
            bool crit = held.def.model == PM.CritterBox;
            prompt = crit
                ? aimTank.Land || aimTank.level < 0.05f ? "[E] Let them out in here" : "They can't swim! Take them to a terrarium"
                : aimTank.Viv
                    ? aimTank.level < 0.35f ? "The pool needs water first" : "[E] Release the fish into the pool"
                : aimTank.Land ? "No water in there: fish go into an aquarium"
                : "[E] Release fish into tank";
            if (In.Down(Key.E))
            {
                int id = held.id, tid = aimTank.id;
                Cmd(w => w.B(TF.Cmd.BagRelease).I(id).I(tid));
            }
        }

        void BucketAtTank(PropRt held, int bucketPct, int bucketFish)
        {
            // the bucket at a tank: scoop water out of it, or pour the bucket (water and fish) in
            bool canScoop = bucketPct < 100 && aimTank.level >= 0.08f, canPour = bucketPct >= 2 || bucketFish > 0;
            if (aimTank.Dry) { canScoop = canPour = false; prompt = "A terrarium: no water in, no water out"; }
            else prompt = canScoop && canPour ? "[E] Scoop water   [F] Pour it in"
                : canScoop ? "[E] Scoop water into the bucket"
                : canPour
                    ? aimTank.Viv ? "[F] Pour the bucket into the pool" : "[F] Pour the bucket in"
                : aimTank.Viv ? "The pool is empty: fill it with the hose"
                : "The tank is empty: fill it with the hose";
            if (canPour && bucketFish > 0) prompt += " (with the " + bucketFish + " fish)";
            int id = held.id, tid = aimTank.id;
            if (canScoop && In.Down(Key.E))
            {
                Cmd(w => w.B(TF.Cmd.Bucket).B(0).I(id).I(tid));
                if (vm) vm.Kick(0.4f);
            }
            else if (canPour && In.Down(Key.F))
            {
                Cmd(w => w.B(TF.Cmd.Bucket).B(1).I(id).I(tid));
                if (vm) vm.Kick(0.6f);
            }
        }

        /// <summary>[F] with full hands: tip the bucket out, open the parcel, unfold the table.</summary>
        void OpenOrTip(PropRt held, in Aim aim, World world, bool isPackage, int bucketPct, int bucketFish, PropRt aimTable)
        {
            if (held.def.model == PM.Bucket && aimTank == null && aimStation == null && aimTable == null
                && (bucketPct >= 2 || bucketFish > 0) && In.Down(Key.F))
            {
                int id = held.id;
                Cmd(w => w.B(TF.Cmd.Bucket).B(3).I(id).I(-1));
                if (vm) vm.Kick(0.6f);
            }
            if (isPackage && In.Down(Key.F))
            {
                int id = held.id;
                float y = np.yaw;
                Cmd(w => w.B(TF.Cmd.Open).I(id).F(y));
            }
            if (held.def.model == PM.TableCase && In.Down(Key.F))
            {
                // on the floor where you look (if close), else a step in front of you
                var at = transform.position + Quaternion.Euler(0, np.yaw, 0) * new Vector3(0, 0, 1.1f);
                if (aim.hitN && aim.hn.normal.y > 0.9f && aim.hn.distance < 2.6f && world.PropAt(aim.hn.collider) == null
                    && world.TankOf(aim.hn.collider) == null && aim.hn.point.y < transform.position.y + 0.2f)
                    at = aim.hn.point;
                at.y = transform.position.y;
                int id = held.id;
                float y = np.yaw;
                Cmd(w => w.B(TF.Cmd.Unfold).I(id).V(at).F(y));
            }
        }

        float sweepT = -1f;
        int sweepN;
        Vector3 sweepAt;

        /// <summary>The old gravel in this tank may come out now (mirrors the server's GravelBlock, minus the toasts).</summary>
        bool GravelScoopable(TankRt t)
        {
            if (t.v.spec.Pond || t.gravelOut >= 1f || t.level > 0.08f) return false;
            var world = World.I;
            bool allowed = (world.locId == 0 && t.Display) || (Meta.I.job != null && Meta.I.job.Has(Task.GravelSwap));
            if (!allowed) return false;
            // in the shop only once the tank is empty of fish, so a drained display tank doesn't nag
            return world.CountAlive(t.id) == 0;
        }

        void NpcGag(Npc n, NpcHit kind) { int id = n.id; Cmd(w => w.B(TF.Cmd.NpcGag).I(id).B((byte)kind)); }
        Vector3 origin() => PlayerController.Cam != null ? PlayerController.Cam.transform.position : transform.position;

        string NpcName(int id) => World.I != null && World.I.npcs.TryGetValue(id, out var n) ? n.npcName : "";

        /// <summary>[H]: hand up (and down again). The clap itself comes as soon as another hand is up near by: FiveUpdate.</summary>
        public void HandUp()
        {
            if (np.fiveT >= 0f || !HighFive.Can(np)) return;
            if (np.emote == 3) { HandDown(); return; }
            np.emote = 3;
            emoteT = HighFive.Wait;
            dancing = false;
            Sfx.Play(SfxId.Whoosh, 0.2f, 1.7f);
            if (HighFive.Waiting(np) == null) HUD.Toast("Hand up! Now somebody near you has to press [H] too.", ToastKind.Info);
        }

        /// <summary>The hand has done its job (or [H] again).</summary>
        public void HandDown()
        {
            if (np != null && np.emote == 3) { np.emote = 0; emoteT = 0; }
        }

        float fiveAsk;
        void FiveUpdate()
        {
            if (np.fiveT >= 0f) { prompt = prompt2 = targetName = ""; return; } // (nothing in front of the two hands)
            var o = HighFive.Waiting(np);
            if (o == null) return;
            // two hands up near each other: whoever sees it says so (both may, the server claps once)
            if (np.emote == 3)
            {
                if (Time.time > fiveAsk)
                {
                    fiveAsk = Time.time + 0.4f;
                    ulong id = o.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.HighFive).U(id));
                }
            }
            else if (HighFive.Can(np))
                prompt = "[H] High five " + o.PlayerName + "!" + (aimPlayer != null || prompt.Length == 0 ? "" : "   " + prompt);
        }

        static string Lines(string a, string b) => a.Length == 0 ? b : b.Length == 0 ? a : a + "\n" + b;
        /// <summary>The tank whose stats the HUD's tank card shows this frame (null = none).</summary>
        public TankRt cardTank;

        /// <summary>Shows <paramref name="t"/> on the HUD tank card; returns a hint line for the prompt (usually empty).</summary>
        string TankInfo(TankRt t)
        {
            cardTank = t;
            if (t.v.spec.Pond && t.level < 0.2f && !t.v.LocalInPond) return "Drained: climb in to scrub the walls (steps in the corner)";
            string vet = VetText(World.I, t);
            if (vet.Length > 0) return vet;
            if (t.Land && World.I.Mess(t.id) > 0) return "Droppings: look at them and press [E], then off to the trash can";
            return "";
        }
    }
}

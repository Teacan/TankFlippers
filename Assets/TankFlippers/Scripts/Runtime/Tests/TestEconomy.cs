using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The shop as a business: buying, selling, perks, FishBay, saves, the way to the finale.</summary>
    public static partial class TestBot
    {
        /// <summary>Progression (-tf_test perks): perk points and effects, plant effects, gravel swap in the shop and on a job.</summary>
        public static IEnumerator PerksTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            // level 6: 5 points
            Meta.I.tutorialDone = true;
            Meta.I.xp = Meta.LevelXp[5];
            Meta.I.money = 5000;
            World.I.S_Meta();
            HUD.CloseAllPopups();
            yield return new WaitForSeconds(0.4f);
            int pts0 = Meta.I.PerkPoints;
            Cmd(w => w.B(TF.Cmd.Perk).B((byte)Perk.ElbowGrease));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Perk).B((byte)Perk.Haggler));
            yield return new WaitForSeconds(0.3f);
            // rank 2 needs level 7: refused
            Cmd(w => w.B(TF.Cmd.Perk).B((byte)Perk.Haggler));
            yield return new WaitForSeconds(0.3f);
            int eg = Meta.I.Rank(Perk.ElbowGrease), hg = Meta.I.Rank(Perk.Haggler);
            Log("perks: points " + pts0 + " -> " + Meta.I.PerkPoints + ", elbow " + eg + ", haggler " + hg + " (rank 2 refused), clean x"
                + Meta.I.CleanMul.ToString("0.00")
                + (pts0 == 5 && eg == 1 && hg == 1 && Meta.I.PerkPoints == 3 && Mathf.Approximately(Meta.I.CleanMul, 1.15f) ? "  PERKS OK"
                    : "  PERKS FAIL"));
            // haggler: buy a 45$ LED for 40$
            int m0 = Meta.I.money;
            var bar = ItemDB.All.Find(d => d.model == PM.LightBar);
            Cmd(w => w.B(TF.Cmd.Buy).I(bar.id).I(1));
            yield return new WaitForSeconds(0.4f);
            Log("haggler: paid " + (m0 - Meta.I.money) + " for a $" + bar.price + " item"
                + (m0 - Meta.I.money == Meta.I.Price(bar.price) && Meta.I.Price(bar.price) < bar.price ? "  PRICE OK" : "  PRICE FAIL"));
            Phone.Open();
            yield return new WaitForSeconds(0.6f);
            Phone.I.GoPublic(9);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("k01_perks");
            Phone.I.GoPublic(0);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("k02_home_badge");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);

            // ---- plants
            var t = FirstTank();
            var moss = ItemDB.All.Find(d => d.model == PM.MossBall);
            var sword = ItemDB.All.Find(d => d.model == PM.AmazonSword);
            var tp = t.v.transform.TransformPoint(new Vector3(-t.v.spec.size.x * 0.3f, t.v.baseY, 0));
            World.I.S_SpawnProp(moss.id, tp, Quaternion.identity, false, t.id);
            World.I.S_SpawnProp(sword.id, tp + t.v.transform.right * 0.2f, Quaternion.identity, false, t.id);
            yield return new WaitForSeconds(0.6f);
            var pfx = Plants.In(World.I, t.id);
            string sum = Plants.Summary(pfx);
            yield return FaceTank(t, 1.2f, 0.1f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("k03_plants_card");
            Log("plants: '" + sum + "' air x" + t.plantAir.ToString("0.0")
                + (pfx[(int)PlantFx.LessAlgae] == 1 && pfx[(int)PlantFx.MoreAir] == 1 && t.plantAir > 1.5f ? "  PLANTS OK"
                    : "  PLANTS FAIL"));

            // ---- gravel swap in the shop: fish out, decor out, drain, scoop, pour
            foreach (var f in new System.Collections.Generic.List<FishRt>(World.I.fish.Values)) if (f.c == FC.Tank && f.cid == t.id)
                World.I.S_RemoveFish(f);
            foreach (var p in new System.Collections.Generic.List<PropRt>(World.I.props.Values))
                if (p.tank == t.id && p.slot < 0 && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant)) World.I.S_RemoveProp(p);
            int tid = t.id;
            for (int k = 0; k < 8 && t.level > 0.01f; k++)
            {
                Cmd(w => w.B(TF.Cmd.Water).I(tid).F(-0.2f).B((byte)t.type));
                yield return new WaitForSeconds(0.15f);
            }
            yield return new WaitForSeconds(1.2f);
            int sub0 = t.v.spec.substrate & 63;
            yield return FaceTank(t, 1.0f, -0.1f);
            yield return SweepOut(t, "k04_scooping");
            yield return new WaitForSeconds(0.5f);
            bool bare = t.gravelOut >= 1f && (t.v.spec.substrate & 64) != 0 && t.v.GravelOut >= 0.99f;
            yield return FaceTank(t, 1.0f, -0.1f);
            yield return Boot.Shot("k05_bare");
            int neon = 3 == sub0 ? 4 : 3;
            var bag = World.I.S_SpawnProp(ItemDB.FloorItem(neon), t.v.transform.position + Vector3.up, Quaternion.identity, false, -1, -1,
                0, 0, -1, 0, NetBoot.LocalId);
            yield return new WaitForSeconds(0.3f);
            int bid = bag.id;
            Cmd(w => w.B(TF.Cmd.Pour).I(bid).I(tid));
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot("k06_pouring");
            yield return new WaitForSeconds(2.2f);
            yield return Boot.Shot("k07_new_gravel");
            Log("shop gravel: bare " + bare + ", now substrate " + t.v.spec.substrate + " out " + t.gravelOut.ToString("0.00")
                + " gravel clean " + t.v.gravel.Clean01.ToString("0.00")
                + (bare && t.v.spec.substrate == neon && t.gravelOut <= 0.001f && !World.I.props.ContainsKey(bid) ? "  GRAVEL OK"
                    : "  GRAVEL FAIL"));

            // ---- gravel swap on a job
            var j = Jobs.Make(4, new System.Random(11), Meta.I.Level);
            j.tasks = 1 << (int)Task.GravelSwap;
            j.broken = 0;
            j.junk = 0;
            j.decorWanted = 0;
            j.water = Water.Fresh;
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var bags = new System.Collections.Generic.List<PropRt>();
            foreach (var p in World.I.props.Values) if (p.def.substrate >= 0) bags.Add(p);
            int tanksN = World.I.tanks.Count;
            foreach (var jt in World.I.tanks.Values)
            {
                foreach (var f in new System.Collections.Generic.List<FishRt>(World.I.fish.Values)) if (f.c == FC.Tank && f.cid == jt.id)
                    World.I.S_RemoveFish(f);
                foreach (var p in new System.Collections.Generic.List<PropRt>(World.I.props.Values))
                    if (p.tank == jt.id && p.slot < 0 && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                        World.I.S_RemoveProp(p);
                jt.level = 0;
                jt.v.SetWater(0, jt.murk, jt.type);
            }
            yield return new WaitForSeconds(0.5f);
            float prog0 = Meta.I.prog[(int)Task.GravelSwap];
            int bi = 0;
            foreach (var jt in World.I.tanks.Values)
            {
                int jtid = jt.id;
                yield return FaceTank(jt, 1.0f, -0.1f);
                yield return SweepOut(jt);
                yield return new WaitForSeconds(0.3f);
                int decorIn = 0;
                foreach (var p in World.I.props.Values) if (p.tank == jtid && p.slot < 0) decorIn++;
                Log("  tank " + jtid + ": out " + jt.gravelOut.ToString("0.00") + " level " + jt.level.ToString("0.00") + " alive "
                    + World.I.CountAlive(jtid) + " props in " + decorIn + " job "
                    + (Meta.I.job != null ? Meta.I.job.tasks.ToString() : "none") + " dist "
                    + Vector3.Distance(NetPlayer.Local.transform.position, jt.v.transform.position).ToString("0.0"));
                if (bi < bags.Count)
                {
                    int pid = bags[bi++].id;
                    Cmd(w => w.B(TF.Cmd.Hold).I(pid));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(w => w.B(TF.Cmd.Pour).I(pid).I(jtid));
                    yield return new WaitForSeconds(0.3f);
                }
            }
            yield return new WaitForSeconds(3.2f);
            float prog1 = Meta.I.prog[(int)Task.GravelSwap];
            Log("job gravel: " + bags.Count + " bags for " + tanksN + " tanks, progress " + prog0.ToString("0.00") + " -> "
                + prog1.ToString("0.00") + (bags.Count == tanksN && prog0 < 0.05f && prog1 > 0.99f ? "  GRAVELJOB OK"
                    : "  GRAVELJOB FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>FishBay (-tf_test fishbay): the phone app, buying new / used / broken listings, what arrives.</summary>
        public static IEnumerator FishBayTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.money = 3000;
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            Phone.Open();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("b01_home");
            Phone.I.GoPublic(10);
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot("b02_fishbay");
            var today = FishBay.Today(Meta.I.day);
            int money0 = Meta.I.money, bought = 0, spent = 0, delivered = 0;
            bool brokenOk = true, dirtyOk = true;
            var seen = new System.Collections.Generic.HashSet<int>(w.props.Keys);
            for (int i = 0; i < today.Count; i++)
            {
                var l = today[i];
                int idx = i;
                int spares0 = Meta.I.supplies[1];
                Cmd(x => x.B(TF.Cmd.BayBuy).I(idx));
                yield return new WaitForSeconds(0.3f);
                if (!FishBay.Bought(Meta.I, i)) continue;
                bought++;
                spent += l.price;
                PropRt got = null;
                foreach (var p in w.props.Values) if (!seen.Contains(p.id)) { got = p; seen.Add(p.id); }
                if (l.cond == BayCond.PartsLot)
                {
                    if (Meta.I.supplies[1] == spares0 + 3) delivered++;
                    Log("  " + l.title + " -> spare parts " + spares0 + " -> " + Meta.I.supplies[1]);
                    continue;
                }
                if (got != null) delivered++;
                string what = got == null ? "nothing"
                    : got.def.name + (got.broken ? " BROKEN" : "")
                        + (got.v.dirt != null ? " clean " + got.v.dirt.LayerAbsClean01(0).ToString("0.00") : "")
                        + (got.def.model == PM.Package ? " (box of " + ItemDB.Get(got.content)?.name + ")" : "");
                Log("  [" + FishBay.CondName(l.cond) + (l.scam ? ", SCAM" : "") + "] " + l.title + " $" + l.price + " by " + l.seller + " "
                    + l.rating + "* -> " + what);
                if (got != null && l.cond == BayCond.ForParts && !got.broken) brokenOk = false;
                if (got != null && l.cond == BayCond.Filthy && got.v.dirt != null && got.v.dirt.LayerAbsClean01(0) > 0.6f) dirtyOk = false;
            }
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("b03_sold");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);
            var info = w.info;
            yield return LookFrom(w.root.TransformPoint(info.deliveryPos + new Vector3(-1.6f, 0, 1.4f)),
                w.root.TransformPoint(info.deliveryPos));
            yield return Boot.Shot("b04_delivered");
            Log("fishbay: bought " + bought + "/" + today.Count + ", spent $" + spent + " (money " + money0 + " -> " + Meta.I.money
                + "), delivered " + delivered + ", broken ok " + brokenOk + ", dirty ok " + dirtyOk
                + (bought == today.Count && delivered == bought && money0 - Meta.I.money == spent && brokenOk && dirtyOk ? "  FISHBAY OK"
                    : "  FISHBAY FAIL"));
            Cmd(x => x.B(TF.Cmd.BayBuy).I(0));
            yield return new WaitForSeconds(0.3f);
            Log("rebuy refused: money " + Meta.I.money + (money0 - Meta.I.money == spent ? "  REBUY OK" : "  REBUY FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Moving a display tank in the shop: the ghost (green / red), a refused spot, a free spot, the fish ride along.</summary>
        public static IEnumerator TankMove()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            var t = FirstTank();
            var other = (TankRt)null;
            foreach (var o in w.tanks.Values) if (o != t) other = o;
            int fishBefore = w.CountAlive(t.id);
            var start = t.v.transform.localPosition;
            bool ok = t != null;
            // the ghost over a free spot and over the other tank
            var me = NetPlayer.Local.transform.position;
            Vector3 free = Vector3.zero;
            bool found = false;
            var pa = w.info.placeArea;
            for (float x = pa.min.x; x <= pa.max.x && !found; x += World.Grid)
                for (float z = pa.min.z; z <= pa.max.z && !found; z += World.Grid)
                {
                    var wp = root.TransformPoint(World.SnapGrid(new Vector3(x, start.y, z)));
                    if ((wp - t.v.transform.position).magnitude < 1.5f || (wp - me).magnitude > 7.5f) continue;
                    if (w.TankMoveBlock(t, wp, 90) == null) { free = wp; found = true; }
                }
            Log("free spot " + (found ? root.InverseTransformPoint(free).ToString("0.00") : "none"));
            ok &= found;
            if (found)
            {
                var stand = free + root.TransformDirection(Vector3.forward) * 2.6f;
                stand.y = root.position.y;
                yield return LookFrom(stand, free);
                PlayerTools.I.TestBeginMove(t);
                yield return new WaitForSeconds(0.5f);
                Boot.Shot("mv01_ghost_ok");
                if (other != null)
                {
                    yield return LookFrom(stand, other.v.transform.position);
                    yield return new WaitForSeconds(0.3f);
                    Boot.Shot("mv02_ghost_blocked");
                    string why = w.TankMoveBlock(t, other.v.transform.position, 0);
                    Log("over the other tank: " + (why ?? "allowed?!"));
                    ok &= why != null;
                    int tid0 = t.id;
                    var op = other.v.transform.position;
                    Cmd(x => x.B(TF.Cmd.PlaceTank).I(tid0).V(op).F(0));
                    yield return new WaitForSeconds(0.4f);
                    ok &= (t.v.transform.localPosition - start).sqrMagnitude < 0.0001f;
                }
                PlayerTools.I.EndMove();
                int tid = t.id;
                var fp = free;
                Cmd(x => x.B(TF.Cmd.PlaceTank).I(tid).V(fp).F(90));
                yield return new WaitForSeconds(0.6f);
                var now = t.v.transform.localPosition;
                Log("tank moved " + start.ToString("0.00") + " -> " + now.ToString("0.00") + " yaw "
                    + t.v.transform.localEulerAngles.y.ToString("0") + " fish " + fishBefore + " -> " + w.CountAlive(t.id));
                ok &= (now - root.InverseTransformPoint(free)).sqrMagnitude < 0.01f
                    && Mathf.Abs(Mathf.DeltaAngle(t.v.transform.localEulerAngles.y, 90)) < 1 && w.CountAlive(t.id) == fishBefore;
                yield return FaceTank(t, 1.6f, 0.3f);
                Boot.Shot("mv03_moved");
            }
            Log(ok ? "MOVE OK" : "MOVE FAIL");
            Application.Quit();
        }

        /// <summary>Shop systems: unbox, repair, install, decorate, buy, sell, release bagged fish, steal at a job.</summary>
        public static IEnumerator Shop()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            var root = World.I.root;
            var info = World.I.info;
            Log(BackDoorCheck());
            Meta.I.money = 2000;
            // ---- repair the broken filter
            var broken = FindProp(p => p.broken);
            Log("broken part: " + (broken != null ? broken.def.name : "none") + " spare parts " + Meta.I.supplies[1]);
            if (broken != null)
            {
                int bid = broken.id;
                bool benchOk = false;
                // the nano tank's own filter
                if (broken.slot >= 0) { Cmd(w => w.B(TF.Cmd.Unmount).I(bid)); yield return new WaitForSeconds(0.4f); }
                yield return BenchRepair(broken, "s01_repair", ok => benchOk = ok);
                Log("after repair broken=" + broken.broken + " spare parts " + Meta.I.supplies[1] + " bench " + benchOk);
                Cmd(w => w.B(TF.Cmd.Hold).I(bid));
                yield return new WaitForSeconds(0.5f);
                // install on the starter tank
                TankRt t0 = null;
                foreach (var t in World.I.tanks.Values) if (World.I.EquipIn(t, EquipType.Filter) == null) t0 = t;
                if (t0 == null) t0 = FirstTank();
                int tid = t0.id;
                Cmd(w => w.B(TF.Cmd.Install).I(bid).I(tid));
                yield return new WaitForSeconds(0.5f);
                Log("installed filter slot=" + broken.slot + " tank=" + broken.tank);
            }
            // ---- unbox the castle package and put it in the tank
            var pkg = FindProp(p => p.def.model == PM.Package);
            int before = World.I.props.Count;
            if (pkg != null) { int pid = pkg.id; Cmd(w => w.B(TF.Cmd.Open).I(pid).F(0)); }
            yield return new WaitForSeconds(0.6f);
            var castle = FindProp(p => p.def.cat == ItemCat.Decor && p.tank < 0 && p.holder == World.NoOne);
            Log("unboxed: " + (castle != null ? castle.def.name : "nothing") + " props " + before + " -> " + World.I.props.Count);
            var tank = FirstTank();
            // fill the tank so decor + fish can go in
            yield return GrabHose(0);
            for (int i = 0; i < 6; i++)
            {
                int tid2 = tank.id;
                Cmd(w => w.B(TF.Cmd.Water).I(tid2).F(0.2f).B((byte)Water.Fresh));
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            Log("filled from trailer hose: level " + tank.level.ToString("0.00"));
            Cmd(w => w.B(TF.Cmd.HoseDrop).B(0));
            yield return new WaitForSeconds(0.3f);
            if (castle != null)
            {
                int cid = castle.id;
                int tid3 = tank.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(cid));
                yield return new WaitForSeconds(0.3f);
                var pos = tank.v.transform.TransformPoint(new Vector3(0.1f, tank.v.baseY, -0.05f));
                Cmd(w => w.B(TF.Cmd.Place).I(cid).V(pos).Q(tank.v.transform.rotation).I(tid3));
                yield return new WaitForSeconds(0.4f);
                Log("castle in tank " + castle.tank);
            }
            // ---- buy plants + a fish bag
            int m0 = Meta.I.money;
            ItemDef plant = null;
            foreach (var d in ItemDB.InCat(ItemCat.Plant)) if (d.rep <= Meta.I.Level) { plant = d; break; }
            if (plant != null) { int pid = plant.id; Cmd(w => w.B(TF.Cmd.Buy).I(pid).I(2)); }
            int sp = -1;
            foreach (var f in FishDB.All) if (f.water == Water.Fresh && f.price < 60 && f.rarity == Rarity.Common)
            {
                sp = f.id;
                break;
            }
            if (sp >= 0) { int s2 = sp; Cmd(w => w.B(TF.Cmd.BuyFish).I(s2).I(3)); }
            int spareId = ItemDB.SpareParts;
            Cmd(w => w.B(TF.Cmd.Buy).I(spareId).I(2));
            yield return new WaitForSeconds(0.6f);
            Log("bought: money " + m0 + " -> " + Meta.I.money + " spare " + Meta.I.supplies[1] + " props " + World.I.props.Count);
            yield return LookFrom(root.TransformPoint(info.deliveryPos + new Vector3(-1.6f, 0, 1.4f)),
                root.TransformPoint(info.deliveryPos + new Vector3(0, 0.3f, 0)));
            yield return Boot.Shot("s02_delivery");
            // open the plant packages and plant them
            for (int k = 0; k < 4; k++)
            {
                var pk = FindProp(p => p.def.model == PM.Package);
                if (pk == null) break;
                int pid = pk.id;
                Cmd(w => w.B(TF.Cmd.Open).I(pid).F(0));
                yield return new WaitForSeconds(0.3f);
            }
            int planted = 0;
            for (int k = 0; k < 4; k++)
            {
                var pl = FindProp(p => p.def.cat == ItemCat.Plant && p.tank < 0 && p.holder == World.NoOne);
                if (pl == null) break;
                int plid = pl.id;
                int tid4 = tank.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(plid));
                yield return new WaitForSeconds(0.25f);
                var pos = tank.v.transform.TransformPoint(new Vector3(-0.25f + planted * 0.45f, tank.v.baseY, -0.08f));
                Cmd(w => w.B(TF.Cmd.Place).I(plid).V(pos).Q(tank.v.transform.rotation).I(tid4));
                yield return new WaitForSeconds(0.3f);
                planted++;
            }
            // release the fish bag
            var bag = FindProp(p => p.def.model == PM.FishBag);
            int fishBefore = World.I.CountFish(FC.Tank, tank.id);
            if (bag != null)
            {
                int bgid = bag.id;
                int tid5 = tank.id;
                int bsp = bag.content;
                int dexBought = Meta.I.dex[bsp];
                Cmd(w => w.B(TF.Cmd.Hold).I(bgid));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.BagRelease).I(bgid).I(tid5));
                yield return new WaitForSeconds(0.5f);
                Log("dex " + FishDB.Get(bsp).name + ": bought " + dexBought + " -> in shop tank " + Meta.I.dex[bsp]
                    + (Meta.I.dex[bsp] == 3 ? "  DEX SHOP OK" : "  DEX SHOP FAIL"));
            }
            Log("planted " + planted + " fish in tank " + fishBefore + " -> " + World.I.CountFish(FC.Tank, tank.id));
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            yield return FaceTank(tank, 1.1f, 0.05f);
            yield return Boot.Shot("s03_decorated_tank");
            // ---- sell the bucket? no: sell a junk item if any, otherwise buy+sell a decor
            ItemDef deco = null;
            foreach (var d in ItemDB.InCat(ItemCat.Decor)) if (d.rep <= Meta.I.Level) { deco = d; break; }
            if (deco != null)
            {
                int did = deco.id;
                Cmd(w => w.B(TF.Cmd.Buy).I(did).I(1));
                yield return new WaitForSeconds(0.4f);
            }
            var dp = FindProp(p => p.def.model == PM.Package);
            if (dp != null)
            {
                int pid = dp.id;
                Cmd(w => w.B(TF.Cmd.Open).I(pid).F(0));
                yield return new WaitForSeconds(0.4f);
            }
            var dd = FindProp(p => p.def.cat == ItemCat.Decor && p.tank < 0 && p.holder == World.NoOne);
            int m1 = Meta.I.money;
            if (dd != null)
            {
                int ddid = dd.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(ddid));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Interact).B((byte)IK.SellBin).I(0));
                yield return new WaitForSeconds(0.4f);
            }
            Log("sold " + (dd != null ? dd.def.name : "-") + " money " + m1 + " -> " + Meta.I.money);
            // ---- buy a new tank, carry the box onto the shop floor and set it up
            int tanksBefore = World.I.tanks.Count;
            int nanoId = ItemDB.TankNano;
            Cmd(w => w.B(TF.Cmd.Buy).I(nanoId).I(1));
            yield return new WaitForSeconds(0.5f);
            var box = FindProp(p => p.def.model == PM.TankBox);
            if (box != null)
            {
                int bxid = box.id;
                var spot = root.TransformPoint(new Vector3(2.5f, 0.05f, 1.6f));
                Cmd(w => w.B(TF.Cmd.Hold).I(bxid));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Place).I(bxid).V(spot).Q(Quaternion.identity).I(-1));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Open).I(bxid).F(0));
                yield return new WaitForSeconds(0.6f);
            }
            Log("new tank: box " + (box != null) + " tanks " + tanksBefore + " -> " + World.I.tanks.Count);
            // feed + sleep: passive shop sales overnight
            int food = Meta.I.supplies[2];
            int ftid = tank.id;
            Cmd(w => w.B(TF.Cmd.Feed).I(ftid).V(Vector3.zero));
            yield return new WaitForSeconds(0.3f);
            int fishShop = World.I.fish.Count, mSleep = Meta.I.money, day = Meta.I.day;
            Cmd(w => w.B(TF.Cmd.Sleep));
            yield return new WaitForSeconds(1.5f);
            Log("fed (food " + food + " -> " + Meta.I.supplies[2] + "), slept day " + day + " -> " + Meta.I.day + " money " + mSleep
                + " -> " + Meta.I.money + " fish " + fishShop + " -> " + World.I.fish.Count);
            yield return Boot.Shot("s06_morning");
            HUD.CloseAllPopups();
            // ---- steal at a job
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            yield return FaceTank(jt, 1.0f, 0.0f);
            PlayerTools.I.SetTool(ToolId.Net);
            for (int i = 0; i < 3; i++)
            {
                FishRt target = null;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == jt.id) { target = f; break; }
                if (target == null) break;
                var cam = PlayerController.Cam.transform;
                var hp = target.v.transform.position;
                int jid = jt.id;
                Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(jid).V(hp));
                yield return new WaitForSeconds(0.3f);
            }
            int caught0 = Meta.I.timesCaught;
            Cmd(w => w.B(TF.Cmd.NetPocket));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("s04_pocket");
            Log("pocket: stolen " + Meta.I.fishStolen + " caught " + (Meta.I.timesCaught - caught0) + " in pocket "
                + World.I.CountFish(FC.Pocket, (int)NetBoot.LocalId));
            Cmd(w => w.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("s05_payout_steal");
            HUD.CloseAllPopups();
            yield return new WaitForSeconds(0.5f);
            Log("home: pocket " + World.I.CountFish(FC.Pocket, (int)NetBoot.LocalId) + " money " + Meta.I.money);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static string ShopState()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("money ").Append(Meta.I.money).Append(" day ").Append(Meta.I.day).Append(" props ").Append(World.I.props.Count)
                .Append(" fish ").Append(World.I.fish.Count).Append(" | ");
            sb.Append("stats ").Append(string.Join(",", Meta.I.stats)).Append(" trophies ").Append(Trophies.Earned(Meta.I)).Append(" | ");
            var ids = new System.Collections.Generic.List<int>(World.I.tanks.Keys);
            ids.Sort();
            foreach (var id in ids)
            {
                var t = World.I.tanks[id];
                sb.Append("t").Append(id).Append(" clean ")
                    .Append(Mathf.RoundToInt((t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 50)).Append("% lvl ")
                    .Append(t.level.ToString("0.00")).Append("; ");
            }
            return sb.ToString();
        }

        /// <summary>Save, quit to title, load the same slot: the shop must come back identical.</summary>
        public static IEnumerator SaveLoad()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(3);
            Session.Delete(6);
            Session.Host(6, false);
            yield return WaitGame();
            Meta.I.money = 777;
            // career counters ride along with the save (trophies are worked out from them)
            for (int i = 0; i < Meta.I.stats.Length; i++) Meta.I.stats[i] = 3 + i * 7;
            World.I.S_Meta();
            var t = FirstTank();
            // clean a corner so the tank is partly clean
            yield return FaceTank(t, 0.8f, 0.0f);
            PlayerTools.I.SetTool(ToolId.Sponge);
            In.FakeLMB = true;
            for (float k = 0; k < 1.5f; k += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(
                    t.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 6) * 0.3f, t.v.glassBottom + t.v.spec.size.y * 0.5f,
                        t.v.spec.size.z * 0.5f)));
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.5f);
            string before = ShopState();
            Log("before save: " + before);
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            Session.Host(6, false);
            yield return WaitGame();
            string after = ShopState();
            Log("after load:  " + after);
            Log(before == after ? "SAVELOAD OK" : "SAVELOAD DIFF");
            yield return Boot.Shot("v01_after_load");
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>How many tanks a save on disk holds, and which version of the shop format it was written in.</summary>
        static int TanksInSave(string file, out int format)
        {
            var r = new R(System.IO.File.ReadAllBytes(file));
            r.Str();
            r.I();
            r.Bytes();
            format = 1;
            if (!r.Bo()) return 0;
            var shop = new R(r.Bytes());
            int n = shop.I();
            if (n >= 0) return n;
            format = -n;
            return shop.I();
        }

        /// <summary>-tf_test oldsaves: the real saves of this PC (slots 0 to 2, whatever version wrote them) are copied to the test slot, loaded,
        /// saved in today's format and loaded again. The originals are only read. (-tf_file PATH: this save instead.)</summary>
        public static IEnumerator OldSaves()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(3);
            int seen = 0, good = 0;
            for (int slot = 0; slot < 3; slot++)
            {
                string file = Boot.Arg("file", Session.PathOf(slot));
                if (!System.IO.File.Exists(file)) continue;
                seen++;
                int inFile = TanksInSave(file, out int format);
                System.IO.File.Copy(file, Session.PathOf(6), true);
                int money = Session.Peek(6).money;
                Session.Host(6, false);
                yield return WaitGame();
                bool mine = !Session.NewGame && Meta.I.money == money;
                yield return new WaitForSeconds(1f);
                string first = ShopState();
                int tanks = World.I.tanks.Count, fish = World.I.fish.Count, props = World.I.props.Count;
                yield return Boot.Shot("os_slot" + slot);
                Session.Leave(true);
                yield return new WaitForSeconds(1.5f);
                Session.Host(6, false);
                yield return WaitGame();
                yield return new WaitForSeconds(1f);
                bool ok = mine && tanks == inFile && World.I.tanks.Count == tanks && World.I.props.Count == props && World.I.fish.Count == fish;
                Log("slot " + slot + ", format " + format + ": " + tanks + " of " + inFile + " tanks, " + fish + " fish, " + props + " things, day " + Meta.I.day + ", $" + Meta.I.money
                    + ", level " + Meta.I.Level + (ok ? "  OK" : "  FAIL"));
                if (!ok) Log("first: " + first + "\nthen:  " + ShopState());
                if (ok) good++;
                Session.Leave(false);
                yield return new WaitForSeconds(1.5f);
                if (file != Session.PathOf(slot)) break;
            }
            Session.Delete(6);
            Log(seen == 0 ? "OLDSAVES OK (no saves on this PC)" : good == seen ? "OLDSAVES OK" : "OLDSAVES FAIL");
            Application.Quit();
        }

        /// <summary>Progression: pay the debt, the finale appears, a half-done finale is refused, a 5-star one ends the story.</summary>
        public static IEnumerator Progression()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = Meta.LevelXp[8];
            Meta.I.money = 30000;
            Log("level " + Meta.I.Level + " debt " + Meta.I.debt + " money " + Meta.I.money);
            Cmd(w => w.B(TF.Cmd.PayDebt).I(25000));
            yield return new WaitForSeconds(0.5f);
            Log("paid: debt " + Meta.I.debt + " money " + Meta.I.money + " story " + Meta.I.story + " board0 loc "
                + (Meta.I.board.Count > 0 ? Meta.I.board[0].loc : -1));
            var fin = Meta.I.board.Count > 0 ? Meta.I.board[0] : null;
            if (fin == null || fin.loc != 11)
            {
                Log("PROGRESSION FAIL: no finale on board");
                Application.Quit();
                yield break;
            }
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            Log("at " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count);
            if (World.I.locId != 11)
            {
                Log("PROGRESSION FAIL: did not travel to the finale");
                Application.Quit();
                yield break;
            }
            var t = FirstTank();
            if (t != null) { yield return FaceTank(t, 6f, 0.15f); yield return Boot.Shot("g01_leviathan"); }
            // leave straight away: 0% done, Sharkowitz refuses
            Cmd(w => w.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(3f);
            yield return Boot.Shot("g02_refused");
            HUD.CloseAllPopups();
            bool back = Meta.I.board.Exists(b => b.loc == 11);
            Log("after half-done finale: ended " + Meta.I.ended + " finale back on board " + back + " loc " + World.I.locId);
            // the 5-star branch
            Story.OnJobDone(fin, 5);
            World.I.Flush();
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("g03_ending");
            Log("after 5-star finale: ended " + Meta.I.ended);
            Log(Meta.I.ended == 1 && back && Meta.I.debt == 0 ? "PROGRESSION OK" : "PROGRESSION FAIL");
            HUD.CloseAllPopups();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Level-gated tool unlocks in AquaMart: refused below the level, bought once at the level,
        /// a second purchase is refused, and the tool tier goes up.</summary>
        public static IEnumerator ToolsBuy()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(3);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 0;
            Meta.I.money = 5000;
            World.I.S_Meta();
            World.I.Flush();
            ItemDef gated = null;
            foreach (var d in ItemDB.All)
                if (d.cat == ItemCat.Tool && d.rep > 1 && d.tool != ToolId.Washer && (gated == null || d.rep < gated.rep))
                    gated = d;
            ItemDef washer = null;
            foreach (var d in ItemDB.All) if (d.cat == ItemCat.Tool && d.tool == ToolId.Washer && d.tier == 1) washer = d;
            if (gated == null || washer == null)
            {
                yield return Finish("TOOLS FAIL (no gated tool in ItemDB)");
                yield break;
            }
            int gid = gated.id, wid = washer.id;
            int tier0 = Meta.I.ToolTier(gated.tool), m0 = Meta.I.money;
            // 1) level 1: refused
            Cmd(w => w.B(TF.Cmd.Buy).I(gid).I(1));
            yield return new WaitForSeconds(0.4f);
            bool refused = !Meta.I.upgrades.Contains(gid) && Meta.I.money == m0;
            Log("level " + Meta.I.Level + " buy " + gated.name + " (needs " + gated.rep + "): refused " + refused);
            Phone.Open();
            Phone.I.GoPublic(2);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("u01_tools_locked");
            Phone.I.Close();
            // 2) reach the level: bought once, money spent, tier up
            Meta.I.xp = Meta.LevelXp[Mathf.Clamp(Mathf.Max(gated.rep, washer.rep) - 1, 0, Meta.LevelXp.Length - 1)];
            World.I.S_Meta();
            World.I.Flush();
            yield return new WaitForSeconds(0.3f);
            int m1 = Meta.I.money;
            Cmd(w => w.B(TF.Cmd.Buy).I(gid).I(1));
            yield return new WaitForSeconds(0.4f);
            int price = Meta.I.Price(gated.price);
            bool bought = Meta.I.upgrades.Contains(gid) && Meta.I.money == m1 - price && Meta.I.ToolTier(gated.tool) > tier0;
            Log("level " + Meta.I.Level + " bought " + gated.name + ": " + bought + " money " + m1 + " -> " + Meta.I.money + " tier "
                + tier0 + " -> " + Meta.I.ToolTier(gated.tool));
            // 3) a second purchase is refused
            int m2 = Meta.I.money;
            Cmd(w => w.B(TF.Cmd.Buy).I(gid).I(1));
            yield return new WaitForSeconds(0.4f);
            bool once = Meta.I.money == m2;
            Log("second purchase refused: " + once);
            // 4) the washer is a brand-new tool: locked before, selectable after
            bool lockedBefore = !Meta.I.HasTool(ToolId.Washer);
            Cmd(w => w.B(TF.Cmd.Buy).I(wid).I(1));
            yield return new WaitForSeconds(0.4f);
            bool washerOk = lockedBefore && Meta.I.HasTool(ToolId.Washer);
            PlayerTools.I.SetTool(ToolId.Washer);
            yield return new WaitForSeconds(0.6f);
            washerOk &= PlayerTools.I.tool == ToolId.Washer;
            Log("washer locked before " + lockedBefore + ", owned and selected after " + washerOk);
            Phone.Open();
            Phone.I.GoPublic(2);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("u02_tools_bought");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("u03_washer_hotbar");
            yield return Finish(refused && bought && once && washerOk ? "TOOLS OK" : "TOOLS FAIL");
        }

        /// <summary>Cmd.SellTank: refused while fish live in it, refused away from the shop, sold for its value once empty.</summary>
        public static IEnumerator SellTank()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.money = 3000;
            World.I.S_Meta();
            World.I.Flush();
            var root = World.I.root;
            // a shop tank with fish: refused
            TankRt withFish = null;
            foreach (var t in World.I.tanks.Values) if (t.shop && World.I.CountFish(FC.Tank, t.id) > 0)
            {
                withFish = t;
                break;
            }
            bool refusedFish = true;
            if (withFish != null)
            {
                int n0 = World.I.tanks.Count, m0 = Meta.I.money, wid = withFish.id;
                Cmd(w => w.B(TF.Cmd.SellTank).I(wid));
                yield return new WaitForSeconds(0.4f);
                refusedFish = World.I.tanks.Count == n0 && Meta.I.money == m0;
            }
            Log("tank with fish refused: " + refusedFish + (withFish == null ? " (no stocked tank)" : ""));
            // buy a nano tank, unbox it and sell it again
            int tanksBefore = World.I.tanks.Count;
            int nanoId = ItemDB.TankNano;
            Cmd(w => w.B(TF.Cmd.Buy).I(nanoId).I(1));
            yield return new WaitForSeconds(0.5f);
            var box = FindProp(p => p.def.model == PM.TankBox);
            if (box != null)
            {
                int bxid = box.id;
                var spot = root.TransformPoint(new Vector3(2.5f, 0.05f, 1.6f));
                Cmd(w => w.B(TF.Cmd.Hold).I(bxid));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Place).I(bxid).V(spot).Q(Quaternion.identity).I(-1));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Open).I(bxid).F(0));
                yield return new WaitForSeconds(0.8f);
            }
            TankRt fresh = null;
            foreach (var t in World.I.tanks.Values)
                if (t.shop && World.I.CountFish(FC.Tank, t.id) == 0 && (fresh == null || t.id > fresh.id))
                    fresh = t;
            if (World.I.tanks.Count <= tanksBefore || fresh == null)
            {
                yield return Finish("SELLTANK FAIL (could not set up a new tank)");
                yield break;
            }
            yield return FaceTank(fresh, 1.4f, 0.1f);
            yield return Boot.Shot("v01_new_tank");
            int value =
                (int)(fresh.v.spec.size.x * 120) + BackArt.Get(fresh.v.spec.background).price * 2 / 5 /* (its backdrop goes with it) */,
                mBefore = Meta.I.money, count = World.I.tanks.Count, fid = fresh.id;
            Cmd(w => w.B(TF.Cmd.SellTank).I(fid));
            yield return new WaitForSeconds(0.5f);
            bool sold = World.I.tanks.Count == count - 1 && !World.I.tanks.ContainsKey(fid) && Meta.I.money == mBefore + value;
            Log("sold empty tank: " + sold + " money " + mBefore + " -> " + Meta.I.money + " (value " + value + ") tanks " + count + " -> "
                + World.I.tanks.Count);
            yield return Boot.Shot("v02_tank_sold");
            // away from the shop, client tanks can't be sold
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            bool refusedJob = true;
            if (jt != null)
            {
                int jn = World.I.tanks.Count, jm = Meta.I.money, jid = jt.id;
                Cmd(w => w.B(TF.Cmd.SellTank).I(jid));
                yield return new WaitForSeconds(0.4f);
                refusedJob = World.I.tanks.Count == jn && Meta.I.money == jm;
            }
            Log("client tank refused: " + refusedJob);
            yield return Finish(refusedFish && sold && refusedJob ? "SELLTANK OK" : "SELLTANK FAIL");
        }
    }
}

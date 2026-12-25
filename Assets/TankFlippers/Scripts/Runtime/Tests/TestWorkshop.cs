using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The workshop (cleaning table, glued creations) and setup jobs.</summary>
    public static partial class TestBot
    {
        /// <summary>Workshop (-tf_test workshop): Barnaby's gift, unfold the cleaning table, clamp + scrub + turn,
        /// fold it, Decor Studio glue (refuses grime), a creation in a tank, the sales shelf + a shopper, save/load.</summary>
        public static IEnumerator WorkshopTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            Meta.I.tutorialDone = true;
            Meta.I.xp = Meta.LevelXp[2];
            Meta.I.money = 2000;
            w.S_Meta();
            yield return new WaitForSeconds(0.6f);
            HUD.CloseAllPopups();
            PropRt Find(PM m)
            {
                foreach (var p in w.props.Values) if (p.def.model == m) return p;
                return null;
            }
            var cs = Find(PM.TableCase);
            Log("gift: case " + (cs != null) + ", msg '" + (Meta.I.inbox.Count > 0 ? Meta.I.inbox[0].from : "") + "'"
                + (cs != null && (Meta.I.gifts & 1) != 0 ? "  GIFT OK" : "  GIFT FAIL"));
            if (cs == null) { Application.Quit(); yield break; }

            // ---- unfold in the back room
            var pc = PlayerController.I;
            pc.Teleport(root.TransformPoint(new Vector3(0.8f, 0.05f, -6.5f)), 180, 20);
            yield return new WaitForSeconds(0.3f);
            int cid = cs.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(cid));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("w00_case");
            var tpos = root.TransformPoint(new Vector3(0.8f, 0, -7.6f));
            Cmd(x => x.B(TF.Cmd.Unfold).I(cid).V(tpos).F(180));
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("w01_unfolding");
            yield return new WaitForSeconds(1.2f);
            var table = Find(PM.CleanTable);
            yield return LookFrom(root.TransformPoint(new Vector3(1.9f, 0f, -6.3f)), tpos + Vector3.up * 0.85f);
            yield return Boot.Shot("w02_table");
            Log("unfold: table " + (table != null) + ", case gone " + (Find(PM.TableCase) == null)
                + (table != null && Find(PM.TableCase) == null ? "  UNFOLD OK" : "  UNFOLD FAIL"));
            if (table == null) { Application.Quit(); yield break; }

            // ---- clamp a dirty castle, then work on it
            var castleDef = ItemDB.All.Find(d => d.model == PM.Castle);
            var castle = w.S_SpawnProp(castleDef.id, root.TransformPoint(new Vector3(1.5f, 0, -6.6f)), Quaternion.identity, false, -1, -1,
                77, 220);
            yield return new WaitForSeconds(0.3f);
            int kid = castle.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(kid));
            yield return new WaitForSeconds(0.3f);
            var rot = Quaternion.Euler(0, table.T.eulerAngles.y + 180f, 0);
            var pos = Workshop.PivotFor(castle, Workshop.HoldCentre(table, castle), rot);
            Cmd(x => x.B(TF.Cmd.Place).I(kid).V(pos).Q(rot).I(-1));
            yield return new WaitForSeconds(0.4f);
            bool clamped = Workshop.TableItem(w, table) == castle;
            Log("clamp: in gimbal " + clamped + (clamped ? "  CLAMP OK" : "  CLAMP FAIL"));
            yield return LookFrom(root.TransformPoint(new Vector3(1.3f, 0f, -6.75f)), tpos + Vector3.up * 1.0f);
            yield return Boot.Shot("w03_clamped");
            pc.Teleport(root.TransformPoint(new Vector3(0.8f, 0.05f, -6.7f)), 180, 30);
            yield return new WaitForSeconds(0.2f);
            var tools = PlayerTools.I;
            tools.BeginTable(table, castle);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("w04_worktable");
            float c0 = castle.v.dirt.Clean01;
            var r0 = castle.T.rotation;
            tools.SetTableSpin(true);
            In.FakeLMB = true;
            float t0 = Time.time;
            while (Time.time - t0 < 7f)
            {
                float a = (Time.time - t0) * 5f;
                In.FakeLook = new Vector2(Mathf.Cos(a), Mathf.Sin(a * 1.3f)) * 9f;
                if (Time.time - t0 > 3.5f && Time.time - t0 < 3.55f) tools.TableInput(0, 50); // tip it to reach the top
                if (Mathf.Abs(Time.time - t0 - 2f) < 0.02f) yield return Boot.Shot("w05_scrubbing");
                yield return null;
            }
            In.FakeLMB = false;
            In.FakeLook = Vector2.zero;
            tools.SetTableSpin(false);
            float c1 = castle.v.dirt.Clean01;
            float turned = Quaternion.Angle(r0, castle.T.rotation);
            yield return Boot.Shot("w06_scrubbed");
            tools.EndTable();
            yield return new WaitForSeconds(0.5f);
            Log("table: clean " + c0.ToString("0.00") + " -> " + c1.ToString("0.00") + " in 7 s, turned " + turned.ToString("0")
                + " deg, hits " + tools.tableHits
                + (c1 - c0 > 0.3f && turned > 20f ? "  TABLE OK" : "  TABLE FAIL"));
            // ---- take it off, fold the table up
            Cmd(x => x.B(TF.Cmd.Hold).I(kid));
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.DropAll));
            yield return new WaitForSeconds(0.6f);
            int tid = table.id;
            Cmd(x => x.B(TF.Cmd.Fold).I(tid));
            yield return new WaitForSeconds(0.5f);
            Log("fold: case back " + (Find(PM.TableCase) != null) + ", table gone " + (Find(PM.CleanTable) == null)
                + (Find(PM.TableCase) != null && Find(PM.CleanTable) == null ? "  FOLD OK" : "  FOLD FAIL"));
            if (castle.holder == World.NoOne && w.props.ContainsKey(kid)) w.S_RemoveProp(castle);

            // ---- Decor Studio: refuses grime, then glues three clean pieces into one
            var st = w.info.decoTable;
            var lava = ItemDB.All.Find(d => d.model == PM.LavaRock);
            var stones = ItemDB.All.Find(d => d.model == PM.RiverStone);
            var duck = ItemDB.All.Find(d => d.model == PM.RubberDuck);
            float top = Workshop.DecoTop;
            var dirty = w.S_SpawnProp(lava.id, st.TransformPoint(new Vector3(-0.2f, top, 0.05f)), st.rotation, false, -1, -1, 5, 255);
            w.S_SpawnProp(castleDef.id, st.TransformPoint(new Vector3(0.15f, top, 0.05f)), st.rotation * Quaternion.Euler(0, 180, 0));
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.DecoTable).I(0));
            yield return new WaitForSeconds(0.4f);
            bool refused = Find(PM.Creation) == null && w.props.ContainsKey(dirty.id);
            w.S_RemoveProp(dirty);
            w.S_SpawnProp(lava.id, st.TransformPoint(new Vector3(-0.22f, top, 0.06f)), st.rotation * Quaternion.Euler(0, 30, 0));
            w.S_SpawnProp(stones.id, st.TransformPoint(new Vector3(0.0f, top, 0.18f)), st.rotation);
            // on the castle's roof
            w.S_SpawnProp(duck.id, st.TransformPoint(new Vector3(0.15f, top + 0.2f, 0.05f)), st.rotation * Quaternion.Euler(0, 160, 0));
            yield return new WaitForSeconds(0.3f);
            pc.Teleport(st.TransformPoint(new Vector3(0, 0.05f, 1.1f)), st.eulerAngles.y + 180, 30);
            yield return LookFrom(st.TransformPoint(new Vector3(0.45f, 0f, 1.05f)), st.TransformPoint(new Vector3(0, top + 0.1f, 0.05f)));
            yield return Boot.Shot("w07_deco_before");
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.DecoTable).I(0));
            yield return new WaitForSeconds(0.6f);
            var cr = Find(PM.Creation);
            yield return Boot.Shot("w08_creation");
            Log("glue: refused grime " + refused + ", creation "
                + (cr != null ? Workshop.Name(cr) + " parts " + cr.parts.Count + " $" + Workshop.Value(cr) + " beauty "
                    + Workshop.Beauty(cr)
                    : "none")
                + (refused && cr != null && cr.parts != null && cr.parts.Count == 4 && Workshop.DecoPieces(w).Count == 1 ? "  GLUE OK"
                    : "  GLUE FAIL"));
            if (cr == null) { Application.Quit(); yield break; }
            // into a tank
            int crid = cr.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(crid));
            yield return new WaitForSeconds(0.3f);
            var tank = FirstTank();
            var tp = tank.v.transform.TransformPoint(new Vector3(0.1f, tank.v.baseY, 0));
            int tkid = tank.id;
            Cmd(x => x.B(TF.Cmd.Place).I(crid).V(tp).Q(tank.v.transform.rotation).I(tkid));
            yield return new WaitForSeconds(0.5f);
            yield return FaceTank(tank, 1.1f, 0.05f);
            yield return Boot.Shot("w09_creation_tank");
            Log("creation in tank: tank " + cr.tank + (cr.tank == tank.id ? "  INTANK OK" : "  INTANK FAIL"));

            // ---- sales shelf
            var pumpDef = ItemDB.All.Find(d => d.model == PM.AirPump);
            var heatDef = ItemDB.All.Find(d => d.model == PM.HeaterSmart);
            var pump = w.S_SpawnProp(pumpDef.id, pc.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 0,
                NetBoot.LocalId);
            yield return new WaitForSeconds(0.3f);
            var sl0 = w.info.shelfSlots[4];
            {
                var at0 = sl0.pos + Quaternion.Euler(0, sl0.yaw, 0) * new Vector3(0.3f, 0f, 1.9f);
                at0.y = root.position.y;
                yield return LookFrom(at0, sl0.pos);
                yield return new WaitForSeconds(0.3f);
            } // the server only takes it from someone at the shelf
            int pid = pump.id;
            Cmd(x => x.B(TF.Cmd.Shelve).I(pid).I(0).V(sl0.pos));
            yield return new WaitForSeconds(0.4f);
            var heat = w.S_SpawnProp(heatDef.id, pc.transform.position + Vector3.up, Quaternion.identity, true, -1, -1, 0, 0, -1, 0,
                NetBoot.LocalId);
            yield return new WaitForSeconds(0.3f);
            int hid = heat.id;
            Cmd(x => x.B(TF.Cmd.Shelve).I(hid).I(0).V(w.info.shelfSlots[5].pos));
            yield return new WaitForSeconds(0.4f);
            var slot = w.info.shelfSlots[4];
            var eyeAt = slot.pos + Quaternion.Euler(0, slot.yaw, 0) * new Vector3(0.3f, 0f, 1.9f);
            eyeAt.y = root.position.y;
            yield return LookFrom(eyeAt, slot.pos + Vector3.up * 0.15f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("w10_shelf");
            int pslot = Workshop.ShelfSlotOf(pump);
            Log("shelf: pump slot " + pslot + " price $" + Workshop.ShelfPrice(pump) + ", broken heater slot " + Workshop.ShelfSlotOf(heat)
                + " price $" + Workshop.ShelfPrice(heat)
                + (pslot == 4 && Workshop.ShelfPrice(pump) > 0 && Workshop.ShelfPrice(heat) == 0 ? "  SHELF OK" : "  SHELF FAIL"));
            // a shopper buys the pump
            World.TestShelfShoppers = true;
            int money0 = Meta.I.money;
            bool sold = false;
            for (int tries = 0; tries < 4 && !sold; tries++)
            {
                w.ShopperNow();
                float st0 = Time.time;
                while (Time.time - st0 < 30f && w.props.ContainsKey(pid))
                {
                    if (Time.time - st0 > 9.5f && Time.time - st0 < 9.55f && tries == 0) yield return Boot.Shot("w11_shopper");
                    yield return null;
                }
                sold = !w.props.ContainsKey(pid);
            }
            World.TestShelfShoppers = false;
            Log("sale: sold " + sold + ", +" + (Meta.I.money - money0) + "$"
                + (sold && Meta.I.money > money0 ? "  SALE OK" : "  SALE FAIL"));

            // ---- save + reload the shop: the creation keeps its pieces, the heater stays on its shelf spot
            w.SaveShop();
            w.S_LoadLocation(0, 1);
            w.LoadShop();
            yield return new WaitForSeconds(0.8f);
            var cr2 = Find(PM.Creation);
            PropRt heat2 = null;
            foreach (var p in w.props.Values) if (p.def.id == heatDef.id) heat2 = p;
            Log("persist: creation " + (cr2 != null && cr2.parts != null ? cr2.parts.Count + " parts in tank " + cr2.tank : "lost")
                + ", heater slot " + (heat2 != null ? Workshop.ShelfSlotOf(heat2).ToString() : "lost")
                + (cr2 != null && cr2.parts != null && cr2.parts.Count == 4 && cr2.tank >= 0 && heat2 != null
                    && Workshop.ShelfSlotOf(heat2) == 5 ? "  PERSIST OK"
                    : "  PERSIST FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Setup job (-tf_test setup): a bare, dry client tank; pour the gravel, unbox and install the gear,
        /// decorate, fill, release the bagged fish, wipe the glass; payout.</summary>
        public static IEnumerator SetupTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[3];
            Meta.I.money = 500;
            w.S_Meta();
            yield return new WaitForSeconds(0.3f);
            // the board offers setup jobs now and then
            int setups = 0;
            for (int d = 0; d < 40; d++)
            {
                Jobs.GenerateBoard(Meta.I, new System.Random(d * 13));
                foreach (var o in Meta.I.board) if (o.Setup) setups++;
            }
            Log("setup jobs on 40 boards: " + setups + (setups >= 8 && setups <= 32 ? "  BOARD OK" : "  BOARD FAIL"));
            int loc = int.Parse(Boot.Arg("loc", "4"));
            Meta.I.xp = Meta.LevelXp[Mathf.Max(3, Locations.Def(loc).level - 1)];
            var j = Jobs.MakeSetup(loc, new System.Random(5));
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            HUD.CloseAllPopups();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.7f);
            yield return Boot.Shot("n01_board");
            Phone.I.Close();
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var info = w.info;
            var vr = Quaternion.Euler(0, info.vanYaw, 0);
            yield return LookFrom(w.root.TransformPoint(info.van + vr * new Vector3(-4.2f, 0, 2.6f)),
                w.root.TransformPoint(info.van + vr * new Vector3(-2.0f, 0, -0.3f)));
            yield return Boot.Shot("n02_van");
            var tanks = new System.Collections.Generic.List<TankRt>(w.tanks.Values);
            bool bare = true;
            foreach (var t in tanks) if (t.gravelOut < 0.99f || t.level > 0.01f) bare = false;
            int fishIn0 = 0;
            foreach (var f in w.fish.Values) if (f.c == FC.Tank) fishIn0++;
            yield return FaceTank(tanks[0], 1.2f, 0f);
            yield return Boot.Shot("n03_bare");
            Log("tanks " + tanks.Count + " bare+dry " + bare + ", fish already in tanks " + fishIn0 + ", props " + w.props.Count);
            // 1) gravel
            var bags = new System.Collections.Generic.List<PropRt>();
            foreach (var p in w.props.Values) if (p.def.substrate >= 0) bags.Add(p);
            for (int i = 0; i < tanks.Count && i < bags.Count; i++)
            {
                int pid = bags[i].id, tid = tanks[i].id;
                yield return FaceTank(tanks[i], 1.0f, 0f);
                Cmd(x => x.B(TF.Cmd.Hold).I(pid));
                yield return new WaitForSeconds(0.25f);
                Cmd(x => x.B(TF.Cmd.Pour).I(pid).I(tid));
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(2.8f);
            yield return Boot.Shot("n04_gravel");
            // ... and the client's backdrop (the wrong one is refused)
            int upN = 0;
            foreach (var bt in tanks)
                foreach (var bp in new System.Collections.Generic.List<PropRt>(w.props.Values))
                {
                    if (bp.def.backdrop < 0 || bt.v.spec.background != 0) continue;
                    int bpid = bp.id, btid = bt.id;
                    yield return FaceTank(bt, 1.0f, 0f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(bpid));
                    yield return new WaitForSeconds(0.25f);
                    Cmd(x => x.B(TF.Cmd.Backdrop).I(bpid).I(btid));
                    yield return new WaitForSeconds(0.5f);
                    if (w.props.ContainsKey(bpid))
                    {
                        var sp0 = w.root.TransformPoint(info.van) + Vector3.up;
                        Cmd(x => x.B(TF.Cmd.Place).I(bpid).V(sp0).Q(Quaternion.identity).I(-1));
                        yield return new WaitForSeconds(0.2f);
                    }
                    else upN++;
                }
            Log("backdrops up " + upN + "/" + tanks.Count + (upN == tanks.Count ? "  SETUPBACK OK" : "  SETUPBACK FAIL"));
            yield return Boot.Shot("n04b_backdrop");
            // 2) unbox everything, install the gear, decorate
            var pkgs = new System.Collections.Generic.List<PropRt>();
            foreach (var p in w.props.Values) if (p.def.model == PM.Package) pkgs.Add(p);
            foreach (var pk in pkgs)
            {
                int pid = pk.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(pid));
                yield return new WaitForSeconds(0.2f);
                Cmd(x => x.B(TF.Cmd.Open).I(pid).F(0));
                yield return new WaitForSeconds(0.25f);
            }
            int installed = 0, placed = 0;
            foreach (var t in tanks)
            {
                yield return FaceTank(t, 1.0f, 0f);
                foreach (EquipType et in new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump,
                    EquipType.Skimmer })
                {
                    var eq = FindProp(p => p.def.cat == ItemCat.Equipment && p.def.equip == et && p.tank < 0 && p.holder == World.NoOne);
                    if (eq == null) continue;
                    int eid = eq.id, tid = t.id;
                    Cmd(x => x.B(TF.Cmd.Hold).I(eid));
                    yield return new WaitForSeconds(0.2f);
                    Cmd(x => x.B(TF.Cmd.Install).I(eid).I(tid));
                    yield return new WaitForSeconds(0.3f);
                    if (w.props.TryGetValue(eid, out var e2) && e2.tank == tid) installed++;
                }
            }
            int k = 0;
            foreach (var p in new System.Collections.Generic.List<PropRt>(w.props.Values))
            {
                if (p.tank >= 0 || p.holder != World.NoOne || (p.def.cat != ItemCat.Decor && p.def.cat != ItemCat.Plant)) continue;
                var t = tanks[k % tanks.Count];
                k++;
                int did = p.id, tid = t.id;
                var pos = t.v.LocalToWorld(new Vector3((k % 3 - 1) * t.v.spec.size.x * 0.28f, t.v.baseY + 0.02f, -t.v.spec.size.z * 0.12f));
                Cmd(x => x.B(TF.Cmd.Hold).I(did));
                yield return new WaitForSeconds(0.2f);
                Cmd(x => x.B(TF.Cmd.Place).I(did).V(pos).Q(t.v.transform.rotation * Quaternion.Euler(0, k * 70, 0)).I(tid));
                yield return new WaitForSeconds(0.3f);
                if (w.props.TryGetValue(did, out var d2) && d2.tank == tid) placed++;
            }
            yield return new WaitForSeconds(0.4f);
            Log("installed " + installed + ", decor placed " + placed + "/" + j.decorWanted + ", progress pour "
                + Meta.I.prog[(int)Task.Pour].ToString("0.00") + " install " + Meta.I.prog[(int)Task.Install].ToString("0.00") + " decor "
                + Meta.I.prog[(int)Task.Rearrange].ToString("0.00"));
            // 3) water: try releasing a bag into a dry tank first (refused), then fill
            var bag0 = FindProp(p => p.def.model == PM.FishBag);
            bool refusedDry = false;
            if (bag0 != null)
            {
                int bid = bag0.id, tid = tanks[0].id;
                Cmd(x => x.B(TF.Cmd.Hold).I(bid));
                yield return new WaitForSeconds(0.2f);
                Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(tid));
                yield return new WaitForSeconds(0.3f);
                refusedDry = w.props.ContainsKey(bid);
                Cmd(x => x.B(TF.Cmd.DropAll));
                yield return new WaitForSeconds(0.2f);
            }
            yield return GrabHose(j.water == Water.Salt ? 1 : 0);
            foreach (var t in tanks)
            {
                int tid = t.id;
                for (float tt = 0; tt < 12f && t.level < 0.95f; tt += 0.25f)
                {
                    Cmd(x => x.B(TF.Cmd.Water).I(tid).F(0.25f).B((byte)j.water));
                    yield return new WaitForSeconds(0.25f);
                }
            }
            Cmd(x => x.B(TF.Cmd.HoseDrop).B((byte)(j.water == Water.Salt ? 1 : 0)));
            yield return new WaitForSeconds(0.3f);
            // 4) fish: a bag per tank in turn
            int bi = 0;
            foreach (var bag in new System.Collections.Generic.List<PropRt>(w.props.Values))
            {
                if (bag.def.model != PM.FishBag) continue;
                var t = tanks[bi++ % tanks.Count];
                int bid = bag.id, tid = t.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(bid));
                yield return new WaitForSeconds(0.2f);
                Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(tid));
                yield return new WaitForSeconds(0.3f);
            }
            // 5) wipe the fingerprints off (outer glass)
            foreach (var t in tanks) foreach (var pane in t.v.panes)
                if (pane != null) pane.ClearLayer(1);
            yield return new WaitForSeconds(1.5f);
            yield return FaceTank(tanks[0], 1.3f, 0f);
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot("n05_done");
            var pr = Meta.I.prog;
            Log("progress pour " + pr[(int)Task.Pour].ToString("0.00") + " decor " + pr[(int)Task.Rearrange].ToString("0.00") + " install "
                + pr[(int)Task.Install].ToString("0.00") + " refill " + pr[(int)Task.Refill].ToString("0.00")
                + " stock " + pr[(int)Task.Stock].ToString("0.00") + " glass " + pr[(int)Task.GlassOut].ToString("0.00") + " = "
                + w.JobCompletion().ToString("0.00") + ", dry bag refused " + refusedDry
                + (bare && fishIn0 == 0 && refusedDry && w.JobCompletion() > 0.97f ? "  SETUP OK" : "  SETUP FAIL"));
            int money0 = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("n06_payout");
            HUD.CloseAllPopups();
            Log("payout +" + (Meta.I.money - money0) + " (job $" + j.pay + "), home " + (w.locId == 0)
                + (w.locId == 0 && Meta.I.money - money0 >= j.pay * 0.9f ? "  SETUPPAY OK" : "  SETUPPAY FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}

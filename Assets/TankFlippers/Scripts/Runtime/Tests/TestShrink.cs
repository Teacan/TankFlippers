using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The shrink ray: tiny divers, alone and carried by a friend, and what they can drive.</summary>
    public static partial class TestBot
    {
        // ================================================================== shrink ray + tiny diver (solo)
        static IEnumerator TinyLook(Vector3 eye, Vector3 target)
        {
            var d = target - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            PlayerController.I.Teleport(eye - Vector3.up * NetPlayer.EyeH * PlayerController.I.TinyS, yaw, pitch);
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>The local tiny diver swims up to every snail / crust lump in tank `t` and holds LMB until it's gone.</summary>
        static IEnumerator ClearGrowths(TankRt t, string shotSnail, string shotCrust, System.Action<int> done)
        {
            var w = World.I;
            var tv = t.v;
            int removed = 0, snailShot = 0, crustShot = 0;
            var list = new List<GrowthRt>();
            foreach (var g in w.growths.Values) if (g.tank == t.id) list.Add(g);
            foreach (var g in list)
            {
                if (g.v == null) continue;
                var c = g.v.Centre;
                var n = tv.transform.TransformDirection(g.nrm).normalized;
                var eye = c + n * 0.085f + Vector3.up * 0.015f;
                yield return TinyLook(eye, c);
                yield return TinyLook(eye, g.v != null ? g.v.Centre : c);
                bool snail = g.kind == World.Snail;
                // snails come off with the brush, crust needs the diver's pickaxe (or drill)
                PlayerTools.I.SetTool(snail ? ToolId.Brush : ToolId.Pickaxe);
                yield return new WaitForSeconds(0.3f);
                In.FakeLMB = true;
                float tt = 0;
                bool shot = false;
                while (w.growths.ContainsKey(g.id) && tt < 4f)
                {
                    tt += Time.deltaTime;
                    if (g.v != null && !PlayerTools.SnailHeld) PlayerController.I.LookAtPoint(g.v.Centre);
                    // (the hand rocks it from side to side, as the mouse does)
                    if (snail)
                        In.FakeLook = new Vector2(Mathf.Cos(tt * 11f), Mathf.Sin(tt * 5f) * 0.3f)
                            * (150f * Time.deltaTime / (Options.Sens * 0.06f));
                    // the crust shot right as the pick lands (chunks flying)
                    bool moment = snail ? PlayerTools.I.SnailLoose > 0.45f && Mathf.Abs(PlayerTools.SnailPull.x) > 0.55f
                        : PlayerTools.Drilling ? tt > 0.5f
                        : PlayerTools.PickPhase >= PlayerTools.PickHit && PlayerTools.PickPhase < PlayerTools.PickHit + 0.12f && tt > 0.9f;
                    if (!shot && moment && (snail ? snailShot == 0 : crustShot == 0))
                    {
                        shot = true;
                        yield return Boot.Shot(snail ? shotSnail : shotCrust);
                        if (snail) snailShot++; else crustShot++;
                    }
                    yield return null;
                }
                In.FakeLMB = false;
                In.FakeLook = Vector2.zero;
                bool gone = !w.growths.ContainsKey(g.id);
                if (gone) removed++;
                Log((snail ? "snail " : "crust ") + g.id + (gone ? " removed in " + tt.ToString("0.00") + " s"
                    : " STILL THERE (target " + PlayerTools.I.TinyTarget + ")"));
                yield return new WaitForSeconds(0.3f);
            }
            done(removed);
        }

        // ---- multiplayer: the host shrinks the client, carries them to a tank and drops them in; the client cleans
        static TankRt WetTank()
        {
            TankRt t = null;
            foreach (var tk in World.I.tanks.Values)
                if (tk.v != null && !tk.v.spec.Pond && tk.level > 0.5f && (t == null || tk.v.spec.size.x > t.v.spec.size.x))
                    t = tk;
            return t;
        }

        public static IEnumerator ShrinkHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            // (a customer once stood between the host and the tank)
            yield return WaitGame();
            World.I.TestHoldNpc = true;
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(3f);
            var w = World.I;
            NetPlayer friend = null;
            foreach (var p in NetPlayer.All) if (p != NetPlayer.Local) friend = p;
            var t = WetTank();
            if (friend == null || t == null) { yield return Finish("SHRINKLAN FAIL (no friend / tank)"); yield break; }
            // still building the town (3-5 s)
            t0 = 0;
            while (!friend.Arrived && t0 < 20) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
            ulong fid = friend.OwnerClientId;
            w.S_SpawnGrowth(t, World.Snail, 1f);
            w.S_SpawnGrowth(t, World.Snail, 1f);
            w.S_SpawnGrowth(t, World.Crust, 0.7f);
            int g0 = w.GrowthCount(t.id);
            // stand 2.5 m from the friend and zap
            var fp = friend.transform.position;
            var me = fp + (NetPlayer.Local.transform.position - fp).normalized * 2.5f;
            me.y = fp.y;
            yield return LookFrom(me, fp + Vector3.up * 1.0f);
            PlayerTools.I.SetTool(ToolId.Shrink);
            yield return new WaitForSeconds(0.8f);
            In.FakeLMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.1f);
            yield return Boot.Shot("mp01_zap");
            yield return new WaitForSeconds(1.0f);
            bool zapped = w.TinyState(fid) == World.TinyFloor;
            // walk up and pick them up
            var fp2 = friend.transform.position;
            var me2 = fp2 + (me - fp2).normalized * 1.0f;
            me2.y = fp2.y;
            yield return LookFrom(me2, fp2 + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.3f);
            string pickPrompt = PlayerTools.I.prompt;
            yield return Boot.Shot("mp02_tiny_on_floor");
            Cmd(x => x.B(TF.Cmd.Tiny).B(2).U(fid).I(0).F(0));
            yield return new WaitForSeconds(0.8f);
            bool carried = w.TinyState(fid) == World.TinyCarried && w.CarriedBy(NetBoot.LocalId) == fid;
            yield return Boot.Shot("mp03_carry");
            // [RMB] throws them: they sail off and land on the floor, then get picked up again
            yield return new WaitForSeconds(0.8f);
            var held0 = friend.transform.position;
            Cmd(x => x.B(TF.Cmd.Tiny).B(8).U(fid).I(-1).F(0));
            yield return new WaitForSeconds(1.8f);
            var landed = friend.transform.position;
            float flew = new Vector2(landed.x - held0.x, landed.z - held0.z).magnitude;
            bool thrown = w.TinyState(fid) != World.TinyCarried && w.CarriedBy(NetBoot.LocalId) == World.NoOne && flew > 0.5f;
            Log("thrown: state " + w.TinyState(fid) + " flew " + flew.ToString("0.00") + " m");
            yield return Boot.Shot("mp03b_thrown");
            if (w.TinyState(fid) == World.TinyFloor)
            {
                var fp3 = friend.transform.position;
                var me3 = fp3 + (NetPlayer.Local.transform.position - fp3).normalized * 1.0f;
                me3.y = fp3.y;
                yield return LookFrom(me3, fp3 + Vector3.up * 0.05f);
                Cmd(x => x.B(TF.Cmd.Tiny).B(2).U(fid).I(0).F(0));
                yield return new WaitForSeconds(0.8f);
            }
            carried = carried && thrown && w.TinyState(fid) == World.TinyCarried;
            // to the tank and in
            yield return FaceTank(t, 0.9f, 0.1f);
            yield return new WaitForSeconds(0.4f);
            string dropPrompt = PlayerTools.I.prompt;
            yield return Boot.Shot("mp04_at_tank");
            int tid = t.id;
            Cmd(x => x.B(TF.Cmd.Tiny).B(3).U(0).I(tid).F(0));
            yield return new WaitForSeconds(1.0f);
            bool inTank = w.TinyState(fid) == World.TinyTank;
            Log("zapped " + zapped + " pick prompt '" + pickPrompt + "' carried " + carried + " drop prompt '" + dropPrompt + "' in tank "
                + inTank);
            // watch them work
            float t1 = 0;
            bool watched = false;
            while (w.GrowthCount(t.id) > 0 && t1 < 30)
            {
                t1 += Time.deltaTime;
                if (!watched && t1 > 2.2f)
                {
                    watched = true;
                    // look straight at the diver through the glass
                    var fpos = friend.transform.position + Vector3.up * 0.06f;
                    var fl = t.v.transform.InverseTransformPoint(fpos);
                    var eye = t.v.transform.TransformPoint(new Vector3(fl.x * 0.6f, fl.y + 0.1f, t.v.spec.size.z * 0.5f + 0.45f));
                    var d = fpos - eye;
                    PlayerController.I.Teleport(new Vector3(eye.x, NetPlayer.Local.transform.position.y, eye.z),
                        Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                    yield return new WaitForSeconds(0.3f);
                    Log("friend at " + friend.transform.position + " scale " + friend.scale.ToString("0.000") + " inside "
                        + t.v.InsideTank(friend.transform.position, 0f));
                    yield return Boot.Shot("mp05_watch");
                }
                yield return null;
            }
            int left = w.GrowthCount(t.id);
            t1 = 0;
            while (w.TinyState(fid) != 0 && t1 < 20) { t1 += Time.deltaTime; yield return null; }
            bool outAgain = w.TinyState(fid) == 0;
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("mp06_out");
            Log("growths " + g0 + " -> " + left + ", climbed out " + outAgain);
            yield return new WaitForSeconds(3f);
            yield return Finish(zapped && carried && inTank && left == 0 && outAgain && pickPrompt.Contains("Pick up")
                && dropPrompt.Contains("Drop") ? "SHRINKLAN OK"
                : "SHRINKLAN FAIL");
        }

        public static IEnumerator ShrinkJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(2);
            yield return new WaitForSeconds(float.Parse(Boot.Arg("joindelay", "6"), System.Globalization.CultureInfo.InvariantCulture));
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            var w = World.I;
            ulong me = NetBoot.LocalId;
            float t = 0;
            while (w.TinyState(me) != World.TinyFloor && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot("mpc1_tiny");
            t = 0;
            while (w.TinyState(me) != World.TinyCarried && t < 20) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("mpc2_carried");
            t = 0;
            while (w.TinyState(me) != World.TinyTank && t < 20) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.2f);
            bool inTank = w.TinyState(me) == World.TinyTank;
            yield return Boot.Shot("mpc3_in_tank");
            // swim a lap so the host sees the stroke animation
            In.FakeMove = new Vector2(0.35f, 1f);
            yield return new WaitForSeconds(2.4f);
            In.FakeMove = Vector2.zero;
            TankRt tank = null;
            if (inTank) w.tanks.TryGetValue(w.TinyOf(me).tank, out tank);
            int removed = 0;
            if (tank != null) yield return ClearGrowths(tank, "mpc4_snail", "mpc5_crust", n => removed = n);
            yield return new WaitForSeconds(1.5f);
            Cmd(x => x.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.5f);
            bool outOk = w.TinyState(me) == 0;
            yield return Boot.Shot("mpc6_out");
            Log("client in tank " + inTank + " removed " + removed + " out " + outOk);
            Log(inTank && removed >= 3 && outOk ? "SHRINKJOIN OK" : "SHRINKJOIN FAIL");
            t = 0;
            while (World.I != null && t < 20) { t += Time.deltaTime; yield return null; }
            Application.Quit();
        }

        public static IEnumerator ShrinkTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            TankRt t = null;
            foreach (var tk in w.tanks.Values)
                if (tk.v != null && !tk.v.spec.Pond && tk.level > 0.5f && (t == null || tk.v.spec.size.x > t.v.spec.size.x))
                    t = tk;
            if (t == null) { yield return Finish("SHRINK FAIL (no tank)"); yield break; }
            var tv = t.v;
            // the front glass (the side FaceTank looks at) gets algae on the inside
            var frontP = tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y * 0.5f, tv.spec.size.z * 0.5f));
            DirtSurface pane = null;
            float pd = 99;
            foreach (var pn in tv.panes) if (pn != null && Vector3.Distance(pn.transform.position, frontP) < pd)
            {
                pd = Vector3.Distance(pn.transform.position, frontP);
                pane = pn;
            }
            pane.ClearLayer(1);
            pane.Generate(4242, 0.45f, DirtKind.Algae, 0, true);
            for (int i = 0; i < 2; i++) w.S_SpawnGrowth(t, World.Snail, 1f);
            for (int i = 0; i < 2; i++) w.S_SpawnGrowth(t, World.Crust, 0.8f);
            int g0 = w.GrowthCount(t.id);
            Log("growths " + g0 + " in tank " + t.id + " size " + tv.spec.size);
            yield return FaceTank(t, 1.2f, -0.05f);
            yield return Boot.Shot("sh00_growth");
            PlayerTools.I.SetTool(ToolId.Shrink);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("sh01_gun");
            // solo: RMB at the tank shrinks you and dives in
            In.FakeRMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.12f);
            yield return Boot.Shot("sh02_zap");
            yield return new WaitForSeconds(1.2f);
            bool dove = w.TinyState(NetBoot.LocalId) == World.TinyTank;
            Log("dove " + dove + " scale " + PlayerController.I.TinyS.ToString("0.000") + " underwater " + PlayerController.Underwater
                + " eye " + PlayerController.Cam.transform.position);
            yield return Boot.Shot("sh03_inside");
            // the cleaning tools come along into the tank
            var av = PlayerTools.I.Available();
            bool toolsOk = av.Contains(ToolId.Sponge) && av.Contains(ToolId.Brush) && av.Contains(ToolId.GravelVac)
                && av.Contains(ToolId.Pickaxe) && !av.Contains(ToolId.Shrink);
            Log("tiny tools " + string.Join(",", av));
            bool uwOk = Underwater.PassActive && Underwater.Amount > 0.9f;
            Log("underwater pass " + Underwater.PassActive + " amount " + Underwater.Amount.ToString("0.00"));
            // swim forward a bit: arm strokes
            In.FakeMove = new Vector2(0, 1f);
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot("sh03b_swim");
            yield return new WaitForSeconds(0.35f);
            yield return Boot.Shot("sh03c_swim");
            In.FakeMove = Vector2.zero;
            // the look: up at the surface from below, and across the tank
            {
                var midL = new Vector3(0, tv.glassBottom + 0.12f, 0.05f);
                var eyeW = tv.transform.TransformPoint(midL);
                yield return TinyLook(eyeW, tv.transform.TransformPoint(midL + new Vector3(0.12f, 0.5f, -0.1f)));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("sh03d_up");
                yield return TinyLook(tv.transform.TransformPoint(new Vector3(tv.spec.size.x * 0.4f, tv.glassBottom + 0.16f, 0.1f)),
                    tv.transform.TransformPoint(new Vector3(-tv.spec.size.x * 0.4f, tv.glassBottom + 0.1f, -0.05f)));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("sh03e_across");
            }
            Log("swimming " + PlayerController.I.Swimming + " stroke " + PlayerController.I.StrokeAmt.ToString("0.00"));
            // pull every snail, chip every crust
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return new WaitForSeconds(0.4f);
            toolsOk &= PlayerTools.I.tool == ToolId.Brush;
            int removed = 0;
            yield return ClearGrowths(t, "sh04_snail", "sh05_crust", n => removed = n);
            // the mini drill (an upgrade) grinds a big crust away faster than the pickaxe
            w.S_SpawnGrowth(t, World.Crust, 1f);
            var drillDef = ItemDB.All.Find(d => d.cat == ItemCat.Tool && d.tool == ToolId.Pickaxe && d.tier == 2);
            if (drillDef != null && !Meta.I.upgrades.Contains(drillDef.id)) Meta.I.upgrades.Add(drillDef.id);
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return new WaitForSeconds(0.2f);
            int drilled = 0;
            yield return ClearGrowths(t, "sh05b_drill_snail", "sh05c_drill", n => drilled = n);
            Log("drill removed " + drilled + " (tier " + Meta.I.ToolTier(ToolId.Pickaxe) + ")");
            toolsOk &= drilled == 1;
            // the diver can't leave the water: pushed out through the glass or up into the air, it's back inside at once
            bool stayIn = true;
            foreach (var outP in new[] { new Vector3(tv.spec.size.x * 0.5f + 0.2f, tv.glassBottom + 0.1f, 0),
                new Vector3(0, tv.WaterTopLocal + 0.4f, 0), new Vector3(0, tv.glassBottom + 0.1f, tv.spec.size.z * 0.5f + 0.3f) })
            {
                PlayerController.I.Teleport(tv.transform.TransformPoint(outP), tv.transform.eulerAngles.y, 0);
                yield return null;
                yield return null;
                var lp = tv.transform.InverseTransformPoint(PlayerController.I.transform.position);
                bool inside = Mathf.Abs(lp.x) < tv.spec.size.x * 0.5f && Mathf.Abs(lp.z) < tv.spec.size.z * 0.5f && lp.y < tv.WaterTopLocal;
                Log("pushed to " + outP + " -> " + lp + (inside ? " inside" : " OUTSIDE"));
                stayIn &= inside;
            }
            toolsOk &= stayIn;
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.4f);
            toolsOk &= PlayerTools.I.tool == ToolId.Sponge;
            // scrub the front glass from inside
            long before = pane.LayerSum(0);
            var pc0 = tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y * 0.42f, tv.spec.size.z * 0.5f));
            var inward = -tv.transform.forward;
            yield return TinyLook(pc0 + inward * 0.075f, pc0);
            In.FakeLMB = true;
            float st = 0;
            bool sshot = false;
            while (st < 4f)
            {
                st += Time.deltaTime;
                var tgt = pc0 + tv.transform.right * Mathf.Sin(st * 2.2f) * 0.07f + Vector3.up * Mathf.Sin(st * 3.1f) * 0.04f;
                PlayerController.I.LookAtPoint(tgt);
                if (!sshot && st > 1.5f) { sshot = true; yield return Boot.Shot("sh06_scrub"); }
                yield return null;
            }
            In.FakeLMB = false;
            long after = pane.LayerSum(0);
            Log("inner glass dirt " + before + " -> " + after);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("sh06b_scrubbed");
            // swim up and climb out
            var top = tv.transform.TransformPoint(new Vector3(0, tv.WaterTopLocal + 0.05f, 0));
            PlayerController.I.Teleport(top, tv.transform.eulerAngles.y, 0);
            yield return new WaitForSeconds(0.4f);
            bool surf = PlayerController.I.AtSurface;
            yield return Boot.Shot("sh07_surface");
            Cmd(x => x.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.2f);
            var pos = PlayerController.I.transform.position;
            bool outOk = w.TinyState(NetBoot.LocalId) == 0 && PlayerController.I.TinyS > 0.99f
                && !tv.InsideTank(pos + Vector3.up * 0.3f, 0f);
            Log("surface " + surf + " out " + outOk + " pos " + pos + " tank " + tv.transform.position + " camfwd "
                + PlayerController.Cam.transform.forward + " campos " + PlayerController.Cam.transform.position);
            yield return Boot.Shot("sh08_out");
            // shrunk on top of the tank: you fall in and swim (you used to walk along the bottom)
            w.TestTinyFloor(NetBoot.LocalId);
            yield return new WaitForSeconds(0.8f);
            PlayerController.I.Teleport(tv.transform.TransformPoint(new Vector3(0.05f, tv.glassBottom + tv.spec.size.y + 0.05f,
                tv.spec.size.z * 0.36f)), tv.transform.eulerAngles.y, 30f);
            float ft = 0;
            while (ft < 3f && w.TinyState(NetBoot.LocalId) != World.TinyTank)
            {
                ft += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            bool fellSwim = w.TinyState(NetBoot.LocalId) == World.TinyTank && PlayerController.I.Swimming;
            Log("fell in from the top: state " + w.TinyState(NetBoot.LocalId) + " swimming " + PlayerController.I.Swimming + " after "
                + ft.ToString("0.0") + " s");
            yield return Boot.Shot("sh09_fell_in");
            Cmd(x => x.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.2f);
            // growth over time + the save keeps it
            w.S_GrowNow(t, 3);
            int grown = w.GrowthCount(t.id);
            // (the shop's other tank grows its own by now)
            int everywhere = 0;
            foreach (var g in w.growths.Values) everywhere++;
            Log("grown " + grown + ", in all tanks " + everywhere);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Session.Host(3, false);
            yield return WaitGame();
            int loaded = 0;
            foreach (var g in World.I.growths.Values) loaded++;
            Log("after reload " + loaded);
            bool uwOff = !Underwater.PassActive;
            Log("tools ok " + toolsOk + " underwater on " + uwOk + " off after " + uwOff);
            bool ok = dove && toolsOk && uwOk && uwOff && removed == g0 && after < before * 0.995f && surf && outOk && fellSwim && grown > 0
                && loaded == everywhere; // the tiny sponge cleans a sponge-sized patch
            yield return Finish(ok ? "SHRINK OK" : "SHRINK FAIL");
        }

        // ================================================================== tiny divers drive decor; chests open
        /// <summary>Solo: shrink into the biggest shop tank, drive the Sunken Car across the gravel (rd01..rd03), row the
        /// Sunken Rowboat up to the surface and park it there (rd04..rd05), open and shut the Treasure Chest (rd06..rd07).
        /// Prints RIDE / AFLOAT / CHEST OK or FAIL, then RIDES OK / FAIL.</summary>
        public static IEnumerator RideTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            var t = WetTank();
            if (t == null) { yield return Finish("RIDES FAIL (no tank)"); yield break; }
            var tv = t.v;
            var tt = tv.transform;
            var sz = tv.spec.size;
            Log("tank " + t.id + " size " + sz + " water top " + tv.WaterTopLocal.ToString("0.000") + " base "
                + tv.baseY.ToString("0.000"));
            // in: shrunk on the floor, then dropped in from above (you fall in and swim)
            w.TestTinyFloor(NetBoot.LocalId);
            yield return new WaitForSeconds(0.8f);
            PlayerController.I.Teleport(tt.TransformPoint(new Vector3(0, tv.glassBottom + sz.y + 0.05f, sz.z * 0.36f)), tt.eulerAngles.y,
                30f);
            float ft = 0;
            while (ft < 3f && w.TinyState(NetBoot.LocalId) != World.TinyTank)
            {
                ft += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            if (w.TinyState(NetBoot.LocalId) != World.TinyTank)
            {
                yield return Finish("RIDES FAIL (not in the tank)");
                yield break;
            }

            ItemDef DefOf(PM m) => ItemDB.All.Find(d => d.model == m);
            // a vehicle on the gravel at tank-local (x, z), its nose along heading h (relative to the tank)
            PropRt Put(PM m, float x, float z, float h)
            {
                var k = Rides.KindOf(m);
                var rot = Quaternion.Euler(0, tt.eulerAngles.y + h + k.yawOff, 0) * (k.mode == RideMode.None ? Quaternion.identity : k.fix);
                return w.S_SpawnProp(DefOf(m).id, tt.TransformPoint(new Vector3(x, tv.baseY, z)), rot, false, t.id, -1);
            }
            IEnumerator Board(PropRt p)
            {
                PlayerController.I.Teleport(p.T.position + Vector3.up * 0.1f, tt.eulerAngles.y, 20f);
                yield return new WaitForSeconds(0.3f);
                int pid = p.id;
                Cmd(x => x.B(TF.Cmd.Tiny).B(9).U(0).I(pid).F(0));
                float bt = 0;
                while (bt < 1.5f && !Rides.Driving) { bt += Time.deltaTime; yield return null; }
            }

            // ---- the car: drive it across the tank
            float x0 = -sz.x * 0.3f;
            var car = Put(PM.SunkenCar, x0, sz.z * 0.05f, 90f);
            yield return new WaitForSeconds(0.4f);
            Log("car radius " + Rides.Radius(car).ToString("0.000") + " kind " + Rides.KindOf(car).mode);
            yield return Board(car);
            bool boarded = Rides.Driving && w.RiderOf(car.id) == NetBoot.LocalId && w.RideOf(NetBoot.LocalId) == car.id;
            Log("car boarded " + boarded);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("rd01_car_in");
            var c0 = car.T.position;
            In.FakeMove = new Vector2(0, 1f);
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot("rd02_drive");
            In.FakeMove = new Vector2(0.6f, 1f); // a bend
            yield return new WaitForSeconds(0.7f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            float moved = Vector3.Distance(c0, car.T.position);
            int cid = car.id;
            Cmd(x => x.B(TF.Cmd.Tiny).B(11).U(0).I(0).F(0));
            yield return new WaitForSeconds(0.08f);
            yield return Boot.Shot("rd03_honk");
            var parked = car.T.position;
            Rides.I.GetOut();
            yield return new WaitForSeconds(0.6f);
            bool out1 = !Rides.Driving && w.RiderOf(cid) == World.NoOne && w.RideOf(NetBoot.LocalId) < 0 && car.holder == World.NoOne
                && car.tank == t.id;
            float drift = Vector3.Distance(parked, car.T.position);
            bool rideOk = boarded && moved > 0.04f && out1 && drift < 0.03f && w.TinyState(NetBoot.LocalId) == World.TinyTank;
            Log("car moved " + moved.ToString("0.000") + " m, out " + out1 + ", parked drift " + drift.ToString("0.000")
                + (rideOk ? "  RIDE OK" : "  RIDE FAIL"));

            // ---- the rowboat: climb in, it rises to the surface; get out, it stays afloat
            var boat = Put(PM.Rowboat, x0, -sz.z * 0.05f, 0f);
            yield return new WaitForSeconds(0.4f);
            Log("boat radius " + Rides.Radius(boat).ToString("0.000") + " kind " + Rides.KindOf(boat).mode);
            yield return Board(boat);
            bool boatIn = Rides.Driving && w.RiderOf(boat.id) == NetBoot.LocalId;
            yield return new WaitForSeconds(2.4f);
            float topL = tv.WaterTopLocal;
            float by = tt.InverseTransformPoint(boat.T.position).y;
            bool rose = by > tv.baseY + 0.05f && Mathf.Abs(by - topL) < 0.06f;
            Log("boat in " + boatIn + " y " + by.ToString("0.000") + " water top " + topL.ToString("0.000") + " rose " + rose);
            yield return Boot.Shot("rd04_boat");
            In.FakeMove = new Vector2(0.4f, 1f);
            yield return new WaitForSeconds(1f);
            In.FakeMove = Vector2.zero;
            int bid = boat.id;
            Rides.I.GetOut();
            yield return new WaitForSeconds(1.5f);
            float by2 = tt.InverseTransformPoint(boat.T.position).y;
            bool afloatOk = boatIn && rose && boat.count == 1 && w.RiderOf(bid) == World.NoOne && Mathf.Abs(by2 - tv.WaterTopLocal) < 0.06f;
            Log("parked boat count " + boat.count + " y " + by2.ToString("0.000") + (afloatOk ? "  AFLOAT OK" : "  AFLOAT FAIL"));
            yield return TinyLook(tt.TransformPoint(tt.InverseTransformPoint(boat.T.position) + new Vector3(0.12f, -0.06f, 0.1f)),
                boat.T.position);
            yield return Boot.Shot("rd05_parked");

            // ---- the treasure chest: the diver opens it and shuts it
            // on the free spot farthest from the parked car and boat
            Vector2 best = Vector2.zero;
            float bestD = -1;
            foreach (var cand in new[] { new Vector2(0.3f, 0.25f), new Vector2(0.3f, -0.25f), new Vector2(-0.3f, 0.25f),
                new Vector2(-0.3f, -0.25f), new Vector2(0, 0.25f), new Vector2(0, -0.25f) })
            {
                var cl = new Vector3(cand.x * sz.x, tv.baseY, cand.y * sz.z);
                var carL = tt.InverseTransformPoint(car.T.position);
                var boatL = tt.InverseTransformPoint(boat.T.position);
                float d = Mathf.Min(new Vector2(cl.x - carL.x, cl.z - carL.z).magnitude,
                    new Vector2(cl.x - boatL.x, cl.z - boatL.z).magnitude);
                if (d > bestD) { bestD = d; best = cand; }
            }
            var chest = Put(PM.TreasureChest, best.x * sz.x, best.y * sz.z, 0f);
            yield return new WaitForSeconds(0.5f);
            bool lid = chest.v != null && chest.v.GetComponent<ChestView>() != null;
            var cp = chest.T.position;
            var toMid = tt.TransformPoint(new Vector3(0, tv.baseY, 0)) - cp;
            toMid.y = 0;
            yield return TinyLook(cp + toMid.normalized * 0.13f + Vector3.up * 0.07f, cp + Vector3.up * 0.03f);
            yield return Boot.Shot("rd06_chest_ajar");
            int chid = chest.id;
            int s0 = chest.count;
            Cmd(x => x.B(TF.Cmd.Chest).I(chid));
            yield return new WaitForSeconds(0.9f);
            int s1 = chest.count;
            yield return Boot.Shot("rd07_chest_open");
            Cmd(x => x.B(TF.Cmd.Chest).I(chid));
            yield return new WaitForSeconds(0.9f);
            int s2 = chest.count;
            yield return Boot.Shot("rd08_chest_shut");
            bool chestOk = lid && s0 == 0 && s1 == 1 && s2 == 2;
            Log("chest lid " + lid + " states " + s0 + " -> " + s1 + " -> " + s2 + (chestOk ? "  CHEST OK" : "  CHEST FAIL"));

            // climb out: a ride can't survive leaving the tank
            Cmd(x => x.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.2f);
            yield return Finish(rideOk && afloatOk && chestOk ? "RIDES OK" : "RIDES FAIL");
        }
    }
}

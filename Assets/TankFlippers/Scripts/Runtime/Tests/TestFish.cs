using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Life in a tank: lamps, air, fish that flop, snails and lime on real surfaces.</summary>
    public static partial class TestBot
    {
        /// <summary>Lighting (-tf_test lighting): tank LED on/off, the shop light switch.</summary>
        public static IEnumerator Lighting()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            HUD.CloseAllPopups();
            var t = FirstTank();
            var old = World.I.EquipIn(t, EquipType.Light);
            if (old != null) World.I.S_RemoveProp(old);
            var reef = ItemDB.All.Find(d => d.model == PM.LightReef);
            World.I.S_SpawnProp(reef.id, t.v.transform.position, Quaternion.identity, false, t.id, (int)EquipType.Light);
            if (t.level < 0.5f)
            {
                t.level = 1f;
                t.type = Water.Fresh;
                t.v.SetWater(1f, 0f, Water.Fresh);
            }
            var frng = new System.Random(3);
            for (int k = 0; k < 6; k++)
                World.I.S_SpawnFish(FishDB.Roll(frng, t.type, 0.5f, false, false).id, FC.Tank, t.id,
                    t.v.SwimBoundsLocal.center + new Vector3((k - 2.5f) * 0.08f, 0, 0));
            yield return new WaitForSeconds(1.5f);
            bool ledOn = t.v.LedOn;
            var led = t.v.GetComponentInChildren<Light>();
            Log("LED installed: on " + ledOn + ", light "
                + (led != null ? led.type + " " + led.intensity.ToString("0.00") + " cookie " + (led.cookie != null) : "none"));
            yield return FaceTank(t, 1.3f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("l01_lit");
            float sun0 = Boot.Sun.intensity;
            // flick the switch by the door
            Interact sw = null;
            foreach (var it in World.I.root.GetComponentsInChildren<Interact>()) if (it.kind == IK.LightSwitch) sw = it;
            yield return LookFrom(sw.transform.position + sw.transform.forward * 1.2f + Vector3.down * 1.3f, sw.transform.position);
            yield return new WaitForSeconds(0.2f);
            yield return Boot.Shot("l02_switch");
            Cmd(w => w.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1.2f);
            float sun1 = Boot.Sun.intensity;
            yield return FaceTank(t, 1.3f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("l03_dark_room");
            Log("led light: pos " + led.transform.position + " fwd " + led.transform.forward + " angle " + led.spotAngle.ToString("0")
                + " range " + led.range.ToString("0.00") + " int " + led.intensity.ToString("0.00") + " tank top "
                + t.v.transform.TransformPoint(new Vector3(0, t.v.glassBottom + t.v.spec.size.y, 0)));
            yield return LookFrom(new Vector3(0, 0.05f, 3.6f) + World.I.root.position, t.v.transform.position + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.2f);
            yield return Boot.Shot("l04_dark_wide");
            // unplug the LED: the tank goes dim
            int lid = World.I.EquipIn(t, EquipType.Light).id;
            yield return FaceTank(t, 1.3f, 0.1f);
            Cmd(w => w.B(TF.Cmd.Unmount).I(lid));
            yield return new WaitForSeconds(0.8f);
            bool offAfter = !t.v.LedOn && (led == null || !led.enabled);
            Cmd(w => w.B(TF.Cmd.DropAll));
            yield return new WaitForSeconds(0.4f);
            yield return FaceTank(t, 1.3f, 0.1f);
            yield return Boot.Shot("l05_no_led");
            Cmd(w => w.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1.2f);
            float sun2 = Boot.Sun.intensity;
            yield return Boot.Shot("l06_lights_on_no_led");
            Log("switch: sun " + sun0.ToString("0.00") + " -> " + sun1.ToString("0.00") + " -> " + sun2.ToString("0.00")
                + (sun1 < sun0 * 0.4f && Mathf.Abs(sun2 - sun0) < 0.01f ? "  SWITCH OK" : "  SWITCH FAIL"));
            Log("LED: on when installed " + ledOn + ", off when unplugged " + offAfter
                + (ledOn && led != null && led.cookie != null && offAfter ? "  LED OK" : "  LED FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Fish life (-tf_test fishlife): an unplugged air pump runs a timer the fish die at, fish in a drained
        /// tank flop on the gravel and die, wading through a big tank squashes fish.</summary>
        public static IEnumerator FishLife()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            HUD.CloseAllPopups();
            var j = Jobs.Make(4, new System.Random(5), Meta.I.Level);
            j.tasks = (1 << (int)Task.Catch) | (1 << (int)Task.Drain);
            j.broken = 0;
            j.junk = 0;
            j.decorWanted = 0;
            j.fish = 10;
            j.water = Water.Fresh;
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var tl = new System.Collections.Generic.List<TankRt>(World.I.tanks.Values);
            int Dead(TankRt t)
            {
                int n = 0;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.state == FishState.Dead) n++;
                return n;
            }

            // ---- 1. air: unplug the pump, the timer runs, at zero the fish die
            TankRt ta = null;
            foreach (var t in tl) if (World.I.EquipIn(t, EquipType.AirPump) != null && World.I.CountAlive(t.id) > 0)
            {
                ta = t;
                break;
            }
            if (ta == null)
                foreach (var t in tl)
                    if (World.I.EquipIn(t, EquipType.AirPump) == null && World.I.CountAlive(t.id) > 0)
                    {
                        var pump = ItemDB.ByModel(ItemDB.All.Find(d => d.equip == EquipType.AirPump).model);
                        World.I.S_SpawnProp(pump.id, t.v.transform.position, Quaternion.identity, false, t.id, (int)EquipType.AirPump);
                        ta = t;
                        break;
                    }
            yield return new WaitForSeconds(0.5f);
            var pumpProp = World.I.EquipIn(ta, EquipType.AirPump);
            int pid = pumpProp.id;
            yield return FaceTank(ta, 1.0f, 0.1f);
            Cmd(w => w.B(TF.Cmd.Unmount).I(pid));
            yield return new WaitForSeconds(0.4f);
            float ox0 = ta.oxygen;
            yield return new WaitForSeconds(3f);
            float ox1 = ta.oxygen;
            Log("air: pump unplugged, airOut " + ta.airOut + ", oxygen " + ox0.ToString("0.000") + " -> " + ox1.ToString("0.000")
                + " in 3 s, " + ta.airSecondsLeft.ToString("0") + " s left");
            ta.oxygen = 0.06f; // fast-forward
            yield return new WaitForSeconds(2.5f);
            yield return FaceTank(ta, 1.0f, 0.1f);
            yield return Boot.Shot("f01_gasping");
            for (float t = 0; t < 20f && Dead(ta) == 0; t += 0.5f) yield return new WaitForSeconds(0.5f);
            int deadAir = Dead(ta);
            Log("air ran out: " + deadAir + " dead" + (ta.airOut && ox1 < ox0 && deadAir > 0 ? "  AIR OK" : "  AIR FAIL"));
            // plug it back in: the timer stops and the air comes back
            Cmd(w => w.B(TF.Cmd.Install).I(pid).I(ta.id));
            yield return new WaitForSeconds(1.5f);
            Log("pump back in: airOut " + ta.airOut + " oxygen " + ta.oxygen.ToString("0.00")
                + (!ta.airOut && ta.oxygen > 0.05f ? "  REPLUG OK" : "  REPLUG FAIL"));

            // ---- 2. drain a tank with fish in it: they flop on the gravel, then die
            TankRt tb = tl.Find(t => t != ta && World.I.CountAlive(t.id) > 0) ?? ta;
            int tbid = tb.id;
            for (float t = 0; t < 10f && tb.level > 0.01f; t += 0.25f)
            {
                Cmd(w => w.B(TF.Cmd.Water).I(tbid).F(-0.25f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(2.0f);
            int flop = 0, alive = 0;
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tbid && f.a.state != FishState.Dead)
            {
                alive++;
                if (f.v.flopping) flop++;
            }
            yield return FaceTank(tb, 0.75f, -tb.v.spec.size.y * 0.35f);
            yield return Boot.Shot("f02_stranded");
            for (float t = 0; t < 25f && World.I.CountAlive(tbid) > 0; t += 0.5f) yield return new WaitForSeconds(0.5f);
            Log("drained with fish: " + flop + "/" + alive + " flopping, alive after the wait " + World.I.CountAlive(tbid)
                + (alive > 0 && flop == alive && World.I.CountAlive(tbid) == 0 ? "  STRANDED OK" : "  STRANDED FAIL"));

            // ---- 3. wade through a big tank full of fish
            Cmd(w => w.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var j2 = Jobs.Make(11, new System.Random(9), Meta.I.Level);
            j2.tasks = 1 << (int)Task.Catch;
            j2.broken = 0;
            j2.junk = 0;
            j2.decorWanted = 0;
            j2.fish = 40;
            Meta.I.board.Insert(0, j2);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var big = FirstTank();
            var bs = big.v.spec.size;
            int alive0 = World.I.CountAlive(big.id);
            var inside = big.v.transform.TransformPoint(new Vector3(-bs.x * 0.3f, big.v.baseY + 0.02f, 0));
            yield return LookFrom(inside, big.v.transform.TransformPoint(new Vector3(bs.x * 0.4f, big.v.baseY + 0.5f, 0)));
            yield return new WaitForSeconds(0.3f);
            bool inTank = big.v.LocalInTank;
            In.FakeMove = new Vector2(0, 1);
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(big.v.transform.TransformPoint(new Vector3(Mathf.Sin(t * 0.9f) * bs.x * 0.4f,
                    big.v.baseY + 0.5f, Mathf.Cos(t * 0.9f) * bs.z * 0.35f)));
                if (t > 2f && t < 2.05f) yield return Boot.Shot("f03_wading");
                yield return null;
            }
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.5f);
            int squashed = alive0 - World.I.CountAlive(big.id);
            Log("wading in " + World.I.info.name + ": in tank " + inTank + ", squashed " + squashed + " of " + alive0
                + (inTank && squashed > 0 ? "  WADE OK" : "  WADE FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Life in and around a tank (-tf_test tanklife): the gravel stones, snails and lime crust sit on real surfaces,
        /// bucket fish swim forwards, feeding (tin, flakes, nibbling), customers make room instead of pushing (tl01..).</summary>
        public static IEnumerator TankLife()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(3);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt == null)
            {
                Log("TANKLIFE FAIL: no tank");
                Application.Quit();
                yield break;
            }
            var tv = jt.v;
            var tr = tv.transform;
            var sz = tv.spec.size;
            int tid = jt.id;
            foreach (var p in tv.panes) { p.Stroke(Vector3.zero, 5f, 255, 0); p.Stroke(Vector3.zero, 5f, 255, 1); }
            jt.murk = 0;
            tv.SetWater(jt.level, 0, jt.type);

            // ---- 1. the gravel: dirty on the left, clean on the right
            for (float x = 0; x < sz.x * 0.5f; x += 0.02f) for (float z = -sz.z * 0.5f; z < sz.z * 0.5f; z += 0.02f)
                tv.gravel.Stroke(new Vector3(x, tv.baseY, z), 0.03f, 255, 0);
            yield return FaceTank(jt, 0.42f, -0.25f);
            yield return Boot.Shot("tl01_gravel");
            yield return LookFrom(tr.TransformPoint(new Vector3(0, 0, sz.z * 0.5f + 0.35f)) - Vector3.up * tr.position.y
                + Vector3.up * (World.I.root.position.y + 0.35f), tr.TransformPoint(new Vector3(0.02f, tv.baseY, 0)));
            yield return Boot.Shot("tl02_gravel_top");

            // ---- 2. growths: on real surfaces only; the ones on a piece of decor drop when it's taken away
            for (int i = 0; i < 24; i++) World.I.S_SpawnGrowth(jt, i % 2 == 0 ? World.Snail : World.Crust, 0.8f);
            yield return new WaitForSeconds(0.5f);
            int bad = 0, total = 0, onDecor = 0;
            PropRt host = null;
            GrowthRt hostG = null;
            foreach (var g in World.I.growths.Values)
            {
                if (g.tank != tid) continue;
                total++;
                if (!World.I.Seated(jt, g.pos, g.nrm)) bad++;
                foreach (var p in World.I.props.Values)
                {
                    if (p.tank != tid || p.slot >= 0 || PropView.IsPlant(p.def.model)) continue;
                    var wp = tr.TransformPoint(g.pos);
                    var wn = tr.TransformDirection(g.nrm);
                    if (MeshRay.Cast(p.v.mf.sharedMesh, p.v.mf.transform, wp + wn * 0.01f, -wn, 0.02f, out _, out _))
                    {
                        onDecor++;
                        if (host == null || g.kind == World.Snail) { host = p; hostG = g; }
                        break;
                    }
                }
            }
            Log("growths " + total + ", in mid-water " + bad + ", on decor " + onDecor
                + (total > 8 && bad == 0 ? "  SEATED OK" : "  SEATED FAIL"));
            yield return FaceTank(jt, 0.45f, -0.05f);
            yield return Boot.Shot("tl03_growths");
            // the same with sculpted walls behind them: 100 spots each, all seated, none hidden behind the wall
            {
                int bg0 = tv.spec.background, loose = 0, hidden = 0, spots = 0;
                foreach (int bg in new[] { bg0, 0, BackArt.Slate, BackArt.Roots, BackArt.Reef, BackArt.Wreck })
                {
                    tv.SetBackdrop(bg);
                    yield return null;
                    foreach (var g in new System.Collections.Generic.List<GrowthRt>(World.I.growths.Values)) if (g.tank == tid)
                        World.I.TestRemoveGrowth(g.id);
                    int l0 = loose, h0 = hidden;
                    string why = "";
                    for (int i = 0; i < 100; i++)
                    {
                        var g = World.I.S_SpawnGrowth(jt, i % 2 == 0 ? World.Snail : World.Crust, 0.6f);
                        if (g == null) continue;
                        spots++;
                        bool seat = World.I.Seated(jt, g.pos, g.nrm), behind = false;
                        // (seen straight from the front the wall must not be more than a finger's width before it)
                        if (tv.RockWall && g.nrm.z > 0.3f
                            && MeshRay.Cast(tv.WallFilter.sharedMesh, tv.WallFilter.transform,
                                tr.TransformPoint(new Vector3(g.pos.x, g.pos.y, sz.z * 0.4f)), -tr.forward, 3f, out var fw, out _))
                            behind = tr.InverseTransformPoint(fw).z > g.pos.z + 0.012f;
                        if (!seat) loose++;
                        if (behind) hidden++;
                        if ((!seat || behind) && why.Length < 200) why += " " + g.pos.ToString("F3") + " n " + g.nrm.ToString("F2");
                        World.I.TestRemoveGrowth(g.id);
                        if (i % 25 == 24) yield return null;
                    }
                    Log("  " + BackArt.Get(bg).name + ": loose " + (loose - l0) + ", hidden " + (hidden - h0) + why);
                }
                tv.SetBackdrop(bg0);
                Log(spots + " spots on 6 backs: in mid-water " + loose + ", behind the wall " + hidden
                    + (spots > 400 && loose == 0 && hidden <= spots / 100 ? "  WALLSEAT OK" : "  WALLSEAT FAIL"));
                for (int i = 0; i < 12; i++) World.I.S_SpawnGrowth(jt, i % 2 == 0 ? World.Snail : World.Crust, 0.8f);
                yield return new WaitForSeconds(0.4f);
                host = null;
                hostG = null;
                foreach (var g in World.I.growths.Values)
                {
                    if (g.tank != tid) continue;
                    foreach (var p in World.I.props.Values)
                    {
                        if (p.tank != tid || p.slot >= 0 || PropView.IsPlant(p.def.model)) continue;
                        var wp = tr.TransformPoint(g.pos);
                        var wn = tr.TransformDirection(g.nrm);
                        if (MeshRay.Cast(p.v.mf.sharedMesh, p.v.mf.transform, wp + wn * 0.01f, -wn, 0.02f, out _, out _))
                        {
                            if (host == null || g.kind == World.Snail) { host = p; hostG = g; }
                            break;
                        }
                    }
                }
            }
            if (host != null)
            {
                var hp = tr.TransformPoint(hostG.pos);
                var hn = tr.TransformDirection(hostG.nrm);
                hn.y = 0;
                yield return LookFrom(new Vector3(hp.x, World.I.root.position.y, 0)
                    + new Vector3(0, 0, tr.TransformPoint(new Vector3(0, 0, sz.z * 0.5f + 0.32f)).z), hp);
                yield return Boot.Shot("tl04_on_decor");
                int hid = host.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(hid));
                yield return new WaitForSeconds(5f);
                int bad2 = 0;
                foreach (var g in World.I.growths.Values) if (g.tank == tid && !World.I.Seated(jt, g.pos, g.nrm)) bad2++;
                Log("took the " + host.def.name + " away: in mid-water " + bad2
                    + (bad2 == 0 && host.holder != World.NoOne ? "  RESEAT OK" : "  RESEAT FAIL"));
                yield return Boot.Shot("tl05_reseated");
                Cmd(w => w.B(TF.Cmd.DropAll));
                yield return new WaitForSeconds(0.6f);
            }
            else Log("RESEAT SKIP (nothing grew on decor)");

            // ---- 3. bucket fish swim forwards whichever way the bucket is turned
            var bucket = FindProp(p => p.def.model == PM.Bucket);
            World.I.TestFillBucket(bucket);
            int moved = 0;
            foreach (var f in new System.Collections.Generic.List<FishRt>(World.I.fish.Values))
                if (f.c == FC.Tank && f.cid == tid && moved < 2)
                {
                    World.I.S_MoveFish(f, FC.Bucket, bucket.id, Vector3.zero);
                    moved++;
                }
            World.I.Commit();
            float worst = 1f;
            foreach (var yaw in new[] { 0f, 90f, 200f })
            {
                bucket.T.rotation = Quaternion.Euler(0, yaw, 0);
                yield return null;
                yield return null;
                var last = new System.Collections.Generic.Dictionary<int, Vector3>();
                foreach (var f in World.I.fish.Values) if (f.c == FC.Bucket) last[f.a.uid] = f.v.transform.position;
                yield return new WaitForSeconds(0.15f);
                foreach (var f in World.I.fish.Values) if (f.c == FC.Bucket && last.TryGetValue(f.a.uid, out var lp))
                    worst = Mathf.Min(worst, Vector3.Dot(f.v.transform.forward, (f.v.transform.position - lp).normalized));
            }
            Log("bucket fish " + moved + ": heading vs swimming direction, worst " + worst.ToString("0.00")
                + (moved > 0 && worst > 0.8f ? "  BUCKETFISH OK" : "  BUCKETFISH FAIL"));
            var bp = bucket.T.position;
            yield return LookFrom(bp + World.I.root.TransformDirection(new Vector3(0.5f, 0.02f, 0.5f)), bp + Vector3.up * 0.2f);
            yield return Boot.Shot("tl06_bucket");

            // ---- 4. feeding
            PlayerTools.I.SetTool(ToolId.Hands);
            foreach (var f in new System.Collections.Generic.List<FishRt>(World.I.fish.Values)) if (f.c == FC.Bucket)
                World.I.S_MoveFish(f, FC.Tank, tid, new Vector3(0, tv.glassBottom + sz.y * 0.4f, 0));
            World.I.Commit();
            Meta.I.supplies[2] = 3;
            yield return FaceTank(jt, 0.75f, 0.12f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            In.FakeKey = UnityEngine.InputSystem.Key.E;
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.62f);
            yield return Boot.Shot("tl07_feed_shake");
            yield return new WaitForSeconds(0.35f);
            yield return Boot.Shot("tl07b_feed_shake");
            var meal = Feeding.At(tid);
            int most = meal != null ? meal.Left : 0;
            yield return new WaitForSeconds(1.2f);
            if (meal != null) most = Mathf.Max(most, meal.Left + meal.Eaten);
            yield return Boot.Shot("tl08_feed_float");
            yield return LookFrom(tr.TransformPoint(new Vector3(0.1f, 0, sz.z * 0.5f + 0.3f))
                - Vector3.up * (tr.position.y - World.I.root.position.y),
                tr.TransformPoint(new Vector3(0.05f, tv.WaterTopLocal - 0.05f, 0)));
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("tl09_feed_eat");
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("tl10_feed_sink");
            yield return new WaitForSeconds(4f);
            Log("feeding: " + most + " flakes, " + (meal != null ? meal.Eaten : 0) + " eaten, food left " + Meta.I.supplies[2]
                + (most > 30 && meal != null
                    && meal.Eaten > most
                        * 0.25f /* (how many depends on where the fish happen to swim: 17 to 30 of 44) */ && Meta.I.supplies[2] == 2
                    ? "  FEED OK"
                    : "  FEED FAIL"));

            // ---- 5. the customer walks round the player, and makes room when walked into
            var cust = World.I.CustomerNpc;
            var spot = NavGrid.FreeSpot(World.I.root.TransformPoint(World.I.info.customerPos), 2f);
            Vector3 a = spot, b = spot;
            float free = 0;
            for (int k = 0; k < 16; k++)
            {
                var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward;
                float len = 0;
                while (len < 2.4f && NavGrid.Clear(spot, spot + d * (len + 0.2f)) && NavGrid.Clear(spot, spot - d * (len + 0.2f)))
                    len += 0.2f;
                if (len > free)
                {
                    free = len;
                    a = spot - d * len;
                    b = spot + d * len;
                }
            }
            World.I.TestHoldNpc = true;
            yield return LookFrom(spot, a);
            cust.transform.position = a;
            cust.goal = b;
            var stood = PlayerController.I.transform.position;
            float push = 0, close = 99f, took = 0;
            for (float t = 0; t < 12f; t += Time.deltaTime)
            {
                push = Mathf.Max(push, Vector3.Distance(PlayerController.I.transform.position, stood));
                var d = cust.transform.position - PlayerController.I.transform.position;
                d.y = 0;
                close = Mathf.Min(close, d.magnitude);
                took = t;
                var g = cust.transform.position - b;
                g.y = 0;
                if (g.magnitude < 0.15f) break;
                yield return null;
            }
            Log("customer walks past (room " + free.ToString("0.0") + " m): player pushed " + push.ToString("0.00") + " m, closest "
                + close.ToString("0.00") + " m, " + took.ToString("0.0") + " s"
                + (push < 0.03f && close > 0.5f ? "  NPCPASS OK" : "  NPCPASS FAIL"));
            // now the player walks straight at them
            cust.goal = cust.transform.position;
            close = 99f;
            float pushed = 0;
            var from = cust.transform.position + (a - b).normalized * 1.6f;
            from.y = PlayerController.I.transform.position.y;
            yield return LookFrom(from, cust.transform.position + Vector3.up * 1.3f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                var want = PlayerController.I.transform.position + (b - a).normalized * 1.2f * Time.deltaTime;
                PlayerController.I.Carry(want - PlayerController.I.transform.position);
                yield return null;
                // (per 1/30 s: a hitch of a busy PC is no push)
                var off = PlayerController.I.transform.position - want;
                off.y = 0;
                pushed = Mathf.Max(pushed, off.magnitude * Mathf.Min(1f, 1f / 30f / Mathf.Max(0.001f, Time.deltaTime)));
                var d = cust.transform.position - PlayerController.I.transform.position;
                d.y = 0;
                close = Mathf.Min(close, d.magnitude);
                if (t > 1.1f && t - Time.deltaTime <= 1.1f) yield return Boot.Shot("tl11_make_room");
            }
            World.I.TestHoldNpc = false;
            Log("walked at the customer: closest " + close.ToString("0.00") + " m, pushed back " + pushed.ToString("0.00") + " m"
                + (close > 0.3f && pushed < 0.06f ? "  NPCROOM OK" : "  NPCROOM FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}

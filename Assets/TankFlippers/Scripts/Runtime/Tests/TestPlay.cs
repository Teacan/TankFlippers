using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A whole job played through, and the fixes that came out of the first play-throughs.</summary>
    public static partial class TestBot
    {
        public static IEnumerator Play()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            Log("in shop, tanks " + World.I.tanks.Count + " props " + World.I.props.Count + " fish " + World.I.fish.Count);
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("p01_shop_spawn");
            var t0 = FirstTank();
            if (t0 != null) { yield return FaceTank(t0, 1.4f, 0.1f); yield return Boot.Shot("p02_shop_tank"); }
            // wide shop shot from a corner
            var info = World.I.info;
            yield return LookFrom(World.I.root.TransformPoint(info.spawns[0]) + new Vector3(0, 0.6f, 0),
                World.I.root.TransformPoint(new Vector3(-2, 0.8f, -3)));
            yield return Boot.Shot("p03_shop_wide");
            // phone pages
            Phone.Open();
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("p04_phone_home");
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("p05_phone_jobs");
            Phone.I.GoPublic(2);
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot("p06_phone_mart");
            Phone.I.GoPublic(3);
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot("p07_phone_fish");
            Phone.I.GoPublic(4);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("p08_phone_dex");
            Phone.I.Close();
            yield return new WaitForSeconds(0.5f);
            // accept + go
            var dexBefore = (byte[])Meta.I.dex.Clone();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            Log("at job loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count);
            yield return Boot.Shot("p10_job_spawn");
            var jt = FirstTank();
            if (jt != null)
            {
                yield return FaceTank(jt, 1.2f, 0.05f);
                yield return Boot.Shot("p11_job_tank");
                // net some fish
                PlayerTools.I.SetTool(ToolId.Net);
                yield return new WaitForSeconds(0.5f);
                for (int i = 0; i < 12; i++)
                {
                    FishRt target = null;
                    foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == jt.id) { target = f; break; }
                    if (target == null) break;
                    var cam = PlayerController.Cam.transform;
                    var hp = target.v.transform.position;
                    int tid = jt.id;
                    Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(tid).V(hp));
                    if (PlayerTools.I.vm) PlayerTools.I.vm.Swing();
                    yield return new WaitForSeconds(0.35f);
                }
                yield return Boot.Shot("p12_net_full");
                {
                    // fish caught on a job are 'caught' (2), not 'collected' (3): that takes your shop
                    // (a species already in your shop stays collected)
                    var shopSpecies = new System.Collections.Generic.HashSet<int>();
                    for (int sp = 0; sp < Meta.I.dex.Length; sp++) if (dexBefore != null && dexBefore[sp] == 3) shopSpecies.Add(sp);
                    int caught = 0, wrong = 0;
                    foreach (var f in World.I.fish.Values) if (f.c == FC.Net)
                    {
                        caught++;
                        if (Meta.I.dex[f.a.sp.id] < 2 || Meta.I.dex[f.a.sp.id] == 3 && !shopSpecies.Contains(f.a.sp.id)) wrong++;
                    }
                    Log("dex after netting " + caught + " fish: "
                        + (caught > 0 && wrong == 0 ? "DEX JOB OK" : "DEX JOB CHECK (" + wrong + " not at level 2)"));
                }
                // release in bucket
                PropRt bucket = null;
                foreach (var p in World.I.props.Values) if (p.def.model == PM.Bucket) bucket = p;
                if (bucket != null) World.I.TestFillBucket(bucket); // buckets start empty now
                if (bucket != null)
                {
                    int bid = bucket.id;
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
                }
                yield return new WaitForSeconds(0.5f);
                // dip the net into the tank and sweep it around
                PlayerTools.I.SetTool(ToolId.Net);
                yield return FaceTank(jt, 1.0f, 0.0f);
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount;
                for (float t = 0; t < 1.6f; t += Time.deltaTime)
                {
                    PlayerController.I.LookAtPoint(jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(t * 3f) * jt.v.spec.size.x * 0.35f,
                        jt.v.glassBottom + jt.v.spec.size.y * 0.35f, 0)));
                    yield return null;
                }
                yield return Boot.Shot("p14b_net_dip");
                In.FakeLMB = false;
                yield return null;
                // drain
                Cmd(w => w.B(TF.Cmd.Water).I(jt.id).F(-0.9f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(1f);
                // brush the inside of the glass
                yield return FaceTank(jt, 0.75f, 0.0f, -0.15f);
                PlayerTools.I.SetTool(ToolId.Brush);
                yield return new WaitForSeconds(0.5f);
                In.FakeLMB = true;
                for (float t = 0; t < 2.4f; t += Time.deltaTime)
                {
                    var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(t * 2.5f) * jt.v.spec.size.x * 0.35f - 0.15f,
                        jt.v.glassBottom + jt.v.spec.size.y * (0.3f + 0.25f * Mathf.Sin(t * 1.3f)), jt.v.spec.size.z * 0.5f));
                    PlayerController.I.LookAtPoint(tgt);
                    yield return null;
                }
                yield return Boot.Shot("p13_scrape");
                for (float t = 0; t < 2.0f; t += Time.deltaTime)
                {
                    var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(t * 2.5f) * jt.v.spec.size.x * 0.35f + 0.2f,
                        jt.v.glassBottom + jt.v.spec.size.y * (0.4f + 0.3f * Mathf.Sin(t * 1.7f)), jt.v.spec.size.z * 0.5f));
                    PlayerController.I.LookAtPoint(tgt);
                    yield return null;
                }
                In.FakeLMB = false;
                // washer from a distance
                PlayerTools.I.SetTool(ToolId.Sponge);
                yield return FaceTank(jt, 0.8f, 0.0f, 0.2f);
                In.FakeLMB = true;
                for (float t = 0; t < 1.6f; t += Time.deltaTime)
                {
                    var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(t * 6) * 0.3f + 0.2f,
                        jt.v.glassBottom + jt.v.spec.size.y * 0.6f, jt.v.spec.size.z * 0.5f));
                    PlayerController.I.LookAtPoint(tgt);
                    yield return null;
                }
                yield return Boot.Shot("p14_sponge");
                In.FakeLMB = false;
                // fill from the water trailer: grab the fresh hose, drag it to the tank, spray
                PlayerTools.I.SetTool(ToolId.Hands);
                yield return GrabHose(0);
                yield return Boot.Shot("p15a_trailer");
                yield return FaceTank(jt, 1.3f, 0.0f);
                In.FakeLMB = true;
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot("p15_hose");
                In.FakeLMB = false;
                Cmd(w => w.B(TF.Cmd.HoseDrop).B(0));
                yield return new WaitForSeconds(0.3f);
                // third person look at the whole room
                yield return LookFrom(World.I.root.TransformPoint(World.I.info.spawns[0]), jt.v.transform.position + Vector3.up * 0.8f);
                yield return Boot.Shot("p16_room");
            }
            Log("job progress " + string.Join(",", Meta.I.prog));
            // pause menu
            Menus.TogglePause();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("p17_pause");
            Menus.TogglePause();
            Cmd(w => w.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("p18_payout");
            HUD.CloseAllPopups();
            yield return new WaitForSeconds(0.5f);
            Log("back home money " + Meta.I.money + " xp " + Meta.I.xp + " loc " + World.I.locId
                + (World.I.locId == 0 ? " HOME OK" : " STILL AT JOB (" + World.I.jobOut + ")"));
            IconCheck();
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("p19_title_after");
            Application.Quit();
        }

        /// <summary>Load an existing slot (-tf_slot N, never deleted), log the shop layout and shoot the back door.</summary>
        public static IEnumerator Inspect()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            int slot = int.Parse(Boot.Arg("slot", "2"));
            Session.Host(slot, false);
            yield return WaitGame();
            foreach (var t in World.I.tanks.Values)
                Log("tank " + t.id + " at " + t.v.transform.localPosition.ToString("0.00") + " yaw "
                    + t.v.transform.localEulerAngles.y.ToString("0") + " size " + t.v.spec.size.ToString("0.00") + " shop " + t.shop);
            foreach (var p in World.I.props.Values) if (p.tank < 0)
                Log("prop " + p.def.name + " at " + World.I.root.InverseTransformPoint(p.T.position).ToString("0.00"));
            var root = World.I.root;
            Log(BackDoorCheck());
            yield return LookFrom(root.TransformPoint(new Vector3(3.2f, 0.05f, 0.5f)), root.TransformPoint(new Vector3(4.5f, 1.0f, -6f)));
            yield return Boot.Shot("i01_backdoor");
            yield return LookFrom(root.TransformPoint(new Vector3(4.5f, 0.05f, -4.2f)),
                root.TransformPoint(new Vector3(3.0f, 0.6f, -8.5f)));
            yield return Boot.Shot("i01b_backroom");
            yield return LookFrom(root.TransformPoint(new Vector3(0f, 0.05f, 3.5f)), root.TransformPoint(new Vector3(0f, 0.8f, -4f)));
            yield return Boot.Shot("i02_shop_back_wall");
            Application.Quit();
        }

        /// <summary>Regression checks for the bubble / bonk / glass-aim fixes (-tf_test fixes).</summary>
        public static IEnumerator Fixes()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            Npc cust = null;
            foreach (var n in World.I.npcs.Values) if (n.kind == 0) cust = n;
            PropRt bucket = FindProp(p => p.def.model == PM.Bucket);
            Log("job loc " + World.I.locId + " tank " + (jt != null) + " customer " + (cust != null ? cust.npcName : "none") + " bucket "
                + (bucket != null));
            if (jt == null || bucket == null)
            {
                Log("FIXES FAIL: no tank / bucket");
                Application.Quit();
                yield break;
            }

            // ---- 1. glass aim: brush at the inside of the right pane must not grab a prop on the floor behind it
            PlayerTools.I.SetTool(ToolId.Hands);
            int bid = bucket.id;
            Cmd(w => w.B(TF.Cmd.Hold).I(bid));
            yield return new WaitForSeconds(0.4f);
            var tv = jt.v;
            var sz = tv.spec.size;
            yield return FaceTank(jt, 0.9f, 0f, -sz.x * 0.25f);
            var cam = PlayerController.Cam.transform;
            var paneIn = tv.transform.TransformPoint(new Vector3(sz.x * 0.5f - 0.01f, tv.glassBottom + sz.y * 0.7f, -sz.z * 0.1f));
            var rayDir = (paneIn - cam.position).normalized;
            Vector3 floorHit = Vector3.zero;
            bool gotFloor = false;
            // put the bucket just behind the right pane on the line of sight (that's where the air pump used to get hit)
            var probe = paneIn + rayDir * 0.05f;
            float room = Physics.Raycast(probe, rayDir, out var fh, 6f, Layers.AimNoGlass, QueryTriggerInteraction.Ignore) ? fh.distance
                : 6f;
            floorHit = probe + rayDir * Mathf.Min(0.3f, room * 0.5f);
            gotFloor = true;
            if (gotFloor) { var fp = floorHit; Cmd(w => w.B(TF.Cmd.Place).I(bid).V(fp).Q(Quaternion.identity).I(-1)); }
            yield return new WaitForSeconds(0.5f);
            if (bucket.holder != World.NoOne) { Cmd(w => w.B(TF.Cmd.DropAll)); yield return new WaitForSeconds(0.3f); }
            Log("bucket behind the right pane at " + (gotFloor ? World.I.root.InverseTransformPoint(floorHit).ToString("0.00") : "n/a")
                + " held by " + bucket.holder);
            PlayerController.I.LookAtPoint(paneIn);
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return new WaitForSeconds(0.3f);
            In.FakeLMB = true;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(paneIn);
                yield return null;
            }
            var ap = PlayerTools.I.aimProp;
            Log("brush aims at: prop " + (ap != null ? ap.def.name : "none") + " target '" + PlayerTools.I.targetName + "'");
            Log(ap != null && ap.def.model == PM.Bucket ? "GLASSAIM FAIL (picked the prop behind the glass)" : "GLASSAIM OK");
            yield return Boot.Shot("f01_brush_right_pane");
            In.FakeLMB = false;
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return null;

            // ---- 2. bubbles: drain the tank, no bubble may survive above the (gone) water
            yield return FaceTank(jt, 1.2f, 0.0f);
            int b0 = tv.bubbles.particleCount;
            for (int i = 0; i < 6; i++)
            {
                int tid = jt.id;
                Cmd(w => w.B(TF.Cmd.Water).I(tid).F(-0.2f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(3.2f);
            int b1 = tv.bubbles.particleCount;
            Log("bubbles full " + b0 + " -> drained " + b1 + " (level " + jt.level.ToString("0.00") + ", air " + tv.airRate + ")");
            Log(b1 == 0 && b0 > 0 ? "BUBBLES OK" : "BUBBLES FAIL");
            yield return Boot.Shot("f02_drained_no_bubbles");

            // ---- 3. bucket thrown at the customer: one bonk, one fine, then it lands
            if (cust != null)
            {
                Cmd(w => w.B(TF.Cmd.Hold).I(bid));
                yield return new WaitForSeconds(0.4f);
                var head = cust.transform.position + Vector3.up * 1.3f;
                var stand = cust.transform.position + cust.transform.forward * 2.2f;
                stand.y = World.I.root.position.y;
                yield return LookFrom(stand, head);
                int money0 = Meta.I.money;
                var from = PlayerController.Cam.transform.position + PlayerController.Cam.transform.forward * 0.5f;
                var vel = (head - from).normalized * 9f + Vector3.up * 0.6f;
                Cmd(w => w.B(TF.Cmd.Throw).I(bid).V(from).V(vel));
                float tt = 0;
                int bonks = 0;
                Face seen = Face.Neutral;
                Face last = Face.Neutral;
                while (tt < 4f)
                {
                    tt += Time.deltaTime;
                    if (cust.face != last && cust.face != Face.Neutral) { bonks++; seen = cust.face; }
                    last = cust.face;
                    if (tt > 0.35f && tt < 0.45f) yield return Boot.Shot("f03_bonk");
                    yield return null;
                }
                Log("bonk: money " + money0 + " -> " + Meta.I.money + " reactions " + bonks + " face " + seen + " bucket flying "
                    + bucket.flying + " at " + World.I.root.InverseTransformPoint(bucket.T.position).ToString("0.00"));
                Log(Meta.I.money == money0 - 10 && !bucket.flying ? "BONK OK" : "BONK FAIL");
            }
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Customer reactions: every face close up, then each hit kind's body language (-tf_test faces).</summary>
        public static IEnumerator Faces()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            Npc cust = null;
            foreach (var n in World.I.npcs.Values) if (n.kind == 0) cust = n;
            if (cust == null)
            {
                Log("FACES FAIL: no customer");
                Application.Quit();
                yield break;
            }
            cust.goal = cust.transform.position;
            var faces = new HashSet<Mesh>();
            // close-up of the face, one shot per expression
            var headP = cust.rig.head.position + cust.rig.head.up * 0.12f;
            var fwd = cust.transform.forward;
            fwd.y = 0;
            fwd.Normalize();
            for (int f = 0; f < 6; f++)
            {
                cust.React(NpcHit.Bonk, Vector3.zero, (Face)f, null);
                cust.rig.react = -1;
                var stand = headP + fwd * 0.75f;
                stand.y = World.I.root.position.y;
                yield return LookFrom(stand, headP);
                yield return Boot.Shot("e0" + f + "_" + (Face)f);
                foreach (var mf in cust.rig.head.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("face")) faces.Add(mf.sharedMesh);
            }
            // body language: each hit kind from the player's side, shot mid-reaction from a few metres
            NpcHit[] kinds = { NpcHit.Bonk, NpcHit.Spray, NpcHit.Spray, NpcHit.Spray, NpcHit.Shove, NpcHit.FishSlap };
            Face[] fs = { Face.Dizzy, Face.Shocked, Face.Laugh, Face.Angry, Face.Shocked, Face.Shocked };
            float[] at = { 0.9f, 0.6f, 0.6f, 0.6f, 0.25f, 0.3f };
            for (int i = 0; i < kinds.Length; i++)
            {
                var body = cust.transform.position + Vector3.up * 1.0f;
                var side = Quaternion.Euler(0, 15f, 0) * fwd;
                var stand = cust.transform.position + side * 2.0f;
                stand.y = World.I.root.position.y;
                yield return LookFrom(stand, body);
                cust.React(kinds[i], -side, fs[i], kinds[i] + " / " + fs[i]);
                yield return new WaitForSeconds(at[i]);
                yield return Boot.Shot("e1" + i + "_" + kinds[i] + "_" + fs[i]);
                yield return new WaitForSeconds(2.4f - at[i]);
            }
            Log("customer " + cust.npcName + " expressions " + faces.Count);
            Log("wet after sprays " + cust.wet.ToString("0.00") + (faces.Count == 6 && cust.wet > 0.3f ? "  FACES OK" : "  FACES FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Round-2 bug fixes (-tf_test bugs2): a capsule pushing the player into a wall, a throw whose start pokes
        /// through a wall, NPC paths between rooms, and a two-tank job done one tank after the other.</summary>
        public static IEnumerator Bugs2()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            HUD.CloseAllPopups();
            var root = World.I.root;

            // ---- 1. a remote player's capsule walks into you against a wall: you must not pop out through it
            var wallIn = root.TransformPoint(new Vector3(1.5f, 0.02f, 4.55f));
            yield return LookFrom(wallIn, root.TransformPoint(new Vector3(1.5f, 1.4f, 8f)));
            var pusher = new GameObject("TestPusher");
            pusher.layer = Layers.Player;
            var pc = pusher.AddComponent<CapsuleCollider>();
            pc.center = new Vector3(0, 0.9f, 0);
            pc.height = 1.8f;
            pc.radius = 0.32f;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                pusher.transform.position = root.TransformPoint(new Vector3(1.5f, 0, Mathf.Lerp(3.2f, 5.6f, t / 1.2f)));
                yield return null;
            }
            Object.Destroy(pusher);
            var pl = root.InverseTransformPoint(PlayerController.I.transform.position);
            Log("pushed into the front wall: player z " + pl.z.ToString("0.00")
                + (pl.z < 5.0f ? "  WALLPUSH OK" : "  WALLPUSH FAIL (outside)"));

            // ---- 2. a throw whose start is already through the wall lands inside the room, on the floor
            PropRt item = null;
            foreach (var p in World.I.props.Values)
                if (p.holder == World.NoOne && p.tank < 0 && p.def.cat != ItemCat.Equipment && !p.flying)
                {
                    item = p;
                    break;
                }
            if (item != null)
            {
                int iid = item.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(iid));
                yield return new WaitForSeconds(0.3f);
                // stand against the wall between the door and the window, the hand already through it
                yield return LookFrom(root.TransformPoint(new Vector3(1.75f, 0.02f, 4.6f)),
                    root.TransformPoint(new Vector3(1.75f, 0.8f, 8f)));
                var outside = root.TransformPoint(new Vector3(1.75f, 0.8f, 5.35f));
                Cmd(w => w.B(TF.Cmd.Throw).I(iid).V(outside).V(root.TransformDirection(new Vector3(0, 2f, 9f))));
                yield return new WaitForSeconds(2.5f);
                var ip = root.InverseTransformPoint(item.T.position);
                bool ok = ip.z < 5.0f && ip.y > -0.05f && !item.flying;
                Log("thrown " + item.def.name + " from behind the wall: lands at " + ip.ToString("0.00")
                    + (ok ? "  THROWWALL OK" : "  THROWWALL FAIL"));
            }
            else Log("THROWWALL SKIP (no loose prop in the shop)");

            // ---- 3. NPC path from the shop floor into the back room goes through the door
            var path = new System.Collections.Generic.List<Vector3>();
            var a = root.TransformPoint(new Vector3(2f, 0, 0));
            var b = root.TransformPoint(new Vector3(1f, 0, -8f));
            bool found = NavGrid.Find(a, b, path);
            bool clear = found;
            float len = 0;
            var at = a;
            foreach (var q in path)
            {
                if (!NavGrid.Clear(at, q)) clear = false;
                len += Vector3.Distance(at, q);
                at = q;
            }
            bool reaches = found && Vector3.Distance(path[path.Count - 1], b) < 0.4f;
            Log("npc path front room -> back room: " + path.Count + " points, " + len.ToString("0.0") + " m (straight "
                + Vector3.Distance(a, b).ToString("0.0") + ")"
                + (reaches && clear && len > Vector3.Distance(a, b) + 1f ? "  NPCPATH OK" : "  NPCPATH FAIL"));

            // ---- 4. two tanks, one after the other: catch + drain + refill + return per tank
            var j = Jobs.Make(4, new System.Random(3), Meta.I.Level);
            j.tasks = (1 << (int)Task.Catch) | (1 << (int)Task.Drain) | (1 << (int)Task.Refill) | (1 << (int)Task.Return);
            j.broken = 0;
            j.junk = 0;
            j.decorWanted = 0;
            j.fish = 6;
            j.water = Water.Fresh;
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var tl = new System.Collections.Generic.List<TankRt>(World.I.tanks.Values);
            PropRt bucket = FindProp(p => p.def.model == PM.Bucket);
            Log("two-tank job at loc " + World.I.locId + ": tanks " + tl.Count + " bucket " + (bucket != null));
            if (tl.Count < 2 || bucket == null)
            {
                Log("TWOTANK FAIL (setup)");
                Session.Leave(false);
                yield return new WaitForSeconds(0.5f);
                Application.Quit();
                yield break;
            }
            int bid = bucket.id;
            World.I.TestFillBucket(bucket); // buckets start empty now
            string Pr() =>
                "catch " + Meta.I.prog[(int)Task.Catch].ToString("0.00") + " drain " + Meta.I.prog[(int)Task.Drain].ToString("0.00")
                    + " refill " + Meta.I.prog[(int)Task.Refill].ToString("0.00") + " return "
                    + Meta.I.prog[(int)Task.Return].ToString("0.00");
            bool firstHalf = false;
            for (int k = 0; k < 2; k++)
            {
                var t = tl[k];
                int tid = t.id;
                if (t.type != Water.Fresh) t.type = Water.Fresh;
                PlayerTools.I.SetTool(ToolId.Net);
                yield return FaceTank(t, 0.8f, -0.1f);
                for (int i = 0; i < 40; i++)
                {
                    FishRt target = null;
                    foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tid) { target = f; break; }
                    if (target == null) break;
                    var cam = PlayerController.Cam.transform;
                    var hp = target.v.transform.position;
                    Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(tid).V(hp));
                    yield return new WaitForSeconds(0.3f);
                    if (i % 3 == 2)
                    {
                        Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
                        yield return new WaitForSeconds(0.2f);
                    }
                }
                Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
                yield return new WaitForSeconds(0.3f);
                if (k == 0)
                {
                    var bp = bucket.T.position;
                    yield return LookFrom(bp + World.I.root.TransformDirection(new Vector3(0.62f, 0.02f, 0.62f)), bp + Vector3.up * 0.2f);
                    yield return Boot.Shot("b00_bucketfish");
                }
                for (float tt = 0; tt < 10f && t.level > 0.08f; tt += 0.25f)
                {
                    Cmd(w => w.B(TF.Cmd.Water).I(tid).F(-0.2f).B((byte)Water.Fresh));
                    yield return new WaitForSeconds(0.25f);
                }
                PlayerTools.I.SetTool(ToolId.Hands);
                yield return GrabHose(0);
                for (float tt = 0; tt < 10f && t.level < 0.95f; tt += 0.25f)
                {
                    Cmd(w => w.B(TF.Cmd.Water).I(tid).F(0.2f).B((byte)Water.Fresh));
                    yield return new WaitForSeconds(0.25f);
                }
                Cmd(w => w.B(TF.Cmd.HoseDrop).B(0));
                yield return new WaitForSeconds(0.3f);
                PlayerTools.I.SetTool(ToolId.Net);
                for (int i = 0; i < 30; i++)
                {
                    int left = 0;
                    foreach (var f in World.I.fish.Values) if (f.c == FC.Bucket) left++;
                    if (left == 0) break;
                    Cmd(w => w.B(TF.Cmd.NetScoop).I(bid));
                    yield return new WaitForSeconds(0.12f);
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(1).I(tid).V(t.v.transform.position));
                    yield return new WaitForSeconds(0.12f);
                }
                yield return new WaitForSeconds(1.2f);
                Log("after tank " + (k + 1) + ": " + Pr());
                if (k == 0)
                {
                    var pr = Meta.I.prog;
                    firstHalf = pr[(int)Task.Catch] > 0.05f && pr[(int)Task.Catch] < 0.95f && Mathf.Abs(pr[(int)Task.Drain] - 0.5f) < 0.05f
                        && Mathf.Abs(pr[(int)Task.Refill] - 0.5f) < 0.05f && pr[(int)Task.Return] > 0.05f && pr[(int)Task.Return] < 0.95f;
                }
            }
            var pf = Meta.I.prog;
            bool allDone = pf[(int)Task.Catch] > 0.99f && pf[(int)Task.Drain] > 0.99f && pf[(int)Task.Refill] > 0.99f
                && pf[(int)Task.Return] > 0.99f;
            Log(firstHalf && allDone ? "TWOTANK OK" : "TWOTANK FAIL (half " + firstHalf + ", done " + allDone + ")");
            yield return FaceTank(tl[0], 1.4f, -0.1f);
            if (bucket != null)
            {
                yield return LookFrom(bucket.T.position + World.I.root.TransformDirection(new Vector3(0.5f, 0.55f, 0.6f)),
                    bucket.T.position + Vector3.up * 0.15f);
                yield return Boot.Shot("b01_bucket");
            }
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}

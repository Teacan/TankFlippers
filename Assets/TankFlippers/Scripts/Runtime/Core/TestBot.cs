using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TF
{
    /// <summary>Automated play-throughs used for screenshots and smoke tests (-tf_test title|play|host|join).</summary>
    public static partial class TestBot
    {
        static void Log(string s) => Debug.Log("[TFTest] " + s);

        static void Cmd(System.Action<W> f)
        {
            var w = new W();
            f(w);
            NetGame.I.Cmd(w.ToArray());
        }

        public static IEnumerator Title()
        {
            Menus.ShowTitle();
            yield return new WaitForSeconds(3f);
            yield return Boot.Shot("title");
            Log("title: " + MenuList.Probe());
            Application.Quit();
        }

        /// <summary>Character select: every character picked once, shot when it has walked to the front (pick0..7).</summary>
        public static IEnumerator Pick()
        {
            Menus.ShowTitle();
            Options.Name = "Finn";
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                Options.Char = i;
                Menus.ShowScreenPublic(3);
                yield return new WaitForSeconds(2.4f);
                yield return Boot.Shot("pick" + i);
            }
            Application.Quit();
        }

        /// <summary>The character a test plays: -tf_char N, or the test's own default.</summary>
        static int TestChar(int def) => CharArt.Clamp(int.Parse(Boot.Arg("char", def.ToString())));

        static IEnumerator WaitGame(float timeout = 20)
        {
            float t = 0;
            while ((World.I == null || NetPlayer.Local == null || World.I.info == null || PlayerTools.I == null) && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            HUD.CloseAllPopups();
        }

        /// <summary>Carrying: a box and a tank box with both hands, the bucket / suitcase / gravel sack / fish bag by
        /// the handle, decor, a plant and gear in one hand. First person (cy..a) and seen from outside (cy..b).</summary>
        /// <summary>Every window pane sits on a wall of its own room (job houses stand all over the town: their glass
        /// used to land round the shop as loose slivers).</summary>
        public static IEnumerator WindowsTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            yield return new WaitForSeconds(1f);
            int n = 0, bad = 0;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (mr.name != "WindowGlass") continue;
                n++;
                var room = mr.transform.parent;
                Bounds b = default;
                bool any = false;
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "WindowGlass" || r.name == "Trim") continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                b.Expand(0.3f);
                bool ok = any && b.Contains(mr.bounds.center);
                if (!ok)
                {
                    bad++;
                    if (bad <= 8)
                        Log("pane off its room: " + mr.bounds.center.ToString("F1") + " room " + b.center.ToString("F1") + " size "
                            + b.size.ToString("F1"));
                }
            }
            Log("window panes " + n + ", off their room " + bad);
            var pl = PlayerController.I;
            var stand = pl.transform.position;
            float yaw0 = NetPlayer.Local.yaw;
            for (int i = 0; i < 4; i++)
            {
                pl.Teleport(stand, yaw0 + 90f * i, 0f);
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("wn0" + i);
            }
            yield return Finish(n > 0 && bad == 0 ? "WINDOWS OK" : "WINDOWS FAIL");
        }

        public static IEnumerator CarryTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            ItemDef First(ItemCat c, System.Func<ItemDef, bool> okf = null)
            {
                foreach (var d in ItemDB.InCat(c)) if (okf == null || okf(d)) return d;
                return null;
            }
            var heater = First(ItemCat.Equipment);
            var ship = First(ItemCat.Decor, d => d.name == "Pirate Ship");
            if (ship == null) ship = First(ItemCat.Decor);
            var items = new System.Collections.Generic.List<(string, int, int, int)>
            {
                ("box", ItemDB.Package, 0, 0), ("tankbox", ItemDB.TankStd, -1, 0), ("bucket", ItemDB.Bucket, -1, 0),
                ("case", ItemDB.TableCase, -1, 0),
                ("sack", ItemDB.GravelFirst, -1, 0), ("fishbag", ItemDB.FishBag, 0, 1), ("ship", ship.id, -1, 0),
                ("fern", First(ItemCat.Plant).id, -1, 0), ("heater", heater.id, -1, 0),
            };
            var pl = NetPlayer.Local;
            var stand = PlayerController.I.transform.position;
            float yaw = pl.yaw;
            var F = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var R = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var cam = PlayerController.Cam;
            int mask = cam.cullingMask;
            bool ok = true;
            int n = 0;
            foreach (var (name, id, content, count) in items)
            {
                n++;
                string tag = "cy" + n.ToString("00");
                yield return LookFrom(stand, stand + F * 3f + Vector3.up * 1.25f);
                var p = w.S_SpawnProp(id, stand + F + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, content, count,
                    NetBoot.LocalId);
                yield return new WaitForSeconds(0.8f);
                var s = Carry.Of(p);
                Carry.FirstPersonHands(cam.transform, p, out var hr, out var hl, out bool two);
                // the hands really touch it: the palm / fist sits on the item's bounds (+ a little slack)
                var inv = Quaternion.Inverse(p.T.rotation);
                float Gap(Carry.Hand h, bool fist)
                {
                    var at = h.wrist + h.rot * (fist ? ArmRig.FistCentre : new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale);
                    var l = inv * (at - p.T.position);
                    var q = Vector3.Max(s.min, Vector3.Min(s.max, l));
                    return (l - q).magnitude;
                }
                float gr = Gap(hr, s.style == CarryStyle.Handle), gl = two ? Gap(hl, false) : 0f;
                var vp = cam.WorldToViewportPoint(hr.wrist);
                bool seen = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
                bool good = gr < 0.03f && gl < 0.03f && (s.style == CarryStyle.Two) == two;
                if (!good) ok = false;
                Log("carry " + name + ": style " + s.style + " size " + s.Size.ToString("F2") + " two hands " + two + " gap R "
                    + gr.ToString("F3") + " L " + gl.ToString("F3") + " right hand on screen " + seen + (good ? "" : "  BAD"));
                yield return Boot.Shot(tag + "a_" + name);
                if (name == "bucket")
                {
                    // swing it: a quick turn of the view, the bucket lags behind and swings, then settles
                    float maxTilt = 0;
                    float pitch0 = -Mathf.Atan2(1.25f - NetPlayer.EyeH, 3f) * Mathf.Rad2Deg;
                    bool shot = false;
                    for (float t = 0; t < 1.2f; t += Time.deltaTime)
                    {
                        // a brisk mouse turn: 100 degrees in 0.35 s, eased
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f));
                        PlayerController.I.Teleport(stand, yaw + 100f * k, pitch0);
                        maxTilt = Mathf.Max(maxTilt, Vector3.Angle(p.T.up, Vector3.up));
                        if (!shot && t > 0.4f) { shot = true; yield return Boot.Shot(tag + "d_bucket_swing"); }
                        yield return null;
                    }
                    yield return new WaitForSeconds(2.5f);
                    float settled = Vector3.Angle(p.T.up, Vector3.up);
                    bool swung = maxTilt > 3f && settled < 2f;
                    if (!swung) ok = false;
                    Log("bucket swing: max tilt " + maxTilt.ToString("F1") + " deg, after 3 s " + settled.ToString("F1") + " deg"
                        + (swung ? "" : "  BAD"));
                }
                if (name == "box" || name == "bucket" || name == "fern")
                {
                    // looking down at it
                    yield return LookFrom(stand, stand + F * 1.2f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot(tag + "c_" + name + "_down");
                }
                // from outside: the same carry other players see
                Carry.ShowSelf = true;
                foreach (var r in pl.rig.rends) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cam.cullingMask = mask | (1 << Layers.LocalPlayer);
                PlayerController.CamOverride = true;
                if (ViewModel.I != null) ViewModel.I.hideModel = true;
                PlayerController.CamPos = stand + F * 1.35f + R * 0.75f + Vector3.up * 1.4f;
                PlayerController.CamRot = Quaternion.LookRotation(stand + Vector3.up * 1.0f - PlayerController.CamPos);
                yield return new WaitForSeconds(0.9f);
                yield return Boot.Shot(tag + "b_" + name + "_3p");
                PlayerController.CamOverride = false;
                if (ViewModel.I != null) ViewModel.I.hideModel = false;
                cam.cullingMask = mask;
                foreach (var r in pl.rig.rends) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                Carry.ShowSelf = false;
                w.S_RemoveProp(p);
                yield return new WaitForSeconds(0.3f);
            }
            Log(ok ? "CARRY OK" : "CARRY FAIL");
            Application.Quit();
        }

        static IEnumerator LookFrom(Vector3 pos, Vector3 target)
        {
            var d = target - (pos + Vector3.up * NetPlayer.EyeH);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            PlayerController.I.Teleport(pos, yaw, pitch);
            yield return new WaitForSeconds(0.4f);
        }

        static TankRt FirstTank()
        {
            foreach (var t in World.I.tanks.Values) return t;
            return null;
        }

        /// <summary>Walk to the water trailer and take a hose off its reel (0 fresh, 1 salt).</summary>
        static IEnumerator GrabHose(int idx)
        {
            var reel = World.I.root.TransformPoint(World.I.info.hoseReels[idx]);
            var stand = reel + World.I.root.TransformDirection(Quaternion.Euler(0, World.I.info.trailerYaw, 0) * Vector3.right) * 1.4f;
            stand.y = World.I.root.position.y;
            if (Physics.Raycast(stand + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                stand.y = hit.point.y + 0.02f;
            yield return LookFrom(stand, reel);
            Cmd(w => w.B(TF.Cmd.HoseGrab).B((byte)idx));
            yield return new WaitForSeconds(0.5f);
            Log("hose " + idx + " holder " + World.I.hoseHolder[idx] + " (me " + NetBoot.LocalId + ")");
        }

        /// <summary>Stand in front of a tank, looking at it.</summary>
        static IEnumerator FaceTank(TankRt t, float dist = 1.1f, float height = 0.25f, float side = 0)
        {
            var tv = t.v;
            var front = tv.transform.TransformPoint(new Vector3(side, 0, tv.spec.size.z * 0.5f + dist));
            front.y = World.I.root.position.y;
            if (Physics.Raycast(front + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                front.y = hit.point.y + 0.02f;
            var target = tv.transform.TransformPoint(new Vector3(side * 0.5f, tv.glassBottom + tv.spec.size.y * 0.5f + height, 0));
            yield return LookFrom(front, target);
        }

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
            int faces = cust.rig.faces != null ? cust.rig.faces.Length : 0;
            Log("customer " + cust.npcName + " expressions " + faces);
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
            Log("wet after sprays " + cust.wet.ToString("0.00") + (faces == 6 && cust.wet > 0.3f ? "  FACES OK" : "  FACES FAIL"));
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>A whole backyard pond job (-tf_test pond, -tf_loc 12/13): you can't walk into the pond, net all
        /// fish into the bucket, drain, scrape the far wall (algae must come off the liner), finish the rest, refill
        /// from the trailer, put the fish back and get paid.</summary>
        public static IEnumerator Pond()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            int loc = int.Parse(Boot.Arg("loc", "12"));
            var j = Jobs.Make(loc, new System.Random(7), Meta.I.Level);
            j.tasks = (1 << (int)Task.Catch) | (1 << (int)Task.Drain) | (1 << (int)Task.GlassIn) | (1 << (int)Task.Gravel)
                | (1 << (int)Task.Refill) | (1 << (int)Task.Return);
            j.broken = 0;
            j.junk = 0;
            j.decorWanted = 0;
            j.fish = 6;
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var pond = FirstTank();
            Log("pond loc " + World.I.locId + " tanks " + World.I.tanks.Count + " pond " + (pond != null && pond.v.spec.Pond) + " fish "
                + World.I.fish.Count + " tasks " + j.tasks.ToString("X"));
            if (pond == null || !pond.v.spec.Pond)
            {
                Log("POND FAIL: no pond");
                Application.Quit();
                yield break;
            }
            var tv = pond.v;
            var s = tv.spec.size;
            yield return FaceTank(pond, 0.75f, -0.2f);
            yield return Boot.Shot("q01_pond");
            // outdoor gear only, and no dirt where the rock steps hide the wall / bottom
            int gear = 0, tankGear = 0;
            foreach (var p in World.I.props.Values) if (p.tank == pond.id && p.def.cat == ItemCat.Equipment)
            {
                if (p.def.pond) gear++; else tankGear++;
            }
            Log("pond gear " + gear + " aquarium gear " + tankGear + (gear >= 2 && tankGear == 0 ? "  POND GEAR OK" : "  POND GEAR FAIL"));
            int hiddenCells = 0, hiddenDirty = 0;
            foreach (var ds in new[] { tv.panes[0], tv.panes[1], tv.panes[2], tv.panes[3], tv.gravel })
                if (ds != null && ds.mask != null) for (int i = 0; i < ds.mask.Length; i++)
                    if (ds.mask[i] == 0)
                    {
                        hiddenCells++;
                        if (ds.data[i] > 0) hiddenDirty++;
                    }
            Log("cells hidden by the steps / rim " + hiddenCells + ", dirty " + hiddenDirty
                + (hiddenCells > 0 && hiddenDirty == 0 ? "  POND STEPS CLEAN OK" : "  POND STEPS CLEAN FAIL"));
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(-s.x * 0.5f + 1.1f, tv.glassBottom + s.y + 1.3f,
                s.z * 0.5f + 1.0f)),
                tv.transform.TransformPoint(new Vector3(-s.x * 0.5f + 0.25f, tv.glassBottom + s.y * 0.4f, s.z * 0.5f - 0.3f)));
            yield return Boot.Shot("q01b_steps");
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + s.y + 1.5f, s.z * 0.5f + 1.6f)),
                tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + s.y, -s.z * 0.5f)));
            yield return Boot.Shot("q01c_gear");

            // ---- 1. walking into the pond is blocked
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return FaceTank(pond, 0.35f, -0.4f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(1.6f);
            In.FakeMove = Vector2.zero;
            var lp = tv.transform.InverseTransformPoint(PlayerController.I.transform.position);
            bool inside = Mathf.Abs(lp.x) < s.x * 0.5f - 0.05f && Mathf.Abs(lp.z) < s.z * 0.5f - 0.05f;
            Log("walked at the pond: player at " + lp.ToString("0.00") + (inside ? "  POND BLOCK FAIL" : "  POND BLOCK OK"));
            yield return Boot.Shot("q02_edge");

            // ---- 2. net every fish into the bucket
            PropRt bucket = FindProp(p => p.def.model == PM.Bucket);
            if (bucket != null) World.I.TestFillBucket(bucket); // buckets start empty now
            int bid = bucket != null ? bucket.id : -1, tid = pond.id;
            PlayerTools.I.SetTool(ToolId.Net);
            yield return FaceTank(pond, 0.8f, -0.1f);
            for (int i = 0; i < 40; i++)
            {
                FishRt target = null;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tid) { target = f; break; }
                if (target == null) break;
                var cam = PlayerController.Cam.transform;
                var hp = target.v.transform.position;
                Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(tid).V(hp));
                yield return new WaitForSeconds(0.3f);
                if (i % 3 == 2 && bid >= 0)
                {
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
                    yield return new WaitForSeconds(0.2f);
                }
            }
            if (bid >= 0)
            {
                Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
                yield return new WaitForSeconds(0.3f);
            }
            int inPond = 0, inBucket = 0;
            foreach (var f in World.I.fish.Values)
            {
                if (f.c == FC.Tank && f.cid == tid) inPond++;
                if (f.c == FC.Bucket) inBucket++;
            }
            Log("netted: pond " + inPond + " bucket " + inBucket + " catch " + Meta.I.prog[(int)Task.Catch].ToString("0.00"));

            // ---- 3. drain, climb in (the wall is off once it's empty) and scrape a wall up close
            for (float t = 0; t < 10f && pond.level > 0.08f; t += 0.25f)
            {
                Cmd(w => w.B(TF.Cmd.Water).I(tid).F(-0.2f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(0.6f);
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return FaceTank(pond, 0.35f, -0.5f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(1.4f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            lp = tv.transform.InverseTransformPoint(PlayerController.I.transform.position);
            Log("drained (level " + pond.level.ToString("0.00") + "), walked in: player at " + lp.ToString("0.00") + " in pond "
                + tv.LocalInPond + (tv.LocalInPond ? "  POND ENTER OK" : "  POND ENTER FAIL"));
            yield return Boot.Shot("q03a_inside");
            float far0 = tv.panes[1].LayerClean01(0);
            var inPos = tv.transform.TransformPoint(new Vector3(0.1f, tv.baseY + 0.02f, -s.z * 0.5f + 0.75f));
            yield return LookFrom(inPos, tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + s.y * 0.4f, -s.z * 0.5f)));
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return new WaitForSeconds(0.4f);
            In.FakeLMB = true;
            for (float t = 0; t < 3.5f; t += Time.deltaTime)
            {
                var tgt = tv.transform.TransformPoint(new Vector3(Mathf.Sin(t * 2.6f) * s.x * 0.3f,
                    tv.glassBottom + s.y * (0.4f + 0.25f * Mathf.Sin(t * 1.5f)), -s.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                if (t > 1.2f && t < 1.25f) yield return Boot.Shot("q03b_scrape");
                yield return null;
            }
            In.FakeLMB = false;
            float far1 = tv.panes[1].LayerClean01(0);
            Log("far wall algae clean " + far0.ToString("0.00") + " -> " + far1.ToString("0.00")
                + (far1 > far0 + 0.05f ? "  POND SCRAPE OK" : "  POND SCRAPE FAIL"));
            // climb out over the corner steps
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(-s.x * 0.5f + 0.9f, tv.baseY + 0.02f, s.z * 0.5f - 0.28f)),
                tv.transform.TransformPoint(new Vector3(-s.x * 0.5f - 2f, 0.9f, s.z * 0.5f - 0.28f)));
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.2f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            lp = tv.transform.InverseTransformPoint(PlayerController.I.transform.position);
            Log("climbed out via the steps: player at " + lp.ToString("0.00") + " in pond " + tv.LocalInPond
                + (!tv.LocalInPond && lp.y > tv.glassBottom + s.y * 0.5f ? "  POND EXIT OK" : "  POND EXIT FAIL"));
            // the other walls and the bottom: walking round the pond is the same thing again, so clear them directly
            for (int i = 0; i < 4; i++) tv.panes[i].ClearLayer(0);
            tv.gravel.ClearLayer(-1);
            yield return new WaitForSeconds(1.2f);

            // ---- 4. refill from the trailer, then put the fish back
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return GrabHose(0);
            yield return FaceTank(pond, 0.9f, -0.1f);
            In.FakeLMB = true;
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("q04_refill");
            In.FakeLMB = false;
            for (float t = 0; t < 10f && pond.level < 0.95f; t += 0.25f)
            {
                Cmd(w => w.B(TF.Cmd.Water).I(tid).F(0.2f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(0.25f);
            }
            Cmd(w => w.B(TF.Cmd.HoseDrop).B(0));
            yield return new WaitForSeconds(0.3f);
            PlayerTools.I.SetTool(ToolId.Net);
            for (int i = 0; i < 30 && bid >= 0; i++)
            {
                int left = 0;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Bucket) left++;
                if (left == 0) break;
                Cmd(w => w.B(TF.Cmd.NetScoop).I(bid));
                yield return new WaitForSeconds(0.12f);
                Cmd(w => w.B(TF.Cmd.NetRelease).B(1).I(tid).V(tv.transform.position));
                yield return new WaitForSeconds(0.12f);
            }
            yield return new WaitForSeconds(1.5f);
            yield return FaceTank(pond, 0.75f, -0.2f);
            yield return Boot.Shot("q05_done");
            Log("pond progress " + string.Join(",", Meta.I.prog) + " level " + pond.level.ToString("0.00"));
            int money0 = Meta.I.money;
            Cmd(w => w.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("q06_payout");
            HUD.CloseAllPopups();
            Log("back home loc " + World.I.locId + " money " + money0 + " -> " + Meta.I.money
                + (World.I.locId == 0 && Meta.I.money > money0 ? "  POND JOB OK" : "  POND JOB FAIL (" + World.I.jobOut + ")"));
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

        /// <summary>Cleaning feel (-tf_test cleanfeel): every prop can be cleaned to 100% from outside, a grimy sponge is
        /// clearly slower, sweeping past the glass edge keeps the sponge on, scrubbing holds you at the glass, tank card.</summary>
        public static IEnumerator CleanFeel()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            HUD.CloseAllPopups();

            // ---- 1. reachability: brush every prop model from 26 directions, it must come fully clean
            var seen = new System.Collections.Generic.HashSet<PM>();
            int models = 0, bad = 0;
            var badList = new System.Text.StringBuilder();
            var holder = new GameObject("ReachTest").transform;
            holder.position = new Vector3(0, -50, 0);
            var t0 = Time.realtimeSinceStartup;
            foreach (var d in ItemDB.All)
            {
                if (d.cat != ItemCat.Decor && d.cat != ItemCat.Plant && d.cat != ItemCat.Equipment) continue;
                if (!seen.Add(d.model)) continue;
                var pv = PropView.Create(d.model, holder);
                if (pv.dirt == null) { Object.Destroy(pv.gameObject); continue; }
                models++;
                var ds = pv.dirt;
                ds.Generate(1234 + models, 0.9f, DirtKind.Algae);
                ds.MaskToMesh(pv.mf.sharedMesh);
                var mesh = pv.mf.sharedMesh;
                var b = mesh.bounds;
                float radius = Mathf.Clamp(b.extents.magnitude * 0.26f, 0.03f, 0.08f);
                float stepR = radius * 0.6f;
                var dirs = new System.Collections.Generic.List<Vector3>();
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) dirs.Add(new Vector3(x, y, z).normalized);
                float ext = b.extents.magnitude + 0.02f;
                foreach (var dir in dirs)
                {
                    var u = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    var v = Vector3.Cross(dir, u);
                    int n = Mathf.CeilToInt(ext * 2 / stepR);
                    for (int i = 0; i <= n; i++)
                        for (int j = 0; j <= n; j++)
                        {
                            var o = b.center - dir * (ext + 0.05f) + u * (-ext + i * stepR) + v * (-ext + j * stepR);
                            if (MeshRay.CastLocal(mesh, o, dir, ext * 3f, out float tt, out _)) ds.Stroke(o + dir * tt, radius, 255, -1);
                        }
                }
                // then aim at whatever is left, like a player would: rays at each dirty voxel from every side
                for (int pass = 0; pass < 2 && ds.Clean01 < 0.999f; pass++)
                    for (int z = 0; z < ds.nz; z++) for (int y = 0; y < ds.ny; y++)
                        for (int x = 0; x < ds.nx; x++)
                        {
                            int ii = x + ds.nx * (y + ds.ny * z);
                            if (ds.data[ii] == 0) continue;
                            var c = new Vector3(ds.min.x + (x + 0.5f) * ds.size.x / ds.nx, ds.min.y + (y + 0.5f) * ds.size.y / ds.ny,
                                ds.min.z + (z + 0.5f) * ds.size.z / ds.nz);
                            foreach (var dir in dirs)
                            {
                                var o = c - dir * (ext * 2f + 0.05f);
                                if (MeshRay.CastLocal(mesh, o, dir, ext * 4f, out float tt, out _)
                                    && (o + dir * tt - c).magnitude < radius * 0.9f)
                                {
                                    ds.Stroke(o + dir * tt, radius, 255, -1);
                                    if (ds.data[ii] == 0) break;
                                }
                            }
                        }
                if (ds.Clean01 < 0.999f)
                {
                    bad++;
                    badList.Append(d.model + " " + (ds.Clean01 * 100).ToString("0.0") + "%  ");
                    var sbx = new System.Text.StringBuilder("DEBUG " + d.model + " res " + ds.nx + "x" + ds.ny + "x" + ds.nz + " bounds "
                        + b.size.ToString("0.000") + " r " + radius.ToString("0.000") + " left:");
                    int shown = 0;
                    for (int z = 0; z < ds.nz && shown < 8; z++) for (int y = 0; y < ds.ny && shown < 8; y++)
                        for (int x = 0; x < ds.nx && shown < 8; x++)
                        {
                            int ii = x + ds.nx * (y + ds.ny * z);
                            if (ds.data[ii] > 0)
                            {
                                shown++;
                                sbx.Append(
                                    " " + new Vector3(ds.min.x + (x + 0.5f) * ds.size.x / ds.nx, ds.min.y + (y + 0.5f) * ds.size.y / ds.ny,
                                        ds.min.z + (z + 0.5f) * ds.size.z / ds.nz).ToString("0.000") + "=" + ds.data[ii]);
                            }
                        }
                    Log(sbx.ToString());
                    // probe the first leftover voxel from every side
                    for (int ii = 0; ii < ds.data.Length; ii++)
                    {
                        if (ds.data[ii] == 0) continue;
                        int x = ii % ds.nx, y = ii / ds.nx % ds.ny, z = ii / (ds.nx * ds.ny);
                        var c = new Vector3(ds.min.x + (x + 0.5f) * ds.size.x / ds.nx, ds.min.y + (y + 0.5f) * ds.size.y / ds.ny,
                            ds.min.z + (z + 0.5f) * ds.size.z / ds.nz);
                        var pb = new System.Text.StringBuilder("DEBUG probe " + c.ToString("0.000") + " mask " + ds.mask[ii] + " tris "
                            + mesh.triangles.Length / 3 + " subs " + mesh.subMeshCount + ":");
                        foreach (var dir in dirs)
                        {
                            var o = c - dir * (ext * 2f + 0.05f);
                            bool h = MeshRay.CastLocal(mesh, o, dir, ext * 4f, out float tt, out _);
                            pb.Append(" " + (h ? ((o + dir * tt - c).magnitude * 100).ToString("0.0") : "-"));
                        }
                        Log(pb.ToString());
                        break;
                    }
                }
                Object.Destroy(pv.gameObject);
                if (models % 6 == 0) yield return null;
            }
            Object.Destroy(holder.gameObject);
            {
                int fishWithNan = 0;
                for (int i = 0; i < FishDB.All.Count; i++)
                {
                    var fm = FishArt.Get(FishDB.All[i]).mesh;
                    int c = 0;
                    foreach (var vv in fm.vertices) if (float.IsNaN(vv.x) || float.IsNaN(vv.y) || float.IsNaN(vv.z)) c++;
                    if (c > 0)
                    {
                        fishWithNan++;
                        if (fishWithNan <= 5) Log("NaN verts in fish " + FishDB.All[i].name + ": " + c + " of " + fm.vertexCount);
                    }
                }
                Log("fish meshes with NaN vertices: " + fishWithNan + (fishWithNan == 0 ? "  FISHMESH OK" : "  FISHMESH FAIL"));
            }
            Log("reach: " + models + " prop models brushed from 26 sides in " + (Time.realtimeSinceStartup - t0).ToString("0.0")
                + " s, not fully clean: " + bad + " " + badList + (bad == 0 ? "  REACH OK" : "  REACH FAIL"));

            // ---- 2. a job tank for the sponge tests
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var tk = FirstTank();
            if (tk == null)
            {
                Log("CLEANFEEL FAIL: no tank");
                Application.Quit();
                yield break;
            }
            var tv = tk.v;
            var sz = tv.spec.size;
            var pane = tv.panes[0];
            foreach (var ps in tv.panes) ps.Generate(99, 0.5f, DirtKind.Smudge, 1);
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return FaceTank(tk, 0.75f, 0.0f);
            yield return Boot.Shot("c01_card");
            {
                // a push moves dirt, it never makes or loses any
                long s0 = pane.layerSum[1];
                int mv = 0;
                for (int i = 0; i < 40; i++)
                    mv += pane.Smear(new Vector3(0.1f + 0.1f * Mathf.Sin(i * 0.7f), 0.05f * Mathf.Cos(i), 0),
                        new Vector3(0.03f * Mathf.Cos(i * 0.7f), 0.02f * Mathf.Sin(i * 1.3f), 0), 0.08f, 1);
                Log("smear: moved " + mv + ", dirt " + s0 + " -> " + pane.layerSum[1]
                    + (mv > 5000 && s0 == pane.layerSum[1] ? "  SMEAR OK" : "  SMEAR FAIL"));
            }
            // grime effect: same swipes with a fresh and a filthy sponge on fresh dirt
            float[] removed = new float[2];
            long shifted = 0;
            int dbg = 0;
            for (int k = 0; k < 2; k++)
            {
                var cells0 = (byte[])pane.data.Clone();
                PlayerTools.SpongeGrime = k == 0 ? 0f : 1f;
                long before = pane.layerSum[1];
                In.FakeLMB = true;
                for (float t = 0; t < 1.6f; t += Time.deltaTime)
                {
                    PlayerController.I.LookAtPoint(
                        tv.transform.TransformPoint(new Vector3((k == 0 ? -0.25f : 0.25f) * sz.x + Mathf.Sin(t * 7f) * sz.x * 0.12f,
                            tv.glassBottom + sz.y * (0.4f + 0.15f * Mathf.Sin(t * 5f)), sz.z * 0.5f)));
                    if (k == 0) PlayerTools.SpongeGrime = Mathf.Min(PlayerTools.SpongeGrime, 0.05f);
                    else
                    {
                        if (PlayerTools.SpongeGrime < 1f || !PlayerTools.I.engaged) dbg++;
                        PlayerTools.SpongeGrime = 1f;
                    }
                    yield return null;
                }
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.2f);
                removed[k] = before - pane.layerSum[1];
                if (k == 1)
                {
                    PlayerController.I.LookAtPoint(
                        tv.transform.TransformPoint(new Vector3(0.1f, tv.glassBottom + sz.y * 0.45f, sz.z * 0.5f)));
                    yield return null;
                    for (int i = 0; i < cells0.Length; i++) shifted += Mathf.Abs(cells0[i] - pane.data[i]);
                    yield return Boot.Shot("c01b_smear");
                }
            }
            // a full sponge takes nothing off, but it does push the dirt around
            Log("sponge: fresh removed " + removed[0] + ", full removed " + removed[1] + " and pushed " + shifted / 2 + " around (" + dbg
                + " odd frames)"
                + (Mathf.Abs(removed[1]) < removed[0] * 0.01f && removed[0] > 0 && shifted / 2 > removed[0] * 0.1f ? "  GRIME EFFECT OK"
                    : "  GRIME EFFECT FAIL"));
            // grime fill rate: a full 6 s of scrubbing on fresh dirt from zero
            foreach (var ps in tv.panes) ps.Generate(7, 0.6f, DirtKind.Smudge, 1);
            PlayerTools.SpongeGrime = 0;
            In.FakeLMB = true;
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(
                    tv.transform.TransformPoint(new Vector3(Mathf.Sin(t * 3f) * sz.x * 0.38f,
                        tv.glassBottom + sz.y * (0.45f + 0.3f * Mathf.Sin(t * 1.7f)), sz.z * 0.5f)));
                if (t > 4f && t < 4.05f) yield return Boot.Shot("c02_grime");
                yield return null;
            }
            In.FakeLMB = false;
            float g6 = PlayerTools.SpongeGrime;
            // the starter sponge is full after about a pane of thick smudges
            Log("sponge grime after 6 s of scrubbing: " + g6.ToString("0.00") + ", pane " + (pane.LayerClean01(1) * 100f).ToString("0")
                + " % clean" + (g6 > 0.6f ? "  GRIME RATE OK" : "  GRIME RATE FAIL"));
            In.FakeKey = UnityEngine.InputSystem.Key.R;
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("c03_wring");
            yield return new WaitForSeconds(0.6f);
            Log("wrung out: grime " + PlayerTools.SpongeGrime.ToString("0.00")
                + (PlayerTools.SpongeGrime < 0.01f ? "  WRING OK" : "  WRING FAIL"));
            // sticky: sweep the aim well past the side of the tank while holding the sponge on
            yield return FaceTank(tk, 0.75f, 0.0f);
            PlayerTools.SpongeGrime = 0;
            In.FakeLMB = true;
            int engagedFrames = 0, frames = 0;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                float x = Mathf.Lerp(0.2f, 0.85f, t / 1.5f) * sz.x; // to 35 % beyond the right edge
                PlayerController.I.LookAtPoint(tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + sz.y * 0.5f, sz.z * 0.5f)));
                if (t > 0.3f)
                {
                    frames++;
                    if (PlayerTools.I.engaged) engagedFrames++;
                }
                yield return null;
            }
            In.FakeLMB = false;
            Log("sticky: sponge stayed on the glass " + engagedFrames + "/" + frames + " frames sweeping past the edge"
                + (engagedFrames > frames * 0.9f ? "  STICKY OK" : "  STICKY FAIL"));
            // leash: walk backwards while scrubbing
            yield return FaceTank(tk, 0.75f, 0.0f);
            var startPos = PlayerController.I.transform.position;
            In.FakeLMB = true;
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + sz.y * 0.5f, sz.z * 0.5f)));
                yield return null;
            }
            In.FakeMove = new Vector2(0, -1);
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + sz.y * 0.5f, sz.z * 0.5f)));
                yield return null;
            }
            In.FakeMove = Vector2.zero;
            In.FakeLMB = false;
            float back = Vector3.Distance(Flat(startPos), Flat(PlayerController.I.transform.position));
            Log("leash: backed off " + back.ToString("0.00") + " m while scrubbing"
                + (back < 0.3f ? "  SCRUBHOLD OK" : "  SCRUBHOLD FAIL"));
            yield return new WaitForSeconds(0.2f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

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
            for (int k = 0; k < 24 && t.gravelOut < 1f; k++)
            {
                Cmd(w => w.B(TF.Cmd.Scoop).I(tid));
                yield return new WaitForSeconds(0.08f);
                if (k == 10) { yield return FaceTank(t, 1.0f, -0.1f); yield return Boot.Shot("k04_scooping"); }
            }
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
                for (int k = 0; k < 24 && jt.gravelOut < 1f; k++)
                {
                    Cmd(w => w.B(TF.Cmd.Scoop).I(jtid));
                    yield return new WaitForSeconds(0.06f);
                }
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

        /// <summary>Dirt visibility: prop masks, faint dirt film and the near-done outline (-tf_test dirt).</summary>
        /// <summary>Straight to a job at a location (helper for the picture and scan tests).</summary>
        public static IEnumerator GoTo(int loc)
        {
            Meta.I.board.Insert(0, Jobs.Make(loc, new System.Random(5 + loc), Meta.I.Level));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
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

        public static IEnumerator Dirt()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(3);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt == null)
            {
                Log("DIRT FAIL: no tank");
                Application.Quit();
                yield break;
            }
            // masks: how much of each prop's volume could hold dirt at all
            foreach (var p in World.I.props.Values)
            {
                var d = p.v.dirt;
                if (d == null || d.mask == null) continue;
                int on = 0;
                foreach (var b in d.mask) on += b;
                Log("mask " + p.def.name + ": " + on + "/" + d.mask.Length + " voxels (" + (100f * on / d.mask.Length).ToString("0")
                    + "%), dirt " + d.initialSum);
            }
            var tv = jt.v;
            var front = tv.panes[0];
            // 1. scrub ~90 % of the inner algae off the front glass, leaving three patches
            float pw = tv.spec.size.x, ph = tv.spec.size.y;
            var keep = new[] { new Vector2(-0.3f, -0.25f), new Vector2(0.25f, 0.2f), new Vector2(0.05f, -0.35f) };
            for (float y = -ph / 2; y <= ph / 2; y += 0.02f)
                for (float x = -pw / 2; x <= pw / 2; x += 0.02f)
                {
                    bool skip = false;
                    foreach (var k in keep) if (Vector2.Distance(new Vector2(x / (pw / 2), y / (ph / 2)), k) < 0.2f) skip = true;
                    if (!skip) front.Stroke(new Vector3(x, y, 0), 0.03f, 255, 0);
                }
            // without the Eagle Eye perk nothing shows where dirt is left
            yield return FaceTank(jt, 0.75f, 0.05f);
            yield return new WaitForSeconds(0.8f);
            float noPerk = front.RevealShown(0);
            yield return Boot.Shot("d00_no_perk");
            Meta.I.perks[(int)Perk.EagleEye] = 1;
            Log("front glass inner clean " + front.LayerClean01(0).ToString("0.000") + " (outline from " + DirtSurface.RevealAt + ")");
            yield return FaceTank(jt, 0.75f, 0.05f);
            yield return new WaitForSeconds(0.8f);
            Log("reveal shown " + front.RevealShown(0).ToString("0.00") + ", without the perk " + noPerk.ToString("0.00"));
            Log(front.LayerClean01(0) >= DirtSurface.RevealAt && front.RevealShown(0) > 0.99f && noPerk < 0.01f ? "REVEAL OK"
                : "REVEAL FAIL");
            yield return Boot.Shot("d01_glass_outline");
            // 2. a decor prop: scrub all but one side
            PropRt deco = null;
            foreach (var p in World.I.props.Values) if (p.v.dirt != null && p.v.dirt.initialSum > 0 && p.def.cat == ItemCat.Decor)
            {
                deco = p;
                break;
            }
            if (deco != null)
            {
                var d = deco.v.dirt;
                for (float z = 0; z <= 1; z += 0.04f)
                    for (float y = 0; y <= 1; y += 0.04f)
                        for (float x = 0; x <= 0.8f; x += 0.04f)
                            d.Stroke(d.min + Vector3.Scale(d.size, new Vector3(x, y, z)), 0.02f, 255, -1);
                Log("decor " + deco.def.name + " clean " + d.Clean01.ToString("0.000"));
                // take it out and put it on the floor in front of the tank to look at it
                int did = deco.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(did));
                yield return new WaitForSeconds(0.3f);
                var floorAt = tv.transform.TransformPoint(new Vector3(0.0f, 0, tv.spec.size.z * 0.5f + 0.7f));
                floorAt.y = World.I.root.position.y;
                Cmd(w => w.B(TF.Cmd.Place).I(did).V(floorAt).Q(Quaternion.Euler(0, 200, 0)).I(-1));
                yield return new WaitForSeconds(0.4f);
                var c = deco.T.position;
                var stand2 = c + new Vector3(0.55f, 0, 0.7f);
                stand2.y = World.I.root.position.y;
                yield return LookFrom(stand2, c + Vector3.up * 0.05f);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("d02_decor_outline");
            }
            // 3. faint film: knock the back glass outer smudges down to very low values; they must still show
            var back = tv.panes[1];
            for (float y = -ph / 2; y <= ph / 2; y += 0.02f)
                for (float x = -pw / 2; x <= pw / 2; x += 0.02f) back.Stroke(new Vector3(x, y, 0), 0.03f, 0, 1);
            var left = tv.panes[2];
            for (int i = 0; i < left.data.Length / 2; i++)
                // inner layer: one half faint, the other clean
                left.data[i] = (byte)((i % left.nx) < left.nx / 2 ? Mathf.Min(left.data[i], 14) : 0);
            left.Recount(false);
            left.Apply();
            var lp = tv.transform.TransformPoint(new Vector3(-tv.spec.size.x * 0.5f - 0.9f, 0, 0));
            lp.y = World.I.root.position.y;
            yield return LookFrom(lp, tv.transform.TransformPoint(new Vector3(-tv.spec.size.x * 0.5f, tv.glassBottom + ph * 0.5f, 0)));
            yield return new WaitForSeconds(0.4f);
            Log("left glass inner faint: clean " + left.LayerClean01(0).ToString("0.00"));
            yield return Boot.Shot("d03_faint_film");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>First-person arms: every tool's viewmodel, a grab, the sponge on glass, the brush on decor (-tf_test arms).</summary>
        public static IEnumerator Arms()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            foreach (var up in ItemDB.All) if (up.cat == ItemCat.Tool && !Meta.I.upgrades.Contains(up.id) && up.tier == 1)
                Meta.I.upgrades.Add(up.id);
            var t = FirstTank();
            yield return FaceTank(t, 1.0f, 0.1f, 0.3f);
            foreach (var tl in PlayerTools.I.Available())
            {
                PlayerTools.I.SetTool(tl);
                yield return new WaitForSeconds(0.55f);
                yield return Boot.Shot("a0" + (int)tl + "_" + tl);
            }
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return new WaitForSeconds(0.4f);
            ViewModel.I.Grab();
            yield return new WaitForSeconds(0.14f);
            yield return Boot.Shot("a10_grab");
            // sponge pressed on the glass, scrubbing
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return FaceTank(t, 0.7f, 0.0f, 0.1f);
            In.FakeLMB = true;
            for (float k = 0; k < 1.4f; k += Time.deltaTime)
            {
                var tgt = t.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 5) * 0.2f + 0.1f,
                    t.v.glassBottom + t.v.spec.size.y * 0.55f, t.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            yield return Boot.Shot("a11_sponge_glass");
            // lower on the glass: the elbow has to bend more
            for (float k = 0; k < 0.8f; k += Time.deltaTime)
            {
                var tgt = t.v.transform.TransformPoint(new Vector3(-0.15f, t.v.glassBottom + t.v.spec.size.y * 0.2f,
                    t.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            yield return Boot.Shot("a12_sponge_low");
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.3f);
            // brush on a decoration inside the tank
            var deco = FindProp(p => p.tank == t.id && p.slot < 0 && p.v.dirt != null);
            if (deco != null)
            {
                PlayerTools.I.SetTool(ToolId.Brush);
                var c = deco.v.GetComponentInChildren<Renderer>().bounds.center;
                var stand = c - t.v.transform.forward * -1f; // in front of the tank
                stand = t.v.transform.TransformPoint(new Vector3(0, 0, t.v.spec.size.z * 0.5f + 0.75f));
                stand.y = World.I.root.position.y;
                yield return LookFrom(stand, c);
                In.FakeLMB = true;
                for (float k = 0; k < 1.2f; k += Time.deltaTime)
                {
                    PlayerController.I.LookAtPoint(c + new Vector3(Mathf.Sin(k * 6) * 0.03f, 0.02f, 0));
                    yield return null;
                }
                yield return Boot.Shot("a13_brush_decor");
                In.FakeLMB = false;
            }
            else Log("arms: no decor in the shop tank");
            // gravel vac pushed into the gravel
            PlayerTools.I.SetTool(ToolId.GravelVac);
            yield return FaceTank(t, 0.7f, -0.3f, -0.2f);
            In.FakeLMB = true;
            for (float k = 0; k < 1.0f; k += Time.deltaTime)
            {
                var g = t.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 4) * 0.15f - 0.1f, t.v.baseY + 0.01f, 0.05f));
                PlayerController.I.LookAtPoint(g);
                yield return null;
            }
            yield return Boot.Shot("a14_vac");
            In.FakeLMB = false;
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>In-hand cleaning: hold a dirty decoration up close, scrub, turn it, scrub the other side (-tf_test
        /// handclean).</summary>
        public static IEnumerator HandClean()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            PropRt deco = null;
            float best = -1;
            foreach (var kv in w.jobDecorOrig)
                if (w.props.TryGetValue(kv.Key, out var p) && PlayerTools.CanInspect(p)
                    && p.v.mf.sharedMesh.bounds.extents.magnitude > best)
                {
                    deco = p;
                    best = p.v.mf.sharedMesh.bounds.extents.magnitude;
                }
            if (deco == null)
            {
                Log("HANDCLEAN FAIL: no client decor");
                Application.Quit();
                yield break;
            }
            yield return FaceTank(jt, 0.9f, 0.1f);
            int did = deco.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(did));
            yield return new WaitForSeconds(0.5f);
            PlayerTools.I.BeginInspect();
            yield return new WaitForSeconds(0.6f);
            var ds = deco.v.dirt;
            float c0 = ds.Clean01;
            Log("inspecting " + deco.def.name + " " + PlayerTools.I.Inspecting + ", left hand " + PlayerTools.I.LeftHandShown + ", clean "
                + c0.ToString("0.000"));
            yield return Boot.Shot("h01_inspect");
            In.FakeLMB = true;
            for (float t = 0; t < 4f; t += Time.deltaTime)
            {
                // sweep the whole visible side: fast scrub circles drifting across a wide Lissajous path
                In.FakeLook = new Vector2(Mathf.Cos(t * 9f) * 12f + Mathf.Cos(t * 1.3f) * 2.5f,
                    Mathf.Sin(t * 6.5f) * 9f + Mathf.Sin(t * 1.9f) * 2.5f);
                if (t > 2f && t - Time.deltaTime <= 2f) yield return Boot.Shot("h02_scrub");
                yield return null;
            }
            float c1 = ds.Clean01;
            In.FakeLMB = false;
            In.FakeRMB = true;
            for (float t = 0; t < 0.9f; t += Time.deltaTime) { In.FakeLook = new Vector2(22f, 6f); yield return null; }
            In.FakeRMB = false;
            In.FakeLook = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("h03_turned");
            In.FakeLMB = true;
            for (float t = 0; t < 3f; t += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(t * 8f) * 12f + Mathf.Cos(t * 1.4f) * 2.5f,
                    Mathf.Sin(t * 5.5f) * 9f + Mathf.Sin(t * 2.1f) * 2.5f);
                yield return null;
            }
            In.FakeLMB = false;
            In.FakeLook = Vector2.zero;
            float c2 = ds.Clean01;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("h04_after");
            Log("scrub frames on the object: " + PlayerTools.I.inspHits);
            Log("hand clean " + c0.ToString("0.000") + " -> " + c1.ToString("0.000") + " -> turned -> " + c2.ToString("0.000")
                + (c1 > c0 + 0.05f && c2 > c1 + 0.02f ? "  HANDCLEAN OK" : "  HANDCLEAN FAIL"));
            PlayerTools.I.EndInspect();
            yield return new WaitForSeconds(0.3f);
            Log("after F: inspecting " + PlayerTools.I.Inspecting + ", frozen " + PlayerController.Frozen);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>The client's decor / equipment must go back in before the van leaves (-tf_test putback).</summary>
        public static IEnumerator PutBack()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            // part 1: the tutorial job - a decoration taken out blocks the van
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            PropRt deco = null;
            foreach (var kv in w.jobDecorOrig) if (w.props.TryGetValue(kv.Key, out var p)) { deco = p; break; }
            Log("job loc " + w.locId + " client decor " + w.jobDecorOrig.Count + " slots " + w.jobSlotOrig.Count);
            if (jt == null || deco == null)
            {
                Log("PUTBACK FAIL: nothing to take out");
                Application.Quit();
                yield break;
            }
            int did = deco.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(did));
            yield return new WaitForSeconds(0.3f);
            var floorAt = jt.v.transform.TransformPoint(new Vector3(0.3f, 0, jt.v.spec.size.z * 0.5f + 0.6f));
            floorAt.y = w.root.position.y;
            Cmd(x => x.B(TF.Cmd.Place).I(did).V(floorAt).Q(Quaternion.identity).I(-1));
            yield return new WaitForSeconds(1.2f);
            Log("out list: '" + w.jobOut + "'");
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(1.0f);
            bool blocked = w.locId != 0;
            Log(blocked ? "BLOCKED OK (still at the job)" : "PUTBACK FAIL: left with the decor on the floor");
            yield return LookFrom(w.root.TransformPoint(w.info.spawns[0]), jt.v.transform.position + Vector3.up * 0.6f);
            yield return Boot.Shot("b01_put_back_toast");
            yield return new WaitForSeconds(4.5f); // let the warning toast fade: the hint under the job panel stays
            yield return Boot.Shot("b02_put_back_hint");
            // the van and the trash refuse the client's things
            Cmd(x => x.B(TF.Cmd.Hold).I(did));
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Trash).I(0));
            yield return new WaitForSeconds(0.3f);
            Log("after van stash + trash attempts the decor still exists: " + w.props.ContainsKey(did));
            // put it back into the tank and leave
            var inTank = jt.v.LocalToWorld(new Vector3(0.1f, jt.v.baseY, 0));
            int tid = jt.id;
            Cmd(x => x.B(TF.Cmd.Place).I(did).V(inTank).Q(Quaternion.identity).I(tid));
            yield return new WaitForSeconds(1.2f);
            Log("out list after putting it back: '" + w.jobOut + "'");
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            Log(blocked && w.locId == 0 ? "PUTBACK OK" : "PUTBACK FAIL (loc " + w.locId + ")");

            // part 2: a job with broken equipment - unmounting it means it must be replaced
            Meta.I.xp = Meta.LevelXp[4];
            JobOffer job = null;
            var rng = new System.Random(7);
            for (int i = 0; i < 400 && job == null; i++)
            {
                var o = Jobs.Make(3, rng, Meta.I.Level);
                if (o.broken > 0) job = o;
            }
            if (job == null)
            {
                Log("REPLACE SKIP: no broken job rolled");
                Application.Quit();
                yield break;
            }
            Meta.I.board.Insert(0, job);
            w.S_Meta();
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            PropRt broken = FindProp(p => p.broken && p.slot >= 0);
            if (broken == null)
            {
                Log("REPLACE FAIL: no broken equipment");
                Application.Quit();
                yield break;
            }
            int bid = broken.id, btank = broken.tank;
            var etype = broken.def.equip;
            Cmd(x => x.B(TF.Cmd.Unmount).I(bid));
            yield return new WaitForSeconds(0.3f);
            // broken: may go home in the van
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(0.3f);
            yield return new WaitForSeconds(1.0f);
            Log("broken " + etype + " stashed: " + !w.props.ContainsKey(bid) + ", out list: '" + w.jobOut + "'");
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(1.0f);
            bool blocked2 = w.locId != 0;
            // unbox the replacement and install it
            PropRt pkg = FindProp(p => p.def.model == PM.Package && ItemDB.Get(p.content) != null && ItemDB.Get(p.content).equip == etype);
            if (pkg != null)
            {
                int pid = pkg.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(pid));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Open).I(pid).F(0));
                yield return new WaitForSeconds(0.4f);
                var rep = FindProp(p => p.def.equip == etype && !p.broken && p.tank < 0 && p.holder == World.NoOne);
                if (rep != null)
                {
                    int rid = rep.id;
                    Cmd(x => x.B(TF.Cmd.Hold).I(rid));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.Install).I(rid).I(btank));
                    yield return new WaitForSeconds(1.2f);
                }
            }
            Log("out list after installing the replacement: '" + w.jobOut + "'");
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            Log(blocked2 && w.locId == 0 ? "REPLACE OK" : "REPLACE FAIL (blocked " + blocked2 + ", loc " + w.locId + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Sweeps a player-sized capsule from the shop floor through the back door into the back room.</summary>
        static string BackDoorCheck()
        {
            var root = World.I.root;
            var from = root.TransformPoint(new Vector3(4.5f, 0, -1.5f));
            var to = root.TransformPoint(new Vector3(4.5f, 0, -6.4f)); // through both walls, short of the delivery pad
            var dir = (to - from);
            float len = dir.magnitude;
            dir /= len;
            var p1 = from + Vector3.up * 0.35f;
            var p2 = from + Vector3.up * 1.45f;
            if (Physics.CapsuleCast(p1, p2, 0.3f, dir, out var hit, len, Layers.Solid, QueryTriggerInteraction.Ignore))
                return "BACKDOOR BLOCKED by " + hit.collider.name + " at " + root.InverseTransformPoint(hit.point).ToString("0.00");
            return "BACKDOOR OPEN";
        }

        public static IEnumerator Host()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("players " + NetPlayer.All.Count);
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            // look at the other player
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("h01_host_sees_client");
            // ---- the van with two players: the host drives, the client rides along
            if (World.I.info.town)
            {
                yield return BoardVan();
                ulong cid = World.NoOne;
                foreach (var p in NetPlayer.All) if (!p.IsOwner) cid = p.OwnerClientId;
                float tw = 0;
                while (World.I.VanSeatOf(cid) < 1 && tw < 15f) { tw += Time.deltaTime; yield return null; }
                Log("van: host seat " + World.I.VanSeatOf(NetBoot.LocalId) + " client seat " + World.I.VanSeatOf(cid));
                In.FakeMove = new Vector2(0, 1f);
                yield return new WaitForSeconds(0.9f);
                In.FakeMove = new Vector2(-0.8f, 1f);
                yield return new WaitForSeconds(1.4f);
                In.FakeMove = new Vector2(0, -0.6f);
                yield return new WaitForSeconds(0.8f);
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(2.0f);
                Log("VAN host pos " + V2(VanDrive.I.Pos) + " yaw " + VanDrive.I.Yaw.ToString("F0") + " server " + V2(World.I.vanPos));
                yield return Boot.Shot("h01b_host_drives");
                tw = 0;
                while (World.I.VanSeatOf(cid) >= 0 && tw < 10f) { tw += Time.deltaTime; yield return null; }
                VanDrive.I.TestHopOut();
                yield return new WaitForSeconds(0.8f);
                Log("van: host out " + !VanDrive.Seated + ", seats free " + (World.I.vanSeat[0] == World.NoOne));
            }
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, -0.3f);
            PlayerTools.I.SetTool(ToolId.Brush);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 2.5f) * 0.4f - 0.2f,
                    jt.v.glassBottom + jt.v.spec.size.y * 0.45f, jt.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(6f);
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("h02_host_job");
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(8f);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        public static IEnumerator Join()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(float.Parse(Boot.Arg("joindelay", "6"), System.Globalization.CultureInfo.InvariantCulture));
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log("client joined, loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count);
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("j01_client_sees_host");
            // ---- ride along in the van while the host drives
            if (World.I.info.town)
            {
                float tw = 0;
                while (World.I.vanSeat[0] == World.NoOne && tw < 15f) { tw += Time.deltaTime; yield return null; }
                yield return BoardVan();
                int seat = World.I.VanSeatOf(NetBoot.LocalId);
                Log("van: client seat " + seat + " (driver " + World.I.vanSeat[0] + ")");
                yield return new WaitForSeconds(4.6f);
                var vis = VanDrive.I.Pos;
                var srv = World.I.vanPos;
                float d = Vector3.Distance(vis, srv), dme = Vector3.Distance(PlayerController.I.transform.position, VanDrive.I.Pos);
                Log("VAN client sees " + V2(vis) + " yaw " + VanDrive.I.Yaw.ToString("F0") + " server " + V2(srv) + " | gap "
                    + d.ToString("F2") + " m, me to van " + dme.ToString("F2") + " m");
                Log(seat >= 1 && d < 0.6f && dme < 2.5f ? "VAN SYNC OK" : "VAN SYNC FAIL");
                yield return Boot.Shot("j01b_client_rides");
                VanDrive.I.TestHopOut();
                yield return new WaitForSeconds(1.0f);
                Log("van: client out " + !VanDrive.Seated);
            }
            // wait for the host to drive to the job
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 30) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            Log("client at job loc " + (World.I != null ? World.I.locId : -1) + " tanks " + (World.I != null ? World.I.tanks.Count : 0));
            var jt = World.I != null ? FirstTank() : null;
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, 0.35f);
            PlayerTools.I.SetTool(ToolId.Sponge);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 4) * 0.3f + 0.3f,
                    jt.v.glassBottom + jt.v.spec.size.y * 0.55f, jt.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(6f);
            yield return Boot.Shot("j02_client_job");
            Log("client sums " + DirtSums());
            yield return new WaitForSeconds(10f);
            Application.Quit();
        }

        static string V2(Vector3 v) => "(" + v.x.ToString("F2") + ", " + v.z.ToString("F2") + ")";

        static PropRt FindProp(System.Func<PropRt, bool> f)
        {
            foreach (var p in World.I.props.Values) if (f(p)) return p;
            return null;
        }

        /// <summary>Shop systems: unbox, repair, install, decorate, buy, sell, release bagged fish, steal at a job.</summary>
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

        /// <summary>Visit every job location: screenshot the arrival view and the first tank, log contents.</summary>
        public static IEnumerator Tour()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            var rng = new System.Random(5);
            Meta.I.xp = 30000; // the venues need level 11
            int from = int.Parse(Boot.Arg("from", "1")), to = int.Parse(Boot.Arg("to", "18"));
            for (int loc = from; loc <= to; loc++)
            {
                if (!Locations.IsDayJob(loc)) continue; // 14, 15: the night worlds have their own test
                var j = Jobs.Make(loc, rng, Meta.I.Level);
                Meta.I.board.Insert(0, j);
                Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
                int npc = World.I.npcs.Count;
                Log("loc " + loc + " " + Locations.Def(loc).name + ": tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count
                    + " props " + World.I.props.Count + " npcs " + npc + " tasks 0x" + j.tasks.ToString("X"));
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot("t" + loc.ToString("00") + "a_arrive");
                if (Boot.HasArg("clean")) yield return CleanTanks(loc);
                else if (Boot.Arg("ext", "0") == "1")
                {
                    // the outside: from the street, from a corner of the lawn, and looking back across the road
                    var rt = World.I.root;
                    var sp = World.I.info.spawns[0];
                    Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
                    yield return LookFrom(W(sp.x + 4f, 0, sp.z + 10f), W(0, 2.4f, 0));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("t" + loc.ToString("00") + "c_street");
                    yield return LookFrom(W(-11f, 0, sp.z + 4.5f), W(1f, 2.2f, -1f));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("t" + loc.ToString("00") + "d_corner");
                    yield return LookFrom(W(sp.x, 0, sp.z + 1f), W(sp.x - 4f, 1.6f, sp.z + 22f));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("t" + loc.ToString("00") + "e_across");
                    // the van close up, from the front corner
                    var vq = Quaternion.Euler(0, World.I.info.vanYaw, 0);
                    var vp = World.I.info.van;
                    yield return LookFrom(rt.TransformPoint(vp + vq * new Vector3(3.2f, 0, 5.2f)),
                        rt.TransformPoint(vp + vq * new Vector3(0, 1.1f, 0.6f)));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("t" + loc.ToString("00") + "f_van");
                }
                else
                {
                    var t = FirstTank();
                    if (t != null)
                    {
                        yield return FaceTank(t, 1.6f + t.v.spec.size.x * 0.4f, 0.1f);
                        yield return Boot.Shot("t" + loc.ToString("00") + "b_tank");
                    }
                }
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
            }
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Houses with back wings (Edna 1, Dorm 2, Pemberton 4, Villa 6): a shot into every wing room through its door,
        /// one of the back of the house, and the resident must not stand inside furniture and must walk to her spots round
        /// the house (hs01..). Prints HOUSES OK / FAIL.</summary>
        public static IEnumerator Houses()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            var rng = new System.Random(7);
            bool ok = true;
            int shot = 1;
            foreach (int loc in new[] { 1, 2, 4, 6 })
            {
                var j = Jobs.Make(loc, rng, Meta.I.Level);
                Meta.I.board.Insert(0, j);
                Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(2.8f);
                HUD.CloseAllPopups();
                var rt = World.I.root;
                var info = World.I.info;
                Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
                // every wing room: one shot from its doorway into the room, one from the far corner back at the door
                int rooms = info.wing.Count;
                foreach (var ws in info.wing)
                {
                    string nm = ws.kind.ToString().ToLower();
                    var inDoor = ws.door + new Vector3(0, 0, -0.45f);
                    yield return LookFrom(W(inDoor.x, 0, inDoor.z), W(ws.Center.x, 0.9f, ws.min.z));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l" + loc + "_" + nm);
                    float cx = ws.door.x < ws.Center.x ? ws.max.x - 0.45f : ws.min.x + 0.45f;
                    yield return LookFrom(W(cx, 0, ws.min.z + 0.45f), W(ws.door.x, 1.2f, ws.door.z));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l" + loc + "_" + nm + "_back");
                }
                // the back of the house from the garden
                float backZ = info.wing.Count > 0 ? info.wing[0].min.z : -6f;
                yield return LookFrom(W(-6f, 0, backZ - 5f), W(0, 1.4f, backZ + 1.5f));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l" + loc + "_back");
                // the resident: never inside the furniture, and off round the house now and then
                var cust = World.I.CustomerNpc;
                bool stuck = cust == null || NavGrid.Stuck(cust.transform.position);
                if (stuck && cust != null)
                    Log("  stuck at the start: " + rt.InverseTransformPoint(cust.transform.position).ToString("0.00"));
                var p0 = cust != null ? cust.transform.position : Vector3.zero;
                float moved = 0;
                var last = p0;
                // (they may stop and watch for a while before they set off)
                for (int k = 0; k < (moved < 1f ? 110 : 40) && cust != null; k++)
                {
                    yield return new WaitForSeconds(0.5f);
                    moved = Mathf.Max(moved, Vector3.Distance(cust.transform.position, p0));
                    // (brushing a door frame on the way through is fine)
                    bool standing = Vector3.Distance(cust.transform.position, last) < 0.05f;
                    last = cust.transform.position;
                    if (standing && NavGrid.Stuck(cust.transform.position) && k > 6)
                    {
                        if (!stuck) Log("  stuck at " + rt.InverseTransformPoint(cust.transform.position).ToString("0.00"));
                        stuck = true;
                    }
                }
                bool roomsOk = rooms >= (loc == 2 ? 2 : 3);
                Log("loc " + loc + ": wing rooms " + rooms + ", roam spots " + info.roam.Count + ", customer stuck " + stuck + ", moved "
                    + moved.ToString("0.0") + " m");
                if (!roomsOk || stuck || moved < 1.0f) ok = false;
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
            }
            yield return Finish(ok ? "HOUSES OK" : "HOUSES FAIL");
        }

        /// <summary>The big venues (16 Castellane Manor, 17 Wildwood Zoo; the ocean park has its own test, Park): tank counts and
        /// sizes, the manor's gallery holds a player, the visitors wander and never stand in anything; shots from the door, at the
        /// big tank, from the gallery and from outside (ve01..). Prints VENUES OK / FAIL.</summary>
        public static IEnumerator Venues()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            var rng = new System.Random(16);
            bool ok = true;
            int shot = 1;
            int standMask = Layers.Solid | (1 << Layers.PlayerBlock);
            foreach (int loc in new[] { 16, 17 })
            {
                var j = Jobs.Make(loc, rng, Meta.I.Level);
                Meta.I.board.Insert(0, j);
                Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(3.0f);
                HUD.CloseAllPopups();
                var rt = World.I.root;
                var info = World.I.info;
                Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
                string S() => "ve" + (shot++).ToString("00") + "_l" + loc;
                float D = loc == 16 ? 16f : 20f;
                float maxH = 0, maxW = 0;
                foreach (var t in World.I.tanks.Values)
                {
                    maxH = Mathf.Max(maxH, t.v.spec.size.y);
                    maxW = Mathf.Max(maxW, t.v.spec.size.x);
                }
                int want = loc == 17 ? 4 : 3;
                bool sizeOk = maxW >= 5.9f;
                Log("loc " + loc + " " + Locations.Def(loc).name + ": tanks " + World.I.tanks.Count + " (biggest " + maxW.ToString("0.0")
                    + " x " + maxH.ToString("0.0") + " m), fish " + World.I.fish.Count + ", props " + World.I.props.Count + ", npcs "
                    + World.I.npcs.Count + ", tasks 0x" + j.tasks.ToString("X") + ", pay $" + j.pay);
                if (World.I.tanks.Count != want || !sizeOk) { ok = false; Log("  FAIL: tank count / size"); }
                // from outside, from inside the door, and at the big tank
                yield return Aerial(W(14f, 9f, D / 2 + 22f), W(0, 3f, 0), S() + "_outside");
                yield return LookFrom(W(0.6f, 0, D / 2 - 1.2f), W(0, 1.8f, -D / 2 + 1f));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot(S() + "_door");
                var big = FirstTank();
                if (big != null)
                {
                    yield return FaceTank(big, 1.4f + big.v.spec.size.x * 0.25f, 0.2f);
                    yield return Boot.Shot(S() + "_bigtank");
                }
                if (loc == 16)
                {
                    // the library gallery: stands at 2.6 m, and the view down into the hall
                    bool gal =
                        Physics.Raycast(W(-9.8f, 4.5f, 1.5f), Vector3.down, out var gh, 4f, standMask, QueryTriggerInteraction.Ignore)
                            && Mathf.Abs(gh.point.y - rt.position.y - 2.6f) < 0.08f;
                    bool stairs =
                        Physics.Raycast(W(-5.1f, 3.5f, 7.2f), Vector3.down, out var sh, 4f, standMask, QueryTriggerInteraction.Ignore)
                            && sh.point.y - rt.position.y > 0.8f && sh.point.y - rt.position.y < 1.9f;
                    Log("  gallery floor " + gal + ", stairs half way up " + stairs
                        + (stairs ? " (" + (sh.point.y - rt.position.y).ToString("0.00") + " m)" : ""));
                    if (!gal || !stairs) ok = false;
                    yield return LookFrom(W(-9.4f, 2.65f, 6.6f), W(0, 1.0f, -3f));
                    yield return new WaitForSeconds(0.6f);
                    yield return Boot.Shot(S() + "_gallery");
                    yield return LookFrom(W(-1.6f, 0, 5.4f), W(-6f, 1.6f, 7.2f));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot(S() + "_stairs");
                }
                // visitors (zoo, Sea Life): they wander and never stand in anything
                if (info.visitors > 0)
                {
                    var pos0 = new Dictionary<int, Vector3>();
                    foreach (var n in World.I.npcs.Values) if (n.id != (World.I.CustomerNpc != null ? World.I.CustomerNpc.id : -1))
                        pos0[n.id] = n.transform.position;
                    int stuck = 0;
                    for (int k = 0; k < 30; k++)
                    {
                        yield return new WaitForSeconds(0.5f);
                        if (k > 8) foreach (var n in World.I.npcs.Values)
                            if (pos0.ContainsKey(n.id) && NavGrid.Stuck(n.transform.position)) stuck++;
                    }
                    int moved = 0;
                    foreach (var kv in pos0)
                        if (World.I.npcs.TryGetValue(kv.Key, out var n) && Vector3.Distance(n.transform.position, kv.Value) > 1f)
                            moved++;
                    Log("  visitors " + pos0.Count + " (want " + info.visitors + "), moved " + moved + ", stuck samples " + stuck);
                    if (pos0.Count < info.visitors || moved < 2 || stuck > 6) ok = false;
                    yield return LookFrom(W(0, 0, D / 2 - 2f), W(0, 1.2f, 0));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot(S() + "_visitors");
                }
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
            }
            yield return Finish(ok ? "VENUES OK" : "VENUES FAIL");
        }

        /// <summary>Wildwood Zoo (17): a portrait of every animal and a look into every pen (sheets animals_N, pens_N, and zo.. shots),
        /// animals stay in their pens and off the rocks, no way in for players, the paths lead everywhere. ZOO OK / FAIL.</summary>
        public static IEnumerator Zoo()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            bool ok = true;
            void Check(string what, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + what);
                if (!good) ok = false;
            }
            Meta.I.board.Insert(0, Jobs.Make(17, new System.Random(5), Meta.I.Level));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3.0f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var info = World.I.info;
            var zv = ZooView.I;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Check("zoo is alive: " + (zv != null ? zv.beasts.Count : 0) + " animals", zv != null && zv.beasts.Count > 50);
            if (zv == null) { yield return Finish("ZOO FAIL"); yield break; }
            yield return Boot.Shot("zo01_arrival");
            PlayerController.ViewOn = true;
            // ---- portraits: each kind from the front quarter and from the side
            var an = new Sheet("animals", 4, 4, 640, 480);
            var seen = new HashSet<ZooArt.Kind>();
            foreach (var b in zv.beasts)
            {
                if (b.mode == ZooView.Mode.Swim || !seen.Add(b.g.kind)) continue;
                float h = b.g.height * b.g.tf.localScale.y, d = Mathf.Max(h, b.g.length * b.g.tf.localScale.y) * 1.5f + 0.3f;
                var c = b.g.tf.position + Vector3.up * h * 0.5f;
                an.Add(c + b.g.tf.rotation * new Vector3(0.7f, 0.25f, 1f).normalized * d, c, 48f);
                an.Add(c + b.g.tf.rotation * new Vector3(1f, 0.12f, 0.05f).normalized * d, c, 48f);
            }
            an.Flush();
            // ---- pens from where the visitors stand
            var pens = new Sheet("pens", 4, 5, 720, 450);
            foreach (var (px, pz, tx, ty,
                tz) in new[] { (0f, 48f, 0f, 3.2f, 30f), (0f, 34.6f, 0f, 1.8f, 12f), (-6.3f, 24f, -18f, 1.4f, 25f),
                    (-18f, 15f, -18f, 1.4f, 26f), (6.3f, 27f, 18f, 2f, 25f), (18f, 14f, 18f, 2.2f, 26f), (-18.6f, 5f, -25f, 0.8f, 5f),
                    (-18.4f, -5.5f, -26f, 0.9f, -6f), (-19.2f, -12.4f, -25f, 0.9f, -6f), (18.4f, 5f, 25f, 2.0f, 5f),
                (18.6f, -5f, 25f, 0.4f, -6f), (24f, -12.4f, 24.4f, 0.4f, -7f), (-20f, -15.6f, -20f, 1.3f, -27f),
                (-14f, -15.8f, -22f, 1.2f, -26f), (0f, -15.6f, 0f, 1.2f, -26f), (4f, -15.8f, -2f, 0.8f, -21f),
                    (20f, -15.4f, 20f, 1.0f, -24f), (14f, -15.6f, 22f, 1.1f, -21f), (-24f, 14f, 10f, 1.4f, 12f), (0f, 22f, 0f, 2.6f, 8f) })
                pens.Add(W(px, 1.65f, pz), W(tx, ty, tz), 68f);
            pens.Flush();
            PlayerController.ViewOn = false;
            yield return Aerial(W(0f, 34f, 66f), W(0f, 0f, 6f), "zo02_from_street");
            yield return Aerial(W(34f, 30f, -44f), W(0f, 0f, -4f), "zo03_from_back");
            yield return Aerial(W(-1f, 7f, 47f), W(0f, 2.4f, 20f), "zo04_gate");
            // ---- 20 seconds of zoo life: everybody stays in, nobody walks through rocks, and they do move
            var from = new List<Vector3>();
            foreach (var b in zv.beasts) from.Add(b.pos);
            int outs = 0, inRock = 0;
            string who = "";
            for (int k = 0; k < 40; k++)
            {
                yield return new WaitForSeconds(0.5f);
                foreach (var b in zv.beasts)
                {
                    if (b.mode == ZooView.Mode.Climb || b.mode == ZooView.Mode.Perch || b.mode == ZooView.Mode.Sit) continue;
                    if (b.pos.x < b.area.xMin - 0.1f || b.pos.x > b.area.xMax + 0.1f || b.pos.z < b.area.yMin - 0.1f
                        || b.pos.z > b.area.yMax + 0.1f)
                    {
                        outs++;
                        who += " " + b.g.kind + "(out)";
                    }
                    if (b.mode != ZooView.Mode.Peek) foreach (var n in b.no)
                        if (new Vector2(b.pos.x - n.x, b.pos.z - n.y).magnitude < n.z * 0.8f)
                        {
                            inRock++;
                            if (who.Length < 200) who += " " + b.g.kind + "(in " + n + ")";
                        }
                }
            }
            int moved = 0, walkers = 0;
            for (int i = 0; i < from.Count; i++)
                if (zv.beasts[i].speed > 0.2f && zv.beasts[i].mode != ZooView.Mode.Peek && zv.beasts[i].mode != ZooView.Mode.Sit
                    && zv.beasts[i].mode != ZooView.Mode.Perch)
                {
                    walkers++;
                    if ((zv.beasts[i].pos - from[i]).magnitude > 0.5f) moved++;
                }
            Check("animals out of their pens " + outs + ", inside rocks " + inRock + who, outs == 0 && inRock == 0);
            Check("moved about: " + moved + " of " + walkers, moved > walkers * 0.6f);
            // ---- no way in for a player, at walking and at jumping height
            int leaks = 0;
            foreach (var p in info.visitSpots)
            {
                if (Mathf.Abs(p.x) < 14.5f && Mathf.Abs(p.z) < 10.2f) continue;
                foreach (var b in zv.beasts)
                {
                    if (b.mode == ZooView.Mode.Perch) continue;
                    var c = new Vector3(b.area.center.x, 0, b.area.center.y);
                    if ((c - p).magnitude > 26f) continue;
                    foreach (var y in new[] { 0.9f, 2.6f })
                        if (!Physics.Linecast(rt.TransformPoint(p + Vector3.up * y), rt.TransformPoint(c + Vector3.up * y),
                            Layers.Solid | (1 << Layers.PlayerBlock), QueryTriggerInteraction.Ignore))
                        {
                            leaks++;
                            if (leaks < 5) Log("  open: " + p + " to " + b.g.kind);
                        }
                }
            }
            Check("ways into a pen: " + leaks, leaks == 0);
            // ---- the paths lead from the gate to every spot
            int lost = 0;
            foreach (var p in info.visitSpots)
            {
                var q = NavGrid.FreeSpot(rt.TransformPoint(p));
                if (NavGrid.Stuck(q))
                {
                    lost++;
                    Log("  no room at " + p);
                    continue;
                }
                yield return null;
            }
            Check("visit spots without room: " + lost, lost == 0);
            yield return LookFrom(W(-19.2f, 0, -4f), W(-24f, 0.8f, -6f));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("zo05_penguins");
            yield return LookFrom(W(-14f, 0, 15.6f), W(-17f, 1.6f, 24f));
            yield return new WaitForSeconds(14f);
            yield return Boot.Shot("zo06_elephants_come");
            yield return LookFrom(W(20f, 0, -16.1f), W(20f, 1f, -22f));
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("zo07_hippos");
            Log("fps " + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0"));
            yield return Finish(ok ? "ZOO OK" : "ZOO FAIL");
        }

        /// <summary>Sea Life Bay Ocean Park (18): nine tanks, five of them giants, only today's dirty; every gallery holds a player
        /// and is walkable up its stairs / spiral ramp; the lift carries you; diving in from a gallery at full size, scrubbing
        /// inside, climbing out onto the gallery again; the Magnet Sponge on its pole on a pane from the floor; visitors wander. Shots
        /// pk01... -tf_shots 1 = pictures only. Prints PARK OK / FAIL.</summary>
        /// <summary>-tf_visit N (not a test: nothing drives the player and the game stays open): straight to a job location with a
        /// fresh level 13 game in hidden slot 7, to look at a place without playing up to its level first.</summary>
        public static IEnumerator Visit(int loc)
        {
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            JobOffer j = null;
            for (int s = 1; s < 60; s++)
            {
                j = Jobs.Make(loc, new System.Random(s), Meta.I.Level);
                if (loc != 18) break;
                Jobs.ParkToday(j.seed, out int today, out _);
                if (today == 0) break; // (the Big Blue)
            }
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            Log("visit: loc " + World.I.locId + " (" + j.title + ")  VISIT " + (World.I.locId == loc ? "OK" : "FAIL"));
            if (Boot.HasArg("shotdir")) yield return Boot.Shot("visit" + loc);
        }

        public static IEnumerator Park()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            bool ok = true, picsOnly = Boot.Arg("shots") == "1";
            int shot = 1;
            void Check(string what, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + what);
                if (!good) ok = false;
            }
            JobOffer j = null;
            int today = -1, small = -1;
            // (pictures: the Big Blue is a clean show tank)
            for (int s = 1; s < 60; s++)
            {
                j = Jobs.Make(18, new System.Random(s), Meta.I.Level);
                Jobs.ParkToday(j.seed, out today, out small);
                if (today == (picsOnly ? 3 : 0) && small > 0) break;
            }
            Log("job: " + j.title + " | " + j.blurb);
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4.0f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var info = World.I.info;
            var pc = PlayerController.I;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Vector3 L() => rt.InverseTransformPoint(pc.transform.position);
            string S(string n) => "pk" + (shot++).ToString("00") + "_" + n;
            // ---- the tanks
            int giants = 0;
            float litres = 0;
            TankRt blue = null;
            foreach (var t in World.I.tanks.Values)
            {
                var ws = t.v.spec.WorldSize;
                if (t.v.Giant) giants++;
                if (t.v.title == "The Big Blue") blue = t;
                int n = World.I.CountFish(FC.Tank, t.id);
                litres += World.TankLitres(t);
                Log("  " + t.v.title + ": " + ws.x.ToString("0.0") + " x " + ws.y.ToString("0.0") + " x " + ws.z.ToString("0.0") + " m, "
                    + (World.TankLitres(t) / 1000f).ToString("N0") + " m3, fish " + n + (t.show ? ", show" : ", TODAY") + ", glass "
                    + t.v.AvgGlassAbsClean(0).ToString("0.00"));
            }
            int dirty = 0;
            foreach (var t in World.I.tanks.Values) if (!t.show) dirty++;
            Check("9 tanks, 5 giants (" + World.I.tanks.Count + ", " + giants + "), " + dirty + " dirty today, "
                + (litres / 1000f).ToString("N0") + " m3 in all", World.I.tanks.Count == 9 && giants == 5 && dirty == 2 && blue != null
                    && blue.show == picsOnly);
            Check("fps after loading: " + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("0"), true);
            // ---- pictures
            var views = new List<(string n, Vector3 from, Vector3 to)>
            {
                ("air_front", W(26f, 40f, 84f), W(0, 2f, -4f)), ("air_side", W(-88f, 34f, 34f), W(-8f, 4f, -10f)),
                ("air_arena", W(88f, 30f, 2f), W(40f, 3f, -20f)),
                ("arrive", W(0, 1.8f, 36f), W(0, 5f, 0)), ("plaza", W(-2f, 1.8f, 24f), W(6f, 6f, -4f)),
                ("rides", W(-30f, 2.0f, 21.5f), W(-44f, 3.4f, 17f)), ("wheel", W(22f, 2f, 24f), W(42f, 9f, 16f)),
                ("hall_front", W(-7f, 1.7f, 10f), W(2f, 6.5f, -20f)), ("lobby", W(9f, 1.7f, 0f), W(-14f, 4.5f, -16f)),
                ("bigblue", W(0, 1.7f, -9f), W(0, 5f, -24f)), ("bigblue_near", W(-9f, 1.7f, -17f), W(2f, 4.5f, -27f)),
                ("bigblue_top", W(-17.5f, 13.4f, -16.9f), W(6f, 9f, -30f)), ("gallery", W(19.8f, 12.8f, -18f), W(-20f, 10f, -19f)),
                ("stairs", W(13f, 1.7f, -13f), W(24f, 5f, -15f)), ("lift", W(-16f, 1.7f, -10f), W(-23.5f, 4f, -18f)),
                ("tunnel_mouth", W(-42f, 1.7f, 12f), W(-42f, 4f, -10f)), ("tunnel_lobby", W(-44f, 1.7f, -1f), W(-40f, 3.4f, -20f)),
                ("tunnel_in", W(-42f, 1.65f, -12f), W(-42.4f, 3f, -30f)), ("tunnel_side", W(-42.8f, 1.65f, -20f), W(-49f, 3f, -24f)),
                ("tunnel_top", W(-42f, 8.6f, -7f), W(-44f, 5f, -26f)),
                ("kelp_out", W(27f, 1.8f, 15f), W(43f, 7f, -2f)), ("kelp_near", W(43f, 1.7f, 9.5f), W(43f, 6f, -2f)),
                ("kelp_top", W(37.6f, 13.6f, 2.6f), W(45f, 9f, -5f)),
                ("arena_seats", W(38f, 6.2f, -14.5f), W(45f, 5f, -34f)), ("arena_low", W(43f, 1.7f, -21.8f), W(41f, 4f, -34f)),
                ("arena_back", W(30.5f, 7.5f, -38.5f), W(46f, 5f, -20f)),
                ("bigblue_wide", W(0, 1.7f, -5f), W(0, 5.6f, -27f)), ("bigblue_corner", W(-15f, 1.7f, -12f), W(0f, 5f, -26f)),
                ("bigblue_in", W(-13f, 5.5f, -24f), W(4f, 4f, -28f)), ("bigblue_in2", W(12f, 3f, -31f), W(-6f, 5f, -24f)),
            };
            if (!picsOnly) views.RemoveRange(1, views.Count - 1);
            foreach (var v in views)
            {
                // (so the mood lighting, which follows the camera, and sounds fit)
                pc.Teleport(v.from + Vector3.down * NetPlayer.EyeH, 0, 0);
                PlayerController.ViewPos = v.from;
                PlayerController.ViewRot = Quaternion.LookRotation(v.to - v.from);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot(S(v.n));
            }
            PlayerController.ViewOn = false;
            if (picsOnly) { yield return Finish("PARK PICTURES DONE"); yield break; }
            // ---- decks and ways up
            int mask = Layers.Solid | (1 << Layers.PlayerBlock);
            float Top(float x, float y, float z) =>
                Physics.Raycast(W(x, y, z), Vector3.down, out var h, 30f, mask, QueryTriggerInteraction.Ignore) ? h.point.y - rt.position.y
                    : -99f;
            foreach (var (n, x, z, y) in new[] { ("gallery front", 0f, -18f, 10.94f), ("gallery left", -20f, -30f, 10.94f),
                ("gallery back", 3f, -36.8f, 10.94f), ("lift bridge", -21.9f, -18.2f, 10.94f), ("tunnel deck", -42f, -20f, 6.85f),
                ("tunnel front", -40f, -7f, 6.85f), ("kelp ring", 43f, 5.4f, 11.88f), ("arena stage", 43f, -38.5f, 5.88f),
                ("arena bridge", 30f, -25f, 5.88f), ("top row", 43f, -13f, 5.88f) })
            {
                float g = Top(x, y + 2.2f, z);
                Check(n + " at " + g.ToString("0.00") + " m (want " + y.ToString("0.00") + ")", Mathf.Abs(g - y) < 0.12f);
            }
            // walk up: the stair tower's first flight, the kelp ramp, an arena aisle (the player's own legs)
            IEnumerator Climb(string what, List<Vector3> way, float wantY, float limit)
            {
                pc.Teleport(way[0] + Vector3.up * 0.05f, 0, 0);
                yield return new WaitForSeconds(0.3f);
                float t0 = 0;
                int i = 1;
                while (i < way.Count && t0 < limit)
                {
                    var d = way[i] - pc.transform.position;
                    d.y = 0;
                    if (d.magnitude < 0.45f) { i++; continue; }
                    pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 5f);
                    In.FakeMove = new Vector2(0, 1);
                    t0 += Time.deltaTime;
                    yield return null;
                }
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(0.2f);
                float y = L().y;
                Check(what + ": climbed to " + y.ToString("0.00") + " m in " + t0.ToString("0.0") + " s (want " + wantY.ToString("0.00")
                    + "), waypoints " + i + "/" + way.Count, i >= way.Count && Mathf.Abs(y - wantY) < 0.25f);
            }
            {
                var way = new List<Vector3> { W(22.7f, 0, -18.4f), W(22.7f, 2.7f, -11.5f), W(24.7f, 2.7f, -11.5f), W(24.7f, 5.4f, -18.3f),
                    W(22.7f, 5.4f, -18.3f), W(22.7f, 8.2f, -11.5f), W(24.7f, 8.2f, -11.5f), W(24.7f, 10.9f, -18.3f),
                    W(20f, 10.9f, -18.3f) };
                yield return Climb("stair tower", way, 10.94f, 30f);
                way = new List<Vector3>();
                for (int a = 101; a <= 442; a += 8)
                {
                    float r = a * Mathf.Deg2Rad;
                    way.Add(W(43f + Mathf.Cos(r) * 6.9f, 0, -1.6f + Mathf.Sin(r) * 6.9f));
                }
                way.Insert(0, W(43f + Mathf.Cos(92f * Mathf.Deg2Rad) * 7f, 0, -1.6f + Mathf.Sin(92f * Mathf.Deg2Rad) * 7f));
                yield return Climb("kelp spiral ramp", way, 11.88f, 40f);
                yield return Climb("arena aisle", new List<Vector3> { W(35.2f, 0, -23.4f), W(35.2f, 5.9f, -13.2f) }, 5.88f, 14f);
                yield return Climb("tunnel stairs", new List<Vector3> { W(-29f, 0, -5.4f), W(-29f, 0, -13.4f), W(-30.9f, 0, -13.4f),
                    W(-30.9f, 0, -5.6f), W(-36f, 0, -5.6f) }, 6.85f, 20f);
            }
            // ---- the lift
            {
                var lf = info.lifts[0];
                pc.Teleport(rt.TransformPoint(lf.pos) + Vector3.up * 0.1f, 0, 0);
                yield return new WaitForSeconds(0.4f);
                float y0 = L().y;
                Cmd(w => w.B(TF.Cmd.Lift).B(0).B(1));
                yield return new WaitForSeconds(2.5f);
                float ym = L().y;
                yield return Boot.Shot(S("lift_ride"));
                yield return new WaitForSeconds(4.5f);
                float y1 = L().y;
                Check("lift: " + y0.ToString("0.00") + " m -> " + ym.ToString("0.00") + " -> " + y1.ToString("0.00") + " m, gate up open "
                    + !lf.gateUp.enabled + ", down shut " + lf.gateDown.enabled,
                    y1 > lf.rise - 0.15f && ym > 2f && ym < lf.rise && !lf.gateUp.enabled && lf.gateDown.enabled);
                yield return Climb("out of the lift onto the gallery",
                    new List<Vector3> { W(-23.5f, lf.rise + 0.06f, -18.2f), W(-20f, 0, -18.2f) }, 10.94f, 6f);
            }
            // ---- dive into the Big Blue from the gallery, scrub inside, climb out
            {
                yield return LookFrom(W(4f, 10.95f, -19.6f), W(4f, 9f, -26f));
                ulong me = NetBoot.LocalId;
                Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(blue.id).F(0));
                yield return new WaitForSeconds(1.2f);
                var lp = L();
                Check("dived in at full size: state " + World.I.BigDiver(me) + ", scale " + World.I.ScaleOf(me).ToString("0.00") + ", at "
                    + lp.ToString("0.0"), World.I.BigDiver(me) && World.I.ScaleOf(me) > 0.99f && lp.z < -20.7f && lp.y < 11f);
                yield return Boot.Shot(S("dive_look"));
                pc.SetLook(rt.eulerAngles.y + 180f, 28f);
                In.FakeMove = new Vector2(0, 1);
                float zs = L().z, ys = L().y;
                yield return new WaitForSeconds(2.2f);
                In.FakeMove = Vector2.zero;
                Check("swam " + (zs - L().z).ToString("0.0") + " m on, " + (ys - L().y).ToString("0.0") + " m down in 2.2 s",
                    zs - L().z > 2f);
                yield return Boot.Shot(S("dive_deep"));
                pc.SetLook(rt.eulerAngles.y + 60f, 0f);
                yield return new WaitForSeconds(0.6f);
                yield return Boot.Shot(S("dive_side"));
                // scrub the inside of the front glass
                PlayerTools.I.SetTool(ToolId.Sponge);
                var pane = blue.v.panes[0];
                float c0 = pane.LayerClean01(0);
                pc.SetLook(rt.eulerAngles.y, 0f);
                In.FakeMove = new Vector2(0, 1);
                yield return new WaitForSeconds(3.4f);
                In.FakeMove = Vector2.zero;
                var stand = L();
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount;
                for (float k = 0; k < 3f; k += Time.deltaTime)
                {
                    In.FakeLook = new Vector2(Mathf.Cos(k * 7f) * 26f, Mathf.Sin(k * 3f) * 9f);
                    yield return null;
                }
                In.FakeLook = Vector2.zero;
                yield return Boot.Shot(S("dive_scrub"));
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.3f);
                // (in square metres: the pane is 400 of them)
                float c1 = pane.LayerClean01(0), m2 = (c1 - c0) * blue.v.spec.WorldSize.x * blue.v.spec.WorldSize.y;
                Check("scrubbed the inside from " + stand.ToString("0.0") + ": " + m2.ToString("0.0") + " m2 in 3 s ("
                    + (c0 * 100f).ToString("0.00") + " % -> " + (c1 * 100f).ToString("0.00") + " %)", m2 > 0.4f);
                // up and out
                In.FakeHold = UnityEngine.InputSystem.Key.Space;
                for (float k = 0; k < 6f && L().y < 9.4f; k += Time.deltaTime) yield return null;
                In.FakeHold = UnityEngine.InputSystem.Key.None;
                yield return Boot.Shot(S("dive_surface"));
                Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
                yield return new WaitForSeconds(1.0f);
                lp = L();
                Check("climbed out onto the gallery: " + lp.ToString("0.0") + ", diver " + World.I.BigDiver(me),
                    !World.I.BigDiver(me) && Mathf.Abs(lp.y - 10.94f) < 0.3f && lp.z > -20.6f);
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot(S("climbed_out"));
                // jump in the ordinary way: falling into the water makes you a diver too
                pc.Teleport(W(-6f, 11.8f, -25f), 180, 20);
                yield return new WaitForSeconds(1.6f);
                Check("fell in: diver " + World.I.BigDiver(me), World.I.BigDiver(me));
                Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
                yield return new WaitForSeconds(0.8f);
            }
            // ---- the pole from the floor
            {
                var magnet = ItemDB.All.Find(d => d.cat == ItemCat.Tool && d.tool == ToolId.Sponge && d.tier == 3);
                if (!Meta.I.upgrades.Contains(magnet.id)) Meta.I.upgrades.Add(magnet.id);
                PlayerTools.SpongeGrime = 0;
                PlayerTools.I.SetTool(ToolId.Hands);
                yield return null;
                PlayerTools.I.SetTool(ToolId.Sponge);
                var pane = blue.v.panes[0];
                float c0 = pane.LayerClean01(0), o0 = pane.LayerClean01(1);
                yield return LookFrom(W(-7f, 0, -15.6f), W(-7f, 5.5f, -20.7f));
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount;
                for (float k = 0; k < 4f; k += Time.deltaTime)
                {
                    In.FakeLook = new Vector2(Mathf.Cos(k * 6f) * 22f, Mathf.Sin(k * 2f) * 9f);
                    yield return null;
                }
                In.FakeLook = Vector2.zero;
                yield return Boot.Shot(S("pole_magnet"));
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.3f);
                float c1 = pane.LayerClean01(0), o1 = pane.LayerClean01(1);
                Check("Magnet Sponge on the pole, 4 s: inside " + (c0 * 100f).ToString("0.0") + " % -> " + (c1 * 100f).ToString("0.0")
                    + " %, outside " + (o0 * 100f).ToString("0.0") + " % -> " + (o1 * 100f).ToString("0.0") + " %",
                    c1 > c0 + 0.002f && o1 > o0 + 0.002f);
                PlayerTools.I.SetTool(ToolId.Hands);
            }
            // ---- visitors
            {
                var pos0 = new Dictionary<int, Vector3>();
                int cust = World.I.CustomerNpc != null ? World.I.CustomerNpc.id : -1, stuck = 0, moved = 0;
                foreach (var n in World.I.npcs.Values) if (n.id != cust) pos0[n.id] = n.transform.position;
                for (int k = 0; k < 24; k++)
                {
                    yield return new WaitForSeconds(0.5f);
                    if (k > 8) foreach (var n in World.I.npcs.Values)
                        if (pos0.ContainsKey(n.id) && NavGrid.Stuck(n.transform.position))
                        {
                            stuck++;
                            if (stuck < 5) Log("  stuck at " + rt.InverseTransformPoint(n.transform.position).ToString("0.0"));
                        }
                }
                foreach (var kv in pos0)
                    if (World.I.npcs.TryGetValue(kv.Key, out var n) && Vector3.Distance(n.transform.position, kv.Value) > 1f)
                        moved++;
                Check("visitors " + pos0.Count + " (want " + info.visitors + "), moved " + moved + ", stuck samples " + stuck,
                    pos0.Count >= info.visitors && moved >= 4 && stuck <= 6);
            }
            Check("job progress after a bit of scrubbing: " + (World.I.JobCompletion() * 100f).ToString("0.0") + " %",
                World.I.JobCompletion() < 0.9f);
            yield return Finish(ok ? "PARK OK" : "PARK FAIL");
        }

        /// <summary>The ocean park with two players (TF_MODE=park Tools/lan.sh), host side: scrubs the Big Blue from the floor
        /// with the pole while the client rides the lift, dives in and scrubs the inside. Both print PARK HOST / CLIENT OK,
        /// and the "sums" lines must be identical.</summary>
        public static IEnumerator ParkHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            JobOffer j = null;
            for (int s = 1; s < 60; s++)
            {
                j = Jobs.Make(18, new System.Random(s), Meta.I.Level);
                Jobs.ParkToday(j.seed, out int main, out _);
                if (main == 0) break;
            }
            Meta.I.board.Insert(0, j);
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            ulong cid = World.NoOne;
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) { cid = p.OwnerClientId; cp = p; }
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return LookFrom(W(5f, 0, -15.4f), W(5f, 5.5f, -20.7f));
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(k * 6f) * 22f, Mathf.Sin(k * 2f) * 9f);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            In.FakeLMB = false;
            PlayerTools.I.SetTool(ToolId.Hands);
            t = 0;
            float top = 0;
            while (cp != null && !World.I.BigDiver(cid) && t < 40f)
            {
                t += Time.deltaTime;
                top = Mathf.Max(top, rt.InverseTransformPoint(cp.transform.position).y);
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            bool dived = cp != null && World.I.BigDiver(cid);
            var at = cp != null ? rt.InverseTransformPoint(cp.transform.position) : Vector3.zero;
            Log("host sees the client: highest " + top.ToString("0.0") + " m, diving " + dived + " at " + at.ToString("0.0"));
            if (cp != null) yield return LookFrom(W(at.x, 0, -15f), cp.transform.position + Vector3.up * 0.8f);
            yield return Boot.Shot("pl01_host_sees_diver");
            Log(dived && top > 10.5f && at.y < 11f && at.z < -20.6f ? "PARK HOST OK" : "PARK HOST FAIL");
            t = 0;
            while (World.I.BigDiver(cid) && t < 30f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(6f);
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(6f);
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        public static IEnumerator ParkJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            float t = 0;
            while (World.I != null && World.I.locId != 18 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var pc = PlayerController.I;
            ulong me = NetBoot.LocalId;
            bool ok = World.I.locId == 18;
            Vector3 L() => rt.InverseTransformPoint(pc.transform.position);
            TankRt blue = null;
            int giants = 0;
            foreach (var k in World.I.tanks.Values)
            {
                if (k.v.title == "The Big Blue") blue = k;
                if (k.v.Giant) giants++;
            }
            Log("client at loc " + World.I.locId + ": tanks " + World.I.tanks.Count + ", giants " + giants + ", lifts "
                + World.I.info.lifts.Count);
            if (!ok || blue == null)
            {
                Log("PARK CLIENT FAIL");
                Application.Quit();
                yield break;
            }
            var lf = World.I.info.lifts[0];
            pc.Teleport(rt.TransformPoint(lf.pos) + Vector3.up * 0.1f, 0, 0);
            yield return new WaitForSeconds(0.6f);
            Cmd(w => w.B(TF.Cmd.Lift).B(0).B(1));
            yield return new WaitForSeconds(7f);
            float up = L().y;
            ok &= up > lf.rise - 0.2f;
            pc.Teleport(rt.TransformPoint(new Vector3(4f, 10.97f, -19.6f)), rt.eulerAngles.y + 180f, 20f);
            yield return new WaitForSeconds(0.6f);
            Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(blue.id).F(0));
            yield return new WaitForSeconds(1.4f);
            bool din = World.I.BigDiver(me);
            ok &= din;
            Log("client: lift took me to " + up.ToString("0.00") + " m, dived " + din + " at " + L().ToString("0.0"));
            yield return Boot.Shot("pl02_client_dives");
            PlayerTools.I.SetTool(ToolId.Sponge);
            pc.SetLook(rt.eulerAngles.y, 0f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.4f);
            In.FakeMove = Vector2.zero;
            var pane = blue.v.panes[0];
            float c0 = pane.LayerClean01(0);
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount;
            for (float k = 0; k < 4f; k += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(k * 7f) * 26f, Mathf.Sin(k * 3f) * 9f);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.5f);
            float c1 = pane.LayerClean01(0);
            ok &= c1 > c0;
            Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.5f);
            ok &= !World.I.BigDiver(me) && L().y > 10.5f;
            Log("client: glass " + (c0 * 100f).ToString("0.00") + " % -> " + (c1 * 100f).ToString("0.00") + " %, out at "
                + L().ToString("0.0"));
            Log(ok ? "PARK CLIENT OK" : "PARK CLIENT FAIL");
            yield return new WaitForSeconds(5.5f);
            Log("client sums " + DirtSums());
            yield return new WaitForSeconds(2f);
            Application.Quit();
        }

        /// <summary>The land round the town (-tf_test terrain): hills and mountains from the air, the trailhead, the
        /// collider under the hill matching the mesh, a walk up the meadow (the slope holds you and you climb), the lookout
        /// deck and its view, and the town limit on the hill (tr01..tr09): TERRAIN OK / FAIL.</summary>
        /// <summary>A picture of many views: each one rendered small with the game camera and pasted into a grid.</summary>
        class Sheet
        {
            readonly int cols, rows, tw, th;
            readonly string name;
            Texture2D tex;
            int n, page;
            readonly RenderTexture rt;

            public Sheet(string name, int cols = 6, int rows = 6, int tw = 480, int th = 300)
            {
                this.name = name;
                this.cols = cols;
                this.rows = rows;
                this.tw = tw;
                this.th = th;
                rt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            }

            public void Add(Vector3 pos, Vector3 target, float fov = 60f)
            {
                if (tex == null)
                {
                    tex = new Texture2D(cols * tw, rows * th, TextureFormat.RGB24, false);
                    tex.SetPixels32(new Color32[cols * tw * rows * th]);
                }
                var cam = PlayerController.Cam;
                var t = cam.transform;
                Vector3 p0 = t.position;
                var q0 = t.rotation;
                float f0 = cam.fieldOfView;
                t.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
                cam.fieldOfView = fov;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                cam.ResetAspect();
                t.SetPositionAndRotation(p0, q0);
                cam.fieldOfView = f0;
                var a = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, tw, th), n % cols * tw, (rows - 1 - n / cols) * th, false);
                RenderTexture.active = a;
                if (++n == cols * rows) Flush();
            }

            public void Flush()
            {
                if (n == 0) return;
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.ShotDir, name + "_" + page++ + ".jpg"), tex.EncodeToJPG(88));
                Object.Destroy(tex);
                tex = null;
                n = 0;
            }
        }

        /// <summary>-tf_test look: every building of the town from the street and from its side, and every stretch of road, as
        /// contact sheets (lots_N, sides_N, roads_N, nodes_N), with the numbers that say whether a house fits its ground.</summary>
        public static IEnumerator LookTown()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            var rt = World.I.root;
            string what = Boot.Arg("what", "lots,sides,roads,nodes,doors");
            Vector3 W(Vector3 v) => rt.TransformPoint(v);
            Vector3 G(float x, float z, float up) => W(new Vector3(x, Locations.LandY(x, z) + up, z));
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = W(new Vector3(0, 40, 0));
            PlayerController.ViewRot = Quaternion.identity;
            yield return new WaitForSeconds(1f);
            var front = new Sheet("lots");
            var side = new Sheet("sides");
            int i = 0, bad = 0;
            foreach (var l in Locations.Lots)
            {
                var q = Quaternion.Euler(0, l.yaw, 0);
                // the ground right round its walls against its floor, and in front of the door
                float lo = 9f, hi = -9f;
                for (int k = 0; k < 40; k++)
                {
                    float u = k % 10 / 9f;
                    int sd = k / 10;
                    const float m = 0.4f;
                    var p = l.at
                        + q * (sd == 0 ? new Vector3((u - 0.5f) * (l.w + 2 * m), 0, m)
                            : sd == 1 ? new Vector3((u - 0.5f) * (l.w + 2 * m), 0, -l.d - m)
                            : new Vector3((sd == 2 ? -1 : 1) * (l.w * 0.5f + m), 0, -u * l.d));
                    float g = Locations.LandY(p.x, p.z) - l.at.y;
                    lo = Mathf.Min(lo, g);
                    hi = Mathf.Max(hi, g);
                }
                var fd = l.at + q * new Vector3(l.doorX, 0, 1.2f);
                float step = l.at.y - Locations.LandY(fd.x, fd.z);
                if (lo < -0.1f || hi > 0.1f || Mathf.Abs(step) > 0.1f) bad++;
                Log("lot " + (i / 36) + ":" + (i % 36 / 6) + "," + (i % 6) + " kind " + l.kind + " at (" + l.at.x.ToString("0") + ","
                    + l.at.y.ToString("0.0") + "," + l.at.z.ToString("0") + ") yaw " + l.yaw.ToString("0") + " ground "
                    + lo.ToString("0.00") + ".." + hi.ToString("0.00") + " step " + step.ToString("0.00"));
                i++;
                if (what.Contains("lots"))
                {
                    var e = l.at + q * new Vector3(-3f, 0, 11.5f);
                    front.Add(G(e.x, e.z, 1.9f), W(l.at + q * new Vector3(0, l.h * 0.35f, -l.d * 0.3f)), 72f);
                }
                if (what.Contains("sides"))
                {
                    var e = l.at + q * new Vector3(l.w * 0.5f + 13f, 0, 7f);
                    side.Add(W(new Vector3(e.x, l.at.y + 7f, e.z)), W(l.at + q * new Vector3(0, 1f, -l.d * 0.5f)), 60f);
                }
                if (i % 12 == 0) yield return null;
            }
            front.Flush();
            side.Flush();
            Log("lots " + i + ", doubtful " + bad);
            var net = World.I.info.roads;
            if (what.Contains("roads"))
            {
                var roads = new Sheet("roads");
                foreach (var e in net.edges)
                {
                    for (float s = 6f; s < e.len - 4f; s += 16f)
                    {
                        var p = RoadNet.At(e.pts, e.cum, s, out var d);
                        d.y = 0;
                        roads.Add(W(p - d.normalized * 11f + new Vector3(0, 8.5f, 0)), W(p + d.normalized * 3f), 65f);
                    }
                    yield return null;
                }
                roads.Flush();
            }
            if (what.Contains("nodes"))
            {
                var nodes = new Sheet("nodes");
                foreach (var n in net.nodes)
                    for (int k = 0; k < 4; k++)
                    {
                        var d = Quaternion.Euler(0, 45f + k * 90f, 0) * Vector3.forward;
                        nodes.Add(W(n.p + d * (n.round + 13f) + new Vector3(0, 8f, 0)), W(n.p), 62f);
                    }
                nodes.Flush();
            }
            if (what.Contains("doors"))
            {
                // every door shut, then with somebody walking up from outside and standing in it
                var doors = new Sheet("doors");
                int stuck = 0, all = 0;
                var lastPos = Vector3.one * 999f;
                float NpcAt(Vector3 p)
                {
                    float m = 999f;
                    foreach (var n in World.I.npcs) if (n.Value != null) m = Mathf.Min(m, Vector3.Distance(n.Value.transform.position, p));
                    return m;
                }
                foreach (var d in Object.FindObjectsByType<AutoDoor>(FindObjectsSortMode.None))
                {
                    var o = d.transform;
                    all++;
                    Vector3 eye = d.Center + o.forward * 3.6f + o.right * 1.2f + Vector3.up * 0.3f;
                    if (d.Open01 > 0.02f && all > 1)
                    {
                        // fine while a customer stands in it, or right after the tester was at a door next to it
                        float npc = NpcAt(o.position), me = Vector3.Distance(lastPos, o.position);
                        bool held = npc < 5f || me < 5f;
                        if (!held) stuck++;
                        Log("door already open: " + o.parent.parent.name + " " + o.position + ", next customer " + npc.ToString("0.0")
                            + " m, last tested door " + me.ToString("0.0") + " m" + (held ? " (fine)" : ""));
                    }
                    lastPos = o.position;
                    doors.Add(eye, d.Center, 62f);
                    PlayerController.I.Teleport(o.position + o.forward * 1.0f + Vector3.up * 0.1f, 0, 0);
                    for (float t = 0; t < 1.5f && d.Open01 < 0.9f; t += Time.deltaTime) yield return null;
                    if (d.Open01 < 0.9f)
                    {
                        stuck++;
                        Log("door doesn't open: " + o.parent.parent.name + " " + o.position);
                    }
                    doors.Add(eye, d.Center, 62f);
                }
                doors.Flush();
                PlayerController.I.Teleport(W(new Vector3(0, 0.2f, 8f)), 0, 0);
                yield return new WaitForSeconds(2.5f);
                foreach (var d in Object.FindObjectsByType<AutoDoor>(FindObjectsSortMode.None))
                {
                    if (d.Open01 > 0.02f && NpcAt(d.transform.position) >= 5f)
                    {
                        stuck++;
                        Log("door left open: " + d.transform.position);
                    }
                }
                Log(all + " doors, " + stuck + " stuck: " + (all > 15 && stuck == 0 ? "DOORS OK" : "DOORS FAIL"));
            }
            PlayerController.ViewOn = false;
            yield return Finish("LOOK DONE");
        }

        public static IEnumerator Terrain()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            var rt = World.I.root;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Vector3 G(float x, float z) => W(x, Locations.LandY(x, z), z);
            var pc = PlayerController.I;
            bool ok = true;
            int chunks = 0;
            foreach (Transform c in rt) if (c.name.StartsWith("Land")) chunks++;
            Log("land objects " + chunks);
            if (chunks < 20) ok = false;
            // from the air: the town on its mountainside, from the sea up, from the hill down, and each level
            yield return Aerial(W(35f, 60f, -420f), W(35f, 0f, -60f), "tr01_from_sea");
            yield return Aerial(W(5f, 62f, 262f), W(30f, -10f, -40f), "tr02_from_hill");
            yield return Aerial(W(-215f, 45f, -60f), W(20f, 0f, 0f), "tr03_west");
            yield return Aerial(W(275f, 50f, -60f), W(60f, 0f, 0f), "tr04_east");
            yield return Aerial(W(35f, 60f, -30f), W(35f, 6f, 110f), "tr10_north_half");
            yield return Aerial(W(120f, 42f, 85f), W(30f, 14f, 136f), "tr11_hillcrest");
            yield return Aerial(W(-80f, 20f, -95f), W(-10f, -12f, -146f), "tr12_harbour_road");
            yield return Aerial(W(-30f, 8f, 60f), W(-30f, -8f, -80f), "tr13_avenue_down");
            // the terraces: every street and lot where the plan puts it, and the ground collider at that height
            var ys = new HashSet<int>();
            foreach (var l in Locations.TownSites())
            {
                Locations.SiteVan(l, out var sp, out _);
                float gy = Locations.LandY(sp.x, sp.z), top = -999f;
                foreach (var h in Physics.RaycastAll(W(sp.x, 90f, sp.z), Vector3.down, 160f, Layers.Solid, QueryTriggerInteraction.Ignore))
                    if (h.collider.TryGetComponent<GroundMark>(out _)) top = Mathf.Max(top, h.point.y - rt.position.y);
                ys.Add(Mathf.RoundToInt(gy));
                if (Mathf.Abs(sp.y - gy) > 0.05f || (top > -900f && Mathf.Abs(top - gy) > 0.2f))
                {
                    Log("FAIL: site " + l + " van spot y " + sp.y.ToString("0.00") + " ground " + gy.ToString("0.00") + " collider "
                        + top.ToString("0.00"));
                    ok = false;
                }
            }
            Log("job sites on " + ys.Count + " different heights: " + string.Join(", ", ys));
            if (ys.Count < 5) ok = false;
            // the collider under the hill is where the mesh is
            float worst = 0f;
            int miss = 0;
            foreach (var (x, z) in new[] { (5f, 192f), (-48f, 214f), (-140f, 224f), (102f, 234f), (16f, 207f), (72f, 189f), (-88f, 242f),
                (190f, 204f), (0f, 60f), (-60f, -20f), (150f, 70f), (30f, -95f), (-100f, -210f) })
            {
                bool hit = false;
                foreach (var h in Physics.RaycastAll(W(x, 90f, z), Vector3.down, 160f, Layers.Solid, QueryTriggerInteraction.Ignore))
                    if (h.collider.gameObject.name.StartsWith("Land"))
                    {
                        hit = true;
                        worst = Mathf.Max(worst, Mathf.Abs(h.point.y - G(x, z).y));
                    }
                if (!hit) miss++;
            }
            Log("land collider: " + miss + " misses, worst height error " + worst.ToString("0.000") + " m");
            if (miss > 0 || worst > 0.3f) ok = false;
            // the trailhead from the street
            yield return LookFrom(G(5f, 135.5f), G(5f, 166f) + Vector3.up * 2f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("tr05_trailhead");
            // walk up the meadow: the slope holds you and you climb
            var start = G(5f, 202f);
            yield return LookFrom(start + Vector3.up * 0.05f, start + new Vector3(0, NetPlayer.EyeH, 10f));
            yield return new WaitForSeconds(0.3f);
            float y0 = pc.transform.position.y;
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.5f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            var p1 = rt.InverseTransformPoint(pc.transform.position);
            float climbed = pc.transform.position.y - y0, onGround = p1.y - Locations.LandY(p1.x, p1.z);
            Log("walked up the hill: " + (p1.z - 202f).ToString("0.0") + " m north, climbed " + climbed.ToString("0.00") + " m, feet "
                + onGround.ToString("0.00") + " m above the land");
            if (p1.z - 202f < 4f || climbed < 1.2f || Mathf.Abs(onGround) > 0.35f) ok = false;
            yield return Boot.Shot("tr06_trail");
            // the lookout deck holds you, and the view over the town
            bool deck = Physics.Raycast(W(4f, 90f, 233.6f), Vector3.down, out var dh, 120f, Layers.Solid, QueryTriggerInteraction.Ignore)
                && dh.point.y - rt.position.y > 8f;
            if (deck)
            {
                yield return LookFrom(dh.point + Vector3.up * 0.05f, W(20f, 0f, 30f));
                yield return new WaitForSeconds(1.0f);
                float drop = dh.point.y - pc.transform.position.y;
                Log("lookout deck at " + (dh.point.y - rt.position.y).ToString("0.0") + " m, player "
                    + (drop < 0.25f ? "stands on it" : "fell " + drop.ToString("0.00") + " m"));
                if (drop > 0.25f) ok = false;
                yield return Boot.Shot("tr07_view");
                yield return LookFrom(G(14f, 215f), dh.point + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("tr08_lookout");
            }
            else { Log("FAIL: no lookout deck"); ok = false; }
            // the town limit on the hill holds you; past it the mountains
            var lim = G(-8f, 245f);
            yield return LookFrom(lim + Vector3.up * 0.05f, lim + new Vector3(0, NetPlayer.EyeH, 10f));
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.0f);
            In.FakeMove = Vector2.zero;
            float zEnd = rt.InverseTransformPoint(pc.transform.position).z;
            Log("town limit: stopped at z " + zEnd.ToString("0.0") + " (limit " + Locations.HillZ1 + ")");
            if (zEnd > Locations.HillZ1 + 0.2f) ok = false;
            yield return Boot.Shot("tr09_limit");
            // up the public stairway from the park to North Street
            var foot = G(0f, 51f);
            yield return LookFrom(foot + Vector3.up * 0.1f, G(0f, 80f) + Vector3.up * 1.6f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("tr14_stairs");
            In.FakeMove = new Vector2(0, 1);
            for (float t = 0; t < 14f && rt.InverseTransformPoint(pc.transform.position).z < 79f; t += Time.deltaTime) yield return null;
            In.FakeMove = Vector2.zero;
            var ptop = rt.InverseTransformPoint(pc.transform.position);
            Log("stairway: walked to z " + ptop.z.ToString("0.0") + " height " + ptop.y.ToString("0.0"));
            if (ptop.z < 78f || ptop.y < 5f) ok = false;
            // the van climbs from Main Street to North Street and stands on the slope
            yield return BoardVan();
            var vd = VanDrive.I;
            vd.TestPlace(G(Locations.Ave1 + Locations.LaneOff, 30f), rt.eulerAngles.y);
            yield return new WaitForSeconds(0.3f);
            float vy0 = vd.Pos.y, steepest = 0f;
            In.FakeMove = new Vector2(0, 1);
            for (float t = 0; t < 9f && rt.InverseTransformPoint(vd.Pos).z < 74f; t += Time.deltaTime)
            {
                steepest = Mathf.Max(steepest, vd.Pitch);
                if (steepest > 5f && t < 90f) { t += 100f; }
                yield return null;
            }
            yield return Boot.Shot("tr15_van_climbs");
            for (float t = 0; t < 7f && rt.InverseTransformPoint(vd.Pos).z < 74f; t += Time.deltaTime)
            {
                steepest = Mathf.Max(steepest, vd.Pitch);
                yield return null;
            }
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            var vl = rt.InverseTransformPoint(vd.Pos);
            float up = vd.Pos.y - vy0, off = vl.y - Locations.LandY(vl.x, vl.z);
            Log("van climbed " + up.ToString("0.0") + " m to z " + vl.z.ToString("0.0") + ", steepest " + steepest.ToString("0.0")
                + " deg, " + off.ToString("0.00") + " m off the ground, last hit " + VanDrive.LastHit);
            if (up < 4f || steepest < 4f || Mathf.Abs(off) > 0.25f) ok = false;
            yield return Finish(ok ? "TERRAIN OK" : "TERRAIN FAIL");
        }

        /// <summary>Hosting and joining help: the host's addresses (pause menu, Crew app), then a join to an address
        /// nobody answers at (-tf_deadip, default 10.255.255.1) must end in the readable "Couldn't reach" screen.</summary>
        public static IEnumerator NetUi()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(4);
            Session.Host(4, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            var bcs = new List<string>();
            foreach (var b in NetHelp.Broadcasts()) bcs.Add(b.ToString());
            Log("addresses: " + NetHelp.AddressLine() + " | broadcasts " + string.Join(", ", bcs) + " | exe " + (NetHelp.ExePath ?? "-"));
            Log("firewall cmd: " + NetHelp.FirewallCommand(NetHelp.ExePath ?? "C:\\Games\\TankFlippers.exe"));
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("n01_host_hud");
            Menus.TogglePause();
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("n02_host_pause");
            Menus.TogglePause();
            yield return new WaitForSeconds(0.3f);
            Phone.Open();
            yield return new WaitForSeconds(0.8f);
            Phone.I.GoPublic(8);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("n03_host_crew");
            Session.Leave(false);
            yield return new WaitForSeconds(1.5f);
            string dead = Boot.Arg("deadip", "10.255.255.1");
            float t0 = Time.realtimeSinceStartup;
            Session.Join(dead);
            float t = 0;
            while (NetBoot.LastError == null && t < 30) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(1.0f);
            Log("join " + dead + " failed after " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s: "
                + (NetBoot.LastError ?? "(no error)").Replace("\n", " / "));
            yield return Boot.Shot("n04_join_failed");
            Log(NetBoot.LastError != null && NetBoot.LastError.StartsWith("Couldn't reach") ? "NETUI OK" : "NETUI FAIL");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Every menu screen and phone app, for checking the UI at different resolutions (-tf_shotname prefix).</summary>
        public static IEnumerator Ui()
        {
            string pre = Boot.Arg("shotname", "u") + "_";
            // (nobody's own name or address in the pictures)
            Options.Name = "Tester";
            Options.LastIp = "192.168.0.10";
            foreach (int sc in new[] { 1, 2, 3, 4, 5, 9, 10 })
            {
                Menus.ShowScreenPublic(sc);
                yield return new WaitForSeconds(1.0f);
                yield return Boot.Shot(pre + "menu" + sc);
            }
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 1300;
            Meta.I.money = 4321;
            for (int d = 1; d <= 9; d++) { Meta.I.day = d; Story.OnNewDay(); }
            Jobs.GenerateBoard(Meta.I, new System.Random(3));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot(pre + "hud");
            Phone.Open();
            yield return new WaitForSeconds(0.8f);
            // a career's worth of counters, so the trophy page shows every state (locked, bronze, silver, gold)
            Meta.I.jobsDone = 12;
            Meta.I.fishSaved = 70;
            Meta.I.fishSold = 9;
            Meta.I.fishStolen = 3;
            Meta.I.timesCaught = 1;
            Meta.I.fishDied = 4;
            Meta.I.stats[(int)Stat.Netted] = 140;
            Meta.I.stats[(int)Stat.Litres] = 4200;
            Meta.I.stats[(int)Stat.Slaps] = 22;
            Meta.I.stats[(int)Stat.Spent] = 3100;
            Meta.I.stats[(int)Stat.PerfectJobs] = 30;
            Meta.I.stats[(int)Stat.Earned] = 9800;
            World.I.S_Meta(); // (lots of tiers at once: recorded silently)
            int earnedBefore = Trophies.Earned(Meta.I);
            string[] names = { "home", "jobs", "mart", "fish", "dex", "msgs", "bank", "shop", "crew", "perks", "fishbay", "night",
                "trophies" };
            for (int a = 0; a < names.Length; a++)
            {
                Phone.I.GoPublic(a);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot(pre + "phone" + a + "_" + names[a]);
            }
            Phone.I.ScrollTo(0);
            // (the end of the list)
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "phone12b_trophies");
            Phone.I.TrophyTab(1);
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot(pre + "phone" + names.Length + "_stats");
            // a tier-up during play toasts on this peer (the counters above arrived silently with the session's first seconds)
            string tl0 = Trophies.ToastLog;
            // (alone here: nobody to clap with)
            World.I.S_Stat(Stat.HighFives);
            World.I.S_Meta();
            World.I.Flush();
            yield return new WaitForSeconds(0.8f);
            Log("trophies: " + earnedBefore + " earned before, " + Trophies.Earned(Meta.I) + " after a high five; toast '"
                + Trophies.ToastLog.Substring(tl0.Length) + "'");
            Log(Trophies.ToastLog.Length > tl0.Length && Trophies.ToastLog.Contains("Up Top!") ? "TROPHIES OK" : "TROPHIES FAIL");
            IconCheck();
            Phone.I.Close();
            yield return new WaitForSeconds(0.4f);
            Menus.TogglePause();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "pause");
            Log("pause: " + MenuList.Probe());
            Menus.TogglePause();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>The whole in-game overlay at work (hud_*): shop, every kind of message, popup, chat, the travel wave, a job
        /// with half-done tasks, tools, prompts, hold ring, tank card, tank designer, options tabs, error and connect screens.</summary>
        static void IconCheck()
        {
            string e = Icons.Empty(out int all);
            Log("icons drawn " + all + (e == "" && all > 0 ? "  ICONS OK" : "  EMPTY:" + e + "  ICONS FAIL"));
        }

        public static IEnumerator Hud()
        {
            string pre = Boot.Arg("shotname", "hud") + "_";
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Options.LastIp = "192.168.0.10";
            foreach (int tab in new[] { 1, 2 })
            {
                Menus.ShowTitle();
                Menus.ShowOptions(tab);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot(pre + "options" + tab);
            }
            Menus.ShowConnecting("192.168.0.10");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "connecting");
            Menus.ShowError("The host closed the game.");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "error");
            Log("icons painted " + IconPainter.Painted + " in " + IconPainter.PaintMs.ToString("0") + " ms");
            Session.Delete(4);
            Session.Host(4, false);
            float e0 = Time.time;
            while (!Session.InGame && Time.time - e0 < 10) yield return null;
            for (int i = 0; i < 6; i++)
            {
                yield return Boot.Shot(pre + "wave" + i);
                yield return new WaitForSeconds(0.05f);
            }
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 1300;
            Meta.I.money = 4321;
            World.I.S_Meta();
            var t = FirstTank();
            yield return FaceTank(t, 0.8f);
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "shop");
            // messages: every kind, then the two big ones
            HUD.Toast("Picked up a neon tetra.", ToastKind.Info);
            HUD.Toast("The tank sparkles! [E] to hang the sign.", ToastKind.Good);
            HUD.Toast("That filter does not fit here.", ToastKind.Bad);
            HUD.Toast("The heater is still unplugged: the fish are getting cold.", ToastKind.Warn);
            HUD.Toast("Sold a clownfish for $48", ToastKind.Money);
            HUD.Toast("New in the Fishdex: Baron Goldfin", ToastKind.Dex);
            Meta.I.money += 250;
            World.I.S_Meta();
            HUD.Chat("Ricky", "who put the shark in the bathtub?", 2);
            HUD.SysMsg("Coral joined the crew.");
            HUD.Chat("Coral", "wasn't me", 3);
            yield return new WaitForSeconds(0.7f);
            yield return Boot.Shot(pre + "toasts");
            HUD.Toast("TROPHY  ★  Squeaky Clean  <color=#ffd23f>GOLD</color>", ToastKind.Good);
            HUD.Toast("LEVEL 6! +1 perk point: [TAB] Perks on your phone", ToastKind.Good);
            RadioCard.Show();
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot(pre + "big");
            HUD.Popup("Welcome to Barnaby's Bubbles!",
                "Your great-uncle left you his aquarium shop, his van and his debts.\n\nWalk with [W] [A] [S] [D], look around with the mouse and press [TAB] for your phone.\n\n[LMB] uses the tool in your hand, [Hold E] unmounts gear, [Q/R] turns what you carry.");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "popup");
            HUD.CloseAllPopups();
            HUD.Popup("JOB COMPLETE: Unboxing Day",
                "Completion: <b>100%</b>\nPay: $668  <color=#9098c0>(job worth $668)</color>\nFast work bonus: $66\n<color=#7ff0ff>Spotless! Every surface sparkles: +$167</color>\n<color=#ff9a40>Water on Chef Takumi's floor (3 L): -$27</color>\n\n<size=140%>Total: <b>$874</b></size>\n★★★★★   +215 XP <color=#7ff0ff>(spotless +35%)</color>\n\n<color=#ffd040>LEVEL UP! You are now level 5!</color>");
            yield return new WaitForSeconds(1.62f);
            yield return Boot.Shot(pre + "payout1");
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(pre + "payout2");
            HUD.CloseAllPopups();
            TankBuilderUI.Open();
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(pre + "builder");
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.4f);
            // a job
            Jobs.GenerateBoard(Meta.I, new System.Random(3));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot(pre + "accepted");
            HUD.TravelFade("Harbour Road 7");
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.1f);
                yield return Boot.Shot(pre + "travel" + i);
            }
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3.5f);
            HUD.CloseAllPopups();
            t = FirstTank();
            yield return FaceTank(t, 0.7f);
            PlayerTools.SpongeGrime = 0.7f;
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "job");
            In.FakeLMB = true;
            float t0 = Time.time;
            while (Time.time - t0 < 2.5f)
            {
                PlayerTools.SpongeGrime = Mathf.Min(PlayerTools.SpongeGrime, 0.9f);
                yield return null;
            }
            yield return Boot.Shot(pre + "scrub");
            In.FakeLMB = false;
            for (int i = 0; i < Meta.I.prog.Length; i++) Meta.I.prog[i] = i % 3 == 0 ? 0.9f : i % 3 == 1 ? 1f : 0.45f;
            yield return null;
            yield return null;
            yield return Boot.Shot(pre + "tasks");
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return new WaitForSeconds(0.5f);
            Log("hint '" + HUD.ToolHintText + "' tool " + PlayerTools.I.tool + " target '" + PlayerTools.I.targetName + "' prompt '"
                + PlayerTools.I.prompt + "'");
            In.FakeHold = UnityEngine.InputSystem.Key.E;
            t0 = Time.time;
            bool ring = false;
            while (Time.time - t0 < 1.5f && !ring) { ring = PlayerTools.I.holdProgress > 0.45f; yield return null; }
            yield return Boot.Shot(pre + "hands");
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            double ms0 = IconPainter.PaintMs;
            int n0 = IconPainter.Painted;
            Phone.Open();
            yield return null;
            Log("icons painted " + IconPainter.Painted + " in " + IconPainter.PaintMs.ToString("0") + " ms; opening the phone painted "
                + (IconPainter.Painted - n0) + " more: " + (IconPainter.PaintMs - ms0).ToString("0") + " ms");
            Phone.I.Close();
            Log(HUD.ToolHintText.Length > 0 && !HUD.PopupLog.EndsWith("|") ? "HUD OK" : "HUD FAIL");
            IconCheck();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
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

        // ================================================================== the heist as a break-in
        /// <summary>Villa Goldfinch: doors locked, two residents up, a full bucket at the spawn; ring the bell (someone
        /// comes out, the front door stands open, then they lock up again), pick the garden door ([Hold E] through the
        /// real prompt), kick the front door in ([Hold F]): the house hears it and finds the door. hz01..hz06.</summary>
        public static IEnumerator Heist()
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
            Meta.I.money = 2000;
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            Cmd(x => x.B(TF.Cmd.Night).B(2));
            yield return new WaitForSeconds(3.0f);
            HUD.CloseAllPopups();
            var info = w.info;
            var root = w.root;
            var n = w.night;
            Vector3 W(Vector3 l) => root.TransformPoint(l);
            bool ok = w.locId == Jobs.HeistLoc;
            int locked = 0;
            foreach (var d in n.doors) if (d == World.DoorLocked) locked++;
            int people = 0;
            foreach (var nn in w.npcs.Values) if (nn != null) people++;
            var spawn = W(info.spawns[0]);
            int buckets = 0;
            foreach (var p in w.props.Values) if (p.def.model == PM.Bucket && p.count >= 50 && (p.T.position - spawn).magnitude < 4f)
                buckets++;
            Log("heist at loc " + w.locId + ": doors " + info.heistDoors.Count + " locked " + locked + " residents " + people
                + " full buckets at the spawn " + buckets + (buckets >= 1 ? "  BUCKETS OK" : "  BUCKETS FAIL"));
            ok &= info.heistDoors.Count >= 2 && locked == info.heistDoors.Count && people >= 2 && buckets >= 1;
            var sfwd = root.TransformDirection(Quaternion.Euler(0, info.spawnYaw, 0) * Vector3.forward);
            yield return LookFrom(spawn - sfwd * 0.6f, spawn + sfwd * 1.4f);
            yield return Boot.Shot("hz01_spawn_bucket");
            yield return LookFrom(W(new Vector3(-3.5f, 0, 13f)), W(new Vector3(0, 2.2f, 6f)));
            yield return Boot.Shot("hz02_front");
            // the doorbell: someone answers, opens the front door and steps out to look
            int fd = -1, gd = -1;
            for (int i = 0; i < info.heistDoors.Count; i++)
            {
                if (info.heistDoors[i].front) fd = i;
                else if (gd < 0) gd = i;
            }
            yield return LookFrom(W(new Vector3(1.2f, 0, 7.6f)), W(info.doorbell));
            bool bellAim = PlayerTools.I.aimStation != null && PlayerTools.I.aimStation.kind == IK.Doorbell;
            Cmd(x => x.B(TF.Cmd.Heist).B(2));
            yield return LookFrom(W(new Vector3(-3.4f, 0, 11.8f)), W(new Vector3(0, 1.2f, 7.4f)));
            float t0 = Time.time;
            while (n.lure != 2 && Time.time - t0 < 20f) yield return new WaitForSeconds(0.25f);
            bool frontOpen = fd >= 0 && n.doors[fd] == World.DoorOpen;
            Log("doorbell (aimed at it: " + bellAim + "): lure " + n.lure + " front door " + (fd >= 0 ? n.doors[fd].ToString() : "-")
                + " after " + (Time.time - t0).ToString("0.0") + "s" + (n.lure == 2 && frontOpen ? "  LURE OK" : "  LURE FAIL"));
            ok &= n.lure == 2 && frontOpen;
            yield return new WaitForSeconds(2.0f);
            yield return Boot.Shot("hz03_lured");
            // back in, and the door locked behind them
            t0 = Time.time;
            while (n.lure != 0 && Time.time - t0 < 50f) yield return new WaitForSeconds(0.25f);
            yield return new WaitForSeconds(0.6f);
            bool relocked = fd >= 0 && n.lure == 0 && n.doors[fd] == World.DoorLocked;
            Log("back in after " + (Time.time - t0).ToString("0.0") + "s: lure " + n.lure + " front door "
                + (fd >= 0 ? n.doors[fd].ToString() : "-") + (relocked ? "  RELOCK OK" : "  RELOCK FAIL"));
            ok &= relocked;
            // pick the garden door through the real prompt: [Hold E]
            if (gd >= 0)
            {
                var d = info.heistDoors[gd];
                yield return LookFrom(W(d.Outside(1.25f)), W(d.pos) + Vector3.up * 1.15f);
                bool doorAim = PlayerTools.I.aimStation != null && PlayerTools.I.aimStation.kind == IK.HeistDoor
                    && PlayerTools.I.aimStation.id == gd;
                string pr = PlayerTools.I.prompt;
                In.FakeHold = UnityEngine.InputSystem.Key.E;
                float pickStart = Time.time, half = -1;
                while (n.doors[gd] == World.DoorLocked && Time.time - pickStart < World.PickGarden + 3f)
                {
                    if (half < 0 && Time.time - pickStart > World.PickGarden * 0.5f)
                    {
                        half = PlayerTools.I.holdProgress;
                        yield return Boot.Shot("hz04_picking");
                    }
                    yield return null;
                }
                In.FakeHold = UnityEngine.InputSystem.Key.None;
                bool picked = n.doors[gd] == World.DoorOpen;
                Log("garden door: aimed " + doorAim + " prompt '" + pr + "' progress at half time " + half.ToString("0.00") + " state "
                    + n.doors[gd] + " after " + (Time.time - pickStart).ToString("0.0") + "s" + (picked ? "  PICK OK" : "  PICK FAIL"));
                ok &= picked;
                yield return new WaitForSeconds(0.8f);
                yield return LookFrom(W(d.Outside(0.35f)), W(d.Outside(-3.5f)) + Vector3.up * 1.2f);
                yield return Boot.Shot("hz05_garden_door_open");
                yield return LookFrom(W(d.Outside(3f)), W(d.pos) + Vector3.up * 1.2f);
            }
            else { Log("no garden door  PICK FAIL"); ok = false; }
            // kick the front door in: [Hold F], the whole house hears it
            if (fd >= 0 && n.doors[fd] != World.DoorLocked)
            {
                Cmd(x => x.B(TF.Cmd.Heist).B(4).B((byte)fd));
                yield return new WaitForSeconds(0.4f);
            }
            var fdoor = info.heistDoors[fd >= 0 ? fd : 0];
            yield return LookFrom(W(fdoor.Outside(1.3f)), W(fdoor.pos) + Vector3.up * 1.1f);
            Log("  at the front door: " + root.InverseTransformPoint(PlayerController.I.transform.position).ToString("0.00") + ", door "
                + fdoor.pos.ToString("0.00") + ", state " + n.doors[fd] + ", prompt '" + PlayerTools.I.prompt + "' / '"
                + PlayerTools.I.prompt2 + "', prop " + (PlayerTools.I.aimProp != null ? PlayerTools.I.aimProp.def.name : "-") + ", station "
                + (PlayerTools.I.aimStation != null ? PlayerTools.I.aimStation.kind.ToString() : "-"));
            In.FakeHold = UnityEngine.InputSystem.Key.F;
            t0 = Time.time;
            while (fd >= 0 && n.doors[fd] != World.DoorBroken && Time.time - t0 < 3f) yield return null;
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            yield return new WaitForSeconds(0.5f);
            bool kicked = fd >= 0 && n.doors[fd] == World.DoorBroken;
            Log("kick: front door " + (fd >= 0 ? n.doors[fd].ToString() : "-") + " alarm " + n.alarm + " noise " + n.noise.ToString("0")
                + (kicked && n.alarm != NightState.Quiet ? "  KICK OK" : "  KICK FAIL"));
            ok &= kicked && n.alarm != NightState.Quiet;
            yield return LookFrom(W(fdoor.Outside(4.5f)) + root.TransformDirection(Vector3.right) * 1.5f,
                W(fdoor.Outside(-2f)) + Vector3.up * 1.2f);
            yield return Boot.Shot("hz06_kicked_in");
            // they come running and find the broken door: the police
            t0 = Time.time;
            while (n.alarm != NightState.Alarm && Time.time - t0 < 15f) yield return new WaitForSeconds(0.25f);
            Log("broken door found after " + (Time.time - t0).ToString("0.0") + "s: alarm " + n.alarm
                + (n.alarm == NightState.Alarm ? "  FOUND OK" : "  FOUND FAIL"));
            ok &= n.alarm == NightState.Alarm;
            yield return Boot.Shot("hz07_alarm");
            yield return Finish(ok ? "HEIST OK" : "HEIST FAIL");
        }

        // ================================================================== real gravel + the decorate view
        /// <summary>The pebble bed (front, top, a sand swap), then a decoration held at a shop tank: the view zooms, the
        /// glass fades, the decoration floats on the gravel, [Hold R] turns it, [LMB] sets it down exactly there; the
        /// view and the glass come back. dc01..dc07: DECORATE OK / FAIL.</summary>
        public static IEnumerator Decorate()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            w.S_Meta();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            bool ok = true;
            var t = FirstTank();
            var tv = t.v;
            int sub0 = tv.spec.substrate, sub = sub0 & 63;
            int verts = tv.SubstrateVerts;
            // the bed: through the front glass and from above
            yield return FaceTank(t, 0.55f, -tv.spec.size.y * 0.5f + 0.03f);
            yield return Boot.Shot("dc01_gravel_front");
            var top = tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y + 0.35f, tv.spec.size.z * 0.5f + 0.35f));
            yield return LookFrom(top - Vector3.up * NetPlayer.EyeH,
                tv.transform.TransformPoint(new Vector3(0, tv.baseY, -tv.spec.size.z * 0.1f)));
            yield return Boot.Shot("dc02_gravel_top");
            // a swap to sand rebuilds the bed (a few grains instead of a pebble bed), and back
            tv.SetGravel(1, 0);
            yield return new WaitForSeconds(0.3f);
            int sandVerts = tv.SubstrateVerts;
            yield return Boot.Shot("dc03_sand");
            tv.SetGravel(0, 0);
            yield return new WaitForSeconds(0.2f);
            int mixVerts = tv.SubstrateVerts;
            tv.SetGravel(sub0, t.gravelOut);
            Log("gravel bed: substrate " + sub + " verts " + verts + ", sand " + sandVerts + ", mix " + mixVerts
                + (mixVerts > 4000 && sandVerts < mixVerts ? "  PEBBLES OK" : "  PEBBLES FAIL"));
            ok &= mixVerts > 4000 && sandVerts < mixVerts;
            // hold a decoration and aim into the tank
            var def = ItemDB.All.Find(d => d.cat == ItemCat.Decor && d.model == PM.Castle) ?? ItemDB.All.Find(d => d.cat == ItemCat.Decor);
            var deco = w.S_SpawnProp(def.id, NetPlayer.Local.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1,
                0, NetBoot.LocalId);
            yield return new WaitForSeconds(0.3f);
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(0.12f, 0, tv.spec.size.z * 0.5f + 0.9f)),
                tv.transform.TransformPoint(new Vector3(0.08f, tv.baseY, -0.02f)));
            yield return new WaitForSeconds(0.8f);
            var pt = PlayerTools.I;
            bool placing = pt.Placing;
            float fade = tv.GlassFade, fov = PlayerController.FovMul;
            var ghost = deco.T.position;
            var lg = tv.WorldToLocal(ghost);
            bool inTank = Mathf.Abs(lg.x) < tv.spec.size.x * 0.5f && Mathf.Abs(lg.z) < tv.spec.size.z * 0.5f
                && lg.y > tv.glassBottom - 0.01f && lg.y < tv.baseY + tv.spec.size.y * 0.2f;
            yield return Boot.Shot("dc04_decorate_view");
            Log("decorate view: placing " + placing + " glass fade " + fade.ToString("0.00") + " fov x" + fov.ToString("0.00")
                + " ghost local " + lg.ToString("0.000") + " prompt '" + pt.prompt + "'" +
                (placing && fade > 0.6f && fov < 0.9f && inTank ? "  VIEW OK" : "  VIEW FAIL"));
            ok &= placing && fade > 0.6f && fov < 0.9f && inTank;
            // turn it: [Hold R]
            float yaw0 = deco.T.eulerAngles.y;
            In.FakeHold = UnityEngine.InputSystem.Key.R;
            yield return new WaitForSeconds(0.6f);
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            yield return new WaitForSeconds(0.4f);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, deco.T.eulerAngles.y));
            yield return Boot.Shot("dc05_turned");
            Log("turned the decoration by " + turned.ToString("0") + " deg" + (turned > 20f ? "  TURN OK" : "  TURN FAIL"));
            ok &= turned > 20f;
            // [LMB] sets it down where the ghost stood
            var want = deco.T.position;
            var wantRot = deco.T.rotation;
            In.FakeLMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.6f);
            float off = Vector3.Distance(deco.T.position, want), dr = Quaternion.Angle(deco.T.rotation, wantRot);
            Log("set down: in tank " + deco.tank + " (tank " + t.id + ") holder " + deco.holder + " moved " + (off * 100).ToString("0.0")
                + " cm, turned " + dr.ToString("0") + " deg" +
                (deco.tank == t.id && deco.holder == World.NoOne && off < 0.03f && dr < 3f ? "  PLACE OK" : "  PLACE FAIL"));
            ok &= deco.tank == t.id && deco.holder == World.NoOne && off < 0.03f && dr < 3f;
            yield return new WaitForSeconds(0.6f);
            Log("after: glass fade " + tv.GlassFade.ToString("0.00") + " fov x" + PlayerController.FovMul.ToString("0.00")
                + (tv.GlassFade < 0.01f && PlayerController.FovMul > 0.99f ? "  RESTORE OK" : "  RESTORE FAIL"));
            ok &= tv.GlassFade < 0.01f && PlayerController.FovMul > 0.99f;
            yield return FaceTank(t, 0.9f, -0.1f);
            yield return Boot.Shot("dc06_placed");
            yield return Finish(ok ? "DECORATE OK" : "DECORATE FAIL");
        }

        static IEnumerator Finish(string verdict)
        {
            Log(verdict);
            HUD.CloseAllPopups();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        // ================================================================== town: drive, shop, repair, custom tank
        static IEnumerator Aerial(Vector3 pos, Vector3 target, string shot)
        {
            PlayerController.ViewPos = pos;
            PlayerController.ViewRot = Quaternion.LookRotation(target - pos);
            PlayerController.ViewOn = true;
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot(shot);
            PlayerController.ViewOn = false;
            yield return new WaitForSeconds(0.5f);
        }

        static int StoreSlot(System.Func<StoreSlot, bool> f)
        {
            var l = World.I.info.storeSlots;
            for (int i = 0; i < l.Count; i++) if (f(l[i])) return i;
            return -1;
        }

        /// <summary>Stand in front of a store slot (shelf item or display tank), looking at it.</summary>
        static IEnumerator FaceSlot(int slot, float dist = 1.5f)
        {
            var s = World.I.info.storeSlots[slot];
            var root = World.I.root;
            var at = root.TransformPoint(s.pos);
            var front = at + root.TransformDirection(Quaternion.Euler(0, s.yaw, 0) * Vector3.forward) * dist;
            front.y = Locations.GroundY(World.I.info, root, front) + 0.05f;
            yield return LookFrom(front, at + Vector3.up * (s.fish >= 0 ? 1.1f : 0.15f));
        }

        /// <summary>Jobs in town (-tf_test jobtown, -tf_loc N): Harbour Heights from above, the beacon, driving the van into
        /// the job's driveway (arrival loads the job with the town round it), the town seen from the job, then driving back
        /// into the shop's driveway to finish (j01..j06): JOBTOWN OK / FAIL.</summary>
        public static IEnumerator JobTown()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            int loc = int.Parse(Boot.Arg("loc", "1"));
            var j = Jobs.Make(loc, new System.Random(5), Meta.I.Level);
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            bool siteOk = Locations.SiteVan(loc, out var sv, out var syaw);
            int scen = w.root.GetComponentsInChildren<Scenery>(true).Length;
            Log("site " + loc + " (" + Locations.Address(loc) + ") van spot " + sv + " yaw " + syaw + ", scenery sites " + scen + ", roads "
                + w.info.roads.edges.Count);
            var root = w.root;
            var spot = root.TransformPoint(sv);
            var face = Quaternion.Euler(0, syaw, 0);
            yield return Aerial(root.TransformPoint(new Vector3(15f, 70f, -40f)), root.TransformPoint(new Vector3(35f, -20f, -200f)),
                "j01_harbour_heights");
            yield return Aerial(spot + new Vector3(0, 16f, 0) + Quaternion.Euler(0, syaw - 90f, 0) * new Vector3(0, 0, 30f),
                spot + Vector3.up * 2f, "j02_site_from_street");
            yield return LookFrom(root.TransformPoint(new Vector3(-3f, 0.05f, 14.5f)), spot + Vector3.up * 25f);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("j03_beacon_from_shop");
            // drive there: get in, roll the van into the driveway
            yield return BoardVan();
            bool seated = VanDrive.Seated;
            VanDrive.I.TestPlace(spot + face * new Vector3(0, 0, 11f), syaw + 90f);
            yield return new WaitForSeconds(0.8f);
            VanDrive.I.TestPlace(spot, syaw);
            for (int k = 0; k < 40 && w.locId != loc; k++) yield return new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(2.0f);
            HUD.CloseAllPopups();
            bool arrived = w.locId == loc;
            bool townThere = w.info != null && w.info.town && TownView.I != null && w.info.roads != null && w.info.roads.edges.Count > 18
                && w.info.hasHome;
            bool tankThere = FirstTank() != null;
            Log("arrived " + arrived + " (loc " + w.locId + "), town round the job " + townThere + ", tank " + tankThere
                + ", bucket by the van " + BucketByVan());
            root = w.root;
            var sp = root.TransformPoint(w.info.spawns[0]);
            yield return LookFrom(sp,
                sp + root.TransformDirection(Quaternion.Euler(0, w.info.spawnYaw, 0) * Vector3.forward) * 4f + Vector3.up * 1.2f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("j04_arrived");
            yield return LookFrom(sp,
                sp - root.TransformDirection(Quaternion.Euler(0, w.info.spawnYaw, 0) * Vector3.forward) * 4f + Vector3.up * 1.4f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("j05_street_from_job");
            yield return Aerial(root.TransformPoint(new Vector3(0, 30f, -22f)), root.TransformPoint(new Vector3(0, 0, 25f)),
                "j06_job_in_town");
            // and home again by van
            yield return BoardVan();
            var home = root.TransformPoint(w.info.homeSpot);
            VanDrive.I.TestPlace(home, w.info.homeYaw + root.eulerAngles.y);
            for (int k = 0; k < 40 && w.locId != 0; k++) yield return new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            bool home2 = w.locId == 0 && Meta.I.job == null;
            Log("drove home: loc " + w.locId + " job " + (Meta.I.job != null ? Meta.I.job.title : "none"));
            bool ok = siteOk && scen >= 13 && seated && arrived && townThere && tankThere && home2;
            yield return Finish(ok ? "JOBTOWN OK"
                : "JOBTOWN FAIL (site " + siteOk + " scenery " + scen + " seated " + seated + " arrived " + arrived + " town " + townThere
                    + " tank " + tankThere + " home " + home2 + ")");
        }

        static string BucketByVan()
        {
            var w = World.I;
            foreach (var p in w.props.Values) if (p.def.model == PM.Bucket)
            {
                var d = p.T.position - w.vanPos;
                d.y = 0;
                return d.magnitude.ToString("F1") + " m";
            }
            return "none";
        }

        static IEnumerator BoardVan()
        {
            var w = World.I;
            var vp = w.vanPos + Quaternion.Euler(0, w.vanYaw, 0) * new Vector3(-2.2f, 0, 1f);
            yield return LookFrom(vp, w.vanPos + Vector3.up);
            Cmd(x => x.B(TF.Cmd.VanSeat).B(255));
            for (int k = 0; k < 30 && !VanDrive.Seated; k++) yield return new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator DriveTo(Vector3 pos, float yaw)
        {
            VanDrive.I.TestPlace(pos, yaw);
            yield return new WaitForSeconds(0.7f);
            VanDrive.I.TestHopOut();
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>Glass Act tank shapes: spec save round trip, old order format, every shape built in the shop (z01, z02),
        /// rays hit bent glass from outside and inside, the unrolled dirt mapping, sponging a bow front, the designer (z03..z06).</summary>
        /// <summary>Outline shimmer: the camera creeps sideways a few millimetres per shot with the world frozen; the
        /// shots are compared by Tools/flicker.py (pixels that change between neighbouring shots).</summary>
        /// <summary>Runs a device through the repair bench like a player: unscrew it with the hand (hold LMB), scrub a
        /// piece by hand, the rest by command, put a broken one back together with the bad piece still in (BZZZT, it
        /// bursts apart), scrap the bad pieces, fit new ones from a kit and put it back together. Shots: prefix + 1..7.</summary>
        public static IEnumerator BenchRepair(PropRt dev, string shots, System.Action<bool> done)
        {
            var w = World.I;
            var tools = PlayerTools.I;
            int id = dev.id;
            bool wasBroken = dev.broken;
            if (dev.holder != NetBoot.LocalId)
            {
                Cmd(x => x.B(TF.Cmd.Hold).I(id));
                yield return new WaitForSeconds(0.4f);
            }
            yield return LookFrom(w.BenchPoint(new Vector3(0, 0, 1.3f)), w.BenchPoint(new Vector3(0, 0.9f, 0)));
            Cmd(x => x.B(TF.Cmd.Bench).B(0).I(id).F(0));
            yield return new WaitForSeconds(0.5f);
            bool put = w.bench.prop == id && w.bench.stage == 1;
            tools.BeginBench();
            yield return new WaitForSeconds(0.9f);
            if (shots != null) yield return Boot.Shot(shots + "1_on_bench");
            // unscrew with the hand: hold LMB on the device until everything is off
            tools.benchAim = 0;
            In.FakeLMB = true;
            for (float t = 0; t < 8f && w.bench.stage == 1; t += Time.deltaTime) yield return null;
            In.FakeLMB = false;
            tools.benchAim = -1;
            yield return new WaitForSeconds(0.8f);
            bool apart = w.bench.stage == 2 && Bench.TopPiece(w.bench) < 0;
            if (shots != null) yield return Boot.Shot(shots + "2_apart");
            // scrub piece 1 by hand
            int s0 = tools.benchScrubs;
            tools.benchAim = 1;
            In.FakeLMB = true;
            for (float t = 0; t < 7f && w.bench.pieces[1].dirt >= Bench.CleanDirt; t += Time.deltaTime)
            {
                if (shots != null && t < 0.9f && t + Time.deltaTime >= 0.9f) yield return Boot.Shot(shots + "3_scrub");
                yield return null;
            }
            In.FakeLMB = false;
            tools.benchAim = -1;
            bool hand = w.bench.pieces[1].dirt < Bench.CleanDirt && tools.benchScrubs > s0;
            for (int i = 0; i < w.bench.pieces.Count; i++)
            {
                int k = i;
                for (int n = 0; n < 8 && w.bench.pieces[k].dirt >= Bench.CleanDirt; n++)
                {
                    Cmd(x => x.B(TF.Cmd.Bench).B(2).I(k).F(0.3f));
                    yield return new WaitForSeconds(0.06f);
                }
            }
            yield return new WaitForSeconds(0.8f);
            bool clean = Bench.Grimiest(w.bench) < 0;
            int bad = 0;
            foreach (var pc in w.bench.pieces) if (pc.bad) bad++;
            if (shots != null) yield return Boot.Shot(shots + "4_clean");
            bool fail = true;
            if (bad > 0)
            {
                // put it back together with the bad piece still in: the power test blows it apart
                byte f0 = w.bench.fails;
                for (int n = 0; n < 10 && Bench.NextFit(w.bench) >= 0 && w.bench.fails == f0; n++)
                {
                    int nx = Bench.NextFit(w.bench);
                    Cmd(x => x.B(TF.Cmd.Bench).B(5).I(nx).F(0));
                    yield return new WaitForSeconds(0.25f);
                }
                yield return new WaitForSeconds(0.15f);
                if (shots != null) yield return Boot.Shot(shots + "5_bzzzt");
                yield return new WaitForSeconds(0.8f);
                fail = w.bench.fails == f0 + 1 && w.bench.prop == id && Bench.NextFit(w.bench) == 1 && dev.broken;
                // scrap the bad pieces, fit new ones
                for (int i = 1; i < w.bench.pieces.Count; i++) if (w.bench.pieces[i].bad)
                {
                    int k = i;
                    Cmd(x => x.B(TF.Cmd.Bench).B(3).I(k).F(0));
                    yield return new WaitForSeconds(0.3f);
                }
                yield return new WaitForSeconds(0.6f);
                if (shots != null) yield return Boot.Shot(shots + "6_scrapped");
                for (int i = 1; i < w.bench.pieces.Count; i++) if (w.bench.pieces[i].state == Bench.Scrapped)
                {
                    int k = i;
                    Cmd(x => x.B(TF.Cmd.Bench).B(4).I(k).F(0));
                    yield return new WaitForSeconds(0.3f);
                }
                yield return new WaitForSeconds(0.6f);
            }
            for (int n = 0; n < 10 && w.bench.prop == id && Bench.NextFit(w.bench) >= 0; n++)
            {
                int nx = Bench.NextFit(w.bench);
                Cmd(x => x.B(TF.Cmd.Bench).B(5).I(nx).F(0));
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(0.6f);
            if (shots != null) yield return Boot.Shot(shots + "7_fixed");
            tools.EndBench();
            yield return new WaitForSeconds(0.3f);
            bool fixedOk = w.bench.prop < 0 && !dev.broken && dev.v != null && dev.v.GetComponentInChildren<Renderer>().enabled;
            Log("bench: put " + put + " apart " + apart + " hand scrub " + hand + " clean " + clean + " bad " + bad + " failed test " + fail
                + " fixed " + fixedOk + " (was broken " + wasBroken + ", kits " + Meta.I.supplies[1] + ")");
            done(put && apart && hand && clean && fail && fixedOk && (!wasBroken || bad > 0));
        }

        /// <summary>The repair bench on its own: a broken filter, heater, light, air pump (full run with shots for the filter).</summary>
        public static IEnumerator BenchTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            Meta.I.supplies[1] = 5;
            bool all = true;
            var types = new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump };
            for (int i = 0; i < types.Length; i++)
            {
                var eq = ItemDB.Equip(types[i], 1);
                var dev = w.S_SpawnProp(eq.id, PlayerController.I.transform.position + Vector3.up * 1.2f, Quaternion.identity, true, -1, -1,
                    0, 0, -1, 0, NetBoot.LocalId);
                yield return new WaitForSeconds(0.4f);
                bool ok = false;
                yield return BenchRepair(dev, i == 0 ? "rb0" : i == 1 ? "rh0" : null, r => ok = r);
                Log(eq.name + ": " + (ok ? "OK" : "FAIL"));
                all &= ok;
                int did = dev.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(did));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.DropAll));
                yield return new WaitForSeconds(0.3f);
            }
            // a working one gets a service: no bad parts, comes back clean
            {
                var eq = ItemDB.Equip(EquipType.Filter, 2);
                var dev = w.S_SpawnProp(eq.id, PlayerController.I.transform.position + Vector3.up * 1.2f, Quaternion.identity,
                    false, -1, -1, 0, 0, -1, 0, NetBoot.LocalId);
                yield return new WaitForSeconds(0.4f);
                bool ok = false;
                yield return BenchRepair(dev, null, r => ok = r);
                Log("service " + eq.name + ": " + (ok ? "OK" : "FAIL"));
                all &= ok;
            }
            yield return Finish(all ? "BENCH OK" : "BENCH FAIL");
        }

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
                    if (g.v != null) PlayerController.I.LookAtPoint(g.v.Centre);
                    // the crust shot right as the pick lands (chunks flying)
                    bool moment = snail ? tt > 0.35f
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

        /// <summary>The crystal / mineral / shell / coral / rock decor: every new model in the biggest shop tank, seen
        /// from outside and by a tiny diver (de01..de06), and listed in the shop.</summary>
        /// <summary>Gallery of the art baked from Asset Store packs (cars, trees, plants, ship decor): rows with name
        /// labels outside the town, one shot per family (gp01..). Prints PACKS OK with the counts.</summary>
        public static IEnumerator PacksTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            PlayerTools.I.SetTool(ToolId.Hands);
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(false);
            if (HUD.I != null) HUD.I.canvas.enabled = false;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            // a stage high above the town (no hills or houses in the way), lit by the same sun
            var root = new GameObject("PackGallery").transform;
            root.position = new Vector3(0, 400, 0);
            var stage = new MB();
            stage.Box(new Vector3(0, -0.05f, -20), new Vector3(160, 0.1f, 120), Mats.C32("6fc05a"));
            Mats.MakeObj("Stage", stage.ToMesh("stage"), Mats.Vertex, root);
            Transform last = null;
            Log("pack meshes " + PackArt.Count + ", cars " + PackArt.Cars.Count);
            int page = 0;
            IEnumerator Row(string title, List<Mesh> ms, float gap, int perRow, float camH, float camD, int maxRows = 99)
            {
                if (ms.Count == 0) { Log(title + ": none"); yield break; }
                page++;
                if (last != null) Object.Destroy(last.gameObject);
                var pr = new GameObject(title).transform;
                pr.SetParent(root, false);
                last = pr;
                int rows = Mathf.Min(maxRows, (ms.Count + perRow - 1) / perRow);
                var rowGo = new GameObject[rows];
                for (int r = 0; r < rows; r++)
                {
                    rowGo[r] = new GameObject("Row" + r);
                    rowGo[r].transform.SetParent(pr, false);
                    rowGo[r].SetActive(false);
                }
                for (int i = 0; i < ms.Count && i / perRow < rows; i++)
                {
                    int r = i / perRow, c = i % perRow;
                    int n = Mathf.Min(perRow, ms.Count - r * perRow);
                    var pos = new Vector3(((n - 1) * 0.5f - c) * gap, 0, 0);
                    var go = Mats.MakeObj(ms[i].name, ms[i], Mats.Vertex, rowGo[r].transform);
                    go.transform.localPosition = pos;
                    go.transform.localRotation = Quaternion.Euler(0, 200, 0);
                    string label = ms[i].name.Replace("_Spring", "").Replace("_Fall", "");
                    Locations.Label(rowGo[r].transform, label, pos + new Vector3(0, 0.02f, gap * 0.45f), 0,
                        Mathf.Clamp(gap * 0.13f, 0.1f, 0.8f), Color.white);
                }
                for (int r = 0; r < rows; r++)
                {
                    for (int k = 0; k < rows; k++) rowGo[k].SetActive(k == r);
                    var eye = pr.TransformPoint(new Vector3(0, camH, camD));
                    var at = pr.TransformPoint(new Vector3(0, camH * 0.3f, 0));
                    PlayerController.ViewPos = eye;
                    PlayerController.ViewRot = Quaternion.LookRotation(at - eye);
                    PlayerController.ViewOn = true;
                    yield return new WaitForSeconds(0.5f);
                    yield return Boot.Shot("gp" + page.ToString("00") + "_" + title + "_r" + r);
                }
            }
            var carMs = new List<Mesh>();
            foreach (var c in PackArt.Cars) carMs.Add(c.full);
            yield return Row("cars", carMs, 4.6f, 7, 2.6f, 7f);
            yield return Row("trees_spring", PackArt.Family("Tree_", "_Spring"), 6.5f, 8, 3.5f, 12.5f);
            yield return Row("trees_fall", PackArt.Family("Tree_", "_Fall"), 6.5f, 8, 3.5f, 12.5f, 2);
            yield return Row("trunks", PackArt.Family("TreeTrunk_"), 5f, 10, 3f, 12f);
            var bushes = new List<Mesh>(PackArt.Family("Bush_"));
            bushes.AddRange(PackArt.Family("Plant_"));
            bushes.AddRange(PackArt.Family("Log_"));
            bushes.AddRange(PackArt.Family("Stick"));
            yield return Row("bushes_logs", bushes, 2.6f, 10, 1.5f, 6.5f);
            yield return Row("grass", PackArt.Family("Grass_"), 1.0f, 14, 0.8f, 3.6f);
            yield return Row("flowers", PackArt.Family("Flower_"), 0.9f, 12, 0.7f, 2.9f);
            var small = new List<Mesh>(PackArt.Family("Mashroom_"));
            small.AddRange(PackArt.Family("Foliage_"));
            yield return Row("mushrooms_foliage", small, 0.9f, 12, 0.7f, 2.9f);
            yield return Row("ship_decor", PackArt.Family("Ocean_"), 1.2f, 8, 1.6f, 6f);
            PlayerController.ViewOn = false;
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(true);
            if (HUD.I != null) HUD.I.canvas.enabled = true;
            RenderSettings.fog = fog;
            yield return Finish(PackArt.Count > 0 ? "PACKS OK" : "PACKS FAIL (nothing imported)");
        }

        public static IEnumerator DecorTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            var t = WetTank();
            if (t == null) { yield return Finish("DECOR FAIL (no tank)"); yield break; }
            var tv = t.v;
            // -tf_page 1: the ocean decor (Ocean Assets pack models where they are baked)
            bool ocean = Boot.Arg("page", "0") == "1";
            PM[] models = ocean
                ? new[] { PM.ShipWreck, PM.TreasureChest, PM.Anemone, PM.PirateShip, PM.Submarine, PM.SeaMine, PM.SeaBase, PM.OldChest,
                    PM.Rowboat, PM.Buoy, PM.ReefCoral, PM.CoralSprig, PM.SeaGrass }
                : new[] { PM.Geode, PM.CrystalCluster, PM.QuartzSpire, PM.MineralRock, PM.ClamShell, PM.Conch, PM.Scallops, PM.Starfish,
                    PM.TableCoral, PM.TubeCoral, PM.PillarRocks, PM.MossyBoulder, PM.WhaleBones,
                            PM.PlateCoral, PM.FingerCoral, PM.GemNode, PM.CrystalShard, PM.CopperNode, PM.Sandstone, PM.BeastSkull };
            int fromPack = 0;
            foreach (var m in models)
                if (Resources.Load<Mesh>("Pandazole/" + m) != null || Resources.Load<Mesh>("PackArt/Props/" + m) != null)
                    fromPack++;
            Log("models from the packs: " + fromPack + "/" + models.Length);
            int listed = 0, magenta = 0;
            foreach (var m in models)
            {
                foreach (var d in ItemDB.All) if (d.model == m && !d.hidden && (d.cat == ItemCat.Decor || d.cat == ItemCat.Plant))
                {
                    listed++;
                    break;
                }
                var mesh = PropArt.Get(m);
                foreach (var c in mesh.colors32) if (c.r == 255 && c.g == 0 && c.b == 255) { magenta++; break; }
                var b = mesh.bounds;
                Log(m + " bounds " + b.size.ToString("0.000") + " verts " + mesh.vertexCount);
            }
            // hide what's in there and lay the new decor out in three rows
            foreach (Transform c in tv.decorRoot) c.gameObject.SetActive(false);
            var hx = tv.spec.size.x * 0.5f - 0.09f;
            for (int i = 0; i < models.Length; i++)
            {
                int row = i / 7, col = i % 7, n = row < 2 ? 7 : models.Length - 14;
                if (ocean)
                {
                    row = i < 6 ? 0 : 2;
                    col = i < 6 ? i : i - 6;
                    n = i < 6 ? 6 : 7;
                }
                var pv = PropView.Create(models[i], tv.decorRoot, false, false);
                float x = Mathf.Lerp(-hx, hx, n == 1 ? 0.5f : col / (float)(n - 1)) + (row == 1 ? 0.03f : 0f);
                pv.transform.localPosition = new Vector3(x, tv.baseY, (row - 1) * tv.spec.size.z * 0.27f + 0.02f);
                pv.transform.localRotation = Quaternion.Euler(0, -10f + i * 9f, 0);
                pv.transform.localScale = Vector3.one * (ocean ? 0.62f : 0.8f);
            }
            // close-ups from outside through the front glass (free camera)
            var shotsOut = new (Vector3 eye, Vector3 at, string n)[]
            {
                (new Vector3(0, tv.baseY + 0.2f, tv.spec.size.z * 0.5f + 0.75f), new Vector3(0, tv.baseY + 0.05f, 0),
                    (ocean ? "oc" : "de") + "01_front"),
                (new Vector3(-hx * 0.55f, tv.baseY + 0.12f, tv.spec.size.z * 0.5f + 0.1f),
                    new Vector3(-hx * 0.55f, tv.baseY + 0.04f, -0.02f), (ocean ? "oc" : "de") + "02_left"),
                (new Vector3(hx * 0.55f, tv.baseY + 0.12f, tv.spec.size.z * 0.5f + 0.1f), new Vector3(hx * 0.55f, tv.baseY + 0.04f, -0.02f),
                    (ocean ? "oc" : "de") + "03_right"),
            };
            PlayerTools.I.SetTool(ToolId.Hands);
            if (ViewModel.I != null) ViewModel.I.hideModel = true;
            foreach (var v in shotsOut)
            {
                var pe = tv.transform.TransformPoint(v.eye);
                var pa = tv.transform.TransformPoint(v.at);
                PlayerController.ViewPos = pe;
                PlayerController.ViewRot = Quaternion.LookRotation(pa - pe);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot(v.n);
            }
            PlayerController.ViewOn = false;
            if (ViewModel.I != null) ViewModel.I.hideModel = false;
            yield return new WaitForSeconds(0.6f);
            // tiny: see it all from the gravel
            yield return FaceTank(t, 1.2f, -0.05f);
            PlayerTools.I.SetTool(ToolId.Shrink);
            yield return new WaitForSeconds(0.6f);
            In.FakeRMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(1.6f);
            bool dove = w.TinyState(NetBoot.LocalId) == World.TinyTank;
            float gy = tv.baseY + 0.07f;
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(-hx * 0.2f, gy, tv.spec.size.z * 0.42f)),
                tv.transform.TransformPoint(new Vector3(-hx * 0.75f, tv.baseY + 0.04f, -tv.spec.size.z * 0.15f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "04_tiny_left");
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(hx * 0.2f, gy, tv.spec.size.z * 0.42f)),
                tv.transform.TransformPoint(new Vector3(hx * 0.75f, tv.baseY + 0.04f, -tv.spec.size.z * 0.1f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "05_tiny_right");
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(0, tv.baseY + 0.03f, 0.02f)),
                tv.transform.TransformPoint(new Vector3(hx * 0.3f, tv.baseY + 0.12f, -tv.spec.size.z * 0.3f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "06_tiny_up");
            Log("listed " + listed + "/" + models.Length + " placeholder meshes " + magenta + " dove " + dove);
            yield return Finish(listed == models.Length && magenta == 0 && dove ? "DECOR OK" : "DECOR FAIL");
        }

        public static IEnumerator OutlineTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var root = World.I.root;
            Meta.I.tutorialDone = true;
            World.I.S_Meta();
            World.I.Flush();
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            var views = new (Vector3 p, Vector3 t, string n)[]
            {
                (new Vector3(8f, 1.7f, 13.6f), new Vector3(70f, 1.0f, 16.5f), "street"),
                (new Vector3(-31.5f, 1.7f, -2f), new Vector3(-31.5f, 0.4f, 45f), "avenue"),
                (new Vector3(-20f, 7f, 8f), new Vector3(30f, 0f, 30f), "high"),
                (new Vector3(1.5f, 1.6f, 4.0f), new Vector3(-2f, 0.9f, -2.5f), "shop"),
            };
            foreach (var v in views)
            {
                var p = root.TransformPoint(v.p);
                var t = root.TransformPoint(v.t);
                var rot = Quaternion.LookRotation(t - p);
                var right = rot * Vector3.right;
                PlayerController.ViewPos = p;
                PlayerController.ViewRot = rot;
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.0f);
                Time.timeScale = 0f;
                for (int i = 0; i < 6; i++)
                {
                    PlayerController.ViewPos = p + right * (i * 0.004f) + Vector3.up * (i * 0.0015f);
                    for (int f = 0; f < 3; f++) yield return null;
                    yield return Boot.Shot("o_" + v.n + "_" + i);
                }
                Time.timeScale = 1f;
            }
            PlayerController.ViewOn = false;
            yield return Finish("OUTLINE SHOTS DONE");
        }

        public static IEnumerator ShapesTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            Meta.I.tutorialDone = true;
            Meta.I.money = 50000;
            w.S_Meta();
            w.Flush();
            // ---- save round trip + both order formats
            bool io = true;
            for (int sh = 0; sh < TankShape.Count; sh++)
            {
                var s0 = ItemDB.CustomSpec(ItemDB.PackSpec(1.35f, 0.65f, 0.55f, 2, 1, 3, sh), 5);
                var wr = new W();
                World.WriteSpec(wr, s0);
                var back = World.ReadSpec(new R(wr.ToArray()));
                if (back.shape != sh || back.frame != 2 || Mathf.Abs(back.size.x - 1.35f) > 0.01f || Mathf.Abs(back.size.z - 0.55f) > 0.01f)
                    io = false;
            }
            var v1 = ItemDB.CustomSpec(6 | 3 << 5 | 2 << 9 | 1 << 13 | 1 << 16 | 1 << 19, 1); // a first-format order (1.2 x 0.55 x 0.45)
            bool oldOk = Mathf.Abs(v1.size.x - 1.2f) < 0.01f && Mathf.Abs(v1.size.y - 0.55f) < 0.01f && Mathf.Abs(v1.size.z - 0.45f) < 0.01f
                && v1.shape == 0;
            var huge = ItemDB.CustomSpec(ItemDB.PackSpec(5.5f, 2.2f, 2.6f, 0, 1, 0, TankShape.Round), 1);
            bool bigOk = huge.size.x > 5.4f && huge.standHeight + huge.size.y < 3.3f && ItemDB.Litres(huge) > 20000f;
            Log("shapes io " + io + " v1 " + oldOk + " big " + bigOk + " (" + Mathf.RoundToInt(ItemDB.Litres(huge)) + " l, $"
                + ItemDB.CustomPrice(ItemDB.PackSpec(5.5f, 2.2f, 2.6f, 0, 1, 0, TankShape.Round)) + ")");

            // ---- every shape in the shop
            foreach (var id in new List<int>(w.tanks.Keys)) { w.E(Op.TankRemove).I(id); w.Commit(); }
            var made = new List<TankRt>();
            float[] xs = { -5.0f, -2.3f, 0.4f, 3.1f };
            for (int sh = 1; sh < TankShape.Count + 1; sh++)
            {
                int shape = sh % TankShape.Count;
                int k = (sh - 1) % 4;
                float z = sh <= 4 ? -2.6f : 1.2f;
                var spec = ItemDB.CustomSpec(ItemDB.PackSpec(1.05f, 0.55f, 0.42f, (sh * 3) % 7, 1 + sh % 4, 1 + sh % 5, shape), 10 + sh);
                spec.substrate = sh * 3 % FloorArt.Land;
                made.Add(w.S_SpawnTank(spec, new Vector3(xs[k], 0, z), 0, 0.9f, 0.05f, Water.Fresh, 40 + sh, 150, true));
            }
            yield return new WaitForSeconds(1.2f);
            yield return Aerial(root.TransformPoint(new Vector3(-0.9f, 2.9f, 4.6f)), root.TransformPoint(new Vector3(-0.9f, 0.6f, -2.2f)),
                "z01_shapes_shop");
            yield return Aerial(root.TransformPoint(new Vector3(-6.2f, 2.2f, -0.6f)), root.TransformPoint(new Vector3(0.5f, 0.7f, -0.6f)),
                "z02_shapes_side");
            for (int i = 0; i < made.Count; i++)
            {
                var t = made[i].v;
                var c = t.transform.position + Vector3.up * (t.glassBottom + t.spec.size.y * 0.3f);
                var e = TankShape.Extents(t.spec.shape, t.spec.size);
                var stand = t.transform.position + new Vector3(0.5f, 0, 0.95f).normalized * (Mathf.Max(e.x, e.y) + 0.75f);
                yield return LookFrom(stand, c);
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("zs" + i + "_" + TankShape.Names[t.spec.shape].Replace(" ", ""));
            }

            // ---- the bow front: rays, mapping, sponge
            var bow = made[0];
            var tv = bow.v;
            var front = tv.panes[0];
            var apex =
                tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y * 0.5f,
                    TankShape.Extents(TankShape.Bow, tv.spec.size).y));
            var outDir = tv.transform.forward;
            bool hitOut =
                Physics.Raycast(apex + outDir * 0.8f, -outDir, out var ho, 1.5f, 1 << Layers.Glass, QueryTriggerInteraction.Ignore)
                    && ho.collider.GetComponent<DirtSurface>() == front && ho.point.z > apex.z - 0.05f;
            bool hitIn = Physics.Raycast(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + 0.3f, 0)), outDir, out var hi, 1.5f,
                1 << Layers.Glass, QueryTriggerInteraction.Ignore) && hi.collider.GetComponent<DirtSurface>() == front;
            float midX = front.ToLocal(apex).x;
            var corner = tv.transform.TransformPoint(new Vector3(tv.spec.size.x * 0.5f, tv.glassBottom + 0.2f, tv.spec.size.z * 0.5f));
            float endX = front.ToLocal(corner).x;
            bool mapOk = Mathf.Abs(midX) < 0.03f && Mathf.Abs(endX - front.size.x * 0.5f) < 0.04f && front.size.x > tv.spec.size.x + 0.01f;
            var nrm = TankView.GlassOutward(front,
                tv.transform.TransformPoint(new Vector3(tv.spec.size.x * 0.4f, tv.glassBottom + 0.3f, 0.3f)));
            Log("bow rays out " + hitOut + " in " + hitIn + " map mid " + midX.ToString("F3") + " end " + endX.ToString("F3") + "/"
                + (front.size.x * 0.5f).ToString("F3") + " normal " + nrm);
            float c0 = front.LayerClean01(1);
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(0.1f, 0, tv.spec.size.z * 0.5f + 1.0f)), apex);
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.4f);
            In.FakeLMB = true;
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                float x = Mathf.Sin(t * 5f) * 0.4f;
                var p = tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + tv.spec.size.y * (0.45f + 0.2f * Mathf.Sin(t * 1.7f)),
                    tv.spec.size.z * 0.5f + 0.18f * (1f - x * x / 0.3f)));
                PlayerController.I.LookAtPoint(p);
                yield return null;
            }
            yield return Boot.Shot("z03_bow_sponge");
            In.FakeLMB = false;
            float c1 = front.LayerClean01(1);
            bool sponged = c1 > c0 + 0.02f;
            Log("bow sponge outer layer " + c0.ToString("F3") + " -> " + c1.ToString("F3"));
            PlayerTools.I.SetTool(ToolId.Hands);

            // ---- the rock wall backdrop: real rocks inside, fish kept clear, no hidden algae behind them
            foreach (var m in made) { w.E(Op.TankRemove).I(m.id); w.Commit(); }
            var rspec = ItemDB.CustomSpec(ItemDB.PackSpec(1.5f, 0.7f, 0.6f, 1, 1, 2, TankShape.Rect), 77);
            var rock = w.S_SpawnTank(rspec, new Vector3(-1.5f, 0, -2.4f), 0, 0.9f, 0.05f, Water.Fresh, 91, 160, true);
            var rspec2 = ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.65f, 0.5f, 3, 2, 2, TankShape.Round), 78);
            var rock2 = w.S_SpawnTank(rspec2, new Vector3(1.6f, 0, -2.2f), 0, 0.9f, 0.02f, Water.Fresh, 92, 0, true);
            yield return new WaitForSeconds(1.2f);
            var rv = rock.v;
            bool rockOk = rv.RockWall && rv.backInset > 0.03f && rv.SwimBoundsLocal.min.z > -rv.spec.size.z * 0.5f + rv.backInset * 0.9f
                && rv.panes[1].layerInit[0] == 0 && rv.panes[0].layerInit[0] > 0 && rock2.v.RockWall;
            Log("rock wall: built " + rv.RockWall + " inset " + rv.backInset.ToString("F3") + " swim z "
                + rv.SwimBoundsLocal.min.z.ToString("F3") + " back algae " + rv.panes[1].layerInit[0] + " front algae "
                + rv.panes[0].layerInit[0] + " round " + rock2.v.RockWall);
            var rc = rv.transform.TransformPoint(new Vector3(0, rv.glassBottom + rv.spec.size.y * 0.42f, -0.1f));
            yield return LookFrom(rv.transform.TransformPoint(new Vector3(0.35f, 0, rv.spec.size.z * 0.5f + 1.15f)), rc);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("z07_rockwall");
            {
                // eye level, straight through clean glass
                var eye = rv.transform.TransformPoint(new Vector3(0.25f, 0, rv.spec.size.z * 0.5f + 0.6f));
                var tgt = rv.transform.TransformPoint(new Vector3(0f, rv.glassBottom + rv.spec.size.y * 0.4f, -rv.spec.size.z * 0.5f));
                PlayerController.ViewPos = eye + Vector3.up * (rv.glassBottom + rv.spec.size.y * 0.55f);
                PlayerController.ViewRot = Quaternion.LookRotation(tgt - PlayerController.ViewPos);
                PlayerController.ViewOn = true;
                foreach (var pn in rv.panes) { pn.ClearLayer(0); pn.ClearLayer(1); }
                yield return new WaitForSeconds(0.6f);
                yield return Boot.Shot("z07c_rockwall_eye");
                PlayerController.ViewOn = false;
            }
            yield return LookFrom(rv.transform.TransformPoint(new Vector3(-rv.spec.size.x * 0.5f - 0.9f, 0, 0.5f)), rc);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("z08_rockwall_side");
            var r2c = rock2.v.transform.TransformPoint(new Vector3(0, rock2.v.glassBottom + 0.25f, -0.1f));
            yield return LookFrom(rock2.v.transform.TransformPoint(new Vector3(-0.2f, 0, 1.25f)), r2c);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("z09_rockwall_round");

            // ---- the designer at Glass Act
            var counter = root.TransformPoint(w.info.tankCounter);
            yield return LookFrom(counter + root.TransformDirection(Vector3.right) * 1.5f, counter + Vector3.up * 1.1f);
            TankBuilderUI.Open();
            yield return new WaitForSeconds(0.3f);
            TankBuilderUI.TestSet(1.6f, 0.7f, 0.9f, 3, 3, 5, TankShape.Hex);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z04_designer_hex");
            TankBuilderUI.TestSet(1.2f, 1.1f, 1.2f, 5, 4, 3, TankShape.Round);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z05_designer_round");
            TankBuilderUI.TestSet(5.5f, 2.2f, 2.6f, 2, 1, 1, TankShape.Capsule);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z06_designer_huge");
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.3f);

            bool ok = io && oldOk && bigOk && hitOut && hitIn && mapOk && sponged && rockOk;
            Log(ok ? "SHAPES OK"
                : "SHAPES FAIL io " + io + " v1 " + oldOk + " big " + bigOk + " out " + hitOut + " in " + hitIn + " map " + mapOk
                    + " sponge " + sponged + " rock " + rockOk);
            Application.Quit();
        }

        public static IEnumerator TownTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            var info = w.info;
            Meta.I.tutorialDone = true;
            Meta.I.xp = Meta.LevelXp[4];
            Meta.I.money = 50000;
            w.S_Meta();
            w.Flush();
            yield return new WaitForSeconds(0.4f);
            bool ok = info.town && VanDrive.I != null && TownView.I != null;
            Log("town built: " + info.town + " slots " + info.storeSlots.Count + " keepers " + info.keepers.Count + " roads "
                + (info.roads != null ? info.roads.edges.Count : 0) + " lots " + Locations.Lots.Count + " level " + Meta.I.Level);
            // ---- overview shots
            yield return Aerial(root.TransformPoint(new Vector3(-14f, 16f, 40f)), root.TransformPoint(new Vector3(8f, 0, 8f)),
                "t01_town_over_shop");
            yield return Aerial(root.TransformPoint(new Vector3(30f, 9f, 26f)), root.TransformPoint(new Vector3(70f, 0, 6f)),
                "t02_street_east");
            yield return LookFrom(root.TransformPoint(new Vector3(3f, 0.05f, 21.2f)), root.TransformPoint(new Vector3(0f, 1.6f, 34f)));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("t03_park");

            // ---- the van: get in, drive, steer
            yield return BoardVan();
            bool seated = VanDrive.Driving && w.vanSeat[0] == NetBoot.LocalId;
            Log("boarded the van: driving " + VanDrive.Driving + " server seat0 " + w.vanSeat[0]);
            // the furthest it got (a car in the way may push the end of the drive around)
            var start = VanDrive.I.Pos;
            float farZ = -999f, farM = 0;
            void Track()
            {
                var vp = root.InverseTransformPoint(VanDrive.I.Pos);
                farZ = Mathf.Max(farZ, vp.z);
                farM = Mathf.Max(farM, Vector3.Distance(start, VanDrive.I.Pos));
            }
            In.FakeMove = new Vector2(0, 1f);
            for (int k = 0; k < 3; k++)
            {
                yield return new WaitForSeconds(0.3f);
                Log("  t" + k + " van " + root.InverseTransformPoint(VanDrive.I.Pos) + " spd " + VanDrive.I.TestSpeed.ToString("F1")
                    + " hit " + VanDrive.LastHit + " blocked " + In.Blocked + " seated " + VanDrive.Driving);
            }
            In.FakeMove = new Vector2(-0.8f, 1f);
            for (int k = 0; k < 6; k++)
            {
                yield return new WaitForSeconds(0.3f);
                Track();
                Log("  s" + k + " van " + root.InverseTransformPoint(VanDrive.I.Pos) + " spd " + VanDrive.I.TestSpeed.ToString("F1")
                    + " hit " + VanDrive.LastHit);
            }
            In.FakeMove = new Vector2(0.15f, 1f);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("t04_driving");
            In.FakeMove = new Vector2(0, 1f);
            Track();
            yield return new WaitForSeconds(1.0f);
            Track();
            In.FakeMove = new Vector2(0, -1f);
            yield return new WaitForSeconds(1.2f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.8f);
            var vEnd = root.InverseTransformPoint(VanDrive.I.Pos);
            float moved = Vector3.Distance(start, VanDrive.I.Pos);
            Log("van last hit: " + VanDrive.LastHit);
            Log("drove " + moved.ToString("F1") + " m to " + vEnd + ", speed now " + VanDrive.I.TestSpeed.ToString("F1")
                + ", server van at " + w.vanPos);
            Cmd(x => x.B(TF.Cmd.VanHonk));
            yield return new WaitForSeconds(0.3f);
            bool drove = seated && farM > 8f && farZ > Locations.StreetZ - Locations.StreetHalf - 1f; // (traffic may get in the way)
            // ---- a car clipped into the trailer must not trap the van (it may drive out, just not deeper in)
            bool unstuck = false;
            {
                VanDrive.I.TestPlace(root.TransformPoint(new Vector3(22f, 0, Locations.StreetZ - Locations.LaneOff)),
                    root.eulerAngles.y + 90f);
                yield return new WaitForSeconds(0.3f);
                var clip = new GameObject("TestClipCar");
                clip.transform.position = VanDrive.I.TrailerPoint(0.3f) + Vector3.up * 0.75f
                    + root.TransformDirection(Vector3.forward) * 0.9f;
                clip.transform.rotation = root.rotation * Quaternion.Euler(0, 25, 0);
                var cb = clip.AddComponent<BoxCollider>();
                cb.size = new Vector3(1.8f, 1.5f, 4.2f);
                yield return new WaitForSeconds(0.2f);
                var p0 = VanDrive.I.Pos;
                In.FakeMove = new Vector2(0.2f, 1f);
                yield return new WaitForSeconds(1.6f);
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(0.6f);
                float out1 = Vector3.Distance(p0, VanDrive.I.Pos);
                // and backing straight into a wall right behind the trailer stays blocked
                clip.transform.position = VanDrive.I.TrailerPoint(-1.7f) + Vector3.up * 0.75f;
                clip.transform.rotation = root.rotation * Quaternion.Euler(0, 90f, 0);
                yield return new WaitForSeconds(0.2f);
                var p1 = VanDrive.I.Pos;
                In.FakeMove = new Vector2(0, -1f);
                yield return new WaitForSeconds(1.0f);
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(0.4f);
                float back = Vector3.Distance(p1, VanDrive.I.Pos);
                Object.Destroy(clip);
                unstuck = out1 > 3f && back < 1.2f;
                Log("clipped trailer: drove out " + out1.ToString("F1") + " m, reversed into the car " + back.ToString("F2") + " m (hit "
                    + VanDrive.LastHit + ")");
                drove &= unstuck;
            }
            // park at the fish store and hop out
            yield return DriveTo(root.TransformPoint(new Vector3(46f, 0, 14.75f)), 90f);
            bool hopped = !VanDrive.Seated && w.vanSeat[0] == World.NoOne;
            Log("hopped out at Reef & Ripple: seated " + VanDrive.Seated + " server seat0 " + w.vanSeat[0] + " van " + w.vanPos);
            yield return Aerial(root.TransformPoint(new Vector3(40f, 4.5f, 22f)), root.TransformPoint(new Vector3(46f, 1.5f, 6f)),
                "t05_van_at_fishstore");

            // ---- Reef & Ripple: two fish into one bag, then decor
            int fslot = StoreSlot(x => x.fish >= 0 && World.StoreFishOk(FishDB.Get(x.fish)));
            bool fishOk = false;
            if (fslot >= 0)
            {
                yield return FaceSlot(fslot, 1.6f);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("t06_fishstore_tanks");
                int m0 = Meta.I.money;
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(fslot));
                yield return new WaitForSeconds(0.4f);
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(fslot));
                yield return new WaitForSeconds(0.4f);
                var bag = w.HeldBy(NetBoot.LocalId);
                int sp = info.storeSlots[fslot].fish;
                fishOk = bag != null && bag.def.model == PM.FishBag && bag.content == sp && bag.count == 2
                    && Meta.I.money == m0 - 2 * World.StorePrice(FishDB.Get(sp).price);
                Log("fish store: bag " + (bag != null ? bag.def.name + " x" + bag.count + " of " + FishDB.Get(bag.content).name : "none")
                    + " money " + m0 + " -> " + Meta.I.money + " ok " + fishOk);
            }
            yield return LookFrom(root.TransformPoint(new Vector3(48.5f, 0.05f, 2.6f)), root.TransformPoint(new Vector3(43f, 0.9f, -1f)));
            yield return Boot.Shot("t07_fishstore_inside");
            // stash the bag in the van
            yield return LookFrom(w.vanPos + Quaternion.Euler(0, w.vanYaw, 0) * new Vector3(-2.3f, 0, 0), w.vanPos + Vector3.up);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(0.4f);
            int dslot = StoreSlot(x => x.item >= 0 && ItemDB.Get(x.item).cat == ItemCat.Decor && ItemDB.Get(x.item).rep <= Meta.I.Level);
            bool decorOk = false;
            if (dslot >= 0)
            {
                yield return FaceSlot(dslot, 1.3f);
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(dslot));
                yield return new WaitForSeconds(0.4f);
                var held = w.HeldBy(NetBoot.LocalId);
                decorOk = held != null && held.def.id == info.storeSlots[dslot].item;
                Log("bought decor in store: " + (held != null ? held.def.name : "nothing") + " ok " + decorOk);
                yield return LookFrom(w.vanPos + Quaternion.Euler(0, w.vanYaw, 0) * new Vector3(-2.3f, 0, 0), w.vanPos + Vector3.up);
                Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
                yield return new WaitForSeconds(0.4f);
            }
            Log("van cargo after the fish store: " + w.vanCargoCount);

            // ---- Sparky's Spares: a tool, spare parts, the repair desk
            int tslot =
                StoreSlot(x => x.item >= 0 && ItemDB.Get(x.item).cat == ItemCat.Tool && ItemDB.Get(x.item).rep <= Meta.I.Level
                    && !Meta.I.upgrades.Contains(x.item));
            int pslot = StoreSlot(x => x.item == ItemDB.SpareParts);
            bool toolOk = false, partsOk = false, repairOk = false;
            if (tslot >= 0)
            {
                yield return FaceSlot(tslot, 1.3f);
                yield return Boot.Shot("t08_electro_tools");
                int tid = info.storeSlots[tslot].item;
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(tslot));
                yield return new WaitForSeconds(0.4f);
                toolOk = Meta.I.upgrades.Contains(tid);
            }
            if (pslot >= 0)
            {
                int p0 = Meta.I.supplies[1];
                yield return FaceSlot(pslot, 1.3f);
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(pslot));
                yield return new WaitForSeconds(0.4f);
                partsOk = Meta.I.supplies[1] == p0 + 1;
            }
            var eq = ItemDB.Equip(EquipType.Filter, 1);
            var desk = root.TransformPoint(info.repairDesk);
            yield return LookFrom(desk + root.TransformDirection(Vector3.back) * 1.4f, desk + Vector3.up * 1f);
            var broken = w.S_SpawnProp(eq.id, PlayerController.I.transform.position + Vector3.up * 1.2f, Quaternion.identity, true, -1, -1,
                0, 0, -1, 0, NetBoot.LocalId);
            yield return new WaitForSeconds(0.3f);
            int mr = Meta.I.money, kr = Meta.I.supplies[1];
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.RepairDesk).I(0));
            yield return new WaitForSeconds(0.4f);
            // the counter only sells kits now: the repair itself happens at the shop's bench
            repairOk = broken != null && broken.broken && Meta.I.money == mr - World.KitPrice && Meta.I.supplies[1] == kr + 1;
            Log("electro store: tool " + toolOk + " parts " + partsOk + " kit counter " + repairOk + " (money " + mr + " -> " + Meta.I.money
                + ")");
            yield return Boot.Shot("t09_repair_desk");
            if (broken != null) { Cmd(x => x.B(TF.Cmd.DropAll)); yield return new WaitForSeconds(0.3f); }

            // ---- Glass Act: design and order a custom tank
            var counter = root.TransformPoint(info.tankCounter);
            yield return LookFrom(counter + root.TransformDirection(Vector3.right) * 1.5f, counter + Vector3.up * 1.1f);
            yield return Boot.Shot("t10_glassact");
            TankBuilderUI.Open();
            yield return new WaitForSeconds(0.3f);
            TankBuilderUI.TestSet(1.5f, 0.65f, 0.55f, 3, 3, 4, TankShape.Bow);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("t11_tank_designer");
            int packed = TankBuilderUI.Packed, mo = Meta.I.money;
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.CustomOrder).I(packed));
            yield return new WaitForSeconds(0.6f);
            bool ordered = Meta.I.orderSpec == packed && Meta.I.money == mo - Meta.I.Price(ItemDB.CustomPrice(packed));
            Log("custom order " + ItemDB.CustomName(packed) + ": ordered " + ordered + " left " + Meta.I.orderLeft.ToString("F0")
                + " s, money " + mo + " -> " + Meta.I.money);
            yield return new WaitForSeconds(3f);
            yield return Aerial(root.TransformPoint(info.buildBay + new Vector3(-3.5f, 2.6f, 6f)),
                root.TransformPoint(info.buildBay + new Vector3(0, 0.6f, 0)), "t12_build_bay");
            Meta.I.orderLeft = 0.5f;
            yield return new WaitForSeconds(1.2f);
            var crate = FindProp(p => p.def.id == ItemDB.CustomTank);
            bool built = crate != null && crate.content == packed && Meta.I.orderSpec == -1;
            Log("custom tank built: " + built + (crate != null ? " at " + crate.T.position : ""));
            if (crate != null)
            {
                int cid = crate.id;
                yield return LookFrom(crate.T.position + root.TransformDirection(Vector3.left) * 1.4f, crate.T.position);
                Cmd(x => x.B(TF.Cmd.Hold).I(cid));
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("t13_holding_custom_tank");
                yield return LookFrom(w.vanPos + Quaternion.Euler(0, w.vanYaw, 0) * new Vector3(-2.3f, 0, 0), w.vanPos + Vector3.up);
                Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
                yield return new WaitForSeconds(0.4f);
            }
            int cargo = w.vanCargoCount;
            Log("van cargo before driving home: " + cargo);

            // ---- drive home: the van unloads at the shop
            int padBefore = 0;
            var pad = root.TransformPoint(info.deliveryPos);
            foreach (var p in w.props.Values) if (p.holder == World.NoOne && Vector3.Distance(p.T.position, pad) < 2.5f) padBefore++;
            yield return BoardVan();
            yield return DriveTo(w.VanHome, info.vanHomeYaw);
            yield return new WaitForSeconds(0.5f);
            int padAfter = 0;
            foreach (var p in w.props.Values) if (p.holder == World.NoOne && Vector3.Distance(p.T.position, pad) < 2.5f) padAfter++;
            bool unloaded = cargo >= 3 && w.vanCargoCount == 0 && padAfter - padBefore == cargo;
            Log("unloaded at home: pad " + padBefore + " -> " + padAfter + " cargo " + w.vanCargoCount + " ok " + unloaded);
            // ---- open the custom tank on the shop floor
            var box = FindProp(p => p.def.id == ItemDB.CustomTank);
            bool setUp = false;
            if (box != null)
            {
                int bxid = box.id, tanks0 = w.tanks.Count;
                var spot = root.TransformPoint(new Vector3(1.5f, 0.05f, 1.2f));
                Cmd(x => x.B(TF.Cmd.Hold).I(bxid));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Place).I(bxid).V(spot).Q(Quaternion.identity).I(-1));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Open).I(bxid).F(0));
                yield return new WaitForSeconds(0.8f);
                var want = ItemDB.CustomSpec(packed, 1).size;
                foreach (var t in w.tanks.Values) if ((t.v.spec.size - want).sqrMagnitude < 0.0001f) setUp = true;
                Log("custom tank set up: tanks " + tanks0 + " -> " + w.tanks.Count + " match " + setUp);
                yield return LookFrom(root.TransformPoint(new Vector3(1.5f, 0.05f, 4.2f)),
                    root.TransformPoint(new Vector3(1.5f, 0.9f, 1.2f)));
                yield return Boot.Shot("t14_custom_tank_home");
            }
            // ---- street life
            yield return LookFrom(root.TransformPoint(new Vector3(14f, 0.05f, 11.9f)), root.TransformPoint(new Vector3(44f, 1.0f, 15.5f)));
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("t15_street_life");
            yield return Aerial(root.TransformPoint(new Vector3(-90f, 11f, 14f)), root.TransformPoint(new Vector3(-86f, 5.5f, 30f)),
                "t16_electro_front");
            // ---- the street grid: an overview, a crossing with lights, the roundabout, the bends of the ring road
            yield return Aerial(root.TransformPoint(new Vector3(35f, 105f, -70f)), root.TransformPoint(new Vector3(35f, 0, 22f)),
                "t17_city_overview");
            yield return Aerial(root.TransformPoint(new Vector3(-30f, 12f, -2f)), root.TransformPoint(new Vector3(-30f, 1f, 16.5f)),
                "t18_crossing_lights");
            yield return Aerial(root.TransformPoint(new Vector3(80f, 17f, -8f)), root.TransformPoint(new Vector3(80f, 0, 16.5f)),
                "t19_roundabout");
            yield return Aerial(root.TransformPoint(new Vector3(150f, 20f, -30f)), root.TransformPoint(new Vector3(186f, 0, -4f)),
                "t20_s_bend");
            yield return Aerial(root.TransformPoint(new Vector3(-3f, 34f, 118f)), root.TransformPoint(new Vector3(-3f, 6f, 88f)),
                "t21_park_bend");
            yield return LookFrom(root.TransformPoint(new Vector3(-36f, 0.05f, 9.6f)), root.TransformPoint(new Vector3(-30f, 2.5f, 16.5f)));
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot("t22_corner_view");
            int cars = TownView.I != null ? TownView.I.CarCount : 0;
            bool traffic = cars >= 15 && TownView.TurnsDone >= 10 && TownView.MaxOverlaps == 0;
            Log("traffic: " + cars + " cars, " + TownView.TurnsDone + " turns through junctions so far, most cars overlapping at once "
                + TownView.MaxOverlaps + ", jam respawns " + TownView.Respawns);
            ok &= traffic;
            // ---- save + reload keeps the order fields
            ok &= drove && hopped && fishOk && decorOk && toolOk && partsOk && repairOk && ordered && built && unloaded && setUp;
            yield return Finish(ok ? "TOWN OK"
                : "TOWN FAIL (drove " + drove + " hopped " + hopped + " fish " + fishOk + " decor " + decorOk + " tool " + toolOk
                    + " parts " + partsOk + " repair " + repairOk + " ordered " + ordered + " built " + built + " unloaded " + unloaded
                    + " setup " + setUp + " traffic " + traffic + ")");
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

        /// <summary>Getting caught stealing: net fish at a job, stand in front of the watching client and pocket them.
        /// Expect a fine, an XP loss, the fish back in the bucket and nothing in the pocket.</summary>
        public static IEnumerator Caught()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.money = 2000;
            Meta.I.xp = 300;
            World.I.S_Meta();
            World.I.Flush();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt == null) { yield return Finish("CAUGHT FAIL (no tank at the job)"); yield break; }
            yield return FaceTank(jt, 1.0f, 0.0f);
            PlayerTools.I.SetTool(ToolId.Net);
            for (int i = 0; i < 4 && World.I.CountFish(FC.Net, (int)NetBoot.LocalId) < 2; i++)
            {
                FishRt target = null;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == jt.id) { target = f; break; }
                if (target == null) break;
                var cam = PlayerController.Cam.transform;
                var hp = target.v.transform.position;
                int jid = jt.id;
                Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(jid).V(hp));
                yield return new WaitForSeconds(0.35f);
            }
            int inNet = World.I.CountFish(FC.Net, (int)NetBoot.LocalId);
            var cust = World.I.CustomerNpc;
            if (inNet == 0 || cust == null)
            {
                yield return Finish("CAUGHT FAIL (net " + inNet + ", customer " + (cust != null) + ")");
                yield break;
            }
            // walk right up to the client, in plain view
            World.I.TestCustomerWatch(30f);
            var cpos = cust.transform.position;
            var fwd = cust.transform.forward;
            fwd.y = 0;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            var stand = cpos + fwd * 2.2f;
            if (Physics.Raycast(stand + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                stand.y = hit.point.y + 0.02f;
            yield return LookFrom(stand, cpos + Vector3.up * 1.5f);
            yield return new WaitForSeconds(0.5f);
            int caught0 = Meta.I.timesCaught, money0 = Meta.I.money, xp0 = Meta.I.xp, stolen0 = Meta.I.fishStolen;
            Cmd(w => w.B(TF.Cmd.NetPocket));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("w01_caught");
            int pocket = World.I.CountFish(FC.Pocket, (int)NetBoot.LocalId), netLeft = World.I.CountFish(FC.Net, (int)NetBoot.LocalId);
            bool ok = Meta.I.timesCaught == caught0 + 1 && Meta.I.money < money0 && Meta.I.xp < xp0 && pocket == 0 && netLeft == 0
                && Meta.I.fishStolen == stolen0;
            Log("caught " + (Meta.I.timesCaught - caught0) + " money " + money0 + " -> " + Meta.I.money + " xp " + xp0 + " -> " + Meta.I.xp
                + " pocket " + pocket + " net " + netLeft + " (had " + inNet + ")");
            yield return Finish(ok ? "CAUGHT OK" : "CAUGHT FAIL");
        }

        /// <summary>Water: the bucket starts empty and refuses fish, scoops water from a tank, takes fish, thrown it spills
        /// (puddle + flopping fish); a thrown fish bag bursts; an overfilled tank runs over onto the floor; the mop dries
        /// it all (wa01..wa05). Prints WATER OK / FAIL.</summary>
        public static IEnumerator WaterTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.money = 2000;
            Meta.I.xp = 300;
            World.I.S_Meta();
            World.I.Flush();
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            var bucket = FindProp(p => p.def.model == PM.Bucket);
            if (jt == null || bucket == null)
            {
                yield return Finish("WATER FAIL (setup: tank " + (jt != null) + ", bucket " + (bucket != null) + ")");
                yield break;
            }
            int bid = bucket.id, tid = jt.id;
            var me = NetBoot.LocalId;
            bool fail = false;
            void Check(bool ok, string what)
            {
                Log((ok ? "ok   " : "FAIL ") + what);
                if (!ok) fail = true;
            }

            // ---- 1. the bucket starts empty: netted fish are refused
            Check(World.BucketPct(bucket) == 0, "bucket starts empty (" + World.BucketPct(bucket) + "%)");
            yield return FaceTank(jt, 1.0f, 0f);
            PlayerTools.I.SetTool(ToolId.Net);
            for (int i = 0; i < 6 && World.I.CountFish(FC.Net, (int)me) < 2; i++)
            {
                FishRt target = null;
                foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tid) { target = f; break; }
                if (target == null) break;
                var cam = PlayerController.Cam.transform;
                var hp = target.v.transform.position;
                Cmd(w => w.B(TF.Cmd.NetSwing).V(cam.position).V((hp - cam.position).normalized).I(tid).V(hp));
                yield return new WaitForSeconds(0.35f);
            }
            int netted = World.I.CountFish(FC.Net, (int)me);
            Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
            yield return new WaitForSeconds(0.4f);
            Check(netted > 0 && World.I.CountFish(FC.Bucket, bid) == 0 && World.I.CountFish(FC.Net, (int)me) == netted,
                "empty bucket refuses the " + netted + " netted fish");

            // ---- 2. scoop water out of the tank
            PlayerTools.I.SetTool(ToolId.Hands);
            Cmd(w => w.B(TF.Cmd.Hold).I(bid));
            yield return new WaitForSeconds(0.4f);
            float lvl0 = jt.level;
            Cmd(w => w.B(TF.Cmd.Bucket).B(0).I(bid).I(tid));
            yield return new WaitForSeconds(0.5f);
            Check(World.BucketPct(bucket) >= 60 && jt.level < lvl0,
                "scooped: bucket " + World.BucketPct(bucket) + "%, tank " + lvl0.ToString("0.000") + " -> " + jt.level.ToString("0.000"));
            yield return Boot.Shot("wa01_scooped");
            // put it down by the tank and release the fish into it
            var down = bucket.T.position;
            down.y = World.I.root.position.y + 0.02f;
            Cmd(w => w.B(TF.Cmd.Place).I(bid).V(down).Q(Quaternion.identity).I(-1));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(bid).V(bucket.T.position));
            yield return new WaitForSeconds(0.4f);
            int inB = World.I.CountFish(FC.Bucket, bid);
            Check(inB == netted, "fish in the bucket: " + inB);
            yield return LookFrom(bucket.T.position + PlayerController.Cam.transform.right * 0.9f
                - PlayerController.Cam.transform.forward * 0.3f, bucket.T.position + Vector3.up * 0.2f);
            yield return Boot.Shot("wa02_fish_bucket");

            // ---- 3. throw the bucket away from the tank: water on the floor, fish flopping
            yield return FaceTank(jt, 1.0f, 0f);
            Cmd(w => w.B(TF.Cmd.Hold).I(bid));
            yield return new WaitForSeconds(0.4f);
            var camT = PlayerController.Cam.transform;
            var awayDir = -Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
            yield return LookFrom(PlayerController.I.transform.position, PlayerController.I.transform.position + awayDir * 3f);
            camT = PlayerController.Cam.transform;
            int floor0 = World.I.CountFish(FC.Floor, 0);
            var from = camT.position + camT.forward * 0.5f;
            Cmd(w => w.B(TF.Cmd.Throw).I(bid).V(from).V(camT.forward * 3.5f + Vector3.up * 1.5f));
            float tt = 0;
            while (tt < 3f && (bucket.flying || World.I.puddles.Count == 0))
            {
                tt += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            int flopping = World.I.CountFish(FC.Floor, 0) - floor0;
            Check(World.BucketPct(bucket) == 0 && World.I.puddles.Count > 0 && flopping == inB,
                "thrown bucket: " + World.BucketPct(bucket) + "% left, " + World.I.puddles.Count + " puddle(s), " + flopping
                    + " fish on the floor");
            yield return Boot.Shot("wa03_spill");

            // ---- 4. a fish bag thrown at the floor bursts
            int sp = -1;
            foreach (var f in World.I.fish.Values) if (f.c == FC.Floor) { sp = f.a.sp.id; break; }
            if (sp < 0) sp = 0;
            var bag = World.I.S_SpawnProp(ItemDB.FishBag, from, Quaternion.identity, false, -1, -1, 0, 0, sp, 2, me);
            World.I.Flush();
            yield return new WaitForSeconds(0.3f);
            int floor1 = World.I.CountFish(FC.Floor, 0), bagId = bag != null ? bag.id : -1;
            if (bagId >= 0) Cmd(w => w.B(TF.Cmd.Throw).I(bagId).V(from).V(camT.forward * 3f + Vector3.up * 1.2f));
            tt = 0;
            while (tt < 3f && World.I.props.ContainsKey(bagId)) { tt += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.4f);
            Check(bagId >= 0 && !World.I.props.ContainsKey(bagId) && World.I.CountFish(FC.Floor, 0) - floor1 == 2,
                "fish bag burst: " + (World.I.CountFish(FC.Floor, 0) - floor1) + " more fish on the floor");

            // ---- 5. overfill the tank with the trailer hose: it runs over onto the floor
            int idx = jt.type == Water.Salt ? 1 : 0;
            yield return GrabHose(idx);
            float wet0 = World.I.WetLitres();
            for (int i = 0; i < 14; i++)
            {
                Cmd(w => w.B(TF.Cmd.Water).I(tid).F(0.2f).B((byte)(idx == 1 ? Water.Salt : Water.Fresh)));
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(0.4f);
            Check(jt.level >= 0.999f && World.I.WetLitres() > wet0 + 1f,
                "overfilled tank: level " + jt.level.ToString("0.00") + ", wet floor " + wet0.ToString("0.0") + " -> "
                    + World.I.WetLitres().ToString("0.0") + " L");
            Cmd(w => w.B(TF.Cmd.HoseDrop).B((byte)idx));
            yield return new WaitForSeconds(0.4f);
            yield return FaceTank(jt, 1.4f, -0.5f);
            yield return Boot.Shot("wa04_overflow");
            Check(PlayerTools.I.Available().Contains(ToolId.Mop), "the mop is in the hotbar while the floor is wet");

            // ---- 6. mop it all up
            var ids = new System.Collections.Generic.List<int>(World.I.puddles.Keys);
            foreach (var pid in ids)
            {
                if (!World.I.puddles.TryGetValue(pid, out var pu)) continue;
                var wp = World.I.root.TransformPoint(pu.pos);
                var stand = wp + Vector3.ProjectOnPlane(Random.onUnitSphere, Vector3.up).normalized * 1.2f;
                stand.y = World.I.root.position.y;
                if (Physics.Raycast(stand + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                    stand.y = hit.point.y + 0.02f;
                yield return LookFrom(stand, wp);
                for (int k = 0; k < 400 && World.I.puddles.ContainsKey(pid); k++)
                {
                    int id = pid;
                    Cmd(w => w.B(TF.Cmd.Mop).I(id).F(0.6f));
                    yield return new WaitForSeconds(0.03f);
                }
            }
            yield return new WaitForSeconds(0.5f);
            Check(World.I.puddles.Count == 0, "mopped: " + World.I.puddles.Count + " puddle(s) left");
            yield return new WaitForSeconds(0.3f);
            Check(!PlayerTools.I.Available().Contains(ToolId.Mop), "the mop goes away once the floor is dry");
            yield return Boot.Shot("wa05_dry");
            yield return Finish(fail ? "WATER FAIL" : "WATER OK");
        }

        /// <summary>LAN host that drives to a job and quits mid-job (Tools/hostquit.sh, with -tf_test joinquit).</summary>
        public static IEnumerator HostQuit()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("players " + NetPlayer.All.Count);
            yield return new WaitForSeconds(2f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(6f);
            Log("host at job " + World.I.locId + ", quitting mid-job");
            Session.Leave(false);
            yield return new WaitForSeconds(4f);
            Application.Quit();
        }

        /// <summary>LAN client: joins, follows the host to the job, and must land on the title screen with a message
        /// when the host quits. Prints HOSTQUIT OK / FAIL.</summary>
        public static IEnumerator JoinQuit()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(float.Parse(Boot.Arg("joindelay", "6"), System.Globalization.CultureInfo.InvariantCulture));
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log("client joined, loc " + (World.I != null ? World.I.locId : -1));
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 30) { t += Time.deltaTime; yield return null; }
            Log("client at job " + (World.I != null ? World.I.locId : -1) + ", waiting for the host to leave");
            t = 0;
            while (World.I != null && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("x01_host_left");
            bool inWorld = World.I != null || NetPlayer.Local != null || HUD.I != null;
            string screen = Menus.ScreenName, msg = Menus.ErrorText;
            Log("after host quit: world " + inWorld + " screen " + screen + " message '" + msg + "' after " + t.ToString("0.0") + " s");
            Log(!inWorld && screen == "Error" && !string.IsNullOrEmpty(msg) && t < 30 ? "HOSTQUIT OK" : "HOSTQUIT FAIL");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        // ------------------------------------------------------------------ gamepad
        static Gamepad testPad;
        static GamepadState padState;
        static void PadSet(GamepadState s) { padState = s; InputSystem.QueueStateEvent(testPad, s); }

        static IEnumerator PadPress(GamepadButton b, float hold = 0.08f)
        {
            PadSet(padState.WithButton(b, true));
            yield return new WaitForSecondsRealtime(hold);
            PadSet(padState.WithButton(b, false));
            yield return new WaitForSecondsRealtime(0.25f);
        }

        static Vector2 ScreenPos(RectTransform rt)
        {
            var c = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>-tf_test pad: a virtual gamepad plays: the left stick walks, the right stick looks, RB switches tools and
        /// the hint names pad buttons, View opens the phone, the left stick steers the cursor onto the Trophies app, A opens
        /// it, the right stick scrolls the list, B backs out twice, Menu pauses, B resumes, and a key press hands the prompts
        /// back to the keyboard. Prints PAD OK / FAIL.</summary>
        public static IEnumerator PadTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            World.I.S_Meta();
            World.I.Flush();
            HUD.CloseAllPopups();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // (the test window may not have focus)
            // a virtual mouse and keyboard stand in for the real ones while the test runs: the pad cursor then never warps
            // this PC's real cursor, and someone using the PC meanwhile can't hand the prompts back to the mouse
            var realMouse = Mouse.current;
            var realKb = Keyboard.current;
            var vMouse = InputSystem.AddDevice<Mouse>("TFTestMouse");
            var vKb = InputSystem.AddDevice<Keyboard>("TFTestKeyboard");
            if (realMouse != null) InputSystem.DisableDevice(realMouse);
            if (realKb != null) InputSystem.DisableDevice(realKb);
            vMouse.MakeCurrent();
            vKb.MakeCurrent();
            InputState.Change(vMouse.position, new Vector2(Offscreen.Width * 0.5f, Offscreen.Height * 0.5f));
            testPad = InputSystem.AddDevice<Gamepad>("TFTestPad");
            testPad.MakeCurrent();
            padState = new GamepadState();
            yield return new WaitForSecondsRealtime(0.3f);
            var fails = new System.Collections.Generic.List<string>();
            void Check(bool ok, string what)
            {
                Log((ok ? "ok   " : "FAIL ") + what);
                if (!ok) fails.Add(what);
            }

            // 1) walk and look
            var me = NetPlayer.Local.transform;
            Vector3 p0 = me.position;
            float yaw0 = NetPlayer.Local.yaw;
            var s = padState;
            s.rightStick = new Vector2(1, 0);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.35f);
            s.rightStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.1f);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, NetPlayer.Local.yaw));
            s.leftStick = new Vector2(0, 1);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.8f);
            s.leftStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.2f);
            var moved = me.position - p0;
            moved.y = 0;
            Check(turned > 10f, "right stick turns the camera (" + turned.ToString("0") + "°)");
            Check(moved.magnitude > 0.5f, "left stick walks (" + moved.magnitude.ToString("0.00") + " m)");
            Check(In.PadActive, "pad counts as the active device");

            // 2) RB switches tools; the hint above the hotbar names pad buttons
            var tool0 = PlayerTools.I.tool;
            yield return PadPress(GamepadButton.RightShoulder);
            yield return new WaitForSecondsRealtime(0.3f);
            string hint = HUD.ToolHintText;
            // (the test window also hears this PC's real mouse, which hands the prompts back to it: nudge the pad and read again)
            for (int i = 0; i < 3 && !hint.Contains("RT]"); i++)
            {
                s = padState;
                s.rightStick = new Vector2(0.45f, 0);
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.06f);
                s.rightStick = Vector2.zero;
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.1f);
                hint = HUD.ToolHintText;
                Log("hint re-read after a pad nudge (pad active " + In.PadActive + ")");
            }
            Check(PlayerTools.I.tool != tool0, "RB switches the tool (" + tool0 + " -> " + PlayerTools.I.tool + ")");
            Check(hint.Contains("RT]") && !hint.Contains("LMB"), "tool hint names pad buttons: '" + hint + "'");
            yield return Boot.Shot("pd01_pad_hint");

            // 3) View opens the phone; the left stick steers the cursor onto the Trophies app; A opens it
            yield return PadPress(GamepadButton.Select);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Phone.IsOpen, "View opens the phone");
            RectTransform icon = null;
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rt.name == "Icon" && rt.gameObject.activeInHierarchy && rt.parent != null && rt.parent.name == "Trophies")
                    icon = rt;
            Canvas phoneCanvas = icon != null ? icon.GetComponentInParent<Canvas>() : null;
            bool onIcon = false;
            if (icon != null)
            {
                var target = ScreenPos(icon);
                Vector2 m0 = Mouse.current.position.ReadValue();
                float t = 0;
                while (t < 5f)
                {
                    var d = target - Mouse.current.position.ReadValue();
                    if (d.magnitude < 14f) { onIcon = true; break; }
                    s = padState;
                    s.leftStick = Vector2.ClampMagnitude(d / 220f, 1f);
                    if (s.leftStick.magnitude < 0.25f) s.leftStick = s.leftStick.normalized * 0.25f;
                    PadSet(s);
                    yield return null;
                    t += Time.unscaledDeltaTime;
                }
                s = padState;
                s.leftStick = Vector2.zero;
                PadSet(s);
                yield return new WaitForSecondsRealtime(0.15f);
                Log("cursor " + m0 + " -> " + Mouse.current.position.ReadValue() + ", icon at " + target + " after " + t.ToString("0.0")
                    + " s");
            }
            Check(onIcon, "left stick moves the cursor onto the Trophies icon");
            Check(In.PadActive, "pad stays active while it moves the cursor");
            yield return PadPress(GamepadButton.South);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Phone.I.AppName == "Trophies", "A clicks the app open (" + Phone.I.AppName + ")");

            // 4) the right stick scrolls the list under the cursor
            UnityEngine.UI.ScrollRect sr = null;
            foreach (var r in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None))
                if (r.isActiveAndEnabled && r.GetComponentInParent<Canvas>() == phoneCanvas)
                    sr = r;
            float sp0 = sr != null ? sr.verticalNormalizedPosition : -1;
            s = padState;
            s.rightStick = new Vector2(0, -1);
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.5f);
            s.rightStick = Vector2.zero;
            PadSet(s);
            yield return new WaitForSecondsRealtime(0.3f);
            float sp1 = sr != null ? sr.verticalNormalizedPosition : -1;
            Check(sr != null && sp1 < sp0 - 0.05f,
                "right stick scrolls the list (" + sp0.ToString("0.00") + " -> " + sp1.ToString("0.00") + ")");
            yield return Boot.Shot("pd02_pad_phone");

            // 5) B: back to the home screen, then close
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Phone.IsOpen && Phone.I.AppName == "Home", "B goes back to the home screen");
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!Phone.IsOpen, "B again closes the phone");

            // 6) Menu pauses, B resumes
            yield return PadPress(GamepadButton.Start);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Menus.ScreenName == "Pause", "Menu opens the pause menu (" + Menus.ScreenName + ")");
            yield return Boot.Shot("pd03_pad_pause");
            yield return PadPress(GamepadButton.East);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Menus.ScreenName == "None", "B closes the pause menu (" + Menus.ScreenName + ")");

            // 7) a bump rumbles (no way to feel it here: it must just not throw), then a key hands the prompts back
            CamShake.Add(0.4f);
            yield return new WaitForSecondsRealtime(0.4f);
            if (Keyboard.current != null)
            {
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
                yield return new WaitForSecondsRealtime(0.1f);
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.3f);
                hint = HUD.ToolHintText;
                Check(!In.PadActive && (hint.Contains("LMB") || hint.Length == 0), "keyboard takes over again: '" + hint + "'");
            }
            InputSystem.RemoveDevice(testPad);
            testPad = null;
            InputSystem.RemoveDevice(vMouse);
            InputSystem.RemoveDevice(vKb);
            if (realMouse != null) InputSystem.EnableDevice(realMouse);
            if (realKb != null) InputSystem.EnableDevice(realKb);
            yield return Finish(fails.Count == 0 ? "PAD OK" : "PAD FAIL (" + string.Join("; ", fails) + ")");
        }

        static void FaceHost()
        {
            foreach (var p in NetPlayer.All) if (p.OwnerClientId == 0 && !p.IsOwner)
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.5f);
        }

        static string Roster()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var p in NetPlayer.All) sb.Append(p.PlayerName).Append('#').Append(p.CharId).Append(' ');
            return sb.ToString();
        }

        static void LookAtCrew()
        {
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) { c += p.transform.position; n++; }
            if (n > 0) PlayerController.I.LookAtPoint(c / n + Vector3.up * 1.1f);
        }

        /// <summary>4-player LAN host: gags in the shop, drives to a job, scrapes, waits for a late joiner and a rejoin.</summary>
        public static IEnumerator Mp4Host()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(9);
            Session.Host(9, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 3 && t < 45) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            Log("shop players " + NetPlayer.All.Count + ": " + Roster());
            var home = PlayerController.I.transform.position;
            PlayerController.I.Teleport(home + Vector3.back * 2.6f, 0, 0);
            yield return new WaitForSeconds(2.5f);
            // a client that is still building the town waits far below it
            for (t = 0; t < 20 && NetPlayer.All.Exists(q => Mathf.Abs(q.transform.position.y - home.y) > 0.3f); t += Time.deltaTime)
                yield return null;
            LookAtCrew();
            yield return new WaitForSeconds(0.6f);
            foreach (var q in NetPlayer.All)
                Log("crew " + q.PlayerName + " feet at y " + q.transform.position.y.ToString("0.00") + " emote " + q.emote);
            yield return Boot.Shot("m01_shop_crew");
            PlayerController.I.Teleport(home, 180, 0);
            yield return new WaitForSeconds(0.3f);
            // gags: shove the nearest, hose the other, high-five
            NetPlayer near = null, far = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                if (near == null
                    || Vector3.Distance(p.transform.position,
                        NetPlayer.Local.transform.position) < Vector3.Distance(near.transform.position, NetPlayer.Local.transform.position))
                {
                    far = near ?? far;
                    near = p;
                }
                else far = p;
            }
            if (near != null)
            {
                ulong id = near.OwnerClientId;
                PlayerController.I.LookAtPoint(near.transform.position + Vector3.up);
                Cmd(w => w.B(TF.Cmd.Shove).U(id).F(1));
            }
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("m02_shove");
            if (far != null) { ulong id = far.OwnerClientId; Cmd(w => w.B(TF.Cmd.Spray).U(id).F(1.6f)); }
            if (near != null) { ulong id = near.OwnerClientId; Cmd(w => w.B(TF.Cmd.HighFive).U(id)); }
            yield return new WaitForSeconds(1.5f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, -0.3f);
            PlayerTools.I.SetTool(ToolId.Brush);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                PlayerController.I.LookAtPoint(
                    jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 2.5f) * 0.4f - 0.2f,
                        jt.v.glassBottom + jt.v.spec.size.y * 0.45f, jt.v.spec.size.z * 0.5f)));
                yield return null;
            }
            In.FakeLMB = false;
            t = 0;
            while (NetPlayer.All.Count < 4 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("late join: players " + NetPlayer.All.Count + ": " + Roster());
            // B leaves and rejoins; wait until we are 4 again after a drop
            t = 0;
            bool dropped = false;
            while (t < 40)
            {
                t += Time.deltaTime;
                if (NetPlayer.All.Count < 4) dropped = true;
                if (dropped && NetPlayer.All.Count == 4 && t > 12) break;
                yield return null;
            }
            Log("after rejoin: dropped " + dropped + " players " + NetPlayer.All.Count + ": " + Roster());
            HUD.CloseAllPopups();
            if (jt != null) yield return FaceTank(jt, 3.4f, 0.0f, 0f);
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            LookAtCrew();
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("m03_job_crew");
            yield return new WaitForSeconds(4f);
            Log("FINAL sums " + DirtSums());
            yield return new WaitForSeconds(12f);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>4-player LAN client. -tf_role a: sponges at the job. b: leaves at the job and rejoins. c: joins late,
        /// mid-job.</summary>
        public static IEnumerator Mp4Client()
        {
            string role = Boot.Arg("role", "a");
            Options.Name = role == "a" ? "Cleo" : role == "b" ? "Bob" : "Lateo";
            Options.Char = role == "a" ? 8 : role == "b" ? 11 : 9;
            yield return new WaitForSeconds(role == "a" ? 6f : role == "b" ? 7.5f : 36f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log(role + " joined: loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count + " players "
                + NetPlayer.All.Count);
            if (role == "c") Log("c late-join sums " + DirtSums());
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            FaceHost();
            NetPlayer.Local.emote = role == "a" ? 1 : 2;
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            if (role == "a")
            {
                var jt = FirstTank();
                if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, 0.35f);
                PlayerTools.I.SetTool(ToolId.Sponge);
                In.FakeLMB = true;
                for (float k = 0; k < 3f; k += Time.deltaTime)
                {
                    if (jt == null) break;
                    PlayerController.I.LookAtPoint(
                        jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 4) * 0.3f + 0.3f,
                            jt.v.glassBottom + jt.v.spec.size.y * 0.55f, jt.v.spec.size.z * 0.5f)));
                    yield return null;
                }
                In.FakeLMB = false;
            }
            if (role == "b")
            {
                yield return new WaitForSeconds(2f);
                Log("b leaving");
                Session.Leave(false);
                yield return new WaitForSeconds(5f);
                Session.Join("127.0.0.1");
                yield return WaitGame(30);
                yield return new WaitForSeconds(2f);
                HUD.CloseAllPopups();
                Log("b rejoined: loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count + " players "
                    + NetPlayer.All.Count);
            }
            // line up in front of the job tank, face the host and show off
            var tank = World.I != null ? FirstTank() : null;
            if (tank != null) yield return FaceTank(tank, 1.3f, 0.0f, role == "a" ? 0f : role == "b" ? -0.75f : 0.75f);
            // keep reporting until the host quits
            for (int i = 0; i < 40 && World.I != null && NetGame.I != null; i++)
            {
                FaceHost();
                NetPlayer.Local.emote = role == "a" ? 1 : role == "b" ? 2 : 7;
                yield return new WaitForSeconds(2f);
                if (World.I != null) Log(role + " sums " + DirtSums());
            }
            Application.Quit();
        }

        static string DirtSums()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in DirtSurface.Registry) if (kv.Value != null && kv.Value.layered)
                sb.Append(kv.Key).Append('=').Append(kv.Value.Checksum()).Append(' ');
            return sb.ToString();
        }

            // ================================================================== night jobs
        static int HotOnMe()
        {
            int n = 0;
            foreach (var f in World.I.fish.Values) if (f.hot && (f.c == FC.Pocket || f.c == FC.Net) && (ulong)f.cid == NetBoot.LocalId) n++;
            return n;
        }

        static IEnumerator BoardBoat(int i)
        {
            var w = World.I;
            var bp = w.night.boatPos[i];
            var dock = w.root.TransformPoint(w.info.dock.center);
            var stand = new Vector3(dock.x, dock.y + w.info.dock.extents.y + 0.02f, bp.z);
            yield return LookFrom(stand, bp);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Boat).I(i));
            for (int k = 0; k < 20 && !NightView.Driving; k++) yield return new WaitForSeconds(0.1f);
        }

        public static IEnumerator NightTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[1];
            Meta.I.money = 2000;
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            // 1) the Night app: locked below level 3, then two offers
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(11);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("q00_locked");
            Cmd(x => x.B(TF.Cmd.Night).B(1));
            yield return new WaitForSeconds(0.5f);
            Log("night job below level 3: " + (Meta.I.job == null && w.locId == 0 ? "LOCK OK" : "LOCK FAIL"));
            Meta.I.xp = Meta.LevelXp[3];
            w.S_Meta();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("q01_app");
            Phone.I.Close();

            // 2) the lake: board a jet boat, poach, get spotted, escape
            Cmd(x => x.B(TF.Cmd.Night).B(1));
            yield return new WaitForSeconds(2.8f);
            HUD.CloseAllPopups();
            Log("at loc " + w.locId + " (lake " + Jobs.LakeLoc + ") spots " + w.night.spots.Count + " boats " + w.night.boatPos[0] + " job "
                + (Meta.I.job != null ? Meta.I.job.title : "-"));
            var info = w.info;
            var root = w.root;
            var lc = root.TransformPoint(info.lakeCenter);
            yield return LookFrom(root.TransformPoint(info.spawns[0]), lc + Vector3.up * 0.5f);
            yield return Boot.Shot("q02_lake");
            yield return BoardBoat(0);
            Log("boarded: driving " + NightView.Driving + " server driver " + w.night.boatDriver[0] + " (me " + NetBoot.LocalId + ")");
            PlayerController.I.Teleport(PlayerController.BoatSeat, w.night.boatYaw[0], 8);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("q03_boat");
            // drive forward for real for a moment
            var p0 = PlayerController.BoatSeat;
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(1.5f);
            In.FakeMove = Vector2.zero;
            Log("drove " + (PlayerController.BoatSeat - p0).magnitude.ToString("0.0") + " m, speed "
                + NightView.I.TestSpeed.ToString("0.0"));
            yield return new WaitForSeconds(0.8f);
            // go to the spot farthest from the ranger and haul twice
            int best = -1;
            float bd = -1;
            for (int i = 0; i < w.night.spots.Count; i++)
            {
                float d = Vector3.Distance(w.night.spots[i], w.night.patrolPos);
                if (w.night.spotLeft[i] > 0 && d > bd) { bd = d; best = i; }
            }
            var sp = w.night.spots[best];
            var toC = (lc - sp);
            toC.y = 0;
            toC.Normalize();
            NightView.I.TestPlaceBoat(sp + toC * 1.5f, Mathf.Atan2(-toC.x, -toC.z) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.4f);
            PlayerController.I.Teleport(PlayerController.BoatSeat, Mathf.Atan2(-toC.x, -toC.z) * Mathf.Rad2Deg, 22);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("q04_spot");
            int s0 = best;
            for (int k = 0; k < 3; k++)
            {
                Cmd(x => x.B(TF.Cmd.Poach).I(s0).B(1).B(60));
                yield return new WaitForSeconds(1.2f);
            }
            int caught = HotOnMe();
            Log("poached " + caught + " fish (spot left " + w.night.spotLeft[best] + ") alarm " + w.night.alarm);
            // into the ranger's searchlight
            var n = w.night;
            var beamDir = Quaternion.Euler(0, n.lightYaw, 0) * Vector3.forward;
            var inBeam = n.patrolPos + beamDir * 9f;
            NightView.I.TestPlaceBoat(inBeam, n.lightYaw + 180);
            for (int k = 0; k < 40 && n.alarm != NightState.Alarm; k++)
            {
                beamDir = Quaternion.Euler(0, n.lightYaw, 0) * Vector3.forward;
                NightView.I.TestPlaceBoat(n.patrolPos + beamDir * 9f, n.lightYaw + 180);
                yield return new WaitForSeconds(0.1f);
            }
            Log("in the beam: alarm " + n.alarm + " police in " + n.policeT.ToString("0") + "s, ranger state " + n.patrolState);
            // flee to the dock (he's fast: 9.3 m/s), look back at him, hop out, run to the van
            var dockC = root.TransformPoint(info.dock.center);
            NightView.I.TestPlaceBoat(dockC + new Vector3(info.dock.extents.x + 1.0f, 0, -info.dock.extents.z * 0.5f), 0);
            yield return new WaitForSeconds(0.15f);
            var lookAt = n.patrolPos - PlayerController.BoatSeat;
            PlayerController.I.Teleport(PlayerController.BoatSeat, Mathf.Atan2(lookAt.x, lookAt.z) * Mathf.Rad2Deg, 3);
            Log("ranger " + lookAt.magnitude.ToString("0") + " m behind");
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("q05_spotted");
            if (NightView.I == null) { Log("caught before the dock  LAKE FAIL"); yield break; }
            NightView.I.TestHopOut();
            yield return new WaitForSeconds(0.6f);
            Log("hopped out: driving " + NightView.Driving + " server boat0 driver " + n.boatDriver[0] + " boat1 " + n.boatDriver[1]);
            var vr = Quaternion.Euler(0, info.vanYaw, 0);
            yield return LookFrom(root.TransformPoint(info.van + vr * new Vector3(-3.2f, 0, 1.5f)), root.TransformPoint(info.van));
            yield return Boot.Shot("q06_van");
            int heat0 = Mathf.RoundToInt(Meta.I.heat), day0 = Meta.I.day;
            HUD.PopupLog = "";
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(2.8f);
            int home = HotOnMe();
            Log("getaway: popup '" + HUD.PopupLog + "' loc " + w.locId + " hot fish on me " + home + " heat " + heat0 + "->"
                + Meta.I.heat.ToString("0") + " day " + day0 + "->" + Meta.I.day +
                (w.locId == 0 && caught > 0 && home == caught && HUD.PopupLog.Contains("|CLEAN GETAWAY") && Meta.I.heat >= 14 ? "  LAKE OK"
                    : "  LAKE FAIL"));
            yield return Boot.Shot("q07_home");
            HUD.CloseAllPopups();

            // 3) the lake again: this time the ranger catches up with the boat
            HUD.PopupLog = "";
            int money0 = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Night).B(1));
            yield return new WaitForSeconds(2.8f);
            HUD.CloseAllPopups();
            yield return BoardBoat(1);
            n = w.night;
            for (int k = 0; k < 3; k++)
            {
                int bs = -1;
                float bdd = 1e9f;
                for (int i = 0; i < n.spots.Count; i++)
                {
                    float d = Vector3.Distance(n.spots[i], PlayerController.BoatSeat);
                    if (n.spotLeft[i] > 0 && d < bdd) { bdd = d; bs = i; }
                }
                NightView.I.TestPlaceBoat(n.spots[bs] + Vector3.right * 1.2f, 0);
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Poach).I(bs).B(1).B(60));
                yield return new WaitForSeconds(1.2f);
            }
            int before = HotOnMe() - home;
            for (int k = 0; k < 120 && w.locId == Jobs.LakeLoc; k++)
            {
                var bdir = Quaternion.Euler(0, n.lightYaw, 0) * Vector3.forward;
                NightView.I.TestPlaceBoat(n.patrolPos + bdir * (n.patrolState == 2 ? 2.2f : 8f), n.lightYaw + 180);
                if (k == 12)
                {
                    var la = n.patrolPos - PlayerController.BoatSeat;
                    PlayerController.I.Teleport(PlayerController.BoatSeat, Mathf.Atan2(la.x, la.z) * Mathf.Rad2Deg, 2);
                }
                if (k == 16) yield return Boot.Shot("q08_chase");
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(2.5f);
            Log("busted: popup '" + HUD.PopupLog + "' loc " + w.locId + " money " + money0 + "->" + Meta.I.money + " hot on me " + HotOnMe()
                + " (had " + (before + home) + ") heat " + Meta.I.heat.ToString("0") + " caught " + Meta.I.timesCaught +
                (HUD.PopupLog.Contains("|BUSTED!") && w.locId == 0 && Meta.I.money < money0 && HotOnMe() == 0 ? "  BUSTED OK"
                    : "  BUSTED FAIL"));
            yield return Boot.Shot("q09_busted");
            HUD.CloseAllPopups();

            // 4) the heist: sneak in, wake her up, steal the prize, drive off
            HUD.PopupLog = "";
            Cmd(x => x.B(TF.Cmd.Night).B(2));
            yield return new WaitForSeconds(2.8f);
            HUD.CloseAllPopups();
            info = w.info;
            root = w.root;
            n = w.night;
            var job = Meta.I.job;
            Log("heist at loc " + w.locId + " tanks " + w.tanks.Count + " fish " + w.fish.Count + " lightsOff " + w.lightsOff + " prize "
                + (job != null ? FishDB.Get(job.fish).name : "-"));
            var jt = FirstTank();
            w.heistBlind = true; // the residents roam the house: they'd spot the bot at once (the heist test covers that)
            yield return FaceTank(jt, 2.6f, 0.1f);
            yield return Boot.Shot("q10_villa_dark");
            // walking (not crouched) in the house makes a little noise
            float nz0 = n.noise;
            // (backwards, away from the tank)
            In.FakeMove = new Vector2(0, -0.8f);
            yield return new WaitForSeconds(1.2f);
            In.FakeMove = Vector2.zero;
            Log("walking noise " + nz0.ToString("0.0") + " -> " + n.noise.ToString("0.0") + " (speed "
                + NetPlayer.Local.speed.ToString("0.0") + ")" + (n.noise > nz0 ? "  NOISE OK" : "  NOISE FAIL"));
            // net the prize fish
            yield return FaceTank(jt, 1.0f, 0.05f);
            PlayerTools.I.SetTool(ToolId.Net);
            yield return new WaitForSeconds(0.4f);
            for (int k = 0; k < 14; k++)
            {
                FishRt target = null;
                foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == jt.id && f.a.sp.id == job.fish)
                {
                    target = f;
                    break;
                }
                if (target == null) break;
                var hp = target.v.transform.position;
                int tid = jt.id, uid = target.a.uid;
                Cmd(x => x.B(TF.Cmd.NetCatch).I(uid).I(tid).V(hp));
                yield return new WaitForSeconds(0.3f);
            }
            Cmd(x => x.B(TF.Cmd.NetPocket));
            yield return new WaitForSeconds(0.4f);
            bool gotPrize = false;
            foreach (var f in w.fish.Values) if (f.c == FC.Pocket && f.a.sp.id == job.fish && f.hot) gotPrize = true;
            Log("prize in pocket: " + gotPrize + " heist progress " + Meta.I.prog[(int)Task.Heist].ToString("0.00"));
            // a second fish goes into the loot bucket by the van: it has to come home too
            PropRt loot = null;
            foreach (var p in w.props.Values) if (p.def.model == PM.Bucket && p.holder == World.NoOne) loot = p;
            // (fish that travel are spawned anew at home with a new uid: there they are known by their species)
            int lootUid = -1, lootSp = -1;
            if (loot != null)
            {
                foreach (var f in w.fish.Values)
                    if (f.c == FC.Tank && f.cid == jt.id && f.a.sp.id != job.fish && f.a.state != FishState.Dead)
                    {
                        lootUid = f.a.uid;
                        lootSp = f.a.sp.id;
                        break;
                    }
                if (lootUid >= 0)
                {
                    FishRt lf = null;
                    foreach (var f in w.fish.Values) if (f.a.uid == lootUid) lf = f;
                    var lhp = lf.v.transform.position;
                    int ltid = jt.id, luid = lootUid, lbid = loot.id;
                    Cmd(x => x.B(TF.Cmd.NetCatch).I(luid).I(ltid).V(lhp));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.NetRelease).B(0).I(lbid).V(loot.T.position));
                    yield return new WaitForSeconds(0.3f);
                }
            }
            bool inLoot = false;
            foreach (var f in w.fish.Values) if (f.a.uid == lootUid && f.c == FC.Bucket && f.hot) inLoot = true;
            Log("loot bucket " + (loot != null ? "at " + loot.T.position.ToString("0.0") + " water " + loot.count + "%" : "missing")
                + ", fish in it " + inLoot + (loot != null && loot.count >= 50 && inLoot ? "  LOOT BUCKET OK" : "  LOOT BUCKET FAIL"));
            PlayerTools.I.SetTool(ToolId.Hands);
            // too loud: the residents come to look
            w.heistBlind = false;
            w.NightNoise(60);
            w.NightNoise(60);
            yield return new WaitForSeconds(1.5f);
            Log("owner awake: alarm " + n.alarm + " lights off " + w.lightsOff + " npcs " + w.npcs.Count);
            Npc looker = null;
            float lkd = 1e9f;
            foreach (var nn in w.npcs.Values)
                if (nn != null && (nn.transform.position - NetPlayer.Local.transform.position).sqrMagnitude < lkd)
                {
                    looker = nn;
                    lkd = (nn.transform.position - NetPlayer.Local.transform.position).sqrMagnitude;
                }
            if (looker != null)
                yield return LookFrom(looker.transform.position + looker.transform.forward * 3.2f + Vector3.up * 0.2f,
                    looker.transform.position + Vector3.up * 1.3f);
            yield return Boot.Shot("q11_owner_up");
            // stand right in front of her: she sees you and calls the police
            Npc owner = null;
            foreach (var nn in w.npcs.Values) if (nn != null) owner = nn;
            for (int k = 0; k < 40 && n.alarm != NightState.Alarm && owner != null; k++)
            {
                var op = owner.transform.position + owner.transform.forward * 2.2f;
                yield return LookFrom(op, owner.transform.position + Vector3.up * 1.4f);
            }
            Log("seen: alarm " + n.alarm + " police in " + n.policeT.ToString("0") + "s");
            yield return Boot.Shot("q12_alarm");
            // the van
            var vr2 = Quaternion.Euler(0, info.vanYaw, 0);
            yield return LookFrom(root.TransformPoint(info.van + vr2 * new Vector3(-3.2f, 0, 1.5f)), root.TransformPoint(info.van));
            float heatB = Meta.I.heat;
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(2.8f);
            gotPrize = false;
            foreach (var f in w.fish.Values) if (f.c == FC.Pocket && f.a.sp.id == job.fish && f.hot) gotPrize = true;
            Log("heist getaway: popup '" + HUD.PopupLog + "' loc " + w.locId + " prize at home " + gotPrize + " heat " + heatB.ToString("0")
                + "->" + Meta.I.heat.ToString("0") +
                (w.locId == 0 && gotPrize && HUD.PopupLog.Contains("|CLEAN GETAWAY") ? "  HEIST OK" : "  HEIST FAIL"));
            bool lootHome = false;
            foreach (var f in w.fish.Values) if (f.a.sp.id == lootSp && f.c == FC.Pocket && f.hot) lootHome = true;
            Log("loot bucket fish at home in a pocket: " + lootHome + (lootUid >= 0 && lootHome ? "  LOOT HOME OK" : "  LOOT HOME FAIL"));
            HUD.CloseAllPopups();

            // 5) heat: dump the hot fish at the sell bin all at once and the police raid the shop
            HUD.PopupLog = "";
            info = w.info;
            root = w.root;
            Meta.I.heat = 60;
            w.S_Meta();
            // release the stolen fish into a shop tank first (stays hot), then sell the rest straight away
            TankRt shopT = null;
            foreach (var t in w.tanks.Values) if (t.level > 0.5f) { shopT = t; break; }
            int hotLeft = HotOnMe();
            if (shopT != null)
            {
                foreach (var f in new System.Collections.Generic.List<FishRt>(w.fish.Values))
                    if (f.c == FC.Pocket && f.hot)
                    {
                        w.S_MoveFish(f, FC.Net, (int)NetBoot.LocalId, Vector3.zero);
                        break;
                    }
                int sid = shopT.id;
                Cmd(x => x.B(TF.Cmd.NetRelease).B(1).I(sid).V(shopT.v.transform.position));
                yield return new WaitForSeconds(0.4f);
            }
            int hotInTank = 0;
            foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.hot) hotInTank++;
            Log("hot fish in shop tanks " + hotInTank);
            float hb = Meta.I.heat;
            // a whole night's haul in the net at once
            for (int k = 0; k < 6; k++)
            {
                var spc = FishDB.Roll(new System.Random(k), Water.Fresh, 2, false, false);
                w.S_SpawnFish(spc.id, FC.Net, (int)NetBoot.LocalId, Vector3.zero, 0, false, false, true, true);
            }
            hotLeft = HotOnMe();
            var bin = root.TransformPoint(info.sellPos);
            Cmd(x => x.B(TF.Cmd.NetRelease).B(2).I(0).V(bin));
            yield return new WaitForSeconds(1.0f);
            int hotAfter = 0;
            foreach (var f in w.fish.Values) if (f.hot) hotAfter++;
            Log("dumped " + hotLeft + " hot fish: heat " + hb.ToString("0") + "->" + Meta.I.heat.ToString("0") + " popup '" + HUD.PopupLog
                + "' hot fish left anywhere " + hotAfter + " msgs " + Meta.I.inbox.Count +
                (HUD.PopupLog.Contains("|POLICE RAID!") && hotAfter == 0 && Mathf.Abs(Meta.I.heat - 30) < 0.5f ? "  RAID OK"
                    : "  RAID FAIL"));
            yield return Boot.Shot("q13_raid");
            HUD.CloseAllPopups();
            // and it cools off overnight
            float hc = Meta.I.heat;
            w.NewDay(true);
            yield return new WaitForSeconds(0.4f);
            Log("overnight heat " + hc.ToString("0") + "->" + Meta.I.heat.ToString("0") + (Meta.I.heat < hc ? "  COOL OK" : "  COOL FAIL"));
            HUD.CloseAllPopups();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(11);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("q14_app_after");
            Phone.I.Close();
            yield return Finish("NIGHT TEST DONE");
        }
    }
}

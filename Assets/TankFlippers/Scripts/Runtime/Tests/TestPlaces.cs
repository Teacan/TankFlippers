using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TF
{
    /// <summary>Every place: windows, houses, venues, the zoo, the hills, breaking in, decorating.</summary>
    public static partial class TestBot
    {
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

        /// <summary>Every job house with rooms behind (or, 12 and 13, in the garden house): a shot into every room through its door,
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
            // (-tf_loc 5,7 = only those places, -tf_pics 1 = no waiting for the residents to walk about)
            bool pics = Boot.HasArg("pics");
            foreach (var one in Boot.Arg("loc", "1,2,3,4,5,6,7,8,9,10,11,12,13").Split(','))
            {
                int loc = int.Parse(one);
                // (0 = the staff rooms of the stores, 17 = the keepers' rooms in the zoo's Rainforest House: pictures only)
                if (loc == 0)
                {
                    yield return RoomViews("hc0", new[] { ("staffdoor", new Vector3(46.1f, 0, -8.6f), new Vector3(46.1f, 1.2f, -13f)),
                        ("staff", new Vector3(46.1f, 0, -10.75f), new Vector3(43.5f, 1f, -12.6f)),
                        ("workshopdoor", new Vector3(-92.4f, 0, 35.4f), new Vector3(-93.6f, 1.2f, 39f)),
                        ("workshop", new Vector3(-92.9f, 0, 38.95f), new Vector3(-95f, 0.9f, 41f)) }, true);
                    continue;
                }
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
                if (loc == 17)
                {
                    yield return RoomViews("hc17", new[] { ("doors", new Vector3(3f, 0, -1f), new Vector3(9.5f, 1.4f, -7f)),
                        ("kitchen", new Vector3(9.6f, 0, -6.9f), new Vector3(12f, 0.9f, -9.6f)),
                        ("nurserydoor", new Vector3(-6f, 0, -2f), new Vector3(-9.6f, 1.4f, -6.5f)),
                        ("nursery", new Vector3(-9.6f, 0, -6.9f), new Vector3(-12.6f, 0.8f, -9.4f)) }, false);
                    Cmd(w => w.B(TF.Cmd.Abandon));
                    yield return new WaitForSeconds(2.5f);
                    continue;
                }
                foreach (var ws in info.wing)
                {
                    string nm = ws.kind.ToString().ToLower();
                    var inDoor = new Vector3(Mathf.Clamp(ws.door.x, ws.min.x + 0.45f, ws.max.x - 0.45f), 0,
                        Mathf.Clamp(ws.door.z, ws.min.z + 0.45f, ws.max.z - 0.35f));
                    yield return LookFrom(W(inDoor.x, 0, inDoor.z), W(ws.Center.x, 0.9f, ws.min.z));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l" + loc + "_" + nm);
                    float cx = ws.door.x < ws.Center.x ? ws.max.x - 0.45f : ws.min.x + 0.45f;
                    // (furniture in that corner: a step nearer)
                    for (int k = 0; k < 5 && NavGrid.Stuck(W(cx, 0, ws.min.z + 0.45f)); k++) cx = Mathf.Lerp(cx, ws.Center.x, 0.35f);
                    yield return LookFrom(W(cx, 0, ws.min.z + 0.45f), W(ws.door.x, 1.2f, ws.door.z));
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l" + loc + "_" + nm + "_back");
                }
                // the dentist: the waiting room from the door and back, the reception, the chair from its foot end
                if (loc == 3)
                    foreach (var (nm, from, to) in new[] { ("wait", new Vector3(0.3f, 0, 3.4f), new Vector3(-1.2f, 1.1f, -3f)),
                        ("waitback", new Vector3(3.2f, 0, -3.2f), new Vector3(-2.2f, 0.9f, 3f)), ("desk", new Vector3(0.6f, 0, 0.2f),
                            new Vector3(2.6f, 1f, 2.7f)),
                        ("patients", new Vector3(-1.4f, 0, -0.9f), new Vector3(-4.1f, 0.8f, -1f)), ("chair", new Vector3(-2.1f, 0, -4.9f),
                            new Vector3(-3.1f, 0.9f, -7.2f)),
                        ("chairside", new Vector3(-1.75f, 0, -6.9f), new Vector3(-3.3f, 0.95f, -7f)) })
                    {
                        yield return LookFrom(W(from.x, 0, from.z), W(to.x, to.y, to.z));
                        yield return new WaitForSeconds(0.3f);
                        yield return Boot.Shot("hs" + (shot++).ToString("00") + "_l3_" + nm);
                    }
                // where the residents like to stand must be free floor
                foreach (var sp in info.roam)
                    if (NavGrid.Stuck(W(sp.x, sp.y, sp.z)))
                    {
                        ok = false;
                        Log("  loc " + loc + ": a spot inside something " + sp.ToString("0.00") + "  FAIL");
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
                for (int k = 0; !pics && k < (moved < 1f ? 110 : 40) && cust != null; k++)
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
                if (!roomsOk || stuck || moved < 1.0f && !pics && info.roam.Count > 0) ok = false;
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
            }
            yield return Finish(ok ? "HOUSES OK" : "HOUSES FAIL");
        }

        /// <summary>A picture of each of these views (root-local; `land` = on the town's ground).</summary>
        static IEnumerator RoomViews(string tag, (string name, Vector3 from, Vector3 to)[] views, bool land)
        {
            foreach (var (name, from, to) in views)
            {
                float y = land ? Locations.LandY(from.x, from.z) : 0;
                yield return LookFrom(World.I.root.TransformPoint(from + Vector3.up * y), World.I.root.TransformPoint(to + Vector3.up * y));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot(tag + "_" + name);
            }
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
                for (float t = 0; !World.I.ShowReady && t < 20f; t += Time.deltaTime) yield return null;
                int want = loc == 17 ? 4 : 3, own = World.I.tanks.Values.Count(t => !t.show);
                bool sizeOk = maxW >= 5.9f;
                Log("loc " + loc + " " + Locations.Def(loc).name + ": tanks " + own + " + " + (World.I.tanks.Count - own)
                    + " to look at (biggest " + maxW.ToString("0.0")
                    + " x " + maxH.ToString("0.0") + " m), fish " + World.I.fish.Count + ", props " + World.I.props.Count + ", npcs "
                    + World.I.npcs.Count + ", tasks 0x" + j.tasks.ToString("X") + ", pay $" + j.pay);
                if (own != want || !sizeOk) { ok = false; Log("  FAIL: tank count / size"); }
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

        /// <summary>The land round the town (-tf_test terrain): hills and mountains from the air, the trailhead, the
        /// collider under the hill matching the mesh, a walk up the meadow (the slope holds you and you climb), the lookout
        /// deck and its view, and the town limit on the hill (tr01..tr09): TERRAIN OK / FAIL.</summary>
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
            // (the town has a root of its own)
            foreach (var c in rt.GetComponentsInChildren<Transform>()) if (c.name.StartsWith("Land")) chunks++;
            Log("land objects " + chunks);
            if (chunks < 20) ok = false;
            // from the air: the whole town from the sea, from the hills, and every part of it
            yield return Aerial(W(20f, 170f, -520f), W(20f, 0f, -60f), "tr01_from_sea");
            yield return Aerial(W(20f, 150f, 470f), W(20f, 0f, 60f), "tr02_from_hill");
            yield return Aerial(W(-60f, 70f, -110f), W(20f, 0f, 20f), "tr03_core");
            yield return Aerial(W(-440f, 55f, -30f), W(-320f, 0f, 60f), "tr04_willowbrook");
            yield return Aerial(W(60f, 55f, 160f), W(40f, 6f, 270f), "tr10_hillcrest");
            yield return Aerial(W(-410f, 45f, -430f), W(-300f, -3f, -320f), "tr11_coral_cove");
            yield return Aerial(W(50f, 30f, -240f), W(50f, -3f, -140f), "tr12_harbour");
            yield return Aerial(W(-150f, 45f, -430f), W(-150f, 10f, -270f), "tr13_sea_life");
            yield return Aerial(W(-226f, 35f, -450f), W(-226f, -4f, -385f), "tr16_station");
            if (Boot.Arg("what", "") == "air")
            {
                yield return Aerial(W(-30f, 26f, -52f), W(12f, 0f, 24f), "tr17_main_street");
                yield return Aerial(W(-392f, 20f, 24f), W(-330f, 0f, 70f), "tr18_willowbrook_low");
                yield return Aerial(W(10f, 24f, 214f), W(44f, 6f, 262f), "tr19_hillcrest_low");
                yield return Aerial(W(-372f, 16f, -372f), W(-310f, -2f, -318f), "tr20_cove_low");
                yield return Aerial(W(394f, 40f, -18f), W(394f, 0f, 70f), "tr21_zoo");
                yield return Aerial(W(-60f, 90f, -330f), W(-10f, 0f, 20f), "tr22_core_from_sea");
                yield return Finish("TERRAIN OK");
                yield break;
            }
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
            if (ys.Count < 3) ok = false;
            // no street is steep, and the land in the town is gentle
            var steepRoads = new List<(float k, string s)>();
            var steepLand = new List<(float k, string s)>();
            foreach (var e in World.I.info.roads.edges)
            {
                float worstK = 0;
                Vector3 at = default;
                for (float s = 1f; s < e.len; s += 1f)
                {
                    float k = Mathf.Abs(RoadNet.At(e.pts, e.cum, s, out _).y - RoadNet.At(e.pts, e.cum, s - 1f, out _).y);
                    if (k <= worstK) continue;
                    worstK = k;
                    at = RoadNet.At(e.pts, e.cum, s, out _);
                }
                steepRoads.Add((worstK, e.name + " " + (worstK * 100f).ToString("0.0") + " % at " + at.ToString("0")));
            }
            foreach (var g in Locations.Gardens)
            {
                float worstK = 0;
                Vector2 at = default;
                for (int i = 0; i < 4; i++)
                    for (float u = 0; u < 0.95f; u += 0.1f)
                    {
                        Vector2 a = Vector2.Lerp(g.q[i], g.q[i + 1], u), b = Vector2.Lerp(g.q[i], g.q[i + 1], u + 0.1f);
                        float run = (b - a).magnitude, dy = Mathf.Abs(Locations.LandY(a.x, a.y) - Locations.LandY(b.x, b.y));
                        if (run < 0.5f || dy / run <= worstK) continue;
                        worstK = dy / run;
                        at = a;
                    }
                steepLand.Add((worstK, (worstK * 100f).ToString("0") + " % at " + at.ToString("0")));
            }
            steepRoads.Sort((a, b) => b.k.CompareTo(a.k));
            steepLand.Sort((a, b) => b.k.CompareTo(a.k));
            Log("steepest streets: " + string.Join("; ", steepRoads.GetRange(0, 6).ConvertAll(k => k.s)));
            Log("steepest fence lines: " + string.Join("; ", steepLand.GetRange(0, 16).ConvertAll(k => k.s)));
            if (steepRoads[0].k > 0.07f || steepLand[0].k > 0.25f) ok = false;
            // the collider under the hill is where the mesh is
            float worst = 0f;
            int miss = 0;
            foreach (var (x, z) in new[] { (5f, 346f), (-48f, 352f), (-190f, 200f), (8f, 372f), (-200f, 60f), (230f, 120f), (-88f, -240f),
                (150f, 180f), (0f, 60f), (-60f, -20f), (150f, 70f), (30f, -95f), (-190f, -60f), (-430f, 40f) })
            {
                bool hit = false;
                foreach (var h in Physics.RaycastAll(W(x, 90f, z), Vector3.down, 160f, Layers.Solid, QueryTriggerInteraction.Ignore))
                    if (h.collider.gameObject.name.StartsWith("Land") || h.collider.gameObject.name.StartsWith("Ground"))
                    {
                        hit = true;
                        worst = Mathf.Max(worst, Mathf.Abs(h.point.y - G(x, z).y));
                    }
                if (!hit) miss++;
            }
            Log("land collider: " + miss + " misses, worst height error " + worst.ToString("0.000") + " m");
            if (miss > 0 || worst > 0.3f) ok = false;
            // the trailhead from the street
            yield return LookFrom(G(8f, 294.5f), G(8f, 326f) + Vector3.up * 2f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("tr05_trailhead");
            // walk up the meadow: the slope holds you and you climb
            var start = G(8f, 352f);
            yield return LookFrom(start + Vector3.up * 0.05f, start + new Vector3(0, NetPlayer.EyeH, 10f));
            yield return new WaitForSeconds(0.3f);
            float y0 = pc.transform.position.y;
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.5f);
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            var p1 = rt.InverseTransformPoint(pc.transform.position);
            float climbed = pc.transform.position.y - y0, onGround = p1.y - Locations.LandY(p1.x, p1.z);
            Log("walked up the hill: " + (p1.z - 352f).ToString("0.0") + " m north, climbed " + climbed.ToString("0.00") + " m, feet "
                + onGround.ToString("0.00") + " m above the land");
            if (p1.z - 352f < 4f || climbed < 1.2f || Mathf.Abs(onGround) > 0.35f) ok = false;
            yield return Boot.Shot("tr06_trail");
            // the lookout deck holds you, and the view over the town
            bool deck = Physics.Raycast(W(8f, 90f, 388f), Vector3.down, out var dh, 120f, Layers.Solid, QueryTriggerInteraction.Ignore)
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
                yield return LookFrom(G(16f, 370f), dh.point + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("tr08_lookout");
            }
            else { Log("FAIL: no lookout deck"); ok = false; }
            // the town limit on the hill holds you; past it the mountains
            float lx = -60f, lz = 330f;
            while (Locations.InLimits(lx, lz + 1f)) lz += 1f;
            var lim = G(lx, lz - 6f);
            yield return LookFrom(lim + Vector3.up * 0.05f, lim + new Vector3(0, NetPlayer.EyeH, 10f));
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(4.0f);
            In.FakeMove = Vector2.zero;
            float zEnd = rt.InverseTransformPoint(pc.transform.position).z;
            Log("town limit: stopped at z " + zEnd.ToString("0.0") + " (limit about " + lz.ToString("0") + ")");
            if (zEnd > lz + 9f) ok = false;
            yield return Boot.Shot("tr09_limit");
            // the van climbs from North Street to Hillcrest and stands on the slope
            yield return BoardVan();
            var vd = VanDrive.I;
            vd.TestPlace(G(Locations.Ave2 + Locations.LaneOff, 104f), rt.eulerAngles.y);
            yield return new WaitForSeconds(0.3f);
            float vy0 = vd.Pos.y, steepest = 0f;
            In.FakeMove = new Vector2(0, 1);
            for (float t = 0; t < 9f && rt.InverseTransformPoint(vd.Pos).z < 186f; t += Time.deltaTime)
            {
                steepest = Mathf.Max(steepest, vd.Pitch);
                if (steepest > 1.2f && t < 90f) t += 100f;
                yield return null;
            }
            yield return Boot.Shot("tr15_van_climbs");
            for (float t = 0; t < 12f && rt.InverseTransformPoint(vd.Pos).z < 186f; t += Time.deltaTime)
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
            if (up < 0.6f || steepest < 0.8f || steepest > 8f || Mathf.Abs(off) > 0.25f) ok = false;
            yield return Finish(ok ? "TERRAIN OK" : "TERRAIN FAIL");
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
    }
}

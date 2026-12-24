using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    // Checks for the owner's playtest notes (2026-12-23) and the loading times.
    public static partial class TestBot
    {
        /// <summary>-tf_test loadtime: shop, a job, the shop, the next job...: how long every trip freezes the picture and how
        /// smooth the seconds after it are. LOADTIME OK / FAIL.</summary>
        public static IEnumerator LoadTime()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            // the title screen gets the town ready: how long, how smoothly, and how long "solo" then takes
            Menus.ShowTitle();
            yield return new WaitForSeconds(1.2f);
            var fr = new List<float>();
            float w0 = Time.realtimeSinceStartup;
            bool warm = Boot.Arg("cold") == null;
            while (warm && Locations.Warm(5f)) { yield return null; fr.Add(Time.unscaledDeltaTime * 1000f); }
            if (warm)
            {
                fr.Sort();
                Log("title warm-up: " + (Time.realtimeSinceStartup - w0).ToString("F1") + " s, frame " + fr[fr.Count / 2].ToString("F0")
                    + " ms, 95% " + fr[fr.Count * 95 / 100].ToString("F0") + " ms, worst " + fr[fr.Count - 1].ToString("F0") + " / "
                    + fr[fr.Count - 2].ToString("F0") + " / " + fr[fr.Count - 3].ToString("F0") + " ms");
            }
            {
                string sl = "";
                foreach (var (what, ms) in LoadProf.slow) sl += " " + what + "=" + ms.ToString("F0");
                Log("slow steps:" + sl);
            }
            Session.Delete(4);
            w0 = Time.realtimeSinceStartup;
            Session.Host(4, false);
            while (World.I == null || World.I.info == null || NetPlayer.Local == null) yield return null;
            Log("start of a game: " + ((Time.realtimeSinceStartup - w0) * 1000f).ToString("F0") + " ms");
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            float worst = 0;
            bool ok = true;
            var trips = new[] { 1, 0, 6, 0, 1, 0, 14, 0 };
            for (int i = 0; i < trips.Length; i++)
            {
                int loc = trips[i];
                float freeze = 0, t0 = Time.realtimeSinceStartup;
                var after = new List<float>();
                if (loc != 0) { Meta.I.job = Jobs.Make(loc, new System.Random(5), Meta.I.Level); World.I.GoToJob(); }
                else { Meta.I.job = null; World.I.TravelHome(); }
                float call = Time.realtimeSinceStartup - t0;
                yield return null;
                freeze = Time.realtimeSinceStartup - t0;
                HUD.CloseAllPopups();
                for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 3f;)
                {
                    yield return null;
                    after.Add(Time.unscaledDeltaTime * 1000f);
                }
                after.Sort();
                float p50 = after[after.Count / 2], top = after[after.Count - 1];
                bool there = World.I.locId == loc;
                ok &= there;
                if (i > 0) worst = Mathf.Max(worst, freeze);
                yield return new WaitForSeconds(0.2f);
                int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
                long mem = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576;
                Log("trip " + i + " to " + loc + ": frozen " + (freeze * 1000f).ToString("F0") + " ms (call "
                    + (call * 1000f).ToString("F0") + "), then frame " + p50.ToString("F1") + " ms, worst " + top.ToString("F0")
                    + " ms, there " + there + ", meshes " + meshes + ", " + mem + " MB, town built " + Locations.TownBuilds + "x");
            }
            yield return Finish(ok ? "LOADTIME OK, worst freeze " + (worst * 1000f).ToString("F0") + " ms" : "LOADTIME FAIL");
        }

        static string Ok(bool b, string what)
        {
            if (!b) fbFail++;
            return "  " + what + (b ? " OK" : " FAIL");
        }

        static int fbFail;

        /// <summary>-tf_test feedback: the owner's playtest notes in the shop: the sponge can't clean the outside from inside, lime
        /// in a corner grows on along the next pane, light bars end at the glass, figures as tall as their camera, price cards,
        /// the engine howls with gas and brake. FEEDBACK OK / FAIL.</summary>
        public static IEnumerator Feedback()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            fbFail = 0;
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            w.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            var t = FirstTank();
            var tv = t.v;
            var s = tv.spec.size;
            var front = tv.panes[0];
            front.Generate(77, 1f, DirtKind.Smudge, 1);
            // 1) the sponge: over the rim at the inside of the front glass, then properly from outside
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return FaceTank(t, 0.8f);
            Vector3 L(float x, float y, float z) => tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + y, z));
            PlayerController.ViewPos = L(0.1f, s.y + 0.2f, s.z * 0.24f);
            PlayerController.ViewRot = Quaternion.LookRotation(L(0.1f, s.y * 0.7f, s.z * 0.5f) - PlayerController.ViewPos, tv.transform.up);
            PlayerController.ViewOn = true;
            yield return new WaitForSeconds(0.8f);
            long a = front.layerSum[1];
            In.FakeLMB = true;
            yield return new WaitForSeconds(1.2f);
            string pr = PlayerTools.I.prompt, tn = PlayerTools.I.targetName;
            yield return Boot.Shot("f01_sponge_inside");
            In.FakeLMB = false;
            long b = front.layerSum[1];
            PlayerController.ViewOn = false;
            yield return new WaitForSeconds(0.8f);
            yield return FaceTank(t, 0.8f);
            In.FakeLMB = true;
            for (float k = 0; k < 1.2f; k += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(L(Mathf.Sin(k * 5) * 0.2f, s.y * 0.6f, s.z * 0.5f));
                yield return null;
            }
            In.FakeLMB = false;
            long c = front.layerSum[1];
            Log("sponge: smudges " + a + " -> from inside " + b + " -> from outside " + c + ", prompt '" + pr + "' on '" + tn + "'"
                + Ok(a > 0 && b == a && c < b && pr.Contains("outside"), "SPONGE"));
            PlayerTools.I.SetTool(ToolId.Hands);

            // 4) lime crust in the corners
            var made = new List<GrowthRt>();
            float hx = s.x * 0.5f - 0.01f, hz = s.z * 0.5f - 0.01f, gy = tv.glassBottom;
            // front glass, right at the corner
            made.Add(w.TestGrowth(t, World.Crust, new Vector3(hx + 0.004f, gy + s.y * 0.55f, hz), Vector3.back, 1f));
            // left glass, at the front corner
            made.Add(w.TestGrowth(t, World.Crust, new Vector3(-hx, gy + s.y * 0.6f, hz + 0.004f), Vector3.right, 1f));
            // in the middle: nothing to bend round
            made.Add(w.TestGrowth(t, World.Crust, new Vector3(-0.05f, gy + s.y * 0.5f, hz), Vector3.back, 1f));
            yield return new WaitForSeconds(1.6f);
            float worst = 0;
            int bent = 0;
            var reaches = new List<float>();
            string rs = "";
            foreach (var g in made)
            {
                float reachN = 0;
                int hug = 0;
                bool onFront = Mathf.Abs(g.nrm.z) > 0.5f;
                foreach (var mf in g.v.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = tv.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                    worst = Mathf.Max(worst, Mathf.Max(Mathf.Abs(p.x) - s.x * 0.5f, Mathf.Abs(p.z) - s.z * 0.5f));
                    float rn = Mathf.Abs(Vector3.Dot(p - g.pos, g.nrm)), side = onFront ? s.x * 0.5f - Mathf.Abs(p.x) : s.z * 0.5f - p.z;
                    reachN = Mathf.Max(reachN, rn);
                    if (rn > 0.005f && side < 0.004f) hug++;
                }
                reaches.Add(hug);
                rs += " " + (reachN * 1000f).ToString("F0") + " (" + g.v.SideCount + " sides, " + hug + " points lie on the next pane)";
            }
            for (int i = 0; i < 2; i++) if (reaches[i] > 5 && reaches[2] == 0) bent++;
            foreach (float sx in new[] { 1f, -1f })
            {
                PlayerController.ViewPos = L(sx * (s.x * 0.5f - 0.13f), s.y * 0.62f, s.z * 0.5f - 0.14f);
                PlayerController.ViewRot = Quaternion.LookRotation(L(sx * hx, s.y * 0.57f, hz) - PlayerController.ViewPos, Vector3.up);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(0.6f);
                yield return Boot.Shot(sx > 0 ? "f02a_crust_right" : "f02b_crust_left");
            }
            PlayerController.ViewOn = false;
            yield return new WaitForSeconds(0.6f);
            yield return FaceTank(t, 0.45f, 0.05f, s.x * 0.36f);
            yield return Boot.Shot("f02_crust_corner");
            Log("crust: sticks out of the tank by " + (worst * 1000f).ToString("F1") + " mm, " + bent
                + " of 2 grow round the corner, reach off their pane in mm:" + rs + Ok(worst < 0.002f && bent == 2, "CRUST"));
            foreach (var g in made) w.TestRemoveGrowth(g.id);

            // 5) light bars on tanks of every shape and size
            var light = ItemDB.All.Find(d => d.model == PM.LightReef)
                ?? ItemDB.All.Find(d => d.cat == ItemCat.Equipment && d.equip == EquipType.Light);
            var spots = new List<TankRt> { t };
            var at = w.root.TransformPoint(new Vector3(-3f, 0, 13.6f));
            float over = -9f, shorter = 0;
            string what = "";
            foreach (var (size, shape) in new[] { (new Vector3(0.6f, 0.4f, 0.35f), 0), (new Vector3(1.8f, 0.7f, 0.6f), 0),
                (new Vector3(1.2f, 0.6f, 0.5f), 1), (new Vector3(1.2f, 0.6f, 0.6f), 2), (new Vector3(1.2f, 0.6f, 0.6f), 3),
                (new Vector3(1.2f, 0.6f, 0.6f), 4) })
            {
                spots.Add(w.S_SpawnTank(new TankSpec { size = size, shape = shape, frame = 1, stand = 1, standHeight = 0.7f, seed = 5 }, at,
                    0, 0.9f, 0, Water.Fresh, 0, 0, false));
                at += new Vector3(size.x + 0.5f, 0, 0);
            }
            yield return new WaitForSeconds(0.5f);
            foreach (var q in spots)
            {
                var old = w.EquipIn(q, EquipType.Light);
                if (old != null) w.S_RemoveProp(old);
                var lp = w.S_SpawnProp(light.id, q.v.transform.position, Quaternion.identity, false, q.id, (int)EquipType.Light);
                yield return new WaitForSeconds(0.25f);
                var line = q.v.spec.shape == 0 ? null : TankShape.Outline(q.v.spec.shape, q.v.spec.size);
                float o = -9;
                foreach (var mf in lp.v.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.GetComponent<MeshRenderer>() == null || !mf.GetComponent<MeshRenderer>().enabled) continue;
                    var bb = mf.sharedMesh.bounds;
                    for (int e = 0; e < 4; e++)
                    {
                        var x = q.v.transform.InverseTransformPoint(
                            mf.transform.TransformPoint(
                                bb.center + new Vector3(bb.extents.x * (e % 2 * 2 - 1), 0, bb.extents.z * (e / 2 * 2 - 1))));
                        o = Mathf.Max(o, Mathf.Abs(x.x) - (line == null ? q.v.spec.size.x * 0.5f : TankShape.HalfWidth(line, x.z)));
                    }
                }
                over = Mathf.Max(over, o);
                shorter = Mathf.Max(shorter, q.v.spec.shape == 0 ? -o : 0);
                what += " " + (o * 1000f).ToString("F0");
            }
            Log("light bars: over the side by" + what + " mm" + Ok(over < 0.03f && shorter < 0.05f, "LIGHTBAR"));
            yield return Aerial(w.root.TransformPoint(new Vector3(0.5f, 2.1f, 17.6f)),
                w.root.TransformPoint(new Vector3(0.5f, 1.1f, 13.6f)), "f03_light_bars");
            for (int i = 1; i < spots.Count; i++) w.TestRemoveTank(spots[i].id);

            // 2) the figures next to a pole at camera height
            var row = new GameObject("Row").transform;
            row.SetParent(w.root, false);
            row.localPosition = new Vector3(-6f, 0, 14f);
            string eyes = "";
            float lo = 9, hi = 0;
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                var g = new GameObject("C" + i).transform;
                g.SetParent(row, false);
                g.localPosition = new Vector3(i * 1.1f, 0, 0);
                var rig = CharArt.Build(g, CharArt.PlayerLook(i), Layers.Default);
                rig.Fit(false);
                lo = Mathf.Min(lo, rig.EyeY);
                hi = Mathf.Max(hi, rig.EyeY);
                eyes += " " + rig.EyeY.ToString("F2");
            }
            var pole = new MB();
            pole.Box(new Vector3(5f, NetPlayer.EyeH, -0.35f), new Vector3(11.5f, 0.012f, 0.012f), Mats.Glow(Mats.C32("ff5040")));
            Mats.MakeObj("EyeLine", pole.ToMesh("eyeline"), Mats.Vertex, row, false);
            yield return Aerial(w.root.TransformPoint(new Vector3(-1f, 1.6f, 22f)), w.root.TransformPoint(new Vector3(-1f, 0.95f, 14f)),
                "f04_eye_heights");
            Log("camera " + NetPlayer.EyeH + " m, eyes" + eyes + Ok(lo > NetPlayer.EyeH * 0.82f && hi < NetPlayer.EyeH * 1.08f, "EYES"));
            Object.Destroy(row.gameObject);

            // 7) price cards: our own shelf and the stores
            int cards = 0;
            foreach (var pc in w.info.shelfTags) if (pc != null) cards++;
            int sc = 0;
            foreach (var sl in w.info.storeSlots) if (sl.card != null && sl.card.Text.Length > 0) sc++;
            yield return LookFrom(w.root.TransformPoint(new Vector3(-4.9f, 0.05f, 1.95f)),
                w.root.TransformPoint(new Vector3(-6.7f, 1.1f, 1.95f)));
            yield return new WaitForSeconds(0.3f);
            foreach (var (model, at0) in new[] { (PM.AirPump, 4), (PM.HeaterSmart, 5), (PM.LightReef, 7) })
            {
                var def = ItemDB.All.Find(d => d.model == model);
                if (def == null || at0 >= w.info.shelfSlots.Count) continue;
                var pr0 = w.S_SpawnProp(def.id, w.root.TransformPoint(new Vector3(-5.4f, 1f, 1.95f)), Quaternion.identity, false, -1, -1, 0,
                    0, -1, 0, NetBoot.LocalId);
                yield return new WaitForSeconds(0.25f);
                Cmd(x => x.B(TF.Cmd.Shelve).I(pr0.id).I(0).V(w.info.shelfSlots[at0].pos));
                yield return new WaitForSeconds(0.3f);
            }
            yield return Boot.Shot("f05_shelf_cards");
            yield return FaceSlot(StoreSlot(x => x.item >= 0 && x.store == 0), 1.2f);
            yield return Boot.Shot("f06_store_cards");
            Log("price cards: " + cards + " on our shelf, " + sc + " with a price in the stores" + Ok(cards > 0 && sc > 40, "CARDS"));

            // 6) gas and brake: she howls on the spot, then shoots off
            yield return BoardVan();
            var vd = VanDrive.I;
            var from = vd.Pos;
            vd.TestPlace(w.root.TransformPoint(new Vector3(-20f, 0, Locations.StreetZ - Locations.LaneOff)), w.root.eulerAngles.y - 90f);
            yield return new WaitForSeconds(0.6f);
            from = vd.Pos;
            In.FakeHold = Key.Space;
            In.FakeMove = new Vector2(0, 1);
            float top = 0;
            for (float k = 0; k < 1.9f; k += Time.deltaTime) { top = Mathf.Max(top, vd.Rpm); yield return null; }
            float moved = (vd.Pos - from).magnitude;
            string rp = VanPrompt();
            yield return Boot.Shot("f07_rev");
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.35f);
            float launch = vd.Speed;
            In.FakeMove = Vector2.zero;
            Log("rev: engine up to " + top.ToString("F2") + ", rolled " + moved.ToString("F2") + " m meanwhile, launch at "
                + launch.ToString("F1") + " m/s, prompt '" + rp + "'" + Ok(top > 0.9f && moved < 0.4f && launch > 4f, "REV"));
            // (brake alone still just brakes, gas alone still just drives)
            yield return new WaitForSeconds(2f);
            In.FakeHold = Key.Space;
            yield return new WaitForSeconds(1.2f);
            float idle = vd.Rpm;
            In.FakeHold = Key.None;
            Log("brake alone: engine " + idle.ToString("F2") + Ok(idle < 0.3f, "BRAKE"));
            yield return Finish(fbFail == 0 ? "FEEDBACK OK" : "FEEDBACK FAIL (" + fbFail + ")");
        }

        static string VanPrompt() => PlayerTools.I.prompt;

        /// <summary>-tf_test angling: the big lake: size, islands, spots, four boats; a whole catch with the rod (cast, wait, strike,
        /// reel), a fish that gets away when nobody holds the line, the ranger losing you behind an island. ANGLING OK / FAIL.</summary>
        public static IEnumerator Angling()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            fbFail = 0;
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[4];
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            Cmd(x => x.B(TF.Cmd.Night).B(1));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            var n = w.night;
            var info = w.info;
            var root = w.root;
            var lc = root.TransformPoint(info.lakeCenter);
            w.TestNoRanger = true;
            float apart = 99;
            int bad = 0;
            for (int i = 0; i < n.spots.Count; i++)
            {
                for (int j = 0; j < i; j++) apart = Mathf.Min(apart, (n.spots[i] - n.spots[j]).magnitude);
                var q = n.spots[i];
                if (w.OnLake(ref q, 0.95f, 2f, out _)) bad++;
            }
            Log("lake " + info.lakeA * 2 + " x " + info.lakeB * 2 + " m, " + info.islands.Count + " islands, " + info.boatPos.Count
                + " boats, " + n.spots.Count + " spots at least " + apart.ToString("F0") + " m apart, " + bad + " blocked"
                + Ok(info.lakeA >= 60 && info.islands.Count >= 5 && info.boatPos.Count == 4 && n.spots.Count >= 14 && bad == 0 && apart > 8,
                    "LAKE SIZE"));
            yield return LookFrom(root.TransformPoint(info.spawns[0]), lc + Vector3.up * 2f);
            yield return Boot.Shot("g01_arrival");
            yield return Aerial(lc + new Vector3(0, 62f, 78f), lc + new Vector3(0, 0, 6f), "g02_lake_from_above");
            yield return BoardBoat(2);
            var nv = NightView.I;
            Log("boat 3 of 4: driving " + NightView.Driving + Ok(NightView.Driving && n.boatDriver[2] == NetBoot.LocalId, "BOATS"));
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("g03_boat");
            In.FakeMove = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            // against an island
            var isl = info.islands[0];
            var ic = root.TransformPoint(new Vector3(isl.x, info.lakeY, isl.z));
            var dir = (lc - ic);
            dir.y = 0;
            dir = dir.sqrMagnitude < 1 ? Vector3.right : dir.normalized;
            nv.TestPlaceBoat(ic + dir * (isl.y + 9f), Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.3f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.4f);
            In.FakeMove = Vector2.zero;
            var bp = PlayerController.BoatSeat - ic;
            bp.y = 0;
            yield return Boot.Shot("g04_island");
            Log("full throttle at an island of " + isl.y.ToString("F1") + " m: stopped " + bp.magnitude.ToString("F1")
                + " m from its middle" + Ok(bp.magnitude > isl.y + 0.4f && bp.magnitude < isl.y + 14f, "ISLAND"));
            // three casts with the rod
            int landed = 0;
            float t0 = 0;
            for (int go = 0; go < 3; go++)
            {
                int best = -1;
                float bd = 1e9f;
                for (int i = 0; i < n.spots.Count; i++)
                {
                    float d = (n.spots[i] - PlayerController.BoatSeat).magnitude;
                    if (n.spotLeft[i] > 0 && d < bd) { bd = d; best = i; }
                }
                var sp = n.spots[best];
                var off = Quaternion.Euler(0, 70f * go + 20f, 0) * Vector3.forward;
                var bpos = sp - off * 8f;
                w.OnLake(ref bpos, 0.95f, 1.5f, out _);
                var to = sp - bpos;
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                nv.TestPlaceBoat(bpos, yaw + 40f);
                yield return new WaitForSeconds(0.5f);
                PlayerController.I.Teleport(PlayerController.BoatSeat, yaw, 9f);
                yield return new WaitForSeconds(0.4f);
                if (go == 0) { yield return Boot.Shot("g05_near_spot"); }
                int hot = HotOnMe();
                t0 = Time.time;
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return null;
                yield return null;
                float guard = 0;
                while (guard < 4f && !(nv.TestFs == 1 && nv.TestOnSpot && guard > 0.45f))
                {
                    guard += Time.deltaTime;
                    yield return null;
                }
                if (go == 0) yield return Boot.Shot("g06_charge");
                guard = 0;
                while (guard < 3f && !nv.TestOnSpot) { guard += Time.deltaTime; yield return null; }
                In.FakeLMB = false;
                nv.TestAuto = true;
                yield return new WaitForSeconds(0.28f);
                if (go == 0) yield return Boot.Shot("g07_fly");
                int spot = -1, tier = -1;
                bool sWait = false, sBite = false, sReel = false, sLand = false;
                float reel0 = 0, reelT = 0;
                for (float k = 0; k < 26f && nv.TestFs != 0; k += Time.deltaTime)
                {
                    int f = nv.TestFs;
                    if (nv.TestSpot >= 0) spot = nv.TestSpot;
                    if (f == 3 && !sWait)
                    {
                        sWait = true;
                        yield return new WaitForSeconds(0.5f);
                        if (go == 0) yield return Boot.Shot("g08_wait");
                    }
                    if (f == 4 && !sBite)
                    {
                        sBite = true;
                        if (go == 0) yield return Boot.Shot("g09_bite");
                    }
                    if (f == 5)
                    {
                        tier = nv.TestTier;
                        if (!sReel) { sReel = true; reel0 = Time.time; }
                        reelT = Time.time - reel0;
                        if (go == 0 && reelT > 1.3f && reelT < 1.4f) yield return Boot.Shot("g10_reel");
                    }
                    if (f == 6 && !sLand)
                    {
                        sLand = true;
                        yield return new WaitForSeconds(0.3f);
                        if (go == 0) yield return Boot.Shot("g11_land");
                    }
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
                int got = HotOnMe() - hot;
                if (got > 0) landed++;
                Log("cast " + go + ": spot " + spot + ", bite " + sBite + ", fight " + reelT.ToString("F1") + " s (tier " + tier
                    + "), landed " + sLand + ", fish " + got + ", " + (Time.time - t0).ToString("F1") + " s in all, '" + nv.TestMsg + "'");
            }
            Log("landed " + landed + " of 3" + Ok(landed >= 2, "ROD"));
            // nobody at the reel: the fish gets away and nothing is caught
            {
                int best = -1;
                float bd = 1e9f;
                for (int i = 0; i < n.spots.Count; i++)
                {
                    float d = (n.spots[i] - PlayerController.BoatSeat).magnitude;
                    if (n.spotLeft[i] > 0 && d < bd) { bd = d; best = i; }
                }
                var sp = n.spots[best];
                var bpos = sp - Vector3.forward * 8f;
                w.OnLake(ref bpos, 0.95f, 1.5f, out _);
                var to = sp - bpos;
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                nv.TestPlaceBoat(bpos, yaw);
                yield return new WaitForSeconds(0.4f);
                PlayerController.I.Teleport(PlayerController.BoatSeat, yaw, 9f);
                yield return new WaitForSeconds(0.3f);
                int hot = HotOnMe();
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return null;
                yield return null;
                float guard = 0;
                while (guard < 4f && !(nv.TestOnSpot && guard > 0.3f)) { guard += Time.deltaTime; yield return null; }
                In.FakeLMB = false;
                for (float k = 0; k < 12f && nv.TestFs != 4; k += Time.deltaTime) yield return null;
                nv.TestAuto = true;
                for (float k = 0; k < 1f && nv.TestFs == 4; k += Time.deltaTime) yield return null;
                nv.TestAuto = false;
                bool fought = nv.TestFs == 5;
                for (float k = 0; k < 9f && nv.TestFs != 0; k += Time.deltaTime) yield return null;
                Log("hands off: fought " + fought + ", then '" + nv.TestMsg + "', fish " + (HotOnMe() - hot)
                    + Ok(fought && nv.TestFs == 0 && HotOnMe() == hot, "SLIP"));
            }
            // the server doesn't take a catch from across the lake
            {
                int far = -1;
                float fd = 0;
                for (int i = 0; i < n.spots.Count; i++)
                {
                    float d = (n.spots[i] - PlayerController.BoatSeat).magnitude;
                    if (n.spotLeft[i] > 0 && d > fd) { fd = d; far = i; }
                }
                int hot = HotOnMe();
                int fs = far;
                Cmd(x => x.B(TF.Cmd.Poach).I(fs).B(2).B(100));
                yield return new WaitForSeconds(0.5f);
                Log("a catch claimed from " + fd.ToString("F0") + " m away: " + (HotOnMe() - hot) + " fish"
                    + Ok(HotOnMe() == hot, "RANGE"));
            }
            // the ranger: sees you, chases, loses you behind an island
            w.TestNoRanger = false;
            for (int k = 0; k < 60 && n.alarm != NightState.Alarm; k++)
            {
                var bd2 = Quaternion.Euler(0, n.lightYaw, 0) * Vector3.forward;
                nv.TestPlaceBoat(n.patrolPos + bd2 * 12f, n.lightYaw + 180);
                yield return new WaitForSeconds(0.1f);
            }
            bool alarm = n.alarm == NightState.Alarm;
            PlayerController.I.Teleport(PlayerController.BoatSeat, n.lightYaw + 180, 2f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("g12_ranger");
            Log("in the beam at 12 m: alarm " + alarm + Ok(alarm, "BEAM"));
            yield return Finish(fbFail == 0 ? "ANGLING OK" : "ANGLING FAIL (" + fbFail + ")");
        }

        /// <summary>-tf_test rack: the heist: three buckets with fish go on the van's loot shelf, one comes off again, all the fish
        /// come home. RACK OK / FAIL.</summary>
        public static IEnumerator RackTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            fbFail = 0;
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[4];
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            HUD.CloseAllPopups();
            Cmd(x => x.B(TF.Cmd.Night).B(2));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            w.heistBlind = true;
            var info = w.info;
            var root = w.root;
            var van = root.TransformPoint(info.van);
            var spawn = root.TransformPoint(info.spawns[0]);
            var stand = van + (spawn - van).normalized * 2.6f;
            stand.y = spawn.y + 0.05f;
            var ids = new List<int>();
            var rng = new System.Random(4);
            for (int i = 0; i < 3; i++)
            {
                yield return LookFrom(stand, van + Vector3.up * 0.8f);
                var bk = w.S_SpawnProp(ItemDB.Bucket, stand + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 100,
                    NetBoot.LocalId);
                yield return new WaitForSeconds(0.3f);
                for (int k = 0; k <= i; k++)
                    w.S_SpawnFish(FishDB.Roll(rng, Water.Fresh, 1f, false, false).id, FC.Bucket, bk.id, bk.T.position, 0, false, false,
                        true, true);
                yield return new WaitForSeconds(0.3f);
                if (i == 0)
                {
                    Log("prompt at the van: '" + PlayerTools.I.prompt + "'");
                    yield return Boot.Shot("h01_bucket_in_hand");
                }
                Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
                yield return new WaitForSeconds(0.5f);
                ids.Add(bk.id);
            }
            int on = 0;
            foreach (int id in ids) if (w.props.TryGetValue(id, out var p) && p.holder == World.NoOne)
                for (int k = 0; k < World.RackSpots; k++) if ((p.T.position - w.RackSpot(k)).magnitude < 0.1f)
                {
                    on++;
                    break;
                }
            yield return LookFrom(stand + root.right * 0.6f, w.RackSpot(1));
            yield return Boot.Shot("h02_loot_shelf");
            Log("buckets on the shelf " + on + " of 3, hands free " + (w.HeldBy(NetBoot.LocalId) == null)
                + Ok(on == 3 && w.HeldBy(NetBoot.LocalId) == null, "STOW"));
            // take one down again
            int first = ids[0];
            Cmd(x => x.B(TF.Cmd.Hold).I(first));
            yield return new WaitForSeconds(0.5f);
            bool mine = w.props[first].holder == NetBoot.LocalId;
            Log("took one back: " + mine + Ok(mine, "TAKE BACK"));
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(0.5f);
            HUD.PopupLog = "";
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(3f);
            int home = HotOnMe();
            Log("drove home: loc " + w.locId + ", fish that came along " + home + " of 6, popup '" + HUD.PopupLog + "'"
                + Ok(w.locId == 0 && home == 6, "HOME"));
            yield return Boot.Shot("h03_home");
            yield return Finish(fbFail == 0 ? "RACK OK" : "RACK FAIL (" + fbFail + ")");
        }

        // ---- two players (TF_MODE=lake TF_TIMEOUT=150 Tools/lan.sh): the host fishes, the guest watches from the next boat; then
        //      at the villa both stow their own bucket on the van and all the fish come home
        static IEnumerator StowMine(World w)
        {
            var info = w.info;
            var root = w.root;
            var van = root.TransformPoint(info.van);
            var spawn = root.TransformPoint(info.spawns[0]);
            var stand = van + (spawn - van).normalized * 2.6f;
            stand.y = spawn.y + 0.05f;
            yield return LookFrom(stand + root.right * (NetBoot.LocalId == 0 ? 0.5f : -0.5f), van + Vector3.up * 0.8f);
            for (float k = 0; k < 8f && w.HeldBy(NetBoot.LocalId) == null; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(0.8f);
        }

        static int OnRack(World w)
        {
            int on = 0;
            foreach (var p in w.props.Values) if (p.def.model == PM.Bucket && p.holder == World.NoOne)
                for (int k = 0; k < World.RackSpots; k++) if ((p.T.position - w.RackSpot(k)).magnitude < 0.1f)
                {
                    on++;
                    break;
                }
            return on;
        }

        public static IEnumerator LakeHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(8);
            fbFail = 0;
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            w.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[4];
            w.S_Meta();
            w.Flush();
            for (float k = 0; k < 40f && NetPlayer.All.Count < 2; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            Cmd(x => x.B(TF.Cmd.Night).B(1));
            yield return new WaitForSeconds(3f);
            w.TestNoRanger = true;
            HUD.CloseAllPopups();
            yield return new WaitForSeconds(0.4f);
            yield return BoardBoat(2);
            var nv = NightView.I;
            var n = w.night;
            Log("host: in the boat " + NightView.Driving + ", popup log '" + HUD.PopupLog + "', cursor free " + UIState.CursorFree);
            int best = 0;
            float bd = 1e9f;
            for (int i = 0; i < n.spots.Count; i++)
            {
                float d = (n.spots[i] - PlayerController.BoatSeat).magnitude;
                if (d < bd) { bd = d; best = i; }
            }
            var sp = n.spots[best];
            var bpos = sp + Vector3.forward * 8f;
            w.OnLake(ref bpos, 0.95f, 1.5f, out _);
            var to = sp - bpos;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            nv.TestPlaceBoat(bpos, yaw + 40f);
            yield return new WaitForSeconds(4f);
            PlayerController.I.Teleport(PlayerController.BoatSeat, yaw, 9f);
            yield return new WaitForSeconds(0.5f);
            for (int go = 0; go < 2; go++)
            {
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return null;
                yield return null;
                float guard = 0;
                while (guard < 4f && !(nv.TestFs == 1 && nv.TestOnSpot && guard > 0.45f))
                {
                    guard += Time.deltaTime;
                    yield return null;
                }
                In.FakeLMB = false;
                nv.TestAuto = true;
                for (float k = 0; k < 26f && (k < 1f || nv.TestFs != 0); k += Time.deltaTime) yield return null;
                nv.TestAuto = false;
                yield return new WaitForSeconds(0.8f);
                Log("host: cast " + go + " '" + nv.TestMsg + "', prompt '" + PlayerTools.I.prompt + "', blocked " + In.Blocked);
            }
            int hot = HotOnMe();
            Log("host: caught " + hot + " fish" + Ok(hot > 0, "LAKEHOST"));
            yield return new WaitForSeconds(2f);
            w.FinishJob();
            yield return new WaitForSeconds(3.5f);
            HUD.CloseAllPopups();
            Log("host: home again at loc " + w.locId);
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.hot) f.hot = false;
            Cmd(x => x.B(TF.Cmd.Night).B(2));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            w.heistBlind = true;
            var rng = new System.Random(4);
            int put = 0;
            foreach (var np in NetPlayer.All)
            {
                var bk = w.S_SpawnProp(ItemDB.Bucket, np.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 100,
                    np.OwnerClientId);
                for (int k = 0; k < 2; k++, put++)
                    w.S_SpawnFish(FishDB.Roll(rng, Water.Fresh, 1f, false, false).id, FC.Bucket, bk.id, bk.T.position, 0, false, false,
                        true, true);
            }
            w.Flush();
            yield return StowMine(w);
            for (float k = 0; k < 6f && OnRack(w) < 2; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            yield return LookFrom(PlayerController.I.transform.position, w.RackSpot(0));
            yield return Boot.Shot("lh2_both_buckets");
            int rack = OnRack(w);
            yield return new WaitForSeconds(2.5f);
            int hot0 = 0;
            foreach (var f in w.fish.Values) if (World.IsLoot(f)) hot0++;
            yield return LookFrom(w.root.TransformPoint(w.info.spawns[0]), w.root.TransformPoint(w.info.van));
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Van).I(0));
            yield return new WaitForSeconds(4f);
            int hot1 = 0;
            foreach (var f in w.fish.Values) if (f.hot && f.a.state != FishState.Dead) hot1++;
            Log("host: " + rack + " buckets on the van, loot " + hot0 + " -> " + hot1 + " at home (loc " + w.locId + ")"
                + Ok(rack == 2 && put == 4 && hot0 == hot1 && w.locId == 0, "RACKHOST"));
            Log(fbFail == 0 ? "LAKELAN HOST OK" : "LAKELAN HOST FAIL");
            yield return new WaitForSeconds(3f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator LakeJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            fbFail = 0;
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var w = World.I;
            for (float k = 0; k < 30f && !Locations.IsNight(w.locId); k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            yield return new WaitForSeconds(0.4f);
            yield return BoardBoat(0);
            var nv = NightView.I;
            NetPlayer hp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) hp = p;
            yield return new WaitForSeconds(2.5f);
            var at = hp.transform.position + new Vector3(3.6f, 0, -1.5f);
            w.OnLake(ref at, 0.95f, 1.5f, out _);
            nv.TestPlaceBoat(at, 0);
            yield return new WaitForSeconds(0.4f);
            int seen = 0;
            bool shotW = false, shotR = false, shotL = false;
            float t0 = 0;
            while (t0 < 60f && w != null && w.locId == Jobs.LakeLoc && !(nv.TestLeaps > 0 && shotL && t0 > 25f))
            {
                t0 += Time.deltaTime;
                int st = nv.TestLine(hp.OwnerClientId);
                seen |= 1 << st;
                PlayerController.I.LookAtPoint(hp.transform.position + new Vector3(0, 1.3f, -1.6f));
                if (st == 3 && !shotW)
                {
                    shotW = true;
                    yield return new WaitForSeconds(0.6f);
                    yield return Boot.Shot("lj1_rod_waits");
                }
                if (st == 5 && !shotR)
                {
                    shotR = true;
                    yield return new WaitForSeconds(0.7f);
                    yield return Boot.Shot("lj2_fight");
                }
                if (nv.TestLeaps > 0 && !shotL)
                {
                    shotL = true;
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("lj3_leap");
                }
                yield return null;
            }
            Log("client: saw the host charge " + ((seen & 2) != 0) + ", fly " + ((seen & 4) != 0) + ", wait " + ((seen & 8) != 0)
                + ", fight " + ((seen & 32) != 0) + ", " + nv.TestLeaps + " fish leaping"
                + Ok((seen & 8) != 0 && (seen & 32) != 0 && nv.TestLeaps > 0, "LAKEJOIN"));
            for (float k = 0; k < 40f && w.locId != Jobs.HeistLoc; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            yield return StowMine(w);
            for (float k = 0; k < 6f && OnRack(w) < 2; k += Time.deltaTime) yield return null;
            int rack = OnRack(w);
            Log("client: " + rack + " buckets on the van, hands free " + (w.HeldBy(NetBoot.LocalId) == null)
                + Ok(rack == 2 && w.HeldBy(NetBoot.LocalId) == null, "RACKJOIN"));
            for (float k = 0; k < 20f && w != null && w.locId != 0; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.5f);
            Log("client: home at loc " + (w != null ? w.locId : -1));
            Log(fbFail == 0 ? "LAKELAN JOIN OK" : "LAKELAN JOIN FAIL");
            for (float k = 0; k < 10f && NetGame.I != null; k += Time.deltaTime) yield return null;
            Application.Quit();
        }
    }
}

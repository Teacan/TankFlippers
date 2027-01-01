using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The town: plots, streets, driving, stores, jobs in town.</summary>
    public static partial class TestBot
    {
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
                int stuck = 0, all = 0, gates = 0;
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
                    if (d.IsGate && gates++ % 12 != 0) continue; // (hundreds of garden gates, all alike)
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

        // ================================================================== town: drive, shop, repair, custom tank
        static IEnumerator Aerial(Vector3 pos, Vector3 target, string shot)
        {
            PlayerController.ViewPos = pos;
            PlayerController.ViewRot = Quaternion.LookRotation(target - pos);
            PlayerController.ViewOn = true;
            // (no arm and no signs in front of the view)
            int mask = Boot.Cam.cullingMask;
            Boot.Cam.cullingMask &= ~(1 << Layers.ViewModel);
            HUD.I.canvas.enabled = false;
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot(shot);
            HUD.I.canvas.enabled = true;
            Boot.Cam.cullingMask = mask;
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
                // (somebody buying a fish in the shop at home meanwhile would spoil the sum)
                w.TestHoldNpc = true;
                yield return null;
                int m0 = Meta.I.money;
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(fslot));
                yield return new WaitForSeconds(0.4f);
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(fslot));
                yield return new WaitForSeconds(0.4f);
                w.TestHoldNpc = false;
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
    }
}

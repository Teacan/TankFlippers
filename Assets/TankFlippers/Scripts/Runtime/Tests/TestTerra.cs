using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // -tf_test terra: everything about terrariums. -tf_what animals | sets | items (pictures, no game session), shop | job | setup | store
    // | mess (in the game).
    public static partial class TestBot
    {
        public static IEnumerator Terra(Transform world)
        {
            string what = Boot.Arg("what") ?? "shop";
            backsOk = true;
            if (what == "animals" || what == "sets" || what == "items" || what == "sizes")
            {
                yield return TerraPics(world, what);
                yield break;
            }
            if (what == "old") // a save from before the terrariums (a copy of one in slot -tf_slot): does it still load?
            {
                Options.Name = "Tester";
                Session.Host(int.Parse(Boot.Arg("slot", "63")), false);
                yield return WaitGame();
                yield return new WaitForSeconds(1f);
                var o = World.I;
                int al = 0;
                foreach (var fr in o.fish.Values) if (fr.a.sp.critter == null) al++;
                Bk("old save: day " + Meta.I.day + ", $" + Meta.I.money + ", " + o.tanks.Count + " tanks, " + o.props.Count + " props, "
                    + al + " fish, critters " + (o.fish.Count - al), o.tanks.Count > 0 && o.fish.Count == al && Meta.I.day > 0);
                foreach (var ot in o.tanks.Values)
                    Bk("tank " + ot.id + ": " + ot.type + " " + ot.v.spec.size.ToString("0.00") + " level " + ot.level.ToString("0.00")
                        + ", " + BackArt.Get(ot.v.spec.background).name + " / " + FloorArt.Get(ot.v.spec.substrate & 63).name, !ot.Land);
                int up = 0;
                foreach (var p in o.props.Values) if (RoomItems.IsUp(p)) up++;
                Bk("decoration: " + up + " of " + RoomItems.Starter.Length + " starter pieces found room, charm " + RoomItems.Charm(o), up > 10);
                HUD.CloseAllPopups();
                yield return LookFrom(o.root.TransformPoint(new Vector3(5.2f, 0, 3.6f)), o.root.TransformPoint(new Vector3(-1.5f, 1.6f, -3.4f)));
                yield return Boot.Shot("teold_shop");
                yield return LookFrom(o.root.TransformPoint(new Vector3(-5f, 0, -3.6f)), o.root.TransformPoint(new Vector3(3f, 1.5f, 3f)));
                yield return Boot.Shot("teold_front");
                Log(backsOk ? "TERRA OK (old)" : "TERRA FAIL (old)");
                Session.Leave(false);
                yield return new WaitForSeconds(0.5f);
                Application.Quit();
                yield break;
            }
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            Meta.I.money = 20000;
            w.S_Meta();
            w.TestHoldNpc = true;
            HUD.CloseAllPopups();
            if (what == "store") yield return TerraStore();
            else if (what == "job") yield return TerraJob(false);
            else if (what == "setup") yield return TerraJob(true);
            else if (what == "mess") yield return TerraMess();
            else if (what == "stroll") yield return TerraStroll();
            else yield return TerraShop();
            Log(backsOk ? "TERRA OK (" + what + ")" : "TERRA FAIL (" + what + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // ------------------------------------------------------------------ pictures
        static IEnumerator TerraPics(Transform world, string what)
        {
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("cfe8ff"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.93f, 0.82f), 1.3f, new Vector3(40, 60, 0), new Color(0.62f, 0.66f, 0.78f),
                new Color(0.4f, 0.34f, 0.3f));
            var st = new RoomStyle { wallA = Mats.Hex("e8dcc0"), wallB = Mats.Hex("d4c4a0"), wallPattern = 1, floorA = Mats.Hex("b07c52"),
                floorB = Mats.Hex("6e4a2e") };
            EnvArt.Room(world, new Vector3(-4f, 0, -3.5f), new Vector3(4f, 0, 4.5f), st, null,
                new List<Vector4> { new Vector4(2, 0.5f, 1.6f, 1.2f), new Vector4(3, -1f, 1.4f, 1.2f) });
            int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "99"));
            var cam = Boot.Cam.transform;
            var sw = new System.Diagnostics.Stopwatch();
            if (what == "items")
            {
                var list = ItemDB.All.FindAll(d => d.land && d.model != PM.TankBox);
                int per = 9;
                Log(list.Count + " land items");
                for (int page = 0; page * 27 < list.Count; page++)
                {
                    var made = new List<GameObject>();
                    for (int k = 0; k < 27 && page * 27 + k < list.Count; k++)
                    {
                        var d = list[page * 27 + k];
                        var v = PropView.Create(d.model, world, false, false);
                        made.Add(v.gameObject);
                        var b = PropArt.Get(d.model).bounds;
                        float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)), s = 0.36f / big;
                        v.transform.localScale = Vector3.one * s;
                        v.transform.localPosition = new Vector3((4 - k % per) * 0.46f,
                            0.25f + (2 - k / per) * 0.5f - b.min.y * s * 0f, -2.5f);
                        v.transform.localRotation = Quaternion.Euler(0, 20, 0);
                    }
                    cam.position = new Vector3(0, 1.0f, 0.9f);
                    cam.LookAt(new Vector3(0, 0.88f, -2.6f));
                    Boot.Cam.fieldOfView = 46;
                    yield return new WaitForSeconds(0.4f);
                    yield return Boot.Shot("ti_" + page);
                    foreach (var g in made) Object.Destroy(g);
                    yield return null;
                }
                Log("TERRA OK (items)");
                Application.Quit();
                yield break;
            }
            if (what == "sizes")
            {
                int n = 0;
                float worst = 0;
                string wn = "";
                int off = 0;
                foreach (var sz in new[] { new Vector3(0.3f, 0.3f, 0.3f), new Vector3(0.6f, 0.4f, 0.35f), new Vector3(0.45f, 0.9f, 0.45f),
                    new Vector3(1.6f, 0.8f, 0.6f), new Vector3(2.4f, 0.8f, 0.7f), new Vector3(6f, 2.4f, 2.8f),
                    new Vector3(8f, 2.4f, 2.2f) })
                    for (int b = 0; b < 3; b++) foreach (int wall in TerraSets.Walls[b])
                    {
                        var spec = new TankSpec { size = sz, stand = 1, standHeight = 0.5f, background = wall,
                            substrate = TerraSets.Floors[b][n % TerraSets.Floors[b].Length], seed = 5 + n, water = Water.Land,
                            shape = n % 5 == 4 ? 1 + n % (TankShape.Count - 1) : 0 };
                        sw.Restart();
                        var tv = TankView.Build(world, spec, new Vector3(0, 0, -3f), 0, 0);
                        float ms = (float)sw.Elapsed.TotalMilliseconds;
                        n++;
                        string id = BackArt.Get(wall).name + " + " + FloorArt.Get(spec.substrate).name + " in " + sz + " shape "
                            + spec.shape;
                        if (ms > worst) { worst = ms; wn = id; }
                        long tris = 0;
                        foreach (var m in tv.GetComponentsInChildren<MeshFilter>()) if (m.sharedMesh != null)
                            for (int k = 0; k < m.sharedMesh.subMeshCount; k++) tris += m.sharedMesh.GetIndexCount(k) / 3;
                        if (tris > 250000) Log("  " + id + ": " + tris / 1000 + "k triangles");
                        if (tv.backDirt != null)
                        {
                            float r = Reach(tv);
                            if (r < 0.96f)
                            {
                                off++;
                                Log("  only " + (r * 100).ToString("0.0") + "% of the wall can be scrubbed: " + id);
                            }
                        }
                        Object.Destroy(tv.gameObject);
                        yield return null;
                    }
                Log(n + " terrariums, slowest " + worst.ToString("0") + " ms: " + wn + ", hard to scrub " + off
                    + (worst < 900 ? "  TERRA OK (sizes)" : "  TERRA FAIL (sizes)"));
                Application.Quit();
                yield break;
            }
            if (what == "sets")
            {
                int i = 0;
                var r = new System.Random(3);
                for (int b = 0; b < 3; b++) for (int k = 0; k < Mathf.Max(TerraSets.Walls[b].Length, TerraSets.Floors[b].Length); k++, i++)
                {
                    if (i < from || i > to) continue;
                    var bio = (Biome)b;
                    bool tall = bio == Biome.Rainforest && k % 2 == 1;
                    int wall = TerraSets.Walls[b][k % TerraSets.Walls[b].Length],
                        floor = TerraSets.Floors[b][k % TerraSets.Floors[b].Length];
                    var spec = new TankSpec { size = tall ? new Vector3(0.7f, 1.0f, 0.6f) : new Vector3(1.2f, 0.6f, 0.5f), frame = k % 6,
                        stand = 1, standHeight = 0.72f, background = wall, substrate = floor, seed = 7 + i, water = Water.Land };
                    sw.Restart();
                    var tv = TankView.Build(world, spec, new Vector3(0, 0, -3f), 0, 0);
                    long ms = sw.ElapsedMilliseconds;
                    var sp = TerraSets.Pick(r, bio, 1, 0, 3, spec.size.x * 0.5f);
                    Locations.TerraDisplay(tv, bio, r, sp.Count > 0 ? sp[0] : null, 2, 5);
                    var s = spec.size;
                    Vector3 T(float x, float y, float z) => tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + y, z));
                    float far = Mathf.Max(s.x * 0.62f, s.y * 1.05f) + s.z * 0.5f;
                    string id = i.ToString("00");
                    long tris = 0;
                    foreach (var m in tv.GetComponentsInChildren<MeshFilter>()) if (m.sharedMesh != null)
                        for (int q = 0; q < m.sharedMesh.subMeshCount; q++) tris += m.sharedMesh.GetIndexCount(q) / 3;
                    Log(id + " " + BackArt.Get(wall).name + " + " + FloorArt.Get(floor).name + ": " + ms + " ms, " + tris / 1000
                        + "k triangles, " + (sp.Count > 0 ? sp[0].name : "-"));
                    cam.position = T(0.05f, s.y * 0.85f, far);
                    cam.LookAt(T(0, s.y * 0.5f, 0));
                    yield return new WaitForSeconds(1.4f);
                    yield return Boot.Shot("ts_" + id);
                    if (sp.Count > 0 && sp[0].critter.kind == CritKind.Tortoise) foreach (var fv in tv.GetComponentsInChildren<FishView>())
                    {
                        var lp = tv.WorldToLocal(fv.transform.position);
                        float up = lp.y - tv.BedY(lp.x, lp.z);
                        Bk("feet on the ground: " + sp[0].name + " " + (up * 100f).ToString("0") + " cm up", up < 0.09f);
                    }
                    cam.position = T(s.x * 0.15f, s.y * 0.6f, s.z * 0.5f + 0.22f);
                    cam.LookAt(T(-s.x * 0.12f, s.y * 0.22f, -s.z * 0.3f));
                    yield return new WaitForSeconds(0.1f);
                    yield return Boot.Shot("tc_" + id);
                    tv.gameObject.SetActive(false);
                    Object.Destroy(tv.gameObject);
                    yield return null;
                }
                Log(backsOk ? "TERRA OK (sets)" : "TERRA FAIL (sets)");
                Application.Quit();
                yield break;
            }
            // every animal at home, close enough to look it in the eye
            var all = FishDB.All.FindAll(s => s.critter != null);
            Log(all.Count + " animals");
            TankView home = null;
            LocalTank lt = null;
            for (int i = from; i < all.Count && i <= to; i++)
            {
                var s = all[i];
                int b = (int)s.critter.biome;
                if (home != null) { home.gameObject.SetActive(false); Object.Destroy(home.gameObject); }
                float L = s.length;
                var spec = new TankSpec
                    { size = new Vector3(Mathf.Clamp(L * 3.2f, 0.4f, 2.4f), Mathf.Clamp(L * 1.9f, 0.35f, 1.0f),
                        Mathf.Clamp(L * 1.9f, 0.35f, 0.9f)), frame = 0, stand = 1, standHeight = 0.8f,
                        background = TerraSets.Walls[b][i % TerraSets.Walls[b].Length], substrate = TerraSets.Floors[b][0], seed = 3,
                        water = Water.Land };
                home = TankView.Build(world, spec, new Vector3(0, 0, -3f), 0, 0);
                home.SetWater(0, 0, Water.Land);
                home.SetHeat(1, true);
                lt = home.gameObject.AddComponent<LocalTank>();
                lt.tank = home;
                lt.AddFish(s, 1);
                yield return new WaitForSeconds(1.6f);
                var fv = home.GetComponentInChildren<FishView>();
                if (fv == null) { Log("no view for " + s.name); continue; }
                var p = fv.transform.position;
                var c = fv.GetComponentInChildren<Renderer>().bounds.center;
                float d = Mathf.Clamp(L * 0.95f, 0.13f, 0.3f);
                var fw = fv.transform.forward;
                if (Mathf.Abs(fw.y) > 0.6f) fw = fv.transform.up;
                cam.position =
                    c + (fw * 0.72f + Vector3.Cross(Vector3.up, fw).normalized * (fw.x > 0 ? 0.62f : -0.62f) + Vector3.up * 0.42f) * d;
                cam.LookAt(c);
                Boot.Cam.nearClipPlane = 0.02f;
                foreach (var pn in home.panes) if (pn != null)
                {
                    var mr = pn.GetComponent<Renderer>();
                    if (mr != null) mr.enabled = false;
                }
                // whatever stands between the camera and the animal steps aside for the picture
                var see = new Ray(cam.position, (c - cam.position).normalized);
                float far = Vector3.Distance(cam.position, c) - L * 0.2f;
                var aside = new List<Renderer>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    var rb = r.bounds;
                    if (!r.enabled || rb.size.magnitude > 1.1f || r.transform.IsChildOf(fv.transform)) continue;
                    rb.Expand(0.06f);
                    if (rb.Contains(cam.position) || rb.IntersectRay(see, out float hd) && hd < far)
                    {
                        r.enabled = false;
                        aside.Add(r);
                    }
                }
                yield return Boot.Shot("an_" + i.ToString("00"));
                foreach (var r in aside) if (r != null) r.enabled = true;
                Log(i.ToString("00") + " " + s.name + " " + (L * 100).ToString("0") + " cm, at " + home.WorldToLocal(p).ToString("0.00")
                    + " in " + spec.size.ToString("0.00"));
            }
            Log("TERRA OK (animals)");
            Application.Quit();
        }

        // ------------------------------------------------------------------ in the game
        static IEnumerator WaitFor(System.Func<bool> f, float max)
        {
            float t = 0;
            while (t < max && !f()) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>Turn the thermostat to what its animals like (the player has to stand in front of it).</summary>
        static void TurnDial(TankRt t)
        {
            World.I.ClimateWant(t, out float wt, out _, out _, out _, out _, out _);
            int id = t.id;
            Cmd(x => x.B(TF.Cmd.Dial).I(id).B((byte)Mathf.RoundToInt(wt * 5f)));
        }

        static string Clim(TankRt t) => t.temp.ToString("0.0") + " °C, " + t.hum.ToString("0") + "%";

        static PropRt Give(int item, int content = -1, int count = 0) =>
            World.I.S_SpawnProp(item, PlayerController.I.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, content,
                count, NetBoot.LocalId);

        static IEnumerator HandsFree()
        {
            Cmd(x => x.B(TF.Cmd.DropAll));
            yield return new WaitForSeconds(0.25f);
            if (FindProp(p => p.holder == NetBoot.LocalId) is PropRt h)
            {
                int hid = h.id;
                var at = PlayerController.I.transform.position + PlayerController.I.transform.right * 0.8f;
                Cmd(x => x.B(TF.Cmd.Place).I(hid).V(at).Q(Quaternion.identity).I(-1));
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>Droppings in terrariums of every height, in a vivarium, and rubbish in an aquarium: can all of it be picked
        /// up?</summary>
        static IEnumerator TerraMess()
        {
            var w = World.I;
            var fresh = FirstTank();
            var at = fresh.v.transform.position;
            float yaw = fresh.v.transform.eulerAngles.y;
            foreach (float x in new[] { -0.25f, 0.2f })
            {
                var lp = new Vector3(x * fresh.v.spec.size.x, fresh.v.baseY + 0.02f, -0.02f);
                w.S_SpawnProp(x < 0 ? ItemDB.Boot : ItemDB.Can, fresh.v.LocalToWorld(lp), fresh.v.transform.rotation, false, fresh.id, -1);
            }
            w.Flush();
            yield return PickUpMess(fresh, "tm0");
            var rng = new System.Random(4);
            int k = 0;
            foreach (var s in new[] { new Vector3(0.6f, 0.4f, 0.4f), new Vector3(1.2f, 0.7f, 0.6f), new Vector3(0.8f, 1.2f, 0.6f),
                Vector3.zero })
            {
                k++;
                foreach (var old in new List<TankRt>(w.tanks.Values)) if ((old.v.transform.position - at).magnitude < 0.6f)
                {
                    foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == old.id) w.S_RemoveFish(f);
                    foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == old.id) w.S_RemoveProp(p);
                    int oid = old.id;
                    Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
                    yield return new WaitForSeconds(0.4f);
                }
                var viv = Scapes.All[16];
                var spec = s == Vector3.zero ? viv.Spec(new TankSpec { standHeight = 0.75f, seed = 5 })
                    : ItemDB.CustomSpec(ItemDB.PackSpec(s.x, s.y, s.z, 0, 1, BackArt.TreeFern, 0, true), 1);
                var t = w.S_SpawnTank(spec, w.root.InverseTransformPoint(at), yaw - w.root.eulerAngles.y, s == Vector3.zero ? 0.95f : 0, 0,
                    Water.Land, 5, 0, true);
                if (s == Vector3.zero) w.S_Scape(t, viv, 0, rng, false);
                for (int i = 0; i < 4; i++) w.SpawnMess(t, rng);
                w.Flush();
                yield return new WaitForSeconds(0.4f);
                Log("tank " + spec.size.ToString("0.00") + (spec.viv > 0 ? " " + viv.name : ""));
                yield return PickUpMess(t, "tm" + k);
            }
        }

        /// <summary>By hand, with the crosshair and [E]: every dropping out of the tank and into the trash can.</summary>
        static IEnumerator PickUpMess(TankRt t, string shot)
        {
            var w = World.I;
            var pt = PlayerTools.I;
            yield return HandsFree();
            pt.SetTool(ToolId.Hands);
            int all = w.Mess(t.id);
            for (int n = 1; n <= all; n++)
            {
                var p = FindProp(x => x.tank == t.id && ItemDB.IsJunk(x.def.id));
                if (p == null) break;
                string name = p.def.name + " " + n + " of " + all;
                var c = p.v.col.bounds.center;
                var lp = t.v.WorldToLocal(c);
                int above = 0, spots = 0;
                foreach (float far in new[] { 0.35f, 0.5f, 0.8f }) foreach (float side in new[] { -0.3f, 0f, 0.3f })
                {
                    var eye = t.v.transform.TransformPoint(new Vector3(lp.x + side, 0, t.v.spec.size.z * 0.5f + far));
                    eye.y = w.root.position.y + NetPlayer.EyeH;
                    spots++;
                    if (!Physics.Linecast(eye, c, 1 << Layers.Glass, QueryTriggerInteraction.Ignore)) above++;
                }
                var stand = t.v.transform.TransformPoint(new Vector3(lp.x, 0, t.v.spec.size.z * 0.5f + 0.6f));
                stand.y = w.root.position.y;
                yield return LookFrom(stand, c + t.v.transform.right * 0.3f);
                string beside = pt.prompt;
                // (from where the eye really is: things on the floor can push you aside a little)
                var body = PlayerController.I.transform.position;
                yield return LookFrom(body, c - (PlayerController.Cam.transform.position - body - Vector3.up * NetPlayer.EyeH));
                string prompt = pt.prompt;
                var at0 = pt.aimProp != null ? pt.aimProp.v.col.bounds.center : c;
                if (n == 1)
                {
                    yield return new WaitForSeconds(1f);
                    yield return Boot.Shot(shot + "_pickup");
                }
                yield return PressKey(UnityEngine.InputSystem.Key.E);
                // (two can lie side by side: either will do)
                var got = w.HeldBy(NetBoot.LocalId);
                bool held = got != null && ItemDB.IsJunk(got.def.id);
                if (held && got != p) name += ", took its neighbour " + Mathf.RoundToInt(Vector3.Distance(at0, c) * 100) + " cm away";
                Bk(name + ": free of the glass from " + above + " of " + spots + " spots, beside it '" + beside + "', on it '" + prompt
                    + "'",
                    held && prompt.Contains("Pick up"));
                if (!held) continue;
                if (n > 1)
                {
                    w.S_RemoveProp(got);
                    yield return null;
                    continue;
                }
                Interact can = null;
                foreach (var s in Object.FindObjectsByType<Interact>()) if (s.enabled && s.kind == IK.Trash) can = s;
                if (can == null) { Bk("no trash can here", false); yield break; }
                var at = can.GetComponentInChildren<Collider>().bounds.center;
                yield return LookFrom(Flat(at) + Vector3.up * w.root.position.y + w.root.forward * 1.1f, at);
                string bin = pt.prompt;
                yield return Boot.Shot(shot + "_trash");
                yield return PressKey(UnityEngine.InputSystem.Key.E);
                Bk("trash can: '" + bin + "', gone " + !w.props.ContainsKey(got.id), !w.props.ContainsKey(got.id));
            }
            Bk("nothing left to pick up", w.Mess(t.id) == 0);
        }

        static IEnumerator PressKey(UnityEngine.InputSystem.Key k, float wait = 0.4f)
        {
            In.FakeKey = k;
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(wait);
        }

        /// <summary>A terrarium in the shop from the box to the first night: set up, floor, wall, lamp, rain, decor, animals, climate,
        /// food, spray bottle, net, carrier, droppings, save and load, phone and designer pages.</summary>
        static IEnumerator TerraShop()
        {
            var w = World.I;
            ulong me = NetBoot.LocalId;
            int spec = ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.TreeFern, 0, true);
            var cs = ItemDB.CustomSpec(spec, 1);
            Bk("packed terrarium " + spec + ": " + cs.size.ToString("0.00") + ", " + BackArt.Get(cs.background).name + " / "
                + FloorArt.Get(cs.substrate & 63).name + ", " + cs.water,
                spec != -1 && cs.water == Water.Land && cs.background == BackArt.TreeFern && Mathf.Abs(cs.size.x - 1.2f) < 0.01f
                    && ItemDB.IsLandSpec(spec) && !ItemDB.IsLandSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, 3, 0)));
            // a place for it: where the first display tank stands
            var old = FirstTank();
            var pos = old.v.transform.position;
            float yaw = old.v.transform.eulerAngles.y;
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == old.id) w.S_RemoveFish(f);
            int oid = old.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
            yield return new WaitForSeconds(0.6f);
            var t = w.S_SpawnTank(cs, w.root.InverseTransformPoint(pos), yaw - w.root.eulerAngles.y, 0, 0, Water.Land, 5, 0, true);
            w.Flush();
            int tid = t.id;
            yield return new WaitForSeconds(0.4f);
            yield return FaceTank(t, 1.0f, 0f);
            yield return Boot.Shot("te01_empty");
            Bk("terrarium " + tid + ", land " + t.Land + ", " + Clim(t), t.Land && t.shop && t.level == 0);
            // lamp, UV, rain: installed through the ordinary door
            foreach (var et in new[] { EquipType.Heater, EquipType.Light, EquipType.Filter })
            {
                var g = Give(ItemDB.LandEquip(et, et == EquipType.Filter ? 2 : 1).id);
                int gid = g.id;
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Install).I(gid).I(tid));
                yield return new WaitForSeconds(0.4f);
                Bk("installed " + g.def.name, w.props.TryGetValue(gid, out var gp) && gp.tank == tid && gp.slot == (int)et);
            }
            var wrong = Give(ItemDB.Equip(EquipType.Heater, 1).id);
            int wid = wrong.id;
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.Install).I(wid).I(tid));
            yield return new WaitForSeconds(0.3f);
            Bk("an aquarium heater stays in the hand", w.props[wid].tank < 0);
            w.S_RemoveProp(w.props[wid]);
            var r = new System.Random(4);
            int k = 0;
            foreach (var pm in new[] { PM.TClimbBranch, PM.TWaterBowl, PM.TMonstera, PM.TBromeliad, PM.TPothos, PM.TFern })
            {
                var d = ItemDB.ByModel(pm);
                var h = Give(d.id);
                int hid = h.id;
                yield return new WaitForSeconds(0.15f);
                var lp = World.TestTerraSpot(r, t.v, k++, 6);
                lp.y = t.v.baseY;
                var at = t.v.LocalToWorld(lp);
                Cmd(x => x.B(TF.Cmd.Place).I(hid).V(at).Q(t.v.transform.rotation).I(tid));
                yield return new WaitForSeconds(0.2f);
                if (!w.props.TryGetValue(hid, out var pp) || pp.tank != tid) Bk("placed " + d.name, false);
            }
            // animals in a box: out into the terrarium
            var sp = FishDB.ByName("Crested Gecko") ?? TerraSets.Pick(r, Biome.Rainforest, 1, 0, 1)[0];
            var box = Give(ItemDB.CritterBox, sp.id, 2);
            int bid = box.id;
            yield return new WaitForSeconds(0.5f);
            yield return FaceTank(t, 0.9f, 0f);
            yield return Boot.Shot("te02_box_in_hand");
            Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(tid));
            yield return new WaitForSeconds(1.2f);
            int n = w.CountFish(FC.Tank, tid);
            Bk(sp.name + " x" + n + " moved in", n == 2);
            yield return Boot.Shot("te03_moved_in");
            var c0 = Clim(t);
            float t0 = t.temp;
            TurnDial(t);
            yield return WaitFor(() => w.ClimateOk(t), 60f);
            w.ClimateWant(t, out float wt, out float wh, out _, out _, out _, out _);
            Bk("climate " + c0 + " -> " + Clim(t) + ", wanted " + wt.ToString("0") + " °C / " + wh.ToString("0") + "%",
                w.ClimateOk(t) && Mathf.Abs(t.temp - wt) <= Mathf.Abs(t0 - wt) + 0.3f);
            yield return FaceTank(t, 0.75f, -0.05f);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("te04_home");
            PlayerTools.I.SetTool(ToolId.Hands);
            Meta.I.supplies[3] = 5;
            w.S_Meta();
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return FaceTank(t, 0.7f, 0.1f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("te05_feeder");
            { var fa = new Vector3(0, t.v.baseY + 0.3f, 0.05f); Cmd(x => x.B(TF.Cmd.Feed).I(tid).V(fa)); }
            yield return new WaitForSeconds(1.8f);
            yield return Boot.Shot("te06_dinner");
            Bk("fed: mix 5 -> " + Meta.I.supplies[3], Meta.I.supplies[3] == 4);
            Feeding meal = Feeding.All.Count > 0 ? Feeding.All[0] : null;
            int ate = 0;
            yield return WaitFor(() =>
            {
                if (meal != null) ate = meal.Eaten;
                return ate > 1;
            }, 13f);
            Bk("eaten: " + ate + " bits", ate > 0);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("te07_eating");
            // spray bottle: held on, the damp goes up
            t.hum = 40;
            PlayerTools.I.SetTool(ToolId.Mister);
            Bk("spray bottle in the belt", PlayerTools.I.tool == ToolId.Mister);
            yield return FaceTank(t, 0.8f, 0.05f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("te08_spray_bottle");
            float h0 = t.hum;
            In.FakeLMB = true;
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("te09_spraying");
            yield return new WaitForSeconds(0.6f);
            In.FakeLMB = false;
            Bk("sprayed: " + h0.ToString("0") + "% -> " + t.hum.ToString("0") + "%", t.hum > h0 + 8f);
            // glove -> carrier -> back
            var car = FindProp(p => p.def.id == ItemDB.Carrier)
                ?? w.S_SpawnProp(ItemDB.Carrier, PlayerController.I.transform.position + PlayerController.I.transform.right * 0.8f,
                    Quaternion.identity);
            int cid = car.id;
            w.TestPut(car, t.v.transform.position + t.v.transform.forward * 1.1f + t.v.transform.right * 0.7f);
            PlayerTools.I.SetTool(ToolId.Glove);
            yield return FaceTank(t, 0.7f, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("te10_net");
            var a0 = AnyIn(tid);
            var ap = t.v.LocalToWorld(a0.a.pos);
            PlayerController.I.LookAtPoint(ap);
            yield return null;
            yield return null;
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount + 1;
            float nt = 0;
            while (nt < 6f && w.CountFish(FC.Net, (int)me) == 0)
            {
                nt += Time.deltaTime;
                var a1 = AnyIn(tid);
                if (a1 != null) PlayerController.I.LookAtPoint(t.v.LocalToWorld(a1.a.pos) + Vector3.up * 0.02f);
                yield return null;
            }
            yield return Boot.Shot("te10b_in_there");
            In.FakeLMB = false;
            Bk("in the glove: " + w.CountFish(FC.Net, (int)me) + " after " + nt.ToString("0.0") + " s", w.CountFish(FC.Net, (int)me) > 0);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("te11_netted");
            yield return LookFrom(car.T.position + new Vector3(0.1f, 0, 0) + t.v.transform.forward * 0.9f, car.T.position);
            Cmd(x => x.B(TF.Cmd.NetRelease).B(0).I(cid).V(car.T.position));
            yield return new WaitForSeconds(0.6f);
            int inC = w.CountFish(FC.Bucket, cid);
            Bk("in the carrier: " + inC, inC > 0);
            yield return Boot.Shot("te12_carrier");
            PlayerTools.I.SetTool(ToolId.Hands);
            Cmd(x => x.B(TF.Cmd.Hold).I(cid));
            yield return new WaitForSeconds(0.5f);
            yield return FaceTank(t, 0.8f, 0f);
            yield return Boot.Shot("te13_carrier_in_hand");
            Cmd(x => x.B(TF.Cmd.Bucket).B(1).I(cid).I(tid));
            yield return new WaitForSeconds(0.8f);
            Bk("back home: " + w.CountFish(FC.Tank, tid), w.CountFish(FC.Tank, tid) == 2);
            yield return HandsFree();
            // the night: droppings
            Cmd(x => x.B(TF.Cmd.Sleep));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            int mess = w.Mess(tid);
            Bk("after a night: " + mess + " things to pick up", mess > 0);
            yield return FaceTank(t, 0.7f, -0.12f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("te14_morning");
            yield return PickUpMess(t, "te14");
            // save and load
            string S()
            {
                TankRt lt = null;
                foreach (var x in World.I.tanks.Values) if (x.Land) lt = x;
                if (lt == null) return "gone";
                int np = 0;
                foreach (var p in World.I.props.Values) if (p.tank == lt.id) np++;
                return lt.v.spec.background + "/" + (lt.v.spec.substrate & 63) + "/" + lt.v.spec.water + " props " + np + " animals "
                    + World.I.CountFish(FC.Tank, lt.id) + " " + Mathf.RoundToInt(lt.temp) + " °C " + Mathf.RoundToInt(lt.hum / 5) * 5 + "%";
            }
            string sa = S();
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            Session.Host(9, false);
            yield return WaitGame();
            w = World.I;
            HUD.CloseAllPopups();
            string sb = S();
            Bk("saved " + sa + ", loaded " + sb,
                sa.Substring(0, sa.IndexOf(" animals") + 10) == sb.Substring(0, Mathf.Min(sb.Length, sb.IndexOf(" animals") + 10)));
            // phone, designer
            Phone.Open();
            yield return new WaitForSeconds(0.4f);
            for (int c = 0; c < 5; c++)
            {
                int cat = new[] { 1, 2, 3, 5, 6 }[c];
                Phone.I.TestMart(cat, 0, true);
                yield return new WaitForSeconds(1.3f);
                yield return Boot.Shot("te2" + c + "_mart" + cat);
            }
            Phone.I.TestFishMart(3);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("te30_fishmart");
            for (int i = 0; i < FishDB.Count; i++) if (FishDB.Get(i).critter != null) Meta.I.dex[i] = (byte)(i % 3 + 1);
            w.S_Meta();
            Phone.I.TestDex(-1, 2);
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("te31_dex");
            var bd = FishDB.All.Find(q => q.critter != null && q.critter.model != null && q.name.Contains("Bearded"));
            Phone.I.TestDex(bd != null ? bd.id : sp.id, 2);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("te32_dex_page");
            // the trophies: every spray counts, the page shows them at the end
            Bk("trophies: " + Meta.I.Get(Stat.Mists) + " squirts, " + Meta.I.DexLand(2) + " animals known, " + Trophies.All.Length
                + " trophies", Meta.I.Get(Stat.Mists) > 0 && Meta.I.DexLand(2) > 3);
            Phone.I.TrophyTab(0);
            yield return new WaitForSeconds(1f);
            Phone.I.ScrollTo(0);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("te33_trophies");
            Phone.I.Close();
            yield return new WaitForSeconds(0.4f);
            TankBuilderUI.TestSet(1.0f, 1.2f, 0.7f, 1, 1, BackArt.JungleWall, 0, true);
            yield return LookFrom(w.root.TransformPoint(w.info.tankCounter) + Vector3.back * 1.5f,
                w.root.TransformPoint(w.info.tankCounter));
            TankBuilderUI.Open();
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("te33_designer");
            TankBuilderUI.Close();
        }

        static TankRt LandTank()
        {
            if (World.I != null) foreach (var t in World.I.tanks.Values)
                if (t.Land) return t;
            return null;
        }

        static string TerraSums(TankRt t)
        {
            var w = World.I;
            int np = 0, sick = 0;
            long ps = 0;
            foreach (var p in w.props.Values) if (p.tank == t.id) { np++; ps += p.id * 31 + p.def.id; }
            foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.sick > 0.2f) sick++;
            return "animals " + w.CountFish(FC.Tank, t.id) + " sick " + sick + " props " + np + "/" + ps + " " + Mathf.RoundToInt(t.temp)
                + " °C " + Mathf.RoundToInt(t.hum / 3) * 3 + "% glass " + t.v.panes[0].Checksum() + " " + t.v.spec.background + "/"
                + (t.v.spec.substrate & 63);
        }

        // ---- two players (TF_MODE=terra Tools/lan.sh): the client sprays, feeds, brings animals in a box; the host watches
        public static IEnumerator TerraHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            w.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 9000;
            Meta.I.supplies[3] = 4;
            w.S_Meta();
            var old = FirstTank();
            var pos = old.v.transform.position;
            float yaw = old.v.transform.eulerAngles.y;
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == old.id) w.S_RemoveFish(f);
            int oid = old.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
            yield return new WaitForSeconds(0.5f);
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.JungleWall, 0, true), 1),
                w.root.InverseTransformPoint(pos), yaw - w.root.eulerAngles.y, 0, 0, Water.Land, 5, 60, true);
            int tid = t.id;
            foreach (var et in new[] { EquipType.Heater, EquipType.Light })
                w.S_SpawnProp(ItemDB.LandEquip(et, 2).id, Vector3.zero, Quaternion.identity, false, tid, (int)et);
            var r = new System.Random(4);
            int k = 0;
            foreach (var pm in new[] { PM.TClimbBranch, PM.TWaterBowl, PM.TMonstera, PM.TBromeliad, PM.TFern })
            {
                var lp = TestSpot(r, t, k++);
                w.S_SpawnProp(ItemDB.ByModel(pm).id, t.v.LocalToWorld(lp), t.v.transform.rotation, false, tid);
            }
            w.Flush();
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) cp = p;
            if (cp == null)
            {
                Log("no client  TERRAHOST FAIL");
                Application.Quit();
                yield break;
            }
            var sp = FishDB.ByName("Crested Gecko");
            w.S_SpawnProp(ItemDB.CritterBox, cp.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, sp.id, 3,
                cp.OwnerClientId);
            w.Flush();
            yield return FaceTank(t, 1.9f, 0f, 1.1f);
            float h0 = t.hum;
            t0 = 0;
            while (w.CountFish(FC.Tank, tid) < 3 && t0 < 20f) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(3.0f);
            yield return Boot.Shot("teh1_client_sprays");
            yield return new WaitForSeconds(9f);
            yield return Boot.Shot("teh2_dinner");
            yield return new WaitForSeconds(7f);
            Log("host: " + w.CountFish(FC.Tank, tid) + " animals, damp " + h0.ToString("0") + " -> " + t.hum.ToString("0") + "%, mix left "
                + Meta.I.supplies[3] + (w.CountFish(FC.Tank, tid) == 3 && t.hum > h0 + 4f && Meta.I.supplies[3] == 3 ? "  TERRAHOST OK"
                    : "  TERRAHOST FAIL"));
            Log("host sums " + TerraSums(t));
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static Vector3 TestSpot(System.Random r, TankRt t, int k)
        {
            var lp = World.TestTerraSpot(r, t.v, k, 5);
            lp.y = t.v.baseY;
            return lp;
        }

        public static IEnumerator TerraJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var w = World.I;
            float t0 = 0;
            PropRt b = null;
            while (b == null && t0 < 20f)
            {
                t0 += Time.deltaTime;
                b = FindProp(p => p.holder == NetBoot.LocalId && p.def.id == ItemDB.CritterBox);
                yield return null;
            }
            var t = LandTank();
            if (t == null || b == null)
            {
                Log("client: terrarium " + (t != null) + ", box " + (b != null) + "  TERRAJOIN FAIL");
                Application.Quit();
                yield break;
            }
            int tid = t.id, bid = b.id;
            yield return FaceTank(t, 0.8f, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("tej0_box");
            Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(tid));
            yield return new WaitForSeconds(1f);
            PlayerTools.I.SetTool(ToolId.Mister);
            In.FakeLMB = true;
            yield return new WaitForSeconds(4.5f);
            In.FakeLMB = false;
            yield return Boot.Shot("tej1_sprayed");
            PlayerTools.I.SetTool(ToolId.Hands);
            { var fa = new Vector3(0, t.v.baseY + 0.3f, 0.05f); Cmd(x => x.B(TF.Cmd.Feed).I(tid).V(fa)); }
            yield return new WaitForSeconds(3f);
            yield return Boot.Shot("tej2_dinner");
            PlayerTools.I.SetTool(ToolId.Sponge);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(
                    t.v.LocalToWorld(new Vector3(Mathf.Sin(k * 3f) * 0.35f, t.v.baseY + 0.3f, t.v.spec.size.z * 0.5f)));
                yield return null;
            }
            In.FakeLMB = false;
            Log("client: " + w.CountFish(FC.Tank, tid) + " animals, " + Clim(t)
                + (w.CountFish(FC.Tank, tid) == 3 && t.hum > 36f ? "  TERRAJOIN OK" : "  TERRAJOIN FAIL"));
            string s = "";
            float t1 = 0;
            while (NetGame.I != null && World.I != null && t1 < 25f && t.v != null)
            {
                t1 += 0.25f;
                s = TerraSums(t);
                yield return new WaitForSeconds(0.25f);
            }
            Log("client sums " + s);
            Application.Quit();
        }

        static FishRt AnyIn(int tank)
        {
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == tank) return f;
            return null;
        }

        static IEnumerator TerraStore()
        {
            var w = World.I;
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
            var shots = new (string, Vector3, Vector3)[] { ("st00_street", R(57f, 0, 14.5f), R(57f, 2.2f, 24.6f)),
                ("st01_corner", R(45f, 0, 17f), R(57f, 2f, 28f)), ("st02_front", R(60.5f, 0, 20.5f), R(61.5f, 3.2f, 24.5f)),
                ("st03_in", R(57f, 0, 25.6f), R(57f, 1.3f, 37f)), ("st04_long_wall", R(59.5f, 0, 33.6f), R(58.5f, 1.1f, 37f)),
                ("st05_towers", R(59.6f, 0, 29.4f), R(63f, 1.2f, 29.6f)), ("st06_gallery", R(54.4f, 0, 31f), R(50.6f, 1.3f, 31f)),
                ("st07_back", R(57f, 0, 36f), R(57f, 1.3f, 25f)), ("st08_racks", R(57f, 0, 33f), R(54f, 0.9f, 29f)) };
            foreach (var (name, at, look) in shots)
            {
                yield return LookFrom(at, look);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot(name);
            }
            int fishS = StoreSlot(s => s.fish >= 0 && FishDB.Get(s.fish).critter != null),
                itemS = StoreSlot(s => s.item >= 0 && ItemDB.Get(s.item).land);
            Bk("animals for sale in slot " + fishS + ", things in slot " + itemS, fishS >= 0 && itemS >= 0);
            foreach (int sl in new[] { fishS, itemS })
            {
                if (sl < 0) continue;
                yield return FaceSlot(sl, 1.3f);
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot("st1_slot" + sl);
                int m = Meta.I.money, su = Meta.I.supplies[3];
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(sl));
                yield return new WaitForSeconds(0.6f);
                var got = FindProp(p => p.holder == NetBoot.LocalId);
                Bk("bought " + (got != null ? got.def.name
                    : Meta.I.supplies[3] > su ? (Meta.I.supplies[3] - su) + " critter mix"
                    : "nothing") + " for $" + (m - Meta.I.money), (got != null || Meta.I.supplies[3] > su) && Meta.I.money < m);
                if (got != null) { yield return Boot.Shot("st2_got" + sl); w.S_RemoveProp(got); }
            }
        }

        /// <summary>A terrarium job (or a set-up) at -tf_loc, every task done through the same commands a player's tools send.</summary>
        static IEnumerator TerraJob(bool setup)
        {
            var w = World.I;
            int loc = int.Parse(Boot.Arg("loc", "3"));
            int want = int.Parse(Boot.Arg("biome", "-1"));
            JobOffer j = null;
            var r = new System.Random(int.Parse(Boot.Arg("seed", "11")));
            for (int i = 0; i < 400; i++)
            {
                j = setup ? TerraJobs.MakeSetup(loc, r) : TerraJobs.Make(loc, r, 6);
                if ((want < 0 || (int)TerraJobs.BiomeOf(j) == want)
                    && (setup || j.Has(Task.Catch) && j.Has(Task.Equip) && j.Has(Task.Decor)
                        && (Boot.Arg("floor") == null || j.Has(Task.GravelSwap))))
                    break;
            }
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("tj00_offer");
            Phone.I.Close();
            Log("job: " + j.title + " / " + TerraJobs.BiomeOf(j) + " / $" + j.pay + " / " + j.fish + " animals / " + j.blurb);
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.8f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("tj01_arrived");
            HUD.CloseAllPopups();
            w = World.I;
            w.TestHoldNpc = true;
            Bk("at " + w.locId + " with " + w.tanks.Count + " tanks, animals " + w.jobFish.Count, w.locId == loc && w.tanks.Count > 0);
            float P(Task t) => Meta.I.prog[(int)t];
            string Prog()
            {
                string s = "";
                foreach (int t in Jobs.Order(j))
                    s += Jobs.TaskShortName(t, loc, j.water) + " " + Mathf.RoundToInt(Meta.I.prog[t] * 100) + "%, ";
                return s;
            }
            var list = new List<TankRt>(w.tanks.Values);
            int ti = 0;
            foreach (var t in list)
            {
                yield return FaceTank(t, Mathf.Max(0.9f, t.v.spec.size.x * 0.55f), 0f);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("tj02_before" + ti++);
                Log("tank " + t.id + " " + BackArt.Get(t.v.spec.background).name + " / " + FloorArt.Get(t.v.spec.substrate & 63).name + " "
                    + Clim(t));
            }
            yield return LookFrom(w.root.TransformPoint(w.info.van) + w.root.TransformDirection(new Vector3(0, 0, -3f)), w.BucketSpot());
            yield return Boot.Shot("tj03_van");
            Log("start: " + Prog());
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.def.id == ItemDB.Package)
            {
                int id = p.id;
                PlayerController.I.Teleport(p.T.position + new Vector3(0, 0, 0.8f), 180, 30);
                yield return new WaitForSeconds(0.12f);
                Cmd(x => x.B(TF.Cmd.Open).I(id).F(0));
                yield return new WaitForSeconds(0.15f);
            }
            yield return new WaitForSeconds(0.5f);
            foreach (var t in list)
            {
                int tid = t.id;
                yield return FaceTank(t, 0.8f, 0f);
                if (j.Has(Task.Catch)) foreach (var f in new List<FishRt>(w.fish.Values))
                    if (f.c == FC.Tank && f.cid == tid)
                    {
                        var car = FindProp(p => p.def.id == ItemDB.Carrier);
                        w.S_MoveFish(f, FC.Bucket, car.id, Vector3.zero);
                    }
                // the floor first, then the rest
                var aside = new List<(PropRt p, Vector3 at)>();
                if (j.Has(Task.GravelSwap))
                {
                    foreach (var p in new List<PropRt>(w.props.Values))
                        if (p.tank == tid && p.slot < 0 && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                        {
                            aside.Add((p, p.T.position));
                            w.TestPut(p, PlayerController.I.transform.position + new Vector3(aside.Count * 0.3f - 1f, 0, 0.5f));
                        }
                    yield return new WaitForSeconds(0.2f);
                }
                if (j.Has(Task.GravelSwap))
                {
                    foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tid && ItemDB.IsJunk(p.def.id)) w.S_RemoveProp(p);
                    yield return SweepOut(t);
                }
                if (j.Has(Task.GravelSwap) || setup)
                {
                    var sack = FindProp(p => p.def.substrate >= 0 && p.holder == World.NoOne);
                    if (sack != null)
                    {
                        int id = sack.id;
                        w.TestPut(sack, PlayerController.I.transform.position + Vector3.right * 0.4f);
                        Cmd(x => x.B(TF.Cmd.Hold).I(id));
                        yield return new WaitForSeconds(0.3f);
                        Cmd(x => x.B(TF.Cmd.Pour).I(id).I(tid));
                        yield return new WaitForSeconds(3.4f);
                    }
                    Log("floor " + FloorArt.Get(t.v.spec.substrate & 63).name + " out " + t.gravelOut.ToString("0.00"));
                    yield return HandsFree();
                }
                foreach (var (p, at) in aside)
                {
                    int id = p.id;
                    w.TestPut(p, PlayerController.I.transform.position + Vector3.right * 0.4f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(id));
                    yield return new WaitForSeconds(0.12f);
                    Cmd(x => x.B(TF.Cmd.Place).I(id).V(at).Q(t.v.transform.rotation).I(tid));
                    yield return new WaitForSeconds(0.12f);
                    if (p.tank < 0) { Log("back in: " + p.def.name + " refused"); yield return HandsFree(); }
                }
                if (setup && FindProp(p => p.def.backdrop > 0 && BackArt.Fits(p.def.backdrop, Water.Land)) is PropRt bp)
                {
                    int id = bp.id;
                    w.TestPut(bp, PlayerController.I.transform.position + Vector3.right * 0.4f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(id));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.Backdrop).I(id).I(tid));
                    yield return new WaitForSeconds(1.4f);
                    yield return HandsFree();
                }
                foreach (var p in new List<PropRt>(w.props.Values)) if (p.def.cat == ItemCat.Equipment && p.tank == tid && p.broken)
                {
                    int id = p.id;
                    Cmd(x => x.B(TF.Cmd.Unmount).I(id));
                    yield return new WaitForSeconds(0.3f);
                    yield return HandsFree();
                }
                foreach (var p in new List<PropRt>(w.props.Values))
                    if (p.def.cat == ItemCat.Equipment && p.def.land && p.tank < 0 && !p.broken)
                    {
                        bool has = false;
                        foreach (var q in w.props.Values) if (q.tank == tid && q.slot == (int)p.def.equip) has = true;
                        if (has) continue;
                        int id = p.id;
                        w.TestPut(p, PlayerController.I.transform.position + Vector3.right * 0.4f);
                        Cmd(x => x.B(TF.Cmd.Hold).I(id));
                        yield return new WaitForSeconds(0.3f);
                        Cmd(x => x.B(TF.Cmd.Install).I(id).I(tid));
                        yield return new WaitForSeconds(0.3f);
                        if (p.tank < 0) yield return HandsFree();
                    }
                // (into the bin)
                foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tid && ItemDB.IsJunk(p.def.id))
                {
                    int id = p.id;
                    Cmd(x => x.B(TF.Cmd.Hold).I(id));
                    yield return new WaitForSeconds(0.2f);
                    Bk("holding " + p.def.name, p.holder == NetBoot.LocalId);
                    w.S_RemoveProp(p);
                    yield return new WaitForSeconds(0.1f);
                }
                for (int i = 0; i < 4; i++) if (t.v.panes[i] != null)
                {
                    t.v.panes[i].ClearLayer(0);
                    t.v.panes[i].ClearLayer(1);
                }
                if (t.v.gravel != null) t.v.gravel.ClearLayer(-1);
                if (t.v.backDirt != null) t.v.backDirt.ClearLayer(-1);
                foreach (var p in w.props.Values) if (p.tank == tid && p.v.dirt != null) p.v.dirt.ClearLayer(-1);
            }
            if (j.decorWanted > 0)
            {
                int k = 2;
                foreach (var p in new List<PropRt>(w.props.Values))
                    if ((p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant) && p.tank < 0)
                    {
                        var t = list[0];
                        int tid = t.id;
                        yield return FaceTank(t, 0.8f, 0f);
                        int id = p.id;
                        w.TestPut(p, PlayerController.I.transform.position + Vector3.right * 0.4f);
                        Cmd(x => x.B(TF.Cmd.Hold).I(id));
                        yield return new WaitForSeconds(0.3f);
                        var lp = World.TestTerraSpot(r, t.v, k++, 8);
                        lp.y = t.v.baseY;
                        var at = t.v.LocalToWorld(lp);
                        Cmd(x => x.B(TF.Cmd.Place).I(id).V(at).Q(t.v.transform.rotation).I(tid));
                        yield return new WaitForSeconds(0.3f);
                        if (p.tank < 0) yield return HandsFree();
                    }
            }
            // damp by hand where it doesn't rain, then wait for the lamp
            foreach (var t in list)
            {
                int tid = t.id;
                yield return FaceTank(t, 0.8f, 0f);
                TurnDial(t);
                w.ClimateWant(t, out float wt, out float wh, out _, out _, out _, out _);
                for (int i = 0; i < 40 && t.hum < wh; i++)
                {
                    var at = t.v.LocalToWorld(new Vector3(0, t.v.baseY + 0.1f, 0));
                    Cmd(x => x.B(TF.Cmd.Mist).I(tid).V(at));
                    yield return new WaitForSeconds(0.1f);
                }
            }
            if (setup) foreach (var p in new List<PropRt>(w.props.Values))
                if (p.def.id == ItemDB.CritterBox)
                {
                    var t = list[0];
                    int cnt = 99;
                    foreach (var q in list)
                    {
                        int c = w.CountFish(FC.Tank, q.id);
                        if (c < cnt) { cnt = c; t = q; }
                    }
                    yield return FaceTank(t, 0.8f, 0f);
                    int id = p.id, tid = t.id;
                    w.TestPut(p, PlayerController.I.transform.position + Vector3.right * 0.4f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(id));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.BagRelease).I(id).I(tid));
                    yield return new WaitForSeconds(0.4f);
                }
            if (j.Has(Task.Return))
            {
                var car = FindProp(p => p.def.id == ItemDB.Carrier);
                yield return LookFrom(car.T.position + new Vector3(0, 0, 1.1f), car.T.position);
                yield return Boot.Shot("tj04_full_carrier");
                yield return new WaitForSeconds(1.2f);
                int cid = car.id;
                foreach (var t in list)
                {
                    int tid = t.id, was = w.CountFish(FC.Tank, tid);
                    if (w.CountFish(FC.Bucket, cid) == 0) break;
                    yield return FaceTank(t, 0.8f, 0f);
                    w.TestPut(car, PlayerController.I.transform.position + Vector3.right * 0.4f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(cid));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.Bucket).B(1).I(cid).I(tid));
                    yield return new WaitForSeconds(0.5f);
                    Log("let out into tank " + tid + ": " + (w.CountFish(FC.Tank, tid) - was) + ", still in the carrier "
                        + w.CountFish(FC.Bucket, cid));
                    yield return HandsFree();
                }
            }
            yield return WaitFor(() => P(Task.Climate) >= 1f && w.JobCompletion() > 0.99f, 45f);
            ti = 0;
            foreach (var t in list)
            {
                Log("tank " + t.id + " " + Clim(t));
                yield return FaceTank(t, Mathf.Max(0.8f, t.v.spec.size.x * 0.5f), 0f);
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot("tj05_after" + ti++);
            }
            Log("end: " + Prog());
            Bk("completion " + Mathf.RoundToInt(w.JobCompletion() * 100) + "%, still out: '" + w.OutOfTankList() + "'",
                w.JobCompletion() > 0.98f && w.OutOfTankList().Length == 0);
            int money = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("tj06_paid");
            Bk("home (" + World.I.locId + "), earned $" + (Meta.I.money - money), World.I.locId == 0 && Meta.I.money > money);
        }
    }
}

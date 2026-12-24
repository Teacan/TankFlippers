using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // -tf_test backs: every backdrop and every floor in a home tank, one after the other (no game session: quick to look at).
    public static partial class TestBot
    {
        /// <summary>bk_NN = the whole tank, bc_NN = close to the wall, fl_NN / fc_NN = the floors. -tf_what backs|floors, -tf_from,
        /// -tf_to, -tf_shape N, -tf_w / -tf_h / -tf_d (cm), -tf_dirty 1.</summary>
        public static IEnumerator Backs(Transform world)
        {
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("cfe8ff"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.93f, 0.82f), 1.3f, new Vector3(40, 60, 0), new Color(0.62f, 0.66f, 0.78f),
                new Color(0.4f, 0.34f, 0.3f));
            var st = new RoomStyle { wallA = Mats.Hex("cfe3d8"), wallB = Mats.Hex("b8d4c6"), wallPattern = 1, floorA = Mats.Hex("b07c52"),
                floorB = Mats.Hex("6e4a2e") };
            EnvArt.Room(world, new Vector3(-4f, 0, -3.5f), new Vector3(4f, 0, 4.5f), st, null,
                new List<Vector4> { new Vector4(2, 0.5f, 1.6f, 1.2f), new Vector4(3, -1f, 1.4f, 1.2f) });
            float A(string n, float d) => float.TryParse(Boot.Arg(n) ?? "", out float v) ? v : d;
            string what = Boot.Arg("what") ?? "backs";
            bool floors = what == "floors";
            int from = (int)A("from", floors ? 0 : 1), to = Mathf.Min((int)A("to", 99), (floors ? FloorArt.Land : BackArt.Land) - 1);
            if (what == "items") { yield return BackItems(world); yield break; }
            if (what == "sizes") { yield return BackSizes(world); yield break; }
            var size = new Vector3(A("w", 120), A("h", 55), A("d", 50)) * 0.01f;
            bool dirty = Boot.HasArg("dirty");
            string tag = Boot.Arg("shotname") ?? "";
            var sw = new System.Diagnostics.Stopwatch();
            for (int i = from; i <= to; i++)
            {
                int[] fl = { 0, 0, 0, 5, 5, 3, 1, 3, 2, 3, 5, 5, 0, 0, 5, 5, 5, 0, 1, 4, 0, 1, 1, 4, 4 };
                var spec = new TankSpec { size = size, frame = 0, stand = 1, standHeight = 0.72f, background = floors
                    ? (i % 2 == 0 ? 1 : 0)
                    : i, substrate = floors ? i : fl[i], seed = 7 + i, shape = (int)A("shape", 0) };
                sw.Restart();
                var tv = TankView.Build(world, spec, new Vector3(0, 0, -3.0f), 0, 0);
                long ms = sw.ElapsedMilliseconds;
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                PropView.Create(PM.FilterHOB, tv.slots[(int)EquipType.Filter], false, false);
                PropView.Create(PM.HeaterBasic, tv.slots[(int)EquipType.Heater], false, false);
                PropView.Create(PM.LightBar, tv.slots[(int)EquipType.Light], false, false);
                tv.SetWater(1f, 0f, i >= 18 && !floors ? Water.Salt : Water.Fresh);
                tv.SetLed(!Boot.HasArg("noled"), Color.white, 1f);
                foreach (var n in new[] { "Neon Tetra", "Goldfish", "Guppy" })
                {
                    var s = FishDB.ByName(n);
                    if (s != null) lt.AddFish(s, n == "Neon Tetra" ? 6 : 1);
                }
                if (dirty)
                {
                    if (tv.backDirt != null) tv.backDirt.Generate(77, 0.9f, DirtKind.Algae);
                    tv.gravel.Generate(5, 0.9f, DirtKind.Debris);
                }
                if (!floors && tv.backDirt != null)
                    Log("  " + BackArt.Get(i).name + " algae: " + (Reach(tv) * 100).ToString("0.0") + "% scrubbed from the front, "
                        + (tv.backDirt.LayerAbsClean01(0) * 100).ToString("0") + "% clean" + (Reach(tv) > 0.999f ? "" : "  REACH FAIL"));
                int verts = 0;
                foreach (var m in tv.GetComponentsInChildren<MeshFilter>())
                    if (m.sharedMesh != null && (m.name == "BackWall" || m.name == "BackLeaves" || m.name.StartsWith("Substrate")))
                        verts += m.sharedMesh.vertexCount;
                Log((floors ? FloorArt.Get(i).name : BackArt.Get(i).name) + ": " + ms + " ms, " + verts + " vertices");
                Vector3 T(float x, float y, float z) => tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + y, z));
                float far = Mathf.Max(size.x * 0.62f, size.y * 1.05f) + size.z * 0.5f;
                string id = i.ToString("00") + tag;
                Boot.Cam.transform.position = T(0.04f, size.y * (floors ? 1.05f : 0.72f), far);
                Boot.Cam.transform.LookAt(T(0, size.y * (floors ? 0.3f : 0.52f), 0));
                yield return new WaitForSeconds(0.45f);
                yield return Boot.Shot((floors ? "fl_" : "bk_") + id);
                Boot.Cam.transform.position = T(size.x * 0.12f, size.y * (floors ? 0.55f : 0.62f), size.z * 0.5f + 0.2f);
                Boot.Cam.transform.LookAt(T(-size.x * 0.1f, size.y * (floors ? 0.05f : 0.42f), -size.z * (floors ? 0.1f : 0.5f)));
                yield return new WaitForSeconds(0.1f);
                yield return Boot.Shot((floors ? "fc_" : "bc_") + id);
                tv.gameObject.SetActive(false);
                Object.Destroy(tv.gameObject);
                yield return null;
            }
            Log("BACKS OK");
            Application.Quit();
        }

        /// <summary>Scrubs a copy of the back wall's algae with brush strokes from the front, all over: how clean does it get?</summary>
        static float Reach(TankView tv)
        {
            var ds = tv.backDirt;
            var keep = (byte[])ds.data.Clone();
            long init = ds.initialSum, sum = ds.sum, l0 = ds.layerInit[0], s0 = ds.layerSum[0];
            ds.Generate(5, 1f, DirtKind.Algae);
            Physics.SyncTransforms();
            var col = ds.GetComponent<Collider>();
            var s = tv.spec.size;
            var tr = tv.transform;
            // straight on, and from both sides like a player would
            foreach (var dir in new[] { new Vector3(0, 0, -1), new Vector3(0.7f, -0.2f, -1), new Vector3(-0.7f, -0.2f, -1) })
            {
                for (float y = 0; y <= s.y; y += 0.03f)
                    for (float x = ds.min.x; x <= ds.min.x + ds.size.x; x += 0.03f)
                    {
                        var o = new Vector3(x, tv.glassBottom + y, -s.z * 0.5f) - dir * (s.z * 0.7f);
                        if (col.Raycast(new Ray(tr.TransformPoint(o), tr.TransformDirection(dir)), out var h, s.z * 3.5f))
                            ds.Stroke(ds.ToLocal(h.point), 0.072f, 255, -1);
                    }
                if (ds.Clean01 > 0.99f) break;
            }
            float c = ds.Clean01;
            ds.data = keep;
            ds.initialSum = init;
            ds.sum = sum;
            ds.layerInit[0] = l0;
            ds.layerSum[0] = s0;
            ds.cleanedFired = false;
            return c;
        }

        /// <summary>The sacks, mats, crates and framed panels in rows on the floor (-tf_what items).</summary>
        static IEnumerator BackItems(Transform world)
        {
            var list = new List<ItemDef>();
            foreach (var d in ItemDB.All) if (d.substrate >= 0) list.Add(d);
            int nf = list.Count;
            foreach (var d in ItemDB.All) if (d.backdrop >= 0) list.Add(d);
            float sum = 0;
            var sw = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < list.Count; i++)
            {
                sw.Restart();
                var pm = PropArt.Get(list[i].model);
                float ms = (float)sw.Elapsed.TotalMilliseconds;
                sum += ms;
                Log(list[i].name + ": " + ms.ToString("0") + " ms, " + pm.vertexCount + " vertices");
                bool fl = i < nf;
                int k = fl ? i : i - nf;
                int per = fl ? 8 : 9;
                var v = PropView.Create(list[i].model, world, false, false);
                v.transform.localPosition = new Vector3((3.5f - k % per) * 0.52f - (fl ? 0f : 0.25f), fl ? 0 : (2 - k / per) * 0.45f,
                    fl ? 1.4f + k / per * 0.55f : -2.6f - (2 - k / per) * 0.02f);
            }
            yield return new WaitForSeconds(0.5f);
            Boot.Cam.transform.position = new Vector3(0, 1.5f, 4.3f);
            Boot.Cam.transform.LookAt(new Vector3(0, 0f, 1.7f));
            yield return new WaitForSeconds(0.2f);
            yield return Boot.Shot("it_floors");
            Boot.Cam.transform.position = new Vector3(0, 0.75f, 0.2f);
            Boot.Cam.transform.LookAt(new Vector3(0, 0.62f, -2.6f));
            yield return new WaitForSeconds(0.2f);
            yield return Boot.Shot("it_backs");
            Log("all " + list.Count + " models in " + sum.ToString("0") + " ms");
            Log("BACKS OK");
            Application.Quit();
        }

        /// <summary>-tf_what sizes: every backdrop and floor in 14 tanks from nano to the great hall, all shapes: nothing hangs, nothing
        /// takes long.</summary>
        static IEnumerator BackSizes(Transform world)
        {
            var sizes = new[] { new Vector3(0.6f, 0.45f, 0.4f), new Vector3(0.3f, 0.2f, 0.2f), new Vector3(0.45f, 0.9f, 0.45f),
                new Vector3(1.1f, 0.55f, 0.45f), new Vector3(1.8f, 0.7f, 0.6f), new Vector3(2.5f, 1.2f, 0.8f),
                new Vector3(3.6f, 1.6f, 1.2f), new Vector3(6f, 2.4f, 1.6f), new Vector3(9f, 3f, 3f) };
            var sw = new System.Diagnostics.Stopwatch();
            int n = 0;
            float worst = 0, total = 0;
            string wn = "";
            int off = 0;
            for (int k = 0; k < sizes.Length + TankShape.Count - 1; k++)
            {
                var sz = k < sizes.Length ? sizes[k] : new Vector3(1.2f, 0.7f, 0.8f);
                int shape = k < sizes.Length ? 0 : k - sizes.Length + 1;
                for (int i = 0; i < Mathf.Max(BackArt.Land, FloorArt.Land); i++)
                {
                    var spec = new TankSpec { size = sz, stand = 1, standHeight = 0.7f, background = i % BackArt.Land,
                        substrate = (i * 5 + k) % FloorArt.Land, seed = 31 * k + i, shape = shape };
                    sw.Restart();
                    var tv = TankView.Build(world, spec, new Vector3(0, 0, -3f), 0, 0);
                    float ms = (float)sw.Elapsed.TotalMilliseconds;
                    n++;
                    total += ms;
                    string id = BackArt.Get(spec.background).name + " + " + FloorArt.Get(spec.substrate).name + " in " + sz + " shape "
                        + shape;
                    if (ms > worst) { worst = ms; wn = id; }
                    if (tv.backDirt != null)
                    {
                        float r = Reach(tv);
                        if (r < 0.985f)
                        {
                            off++;
                            Log("  only " + (r * 100).ToString("0.0") + "% of the wall can be scrubbed: " + id + "  REACH FAIL");
                        }
                    }
                    Object.Destroy(tv.gameObject);
                    if (i % 6 == 0) yield return null;
                }
                Log("size " + sz + " shape " + shape + " done, " + total.ToString("0") + " ms so far");
                yield return null;
            }
            Log(n + " tanks, average " + (total / n).ToString("0") + " ms, slowest " + worst.ToString("0") + " ms: " + wn
                + ", walls with unreachable dirt " + off + (off == 0 && worst < 700 ? "  SIZES OK" : "  SIZES FAIL"));
            Application.Quit();
        }

        /// <summary>-tf_test tour -tf_clean 1: every tank of a place wiped clean, close enough to see its backdrop and floor
        /// (tk_LL_N).</summary>
        static IEnumerator CleanTanks(int loc)
        {
            int n = 0;
            PlayerTools.I.SetTool(ToolId.Hands);
            foreach (var t in new List<TankRt>(World.I.tanks.Values))
            {
                var tv = t.v;
                for (int i = 0; i < 4; i++) if (tv.panes[i] != null)
                {
                    tv.panes[i].ClearLayer(0);
                    tv.panes[i].ClearLayer(1);
                }
                if (tv.gravel != null) tv.gravel.ClearLayer(-1);
                if (tv.backDirt != null) tv.backDirt.ClearLayer(-1);
                foreach (var p in World.I.props.Values) if (p.tank == t.id && p.v != null && p.v.dirt != null) p.v.dirt.ClearLayer(-1);
                t.murk = 0;
                tv.SetWater(t.level, 0, t.type);
                var s = tv.spec.WorldSize;
                float far = Mathf.Max(s.x * 0.5f, s.y * 0.85f) + 0.25f;
                bool big = tv.K > 1f;
                if (big) far = Mathf.Min(far, 11f);
                var c = tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y * 0.5f, 0));
                var eye = tv.transform.TransformPoint(new Vector3(0, 0, tv.spec.size.z * 0.5f)) + tv.transform.forward * far;
                eye.y = World.I.root.position.y;
                yield return LookFrom(eye, c);
                yield return new WaitForSeconds(0.5f);
                HUD.CloseAllPopups();
                yield return Boot.Shot("tk_" + loc.ToString("00") + "_" + n++);
                Log("tank " + loc + "." + (n - 1) + " " + tv.title + ": " + BackArt.Get(tv.spec.background).name + " / "
                    + FloorArt.Get(tv.spec.substrate & 63).name + (tv.K > 1 ? " x" + tv.K : ""));
            }
        }

        static bool backsOk;
        static void Bk(string what, bool ok) { Log(what + (ok ? "  OK" : "  FAIL")); backsOk &= ok; }

        /// <summary>-tf_test putup: buy a backdrop, put it up in a stocked tank (the old one comes back into the hand), scrub its algae
        /// through the glass, a new floor, save and load, the shop pages, the tank designer and the gallery in the fish store.</summary>
        public static IEnumerator PutUp()
        {
            backsOk = true;
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            var me = NetBoot.LocalId;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            Meta.I.money = 5000;
            w.S_Meta();
            HUD.CloseAllPopups();
            var t = FirstTank();
            int tid = t.id;
            int money = Meta.I.money;
            // 1. the old save's number formats
            int p3 = ItemDB.PackSpec(5.95f, 2.45f, 2.95f, 6, 4, BackArt.Land - 1, TankShape.Count - 1);
            var s3 = ItemDB.CustomSpec(p3, 1);
            var s2 = ItemDB.CustomSpec(23 | 13 << 7 | 7 << 13 | 2 << 19 | (1 * 6 + 5) << 22 | 3 << 27 | 1 << 30, 1);
            Bk("packed specs: v3 " + s3.size.ToString("0.00") + " back " + s3.background + " stand " + s3.stand + " shape " + s3.shape
                + ", v2 " + s2.size.ToString("0.00") + " back " + s2.background,
                p3 != -1 && s3.background == BackArt.Land - 1 && s3.stand == 4 && s3.frame == 6 && s3.shape == TankShape.Count - 1
                    && Mathf.Abs(s3.size.x - 5.95f) < 0.01f && Mathf.Abs(s3.size.y - 2.45f) < 0.01f && Mathf.Abs(s3.size.z - 2.95f) < 0.01f
                    && s2.background == 5 && s2.stand == 1 && s2.frame == 2 && s2.shape == 3 && Mathf.Abs(s2.size.x - 1.35f) < 0.01f);
            // 2. buy one and put it up
            int item = ItemDB.BackItem(BackArt.Rocks);
            Cmd(x => x.B(TF.Cmd.Buy).I(item).I(1));
            yield return new WaitForSeconds(0.5f);
            var box = FindProp(p => p.def.id == item);
            Bk("bought: " + (box != null ? box.def.name : "-") + " for $" + (money - Meta.I.money), box != null && Meta.I.money < money);
            if (box == null) { Application.Quit(); yield break; }
            yield return LookFrom(box.T.position + new Vector3(0, -box.T.position.y + w.root.position.y, 1.2f), box.T.position);
            yield return Boot.Shot("pu00_delivered");
            w.S_SpawnGrowth(t, World.Snail, 1f);
            w.S_SpawnGrowth(t, World.Snail, 1f);
            w.S_SpawnGrowth(t, World.Crust, 0.8f);
            w.Flush();
            int had = t.v.spec.background, bid = box.id;
            yield return FaceTank(t, 1.0f, 0f);
            yield return Boot.Shot("pu01_before");
            Cmd(x => x.B(TF.Cmd.Hold).I(bid));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("pu02_in_hand");
            Cmd(x => x.B(TF.Cmd.Backdrop).I(bid).I(tid));
            yield return new WaitForSeconds(0.12f);
            yield return Boot.Shot("pu03_coming_down");
            yield return new WaitForSeconds(1.6f);
            yield return Boot.Shot("pu04_up");
            var back = FindProp(p => p.holder == me);
            Bk("up: " + BackArt.Get(t.v.spec.background).name + ", in the hand now " + (back != null ? back.def.name : "nothing")
                + ", dirt id " + (t.v.backDirt != null ? t.v.backDirt.id : -1),
                t.v.spec.background == BackArt.Rocks && back != null && back.def.backdrop == had && !w.props.ContainsKey(bid)
                    && t.v.backDirt != null && t.v.backDirt.id == World.PaneId(tid, 5));
            int inWall = 0, loose = 0;
            foreach (var p in w.props.Values) if (p.tank == tid && p.slot < 0)
            {
                var lp = t.v.WorldToLocal(p.T.position);
                if (lp.z < t.v.BackZ(lp.x, 0.02f, t.v.baseY, t.v.baseY + 0.1f)) inWall++;
            }
            foreach (var g in w.growths.Values) if (g.tank == tid && !w.Seated(t, g.pos, g.nrm)) loose++;
            Bk("decor in the rock " + inWall + ", loose snails " + loose, inWall == 0 && loose == 0);
            Cmd(x => x.B(TF.Cmd.DropAll));
            yield return new WaitForSeconds(0.3f);
            if (FindProp(p => p.holder == me) is PropRt h0)
            {
                int hid = h0.id;
                var at = PlayerController.I.transform.position + Vector3.right * 0.8f;
                Cmd(x => x.B(TF.Cmd.Place).I(hid).V(at).Q(Quaternion.identity).I(-1));
                yield return new WaitForSeconds(0.3f);
            }
            // 3. algae on the rocks: scrub it through the open top
            var ds = t.v.backDirt;
            ds.Generate(5, 0.9f, DirtKind.Algae);
            for (int i = 0; i < 4; i++) { t.v.panes[i].ClearLayer(0); t.v.panes[i].ClearLayer(1); }
            float abs0 = t.v.AvgGlassAbsClean(0);
            long d0 = ds.sum;
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return FaceTank(t, 0.8f, 0.05f);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu05_algae");
            var sz = t.v.spec.size;
            Vector3 P(float x, float y) =>
                t.v.transform.TransformPoint(new Vector3(x * sz.x, t.v.glassBottom + y * sz.y, -sz.z * 0.5f + t.v.backInset));
            In.FakeLMB = true;
            string seen = "";
            int on = 0, frames = 0;
            for (float k = 0; k < 3.5f; k += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(P(Mathf.Sin(k * 3.1f) * 0.3f, 0.62f + 0.2f * Mathf.Sin(k * 1.1f)));
                yield return null;
                frames++;
                if (PlayerTools.I.engaged) { on++; seen = PlayerTools.I.targetName; }
                if (k > 2f && !shotPu) { shotPu = true; yield return Boot.Shot("pu06_scrubbing"); }
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu07_scrubbed");
            Bk("scrubbed '" + seen + "' " + on + "/" + frames + " frames: algae " + d0 + " -> " + ds.sum + ", inside clean "
                + (abs0 * 100).ToString("0") + "% -> " + (t.v.AvgGlassAbsClean(0) * 100).ToString("0") + "%",
                seen == "Back wall" && on > frames * 0.8f && ds.sum < d0 * 0.85f && t.v.AvgGlassClean(0) > 0.1f);
            var keepD = (byte[])ds.data.Clone();
            ds.ClearLayer(-1);
            Bk("with a clean wall the inside counts as " + (t.v.AvgGlassAbsClean(0) * 100).ToString("0") + "%",
                abs0 < 0.8f && t.v.AvgGlassAbsClean(0) > 0.99f);
            System.Array.Copy(keepD, ds.data, keepD.Length);
            ds.Recount(false);
            PlayerTools.I.SetTool(ToolId.Hands);
            // 4. save and load
            string S()
            {
                var tt = FirstTank();
                return tt.v.spec.background + " / " + tt.v.spec.substrate + " / " + (tt.v.backDirt != null ? tt.v.backDirt.Checksum() : 0);
            }
            string a = S();
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            Session.Host(9, false);
            yield return WaitGame();
            w = World.I;
            HUD.CloseAllPopups();
            t = FirstTank();
            tid = t.id;
            Bk("saved " + a + ", loaded " + S(), a == S());
            // 5. every backdrop through the same door (server swap), then bare glass
            foreach (int b in new[] { BackArt.Waterfall, BackArt.Plants, BackArt.Reef, 0 })
            {
                var np = w.S_SpawnProp(ItemDB.BackItem(b), t.v.transform.position + Vector3.up * 2, Quaternion.identity, false, -1, -1, 0,
                    0, -1, 0, NetBoot.LocalId);
                int nid = np.id;
                yield return new WaitForSeconds(0.2f);
                yield return FaceTank(t, 1.0f, 0f);
                Cmd(x => x.B(TF.Cmd.Backdrop).I(nid).I(tid));
                yield return new WaitForSeconds(1.0f);
                yield return Boot.Shot("pu1" + b.ToString("00") + "_swap");
                bool ok = t.v.spec.background == b && (t.v.backDirt != null) == BackArt.Get(b).wall
                    && DirtSurface.Registry.ContainsKey(World.PaneId(tid, 5)) == BackArt.Get(b).wall;
                var hh = FindProp(p => p.holder == NetBoot.LocalId);
                Bk("swap to " + BackArt.Get(b).name + ", back in hand " + (hh != null ? hh.def.name : "-"), ok && hh != null);
                if (hh != null) w.S_RemoveProp(hh);
            }
            // 6. a floor from a mat
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == tid) w.S_RemoveFish(f);
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tid && p.slot < 0) w.S_RemoveProp(p);
            t.level = 0;
            t.v.SetWater(0, 0, t.type);
            yield return new WaitForSeconds(0.4f);
            for (int k = 0; k < 24 && t.gravelOut < 1f; k++)
            {
                Cmd(x => x.B(TF.Cmd.Scoop).I(tid));
                yield return new WaitForSeconds(0.06f);
            }
            var mat = w.S_SpawnProp(ItemDB.FloorItem(FloorArt.Moss), t.v.transform.position + Vector3.up * 2, Quaternion.identity,
                false, -1, -1, 0, 0, -1, 0, NetBoot.LocalId);
            int mid = mat.id;
            yield return new WaitForSeconds(0.6f);
            yield return FaceTank(t, 1.0f, -0.1f);
            yield return Boot.Shot("pu20_mat_in_hand");
            Cmd(x => x.B(TF.Cmd.Pour).I(mid).I(tid));
            yield return new WaitForSeconds(3.2f);
            yield return Boot.Shot("pu21_moss");
            Bk("floor " + t.v.gravel.label + ", out " + t.gravelOut.ToString("0.00"),
                (t.v.spec.substrate & 63) == FloorArt.Moss && t.gravelOut <= 0.001f && t.v.gravel.label == "Moss Carpet");
            // 7. the shop pages, the designer, the store
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.TestMart(5, 1);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("pu30_floors");
            Phone.I.TestMart(5, 2);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("pu31_backdrops");
            Phone.I.Close();
            yield return new WaitForSeconds(0.4f);
            TankBuilderUI.TestSet(1.6f, 0.8f, 0.6f, 1, 1, BackArt.Waterfall, 0);
            yield return LookFrom(w.root.TransformPoint(w.info.tankCounter) + Vector3.back * 1.5f,
                w.root.TransformPoint(w.info.tankCounter));
            TankBuilderUI.Open();
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("pu32_designer");
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.4f);
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            yield return LookFrom(R(39.6f, 0, -3.6f), R(36f, 1.3f, -4.9f));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("pu40_gallery");
            yield return LookFrom(R(38.0f, 0, -2.2f), R(36.1f, 1.0f, -4.4f));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu41_gallery_close");
            yield return LookFrom(R(43f, 0, -7.6f), R(43f, 0.75f, -5.2f));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu42_floor_shelf");
            yield return LookFrom(R(47.5f, 0, -5.6f), R(43f, 1.0f, -9.6f));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu43_fish_wall");
            yield return LookFrom(R(51.5f, 0, -3.8f), R(56f, 1.1f, -4.2f));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("pu44_salt");
            int gal = StoreSlot(s => s.item == ItemDB.BackItem(BackArt.Slate)),
                sack = StoreSlot(s => s.item == ItemDB.FloorItem(FloorArt.Gold));
            Bk("store: slate panel slot " + gal + ", gold slot " + sack, gal >= 0 && sack >= 0);
            Log(backsOk ? "PUTUP OK" : "PUTUP FAIL");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static bool shotPu;

        // ---- two players (TF_MODE=back Tools/lan.sh): the client swaps the backdrop and scrubs it, the host watches
        public static IEnumerator BackHost()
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
            w.S_Meta();
            w.Flush();
            var t = FirstTank();
            for (int i = 0; i < 4; i++) { t.v.panes[i].ClearLayer(0); t.v.panes[i].ClearLayer(1); }
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            PlayerTools.I.SetTool(ToolId.Hands);
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) cp = p;
            w.S_SpawnProp(ItemDB.BackItem(BackArt.Waterfall), cp.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0,
                0, -1, 0, cp.OwnerClientId);
            w.Flush();
            yield return FaceTank(t, 1.9f, 0f, 1.1f);
            float t1 = 0;
            while (t.v.spec.background != BackArt.Waterfall && t1 < 20f) { t1 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("bh1_client_put_it_up");
            t.v.backDirt.Generate(5, 0.9f, DirtKind.Algae);
            w.TestResendDirt();
            long d0 = t.v.backDirt.sum;
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("bh2_client_scrubs");
            t1 = 0;
            while (t1 < 9f) { t1 += Time.deltaTime; yield return null; }
            Log("host: " + BackArt.Get(t.v.spec.background).name + ", wall algae " + d0 + " -> " + t.v.backDirt.sum
                + (t.v.spec.background == BackArt.Waterfall && t.v.backDirt.sum < d0 * 0.9f ? "  BACKHOST OK" : "  BACKHOST FAIL"));
            Log("host sums " + t.v.backDirt.id + "=" + t.v.backDirt.Checksum());
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator BackJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var t = FirstTank();
            int tid = t.id;
            float t0 = 0;
            PropRt b = null;
            while (b == null && t0 < 15f)
            {
                t0 += Time.deltaTime;
                b = FindProp(p => p.holder == NetBoot.LocalId && p.def.backdrop > 0);
                yield return null;
            }
            yield return FaceTank(t, 1f, 0f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("bj0_in_hand");
            int id = b != null ? b.id : -1;
            Cmd(x => x.B(TF.Cmd.Backdrop).I(id).I(tid));
            yield return new WaitForSeconds(1.5f);
            var old = FindProp(p => p.holder == NetBoot.LocalId);
            Log("client: up " + BackArt.Get(t.v.spec.background).name + ", in hand " + (old != null ? old.def.name : "-")
                + (t.v.spec.background == BackArt.Waterfall && old != null && old.def.backdrop == 1 ? "  BACKJOIN OK" : "  BACKJOIN FAIL"));
            if (old != null)
            {
                int oid = old.id;
                var at = PlayerController.I.transform.position + Vector3.right * 0.9f;
                Cmd(x => x.B(TF.Cmd.Place).I(oid).V(at).Q(Quaternion.identity).I(-1));
            }
            yield return new WaitForSeconds(2f);
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return FaceTank(t, 0.8f, 0.05f);
            var sz = t.v.spec.size;
            In.FakeLMB = true;
            for (float k = 0; k < 4f; k += Time.deltaTime)
            {
                PlayerController.I.LookAtPoint(
                    t.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 3f) * 0.3f * sz.x,
                        t.v.glassBottom + (0.6f + 0.2f * Mathf.Sin(k)) * sz.y, -sz.z * 0.5f + t.v.backInset)));
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("bj1_scrubbed");
            long sum = 0;
            int sid = 0;
            float t1 = 0;
            while (NetGame.I != null && World.I != null && t1 < 20f && t.v != null && t.v.backDirt != null)
            {
                t1 += 0.25f;
                sum = t.v.backDirt.Checksum();
                sid = t.v.backDirt.id;
                yield return new WaitForSeconds(0.25f);
            }
            Log("client sums " + sid + "=" + sum);
            Application.Quit();
        }
    }
}

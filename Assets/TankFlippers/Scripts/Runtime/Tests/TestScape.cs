using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // -tf_test scape: the aquascapes. -tf_what pics (every finished one, default; -tf_from -tf_to) | items (every piece on its own) | build
    // (put one together in the shop) | job (-tf_from / -tf_to = scape numbers) | store (the shelf and the show tanks in both stores)
    public static partial class TestBot
    {
        static long Tris(Component c)
        {
            long n = 0;
            foreach (var m in c.GetComponentsInChildren<MeshFilter>()) if (m.sharedMesh != null)
                for (int k = 0; k < m.sharedMesh.subMeshCount; k++) n += m.sharedMesh.GetIndexCount(k) / 3;
            return n;
        }

        public static IEnumerator Scape(Transform world)
        {
            string what = Boot.Arg("what") ?? "pics";
            backsOk = true;
            if (what == "pics" || what == "items" || what == "fit")
            {
                yield return ScapePics(world, what);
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
            if (what == "job") yield return ScapeJobs();
            else if (what == "store") yield return ScapeStore();
            else yield return ScapeBuild();
            Log(backsOk ? "SCAPE OK (" + what + ")" : "SCAPE FAIL (" + what + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static IEnumerator ScapePics(Transform world, string what)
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
            sw.Start();
            NatArt.Init();
            Log("textures " + sw.ElapsedMilliseconds + " ms");
            if (what == "items")
            {
                var list = ItemDB.All.FindAll(d => PropArt.IsNatural(d.model));
                const int per = 7, rows = 3;
                for (int page = 0; page * per * rows < list.Count; page++)
                {
                    var made = new List<GameObject>();
                    for (int k = 0; k < per * rows && page * per * rows + k < list.Count; k++)
                    {
                        var d = list[page * per * rows + k];
                        sw.Restart();
                        var v = PropView.Create(d.model, world, false, true);
                        long ms = sw.ElapsedMilliseconds;
                        made.Add(v.gameObject);
                        var b = PropArt.Get(d.model).bounds;
                        float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y * 1.25f, b.size.z)), s = 0.48f / big;
                        if (ms > 40) Log("slow: " + d.name + " " + ms + " ms");
                        Bk(d.name + " " + b.size.ToString("0.00") + ", " + v.dirt.Cells + " dirt cells, " + Tris(v) / 1000f + "k",
                            v.hull != null && v.hull.sharedMesh.vertexCount > 20 && v.dirt.Cells > 20);
                        v.transform.localScale = Vector3.one * s;
                        v.transform.localPosition =
                            new Vector3(((per - 1) * 0.5f - k % per) * 0.56f, 0.22f + (rows - 1 - k / per) * 0.52f, -2.5f)
                                - Quaternion.Euler(0, 20, 0) * new Vector3(b.center.x, b.min.y, b.center.z) * s;
                        v.transform.localRotation = Quaternion.Euler(0, 20, 0);
                    }
                    cam.position = new Vector3(0, 1.1f, 0.9f);
                    cam.LookAt(new Vector3(0, 0.88f, -2.6f));
                    Boot.Cam.fieldOfView = 34;
                    yield return new WaitForSeconds(0.4f);
                    yield return Boot.Shot("si_" + page);
                    foreach (var g in made) Object.Destroy(g);
                    yield return null;
                }
                Log(backsOk ? "SCAPE OK (items)" : "SCAPE FAIL (items)");
                Application.Quit();
                yield break;
            }
            for (int i = from; i < Scapes.All.Length && i <= to; i++)
            {
                var sc = Scapes.All[i];
                if (sc.viv > 0) continue;
                var spec = sc.Spec(new TankSpec { standHeight = 0.75f, seed = 11 + i });
                sw.Restart();
                var tv = TankView.Build(world, spec, new Vector3(0, 0, -3f), 0, 0);
                long a = sw.ElapsedMilliseconds;
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                lt.AddScape(sc);
                long ms = sw.ElapsedMilliseconds;
                if (sc.land)
                {
                    tv.SetWater(0, 0, Water.Land);
                    tv.SetHeat(1, true);
                    var (lc, lk) = TankLight.Look(ItemDB.LandEquip(EquipType.Light, 2).model);
                    tv.SetLed(true, lc, lk);
                }
                else
                {
                    tv.SetWater(0.96f, 0f, Water.Fresh);
                    if (!sc.open) lt.AddGear(EquipType.Light, PM.LightBar);
                    tv.SetLed(true, Color.white, 1f);
                    foreach (var n in sc.fish) lt.AddFish(FishDB.ByName(n), n == "Neon Tetra" ? 9 : 2);
                }
                var s = spec.size;
                Vector3 T(float x, float y, float z) => tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + y, z));
                float fov = 40;
                Boot.Cam.fieldOfView = fov;
                float far = Mathf.Max(s.x * 0.56f / 1.7778f, s.y * 0.6f) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) + s.z * 0.5f;
                string id = i.ToString("00");
                Log(id + " " + sc.name + ": tank " + a + " ms, scape " + (ms - a) + " ms, " + Tris(lt) / 1000 + "k triangles, "
                    + sc.parts.Length + " pieces");
                Fit(sc, tv);
                if (what == "fit")
                {
                    Object.Destroy(tv.gameObject);
                    yield return null;
                    continue;
                }
                cam.position = T(0, s.y * 0.55f, far);
                cam.LookAt(T(0, s.y * 0.48f, 0));
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot("sc_" + id);
                cam.position = T(s.x * 0.24f, s.y * 0.62f, s.z * 0.5f + 0.3f);
                cam.LookAt(T(-s.x * 0.08f, s.y * 0.3f, -s.z * 0.1f));
                yield return new WaitForSeconds(0.1f);
                yield return Boot.Shot("sd_" + id);
                tv.gameObject.SetActive(false);
                Object.Destroy(tv.gameObject);
                yield return null;
            }
            Log("SCAPE OK (" + what + ")");
            Application.Quit();
        }

        /// <summary>How far each piece of a finished scape sticks out through the glass (stone and wood must not; leaves are cut
        /// there).</summary>
        static bool Fit(ScapeDef sc, TankView tv)
        {
            float hx = tv.spec.size.x * 0.5f, hz = tv.spec.size.z * 0.5f, top = tv.glassBottom + tv.spec.size.y;
            int k = 0;
            bool ok = true;
            foreach (var pv in tv.decorRoot.GetComponentsInChildren<PropView>())
            {
                if (k >= sc.parts.Length) break;
                if (sc.viv > 0 && Rides.Afloats(pv.model)) { k++; continue; }
                var m = pv.mf.sharedMesh;
                var v = m.vertices;
                var uv = m.uv;
                float L = 0, R = 0, F = 0, B = 0, T = 0, lx = 0, lz = 0, low = -1;
                int leaf = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = tv.WorldToLocal(pv.mf.transform.TransformPoint(v[i]));
                    float ex = Mathf.Abs(p.x) - hx, ez = Mathf.Abs(p.z) - hz;
                    if (uv[i].x > 2047f)
                    {
                        leaf++;
                        lx = Mathf.Max(lx, ex);
                        lz = Mathf.Max(lz, ez);
                        continue;
                    }
                    if (p.x > 0) L = Mathf.Max(L, ex); else R = Mathf.Max(R, ex);
                    if (p.z > 0) F = Mathf.Max(F, ez); else B = Mathf.Max(B, ez);
                    T = Mathf.Max(T, p.y - top);
                    float gy = p.y - tv.BedY(p.x, p.z);
                    low = low == -1 ? gy : Mathf.Min(low, gy);
                }
                bool good = L < 0.004f && R < 0.004f && F < 0.004f && B < 0.004f && low < 0.002f;
                ok &= good;
                string C(float f) => (f * 100).ToString("0.0");
                if (!good || lx > 0.06f || lz > 0.06f)
                    Log("  " + sc.parts[k].m + " #" + k + " at " + sc.parts[k].x + "," + sc.parts[k].y + ": solid out left " + C(L)
                        + " right " + C(R) + " front " + C(F) + " back " + C(B) + " top " + C(T) + " foot " + C(low)
                        + " cm; leaves out side " + C(lx) + " front/back " + C(lz) + (good ? "" : "  FAIL"));
                k++;
            }
            backsOk &= ok;
            return ok;
        }

        // ---- one player puts a scape together (-tf_scape N, a number of Scapes.All)
        static IEnumerator ScapeBuild()
        {
            var w = World.I;
            ulong me = NetBoot.LocalId;
            int si = int.Parse(Boot.Arg("scape", "1"));
            var s = Scapes.All[si];
            var old = FirstTank();
            var pos = w.root.InverseTransformPoint(old.v.transform.position);
            float yaw = old.v.transform.eulerAngles.y - w.root.eulerAngles.y;
            foreach (var x in new List<FishRt>(w.fish.Values)) if (x.c == FC.Tank && x.cid == old.id) w.S_RemoveFish(x);
            int oid = old.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
            yield return new WaitForSeconds(0.4f);
            var t = w.S_SpawnTank(s.Spec(new TankSpec { standHeight = 0.75f, seed = 5 }), pos, yaw, s.land && s.viv == 0 ? 0f : 0.95f, 0f,
                s.land ? Water.Land : Water.Fresh, 5, 0, true);
            w.Flush();
            int tid = t.id;
            yield return new WaitForSeconds(0.3f);
            int xp0 = Meta.I.xp, st0 = Meta.I.stats[(int)Stat.Scapes];
            float hz = s.size.z * 0.5f;
            for (int i = 0; i < s.set.Length; i++)
            {
                int b = s.IndexOf(s.set[i]);
                var goal = Scapes.Spot(s, b, t.v);
                var def = ItemDB.ByModel(s.set[i]);
                yield return HandsFree();
                yield return LookFrom(t.v.transform.TransformPoint(new Vector3(0, 0, hz + 0.75f)),
                    t.v.transform.TransformPoint(new Vector3(0, t.v.baseY + 0.1f, 0)));
                var p = w.S_SpawnProp(def.id, PlayerController.I.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0,
                    0, -1, 0, me);
                int pid = p.id;
                yield return new WaitForSeconds(0.35f);
                if (i == 0) yield return Boot.Shot("sb00_held");
                if (i == 0)
                {
                    Cmd(x => x.B(TF.Cmd.Place).I(pid).V(t.v.LocalToWorld(goal)).Q(t.v.transform.rotation * s.Rot(b)).I(tid));
                    yield return new WaitForSeconds(0.4f);
                    Bk(def.name + " stands in the tank", p.tank == tid);
                    continue;
                }
                // aimed a few centimetres beside its place it snaps to its neighbours
                var beside = goal + new Vector3(i % 2 == 0 ? 0.035f : -0.03f, 0, 0.02f);
                beside.y = t.v.BedY(beside.x, beside.z);
                var eye = PlayerController.I.transform.position;
                yield return LookFrom(eye, t.v.LocalToWorld(beside));
                yield return new WaitForSeconds(0.7f);
                string pr = PlayerTools.I.prompt;
                bool fits = pr.Contains("Fits");
                if (i < 3 || !fits) yield return Boot.Shot("sb1" + i + "_aim");
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return new WaitForSeconds(0.6f);
                var l = t.v.WorldToLocal(p.T.position);
                float off = new Vector2(l.x - goal.x, l.z - goal.z).magnitude,
                    dy = Mathf.Abs(Mathf.DeltaAngle(p.T.eulerAngles.y, (t.v.transform.rotation * s.Rot(b)).eulerAngles.y));
                Bk(def.name + ": prompt '" + pr + "', set down " + (off * 100).ToString("0.0") + " cm and " + dy.ToString("0")
                    + " deg from its place, tank " + p.tank, fits && p.tank == tid && off < 0.012f && dy < 3f);
            }
            yield return new WaitForSeconds(0.4f);
            Bk("complete: " + Scapes.Complete(w, t) + ", xp +" + (Meta.I.xp - xp0) + ", scapes built "
                + (Meta.I.stats[(int)Stat.Scapes] - st0),
                Scapes.Complete(w, t) == si && Meta.I.xp - xp0 >= 40 && Meta.I.stats[(int)Stat.Scapes] == st0 + 1);
            yield return FaceTank(t, Mathf.Max(0.9f, s.size.x * 0.7f), 0f);
            yield return Boot.Shot("sb20_complete");
            yield return HandsFree();
            // a piece pushed into a corner stays inside the glass
            foreach (var pm in s.land ? new[] { PM.S_MJava } : new[] { PM.S_Boulders, PM.S_Grass, PM.S_Frogbit })
            {
                var d = ItemDB.ByModel(pm);
                var p = w.S_SpawnProp(d.id, PlayerController.I.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0,
                    0, -1, 0, me);
                int pid = p.id;
                yield return new WaitForSeconds(0.2f);
                Cmd(x => x.B(TF.Cmd.Place).I(pid).V(t.v.LocalToWorld(new Vector3(s.size.x * 0.5f - 0.01f, t.v.baseY, hz - 0.01f)))
                    .Q(t.v.transform.rotation).I(tid));
                yield return new WaitForSeconds(0.4f);
                float outX = -9, outZ = -9, low = 9;
                foreach (var v in p.v.mf.sharedMesh.vertices)
                {
                    var q = t.v.WorldToLocal(p.v.mf.transform.TransformPoint(v));
                    outX = Mathf.Max(outX, Mathf.Abs(q.x) - s.size.x * 0.5f);
                    outZ = Mathf.Max(outZ, Mathf.Abs(q.z) - hz);
                    low = Mathf.Min(low, q.y);
                }
                Bk(d.name + " in the corner: " + (outX * 100).ToString("0.0") + " / " + (outZ * 100).ToString("0.0")
                    + " cm past the glass, tank " + p.tank, p.tank == tid && outX < 0.12f && outZ < 0.12f);
                if (pm == PM.S_Frogbit)
                {
                    yield return new WaitForSeconds(2.2f);
                    float fy = t.v.WorldToLocal(p.T.position).y;
                    Bk("frogbit floats " + ((fy - t.v.WaterTopLocal) * 100).ToString("0.0") + " cm from the water line",
                        Mathf.Abs(fy - t.v.WaterTopLocal) < 0.02f);
                }
            }
            yield return FaceTank(t, 0.8f, 0f, 0.2f);
            yield return Boot.Shot("sb21_corner");
            string State()
            {
                var a = new List<string>();
                foreach (var p in World.I.props.Values) if (p.tank >= 0 && p.slot < 0 && p.def != null && PropArt.IsNatural(p.def.model))
                {
                    var q = World.I.tanks[p.tank].v.WorldToLocal(p.T.position);
                    a.Add(p.def.name + " " + q.x.ToString("0.00") + " " + q.z.ToString("0.00") + " "
                        + Mathf.Repeat(Mathf.RoundToInt(p.T.eulerAngles.y - World.I.tanks[p.tank].v.transform.eulerAngles.y), 360));
                }
                a.Sort();
                return string.Join(" | ", a);
            }
            string before = State();
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            Session.Host(9, false);
            yield return WaitGame();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            w = World.I;
            string after = State();
            TankRt nt = null;
            foreach (var x in w.tanks.Values) if ((x.v.spec.size - s.size).magnitude < 0.03f) nt = x;
            if (before != after) Log("before: " + before + "\nafter:  " + after);
            Bk("saved and loaded again, floor " + (nt == null ? -1 : nt.v.spec.substrate & 63) + ", wall "
                + (nt == null ? -1 : nt.v.spec.background), before == after && nt != null && Scapes.Complete(w, nt) == si
                    && (nt.v.spec.substrate & 63) == s.floor && nt.v.spec.background == s.back);
            if (nt != null)
            {
                yield return FaceTank(nt, Mathf.Max(0.9f, s.size.x * 0.7f), 0f);
                yield return Boot.Shot("sb22_loaded");
            }
        }

        // ---- the pieces and the show tanks in Reef & Ripple and in Scales & Tails
        static IEnumerator ScapeStore()
        {
            var w = World.I;
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
            foreach (bool land in new[] { false, true })
            {
                int want = 0, got = 0;
                string miss = "";
                foreach (var d in ItemDB.All)
                {
                    if (d.hidden || d.land != land || !(PropArt.IsNatural(d.model) || d.backdrop > 0 || d.substrate >= 0)) continue;
                    want++;
                    if (StoreSlot(s => s.item == d.id) >= 0) got++; else miss += d.name + ", ";
                }
                Bk((land ? "Scales & Tails" : "Reef & Ripple") + " has " + got + " of " + want + " pieces, floors and backdrops"
                    + (miss.Length > 0 ? " (not: " + miss + ")" : ""), got == want);
            }
            float low = 9;
            foreach (var s in w.info.storeSlots) if (s.item >= 0) low = Mathf.Min(low, s.pos.y - Locations.LandY(s.pos.x, s.pos.z));
            Bk("lowest shelf spot " + low.ToString("0.00") + " m above the floor", low > 0.03f);
            var shots = new (string, Vector3, Vector3)[]
                { ("ss00_in", R(46f, 0, 3f), R(47f, 1f, -6f)), ("ss01_shelf", R(50.6f, 0, 1.3f), R(50.6f, 0.8f, -1.4f)),
                    ("ss02_shelf_back", R(50.6f, 0, -4.1f), R(50.6f, 0.8f, -1.4f)),
                    ("ss03_tanks", R(43.2f, 0, -7.3f), R(42.4f, 1.1f, -10f)), ("ss04_tanks", R(49.5f, 0, -7.6f), R(50.6f, 1.1f, -10f)),
                    ("ss05_backdrops", R(39.4f, 0, -4.75f), R(36f, 1.2f, -4.75f)), ("ss10_wall", R(54.6f, 0, 34.4f), R(53f, 1.1f, 37f)),
                    ("ss11_towers", R(60.4f, 0, 31.1f), R(63f, 1.2f, 31.1f)), ("ss12_rack", R(56.7f, 0, 34.6f), R(56.7f, 0.8f, 32.3f)),
                    ("ss13_rack", R(56.7f, 0, 30.6f), R(56.7f, 0.8f, 32.3f)), ("ss14_walls", R(53.6f, 0, 32.6f), R(50.6f, 1.1f, 32.6f)) };
            foreach (var (name, at, look) in shots)
            {
                yield return LookFrom(at, look);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot(name);
            }
            foreach (var pm in new[] { PM.S_ArchBridge, PM.S_CorkCliff })
            {
                int id = ItemDB.ByModel(pm).id, sl = StoreSlot(s => s.item == id);
                if (sl < 0) continue;
                yield return FaceSlot(sl, 1.2f);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("ss2_" + pm);
                int m = Meta.I.money;
                Cmd(x => x.B(TF.Cmd.StoreBuy).I(sl));
                yield return new WaitForSeconds(0.5f);
                var p = FindProp(x => x.holder == NetBoot.LocalId);
                Bk("bought " + (p == null ? "nothing" : p.def.name) + " for $" + (m - Meta.I.money),
                    p != null && p.def.id == id && Meta.I.money < m);
                if (p != null) w.S_RemoveProp(p);
            }
        }

        // ---- every finished scape as a cleaning job (-tf_from / -tf_to = numbers of Scapes.All)
        // ---------------- two players (TF_MODE=scape Tools/lan.sh)
        // a job with a full tank; the dirt mask is worked out by each peer for itself, so the sums must match from the first second
        static string ScapeSums(TankRt t, out int n, out long dirt)
        {
            var ids = new List<int>();
            foreach (var p in World.I.props.Values) if (p.tank == t.id && p.slot < 0 && PropArt.IsNatural(p.def.model)) ids.Add(p.id);
            ids.Sort();
            n = ids.Count;
            dirt = 0;
            string s = "";
            foreach (int id in ids)
            {
                var p = World.I.props[id];
                if (p.v.dirt == null) { s += id + "=none "; continue; }
                dirt += p.v.dirt.sum;
                s += id + "=" + p.v.dirt.Checksum() + " ";
            }
            return s;
        }

        static TankRt ScapeTank(ScapeDef s)
        {
            foreach (var x in World.I.tanks.Values) if ((x.v.spec.size - s.size).magnitude < 0.03f) return x;
            return null;
        }

        public static IEnumerator ScapeHost()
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
            int i = int.Parse(Boot.Arg("scape", "9"));
            var s = Scapes.All[i];
            JobOffer j = null;
            int[] land = TerraJobs.Places, wet = { 1, 2, 3, 4, 6, 7, 8 };
            for (int k = 0; k < 6000 && j == null; k++)
            {
                var pl = s.land ? land : wet;
                int loc = pl[k % pl.Length];
                var r = new System.Random(k * 7919 + i);
                var o = s.viv > 0 ? TerraJobs.MakeViv(loc, r, 9) : s.land ? TerraJobs.Make(loc, r, 9) : Jobs.Make(loc, r, 9);
                if (Scapes.For(o) == i) j = o;
            }
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            w.Flush();
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            while (w.locId == 0) yield return null;
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            var t = ScapeTank(s);
            string a = ScapeSums(t, out int n, out long d0);
            Log("host: " + s.name + ", " + n + " of " + s.parts.Length + " pieces"
                + (n == s.parts.Length ? "  SCAPEHOST OK (pieces)" : "  SCAPEHOST FAIL (pieces)"));
            Log("host fresh sums " + a);
            yield return FaceTank(t, 1.6f, 0f, 0.9f);
            long d = d0;
            t0 = 0;
            while (t0 < 22f && NetPlayer.All.Count > 1)
            {
                t0 += Time.deltaTime;
                if (t0 > 9f && t0 - Time.deltaTime <= 9f) yield return Boot.Shot("sh1_client_scrubs");
                if (t0 > 16f && t0 - Time.deltaTime <= 16f)
                {
                    string b = ScapeSums(t, out n, out d);
                    Log("host: dirt on the pieces " + d0 + " -> " + d
                        + (d < d0 * 0.98f ? "  SCAPEHOST OK (scrubbed)" : "  SCAPEHOST FAIL (scrubbed)"));
                    Log("host late sums " + b);
                }
                yield return null;
            }
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator ScapeJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var s = Scapes.All[int.Parse(Boot.Arg("scape", "9"))];
            float t0 = 0;
            while (World.I != null && World.I.locId == 0 && t0 < 40f) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            var t = ScapeTank(s);
            string a = ScapeSums(t, out int n, out _);
            Log("client: " + n + " of " + s.parts.Length + " pieces" + (n == s.parts.Length ? "  SCAPEJOIN OK" : "  SCAPEJOIN FAIL"));
            Log("client fresh sums " + a);
            yield return new WaitForSeconds(2.5f);
            PlayerTools.I.SetTool(ToolId.Brush);
            yield return FaceTank(t, 0.75f, 0.05f);
            // (from out here the brush only gets at the glass: the dabs on the pieces are what a shrunk player's brush does in there)
            In.FakeLMB = true;
            var mine = new List<PropRt>();
            foreach (var p in World.I.props.Values) if (p.tank == t.id && p.slot < 0 && PropArt.IsNatural(p.def.model)) mine.Add(p);
            mine.Sort((x, y) => x.id - y.id);
            for (float k = 0; k < 7f; k += Time.deltaTime)
            {
                var p = mine[(int)(k * 1.2f) % mine.Count];
                PlayerController.I.LookAtPoint(p.v.col.bounds.center + PlayerController.I.transform.right * (Mathf.Sin(k * 14f) * 0.07f)
                    + Vector3.up * (0.03f * Mathf.Sin(k * 5f)));
                var eye = PlayerController.Cam.transform.position;
                var to = p.v.col.bounds.center + Random.insideUnitSphere * 0.12f - eye;
                if (Physics.Raycast(eye, to.normalized, out var h, 3f, Layers.AimNoGlass, QueryTriggerInteraction.Ignore)
                    && World.I.PropAt(h.collider) is PropRt q && q.tank == t.id && q.v.dirt != null)
                    PlayerTools.I.Stamp(q.v.dirt, q.v.dirt.ToLocal(h.point), 0.05f, 60, -1);
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("sj1_scrubbed");
            yield return new WaitForSeconds(5f);
            Log("client late sums " + ScapeSums(t, out _, out _));
            yield return new WaitForSeconds(3f);
            Application.Quit();
        }

        /// <summary>What stands between a player and the dirt that is left on a piece, most of it first.</summary>
        static string InTheWay(PropRt p, TankRt t)
        {
            var ds = p.v.dirt;
            var names = new Dictionary<string, int>();
            int all = 0;
            for (int z = 0; z < ds.nz; z++) for (int y = 0; y < ds.ny; y++) for (int x = 0; x < ds.nx; x++)
            {
                int d = ds.data[(z * ds.ny + y) * ds.nx + x];
                if (d == 0) continue;
                all += d;
                var at = ds.rend.transform.TransformPoint(ds.min + Vector3.Scale(ds.size,
                    new Vector3((x + 0.5f) / ds.nx, (y + 0.5f) / ds.ny, (z + 0.5f) / ds.nz)));
                var eye = t.v.transform.TransformPoint(new Vector3(0, 0, t.v.spec.size.z * 0.5f + 0.6f));
                eye.y = World.I.root.position.y + NetPlayer.EyeH;
                string who = "nothing";
                if (Physics.Raycast(eye, (at - eye).normalized, out var h, 2.4f, Layers.AimNoGlass, QueryTriggerInteraction.Ignore))
                    who = World.I.PropAt(h.collider) is PropRt q ? q.def.name + (q.slot >= 0 ? " (gear)" : "") : h.collider.name;
                names.TryGetValue(who, out int was);
                names[who] = was + d;
            }
            var list = new List<string>(names.Keys);
            list.Sort((a, b) => names[b].CompareTo(names[a]));
            string s = "[";
            foreach (var n in list) s += n + " " + Mathf.RoundToInt(names[n] * 100f / Mathf.Max(1, all)) + "% ";
            return s.TrimEnd() + "] ";
        }

        static IEnumerator ScapeJobs()
        {
            int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "99"));
            int[] land = TerraJobs.Places, wet = { 1, 2, 3, 4, 6, 7, 8 };
            for (int i = from; i < Scapes.All.Length && i <= to; i++)
            {
                var s = Scapes.All[i];
                JobOffer j = null;
                var where = new SortedSet<int>();
                int tries = 0;
                for (int k = 0; k < 6000; k++)
                {
                    var pl = s.land ? land : wet;
                    int loc = pl[k % pl.Length];
                    var r = new System.Random(k * 7919 + i);
                    var o = s.viv > 0 ? TerraJobs.MakeViv(loc, r, 9) : s.land ? TerraJobs.Make(loc, r, 9) : Jobs.Make(loc, r, 9);
                    if (Scapes.For(o) != i) continue;
                    where.Add(loc);
                    tries++;
                    if (j == null || j.junk == 0 && o.junk > 0) j = o;
                }
                if (j == null) { Bk(s.name + ": no job has it", false); continue; }
                var w = World.I;
                Meta.I.board.Insert(0, j);
                w.S_Meta();
                if (i == from)
                {
                    Phone.Open();
                    yield return new WaitForSeconds(0.3f);
                    Phone.I.GoPublic(1);
                    yield return new WaitForSeconds(0.5f);
                    yield return Boot.Shot("sj_offer");
                    Phone.I.Close();
                }
                Log(i + " " + s.name + " at " + string.Join(",", where) + " (" + tries + " of 6000 offers): \"" + j.title + "\" $" + j.pay
                    + " / " + j.blurb);
                Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.5f);
                Cmd(x => x.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(2.6f);
                HUD.CloseAllPopups();
                w = World.I;
                w.TestHoldNpc = true;
                TankRt t = null;
                foreach (var x in JobTanks()) if ((x.v.spec.size - s.size).magnitude < 0.03f) { t = x; break; }
                if (t == null) { Bk(s.name + " is not at " + w.locId, false); continue; }
                int here = 0;
                foreach (var p in w.props.Values) if (p.tank == t.id && p.slot < 0 && PropArt.IsNatural(p.def.model)) here++;
                Bk("tank " + t.id + ": " + here + " of " + s.parts.Length + " pieces, complete " + Scapes.Complete(w, t) + ", "
                    + w.CountFish(FC.Tank, t.id) + " animals, floor " + (t.v.spec.substrate & 63) + " wall " + t.v.spec.background,
                    here >= s.parts.Length && Scapes.Complete(w, t) == i && (t.v.spec.substrate & 63) == s.floor);
                // nothing of the room in the tank's way
                var hits = Physics.OverlapBox(t.v.transform.TransformPoint(new Vector3(0, t.v.glassBottom + s.size.y * 0.5f, 0)),
                    new Vector3(s.size.x * 0.5f + 0.01f, s.size.y * 0.45f, s.size.z * 0.5f + 0.01f), t.v.transform.rotation, Layers.Solid,
                    QueryTriggerInteraction.Ignore);
                string bad = "";
                foreach (var h in hits) if (h.GetComponentInParent<TankView>() != t.v && h.GetComponentInParent<PropView>() == null)
                    bad += h.name + " ";
                Bk("free space round it" + (bad.Length > 0 ? ": " + bad : ""), bad.Length == 0);
                yield return FaceTank(t, Mathf.Max(0.9f, s.size.x * 0.75f), 0f);
                yield return Boot.Shot("sj_" + i.ToString("00") + "_before");
                // brush all of it from where a player can stand (the junk is out by then): how much of the dirt can be reached at all?
                float sum = 0;
                int n = 0;
                string left = "";
                foreach (var p in w.props.Values) if (p.tank == t.id && p.slot < 0 && !PropArt.IsNatural(p.def.model))
                    p.v.col.enabled = false;
                Physics.SyncTransforms();
                foreach (float far in new[] { 0.35f, 0.6f, 0.95f }) for (float sx = -0.8f; sx < 0.81f; sx += 0.2f)
                {
                    var eye = t.v.transform.TransformPoint(new Vector3(sx, 0, s.size.z * 0.5f + far));
                    eye.y = w.root.position.y + NetPlayer.EyeH;
                    for (float a = -s.size.x * 0.75f; a <= s.size.x * 0.75f; a += 0.025f)
                        for (float b = -0.35f; b <= s.size.y + 0.3f; b += 0.025f)
                        {
                        var d = t.v.transform.TransformPoint(new Vector3(a, t.v.glassBottom + b, 0)) - eye;
                        if (Physics.Raycast(eye, d.normalized, out var h, 2.4f, Layers.AimNoGlass, QueryTriggerInteraction.Ignore)
                            && w.PropAt(h.collider) is PropRt hp && hp.tank == t.id && hp.v.dirt != null)
                            hp.v.dirt.Stroke(hp.v.dirt.ToLocal(h.point), 0.06f, 255, -1);
                    }
                }
                foreach (var p in w.props.Values) if (p.tank == t.id && p.slot < 0 && p.v.dirt != null && PropArt.IsNatural(p.def.model))
                {
                    float cl = p.v.dirt.Clean01;
                    sum += cl;
                    n++;
                    if (cl < 0.93f) left += p.def.name + " " + Mathf.RoundToInt(cl * 100) + "%  " + InTheWay(p, t);
                }
                Bk("brush reaches " + Mathf.RoundToInt(sum / Mathf.Max(1, n) * 100) + "% of the dirt on " + n + " pieces"
                    + (left.Length > 0 ? " (" + left.Trim() + ")" : ""), n > 0 && sum / n > 0.93f);
                for (int k = 0; k < 4; k++) if (t.v.panes[k] != null)
                {
                    t.v.panes[k].ClearLayer(0);
                    t.v.panes[k].ClearLayer(1);
                }
                if (t.v.gravel != null) t.v.gravel.ClearLayer(-1);
                if (t.v.backDirt != null) t.v.backDirt.ClearLayer(-1);
                if (!s.land || s.viv > 0) { t.murk = 0; t.v.SetWater(t.level, 0, t.type); }
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("sj_" + i.ToString("00") + "_clean");
                // (a job can have a second, ordinary tank: only this one was brushed)
                string rest = "";
                foreach (var p in w.props.Values)
                    if (p.tank == t.id && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant) && p.v.dirt != null
                        && p.v.dirt.Clean01 < Jobs.CleanDone)
                        rest += p.def.name + " ";
                Bk("decor and plants left dirty: " + (rest == "" ? "none" : rest), rest == "");
                Cmd(x => x.B(TF.Cmd.Travel).I(0));
                yield return new WaitForSeconds(3f);
                HUD.CloseAllPopups();
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Vivariums (land and a pool): -tf_test viv [-tf_what pics | shop | job | setup | store].</summary>
    public static partial class TestBot
    {
        public static IEnumerator Viv(Transform world)
        {
            string what = Boot.Arg("what") ?? "pics";
            backsOk = true;
            if (what == "pics") { yield return VivPics(world); yield break; }
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            Meta.I.money = 20000;
            Meta.I.supplies[0] = 5;
            w.S_Meta();
            w.TestHoldNpc = true;
            HUD.CloseAllPopups();
            if (what == "store") yield return VivStore();
            else if (what == "job") yield return VivJob(false);
            else if (what == "setup") yield return VivJob(true);
            else yield return VivShop();
            Log(backsOk ? "VIV OK (" + what + ")" : "VIV FAIL (" + what + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static readonly List<FishSpecies> vivFolk = new List<FishSpecies>();

        /// <summary>The people of a finished vivarium: do they get along, in one climate, in the right water?</summary>
        static void CheckFolk(ScapeDef s)
        {
            vivFolk.Clear();
            string miss = "";
            float lo = -99, hi = 99, dl = 0, dh = 100;
            foreach (var n in s.fish)
            {
                var f = FishDB.ByName(n);
                if (f == null) { miss += n + " "; continue; }
                vivFolk.Add(f);
                if (f.critter != null)
                {
                    lo = Mathf.Max(lo, f.critter.tMin);
                    hi = Mathf.Min(hi, f.critter.tMax);
                    dl = Mathf.Max(dl, f.critter.hMin);
                    dh = Mathf.Min(dh, f.critter.hMax);
                    if (f.critter.pool != Water.None && f.critter.pool != (s.brack ? Water.Brackish : Water.Fresh)) miss += n + " (pool) ";
                }
                else if (f.water != Water.None && !s.brack && f.water != Water.Fresh || s.brack && f.water != Water.Brackish)
                    miss += n + " (water) ";
            }
            var k = Community.Check(vivFolk, out var a, out var b);
            int kinds = Community.Kinds(vivFolk, out bool pool, out bool land);
            Bk(s.name + ": " + s.fish.Length + " residents of " + kinds + " kinds, " + lo + "-" + hi + " °C, " + dl + "-" + dh + "%"
                + (k != Community.Clash.None ? ", " + Community.Say(k, a, b) : "") + (miss.Length > 0 ? ", wrong: " + miss : ""),
                k == Community.Clash.None && miss.Length == 0 && lo < hi && dl < dh && kinds >= Community.Full - (land && pool ? 1 : 0)
                    && pool && land);
        }

        static IEnumerator VivPics(Transform world)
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
            int no = -1;
            NatArt.Init();
            foreach (var sc in Scapes.All)
            {
                if (sc.viv == 0 || ++no < from || no > to) continue;
                CheckFolk(sc);
                var s = sc.size;
                sw.Restart();
                var tv = TankView.Build(world, sc.Spec(new TankSpec { standHeight = 0.75f }), new Vector3(0, 0, -3f), 0, 0);
                long a = sw.ElapsedMilliseconds;
                var lt = Locations.VivDisplay(tv, new System.Random(3), sc);
                var (lc, lk) = TankLight.Look(ItemDB.LandEquip(EquipType.Light, 2).model);
                tv.SetLed(true, lc, lk);
                long ms = sw.ElapsedMilliseconds;
                Vector3 T(float x, float y, float z) => tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + y, z));
                float fov = 40;
                Boot.Cam.fieldOfView = fov;
                float far = Mathf.Max(s.x * 0.56f / 1.7778f, s.y * 0.6f) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) + s.z * 0.5f;
                string id = no.ToString("0");
                Log(id + " " + sc.name + ": tank " + a + " ms, rest " + (ms - a) + " ms, " + Tris(lt) / 1000 + "k triangles, pool "
                    + tv.PoolLitres.ToString("0") + " L, " + ((tv.PoolTopLocal - tv.BedY(tv.PoolDeep.x, tv.PoolDeep.z)) * 100).ToString("0")
                    + " cm deep");
                Fit(sc, tv);
                cam.position = T(0, s.y * 0.62f, far);
                cam.LookAt(T(0, s.y * 0.46f, 0));
                yield return new WaitForSeconds(3.5f);
                yield return Boot.Shot("va_" + id);
                cam.position = T(s.x * 0.34f, s.y * 0.7f, s.z * 0.5f + 0.32f);
                cam.LookAt(T(-s.x * 0.1f, s.y * 0.22f, -s.z * 0.05f));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("vb_" + id);
                var pd = tv.PoolDeep;
                cam.position = T(pd.x * 0.7f, VivTop(tv) - 0.02f, s.z * 0.5f + 0.24f);
                cam.LookAt(T(pd.x * 0.7f, VivTop(tv) - 0.05f, -s.z * 0.1f));
                yield return new WaitForSeconds(0.2f);
                yield return Boot.Shot("vc_" + id);
                // everybody with legs from close by
                var done = new HashSet<FishSpecies>();
                for (int i = 0; i < lt.fish.Count; i++)
                {
                    var f = lt.fish[i];
                    if (f.sp.critter == null || !done.Add(f.sp)) continue;
                    var p = f.pos;
                    float d = Mathf.Max(0.22f, f.sp.length * 1.5f);
                    var face = f.surf == 4 ? Vector3.forward
                        : Vector3.Lerp(Quaternion.Euler(0, f.yaw + 40f, 0) * Vector3.forward, Vector3.forward, 0.75f).normalized;
                    var eye = tv.LocalToWorld(p + face * d + Vector3.up * d * 0.5f);
                    cam.position = eye;
                    cam.LookAt(tv.LocalToWorld(p + Vector3.up * 0.01f));
                    yield return new WaitForSeconds(0.1f);
                    yield return Boot.Shot("vd_" + id + "_" + f.sp.name.Replace(" ", "").Replace("-", ""));
                }
                foreach (var f in lt.fish) if (f.wet == CritterSim.Perched)
                    Log("  " + f.sp.name + " hangs at " + f.pos.ToString("0.00") + ", bed " + tv.BedY(f.pos.x, f.pos.z).ToString("0.00"));
                // who is where: land animals not under water, fish in it, everybody inside
                string bad = "";
                int swims = 0, walks = 0;
                foreach (var f in lt.fish)
                {
                    var p = f.pos;
                    float bed = tv.BedY(p.x, p.z);
                    bool inside = Mathf.Abs(p.x) < s.x * 0.5f && Mathf.Abs(p.z) < s.z * 0.5f;
                    if (f.sp.critter == null)
                    {
                        swims++;
                        if (!inside || p.y > tv.PoolTopLocal + 0.03f || p.y < bed - 0.01f)
                            bad += f.sp.name + " " + p.ToString("0.00") + " bed " + bed.ToString("0.00") + "; ";
                    }
                    else
                    {
                        walks++;
                        if (!inside || p.y < bed - 0.03f)
                            bad += f.sp.name + " " + p.ToString("0.00") + " bed " + bed.ToString("0.00") + "; ";
                    }
                }
                Bk("  " + swims + " in the pool, " + walks + " with legs" + (bad.Length > 0 ? ", out of place: " + bad : ""),
                    bad.Length == 0);
                tv.gameObject.SetActive(false);
                Object.Destroy(tv.gameObject);
                yield return null;
            }
            Log(backsOk ? "VIV OK (pics)" : "VIV FAIL (pics)");
            Application.Quit();
        }

        static float VivTop(TankView tv) => tv.PoolTopLocal - tv.glassBottom;

        // ---------------- the van's lettering: both sides, and does every line stay inside its field
        public static IEnumerator VanSign()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            w.TestHoldNpc = true;
            HUD.CloseAllPopups();
            Transform van = null;
            foreach (var it in Object.FindObjectsByType<Interact>(FindObjectsInactive.Exclude))
                if (it.kind == IK.Van && it.transform.Find("Label") != null)
                    van = it.transform;
            if (van == null)
            {
                Log("VAN FAIL (no van)");
                Application.Quit();
                yield break;
            }
            bool ok = true;
            foreach (var f in Locations.VanFields)
            {
                int n = 0;
                foreach (var t in van.GetComponentsInChildren<TMPro.TextMeshPro>())
                {
                    if (t.transform.parent != van || t.transform.localPosition.x * f.side < 0) continue;
                    t.ForceMeshUpdate();
                    var b = t.textBounds;
                    var c = van.InverseTransformPoint(t.transform.TransformPoint(b.center));
                    float hw = b.size.x * 0.5f, hh = b.size.y * 0.5f;
                    bool fine = c.z - hw > f.z - f.w * 0.5f - 0.02f && c.z + hw < f.z + f.w * 0.5f + 0.02f && c.y - hh > f.y0
                        && c.y + hh < f.y1;
                    ok &= fine;
                    n++;
                    Log((f.side > 0 ? "right" : "left") + " '" + t.text + "' z " + (c.z - hw).ToString("0.00") + ".."
                        + (c.z + hw).ToString("0.00") + " y " + (c.y - hh).ToString("0.00") + ".." + (c.y + hh).ToString("0.00")
                        + (fine ? "  OK" : "  FAIL"));
                }
                ok &= n == 3;
                yield return LookFrom(van.TransformPoint(new Vector3(f.side * 3.3f, 0, f.z - 0.3f)),
                    van.TransformPoint(new Vector3(f.side, 1.2f, f.z - 0.3f)));
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot(f.side > 0 ? "van_right" : "van_left");
                yield return LookFrom(van.TransformPoint(new Vector3(f.side * 3.6f, 0, -3.2f)),
                    van.TransformPoint(new Vector3(f.side, 1.1f, -0.4f)));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot(f.side > 0 ? "van_right_far" : "van_left_far");
            }
            foreach (float s in new[] { 1f, -1f })
            {
                yield return LookFrom(van.TransformPoint(new Vector3(s * 4.2f, 0, -4.5f)),
                    van.TransformPoint(new Vector3(0, 1.35f, -4.5f)));
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot(s > 0 ? "van_trailer_right" : "van_trailer_left");
            }
            // every other word in town: is it wider than the board it is written on
            int signs = 0, wide = 0;
            foreach (var t in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Exclude))
            {
                var par = t.transform.parent;
                var mf = par != null ? par.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null || t.name != "Label") continue;
                t.ForceMeshUpdate();
                var tb = t.textBounds;
                if (tb.size.x < 0.01f) continue;
                signs++;
                // (floats above it)
                var mb = mf.sharedMesh.bounds;
                var q = par.InverseTransformPoint(t.transform.TransformPoint(tb.center));
                var ax = par.InverseTransformVector(t.transform.right * tb.size.x * 0.5f);
                if (Mathf.Abs(q.y - mb.center.y) > mb.extents.y) continue;
                float over = Mathf.Max(Mathf.Abs(q.x - mb.center.x) + Mathf.Abs(ax.x) - mb.extents.x,
                    Mathf.Abs(q.z - mb.center.z) + Mathf.Abs(ax.z) - mb.extents.z - 0.05f);
                if (over > 0.005f)
                {
                    wide++;
                    Log("sticks out " + over.ToString("0.00") + " m: '" + t.text + "' on " + par.name);
                }
            }
            Log(signs + " signs, " + wide + " wider than their board");
            var board = System.Array.Find(World.I.root.GetComponentsInChildren<Transform>(), x => x.name == "ShopSign");
            if (board != null)
            {
                yield return LookFrom(board.TransformPoint(new Vector3(0, -3.3f, 6.5f)), board.position);
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("van_shop_sign");
            }
            Log(ok ? "VAN OK" : "VAN FAIL");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }

        // ---------------- two players (TF_MODE=viv Tools/lan.sh): the guest fills the pool, lets everybody in and feeds them
        static TankRt VivTank()
        {
            if (World.I != null) foreach (var t in World.I.tanks.Values)
                if (t.Viv) return t;
            return null;
        }

        static string VivSums(TankRt t)
        {
            var w = World.I;
            int np = 0, pool = 0;
            long ps = 0;
            foreach (var p in w.props.Values) if (p.tank == t.id)
            {
                np++;
                var q = t.v.WorldToLocal(p.T.position);
                ps += p.id * 31 + p.def.id + Mathf.RoundToInt(q.y * 40f) * 7;
            }
            foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.sp.critter == null) pool++;
            return "animals " + w.CountFish(FC.Tank, t.id) + " (" + pool + " fish) props " + np + "/" + ps + " pool "
                + Mathf.RoundToInt(t.level * 20) + " " + t.Wet + " pump " + t.v.pump + " deep "
                + (t.v.PoolTopLocal - t.v.BedY(t.v.PoolDeep.x, t.v.PoolDeep.z)).ToString("0.00") + " " + t.v.spec.viv + "/"
                + t.v.spec.background + "/" + (t.v.spec.substrate & 63) + " harmony " + w.Harmony(t) + " glass " + t.v.panes[0].Checksum();
        }

        public static IEnumerator VivHost()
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
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.JungleWall, 0, true, VivShape.Side), 1),
                w.root.InverseTransformPoint(pos), yaw - w.root.eulerAngles.y, 0, 0, Water.Land, 5, 60, true);
            int tid = t.id;
            t.temp = 25f;
            t.hum = 84f;
            foreach (var et in new[] { EquipType.Heater, EquipType.Light, EquipType.AirPump })
                w.S_SpawnProp(ItemDB.LandEquip(et, 2).id, Vector3.zero, Quaternion.identity, false, tid, (int)et);
            foreach (var (pm, x, z) in new[] { (PM.S_Waterfall, 0f, -0.08f), (PM.S_ShoreRoot, -0.05f, 0.12f), (PM.S_PeaceLily, 0.4f, -0.1f),
                (PM.S_PondLily, -0.38f, 0.05f) })
                w.S_SpawnProp(ItemDB.ByModel(pm).id, t.v.LocalToWorld(new Vector3(x, t.v.BedY(x, z), z)), t.v.transform.rotation, false,
                    tid);
            w.Flush();
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) cp = p;
            if (cp == null)
            {
                Log("no client  VIVHOST FAIL");
                Application.Quit();
                yield break;
            }
            yield return FaceTank(t, 1.7f, 0f, 1.0f);
            t0 = 0;
            while (t.level < 0.9f && t0 < 30f) { t0 += Time.deltaTime; yield return null; }
            float lv = t.level;
            yield return Boot.Shot("vh1_filled");
            foreach (var (n, k) in new[] { ("Vampire Crab", 3), ("Chili Rasbora", 5), ("Cherry Shrimp", 3) })
            {
                var sp = FishDB.ByName(n);
                int was = w.CountFish(FC.Tank, tid);
                w.S_SpawnProp(sp.critter != null ? ItemDB.CritterBox : ItemDB.FishBag, cp.transform.position + Vector3.up,
                    Quaternion.identity, false, -1, -1, 0, 0, sp.id, k, cp.OwnerClientId);
                w.Flush();
                t0 = 0;
                while (w.CountFish(FC.Tank, tid) < was + k && t0 < 12f) { t0 += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(0.6f);
            }
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("vh2_tenants");
            yield return new WaitForSeconds(6f);
            int nn = w.CountFish(FC.Tank, tid);
            Log("host: " + nn + " animals, pool " + Mathf.RoundToInt(lv * 100) + "%, mix left " + Meta.I.supplies[3] + ", harmony "
                + w.Harmony(t) + (nn == 11 && lv > 0.85f && Meta.I.supplies[3] == 3 && w.Harmony(t) ? "  VIVHOST OK" : "  VIVHOST FAIL"));
            Log("host sums " + VivSums(t));
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator VivJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var w = World.I;
            float t0 = 0;
            TankRt t = null;
            while (t == null && t0 < 10f)
            {
                t0 += Time.deltaTime;
                t = VivTank();
                yield return null;
            }
            if (t == null)
            {
                Log("client: no vivarium  VIVJOIN FAIL");
                Application.Quit();
                yield break;
            }
            yield return new WaitForSeconds(3f);
            int tid = t.id;
            yield return Fill(t, false);
            yield return FaceTank(t, 0.8f, 0f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("vj0_filled");
            for (int k = 0; k < 3; k++)
            {
                PropRt b = null;
                t0 = 0;
                while (b == null && t0 < 20f)
                {
                    t0 += Time.deltaTime;
                    b = FindProp(p => p.holder == NetBoot.LocalId && (p.def.id == ItemDB.CritterBox || p.def.id == ItemDB.FishBag));
                    yield return null;
                }
                if (b == null) { Log("client: nothing to let in  VIVJOIN FAIL"); break; }
                int bid = b.id;
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(tid));
                yield return new WaitForSeconds(0.5f);
            }
            {
                var fa = new Vector3(t.v.PoolDeep.x, t.v.PoolTopLocal + 0.1f, t.v.PoolDeep.z);
                Cmd(x => x.B(TF.Cmd.Feed).I(tid).V(fa));
            }
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("vj1_dinner");
            int nn = w.CountFish(FC.Tank, tid);
            Log("client: " + nn + " animals, " + Pool(t) + (nn == 11 && t.level > 0.85f ? "  VIVJOIN OK" : "  VIVJOIN FAIL"));
            string s = "";
            float t1 = 0;
            while (NetGame.I != null && World.I != null && t1 < 25f && t.v != null)
            {
                t1 += 0.25f;
                s = VivSums(t);
                yield return new WaitForSeconds(0.25f);
            }
            Log("client sums " + s);
            Application.Quit();
        }

        // ------------------------------------------------------------------ in the game
        static string Pool(TankRt t) => Mathf.RoundToInt(t.level * 100) + "% " + t.Wet + " murk " + t.murk.ToString("0.00");

        static IEnumerator Fill(TankRt t, bool salt, float to = 0.95f)
        {
            int tid = t.id;
            yield return HandsFree();
            yield return GrabHose(salt ? 1 : 0);
            byte b = (byte)(salt ? Water.Salt : Water.Fresh);
            for (float q = 0; q < 12f && t.level < to; q += 0.1f)
            {
                Cmd(x => x.B(TF.Cmd.Water).I(tid).F(0.08f).B(b));
                yield return new WaitForSeconds(0.1f);
            }
            Cmd(x => x.B(TF.Cmd.HoseDrop).B((byte)(salt ? 1 : 0)));
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator Drain(TankRt t)
        {
            int tid = t.id;
            for (float q = 0; q < 12f && t.level > 0.01f; q += 0.1f)
            {
                Cmd(x => x.B(TF.Cmd.Water).I(tid).F(-0.15f).B((byte)Water.Fresh));
                yield return new WaitForSeconds(0.1f);
            }
        }

        static IEnumerator Settle(TankRt t, string kind, int n)
        {
            var w = World.I;
            var sp = FishDB.ByName(kind);
            var g = Give(sp.critter != null ? ItemDB.CritterBox : ItemDB.FishBag, sp.id, n);
            int gid = g.id, tid = t.id, was = w.CountFish(FC.Tank, tid);
            yield return new WaitForSeconds(0.3f);
            yield return FaceTank(t, 0.9f, 0f);
            Cmd(x => x.B(TF.Cmd.BagRelease).I(gid).I(tid));
            yield return new WaitForSeconds(0.6f);
            Bk(n + " x " + kind + " moved in", w.CountFish(FC.Tank, tid) == was + n);
            yield return HandsFree();
        }

        /// <summary>A vivarium in the shop, from the box to a whole little world: pump, hoses, brackish by mistake, tenants, a quarrel,
        /// food, net and bucket, night, save and load, phone, designer.</summary>
        static IEnumerator VivShop()
        {
            var w = World.I;
            ulong me = NetBoot.LocalId;
            int bad = 0;
            string badS = "";
            for (int v = 1; v <= 4; v++) for (float x = 0.8f; x < 2.45f; x += 0.4f)
                foreach (int bg in new[] { 0, (int)BackArt.JungleWall, BackArt.TreeFern })
                {
                    int p = ItemDB.PackSpec(x, 0.8f, 0.6f, 2, 1, bg, 0, true, v);
                    var c = ItemDB.CustomSpec(p, 1);
                    if (c.viv != v || c.water != Water.Land || c.background != bg || Mathf.Abs(c.size.x - x) > 0.051f || c.frame != 2)
                    {
                        bad++;
                        badS = v + "/" + x + "/" + bg + " -> " + c.viv + "/" + c.size + "/" + c.background;
                    }
                }
            Bk("packed vivariums come out as they went in " + badS, bad == 0);
            var old = FirstTank();
            var pos = old.v.transform.position;
            float yaw = old.v.transform.eulerAngles.y;
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == old.id) w.S_RemoveFish(f);
            int oid = old.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
            yield return new WaitForSeconds(0.6f);
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.TreeFern, 0, true, VivShape.Front), 1),
                w.root.InverseTransformPoint(pos), yaw - w.root.eulerAngles.y, 0, 0, Water.Land, 5, 0, true);
            w.Flush();
            int tid = t.id;
            yield return new WaitForSeconds(0.4f);
            yield return FaceTank(t, 1.0f, 0f);
            yield return Boot.Shot("vs01_empty");
            Bk("vivarium " + tid + ", " + Pool(t) + ", " + t.v.PoolLitres.ToString("0") + " L",
                t.Viv && t.Land && !t.Dry && t.level < 0.02f);
            // pump, lamp: and the aquarium's own pump stays out
            var wrong = Give(ItemDB.Equip(EquipType.AirPump, 1).id);
            int wid = wrong.id;
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.Install).I(wid).I(tid));
            yield return new WaitForSeconds(0.3f);
            Bk("an aquarium's air pump stays in the hand", w.props[wid].tank < 0);
            w.S_RemoveProp(w.props[wid]);
            yield return new WaitForSeconds(0.2f);
            foreach (var et in new[] { EquipType.AirPump, EquipType.Heater, EquipType.Light })
            {
                var g = Give(ItemDB.LandEquip(et, 1).id);
                int gid = g.id;
                yield return new WaitForSeconds(0.3f);
                if (et == EquipType.AirPump)
                {
                    yield return FaceTank(t, 0.9f, 0.1f);
                    yield return Boot.Shot("vs02_pump_in_hand");
                }
                Cmd(x => x.B(TF.Cmd.Install).I(gid).I(tid));
                yield return new WaitForSeconds(0.4f);
                Bk("installed " + g.def.name, w.props.TryGetValue(gid, out var gp) && gp.tank == tid && gp.slot == (int)et);
            }
            var put = new List<PropRt>();
            foreach (var (pm, x, z) in new[] { (PM.S_Waterfall, -0.28f, -0.06f), (PM.S_ShoreRoot, 0.25f, 0.02f),
                (PM.S_PeaceLily, 0.42f, -0.12f), (PM.S_PebbleShore, 0f, 0.06f), (PM.S_PondLily, 0.3f, 0.2f) })
            {
                var d = ItemDB.ByModel(pm);
                var h = Give(d.id);
                int hid = h.id;
                yield return new WaitForSeconds(0.15f);
                var at = t.v.LocalToWorld(new Vector3(x, t.v.BedY(x, z), z));
                Cmd(q => q.B(TF.Cmd.Place).I(hid).V(at).Q(t.v.transform.rotation).I(tid));
                yield return new WaitForSeconds(0.2f);
                Bk("placed " + d.name, h.tank == tid);
                put.Add(h);
                if (h.tank != tid) yield return HandsFree();
            }
            // the wrong hose first
            yield return Fill(t, true, 0.4f);
            Bk("the salt hose makes it " + Pool(t), t.Wet == Water.Brackish && t.level > 0.3f);
            yield return Drain(t);
            yield return Fill(t, false);
            Bk("emptied and filled with the fresh hose: " + Pool(t), t.Wet == Water.Fresh && t.level > 0.9f);
            yield return FaceTank(t, 0.9f, 0.05f);
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("vs03_filled");
            {
                var l = t.v.WorldToLocal(put[4].T.position);
                Bk("the pond lily floats " + ((l.y - t.v.PoolTopLocal) * 100).ToString("0.0") + " cm from the water line",
                    Mathf.Abs(l.y - t.v.PoolTopLocal) < 0.03f);
            }
            // tenants
            yield return Settle(t, "Vampire Crab", 3);
            yield return Settle(t, "Cherry Shrimp", 4);
            int st0 = Meta.I.Get(Stat.Worlds), xp0 = Meta.I.xp;
            yield return Settle(t, "Chili Rasbora", 6);
            yield return FaceTank(t, 0.8f, 0.05f);
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("vs04_tenants");
            TurnDial(t);
            yield return WaitFor(() =>
            {
                if (t.hum < 78f)
                {
                    var at = t.v.LocalToWorld(new Vector3(0, t.v.baseY + 0.1f, 0));
                    Cmd(x => x.B(TF.Cmd.Mist).I(tid).V(at));
                }
                return w.ClimateOk(t) && Meta.I.Get(Stat.Worlds) > st0;
            }, 70f);
            Bk("harmony " + w.Harmony(t) + ", climate " + Clim(t) + ", worlds " + st0 + " -> " + Meta.I.Get(Stat.Worlds) + ", xp +"
                + (Meta.I.xp - xp0), w.Harmony(t) && Meta.I.Get(Stat.Worlds) == st0 + 1);
            yield return Boot.Shot("vs05_harmony");
            // somebody who doesn't belong
            yield return Settle(t, "Fire-bellied Newt", 1);
            yield return new WaitForSeconds(0.5f);
            yield return FaceTank(t, 0.8f, 0f);
            yield return new WaitForSeconds(0.5f);
            w.Residents(t, vivFolk);
            Bk("a newt among the crabs: harmony " + w.Harmony(t), !w.Harmony(t));
            yield return Boot.Shot("vs06_newt");
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.cid == tid && f.c == FC.Tank && f.a.sp.name == "Fire-bellied Newt")
                w.S_RemoveFish(f);
            yield return Settle(t, "Mudskipper".Length > 0 && FishDB.ByName("Fiddler Crab") != null ? "Fiddler Crab" : "Vampire Crab", 1);
            w.Residents(t, vivFolk);
            FishSpecies fc = FishDB.ByName("Fiddler Crab");
            if (fc != null)
                Bk("a fiddler crab in fresh water says " + World.Grumble(t, fc, vivFolk, out _),
                    World.Grumble(t, fc, vivFolk, out _) == Community.Clash.Water);
            yield return FaceTank(t, 0.8f, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("vs07_fiddler");
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.cid == tid && f.c == FC.Tank && f.a.sp == fc) w.S_RemoveFish(f);
            // dinner: some falls on land, some on the water
            Meta.I.supplies[3] = 5;
            w.S_Meta();
            {
                var fa = new Vector3(t.v.PoolDeep.x, t.v.PoolTopLocal + 0.1f, t.v.PoolDeep.z);
                Cmd(x => x.B(TF.Cmd.Feed).I(tid).V(fa));
            }
            yield return new WaitForSeconds(1.8f);
            yield return Boot.Shot("vs08_dinner");
            var meal = Feeding.All.Count > 0 ? Feeding.All[0] : null;
            int ate = 0;
            yield return WaitFor(() =>
            {
                if (meal != null) ate = meal.Eaten;
                return ate > 2;
            }, 14f);
            Bk("eaten: " + ate + " bits", ate > 1);
            // the net: a fish out of the pool into the bucket and home again; a crab into the carrier
            var bk = FindProp(p => p.def.id == ItemDB.Bucket)
                ?? w.S_SpawnProp(ItemDB.Bucket, PlayerController.I.transform.position, Quaternion.identity);
            int bid = bk.id;
            w.TestPut(bk, t.v.transform.position + t.v.transform.forward * 1.1f + t.v.transform.right * 0.7f);
            Cmd(x => x.B(TF.Cmd.Bucket).B(0).I(bid).I(tid));
            yield return new WaitForSeconds(0.4f);
            PlayerTools.I.SetTool(ToolId.Net);
            yield return FaceTank(t, 0.7f, 0f);
            yield return new WaitForSeconds(0.3f);
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount + 1;
            float nt = 0;
            while (nt < 9f && w.CountFish(FC.Net, (int)me) == 0)
            {
                nt += Time.deltaTime;
                FishRt a1 = null;
                foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == tid && f.a.sp.critter == null)
                {
                    a1 = f;
                    break;
                }
                if (a1 != null) PlayerController.I.LookAtPoint(t.v.LocalToWorld(a1.a.pos));
                yield return null;
            }
            yield return Boot.Shot("vs09_net");
            In.FakeLMB = false;
            int netted = w.CountFish(FC.Net, (int)me);
            Bk("netted out of the pool: " + netted + " after " + nt.ToString("0.0") + " s", netted > 0);
            yield return new WaitForSeconds(0.3f);
            { var home = new Vector3(0, 0, 0); Cmd(x => x.B(TF.Cmd.NetRelease).B(1).I(tid).V(home)); }
            yield return new WaitForSeconds(0.6f);
            Bk("back in the pool: net " + w.CountFish(FC.Net, (int)me) + ", tank " + w.CountFish(FC.Tank, tid),
                w.CountFish(FC.Net, (int)me) == 0 && w.CountFish(FC.Tank, tid) == 13);
            PlayerTools.I.SetTool(ToolId.Hands);
            // pulled pump: the fall runs dry; the pool goes murky slowly
            var pump = FindProp(p => p.tank == tid && p.slot == (int)EquipType.AirPump);
            int pid = pump.id;
            yield return HandsFree();
            Cmd(x => x.B(TF.Cmd.Unmount).I(pid));
            yield return new WaitForSeconds(1.2f);
            Bk("without its pump: runs " + w.PumpRuns(t) + ", shown " + t.v.pump, !w.PumpRuns(t) && t.v.pump == 0);
            Cmd(x => x.B(TF.Cmd.Install).I(pid).I(tid));
            yield return new WaitForSeconds(1f);
            Bk("pump back in, shown " + t.v.pump, t.v.pump > 0);
            // the night, save and load
            Cmd(x => x.B(TF.Cmd.Sleep));
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            Bk("after a night: " + w.Mess(tid) + " things to pick up, " + Pool(t) + ", growths " + w.GrowthCount(tid),
                w.GrowthCount(tid) == 0 && t.level > 0.7f);
            yield return FaceTank(t, 0.8f, -0.05f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("vs10_morning");
            string S()
            {
                TankRt lt = null;
                foreach (var x in World.I.tanks.Values) if (x.Viv) lt = x;
                if (lt == null) return "gone";
                int np = 0;
                foreach (var p in World.I.props.Values) if (p.tank == lt.id) np++;
                return "viv " + lt.v.spec.viv + " wall " + lt.v.spec.background + " " + lt.Wet + " props " + np + " animals "
                    + World.I.CountFish(FC.Tank, lt.id) + " level " + Mathf.RoundToInt(lt.level * 10);
            }
            string sa = S();
            int wl = Meta.I.Get(Stat.Worlds);
            Session.Leave(true);
            yield return new WaitForSeconds(1.5f);
            Session.Host(9, false);
            yield return WaitGame();
            w = World.I;
            HUD.CloseAllPopups();
            string sb = S();
            Bk("saved " + sa + ", loaded " + sb, sa == sb);
            t = null;
            foreach (var x in w.tanks.Values) if (x.Viv) t = x;
            yield return FaceTank(t, 0.8f, 0f);
            yield return new WaitForSeconds(3f);
            yield return Boot.Shot("vs11_loaded");
            Bk("the old world is no news", Meta.I.Get(Stat.Worlds) == wl);
            // phone, designer
            Phone.Open();
            yield return new WaitForSeconds(0.4f);
            for (int c = 0; c < 5; c++)
            {
                int cat = new[] { 1, 2, 3, 5, 6 }[c];
                Phone.I.TestMart(cat, 0, true, true);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot("vs2" + c + "_mart" + cat);
            }
            Phone.I.TestFishMart(3);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("vs30_fishmart");
            for (int i = 0; i < FishDB.Count; i++) if (FishDB.Get(i).critter != null) Meta.I.dex[i] = (byte)(i % 3 + 1);
            w.S_Meta();
            foreach (var n in new[] { "Vampire Crab", "Painted Turtle", "Atlantic Mudskipper" }) if (FishDB.ByName(n) is FishSpecies dx)
            {
                Phone.I.TestDex(dx.id, 2);
                yield return new WaitForSeconds(1f);
                yield return Boot.Shot("vs31_dex_" + n.Replace(" ", ""));
            }
            Phone.I.Close();
            yield return new WaitForSeconds(0.4f);
            for (int v = 1; v <= 4; v++)
            {
                TankBuilderUI.TestSet(v == 1 ? 1.6f
                    : 1.2f, v == 3 ? 0.6f : 1.0f, 0.7f, 1, 1, v == 2 ? BackArt.JungleWall : BackArt.TreeFern, 0, true, v);
                yield return LookFrom(w.root.TransformPoint(w.info.tankCounter) + Vector3.back * 1.5f,
                    w.root.TransformPoint(w.info.tankCounter));
                TankBuilderUI.Open();
                yield return new WaitForSeconds(1.6f);
                yield return Boot.Shot("vs4" + v + "_designer");
                TankBuilderUI.Close();
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>The two vivariums in Scales & Tails, and what the shop sells for them.</summary>
        static IEnumerator VivStore()
        {
            var w = World.I;
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
            int want = 0, got = 0;
            string miss = "";
            foreach (var d in ItemDB.All) if (d.viv && !d.hidden && d.cat != ItemCat.Tank)
            {
                want++;
                if (StoreSlot(s => s.item == d.id) >= 0) got++; else miss += d.name + ", ";
            }
            Bk("Scales & Tails has " + got + " of " + want + " vivarium things" + (miss.Length > 0 ? " (not: " + miss + ")" : ""),
                got == want);
            foreach (var (name, at,
                look) in new[] { ("vt01_in", R(57f, 0, 27f), R(57f, 1.2f, 37f)), ("vt02_wall", R(57f, 0, 33.4f), R(57f, 1.2f, 37f)),
                    ("vt03_left", R(58.4f, 0, 34.9f), R(58.4f, 1.05f, 37f)), ("vt04_right", R(56.2f, 0, 34.9f), R(56.2f, 1.05f, 37f)),
                    ("vt05_left_end", R(60.4f, 0, 34.2f), R(61.6f, 1.1f, 37f)),
                    ("vt06_right_end", R(53.6f, 0, 34.2f), R(52.4f, 1.1f, 37f)) })
            {
                yield return LookFrom(at, look);
                yield return new WaitForSeconds(1f);
                yield return Boot.Shot(name);
            }
        }

        /// <summary>A vivarium job (or a set-up) at -tf_loc, every task done through the commands a player's tools send.</summary>
        static IEnumerator VivJob(bool setup)
        {
            var w = World.I;
            int loc = int.Parse(Boot.Arg("loc", "3")), si = int.Parse(Boot.Arg("scape", "-1"));
            JobOffer j = null;
            var r = new System.Random(int.Parse(Boot.Arg("seed", "11")));
            for (int i = 0; i < 400; i++)
            {
                j = TerraJobs.MakeViv(loc, r, 6, setup);
                if (j.Viv && (si < 0 || Scapes.For(j) == si)) break;
            }
            var sc = Scapes.All[Scapes.For(j)];
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("vj00_offer");
            Phone.I.Close();
            Log("job: " + j.title + " (" + sc.name + ") $" + j.pay + " / " + j.fish + " animals / " + j.blurb);
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.8f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            w = World.I;
            w.TestHoldNpc = true;
            string Prog()
            {
                string s = "";
                foreach (int x in Jobs.Order(j))
                    s += Jobs.TaskShortName(x, loc, j.water) + " " + Mathf.RoundToInt(Meta.I.prog[x] * 100) + "%, ";
                return s;
            }
            TankRt v = null;
            var list = new List<TankRt>(w.tanks.Values);
            foreach (var x in list) if (x.Viv) v = x;
            Bk("at " + w.locId + " with " + list.Count + " tanks, a vivarium " + (v != null) + ", animals " + w.jobFish.Count,
                w.locId == loc && v != null);
            if (v == null) yield break;
            int vid = v.id;
            yield return FaceTank(v, Mathf.Max(0.9f, sc.size.x * 0.65f), 0f);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("vj01_before");
            Log("pool " + Pool(v) + ", " + Clim(v));
            yield return LookFrom(w.root.TransformPoint(w.info.van) + w.root.TransformDirection(new Vector3(0, 0, -3f)), w.BucketSpot());
            yield return Boot.Shot("vj02_van");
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
            IEnumerator Take(PropRt p)
            {
                int id = p.id;
                w.TestPut(p, PlayerController.I.transform.position + Vector3.right * 0.4f);
                Cmd(x => x.B(TF.Cmd.Hold).I(id));
                yield return new WaitForSeconds(0.25f);
            }
            PropRt car = FindProp(p => p.def.id == ItemDB.Carrier), buck = FindProp(p => p.def.id == ItemDB.Bucket);
            if (!setup) Bk("carrier and bucket by the van", car != null && buck != null);
            foreach (var t in list)
            {
                int tid = t.id;
                yield return FaceTank(t, 0.8f, 0f);
                if (j.Has(Task.Catch))
                {
                    if (t.Viv)
                    {
                        yield return Take(buck);
                        int b0 = buck.id;
                        Cmd(x => x.B(TF.Cmd.Bucket).B(0).I(b0).I(tid));
                        yield return new WaitForSeconds(0.3f);
                        Bk("bucket scooped out of the pool: " + buck.count + "% " + (Water)buck.content, buck.count > 20);
                        yield return HandsFree();
                    }
                    foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == tid)
                        w.S_MoveFish(f, FC.Bucket, f.a.sp.critter != null ? car.id : buck.id, Vector3.zero);
                }
                if (t.Viv && !setup)
                {
                    yield return Drain(t);
                    yield return FaceTank(t, 0.8f, 0f);
                    yield return new WaitForSeconds(1.5f);
                    yield return Boot.Shot("vj03_drained");
                    Log("drained " + Pool(t) + "; " + Prog());
                }
                if (setup && FindProp(
                    p => p.def.substrate >= 0 && p.holder == World.NoOne && (t.Viv ? p.def.substrate == sc.floor : true)) is PropRt sack)
                {
                    int id = sack.id;
                    yield return Take(sack);
                    Cmd(x => x.B(TF.Cmd.Pour).I(id).I(tid));
                    yield return new WaitForSeconds(3.4f);
                    yield return HandsFree();
                }
                if (setup && FindProp(
                    p => p.def.backdrop > 0 && (t.Viv ? p.def.backdrop == sc.back : BackArt.Fits(p.def.backdrop, Water.Land))) is PropRt bp)
                {
                    int id = bp.id;
                    yield return Take(bp);
                    Cmd(x => x.B(TF.Cmd.Backdrop).I(id).I(tid));
                    yield return new WaitForSeconds(1.4f);
                    yield return HandsFree();
                }
                foreach (var p in new List<PropRt>(w.props.Values)) if (p.def.cat == ItemCat.Equipment && p.tank == tid && p.broken)
                {
                    int id = p.id;
                    Log("broken: " + p.def.name);
                    Cmd(x => x.B(TF.Cmd.Unmount).I(id));
                    yield return new WaitForSeconds(0.3f);
                    yield return HandsFree();
                }
                foreach (var p in new List<PropRt>(w.props.Values))
                    if (p.def.cat == ItemCat.Equipment && p.def.land && p.tank < 0 && !p.broken
                        && (p.def.equip != EquipType.AirPump || t.Viv))
                    {
                        bool has = false;
                        foreach (var q in w.props.Values) if (q.tank == tid && q.slot == (int)p.def.equip) has = true;
                        if (has) continue;
                        int id = p.id;
                        yield return Take(p);
                        Cmd(x => x.B(TF.Cmd.Install).I(id).I(tid));
                        yield return new WaitForSeconds(0.3f);
                        if (p.tank < 0) yield return HandsFree();
                    }
                foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tid && ItemDB.IsJunk(p.def.id))
                {
                    w.S_RemoveProp(p);
                }
                yield return new WaitForSeconds(0.1f);
                for (int i = 0; i < 4; i++) if (t.v.panes[i] != null)
                {
                    t.v.panes[i].ClearLayer(0);
                    t.v.panes[i].ClearLayer(1);
                }
                if (t.v.gravel != null) t.v.gravel.ClearLayer(-1);
                if (t.v.backDirt != null) t.v.backDirt.ClearLayer(-1);
                foreach (var p in w.props.Values) if (p.tank == tid && p.v.dirt != null) p.v.dirt.ClearLayer(-1);
            }
            if (setup)
            {
                // the finished layout, by hand
                var left = new List<PropRt>();
                foreach (var p in w.props.Values) if ((p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant) && p.tank < 0) left.Add(p);
                Log(left.Count + " pieces in the boxes");
                foreach (var p in left)
                {
                    int k = sc.IndexOf(p.def.model);
                    if (k < 0) { Log("no place for " + p.def.name); k = 0; }
                    var at = Scapes.Spot(sc, k, v.v);
                    var ro = v.v.transform.rotation * sc.Rot(k);
                    yield return FaceTank(v, 0.8f, 0f);
                    int id = p.id;
                    yield return Take(p);
                    Cmd(x => x.B(TF.Cmd.Place).I(id).V(v.v.LocalToWorld(at)).Q(ro).I(vid));
                    yield return new WaitForSeconds(0.25f);
                    if (p.tank < 0) { Bk("placed " + p.def.name, false); yield return HandsFree(); }
                }
            }
            yield return Fill(v, sc.brack);
            Log("filled: " + Pool(v) + "; " + Prog());
            Bk("pool is " + v.Wet, v.Wet == (sc.brack ? Water.Brackish : Water.Fresh));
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
                if (p.def.id == ItemDB.CritterBox || p.def.id == ItemDB.FishBag)
                {
                    var t = v;
                    if (System.Array.IndexOf(sc.fish, FishDB.Get(p.content).name) < 0) foreach (var q in list)
                        if (q != v) t = q;
                    int tid = t.id, id = p.id;
                    yield return FaceTank(t, 0.8f, 0f);
                    yield return Take(p);
                    Cmd(x => x.B(TF.Cmd.BagRelease).I(id).I(tid));
                    yield return new WaitForSeconds(0.4f);
                }
            if (j.Has(Task.Return)) foreach (var c in new[] { car, buck })
            {
                int cid = c.id;
                yield return LookFrom(c.T.position + new Vector3(0, 0, 1.1f), c.T.position);
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot(c == car ? "vj04_carrier" : "vj04_bucket");
                foreach (var t in list)
                {
                    int tid = t.id;
                    if (w.CountFish(FC.Bucket, cid) == 0) break;
                    yield return FaceTank(t, 0.8f, 0f);
                    yield return Take(c);
                    Cmd(x => x.B(TF.Cmd.Bucket).B(1).I(cid).I(tid));
                    yield return new WaitForSeconds(0.5f);
                    yield return HandsFree();
                }
                Log((c == car ? "carrier" : "bucket") + " still holds " + w.CountFish(FC.Bucket, cid));
            }
            yield return WaitFor(() => w.JobCompletion() > 0.99f, 60f);
            yield return FaceTank(v, Mathf.Max(0.9f, sc.size.x * 0.65f), 0f);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("vj05_after");
            Log("end: " + Prog());
            int left2 = 0;
            w.Residents(v, vivFolk);
            foreach (var f in vivFolk) if (System.Array.IndexOf(sc.fish, f.name) < 0) left2++;
            Bk("completion " + Mathf.RoundToInt(w.JobCompletion() * 100) + "%, in the vivarium " + vivFolk.Count + " (" + left2
                + " strangers), out: '" + w.OutOfTankList() + "', harmony " + w.Harmony(v),
                w.JobCompletion() > 0.98f && w.OutOfTankList().Length == 0);
            int money = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot("vj06_paid");
            Bk("home (" + World.I.locId + "), earned $" + (Meta.I.money - money) + ", pool jobs " + Meta.I.Get(Stat.PoolJobs),
                World.I.locId == 0 && Meta.I.money > money && Meta.I.Get(Stat.PoolJobs) == 1);
        }
    }
}

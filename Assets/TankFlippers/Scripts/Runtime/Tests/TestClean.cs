using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Cleaning: ponds, how the sponge feels, dirt, the hands at work.</summary>
    public static partial class TestBot
    {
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
                // (as it is in the game: the mask it was built with; a chest with its lid ajar, wide open and shut in turn)
                if (pv.chest != null) pv.chest.Set(models % 3 == 0 ? -35f : models % 3 == 1 ? 0f : -108f);
                var mesh = pv.mf.sharedMesh;
                var vis = pv.mf.transform;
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
                            if (pv.Ray(vis.TransformPoint(o), dir, ext * 3f, out var at, out _)) ds.Stroke(ds.ToLocal(at), radius, 255, -1);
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
                                if (pv.Ray(vis.TransformPoint(o), dir, ext * 4f, out var at, out _)
                                    && (ds.ToLocal(at) - c).magnitude < radius * 0.9f)
                                {
                                    ds.Stroke(ds.ToLocal(at), radius, 255, -1);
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
                if (pv.chest != null)
                    Log("chest " + d.name + ": " + ds.Cells + " dirt cells, clean " + (ds.Clean01 * 100).ToString("0.0") + "%"
                        + (ds.Clean01 > 0.999f && ds.Cells > 60 ? "  CHEST OK" : "  CHEST FAIL"));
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

        /// <summary>Dirt visibility: prop masks, faint dirt film and the near-done outline (-tf_test dirt).</summary>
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
    }
}

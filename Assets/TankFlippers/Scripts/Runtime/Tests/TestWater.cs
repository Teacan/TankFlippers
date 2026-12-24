using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Water on the floor, and a customer who sees you pocket a fish.</summary>
    public static partial class TestBot
    {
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
    }
}

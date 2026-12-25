using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Night jobs from the crowbar to the getaway.</summary>
    public static partial class TestBot
    {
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
            yield return FaceTank(jt, 1.7f, 0.1f);
            yield return Boot.Shot("q10_villa_dark");
            // walking (not crouched) in the house makes a little noise
            float nz0 = n.noise;
            // (sideways, along the tank: the fountain stands behind)
            In.FakeMove = new Vector2(-0.8f, 0);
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
                    int ltid = jt.id, luid = lootUid, lbid = loot.id;
                    // (a lively fish may dodge the net a few times)
                    for (int k = 0; k < 14 && lf.c == FC.Tank; k++)
                    {
                        var lhp = lf.v.transform.position;
                        Cmd(x => x.B(TF.Cmd.NetCatch).I(luid).I(ltid).V(lhp));
                        yield return new WaitForSeconds(0.3f);
                    }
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

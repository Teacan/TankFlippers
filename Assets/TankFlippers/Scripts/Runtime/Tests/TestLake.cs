using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Night fishing on Moon Lake: rod, spots, loot rack, and two players in two boats.</summary>
    public static partial class TestBot
    {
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

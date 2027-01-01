using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The Reef Nursery at Coral Cove (-tf_test nursery; -tf_what pics,walk,rules picks): what it looks like, can you walk from
    /// the
    /// yard to the end of the pier and back, and everything about the pens: rent, breed, save, sell, fish in the van. NURSERY OK / FAIL,
    /// pictures nu01...</summary>
    public static partial class TestBot
    {
        static IEnumerator NurseryShot(string name, Vector3 from, Vector3 to, float wait = 1.2f)
        {
            var n = SeaPens.I.transform;
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = n.TransformPoint(from);
            PlayerController.ViewRot = Quaternion.LookRotation(n.TransformPoint(to) - n.TransformPoint(from));
            yield return new WaitForSeconds(wait);
            yield return Boot.Shot(name);
        }

        public static IEnumerator NurseryTest()
        {
            string what = "," + Boot.Arg("what", "pics,walk,rules") + ",";
            roadBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var m = Meta.I;
            m.tutorialDone = true;
            m.gifts = 3;
            m.closed = true;
            m.money = 100;
            m.xp = 0;
            World.I.S_Meta();
            SetSky(11.5f, Sky.Sunny);
            HUD.CloseAllPopups();
            if (SeaPens.I == null) { yield return Finish("NURSERY FAIL (it isn't there)"); yield break; }
            if (what.Contains(",pics,")) yield return NurseryPics();
            if (what.Contains(",light,")) yield return DayLooks();
            if (what.Contains(",walk,")) yield return NurseryWalk();
            if (what.Contains(",rules,")) yield return NurseryRules();
            yield return Finish(roadBad ? "NURSERY FAIL" : "NURSERY OK");
        }

        static IEnumerator NurseryPics()
        {
            HUD.I.canvas.enabled = false;
            int mask = Boot.Cam.cullingMask;
            Boot.Cam.cullingMask &= ~(1 << Layers.ViewModel); // (no arm in the pictures)
            yield return NurseryShot("nu01_air", new Vector3(22f, 15f, 6f), new Vector3(0, -1f, 28f), 6f);
            yield return NurseryShot("nu02_yard", new Vector3(-17f, 4.2f, -7f), new Vector3(8f, 1.8f, -11f), 3f);
            yield return NurseryShot("nu03_pier", new Vector3(0, 3.1f, -3f), new Vector3(0, 1.6f, 20f));
            yield return NurseryShot("nu04_stand", new Vector3(-0.9f, 3.05f, 14.6f), new Vector3(1.9f, 2.3f, 18f));
            yield return NurseryShot("nu05_tub", new Vector3(0.9f, 3.05f, 15.0f), new Vector3(-3f, 2.3f, 18f));
            yield return NurseryShot("nu06_stairs", new Vector3(0, 3.0f, 19.9f), new Vector3(0, -0.3f, 28f));
            yield return NurseryShot("nu07_walk", new Vector3(0, 0.45f, 25f), new Vector3(0.5f, 0f, 34f));
            yield return NurseryShot("nu08_pen", new Vector3(-0.9f, 0.45f, 31.2f), new Vector3(3.2f, -0.5f, 32.6f));
            yield return NurseryShot("nu09_board", new Vector3(-0.2f, 0.5f, 25.6f), new Vector3(1.6f, 0.1f, 24.9f));
            yield return NurseryShot("nu10_end", new Vector3(0, 0.45f, 39f), new Vector3(0.4f, 0f, 50f));
            yield return NurseryShot("nu11_back", new Vector3(0, 0.45f, 42.5f), new Vector3(0, 0.4f, 20f));
            yield return NurseryShot("nu12_sea", new Vector3(-19f, 2.5f, 42f), new Vector3(0, 0f, 30f));
            yield return NurseryShot("nu13_top", new Vector3(0, 30f, 31f), new Vector3(0, 0f, 32f));
            SetSky(22.5f, Sky.Sunny);
            yield return NurseryShot("nu14_night", new Vector3(7f, 5f, 8f), new Vector3(0, 0f, 30f), 3f);
            yield return NurseryShot("nu15_nightwalk", new Vector3(0, 0.45f, 25f), new Vector3(0.5f, 0f, 34f));
            SetSky(11.5f, Sky.Sunny);
            PlayerController.ViewOn = false;
            Boot.Cam.cullingMask = mask;
            HUD.I.canvas.enabled = true;
        }

        /// <summary>To choose how bright the day is: three places in town, each in a few kinds of light.</summary>
        static IEnumerator DayLooks()
        {
            HUD.I.canvas.enabled = false;
            Boot.Cam.cullingMask &= ~(1 << Layers.ViewModel);
            Boot.PostVolume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var ca);
            float gain = DayTime.Gain;
            var n = SeaPens.I.transform;
            var w = World.I.root;
            var at = new[] { (n.TransformPoint(new Vector3(-0.9f, 0.45f, 31.2f)), n.TransformPoint(new Vector3(3.2f, -0.5f, 32.6f))),
                (n.TransformPoint(new Vector3(22f, 15f, 6f)), n.TransformPoint(new Vector3(0, -1f, 28f))),
                (w.TransformPoint(new Vector3(-20f, 7f, 22f)), w.TransformPoint(new Vector3(30f, 2f, 0f))) };
            for (int i = 0; i < at.Length; i++)
            {
                PlayerController.ViewOn = true;
                PlayerController.ViewPos = at[i].Item1;
                PlayerController.ViewRot = Quaternion.LookRotation(at[i].Item2 - at[i].Item1);
                yield return new WaitForSeconds(3f);
                int k = 0;
                foreach (var (g, e, c, s) in new[] { (gain, 0.15f, 8f, 14f), (0.62f, 0.15f, 12f, 16f), (0.5f, 0.15f, 12f, 16f),
                    (0.62f, 0f, 18f, 20f) })
                {
                    DayTime.Gain = g;
                    ca.postExposure.Override(e);
                    ca.contrast.Override(c);
                    ca.saturation.Override(s);
                    yield return new WaitForSeconds(0.5f);
                    yield return Boot.Shot("dl" + i + (char)('a' + k++));
                }
            }
            DayTime.Gain = gain;
            PlayerController.ViewOn = false;
        }

        /// <summary>On foot from the yard down to the pens, round the look-out and back up; then against every side: nobody gets off the
        /// pier or into the water.</summary>
        static IEnumerator NurseryWalk()
        {
            var n = SeaPens.I.transform;
            var pc = PlayerController.I;
            var way = new[] { new Vector3(-20f, 2f, -14f), new Vector3(-6f, 2f, -5f), new Vector3(0, 2f, -4.6f), new Vector3(0, 2f, 12f),
                new Vector3(0, 2f, 19.5f), new Vector3(0, 0, 25.5f),
                new Vector3(0, 0, 39f), new Vector3(-0.8f, 0, 41.5f), new Vector3(0.8f, 0, 41.5f), new Vector3(0, 0, 38f),
                    new Vector3(0, 0, 25f), new Vector3(0, 2f, 19f), new Vector3(0, 2f, 2f) };
            pc.Teleport(n.TransformPoint(way[0]), 0, 0);
            yield return new WaitForSeconds(0.6f);
            int at = 1, stuck = 0;
            float low = 9f, still = 0, t0 = Time.time;
            Vector3 before = pc.transform.position;
            while (at < way.Length && Time.time - t0 < 60f)
            {
                var to = way[at] - n.InverseTransformPoint(pc.transform.position);
                to.y = 0;
                if (to.magnitude < 0.5f) { at++; continue; }
                var d = n.TransformDirection(to);
                pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 8f);
                In.FakeMove = Vector2.up;
                yield return null;
                var now = pc.transform.position;
                still = (now - before).magnitude < 0.3f * Time.deltaTime ? still + Time.deltaTime : 0;
                before = now;
                low = Mathf.Min(low, n.InverseTransformPoint(now).y);
                if (still < 1.2f) continue;
                Log("  stuck at " + n.InverseTransformPoint(now).ToString("F2") + " on the way to " + way[at]);
                stuck++;
                still = 0;
                pc.Teleport(n.TransformPoint(way[at] + Vector3.up * 0.3f), 0, 0);
                yield return new WaitForSeconds(0.3f);
            }
            In.FakeMove = Vector2.zero;
            RoadCheck("WALK", at == way.Length && stuck == 0 && low > -1.2f && low < -0.95f, "stuck " + stuck + ", lowest "
                + low.ToString("F2") + ", " + (Time.time - t0).ToString("F0") + " s");

            int off = 0, tries = 0;
            foreach (var p in new[] { new Vector3(0, 2f, 4f), new Vector3(0, 2f, 12.5f), new Vector3(0, 2f, 15f), new Vector3(0, 2f, 19.6f),
                new Vector3(0, 0.5f, 22.5f), new Vector3(0, 0, 27f), new Vector3(0, 0, 34.5f), new Vector3(0, 0, 41f) })
                for (int k = 0; k < 8; k++)
                {
                    tries++;
                    pc.Teleport(n.TransformPoint(p + Vector3.up * 0.1f), 0, 0);
                    yield return null;
                    pc.SetLook(k * 45f + 20f, 0);
                    In.FakeMove = Vector2.up;
                    In.FakeJump = true;
                    float t1 = Time.time;
                    while (Time.time - t1 < 0.9f) yield return null;
                    In.FakeMove = Vector2.zero;
                    In.FakeJump = false;
                    var q = n.InverseTransformPoint(pc.transform.position);
                    bool on = q.z < 14f ? Mathf.Abs(q.x) < 1.5f : q.z < 20.6f ? Mathf.Abs(q.x) < 3.8f : q.z < 39.5f ? Mathf.Abs(q.x) < 1.7f
                        : new Vector2(q.x, q.z - 41.2f).magnitude < 2.5f;
                    if (on && q.y > -1.3f) continue;
                    off++;
                    Log("  off the pier: from " + p + " to " + q.ToString("F2"));
                }
            RoadCheck("RAILS", off == 0, off + " of " + tries + " got off");
        }

        static IEnumerator NurseryRules()
        {
            var w = World.I;
            var m = Meta.I;
            var pc = PlayerController.I;
            var n = SeaPens.I.transform;
            HUD.CloseAllPopups();
            void Stand(int pen) => pc.Teleport(w.root.TransformPoint(w.info.pens[pen].hatch) + Vector3.up * 0.05f, w.root.eulerAngles.y
                + w.info.pens[pen].hatchYaw, 18f);
            IEnumerator Use(IK kind, int id)
            {
                Cmd(x => x.B(TF.Cmd.Interact).B((byte)kind).I(id));
                yield return new WaitForSeconds(0.35f);
            }
            // ---- rent: too green, too poor, then it's ours
            Stand(0);
            yield return new WaitForSeconds(0.4f);
            yield return Use(IK.Pen, 0);
            bool green = m.pens == 0;
            m.xp = Meta.LevelXp[5];
            m.money = 10;
            yield return Use(IK.Pen, 0);
            bool poor = m.pens == 0 && m.money == 10;
            m.money = 5000;
            int cost = SeaPen.Price(m);
            yield return Use(IK.Pen, 3); // (too far away)
            bool far = m.pens == 0;
            yield return Use(IK.Pen, 0);
            yield return Use(IK.Pen, 0);
            var t = SeaPens.Rented(0);
            RoadCheck("RENT", green && poor && far && t != null && m.pens == 1 && m.money == 5000 - cost && SeaPen.Owned(m) == 1, "$" + cost
                + ", next $" + SeaPen.Price(m) + " from level " + SeaPen.Level(m));
            if (t == null) yield break;
            yield return new WaitForSeconds(0.8f);
            RoadCheck("BASIN", !SeaPens.I.idle[0].activeSelf && SeaPens.I.idle[1].activeSelf
                && Vector3.Distance(t.v.transform.position, SeaPens.I.idle[0].transform.position) < 0.02f
                && Mathf.Abs(Mathf.DeltaAngle(t.v.transform.eulerAngles.y, SeaPens.I.idle[0].transform.eulerAngles.y)) < 1f,
                "off by " + (t.v.transform.position - SeaPens.I.idle[0].transform.position).ToString("F2") + ", turned "
                    + Mathf.DeltaAngle(t.v.transform.eulerAngles.y, SeaPens.I.idle[0].transform.eulerAngles.y).ToString("F0"));
            // ---- a family
            var clown = Sp("Clownfish");
            for (int i = 0; i < 2; i++) w.S_SpawnFish(clown.id, FC.Tank, t.id, new Vector3(-0.3f + 0.6f * i, t.v.baseY + 0.4f, 0.3f), 0,
                false, false);
            t.murk = 0.5f;
            t.level = 0.8f;
            yield return new WaitForSeconds(3f);
            pc.SetLook(n.eulerAngles.y + 90f, 18f);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("nu20_couple");
            RoadCheck("TIDE", t.level > 0.9f && t.murk < 0.46f && t.oxygen == 1f, "level " + t.level.ToString("F2") + ", murk "
                + t.murk.ToString("F2"));
            var couples = Breeding.Couples(w, t);
            RoadCheck("COUPLE", couples.Count > 0 && couples[0].need.Length == 0 && couples[0].chance > 0.3f, couples.Count == 0 ? "none"
                : "needs '" + couples[0].need + "', chance " + couples[0].chance.ToString("F2"));
            for (int i = 0; i < 20 && t.eggs == null; i++) { w.S_Fed(t, true); w.BreedNight(); }
            int eggs = t.eggs != null ? t.eggs.kids.Length : 0;
            // ---- a save in between
            Session.Save();
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Session.Host(4, false);
            yield return WaitGame();
            w = World.I;
            m = Meta.I;
            pc = PlayerController.I;
            n = SeaPens.I.transform;
            HUD.CloseAllPopups();
            SetSky(11.5f, Sky.Sunny);
            t = SeaPens.Rented(0);
            RoadCheck("SAVED", eggs > 0 && m.pens == 1 && t != null && t.eggs != null && t.eggs.kids.Length == eggs && FishIn(t).Count == 2
                && Vector3.Distance(t.v.transform.position, SeaPens.I.idle[0].transform.position) < 0.02f, eggs + " eggs, "
                    + (t == null ? "pen lost" : FishIn(t).Count + " fish"));
            if (t == null) yield break;
            w.BreedNight();
            yield return new WaitForSeconds(0.4f);
            var kids = FishIn(t).FindAll(f => f.young > 0);
            bool born = kids.Count == eggs && kids.TrueForAll(f => f.bred);
            Stand(0);
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("nu21_young");
            for (int i = 0; i < 3; i++) w.BreedNight();
            kids.RemoveAll(f => !w.fish.ContainsKey(f.a.uid));
            RoadCheck("HATCH", born && kids.Count > 0 && kids[0].young == 0, kids.Count + " young ones, grown up");
            if (kids.Count < 1) yield break;
            // ---- what they are worth
            m.day = 40;
            int plain = SeaPen.Worth(clown, false, false, m.day), bred = SeaPen.Worth(clown, true, false, m.day);
            bool dear = bred > clown.price || SeaPen.Wanted(m.day) == clown;
            var wishes = new HashSet<string>();
            for (int d = 1; d <= 30; d++) wishes.Add(SeaPen.Wanted(d).name);
            RoadCheck("WISHES", dear && plain * 2 <= clown.price + 2 && wishes.Count > 8, "$" + clown.price + " in a shop, $" + plain
                + " at the bin, $" + bred + " born here; " + wishes.Count + " favourites in 30 days");
            // ---- two of them in a bucket to the tub on the pier
            var bucket = w.S_SpawnProp(ItemDB.Bucket, pc.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, 0, 0,
                NetBoot.LocalId);
            var two = kids.GetRange(0, Mathf.Min(2, kids.Count));
            foreach (var f in two) w.S_MoveFish(f, FC.Bucket, bucket.id, Vector3.zero);
            pc.Teleport(n.TransformPoint(new Vector3(-1.2f, 1.5f, 17.4f)), n.eulerAngles.y - 90f, 22f);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("nu22_tub");
            int had = m.money, want = World.FishWorth(two, true);
            yield return Use(IK.SellBin, 1);
            RoadCheck("TUB", m.money == had + want && want >= bred * two.Count && w.CountFish(FC.Bucket, bucket.id) == 0, "+$"
                + (m.money - had) + " for " + two.Count);
            // ---- and two strangers on the road: bucket, bags in the van, out again at the nursery
            for (int i = 0; i < 3; i++) w.S_SpawnFish(i < 2 ? clown.id : Sp("Blue Tang").id, FC.Bucket, bucket.id, Vector3.zero, 0, false,
                false);
            pc.Teleport(w.vanPos + w.root.forward * 3.4f + Vector3.up * 0.3f, 0, 0);
            yield return new WaitForSeconds(0.5f);
            yield return Use(IK.Van, 0);
            bool bagged = w.vanCargoCount == 2 && w.CountFish(FC.Bucket, bucket.id) == 0;
            w.S_RemoveProp(bucket);
            var yard = w.root.TransformPoint(new Vector3(Locations.NurseryVan.x, 0, Locations.NurseryVan.z));
            yard.y = w.root.TransformPoint(Locations.NurseryVan).y;
            w.TestVan(yard, w.root.eulerAngles.y + 180f);
            pc.Teleport(yard + w.root.right * 2.6f + Vector3.up * 0.2f, w.root.eulerAngles.y - 90f, 5f);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("nu23_van");
            bool there = w.VanAtNursery;
            yield return Use(IK.Van, 0);
            var bag = w.HeldBy(NetBoot.LocalId);
            RoadCheck("VAN", bagged && there && bag != null && bag.def.model == PM.FishBag && w.vanCargoCount == 1, "bags " + bagged
                + ", yard " + there + ", in hand " + (bag == null ? "nothing" : bag.def.name + " x" + bag.count));
            // ---- the pen is no display tank
            string stay = w.TankMoveBlock(t, w.root.position, 0);
            RoadCheck("FIXED", !t.Display && stay != null, "moving it: " + stay);
            Phone.Open();
            yield return new WaitForSeconds(0.5f);
            Phone.I.GoPublic(7);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("nu24_phone");
        }

        // ------------------------------------------------------------------ two players (TF_MODE=pen Tools/lan.sh)
        /// <summary>Everything about the pens in one line: both players have to print the same.</summary>
        static string PenState()
        {
            var s = new System.Text.StringBuilder("rented " + Meta.I.pens + " money " + Meta.I.money);
            for (int i = 0; i < SeaPen.Count; i++)
            {
                var t = SeaPens.Rented(i);
                if (t == null) continue;
                s.Append(" | pen ").Append(i).Append(" eggs ").Append(t.eggs != null ? string.Join(",", t.eggs.kids) : "-").Append(" fish");
                foreach (var f in FishIn(t)) s.Append(' ').Append(f.a.sp.id).Append(':').Append(f.young).Append(f.bred ? "b" : "");
            }
            return s.ToString();
        }

        static IEnumerator StandAtPen(int pen)
        {
            var w = World.I;
            PlayerController.I.Teleport(w.root.TransformPoint(w.info.pens[pen].hatch) + Vector3.up * 0.05f, w.root.eulerAngles.y
                + w.info.pens[pen].hatchYaw, 18f);
            yield return new WaitForSeconds(0.8f);
        }

        public static IEnumerator PenHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            Meta.I.closed = true;
            Meta.I.xp = Meta.LevelXp[7];
            Meta.I.money = 5000;
            w.S_Meta();
            yield return StandAtPen(0);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Pen).I(0));
            yield return new WaitForSeconds(0.6f);
            var t = SeaPens.Rented(0);
            if (t == null) { yield return Finish("PENHOST FAIL no pen"); yield break; }
            for (int i = 0; i < 2; i++) w.S_SpawnFish(Sp("Clownfish").id, FC.Tank, t.id,
                new Vector3(-0.3f + 0.6f * i, t.v.baseY + 0.4f, 0.3f), 0,
                false, false);
            for (int i = 0; i < 30 && t.eggs == null; i++) { w.S_Fed(t, true); w.BreedNight(); }
            yield return null;
            Log("state 1 " + PenState());
            // (the guest comes late, sees all that, and rents the next one)
            for (float q = 0; q < 60f && Meta.I.pens == 1; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.5f);
            Log("state 2 " + PenState());
            w.BreedNight();
            yield return new WaitForSeconds(3f);
            Log("state 3 " + PenState());
            bool ok = SeaPen.Owned(Meta.I) == 2 && FishIn(t).Count > 2;
            yield return new WaitForSeconds(5f);
            yield return Finish(ok ? "PENHOST OK" : "PENHOST FAIL");
        }

        public static IEnumerator PenJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(16f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(1.5f);
            Log("state 1 " + PenState());
            var t = SeaPens.Rented(0);
            bool there = t != null && t.eggs != null && FishIn(t).Count == 2;
            yield return StandAtPen(0);
            yield return Boot.Shot("pen_client");
            yield return StandAtPen(3);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Pen).I(3));
            for (float q = 0; q < 8f && SeaPens.Rented(3) == null; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.5f);
            bool mine = SeaPens.Rented(3) != null && !SeaPens.I.idle[3].activeSelf;
            Log("state 2 " + PenState());
            for (float q = 0; q < 12f && t != null && t.eggs != null; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            Log("state 3 " + PenState());
            bool born = t != null && FishIn(t).Exists(f => f.young > 0 && f.bred);
            yield return Finish(there && mine && born ? "PENJOIN OK" : "PENJOIN FAIL");
        }
    }
}

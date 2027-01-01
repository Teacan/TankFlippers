using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Zebra crossings, the van among the traffic, and the car wash (-tf_test traffic; -tf_what walk | lights | wash | quarters
    /// picks one).</summary>
    public static partial class TestBot
    {
        static bool roadBad;

        static void RoadCheck(string name, bool ok, string more = "")
        {
            if (!ok) roadBad = true;
            Log(name + (ok ? " OK " : " FAIL ") + more);
        }

        public static IEnumerator TrafficTest()
        {
            roadBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.money = 500;
            Meta.I.closed = true; // (no shoppers: the test counts the money)
            World.I.S_Meta();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            string what = Boot.Arg("what", "all");
            if (what == "all" || what == "walk") yield return RoadWalk();
            if (what == "all" || what == "lights") yield return RoadLights();
            if (what == "all" || what == "wash") yield return RoadWash();
            if (what == "all" || what == "quarters") yield return RoadQuarters();
            yield return Finish(roadBad ? "TRAFFIC FAIL" : "TRAFFIC OK");
        }

        // ------------------------------------------------------------------ people cross on the stripes, cars let them
        static IEnumerator RoadWalk()
        {
            var tv = TownView.I;
            TownView.MaxOverlaps = 0;
            int turns = TownView.TurnsDone, shots = 0;
            float busiest = 0;
            Time.timeScale = 3f;
            for (float t = 0; t < 80f; t += Time.deltaTime)
            {
                busiest = Mathf.Max(busiest, tv.Crossing);
                if (shots < 3 && t > 6f + shots * 12f && tv.SomebodyCrossing(out var at, out var way))
                {
                    Time.timeScale = 1f;
                    var side = new Vector3(way.z, 0, -way.x);
                    PlayerController.ViewPos = at + way * 9f + side * 5f + Vector3.up * 3.2f;
                    PlayerController.ViewRot = Quaternion.LookRotation(at + Vector3.up * 0.6f - PlayerController.ViewPos);
                    PlayerController.ViewOn = true;
                    yield return new WaitForSeconds(0.9f);
                    yield return Boot.Shot("tr1_crossing" + shots++);
                    PlayerController.ViewOn = false;
                    Time.timeScale = 3f;
                }
                yield return null;
            }
            Time.timeScale = 1f;
            RoadCheck("CROSSINGS", tv.Crossed >= 10 && shots > 0, tv.Crossed + " people crossed, up to " + busiest + " at once");
            RoadCheck("CARS WAIT", tv.Grazed == 0, tv.Grazed + " frames with somebody touched");
            RoadCheck("CARS MOVE", TownView.TurnsDone - turns > 20 && TownView.MaxOverlaps == 0,
                (TownView.TurnsDone - turns) + " turns, overlaps " + TownView.MaxOverlaps + ", respawns " + TownView.Respawns);
        }

        // ------------------------------------------------------------------ somebody lives in the suburbs, too
        static IEnumerator RoadQuarters()
        {
            var root = World.I.root;
            TownView.MaxOverlaps = 0;
            PlayerController.ViewOn = true;
            var places = new (string name, float x, float z, float yaw)[]
            {
                ("Hillcrest", 20f, 204f, 60f), ("Willowbrook", -330f, 40f, 90f), ("Coral Cove", -292f, -262f, 200f),
                    ("Main Street", 2f, 12f, 90f),
            };
            Time.timeScale = 2f;
            foreach (var q in places)
            {
                var at = new Vector3(q.x, Locations.LandY(q.x, q.z) + 2.2f, q.z);
                PlayerController.ViewPos = root.TransformPoint(at);
                PlayerController.ViewRot = root.rotation * Quaternion.Euler(4f, q.yaw, 0);
                yield return new WaitForSeconds(1f);
                TownView.I.Around(PlayerController.ViewPos, 230f, out int c0, out int p0);
                yield return new WaitForSeconds(20f);
                TownView.I.Around(PlayerController.ViewPos, 230f, out int c1, out int p1);
                RoadCheck("LIFE IN " + q.name.ToUpperInvariant(), c1 >= 5 && p1 >= 8, "cars " + c0 + " -> " + c1 + ", walkers " + p0
                    + " -> " + p1);
                yield return Boot.Shot("tr6_" + q.name.Replace(" ", ""));
            }
            Time.timeScale = 1f;
            PlayerController.ViewOn = false;
            RoadCheck("NO PILE-UPS", TownView.MaxOverlaps == 0, TownView.MaxOverlaps + " overlaps");
        }

        // ------------------------------------------------------------------ asleep at green, wide awake at red
        static IEnumerator RoadLights()
        {
            var tv = TownView.I;
            var root = World.I.root;
            yield return BoardVan();
            if (!tv.AnyLights(out var mid, out var along, out int node, out bool ns)) { RoadCheck("LIGHTS", false); yield break; }
            Vector3 way = -along, right = new Vector3(way.z, 0, -way.x);
            float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + root.eulerAngles.y;
            float Red() => RoadNet.RedLeft(node, ns, TownView.LightClock);
            for (float t = 0; t < 25f && !(Red() > 3.5f && Red() < 6f); t += Time.deltaTime) yield return null;
            VanDrive.I.TestPlace(root.TransformPoint(mid + along * 5.8f + right * RoadNet.LaneOff), yaw);
            tv.TestCar(0, node, along, 17.5f);
            tv.TestCar(1, node, along, 24.5f);
            yield return new WaitForSeconds(1.2f);
            int before = tv.GreenHonks;
            RoadCheck("PATIENT AT RED", tv.VanWaits && before == 0, "red for " + Red().ToString("F1") + " s more");
            for (float t = 0; t < 7f && Red() > 0; t += Time.deltaTime) yield return null;
            for (float t = 0; t < 7f && tv.GreenHonks == before; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.25f);
            var vp = VanDrive.I.Pos;
            yield return Aerial(vp + root.TransformDirection(along * 2f + right * 7f) + Vector3.up * 4.5f, vp
                + root.TransformDirection(along * 7f)
                + Vector3.up, "tr2_honk_at_green");
            RoadCheck("HONK AT GREEN", tv.GreenHonks > before, tv.GreenHonks + " honks");
            // and now through the red light
            for (float t = 0; t < 25f && !(Red() > 6f); t += Time.deltaTime) yield return null;
            tv.TestClear(node, along);
            VanDrive.I.TestPlace(root.TransformPoint(mid + along * 13f + right * RoadNet.LaneOff), yaw);
            yield return new WaitForSeconds(0.2f);
            In.FakeMove = new Vector2(0, 1f);
            for (float t = 0; t < 6f && tv.RedRuns == 0; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("tr3_ran_a_red");
            In.FakeMove = new Vector2(0, -1f);
            yield return new WaitForSeconds(0.8f);
            In.FakeMove = Vector2.zero;
            RoadCheck("RAN A RED", tv.RedRuns == 1, tv.RedRuns + " times, " + tv.Scares + " cars braked, last hit " + VanDrive.LastHit);
        }

        // ------------------------------------------------------------------ the Soapy Whale
        static IEnumerator RoadWash()
        {
            var w = World.I;
            var root = w.root;
            RoadCheck("BAY", w.info.hasWash, "at " + w.info.wash);
            Vector3 P(float x, float y, float z) => root.TransformPoint(w.info.wash + new Vector3(x, y, z));
            yield return Aerial(P(9f, 5f, -17f), P(3f, 1.8f, 0), "tr4_soapy_whale");
            yield return Aerial(P(-1f, 24f, -16f), P(6f, 0, 4f), "tr4_lot_from_above");
            yield return BoardVan();
            // driving makes it dirty, a wet road more so
            var street = P(-2f, 0, -13.5f);
            Meta.I.vanDirt = 0;
            VanDrive.I.TestPlace(street, 90f + root.eulerAngles.y);
            yield return new WaitForSeconds(0.6f);
            Vector3 p0 = w.vanPos;
            In.FakeMove = new Vector2(0, 1f);
            yield return new WaitForSeconds(3f);
            In.FakeMove = new Vector2(0, 0);
            yield return new WaitForSeconds(1.5f);
            float far = Vector3.Distance(p0, w.vanPos);
            RoadCheck("GETS DIRTY", Meta.I.vanDirt > 0.7f * far / 2400f && Meta.I.vanDirt < 1.5f * far / 2400f + 0.001f,
                Meta.I.vanDirt.ToString("F4") + " after " + far.ToString("F0") + " m");
            foreach (float mud in new[] { 0.4f, 0.95f })
            {
                Meta.I.vanDirt = mud;
                w.S_Meta();
                yield return DriveTo(P(9f, 0, -5.6f), 90f + root.eulerAngles.y);
                Meta.I.vanDirt = mud;
                yield return new WaitForSeconds(2.2f);
                Vector3 V(float x, float y, float z) => VanDrive.I.Pos + root.TransformDirection(new Vector3(x, y, z));
                string n = Mathf.RoundToInt(mud * 100).ToString();
                yield return Aerial(V(2.6f, 2.4f, -5.6f), V(-0.6f, 1.1f, 0), "tr5_mud_" + n);
                yield return Aerial(V(-5.4f, 2.7f, -2.4f), V(-2.2f, 1.3f, 0), "tr5_mud_" + n + "_rear");
                yield return BoardVan();
            }
            // no money, no bubbles
            Meta.I.money = 3;
            w.S_Meta();
            VanDrive.I.TestPlace(P(0, 0, 1.6f), root.eulerAngles.y);
            yield return new WaitForSeconds(1.6f);
            RoadCheck("NO MONEY", !w.Washing && Meta.I.money == 3);
            VanDrive.I.TestPlace(P(0, 0, -20f), root.eulerAngles.y);
            Meta.I.money = 100;
            w.S_Meta();
            yield return new WaitForSeconds(0.7f);
            // the wash
            VanDrive.I.TestPlace(P(0, 0, 1.6f), root.eulerAngles.y);
            for (float t = 0; t < 4f && !w.Washing; t += Time.deltaTime) yield return null;
            RoadCheck("STARTS", w.Washing && Meta.I.money == 100 - World.WashPrice, "$" + Meta.I.money);
            In.FakeMove = new Vector2(0, 1f); // (the driver can't wait: the brushes hold her)
            Vector3 held = VanDrive.I.Pos;
            while (w.Washing && w.washClock < 2.7f) yield return null;
            yield return Boot.Shot("tr6_foam");
            while (w.Washing && w.washClock < 5.7f) yield return null;
            yield return Boot.Shot("tr7_rinse");
            RoadCheck("HELD", Vector3.Distance(held, VanDrive.I.Pos) < 0.1f);
            In.FakeMove = Vector2.zero;
            while (w.Washing) yield return null;
            yield return new WaitForSeconds(0.3f);
            RoadCheck("CLEAN", Meta.I.vanDirt < 0.01f && Meta.I.Get(Stat.Washes) == 1, "dirt " + Meta.I.vanDirt.ToString("F3"));
            yield return Boot.Shot("tr8_clean");
            yield return new WaitForSeconds(2f);
            RoadCheck("ONCE", !w.Washing && Meta.I.money == 100 - World.WashPrice, "a van that stays isn't washed again");
            // out at the back and round to the road
            foreach (var to in new[] { P(0, 0, 9.5f), P(1.6f, 0, 13.4f), P(5.4f, 0, 14.6f), P(8.6f, 0, 11f), P(8.3f, 0, 4f),
                P(7f, 0, -4f) })
                for (float t = 0; t < 6f; t += Time.deltaTime)
                {
                    var d = to - VanDrive.I.Pos;
                    d.y = 0;
                    if (d.magnitude < 2.2f) break;
                    float off = Mathf.DeltaAngle(VanDrive.I.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                    In.FakeMove = new Vector2(Mathf.Clamp(off / 18f, -1f, 1f), VanDrive.I.TestSpeed < 4f ? 0.6f : 0f);
                    yield return null;
                }
            In.FakeMove = Vector2.zero;
            var end = root.InverseTransformPoint(VanDrive.I.Pos) - w.info.wash;
            RoadCheck("ROUND THE BACK", end.x > 4f && end.z < 1f, "now at " + end + " " + VanDrive.LastHit);
            yield return Boot.Shot("tr9_round_the_back");
            // the tip
            var sb = new System.Text.StringBuilder();
            Meta.I.vanDirt = 0.1f;
            int tip = w.CleanTip(new JobOffer { pay = 300 }, sb);
            Meta.I.vanDirt = 0.9f;
            int none = w.CleanTip(new JobOffer { pay = 300 }, sb);
            RoadCheck("TIP", tip == 18 && none == 0, sb.ToString().Replace("\n", " | "));
            // on foot in the bay: scrubbed as well
            VanDrive.I.TestPlace(P(0, 0, -30f), root.eulerAngles.y);
            yield return new WaitForSeconds(0.7f);
            VanDrive.I.TestPlace(P(0, 0, 1.6f), root.eulerAngles.y);
            for (float t = 0; t < 4f && !w.Washing; t += Time.deltaTime) yield return null;
            VanDrive.I.TestHopOut();
            yield return new WaitForSeconds(0.2f);
            PlayerController.I.Teleport(P(1.8f, 0.2f, 1.5f), 0, 0);
            var me = PlayerController.I.transform.position;
            float moved = 0;
            while (w.Washing)
            {
                moved = Mathf.Max(moved, Vector3.Distance(me, PlayerController.I.transform.position));
                yield return null;
            }
            RoadCheck("SCRUBBED TOO", moved > 0.3f, moved.ToString("F1") + " m");
        }

        // ------------------------------------------------------------------ two players: the same wash (TF_MODE=traffic Tools/lan.sh)
        static string RoadState() => "dirt " + Meta.I.vanDirt.ToString("F2") + " money " + Meta.I.money + " washes "
            + Meta.I.Get(Stat.Washes);

        static string LightState() => "light clock " + Mathf.Repeat(TownView.LightClock
            - (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 2200.0),
            2200f).ToString("F2");

        public static IEnumerator TrafficHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.vanDirt = 0.9f;
            Meta.I.money = 200;
            Meta.I.closed = true; // (no shopper may change the money)
            World.I.S_Meta();
            for (float t = 0; t < 50f && NetPlayer.All.Count < 2; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(12f);
            var w = World.I;
            yield return BoardVan();
            VanDrive.I.TestPlace(w.root.TransformPoint(w.info.wash + new Vector3(0, 0, 1.6f)), w.root.eulerAngles.y);
            for (float t = 0; t < 5f && !w.Washing; t += Time.deltaTime) yield return null;
            Log("host washing " + w.Washing + " " + RoadState() + " " + LightState());
            while (w.Washing) yield return null;
            yield return new WaitForSeconds(1f);
            Log("host after " + RoadState());
            yield return new WaitForSeconds(5f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator TrafficJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(14f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            var w = World.I;
            yield return new WaitForSeconds(2f);
            float before = Meta.I.vanDirt;
            Log("client before " + RoadState());
            for (float t = 0; t < 40f && !w.Washing; t += Time.deltaTime) yield return null;
            bool saw = w.Washing;
            Log("client washing " + saw + " " + RoadState() + " " + LightState());
            PlayerController.ViewPos = w.root.TransformPoint(w.info.wash + new Vector3(4.4f, 4.6f, -9.5f));
            PlayerController.ViewRot = Quaternion.LookRotation(w.root.TransformPoint(w.info.wash + new Vector3(0, 1.3f, 0.6f))
                - PlayerController.ViewPos);
            PlayerController.ViewOn = true;
            while (w.Washing && w.washClock < 3f) yield return null;
            yield return Boot.Shot("tr_client_sees_wash");
            PlayerController.ViewOn = false;
            while (w.Washing) yield return null;
            yield return new WaitForSeconds(1f);
            Log("client after " + RoadState());
            Log(before > 0.8f && saw && Meta.I.vanDirt < 0.02f && Meta.I.money == 188 && Meta.I.Get(Stat.Washes) == 1 ? "TRAFFICJOIN OK"
                : "TRAFFICJOIN FAIL");
            Application.Quit();
        }
    }
}

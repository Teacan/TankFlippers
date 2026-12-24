using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Sea Life Bay, alone and with two players.</summary>
    public static partial class TestBot
    {
        /// <summary>Sea Life Bay Ocean Park (18): nine tanks, five of them giants, only today's dirty; every gallery holds a player
        /// and is walkable up its stairs / spiral ramp; the lift carries you; diving in from a gallery at full size, scrubbing
        /// inside, climbing out onto the gallery again; the Magnet Sponge on its pole on a pane from the floor; visitors wander. Shots
        /// pk01... -tf_shots 1 = pictures only. Prints PARK OK / FAIL.</summary>
        public static IEnumerator Park()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            bool ok = true, picsOnly = Boot.Arg("shots") == "1";
            int shot = 1;
            void Check(string what, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + what);
                if (!good) ok = false;
            }
            JobOffer j = null;
            int today = -1, small = -1;
            // (pictures: the Big Blue is a clean show tank)
            for (int s = 1; s < 60; s++)
            {
                j = Jobs.Make(18, new System.Random(s), Meta.I.Level);
                Jobs.ParkToday(j.seed, out today, out small);
                if (today == (picsOnly ? 3 : 0) && small > 0) break;
            }
            Log("job: " + j.title + " | " + j.blurb);
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4.0f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var info = World.I.info;
            var pc = PlayerController.I;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Vector3 L() => rt.InverseTransformPoint(pc.transform.position);
            string S(string n) => "pk" + (shot++).ToString("00") + "_" + n;
            // ---- the tanks
            int giants = 0;
            float litres = 0;
            TankRt blue = null;
            foreach (var t in World.I.tanks.Values)
            {
                var ws = t.v.spec.WorldSize;
                if (t.v.Giant) giants++;
                if (t.v.title == "The Big Blue") blue = t;
                int n = World.I.CountFish(FC.Tank, t.id);
                litres += World.TankLitres(t);
                Log("  " + t.v.title + ": " + ws.x.ToString("0.0") + " x " + ws.y.ToString("0.0") + " x " + ws.z.ToString("0.0") + " m, "
                    + (World.TankLitres(t) / 1000f).ToString("N0") + " m3, fish " + n + (t.show ? ", show" : ", TODAY") + ", glass "
                    + t.v.AvgGlassAbsClean(0).ToString("0.00"));
            }
            int dirty = 0;
            foreach (var t in World.I.tanks.Values) if (!t.show) dirty++;
            Check("9 tanks, 5 giants (" + World.I.tanks.Count + ", " + giants + "), " + dirty + " dirty today, "
                + (litres / 1000f).ToString("N0") + " m3 in all", World.I.tanks.Count == 9 && giants == 5 && dirty == 2 && blue != null
                    && blue.show == picsOnly);
            Check("fps after loading: " + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("0"), true);
            // ---- pictures
            var views = new List<(string n, Vector3 from, Vector3 to)>
            {
                ("air_front", W(26f, 40f, 84f), W(0, 2f, -4f)), ("air_side", W(-88f, 34f, 34f), W(-8f, 4f, -10f)),
                ("air_arena", W(88f, 30f, 2f), W(40f, 3f, -20f)),
                ("arrive", W(0, 1.8f, 36f), W(0, 5f, 0)), ("plaza", W(-2f, 1.8f, 24f), W(6f, 6f, -4f)),
                ("rides", W(-30f, 2.0f, 21.5f), W(-44f, 3.4f, 17f)), ("wheel", W(22f, 2f, 24f), W(42f, 9f, 16f)),
                ("hall_front", W(-7f, 1.7f, 10f), W(2f, 6.5f, -20f)), ("lobby", W(9f, 1.7f, 0f), W(-14f, 4.5f, -16f)),
                ("bigblue", W(0, 1.7f, -9f), W(0, 5f, -24f)), ("bigblue_near", W(-9f, 1.7f, -17f), W(2f, 4.5f, -27f)),
                ("bigblue_top", W(-17.5f, 13.4f, -16.9f), W(6f, 9f, -30f)), ("gallery", W(19.8f, 12.8f, -18f), W(-20f, 10f, -19f)),
                ("stairs", W(13f, 1.7f, -13f), W(24f, 5f, -15f)), ("lift", W(-16f, 1.7f, -10f), W(-23.5f, 4f, -18f)),
                ("tunnel_mouth", W(-42f, 1.7f, 12f), W(-42f, 4f, -10f)), ("tunnel_lobby", W(-44f, 1.7f, -1f), W(-40f, 3.4f, -20f)),
                ("tunnel_in", W(-42f, 1.65f, -12f), W(-42.4f, 3f, -30f)), ("tunnel_side", W(-42.8f, 1.65f, -20f), W(-49f, 3f, -24f)),
                ("tunnel_top", W(-42f, 8.6f, -7f), W(-44f, 5f, -26f)),
                ("kelp_out", W(27f, 1.8f, 15f), W(43f, 7f, -2f)), ("kelp_near", W(43f, 1.7f, 9.5f), W(43f, 6f, -2f)),
                ("kelp_top", W(37.6f, 13.6f, 2.6f), W(45f, 9f, -5f)),
                ("arena_seats", W(38f, 6.2f, -14.5f), W(45f, 5f, -34f)), ("arena_low", W(43f, 1.7f, -21.8f), W(41f, 4f, -34f)),
                ("arena_back", W(30.5f, 7.5f, -38.5f), W(46f, 5f, -20f)),
                ("bigblue_wide", W(0, 1.7f, -5f), W(0, 5.6f, -27f)), ("bigblue_corner", W(-15f, 1.7f, -12f), W(0f, 5f, -26f)),
                ("bigblue_in", W(-13f, 5.5f, -24f), W(4f, 4f, -28f)), ("bigblue_in2", W(12f, 3f, -31f), W(-6f, 5f, -24f)),
            };
            if (!picsOnly) views.RemoveRange(1, views.Count - 1);
            foreach (var v in views)
            {
                // (so the mood lighting, which follows the camera, and sounds fit)
                pc.Teleport(v.from + Vector3.down * NetPlayer.EyeH, 0, 0);
                PlayerController.ViewPos = v.from;
                PlayerController.ViewRot = Quaternion.LookRotation(v.to - v.from);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot(S(v.n));
            }
            PlayerController.ViewOn = false;
            if (picsOnly) { yield return Finish("PARK PICTURES DONE"); yield break; }
            // ---- decks and ways up
            int mask = Layers.Solid | (1 << Layers.PlayerBlock);
            float Top(float x, float y, float z) =>
                Physics.Raycast(W(x, y, z), Vector3.down, out var h, 30f, mask, QueryTriggerInteraction.Ignore) ? h.point.y - rt.position.y
                    : -99f;
            foreach (var (n, x, z, y) in new[] { ("gallery front", 0f, -18f, 10.94f), ("gallery left", -20f, -30f, 10.94f),
                ("gallery back", 3f, -36.8f, 10.94f), ("lift bridge", -21.9f, -18.2f, 10.94f), ("tunnel deck", -42f, -20f, 6.85f),
                ("tunnel front", -40f, -7f, 6.85f), ("kelp ring", 43f, 5.4f, 11.88f), ("arena stage", 43f, -38.5f, 5.88f),
                ("arena bridge", 30f, -25f, 5.88f), ("top row", 43f, -13f, 5.88f) })
            {
                float g = Top(x, y + 2.2f, z);
                Check(n + " at " + g.ToString("0.00") + " m (want " + y.ToString("0.00") + ")", Mathf.Abs(g - y) < 0.12f);
            }
            // walk up: the stair tower's first flight, the kelp ramp, an arena aisle (the player's own legs)
            IEnumerator Climb(string what, List<Vector3> way, float wantY, float limit)
            {
                pc.Teleport(way[0] + Vector3.up * 0.05f, 0, 0);
                yield return new WaitForSeconds(0.3f);
                float t0 = 0;
                int i = 1;
                while (i < way.Count && t0 < limit)
                {
                    var d = way[i] - pc.transform.position;
                    d.y = 0;
                    if (d.magnitude < 0.45f) { i++; continue; }
                    pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 5f);
                    In.FakeMove = new Vector2(0, 1);
                    t0 += Time.deltaTime;
                    yield return null;
                }
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(0.2f);
                float y = L().y;
                Check(what + ": climbed to " + y.ToString("0.00") + " m in " + t0.ToString("0.0") + " s (want " + wantY.ToString("0.00")
                    + "), waypoints " + i + "/" + way.Count, i >= way.Count && Mathf.Abs(y - wantY) < 0.25f);
            }
            {
                var way = new List<Vector3> { W(22.7f, 0, -18.4f), W(22.7f, 2.7f, -11.5f), W(24.7f, 2.7f, -11.5f), W(24.7f, 5.4f, -18.3f),
                    W(22.7f, 5.4f, -18.3f), W(22.7f, 8.2f, -11.5f), W(24.7f, 8.2f, -11.5f), W(24.7f, 10.9f, -18.3f),
                    W(20f, 10.9f, -18.3f) };
                yield return Climb("stair tower", way, 10.94f, 30f);
                way = new List<Vector3>();
                for (int a = 101; a <= 442; a += 8)
                {
                    float r = a * Mathf.Deg2Rad;
                    way.Add(W(43f + Mathf.Cos(r) * 6.9f, 0, -1.6f + Mathf.Sin(r) * 6.9f));
                }
                way.Insert(0, W(43f + Mathf.Cos(92f * Mathf.Deg2Rad) * 7f, 0, -1.6f + Mathf.Sin(92f * Mathf.Deg2Rad) * 7f));
                yield return Climb("kelp spiral ramp", way, 11.88f, 40f);
                yield return Climb("arena aisle", new List<Vector3> { W(35.2f, 0, -23.4f), W(35.2f, 5.9f, -13.2f) }, 5.88f, 14f);
                yield return Climb("tunnel stairs", new List<Vector3> { W(-29f, 0, -5.4f), W(-29f, 0, -13.4f), W(-30.9f, 0, -13.4f),
                    W(-30.9f, 0, -5.6f), W(-36f, 0, -5.6f) }, 6.85f, 20f);
            }
            // ---- the lift
            {
                var lf = info.lifts[0];
                pc.Teleport(rt.TransformPoint(lf.pos) + Vector3.up * 0.1f, 0, 0);
                yield return new WaitForSeconds(0.4f);
                float y0 = L().y;
                Cmd(w => w.B(TF.Cmd.Lift).B(0).B(1));
                yield return new WaitForSeconds(2.5f);
                float ym = L().y;
                yield return Boot.Shot(S("lift_ride"));
                yield return new WaitForSeconds(4.5f);
                float y1 = L().y;
                Check("lift: " + y0.ToString("0.00") + " m -> " + ym.ToString("0.00") + " -> " + y1.ToString("0.00") + " m, gate up open "
                    + !lf.gateUp.enabled + ", down shut " + lf.gateDown.enabled,
                    y1 > lf.rise - 0.15f && ym > 2f && ym < lf.rise && !lf.gateUp.enabled && lf.gateDown.enabled);
                yield return Climb("out of the lift onto the gallery",
                    new List<Vector3> { W(-23.5f, lf.rise + 0.06f, -18.2f), W(-20f, 0, -18.2f) }, 10.94f, 6f);
            }
            // ---- dive into the Big Blue from the gallery, scrub inside, climb out
            {
                yield return LookFrom(W(4f, 10.95f, -19.6f), W(4f, 9f, -26f));
                ulong me = NetBoot.LocalId;
                Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(blue.id).F(0));
                yield return new WaitForSeconds(1.2f);
                var lp = L();
                Check("dived in at full size: state " + World.I.BigDiver(me) + ", scale " + World.I.ScaleOf(me).ToString("0.00") + ", at "
                    + lp.ToString("0.0"), World.I.BigDiver(me) && World.I.ScaleOf(me) > 0.99f && lp.z < -20.7f && lp.y < 11f);
                yield return Boot.Shot(S("dive_look"));
                pc.SetLook(rt.eulerAngles.y + 180f, 28f);
                In.FakeMove = new Vector2(0, 1);
                float zs = L().z, ys = L().y;
                yield return new WaitForSeconds(2.2f);
                In.FakeMove = Vector2.zero;
                Check("swam " + (zs - L().z).ToString("0.0") + " m on, " + (ys - L().y).ToString("0.0") + " m down in 2.2 s",
                    zs - L().z > 2f);
                yield return Boot.Shot(S("dive_deep"));
                pc.SetLook(rt.eulerAngles.y + 60f, 0f);
                yield return new WaitForSeconds(0.6f);
                yield return Boot.Shot(S("dive_side"));
                // scrub the inside of the front glass
                PlayerTools.I.SetTool(ToolId.Sponge);
                var pane = blue.v.panes[0];
                float c0 = pane.LayerClean01(0);
                pc.SetLook(rt.eulerAngles.y, 0f);
                In.FakeMove = new Vector2(0, 1);
                yield return new WaitForSeconds(3.4f);
                In.FakeMove = Vector2.zero;
                var stand = L();
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount;
                for (float k = 0; k < 3f; k += Time.deltaTime)
                {
                    In.FakeLook = new Vector2(Mathf.Cos(k * 7f) * 26f, Mathf.Sin(k * 3f) * 9f);
                    yield return null;
                }
                In.FakeLook = Vector2.zero;
                yield return Boot.Shot(S("dive_scrub"));
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.3f);
                // (in square metres: the pane is 400 of them)
                float c1 = pane.LayerClean01(0), m2 = (c1 - c0) * blue.v.spec.WorldSize.x * blue.v.spec.WorldSize.y;
                Check("scrubbed the inside from " + stand.ToString("0.0") + ": " + m2.ToString("0.0") + " m2 in 3 s ("
                    + (c0 * 100f).ToString("0.00") + " % -> " + (c1 * 100f).ToString("0.00") + " %)", m2 > 0.4f);
                // up and out
                In.FakeHold = UnityEngine.InputSystem.Key.Space;
                for (float k = 0; k < 6f && L().y < 9.4f; k += Time.deltaTime) yield return null;
                In.FakeHold = UnityEngine.InputSystem.Key.None;
                yield return Boot.Shot(S("dive_surface"));
                Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
                yield return new WaitForSeconds(1.0f);
                lp = L();
                Check("climbed out onto the gallery: " + lp.ToString("0.0") + ", diver " + World.I.BigDiver(me),
                    !World.I.BigDiver(me) && Mathf.Abs(lp.y - 10.94f) < 0.3f && lp.z > -20.6f);
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot(S("climbed_out"));
                // jump in the ordinary way: falling into the water makes you a diver too
                pc.Teleport(W(-6f, 11.8f, -25f), 180, 20);
                yield return new WaitForSeconds(1.6f);
                Check("fell in: diver " + World.I.BigDiver(me), World.I.BigDiver(me));
                Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
                yield return new WaitForSeconds(0.8f);
            }
            // ---- the pole from the floor
            {
                var magnet = ItemDB.All.Find(d => d.cat == ItemCat.Tool && d.tool == ToolId.Sponge && d.tier == 3);
                if (!Meta.I.upgrades.Contains(magnet.id)) Meta.I.upgrades.Add(magnet.id);
                PlayerTools.SpongeGrime = 0;
                PlayerTools.I.SetTool(ToolId.Hands);
                yield return null;
                PlayerTools.I.SetTool(ToolId.Sponge);
                var pane = blue.v.panes[0];
                float c0 = pane.LayerClean01(0), o0 = pane.LayerClean01(1);
                yield return LookFrom(W(-7f, 0, -15.6f), W(-7f, 5.5f, -20.7f));
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount;
                for (float k = 0; k < 4f; k += Time.deltaTime)
                {
                    In.FakeLook = new Vector2(Mathf.Cos(k * 6f) * 22f, Mathf.Sin(k * 2f) * 9f);
                    yield return null;
                }
                In.FakeLook = Vector2.zero;
                yield return Boot.Shot(S("pole_magnet"));
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.3f);
                float c1 = pane.LayerClean01(0), o1 = pane.LayerClean01(1);
                Check("Magnet Sponge on the pole, 4 s: inside " + (c0 * 100f).ToString("0.0") + " % -> " + (c1 * 100f).ToString("0.0")
                    + " %, outside " + (o0 * 100f).ToString("0.0") + " % -> " + (o1 * 100f).ToString("0.0") + " %",
                    c1 > c0 + 0.002f && o1 > o0 + 0.002f);
                PlayerTools.I.SetTool(ToolId.Hands);
            }
            // ---- visitors
            {
                var pos0 = new Dictionary<int, Vector3>();
                int cust = World.I.CustomerNpc != null ? World.I.CustomerNpc.id : -1, stuck = 0, moved = 0;
                foreach (var n in World.I.npcs.Values) if (n.id != cust) pos0[n.id] = n.transform.position;
                for (int k = 0; k < 24; k++)
                {
                    yield return new WaitForSeconds(0.5f);
                    if (k > 8) foreach (var n in World.I.npcs.Values)
                        if (pos0.ContainsKey(n.id) && NavGrid.Stuck(n.transform.position))
                        {
                            stuck++;
                            if (stuck < 5) Log("  stuck at " + rt.InverseTransformPoint(n.transform.position).ToString("0.0"));
                        }
                }
                foreach (var kv in pos0)
                    if (World.I.npcs.TryGetValue(kv.Key, out var n) && Vector3.Distance(n.transform.position, kv.Value) > 1f)
                        moved++;
                Check("visitors " + pos0.Count + " (want " + info.visitors + "), moved " + moved + ", stuck samples " + stuck,
                    pos0.Count >= info.visitors && moved >= 4 && stuck <= 6);
            }
            Check("job progress after a bit of scrubbing: " + (World.I.JobCompletion() * 100f).ToString("0.0") + " %",
                World.I.JobCompletion() < 0.9f);
            yield return Finish(ok ? "PARK OK" : "PARK FAIL");
        }

        /// <summary>The ocean park with two players (TF_MODE=park Tools/lan.sh), host side: scrubs the Big Blue from the floor
        /// with the pole while the client rides the lift, dives in and scrubs the inside. Both print PARK HOST / CLIENT OK,
        /// and the "sums" lines must be identical.</summary>
        public static IEnumerator ParkHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            JobOffer j = null;
            for (int s = 1; s < 60; s++)
            {
                j = Jobs.Make(18, new System.Random(s), Meta.I.Level);
                Jobs.ParkToday(j.seed, out int main, out _);
                if (main == 0) break;
            }
            Meta.I.board.Insert(0, j);
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            ulong cid = World.NoOne;
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) { cid = p.OwnerClientId; cp = p; }
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return LookFrom(W(5f, 0, -15.4f), W(5f, 5.5f, -20.7f));
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(k * 6f) * 22f, Mathf.Sin(k * 2f) * 9f);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            In.FakeLMB = false;
            PlayerTools.I.SetTool(ToolId.Hands);
            t = 0;
            float top = 0;
            while (cp != null && !World.I.BigDiver(cid) && t < 40f)
            {
                t += Time.deltaTime;
                top = Mathf.Max(top, rt.InverseTransformPoint(cp.transform.position).y);
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            bool dived = cp != null && World.I.BigDiver(cid);
            var at = cp != null ? rt.InverseTransformPoint(cp.transform.position) : Vector3.zero;
            Log("host sees the client: highest " + top.ToString("0.0") + " m, diving " + dived + " at " + at.ToString("0.0"));
            if (cp != null) yield return LookFrom(W(at.x, 0, -15f), cp.transform.position + Vector3.up * 0.8f);
            yield return Boot.Shot("pl01_host_sees_diver");
            Log(dived && top > 10.5f && at.y < 11f && at.z < -20.6f ? "PARK HOST OK" : "PARK HOST FAIL");
            t = 0;
            while (World.I.BigDiver(cid) && t < 30f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(6f);
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(6f);
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        public static IEnumerator ParkJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            float t = 0;
            while (World.I != null && World.I.locId != 18 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var pc = PlayerController.I;
            ulong me = NetBoot.LocalId;
            bool ok = World.I.locId == 18;
            Vector3 L() => rt.InverseTransformPoint(pc.transform.position);
            TankRt blue = null;
            int giants = 0;
            foreach (var k in World.I.tanks.Values)
            {
                if (k.v.title == "The Big Blue") blue = k;
                if (k.v.Giant) giants++;
            }
            Log("client at loc " + World.I.locId + ": tanks " + World.I.tanks.Count + ", giants " + giants + ", lifts "
                + World.I.info.lifts.Count);
            if (!ok || blue == null)
            {
                Log("PARK CLIENT FAIL");
                Application.Quit();
                yield break;
            }
            var lf = World.I.info.lifts[0];
            pc.Teleport(rt.TransformPoint(lf.pos) + Vector3.up * 0.1f, 0, 0);
            yield return new WaitForSeconds(0.6f);
            Cmd(w => w.B(TF.Cmd.Lift).B(0).B(1));
            yield return new WaitForSeconds(7f);
            float up = L().y;
            ok &= up > lf.rise - 0.2f;
            pc.Teleport(rt.TransformPoint(new Vector3(4f, 10.97f, -19.6f)), rt.eulerAngles.y + 180f, 20f);
            yield return new WaitForSeconds(0.6f);
            Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(blue.id).F(0));
            yield return new WaitForSeconds(1.4f);
            bool din = World.I.BigDiver(me);
            ok &= din;
            Log("client: lift took me to " + up.ToString("0.00") + " m, dived " + din + " at " + L().ToString("0.0"));
            yield return Boot.Shot("pl02_client_dives");
            PlayerTools.I.SetTool(ToolId.Sponge);
            pc.SetLook(rt.eulerAngles.y, 0f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(2.4f);
            In.FakeMove = Vector2.zero;
            var pane = blue.v.panes[0];
            float c0 = pane.LayerClean01(0);
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount;
            for (float k = 0; k < 4f; k += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(k * 7f) * 26f, Mathf.Sin(k * 3f) * 9f);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.5f);
            float c1 = pane.LayerClean01(0);
            ok &= c1 > c0;
            Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.5f);
            ok &= !World.I.BigDiver(me) && L().y > 10.5f;
            Log("client: glass " + (c0 * 100f).ToString("0.00") + " % -> " + (c1 * 100f).ToString("0.00") + " %, out at "
                + L().ToString("0.0"));
            Log(ok ? "PARK CLIENT OK" : "PARK CLIENT FAIL");
            yield return new WaitForSeconds(5.5f);
            Log("client sums " + DirtSums());
            yield return new WaitForSeconds(2f);
            Application.Quit();
        }
    }
}

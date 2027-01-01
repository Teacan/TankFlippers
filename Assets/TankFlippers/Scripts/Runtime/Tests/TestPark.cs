using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Sea Life Bay, the aquarium in the mountain: at work alone and with two players.</summary>
    public static partial class TestBot
    {
        /// <summary>A job at the Sea Life with the giant tank `main` in it (and a small one, if any seed has that).</summary>
        static JobOffer CaveJob(int main, out int small)
        {
            JobOffer j = null;
            small = -1;
            for (int s = 1; s < 400; s++)
            {
                j = Jobs.Make(18, new System.Random(s), Meta.I.Level);
                Jobs.ParkToday(j.seed, out int a, out small);
                if (a == main && small > 0) break;
            }
            return j;
        }

        /// <summary>Sea Life Bay (18): behind today's windows stand real tanks, dirty only where there is glass; the keepers' doors let you
        /// in at full size and out again, the rock keeps you in the water, the inside and the outside of the glass can be scrubbed,
        /// visitors wander about. -tf_main 0..4 = which giant; shots pk01... Prints PARK OK / FAIL.</summary>
        public static IEnumerator Park()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            bool ok = true;
            int shot = 1, main = int.Parse(Boot.Arg("main", "0"));
            void Check(string what, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + what);
                if (!good) ok = false;
            }
            string S(string n) => "pk" + (shot++).ToString("00") + "_" + n;
            var j = CaveJob(main, out int small);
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
            var cave = SeaCave.I;
            Check("nine places for tanks (" + info.tankSlots.Count + ")", info.tankSlots.Count == 9);
            for (int i = 0; i < info.tankSlots.Count; i++)
                if (info.tankSlots[i].title != Jobs.ParkTanks[i]) Check("place " + i + " is " + info.tankSlots[i].title, false);
            yield return LookFrom(rt.TransformPoint(new Vector3(2f, 0, 20f)), rt.TransformPoint(new Vector3(0, 6f, 0)));
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot(S("arrive"));

            // ---- today's tanks (the clean pictures afterwards count as work too: what matters is the first tank)
            float firstScrub = -1f;
            scrubbed = 0f;
            Check("two tanks today (" + World.I.tanks.Count + ")", World.I.tanks.Count == 2);
            foreach (var t in new List<TankRt>(World.I.tanks.Values)) { yield return CaveTank(t, S, Check); if (firstScrub < 0) firstScrub = scrubbed; }

            // ---- every door leads somewhere: room to stand before it
            foreach (var sl in info.tankSlots)
            {
                var p = rt.TransformPoint(sl.hatch);
                bool floor = Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 2.5f, Layers.World, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(h.point.y - p.y) < 0.4f;
                bool free = !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.5f, 0.3f, Layers.World,
                    QueryTriggerInteraction.Ignore);
                Check("door of " + sl.title + " at " + sl.hatch.ToString("0.0") + ": floor " + floor + ", free " + free, floor && free);
                pc.Teleport(p + Vector3.up * 0.1f + Quaternion.Euler(0, rt.eulerAngles.y + sl.hatchYaw, 0) * new Vector3(1.6f, 0, 2.2f), 0, 0);
                yield return LookFrom(p + Quaternion.Euler(0, rt.eulerAngles.y + sl.hatchYaw, 0) * new Vector3(1.9f, 0, 2.6f),
                    p + Vector3.up * 1.3f);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot(S("door_" + sl.title.Replace(" ", "")));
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
                    pos0.Count >= info.visitors && moved >= 2 && stuck <= 6);
            }
            Check("job progress after a bit of scrubbing: " + (firstScrub * 100f).ToString("0.0") + " %", firstScrub < 0.9f);
            // ---- and home again: all the windows are painted ones
            Cmd(w => w.B(TF.Cmd.Abandon));
            yield return new WaitForSeconds(4f);
            int gone = 0;
            foreach (Transform t in cave.root.GetComponentsInChildren<Transform>(true))
                if ((t.name == "Pane" || t.name == "Haze" || t.name == "Glazed") && !t.gameObject.activeSelf) gone++;
            Check("back in town (" + World.I.locId + "), painted windows still missing: " + gone, World.I.locId == 0 && gone == 0);
            yield return Finish(ok ? "PARK OK" : "PARK FAIL");
        }

        /// <summary>How far the job was before the pictures of the clean tank.</summary>
        static float scrubbed;

        /// <summary>One real tank in the rock: seen from its window, scrubbed from outside, dived in, scrubbed from inside, out again.</summary>
        static IEnumerator CaveTank(TankRt t, System.Func<string, string> S, System.Action<string, bool> Check)
        {
            var pc = PlayerController.I;
            var tv = t.v;
            var tr = tv.transform;
            string name = tv.title, tag = name.Replace(" ", "");
            var ws = tv.spec.WorldSize;
            var slot = tv.bay;
            Log("  " + name + ": " + ws.x.ToString("0.0") + " x " + ws.y.ToString("0.0") + " x " + ws.z.ToString("0.0") + " m, "
                + (World.TankLitres(t) / 1000f).ToString("N0") + " m3, fish " + World.I.CountFish(FC.Tank, t.id) + ", glass "
                + tv.AvgGlassAbsClean(0).ToString("0.00") + ", snails " + World.I.GrowthCount(t.id, World.Snail) + ", crust "
                + World.I.GrowthCount(t.id, World.Crust));
            // (everybody has to be able to see it, stand before it and reach it)
            Vector3 Front(float side, float dist, float up = 0) => tv.FrontPoint(side, dist) + Vector3.up * up;
            float y0 = SeaCave.I.root.position.y;
            Vector3 Floor(Vector3 p) => new Vector3(p.x, y0 + 0.1f, p.z);
            int inRock = 0, all = 0;
            foreach (var p in World.I.props.Values)
            {
                if (p.tank != t.id || p.v == null) continue;
                all++;
                if (slot.solid != null && slot.solid(tr.parent.InverseTransformPoint(p.v.transform.position + Vector3.up * 0.12f))) inRock++;
            }
            Check(name + ": decor in the rock " + inRock + " of " + all, inRock <= all / 5);
            float back = name == "The Big Blue" ? 9f : 4.6f;
            yield return LookFrom(Floor(Front(0, back)), Front(0, 0, ws.y * 0.4f));
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(S(tag + "_window"));
            yield return LookFrom(Floor(Front(0.2f, 1.9f)), Front(-0.1f, 0, 2.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(S(tag + "_near"));

            // ---- the outside, with the sponge
            var pane = tv.panes[0];
            PlayerTools.SpongeGrime = 0;
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return LookFrom(Floor(Front(0f, 1.5f)), Front(0f, 0, 0) + Vector3.up * (y0 + 1.9f - Front(0, 0).y));
            float o0 = pane.LayerClean01(1);
            yield return Scrub(3f);
            float o1 = pane.LayerClean01(1), m2 = (o1 - o0) * ws.x * ws.y;
            yield return Boot.Shot(S(tag + "_outside"));
            Check(name + ": scrubbed " + m2.ToString("0.0") + " m2 of the outside in 3 s", m2 > 0.25f);

            // ---- in by the door
            ulong me = NetBoot.LocalId;
            pc.Teleport(tv.Hatch + Vector3.up * 0.1f, 0, 0);
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(t.id).F(0));
            yield return new WaitForSeconds(1.3f);
            bool din = World.I.BigDiver(me);
            Check(name + ": dived in " + din + ", at " + tr.InverseTransformPoint(pc.transform.position).ToString("0.00"), din);
            if (!din) yield break;
            yield return Boot.Shot(S(tag + "_dive"));
            // all round: the rock keeps the eyes in the water
            float deepest = -9f, farthest = 0;
            var from = pc.transform.position;
            for (int k = 0; k < 8; k++)
            {
                pc.SetLook(tr.eulerAngles.y + 180f + k * 45f, k % 2 == 0 ? 25f : -12f);
                In.FakeMove = new Vector2(0, 1);
                for (float s = 0; s < 1.3f; s += Time.deltaTime)
                {
                    yield return null;
                    var eye = PlayerController.Cam != null ? PlayerController.Cam.transform.position : Boot.Cam.transform.position;
                    deepest = Mathf.Max(deepest, SeaCave.I.Rock(eye));
                    farthest = Mathf.Max(farthest, (pc.transform.position - from).magnitude);
                }
                In.FakeMove = Vector2.zero;
                if (k == 1 || k == 4) yield return Boot.Shot(S(tag + "_swim"));
            }
            Check(name + ": swam up to " + farthest.ToString("0.0") + " m away, eyes " + (-deepest).ToString("0.00") + " m clear of the rock",
                farthest > 1.2f && (slot.glass == null || deepest < -0.12f));
            // the inside of the front
            pc.SetLook(tr.eulerAngles.y, 0f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(4f);
            In.FakeMove = Vector2.zero;
            float c0 = pane.LayerClean01(0);
            var stand = tr.InverseTransformPoint(pc.transform.position);
            PlayerTools.SpongeGrime = 0;
            yield return Scrub(3f);
            yield return Boot.Shot(S(tag + "_inside"));
            float c1 = pane.LayerClean01(0);
            m2 = (c1 - c0) * ws.x * ws.y;
            Check(name + ": scrubbed " + m2.ToString("0.0") + " m2 of the inside in 3 s, from " + stand.ToString("0.00"), m2 > 0.25f);
            // up, and out by the door
            In.FakeHold = UnityEngine.InputSystem.Key.Space;
            bool top = false;
            for (float k = 0; k < 9f && !top; k += Time.deltaTime)
            {
                yield return null;
                top = pc.AtSurface;
            }
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            Check(name + ": at the surface " + top, top);
            yield return Boot.Shot(S(tag + "_surface"));
            Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.0f);
            float off = (pc.transform.position - tv.Hatch).magnitude;
            Check(name + ": out, " + off.ToString("0.0") + " m from the door", !World.I.BigDiver(me) && off < 1f);
            PlayerTools.I.SetTool(ToolId.Hands);
            // ---- and what it looks like when the work is done
            scrubbed = Mathf.Max(scrubbed, World.I.JobCompletion());
            pane.ClearLayer(-1);
            tv.gravel.ClearLayer(-1);
            foreach (var p in World.I.props.Values) if (p.tank == t.id && p.v != null && p.v.dirt != null) p.v.dirt.ClearLayer(-1);
            t.murk = 0;
            tv.SetWater(1f, 0f, t.type);
            yield return LookFrom(Floor(Front(0, back)), Front(0, 0, ws.y * 0.4f));
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(S(tag + "_clean"));
            pc.Teleport(tv.Hatch + Vector3.up * 0.1f, 0, 0);
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(t.id).F(0));
            yield return new WaitForSeconds(1.3f);
            pc.SetLook(tr.eulerAngles.y + 60f, 6f);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(S(tag + "_cleandive"));
            pc.SetLook(tr.eulerAngles.y + 200f, -4f);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(S(tag + "_cleandive2"));
            Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(0.8f);
        }

        static IEnumerator Scrub(float time)
        {
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount;
            for (float k = 0; k < time; k += Time.deltaTime)
            {
                In.FakeLook = new Vector2(Mathf.Cos(k * 7f) * 26f, Mathf.Sin(k * 3f) * 9f);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>The Sea Life with two players (TF_MODE=park Tools/lan.sh), host side: scrubs the Big Blue from the hall while the client
        /// dives in and scrubs the inside. Both print PARK HOST / CLIENT OK, and the "sums" lines must be identical.</summary>
        public static IEnumerator ParkHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            Meta.I.board.Insert(0, CaveJob(0, out _));
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            ulong cid = World.NoOne;
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) { cid = p.OwnerClientId; cp = p; }
            var blue = ParkBlue();
            var tr = blue.v.transform;
            float y0 = SeaCave.I.root.position.y;
            Vector3 Spot(float side, float dist)
            {
                var p = blue.v.FrontPoint(side, dist);
                return new Vector3(p.x, y0 + 0.1f, p.z);
            }
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return LookFrom(Spot(0.2f, 1.5f), Spot(0.2f, 0) + Vector3.up * 1.9f);
            yield return Scrub(3f);
            PlayerTools.I.SetTool(ToolId.Hands);
            t = 0;
            while (cp != null && !World.I.BigDiver(cid) && t < 40f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2.5f);
            bool dived = cp != null && World.I.BigDiver(cid);
            var at = cp != null ? tr.InverseTransformPoint(cp.transform.position) : Vector3.zero;
            bool inside = cp != null && blue.v.InsideTank(cp.transform.position + Vector3.up);
            Log("host sees the client: diving " + dived + " at " + at.ToString("0.00") + ", in the tank " + inside);
            if (cp != null) yield return LookFrom(Spot(0f, 6f), cp.transform.position + Vector3.up * 0.8f);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("pl01_host_sees_diver");
            Log(dived && inside ? "PARK HOST OK" : "PARK HOST FAIL");
            t = 0;
            while (World.I.BigDiver(cid) && t < 30f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(6f);
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(6f);
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static TankRt ParkBlue()
        {
            foreach (var k in World.I.tanks.Values) if (k.v.title == "The Big Blue") return k;
            return null;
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
            var pc = PlayerController.I;
            ulong me = NetBoot.LocalId;
            var blue = ParkBlue();
            Log("client at loc " + World.I.locId + ": tanks " + World.I.tanks.Count);
            if (World.I.locId != 18 || blue == null)
            {
                Log("PARK CLIENT FAIL");
                Application.Quit();
                yield break;
            }
            bool ok = true;
            var tr = blue.v.transform;
            Vector3 L() => tr.InverseTransformPoint(pc.transform.position);
            pc.Teleport(blue.v.Hatch + Vector3.up * 0.1f, 0f, 0f);
            yield return new WaitForSeconds(0.6f);
            Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(blue.id).F(0));
            yield return new WaitForSeconds(1.4f);
            bool din = World.I.BigDiver(me);
            ok &= din;
            Log("client: dived " + din + " at " + L().ToString("0.00"));
            yield return Boot.Shot("pl02_client_dives");
            PlayerTools.I.SetTool(ToolId.Sponge);
            pc.SetLook(tr.eulerAngles.y, 0f);
            In.FakeMove = new Vector2(0, 1);
            yield return new WaitForSeconds(4f);
            In.FakeMove = Vector2.zero;
            var pane = blue.v.panes[0];
            float c0 = pane.LayerClean01(0);
            yield return Scrub(4f);
            float c1 = pane.LayerClean01(0);
            ok &= c1 > c0;
            Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
            yield return new WaitForSeconds(1.5f);
            float off = (pc.transform.position - blue.v.Hatch).magnitude;
            ok &= !World.I.BigDiver(me) && off < 1f;
            Log("client: glass " + (c0 * 100f).ToString("0.00") + " % -> " + (c1 * 100f).ToString("0.00") + " %, out " + off.ToString("0.0")
                + " m from the door");
            Log(ok ? "PARK CLIENT OK" : "PARK CLIENT FAIL");
            yield return new WaitForSeconds(5.5f);
            Log("client sums " + DirtSums());
            yield return new WaitForSeconds(2f);
            Application.Quit();
        }
    }
}

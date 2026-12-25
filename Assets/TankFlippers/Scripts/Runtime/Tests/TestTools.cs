using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The hand tools: every one in every tier in the hand, and at work (-tf_test toollook; -tf_what hand | use |
    /// water).</summary>
    public static partial class TestBot
    {
        static void SetTier(ToolId t, int tier)
        {
            foreach (var d in ItemDB.All)
                if (d.cat == ItemCat.Tool && d.tool == t)
                {
                    if (d.tier <= tier) { if (!Meta.I.upgrades.Contains(d.id)) Meta.I.upgrades.Add(d.id); }
                    else Meta.I.upgrades.Remove(d.id);
                }
            if (ViewModel.I != null) ViewModel.I.Rebuild();
        }

        static int MaxTier(ToolId t)
        {
            int m = 1;
            foreach (var d in ItemDB.All) if (d.cat == ItemCat.Tool && d.tool == t) m = Mathf.Max(m, d.tier);
            return m;
        }

        /// <summary>Holds LMB and swings the aim about a point: right / up in metres, turns per second.</summary>
        static IEnumerator Sweep(Vector3 c, Vector3 right, Vector3 up, float speed, float secs, bool press = true)
        {
            if (press)
            {
                PlayerController.I.LookAtPoint(c);
                yield return null;
                In.FakeLMB = true;
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return null;
            }
            for (float k = 0; k < secs; k += Time.deltaTime)
            {
                float a = k * speed * Mathf.PI * 2f;
                PlayerController.I.LookAtPoint(c + right * Mathf.Sin(a) + up * Mathf.Sin(a * 0.31f));
                yield return null;
            }
        }

        // ------------------------------------------------------------------ two players: what the others see of your tools
        static readonly ToolId[] CoopTools = { ToolId.Sponge, ToolId.Brush, ToolId.GravelVac, ToolId.Net, ToolId.Hose, ToolId.Washer,
            ToolId.Mop, (ToolId)20 };

        /// <summary>TF_MODE=tool Tools/lan.sh: the client works a dirty shop tank with every tool, the host watches (tc_*).</summary>
        public static IEnumerator ToolHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            w.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 4000;
            foreach (var t in new[] { ToolId.Sponge, ToolId.Washer }) SetTier(t, MaxTier(t));
            w.S_Meta();
            w.Flush();
            var tk = FirstTank();
            var tv = tk.v;
            for (int i = 0; i < 4; i++) if (tv.panes[i] != null)
            {
                tv.panes[i].Generate(77 + i, 0.7f, DirtKind.Algae, 0);
                tv.panes[i].Generate(87 + i, 0.7f, DirtKind.Algae, 1);
            }
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 40) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            PlayerTools.I.SetTool(ToolId.Hands);
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) cp = p;
            w.S_Puddle(tv.transform.TransformPoint(new Vector3(-0.9f, 0, tv.spec.size.z * 0.5f + 0.7f))
                - Vector3.up * (tv.transform.position.y - w.root.position.y), 9f);
            w.Flush();
            var at = tv.transform.TransformPoint(new Vector3(1.25f, 0, tv.spec.size.z * 0.5f + 1.0f));
            at.y = w.root.position.y;
            yield return LookFrom(at, tv.transform.TransformPoint(new Vector3(-0.15f, tv.glassBottom + 0.2f, 0.2f)));
            int seen = 0;
            float quit = 0, used = 0;
            int last = -1;
            var done = new HashSet<int>();
            while (cp != null && quit < 60f && done.Count < CoopTools.Length)
            {
                quit += Time.deltaTime;
                yield return null;
                if (cp.tool != last) { last = cp.tool; used = 0; }
                if (!cp.usingTool || System.Array.IndexOf(CoopTools, (ToolId)cp.tool) < 0)
                {
                    if (!cp.usingTool) used = 0;
                    continue;
                }
                used += Time.deltaTime;
                if (used > 0.9f && done.Add(cp.tool))
                {
                    seen++;
                    quit = 0;
                    PlayerController.I.LookAtPoint(Vector3.Lerp(cp.AimPoint, cp.transform.position + Vector3.up * 1.1f, 0.4f));
                    yield return null;
                    yield return null;
                    yield return Boot.Shot("tc_" + cp.tool);
                }
            }
            Log("host saw the client work with " + seen + " of " + CoopTools.Length + " tools: " + string.Join(",", done)
                + (seen >= CoopTools.Length ? "  TOOLHOST OK" : "  TOOLHOST FAIL"));
            yield return new WaitForSeconds(6f);
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator ToolJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            var w = World.I;
            var tk = FirstTank();
            var tv = tk.v;
            var T = tv.transform;
            Vector3 P(float x, float y) =>
                T.TransformPoint(new Vector3(x * tv.Inner.x * 0.5f, tv.glassBottom + y * tv.Inner.y, tv.spec.size.z * 0.5f));
            foreach (var tool in CoopTools)
            {
                if ((int)tool == 20) yield return GrabHose(0); else PlayerTools.I.SetTool(tool);
                yield return FaceTank(tk, tool == ToolId.Washer ? 1.7f : (int)tool == 20 ? 1.2f : 0.85f, 0.02f, 0f);
                yield return new WaitForSeconds(0.3f);
                if (tool == ToolId.Mop)
                {
                    var s = T.TransformPoint(new Vector3(-0.9f, 0, tv.spec.size.z * 0.5f + 0.7f));
                    s.y = w.root.position.y;
                    yield return LookFrom(s + T.forward * 1.2f, s);
                    yield return Sweep(s, T.right * 0.35f, T.forward * 0.1f, 0.7f, 2f);
                }
                else if (tool == ToolId.GravelVac)
                    yield return Sweep(T.TransformPoint(new Vector3(0, tv.baseY + 0.01f, 0.03f)), T.right * 0.15f, T.forward * 0.04f, 0.6f,
                        2f);
                else if (tool == ToolId.Hose)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        In.FakeLMB = false;
                        yield return new WaitForSeconds(0.12f);
                        In.FakeLMBFrame = Time.frameCount + 1;
                        In.FakeLMB = true;
                        yield return new WaitForSeconds(0.18f);
                    }
                    yield return new WaitForSeconds(2f);
                }
                else yield return Sweep(P(0f, 0.55f), T.right * 0.22f, T.up * 0.05f, 0.8f, 2.2f);
                Log("client: " + tool + " in hand " + NetPlayer.Local.tool + ", at work " + NetPlayer.Local.usingTool + ", '"
                    + PlayerTools.I.prompt + "'");
                In.FakeLMB = false;
                yield return new WaitForSeconds(0.4f);
                // (nobody can put a net away that has fish in it)
                if (tool == ToolId.Net) yield return Tap(Key.G);
            }
            Cmd(x => x.B(TF.Cmd.HoseDrop).B(0));
            float t = 0;
            string sums = DirtSums();
            while (NetGame.I != null && World.I != null && t < 9f)
            {
                t += 0.5f;
                sums = DirtSums();
                yield return new WaitForSeconds(0.5f);
                if (t > 5.8f && t < 6.4f) Log("client sums " + sums);
            }
            yield return new WaitForSeconds(4f);
            Application.Quit();
        }

        static bool toolsOk;
        static void Tick(string what, bool ok) { Log(what + (ok ? "  OK" : "  FAIL")); toolsOk &= ok; }

        public static IEnumerator ToolLook()
        {
            string what = Boot.Arg("what", "hand");
            int slot = what == "use" ? 5 : what == "water" ? 6 : 4;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(slot);
            Session.Host(slot, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            var w = World.I;
            w.TestHoldNpc = true;
            toolsOk = true;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.money = 5000;
            Meta.I.xp = 4000;
            w.S_Meta();
            w.Flush();
            yield return new WaitForSeconds(0.3f);
            HUD.CloseAllPopups();
            var t = FirstTank();
            var tv = t.v;
            var T = tv.transform;
            Vector3 P(float x, float y, float z) =>
                T.TransformPoint(new Vector3(x * tv.Inner.x * 0.5f, tv.glassBottom + y * tv.Inner.y, z * tv.spec.size.z * 0.5f));
            if (what == "hand")
            {
                yield return FaceTank(t, 1.5f, 0.12f, 0.5f);
                // (the mop only comes out for a puddle)
                w.S_Puddle(w.root.position + new Vector3(3f, 0, 3f), 9f);
                w.Flush();
                foreach (var tool in new[] { ToolId.Net, ToolId.Sponge, ToolId.GravelVac, ToolId.Brush, ToolId.Hose, ToolId.Washer,
                    ToolId.Mop, ToolId.Shrink })
                    for (int tier = 1; tier <= MaxTier(tool); tier++)
                    {
                        SetTier(tool, tier);
                        PlayerTools.I.SetTool(tool);
                        yield return new WaitForSeconds(0.75f);
                        yield return Boot.Shot("th_" + (int)tool + "_" + tool + tier);
                    }
                // the trailer nozzles and the phone's little pictures
                Phone.I.GoPublic(2);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot("th_x_mart");
            }
            else if (what == "use")
            {
                foreach (var p in tv.panes) p.Generate(77, 0.85f, DirtKind.Algae, 0); // (a dirty tank to work on)
                foreach (var p in tv.panes) p.Generate(78, 0.85f, DirtKind.Algae, 1);
                tv.gravel.Generate(79, 0.8f, DirtKind.Algae);
                yield return new WaitForSeconds(0.2f);
                for (int tier = 1; tier <= 3; tier++)
                {
                    SetTier(ToolId.Sponge, tier);
                    PlayerTools.I.SetTool(ToolId.Sponge);
                    yield return FaceTank(t, 0.72f, 0.02f, 0.05f);
                    var front = tv.panes[0];
                    float before = front.LayerClean01(1), y = 0.78f - tier * 0.2f;
                    yield return Sweep(P(0.05f, y, 1f), T.right * 0.27f, T.up * 0.03f, 1.1f, 1.0f);
                    yield return Boot.Shot("tu_s" + tier + "a");
                    Tick("sponge says '" + PlayerTools.I.prompt + "'", PlayerTools.I.prompt.Contains("scrub")
                        || PlayerTools.I.prompt.Contains("smear"));
                    yield return Sweep(P(0.05f, y, 1f), T.right * 0.27f, T.up * 0.05f, 1.1f, 1.2f);
                    yield return Boot.Shot("tu_s" + tier + "b");
                    In.FakeLMB = false;
                    Tick("sponge " + tier + ": pane " + before.ToString("0.00") + " -> " + front.LayerClean01(1).ToString("0.00"),
                        front.LayerClean01(1) > before + 0.02f);
                    In.FakeKey = Key.R;
                    In.FakeKeyFrame = Time.frameCount + 1;
                    for (int k = 0; k < 4; k++)
                    {
                        yield return new WaitForSeconds(0.08f);
                        yield return Boot.Shot("tu_s" + tier + "w" + k);
                    }
                    yield return new WaitForSeconds(0.5f);
                    if (tier == 1) yield return Boot.Shot("tu_s1x");
                }
                for (int tier = 1; tier <= 3; tier++)
                {
                    SetTier(ToolId.Brush, tier);
                    PlayerTools.I.SetTool(ToolId.Brush);
                    yield return FaceTank(t, 0.8f, 0.05f, 0.1f);
                    var pane = tv.panes[0];
                    // (through a clean spot the brush takes what stands behind the glass)
                    pane.Generate(77 + tier, 0.85f, DirtKind.Algae, 0);
                    float before = pane.LayerClean01(0);
                    yield return Sweep(P(-0.2f + tier * 0.15f, 0.62f - tier * 0.1f, 1f), T.right * 0.2f, T.up * 0.05f, 1.0f, 1.3f);
                    yield return Boot.Shot("tu_b" + tier);
                    In.FakeLMB = false;
                    Tick("brush " + tier + ": inside " + before.ToString("0.00") + " -> " + pane.LayerClean01(0).ToString("0.00"),
                        pane.LayerClean01(0) > before + 0.01f);
                    yield return new WaitForSeconds(0.3f);
                }
                for (int tier = 1; tier <= 3; tier++)
                {
                    SetTier(ToolId.GravelVac, tier);
                    PlayerTools.I.SetTool(ToolId.GravelVac);
                    yield return FaceTank(t, 0.75f, -0.1f, 0.0f);
                    float before = tv.gravel.Clean01;
                    var c = T.TransformPoint(new Vector3(-0.2f + tier * 0.1f, tv.baseY + 0.01f, 0.04f));
                    yield return Sweep(c, T.right * 0.16f, T.forward * 0.04f, 0.7f, 1.6f);
                    yield return Boot.Shot("tu_v" + tier);
                    In.FakeLMB = false;
                    Tick("vac " + tier + ": gravel " + before.ToString("0.00") + " -> " + tv.gravel.Clean01.ToString("0.00"),
                        tv.gravel.Clean01 > before + 0.01f);
                    yield return new WaitForSeconds(0.4f);
                }
                for (int tier = 1; tier <= 2; tier++)
                {
                    SetTier(ToolId.Net, tier);
                    PlayerTools.I.SetTool(ToolId.Net);
                    yield return FaceTank(t, 0.95f, 0.1f, 0.05f);
                    yield return Sweep(P(0f, 0.6f, 0f), T.right * 0.25f, T.up * 0.06f, 0.6f, 1.5f);
                    yield return Boot.Shot("tu_n" + tier);
                    In.FakeLMB = false;
                    yield return new WaitForSeconds(0.12f);
                    yield return Boot.Shot("tu_n" + tier + "lift");
                    yield return new WaitForSeconds(0.5f);
                }
            }
            else
            {
                // siphon: three pumps, then let it run
                for (int tier = 1; tier <= 2; tier++)
                {
                    SetTier(ToolId.Hose, tier);
                    PlayerTools.I.SetTool(ToolId.Hose);
                    yield return FaceTank(t, 0.95f, 0.15f, 0.1f);
                    float lv = t.level;
                    for (int i = 0; i < 3; i++)
                    {
                        In.FakeLMB = false;
                        yield return new WaitForSeconds(0.12f);
                        In.FakeLMBFrame = Time.frameCount + 1;
                        In.FakeLMB = true;
                        yield return new WaitForSeconds(0.18f);
                        if (i == 1) yield return Boot.Shot("tw_h" + tier + "pump");
                        if (i == 2)
                        {
                            yield return new WaitForSeconds(0.1f);
                            yield return Boot.Shot("tw_h" + tier + "burst");
                        }
                    }
                    yield return new WaitForSeconds(2.2f);
                    yield return Boot.Shot("tw_h" + tier);
                    In.FakeLMB = false;
                    Tick("siphon " + tier + ": level " + lv.ToString("0.00") + " -> " + t.level.ToString("0.00"), t.level < lv - 0.05f);
                    yield return new WaitForSeconds(0.2f);
                }
                // pressure washer on the glass, on the wall, over the rim
                foreach (var p in tv.panes) p.Generate(78, 0.9f, DirtKind.Algae, 1);
                for (int tier = 1; tier <= 2; tier++)
                {
                    SetTier(ToolId.Washer, tier);
                    PlayerTools.I.SetTool(ToolId.Washer);
                    yield return FaceTank(t, 2.1f, 0.05f, 0.3f);
                    yield return new WaitForSeconds(0.4f);
                    var pane = tv.panes[0];
                    float before = pane.LayerClean01(1);
                    yield return Sweep(P(0.1f, 0.8f - tier * 0.25f, 1f), T.right * 0.2f, T.up * 0.03f, 0.5f, 1.2f);
                    yield return Boot.Shot("tw_w" + tier + "a");
                    yield return Sweep(P(0.1f, 0.8f - tier * 0.25f, 1f), T.right * 0.2f, T.up * 0.03f, 0.5f, 1.1f);
                    yield return Boot.Shot("tw_w" + tier + "b");
                    In.FakeLMB = false;
                    Tick("washer " + tier + ": pane " + before.ToString("0.00") + " -> " + pane.LayerClean01(1).ToString("0.00"),
                        pane.LayerClean01(1) > before + 0.02f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot("tw_w" + tier + "c");
                }
                // trailer hose into the tank
                yield return GrabHose(0);
                yield return FaceTank(t, 1.3f, 0.2f, 0.25f);
                yield return new WaitForSeconds(0.5f);
                {
                    float lv = t.level;
                    yield return Boot.Shot("tw_f0");
                    yield return Sweep(P(0f, 0.7f, 1f), T.right * 0.06f, T.up * 0.02f, 0.3f, 1.6f);
                    yield return Boot.Shot("tw_f1");
                    In.FakeLMB = false;
                    Tick("hose: level " + lv.ToString("0.00") + " -> " + t.level.ToString("0.00"), t.level > lv + 0.05f);
                    PlayerController.I.LookAtPoint(PlayerController.I.transform.position + T.right * 2f + Vector3.up * 1.2f);
                    In.FakeLMB = true;
                    yield return new WaitForSeconds(0.7f);
                    yield return Boot.Shot("tw_f2");
                    In.FakeLMB = false;
                    Cmd(x => x.B(TF.Cmd.HoseDrop).B(0));
                    yield return new WaitForSeconds(0.5f);
                }
                // mop
                var spot = PlayerController.I.transform.position + T.forward * 0.6f + T.right * 1.2f;
                w.S_Puddle(new Vector3(spot.x, w.root.position.y, spot.z), 9f);
                w.Flush();
                yield return new WaitForSeconds(0.6f);
                PlayerTools.I.SetTool(ToolId.Mop);
                yield return new WaitForSeconds(0.5f);
                {
                    float wet = w.WetLitres();
                    yield return LookFrom(new Vector3(spot.x, w.root.position.y, spot.z) + T.forward * 1.3f,
                        new Vector3(spot.x, w.root.position.y, spot.z));
                    yield return Boot.Shot("tw_m0");
                    yield return Sweep(new Vector3(spot.x, w.root.position.y + 0.01f, spot.z), T.right * 0.4f, T.forward * 0.15f, 0.8f,
                        1.3f);
                    yield return Boot.Shot("tw_m1");
                    In.FakeLMB = false;
                    Tick("mop: " + wet.ToString("0.0") + " L -> " + w.WetLitres().ToString("0.0") + " L", w.WetLitres() < wet - 0.5f);
                }
            }
            yield return Finish(toolsOk ? "TOOLLOOK OK" : "TOOLLOOK FAIL");
        }
    }
}

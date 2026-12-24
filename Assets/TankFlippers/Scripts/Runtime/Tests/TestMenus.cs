using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Title, character select, phone, overlay and the network pages: what the player reads and clicks.</summary>
    public static partial class TestBot
    {
        public static IEnumerator Title()
        {
            Menus.ShowTitle();
            yield return new WaitForSeconds(3f);
            yield return Boot.Shot("title");
            Log("title: " + MenuList.Probe());
            Application.Quit();
        }

        /// <summary>Character select: every character picked once, shot when it has walked to the front (pick0..7).</summary>
        public static IEnumerator Pick()
        {
            Menus.ShowTitle();
            Options.Name = "Finn";
            for (int i = 0; i < CharArt.PlayerCount; i++)
            {
                Options.Char = i;
                Menus.ShowScreenPublic(3);
                yield return new WaitForSeconds(2.4f);
                yield return Boot.Shot("pick" + i);
            }
            Application.Quit();
        }

        /// <summary>Hosting and joining help: the host's addresses (pause menu, Crew app), then a join to an address
        /// nobody answers at (-tf_deadip, default 10.255.255.1) must end in the readable "Couldn't reach" screen.</summary>
        public static IEnumerator NetUi()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(4);
            Session.Host(4, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            var bcs = new List<string>();
            foreach (var b in NetHelp.Broadcasts()) bcs.Add(b.ToString());
            Log("addresses: " + NetHelp.AddressLine() + " | broadcasts " + string.Join(", ", bcs) + " | exe " + (NetHelp.ExePath ?? "-"));
            Log("firewall cmd: " + NetHelp.FirewallCommand(NetHelp.ExePath ?? "C:\\Games\\TankFlippers.exe"));
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("n01_host_hud");
            Menus.TogglePause();
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("n02_host_pause");
            Menus.TogglePause();
            yield return new WaitForSeconds(0.3f);
            Phone.Open();
            yield return new WaitForSeconds(0.8f);
            Phone.I.GoPublic(8);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("n03_host_crew");
            Session.Leave(false);
            yield return new WaitForSeconds(1.5f);
            string dead = Boot.Arg("deadip", "10.255.255.1");
            float t0 = Time.realtimeSinceStartup;
            Session.Join(dead);
            float t = 0;
            while (NetBoot.LastError == null && t < 30) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(1.0f);
            Log("join " + dead + " failed after " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s: "
                + (NetBoot.LastError ?? "(no error)").Replace("\n", " / "));
            yield return Boot.Shot("n04_join_failed");
            Log(NetBoot.LastError != null && NetBoot.LastError.StartsWith("Couldn't reach") ? "NETUI OK" : "NETUI FAIL");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Every menu screen and phone app, for checking the UI at different resolutions (-tf_shotname prefix).</summary>
        public static IEnumerator Ui()
        {
            string pre = Boot.Arg("shotname", "u") + "_";
            // (nobody's own name or address in the pictures)
            Options.Name = "Tester";
            Options.LastIp = "192.168.0.10";
            foreach (int sc in new[] { 1, 2, 3, 4, 5, 9, 10 })
            {
                Menus.ShowScreenPublic(sc);
                yield return new WaitForSeconds(1.0f);
                yield return Boot.Shot(pre + "menu" + sc);
            }
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 1300;
            Meta.I.money = 4321;
            for (int d = 1; d <= 9; d++) { Meta.I.day = d; Story.OnNewDay(); }
            Jobs.GenerateBoard(Meta.I, new System.Random(3));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot(pre + "hud");
            Phone.Open();
            yield return new WaitForSeconds(0.8f);
            // a career's worth of counters, so the trophy page shows every state (locked, bronze, silver, gold)
            Meta.I.jobsDone = 12;
            Meta.I.fishSaved = 70;
            Meta.I.fishSold = 9;
            Meta.I.fishStolen = 3;
            Meta.I.timesCaught = 1;
            Meta.I.fishDied = 4;
            Meta.I.stats[(int)Stat.Netted] = 140;
            Meta.I.stats[(int)Stat.Litres] = 4200;
            Meta.I.stats[(int)Stat.Slaps] = 22;
            Meta.I.stats[(int)Stat.Spent] = 3100;
            Meta.I.stats[(int)Stat.PerfectJobs] = 30;
            Meta.I.stats[(int)Stat.Earned] = 9800;
            World.I.S_Meta(); // (lots of tiers at once: recorded silently)
            int earnedBefore = Trophies.Earned(Meta.I);
            string[] names = { "home", "jobs", "mart", "fish", "dex", "msgs", "bank", "shop", "crew", "perks", "fishbay", "night",
                "trophies" };
            for (int a = 0; a < names.Length; a++)
            {
                Phone.I.GoPublic(a);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot(pre + "phone" + a + "_" + names[a]);
            }
            Phone.I.ScrollTo(0);
            // (the end of the list)
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "phone12b_trophies");
            Phone.I.TrophyTab(1);
            yield return new WaitForSeconds(1.0f);
            yield return Boot.Shot(pre + "phone" + names.Length + "_stats");
            // a tier-up during play toasts on this peer (the counters above arrived silently with the session's first seconds)
            string tl0 = Trophies.ToastLog;
            // (alone here: nobody to clap with)
            World.I.S_Stat(Stat.HighFives);
            World.I.S_Meta();
            World.I.Flush();
            yield return new WaitForSeconds(0.8f);
            Log("trophies: " + earnedBefore + " earned before, " + Trophies.Earned(Meta.I) + " after a high five; toast '"
                + Trophies.ToastLog.Substring(tl0.Length) + "'");
            Log(Trophies.ToastLog.Length > tl0.Length && Trophies.ToastLog.Contains("Up Top!") ? "TROPHIES OK" : "TROPHIES FAIL");
            IconCheck();
            Phone.I.Close();
            yield return new WaitForSeconds(0.4f);
            Menus.TogglePause();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "pause");
            Log("pause: " + MenuList.Probe());
            Menus.TogglePause();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>The whole in-game overlay at work (hud_*): shop, every kind of message, popup, chat, the travel wave, a job
        /// with half-done tasks, tools, prompts, hold ring, tank card, tank designer, options tabs, error and connect screens.</summary>
        static void IconCheck()
        {
            string e = Icons.Empty(out int all);
            Log("icons drawn " + all + (e == "" && all > 0 ? "  ICONS OK" : "  EMPTY:" + e + "  ICONS FAIL"));
        }

        public static IEnumerator Hud()
        {
            string pre = Boot.Arg("shotname", "hud") + "_";
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Options.LastIp = "192.168.0.10";
            foreach (int tab in new[] { 1, 2 })
            {
                Menus.ShowTitle();
                Menus.ShowOptions(tab);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot(pre + "options" + tab);
            }
            Menus.ShowConnecting("192.168.0.10");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "connecting");
            Menus.ShowError("The host closed the game.");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "error");
            Log("icons painted " + IconPainter.Painted + " in " + IconPainter.PaintMs.ToString("0") + " ms");
            Session.Delete(4);
            Session.Host(4, false);
            float e0 = Time.time;
            while (!Session.InGame && Time.time - e0 < 10) yield return null;
            for (int i = 0; i < 6; i++)
            {
                yield return Boot.Shot(pre + "wave" + i);
                yield return new WaitForSeconds(0.05f);
            }
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 1300;
            Meta.I.money = 4321;
            World.I.S_Meta();
            var t = FirstTank();
            yield return FaceTank(t, 0.8f);
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "shop");
            // messages: every kind, then the two big ones
            HUD.Toast("Picked up a neon tetra.", ToastKind.Info);
            HUD.Toast("The tank sparkles! [E] to hang the sign.", ToastKind.Good);
            HUD.Toast("That filter does not fit here.", ToastKind.Bad);
            HUD.Toast("The heater is still unplugged: the fish are getting cold.", ToastKind.Warn);
            HUD.Toast("Sold a clownfish for $48", ToastKind.Money);
            HUD.Toast("New in the Fishdex: Baron Goldfin", ToastKind.Dex);
            Meta.I.money += 250;
            World.I.S_Meta();
            HUD.Chat("Ricky", "who put the shark in the bathtub?", 2);
            HUD.SysMsg("Coral joined the crew.");
            HUD.Chat("Coral", "wasn't me", 3);
            yield return new WaitForSeconds(0.7f);
            yield return Boot.Shot(pre + "toasts");
            HUD.Toast("TROPHY  ★  Squeaky Clean  <color=#ffd23f>GOLD</color>", ToastKind.Good);
            HUD.Toast("LEVEL 6! +1 perk point: [TAB] Perks on your phone", ToastKind.Good);
            RadioCard.Show();
            yield return new WaitForSeconds(0.9f);
            yield return Boot.Shot(pre + "big");
            HUD.Popup("Welcome to Barnaby's Bubbles!",
                "Your great-uncle left you his aquarium shop, his van and his debts.\n\nWalk with [W] [A] [S] [D], look around with the mouse and press [TAB] for your phone.\n\n[LMB] uses the tool in your hand, [Hold E] unmounts gear, [Q/R] turns what you carry.");
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(pre + "popup");
            HUD.CloseAllPopups();
            HUD.Popup("JOB COMPLETE: Unboxing Day",
                "Completion: <b>100%</b>\nPay: $668  <color=#9098c0>(job worth $668)</color>\nFast work bonus: $66\n<color=#7ff0ff>Spotless! Every surface sparkles: +$167</color>\n<color=#ff9a40>Water on Chef Takumi's floor (3 L): -$27</color>\n\n<size=140%>Total: <b>$874</b></size>\n★★★★★   +215 XP <color=#7ff0ff>(spotless +35%)</color>\n\n<color=#ffd040>LEVEL UP! You are now level 5!</color>");
            yield return new WaitForSeconds(1.62f);
            yield return Boot.Shot(pre + "payout1");
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(pre + "payout2");
            HUD.CloseAllPopups();
            TankBuilderUI.Open();
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(pre + "builder");
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.4f);
            // a job
            Jobs.GenerateBoard(Meta.I, new System.Random(3));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot(pre + "accepted");
            HUD.TravelFade("Harbour Road 7");
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.1f);
                yield return Boot.Shot(pre + "travel" + i);
            }
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3.5f);
            HUD.CloseAllPopups();
            t = FirstTank();
            yield return FaceTank(t, 0.7f);
            PlayerTools.SpongeGrime = 0.7f;
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot(pre + "job");
            In.FakeLMB = true;
            float t0 = Time.time;
            while (Time.time - t0 < 2.5f)
            {
                PlayerTools.SpongeGrime = Mathf.Min(PlayerTools.SpongeGrime, 0.9f);
                yield return null;
            }
            yield return Boot.Shot(pre + "scrub");
            In.FakeLMB = false;
            for (int i = 0; i < Meta.I.prog.Length; i++) Meta.I.prog[i] = i % 3 == 0 ? 0.9f : i % 3 == 1 ? 1f : 0.45f;
            yield return null;
            yield return null;
            yield return Boot.Shot(pre + "tasks");
            PlayerTools.I.SetTool(ToolId.Hands);
            yield return new WaitForSeconds(0.5f);
            Log("hint '" + HUD.ToolHintText + "' tool " + PlayerTools.I.tool + " target '" + PlayerTools.I.targetName + "' prompt '"
                + PlayerTools.I.prompt + "'");
            In.FakeHold = UnityEngine.InputSystem.Key.E;
            t0 = Time.time;
            bool ring = false;
            while (Time.time - t0 < 1.5f && !ring) { ring = PlayerTools.I.holdProgress > 0.45f; yield return null; }
            yield return Boot.Shot(pre + "hands");
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            double ms0 = IconPainter.PaintMs;
            int n0 = IconPainter.Painted;
            Phone.Open();
            yield return null;
            Log("icons painted " + IconPainter.Painted + " in " + IconPainter.PaintMs.ToString("0") + " ms; opening the phone painted "
                + (IconPainter.Painted - n0) + " more: " + (IconPainter.PaintMs - ms0).ToString("0") + " ms");
            Phone.I.Close();
            Log(HUD.ToolHintText.Length > 0 && !HUD.PopupLog.EndsWith("|") ? "HUD OK" : "HUD FAIL");
            IconCheck();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}

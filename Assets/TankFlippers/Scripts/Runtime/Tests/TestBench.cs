using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The repair bench.</summary>
    public static partial class TestBot
    {
        /// <summary>Glass Act tank shapes: spec save round trip, old order format, every shape built in the shop (z01, z02),
        /// rays hit bent glass from outside and inside, the unrolled dirt mapping, sponging a bow front, the designer (z03..z06).</summary>
        /// <summary>Outline shimmer: the camera creeps sideways a few millimetres per shot with the world frozen; the
        /// shots are compared by Tools/flicker.py (pixels that change between neighbouring shots).</summary>
        /// <summary>Runs a device through the repair bench like a player: unscrew it with the hand (hold LMB), scrub a
        /// piece by hand, the rest by command, put a broken one back together with the bad piece still in (BZZZT, it
        /// bursts apart), scrap the bad pieces, fit new ones from a kit and put it back together. Shots: prefix + 1..7.</summary>
        public static IEnumerator BenchRepair(PropRt dev, string shots, System.Action<bool> done)
        {
            var w = World.I;
            var tools = PlayerTools.I;
            int id = dev.id;
            bool wasBroken = dev.broken;
            if (dev.holder != NetBoot.LocalId)
            {
                Cmd(x => x.B(TF.Cmd.Hold).I(id));
                yield return new WaitForSeconds(0.4f);
            }
            yield return LookFrom(w.BenchPoint(new Vector3(0, 0, 1.3f)), w.BenchPoint(new Vector3(0, 0.9f, 0)));
            Cmd(x => x.B(TF.Cmd.Bench).B(0).I(id).F(0));
            yield return new WaitForSeconds(0.5f);
            bool put = w.bench.prop == id && w.bench.stage == 1;
            tools.BeginBench();
            yield return new WaitForSeconds(0.9f);
            if (shots != null) yield return Boot.Shot(shots + "1_on_bench");
            // unscrew with the hand: hold LMB on the device until everything is off
            tools.benchAim = 0;
            In.FakeLMB = true;
            for (float t = 0; t < 8f && w.bench.stage == 1; t += Time.deltaTime) yield return null;
            In.FakeLMB = false;
            tools.benchAim = -1;
            yield return new WaitForSeconds(0.8f);
            bool apart = w.bench.stage == 2 && Bench.TopPiece(w.bench) < 0;
            if (shots != null) yield return Boot.Shot(shots + "2_apart");
            // scrub piece 1 by hand
            int s0 = tools.benchScrubs;
            tools.benchAim = 1;
            In.FakeLMB = true;
            for (float t = 0; t < 7f && w.bench.pieces[1].dirt >= Bench.CleanDirt; t += Time.deltaTime)
            {
                if (shots != null && t < 0.9f && t + Time.deltaTime >= 0.9f) yield return Boot.Shot(shots + "3_scrub");
                yield return null;
            }
            In.FakeLMB = false;
            tools.benchAim = -1;
            bool hand = w.bench.pieces[1].dirt < Bench.CleanDirt && tools.benchScrubs > s0;
            for (int i = 0; i < w.bench.pieces.Count; i++)
            {
                int k = i;
                for (int n = 0; n < 8 && w.bench.pieces[k].dirt >= Bench.CleanDirt; n++)
                {
                    Cmd(x => x.B(TF.Cmd.Bench).B(2).I(k).F(0.3f));
                    yield return new WaitForSeconds(0.06f);
                }
            }
            yield return new WaitForSeconds(0.8f);
            bool clean = Bench.Grimiest(w.bench) < 0;
            int bad = 0;
            foreach (var pc in w.bench.pieces) if (pc.bad) bad++;
            if (shots != null) yield return Boot.Shot(shots + "4_clean");
            bool fail = true;
            if (bad > 0)
            {
                // put it back together with the bad piece still in: the power test blows it apart
                byte f0 = w.bench.fails;
                for (int n = 0; n < 10 && Bench.NextFit(w.bench) >= 0 && w.bench.fails == f0; n++)
                {
                    int nx = Bench.NextFit(w.bench);
                    Cmd(x => x.B(TF.Cmd.Bench).B(5).I(nx).F(0));
                    yield return new WaitForSeconds(0.25f);
                }
                yield return new WaitForSeconds(0.15f);
                if (shots != null) yield return Boot.Shot(shots + "5_bzzzt");
                yield return new WaitForSeconds(0.8f);
                fail = w.bench.fails == f0 + 1 && w.bench.prop == id && Bench.NextFit(w.bench) == 1 && dev.broken;
                // scrap the bad pieces, fit new ones
                for (int i = 1; i < w.bench.pieces.Count; i++) if (w.bench.pieces[i].bad)
                {
                    int k = i;
                    Cmd(x => x.B(TF.Cmd.Bench).B(3).I(k).F(0));
                    yield return new WaitForSeconds(0.3f);
                }
                yield return new WaitForSeconds(0.6f);
                if (shots != null) yield return Boot.Shot(shots + "6_scrapped");
                for (int i = 1; i < w.bench.pieces.Count; i++) if (w.bench.pieces[i].state == Bench.Scrapped)
                {
                    int k = i;
                    Cmd(x => x.B(TF.Cmd.Bench).B(4).I(k).F(0));
                    yield return new WaitForSeconds(0.3f);
                }
                yield return new WaitForSeconds(0.6f);
            }
            for (int n = 0; n < 10 && w.bench.prop == id && Bench.NextFit(w.bench) >= 0; n++)
            {
                int nx = Bench.NextFit(w.bench);
                Cmd(x => x.B(TF.Cmd.Bench).B(5).I(nx).F(0));
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(0.6f);
            if (shots != null) yield return Boot.Shot(shots + "7_fixed");
            tools.EndBench();
            yield return new WaitForSeconds(0.3f);
            bool fixedOk = w.bench.prop < 0 && !dev.broken && dev.v != null && dev.v.GetComponentInChildren<Renderer>().enabled;
            Log("bench: put " + put + " apart " + apart + " hand scrub " + hand + " clean " + clean + " bad " + bad + " failed test " + fail
                + " fixed " + fixedOk + " (was broken " + wasBroken + ", kits " + Meta.I.supplies[1] + ")");
            done(put && apart && hand && clean && fail && fixedOk && (!wasBroken || bad > 0));
        }

        /// <summary>The repair bench on its own: a broken filter, heater, light, air pump (full run with shots for the filter).</summary>
        public static IEnumerator BenchTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            Meta.I.supplies[1] = 5;
            bool all = true;
            var types = new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump };
            for (int i = 0; i < types.Length; i++)
            {
                var eq = ItemDB.Equip(types[i], 1);
                var dev = w.S_SpawnProp(eq.id, PlayerController.I.transform.position + Vector3.up * 1.2f, Quaternion.identity, true, -1, -1,
                    0, 0, -1, 0, NetBoot.LocalId);
                yield return new WaitForSeconds(0.4f);
                bool ok = false;
                yield return BenchRepair(dev, i == 0 ? "rb0" : i == 1 ? "rh0" : null, r => ok = r);
                Log(eq.name + ": " + (ok ? "OK" : "FAIL"));
                all &= ok;
                int did = dev.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(did));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.DropAll));
                yield return new WaitForSeconds(0.3f);
            }
            // a working one gets a service: no bad parts, comes back clean
            {
                var eq = ItemDB.Equip(EquipType.Filter, 2);
                var dev = w.S_SpawnProp(eq.id, PlayerController.I.transform.position + Vector3.up * 1.2f, Quaternion.identity,
                    false, -1, -1, 0, 0, -1, 0, NetBoot.LocalId);
                yield return new WaitForSeconds(0.4f);
                bool ok = false;
                yield return BenchRepair(dev, null, r => ok = r);
                Log("service " + eq.name + ": " + (ok ? "OK" : "FAIL"));
                all &= ok;
            }
            yield return Finish(all ? "BENCH OK" : "BENCH FAIL");
        }
    }
}

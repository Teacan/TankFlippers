using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Automated play-throughs used for screenshots and smoke tests (-tf_test title|play|host|join).</summary>
    public static partial class TestBot
    {
        static void Log(string s) => Debug.Log("[TFTest] " + s);

        static void Cmd(System.Action<W> f)
        {
            var w = new W();
            f(w);
            NetGame.I.Cmd(w.ToArray());
        }

        /// <summary>The character a test plays: -tf_char N, or the test's own default.</summary>
        static int TestChar(int def) => CharArt.Clamp(int.Parse(Boot.Arg("char", def.ToString())));

        static IEnumerator WaitGame(float timeout = 20)
        {
            float t = 0;
            while ((World.I == null || NetPlayer.Local == null || World.I.info == null || PlayerTools.I == null) && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            HUD.CloseAllPopups();
        }

        /// <summary>The old floor out: sweeps it up and takes every full dustpan away (at the end the last one too).</summary>
        static IEnumerator SweepOut(TankRt t, string shot = null)
        {
            var w = World.I;
            int tid = t.id;
            for (int k = 0; k < 40 && t.gravelOut < 1f; k++)
            {
                Cmd(x => x.B(TF.Cmd.Scoop).I(tid));
                yield return new WaitForSeconds(0.08f);
                if (k == 3 && shot != null) yield return Boot.Shot(shot);
                var pan = w.HeldBy(NetBoot.LocalId);
                if (pan != null && pan.def.id == ItemDB.Dustpan && pan.count >= 100) w.S_RemoveProp(pan);
            }
            var last = w.HeldBy(NetBoot.LocalId);
            if (last != null && last.def.id == ItemDB.Dustpan) w.S_RemoveProp(last);
        }

        static IEnumerator LookFrom(Vector3 pos, Vector3 target)
        {
            var d = target - (pos + Vector3.up * NetPlayer.EyeH);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            PlayerController.I.Teleport(pos, yaw, pitch);
            yield return new WaitForSeconds(0.4f);
        }

        static TankRt FirstTank()
        {
            foreach (var t in World.I.tanks.Values) return t;
            return null;
        }

        /// <summary>The tanks a job is about: all but the clean show tanks standing round them.</summary>
        static List<TankRt> JobTanks()
        {
            var list = new List<TankRt>();
            foreach (var t in World.I.tanks.Values) if (!t.show) list.Add(t);
            return list;
        }

        /// <summary>Walk to the water trailer and take a hose off its reel (0 fresh, 1 salt).</summary>
        static IEnumerator GrabHose(int idx)
        {
            var reel = World.I.root.TransformPoint(World.I.info.hoseReels[idx]);
            var stand = reel + World.I.root.TransformDirection(Quaternion.Euler(0, World.I.info.trailerYaw, 0) * Vector3.right) * 1.4f;
            stand.y = World.I.root.position.y;
            if (Physics.Raycast(stand + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                stand.y = hit.point.y + 0.02f;
            yield return LookFrom(stand, reel);
            Cmd(w => w.B(TF.Cmd.HoseGrab).B((byte)idx));
            yield return new WaitForSeconds(0.5f);
            Log("hose " + idx + " holder " + World.I.hoseHolder[idx] + " (me " + NetBoot.LocalId + ")");
        }

        /// <summary>Stand in front of a tank, looking at it.</summary>
        static IEnumerator FaceTank(TankRt t, float dist = 1.1f, float height = 0.25f, float side = 0)
        {
            var tv = t.v;
            var front = tv.transform.TransformPoint(new Vector3(side, 0, tv.spec.size.z * 0.5f + dist));
            front.y = World.I.root.position.y;
            if (Physics.Raycast(front + Vector3.up * 2, Vector3.down, out var hit, 5, Layers.Solid, QueryTriggerInteraction.Ignore))
                front.y = hit.point.y + 0.02f;
            var target = tv.transform.TransformPoint(new Vector3(side * 0.5f, tv.glassBottom + tv.spec.size.y * 0.5f + height, 0));
            yield return LookFrom(front, target);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        /// <summary>Straight to a job at a location (helper for the picture and scan tests).</summary>
        public static IEnumerator GoTo(int loc)
        {
            // (there is no way from one job straight to the next: a test that didn't go home first looked at the same place 16 times)
            if (World.I.locId != 0)
            {
                Cmd(w => w.B(TF.Cmd.Abandon));
                for (float t = 0; t < 15f && World.I.locId != 0; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(1f);
            }
            Meta.I.board.Insert(0, Jobs.Make(loc, new System.Random(5 + loc), Meta.I.Level));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            for (float t = 0; t < 15f && World.I.locId != loc; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            HUD.CloseAllPopups();
        }

        static string V2(Vector3 v) => "(" + v.x.ToString("F2") + ", " + v.z.ToString("F2") + ")";

        static PropRt FindProp(System.Func<PropRt, bool> f)
        {
            foreach (var p in World.I.props.Values) if (f(p)) return p;
            return null;
        }

        static IEnumerator Finish(string verdict)
        {
            Log(verdict);
            HUD.CloseAllPopups();
            Session.Leave(false);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}

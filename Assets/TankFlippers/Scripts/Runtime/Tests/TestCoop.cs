using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Two to four players: host and guests, the same sums everywhere, somebody quits.</summary>
    public static partial class TestBot
    {
        /// <summary>Sweeps a player-sized capsule from the shop floor through the back door into the back room.</summary>
        static string BackDoorCheck()
        {
            var root = World.I.root;
            var from = root.TransformPoint(new Vector3(4.5f, 0, -1.5f));
            var to = root.TransformPoint(new Vector3(4.5f, 0, -6.4f)); // through both walls, short of the delivery pad
            var dir = (to - from);
            float len = dir.magnitude;
            dir /= len;
            var p1 = from + Vector3.up * 0.35f;
            var p2 = from + Vector3.up * 1.45f;
            if (Physics.CapsuleCast(p1, p2, 0.3f, dir, out var hit, len, Layers.Solid, QueryTriggerInteraction.Ignore))
                return "BACKDOOR BLOCKED by " + hit.collider.name + " at " + root.InverseTransformPoint(hit.point).ToString("0.00");
            return "BACKDOOR OPEN";
        }

        public static IEnumerator Host()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("players " + NetPlayer.All.Count);
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            // look at the other player
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("h01_host_sees_client");
            // ---- the van with two players: the host drives, the client rides along
            if (World.I.info.town)
            {
                yield return BoardVan();
                ulong cid = World.NoOne;
                foreach (var p in NetPlayer.All) if (!p.IsOwner) cid = p.OwnerClientId;
                float tw = 0;
                while (World.I.VanSeatOf(cid) < 1 && tw < 15f) { tw += Time.deltaTime; yield return null; }
                Log("van: host seat " + World.I.VanSeatOf(NetBoot.LocalId) + " client seat " + World.I.VanSeatOf(cid));
                In.FakeMove = new Vector2(0, 1f);
                yield return new WaitForSeconds(0.9f);
                In.FakeMove = new Vector2(-0.8f, 1f);
                yield return new WaitForSeconds(1.4f);
                In.FakeMove = new Vector2(0, -0.6f);
                yield return new WaitForSeconds(0.8f);
                In.FakeMove = Vector2.zero;
                yield return new WaitForSeconds(2.0f);
                Log("VAN host pos " + V2(VanDrive.I.Pos) + " yaw " + VanDrive.I.Yaw.ToString("F0") + " server " + V2(World.I.vanPos));
                yield return Boot.Shot("h01b_host_drives");
                tw = 0;
                while (World.I.VanSeatOf(cid) >= 0 && tw < 10f) { tw += Time.deltaTime; yield return null; }
                VanDrive.I.TestHopOut();
                yield return new WaitForSeconds(0.8f);
                Log("van: host out " + !VanDrive.Seated + ", seats free " + (World.I.vanSeat[0] == World.NoOne));
            }
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, -0.3f);
            PlayerTools.I.SetTool(ToolId.Brush);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 2.5f) * 0.4f - 0.2f,
                    jt.v.glassBottom + jt.v.spec.size.y * 0.45f, jt.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(6f);
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("h02_host_job");
            Log("host sums " + DirtSums());
            yield return new WaitForSeconds(8f);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        public static IEnumerator Join()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(float.Parse(Boot.Arg("joindelay", "6"), System.Globalization.CultureInfo.InvariantCulture));
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log("client joined, loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count);
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.2f);
            }
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("j01_client_sees_host");
            // ---- ride along in the van while the host drives
            if (World.I.info.town)
            {
                float tw = 0;
                while (World.I.vanSeat[0] == World.NoOne && tw < 15f) { tw += Time.deltaTime; yield return null; }
                yield return BoardVan();
                int seat = World.I.VanSeatOf(NetBoot.LocalId);
                Log("van: client seat " + seat + " (driver " + World.I.vanSeat[0] + ")");
                yield return new WaitForSeconds(4.6f);
                var vis = VanDrive.I.Pos;
                var srv = World.I.vanPos;
                float d = Vector3.Distance(vis, srv), dme = Vector3.Distance(PlayerController.I.transform.position, VanDrive.I.Pos);
                Log("VAN client sees " + V2(vis) + " yaw " + VanDrive.I.Yaw.ToString("F0") + " server " + V2(srv) + " | gap "
                    + d.ToString("F2") + " m, me to van " + dme.ToString("F2") + " m");
                Log(seat >= 1 && d < 0.6f && dme < 2.5f ? "VAN SYNC OK" : "VAN SYNC FAIL");
                yield return Boot.Shot("j01b_client_rides");
                VanDrive.I.TestHopOut();
                yield return new WaitForSeconds(1.0f);
                Log("van: client out " + !VanDrive.Seated);
            }
            // wait for the host to drive to the job
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 30) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            Log("client at job loc " + (World.I != null ? World.I.locId : -1) + " tanks " + (World.I != null ? World.I.tanks.Count : 0));
            var jt = World.I != null ? FirstTank() : null;
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, 0.35f);
            PlayerTools.I.SetTool(ToolId.Sponge);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                var tgt = jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 4) * 0.3f + 0.3f,
                    jt.v.glassBottom + jt.v.spec.size.y * 0.55f, jt.v.spec.size.z * 0.5f));
                PlayerController.I.LookAtPoint(tgt);
                yield return null;
            }
            In.FakeLMB = false;
            yield return new WaitForSeconds(6f);
            yield return Boot.Shot("j02_client_job");
            Log("client sums " + DirtSums());
            yield return new WaitForSeconds(10f);
            Application.Quit();
        }

        /// <summary>LAN host that drives to a job and quits mid-job (Tools/hostquit.sh, with -tf_test joinquit).</summary>
        public static IEnumerator HostQuit()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 2 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("players " + NetPlayer.All.Count);
            yield return new WaitForSeconds(2f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(6f);
            Log("host at job " + World.I.locId + ", quitting mid-job");
            Session.Leave(false);
            yield return new WaitForSeconds(4f);
            Application.Quit();
        }

        /// <summary>LAN client: joins, follows the host to the job, and must land on the title screen with a message
        /// when the host quits. Prints HOSTQUIT OK / FAIL.</summary>
        public static IEnumerator JoinQuit()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(float.Parse(Boot.Arg("joindelay", "6"), System.Globalization.CultureInfo.InvariantCulture));
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log("client joined, loc " + (World.I != null ? World.I.locId : -1));
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 30) { t += Time.deltaTime; yield return null; }
            Log("client at job " + (World.I != null ? World.I.locId : -1) + ", waiting for the host to leave");
            t = 0;
            while (World.I != null && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("x01_host_left");
            bool inWorld = World.I != null || NetPlayer.Local != null || HUD.I != null;
            string screen = Menus.ScreenName, msg = Menus.ErrorText;
            Log("after host quit: world " + inWorld + " screen " + screen + " message '" + msg + "' after " + t.ToString("0.0") + " s");
            Log(!inWorld && screen == "Error" && !string.IsNullOrEmpty(msg) && t < 30 ? "HOSTQUIT OK" : "HOSTQUIT FAIL");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static void FaceHost()
        {
            foreach (var p in NetPlayer.All) if (p.OwnerClientId == 0 && !p.IsOwner)
                PlayerController.I.LookAtPoint(p.transform.position + Vector3.up * 1.5f);
        }

        static string Roster()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var p in NetPlayer.All) sb.Append(p.PlayerName).Append('#').Append(p.CharId).Append(' ');
            return sb.ToString();
        }

        static void LookAtCrew()
        {
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) { c += p.transform.position; n++; }
            if (n > 0) PlayerController.I.LookAtPoint(c / n + Vector3.up * 1.1f);
        }

        /// <summary>4-player LAN host: gags in the shop, drives to a job, scrapes, waits for a late joiner and a rejoin.</summary>
        public static IEnumerator Mp4Host()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(9);
            Session.Host(9, true);
            yield return WaitGame();
            float t = 0;
            while (NetPlayer.All.Count < 3 && t < 45) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            Log("shop players " + NetPlayer.All.Count + ": " + Roster());
            var home = PlayerController.I.transform.position;
            PlayerController.I.Teleport(home + Vector3.back * 2.6f, 0, 0);
            yield return new WaitForSeconds(2.5f);
            // a client that is still building the town waits far below it
            for (t = 0; t < 20 && NetPlayer.All.Exists(q => Mathf.Abs(q.transform.position.y - home.y) > 0.3f); t += Time.deltaTime)
                yield return null;
            LookAtCrew();
            yield return new WaitForSeconds(0.6f);
            foreach (var q in NetPlayer.All)
                Log("crew " + q.PlayerName + " feet at y " + q.transform.position.y.ToString("0.00") + " emote " + q.emote);
            yield return Boot.Shot("m01_shop_crew");
            PlayerController.I.Teleport(home, 180, 0);
            yield return new WaitForSeconds(0.3f);
            // gags: shove the nearest, hose the other, high-five
            NetPlayer near = null, far = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner)
            {
                if (near == null
                    || Vector3.Distance(p.transform.position,
                        NetPlayer.Local.transform.position) < Vector3.Distance(near.transform.position, NetPlayer.Local.transform.position))
                {
                    far = near ?? far;
                    near = p;
                }
                else far = p;
            }
            if (near != null)
            {
                ulong id = near.OwnerClientId;
                PlayerController.I.LookAtPoint(near.transform.position + Vector3.up);
                Cmd(w => w.B(TF.Cmd.Shove).U(id).F(1));
            }
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("m02_shove");
            if (far != null) { ulong id = far.OwnerClientId; Cmd(w => w.B(TF.Cmd.Spray).U(id).F(1.6f)); }
            if (near != null) { ulong id = near.OwnerClientId; Cmd(w => w.B(TF.Cmd.HighFive).U(id)); }
            yield return new WaitForSeconds(1.5f);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            var jt = FirstTank();
            if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, -0.3f);
            PlayerTools.I.SetTool(ToolId.Brush);
            In.FakeLMB = true;
            for (float k = 0; k < 3f; k += Time.deltaTime)
            {
                if (jt == null) break;
                PlayerController.I.LookAtPoint(
                    jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 2.5f) * 0.4f - 0.2f,
                        jt.v.glassBottom + jt.v.spec.size.y * 0.45f, jt.v.spec.size.z * 0.5f)));
                yield return null;
            }
            In.FakeLMB = false;
            t = 0;
            while (NetPlayer.All.Count < 4 && t < 40) { t += Time.deltaTime; yield return null; }
            Log("late join: players " + NetPlayer.All.Count + ": " + Roster());
            // B leaves and rejoins; wait until we are 4 again after a drop
            t = 0;
            bool dropped = false;
            while (t < 40)
            {
                t += Time.deltaTime;
                if (NetPlayer.All.Count < 4) dropped = true;
                if (dropped && NetPlayer.All.Count == 4 && t > 12) break;
                yield return null;
            }
            Log("after rejoin: dropped " + dropped + " players " + NetPlayer.All.Count + ": " + Roster());
            HUD.CloseAllPopups();
            if (jt != null) yield return FaceTank(jt, 3.4f, 0.0f, 0f);
            yield return new WaitForSeconds(5f);
            HUD.CloseAllPopups();
            LookAtCrew();
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("m03_job_crew");
            yield return new WaitForSeconds(4f);
            Log("FINAL sums " + DirtSums());
            yield return new WaitForSeconds(12f);
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>4-player LAN client. -tf_role a: sponges at the job. b: leaves at the job and rejoins. c: joins late,
        /// mid-job.</summary>
        public static IEnumerator Mp4Client()
        {
            string role = Boot.Arg("role", "a");
            Options.Name = role == "a" ? "Cleo" : role == "b" ? "Bob" : "Lateo";
            Options.Char = role == "a" ? 8 : role == "b" ? 11 : 9;
            yield return new WaitForSeconds(role == "a" ? 6f : role == "b" ? 7.5f : 36f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            Log(role + " joined: loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count + " players "
                + NetPlayer.All.Count);
            if (role == "c") Log("c late-join sums " + DirtSums());
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            FaceHost();
            NetPlayer.Local.emote = role == "a" ? 1 : 2;
            float t = 0;
            while (World.I != null && World.I.locId == 0 && t < 40) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(2.5f);
            HUD.CloseAllPopups();
            if (role == "a")
            {
                var jt = FirstTank();
                if (jt != null) yield return FaceTank(jt, 1.0f, 0.0f, 0.35f);
                PlayerTools.I.SetTool(ToolId.Sponge);
                In.FakeLMB = true;
                for (float k = 0; k < 3f; k += Time.deltaTime)
                {
                    if (jt == null) break;
                    PlayerController.I.LookAtPoint(
                        jt.v.transform.TransformPoint(new Vector3(Mathf.Sin(k * 4) * 0.3f + 0.3f,
                            jt.v.glassBottom + jt.v.spec.size.y * 0.55f, jt.v.spec.size.z * 0.5f)));
                    yield return null;
                }
                In.FakeLMB = false;
            }
            if (role == "b")
            {
                yield return new WaitForSeconds(2f);
                Log("b leaving");
                Session.Leave(false);
                yield return new WaitForSeconds(5f);
                Session.Join("127.0.0.1");
                yield return WaitGame(30);
                yield return new WaitForSeconds(2f);
                HUD.CloseAllPopups();
                Log("b rejoined: loc " + World.I.locId + " tanks " + World.I.tanks.Count + " fish " + World.I.fish.Count + " players "
                    + NetPlayer.All.Count);
            }
            // line up in front of the job tank, face the host and show off
            var tank = World.I != null ? FirstTank() : null;
            if (tank != null) yield return FaceTank(tank, 1.3f, 0.0f, role == "a" ? 0f : role == "b" ? -0.75f : 0.75f);
            // keep reporting until the host quits
            for (int i = 0; i < 40 && World.I != null && NetGame.I != null; i++)
            {
                FaceHost();
                NetPlayer.Local.emote = role == "a" ? 1 : role == "b" ? 2 : 7;
                yield return new WaitForSeconds(2f);
                if (World.I != null) Log(role + " sums " + DirtSums());
            }
            Application.Quit();
        }

        static string DirtSums()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in DirtSurface.Registry) if (kv.Value != null && kv.Value.layered)
                sb.Append(kv.Key).Append('=').Append(kv.Value.Checksum()).Append(' ');
            return sb.ToString();
        }

            // ================================================================== night jobs
        static int HotOnMe()
        {
            int n = 0;
            foreach (var f in World.I.fish.Values) if (f.hot && (f.c == FC.Pocket || f.c == FC.Net) && (ulong)f.cid == NetBoot.LocalId) n++;
            return n;
        }

        static IEnumerator BoardBoat(int i)
        {
            var w = World.I;
            var bp = w.night.boatPos[i];
            var dock = w.root.TransformPoint(w.info.dock.center);
            var stand = new Vector3(dock.x, dock.y + w.info.dock.extents.y + 0.02f, bp.z);
            yield return LookFrom(stand, bp);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.Boat).I(i));
            for (int k = 0; k < 20 && !NightView.Driving; k++) yield return new WaitForSeconds(0.1f);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Room decoration (-tf_test room): what the shop starts with, hanging things up by hand, where nothing may hang, playing with
    /// them, taking them down, selling, save and load, the phone. -tf_what gallery = every piece and picture on the walls.</summary>
    public static partial class TestBot
    {
        /// <summary>All pieces, where and how they hang. loose = only which one somebody holds, not where (that's up to each PC).</summary>
        static string RoomState(bool loose = false)
        {
            var l = new List<string>();
            foreach (var p in World.I.props.Values)
                if (loose && RoomItems.Is(p.def.model) && p.holder != World.NoOne) l.Add(p.def.model + " " + p.count + " held by " + p.holder);
                else if (RoomItems.Is(p.def.model))
                    l.Add(p.def.model + " " + p.count + " " + World.I.root.InverseTransformPoint(p.T.position).ToString("0.00") + " "
                        + Mathf.RoundToInt(p.T.eulerAngles.y) + " " + Mathf.RoundToInt(p.T.eulerAngles.z)
                        + " " + p.T.localScale.x.ToString("0.00"));
            l.Sort();
            return string.Join("\n", l);
        }

        public static IEnumerator RoomTest()
        {
            string what = Boot.Arg("what") ?? "";
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            var w = World.I;
            int bad = 0;
            ulong me = NetPlayer.Local.OwnerClientId;
            void Ok(string t, bool ok)
            {
                Log(t + (ok ? "  OK" : "  FAIL"));
                if (!ok) bad++;
            }
            Vector3 W(float x, float y, float z) => World.I.root.TransformPoint(new Vector3(x, y, z));
            int Up(PM m) => World.I.props.Values.Count(p => p.def.model == m && RoomItems.IsUp(p));
            // (the newest one: the shop has some of its own)
            PropRt Piece(PM m) => World.I.props.Values.Where(p => p.def.model == m).OrderBy(p => p.id).LastOrDefault();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.money = 9000;
            Meta.I.xp = Meta.LevelXp[12];
            Meta.I.freshLevel = 12;
            Meta.I.fresh.Clear();
            w.S_Meta();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            if (what == "gallery")
            {
                yield return RoomGallery();
                yield return RoomDone(0);
                yield break;
            }

            // ---- what hangs there from the first day
            int up = w.props.Values.Count(RoomItems.IsUp);
            Ok("starts with " + up + " of " + RoomItems.Starter.Length + " pieces, charm " + RoomItems.Charm(w),
                up == RoomItems.Starter.Length);
            foreach (var s in RoomItems.Starter) if (Up(s.m) == 0) Log("  missing: " + s.m);
            yield return LookFrom(W(3.0f, 0, 2.6f), W(-3.5f, 1.7f, -5f));
            yield return Boot.Shot("rm00_back");
            yield return LookFrom(W(1.6f, 0, -0.8f), W(-7f, 1.7f, -1.4f));
            yield return Boot.Shot("rm01_left");
            yield return LookFrom(W(-2.5f, 0, -1.6f), W(7f, 1.6f, -1.2f));
            yield return Boot.Shot("rm02_right");
            yield return LookFrom(W(-0.5f, 0, -3.4f), W(0.2f, 1.7f, 5f));
            yield return Boot.Shot("rm03_front");
            yield return LookFrom(W(5.9f, 0, -5.8f), W(-4f, 1.4f, -8f));
            yield return Boot.Shot("rm04_store");
            yield return LookFrom(W(-3.6f, 0, -8.2f), W(3.4f, 1.5f, -6.6f));
            yield return Boot.Shot("rm05_store");

            // ---- by hand: order, open, look, press
            IEnumerator Hang(PM m, Vector3 from, Vector3 at, string shot, bool expect = true, int tilt = 0)
            {
                var p = HoldNew(m);
                yield return LookFrom(from, at);
                yield return new WaitForSeconds(0.2f);
                for (int i = 0; i < tilt; i++) yield return Tap(Key.R);
                if (shot != null) yield return Boot.Shot(shot);
                string pr = PlayerTools.I.prompt;
                int n = Up(m), id = p.id;
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return new WaitForSeconds(0.9f);
                bool hung = Up(m) == n + 1;
                Ok(m + ": '" + pr + "' at " + PlayerTools.I.roomAt.ToString("0.00") + " -> " + (hung ? "up" : "stays in the hand"),
                    hung == expect);
                if (!hung && w.props.TryGetValue(id, out var left)) w.S_RemoveProp(left);
                yield return null;
            }
            yield return Hang(PM.A_Mona, W(4.2f, 0, -1.2f), W(7f, 1.9f, -1.6f), "rm10_ghost", true, 2);
            yield return LookFrom(W(4.4f, 0, -1.0f), W(7f, 1.75f, -1.2f));
            yield return Boot.Shot("rm11_mona");
            yield return Hang(PM.QArcade, W(-3.4f, 0, -1.6f), W(-6.6f, 0f, -1.2f), "rm12_ghost");
            yield return Hang(PM.QMirrorBall, W(-1.2f, 0, -2.6f), W(-1.4f, 3.4f, -1.2f), "rm13_ghost");
            yield return Hang(PM.R_Persian, W(1.6f, 0, 0.4f), W(1.6f, 0f, -2.2f), "rm14_ghost");
            yield return Hang(PM.QGlobe, W(2.4f, 0, 0.2f), W(3.6f, 0f, -1.4f), "rm15_ghost");
            // where nothing may hang
            yield return Hang(PM.A_Pearl, W(-2.5f, 0, 2.2f), W(-4.2f, 1.6f, 5f), "rm16_window", false);
            yield return Hang(PM.A_Pearl, W(0, 0, 2.2f), W(0f, 1.6f, 5f), null, false);
            yield return Hang(PM.A_Pearl, W(4.2f, 0, -1.2f), W(7f, 1.9f, -1.6f), "rm17_taken", false);
            yield return Hang(PM.QGlobe, W(2.4f, 0, 0.2f), W(3.6f, 0f, -1.4f), null, false);
            yield return Hang(PM.QAnchor, W(0, 0, 1.0f), W(0, 0, 3.6f), "rm18_door", false);
            string shelf = w.ShelfBlock(PM.ShelfTall, W(-6.8f, 0, -1.2f), 90);
            Ok("a shelf where the arcade stands: '" + shelf + "'", shelf != null);

            // ---- play with them
            int charm = RoomItems.Charm(w);
            foreach (var (m, from, off) in new[] { (PM.QArcade, new Vector3(-5.0f, 0, -1.2f), new Vector3(0, 1.3f, 0)),
                (PM.QGlobe, new Vector3(3.4f, 0, 0.2f), new Vector3(0, 0.8f, 0)), (PM.QBass, new Vector3(5.6f, 0, -3.0f), Vector3.zero) })
            {
                var p = Piece(m);
                yield return LookFrom(W(from.x, 0, from.z), p.T.TransformPoint(off));
                yield return new WaitForSeconds(0.3f);
                string pr = PlayerTools.I.prompt + " / " + PlayerTools.I.prompt2;
                var part = p.T.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == "Part");
                var q = part != null ? part.transform.localRotation : Quaternion.identity;
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.55f);
                yield return Boot.Shot("rm2_" + m);
                float moved = part != null ? Quaternion.Angle(q, part.transform.localRotation) : 99f;
                Ok(m + " '" + pr + "', its part turned " + moved.ToString("0"), pr.Contains("[E]") && moved > 3f);
            }

            // ---- the lights go out, the ball turns
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1.2f);
            yield return LookFrom(W(4.4f, 0, 2.0f), W(-3.5f, 1.8f, -3f));
            yield return Boot.Shot("rm30_disco");
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1.0f);

            // ---- down again with [Hold F], small in the hands, and sold
            var mona = Piece(PM.A_Mona);
            yield return LookFrom(W(4.8f, 0, -1.6f), mona.T.position);
            yield return new WaitForSeconds(0.3f);
            string p2 = PlayerTools.I.prompt2;
            In.FakeHold = Key.F;
            yield return new WaitForSeconds(1.0f);
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.3f);
            var held = w.HeldBy(me);
            Ok("down ('" + p2 + "'): holding " + held?.def.name + " at scale " + held?.T.localScale.x.ToString("0.00"),
                held != null && held.def.model == PM.A_Mona && held.count == 0 && held.T.localScale.x < 0.7f && Up(PM.A_Mona) == 0);
            yield return LookFrom(W(1.5f, 0, -1.0f), W(-0.2f, 1.2f, -5f));
            yield return Boot.Shot("rm31_carry");
            int cash = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.SellBin).I(0));
            yield return new WaitForSeconds(0.5f);
            Ok("sold for " + (Meta.I.money - cash), Meta.I.money - cash == 450);
            HoldNew(PM.A_Barnaby);
            Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.SellBin).I(0));
            yield return new WaitForSeconds(0.4f);
            Ok("nobody sells Barnaby", w.HeldBy(me) != null);
            w.S_RemoveProp(w.HeldBy(me));

            // ---- order one: it comes in a package and is small when it's opened
            int cat = RoomItems.Get(PM.QWhale).id;
            Cmd(x => x.B(TF.Cmd.Buy).I(cat).I(1));
            yield return new WaitForSeconds(0.5f);
            var box = w.props.Values.FirstOrDefault(p => p.def.model == PM.Package && p.content == cat);
            Ok("a whale in a box", box != null);
            if (box != null)
            {
                int bid = box.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(bid));
                yield return LookFrom(W(2.6f, 0, -7.6f), W(4.2f, 0, -8.6f));
                Cmd(x => x.B(TF.Cmd.Open).I(bid).F(180));
                yield return new WaitForSeconds(0.9f);
                var whale = Piece(PM.QWhale);
                Ok("opened: scale " + whale?.T.localScale.x.ToString("0.00"),
                    whale != null && whale.count == 0 && whale.T.localScale.x < 0.3f);
                yield return Boot.Shot("rm32_whale");
                int wid = whale.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(wid));
                yield return new WaitForSeconds(0.3f);
                yield return LookFrom(W(2.2f, 0, -3.4f), W(1.9f, 3.4f, -1.9f));
                yield return new WaitForSeconds(0.3f);
                In.FakeLMBFrame = Time.frameCount + 1;
                yield return new WaitForSeconds(1.2f);
                Ok("the whale hangs", Up(PM.QWhale) == 1);
                yield return LookFrom(W(5.2f, 0, 3.6f), W(-0.5f, 1.9f, -2.4f));
                yield return Boot.Shot("rm33_shop");
            }
            Ok("charm " + charm + " -> " + RoomItems.Charm(w)
                + ", customers " + Mathf.RoundToInt(RoomItems.Pull(RoomItems.Charm(w)) * 100) + "% sooner",
                RoomItems.Charm(w) > charm);

            // ---- nobody walks into it, and people find their way
            NavGrid.Invalidate();

            // ---- the phone
            Phone.Open();
            for (int i = 0; i < RoomItems.Pages.Length; i++)
            {
                Phone.I.TestDecoration(i);
                yield return new WaitForSeconds(1.0f);
                yield return Boot.Shot("rm4" + i + "_phone");
            }
            Phone.I.GoPublic(7);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("rm48_shop");
            Phone.I.Close();

            // ---- save, load: everything where it was, and the first pictures don't come twice
            string s0 = RoomState();
            Session.Leave(true);
            yield return new WaitForSeconds(1.2f);
            Session.Host(5, false);
            yield return WaitGame();
            w = World.I;
            string s1 = RoomState();
            if (s0 != s1) Log("before\n" + s0 + "\nafter\n" + s1);
            Ok("save and load " + s0.Length + " chars", s0 == s1 && s0.Length > 400);
            yield return LookFrom(W(5.2f, 0, 3.6f), W(-1.5f, 1.6f, -3.4f));
            yield return Boot.Shot("rm50_loaded");
            yield return RoomDone(bad);
        }

        // ------------------------------------------------------------------ two players (TF_MODE=room Tools/lan.sh)
        static uint RoomSum()
        {
            uint h = 17;
            string s = RoomState(true);
            Debug.Log("room state\n" + s);
            foreach (char c in s) h = h * 31 + c;
            return h;
        }

        /// <summary>The guest hangs up a picture, takes the clock down and lets the bass sing; the host only watches.</summary>
        public static IEnumerator RoomHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            w.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            Meta.I.xp = 9000;
            w.S_Meta();
            w.Flush();
            Vector3 W(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            for (float t = 0; NetPlayer.All.Count < 2 && t < 40f; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            NetPlayer cp = null;
            foreach (var p in NetPlayer.All) if (!p.IsOwner) cp = p;
            w.S_SpawnProp(RoomItems.Get(PM.A_Mona).id, cp.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 0,
                cp.OwnerClientId);
            w.Flush();
            PropRt Of(PM m) => w.props.Values.FirstOrDefault(p => p.def.model == m);
            yield return LookFrom(W(2.0f, 0, 1.0f), W(7f, 1.6f, -1.8f));
            for (float t = 0; (Of(PM.A_Mona) == null || Of(PM.A_Mona).count != 1) && t < 25f; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("rh1_guest_hung_it");
            bool hung = Of(PM.A_Mona) != null && Of(PM.A_Mona).count == 1;
            var bass = Of(PM.QBass);
            var part = bass?.T.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == "Part");
            var still = part != null ? part.transform.localRotation : Quaternion.identity;
            yield return LookFrom(W(3.4f, 0, -1.8f), W(5.6f, 1.7f, -5f));
            float turned = 0;
            bool shot = false;
            for (float t = 0; t < 14f && (turned < 5f || Of(PM.QFishClock).count == 1); t += Time.deltaTime)
            {
                if (part != null) turned = Mathf.Max(turned, Quaternion.Angle(still, part.transform.localRotation));
                if (turned > 5f && !shot)
                {
                    shot = true;
                    yield return Boot.Shot("rh2_guest_plays");
                }
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("rh3_clock_down");
            bool down = Of(PM.QFishClock) != null && Of(PM.QFishClock).count == 0;
            Log("host: Mona up " + hung + ", the bass turned " + turned.ToString("0") + ", clock down " + down
                + (hung && turned > 5f && down ? "  ROOMHOST OK" : "  ROOMHOST FAIL"));
            Log("sums " + RoomSum() + " charm " + RoomItems.Charm(w));
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator RoomJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var w = World.I;
            Vector3 W(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            PropRt Of(PM m) => w.props.Values.FirstOrDefault(p => p.def.model == m);
            int up = w.props.Values.Count(RoomItems.IsUp);
            for (float t = 0; Of(PM.A_Mona) == null && t < 15f; t += Time.deltaTime) yield return null;
            yield return LookFrom(W(4.2f, 0, -1.0f), W(7f, 1.9f, -1.5f));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("rj1_ghost");
            string pr = PlayerTools.I.prompt;
            In.FakeLMBFrame = Time.frameCount + 1;
            for (float t = 0; Of(PM.A_Mona).count != 1 && t < 5f; t += Time.deltaTime) yield return null;
            bool hung = Of(PM.A_Mona).count == 1;
            yield return new WaitForSeconds(3.5f);
            // the bass, then the clock
            yield return LookFrom(W(5.6f, 0, -3.0f), Of(PM.QBass).T.position);
            yield return new WaitForSeconds(0.4f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(3f);
            yield return LookFrom(W(0.1f, 0, -3.4f), Of(PM.QFishClock).T.position);
            yield return new WaitForSeconds(0.3f);
            In.FakeHold = Key.F;
            yield return new WaitForSeconds(1.0f);
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.6f);
            var held = w.HeldBy(NetPlayer.Local.OwnerClientId);
            bool down = held != null && held.def.model == PM.QFishClock && held.count == 0;
            yield return Boot.Shot("rj2_clock_in_hand");
            Log("client: " + up + " pieces when it came in, '" + pr + "' Mona up " + hung + ", clock in hand " + down
                + (up >= RoomItems.Starter.Length && hung && down ? "  ROOMJOIN OK" : "  ROOMJOIN FAIL"));
            Log("sums " + RoomSum() + " charm " + RoomItems.Charm(w));
            yield return new WaitForSeconds(3f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static IEnumerator RoomDone(int bad)
        {
            Log(bad == 0 ? "ROOM OK" : "ROOM FAIL (" + bad + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.4f);
            Application.Quit();
        }

        /// <summary>Every piece in full size on the shop's walls, floor and ceiling, page by page, and small in the hands.</summary>
        static IEnumerator RoomGallery()
        {
            var w = World.I;
            foreach (var p in w.props.Values.ToList()) if (RoomItems.Is(p.def.model)) w.S_RemoveProp(p);
            foreach (var t in w.tanks.Values.ToList()) t.v.gameObject.SetActive(false);
            Vector3 W(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            for (int page = 0; page < 6; page++)
            {
                var l = RoomItems.All.Where(r => r.page == page).ToList();
                int per = page <= 1 ? 8 : page == 2 ? 8 : page == 3 ? 6 : page == 4 ? 5 : 3;
                for (int k = 0; k * per < l.Count; k++)
                {
                    var made = new List<PropRt>();
                    for (int i = 0; i < per && k * per + i < l.Count; i++)
                    {
                        var r = l[k * per + i];
                        Vector3 at;
                        float yaw = 0;
                        if (r.mount == Mount.Wall) at = new Vector3(-4.6f + 1.5f * (i % 4), i < 4 ? 2.55f : 1.15f, -4.998f);
                        else if (r.mount == Mount.Ceiling) at = new Vector3(-5f + 3.1f * i, 3.4f, -2.6f);
                        else if (r.mount == Mount.Rug) at = new Vector3(-4.6f + 3f * (i % 3), 0, i < 3 ? -3.9f : -1.7f);
                        else at = new Vector3(-5.6f + 1.6f * i, 0, -4.0f);
                        made.Add(w.S_SpawnProp(r.id, w.root.TransformPoint(at), w.root.rotation * Quaternion.Euler(0, yaw, 0), false, -1,
                            -1, 0, 0, -1, 1));
                    }
                    yield return new WaitForSeconds(0.7f);
                    yield return LookFrom(page == 4 ? W(-1.6f, 0, 1.6f) : W(-2.4f, 0, page == 5 ? 2.2f : 0.2f),
                        page == 4 ? W(-1.6f, 0, -2.6f)
                        : page == 5 ? W(-2.2f, 2.3f, -2.6f) : W(-2.4f, 1.75f, -5f));
                    HUD.CloseAllPopups();
                    yield return Boot.Shot("rg" + page + "_" + k);
                    foreach (var p in made) w.S_RemoveProp(p);
                }
            }
            // small, in the hands
            foreach (var m in new[] { PM.A_Watch, PM.QSurf, PM.R_Koi, PM.QNeptune, PM.QWhale, PM.QFishClock })
            {
                var p = HoldNew(m);
                yield return LookFrom(W(-1f, 0, 1f), W(-1f, 1.1f, 5f));
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("rh_" + m);
                w.S_RemoveProp(p);
            }
        }
    }
}

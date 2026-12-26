using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The zoo's golf carts: load both decks, drive the lane to the house, unload; two players in one cart; and a job in every
    /// house.</summary>
    public static partial class TestBot
    {
        static IEnumerator AtZoo(int slot, bool lan, JobOffer j)
        {
            Session.Delete(slot);
            Session.Host(slot, lan);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            World.I.TestHoldNpc = true;
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3.0f);
            for (float t = 0; !World.I.ShowReady && t < 20f; t += Time.deltaTime) yield return null;
            HUD.CloseAllPopups();
        }

        /// <summary>Steers the cart you sit in to a spot of the grounds (root space), with the keys a player has.</summary>
        static IEnumerator DriveTo(Vector3 to, float within, float timeout, bool fast, bool stop)
        {
            var cd = CartDrive.I;
            int cart = cd.Seat / 2;
            var rt = World.I.root;
            In.FakeHold = fast ? Key.LeftShift : Key.None;
            for (float t = 0; t < timeout; t += Time.deltaTime)
            {
                var d = rt.TransformPoint(to) - cd.Pos(cart);
                d.y = 0;
                if (d.magnitude < within) break;
                float off = Mathf.DeltaAngle(cd.Yaw(cart), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                In.FakeMove = new Vector2(Mathf.Clamp(off / 18f, -1f, 1f), Mathf.Abs(off) > 50f ? 0.35f : 1f);
                yield return null;
            }
            In.FakeMove = Vector2.zero;
            In.FakeHold = Key.None;
            if (!stop) yield break;
            In.FakeHold = Key.Space;
            for (float t = 0; t < 3f && Mathf.Abs(cd.Speed(cart)) > 0.05f; t += Time.deltaTime) yield return null;
            In.FakeHold = Key.None;
        }

        /// <summary>Takes a thing in hand, walks up to a cart and puts it on the deck it looks at (0 lower, 1 upper).</summary>
        static IEnumerator OnCart(PropRt p, int cart, int deck, string shot)
        {
            var cd = CartDrive.I;
            Cmd(w => w.B(TF.Cmd.Hold).I(p.id));
            yield return new WaitForSeconds(0.4f);
            var body = cd.Deck(cart);
            yield return LookFrom(body.TransformPoint(new Vector3(-1.2f, 0, -1.0f)) + Vector3.up * 0.05f,
                body.TransformPoint(new Vector3(0.2f, deck == 0 ? CartArt.Low : CartArt.High, -1.0f)));
            yield return new WaitForSeconds(0.3f);
            string pr = PlayerTools.I.prompt;
            if (shot != null) yield return Boot.Shot(shot);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.4f);
            Log("cart  " + p.def.name + ": '" + pr + "' -> spot " + p.cart);
        }

        public static IEnumerator Cart()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            yield return AtZoo(5, false, TerraJobs.Make(17, new System.Random(9), 13));
            var w = World.I;
            var cd = CartDrive.I;
            bool ok = true;
            void Check(string text, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + text);
                if (!good) ok = false;
            }
            Vector3 W(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            Check("carts at the gate: " + (cd != null ? cd.Count : 0), cd != null && cd.Count == 4);
            if (cd == null) { yield return Finish("CART FAIL"); yield break; }
            var home = w.root.InverseTransformPoint(cd.Pos(0));
            yield return Aerial(W(home.x + 6f, 3.2f, home.z - 4f), W(home.x, 0.6f, home.z + 3f), "ct01_row");
            Houses(Check);
            // ---- loading
            var carrier = FindProp(p => p.def.id == ItemDB.Carrier);
            var bucket = w.S_SpawnProp(ItemDB.Bucket, W(home.x + 3f, 0.2f, home.z), Quaternion.identity);
            var box = w.S_SpawnProp(ItemDB.Package, W(home.x + 3f, 0.2f, home.z + 1f), Quaternion.identity, false, -1, -1, 0, 0,
                ItemDB.ByModel(PM.TAloe).id, 1);
            w.Flush();
            yield return new WaitForSeconds(0.3f);
            yield return OnCart(carrier, 0, 0, "ct02_load_lower");
            yield return OnCart(box, 0, 1, "ct03_load_upper");
            yield return OnCart(bucket, 0, 1, null);
            Check("on the lower deck " + carrier.cart + ", on the upper one " + box.cart + " and " + bucket.cart,
                carrier.cart >= 0 && !CartArt.Upper(carrier.cart) && box.cart >= 0 && CartArt.Upper(box.cart) && bucket.cart >= 0
                    && w.CartLoad(0) == 3);
            // ---- getting in with [E]
            yield return LookFrom(cd.Deck(0).TransformPoint(new Vector3(-1.2f, 0, 0.5f)) + Vector3.up * 0.05f,
                cd.Deck(0).TransformPoint(new Vector3(0, 0.9f, 0.2f)));
            yield return new WaitForSeconds(0.3f);
            string pr = PlayerTools.I.prompt;
            yield return Boot.Shot("ct04_get_in");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.6f);
            Check("'" + pr + "' -> seat " + cd.Seat, cd.Seat == 0);
            if (cd.Seat != 0) { yield return Finish("CART FAIL"); yield break; }
            // ---- the drive: out of the row, through the cart gate, down the lane, along the plaza to the house
            CartDrive.LastHit = "";
            float t0 = Time.time;
            float side = Mathf.Sign(home.x);
            var door = w.info.homes[LocInfo.HomeOf(Meta.I.job)].door;
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 97f), 2.2f, 15f, false, false);
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 84f), 2f, 12f, false, false);
            yield return Boot.Shot("ct05_through_the_gate");
            bool through = w.root.InverseTransformPoint(cd.Pos(0)).z < 87f;
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 50f), 3f, 14f, true, false);
            yield return Boot.Shot("ct06_down_the_lane");
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 22f), 3f, 14f, true, false);
            yield return DriveTo(new Vector3(side * 26f, 0, 15.2f), 2.6f, 12f, false, false);
            yield return DriveTo(new Vector3(0, 0, 15.2f), 3f, 14f, true, false);
            yield return Boot.Shot("ct07_plaza");
            yield return DriveTo(door + new Vector3(-0.6f, 0, 4.4f), 1.8f, 16f, false, true);
            var at = w.root.InverseTransformPoint(cd.Pos(0));
            Check("through the gate " + through + ", at the " + w.info.homes[LocInfo.HomeOf(Meta.I.job)].name + " after "
                + (Time.time - t0).ToString("0") + " s: "
                + at.ToString("0.0") + ", ran into: '" + CartDrive.LastHit + "'", through && (at - door).magnitude < 8f);
            Check("still on board: " + w.CartLoad(0), w.CartLoad(0) == 3);
            yield return Boot.Shot("ct08_at_the_house");
            // ---- carts stay outside
            yield return DriveTo(door + new Vector3(0, 0, -4f), 1.5f, 5f, false, true);
            at = w.root.InverseTransformPoint(cd.Pos(0));
            Check("the house keeps it out: z " + at.z.ToString("0.0") + " ('" + CartDrive.LastHit + "')", at.z > door.z - 2.2f);
            // ---- out, and take something off the deck
            yield return Tap(Key.F);
            yield return new WaitForSeconds(0.6f);
            Check("got out", cd.Seat < 0 && !PlayerController.CamOverride);
            var body = cd.Deck(0);
            yield return LookFrom(body.TransformPoint(new Vector3(1.8f, 0, -1.5f)) + Vector3.up * 0.05f,
                box.T.position + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.4f);
            pr = PlayerTools.I.prompt;
            yield return Boot.Shot("ct09_unload");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(0.5f);
            var held = w.HeldBy(NetPlayer.Local.OwnerClientId);
            Check("'" + pr + "' -> in hand: " + (held != null ? held.def.name : "nothing") + ", left on the cart " + w.CartLoad(0),
                held != null && w.CartLoad(0) == 2);
            // ---- something thrown lands on the deck?
            if (held != null)
            {
                yield return LookFrom(body.TransformPoint(new Vector3(0, 0, -4.2f)) + Vector3.up * 0.05f,
                    body.TransformPoint(new Vector3(0, 1.75f, -1.0f)));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Throw).I(held.id).V(held.T.position)
                    .V(PlayerController.Cam.transform.forward * 5.5f + Vector3.up * 1.6f));
                yield return new WaitForSeconds(2f);
                Log("cart  thrown at the deck: spot " + held.cart + " (" + w.CartLoad(0) + " on board)");
            }
            yield return Finish(ok ? "CART OK" : "CART FAIL");
        }

        // ------------------------------------------------------------------ two players
        static string CartSum()
        {
            var w = World.I;
            string s = "";
            for (int i = 0; i < w.carts.Count; i++)
            {
                var p = w.root.InverseTransformPoint(CartDrive.I.Pos(i));
                s += " " + i + ":" + Mathf.RoundToInt(p.x * 2f) + "," + Mathf.RoundToInt(p.z * 2f) + "/" + w.CartLoad(i);
            }
            int show = w.tanks.Values.Count(t => t.show), fish = w.fish.Count, props = w.props.Count;
            return "carts" + s + " tanks " + w.tanks.Count + " show " + show + " fish " + fish + " props " + props;
        }

        public static IEnumerator CartHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            yield return AtZoo(8, true, TerraJobs.MakeViv(17, new System.Random(4), 13));
            var w = World.I;
            var cd = CartDrive.I;
            var carrier = FindProp(p => p.def.id == ItemDB.Carrier);
            yield return OnCart(carrier, 1, 0, null);
            Log("host: loaded " + (carrier.cart >= 0));
            for (float t = 0; NetPlayer.All.Count < 2 && t < 40f; t += Time.deltaTime) yield return null;
            // the guest has gone through the snapshot; now wait until they sit beside me
            yield return new WaitForSeconds(3f);
            cd.RequestSeat(1);
            for (float t = 0; w.carts[1].seat[1] == World.NoOne && t < 25f; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            bool both = cd.Seat == 2 && w.carts[1].seat[1] != World.NoOne;
            yield return Boot.Shot("cth1_both_in");
            var home = w.root.InverseTransformPoint(cd.Pos(1));
            float side = Mathf.Sign(home.x);
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 97f), 2.2f, 15f, false, false);
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 84f), 2f, 12f, false, false);
            yield return DriveTo(new Vector3(side * Locations.CartGateX, 0, 56f), 2.5f, 15f, true, true);
            var at = w.root.InverseTransformPoint(cd.Pos(1));
            yield return new WaitForSeconds(4f);
            Log("host: both in " + both + ", at " + at.ToString("0.0")
                + (both && at.z < 68f && w.CartLoad(1) == 1 ? "  CARTHOST OK" : "  CARTHOST FAIL"));
            Log("sums " + CartSum());
            yield return new WaitForSeconds(5f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator CartJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(14f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            HUD.CloseAllPopups();
            var w = World.I;
            for (float t = 0; (CartDrive.I == null || CartDrive.I.Count < 4) && t < 10f; t += Time.deltaTime) yield return null;
            var cd = CartDrive.I;
            int load = w.CartLoad(1);
            yield return LookFrom(cd.Pos(1) + Vector3.right * 2.4f, cd.Pos(1) + Vector3.up * 0.8f);
            for (float t = 0; w.carts[1].seat[0] == World.NoOne && t < 20f; t += Time.deltaTime) yield return null;
            yield return LookFrom(cd.Deck(1).TransformPoint(new Vector3(1.2f, 0, 0.4f)) + Vector3.up * 0.05f,
                cd.Deck(1).TransformPoint(new Vector3(0, 0.8f, 0.2f)));
            yield return new WaitForSeconds(0.3f);
            string pr = PlayerTools.I.prompt;
            yield return Boot.Shot("ctj1_host_at_the_wheel");
            cd.RequestSeat(1);
            for (float t = 0; cd.Seat < 0 && t < 6f; t += Time.deltaTime) yield return null;
            int seat = cd.Seat;
            var from = cd.Pos(1);
            float far = 0, gap = 0;
            bool shot = false;
            for (float t = 0; t < 26f; t += Time.deltaTime)
            {
                far = Mathf.Max(far, (cd.Pos(1) - from).magnitude);
                gap = Mathf.Max(gap, (NetPlayer.Local.transform.position - cd.SeatWorld(3)).magnitude);
                if (far > 14f && !shot) { shot = true; yield return Boot.Shot("ctj2_riding_along"); }
                if (far > 30f && Mathf.Abs(cd.Speed(1)) < 0.05f) break;
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            Log("client: on the cart when it came in " + load + ", '" + pr + "' seat " + seat + ", rode " + far.ToString("0")
                + " m, farthest from the seat "
                + gap.ToString("0.00") + (load == 1 && seat == 3 && far > 25f && gap < 1f ? "  CARTJOIN OK" : "  CARTJOIN FAIL"));
            Log("sums " + CartSum());
            yield return new WaitForSeconds(2f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}

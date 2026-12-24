using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Tests for the shop's own furniture and looks.</summary>
    public static partial class TestBot
    {
        static IEnumerator Tap(Key k)
        {
            In.FakeKey = k;
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>Buys the shelf's flat pack into your hands and puts it up (server commands).</summary>
        static IEnumerator PutShelf(PM box, Vector3 local, float yaw)
        {
            var w = World.I;
            yield return LookFrom(w.root.TransformPoint(local + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 1.6f)),
                w.root.TransformPoint(local + Vector3.up * 0.5f));
            var d = ItemDB.ByModel(box);
            w.S_SpawnProp(d.id, NetPlayer.Local.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, d.id, 1,
                NetPlayer.Local.OwnerClientId);
            int id = w.HeldBy(NetPlayer.Local.OwnerClientId).id;
            string why = w.ShelfBlock(Shelves.ShelfOf(box), w.root.TransformPoint(local), yaw);
            Cmd(x => x.B(TF.Cmd.SetShelf).I(id).V(w.root.TransformPoint(local)).F(yaw));
            yield return new WaitForSeconds(0.2f);
            if (why != null || w.HeldBy(NetPlayer.Local.OwnerClientId) != null)
                Log("put up " + box + ": refused (" + why + ")  SHELF FAIL");
        }

        static PropRt HoldNew(PM m, int units = 0)
        {
            var w = World.I;
            ulong me = NetPlayer.Local.OwnerClientId;
            var d = ItemDB.ByModel(m);
            return w.S_SpawnProp(d.id, NetPlayer.Local.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, units,
                me);
        }

        static IEnumerator Stock(PropRt shelf, PM m, int spot, int units = 0)
        {
            var p = HoldNew(m, units);
            int id = p.id, code = Shelves.CodeBase + shelf.id;
            var at = Shelves.SpotOf(World.I, shelf, spot).pos;
            Cmd(x => x.B(TF.Cmd.Shelve).I(id).I(code).V(at));
            yield return null;
        }

        static string ShelfState()
        {
            var w = World.I;
            var l = new List<string>();
            foreach (var p in w.props.Values)
                if (Shelves.IsShelf(p.def.model))
                    l.Add(p.def.model + "#" + p.content + "@" + w.root.InverseTransformPoint(p.T.position).ToString("0.00"));
                else if (Workshop.ShelfSlotOf(p) >= Shelves.First)
                    l.Add(p.def.model + "=" + Workshop.ShelfSlotOf(p) + "x" + p.count + "@"
                        + w.root.InverseTransformPoint(p.T.position).ToString("0.00"));
            l.Sort(System.StringComparer.Ordinal);
            return string.Join(" ", l);
        }

        /// <summary>Shelves and fish care (-tf_test care): Barnaby's present, ghost, put up, stock with [E], every tray, customers,
        /// top up, use a piece on a tank, refuse / pack away, save and load.</summary>
        public static IEnumerator CareTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            int bad = 0;
            ulong me = NetPlayer.Local.OwnerClientId;
            void Ok(string what, bool ok)
            {
                Log(what + (ok ? "  OK" : "  FAIL"));
                if (!ok) bad++;
            }
            Vector3 W(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
            PropRt Find(PM m) => w.props.Values.FirstOrDefault(p => p.def.model == m);
            yield return LookFrom(W(5.6f, 0, 3.6f), W(-4f, 0.6f, -1f));
            yield return Boot.Shot("ca00_shop");

            // ---- the present
            Meta.I.tutorialDone = true;
            Meta.I.xp = Meta.LevelXp[7];
            Meta.I.money = 5000;
            Meta.I.gifts = 1;
            w.S_Meta();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            var box = Find(PM.ShelfBoxSmall);
            var tin = Find(PM.CareFlakes);
            Ok("present: box " + (box != null) + ", tray " + (tin != null ? tin.count + " tins" : "none"),
                box != null && tin != null && tin.count == 6);
            if (box == null || tin == null) { Application.Quit(); yield break; }
            yield return LookFrom(W(4.4f, 0, -5.6f), (box.T.position + tin.T.position) * 0.5f + Vector3.up * 0.1f);
            yield return Boot.Shot("ca01_present");

            // ---- the ghost and [LMB], exactly as a player does it
            int bid = box.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(bid));
            yield return new WaitForSeconds(0.2f);
            yield return LookFrom(W(-4.2f, 0, -1f), W(-6.7f, 0.0f, -1f));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("ca02_ghost");
            In.FakeLMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(0.32f);
            yield return Boot.Shot("ca03_pop");
            yield return new WaitForSeconds(1.0f);
            var small = Find(PM.ShelfSmall);
            Ok("put up by hand: "
                + (small != null
                    ? root.InverseTransformPoint(small.T.position).ToString("0.00") + " yaw " + small.T.eulerAngles.y.ToString("0")
                    : "nothing"), small != null && Find(PM.ShelfBoxSmall) == null
                        && Mathf.Abs(root.InverseTransformPoint(small.T.position).x + 6.8f) < 0.03f);
            if (small == null) { Application.Quit(); yield break; }

            // ---- stock it with [E]
            int tinId = tin.id;
            Cmd(x => x.B(TF.Cmd.Hold).I(tinId));
            yield return new WaitForSeconds(0.2f);
            yield return LookFrom(W(-5.3f, 0, -1f), small.T.TransformPoint(new Vector3(0.1f, 0.6f, -0.1f)));
            yield return new WaitForSeconds(0.4f);
            string pr = PlayerTools.I.prompt;
            yield return Boot.Shot("ca04_stock");
            yield return Tap(Key.E);
            Ok("stocked with E ('" + pr + "'): slot " + Workshop.ShelfSlotOf(tin),
                Workshop.ShelfSlotOf(tin) >= Shelves.First && tin.holder == World.NoOne);

            // ---- more shelves, every article
            yield return PutShelf(PM.ShelfBoxTall, new Vector3(-6.81f, 0, -3.2f), 90);
            yield return PutShelf(PM.ShelfBoxFish, new Vector3(-2.6f, 0, 0.5f), 0);
            yield return new WaitForSeconds(0.9f);
            var tall = Find(PM.ShelfTall);
            var fishS = Find(PM.ShelfFish);
            Ok("three shelves, numbers " + small.content + " " + tall?.content + " " + fishS?.content,
                tall != null && fishS != null && small.content != tall.content && tall.content != fishS.content);
            if (tall == null || fishS == null) { Application.Quit(); yield break; }
            var kinds = new List<PM>();
            for (var m = PM.CareFlakes; m <= PM.CareVitamins; m++) kinds.Add(m);
            yield return LookFrom(W(-4.7f, 0, -1.2f), W(-6.7f, 0.6f, -1.2f));
            for (int i = 1; i < 6; i++) yield return Stock(small, kinds[i], i);
            for (int i = 0; i < 8; i++) yield return Stock(tall, kinds[(6 + i) % 15], i);
            for (int i = 0; i < 6; i++) yield return Stock(fishS, kinds[(14 + i * 4) % 15], i, i == 1 ? 3 : i == 4 ? 1 : 0);
            yield return new WaitForSeconds(4.5f); // (the toasts go)
            int onS = Shelves.Used(w, small), onT = Shelves.Used(w, tall), onF = Shelves.Used(w, fishS);
            Ok("stocked " + onS + "/6 " + onT + "/8 " + onF + "/6", onS == 6 && onT == 8 && onF == 6);
            yield return LookFrom(small.T.TransformPoint(new Vector3(0.15f, 0, 1.35f)), small.T.TransformPoint(new Vector3(0, 0.45f, 0)));
            yield return Boot.Shot("ca05_small");
            yield return LookFrom(tall.T.TransformPoint(new Vector3(0.1f, 0, 1.5f)), tall.T.TransformPoint(new Vector3(0, 0.95f, 0)));
            yield return Boot.Shot("ca06_tall");
            yield return LookFrom(fishS.T.TransformPoint(new Vector3(-0.3f, 0, 1.7f)), fishS.T.TransformPoint(new Vector3(0, 0.85f, 0)));
            yield return Boot.Shot("ca07_fish");
            yield return LookFrom(W(4.8f, 0, 3.4f), W(-4f, 0.5f, -1.2f));
            yield return Boot.Shot("ca08_shop");
            yield return LookFrom(fishS.T.TransformPoint(new Vector3(0.9f, 0, -1.6f)), fishS.T.TransformPoint(new Vector3(0, 0.8f, 0)));
            yield return Boot.Shot("ca09_back");

            yield return LookFrom(small.T.TransformPoint(new Vector3(-0.1f, 0, 0.75f)), small.T.TransformPoint(new Vector3(0, 0.72f, 0)));
            yield return Boot.Shot("ca05b_close");
            yield return LookFrom(tall.T.TransformPoint(new Vector3(0.05f, 0, 0.8f)), tall.T.TransformPoint(new Vector3(0, 1.1f, 0)));
            yield return Boot.Shot("ca06b_close");
            {
                var th = HoldNew(PM.CareGummies);
                yield return LookFrom(W(-3f, 0, -2.2f), W(-6.8f, 0.7f, -1.8f));
                yield return new WaitForSeconds(0.4f);
                yield return Boot.Shot("ca06c_held");
                w.S_RemoveProp(th);
            }

            // ---- places where no shelf goes
            string B(PM m, float x, float z, float yaw) => w.ShelfBlock(m, W(x, 0, z), yaw) ?? "free";
            string b1 = B(PM.ShelfSmall, 0, 4.2f, 180), b2 = B(PM.ShelfSmall, 4.5f, -7.2f, 0), b3 = B(PM.ShelfTall, -6.81f, -3.2f, 90),
                b4 = B(PM.ShelfSmall, -4.5f, -4.3f, 0), b5 = B(PM.ShelfSmall, 0, 9, 0), b6 = B(PM.ShelfSmall, 1f, 0.5f, 0);
            Ok("blocked: door '" + b1 + "', pad '" + b2 + "', shelf '" + b3 + "', tank '" + b4 + "', street '" + b5 + "'; middle '" + b6
                + "'", b1 != "free" && b2 != "free" && b3 != "free" && b4 != "free" && b5 != "free" && b6 == "free");
            // a full shelf stays put, a held box can't be put into a wall
            int sid = small.id;
            Cmd(x => x.B(TF.Cmd.PackShelf).I(sid));
            yield return new WaitForSeconds(0.2f);
            Ok("a stocked shelf can't be packed", w.props.ContainsKey(sid));

            // ---- top up
            var part = Workshop.OnShelf(w, Shelves.SlotNo(fishS, 1));
            int had = part.count;
            int before = w.props.Count;
            yield return LookFrom(fishS.T.TransformPoint(new Vector3(0, 0, 1.3f)), part.T.position);
            var more = HoldNew(part.def.model, 2);
            int mid = more.id, code = Shelves.CodeBase + fishS.id;
            var pat = part.T.position;
            Cmd(x => x.B(TF.Cmd.Shelve).I(mid).I(code).V(pat));
            yield return new WaitForSeconds(0.2f);
            Ok("top up " + had + " -> " + part.count + ", tray in hand gone " + !w.props.ContainsKey(mid),
                part.count == had + 2 && !w.props.ContainsKey(mid) && w.props.Count == before);

            // ---- a piece for your own fish
            var tank = FirstTank();
            foreach (var f in w.fish.Values) if (f.cid == tank.id) f.a.sick = 0.5f;
            tank.murk = 0.5f;
            yield return FaceTank(tank, 1.1f, 0f);
            var food = HoldNew(PM.CareShrimp);
            yield return new WaitForSeconds(0.4f);
            pr = PlayerTools.I.prompt;
            yield return Tap(Key.E);
            float sick = w.fish.Values.Where(f => f.cid == tank.id && f.c == FC.Tank).Max(f => f.a.sick);
            Ok("'" + pr + "': " + food.count + " left, sickest fish " + sick.ToString("0.00") + ", feeding "
                + (Feeding.At(tank.id) != null), food.count == 5 && sick < 0.1f && Feeding.At(tank.id) != null);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("ca10_feed");
            w.S_RemoveProp(food);
            var bac = HoldNew(PM.CareBacteria);
            yield return new WaitForSeconds(0.3f);
            yield return Tap(Key.E);
            Ok("bacteria: murk 0.50 -> " + tank.murk.ToString("0.00") + ", " + bac.count + " left", tank.murk < 0.05f && bac.count == 5);
            w.S_RemoveProp(bac);
            HUD.CloseAllPopups();

            // ---- customers
            World.TestShelfShoppers = true;
            int cash = Meta.I.money, units = w.props.Values.Where(p => p.def.cat == ItemCat.Care).Sum(p => p.count);
            string say = "";
            yield return LookFrom(W(3.4f, 0, 1.2f), W(-4.6f, 0.9f, -1f));
            w.ShopperNow();
            Time.timeScale = 3f;
            bool shot = false;
            for (float t = 0; t < 100 && Meta.I.money <= cash; t += Time.deltaTime)
            {
                var n = w.npcs.Values.FirstOrDefault(q => q.kind == 1);
                if (n != null && !shot
                    && (new Vector3(n.transform.position.x, 0, n.transform.position.z) - W(-4.5f, 0, -1f)).magnitude < 3.2f)
                {
                    shot = true;
                    Time.timeScale = 1f;
                    yield return Boot.Shot("ca11_shopper");
                    Time.timeScale = 3f;
                }
                if (t % 30 > 29.9f) w.ShopperNow();
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("ca12_sold");
            int now = w.props.Values.Where(p => p.def.cat == ItemCat.Care).Sum(p => p.count);
            Ok("customer: money " + cash + " -> " + Meta.I.money + ", pieces " + units + " -> " + now + say,
                Meta.I.money > cash && now < units);
            cash = Meta.I.money;
            units = now;
            w.NewDay(true);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("ca13_report");
            HUD.CloseAllPopups();
            now = w.props.Values.Where(p => p.def.cat == ItemCat.Care).Sum(p => p.count);
            Ok("overnight: money " + cash + " -> " + Meta.I.money + ", pieces " + units + " -> " + now, Meta.I.money > cash && now < units);

            // ---- pack one away, the box is in your hands
            foreach (var p in w.props.Values.ToList()) if (Shelves.HostOf(w, p) == fishS) w.S_RemoveProp(p);
            yield return LookFrom(fishS.T.TransformPoint(new Vector3(0, 0, 1.4f)), fishS.T.TransformPoint(new Vector3(0, 0.7f, -0.1f)));
            yield return new WaitForSeconds(0.3f);
            pr = PlayerTools.I.prompt2;
            yield return Boot.Shot("ca14_empty");
            int fid = fishS.id;
            Cmd(x => x.B(TF.Cmd.PackShelf).I(fid));
            yield return new WaitForSeconds(0.5f);
            var held = w.HeldBy(me);
            Ok("packed ('" + pr + "'): holding " + held?.def.name,
                held != null && held.def.model == PM.ShelfBoxFish && !w.props.ContainsKey(fid));
            yield return Boot.Shot("ca15_boxed");
            yield return Tap(Key.G);
            yield return new WaitForSeconds(0.8f);

            // ---- phone
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.TestMart(6);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("ca16_care");
            Phone.I.TestMart(5);
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("ca17_setup");
            Phone.I.Close();

            // ---- save, load
            string s0 = ShelfState();
            Session.Leave(true);
            yield return new WaitForSeconds(1.2f);
            Session.Host(5, false);
            yield return WaitGame();
            w = World.I;
            root = w.root;
            string s1 = ShelfState();
            if (s0 != s1) Log("before " + s0 + "\nafter  " + s1);
            Ok("save and load " + s0.Length + " chars", s0 == s1 && s0.Length > 100);
            yield return LookFrom(root.TransformPoint(new Vector3(1.5f, 0, 1.5f)), root.TransformPoint(new Vector3(-6f, 0.7f, -1.8f)));
            yield return Boot.Shot("ca18_loaded");
            Log(bad == 0 ? "CARE OK" : "CARE FAIL (" + bad + ")");
            World.TestShelfShoppers = false;
            Session.Leave(false);
            yield return new WaitForSeconds(0.4f);
            Application.Quit();
        }

        /// <summary>Wallpapers and floors (-tf_test looks): the catalogue in the phone, every wall and floor in the room, repainted
        /// while you stand in it, level lock, money, save and load.</summary>
        public static IEnumerator LooksTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            int bad = 0;
            void Ok(string what, bool ok)
            {
                Log(what + (ok ? "  OK" : "  FAIL"));
                if (!ok) bad++;
            }
            Vector3 W(float x, float y, float z) => World.I.root.TransformPoint(new Vector3(x, y, z));
            IEnumerator Buy(int part, int idx)
            {
                Cmd(x => x.B(TF.Cmd.Look).B((byte)part).B((byte)idx));
                yield return new WaitForSeconds(0.12f);
            }
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.money = 100;
            Meta.I.xp = 0;
            w.S_Meta();
            yield return new WaitForSeconds(0.3f);
            yield return Buy(0, 3);
            bool locked = Meta.I.look[0] == 0;
            yield return Buy(0, 2);
            bool poor = Meta.I.look[0] == 0 && Meta.I.money == 100;
            yield return Buy(0, 1);
            Ok("level lock " + locked + ", too expensive " + poor + ", bought for " + (100 - Meta.I.money),
                locked && poor && Meta.I.look[0] == 1 && Meta.I.money == 20);
            Meta.I.money = 50000;
            Meta.I.xp = Meta.LevelXp[8];
            w.S_Meta();
            yield return new WaitForSeconds(0.3f);
            HUD.CloseAllPopups();
            int from = 0, to = 99;
            int.TryParse(Boot.Arg("from") ?? "0", out from);
            int.TryParse(Boot.Arg("to") ?? "99", out to);
            for (int i = from; i < 12 && i <= to; i++)
            {
                yield return LookFrom(W(5.9f, 0, 3.7f), W(-3.5f, 1.05f, -3.6f));
                if (i > 0 || Meta.I.look[0] != 0) { yield return Buy(0, i); }
                if (i < ShopLooks.All[1].Length) yield return Buy(1, i);
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot("lk_s" + i.ToString("00"));
                yield return LookFrom(W(-3.2f, 0, 1.6f), W(-6.9f, 1.2f, 0.2f));
                yield return Boot.Shot("lk_t" + i.ToString("00"));
            }
            for (int i = from; i < 8 && i <= to; i++)
            {
                yield return LookFrom(W(5.9f, 0, -5.9f), W(-3f, 0.8f, -9.4f));
                yield return Buy(2, i);
                yield return Buy(3, i);
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot("lk_b" + i.ToString("00"));
            }
            if (from == 0)
            {
                Phone.Open();
                yield return new WaitForSeconds(0.3f);
                for (int p = 0; p < 4; p++)
                {
                    Phone.I.TestMart(7, p);
                    yield return new WaitForSeconds(0.9f);
                    yield return Boot.Shot("lk_p" + p);
                }
                Phone.I.Close();
            }
            string S() => string.Join(",", Meta.I.look) + "|" + string.Join(",", Meta.I.lookOwned);
            int cash = Meta.I.money;
            yield return Buy(0, 1);
            Ok("putting up something you own is free", Meta.I.money == cash && Meta.I.look[0] == 1);
            string s0 = S();
            Session.Leave(true);
            yield return new WaitForSeconds(1.2f);
            Session.Host(9, false);
            yield return WaitGame();
            Ok("save and load " + s0 + " = " + S(), s0 == S());
            yield return LookFrom(W(5.9f, 0, 3.7f), W(-3.5f, 1.05f, -3.6f));
            yield return Boot.Shot("lk_z_loaded");
            Log(bad == 0 ? "LOOKS OK" : "LOOKS FAIL (" + bad + ")");
            Session.Leave(false);
            yield return new WaitForSeconds(0.4f);
            Application.Quit();
        }
    }
}

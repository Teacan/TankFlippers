using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Dream tanks and twists (-tf_test wish; -tf_what board | style | runaways | vip | flood | rush picks one).</summary>
    public static partial class TestBot
    {
        static bool wishBad;
        /// <summary>Bytes that version TF-1.0.25 added at the end of the Meta (colours, rewards, the special).</summary>
        const int NewTail = 4 + 256 + 4 + 4 + 4;

        static void WishCheck(string name, bool ok, string more = "")
        {
            if (!ok) wishBad = true;
            Log(name + (ok ? " OK " : " FAIL ") + more);
        }

        public static IEnumerator WishTest()
        {
            wishBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[5];
            World.I.S_Meta();
            yield return new WaitForSeconds(0.3f);
            string what = Boot.Arg("what", "all");
            if (what == "all" || what == "board") yield return WishBoard();
            if (what == "all" || what == "style") yield return WishStyle();
            if (what == "all" || what == "runaways") yield return WishRunaways();
            if (what == "all" || what == "vip") yield return WishVip();
            if (what == "all" || what == "flood") yield return WishFlood();
            if (what == "all" || what == "rush") yield return WishRush();
            yield return Finish(wishBad ? "WISH FAIL" : "WISH OK");
        }

        static IEnumerator WishBoard()
        {
            int offers = 0, wishes = 0, twists = 0, wrong = 0;
            var seen = new HashSet<int>();
            for (int d = 0; d < 60; d++)
            {
                Jobs.GenerateBoard(Meta.I, new System.Random(d * 17 + 3));
                foreach (var j in Meta.I.board)
                {
                    offers++;
                    if (j.wish > 0) { wishes++; if (!Wishes.CanWish(j)) wrong++; seen.Add(100 + j.wish); }
                    if (j.twist != Twist.None) { twists++; if (!Wishes.Can(j, j.twist)) wrong++; seen.Add((int)j.twist); }
                }
            }
            WishCheck("BOARD", wishes > 50 && twists > offers / 6 && twists < offers / 2 && wrong == 0 && seen.Count >= 10,
                offers + " offers, " + wishes + " wishes, " + twists + " twists, kinds seen " + seen.Count + ", misplaced " + wrong);
            // the save keeps them, and one from before (nothing at its end) still loads
            Meta.I.board[0].wish = 4;
            Meta.I.board[0].twist = Twist.Flood;
            var w = new W();
            Meta.I.Write(w);
            var bytes = w.ToArray();
            var back = new Meta();
            back.Read(new R(bytes));
            var cut = new byte[bytes.Length - (2 + Meta.I.board.Count * 2 + 2 + 4 + 1 + 4 + 4 + 4 + 4 + NewTail)];
            System.Array.Copy(bytes, cut, cut.Length);
            var old = new Meta();
            old.Read(new R(cut));
            WishCheck("SAVE", back.board[0].wish == 4 && back.board[0].twist == Twist.Flood && old.board.Count == back.board.Count
                && old.board[0].wish == 0 && old.vip == -1 && old.decorated == Meta.I.decorated);
            Jobs.GenerateBoard(Meta.I, new System.Random(1));
            Meta.I.board.Clear();
            var a = WishJob(4, true);
            Wishes.Wish(a, 4);
            Wishes.Turn(a, Twist.Rush);
            var b = WishJob(1, false);
            Wishes.Turn(b, Twist.Vip);
            Meta.I.board.Add(a);
            Meta.I.board.Add(b);
            World.I.S_Meta();
            Phone.Open();
            yield return new WaitForSeconds(0.4f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.7f);
            yield return Boot.Shot("wi01_board");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>A plain cleaning job (deco: with decorations to add), without anything special yet.</summary>
        static JobOffer WishJob(int loc, bool deco)
        {
            for (int s = 1; s < 400; s++)
            {
                var j = Jobs.Make(loc, new System.Random(s), 5);
                if (j.Has(Task.Rearrange) == deco && j.Has(Task.Return) && (j.tasks & Scapes.JobBit) == 0) return j;
            }
            return Jobs.Make(loc, new System.Random(1), 5);
        }

        static IEnumerator WishGo(JobOffer j)
        {
            if (World.I.locId != 0)
            {
                Cmd(w => w.B(TF.Cmd.Abandon));
                for (float t = 0; t < 15f && World.I.locId != 0; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.8f);
            }
            Meta.I.board.Insert(0, j);
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.2f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            for (float t = 0; t < 15f && World.I.locId != j.loc; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.9f);
            HUD.CloseAllPopups();
        }

        /// <summary>Puts a piece onto the bed of a tank at a spot given in halves of its width and depth.</summary>
        static IEnumerator WishPut(PropRt p, TankRt t, float x, float z)
        {
            int id = p.id;
            var s = t.v.spec.size;
            var lp = new Vector3(x * s.x * 0.5f, 0, z * s.z * 0.5f);
            lp.y = t.v.BedY(lp.x, lp.z);
            var at = t.v.LocalToWorld(lp);
            Cmd(w => w.B(TF.Cmd.Hold).I(id));
            yield return new WaitForSeconds(0.12f);
            Cmd(w => w.B(TF.Cmd.Place).I(id).V(at).Q(t.v.transform.rotation).I(t.id));
            yield return new WaitForSeconds(0.12f);
        }

        static IEnumerator WishStyle()
        {
            var w = World.I;
            var j = WishJob(4, true);
            Wishes.Wish(j, 4); // pirates
            yield return WishGo(j);
            yield return new WaitForSeconds(0.6f);
            WishCheck("EMPTY", Meta.I.style < 0.01f && Meta.I.styleHint == Wishes.Hint.First, Meta.I.style + " " + Meta.I.styleHint);
            var boxes = new List<PropRt>();
            foreach (var p in w.props.Values) if (p.def.model == PM.Package) boxes.Add(p);
            var before = new HashSet<int>(w.props.Keys);
            var t = JobTanks()[0];
            yield return FaceTank(t, 1.0f, 0f);
            foreach (var bx in boxes)
            {
                int id = bx.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(id));
                yield return new WaitForSeconds(0.12f);
                Cmd(x => x.B(TF.Cmd.Open).I(id).F(0));
                yield return new WaitForSeconds(0.15f);
            }
            var fit = new List<PropRt>();
            PropRt odd = null;
            foreach (var p in w.props.Values)
                if (!before.Contains(p.id) && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                {
                    if (Wishes.Fits(p.def, j.wish)) fit.Add(p); else odd = p;
                }
            WishCheck("ORDER", fit.Count == j.decorWanted && odd != null, boxes.Count + " boxes, " + fit.Count + " that fit of " + j.decorWanted);
            // the lazy way: all in one corner
            for (int i = 0; i < fit.Count; i++) yield return WishPut(fit[i], t, -0.5f + i * 0.02f, 0.1f);
            yield return new WaitForSeconds(0.7f);
            float heap = Meta.I.style;
            var heapHint = Meta.I.styleHint;
            yield return Boot.Shot("wi02_heap");
            // the good way: tall ones at the back, spread over the width
            fit.Sort((a, b) => b.v.mf.sharedMesh.bounds.size.y.CompareTo(a.v.mf.sharedMesh.bounds.size.y));
            for (int i = 0; i < fit.Count; i++)
            {
                float x = fit.Count < 2 ? 0 : Mathf.Lerp(-0.8f, 0.8f, (i * 2 % fit.Count + (i * 2 >= fit.Count && fit.Count % 2 == 0 ? 1 : 0)) / (fit.Count - 1f));
                yield return WishPut(fit[i], t, x, Mathf.Lerp(-0.35f, 0.55f, i / Mathf.Max(1f, fit.Count - 1f)));
            }
            yield return new WaitForSeconds(0.7f);
            float good = Meta.I.style;
            yield return Boot.Shot("wi03_dream");
            yield return WishPut(odd, t, 0.1f, 0.75f);
            yield return new WaitForSeconds(0.7f);
            float mixed = Meta.I.style;
            WishCheck("STYLE", good > 0.85f && heap < good - 0.2f && mixed < good - 0.03f,
                "heap " + heap.ToString("F2") + " (" + heapHint + "), good " + good.ToString("F2") + ", with a wrong one " + mixed.ToString("F2") + " ("
                    + Meta.I.styleHint + ")");
            int money = Meta.I.money;
            w.FinishJob();
            WishCheck("TIP", w.lastReport.Contains("Pirate Cove, style"), "+" + (Meta.I.money - money) + " | " + w.lastReport.Replace("\n", " / "));
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("wi04_report");
            HUD.CloseAllPopups();
        }

        static IEnumerator WishRunaways()
        {
            var w = World.I;
            var j = WishJob(3, false);
            Wishes.Turn(j, Twist.Runaways);
            yield return WishGo(j);
            var loose = new List<FishRt>();
            foreach (var f in w.fish.Values) if (f.c == FC.Floor) loose.Add(f);
            var t = JobTanks()[0];
            yield return FaceTank(t, 2.6f, -0.5f);
            yield return Boot.Shot("wi05_runaways");
            int alive = loose.Count;
            // (a slow crew: twenty seconds later they still live)
            yield return new WaitForSeconds(4f);
            int still = loose.FindAll(f => f.a.state != FishState.Dead).Count;
            foreach (var f in loose)
            {
                var at = f.v.transform.position;
                yield return LookFrom(new Vector3(at.x, t.v.transform.position.y + 0.02f, at.z) + (t.v.transform.forward * 0.9f), at);
                var o = PlayerController.Cam.transform;
                Cmd(x => x.B(TF.Cmd.NetSwing).V(o.position).V(o.forward).I(-1).V(f.v.transform.position));
                yield return new WaitForSeconds(0.3f);
                if (f.c == FC.Net) w.S_MoveFish(f, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, new System.Random(f.a.uid)));
                else Log("not caught: " + f.a.sp.name + " in " + f.c);
            }
            yield return new WaitForSeconds(0.7f);
            WishCheck("RUNAWAYS", alive >= 2 && still == alive && Meta.I.twist > 0.99f,
                alive + " on the floor, " + still + " alive later, saved " + Mathf.RoundToInt(Meta.I.twist * 100) + "%");
            // terrarium animals do the same on four legs
            JobOffer land = null;
            for (int s = 1; s < 60 && land == null; s++)
            {
                var o = TerraJobs.Make(3, new System.Random(s), 5);
                if (Wishes.Can(o, Twist.Runaways) && !o.Viv) land = o;
            }
            Wishes.Turn(land, Twist.Runaways);
            yield return WishGo(land);
            int crit = 0;
            foreach (var f in w.fish.Values) if (f.c == FC.Floor && f.a.sp.critter != null) crit++;
            yield return FaceTank(JobTanks()[0], 2.6f, -0.5f);
            yield return Boot.Shot("wi06_loose_animals");
            WishCheck("LOOSE ANIMALS", crit >= 2, crit + " on the floor");
        }

        static IEnumerator WishVip()
        {
            var w = World.I;
            var j = WishJob(3, false);
            Wishes.Turn(j, Twist.Vip);
            yield return WishGo(j);
            bool has = w.fish.TryGetValue(Meta.I.vip, out var f);
            WishCheck("VIP", has && f.c == FC.Tank && Meta.I.twist > 0.99f, has ? Wishes.VipName(j) + ", " + f.a.sp.name : "nobody");
            if (!has) yield break;
            var t = w.tanks[f.cid];
            yield return FaceTank(t, 0.75f, 0f);
            for (int i = 0; i < 40 && Mathf.Abs(f.a.pos.z) + (f.a.pos.z < 0 ? 1 : 0) > 0.6f; i++) yield return new WaitForSeconds(0.1f);
            yield return LookFrom(PlayerController.I.transform.position, f.v.transform.position);
            yield return Boot.Shot("wi07_vip");
            Vector3 floor = t.v.FrontPoint(0, 0.8f);
            floor.y = t.v.transform.position.y + 0.05f;
            w.S_MoveFish(f, FC.Floor, 0, w.root.InverseTransformPoint(floor));
            yield return LookFrom(floor + t.v.transform.forward * 0.55f + Vector3.down * 0.04f, floor);
            yield return Boot.Shot("wi07b_crown");
            yield return new WaitForSeconds(2.2f);
            float sad = Meta.I.twist;
            w.S_MoveFish(f, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, new System.Random(3)));
            yield return new WaitForSeconds(1.5f);
            WishCheck("MOOD", sad < 0.9f && sad > 0.6f && Mathf.Abs(Meta.I.twist - sad) < 0.05f, "after 3 s on the floor " + sad.ToString("F2"));
        }

        static IEnumerator WishFlood()
        {
            var w = World.I;
            var j = WishJob(2, false);
            Wishes.Turn(j, Twist.Flood);
            yield return WishGo(j);
            int n = w.puddles.Count;
            float litres = w.WetLitres();
            bool brown = true;
            foreach (var p in w.puddles.Values) if (!p.dirty) brown = false;
            yield return FaceTank(JobTanks()[0], 2.9f, -0.7f);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("wi08_flood");
            foreach (var p in new List<PuddleRt>(w.puddles.Values))
            {
                PlayerController.I.Teleport(w.root.TransformPoint(p.pos) + Vector3.up * 0.05f, 0, 40);
                yield return null;
                yield return null;
                for (int i = 0; i < 90 && w.puddles.ContainsKey(p.id); i++) Cmd(x => x.B(TF.Cmd.Mop).I(p.id).F(0.6f));
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(0.7f);
            WishCheck("FLOOD", n >= 4 && litres > 40 && brown && Meta.I.twist > 0.97f,
                n + " puddles, " + litres.ToString("F0") + " L, dry " + Mathf.RoundToInt(Meta.I.twist * 100) + "%");
        }

        static IEnumerator WishRush()
        {
            var j = WishJob(1, false);
            Wishes.Turn(j, Twist.Rush);
            yield return WishGo(j);
            float t = Wishes.RushTime(j);
            int a = Wishes.RushPay(j, 0), b = Wishes.RushPay(j, t * 0.6f), c = Wishes.RushPay(j, t);
            Meta.I.jobTime = t - 42;
            World.I.S_Meta();
            yield return FaceTank(JobTanks()[0], 1.2f, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("wi09_rush");
            WishCheck("RUSH", a > b && b > 0 && c == 0, "limit " + t + " s, bonus " + a + " / " + b + " / " + c + " of a job worth $" + j.pay);
            World.I.FinishJob();
            WishCheck("RUSH HALF", World.I.lastReport.Contains("half a job"));
            yield return new WaitForSeconds(1f);
        }

        // ------------------------------------------------------------------ two players (TF_MODE=wish Tools/lan.sh)
        static string WishSums(World w)
        {
            int dirty = 0, decor = 0;
            foreach (var p in w.puddles.Values) if (p.dirty) dirty++;
            foreach (var p in w.props.Values) if (p.tank >= 0 && p.def.cat == ItemCat.Decor) decor++;
            var m = Meta.I;
            return "wish " + (m.job != null ? m.job.wish + "/" + m.job.twist : "-") + " style " + m.style.ToString("F2") + " " + m.styleHint + " twist "
                + m.twist.ToString("F2") + " dirty " + dirty + " decor " + decor;
        }

        /// <summary>The host has a pirate job in a flooded house and only watches.</summary>
        public static IEnumerator WishHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[5];
            var j = WishJob(4, true);
            Wishes.Wish(j, 4);
            Wishes.Turn(j, Twist.Flood);
            yield return WishGo(j);
            var w = World.I;
            string first = WishSums(w);
            for (float t = 0; t < 50f && NetPlayer.All.Count < 2; t += Time.deltaTime) yield return null;
            yield return WaitFor(() => Meta.I.style > 0.05f && Meta.I.twist > 0.3f, 40f);
            yield return new WaitForSeconds(3f);
            Log("host before " + first);
            Log("host sums " + WishSums(w) + (Meta.I.style > 0.05f && Meta.I.twist > 0.3f ? "  WISHHOST OK" : "  WISHHOST FAIL"));
            yield return new WaitForSeconds(2f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>The guest joins late, sees the brown water and the client's wish, mops and puts a piece in.</summary>
        public static IEnumerator WishJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(14f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            var w = World.I;
            string first = WishSums(w);
            bool seen = Meta.I.job != null && Meta.I.job.wish == 4 && Meta.I.job.twist == Twist.Flood && first.IndexOf("dirty 0") < 0;
            foreach (var p in new List<PuddleRt>(w.puddles.Values))
            {
                PlayerController.I.Teleport(w.root.TransformPoint(p.pos) + Vector3.up * 0.05f, 0, 40);
                yield return new WaitForSeconds(0.25f);
                for (int i = 0; i < 50 && w.puddles.ContainsKey(p.id); i++)
                {
                    Cmd(x => x.B(TF.Cmd.Mop).I(p.id).F(0.6f));
                    yield return null;
                }
            }
            var tank = JobTanks()[0];
            yield return FaceTank(tank, 1f, 0f);
            var before = new HashSet<int>(w.props.Keys);
            foreach (var bx in new List<PropRt>(w.props.Values))
            {
                if (bx.def.model != PM.Package) continue;
                int id = bx.id;
                Cmd(x => x.B(TF.Cmd.Hold).I(id));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Open).I(id).F(0));
                yield return new WaitForSeconds(0.3f);
            }
            int n = 0;
            foreach (var p in new List<PropRt>(w.props.Values))
                if (!before.Contains(p.id) && Wishes.Fits(p.def, 4))
                {
                    yield return WishPut(p, tank, -0.7f + 0.7f * n++, -0.2f);
                    yield return new WaitForSeconds(0.3f);
                }
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("wj0_client");
            string s = "";
            for (float t = 0; NetGame.I != null && World.I != null && tank.v != null && t < 40f; t += 0.25f)
            {
                s = WishSums(w);
                yield return new WaitForSeconds(0.25f);
            }
            Log("client joined " + first);
            Log("client sums " + s + (seen && n > 0 ? "  WISHJOIN OK" : "  WISHJOIN FAIL"));
            Application.Quit();
        }
    }
}

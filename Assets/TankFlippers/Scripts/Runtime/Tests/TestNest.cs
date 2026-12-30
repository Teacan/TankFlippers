using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Terrarium families, the incubator and shy customers (-tf_test nest; -tf_what rules | eggs | shy | look | dex picks
    /// one).</summary>
    public static partial class TestBot
    {
        public static IEnumerator NestTest()
        {
            breedBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.closed = true;
            Meta.I.money = 5000;
            Meta.I.xp = Meta.LevelXp[5];
            World.I.S_Meta();
            yield return new WaitForSeconds(0.3f);
            HUD.CloseAllPopups();
            string what = Boot.Arg("what", "all");
            if (what == "all" || what == "rules") yield return NestRules();
            if (what == "all" || what == "eggs") yield return NestEggs();
            if (what == "all" || what == "shy") yield return NestShy();
            if (what == "all" || what == "look") yield return NestLook();
            if (what == "all" || what == "dex") yield return NestDex();
            yield return Finish(breedBad ? "NEST FAIL" : "NEST OK");
        }

        /// <summary>A furnished terrarium with these animals in it, warm and damp enough for all of them.</summary>
        static TankRt Burrow(Vector3 at, int hides, params string[] who)
        {
            var w = World.I;
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.TreeFern, 0, true), 1), at, 0, 0, 0, Water.Land, 5, 0, true);
            var things = new[] { PM.TCorkTunnel, PM.TSavannaGrass, PM.TJade };
            for (int i = 0; i < hides; i++)
            {
                var p = new Vector3(-0.4f + i * 0.4f, 0, -0.14f);
                p.y = t.v.BedY(p.x, p.z);
                w.S_SpawnProp(ItemDB.ByModel(things[i % 3]).id, t.v.LocalToWorld(p), t.v.transform.rotation, false, t.id);
            }
            for (int i = 0; i < who.Length; i++)
                w.S_SpawnFish(Sp(who[i]).id, FC.Tank, t.id, new Vector3(-0.3f + 0.17f * i, t.v.BedY(0, 0.1f), 0.12f), 0, false, false);
            Cosy(t);
            return t;
        }

        static void Cosy(TankRt t)
        {
            World.I.ClimateWant(t, out _, out _, out float t0, out float t1, out float h0, out float h1);
            t.temp = (t0 + t1) * 0.5f;
            t.hum = (h0 + h1) * 0.5f;
        }

        static void Clear(TankRt t)
        {
            var w = World.I;
            foreach (var f in FishIn(t)) w.S_RemoveFish(f);
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == t.id) w.S_RemoveProp(p);
            int id = t.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(id));
        }

        static PropRt NestIn(TankRt t) => FindProp(p => p.tank == t.id && p.def.model == PM.EggNest);

        static IEnumerator NestRules()
        {
            var w = World.I;
            int bad = 0;
            foreach (var h in Nests.Mixed) if (h.A == null || h.B == null || h.Kid == null || !h.Kid.bred || h.Kid.critter == null || Nests.Match(h.A, h.B) != h.Kid) bad++;
            var albino = Nests.Kin(Sp("Leopard Gecko"))[1];
            BreedCheck("MIXED", bad == 0 && Nests.Match(albino, Sp("Bearded Dragon")) == Sp("Leopard Dragon") && Nests.Match(Sp("Leopard Gecko"), Sp("Corn Snake")) == null
                && Nests.Match(Sp("Guppy"), Sp("Leopard Gecko")) == null && Nests.Wild(albino) == Sp("Leopard Gecko"), "bad " + bad + ", " + albino.name);
            // ---- up to four animals in one number, and an incubator in another
            int lost = 0;
            foreach (var s in FishDB.All)
            {
                if (s.critter == null) continue;
                int v = Nests.Pack(new[] { s.id, Sp("Leopard Dragon").id, s.id, Sp("Undecided Chameleon").id });
                if (Nests.Kid(v, 0) != s || Nests.Kid(v, 1) != Sp("Leopard Dragon") || Nests.Kid(v, 2) != s || Nests.Kid(v, 3) != Sp("Undecided Chameleon")) lost++;
            }
            var box = w.S_SpawnProp(ItemDB.Incubator, new Vector3(3f, 0.05f, 3f), Quaternion.identity, false, -1, -1, 0, 0, ItemDB.Incubator, 1);
            var fresh = Hatchery.Of(box);
            for (int i = 0; i <= 40; i++)
            {
                box.count = new Hatchery { n = 3, progress = 5, dial = 20f + i * 0.5f, hatched = i % 2 == 0 }.Count;
                var b = Hatchery.Of(box);
                if (b.n != 3 || b.progress != 5 || Mathf.Abs(b.dial - 20f - i * 0.5f) > 0.01f || b.hatched != (i % 2 == 0)) lost++;
            }
            BreedCheck("PACKED", lost == 0 && fresh.n == 0 && !fresh.hatched, "lost " + lost + ", new one holds " + fresh.n + " at " + fresh.dial);
            // ---- coats run in the family
            var rng = new System.Random(3);
            var lg = Sp("Leopard Gecko");
            int odd = 0, both = 0, one = 0;
            for (int i = 0; i < 4000; i++)
            {
                if (Nests.Child(rng, lg, lg, lg) != lg) odd++;
                if (Nests.Child(rng, lg, albino, albino) == albino) both++;
                if (Nests.Child(rng, lg, albino, lg) == albino) one++;
            }
            BreedCheck("COATS", odd > 170 && odd < 310 && both > 2900 && both < 3250 && one > 1300 && one < 1650, "of 4000: out of nowhere " + odd + ", two parents " + both + ", one parent " + one);
            // ---- what a couple needs
            var t = Burrow(Vector3.zero, 0, "Leopard Gecko", "Leopard Gecko");
            yield return null;
            string bare = Nests.Couples(w, t)[0].need;
            Clear(t);
            yield return new WaitForSeconds(0.3f);
            t = Burrow(Vector3.zero, 3, "Leopard Gecko", "Leopard Gecko");
            yield return null;
            float ok = Nests.Couples(w, t)[0].chance;
            t.temp = 12f;
            string cold = Nests.Couples(w, t)[0].need;
            Cosy(t);
            BreedCheck("NEEDS", bare.Contains("hide") && cold.Contains("climate") && ok > 0.3f, "'" + bare + "', '" + cold + "', chance " + ok.ToString("0.00"));
            // ---- two months of nights with an incubator at the right temperature
            int eggs = 0, clutches = 0, worth = 0, nights = 60;
            for (int i = 0; i < nights; i++)
            {
                Cosy(t);
                w.BreedNight();
                var nest = NestIn(t);
                if (nest == null) continue;
                clutches++;
                eggs += nest.count;
                for (int k = 0; k < nest.count; k++) worth += Nests.Kid(nest.content, k).price;
                bool again = Nests.Couples(w, t)[0].need.Contains("eggs");
                if (!again) breedBad = true;
                w.S_RemoveProp(nest);
                if (i % 12 == 0) yield return null;
            }
            BreedCheck("CLUTCHES", clutches > 20 && clutches < 56, clutches + " nests with " + eggs + " eggs in " + nights + " nights, worth $" + worth + " ($" + worth / nights + " a night)");
            // ---- the incubator: right, almost, wrong
            string runs = "";
            bool good = true;
            foreach (float off in new[] { 0f, 2f, -6f })
            {
                var h = new Hatchery { n = 3, kids = Nests.Pack(new[] { lg.id, lg.id, albino.id }), dial = Nests.Warmth(lg) + off };
                box.content = h.kids;
                box.count = h.Count;
                int n = 0;
                while (n < 9 && !Hatchery.Of(box).hatched && Hatchery.Of(box).n > 0) { w.BreedNight(); n++; }
                h = Hatchery.Of(box);
                runs += (runs == "" ? "" : ", ") + off + "°: " + h.n + " hatched after " + n;
                good &= off == 0 ? n == 2 && h.n == 3 : off == 2f ? n == 3 && h.n == 3 : h.n == 0;
            }
            BreedCheck("WARMTH", good, runs + " (likes " + Nests.Warmth(lg) + " °C)");
            // ---- hybrids are never in anybody's order
            int asked = 0;
            int met = 0;
            for (int i = 0; i < 3000; i++)
            {
                var o = World.Oddball(rng, (Biome)(i % 3), false, new Vector3(1.6f, 1f, 0.8f), 1f, null);
                if (o == null) continue;
                met++;
                if (o.bred) asked++;
            }
            BreedCheck("JOBS", asked == 0 && met > 500, asked + " hybrids among " + met + " odd animals at clients'");
            w.S_RemoveProp(box);
            Clear(t);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator Hold(Key k, float s)
        {
            In.FakeHold = k;
            yield return new WaitForSeconds(s);
            In.FakeHold = Key.None;
        }

        static IEnumerator Near(Vector3 at, float dist, Vector3 from)
        {
            var d = Flat(from - at).normalized;
            var p = Flat(at) + d * dist;
            p.y = World.I.root.position.y;
            yield return LookFrom(p, at);
        }

        static void Gaze(Vector3 at, Vector3 from, float fov = 0)
        {
            PlayerController.ViewPos = from;
            PlayerController.ViewRot = Quaternion.LookRotation(at - from);
            PlayerController.ViewOn = true;
        }

        /// <summary>By hand: nest out of the terrarium, under the dome, dial, two nights, a box of young ones, home, grown up.</summary>
        static IEnumerator NestEggs()
        {
            var w = World.I;
            var pt = PlayerTools.I;
            ulong me = NetBoot.LocalId;
            yield return HandsFree();
            // the shop's way: ordered on the phone, delivered to the door
            int money = Meta.I.money;
            Cmd(x => x.B(TF.Cmd.Buy).I(ItemDB.Incubator).I(1));
            yield return new WaitForSeconds(0.6f);
            var inc = FindProp(p => p.def.id == ItemDB.Incubator);
            BreedCheck("BOUGHT", inc != null && Meta.I.money < money && Hatchery.Of(inc).n == 0, "$" + (money - Meta.I.money));
            if (inc == null) yield break;
            w.TestPut(inc, w.root.TransformPoint(new Vector3(1.3f, 0.02f, 1.1f)));
            var t = Burrow(new Vector3(0, 0, -0.3f), 3, "Leopard Gecko", "Albino Leopard Gecko", "Bearded Dragon");
            BreedCheck("COUPLES", Nests.Couples(w, t).Count == 2, "kinds of children: " + Nests.Couples(w, t).Count);
            yield return FaceTank(t, 0.75f, -0.05f);
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("ne01_couple");
            for (int i = 0; i < 25 && NestIn(t) == null; i++) { Cosy(t); w.S_Fed(t, true); w.BreedNight(); }
            var nest = NestIn(t);
            BreedCheck("NEST", nest != null && nest.count >= 1, nest != null ? Workshop.Name(nest) : "none");
            if (nest == null) yield break;
            yield return new WaitForSeconds(0.8f);
            Gaze(nest.T.position + Vector3.up * 0.02f, nest.T.position + t.v.transform.TransformDirection(new Vector3(0.03f, 0.16f, 0.24f)));
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("ne02_nest");
            PlayerController.ViewOn = false;
            pt.SetTool(ToolId.Hands);
            yield return FaceTank(t, 0.6f, 0);
            yield return LookFrom(PlayerController.I.transform.position, nest.v.col.bounds.center);
            string say = pt.prompt;
            yield return Boot.Shot("ne03_take");
            yield return PressKey(Key.E);
            var held = w.HeldBy(me);
            BreedCheck("TAKEN", held == nest, "'" + say + "' / '" + pt.prompt2 + "'");
            if (held != nest) { Cmd(x => x.B(TF.Cmd.Hold).I(nest.id)); yield return new WaitForSeconds(0.3f); }
            int n = nest.count, kids = nest.content;
            yield return Near(inc.v.col.bounds.center, 0.85f, inc.T.position + inc.T.forward * 3f);
            string put = pt.prompt;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("ne04_put");
            yield return PressKey(Key.E);
            var h = Hatchery.Of(inc);
            BreedCheck("UNDER THE DOME", h.n == n && h.kids == kids && !w.props.ContainsKey(nest.id), "'" + put + "', eggs " + h.n);
            // the dial: too cold first, then until they wobble
            float want = Nests.Warmth(Nests.Kid(h.kids, 0));
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount + 1;
            yield return null;
            yield return null;
            In.FakeLook = new Vector2(-40f, 0);
            yield return new WaitForSeconds(0.3f);
            In.FakeLook = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            float cold = Hatchery.Of(inc).dial;
            yield return Boot.Shot("ne05_cold");
            for (int i = 0; i < 400 && Mathf.Abs(Hatchery.Of(inc).dial - want) > 0.4f; i++)
            {
                In.FakeLook = new Vector2(Hatchery.Of(inc).dial < want ? 12f : -12f, 0);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("ne06_right");
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.4f);
            h = Hatchery.Of(inc);
            BreedCheck("DIAL", cold < want - 3f && h.Mood == 0, "cold " + cold + ", then " + h.dial + " (likes " + want + "), '" + pt.prompt2 + "'");
            // too hot, from close up (the pictures of the three moods)
            var at = inc.T.position + Vector3.up * 0.2f;
            Gaze(at, at + inc.T.forward * 0.55f + Vector3.up * 0.3f + inc.T.right * 0.1f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("ne07_happy_close");
            int right = inc.count;
            h.dial = 38f;
            inc.count = h.Count;
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("ne08_hot_close");
            inc.count = right;
            // over a save: eggs, dial, progress
            Cosy(t);
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == t.id) w.S_RemoveProp(p); // (no more nests)
            w.BreedNight();
            string before = inc.content + "/" + inc.count;
            PlayerController.ViewOn = false;
            Session.Save();
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Session.Host(4, false);
            yield return WaitGame();
            w = World.I;
            pt = PlayerTools.I;
            HUD.CloseAllPopups();
            inc = FindProp(p => p.def.id == ItemDB.Incubator);
            BreedCheck("SAVED", inc != null && inc.content + "/" + inc.count == before, inc == null ? "lost" : before + " -> " + inc.content + "/" + inc.count);
            if (inc == null) yield break;
            int stat = Meta.I.Get(Stat.Hatched);
            w.BreedNight();
            yield return new WaitForSeconds(1.2f);
            HUD.CloseAllPopups();
            h = Hatchery.Of(inc);
            BreedCheck("HATCHED", h.hatched && h.n == n && Meta.I.Get(Stat.Hatched) == stat + n, World.Babies(h));
            at = inc.T.position + Vector3.up * 0.2f;
            Gaze(at, at + inc.T.forward * 0.55f + Vector3.up * 0.26f + inc.T.right * 0.1f);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("ne09_hatched");
            PlayerController.ViewOn = false;
            // out of it, box by box, into the terrarium
            pt.SetTool(ToolId.Hands);
            yield return Near(inc.v.col.bounds.center, 0.85f, inc.T.position + inc.T.forward * 3f);
            yield return Boot.Shot("ne10_take_out");
            TankRt home = null;
            foreach (var x in w.tanks.Values) if (x.Land && x.shop) home = x;
            int guard = 0, hid = home.id, had = FishIn(home).Count;
            while (Hatchery.Of(inc).n > 0 && guard++ < 5)
            {
                yield return Near(inc.v.col.bounds.center, 0.85f, inc.T.position + inc.T.forward * 3f);
                yield return PressKey(Key.E);
                var bx = w.HeldBy(me);
                if (bx == null) break;
                yield return FaceTank(home, 0.8f, 0);
                if (guard == 1) yield return Boot.Shot("ne11_box");
                int bid = bx.id;
                Cmd(x => x.B(TF.Cmd.BagRelease).I(bid).I(hid));
                yield return new WaitForSeconds(0.4f);
            }
            var young = FishIn(home).FindAll(f => f.young > 0);
            BreedCheck("HOME", young.Count == n && FishIn(home).Count == had + n && !Hatchery.Of(inc).hatched, young.Count + " young in the terrarium");
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("ne12_young");
            for (int i = 0; i < 3; i++) w.BreedNight();
            BreedCheck("GROWN", young.TrueForAll(f => f.young == 0));
            // a nest is not a ball
            var toss = w.S_SpawnProp(ItemDB.EggNest, PlayerController.I.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, kids, n, me);
            yield return new WaitForSeconds(0.3f);
            int tossId = toss.id;
            var from = PlayerController.Cam.transform.position;
            Cmd(x => x.B(TF.Cmd.Throw).I(tossId).V(from).V(new Vector3(0.4f, 1.5f, 3f)));
            yield return new WaitForSeconds(2.2f);
            BreedCheck("SCRAMBLED", !w.props.ContainsKey(tossId));
            yield return HandsFree();
        }

        // ------------------------------------------------------------------ shy customers
        static FishRt InGlove()
        {
            var l = World.I.FishIn(FC.Net, (int)NetBoot.LocalId);
            return l.Count > 0 ? l[0] : null;
        }

        /// <summary>A shy customer comes in for somebody in this terrarium, and says so.</summary>
        static IEnumerator CallOne(TankRt t)
        {
            var w = World.I;
            for (float q = 0; q < 25f && w.shy != null; q += Time.deltaTime) yield return null;
            World.TestShy = true;
            Meta.I.closed = false;
            w.TestShopper();
            for (float q = 0; q < 25f && (w.shy == null || !w.shy.here); q += Time.deltaTime) yield return null;
        }

        static IEnumerator BeforeThem(float dist)
        {
            var n = World.I.npcs[World.I.shy.npc];
            var at = n.transform.position;
            var d = Quaternion.Euler(0, 35f, 0) * World.I.root.forward;
            var p = Flat(at) + d * dist;
            p.y = World.I.root.position.y;
            yield return LookFrom(p, at + Vector3.up * 1.15f);
        }

        static IEnumerator NestShy()
        {
            var w = World.I;
            var pt = PlayerTools.I;
            ulong me = NetBoot.LocalId;
            foreach (var x in new List<TankRt>(w.tanks.Values)) if (x.shop) Clear(x);
            yield return new WaitForSeconds(0.4f);
            var t = Burrow(new Vector3(0, 0, -0.6f), 3, "Corn Snake", "Corn Snake", "Corn Snake");
            yield return CallOne(t);
            Meta.I.closed = true;
            var s = w.shy;
            BreedCheck("ARRIVED", s != null && s.here && s.want == Shy.Kind.Snake && w.npcs.ContainsKey(s.npc), s != null ? "wants " + Shy.Names[(int)s.want] : "nobody came");
            if (s == null) yield break;
            pt.SetTool(ToolId.Hands);
            yield return BeforeThem(1.7f);
            yield return Boot.Shot("nh01_wants");
            string hint = pt.prompt2;
            pt.SetTool(ToolId.Glove);
            yield return new WaitForSeconds(0.3f);
            string fetch = pt.prompt;
            var snake = FishIn(t)[0];
            int tid = t.id, uid = snake.a.uid, uid2 = FishIn(t)[1].a.uid;
            // the wrong one first
            var frog = w.S_SpawnFish(Sp("Red-eyed Tree Frog").id, FC.Net, (int)me, Vector3.zero, 0, false, false);
            yield return new WaitForSeconds(0.3f);
            string wrong = pt.prompt;
            yield return Hold(Key.E, 0.5f);
            bool no = s.state == 0 && s.trust == 0;
            w.S_RemoveFish(frog);
            BreedCheck("HINTS", hint.Contains("snake") && fetch.Contains("snake") && wrong.Contains("not") && no, "'" + hint + "' / '" + fetch + "' / '" + wrong + "'");
            // out of the terrarium, into the glove (the catch itself is the terra test's business), held out to them
            w.TestCatch(uid, tid);
            yield return new WaitForSeconds(0.3f);
            string offer = pt.prompt;
            yield return Boot.Shot("nh02_offer");
            int money = Meta.I.money, brave = Meta.I.Get(Stat.Brave), xp = Meta.I.xp;
            float took = 0, top = 0;
            int breaks = 0;
            bool shot = false, tense = false;
            while (w.shy == s && s.state < 2 && took < 45f)
            {
                bool go = !s.tense && (In.FakeHold == Key.E || s.nerves < 0.35f);
                if (!go && In.FakeHold == Key.E) breaks++;
                In.FakeHold = go ? Key.E : Key.None;
                took += Time.deltaTime;
                top = Mathf.Max(top, s.nerves);
                yield return null;
                if (!shot && s.trust > 0.45f && !s.tense) { shot = true; yield return Boot.Shot("nh03_stroking"); }
                if (!tense && s.tense && s.state == 1) { tense = true; yield return Boot.Shot("nh04_tense"); }
            }
            In.FakeHold = Key.None;
            int price = Shy.Pay(Sp("Corn Snake").price);
            BreedCheck("FRIENDS", s.state == 2 && Meta.I.money == money + price && Meta.I.Get(Stat.Brave) == brave + 1 && !w.fish.ContainsKey(uid) && Meta.I.xp > xp,
                "after " + took.ToString("0.0") + " s with " + breaks + " breaks, nerves up to " + top.ToString("0.00") + ", +$" + (Meta.I.money - money) + ", '" + offer + "'");
            yield return new WaitForSeconds(0.25f);
            yield return Boot.Shot("nh05_friends");
            // the next one: never let go
            yield return CallOne(t);
            Meta.I.closed = true;
            s = w.shy;
            if (s == null || s.state >= 2) { BreedCheck("SECOND", false, "nobody came"); yield break; }
            yield return BeforeThem(1.6f);
            w.TestCatch(uid2, tid);
            yield return new WaitForSeconds(0.2f);
            In.FakeHold = Key.E;
            took = 0;
            while (s.state < 2 && took < 20f) { took += Time.deltaTime; yield return null; }
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.35f);
            yield return Boot.Shot("nh06_jumped");
            w.fish.TryGetValue(uid2, out var loose);
            BreedCheck("TOO MUCH", s.state == 3 && loose != null && loose.c == FC.Floor, "state " + s.state + " after " + took.ToString("0.0") + " s");
            for (float q = 0; q < 20f && w.shy != null; q += Time.deltaTime) yield return null;
            BreedCheck("GONE", w.shy == null && !w.npcs.ContainsKey(s.npc));
            if (loose != null) w.S_RemoveFish(loose);
            // not for sale: a tip, and the snake stays in the glove
            t.mark = Breeding.Keep;
            yield return CallOne(t);
            Meta.I.closed = true;
            s = w.shy;
            if (s == null) { BreedCheck("THIRD", false, "nobody came"); yield break; }
            yield return BeforeThem(1.6f);
            int uid3 = FishIn(t)[0].a.uid;
            w.TestCatch(uid3, tid);
            yield return new WaitForSeconds(0.2f);
            money = Meta.I.money;
            In.FakeHold = Key.E;
            yield return new WaitForSeconds(0.5f);
            s.trust = 0.98f;
            s.nerves = 0f;
            for (float q = 0; q < 3f && s.state < 2; q += Time.deltaTime) yield return null;
            In.FakeHold = Key.None;
            BreedCheck("TIP", s.state == 2 && Meta.I.money > money && InGlove() != null && InGlove().a.uid == uid3, "+$" + (Meta.I.money - money));
            Cmd(x => x.B(TF.Cmd.NetRelease).B(1).I(tid).V(t.v.LocalToWorld(new Vector3(0, 0.2f, 0))));
            yield return new WaitForSeconds(0.4f);
            yield return HandsFree();
        }

        static IEnumerator NestLook()
        {
            var w = World.I;
            foreach (var x in new List<TankRt>(w.tanks.Values)) if (x.shop) Clear(x);
            yield return new WaitForSeconds(0.4f);
            var t = Burrow(new Vector3(0, 0, 0.3f), 2, "Leopard Dragon", "Popcorn Snake", "Bubblegum Frog", "Undecided Chameleon");
            CloseUp(t, 0.72f);
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("nl01_mixed");
            foreach (var h in Nests.Mixed)
            {
                var f = FishIn(t).Find(x => x.a.sp == h.Kid);
                if (f == null) continue;
                var at = f.v.transform.position + Vector3.up * 0.03f;
                float far = Mathf.Clamp(h.Kid.length * 0.95f, 0.17f, 0.42f);
                Gaze(at, at + t.v.transform.TransformDirection(new Vector3(0.1f, 0.35f, 1f).normalized * far));
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot("nl02_" + h.kid.Replace(" ", ""));
            }
            // the three kinds of eggs side by side
            Clear(t);
            yield return new WaitForSeconds(0.3f);
            t = Burrow(new Vector3(0, 0, 0.3f), 0);
            var lg = Sp("Leopard Gecko").id;
            var sets = new[] { new[] { lg, lg, lg, lg }, new[] { lg, Nests.Kin(Sp("Leopard Gecko"))[1].id, lg }, new[] { Sp("Leopard Dragon").id, Sp("Leopard Dragon").id } };
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-0.17f + i * 0.17f, 0, 0.1f);
                p.y = t.v.BedY(p.x, p.z);
                w.S_SpawnProp(ItemDB.EggNest, t.v.LocalToWorld(p), Quaternion.identity, false, t.id, -1, 0, 0, Nests.Pack(sets[i]), sets[i].Length);
            }
            var mid = t.v.LocalToWorld(new Vector3(0, t.v.baseY + 0.02f, 0.1f));
            Gaze(mid, mid + t.v.transform.TransformDirection(new Vector3(0, 0.27f, 0.34f)));
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("nl03_nests");
            PlayerController.ViewOn = false;
            BreedCheck("LOOK", true);
        }

        static IEnumerator NestDex()
        {
            var m = Meta.I;
            HUD.CloseAllPopups();
            foreach (var h in new[] { "Leopard Dragon", "Bubblegum Frog", "Club Sandwich" }) m.dex[Sp(h).id] = 3;
            foreach (var h in new[] { "Ball Python", "Corn Snake", "Leopard Gecko", "Bearded Dragon" }) m.dex[Sp(h).id] = 2;
            World.I.S_Meta();
            yield return new WaitForSeconds(0.3f);
            BreedCheck("COUNTED", DexGoals.Have(m, DexGoals.Track.Hybrids) == 3, DexGoals.Have(m, DexGoals.Track.Hybrids) + " hybrids");
            Phone.Open();
            Phone.I.GoPublic(4);
            yield return new WaitForSeconds(0.6f);
            Phone.I.TestDex(-1, 3);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("nd01_family");
            Phone.I.ScrollTo(0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("nd02_family_low");
            Phone.I.TestDex(Sp("Leopard Dragon").id, 0);
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("nd03_page");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);
        }

        // ------------------------------------------------------------------ two players
        static string HatchState()
        {
            var s = new System.Text.StringBuilder();
            foreach (var p in World.I.props.Values)
                if (p.def.model == PM.Incubator || p.def.model == PM.EggNest || p.def.model == PM.CritterBox)
                    s.Append(p.def.model).Append(' ').Append(p.content).Append('/').Append(p.count).Append('/').Append(p.dirtSeed).Append("  ");
            var y = World.I.shy;
            return s + "shy " + (y == null ? "-" : y.npc + " " + y.want + " here " + y.here + " state " + y.state) + " hatched " + Meta.I.Get(Stat.Hatched) + " brave " + Meta.I.Get(Stat.Brave);
        }

        /// <summary>Host: a nest and a warm incubator, a shy customer already waiting when the friend joins. The friend does the rest.</summary>
        public static IEnumerator NestHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[5];
            w.S_Meta();
            foreach (var x in new List<TankRt>(w.tanks.Values)) if (x.shop) Clear(x);
            yield return new WaitForSeconds(0.3f);
            var t = Burrow(new Vector3(0, 0, -0.6f), 3, "Corn Snake", "Corn Snake");
            var kids = Nests.Pack(new[] { Sp("Corn Snake").id, Sp("Snow Corn Snake").id, Sp("Corn Snake").id });
            w.S_SpawnProp(ItemDB.EggNest, w.root.TransformPoint(new Vector3(2f, 0.02f, 1f)), Quaternion.identity, false, -1, -1, 0, 0, kids, 3);
            w.S_SpawnProp(ItemDB.Incubator, w.root.TransformPoint(new Vector3(1.3f, 0.02f, 1.1f)), Quaternion.identity, false, -1, -1, 0, 0, -1, 0);
            for (float q = 0; q < 8f; q += Time.deltaTime) { Cosy(t); yield return null; }
            yield return CallOne(t);
            Meta.I.closed = true;
            w.S_Meta();
            Log("state 1 " + HatchState());
            for (float q = 0; q < 50f && NetPlayer.All.Count < 2; q += Time.deltaTime) yield return null;
            var inc = FindProp(p => p.def.id == ItemDB.Incubator);
            for (float q = 0; q < 40f && Hatchery.Of(inc).n == 0; q += Time.deltaTime) { if (w.shy != null) w.shy.t = 0; yield return null; }
            for (float q = 0; q < 10f && Hatchery.Of(inc).Mood != 0; q += Time.deltaTime) { if (w.shy != null) w.shy.t = 0; yield return null; }
            yield return new WaitForSeconds(1.5f);
            Log("state 2 " + HatchState());
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == t.id) w.S_RemoveProp(p);
            w.BreedNight();
            w.BreedNight();
            for (float q = 0; q < 60f && Meta.I.Get(Stat.Brave) == 0; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            Log("state 3 " + HatchState());
            yield return new WaitForSeconds(6f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator NestJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(26f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(1f);
            var w = World.I;
            var pt = PlayerTools.I;
            ulong me = NetBoot.LocalId;
            Log("state 1 " + HatchState());
            bool waiting = w.shy != null && w.shy.here;
            var inc = FindProp(p => p.def.id == ItemDB.Incubator);
            var nest = FindProp(p => p.def.model == PM.EggNest);
            int nid = nest.id;
            pt.SetTool(ToolId.Hands);
            yield return LookFrom(nest.T.position + new Vector3(0, 0, 1f), nest.T.position);
            Cmd(x => x.B(TF.Cmd.Hold).I(nid));
            yield return new WaitForSeconds(0.5f);
            yield return Near(inc.v.col.bounds.center, 0.85f, inc.T.position + inc.T.forward * 3f);
            yield return PressKey(Key.E, 0.6f);
            float want = Nests.Warmth(Nests.Kid(inc.content, 0));
            In.FakeLMB = true;
            In.FakeLMBFrame = Time.frameCount + 1;
            yield return null;
            for (int i = 0; i < 400 && Mathf.Abs(Hatchery.Of(inc).dial - want) > 0.4f; i++)
            {
                In.FakeLook = new Vector2(Hatchery.Of(inc).dial < want ? 12f : -12f, 0);
                yield return null;
            }
            In.FakeLook = Vector2.zero;
            yield return new WaitForSeconds(0.3f);
            In.FakeLMB = false;
            yield return new WaitForSeconds(0.8f);
            Log("state 2 " + HatchState());
            for (float q = 0; q < 12f && !Hatchery.Of(inc).hatched; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("ne_client_hatched");
            bool hatched = Hatchery.Of(inc).hatched;
            // and the shy one
            TankRt t = null;
            foreach (var x in w.tanks.Values) if (x.shop && x.Land) t = x;
            var s = w.shy;
            if (s != null && t != null && FishIn(t).Count > 0)
            {
                pt.SetTool(ToolId.Glove);
                yield return FaceTank(t, 0.7f, 0f);
                for (int k = 0; k < 14 && InGlove() == null && FishIn(t).Count > 0; k++)
                {
                    var f = FishIn(t)[0];
                    int uid = f.a.uid, tid = t.id;
                    var p = f.v.transform.position;
                    Cmd(x => x.B(TF.Cmd.NetCatch).I(uid).I(tid).V(p));
                    yield return new WaitForSeconds(0.35f);
                }
                yield return BeforeThem(1.6f);
                float took = 0;
                bool shot = false;
                float next = 0.7f;
                while (w.shy != null && w.shy.state < 2 && took < 45f)
                {
                    var y = w.shy;
                    In.FakeHold = !y.tense && (In.FakeHold == Key.E || y.nerves < 0.35f) ? Key.E : Key.None;
                    took += Time.deltaTime;
                    yield return null;
                    if (!shot && y.trust > 0.5f) { shot = true; yield return Boot.Shot("ne_client_stroking"); }
                    if (took > next)
                    {
                        next += 4f;
                        var g = InGlove();
                        var n = w.npcs[y.npc].transform;
                        Log("offer " + took.ToString("0.0") + ": glove " + (g != null ? g.a.sp.name : "empty") + ", trust " + y.trust.ToString("0.00") + ", nerves " + y.nerves.ToString("0.00")
                            + ", '" + pt.prompt + "', key " + In.FakeHold + ", them " + n.position + ", me " + NetPlayer.Local.transform.position + ", tool " + pt.tool);
                        // (they stepped aside for somebody: look at them again, as a player would)
                        if (pt.prompt == "") yield return LookFrom(NetPlayer.Local.transform.position, n.position + Vector3.up * 1.15f);
                    }
                }
                In.FakeHold = Key.None;
                Log("friends after " + took.ToString("0.0") + " s");
            }
            yield return new WaitForSeconds(1.5f);
            Log("state 3 " + HatchState());
            Log(waiting && hatched && Meta.I.Get(Stat.Brave) == 1 ? "NESTJOIN OK" : "NESTJOIN FAIL waiting " + waiting + " hatched " + hatched);
            Application.Quit();
        }
    }
}

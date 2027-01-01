using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Fish families and the Fishdex (-tf_test breed; -tf_what rules | tank | look | dex picks one).</summary>
    public static partial class TestBot
    {
        static bool breedBad;

        static void BreedCheck(string name, bool ok, string more = "")
        {
            if (!ok) breedBad = true;
            Log(name + (ok ? " OK " : " FAIL ") + more);
        }

        public static IEnumerator BreedTest()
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
            string what = Boot.Arg("what", "all");
            if (what == "all" || what == "rules") yield return BreedRules();
            if (what == "all" || what == "tank") yield return BreedTank();
            if (what == "all" || what == "look") yield return BreedLook();
            if (what == "all" || what == "dex") yield return BreedDex();
            yield return Finish(breedBad ? "BREED FAIL" : "BREED OK");
        }

        static FishSpecies Sp(string name) => FishDB.ByName(name);

        /// <summary>A clean planted tank in the middle of the shop, with these fish in it.</summary>
        static TankRt Nursery(Vector3 at, Water water, int plants, params int[] fish)
        {
            var w = World.I;
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.6f, 0.5f, 0, 1, BackArt.Midnight, 0, false), 1), at, 0, 0.94f, 0f, water, 5, 0, true);
            var plant = new[] { PM.AmazonSword, PM.JavaFern, PM.Anubias };
            for (int i = 0; i < plants; i++)
            {
                var p = new Vector3(-0.42f + i * 0.36f, 0, -0.08f);
                p.y = t.v.BedY(p.x, p.z);
                w.S_SpawnProp(ItemDB.ByModel(plant[i % 3]).id, t.v.LocalToWorld(p), t.v.transform.rotation, false, t.id);
            }
            for (int i = 0; i < fish.Length; i++)
                w.S_SpawnFish(fish[i], FC.Tank, t.id, new Vector3(-0.3f + 0.12f * i % 0.6f, t.v.baseY + 0.25f, 0.05f), 0, false, false);
            return t;
        }

        static List<FishRt> FishIn(TankRt t)
        {
            var l = new List<FishRt>();
            foreach (var f in World.I.fish.Values) if (f.c == FC.Tank && f.cid == t.id) l.Add(f);
            l.Sort((a, b) => a.a.uid.CompareTo(b.a.uid));
            return l;
        }

        static IEnumerator BreedRules()
        {
            var w = World.I;
            // ---- species and colours
            int bad = 0, pool = 0;
            foreach (var h in Breeding.Hybrids) if (h.A == null || h.B == null || h.Kid == null || !h.Kid.bred || h.A.water != h.B.water || h.Kid.water != h.A.water) bad++;
            foreach (var s in FishDB.Pool(Water.Fresh, 4)) if (s.bred) pool++;
            BreedCheck("HYBRIDS", bad == 0 && pool == 0 && Breeding.Match(Sp("Betta"), Sp("Angelfish")) == Sp("Fallen Angel")
                && Breeding.Match(Sp("Guppy"), Sp("Betta")) == null, "bad " + bad + ", for sale " + pool);
            var g = Sp("Guppy");
            var gold = FishDB.Get(Morphs.Id(g, Morph.Golden));
            BreedCheck("COLOUR", gold.Root == g && gold.morph == Morph.Golden && gold.price > g.price * 3 && FishDB.Get(gold.id) == gold,
                gold.name + " $" + gold.price + " (plain $" + g.price + ")");
            var rng = new System.Random(3);
            int odd = 0, both = 0, one = 0;
            for (int i = 0; i < 4000; i++)
            {
                if (Breeding.Colour(rng, Morph.None, Morph.None) != Morph.None) odd++;
                if (Breeding.Colour(rng, Morph.Neon, Morph.Neon) == Morph.Neon) both++;
                if (Breeding.Colour(rng, Morph.Neon, Morph.None) == Morph.Neon) one++;
            }
            BreedCheck("HEREDITY", odd > 130 && odd < 280 && both > 2850 && both < 3150 && one > 1250 && one < 1560,
                "of 4000: out of nowhere " + odd + ", two parents " + both + ", one parent " + one);
            // ---- what a couple needs
            var t = Nursery(new Vector3(0, 0, 0), Water.Fresh, 0, g.id, g.id);
            yield return null;
            string noPlant = Breeding.Couples(w, t)[0].need;
            var pl = w.S_SpawnProp(ItemDB.ByModel(PM.AmazonSword).id, t.v.LocalToWorld(new Vector3(0.2f, t.v.BedY(0.2f, 0), 0)), Quaternion.identity, false, t.id);
            float hungry = Breeding.Couples(w, t)[0].chance;
            t.level = 0.3f;
            string dry = Breeding.Couples(w, t)[0].need;
            t.level = 0.94f;
            int cap = Breeding.Cap(t);
            BreedCheck("NEEDS", noPlant.Contains("plant") && dry.Contains("water") && hungry > 0.2f && cap >= 10, "'" + noPlant + "', '" + dry + "', chance " + hungry.ToString("0.00")
                + ", room for " + cap);
            // ---- a year of nights: how much money comes out of it
            int born = 0, nights = 60, worth = 0;
            for (int i = 0; i < nights; i++)
            {
                w.BreedNight();
                foreach (var f in FishIn(t))
                    if (f.young == 0 && f.a.uid > FishIn(t)[1].a.uid) { born++; worth += f.a.sp.price; w.S_RemoveFish(f); }
                if (i % 12 == 0) yield return null;
            }
            BreedCheck("BIRTHS", born > 40 && born < 190, born + " young guppies in " + nights + " nights, worth $" + worth + " ($" + worth / nights + " a night)");
            // ---- never more than fit
            for (int i = 0; i < 30; i++) w.BreedNight();
            BreedCheck("CAP", FishIn(t).Count >= cap - 1 && FishIn(t).Count <= cap + 1, FishIn(t).Count + " of " + cap + " fish, next: '" + Breeding.Couples(w, t)[0].need + "'");
            w.S_RemoveProp(pl);
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator BreedTank()
        {
            var w = World.I;
            HUD.CloseAllPopups();
            var g = Sp("Guppy");
            var t = Nursery(new Vector3(0, 0, 0.3f), Water.Fresh, 3, Morphs.Id(g, Morph.Golden), Morphs.Id(g, Morph.Golden), Sp("Neon Tetra").id);
            yield return FaceTank(t, 0.75f, -0.05f);
            int tid = t.id;
            // not for sale: the price tag goes all the way round
            for (int i = 0; i < 8 && t.mark != Breeding.Keep; i++)
            {
                Cmd(x => x.B(TF.Cmd.Price).B(1).I(tid));
                yield return new WaitForSeconds(0.1f);
            }
            BreedCheck("KEEP", t.mark == Breeding.Keep, "mark " + t.mark + " '" + Workshop.MarkText(t.mark) + "'");
            w.S_Fed(t, true);
            yield return new WaitForSeconds(4.5f);
            yield return Boot.Shot("br01_couple");
            for (int i = 0; i < 25 && t.eggs == null; i++) { w.S_Fed(t, true); w.BreedNight(); }
            bool laid = t.eggs != null;
            int n = laid ? t.eggs.kids.Length : 0;
            yield return new WaitForSeconds(1.6f);
            if (laid)
            {
                var at = t.v.LocalToWorld(t.eggs.at);
                PlayerController.ViewPos = at + t.v.transform.TransformDirection(new Vector3(0.04f, 0.09f, 0.2f));
                PlayerController.ViewRot = Quaternion.LookRotation(at - PlayerController.ViewPos);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("br02_eggs");
                PlayerController.ViewOn = false;
                yield return new WaitForSeconds(0.5f);
            }
            // a save in between: eggs, colours, price tag and all
            Session.Save();
            Session.Leave(true);
            yield return new WaitForSeconds(1f);
            Session.Host(4, false);
            yield return WaitGame();
            w = World.I;
            HUD.CloseAllPopups();
            t = null;
            foreach (var x in w.tanks.Values) if (x.mark == Breeding.Keep) t = x;
            BreedCheck("SAVED", t != null && t.eggs != null && t.eggs.kids.Length == n && FishIn(t).Count == 3 && FishIn(t).FindAll(f => f.a.sp.morph == Morph.Golden).Count == 2,
                t == null ? "tank lost" : (t.eggs != null ? t.eggs.kids.Length : 0) + " of " + n + " eggs, " + FishIn(t).Count + " fish");
            if (t == null) yield break;
            // hatch, grow
            int hatched = Meta.I.Get(Stat.Hatched);
            w.BreedNight();
            yield return new WaitForSeconds(0.4f);
            var kids = FishIn(t).FindAll(f => f.young > 0);
            int golden = kids.FindAll(f => f.a.sp.morph == Morph.Golden).Count;
            BreedCheck("HATCH", laid && kids.Count == n && t.eggs == null && Meta.I.Get(Stat.Hatched) - hatched == n, kids.Count + " young, " + golden + " golden");
            yield return FaceTank(t, 0.62f, -0.05f);
            yield return new WaitForSeconds(2.2f);
            yield return Boot.Shot("br03_young");
            float small = kids.Count > 0 ? kids[0].v.transform.localScale.x : 0;
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == t.id && p.def.cat == ItemCat.Plant) w.S_RemoveProp(p); // (no more eggs)
            w.BreedNight();
            w.BreedNight();
            yield return new WaitForSeconds(6f);
            float big = kids.Count > 0 && kids[0].v != null ? kids[0].v.transform.localScale.x : 0;
            BreedCheck("GROWN", kids.Count > 0 && kids[0].young == 0 && small < 0.6f && big > 0.98f, small.ToString("0.00") + " -> " + big.ToString("0.00"));
            BreedCheck("DEX", Meta.I.HasMorph(Sp("Guppy"), Morph.Golden) && Meta.I.dex[Sp("Guppy").id] >= 3, "colours " + Meta.I.MorphCount());
            yield return Boot.Shot("br04_grown");
        }

        /// <summary>The camera close to the front glass.</summary>
        static void CloseUp(TankRt t, float dist = 0.62f)
        {
            var at = t.v.LocalToWorld(new Vector3(0, t.v.baseY + 0.24f, 0));
            PlayerController.ViewPos = at + t.v.transform.TransformDirection(new Vector3(0, 0.03f, dist));
            PlayerController.ViewRot = Quaternion.LookRotation(at - PlayerController.ViewPos);
            PlayerController.ViewOn = true;
        }

        /// <summary>The four colours and the eight hybrids, at home.</summary>
        static IEnumerator BreedLook()
        {
            var w = World.I;
            HUD.CloseAllPopups();
            foreach (var x in new List<TankRt>(w.tanks.Values)) if ((x.v.transform.position - w.root.position).magnitude < 3f) { int id = x.id; Cmd(q => q.B(TF.Cmd.SellTank).I(id)); }
            var plain = new[] { "Goldfish", "Betta", "Guppy", "Angelfish" };
            for (int m = 1; m <= Morphs.Kinds; m++)
            {
                var ids = new List<int>();
                foreach (var s in plain) ids.Add(Morphs.Id(Sp(s), (Morph)m));
                var t = Nursery(new Vector3(0, 0, 0.3f), Water.Fresh, 2, ids.ToArray());
                CloseUp(t);
                yield return new WaitForSeconds(2f);
                yield return Boot.Shot("br1" + m + "_" + (Morph)m);
                foreach (var f in FishIn(t)) w.S_RemoveFish(f);
                foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == t.id) w.S_RemoveProp(p);
                int id = t.id;
                Cmd(x => x.B(TF.Cmd.SellTank).I(id));
                yield return new WaitForSeconds(0.3f);
            }
            var tank = Nursery(new Vector3(0, 0, 0.3f), Water.Fresh, 2, System.Array.ConvertAll(Breeding.Hybrids, h => h.Kid.id));
            CloseUp(tank);
            yield return new WaitForSeconds(2f);
            yield return Boot.Shot("br15_hybrids");
            var rewards = new[] { PM.DexGuppy, PM.DexPearl, PM.DexGlobe, PM.DexHelix };
            foreach (var f in FishIn(tank)) w.S_RemoveFish(f);
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tank.id) w.S_RemoveProp(p);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-0.39f + i * 0.26f, 0, 0.06f);
                p.y = tank.v.BedY(p.x, p.z);
                w.S_SpawnProp(ItemDB.ByModel(rewards[i]).id, tank.v.LocalToWorld(p), tank.v.transform.rotation, false, tank.id);
            }
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("br16_rewards");
            PlayerController.ViewOn = false;
            BreedCheck("LOOK", true);
        }

        static IEnumerator BreedDex()
        {
            var w = World.I;
            var m = Meta.I;
            HUD.CloseAllPopups();
            // (from an empty Fishdex, whatever the other parts of the test have caught)
            System.Array.Clear(m.dex, 0, m.dex.Length);
            System.Array.Clear(m.morphs, 0, m.morphs.Length);
            m.dexPaid = 0;
            for (int i = 0; i < 24; i++) m.dex[i] = 3;
            foreach (var h in new[] { "Club Sandwich", "Fallen Angel" }) m.dex[Sp(h).id] = 3;
            foreach (var h in new[] { "Clownfish", "Halo Tetra", "Seahorse" }) m.dex[Sp(h).id] = 1;
            m.morphs[Sp("Guppy").id] = 0b0011;
            m.morphs[Sp("Goldfish").id] = 0b1101;
            m.morphs[Sp("Club Sandwich").id] = 0b0010;
            while (Morphs.Special(m.day, m.Level) == null) m.day++;
            w.S_Meta();
            yield return new WaitForSeconds(0.4f);
            int ready = DexGoals.Waiting(m);
            Phone.Open();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("br20_home");
            Phone.I.GoPublic(4);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("br21_dex");
            // rewards: one of each kind; nobody gets one twice, or one that isn't due
            int money = m.money, props = w.props.Count;
            Cmd(x => x.B(TF.Cmd.DexClaim).B(0));
            Cmd(x => x.B(TF.Cmd.DexClaim).B(1));
            Cmd(x => x.B(TF.Cmd.DexClaim).B(1));
            Cmd(x => x.B(TF.Cmd.DexClaim).B(3));
            Cmd(x => x.B(TF.Cmd.DexClaim).B(200));
            yield return new WaitForSeconds(0.5f);
            int parcel = 0;
            foreach (var p in w.props.Values) if (p.def.id == ItemDB.Package && p.content == ItemDB.ByModel(PM.DexGuppy).id) parcel++;
            BreedCheck("REWARD", ready == 4 && m.money == money + DexGoals.All[0].money + DexGoals.All[1].money && parcel == 1 && DexGoals.Waiting(m) == 2,
                ready + " ready, +$" + (m.money - money) + ", parcels " + parcel + ", left " + DexGoals.Waiting(m));
            Phone.I.TestDex(-1, 3);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("br22_family");
            Phone.I.ScrollTo(0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("br23_family_low");
            Phone.I.TestDex(Sp("Goldfish").id, 0);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("br24_page");
            Phone.I.TestDex(Sp("Club Sandwich").id, 0);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("br25_hybrid_page");
            // the special of the day: once, at its price; nothing else in a colour, no hybrid
            Phone.I.GoPublic(3);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("br26_special");
            var sp = Morphs.Special(m.day, m.Level);
            money = m.money;
            int bags = Bags();
            Cmd(x => x.B(TF.Cmd.BuyFish).I(sp.id == 1002 ? 1003 : 1002).I(1));
            Cmd(x => x.B(TF.Cmd.BuyFish).I(Sp("Rock Star").id).I(1));
            yield return new WaitForSeconds(0.3f);
            bool refused = m.money == money && Bags() == bags;
            Cmd(x => x.B(TF.Cmd.BuyFish).I(sp.id).I(5));
            Cmd(x => x.B(TF.Cmd.BuyFish).I(sp.id).I(1));
            yield return new WaitForSeconds(0.5f);
            BreedCheck("SPECIAL", refused && m.money == money - Morphs.SpecialPrice(sp) && Bags() == bags + 1 && m.specialDay == m.day,
                sp.name + " for $" + (money - m.money) + ", others refused " + refused);
            yield return Boot.Shot("br27_sold");
            Phone.I.Close();
            yield return new WaitForSeconds(0.3f);
        }

        static int Bags()
        {
            int n = 0;
            foreach (var p in World.I.props.Values) if (p.content >= Morphs.Step || p.content == Sp("Rock Star").id) n++;
            return n;
        }

        // ------------------------------------------------------------------ two players
        static string NurseryState(TankRt t)
        {
            if (t == null) return "no tank";
            var s = new System.Text.StringBuilder("mark " + t.mark + " fed " + t.fed + " eggs " + (t.eggs != null ? string.Join(",", t.eggs.kids) : "-") + " fish");
            foreach (var f in FishIn(t)) s.Append(' ').Append(f.a.sp.id).Append(':').Append(f.young);
            return s + " colours " + Meta.I.MorphCount() + " hatched " + Meta.I.Get(Stat.Hatched);
        }

        static TankRt Kept()
        {
            foreach (var x in World.I.tanks.Values) if (x.mark == Breeding.Keep) return x;
            return null;
        }

        /// <summary>Three stops: a tank with eggs before the friend joins, hatched while they watch, and grown up.</summary>
        public static IEnumerator BreedHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.closed = true;
            World.I.S_Meta();
            var w = World.I;
            var g = Sp("Guppy");
            var t = Nursery(new Vector3(0, 0, 0.3f), Water.Fresh, 3, Morphs.Id(g, Morph.Neon), Morphs.Id(g, Morph.Neon), Morphs.Id(g, Morph.Galaxy));
            for (int i = 0; i < 8 && t.mark != Breeding.Keep; i++)
            {
                int id = t.id;
                Cmd(x => x.B(TF.Cmd.Price).B(1).I(id));
                yield return new WaitForSeconds(0.1f);
            }
            for (int i = 0; i < 25 && t.eggs == null; i++) w.BreedNight();
            Log("state 1 " + NurseryState(t));
            for (float q = 0; q < 50f && NetPlayer.All.Count < 2; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(9f);
            w.BreedNight();
            w.S_Fed(t, true);
            yield return null;
            Log("state 2 " + NurseryState(t));
            yield return new WaitForSeconds(8f);
            w.BreedNight();
            yield return null;
            Log("state 3 " + NurseryState(t));
            yield return new WaitForSeconds(7f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator BreedJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(16f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(1.5f);
            var t = Kept();
            Log("state 1 " + NurseryState(t));
            bool eggs = t != null && t.eggs != null;
            if (t != null) yield return FaceTank(t, 0.6f, -0.05f);
            for (float q = 0; q < 30f && t != null && t.eggs != null; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.2f);
            Log("state 2 " + NurseryState(t));
            yield return Boot.Shot("br_client_hatched");
            int young = FishIn(t).FindAll(f => f.young == 2).Count;
            for (float q = 0; q < 20f && FishIn(t).FindAll(f => f.young == 2).Count > 0; q += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.2f);
            Log("state 3 " + NurseryState(t));
            Log(eggs && young > 0 && FishIn(t).FindAll(f => f.young == 1).Count == young ? "BREEDJOIN OK" : "BREEDJOIN FAIL");
            Application.Quit();
        }
    }
}

using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Fish families on the server: eggs at night, young ones a day later, grown up after two or three
    /// (<see cref="Breeding"/> has the rules), the Fishdex rewards, and the FishMart's special of the day.</summary>
    public partial class World
    {
        /// <summary>One night in the nursery: the young grow, eggs hatch, couples lay new ones. Called at the end of the day change,
        /// after the customers have been.</summary>
        public void BreedNight()
        {
            if (locId != 0) return;
            GrowUp();
            var hatched = new StringBuilder();
            var laid = new StringBuilder();
            bool waiting = false;
            foreach (var t in new List<TankRt>(tanks.Values))
            {
                if (!t.shop || t.Land) continue;
                if (t.eggs != null) { Hatch(t, hatched); S_Fed(t, false); continue; }
                foreach (var c in Breeding.Couples(this, t))
                {
                    waiting = true;
                    if (c.chance <= 0f || srng.NextDouble() >= c.chance) continue;
                    Lay(t, c, laid);
                    break;
                }
                S_Fed(t, false);
            }
            if (Meta.I.Level >= SeaPen.FirstLevel && Meta.I.pens == 0) Letter(1 << 19, "Captain Roe (Reef Nursery)",
                "Ahoy, fish doctor! Word gets around that you know your way around a tank. I look after the Reef Nursery down at Coral Cove: six pens, right IN the sea, and every one of them is for rent. Put a salt water couple in there and the tide does the rest. Sea Life Bay buys the little ones off my pier, for good money. Follow the coast road to the beach, then walk down the pier until your shoes are below sea level. Don't worry. It holds. Mostly.");
            if (waiting) Letter(32768, "Great-Uncle Barnaby",
                "Kiddo, have you seen how two of your fish look at each other? Two grown-ups of one kind have CHILDREN if you let them: clean water, a plant to hide the eggs, some food in the evening, and room for more. Eggs hatch after a day, the little ones need two or three more. Put the tank's price tag on NOT FOR SALE (look at it, [P]), or somebody buys Romeo. Every now and then one is born in a colour nobody ordered. Those are worth a fortune. And between you and me: some of them don't only fall for their own kind.");
            if (laid.Length > 0) S_Toast("New eggs: " + laid + ". They hatch tomorrow.", ToastKind.Good);
            if (hatched.Length > 0) S_Toast("Hatched overnight: " + hatched + "!", ToastKind.Good);
            NestNight();
        }

        /// <summary>A letter that comes once (story bit <paramref name="bit"/>).</summary>
        void Letter(int bit, string from, string text)
        {
            if ((Meta.I.story & bit) != 0) return;
            Meta.I.story |= bit;
            Meta.I.AddMsg(from, text);
        }

        void GrowUp()
        {
            int adults = 0;
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if (f.young == 0 || f.a.state == FishState.Dead) continue;
                S_Young(f, (byte)(f.young - 1));
                if (f.young == 0) adults++;
            }
            if (adults > 0) S_Toast(adults == 1 ? "One of your young ones is grown up." : adults + " of your young ones are grown up.", ToastKind.Info);
        }

        void Lay(TankRt t, Breeding.Look c, StringBuilder laid)
        {
            int room = Breeding.Cap(t) - CountAlive(t.id), n = Mathf.Min(Breeding.Litter(srng, c.kid), Mathf.Max(1, room));
            var kids = new int[n];
            for (int i = 0; i < n; i++) kids[i] = Morphs.Id(c.kid, Breeding.Colour(srng, c.a.a.sp.morph, c.b.a.sp.morph));
            S_Clutch(t, NestSpot(t), kids);
            if (laid.Length > 0) laid.Append(", ");
            // (what a mixed couple gets is nobody's business before it hatches)
            laid.Append(n).Append(c.a.a.sp.Root == c.b.a.sp.Root ? " " + c.kid.name : " very odd").Append(n == 1 ? " egg" : " eggs");
        }

        /// <summary>Where eggs go: at the foot of a plant, a little towards the front glass.</summary>
        Vector3 NestSpot(TankRt t)
        {
            var inn = t.v.Inner;
            var at = new Vector3(((float)srng.NextDouble() - 0.5f) * inn.x * 0.6f, 0, 0);
            foreach (var p in props.Values)
            {
                if (p.tank != t.id || p.slot >= 0 || p.broken || p.def.cat != ItemCat.Plant) continue;
                at = t.v.WorldToLocal(p.T.position);
                at += new Vector3(at.x > 0 ? -0.07f : 0.07f, 0, 0.06f);
                break;
            }
            at.x = Mathf.Clamp(at.x, -inn.x * 0.42f, inn.x * 0.42f);
            at.z = Mathf.Clamp(at.z, -inn.z * 0.36f, inn.z * 0.4f);
            at.y = t.v.BedY(at.x, at.z);
            return at;
        }

        void Hatch(TankRt t, StringBuilder news)
        {
            var c = t.eggs;
            S_Clutch(t, c.at, null);
            if (t.level < 0.3f)
            {
                S_Toast("The eggs dried out. They needed water.", ToastKind.Bad);
                return;
            }
            var names = new Dictionary<string, int>();
            var inn = t.v.Inner;
            foreach (int id in c.kids)
            {
                var s = FishDB.Get(id);
                var at = c.at + new Vector3(((float)srng.NextDouble() - 0.5f) * 0.12f, 0.05f + (float)srng.NextDouble() * 0.06f,
                    ((float)srng.NextDouble() - 0.5f) * 0.08f);
                at.x = Mathf.Clamp(at.x, -inn.x * 0.45f, inn.x * 0.45f);
                at.z = Mathf.Clamp(at.z, -inn.z * 0.42f, inn.z * 0.42f);
                S_SpawnFish(id, FC.Tank, t.id, at, 0, false, false, false, false, Breeding.GrowDays(s));
                names.TryGetValue(s.name, out int k);
                names[s.name] = k + 1;
            }
            S_Stat(Stat.Hatched, c.kids.Length);
            S_Fx(0, t.v.LocalToWorld(c.at), Vector3.up);
            foreach (var kv in names)
            {
                if (news.Length > 0) news.Append(", ");
                news.Append(kv.Value > 1 ? kv.Value + "x " : A(kv.Key)).Append(kv.Key);
            }
        }

        /// <summary>A new colour in the Fishdex.</summary>
        void DexColour(FishSpecies s)
        {
            if (s.morph == Morph.None || Meta.I.HasMorph(s, s.morph)) return;
            Meta.I.morphs[s.Root.id] |= (byte)(1 << (int)s.morph - 1);
            if (!dexQuiet) S_Toast("Fishdex: a new colour! " + s.name + " (worth $" + s.price + ")", ToastKind.Dex);
            S_Meta();
        }

        // ------------------------------------------------------------------ replication
        // Op.Breed: 0 = the eggs of a tank (none: gone, hatched), 1 = the age of a fish, 2 = fed since last night
        void S_Clutch(TankRt t, Vector3 at, int[] kids)
        {
            WriteEggs(E(Op.Breed).B(0).I(t.id), at, kids);
            Commit();
        }

        void S_Young(FishRt f, byte days) { E(Op.Breed).B(1).I(f.a.uid).B(days); Commit(); }

        public void S_Fed(TankRt t, bool fed)
        {
            if (t.fed == fed) return;
            E(Op.Breed).B(2).I(t.id).Bo(fed);
            Commit();
        }

        static void WriteEggs(W w, Vector3 at, int[] kids)
        {
            w.B((byte)(kids != null ? kids.Length : 0)).V(at);
            if (kids != null) foreach (int k in kids) w.I(k);
        }

        static Clutch ReadEggs(R r)
        {
            int n = r.B();
            var c = new Clutch { at = r.V(), kids = new int[n] };
            for (int i = 0; i < n; i++) c.kids[i] = r.I();
            return n > 0 ? c : null;
        }

        void ApplyBreed(R r)
        {
            byte kind = r.B();
            int id = r.I();
            if (kind == 0)
            {
                var c = ReadEggs(r);
                if (!tanks.TryGetValue(id, out var t)) return;
                if (t.eggs != null && t.eggs.view != null) t.eggs.view.Hatch(c == null);
                t.eggs = c;
                if (c != null) c.view = EggView.Lay(t, c);
            }
            else if (kind == 1)
            {
                byte days = r.B();
                if (!fish.TryGetValue(id, out var f)) return;
                f.young = days;
                var tank = f.c == FC.Tank && tanks.TryGetValue(f.cid, out var ft) ? ft : null;
                if (f.v) f.v.GrowTo((tank != null ? SizeIn(tank.v, f.a.sp) : 1f) * Breeding.Size(days));
            }
            else
            {
                bool fed = r.Bo();
                if (tanks.TryGetValue(id, out var t)) t.fed = fed;
            }
        }

        void WriteBreedSnapshot(W w)
        {
            foreach (var t in tanks.Values)
            {
                if (t.eggs != null) WriteEggs(w.B(Op.Breed).B(0).I(t.id), t.eggs.at, t.eggs.kids);
                if (t.fed) w.B(Op.Breed).B(2).I(t.id).Bo(true);
            }
        }

        // ------------------------------------------------------------------ save (shop format 10)
        static void WriteClutch(W w, TankRt t)
        {
            w.Bo(t.fed);
            WriteEggs(w, t.eggs != null ? t.eggs.at : Vector3.zero, t.eggs?.kids);
        }

        static Clutch ReadClutch(R r, out bool fed)
        {
            fed = r.Bo();
            return ReadEggs(r);
        }

        static Clutch NoClutch(out bool fed) { fed = false; return null; }

        // ------------------------------------------------------------------ Fishdex rewards, the special of the day
        /// <summary>Cmd.DexClaim: somebody picks up a reward.</summary>
        void OnDexClaim(ulong from, R r)
        {
            int i = r.B();
            var m = Meta.I;
            if (i >= DexGoals.All.Length || !DexGoals.Ready(m, i)) return;
            var g = DexGoals.All[i];
            m.dexPaid |= 1 << i;
            m.money += g.money;
            S_Stat(Stat.Earned, g.money);
            string what = "$" + g.money;
            if (g.gift != PM.None)
            {
                var d = ItemDB.ByModel(g.gift);
                if (locId == 0) DeliverNow(d, 1); else pendingDeliveries.Add((ItemDB.Package, d.id, 1));
                what += (d.name.StartsWith("The ") ? " and " : " and the ") + d.name + (locId == 0 ? " (by the delivery door)" : " (waiting at the shop)");
            }
            S_Toast("Fishdex reward: " + what + "!", ToastKind.Money);
            var np = NetPlayer.Get(from);
            if (np != null) S_Sound(SfxId.Cash, np.transform.position);
            S_Meta();
        }

        /// <summary>Is this the FishMart's special today, still on the shelf?</summary>
        static bool SpecialOpen(int sp)
        {
            var s = Morphs.Special(Meta.I.day, Meta.I.Level);
            return s != null && s.id == sp && Meta.I.specialDay != Meta.I.day;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The Reef Nursery on the server: renting a pen, what the tide does, selling young animals to Sea Life Bay, and fish that
    /// travel in the van (<see cref="SeaPen"/> has the numbers).</summary>
    public partial class World
    {
        /// <summary>The van stands in the yard of the nursery.</summary>
        public bool VanAtNursery => locId == 0 && info != null && Locations.InNurseryYard(root.InverseTransformPoint(vanPos));

        /// <summary>Tests: the van stands somewhere else.</summary>
        public void TestVan(Vector3 at, float yaw)
        {
            E(Op.Van).B(1).V(at).F(yaw).F(yaw).B(0);
            Commit();
        }

        void RentPen(ulong from, int n)
        {
            var np = NetPlayer.Get(from);
            if (np == null || !AtShop || n < 0 || n >= info.pens.Count) return;
            var slot = info.pens[n];
            if (Vector3.Distance(np.transform.position, root.TransformPoint(slot.hatch)) > 5f) return;
            var m = Meta.I;
            if (SeaPen.Has(m, n))
            {
                S_Toast("This one is ours. Press [E] at the glass with a bag or a bucket of fish, or use the net.", ToastKind.Info, from);
                return;
            }
            if (m.Level < SeaPen.Level(m))
            {
                S_Toast("Captain Roe wants to see some experience first: level " + SeaPen.Level(m) + ".", ToastKind.Warn, from);
                S_Sound(SfxId.Error, np.AimPoint);
                return;
            }
            int cost = SeaPen.Price(m);
            if (m.money < cost)
            {
                S_Toast("Not enough money! The next pen costs $" + cost + ".", ToastKind.Bad, from);
                S_Sound(SfxId.Error, np.AimPoint);
                return;
            }
            m.pens |= 1 << n;
            S_Stat(Stat.Spent, cost);
            var t = SpawnPen(n);
            Money(-cost, slot.title + " is ours!");
            S_Sound(SfxId.Ding, np.AimPoint);
            S_Fx(0, SurfaceOf(t), Vector3.up);
            Letter(1 << 18, "Captain Roe (Reef Nursery)",
                "Welcome aboard! Here is all there is to know. SALT WATER fish only, the sea is particular about that. Two grown-ups of one kind, and most nights you'll have eggs: no plants needed, no filter, no heater, the tide does the work. Throw in some food in the evening and they fall in love twice as fast. The little ones need two or three days. Then you take them to your shop, or drop them in the blue tub on my pier: Sea Life Bay pays more for an animal that was born here than any shop asks for one. What they want most is written on the board, and it changes every day.\n\nFish in a bucket? Go to your van and press [E]: they get bagged for the road. Down here you take the bags out again the same way.");
        }

        TankRt SpawnPen(int n) => S_SpawnTank(SeaPen.Spec(n), info.pens[n].pos, info.pens[n].yaw, 1f, 0f, Water.Salt, 900 + n, 0, true);

        /// <summary>After loading: every pen we rent stands in the sea.</summary>
        void LostPens()
        {
            for (int n = 0; n < info.pens.Count; n++) if (SeaPen.Has(Meta.I, n) && SeaPens.Rented(n) == null) SpawnPen(n);
        }

        /// <summary>High tide, low tide: a pen is always full, clear and full of air.</summary>
        void Tide(TankRt t, float dt)
        {
            t.level = Mathf.Min(1f, t.level + dt * 0.05f);
            t.murk = Mathf.Max(0f, t.murk - dt * 0.02f);
            t.airOut = false;
            t.oxygen = 1f;
        }

        // ------------------------------------------------------------------ the blue tub on the pier
        /// <summary>What Sea Life Bay (or the bin at home) gives for these.</summary>
        public static int FishWorth(List<FishRt> list, bool tub)
        {
            int sum = 0;
            foreach (var f in list)
                sum += f.a.state == FishState.Dead ? 1 : SeaPen.Worth(f.a.sp, tub && f.bred && f.a.sick < 0.3f
                    && f.a.sp.water == Water.Salt, f.young > 0, Meta.I.day);
            return sum;
        }

        void SellFishTo(bool tub, List<FishRt> list, Vector3 at)
        {
            int total = FishWorth(list, tub), born = 0;
            var hotOnes = new List<FishRt>();
            foreach (var f in list)
            {
                Meta.I.fishSold++;
                if (f.bred) born++;
                if (f.hot && f.a.state != FishState.Dead) hotOnes.Add(f);
                S_RemoveFish(f);
            }
            if (tub) S_Stat(Stat.Earned, total);
            Money(total, !tub ? "Sold fish at the bin" : born > 0 ? "Sea Life Bay loves them!" : "Sold fish to Sea Life Bay", at);
            foreach (var f in hotOnes) HotSold(f, false);
            if (hotOnes.Count > 0) { CheckRaid(); S_Meta(); } // once, after the whole batch: a raid confiscates every other hot fish
        }

        /// <summary>[E] at the tub: a bucket is emptied into it, a bag goes in as it is.</summary>
        void SeaLifeTub(ulong from, PropRt held)
        {
            if (held != null && held.def.model == PM.Bucket)
            {
                var all = FishIn(FC.Bucket, held.id).FindAll(f => f.a.sp.critter == null);
                all.RemoveAll(f => f.a.state == FishState.Dead);
                if (all.Count > 0)
                {
                    SellFishTo(true, all, held.T.position);
                    S_Fx(0, held.T.position + Vector3.up * 0.2f, Vector3.up);
                    return;
                }
            }
            if (held != null && held.def.model == PM.FishBag)
            {
                int price = SeaPen.Worth(FishDB.Get(held.content), false, false, Meta.I.day) * Mathf.Max(1, held.count);
                var at = held.T.position;
                S_RemoveProp(held);
                Money(price, "Sold " + Workshop.Name(held), at);
                return;
            }
            S_Toast("Sea Life Bay takes fish: bring them in your net, a bucket or a bag. Those that were born here pay best.",
                ToastKind.Info, from);
        }

        // ------------------------------------------------------------------ fish in the van
        /// <summary>Fish can't ride in an open bucket: at the van they are put into bags, one kind each. False = there is nothing in
        /// it.</summary>
        bool BagForTheRoad(ulong from, PropRt bucket)
        {
            var all = FishIn(FC.Bucket, bucket.id).FindAll(f => f.a.sp.critter == null);
            if (all.Count == 0) return false;
            int bags = 0, packed = 0, stay = 0;
            bool full = false;
            var kinds = new Dictionary<int, List<FishRt>>();
            foreach (var f in all)
            {
                if (f.a.state == FishState.Dead || f.a.sick >= 0.3f || f.young > 0 || f.hot) { stay++; continue; }
                if (!kinds.TryGetValue(f.a.sp.id, out var l)) kinds[f.a.sp.id] = l = new List<FishRt>();
                l.Add(f);
            }
            foreach (var kv in kinds)
                for (int i = 0; i < kv.Value.Count; i += 10)
                {
                    if (vanCargo.Count >= CargoMax) { full = true; break; }
                    int n = Mathf.Min(10, kv.Value.Count - i);
                    vanCargo.Add(new Cargo { item = ItemDB.FishBag, content = kv.Key, count = n });
                    for (int k = 0; k < n; k++) S_RemoveFish(kv.Value[i + k]);
                    bags++;
                    packed += n;
                }
            if (bags > 0)
            {
                E(Op.Van).B(2).I(vanCargo.Count);
                Commit();
                S_Sound(SfxId.Splash, vanPos + Vector3.up);
                S_Sound(SfxId.Door, vanPos + Vector3.up);
            }
            S_Toast(bags == 0 && full ? "The van is full! Park it at the shop to unload."
                : bags == 0 ? "They stay in the bucket: too small, too ill or too famous to travel."
                : packed + " fish in " + bags + (bags == 1 ? " bag" : " bags") + ", ready for the road (" + vanCargo.Count + "/" + CargoMax
                    + ")."
                    + (stay > 0 ? " The other " + stay + " can't travel." : ""), bags > 0 ? ToastKind.Good : ToastKind.Warn, from);
            return true;
        }

        /// <summary>In the yard of the nursery the van can be unloaded piece by piece: fish first.</summary>
        void TakeFromVan(ulong from)
        {
            var np = NetPlayer.Get(from);
            if (np == null || vanCargo.Count == 0 || HeldBy(from) != null) return;
            if (Vector3.Distance(np.transform.position, vanPos) > 7f) return;
            int i = vanCargo.FindLastIndex(c => c.item == ItemDB.FishBag);
            if (i < 0) i = vanCargo.Count - 1;
            var c0 = vanCargo[i];
            vanCargo.RemoveAt(i);
            var chest = np.transform.position + Vector3.up * 1.2f + np.transform.forward * 0.45f;
            S_SpawnProp(c0.item, chest, Quaternion.Euler(0, np.transform.eulerAngles.y, 0), c0.broken, -1, -1, c0.ds, c0.da, c0.content,
                c0.count, from);
            E(Op.Van).B(2).I(vanCargo.Count);
            Commit();
            S_Sound(SfxId.Door, vanPos + Vector3.up);
        }
    }
}

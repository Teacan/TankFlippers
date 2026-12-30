using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Spilled water lying on the floor. Server state, replicated with <see cref="Op.Puddle"/>; positions are
    /// root-local, like floor fish.</summary>
    public class PuddleRt
    {
        public int id;
        public Vector3 pos;
        public float litres, sentL;
        /// <summary>Dirty water (a flooded job): drawn brown.</summary>
        public bool dirty;
        public PuddleView v;
    }

    /// <summary>Loose water: puddles (spills, overflowing tanks, thrown buckets and bags, mopped up with the mop), the fish
    /// bucket's own water (it starts empty: scoop it from a tank or fill it from a trailer hose) and what happens when
    /// a bucket or a fish bag hits something mid-throw.</summary>
    public partial class World
    {
        public readonly Dictionary<int, PuddleRt> puddles = new Dictionary<int, PuddleRt>();
        int nextPuddleId = 1;
        float puddleTick, overflowToastAt, bucketWarnAt;
        readonly List<(PropRt p, Vector3 at, bool person)> spills = new List<(PropRt, Vector3, bool)>();
        /// <summary>A full fish bucket holds this many litres; its <see cref="PropRt.count"/> is the percent full and its
        /// <see cref="PropRt.content"/> the <see cref="Water"/> type (0 or less = fresh).</summary>
        public static float BucketLitres => Travel ? 20f : 10f;
        /// <summary>The bucket has been upgraded to a little tank with a handle and a lid.</summary>
        public static bool Travel => Meta.I != null && Meta.I.ToolTier(ItemDB.BucketTool) >= 2;
        /// <summary>Below this many percent a bucket counts as empty: fish in it dry out and the net won't drop fish in.</summary>
        public const int BucketLow = 15;
        const float MaxPuddleL = 80f;
        const int MaxPuddles = 24;

        public static float PuddleRadius(float l) => Mathf.Clamp(0.16f + Mathf.Sqrt(Mathf.Max(0f, l)) * 0.24f, 0.16f, 1.9f);

        public static float TankLitres(TankRt t)
        {
            if (t.Viv) return t.v.PoolLitres;
            var s = t.v.spec.size;
            float k = t.v.K;
            return Mathf.Max(1f, s.x * s.y * 0.92f * s.z * k * k * k * 1000f);
        }

        public float WetLitres()
        {
            float l = 0;
            foreach (var p in puddles.Values) l += p.litres;
            return l;
        }

        public static int BucketPct(PropRt b) => Mathf.Clamp(b.count, 0, 100);
        public static Water BucketType(PropRt b) => b.content <= 0 || b.content > (int)Water.Brackish ? Water.Fresh : (Water)b.content;
        static Water Mix(Water a, Water b) => a == Water.None ? b : b == Water.None ? a : a == b ? a : Water.Brackish;

        // ------------------------------------------------------------------ apply (everyone)
        void ApplyPuddle(R r)
        {
            byte sub = r.B();
            int id = r.I();
            if (sub != 1)
            {
                var pos = r.V();
                float l = r.F();
                if (!synced || root == null) return;
                if (!puddles.TryGetValue(id, out var p)) { p = new PuddleRt { id = id }; puddles[id] = p; }
                p.pos = pos;
                p.litres = l;
                p.sentL = l;
                p.dirty = sub == 2;
                if (p.v == null) p.v = PuddleView.Create(root, id, p.dirty);
                p.v.Set(pos, PuddleRadius(l));
                if (id >= nextPuddleId) nextPuddleId = id + 1;
            }
            else if (puddles.TryGetValue(id, out var p))
            {
                if (p.v != null) p.v.Dry();
                puddles.Remove(id);
            }
        }

        void WritePuddleSnapshot(W w)
        {
            foreach (var p in puddles.Values) w.B(Op.Puddle).B(p.dirty ? (byte)2 : (byte)0).I(p.id).V(p.pos).F(p.litres);
        }

        void ClearPuddles() { puddles.Clear(); spills.Clear(); } // the views go with the location's root

        public PuddleRt PuddleAt(Vector3 world, float extra = 0f)
        {
            if (root == null) return null;
            var lp = ToLocalRoot(world);
            PuddleRt best = null;
            float bd = float.MaxValue;
            foreach (var p in puddles.Values)
            {
                if (Mathf.Abs(p.pos.y - lp.y) > 0.35f) continue;
                float d = new Vector2(p.pos.x - lp.x, p.pos.z - lp.z).magnitude - PuddleRadius(p.litres);
                if (d < extra && d < bd) { bd = d; best = p; }
            }
            return best;
        }

        // ------------------------------------------------------------------ server
        /// <summary>Spill water at a world point: it runs down to the floor and joins a puddle there, or starts one.</summary>
        public void S_Puddle(Vector3 world, float litres, bool dirty = false)
        {
            if (litres < 0.05f || root == null) return;
            var at = world;
            if (Physics.Raycast(world + Vector3.up * 0.4f, Vector3.down, out var hit, 30f, Layers.M(Layers.Default),
                QueryTriggerInteraction.Ignore))
                at = hit.point;
            var lp = ToLocalRoot(at);
            PuddleRt best = null;
            float bd = float.MaxValue;
            foreach (var p in puddles.Values)
            {
                if (Mathf.Abs(p.pos.y - lp.y) > 0.25f) continue;
                float d = new Vector2(p.pos.x - lp.x, p.pos.z - lp.z).magnitude;
                if (d < PuddleRadius(p.litres) + 0.25f && d < bd) { bd = d; best = p; }
            }
            if (best == null && puddles.Count >= MaxPuddles)
                foreach (var p in puddles.Values)
                {
                    float d = (p.pos - lp).sqrMagnitude;
                    if (d < bd) { bd = d; best = p; }
                }
            if (best != null)
            {
                float l = Mathf.Min(MaxPuddleL, best.litres + litres);
                var np = Vector3.Lerp(best.pos, lp, Mathf.Clamp01(litres / Mathf.Max(0.01f, l)) * 0.5f); // it creeps toward the new water
                E(Op.Puddle).B(best.dirty ? (byte)2 : (byte)0).I(best.id).V(np).F(l);
            }
            else E(Op.Puddle).B(dirty ? (byte)2 : (byte)0).I(nextPuddleId++).V(lp).F(Mathf.Min(MaxPuddleL, litres));
            Commit();
        }

        /// <summary>Puddles slowly dry up (a small spill in a few minutes, a flood takes ages: mop it).</summary>
        void PuddleTick(float dt)
        {
            RunSpills();
            puddleTick += dt;
            if (puddleTick < 2f) return;
            float step = puddleTick;
            puddleTick = 0;
            if (puddles.Count == 0) return;
            List<PuddleRt> gone = null;
            foreach (var p in puddles.Values)
            {
                p.litres -= step * (0.004f + p.litres * 0.0012f);
                if (p.litres <= 0.05f) (gone ??= new List<PuddleRt>()).Add(p);
                else if (Mathf.Abs(PuddleRadius(p.litres) - PuddleRadius(p.sentL)) > 0.03f)
                {
                    E(Op.Puddle).B(p.dirty ? (byte)2 : (byte)0).I(p.id).V(p.pos).F(p.litres);
                }
            }
            if (gone != null) foreach (var p in gone) E(Op.Puddle).B(1).I(p.id);
            Commit();
        }

        /// <summary>Mopping: take up to <paramref name="amount"/> litres out of a puddle.</summary>
        void MopCmd(ulong from, R r)
        {
            int id = r.I();
            float amount = Mathf.Clamp(r.F(), 0f, 0.6f);
            var np = NetPlayer.Get(from);
            if (np == null || !puddles.TryGetValue(id, out var p) || root == null) return;
            var wp = root.TransformPoint(p.pos);
            if (Vector3.Distance(Flat(np.transform.position), Flat(wp)) > 2.6f + PuddleRadius(p.litres)) return;
            float l = p.litres - amount;
            if (l <= 0.05f)
            {
                E(Op.Puddle).B(1).I(id);
                S_Fx(1, wp + Vector3.up * 0.05f, Vector3.up);
                S_Sound(SfxId.Sparkle, wp);
                if (puddles.Count <= 1) S_Toast("Floor's dry. Nice mopping!", ToastKind.Good, from);
            }
            else E(Op.Puddle).B(p.dirty ? (byte)2 : (byte)0).I(id).V(p.pos).F(l);
            Commit();
        }

        bool NearTank(NetPlayer np, TankRt t) =>
            np != null && t.v != null
                && Vector3.Distance(np.transform.position, t.v.transform.position) <= Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f
                    + 2.5f;

        /// <summary>Pour litres of water into a tank: mixes the water type like the hoses do, and what doesn't fit runs
        /// over the rim onto the floor (in a vivarium: into the bank).</summary>
        void AddWater(TankRt t, Water type, float litres, ulong from)
        {
            float tl = TankLitres(t), add = litres / tl, room = Mathf.Max(0f, 1f - t.level);
            if (t.level < 0.06f) SetWet(t, type);
            else if (type != t.Wet && t.Wet != Water.Brackish && type != Water.None)
            {
                SetWet(t, Water.Brackish);
                S_Toast("You mixed fresh and salt water! It's BRACKISH now. Drain it fully to reset.", ToastKind.Warn, from);
            }
            t.level = Mathf.Min(1f, t.level + add);
            S_Water(t);
            if (add > room && !t.Viv) Overflow(t, (add - room) * tl);
        }

        /// <summary>The tank is full and more water comes in: it runs over the front rim and puddles on the floor.</summary>
        void Overflow(TankRt t, float litres)
        {
            if (litres < 0.02f || t.v == null) return;
            if (t.v.spec.Pond) return; // a pond just floods its own lawn
            var s = t.v.spec.size;
            var front = t.v.transform.TransformPoint(new Vector3(0, t.v.glassBottom + s.y * 0.5f, s.z * 0.5f + 0.3f));
            S_Puddle(front, litres);
            if (Time.time - overflowToastAt > 6f)
            {
                overflowToastAt = Time.time;
                S_Toast("The tank is overflowing! Water all over the floor: grab the MOP.", ToastKind.Warn);
                S_Fx(0, t.v.transform.TransformPoint(new Vector3(0, t.v.glassBottom + s.y, s.z * 0.5f)), Vector3.forward);
            }
        }

        void FishToTank(FishRt f, TankRt t, ulong from)
        {
            f.a.dryTime = 0;
            var lp = DropSpot(t, f.a.sp, Vector3.zero);
            f.a.pos = lp;
            if (locId == 0) { f.stolen = false; f.a.owned = false; }
            S_MoveFish(f, FC.Tank, t.id, lp);
            if (f.a.sp.water != t.Wet && f.a.sp.water != Water.None)
                S_Toast(f.a.sp.name + " is a " + f.a.sp.water + "water fish! Wrong tank!", ToastKind.Warn, from);
        }

        /// <summary>A setup job's fish belong to the client from the moment they leave the bag (counted, fined if they die).</summary>
        void MarkSetupFish(FishRt f)
        {
            if (f == null || Meta.I.job == null || !Meta.I.job.Setup || locId != Meta.I.job.loc) return;
            jobFish.Add(f.a.uid);
            jobFishCaught.Add(f.a.uid);
        }

        /// <summary>Whenever fish are put back into the bucket by the game (a player left, got caught, a save loaded),
        /// make sure it has water for them.</summary>
        public void TestFillBucket(PropRt b) => BucketWaterFor(b);

        void BucketWaterFor(PropRt b)
        {
            if (b == null || BucketPct(b) >= 60) return;
            E(Op.PropContent).I(b.id).I(b.content > 0 ? b.content : (int)Water.Fresh).I(60);
            Commit();
        }

        /// <summary>Cmd.Bucket: 0 scoop from a tank, 1 pour into a tank, 2 fill from a trailer hose, 3 tip it out.</summary>
        void BucketCmd(ulong from, R r)
        {
            byte sub = r.B();
            int bid = r.I(), target = r.I();
            var np = NetPlayer.Get(from);
            if (np == null || !props.TryGetValue(bid, out var b)) return;
            if (b.def.model == PM.TCarrier) { CarrierCmd(from, np, b, sub, target); return; }
            if (b.def.model != PM.Bucket) return;
            int pct = BucketPct(b);
            switch (sub)
            {
                case 0: // scoop water out of a tank
                {
                    if (b.holder != from || !tanks.TryGetValue(target, out var t) || !NearTank(np, t) || t.Dry) return;
                    if (pct >= 100) { S_Toast("The bucket is already full.", ToastKind.Info, from); return; }
                    if (t.level < 0.08f)
                    {
                        S_Toast("Not enough water in there to scoop.", ToastKind.Info, from);
                        return;
                    }
                    float tl = TankLitres(t);
                    float take = Mathf.Min((100 - pct) / 100f * BucketLitres, (t.level - 0.05f) * tl);
                    if (take <= 0.05f) return;
                    t.level = Mathf.Clamp01(t.level - take / tl);
                    S_Water(t);
                    int n = Mathf.Clamp(pct + Mathf.CeilToInt(take / BucketLitres * 100f), 0, 100);
                    var type = pct <= 2 ? t.Wet : Mix(BucketType(b), t.Wet);
                    if (type == Water.None) type = Water.Fresh;
                    E(Op.PropContent).I(b.id).I((int)type).I(n);
                    Commit();
                    S_Sound(SfxId.Splash, b.T.position);
                    S_Fx(8, SurfaceOf(t), Vector3.up);
                    S_Toast("Scooped " + Mathf.Max(1, Mathf.RoundToInt(take)) + " L of " + type.ToString().ToLower()
                        + " water into the bucket.", ToastKind.Good, from);
                    break;
                }
                case 1: // pour the bucket into a tank: the water and any fish in it go in
                {
                    if (b.holder != from || !tanks.TryGetValue(target, out var t) || !NearTank(np, t)) return;
                    if (t.Dry)
                    {
                        S_Toast("That's a terrarium! Don't flood the poor things.", ToastKind.Warn, from);
                        return;
                    }
                    var inB = FishIn(FC.Bucket, b.id);
                    if (t.Viv && inB.Find(f => TooBig(f.a.sp)) is FishRt big)
                    {
                        S_Toast(Refuses(big.a.sp, t), ToastKind.Warn, from);
                        return;
                    }
                    float litres = pct / 100f * BucketLitres;
                    if (litres < 0.2f && inB.Count == 0)
                    {
                        S_Toast("The bucket is empty.", ToastKind.Info, from);
                        return;
                    }
                    if (litres >= 0.2f) AddWater(t, BucketType(b), litres, from);
                    foreach (var f in inB) FishToTank(f, t, from);
                    if (inB.Count > 0 && t.level < 0.3f) S_Toast("Not much water in there for the fish!", ToastKind.Warn, from);
                    E(Op.PropContent).I(b.id).I(b.content).I(0);
                    Commit();
                    S_Fx(0, SurfaceOf(t), Vector3.up);
                    S_Sound(SfxId.Splash, t.v.transform.position);
                    break;
                }
                case 2: // fill from a trailer hose (the bucket stands on the floor, or someone holds it)
                {
                    if (target < 0 || target >= hoseHolder.Length || hoseHolder[target] != from) return;
                    if (Vector3.Distance(Flat(np.transform.position), Flat(b.T.position)) > 3.5f) return;
                    if (pct >= 100) { S_Puddle(b.T.position, 0.3f); return; } // it just runs over
                    var type = target == 1 ? Water.Salt : Water.Fresh;
                    var nt = pct <= 2 ? type : Mix(BucketType(b), type);
                    int n = Mathf.Min(100, pct + 10);
                    if (nt == Water.Brackish && BucketType(b) != Water.Brackish)
                        S_Toast("Fresh and salt in one bucket: that's brackish water now.", ToastKind.Warn, from);
                    E(Op.PropContent).I(b.id).I((int)nt).I(n);
                    Commit();
                    if (n >= 100) S_Toast("Bucket full of " + nt.ToString().ToLower() + " water.", ToastKind.Good, from);
                    break;
                }
                case 3: // tip it out on the floor
                {
                    if (b.holder != from) return;
                    float litres = pct / 100f * BucketLitres;
                    var inB = FishIn(FC.Bucket, b.id);
                    if (litres < 0.2f && inB.Count == 0) return;
                    var at = b.T.position + np.transform.forward * 0.35f;
                    foreach (var f in inB)
                        S_MoveFish(f, FC.Floor, 0,
                            ToLocalRoot(at + new Vector3(Random.Range(-0.15f, 0.15f), 0.1f, Random.Range(-0.15f, 0.15f))));
                    S_Puddle(at, litres);
                    E(Op.PropContent).I(b.id).I(b.content).I(0);
                    Commit();
                    S_Fx(0, at, Vector3.up);
                    S_Sound(SfxId.Splash, at);
                    if (inB.Count > 0) S_Toast("SPLOSH! The fish are flopping on the floor: net them up!", ToastKind.Warn, from);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ thrown buckets and bags
        /// <summary>Called by the flight code (inside the props loop, so the spill runs a moment later).</summary>
        void QueueSpill(PropRt p, Vector3 at, bool person)
        {
            if (!IsServer || p == null) return;
            if (!ItemDB.IsBucket(p.def.model) && !ItemDB.IsBag(p.def.model) && p.def.model != PM.EggNest) return;
            foreach (var s in spills) if (s.p == p) return;
            spills.Add((p, at, person));
        }

        void RunSpills()
        {
            if (spills.Count == 0) return;
            var list = new List<(PropRt p, Vector3 at, bool person)>(spills);
            spills.Clear();
            foreach (var s in list) S_Spill(s.p, s.at, s.person);
        }

        TankRt WaterTankAt(Vector3 world)
        {
            foreach (var t in tanks.Values)
                if (t.v != null && t.level > 0.1f && t.v.InsideTank(world, 0.04f)
                    && (!t.Viv || t.v.Depth(t.v.WorldToLocal(world).x, t.v.WorldToLocal(world).z) > 0.02f))
                    return t;
            return null;
        }

        /// <summary>A thrown bucket or bag hit something: the water splashes out and the fish flop on the floor (or swim
        /// off, when it came down in a tank). A bag bursts; a bucket just empties.</summary>
        void S_Spill(PropRt p, Vector3 at, bool person)
        {
            if (p == null || !props.ContainsKey(p.id) || root == null) return;
            if (p.def.model == PM.TCarrier || p.def.model == PM.CritterBox) { SpillCritters(p, at); return; }
            if (p.def.model == PM.EggNest) { Scramble(p, at); return; }
            var tank = WaterTankAt(at);
            int nFish;
            if (p.def.model == PM.Bucket)
            {
                var inB = FishIn(FC.Bucket, p.id);
                float litres = BucketPct(p) / 100f * BucketLitres;
                if (inB.Count == 0 && litres < 0.3f) return; // an empty bucket just bonks
                if (Travel && tank == null) return; // (it has a lid)
                nFish = inB.Count;
                if (tank != null)
                {
                    if (litres >= 0.2f) AddWater(tank, BucketType(p), litres, NoOne);
                    foreach (var f in inB) FishToTank(f, tank, NoOne);
                }
                else
                {
                    foreach (var f in inB)
                        S_MoveFish(f, FC.Floor, 0,
                            ToLocalRoot(at + new Vector3(Random.Range(-0.25f, 0.25f), 0.15f, Random.Range(-0.25f, 0.25f))));
                    S_Puddle(at, litres);
                }
                E(Op.PropContent).I(p.id).I(p.content).I(0);
                Commit();
            }
            else
            {
                nFish = Mathf.Max(1, p.count);
                int sp = p.content;
                S_RemoveProp(p);
                for (int i = 0; i < nFish; i++)
                {
                    FishRt f;
                    if (tank != null)
                    {
                        var lp = DropSpot(tank, FishDB.Get(sp), Vector3.zero);
                        f = S_SpawnFish(sp, FC.Tank, tank.id, lp, 0, false, false);
                    }
                    else f = S_SpawnFish(sp, FC.Floor, 0,
                        ToLocalRoot(at + new Vector3(Random.Range(-0.2f, 0.2f), 0.12f, Random.Range(-0.2f, 0.2f))), 0, false, false);
                    MarkSetupFish(f);
                }
                if (tank == null) S_Puddle(at, 1.2f);
                S_Sound(SfxId.Pop, at);
            }
            S_Fx(0, at + Vector3.up * 0.1f, Vector3.up);
            S_Fx(8, at + Vector3.up * 0.2f, Vector3.up);
            S_Sound(SfxId.Splash, at);
            if (tank != null)
                S_Toast(nFish > 0 ? "SPLASH! Straight into the tank. Nice shot!" : "SPLASH! Right into the tank.", ToastKind.Good);
            else if (nFish > 0)
                S_Toast((p.def.model == PM.FishBag ? "The bag burst! " : "SPLOSH! ") + nFish + (nFish == 1 ? " fish is" : " fish are")
                    + " flopping on the floor: net " + (nFish == 1 ? "it" : "them") + " up, quick!", ToastKind.Warn);
            else if (person) S_Toast("SPLOSH! Somebody's soaked.", ToastKind.Info);
        }

        /// <summary>Fish in a bucket without water dry out like fish on the floor (a little slower).</summary>
        void BucketFishTick(FishRt f, float dt)
        {
            if (f.a.sp.critter != null) { f.a.dryTime = 0; return; } // (dry and comfortable in the carrier)
            if (!props.TryGetValue(f.cid, out var b) || BucketPct(b) >= BucketLow) { f.a.dryTime = 0; return; }
            f.a.dryTime += dt * Meta.I.HardyMul * 0.75f;
            if (f.a.dryTime > 4f && Time.time - bucketWarnAt > 15f)
            {
                bucketWarnAt = Time.time;
                S_Toast("The fish bucket has no water! Fill it from a tank or the trailer hose, fast!", ToastKind.Bad);
            }
            if (f.a.dryTime > 30f) KillFish(f, "left in an empty bucket");
        }
    }
}

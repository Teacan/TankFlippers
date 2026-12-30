using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The net: swing, dip, scoop, let go, pocket, and customers who are watching.</summary>
    public partial class World
    {
        void OnNetRelease(ulong from, R r)
        {
            byte kind = r.B();
            int target = r.I();
            var at = r.V();
            NetRelease(from, kind, target, at);
        }

        void OnNetDrop(ulong from, R r)
        {
            var at = r.V();
            foreach (var f in FishIn(FC.Net, (int)from))
            {
                f.a.dryTime = 0;
                S_MoveFish(f, FC.Floor, 0, ToLocalRoot(at + UnityEngine.Random.insideUnitSphere * 0.1f));
            }
        }

        void OnNetPocket(ulong from, NetPlayer np)
        {
            var net = FishIn(FC.Net, (int)from);
            if (net.Count == 0) return;
            foreach (var f in net)
            {
                bool customers = f.a.owned && locId != 0;
                if (customers && CustomerSees(np))
                {
                    CaughtStealing(from, f);
                    return;
                }
                if (customers) { f.stolen = true; Meta.I.fishStolen++; }
                S_MoveFish(f, FC.Pocket, (int)from, Vector3.zero);
            }
            S_Sound(SfxId.Pocket, np != null ? np.transform.position : Vector3.zero);
            S_Toast(net.Count == 1 ? "Pocketed " + net[0].a.sp.name + ". Shhh..." : "Pocketed " + net.Count + " fish. Shhh...",
                ToastKind.Sneaky, from);
            S_Meta();
        }

        void OnNetFromPocket(ulong from)
        {
            var pocket = FishIn(FC.Pocket, (int)from);
            if (pocket.Count == 0)
            {
                S_Toast("Your pockets are empty (of fish).", ToastKind.Info, from);
                return;
            }
            var f = pocket[0];
            if (NetFull(from, f.a.sp)) return;
            f.a.dryTime = 0;
            S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
        }

        void OnNetScoop(ulong from, R r, NetPlayer np)
        {
            int bucket = r.I();
            var inB = FishIn(FC.Bucket, bucket);
            if (inB.Count == 0) return;
            var f = inB[0];
            if (NetFull(from, f.a.sp))
            {
                S_Toast(FullText(f.a.sp), ToastKind.Info, from);
                return;
            }
            f.a.dryTime = 0;
            S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
            S_Sound(SfxId.Splash, np != null ? np.AimPoint : Vector3.zero);
        }

        void OnNetSlap(ulong from, R r, NetPlayer np)
        {
            ulong target = r.U();
            var victim = NetPlayer.Get(target);
            if (victim == null || np == null || CountFish(FC.Net, (int)from) == 0) return;
            if (Vector3.Distance(victim.transform.position, np.transform.position) > 2.6f) return;
            S_Fx(8, victim.transform.position + Vector3.up * 1.5f,
                (victim.transform.position - np.transform.position).normalized);
            NetGame.I.Knock(target, (victim.transform.position - np.transform.position).normalized * 3.5f + Vector3.up * 2f,
                "FISH SLAP!");
            S_Stat(Stat.Slaps);
            S_Meta();
        }

        void OnNetCatch(ulong from, R r, NetPlayer np)
        {
            int uid = r.I(), tankId = r.I();
            var at = r.V();
            NetCatch(from, np, uid, tankId, at);
        }

        // ------------------------------------------------------------------ net
        void NetSwing(ulong from, int tankId, Vector3 hit)
        {
            NightNoise(4f, from); // splashing about in someone's tank at night
            int cap = NetCapacity();
            if (tankId < 0)
            {
                FishRt fl = null;
                float fd = 0.45f;
                foreach (var f in fish.Values) if (f.c == FC.Floor)
                {
                    float d = Vector3.Distance(f.v.transform.position, hit);
                    if (d < fd) { fd = d; fl = f; }
                }
                if (fl != null && !NetFull(from, fl.a.sp))
                {
                    fl.a.dryTime = 0;
                    S_MoveFish(fl, FC.Net, (int)from, Vector3.zero);
                    S_Sound(SfxId.Pick, hit);
                }
                return;
            }
            if (!tanks.TryGetValue(tankId, out var t)) return;
            if (CountFish(FC.Net, (int)from) >= cap)
            {
                S_Toast("Net is full!  [E] put them in a bucket or tank   [F] pocket", ToastKind.Info, from);
                return;
            }
            float radius = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.26f : 0.19f;
            FishRt best = null;
            float bestD = 999;
            foreach (var f in fish.Values)
            {
                if (f.c != FC.Tank || f.cid != tankId) continue;
                var wp = t.v.LocalToWorld(f.a.pos);
                float d = Vector3.Distance(wp, hit);
                float size = Mathf.Clamp(f.a.sp.length, 0.05f, 0.6f);
                if (f.a.sp.length > 1.0f) continue; // too big to net
                if (d < radius + size * 0.5f && d < bestD) { best = f; bestD = d; }
            }
            if (best == null) return;
            // fast skittish fish may dodge
            if (best.a.sp.behave == Behave.Skittish && srng.NextDouble() < 0.35)
            {
                S_Toast(best.a.sp.name + " dodged!", ToastKind.Info, from);
                best.a.retarget = 0;
                return;
            }
            best.a.dryTime = 0;
            S_MoveFish(best, FC.Net, (int)from, Vector3.zero);
            S_Fx((byte)(t.Land && best.a.sp.critter != null ? 1 : 0), t.v.LocalToWorld(best.a.pos), Vector3.up);
            Dex(best.a.sp.id, 2);
            if (best.a.sp.cat == FishCat.Horror)
                S_Toast("You caught... " + best.a.sp.name + ". It's staring at you.", ToastKind.Info, from);
        }

        /// <summary>Net minigame: the client saw its net hoop sweep over a fish. The server checks the claim against
        /// its own simulation (with slack for latency) and rolls a dodge that gets smaller as the fish tires.</summary>
        void NetCatch(ulong from, NetPlayer np, int uid, int tankId, Vector3 at)
        {
            if (np == null || !tanks.TryGetValue(tankId, out var t) || !fish.TryGetValue(uid, out var f)) return;
            if (f.c != FC.Tank || f.cid != tankId) return;
            if (Vector3.Distance(np.EyePos, at) > 4.5f) return;
            if (NetFull(from, f.a.sp))
            {
                S_Toast(FullText(f.a.sp), ToastKind.Info, from);
                return;
            }
            if (f.a.sp.length > 1.0f)
            {
                if (!lastGag.TryGetValue(from + 1000, out var lt) || Time.time - lt > 3f)
                {
                    lastGag[from + 1000] = Time.time;
                    S_Toast(f.a.sp.name + " is way too big for this net. It looks offended.", ToastKind.Info, from);
                }
                return;
            }
            var wp = t.v.LocalToWorld(f.a.pos);
            float hoop = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.17f : 0.13f;
            float size = Mathf.Clamp(f.a.sp.length, 0.04f, 0.6f);
            if (Vector3.Distance(wp, at) > hoop + size * 0.5f + 0.28f) return; // latency slack
            if (f.a.state != FishState.Dead)
            {
                float dodge = f.a.sp.behave == Behave.Skittish ? 0.5f
                    : f.a.sp.behave == Behave.Teleport ? 0.4f
                    : 0.06f + (int)f.a.sp.rarity * 0.07f;
                dodge *= 1f - Mathf.Clamp01(f.a.stress) * 0.85f; // tired fish give up
                if (srng.NextDouble() < dodge)
                {
                    f.a.retarget = 0;
                    f.a.stress = Mathf.Min(1f, f.a.stress + 0.25f);
                    f.a.vel += (wp - at).normalized * 0.6f;
                    if (f.a.sp.behave == Behave.Teleport)
                    {
                        f.a.pos = FishSim.RandomIn(t.Viv ? t.v.PoolBounds : t.v.SwimBoundsLocal, srng);
                        f.a.flags |= 1;
                    }
                    if (f.a.sp.critter != null) S_Toast("The " + f.a.sp.name + " slipped through your fingers!", ToastKind.Info, from);
                    else S_Toast(f.a.sp.name + (f.a.sp.behave == Behave.Teleport ? " phased right through the net!" : " wriggled out!"),
                        ToastKind.Info, from);
                    S_Fx(6, wp, Vector3.up);
                    return;
                }
            }
            f.a.dryTime = 0;
            f.a.stress = 0;
            cameFrom[uid] = tankId;
            S_MoveFish(f, FC.Net, (int)from, Vector3.zero);
            S_Fx((byte)(t.Land && f.a.sp.critter != null ? 1 : 0), wp, Vector3.up);
            S_Sound(SfxId.Catch, wp);
            S_Stat(Stat.Netted);
            Dex(f.a.sp.id, 2);
            if (f.a.sp.cat == FishCat.Horror) S_Toast("You caught... " + f.a.sp.name + ". It's staring at you.", ToastKind.Info, from);
            else if (f.a.sp.rarity >= Rarity.Rare) S_Toast("Nice catch! " + f.a.sp.name + "!", ToastKind.Good, from);
        }

        void NetRelease(ulong from, byte kind, int target, Vector3 at)
        {
            var net = FishIn(FC.Net, (int)from);
            if (net.Count == 0) return;
            if (kind == 0) // bucket
            {
                if (!props.TryGetValue(target, out var b) || !ItemDB.IsBucket(b.def.model)) return;
                bool dry = b.def.model == PM.TCarrier;
                var no = net.FindAll(f => f.a.sp.critter != null != dry);
                net.RemoveAll(f => f.a.sp.critter != null != dry);
                if (no.Count > 0)
                    S_Toast(dry ? "The carrier is dry inside. The " + no[0].a.sp.name + " goes into the bucket."
                        : "The " + no[0].a.sp.name + " can't swim! Animals with lungs go into the critter carrier.", ToastKind.Warn, from);
                if (net.Count == 0) return;
                if (dry)
                {
                    if (CountFish(FC.Bucket, b.id) + net.Count > 24)
                    {
                        S_Toast("The carrier is packed. Let some of them out first.", ToastKind.Warn, from);
                        return;
                    }
                    foreach (var f in net)
                    {
                        f.a.dryTime = 0;
                        S_MoveFish(f, FC.Bucket, b.id, Vector3.zero);
                        if (f.a.owned) Meta.I.fishSaved++;
                    }
                    S_Sound(SfxId.Clack, b.T.position);
                    S_Fx(1, b.T.position + Vector3.up * 0.2f, Vector3.up);
                    S_Meta();
                    return;
                }
                if (BucketPct(b) < BucketLow)
                {
                    S_Toast("The bucket is empty! Fill it with water first: hold it at a tank and press [E], or spray it with a trailer hose.",
                        ToastKind.Warn, from);
                    return;
                }
                // loot isn't "saved"
                foreach (var f in net)
                {
                    f.a.dryTime = 0;
                    S_MoveFish(f, FC.Bucket, b.id, Vector3.zero);
                    if (f.a.owned && !f.hot) Meta.I.fishSaved++;
                }
                S_Fx(0, b.T.position + Vector3.up * 0.3f, Vector3.up);
                S_Meta();
            }
            else if (kind == 1) // tank
            {
                if (!tanks.TryGetValue(target, out var t)) return;
                Vector3 near;
                {
                    var no = net.Find(f => Refuses(f.a.sp, t) != null);
                    if (no != null) S_Toast(Refuses(no.a.sp, t), ToastKind.Warn, from);
                    net.RemoveAll(f => Refuses(f.a.sp, t) != null);
                    near = t.v.WorldToLocal(at);
                    bool any = false;
                    foreach (var f in net) if (f.a.sp.critter != null)
                    {
                        CritterToTank(f, t, near);
                        any = true;
                        if (f == net[0]) { ClimateHint(t, f.a.sp, from); CompanyHint(t, f.a.sp, from); }
                    }
                    net.RemoveAll(f => f.a.sp.critter != null);
                    if (any) { S_SplashIn(t); S_Sound(SfxId.Pop, t.v.LocalToWorld(near)); }
                    if (net.Count == 0) return;
                }
                if (t.level < 0.35f)
                {
                    S_Toast("Not enough water in this tank! Fill it from the water trailer first.", ToastKind.Warn, from);
                    return;
                }
                foreach (var f in net)
                {
                    f.a.dryTime = 0;
                    var lp = DropSpot(t, f.a.sp, near);
                    f.a.pos = lp;
                    S_MoveFish(f, FC.Tank, t.id, lp);
                    if (f.a.sp.water != t.Wet && f.a.sp.water != Water.None)
                        S_Toast(f.a.sp.name + " is a " + f.a.sp.water + "water fish! Wrong tank!", ToastKind.Warn, from);
                    if (locId == 0 && f.stolen) f.stolen = false;
                    if (locId == 0) f.a.owned = false;
                }
                CompanyHint(t, net[0].a.sp, from);
                S_Fx(0, SurfaceOf(t), Vector3.up);
            }
            else if (kind == 2) // sell bin
            {
                int total = 0;
                var hotOnes = new List<FishRt>();
                foreach (var f in net)
                {
                    int price = f.a.state == FishState.Dead ? 1 : Mathf.Max(f.young > 0 ? 1 : 3, Mathf.RoundToInt(f.a.sp.price * (f.young > 0 ? 0.15f : 0.5f)));
                    total += price;
                    Meta.I.fishSold++;
                    if (f.hot && f.a.state != FishState.Dead) hotOnes.Add(f);
                    S_RemoveFish(f);
                }
                Money(total, "Sold fish at the bin", at);
                foreach (var f in hotOnes) HotSold(f, false);
                if (hotOnes.Count > 0) { CheckRaid(); S_Meta(); } // once, after the whole batch: a raid confiscates every other hot fish
            }
        }

        bool CustomerSees(NetPlayer np)
        {
            if (np == null || customerNpc < 0 || !npcs.TryGetValue(customerNpc, out var n)) return false;
            if (!customerWatching) return false;
            var eye = n.transform.position + Vector3.up * 1.6f;
            var to = np.transform.position + Vector3.up * 1.3f - eye;
            if (to.magnitude > 11f) return false;
            float ang = Vector3.Angle(n.transform.forward, to);
            if (ang > 70f) return false;
            if (Physics.Raycast(eye, to.normalized, out var hit, to.magnitude - 0.3f, Layers.Solid & ~(1 << Layers.Glass),
                QueryTriggerInteraction.Ignore))
                return false;
            return true;
        }

        void CaughtStealing(ulong who, FishRt f)
        {
            Meta.I.timesCaught++;
            int fine = Mathf.Max(50, f.a.sp.price * 2);
            Meta.I.money -= fine;
            Meta.I.xp = Mathf.Max(0, Meta.I.xp - 20);
            // everything in the net goes back into its bucket / carrier
            foreach (var nf in FishIn(FC.Net, (int)who)) ToBox(nf);
            E(Op.Caught).U(who).I(customerNpc);
            if (npcs.TryGetValue(customerNpc, out var n)) { E(Op.NpcGoal).I(n.id).V(n.goal).B(3); }
            S_Toast("Fined $" + fine + " for attempted fish theft!", ToastKind.Bad);
            S_Meta();
        }
    }
}

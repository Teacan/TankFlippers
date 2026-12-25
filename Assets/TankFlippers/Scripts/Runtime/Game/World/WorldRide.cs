using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Tiny divers driving decor (the sunken car, the submarine, boats, the duck...) and treasure chests that
    /// open. Server rules + replication; <see cref="Rides"/> drives and draws them.</summary>
    public partial class World
    {
        /// <summary>player → the decor prop they drive (every peer, from Op.Ride).</summary>
        public readonly Dictionary<ulong, int> rides = new Dictionary<ulong, int>();

        public int RideOf(ulong player) => rides.TryGetValue(player, out var id) ? id : -1;

        public ulong RiderOf(int prop)
        {
            foreach (var kv in rides) if (kv.Value == prop) return kv.Key;
            return NoOne;
        }

        void ApplyRide(R r)
        {
            ulong who = r.U();
            int id = r.I();
            int old = RideOf(who);
            if (old >= 0 && props.TryGetValue(old, out var op) && op.v != null) SetPropColliders(op, true);
            if (id < 0) rides.Remove(who);
            else
            {
                rides[who] = id;
                // the rider sits in it; nothing bumps into it
                if (props.TryGetValue(id, out var p) && p.v != null) SetPropColliders(p, false);
            }
            Rides.Note(who, id);
        }

        void WriteRideSnapshot(W w)
        {
            foreach (var kv in rides) w.B(Op.Ride).U(kv.Key).I(kv.Value);
        }

        void ClearRides()
        {
            var ids = new List<ulong>(rides.Keys);
            rides.Clear();
            foreach (var id in ids) Rides.Note(id, -1);
        }

        void S_Ride(ulong who, int prop) { E(Op.Ride).U(who).I(prop); Commit(); }

        /// <summary>Server: the ride ends (climbed out, popped out, left the game): the vehicle stays where it is now.</summary>
        void EndRide(ulong who)
        {
            int id = RideOf(who);
            if (id < 0) return;
            S_Ride(who, -1);
            if (props.TryGetValue(id, out var p) && p.holder == NoOne && p.tank >= 0)
            {
                E(Op.PropPlace).I(p.id).V(p.T.position).Q(p.T.rotation).I(p.tank).I(-1);
                Commit();
                if (p.count != 1 && Rides.KindOf(p.def.model).mode == RideMode.Float && tanks.TryGetValue(p.tank, out var t) && t.v != null
                    && t.v.WorldToLocal(p.T.position).y > t.v.baseY + 0.012f)
                {
                    E(Op.PropContent).I(p.id).I(p.content).I(1);
                    Commit();
                }
            }
        }

        // ------------------------------------------------------------------ server: Cmd.Tiny sub-actions 9..11
        /// <summary>9: climb into a vehicle in your tank.</summary>
        void TinyBoard(ulong from, NetPlayer np, TinyRt me, int propId)
        {
            if (me == null || me.state != TinyTank || RideOf(from) >= 0) return;
            if (!props.TryGetValue(propId, out var p) || p.v == null || p.holder != NoOne || p.tank != me.tank || p.slot >= 0) return;
            var kind = Rides.KindOf(p);
            if (kind.mode == RideMode.None) return;
            if (RiderOf(p.id) != NoOne) { S_Toast("Someone's already driving that!", ToastKind.Info, from); return; }
            if (Vector3.Distance(p.T.position, np.transform.position) > Rides.Radius(p) + 0.22f) return;
            S_Ride(from, p.id);
            S_Sound(SfxId.Door, p.T.position);
        }

        /// <summary>10: get out; the vehicle stays where you parked it (clamped into the tank).</summary>
        void TinyUnboard(ulong from, R r)
        {
            var pos = r.V();
            var rot = r.Q();
            int id = RideOf(from);
            if (id < 0) return;
            S_Ride(from, -1);
            if (!props.TryGetValue(id, out var p) || p.tank < 0 || !tanks.TryGetValue(p.tank, out var t) || t.v == null) return;
            var tv = t.v;
            var half = tv.spec.size * 0.5f;
            var lp = tv.transform.InverseTransformPoint(pos);
            if (float.IsNaN(lp.x + lp.y + lp.z)) lp = tv.transform.InverseTransformPoint(p.T.position);
            lp.x = Mathf.Clamp(lp.x, -half.x, half.x);
            lp.z = Mathf.Clamp(lp.z, -half.z + tv.backInset, half.z);
            lp.y = Mathf.Clamp(lp.y, tv.baseY - 0.02f, tv.glassBottom + tv.spec.size.y);
            if (float.IsNaN(rot.x + rot.y + rot.z + rot.w)) rot = p.T.rotation;
            E(Op.PropPlace).I(p.id).V(tv.transform.TransformPoint(lp)).Q(rot.normalized).I(p.tank).I(-1);
            Commit();
            // a boat parked on the surface stays afloat (it rides the water level up and down: Rides.Afloat)
            bool afloat = Rides.Floats(p.def.model) && lp.y > tv.baseY + 0.012f;
            if ((p.count == 1) != afloat) { E(Op.PropContent).I(p.id).I(p.content).I(afloat ? 1 : 0); Commit(); }
        }

        /// <summary>Server: something afloat came to rest somewhere else.</summary>
        public void S_Settle(PropRt p, Vector3 at)
        {
            if (!IsServer || p.tank < 0) return;
            E(Op.PropPlace).I(p.id).V(at).Q(p.T.rotation).I(p.tank).I(-1);
            Commit();
        }

        /// <summary>11: honk (the sound depends on the vehicle; fish nearby get a fright from the moving vehicle anyway).</summary>
        void TinyHonk(ulong from)
        {
            int id = RideOf(from);
            if (id < 0 || !props.TryGetValue(id, out var p)) return;
            if (Time.time - honkAt < 0.35f) return;
            honkAt = Time.time;
            E(Op.Fx).B(10).V(p.T.position).V(new Vector3((int)p.def.model, 0, 0));
            Commit();
        }

        float honkAt = -9f;

        /// <summary>Server: the nearest vehicle being driven in this tank (tank-local), for the fish to flee from.</summary>
        Vector3? VehicleThreat(TankRt t)
        {
            foreach (var kv in rides)
            {
                if (!props.TryGetValue(kv.Value, out var p) || p.tank != t.id || p.v == null) continue;
                var lp = t.v.WorldToLocal(p.T.position + Vector3.up * 0.04f);
                if (t.v.SwimBoundsLocal.Contains(lp)) return lp;
            }
            return null;
        }

        // ------------------------------------------------------------------ server: chests
        public static bool IsChest(PropRt p) => p != null && (p.def.model == PM.TreasureChest || p.def.model == PM.OldChest);
        public static bool ChestOpen(PropRt p) => IsChest(p) && p.count == 1;

        static readonly string[] chestLines =
        {
            "Gold! ...chocolate coins. Slightly soggy.", "A note inside: \"IOU one treasure. - Cpt. Barnacle\"",
            "Empty. The fish spent it all on fish flakes.",
            "One doubloon and a very surprised shrimp.", "Arrr! A rubber ring. Treasure is relative.",
            "Pearls! No wait, those are snail eggs.",
        };

        void ChestCmd(ulong from, R r)
        {
            int id = r.I();
            var np = NetPlayer.Get(from);
            if (np == null || !props.TryGetValue(id, out var p) || !IsChest(p) || p.holder != NoOne) return;
            var me = TinyOf(from);
            float reach = me == null ? 3.2f : me.state == TinyTank && me.tank == p.tank ? 0.3f : -1f;
            if (reach < 0 || Vector3.Distance(p.T.position, np.transform.position + Vector3.up * (me == null ? 1f : 0.05f)) > reach) return;
            bool open = p.count != 1;
            // 0 = as bought (ajar), 1 = wide open, 2 = shut
            E(Op.PropContent).I(p.id).I(p.content).I(open ? 1 : 2);
            Commit();
            S_Sound(open ? SfxId.Open : SfxId.Close, p.T.position);
            if (open && (me != null || srng.NextDouble() < 0.5)) S_Toast(chestLines[srng.Next(chestLines.Length)], ToastKind.Info, from);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A shrunk player: on the floor, carried in someone's hand, or swimming inside a tank.</summary>
    public class TinyRt { public byte state; public ulong holder = World.NoOne; public int tank = -1; }

    /// <summary>A snail or a lump of mineral crust growing on the inside of a tank (tank-local position and normal).</summary>
    public class GrowthRt
    {
        public int id, tank;
        public byte kind;
        public Vector3 pos, nrm;
        public float size, hp;
        public GrowthView v;
    }

    /// <summary>Shrink ray, tiny divers and the critters / crust they clean out of tanks. Server rules + replication.</summary>
    public partial class World
    {
        public const float TinyScale = 0.07f;
        public const byte TinyFloor = 1, TinyCarried = 2, TinyTank = 3;
        public const byte Snail = 0, Crust = 1;
        public readonly Dictionary<ulong, TinyRt> tiny = new Dictionary<ulong, TinyRt>();
        public readonly Dictionary<int, GrowthRt> growths = new Dictionary<int, GrowthRt>();
        int nextGrowthId = 1;
        /// <summary>There are giant tanks here (Sea Life Bay).</summary>
        public bool HasGiants => locId == 18;
        float growthT = 200f;
        /// <summary>(player, old state, new state) on every peer.</summary>
        public static event System.Action<ulong, byte, byte> OnTiny;

        public TinyRt TinyOf(ulong id) => tiny.TryGetValue(id, out var t) ? t : null;
        public byte TinyState(ulong id) => tiny.TryGetValue(id, out var t) ? t.state : (byte)0;
        public float ScaleOf(ulong id) => tiny.TryGetValue(id, out var t) && !InGiant(t) ? TinyScale : 1f;
        bool InGiant(TinyRt t) => t.state == TinyTank && tanks.TryGetValue(t.tank, out var k) && k.v != null && k.v.Giant;
        /// <summary>Diving at full size in one of Sea Life Bay's giant tanks (same state as a tiny diver in an ordinary tank).</summary>
        public bool BigDiver(ulong id) => tiny.TryGetValue(id, out var t) && InGiant(t);
        /// <summary>How many times bigger than a shrunk diver a full-size one is: every measure of the tiny diver's world
        /// (speed, reach, glass margins) grows by this in a giant tank.</summary>
        public const float FullU = 1f / TinyScale;
        readonly Dictionary<ulong, float> diveCool = new Dictionary<ulong, float>();

        public ulong CarriedBy(ulong holder)
        {
            foreach (var kv in tiny) if (kv.Value.state == TinyCarried && kv.Value.holder == holder) return kv.Key;
            return NoOne;
        }

        public int GrowthCount(int tank, int kind = -1)
        {
            int n = 0;
            foreach (var g in growths.Values) if (g.tank == tank && (kind < 0 || g.kind == kind)) n++;
            return n;
        }

        // ------------------------------------------------------------------ replication
        void ApplyTiny(R r)
        {
            ulong id = r.U();
            byte st = r.B();
            ulong h = r.U();
            int tank = r.I();
            byte old = TinyState(id);
            if (st == 0) tiny.Remove(id);
            else tiny[id] = new TinyRt { state = st, holder = h, tank = tank };
            OnTiny?.Invoke(id, old, st);
        }

        void ApplyGrowth(R r)
        {
            byte sub = r.B();
            switch (sub)
            {
                case 0:
                {
                    int id = r.I(), tank = r.I();
                    byte kind = r.B();
                    var pos = r.V();
                    var nrm = r.V();
                    float size = r.F();
                    if (!synced) break;
                    if (growths.TryGetValue(id, out var old) && old.v != null) Destroy(old.v.gameObject);
                    var g = new GrowthRt { id = id, tank = tank, kind = kind, pos = pos, nrm = nrm, size = size,
                        hp = GrowthHp(kind, size) };
                    if (tanks.TryGetValue(tank, out var t) && t.v != null) g.v = GrowthView.Create(g, t.v, JustAppeared);
                    growths[id] = g;
                    nextGrowthId = Mathf.Max(nextGrowthId, id + 1);
                    break;
                }
                case 1:
                {
                    int id = r.I();
                    float size = r.F();
                    if (growths.TryGetValue(id, out var g))
                    {
                        g.size = size;
                        if (g.v != null) g.v.SetSize(size);
                    }
                    break;
                }
                case 3:
                {
                    // lost its hold (the decor it sat on was taken away): it drops onto something else
                    int id = r.I();
                    var pos = r.V();
                    var nrm = r.V();
                    if (growths.TryGetValue(id, out var g))
                    {
                        g.pos = pos;
                        g.nrm = nrm;
                        if (g.v != null) g.v.MoveTo(pos, nrm);
                    }
                    break;
                }
                case 2:
                {
                    // (the byte says how it went: nobody shows that)
                    int id = r.I();
                    r.B();
                    if (growths.TryGetValue(id, out var g))
                    {
                        if (g.v != null) g.v.Remove();
                        growths.Remove(id);
                    }
                    break;
                }
            }
        }

        public static float GrowthHp(byte kind, float size) => kind == Snail ? 1f : 1f + size * 1.6f;

        void WriteTinySnapshot(W w)
        {
            foreach (var kv in tiny) w.B(Op.Tiny).U(kv.Key).B(kv.Value.state).U(kv.Value.holder).I(kv.Value.tank);
            foreach (var g in growths.Values) w.B(Op.Growth).B(0).I(g.id).I(g.tank).B(g.kind).V(g.pos).V(g.nrm).F(g.size);
            WriteRideSnapshot(w);
            WriteHurt(w);
            for (int i = 0; i < 8; i++) if ((liftMask & (1 << i)) != 0) w.B(Op.Lift).B((byte)i).B(1);
        }

        /// <summary>The park's glass lifts: bit i set = lift i is up (or on its way there).</summary>
        public byte liftMask;
        void ApplyLift(R r)
        {
            int i = r.B();
            bool up = r.B() != 0;
            if (up) liftMask |= (byte)(1 << i); else liftMask &= (byte)~(1 << i);
        }

        void LiftCmd(R r)
        {
            int i = r.B();
            byte up = r.B();
            if (info == null || i >= info.lifts.Count || i >= 8) return;
            E(Op.Lift).B((byte)i).B((byte)(up != 0 ? 1 : 0));
            Commit();
        }

        void ClearTiny()
        {
            foreach (var g in growths.Values) if (g.v != null) Destroy(g.v.gameObject);
            growths.Clear();
            liftMask = 0;
            var ids = new List<ulong>(tiny.Keys);
            tiny.Clear();
            foreach (var id in ids) OnTiny?.Invoke(id, TinyTank, 0);
        }

        void S_Tiny(ulong id, byte st, ulong holder = NoOne, int tank = -1)
        {
            if (st != TinyTank && RideOf(id) >= 0) EndRide(id); // out of the water: out of the car
            E(Op.Tiny).U(id).B(st).U(holder).I(tank);
            Commit();
        }

        // ------------------------------------------------------------------ server: commands
        void TinyCmd(ulong from, R r)
        {
            byte sub = r.B();
            ulong target = r.U();
            int a = r.I();
            float f = r.F();
            var np = NetPlayer.Get(from);
            if (np == null) return;
            var me = TinyOf(from);
            switch (sub)
            {
                case 0: // zap someone with the shrink ray
                {
                    if (me != null || np.tool != (int)ToolId.Shrink || target == from) return;
                    var tp = NetPlayer.Get(target);
                    if (tp == null || Vector3.Distance(tp.transform.position, np.transform.position) > 16f || CartSeatOf(target) >= 0) return;
                    var tt = TinyOf(target);
                    var at = tp.transform.position + Vector3.up * (tt != null ? 0.06f : 1f);
                    S_Fx(9, np.EyePos + np.Aim * 0.5f, at);
                    if (tt == null)
                    {
                        DropAllOf(target);
                        S_Tiny(target, TinyFloor);
                        S_Toast(np.PlayerName + " shrank " + tp.PlayerName + "!", ToastKind.Info);
                    }
                    else if (tt.state == TinyFloor)
                    {
                        S_Tiny(target, 0);
                        S_Fx(4, tp.transform.position + Vector3.up * 0.6f, Vector3.up);
                    }
                    return;
                }
                case 1: // solo: shrink yourself and dive into a tank
                {
                    if (me != null || np.tool != (int)ToolId.Shrink) return;
                    if (NetPlayer.All.Count > 1)
                    {
                        S_Toast("In multiplayer a friend has to shrink you and carry you to the tank!", ToastKind.Info, from);
                        return;
                    }
                    if (!tanks.TryGetValue(a, out var t)) return;
                    if (t.v != null && t.v.Giant)
                    {
                        S_Toast("No shrinking needed: that tank is big enough for all of you! Go up to the gallery and jump in.",
                            ToastKind.Info, from);
                        return;
                    }
                    if (!DiveOk(t, np.transform.position, from)) return;
                    DropAllOf(from);
                    DropInto(from, t);
                    return;
                }
                case 2: // pick a tiny player up
                {
                    var tt = TinyOf(target);
                    var tp = NetPlayer.Get(target);
                    if (me != null || tt == null || tt.state != TinyFloor || tp == null) return;
                    if (HeldBy(from) != null || CarriedBy(from) != NoOne || HoseOf(from) >= 0)
                    {
                        S_Toast("Free your hands first.", ToastKind.Info, from);
                        return;
                    }
                    if (Vector3.Distance(tp.transform.position, np.transform.position) > 3f) return;
                    S_Tiny(target, TinyCarried, from);
                    S_Sound(SfxId.Pick, tp.transform.position);
                    return;
                }
                case 3: // drop the tiny player you carry into a tank
                {
                    ulong c = CarriedBy(from);
                    if (c == NoOne || !tanks.TryGetValue(a, out var t) || !DiveOk(t, np.transform.position, from)) return;
                    DropInto(c, t);
                    var cp = NetPlayer.Get(c);
                    if (cp != null)
                        S_Toast(np.PlayerName + " dropped " + cp.PlayerName + (t.Land ? " into the terrarium. Bon appetit!"
                            : " into the tank. Scrub away, tiny!"), ToastKind.Info);
                    return;
                }
                case 8: // throw the tiny player you carry (RMB): they sail off and land on their feet, or in a tank
                {
                    ulong c = CarriedBy(from);
                    if (c == NoOne) return;
                    var cp = NetPlayer.Get(c);
                    S_Tiny(c, TinyFloor);
                    var aim = np.Aim;
                    var flat = new Vector3(aim.x, 0, aim.z);
                    flat = flat.sqrMagnitude > 0.01f ? flat.normalized : np.transform.forward;
                    var imp = flat * 5.2f + Vector3.up * (2.4f + Mathf.Clamp01(aim.y) * 3f);
                    NetGame.I.Knock(c, imp, "WHEEE! " + np.PlayerName + " threw you!");
                    S_Sound(SfxId.Whoosh, np.transform.position + Vector3.up * 1.2f);
                    if (cp != null) S_Toast(np.PlayerName + " threw " + cp.PlayerName + "!", ToastKind.Info);
                    S_Stat(Stat.Shoves);
                    return;
                }
                case 12: // full size: dive into a giant tank from its gallery
                {
                    if (me != null || !tanks.TryGetValue(a, out var t) || t.v == null || !t.v.Giant || t.level < 0.15f) return;
                    var fp = np.transform.position;
                    if (fp.y < t.v.RimWorld - 1.6f || t.v.DistTo(fp) > 4f)
                    {
                        S_Toast("You can only get in from the gallery at the top.", ToastKind.Info, from);
                        return;
                    }
                    DropAllOf(from);
                    S_Tiny(from, TinyTank, NoOne, t.id);
                    return;
                }
                case 4: // put them down on the floor
                {
                    ulong c = CarriedBy(from);
                    if (c != NoOne) S_Tiny(c, TinyFloor);
                    return;
                }
                case 9: TinyBoard(from, np, me, a); return;
                case 10: TinyUnboard(from, r); return;
                case 11: TinyHonk(from); return;
                case 13: BagMess(from, np, me, a); return;
                case 5: // climb out of the tank, grow back
                {
                    if (me == null || me.state != TinyTank && me.state != TinyLand) return;
                    bool big = InGiant(me);
                    // (their body is still in the water until they've moved: don't pull them back in)
                    diveCool[from] = Time.time + 1.2f;
                    S_Tiny(from, 0);
                    if (!big) S_Fx(4, np.transform.position + Vector3.up * 0.5f, Vector3.up);
                    return;
                }
                case 6: // on the floor: wear off
                {
                    if (me == null || me.state != TinyFloor) return;
                    S_Tiny(from, 0);
                    S_Fx(4, np.transform.position + Vector3.up * 0.5f, Vector3.up);
                    return;
                }
                case 7: // pull a snail / chip crust (a little per message)
                {
                    if (me == null || me.state != TinyTank || !growths.TryGetValue(a, out var g) || g.tank != me.tank) return;
                    if (!tanks.TryGetValue(g.tank, out var t) || t.v == null) return;
                    var gp = t.v.transform.TransformPoint(g.pos);
                    if (Vector3.Distance(gp, np.transform.position) > 0.35f * (t.v.Giant ? FullU : 1f)) return;
                    g.hp -= Mathf.Clamp(f, 0, PickSwing.Damage);
                    if (g.hp > 0) return;
                    E(Op.Growth).B(2).I(g.id).B(1);
                    Commit();
                    Meta.I.xp += 2;
                    bool job = !t.shop && Meta.I.job != null;
                    if (job)
                    {
                        int fee = g.kind == Snail ? 6 : 4;
                        Meta.I.money += fee;
                        S_Stat(Stat.Earned, fee);
                        S_Toast((g.kind == Snail ? "Snail evicted" : "Crust chipped off") + ": +$" + fee, ToastKind.Money, from);
                    }
                    S_Meta();
                    if (GrowthCount(t.id) == 0) S_Toast("Tank " + (t.id + 1) + ": no more snails or crust!", ToastKind.Good);
                    return;
                }
            }
        }

        bool DiveOk(TankRt t, Vector3 from, ulong who)
        {
            if (t.v == null) return false;
            if (t.v.Giant ? from.y < t.v.RimWorld - 1.6f || t.v.DistTo(from) > 4f
                : FlatDist(t.v, from) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f + 2.6f)
            {
                S_Toast("Get closer to the tank.", ToastKind.Info, who);
                return false;
            }
            if (t.level < 0.15f && !t.Land)
            {
                S_Toast("There's no water in that tank to swim in!", ToastKind.Warn, who);
                return false;
            }
            return true;
        }

        /// <summary>Into the water, or onto the floor of a terrarium.</summary>
        void DropInto(ulong id, TankRt t)
        {
            S_Tiny(id, t.Land ? TinyLand : TinyTank, NoOne, t.id);
            if (!t.Land) S_Fx(0, t.v.transform.TransformPoint(new Vector3(0, t.v.WaterTopLocal, 0)), Vector3.up);
        }

        static float FlatDist(TankView tv, Vector3 from)
        {
            var d = from - tv.transform.position;
            d.y = 0;
            return d.magnitude;
        }

        /// <summary>Someone at full size who jumps (or falls) into a giant tank swims from then on.</summary>
        void GiantTick()
        {
            foreach (var t in tanks.Values)
            {
                if (t.v == null || !t.v.Giant || t.level < 0.15f) continue;
                foreach (var p in NetPlayer.All)
                {
                    if (p == null || tiny.ContainsKey(p.OwnerClientId)) continue;
                    if (diveCool.TryGetValue(p.OwnerClientId, out var c) && Time.time < c) continue;
                    var feet = p.transform.position + Vector3.up * 0.3f;
                    if (!t.v.InsideWater(feet, 0f)) continue;
                    DropAllOf(p.OwnerClientId);
                    S_Tiny(p.OwnerClientId, TinyTank, NoOne, t.id);
                    S_Fx(8, feet, Vector3.up);
                    return; // (the dictionary changed)
                }
            }
        }

        void DropAllOf(ulong id)
        {
            var held = HeldBy(id);
            if (held != null)
            {
                var pos = SafeGround(held.T.position, ChestOf(id, held.T.position));
                E(Op.PropPlace).I(held.id).V(pos).Q(Quaternion.Euler(0, held.T.eulerAngles.y, 0)).I(-1).I(-1);
                Commit();
            }
            int hose = HoseOf(id);
            if (hose >= 0) { E(Op.Hose).B((byte)hose).U(NoOne); Commit(); }
            ulong c = CarriedBy(id);
            if (c != NoOne) S_Tiny(c, TinyFloor);
        }

        // ------------------------------------------------------------------ server: tick, growth
        void TinyTick(float dt)
        {
            GiantTick();
            if (tiny.Count > 0)
            {
                var ids = new List<ulong>(tiny.Keys);
                foreach (var id in ids)
                {
                    var t = tiny[id];
                    if (NetPlayer.Get(id) == null) { S_Tiny(id, 0); continue; }
                    if (t.state == TinyCarried && NetPlayer.Get(t.holder) == null) { S_Tiny(id, TinyFloor); continue; }
                    // a tiny player who ends up in the water (shrunk on top of a tank, thrown in, walked into a pond)
                    // swims instead of walking along the bottom
                    if (t.state == TinyFloor)
                    {
                        var feet = NetPlayer.Get(id).transform.position + Vector3.up * 0.02f;
                        foreach (var tk2 in tanks.Values)
                        {
                            if (tk2.Land && tk2.v != null && tk2.v.InsideTank(feet, 0.005f))
                            {
                                S_Tiny(id, TinyLand, NoOne, tk2.id);
                                break;
                            }
                            if (tk2.v == null || tk2.level < 0.15f || !tk2.v.InsideWater(feet, 0.005f)) continue;
                            S_Tiny(id, TinyTank, NoOne, tk2.id);
                            S_Fx(8, feet, Vector3.up);
                            S_Sound(SfxId.Splash, feet);
                            break;
                        }
                    }
                    if (t.state == TinyTank && (!tanks.TryGetValue(t.tank, out var tk) || tk.level < 0.1f))
                    {
                        S_Tiny(id, 0);
                        S_Toast("The water's gone! Out you pop.", ToastKind.Info, id);
                    }
                }
            }
            SnackTick(dt);
            SeatGrowths(dt);
            if (locId != 0) return;
            growthT -= dt;
            if (growthT > 0) return;
            // (now and then something turns up in one tank of the shop, never in all of them at once)
            growthT = 240f + (float)srng.NextDouble() * 180f;
            var wet = new List<TankRt>();
            foreach (var t in tanks.Values) if (t.shop && !t.Land && t.level >= 0.3f) wet.Add(t);
            if (wet.Count > 0) GrowSome(wet[srng.Next(wet.Count)], 1);
        }

        /// <summary>Tests: shrink someone where they stand (as a friend's zap does).</summary>
        public void TestTinyFloor(ulong id) { DropAllOf(id); S_Tiny(id, TinyFloor); }

        /// <summary>Tests: grow `n` things in a tank right now.</summary>
        public void S_GrowNow(TankRt t, int n) => GrowSome(t, n);

        /// <summary>A new snail or crust lump, or an existing crust lump grows.</summary>
        void GrowSome(TankRt t, int n)
        {
            for (int k = 0; k < n; k++)
            {
                int snails = GrowthCount(t.id, Snail), crust = GrowthCount(t.id, Crust);
                int maxSnails = t.shop ? 2 : 6, maxCrust = t.shop ? 3 : 8;
                if (crust > 0 && srng.NextDouble() < 0.4)
                {
                    foreach (var g in growths.Values)
                        if (g.tank == t.id && g.kind == Crust && g.size < 1f && srng.NextDouble() < 0.5)
                        {
                            g.size = Mathf.Min(1f, g.size + 0.25f);
                            g.hp = GrowthHp(g.kind, g.size);
                            E(Op.Growth).B(1).I(g.id).F(g.size);
                            Commit();
                            break;
                        }
                    continue;
                }
                byte kind = srng.NextDouble() < 0.4 ? Snail : Crust;
                if (kind == Snail && snails >= maxSnails) kind = Crust;
                if (kind == Crust && crust >= maxCrust)
                {
                    if (snails >= maxSnails) return;
                    kind = Snail;
                }
                S_SpawnGrowth(t, kind, kind == Snail ? 1f : 0.35f + (float)srng.NextDouble() * 0.4f);
            }
        }

        public GrowthRt S_SpawnGrowth(TankRt t, byte kind, float size)
        {
            if (t.v == null || !GrowthSpot(t, kind, out var lp, out var ln)) return null;
            int id = nextGrowthId++;
            E(Op.Growth).B(0).I(id).I(t.id).B(kind).V(lp).V(ln).F(size);
            Commit();
            return growths.TryGetValue(id, out var g) ? g : null;
        }

        public void TestRemoveTank(int id) { E(Op.TankRemove).I(id); Commit(); }

        /// <summary>Tests: a lump of lime (or a snail) exactly here (tank-local spot and surface normal).</summary>
        public GrowthRt TestGrowth(TankRt t, byte kind, Vector3 lp, Vector3 ln, float size)
        {
            int id = nextGrowthId++;
            E(Op.Growth).B(0).I(id).I(t.id).B(kind).V(lp).V(ln).F(size);
            Commit();
            return growths.TryGetValue(id, out var g) ? g : null;
        }

        /// <summary>Tests: take a snail or a lump of lime away, no fuss.</summary>
        public void TestRemoveGrowth(int id) { E(Op.Growth).B(2).I(id).B(0); Commit(); }

        static readonly RaycastHit[] growHits = new RaycastHit[12];

        /// <summary>A ray against what is really there inside a tank: the glass, the rock wall, the stones of the gravel bed and
        /// the models of the decorations (their colliders are boxes, and things that grew on those hung in mid-water).
        /// Soft plants and equipment are left out: nothing settles on them. World space in and out.</summary>
        public bool TankRay(TankRt t, Vector3 o, Vector3 d, float max, out Vector3 point, out Vector3 normal)
        {
            point = normal = Vector3.zero;
            var tv = t.v;
            if (tv == null) return false;
            var tr = tv.transform;
            float bd = max;
            bool ok = false, inside = false;
            int n = Physics.RaycastNonAlloc(o, d, growHits, max, Layers.M(Layers.Glass, Layers.Default), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = growHits[i];
                if (h.distance < bd && h.collider.transform.IsChildOf(tr))
                {
                    bd = h.distance;
                    point = h.point;
                    normal = h.normal;
                    ok = true;
                }
            }
            var sm = tv.SubstrateFilter;
            if (sm != null && tv.GravelOut < 0.9f && MeshRay.Cast(sm.sharedMesh, sm.transform, o, d, bd, out var sp, out var sn))
            {
                bd = Vector3.Distance(o, sp);
                point = sp;
                normal = sn;
                ok = true;
                inside = false;
            }
            // a sculpted back wall: without it things settled on the glass behind it, out of sight and out of reach
            var bw = tv.WallFilter;
            if (bw != null && MeshRay.Cast(bw.sharedMesh, bw.transform, o, d, bd, out var bp, out var bn))
            {
                bd = Vector3.Distance(o, bp);
                point = bp;
                normal = bn;
                ok = true;
                inside = MeshRay.FromInside;
            }
            foreach (var p in props.Values)
            {
                if (p.tank != t.id || p.slot >= 0 || p.v == null || p.v.mf == null || p.holder != NoOne || PropView.IsPlant(p.def.model))
                    continue;
                if (MeshRay.Cast(p.v.mf.sharedMesh, p.v.mf.transform, o, d, bd, out var pp, out var pn))
                {
                    bd = Vector3.Distance(o, pp);
                    point = pp;
                    normal = pn;
                    ok = true;
                    inside = MeshRay.FromInside;
                }
            }
            return ok && !inside;
        }

        float seatT;
        int seatNext;

        /// <summary>Server: a few times a second, look whether a growth still sits on something (decor gets picked up and moved,
        /// gravel scooped out, old saves have them in mid-water); if not it drops to whatever is below.</summary>
        void SeatGrowths(float dt)
        {
            if (growths.Count == 0 || (seatT -= dt) > 0) return;
            seatT = 0.12f;
            int i = 0;
            GrowthRt g = null;
            seatNext = (seatNext + 1) % growths.Count;
            foreach (var x in growths.Values) if (i++ == seatNext) { g = x; break; }
            if (g == null || !tanks.TryGetValue(g.tank, out var t) || t.v == null) return;
            if (Seated(t, g.pos, g.nrm)) return;
            var tr = t.v.transform;
            Vector3 np, nn;
            if (TankRay(t, tr.TransformPoint(g.pos + g.nrm * 0.01f), Vector3.down, 3f * t.v.K, out var wp, out var wn))
            {
                np = tr.InverseTransformPoint(wp);
                nn = tr.InverseTransformDirection(wn).normalized;
            }
            else if (!GrowthSpot(t, g.kind, out np, out nn))
            {
                E(Op.Growth).B(2).I(g.id).B(0);
                Commit();
                return;
            }
            E(Op.Growth).B(3).I(g.id).V(np).V(nn);
            Commit();
        }

        /// <summary>There is a surface right under a growth at this spot (tank-local).</summary>
        public bool Seated(TankRt t, Vector3 pos, Vector3 nrm)
        {
            var tr = t.v.transform;
            float k = t.v.K;
            var n = tr.TransformDirection(nrm);
            return TankRay(t, tr.TransformPoint(pos) + n * 0.02f * k, -n, 0.032f * k, out _, out _);
        }

        /// <summary>A spot on the inside of the tank: glass, decor, the rock wall or the floor. Crust likes the
        /// waterline and the floor, snails anywhere.</summary>
        bool GrowthSpot(TankRt t, byte kind, out Vector3 lp, out Vector3 ln)
        {
            lp = ln = Vector3.zero;
            var tv = t.v;
            var tr = tv.transform;
            Physics.SyncTransforms();
            var sb = tv.SwimBoundsLocal;
            for (int tries = 0; tries < 28; tries++)
            {
                float u = (float)srng.NextDouble(), v = (float)srng.NextDouble();
                var start = new Vector3(Mathf.Lerp(sb.min.x, sb.max.x, 0.2f + 0.6f * u), Mathf.Lerp(sb.min.y, sb.max.y, 0.3f + 0.5f * v),
                    sb.center.z);
                Vector3 dir;
                double pick = srng.NextDouble();
                if (kind == Crust && pick < 0.35) dir = Vector3.down;
                else
                {
                    float ang = (float)srng.NextDouble() * Mathf.PI * 2f;
                    dir = new Vector3(Mathf.Cos(ang), kind == Crust ? 0.05f
                        : ((float)srng.NextDouble() - 0.5f) * 0.6f, Mathf.Sin(ang)).normalized;
                    if (kind == Crust && pick < 0.75)
                        // the lime line under the surface
                        start.y = Mathf.Max(sb.min.y, tv.WaterTopLocal - 0.04f - (float)srng.NextDouble() * 0.05f);
                }
                if (!TankRay(t, tr.TransformPoint(start), tr.TransformDirection(dir), 3f * tv.K, out var wp, out var wn)) continue;
                var p = tr.InverseTransformPoint(wp);
                if (p.y > tv.WaterTopLocal - 0.015f) continue;
                bool crowded = false;
                foreach (var g in growths.Values) if (g.tank == t.id && (g.pos - p).sqrMagnitude < 0.05f * 0.05f) crowded = true;
                if (crowded) continue;
                ln = tr.InverseTransformDirection(wn).normalized;
                if (!Seated(t, p, ln)) continue; // (a crevice: something else is in the way right in front of it)
                lp = p;
                return true;
            }
            return false;
        }
    }
}

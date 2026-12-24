using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Replicated night-job state (poaching on the lake, the fish heist), applied on every peer from Op.Night.</summary>
    public class NightState
    {
        public const byte Quiet = 0, Searching = 1, Alarm = 2;
        public const int Boats = 4;
        public readonly ulong[] boatDriver = { World.NoOne, World.NoOne, World.NoOne, World.NoOne };
        public readonly Vector3[] boatPos = new Vector3[Boats];
        public readonly float[] boatYaw = new float[Boats];
        public readonly List<Vector3> spots = new List<Vector3>();
        public readonly List<int> spotLeft = new List<int>();
        public Vector3 patrolPos;
        public float patrolYaw, lightYaw;
        public byte patrolState;
        public bool hasPatrol;
        /// <summary>Heist: how loud the crew has been (0..100; at 100 the owner wakes up).</summary>
        public float noise;
        /// <summary>Quiet, Searching (the owner is up / the ranger is suspicious), Alarm (the police are on their way).</summary>
        public byte alarm;
        /// <summary>Seconds until the police arrive (while Alarm).</summary>
        public float policeT;
        /// <summary>Heist: the locking doors (World.DoorLocked / DoorOpen / DoorBroken / DoorShut).</summary>
        public readonly List<byte> doors = new List<byte>();
        /// <summary>Heist: 0 nobody at the door, 1 someone's coming to answer the bell, 2 they're outside looking round.</summary>
        public byte lure;

        public int BoatOf(ulong id)
        {
            for (int i = 0; i < boatDriver.Length; i++) if (boatDriver[i] == id) return i;
            return -1;
        }
    }

    public partial class World
    {
        public NightState night = new NightState();

        // ------------------------------------------------------------------ apply (every peer)
        void ApplyNight(R r)
        {
            byte k = r.B();
            switch (k)
            {
                case 0:
                    night.noise = r.B() * (100f / 255f);
                    night.alarm = r.B();
                    night.policeT = r.F();
                    night.lure = r.B();
                    break;
                case 1:
                {
                    int i = r.B();
                    night.boatDriver[i] = r.U();
                    night.boatPos[i] = r.V();
                    night.boatYaw[i] = r.F();
                    break;
                }
                case 2:
                    night.patrolPos = r.V();
                    night.patrolYaw = r.F();
                    night.lightYaw = r.F();
                    night.patrolState = r.B();
                    night.hasPatrol = true;
                    break;
                case 3:
                    {
                        int i = r.B();
                        var p = r.V();
                        int left = r.B();
                        while (night.spots.Count <= i) { night.spots.Add(Vector3.zero); night.spotLeft.Add(0); }
                        night.spots[i] = p;
                        night.spotLeft[i] = left;
                        break;
                    }
                case 4:
                    {
                        int i = r.B();
                        byte st = r.B();
                        while (night.doors.Count <= i) night.doors.Add(DoorLocked);
                        night.doors[i] = st;
                        if (NightView.I != null) NightView.I.SyncDoors();
                        break;
                    }
                case 6:
                {
                    ulong who = r.U();
                    byte st = r.B();
                    var p = r.V();
                    if (NightView.I != null) NightView.I.LineState(who, st, p);
                    break;
                }
                case 7:
                {
                    ulong who = r.U();
                    int sp = r.I();
                    var p = r.V();
                    if (NightView.I != null) NightView.I.Leap(who, sp, p);
                    break;
                }
            }
        }

        void WriteNightSnapshot(W w)
        {
            if (!Locations.IsNight(locId)) return;
            w.B(Op.Night).B(0).B((byte)Mathf.RoundToInt(night.noise * 2.55f)).B(night.alarm).F(night.policeT).B(night.lure);
            for (int i = 0; i < night.doors.Count; i++) w.B(Op.Night).B(4).B((byte)i).B(night.doors[i]);
            for (int i = 0; i < night.boatDriver.Length; i++)
                w.B(Op.Night).B(1).B((byte)i).U(night.boatDriver[i]).V(night.boatPos[i]).F(night.boatYaw[i]);
            for (int i = 0; i < night.spots.Count; i++) w.B(Op.Night).B(3).B((byte)i).V(night.spots[i]).B((byte)night.spotLeft[i]);
            if (night.hasPatrol) w.B(Op.Night).B(2).V(night.patrolPos).F(night.patrolYaw).F(night.lightYaw).B(night.patrolState);
        }

        /// <summary>Keeps a boat of radius `r` on the lake: inside the shore (`k` of its size) and off the islands. True if something was
        /// in the way; `n` = away from it.</summary>
        public bool OnLake(ref Vector3 p, float k, float r, out Vector3 n)
        {
            var lc = root.TransformPoint(info.lakeCenter);
            bool hit = false;
            n = Vector3.zero;
            foreach (var isl in info.islands)
            {
                var c = root.TransformPoint(new Vector3(isl.x, 0, isl.z));
                var v = p - c;
                v.y = 0;
                float m = v.magnitude, R = isl.y + r;
                if (m >= R) continue;
                n = m > 0.01f ? v / m : Vector3.forward;
                p.x = c.x + n.x * R;
                p.z = c.z + n.z * R;
                hit = true;
            }
            var d = p - lc;
            float ex = d.x / (info.lakeA * k), ez = d.z / (info.lakeB * k), e = Mathf.Sqrt(ex * ex + ez * ez);
            if (e > 1f)
            {
                p.x = lc.x + d.x / e;
                p.z = lc.z + d.z / e;
                n = new Vector3(-d.x, 0, -d.z).normalized;
                hit = true;
            }
            p.y = root.position.y + info.lakeY;
            return hit;
        }

        // ------------------------------------------------------------------ server
        float nightSendT, patrolSendT, rangerTheta, rangerSpotT, rangerLostT, sweepT;
        ulong chaseId = NoOne;
        bool nightEnding;
        float sentNoise = -1, sentPolice = -1;
        byte sentAlarm = 255;

        void ResetNightServer()
        {
            nightSendT = patrolSendT = rangerSpotT = rangerLostT = sweepT = 0;
            chaseId = NoOne;
            nightEnding = false;
            ResetHeistServer();
            sentNoise = -1;
            sentPolice = -1;
            sentAlarm = 255;
        }

        void S_Boat(int i, ulong driver, Vector3 pos, float yaw)
        {
            E(Op.Night).B(1).B((byte)i).U(driver).V(pos).F(yaw);
            Commit();
        }

        void S_NightState()
        {
            E(Op.Night).B(0).B((byte)Mathf.RoundToInt(Mathf.Clamp(night.noise, 0, 100) * 2.55f)).B(night.alarm).F(night.policeT)
                .B(night.lure);
            Commit();
            sentNoise = night.noise;
            sentAlarm = night.alarm;
            sentPolice = night.policeT;
        }

        /// <summary>Night job set-up: the lake's jet boats, fishing spots and ranger; or the villa's tanks full of prize fish.</summary>
        void PopulateNight(JobOffer j)
        {
            var rng = new System.Random(j.seed);
            if (j.loc == Jobs.LakeLoc)
            {
                var lc = root.TransformPoint(info.lakeCenter);
                for (int i = 0; i < NightState.Boats && i < info.boatPos.Count; i++)
                    S_Boat(i, NoOne, root.TransformPoint(info.boatPos[i]), info.boatYaw[i] + root.eulerAngles.y);
                // the bubbling spots: spread over the whole lake, clear of islands, shore and dock, never two close together
                var spots = new List<Vector3>();
                var dock = root.TransformPoint(info.dock.center);
                for (int tries = 0; tries < 900 && spots.Count < 16; tries++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, k = Mathf.Sqrt(Mathf.Lerp(0.03f, 0.78f, (float)rng.NextDouble()));
                    var p = lc + new Vector3(Mathf.Cos(a) * info.lakeA * k, info.lakeY, Mathf.Sin(a) * info.lakeB * k);
                    var q = p;
                    float apart = Mathf.Lerp(17f, 9f, tries / 600f);
                    if (OnLake(ref q, 0.93f, 3.2f, out _) || FlatV(p - dock).magnitude < 13f) continue;
                    bool ok = true;
                    foreach (var o in spots) if ((o - p).magnitude < apart) { ok = false; break; }
                    if (!ok) continue;
                    p.y = q.y;
                    E(Op.Night).B(3).B((byte)spots.Count).V(p).B((byte)(2 + rng.Next(0, 3)));
                    spots.Add(p);
                }
                rangerTheta = -Mathf.PI * 0.5f; // starts on the far side, away from the dock
                night.patrolPos =
                    lc + new Vector3(Mathf.Cos(rangerTheta) * info.lakeA * 0.6f, info.lakeY, Mathf.Sin(rangerTheta) * info.lakeB * 0.6f);
                E(Op.Night).B(2).V(night.patrolPos).F(90).F(0).B(0);
            }
            else
            {
                var prize = FishDB.Get(j.fish);
                for (int ti = 0; ti < info.tankSlots.Count; ti++)
                {
                    var slot = info.tankSlots[ti];
                    var spec = slot.spec;
                    spec.water = Water.Fresh;
                    var t = S_SpawnTank(spec, slot.pos, slot.yaw, 1f, 0.03f, Water.Fresh, rng.Next(1, 99999), 30, false);
                    foreach (var et in new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump })
                    {
                        var ed = ItemDB.Equip(et, 3) ?? ItemDB.Equip(et, 2);
                        if (ed != null) S_SpawnProp(ed.id, Vector3.zero, Quaternion.identity, false, t.id, (int)et, rng.Next(), 20);
                    }
                    var decor = new List<ItemDef>();
                    foreach (var d in ItemDB.All)
                        if ((d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) && !d.hidden && !d.land && !PropArt.IsNatural(d.model)
                            && d.water != Water.Salt && d.price >= 25)
                            decor.Add(d);
                    int nd = Mathf.RoundToInt(spec.size.x * 3f);
                    for (int k = 0; k < nd && decor.Count > 0; k++)
                    {
                        var d = decor[rng.Next(decor.Count)];
                        var lp = new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.85f, t.v.baseY - 0.01f,
                            ((float)rng.NextDouble() - 0.5f) * spec.size.z * 0.6f - spec.size.z * 0.08f);
                        S_SpawnProp(d.id, t.v.LocalToWorld(lp),
                            t.v.transform.rotation * Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0), false, t.id, -1, rng.Next(),
                            15);
                    }
                    int nf = ti == 0 ? 6 + rng.Next(0, 3) : 3;
                    for (int k = 0; k < nf; k++)
                    {
                        var sp = ti == 0 && k == 0 && prize != null ? prize : FishDB.Roll(rng, Water.Fresh, 2, false, false);
                        if (spec.size.x < 0.9f && sp.length > 0.25f) sp = FishDB.Roll(rng, Water.Fresh, 1, false, false);
                        S_SpawnFish(sp.id, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, rng), 0, false, true);
                    }
                }
            }
            night.noise = 0;
            night.alarm = NightState.Quiet;
            night.policeT = 0;
            night.lure = 0;
            if (j.loc == Jobs.HeistLoc) PopulateHeist(rng); // locked doors, the residents, a bucket of water each
            S_NightState();
            Music.Play(6);
        }

        /// <summary>Server, every frame of a night job.</summary>
        void NightTick(float dt)
        {
            var j = Meta.I.job;
            if (nightEnding || j == null || !j.Night || !Locations.IsNight(locId)) return;
            if (locId == Jobs.LakeLoc) RangerTick(dt); else HeistTick(dt);
            if (nightEnding) return;
            if (night.alarm == NightState.Alarm)
            {
                night.policeT -= dt;
                if (night.policeT <= 0)
                {
                    FinishNight(true, locId == Jobs.LakeLoc ? "Blue lights all round the lake: the police were waiting at the car park."
                        : "The police pulled up outside with the sirens wailing. Caught red-handed, net in hand.");
                    return;
                }
            }
            nightSendT -= dt;
            if (nightSendT <= 0 || night.alarm != sentAlarm)
            {
                nightSendT = 0.2f;
                if (Mathf.Abs(night.noise - sentNoise) > 0.5f || night.alarm != sentAlarm || Mathf.Abs(night.policeT - sentPolice) > 0.15f)
                    S_NightState();
            }
        }

        /// <summary>A sound the owner might hear (heist only): thrown things, splashes, shoves.</summary>
        public void NightNoise(float amount, ulong who = NoOne)
        {
            if (locId != Jobs.HeistLoc || night.alarm == NightState.Alarm) return;
            var np = who != NoOne ? NetPlayer.Get(who) : null;
            if (np != null) { HeistNoise(amount, np.transform.position); return; }
            night.noise = Mathf.Min(100f, night.noise + amount);
        }

        void Alarm(string msg, float seconds)
        {
            if (night.alarm == NightState.Alarm) return;
            night.alarm = NightState.Alarm;
            night.policeT = seconds;
            S_NightState();
            S_Toast(msg, ToastKind.Bad);
        }

        // ---------------------------------------------------------------- the lake ranger
        bool InBeam(Vector3 from, float lightYaw, NetPlayer p, out float dist)
        {
            var to = p.transform.position - from;
            to.y = 0;
            dist = to.magnitude;
            if (dist > 30f) return false;
            if (dist < 2.5f) return true;
            float ang = Mathf.Abs(Mathf.DeltaAngle(lightYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg));
            if (ang > 11f + 22f / dist) return false;
            var eye = from + Vector3.up * 2.4f;
            var tgt = p.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(eye, tgt, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        Vector3 ClampToLake(Vector3 p, float k)
        {
            OnLake(ref p, k, 1.3f, out _);
            return p;
        }

        public bool TestNoRanger;
        void RangerTick(float dt)
        {
            if (TestNoRanger) return;
            var lc = root.TransformPoint(info.lakeCenter);
            float A = info.lakeA, B = info.lakeB;
            sweepT += dt;
            var pos = night.patrolPos;
            float yaw = night.patrolYaw, light;
            if (chaseId == NoOne)
            {
                // a slow loop round the lake, the searchlight sweeping across the water on the inside
                float R = (A + B) * 0.5f * 0.6f;
                rangerTheta += (night.alarm == NightState.Alarm ? 7.5f : 5.4f) / R * dt;
                float wander = 0.57f + 0.2f * Mathf.Sin(rangerTheta * 2.3f + 1f); // (near the shore here, across the middle there)
                var want = lc + new Vector3(Mathf.Cos(rangerTheta) * A * wander, info.lakeY, Mathf.Sin(rangerTheta) * B * wander);
                var mv = want - pos;
                mv.y = 0;
                pos = Vector3.MoveTowards(pos, want, 10f * dt);
                OnLake(ref pos, 0.95f, 2.2f, out _);
                if (mv.sqrMagnitude > 0.0004f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg, 120f * dt);
                var inV = lc - pos;
                light = Mathf.Atan2(inV.x, inV.z) * Mathf.Rad2Deg + Mathf.Sin(sweepT * 0.75f) * 70f;
                NetPlayer seen = null;
                foreach (var p in NetPlayer.All) if (InBeam(pos, light, p, out _)) { seen = p; break; }
                if (seen != null) rangerSpotT += dt * (night.BoatOf(seen.OwnerClientId) >= 0 ? 1.4f : 1f);
                else rangerSpotT = Mathf.Max(0, rangerSpotT - dt * 0.6f);
                if (seen != null && rangerSpotT > 0.45f)
                {
                    chaseId = seen.OwnerClientId;
                    rangerSpotT = 0;
                    rangerLostT = 0;
                    S_Sound(SfxId.Error, pos);
                    Alarm(night.alarm == NightState.Alarm ? "The ranger found you again!"
                        : "SPOTTED! The ranger is radioing the police: get back to the van before they get here!", 70f);
                }
            }
            else
            {
                var np = NetPlayer.Get(chaseId);
                if (np == null) { chaseId = NoOne; light = night.lightYaw; }
                else
                {
                    var tp = np.transform.position;
                    var target = ClampToLake(tp, 0.93f);
                    var d = target - pos;
                    d.y = 0;
                    pos += Vector3.ClampMagnitude(d, 9.6f * dt);
                    if (OnLake(ref pos, 0.95f, 2.2f, out var away) && d.magnitude > 2f)
                    {
                        // round the island on the shorter side
                        var side = new Vector3(-away.z, 0, away.x);
                        if (Vector3.Dot(side, d) < 0) side = -side;
                        pos += side * 9.6f * dt;
                        OnLake(ref pos, 0.95f, 2.2f, out _);
                    }
                    if (d.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 200f * dt);
                    var lt = tp - pos;
                    light = Mathf.Atan2(lt.x, lt.z) * Mathf.Rad2Deg;
                    lt.y = 0;
                    float dist = lt.magnitude;
                    bool inBoat = night.BoatOf(chaseId) >= 0;
                    if (inBoat && dist < 3.0f)
                    {
                        FinishNight(true,
                            "The ranger pulled up alongside and grabbed you by the collar. \"Fishing without a licence. At NIGHT. In a NATURE RESERVE.\"");
                        return;
                    }
                    // out of sight for long enough: he loses you (the police are still coming)
                    // (behind an island he can't see you either: stay there)
                    bool hidden = dist > 7f
                        && Physics.Linecast(pos + Vector3.up * 2.4f, tp + Vector3.up * 1.2f, Layers.Solid, QueryTriggerInteraction.Ignore);
                    if (dist > 42f || hidden || !inBoat && dist > 12f) rangerLostT += dt;
                    else rangerLostT = Mathf.Max(0, rangerLostT - 2f * dt);
                    if (rangerLostT > 5f)
                    {
                        chaseId = NoOne;
                        rangerLostT = 0;
                        S_Toast("You lost the ranger... but the police are still on their way!", ToastKind.Sneaky);
                    }
                }
            }
            night.patrolPos = pos;
            night.patrolYaw = yaw;
            night.lightYaw = light;
            night.patrolState = (byte)(chaseId != NoOne ? 2 : night.alarm == NightState.Alarm ? 1 : 0);
            patrolSendT -= dt;
            if (patrolSendT <= 0)
            {
                patrolSendT = 0.1f;
                E(Op.Night).B(2).V(pos).F(yaw).F(light).B(night.patrolState);
                Commit();
            }
        }

        // ---------------------------------------------------------------- the heist: what a resident sees (WorldHeist.cs)
        bool OwnerSees(Npc n, NetPlayer p, out float dist)
        {
            var eye = n.transform.position + Vector3.up * 1.6f;
            var tgt = p.transform.position + Vector3.up * (p.crouch ? 0.8f : 1.4f);
            var to = tgt - eye;
            dist = to.magnitude;
            float range = p.crouch ? 4.5f : 9.5f;
            if (dist > range) return false;
            var f = n.transform.forward;
            f.y = 0;
            var tf = to;
            tf.y = 0;
            if (dist > 1.4f && Vector3.Angle(f, tf) > 62f) return false;
            return !Physics.Raycast(eye, to / dist, dist - 0.35f, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- boats and poaching (commands)
        void BoardBoat(ulong from, int i)
        {
            var np = NetPlayer.Get(from);
            if (np == null || locId != Jobs.LakeLoc || i < 0 || i >= night.boatDriver.Length) return;
            if (night.boatDriver[i] != NoOne)
            {
                S_Toast("Someone's already driving that one.", ToastKind.Info, from);
                return;
            }
            if (night.BoatOf(from) >= 0) return;
            if (Vector3.Distance(np.transform.position, night.boatPos[i]) > 4.5f) return;
            if (HeldBy(from) != null) { S_Toast("Put down what you're holding first.", ToastKind.Info, from); return; }
            S_Boat(i, from, night.boatPos[i], night.boatYaw[i]);
            S_Sound(SfxId.Splash, night.boatPos[i]);
        }

        void UnboardBoat(ulong from, Vector3 pos, float yaw)
        {
            int i = night.BoatOf(from);
            if (i < 0) return;
            var np = NetPlayer.Get(from);
            if (np != null && Vector3.Distance(np.transform.position, pos) > 6f) pos = np.transform.position;
            pos = ClampToLake(pos, 0.97f);
            S_Boat(i, NoOne, pos, yaw);
        }

        readonly Dictionary<ulong, float> lastCatch = new Dictionary<ulong, float>();

        /// <summary>Someone landed a fish at a bubbling spot (the minigame ran on their screen: NightView's fishing). `tier` = how hard it
        /// fought (0..2: the harder, the rarer), `good` = how well the line was kept, 0..100: a clean fight brings up two.</summary>
        void Poach(ulong from, int spot, int tier, int good)
        {
            if (lastCatch.TryGetValue(from, out float lt) && Time.time - lt < 1f && Time.time >= lt) return;
            var np = NetPlayer.Get(from);
            if (np == null || locId != Jobs.LakeLoc || spot < 0 || spot >= night.spots.Count) return;
            if (night.BoatOf(from) < 0) return;
            var to = night.spots[spot] - np.transform.position;
            to.y = 0;
            if (to.magnitude > 19f || night.spotLeft[spot] <= 0) return;
            lastCatch[from] = Time.time;
            int n = Mathf.Min(night.spotLeft[spot], 1 + (good >= 85 && srng.NextDouble() < 0.6 ? 1 : 0));
            night.spotLeft[spot] -= n;
            E(Op.Night).B(3).B((byte)spot).V(night.spots[spot]).B((byte)night.spotLeft[spot]);
            var names = new List<string>();
            int first = -1;
            for (int k = 0; k < n; k++)
            {
                // the best of a few for a hard fighter, a small fry for a weak one
                FishSpecies sp = null;
                int rolls = k > 0 ? 1 : tier >= 2 ? 5 : tier == 1 ? 2 : 2;
                for (int q = 0; q < rolls; q++)
                {
                    var c = srng.NextDouble() < 0.5 ? FishDB.Roll(srng, Water.Fresh, 2, false, false)
                        : FishDB.RollPond(srng, 2, srng.NextDouble() < 0.15, false);
                    if (sp == null || (tier == 0 && k == 0 ? c.price < sp.price : c.price > sp.price)) sp = c;
                }
                if (first < 0) first = sp.id;
                S_SpawnFish(sp.id, FC.Pocket, (int)from, Vector3.zero, 0, false, false, true, true);
                names.Add(sp.name);
            }
            E(Op.Night).B(7).U(from).I(first).V(night.spots[spot]);
            Commit();
            S_Toast((n > 1 ? "Double catch: " : "Caught: ") + string.Join(", ", names)
                + (night.spotLeft[spot] > 0 ? "" : " (spot fished out)"), ToastKind.Sneaky, from);
        }

        /// <summary>Stolen tonight and still alive: in a pocket, the net or the loot bucket.</summary>
        public static bool IsLoot(FishRt f) => f.hot && (f.c == FC.Pocket || f.c == FC.Net || f.c == FC.Bucket)
            && f.a.state != FishState.Dead;

        void NightProgress(JobOffer j)
        {
            int n = 0, value = 0;
            bool prize = false;
            foreach (var f in fish.Values)
                if (IsLoot(f))
                {
                    n++;
                    value += f.a.sp.price;
                    if (f.a.sp.id == j.fish) prize = true;
                }
            var pr = Meta.I.prog;
            if (j.Has(Task.Poach)) pr[(int)Task.Poach] = Mathf.Clamp01(n / (float)Mathf.Max(1, j.fish));
            if (j.Has(Task.Heist))
            {
                var ps = FishDB.Get(j.fish);
                pr[(int)Task.Heist] = prize ? 1f : Mathf.Clamp01(value / (float)Mathf.Max(1, ps != null ? ps.price * 2 : 200)) * 0.9f;
            }
            pr[(int)Task.Getaway] = 0;
        }

        /// <summary>The end of a night job: busted (fine, the loot confiscated, the police interested) or a clean getaway
        /// with hot fish in your pockets. Either way you get home in the morning.</summary>
        public void FinishNight(bool busted, string why)
        {
            var j = Meta.I.job;
            if (j == null || nightEnding) return;
            nightEnding = true;
            int n = 0, value = 0;
            var hot = new List<FishRt>();
            foreach (var f in fish.Values) if (IsLoot(f))
            {
                n++;
                value += f.a.sp.price;
                hot.Add(f);
            }
            var sb = new StringBuilder();
            string title;
            float heatAdd;
            if (busted)
            {
                int fine = 150 + value / 2 + (j.loc == Jobs.HeistLoc ? 150 : 0);
                foreach (var f in hot) S_RemoveFish(f);
                Meta.I.money = Mathf.Max(0, Meta.I.money - fine);
                Meta.I.timesCaught++;
                heatAdd = 35f;
                title = "BUSTED!";
                sb.Append(why + "\n\n");
                if (n > 0) sb.Append("The police took the " + n + " fish you had on you.\n");
                sb.Append("Fine: <color=#ff6060><b>-$" + fine
                    + "</b></color>\nPolice interest: <b>+35</b>\n\n<i>Sgt. Haddock will be keeping an eye on your shop for a while.</i>");
            }
            else
            {
                title = n > 0 ? "CLEAN GETAWAY" : "HOME EMPTY-HANDED";
                heatAdd = night.alarm == NightState.Alarm ? 15f : 4f;
                if (j.loc == Jobs.LakeLoc) Meta.I.fishStolen += n; // (heist fish were counted when pocketed)
                // the loot bucket rides home in the van: its fish end up in the pockets of whoever carried it last
                // (or the host's), ready to be netted out at the shop
                int fromBucket = 0;
                foreach (var f in hot)
                {
                    if (f.c != FC.Bucket) continue;
                    ulong keeper = props.TryGetValue(f.cid, out var lb) && lb.holder != NoOne && NetPlayer.Get(lb.holder) != null
                        ? lb.holder
                        : rackedBy.TryGetValue(f.cid, out var rb) && NetPlayer.Get(rb) != null ? rb : NetBoot.LocalId;
                    if (f.a.owned && !f.stolen) { f.stolen = true; Meta.I.fishStolen++; } // (pocketed fish were counted already)
                    S_MoveFish(f, FC.Pocket, (int)keeper, Vector3.zero);
                    fromBucket++;
                }
                if (n > 0) S_Stat(Stat.Getaways);
                sb.Append(n > 0 ? "You got away with <b>" + n + " fish</b> worth about <b>$" + value + "</b>. They're in your pockets"
                    + (fromBucket > 0 ? " (" + fromBucket + " rode home in the loot bucket)" : "") + ".\n\n"
                    : "Nothing in your pockets... but at least nobody caught you.\n\n");
                if (n > 0)
                    sb.Append("Take them out with the net ([RMB]) and release them into a display tank to sell. <b>Sell them slowly</b>: if lots of stolen fish turn up in your shop at once, the police will start asking questions.");
                if (night.alarm == NightState.Alarm) sb.Append("\n\n<color=#ffb040>Somebody saw you tonight. Police interest +15.</color>");
            }
            int xp = busted ? 5 : 20 + n * 4;
            Meta.I.xp += xp;
            sb.Append("\n\n+" + xp + " XP");
            Meta.I.job = null;
            Meta.I.active = -1;
            string t = title, body = sb.ToString();
            TravelHome();
            S_Popup(t, body); // (before the overnight shop report)
            NewDay(true); // (the overnight cool-off happens in here: tonight's heat lands on top of it)
            Meta.I.heat = Mathf.Min(100f, Meta.I.heat + heatAdd);
            CheckRaid();
            S_Meta();
        }

        // ---------------------------------------------------------------- the loot rack: buckets ride on the van's side
        public const int RackSpots = 6;
        public const float RackY = 0.46f;
        /// <summary>Which side of the van the crew comes from (+1 = its right side): the rack folds down there.</summary>
        public float RackSide => (Quaternion.Inverse(Quaternion.Euler(0, info.vanYaw, 0)) * (info.spawns[0] - info.van)).x < 0 ? -1f : 1f;

        /// <summary>Where bucket k stands on the rack (world).</summary>
        public Vector3 RackSpot(int k) =>
            root.TransformPoint(
                info.van + Quaternion.Euler(0, info.vanYaw, 0) * new Vector3(RackSide * 1.215f, RackY + 0.002f, -0.875f + k * 0.38f));

        int FreeRackSpot()
        {
            for (int k = 0; k < RackSpots; k++)
            {
                var at = RackSpot(k);
                bool free = true;
                foreach (var p in props.Values)
                    if (p.holder == NoOne && p.tank < 0 && !p.flying && (p.T.position - at).sqrMagnitude < 0.09f)
                    {
                        free = false;
                        break;
                    }
                if (free) return k;
            }
            return -1;
        }

        /// <summary>Server: who brought which bucket to the van (its fish end up in their pockets at home).</summary>
        readonly Dictionary<int, ulong> rackedBy = new Dictionary<int, ulong>();

        /// <summary>[E] at the van with a bucket on a night job: it goes on the rack, the hands are free for the next one. Anyone can
        /// take it off again.</summary>
        void RackBucket(ulong from, PropRt b)
        {
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(np.transform.position, root.TransformPoint(info.van)) > 7f) return;
            int k = FreeRackSpot();
            if (k < 0)
            {
                S_Toast("The rack on the van is full. Put it down beside it [G], it still comes along.", ToastKind.Info, from);
                return;
            }
            E(Op.PropPlace).I(b.id).V(RackSpot(k)).Q(root.rotation * Quaternion.Euler(0, info.vanYaw, 0)).I(-1).I(-1);
            Commit();
            rackedBy[b.id] = from;
            S_Sound(SfxId.Clack, RackSpot(k));
            S_Sound(SfxId.Splash, RackSpot(k));
            int here = 0;
            foreach (var f in FishIn(FC.Bucket, b.id)) if (IsLoot(f)) here++;
            S_Toast(here > 0 ? "Safe on the van: " + here + " fish. Your hands are free, go and get more!" : "Bucket stowed on the van.",
                ToastKind.Sneaky, from);
        }

        // ---------------------------------------------------------------- heat: selling hot fish
        /// <summary>A hot fish was just sold (to a shopper, at the sell bin, overnight): the police take an interest, more
        /// with every one sold the same day.</summary>
        public void HotSold(FishRt f, bool raidCheck = true)
        {
            var m = Meta.I;
            m.hotSold++;
            float before = m.heat;
            m.heat = Mathf.Min(100f, m.heat + 5f + 6f * m.hotSold * ((int)f.a.sp.rarity >= 2 ? 1.4f : 1f));
            if (before < 45f && m.heat >= 45f)
                m.AddMsg("Sgt. Haddock",
                    "Evening. Lot of fish going missing around town lately. Lakes, villas... Funny how many rare ones end up in shops. Just saying.");
            if (before < 75f && m.heat >= 75f)
                m.AddMsg("Sgt. Haddock",
                    "Your shop's been selling an awful lot of fish that match our stolen list. I'd stop. Today. Before I come and have a look myself.");
            if (raidCheck && locId == 0) CheckRaid();
            if (raidCheck) S_Meta();
        }

        /// <summary>At 100 the police raid the shop: every hot fish is confiscated and there's a fine.</summary>
        void CheckRaid()
        {
            var m = Meta.I;
            if (m.heat < 100f || locId != 0) return;
            int n = 0, value = 0;
            foreach (var f in new List<FishRt>(fish.Values)) if (f.hot)
            {
                n++;
                value += f.a.sp.price;
                S_RemoveFish(f);
            }
            int fine = 250 + value;
            m.money = Mathf.Max(0, m.money - fine);
            m.heat = 30f;
            m.hotSold = 0;
            m.timesCaught++;
            S_Popup("POLICE RAID!",
                "Sgt. Haddock and two constables walk in with a list of stolen fish... and find "
                    + (n > 0 ? "<b>" + n + "</b> of them in your shop." : "nothing, this time. They fine you anyway for the trouble.") +
                    "\n\nFine: <color=#ff6060><b>-$" + fine + "</b></color>" + (n > 0 ? "\nConfiscated: " + n + " fish" : "")
                    + "\n\n<i>\"Selling that many stolen fish that fast? Did you think nobody would notice?\"</i>");
            S_Sound(SfxId.Error, root.TransformPoint(info.spawns[0]));
            S_Meta();
        }

        /// <summary>Overnight: the police's interest cools off.</summary>
        void CoolHeat()
        {
            var m = Meta.I;
            m.heat = Mathf.Max(0f, m.heat - 18f);
            m.hotSold = 0;
        }
    }
}

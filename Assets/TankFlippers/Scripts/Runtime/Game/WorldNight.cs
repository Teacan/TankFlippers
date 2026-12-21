using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Replicated night-job state (poaching on the lake, the fish heist), applied on every peer from Op.Night.</summary>
    public class NightState
    {
        public const byte Quiet = 0, Searching = 1, Alarm = 2;
        public readonly ulong[] boatDriver = { World.NoOne, World.NoOne };
        public readonly Vector3[] boatPos = new Vector3[2];
        public readonly float[] boatYaw = new float[2];
        public readonly List<Vector3> spots = new List<Vector3>();
        public readonly List<int> spotLeft = new List<int>();
        public Vector3 patrolPos; public float patrolYaw, lightYaw; public byte patrolState; public bool hasPatrol;
        /// <summary>Heist: how loud the crew has been (0..100; at 100 the owner wakes up).</summary>
        public float noise;
        /// <summary>Quiet, Searching (the owner is up / the ranger is suspicious), Alarm (the police are on their way).</summary>
        public byte alarm;
        /// <summary>Seconds until the police arrive (while Alarm).</summary>
        public float policeT;
        public int BoatOf(ulong id) { for (int i = 0; i < boatDriver.Length; i++) if (boatDriver[i] == id) return i; return -1; }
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
                case 0: night.noise = r.B() * (100f / 255f); night.alarm = r.B(); night.policeT = r.F(); break;
                case 1: { int i = r.B(); night.boatDriver[i] = r.U(); night.boatPos[i] = r.V(); night.boatYaw[i] = r.F(); break; }
                case 2: night.patrolPos = r.V(); night.patrolYaw = r.F(); night.lightYaw = r.F(); night.patrolState = r.B(); night.hasPatrol = true; break;
                case 3:
                    {
                        int i = r.B(); var p = r.V(); int left = r.B();
                        while (night.spots.Count <= i) { night.spots.Add(Vector3.zero); night.spotLeft.Add(0); }
                        night.spots[i] = p; night.spotLeft[i] = left;
                        break;
                    }
            }
        }

        void WriteNightSnapshot(W w)
        {
            if (!Locations.IsNight(locId)) return;
            w.B(Op.Night).B(0).B((byte)Mathf.RoundToInt(night.noise * 2.55f)).B(night.alarm).F(night.policeT);
            for (int i = 0; i < night.boatDriver.Length; i++) w.B(Op.Night).B(1).B((byte)i).U(night.boatDriver[i]).V(night.boatPos[i]).F(night.boatYaw[i]);
            for (int i = 0; i < night.spots.Count; i++) w.B(Op.Night).B(3).B((byte)i).V(night.spots[i]).B((byte)night.spotLeft[i]);
            if (night.hasPatrol) w.B(Op.Night).B(2).V(night.patrolPos).F(night.patrolYaw).F(night.lightYaw).B(night.patrolState);
        }

        // ------------------------------------------------------------------ server
        float nightSendT, patrolSendT, rangerTheta, rangerSpotT, rangerLostT, sweepT, ownerT, ownerSeeT, whackT, ownerChaseT;
        ulong chaseId = NoOne;
        int ownerNpc = -1, ownerWp, wakes;
        bool ownerLeaving, nightEnding;
        float sentNoise = -1, sentPolice = -1; byte sentAlarm = 255;

        void ResetNightServer()
        {
            nightSendT = patrolSendT = rangerSpotT = rangerLostT = sweepT = ownerT = ownerSeeT = whackT = ownerChaseT = 0;
            chaseId = NoOne; ownerNpc = -1; ownerWp = 0; wakes = 0; ownerLeaving = false; nightEnding = false;
            sentNoise = -1; sentPolice = -1; sentAlarm = 255;
        }

        void S_Boat(int i, ulong driver, Vector3 pos, float yaw)
        {
            E(Op.Night).B(1).B((byte)i).U(driver).V(pos).F(yaw);
            Commit();
        }

        void S_NightState()
        {
            E(Op.Night).B(0).B((byte)Mathf.RoundToInt(Mathf.Clamp(night.noise, 0, 100) * 2.55f)).B(night.alarm).F(night.policeT);
            Commit();
            sentNoise = night.noise; sentAlarm = night.alarm; sentPolice = night.policeT;
        }

        /// <summary>Night job set-up: the lake's jet boats, fishing spots and ranger; or the villa's tanks full of prize fish.</summary>
        void PopulateNight(JobOffer j)
        {
            var rng = new System.Random(j.seed);
            if (j.loc == Jobs.LakeLoc)
            {
                var lc = root.TransformPoint(info.lakeCenter);
                for (int i = 0; i < 2 && i < info.boatPos.Count; i++) S_Boat(i, NoOne, root.TransformPoint(info.boatPos[i]), info.boatYaw[i] + root.eulerAngles.y);
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    float a = (float)(i / (double)n * Mathf.PI * 2 + rng.NextDouble() * 0.4);
                    float k = 0.28f + (float)rng.NextDouble() * 0.55f;
                    var p = lc + new Vector3(Mathf.Cos(a) * info.lakeA * k, info.lakeY, Mathf.Sin(a) * info.lakeB * k);
                    E(Op.Night).B(3).B((byte)i).V(p).B((byte)(2 + rng.Next(0, 3)));
                }
                rangerTheta = -Mathf.PI * 0.5f; // starts on the far side, away from the dock
                night.patrolPos = lc + new Vector3(Mathf.Cos(rangerTheta) * info.lakeA * 0.6f, info.lakeY, Mathf.Sin(rangerTheta) * info.lakeB * 0.6f);
                E(Op.Night).B(2).V(night.patrolPos).F(90).F(0).B(0);
            }
            else
            {
                var prize = FishDB.Get(j.fish);
                for (int ti = 0; ti < info.tankSlots.Count; ti++)
                {
                    var slot = info.tankSlots[ti];
                    var spec = slot.spec; spec.water = Water.Fresh;
                    var t = S_SpawnTank(spec, slot.pos, slot.yaw, 1f, 0.03f, Water.Fresh, rng.Next(1, 99999), 30, false);
                    foreach (var et in new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump })
                    {
                        var ed = ItemDB.Equip(et, 3) ?? ItemDB.Equip(et, 2);
                        if (ed != null) S_SpawnProp(ed.id, Vector3.zero, Quaternion.identity, false, t.id, (int)et, rng.Next(), 20);
                    }
                    var decor = new List<ItemDef>();
                    foreach (var d in ItemDB.All) if ((d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) && !d.hidden && d.water != Water.Salt && d.price >= 25) decor.Add(d);
                    int nd = Mathf.RoundToInt(spec.size.x * 3f);
                    for (int k = 0; k < nd && decor.Count > 0; k++)
                    {
                        var d = decor[rng.Next(decor.Count)];
                        var lp = new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.85f, t.v.baseY - 0.01f, ((float)rng.NextDouble() - 0.5f) * spec.size.z * 0.6f - spec.size.z * 0.08f);
                        S_SpawnProp(d.id, t.v.LocalToWorld(lp), t.v.transform.rotation * Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0), false, t.id, -1, rng.Next(), 15);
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
            if (j.loc == Jobs.HeistLoc)
            {
                // a bucket of water by the van: somewhere to keep the loot alive (it rides home in the van)
                S_SpawnProp(ItemDB.Bucket, BucketSpot(), Quaternion.identity, false, -1, -1, 0, 0, (int)Water.Fresh, 100);
            }
            night.noise = 0; night.alarm = NightState.Quiet; night.policeT = 0;
            S_NightState();
            Music.Play(6);
        }

        /// <summary>Server, every frame of a night job.</summary>
        void NightTick(float dt)
        {
            var j = Meta.I.job;
            if (nightEnding || j == null || !j.Night || !Locations.IsNight(locId)) return;
            if (locId == Jobs.LakeLoc) RangerTick(dt); else OwnerTick(dt);
            if (nightEnding) return;
            if (night.alarm == NightState.Alarm)
            {
                night.policeT -= dt;
                if (night.policeT <= 0)
                {
                    FinishNight(true, locId == Jobs.LakeLoc ? "Blue lights all round the lake: the police were waiting at the car park." : "The police pulled up outside with the sirens wailing. Caught red-handed, net in hand.");
                    return;
                }
            }
            nightSendT -= dt;
            if (nightSendT <= 0 || night.alarm != sentAlarm)
            {
                nightSendT = 0.2f;
                if (Mathf.Abs(night.noise - sentNoise) > 0.5f || night.alarm != sentAlarm || Mathf.Abs(night.policeT - sentPolice) > 0.15f) S_NightState();
            }
        }

        /// <summary>A sound the owner might hear (heist only): thrown things, splashes, shoves.</summary>
        public void NightNoise(float amount)
        {
            if (locId != Jobs.HeistLoc || night.alarm == NightState.Alarm) return;
            night.noise = Mathf.Min(100f, night.noise + amount);
        }

        void Alarm(string msg, float seconds)
        {
            if (night.alarm == NightState.Alarm) return;
            night.alarm = NightState.Alarm; night.policeT = seconds;
            S_NightState();
            S_Toast(msg, ToastKind.Bad);
        }

        // ---------------------------------------------------------------- the lake ranger
        bool InBeam(Vector3 from, float lightYaw, NetPlayer p, out float dist)
        {
            var to = p.transform.position - from; to.y = 0;
            dist = to.magnitude;
            if (dist > 21f) return false;
            if (dist < 2.5f) return true;
            float ang = Mathf.Abs(Mathf.DeltaAngle(lightYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg));
            if (ang > 11f + 22f / dist) return false;
            var eye = from + Vector3.up * 2.4f; var tgt = p.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(eye, tgt, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        Vector3 ClampToLake(Vector3 p, float k)
        {
            var lc = root.TransformPoint(info.lakeCenter);
            var d = p - lc; float ex = d.x / (info.lakeA * k), ez = d.z / (info.lakeB * k);
            float e = Mathf.Sqrt(ex * ex + ez * ez);
            if (e > 1f) { d.x /= e; d.z /= e; }
            return new Vector3(lc.x + d.x, root.position.y + info.lakeY, lc.z + d.z);
        }

        void RangerTick(float dt)
        {
            var lc = root.TransformPoint(info.lakeCenter);
            float A = info.lakeA, B = info.lakeB;
            sweepT += dt;
            var pos = night.patrolPos; float yaw = night.patrolYaw, light;
            if (chaseId == NoOne)
            {
                // a slow loop round the lake, the searchlight sweeping across the water on the inside
                float R = (A + B) * 0.5f * 0.6f;
                rangerTheta += (night.alarm == NightState.Alarm ? 5.5f : 3.4f) / R * dt;
                var want = lc + new Vector3(Mathf.Cos(rangerTheta) * A * 0.6f, info.lakeY, Mathf.Sin(rangerTheta) * B * 0.6f);
                var mv = want - pos; mv.y = 0;
                pos = Vector3.MoveTowards(pos, want, 7f * dt);
                if (mv.sqrMagnitude > 0.0004f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg, 120f * dt);
                var inV = lc - pos;
                light = Mathf.Atan2(inV.x, inV.z) * Mathf.Rad2Deg + Mathf.Sin(sweepT * 0.75f) * 70f;
                NetPlayer seen = null;
                foreach (var p in NetPlayer.All) if (InBeam(pos, light, p, out _)) { seen = p; break; }
                if (seen != null) rangerSpotT += dt * (night.BoatOf(seen.OwnerClientId) >= 0 ? 1.4f : 1f);
                else rangerSpotT = Mathf.Max(0, rangerSpotT - dt * 0.6f);
                if (seen != null && rangerSpotT > 0.45f)
                {
                    chaseId = seen.OwnerClientId; rangerSpotT = 0; rangerLostT = 0;
                    S_Sound(SfxId.Error, pos);
                    Alarm(night.alarm == NightState.Alarm ? "The ranger found you again!" : "SPOTTED! The ranger is radioing the police: get back to the van before they get here!", 70f);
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
                    var d = target - pos; d.y = 0;
                    pos += Vector3.ClampMagnitude(d, 9.3f * dt);
                    pos.y = root.position.y + info.lakeY;
                    if (d.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 200f * dt);
                    var lt = tp - pos; light = Mathf.Atan2(lt.x, lt.z) * Mathf.Rad2Deg;
                    lt.y = 0; float dist = lt.magnitude;
                    bool inBoat = night.BoatOf(chaseId) >= 0;
                    if (inBoat && dist < 3.0f)
                    {
                        FinishNight(true, "The ranger pulled up alongside and grabbed you by the collar. \"Fishing without a licence. At NIGHT. In a NATURE RESERVE.\"");
                        return;
                    }
                    // out of sight for long enough: he loses you (the police are still coming)
                    if (dist > 30f || !inBoat && dist > 12f) rangerLostT += dt; else rangerLostT = 0;
                    if (rangerLostT > 5f)
                    {
                        chaseId = NoOne; rangerLostT = 0;
                        S_Toast("You lost the ranger... but the police are still on their way!", ToastKind.Sneaky);
                    }
                }
            }
            night.patrolPos = pos; night.patrolYaw = yaw; night.lightYaw = light;
            night.patrolState = (byte)(chaseId != NoOne ? 2 : night.alarm == NightState.Alarm ? 1 : 0);
            patrolSendT -= dt;
            if (patrolSendT <= 0)
            {
                patrolSendT = 0.1f;
                E(Op.Night).B(2).V(pos).F(yaw).F(light).B(night.patrolState);
                Commit();
            }
        }

        // ---------------------------------------------------------------- the heist: noise and the owner
        bool OwnerSees(Npc n, NetPlayer p, out float dist)
        {
            var eye = n.transform.position + Vector3.up * 1.6f;
            var tgt = p.transform.position + Vector3.up * (p.crouch ? 0.8f : 1.4f);
            var to = tgt - eye; dist = to.magnitude;
            float range = p.crouch ? 4.5f : 9.5f;
            if (dist > range) return false;
            var f = n.transform.forward; f.y = 0; var tf = to; tf.y = 0;
            if (dist > 1.4f && Vector3.Angle(f, tf) > 62f) return false;
            return !Physics.Raycast(eye, to / dist, dist - 0.35f, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        void OwnerTick(float dt)
        {
            var h = info.house;
            // footsteps: running is loud, walking nearly silent, crouching silent
            if (night.alarm != NightState.Alarm)
            {
                foreach (var p in NetPlayer.All)
                {
                    var lp = root.InverseTransformPoint(p.transform.position);
                    if (!h.Contains(new Vector2(lp.x, lp.z))) continue;
                    if (p.speed > 4.3f) night.noise += 26f * dt;          // running: she's up in ~4 s
                    else if (p.speed > 1.0f && !p.crouch) night.noise += 7.5f * dt; // walking: creaky floorboards, slowly
                }
                foreach (var f in fish.Values) if (f.c == FC.Floor && f.a.state != FishState.Dead) night.noise += 6f * dt; // flopping fish
                night.noise = Mathf.Clamp(night.noise - (night.alarm == NightState.Quiet ? 3.5f : 2f) * dt, 0, 100);
            }
            if (night.alarm == NightState.Quiet && night.noise >= 99.5f) Wake();
            if (ownerNpc < 0 || !npcs.TryGetValue(ownerNpc, out var n) || n == null) return;
            var flat = n.transform.position; flat.y = 0;
            if (night.alarm == NightState.Searching)
            {
                ownerT += dt;
                NetPlayer seen = null; float sd = 99;
                foreach (var p in NetPlayer.All) if (OwnerSees(n, p, out float d) && d < sd) { seen = p; sd = d; }
                if (seen != null) ownerSeeT += dt * (sd < 3f ? 4f : 1.6f); else ownerSeeT = Mathf.Max(0, ownerSeeT - dt);
                if (seen != null && ownerSeeT > 0.4f)
                {
                    E(Op.NpcSay).I(ownerNpc).Str(Pick("THIEF!!! POLICE! POLICE!", "BURGLARS! In MY house?! I'm calling the police!", "Not my precious fish!! HELP! POLICE!"));
                    E(Op.NpcGoal).I(ownerNpc).V(seen.transform.position).B(3); Commit();
                    Alarm("She saw you! The police are on their way: grab what you can and get to the van!", 40f);
                    return;
                }
                // a fresh racket while she's looking: she heads straight for it
                if (night.noise >= 99f && !ownerLeaving)
                {
                    NetPlayer loud = null; foreach (var p in NetPlayer.All) if (p.speed > 4.3f) loud = p;
                    if (loud != null) { E(Op.NpcGoal).I(ownerNpc).V(loud.transform.position).B(1); E(Op.NpcSay).I(ownerNpc).Str("What was THAT?!"); Commit(); night.noise = 70; }
                }
                var g = n.goal; g.y = 0;
                if ((flat - g).magnitude < 0.5f || ownerT > 14f)
                {
                    ownerT = 0;
                    if (!ownerLeaving)
                    {
                        ownerWp++;
                        if (ownerWp >= info.searchRoute.Count)
                        {
                            ownerLeaving = true;
                            E(Op.NpcSay).I(ownerNpc).Str(wakes == 1 ? Pick("Hmph. Must have been the cat.", "I'm hearing things again...", "Silly old house. Back to bed.") : "I'll get you next time, whoever you are...");
                            E(Op.NpcGoal).I(ownerNpc).V(root.TransformPoint(info.ownerDoor)).B(1);
                        }
                        else E(Op.NpcGoal).I(ownerNpc).V(root.TransformPoint(info.searchRoute[ownerWp])).B(1);
                        Commit();
                    }
                    else
                    {
                        // back upstairs: lights off, it goes quiet again (she sleeps lighter now)
                        E(Op.NpcRemove).I(ownerNpc); ownerNpc = -1;
                        E(Op.Lights).Bo(true); Commit();
                        night.alarm = NightState.Quiet; night.noise = Mathf.Min(70f, 25f + wakes * 15f);
                        S_NightState();
                        S_Toast("She went back to bed. Phew. (She'll be quicker to wake now.)", ToastKind.Sneaky);
                    }
                }
            }
            else if (night.alarm == NightState.Alarm)
            {
                // she gives chase, handbag swinging
                ownerChaseT -= dt; whackT -= dt;
                NetPlayer near = null; float nd = 99;
                foreach (var p in NetPlayer.All) { float d = Vector3.Distance(p.transform.position, n.transform.position); if (d < nd) { nd = d; near = p; } }
                if (near != null && ownerChaseT <= 0) { ownerChaseT = 0.5f; E(Op.NpcGoal).I(ownerNpc).V(near.transform.position).B(3); Commit(); }
                if (near != null && nd < 1.15f && whackT <= 0)
                {
                    whackT = 2.2f;
                    var dir = near.transform.position - n.transform.position; dir.y = 0; dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
                    NetGame.I.Knock(near.OwnerClientId, dir * 3.4f + Vector3.up * 1.4f, Pick("WHACKED with a handbag!", "Handbag to the face!", "BONK! She's stronger than she looks!"));
                    S_Sound(SfxId.Bonk, near.transform.position + Vector3.up * 1.4f);
                }
            }
        }

        void Wake()
        {
            wakes++;
            night.alarm = NightState.Searching; night.noise = 100; ownerT = 0; ownerSeeT = 0; ownerLeaving = false; ownerWp = 0;
            E(Op.Lights).Bo(false);
            ownerNpc = nextNpcId++;
            var door = root.TransformPoint(info.ownerDoor);
            E(Op.NpcSpawn).I(ownerNpc).I(2).V(door).F(root.eulerAngles.y).I(6).Str("Lady Goldfinch");
            E(Op.NpcSay).I(ownerNpc).Str(wakes == 1 ? "Hello? Who's down there?!" : "I KNOW someone's there! Show yourself!");
            E(Op.NpcGoal).I(ownerNpc).V(root.TransformPoint(info.searchRoute[0])).B(1);
            Commit();
            S_NightState();
            S_Sound(SfxId.Click, door + Vector3.up * 2f);
            S_Toast("The lights just came on... she's coming down! Hide (crouch behind something)!", ToastKind.Warn);
        }

        // ---------------------------------------------------------------- boats and poaching (commands)
        void BoardBoat(ulong from, int i)
        {
            var np = NetPlayer.Get(from);
            if (np == null || locId != Jobs.LakeLoc || i < 0 || i >= night.boatDriver.Length) return;
            if (night.boatDriver[i] != NoOne) { S_Toast("Someone's already driving that one.", ToastKind.Info, from); return; }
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

        void Poach(ulong from, int spot)
        {
            var np = NetPlayer.Get(from);
            if (np == null || locId != Jobs.LakeLoc || spot < 0 || spot >= night.spots.Count) return;
            if (night.BoatOf(from) < 0) return;
            var to = night.spots[spot] - np.transform.position; to.y = 0;
            if (to.magnitude > 4.5f || night.spotLeft[spot] <= 0) return;
            int n = Mathf.Min(night.spotLeft[spot], 1 + (srng.NextDouble() < 0.45 ? 1 : 0));
            night.spotLeft[spot] -= n;
            E(Op.Night).B(3).B((byte)spot).V(night.spots[spot]).B((byte)night.spotLeft[spot]);
            var names = new List<string>();
            for (int k = 0; k < n; k++)
            {
                var sp = FishDB.RollPond(srng, 2, srng.NextDouble() < 0.15, false);
                if (srng.NextDouble() < 0.5) sp = FishDB.Roll(srng, Water.Fresh, 2, false, false);
                S_SpawnFish(sp.id, FC.Pocket, (int)from, Vector3.zero, 0, false, false, true, true);
                names.Add(sp.name);
            }
            Commit();
            S_Sound(SfxId.Catch, night.spots[spot]);
            S_Fx(0, night.spots[spot], Vector3.up);
            S_Toast("Hauled in: " + string.Join(", ", names) + (night.spotLeft[spot] > 0 ? "" : " (spot fished out)"), ToastKind.Sneaky, from);
        }

        /// <summary>Stolen tonight and still alive: in a pocket, the net or the loot bucket.</summary>
        public static bool IsLoot(FishRt f) => f.hot && (f.c == FC.Pocket || f.c == FC.Net || f.c == FC.Bucket) && f.a.state != FishState.Dead;

        void NightProgress(JobOffer j)
        {
            int n = 0, value = 0; bool prize = false;
            foreach (var f in fish.Values)
                if (IsLoot(f)) { n++; value += f.a.sp.price; if (f.a.sp.id == j.fish) prize = true; }
            var pr = Meta.I.prog;
            if (j.Has(Task.Poach)) pr[(int)Task.Poach] = Mathf.Clamp01(n / (float)Mathf.Max(1, j.fish));
            if (j.Has(Task.Heist)) { var ps = FishDB.Get(j.fish); pr[(int)Task.Heist] = prize ? 1f : Mathf.Clamp01(value / (float)Mathf.Max(1, ps != null ? ps.price * 2 : 200)) * 0.9f; }
            pr[(int)Task.Getaway] = 0;
        }

        /// <summary>The end of a night job: busted (fine, the loot confiscated, the police interested) or a clean getaway
        /// with hot fish in your pockets. Either way you get home in the morning.</summary>
        public void FinishNight(bool busted, string why)
        {
            var j = Meta.I.job;
            if (j == null || nightEnding) return;
            nightEnding = true;
            int n = 0, value = 0; var hot = new List<FishRt>();
            foreach (var f in fish.Values) if (IsLoot(f)) { n++; value += f.a.sp.price; hot.Add(f); }
            var sb = new StringBuilder(); string title; float heatAdd;
            if (busted)
            {
                int fine = 150 + value / 2 + (j.loc == Jobs.HeistLoc ? 150 : 0);
                foreach (var f in hot) S_RemoveFish(f);
                Meta.I.money = Mathf.Max(0, Meta.I.money - fine); Meta.I.timesCaught++;
                heatAdd = 35f;
                title = "BUSTED!";
                sb.Append(why + "\n\n");
                if (n > 0) sb.Append("The police took the " + n + " fish you had on you.\n");
                sb.Append("Fine: <color=#ff6060><b>-$" + fine + "</b></color>\nPolice interest: <b>+35</b>\n\n<i>Sgt. Haddock will be keeping an eye on your shop for a while.</i>");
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
                    ulong keeper = props.TryGetValue(f.cid, out var lb) && lb.holder != NoOne && NetPlayer.Get(lb.holder) != null ? lb.holder : NetBoot.LocalId;
                    if (f.a.owned && !f.stolen) { f.stolen = true; Meta.I.fishStolen++; } // (pocketed fish were counted already)
                    S_MoveFish(f, FC.Pocket, (int)keeper, Vector3.zero);
                    fromBucket++;
                }
                if (n > 0) S_Stat(Stat.Getaways);
                sb.Append(n > 0 ? "You got away with <b>" + n + " fish</b> worth about <b>$" + value + "</b>. They're in your pockets" + (fromBucket > 0 ? " (" + fromBucket + " rode home in the loot bucket)" : "") + ".\n\n" : "Nothing in your pockets... but at least nobody caught you.\n\n");
                if (n > 0) sb.Append("Take them out with the net ([RMB]) and release them into a display tank to sell. <b>Sell them slowly</b>: if lots of stolen fish turn up in your shop at once, the police will start asking questions.");
                if (night.alarm == NightState.Alarm) sb.Append("\n\n<color=#ffb040>Somebody saw you tonight. Police interest +15.</color>");
            }
            int xp = busted ? 5 : 20 + n * 4;
            Meta.I.xp += xp; sb.Append("\n\n+" + xp + " XP");
            Meta.I.job = null; Meta.I.active = -1;
            string t = title, body = sb.ToString();
            TravelHome(null);
            S_Popup(t, body); // (before the overnight shop report)
            NewDay(true); // (the overnight cool-off happens in here: tonight's heat lands on top of it)
            Meta.I.heat = Mathf.Min(100f, Meta.I.heat + heatAdd);
            CheckRaid();
            S_Meta();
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
            if (before < 45f && m.heat >= 45f) m.AddMsg("Sgt. Haddock", "Evening. Lot of fish going missing around town lately. Lakes, villas... Funny how many rare ones end up in shops. Just saying.");
            if (before < 75f && m.heat >= 75f) m.AddMsg("Sgt. Haddock", "Your shop's been selling an awful lot of fish that match our stolen list. I'd stop. Today. Before I come and have a look myself.");
            if (raidCheck && locId == 0) CheckRaid();
            if (raidCheck) S_Meta();
        }

        /// <summary>At 100 the police raid the shop: every hot fish is confiscated and there's a fine.</summary>
        void CheckRaid()
        {
            var m = Meta.I;
            if (m.heat < 100f || locId != 0) return;
            int n = 0, value = 0;
            foreach (var f in new List<FishRt>(fish.Values)) if (f.hot) { n++; value += f.a.sp.price; S_RemoveFish(f); }
            int fine = 250 + value;
            m.money = Mathf.Max(0, m.money - fine); m.heat = 30f; m.hotSold = 0; m.timesCaught++;
            S_Popup("POLICE RAID!", "Sgt. Haddock and two constables walk in with a list of stolen fish... and find " + (n > 0 ? "<b>" + n + "</b> of them in your shop." : "nothing, this time. They fine you anyway for the trouble.") +
                "\n\nFine: <color=#ff6060><b>-$" + fine + "</b></color>" + (n > 0 ? "\nConfiscated: " + n + " fish" : "") + "\n\n<i>\"Selling that many stolen fish that fast? Did you think nobody would notice?\"</i>");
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

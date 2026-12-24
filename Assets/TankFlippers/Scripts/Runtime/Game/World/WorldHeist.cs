using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // ====================================================================== the fish heist as a break-in
    // Lady Goldfinch and her butler are up, pottering round the villa (lights on); the front door and the kitchen's
    // garden door are locked. Get in by picking the garden door's lock (slow, quiet: someone in the kitchen may hear the
    // scratching), kicking a door in (instant, but the whole house hears the crash) or ringing the doorbell: one of them
    // walks out to the front path to see who it was, leaving the front door open behind them. Anyone who sees you
    // inside calls the police; outside they only mind you if you're carrying their fish. Then out to the van.
    public partial class World
    {
        public const byte DoorLocked = 0, DoorOpen = 1, DoorBroken = 2, DoorShut = 3;
        /// <summary>Seconds of [Hold E] to pick a lock: the front door's deadbolt, the garden door.</summary>
        public const float PickFront = 8f, PickGarden = 4f;

        class Resident
        {
            public int npc;
            public bool butler;
            public byte mode;
            public float t, seeT, lineT, dwell, stay = -1, whackT, chaseT;
            public Vector3 goal;
            public int spot = -1;
        }

        const byte RRoam = 0, RLook = 1, RAnswer = 2, ROutside = 3, RBack = 4, RChase = 5;
        readonly List<Resident> residents = new List<Resident>();
        Vector3 noisePos;
        float dongT = -1, ringCd, rings;
        int frontOpenedBy = -1; // the resident who unlocked the front door to answer the bell (locks it again)

        void ResetHeistServer()
        {
            rackedBy.Clear();
            heistBlind = false;
            residents.Clear();
            dongT = -1;
            ringCd = 0;
            rings = 0;
            frontOpenedBy = -1;
            noisePos = Vector3.zero;
        }

        static Vector3 FlatV(Vector3 v) { v.y = 0; return v; }
        Npc NpcOf(Resident r) => npcs.TryGetValue(r.npc, out var n) && n != null ? n : null;
        Vector3 Spot(Vector3 local) => CustomerSpot(local);

        bool InHouse(Vector3 world)
        {
            var lp = root.InverseTransformPoint(world);
            return info.house.Contains(new Vector2(lp.x, lp.z));
        }

        // ------------------------------------------------------------------ set-up
        /// <summary>The heist's doors start locked, the residents somewhere in the house, a bucket of water at each
        /// player's feet.</summary>
        void PopulateHeist(System.Random rng)
        {
            ResetHeistServer();
            Physics.SyncTransforms();
            NavGrid.Invalidate();
            for (int i = 0; i < info.heistDoors.Count; i++) E(Op.Night).B(4).B((byte)i).B(DoorLocked);
            Commit();
            AddResident("Lady Goldfinch", 6, false, rng);
            AddResident("Jenkins", 16, true, rng);
            // a full bucket for each of the crew, right in front of where they start (the dark hid the one by the van)
            int crew = Mathf.Clamp(NetPlayer.All.Count, 1, 4);
            var fwd = root.TransformDirection(Quaternion.Euler(0, info.spawnYaw, 0) * Vector3.forward);
            var right = Vector3.Cross(Vector3.up, fwd);
            for (int k = 0; k < crew; k++)
            {
                var sp = root.TransformPoint(info.spawns[k]);
                var at = SafeGround(sp + fwd * 1.2f + right * 0.5f, sp + Vector3.up * 1.2f);
                S_SpawnProp(ItemDB.Bucket, at, Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), false, -1, -1, 0, 0,
                    (int)Water.Fresh, 100);
            }
            S_Toast(crew > 1
                ? "Buckets of water at your feet: carry one [E] and drop the fish in, they keep alive in it. Full hands? Stow it on the van [E]."
                : "A bucket of water at your feet: carry it [E] and drop the fish in, they keep alive in it. [E] at the van stows it.",
                ToastKind.Sneaky);
            Commit();
        }

        void AddResident(string name, int look, bool butler, System.Random rng)
        {
            var r = new Resident { npc = nextNpcId++, butler = butler };
            r.spot = info.roam.Count > 0 ? rng.Next(info.roam.Count) : -1;
            var p = r.spot >= 0 ? Spot(info.roam[r.spot]) : root.TransformPoint(info.frontInside);
            r.goal = p;
            r.dwell = 2f + (float)rng.NextDouble() * 6f;
            E(Op.NpcSpawn).I(r.npc).I(2).V(p).F((float)rng.NextDouble() * 360f).I(look).Str(name);
            E(Op.NpcGoal).I(r.npc).V(p).B(0);
            Commit();
            residents.Add(r);
        }

        void Goal(Resident r, Vector3 p, byte mood)
        {
            r.goal = p;
            r.stay = -1;
            E(Op.NpcGoal).I(r.npc).V(p).B(mood);
        }

        void Say(Resident r, string line) { E(Op.NpcSay).I(r.npc).Str(line); r.lineT = 6f; }

        // ------------------------------------------------------------------ noise
        /// <summary>A sound (heist only) somewhere: thrown things, splashes, shoves, footsteps. Far from the house it
        /// doesn't carry.</summary>
        public void HeistNoise(float amount, Vector3 at)
        {
            if (locId != Jobs.HeistLoc || night.alarm == NightState.Alarm) return;
            var lp = root.InverseTransformPoint(at);
            var h = info.house;
            float dx = Mathf.Max(h.xMin - lp.x, 0, lp.x - h.xMax), dz = Mathf.Max(h.yMin - lp.z, 0, lp.z - h.yMax);
            float away = Mathf.Sqrt(dx * dx + dz * dz);
            if (away > 4f) return;
            night.noise = Mathf.Min(100f, night.noise + amount * (away > 0 ? 0.5f : 1f));
            noisePos = at;
        }

        void Investigate(Resident r, Vector3 at, string line)
        {
            if (r.mode == RChase) return;
            if (r.mode == RAnswer || r.mode == ROutside || r.mode == RBack)
            {
                // still answering the door: only a real racket brings them back in
                if (night.noise < 99f) return;
                if (r.mode != RBack)
                {
                    r.mode = RBack;
                    Goal(r, Spot(info.frontInside), 1);
                    Say(r, "What on earth was THAT?!");
                }
                return;
            }
            r.mode = RLook;
            r.t = 0;
            Goal(r, NavGrid.FreeSpot(at, 2f), 1);
            if (line != null) Say(r, line);
            if (night.alarm == NightState.Quiet) { night.alarm = NightState.Searching; S_NightState(); }
            Commit();
        }

        // ------------------------------------------------------------------ every frame
        void HeistTick(float dt)
        {
            bool alarm = night.alarm == NightState.Alarm;
            ringCd -= dt;
            rings = Mathf.Max(0, rings - dt / 50f);
            if (dongT > 0 && (dongT -= dt) <= 0) { S_Sound(SfxId.Ding, root.TransformPoint(info.doorbell)); Commit(); }
            if (!alarm)
            {
                // footsteps in the house: running is loud, walking a little, crouching silent; flopping fish too
                foreach (var p in NetPlayer.All)
                {
                    if (!InHouse(p.transform.position)) continue;
                    float add = p.speed > 4.3f ? 26f * dt : p.speed > 1.0f && !p.crouch ? 7.5f * dt : 0;
                    if (add > 0) { night.noise += add; noisePos = p.transform.position; }
                }
                foreach (var f in fish.Values)
                    if (f.c == FC.Floor && f.a.state != FishState.Dead && f.v != null && InHouse(f.v.transform.position))
                    {
                        night.noise += 6f * dt;
                        noisePos = f.v.transform.position;
                    }
                night.noise = Mathf.Clamp(night.noise - 3.5f * dt, 0, 100);
                // a racket: the nearest one comes to look; something really loud brings everyone
                bool looking = false;
                foreach (var r in residents) if (r.mode == RLook) looking = true;
                if (night.noise >= 99f || (night.noise >= 60f && !looking))
                {
                    bool all = night.noise >= 99f;
                    Resident near = null;
                    float nd = 1e9f;
                    foreach (var r in residents)
                    {
                        var n = NpcOf(r);
                        if (n == null || r.mode == RChase) continue;
                        if (all)
                        {
                            Investigate(r, noisePos, r.butler ? Pick("Good heavens, what was that?", "Is everything alright, madam?!")
                                : Pick("WHAT was THAT?!", "Jenkins?! Was that you?!"));
                            continue;
                        }
                        float d = (n.transform.position - noisePos).sqrMagnitude;
                        if (d < nd && r.mode != ROutside && r.mode != RAnswer) { nd = d; near = r; }
                    }
                    if (near != null)
                        Investigate(near, noisePos, near.butler ? Pick("Hm? Did something fall?", "I say... is someone there?")
                            : Pick("What was that noise?", "Hello? Who's there?"));
                    night.noise = Mathf.Min(night.noise, 72f);
                }
            }
            foreach (var r in residents)
            {
                var n = NpcOf(r);
                if (n == null) continue;
                r.t += dt;
                r.lineT -= dt;
                if (night.alarm == NightState.Alarm && r.mode != RChase) { r.mode = RChase; r.chaseT = 0; }
                if (r.mode != RChase && Watch(r, n, dt)) return; // (raised the alarm)
                var pos = n.transform.position;
                bool there = FlatV(pos - r.goal).magnitude < 0.55f;
                if (there && r.stay < 0) r.stay = r.t;
                float stayed = r.stay < 0 ? 0 : r.t - r.stay;
                switch (r.mode)
                {
                    case RRoam:
                        DoorChores(r, pos);
                        if ((there && stayed > r.dwell) || r.t > 30f) NextSpot(r);
                        break;
                    case RLook:
                        if ((there && stayed > 3.5f) || r.t > 16f)
                        {
                            Say(r, r.butler ? Pick("Nothing. Must have been the cat.", "Hm. All in order.", "The pipes again, I expect.")
                                : Pick("Hmph. Must have been the cat.", "I'm hearing things again...", "Silly old house."));
                            NextSpot(r);
                            bool still = false;
                            foreach (var o in residents) if (o.mode == RLook) still = true;
                            if (!still && night.alarm == NightState.Searching)
                            {
                                night.alarm = NightState.Quiet;
                                S_NightState();
                            }
                        }
                        break;
                    case RAnswer:
                        if ((there && stayed > 0.6f) || r.t > 16f)
                        {
                            int fd = FrontDoor();
                            if (fd >= 0 && (night.doors[fd] == DoorLocked || night.doors[fd] == DoorShut))
                            {
                                SetDoor(fd, DoorOpen);
                                frontOpenedBy = r.npc;
                                S_Sound(SfxId.Door, root.TransformPoint(info.heistDoors[fd].pos) + Vector3.up);
                            }
                            r.mode = ROutside;
                            r.t = 0;
                            Goal(r, Spot(info.lurePos), 1);
                            Say(r, r.butler ? "Good evening? ...Hello?" : "Hello? Who's there?");
                            night.lure = 2;
                            S_NightState();
                        }
                        break;
                    case ROutside:
                        if (there && stayed > 2.5f && stayed - dt <= 2.5f)
                            Say(r, r.butler ? Pick("Nobody. How very peculiar.", "Is this some sort of prank?")
                                : Pick("Hello?! ...Anyone?", "Show yourselves, you rascals!"));
                        if ((there && stayed > 10f) || r.t > 26f)
                        {
                            r.mode = RBack;
                            r.t = 0;
                            Goal(r, Spot(info.frontInside), 0);
                            Say(r, r.butler ? Pick("Children. Every single night.", "Most irregular.")
                                : Pick("Blasted kids! Every single night!", "Ding-dong-ditch. At MY age."));
                        }
                        break;
                    case RBack:
                        if ((there && stayed > 0.3f) || r.t > 18f)
                        {
                            int fd = FrontDoor();
                            if (fd >= 0 && night.doors[fd] == DoorOpen && frontOpenedBy == r.npc && !SomeoneIn(fd))
                            {
                                SetDoor(fd, DoorLocked);
                                S_Sound(SfxId.Door, root.TransformPoint(info.heistDoors[fd].pos) + Vector3.up);
                            }
                            frontOpenedBy = -1;
                            NextSpot(r);
                            night.lure = 0;
                            S_NightState();
                        }
                        break;
                    case RChase: Chase(r, n, dt); break;
                }
            }
            Commit();
        }

        void NextSpot(Resident r)
        {
            r.mode = RRoam;
            r.t = 0;
            if (info.roam.Count == 0) return;
            int s = srng.Next(info.roam.Count);
            if (s == r.spot && info.roam.Count > 1) s = (s + 1 + srng.Next(info.roam.Count - 1)) % info.roam.Count;
            // two residents don't stand on the same spot
            foreach (var o in residents) if (o != r && o.spot == s && info.roam.Count > 2) s = (s + 1) % info.roam.Count;
            r.spot = s;
            r.dwell = 5f + (float)srng.NextDouble() * 9f;
            Goal(r, Spot(info.roam[s]), (byte)(srng.NextDouble() < 0.5 ? 0 : 2));
            if (r.lineT < -20f && srng.NextDouble() < 0.35)
                Say(r, r.butler ? Pick("Tea will be served in the drawing room, madam.", "*hums*",
                    "Now where did I put the silver polish...", "Another quiet evening at the villa.")
                    : Pick("Jenkins! More tea!", "Where ARE my reading glasses...", "Goodnight, my precious fishies.",
                        "*humming*", "Jenkins, did you feed the fish?"));
        }

        /// <summary>Doors left open or unlocked catch a passing resident's eye: they shut and lock them.</summary>
        void DoorChores(Resident r, Vector3 pos)
        {
            for (int i = 0; i < info.heistDoors.Count && i < night.doors.Count; i++)
            {
                byte st = night.doors[i];
                if (st != DoorOpen && st != DoorShut) continue;
                if (info.heistDoors[i].front && frontOpenedBy >= 0) continue; // the other one is out at the front: left open for them
                var d = info.heistDoors[i];
                var inside = root.TransformPoint(d.Outside(-0.7f));
                if (FlatV(pos - inside).magnitude > 2.6f || SomeoneIn(i)) continue;
                SetDoor(i, DoorLocked);
                S_Sound(SfxId.Door, root.TransformPoint(d.pos) + Vector3.up);
                Say(r, st == DoorOpen
                    ? (r.butler ? "Who left the door open? There's a draught." : "Who left this door open? Brrr!")
                    : (r.butler ? "I'm certain I locked this..." : "Hm. I'm sure I locked that."));
            }
        }

        /// <summary>Tests: the residents see nothing (the night test's sneaking part).</summary>
        public bool heistBlind;

        /// <summary>What a resident sees: you inside the house (or outside with their fish) = the police; a kicked-in door
        /// = the police. True when the alarm went up.</summary>
        bool Watch(Resident r, Npc n, float dt)
        {
            if (heistBlind) return false;
            NetPlayer seen = null;
            float sd = 99;
            foreach (var p in NetPlayer.All)
            {
                if (!OwnerSees(n, p, out float d)) continue;
                bool inside = InHouse(p.transform.position);
                if (!inside && !CarriesLoot(p.OwnerClientId))
                {
                    if (r.lineT <= 0 && d < 7f)
                        Say(r, r.butler ? Pick("Good evening.", "Can I help you?")
                            : Pick("Evening.", "Lovely night for a walk, isn't it?", "Hm? Who are you?"));
                    continue;
                }
                if (d < sd) { sd = d; seen = p; }
            }
            if (seen != null) r.seeT += dt * (sd < 3f ? 4f : 1.6f); else r.seeT = Mathf.Max(0, r.seeT - dt);
            if (seen != null && r.seeT > 0.45f)
            {
                Say(r, r.butler ? Pick("Intruders! Madam, call the police!", "BURGLARS! I shall summon the constabulary!")
                    : Pick("THIEF!!! POLICE! POLICE!", "BURGLARS! In MY house?! I'm calling the police!",
                        "Not my precious fish!! HELP! POLICE!"));
                E(Op.NpcGoal).I(r.npc).V(seen.transform.position).B(3);
                Commit();
                Alarm((r.butler ? "The butler" : "Lady Goldfinch")
                    + " saw you! The police are on their way: grab what you can and get to the van!", 40f);
                return true;
            }
            // a kicked-in door in plain view
            for (int i = 0; i < info.heistDoors.Count && i < night.doors.Count; i++)
            {
                if (night.doors[i] != DoorBroken) continue;
                var dp = root.TransformPoint(info.heistDoors[i].pos) + Vector3.up * 1.0f;
                var eye = n.transform.position + Vector3.up * 1.6f;
                var to = dp - eye;
                if (to.magnitude > 5.5f
                    || Physics.Raycast(eye, to.normalized, to.magnitude - 0.4f, Layers.World, QueryTriggerInteraction.Ignore))
                    continue;
                Say(r, r.butler ? "The door! We've been burgled! Police!" : "My DOOR!!! BURGLARS! POLICE!");
                Commit();
                Alarm("They found the broken door! The police are on their way: grab what you can and get to the van!", 40f);
                return true;
            }
            return false;
        }

        bool CarriesLoot(ulong who)
        {
            foreach (var f in fish.Values)
            {
                if (!IsLoot(f)) continue;
                if ((f.c == FC.Pocket || f.c == FC.Net) && (ulong)f.cid == who) return true;
                if (f.c == FC.Bucket && props.TryGetValue(f.cid, out var b) && b.holder == who) return true;
            }
            return false;
        }

        void Chase(Resident r, Npc n, float dt)
        {
            r.chaseT -= dt;
            r.whackT -= dt;
            NetPlayer near = null;
            float nd = 99;
            foreach (var p in NetPlayer.All)
            {
                float d = Vector3.Distance(p.transform.position, n.transform.position);
                if (d < nd) { nd = d; near = p; }
            }
            if (near == null) return;
            if (r.chaseT <= 0) { r.chaseT = 0.5f; E(Op.NpcGoal).I(r.npc).V(near.transform.position).B(3); }
            if (nd < 1.15f && r.whackT <= 0)
            {
                r.whackT = 2.2f;
                var dir = near.transform.position - n.transform.position;
                dir.y = 0;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
                NetGame.I.Knock(near.OwnerClientId, dir * 3.4f + Vector3.up * 1.4f,
                    r.butler ? Pick("Clonked with a silver tray!", "The butler did it! (with a tray)", "DONG! A silver tray to the head!")
                        : Pick("WHACKED with a handbag!", "Handbag to the face!", "BONK! She's stronger than she looks!"));
                S_Sound(SfxId.Bonk, near.transform.position + Vector3.up * 1.4f);
            }
        }

        // ------------------------------------------------------------------ doors and the doorbell
        int FrontDoor()
        {
            for (int i = 0; i < info.heistDoors.Count; i++) if (info.heistDoors[i].front && i < night.doors.Count) return i;
            return -1;
        }

        /// <summary>A player stands in door i's opening (it can't swing shut on them).</summary>
        bool SomeoneIn(int i)
        {
            var d = info.heistDoors[i];
            var dp = root.TransformPoint(d.pos);
            foreach (var p in NetPlayer.All) if (FlatV(p.transform.position - dp).magnitude < d.width * 0.5f + 0.45f) return true;
            return false;
        }

        void SetDoor(int i, byte st) { E(Op.Night).B(4).B((byte)i).B(st); Commit(); }

        /// <summary>Cmd.Heist: 0 lock picked (door), 1 kick in (door), 2 ring the bell, 3 picking (door, a scratch every
        /// half second), 4 open / shut (door; from inside a locked door just unlocks).</summary>
        void HeistCmd(ulong from, R rd)
        {
            int sub = rd.B();
            int i = sub == 2 ? -1 : rd.B();
            var np = NetPlayer.Get(from);
            if (np == null || locId != Jobs.HeistLoc || nightEnding) return;
            if (sub == 2) { RingBell(np); return; }
            if (i < 0 || i >= info.heistDoors.Count || i >= night.doors.Count) return;
            var d = info.heistDoors[i];
            var dp = root.TransformPoint(d.pos);
            var pp = np.transform.position;
            if (FlatV(pp - dp).magnitude > d.width * 0.5f + 2.2f) return;
            bool outside = Vector3.Dot(pp - dp, root.TransformDirection(d.Out)) > 0;
            byte st = night.doors[i];
            var mid = dp + Vector3.up * 1.1f;
            switch (sub)
            {
                case 0:
                    if (st != DoorLocked || !outside) return;
                    SetDoor(i, DoorOpen);
                    S_Sound(SfxId.Open, mid);
                    S_Toast("Click! " + (d.front ? "The front door" : "The garden door") + " swings open.", ToastKind.Sneaky);
                    HeistNoise(4f, mid);
                    break;
                case 1:
                    if (st != DoorLocked && st != DoorShut) return;
                    SetDoor(i, DoorBroken);
                    S_Sound(SfxId.Thud, mid);
                    S_Sound(SfxId.Bonk, mid);
                    E(Op.Fx).B(5).V(mid).V(root.TransformDirection(-d.Out));
                    E(Op.Fx).B(3).V(mid + Vector3.up * 0.6f).V(Vector3.up);
                    if (night.alarm != NightState.Alarm) { night.noise = 100f; noisePos = mid; }
                    S_Toast("CRASH! The door flies open. Everyone in the house heard that!", ToastKind.Warn);
                    break;
                case 3:
                    if (st != DoorLocked || !outside) return;
                    S_Sound(SfxId.Clack, mid);
                    HeistNoise(1.2f, mid);
                    // someone right on the other side hears the scratching in the lock
                    foreach (var r in residents)
                    {
                        var n = NpcOf(r);
                        if (n == null || r.mode == RLook || r.mode == RChase || FlatV(n.transform.position - dp).magnitude > 3.4f
                            || !InHouse(n.transform.position))
                            continue;
                        Investigate(r, root.TransformPoint(d.Outside(-0.9f)), r.butler ? "Is someone at the door?"
                            : "Who's fiddling with my door?!");
                    }
                    break;
                case 4:
                    if (st == DoorOpen)
                    {
                        if (SomeoneElseIn(i, from))
                        {
                            S_Toast("Someone's standing in the doorway.", ToastKind.Info, from);
                            return;
                        }
                        SetDoor(i, DoorShut);
                        S_Sound(SfxId.Close, mid);
                        HeistNoise(3f, mid);
                    }
                    else if (st == DoorShut || (st == DoorLocked && !outside))
                    {
                        SetDoor(i, DoorOpen);
                        S_Sound(SfxId.Open, mid);
                        HeistNoise(2f, mid);
                    }
                    break;
            }
            Commit();
        }

        bool SomeoneElseIn(int i, ulong me)
        {
            var d = info.heistDoors[i];
            var dp = root.TransformPoint(d.pos);
            foreach (var p in NetPlayer.All)
                if (p.OwnerClientId != me && FlatV(p.transform.position - dp).magnitude < d.width * 0.5f + 0.4f)
                    return true;
            return false;
        }

        void RingBell(NetPlayer np)
        {
            var bell = root.TransformPoint(info.doorbell);
            if (Vector3.Distance(np.transform.position, bell) > 3.2f || ringCd > 0) return;
            ringCd = 2.5f;
            S_Sound(SfxId.Ding, bell);
            dongT = 0.42f;
            Commit();
            if (night.alarm == NightState.Alarm) return;
            foreach (var r in residents) if (r.mode == RAnswer || r.mode == ROutside || r.mode == RBack) return; // already on the way
            rings += 1f;
            Resident lady = null, who = null;
            foreach (var r in residents)
            {
                if (!r.butler) lady = r;
                if (r.mode != RChase && NpcOf(r) != null && (who == null || r.butler)) who = r;
            }
            if (rings >= 4f)
            {
                if (lady != null) Say(lady, "That's IT! I'm calling the police on you hooligans!");
                Commit();
                Alarm("You rang once too often: she's called the police!", 60f);
                return;
            }
            if (who == null) return;
            who.mode = RAnswer;
            who.t = 0;
            Goal(who, Spot(info.frontInside), 0);
            Say(who, rings < 2f
                ? (who.butler ? "Coming, coming!" : "Who on earth is calling at this hour?")
                : rings < 3f
                    ? (who.butler ? "Again? Most peculiar..." : "AGAIN?!")
                : "If this is those kids again...");
            night.lure = 1;
            S_NightState();
            if (rings >= 3f) S_Toast("Careful: ring again and she'll call the police.", ToastKind.Warn);
            Commit();
        }
    }
}

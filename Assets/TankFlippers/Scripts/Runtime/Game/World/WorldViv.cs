using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Vivariums on the server: the pool (its fish, its pump, what is poured into it) and who gets along with whom.
    /// Everything about the land part is a terrarium's (WorldTerra).</summary>
    public partial class World
    {
        static readonly List<FishSpecies> vivBuf = new List<FishSpecies>();

        /// <summary>Everybody alive in this tank, one entry per animal.</summary>
        public void Residents(TankRt t, List<FishSpecies> into)
        {
            into.Clear();
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.state != FishState.Dead) into.Add(f.a.sp);
        }

        public bool PumpRuns(TankRt t) => EquipIn(t, EquipType.AirPump) is PropRt p && !p.broken && p.def.land;

        /// <summary>What this one has to complain about in here (every peer works it out for itself).</summary>
        public static Community.Clash Grumble(TankRt t, FishSpecies s, List<FishSpecies> all, out FishSpecies with)
        {
            with = null;
            if (s.critter != null && s.critter.pool != Water.None && (t.Dry || t.level < 0.25f || t.Wet != s.critter.pool))
                return Community.Clash.Water;
            if (!t.Viv) return Community.Clash.None;
            int same = 0;
            foreach (var o in all)
            {
                if (o == s && same++ == 0) continue;
                var k = Community.Between(s, o);
                // (a couple in a nursery forgives each other everything)
                if (k != Community.Clash.None && t.mark == Breeding.Keep && Nests.Match(s, o) != null) continue;
                if (k != Community.Clash.None) { with = o; return k; }
            }
            return Community.Clash.None;
        }

        /// <summary>A whole little world: at least three kinds, somebody in the water, somebody on land, nobody with a complaint, the
        /// climate right.</summary>
        public bool Harmony(TankRt t)
        {
            if (!t.Viv) return false;
            Residents(t, vivBuf);
            if (Community.Kinds(vivBuf, out bool pool, out bool land) < Community.Full || !pool || !land) return false;
            foreach (var s in vivBuf) if (Grumble(t, s, vivBuf, out _) != Community.Clash.None) return false;
            return ClimateOk(t);
        }

        /// <summary>A vivarium with nobody but fish in it: they get fish food.</summary>
        public static bool FishOnly(TankRt t)
        {
            if (!t.Viv || I == null) return false;
            bool any = false;
            foreach (var f in I.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.state != FishState.Dead)
            {
                if (f.a.sp.critter != null) return false;
                any = true;
            }
            return any;
        }

        /// <summary>What kind of water is in there changes: salt water in a vivarium's pool makes it brackish.</summary>
        void SetWet(TankRt t, Water w)
        {
            if (!t.Viv) { t.type = w; return; }
            bool b = w != Water.Fresh && w != Water.None;
            if (t.v.spec.brack != b) { t.v.SetBrack(b); S_Water(t); }
        }

        /// <summary>The surface things splash into, world space.</summary>
        static Vector3 SurfaceOf(TankRt t) => t.v.LocalToWorld(t.Viv ? new Vector3(t.v.PoolDeep.x, t.v.PoolTopLocal, t.v.PoolDeep.z)
            : new Vector3(0, t.v.WaterTopLocal, 0));

        /// <summary>Server, every frame: the pool of a vivarium and the fish in it.</summary>
        void PoolTick(TankRt t, List<FishAgent> list, float dt, Vector3? threat, bool served)
        {
            var pump = EquipIn(t, EquipType.AirPump);
            bool runs = pump != null && !pump.broken && t.level > 0.1f;
            if (t.level > 0.05f && !(runs && Stale(t)))
                t.murk = runs ? Mathf.Max(0, t.murk - dt * 0.004f * Mathf.Max(1, pump.def.tier))
                    : t.murk < 0.75f ? t.murk + dt * (0.00025f + 0.00005f * list.Count)
                    : t.murk;
            if (list.Count == 0) return;
            bool shallow = t.level < 0.3f;
            var b = t.v.PoolBounds;
            var meal = t.v.Depth(t.feedAt.x, t.feedAt.z) > 0.03f ? t.feedAt : t.v.PoolDeep;
            if (served) foreach (var a in list)
                if (a.state == FishState.Swim && (a.retarget <= dt * 2f || a.retarget > 1.6f))
                {
                    var p = meal;
                    p.x += Random.Range(-0.12f, 0.12f);
                    p.z += Random.Range(-0.1f, 0.1f);
                    p.y = b.max.y - Random.Range(0f, 0.03f);
                    a.target = Vector3.Max(b.min, Vector3.Min(b.max, p));
                    a.retarget = 0.45f + Random.value * 0.9f;
                }
            CritterSim.StepPool(this, t, list, dt, threat, shallow, srng);
            int dry = 0;
            var wet = t.Wet;
            foreach (var a in list)
            {
                if (a.state == FishState.Dead) continue;
                var f = fish[a.uid];
                bool wrong = !(a.sp.water == wet || wet == Water.Brackish && a.sp.water != Water.None || a.sp.water == Water.None);
                if (wet == Water.Brackish && a.sp.water != Water.Brackish) wrong = Time.time % 3 < 1.5f;
                bool stranded = Stranded(t, a.sp, false);
                if (stranded)
                {
                    dry++;
                    a.dryTime += dt;
                    a.pos.y = t.v.BedY(a.pos.x, a.pos.z) + 0.012f;
                    a.pitch = 0;
                    a.speed01 = 0;
                    a.vel = Vector3.zero;
                    if (srng.NextDouble() < dt * 1.5) a.yaw += Random.Range(-60f, 60f);
                }
                else a.dryTime = shallow ? Mathf.Min(a.dryTime + dt * 0.3f, 40f) : Mathf.Max(0, a.dryTime - dt);
                float hardy = Meta.I.HardyMul;
                if (wrong && t.level > 0.05f) a.sick += dt / 45f * hardy;
                if (stranded && a.dryTime > 2f) a.sick += dt / (11f + a.uid % 7) * hardy;
                else if (a.dryTime > 20f) a.sick += dt / 60f * hardy;
                bool scared = Sulks(t, a, dt);
                if (a.sick > 0 && !wrong && !scared && a.dryTime <= 0) a.sick = Mathf.Max(0, a.sick - dt / 120f * t.plantHeal);
                if (a.sick >= 1f) KillFish(f, wrong ? "wrong water" : "stranded without water");
                else if (Mathf.Abs(a.sick - a.sentSick) > 0.05f)
                {
                    a.sentSick = a.sick;
                    S_MoveFish(f, f.c, f.cid, a.pos);
                }
            }
            if (dry > 0 && Time.time - t.strandWarnAt > 20f)
            {
                t.strandWarnAt = Time.time;
                S_Toast(dry + " fish " + (dry == 1 ? "is" : "are") + " flopping on the dry pool floor! Refill fast!", ToastKind.Bad);
            }
        }

        /// <summary>Bad company: it sulks, goes pale and won't sell, but nothing worse ever happens. True while it does.</summary>
        bool Sulks(TankRt t, FishAgent a, float dt)
        {
            if (!t.grumbles.Contains(a.sp.id)) return false;
            if (a.sick < 0.6f) a.sick = Mathf.Min(0.6f, a.sick + dt / 130f * Meta.I.HardyMul);
            return true;
        }

        /// <summary>Once a second: who has a complaint? And every now and then somebody says it out loud.</summary>
        void CompanyTick(TankRt t)
        {
            if (Time.time < t.companyAt) return;
            t.companyAt = Time.time + 1f;
            t.grumbles.Clear();
            Residents(t, vivBuf);
            string say = null;
            foreach (var s in vivBuf)
            {
                if (t.grumbles.Contains(s.id)) continue;
                var k = Grumble(t, s, vivBuf, out var with);
                if (k == Community.Clash.None) continue;
                t.grumbles.Add(s.id);
                if (say == null) say = Community.Say(k, s, with);
            }
            if (say == null)
            {
                t.grumbleSince = Time.time;
                if (t.shop && !worldSeen.Contains(t.id) && Harmony(t)) NewWorld(t);
                return;
            }
            if (Time.time - t.grumbleSince > 6f && Time.time - t.grumbleSaid > 50f)
            {
                t.grumbleSaid = Time.time;
                S_Toast(say, ToastKind.Warn);
            }
        }

        /// <summary>For the first time everybody in a tank of the shop gets along with everybody: a small party.</summary>
        void NewWorld(TankRt t)
        {
            worldSeen.Add(t.id);
            Residents(t, vivBuf);
            int kinds = Community.Kinds(vivBuf, out _, out _);
            S_Stat(Stat.Worlds);
            Meta.I.xp += 50;
            S_Meta();
            S_Fx(7, t.v.LocalToWorld(new Vector3(0, t.v.glassBottom + t.v.spec.size.y * 0.55f, t.v.spec.size.z * 0.2f)), Vector3.up);
            S_Toast("A whole little world: " + kinds + " kinds in one vivarium, and all of them friends! +50 XP, and buyers love it.",
                ToastKind.Good);
        }

        /// <summary>After loading: a tank that was full of friends yesterday is no news.</summary>
        void OldWorlds()
        {
            foreach (var t in tanks.Values) if (t.Viv)
            {
                Residents(t, vivBuf);
                if (Community.Kinds(vivBuf, out bool pool, out bool land) >= Community.Full && pool && land) worldSeen.Add(t.id);
            }
        }

        readonly HashSet<int> worldSeen = new HashSet<int>();
        /// <summary>What a vivarium in balance adds to a tank's looks (buyers).</summary>
        int WorldBeauty(TankRt t) => t.Viv && Harmony(t) ? 16 : 0;

        /// <summary>Somebody new moves in: do the others mind?</summary>
        void CompanyHint(TankRt t, FishSpecies s, ulong from)
        {
            if (!t.Land) return;
            Residents(t, vivBuf);
            var k = Grumble(t, s, vivBuf, out var with);
            if (k == Community.Clash.None && t.Viv) foreach (var o in vivBuf)
                if ((k = Community.Between(o, s)) != Community.Clash.None)
                {
                    with = s;
                    s = o;
                    break;
                }
            if (k != Community.Clash.None) S_Toast(Community.Say(k, s, with), ToastKind.Warn, from);
            t.companyAt = 0;
        }
    }
}

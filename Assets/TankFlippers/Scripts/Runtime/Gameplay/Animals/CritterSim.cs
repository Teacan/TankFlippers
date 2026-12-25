using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What an animal is up to (server only).</summary>
    public class CritterMind
    {
        public enum Do : byte { Think, Walk, Rest, ToDoor, Enter, Inside, Leave, ToWall, Wall, OffWall }
        public Do doing;
        public float wait, stuck, hop, hopWait, side = 1, wave, cool;
        public Vector3 goal;
        public int wall;
        public TerraMap.Cave cave;
        public bool sun, placed;
        /// <summary>Swimmers: 0 = along the surface, 1 = along the bottom of the pool.</summary>
        public float dive;
        /// <summary>Tree snakes: the branch it hangs over (index into the map's perches) and which map that was.</summary>
        public int perch = -1, perchMap;
        /// <summary>After somebody tiny (seconds left), where they are, and when it thinks about lunch again (World.SnackTick).</summary>
        public float hunt, glare = 3f;
        public Vector3 prey;
    }

    /// <summary>How land animals get about (server; every peer draws them from position, heading and `surf`, the surface they cling to).
    /// They walk over the floor and the decoration, climb walls and glass if they can, lie in the sun, hide in caves, run from the net and
    /// come for food.</summary>
    public static class CritterSim
    {
        /// <summary>Surfaces: 0 the ground, 1 the back wall, 2 the left glass, 3 the right glass, 4 the front glass. Normal and "sideways"
        /// of each.</summary>
        static readonly Vector3[] Nrm = { Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back };
        public static Quaternion Rot(FishAgent a) => Rot(a.surf, a.yaw, a.pitch);
        public static Quaternion Rot(int surf, float yaw, float pitch) => surf <= 0 || surf > 4 ? Quaternion.Euler(pitch, yaw, 0)
            : Quaternion.LookRotation(Vector3.up, Nrm[surf]) * Quaternion.Euler(pitch, yaw, 0);

        static bool Sticky(Critter c) =>
            c.climbs && (c.kind == CritKind.Frog || c.kind == CritKind.Snail || c.kind == CritKind.Mantis
                || c.kind == CritKind.Lizard && c.model != "GreenIguana" && c.model != "FrilledDragon");

        /// <summary>Lives folded over a branch and comes down for nobody.</summary>
        static bool Tree(Critter c) => c.model == "EmeraldTreeBoa" || c.model == "GreenTreePython";
        /// <summary>`wet` = 7 tells every peer that it hangs over a branch.</summary>
        public const byte Perched = 7;

        static bool OnPerch(TerraMap map, List<FishAgent> all, FishAgent a, CritterMind m)
        {
            map.Climbers();
            int n = map.perches.Count;
            if (n == 0) { m.perch = -1; return false; }
            if (m.perch < 0 || m.perchMap != map.built)
            {
                float best = 99f;
                int pick = -1;
                for (int i = 0; i < n; i++)
                {
                    bool taken = false;
                    foreach (var o in all) if (o != a && o.mind != null && o.mind.perch == i && o.mind.perchMap == map.built) taken = true;
                    if (taken) continue;
                    float q = m.perch >= 0 ? (map.perches[i].at - a.pos).magnitude : i * 0.1f;
                    if (q < best) { best = q; pick = i; }
                }
                if (pick < 0) { m.perch = -1; return false; }
                m.perch = pick;
                m.perchMap = map.built;
            }
            var (at, yaw) = map.perches[m.perch];
            if ((a.pos - at).sqrMagnitude > 0.0004f) { a.pos = at; a.yaw = yaw + (a.uid % 2) * 180f; }
            a.pitch = 0;
            a.wet = Perched;
            a.speed01 = 0;
            a.vel = Vector3.zero;
            m.doing = CritterMind.Do.Rest;
            m.wait = Mathf.Max(m.wait, 1f);
            return true;
        }

        /// <summary>The highest step it takes in its stride (metres).</summary>
        static float StepUp(Critter c) => c.kind == CritKind.Snake ? 0.08f
            : c.climbs ? 0.7f
            : c.kind == CritKind.Tortoise ? 0.028f
            : c.kind == CritKind.Turtle || c.kind == CritKind.Nessie || c.kind == CritKind.Skipper ? 0.05f
            : c.kind == CritKind.Crab ? 0.09f
            : c.kind == CritKind.Scorpion || c.kind == CritKind.Rex ? 0.05f
            : c.kind == CritKind.Frog ? 0.1f
            : 0.16f;

        static float TopSpeed(FishSpecies s)
        {
            var k = s.critter.kind;
            float v = Mathf.Clamp(s.length * 1.3f, 0.07f, 0.42f) * s.speed;
            return k == CritKind.Tortoise ? v * 0.5f
                : k == CritKind.Turtle || k == CritKind.Nessie ? v * 0.6f
                : k == CritKind.Crab ? v * 1.3f
                : k == CritKind.Snail ? 0.02f
                : k == CritKind.Snake ? Mathf.Clamp(s.length * 0.36f, 0.12f, 0.3f) * s.speed
                : k == CritKind.Frog ? v * 2.2f + 0.1f
                : v;
        }

        public static void Step(World w, TankRt t, List<FishAgent> list, float dt, Vector3? threat, System.Random rng)
        {
            if (t.v == null || list.Count == 0) return;
            if (t.type != Water.Land && t.level > 0.06f)
            {
                foreach (var a in list) if (a.state == FishState.Swim) Paddle(t, a, dt, rng);
                return;
            }
            var map = TerraMap.Of(w, t);
            foreach (var a in list) if (a.state == FishState.Swim) One(t, map, list, a, dt, threat, rng);
        }

        /// <summary>A land animal in a tank full of water: it keeps its head up and looks for the edge.</summary>
        static void Paddle(TankRt t, FishAgent a, float dt, System.Random rng)
        {
            var s = t.v.spec.size;
            a.surf = 0;
            a.retarget -= dt;
            if (a.retarget <= 0)
            {
                a.retarget = 1.5f;
                a.target = new Vector3(((float)rng.NextDouble() - 0.5f) * s.x * 0.8f, 0, ((float)rng.NextDouble() - 0.5f) * s.z * 0.6f);
            }
            var d = a.target - a.pos;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) a.yaw = Mathf.MoveTowardsAngle(a.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 200f);
            a.pos += Quaternion.Euler(0, a.yaw, 0) * Vector3.forward * (0.12f * dt);
            a.pos.x = Mathf.Clamp(a.pos.x, -s.x * 0.45f, s.x * 0.45f);
            a.pos.z = Mathf.Clamp(a.pos.z, -s.z * 0.42f, s.z * 0.42f);
            a.pos.y = Mathf.Max(t.v.BedY(a.pos.x, a.pos.z),
                t.v.WaterTopLocal - 0.02f - a.sp.length * 0.08f + Mathf.Sin(Time.time * 5f + a.uid) * 0.006f);
            a.pitch = -14f;
            a.speed01 = 1f;
            a.puff = 0.6f;
            a.mind = null;
        }

        /// <summary>How deep it can stand in water before it has to swim, and how far its feet hang below the surface when it
        /// does.</summary>
        static float Wade(FishSpecies s) => Mathf.Max(0.006f, s.length * s.critter.Tall * 0.42f);

        static bool Caiman(Critter c) => c.model == "DwarfCaiman" || c.model == "HandbagCaiman";

        static float Sink(FishSpecies s)
        {
            float L = s.length;
            switch (s.critter.kind)
            {
                case CritKind.Nessie: return L * 0.17f;
                case CritKind.Turtle: return L * 0.15f;
                case CritKind.Frog: return L * 0.24f;
                case CritKind.Skipper: return L * 0.15f;
                case CritKind.Lizard:
                    return L * (Caiman(s.critter) ? 0.1f : s.critter.model == "FireBellyNewt" ? 0.09f : 0.085f);
                default: return L * s.critter.Tall * 0.5f;
            }
        }

        /// <summary>How much of its time a swimmer wants to spend in the water, and how deep it likes it.</summary>
        static float Splashy(Critter c)
        {
            switch (c.model)
            {
                case "FireBellyNewt": return 0.8f;
                case "FireBelliedToad": return 0.5f;
                case "Mudskipper": return 0.3f;
                case "WaterDragon": return 0.18f;
                case "DwarfCaiman":
                case "HandbagCaiman": return 0.62f;
                case "LifeguardFrog": return 0.45f;
                case "MuskTurtle": return 0.85f;
                case "LochMess": return 0.9f;
                default: return c.kind == CritKind.Turtle ? 0.6f : c.kind == CritKind.Crab ? 0.35f : 0f;
            }
        }

        static float Dive(Critter c, System.Random rng)
        {
            double d = rng.NextDouble();
            switch (c.model)
            {
                case "FireBellyNewt": return d < 0.25 ? 0 : d < 0.55 ? 0.5f : 1f;
                case "MuskTurtle": return d < 0.2 ? 0 : 1f;
                case "LochMess": return d < 0.72 ? 0 : 0.8f;
                case "DwarfCaiman":
                case "HandbagCaiman": return d < 0.8 ? 0 : 1f;
                default: return c.kind == CritKind.Turtle ? d < 0.5 ? 0 : d < 0.75 ? 0.5f : 1f : 0f;
            }
        }

        /// <summary>The fish in a vivarium's pool: they swim like any others, only the bank is in the way.</summary>
        public static void StepPool(World w, TankRt t, List<FishAgent> fish, float dt, Vector3? threat, bool shallow, System.Random rng)
        {
            if (t.v == null || fish.Count == 0) return;
            var map = TerraMap.Of(w, t);
            var b = t.v.PoolBounds;
            float top = t.v.PoolTopAt(t.level);
            FishSim.Step(fish, b, dt, threat, shallow, rng, FishMap.Of(w, t));
            foreach (var f in fish)
            {
                if (f.state != FishState.Swim) continue;
                float L = f.sp.length, m = 0.006f + L * f.sp.height * 0.5f, need = m * 1.6f + 0.004f;
                bool Ok(Vector3 p) => top - map.Bed(p.x, p.z) > need;
                if (!Ok(f.target))
                {
                    for (int i = 0; i < 8 && !Ok(f.target); i++) f.target = FishSim.RandomIn(b, rng);
                    if (!Ok(f.target)) f.target = t.v.PoolDeep;
                    f.target.y = Mathf.Clamp(f.target.y, map.Bed(f.target.x, f.target.z) + m, top - m);
                }
                if (!Ok(f.pos))
                {
                    // aground: back down the slope
                    const float e = 0.015f;
                    var g = new Vector3(map.Bed(f.pos.x + e, f.pos.z) - map.Bed(f.pos.x - e, f.pos.z), 0,
                        map.Bed(f.pos.x, f.pos.z + e) - map.Bed(f.pos.x, f.pos.z - e));
                    if (g.sqrMagnitude < 1e-7f) { g = f.pos - t.v.PoolDeep; g.y = 0; }
                    g.Normalize();
                    float into = Vector3.Dot(f.vel, g);
                    if (into > 0) f.vel -= g * into * 1.4f;
                    for (int i = 0; i < 6 && !Ok(f.pos); i++) f.pos -= g * (dt * 0.12f);
                    f.retarget = Mathf.Min(f.retarget, 0.4f);
                    if (!Ok(f.pos))
                    {
                        var d = t.v.PoolDeep - f.pos;
                        d.y = 0;
                        f.pos += d.normalized * (dt * 0.25f);
                    }
                }
                // (an angelfish keeps its sails under water)
                float lo = map.Bed(f.pos.x, f.pos.z) + m, hi = top - m * (f.sp.body == Body.Disc ? 2.2f : 0.9f);
                 if (lo > hi) lo = hi;
                if (f.pos.y < lo)
                {
                    f.pos.y = lo;
                    if (f.vel.y < 0) f.vel.y = 0;
                }
                else if (f.pos.y > hi) f.pos.y = hi;
            }
        }

        /// <summary>The highest place its feet can be: the lid is over its head (tank space).</summary>
        static float Roof(TankRt t, FishSpecies s) => Mathf.Max(t.v.baseY + 0.004f, t.v.glassBottom + t.v.spec.size.y - 0.012f
            - (s.critter.kind == CritKind.Snake ? 0.055f : Mathf.Max(0.015f, s.length * s.critter.Tall * 1.08f)));

        static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void One(TankRt t, TerraMap map, List<FishAgent> all, FishAgent a, float dt, Vector3? threat, System.Random rng)
        {
            var sp = a.sp;
            var c = sp.critter;
            var s = t.v.spec.size;
            float L = sp.length;
            bool snake = c.kind == CritKind.Snake, frog = c.kind == CritKind.Frog;
            var m = a.mind;
            if (m == null)
            {
                m = a.mind = new CritterMind { side = rng.NextDouble() < 0.5 ? 1 : -1, wait = Rnd(rng, 0.2f, 2.5f) };
                a.surf = 0;
            }
            float body = snake ? 0.06f : Mathf.Min(L * 0.36f, Mathf.Min(s.x, s.z) * 0.3f), hx = s.x * 0.5f - body, zf = s.z * 0.5f - body,
                zb = -s.z * 0.5f + t.v.backInset * 0.8f + body;
            if (zb > zf) zb = zf = (zb + zf) * 0.5f;
            Vector3 In(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -hx, hx), p.y, Mathf.Clamp(p.z, zb, zf));

            // who can't climb doesn't start on top of a branch, and never gets up on one
            var pool = new PoolSense(t, map);
            float wade = Wade(sp);
            bool swims = c.water == 2, avoid = pool.on && (c.water == 0 || c.water == 3);
            float over = pool.Over(a.pos.x, a.pos.z);
            bool afloat = c.water != 1 && over > wade;
            float line = swims || afloat ? pool.top : -9f;
            float low = c.climbs ? 9f : StepUp(c) * (c.kind == CritKind.Skipper ? 1.3f : 3f);
            float roof = Roof(t, sp);
            float Up(float x, float z) => map.H(x, z) - Mathf.Max(map.Bed(x, z), line);
            if (!c.climbs && !m.placed)
            {
                m.placed = true;
                float Worst(Vector3 p)
                {
                    float u = Up(p.x, p.z), k = L * 0.3f;
                    for (int q = 0; q < 4; q++)
                        u = Mathf.Max(u, Up(p.x + (q == 0 ? k : q == 1 ? -k : 0), p.z + (q == 2 ? k : q == 3 ? -k : 0)));
                    return u;
                }
                if (a.surf == 0 && Worst(a.pos) > low)
                {
                    float best = 99f;
                    Vector3 at = a.pos;
                    for (int ix = 0; ix < 13; ix++) for (int iz = 0; iz < 7; iz++)
                    {
                        var p = new Vector3(Mathf.Lerp(-hx, hx, ix / 12f), a.pos.y, Mathf.Lerp(zb, zf, iz / 6f));
                        float q = Mathf.Max(0, Worst(p) - 0.01f) * 12f + (p - a.pos).magnitude + (Free(all, a, p) ? 0 : 0.6f);
                        if (q < best) { best = q; at = p; }
                    }
                    a.pos = at;
                    a.pos.y = map.H(at.x, at.z);
                }
            }

            // ---------------- the net
            float max = TopSpeed(sp) * (1f - 0.6f * a.weak), fear = 0;
            Vector3 away = Vector3.zero;
            bool bold = sp.behave == Behave.Aggressive || sp.behave == Behave.Biter;
            if (threat.HasValue)
            {
                var d = a.pos - threat.Value;
                float r = (sp.behave == Behave.Skittish ? 0.42f : 0.27f) + Mathf.Min(0.12f, L * 0.3f), dist = d.magnitude;
                if (dist < r)
                {
                    fear = 1f - dist / r;
                    away = d;
                    away.y = a.surf == 0 ? 0 : away.y;
                    if (away.sqrMagnitude < 1e-6f) away = Vector3.right;
                    away.Normalize();
                    a.stress = Mathf.Min(1f, a.stress + dt * fear * 0.6f);
                }
            }
            a.stress = Mathf.Max(0, a.stress - dt * 0.05f);
            a.puff = Mathf.MoveTowards(a.puff, fear > 0.05f ? Mathf.Clamp01(0.5f + fear) : 0, dt * (fear > 0.05f ? 4f : 0.35f));
            if (a.surf == 0 && Tree(c))
            {
                if (OnPerch(map, all, a, m)) return;
                if (a.wet == Perched) a.wet = 0;
            }
            bool shy = c.kind == CritKind.Tortoise || c.kind == CritKind.Snail
                || c.kind == CritKind.Turtle && over < 0.02f
                    && (!pool.on || !pool.Wet(In(a.pos + (pool.deep - a.pos).normalized * 0.12f), wade)); // (pulls everything in and waits)
            if (fear > 0.05f && !shy)
            {
                if (m.doing == CritterMind.Do.Inside || m.doing == CritterMind.Do.Enter)
                {
                    a.speed01 = 0;
                    if (m.doing == CritterMind.Do.Inside) { m.wait = Mathf.Max(m.wait, 2f); return; }
                }
                else
                {
                    m.goal = bold ? threat.Value : a.pos + away * 0.3f;
                    // (splash!)
                    if (pool.on && a.surf == 0 && !bold && (swims || c.water == 3))
                    {
                        var dv = pool.deep - a.pos;
                        dv.y = 0;
                        m.dive = swims ? 1f : 0f;
                        if (over < 0.03f && dv.magnitude > 0.08f && Vector3.Dot(dv.normalized, away) > -0.25f)
                            m.goal = swims ? pool.deep : a.pos + dv * 1.8f;
                    }
                    if (a.surf == 0)
                    {
                        m.goal = In(m.goal);
                        if ((m.goal - a.pos).sqrMagnitude < 0.004f) m.goal = In(a.pos + Quaternion.Euler(0, 80f * m.side, 0) * away * 0.3f);
                        m.doing = CritterMind.Do.Walk;
                    }
                    else if (m.doing != CritterMind.Do.OffWall) m.doing = CritterMind.Do.Wall;
                    m.wait = 0;
                    m.hopWait = Mathf.Min(m.hopWait, 0.08f);
                }
            }
            // ---------------- lunch on two legs
            bool hunts = m.hunt > 0f && fear <= 0.05f && !a.eager;
            m.hunt = Mathf.Max(0f, m.hunt - dt);
            if (hunts)
            {
                a.puff = Mathf.MoveTowards(a.puff, 0.7f, dt * 2f);
                if (a.surf > 0)
                {
                    if (m.doing != CritterMind.Do.OffWall)
                    {
                        m.doing = CritterMind.Do.OffWall;
                        m.goal = Foot(t, pool, a, avoid, wade);
                        m.wait = 0;
                    }
                }
                else if (m.doing == CritterMind.Do.Inside) m.wait = Mathf.Min(m.wait, 0.3f);
                else if (m.doing != CritterMind.Do.Enter && m.doing != CritterMind.Do.Leave)
                {
                    m.doing = CritterMind.Do.Walk;
                    m.wait = 0;
                    m.hopWait = Mathf.Min(m.hopWait, 0.3f);
                    m.goal = In(m.prey);
                    if (avoid) m.goal = pool.Nearest(m.goal, false, 0f, In);
                }
            }
            float pace = shy && fear > 0.05f ? 0
                : fear > 0.05f ? Mathf.Lerp(0.8f, sp.behave == Behave.Skittish ? 1.7f : 1.35f, fear) * Mathf.Lerp(1f, 0.5f, a.stress)
                : hunts ? ((m.prey - a.pos).magnitude < L * 0.42f + 0.1f ? 1.7f : 1.2f) // (the last hop is the fast one)
                : a.eager ? 0.9f
                : sp.behave == Behave.Lazy ? 0.34f
                : 0.5f;
            if (c.kind == CritKind.Chameleon && fear <= 0) pace *= 0.55f + 0.45f * Mathf.Sin(Time.time * 3.1f + a.uid); // (it can't decide)

            // (that was not the plan: out again)
            if (afloat && !swims)
            {
                pace = Mathf.Max(pace, c.water == 3 ? 1.5f : 0.75f);
                if (m.doing != CritterMind.Do.Walk || pool.Wet(m.goal, wade) && fear <= 0.05f)
                {
                    m.doing = CritterMind.Do.Walk;
                    m.wait = 0;
                    m.goal = pool.Nearest(a.pos, false, 0f, In);
                }
            }
            // ---------------- what next
            // (dinner: down from the wall)
            if (a.eager && fear <= 0.05f && a.surf > 0 && m.doing != CritterMind.Do.OffWall)
            {
                m.doing = CritterMind.Do.OffWall;
                m.goal = Foot(t, pool, a, avoid, wade);
                m.wait = 0;
            }
            if (a.eager && fear <= 0.05f && a.surf == 0 && m.doing != CritterMind.Do.Enter && m.doing != CritterMind.Do.Leave
                && m.doing != CritterMind.Do.Inside)
            {
                m.cool -= dt;
                if (m.cool <= 0 || m.doing != CritterMind.Do.Walk)
                {
                    m.cool = Rnd(rng, 0.8f, 2.2f);
                    m.doing = CritterMind.Do.Walk;
                    m.goal = In(t.feedAt + new Vector3(Rnd(rng, -0.1f, 0.1f), 0, Rnd(rng, -0.09f, 0.09f)));
                    var to = m.goal - a.pos;
                    to.y = 0;
                    if (!snake && to.magnitude > L * 0.45f) m.goal -= to.normalized * L * 0.42f;
                    if (avoid) m.goal = pool.Nearest(m.goal, false, 0f, In);
                    else if (swims && pool.on) m.dive = 0;
                    m.wait = 0;
                }
            }
            if (m.doing == CritterMind.Do.Think || m.doing == CritterMind.Do.Rest || m.doing == CritterMind.Do.Inside)
            {
                m.wait -= dt;
                a.speed01 = Mathf.MoveTowards(a.speed01, 0, dt * 4f);
                if (a.eager && m.doing == CritterMind.Do.Inside) m.wait = Mathf.Min(m.wait, 0.6f);
                if (m.wait <= 0)
                {
                    if (m.doing == CritterMind.Do.Inside) { m.doing = CritterMind.Do.Leave; m.goal = m.cave.door; }
                    else Decide(t, map, pool, all, a, m, In, rng);
                }
                if (a.surf == 0)
                {
                    if (m.doing != CritterMind.Do.Inside) Ground(map, pool, a, m, L, snake, dt, 0.4f, low, wade, roof);
                    return;
                }
                if (m.doing != CritterMind.Do.Wall) return;
            }
            // ---------------- on a wall
            if (a.surf > 0) { OnWall(t, map, pool, a, m, L, max * pace, dt, frog, rng, In); return; }
            // ---------------- on the ground
            var g = m.goal - a.pos;
            g.y = 0;
            float left = g.magnitude;
            bool inCave = m.doing == CritterMind.Do.Enter || m.doing == CritterMind.Do.Leave;
            if (left < (inCave ? 0.018f : snake ? 0.05f : 0.03f) || m.stuck > 1.4f)
            {
                m.stuck = 0;
                a.speed01 = Mathf.MoveTowards(a.speed01, 0, dt * 5f);
                switch (m.doing)
                {
                    case CritterMind.Do.ToDoor:
                        if (left < 0.08f)
                        {
                            m.doing = CritterMind.Do.Enter;
                            m.goal = m.cave.inside;
                            return;
                        }
                    break;
                    case CritterMind.Do.Enter:
                        m.doing = CritterMind.Do.Inside;
                        m.wait = Rnd(rng, 7f, 20f);
                        return;
                    case CritterMind.Do.ToWall:
                        if (left < 0.09f)
                        {
                            a.surf = (byte)m.wall;
                            m.doing = CritterMind.Do.Wall;
                            m.goal = WallSpot(t, pool, m.wall, L, rng);
                            a.yaw = 0;
                            a.pitch = 0;
                            a.pos.y += L * 0.3f;
                            Cling(t, a);
                            return;
                        }
                        break;
                }
                m.doing = CritterMind.Do.Rest;
                m.wait = fear > 0 ? 0.1f
                    : a.eager ? Rnd(rng, 0.3f, 0.9f)
                    : m.sun ? Rnd(rng, 9f, 22f)
                    : sp.behave == Behave.Lazy ? Rnd(rng, 5f, 16f)
                    : Rnd(rng, 1.5f, 8f);
                return;
            }
            float want = Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg, speed = max * pace;
            if (snake)
            {
                m.wave += dt * (2.2f + speed * 9f);
                want += Mathf.Sin(m.wave) * 34f * Mathf.Clamp01(left * 8f);
            }
            float ax = a.pos.x + Mathf.Sin(a.yaw * Mathf.Deg2Rad) * L * (snake ? 0.09f : 0.42f),
                az = a.pos.z + Mathf.Cos(a.yaw * Mathf.Deg2Rad) * L * (snake ? 0.09f : 0.42f), ahead = map.H(ax, az),
                here = map.H(a.pos.x, a.pos.z), rise = ahead - (afloat ? Mathf.Max(here, a.pos.y) : Mathf.Min(here, a.pos.y));
            // (wet feet: no)
            bool wall = !inCave && (rise > StepUp(c) + L * 0.05f || !c.climbs && rise > 0.004f && Up(ax, az) > low);
            // (a branch that goes all the way up to the lid: no room up there; who is up there already may come down)
            if (!inCave && ahead > roof && ahead > here - 0.002f) wall = true;
            if (!wall && !inCave && c.water == 0 && !afloat && pool.on && pool.top - ahead > wade) wall = true;
            if (wall) { want += 75f * m.side; m.stuck += dt; }
            else m.stuck = Mathf.Max(0, m.stuck - dt * 0.5f);
            float turn = snake ? 150f
                : c.kind == CritKind.Tortoise || c.kind == CritKind.Chameleon ? 70f
                : c.kind == CritKind.Snail ? 40f
                : 230f;
            if (fear > 0) turn *= 1.7f;
            if (frog && !afloat)
            {
                // leap by leap
                if (m.hop <= 0)
                {
                    a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * 420f);
                    m.hopWait -= dt;
                    a.speed01 = 0;
                    if (m.hopWait <= 0 && Mathf.Abs(Mathf.DeltaAngle(a.yaw, want)) < 20f)
                    {
                        m.hop = 0.32f;
                        m.hopWait = fear > 0 ? 0.08f : Rnd(rng, 0.25f, a.eager ? 0.5f : 1.5f);
                    }
                    Ground(map, pool, a, m, L, false, dt, 0.6f, low, wade, roof);
                    return;
                }
                m.hop -= dt;
                speed = Mathf.Min(max * (fear > 0 ? 1.15f : 0.85f), left / 0.12f);
                a.speed01 = 1f;
            }
            else
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(a.yaw, want));
                a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * turn * Mathf.Clamp(speed / max + 0.5f, 0.6f, 2f));
                speed *= snake ? Mathf.Lerp(1f, 0.55f, off / 180f) : Mathf.Clamp01(Mathf.Cos(off * Mathf.Deg2Rad) + 0.12f);
                speed *= Mathf.Clamp01(left * 9f + 0.25f);
                a.speed01 = Mathf.MoveTowards(a.speed01, Mathf.Clamp01(speed / max), dt * 5f);
            }
            if (afloat && c.kind != CritKind.Nessie) speed *= frog ? 0.6f : c.kind == CritKind.Turtle ? 1.5f : 1f;
            if (rise > 0.02f && !inCave) speed *= 1f / (1f + rise / Mathf.Max(0.04f, L * 0.4f) * 1.6f);
            if (wall) speed *= c.water == 0 && !afloat && pool.on && pool.top - ahead > wade ? 0f
                : !c.climbs && Up(ax, az) > low && Up(a.pos.x, a.pos.z) <= low ? 0f
                : 0.45f; // (too high: turn away on the spot)
            var step = Quaternion.Euler(0, a.yaw, 0) * Vector3.forward * (speed * dt);
            a.pos += step;
            a.vel = step / Mathf.Max(dt, 0.001f);
            // two animals don't stand in each other
            if (!snake && !inCave) foreach (var o in all)
            {
                if (o == a || o.surf != 0 || o.state != FishState.Swim || o.sp.critter == null || o.sp.critter.kind == CritKind.Snake
                    || Mathf.Abs(o.pos.y - a.pos.y) > 0.08f)
                    continue;
                var d = a.pos - o.pos;
                d.y = 0;
                float r = (L + o.sp.length) * 0.22f, q = d.magnitude;
                if (q < r && q > 1e-4f) a.pos += d / q * Mathf.Min(r - q, dt * 0.12f);
            }
            if (!inCave) a.pos = In(a.pos);
            if (inCave)
            {
                float by = map.Bed(a.pos.x, a.pos.z) + 0.002f;
                a.pos.y = Mathf.MoveTowards(a.pos.y, by, dt * 0.5f);
                a.pitch = Mathf.MoveTowards(a.pitch, 0, dt * 90f);
            }
            else Ground(map, pool, a, m, L, snake, dt, 0.35f + speed * 2f, low, wade, roof);
        }

        /// <summary>Puts the feet on the ground: height and slope from what is under the front and the back of the body. What is higher
        /// above the floor than `low` is over its head, not under its feet.</summary>
        static void Ground(TerraMap map, PoolSense pool, FishAgent a, CritterMind mind, float L, bool snake, float dt, float rate,
            float low, float wade, float roof)
        {
            var c = a.sp.critter;
            float r = a.yaw * Mathf.Deg2Rad, k = snake ? 0.05f : L * 0.3f, sn = Mathf.Sin(r) * k, cs = Mathf.Cos(r) * k,
                line = c.water == 2 ? pool.top : -9f;
            float At(float x, float z)
            {
                float h = Mathf.Min(map.H(x, z), roof), bed = map.Bed(x, z);
                return h - Mathf.Max(bed, line) > low ? bed : h;
            }
            // (short legs: the body stays with the feet, not halfway up a root; a mudskipper lies along the ground)
            float f = At(a.pos.x + sn, a.pos.z + cs), b = At(a.pos.x - sn, a.pos.z - cs), m = At(a.pos.x, a.pos.z);
            if (!c.climbs && !snake)
            {
                bool flat = c.kind == CritKind.Skipper;
                float q = k * (flat ? 0.18f : 0.75f), g = flat ? map.Bed(a.pos.x, a.pos.z)
                    : 0, uf = flat ? map.Bed(a.pos.x + sn, a.pos.z + cs) - g : 0, ub = flat ? map.Bed(a.pos.x - sn, a.pos.z - cs) - g : 0;
                f = Mathf.Clamp(f, m + uf - q, m + uf + q);
                b = Mathf.Clamp(b, m + ub - q, m + ub + q);
            }
            float steep = c.climbs || snake ? 58f : 34f, y = Mathf.Max((f + b) * 0.5f, m - 0.004f) + 0.0015f,
                p = Mathf.Clamp(-Mathf.Atan2(f - b, k * 2f) * Mathf.Rad2Deg, -steep, steep);
            if (pool.on && c.water != 1 && pool.top - m > wade)
            {
                // it floats, dives, or (one of them) runs across
                bool run = c.water == 3 && a.speed01 > 0.35f;
                float up = pool.top - (run ? L * 0.012f : Sink(a.sp)) + Mathf.Sin(Time.time * 1.7f + a.uid) * 0.0015f, was = a.pos.y;
                if (c.water == 2) up = Mathf.Lerp(up, y, mind.dive);
                if (up > y)
                {
                    a.pos.y = Mathf.MoveTowards(a.pos.y, up, dt * (run ? 0.8f : Mathf.Abs(up - a.pos.y) > 0.1f ? 0.3f : 0.09f));
                    if (a.pos.y < y) a.pos.y = y;
                    a.wet = (byte)(run ? 6 : a.pos.y > y + 0.008f ? 5 : 0);
                    float vy = (a.pos.y - was) / Mathf.Max(dt, 1e-4f);
                    a.pitch = Mathf.MoveTowards(a.pitch, a.wet == 0 ? p * 0.6f : Mathf.Clamp(-vy * 260f, -32f, 32f), dt * 70f);
                    return;
                }
            }
            a.wet = 0;
            a.pos.y = Mathf.MoveTowards(a.pos.y, y, dt * rate);
            a.pitch = Mathf.MoveTowards(a.pitch, p, dt * 170f);
        }

        // ------------------------------------------------------------------ walls and glass
        static void Cling(TankRt t, FishAgent a)
        {
            a.wet = 0;
            var s = t.v.spec.size;
            const float e = 0.003f;
            switch (a.surf)
            {
                case 1: a.pos.z = t.v.BackZ(a.pos.x, 0.02f, a.pos.y - 0.02f, a.pos.y + 0.02f) + e; break;
                case 2: a.pos.x = -s.x * 0.5f + e; break;
                case 3: a.pos.x = s.x * 0.5f - e; break;
                case 4: a.pos.z = s.z * 0.5f - e; break;
            }
        }

        /// <summary>Where on its wall it can get down: straight below, or the nearest place with dry feet.</summary>
        static Vector3 Foot(TankRt t, PoolSense pool, FishAgent a, bool avoid, float wade)
        {
            var g = a.pos;
            g.y = t.v.baseY - 0.05f;
            if (!avoid) return g;
            var s = t.v.spec.size;
            bool across = a.surf == 1 || a.surf == 4;
            float best = 99f;
            var at = g;
            float L = a.sp.length * 0.4f;
            var n = Nrm[a.surf];
            for (int i = 0; i <= 16; i++)
            {
                var p = g;
                if (across) p.x = Mathf.Lerp(-s.x * 0.44f, s.x * 0.44f, i / 16f);
                else p.z = Mathf.Lerp(-s.z * 0.4f, s.z * 0.4f, i / 16f);
                var q = p + n * L;
                if (pool.Wet(q, wade)) continue;
                float d = (p - a.pos).sqrMagnitude;
                if (d < best) { best = d; at = p; }
            }
            return at;
        }

        static Vector3 WallSpot(TankRt t, PoolSense pool, int w, float L, System.Random rng)
        {
            var s = t.v.spec.size;
            float m = Mathf.Min(L * 0.5f, s.x * 0.25f), mz = Mathf.Min(L * 0.5f, s.z * 0.25f),
                y0 = Mathf.Max(t.v.baseY, pool.top) + L * 0.5f + 0.03f,
                y1 = Mathf.Max(y0 + 0.01f, t.v.glassBottom + s.y * 0.94f - L * 0.5f);
            float y = Rnd(rng, y0, y1), x = Rnd(rng, -s.x * 0.5f + m, s.x * 0.5f - m),
                z = Rnd(rng, -s.z * 0.5f + t.v.backInset + mz, s.z * 0.5f - mz);
            return w == 1 ? new Vector3(x, y, -s.z * 0.5f)
                : w == 4 ? new Vector3(x, y, s.z * 0.5f)
                : new Vector3(w == 2 ? -s.x * 0.5f : s.x * 0.5f, y, z);
        }

        static void OnWall(TankRt t, TerraMap map, PoolSense pool, FishAgent a, CritterMind m, float L, float speed, float dt, bool frog,
            System.Random rng, System.Func<Vector3, Vector3> In)
        {
            var n = Nrm[a.surf];
            var side = Vector3.Cross(n, Vector3.up);
            var g = m.goal - a.pos;
            float gx = Vector3.Dot(g, side), gy = g.y, left = Mathf.Sqrt(gx * gx + gy * gy),
                low = Mathf.Max(map.Bed(a.pos.x, a.pos.z), pool.top) + L * 0.32f,
                hi = t.v.glassBottom + t.v.spec.size.y * 0.96f - L * 0.42f;
            if (left < 0.02f || m.doing == CritterMind.Do.OffWall && a.pos.y <= low + 0.004f && Mathf.Abs(gx) < 0.03f)
            {
                a.speed01 = 0;
                if (m.doing == CritterMind.Do.OffWall)
                {
                    a.surf = 0;
                    a.pos += n * (L * 0.36f);
                    a.pos = In(a.pos);
                    a.pos.y = map.H(a.pos.x, a.pos.z);
                    a.yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
                    a.pitch = 0;
                    m.doing = CritterMind.Do.Think;
                    m.wait = 0.4f;
                    return;
                }
                m.doing = CritterMind.Do.Rest;
                m.wait = Rnd(rng, 3f, 14f);
                return;
            }
            float want = Mathf.Atan2(gx, gy) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(a.yaw, want));
            a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * (frog ? 400f : 190f));
            if (frog)
            {
                if (m.hop <= 0)
                {
                    m.hopWait -= dt;
                    a.speed01 = 0;
                    if (m.hopWait <= 0 && off < 20f) { m.hop = 0.32f; m.hopWait = Rnd(rng, 0.4f, 1.6f); }
                    return;
                }
                m.hop -= dt;
                speed = Mathf.Min(0.32f, left / 0.1f);
                a.speed01 = 1f;
            }
            else
            {
                speed *= Mathf.Clamp01(Mathf.Cos(off * Mathf.Deg2Rad) + 0.1f) * Mathf.Clamp01(left * 10f + 0.3f);
                a.speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, TopSpeed(a.sp)));
            }
            float r = a.yaw * Mathf.Deg2Rad;
            a.pos += (side * Mathf.Sin(r) + Vector3.up * Mathf.Cos(r)) * (speed * dt);
            a.pos.y = Mathf.Clamp(a.pos.y, low, Mathf.Max(low, hi));
            a.pitch = Mathf.MoveTowards(a.pitch, 0, dt * 90f);
            var s = t.v.spec.size;
            if (a.surf == 1 || a.surf == 4) a.pos.x = Mathf.Clamp(a.pos.x, -s.x * 0.5f + L * 0.2f, s.x * 0.5f - L * 0.2f);
            else a.pos.z = Mathf.Clamp(a.pos.z, -s.z * 0.5f + t.v.backInset + L * 0.2f, s.z * 0.5f - L * 0.2f);
            Cling(t, a);
        }

        // ------------------------------------------------------------------ choices
        static void Decide(TankRt t, TerraMap map, PoolSense pool, List<FishAgent> all, FishAgent a, CritterMind m,
            System.Func<Vector3, Vector3> In, System.Random rng)
        {
            var c = a.sp.critter;
            float L = a.sp.length, wade = Wade(a.sp);
            bool avoid = pool.on && (c.water == 0 || c.water == 3), dry = pool.on && c.water == 0;
            var s = t.v.spec.size;
            m.sun = false;
            m.dive = pool.on && c.water == 2 ? Dive(c, rng) : 0;
            m.side = rng.NextDouble() < 0.5 ? 1 : -1;
            double dice = rng.NextDouble();
            if (a.surf > 0)
            {
                if (dice < 0.42 || a.eager)
                {
                    m.doing = CritterMind.Do.OffWall;
                    m.goal = Foot(t, pool, a, avoid, wade);
                }
                else { m.doing = CritterMind.Do.Wall; m.goal = WallSpot(t, pool, a.surf, L, rng); }
                return;
            }
            // under the lamp
            if (c.bask > 0 && map.lamp && dice < 0.34)
            {
                var p = In(new Vector3(map.warm.x + Rnd(rng, -0.08f, 0.08f), 0, map.warm.y + Rnd(rng, -0.05f, 0.07f)));
                if (Free(all, a, p) && !(pool.on && pool.Wet(p, 0.004f)) && !(dry && !pool.DryWay(a.pos, p, wade)))
                {
                    m.goal = p;
                    m.doing = CritterMind.Do.Walk;
                    m.sun = true;
                    m.dive = 0;
                    return;
                }
            }
            // into a cave
            if (map.caves.Count > 0 && dice > (c.night ? 0.62 : 0.84))
            {
                var v = map.caves[rng.Next(map.caves.Count)];
                bool taken = false;
                foreach (var o in all)
                    if (o != a && o.mind != null && (o.mind.doing == CritterMind.Do.Inside || o.mind.doing == CritterMind.Do.Enter)
                        && (o.mind.cave.inside - v.inside).sqrMagnitude < 0.01f)
                        taken = true;
                if (!taken && !(pool.on && (pool.Wet(v.door, wade) || dry && !pool.DryWay(a.pos, v.door, wade)))
                    && L < v.size * 2.1f + (c.kind == CritKind.Snake ? 0.6f : 0f))
                {
                    m.cave = v;
                    m.goal = v.door;
                    m.doing = CritterMind.Do.ToDoor;
                    return;
                }
            }
            // up a wall
            if (Sticky(c) && t.v.spec.shape == 0 && dice > 0.3 && s.y > L * 1.5f)
            {
                int w = 1 + rng.Next(4);
                if (rng.NextDouble() < 0.4) w = 1;
                var p = a.pos;
                if (w == 2) p.x = -s.x * 0.5f;
                else if (w == 3) p.x = s.x * 0.5f;
                else if (w == 4) p.z = s.z * 0.5f;
                else p.z = -s.z * 0.5f;
                if (w == 1 || w == 4) p.x = Rnd(rng, -s.x * 0.35f, s.x * 0.35f);
                else p.z = Rnd(rng, -s.z * 0.2f, s.z * 0.3f);
                m.wall = w;
                m.goal = In(p);
                if (map.H(m.goal.x, m.goal.z) - map.Bed(m.goal.x, m.goal.z) < 0.12f
                    && !(pool.on && (pool.Wet(m.goal, wade) || dry && !pool.DryWay(a.pos, m.goal, wade))))
                {
                    m.doing = CritterMind.Do.ToWall;
                    return;
                }
            }
            // somewhere else: climbers like it high up
            Vector3 best = a.pos;
            float score = -99f;
            int n = pool.on ? 16 : c.climbs ? 9 : 4;
            bool bathe = pool.on && rng.NextDouble() < Splashy(c),
                shore = pool.on && (c.kind == CritKind.Skipper || c.kind == CritKind.Crab) && !bathe;
            for (int i = 0; i < n; i++)
            {
                var p = In(new Vector3(Rnd(rng, -0.5f, 0.5f) * s.x, 0, Rnd(rng, -0.5f, 0.5f) * s.z));
                if (map.H(p.x, p.z) > Roof(t, a.sp)) continue;
                float up = map.H(p.x, p.z) - Mathf.Max(map.Bed(p.x, p.z), pool.on ? pool.top : -9f),
                    q = (float)rng.NextDouble() * 0.5f + (c.climbs ? Mathf.Min(up, 0.4f) * 3f : up > 0.1f ? -0.4f : 0f)
                        + Mathf.Min(0.4f, (p - a.pos).magnitude);
                if (!Free(all, a, p)) q -= 2f;
                if (p.z > 0) q += 0.1f;
                if (pool.on)
                {
                    float o = pool.top - map.H(p.x, p.z);
                    bool wet = o > (c.water == 2 ? wade : 0.004f);
                    if (wet != bathe) q -= avoid ? 9f : 1.6f;
                    else if (bathe) q += Mathf.Min(0.25f, o * 2f);
                    if (dry && !wet && !pool.DryWay(a.pos, p, wade)) q -= 6f;
                    // (the mud flat; the log)
                    if (shore) q -= Mathf.Min(0.6f, Mathf.Abs(o + 0.008f) * 9f);
                    if (c.kind == CritKind.Turtle && !bathe && !map.lamp && up > 0.01f) q += 0.5f;
                }
                if (q > score) { score = q; best = p; }
            }
            // (nowhere to go: stay)
            if (score < -4f)
            {
                m.doing = CritterMind.Do.Rest;
                m.wait = Rnd(rng, 1f, 4f);
                return;
            }
            m.goal = best;
            m.doing = CritterMind.Do.Walk;
        }

        static bool Free(List<FishAgent> all, FishAgent a, Vector3 p)
        {
            foreach (var o in all)
            {
                if (o == a) continue;
                var d = (o.mind != null && o.mind.doing != CritterMind.Do.Rest ? o.mind.goal : o.pos) - p;
                d.y = 0;
                if (d.magnitude < (a.sp.length + o.sp.length) * 0.3f) return false;
            }
            return true;
        }
    }
}

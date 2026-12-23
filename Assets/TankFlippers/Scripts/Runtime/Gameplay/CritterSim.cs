using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What an animal is up to (server only).</summary>
    public class CritterMind
    {
        public enum Do : byte { Think, Walk, Rest, ToDoor, Enter, Inside, Leave, ToWall, Wall, OffWall }
        public Do doing; public float wait, stuck, hop, hopWait, side = 1, wave, cool; public Vector3 goal; public int wall; public TerraMap.Cave cave; public bool sun, placed; public float y0;
    }

    /// <summary>The ground inside an enclosure as the animals feel it: the floor and the tops of everything that stands on it (rasterized from the
    /// real models), the caves with their doors, and the warm spot under the lamp. Rebuilt when the decoration changes.</summary>
    public sealed class TerraMap
    {
        public struct Cave { public Vector3 door, inside; public float size; }
        const float Cell = 0.014f;
        TankRt t; int nx, nz, key = -1; float next, sx, sz; float[] top; bool[] plant;
        public readonly List<Cave> caves = new List<Cave>(); public bool lamp; public Vector2 warm;

        public static TerraMap Of(World w, TankRt t) { if (t.map == null) t.map = new TerraMap { t = t }; if (Time.time >= t.map.next) { t.map.next = Time.time + 0.6f; t.map.Refresh(w); } return t.map; }

        void Refresh(World w)
        {
            int h = 17; void Mix(int v) { unchecked { h = h * 31 + v; } }
            Mix(Mathf.RoundToInt(t.v.GravelOut * 12f)); Mix(t.v.spec.background); lamp = false; var list = new List<PropRt>();
            foreach (var p in t.local != null ? (IEnumerable<PropRt>)t.local : w.props.Values)
            {
                if (p.tank != t.id || p.v == null) continue;
                if (p.slot >= 0) { if (p.slot == (int)EquipType.Heater && !p.broken) { lamp = true; var lp = t.v.slots[p.slot].localPosition; warm = new Vector2(lp.x, lp.z); } continue; }
                if (p.def.model == PM.TDroppings || p.def.model == PM.TShedSkin || PropView.IsPlant(p.def.model)) continue;
                list.Add(p); Mix(p.id); var q = t.v.WorldToLocal(p.T.position); Mix(Mathf.RoundToInt(q.x * 200)); Mix(Mathf.RoundToInt(q.y * 200)); Mix(Mathf.RoundToInt(q.z * 200)); Mix(Mathf.RoundToInt(p.T.eulerAngles.y));
            }
            if (h == key) return; key = h; Build(list);
        }

        void Build(List<PropRt> list)
        {
            var s = t.v.spec.size; sx = s.x; sz = s.z; nx = Mathf.Clamp(Mathf.CeilToInt(sx / Cell), 12, 220) + 1; nz = Mathf.Clamp(Mathf.CeilToInt(sz / Cell), 10, 140) + 1; top = new float[nx * nz]; caves.Clear();
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) top[j * nx + i] = t.v.BedY(X(i), Z(j));
            var inv = t.v.transform.worldToLocalMatrix;
            foreach (var p in list)
            {
                if (p.v.mf == null || p.v.mf.sharedMesh == null || !p.v.mf.sharedMesh.isReadable) continue;
                var me = p.v.hull != null ? p.v.hull.sharedMesh : p.v.mf.sharedMesh; // (what you can walk on of an aquascape: its hull, not every leaf)
                var m = inv * p.v.mf.transform.localToWorldMatrix; var v = me.vertices; var tr = me.triangles; for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                for (int i = 0; i < tr.Length; i += 3) Tri(v[tr[i]], v[tr[i + 1]], v[tr[i + 2]]);
                AddCaves(p, inv * p.T.localToWorldMatrix);
            }
        }
        float X(int i) => (i / (float)(nx - 1) - 0.5f) * sx;
        float Z(int j) => (j / (float)(nz - 1) - 0.5f) * sz;

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            float fx = (nx - 1) / sx, fz = (nz - 1) / sz; Vector2 A = new Vector2((a.x / sx + 0.5f) * (nx - 1), (a.z / sz + 0.5f) * (nz - 1)), B = new Vector2((b.x / sx + 0.5f) * (nx - 1), (b.z / sz + 0.5f) * (nz - 1)), C = new Vector2((c.x / sx + 0.5f) * (nx - 1), (c.z / sz + 0.5f) * (nz - 1));
            Dot(A, a.y); Dot(B, b.y); Dot(C, c.y);
            int i0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x)))), i1 = Mathf.Min(nx - 1, Mathf.FloorToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x)))), j0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y)))), j1 = Mathf.Min(nz - 1, Mathf.FloorToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));
            float d = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y); if (Mathf.Abs(d) < 1e-6f) return;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float u = ((B.y - C.y) * (i - C.x) + (C.x - B.x) * (j - C.y)) / d, v = ((C.y - A.y) * (i - C.x) + (A.x - C.x) * (j - C.y)) / d, w = 1 - u - v; if (u < -0.001f || v < -0.001f || w < -0.001f) continue; Put(i, j, u * a.y + v * b.y + w * c.y); }
        }
        void Dot(Vector2 p, float y) { int i = Mathf.RoundToInt(p.x), j = Mathf.RoundToInt(p.y); if (i >= 0 && j >= 0 && i < nx && j < nz) Put(i, j, y); }
        void Put(int i, int j, float y) { int k = j * nx + i; if (y > top[k]) top[k] = y; }

        /// <summary>The surface under (x, z), tank space.</summary>
        public float H(float x, float z)
        {
            float u = Mathf.Clamp((x / sx + 0.5f) * (nx - 1), 0, nx - 1.001f), v = Mathf.Clamp((z / sz + 0.5f) * (nz - 1), 0, nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * nx + i;
            return Mathf.Lerp(Mathf.Lerp(top[k], top[k + 1], u), Mathf.Lerp(top[k + nx], top[k + nx + 1], u), v);
        }

        void AddCaves(PropRt p, Matrix4x4 m)
        {
            var b = p.v.mf.sharedMesh.bounds; float bed(Vector3 q) => t.v.BedY(q.x, q.z);
            void Door(Vector3 dir, float half) { var o = m.MultiplyPoint3x4(new Vector3(b.center.x, 0, b.center.z)); var d = m.MultiplyVector(dir); d.y = 0; d.Normalize(); var c = new Cave { door = o + d * (half + 0.07f), inside = o - d * 0.01f, size = half * 2f }; c.door.y = bed(c.door); c.inside.y = bed(c.inside); if (Mathf.Abs(c.door.x) < sx * 0.5f - 0.03f && Mathf.Abs(c.door.z) < sz * 0.5f - 0.03f) caves.Add(c); }
            switch (p.def.model)
            {
                case PM.TCorkTunnel: Door(Vector3.right, b.extents.x); Door(Vector3.left, b.extents.x); break;
                case PM.TSlateCave: case PM.TCoconutHide: case PM.TJungleRuin: case PM.TTermiteMound: case PM.TTent: case PM.TPyramid: Door(Vector3.forward, b.extents.z); break;
                case PM.TLeafPile: Door(Vector3.forward, b.extents.z * 0.8f); Door(Vector3.back, b.extents.z * 0.8f); break;
            }
        }
    }

    /// <summary>How land animals get about (server; every peer draws them from position, heading and `surf`, the surface they cling to). They walk over
    /// the floor and the decoration, climb walls and glass if they can, lie in the sun, hide in caves, run from the net and come for food.</summary>
    public static class CritterSim
    {
        /// <summary>Surfaces: 0 the ground, 1 the back wall, 2 the left glass, 3 the right glass, 4 the front glass. Normal and "sideways" of each.</summary>
        static readonly Vector3[] Nrm = { Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back };
        public static Quaternion Rot(FishAgent a) => Rot(a.surf, a.yaw, a.pitch);
        public static Quaternion Rot(int surf, float yaw, float pitch) => surf <= 0 || surf > 4 ? Quaternion.Euler(pitch, yaw, 0) : Quaternion.LookRotation(Vector3.up, Nrm[surf]) * Quaternion.Euler(pitch, yaw, 0);

        static bool Sticky(Critter c) => c.climbs && (c.kind == CritKind.Frog || c.kind == CritKind.Snail || c.kind == CritKind.Mantis || c.kind == CritKind.Lizard && c.model != "GreenIguana" && c.model != "FrilledDragon");
        /// <summary>The highest step it takes in its stride (metres).</summary>
        static float StepUp(Critter c) => c.climbs ? 0.7f : c.kind == CritKind.Tortoise ? 0.028f : c.kind == CritKind.Scorpion || c.kind == CritKind.Rex ? 0.05f : c.kind == CritKind.Frog ? 0.1f : 0.16f;
        static float TopSpeed(FishSpecies s) { var k = s.critter.kind; float v = Mathf.Clamp(s.length * 1.3f, 0.07f, 0.42f) * s.speed; return k == CritKind.Tortoise ? v * 0.5f : k == CritKind.Snail ? 0.02f : k == CritKind.Snake ? Mathf.Clamp(s.length * 0.36f, 0.12f, 0.3f) * s.speed : k == CritKind.Frog ? v * 2.2f + 0.1f : v; }

        public static void Step(World w, TankRt t, List<FishAgent> list, float dt, Vector3? threat, System.Random rng)
        {
            if (t.v == null || list.Count == 0) return;
            if (t.type != Water.Land && t.level > 0.06f) { foreach (var a in list) if (a.state == FishState.Swim) Paddle(t, a, dt, rng); return; }
            var map = TerraMap.Of(w, t); foreach (var a in list) if (a.state == FishState.Swim) One(t, map, list, a, dt, threat, rng);
        }

        /// <summary>A land animal in a tank full of water: it keeps its head up and looks for the edge.</summary>
        static void Paddle(TankRt t, FishAgent a, float dt, System.Random rng)
        {
            var s = t.v.spec.size; a.surf = 0; a.retarget -= dt; if (a.retarget <= 0) { a.retarget = 1.5f; a.target = new Vector3(((float)rng.NextDouble() - 0.5f) * s.x * 0.8f, 0, ((float)rng.NextDouble() - 0.5f) * s.z * 0.6f); }
            var d = a.target - a.pos; d.y = 0; if (d.sqrMagnitude > 1e-4f) a.yaw = Mathf.MoveTowardsAngle(a.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 200f);
            a.pos += Quaternion.Euler(0, a.yaw, 0) * Vector3.forward * (0.12f * dt); a.pos.x = Mathf.Clamp(a.pos.x, -s.x * 0.45f, s.x * 0.45f); a.pos.z = Mathf.Clamp(a.pos.z, -s.z * 0.42f, s.z * 0.42f);
            a.pos.y = Mathf.Max(t.v.BedY(a.pos.x, a.pos.z), t.v.WaterTopLocal - 0.02f - a.sp.length * 0.08f + Mathf.Sin(Time.time * 5f + a.uid) * 0.006f); a.pitch = -14f; a.speed01 = 1f; a.puff = 0.6f; a.mind = null;
        }

        static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void One(TankRt t, TerraMap map, List<FishAgent> all, FishAgent a, float dt, Vector3? threat, System.Random rng)
        {
            var sp = a.sp; var c = sp.critter; var s = t.v.spec.size; float L = sp.length; bool snake = c.kind == CritKind.Snake, frog = c.kind == CritKind.Frog;
            var m = a.mind; if (m == null) { m = a.mind = new CritterMind { side = rng.NextDouble() < 0.5 ? 1 : -1, wait = Rnd(rng, 0.2f, 2.5f) }; a.surf = 0; }
            float body = snake ? 0.06f : Mathf.Min(L * 0.36f, Mathf.Min(s.x, s.z) * 0.3f), hx = s.x * 0.5f - body, zf = s.z * 0.5f - body, zb = -s.z * 0.5f + t.v.backInset * 0.8f + body; if (zb > zf) zb = zf = (zb + zf) * 0.5f;
            Vector3 In(Vector3 p) => new Vector3(Mathf.Clamp(p.x, -hx, hx), p.y, Mathf.Clamp(p.z, zb, zf));

            // who can't climb doesn't start on top of a branch, and never gets up on one
            float low = c.climbs ? 9f : StepUp(c) * 3f; float Up(float x, float z) => map.H(x, z) - t.v.BedY(x, z);
            if (!c.climbs && !m.placed)
            {
                m.placed = true; float Worst(Vector3 p) { float u = Up(p.x, p.z), k = L * 0.3f; for (int q = 0; q < 4; q++) u = Mathf.Max(u, Up(p.x + (q == 0 ? k : q == 1 ? -k : 0), p.z + (q == 2 ? k : q == 3 ? -k : 0))); return u; }
                if (a.surf == 0 && Worst(a.pos) > low)
                {
                    float best = 99f; Vector3 at = a.pos;
                    for (int ix = 0; ix < 13; ix++) for (int iz = 0; iz < 7; iz++) { var p = new Vector3(Mathf.Lerp(-hx, hx, ix / 12f), a.pos.y, Mathf.Lerp(zb, zf, iz / 6f)); float q = Mathf.Max(0, Worst(p) - 0.01f) * 12f + (p - a.pos).magnitude + (Free(all, a, p) ? 0 : 0.6f); if (q < best) { best = q; at = p; } }
                    a.pos = at; a.pos.y = map.H(at.x, at.z);
                }
            }

            // ---------------- the net
            float max = TopSpeed(sp), fear = 0; Vector3 away = Vector3.zero; bool bold = sp.behave == Behave.Aggressive || sp.behave == Behave.Biter;
            if (threat.HasValue)
            {
                var d = a.pos - threat.Value; float r = (sp.behave == Behave.Skittish ? 0.42f : 0.27f) + Mathf.Min(0.12f, L * 0.3f), dist = d.magnitude;
                if (dist < r) { fear = 1f - dist / r; away = d; away.y = a.surf == 0 ? 0 : away.y; if (away.sqrMagnitude < 1e-6f) away = Vector3.right; away.Normalize(); a.stress = Mathf.Min(1f, a.stress + dt * fear * 0.6f); }
            }
            a.stress = Mathf.Max(0, a.stress - dt * 0.05f); a.puff = Mathf.MoveTowards(a.puff, fear > 0.05f ? Mathf.Clamp01(0.5f + fear) : 0, dt * (fear > 0.05f ? 4f : 0.35f));
            bool shy = c.kind == CritKind.Tortoise || c.kind == CritKind.Snail; // (pulls everything in and waits)
            if (fear > 0.05f && !shy)
            {
                if (m.doing == CritterMind.Do.Inside || m.doing == CritterMind.Do.Enter) { a.speed01 = 0; if (m.doing == CritterMind.Do.Inside) { m.wait = Mathf.Max(m.wait, 2f); return; } }
                else { m.goal = bold ? threat.Value : a.pos + away * 0.3f; if (a.surf == 0) { m.goal = In(m.goal); if ((m.goal - a.pos).sqrMagnitude < 0.004f) m.goal = In(a.pos + Quaternion.Euler(0, 80f * m.side, 0) * away * 0.3f); m.doing = CritterMind.Do.Walk; } else if (m.doing != CritterMind.Do.OffWall) m.doing = CritterMind.Do.Wall; m.wait = 0; m.hopWait = Mathf.Min(m.hopWait, 0.08f); }
            }
            float pace = shy && fear > 0.05f ? 0 : fear > 0.05f ? Mathf.Lerp(0.8f, sp.behave == Behave.Skittish ? 1.7f : 1.35f, fear) * Mathf.Lerp(1f, 0.5f, a.stress) : a.eager ? 0.9f : sp.behave == Behave.Lazy ? 0.34f : 0.5f;
            if (c.kind == CritKind.Chameleon && fear <= 0) pace *= 0.55f + 0.45f * Mathf.Sin(Time.time * 3.1f + a.uid); // (it can't decide)

            // ---------------- what next
            if (a.eager && fear <= 0.05f && a.surf > 0 && m.doing != CritterMind.Do.OffWall) { m.doing = CritterMind.Do.OffWall; m.goal = a.pos; m.goal.y = t.v.baseY - 0.05f; m.wait = 0; } // (dinner: down from the wall)
            if (a.eager && fear <= 0.05f && a.surf == 0 && m.doing != CritterMind.Do.Enter && m.doing != CritterMind.Do.Leave && m.doing != CritterMind.Do.Inside)
            {
                m.cool -= dt; if (m.cool <= 0 || m.doing != CritterMind.Do.Walk) { m.cool = Rnd(rng, 0.8f, 2.2f); m.doing = CritterMind.Do.Walk; m.goal = In(t.feedAt + new Vector3(Rnd(rng, -0.1f, 0.1f), 0, Rnd(rng, -0.09f, 0.09f))); var to = m.goal - a.pos; to.y = 0; if (!snake && to.magnitude > L * 0.45f) m.goal -= to.normalized * L * 0.42f; m.wait = 0; }
            }
            if (m.doing == CritterMind.Do.Think || m.doing == CritterMind.Do.Rest || m.doing == CritterMind.Do.Inside)
            {
                m.wait -= dt; a.speed01 = Mathf.MoveTowards(a.speed01, 0, dt * 4f);
                if (a.eager && m.doing == CritterMind.Do.Inside) m.wait = Mathf.Min(m.wait, 0.6f);
                if (m.wait <= 0) { if (m.doing == CritterMind.Do.Inside) { m.doing = CritterMind.Do.Leave; m.goal = m.cave.door; } else Decide(t, map, all, a, m, In, rng); }
                if (a.surf == 0) { if (m.doing != CritterMind.Do.Inside) Ground(t, map, a, L, snake, dt, 0.4f, low); return; }
                if (m.doing != CritterMind.Do.Wall) return;
            }
            // ---------------- on a wall
            if (a.surf > 0) { OnWall(t, map, a, m, L, max * pace, dt, frog, rng, In); return; }
            // ---------------- on the ground
            var g = m.goal - a.pos; g.y = 0; float left = g.magnitude; bool inCave = m.doing == CritterMind.Do.Enter || m.doing == CritterMind.Do.Leave;
            if (left < (inCave ? 0.018f : snake ? 0.05f : 0.03f) || m.stuck > 1.4f)
            {
                m.stuck = 0; a.speed01 = Mathf.MoveTowards(a.speed01, 0, dt * 5f);
                switch (m.doing)
                {
                    case CritterMind.Do.ToDoor: if (left < 0.08f) { m.doing = CritterMind.Do.Enter; m.goal = m.cave.inside; m.y0 = a.pos.y; return; } break;
                    case CritterMind.Do.Enter: m.doing = CritterMind.Do.Inside; m.wait = Rnd(rng, 7f, 20f); return;
                    case CritterMind.Do.ToWall: if (left < 0.09f) { a.surf = (byte)m.wall; m.doing = CritterMind.Do.Wall; m.goal = WallSpot(t, a, m.wall, L, rng); a.yaw = 0; a.pitch = 0; a.pos.y += L * 0.3f; Cling(t, a); return; } break;
                }
                m.doing = CritterMind.Do.Rest; m.wait = fear > 0 ? 0.1f : a.eager ? Rnd(rng, 0.3f, 0.9f) : m.sun ? Rnd(rng, 9f, 22f) : sp.behave == Behave.Lazy ? Rnd(rng, 5f, 16f) : Rnd(rng, 1.5f, 8f); return;
            }
            float want = Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg, speed = max * pace;
            if (snake) { m.wave += dt * (2.2f + speed * 9f); want += Mathf.Sin(m.wave) * 34f * Mathf.Clamp01(left * 8f); }
            float ax = a.pos.x + Mathf.Sin(a.yaw * Mathf.Deg2Rad) * L * (snake ? 0.09f : 0.42f), az = a.pos.z + Mathf.Cos(a.yaw * Mathf.Deg2Rad) * L * (snake ? 0.09f : 0.42f), ahead = map.H(ax, az), here = map.H(a.pos.x, a.pos.z), rise = ahead - Mathf.Min(here, a.pos.y);
            bool wall = !inCave && (rise > StepUp(c) + L * 0.05f || !c.climbs && rise > 0.004f && Up(ax, az) > low); if (wall) { want += 75f * m.side; m.stuck += dt; } else m.stuck = Mathf.Max(0, m.stuck - dt * 0.5f);
            float turn = snake ? 150f : c.kind == CritKind.Tortoise || c.kind == CritKind.Chameleon ? 70f : c.kind == CritKind.Snail ? 40f : 230f; if (fear > 0) turn *= 1.7f;
            if (frog)
            {
                // leap by leap
                if (m.hop <= 0)
                {
                    a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * 420f); m.hopWait -= dt; a.speed01 = 0;
                    if (m.hopWait <= 0 && Mathf.Abs(Mathf.DeltaAngle(a.yaw, want)) < 20f) { m.hop = 0.32f; m.hopWait = fear > 0 ? 0.08f : Rnd(rng, 0.25f, a.eager ? 0.5f : 1.5f); }
                    Ground(t, map, a, L, false, dt, 0.6f, low); return;
                }
                m.hop -= dt; speed = Mathf.Min(max * (fear > 0 ? 1.15f : 0.85f), left / 0.12f); a.speed01 = 1f;
            }
            else { float off = Mathf.Abs(Mathf.DeltaAngle(a.yaw, want)); a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * turn * Mathf.Clamp(speed / max + 0.5f, 0.6f, 2f)); speed *= snake ? Mathf.Lerp(1f, 0.55f, off / 180f) : Mathf.Clamp01(Mathf.Cos(off * Mathf.Deg2Rad) + 0.12f); speed *= Mathf.Clamp01(left * 9f + 0.25f); a.speed01 = Mathf.MoveTowards(a.speed01, Mathf.Clamp01(speed / max), dt * 5f); }
            if (rise > 0.02f && !inCave) speed *= 1f / (1f + rise / Mathf.Max(0.04f, L * 0.4f) * 1.6f);
            if (wall) speed *= !c.climbs && Up(ax, az) > low && Up(a.pos.x, a.pos.z) <= low ? 0f : 0.45f; // (too high: turn away on the spot)
            var step = Quaternion.Euler(0, a.yaw, 0) * Vector3.forward * (speed * dt); a.pos += step; a.vel = step / Mathf.Max(dt, 0.001f);
            // two animals don't stand in each other
            if (!snake && !inCave) foreach (var o in all) { if (o == a || o.surf != 0 || o.state != FishState.Swim || o.sp.critter == null || o.sp.critter.kind == CritKind.Snake) continue; var d = a.pos - o.pos; d.y = 0; float r = (L + o.sp.length) * 0.22f, q = d.magnitude; if (q < r && q > 1e-4f) a.pos += d / q * Mathf.Min(r - q, dt * 0.12f); }
            if (!inCave) a.pos = In(a.pos);
            if (inCave) { float by = t.v.BedY(a.pos.x, a.pos.z) + 0.002f; a.pos.y = Mathf.MoveTowards(a.pos.y, by, dt * 0.5f); a.pitch = Mathf.MoveTowards(a.pitch, 0, dt * 90f); } else Ground(t, map, a, L, snake, dt, 0.35f + speed * 2f, low);
        }

        /// <summary>Puts the feet on the ground: height and slope from what is under the front and the back of the body. What is higher
        /// above the floor than `low` is over its head, not under its feet.</summary>
        static void Ground(TankRt t, TerraMap map, FishAgent a, float L, bool snake, float dt, float rate, float low)
        {
            float r = a.yaw * Mathf.Deg2Rad, k = snake ? 0.05f : L * 0.3f, sn = Mathf.Sin(r) * k, cs = Mathf.Cos(r) * k; float At(float x, float z) { float h = map.H(x, z), bed = t.v.BedY(x, z); return h - bed > low ? bed : h; }
            float f = At(a.pos.x + sn, a.pos.z + cs), b = At(a.pos.x - sn, a.pos.z - cs), m = At(a.pos.x, a.pos.z);
            float y = Mathf.Max((f + b) * 0.5f, m - 0.004f) + 0.0015f, p = Mathf.Clamp(-Mathf.Atan2(f - b, k * 2f) * Mathf.Rad2Deg, -58f, 58f);
            a.pos.y = Mathf.MoveTowards(a.pos.y, y, dt * rate); a.pitch = Mathf.MoveTowards(a.pitch, p, dt * 170f);
        }

        // ------------------------------------------------------------------ walls and glass
        static bool WallOk(TankRt t, int w) => t.v.spec.shape == 0 && (w != 1 || true);
        static void Cling(TankRt t, FishAgent a)
        {
            var s = t.v.spec.size; const float e = 0.003f;
            switch (a.surf) { case 1: a.pos.z = t.v.BackZ(a.pos.x, 0.02f, a.pos.y - 0.02f, a.pos.y + 0.02f) + e; break; case 2: a.pos.x = -s.x * 0.5f + e; break; case 3: a.pos.x = s.x * 0.5f - e; break; case 4: a.pos.z = s.z * 0.5f - e; break; }
        }
        static Vector3 WallSpot(TankRt t, FishAgent a, int w, float L, System.Random rng)
        {
            var s = t.v.spec.size; float m = Mathf.Min(L * 0.5f, s.x * 0.25f), mz = Mathf.Min(L * 0.5f, s.z * 0.25f), y0 = t.v.baseY + L * 0.5f + 0.03f, y1 = Mathf.Max(y0 + 0.01f, t.v.glassBottom + s.y * 0.94f - L * 0.5f); float y = Rnd(rng, y0, y1), x = Rnd(rng, -s.x * 0.5f + m, s.x * 0.5f - m), z = Rnd(rng, -s.z * 0.5f + t.v.backInset + mz, s.z * 0.5f - mz);
            return w == 1 ? new Vector3(x, y, -s.z * 0.5f) : w == 4 ? new Vector3(x, y, s.z * 0.5f) : new Vector3(w == 2 ? -s.x * 0.5f : s.x * 0.5f, y, z);
        }

        static void OnWall(TankRt t, TerraMap map, FishAgent a, CritterMind m, float L, float speed, float dt, bool frog, System.Random rng, System.Func<Vector3, Vector3> In)
        {
            var n = Nrm[a.surf]; var side = Vector3.Cross(n, Vector3.up); var g = m.goal - a.pos; float gx = Vector3.Dot(g, side), gy = g.y, left = Mathf.Sqrt(gx * gx + gy * gy), low = t.v.BedY(a.pos.x, a.pos.z) + L * 0.32f, hi = t.v.glassBottom + t.v.spec.size.y * 0.96f - L * 0.42f;
            if (left < 0.02f || m.doing == CritterMind.Do.OffWall && a.pos.y <= low + 0.004f)
            {
                a.speed01 = 0;
                if (m.doing == CritterMind.Do.OffWall) { a.surf = 0; a.pos += n * (L * 0.36f); a.pos = In(a.pos); a.pos.y = map.H(a.pos.x, a.pos.z); a.yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg; a.pitch = 0; m.doing = CritterMind.Do.Think; m.wait = 0.4f; return; }
                m.doing = CritterMind.Do.Rest; m.wait = Rnd(rng, 3f, 14f); return;
            }
            float want = Mathf.Atan2(gx, gy) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(a.yaw, want)); a.yaw = Mathf.MoveTowardsAngle(a.yaw, want, dt * (frog ? 400f : 190f));
            if (frog) { if (m.hop <= 0) { m.hopWait -= dt; a.speed01 = 0; if (m.hopWait <= 0 && off < 20f) { m.hop = 0.32f; m.hopWait = Rnd(rng, 0.4f, 1.6f); } return; } m.hop -= dt; speed = Mathf.Min(0.32f, left / 0.1f); a.speed01 = 1f; }
            else { speed *= Mathf.Clamp01(Mathf.Cos(off * Mathf.Deg2Rad) + 0.1f) * Mathf.Clamp01(left * 10f + 0.3f); a.speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, TopSpeed(a.sp))); }
            float r = a.yaw * Mathf.Deg2Rad; a.pos += (side * Mathf.Sin(r) + Vector3.up * Mathf.Cos(r)) * (speed * dt); a.pos.y = Mathf.Clamp(a.pos.y, low, Mathf.Max(low, hi)); a.pitch = Mathf.MoveTowards(a.pitch, 0, dt * 90f);
            var s = t.v.spec.size; if (a.surf == 1 || a.surf == 4) a.pos.x = Mathf.Clamp(a.pos.x, -s.x * 0.5f + L * 0.2f, s.x * 0.5f - L * 0.2f); else a.pos.z = Mathf.Clamp(a.pos.z, -s.z * 0.5f + t.v.backInset + L * 0.2f, s.z * 0.5f - L * 0.2f); Cling(t, a);
        }

        // ------------------------------------------------------------------ choices
        static void Decide(TankRt t, TerraMap map, List<FishAgent> all, FishAgent a, CritterMind m, System.Func<Vector3, Vector3> In, System.Random rng)
        {
            var c = a.sp.critter; float L = a.sp.length; var s = t.v.spec.size; m.sun = false; m.side = rng.NextDouble() < 0.5 ? 1 : -1; double dice = rng.NextDouble();
            if (a.surf > 0)
            {
                if (dice < 0.42 || a.eager) { m.doing = CritterMind.Do.OffWall; m.goal = a.pos; m.goal.y = t.v.baseY - 0.05f; }
                else { m.doing = CritterMind.Do.Wall; m.goal = WallSpot(t, a, a.surf, L, rng); }
                return;
            }
            // under the lamp
            if (c.bask > 0 && map.lamp && dice < 0.34) { var p = In(new Vector3(map.warm.x + Rnd(rng, -0.08f, 0.08f), 0, map.warm.y + Rnd(rng, -0.05f, 0.07f))); if (Free(all, a, p)) { m.goal = p; m.doing = CritterMind.Do.Walk; m.sun = true; return; } }
            // into a cave
            if (map.caves.Count > 0 && dice > (c.night ? 0.62 : 0.84))
            {
                var v = map.caves[rng.Next(map.caves.Count)]; bool taken = false; foreach (var o in all) if (o != a && o.mind != null && (o.mind.doing == CritterMind.Do.Inside || o.mind.doing == CritterMind.Do.Enter) && (o.mind.cave.inside - v.inside).sqrMagnitude < 0.01f) taken = true;
                if (!taken && L < v.size * 2.1f + (c.kind == CritKind.Snake ? 0.6f : 0f)) { m.cave = v; m.goal = v.door; m.doing = CritterMind.Do.ToDoor; return; }
            }
            // up a wall
            if (Sticky(c) && t.v.spec.shape == 0 && dice > 0.3 && s.y > L * 1.5f)
            {
                int w = 1 + rng.Next(4); if (rng.NextDouble() < 0.4) w = 1; float gap = L * 0.36f; var p = a.pos; if (w == 2) p.x = -s.x * 0.5f; else if (w == 3) p.x = s.x * 0.5f; else if (w == 4) p.z = s.z * 0.5f; else p.z = -s.z * 0.5f; if (w == 1 || w == 4) p.x = Rnd(rng, -s.x * 0.35f, s.x * 0.35f); else p.z = Rnd(rng, -s.z * 0.2f, s.z * 0.3f);
                m.wall = w; m.goal = In(p); if (map.H(m.goal.x, m.goal.z) - t.v.BedY(m.goal.x, m.goal.z) < 0.12f) { m.doing = CritterMind.Do.ToWall; return; }
            }
            // somewhere else: climbers like it high up
            Vector3 best = a.pos; float score = -9f; int n = c.climbs ? 9 : 4;
            for (int i = 0; i < n; i++)
            {
                var p = In(new Vector3(Rnd(rng, -0.5f, 0.5f) * s.x, 0, Rnd(rng, -0.5f, 0.5f) * s.z)); float up = map.H(p.x, p.z) - t.v.BedY(p.x, p.z), q = (float)rng.NextDouble() * 0.5f + (c.climbs ? Mathf.Min(up, 0.4f) * 3f : up > 0.1f ? -0.4f : 0f) + Mathf.Min(0.4f, (p - a.pos).magnitude); if (!Free(all, a, p)) q -= 2f; if (p.z > 0) q += 0.1f;
                if (q > score) { score = q; best = p; }
            }
            m.goal = best; m.doing = CritterMind.Do.Walk;
        }
        static bool Free(List<FishAgent> all, FishAgent a, Vector3 p) { foreach (var o in all) { if (o == a) continue; var d = (o.mind != null && o.mind.doing != CritterMind.Do.Rest ? o.mind.goal : o.pos) - p; d.y = 0; if (d.magnitude < (a.sp.length + o.sp.length) * 0.3f) return false; } return true; }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum FishState : byte { Swim, Netted, Floor, Dead, Bucket, Pocket }

    public class FishAgent
    {
        public int uid;
        public FishSpecies sp;
        public Vector3 pos, vel, target;   // tank local space
        public float yaw, pitch;
        public float retarget, stress, sick, puff, speed01;
        public FishState state;
        public float dryTime;              // time spent with too little water
        public bool owned = true;          // belongs to customer (vs. shop stock)
        public byte flags;
        /// <summary>A few beats of the tail, then a glide: seconds left of it; and how fast it is turning.</summary>
        public float gait, yawV;
        public bool glide;
        public bool eager;                 // food in the water: it hurries
        /// <summary>Land animals: what they cling to (0 the ground, 1 back wall, 2 left, 3 right, 4 front glass; CritterSim) and what they
        /// are up to.</summary>
        public byte surf;
        public CritterMind mind;
        public float sentSick;
        /// <summary>In the pool of a vivarium: 0 on its feet (or a fish), 5 swimming, 6 running across the water.</summary>
        public byte wet;
        /// <summary>How ill it is (treatment jobs): 1 = badly, 0 = fine. Ill animals are slow.</summary>
        public float weak;
    }

    /// <summary>Lightweight deterministic-free fish steering. Runs on the server (or locally for menus).</summary>
    public static class FishSim
    {
        public static void Step(List<FishAgent> fish, Bounds b, float dt, Vector3? threat, bool tooShallow, System.Random rng)
        {
            for (int i = 0; i < fish.Count; i++)
            {
                var f = fish[i];
                if (f.state != FishState.Swim) continue;
                var sp = f.sp;
                float baseSpeed = Mathf.Clamp(sp.length * 1.6f, 0.06f, 0.5f) * sp.speed;
                float maxSpeed = baseSpeed * (1f - 0.55f * f.weak);
                f.retarget -= dt;

                // ---------------- choose target
                bool need = f.retarget <= 0 || (f.target - f.pos).sqrMagnitude < 0.0009f;
                if (need)
                {
                    f.retarget = Mathf.Lerp(1.5f, 5f, (float)rng.NextDouble());
                    Vector3 t = RandomIn(b, rng);
                    switch (sp.behave)
                    {
                        case Behave.Bottom: t.y = b.min.y + b.size.y * 0.12f * (float)rng.NextDouble(); break;
                        case Behave.Surface: case Behave.Spitter: t.y = b.max.y - b.size.y * 0.15f * (float)rng.NextDouble(); break;
                        case Behave.Lazy: f.retarget *= 2.5f; break;
                        case Behave.Normal:
                            // (now and then it just hangs there and looks)
                            if (!f.eager && rng.NextDouble() < 0.22)
                            {
                                t = f.pos + Quaternion.Euler(0, f.yaw, 0) * Vector3.forward * 0.035f;
                                f.retarget = 1f + 2f * (float)rng.NextDouble();
                            }
                            break;
                        case Behave.Still:
                            t = f.pos + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.02f, 0, ((float)rng.NextDouble() - 0.5f) * 0.02f);
                            f.retarget = 6f;
                            break;
                        case Behave.Schooling:
                        {
                            Vector3 c = Vector3.zero;
                            int n = 0;
                            foreach (var o in fish) if (o != f && o.sp == sp && o.state == FishState.Swim)
                            {
                                c += o.pos;
                                n++;
                            }
                            if (n > 0) t = Vector3.Lerp(t, c / n, 0.6f);
                            f.retarget *= 0.6f;
                            break;
                        }
                    }
                    if (sp.behave == Behave.Teleport && rng.NextDouble() < 0.25)
                    {
                        f.pos = RandomIn(b, rng);
                        f.flags |= 1; // teleported (fx flag)
                    }
                    f.target = t;
                }

                // ---------------- forces
                Vector3 desired = (f.target - f.pos);
                float dist = desired.magnitude;
                desired = dist > 0.0001f ? desired / dist : Vector3.zero;
                float speed = maxSpeed * (f.eager ? 1.15f : sp.behave == Behave.Lazy ? 0.4f : sp.behave == Behave.Still ? 0.1f : 0.65f)
                    * Mathf.Clamp01(dist * 6f + 0.2f);
                // beat, beat, glide
                f.gait -= dt;
                if (f.gait <= 0)
                {
                    f.glide = !f.glide;
                    f.gait = f.glide ? 0.35f + 0.6f * (float)rng.NextDouble() : 0.5f + 0.8f * (float)rng.NextDouble();
                }
                bool cruises = sp.body == Body.Eel || sp.body == Body.Ray || sp.body == Body.Seahorse || f.eager || tooShallow;
                if (!cruises) speed *= f.glide ? 0.5f : 1.2f;

                // separation
                Vector3 sep = Vector3.zero;
                foreach (var o in fish)
                {
                    if (o == f || o.state != FishState.Swim) continue;
                    Vector3 d = f.pos - o.pos;
                    float rr = (f.sp.length + o.sp.length) * 0.5f;
                    float m2 = d.sqrMagnitude;
                    if (m2 < rr * rr && m2 > 1e-6f) sep += d / Mathf.Sqrt(m2) * (rr - Mathf.Sqrt(m2)) / rr;
                }

                // threats (net)
                float fear = 0;
                if (threat.HasValue)
                {
                    Vector3 d = f.pos - threat.Value;
                    float m = d.magnitude;
                    float radius = (sp.behave == Behave.Skittish ? 0.4f : 0.24f) + Mathf.Min(0.12f, sp.length * 0.4f);
                    if (sp.behave == Behave.Aggressive || sp.behave == Behave.Biter)
                    {
                        // curious / aggressive fish approach the net
                        if (m < 0.5f) { desired = -d.normalized; speed = maxSpeed * 0.9f; }
                    }
                    else if (m < radius && m > 0.0001f)
                    {
                        fear = 1f - m / radius;
                        desired = Vector3.Lerp(desired, d / m, fear).normalized;
                        // fleeing wears a fish out: chase it long enough and it slows down (net minigame)
                        float tired = Mathf.Lerp(1f, 0.45f, f.stress);
                        speed = Mathf.Lerp(speed, maxSpeed * (sp.behave == Behave.Skittish ? 2.2f : 1.6f) * tired, fear);
                        f.stress = Mathf.Min(1f, f.stress + dt * fear * 0.6f);
                        if (sp.behave == Behave.Puffer) f.puff = Mathf.Min(1, f.puff + dt * 3f);
                    }
                }
                if (fear <= 0) f.puff = Mathf.Max(0, f.puff - dt * 0.3f);
                f.stress = Mathf.Max(0, f.stress - dt * 0.05f);

                if (tooShallow)
                {
                    // panicking at the bottom
                    f.dryTime += dt;
                    speed = maxSpeed * 1.4f;
                    desired = (desired
                        + new Vector3(((float)rng.NextDouble() - 0.5f) * 2f, 0, ((float)rng.NextDouble() - 0.5f) * 2f)).normalized;
                    f.stress = Mathf.Min(1f, f.stress + dt * 0.3f);
                }
                else f.dryTime = Mathf.Max(0, f.dryTime - dt * 0.5f);

                // it swims where its nose points: turn first, and push the harder the better the direction is
                Vector3 want = desired * speed + sep * maxSpeed * 1.5f, flat = new Vector3(want.x, 0, want.z);
                float go = flat.magnitude;
                if (go > 0.012f && go > Mathf.Abs(want.y) * 0.25f)
                    f.yaw = Mathf.SmoothDampAngle(f.yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, ref f.yawV,
                        fear > 0 || tooShallow ? 0.09f : f.eager ? 0.15f : 0.26f, fear > 0 || tooShallow ? 720f : 300f, dt);
                else f.yawV = Mathf.MoveTowards(f.yawV, 0, dt * 500f);
                var nose = Quaternion.Euler(0, f.yaw, 0) * Vector3.forward;
                float right = go > 1e-5f ? Vector3.Dot(nose, flat) / go : 1f;
                var along = nose * (go * Mathf.Clamp01(0.3f + 0.75f * right));
                Vector3 desiredVel = Vector3.Lerp(along, flat, fear > 0 ? 0.45f : 0.16f);
                desiredVel.y = want.y;
                bool slows = !cruises && f.glide && fear <= 0;
                f.vel = Vector3.MoveTowards(f.vel, desiredVel, maxSpeed * (slows ? 1.1f : 3f) * dt);
                f.pos += f.vel * dt;

                // bounds
                Vector3 p = f.pos;
                float hl = sp.length * 0.4f;
                Vector3 mn = b.min + new Vector3(hl, sp.length * 0.15f, hl), mx = b.max - new Vector3(hl, sp.length * 0.15f, hl);
                if (mn.x > mx.x) mn.x = mx.x = b.center.x;
                if (mn.y > mx.y) mn.y = mx.y = b.center.y;
                if (mn.z > mx.z) mn.z = mx.z = b.center.z;
                if (p.x < mn.x) { p.x = mn.x; f.vel.x = Mathf.Abs(f.vel.x) * 0.3f; }
                if (p.x > mx.x) { p.x = mx.x; f.vel.x = -Mathf.Abs(f.vel.x) * 0.3f; }
                if (p.y < mn.y) { p.y = mn.y; f.vel.y = Mathf.Abs(f.vel.y) * 0.3f; }
                if (p.y > mx.y) { p.y = mx.y; f.vel.y = -Mathf.Abs(f.vel.y) * 0.3f; }
                if (p.z < mn.z) { p.z = mn.z; f.vel.z = Mathf.Abs(f.vel.z) * 0.3f; }
                if (p.z > mx.z) { p.z = mx.z; f.vel.z = -Mathf.Abs(f.vel.z) * 0.3f; }
                f.pos = p;

                f.pitch = Mathf.Lerp(f.pitch, Mathf.Clamp(-f.vel.y / Mathf.Max(0.01f, maxSpeed) * 30f, -35f, 35f),
                    1f - Mathf.Exp(-3f * dt));
                f.speed01 = Mathf.Clamp01(f.vel.magnitude / Mathf.Max(0.001f, maxSpeed * 1.6f));
            }
        }

        public static Vector3 RandomIn(Bounds b, System.Random rng)
        {
            return new Vector3(
                Mathf.Lerp(b.min.x, b.max.x, (float)rng.NextDouble()),
                Mathf.Lerp(b.min.y, b.max.y, (float)rng.NextDouble()),
                Mathf.Lerp(b.min.z, b.max.z, (float)rng.NextDouble()));
        }

        public static Quaternion Rot(FishAgent f) => f.sp != null && f.sp.critter != null ? CritterSim.Rot(f)
            : Quaternion.Euler(f.pitch, f.yaw, 0);
    }
}

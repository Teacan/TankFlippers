using UnityEngine;

namespace TF
{
    /// <summary>Walking about in a terrarium at seven per cent of your size: over stones and roots, into caves, jumping, floating across a
    /// pool. Measured against the real models (World.TankRay), because the colliders in there are only boxes.</summary>
    public partial class PlayerController
    {
        Vector3 strollV;
        bool strollGround;
        const float StrollBody = 0.02f, StrollStep = 0.034f, StrollTall = 0.115f, StrollFall = 4.2f;

        /// <summary>Lands in the terrarium: in front, where there is room, looking in.</summary>
        void StrollIn(TankRt t, bool fellIn)
        {
            var tv = t.v;
            var s = tv.spec.size;
            var map = TerraMap.Of(World.I, t);
            var from = fellIn ? tv.WorldToLocal(transform.position) : new Vector3(0, 0, s.z * 0.3f);
            var best = new Vector3(0, tv.baseY, s.z * 0.3f);
            float score = 99f;
            for (int i = 0; i < 17; i++) for (int k = 0; k < 9; k++)
            {
                var p = new Vector3(Mathf.Lerp(-0.42f, 0.42f, i / 16f) * s.x, 0, Mathf.Lerp(-0.25f, 0.4f, k / 8f) * s.z);
                float bed = map.Bed(p.x, p.z), up = map.H(p.x, p.z) - bed, q = (p - new Vector3(from.x, 0, from.z)).magnitude + up * 6f;
                if (tv.Viv && t.level > 0.04f && tv.PoolTopAt(t.level) > bed) q += 2f;
                foreach (var f in World.I.fish.Values)
                    if (f.c == FC.Tank && f.cid == t.id && (f.a.pos - p).magnitude < 0.2f + f.a.sp.length * 0.4f) q += 0.8f;
                if (q >= score) continue;
                score = q;
                best = p;
                best.y = bed;
            }
            cc.enabled = false;
            transform.position = tv.LocalToWorld(best + Vector3.up * 0.16f);
            yaw = tv.transform.eulerAngles.y + 180f;
            pitch = 6f;
            vel = strollV = Vector3.zero;
            strollGround = false;
            crouching = false;
            tinyS = World.TinyScale;
            eye = NetPlayer.EyeH * tinyS;
            HUD.Toast("You're in! [E] bags droppings, [Shift] runs, [Space] jumps, [Hold R] gets you out. "
                + "Mind the residents: some are hungry.",
                ToastKind.Info);
        }

        /// <summary>One frame on foot; true = something under the feet.</summary>
        bool Stroll(Vector2 input, bool run, float dt)
        {
            var tr = World.I.TinyOf(np.OwnerClientId);
            if (tr == null || !World.I.tanks.TryGetValue(tr.tank, out var t) || t.v == null) return true;
            lastTank = t;
            AtSurface = false;
            var tv = t.v;
            var p = transform.position;
            float pool = tv.Viv && t.level > 0.04f ? tv.LocalToWorld(new Vector3(0, tv.PoolTopAt(t.level), 0)).y : -9999f,
                sp = (run ? 0.43f : crouching ? 0.12f : 0.25f) * Meta.I.SpeedMul;
            if (pool - p.y > 0.02f) sp *= 0.6f;
            var wish = Quaternion.Euler(0, yaw, 0) * new Vector3(input.x, 0, input.y) * sp;
            strollV = Vector3.Lerp(strollV, wish, 1 - Mathf.Exp(-(strollGround ? 14f : 4f) * dt));
            strollV.y = 0;
            // sideways: slide along whatever is in the way
            var move = strollV * dt;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 0; k < 2 && move.sqrMagnitude > 1e-12f; k++)
                {
                    var dir = move.normalized;
                    if (!World.I.TankRay(t, p + Vector3.up * (k == 0 ? StrollStep : 0.09f), dir, move.magnitude + StrollBody, out _,
                        out var n))
                        continue;
                    n.y = 0;
                    if (n.sqrMagnitude < 0.0004f) { move = Vector3.zero; break; }
                    n.Normalize();
                    if (Vector3.Dot(n, dir) > 0) n = -n;
                    move -= n * Vector3.Dot(move, n);
                    strollV -= n * Mathf.Min(0f, Vector3.Dot(strollV, n));
                    // (a corner: stop)
                    if (pass == 1) move = Vector3.zero;
                }
            }
            p += move;
            // up and down
            if (strollGround && In.GDown(UnityEngine.InputSystem.Key.Space) && stunT <= 0 && !Frozen)
            {
                vel.y = 0.95f;
                strollGround = false;
                crouching = false;
                Sfx.Play(SfxId.Jump, 0.35f, 1.9f);
            }
            vel.y = Mathf.Max(-3f, vel.y - StrollFall * dt);
            p.y += vel.y * dt;
            if (vel.y > 0f && World.I.TankRay(t, p + Vector3.up * 0.06f, Vector3.up, StrollTall - 0.05f, out _, out _)) vel.y = 0f;
            bool stood = strollGround;
            strollGround = false;
            if (vel.y <= 0f && World.I.TankRay(t, p + Vector3.up * 0.06f, Vector3.down, 0.06f + (stood ? 0.018f : 0.002f), out var foot,
                out _))
                Land(ref p, foot.y, dt);
            var lp = tv.WorldToLocal(p);
            var half = tv.spec.size * 0.5f;
            lp.x = Mathf.Clamp(lp.x, -half.x + StrollBody, half.x - StrollBody);
            lp.z = Mathf.Clamp(lp.z, -half.z + StrollBody + tv.backInset, half.z - StrollBody);
            lp.y = Mathf.Min(lp.y, tv.glassBottom + tv.spec.size.y - StrollTall - 0.012f);
            p = tv.LocalToWorld(lp);
            float bed = tv.LocalToWorld(new Vector3(lp.x, tv.BedY(lp.x, lp.z), lp.z)).y;
            if (p.y < bed) Land(ref p, bed, dt);
            // out of its depth: floating, chin up
            float afloat = pool - 0.072f;
            if (p.y < afloat)
            {
                p.y = Mathf.MoveTowards(p.y, afloat, dt * 0.35f);
                vel.y = Mathf.Max(vel.y, 0f);
                strollGround = true;
            }
            transform.position = p;
            Speed = strollV.magnitude;
            return strollGround;
        }

        void Land(ref Vector3 p, float y, float dt)
        {
            if (vel.y < -0.9f)
            {
                Sfx.Play(SfxId.Step, 0.3f, 1.6f);
                CamShake.Add(0.05f);
            }
            p.y = y > p.y + 0.004f ? Mathf.MoveTowards(p.y, y, dt * 0.7f) : y;
            vel.y = 0f;
            strollGround = true;
        }

        /// <summary>Bitten: spat out of the tank, reeling.</summary>
        void Reel()
        {
            var away = lastTank != null && lastTank.v != null ? transform.position - lastTank.v.transform.position : -transform.forward;
            away.y = 0;
            vel = away.normalized * 2.6f + Vector3.up * 2.4f;
            stunT = 0.9f;
            CamShake.Add(0.8f);
            if (HUD.I != null) HUD.I.Flash(new Color(0.85f, 0.05f, 0.08f, 1f));
        }
    }
}

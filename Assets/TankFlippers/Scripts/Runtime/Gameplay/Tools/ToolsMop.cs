using UnityEngine;

namespace TF
{
    /// <summary>The mop: only in the hotbar while there is spilled water on the floor (an overflowing tank, a thrown
    /// bucket, a burst fish bag). [Hold LMB] on a puddle puts the head on the floor and the mouse sweeps it; the faster
    /// you wipe, the faster the puddle shrinks. The server owns the litres (Cmd.Mop).</summary>
    public partial class PlayerTools
    {
        float mopAcc, mopSendT, mopSquishT, mopWet;
        int mopPuddle = -1;
        Vector3 mopLast;
        bool mopLastOk;

        const float MopReach = 2.2f; // flat distance from your feet: a mop handle plus an arm

        bool MopUpdate(Vector3 origin, Vector3 dir, float dt)
        {
            var world = World.I;
            if (world == null || PlayerController.Cam == null) return false;
            var cam = PlayerController.Cam.transform;
            var feet = transform.position;

            // where the aim meets the floor: a floor-like hit, or the plane under your feet
            Vector3 point = Vector3.zero;
            bool ok = false;
            if (Physics.Raycast(origin, dir, out var hit, 4f, Layers.M(Layers.Default, Layers.Prop, Layers.Glass),
                QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > 0.7f) { point = hit.point; ok = true; }
            }
            if (!ok)
            {
                var plane = new Plane(Vector3.up, feet + Vector3.up * 0.01f);
                if (plane.Raycast(new Ray(origin, dir), out var enter) && enter < 4f
                    && (!Physics.Raycast(origin, dir, enter - 0.05f, Layers.Solid, QueryTriggerInteraction.Ignore)))
                { point = origin + dir * enter; ok = true; }
            }
            var flat = point - feet;
            flat.y = 0;
            bool tooFar = ok && flat.magnitude > MopReach;
            if (tooFar) { point = feet + flat.normalized * MopReach; point.y = feet.y + 0.01f; }

            // while wiping, the same puddle stays picked even when the head slides over its edge
            PuddleRt p = null;
            if (In.LMB && mopPuddle >= 0 && world.puddles.TryGetValue(mopPuddle, out var stuck) && world.PuddleAt(point, 0.45f) == stuck)
                p = stuck;
            if (p == null && ok) p = world.PuddleAt(point, 0.12f);
            if (!In.LMB || p == null) { mopPuddle = -1; mopLastOk = false; }

            // HUD
            int n = world.puddles.Count;
            float total = world.WetLitres();
            if (p != null)
            {
                targetName = "Puddle (" + p.litres.ToString("0.0") + " L)";
                prompt = In.LMB ? "Wipe with the mouse to soak it up" : "[Hold LMB] Mop it up";
                if (tooFar && !In.LMB) prompt = "Step closer, you can't reach from here";
            }
            else
            {
                targetName = "";
                prompt = n > 0 ? "Aim at the water on the floor" : "";
            }
            if (n > 0) prompt2 = (n == 1 ? "1 puddle" : n + " puddles") + " on the floor, " + total.ToString("0.0") + " L in all";

            if (!In.LMB || p == null || tooFar && mopPuddle < 0)
            {
                mopWet = Mathf.MoveTowards(mopWet, 0, dt * 0.2f);
                return false;
            }

            // ---- mopping
            mopPuddle = p.id;
            engaged = true;
            handMode = true;
            handMax = new Vector2(16f, 10f);
            if (mopLastOk)
                contactSpeed = Mathf.Lerp(contactSpeed, (point - mopLast).magnitude / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-12f * dt));
            else contactSpeed = 0;
            var sweep = mopLastOk ? point - mopLast : Vector3.zero;
            mopLast = point;
            mopLastOk = true;
            float wipe = Mathf.Clamp01(contactSpeed / 0.7f);
            mopAcc += dt * (0.35f + 2.6f * wipe); // litres: standing still barely soaks, sweeping takes about 3 L a second
            mopWet = Mathf.Min(1f, mopWet + dt * 0.25f);
            mopSendT -= dt;
            if (mopSendT <= 0 && mopAcc > 0.02f)
            {
                mopSendT = 0.15f;
                float amt = Mathf.Min(0.6f, mopAcc);
                mopAcc -= amt;
                int id = p.id;
                Cmd(w => w.B(TF.Cmd.Mop).I(id).F(amt));
            }
            // squishy sounds and droplets with the sweeps
            mopSquishT -= dt * (0.6f + wipe * 2.4f);
            if (mopSquishT <= 0)
            {
                mopSquishT = 0.5f + Random.value * 0.25f;
                Sfx.At(SfxId.Splash, point, 0.12f + wipe * 0.12f, 1.5f + Random.value * 0.3f);
            }
            ToolFx.Work(ToolId.Mop, point, Vector3.up, sweep.sqrMagnitude > 1e-8f ? sweep.normalized * contactSpeed : Vector3.zero, false,
                0f, false, dt, true);

            // the mop in the world: head flat on the floor, handle up to your hands
            EnsureWorldTool(ToolId.Mop);
            wt.Show(true);
            var hands = Shoulder(cam) + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 0.3f + Vector3.down * 0.12f;
            var pd = (hands - point).normalized;
            float len = Mathf.Clamp(Vector3.Distance(hands, point) + 0.2f, 1.1f, 1.6f);
            float wiggle = (Mathf.PerlinNoise(Time.time * 3f, 2.1f) - 0.5f) * 14f;
            wt.PoseMop(point, pd, sweep.sqrMagnitude > 1e-6f ? sweep : -flat, len, wiggle);
            wt.PoseArm(Shoulder(cam), pd);
            if (PlayerController.I != null) PlayerController.I.LeanTo = point;
            np.AimPoint = point;
            return true;
        }
    }
}

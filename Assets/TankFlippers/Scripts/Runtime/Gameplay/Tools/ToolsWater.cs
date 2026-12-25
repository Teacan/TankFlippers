using UnityEngine;

namespace TF
{
    /// <summary>Siphon, trailer hoses, washer and carried buckets: everything that runs or sprays.</summary>
    public partial class PlayerTools
    {
        // ================================================================== SIPHON (drain only)
        bool SiphonUpdate(Vector3 origin, float dt, out bool alt)
        {
            alt = false;
            float rate = Meta.I.ToolTier(ToolId.Hose) >= 2 ? 2f : 1f;
            prompt2 = "Need water? Grab a FRESH or SALT hose from the trailer by the van";
            if (In.RMBDown)
                HUD.Toast("The siphon only drains. Fill tanks with the FRESH / SALT hoses on the water trailer!", ToastKind.Info);
            primeT -= dt;
            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                prompt2 = Lines(TankInfo(aimTank), prompt2);
                bool close = Vector3.Distance(origin, aimTank.v.transform.position) < 3.2f;
                if (aimTank.Dry) prompt = "A terrarium: nothing to drain in there";
                else if (aimTank.level <= 0.001f) prompt = "Tank is empty";
                else if (!close) prompt = "Step closer to the tank";
                else if (siphonFlow && siphonTank == aimTank) prompt = "Draining...   release LMB to pinch the hose";
                else if (pumps == 0) prompt = "[LMB] Squeeze the bulb, three times";
                else if (pumps == 1) prompt = "[LMB] Squeeze! The water is coming up (1/3)";
                else prompt = "[Hold LMB] Once more, and hold it! (2/3)";
                if (In.LMBDown && aimTank.level > 0.001f && close && !siphonFlow)
                {
                    if (siphonTank != aimTank || pumps == 0) { pumps = 0; siphonTank = aimTank; siphonFx.Reset(); }
                    pumps++;
                    primeT = 1.8f;
                    squeezeNow = true;
                    Sfx.Play(SfxId.Pump, 0.55f, 0.85f + pumps * 0.12f);
                    Sfx.Play(SfxId.Squish, 0.35f, 0.75f + pumps * 0.1f);
                    CamShake.Add(0.05f + pumps * 0.02f);
                    if (vm) vm.Pump();
                    if (pumps >= 3) siphonFlow = true;
                }
            }
            if (siphonFlow
                && (!In.LMB || siphonTank == null || siphonTank.v == null || siphonTank.level <= 0.001f
                    || Vector3.Distance(origin, siphonTank.v.transform.position) > 4f))
            {
                siphonFlow = false;
                pumps = 0;
                siphonFx.Stop(siphonAt);
                Sfx.Play(SfxId.Squish, 0.3f, 0.8f);
                if (siphonTank != null && siphonTank.level <= 0.001f) HUD.Toast("Tank drained.", ToastKind.Good);
            }
            if (!siphonFlow && primeT <= 0) pumps = 0;
            bool hooked = siphonTank != null && siphonTank.v != null && (siphonFlow || pumps > 0);
            if (vm != null)
            {
                vm.FrontHose(!hooked);
                vm.bulbWant = !hooked ? 0 : siphonFlow ? 0.16f : In.LMB ? 1f : 0f;
                vm.bulbFlow = hooked && siphonFlow;
            }
            if (!hooked) return false;
            alt = siphonFlow; // (co-op players tell squeezing and running apart by it)
            // J-tube hooked over the rim nearest to the player, outlet hose down to the floor
            var tv = siphonTank.v;
            var lp = tv.WorldToLocal(transform.position);
            float hx = tv.Inner.x * 0.5f - 0.06f, hz = tv.Inner.z * 0.5f - 0.05f;
            Vector3 at;
            if (Mathf.Abs(lp.z) / Mathf.Max(0.01f, tv.Inner.z) > Mathf.Abs(lp.x) / Mathf.Max(0.01f, tv.Inner.x))
                at = new Vector3(Mathf.Clamp(lp.x, -hx, hx), tv.baseY + 0.05f, Mathf.Sign(lp.z) * hz);
            else at = new Vector3(Mathf.Sign(lp.x) * hx, tv.baseY + 0.05f, Mathf.Clamp(lp.z, -hz, hz));
            float up = tv.glassBottom + tv.Inner.y + 0.02f - at.y;
            if (at.z < 0 && tv.backDirt != null)
                at.z = Mathf.Max(at.z, tv.BackZ(at.x, 0.04f, tv.baseY, tv.glassBottom + tv.Inner.y) + 0.04f); // in front of a sculpted wall
            if (tv.Viv)
            {
                at = tv.PoolDeep;
                at.x = Mathf.Lerp(at.x, Mathf.Clamp(lp.x, -hx, hx), 0.15f);
                at.y = tv.BedY(at.x, at.z) + 0.02f;
                up = tv.glassBottom + tv.Inner.y + 0.02f - at.y;
            }
            siphonAt = tv.LocalToWorld(at);
            var toUser = transform.position - siphonAt;
            toUser.y = 0;
            toUser = toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back;
            EnsureWorldTool(ToolId.Hose);
            wt.Show(true);
            wt.PosePole(siphonAt, Vector3.up, Vector3.up, -toUser, up);
            var floor = transform.position + (siphonAt - transform.position) * 0.4f;
            floor.y = transform.position.y + 0.02f;
            var top = new Vector3(siphonAt.x, tv.LocalToWorld(new Vector3(0, tv.FloatLocal, 0)).y, siphonAt.z);
            if (squeezeNow) siphonFx.Squeeze(pumps, siphonAt, top);
            squeezeNow = false;
            holdProgress = siphonFlow ? 0 : siphonFx.Fill;
            siphonFx.Step(wt, siphonAt, top, siphonFlow, siphonTank.level, dt);
            wt.Work(siphonFlow && siphonFx.Fill > 0.99f ? 1f : 0f, dt);
            if (siphonFx.Arrived) SiphonBurst();
            if (siphonFx.Gulp && vm != null) vm.Bulge(5f);
            // the hose runs from the rim to the bulb in your hand (and on, behind you, to the floor)
            if (vm != null && vm.hoseIn != null)
            {
                vm.FrontHose(false);
                wt.PoseTailTo(vm.hoseIn.position, vm.hoseIn.forward, toUser);
            }
            else wt.PoseTail(floor, toUser);
            np.AimPoint = siphonAt;
            if (!siphonFlow) return true;
            waterTank = siphonTank.id;
            waterAcc -= dt * 0.09f * rate * Meta.I.HoseMul * VolMul(siphonTank);
            Fx.Suck(siphonAt + Vector3.up * 0.02f, Vector3.up, 0.12f, new Color(0.62f, 0.66f, 0.42f), new Color(0.86f, 0.93f, 0.9f),
                Random.value < dt * 24f ? 1 : 0);
            if (Random.value < dt * 9) Fx.Bubbles(siphonAt + Vector3.up * 0.05f, 1);
            ringT -= dt;
            if (ringT <= 0f && siphonTank.level > 0.08f)
            {
                ringT = 0.5f;
                Fx.Ring(new Vector3(siphonAt.x, tv.LocalToWorld(new Vector3(0, tv.FloatLocal, 0)).y, siphonAt.z), tv.Viv ? 0.12f : 0.24f);
            }
            if (Random.value < dt * 10) Fx.Splash(floor + toUser * 0.25f, Vector3.up, 2);
            return true;
        }

        readonly SiphonFx siphonFx = new SiphonFx();
        bool squeezeNow;

        /// <summary>The water is through: it hits the bulb, which blows up like a balloon, and spurts out of the valve.</summary>
        void SiphonBurst()
        {
            Sfx.Play(SfxId.Whoosh, 0.5f, 0.8f);
            Sfx.Play(SfxId.Splash, 0.4f, 1.2f);
            CamShake.Add(0.3f);
            if (vm != null)
            {
                vm.Bulge(26f);
                if (vm.hoseIn != null)
                {
                    Fx.Scale = 0.45f;
                    Fx.Splash(vm.hoseIn.position, vm.hoseIn.forward * 0.4f + Vector3.up, 14);
                    Fx.Scale = 1f;
                }
            }
            HUD.Toast("Siphon flowing! Keep LMB held to drain.", ToastKind.Info);
        }

        /// <summary>Hoses and siphons move litres, not "tank fractions": a venue tank with forty cubic metres fills (and
        /// drains) slower than a living-room tank. Anything up to 4 m³ (every house job) is unchanged; ponds too.</summary>
        static float VolMul(TankRt t)
        {
            if (t == null || t.v == null || t.v.spec.Pond) return 1f;
            var s = t.v.spec.size;
            return 1f / Mathf.Max(1f, Mathf.Sqrt(s.x * s.y * s.z / 4f));
        }

        // ================================================================== TRAILER HOSE (fill)
        float fullHold, bucketFillT;
        bool CarryUpdate(int idx, float dt, out bool alt)
        {
            alt = false;
            if (!In.LMB) fullHold = 0;
            hoseType = idx == 1 ? Water.Salt : Water.Fresh;
            string wn = idx == 1 ? "<color=#60c0ff>SALT</color>" : "<color=#80ffc0>FRESH</color>";
            var hoses = Hoses.I;
            float len = hoses != null ? hoses.LengthOf(idx) : 0, max = hoses != null ? hoses.MaxLength : 30f;
            prompt2 = wn + " hose   " + Mathf.RoundToInt(len) + " / " + Mathf.RoundToInt(max) + " m   [G] Hang it back";
            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                bool full = aimTank.level >= 0.999f && !aimTank.v.spec.Pond;
                prompt = full ? "<color=#ff9a40>It's full! [LMB] would run it over the rim.</color>" : "[LMB] Fill with " + wn + " water";
                prompt2 = Lines(TankInfo(aimTank), prompt2);
                if (aimTank.Viv && full) { prompt = "The pool is full to the brim"; return false; }
                if (aimTank.Viv)
                    prompt = "[LMB] Fill the pool with " + wn + " water"
                        + (idx == 1 && !aimTank.v.spec.brack ? "  <color=#ffd27a>(it turns brackish)</color>" : "");
                if (aimTank.Dry)
                {
                    prompt = "A terrarium wants a drizzle, not a lake: take the spray bottle";
                    if (In.LMB) { SprayFx(7f); return true; }
                    return false;
                }
                if (waterTank != aimTank.id && waterTank >= 0) { waterAcc = 0; murkAcc = 0; }
                waterTank = aimTank.id;
                if (In.LMB)
                {
                    SprayFx(7f, aimTank.v);
                    // brim-full: half a second's grace (you see it's full), then it runs over the rim
                    fullHold = aimTank.level >= 0.999f ? fullHold + dt : 0f;
                    if (aimTank.level < 0.999f || (!aimTank.v.spec.Pond && fullHold > 0.5f))
                    {
                        waterAcc += dt * 0.14f * Meta.I.HoseMul * VolMul(aimTank);
                        murkAcc -= dt * 0.05f;
                        if (aimTank.level >= 0.999f && Random.value < dt * 10)
                        {
                            // over the top: a sheet of water down the front glass
                            var sz = aimTank.v.spec.size;
                            var rim = aimTank.v.transform.TransformPoint(new Vector3(Random.Range(-0.45f, 0.45f) * sz.x,
                                aimTank.v.glassBottom + sz.y, sz.z * 0.5f + 0.01f));
                            Fx.Drip(rim, new Color(0.6f, 0.85f, 1f, 0.8f), 3);
                            Fx.Splash(rim, aimTank.v.transform.forward + Vector3.down, 2);
                        }
                    }
                    return true;
                }
            }
            else if (aimProp != null && aimProp.def.model == PM.Bucket)
            {
                int bp = World.BucketPct(aimProp);
                targetName = "Fish bucket: " + (bp < 2 ? "empty" : bp + "% " + World.BucketType(aimProp).ToString().ToLower() + " water");
                prompt = bp >= 100 ? "The bucket is full" : "[LMB] Fill the bucket with " + wn + " water";
                if (In.LMB)
                {
                    SprayFx(7f);
                    bucketFillT += dt;
                    if (bucketFillT >= 0.2f)
                    {
                        bucketFillT = 0;
                        int id = aimProp.id, hi = idx;
                        Cmd(w => w.B(TF.Cmd.Bucket).B(2).I(id).I(hi));
                    }
                    if (Random.value < dt * 10)
                        Fx.Splash(aimProp.T.TransformPoint(new Vector3(0, PropView.BucketWaterY(bp / 100f), 0)), Vector3.up, 2);
                    return true;
                }
            }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = "[LMB] Hose them down";
                if (In.LMB)
                {
                    SprayFx(7f);
                    if (gagCd <= 0)
                    {
                        gagCd = 0.4f;
                        ulong id = aimPlayer.OwnerClientId;
                        Cmd(w => w.B(TF.Cmd.Spray).U(id).F(0.8f));
                    }
                    return true;
                }
            }
            else if (aimNpc != null)
            {
                targetName = aimNpc.npcName;
                prompt = "[LMB] Hose them down (rude!)";
                if (In.LMB)
                {
                    SprayFx(7f);
                    if (gagCd <= 0) { gagCd = 0.4f; NpcGag(aimNpc, NpcHit.Spray); }
                    return true;
                }
            }
            else if (string.IsNullOrEmpty(prompt))
            {
                prompt = "Aim at a tank and hold [LMB] to fill it";
                if (In.LMB) { SprayFx(7f); return true; }
            }
            return false;
        }

        Jet jet;
        float jetHeld, jetLast = -1f, ringT;

        /// <summary>Water out of the nozzle in your hand: speed over 10 = the pressure washer's hard jet, else a hose. `into` = the
        /// tank it fills: the jet then goes over the rim and lands on the water.</summary>
        void SprayFx(float speed, TankView into = null)
        {
            var cam = PlayerController.Cam.transform;
            float dt = Time.deltaTime;
            bool hard = speed > 10f;
            Vector3 from = vm != null && vm.nozzle != null ? vm.nozzle.position : cam.position + cam.forward * 0.5f;
            if (jet == null) jet = Jet.Create(World.I != null ? World.I.root : null);
            jetHeld = Time.time - jetLast < 0.25f ? jetHeld + dt : 0f;
            jetLast = Time.time;
            SprayJet(jet, from, aimPoint, cam.position, speed, into, jetHeld, ref ringT, dt);
            var dir = (aimPoint - from).normalized;
            if (Random.value < dt * (hard ? 46f : 14f)) Fx.Spray(from + dir * 0.1f, dir * speed + Random.insideUnitSphere * 0.5f, 1);
        }

        /// <summary>The jet and what it does where it lands (also for the other players' nozzles).</summary>
        public static void SprayJet(Jet jet, Vector3 from, Vector3 to, Vector3 eye, float speed, TankView into, float held, ref float ringT,
            float dt)
        {
            bool hard = speed > 10f;
            float dist = Vector3.Distance(from, to);
            if (into != null && !into.spec.Pond && !into.Giant)
            {
                ToolFx.IntoTank(into, from, to, out var over, out var water);
                const float u = 0.6f; // the bend that makes the curve pass over the rim
                var b = (over - from * ((1 - u) * (1 - u)) - water * (u * u)) / (2f * u * (1 - u));
                jet.Set(from, b, water, 0.036f, 0.07f, 5f);
                ringT -= dt;
                if (ringT <= 0f) { ringT = 0.17f; Fx.Ring(water, Random.Range(0.22f, 0.36f)); }
                if (Random.value < dt * 26f) Fx.Splash(water + Vector3.up * 0.01f, Vector3.up, 1);
                if (Random.value < dt * 16f) Fx.Bubbles(water + Vector3.down * 0.05f + Random.insideUnitSphere * 0.05f, 1);
                return;
            }
            var mid = (from + to) * 0.5f + Vector3.up * (hard ? 0f : Mathf.Min(0.25f, dist * 0.06f));
            jet.Set(from, mid, to, hard ? 0.026f : 0.038f, hard ? 0.055f + dist * 0.03f : 0.075f, hard ? 9f : 5f);
            var d = (to - eye).normalized;
            if (Physics.Raycast(to - d * 0.3f, d, out var h, 0.45f, Layers.Aim, QueryTriggerInteraction.Ignore))
                ToolFx.Impact(h.point, h.normal, hard, held, dt, h.collider.GetComponent<DirtSurface>());
        }
    }
}

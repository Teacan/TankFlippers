using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The net: dip it, drive it through the tank, lift it out full. The Grabby Glove works the same way for everything with
    /// legs (or none at all) in a terrarium, one at a time, and reaches in through the front doors.</summary>
    public partial class PlayerTools
    {
        // ================================================================== NET
        bool NetUpdate(Vector3 origin, Vector3 dir, float dt, bool reelHandled)
        {
            var world = World.I;
            int inNet = world.CountFish(FC.Net, (int)NetBoot.LocalId);
            int pocket = world.CountFish(FC.Pocket, (int)NetBoot.LocalId);
            bool glove = tool == ToolId.Glove;
            int cap = glove ? 1 : World.NetCapacity();
            prompt2 = glove
                ? (inNet > 0 ? "[F] Pocket   [G] Drop" : "") + (pocket > 0 ? "   Pocket: " + pocket : "")
                : "Net: " + inNet + "/" + cap + "   Pocket: " + pocket + "   [F] Pocket   [G] Drop";
            if (reelHandled) return false;
            bool aimBucket = aimProp != null && ItemDB.IsBucket(aimProp.def.model);
            bool aimSell = aimStation != null && aimStation.kind == IK.SellBin;
            // the net is for what swims, the glove for the rest
            bool fits = aimTank != null && (glove ? aimTank.Land : !aimTank.Dry);
            bool canDip = fits && (glove ? inNet == 0 : aimTank.level > 0.12f)
                && Mathf.Min(Vector3.Distance(origin, aimTank.v.transform.position), aimTank.v.DistTo(origin) + 1.2f) < 3.4f;

            bool wrong = false;
            // ---- the net is in the water: chase fish with the mouse
            if (netIn)
            {
                if (!In.LMB || netTank == null || netTank.v == null || !glove && netTank.level < 0.08f
                    || Mathf.Min(Vector3.Distance(origin, netTank.v.transform.position), netTank.v.DistTo(origin) + 1.2f) > 4.6f)
                    LiftNet();
                else
                {
                    NetDrive(origin, dt);
                    targetName = TankWord(netTank);
                    prompt = glove && inNet > 0 ? "Gotcha! Let go of [LMB] to take it out"
                        : glove ? "Move the mouse: put the glove on somebody   [Scroll] depth"
                        : inNet >= cap ? "Net is full! Release LMB to lift it out"
                        : "Move the mouse to sweep the net through the fish   [Scroll] depth";
                    prompt2 = Lines(TankInfo(netTank), prompt2);
                    return true;
                }
            }

            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                prompt = (!fits
                    ? glove ? "Water! The glove is for animals on land, take the net" : "Nobody swims in here: use the Grabby Glove"
                    : glove && inNet > 0 ? ""
                    : canDip ? glove ? "[Hold LMB] Reach in with the glove" : "[Hold LMB] Dip the net in"
                    : glove ? "Step closer to the " + TankWord(aimTank).ToLowerInvariant()
                    : aimTank.level <= 0.12f ? "No water to fish in"
                    : "Step closer to the tank") + (inNet > 0 && fits
                        ? glove ? "[E] Let the " + InHand(world) + " go in here" : "   [E] Release into tank"
                        : "");
                prompt2 = Lines(TankInfo(aimTank), prompt2);
            }
            else if (aimBucket && aimProp.def.model == PM.TCarrier)
            {
                targetName = "Critter carrier (" + world.CountFish(FC.Bucket, aimProp.id) + ")";
                prompt = !glove ? "Animals only: take the Grabby Glove"
                    : inNet > 0 ? "[E] Put the " + InHand(world) + " in the carrier"
                    : world.CountFish(FC.Bucket, aimProp.id) > 0 ? "[RMB] Take one out"
                    : "Empty: grab somebody from a terrarium first";
                prompt2 = Lines(CarrierText(aimProp), prompt2);
            }
            else if (aimBucket)
            {
                int bp = World.BucketPct(aimProp);
                targetName = "Fish bucket (" + world.CountFish(FC.Bucket, aimProp.id) + ")"
                    + (bp < World.BucketLow ? " - no water!" : " " + bp + "%");
                prompt = glove ? "That's the fish bucket. Animals go into the critter carrier" : (inNet > 0
                    ? (bp < World.BucketLow ? "Bucket is empty: fill it with water first   " : "[E] Put fish in bucket   ")
                    : "") + "[RMB] Scoop fish out";
            }
            else if (aimSell)
            {
                bool tub = aimStation.id == 1;
                targetName = tub ? "Sea Life Bay" : "Sell bin";
                prompt = inNet > 0 ? "[E] Sell netted fish ($" + World.FishWorth(world.FishIn(FC.Net, (int)NetBoot.LocalId), tub) + ")" : tub ? "Bring fish in your net, a bucket or a bag" : "Sell bin";
            }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = glove ? "" : inNet > 0 ? "[LMB] FISH SLAP" : "Fish in net needed for a slap";
            }
            else if (aimNpc != null)
            {
                targetName = aimNpc.npcName;
                prompt = inNet > 0 && !glove ? "[LMB] FISH SLAP (they won't like it)" : "";
                if (glove) ShyOffer(world, inNet, dt);
            }
            else
            {
                // somebody on the floor?
                foreach (var f in world.fish.Values)
                    if (f.c == FC.Floor && Vector3.Distance(f.v.transform.position, aimPoint) < 0.5f)
                    {
                        targetName = (f.a.uid == Meta.I.vip && Meta.I.job != null ? Wishes.VipName(Meta.I.job) + ", " : "")
                            + f.a.sp.name + (f.a.sp.critter != null ? " (on the run!)" : " (on the floor!)");
                        wrong = f.a.sp.critter != null != glove;
                        prompt = wrong ? glove ? "Slippery! Take the net for fish" : "Take the Grabby Glove for this one" : "[LMB] Catch";
                        break;
                    }
                if (prompt == "" && pocket > 0) prompt = "[RMB] Take fish out of pocket";
            }
            if (glove) DoorOffer();
            if (In.LMBDown && canDip) { DipNet(aimTank, origin, dir); return true; }
            if (In.LMBDown && netCd <= 0 && aimTank == null && !wrong)
            {
                netCd = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.32f : 0.45f;
                if (vm) vm.Swing();
                var cam = PlayerController.Cam.transform;
                if (aimPlayer != null && aimPlayer != np && inNet > 0 && !glove)
                {
                    ulong id = aimPlayer.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.NetSlap).U(id));
                }
                else if (aimNpc != null && inNet > 0 && !glove && Vector3.Distance(cam.position, aimNpc.transform.position) < 2.8f)
                    NpcGag(aimNpc, NpcHit.FishSlap);
                else
                {
                    int tid = -1;
                    var o = cam.position;
                    var d = cam.forward;
                    var hp = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetSwing).V(o).V(d).I(tid).V(hp));
                    Sfx.Play(SfxId.Whoosh, 0.35f, Random.Range(1.1f, 1.3f));
                }
            }
            if (In.Down(Key.E) && inNet > 0)
            {
                if (aimBucket && glove != (aimProp.def.model == PM.TCarrier)) Sfx.Play(SfxId.Error, 0.25f);
                else if (aimBucket)
                {
                    int id = aimProp.id;
                    var p = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(id).V(p));
                }
                else if (aimTank != null)
                {
                    int id = aimTank.id;
                    var p = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(1).I(id).V(p));
                }
                else if (aimSell) { var p = aimPoint; int bin = aimStation.id; Cmd(w => w.B(TF.Cmd.NetRelease).B(2).I(bin).V(p)); }
            }
            if (In.RMBDown)
            {
                if (aimBucket && glove == (aimProp.def.model == PM.TCarrier))
                {
                    int id = aimProp.id;
                    Cmd(w => w.B(TF.Cmd.NetScoop).I(id));
                }
                else if (pocket > 0) Cmd(w => w.B(TF.Cmd.NetFromPocket));
            }
            if (In.Down(Key.F) && inNet > 0)
            {
                Cmd(w => w.B(TF.Cmd.NetPocket));
                if (vm) vm.Kick(0.5f);
            }
            return false;
        }

        /// <summary>Who is in the hand (for a prompt).</summary>
        static string InHand(World world)
        {
            var l = world.FishIn(FC.Net, (int)NetBoot.LocalId);
            return l.Count > 0 ? l[0].a.sp.name : "animal";
        }

        static bool RayBox(Vector3 o, Vector3 d, Bounds b, out float t0, out float t1)
        {
            t0 = 0;
            t1 = 1e6f;
            for (int i = 0; i < 3; i++)
            {
                float oi = o[i], di = d[i], mn = b.min[i], mx = b.max[i];
                if (Mathf.Abs(di) < 1e-6f)
                {
                    if (oi < mn || oi > mx) return false;
                    continue;
                }
                float a = (mn - oi) / di, c = (mx - oi) / di;
                if (a > c)
                {
                    var tmp = a;
                    a = c;
                    c = tmp;
                }
                t0 = Mathf.Max(t0, a);
                t1 = Mathf.Min(t1, c);
                if (t0 > t1) return false;
            }
            return true;
        }

        Bounds NetBounds(TankView tv)
        {
            var b = tv.SwimBoundsLocal;
            float r = wt != null ? wt.hoopR : 0.1f;
            // sideways the hoop stays a little off the glass; down it skims the gravel, so bottom dwellers can be netted
            var mn = b.min;
            var mx = b.max;
            mn.x += r * 0.5f;
            mx.x -= r * 0.5f;
            mn.z += r * 0.5f;
            mx.z -= r * 0.5f;
            mn.y = tv.baseY + 0.012f;
            mx.y -= 0.02f;
            if (mx.x < mn.x) mn.x = mx.x = b.center.x;
            if (mx.z < mn.z) mn.z = mx.z = b.center.z;
            if (mx.y < mn.y) mx.y = mn.y;
            b.SetMinMax(mn, mx);
            return b;
        }

        Vector3 NetTarget(TankView tv, Vector3 origin, Vector3 dir)
        {
            var b = NetBounds(tv);
            var lo = tv.WorldToLocal(origin);
            var ld = tv.transform.InverseTransformDirection(dir);
            Vector3 t;
            if (RayBox(lo, ld, b, out float t0, out float t1)) t = lo + ld * Mathf.Lerp(t0, t1, netDepth);
            else t = b.ClosestPoint(lo + ld * Vector3.Distance(lo, b.center));
            return tv.LocalToWorld(b.ClosestPoint(t));
        }

        /// <summary>A terrarium: its animals sit on the floor, a branch or a pane, so the hoop goes to the depth of the one you aim
        /// at.</summary>
        Vector3 NetOver(TankRt t, Vector3 origin, Vector3 dir)
        {
            float best = 0.16f;
            Vector3 at = Vector3.zero;
            bool any = false;
            dir.Normalize();
            foreach (var f in World.I.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != t.id || f.v == null || f.a.sp.critter != null != (tool == ToolId.Glove)) continue;
                var p = f.v.transform.position;
                float along = Vector3.Dot(p - origin, dir);
                if (along < 0.1f) continue;
                float off = Vector3.Distance(p, origin + dir * along);
                if (off >= best) continue;
                best = off;
                any = true;
                at = origin + dir * along;
            }
            return any ? t.v.LocalToWorld(NetBounds(t.v).ClosestPoint(t.v.WorldToLocal(at))) : NetTarget(t.v, origin, dir);
        }

        void DipNet(TankRt t, Vector3 origin, Vector3 dir)
        {
            // follows the aim down to what you look at (gravel, back glass)
            netIn = true;
            netTank = t;
            netDepth = 0.8f;
            EnsureWorldTool(tool);
            wt.Show(true);
            var target = NetTarget(t.v, origin, dir);
            hoopPos = new Vector3(target.x, t.v.WaterTopWorld - 0.04f, target.z);
            hoopVel = Vector3.down * 0.5f;
            var toTank = t.v.transform.position - origin;
            toTank.y = 0;
            sweepDir = toTank.sqrMagnitude > 1e-4f ? toTank.normalized : Vector3.forward;
            // (the doors or the lid open by themselves)
            if (tool == ToolId.Glove)
            {
                var lt = t.v.WorldToLocal(target);
                if (t.v.FrontReach(origin)) hoopPos = t.v.LocalToWorld(new Vector3(lt.x, lt.y, t.v.spec.size.z * 0.5f));
                else hoopPos = t.v.LocalToWorld(new Vector3(lt.x, t.v.glassBottom + t.v.spec.size.y, lt.z));
                hoopVel = Vector3.zero;
                catchCd.Clear();
                return;
            }
            {
                var top = new Vector3(hoopPos.x, t.v.WaterTopWorld, hoopPos.z);
                Fx.Splash(top, Vector3.up, 12);
                Fx.Ring(top, 0.45f);
                Fx.Ring(top, 0.28f);
                Fx.Bubbles(hoopPos, 8);
            }
            Sfx.At(SfxId.Splash, hoopPos, 0.45f, 1.2f);
            catchCd.Clear();
        }

        void LiftNet()
        {
            if (!netIn) return;
            netIn = false;
            if (netTank != null && netTank.v != null && !netTank.Dry && tool != ToolId.Glove)
            {
                var top = new Vector3(hoopPos.x, netTank.v.WaterTopWorld, hoopPos.z);
                Fx.Splash(top, Vector3.up, 14);
                Fx.Ring(top, 0.55f);
                Fx.Ring(top, 0.34f);
                Fx.Drip(top + Vector3.up * 0.2f, new Color(0.6f, 0.8f, 1f), 4);
                netDripT = 1.8f;
                Sfx.At(SfxId.Splash, top, 0.5f, 1.05f);
            }
            if (vm) vm.Kick(0.3f);
            netTank = null;
            HideWorldTool();
        }

        /// <summary>The glove snaps shut for a moment when it tries to grab somebody.</summary>
        float snapT;
        float netDripT;
        bool hoopWet;

        /// <summary>A net just lifted out drips for a moment.</summary>
        void NetDrips(float dt)
        {
            if (netDripT <= 0f) return;
            netDripT -= dt;
            if (tool != ToolId.Net || netIn || vm == null || vm.netBag == null) return;
            if (Random.value < dt * 16f * netDripT)
                Fx.Drip(vm.netBag.position + Vector3.down * 0.2f + Random.insideUnitSphere * 0.05f, new Color(0.72f, 0.9f, 1f, 0.95f), 1);
        }

        void NetDrive(Vector3 origin, float dt)
        {
            handMode = true;
            handMax = new Vector2(12f, 9f);
            var tv = netTank.v;
            var cam = PlayerController.Cam.transform;
            var sc = In.Scroll;
            if (sc > 0.1f) netDepth = Mathf.Clamp(netDepth - 0.1f, 0.05f, 1f);
            else if (sc < -0.1f) netDepth = Mathf.Clamp(netDepth + 0.1f, 0.05f, 1f);
            var target = netTank.Land ? NetOver(netTank, origin, HandDir(cam)) : NetTarget(tv, origin, HandDir(cam));
            int tier = Meta.I.ToolTier(ToolId.Net);
            float maxV = tier >= 2 ? 3.3f : 2.4f;
            var want = (target - hoopPos) * 12f;
            if (want.magnitude > maxV) want = want.normalized * maxV;
            hoopVel = Vector3.Lerp(hoopVel, want, 1 - Mathf.Exp(-12f * dt));
            hoopPos += hoopVel * dt;
            hoopPos = tv.LocalToWorld(NetBounds(tv).ClosestPoint(tv.WorldToLocal(hoopPos)));
            float spd = hoopVel.magnitude;
            if (netTank.Viv && tool == ToolId.Net)
            {
                // in and out of the pool
                var hl = tv.WorldToLocal(hoopPos);
                bool wetNow = tv.Depth(hl.x, hl.z) > 0.01f && hl.y < tv.PoolTopLocal;
                var srf = tv.LocalToWorld(new Vector3(hl.x, tv.PoolTopLocal, hl.z));
                if (wetNow != hoopWet)
                {
                    hoopWet = wetNow;
                    Fx.Splash(srf, Vector3.up, 7);
                    Fx.Ring(srf, 0.22f);
                    Sfx.At(SfxId.Splash, srf, 0.25f, 1.5f);
                }
                else if (wetNow && spd > 0.15f && (ringT -= dt) <= 0f) { ringT = 0.15f; Fx.Ring(srf, 0.12f); }
            }
            if (spd > 0.12f) sweepDir = Vector3.Slerp(sweepDir, hoopVel / spd, 1 - Mathf.Exp(-9f * dt));
            bool glove = tool == ToolId.Glove;
            float len;
            var pd = glove ? WorldTool.GloveDir(tv, hoopPos, origin, out len) : WorldTool.PoleDir(tv, hoopPos, origin, out len);
            EnsureWorldTool(tool);
            wt.Show(true);
            snapT -= dt;
            bool has = glove && World.I.CountFish(FC.Net, (int)NetBoot.LocalId) > 0;
            if (glove) wt.SetShut(has || snapT > 0f);
            wt.PosePole(hoopPos, Vector3.up, pd, sweepDir, len);
            wt.PoseArm(Shoulder(cam), pd);
            np.AimPoint = hoopPos; // fish flee from the net (server side threat)
            if (!netTank.Land && Random.value < dt * spd * 25f) Fx.Bubbles(hoopPos + Random.insideUnitSphere * 0.06f, 1);
            // the pole draws rings on the water
            ringT -= dt;
            float upTo = tv.WaterTopWorld - hoopPos.y;
            if (!netTank.Land && ringT <= 0f && spd > 0.15f && pd.y > 0.05f && upTo > 0f)
            {
                ringT = 0.15f;
                Fx.Ring(hoopPos + pd * (upTo / pd.y), 0.13f + 0.07f * Mathf.Min(2.5f, spd));
            }
            scrubIntensity = Mathf.Clamp01(spd / 2.5f);
            // anything inside the hoop while it moves gets scooped up
            if (has || spd < 0.18f && !netTank.Land) return;
            var world = World.I;
            float now = Time.time;
            foreach (var f in world.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != netTank.id || f.v == null || f.a.sp.critter != null != glove) continue;
                var fp = f.v.transform.position;
                float r = wt.hoopR + 0.03f + f.a.sp.length * 0.25f; // the mesh bag reaches a bit past the ring
                if ((fp - hoopPos).sqrMagnitude > r * r) continue;
                if (catchCd.TryGetValue(f.a.uid, out var until) && until > now) continue;
                catchCd[f.a.uid] = now + (glove ? 0.7f : 0.35f);
                if (glove)
                {
                    snapT = 0.3f;
                    Sfx.At(SfxId.Squish, hoopPos, 0.35f, 1.3f);
                }
                int uid = f.a.uid, tid = netTank.id;
                var hp = hoopPos;
                Cmd(w => w.B(TF.Cmd.NetCatch).I(uid).I(tid).V(hp));
                if (glove) break;
            }
        }
    }
}

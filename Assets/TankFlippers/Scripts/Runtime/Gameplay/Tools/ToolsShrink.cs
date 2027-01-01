using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The shrink ray (zap, carry, drop into a tank) and the tiny diver's controls (scrub from inside,
    /// pull snails, chip crust, climb out).</summary>
    public partial class PlayerTools
    {
        float zapCd, growHoldT, tinyWorkT, tinyStampT, drillSfxT;
        int tinyWorkId = -1;
        /// <summary>The tiny pickaxe's swing (0..1, the pick lands at <see cref="PickHit"/>); 0 at rest. Read by the view model.</summary>
        public static float PickPhase;
        public const float PickHit = 0.55f;
        /// <summary>How many swings so far: every other one is shown off (<see cref="PickSwing"/>).</summary>
        public static int PickCount;
        /// <summary>The mini drill is grinding this frame (the view model shakes, the bit spins).</summary>
        public static bool Drilling;
        /// <summary>The local player is shrunk (any tiny state).</summary>
        public static bool LocalTiny => World.I != null && World.I.TinyState(NetBoot.LocalId) != 0;
        /// <summary>The tiny diver scrubs this frame (the view model hand rubs).</summary>
        public static bool TinyScrubbing;
        /// <summary>For tests: the growth the tiny diver is working on (-1 none).</summary>
        public int TinyTarget => tinyWorkId;

        /// <summary>The other player nearest along the ray (capsule test, scaled bodies; tiny ones are easier to hit).</summary>
        NetPlayer PlayerOnRay(Vector3 o, Vector3 d, float max, bool tinyOnly)
        {
            NetPlayer best = null;
            float bestT = max;
            foreach (var p in NetPlayer.All)
            {
                if (p == null || p == np) continue;
                byte st = World.I.TinyState(p.OwnerClientId);
                if (tinyOnly && st != World.TinyFloor) continue;
                float sc = p.scale;
                var a = p.transform.position + Vector3.up * 0.1f * sc;
                var b = p.transform.position + Vector3.up * 1.6f * sc;
                float r = Mathf.Max(0.32f * sc, 0.05f) + (sc < 0.5f ? 0.07f : 0.05f);
                if (!RayCapsule(o, d, a, b, r, out float t) || t > bestT) continue;
                var hitP = o + d * t;
                if (Physics.Linecast(o, hitP - d * 0.05f, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                bestT = t;
                best = p;
            }
            return best;
        }

        static bool RayCapsule(Vector3 o, Vector3 d, Vector3 a, Vector3 b, float r, out float t)
        {
            // closest points between the ray and the segment, good enough for picking
            t = 0;
            var ab = b - a;
            var ao = o - a;
            float abab = Vector3.Dot(ab, ab), abd = Vector3.Dot(ab, d), abao = Vector3.Dot(ab, ao), dao = Vector3.Dot(d, ao);
            float den = abab - abd * abd;
            float s = den > 1e-6f ? Mathf.Clamp01((abao - abd * dao) / den) : 0f;
            var q = a + ab * s;
            t = Mathf.Max(0, Vector3.Dot(q - o, d));
            var p = o + d * t;
            s = abab > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / abab) : 0f;
            q = a + ab * s;
            return (p - q).sqrMagnitude <= r * r;
        }

        // ------------------------------------------------------------------ the gun (full size)
        bool ShrinkUpdate(Vector3 origin, Vector3 dir, float dt)
        {
            zapCd -= dt;
            bool solo = NetPlayer.All.Count <= 1;
            var target = PlayerOnRay(origin, dir, 16f, false);
            if (target != null)
            {
                byte st = World.I.TinyState(target.OwnerClientId);
                targetName = target.PlayerName + (st != 0 ? " (tiny)" : "");
                prompt = st == World.TinyFloor ? "[LMB] Zap back to full size   [E] Pick up"
                    : st != 0 ? ""
                    : "[LMB] SHRINK " + target.PlayerName;
            }
            else if (solo && aimTank != null && aimTank.v != null)
            {
                targetName = "Tank";
                prompt = aimTank.Land ? "[RMB] Shrink yourself and climb in!" : "[RMB] Shrink yourself and dive in!";
                prompt2 = aimTank.Land ? "Droppings inside: " + World.I.Mess(aimTank.id) + ". Somebody in there may be hungry..."
                    : "Snails / crust inside: " + World.I.GrowthCount(aimTank.id);
            }
            else prompt = solo ? "Aim at a tank: [RMB] shrinks you and dives in" : "[LMB] Zap a friend down to pocket size";
            if (In.LMBDown && zapCd <= 0)
            {
                zapCd = 0.7f;
                if (vm != null) vm.Kick(0.7f);
                CamShake.Add(0.1f);
                if (target != null)
                {
                    ulong id = target.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.Tiny).B(0).U(id).I(0).F(0));
                }
                else
                {
                    var from = vm != null && vm.nozzle != null ? vm.nozzle.position : origin + dir * 0.5f;
                    var end = Physics.Raycast(origin, dir, out var mh, 16f, Layers.Aim, QueryTriggerInteraction.Ignore) ? mh.point
                        : origin + dir * 16f;
                    ShrinkBeam.Play(from, end);
                    Sfx.Play(SfxId.Sad, 0.25f, 1.6f);
                }
            }
            if (In.RMBDown && zapCd <= 0)
            {
                zapCd = 1f;
                if (!solo)
                    HUD.Toast("Teamwork! Someone zaps YOU, then carries you to the tank. (Self-diving is for solo play.)", ToastKind.Info);
                else if (aimTank != null)
                {
                    int tid = aimTank.id;
                    if (vm != null) vm.Kick(0.9f);
                    Cmd(w => w.B(TF.Cmd.Tiny).B(1).U(0).I(tid).F(0));
                }
                else HUD.Toast("Aim at a tank to dive into it.", ToastKind.Info);
            }
            return In.LMB;
        }

        /// <summary>Picking a tiny player up off the floor (empty hands, or with the shrink ray out). True if it took the input.</summary>
        bool TinyPickUpdate(PropRt held, int carry, Vector3 origin, Vector3 dir)
        {
            if (held != null || carry >= 0 || (tool != ToolId.Hands && tool != ToolId.Shrink)) return false;
            var p = PlayerOnRay(origin, dir, 2.8f, true);
            if (p == null) return false;
            aimPlayer = p;
            targetName = p.PlayerName + " (tiny)";
            prompt = "[E] Pick up " + p.PlayerName + (tool == ToolId.Shrink ? "   [LMB] Zap back to full size" : "");
            if (In.Down(Key.E))
            {
                ulong id = p.OwnerClientId;
                Cmd(w => w.B(TF.Cmd.Tiny).B(2).U(id).I(0).F(0));
                if (vm != null) vm.Grab();
                SetTool(ToolId.Hands);
                return true;
            }
            return tool == ToolId.Hands; // the gun keeps its own LMB
        }

        /// <summary>Carrying a tiny friend: drop them into a tank or put them down.</summary>
        bool TinyCarryUpdate(ulong carried)
        {
            if (tool != ToolId.Hands) SetTool(ToolId.Hands);
            var cp = NetPlayer.Get(carried);
            string nm = cp != null ? cp.PlayerName : "your friend";
            prompt2 = "[G] Put " + nm + " down   [RMB] Throw " + nm;
            if (In.RMBDown)
            {
                Cmd(w => w.B(TF.Cmd.Tiny).B(8).U(carried).I(-1).F(0));
                if (vm != null) vm.Grab();
                return false;
            }
            if (aimTank != null && aimTank.v != null)
            {
                targetName = "Tank";
                if (!aimTank.Land && aimTank.level < 0.15f) prompt = "No water to swim in!";
                else
                {
                    prompt = "[E] Drop " + nm + (aimTank.Land ? " in there. They'd make a nice snack!" : " into the tank");
                    if (In.Down(Key.E))
                    {
                        int tid = aimTank.id;
                        Cmd(w => w.B(TF.Cmd.Tiny).B(3).U(carried).I(tid).F(0));
                        if (vm != null) vm.Grab();
                    }
                }
            }
            else { targetName = nm + " (in your hand)"; prompt = "Carry them to a tank"; }
            return false;
        }

        static float TierMul(ToolId t)
        {
            int tier = t == ToolId.Hands ? 1 : Meta.I.ToolTier(t);
            return tier >= 3 ? 1.8f : tier == 2 ? 1.35f : 1f;
        }

        /// <summary>Tools a tiny diver can take into a tank.</summary>
        public static bool TinyToolOk(ToolId t) => t == ToolId.Hands || t == ToolId.Pickaxe || t == ToolId.Sponge || t == ToolId.Brush
            || t == ToolId.GravelVac;

        /// <summary>How a tool works at tiny size: scrub radius / strength, which surfaces, crust damage per chip,
        /// whether it gets snails off.</summary>
        struct TinyTool { public float rad, str, chip, pull; public bool glass, decor, gravel; public string verb; }

        static TinyTool TinyStats(ToolId t)
        {
            // radii match the tiny tool in the diver's hand (a texel or two of the glass dirt), not the full-size one
            switch (t)
            {
                case ToolId.Sponge:
                    return new TinyTool { rad = 0.009f, str = 230, chip = 0f, pull = 0f, glass = true, decor = true, verb = "Wipe" };
                case ToolId.Brush:
                    return new TinyTool { rad = 0.0085f, str = 255, chip = 0.3f, pull = 1.6f, glass = true, decor = true, gravel = true,
                        verb = "Brush" };
                case ToolId.GravelVac:
                    return new TinyTool { rad = 0.013f, str = 230, chip = 0f, pull = 3f, gravel = true, verb = "Vacuum" };
                case ToolId.Pickaxe: return new TinyTool { rad = 0f, str = 0, chip = 0f, pull = 0.8f, verb = "" };
                default:
                    return new TinyTool { rad = 0.006f, str = 130, chip = 0f, pull = 1f, glass = true, decor = true, gravel = true,
                        verb = "Scrub" };
            }
        }

        /// <summary>The pickaxe swings (a chunk flies off the crust each time it lands), the drill grinds steadily.</summary>
        void PickWork(GrowthRt g, bool drill, float dt)
        {
            if (tinyWorkId != g.id) { tinyWorkId = g.id; tinyWorkT = 0; }
            int gid = g.id;
            if (drill)
            {
                Drilling = true;
                tinyWorkT += dt * 1.3f; // 2.6 hp a second
                drillSfxT -= dt;
                if (drillSfxT <= 0) { drillSfxT = 0.08f; Sfx.Play(SfxId.Pump, 0.16f, Random.Range(2.5f, 2.9f)); }
                if (Random.value < 0.5f)
                {
                    Fx.Scale = 0.22f;
                    Fx.Dust(g.v.Centre, (PlayerController.Cam.transform.position - g.v.Centre).normalized, new Color(0.92f, 0.9f, 0.82f),
                        1);
                    Fx.Scale = 1f;
                }
                CamShake.Add(0.012f);
                while (tinyWorkT >= 0.25f)
                {
                    tinyWorkT -= 0.25f;
                    Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(0.5f));
                    g.v.Chip(0.5f, Random.value < 0.6f);
                }
                return;
            }
            float before = PickPhase;
            if (before <= 0f) PickCount++;
            PickPhase += dt / PickSwing.Time;
            if (before < PickHit && PickPhase >= PickHit)
            {
                Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(PickSwing.Damage));
                g.v.Chip(PickSwing.Damage, true);
                CamShake.Add(0.13f);
                Sfx.Play(SfxId.Clack, 0.7f, Random.Range(1.05f, 1.3f));
                Sfx.Play(SfxId.Bonk, 0.55f, Random.Range(1.2f, 1.7f));
                Fx.Scale = 0.16f;
                Fx.Stars(g.v.Centre, 4);
                Fx.Scale = 1f;
                PadCursor.Rumble(0.25f, 0.08f);
            }
            PickNoise(before);
            if (PickPhase >= 1f)
            {
                PickPhase = Mathf.Max(0.001f, PickPhase - 1f);
                PickCount++;
            }
        }

        /// <summary>Down it whistles, out it squeaks.</summary>
        static void PickNoise(float before)
        {
            if (before < PickSwing.Top && PickPhase >= PickSwing.Top) Sfx.Play(SfxId.Whoosh, 0.35f, 1.8f);
            if (before < PickSwing.Loose && PickPhase >= PickSwing.Loose) Sfx.Play(SfxId.Squeak, 0.3f, Random.Range(1.3f, 1.7f));
        }

        /// <summary>The tiny cleaning tool on the surface it works (like outside), with the diver's own arm reaching to it.</summary>
        void PoseTinyTool(Vector3 p, Vector3 n, Transform cam, float U)
        {
            float S = PlayerController.I != null ? PlayerController.I.TinyS : World.TinyScale;
            var want = tool == ToolId.Brush ? WorldTool.HandBrushId : tool;
            EnsureWorldTool(want, S);
            wt.Show(true);
            float a = Time.time * 14f;
            var wob = (cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a)) * 0.0035f * U;
            var axis = Vector3.up;
            switch (tool)
            {
                case ToolId.Sponge:
                    wt.SetGrime(SpongeGrime);
                    wt.PoseSurface(p + wob, n, 0.45f + Mathf.Sin(Time.time * 20f) * 0.1f);
                    break;
                case ToolId.Brush:
                    wt.PoseHandBrush(p + wob, n, cam.position, 0.55f + Mathf.Sin(Time.time * 18f) * 0.2f);
                    break;
                case ToolId.GravelVac:
                {
                    var toEye = cam.position - p;
                    toEye.y = 0;
                    axis = (Vector3.up + (toEye.sqrMagnitude > 1e-6f ? toEye.normalized : Vector3.back) * 0.6f).normalized;
                    wt.PosePole(p + wob * 0.5f + Vector3.down * 0.012f * S, n, axis, Vector3.zero, 0.55f);
                    wt.SetClog(0.4f + Mathf.Sin(Time.time * 6f) * 0.1f, Time.deltaTime);
                    break;
                }
            }
            wt.PoseArm(cam.TransformPoint(new Vector3(0.24f, -0.46f, -0.14f) * S), axis);
            engaged = true;
            np.AimPoint = p;
        }

        // ------------------------------------------------------------------ the tiny player
        struct TinyTouch
        {
            public Vector3 point, normal;
            public Collider collider;
            /// <summary>Hit on its real shape (not only on the box round it).</summary>
            public PropRt prop;
        }

        /// <summary>What a shrunk diver's tool meets: glass, floor and wall by their colliders, everything standing in the tank by its real
        /// shape (you can be inside the box round a wreck, and in front of the hollows of a rock). Who misses it closely still gets the
        /// box.</summary>
        static bool TinyHit(TankRt tank, Vector3 o, Vector3 d, float reach, out TinyTouch hit)
        {
            hit = default;
            float far = reach;
            bool any = Physics.Raycast(o, d, out var h, reach, Layers.M(Layers.Glass, Layers.Default), QueryTriggerInteraction.Ignore);
            if (any)
            {
                far = h.distance;
                hit = new TinyTouch { point = h.point, normal = h.normal, collider = h.collider };
            }
            foreach (var p in World.I.props.Values)
            {
                if (p.tank != tank.id || p.v == null || p.v.mf == null || p.v.dirt == null || p.holder != World.NoOne) continue;
                if (!p.v.Ray(o, d, far, out var at, out var n)) continue;
                far = Vector3.Distance(o, at);
                hit = new TinyTouch { point = at, normal = n, prop = p };
            }
            if (hit.prop != null) return true;
            if (!Physics.Raycast(o, d, out h, far, 1 << Layers.Prop, QueryTriggerInteraction.Ignore)) return any;
            hit = new TinyTouch { point = h.point, normal = h.normal, collider = h.collider };
            return true;
        }

        bool TinyUpdate(Transform cam, float dt)
        {
            TinyScrubbing = false;
            holdProgress = 0;
            Drilling = false;
            // finish the swing
            if ((!In.LMB || tool != ToolId.Pickaxe) && PickPhase > 0f)
            {
                PickPhase += dt / PickSwing.Time;
                if (PickPhase >= 1f) PickPhase = 0f;
            }
            var me = World.I.TinyOf(NetBoot.LocalId);
            if (me == null) return false;
            bool land = me.state == World.TinyLand;
            if (me.state != World.TinyTank && !land ? tool != ToolId.Hands : !TinyToolOk(tool)) SetTool(ToolId.Hands);
            var ts = TinyStats(tool);
            if (me.state == World.TinyCarried)
            {
                var h = NetPlayer.Get(me.holder);
                targetName = "";
                prompt = (h != null ? h.PlayerName : "Someone") + " is carrying you";
                prompt2 = "Wave at them until they drop you into a tank!";
                return false;
            }
            if (me.state == World.TinyFloor)
            {
                prompt = "You're TINY!   [Hold R] grow back";
                prompt2 = NetPlayer.All.Count > 1 ? "Or get a friend to pick you up ([E]) and drop you into a tank" : "";
                if (In.G(Key.R))
                {
                    growHoldT += dt;
                    prompt = "Growing... " + Mathf.RoundToInt(growHoldT / 0.8f * 100) + "%";
                    if (growHoldT >= 0.8f) { growHoldT = -99f; Cmd(w => w.B(TF.Cmd.Tiny).B(6).U(0).I(0).F(0)); }
                }
                else growHoldT = 0;
                return false;
            }
            // ---- swimming in a tank
            if (!World.I.tanks.TryGetValue(me.tank, out var tank) || tank.v == null) return false;
            cardTank = tank;
            var pc = PlayerController.I;
            var o = cam.position;
            var d = cam.forward;
            bool big = tank.v.Giant; // full size in a giant tank: everything a tiny diver does, times U
            float U = big ? World.FullU : 1f, reach = 0.16f * U, fxS = big ? 5f : 1f;
            // (a bed as big as a tennis court: the vac pulls in more)
            if (big) { ts.rad *= U / tank.v.K * (ts.gravel ? 3.4f : 2.6f); ts.str *= 1.4f; }
            // a snail or crust in front of you?
            GrowthRt bestG = SnailInGrip(o, U);
            float bestT = reach;
            if (bestG == null) foreach (var g in World.I.growths.Values)
            {
                if (g.tank != tank.id || g.v == null) continue;
                var c = g.v.Centre;
                float r = g.v.Radius;
                float t = Vector3.Dot(c - o, d);
                if (t < 0 || t > bestT + r) continue;
                if ((o + d * t - c).sqrMagnitude > r * r) continue;
                bestT = t;
                bestG = g;
            }
            int snails = World.I.GrowthCount(tank.id, World.Snail), crust = World.I.GrowthCount(tank.id, World.Crust);
            prompt2 = snails + crust > 0 ? "Left in here: " + (snails > 0 ? snails + " snail" + (snails > 1 ? "s" : "") : "")
                + (snails > 0 && crust > 0 ? " · " : "") + (crust > 0 ? crust + " crust" : "")
                : "No snails or crust left!";
            if (land)
            {
                if (LandUpdate(tank, o, d, dt)) return false;
            }
            // a vehicle or a treasure chest right in front of you: [E] climbs in / opens it (before climbing out: boats float at the
            // surface)
            PropRt rideT = null, chestT = null;
            RaycastHit vh = default;
            if (!big && !land && Physics.Raycast(o, d, out vh, 0.3f, 1 << Layers.Prop, QueryTriggerInteraction.Ignore))
            {
                var vp = World.I.PropAt(vh.collider);
                if (vp != null && vp.tank == tank.id && vp.holder == World.NoOne && vp.slot < 0)
                {
                    if (World.IsChest(vp)) chestT = vp;
                    else if (Rides.KindOf(vp).mode != RideMode.None && World.I.RiderOf(vp.id) == World.NoOne) rideT = vp;
                }
            }
            if (rideT != null && bestG == null)
            {
                var rk = Rides.KindOf(rideT);
                targetName = rideT.def.name;
                prompt = "[E] " + rk.verb + " the " + rideT.def.name;
                aimPoint = vh.point;
                if (In.Down(Key.E))
                {
                    int rid = rideT.id;
                    Cmd(w => w.B(TF.Cmd.Tiny).B(9).U(0).I(rid).F(0));
                    Sfx.Play(SfxId.Pick, 0.3f, 1.8f);
                    return false;
                }
            }
            if (chestT != null && bestG == null)
            {
                targetName = chestT.def.name;
                prompt = World.ChestOpen(chestT) ? "[E] Close the chest" : "[E] Open the chest";
                aimPoint = vh.point;
                if (In.Down(Key.E)) { int cid = chestT.id; Cmd(w => w.B(TF.Cmd.Chest).I(cid)); }
            }
            if (pc != null && pc.AtSurface && chestT == null)
            {
                prompt = big && tank.v.bay == null ? "[E] Climb out onto the gallery" : "[E] Climb out";
                if (In.Down(Key.E)) { Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0)); return false; }
            }
            bool pick = tool == ToolId.Pickaxe, drill = pick && Meta.I.ToolTier(ToolId.Pickaxe) >= 2;
            if (bestG != null)
            {
                bool snail = bestG.kind == World.Snail;
                float rate = snail ? (drill ? 0f : ts.pull) : ts.chip; // damage per second x 2 (0.5 per quarter second at 1)
                targetName = snail ? "Snail" : "Lime crust";
                string pickKey = "[" + (Available().IndexOf(ToolId.Pickaxe) + 1) + "]";
                if (!snail && pick) prompt = drill ? "[Hold LMB] Drill it away" : "[Hold LMB] Hack chunks off";
                else if (rate <= 0) prompt = snail
                    ? (drill ? "Not the drill! Pull snails off with your hands or the brush."
                        : "The sponge just slides off it. Hands or brush!")
                    : "Too hard for that. Hack it off with your "
                        + (Meta.I.ToolTier(ToolId.Pickaxe) >= 2 ? "drill " : "pickaxe ") + pickKey + "!";
                else prompt = snail
                    ? (tool == ToolId.GravelVac ? "[Hold LMB] Suck it up" : pick ? "[Hold LMB] Pry it off" : "[Hold LMB] Grab it")
                    : tool == ToolId.Brush ? "[Hold LMB] Scrub it off (the pickaxe is faster)"
                    : "[Hold LMB] Chip it off";
                aimPoint = bestG.v.Centre;
                if (In.LMB && pick && !snail) { PickWork(bestG, drill, dt); return true; }
                if (In.LMB && rate > 0 && snail)
                {
                    if (tool == ToolId.GravelVac) { TinyScrubbing = true; SnailVac(bestG, rate, cam, U, dt); }
                    else SnailWork(bestG, cam, U, dt);
                    return true;
                }
                if (In.LMB && rate > 0)
                {
                    if (tinyWorkId != bestG.id) { tinyWorkId = bestG.id; tinyWorkT = 0; }
                    tinyWorkT += dt * rate;
                    TinyScrubbing = true;
                    while (tinyWorkT >= 0.25f)
                    {
                        tinyWorkT -= 0.25f;
                        int gid = bestG.id;
                        Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(0.5f));
                        bestG.v.Chip();
                    }
                    return true;
                }
                tinyWorkId = -1;
                tinyWorkT = 0;
                return false;
            }
            tinyWorkId = -1;
            tinyWorkT = 0;
            if (pick)
            {
                // nothing to hack at: swing at the water (it's fun), the drill just whirs
                if (In.LMB)
                {
                    if (drill)
                    {
                        Drilling = true;
                        drillSfxT -= dt;
                        if (drillSfxT <= 0) { drillSfxT = 0.1f; Sfx.Play(SfxId.Pump, 0.08f, 2.4f); }
                    }
                    else
                    {
                        float was = PickPhase;
                        PickPhase += dt / PickSwing.Time;
                        PickNoise(was);
                        if (was <= 0f || PickPhase >= 1f) PickCount++;
                        if (PickPhase >= 1f) PickPhase -= 1f;
                    }
                }
                if (prompt.Length == 0) prompt = drill ? "Aim the drill at lime crust" : "Aim the pickaxe at lime crust (the white lumps)";
                return In.LMB;
            }
            // the glass (inside), decor and gravel: scrub with your whole body
            // the scrubbing tools reach about an arm's length (they sit on the surface, the arm stretches to them)
            if (!TinyHit(tank, o, d, reach * 0.7f, out var hit))
            {
                if (prompt.Length == 0)
                    prompt = land ? "[W/S] [A/D] walk, [Shift] run, [Space] jump"
                        : big ? "Swim: [W/S] [A/D] + mouse, [Space] up, [Ctrl] down, [Shift] fast"
                        : "Swim: [W/S] [A/D] + mouse, [Space] up, [Ctrl] down";
                return false;
            }
            DirtSurface ds = null;
            int layer = -1;
            bool ok = false;
            var pr = hit.prop != null ? hit.prop : World.I.PropAt(hit.collider);
            if (hit.prop == null && hit.collider.gameObject.layer == Layers.Glass)
            {
                ds = hit.collider.GetComponent<DirtSurface>();
                layer = ds != null && ds.layered ? 0 : -1;
                targetName = "Glass (inside)";
                ok = ts.glass;
            }
            else if (pr != null && pr.v != null && pr.v.dirt != null)
            {
                ds = pr.v.dirt;
                targetName = pr.def.name;
                ok = ts.decor;
            }
            else if (tank.v.backDirt != null && hit.collider != null && hit.collider.gameObject == tank.v.backDirt.gameObject)
            {
                ds = tank.v.backDirt;
                targetName = "Back wall";
                ok = ts.glass;
            }
            else if (tank.v.gravel != null && hit.collider != null && hit.collider.GetComponent<DirtSurface>() == tank.v.gravel)
            {
                ds = tank.v.gravel;
                targetName = "Gravel";
                ok = ts.gravel;
            }
            if (ds == null) return false;
            aimPoint = hit.point;
            if (!ok)
            {
                if (prompt.Length == 0)
                    prompt = tool == ToolId.GravelVac ? "The vac only works on the gravel (and snails)" : "This tool can't clean that";
                return false;
            }
            var local = ds.ToLocal(hit.point);
            float dirt = layer >= 0 ? ds.SampleAt(local, layer) : 1f;
            string verb = "[Hold LMB] " + ts.verb;
            if (prompt.Length == 0) prompt = verb;
            else if (pr != null && (rideT == pr || chestT == pr)) prompt += "   " + verb;
            if (!In.LMB) { tinyStampT = 0; return false; }
            TinyScrubbing = true;
            if (tool != ToolId.Hands) PoseTinyTool(hit.point, hit.normal, cam, U);
            tinyStampT += dt;
            int removed = 0;
            while (tinyStampT >= 1f / 30f)
            {
                tinyStampT -= 1f / 30f;
                // the whole tiny body rubs: a wobbly circle around the aim point
                float a = Time.time * 14f;
                var wob = ds.ToLocal(hit.point + (cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a)) * 0.0035f * U);
                removed += Stamp(ds, wob, ts.rad, Mathf.RoundToInt(ts.str * Meta.I.CleanMul * TierMul(tool)), layer);
            }
            if (removed > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removed / 600f);
                if (Random.value < 0.3f)
                {
                    Fx.Scale = 0.3f * fxS;
                    Fx.Dust(hit.point + hit.normal * 0.004f * U, hit.normal, new Color(0.32f, 0.5f, 0.22f), 2);
                    Fx.Scale = 1f;
                }
            }
            else if (dirt < 4 && Random.value < 0.05f)
            {
                Fx.Scale = 0.25f * fxS;
                Fx.Sparkle(hit.point + hit.normal * 0.004f * U, 2);
                Fx.Scale = 1f;
            }
            return true;
        }
    }
}

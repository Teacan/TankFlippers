using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The shrink ray (zap, carry, drop into a tank) and the tiny diver's controls (scrub from inside,
    /// pull snails, chip crust, climb out).</summary>
    public partial class PlayerTools
    {
        float zapCd, growHoldT, tinyWorkT, tinyStampT;
        int tinyWorkId = -1;
        /// <summary>The local player is shrunk (any tiny state).</summary>
        public static bool LocalTiny => World.I != null && World.I.TinyState(NetBoot.LocalId) != 0;
        /// <summary>The tiny diver scrubs this frame (the view model hand rubs).</summary>
        public static bool TinyScrubbing;
        /// <summary>For tests: the growth the tiny diver is working on (-1 none).</summary>
        public int TinyTarget => tinyWorkId;

        /// <summary>The other player nearest along the ray (capsule test, scaled bodies; tiny ones are easier to hit).</summary>
        NetPlayer PlayerOnRay(Vector3 o, Vector3 d, float max, bool tinyOnly)
        {
            NetPlayer best = null; float bestT = max;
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
                bestT = t; best = p;
            }
            return best;
        }

        static bool RayCapsule(Vector3 o, Vector3 d, Vector3 a, Vector3 b, float r, out float t)
        {
            // closest points between the ray and the segment, good enough for picking
            t = 0;
            var ab = b - a; var ao = o - a;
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
                prompt = st == World.TinyFloor ? "[LMB] Zap back to full size   [E] Pick up" : st != 0 ? "" : "[LMB] SHRINK " + target.PlayerName;
            }
            else if (solo && aimTank != null && aimTank.v != null) { targetName = "Tank"; prompt = "[RMB] Shrink yourself and dive in!"; prompt2 = "Snails / crust inside: " + (World.I.GrowthCount(aimTank.id)); }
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
                    var end = Physics.Raycast(origin, dir, out var mh, 16f, Layers.Aim, QueryTriggerInteraction.Ignore) ? mh.point : origin + dir * 16f;
                    ShrinkBeam.Play(from, end);
                    Sfx.Play(SfxId.Sad, 0.25f, 1.6f);
                }
            }
            if (In.RMBDown && zapCd <= 0)
            {
                zapCd = 1f;
                if (!solo) HUD.Toast("Teamwork! Someone zaps YOU, then carries you to the tank. (Self-diving is for solo play.)", ToastKind.Info);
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
        bool TinyCarryUpdate(ulong carried, float dt)
        {
            if (tool != ToolId.Hands) SetTool(ToolId.Hands);
            var cp = NetPlayer.Get(carried);
            string nm = cp != null ? cp.PlayerName : "your friend";
            prompt2 = "[G] Put " + nm + " down";
            if (aimTank != null && aimTank.v != null)
            {
                targetName = "Tank";
                if (aimTank.level < 0.15f) prompt = "No water to swim in!";
                else
                {
                    prompt = "[E] Drop " + nm + " into the tank";
                    if (In.Down(Key.E)) { int tid = aimTank.id; Cmd(w => w.B(TF.Cmd.Tiny).B(3).U(carried).I(tid).F(0)); if (vm != null) vm.Grab(); }
                }
            }
            else { targetName = nm + " (in your hand)"; prompt = "Carry them to a tank"; }
            return false;
        }

        static float TierMul(ToolId t) { int tier = t == ToolId.Hands ? 1 : Meta.I.ToolTier(t); return tier >= 3 ? 1.8f : tier == 2 ? 1.35f : 1f; }

        /// <summary>Tools a tiny diver can take into a tank.</summary>
        public static bool TinyToolOk(ToolId t) => t == ToolId.Hands || t == ToolId.Sponge || t == ToolId.Scraper || t == ToolId.Brush || t == ToolId.GravelVac;

        /// <summary>How a tool works at tiny size: scrub radius / strength, which surfaces, crust damage per chip,
        /// whether it gets snails off.</summary>
        struct TinyTool { public float rad, str, chip, pull; public bool glass, decor, gravel; public string verb; }
        static TinyTool TinyStats(ToolId t)
        {
            switch (t)
            {
                case ToolId.Sponge: return new TinyTool { rad = 0.055f, str = 120, chip = 0.2f, pull = 0f, glass = true, decor = true, verb = "Wipe" };
                case ToolId.Scraper: return new TinyTool { rad = 0.045f, str = 170, chip = 1.0f, pull = 1.6f, glass = true, verb = "Scrape" };
                case ToolId.Brush: return new TinyTool { rad = 0.05f, str = 120, chip = 0.65f, pull = 1.2f, glass = true, decor = true, gravel = true, verb = "Brush" };
                case ToolId.GravelVac: return new TinyTool { rad = 0.07f, str = 150, chip = 0f, pull = 3f, gravel = true, verb = "Vacuum" };
                default: return new TinyTool { rad = 0.034f, str = 60, chip = 0.5f, pull = 1f, glass = true, decor = true, gravel = true, verb = "Scrub" };
            }
        }

        // ------------------------------------------------------------------ the tiny player
        bool TinyUpdate(Transform cam, float dt)
        {
            TinyScrubbing = false;
            var me = World.I.TinyOf(NetBoot.LocalId);
            if (me == null) return false;
            if (me.state != World.TinyTank ? tool != ToolId.Hands : !TinyToolOk(tool)) SetTool(ToolId.Hands);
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
                if (In.G(Key.R)) { growHoldT += dt; prompt = "Growing... " + Mathf.RoundToInt(growHoldT / 0.8f * 100) + "%"; if (growHoldT >= 0.8f) { growHoldT = -99f; Cmd(w => w.B(TF.Cmd.Tiny).B(6).U(0).I(0).F(0)); } }
                else growHoldT = 0;
                return false;
            }
            // ---- swimming in a tank
            if (!World.I.tanks.TryGetValue(me.tank, out var tank) || tank.v == null) return false;
            cardTank = tank;
            var pc = PlayerController.I;
            var o = cam.position; var d = cam.forward;
            const float reach = 0.16f;
            // a snail or crust in front of you?
            GrowthRt bestG = null; float bestT = reach;
            foreach (var g in World.I.growths.Values)
            {
                if (g.tank != tank.id || g.v == null) continue;
                var c = g.v.Centre; float r = g.v.Radius;
                float t = Vector3.Dot(c - o, d);
                if (t < 0 || t > bestT + r) continue;
                if ((o + d * t - c).sqrMagnitude > r * r) continue;
                bestT = t; bestG = g;
            }
            int snails = World.I.GrowthCount(tank.id, World.Snail), crust = World.I.GrowthCount(tank.id, World.Crust);
            prompt2 = snails + crust > 0 ? "Left in here: " + (snails > 0 ? snails + " snail" + (snails > 1 ? "s" : "") : "") + (snails > 0 && crust > 0 ? " · " : "") + (crust > 0 ? crust + " crust" : "")
                                         : "No snails or crust left!";
            if (pc != null && pc.AtSurface)
            {
                prompt = "[E] Climb out";
                if (In.Down(Key.E)) { Cmd(w => w.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0)); return false; }
            }
            if (bestG != null)
            {
                bool snail = bestG.kind == World.Snail;
                float rate = snail ? ts.pull : ts.chip; // damage per second x 2 (0.5 per quarter second at 1)
                targetName = snail ? "Snail" : "Lime crust";
                if (rate <= 0) prompt = snail ? "The sponge just slides off it. Hands, scraper or brush!" : "That won't touch it. Try the scraper!";
                else prompt = snail ? (tool == ToolId.GravelVac ? "[Hold LMB] Suck it up" : "[Hold LMB] Pull it off") : tool == ToolId.Scraper ? "[Hold LMB] Scrape it off" : "[Hold LMB] Chip it off";
                aimPoint = bestG.v.Centre;
                if (In.LMB && rate > 0)
                {
                    if (tinyWorkId != bestG.id) { tinyWorkId = bestG.id; tinyWorkT = 0; }
                    tinyWorkT += dt * rate;
                    if (snail) bestG.v.Pull(Mathf.Clamp01(tinyWorkT / 0.5f));
                    TinyScrubbing = true;
                    while (tinyWorkT >= 0.25f)
                    {
                        tinyWorkT -= 0.25f;
                        int gid = bestG.id;
                        Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(0.5f));
                        if (!snail) bestG.v.Chip();
                        else Sfx.Play(tool == ToolId.GravelVac ? SfxId.Pump : SfxId.Tug, 0.4f, 1.8f);
                    }
                    return true;
                }
                tinyWorkId = -1; tinyWorkT = 0;
                return false;
            }
            tinyWorkId = -1; tinyWorkT = 0;
            // the glass (inside), decor and gravel: scrub with your whole body
            if (!Physics.Raycast(o, d, out var hit, reach, Layers.M(Layers.Glass, Layers.Prop, Layers.Default), QueryTriggerInteraction.Ignore)) { if (prompt.Length == 0) prompt = "Swim: [W/S] [A/D] + mouse, [Space] up, [Ctrl] down"; return false; }
            DirtSurface ds = null; int layer = -1; bool ok = false;
            var pr = World.I.PropAt(hit.collider);
            if (hit.collider.gameObject.layer == Layers.Glass) { ds = hit.collider.GetComponent<DirtSurface>(); layer = ds != null && ds.layered ? 0 : -1; targetName = "Glass (inside)"; ok = ts.glass; }
            else if (pr != null && pr.v != null && pr.v.dirt != null) { ds = pr.v.dirt; targetName = pr.def.name; ok = ts.decor; }
            else if (tank.v.gravel != null && hit.collider.GetComponent<DirtSurface>() == tank.v.gravel) { ds = tank.v.gravel; targetName = "Gravel"; ok = ts.gravel; }
            if (ds == null) return false;
            aimPoint = hit.point;
            if (!ok) { if (prompt.Length == 0) prompt = tool == ToolId.GravelVac ? "The vac only works on the gravel (and snails)" : "This tool can't clean that"; return false; }
            var local = ds.ToLocal(hit.point);
            float dirt = layer >= 0 ? ds.SampleAt(local, layer) : 1f;
            if (prompt.Length == 0) prompt = "[Hold LMB] " + ts.verb;
            if (!In.LMB) { tinyStampT = 0; return false; }
            TinyScrubbing = true;
            tinyStampT += dt;
            int removed = 0;
            while (tinyStampT >= 1f / 30f)
            {
                tinyStampT -= 1f / 30f;
                // the whole tiny body rubs: a wobbly circle around the aim point
                float a = Time.time * 14f;
                var wob = ds.ToLocal(hit.point + (cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a)) * 0.012f);
                removed += Stamp(ds, wob, ts.rad, Mathf.RoundToInt(ts.str * Meta.I.CleanMul * TierMul(tool)), layer);
            }
            if (removed > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removed / 600f);
                if (Random.value < 0.3f) { Fx.Scale = 0.3f; Fx.Dust(hit.point + hit.normal * 0.004f, hit.normal, new Color(0.32f, 0.5f, 0.22f), 2); Fx.Scale = 1f; }
            }
            else if (dirt < 4 && Random.value < 0.05f) { Fx.Scale = 0.25f; Fx.Sparkle(hit.point + hit.normal * 0.004f, 2); Fx.Scale = 1f; }
            return true;
        }
    }
}

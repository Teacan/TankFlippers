using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Sponge, brush and gravel vac: contact with the glass, strokes, grime and how it all feels.</summary>
    public partial class PlayerTools
    {
        // ================================================================== CLEANING
        // sticky contact (see CleanUpdate)
        DirtSurface stickSurf;
        Collider stickCol;
        Vector3 stickPoint, stickNormal;
        int stickLayer;
        TankRt stickTank;
        float stickAt;
        Vector3 contactVel;
        bool scrubbedLast, spongeBoth;
        float engageLen;
        Vector3 leashPoint;
        const float PondReach = 2.0f; // hand tools on pond walls: the walls are below your waist, you bend down
        static bool ContactTool(ToolId t) => t == ToolId.Sponge || t == ToolId.Brush || t == ToolId.GravelVac;

        /// <summary>The ray meets this pane from inside the tank (over the rim, or standing in it).</summary>
        static bool FromInside(DirtSurface ds, Vector3 p, Vector3 dir) => Vector3.Dot(TankView.GlassOutward(ds, p), dir) > 0.02f;

        /// <summary>What a cleaning tool would touch this frame, and how hard.</summary>
        struct Touch
        {
            public DirtSurface surf;
            public int layer; // of a pane: 0 inside, 1 outside; -1 = not a pane
            public Vector3 point, normal;
            public float radius, maxDist;
            public int strength;
            public bool tooFar, wrongSide;
            public PropRt behindGlass; // dirty decor the brush can't get at from out here
            public TankRt tank;
        }

        bool CleanUpdate(in Aim aim, float dt)
        {
            int tier = Meta.I.ToolTier(tool);
            float tierMul = Meta.TierPower(tier) * Meta.I.CleanMul;
            var to = new Touch { layer = -1, point = aimPoint, normal = -aim.dir, radius = 0.07f, strength = 24, maxDist = 2.6f,
                tank = aimTank };
            switch (tool)
            {
                case ToolId.Sponge: AimSponge(aim, tier, tierMul, ref to); break;
                case ToolId.Brush: AimBrush(aim, tier, tierMul, ref to); break;
                case ToolId.GravelVac: AimVac(aim, tier, tierMul, ref to); break;
                case ToolId.Washer: AimWasher(aim, tier, tierMul, ref to); break;
            }
            // sticky contact: while LMB keeps a contact tool on a surface, sweeping past its edge (or across a fish or a
            // plant in the way) keeps the tool on that surface, sliding along the edge, instead of dropping the stroke.
            // A stroke never hops onto another surface either (from the front pane onto a side pane, the gravel, a rock):
            // you let go of LMB to move on.
            if (ContactTool(tool) && In.LMB) StickToSurface(aim.origin, aim.dir, ref to);
            else { stickSurf = null; stickCol = null; }
            bool contact = ContactTool(tool);
            // Magnet Sponge: on a tank pane its inside pad follows through the glass, both sides get the stroke
            spongeBoth = tool == ToolId.Sponge && tier >= 3 && to.surf != null && to.surf.layered && to.layer == 1;
            bool full = tool == ToolId.Sponge && SpongeFull;
            bool clogged = tool == ToolId.GravelVac && vacClog >= 1f;
            ShowTouch(to, contact, full);
            if (tool == ToolId.Sponge)
            {
                // the grime itself is a bar on the sponge's hotbar slot; nag only once it really slows you down
                if (SpongePrompt() is string sp) prompt2 = Lines(prompt2, sp);
            }
            if (clogged) prompt = "Clogged with gravel! Let go of LMB to drop it back";

            if (tool != ToolId.Washer) washTank = null;
            if (washTank != null && to.surf == null) ShowWashTank();
            bool active = In.LMB && !(tool == ToolId.Sponge && wringing);
            if (active && tool == ToolId.Washer) { SprayFx(12f); CamShake.Add(dt * 0.25f); }
            if (active && washTank != null && washTank.level < 0.999f) TopUp(dt, tier);

            // ---- the tool is in the world, touching the surface
            if (contact && active && to.surf != null) PressOn(dt, aim.origin, to, clogged);
            else { lastContactValid = false; contactSpeed = 0; }
            if (active && tool == ToolId.GravelVac && aimTank != null && to.surf != null && !clogged)
            {
                waterTank = aimTank.id;
                waterAcc -= dt * 0.006f;
                murkAcc -= dt * 0.02f;
            }
            if (active && tool == ToolId.Brush && to.surf != null && to.tank != null && to.tank.level > 0.3f && contactSpeed > 0.1f)
            {
                waterTank = to.tank.id;
                murkAcc += dt * 0.004f;
            }
            if (!active || to.surf == null || clogged) { lastValid = false; return active; }
            // how hard the player is actually scrubbing (contact tools only clean while moving)
            float rub = contact ? Mathf.Lerp(0.12f, 1.4f, Mathf.Clamp01(contactSpeed / 0.45f)) : 1f;
            float eff = tool == ToolId.Sponge ? SpongeEff : tool == ToolId.GravelVac ? 1f - 0.3f * vacClog : 1f;
            int str = Mathf.Max(1, Mathf.RoundToInt(to.strength * rub * eff));
            int removedTotal = Rub(to.surf, to.surf.ToLocal(to.point), to.radius, str, to.layer, spongeBoth, full, dt, out int smeared);
            if (tool == ToolId.GravelVac) ClogVac(dt, tier);
            if (removedTotal > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removedTotal / 800f);
                if (tool == ToolId.Sponge) SoakSponge(to.surf, removedTotal, tier, 1f);
            }
            else if (smeared > 0) SmearFx(to.point, to.normal, smeared);
            return true;
        }

        /// <summary>The sponge: the outside of the glass, both sides of a pond's rim, and things that got dirty.</summary>
        void AimSponge(in Aim aim, int tier, float tierMul, ref Touch to)
        {
            to.radius = tier >= 2 ? 0.1f : 0.08f;
            to.strength = Mathf.RoundToInt(22 * tierMul);
            to.maxDist = 1.45f;
            if (aim.hitG)
            {
                var ds = aim.hg.collider.GetComponent<DirtSurface>();
                var pr = World.I.PropAt(aim.hg.collider);
                bool ok = false;
                if (ds != null && ds.layered)
                {
                    var st = World.I.TankOf(aim.hg.collider);
                    bool pw = st != null && st.v.spec.Pond;
                    // (over the rim you look at a pane's inside: the smudges are on the other side of the glass)
                    if (!pw && FromInside(ds, aim.hg.point, aim.dir)) to.wrongSide = true;
                    else
                    {
                        to.surf = ds;
                        to.layer = pw ? 0 : 1;
                        if (pw) to.maxDist = PondReach;
                        ok = true;
                    }
                }
                else if (pr != null && pr.v.dirt != null && (pr.tank < 0 || pr.slot >= 0))
                {
                    to.surf = pr.v.dirt;
                    to.strength = Mathf.RoundToInt(to.strength * 0.8f);
                    ok = true;
                }
                if (ok && aim.hg.distance > to.maxDist)
                {
                    to.surf = null;
                    to.layer = -1;
                    to.tooFar = true;
                }
                if (to.surf != null) { to.point = aim.hg.point; to.normal = aim.hg.normal; }
            }
        }

        /// <summary>Decor in a tank can only be scrubbed from in there (shrunk), or where no glass is in the way (a pond, out of the
        /// tank): from outside the brush would jump off the pane onto every rock behind it.</summary>
        static bool DecorInReach(PropRt p)
        {
            if (p.tank < 0 || p.slot >= 0 || LocalTiny) return true;
            return World.I.tanks.TryGetValue(p.tank, out var t) && t.v != null && t.v.spec.Pond;
        }

        /// <summary>The brush: the inside of the glass first, then a sculpted back wall; decor see <see cref="DecorInReach"/>.</summary>
        void AimBrush(in Aim aim, int tier, float tierMul, ref Touch to)
        {
            // long handle: reaches across a pond (and into a deep venue tank)
            to.radius = 0.06f;
            to.strength = Mathf.RoundToInt(22 * tierMul);
            to.maxDist = aimTank != null && aimTank.v.spec.Pond ? 3.0f : 2.4f + (aimTank != null ? aimTank.v.DeepReach : 0f);
            // algae on the pane in front of you comes first: only through clean glass do you get at what stands behind it
            bool algae = aim.hitG && aim.hg.distance < to.maxDist && aim.hg.collider.GetComponent<DirtSurface>() is DirtSurface gd
                && gd.layered
                && gd.SampleAt(gd.ToLocal(aim.hg.point), 0) > 40
                && !(stickSurf != null && In.LMB && !stickSurf.layered);
            if (aim.hitN && !algae)
            {
                var pr = World.I.PropAt(aim.hn.collider);
                if (pr != null && pr.v.dirt != null && DecorInReach(pr))
                {
                    if (aim.hn.distance <= to.maxDist)
                    {
                        to.surf = pr.v.dirt;
                        to.point = aim.hn.point;
                        to.normal = aim.hn.normal;
                        if (pr.tank >= 0) World.I.tanks.TryGetValue(pr.tank, out to.tank);
                    }
                    else to.tooFar = true;
                }
                else if (pr != null && pr.v.dirt != null && pr.v.dirt.Clean01 < 0.97f && pr.tank >= 0) to.behindGlass = pr;
            }
            // a sculpted back wall grows algae like the glass it stands in front of
            if (to.surf == null && aim.hitN && !algae && World.I.TankOf(aim.hn.collider) is TankRt bt && bt.v != null
                && bt.v.backDirt != null
                && aim.hn.collider.gameObject == bt.v.backDirt.gameObject)
            {
                if (aim.hn.distance <= to.maxDist)
                {
                    to.surf = bt.v.backDirt;
                    to.point = aim.hn.point;
                    to.normal = aim.hn.normal;
                    to.tank = bt;
                    to.radius = tier >= 3 ? 0.095f : tier == 2 ? 0.085f : 0.072f;
                    to.strength = Mathf.RoundToInt(26 * tierMul);
                }
                else to.tooFar = true;
            }
            if (to.surf == null && aim.hitG)
            {
                PickGlass(aim.origin, aim.dir, 0, to.maxDist, out var gs, out var gp);
                if (gs != null)
                {
                    var outward = TankView.GlassOutward(gs, gp);
                    to.surf = gs;
                    to.layer = 0;
                    to.normal = -outward;
                    to.point = gp - outward * 0.013f;
                    // the inside of the glass is the brush's main job: a wide, firm stroke
                    to.radius = tier >= 3 ? 0.095f : tier == 2 ? 0.085f : 0.072f;
                    to.strength = Mathf.RoundToInt(26 * tierMul);
                    to.tank = World.I.TankOf(gs.GetComponent<Collider>());
                }
            }
        }

        /// <summary>The gravel vac: the floor, also under rocks and plants.</summary>
        void AimVac(in Aim aim, int tier, float tierMul, ref Touch to)
        {
            to.radius = tier >= 3 ? 0.11f : tier == 2 ? 0.09f : 0.07f;
            to.strength = Mathf.RoundToInt(20 * tierMul);
            to.maxDist = 2.4f + (aimTank != null && aimTank.v != null ? aimTank.v.DeepReach : 0f);
            if (aim.hitN)
            {
                var ds = aim.hn.collider.GetComponent<DirtSurface>();
                var t = World.I.TankOf(aim.hn.collider);
                if (ds != null && t != null && ds == t.v.gravel)
                {
                    if (aim.hn.distance <= to.maxDist)
                    {
                        to.surf = ds;
                        to.point = aim.hn.point;
                        to.normal = Vector3.up;
                        to.tank = t;
                    }
                    else to.tooFar = true;
                }
            }
            // rocks, plants and fish in the way: the vac works the gravel under them (it used to vanish)
            if (to.surf == null && !to.tooFar && aimTank != null && aimTank.v.gravel != null)
            {
                var gc = aimTank.v.gravel.GetComponent<Collider>();
                if (gc != null && gc.Raycast(new Ray(aim.origin, aim.dir), out var gh, to.maxDist))
                {
                    to.surf = aimTank.v.gravel;
                    to.point = gh.point;
                    to.normal = Vector3.up;
                    to.tank = aimTank;
                }
            }
        }

        /// <summary>The pressure washer: reaches far, and sprays whoever stands in the way.</summary>
        void AimWasher(in Aim aim, int tier, float tierMul, ref Touch to)
        {
            to.radius = tier >= 2 ? 0.16f : 0.12f;
            to.strength = Mathf.RoundToInt(30 * tierMul);
            to.maxDist = 6.5f;
            if (aim.hitN && aim.hn.distance < to.maxDist)
            {
                var pr = World.I.PropAt(aim.hn.collider);
                bool drainedTank = aimTank != null && aimTank.level < 0.15f;
                var ds = aim.hn.collider.GetComponent<DirtSurface>();
                if (pr != null && pr.v.dirt != null && (pr.tank < 0 || drainedTank || pr.slot >= 0))
                {
                    to.surf = pr.v.dirt;
                    to.point = aim.hn.point;
                }
                else if (ds != null && drainedTank && aimTank != null && (ds == aimTank.v.gravel || ds == aimTank.v.backDirt))
                {
                    to.surf = ds;
                    to.point = aim.hn.point;
                }
            }
            if (to.surf == null && aim.hitG && aim.hg.distance < to.maxDist)
            {
                var ds = aim.hg.collider.GetComponent<DirtSurface>();
                if (ds != null && ds.layered)
                {
                    to.surf = ds;
                    to.point = aim.hg.point;
                    to.layer = 1;
                    var t = World.I.TankOf(aim.hg.collider);
                    if (t != null && (t.v.spec.Pond || t.level < 0.15f && ds.SampleAt(ds.ToLocal(to.point), 1) < 10)) to.layer = 0;
                    else if (FromInside(ds, to.point, aim.dir))
                    {
                        if (t != null && t.level < 0.15f) to.layer = 0;
                        else { to.surf = null; to.layer = -1; }
                    }
                }
            }
            if (to.surf != null)
            {
                // close up: a tight, strong jet; far away: wide and weak
                float k = Mathf.InverseLerp(0.6f, 6.5f, Vector3.Distance(aim.origin, to.point));
                to.radius *= Mathf.Lerp(0.65f, 1.6f, k);
                to.strength = Mathf.RoundToInt(to.strength * Mathf.Lerp(1.5f, 0.35f, k));
            }
            washTank = OpenTop(aim.origin, aim.dir, to.maxDist, out washAt);
            if (aimPlayer != null && aimPlayer != np && In.LMB && gagCd <= 0)
            {
                gagCd = 0.3f;
                ulong id = aimPlayer.OwnerClientId;
                Cmd(w => w.B(TF.Cmd.Spray).U(id).F(1.6f));
            }
            if (aimNpc != null && In.LMB && gagCd <= 0) { gagCd = 0.3f; NpcGag(aimNpc, NpcHit.Wash); }
        }

        /// <summary>Sticky contact: the tool stays on the surface it started on, sliding along its edge.</summary>
        void StickToSurface(Vector3 origin, Vector3 dir, ref Touch to)
        {
            if ((to.surf == null || (stickSurf != null && to.surf != stickSurf)) && stickSurf != null && stickSurf.isActiveAndEnabled
                && Time.time - stickAt < 0.75f)
            {
                var ray = new Ray(origin, dir);
                Vector3 p;
                bool wall = stickTank != null && stickSurf == stickTank.v.backDirt;
                if (wall)
                {
                    // the rugged back wall: slide across its general plane, then feel for the rock under the brush
                    var back = stickTank.v.transform.forward;
                    var plane = new Plane(back, stickPoint);
                    p = plane.Raycast(ray, out var enter) && enter < to.maxDist + 0.6f ? ray.GetPoint(enter) : stickPoint;
                    if (stickCol != null
                        && stickCol.Raycast(new Ray(p + back * 0.25f * stickTank.v.K, -back), out var wh, 0.6f * stickTank.v.K))
                    {
                        p = wh.point;
                        stickNormal = Vector3.Slerp(stickNormal, wh.normal, 0.35f);
                    }
                    else p = stickPoint;
                }
                else if (stickCol is BoxCollider || stickSurf.layered || stickSurf == (stickTank != null ? stickTank.v.gravel : null))
                {
                    // flat surfaces: follow the aim across the surface's plane, then clamp onto it
                    var plane = new Plane(stickNormal, stickPoint);
                    p = plane.Raycast(ray, out var enter) && enter < to.maxDist + 0.6f ? ray.GetPoint(enter) : stickPoint;
                }
                else p = ray.GetPoint(Vector3.Dot(stickPoint - origin, dir)); // round things: the aim point nearest the last contact
                if (stickCol is MeshCollider mc && !mc.convex)
                {
                    if (!wall && mc.Raycast(new Ray(p + stickNormal * 0.2f, -stickNormal), out var bh, 0.4f)) p = bh.point;
                } // (ClosestPoint only knows convex shapes)
                else if (stickCol != null) p = stickCol.ClosestPoint(p);
                if ((p - stickPoint).magnitude < 0.5f)
                {
                    to.surf = stickSurf;
                    to.layer = stickLayer;
                    to.normal = stickNormal;
                    to.tank = stickTank;
                    to.point = p;
                    to.tooFar = false;
                }
            }
            if (to.surf != null)
            {
                if (stickSurf != to.surf) stickCol = to.surf.GetComponent<Collider>();
                stickSurf = to.surf;
                stickPoint = to.point;
                stickNormal = to.normal;
                stickLayer = to.layer;
                stickTank = to.tank;
                stickAt = Time.time;
            }
        }

        /// <summary>What the HUD says about the surface under the tool.</summary>
        void ShowTouch(Touch to, bool contact, bool full)
        {
            // HUD info
            if (to.surf != null)
            {
                bool pondLabel = to.surf.label.StartsWith("Pond");
                targetName =
                    to.surf.label + (pondLabel ? ""
                        : spongeBoth ? " (outside + inside)"
                        : to.layer == 0 && to.surf.layered ? " (inside)"
                        : to.layer == 1 ? " (outside)"
                        : "");
                targetClean = spongeBoth ? Mathf.Min(to.surf.LayerClean01(0), to.surf.LayerClean01(1))
                    : to.surf.layered && to.layer >= 0 ? to.surf.LayerClean01(to.layer)
                    : to.surf.Clean01;
                if (highlighted != to.surf)
                {
                    if (highlighted) highlighted.SetHighlight(0);
                    highlighted = to.surf;
                }
                to.surf.SetHighlight(0.5f);
                if (contact)
                    prompt = In.LMB
                        ? "Move the mouse to " + (tool == ToolId.GravelVac ? "work the gravel" : full ? "smear it around" : "scrub")
                        : "[Hold LMB] " + (tool == ToolId.GravelVac ? "Push the vac into the gravel" : "Press it on and scrub");
                else prompt = "[LMB] Blast";
                if (to.behindGlass != null && !In.LMB)
                    prompt2 = Lines(prompt2, "The " + to.behindGlass.def.name + " is dirty: shrink in to scrub it, or take it out");
            }
            else
            {
                if (highlighted) { highlighted.SetHighlight(0); highlighted = null; }
                // the how-to text lives above the hotbar (HUD.toolHint); here only what matters right now
                prompt = to.tooFar ? "Step closer, you can't reach from here"
                    : to.wrongSide ? "The sponge is for the outside: walk round the tank"
                    : "";
                if (to.wrongSide) targetName = "Glass (inside)";
                if (aimTank != null) prompt2 = TankInfo(aimTank);
            }
        }

        void ShowWashTank()
        {
            targetName = TankWord(washTank);
            prompt = washTank.Land ? "[Hold LMB] Rain (from a safe distance)"
                : washTank.level >= 0.999f ? "It's full"
                : "[Hold LMB] Spray tap water in (slow, FRESH)";
            prompt2 = Lines(TankInfo(washTank),
                washTank.type == Water.Salt && washTank.level > 0.06f
                    ? "<color=#ff9a40>Fresh water into a SALT tank makes it brackish!</color>"
                    : "");
        }

        /// <summary>The washer's jet goes in over the rim: a slow top-up with tap water, stirring the surface.</summary>
        void TopUp(float dt, int tier)
        {
            // the jet goes in over the rim: a slow top-up with tap water, stirring the surface
            if (waterTank != washTank.id && waterTank >= 0) { waterAcc = 0; murkAcc = 0; }
            waterTank = washTank.id;
            washFill = true;
            waterAcc += dt * (tier >= 2 ? 0.009f : 0.006f) * Meta.I.HoseMul;
            var wsurf = washTank.v.LocalToWorld(new Vector3(0, washTank.v.WaterTopLocal, 0));
            wsurf.x = washAt.x;
            wsurf.z = washAt.z;
            if (washTank.Land)
            {
                if (Random.value < dt * 9) MistInside(washTank.v, washTank.v.WorldToLocal(wsurf));
            }
            else if (Random.value < dt * 14) Fx.Splash(wsurf + Random.insideUnitSphere * 0.06f, Vector3.up, 2);
            if (!washTank.Land && Random.value < dt * 6) Fx.Bubbles(wsurf + Vector3.down * 0.08f, 2);
        }

        /// <summary>The tool is in the world, touching the surface.</summary>
        void PressOn(float dt, Vector3 origin, Touch to, bool clogged)
        {
            engaged = true;
            handMode = true;
            handMax = tool == ToolId.Brush || tool == ToolId.GravelVac ? new Vector2(10f, 8f) : new Vector2(8f, 6f);
            // while scrubbing you stay at the surface: walking away is held at the distance you started from
            // (sideways is free, the contact slides along with you)
            if (PlayerController.I != null)
            {
                var feet = PlayerController.I.transform.position;
                var off = to.point - feet;
                off.y = 0;
                if (!scrubbedLast) engageLen = Mathf.Max(0.55f, off.magnitude + 0.12f);
                else
                {
                    // the contact sliding away (sweeping the vac or a brush far left / right) lengthens the leash:
                    // only walking away is held, the tool moving never drags you after it
                    var prev = leashPoint - feet;
                    prev.y = 0;
                    float grow = off.magnitude - prev.magnitude;
                    if (grow > 0) engageLen += grow;
                }
                leashPoint = to.point;
                PlayerController.I.SetLeash(new Vector3(to.point.x, feet.y, to.point.z), engageLen);
            }
            if (lastContactValid)
                contactSpeed = Mathf.Lerp(contactSpeed, (to.point - lastContact).magnitude / Mathf.Max(dt, 0.001f),
                    1 - Mathf.Exp(-14f * dt));
            else contactSpeed = 0;
            contactVel =
                lastContactValid ? Vector3.Lerp(contactVel, (to.point - lastContact) / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-14f * dt))
                    : Vector3.zero;
            lastContact = to.point;
            lastContactValid = true;
            if (tool == ToolId.Sponge && PlayerController.I != null) PlayerController.I.LeanTo = to.point;
            PoseContact(to.point, to.normal, to.tank, origin, dt);
            bool wet = to.tank != null && to.tank.v != null && tool != ToolId.Sponge && to.point.y < to.tank.v.WaterTopWorld;
            bool cleanHere = to.surf.SampleAt(to.surf.ToLocal(to.point), Mathf.Max(0, to.layer)) < 8;
            ToolFx.Work(tool, to.point, to.normal, contactVel, cleanHere, SpongeGrime, wet, dt, true, 1f, to.surf);
            wt.Work(tool == ToolId.GravelVac ? (clogged ? 0f : 1f) : Mathf.Clamp01(contactSpeed / 0.45f), dt);
        }

        /// <summary>Gravel creeps up the tube; faster when the vac is held in one spot.</summary>
        void ClogVac(float dt, int tier)
        {
            // gravel creeps up the tube; faster when the vac is held in one spot
            vacClog = Mathf.Min(1f,
                vacClog + dt * (0.09f + 0.16f * (1f - Mathf.Clamp01(contactSpeed / 0.3f))) * (tier >= 2 ? 0.75f : 1f));
            if (vacClog >= 1f)
            {
                HUD.Toast("Gravel vac clogged! Let go of LMB to drop the gravel.", ToastKind.Warn);
                Sfx.Play(SfxId.Thud, 0.35f, 0.7f);
            }
        }

        // ------------------------------------------------------------------ the stroke
        /// <summary>How well the sponge still picks dirt up: as good as new until it is half full, then worse and worse.</summary>
        static float SpongeEff => 1f - 0.5f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1f, SpongeGrime));

        /// <summary>Works a tool over a surface at a fixed rate, interpolated along the swipe; `both` works the inside of the pane
        /// too (Magnet Sponge). A full sponge (`smear`) lifts nothing: it drags the dirt along with the swipe. Returns the dirt
        /// taken off, `smeared` the dirt pushed around.</summary>
        int Rub(DirtSurface surf, Vector3 local, float radius, int str, int layer, bool both, bool smear, float dt, out int smeared)
        {
            int removed = 0;
            smeared = 0;
            strokeTick += dt;
            const float tick = 1f / 30f;
            while (strokeTick >= tick)
            {
                strokeTick -= tick;
                bool cont = lastValid && lastSurf == surf && (lastLocal - local).magnitude < 0.6f;
                float dist = cont ? (lastLocal - local).magnitude : 0f;
                if (smear)
                {
                    float cell = surf.CellSize;
                    if (cont && dist < cell * 1.05f) continue; // not a whole dirt cell yet: wait for the swipe to get there
                    if (cont)
                    {
                        int parts = Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.6f)), 1,
                            Mathf.Clamp(Mathf.FloorToInt(dist / cell), 1, 10));
                        var d = (local - lastLocal) / parts;
                        for (int s = 0; s < parts; s++)
                        {
                            smeared += StampSmear(surf, lastLocal + d * s, d, radius, layer);
                            if (both) smeared += StampSmear(surf, lastLocal + d * s, d, radius * 0.85f, 0);
                        }
                    }
                }
                else
                {
                    int steps = cont ? Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.5f)), 1, 12) : 1, st = cont ? str / steps + 2 : str;
                    for (int s = 1; s <= steps; s++)
                    {
                        var at = cont ? Vector3.Lerp(lastLocal, local, s / (float)steps) : local;
                        removed += Stamp(surf, at, radius, st, layer);
                        if (both) removed += Stamp(surf, at, radius * 0.85f, st, 0);
                    }
                }
                lastLocal = local;
                lastSurf = surf;
                lastValid = true;
            }
            return removed;
        }

        /// <summary>The sponge takes up what it wiped off (by area of thick dirt); `size` = how much bigger the sponge is.</summary>
        void SoakSponge(DirtSurface surf, int removed, int tier, float size)
        {
            float cellArea = surf.size.x / surf.nx * (surf.size.y / surf.ny);
            bool was = SpongeFull;
            SpongeGrime = Mathf.Min(1f, SpongeGrime + removed / 255f * cellArea / (Meta.SpongeCap(tier) * size) * Meta.I.GrimeMul);
            if (!was && SpongeFull)
            {
                HUD.Toast("Your sponge is full! It only smears the dirt around now. [R] wring it out.", ToastKind.Warn);
                Sfx.Play(SfxId.Squish, 0.5f, 0.7f);
            }
        }

        /// <summary>A full sponge squelches brown drops along the swipe.</summary>
        static void SmearFx(Vector3 p, Vector3 n, int smeared)
        {
            if (Random.value > Mathf.Clamp01(smeared / 2500f)) return;
            Fx.Drip(p + n * 0.02f * Fx.Scale, new Color(0.38f, 0.4f, 0.2f), 2);
        }

        /// <summary>The sponge's own prompt line ([R] wrings it out), or null while it is still fresh.</summary>
        string SpongePrompt()
        {
            if (In.Down(Key.R) && SpongeGrime > 0.05f && !wringing) Wring();
            if (wringing) return null;
            return SpongeFull ? "<color=#ff9a40>Your sponge is full: it only smears!</color>  [R] Wring it out"
                : SpongeGrime >= 0.6f ? "[R] Wring out the sponge"
                : null;
        }

        /// <summary>The tank whose open top the aim ray drops into (from above the rim), with the point on the rim plane.</summary>
        static TankRt OpenTop(Vector3 origin, Vector3 dir, float maxDist, out Vector3 at)
        {
            at = Vector3.zero;
            TankRt best = null;
            float bestT = maxDist;
            if (World.I == null) return null;
            foreach (var t in World.I.tanks.Values)
            {
                var tv = t.v;
                if (tv == null) continue;
                var lo = tv.transform.InverseTransformPoint(origin);
                var ld = tv.transform.InverseTransformDirection(dir);
                float rimY = tv.glassBottom + tv.Inner.y;
                if (lo.y <= rimY || ld.y > -0.05f) continue;
                float k = (rimY - lo.y) / ld.y; // ray parameter in local units (no scale on tanks)
                if (k <= 0 || k >= bestT) continue;
                var hp = lo + ld * k;
                if (Mathf.Abs(hp.x) > tv.Inner.x * 0.5f - 0.02f || Mathf.Abs(hp.z) > tv.Inner.z * 0.5f - 0.02f) continue;
                best = t;
                bestT = k;
                at = tv.transform.TransformPoint(hp);
            }
            return best;
        }

        /// <summary>How hard the hand brush presses: firmer the faster you scrub, with a little uneven hand pressure
        /// (no mechanical pumping).</summary>
        float ScrubPress() =>
            Mathf.Clamp01(0.62f + 0.3f * Mathf.Clamp01(contactSpeed / 0.3f) + (Mathf.PerlinNoise(Time.time * 5f, 1.3f) - 0.5f) * 0.12f);

        /// <summary>Places the in-world tool on the contact and the player's arm reaching to it.</summary>
        void PoseContact(Vector3 point, Vector3 normal, TankRt tank, Vector3 origin, float dt)
        {
            EnsureWorldTool(tool);
            wt.Show(true);
            var cam = PlayerController.Cam.transform;
            switch (tool)
            {
                case ToolId.Sponge:
                    wt.SetGrime(SpongeGrime);
                    wt.PoseSurface(point, normal,
                        Mathf.Clamp01(0.35f + contactSpeed * 0.6f + (Mathf.PerlinNoise(Time.time * 4f, 0.7f) - 0.5f) * 0.12f));
                    if (wt.magnet) wt.PoseInner(point - normal * 0.013f, normal, spongeBoth);
                    wt.PoseArm(Shoulder(cam), Vector3.up);
                    break;
                case ToolId.Brush:
                case ToolId.GravelVac:
                {
                    var tv = tank != null ? tank.v : null;
                    var pd = WorldTool.PoleDir(tv, point, origin, out float len);
                    if (tool == ToolId.GravelVac)
                    {
                        vacIntake = point;
                        wt.PosePole(point + Vector3.down * 0.02f, normal, pd, Vector3.zero, len);
                        wt.SetClog(vacClog, dt);
                        var toUser = origin - point;
                        toUser.y = 0;
                        toUser = toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back;
                        var floor = transform.position + (point - transform.position) * 0.35f;
                        floor.y = transform.position.y + 0.02f;
                        wt.PoseTail(floor, toUser);
                    }
                    else wt.PosePole(point, normal, pd, Vector3.zero, len);
                    wt.PoseArm(Shoulder(cam), pd);
                    break;
                }
            }
            np.AimPoint = point;
        }

        void UpdateVacRelease(float dt)
        {
            bool on = tool == ToolId.GravelVac && engaged;
            if (!on && vacClog > 0)
            {
                if (vacWasOn && vacClog > 0.15f)
                {
                    Sfx.At(SfxId.Gravel, vacIntake, 0.6f);
                    Fx.Dust(vacIntake + Vector3.up * 0.1f, Vector3.down, new Color(0.55f, 0.45f, 0.35f), 6);
                    Fx.Bubbles(vacIntake + Vector3.up * 0.1f, 6);
                }
                vacClog = Mathf.Max(0, vacClog - dt * 1.6f);
            }
            vacWasOn = on;
        }

        void Wring()
        {
            wringing = true; // the grime runs out over the squeeze (Update)
            Sfx.Play(SfxId.Squish, 0.7f);
            if (vm) vm.Wring();
            var cam = PlayerController.Cam.transform;
            Fx.Drip(cam.TransformPoint(new Vector3(0.18f, -0.2f, 0.45f)), new Color(0.45f, 0.5f, 0.25f), 8);
        }

        /// <summary>For the brush: the first glass pane along the ray whose inside still has dirt here.</summary>
        void PickGlass(Vector3 o, Vector3 d, int layer, float max, out DirtSurface surf, out Vector3 point)
        {
            surf = null;
            point = Vector3.zero;
            var hits = Physics.RaycastAll(o, d, max + 1.5f, 1 << Layers.Glass, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            DirtSurface first = null;
            Vector3 firstP = Vector3.zero;
            foreach (var h in hits)
            {
                var ds = h.collider.GetComponent<DirtSurface>();
                if (ds == null || !ds.layered) continue;
                if (first == null)
                {
                    if (h.distance > max) return;
                    first = ds;
                    firstP = h.point;
                }
                if (ds.SampleAt(ds.ToLocal(h.point), layer) > 6)
                {
                    surf = ds;
                    point = h.point;
                    return;
                }
            }
            surf = first;
            point = firstP;
        }

        /// <summary>One dab of a cleaning tool: here at once, a moment later on every other PC.</summary>
        internal int Stamp(DirtSurface ds, Vector3 local, float radius, int strength, int layer)
        {
            int removed = ds.Stroke(local, radius, strength, layer);
            if (removed <= 0) return 0;
            if (strokeCount == 0) strokes.Clear();
            strokes.I(ds.id).V(local).F(radius).U16((ushort)Mathf.Clamp(strength, 0, 65535)).B((byte)(sbyte)layer);
            strokeCount++;
            World.I.MarkLocalStroke(ds.id);
            if (strokeCount >= 200) FlushStrokes();
            return removed;
        }

        /// <summary>Layer byte of a smear in the stroke stream: 16 + layer + 1, followed by the push.</summary>
        public const int SmearCode = 16;
        int StampSmear(DirtSurface ds, Vector3 local, Vector3 delta, float radius, int layer)
        {
            int moved = ds.Smear(local, delta, radius, layer);
            if (moved <= 0) return 0;
            if (strokeCount == 0) strokes.Clear();
            strokes.I(ds.id).V(local).F(radius).U16(0).B((byte)(SmearCode + layer + 1)).V(delta);
            strokeCount++;
            World.I.MarkLocalStroke(ds.id);
            if (strokeCount >= 200) FlushStrokes();
            return moved;
        }

        void FlushStrokes()
        {
            if (strokeCount == 0 || NetGame.I == null || World.I == null) { strokeCount = 0; return; }
            var w = new W();
            w.B(TF.Cmd.Strokes).I(World.I.epoch).U16((ushort)strokeCount);
            var body = strokes.ToArray();
            var all = w.ToArray();
            var msg = new byte[all.Length + body.Length];
            System.Buffer.BlockCopy(all, 0, msg, 0, all.Length);
            System.Buffer.BlockCopy(body, 0, msg, all.Length, body.Length);
            NetGame.I.Cmd(msg);
            strokeCount = 0;
            strokes.Clear();
            strokeSend = 0;
        }
    }
}

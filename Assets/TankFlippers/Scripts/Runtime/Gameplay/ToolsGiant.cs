using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Working on Sea Life Bay's giant tanks (TankSpec.big) from the outside: the sponge and the magnet scraper ride on
    /// a telescopic pole that reaches the top of a ten metre pane from the floor, the pressure washer blasts the outside, and
    /// from the gallery round the rim you dive in at full size (ToolsShrink.TinyUpdate does the work under water). The
    /// ordinary tool code never sees these tanks: Update takes them out of the aim first (<see cref="GiantAim"/>).</summary>
    public partial class PlayerTools
    {
        public const float GiantReach = 18f;
        /// <summary>The pole tool is on a giant pane this frame (you keep walking at almost full speed).</summary>
        [System.NonSerialized] public bool giantWork;
        TankRt gTank; DirtSurface gSurf; Collider gCol; Vector3 gPoint, gNormal; float gAt = -9f;

        /// <summary>How much bigger the tool head is on a giant tank.</summary>
        public static float GiantHead(TankView tv) => Mathf.Clamp(tv.K * 0.36f, 1f, 4.6f);

        /// <summary>The giant tank the ray meets first (glass, bed, decor), up to <see cref="GiantReach"/> away.</summary>
        static TankRt GiantAim(Vector3 origin, Vector3 dir, out RaycastHit h)
        {
            h = default;
            var w = World.I;
            if (w == null || !w.HasGiants || !Physics.Raycast(origin, dir, out h, GiantReach, Layers.Aim, QueryTriggerInteraction.Ignore)) return null;
            var t = w.TankOf(h.collider);
            if (t == null) { var p = w.PropAt(h.collider); if (p != null && p.tank >= 0) w.tanks.TryGetValue(p.tank, out t); }
            return t != null && t.v != null && t.v.Giant ? t : null;
        }

        /// <summary>The giant tank whose rim you stand at (on its gallery), or null.</summary>
        TankRt RimTank()
        {
            var w = World.I; TankRt best = null; float bd = 2.4f;
            if (w == null || !w.HasGiants) return null;
            var feet = transform.position;
            foreach (var t in w.tanks.Values)
            {
                if (t.v == null || !t.v.Giant || t.level < 0.15f || feet.y < t.v.RimWorld - 1.5f || feet.y > t.v.RimWorld + 1.5f) continue;
                float d = t.v.DistTo(feet);
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        /// <summary>True if a giant tank took this frame's input.</summary>
        bool GiantUpdate(Vector3 origin, Vector3 dir, float dt, PropRt held, int carry, out bool using_)
        {
            giantWork = false; using_ = false;
            if (!World.I.HasGiants) return false;
            var t = GiantAim(origin, dir, out var h);
            bool worker = tool == ToolId.Sponge || tool == ToolId.Scraper || tool == ToolId.Washer;
            bool keep = gSurf != null && gTank != null && gTank.v != null && In.LMB && Time.time - gAt < 0.6f && worker;
            var rim = RimTank();
            if (held != null || carry >= 0)
            {
                if (t != null && h.distance < 4f) { targetName = t.v.title; prompt2 = "The aquarists look after what's in there. You only do the cleaning."; cardTank = t; }
                return false;
            }
            // on the gallery: dive in
            bool offerDive = rim != null && aimStation == null && aimNpc == null && aimPlayer == null && aimProp == null;
            if (offerDive && In.Down(Key.E)) { int id = rim.id; Cmd(w => w.B(TF.Cmd.Tiny).B(12).U(0).I(id).F(0)); return true; }
            if (t == null && !keep)
            {
                gSurf = null;
                if (!offerDive) return false;
                targetName = rim.v.title; cardTank = rim;
                prompt = "[E] Dive in";
                prompt2 = "Inside you clean the rocks, the bed and the glass";
                return true;
            }
            var tk = t ?? gTank;
            cardTank = tk;
            targetName = tk.v.title;
            if (offerDive) prompt = "[E] Dive in";
            if (!worker)
            {
                if (!offerDive) prompt = tk.v.AvgGlassAbsClean(0) > 0.97f && tk.v.AvgGlassAbsClean(1) > 0.97f ? "Spotless. Enjoy the view!" : tool == ToolId.Hands ? "Sponge or magnet scraper: both reach up from here" : tool == ToolId.Brush || tool == ToolId.GravelVac ? "Too deep to reach from out here: dive in from the gallery" : "That does nothing on a tank this size";
                if (highlighted) { highlighted.SetHighlight(0); highlighted = null; }
                return tool != ToolId.Shrink;
            }
            // ---- a pane, from the outside
            DirtSurface surf = null; Vector3 point = Vector3.zero, normal = Vector3.zero;
            if (t != null)
            {
                var ds = h.collider.GetComponent<DirtSurface>();
                if (ds != null && ds.layered)
                {
                    var outw = TankView.GlassOutward(ds, h.point);
                    if (Vector3.Dot(outw, dir) < 0.05f) { surf = ds; point = h.point; normal = outw; }
                }
            }
            if (keep && surf != gSurf)
            {
                // sticky: swept past the edge, or across a visitor: stay on the pane you started on
                var plane = new Plane(gNormal, gPoint);
                var p = plane.Raycast(new Ray(origin, dir), out var enter) && enter < GiantReach + 4f ? origin + dir * enter : gPoint;
                if (gCol != null) p = gCol.ClosestPoint(p);
                if ((p - gPoint).magnitude < 4f) { surf = gSurf; point = p; normal = gNormal; tk = gTank; }
            }
            if (surf == null)
            {
                if (highlighted) { highlighted.SetHighlight(0); highlighted = null; }
                if (!offerDive) prompt = "Aim at the outside of the glass";
                return true;
            }
            int tier = Meta.I.ToolTier(tool);
            float tierMul = Meta.TierPower(tier) * Meta.I.CleanMul;
            int layer = tool == ToolId.Scraper ? 0 : 1;
            bool both = tool == ToolId.Sponge && tier >= 3, contact = tool != ToolId.Washer;
            float radius = tool == ToolId.Washer ? (tier >= 2 ? 0.06f : 0.05f) : tier >= 2 ? 0.066f : 0.056f;
            int strength = Mathf.RoundToInt((tool == ToolId.Washer ? 24 : 27) * tierMul);
            targetName = tk.v.title + ": " + surf.label.ToLower() + (both ? " (outside + inside)" : layer == 0 ? " (inside)" : " (outside)");
            targetClean = both ? Mathf.Min(surf.LayerClean01(0), surf.LayerClean01(1)) : surf.LayerClean01(layer);
            if (highlighted != surf) { if (highlighted) highlighted.SetHighlight(0); highlighted = surf; }
            surf.SetHighlight(0.35f);
            if (!offerDive || In.LMB) prompt = contact ? (In.LMB ? "Move the mouse to " + (tool == ToolId.Scraper ? "scrape" : "scrub") : "[Hold LMB] " + (tool == ToolId.Scraper ? "Magnet scraper on the pole" : "Sponge on the pole")) : "[LMB] Blast";
            if (tool == ToolId.Sponge)
            {
                if (SpongeGrime >= 0.5f) prompt2 = SpongeGrime >= 0.85f ? "<color=#ff9a40>Your sponge is filthy and barely cleans.</color>  [R] Wring it out" : "[R] Wring out the sponge";
                if (In.Down(Key.R) && SpongeGrime > 0.05f) Wring();
            }
            if (!In.LMB) { gSurf = null; lastContactValid = false; contactSpeed = 0; lastValid = false; return true; }
            using_ = true;
            if (gSurf != surf) gCol = surf.GetComponent<Collider>();
            gSurf = surf; gTank = tk; gPoint = point; gNormal = normal; gAt = Time.time;
            float K = tk.v.K, G = GiantHead(tk.v);
            aimPoint = point;
            if (contact)
            {
                engaged = true; giantWork = true;
                handMode = true; handMax = new Vector2(11f, 9f);
                if (lastContactValid) contactSpeed = Mathf.Lerp(contactSpeed, (point - lastContact).magnitude / K / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-14f * dt));
                else contactSpeed = 0;
                lastContact = point; lastContactValid = true;
                EnsureWorldTool(tool);
                wt.Show(true);
                if (tool == ToolId.Sponge) wt.SetGrime(SpongeGrime);
                var cam = PlayerController.Cam.transform;
                wt.PoseGiant(point, normal, G, tool == ToolId.Sponge ? 0.4f + contactSpeed * 0.8f : 0f, cam.TransformPoint(new Vector3(0.2f, -0.36f, 0.5f)), tk.v.K, tool == ToolId.Scraper || both);
                wt.PoseGiantArm(Shoulder(cam));
            }
            else { SprayFx(16f, 5); CamShake.Add(dt * 0.25f); }
            np.AimPoint = point;
            float rub = contact ? Mathf.Lerp(0.12f, 1.4f, Mathf.Clamp01(contactSpeed / 0.3f)) : 1f;
            float eff = tool == ToolId.Sponge ? 1f - 0.82f * Mathf.SmoothStep(0, 1, SpongeGrime) : 1f;
            int str = Mathf.Max(1, Mathf.RoundToInt(strength * rub * eff)), removed = 0;
            strokeTick += dt;
            const float tick = 1f / 30f;
            var local = surf.ToLocal(point);
            while (strokeTick >= tick)
            {
                strokeTick -= tick;
                bool cont = lastValid && lastSurf == surf && (lastLocal - local).magnitude < 0.6f;
                float dist = cont ? (lastLocal - local).magnitude : 0f;
                int steps = cont ? Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.5f)), 1, 12) : 1;
                for (int s = 1; s <= steps; s++)
                {
                    var at = cont ? Vector3.Lerp(lastLocal, local, s / (float)steps) : local;
                    removed += Stamp(surf, at, radius, str / steps + 2, layer);
                    if (both) removed += Stamp(surf, at, radius * 0.85f, str / steps + 2, 0);
                }
                lastLocal = local; lastSurf = surf; lastValid = true;
            }
            if (removed > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removed / 800f);
                if (tool == ToolId.Sponge)
                {
                    float cellArea = surf.size.x / surf.nx * (surf.size.y / surf.ny);
                    SpongeGrime = Mathf.Min(1f, SpongeGrime + removed / 255f * cellArea / (0.6f * Mathf.Max(1f, tierMul)) * Meta.I.GrimeMul); // (a big sponge)
                    if (SpongeGrime >= 0.95f && grimeWarnCd <= 0) { grimeWarnCd = 6f; HUD.Toast("Your sponge is filthy! Press [R] to wring it out.", ToastKind.Warn); }
                }
                Fx.Scale = G;
                if (Random.value < 0.6f)
                {
                    if (tool == ToolId.Scraper) Fx.Dust(point - normal * 0.02f * K, -normal, new Color(0.35f, 0.55f, 0.25f), 3);
                    else Fx.Foam(point + normal * 0.05f, normal, 3);
                }
                Fx.Scale = 1f;
            }
            return true;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>In-hand cleaning: [F] while holding a dirty object brings it up close. The left hand holds it (and
    /// re-grips as it turns), RMB + mouse turns it, the mouse moves the sponge in the right hand, LMB scrubs,
    /// the wheel zooms. Strokes go through the normal stroke path, so every peer sees the object get clean.</summary>
    public partial class PlayerTools
    {
        public bool Inspecting { get; private set; }
        int inspectId = -1;
        Quaternion inspRot = Quaternion.identity;   // object rotation relative to the camera
        float inspZoom = 1f;
        Vector2 inspCursor, inspLook;                // sponge position on screen (degrees off centre), pending mouse delta
        ArmRig leftArm;
        Vector3 gripLocal, gripNLocal;
        bool gripValid;
        Vector3 inspLastHit;
        bool inspLastValid;

        /// <summary>Objects that can be cleaned in the hands.</summary>
        public static bool CanInspect(PropRt p) => p != null && p.v != null && p.v.dirt != null && p.v.mf != null &&
            p.def.model != PM.Package && p.def.model != PM.TankBox && !ItemDB.IsBag(p.def.model) && !ItemDB.IsBucket(p.def.model) &&
            p.def.model != PM.TableCase && p.def.model != PM.CleanTable;

        /// <summary>Test hook: start in-hand cleaning of the held object.</summary>
        public void BeginInspect()
        {
            var h = Held;
            if (CanInspect(h)) StartInspect(h);
        }

        public void EndInspect() => StopInspect();
        public bool LeftHandShown => leftArm != null && leftArm.gameObject.activeSelf;
        public int inspHits;

        void StartInspect(PropRt p)
        {
            var cam = PlayerController.Cam.transform;
            Inspecting = true;
            inspectId = p.id;
            inspRot = Quaternion.Inverse(cam.rotation) * p.T.rotation;
            inspZoom = 1f;
            inspCursor = new Vector2(1.5f, 0.5f);
            inspLook = Vector2.zero;
            gripValid = false;
            inspLastValid = false;
            Sfx.Play(SfxId.Pick, 0.4f, 1.2f);
        }

        void StopInspect()
        {
            if (!Inspecting) return;
            Inspecting = false;
            inspectId = -1;
            if (leftArm != null) leftArm.Show(false);
            if (PlayerController.I != null) { PlayerController.Frozen = false; PlayerController.FovMul = 1f; }
            lastValid = false;
        }

        float InspectSize(PropRt p)
        {
            var m = p.v.mf.sharedMesh;
            return m != null ? Vector3.Scale(m.bounds.extents, p.v.mf.transform.lossyScale).magnitude : 0.15f;
        }

        /// <summary>Hold pose while inspecting (NetPlayer.HoldPoint asks): close in front of the eyes, turned by the player.</summary>
        public bool InspectPose(PropRt p, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            if (!Inspecting || p == null || p.id != inspectId || PlayerController.Cam == null) return false;
            var cam = PlayerController.Cam.transform;
            float size = InspectSize(p);
            float dist = InspectDist(size);
            rot = cam.rotation * inspRot;
            // centre the mesh bounds (not the pivot) on the view point
            var vis = p.v.mf.transform;
            var m = p.v.mf.sharedMesh;
            var centreLocalToRoot =
                Quaternion.Inverse(p.T.rotation) * (vis.TransformPoint(m != null ? m.bounds.center : Vector3.zero) - p.T.position);
            pos = cam.position + cam.forward * dist - cam.up * 0.02f - rot * centreLocalToRoot;
            return true;
        }

        float InspectDist(float size) => Mathf.Clamp(0.16f + size * 1.5f, 0.26f, 0.8f) * inspZoom;

        bool InspectUpdate(PropRt held, float dt)
        {
            var cam = PlayerController.Cam.transform;
            var ds = held.v.dirt;
            engaged = true; // keeps the world sponge visible
            if (vm != null) vm.hideModel = true;
            PlayerController.Frozen = true;
            PlayerController.FovMul = 0.86f;
            targetName = Workshop.Name(held);
            targetClean = ds.Clean01;
            if (highlighted != ds)
            {
                if (highlighted) highlighted.SetHighlight(0);
                highlighted = ds;
            }
            ds.SetHighlight(0.25f);
            if (In.Down(Key.F) || In.Down(Key.E) || In.Down(Key.Escape)) { StopInspect(); return false; }

            float sc = In.Scroll;
            if (sc > 0.1f) inspZoom = Mathf.Max(0.62f, inspZoom * 0.9f);
            else if (sc < -0.1f) inspZoom = Mathf.Min(1.5f, inspZoom * 1.1f);
            var look = inspLook;
            inspLook = Vector2.zero;
            float size = InspectSize(held);
            float dist = InspectDist(size);
            bool turning = In.RMB;
            var mesh = held.v.mf.sharedMesh;
            var vis = held.v.mf.transform;
            float yi = Options.InvertY ? -1f : 1f;
            Vector3 DirAt(Vector2 c) => Quaternion.AngleAxis(c.x, cam.up) * Quaternion.AngleAxis(-c.y * yi, cam.right) * cam.forward;
            bool HitAt(Vector2 c) => MeshRay.Cast(mesh, vis, cam.position, DirAt(c), 2.5f, out _, out _);
            if (turning)
            {
                // trackball in camera space: drag right spins it right, drag up tips the front up
                float yInv = Options.InvertY ? -1f : 1f;
                inspRot = Quaternion.AngleAxis(-look.x * 1.7f, Vector3.up) * Quaternion.AngleAxis(look.y * 1.7f * yInv, Vector3.right)
                    * inspRot;
            }
            else
            {
                float lim = Mathf.Atan2(size * 1.15f, dist) * Mathf.Rad2Deg + 2f;
                var prev = inspCursor;
                inspCursor = Vector2.ClampMagnitude(inspCursor + look * 0.5f, lim);
                // while scrubbing the brush stays on the object: a move that would slip off slides along the edge
                if (In.LMB && inspLastValid && inspCursor != prev && !HitAt(inspCursor))
                {
                    var cx = new Vector2(inspCursor.x, prev.y);
                    var cy = new Vector2(prev.x, inspCursor.y);
                    inspCursor = HitAt(cx) ? cx : HitAt(cy) ? cy : prev;
                }
            }
            var dir = DirAt(inspCursor);
            bool hit = MeshRay.Cast(mesh, vis, cam.position, dir, 2.5f, out var hp, out var hn);
            bool scrub = In.LMB && hit && !turning;

            // ---- right hand: a small scrub brush on (or hovering just over) the surface
            EnsureWorldTool(WorldTool.HandBrushId);
            wt.Show(true);
            var sh = Shoulder(cam);
            if (hit)
            {
                if (scrub && inspLastValid)
                    contactSpeed = Mathf.Lerp(contactSpeed, (hp - inspLastHit).magnitude / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-14f * dt));
                else if (!scrub) contactSpeed = 0;
                inspLastHit = hp;
                inspLastValid = scrub;
                inspHits += scrub ? 1 : 0;
                wt.PoseHandBrush(hp, hn, sh, scrub ? ScrubPress() : 0f);
            }
            else
            {
                inspLastValid = false;
                contactSpeed = 0;
                wt.PoseHandBrush(cam.position + dir * (dist * 0.85f), -dir, sh, 0f);
            }
            wt.PoseArm(sh, wt.model.TransformDirection(GearArt.HandBrushAxis));

            // ---- left hand: holds the object from below-left; re-grips smoothly as it turns
            if (leftArm == null)
            {
                var look2 = CharArt.PlayerLook(np != null ? np.CharId : Options.Char);
                leftArm = ArmRig.Create("LeftArm", World.I.root, look2, false, Mats.Vertex);
                leftArm.SetHand(0.55f, 0.5f);
                leftArm.SnapHand();
            }
            leftArm.Show(true);
            PoseLeftHand(cam, mesh, vis, dt);

            prompt = scrub ? "Scrub! Move the mouse" : turning ? "Turning it over" : "[Hold LMB] Scrub   [Hold RMB] Turn it";
            prompt2 = "[Wheel] Zoom   [F] Done   [G] Drop";
            if (!scrub) { lastValid = false; return turning; }

            HandScrub(ds, hp, hn, size, 1f, 1f, dt);
            return true;
        }

        /// <summary>Hand-brush stamping on an object's dirt volume (in the hands and at the cleaning table).
        /// The hand brush scrubs harder than tools poking into a tank: this is the proper way to clean decor.</summary>
        DirtSurface handCleanDs;
        float handClean;

        int HandScrub(DirtSurface ds, Vector3 hp, Vector3 hn, float size, float strMul, float radMul, float dt)
        {
            int tier = Meta.I.ToolTier(ToolId.Brush);
            float tierMul = Meta.TierPower(tier) * Meta.I.CleanMul * strMul;
            float rub = Mathf.Lerp(0.2f, 1.5f, Mathf.Clamp01(contactSpeed / 0.22f));
            int str = Mathf.Max(1, Mathf.RoundToInt(34 * tierMul * rub));
            float radius = Mathf.Clamp(size * 0.26f, 0.03f, 0.08f) * radMul;
            strokeTick += dt;
            const float tick = 1f / 30f;
            var local = ds.ToLocal(hp);
            int removed = 0;
            while (strokeTick >= tick)
            {
                strokeTick -= tick;
                if (lastValid && lastSurf == ds && (lastLocal - local).magnitude < 0.3f)
                {
                    float d = (lastLocal - local).magnitude;
                    int steps = Mathf.Clamp(Mathf.CeilToInt(d / (radius * 0.5f)), 1, 12);
                    for (int s = 1; s <= steps; s++)
                        removed += Stamp(ds, Vector3.Lerp(lastLocal, local, s / (float)steps), radius, str / steps + 2, -1);
                }
                else removed += Stamp(ds, local, radius, str, -1);
                lastLocal = local;
                lastSurf = ds;
                lastValid = true;
            }
            if (removed > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removed / 800f);
                if (Random.value < 0.45f) Fx.Dust(hp + hn * 0.015f, hn, new Color(0.32f, 0.5f, 0.22f), 2);
                // the moment it comes clean: a sparkle and a ding (once per object, not every frame near the end)
                float c = ds.Clean01;
                if (handCleanDs == ds && handClean < 0.97f && c >= 0.97f)
                {
                    Sfx.Play(SfxId.Sparkle, 0.6f, 1.15f);
                    Fx.Sparkle(ds.transform.position + Vector3.up * 0.05f, 14);
                    HUD.Toast("Spotless!", ToastKind.Good);
                }
                handCleanDs = ds;
                handClean = c;
            }
            return removed;
        }

        void PoseLeftHand(Transform cam, Mesh mesh, Transform vis, float dt)
        {
            var bc = mesh.bounds.center;
            float r = mesh.bounds.extents.magnitude * 1.5f + 0.01f;
            // the grip side: below-left of the object as the player sees it, a little towards the back
            var want = (cam.rotation * new Vector3(-0.6f, -0.75f, 0.3f)).normalized;
            var dl = vis.InverseTransformDirection(want).normalized;
            if (MeshRay.CastLocal(mesh, bc + dl * r, -dl, r * 2f, out float t, out var nl))
            {
                var gp = bc + dl * r - dl * t;
                if (!gripValid)
                {
                    gripLocal = gp;
                    gripNLocal = nl;
                    gripValid = true;
                }
                float k = 1f - Mathf.Exp(-12f * dt);
                gripLocal = Vector3.Lerp(gripLocal, gp, k);
                gripNLocal = Vector3.Slerp(gripNLocal, nl, k).normalized;
            }
            if (!gripValid) { leftArm.Show(false); return; }
            var g = vis.TransformPoint(gripLocal);
            var n = vis.TransformDirection(gripNLocal).normalized;
            var centre = vis.TransformPoint(bc);
            // fingers wrap from the grip towards the far side of the object, along its surface
            var f = Vector3.ProjectOnPlane(centre - g + cam.up * 0.02f, n);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.ProjectOnPlane(cam.up, n);
            if (f.sqrMagnitude < 1e-6f) f = cam.forward;
            var rot = Quaternion.LookRotation(f.normalized, n);
            var wrist = g + n * 0.004f - rot * (new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale);
            leftArm.Pose(cam.TransformPoint(new Vector3(-0.24f, -0.46f, -0.14f)), wrist, rot, ArmRig.ElbowHint(cam, false));
        }
    }
}

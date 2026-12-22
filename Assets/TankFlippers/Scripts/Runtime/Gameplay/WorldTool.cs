using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A tool as it exists in the world while it is being used: a sponge pressed onto the glass, the
    /// two halves of the magnet scraper on either side of it, a brush or gravel vac reaching into the tank from
    /// above, a net dipped into the water, the siphon hooked over the rim. For the local player it also draws
    /// their own sleeve and hand reaching from the bottom of the screen to the grip.</summary>
    public class WorldTool : MonoBehaviour
    {
        public ToolId tool;
        public Transform model, inner, gravel, bag, grip;
        public HoseLine tail;
        public float hoopR = 0.14f;
        /// <summary>Body scale of whoever uses it (World.TinyScale for a tiny diver): offsets and reach shrink with it.
        /// The root's localScale is set to the same value, so the model and the arm shrink too.</summary>
        public float S = 1f;
        ArmRig arm;
        MeshFilter mf;
        Color32 accent;
        /// <summary>Magnet Sponge (tier 3): a second pad rides on the inside of the glass.</summary>
        public bool magnet;
        float builtLen = -1f, builtGrime = -1f;
        readonly List<Vector3> tailPts = new List<Vector3>(8);

        public static WorldTool Create(ToolId t, int tier, CharLook arm, Transform parent)
        {
            var go = new GameObject("WorldTool_" + t);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WorldTool>();
            w.tool = t;
            w.accent = tier >= 3 ? Mats.C32("ffd040") : tier == 2 ? Mats.C32("40e0ff") : Mats.C32("ff6a3a");
            w.hoopR = t == ToolId.Net && tier >= 2 ? 0.125f : 0.1f; // small enough to work a nano tank and get into the corners
            var m = new GameObject("Model");
            m.transform.SetParent(go.transform, false);
            w.model = m.transform;
            w.mf = m.AddComponent<MeshFilter>();
            m.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
            var g = new GameObject("Grip").transform; g.SetParent(w.model, false); w.grip = g;
            var mb = new MB();
            switch (t)
            {
                case ToolId.Sponge:
                    w.magnet = tier >= 3; w.SetGrime(0); g.localPosition = new Vector3(0, 0, -0.11f);
                    if (w.magnet)
                    {
                        // the inside pad: rides on the far side of the pane, pulled along by the magnet
                        var sb = new MB(); GearArt.SpongeInner(sb, w.accent);
                        var sg = Mats.MakeObj("SpongeInner", sb.ToMesh("sponge_in"), Mats.Vertex, go.transform);
                        w.inner = sg.transform; sg.SetActive(false);
                    }
                    break;
                case HandBrushId: GearArt.HandBrush(mb, w.accent); w.mf.sharedMesh = mb.ToMesh("hand_brush"); g.localPosition = GearArt.HandBrushGrip; break;
                case ToolId.Scraper:
                    GearArt.MagnetOuter(mb, w.accent); w.mf.sharedMesh = mb.ToMesh("magnet_out");
                    g.localPosition = GearArt.MagnetGrip;
                    var ib = new MB(); GearArt.MagnetInner(ib, w.accent);
                    var ig = Mats.MakeObj("MagnetInner", ib.ToMesh("magnet_in"), Mats.Vertex, go.transform);
                    w.inner = ig.transform;
                    break;
                case ToolId.GravelVac:
                    {
                        GearArt.VacTube(mb, w.accent); w.mf.sharedMesh = mb.ToMesh("vac_world");
                        g.localPosition = GearArt.VacGrip;
                        var gb = new MB(); GearArt.VacGravel(gb);
                        var gg = Mats.MakeObj("Gravel", gb.ToMesh("vac_gravel"), Mats.Vertex, w.model, false);
                        w.gravel = gg.transform; w.gravel.localScale = new Vector3(1, 0.001f, 1);
                        w.tail = HoseLine.Create("VacHose", go.transform, Mats.C32("40a060"), 0.022f);
                        break;
                    }
                case ToolId.Net:
                    {
                        var b = new GameObject("Bag").transform; b.SetParent(w.model, false); b.localPosition = GearArt.NetBag(w.hoopR);
                        w.bag = b;
                        break;
                    }
                case ToolId.Hose:
                    w.tail = HoseLine.Create("SiphonHose", go.transform, Mats.C32("3a6ad0"), 0.02f);
                    break;
                case ToolId.Mop:
                    {
                        var hb = new MB(); GearArt.MopHead(hb, 0.4f);
                        var hg = Mats.MakeObj("MopHead", hb.ToMesh("mop_head"), Mats.Vertex, go.transform);
                        w.inner = hg.transform; // the head lies flat on the floor, posed on its own (PoseMop)
                        break;
                    }
            }
            if (arm != null)
            {
                w.arm = ArmRig.Create("Arm", go.transform, arm, true, Mats.Vertex);
                // how the hand closes on this tool: around the sponge, flat on the magnet, a fist on poles
                switch (t)
                {
                    case HandBrushId: w.arm.SetHand(0.9f, 0.75f); break;
                    case ToolId.Sponge: w.arm.SetHand(0.34f, 0.3f); break;
                    case ToolId.Scraper: w.arm.SetHand(0.4f, 0.35f); break;
                    default: w.arm.SetHand(0.86f, 0.72f); break;
                }
                w.arm.SnapHand();
                w.ShowArm(false); // shown by PoseArm
            }
            return w;
        }

        /// <summary>The small scrub brush used for cleaning objects in the hands (not a selectable tool).</summary>
        public const ToolId HandBrushId = (ToolId)30;

        public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

        /// <summary>Hand brush on an object: bristles at p (n = surface normal towards the user), the handle pointing back
        /// towards `from` (the hand); a little scrub wobble with `press`.</summary>
        public void PoseHandBrush(Vector3 p, Vector3 n, Vector3 from, float press)
        {
            Smooth(ref p, ref n, press > 0.01f, out float rock);
            var back = Vector3.ProjectOnPlane(from - p, n);
            if (back.sqrMagnitude < 1e-5f) back = UpOn(n);
            sPress = Mathf.Lerp(sPress, press, 1 - Mathf.Exp(-14f * Mathf.Clamp(Time.deltaTime, 1e-4f, 0.1f)));
            model.SetPositionAndRotation(p + n * (0.002f + (1f - sPress) * 0.01f) * S, Quaternion.LookRotation(-n, back.normalized) * Quaternion.Euler(0, 0, rock));
            model.localScale = Vector3.one * 0.8f;
        }

        // contact smoothing for the hand-held contact tools: a ray on a low-poly mesh jumps from face to face, so the
        // raw normal made the brush / sponge flicker between angles. The pose eases after the contact (fast enough to
        // stay on it) and the tool rocks a little with the stroke, so it reads as a hand scrubbing, not a decal sliding.
        Vector3 sP, sN; float sRock, sPress; int sFrame = -10;
        void Smooth(ref Vector3 p, ref Vector3 n, bool scrubbing, out float rock)
        {
            float dt = Mathf.Clamp(Time.deltaTime, 1e-4f, 0.1f);
            if (Time.frameCount - sFrame > 3 || (p - sP).sqrMagnitude > 0.09f || Vector3.Dot(n, sN) < 0.2f) { sP = p; sN = n; sRock = 0; }
            else
            {
                var vel = (p - sP) / dt;
                sP = Vector3.Lerp(sP, p, 1 - Mathf.Exp(-40f * dt));
                sN = Vector3.Slerp(sN, n, 1 - Mathf.Exp(-16f * dt)).normalized;
                var side = Vector3.Cross(sN, UpOn(sN));
                float want = scrubbing ? Mathf.Clamp(Vector3.Dot(vel, side) * 28f, -13f, 13f) : 0f;
                sRock = Mathf.Lerp(sRock, want, 1 - Mathf.Exp(-9f * dt));
            }
            sFrame = Time.frameCount;
            p = sP; n = sN; rock = sRock;
        }

        // ---- giant tanks: a big head on a telescopic pole
        Transform pole; bool giantPose; Vector3 gripHome, poleAxis;

        void EndGiant()
        {
            if (!giantPose) return;
            giantPose = false; grip.localPosition = gripHome;
            if (pole != null) pole.gameObject.SetActive(false);
            if (inner != null) inner.localScale = Vector3.one;
            if (arm != null) { if (tool == ToolId.Sponge) arm.SetHand(0.34f, 0.3f); else arm.SetHand(0.4f, 0.35f); }
        }

        /// <summary>The sponge / magnet head (scaled by G) on a giant pane at p, on a pole down to the user's hands at `hand`.
        /// n = the glass' outward normal, K = the tank's scale (glass thickness), inside = the inner pad is on the far side.</summary>
        public void PoseGiant(Vector3 p, Vector3 n, float G, float press, Vector3 hand, float K, bool inside)
        {
            Smooth(ref p, ref n, tool == ToolId.Sponge, out float rock);
            if (!giantPose)
            {
                giantPose = true; gripHome = grip.localPosition;
                if (arm != null) arm.SetHand(0.86f, 0.72f);
                if (pole == null)
                {
                    // three telescopic sections, thick at the hands, thin at the head (unit length along +y, hands at 0)
                    var mb = new MB();
                    Color32 a = accent, s = Mats.C32("c8d0d8"), d = Mats.C32("2a3038");
                    mb.Cylinder(Vector3.zero, 0.36f, 0.03f, 0.03f, 10, a);
                    mb.Cylinder(new Vector3(0, 0.34f, 0), 0.03f, 0.042f, 0.042f, 10, d);
                    mb.Cylinder(new Vector3(0, 0.36f, 0), 0.33f, 0.025f, 0.025f, 10, s);
                    mb.Cylinder(new Vector3(0, 0.67f, 0), 0.03f, 0.036f, 0.036f, 10, d);
                    mb.Cylinder(new Vector3(0, 0.69f, 0), 0.31f, 0.02f, 0.02f, 10, a);
                    pole = Mats.MakeObj("GiantPole", mb.ToMesh("giant_pole"), Mats.Vertex, transform, true).transform;
                }
            }
            if (!pole.gameObject.activeSelf) pole.gameObject.SetActive(true);
            model.SetPositionAndRotation(p + n * 0.01f, Quaternion.LookRotation(-n, UpOn(n)) * Quaternion.Euler(0, 0, rock));
            press = Mathf.Clamp01(press);
            model.localScale = tool == ToolId.Sponge ? new Vector3(1f + press * 0.1f, 1f + press * 0.1f, 1f - press * 0.32f) * G : Vector3.one * G;
            if (inner != null)
            {
                if (inner.gameObject.activeSelf != inside) inner.gameObject.SetActive(inside);
                inner.SetPositionAndRotation(p - n * 0.014f * K, Quaternion.LookRotation(n, UpOn(n)));
                inner.localScale = Vector3.one * G;
            }
            var head = model.TransformPoint(new Vector3(0, 0, tool == ToolId.Sponge ? -0.105f : -0.055f));
            poleAxis = (head - hand).normalized;
            var butt = hand - poleAxis * 0.55f;
            pole.SetPositionAndRotation(butt, Quaternion.FromToRotation(Vector3.up, poleAxis));
            pole.localScale = new Vector3(1f, Vector3.Distance(butt, head), 1f);
            grip.position = hand;
        }

        /// <summary>The local arm holding the pole.</summary>
        public void PoseGiantArm(Vector3 shoulder)
        {
            if (arm == null) return;
            ShowArm(true);
            var hand = grip.position;
            var fwd = hand - shoulder; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
            var up = Vector3.Cross(fwd, -Vector3.ProjectOnPlane(poleAxis, fwd).normalized);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
            var rot = Quaternion.LookRotation(fwd, up.normalized);
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform : null;
            arm.Pose(shoulder, hand - rot * ArmRig.FistCentre, rot, ArmRig.ElbowHint(cam, true));
        }

        public void ShowArm(bool on) { if (arm != null) arm.Show(on); }

        /// <summary>Finger pose of the local arm (0 open … 1 fist), eased.</summary>
        public void SetFingers(float curl, float thumb) { if (arm != null) arm.SetHand(curl, thumb); }

        /// <summary>Sponge colour shifts from fresh yellow to murky green-brown as it soaks up grime.</summary>
        public void SetGrime(float g)
        {
            if (tool != ToolId.Sponge) return;
            g = Mathf.Round(Mathf.Clamp01(g) * 10f) / 10f;
            if (Mathf.Abs(g - builtGrime) < 0.01f) return;
            builtGrime = g;
            var mb = new MB();
            var c = Color.Lerp(Mats.Hex("ffe040"), Mats.Hex("7a8a3a"), g);
            var s = Color.Lerp(Mats.Hex("3ab060"), Mats.Hex("3a4a2a"), g);
            GearArt.Sponge(mb, (Color32)c, (Color32)s);
            if (magnet) GearArt.SpongeMagnetCap(mb, accent);
            if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mb.ToMesh("sponge_world");
        }

        void EnsureLen(float len)
        {
            if (Mathf.Abs(len - builtLen) < 0.08f) return;
            builtLen = len;
            var mb = new MB();
            switch (tool)
            {
                case ToolId.Brush: GearArt.Brush(mb, accent, len); grip.localPosition = GearArt.BrushGrip(len); break;
                case ToolId.Net: GearArt.Net(mb, accent, len, hoopR); grip.localPosition = GearArt.NetGrip(len, hoopR); break;
                case ToolId.Hose: GearArt.SiphonHook(mb, len, Mats.C32("3a6ad0")); grip.localPosition = GearArt.SiphonOut(len); break;
                case ToolId.Mop: GearArt.MopPole(mb, accent, len); grip.localPosition = GearArt.MopGrip(len); break;
                default: return;
            }
            if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mb.ToMesh("tool_world");
        }

        static Vector3 UpOn(Vector3 n)
        {
            var up = Vector3.ProjectOnPlane(Vector3.up, n);
            if (up.sqrMagnitude < 0.01f) up = Vector3.ProjectOnPlane(Vector3.forward, n);
            return up.normalized;
        }

        /// <summary>Sponge / outer magnet pressed onto a surface. n points out of the surface (towards the user).</summary>
        public void PoseSurface(Vector3 p, Vector3 n, float press)
        {
            EndGiant();
            Smooth(ref p, ref n, tool == ToolId.Sponge, out float rock);
            model.SetPositionAndRotation(p + n * 0.003f * S, Quaternion.LookRotation(-n, UpOn(n)) * Quaternion.Euler(0, 0, rock));
            if (tool == ToolId.Sponge) model.localScale = new Vector3(1f + press * 0.1f, 1f + press * 0.1f, 1f - press * 0.32f);
            else model.localScale = Vector3.one;
        }

        /// <summary>Inner magnet half: p on the inside face of the glass, n = the glass' outward normal.</summary>
        public void PoseInner(Vector3 p, Vector3 n, bool visible)
        {
            if (inner == null) return;
            if (inner.gameObject.activeSelf != visible) inner.gameObject.SetActive(visible);
            inner.SetPositionAndRotation(p - n * 0.002f, Quaternion.LookRotation(n, UpOn(n)));
        }

        /// <summary>Long tools reaching into a tank: the working end at p, the handle running along poleDir.
        /// n = surface normal (brush), sweep = the direction the net moves in.</summary>
        public void PosePole(Vector3 p, Vector3 n, Vector3 poleDir, Vector3 sweep, float len)
        {
            EnsureLen(len);
            switch (tool)
            {
                case ToolId.Brush:
                    {
                        var into = Vector3.ProjectOnPlane(-n, poleDir);
                        if (into.sqrMagnitude < 0.02f) into = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(-poleDir, Vector3.up) + Vector3.down * 0.3f, poleDir);
                        if (into.sqrMagnitude < 1e-4f) into = Vector3.ProjectOnPlane(Vector3.forward, poleDir);
                        model.SetPositionAndRotation(p, Quaternion.LookRotation(into.normalized, poleDir));
                        break;
                    }
                case ToolId.GravelVac:
                    model.SetPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, poleDir));
                    break;
                case ToolId.Net:
                    {
                        var f = Vector3.ProjectOnPlane(sweep, poleDir);
                        if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.forward, poleDir);
                        model.SetPositionAndRotation(p, Quaternion.LookRotation(f.normalized, poleDir));
                        break;
                    }
                case ToolId.Hose:
                    {
                        var away = Vector3.ProjectOnPlane(sweep, Vector3.up);
                        if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
                        model.SetPositionAndRotation(p, Quaternion.LookRotation(away.normalized, Vector3.up));
                        break;
                    }
            }
            model.localScale = Vector3.one;
        }

        /// <summary>Mop: the head flat on the floor at p, pushed along `sweep`; the handle from its swivel up to the hands.</summary>
        public void PoseMop(Vector3 p, Vector3 poleDir, Vector3 sweep, float len, float wiggle)
        {
            EnsureLen(len);
            var f = Vector3.ProjectOnPlane(sweep, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(-poleDir, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            if (inner != null)
            {
                if (!inner.gameObject.activeSelf) inner.gameObject.SetActive(true);
                inner.SetPositionAndRotation(p, Quaternion.LookRotation(f.normalized, Vector3.up) * Quaternion.Euler(0, wiggle, 0));
                inner.localScale = Vector3.one;
            }
            model.SetPositionAndRotation(p + Vector3.up * 0.03f * S, Quaternion.FromToRotation(Vector3.up, poleDir));
            model.localScale = Vector3.one;
        }

        public void SetClog(float clog)
        {
            if (gravel != null) gravel.localScale = new Vector3(1, Mathf.Max(0.001f, clog * 0.44f), 1);
        }

        /// <summary>Outlet hose (vac / siphon) from the tool's outlet over the rim down to the floor at `floor`.</summary>
        public void PoseTail(Vector3 floor, Vector3 towardsUser)
        {
            if (tail == null) return;
            var outP = tool == ToolId.GravelVac ? model.TransformPoint(GearArt.VacHoseOut) : grip.position;
            tailPts.Clear();
            tailPts.Add(outP);
            tailPts.Add(outP + Vector3.up * 0.08f + towardsUser * 0.12f);
            var mid = Vector3.Lerp(outP, floor, 0.5f); mid.y = Mathf.Max(mid.y, outP.y - 0.15f);
            tailPts.Add(mid + towardsUser * 0.1f);
            tailPts.Add(floor + Vector3.up * 0.15f);
            tailPts.Add(floor + towardsUser * 0.25f);
            tail.Set(tailPts);
        }

        /// <summary>The local player's arm: from a shoulder point below the screen to the grip.</summary>
        public void PoseArm(Vector3 shoulder, Vector3 axisHint)
        {
            if (arm == null) return;
            ShowArm(true);
            var gp = grip.position;
            var fwd = gp - shoulder;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 up;
            if (tool == ToolId.Sponge || tool == ToolId.Scraper || tool == ToolId.Hose) up = Vector3.ProjectOnPlane(Vector3.up, fwd);
            else up = Vector3.Cross(fwd, -Vector3.ProjectOnPlane(axisHint, fwd).normalized); // fist closed around the pole, thumb up
            if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
            var rot = Quaternion.LookRotation(fwd, up.normalized);
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform : null;
            if (tool == ToolId.Sponge || tool == ToolId.Scraper)
            {
                // the palm lies flat on the back of the sponge / magnet (the side facing the user), fingers pointing
                // away from the shoulder along the surface and curled over the edge
                var n = -model.forward;
                var back = model.TransformPoint(new Vector3(0, 0, tool == ToolId.Sponge ? -0.118f : -0.062f));
                var along = Vector3.ProjectOnPlane(back - shoulder, n);
                if (along.sqrMagnitude < 1e-4f) along = UpOn(n);
                var prot = Quaternion.LookRotation(along.normalized, n);
                var wrist = back + n * 0.004f * S - prot * (new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale * S);
                arm.Pose(shoulder, wrist, prot, ArmRig.ElbowHint(cam, true));
                return;
            }
            if (tool == ToolId.Brush || tool == ToolId.GravelVac || tool == ToolId.Net || tool == ToolId.Mop)
            {
                // hold long handles where a hand naturally is (in front of the chest), not at the very top by the face
                var axis = model.up;
                var top = gp;
                float len = Vector3.Dot(top - model.position, axis);
                var bottom = top - axis * Mathf.Max(0f, len - 0.3f * S); // never closer than 0.3 m to the working end
                // pick the spot on the handle that is a comfortable arm's length from the shoulder and not above the chest
                float best = float.MaxValue;
                for (int i = 0; i <= 24; i++)
                {
                    var c = Vector3.Lerp(bottom, top, i / 24f);
                    float cost = Mathf.Abs((c - shoulder).magnitude - 0.55f * S);
                    if (cam != null)
                    {
                        var lc = cam.InverseTransformPoint(c);
                        cost += Mathf.Max(0f, lc.y + 0.12f * S) * 2.5f;  // hand higher than the chest
                        cost += Mathf.Max(0f, 0.25f * S - lc.z) * 2f;    // hand right in front of the face
                    }
                    if (cost < best) { best = cost; gp = c; }
                }
                fwd = gp - shoulder; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
                up = Vector3.Cross(fwd, -Vector3.ProjectOnPlane(axisHint, fwd).normalized);
                if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
                rot = Quaternion.LookRotation(fwd, up.normalized);
            }
            arm.Pose(shoulder, gp - rot * ArmRig.FistCentre * S, rot, ArmRig.ElbowHint(cam, true));
        }

        /// <summary>Sizes the tool (and the arm) for a body scale: 1 = full size, World.TinyScale = a tiny diver.</summary>
        public void SetScale(float s)
        {
            if (Mathf.Abs(S - s) < 1e-5f && Mathf.Abs(transform.localScale.x - s) < 1e-5f) return;
            S = s;
            var ps = transform.parent != null ? transform.parent.lossyScale.x : 1f;
            transform.localScale = Vector3.one * (s / Mathf.Max(1e-4f, ps));
        }

        /// <summary>Direction of a long handle reaching from p (inside a tank) up and out through the top
        /// opening towards the user; len = a handle long enough to stick out above the rim.</summary>
        public static Vector3 PoleDir(TankView tv, Vector3 p, Vector3 eye, out float len)
        {
            var toEye = eye - p; toEye.y = 0;
            toEye = toEye.sqrMagnitude > 1e-4f ? toEye.normalized : Vector3.back;
            var d = (Vector3.up + toEye * 0.55f).normalized;
            len = 1f;
            if (tv == null) return d;
            var lp = tv.WorldToLocal(p);
            var ld = tv.transform.InverseTransformDirection(d);
            float rim = tv.glassBottom + tv.Inner.y;
            float hx = tv.Inner.x * 0.5f - 0.04f, hz = tv.Inner.z * 0.5f - 0.04f;
            if (ld.y > 0.05f && lp.y < rim)
            {
                float t = (rim - lp.y) / ld.y;
                var at = lp + ld * t;
                if (Mathf.Abs(at.x) > hx || Mathf.Abs(at.z) > hz)
                {
                    var target = new Vector3(Mathf.Clamp(at.x, -hx, hx), rim, Mathf.Clamp(at.z, -hz, hz));
                    ld = (target - lp).normalized;
                    if (ld.y < 0.2f) { ld.y = 0.2f; ld.Normalize(); }
                    d = tv.transform.TransformDirection(ld);
                    t = (rim - lp.y) / Mathf.Max(0.05f, ld.y);
                }
                len = Mathf.Clamp(t + 0.5f, 0.9f, 2.4f);
            }
            return d;
        }
    }
}

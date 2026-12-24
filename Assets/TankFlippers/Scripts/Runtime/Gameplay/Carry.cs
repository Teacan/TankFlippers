using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>How a held prop is carried: two hands flat on its sides (boxes and anything big), one fist round a
    /// handle (bucket, suitcase, gravel sacks, fish bags) or one cupped hand under it (small things).</summary>
    public enum CarryStyle : byte { Two, Handle, Palm }

    /// <summary>Carry poses. Where a held prop sits (first person: in view, in front of the camera; other players:
    /// in the hands of their rig) and where the hands go so they really hold it: palms on the faces, fingers round
    /// the handle, the item resting in the palm. Each prop is measured once in its own upright frame
    /// ("L": world = T.position + T.rotation * l, unscaled).</summary>
    public static class Carry
    {
        public class Shape
        {
            public CarryStyle style;
            public Vector3 min, max;                 // L-frame bounds
            public Vector3 grip;                     // Handle: where the fist closes (L-frame)
            public Vector3 axis = Vector3.right;     // Handle: the handle's direction (L-frame)
            public float curl = 0.86f;               // Handle: how tight the fist is
            public Vector3 support;                  // Palm: where it rests on the palm (L-frame), under its main body
            public Mesh mesh;
            public int item;
            public Matrix4x4 toL, toMesh;            // mesh space <-> L-frame
            public readonly Dictionary<int, (Vector3 gR, Vector3 nR, Vector3 gL, Vector3 nL)> sides =
                new Dictionary<int, (Vector3, Vector3, Vector3, Vector3)>();
            public Vector3 Centre => (min + max) * 0.5f;
            public Vector3 Size => max - min;
            public Vector3 Bottom => new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f);
        }

        /// <summary>A hand target: wrist position and rotation (ArmRig convention: fingers +z, back of the hand +y).</summary>
        public struct Hand { public Vector3 wrist; public Quaternion rot; public float curl, thumb; }

        static readonly Dictionary<int, Shape> shapes = new Dictionary<int, Shape>();
        /// <summary>Test only (`-tf_test carry`): the local player carries like everyone else sees it, for shots of
        /// their own body from outside.</summary>
        public static bool ShowSelf;
        static readonly Vector3 PalmCentre = new Vector3(0, -0.016f, 0.046f); // hand-local, unscaled

        public static Shape Of(PropRt p)
        {
            var mf = p.v != null ? p.v.mf : null;
            var mesh = mf != null ? mf.sharedMesh : null;
            if (shapes.TryGetValue(p.id, out var s) && s.mesh == mesh && s.item == p.def.id) return s;
            s = Measure(p, mesh, mf != null ? mf.transform : p.T);
            shapes[p.id] = s;
            return s;
        }

        static Shape Measure(PropRt p, Mesh mesh, Transform vis)
        {
            var s = new Shape { mesh = mesh, item = p.def.id };
            var b = mesh != null ? mesh.bounds : new Bounds(new Vector3(0, 0.1f, 0), Vector3.one * 0.2f);
            var inv = Quaternion.Inverse(p.T.rotation);
            var org = p.T.position;
            s.toL = Matrix4x4.Rotate(inv) * Matrix4x4.Translate(-org) * vis.localToWorldMatrix;
            s.toMesh = s.toL.inverse;
            Vector3 L(Vector3 meshPoint) => s.toL.MultiplyPoint3x4(meshPoint);
            Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var c = b.center
                    + Vector3.Scale(b.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1));
                var l = L(c);
                mn = Vector3.Min(mn, l);
                mx = Vector3.Max(mx, l);
            }
            s.min = mn;
            s.max = mx;
            // handles, in the model's own coordinates (PropArt)
            Vector3? g = null;
            var m = p.def.model;
            if (m == PM.TCarrier || m == PM.CritterBox) { g = new Vector3(0, 0.222f, 0); s.curl = 0.9f; } // (the handle on the lid)
            else if (m == PM.Bucket) g = new Vector3(0, 0.445f, 0.042f);                       // the grip on top of the wire bail
            else if (m == PM.TableCase) g = new Vector3(0, 0.528f, 0);                    // the leather handle
            else if (m == PM.FishBag) { g = new Vector3(0, 0.183f, 0); s.curl = 0.95f; }  // the knot
            // the sack's tied neck
            else if (p.def.substrate >= 0 && FloorArt.Get(p.def.substrate).pack == 0)
            {
                g = new Vector3(0, 0.276f, 0);
                s.curl = 0.7f;
            }
            if (g.HasValue && mesh != null)
            {
                s.style = CarryStyle.Handle;
                s.grip = L(g.Value);
                s.axis = (inv * vis.TransformDirection(Vector3.right)).normalized;
                return s;
            }
            var sz = mx - mn;
            s.support = Support(s);
            bool big = p.def.cat == ItemCat.Care || m == PM.Package || m == PM.TankBox || Mathf.Max(sz.x, sz.z) > 0.34f || sz.y > 0.42f
                || sz.x * sz.y * sz.z > 0.018f;
            s.style = big ? CarryStyle.Two : CarryStyle.Palm;
            return s;
        }

        /// <summary>A ray against the prop's real mesh, in the L-frame (metres).</summary>
        static bool RayL(Shape s, Vector3 o, Vector3 d, float max, out Vector3 hit, out Vector3 n)
        {
            hit = o;
            n = -d;
            if (s.mesh == null) return false;
            var om = s.toMesh.MultiplyPoint3x4(o);
            var dm = s.toMesh.MultiplyVector(d.normalized);
            if (!MeshRay.CastLocal(s.mesh, om, dm, max, out float t, out var nm)) return false;
            hit = s.toL.MultiplyPoint3x4(om + dm * t);
            n = s.toL.MultiplyVector(nm).normalized;
            return true;
        }

        /// <summary>Where a cupped palm goes under it: under its main body (a tube, a hook or a fin at one side
        /// shouldn't hold the whole thing up in the air). Rays come up from below on a grid; the palm (4.5 cm round)
        /// goes to the spot nearest the middle that is solid all over, at a low (25 %) height of what's above it.</summary>
        static Vector3 Support(Shape s)
        {
            const int N = 7;
            var sz = s.Size;
            var h = new float[N, N];
            var ok = new bool[N, N];
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float x = Mathf.Lerp(s.min.x + sz.x * 0.1f, s.max.x - sz.x * 0.1f, i / (N - 1f));
                    float z = Mathf.Lerp(s.min.z + sz.z * 0.1f, s.max.z - sz.z * 0.1f, j / (N - 1f));
                    ok[i, j] = RayL(s, new Vector3(x, s.min.y - 0.05f, z), Vector3.up, sz.y + 0.1f, out var hp, out _);
                    h[i, j] = ok[i, j] ? hp.y : 0f;
                }
            var c = s.Centre;
            var hs = new List<float>();
            float best = float.NegativeInfinity;
            var at = s.Bottom;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float x = Mathf.Lerp(s.min.x + sz.x * 0.1f, s.max.x - sz.x * 0.1f, i / (N - 1f));
                    float z = Mathf.Lerp(s.min.z + sz.z * 0.1f, s.max.z - sz.z * 0.1f, j / (N - 1f));
                    int all = 0;
                    hs.Clear();
                    for (int a = 0; a < N; a++)
                        for (int b = 0; b < N; b++)
                        {
                            float xa = Mathf.Lerp(s.min.x + sz.x * 0.1f, s.max.x - sz.x * 0.1f, a / (N - 1f));
                            float zb = Mathf.Lerp(s.min.z + sz.z * 0.1f, s.max.z - sz.z * 0.1f, b / (N - 1f));
                            if ((xa - x) * (xa - x) + (zb - z) * (zb - z) > 0.045f * 0.045f) continue;
                            all++;
                            if (ok[a, b]) hs.Add(h[a, b]);
                        }
                    if (all == 0 || hs.Count < all * 0.5f) continue;
                    hs.Sort();
                    float low = hs[Mathf.Min(hs.Count - 1, hs.Count / 4)];
                    float cover = hs.Count / (float)all;
                    float score = cover * 0.2f - new Vector2(x - c.x, z - c.z).magnitude - (cover < 0.85f ? 1f : 0f);
                    if (score > best) { best = score; at = new Vector3(x, low, z); }
                }
            return at;
        }

        /// <summary>Two-handed grips on the real surface (L-frame): at the grip height, near the side facing the
        /// carrier, on the two faces across their body. Falls back to the bounds where the mesh can't be hit.</summary>
        static (Vector3 gR, Vector3 nR, Vector3 gL, Vector3 nL) Sides(Shape s, Vector3 across, Vector3 depth)
        {
            int key = (Mathf.Abs(across.x) > 0.5f ? 1 : 0) | (across.x + across.z > 0 ? 2 : 0) | (depth.x + depth.z > 0 ? 4 : 0);
            if (s.sides.TryGetValue(key, out var r)) return r;
            var sz = s.Size;
            var c = s.Centre;
            float w = Mathf.Abs(Vector3.Dot(sz, across)) * 0.5f, hd = Mathf.Abs(Vector3.Dot(sz, depth)) * 0.5f;
            var near = c - depth * (hd - Mathf.Min(0.065f, hd * 0.6f));
            (Vector3, Vector3) Side(Vector3 ax)
            {
                // from the top down: the first height where the mesh is there, not deep inside the bounds
                for (int k = 0; k < 4; k++)
                {
                    float y = s.max.y - Mathf.Min(0.055f, sz.y * 0.3f) - k * sz.y * 0.18f;
                    var o = new Vector3(near.x, y, near.z) + ax * (w + 0.1f);
                    if (RayL(s, o, -ax, w * 2f + 0.2f, out var hp, out var n)
                        && Vector3.Dot(hp - new Vector3(near.x, y, near.z), ax) > w * 0.35f)
                        return (hp, Vector3.Dot(n, ax) > 0.2f ? n : ax);
                }
                return (new Vector3(near.x, s.max.y - Mathf.Min(0.055f, sz.y * 0.3f), near.z) + ax * w, ax);
            }
            var (gR, nR) = Side(across);
            var (gL, nL) = Side(-across);
            r = (gR, nR, gL, nL);
            s.sides[key] = r;
            return r;
        }

        static void Frame(float yaw, out Vector3 F, out Vector3 R)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            F = q * Vector3.forward;
            R = q * Vector3.right;
        }

        /// <summary>A handle item's yaw so its handle runs along `want` (horizontal).</summary>
        static Quaternion HandleRot(Shape s, Vector3 want)
        {
            float aL = Mathf.Atan2(s.axis.x, s.axis.z) * Mathf.Rad2Deg;
            float aW = Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(0, aW - aL, 0);
        }

        // ================================================================== first person

        /// <summary>Where the local player's held prop sits: in view, in front of the eye, leaning with the view a
        /// little (look down and it comes along), bobbing with the steps.</summary>
        /// <summary>Some things show their carrier the front: a display tray full of fish food.</summary>
        public static float Turn(PropRt p) => p.def.cat == ItemCat.Care || p.def.backdrop >= 0 ? 180f : 0f;

        public static (Vector3 pos, Quaternion rot) FirstPerson(Transform cam, float holdYaw, PropRt p)
        {
            var s = Of(p);
            var e = cam.eulerAngles;
            float yaw = e.y, pitch = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -60f, 75f);
            Frame(yaw, out var F, out var R);
            var U = Vector3.up;
            var eye = cam.position;
            var pc = PlayerController.I;
            float spd = pc != null ? pc.Speed : 0f;
            float bob = Mathf.Abs(Mathf.Sin(Time.time * (6f + spd * 1.5f))) * 0.012f * Mathf.Clamp01(spd / 5f);
            switch (s.style)
            {
                case CarryStyle.Two:
                    {
                        var rot = Quaternion.Euler(0, yaw + holdYaw + Turn(p), 0);
                        var sz = s.Size;
                        // how deep it is along the view, whichever way round it's turned
                        float hd = Mathf.Abs(Vector3.Dot(rot * Vector3.right, F)) * sz.x * 0.5f
                            + Mathf.Abs(Vector3.Dot(rot * Vector3.forward, F)) * sz.z * 0.5f;
                        // held up against the chest: the near face 0.42 m ahead, the top a hand under the chin
                        var want = F * (0.42f + hd) + U * (-0.2f - sz.y * 0.5f + bob);
                        if (p.def.backdrop >= 0)
                        {
                            // a backdrop: the picture towards you, low and leaning away, so you see the tank you want to put it in
                            rot = Quaternion.AngleAxis(42f, R) * rot;
                            want = F * 0.6f + U * (-0.42f + bob);
                        }
                        want = Quaternion.AngleAxis(pitch * 0.3f, R) * want;
                        return (eye + want - rot * s.Centre, rot);
                    }
                case CarryStyle.Handle:
                    {
                        // hanging from the right fist, the handle across the view, swinging as you walk and turn
                        var rot = HandleRot(s, R);
                        var fist = eye + Quaternion.AngleAxis(pitch * 0.55f, R) * (R * 0.27f + U * (-0.2f + bob * 0.5f) + F * 0.52f);
                        rot = Swing(p.id, fist, F, R, (s.grip - s.Centre).magnitude) * rot;
                        return (fist - rot * s.grip, rot);
                    }
                default:
                    {
                        // sitting in the cupped right hand
                        var rot = Quaternion.Euler(0, yaw + holdYaw, 0);
                        var palm = Quaternion.AngleAxis(pitch * 0.5f, R) * (R * 0.2f + U * (-0.25f + bob) + F * 0.45f);
                        return (eye + palm + U * 0.006f - rot * s.support, rot);
                    }
            }
        }

        // a pendulum for whatever hangs from the local player's fist (angles: how far its bottom swings forward / right)
        static Vector3 swPos, swV;
        static Vector2 swAng, swVel;
        static int swFrame = -1, swProp = -1;

        static Quaternion Swing(int prop, Vector3 fist, Vector3 F, Vector3 R, float len)
        {
            if (Time.frameCount != swFrame)
            {
                float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.05f);
                if (swProp != prop || Time.frameCount - swFrame > 2)
                {
                    swPos = fist;
                    swV = Vector3.zero;
                    swAng = swVel = Vector2.zero;
                }
                var v = (fist - swPos) / dt;
                var a = Vector3.ClampMagnitude((v - swV) / dt, 60f);
                swPos = fist;
                swV = v;
                float L = Mathf.Max(0.12f, len);
                var acc = new Vector2(Vector3.Dot(a, F), Vector3.Dot(a, R)) * 0.5f; // calmer than real: it shouldn't slosh at every turn
                swVel += (-(9.81f / L) * swAng - 3.2f * swVel - acc / L) * dt; // the fist speeds up, what hangs from it lags behind
                swAng = Vector2.ClampMagnitude(swAng + swVel * dt, 0.35f);
                swFrame = Time.frameCount;
                swProp = prop;
            }
            return Quaternion.AngleAxis(swAng.x * Mathf.Rad2Deg, -R) * Quaternion.AngleAxis(swAng.y * Mathf.Rad2Deg, F);
        }

        /// <summary>First-person shoulders, in camera space like the tool view model's: looking down, the upper arms
        /// stay below the view instead of filling it.</summary>
        public static Vector3 Shoulder(Transform cam, bool right) => cam.TransformPoint(new Vector3(right ? 0.21f : -0.21f, -0.3f, -0.12f));

        public static Vector3 ElbowHint(Transform cam, bool right) =>
            cam.TransformDirection(new Vector3(right ? 0.75f : -0.75f, -1f, -0.3f)).normalized;

        /// <summary>Where the local player's hands go on the prop as it is right now (it trails the hold pose a
        /// little, the hands stay on it). `two` is false when only the right hand holds it.</summary>
        public static void FirstPersonHands(Transform cam, PropRt p, out Hand right, out Hand left, out bool two)
        {
            var s = Of(p);
            var rot = p.T.rotation;
            var pos = p.T.position;
            var inv = Quaternion.Inverse(rot);
            Frame(cam.eulerAngles.y, out var F, out var R);
            var U = Vector3.up;
            var sz = s.Size;
            left = default;
            switch (s.style)
            {
                case CarryStyle.Two:
                    {
                        two = true;
                        // the hands go on the two faces that run most across the view, near the side facing you,
                        // palms flat, fingers forward and a little down, the thumbs over the top edge
                        var ax = rot * Vector3.right;
                        var az = rot * Vector3.forward;
                        bool useX = Mathf.Abs(Vector3.Dot(ax, R)) >= Mathf.Abs(Vector3.Dot(az, R));
                        var across = useX ? ax : az;
                        if (Vector3.Dot(across, R) < 0) across = -across;
                        var depth = useX ? az : ax;
                        if (Vector3.Dot(depth, F) < 0) depth = -depth;
                        var g = Sides(s, Snap(inv * across), Snap(inv * depth));
                        var f = depth * 0.94f - U * 0.34f;
                        right = Palm(pos + rot * g.gR, rot * g.nR, f, 0.2f, 0.42f);
                        left = Palm(pos + rot * g.gL, rot * g.nL, f, 0.2f, 0.42f);
                        return;
                    }
                case CarryStyle.Handle:
                    {
                        two = false;
                        var g = pos + rot * s.grip;
                        // the thumb points inwards
                        var axis = rot * s.axis;
                        if (Vector3.Dot(axis, R) > 0) axis = -axis;
                        var fore = Shoulder(cam, true) + Vector3.down * 0.12f - g;
                        right = Fist(g, axis, fore, s.curl);
                        return;
                    }
                default:
                    {
                        two = false;
                        // palm up under the item, fingers forward and in, curling up its sides (more round small things)
                        var f = (F * 0.85f - R * 0.45f + U * 0.16f);
                        float width = Mathf.Min(sz.x, sz.z);
                        float curl = Mathf.Lerp(0.62f, 0.3f, Mathf.InverseLerp(0.04f, 0.2f, width));
                        right = Palm(pos + rot * s.support, -U, f, curl, curl * 0.85f);
                        return;
                    }
            }
        }

        /// <summary>The L-frame axis (±x / ±z) closest to `v`.</summary>
        static Vector3 Snap(Vector3 v) => Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0, 0)
            : new Vector3(0, 0, Mathf.Sign(v.z));

        /// <summary>A hand laid on a surface: the palm centre on `g`, the back of the hand along the surface normal
        /// `n`, the fingers along `f`.</summary>
        public static Hand Palm(Vector3 g, Vector3 n, Vector3 f, float curl, float thumb, float scale = 1f)
        {
            n.Normalize();
            var ff = Vector3.ProjectOnPlane(f, n);
            if (ff.sqrMagnitude < 1e-6f) ff = Vector3.ProjectOnPlane(Vector3.forward, n);
            var rot = Quaternion.LookRotation(ff.normalized, n);
            return new Hand { wrist = g + n * 0.004f * scale - rot * (PalmCentre * ArmRig.HandScale * scale), rot = rot, curl = curl,
                thumb = thumb };
        }

        /// <summary>A fist closed round a handle through `g` running along `axis` (the thumb points along it), the
        /// forearm leaving towards `forearm`.</summary>
        public static Hand Fist(Vector3 g, Vector3 axis, Vector3 forearm, float curl, float scale = 1f)
        {
            var f = -forearm.normalized;
            var a = Vector3.ProjectOnPlane(axis, f);
            if (a.sqrMagnitude < 1e-5f) a = Vector3.ProjectOnPlane(Vector3.up, f);
            a.Normalize();
            var rot = Quaternion.LookRotation(f, Vector3.Cross(f, -a));
            return new Hand { wrist = g - rot * ArmRig.FistCentre * scale, rot = rot, curl = curl, thumb = 0.72f };
        }

        // ================================================================== other players (CharRig)

        /// <summary>A remote player's carry: where the prop goes and how the rig's (straight) arms point so their
        /// hands meet it. Arm directions are world space from the shoulder pivots; palm normals say which way each
        /// palm faces.</summary>
        public struct Rig
        {
            public Vector3 pos;
            public Quaternion rot;
            public Vector3 dirR, palmR, dirL, palmL;
            public bool left, fistR;
        }

        public static bool ThirdPerson(NetPlayer np, PropRt p, out Rig t)
        {
            t = default;
            var rig = np.rig;
            if (rig == null || rig.armR == null || rig.armL == null || rig.palmR == null || rig.palmL == null || rig.fistR == null)
                return false;
            var s = Of(p);
            Frame(np.yaw, out var F, out var R);
            var U = Vector3.up;
            var SR = rig.armR.position;
            var SL = rig.armL.position;
            var sz = s.Size;
            switch (s.style)
            {
                case CarryStyle.Two:
                    {
                        // arms forward round the box, palms flat on its sides
                        var rot = Quaternion.Euler(0, np.yaw + np.holdYaw, 0);
                        var ax = rot * Vector3.right;
                        var az = rot * Vector3.forward;
                        bool useX = Mathf.Abs(Vector3.Dot(ax, R)) >= Mathf.Abs(Vector3.Dot(az, R));
                        float w = (useX ? sz.x : sz.z) * 0.5f, hd = (useX ? sz.z : sz.x) * 0.5f;
                        float reach = Vector3.Distance(SR, rig.palmR.position);
                        float sh = Vector3.Distance(SR, SL) * 0.5f;
                        float d = Mathf.Clamp(w + 0.012f - sh, -0.45f * reach, 0.8f * reach);
                        float r = Mathf.Sqrt(Mathf.Max(0.0001f, reach * reach - d * d));
                        float sinP = Mathf.Clamp((hd + 0.14f) / r, 0.62f, 0.98f), cosP = Mathf.Sqrt(1f - sinP * sinP);
                        var fwd = -U * cosP + F * sinP;
                        var PR = SR + R * d + fwd * r;
                        var PL = SL - R * d + fwd * r;
                        var c = s.Centre;
                        var mid = new Vector3(c.x, s.min.y + sz.y * 0.5f, c.z);
                        t.pos = (PR + PL) * 0.5f - rot * mid;
                        t.rot = rot;
                        t.dirR = PR - SR;
                        t.dirL = PL - SL;
                        t.palmR = -R;
                        t.palmL = R;
                        t.left = true;
                        return true;
                    }
                case CarryStyle.Handle:
                    {
                        // hanging at the side, the handle along the way they walk (like a suitcase)
                        var rot = HandleRot(s, F);
                        var dir = (R * 0.13f - U * 0.97f + F * 0.18f).normalized;
                        var P = SR + dir * Vector3.Distance(SR, rig.fistR.position);
                        t.pos = P - rot * s.grip;
                        t.rot = rot;
                        t.dirR = dir;
                        t.palmR = -R;
                        t.fistR = true;
                        return true;
                    }
                default:
                    {
                        // carried on the flat hand, arm forward, like a waiter
                        var rot = Quaternion.Euler(0, np.yaw + np.holdYaw, 0);
                        var dir = (R * 0.05f - U * 0.62f + F * 0.78f).normalized;
                        var P = SR + dir * Vector3.Distance(SR, rig.palmR.position);
                        t.pos = P + U * 0.012f - rot * s.support;
                        t.rot = rot;
                        t.dirR = dir;
                        t.palmR = U;
                        return true;
                    }
            }
        }

        /// <summary>The arm's local rotation (relative to its parent) that points its palm marker along `dir` with the
        /// palm facing `palm`.</summary>
        public static Quaternion ArmRot(Transform arm, Transform marker, Vector3 dir, Vector3 palm, bool right) =>
            ArmRot(arm, marker.localPosition, dir, palm, right);

        public static Quaternion ArmRot(Transform arm, Vector3 marker, Vector3 dir, Vector3 palm, bool right)
        {
            var parent = arm.parent;
            var aLocal = marker.normalized;
            var nLocal = right ? Vector3.left : Vector3.right; // the back of the hand faces outwards (CharArt.Limb)
            var dP = parent.InverseTransformDirection(dir.normalized);
            var nP = parent.InverseTransformDirection(palm.normalized);
            if (Mathf.Abs(Vector3.Dot(dP, nP)) > 0.999f) nP = parent.InverseTransformDirection(Vector3.up);
            return Quaternion.LookRotation(dP, nP) * Quaternion.Inverse(Quaternion.LookRotation(aLocal, nLocal));
        }
    }
}

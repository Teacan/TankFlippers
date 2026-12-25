using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A tool as it exists in the world while it is being used: a sponge pressed onto the glass
    /// (the Magnet Sponge with its second pad on the far side), a brush or gravel vac reaching into the tank from
    /// above, a net dipped into the water, the siphon hooked over the rim. For the local player it also draws
    /// their own sleeve and hand reaching from the bottom of the screen to the grip.</summary>
    public class WorldTool : MonoBehaviour
    {
        public ToolId tool;
        public int Tier => tier;
        public Transform model, inner, gravel, bag, grip;
        public HoseLine tail;
        public float hoopR = 0.14f;
        /// <summary>Body scale of whoever uses it (World.TinyScale for a tiny diver): offsets and reach shrink with it.
        /// The root's localScale is set to the same value, so the model and the arm shrink too.</summary>
        public float S = 1f;
        ArmRig arm;
        MeshFilter mf, clearMf;
        Color32 accent;
        int tier;
        // the gravel vac's whirl of stones, the sponge's collar of foam
        float vacExt;
        Transform[] stones;
        Transform foam;
        float foamK, clogNow, whirl;
        /// <summary>Magnet Sponge (tier 3): a second pad rides on the inside of the glass.</summary>
        public bool magnet;
        float builtLen = -1f, builtGrime = -1f;
        bool shut;
        readonly List<Vector3> tailPts = new List<Vector3>(8);

        public static WorldTool Create(ToolId t, int tier, CharLook arm, Transform parent)
        {
            var go = new GameObject("WorldTool_" + t);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WorldTool>();
            w.tool = t;
            w.tier = tier;
            w.accent = ToolKit.Accent(tier);
            w.hoopR = t == ToolId.Net && tier >= 2 ? 0.125f : 0.1f; // small enough to work a nano tank and get into the corners
            var m = new GameObject("Model");
            m.transform.SetParent(go.transform, false);
            w.model = m.transform;
            w.mf = m.AddComponent<MeshFilter>();
            m.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
            var g = new GameObject("Grip").transform;
            g.SetParent(w.model, false);
            w.grip = g;
            var mb = new MB();
            switch (t)
            {
                case ToolId.Sponge:
                    w.magnet = tier >= 3;
                    w.SetGrime(0);
                    g.localPosition = new Vector3(0, 0, -0.11f);
                {
                    // foam squeezed out round the pad while it is scrubbing
                    var fb = new MB();
                    var rng = new System.Random(3);
                    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
                    for (int i = 0; i < 26; i++)
                    {
                        float a = i / 26f * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a),
                            k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 3.6f) + Mathf.Pow(Mathf.Abs(s), 3.6f), -1f / 3.6f),
                            r = R(0.0085f, 0.017f);
                        fb.Sphere(new Vector3(c * k * 0.08f, s * k * 0.052f, -0.006f - R(0f, 0.008f)), new Vector3(r, r, r * 0.8f),
                            i % 3 == 0 ? new Color32(226, 244, 255, 205) : new Color32(255, 255, 255, 205), 6,
                                9); // (alpha < 255 = glows a little: foam is whiter than its surroundings)
                    }
                    w.foam = Mats.MakeObj("Foam", fb.ToMesh("sponge_foam"), Mats.NoInk, w.model, false).transform;
                    w.foam.gameObject.SetActive(false);
                }
                    if (w.magnet)
                    {
                        // the inside pad: rides on the far side of the pane, pulled along by the magnet
                        var sb = new MB();
                        GearArt.SpongeInner(sb, w.accent);
                        var sg = Mats.MakeObj("SpongeInner", sb.ToMesh("sponge_in"), Mats.Vertex, go.transform);
                        w.inner = sg.transform;
                        sg.SetActive(false);
                    }
                    break;
                case HandBrushId:
                    GearArt.HandBrush(mb, w.accent);
                    w.mf.sharedMesh = mb.ToMesh("hand_brush");
                    g.localPosition = GearArt.HandBrushGrip;
                    break;
                case FoodTinId:
                    GearArt.FoodTin(mb);
                    w.mf.sharedMesh = mb.ToMesh("food_tin");
                    g.localPosition = new Vector3(0, -0.008f, 0);
                    break;
                case FoodTubId:
                    BlendArt.Put(mb, "TFoodCrickets", new Vector3(0, -0.03f, 0), Quaternion.identity, 1f);
                    w.mf.sharedMesh = mb.ToMesh("food_tub");
                    g.localPosition = new Vector3(0, -0.008f, 0);
                    break;
                case ToolId.GravelVac:
                {
                    var cb = new MB();
                    GearArt.VacTube(mb, cb, tier, w.accent);
                    w.mf.sharedMesh = mb.ToMesh("vac_world");
                    w.SetClear(cb);
                    g.localPosition = GearArt.VacGrip(0f);
                    var gg = new GameObject("Gravel");
                    gg.transform.SetParent(w.model, false);
                    w.gravel = gg.transform;
                    w.stones = new Transform[18];
                    for (int i = 0; i < w.stones.Length; i++)
                        w.stones[i] = Mats.MakeObj("Stone", Pebble(i % 4), Mats.Vertex, w.gravel, false).transform;
                    w.SetClog(0.3f, 0f);
                    w.tail = HoseLine.Create("VacHose", go.transform, tier >= 3 ? Mats.C32("5a48c8") : Mats.C32("3fae6a"), 0.019f);
                    w.tail.ribbed = true;
                    break;
                }
                case ToolId.Net:
                {
                    var b = new GameObject("Bag").transform;
                    b.SetParent(w.model, false);
                    b.localPosition = GearArt.NetBag(w.hoopR);
                    w.bag = b;
                    break;
                }
                case ToolId.Glove:
                    w.hoopR = 0.07f;
                    w.bag = new GameObject("Bag").transform;
                    w.bag.SetParent(w.model, false);
                    w.bag.localPosition = GearArt.GlovePalm;
                    break;
                case BroomId:
                {
                    BlendArt.Put(mb, "THandBroom", Vector3.zero, Quaternion.identity, 1f);
                    w.mf.sharedMesh = mb.ToMesh("hand_broom");
                    var pb = new MB();
                    BlendArt.Put(pb, "TDustpan", Vector3.zero, Quaternion.identity, 1f);
                    w.inner = Mats.MakeObj("Pan", pb.ToMesh("dustpan"), Mats.Vertex, go.transform).transform;
                    if (arm != null)
                    {
                        w.arm2 = ArmRig.Create("ArmL", go.transform, arm, false, Mats.Vertex);
                        w.arm2.SetHand(0.9f, 0.75f);
                        w.arm2.SnapHand();
                    }
                    break;
                }
                case ToolId.Hose:
                    w.tail = HoseLine.Create("SiphonHose", go.transform, Mats.C32("3a6ad0"), 0.02f);
                    break;
                case ToolId.Mop:
                {
                    var hb = new MB();
                    GearArt.MopHead(hb, 0.4f);
                    var hg = Mats.MakeObj("MopHead", hb.ToMesh("mop_head"), Mats.Vertex, go.transform);
                    w.inner = hg.transform; // the head lies flat on the floor, posed on its own (PoseMop)
                    break;
                }
            }
            if (arm != null)
            {
                w.arm = ArmRig.Create("Arm", go.transform, arm, true, Mats.Vertex);
                // how the hand closes on this tool: around the sponge, a fist on poles
                switch (t)
                {
                    case BroomId: case HandBrushId: w.arm.SetHand(0.9f, 0.75f); break;
                    case ToolId.Sponge: w.arm.SetHand(0.34f, 0.3f); break;
                    case FoodTubId: case FoodTinId: w.arm.SetHand(0.62f, 0.55f); break;
                    default: w.arm.SetHand(0.86f, 0.72f); break;
                }
                w.arm.SnapHand();
                w.ShowArm(false); // shown by PoseArm
            }
            return w;
        }

        /// <summary>The small scrub brush used for cleaning objects in the hands (not a selectable tool).</summary>
        public const ToolId HandBrushId = (ToolId)30;
        /// <summary>The fish food tin shaken over a tank (not a selectable tool either).</summary>
        public const ToolId FoodTinId = (ToolId)31, FoodTubId = (ToolId)33;
        /// <summary>Hand broom and dustpan, for the old floor of a tank.</summary>
        public const ToolId BroomId = (ToolId)34;

        ArmRig arm2;
        Transform heap;
        int heapSub = -1;

        /// <summary>One stroke of the broom takes this long (seconds).</summary>
        public const float StrokeTime = 0.5f;

        /// <summary>Sweeping the bed of a tank onto the dustpan: the pan stands on the near side with its mouth away from the user, the
        /// broom brings the floor in. `t` = seconds since the start, `fill` = how full the pan is, `cam` = the user's own camera (null:
        /// somebody else, no arms).</summary>
        public void PoseSweep(TankView tv, Vector3 p, Vector3 eye, float t, float fill, int sub, Transform cam)
        {
            Vector3 at = tv.WorldToLocal(p), e = tv.WorldToLocal(eye), sz = tv.spec.size;
            // the side of the tank they stand at
            bool alongX = Mathf.Abs(e.x) / sz.x > Mathf.Abs(e.z) / sz.z * 1.3f;
            var u = alongX ? new Vector3(Mathf.Sign(e.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(e.z));
            var right = Vector3.Cross(Vector3.up, -u);
            float deep = alongX ? sz.x : sz.z, wide = alongX ? sz.z : sz.x;
            float k = Mathf.Clamp(Mathf.Min(deep / 0.46f, wide / 0.36f), 0.5f, 1f);
            // m = the pan's mouth
            float lo = -deep * 0.5f + 0.17f * k, hi = Mathf.Max(lo, deep * 0.5f - 0.29f * k), side = Mathf.Max(0f, wide * 0.5f - 0.15f * k);
            var m = u * Mathf.Clamp(Vector3.Dot(at, u), lo, hi) + right * Mathf.Clamp(Vector3.Dot(at, right), -side, side);
            m.y = tv.BedY(m.x, m.z) + 0.003f;
            var q = tv.transform.rotation;
            var prot = Quaternion.LookRotation(-u) * Quaternion.Euler(13f, 0, 0);
            inner.SetPositionAndRotation(tv.LocalToWorld(m - prot * new Vector3(0, 0.003f, 0.086f) * k), q * prot);
            inner.localScale = Vector3.one * k;
            if (sub != heapSub)
            {
                heapSub = sub;
                if (heap != null) Destroy(heap.gameObject);
                heap = PanView.Heap(inner, sub);
            }
            PanView.Fill(heap, fill);
            // the broom: in along the floor, back through the air
            float s = Mathf.Repeat(t / StrokeTime, 1f), way, lift, lean;
            if (s < 0.6f)
            {
                way = Mathf.SmoothStep(0f, 1f, s / 0.6f);
                lift = 0f;
                lean = 16f;
            }
            else
            {
                float b = (s - 0.6f) / 0.4f;
                way = 1f - Mathf.SmoothStep(0f, 1f, b);
                lift = Mathf.Sin(b * Mathf.PI) * 0.045f;
                lean = Mathf.Lerp(16f, -10f, Mathf.Sin(b * Mathf.PI));
            }
            var tip = m - u * Mathf.Lerp(0.16f, 0.015f, way) * k;
            tip.y = Mathf.Max(m.y, tv.BedY(tip.x, tip.z)) + (0.004f + lift) * k;
            var brot = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, u))
                * Quaternion.LookRotation(Quaternion.AngleAxis(12f, Vector3.up) * -right + Vector3.up * -0.12f);
            model.SetPositionAndRotation(tv.LocalToWorld(tip - brot * new Vector3(0, -0.056f, 0.165f) * k), q * brot);
            model.localScale = Vector3.one * k;
            if (arm == null || cam == null) return;
            // in through open doors, or over the rim: then the shoulders are up there, above the glass
            Vector3 sr, sl;
            if (tv.FrontReach(eye))
            {
                sr = cam.TransformPoint(new Vector3(0.22f, -0.4f, -0.1f));
                sl = cam.TransformPoint(new Vector3(-0.22f, -0.4f, -0.1f));
            }
            else
            {
                var over = u * (deep * 0.5f + 0.06f) + right * Vector3.Dot(m, right) + Vector3.up * (tv.glassBottom + sz.y + 0.22f);
                sr = tv.LocalToWorld(over + right * 0.2f);
                sl = tv.LocalToWorld(over - right * 0.2f);
            }
            PoseArm(sr, model.forward);
            arm2.Show(!HurtView.Mine);
            var gp = inner.TransformPoint(new Vector3(0, 0.052f, -0.165f));
            var fwd = (gp - sl).normalized;
            var up = Vector3.Cross(fwd, Vector3.ProjectOnPlane(inner.forward, fwd).normalized);
            var rot = Quaternion.LookRotation(fwd, up.sqrMagnitude < 1e-4f ? Vector3.up : up.normalized);
            arm2.Pose(sl, gp - rot * ArmRig.FistCentre, rot, ArmRig.ElbowHint(cam, false));
        }

        static readonly Mesh[] pebbles = new Mesh[4];
        static Mesh Pebble(int i)
        {
            if (pebbles[i] == null)
            {
                var b = new MB();
                GearArt.VacPebble(b, i);
                pebbles[i] = b.ToMesh("vac_pebble");
            }
            return pebbles[i];
        }

        void SetClear(MB b)
        {
            if (clearMf == null) clearMf = Mats.MakeObj("Clear", null, Mats.Clear, model, false).GetComponent<MeshFilter>();
            if (clearMf.sharedMesh != null) Destroy(clearMf.sharedMesh);
            clearMf.sharedMesh = b.ToMesh("tool_clear");
        }

        public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

        /// <summary>Every frame the tool works: the foam round the sponge (0..1 = how hard it scrubs), water pulsing in the hose.</summary>
        public void Work(float k, float dt)
        {
            if (foam != null)
            {
                foamK = Mathf.MoveTowards(foamK, Mathf.Clamp01(k * 1.6f), dt * (k > 0.05f ? 2.6f : 0.7f));
                bool on = foamK > 0.03f;
                if (foam.gameObject.activeSelf != on) foam.gameObject.SetActive(on);
                float b = foamK * (1f + 0.05f * Mathf.Sin(Time.time * 17f));
                foam.localScale = new Vector3(0.86f + 0.16f * b, 0.8f + 0.22f * b, 0.4f + 0.9f * b);
            }
            if (tail != null) tail.pulse = Mathf.MoveTowards(tail.pulse, k, dt * 3f);
        }

        /// <summary>The siphon: how far the water stands in its hose, and where the gulp from the last squeeze is.</summary>
        public void Water(float fill, float slug)
        {
            if (tail == null) return;
            tail.fill = fill;
            tail.slug = slug;
        }

        /// <summary>Hand brush on an object: bristles at p (n = surface normal towards the user), the handle pointing back
        /// towards `from` (the hand); a little scrub wobble with `press`.</summary>
        public void PoseHandBrush(Vector3 p, Vector3 n, Vector3 from, float press)
        {
            Smooth(ref p, ref n, press > 0.01f, out float rock);
            var back = Vector3.ProjectOnPlane(from - p, n);
            if (back.sqrMagnitude < 1e-5f) back = UpOn(n);
            sPress = Mathf.Lerp(sPress, press, 1 - Mathf.Exp(-14f * Mathf.Clamp(Time.deltaTime, 1e-4f, 0.1f)));
            model.SetPositionAndRotation(p + n * (0.002f + (1f - sPress) * 0.01f) * S,
                Quaternion.LookRotation(-n, back.normalized) * Quaternion.Euler(0, 0, rock));
            model.localScale = Vector3.one * 0.8f;
        }

        // contact smoothing for the hand-held contact tools: a ray on a low-poly mesh jumps from face to face, so the
        // raw normal made the brush / sponge flicker between angles. The pose eases after the contact (fast enough to
        // stay on it) and the tool rocks a little with the stroke, so it reads as a hand scrubbing, not a decal sliding.
        Vector3 sP, sN;
        float sRock, sPress;
        int sFrame = -10;

        void Smooth(ref Vector3 p, ref Vector3 n, bool scrubbing, out float rock)
        {
            float dt = Mathf.Clamp(Time.deltaTime, 1e-4f, 0.1f);
            if (Time.frameCount - sFrame > 3 || (p - sP).sqrMagnitude > 0.09f || Vector3.Dot(n, sN) < 0.2f)
            {
                sP = p;
                sN = n;
                sRock = 0;
            }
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
            p = sP;
            n = sN;
            rock = sRock;
        }

        // ---- giant tanks: a big head on a telescopic pole
        Transform pole;
        bool giantPose;
        Vector3 gripHome, poleAxis;

        void EndGiant()
        {
            if (!giantPose) return;
            giantPose = false;
            grip.localPosition = gripHome;
            if (pole != null) pole.gameObject.SetActive(false);
            if (inner != null) inner.localScale = Vector3.one;
            if (arm != null) arm.SetHand(0.34f, 0.3f);
        }

        /// <summary>The sponge / magnet head (scaled by G) on a giant pane at p, on a pole down to the user's hands at `hand`.
        /// n = the glass' outward normal, K = the tank's scale (glass thickness), inside = the inner pad is on the far side.</summary>
        public void PoseGiant(Vector3 p, Vector3 n, float G, float press, Vector3 hand, float K, bool inside)
        {
            Smooth(ref p, ref n, tool == ToolId.Sponge, out float rock);
            if (!giantPose)
            {
                giantPose = true;
                gripHome = grip.localPosition;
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
            model.localScale = tool == ToolId.Sponge ? new Vector3(1f + press * 0.1f, 1f + press * 0.1f, 1f - press * 0.32f) * G
                : Vector3.one * G;
            if (inner != null)
            {
                if (inner.gameObject.activeSelf != inside) inner.gameObject.SetActive(inside);
                inner.SetPositionAndRotation(p - n * 0.014f * K, Quaternion.LookRotation(n, UpOn(n)));
                inner.localScale = Vector3.one * G;
            }
            var head = model.TransformPoint(new Vector3(0, 0, -0.105f));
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
            var fwd = hand - shoulder;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            var up = Vector3.Cross(fwd, -Vector3.ProjectOnPlane(poleAxis, fwd).normalized);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
            var rot = Quaternion.LookRotation(fwd, up.normalized);
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform : null;
            arm.Pose(shoulder, hand - rot * ArmRig.FistCentre, rot, ArmRig.ElbowHint(cam, true));
        }

        public void ShowArm(bool on) { if (arm != null) arm.Show(on); }

        /// <summary>Sponge colour shifts from fresh yellow to murky green-brown as it soaks up grime.</summary>
        public void SetGrime(float g)
        {
            if (tool != ToolId.Sponge) return;
            g = Mathf.Round(Mathf.Clamp01(g) * 10f) / 10f;
            if (Mathf.Abs(g - builtGrime) < 0.01f) return;
            builtGrime = g;
            var mb = new MB();
            GearArt.SpongeColors(tier, g, out var c, out var s);
            GearArt.Sponge(mb, c, s, tier);
            if (magnet) GearArt.SpongeMagnetCap(mb, accent);
            if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mb.ToMesh("sponge_world");
        }

        /// <summary>The glove's fingers: closed round something, or open.</summary>
        public void SetShut(bool on)
        {
            if (shut == on) return;
            shut = on;
            builtLen = -1f;
        }

        void EnsureLen(float len)
        {
            if (Mathf.Abs(len - builtLen) < 0.08f) return;
            builtLen = len;
            float ext = Mathf.Max(0f, len - 0.99f); // (PoleDir: the rim is half a metre below `len`; the fist goes 10 cm above it)
            if (tool == ToolId.GravelVac && Mathf.Abs(ext - vacExt) < 0.02f) return;
            var mb = new MB();
            var cb = new MB();
            switch (tool)
            {
                case ToolId.Brush:
                    GearArt.Brush(mb, tier, accent, len);
                    grip.localPosition = GearArt.BrushGrip(len);
                    break;
                case ToolId.Net:
                    GearArt.Net(mb, cb, tier, accent, len, hoopR);
                    grip.localPosition = GearArt.NetGrip(len, hoopR);
                    break;
                case ToolId.Glove:
                    GearArt.Glove(mb, len, shut);
                    grip.localPosition = GearArt.GloveGrip(len);
                    break;
                case ToolId.Hose:
                    GearArt.SiphonHook(mb, cb, len, Mats.C32("3a6ad0"));
                    grip.localPosition = GearArt.SiphonOut(len);
                    break;
                case ToolId.Mop: GearArt.MopPole(mb, accent, len); grip.localPosition = GearArt.MopGrip(len); break;
                case ToolId.GravelVac:
                    vacExt = ext;
                    GearArt.VacTube(mb, cb, tier, accent, ext);
                    grip.localPosition = GearArt.VacGrip(ext);
                    break;
                default: return;
            }
            if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mb.ToMesh("tool_world");
            if (cb.VertCount > 0) SetClear(cb);
        }

        static Vector3 UpOn(Vector3 n)
        {
            var up = Vector3.ProjectOnPlane(Vector3.up, n);
            if (up.sqrMagnitude < 0.01f) up = Vector3.ProjectOnPlane(Vector3.forward, n);
            return up.normalized;
        }

        /// <summary>Sponge pressed onto a surface. n points out of the surface (towards the user).</summary>
        public void PoseSurface(Vector3 p, Vector3 n, float press)
        {
            EndGiant();
            Smooth(ref p, ref n, tool == ToolId.Sponge, out float rock);
            model.SetPositionAndRotation(p + n * 0.003f * S, Quaternion.LookRotation(-n, UpOn(n)) * Quaternion.Euler(0, 0, rock));
            if (tool == ToolId.Sponge) model.localScale = new Vector3(1f + press * 0.1f, 1f + press * 0.1f, 1f - press * 0.32f);
            else model.localScale = Vector3.one;
        }

        /// <summary>The Magnet Sponge's inner pad: p on the inside face of the glass, n = the glass' outward normal.</summary>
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
                    if (into.sqrMagnitude < 0.02f)
                        into = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(-poleDir, Vector3.up) + Vector3.down * 0.3f, poleDir);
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
                case ToolId.Glove:
                {
                    // the palm comes down on them; held level it lies over them like a roof
                    var off = Vector3.ProjectOnPlane(-poleDir, Vector3.up);
                    var palm = Vector3.ProjectOnPlane(Vector3.down + off * 0.7f, poleDir);
                    if (palm.sqrMagnitude < 1e-4f) palm = Vector3.ProjectOnPlane(Vector3.forward, poleDir);
                    var rot = Quaternion.LookRotation(palm.normalized, poleDir);
                    model.SetPositionAndRotation(p - rot * GearArt.GlovePalm, rot);
                    if (off.sqrMagnitude > 1e-4f) bag.rotation = Quaternion.LookRotation(off, Vector3.up);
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

        /// <summary>Stones whirl up the tube, the more the fuller it is (0..1); `dt` 0 = just place them.</summary>
        public void SetClog(float clog, float dt)
        {
            if (stones == null) return;
            clogNow = Mathf.Lerp(clogNow, clog, dt <= 0f ? 1f : 1f - Mathf.Exp(-6f * dt));
            whirl += dt * Mathf.Lerp(1f, 0.25f, clogNow * clogNow);
            float top = 0.07f + 0.33f * clogNow, n = clogNow < 0.02f ? 0f : 3f + clogNow * (stones.Length - 3f);
            for (int i = 0; i < stones.Length; i++)
            {
                float a = i * 2.4f + whirl * (7f + i % 5), u = Mathf.Repeat(i * 0.618f + whirl * (0.5f + (i % 3) * 0.17f), 1f),
                    r = 0.012f + 0.021f * Mathf.Repeat(i * 0.37f, 1f);
                float s = Mathf.Clamp01(n - i) * Mathf.Clamp01(Mathf.Min(u * 8f, (1f - u) * 8f));
                stones[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.022f + u * top, Mathf.Sin(a) * r);
                stones[i].localRotation = Quaternion.Euler(a * 90f, a * 57f, 0);
                stones[i].localScale = Vector3.one * Mathf.Max(0.001f, s);
            }
        }

        /// <summary>Outlet hose (vac / siphon) from the tool's outlet over the rim down to the floor at `floor`.</summary>
        public void PoseTail(Vector3 floor, Vector3 towardsUser)
        {
            if (tail == null) return;
            var outP = tool == ToolId.GravelVac ? model.TransformPoint(GearArt.VacHoseOut(vacExt)) : grip.position;
            tailPts.Clear();
            tailPts.Add(outP);
            if (tool == ToolId.GravelVac)
            {
                // out along the handle, then over to the left and down, clear of the user's face and of the arm on the right
                // (their left, seen from behind the tool)
                var side = Vector3.Cross(Vector3.up, towardsUser).normalized;
                var ax = model.up;
                tailPts.Add(outP + ax * 0.05f + side * 0.02f);
                tailPts.Add(outP + ax * 0.055f + side * 0.13f);
                tailPts.Add(outP + side * 0.27f + towardsUser * 0.08f + Vector3.down * 0.16f);
                floor += side * 0.42f;
            }
            else
            {
                tailPts.Add(outP + Vector3.up * 0.08f + towardsUser * 0.12f);
                var mid = Vector3.Lerp(outP, floor, 0.5f);
                mid.y = Mathf.Max(mid.y, outP.y - 0.15f);
                tailPts.Add(mid + towardsUser * 0.1f);
            }
            tailPts.Add(floor + Vector3.up * 0.15f);
            tailPts.Add(floor + towardsUser * 0.25f);
            tail.Set(tailPts);
        }

        /// <summary>The siphon's hose from the rim to the squeeze bulb in the user's own hand (`end`, entering along -`dir`).</summary>
        public void PoseTailTo(Vector3 end, Vector3 dir, Vector3 towardsUser)
        {
            if (tail == null) return;
            var outP = grip.position;
            float d = Vector3.Distance(outP, end);
            tailPts.Clear();
            tailPts.Add(outP);
            tailPts.Add(outP + Vector3.down * 0.07f + towardsUser * 0.03f);
            var a = outP + Vector3.down * 0.2f + towardsUser * d * 0.22f;
            var b = end + dir * d * 0.3f + Vector3.down * 0.05f;
            tailPts.Add(Vector3.Lerp(a, b, 0.12f));
            tailPts.Add(Vector3.Lerp(a, b, 0.85f) + Vector3.down * 0.03f);
            tailPts.Add(end + dir * 0.05f);
            tailPts.Add(end);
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
            if (tool == ToolId.Sponge || tool == ToolId.Hose) up = Vector3.ProjectOnPlane(Vector3.up, fwd);
            else up = Vector3.Cross(fwd, -Vector3.ProjectOnPlane(axisHint, fwd).normalized); // fist closed around the pole, thumb up
            if (up.sqrMagnitude < 1e-4f) up = Vector3.up;
            var rot = Quaternion.LookRotation(fwd, up.normalized);
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform : null;
            if (tool == ToolId.Sponge)
            {
                // the palm lies flat on the back of the sponge / magnet (the side facing the user), fingers pointing
                // away from the shoulder along the surface and curled over the edge
                var n = -model.forward;
                var back = model.TransformPoint(new Vector3(0, 0, -0.118f));
                var along = Vector3.ProjectOnPlane(back - shoulder, n);
                if (along.sqrMagnitude < 1e-4f) along = UpOn(n);
                var prot = Quaternion.LookRotation(along.normalized, n);
                var wrist = back + n * 0.004f * S - prot * (new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale * S);
                arm.Pose(shoulder, wrist, prot, ArmRig.ElbowHint(cam, true));
                return;
            }
            if (tool == ToolId.Brush || tool == ToolId.GravelVac || tool == ToolId.Net || tool == ToolId.Mop
                || tool == ToolId.Glove)
            {
                // hold long handles where a hand naturally is (in front of the chest), not at the very top by the face
                var axis = model.up;
                var top = gp;
                float len = Vector3.Dot(top - model.position, axis);
                // never closer than 0.3 m to the working end; the vac only by its grip
                var bottom = top - axis * (tool == ToolId.GravelVac ? 0.03f * S : Mathf.Max(0f, len - 0.3f * S));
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
                fwd = gp - shoulder;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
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

        /// <summary>The glove goes in through the front doors when its owner stands in front of them, otherwise over the rim.</summary>
        public static Vector3 GloveDir(TankView tv, Vector3 p, Vector3 eye, out float len)
        {
            if (tv == null || !tv.FrontReach(eye)) return PoleDir(tv, p, eye, out len);
            Vector3 a = tv.WorldToLocal(p), b = tv.WorldToLocal(eye + Vector3.down * 0.32f);
            float z = tv.spec.size.z * 0.5f + 0.01f, hx = Mathf.Max(0.02f, tv.spec.size.x * 0.5f - 0.07f);
            var at = Vector3.Lerp(a, b, Mathf.Clamp01((z - a.z) / Mathf.Max(0.02f, b.z - a.z)));
            tv.DoorSpan(out float y0, out float y1);
            at = new Vector3(Mathf.Clamp(at.x, -hx, hx), Mathf.Clamp(at.y, y0 + 0.05f, Mathf.Max(y0 + 0.06f, y1 - 0.05f)), z);
            // (right behind the pane there is nothing to thread it through)
            var d = z - a.z < 0.07f ? b - a : at - a;
            len = Mathf.Clamp((at - a).magnitude + 0.62f, 0.9f, 2f);
            return tv.transform.TransformDirection(d.normalized);
        }

        /// <summary>Direction of a long handle reaching from p (inside a tank) up and out through the top
        /// opening towards the user; len = a handle long enough to stick out above the rim.</summary>
        public static Vector3 PoleDir(TankView tv, Vector3 p, Vector3 eye, out float len)
        {
            var toEye = eye - p;
            toEye.y = 0;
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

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
        Transform sleeve, hand;
        MeshFilter mf;
        Color32 accent;
        float builtLen = -1f, builtGrime = -1f;
        readonly List<Vector3> tailPts = new List<Vector3>(8);
        static readonly Vector3 FistCentre = new Vector3(0, -0.022f, 0.058f);
        const float HandScale = 1.12f;

        public static WorldTool Create(ToolId t, int tier, CharLook arm, Transform parent)
        {
            var go = new GameObject("WorldTool_" + t);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WorldTool>();
            w.tool = t;
            w.accent = tier >= 3 ? Mats.C32("ffd040") : tier == 2 ? Mats.C32("40e0ff") : Mats.C32("ff6a3a");
            w.hoopR = t == ToolId.Net && tier >= 2 ? 0.18f : 0.14f;
            var m = new GameObject("Model");
            m.transform.SetParent(go.transform, false);
            w.model = m.transform;
            w.mf = m.AddComponent<MeshFilter>();
            m.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
            var g = new GameObject("Grip").transform; g.SetParent(w.model, false); w.grip = g;
            var mb = new MB();
            switch (t)
            {
                case ToolId.Sponge: w.SetGrime(0); g.localPosition = new Vector3(0, 0, -0.11f); break;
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
            }
            if (arm != null)
            {
                Color32 shirt = (Color32)arm.shirt, skin = arm.robot ? Mats.C32("8a98a8") : (Color32)arm.skin;
                var sb = new MB();
                sb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                sb.Cylinder(Vector3.zero, 1f, 0.055f, 0.046f, 12, shirt, false);
                sb.Pop();
                var so = Mats.MakeObj("Sleeve", sb.ToMesh("sleeve"), Mats.Vertex, go.transform, false);
                w.sleeve = so.transform;
                var hb = new MB();
                BodyArt.Hand(hb, Vector3.zero, Quaternion.identity, HandScale, 0.85f, skin, true, null, 0.75f);
                hb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                hb.Cylinder(new Vector3(0, -0.05f, 0), 0.05f, 0.05f, 0.044f, 12, Mats.Shade(shirt, 0.85f), true);
                hb.Pop();
                var ho = Mats.MakeObj("Hand", hb.ToMesh("arm_hand"), Mats.Vertex, go.transform, false);
                w.hand = ho.transform;
                w.ShowArm(false); // shown by PoseArm
            }
            return w;
        }

        public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

        public void ShowArm(bool on)
        {
            if (hand != null && hand.gameObject.activeSelf != on) hand.gameObject.SetActive(on);
            if (sleeve != null && sleeve.gameObject.activeSelf != on) sleeve.gameObject.SetActive(on);
        }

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
            model.SetPositionAndRotation(p + n * 0.003f, Quaternion.LookRotation(-n, UpOn(n)));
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
            if (hand == null) return;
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
            hand.SetPositionAndRotation(gp - rot * (FistCentre * HandScale), rot);
            var wrist = hand.position - fwd * 0.04f;
            var d = wrist - shoulder;
            sleeve.SetPositionAndRotation(shoulder, Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : fwd));
            sleeve.localScale = new Vector3(1, 1, Mathf.Max(0.01f, d.magnitude));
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

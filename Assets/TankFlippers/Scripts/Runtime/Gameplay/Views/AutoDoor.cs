using UnityEngine;

namespace TF
{
    /// <summary>A real door hanging in its frame: it swings (or slides) open when somebody walks up to it, away from them,
    /// and falls shut behind them. Every peer moves its own copy from where the people are, so nothing goes over the net,
    /// and it never blocks anyone: hands full of tank, you just walk through.</summary>
    public class AutoDoor : MonoBehaviour
    {
        public enum Kind { Panel, Glass, SlideGlass, SlideBarn, Gate }

        Transform[] leaves;
        Vector3[] shut;
        float[] sign;
        Kind kind;
        float width, height, leafW, open, vel, want;
        float reach;
        bool slides;
        int side = 1;
        float hold;
        static Material glass;

        /// <summary>How far it stands open (0 shut .. 1; tests).</summary>
        public float Open01 => open;
        public bool IsGate => kind == Kind.Gate;
        public Vector3 Center => transform.position + Vector3.up * height * 0.5f;

        /// <summary>Hangs a door in an opening: `pos` = the middle of its threshold, +z of `rot` looks outside.</summary>
        public static AutoDoor Hang(Transform parent, Vector3 pos, Quaternion rot, float w, float h, Kind kind, Color32 paint, Color32 trim)
        {
            var go = new GameObject("Door");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var d = go.AddComponent<AutoDoor>();
            d.Build(w, h, kind, paint, trim);
            return d;
        }

        /// <summary>Hangs a garden gate in a fence, made like the fence (`no`: any number, for its shades).</summary>
        public static AutoDoor Gate(Transform parent, Vector3 pos, Quaternion rot, float w, FenceArt.Style fence, int no)
        {
            var go = new GameObject("GardenGate");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var d = go.AddComponent<AutoDoor>();
            d.fence = fence;
            d.no = no;
            d.Build(w, fence.height + 0.4f, Kind.Gate, fence.main, fence.trim);
            return d;
        }

        FenceArt.Style fence;
        int no;

        void Build(float w, float h, Kind k, Color32 paint, Color32 trim)
        {
            kind = k;
            width = w;
            height = h;
            slides = k == Kind.SlideGlass || k == Kind.SlideBarn;
            int n = slides || w >= (k == Kind.Gate ? 1.3f : 1.5f) ? 2 : 1;
            float gap = slides ? 0f : 0.012f;
            leafW = w / n - gap;
            reach = 1.5f + w * 0.35f + (slides ? 1.2f : 0f);
            float lh = h - 0.03f;
            leaves = new Transform[n];
            shut = new Vector3[n];
            sign = new float[n];
            for (int i = 0; i < n; i++)
            {
                // the leaf runs from its hinge (or its outer edge) towards +x for the left one, -x for the right one
                float s = i == 0 ? 1f : -1f;
                sign[i] = s;
                shut[i] = new Vector3(-s * w * 0.5f, 0.015f, 0);
                var mb = new MB();
                MB gl = null;
                mb.Push(new Vector3(s * (leafW * 0.5f + gap * 0.5f), 0, 0));
                float inner = s * (leafW * 0.5f - 0.1f); // the handle side
                if (k == Kind.Gate)
                {
                    mb.Push(new Vector3(-leafW * 0.5f, 0, 0));
                    FenceArt.Gate(mb, fence, leafW, no);
                    mb.Pop();
                }
                else if (k == Kind.Panel) Panel(mb, leafW, lh, paint, inner);
                else if (k == Kind.SlideBarn) Barn(mb, leafW + 0.06f, lh + 0.1f, paint, trim, inner);
                else
                {
                    gl = new MB();
                    gl.Push(new Vector3(s * (leafW * 0.5f + gap * 0.5f), 0, 0));
                    Glazed(mb, gl, leafW, lh, k == Kind.Glass ? paint : trim, inner);
                    gl.Pop();
                }
                mb.Pop();
                var t = new GameObject("Leaf" + i).transform;
                t.SetParent(transform, false);
                t.localPosition = shut[i];
                Mats.MakeObj("Mesh", mb.ToMesh("door"), Mats.Vertex, t);
                if (gl != null)
                {
                    if (glass == null)
                    {
                        glass = Mats.Glass();
                        glass.SetColor("_Tint", new Color(0.62f, 0.86f, 0.96f, 0.2f));
                    }
                    Mats.MakeObj("Pane", gl.ToMesh("doorpane"), glass, t, false);
                }
                leaves[i] = t;
            }
        }

        // ------------------------------------------------------------------ the leaves (centred on x = 0, from the floor up)
        static void Panel(MB mb, float w, float h, Color32 c, float knob)
        {
            Color32 hi = Mats.Shade(c, 1.12f), lo = Mats.Shade(c, 0.8f), brass = Mats.C32("e8c050");
            mb.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, 0.05f), c);
            foreach (var z in new[] { 1f, -1f })
            {
                // two raised panels in sunk frames, a kick plate, a brass handle on its plate
                foreach (var (y0, y1) in new[] { (0.26f, h * 0.46f), (h * 0.46f + 0.12f, h - 0.14f) })
                {
                    mb.Box(new Vector3(0, (y0 + y1) * 0.5f, z * 0.0255f), new Vector3(w - 0.22f, y1 - y0, 0.004f), lo);
                    mb.Box(new Vector3(0, (y0 + y1) * 0.5f, z * 0.031f), new Vector3(w - 0.3f, y1 - y0 - 0.08f, 0.014f), hi);
                }
                mb.Box(new Vector3(0, 0.12f, z * 0.027f), new Vector3(w - 0.06f, 0.16f, 0.006f), brass);
                mb.Box(new Vector3(knob, 1.02f, z * 0.029f), new Vector3(0.05f, 0.2f, 0.01f), brass);
                mb.Sphere(new Vector3(knob, 1.06f, z * 0.07f), 0.034f, brass, 6, 9);
            }
        }

        static void Glazed(MB mb, MB gl, float w, float h, Color32 c, float grip)
        {
            Color32 steel = Mats.C32("d4d8de");
            const float F = 0.09f;
            mb.Box(new Vector3(-w * 0.5f + F * 0.5f, h * 0.5f, 0), new Vector3(F, h, 0.05f), c);
            mb.Box(new Vector3(w * 0.5f - F * 0.5f, h * 0.5f, 0), new Vector3(F, h, 0.05f), c);
            mb.Box(new Vector3(0, h - F * 0.5f, 0), new Vector3(w - 2 * F, F, 0.05f), c);
            mb.Box(new Vector3(0, 0.13f, 0), new Vector3(w - 2 * F, 0.26f, 0.05f), c);
            foreach (var z in new[] { 1f, -1f })
            {
                // a tall pull handle
                mb.Cylinder(new Vector3(grip - Mathf.Sign(grip) * 0.06f, 0.8f, z * 0.075f), 0.6f, 0.014f, 0.014f, 8, steel);
                foreach (var y in new[] { 0.88f, 1.32f })
                    mb.Box(new Vector3(grip - Mathf.Sign(grip) * 0.06f, y, z * 0.05f), new Vector3(0.022f, 0.022f, 0.05f), steel);
            }
            float x0 = -w * 0.5f + F, x1 = w * 0.5f - F, y0 = 0.26f, y1 = h - F;
            gl.QuadFace(new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y0, 0),
                new Color32(255, 255, 255, 255), true);
        }

        static void Barn(MB mb, float w, float h, Color32 c, Color32 trim, float grip)
        {
            mb.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, 0.06f), c);
            for (float x = -w * 0.5f + 0.24f; x < w * 0.5f - 0.1f; x += 0.24f) foreach (var z in new[] { 0.031f, -0.031f })
                mb.Box(new Vector3(x, h * 0.5f, z), new Vector3(0.016f, h - 0.04f, 0.003f), Mats.Shade(c, 0.72f));
            foreach (var z in new[] { 0.042f, -0.042f })
            {
                mb.Box(new Vector3(0, 0.09f, z), new Vector3(w, 0.18f, 0.025f), trim);
                mb.Box(new Vector3(0, h - 0.09f, z), new Vector3(w, 0.18f, 0.025f), trim);
                mb.Box(new Vector3(-w * 0.5f + 0.08f, h * 0.5f, z), new Vector3(0.16f, h, 0.025f), trim);
                mb.Box(new Vector3(w * 0.5f - 0.08f, h * 0.5f, z), new Vector3(0.16f, h, 0.025f), trim);
                Vector3 a = new Vector3(-w * 0.5f + 0.14f, 0.16f, z), b = new Vector3(w * 0.5f - 0.14f, h - 0.16f, z);
                HouseArt.Beam(mb, a, b, 0.13f, 0.02f, trim);
                HouseArt.Beam(mb, new Vector3(b.x, a.y, z), new Vector3(a.x, b.y, z), 0.13f, 0.02f, trim);
                mb.Box(new Vector3(grip, 1.1f, z * 1.7f), new Vector3(0.05f, 0.34f, 0.05f), Mats.C32("2a2a30"));
            }
        }

        // ------------------------------------------------------------------ moving
        void Update()
        {
            // (there are hundreds of gates: a shut one looks round ten times a second)
            if (kind == Kind.Gate && open == 0f && want == 0f && (Time.frameCount + no) % 6 != 0) return;
            // who stands closest to the doorway?
            float best = reach * reach;
            int s = side;
            bool any = false;
            void See(Vector3 p)
            {
                var l = transform.InverseTransformPoint(p);
                if (l.y < -1.2f || l.y > height + 0.5f) return;
                float dx = Mathf.Max(0f, Mathf.Abs(l.x) - width * 0.5f + 0.2f), d = dx * dx * 1.6f + l.z * l.z;
                if (d >= best) return;
                best = d;
                any = true;
                s = l.z >= 0 ? 1 : -1;
            }
            var pl = NetPlayer.All;
            for (int i = 0; i < pl.Count; i++) if (pl[i] != null) See(pl[i].transform.position);
            if (World.I != null) foreach (var n in World.I.npcs)
                if (n.Value != null) See(n.Value.transform.position);
            if (any)
            {
                if (want < 0.5f)
                {
                    // swing away from whoever comes
                    want = 1f;
                    side = s;
                    bool gate = kind == Kind.Gate;
                    if (open < 0.1f) Sfx.At(SfxId.Door, Center, gate ? 0.25f : 0.45f, slides ? 0.8f : gate ? 1.5f : 1.1f);
                }
                hold = 0.7f;
            }
            else if (want > 0.5f && (hold -= Time.deltaTime) <= 0f) want = 0f;
            if (Mathf.Abs(want - open) < 0.0005f && Mathf.Abs(vel) < 0.001f) return;
            float was = open;
            open = Mathf.SmoothDamp(open, want, ref vel, want > open ? 0.16f : 0.34f, 9f, Mathf.Min(Time.deltaTime, 0.05f));
            if (Mathf.Abs(want - open) < 0.002f) { open = want; vel = 0f; }
            if (was > 0.03f && open <= 0.03f && want < 0.5f) Sfx.At(SfxId.Clack, Center, 0.3f, 0.7f);
            for (int i = 0; i < leaves.Length; i++)
            {
                if (slides)
                    leaves[i].localPosition =
                        shut[i] - new Vector3(sign[i] * (leafW - (kind == Kind.SlideBarn ? -0.05f : 0.12f)) * open, 0, 0);
                else leaves[i].localRotation = Quaternion.Euler(0, sign[i] * side * 98f * open, 0);
            }
        }
    }
}

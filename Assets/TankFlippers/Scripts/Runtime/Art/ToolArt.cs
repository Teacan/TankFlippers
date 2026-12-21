using UnityEngine;

namespace TF
{
    /// <summary>Procedural tool models. Grip at origin, pointing +Z. Children named "Bag", "Nozzle", "Head".</summary>
    public static class ToolArt
    {
        static Material vmMat;
        public static Material ViewModelMat
        {
            get
            {
                if (vmMat == null) { vmMat = new Material(Mats.Vertex); vmMat.SetFloat(Mats._ViewModel, 1f); vmMat.name = "TF_ViewModel"; }
                return vmMat;
            }
        }

        static Color32 H(string h) => Mats.C32(h);

        static void LocalColors(out Color32 skin, out Color32 sleeve)
        {
            var l = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
            skin = l.robot ? H("8a98a8") : (Color32)l.skin;
            sleeve = (Color32)l.shirt;
        }

        static Transform buildRoot;

        /// <summary>Set while an icon is built (Icons.Tool): long handles and trailing hoses are cut short so the
        /// working end (hoop, blade, mop head, nozzle) fills the little picture.</summary>
        public static bool IconMode;

        /// <summary>First-person hand closed around a handle (view models only): a "Wrist" marker the animated arm
        /// (ArmRig, driven by ViewModel) reaches to. The thumb points along +axis, the forearm leaves along `forearm`.</summary>
        static void Grip(MB mb, bool viewModel, Vector3 at, Vector3 axis, Vector3 forearm, float curl = 0.85f)
        {
            if (!viewModel || buildRoot == null) return;
            var f = -forearm.normalized;
            var a = Vector3.ProjectOnPlane(axis, f);
            if (a.sqrMagnitude < 1e-5f) a = Vector3.ProjectOnPlane(Vector3.up, f);
            a.Normalize();
            var rot = Quaternion.LookRotation(f, Vector3.Cross(f, -a));
            WristMarker(at - rot * ArmRig.FistCentre, rot, curl, 0.7f);
        }

        static void WristMarker(Vector3 pos, Quaternion rot, float curl, float thumb)
        {
            var w = new GameObject("Wrist");
            w.transform.SetParent(buildRoot, false);
            w.transform.localPosition = pos; w.transform.localRotation = rot;
            var hp = w.AddComponent<HandPose>(); hp.curl = curl; hp.thumb = thumb;
        }

        static readonly Vector3 Forearm = new Vector3(0.45f, -0.55f, -0.7f);

        public static GameObject Build(ToolId t, Transform parent, bool viewModel, int tier = 1)
        {
            var root = new GameObject("Tool_" + t);
            root.transform.SetParent(parent, false);
            buildRoot = root.transform;
            var mat = viewModel ? ViewModelMat : Mats.Vertex;
            var mb = new MB();
            Color32 accent = tier >= 3 ? H("ffd040") : tier == 2 ? H("40e0ff") : H("ff6a3a");
            switch (t)
            {
                case ToolId.Hands:
                    {
                        if (!viewModel) { Object.Destroy(root); return null; }
                        WristMarker(new Vector3(0, 0, -0.07f), Quaternion.Euler(8, 0, -20), 0.28f, 0.2f);
                        break;
                    }
                case ToolId.Net:
                    {
                        mb.Push(new Vector3(0, 0, IconMode ? 0.4f : -0.25f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, IconMode ? 0.5f : 1.15f, 0.017f, 0.015f, 8, H("c8904a"));
                        mb.Cylinder(new Vector3(0, -0.02f, 0), 0.22f, 0.024f, 0.024f, 8, H("2a2a36"));
                        mb.Pop();
                        mb.Push(new Vector3(0, 0, 1.05f), Quaternion.Euler(0, 0, 0));
                        mb.Torus(Vector3.zero, 0.14f, 0.012f, 20, 5, accent);
                        mb.Pop();
                        // bag: a lattice of thin strings
                        var bagCol = new Color32(235, 255, 240, 255);
                        var ctr = new Vector3(0, 0, 1.05f);
                        int mer = 10;
                        for (int k = 0; k < mer; k++)
                        {
                            float ang = k / (float)mer * Mathf.PI * 2f;
                            var pth = new System.Collections.Generic.List<Vector3>();
                            for (int j = 0; j <= 4; j++)
                            {
                                float u = j / 4f;
                                float rr = 0.14f * (1f - u * 0.75f);
                                pth.Add(ctr + new Vector3(Mathf.Cos(ang) * rr, -0.24f * u - Mathf.Sin(u * 3.1f) * 0.02f, Mathf.Sin(ang) * rr));
                            }
                            mb.Tube(pth, new[] { 0.003f, 0.003f, 0.003f, 0.003f, 0.003f }, 4, bagCol, false);
                        }
                        for (int j = 1; j <= 3; j++)
                        {
                            float u = j / 4f;
                            float rr = 0.14f * (1f - u * 0.75f);
                            mb.Push(ctr + new Vector3(0, -0.24f * u - Mathf.Sin(u * 3.1f) * 0.02f, 0));
                            mb.Torus(Vector3.zero, rr, 0.003f, 16, 4, bagCol);
                            mb.Pop();
                        }
                        mb.Sphere(ctr + new Vector3(0, -0.24f, 0), 0.04f, bagCol, 5, 8);
                        Grip(mb, viewModel, new Vector3(0, 0, -0.1f), Vector3.forward, Forearm);
                        var anchor = new GameObject("Bag").transform; anchor.SetParent(root.transform, false); anchor.localPosition = new Vector3(0, -0.08f, 1.05f);
                        break;
                    }
                case ToolId.Scraper:
                    {
                        mb.Push(new Vector3(0, 0, -0.08f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.42f, 0.02f, 0.018f, 8, H("2a2a36"));
                        mb.Pop();
                        mb.RoundBox(new Vector3(0, 0.0f, 0.36f), new Vector3(0.2f, 0.1f, 0.06f), 0.02f, H("2a7ae0"), 2);
                        mb.RoundBox(new Vector3(0, 0.0f, 0.395f), new Vector3(0.21f, 0.105f, 0.02f), 0.008f, H("f0f0f0"), 1);
                        mb.Box(new Vector3(-0.05f, 0.0f, 0.33f), new Vector3(0.06f, 0.11f, 0.02f), H("e03a3a"));
                        mb.Box(new Vector3(0.05f, 0.0f, 0.33f), new Vector3(0.06f, 0.11f, 0.02f), accent);
                        Grip(mb, viewModel, new Vector3(0, 0, 0.02f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, 0, 0.4f));
                        break;
                    }
                case ToolId.Sponge:
                    {
                        float g = PlayerTools.SpongeGrime;
                        Color32 sc = (Color32)Color.Lerp(Mats.Hex("ffe040"), Mats.Hex("7a8a3a"), g), pad = (Color32)Color.Lerp(Mats.Hex("3ab060"), Mats.Hex("3a4a2a"), g);
                        mb.RoundBox(new Vector3(0, 0, 0.1f), new Vector3(0.16f, 0.09f, 0.11f), 0.03f, sc, 2);
                        mb.RoundBox(new Vector3(0, 0, 0.17f), new Vector3(0.165f, 0.095f, 0.03f), 0.012f, pad, 1);
                        for (int i = 0; i < 6; i++) mb.Sphere(new Vector3(-0.05f + (i % 3) * 0.05f, 0.044f, 0.07f + (i / 3) * 0.05f), new Vector3(0.008f, 0.003f, 0.008f), Mats.Shade(sc, 0.75f), 3, 5);
                        if (tier >= 3)
                        {
                            // Magnet Sponge: a magnet shell on the back, and the inside pad clipped to it while carried
                            mb.RoundBox(new Vector3(0, 0, 0.038f), new Vector3(0.155f, 0.096f, 0.022f), 0.008f, H("2a7ae0"), 2);
                            mb.Box(new Vector3(-0.04f, 0.049f, 0.04f), new Vector3(0.045f, 0.004f, 0.016f), H("e03a3a"));
                            mb.Box(new Vector3(0.04f, 0.049f, 0.04f), new Vector3(0.045f, 0.004f, 0.016f), accent);
                            mb.RoundBox(new Vector3(0, 0.062f, 0.1f), new Vector3(0.12f, 0.022f, 0.075f), 0.008f, H("3ab060"), 1);
                        }
                        Grip(mb, viewModel, new Vector3(0.0f, -0.02f, 0.08f), Vector3.right, new Vector3(0.35f, -0.6f, -0.7f), 0.55f);
                        Head(root, new Vector3(0, 0, 0.19f));
                        break;
                    }
                case ToolId.GravelVac:
                    {
                        mb.Push(new Vector3(0, 0, 0.0f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(new Vector3(0, -0.05f, 0), 0.3f, 0.025f, 0.025f, 10, H("40a060"));
                        mb.Cylinder(new Vector3(0, 0.25f, 0), 0.55f, 0.055f, 0.055f, 16, new Color32(190, 230, 255, 255));
                        mb.Cylinder(new Vector3(0, 0.25f, 0), 0.03f, 0.06f, 0.06f, 16, accent);
                        mb.Cylinder(new Vector3(0, 0.77f, 0), 0.03f, 0.06f, 0.06f, 16, accent);
                        mb.Pop();
                        mb.Sphere(new Vector3(0, -0.02f, -0.04f), new Vector3(0.05f, 0.05f, 0.07f), 6, 8, H("e04040"));
                        Grip(mb, viewModel, new Vector3(0, 0, 0.12f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, 0, 0.82f));
                        break;
                    }
                case ToolId.Brush:
                    {
                        mb.Push(new Vector3(0, 0, IconMode ? 0.22f : -0.15f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, IconMode ? 0.41f : 0.78f, 0.016f, 0.016f, 8, H("e8e0d0"));
                        mb.Cylinder(Vector3.zero, 0.18f, 0.022f, 0.022f, 8, accent);
                        mb.Pop();
                        mb.RoundBox(new Vector3(0, 0.02f, 0.66f), new Vector3(0.05f, 0.04f, 0.14f), 0.015f, H("2a8ae0"), 2);
                        for (int i = 0; i < 14; i++) mb.Box(new Vector3(((i % 2) - 0.5f) * 0.024f, -0.015f, 0.6f + (i / 2) * 0.02f), new Vector3(0.012f, 0.05f, 0.012f), H("f0f0f0"));
                        Grip(mb, viewModel, new Vector3(0, 0, 0.0f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, -0.04f, 0.66f));
                        break;
                    }
                case ToolId.Mop:
                    {
                        // a mop held low: the long handle reaching forward and down, the string head at its end
                        mb.Push(new Vector3(0, 0, IconMode ? 0.3f : -0.2f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, IconMode ? 0.6f : 1.1f, 0.015f, 0.015f, 8, H("e8c890"));
                        mb.Cylinder(Vector3.zero, 0.22f, 0.02f, 0.02f, 8, accent);
                        mb.Pop();
                        mb.Push(new Vector3(0, -0.03f, 0.9f), Quaternion.Euler(-70, 0, 0));
                        GearArt.MopHead(mb, 0.35f);
                        mb.Pop();
                        Grip(mb, viewModel, new Vector3(0, 0, 0.0f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, -0.04f, 0.9f));
                        break;
                    }
                case ToolId.Hose:
                    {
                        // siphon: a squeeze bulb in the hand, hose leading off towards the tank and down to the floor
                        Color32 rubber = H("b8302a"), hose = H("3a6ad0");
                        mb.Sphere(Vector3.zero, new Vector3(0.042f, 0.042f, 0.07f), rubber, 8, 12);
                        for (int k = -1; k <= 1; k += 2) mb.Cylinder(new Vector3(0, 0, k * 0.065f), 0.0f, 0.02f, 0.02f, 8, rubber);
                        mb.Push(new Vector3(0, 0, 0.06f), Quaternion.Euler(90, 0, 0)); mb.Cylinder(Vector3.zero, 0.04f, 0.018f, 0.016f, 10, rubber); mb.Pop();
                        mb.Push(new Vector3(0, 0, -0.1f), Quaternion.Euler(90, 0, 0)); mb.Cylinder(Vector3.zero, 0.04f, 0.016f, 0.018f, 10, rubber); mb.Pop();
                        var fwd = IconMode ? new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, 0.09f), new Vector3(0, 0.01f, 0.16f), new Vector3(-0.02f, 0.05f, 0.26f), new Vector3(-0.06f, 0.1f, 0.36f) }
                            : new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, 0.09f), new Vector3(0, 0.02f, 0.3f), new Vector3(-0.08f, 0.15f, 0.7f), new Vector3(-0.2f, 0.3f, 1.2f) };
                        mb.Tube(fwd, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, hose);
                        var back = IconMode ? new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, -0.1f), new Vector3(0, -0.02f, -0.16f), new Vector3(0.02f, -0.08f, -0.22f), new Vector3(0.04f, -0.16f, -0.26f) }
                            : new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, -0.1f), new Vector3(0, -0.05f, -0.2f), new Vector3(0.05f, -0.4f, -0.25f), new Vector3(0.1f, -1.0f, -0.3f) };
                        mb.Tube(back, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, hose);
                        Grip(mb, viewModel, Vector3.zero, Vector3.forward, Forearm, 0.72f);
                        Nozzle(root, new Vector3(0, 0, 0.3f));
                        break;
                    }
                case (ToolId)20:
                case (ToolId)21:
                    {
                        // trailer hose spray nozzle (green fresh / blue salt)
                        Color32 hc = (Color32)GearArt.HoseColors[(int)t - 20];
                        GearArt.NozzleGun(mb, hc);
                        Grip(mb, viewModel, new Vector3(0, -0.045f, -0.01f), new Vector3(0, -1f, 0.2f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, GearArt.NozzleTip);
                        var hi = new GameObject("HoseIn").transform; hi.SetParent(root.transform, false); hi.localPosition = GearArt.NozzleHoseIn;
                        break;
                    }
                case ToolId.Shrink:
                    {
                        // a retro ray gun: chrome barrel, magenta rings, a flared emitter dish and a glowing tip
                        var chrome = H("dfe4ee"); var dark = H("2c2440"); var pink = H("ff4ac8"); var cyan = H("40f0ff");
                        mb.Push(new Vector3(0, -0.07f, -0.035f), Quaternion.Euler(-14, 0, 0));
                        mb.RoundBox(Vector3.zero, new Vector3(0.036f, 0.12f, 0.046f), 0.016f, dark, 2);
                        for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, -0.035f + i * 0.03f, 0.024f), new Vector3(0.038f, 0.008f, 0.006f), H("4a3a6a"));
                        mb.Pop();
                        mb.Box(new Vector3(0, -0.035f, 0.02f), new Vector3(0.012f, 0.03f, 0.012f), pink); // trigger
                        mb.Push(new Vector3(0, 0.015f, -0.085f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.04f, 0.022f, 0.036f, 16, dark);
                        mb.Cylinder(new Vector3(0, 0.04f, 0), 0.16f, 0.036f, 0.028f, 16, chrome);
                        mb.Torus(new Vector3(0, 0.07f, 0), 0.038f, 0.007f, 18, 6, pink);
                        mb.Torus(new Vector3(0, 0.11f, 0), 0.034f, 0.007f, 18, 6, pink);
                        mb.Torus(new Vector3(0, 0.15f, 0), 0.031f, 0.006f, 18, 6, pink);
                        mb.Cylinder(new Vector3(0, 0.2f, 0), 0.045f, 0.022f, 0.058f, 18, chrome);
                        mb.Torus(new Vector3(0, 0.245f, 0), 0.058f, 0.006f, 22, 6, cyan);
                        mb.Torus(new Vector3(0, 0.238f, 0), 0.04f, 0.005f, 20, 6, Mats.Glow(cyan));
                        mb.Torus(new Vector3(0, 0.232f, 0), 0.024f, 0.004f, 16, 6, Mats.Glow(pink));
                        mb.Cylinder(new Vector3(0, 0.2f, 0), 0.07f, 0.006f, 0.004f, 8, chrome);
                        mb.Sphere(new Vector3(0, 0.275f, 0), 0.013f, Mats.Glow(H("b0ffff")), 8, 10);
                        // fins
                        mb.Box(new Vector3(0.04f, 0.03f, 0), new Vector3(0.03f, 0.05f, 0.006f), pink);
                        mb.Box(new Vector3(-0.04f, 0.03f, 0), new Vector3(0.03f, 0.05f, 0.006f), pink);
                        mb.Pop();
                        // a glowing vial on top: the "shrink juice"
                        mb.Push(new Vector3(0, 0.055f, -0.02f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(new Vector3(0, -0.04f, 0), 0.08f, 0.014f, 0.014f, 12, Mats.Glow(H("70ff90")));
                        mb.Cylinder(new Vector3(0, -0.048f, 0), 0.01f, 0.017f, 0.017f, 12, chrome);
                        mb.Cylinder(new Vector3(0, 0.04f, 0), 0.01f, 0.017f, 0.017f, 12, chrome);
                        mb.Pop();
                        mb.Box(new Vector3(0, 0.036f, -0.02f), new Vector3(0.012f, 0.014f, 0.07f), chrome);
                        Grip(mb, viewModel, new Vector3(0, -0.06f, -0.03f), new Vector3(0, -1f, 0.25f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, new Vector3(0, 0.015f, 0.2f));
                        break;
                    }
                case ToolId.Pickaxe:
                    {
                        if (tier < 2)
                        {
                            // the tiny diver's pickaxe: a wooden handle up from the fist, a steel pick across the top
                            Color32 wood = H("9a6436"), wood2 = H("7a4a26"), steel = H("b8c2cc"), steel2 = H("8a96a2");
                            mb.Cylinder(new Vector3(0, -0.06f, 0), 0.3f, 0.012f, 0.011f, 10, wood);
                            for (int i = 0; i < 4; i++) mb.Torus(new Vector3(0, -0.035f + i * 0.022f, 0), 0.0125f, 0.0025f, 10, 4, wood2); // leather wrap
                            mb.RoundBox(new Vector3(0, 0.235f, 0), new Vector3(0.03f, 0.034f, 0.034f), 0.006f, steel2);
                            var path = new System.Collections.Generic.List<Vector3> { new Vector3(0, 0.205f, -0.12f), new Vector3(0, 0.232f, -0.05f), new Vector3(0, 0.24f, 0f), new Vector3(0, 0.232f, 0.06f), new Vector3(0, 0.21f, 0.12f), new Vector3(0, 0.18f, 0.16f) };
                            mb.Tube(path, new[] { 0.003f, 0.011f, 0.015f, 0.012f, 0.007f, 0.002f }, 8, steel);
                            Grip(mb, viewModel, new Vector3(0, 0f, 0), new Vector3(0, 1f, 0.05f), Forearm);
                            Head(root, new Vector3(0, 0.18f, 0.16f));
                        }
                        else
                        {
                            // the mini drill: a pistol-grip body, a battery, a chuck and a spinning bit (its own object)
                            Color32 body = tier >= 3 ? H("ffd040") : H("ffb020"), dark = H("2c2c34"), steel = H("c8d0d8");
                            mb.RoundBox(new Vector3(0, -0.06f, -0.01f), new Vector3(0.034f, 0.11f, 0.044f), 0.012f, dark);
                            mb.RoundBox(new Vector3(0, -0.125f, -0.005f), new Vector3(0.05f, 0.03f, 0.07f), 0.01f, body);
                            mb.RoundBox(new Vector3(0, 0.02f, 0.01f), new Vector3(0.05f, 0.06f, 0.14f), 0.02f, body);
                            mb.Box(new Vector3(0, 0.02f, -0.062f), new Vector3(0.03f, 0.03f, 0.008f), dark);
                            for (int i = 0; i < 3; i++) mb.Box(new Vector3(0.026f, 0.025f, -0.03f + i * 0.015f), new Vector3(0.002f, 0.018f, 0.006f), dark); // vents
                            mb.Box(new Vector3(0, -0.012f, 0.03f), new Vector3(0.012f, 0.02f, 0.012f), H("ff3a3a")); // trigger
                            mb.Push(new Vector3(0, 0.02f, 0.08f), Quaternion.Euler(90, 0, 0));
                            mb.Cylinder(Vector3.zero, 0.035f, 0.018f, 0.013f, 12, dark);
                            mb.Pop();
                            var bit = new MB();
                            bit.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                            bit.Cylinder(Vector3.zero, 0.07f, 0.0045f, 0.004f, 8, steel);
                            for (int k = 0; k < 10; k++) { bit.Push(new Vector3(0, 0.006f + k * 0.006f, 0), Quaternion.Euler(0, k * 50f, 25f)); bit.Box(Vector3.zero, new Vector3(0.012f, 0.0015f, 0.003f), H("98a2ac")); bit.Pop(); }
                            bit.Cone(new Vector3(0, 0.07f, 0), 0.012f, 0.004f, 8, steel);
                            bit.Pop();
                            var bg = Mats.MakeObj("Bit", bit.ToMesh("drill_bit"), mat, root.transform, !viewModel);
                            bg.transform.localPosition = new Vector3(0, 0.02f, 0.115f);
                            Grip(mb, viewModel, new Vector3(0, -0.06f, -0.01f), new Vector3(0, 0.2f, 1f), Forearm);
                            Head(root, new Vector3(0, 0.02f, 0.2f));
                        }
                        break;
                    }
                case ToolId.Washer:
                    {
                        mb.RoundBox(new Vector3(0, -0.07f, -0.04f), new Vector3(0.055f, 0.16f, 0.07f), 0.02f, H("2a2a36"), 2);
                        mb.RoundBox(new Vector3(0, 0.02f, 0.02f), new Vector3(0.09f, 0.1f, 0.24f), 0.03f, H("ffc020"), 2);
                        mb.Push(new Vector3(0, 0.03f, 0.12f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.55f, 0.012f, 0.012f, 8, H("c0c8d0"));
                        mb.Cylinder(new Vector3(0, 0.55f, 0), 0.06f, 0.022f, 0.016f, 8, H("ff4a2a"));
                        mb.Pop();
                        mb.Box(new Vector3(0, -0.02f, 0.06f), new Vector3(0.02f, 0.07f, 0.03f), H("2a2a36"));
                        var path = IconMode ? new System.Collections.Generic.List<Vector3> { new Vector3(0, -0.15f, -0.05f), new Vector3(0, -0.2f, -0.08f), new Vector3(0.01f, -0.25f, -0.13f), new Vector3(0.02f, -0.28f, -0.2f) }
                            : new System.Collections.Generic.List<Vector3> { new Vector3(0, -0.15f, -0.05f), new Vector3(0, -0.35f, -0.1f), new Vector3(0.05f, -0.7f, -0.2f), new Vector3(0.1f, -1.1f, -0.35f) };
                        mb.Tube(path, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, H("2a2a36"));
                        Grip(mb, viewModel, new Vector3(0, -0.08f, -0.04f), new Vector3(0, -1f, 0.15f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, new Vector3(0, 0.03f, 0.73f));
                        break;
                    }
            }
            if (mb.VertCount > 0)
            {
                var go = Mats.MakeObj("Mesh", mb.ToMesh("tool_" + t), mat, root.transform, !viewModel);
                go.transform.SetSiblingIndex(0);
            }
            buildRoot = null;
            return root;
        }

        static void Head(GameObject root, Vector3 p) { var t = new GameObject("Head").transform; t.SetParent(root.transform, false); t.localPosition = p; }
        static void Nozzle(GameObject root, Vector3 p) { var t = new GameObject("Nozzle").transform; t.SetParent(root.transform, false); t.localPosition = p; }

        /// <summary>Smaller copy of a tool for other players' hands.</summary>
        public static GameObject BuildHandModel(ToolId t, Transform hand)
        {
            var go = Build(t, hand, false);
            if (go == null) return null;
            go.transform.localPosition = new Vector3(0, -0.02f, 0.02f);
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = Vector3.one * 0.85f;
            return go;
        }
    }
}

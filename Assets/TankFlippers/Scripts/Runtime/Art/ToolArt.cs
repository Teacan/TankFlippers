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
                if (vmMat == null)
                {
                    vmMat = new Material(Mats.Vertex);
                    vmMat.SetFloat(Mats._ViewModel, 1f);
                    vmMat.name = "TF_ViewModel";
                }
                return vmMat;
            }
        }

        static Color32 H(string h) => Mats.C32(h);

        static Transform buildRoot;

        /// <summary>Set while an icon is built (Icons.Tool): long handles and trailing hoses are cut short so the
        /// working end (hoop, blade, mop head, nozzle) fills the little picture.</summary>
        public static bool IconMode;

        /// <summary>First-person hand closed around a handle (view models only): a "Wrist" marker the animated arm
        /// (ArmRig, driven by ViewModel) reaches to. The thumb points along +axis, the forearm leaves along `forearm`.</summary>
        static void Grip(bool viewModel, Vector3 at, Vector3 axis, Vector3 forearm, float curl = 0.85f)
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
            w.transform.localPosition = pos;
            w.transform.localRotation = rot;
            var hp = w.AddComponent<HandPose>();
            hp.curl = curl;
            hp.thumb = thumb;
        }

        static readonly Vector3 Forearm = new Vector3(0.45f, -0.55f, -0.7f);

        public static GameObject Build(ToolId t, Transform parent, bool viewModel, int tier = 1)
        {
            var root = new GameObject("Tool_" + t);
            root.transform.SetParent(parent, false);
            buildRoot = root.transform;
            var mat = viewModel ? ViewModelMat : Mats.Vertex;
            // clear = see-through parts
            var mb = new MB();
            var clear = new MB();
            Color32 accent = ToolKit.Accent(tier);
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
                        // the net you dip into the tank, held level: pole towards the hand, the bag hanging down
                        const float hoop = 0.14f;
                        float pole = IconMode ? 0.32f : 1.13f;
                        mb.Push(new Vector3(0, 0, 1.05f), Quaternion.LookRotation(Vector3.up, Vector3.back));
                        clear.Push(new Vector3(0, 0, 1.05f), Quaternion.LookRotation(Vector3.up, Vector3.back));
                        GearArt.Net(mb, clear, tier, accent, pole, hoop);
                        mb.Pop();
                        clear.Pop();
                        Grip(viewModel, new Vector3(0, 0, 0.17f), Vector3.forward, Forearm);
                        var anchor = new GameObject("Bag").transform;
                        anchor.SetParent(root.transform, false);
                        anchor.localPosition = new Vector3(0, -0.08f, 1.05f);
                        break;
                    }
                case ToolId.Sponge:
                    {
                        float g = PlayerTools.SpongeGrime;
                        GearArt.SpongeColors(tier, g, out var sc, out var pad);
                        mb.Push(new Vector3(0, 0, 0.175f));
                        GearArt.Sponge(mb, sc, pad, tier);
                        mb.Pop();
                        if (tier >= 3)
                        {
                            // Magnet Sponge: the magnet on its back, and the inside pad clipped on top while carried
                            mb.Push(new Vector3(0, 0, 0.175f));
                            GearArt.SpongeMagnetCap(mb, accent);
                            mb.Pop();
                            mb.Push(new Vector3(0, 0.058f, 0.125f), Quaternion.Euler(90, 0, 0));
                            GearArt.SpongeInner(mb, accent);
                            mb.Pop();
                        }
                        Grip(viewModel, new Vector3(0.0f, -0.02f, tier >= 3 ? 0.03f : 0.045f), Vector3.right,
                            new Vector3(0.35f, -0.6f, -0.7f), 0.55f);
                        Head(root, new Vector3(0, 0, 0.19f));
                        break;
                    }
                case ToolId.GravelVac:
                    {
                        mb.Push(new Vector3(0, 0, IconMode ? 0.6f : 0.72f), Quaternion.Euler(-90, 0, 0));
                        clear.Push(new Vector3(0, 0, IconMode ? 0.6f : 0.72f), Quaternion.Euler(-90, 0, 0));
                        GearArt.VacTube(mb, clear, tier, accent);
                        // a few stones it never gave back
                        for (int i = 0; i < 5; i++)
                        {
                            mb.Push(new Vector3(-0.02f + (i % 3) * 0.018f, 0.36f + (i / 3) * 0.02f, 0.032f - (i % 2) * 0.01f),
                                Quaternion.Euler(i * 40, i * 70, 0));
                            GearArt.VacPebble(mb, i);
                            mb.Pop();
                        }
                        mb.Pop();
                        clear.Pop();
                        // the hose hangs off the back
                        var hp = IconMode ? new System.Collections.Generic.List<Vector3>
                            { new Vector3(0, 0, -0.085f), new Vector3(0, -0.01f, -0.13f), new Vector3(0, -0.05f, -0.17f) }
                            : new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, 0.035f), new Vector3(0, -0.02f, -0.06f),
                                new Vector3(0.03f, -0.16f, -0.14f), new Vector3(0.08f, -0.5f, -0.2f) };
                        mb.Tube(hp, IconMode ? new[] { 0.02f, 0.02f, 0.02f }
                            : new[] { 0.021f, 0.021f, 0.021f, 0.021f }, 9, tier >= 3 ? H("5a48c8") : H("3fae6a"));
                        Grip(viewModel, new Vector3(0, 0, 0.135f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, 0, 0.72f));
                        break;
                    }
                case ToolId.Brush:
                    {
                        // the brush that scrubs in the tank, bristles down
                        mb.Push(new Vector3(0, -0.045f, 0.66f), Quaternion.LookRotation(Vector3.down, Vector3.back));
                        GearArt.Brush(mb, tier, accent, IconMode ? 0.5f : 0.8f);
                        mb.Pop();
                        Grip(viewModel, new Vector3(0, 0.02f, 0.15f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, -0.04f, 0.66f));
                        break;
                    }
                case ToolId.Mop:
                    {
                        // held low: the long handle reaching forward and down, the yarn head at its end
                        mb.Push(new Vector3(0, 0, 0.9f), Quaternion.Euler(-90, 0, 0));
                        GearArt.MopPole(mb, accent, IconMode ? 0.42f : 1.06f);
                        mb.Pop();
                        // (icon: seen from above)
                        mb.Push(new Vector3(0, -0.03f, IconMode ? 0.9f : 0.92f), Quaternion.Euler(IconMode ? 0f : -70f, 0, 0));
                        GearArt.MopHead(mb, 0.35f);
                        mb.Pop();
                        Grip(viewModel, new Vector3(0, 0, 0.13f), Vector3.forward, Forearm);
                        Head(root, new Vector3(0, -0.04f, 0.9f));
                        break;
                    }
                case ToolId.Hose:
                    {
                        // siphon: a squeeze bulb in the hand, hose leading off towards the tank and down to the floor
                        Color32 rubber = H("b8302a"), hose = H("3a6ad0");
                        // a fat ribbed bulb between two brass valves, an arrow for the way the water goes
                        mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                        var bp = new System.Collections.Generic.List<Vector2>();
                        for (int i = 0; i <= 14; i++)
                        {
                            float u = i / 14f;
                            bp.Add(new Vector2(0.016f + 0.03f * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.55f)
                                + 0.0022f * Mathf.Cos(u * Mathf.PI * 8f), -0.075f + u * 0.15f));
                        }
                        mb.Lathe(bp, 18, rubber);
                        foreach (var s in new[] { -1f, 1f })
                        {
                            mb.Cylinder(new Vector3(0, s * 0.086f - 0.013f, 0), 0.026f, 0.0235f, 0.0235f, 14, ToolKit.Brass);
                            mb.Torus(new Vector3(0, s * 0.086f, 0), 0.0235f, 0.0045f, 16, 6, ToolKit.Brass);
                        }
                        mb.Pop();
                        mb.Tube(new[] { new Vector3(0, 0.0475f, -0.03f), new Vector3(0, 0.0485f, 0.012f) }, new[] { 0.0045f, 0.0045f }, 7,
                            ToolKit.Cream);
                        mb.Tube(new[] { new Vector3(0, 0.0485f, 0.008f), new Vector3(0, 0.045f, 0.034f) }, new[] { 0.012f, 0.0005f }, 8,
                            ToolKit.Cream);
                        if (tier >= 2) mb.Torus(new Vector3(0, 0, 0), 0.0465f, 0.005f, 20, 6, accent);
                        var fwd = IconMode ? new System.Collections.Generic.List<Vector3>
                            { new Vector3(0, 0, 0.09f), new Vector3(0, 0.01f, 0.16f), new Vector3(-0.02f, 0.05f, 0.26f),
                                new Vector3(-0.06f, 0.1f, 0.36f) }
                            : null;
                        if (IconMode) mb.Tube(fwd, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, hose);
                        else
                        {
                            // the loose end: a limp arc over to the left with the strainer dangling at its tip (hidden while it hangs in a
                            // tank)
                            var fp = new System.Collections.Generic.List<Vector3>();
                            var fr = new float[13];
                            var fb = new MB();
                            Vector3 p0 = new Vector3(0, 0, 0.09f), p1 = new Vector3(0, 0.05f, 0.3f), p2 = new Vector3(-0.2f, 0.12f, 0.34f),
                                p3 = new Vector3(-0.23f, -0.12f, 0.33f);
                            for (int i = 0; i < 13; i++)
                            {
                                float u = i / 12f, v = 1 - u;
                                fp.Add(p0 * (v * v * v) + p1 * (3 * v * v * u) + p2 * (3 * v * u * u) + p3 * (u * u * u));
                                fr[i] = 0.0155f;
                            }
                            fb.Tube(fp, fr, 10, hose);
                            fb.Push(p3, Quaternion.FromToRotation(Vector3.up, (fp[11] - fp[12]).normalized));
                            fb.Lathe(new[] { new Vector2(0.004f, -0.05f), new Vector2(0.021f, -0.046f), new Vector2(0.026f, -0.034f),
                                new Vector2(0.026f, -0.004f), new Vector2(0.018f, 0.008f) }, 14, H("ff8a2a"));
                            for (int i = 0; i < 3; i++)
                                fb.Torus(new Vector3(0, -0.036f + i * 0.011f, 0), 0.0262f, 0.0022f, 14, 5, H("b85a14"));
                            fb.Pop();
                            Mats.MakeObj("FrontHose", fb.ToMesh("siphon_front"), mat, root.transform, false);
                        }
                        {
                            var hi = new GameObject("HoseIn").transform;
                            hi.SetParent(root.transform, false);
                            hi.localPosition = new Vector3(0, 0, 0.095f);
                        }
                        var back =
                            IconMode ? new System.Collections.Generic.List<Vector3>
                                { new Vector3(0, 0, -0.1f), new Vector3(0, -0.02f, -0.16f), new Vector3(0.02f, -0.08f, -0.22f),
                                    new Vector3(0.04f, -0.16f, -0.26f) }
                                : new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, -0.1f), new Vector3(0, -0.05f, -0.2f),
                                    new Vector3(0.05f, -0.4f, -0.25f), new Vector3(0.1f, -1.0f, -0.3f) };
                        mb.Tube(back, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, hose);
                        Grip(viewModel, Vector3.zero, Vector3.forward, Forearm, 0.72f);
                        Nozzle(root, new Vector3(0, 0, 0.3f));
                        break;
                    }
                case (ToolId)20:
                case (ToolId)21:
                    {
                        // trailer hose spray nozzle (green fresh / blue salt)
                        Color32 hc = (Color32)GearArt.HoseColors[(int)t - 20];
                        GearArt.NozzleGun(mb, hc);
                        Grip(viewModel, new Vector3(0, -0.045f, -0.01f), new Vector3(0, -1f, 0.2f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, GearArt.NozzleTip);
                        var hi = new GameObject("HoseIn").transform;
                        hi.SetParent(root.transform, false);
                        hi.localPosition = GearArt.NozzleHoseIn;
                        break;
                    }
                case ToolId.Shrink:
                    {
                        // a retro ray gun: chrome barrel, magenta rings, a flared emitter dish and a glowing tip
                        var chrome = H("dfe4ee");
                        var dark = H("2c2440");
                        var pink = H("ff4ac8");
                        var cyan = H("40f0ff");
                        mb.Push(new Vector3(0, -0.07f, -0.035f), Quaternion.Euler(-14, 0, 0));
                        mb.RoundBox(Vector3.zero, new Vector3(0.036f, 0.12f, 0.046f), 0.016f, dark, 2);
                        for (int i = 0; i < 3; i++)
                            mb.Box(new Vector3(0, -0.035f + i * 0.03f, 0.024f), new Vector3(0.038f, 0.008f, 0.006f), H("4a3a6a"));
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
                        Grip(viewModel, new Vector3(0, -0.06f, -0.03f), new Vector3(0, -1f, 0.25f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, new Vector3(0, 0.015f, 0.2f));
                        break;
                    }
                case ToolId.Mister:
                    {
                        // the spray bottle, held by its neck
                        BlendArt.Put(mb, "TSprayBottle", new Vector3(0, -0.118f, 0), Quaternion.identity, 1f);
                        Grip(viewModel, new Vector3(0, -0.018f, 0f), new Vector3(0, -1f, 0.12f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, new Vector3(0, 0.039f, 0.06f));
                        break;
                    }
                case ToolId.Pickaxe:
                    {
                        if (tier < 2)
                        {
                            // the tiny diver's pickaxe: a wooden handle up from the fist, a steel pick across the top
                            Color32 wood = H("9a6436"), wood2 = H("7a4a26"), steel = H("b8c2cc"), steel2 = H("8a96a2");
                            mb.Cylinder(new Vector3(0, -0.06f, 0), 0.3f, 0.012f, 0.011f, 10, wood);
                            // leather wrap
                            for (int i = 0; i < 4; i++) mb.Torus(new Vector3(0, -0.035f + i * 0.022f, 0), 0.0125f, 0.0025f, 10, 4, wood2);
                            mb.RoundBox(new Vector3(0, 0.235f, 0), new Vector3(0.03f, 0.034f, 0.034f), 0.006f, steel2);
                            var path = new System.Collections.Generic.List<Vector3>
                                { new Vector3(0, 0.205f, -0.12f), new Vector3(0, 0.232f, -0.05f), new Vector3(0, 0.24f, 0f),
                                    new Vector3(0, 0.232f, 0.06f), new Vector3(0, 0.21f, 0.12f), new Vector3(0, 0.18f, 0.16f) };
                            mb.Tube(path, new[] { 0.003f, 0.011f, 0.015f, 0.012f, 0.007f, 0.002f }, 8, steel);
                            Grip(viewModel, new Vector3(0, 0f, 0), new Vector3(0, 1f, 0.05f), Forearm);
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
                            for (int i = 0; i < 3; i++)
                                // vents
                                mb.Box(new Vector3(0.026f, 0.025f, -0.03f + i * 0.015f), new Vector3(0.002f, 0.018f, 0.006f), dark);
                            mb.Box(new Vector3(0, -0.012f, 0.03f), new Vector3(0.012f, 0.02f, 0.012f), H("ff3a3a")); // trigger
                            mb.Push(new Vector3(0, 0.02f, 0.08f), Quaternion.Euler(90, 0, 0));
                            mb.Cylinder(Vector3.zero, 0.035f, 0.018f, 0.013f, 12, dark);
                            mb.Pop();
                            var bit = new MB();
                            bit.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                            bit.Cylinder(Vector3.zero, 0.07f, 0.0045f, 0.004f, 8, steel);
                            for (int k = 0; k < 10; k++)
                            {
                                bit.Push(new Vector3(0, 0.006f + k * 0.006f, 0), Quaternion.Euler(0, k * 50f, 25f));
                                bit.Box(Vector3.zero, new Vector3(0.012f, 0.0015f, 0.003f), H("98a2ac"));
                                bit.Pop();
                            }
                            bit.Cone(new Vector3(0, 0.07f, 0), 0.012f, 0.004f, 8, steel);
                            bit.Pop();
                            var bg = Mats.MakeObj("Bit", bit.ToMesh("drill_bit"), mat, root.transform, !viewModel);
                            bg.transform.localPosition = new Vector3(0, 0.02f, 0.115f);
                            Grip(viewModel, new Vector3(0, -0.06f, -0.01f), new Vector3(0, 0.2f, 1f), Forearm);
                            Head(root, new Vector3(0, 0.02f, 0.2f));
                        }
                        break;
                    }
                case ToolId.Washer:
                    {
                        Color32 shell = tier >= 2 ? H("ff7a2e") : H("ffc020"), rubberD = ToolKit.Rubber;
                        // grip: soft rubber, raked back, three finger dents in the accent colour
                        mb.Push(new Vector3(0, -0.075f, -0.045f), Quaternion.Euler(-12, 0, 0));
                        mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
                        ToolKit.Soft(mb, 0.027f, 0.036f, -0.08f, 0.085f, 0.014f, rubberD, 0.003f, 2.8f, 22);
                        mb.Pop();
                        for (int i = 0; i < 3; i++)
                            mb.RoundBox(new Vector3(0, 0.022f - i * 0.032f, 0.034f), new Vector3(0.036f, 0.012f, 0.012f), 0.005f, accent,
                                1);
                        mb.Pop();
                        // body: one fat bean, a black nose ring, a white racing stripe
                        ToolKit.Loft(mb,
                            new[] { new Vector3(-0.135f, 0.012f, 0.016f), new Vector3(-0.13f, 0.03f, 0.034f),
                                new Vector3(-0.11f, 0.044f, 0.05f), new Vector3(-0.05f, 0.052f, 0.06f), new Vector3(0.03f, 0.051f, 0.057f),
                                new Vector3(0.09f, 0.043f, 0.047f), new Vector3(0.125f, 0.034f, 0.036f),
                                new Vector3(0.132f, 0.024f, 0.026f) }, shell, 2.6f, 26);
                        ToolKit.Soft(mb, 0.0405f, 0.0435f, 0.098f, 0.122f, 0.006f, rubberD, 0f, 2.4f, 24);
                        foreach (var s in new[] { -1f, 1f })
                        {
                            mb.Tube(new[] { new Vector3(s * 0.0445f, 0.022f, -0.09f), new Vector3(s * 0.0515f, 0.02f, -0.04f),
                                new Vector3(s * 0.051f, 0.018f, 0.03f), new Vector3(s * 0.043f, 0.014f, 0.088f) },
                                new[] { 0.0035f, 0.0055f, 0.0055f, 0.0035f }, 7, ToolKit.Chalk);
                            for (int i = 0; i < 3; i++)
                                mb.RoundBox(new Vector3(s * 0.0505f, -0.022f, -0.075f + i * 0.022f), new Vector3(0.006f, 0.03f, 0.01f),
                                    0.003f, rubberD, 1); // cooling slots
                        }
                        // trigger in its guard
                        mb.Push(new Vector3(0, -0.062f, 0.018f), Quaternion.Euler(-16, 0, 0));
                        mb.RoundBox(Vector3.zero, new Vector3(0.017f, 0.052f, 0.014f), 0.006f, accent, 2);
                        mb.Pop();
                        mb.Tube(new[] { new Vector3(0, -0.045f, 0.07f), new Vector3(0, -0.085f, 0.066f), new Vector3(0, -0.112f, 0.04f),
                            new Vector3(0, -0.118f, 0.0f), new Vector3(0, -0.115f, -0.03f) },
                            new[] { 0.0065f, 0.0065f, 0.0065f, 0.0065f, 0.0065f }, 8, rubberD);
                        // pressure gauge, tilted towards you; its needle is a child of its own (it jumps when you fire)
                        mb.Push(new Vector3(0, 0.074f, -0.052f), Quaternion.Euler(-58, 0, 0));
                        mb.Cylinder(new Vector3(0, -0.022f, 0), 0.03f, 0.024f, 0.031f, 18, ToolKit.Brass);
                        mb.Cylinder(new Vector3(0, 0.007f, 0), 0.003f, 0.0255f, 0.0255f, 18, ToolKit.Chalk);
                        for (int i = 0; i < 7; i++)
                        {
                            float a = (-120f + i * 40f) * Mathf.Deg2Rad;
                            mb.Sphere(new Vector3(Mathf.Sin(a) * 0.0195f, 0.0105f, Mathf.Cos(a) * 0.0195f),
                                new Vector3(0.0026f, 0.001f, 0.0026f), i >= 5 ? H("e23a30")
                                    : H("2e3448"), 4, 7);
                        }
                        mb.Pop();
                        {
                            var nb = new MB();
                            nb.Tube(new[] { new Vector3(0, 0, -0.005f), new Vector3(0, 0, 0.017f) }, new[] { 0.0026f, 0.001f }, 6,
                                H("e23a30"));
                            nb.Sphere(Vector3.zero, new Vector3(0.0045f, 0.003f, 0.0045f), H("2e3448"), 5, 8);
                            var pivot = new GameObject("Gauge").transform;
                            pivot.SetParent(root.transform, false);
                            pivot.localPosition = new Vector3(0, 0.074f, -0.052f);
                            pivot.localRotation = Quaternion.Euler(-58, 0, 0);
                            var nd = Mats.MakeObj("Needle", nb.ToMesh("needle"), mat, pivot, false);
                            nd.transform.localPosition = new Vector3(0, 0.0125f, 0);
                            nd.transform.localRotation = Quaternion.Euler(0, -120, 0);
                        }
                        // lance: brass coupling, a ribbed heat sleeve, steel pipe(s), a flared nozzle in the tier's colour
                        float reach = IconMode ? 0.24f : 0.55f;
                        mb.Push(new Vector3(0, 0.012f, 0.13f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(new Vector3(0, -0.004f, 0), 0.034f, 0.0245f, 0.0245f, 6, ToolKit.Brass, true);
                        ToolKit.Handle(mb, 0.036f, 0.13f, 0.0185f, accent, false);
                        if (tier >= 2) foreach (var s in new[] { -1f, 1f })
                            mb.Cylinder(new Vector3(s * 0.0125f, 0.17f, 0), reach - 0.17f, 0.0095f, 0.0095f, 10, ToolKit.Steel);
                        else mb.Cylinder(new Vector3(0, 0.17f, 0), reach - 0.17f, 0.0115f, 0.0115f, 10, ToolKit.Steel);
                        mb.Lathe(new[] { new Vector2(0.015f, reach - 0.012f), new Vector2(0.024f, reach),
                            new Vector2(0.024f, reach + 0.018f), new Vector2(0.017f, reach + 0.03f), new Vector2(0.022f, reach + 0.058f),
                            new Vector2(0.018f, reach + 0.06f), new Vector2(0.006f, reach + 0.046f) }, 14, tier >= 2 ? accent
                                : H("ff4a2a"));
                        mb.Pop();
                        // the hose out of the grip, with a brass nut
                        var path =
                            IconMode ? new System.Collections.Generic.List<Vector3>
                                { new Vector3(0, -0.155f, -0.062f), new Vector3(0, -0.2f, -0.08f), new Vector3(0.01f, -0.25f, -0.13f),
                                    new Vector3(0.02f, -0.27f, -0.2f) }
                                : new System.Collections.Generic.List<Vector3>
                                    { new Vector3(0, -0.155f, -0.062f), new Vector3(0, -0.35f, -0.1f), new Vector3(0.05f, -0.7f, -0.2f),
                                        new Vector3(0.1f, -1.1f, -0.35f) };
                        mb.Tube(path, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, rubberD);
                        mb.Push(new Vector3(0, -0.165f, -0.063f), Quaternion.Euler(-12, 0, 0));
                        mb.Cylinder(new Vector3(0, -0.02f, 0), 0.026f, 0.021f, 0.021f, 6, ToolKit.Brass, true);
                        mb.Pop();
                        Grip(viewModel, new Vector3(0, -0.08f, -0.04f), new Vector3(0, -1f, 0.15f), new Vector3(0.3f, -0.3f, -0.9f));
                        Nozzle(root, new Vector3(0, 0.012f, 0.75f));
                        break;
                    }
            }
            if (mb.VertCount > 0)
            {
                var go = Mats.MakeObj("Mesh", mb.ToMesh("tool_" + t), mat, root.transform, !viewModel);
                go.transform.SetSiblingIndex(0);
            }
            if (clear.VertCount > 0)
            {
                // (icons are drawn onto nothing: solid)
                if (IconMode) for (int i = 0; i < clear.C.Count; i++) clear.C[i] = ToolKit.A(clear.C[i], 255);
                Mats.MakeObj("Clear", clear.ToMesh("toolclear_" + t), IconMode ? Mats.VertexCullOff : viewModel ? Mats.ClearVm : Mats.Clear,
                    root.transform, false);
            }
            buildRoot = null;
            return root;
        }

        static void Head(GameObject root, Vector3 p)
        {
            var t = new GameObject("Head").transform;
            t.SetParent(root.transform, false);
            t.localPosition = p;
        }

        static void Nozzle(GameObject root, Vector3 p)
        {
            var t = new GameObject("Nozzle").transform;
            t.SetParent(root.transform, false);
            t.localPosition = p;
        }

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

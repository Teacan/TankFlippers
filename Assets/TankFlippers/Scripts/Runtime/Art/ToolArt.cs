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

        public static GameObject Build(ToolId t, Transform parent, bool viewModel, int tier = 1)
        {
            var root = new GameObject("Tool_" + t);
            root.transform.SetParent(parent, false);
            var mat = viewModel ? ViewModelMat : Mats.Vertex;
            var mb = new MB();
            Color32 accent = tier >= 3 ? H("ffd040") : tier == 2 ? H("40e0ff") : H("ff6a3a");
            switch (t)
            {
                case ToolId.Hands:
                    if (!viewModel) { Object.Destroy(root); return null; }
                    Glove(mb, new Vector3(0.0f, 0, 0), H("ffffff"), H("ff8a2a"));
                    break;
                case ToolId.Net:
                    {
                        mb.Push(new Vector3(0, 0, -0.25f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 1.15f, 0.017f, 0.015f, 8, H("c8904a"));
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
                        Head(root, new Vector3(0, 0, 0.4f));
                        break;
                    }
                case ToolId.Sponge:
                    {
                        if (viewModel) Glove(mb, new Vector3(0, -0.04f, -0.06f), H("ffffff"), H("ffd040"));
                        mb.RoundBox(new Vector3(0, 0, 0.1f), new Vector3(0.16f, 0.09f, 0.11f), 0.03f, H("ffe040"), 2);
                        mb.RoundBox(new Vector3(0, 0, 0.17f), new Vector3(0.165f, 0.095f, 0.03f), 0.012f, H("3ab060"), 1);
                        for (int i = 0; i < 6; i++) mb.Sphere(new Vector3(-0.05f + (i % 3) * 0.05f, 0.046f, 0.07f + (i / 3) * 0.05f), 0.008f, H("d8b820"), 3, 5);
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
                        Head(root, new Vector3(0, 0, 0.82f));
                        break;
                    }
                case ToolId.Brush:
                    {
                        mb.Push(new Vector3(0, 0, -0.15f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.78f, 0.016f, 0.016f, 8, H("e8e0d0"));
                        mb.Cylinder(Vector3.zero, 0.18f, 0.022f, 0.022f, 8, accent);
                        mb.Pop();
                        mb.RoundBox(new Vector3(0, 0.02f, 0.66f), new Vector3(0.05f, 0.04f, 0.14f), 0.015f, H("2a8ae0"), 2);
                        for (int i = 0; i < 14; i++) mb.Box(new Vector3(((i % 2) - 0.5f) * 0.024f, -0.015f, 0.6f + (i / 2) * 0.02f), new Vector3(0.012f, 0.05f, 0.012f), H("f0f0f0"));
                        Head(root, new Vector3(0, -0.04f, 0.66f));
                        break;
                    }
                case ToolId.Hose:
                    {
                        mb.RoundBox(new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.14f, 0.06f), 0.02f, H("2aa050"), 2);
                        mb.Push(new Vector3(0, 0.02f, -0.05f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.3f, 0.03f, 0.024f, 12, H("2aa050"));
                        mb.Cylinder(new Vector3(0, 0.3f, 0), 0.04f, 0.032f, 0.032f, 12, accent);
                        mb.Pop();
                        mb.Box(new Vector3(0, -0.03f, 0.04f), new Vector3(0.015f, 0.06f, 0.03f), H("f0d040"));
                        var path = new System.Collections.Generic.List<Vector3> { new Vector3(0, -0.13f, -0.03f), new Vector3(0, -0.3f, -0.05f), new Vector3(0.05f, -0.6f, -0.15f), new Vector3(0.1f, -1.0f, -0.3f) };
                        mb.Tube(path, new[] { 0.018f, 0.018f, 0.018f, 0.018f }, 8, H("3a6ad0"));
                        Nozzle(root, new Vector3(0, 0.02f, 0.3f));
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
                        var path = new System.Collections.Generic.List<Vector3> { new Vector3(0, -0.15f, -0.05f), new Vector3(0, -0.35f, -0.1f), new Vector3(0.05f, -0.7f, -0.2f), new Vector3(0.1f, -1.1f, -0.35f) };
                        mb.Tube(path, new[] { 0.016f, 0.016f, 0.016f, 0.016f }, 8, H("2a2a36"));
                        Nozzle(root, new Vector3(0, 0.03f, 0.73f));
                        break;
                    }
            }
            if (mb.VertCount > 0)
            {
                var go = Mats.MakeObj("Mesh", mb.ToMesh("tool_" + t), mat, root.transform, !viewModel);
                go.transform.SetSiblingIndex(0);
            }
            return root;
        }

        static void Glove(MB mb, Vector3 at, Color32 c, Color32 cuff)
        {
            mb.RoundBox(at + new Vector3(0, -0.02f, -0.02f), new Vector3(0.1f, 0.06f, 0.11f), 0.03f, c, 2);
            for (int i = 0; i < 4; i++) mb.Capsule(at + new Vector3(-0.036f + i * 0.024f, -0.02f, 0.05f), 0.05f, 0.012f, c, 6);
            mb.Capsule(at + new Vector3(0.06f, -0.01f, 0.0f), 0.05f, 0.013f, c, 6);
            // sleeve running back toward the camera edge + a chunky cuff ring
            mb.Push(at + new Vector3(0, -0.02f, -0.07f), Quaternion.Euler(-90, 0, 0));
            mb.Cylinder(Vector3.zero, 0.03f, 0.04f, 0.042f, 10, H("f4f4f4"));
            mb.Cylinder(new Vector3(0, 0.025f, 0), 0.3f, 0.033f, 0.04f, 10, cuff);
            mb.Pop();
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

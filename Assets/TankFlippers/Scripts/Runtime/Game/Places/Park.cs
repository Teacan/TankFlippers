using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Food stands and palms, for the zoo.</summary>
    public static partial class Locations
    {
        /// <summary>A food or souvenir stand: a counter under a striped canopy, open to its front (+z).</summary>
        static void Kiosk(Transform root, string sign, Vector3 pos, float yaw, Color32 body, Color32 stripe, int topper)
        {
            var mb = new MB();
            const float W = 3.6f, D = 2.4f, Hh = 2.7f;
            mb.Box(new Vector3(0, Hh * 0.5f, -D * 0.5f), new Vector3(W, Hh, 0.12f), body);
            foreach (var sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * W * 0.5f, Hh * 0.5f, -D * 0.25f), new Vector3(0.12f, Hh, D * 0.5f), body);
                mb.Cylinder(new Vector3(sx * (W * 0.5f - 0.02f), 0, D * 0.5f), Hh, 0.06f, 0.06f, 8, C("f2f6f8"));
            }
            mb.Box(new Vector3(0, 0.5f, D * 0.42f), new Vector3(W, 1.0f, 0.5f), body);
            mb.Box(new Vector3(0, 1.03f, D * 0.42f), new Vector3(W + 0.1f, 0.07f, 0.66f), C("f2f6f8"));
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3(-1.2f + i * 0.8f, 1.55f + (i % 2) * 0.35f, -D * 0.5f + 0.2f), new Vector3(0.5f, 0.5f, 0.2f),
                    i % 2 == 0 ? stripe : C("ffd23f"));
            const int N = 9;
            for (int i = 0; i < N; i++)
            {
                float x0 = -W * 0.5f - 0.3f + i * (W + 0.6f) / N, x1 = x0 + (W + 0.6f) / N;
                var c = i % 2 == 0 ? stripe : C("fbfbf6");
                mb.QuadFace(new Vector3(x0, Hh + 0.75f, -D * 0.6f), new Vector3(x1, Hh + 0.75f, -D * 0.6f),
                    new Vector3(x1, Hh - 0.05f, D * 0.5f + 0.7f), new Vector3(x0, Hh - 0.05f, D * 0.5f + 0.7f), c, true);
                mb.QuadFace(new Vector3(x0, Hh - 0.05f, D * 0.5f + 0.7f), new Vector3(x1, Hh - 0.05f, D * 0.5f + 0.7f),
                    new Vector3(x1, Hh - 0.33f, D * 0.5f + 0.7f), new Vector3(x0, Hh - 0.33f, D * 0.5f + 0.7f), c, true);
            }
            if (topper == 0) TownArt.FishStatue(mb, new Vector3(0, Hh + 0.35f, -0.3f), 0.8f, C("ff8a3a"));
            else if (topper == 1)
            {
                mb.Cone(new Vector3(0, Hh + 0.3f, -0.2f) + Vector3.up * 0.9f, -0.95f, 0.36f, 14, C("e0a860"));
                mb.Sphere(new Vector3(0, Hh + 1.35f, -0.2f), 0.44f, C("ffb8d0"), 8, 12);
                mb.Sphere(new Vector3(0, Hh + 1.85f, -0.2f), 0.34f, C("bff0e0"), 8, 12);
                mb.Sphere(new Vector3(0.05f, Hh + 2.24f, -0.2f), 0.09f, C("e02a3a"), 6, 8);
            }
            else if (topper == 2)
            {
                mb.Sphere(new Vector3(0, Hh + 1.05f, -0.3f), new Vector3(0.8f, 0.55f, 0.5f), C("5a8ac0"), 8, 12);
                mb.Sphere(new Vector3(0.95f, Hh + 1.25f, -0.3f), new Vector3(0.16f, 0.42f, 0.1f), C("5a8ac0"), 6, 8);
                foreach (var ez in new[] { 0.12f, -0.72f }) mb.Sphere(new Vector3(-0.5f, Hh + 1.2f, ez), 0.07f, C("1a1a22"), 6, 8);
            }
            var go = EnvArt.Obj("Kiosk", mb, root, pos, yaw, false);
            void Col(Vector3 c, Vector3 s)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
            Col(new Vector3(0, Hh * 0.5f, -D * 0.5f), new Vector3(W, Hh, 0.2f));
            Col(new Vector3(0, 0.55f, D * 0.42f), new Vector3(W, 1.1f, 0.6f));
            foreach (var sx in new[] { -1f, 1f }) Col(new Vector3(sx * W * 0.5f, Hh * 0.5f, 0), new Vector3(0.14f, Hh, D));
            Label(go.transform, sign, new Vector3(0, Hh - 0.2f, D * 0.5f + 0.73f), 0, 0.3f, H("16324a"));
        }

        /// <summary>A palm (the pack's, or a drawn one).</summary>
        static void PalmTree(Transform root, Vector3 pos, System.Random r, float size = 1.15f)
        {
            MB mb = null;
            for (int i = 0; i < 6; i++) // (the pack also has a stumpy pineapple of a palm: not here)
            {
                mb = NatureArt.Tree(NatureArt.Kind.Palm, r, false, size);
                if (mb == null) break;
                float top = 0;
                foreach (var v in mb.V) top = Mathf.Max(top, v.y);
                if (top > 3.6f * size) break;
            }
            if (mb == null)
            {
                mb = new MB();
                float h = 5.2f + (float)r.NextDouble() * 1.6f, lean = 0.5f;
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float k = i / 6f;
                    path.Add(new Vector3(lean * k * k, h * k, 0));
                    rad.Add(Mathf.Lerp(0.2f, 0.11f, k));
                }
                mb.Tube(path, rad, 8, C("a08058"));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var s = new Vector3(-d.z, 0, d.x);
                    var top = new Vector3(lean, h, 0);
                    var pa = new List<Vector3>();
                    var pb = new List<Vector3>();
                    var ca = new List<Color32>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f;
                        var p = top + d * (t * 2.3f) + Vector3.up * (0.55f * t - 1.9f * t * t);
                        float w = 0.32f * Mathf.Sin(Mathf.PI * (0.12f + 0.86f * t));
                        pa.Add(p - s * w);
                        pb.Add(p + s * w);
                        ca.Add(Mats.Shade(C("4aa84a"), 1f - 0.2f * t));
                    }
                    mb.Strip(pa, pb, ca, ca);
                }
            }
            TreeObj(root, mb, pos, (float)r.NextDouble() * 360f, "Palm");
        }
    }
}

using UnityEngine;

namespace TF
{
    /// <summary>The shrink ray's zap: a spinning glowing helix from the gun to the target and a ring burst there.</summary>
    public class ShrinkBeam : MonoBehaviour
    {
        static Mesh beamMesh, ringMesh;
        Transform beam, ring;
        Vector3 a, b;
        float t;

        public static void Play(Vector3 from, Vector3 to)
        {
            if (beamMesh == null) BuildMeshes();
            var go = new GameObject("ShrinkBeam");
            var sb = go.AddComponent<ShrinkBeam>();
            sb.a = from;
            sb.b = to;
            var bm = Mats.MakeObj("Beam", beamMesh, Mats.Vertex, go.transform, false);
            sb.beam = bm.transform;
            var rg = Mats.MakeObj("Ring", ringMesh, Mats.Vertex, go.transform, false);
            sb.ring = rg.transform;
            sb.ring.position = to;
            sb.Apply();
            Sfx.At(SfxId.Whoosh, from, 0.8f, 1.9f);
            Sfx.At(SfxId.Sparkle, to, 0.9f, 0.7f);
            Sfx.At(SfxId.Pop, to, 0.6f, 2.4f);
            Fx.Sparkle(to, 16);
            Fx.Stars(to, 4);
            if (PlayerController.Cam != null && Vector3.Distance(PlayerController.Cam.transform.position, from) < 1.2f) CamShake.Add(0.12f);
        }

        static void BuildMeshes()
        {
            var mb = new MB();
            var cyan = Mats.Glow(new Color32(90, 255, 255, 255));
            var pink = Mats.Glow(new Color32(255, 80, 210, 255));
            mb.Cylinder(Vector3.zero, 1f, 0.008f, 0.008f, 6, Mats.Glow(new Color32(230, 255, 255, 255)), false);
            // two interleaved helices along +y (0..1)
            for (int h = 0; h < 2; h++)
            {
                var path = new System.Collections.Generic.List<Vector3>();
                int n = 120;
                for (int i = 0; i <= n; i++)
                {
                    float y = i / (float)n, ang = y * Mathf.PI * 2f * 9f + h * Mathf.PI;
                    path.Add(new Vector3(Mathf.Cos(ang) * 0.03f, y, Mathf.Sin(ang) * 0.03f));
                }
                var radii = new float[path.Count];
                for (int i = 0; i < radii.Length; i++) radii[i] = 0.006f;
                mb.Tube(path, radii, 5, h == 0 ? cyan : pink);
            }
            beamMesh = mb.ToMesh("shrinkbeam");
            var rb = new MB();
            rb.Torus(Vector3.zero, 0.2f, 0.012f, 32, 5, cyan);
            rb.Torus(Vector3.zero, 0.13f, 0.01f, 28, 5, pink);
            ringMesh = rb.ToMesh("shrinkring");
        }

        void Update()
        {
            t += Time.deltaTime;
            Apply();
            if (t > 0.5f) Destroy(gameObject);
        }

        void Apply()
        {
            var d = b - a;
            float len = Mathf.Max(0.01f, d.magnitude);
            float w = Mathf.Clamp01(1f - t / 0.4f);
            w = w * w * (3 - 2 * w) * (1f + 0.25f * Mathf.Sin(t * 60f));
            beam.position = a;
            beam.rotation = Quaternion.FromToRotation(Vector3.up, d / len) * Quaternion.Euler(0, t * 900f, 0);
            beam.localScale = new Vector3(w, len, w);
            float rk = Mathf.Clamp01(t / 0.45f);
            ring.rotation = Quaternion.LookRotation(d / len) * Quaternion.Euler(90, 0, t * 400f);
            ring.localScale = Vector3.one * (0.2f + rk * 1.4f) * (1f - rk);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The water that runs over a waterfall piece in a vivarium while its pump works: a thin sheet down the steps, foam and drops
    /// where it lands.</summary>
    public class FallView : MonoBehaviour
    {
        // the way down each piece, from Tools/blender/s_vivarium.py: x, y (away), z (up), half the width, seen from the front
        static readonly float[] Low = { 0f, 0.04f, 0.316f, 0.033f, 0f, 0.001f, 0.316f, 0.036f, 0f, -0.037f, 0.315f, 0.032f, 0f, -0.043f,
            0.266f, 0.032f, 0f, -0.049f, 0.2f, 0.035f, 0f, -0.061f, 0.196f, 0.033f, 0f, -0.063f, 0.196f, 0.036f, 0f, -0.077f, 0.195f,
            0.032f, 0f, -0.083f, 0.154f, 0.032f, 0f, -0.089f, 0.095f, 0.035f, 0f, -0.101f, 0.091f, 0.033f, 0f, -0.103f, 0.091f, 0.036f,
            0f, -0.117f, 0.09f, 0.032f, 0f, -0.124f, 0.05f, 0.031f, 0f, -0.128f, -0.01f, 0.035f };
        static readonly float[] Tall = { 0f, 0.04f, 0.526f, 0.044f, 0f, 0.004f, 0.526f, 0.048f, 0f, -0.032f, 0.525f, 0.043f, 0f, -0.038f,
            0.456f, 0.043f, 0f, -0.044f, 0.37f, 0.046f, 0f, -0.056f, 0.366f, 0.044f, 0f, -0.056f, 0.366f, 0.048f, 0f, -0.067f, 0.365f,
            0.043f, 0f, -0.073f, 0.291f, 0.043f, 0f, -0.079f, 0.2f, 0.046f, 0f, -0.091f, 0.196f, 0.044f, 0f, -0.096f, 0.196f, 0.048f,
            0f, -0.112f, 0.195f, 0.043f, 0f, -0.118f, 0.151f, 0.043f, 0f, -0.124f, 0.09f, 0.046f, 0f, -0.136f, 0.086f, 0.044f, 0f, -0.143f,
            0.086f, 0.048f, 0f, -0.162f, 0.085f, 0.043f, 0f, -0.169f, 0.047f, 0.041f, 0f, -0.173f, -0.01f, 0.047f };
        static readonly float[] Steps = { 0f, 0.13f, 0.119f, 0.027f, 0f, 0.057f, 0.118f, 0.03f, 0.008f, 0.047f, 0.097f, 0.025f, 0.009f,
            0.068f, 0.087f, 0.027f, 0.009f, -0.005f, 0.086f, 0.03f, 0.001f, -0.015f, 0.065f, 0.025f, -0.008f, 0.006f, 0.055f,
            0.027f, -0.008f, -0.067f, 0.054f, 0.03f, -0.01f, -0.077f, 0.033f, 0.025f, -0.003f, -0.056f, 0.023f, 0.027f, -0.003f, -0.129f,
            0.022f, 0.03f, 0.007f, -0.139f, 0.001f, 0.025f, 0f, -0.15f, -0.01f, 0.03f };
        public static bool Has(PM m) => m == PM.S_Waterfall || m == PM.S_WaterfallTall || m == PM.S_BrookStones;

        TankView tv;
        PM model;
        MeshRenderer sheet;
        Transform foam;
        Material mat;
        float run, fxT, width;
        Vector3 foot;
        static readonly int _FloorY = Shader.PropertyToID("_FloorY"), _Scroll = Shader.PropertyToID("_Scroll");
        static readonly Dictionary<PM, Mesh> sheets = new Dictionary<PM, Mesh>();
        static Mesh foamMesh;

        /// <summary>A piece came into a tank (null = out of it).</summary>
        public static void Home(PropView pv, TankView tank)
        {
            if (!Has(pv.model)) return;
            var f = pv.GetComponent<FallView>();
            if (tank != null && !tank.Viv) tank = null;
            if (f != null && f.tv == tank) return;
            if (f != null) { f.enabled = false; Destroy(f); }
            if (tank == null) return;
            f = pv.gameObject.AddComponent<FallView>();
            f.tv = tank;
            f.model = pv.model;
            f.Build();
        }

        static Texture2D water;

        /// <summary>Thin, clear water over dark rock: long white threads, a little teal between them (repeats downwards).</summary>
        static Texture2D Water
        {
            get
            {
                if (water != null) return water;
                const int W = 64, H = 128;
                water = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "vivfall", wrapMode = TextureWrapMode.Repeat };
                var px = new Color[W * H];
                float P(float x, float y, float sy, int s)
                {
                    float v = y / H;
                    return Mathf.Lerp(Tex.Fbm(x, v * sy, s, 3), Tex.Fbm(x, (v - 1f) * sy, s, 3), Mathf.SmoothStep(0, 1, v));
                }
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float a = P(x * 0.34f, y, 3f, 41), b = P(x * 0.13f, y, 2f, 57), c = P(x * 0.55f, y, 9f, 63),
                        e = Mathf.Abs(x / (W - 1f) - 0.5f) * 2f;
                    var col = Color.Lerp(new Color(0.40f, 0.62f, 0.68f), new Color(0.72f, 0.87f, 0.90f), Mathf.Clamp01(b * 1.5f - 0.2f));
                    col = Color.Lerp(col, Color.white, Mathf.Clamp01((a - 0.52f) * 6f) * 0.85f);
                    col = Color.Lerp(col, Color.white, Mathf.Clamp01((c - 0.63f) * 9f));
                    px[y * W + x] = Color.Lerp(col, new Color(0.93f, 0.98f, 1f), Mathf.Clamp01((e - 0.78f) * 4f) * 0.7f);
                }
                water.SetPixels(px);
                water.Apply(true, true);
                return water;
            }
        }

        static float[] Path(PM m) => m == PM.S_Waterfall ? Low : m == PM.S_WaterfallTall ? Tall : Steps;

        /// <summary>Where the water comes out of the rock (the piece's own space).</summary>
        public Vector3 Spring { get { var a = Path(model); return new Vector3(-a[0], a[2], -a[1]); } }

        void Build()
        {
            var a = Path(model);
            int n = a.Length / 4;
            Vector3 P(int i) => new Vector3(-a[i * 4], a[i * 4 + 2], -a[i * 4 + 1]);
            foot = P(n - 1);
            width = a[n * 4 - 1];
            if (!sheets.TryGetValue(model, out var m) || m == null)
            {
                // two layers: the sheet itself, and a narrower one a little further out that bulges where it falls
                var mb = new MB { keepFlush = true };
                var w = new Color32(255, 255, 255, 255);
                for (int lay = 0; lay < 2; lay++)
                {
                    float v = lay * 0.37f;
                    int from = -1;
                    for (int i = 0; i < n; i++)
                    {
                        // (out of the rock)
                        var p = P(i);
                        var d = (i + 1 < n ? P(i + 1) : p) - (i > 0 ? P(i - 1) : p);
                        d.x = 0;
                        d = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
                        var nr = new Vector3(0, d.z, -d.y);
                        if (nr.z < 0) nr = -nr;
                        if (i > 0) v += (p - P(i - 1)).magnitude;
                        float fall = Mathf.Clamp01(-d.y), half = a[i * 4 + 3] * (lay == 0 ? 1f : 0.55f),
                            wob = Mathf.Sin(i * 2.3f + lay * 1.7f) * 0.003f;
                        p += nr * (0.0035f + lay * (0.002f + 0.004f * fall));
                        p.x += wob;
                        int k = mb.Vert(p + Vector3.left * half - nr * 0.0015f, (nr + Vector3.left * 0.7f).normalized,
                            new Vector2(0, v / 0.15f), w);
                        mb.Vert(p + nr * 0.002f, nr, new Vector2(0.5f, v / 0.15f), w);
                        mb.Vert(p + Vector3.right * half - nr * 0.0015f, (nr + Vector3.right * 0.7f).normalized, new Vector2(1, v / 0.15f),
                            w);
                        if (from >= 0) foreach (int q in new[] { 0, 1 })
                        {
                            mb.Quad(from + q, from + q + 1, k + q + 1, k + q);
                            mb.Quad(from + q, k + q, k + q + 1, from + q + 1);
                        }
                        from = k;
                    }
                }
                sheets[model] = m = mb.ToMesh("fall");
            }
            mat = new Material(Mats.Toon(Color.white, Water, false, 0f, 0f, "vivfall")) { name = "Fall", renderQueue = 2920 };
            var go = Mats.MakeObj("Fall", m, mat, transform, false);
            go.layer = Layers.Prop;
            sheet = go.GetComponent<MeshRenderer>();
            sheet.enabled = false;
            if (foamMesh == null)
            {
                var fb = new MB { keepFlush = true };
                var r = new System.Random(4);
                for (int i = 0; i < 16; i++)
                {
                    float q = i * 2.4f, e = Mathf.Sqrt((i + 0.5f) / 16f), s = Flora.R(r, 0.13f, 0.24f) * (1.2f - e * 0.6f);
                    fb.Sphere(new Vector3(Mathf.Cos(q) * e, s * 0.1f, Mathf.Sin(q) * e * 0.55f), new Vector3(s, s * 0.55f, s), 5, 8,
                        Flora.C(i % 3 == 0 ? "dff5ff" : "ffffff"));
                }
                foamMesh = fb.ToMesh("foam");
            }
            foam = Mats.MakeObj("Foam", foamMesh, Flora.Leafy(0f, 1f), transform, false).transform;
            foam.gameObject.layer = Layers.Prop;
            foam.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (tv == null || sheet == null) return;
            float dt = Time.deltaTime;
            bool want = tv.pump > 0 && tv.level > 0.12f;
            run = Mathf.MoveTowards(run, want ? 1f : 0f, dt * (want ? 0.8f : 1.6f));
            bool on = run > 0.01f;
            if (sheet.enabled != on) sheet.enabled = on;
            // the surface it falls into: the pool, or the ground if the piece stands ashore
            var l = tv.WorldToLocal(transform.TransformPoint(foot));
            float bed = tv.BedY(l.x, l.z), line = Mathf.Max(bed, tv.PoolTopLocal), y = line - tv.WorldToLocal(transform.position).y;
            bool wet = tv.PoolTopLocal > bed + 0.005f;
            if (foam.gameObject.activeSelf != (on && wet)) foam.gameObject.SetActive(on && wet);
            if (!on) return;
            // (starting, it creeps down from the top; stopping, it runs dry)
            float top = Path(model)[2];
            mat.SetFloat(_FloorY, Mathf.Max(y - 0.004f, Mathf.Lerp(top + 0.01f, y - 0.01f, Mathf.SmoothStep(0, 1, run))));
            mat.SetVector(_Scroll, new Vector4(0, tv.pump > 1 ? 1.7f : 1.25f, 0, 0));
            if (!wet) return;
            float s = 1f + 0.1f * Mathf.Sin(Time.time * 7f), k = width * 1.05f * run;
            foam.localPosition = new Vector3(foot.x, y - 0.001f, foot.z + 0.012f);
            foam.localScale = new Vector3(k * s, k * (0.8f + 0.2f * Mathf.Sin(Time.time * 11f)), k * (2f - s));
            fxT -= dt;
            if (fxT > 0 || run < 0.95f) return;
            fxT = 0.13f;
            var cam = PlayerController.Cam;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 36f) return;
            float fs = Fx.Scale;
            Fx.Scale = 0.32f;
            var at = foam.position + tv.transform.right * Random.Range(-0.8f, 0.8f) * width;
            Fx.Bubbles(at + Vector3.down * 0.015f, 1);
            if (Random.value < 0.3f) Fx.Splash(at, Vector3.up, 1);
            if (Random.value < 0.12f) Fx.Ring(at + tv.transform.forward * 0.03f, 0.1f);
            Fx.Scale = fs;
            if (Random.value < 0.10f) Fx.Mist(at + Vector3.up * 0.03f, Vector3.up * 0.05f, 1);
        }

        void OnDestroy()
        {
            if (sheet != null) Destroy(sheet.gameObject);
            if (foam != null) Destroy(foam.gameObject);
            if (mat != null) Destroy(mat);
        }
    }
}

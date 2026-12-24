// What moves by itself in the interface: swaying, bubbles, bursts, passing fish, windows that pop in, water.
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>A vertical colour gradient over any UI graphic. `tint`: top and low are laid over the graphic's own colour with
    /// their alpha, otherwise they multiply it.</summary>
    public class VGrad : BaseMeshEffect
    {
        public Color top = Color.white, low = Color.white;
        public bool tint;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            float a = float.MaxValue, b = float.MinValue;
            UIVertex v = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                a = Mathf.Min(a, v.position.y);
                b = Mathf.Max(b, v.position.y);
            }
            float h = Mathf.Max(0.01f, b - a);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                var g = Color.Lerp(low, top, (v.position.y - a) / h);
                Color c = v.color;
                if (tint)
                {
                    float al = c.a;
                    c = Color.Lerp(c, new Color(g.r, g.g, g.b), g.a);
                    c.a = al;
                }
                else c *= g;
                v.color = c;
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Rocks gently round its pivot.</summary>
    public class Sway : MonoBehaviour
    {
        float amp, freq, phase, rest;

        public void Set(float a, float f, float p, float r = 0)
        {
            amp = a;
            freq = f;
            phase = p;
            rest = r;
        }

        void Update()
        {
            transform.localRotation = Quaternion.Euler(0, 0, rest + Mathf.Sin(Time.unscaledTime * freq * 2f + phase) * amp);
        }
    }

    /// <summary>A bubble that wobbles up through its window and starts again at the bottom.</summary>
    public class RiseBubble : MonoBehaviour
    {
        public float w = 500, h = 500;
        RectTransform rt;
        float speed, phase, size;

        void Start()
        {
            rt = (RectTransform)transform;
            size = rt.sizeDelta.x;
            speed = 16f + size * 1.3f;
            phase = UnityEngine.Random.value * 10;
        }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.y += speed * Time.unscaledDeltaTime;
            p.x += Mathf.Sin(Time.unscaledTime * 1.6f + phase) * 9f * Time.unscaledDeltaTime;
            if (p.y > h + size) { p.y = -size; p.x = UnityEngine.Random.Range(0, w); }
            rt.anchoredPosition = p;
        }
    }

    /// <summary>One bubble of a burst: shoots out, slows, rises and fades.</summary>
    public class BurstBit : MonoBehaviour
    {
        public Vector2 v;
        float t;
        RectTransform rt;
        Image im;
        Color c;

        void Start()
        {
            rt = (RectTransform)transform;
            im = GetComponent<Image>();
            c = im.color;
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            t += dt;
            v *= Mathf.Exp(-3.2f * dt);
            v.y += 70f * dt;
            rt.anchoredPosition += v * dt;
            var k = c;
            k.a *= Mathf.Clamp01((0.9f - t) * 3f);
            im.color = k;
            if (t > 0.9f) Destroy(gameObject);
        }
    }

    /// <summary>A fish silhouette that swims through a window and comes back some other way.</summary>
    public class PassingFish : MonoBehaviour
    {
        public float w = 500, h = 500;
        RectTransform rt;
        float speed, phase, y;
        int dir;

        void Start()
        {
            rt = (RectTransform)transform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            dir = UnityEngine.Random.value < 0.5f ? 1 : -1;
            New();
            y = rt.anchoredPosition.y;
        }

        void New() { speed = UnityEngine.Random.Range(24f, 58f); phase = UnityEngine.Random.value * 10; }

        void Update()
        {
            var p = rt.anchoredPosition;
            p.x += dir * speed * Time.unscaledDeltaTime;
            p.y = y + Mathf.Sin(Time.unscaledTime * 0.7f + phase) * 12f;
            if (p.x < -140 || p.x > w + 140)
            {
                dir = -dir;
                New();
                y = UnityEngine.Random.Range(h * 0.2f, h * 0.85f);
                p.x = Mathf.Clamp(p.x, -130, w + 130);
            }
            rt.anchoredPosition = p; // (the glyph looks left)
            rt.localScale = new Vector3(-dir, 1 + 0.03f * Mathf.Sin(Time.unscaledTime * 6f + phase), 1);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(Time.unscaledTime * 0.7f + phase) * 5f * dir);
        }
    }

    /// <summary>Pops in when it appears: grows past its size and settles, optionally after a delay.</summary>
    public class PopIn : MonoBehaviour
    {
        public float delay, from = 0.6f;
        float t;
        CanvasGroup cg;

        void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable() { t = -delay; Apply(); }

        public static T On<T>(T c, float delay, float from = 0.6f) where T : Component
        {
            var p = c.gameObject.AddComponent<PopIn>();
            p.delay = delay;
            p.from = from;
            p.t = -delay;
            p.Apply();
            return c;
        }

        void Apply()
        {
            float k = Mathf.Clamp01(t / 0.34f), s = 1 + (from - 1) * Mathf.Pow(1 - k, 3) * Mathf.Cos(k * 7f);
            transform.localScale = new Vector3(s, s, 1);
            if (cg != null) cg.alpha = Mathf.Clamp01(t / 0.12f);
        }

        void Update()
        {
            t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            Apply();
            if (t > 0.34f)
            {
                transform.localScale = Vector3.one;
                if (cg != null) cg.alpha = 1;
                Destroy(this);
            }
        }
    }

    /// <summary>A body of water with a rolling, foaming edge: rising from the bottom, or (side) standing on the left.</summary>
    public class WaveSheet : MaskableGraphic
    {
        public bool side;
        public float level, amp = 14, len = 260, speed = 1, phase, foamW = 5;
        public Color deep = Color.blue, near = Color.cyan, foam = Color.white;

        public static WaveSheet Make(Transform parent, bool side, Color deep, Color near, Color foam, float amp, float len, float speed,
            float phase, string name = "Water")
        {
            var w = UIKit.Node(parent, name).gameObject.AddComponent<WaveSheet>();
            w.rectTransform.Fill();
            w.raycastTarget = false;
            w.side = side;
            w.deep = deep;
            w.near = near;
            w.foam = foam;
            w.amp = amp;
            w.len = len;
            w.speed = speed;
            w.phase = phase;
            return w;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float L = side ? r.height : r.width, t = Time.unscaledTime * speed;
            int n = Mathf.Clamp(Mathf.CeilToInt(L / 22f), 8, 160);
            var f0 = foam;
            f0.a = 0;
            for (int i = 0; i <= n; i++)
            {
                float u = L * i / n,
                    e = level + amp
                        * (0.65f * Mathf.Sin(u / len * Mathf.PI * 2f + t + phase)
                            + 0.35f * Mathf.Sin(u / len * 11.3f - t * 1.3f + phase * 2f));
                void V(float a, Color c)
                {
                    vh.AddVert(side ? new Vector3(r.xMin + a, r.yMin + u) : new Vector3(r.xMin + u, r.yMin + a), c * color, Vector4.zero);
                }
                // (soft edges: the interface is not anti-aliased)
                V(0, deep);
                V(e, near);
                V(e + 1.6f, foam);
                V(e + foamW, foam);
                V(e + foamW + 2.4f, f0);
                if (i == 0) continue;
                int k = i * 5, j = k - 5;
                for (int q = 0; q < 4; q++)
                {
                    vh.AddTriangle(j + q, k + q, k + q + 1);
                    vh.AddTriangle(j + q, k + q + 1, j + q + 1);
                }
            }
        }

        void Update() { SetVerticesDirty(); }
    }
}

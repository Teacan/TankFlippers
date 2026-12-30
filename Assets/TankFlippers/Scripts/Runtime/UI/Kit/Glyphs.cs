using System;
using UnityEngine;

namespace TF
{
    /// <summary>The second set of icons (tasks, HUD, menus): each one is a signed distance function in a unit box, y up.
    /// `IconPainter.Glyph(name)` falls through to these.</summary>
    public static partial class IconPainter
    {
        static float U(params float[] d)
        {
            float m = d[0];
            for (int i = 1; i < d.Length; i++) m = Mathf.Min(m, d[i]);
            return m;
        }

        static float Path(Vector2 p, float r, params Vector2[] v)
        {
            float m = 9;
            for (int i = 0; i + 1 < v.Length; i++) m = Mathf.Min(m, Seg(p, v[i], v[i + 1], r));
            return m;
        }

        static float Drop(Vector2 p, Vector2 c, float r) =>
            U(Circle(p, c, r), Poly(p, new[] { c + V(0, r * 2.15f), c + V(-r * 0.86f, r * 0.5f), c + V(r * 0.86f, r * 0.5f) }));

        static float ArrowV(Vector2 p, float x, float y0, float y1, float r)
        {
            float s = Mathf.Sign(y1 - y0), h = r * 2.6f;
            return U(Seg(p, V(x, y0), V(x, y1 - s * h * 0.6f), r),
                Poly(p, new[] { V(x, y1), V(x - h, y1 - s * h * 1.15f), V(x + h, y1 - s * h * 1.15f) }) - 0.012f);
        }

        static float FishAt(Vector2 p, Vector2 c, float s)
        {
            var q = V((p.x - c.x) / s + 0.5f, (p.y - c.y) / s + 0.5f);
            float body = V(q.x - 0.44f, (q.y - 0.5f) / 0.62f).magnitude - 0.27f;
            float tail = Poly(q, new[] { V(0.64f, 0.5f), V(0.9f, 0.72f), V(0.84f, 0.5f), V(0.9f, 0.28f) });
            return Sub(U(body, tail), Circle(q, V(0.3f, 0.54f), 0.05f)) * s;
        }

        static float WaveLine(Vector2 p, float y, float r) =>
            Mathf.Max(Mathf.Abs(p.y - y - 0.045f * Mathf.Sin(p.x * 19f)) * 0.8f - r, Mathf.Abs(p.x - 0.5f) - 0.4f);

        static float Mic(Vector2 p) => U(Seg(p, V(0.5f, 0.76f), V(0.5f, 0.5f), 0.155f),
            Mathf.Max(Ring(Seg(p, V(0.5f, 0.76f), V(0.5f, 0.5f), 0.26f), 0.045f), p.y - 0.56f),
            Seg(p, V(0.5f, 0.24f), V(0.5f, 0.12f), 0.045f), Box(p, V(0.5f, 0.09f), V(0.18f, 0.04f), 0.04f));

        /// <summary>The shape behind a glyph name, or null.</summary>
        public static Func<Vector2, float> Shape(string name)
        {
            switch (name)
            {
                // ---- job tasks
                case "net": return p =>
                {
                    float bag = Poly(p, new[] { V(0.13f, 0.6f), V(0.69f, 0.6f), V(0.5f, 0.16f), V(0.32f, 0.16f) }) - 0.02f, holes = 9;
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
                        holes = Mathf.Min(holes, Box(Rot(p, V(0.41f, 0.38f), 45), V(0.41f + (i - 1.5f) * 0.125f, 0.38f + (j - 1) * 0.125f),
                            V(0.036f, 0.036f), 0.01f));
                    return U(Sub(Mathf.Max(bag, p.y - 0.56f), holes), Ring(Oval(p, V(0.41f, 0.64f), 0.28f, 0.13f), 0.04f),
                        Seg(p, V(0.68f, 0.68f), V(0.92f, 0.9f), 0.05f));
                };
                case "drain": return p => U(Drop(p, V(0.36f, 0.34f), 0.23f), ArrowV(p, 0.79f, 0.84f, 0.16f, 0.055f));
                case "refill": return p => U(Drop(p, V(0.36f, 0.34f), 0.23f), ArrowV(p, 0.79f, 0.16f, 0.84f, 0.055f));
                case "drop":
                    return p =>
                        Sub(Drop(p, V(0.5f, 0.36f), 0.28f),
                            Mathf.Max(Ring(Circle(p, V(0.5f, 0.36f), 0.18f), 0.03f), Mathf.Max(p.x - 0.46f, p.y - 0.36f)));
                case "brush": return p =>
                {
                    var q = Rot(p, V(0.5f, 0.5f), 40);
                    float b = Box(q, V(0.5f, 0.78f), V(0.06f, 0.24f), 0.06f), head = Box(q, V(0.5f, 0.46f), V(0.24f, 0.075f), 0.04f),
                        br = 9;
                    for (int i = 0; i < 5; i++) br = Mathf.Min(br, Box(q, V(0.32f + i * 0.09f, 0.26f), V(0.03f, 0.13f), 0.02f));
                    return U(b, head, br);
                };
                case "sponge":
                    return p =>
                        U(Sub(Box(p, V(0.46f, 0.38f), V(0.36f, 0.22f), 0.09f),
                            U(Circle(p, V(0.28f, 0.42f), 0.055f), Circle(p, V(0.45f, 0.3f), 0.045f), Circle(p, V(0.56f, 0.46f), 0.06f),
                                Circle(p, V(0.7f, 0.31f), 0.045f))),
                            Ring(Circle(p, V(0.72f, 0.76f), 0.1f), 0.03f), Ring(Circle(p, V(0.5f, 0.74f), 0.055f), 0.025f));
                case "gravel": return p =>
                {
                    float g = 9;
                    foreach (var (x, y, rx,
                        ry) in new[] { (0.22f, 0.24f, 0.15f, 0.11f), (0.52f, 0.23f, 0.13f, 0.1f), (0.81f, 0.25f, 0.13f, 0.12f),
                            (0.36f, 0.47f, 0.14f, 0.1f), (0.66f, 0.48f, 0.14f, 0.11f), (0.5f, 0.71f, 0.13f, 0.1f) })
                        g = Mathf.Min(g, Oval(p, V(x, y), rx, ry));
                    return g;
                };
                case "coral":
                    return p =>
                        U(Path(p, 0.062f, V(0.5f, 0.14f), V(0.5f, 0.86f)), Path(p, 0.055f, V(0.5f, 0.3f), V(0.27f, 0.46f), V(0.25f, 0.76f)),
                            Path(p, 0.055f, V(0.5f, 0.42f), V(0.74f, 0.56f), V(0.76f, 0.8f)),
                            Path(p, 0.045f, V(0.26f, 0.5f), V(0.12f, 0.6f)), Path(p, 0.045f, V(0.75f, 0.6f), V(0.89f, 0.64f)),
                            Oval(p, V(0.5f, 0.13f), 0.28f, 0.07f));
                case "cog": return p =>
                {
                    float t = Circle(p, V(0.5f, 0.5f), 0.28f);
                    for (int i = 0; i < 4; i++) t = Mathf.Min(t, Box(Rot(p, V(0.5f, 0.5f), i * 45), V(0.5f, 0.5f), V(0.075f, 0.4f), 0.03f));
                    return Sub(t, Circle(p, V(0.5f, 0.5f), 0.12f));
                };
                case "return": return p => U(FishAt(p, V(0.52f, 0.64f), 0.74f), WaveLine(p, 0.3f, 0.032f), WaveLine(p, 0.16f, 0.032f));
                case "stock":
                    return p => U(FishAt(p, V(0.42f, 0.42f), 0.86f), Box(p, V(0.79f, 0.79f), V(0.15f, 0.045f), 0.03f),
                        Box(p, V(0.79f, 0.79f), V(0.045f, 0.15f), 0.03f));
                case "boot":
                    return p =>
                        U(Sub(U(Box(p, V(0.38f, 0.57f), V(0.16f, 0.3f), 0.05f), Box(p, V(0.51f, 0.32f), V(0.29f, 0.13f), 0.1f)),
                            Box(p, V(0.38f, 0.74f), V(0.3f, 0.022f), 0.01f)), Box(p, V(0.5f, 0.13f), V(0.32f, 0.04f), 0.03f));
                case "castle": return p =>
                {
                    float w = U(Box(p, V(0.5f, 0.36f), V(0.24f, 0.24f), 0.01f), Box(p, V(0.24f, 0.44f), V(0.13f, 0.32f), 0.02f),
                        Box(p, V(0.76f, 0.44f), V(0.13f, 0.32f), 0.02f)), t = 9;
                    for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++)
                        t = Mathf.Min(t, Box(p, V(0.24f + i * 0.52f + (k - 1) * 0.105f, 0.79f), V(0.035f, 0.06f), 0.01f));
                    return Sub(U(w, t, Box(p, V(0.5f, 0.64f), V(0.045f, 0.06f), 0.01f)),
                        U(Box(p, V(0.5f, 0.18f), V(0.08f, 0.13f), 0.08f), Box(p, V(0.24f, 0.5f), V(0.028f, 0.065f), 0.02f),
                            Box(p, V(0.76f, 0.5f), V(0.028f, 0.065f), 0.02f)));
                };
                case "swap":
                    return p =>
                        U(Seg(p, V(0.2f, 0.66f), V(0.66f, 0.66f), 0.055f),
                            Poly(p, new[] { V(0.86f, 0.66f), V(0.62f, 0.84f), V(0.62f, 0.48f) }) - 0.015f,
                            Seg(p, V(0.34f, 0.32f), V(0.8f, 0.32f), 0.055f),
                            Poly(p, new[] { V(0.14f, 0.32f), V(0.38f, 0.5f), V(0.38f, 0.14f) }) - 0.015f);
                case "sack":
                    return p =>
                        Sub(U(Box(p, V(0.5f, 0.36f), V(0.3f, 0.25f), 0.17f),
                            Poly(p, new[] { V(0.3f, 0.86f), V(0.7f, 0.86f), V(0.6f, 0.66f), V(0.4f, 0.66f) }) - 0.02f,
                            Box(p, V(0.5f, 0.6f), V(0.17f, 0.12f), 0.05f)),
                            U(Box(p, V(0.5f, 0.655f), V(0.2f, 0.022f), 0.01f), Oval(p, V(0.42f, 0.34f), 0.075f, 0.055f),
                                Oval(p, V(0.6f, 0.28f), 0.07f, 0.05f), Oval(p, V(0.56f, 0.43f), 0.055f, 0.04f)));
                case "plug":
                    return p => U(Box(p, V(0.5f, 0.5f), V(0.22f, 0.15f), 0.07f), Box(p, V(0.39f, 0.76f), V(0.04f, 0.13f), 0.03f),
                        Box(p, V(0.61f, 0.76f), V(0.04f, 0.13f), 0.03f),
                        Path(p, 0.045f, V(0.5f, 0.36f), V(0.5f, 0.2f), V(0.7f, 0.12f), V(0.88f, 0.14f)));
                case "mask":
                    return p =>
                        Sub(U(Oval(p, V(0.33f, 0.52f), 0.27f, 0.2f), Oval(p, V(0.67f, 0.52f), 0.27f, 0.2f),
                            Poly(p, new[] { V(0.82f, 0.6f), V(0.97f, 0.76f), V(0.95f, 0.46f) }) - 0.01f),
                            U(Oval(p, V(0.33f, 0.52f), 0.105f, 0.07f), Oval(p, V(0.65f, 0.52f), 0.105f, 0.07f)));
                case "van":
                    return p =>
                        U(Sub(U(Box(p, V(0.4f, 0.55f), V(0.32f, 0.22f), 0.06f), Box(p, V(0.73f, 0.46f), V(0.2f, 0.13f), 0.05f),
                            Poly(p, new[] { V(0.6f, 0.76f), V(0.76f, 0.74f), V(0.88f, 0.52f), V(0.6f, 0.5f) }) - 0.01f),
                            U(Poly(p, new[] { V(0.68f, 0.68f), V(0.75f, 0.67f), V(0.82f, 0.54f), V(0.68f, 0.54f) }),
                                Circle(p, V(0.27f, 0.32f), 0.135f), Circle(p, V(0.72f, 0.32f), 0.135f))),
                            Circle(p, V(0.27f, 0.31f), 0.095f), Circle(p, V(0.72f, 0.31f), 0.095f));
                // ---- HUD
                case "coin":
                    return p => U(Mathf.Max(Ring(Circle(p, V(0.5f, 0.625f), 0.145f), 0.05f), Mathf.Min(p.x - 0.5f, 0.6f - p.y)),
                        Mathf.Max(Ring(Circle(p, V(0.5f, 0.335f), 0.145f), 0.05f), Mathf.Min(0.5f - p.x, p.y - 0.36f)),
                        Seg(p, V(0.5f, 0.09f), V(0.5f, 0.87f), 0.036f));
                case "phone":
                    return p =>
                        Sub(Box(p, V(0.5f, 0.5f), V(0.22f, 0.4f), 0.07f),
                            U(Box(p, V(0.5f, 0.54f), V(0.16f, 0.25f), 0.02f), Circle(p, V(0.5f, 0.19f), 0.035f)));
                case "sun":
                    return p =>
                    {
                        float s = Circle(p, V(0.5f, 0.5f), 0.19f);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI / 4;
                            var d = V(Mathf.Cos(a), Mathf.Sin(a));
                            s = Mathf.Min(s, Seg(p, V(0.5f, 0.5f) + d * 0.3f, V(0.5f, 0.5f) + d * 0.4f, 0.042f));
                        }
                        return s;
                    };
                case "clock":
                    return p =>
                        U(Ring(Circle(p, V(0.5f, 0.5f), 0.34f), 0.06f), Path(p, 0.045f, V(0.5f, 0.72f), V(0.5f, 0.5f), V(0.64f, 0.42f)));
                case "check": return p => Path(p, 0.09f, V(0.2f, 0.5f), V(0.42f, 0.27f), V(0.8f, 0.74f));
                case "cross":
                    return p => U(Seg(p, V(0.26f, 0.26f), V(0.74f, 0.74f), 0.09f), Seg(p, V(0.26f, 0.74f), V(0.74f, 0.26f), 0.09f));
                case "bang":
                    return p => U(Poly(p, new[] { V(0.41f, 0.86f), V(0.59f, 0.86f), V(0.55f, 0.4f), V(0.45f, 0.4f) }) - 0.03f,
                        Circle(p, V(0.5f, 0.19f), 0.09f));
                case "info": return p => U(Circle(p, V(0.5f, 0.8f), 0.09f), Box(p, V(0.5f, 0.38f), V(0.08f, 0.24f), 0.05f));
                case "help":
                    return p => U(Mathf.Max(Ring(Circle(p, V(0.5f, 0.66f), 0.17f), 0.065f), Mathf.Min(0.52f - p.x, 0.66f - p.y)),
                        Path(p, 0.065f, V(0.5f, 0.49f), V(0.5f, 0.36f)), Circle(p, V(0.5f, 0.16f), 0.08f));
                case "up":
                    return p => U(Path(p, 0.075f, V(0.24f, 0.5f), V(0.5f, 0.76f), V(0.76f, 0.5f)),
                        Path(p, 0.075f, V(0.24f, 0.24f), V(0.5f, 0.5f), V(0.76f, 0.24f)));
                case "bubbles":
                    return p => U(Ring(Circle(p, V(0.38f, 0.36f), 0.21f), 0.045f), Ring(Circle(p, V(0.7f, 0.66f), 0.14f), 0.04f),
                        Ring(Circle(p, V(0.36f, 0.8f), 0.07f), 0.035f));
                case "cloud":
                    return p => U(Circle(p, V(0.34f, 0.44f), 0.17f), Circle(p, V(0.53f, 0.56f), 0.22f), Circle(p, V(0.71f, 0.45f), 0.15f),
                        Box(p, V(0.52f, 0.35f), V(0.3f, 0.075f), 0.07f));
                case "rain":
                    return p => U(U(Circle(p, V(0.34f, 0.6f), 0.16f), Circle(p, V(0.53f, 0.7f), 0.2f), Circle(p, V(0.7f, 0.61f), 0.14f)),
                        Box(p, V(0.52f, 0.52f), V(0.28f, 0.07f), 0.065f), Path(p, 0.035f, V(0.36f, 0.36f), V(0.31f, 0.2f)),
                        U(Path(p, 0.035f, V(0.54f, 0.36f), V(0.49f, 0.14f)), Path(p, 0.035f, V(0.72f, 0.36f), V(0.67f, 0.2f))));
                case "fog":
                    return p => U(Path(p, 0.045f, V(0.2f, 0.7f), V(0.72f, 0.7f)), Path(p, 0.045f, V(0.3f, 0.5f), V(0.82f, 0.5f)),
                        Path(p, 0.045f, V(0.18f, 0.3f), V(0.66f, 0.3f)));
                case "crown":
                    return p => U(Poly(p, new[] { V(0.14f, 0.7f), V(0.33f, 0.5f), V(0.5f, 0.8f), V(0.67f, 0.5f), V(0.86f, 0.7f), V(0.78f, 0.3f),
                        V(0.22f, 0.3f) }) - 0.015f, Box(p, V(0.5f, 0.2f), V(0.29f, 0.045f), 0.03f), Circle(p, V(0.14f, 0.74f), 0.055f),
                        Circle(p, V(0.5f, 0.85f), 0.055f), Circle(p, V(0.86f, 0.74f), 0.055f));
                case "skull":
                    return p => Sub(U(Circle(p, V(0.5f, 0.58f), 0.31f), Box(p, V(0.5f, 0.25f), V(0.17f, 0.13f), 0.05f)),
                        U(Circle(p, V(0.38f, 0.54f), 0.09f), Circle(p, V(0.62f, 0.54f), 0.09f),
                            Poly(p, new[] { V(0.5f, 0.45f), V(0.45f, 0.36f), V(0.55f, 0.36f) }),
                            Box(p, V(0.44f, 0.17f), V(0.014f, 0.07f), 0), Box(p, V(0.56f, 0.17f), V(0.014f, 0.07f), 0)));
                case "leaf":
                    return p =>
                    {
                        var q = Rot(p, V(0.5f, 0.5f), 45);
                        float l = Mathf.Max(Circle(q, V(0.27f, 0.55f), 0.42f), Circle(q, V(0.73f, 0.55f), 0.42f));
                        return U(Sub(l, Seg(q, V(0.5f, 0.1f), V(0.5f, 0.7f), 0.022f)), Seg(q, V(0.5f, 0.02f), V(0.5f, 0.22f), 0.03f));
                    };
                case "snail":
                    return p =>
                        U(Sub(Circle(p, V(0.58f, 0.52f), 0.26f),
                            U(Mathf.Max(Ring(Circle(p, V(0.58f, 0.52f), 0.15f), 0.022f), -(p.y - 0.4f)),
                                Circle(p, V(0.6f, 0.53f), 0.045f))), Box(p, V(0.52f, 0.2f), V(0.38f, 0.065f), 0.06f),
                            Path(p, 0.055f, V(0.18f, 0.22f), V(0.18f, 0.5f)), Path(p, 0.026f, V(0.18f, 0.5f), V(0.1f, 0.68f)),
                            Path(p, 0.026f, V(0.18f, 0.5f), V(0.27f, 0.68f)));
                case "weed": return p =>
                {
                    float w = 9;
                    foreach (var (x, h, hw,
                        ph) in new[] { (0.5f, 0.98f, 0.085f, 0f), (0.32f, 0.68f, 0.075f, 1.7f), (0.7f, 0.8f, 0.075f, 3.1f),
                            (0.17f, 0.42f, 0.06f, 0.6f), (0.86f, 0.5f, 0.06f, 2.2f) })
                    {
                        float cx = x + 0.055f * Mathf.Sin(p.y * 9f + ph) * Mathf.Clamp01(p.y * 3), k = Mathf.Clamp01(1 - p.y / h);
                        w = Mathf.Min(w, Mathf.Max((Mathf.Abs(p.x - cx) - hw * Mathf.Sqrt(k)) * 0.8f, p.y - h));
                    }
                    return w;
                };
                // ---- menus
                case "wifi":
                    return p =>
                    {
                        float r = (p - V(0.5f, 0.24f)).magnitude, m = Circle(p, V(0.5f, 0.24f), 0.085f),
                            cone = (Mathf.Abs(p.x - 0.5f) - (p.y - 0.2f)) * 0.7f;
                        for (int i = 0; i < 3; i++) m = Mathf.Min(m, Mathf.Max(Mathf.Abs(r - 0.24f - i * 0.17f) - 0.045f, cone));
                        return m;
                    };
                case "enter":
                    return p => U(Sub(Box(p, V(0.64f, 0.5f), V(0.24f, 0.38f), 0.06f), Box(p, V(0.58f, 0.5f), V(0.21f, 0.29f), 0.03f)),
                        Seg(p, V(0.08f, 0.5f), V(0.42f, 0.5f), 0.052f),
                        Poly(p, new[] { V(0.65f, 0.5f), V(0.42f, 0.67f), V(0.42f, 0.33f) }) - 0.012f);
                case "leave":
                    return p => U(Sub(Box(p, V(0.36f, 0.5f), V(0.24f, 0.38f), 0.06f), Box(p, V(0.42f, 0.5f), V(0.21f, 0.29f), 0.03f)),
                        Seg(p, V(0.4f, 0.5f), V(0.72f, 0.5f), 0.052f),
                        Poly(p, new[] { V(0.93f, 0.5f), V(0.7f, 0.67f), V(0.7f, 0.33f) }) - 0.012f);
                case "power":
                    return p =>
                        U(Mathf.Max(Ring(Circle(p, V(0.5f, 0.46f), 0.3f), 0.06f), Mathf.Min(0.17f - Mathf.Abs(p.x - 0.5f), p.y - 0.5f)),
                            Seg(p, V(0.5f, 0.52f), V(0.5f, 0.86f), 0.06f));
                case "save":
                    return p =>
                        Sub(Box(p, V(0.5f, 0.5f), V(0.36f, 0.36f), 0.06f),
                            U(Box(p, V(0.5f, 0.32f), V(0.2f, 0.12f), 0.02f), Box(p, V(0.55f, 0.76f), V(0.1f, 0.07f), 0.01f),
                                Poly(p, new[] { V(0.78f, 0.9f), V(0.9f, 0.9f), V(0.9f, 0.76f) })));
                case "trash":
                    return p =>
                        U(Sub(Poly(p, new[] { V(0.24f, 0.68f), V(0.76f, 0.68f), V(0.7f, 0.12f), V(0.3f, 0.12f) }) - 0.02f,
                            U(Box(p, V(0.41f, 0.4f), V(0.025f, 0.18f), 0.02f), Box(p, V(0.59f, 0.4f), V(0.025f, 0.18f), 0.02f))),
                            Box(p, V(0.5f, 0.78f), V(0.32f, 0.045f), 0.03f), Box(p, V(0.5f, 0.86f), V(0.11f, 0.04f), 0.02f));
                case "monitor":
                    return p => U(Sub(Box(p, V(0.5f, 0.58f), V(0.4f, 0.28f), 0.06f), Box(p, V(0.5f, 0.59f), V(0.32f, 0.2f), 0.02f)),
                        Box(p, V(0.5f, 0.24f), V(0.06f, 0.08f), 0.01f), Box(p, V(0.5f, 0.15f), V(0.2f, 0.04f), 0.03f));
                case "speaker":
                    return p =>
                        U(Box(p, V(0.24f, 0.5f), V(0.12f, 0.13f), 0.03f),
                            Poly(p, new[] { V(0.24f, 0.5f), V(0.5f, 0.82f), V(0.5f, 0.18f) }) - 0.02f,
                            Mathf.Max(Ring(Circle(p, V(0.48f, 0.5f), 0.2f), 0.035f), 0.58f - p.x),
                            Mathf.Max(Ring(Circle(p, V(0.48f, 0.5f), 0.35f), 0.035f), 0.68f - p.x));
                case "mic": return Mic;
                case "micoff":
                    return p => U(Sub(Mic(p), Seg(p, V(0.12f, 0.9f), V(0.88f, 0.1f), 0.13f)),
                        Seg(p, V(0.14f, 0.88f), V(0.86f, 0.12f), 0.05f));
                case "pad":
                    return p =>
                        Sub(U(Box(p, V(0.5f, 0.56f), V(0.36f, 0.17f), 0.15f),
                            Oval(Rot(p, V(0.22f, 0.4f), -18), V(0.22f, 0.4f), 0.13f, 0.22f),
                            Oval(Rot(p, V(0.78f, 0.4f), 18), V(0.78f, 0.4f), 0.13f, 0.22f)),
                            U(Box(p, V(0.3f, 0.56f), V(0.09f, 0.028f), 0.01f), Box(p, V(0.3f, 0.56f), V(0.028f, 0.09f), 0.01f),
                                Circle(p, V(0.7f, 0.63f), 0.035f), Circle(p, V(0.7f, 0.49f), 0.035f), Circle(p, V(0.63f, 0.56f), 0.035f),
                                Circle(p, V(0.77f, 0.56f), 0.035f)));
                case "user": return p => U(Circle(p, V(0.5f, 0.68f), 0.17f), Mathf.Max(Circle(p, V(0.5f, 0.16f), 0.33f), 0.1f - p.y));
                case "heart":
                    return p =>
                    {
                        var q = V(Mathf.Abs(p.x - 0.5f), p.y);
                        return U(Circle(q, V(0.17f, 0.63f), 0.2f),
                            Poly(q, new[] { V(-0.01f, 0.7f), V(0.33f, 0.52f), V(0f, 0.14f), V(-0.01f, 0.14f) }));
                    };
                case "plus": return p => U(Box(p, V(0.5f, 0.5f), V(0.33f, 0.085f), 0.05f), Box(p, V(0.5f, 0.5f), V(0.085f, 0.33f), 0.05f));
                case "left": return p => Poly(p, new[] { V(0.24f, 0.5f), V(0.66f, 0.78f), V(0.66f, 0.22f) }) - 0.05f;
                case "right": return p => Poly(p, new[] { V(0.76f, 0.5f), V(0.34f, 0.78f), V(0.34f, 0.22f) }) - 0.05f;
                case "box":
                    return p => Sub(Box(p, V(0.5f, 0.46f), V(0.36f, 0.32f), 0.05f),
                        U(Box(p, V(0.5f, 0.6f), V(0.4f, 0.02f), 0), Box(p, V(0.5f, 0.68f), V(0.07f, 0.12f), 0.01f)));
                case "tank":
                    return p =>
                        Sub(Box(p, V(0.5f, 0.46f), V(0.4f, 0.32f), 0.05f),
                            Sub(Box(p, V(0.5f, 0.44f), V(0.33f, 0.24f), 0.03f),
                                U(FishAt(p, V(0.5f, 0.46f), 0.42f), Box(p, V(0.5f, 0.25f), V(0.3f, 0.03f), 0.02f))));
                case "lizard":
                    return p => U(Circle(p, V(0.655f, 0.815f), 0.095f), Path(p, 0.08f, V(0.62f, 0.75f), V(0.53f, 0.6f), V(0.475f, 0.44f)),
                        Path(p, 0.05f, V(0.475f, 0.44f), V(0.46f, 0.28f), V(0.54f, 0.17f)),
                        Path(p, 0.032f, V(0.54f, 0.17f), V(0.68f, 0.12f), V(0.8f, 0.18f)),
                        Path(p, 0.038f, V(0.6f, 0.66f), V(0.77f, 0.6f), V(0.86f, 0.7f)),
                        Path(p, 0.038f, V(0.55f, 0.68f), V(0.4f, 0.76f), V(0.4f, 0.9f)),
                        Path(p, 0.038f, V(0.5f, 0.45f), V(0.68f, 0.41f), V(0.72f, 0.29f)),
                        Path(p, 0.038f, V(0.46f, 0.47f), V(0.29f, 0.46f), V(0.21f, 0.35f)));
                case "vet": // (the vet's case: a handle, a cross cut out)
                    return p =>
                        Sub(U(Box(p, V(0.5f, 0.42f), V(0.36f, 0.26f), 0.08f), Sub(Box(p, V(0.5f, 0.72f), V(0.17f, 0.11f), 0.06f),
                            Box(p, V(0.5f, 0.71f), V(0.1f, 0.06f), 0.03f))),
                            U(Box(p, V(0.5f, 0.42f), V(0.17f, 0.055f), 0.015f), Box(p, V(0.5f, 0.42f), V(0.055f, 0.17f), 0.015f)));
                case "thermo":
                    return p =>
                        U(Sub(U(Box(p, V(0.42f, 0.6f), V(0.115f, 0.3f), 0.115f), Circle(p, V(0.42f, 0.26f), 0.19f)),
                            Box(p, V(0.42f, 0.7f), V(0.045f, 0.14f), 0.045f)), Box(p, V(0.68f, 0.8f), V(0.08f, 0.028f), 0.02f),
                            Box(p, V(0.66f, 0.64f), V(0.06f, 0.028f), 0.02f), Box(p, V(0.68f, 0.48f), V(0.08f, 0.028f), 0.02f));
                case "wrench":
                    return p =>
                    {
                        var q = Rot(p, V(0.5f, 0.5f), -45);
                        return U(Box(q, V(0.5f, 0.42f), V(0.07f, 0.32f), 0.06f),
                            Sub(Circle(q, V(0.5f, 0.76f), 0.18f), Box(q, V(0.5f, 0.88f), V(0.07f, 0.14f), 0.02f)));
                    };
                case "food":
                    return p => Sub(U(Box(p, V(0.5f, 0.4f), V(0.24f, 0.28f), 0.05f), Box(p, V(0.5f, 0.76f), V(0.27f, 0.07f), 0.03f)),
                        FishAt(p, V(0.51f, 0.4f), 0.44f));
                case "light":
                    return p =>
                    {
                        float s = U(Mathf.Max(Circle(p, V(0.5f, 0.6f), 0.25f), 0.42f - p.y), Box(p, V(0.5f, 0.4f), V(0.13f, 0.08f), 0.02f),
                            Box(p, V(0.5f, 0.25f), V(0.12f, 0.03f), 0.02f), Box(p, V(0.5f, 0.16f), V(0.08f, 0.03f), 0.02f));
                        return s;
                    };
                case "frame": // (a picture of a fish on a nail)
                    return p => U(Sub(Box(p, V(0.5f, 0.43f), V(0.37f, 0.29f), 0.03f), Box(p, V(0.5f, 0.43f), V(0.29f, 0.21f), 0.015f)),
                        FishAt(p, V(0.51f, 0.43f), 0.4f), Path(p, 0.028f, V(0.3f, 0.72f), V(0.5f, 0.87f), V(0.7f, 0.72f)));
                case "wall":
                    return p =>
                    {
                        float w = Box(p, V(0.5f, 0.5f), V(0.37f, 0.33f), 0.04f),
                            g = U(Box(p, V(0.5f, 0.61f), V(0.4f, 0.02f), 0), Box(p, V(0.5f, 0.39f), V(0.4f, 0.02f), 0),
                                Box(p, V(0.5f, 0.72f), V(0.02f, 0.1f), 0), Box(p, V(0.32f, 0.5f), V(0.02f, 0.1f), 0),
                                Box(p, V(0.68f, 0.5f), V(0.02f, 0.1f), 0), Box(p, V(0.5f, 0.28f), V(0.02f, 0.1f), 0));
                        return Sub(w, g);
                    };
                case "shelf":
                    return p => U(Box(p, V(0.5f, 0.78f), V(0.38f, 0.035f), 0.02f), Box(p, V(0.5f, 0.42f), V(0.38f, 0.035f), 0.02f),
                        Box(p, V(0.14f, 0.48f), V(0.03f, 0.38f), 0.02f), Box(p, V(0.86f, 0.48f), V(0.03f, 0.38f), 0.02f),
                        Box(p, V(0.33f, 0.56f), V(0.08f, 0.09f), 0.02f), Box(p, V(0.6f, 0.54f), V(0.11f, 0.07f), 0.02f),
                        Box(p, V(0.5f, 0.14f), V(0.38f, 0.035f), 0.02f), Box(p, V(0.42f, 0.26f), V(0.13f, 0.08f), 0.02f));
            }
            return null;
        }

        /// <summary>The glyph for a job task.</summary>
        public static string TaskGlyph(Task t)
        {
            switch (t)
            {
                case Task.Catch: return "net";
                case Task.Drain: return "drain";
                case Task.GlassIn: return "brush";
                case Task.GlassOut: return "sponge";
                case Task.Gravel: return "gravel";
                case Task.Decor: return "coral";
                case Task.Equip: return "cog";
                case Task.Refill: return "refill";
                case Task.Return: return "return";
                case Task.Junk: return "boot";
                case Task.Rearrange: return "castle";
                case Task.GravelSwap: return "swap";
                case Task.Pour: return "sack";
                case Task.Install: return "plug";
                case Task.Stock: return "stock";
                case Task.Poach: return "net";
                case Task.Heist: return "mask";
                case Task.Getaway: return "van";
                case Task.Climate: return "thermo";
                case Task.Treat: return "vet";
                case Task.WaterChange: return "drop";
            }
            return "check";
        }

        /// <summary>For looking at the art without starting the game: gets the pixels instead of a sprite being made.</summary>
        public static Action<string, int, int, Color[]> Dump;

        /// <summary>Paints a coloured sprite: `f(p)` with p.y 0..1 and p.x 0..w/h.</summary>
        public static Sprite Paint(string key, int w, int h, Func<Vector2, Color> f)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(new Vector2((x + 0.5f) / h, (y + 0.5f) / h));
            if (Dump != null) { Dump(key, w, h, px); return null; }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear };
            t.SetPixels(px);
            t.Apply(true);
            Tick(sw);
            return cache[key] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }

        /// <summary>An inked part: outline of width `ink` outside-in, the fill inside it. Laid over what is there.</summary>
        static Color Part(Color under, float d, Color fill, float ink, float px)
        {
            var c = Lay(under, Skin.Edge, Mathf.Clamp01(0.5f - d * px));
            return Lay(c, fill, Mathf.Clamp01(0.5f - (d + ink) * px));
        }

        static Color Lay(Color a, Color b, float k)
        {
            k *= b.a;
            float o = k + a.a * (1 - k);
            if (o <= 0.0001f) return Color.clear;
            var c = (b * k + a * (a.a * (1 - k))) / o;
            c.a = o;
            return c;
        }

        /// <summary>A computer mouse with the button in question lit: mouse, mouseL, mouseR, mouseW (the wheel).</summary>
        public static Sprite MouseIcon(string k) => Paint(k, 96, 96, p =>
        {
            const float P = 96;
            float body = Box(p, V(0.5f, 0.5f), V(0.3f, 0.45f), 0.28f);
            var c = Part(Color.clear, body, Color.Lerp(Skin.H("d9cfba"), Skin.H("fffdf6"), p.y), 0.055f, P);
            float seam = U(Box(p, V(0.5f, 0.56f), V(0.3f, 0.018f), 0), Box(p, V(0.5f, 0.75f), V(0.018f, 0.2f), 0));
            bool top = p.y > 0.56f;
            var lit = Skin.H("ff5a5f");
            float inside = Mathf.Clamp01(0.5f - (body + 0.055f) * P);
            if (k == "mouseL" && top && p.x < 0.5f || k == "mouseR" && top && p.x > 0.5f) c = Lay(c, lit, inside);
            c = Lay(c, Skin.Edge, Mathf.Min(inside, Mathf.Clamp01(0.5f - seam * P)));
            return Part(c, Box(p, V(0.5f, 0.73f), V(0.085f, 0.13f), 0.08f), k == "mouseW" ? lit : Skin.H("8d97b5"), 0.04f, P);
        });

        /// <summary>The house goldfish, goofy and in colour, looking left.</summary>
        public static Sprite Goldfish => Paint("goldfish", 360, 256, p =>
        {
            const float P = 256, I = 0.022f;
            var c = Color.clear;
            Color or = Skin.H("ff8a2a"), hi = Skin.H("ffc04a"), fin = Skin.H("ff6a3a");
            // tail (two lobes), dorsal and belly fins, then the body over them
            var ta = Rot(p, V(1.13f, 0.65f), 46);
            var tb = Rot(p, V(1.12f, 0.37f), -42);
            float tail = U(Oval(ta, V(1.13f, 0.65f), 0.215f, 0.12f), Oval(tb, V(1.12f, 0.37f), 0.2f, 0.11f));
            c = Part(c, tail, Color.Lerp(hi, fin, Mathf.Clamp01((p.x - 0.9f) * 3f)), I, P);
            float ray = Mathf.Min(Seg(p, V(1.02f, 0.54f), V(1.21f, 0.735f), 0.006f), Seg(p, V(1.02f, 0.47f), V(1.2f, 0.3f), 0.006f));
            c = Lay(c, A(Skin.Edge, 0.5f), Mathf.Clamp01(0.5f - ray * P));
            float dorsal = Poly(p, new[] { V(0.42f, 0.72f), V(0.56f, 0.95f), V(0.78f, 0.9f), V(0.86f, 0.66f) }) - 0.03f;
            c = Part(c, dorsal, Color.Lerp(or, fin, Mathf.Clamp01((p.y - 0.75f) * 5f)), I, P);
            float belly = Poly(p, new[] { V(0.6f, 0.26f), V(0.74f, 0.1f), V(0.84f, 0.3f) }) - 0.03f;
            c = Part(c, belly, fin, I, P);
            float body = Oval(p, V(0.55f, 0.5f), 0.47f, 0.335f);
            var bc = Color.Lerp(Skin.H("fff0cc"), or, Mathf.SmoothStep(0, 1, Mathf.Clamp01((p.y - 0.2f) * 3.4f)));
            bc = Color.Lerp(bc, hi, Mathf.Clamp01((p.y - 0.6f) * 3f));
            c = Part(c, body, bc, I, P);
            // scales, a cheek, the side fin
            float sc = 9;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
            {
                var o = V(0.68f + i * 0.095f, 0.57f - j * 0.12f + (i % 2) * 0.05f);
                sc = Mathf.Min(sc, Mathf.Max(Ring(Circle(p, o, 0.045f), 0.006f), o.x - p.x));
            }
            c = Lay(c, A(Skin.H("c4501a"), 0.75f), Mathf.Clamp01(0.5f - sc * P));
            c = Lay(c, A(Skin.H("ff5a6a"), 0.55f), Mathf.Clamp01(0.5f - Oval(p, V(0.33f, 0.4f), 0.055f, 0.038f) * P));
            c = Part(c, Oval(Rot(p, V(0.63f, 0.38f), 24), V(0.63f, 0.38f), 0.105f, 0.062f), fin, I * 0.85f, P);
            // a daft open mouth, two eyes that don't agree with each other
            c = Part(c, Oval(p, V(0.11f, 0.43f), 0.06f, 0.075f), Skin.H("ffb25a"), I * 0.8f, P);
            c = Part(c, Oval(p, V(0.098f, 0.43f), 0.028f, 0.04f), Skin.H("7a1f2a"), 0.004f, P);
            c = Part(c, Circle(p, V(0.42f, 0.7f), 0.1f), Color.white, I * 0.85f, P);
            c = Lay(c, Skin.Edge, Mathf.Clamp01(0.5f - Circle(p, V(0.4f, 0.73f), 0.045f) * P));
            c = Part(c, Circle(p, V(0.25f, 0.63f), 0.135f), Color.white, I * 0.85f, P);
            c = Lay(c, Skin.Edge, Mathf.Clamp01(0.5f - Circle(p, V(0.215f, 0.6f), 0.062f) * P));
            c = Lay(c, Color.white, Mathf.Clamp01(0.5f - Circle(p, V(0.195f, 0.625f), 0.02f) * P));
            c = Lay(c, new Color(1, 1, 1, 0.55f),
                Mathf.Clamp01(0.5f - Oval(Rot(p, V(0.66f, 0.71f), -14), V(0.66f, 0.71f), 0.1f, 0.026f) * P));
            return c;
        });

        static Color A(Color c, float a) { c.a = a; return c; }
    }
}

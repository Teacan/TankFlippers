using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TF
{
    /// <summary>Paintings, posters and rugs: cut from one sheet (Resources/Art/Pictures, drawn by Tools/art), each with a frame of real
    /// mouldings. Picture and frame share the sheet's material: the frame's colours are vertex colours on a white spot of it.</summary>
    public static class PictureArt
    {
        struct Cell { public Rect uv; public float w, h; }
        static Dictionary<string, Cell> cells;
        static Texture2D sheet;
        static Vector2 white;

        static void Load()
        {
            if (cells != null && sheet != null) return;
            cells = new Dictionary<string, Cell>();
            sheet = Resources.Load<Texture2D>("Art/Pictures");
            var lines = Resources.Load<TextAsset>("Art/pictures").text.Split('\n');
            var size = lines[0].Split(' ');
            float W = F(size[0]), H = F(size[1]);
            white = new Vector2(0.5f, 24f / H);
            for (int i = 1; i < lines.Length; i++)
            {
                var a = lines[i].Trim().Split(' ');
                if (a.Length < 5) continue;
                float x = F(a[1]), y = F(a[2]), w = F(a[3]), h = F(a[4]);
                cells[a[0]] = new Cell { uv = Rect.MinMaxRect(x / W, 1f - (y + h) / H, (x + w) / W, 1f - y / H), w = w, h = h };
            }
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public static Material Mat
        {
            get
            {
                Load();
                return Mats.Toon(Color.white, sheet, false, 0.06f, 0f, "pictures");
            }
        }

        /// <summary>The picture's name on the sheet.</summary>
        static string Key(PM m) => (RoomItems.IsRug(m) ? "rug" : "") + m.ToString().Substring(2).ToLowerInvariant();

        /// <summary>A picture in its frame: origin in the middle of its back, facing +Z. A rug: lying, its middle at the origin.</summary>
        public static Mesh Build(PM m)
        {
            var mb = new MB();
            if (RoomItems.IsRug(m)) Rug(mb, Key(m), RugWidth(m));
            else
            {
                var r = RoomItems.Get(m);
                Picture(mb, Key(m), r.h, r.frame);
            }
            return Done(mb, m.ToString());
        }

        static float RugWidth(PM m) => m == PM.R_Persian ? 2.7f : m == PM.R_Koi ? 1.9f : m == PM.R_Wave ? 2.3f : m == PM.R_Stripe ? 1.9f : 1.15f;

        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Any picture, any size, any frame (h = the picture's own height in metres).</summary>
        public static Mesh Picture(string name, float h, Frame f)
        {
            string k = name + "_" + h.ToString("0.###", CultureInfo.InvariantCulture) + "_" + f;
            if (cache.TryGetValue(k, out var m) && m != null) return m;
            var mb = new MB();
            Picture(mb, name, h, f);
            return cache[k] = Done(mb, k);
        }

        /// <summary>A rug of any width.</summary>
        public static Mesh Rug(string name, float width)
        {
            string k = name + "_" + width.ToString("0.###", CultureInfo.InvariantCulture);
            if (cache.TryGetValue(k, out var m) && m != null) return m;
            var mb = new MB();
            Rug(mb, name, width);
            return cache[k] = Done(mb, k);
        }

        /// <summary>A rug on its way to the shop: rolled up, with a string round it.</summary>
        public static Mesh Roll(PM m)
        {
            string k = "roll_" + m;
            if (cache.TryGetValue(k, out var old) && old != null) return old;
            Load();
            var u = cells[Key(m)].uv;
            var mb = new MB();
            const int N = 22;
            const float L = 0.29f, r = 0.075f;
            var white32 = new Color32(255, 255, 255, 255);
            int st = mb.V.Count;
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var n = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
                float v = Mathf.Lerp(u.yMin, u.yMin + u.height * 0.4f, i / (float)N);
                mb.Vert(n * r + new Vector3(-L, r, 0), n, new Vector2(u.xMin, v), white32);
                mb.Vert(n * r + new Vector3(L, r, 0), n, new Vector2(u.xMax, v), white32);
            }
            for (int i = 0; i < N; i++)
            {
                int a = st + i * 2;
                mb.Tri(a, a + 3, a + 1);
                mb.Tri(a, a + 2, a + 3);
            }
            st = mb.V.Count;
            // the ends show the winding, and two strings hold it together
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++)
                    mb.Disc(new Vector3(s * (L - 0.004f + i * 0.0012f), r, 0), r * (1f - i * 0.24f), 18, Vector3.right * s,
                        C(i % 2 == 0 ? "e8dcc0" : "8a6a4a"));
                mb.Push(new Vector3(s * L * 0.55f, r, 0), Quaternion.Euler(0, 0, 90));
                mb.Torus(Vector3.zero, r + 0.002f, 0.004f, 20, 5, C("d8b26a"));
                mb.Pop();
            }
            White(mb, st);
            return cache[k] = Done(mb, k);
        }

        /// <summary>Width by height of a picture this high (without its frame).</summary>
        public static Vector2 Size(string name, float h)
        {
            Load();
            return cells.TryGetValue(name, out var c) ? new Vector2(h * c.w / c.h, h) : new Vector2(h, h);
        }

        static Mesh Done(MB mb, string name)
        {
            mb.keepFlush = true;
            return mb.ToMesh(name);
        }

        // ------------------------------------------------------------------ the pieces
        static Color32 C(string h) => Mats.C32(h);

        /// <summary>From here on every corner that isn't part of the picture sits on the sheet's white spot.</summary>
        static void White(MB mb, int from) { for (int i = from; i < mb.UV.Count; i++) mb.UV[i] = white; }

        static void Picture(MB mb, string name, float h, Frame f)
        {
            Load();
            if (!cells.TryGetValue(name, out var c))
            {
                Debug.LogError("[TF] no picture " + name);
                return;
            }
            float w = h * c.w / c.h, z;
            int st = mb.V.Count;
            switch (f)
            {
                case Frame.Gilt: z = Gilt(mb, w, h); break;
                case Frame.Wood:
                    z = 0.016f;
                    Mould(mb, w, h, new[] { P(-0.004f, z), P(0.006f, 0.022f), P(0.010f, 0.034f), P(0.030f, 0.040f), P(0.048f, 0.030f),
                        P(0.052f, 0f) },
                        new[] { C("d8b070"), C("7a4c2a"), C("8f5c34"), C("7a4c2a"), C("5c3820") });
                    break;
                case Frame.Black:
                    z = 0.014f;
                    Mat_(mb, w, h, Mathf.Min(w, h) * 0.09f, C("f6f3ea"), z);
                    w += Mathf.Min(w, h) * 0.18f;
                    Mould(mb, w, h + Mathf.Min(c.w / c.h, 1f) * h * 0.18f, new[] { P(-0.002f, z), P(0f, 0.030f), P(0.020f, 0.030f),
                        P(0.022f, 0f) },
                        new[] { C("26262c"), C("34343c"), C("1c1c22") });
                    w = h * c.w / c.h;
                    break;
                case Frame.White:
                    z = 0.022f;
                    Mould(mb, w, h, new[] { P(-0.001f, z), P(0.008f, 0.020f), P(0.008f, 0.036f), P(0.026f, 0.036f), P(0.028f, 0f) },
                        new[] { C("8a8a88"), C("d8d4c8"), C("f6f3ea"), C("e2ded2") });
                    break;
                case Frame.Poster:
                    // printed paper in a thin rail at the top and the bottom, on a string
                    z = 0.006f;
                    mb.Box(new Vector3(0, 0, z * 0.5f), new Vector3(w + 0.036f, h + 0.036f, z), C("faf8f0"));
                    foreach (int s in new[] { -1, 1 })
                        mb.RoundBox(new Vector3(0, s * (h * 0.5f + 0.020f), 0.010f), new Vector3(w + 0.07f, 0.026f, 0.020f), 0.007f,
                            C("4a3424"), 1);
                    mb.Tube(new List<Vector3> { new Vector3(-w * 0.36f, h * 0.5f + 0.03f, 0.008f),
                        new Vector3(0, h * 0.5f + 0.105f, 0.006f),
                        new Vector3(w * 0.36f, h * 0.5f + 0.03f, 0.008f) }, new List<float> { 0.0035f, 0.0035f, 0.0035f }, 5, C("3a3a40"));
                    mb.Sphere(new Vector3(0, h * 0.5f + 0.105f, 0.008f), 0.011f, C("c8ccd4"), 5, 8);
                    break;
                case Frame.Enamel:
                    z = 0.016f;
                    mb.RoundBox(new Vector3(0, 0, 0.007f), new Vector3(w + 0.014f, h + 0.014f, 0.014f), 0.005f, C("23405a"), 1);
                    foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
                        mb.Sphere(new Vector3(sx * (w * 0.5f - 0.022f), sy * (h * 0.5f - 0.022f), z), new Vector3(0.010f, 0.010f, 0.006f),
                            C("c0c4cc"), 5, 8);
                    break;
                default:
                    // paper on the wall: four pins, or strips of tape
                    z = 0.004f;
                    mb.Box(new Vector3(0, 0, z * 0.5f), new Vector3(w + 0.004f, h + 0.004f, z), C("f2ede0"));
                    foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
                    {
                        var at = new Vector3(sx * (w * 0.5f - 0.02f), sy * (h * 0.5f - 0.02f), z);
                        if (f == Frame.Bare) mb.Sphere(at + Vector3.forward * 0.006f, 0.011f, C(sx * sy > 0 ? "d8404c" : "2f8fb0"), 5, 8);
                        else
                        {
                            mb.Push(at + Vector3.forward * 0.001f, Quaternion.Euler(0, 0, 45f * sx * sy));
                            mb.Box(Vector3.zero, new Vector3(0.026f, 0.10f, 0.002f), C("e8dfae"));
                            mb.Pop();
                        }
                    }
                    break;
            }
            White(mb, st);
            // the picture faces +Z, so u runs to -x
            Face(mb, w * 0.5f, h * 0.5f, z + 0.0012f, c.uv);
        }

        static void Face(MB mb, float hw, float hh, float z, Rect u)
        {
            var white32 = new Color32(255, 255, 255, 255);
            int a = mb.Vert(new Vector3(hw, -hh, z), Vector3.forward, new Vector2(u.xMin, u.yMin), white32);
            mb.Vert(new Vector3(-hw, -hh, z), Vector3.forward, new Vector2(u.xMax, u.yMin), white32);
            mb.Vert(new Vector3(-hw, hh, z), Vector3.forward, new Vector2(u.xMax, u.yMax), white32);
            mb.Vert(new Vector3(hw, hh, z), Vector3.forward, new Vector2(u.xMin, u.yMax), white32);
            mb.Tri(a, a + 2, a + 1);
            mb.Tri(a, a + 3, a + 2);
        }

        static Vector2 P(float o, float z) => new Vector2(o, z);

        /// <summary>A moulding with mitred corners round a w by h picture: `pr` = its section from the picture outwards (how far out, how
        /// far
        /// from the wall), one colour per face.</summary>
        static void Mould(MB mb, float w, float h, Vector2[] pr, Color32[] col)
        {
            Vector3 At(int corner, Vector2 p)
            {
                float x = w * 0.5f + p.x, y = h * 0.5f + p.x;
                return new Vector3(corner == 0 || corner == 3 ? x : -x, corner < 2 ? y : -y, p.y);
            }
            for (int s = 0; s < 4; s++)
                for (int i = 0; i + 1 < pr.Length; i++)
                {
                    Vector3 a = At(s, pr[i]), b = At((s + 1) % 4, pr[i]), c = At((s + 1) % 4, pr[i + 1]), d = At(s, pr[i + 1]);
                    // (light from above: the lower inner edge is bright, the upper one lies in its own shadow)
                    var k = Mats.Shade(col[i], s == 0 ? 0.93f : s == 2 ? 1.05f : 1f);
                    var n = Vector3.Cross(b - a, d - a);
                    var mid = (a + c) * 0.5f;
                    var inner = Vector3.Scale(mid, new Vector3(1, 1, 0));
                    bool outward = Vector3.Dot(n, Vector3.forward * 0.6f + (pr[i + 1].y >= pr[i].y ? -inner.normalized : inner.normalized)) > 0;
                    if (outward) mb.QuadFace(a, b, c, d, k);
                    else mb.QuadFace(d, c, b, a, k);
                }
        }

        /// <summary>The card between picture and frame.</summary>
        static void Mat_(MB mb, float w, float h, float m, Color32 col, float z)
        {
            float W = w + m * 2, H = h + m * 2;
            mb.Box(new Vector3(0, 0, z * 0.5f), new Vector3(W, H, z), col);
        }

        /// <summary>The gilded frame: a wide hollow between two beads, a shell in the middle of each side, leaves at the corners.</summary>
        static float Gilt(MB mb, float w, float h)
        {
            const float z = 0.024f;
            float k = Mathf.Clamp(Mathf.Max(w, h), 0.6f, 1.6f);
            Vector2 Q(float o, float d) => new Vector2(o * k, d);
            Color32 g0 = C("f0c860"), g1 = C("c8942e"), g2 = C("a87422"), g3 = C("e0b044"), red = C("7a3a22");
            mb.Box(new Vector3(0, 0, z * 0.5f - 0.004f), new Vector3(w + 0.02f, h + 0.02f, z - 0.008f), g2);
            Mould(mb, w, h, new[] { P(-0.004f, z), Q(0.010f, 0.032f), Q(0.016f, 0.028f), Q(0.034f, 0.034f), Q(0.052f, 0.056f),
                Q(0.066f, 0.060f),
                Q(0.078f, 0.050f), Q(0.086f, 0.030f), Q(0.088f, 0f) }, new[] { g0, red, g1, g3, g0, g1, g2, g2 });
            float hw = w * 0.5f + 0.045f * k, hh = h * 0.5f + 0.045f * k;
            void Leaf(Vector3 at, float turn, float L, float W, Color32 c)
            {
                mb.Push(at, Quaternion.Euler(0, 0, turn), new Vector3(W, L, 0.016f));
                mb.Sphere(new Vector3(0, 0.85f, 0), 1f, c, 6, 10);
                mb.Pop();
            }
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
            {
                var at = new Vector3(sx * (hw + 0.012f * k), sy * (hh + 0.012f * k), 0.052f);
                float turn = sx > 0 ? sy > 0 ? 135f : 45f : sy > 0 ? -135f : -45f; // towards the picture's middle... and along both sides
                Leaf(at, turn - 45f, 0.052f * k, 0.021f * k, g3);
                Leaf(at, turn + 45f, 0.052f * k, 0.021f * k, g3);
                Leaf(at, turn + 180f, 0.018f * k, 0.026f * k, g1);
                mb.Sphere(at + Vector3.forward * 0.010f, new Vector3(0.024f * k, 0.024f * k, 0.018f), g0, 7, 12);
            }
            for (int s = 0; s < 4; s++)
            {
                var at = s == 0 ? new Vector3(0, hh, 0.054f) : s == 1 ? new Vector3(0, -hh, 0.054f) : s == 2 ? new Vector3(hw, 0, 0.054f)
                    : new Vector3(-hw, 0, 0.054f);
                float turn = s == 0 ? 0f : s == 1 ? 180f : s == 2 ? -90f : 90f, size = s == 0 ? 1.35f : 0.9f;
                for (int i = -2; i <= 2; i++) Leaf(at, turn + i * 34f, 0.026f * k * size, 0.0095f * k * size, i % 2 == 0 ? g0 : g1);
                mb.Sphere(at + Vector3.forward * 0.006f, new Vector3(0.014f, 0.014f, 0.014f) * (k * size), g3, 6, 10);
            }
            return z;
        }

        static void Rug(MB mb, string name, float width)
        {
            Load();
            if (!cells.TryGetValue(name, out var c)) return;
            const float t = 0.011f;
            int st = mb.V.Count;
            var u = c.uv;
            var white32 = new Color32(255, 255, 255, 255);
            if (name == "rugkoi")
            {
                float r = width * 0.5f;
                mb.Cylinder(Vector3.zero, t, r, r - 0.006f, 48, C("123c48"));
                White(mb, st);
                int c0 = mb.Vert(new Vector3(0, t + 0.0006f, 0), Vector3.up, u.center, white32);
                for (int i = 0; i <= 48; i++)
                {
                    float a = i / 48f * Mathf.PI * 2f, x = Mathf.Cos(a), y = Mathf.Sin(a);
                    mb.Vert(new Vector3(x * (r - 0.004f), t + 0.0006f, y * (r - 0.004f)), Vector3.up,
                        new Vector2(u.center.x - x * u.width * 0.485f, u.center.y - y * u.height * 0.485f), white32);
                }
                for (int i = 0; i < 48; i++) mb.Tri(c0, c0 + 2 + i, c0 + 1 + i);
                return;
            }
            float w = width, d = width * c.h / c.w, hx = w * 0.5f, hz = d * 0.5f;
            mb.Box(new Vector3(0, t * 0.5f, 0), new Vector3(w, t, d), C(name == "rugmat" ? "6a4c28" : name == "rugpersian" ? "17233e" : "3a4a58"));
            if (name == "rugpersian" || name == "rugstripe")
            {
                int n = Mathf.RoundToInt(d / 0.035f);
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < n; i++)
                    {
                        float z0 = -hz + d * (i + 0.18f) / n, z1 = -hz + d * (i + 0.82f) / n,
                            zm = (z0 + z1) * 0.5f + ((i * 7) % 5 - 2) * 0.003f;
                        Vector3 a = new Vector3(s * hx, 0.006f, z0), b = new Vector3(s * hx, 0.006f, z1),
                            e = new Vector3(s * (hx + 0.055f), 0.004f, zm);
                        int v = mb.Vert(a, Vector3.up, white, C("efe2c4"));
                        mb.Vert(b, Vector3.up, white, C("efe2c4"));
                        mb.Vert(e, Vector3.up, white, C("d8c8a0"));
                        if (s > 0) mb.Tri(v, v + 1, v + 2);
                        else mb.Tri(v, v + 2, v + 1);
                    }
            }
            White(mb, st);
            float y1 = t + 0.0006f;
            // (read from the door: the top of the picture lies towards -z)
            int q = mb.Vert(new Vector3(hx, y1, hz), Vector3.up, new Vector2(u.xMin, u.yMin), white32);
            mb.Vert(new Vector3(-hx, y1, hz), Vector3.up, new Vector2(u.xMax, u.yMin), white32);
            mb.Vert(new Vector3(-hx, y1, -hz), Vector3.up, new Vector2(u.xMax, u.yMax), white32);
            mb.Vert(new Vector3(hx, y1, -hz), Vector3.up, new Vector2(u.xMin, u.yMax), white32);
            mb.Tri(q, q + 2, q + 1);
            mb.Tri(q, q + 3, q + 2);
        }
    }
}

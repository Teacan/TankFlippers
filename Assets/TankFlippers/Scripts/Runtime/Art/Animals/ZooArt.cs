using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The animals of Wildwood Zoo, all code-built: lofted bodies with painted coats (stripes, patches), and a head, legs,
    /// tail, ears, trunk or jaw of their own so ZooView can move them. Nose towards +z, feet at y = 0, metres.
    /// Meshes are built once and shared by every animal of a kind.</summary>
    public static partial class ZooArt
    {
        public enum Kind
        {
            Elephant, Giraffe, Zebra, Lion, Lioness, Panda, PandaSit, Hippo, Flamingo, Penguin, Monkey, Meerkat, Tortoise, Macaw,
            Rhino, Tiger, Bear, Capybara, Goat, Sheep, Llama, RedPanda, Kangaroo, KangarooMum, Ostrich, Peacock, Peahen, Duck, SeaLion
        }

        /// <summary>One animal's moving parts (null where it has none).</summary>
        public class Rig
        {
            public Kind kind;
            public Transform tf, body, head, tail, jaw, earL, earR, armL, armR;
            public Transform[] legs, trunk;
            public float legLen = 0.5f, length = 1f, height = 1f;
            public int coat;
            /// <summary>The skeleton of the ones made in Blender (else null).</summary>
            public Bones bl;
        }

        static Color32 C(string h) => Mats.C32(h);
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static Transform Part(Transform parent, string key, Vector3 pivot, System.Action<MB> build, Material mat = null)
        {
            if (!cache.TryGetValue(key, out var m) || m == null)
            {
                var mb = new MB();
                build(mb);
                m = mb.ToMesh("zoo_" + key);
                cache[key] = m;
            }
            var t = Mats.MakeObj(key, m, mat != null ? mat : Mats.Vertex, parent).transform;
            t.localPosition = pivot;
            return t;
        }

        static readonly Dictionary<string, Texture2D> coats = new Dictionary<string, Texture2D>();

        /// <summary>A painted coat for a lofted body (x = round it, y = along it, see <see cref="Loft"/>).</summary>
        static Material Coat(string key, System.Func<float, float, Color> f)
        {
            if (!coats.TryGetValue(key, out var t) || t == null)
            {
                const int S = 256;
                t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "coat_" + key, wrapModeU = TextureWrapMode.Repeat,
                    wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                var px = new Color[S * S];
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) px[y * S + x] = f((y + 0.5f) / S, (x + 0.5f) / S);
                t.SetPixels(px);
                t.Apply(true, true);
                coats[key] = t;
            }
            return Mats.Toon(Color.white, t, false, 0.28f, 0.06f, "coat");
        }

        static readonly Color32 W0 = new Color32(255, 255, 255, 255);

        // ------------------------------------------------------------------ building blocks
        static float Cat(float a, float b, float c, float d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        /// <summary>A smooth body through rings: `p` = ring centres (in the YZ plane), `r` = half width / half height. The colour is asked
        /// per facet: u 0..1 along the body, v 0..1 round it (0 = the +x side, 0.25 = the back, 0.75 = the belly for a body along
        /// +z).</summary>
        public static void Loft(MB mb, Vector3[] p, Vector2[] r, int seg, int sub, System.Func<float, float, Color32> col)
        {
            int n = p.Length - 1, R = n * sub;
            int I(int i) => Mathf.Clamp(i, 0, n);
            var cen = new Vector3[R + 1];
            var rad = new Vector2[R + 1];
            for (int i = 0; i <= R; i++)
            {
                int k = Mathf.Min(i / sub, n - 1);
                float t = (i - k * sub) / (float)sub;
                Vector3 a = p[I(k - 1)], b = p[k], c = p[I(k + 1)], d = p[I(k + 2)];
                Vector2 ra = r[I(k - 1)], rb = r[k], rc = r[I(k + 1)], rd = r[I(k + 2)];
                cen[i] = new Vector3(Cat(a.x, b.x, c.x, d.x, t), Cat(a.y, b.y, c.y, d.y, t), Cat(a.z, b.z, c.z, d.z, t));
                rad[i] = new Vector2(Mathf.Max(0.002f, Cat(ra.x, rb.x, rc.x, rd.x, t)), Mathf.Max(0.002f, Cat(ra.y, rb.y, rc.y, rd.y, t)));
            }
            var P = new Vector3[R + 1, seg + 1];
            var N = new Vector3[R + 1, seg + 1];
            for (int i = 0; i <= R; i++)
            {
                var t = (cen[Mathf.Min(R, i + 1)] - cen[Mathf.Max(0, i - 1)]).normalized;
                var up = Vector3.Cross(t, Vector3.right).normalized;
                for (int j = 0; j <= seg; j++)
                {
                    float a = j * Mathf.PI * 2f / seg;
                    P[i, j] = cen[i] + Vector3.right * (Mathf.Cos(a) * rad[i].x) + up * (Mathf.Sin(a) * rad[i].y);
                }
            }
            for (int i = 0; i <= R; i++)
                for (int j = 0; j <= seg; j++)
                {
                    var du = P[Mathf.Min(R, i + 1), j] - P[Mathf.Max(0, i - 1), j];
                    var dv = P[i, (j + 1) % seg] - P[i, (j + seg - 1) % seg];
                    var q = Vector3.Cross(du, dv);
                    var o = P[i, j] - cen[i];
                    if (q.sqrMagnitude < 1e-10f) q = o;
                    if (Vector3.Dot(q, o) < 0) q = -q;
                    N[i, j] = q.normalized;
                }
            for (int i = 0; i < R; i++)
                for (int j = 0; j < seg; j++)
                {
                    var c = col((i + 0.5f) / R, (j + 0.5f) / seg);
                    Vector2 T(int q, int w) => new Vector2(w / (float)seg, q / (float)R);
                    int a = mb.Vert(P[i, j], N[i, j], T(i, j), c), b = mb.Vert(P[i, j + 1], N[i, j + 1], T(i, j + 1), c),
                        d = mb.Vert(P[i + 1, j + 1], N[i + 1, j + 1], T(i + 1, j + 1), c),
                        e = mb.Vert(P[i + 1, j], N[i + 1, j], T(i + 1, j), c);
                    bool flip =
                        Vector3.Dot(Vector3.Cross(P[i, j + 1] - P[i, j], P[i + 1, j + 1] - P[i, j])
                            + Vector3.Cross(P[i + 1, j + 1] - P[i, j], P[i + 1, j] - P[i, j]), N[i, j] + N[i + 1, j + 1]) < 0;
                    if (flip) { mb.Tri(a, d, b); mb.Tri(a, e, d); } else { mb.Tri(a, b, d); mb.Tri(a, d, e); }
                }
        }

        static void Loft(MB mb, Vector3[] p, Vector2[] r, int seg, int sub, Color32 c) => Loft(mb, p, r, seg, sub, (u, v) => c);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 E2(float x, float y) => new Vector2(x, y);

        /// <summary>A leg hanging from its hip (the pivot) down to the ground, with a hoof, pad or toenails.</summary>
        static void Leg(MB mb, float L, float r0, float r1, float r2, System.Func<float, float, Color32> col, Color32 foot, float footH,
            float toe = 0f, Color32 nail = default)
        {
            Loft(mb, new[] { V(0, r0 * 0.5f, 0), V(0, -L * 0.25f, 0), V(0, -L * 0.6f, 0), V(0, -L + 0.01f, 0) },
                new[] { E2(r0 * 0.8f, r0), E2(r0, r0 * 1.05f), E2(r1, r1), E2(r2, r2) }, 10, 4,
                (u, v) => u > 1f - footH ? foot : col(u, v));
            mb.Disc(V(0, -L + 0.012f, 0), r2, 10, Vector3.down, foot);
            if (toe > 0) for (int i = -1; i <= 1; i++)
                mb.Sphere(V(i * r2 * 0.62f, -L + toe, r2 * (0.92f - Mathf.Abs(i) * 0.22f)), new Vector3(toe * 0.9f, toe, toe * 0.5f), nail,
                    5, 7);
        }

        static void Eyes(MB mb, float x, float y, float z, float r, bool lashes = false)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(V(s * x, y, z), r, C("17161c"), 7, 9);
                mb.Sphere(V(s * (x + r * 0.55f), y + r * 0.45f, z + r * 0.5f), r * 0.34f, Mats.Glow(C("ffffff")), 5, 6);
                if (lashes) mb.Box(V(s * (x + r * 0.3f), y + r * 1.0f, z), new Vector3(r * 1.2f, r * 0.25f, r * 2.1f), C("2a2020"));
            }
        }

        static float Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        /// <summary>Net of light lines between dark cells (a giraffe's coat): distance to the nearest cell border.</summary>
        static float Cells(float x, float y, int wrapY)
        {
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float d1 = 9f, d2 = 9f;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    int gx = cx + i, gy = cy + j, wy = ((gy % wrapY) + wrapY) % wrapY;
                    float px = gx + 0.2f + 0.6f * Hash(gx, wy), py = gy + 0.2f + 0.6f * Hash(gx + 91, wy + 17),
                        d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d < d1) { d2 = d1; d1 = d; }
                    else if (d < d2) d2 = d;
                }
            return d2 - d1;
        }

        static Transform[] Four(Transform b, string key, float x, float y, float zF, float zB, System.Action<MB> leg, Material mat = null)
            => new[] { Part(b, key, V(-x, y, zF), leg, mat), Part(b, key, V(x, y, zF), leg, mat), Part(b, key, V(-x, y, zB), leg, mat),
                Part(b, key, V(x, y, zB), leg, mat) };

        // ------------------------------------------------------------------ the animals
        public static Rig Build(Kind k, Transform parent, float scale = 1f, int coat = 0)
        {
            var root = new GameObject(k.ToString()).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            var g = new Rig { kind = k, tf = root, body = body, coat = coat };
            if (FromBlender(k)) { FromFile(g, body, coat); return g; }
            switch (k)
            {
                case Kind.Elephant: Elephant(g, body); break;
                case Kind.Giraffe: Giraffe(g, body); break;
                case Kind.Zebra: Zebra(g, body); break;
                case Kind.Lion: Lion(g, body, true); break;
                case Kind.Lioness: Lion(g, body, false); break;
                case Kind.Panda: Panda(g, body); break;
                case Kind.PandaSit: PandaSit(g, body); break;
                case Kind.Hippo: Hippo(g, body); break;
                case Kind.Flamingo: Flamingo(g, body); break;
                case Kind.Penguin: Penguin(g, body); break;
                case Kind.Monkey: Monkey(g, body); break;
                case Kind.Meerkat: Meerkat(g, body); break;
                case Kind.Tortoise: Tortoise(g, body); break;
                default: Macaw(g, body); break;
            }
            return g;
        }

        static void Elephant(Rig g, Transform b)
        {
            Color32 skin = C("8f98a8"), low = C("7c8596"), pink = C("d8a4a8"), ivory = C("fbf3dc");
            g.legLen = 1.32f;
            g.length = 2.9f;
            g.height = 2.9f;
            Part(b, "el_body", Vector3.zero, mb =>
                Loft(mb, new[] { V(0, 1.72f, -1.5f), V(0, 1.82f, -1.3f), V(0, 1.86f, -0.6f), V(0, 1.78f, 0.25f), V(0, 1.95f, 0.95f),
                    V(0, 2.05f, 1.35f) },
                    new[] { E2(0.05f, 0.05f), E2(0.6f, 0.66f), E2(0.88f, 0.9f), E2(0.86f, 0.88f), E2(0.62f, 0.7f), E2(0.4f, 0.44f) }, 20, 5,
                    (u, v) => Mathf.Abs(v - 0.75f) < 0.14f ? low : skin));
            g.legs = Four(b, "el_leg", 0.48f, g.legLen, 0.82f, -0.88f,
                mb => Leg(mb, 1.32f, 0.34f, 0.26f, 0.29f, (u, v) => u > 0.55f ? low : skin, low, 0.05f, 0.085f, ivory));
            g.head = Part(b, "el_head", V(0, 2.18f, 1.15f), mb =>
            {
                Loft(mb, new[] { V(0, 0.02f, -0.25f), V(0, 0.12f, 0f), V(0, 0.2f, 0.32f), V(0, 0.06f, 0.66f), V(0, -0.14f, 0.92f) },
                    new[] { E2(0.3f, 0.34f), E2(0.46f, 0.52f), E2(0.5f, 0.56f), E2(0.38f, 0.44f), E2(0.2f, 0.22f) }, 18, 4, skin);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.2f, 0.52f, 0.2f), V(0.27f, 0.24f, 0.34f), skin, 8, 12);
                    mb.Sphere(V(s * 0.34f, -0.14f, 0.55f), V(0.17f, 0.22f, 0.25f), skin, 8, 10);
                    mb.Tube(new[] { V(s * 0.24f, -0.24f, 0.72f), V(s * 0.3f, -0.44f, 0.98f), V(s * 0.31f, -0.5f, 1.25f),
                        V(s * 0.27f, -0.42f, 1.5f) }, new[] { 0.075f, 0.07f, 0.055f, 0.012f }, 9, ivory);
                }
                mb.Sphere(V(0, -0.32f, 0.5f), V(0.22f, 0.12f, 0.32f), low, 7, 10);
                Eyes(mb, 0.42f, 0.2f, 0.58f, 0.062f);
            });
            System.Action<MB> ear(float s) => mb =>
            {
                mb.Sphere(V(s * 0.48f, -0.14f, -0.06f), V(0.56f, 0.66f, 0.055f), skin, 10, 20);
                mb.Sphere(V(s * 0.5f, -0.44f, -0.05f), V(0.32f, 0.5f, 0.05f), skin, 8, 14);
                mb.Sphere(V(s * 0.5f, -0.16f, -0.02f), V(0.44f, 0.53f, 0.042f), pink, 9, 18);
            };
            g.earL = Part(g.head, "el_earL", V(-0.42f, 0.24f, 0.14f), ear(-1f));
            g.earR = Part(g.head, "el_earR", V(0.42f, 0.24f, 0.14f), ear(1f));
            const int T = 6;
            g.trunk = new Transform[T];
            var par = g.head;
            float[] rr = { 0.2f, 0.17f, 0.145f, 0.125f, 0.105f, 0.09f, 0.08f };
            for (int i = 0; i < T; i++)
            {
                float a = rr[i], c = rr[i + 1];
                bool last = i == T - 1;
                g.trunk[i] = Part(par, "el_trunk" + i, i == 0 ? V(0, -0.12f, 0.86f) : V(0, -0.27f, 0), mb =>
                {
                    Loft(mb, new[] { V(0, 0.03f, 0), V(0, -0.1f, 0), V(0, -0.2f, 0), V(0, -0.3f, 0) },
                        new[] { E2(a, a), E2(a, a), E2((a + c) * 0.5f, (a + c) * 0.5f), E2(c, c) }, 12, 2,
                        (u, v) => u > 0.4f && u < 0.6f ? low : skin);
                    mb.Sphere(V(0, 0, 0), a * 0.99f, skin, 7, 12);
                    if (last)
                    {
                        mb.Sphere(V(0, -0.3f, 0), V(c, 0.03f, c), pink, 5, 10);
                        foreach (var s in new[] { -1f, 1f })
                            mb.Sphere(V(s * 0.028f, -0.325f, 0), V(0.018f, 0.01f, 0.026f), C("4a3a44"), 4, 6);
                    }
                });
                par = g.trunk[i];
            }
            g.tail = Part(b, "el_tail", V(0, 2.0f, -1.44f), mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(0, -0.35f, -0.12f), V(0, -0.85f, -0.1f) }, new[] { 0.06f, 0.035f, 0.025f }, 7, skin);
                mb.Sphere(V(0, -0.95f, -0.1f), V(0.06f, 0.16f, 0.06f), C("3a3a46"), 6, 8);
            });
        }

        static void Giraffe(Rig g, Transform b)
        {
            Color32 cream = C("ffe9b8"), patch = C("c8792e"), dark = C("7a4a24"), hoof = C("4a3626");
            g.legLen = 1.98f;
            g.length = 1.8f;
            g.height = 4.7f;
            Color Net(float x, float y, int w) =>
                Color.Lerp(cream, patch, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.19f, Cells(x, y, w))));
            Part(b, "gi_body", Vector3.zero, mb =>
                Loft(mb, new[] { V(0, 2.16f, -0.98f), V(0, 2.2f, -0.85f), V(0, 2.24f, -0.35f), V(0, 2.3f, 0.3f), V(0, 2.5f, 0.7f),
                    V(0, 2.62f, 0.92f) },
                    new[] { E2(0.03f, 0.03f), E2(0.33f, 0.36f), E2(0.45f, 0.48f), E2(0.45f, 0.52f), E2(0.34f, 0.44f), E2(0.2f, 0.26f) }, 22,
                    5, W0), Coat("gi_body",
                        (u, v) => Color.Lerp(cream, Net(u * 7f, v * 8f, 8), Mathf.InverseLerp(0.06f, 0.1f, Mathf.Abs(v - 0.75f)))));
            g.legs = Four(b, "gi_leg", 0.24f, g.legLen, 0.56f, -0.66f, mb => Leg(mb, 1.98f, 0.19f, 0.085f, 0.1f, (u, v) => W0, W0, 0.08f),
                Coat("gi_leg", (u, v) => u > 0.93f ? (Color)hoof
                    : Color.Lerp(Net(u * 8f + 3f, v * 4f, 4), cream, Mathf.InverseLerp(0.45f, 0.62f, u))));
            g.head = Part(b, "gi_head", V(0, 2.62f, 0.66f), mb =>
            {
                Loft(mb, new[] { V(0, -0.2f, -0.1f), V(0, 0.25f, 0.14f), V(0, 0.9f, 0.36f), V(0, 1.55f, 0.52f), V(0, 1.98f, 0.62f) },
                    new[] { E2(0.24f, 0.34f), E2(0.22f, 0.29f), E2(0.165f, 0.2f), E2(0.14f, 0.165f), E2(0.13f, 0.15f) }, 16, 5,
                    (u, v) => patch);
                for (int i = 0; i < 17; i++)
                {
                    float t = i / 16f;
                    mb.Box(Vector3.Lerp(V(0, 0.12f, -0.22f), V(0, 1.98f, 0.48f), t) + V(0, 0, 0.13f * Mathf.Sin(t * Mathf.PI) - 0.03f),
                        V(0.05f, 0.15f, 0.13f), dark);
                }
                Loft(mb, new[] { V(0, 2.0f, 0.42f), V(0, 2.06f, 0.6f), V(0, 1.99f, 0.86f), V(0, 1.88f, 1.12f), V(0, 1.83f, 1.24f),
                    V(0, 1.82f, 1.29f) }, new[] { E2(0.05f, 0.05f), E2(0.17f, 0.18f), E2(0.145f, 0.15f), E2(0.11f, 0.105f),
                        E2(0.09f, 0.08f), E2(0.02f, 0.02f) }, 14, 4, (u, v) => u > 0.62f ? C("f0d8b0") : C("e8b060"));
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Cylinder(V(s * 0.08f, 2.18f, 0.56f), 0.2f, 0.032f, 0.026f, 8, C("e8b060"));
                    mb.Sphere(V(s * 0.08f, 2.4f, 0.56f), 0.048f, dark, 6, 8);
                    mb.Push(V(s * 0.17f, 2.12f, 0.5f), Quaternion.Euler(0, 0, s * -28f));
                    mb.Sphere(V(s * 0.13f, 0, 0), V(0.15f, 0.055f, 0.03f), C("e8b060"), 6, 10);
                    mb.Pop();
                    mb.Sphere(V(s * 0.045f, 1.885f, 1.24f), 0.016f, C("5a3a2a"), 5, 6);
                }
                Eyes(mb, 0.145f, 2.07f, 0.74f, 0.045f, true);
            });
            Part(g.head, "gi_neck", Vector3.zero,
                mb => Loft(mb, new[] { V(0, -0.2f, -0.1f), V(0, 0.25f, 0.14f), V(0, 0.9f, 0.36f), V(0, 1.55f, 0.52f), V(0, 1.98f, 0.62f) },
                    new[] { E2(0.245f, 0.345f), E2(0.225f, 0.295f), E2(0.17f, 0.205f), E2(0.145f, 0.17f), E2(0.135f, 0.155f) }, 16, 5, W0),
                Coat("gi_neck", (u, v) => Net(u * 9f + 20f, v * 5f, 5)));
            g.tail = Part(b, "gi_tail", V(0, 2.36f, -0.95f), mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(0, -0.3f, -0.08f), V(0, -0.8f, -0.06f) }, new[] { 0.045f, 0.025f, 0.018f }, 7, cream);
                mb.Sphere(V(0, -0.92f, -0.06f), V(0.05f, 0.18f, 0.05f), dark, 6, 8);
            });
        }

        static void Zebra(Rig g, Transform b)
        {
            Color32 w = C("fbf8f0"), k = C("2a2830");
            g.legLen = 0.8f;
            g.length = 1.5f;
            g.height = 1.6f;
            Color St(float u, float v, float n) =>
                Color.Lerp(w, k,
                    Mathf.InverseLerp(-0.12f, 0.12f,
                        Mathf.Sin((u * n + 0.2f * Mathf.Sin(v * Mathf.PI * 4f) + 0.07f * Mathf.Sin(v * Mathf.PI * 10f + u * 9f)) * Mathf.PI
                            * 2f) - 0.05f));
            Part(b, "ze_body", Vector3.zero, mb =>
                Loft(mb, new[] { V(0, 1.02f, -0.8f), V(0, 1.03f, -0.68f), V(0, 1.02f, -0.3f), V(0, 1.0f, 0.2f), V(0, 1.1f, 0.55f),
                    V(0, 1.18f, 0.72f) }, new[] { E2(0.02f, 0.02f), E2(0.27f, 0.29f), E2(0.34f, 0.35f), E2(0.33f, 0.35f), E2(0.23f, 0.29f),
                        E2(0.14f, 0.18f) }, 20, 5, W0),
                Coat("ze_body", (u, v) => Color.Lerp(w, St(u, v, 9f), Mathf.InverseLerp(0.05f, 0.09f, Mathf.Abs(v - 0.75f)))));
            g.legs = Four(b, "ze_leg", 0.18f, g.legLen, 0.42f, -0.5f,
                mb => Leg(mb, 0.8f, 0.15f, 0.068f, 0.075f, (u, v) => Mathf.Repeat(u * 7f, 1f) < 0.45f ? k : w, k, 0.12f));
            g.head = Part(b, "ze_head", V(0, 1.16f, 0.5f), mb =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    mb.Box(Vector3.Lerp(V(0, 0.14f, -0.14f), V(0, 0.66f, 0.3f), t), V(0.04f, 0.13f, 0.075f), i % 2 == 0 ? k : w);
                }
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Push(V(s * 0.07f, 0.6f, 0.28f), Quaternion.Euler(0, 0, s * -18f));
                    mb.Sphere(V(0, 0.08f, 0), V(0.035f, 0.1f, 0.025f), w, 6, 8);
                    mb.Sphere(V(0, 0.08f, 0.012f), V(0.02f, 0.075f, 0.02f), k, 5, 7);
                    mb.Pop();
                }
                Eyes(mb, 0.1f, 0.48f, 0.44f, 0.03f);
            });
            Part(g.head, "ze_neck", Vector3.zero,
                mb => Loft(mb, new[] { V(0, -0.12f, -0.06f), V(0, 0.1f, 0.12f), V(0, 0.34f, 0.26f), V(0, 0.48f, 0.34f) },
                    new[] { E2(0.16f, 0.24f), E2(0.14f, 0.2f), E2(0.105f, 0.15f), E2(0.09f, 0.12f) }, 16, 5, W0),
                Coat("ze_neck", (u, v) => St(u, v, 5f)));
            Part(g.head, "ze_face", Vector3.zero,
                mb => Loft(mb, new[] { V(0, 0.44f, 0.2f), V(0, 0.48f, 0.34f), V(0, 0.4f, 0.54f), V(0, 0.29f, 0.74f), V(0, 0.26f, 0.8f) },
                    new[] { E2(0.04f, 0.04f), E2(0.115f, 0.13f), E2(0.09f, 0.105f), E2(0.065f, 0.07f), E2(0.015f, 0.015f) }, 16, 5, W0),
                Coat("ze_face", (u, v) => Color.Lerp(St(u, v, 5f), k, Mathf.InverseLerp(0.7f, 0.76f, u))));
            g.tail = Part(b, "ze_tail", V(0, 1.18f, -0.74f), mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(0, -0.2f, -0.08f), V(0, -0.45f, -0.07f) }, new[] { 0.035f, 0.022f, 0.02f }, 6, w);
                mb.Sphere(V(0, -0.55f, -0.07f), V(0.045f, 0.15f, 0.045f), k, 6, 8);
            });
        }

        static void Lion(Rig g, Transform b, bool male)
        {
            Color32 fur = male ? C("e0a850") : C("e8b868"), low = C("f6dca8"), mane = C("8a4a20"), mane2 = C("a8602c"), nose = C("5a2e28");
            string n = male ? "li" : "ln";
            g.legLen = 0.62f;
            g.length = 1.5f;
            g.height = 1.2f;
            Part(b, n + "_body", Vector3.zero, mb =>
                Loft(mb, new[] { V(0, 0.76f, -0.8f), V(0, 0.77f, -0.68f), V(0, 0.76f, -0.3f), V(0, 0.76f, 0.2f), V(0, 0.8f, 0.52f),
                    V(0, 0.84f, 0.7f) }, new[] { E2(0.03f, 0.03f), E2(0.21f, 0.23f), E2(0.23f, 0.25f), E2(0.26f, 0.29f), E2(0.24f, 0.28f),
                        E2(0.14f, 0.18f) }, 16, 5, (u, v) => Mathf.Abs(v - 0.75f) < 0.11f ? low : fur));
            g.legs = Four(b, n + "_leg", 0.155f, g.legLen, 0.42f, -0.52f, mb =>
            {
                Leg(mb, 0.62f, 0.14f, 0.075f, 0.08f, (u, v) => fur, fur, 0.05f);
                mb.Sphere(V(0, -0.575f, 0.05f), V(0.09f, 0.05f, 0.125f), low, 6, 10);
            });
            g.head = Part(b, n + "_head", V(0, 0.96f, 0.62f), mb =>
            {
                Loft(mb, new[] { V(0, -0.08f, -0.2f), V(0, 0.02f, 0f), V(0, 0.06f, 0.16f), V(0, 0.02f, 0.3f), V(0, 0, 0.38f) },
                    new[] { E2(0.14f, 0.18f), E2(0.2f, 0.21f), E2(0.2f, 0.2f), E2(0.13f, 0.13f), E2(0.03f, 0.03f) }, 16, 4, fur);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.065f, -0.05f, 0.33f), V(0.085f, 0.07f, 0.09f), low, 7, 10);
                    mb.Sphere(V(s * 0.17f, 0.22f, 0.08f), V(0.07f, 0.075f, 0.035f), fur, 7, 10);
                    mb.Sphere(V(s * 0.17f, 0.22f, 0.1f), V(0.042f, 0.048f, 0.025f), low, 6, 8);
                }
                mb.Sphere(V(0, 0.015f, 0.405f), V(0.05f, 0.034f, 0.03f), nose, 6, 9);
                mb.Sphere(V(0, -0.125f, 0.27f), V(0.075f, 0.045f, 0.09f), low, 6, 9);
                Eyes(mb, 0.092f, 0.095f, 0.315f, 0.034f);
                if (!male) return;
                // a mane of big soft locks, two rings of them
                for (int ring = 0; ring < 3; ring++)
                    for (int i = 0; i < 14; i++)
                    {
                        float a = (i + ring * 0.5f) / 14f * Mathf.PI * 2f, R = ring == 0 ? 0.25f : ring == 1 ? 0.32f : 0.3f;
                        var d = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                        mb.Push(V(0, 0.0f, 0.1f - ring * 0.13f) + d * R,
                            Quaternion.FromToRotation(Vector3.up, (d + V(0, -0.15f, -0.45f)).normalized));
                        mb.Sphere(Vector3.zero, V(0.095f, 0.17f, 0.095f), (i + ring) % 2 == 0 ? mane : mane2, 6, 8);
                        mb.Pop();
                    }
                mb.Sphere(V(0, -0.26f, -0.06f), V(0.2f, 0.26f, 0.22f), mane, 8, 12);
            });
            g.tail = Part(b, n + "_tail", V(0, 0.86f, -0.74f), mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(0, -0.12f, -0.18f), V(0, -0.36f, -0.3f), V(0, -0.42f, -0.52f) },
                    new[] { 0.045f, 0.032f, 0.026f, 0.024f }, 7, fur);
                mb.Sphere(V(0, -0.4f, -0.6f), V(0.06f, 0.06f, 0.11f), male ? mane : C("8a5a30"), 6, 8);
            });
        }

        static readonly Color32 PandaW = Mats.C32("f8f5ee"), PandaK = Mats.C32("2b2a30");
        static void PandaHead(MB mb)
        {
            Loft(mb, new[] { V(0, -0.04f, -0.2f), V(0, 0.02f, -0.02f), V(0, 0.03f, 0.16f), V(0, -0.03f, 0.3f), V(0, -0.05f, 0.38f) },
                new[] { E2(0.14f, 0.16f), E2(0.28f, 0.27f), E2(0.27f, 0.25f), E2(0.15f, 0.13f), E2(0.03f, 0.03f) }, 18, 4, PandaW);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(V(s * 0.2f, 0.25f, -0.02f), V(0.095f, 0.095f, 0.055f), PandaK, 7, 10);
                mb.Push(V(s * 0.13f, 0.058f, 0.288f), Quaternion.Euler(-22f, s * 42f, s * 30f));
                mb.Sphere(Vector3.zero, V(0.068f, 0.094f, 0.045f), PandaK, 8, 11);
                mb.Pop();
                mb.Sphere(V(s * 0.136f, 0.074f, 0.312f), 0.034f, C("f4f2ee"), 7, 9);
                mb.Sphere(V(s * 0.138f, 0.075f, 0.322f), 0.028f, C("121216"), 7, 9);
                mb.Sphere(V(s * 0.136f, 0.09f, 0.345f), 0.01f, Mats.Glow(C("ffffff")), 5, 7);
            }
            mb.Sphere(V(0, -0.015f, 0.385f), V(0.048f, 0.032f, 0.03f), PandaK, 6, 8);
            mb.Box(V(0, -0.09f, 0.352f), V(0.09f, 0.012f, 0.02f), PandaK);
        }

        static void Panda(Rig g, Transform b)
        {
            g.legLen = 0.42f;
            g.length = 1.2f;
            g.height = 1f;
            Part(b, "pa_body", Vector3.zero,
                mb => Loft(mb, new[] { V(0, 0.62f, -0.68f), V(0, 0.63f, -0.55f), V(0, 0.64f, -0.15f), V(0, 0.64f, 0.25f),
                    V(0, 0.68f, 0.52f), V(0, 0.7f, 0.62f) }, new[] { E2(0.04f, 0.04f), E2(0.33f, 0.33f), E2(0.41f, 0.4f), E2(0.38f, 0.38f),
                        E2(0.26f, 0.28f), E2(0.16f, 0.18f) }, 18, 5, (u, v) => u > 0.6f && u < 0.84f ? PandaK : PandaW));
            g.legs = Four(b, "pa_leg", 0.24f, g.legLen, 0.32f, -0.42f,
                mb => Leg(mb, 0.42f, 0.19f, 0.145f, 0.15f, (u, v) => PandaK, PandaK, 0.05f));
            g.head = Part(b, "pa_head", V(0, 0.84f, 0.6f), PandaHead);
            g.tail = Part(b, "pa_tail", V(0, 0.72f, -0.64f), mb => mb.Sphere(V(0, 0, -0.03f), 0.085f, PandaW, 7, 9));
        }

        static void PandaSit(Rig g, Transform b)
        {
            g.length = 1f;
            g.height = 1.2f;
            Part(b, "ps_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0f, 0), V(0, 0.12f, 0), V(0, 0.42f, -0.02f), V(0, 0.76f, 0f), V(0, 0.92f, 0.02f) },
                    new[] { E2(0.2f, 0.2f), E2(0.43f, 0.4f), E2(0.44f, 0.4f), E2(0.31f, 0.28f), E2(0.16f, 0.15f) }, 18, 5,
                    (u, v) => u > 0.72f ? PandaK : PandaW);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Tube(new[] { V(s * 0.24f, 0.16f, 0.16f), V(s * 0.32f, 0.15f, 0.42f), V(s * 0.36f, 0.17f, 0.62f) },
                        new[] { 0.17f, 0.15f, 0.14f }, 12, PandaK);
                    mb.Sphere(V(s * 0.36f, 0.2f, 0.72f), V(0.13f, 0.17f, 0.07f), PandaK, 8, 12);
                    mb.Sphere(V(s * 0.36f, 0.18f, 0.775f), V(0.06f, 0.07f, 0.02f), C("6a5a60"), 6, 8);
                }
            });
            g.head = Part(b, "pa_head", V(0, 1.12f, 0.08f), PandaHead);
            System.Action<MB> arm(float s) => mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(s * 0.08f, -0.16f, 0.16f), V(s * -0.06f, -0.12f, 0.36f) }, new[] { 0.12f, 0.115f, 0.105f },
                    10, PandaK);
                mb.Sphere(V(s * -0.08f, -0.1f, 0.4f), 0.11f, PandaK, 7, 9);
                if (s < 0) return;
                mb.Push(V(-0.1f, -0.08f, 0.44f), Quaternion.Euler(0, 0, 62f));
                mb.Cylinder(V(0, -0.22f, 0), 0.72f, 0.02f, 0.016f, 7, C("7ab648"));
                for (int i = 0; i < 6; i++)
                {
                    mb.Push(V(0, 0.2f + i * 0.05f, 0), Quaternion.Euler(0, i * 70f, 55f));
                    mb.Sphere(V(0, 0.1f, 0), V(0.022f, 0.11f, 0.006f), C("5a9a38"), 4, 6);
                    mb.Pop();
                }
                mb.Pop();
            };
            g.armL = Part(b, "ps_armL", V(-0.29f, 0.78f, 0.06f), arm(-1f));
            g.armR = Part(b, "ps_armR", V(0.29f, 0.78f, 0.06f), arm(1f));
        }

        static void Hippo(Rig g, Transform b)
        {
            Color32 skin = C("8c7a8e"), pink = C("d89aa0"), dark = C("6e5e72");
            g.legLen = 0.5f;
            g.length = 2.6f;
            g.height = 1.5f;
            Part(b, "hi_body", Vector3.zero,
                mb => Loft(mb, new[] { V(0, 0.86f, -1.3f), V(0, 0.88f, -1.1f), V(0, 0.86f, -0.45f), V(0, 0.84f, 0.3f), V(0, 0.92f, 0.85f),
                    V(0, 0.98f, 1.1f) }, new[] { E2(0.05f, 0.05f), E2(0.52f, 0.52f), E2(0.7f, 0.66f), E2(0.68f, 0.64f), E2(0.5f, 0.52f),
                        E2(0.36f, 0.4f) }, 20, 5, (u, v) => Mathf.Abs(v - 0.75f) < 0.17f ? pink : skin));
            g.legs = Four(b, "hi_leg", 0.4f, g.legLen, 0.6f, -0.78f,
                mb => Leg(mb, 0.5f, 0.24f, 0.19f, 0.2f, (u, v) => skin, dark, 0.08f, 0.05f, dark));
            g.head = Part(b, "hi_head", V(0, 1.04f, 1.0f), mb =>
            {
                Loft(mb, new[] { V(0, -0.02f, -0.1f), V(0, 0.08f, 0.15f), V(0, 0.08f, 0.45f), V(0, 0.02f, 0.75f), V(0, 0.0f, 1.0f),
                    V(0, -0.03f, 1.12f) }, new[] { E2(0.34f, 0.36f), E2(0.38f, 0.34f), E2(0.3f, 0.26f), E2(0.38f, 0.24f), E2(0.4f, 0.22f),
                        E2(0.08f, 0.05f) }, 18, 4, (u, v) => Mathf.Abs(v - 0.75f) < 0.2f && u > 0.3f ? pink : skin);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.2f, 0.36f, 0.3f), V(0.1f, 0.1f, 0.11f), skin, 7, 10);
                    mb.Sphere(V(s * 0.3f, 0.36f, 0.02f), V(0.09f, 0.1f, 0.04f), skin, 6, 9);
                    mb.Sphere(V(s * 0.3f, 0.36f, 0.035f), V(0.055f, 0.065f, 0.03f), pink, 5, 8);
                    mb.Sphere(V(s * 0.17f, 0.2f, 0.98f), V(0.08f, 0.06f, 0.09f), skin, 6, 9);
                    mb.Sphere(V(s * 0.17f, 0.235f, 1.03f), V(0.03f, 0.03f, 0.04f), C("4a3a4a"), 5, 7);
                }
                Eyes(mb, 0.22f, 0.4f, 0.37f, 0.05f);
            });
            g.jaw = Part(g.head, "hi_jaw", V(0, -0.14f, 0.3f), mb =>
            {
                Loft(mb, new[] { V(0, -0.04f, -0.1f), V(0, -0.08f, 0.2f), V(0, -0.1f, 0.55f), V(0, -0.08f, 0.74f), V(0, -0.06f, 0.8f) },
                    new[] { E2(0.22f, 0.12f), E2(0.27f, 0.12f), E2(0.35f, 0.13f), E2(0.3f, 0.11f), E2(0.06f, 0.03f) }, 16, 4,
                    (u, v) => Mathf.Abs(v - 0.25f) < 0.17f ? C("e87a88") : skin);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Cone(V(s * 0.21f, -0.02f, 0.62f), 0.17f, 0.045f, 8, C("fbf3dc"));
                    mb.Cone(V(s * 0.08f, -0.02f, 0.7f), 0.1f, 0.03f, 7, C("fbf3dc"));
                }
            });
            g.tail = Part(b, "hi_tail", V(0, 1.0f, -1.26f),
                mb => mb.Tube(new[] { V(0, 0, 0), V(0, -0.12f, -0.08f), V(0, -0.3f, -0.06f) }, new[] { 0.05f, 0.035f, 0.02f }, 7, dark));
        }

        static void Flamingo(Rig g, Transform b)
        {
            Color32 pink = C("ff8fa8"), deep = C("f4647e"), leg = C("f08090"), pale = C("ffc4d0");
            g.legLen = 0.78f;
            g.length = 0.6f;
            g.height = 1.5f;
            Part(b, "fl_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.98f, -0.42f), V(0, 0.96f, -0.26f), V(0, 0.92f, -0.05f), V(0, 0.94f, 0.14f), V(0, 1.0f, 0.26f) },
                    new[] { E2(0.02f, 0.02f), E2(0.1f, 0.1f), E2(0.165f, 0.17f), E2(0.14f, 0.15f), E2(0.05f, 0.06f) }, 14, 5, pink);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Push(V(s * 0.12f, 0.97f, -0.08f), Quaternion.Euler(-6f, s * -6f, s * -8f));
                    mb.Sphere(Vector3.zero, V(0.055f, 0.13f, 0.26f), deep, 7, 12);
                    mb.Pop();
                }
            });
            g.legs = new[] { Part(b, "fl_leg", V(-0.055f, 0.8f, -0.02f), FlLeg), Part(b, "fl_leg", V(0.055f, 0.8f, -0.02f), FlLeg) };
            void FlLeg(MB mb)
            {
                mb.Cylinder(V(0, -0.79f, 0), 0.8f, 0.014f, 0.018f, 6, leg, false);
                mb.Sphere(V(0, -0.38f, 0), 0.026f, deep, 5, 7);
                mb.Sphere(V(0, -0.785f, 0.04f), V(0.045f, 0.01f, 0.065f), leg, 4, 8);
            }
            g.head = Part(b, "fl_head", V(0, 1.0f, 0.2f), mb =>
            {
                mb.Tube(new[] { V(0, -0.05f, -0.03f), V(0, 0.02f, 0.1f), V(0, 0.18f, 0.16f), V(0, 0.34f, 0.08f), V(0, 0.48f, 0.0f),
                    V(0, 0.6f, 0.03f), V(0, 0.64f, 0.12f) }, new[] { 0.06f, 0.05f, 0.04f, 0.036f, 0.034f, 0.034f, 0.036f }, 9, pink);
                mb.Sphere(V(0, 0.64f, 0.16f), V(0.055f, 0.055f, 0.075f), pink, 8, 10);
                mb.Tube(new[] { V(0, 0.635f, 0.21f), V(0, 0.61f, 0.3f), V(0, 0.56f, 0.34f) }, new[] { 0.036f, 0.032f, 0.026f }, 8, pale);
                mb.Tube(new[] { V(0, 0.565f, 0.34f), V(0, 0.52f, 0.345f), V(0, 0.48f, 0.325f) }, new[] { 0.027f, 0.022f, 0.006f }, 8,
                    C("26242a"));
                Eyes(mb, 0.05f, 0.665f, 0.185f, 0.014f);
            });
        }

        static void Penguin(Rig g, Transform b)
        {
            Color32 k = C("2c3040"), w = C("fbfbf6"), o = C("ff9a2e"), y = C("ffd23f");
            g.legLen = 0.1f;
            g.length = 0.4f;
            g.height = 0.85f;
            Part(b, "pe_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.03f, 0), V(0, 0.1f, 0), V(0, 0.32f, 0.01f), V(0, 0.54f, 0), V(0, 0.64f, 0), V(0, 0.69f, 0) },
                    new[] { E2(0.05f, 0.05f), E2(0.16f, 0.15f), E2(0.205f, 0.19f), E2(0.145f, 0.14f), E2(0.09f, 0.09f), E2(0.05f, 0.05f) },
                    20, 5, (u, v) => Mathf.Abs(v - 0.75f) < 0.17f + 0.04f * Mathf.Sin(u * 3f) ? w : k);
                foreach (var s in new[] { -1f, 1f }) mb.Sphere(V(s * 0.08f, 0.02f, 0.08f), V(0.065f, 0.022f, 0.1f), o, 5, 9);
                mb.Push(V(0, 0.07f, -0.15f), Quaternion.Euler(-35f, 0, 0));
                mb.Sphere(Vector3.zero, V(0.06f, 0.02f, 0.09f), k, 5, 8);
                mb.Pop();
            });
            g.head = Part(b, "pe_head", V(0, 0.68f, 0), mb =>
            {
                mb.Sphere(V(0, 0.05f, 0), V(0.115f, 0.115f, 0.115f), k, 10, 14);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.052f, 0.035f, 0.052f), V(0.062f, 0.066f, 0.065f), w, 8, 10);
                    mb.Sphere(V(s * 0.088f, 0.0f, 0.02f), V(0.032f, 0.05f, 0.05f), y, 7, 9);
                }
                Eyes(mb, 0.056f, 0.062f, 0.102f, 0.016f);
                mb.Cone(V(0, 0.03f, 0.1f), 0.001f, 0.001f, 4, o);
                mb.Push(V(0, 0.028f, 0.1f), Quaternion.Euler(94f, 0, 0));
                mb.Cone(Vector3.zero, 0.1f, 0.032f, 8, o);
                mb.Pop();
            });
            System.Action<MB> wing(float s) => mb =>
            {
                mb.Sphere(V(s * 0.02f, -0.15f, 0), V(0.022f, 0.19f, 0.07f), k, 7, 10);
                mb.Sphere(V(s * 0.006f, -0.15f, 0), V(0.018f, 0.165f, 0.055f), w, 6, 9);
            };
            g.armL = Part(b, "pe_wingL", V(-0.165f, 0.5f, 0), wing(-1f));
            g.armR = Part(b, "pe_wingR", V(0.165f, 0.5f, 0), wing(1f));
        }

        static void Monkey(Rig g, Transform b)
        {
            Color32 fur = C("8a5a34"), low = C("d8b080"), face = C("e8bc94");
            g.legLen = 0.3f;
            g.length = 0.5f;
            g.height = 0.75f;
            Part(b, "mo_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.0f, 0), V(0, 0.06f, 0), V(0, 0.22f, 0), V(0, 0.38f, 0.02f), V(0, 0.46f, 0.02f) },
                    new[] { E2(0.06f, 0.06f), E2(0.15f, 0.14f), E2(0.155f, 0.14f), E2(0.115f, 0.105f), E2(0.06f, 0.06f) }, 14, 4,
                    (u, v) => Mathf.Abs(v - 0.75f) < 0.13f && u > 0.12f && u < 0.86f ? low : fur);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Tube(new[] { V(s * 0.09f, 0.08f, 0.04f), V(s * 0.17f, 0.2f, 0.17f), V(s * 0.13f, 0.04f, 0.2f) },
                        new[] { 0.068f, 0.055f, 0.042f }, 8, fur);
                    mb.Sphere(V(s * 0.13f, 0.025f, 0.24f), V(0.042f, 0.025f, 0.075f), face, 5, 8);
                }
            });
            g.head = Part(b, "mo_head", V(0, 0.47f, 0.03f), mb =>
            {
                mb.Sphere(V(0, 0.08f, 0), V(0.135f, 0.13f, 0.125f), fur, 10, 14);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.05f, 0.1f, 0.07f), V(0.055f, 0.055f, 0.06f), face, 7, 9);
                    mb.Sphere(V(s * 0.14f, 0.09f, 0), V(0.05f, 0.055f, 0.022f), face, 7, 9);
                }
                mb.Sphere(V(0, 0.035f, 0.095f), V(0.075f, 0.052f, 0.058f), face, 8, 10);
                mb.Box(V(0, 0.022f, 0.152f), V(0.055f, 0.007f, 0.006f), C("6a3a2a"));
                Eyes(mb, 0.045f, 0.105f, 0.122f, 0.018f);
                mb.Sphere(V(0, 0.215f, 0.01f), V(0.05f, 0.04f, 0.05f), C("6e4424"), 5, 7);
            });
            System.Action<MB> arm(float s) => mb =>
            {
                mb.Tube(new[] { V(0, 0, 0), V(s * 0.06f, -0.17f, 0.04f), V(s * 0.02f, -0.32f, 0.11f) }, new[] { 0.05f, 0.038f, 0.03f }, 8,
                    fur);
                mb.Sphere(V(s * 0.02f, -0.35f, 0.125f), 0.038f, face, 6, 8);
            };
            g.armL = Part(b, "mo_armL", V(-0.115f, 0.38f, 0.02f), arm(-1f));
            g.armR = Part(b, "mo_armR", V(0.115f, 0.38f, 0.02f), arm(1f));
            g.tail = Part(b, "mo_tail", V(0, 0.07f, -0.12f), mb =>
            {
                var p = new List<Vector3>();
                var r = new List<float>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, a = t * 5.2f;
                    p.Add(V(0, 0.3f * t + 0.14f * t * Mathf.Sin(a), -0.32f * Mathf.Sin(t * 1.9f) - 0.1f * t * Mathf.Cos(a)));
                    r.Add(Mathf.Lerp(0.034f, 0.018f, t));
                }
                mb.Tube(p, r, 7, fur);
            });
        }

        static void Meerkat(Rig g, Transform b)
        {
            Color32 fur = C("d8b07c"), low = C("f4e4c4"), dark = C("4a3424");
            g.length = 0.2f;
            g.height = 0.5f;
            Part(b, "me_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.0f, 0), V(0, 0.06f, 0), V(0, 0.2f, 0), V(0, 0.34f, 0.0f), V(0, 0.41f, 0.01f) },
                    new[] { E2(0.04f, 0.04f), E2(0.088f, 0.08f), E2(0.078f, 0.07f), E2(0.055f, 0.052f), E2(0.035f, 0.035f) }, 12, 5,
                    (u, v) => Mathf.Abs(v - 0.75f) < 0.15f ? low
                        : (u > 0.3f && u < 0.75f && Mathf.Repeat(u * 14f, 1f) < 0.35f && Mathf.Abs(v - 0.25f) < 0.16f) ? dark
                        : fur);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Tube(new[] { V(s * 0.055f, 0.32f, 0.02f), V(s * 0.06f, 0.24f, 0.07f), V(s * 0.03f, 0.2f, 0.09f) },
                        new[] { 0.02f, 0.017f, 0.014f }, 6, fur);
                    mb.Sphere(V(s * 0.045f, 0.015f, 0.05f), V(0.028f, 0.016f, 0.06f), fur, 5, 7);
                }
                mb.Tube(new[] { V(0, 0.05f, -0.06f), V(0, 0.02f, -0.16f), V(0, 0.015f, -0.3f) }, new[] { 0.028f, 0.02f, 0.012f }, 6, fur);
            });
            g.head = Part(b, "me_head", V(0, 0.42f, 0.01f), mb =>
            {
                Loft(mb, new[] { V(0, 0.03f, -0.06f), V(0, 0.04f, -0.01f), V(0, 0.03f, 0.05f), V(0, 0.015f, 0.1f), V(0, 0.01f, 0.12f) },
                    new[] { E2(0.02f, 0.02f), E2(0.06f, 0.055f), E2(0.048f, 0.044f), E2(0.02f, 0.02f), E2(0.008f, 0.008f) }, 12, 4, fur);
                mb.Sphere(V(0, 0.014f, 0.118f), 0.013f, dark, 5, 7);
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Sphere(V(s * 0.034f, 0.05f, 0.038f), V(0.019f, 0.017f, 0.02f), dark, 6, 8);
                    mb.Sphere(V(s * 0.058f, 0.05f, -0.02f), V(0.012f, 0.02f, 0.018f), dark, 5, 7);
                }
                Eyes(mb, 0.041f, 0.052f, 0.052f, 0.008f);
            });
        }

        static void Tortoise(Rig g, Transform b)
        {
            Color32 skin = C("8a8a5c"), shell = C("6e5a34"), light = C("c0a058"), low = C("d8c890");
            g.legLen = 0.22f;
            g.length = 1.1f;
            g.height = 0.7f;
            Part(b, "to_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.24f, -0.62f), V(0, 0.3f, -0.52f), V(0, 0.32f, -0.2f), V(0, 0.32f, 0.2f), V(0, 0.3f, 0.5f),
                    V(0, 0.26f, 0.6f) }, new[] { E2(0.05f, 0.03f), E2(0.32f, 0.22f), E2(0.46f, 0.36f), E2(0.46f, 0.35f), E2(0.32f, 0.2f),
                        E2(0.05f, 0.03f) }, 22, 5, W0);
            }, Coat("to_shell", (u, v) => v > 0.51f && v < 0.99f ? (Color)low
                : Color.Lerp(light, Color.Lerp(shell, C("8a7444"), Mathf.InverseLerp(0.35f, 0.8f, Cells(u * 5f, v * 9f, 9))),
                    Mathf.InverseLerp(0.07f, 0.14f, Cells(u * 5f, v * 9f, 9)))));
            g.legs = Four(b, "to_leg", 0.33f, 0.22f, 0.34f, -0.34f, mb =>
            {
                mb.Tube(new[] { V(0, 0.05f, 0), V(0, -0.1f, 0), V(0, -0.21f, 0) }, new[] { 0.12f, 0.1f, 0.105f }, 10, skin);
                for (int i = -1; i <= 1; i++) mb.Sphere(V(i * 0.05f, -0.19f, 0.09f), 0.024f, low, 4, 6);
            });
            g.head = Part(b, "to_head", V(0, 0.3f, 0.48f), mb =>
            {
                mb.Tube(new[] { V(0, -0.02f, -0.05f), V(0, 0.05f, 0.14f), V(0, 0.16f, 0.24f) }, new[] { 0.09f, 0.075f, 0.075f }, 10, skin);
                mb.Sphere(V(0, 0.2f, 0.3f), V(0.09f, 0.085f, 0.125f), skin, 9, 12);
                Eyes(mb, 0.07f, 0.235f, 0.35f, 0.018f);
                mb.Box(V(0, 0.175f, 0.405f), V(0.09f, 0.008f, 0.03f), C("4a4a30"));
            });
            g.tail = Part(b, "to_tail", V(0, 0.2f, -0.56f),
                mb => mb.Tube(new[] { V(0, 0, 0), V(0, -0.05f, -0.12f) }, new[] { 0.045f, 0.01f }, 7, skin));
        }

        static void Macaw(Rig g, Transform b)
        {
            Color32 red = C("e8402e"), blue = C("2a6ad8"), yel = C("ffc93a"), w = C("fbf6ee");
            g.length = 0.4f;
            g.height = 0.5f;
            Part(b, "ma_body", Vector3.zero, mb =>
            {
                Loft(mb, new[] { V(0, 0.0f, -0.08f), V(0, 0.06f, -0.04f), V(0, 0.18f, 0.01f), V(0, 0.29f, 0.05f), V(0, 0.34f, 0.06f) },
                    new[] { E2(0.03f, 0.03f), E2(0.075f, 0.075f), E2(0.09f, 0.09f), E2(0.065f, 0.065f), E2(0.04f, 0.04f) }, 14, 4, red);
                foreach (var s in new[] { -1f, 1f })
                    mb.Tube(new[] { V(s * 0.03f, 0.02f, 0.02f), V(s * 0.03f, -0.03f, 0.04f) }, new[] { 0.014f, 0.014f }, 6, C("5a5a60"));
                foreach (var (x, c, l) in new[] { (-0.02f, red, 0.44f), (0.02f, blue, 0.4f), (0f, yel, 0.34f) })
                {
                    mb.Push(V(x, 0.02f, -0.08f), Quaternion.Euler(-38f, 0, 0));
                    mb.Sphere(V(0, -l * 0.4f, -0.05f), V(0.022f, l * 0.55f, 0.01f), c, 5, 8);
                    mb.Pop();
                }
            });
            g.head = Part(b, "ma_head", V(0, 0.34f, 0.06f), mb =>
            {
                mb.Sphere(V(0, 0.05f, 0.01f), V(0.07f, 0.075f, 0.08f), red, 9, 12);
                foreach (var s in new[] { -1f, 1f }) mb.Sphere(V(s * 0.042f, 0.045f, 0.04f), V(0.034f, 0.04f, 0.04f), w, 7, 9);
                mb.Tube(new[] { V(0, 0.06f, 0.075f), V(0, 0.05f, 0.125f), V(0, 0.0f, 0.13f) }, new[] { 0.034f, 0.027f, 0.004f }, 8,
                    C("f4ead0"));
                mb.Sphere(V(0, 0.01f, 0.09f), V(0.02f, 0.02f, 0.025f), C("2a2a30"), 5, 7);
                Eyes(mb, 0.068f, 0.06f, 0.05f, 0.012f);
            });
            System.Action<MB> wing(float s) => mb =>
            {
                mb.Sphere(V(s * 0.012f, -0.09f, -0.02f), V(0.022f, 0.15f, 0.07f), red, 7, 10);
                mb.Sphere(V(s * 0.02f, -0.12f, -0.03f), V(0.02f, 0.11f, 0.055f), yel, 6, 9);
                mb.Sphere(V(s * 0.022f, -0.17f, -0.045f), V(0.02f, 0.12f, 0.04f), blue, 6, 9);
            };
            g.armL = Part(b, "ma_wingL", V(-0.082f, 0.27f, 0.02f), wing(-1f));
            g.armR = Part(b, "ma_wingR", V(0.082f, 0.27f, 0.02f), wing(1f));
        }

        // ------------------------------------------------------------------ statues, topiary
        /// <summary>The standing animal baked into one mesh builder, in one colour (a statue, a hedge cut to shape) or its own
        /// coat.</summary>
        public static void Statue(MB mb, Kind k, Vector3 pos, float yaw, float scale, Color32? tint)
        {
            if (FromBlender(k))
            {
                mb.keepFlush = true;
                BlendArt.Put(mb, specs[k].model, pos, Quaternion.Euler(0, yaw, 0), scale, tint);
                return;
            }
            var tmp = new GameObject("tmp");
            var rig = Build(k, tmp.transform);
            if (rig.trunk != null) Trunk(rig, 1f, 0);
            var at = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                var mat = at * tmp.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                Vector3[] vs = m.vertices, ns = m.normals;
                var cs = m.colors32;
                var ts = m.triangles;
                int b = mb.V.Count;
                for (int i = 0; i < vs.Length; i++)
                    mb.Vert(mat.MultiplyPoint3x4(vs[i]), mat.MultiplyVector(ns[i]).normalized, new Vector2(vs[i].x + vs[i].z, vs[i].y),
                        tint ?? cs[i]);
                for (int i = 0; i < ts.Length; i += 3) mb.Tri(b + ts[i], b + ts[i + 1], b + ts[i + 2]);
            }
            Object.DestroyImmediate(tmp);
        }

        /// <summary>An elephant's trunk: 0 hanging with a lazy curl, 1 raised high.</summary>
        public static void Trunk(Rig g, float up, float t)
        {
            for (int i = 0; i < g.trunk.Length; i++)
            {
                float sway = Mathf.Sin(t * 1.3f + i * 0.7f) * 5f, hang = i == 0 ? -14f
                    : i < 3 ? 3f
                    : -16f, high = i == 0 ? -86f : i < 3 ? -24f : -8f;
                g.trunk[i].localRotation = Quaternion.Euler(Mathf.Lerp(hang + sway, high + sway * 0.4f, up), 0,
                    i == 0 ? Mathf.Sin(t * 0.8f) * 7f * (1f - up)
                        : Mathf.Sin(t * 0.8f - i * 0.5f) * 4f * (1f - up));
            }
        }
    }
}

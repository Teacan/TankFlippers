using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Fish care by the tray: a cardboard display with a picture on its back card and up to six pieces in it (three at
    /// the back, three in front; the front ones go first). Origin = middle of the tray on the shelf, front = +z.</summary>
    public static class CareArt
    {
        static Color32 C(string h) => Mats.C32(h);
        enum Sym { Fish, Drop, Cross, Leaf, Bubbles, Shrimp, Disc, Star, Bug, Salt, Sponge }

        struct Look { public Color32 brand, accent, card; public Sym sym; }

        static Look Of(PM m)
        {
            Look L(string b, string a, string c, Sym s) => new Look { brand = C(b), accent = C(a), card = C(c), sym = s };
            switch (m)
            {
                case PM.CareFlakes: return L("ff8a2c", "fff0cf", "ffc23f", Sym.Fish);
                case PM.CarePellets: return L("8a4fc8", "ffe07a", "b98af0", Sym.Fish);
                case PM.CareWafers: return L("3f9a4c", "e9f7c8", "9bd35a", Sym.Disc);
                case PM.CareGummies: return L("ff5d8f", "ffe9f1", "ffb3cd", Sym.Fish);
                case PM.CareConditioner: return L("2b8fe0", "ffffff", "8fd4ff", Sym.Drop);
                case PM.CareBites: return L("d8363f", "ffd34d", "ff8a7a", Sym.Fish);
                case PM.CareSponges: return L("2aa7a0", "ffe26a", "9be8dc", Sym.Sponge);
                case PM.CareBacteria: return L("5bbf3a", "ffffff", "c5f08a", Sym.Bug);
                case PM.CareTest: return L("5a5fd0", "ffffff", "c3c6ff", Sym.Drop);
                case PM.CarePlant: return L("2f8a4a", "ffe9b0", "a9dd7c", Sym.Leaf);
                case PM.CareShrimp: return L("4aa8dc", "ff9a86", "d5f2ff", Sym.Shrimp);
                case PM.CareStones: return L("3a6fd8", "e6f4ff", "a6cdff", Sym.Bubbles);
                case PM.CareTonic: return L("e4e9ee", "e23d48", "ff9a9a", Sym.Cross);
                case PM.CareSalt: return L("4a8fb8", "ffffff", "cfeaf5", Sym.Salt);
                case PM.CareCrickets: return L("6a8f3a", "f2efc8", "c8dc7a", Sym.Bug);
                case PM.CareWorms: return L("b8693a", "f8e2c0", "f0b878", Sym.Bug);
                case PM.CareSalad: return L("3f9a4c", "f4fae0", "b4e08a", Sym.Leaf);
                case PM.CareMice: return L("8a7a8e", "f6ecd8", "d8c8dc", Sym.Star);
                case PM.CareNectar: return L("e8743a", "fff2cf", "ffc27a", Sym.Drop);
                case PM.CareCalcium: return L("5a84b8", "ffffff", "c4dcf2", Sym.Star);
                case PM.CareRepti: return L("4a9a8a", "ffffff", "b4e6d8", Sym.Cross);
                default: return L("ff9a1f", "fff6d8", "ffd66b", Sym.Star);
            }
        }

        public static bool Is(PM m) => m >= PM.CareFlakes && m <= PM.CareVitamins || m >= PM.CareCrickets && m <= PM.CareRepti;

        /// <summary>The terrarium trays: the tub on them and the picture on the card are Blender models.</summary>
        static bool Land(PM m, out string tub, out string pic, out float s)
        {
            switch (m)
            {
                case PM.CareCrickets:
                    tub = "TFoodCrickets";
                    pic = "TCricket";
                    s = 1.25f;
                    return true;
                case PM.CareWorms:
                    tub = "TFoodWorms";
                    pic = "TWorm";
                    s = 2f;
                    return true;
                case PM.CareSalad:
                    tub = "TFoodSalad";
                    pic = "TGreens";
                    s = 1.7f;
                    return true;
                case PM.CareMice:
                    tub = "TFoodMice";
                    pic = "TMouseCookie";
                    s = 0.95f;
                    return true;
                case PM.CareNectar:
                    tub = "TFoodNectar";
                    pic = "TBerry";
                    s = 2.4f;
                    return true;
                case PM.CareCalcium:
                    tub = "TCalcium";
                    pic = null;
                    s = 1;
                    return true;
                case PM.CareRepti:
                    tub = "TReptiTonic";
                    pic = null;
                    s = 1;
                    return true;
            }
            tub = pic = null;
            s = 1;
            return false;
        }

        public const float W = 0.27f, D = 0.19f, H = 0.225f;
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

        /// <summary>The tray with n pieces left (same bounds however many are left, so colliders and hands don't change).</summary>
        public static Mesh Tray(PM m, int n)
        {
            n = Mathf.Clamp(n, 0, 6);
            int key = (int)m * 8 + n;
            if (cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var mb = new MB();
            Build(mb, m, n);
            mesh = mb.ToMesh(m + "_" + n);
            mesh.bounds = new Bounds(new Vector3(0, H * 0.5f, 0), new Vector3(W, H, D));
            cache[key] = mesh;
            return mesh;
        }

        public static void Build(MB mb, PM m, int n)
        {
            var l = Of(m);
            Color32 inC = C("e2bd8a"), rim = Mats.Shade(l.brand, 0.82f);
            const float t = 0.008f;
            mb.Box(new Vector3(0, 0.0075f, 0), new Vector3(W - t * 1.6f, 0.011f, D - t * 1.6f), inC); // (inside the walls: no shared faces)
            // sides slope down to the low front lip
            foreach (var s in new[] { -1f, 1f })
            {
                float x0 = s * (W * 0.5f - t), x1 = s * W * 0.5f;
                Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
                float zb = -D * 0.5f, zf = D * 0.5f;
                const float yb = 0.085f, yf = 0.042f;
                Vector3 a = P(x1, 0, zb), b = P(x1, 0, zf), c = P(x1, yf, zf), d = P(x1, yb, zb), e = P(x0, 0, zb), f = P(x0, 0, zf),
                    g = P(x0, yf, zf), h = P(x0, yb, zb);
                if (s > 0)
                {
                    mb.QuadFace(b, a, d, c, l.brand);
                    mb.QuadFace(e, f, g, h, inC);
                    mb.QuadFace(g, c, d, h, rim);
                }
                else
                {
                    mb.QuadFace(a, b, c, d, l.brand);
                    mb.QuadFace(f, e, h, g, inC);
                    mb.QuadFace(c, g, h, d, rim);
                }
            }
            mb.Box(new Vector3(0, 0.021f, D * 0.5f - t * 0.5f), new Vector3(W, 0.042f, t), l.brand);
            mb.Box(new Vector3(0, 0.021f, D * 0.5f + 0.0004f), new Vector3(W * 0.62f, 0.018f, 0.001f), l.accent);
            // the back card: a rounded board with a sun-ray disc and the picture
            var o = new List<Vector2>();
            float hw = W * 0.5f - 0.0015f, top = H - 0.0005f;
            const float r = 0.045f;
            o.Add(new Vector2(-hw, 0));
            o.Add(new Vector2(hw, 0));
            for (int i = 0; i <= 6; i++)
            {
                float a = i / 6f * Mathf.PI * 0.5f;
                o.Add(new Vector2(hw - r + Mathf.Cos(a) * r, top - r + Mathf.Sin(a) * r));
            }
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.PI * 0.5f + i / 6f * Mathf.PI * 0.5f;
                o.Add(new Vector2(-hw + r + Mathf.Cos(a) * r, top - r + Mathf.Sin(a) * r));
            }
            ShelfArt.Slab(mb, o, new Vector2(0, 0.11f), -D * 0.5f, -D * 0.5f + t, l.card, rim);
            float cz = -D * 0.5f + t;
            mb.Sphere(new Vector3(0, 0.172f, cz), new Vector3(0.044f, 0.044f, 0.003f), l.accent, 6, 24);
            if (Land(m, out _, out var pic, out float ps) && pic != null)
            {
                var pb = BlendArt.Mesh(pic).bounds;
                mb.Push(new Vector3(0, 0.172f, cz + 0.004f),
                    Quaternion.Euler(0, 0, 28f) * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 90f, 0));
                BlendArt.Put(mb, pic, -new Vector3(pb.center.x, pb.min.y, pb.center.z) * ps, Quaternion.identity, ps);
                mb.Pop();
            }
            else Symbol(mb, l.sym, new Vector3(0, 0.172f, cz + 0.004f), 0.03f, l.sym == Sym.Cross ? l.accent
                : l.brand, l.sym == Sym.Cross ? C("e23d48") : l.card);
            for (int i = 0; i < n; i++)
            {
                mb.Push(new Vector3((i % 3 - 1) * 0.083f, 0.012f, i < 3 ? -0.044f : 0.04f),
                    Quaternion.Euler(0, ((i * 37) % 13 - 6) * 1.2f, 0));
                Unit(mb, m, l, i);
                mb.Pop();
            }
        }

        /// <summary>A flat relief picture, about 2 x size wide, facing +z.</summary>
        static void Symbol(MB mb, Sym s, Vector3 p, float r, Color32 c, Color32 c2)
        {
            Vector3 F(float x, float y, float z = 0.12f) => new Vector3(x * r, y * r, z * r);
            void E(float x, float y, float rx, float ry, Color32 col, float z = 0f, float rz = 0.16f) =>
                mb.Sphere(p + new Vector3(x * r, y * r, z * r), F(rx, ry, rz), col, 6, 14);
            void Bar(float x, float y, float w, float h, float ang, Color32 col)
            {
                mb.Push(p + new Vector3(x * r, y * r, 0), Quaternion.Euler(0, 0, ang));
                mb.RoundBox(Vector3.zero, new Vector3(w * r, h * r, 0.2f * r), 0.06f * r, col, 1);
                mb.Pop();
            }
            switch (s)
            {
                case Sym.Fish:
                    E(0.12f, 0, 0.72f, 0.5f, c);
                    E(-0.72f, 0.3f, 0.3f, 0.34f, c);
                    E(-0.72f, -0.3f, 0.3f, 0.34f, c);
                    E(0.42f, 0.14f, 0.15f, 0.15f, C("ffffff"), 0.12f);
                    E(0.46f, 0.14f, 0.075f, 0.075f, C("20262e"), 0.26f);
                    E(0.02f, -0.06f, 0.24f, 0.15f, c2, 0.12f);
                    break;
                case Sym.Drop:
                    E(0, -0.22f, 0.56f, 0.56f, c);
                    E(0, 0.24f, 0.33f, 0.42f, c);
                    E(0, 0.58f, 0.14f, 0.32f, c);
                    E(-0.2f, -0.24f, 0.13f, 0.22f, C("ffffff"), 0.12f);
                    break;
                case Sym.Cross: Bar(0, 0, 1.5f, 0.5f, 0, c2); Bar(0, 0, 0.5f, 1.5f, 0, c2); break;
                case Sym.Leaf:
                    E(-0.3f, 0.1f, 0.42f, 0.62f, c);
                    E(0.32f, -0.05f, 0.42f, 0.55f, c);
                    Bar(0, -0.45f, 0.12f, 0.9f, 0, c2);
                    break;
                case Sym.Bubbles:
                    E(-0.3f, -0.3f, 0.45f, 0.45f, c);
                    E(0.4f, 0.05f, 0.32f, 0.32f, c);
                    E(-0.1f, 0.55f, 0.22f, 0.22f, c);
                    E(-0.42f, -0.18f, 0.1f, 0.14f, C("ffffff"), 0.14f);
                    E(0.32f, 0.14f, 0.07f, 0.1f, C("ffffff"), 0.14f);
                    break;
                case Sym.Shrimp:
                    mb.Push(p, Quaternion.Euler(-90, 0, 0));
                    mb.Torus(new Vector3(0, 0, 0), 0.5f * r, 0.2f * r, 18, 8, C("ff8f7c"), 0.72f);
                    mb.Pop();
                    E(0.52f, 0.06f, 0.26f, 0.22f, C("ff7a68"));
                    E(0.58f, 0.12f, 0.07f, 0.07f, C("20262e"), 0.2f);
                    E(-0.02f, 0.5f, 0.05f, 0.05f, c);
                    break;
                case Sym.Disc:
                    E(0, 0, 0.75f, 0.75f, c);
                    E(0, 0, 0.5f, 0.5f, c2, 0.06f);
                    E(0, 0, 0.26f, 0.26f, c, 0.12f);
                    break;
                case Sym.Star:
                    for (int i = 0; i < 3; i++) Bar(0, 0, 1.7f, 0.42f, i * 60 + 30, c);
                    E(0, 0, 0.4f, 0.4f, c2, 0.08f);
                    break;
                case Sym.Bug:
                    E(0, 0, 0.7f, 0.5f, c);
                    E(-0.22f, 0.1f, 0.13f, 0.15f, C("ffffff"), 0.14f);
                    E(0.22f, 0.1f, 0.13f, 0.15f, C("ffffff"), 0.14f);
                    E(-0.2f, 0.1f, 0.06f, 0.07f, C("20262e"), 0.28f);
                    E(0.24f, 0.1f, 0.06f, 0.07f, C("20262e"), 0.28f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f + 30;
                        Bar(Mathf.Cos(a * Mathf.Deg2Rad) * 0.8f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.62f, 0.34f, 0.12f, a, c);
                    }
                    break;
                case Sym.Salt:
                    Bar(-0.25f, 0.1f, 0.7f, 0.7f, 20, c);
                    Bar(0.42f, -0.35f, 0.42f, 0.42f, -15, c);
                    Bar(0.4f, 0.45f, 0.3f, 0.3f, 40, c);
                    break;
                case Sym.Sponge:
                    Bar(0, 0, 1.5f, 0.95f, -8, C("ffd23f"));
                    E(-0.35f, 0.15f, 0.12f, 0.12f, C("d89a1c"), 0.1f);
                    E(0.2f, -0.12f, 0.16f, 0.14f, C("d89a1c"), 0.1f);
                    E(0.42f, 0.2f, 0.09f, 0.09f, C("d89a1c"), 0.1f);
                    break;
            }
        }

        static void Unit(MB mb, PM m, Look l, int i)
        {
            if (Land(m, out var tub, out _, out _))
            {
                BlendArt.Put(mb, tub, Vector3.zero, Quaternion.Euler(0, (i * 37 % 5 - 2) * 4f, 0), 0.98f);
                return;
            }
            Color32 white = C("ffffff");
            void Can(float h, float r, Color32 body, Color32 lid)
            {
                mb.Cylinder(Vector3.zero, h, r, r, 18, body);
                mb.Cylinder(new Vector3(0, h * 0.2f, 0), h * 0.56f, r + 0.0008f, r + 0.0008f, 18, l.accent, false);
                mb.Cylinder(new Vector3(0, h, 0), 0.014f, r + 0.002f, r, 18, lid);
                Symbol(mb, l.sym, new Vector3(0, h * 0.48f, r), r * 0.62f, l.brand, l.card);
            }
            void Bottle(float h, float r, Color32 glass, Color32 cap, bool dropper)
            {
                mb.Lathe(new[] { new Vector2(0.001f, 0), new Vector2(r * 0.92f, 0), new Vector2(r, 0.004f), new Vector2(r, h * 0.6f),
                    new Vector2(r * 0.86f, h * 0.7f), new Vector2(r * 0.42f, h * 0.79f), new Vector2(r * 0.42f, h * 0.84f) }, 18, glass);
                mb.Cylinder(new Vector3(0, h * 0.13f, 0), h * 0.42f, r + 0.0008f, r + 0.0008f, 18, l.accent, false);
                mb.Cylinder(new Vector3(0, h * 0.8f, 0), h * 0.12f, r * 0.52f, r * 0.48f, 14, cap);
                if (dropper)
                    mb.Sphere(new Vector3(0, h * 0.96f, 0), new Vector3(r * 0.36f, h * 0.09f, r * 0.36f), Mats.Shade(cap, 0.8f), 8, 12);
                else mb.Cylinder(new Vector3(0, h * 0.92f, 0), h * 0.05f, r * 0.3f, r * 0.16f, 12, cap);
                Symbol(mb, l.sym, new Vector3(0, h * 0.34f, r), r * 0.6f, l.sym == Sym.Cross ? white
                    : l.brand, l.sym == Sym.Cross ? l.accent : l.card);
            }
            void Bag(float w, float h, Color32 col, Color32 top)
            {
                mb.Sphere(new Vector3(0, h * 0.42f, 0), new Vector3(w * 0.5f, h * 0.42f, 0.024f), col, 10, 16);
                mb.Box(new Vector3(0, h * 0.88f, 0), new Vector3(w * 0.92f, h * 0.2f, 0.008f), top);
                mb.Sphere(new Vector3(0, h * 0.42f, 0.019f), new Vector3(w * 0.34f, h * 0.25f, 0.008f), l.accent, 8, 16);
                Symbol(mb, l.sym, new Vector3(0, h * 0.42f, 0.0275f), w * 0.24f, l.brand, l.card);
            }
            switch (m)
            {
                case PM.CareFlakes: Can(0.098f, 0.035f, l.brand, C("2f8fb0")); break;
                case PM.CarePellets: Can(0.108f, 0.033f, l.brand, C("ffcf4a")); break;
                case PM.CareWafers: Can(0.072f, 0.037f, l.brand, C("e9f7c8")); break;
                case PM.CareGummies: Bag(0.076f, 0.115f, i % 2 == 0 ? l.brand : C("ff8fb4"), C("ffd23f")); break;
                case PM.CareBites: Bag(0.076f, 0.118f, l.brand, C("2a2430")); break;
                case PM.CareConditioner: Bottle(0.142f, 0.031f, C("4fb4f5"), white, false); break;
                case PM.CareBacteria: Bottle(0.13f, 0.033f, C("a8e25a"), l.brand, false); break;
                case PM.CareTonic: Bottle(0.138f, 0.03f, C("8a4a2a"), C("f4f0e6"), false); break;
                case PM.CareVitamins: Bottle(0.128f, 0.028f, C("ffb02e"), C("33363f"), true); break;
                case PM.CarePlant: Bottle(0.14f, 0.032f, C("4fae58"), C("8a5a2f"), false); break;
                case PM.CareTest:
                    mb.RoundBox(new Vector3(0, 0.044f, 0), new Vector3(0.074f, 0.088f, 0.05f), 0.005f, l.brand, 1);
                    mb.Box(new Vector3(0, 0.055f, 0.0252f), new Vector3(0.062f, 0.05f, 0.001f), white);
                    {
                        string[] cs = { "ff6a5a", "ffb23a", "f7e04a", "7ed35a", "3fb8c8" };
                        for (int k = 0; k < 5; k++)
                            mb.Box(new Vector3((k - 2) * 0.0118f, 0.016f, 0.0252f), new Vector3(0.0105f, 0.014f, 0.0016f), C(cs[k]));
                    }
                    Symbol(mb, Sym.Drop, new Vector3(0, 0.055f, 0.026f), 0.019f, l.brand, l.card);
                    foreach (var x in new[] { -0.018f, 0.018f })
                    {
                        mb.Cylinder(new Vector3(x, 0.088f, 0), 0.02f, 0.0075f, 0.0075f, 10, C("dff4ff"));
                        mb.Cylinder(new Vector3(x, 0.104f, 0), 0.01f, 0.009f, 0.009f, 10, x < 0 ? C("ff6a5a") : C("3fb8c8"));
                    }
                    break;
                case PM.CareSponges:
                    mb.RoundBox(new Vector3(0, 0.044f, -0.012f), new Vector3(0.066f, 0.088f, 0.022f), 0.006f, C("ffd23f"), 1);
                    mb.RoundBox(new Vector3(0, 0.044f, 0.012f), new Vector3(0.066f, 0.088f, 0.022f), 0.006f, C("4a86d8"), 1);
                    mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.069f, 0.034f, 0.05f), l.brand);
                    Symbol(mb, Sym.Sponge, new Vector3(0, 0.05f, 0.026f), 0.014f, l.brand, l.card);
                    break;
                case PM.CareShrimp:
                    mb.RoundBox(new Vector3(0, 0.05f, -0.014f), new Vector3(0.074f, 0.1f, 0.008f), 0.003f, l.brand, 1);
                    for (int k = 0; k < 4; k++)
                    {
                        var p = new Vector3((k % 2 - 0.5f) * 0.034f, 0.024f + (k / 2) * 0.034f, 0.002f);
                        mb.RoundBox(p, new Vector3(0.029f, 0.029f, 0.026f), 0.006f, C("bfeaff"), 1);
                        Symbol(mb, Sym.Shrimp, p + new Vector3(0, 0, 0.0135f), 0.011f, C("ffffff"), white);
                    }
                    Symbol(mb, Sym.Fish, new Vector3(0, 0.088f, -0.0095f), 0.011f, white, l.card);
                    break;
                case PM.CareStones:
                    mb.RoundBox(new Vector3(0, 0.05f, -0.014f), new Vector3(0.074f, 0.1f, 0.008f), 0.003f, l.brand, 1);
                    foreach (var x in new[] { -0.018f, 0.018f })
                    {
                        mb.Cylinder(new Vector3(x, 0.012f, 0.003f), 0.042f, 0.013f, 0.013f, 14, C("8fb7e8"));
                        mb.Cylinder(new Vector3(x, 0.054f, 0.003f), 0.012f, 0.004f, 0.004f, 8, white);
                    }
                    Symbol(mb, Sym.Bubbles, new Vector3(0, 0.082f, -0.0095f), 0.014f, white, l.card);
                    break;
                default: // healing salt: a little carton with a gable top
                    mb.Box(new Vector3(0, 0.043f, 0), new Vector3(0.062f, 0.086f, 0.05f), l.brand);
                    mb.Box(new Vector3(0, 0.043f, 0.0002f), new Vector3(0.0625f, 0.05f, 0.0505f), l.accent);
                    {
                        Vector3 a = new Vector3(-0.031f, 0.086f, 0.025f), b = new Vector3(0.031f, 0.086f, 0.025f),
                            c = new Vector3(0.031f, 0.108f, 0), d = new Vector3(-0.031f, 0.108f, 0);
                        Vector3 e = new Vector3(-0.031f, 0.086f, -0.025f), f = new Vector3(0.031f, 0.086f, -0.025f);
                        mb.QuadFace(a, b, c, d, l.brand);
                        mb.QuadFace(f, e, d, c, l.brand);
                        mb.QuadFace(e, a, d, d, l.brand);
                        mb.QuadFace(b, f, c, c, l.brand);
                    }
                    mb.Box(new Vector3(0, 0.113f, 0), new Vector3(0.062f, 0.016f, 0.005f), Mats.Shade(l.brand, 0.85f));
                    Symbol(mb, Sym.Salt, new Vector3(0, 0.043f, 0.026f), 0.018f, l.brand, l.card);
                    break;
            }
        }
    }
}
